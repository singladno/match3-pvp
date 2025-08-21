using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Linq;
using System;
using System.Collections;
using System.Collections.Generic;

public class BoardView : MonoBehaviour {
  [Header("UI")]
  public RectTransform gridRoot;
  public int cellSize = 96;
  public int spacing = 6;

  [Header("Sprite Manager")]
  [Tooltip("Persistent sprite manager asset")]
  public TileSpriteManager spriteManager;
  
  // Legacy array for backward compatibility
  [HideInInspector]
  public Sprite[] baseTileSprites = new Sprite[5]; // [red, blue, green, yellow, purple]
  
  [Header("Colors (fallback)")]
  public Color[] palette = new Color[] {
    new Color(0.90f,0.25f,0.25f), // 0 red
    new Color(0.20f,0.55f,0.95f), // 1 blue
    new Color(0.20f,0.75f,0.35f), // 2 green
    new Color(0.97f,0.80f,0.20f), // 3 yellow
    new Color(0.70f,0.45f,0.95f), // 4 purple
  };

  [Header("Special Tile Overlays")]
  public SpecialTileSprites specialTileSprites; // Reference to sprite generator (legacy)

  [Header("Effects")]
  public float effectDuration = 0.5f;
  public float waveDelay = 0.3f;
  public AnimationCurve effectCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
  
  [Header("Swap Animation")]
  public float highlightDuration = 0.3f;
  public float disappearDuration = 0.4f;
  public float fallDuration = 0.6f;
  public float fallDelay = 0.1f;
  public AnimationCurve fallCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
  public Color highlightColor = new Color(1f, 1f, 1f, 0.8f);

  // ADD:
  public int Width { get; private set; }
  public int Height { get; private set; }
  public int[] Data { get; private set; }  // row-major [y*W + x], y from top
  public int[] Specials { get; private set; }  // NEW: special tile types

  Image[] tiles;
  Image[] specialOverlays; // NEW: overlay images for special tiles
  int w, h;
  Vector2Int? selA = null;
  private string lastBoardHash = "";

  // Drag and drop variables
  private Vector2Int? dragStart = null;
  private Image draggedTile = null;
  private GameObject dragObject = null;
  private Vector3 originalDragPosition;
  private bool isDragging = false;
  private Vector2Int? dragDirection = null; // Direction of the drag
  private float dragThreshold = 20f; // Minimum distance to start dragging
  private float currentDragDistance = 0f; // Store the current drag distance
  private Image neighborTile = null; // The tile that will be swapped
  private Vector3 neighborOriginalPosition; // Store neighbor's original position
  private Coroutine neighborSlideCoroutine = null; // Animation coroutine for neighbor sliding

  // Animation queue to handle multiple animations
  private Queue<AnimationRequest> animationQueue = new Queue<AnimationRequest>();
  private bool isProcessingAnimationQueue = false;

  // Class to represent an animation request
  private class AnimationRequest
  {
    public int[] matchedIndices;
    public int[] newColors;
    public int[] newSpecials;
    public Vector2Int? swapA;
    public Vector2Int? swapB;
    public bool isAISwap;

    public AnimationRequest(int[] matchedIndices, int[] newColors, int[] newSpecials)
    {
      this.matchedIndices = matchedIndices;
      this.newColors = newColors;
      this.newSpecials = newSpecials;
      this.swapA = null;
      this.swapB = null;
      this.isAISwap = false;
    }

    public AnimationRequest(int[] matchedIndices, int[] newColors, int[] newSpecials, Vector2Int swapA, Vector2Int swapB)
    {
      this.matchedIndices = matchedIndices;
      this.newColors = newColors;
      this.newSpecials = newSpecials;
      this.swapA = swapA;
      this.swapB = swapB;
      this.isAISwap = true;
    }
  }

  void EnsureGrid(int W, int H) {
    if (tiles != null && w==W && h==H) return;
    foreach (Transform c in gridRoot) Destroy(c.gameObject);
    w = W; h = H;

    var layout = gridRoot.GetComponent<GridLayoutGroup>();
    if (!layout) layout = gridRoot.gameObject.AddComponent<GridLayoutGroup>();
    layout.cellSize = new Vector2(cellSize, cellSize);
    layout.spacing = new Vector2(spacing, spacing);
    layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
    layout.constraintCount = w;

    tiles = new Image[w*h];
    specialOverlays = new Image[w*h]; // NEW: create overlay array
    
    for (int i=0;i<tiles.Length;i++){
      // Create main tile
      var go = new GameObject("Tile_"+i, typeof(RectTransform), typeof(Image), typeof(Button));
      go.transform.SetParent(gridRoot, false);
      var img = go.GetComponent<Image>(); 
      img.raycastTarget = true;
      img.preserveAspect = false; // Don't preserve aspect ratio
      img.type = Image.Type.Simple; // Use simple scaling
      var btn = go.GetComponent<Button>();
      int idx = i;
      btn.onClick.AddListener(()=>OnClick(idx));
      tiles[i] = img;
      
      // Create special overlay
      var overlayGo = new GameObject("Overlay_"+i, typeof(RectTransform), typeof(Image));
      overlayGo.transform.SetParent(go.transform, false);
      var overlayImg = overlayGo.GetComponent<Image>();
      overlayImg.raycastTarget = false; // Don't block clicks
      overlayImg.preserveAspect = false; // Don't preserve aspect ratio
      overlayImg.type = Image.Type.Simple; // Use simple scaling
      overlayImg.color = Color.white;
      overlayImg.sprite = null; // Will be set when needed
      specialOverlays[i] = overlayImg;
      
      // Add drag event handlers
      var eventTrigger = go.AddComponent<EventTrigger>();
      
      // Calculate x,y coordinates from index
      int x = i % w;
      int y = i / w;
      int capturedX = x, capturedY = y; // Capture variables for lambda
      
      // Begin drag
      var beginDrag = new EventTrigger.Entry { eventID = EventTriggerType.BeginDrag };
      beginDrag.callback.AddListener((data) => OnBeginDrag(capturedX, capturedY));
      eventTrigger.triggers.Add(beginDrag);
      
      // Drag
      var drag = new EventTrigger.Entry { eventID = EventTriggerType.Drag };
      drag.callback.AddListener((data) => OnDrag(data));
      eventTrigger.triggers.Add(drag);
      
      // End drag
      var endDrag = new EventTrigger.Entry { eventID = EventTriggerType.EndDrag };
      endDrag.callback.AddListener((data) => OnEndDrag(capturedX, capturedY));
      eventTrigger.triggers.Add(endDrag);
    }
  }

  public void SetBoard(int[] colors, int W, int H, int[] specials = null) {
    Width = W; Height = H;
    Data = (colors != null) ? (int[])colors.Clone() : null;
    Specials = (specials != null) ? (int[])specials.Clone() : null;

    if (colors == null || colors.Length != W*H) { Debug.LogWarning("Bad board"); return; }
    
    // Debug: check first few colors
    string firstColors = "";
    for (int i = 0; i < Mathf.Min(10, colors.Length); i++) {
      if (i > 0) firstColors += ", ";
      firstColors += colors[i].ToString();
    }
    Debug.Log(string.Format("[UI ] Received colors (first 10): {0}", firstColors));
    
    // Debug: check color distribution
    int[] colorCounts = new int[5];
    for (int i = 0; i < colors.Length; i++) {
      if (colors[i] >= 0 && colors[i] < 5) colorCounts[colors[i]]++;
    }
    string colorDistStr = "";
    for (int i = 0; i < colorCounts.Length; i++) {
      if (i > 0) colorDistStr += ", ";
      colorDistStr += colorCounts[i].ToString();
    }
    Debug.Log(string.Format("[UI ] Color distribution: [{0}]", colorDistStr));
    
    // Debug: check special tiles
    if (specials != null) {
      int specialCount = 0;
      for (int i = 0; i < specials.Length; i++) {
        if (specials[i] > 0) specialCount++;
      }
      Debug.Log(string.Format("[UI ] Special tiles received: {0} total", specialCount));
      
      // Log first few special values
      string firstSpecials = "";
      for (int i = 0; i < Mathf.Min(10, specials.Length); i++) {
        if (i > 0) firstSpecials += ", ";
        firstSpecials += specials[i].ToString();
      }
      Debug.Log(string.Format("[UI ] First 10 specials: {0}", firstSpecials));
    } else {
      Debug.Log("[UI ] No special tiles data received");
    }
    
    EnsureGrid(W,H);
    
    int tilesUpdated = UpdateTiles(colors, specials);
    selA = null;
    
    // Calculate board hash
    string boardHash = CalculateBoardHash(colors);
    Debug.Log(string.Format("[UI ] ApplyBoard hash={0} painted={1}", boardHash, tilesUpdated));
    lastBoardHash = boardHash;
  }

