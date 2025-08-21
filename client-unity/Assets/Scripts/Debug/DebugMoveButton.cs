using UnityEngine;

public class DebugMoveButton : MonoBehaviour
{
    public ColyseusConnector net;
    // 1-indexed fields for inspector convenience
    public int rowA = 1, colA = 3, rowB = 2, colB = 3;

    public void Send()
    {
        if (!net) net = GameObject.FindObjectOfType<ColyseusConnector>();
        if (!net) { Debug.LogWarning("[DebugMoveButton] No connector found"); return; }
        var a = new int[]{ colA-1, rowA-1 }; // to [x,y]
        var b = new int[]{ colB-1, rowB-1 };
        net.SendDebugMove(a, b);
    }
}
