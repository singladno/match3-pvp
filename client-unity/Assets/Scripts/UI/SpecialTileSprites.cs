using UnityEngine;

public class SpecialTileSprites : MonoBehaviour {
  [Header("Generated Sprites")]
  public Sprite rowSpecialSprite;
  public Sprite colSpecialSprite;
  public Sprite bombSpecialSprite;
  public Sprite rainbowSpecialSprite;

  void Start() {
    // Generate sprites if they don't exist
    if (rowSpecialSprite == null) {
      rowSpecialSprite = CreateRowSprite();
    }
    if (colSpecialSprite == null) {
      colSpecialSprite = CreateColSprite();
    }
    if (bombSpecialSprite == null) {
      bombSpecialSprite = CreateBombSprite();
    }
    if (rainbowSpecialSprite == null) {
      rainbowSpecialSprite = CreateRainbowSprite();
    }
  }

  private Sprite CreateRowSprite() {
    // Create horizontal line sprite
    Texture2D texture = new Texture2D(64, 64);
    Color[] pixels = new Color[64 * 64];
    
    // Fill with transparent
    for (int i = 0; i < pixels.Length; i++) {
      pixels[i] = Color.clear;
    }
    
    // Draw horizontal line
    for (int x = 8; x < 56; x++) {
      for (int y = 28; y < 36; y++) {
        pixels[y * 64 + x] = Color.white;
      }
    }
    
    texture.SetPixels(pixels);
    texture.Apply();
    
    return Sprite.Create(texture, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f));
  }

  private Sprite CreateColSprite() {
    // Create vertical line sprite
    Texture2D texture = new Texture2D(64, 64);
    Color[] pixels = new Color[64 * 64];
    
    // Fill with transparent
    for (int i = 0; i < pixels.Length; i++) {
      pixels[i] = Color.clear;
    }
    
    // Draw vertical line
    for (int x = 28; x < 36; x++) {
      for (int y = 8; y < 56; y++) {
        pixels[y * 64 + x] = Color.white;
      }
    }
    
    texture.SetPixels(pixels);
    texture.Apply();
    
    return Sprite.Create(texture, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f));
  }

  private Sprite CreateBombSprite() {
    // Create bomb sprite (circle with cross)
    Texture2D texture = new Texture2D(64, 64);
    Color[] pixels = new Color[64 * 64];
    
    // Fill with transparent
    for (int i = 0; i < pixels.Length; i++) {
      pixels[i] = Color.clear;
    }
    
    // Draw circle
    int centerX = 32, centerY = 32, radius = 20;
    for (int x = 0; x < 64; x++) {
      for (int y = 0; y < 64; y++) {
        float distance = Mathf.Sqrt((x - centerX) * (x - centerX) + (y - centerY) * (y - centerY));
        if (distance <= radius) {
          pixels[y * 64 + x] = Color.white;
        }
      }
    }
    
    // Draw cross
    for (int i = 0; i < 16; i++) {
      // Horizontal line
      if (centerX - 8 + i >= 0 && centerX - 8 + i < 64) {
        pixels[centerY * 64 + (centerX - 8 + i)] = Color.black;
      }
      // Vertical line
      if (centerY - 8 + i >= 0 && centerY - 8 + i < 64) {
        pixels[(centerY - 8 + i) * 64 + centerX] = Color.black;
      }
    }
    
    texture.SetPixels(pixels);
    texture.Apply();
    
    return Sprite.Create(texture, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f));
  }

  private Sprite CreateRainbowSprite() {
    // Create rainbow sprite (multicolored circle)
    Texture2D texture = new Texture2D(64, 64);
    Color[] pixels = new Color[64 * 64];
    
    // Fill with transparent
    for (int i = 0; i < pixels.Length; i++) {
      pixels[i] = Color.clear;
    }
    
    // Draw rainbow circle
    int centerX = 32, centerY = 32, radius = 20;
    Color[] rainbowColors = {
      Color.red, Color.magenta, Color.blue, Color.cyan, Color.green, Color.yellow
    };
    
    for (int x = 0; x < 64; x++) {
      for (int y = 0; y < 64; y++) {
        float distance = Mathf.Sqrt((x - centerX) * (x - centerX) + (y - centerY) * (y - centerY));
        if (distance <= radius) {
          float angle = Mathf.Atan2(y - centerY, x - centerX);
          int colorIndex = Mathf.FloorToInt(((angle + Mathf.PI) / (2 * Mathf.PI)) * rainbowColors.Length);
          colorIndex = colorIndex % rainbowColors.Length;
          pixels[y * 64 + x] = rainbowColors[colorIndex];
        }
      }
    }
    
    texture.SetPixels(pixels);
    texture.Apply();
    
    return Sprite.Create(texture, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f));
  }
}
