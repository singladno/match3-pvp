using UnityEngine;
using System.Collections.Generic;

[DefaultExecutionOrder(10000)]
public class BoardDebugOverlay : MonoBehaviour
{
    public BoardView board;
    public bool showCoords = true;
    public bool showColorNames = true;

    static readonly string[] ColorNames = { "red","blue","green","yellow","purple","?6","?7","?8" };

    GUIStyle _style;

    void Awake()
    {
        if (!board) board = FindObjectOfType<BoardView>();
        _style = new GUIStyle { fontSize = 16, normal = { textColor = Color.white }, alignment = TextAnchor.MiddleCenter };
    }

    void OnGUI()
    {
        if (board == null || board.Data == null) return;

        var rt = board.gridRoot ? board.gridRoot : (board.transform as RectTransform);
        if (rt == null) return;

        // get rect in screen space
        var rect = GetScreenRect(rt);
        int W = board.Width, H = board.Height;

        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                var cx = Mathf.Lerp(rect.xMin, rect.xMax, (x + 0.5f) / W);
                var cy = Mathf.Lerp(rect.yMin, rect.yMax, (y + 0.5f) / H);
                var label = "";
                if (showCoords) label += $"({y+1},{x+1})"; // rows 1..H from TOP
                if (showColorNames)
                {
                    int c = Mathf.Clamp(board.GetColorAt(x, y), 0, ColorNames.Length-1);
                    label += $" {ColorNames[c]}";
                }
                GUI.Label(new Rect(cx-60, cy-10, 120, 20), label, _style);
            }
        }
    }

    static Rect GetScreenRect(RectTransform rt)
    {
        Vector3[] corners = new Vector3[4];
        rt.GetWorldCorners(corners);
        var min = RectTransformUtility.WorldToScreenPoint(null, corners[0]);
        var max = RectTransformUtility.WorldToScreenPoint(null, corners[2]);
        // Unity GUI has (0,0) at top-left:
        float yMin = Screen.height - max.y;
        float yMax = Screen.height - min.y;
        return Rect.MinMaxRect(min.x, yMin, max.x, yMax);
    }
}
