using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public static class BootstrapScene
{
    const string ScenePath = "Assets/Scenes/Main.unity";

    static Font GetBuiltinFont()
    {
        // Newer Unity versions: LegacyRuntime.ttf is the valid builtin font
        var f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (f != null) return f;

        // Fallback for older editors
        return Resources.GetBuiltinResource<Font>("Arial.ttf");
    }

    [MenuItem("Tools/Match3/Create Test Scene (Verbose)")]
    public static void CreateTestScene()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("[Match3] CreateTestScene: Exit Play Mode before running this command.");
            return;
        }

        Debug.Log("[Match3] Creating scene...");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // Camera (2D)
        var cam = Object.FindObjectOfType<Camera>();
        if (cam == null)
        {
            var camGO = new GameObject("Main Camera", typeof(Camera));
            cam = camGO.GetComponent<Camera>();
            cam.tag = "MainCamera";
            Debug.Log("[Match3] Created Main Camera");
        }
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;

        // EventSystem
        if (Object.FindObjectOfType<EventSystem>() == null)
        {
            _ = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            Debug.Log("[Match3] Created EventSystem");
        }

        // Canvas
        var canvasGO = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        Debug.Log("[Match3] Created Canvas");

        // BoardRoot
        var boardRoot = new GameObject("BoardRoot", typeof(RectTransform));
        boardRoot.transform.SetParent(canvasGO.transform, false);
        var brt = boardRoot.GetComponent<RectTransform>();
        brt.anchorMin = new Vector2(0.5f, 0.5f);
        brt.anchorMax = new Vector2(0.5f, 0.5f);
        brt.sizeDelta = new Vector2(900, 900);
        brt.anchoredPosition = new Vector2(0, -80);

        var builtinFont = GetBuiltinFont();

        // Status (top)
        var statusGO = new GameObject("StatusText", typeof(RectTransform), typeof(Text));
        statusGO.transform.SetParent(canvasGO.transform, false);
        var srt = statusGO.GetComponent<RectTransform>();
        srt.anchorMin = new Vector2(0.5f, 1f);
        srt.anchorMax = new Vector2(0.5f, 1f);
        srt.pivot = new Vector2(0.5f, 1f);
        srt.anchoredPosition = new Vector2(0, -40);
        var st = statusGO.GetComponent<Text>();
        st.font = builtinFont;
        st.alignment = TextAnchor.MiddleCenter;
        st.fontSize = 28;
        st.text = "Status";

        // Score (bottom)
        var scoreGO = new GameObject("ScoreText", typeof(RectTransform), typeof(Text));
        scoreGO.transform.SetParent(canvasGO.transform, false);
        var crt = scoreGO.GetComponent<RectTransform>();
        crt.anchorMin = new Vector2(0.5f, 0f);
        crt.anchorMax = new Vector2(0.5f, 0f);
        crt.pivot = new Vector2(0.5f, 0f);
        crt.anchoredPosition = new Vector2(0, 40);
        var ct = scoreGO.GetComponent<Text>();
        ct.font = builtinFont;
        ct.alignment = TextAnchor.MiddleCenter;
        ct.fontSize = 28;
        ct.text = "A: 0   B: 0";

        // BoardView
        var boardViewGO = new GameObject("BoardView", typeof(RectTransform), typeof(BoardView));
        boardViewGO.transform.SetParent(canvasGO.transform, false);
        var bvrt = boardViewGO.GetComponent<RectTransform>();
        bvrt.anchorMin = new Vector2(0.5f, 0.5f);
        bvrt.anchorMax = new Vector2(0.5f, 0.5f);
        bvrt.sizeDelta = new Vector2(920, 920);
        bvrt.anchoredPosition = new Vector2(0, -80);
        var bv = boardViewGO.GetComponent<BoardView>();
        bv.gridRoot = boardRoot.GetComponent<RectTransform>();

        // Net
        var netGO = new GameObject("Net", typeof(ColyseusConnector));
        netGO.transform.SetParent(canvasGO.transform, false);
        var conn = netGO.GetComponent<ColyseusConnector>();
        conn.boardView = bv;
        conn.statusLabel = st;
        conn.scoreLabel = ct;
        conn.endpoint = "ws://localhost:3000";
        conn.roomName = "match";

        // Save + open
        System.IO.Directory.CreateDirectory("Assets/Scenes");
        bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
        if (!saved) Debug.LogError("[Match3] SaveScene failed!");
        else Debug.Log("[Match3] Saved scene at " + ScenePath);

        AssetDatabase.Refresh();
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Selection.activeObject = GameObject.Find("BoardView");
        Debug.Log("[Match3] Opened " + ScenePath + " . Ready to Play.");
    }

    [MenuItem("Tools/Match3/Open Test Scene")]
    public static void OpenTestScene()
    {
        if (!System.IO.File.Exists(ScenePath))
        {
            Debug.LogWarning("[Match3] " + ScenePath + " not found. Run 'Create Test Scene (Verbose)' first.");
            return;
        }
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Debug.Log("[Match3] Opened " + ScenePath);
    }
}
