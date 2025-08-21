using UnityEngine;
using UnityEditor;

public class BoardDebugMenu : MonoBehaviour {
  private bool autoDemo = false;
  private float autoDemoTimer = 0f;
  private const float AUTO_DEMO_INTERVAL = 3f;

  void Update() {
    if (autoDemo) {
      autoDemoTimer += Time.deltaTime;
      if (autoDemoTimer >= AUTO_DEMO_INTERVAL) {
        autoDemoTimer = 0f;
        MakeRandomSwap();
      }
    }
  }

  [MenuItem("Tools/Match3/Debug/Print First Row Colors")]
  public static void PrintFirstRowColors() {
    var boardView = FindObjectOfType<BoardView>();
    if (boardView != null) {
      boardView.PrintFirstRowColors();
    } else {
      Debug.LogWarning("[UI ] BoardView not found");
    }
  }

  [MenuItem("Tools/Match3/Debug/Dump Board (Colors Grid)")]
  public static void DumpBoard() {
    var boardView = FindObjectOfType<BoardView>();
    if (boardView != null) {
      boardView.DumpBoard();
    } else {
      Debug.LogWarning("[UI ] BoardView not found");
    }
  }

  [MenuItem("Tools/Match3/Debug/Make Test Swap (0,0)-(1,0)")]
  public static void MakeTestSwap1() {
    MakeTestSwap(new Vector2Int(0, 0), new Vector2Int(1, 0));
  }

  [MenuItem("Tools/Match3/Debug/Make Test Swap (0,0)-(0,1)")]
  public static void MakeTestSwap2() {
    MakeTestSwap(new Vector2Int(0, 0), new Vector2Int(0, 1));
  }

  [MenuItem("Tools/Match3/Debug/Make Test Swap (1,1)-(2,1)")]
  public static void MakeTestSwap3() {
    MakeTestSwap(new Vector2Int(1, 1), new Vector2Int(2, 1));
  }

  [MenuItem("Tools/Match3/Debug/Toggle Auto-Demo")]
  public static void ToggleAutoDemo() {
    var menu = FindObjectOfType<BoardDebugMenu>();
    if (menu == null) {
      var go = new GameObject("BoardDebugMenu");
      menu = go.AddComponent<BoardDebugMenu>();
    }
    
    menu.autoDemo = !menu.autoDemo;
    Debug.Log($"[NET] AutoDemo {(menu.autoDemo ? "enabled" : "disabled")}");
  }

  [MenuItem("Tools/Match3/Debug/Toggle AI")]
  public static void ToggleAI() {
    var connector = FindObjectOfType<ColyseusConnector>();
    if (connector != null) {
      bool currentState = connector.IsAIEnabled();
      connector.ToggleAI(!currentState);
      Debug.Log($"[NET] AI toggled to {!currentState}");
    } else {
      Debug.LogWarning("[NET] ColyseusConnector not found");
    }
  }

  [MenuItem("Tools/Match3/Debug/Show Turn Status")]
  public static void ShowTurnStatus() {
    var connector = FindObjectOfType<ColyseusConnector>();
    if (connector != null) {
      bool isMyTurn = connector.IsMyTurn();
      bool aiEnabled = connector.IsAIEnabled();
      Debug.Log($"[NET] Turn Status: MyTurn={isMyTurn} AIEnabled={aiEnabled}");
    } else {
      Debug.LogWarning("[NET] ColyseusConnector not found");
    }
  }

  private static void MakeTestSwap(Vector2Int a, Vector2Int b) {
    var connector = FindObjectOfType<ColyseusConnector>();
    if (connector != null) {
      Debug.Log($"[NET] TestSwap a=({a.x},{a.y}) b=({b.x},{b.y})");
      connector.SendSwap(a, b);
    } else {
      Debug.LogWarning("[NET] ColyseusConnector not found");
    }
  }

  private void MakeRandomSwap() {
    var boardView = FindObjectOfType<BoardView>();
    var connector = FindObjectOfType<ColyseusConnector>();
    
    if (boardView == null || connector == null || boardView.Data == null) {
      return;
    }

    // Find a valid swap
    for (int attempts = 0; attempts < 100; attempts++) {
      int x1 = Random.Range(0, boardView.Width);
      int y1 = Random.Range(0, boardView.Height);
      
      // Try adjacent positions
      Vector2Int[] adjacent = {
        new Vector2Int(x1 + 1, y1),
        new Vector2Int(x1 - 1, y1),
        new Vector2Int(x1, y1 + 1),
        new Vector2Int(x1, y1 - 1)
      };
      
      foreach (var adj in adjacent) {
        if (adj.x >= 0 && adj.x < boardView.Width && 
            adj.y >= 0 && adj.y < boardView.Height) {
          Debug.Log($"[NET] AutoDemo tick a=({x1},{y1}) b=({adj.x},{adj.y})");
          connector.SendSwap(new Vector2Int(x1, y1), adj);
          return;
        }
      }
    }
  }
}
