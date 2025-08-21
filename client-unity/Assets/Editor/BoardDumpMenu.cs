using UnityEditor;
using UnityEngine;

public static class BoardDumpMenu
{
    [MenuItem("Tools/Match3/Debug/Print Full Board")]
    public static void PrintFullBoard()
    {
        var board = GameObject.FindObjectOfType<BoardView>();
        if (board == null || board.Data == null)
        {
            Debug.LogWarning("[BoardDump] BoardView or Data is null (press Play and wait for board).");
            return;
        }

        string[] names = { "red","blue","green","yellow","purple","?6","?7","?8" };
        int W = board.Width;
        int H = board.Height;

        var fullBoard = $"[BoardDump] Board {W}x{H}:\n";
        for (int y = 0; y < H; y++)
        {
            string line = $"Row {y+1}: ";
            for (int x = 0; x < W; x++)
            {
                int c = Mathf.Clamp(board.GetColorAt(x, y), 0, names.Length-1);
                line += (x==0 ? "" : ", ") + names[c];
            }
            fullBoard += line + "\n";
        }
        Debug.Log(fullBoard);
    }
}
