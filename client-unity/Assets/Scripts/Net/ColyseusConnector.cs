using UnityEngine;
using Colyseus;
using System.Threading.Tasks;
using NetDto;
using UnityEngine.UI;
using Colyseus.Schema;
using System.Linq;
using System.Collections.Generic;

public class ColyseusConnector : MonoBehaviour {
  [Header("Server")]
  public string endpoint = "ws://localhost:3000";
  public string roomName = "match";

  [Header("Refs")]
  public BoardView boardView;
  public Text statusLabel;
  public Text scoreLabel;

  private ColyseusClient client;
  private ColyseusRoom<NoState> room;

  private string mySeat = "?";
  private int w, h;
  private string currentBoardHash = "";
  private bool aiEnabled = true;
  private bool isMyTurn = false;

  async void Start() {
    SetStatus("Connecting...");
    await ConnectAndJoin();
  }

  private void SetStatus(string s) { if (statusLabel) statusLabel.text = s; Debug.Log("[NET] " + s); }

  private async Task ConnectAndJoin() {
    try {
      client = new ColyseusClient(endpoint);
      room = await client.JoinOrCreate(roomName);

      room.OnMessage<MatchReadyMsg>("MatchReady", OnMatchReady);
      room.OnMessage<TurnStartMsg>("TurnStart", OnTurnStart);
      room.OnMessage<SwapResultMsg>("SwapResult", OnSwapResult);
      room.OnMessage<BoardUpdateMsg>("BoardUpdate", OnBoardUpdate);
      room.OnMessage<MoveSummaryMsg>("MoveSummary", OnMoveSummary);
      room.OnMessage<MatchStatusMsg>("MatchStatus", OnMatchStatus);

      room.OnMessage<DebugAfterCollapseMsg>("DebugAfterCollapse", OnDebugAfterCollapse);
      room.OnLeave += (code) => SetStatus("Disconnected (" + code + ")");
      room.OnError += (code, msg) => SetStatus("Room error " + code + ": " + msg);

      SetStatus("Joined. Waiting for opponent…");
    } catch (System.Exception ex) {
      SetStatus("Connect error: " + ex.GetType().Name + " — " + ex.Message);
      Debug.LogException(ex);
    }
  }

  void OnMatchReady(MatchReadyMsg m) {
    mySeat = m.you;
    w = m.size.w; h = m.size.h;
    currentBoardHash = m.boardHash;
    isMyTurn = (mySeat == "A"); // Player A goes first
    
    // Debug: check received data
    int boardColorsLength = (m.boardColors != null) ? m.boardColors.Length : 0;
    Debug.Log(string.Format("[NET] MatchReady received - boardColors length: {0}", boardColorsLength));
    if (m.boardColors != null && m.boardColors.Length > 0) {
      string firstColors = "";
      for (int i = 0; i < Mathf.Min(10, m.boardColors.Length); i++) {
        if (i > 0) firstColors += ", ";
        firstColors += m.boardColors[i].ToString();
      }
      Debug.Log(string.Format("[NET] First 10 colors: {0}", firstColors));
    }
    
    if (boardView) boardView.SetBoard(m.boardColors, w, h, m.boardSpecials);
    UpdateScore(m.score);
    Debug.Log(string.Format("[NET] MatchReady score: {0}", m.score));
    
    string firstRow = "";
    for (int i = 0; i < w; i++) {
      if (i > 0) firstRow += ",";
      firstRow += Map(m.boardColors[i]);
    }
    Debug.Log(string.Format("[NET] MatchReady you={0} size={1}x{2} firstRow={3} hash={4}", mySeat, w, h, firstRow, currentBoardHash));
    
    SetStatus(string.Format("Ready. You are {0}. {1}", mySeat, (isMyTurn ? "Your turn!" : "AI's turn...")));
  }

  void OnTurnStart(TurnStartMsg m) {
    bool myTurn = (m.player == mySeat);
    isMyTurn = myTurn;
    Debug.Log($"[NET] TurnStart: player={m.player}, mySeat={mySeat}, isMyTurn={isMyTurn}");
    SetStatus(myTurn ? "Your turn" : "AI's turn");
  }

  void OnSwapResult(SwapResultMsg m) {
    Debug.Log($"[NET] SwapResult ok={m.ok}");
    if (!m.ok) {
      // Invalid move - revert the visual swap
      if (boardView != null && lastSwapA.HasValue && lastSwapB.HasValue) {
        boardView.RevertLastSwap(lastSwapA.Value, lastSwapB.Value);
      }
      
      // Clear the stored swap coordinates
      lastSwapA = null;
      lastSwapB = null;
      boardBeforeSwap = null;
      
      SetStatus("Invalid move - no match!");
      return;
    }
    
    // Valid move - clear the stored swap coordinates since we don't need to revert
    lastSwapA = null;
    lastSwapB = null;
  }