  public void SetBoardWithWave(int[] colors, int W, int H, int wave, int[] specials = null) {
    Width = W; Height = H;
    Data = (colors != null) ? (int[])colors.Clone() : null;
    Specials = (specials != null) ? (int[])specials.Clone() : null;

    if (colors == null || colors.Length != W*H) { Debug.LogWarning("Bad board"); return; }
    EnsureGrid(W,H);
    
    int tilesUpdated = UpdateTiles(colors, specials);
    selA = null;
    
    // Calculate board hash
    string boardHash = CalculateBoardHash(colors);
    Debug.Log(string.Format("[UI ] Repaint wave={0} tilesUpdated={1} hash={2}", wave, tilesUpdated, boardHash));
    lastBoardHash = boardHash;
  }

  void OnClick(int idx) {
    var pos = new Vector2Int(idx % w, idx / w);
    if (selA == null) {
      selA = pos; Pulse(idx, 1.08f); return;
    }
    var a = selA.Value; var b = pos;
    if (a == b) { Pulse(idx, 1f); selA = null; return; }
    bool adjacent = (Mathf.Abs(a.x-b.x) + Mathf.Abs(a.y-b.y)) == 1;
    if (!adjacent) {
      Pulse(a.y*w + a.x, 1f);
      Pulse(b.y*w + b.x, 1.08f);
      selA = b;
      return;
    }
    var connector = FindObjectOfType<ColyseusConnector>();
    if (connector != null) {
      connector.SendSwap(a, b);
    }
    Pulse(a.y*w + a.x, 1f);
    Pulse(b.y*w + b.x, 1f);
    selA = null;
  }

  void Pulse(int idx, float scale) {
    if (idx>=0 && idx<tiles.Length)
      tiles[idx].transform.localScale = new Vector3(scale, scale, 1f);
  }
  
  private int UpdateTiles(int[] colors, int[] specials) {
    int tilesUpdated = 0;
    for (int i=0;i<colors.Length;i++){
      int ci = Mathf.Abs(colors[i]) % palette.Length;
      int specialType = specials != null && i < specials.Length ? specials[i] : 0;
      
      // Check if this is a rainbow or bomb special tile
      bool isRainbowOrBomb = (specialType == 3 || specialType == 4); // 3 = bomb, 4 = rainbow
      
      if (isRainbowOrBomb) {
        // For rainbow and bomb, only show the special sprite, no base tile
        tiles[i].sprite = null;
        tiles[i].color = Color.clear;
      } else {
        // For normal tiles and row/col specials, show base tile
        Sprite targetSprite = GetSpriteForColorIndex(ci);
        
        // Use sprite if available, otherwise use color
        if (targetSprite != null) {
          tiles[i].sprite = targetSprite;
          tiles[i].color = Color.white; // Use sprite's original color
          tiles[i].type = Image.Type.Simple; // Ensure simple scaling
          tiles[i].preserveAspect = false; // Don't preserve aspect ratio
        } else {
          tiles[i].sprite = null;
          tiles[i].color = palette[ci]; // Fallback to color
        }
      }
      
      tiles[i].transform.localScale = Vector3.one;
      
      // Update special overlay
      UpdateSpecialOverlay(i, specialType);
      
      tilesUpdated++;
    }
    return tilesUpdated;
  }

  // ADD helper:
  public int GetColorAt(int x, int y) => (Data == null) ? -1 : Data[y * Width + x];

  // Helper method to get sprite for color index
  private Sprite GetSpriteForColorIndex(int colorIndex) {
    // First try the sprite manager
    if (spriteManager != null) {
      switch (colorIndex) {
        case 0: return spriteManager.redTileSprite;
        case 1: return spriteManager.blueTileSprite;
        case 2: return spriteManager.greenTileSprite;
        case 3: return spriteManager.yellowTileSprite;
        case 4: return spriteManager.purpleTileSprite;
        default: return null;
      }
    }
    
    // Fallback to legacy array
    if (baseTileSprites != null && colorIndex >= 0 && colorIndex < baseTileSprites.Length) {
      return baseTileSprites[colorIndex];
    }
    
    return null;
  }

  // Calculate FNV-1a 32-bit hash
  private string CalculateBoardHash(int[] colors) {
    uint hash = 0x811c9dc5; // FNV offset basis
    const uint prime = 0x01000193; // FNV prime
    
    string data = "";
    for (int i = 0; i < colors.Length; i++) {
      if (i > 0) data += ",";
      data += colors[i].ToString();
    }
    
    for (int i = 0; i < data.Length; i++) {
      hash ^= (uint)data[i];
      hash = (hash * prime);
    }
    
    return (hash & 0xFFFFFFFF).ToString("x8");
  }

  // Debug methods
  public void PrintFirstRowColors() {
    if (Data == null || Data.Length == 0) {
      Debug.Log("[UI ] FirstRow: no data");
      return;
    }
    
    string[] colorNames = { "red", "blue", "green", "yellow", "purple" };
    string firstRow = "";
    for (int i = 0; i < Width; i++) {
      if (i > 0) firstRow += ", ";
      int color = Data[i];
      string colorName = color >= 0 && color < colorNames.Length ? colorNames[color] : "unknown";
      firstRow += colorName;
    }
    Debug.Log(string.Format("[UI ] FirstRow: {0}", firstRow));
  }

  public void DumpBoard() {
    if (Data == null || Data.Length == 0) {
      Debug.Log("[UI ] Grid: no data");
      return;
    }
    
    string[] colorNames = { "red", "blue", "green", "yellow", "purple" };
    string grid = "";
    for (int y = 0; y < Height; y++) {
      string row = string.Format("row{0}=", y);
      for (int x = 0; x < Width; x++) {
        int color = Data[y * Width + x];
        string colorName = color >= 0 && color < colorNames.Length ? colorNames[color] : "?";
        row += colorName + (x < Width - 1 ? "," : "");
      }
      grid += row + "\n";
    }
    // Remove trailing newline
    if (grid.Length > 0 && grid[grid.Length - 1] == '\n') {
      grid = grid.Substring(0, grid.Length - 1);
    }
    Debug.Log(string.Format("[UI ] Grid:\n{0}", grid));
  }

  private void UpdateSpecialOverlay(int index, int specialType) {
    if (index < 0 || index >= specialOverlays.Length) return;
    
    var overlay = specialOverlays[index];
    
    // Debug: log special tile updates
    if (specialType > 0) {
      Debug.Log(string.Format("[UI ] Special tile at index {0}: type {1}", index, specialType));
    }
    
    // Get sprites from sprite manager first
    Sprite targetSprite = null;
    if (spriteManager != null) {
      switch (specialType) {
        case 1: targetSprite = spriteManager.rowSpecialSprite; break;
        case 2: targetSprite = spriteManager.colSpecialSprite; break;
        case 3: targetSprite = spriteManager.bombSpecialSprite; break;
        case 4: targetSprite = spriteManager.rainbowSpecialSprite; break;
      }
    }
    
    // Fallback to SpecialTileSprites if available
    if (targetSprite == null && specialTileSprites != null) {
      switch (specialType) {
        case 1: targetSprite = specialTileSprites.rowSpecialSprite; break;
        case 2: targetSprite = specialTileSprites.colSpecialSprite; break;
        case 3: targetSprite = specialTileSprites.bombSpecialSprite; break;
        case 4: targetSprite = specialTileSprites.rainbowSpecialSprite; break;
      }
    }
    
    // Fallback to SpecialTileSprites if available (legacy)
    if (targetSprite == null && specialTileSprites != null) {
      switch (specialType) {
        case 1: targetSprite = specialTileSprites.rowSpecialSprite; break;
        case 2: targetSprite = specialTileSprites.colSpecialSprite; break;
        case 3: targetSprite = specialTileSprites.bombSpecialSprite; break;
        case 4: targetSprite = specialTileSprites.rainbowSpecialSprite; break;
      }
    }
    
    // Create default sprites if none available
    if (specialType > 0 && targetSprite == null) {
      targetSprite = CreateDefaultSpecialSprite(specialType);
    }
    
    // Handle rainbow and bomb differently - they become the main tile
    if (specialType == 3 || specialType == 4) { // Bomb or Rainbow
      // Set the special sprite as the main tile
      tiles[index].sprite = targetSprite;
      tiles[index].color = Color.white;
      tiles[index].type = Image.Type.Simple;
      tiles[index].preserveAspect = false;
      
      // Clear the overlay
      overlay.sprite = null;
      overlay.color = Color.clear;
    } else {
      // For row/col specials, use overlay system
      if (specialType == 0 || targetSprite == null) {
        overlay.sprite = null;
        overlay.color = Color.clear;
      } else {
        overlay.sprite = targetSprite;
        overlay.color = Color.white;
        Debug.Log(string.Format("[UI ] Applied special sprite type {0} at index {1}", specialType, index));
      }
    }
  }
  
