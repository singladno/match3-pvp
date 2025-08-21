using UnityEditor;
using UnityEngine;

public static class DebugMoveMenu
{
    // Меняет (rowA,colA) <-> (rowB,colB) — 1‑индексация для удобства.
    // По умолчанию — (1,3)<->(2,3), как в наших тестах.
    [MenuItem("Tools/Match3/Debug/Send DebugMove (1,3)<->(2,3) and Print AfterCollapse")]
    public static void SendSampleAndPrint()
    {
        SendSwap(1,3, 2,3);
    }

    public static void SendSwap(int rowA, int colA, int rowB, int colB)
    {
        var net = GameObject.FindObjectOfType<ColyseusConnector>();
        var board = GameObject.FindObjectOfType<BoardView>();
        if (net == null) { Debug.LogWarning("[DebugMove] ColyseusConnector not found in scene."); return; }
        if (board == null || board.Data == null) { Debug.LogWarning("[DebugMove] Board not ready; press Play and wait."); return; }

        var a = new int[]{ colA-1, rowA-1 }; // to [x,y]
        var b = new int[]{ colB-1, rowB-1 };
        net.SendDebugMove(a, b);
        Debug.Log($"[DebugMove] Sent ({rowA},{colA})<->({rowB},{colB}). Waiting for DebugAfterCollapse...");
    }
}