  void OnBoardUpdate(BoardUpdateMsg m) {
    w = m.size.w; h = m.size.h;
    currentBoardHash = m.hash;

    Debug.Log($"[NET] OnBoardUpdate received: removed={m.removed}, wave={m.wave}, isMyTurn={isMyTurn}, hasStoredSwap={boardBeforeSwap != null}");

    // Only animate if this is the first wave of a move (wave == 1)
    // This prevents excessive animations during cascading matches
    bool shouldAnimate = m.wave == 1 && m.removed > 0;

    // For AI moves, we need to show the swap animation too
    // Since we don't know the exact swap coordinates, we'll simulate the swap effect
    // AI moves are detected when we have removed tiles but no stored swap data
    // OR when we're not in our turn (AI's turn)
    if (boardView && shouldAnimate && (boardBeforeSwap == null || !isMyTurn))
    {
      Debug.Log($"[NET] AI move detected - showing swap animation for {m.removed} removed tiles (wave {m.wave})");

      // Store the current board state before the AI move
      int[] boardBeforeAIMove = boardView.GetCurrentBoardState();

      // First, try to detect which tiles were swapped by comparing board states
      Vector2Int? aiSwapA = null;
      Vector2Int? aiSwapB = null;

      // Look for exactly two tiles that changed positions (swapped)
      List<Vector2Int> changedTiles = new List<Vector2Int>();
      for (int y = 0; y < h; y++)
      {
        for (int x = 0; x < w; x++)
        {
          int index = y * w + x;
          if (index < boardBeforeAIMove.Length && index < m.boardColors.Length)
          {
            if (boardBeforeAIMove[index] >= 0 && m.boardColors[index] >= 0 &&
                boardBeforeAIMove[index] != m.boardColors[index])
            {
              // This tile changed color - it might be part of a swap
              changedTiles.Add(new Vector2Int(x, y));
            }
          }
        }
      }

      // If we found exactly 2 changed tiles, they were likely swapped
      if (changedTiles.Count == 2)
      {
        aiSwapA = changedTiles[0];
        aiSwapB = changedTiles[1];

        // Verify they are adjacent (valid swap)
        int dx = Mathf.Abs(aiSwapA.Value.x - aiSwapB.Value.x);
        int dy = Mathf.Abs(aiSwapA.Value.y - aiSwapB.Value.y);
        bool isAdjacent = (dx == 1 && dy == 0) || (dx == 0 && dy == 1);

        if (isAdjacent)
        {
          Debug.Log($"[NET] AI swap detected: ({aiSwapA.Value.x},{aiSwapA.Value.y}) <-> ({aiSwapB.Value.x},{aiSwapB.Value.y})");
        }
        else
        {
          Debug.Log($"[NET] AI swap detected but tiles are not adjacent - ignoring");
          aiSwapA = null;
          aiSwapB = null;
        }
      }
      else
      {
        Debug.Log($"[NET] Could not detect AI swap - found {changedTiles.Count} changed tiles");
      }

      // Use the actual removed indices from the server if available
      int[] matchedIndices = m.removedIndices ?? new int[0];

      Debug.Log($"[NET] Server sent {matchedIndices.Length} removed indices: [{string.Join(", ", matchedIndices)}]");
      Debug.Log($"[NET] m.removedIndices is null: {m.removedIndices == null}");

      // If server didn't send removedIndices, use the stored board state to find matched tiles
      if (matchedIndices.Length == 0)
      {
        Debug.Log("[NET] No removedIndices from server, using board comparison approach for AI move");
        matchedIndices = new int[m.removed];
        int matchIndex = 0;

        // Find tiles that exist in the old board but are removed in the new board
        for (int i = 0; i < boardBeforeAIMove.Length && matchIndex < m.removed; i++)
        {
          if (boardBeforeAIMove[i] >= 0 && (i >= m.boardColors.Length || m.boardColors[i] < 0))
          {
            // This tile existed in old board but is removed in new board
            matchedIndices[matchIndex] = i;
            matchIndex++;
          }
        }

        // If we didn't find enough removed tiles, look for tiles that changed color
        if (matchIndex < m.removed)
        {
          for (int i = 0; i < boardBeforeAIMove.Length && matchIndex < m.removed; i++)
          {
            if (boardBeforeAIMove[i] >= 0 && i < m.boardColors.Length &&
                boardBeforeAIMove[i] != m.boardColors[i] && m.boardColors[i] >= 0)
            {
              // This tile changed color (it was part of a match)
              matchedIndices[matchIndex] = i;
              matchIndex++;
            }
          }
        }

        Debug.Log($"[NET] Board comparison for AI: Found {matchIndex} matched tiles: [{string.Join(", ", matchedIndices)}]");
      }

      // Store the new board data for later
      boardView.StoreNewBoardData(m.boardColors, m.boardSpecials);

      // If we detected a swap, show the swap animation first
      if (aiSwapA.HasValue && aiSwapB.HasValue)
      {
        Debug.Log($"[NET] Showing AI swap animation: ({aiSwapA.Value.x},{aiSwapA.Value.y}) <-> ({aiSwapB.Value.x},{aiSwapB.Value.y})");
        boardView.AnimateAISwap(aiSwapA.Value, aiSwapB.Value, matchedIndices);
      }
      else
      {
        // Fallback to just showing the match removal animation
        boardView.AnimateTileSwap(matchedIndices);
      }

      // Clear the stored swap data after the first wave
      boardBeforeSwap = null;
      lastSwapA = null;
      lastSwapB = null;

      // Don't update the board immediately - let the animation handle the final state
      return; // Exit early, don't call SetBoardWithWave
    }

    // For player moves (when we have stored swap data from drag and drop)
    if (boardView && shouldAnimate && boardBeforeSwap != null)
    {
      Debug.Log($"[NET] Player move - using stored swap data for {m.removed} removed tiles (wave {m.wave})");

      // Use the actual removed indices from the server if available
      int[] matchedIndices = m.removedIndices ?? new int[0];
      
      Debug.Log($"[NET] Server sent {matchedIndices.Length} removed indices: [{string.Join(", ", matchedIndices)}]");
      Debug.Log($"[NET] m.removedIndices is null: {m.removedIndices == null}");

      // If server didn't send removedIndices, use the stored board state to find matched tiles
      if (matchedIndices.Length == 0)
      {
        Debug.Log("[NET] No removedIndices from server, using board comparison approach");
        matchedIndices = new int[m.removed];
        int matchIndex = 0;
        
        // Get the current board state (after the swap)
        int[] currentBoard = boardView.GetCurrentBoardState();
        
        // Find tiles that exist in the old board but are removed in the new board
        for (int i = 0; i < boardBeforeSwap.Length && matchIndex < m.removed; i++) {
          if (boardBeforeSwap[i] >= 0 && (i >= m.boardColors.Length || m.boardColors[i] < 0)) {
            // This tile existed in old board but is removed in new board
            matchedIndices[matchIndex] = i;
            matchIndex++;
          }
        }
        
        // If we didn't find enough removed tiles, look for tiles that changed color
        if (matchIndex < m.removed) {
          for (int i = 0; i < boardBeforeSwap.Length && matchIndex < m.removed; i++) {
            if (boardBeforeSwap[i] >= 0 && i < m.boardColors.Length && 
                boardBeforeSwap[i] != m.boardColors[i] && m.boardColors[i] >= 0) {
              // This tile changed color (it was part of a match)
              matchedIndices[matchIndex] = i;
              matchIndex++;
            }
          }
        }
        
        Debug.Log($"[NET] Board comparison: Found {matchIndex} matched tiles: [{string.Join(", ", matchedIndices)}]");
      }
      
      // Store the new board data for later
      boardView.StoreNewBoardData(m.boardColors, m.boardSpecials);
      
      // Start the fade animation for matched tiles first
      boardView.AnimateTileSwap(matchedIndices);

      // Clear the stored swap data after the first wave
      boardBeforeSwap = null;
      lastSwapA = null;
      lastSwapB = null;

      // Don't update the board immediately - let the animation handle the final state
      return; // Exit early, don't call SetBoardWithWave
    } else {
      Debug.Log($"[NET] Using immediate update (wave {m.wave}, removed {m.removed}, shouldAnimate {shouldAnimate})");
      // Fallback to immediate update for non-matches or subsequent waves
      // But don't update if animations are running
      if (boardView)
      {
        if (!boardView.IsAnimating())
        {
          boardView.SetBoardWithWave(m.boardColors, w, h, m.wave, m.boardSpecials);
        }
        else
        {
          Debug.Log($"[NET] Animation running, storing board data for wave {m.wave}");
          boardView.StoreNewBoardData(m.boardColors, m.boardSpecials);
        }
      }
    }
    
    // Note: Wave effects are now handled by the new animation system
    // TriggerWaveEffects is no longer needed here
    
    string firstRow = "";
    for (int i = 0; i < w; i++) {
      if (i > 0) firstRow += ",";
      firstRow += Map(m.boardColors[i]);
    }
    Debug.Log($"[NET] BoardUpdate wave={m.wave} removed={m.removed} specials={m.specials} hash={currentBoardHash} firstRow={firstRow}");
  }