  private Sprite CreateDefaultSpecialSprite(int specialType) {
    // Create a simple colored square as default sprite
    Texture2D texture = new Texture2D(64, 64);
    Color spriteColor = Color.white;
    
    switch (specialType) {
      case 1: spriteColor = Color.red; break;      // Row - Red
      case 2: spriteColor = Color.blue; break;     // Col - Blue  
      case 3: spriteColor = Color.black; break;    // Bomb - Black
      case 4: spriteColor = Color.magenta; break;  // Rainbow - Magenta
    }
    
    // Fill texture with color
    Color[] pixels = new Color[64 * 64];
    for (int i = 0; i < pixels.Length; i++) {
      pixels[i] = spriteColor;
    }
    texture.SetPixels(pixels);
    texture.Apply();
    
    return Sprite.Create(texture, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f));
  }

  // Special tile effects methods
  public void PlaySpecialTileEffects(int[] removedIndices, int[] specialIndices, int waveNumber) {
    Debug.Log($"[UI] PlaySpecialTileEffects called: removed={removedIndices?.Length ?? 0}, specials={specialIndices?.Length ?? 0}, wave={waveNumber}");

    if (IsAnimating())
    {
      Debug.Log("[UI] Already animating, skipping...");
      return;
    }
    
    if (tiles == null || tiles.Length == 0) {
      Debug.LogError("[UI] No tiles available for effects!");
      return;
    }
    
    StartCoroutine(SpecialTileEffectsCoroutine(removedIndices, specialIndices, waveNumber));
  }

  private IEnumerator SpecialTileEffectsCoroutine(int[] removedIndices, int[] specialIndices, int waveNumber)
  {
    Debug.Log($"[UI] Playing wave {waveNumber} effects: {removedIndices?.Length ?? 0} removed, {specialIndices?.Length ?? 0} specials");
    
    // Step 1: Highlight special tiles that are being created
    if (specialIndices != null && specialIndices.Length > 0) {
      yield return StartCoroutine(HighlightSpecialTiles(specialIndices));
    }
    
    // Step 2: Animate tile removal
    if (removedIndices != null && removedIndices.Length > 0) {
      yield return StartCoroutine(AnimateTileRemoval(removedIndices));
    }

    // Step 3: Wait for wave delay
    yield return new WaitForSeconds(waveDelay);
  }

  private IEnumerator HighlightSpecialTiles(int[] specialIndices) {
    // Create highlight effects for special tiles being created
    List<GameObject> highlights = new List<GameObject>();
    
    foreach (int index in specialIndices) {
      if (index >= 0 && index < tiles.Length && index < Specials.Length) {
        GameObject highlight = CreateHighlightEffect(tiles[index].transform.position, GetSpecialColor(Specials[index]));
        highlights.Add(highlight);
      }
    }
    
    // Animate highlights
    float elapsed = 0f;
    while (elapsed < effectDuration) {
      float progress = effectCurve.Evaluate(elapsed / effectDuration);
      
      foreach (GameObject highlight in highlights) {
        if (highlight != null) {
          var canvasGroup = highlight.GetComponent<CanvasGroup>();
          if (canvasGroup != null) {
            canvasGroup.alpha = Mathf.Lerp(0f, 1f, progress);
            highlight.transform.localScale = Vector3.Lerp(Vector3.zero, Vector3.one, progress);
          }
        }
      }
      
      elapsed += Time.deltaTime;
      yield return null;
    }
    
    // Clean up highlights
    foreach (GameObject highlight in highlights) {
      if (highlight != null) {
        Destroy(highlight);
      }
    }
  }

  private IEnumerator AnimateTileRemoval(int[] removedIndices) {
    // Animate tiles being removed
    List<Image> tilesToRemove = new List<Image>();
    
    foreach (int index in removedIndices) {
      if (index >= 0 && index < tiles.Length) {
        tilesToRemove.Add(tiles[index]);
      }
    }
    
    // Animate removal
    float elapsed = 0f;
    Vector3[] originalScales = new Vector3[tilesToRemove.Count];
    Color[] originalColors = new Color[tilesToRemove.Count];
    
    for (int i = 0; i < tilesToRemove.Count; i++) {
      originalScales[i] = tilesToRemove[i].transform.localScale;
      originalColors[i] = tilesToRemove[i].color;
    }
    
    while (elapsed < effectDuration) {
      float progress = effectCurve.Evaluate(elapsed / effectDuration);
      
      for (int i = 0; i < tilesToRemove.Count; i++) {
        if (tilesToRemove[i] != null) {
          // Scale down and fade out
          tilesToRemove[i].transform.localScale = Vector3.Lerp(originalScales[i], Vector3.zero, progress);
          tilesToRemove[i].color = Color.Lerp(originalColors[i], Color.clear, progress);
        }
      }
      
      elapsed += Time.deltaTime;
      yield return null;
    }
  }

  private GameObject CreateHighlightEffect(Vector3 position, Color color) {
    GameObject highlight = new GameObject("SpecialHighlight", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
    highlight.transform.SetParent(gridRoot, false);
    highlight.transform.position = position;
    
    var image = highlight.GetComponent<Image>();
    image.sprite = CreateCircleSprite();
    image.color = color;
    image.raycastTarget = false;
    
    var canvasGroup = highlight.GetComponent<CanvasGroup>();
    canvasGroup.alpha = 0f;
    
    var rectTransform = highlight.GetComponent<RectTransform>();
    rectTransform.sizeDelta = new Vector2(cellSize * 1.2f, cellSize * 1.2f);
    
    return highlight;
  }

  private Sprite CreateCircleSprite() {
    Texture2D texture = new Texture2D(64, 64);
    Color[] pixels = new Color[64 * 64];
    
    int centerX = 32, centerY = 32, radius = 28;
    
    for (int x = 0; x < 64; x++) {
      for (int y = 0; y < 64; y++) {
        float distance = Mathf.Sqrt((x - centerX) * (x - centerX) + (y - centerY) * (y - centerY));
        if (distance <= radius) {
          pixels[y * 64 + x] = Color.white;
        } else {
          pixels[y * 64 + x] = Color.clear;
        }
      }
    }
    
    texture.SetPixels(pixels);
    texture.Apply();
    
    return Sprite.Create(texture, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f));
  }

  private Sprite CreateStarSprite() {
    int size = 32;
    Texture2D texture = new Texture2D(size, size);
    
    Vector2 center = new Vector2(size / 2f, size / 2f);
    
    for (int x = 0; x < size; x++) {
      for (int y = 0; y < size; y++) {
        Vector2 pos = new Vector2(x, y) - center;
        float angle = Mathf.Atan2(pos.y, pos.x);
        float distance = pos.magnitude;
        
        // Create a star shape
        float starAngle = angle * 5; // 5-pointed star
        float starRadius = 12 + 6 * Mathf.Sin(starAngle);
        
        float alpha = distance <= starRadius ? 1f : 0f;
        texture.SetPixel(x, y, new Color(1, 1, 1, alpha));
      }
    }
    
    texture.Apply();
    return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
  }

  private Color GetSpecialColor(int specialType) {
    switch (specialType) {
      case 1: return Color.red;      // Row
      case 2: return Color.blue;     // Col
      case 3: return Color.black;    // Bomb
      case 4: return Color.magenta;  // Rainbow
      default: return Color.white;
    }
  }

  // Public method to trigger effects from external sources (like ColyseusConnector)
  public void TriggerWaveEffects(int waveNumber, int removedCount, int specialCount) {
    // This can be called when receiving BoardUpdate messages
    Debug.Log($"[UI] Triggering wave {waveNumber} effects: {removedCount} removed, {specialCount} specials");
    
    // For now, we'll just play a simple effect
    // In a full implementation, you'd pass the actual indices
    StartCoroutine(SimpleWaveEffectCoroutine(waveNumber, removedCount, specialCount));
  }

  private IEnumerator SimpleWaveEffectCoroutine(int waveNumber, int removedCount, int specialCount)
  {
    // Simple wave indicator
    Debug.Log($"[UI] Wave {waveNumber} completed: {removedCount} tiles removed, {specialCount} specials created");

    // Wait for wave delay
    yield return new WaitForSeconds(waveDelay);
  }



  private IEnumerator PlaySpecialTileEffects(int[] newSpecials, int[] removedSpecials) {
    Debug.Log("[UI] Playing special tile effects...");
    
    // Find the Canvas
    Canvas canvas = FindObjectOfType<Canvas>();
    if (canvas == null) {
      Debug.LogError("[UI] No Canvas found in scene!");
      yield break;
    }
    
    // Highlight new special tiles
    for (int i = 0; i < newSpecials.Length; i++) {
      if (newSpecials[i] > 0) {
        StartCoroutine(HighlightSpecialTile(i, newSpecials[i], canvas));
        yield return new WaitForSeconds(waveDelay);
      }
    }
    
    // Animate removed special tiles
    for (int i = 0; i < removedSpecials.Length; i++) {
      if (removedSpecials[i] > 0) {
        StartCoroutine(AnimateTileRemoval(i, canvas));
        yield return new WaitForSeconds(waveDelay);
      }
    }
  }

  private IEnumerator HighlightSpecialTile(int index, int specialType, Canvas canvas) {
    Debug.Log($"[UI] Highlighting special tile at index {index}, type {specialType}");
    
    // Get tile position
    Vector2 tilePosition = GetTilePosition(index);
    
    // Create highlight effect
    GameObject highlight = new GameObject("SpecialHighlight", typeof(RectTransform), typeof(Image));
    highlight.transform.SetParent(canvas.transform, false);
    
    var image = highlight.GetComponent<Image>();
    image.color = GetSpecialColor(specialType);
    image.raycastTarget = false;
    
    // Create a circle sprite
    image.sprite = CreateCircleSprite();
    
    var rectTransform = highlight.GetComponent<RectTransform>();
    rectTransform.sizeDelta = new Vector2(80, 80);
    rectTransform.anchoredPosition = tilePosition;
    rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
    rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
    rectTransform.SetAsLastSibling();
    
    // Animate the highlight
    float elapsed = 0f;
    while (elapsed < effectDuration) {
      float progress = elapsed / effectDuration;
      float curveValue = effectCurve.Evaluate(progress);
      
      image.color = Color.Lerp(GetSpecialColor(specialType), Color.clear, curveValue);
      rectTransform.localScale = Vector3.Lerp(Vector3.zero, Vector3.one * 1.5f, curveValue);
      
      elapsed += Time.deltaTime;
      yield return null;
    }
    
    Destroy(highlight);
  }

  private IEnumerator AnimateTileRemoval(int index, Canvas canvas) {
    Debug.Log($"[UI] Animating tile removal at index {index}");
    
    // Get tile position
    Vector2 tilePosition = GetTilePosition(index);
    
    // Create removal effect
    GameObject effect = new GameObject("RemovalEffect", typeof(RectTransform), typeof(Image));
    effect.transform.SetParent(canvas.transform, false);
    
    var image = effect.GetComponent<Image>();
    image.color = Color.white;
    image.raycastTarget = false;
    
    // Create a star sprite
    image.sprite = CreateStarSprite();
    
    var rectTransform = effect.GetComponent<RectTransform>();
    rectTransform.sizeDelta = new Vector2(60, 60);
    rectTransform.anchoredPosition = tilePosition;
    rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
    rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
    rectTransform.SetAsLastSibling();
    
    // Animate the removal
    float elapsed = 0f;
    while (elapsed < effectDuration) {
      float progress = elapsed / effectDuration;
      float curveValue = effectCurve.Evaluate(progress);
      
      image.color = Color.Lerp(Color.white, Color.clear, curveValue);
      rectTransform.localScale = Vector3.Lerp(Vector3.one, Vector3.zero, curveValue);
      rectTransform.Rotate(0, 0, 360 * Time.deltaTime); // Rotate while shrinking
      
      elapsed += Time.deltaTime;
      yield return null;
    }
    
    Destroy(effect);
  }

  private Vector2 GetTilePosition(int index) {
    // Calculate tile position based on grid layout
    int row = index / 8; // Assuming 8 columns
    int col = index % 8;
    
    // Get the grid's position and size
    if (gridRoot != null) {
      var gridRect = gridRoot.GetComponent<RectTransform>();
      Vector2 gridSize = gridRect.sizeDelta;
      Vector2 gridPos = gridRect.anchoredPosition;
      
      // Calculate tile size (assuming equal spacing)
      Vector2 tileSize = gridSize / 8f;
      
      // Calculate tile position
      Vector2 tilePos = gridPos + new Vector2(
        (col - 3.5f) * tileSize.x, // Center horizontally
        (3.5f - row) * tileSize.y  // Center vertically
      );
      
      return tilePos;
    }
    
    // Fallback to center of screen
    return Vector2.zero;
  }



  private IEnumerator AnimatedTestEffect() {
    Debug.Log("[UI] Starting animated test effect...");
    
    // Check if gridRoot exists
    if (gridRoot == null) {
      Debug.LogError("[UI] gridRoot is null! Using cube fallback.");
      // Fallback to cube
      GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
      cube.name = "AnimatedCube";
      cube.transform.position = new Vector3(0, 0, 100); // Very far in front
      var renderer = cube.GetComponent<Renderer>();
      renderer.material.color = Color.red;
      
      // Animate it
      float cubeElapsed = 0f;
      while (cubeElapsed < 2f) {
        float progress = cubeElapsed / 2f;
        renderer.material.color = Color.Lerp(Color.red, Color.clear, progress);
        cube.transform.localScale = Vector3.Lerp(Vector3.one, Vector3.zero, progress);
        
        cubeElapsed += Time.deltaTime;
        yield return null;
      }
      
      Destroy(cube);
      Debug.Log("[UI] Animated test effect completed!");
      yield break;
    }
    
    // Create a UI element that animates
    GameObject uiElement = new GameObject("AnimatedUI", typeof(RectTransform), typeof(Image));
    uiElement.transform.SetParent(gridRoot, false);
    
    var image = uiElement.GetComponent<Image>();
    image.color = Color.red;
    image.raycastTarget = false;
    
    var rectTransform = uiElement.GetComponent<RectTransform>();
    rectTransform.sizeDelta = new Vector2(200, 200);
    rectTransform.anchoredPosition = Vector2.zero;
    rectTransform.SetAsLastSibling(); // Put it on top
    
    // Animate it
    float uiElapsed = 0f;
    while (uiElapsed < 2f) {
      float progress = uiElapsed / 2f;
      image.color = Color.Lerp(Color.red, Color.clear, progress);
      rectTransform.localScale = Vector3.Lerp(Vector3.one, Vector3.zero, progress);
      
      uiElapsed += Time.deltaTime;
      yield return null;
    }
    
    Destroy(uiElement);
    Debug.Log("[UI] Animated test effect completed!");
  }





  // Clean test methods for each special effect type
  [ContextMenu("Test Row Special Effect")]
  public void TestRowSpecialEffect() {
    Debug.Log("[UI] Testing Row special effect...");
    int[] newSpecials = new int[64];
    int[] removedSpecials = new int[64];
    
    newSpecials[0] = 1; // Row special at position 0
    removedSpecials[5] = 1; // Remove a special at position 5
    
    StartCoroutine(PlaySpecialTileEffects(newSpecials, removedSpecials));
  }

  [ContextMenu("Test Col Special Effect")]
  public void TestColSpecialEffect() {
    Debug.Log("[UI] Testing Col special effect...");
    int[] newSpecials = new int[64];
    int[] removedSpecials = new int[64];
    
    newSpecials[10] = 2; // Col special at position 10
    removedSpecials[15] = 2; // Remove a special at position 15
    
    StartCoroutine(PlaySpecialTileEffects(newSpecials, removedSpecials));
  }

  [ContextMenu("Test Bomb Special Effect")]
  public void TestBombSpecialEffect() {
    Debug.Log("[UI] Testing Bomb special effect...");
    int[] newSpecials = new int[64];
    int[] removedSpecials = new int[64];
    
    newSpecials[20] = 3; // Bomb special at position 20
    removedSpecials[25] = 3; // Remove a special at position 25
    
    StartCoroutine(PlaySpecialTileEffects(newSpecials, removedSpecials));
  }

  [ContextMenu("Test Rainbow Special Effect")]
  public void TestRainbowSpecialEffect() {
    Debug.Log("[UI] Testing Rainbow special effect...");
    int[] newSpecials = new int[64];
    int[] removedSpecials = new int[64];
    
    newSpecials[30] = 4; // Rainbow special at position 30
    removedSpecials[35] = 4; // Remove a special at position 35
    
    StartCoroutine(PlaySpecialTileEffects(newSpecials, removedSpecials));
  }

  [ContextMenu("Test All Special Effects")]
  public void TestAllSpecialEffects() {
    Debug.Log("[UI] Testing all special tile effects...");
    int[] newSpecials = new int[64];
    int[] removedSpecials = new int[64];
    
    // Add all types of specials
    newSpecials[0] = 1;   // Row special
    newSpecials[10] = 2;  // Col special
    newSpecials[20] = 3;  // Bomb special
    newSpecials[30] = 4;  // Rainbow special
    
    // Remove some specials
    removedSpecials[5] = 1;   // Remove row special
    removedSpecials[15] = 2;  // Remove col special
    removedSpecials[25] = 3;  // Remove bomb special
    removedSpecials[35] = 4;  // Remove rainbow special
    
    StartCoroutine(PlaySpecialTileEffects(newSpecials, removedSpecials));
  }

  // Simple tile swap animation
  public void AnimateTileSwap(int[] matchedIndices) {
    if (matchedIndices == null || matchedIndices.Length == 0)
    {
      Debug.Log("[UI] AnimateTileSwap: No matched indices provided");
      return;
    }

    // Create animation request with current pending data
    AnimationRequest request = new AnimationRequest(
      (int[])matchedIndices.Clone(),
      pendingNewColors != null ? (int[])pendingNewColors.Clone() : null,
      pendingNewSpecials != null ? (int[])pendingNewSpecials.Clone() : null
    );

    // Add to queue
    animationQueue.Enqueue(request);
    Debug.Log($"[UI] AnimateTileSwap: Queued animation for {matchedIndices.Length} matched tiles: [{string.Join(", ", matchedIndices)}] (Queue size: {animationQueue.Count})");

    // Start processing queue if not already processing
    if (!isProcessingAnimationQueue)
    {
      StartCoroutine(ProcessAnimationQueue());
    }
  }

  // AI swap animation - shows the swap first, then the match removal
  public void AnimateAISwap(Vector2Int a, Vector2Int b, int[] matchedIndices)
  {
    if (matchedIndices == null || matchedIndices.Length == 0)
    {
      Debug.Log("[UI] AnimateAISwap: No matched indices provided");
      return;
    }

    Debug.Log($"[UI] AnimateAISwap: Starting AI swap animation from ({a.x},{a.y}) to ({b.x},{b.y}) for {matchedIndices.Length} matched tiles");

    // Create animation request with current pending data and swap coordinates
    AnimationRequest request = new AnimationRequest(
      (int[])matchedIndices.Clone(),
      pendingNewColors != null ? (int[])pendingNewColors.Clone() : null,
      pendingNewSpecials != null ? (int[])pendingNewSpecials.Clone() : null,
      a, b
    );

    // Add to queue
    animationQueue.Enqueue(request);
    Debug.Log($"[UI] AnimateAISwap: Queued AI swap animation (Queue size: {animationQueue.Count})");

    // Start processing queue if not already processing
    if (!isProcessingAnimationQueue)
    {
      StartCoroutine(ProcessAnimationQueue());
    }
  }

  // Check if animation is currently running
  public bool IsAnimating() {
    return isProcessingAnimationQueue || animationQueue.Count > 0;
  }

  // Check if we have pending board data that needs to be applied
  public bool HasPendingBoardData()
  {
    return pendingNewColors != null;
  }

  private IEnumerator ProcessAnimationQueue()
  {
    isProcessingAnimationQueue = true;
    Debug.Log($"[UI] ProcessAnimationQueue: Starting to process {animationQueue.Count} animations");

    while (animationQueue.Count > 0)
    {
      AnimationRequest request = animationQueue.Dequeue();
      Debug.Log($"[UI] ProcessAnimationQueue: Processing animation for {request.matchedIndices.Length} tiles (Queue remaining: {animationQueue.Count})");

      // Process this animation
      if (request.isAISwap && request.swapA.HasValue && request.swapB.HasValue)
      {
        Debug.Log($"[UI] ProcessAnimationQueue: Processing AI swap animation from ({request.swapA.Value.x},{request.swapA.Value.y}) to ({request.swapB.Value.x},{request.swapB.Value.y})");
        // AI swap animation - show swap first, then match removal
        yield return StartCoroutine(AISwapAnimation(request.swapA.Value, request.swapB.Value, request.matchedIndices, request.newColors, request.newSpecials));
      }
      else
      {
        Debug.Log("[UI] ProcessAnimationQueue: Processing regular match removal animation");
        // Regular match removal animation
        yield return StartCoroutine(SimpleTileSwapAnimation(request.matchedIndices, request.newColors, request.newSpecials));
      }

      // Update board after each animation completes (for cascading waves)
      // The board data is already stored in the animation request, so we don't need to check HasPendingBoardData
      Debug.Log("[UI] ProcessAnimationQueue: Animation completed, board should be updated by the animation");

      // Small delay between animations
      yield return new WaitForSeconds(0.2f);
    }

    isProcessingAnimationQueue = false;
    Debug.Log("[UI] ProcessAnimationQueue: Finished processing all animations");

    // Final board update after all animations complete
    if (pendingNewColors != null)
    {
      Debug.Log("[UI] ProcessAnimationQueue: Final board update after animations complete");
      UpdateBoardAfterAnimation();
    }
  }

  private IEnumerator SimpleTileSwapAnimation(int[] matchedIndices, int[] newColors = null, int[] newSpecials = null)
  {
    Debug.Log($"[UI] SimpleTileSwapAnimation: Starting animation for {matchedIndices.Length} tiles");

    // Step 1: Highlight matched tiles briefly (make them brighter)
    Debug.Log("[UI] SimpleTileSwapAnimation: Step 1 - Highlighting tiles");
    foreach (int index in matchedIndices) {
      if (index >= 0 && index < tiles.Length && tiles[index] != null) {
        // Make the tile brighter to highlight it
        Color currentColor = tiles[index].color;
        tiles[index].color = new Color(1f, 1f, 1f, currentColor.a);
        Debug.Log($"[UI] SimpleTileSwapAnimation: Highlighted tile at index {index}");
      }
    }
    yield return new WaitForSeconds(0.3f);

    // Step 2: Smooth fade out matched tiles
    Debug.Log("[UI] SimpleTileSwapAnimation: Step 2 - Smooth fade out");
    float fadeDuration = 0.6f; // Longer fade duration for smoother effect
    float elapsed = 0f;

    // Store original colors for smooth fade
    Color[] originalColors = new Color[matchedIndices.Length];
    for (int i = 0; i < matchedIndices.Length; i++)
    {
      int index = matchedIndices[i];
      if (index >= 0 && index < tiles.Length && tiles[index] != null)
      {
        originalColors[i] = tiles[index].color;
      }
    }

    // Smooth fade out animation
    while (elapsed < fadeDuration)
    {
      float progress = elapsed / fadeDuration;
      float smoothProgress = Mathf.SmoothStep(0f, 1f, progress);

      for (int i = 0; i < matchedIndices.Length; i++)
      {
        int index = matchedIndices[i];
        if (index >= 0 && index < tiles.Length && tiles[index] != null)
        {
          Color originalColor = originalColors[i];
          float newAlpha = Mathf.Lerp(1f, 0f, smoothProgress);
          tiles[index].color = new Color(originalColor.r, originalColor.g, originalColor.b, newAlpha);
        }
      }

      elapsed += Time.deltaTime;
      yield return null;
    }

    // Ensure tiles are completely transparent
    foreach (int index in matchedIndices) {
      if (index >= 0 && index < tiles.Length && tiles[index] != null) {
        Color currentColor = tiles[index].color;
        tiles[index].color = new Color(currentColor.r, currentColor.g, currentColor.b, 0f);
      }
    }

    yield return new WaitForSeconds(0.1f); // Brief pause after fade

    // Step 3: Update board with new colors AFTER animation completes
    if (newColors != null)
    {
      Debug.Log($"[UI] SimpleTileSwapAnimation: Updating board with {newColors.Length} new colors immediately");
      // Update board immediately with the provided data
      for (int i = 0; i < newColors.Length && i < tiles.Length; i++)
      {
        if (newColors[i] >= 0)
        {
          tiles[i].sprite = GetSpriteForColorIndex(newColors[i]);
          tiles[i].color = Color.white;

          if (newSpecials != null && i < newSpecials.Length && newSpecials[i] > 0)
          {
            UpdateSpecialOverlay(i, newSpecials[i]);
          }
          else if (specialOverlays[i] != null)
          {
            specialOverlays[i].sprite = null;
            specialOverlays[i].color = Color.clear;
          }
        }
      }
    }
    else
    {
      // Fallback to using pending data
      UpdateBoardAfterAnimation();
    }
  }

  private IEnumerator AISwapAnimation(Vector2Int a, Vector2Int b, int[] matchedIndices, int[] newColors = null, int[] newSpecials = null)
  {
    Debug.Log($"[UI] AISwapAnimation: Starting AI swap animation from ({a.x},{a.y}) to ({b.x},{b.y})");

    // Step 1: Show the AI swap animation (like a player dragging)
    yield return StartCoroutine(AnimateAITileSwap(a, b));

    // Step 2: Wait a moment to show the swapped state
    yield return new WaitForSeconds(0.3f);

    // Step 3: Show the match removal animation
    yield return StartCoroutine(SimpleTileSwapAnimation(matchedIndices, newColors, newSpecials));
  }

  private IEnumerator AnimateAITileSwap(Vector2Int a, Vector2Int b)
  {
    Debug.Log($"[UI] AnimateAITileSwap: Animating AI swap from ({a.x},{a.y}) to ({b.x},{b.y})");

    int indexA = a.y * Width + a.x;
    int indexB = b.y * Width + b.x;

    if (indexA >= tiles.Length || indexB >= tiles.Length)
    {
      Debug.LogWarning("[UI] AnimateAITileSwap: Invalid tile indices");
      yield break;
    }

    Image tileA = tiles[indexA];
    Image tileB = tiles[indexB];

    if (tileA == null || tileB == null)
    {
      Debug.LogWarning("[UI] AnimateAITileSwap: Null tile references");
      yield break;
    }

    Debug.Log($"[UI] AnimateAITileSwap: Creating drag objects for tiles at indices {indexA} and {indexB}");

    // Store original positions
    Vector3 originalPosA = tileA.rectTransform.anchoredPosition;
    Vector3 originalPosB = tileB.rectTransform.anchoredPosition;

    Debug.Log($"[UI] AnimateAITileSwap: Original positions - A: {originalPosA}, B: {originalPosB}");

    // Hide the original tiles during animation
    Color originalColorA = tileA.color;
    Color originalColorB = tileB.color;
    tileA.color = new Color(originalColorA.r, originalColorA.g, originalColorA.b, 0f); // Transparent
    tileB.color = new Color(originalColorB.r, originalColorB.g, originalColorB.b, 0f); // Transparent

    // Create drag objects for the swap animation
    GameObject dragObjectA = CreateDragObject(tileA, originalPosA);
    GameObject dragObjectB = CreateDragObject(tileB, originalPosB);

    Debug.Log($"[UI] AnimateAITileSwap: Created drag objects, starting animation");

    // Animate the swap
    float duration = 0.5f;
    float elapsed = 0f;

    while (elapsed < duration)
    {
      float progress = elapsed / duration;
      float smoothProgress = Mathf.SmoothStep(0f, 1f, progress);

      // Move tile A to position B
      dragObjectA.GetComponent<RectTransform>().anchoredPosition =
        Vector3.Lerp(originalPosA, originalPosB, smoothProgress);

      // Move tile B to position A
      dragObjectB.GetComponent<RectTransform>().anchoredPosition =
        Vector3.Lerp(originalPosB, originalPosA, smoothProgress);

      elapsed += Time.deltaTime;
      yield return null;
    }

    Debug.Log($"[UI] AnimateAITileSwap: Animation completed, cleaning up drag objects");

    // Clean up drag objects
    Destroy(dragObjectA);
    Destroy(dragObjectB);

    // Restore original tiles' visibility
    tileA.color = originalColorA;
    tileB.color = originalColorB;

    // Actually swap the tiles in the board
    SwapTilesImmediately(a, b);

    Debug.Log($"[UI] AnimateAITileSwap: Completed AI swap animation");
  }

  private GameObject CreateDragObject(Image sourceTile, Vector3 position)
  {
    GameObject dragObject = new GameObject("AIDragObject", typeof(RectTransform), typeof(Image));
    dragObject.transform.SetParent(gridRoot, false);

    var dragImage = dragObject.GetComponent<Image>();
    dragImage.sprite = sourceTile.sprite;
    // Make sure the drag object is fully visible (alpha = 1)
    Color dragColor = sourceTile.color;
    dragImage.color = new Color(dragColor.r, dragColor.g, dragColor.b, 1f);
    dragImage.raycastTarget = false;

    var dragRectTransform = dragObject.GetComponent<RectTransform>();
    dragRectTransform.sizeDelta = new Vector2(cellSize, cellSize);
    dragRectTransform.anchoredPosition = position;
    dragRectTransform.localScale = Vector3.one * 1.1f; // Slightly larger

    dragObject.transform.SetAsLastSibling();

    return dragObject;
  }

  // Update board with specific new data
  private void UpdateBoardWithNewData(int[] newColors, int[] newSpecials)
  {
    Debug.Log("[UI] Updating board with new tiles");

    // Update all tiles immediately
    for (int i = 0; i < newColors.Length && i < tiles.Length; i++)
    {
      if (newColors[i] >= 0)
      {
        tiles[i].sprite = GetSpriteForColorIndex(newColors[i]);
        tiles[i].color = Color.white;

        if (newSpecials != null && i < newSpecials.Length && newSpecials[i] > 0)
        {
          UpdateSpecialOverlay(i, newSpecials[i]);
        }
        else if (specialOverlays[i] != null)
        {
          specialOverlays[i].sprite = null;
          specialOverlays[i].color = Color.clear;
        }
      }
    }

    Debug.Log("[UI] Board update completed");
  }

  // Store new board data for later use
  private int[] pendingNewColors;
  private int[] pendingNewSpecials;

  public void StoreNewBoardData(int[] newColors, int[] newSpecials)
  {
    Debug.Log($"[UI] StoreNewBoardData: Storing {newColors?.Length ?? 0} new colors and {newSpecials?.Length ?? 0} new specials");
    pendingNewColors = newColors != null ? (int[])newColors.Clone() : null;
    pendingNewSpecials = newSpecials != null ? (int[])newSpecials.Clone() : null;
    Debug.Log($"[UI] StoreNewBoardData: Stored successfully - pendingNewColors is now " + (pendingNewColors != null ? "not null" : "null"));
  }

  // Test method for tile swap animation
  [ContextMenu("Test Tile Swap Animation")]
  public void TestTileSwapAnimation() {
    Debug.Log("[UI] Testing tile swap animation...");
    
    // Create test data
    int[] matchedIndices = { 0, 1, 2, 8, 9, 10, 16, 17, 18 }; // 3x3 match
    
    // Start animation with current board state
    AnimateTileSwap(matchedIndices);
  }

  // Show only the swap of the 2 tiles (not the full board update)
  public void ShowTileSwap(int[] newColors, int w, int h, int[] newSpecials) {
    if (newColors == null) return;
    
    // Find which tiles changed (comparing with current board)
    for (int i = 0; i < newColors.Length && i < tiles.Length; i++) {
      if (newColors[i] >= 0) {
        // Check if this tile actually changed
        int currentColor = GetCurrentTileColor(i);
        if (currentColor != newColors[i]) {
          // This tile changed - update it immediately
          tiles[i].sprite = GetSpriteForColorIndex(newColors[i]);
          tiles[i].color = Color.white;
          
          // Update special overlay if needed
          if (newSpecials != null && i < newSpecials.Length && newSpecials[i] > 0) {
            UpdateSpecialOverlay(i, newSpecials[i]);
          } else if (specialOverlays[i] != null) {
            specialOverlays[i].sprite = null;
            specialOverlays[i].color = Color.clear;
          }
        }
      }
    }
  }

  // Show ONLY the swap of the 2 tiles, not the full board update
  public void ShowOnlyTileSwap(int[] newColors, int w, int h, int[] newSpecials) {
    if (newColors == null) return;
    
    // For now, we'll just show the current board state
    // The actual swap animation will be handled by the server
    // This method is a placeholder for when we have the intermediate board state
    
    Debug.Log("[UI] ShowOnlyTileSwap called - this should show only the 2 swapped tiles");
    
    // Don't update anything yet - let the animation handle the visual effects
    // The board will be updated after the animation completes
  }

  // Immediately swap two tiles visually (before sending to server)
  public void SwapTilesImmediately(Vector2Int a, Vector2Int b) {
    if (a.x < 0 || a.x >= Width || a.y < 0 || a.y >= Height ||
        b.x < 0 || b.x >= Width || b.y < 0 || b.y >= Height) {
      Debug.LogWarning("[UI] Invalid tile positions for swap");
      return;
    }
    
    int indexA = a.y * Width + a.x;
    int indexB = b.y * Width + b.x;
    
    if (indexA >= tiles.Length || indexB >= tiles.Length) {
      Debug.LogWarning("[UI] Tile indices out of bounds");
      return;
    }
    
    // Swap the sprites and colors of the two tiles
    Sprite tempSprite = tiles[indexA].sprite;
    Color tempColor = tiles[indexA].color;
    
    tiles[indexA].sprite = tiles[indexB].sprite;
    tiles[indexA].color = tiles[indexB].color;
    
    tiles[indexB].sprite = tempSprite;
    tiles[indexB].color = tempColor;
    
    // Also swap special overlays if they exist
    if (specialOverlays != null && indexA < specialOverlays.Length && indexB < specialOverlays.Length) {
      Sprite tempSpecialSprite = specialOverlays[indexA]?.sprite;
      Color tempSpecialColor = specialOverlays[indexA]?.color ?? Color.clear;
      
      if (specialOverlays[indexA] != null) {
        specialOverlays[indexA].sprite = specialOverlays[indexB]?.sprite;
        specialOverlays[indexA].color = specialOverlays[indexB]?.color ?? Color.clear;
      }
      
      if (specialOverlays[indexB] != null) {
        specialOverlays[indexB].sprite = tempSpecialSprite;
        specialOverlays[indexB].color = tempSpecialColor;
      }
    }
    
    Debug.Log($"[UI] Immediately swapped tiles at ({a.x},{a.y}) and ({b.x},{b.y})");
  }

  // Get the current color of a tile (helper method)
  private int GetCurrentTileColor(int index) {
    if (index < 0 || index >= tiles.Length || tiles[index] == null) return -1;
    if (spriteManager == null) return -1;
    
    // Try to find the color by comparing with individual sprite fields
    if (tiles[index].sprite == spriteManager.redTileSprite) return 0;
    if (tiles[index].sprite == spriteManager.blueTileSprite) return 1;
    if (tiles[index].sprite == spriteManager.greenTileSprite) return 2;
    if (tiles[index].sprite == spriteManager.yellowTileSprite) return 3;
    if (tiles[index].sprite == spriteManager.purpleTileSprite) return 4;
    
    return -1; // Unknown color
  }

  // Get the current board state as an array of color indices
  public int[] GetCurrentBoardState() {
    int[] boardState = new int[tiles.Length];
    
    for (int i = 0; i < tiles.Length; i++) {
      boardState[i] = GetCurrentTileColor(i);
    }
    
    return boardState;
  }

  // Revert the last swap by swapping the tiles back
  public void RevertLastSwap(Vector2Int a, Vector2Int b) {
    Debug.Log($"[UI] Reverting swap: ({a.x},{a.y}) <-> ({b.x},{b.y})");
    
    // Get the indices for the two positions
    int indexA = a.y * Width + a.x;
    int indexB = b.y * Width + b.x;
    
    if (indexA >= 0 && indexA < tiles.Length && indexB >= 0 && indexB < tiles.Length) {
      // Swap the sprites back
      Sprite tempSprite = tiles[indexA].sprite;
      tiles[indexA].sprite = tiles[indexB].sprite;
      tiles[indexB].sprite = tempSprite;
      
      // Swap special overlays if they exist
      if (specialOverlays[indexA] != null && specialOverlays[indexB] != null) {
        Sprite tempSpecial = specialOverlays[indexA].sprite;
        specialOverlays[indexA].sprite = specialOverlays[indexB].sprite;
        specialOverlays[indexB].sprite = tempSpecial;
      }
      
      Debug.Log("[UI] Swap reverted successfully");
    } else {
      Debug.LogWarning($"[UI] Invalid indices for swap revert: {indexA}, {indexB}");
    }
  }

  // Drag and drop methods
  private void OnBeginDrag(int x, int y) {
    if (IsAnimating()) return; // Don't allow dragging during animations

    Debug.Log($"[UI] Begin drag at ({x}, {y})");
    dragStart = new Vector2Int(x, y);
    isDragging = true;
    dragDirection = null; // Reset direction
    currentDragDistance = 0f; // Reset drag distance
    
    // Get the tile being dragged
    int index = y * Width + x;
    if (index >= 0 && index < tiles.Length) {
      draggedTile = tiles[index];

      // Make the original tile invisible during drag
      draggedTile.color = new Color(draggedTile.color.r, draggedTile.color.g, draggedTile.color.b, 0f);

      // Also make the special overlay invisible if it exists
      Image specialOverlay = specialOverlays[index];
      if (specialOverlay != null && specialOverlay.sprite != null)
      {
        specialOverlay.color = new Color(specialOverlay.color.r, specialOverlay.color.g, specialOverlay.color.b, 0f);
      }

      // Create a drag object that follows the mouse
      dragObject = new GameObject("DragObject", typeof(RectTransform), typeof(Image));
      dragObject.transform.SetParent(gridRoot.parent, false); // Parent to canvas, not grid
      
      var dragImage = dragObject.GetComponent<Image>();
      dragImage.sprite = draggedTile.sprite;
      dragImage.color = new Color(draggedTile.color.r, draggedTile.color.g, draggedTile.color.b, 1f); // Full opacity
      dragImage.raycastTarget = false; // Don't block raycasts
      
      var dragRectTransform = dragObject.GetComponent<RectTransform>();
      dragRectTransform.sizeDelta = new Vector2(cellSize, cellSize);
      dragRectTransform.localScale = Vector3.one * 1.1f; // Slightly larger

      // If there's a special overlay, create a second drag object for it
      if (specialOverlay != null && specialOverlay.sprite != null)
      {
        GameObject specialDragObject = new GameObject("SpecialDragObject", typeof(RectTransform), typeof(Image));
        specialDragObject.transform.SetParent(gridRoot.parent, false);

        var specialDragImage = specialDragObject.GetComponent<Image>();
        specialDragImage.sprite = specialOverlay.sprite;
        specialDragImage.color = new Color(specialOverlay.color.r, specialOverlay.color.g, specialOverlay.color.b, 1f);
        specialDragImage.raycastTarget = false;

        var specialDragRectTransform = specialDragObject.GetComponent<RectTransform>();
        specialDragRectTransform.sizeDelta = new Vector2(cellSize, cellSize);
        specialDragRectTransform.localScale = Vector3.one * 1.1f;

        // Position it at the same position as the main drag object
        specialDragRectTransform.anchoredPosition = dragRectTransform.anchoredPosition;
        specialDragObject.transform.SetAsLastSibling(); // Bring to front

        // Store reference to special drag object
        dragObject.name = "DragObject_WithSpecial";
        specialDragObject.transform.SetParent(dragObject.transform, false); // Parent to main drag object
      }

      // Position it at the same screen position as the original tile
      Vector3 screenPos = RectTransformUtility.WorldToScreenPoint(Camera.main, draggedTile.rectTransform.position);
      Vector2 localPos;
      RectTransformUtility.ScreenPointToLocalPointInRectangle(
          gridRoot.parent as RectTransform, screenPos, Camera.main, out localPos);
      dragRectTransform.anchoredPosition = localPos;
      
      dragObject.transform.SetAsLastSibling(); // Bring to front
    }
  }

  private void OnDrag(BaseEventData data) {
    if (!isDragging || dragObject == null || dragStart == null) return;
    
    // Get the pointer data
    var pointerData = data as PointerEventData;
    if (pointerData == null) return;
    
    // Get the original tile position in the same coordinate system as drag object
    Vector3 originalScreenPos = RectTransformUtility.WorldToScreenPoint(Camera.main, draggedTile.rectTransform.position);
    Vector2 originalPos;
    RectTransformUtility.ScreenPointToLocalPointInRectangle(
        gridRoot.parent as RectTransform, originalScreenPos, Camera.main, out originalPos);
    
    // Calculate drag vector from original position
    Vector2 localPoint;
    if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
        gridRoot.parent as RectTransform, pointerData.position, pointerData.pressEventCamera, out localPoint)) {
      
      Vector2 dragVector = localPoint - originalPos;
      float dragDistance = dragVector.magnitude;
      
      // If we haven't determined direction yet and we've moved enough
      if (dragDirection == null && dragDistance > dragThreshold) {
        // Determine the primary direction (horizontal or vertical)
        if (Mathf.Abs(dragVector.x) > Mathf.Abs(dragVector.y)) {
          // Horizontal drag
          dragDirection = new Vector2Int(dragVector.x > 0 ? 1 : -1, 0);
        } else {
          // Vertical drag
          dragDirection = new Vector2Int(0, dragVector.y > 0 ? 1 : -1);
        }
        
        Debug.Log($"[UI] Drag direction determined: ({dragDirection.Value.x}, {dragDirection.Value.y})");
      }
      
      // Calculate the new position
      Vector2 newPos = originalPos;
      
      if (dragDirection != null) {
        // We have a direction - constrain to that direction
        float maxDistance = cellSize + spacing; // Distance to next tile
        
        // Project the drag vector onto the determined direction
        float projectedDistance = Vector2.Dot(dragVector, (Vector2)dragDirection.Value);
        float clampedDistance = Mathf.Clamp(projectedDistance, 0, maxDistance);
        
        // Apply the constrained movement
        newPos = originalPos + (Vector2)dragDirection.Value * clampedDistance;
      } else {
        // Before direction is determined, allow small movement in any direction
        newPos = originalPos + Vector2.ClampMagnitude(dragVector, dragThreshold);
      }
      
      // Update drag object position
      dragObject.GetComponent<RectTransform>().anchoredPosition = newPos;
      
      // Store the current drag distance for the 50% threshold check
      currentDragDistance = Vector2.Distance(newPos, originalPos);

      // Check if we've reached the 50% threshold and should show the swap preview
      float dragMaxDistance = cellSize + spacing;
      float minRequiredDistance = dragMaxDistance * 0.5f; // 50% threshold

      if (dragDirection != null && currentDragDistance >= minRequiredDistance)
      {
        // Show swap preview - move neighbor tile to original position
        if (neighborTile == null)
        {
          // Calculate the neighbor position
          Vector2Int neighborPos = dragStart.Value + new Vector2Int(
            dragDirection.Value.x != 0 ? dragDirection.Value.x : 0,
            dragDirection.Value.y != 0 ? -dragDirection.Value.y : 0 // Convert screen Y to grid Y
          );

          // Check if neighbor position is valid
          if (neighborPos.x >= 0 && neighborPos.x < Width && neighborPos.y >= 0 && neighborPos.y < Height)
          {
            int neighborIndex = neighborPos.y * Width + neighborPos.x;
            if (neighborIndex >= 0 && neighborIndex < tiles.Length)
            {
              neighborTile = tiles[neighborIndex];
              neighborOriginalPosition = neighborTile.rectTransform.anchoredPosition;

              // Animate neighbor tile sliding to the original position
              if (neighborSlideCoroutine != null)
              {
                StopCoroutine(neighborSlideCoroutine);
              }
              neighborSlideCoroutine = StartCoroutine(AnimateNeighborSlide(
                neighborTile,
                neighborOriginalPosition,
                draggedTile.rectTransform.anchoredPosition,
                0.15f // Quick animation
              ));
              Debug.Log($"[UI] Showing swap preview: neighbor sliding to original position");
            }
          }
        }
      }
      else
      {
        // Reset swap preview if we're below threshold
        if (neighborTile != null)
        {
          // Animate neighbor tile sliding back to original position
          if (neighborSlideCoroutine != null)
          {
            StopCoroutine(neighborSlideCoroutine);
          }
          neighborSlideCoroutine = StartCoroutine(AnimateNeighborSlide(
            neighborTile,
            neighborTile.rectTransform.anchoredPosition,
            neighborOriginalPosition,
            0.15f // Quick animation
          ));
          neighborTile = null;
          Debug.Log($"[UI] Hiding swap preview: neighbor sliding back to original position");
        }
      }
    }
  }

  private void OnEndDrag(int x, int y) {
    if (!isDragging || dragStart == null) return;
    
    Debug.Log($"[UI] End drag at ({x}, {y}) from ({dragStart.Value.x}, {dragStart.Value.y})");
    
    // Destroy the drag object
    if (dragObject != null) {
      Destroy(dragObject);
      dragObject = null;
    }

    // Restore the original tile's visibility
    if (draggedTile != null)
    {
      draggedTile.color = new Color(draggedTile.color.r, draggedTile.color.g, draggedTile.color.b, 1f);

      // Also restore the special overlay visibility if it exists
      int draggedIndex = dragStart.Value.y * Width + dragStart.Value.x;
      if (draggedIndex >= 0 && draggedIndex < specialOverlays.Length)
      {
        Image specialOverlay = specialOverlays[draggedIndex];
        if (specialOverlay != null && specialOverlay.sprite != null)
        {
          specialOverlay.color = new Color(specialOverlay.color.r, specialOverlay.color.g, specialOverlay.color.b, 1f);
        }
      }
    }

    // Reset neighbor tile position if it was moved for preview
    if (neighborTile != null)
    {
      // Stop any ongoing animation and instantly reset position
      if (neighborSlideCoroutine != null)
      {
        StopCoroutine(neighborSlideCoroutine);
        neighborSlideCoroutine = null;
      }
      neighborTile.rectTransform.anchoredPosition = neighborOriginalPosition;
      neighborTile = null;
    }

    // Check if we have a valid drag direction and sufficient distance
    if (dragDirection != null) {
      // Convert screen drag direction to grid direction
      Vector2Int gridDirection;
      
      if (dragDirection.Value.x != 0) {
        // Horizontal drag - X direction is the same
        gridDirection = new Vector2Int(dragDirection.Value.x, 0);
      } else {
        // Vertical drag - Y direction is inverted (screen Y up = grid Y down)
        gridDirection = new Vector2Int(0, -dragDirection.Value.y);
      }
      
      // Calculate the target position based on grid direction
      Vector2Int endPos = dragStart.Value + gridDirection;
      
      Debug.Log($"[UI] Screen direction: ({dragDirection.Value.x}, {dragDirection.Value.y}) -> Grid direction: ({gridDirection.x}, {gridDirection.y})");
      
      // Check if the target position is within bounds
      if (endPos.x >= 0 && endPos.x < Width && endPos.y >= 0 && endPos.y < Height) {
        // Check if drag distance is at least 50% of the tile distance
        float maxDistance = cellSize + spacing;
        float minRequiredDistance = maxDistance * 0.5f; // 50% threshold
        
        Debug.Log($"[UI] Drag distance: {currentDragDistance:F1} / {minRequiredDistance:F1} ({(currentDragDistance/minRequiredDistance)*100:F0}%)");
        
        if (currentDragDistance >= minRequiredDistance) {
          // Valid adjacent swap - trigger the swap
          Debug.Log($"[UI] Valid constrained drag swap: ({dragStart.Value.x},{dragStart.Value.y}) -> ({endPos.x},{endPos.y})");
          
          // Find the ColyseusConnector and trigger the swap
          var connector = FindObjectOfType<ColyseusConnector>();
          if (connector != null) {
            connector.SendSwap(dragStart.Value, endPos);
          }
        } else {
          Debug.Log($"[UI] Drag cancelled: insufficient distance ({currentDragDistance:F1} < {minRequiredDistance:F1})");
        }
      } else {
        Debug.Log($"[UI] Invalid drag: target position out of bounds");
      }
    } else {
      Debug.Log($"[UI] Invalid drag: insufficient distance or no clear direction");
    }
    
    // Reset drag state
    isDragging = false;
    dragStart = null;
    dragDirection = null;
    draggedTile = null;
  }

  // Call this after animation completes to update the board with falling animation
  public void UpdateBoardAfterAnimation()
  {
    Debug.Log("[UI] UpdateBoardAfterAnimation called - pendingNewColors is " + (pendingNewColors != null ? "not null" : "null"));
    if (pendingNewColors != null) {
      Debug.Log("[UI] Starting AnimateTilesFalling coroutine");
      StartCoroutine(AnimateTilesFalling());
    }
    else
    {
      Debug.LogWarning("[UI] UpdateBoardAfterAnimation: No pending new colors to update with!");
    }
  }

  // Animate neighbor tile sliding to swap position
  private IEnumerator AnimateNeighborSlide(Image tile, Vector3 fromPos, Vector3 toPos, float duration = 0.2f)
  {
    float elapsed = 0f;

    while (elapsed < duration)
    {
      elapsed += Time.deltaTime;
      float t = elapsed / duration;

      // Use smooth curve for natural movement
      float smoothT = Mathf.SmoothStep(0f, 1f, t);

      tile.rectTransform.anchoredPosition = Vector3.Lerp(fromPos, toPos, smoothT);

      yield return null;
    }

    // Ensure final position is exact
    tile.rectTransform.anchoredPosition = toPos;
  }

  // Animate tiles falling from above
  private IEnumerator AnimateTilesFalling() {
    Debug.Log("[UI] AnimateTilesFalling: Starting board update with " + (pendingNewColors?.Length ?? 0) + " new colors");

    // Update all tiles immediately
    for (int i = 0; i < pendingNewColors.Length && i < tiles.Length; i++) {
      if (pendingNewColors[i] >= 0) {
        tiles[i].sprite = GetSpriteForColorIndex(pendingNewColors[i]);
        tiles[i].color = Color.white;
        
        if (pendingNewSpecials != null && i < pendingNewSpecials.Length && pendingNewSpecials[i] > 0) {
          UpdateSpecialOverlay(i, pendingNewSpecials[i]);
        } else if (specialOverlays[i] != null) {
          specialOverlays[i].sprite = null;
          specialOverlays[i].color = Color.clear;
        }
      }
    }
    
    // Clear pending data
    pendingNewColors = null;
    pendingNewSpecials = null;

    Debug.Log("[UI] AnimateTilesFalling: Board update completed");

    yield break;
  }
}