  void OnMoveSummary(MoveSummaryMsg m) {
    w = m.size.w; h = m.size.h;
    currentBoardHash = m.hash;
    
    Debug.Log($"[NET] OnMoveSummary received: waves={m.waves}, totalRemoved={m.totalRemoved}");

    // Don't update the board here - let the animation system handle it
    // The board will be updated after the animation completes
    if (boardView) {
      // Store the final board data for the animation to use
      boardView.StoreNewBoardData(m.boardColors, m.boardSpecials);
    }
    
    UpdateScore(m.score);
    Debug.Log(string.Format("[NET] MoveSummary score: {0}", m.score));
    
    Debug.Log($"[NET] MoveSummary waves={m.waves} scoreDelta={m.totalScoreDelta}");
    
    // Update turn status - simplified logic
    isMyTurn = !isMyTurn; // Toggle turn
    SetStatus(isMyTurn ? "Your turn!" : "AI's turn...");

    // Add a small delay to ensure animations have time to start
    StartCoroutine(DelayedBoardUpdate());
  }

  private System.Collections.IEnumerator DelayedBoardUpdate()
  {
    // Wait a short time to ensure animations have started
    yield return new WaitForSeconds(0.1f);

    // If no animations are running, update the board immediately
    if (boardView && !boardView.IsAnimating())
    {
      Debug.Log("[NET] No animations running, updating board immediately");
      // The board data should already be stored, so the animation system will handle it
    }
  }

  void OnMatchStatus(MatchStatusMsg m) {
    // Handle match status updates
    SetStatus($"Status: {m.status}");
  }

  public void SendDebugMove(int[] a /*[x,y]*/, int[] b /*[x,y]*/) {
    if (room == null) { SetStatus("Room not ready"); return; }
    room.Send("DebugMove", new { a = new { x=a[0], y=a[1] }, b = new { x=b[0], y=b[1] } });
  }

  // Store the board state before a swap
  private int[] boardBeforeSwap;
  // Store the last swap coordinates for potential revert
  private Vector2Int? lastSwapA = null;
  private Vector2Int? lastSwapB = null;

  public void SendSwap(Vector2Int a, Vector2Int b) {
    if (room == null) { SetStatus("Room not ready"); return; }
    if (!isMyTurn) { SetStatus("Not your turn!"); return; }
    
    Debug.Log($"[NET] Send Swap a=({a.x},{a.y}) b=({b.x},{b.y})");
    
    // Store the board state before the swap
    if (boardView != null) {
      boardBeforeSwap = boardView.GetCurrentBoardState();
    }
    
    // Store the swap coordinates for potential revert
    lastSwapA = a;
    lastSwapB = b;
    
    // Immediately show the visual swap before sending to server
    if (boardView != null) {
      boardView.SwapTilesImmediately(a, b);
    }
    
    // Send the move to the server
    room.Send("PlayerMove", new { a = new { x=a.x, y=a.y }, b = new { x=b.x, y=b.y } });
  }

  public void ToggleAI(bool enabled) {
    if (room == null) { SetStatus("Room not ready"); return; }
    
    aiEnabled = enabled;
    room.Send("ToggleAI", new { enabled = enabled });
    Debug.Log($"[NET] AI {(enabled ? "enabled" : "disabled")}");
    SetStatus($"AI {(enabled ? "enabled" : "disabled")}");
  }

  public bool IsMyTurn() {
    return isMyTurn;
  }

  public bool IsAIEnabled() {
    return aiEnabled;
  }

  void OnDebugAfterCollapse(DebugAfterCollapseMsg m) {
    if (!m.ok) { Debug.LogWarning("[DebugAfterCollapse] error: " + m.error); return; }
    var W = m.size.w; var H = m.size.h;
    string Map(int v){
      return v < 0 ? "·" : new[]{ "red","blue","green","yellow","purple","?6","?7","?8" }[Mathf.Clamp(v,0,7)];
    }
    Debug.Log($"[AfterCollapse] removed={m.removedCount}");
    for (int y=0;y<H;y++){
      System.Text.StringBuilder sb = new System.Text.StringBuilder($"Row {y+1}: ");
      for (int x=0;x<W;x++) sb.Append((x==0?"":", ")+Map(m.afterCollapse[y*W+x]));
      Debug.Log(sb.ToString());
    }
  }

  void UpdateScore(int score) {
    if (scoreLabel == null) return;
    scoreLabel.text = $"Score: {score}";
  }

  // Color mapping function
  public static string Map(int color) {
    return color < 0 ? "·" : new[]{ "red","blue","green","yellow","purple","?6","?7","?8" }[Mathf.Clamp(color,0,7)];
  }
}
