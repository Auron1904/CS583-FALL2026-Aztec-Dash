using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// UI for Aztec Dash (high score HUD).
///
/// Builds its own canvas in code, so nothing has to be wired up in the scene:
/// it adds itself automatically to any scene that has a PlayerController.
///
///  - HUD: "BEST xxx m" in the top-right corner; turns gold with
///    "NEW BEST!" once the current run passes the record.
///  - Saves a new record when the player dies.
///
/// The existing distance counter (DistanceUI) is left as-is.
/// </summary>
public class GameUI : MonoBehaviour
{
    [Header("Colors")]
    public Color goldColor = new Color(1f, 0.8f, 0.25f);
    public Color textColor = Color.white;

    // Scene references (found automatically)
    private PlayerController player;

    // UI built at runtime
    private TMP_Text hudBestText;

    private bool newBestThisRun;

    // ------------------------------------------------------------ auto setup

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void RegisterSceneHook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Only gameplay scenes, and only one GameUI per scene.
        if (FindAnyObjectByType<PlayerController>() == null)
            return;

        if (FindAnyObjectByType<GameUI>() != null)
            return;

        new GameObject("GameUI").AddComponent<GameUI>();
    }

    // ------------------------------------------------------------ lifecycle

    void Start()
    {
        player = FindAnyObjectByType<PlayerController>();

        BuildUI();

        if (player != null)
            player.OnPlayerDied += HandlePlayerDied;
    }

    void Update()
    {
        UpdateHudBest();
    }

    void OnDestroy()
    {
        if (player != null)
            player.OnPlayerDied -= HandlePlayerDied;
    }

    // ------------------------------------------------------------ high score

    float CurrentDistance()
    {
        return player != null ? TrackPath.GetTravelDistance(player.transform) : 0f;
    }

    void UpdateHudBest()
    {
        if (player == null)
            return;

        // Hide during Game Over / Temple screens.
        hudBestText.gameObject.SetActive(!player.IsDead);

        int current = Mathf.FloorToInt(CurrentDistance());
        int best = HighScoreManager.BestDistance;

        // Only celebrate once there's a previous record to beat.
        if (!newBestThisRun && best > 0 && current > best)
            newBestThisRun = true;

        if (newBestThisRun)
        {
            hudBestText.text = "NEW BEST!  " + current + " m";
            hudBestText.color = goldColor;
        }
        else
        {
            hudBestText.text = best > 0 ? "BEST  " + best + " m" : "BEST  --";
            hudBestText.color = textColor;
        }
    }

    void HandlePlayerDied()
    {
        HighScoreManager.SubmitDistance(CurrentDistance());
    }

    // ------------------------------------------------------------ UI building

    void BuildUI()
    {
        // Canvas on top of the existing HUD / Game Over / Temple canvases.
        GameObject canvasGO = new GameObject("GameUICanvas",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.transform.SetParent(transform, false);

        Canvas canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        Transform root = canvasGO.transform;

        // ---- HUD: best distance
        // Top-right, under the coin counter (top-center is used by blessing popups).
        hudBestText = CreateText("HudBestText", root, "BEST  --", 36,
            new Vector2(1f, 1f), new Vector2(-30, -95), new Vector2(500, 50), textColor, FontStyles.Bold);
        hudBestText.alignment = TextAlignmentOptions.Right;
    }

    // Anchors and pivot at the same point, so "pos" is measured from that anchor.
    RectTransform CreateRect(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    TMP_Text CreateText(string name, Transform parent, string text, float fontSize,
        Vector2 anchor, Vector2 pos, Vector2 size, Color color, FontStyles style)
    {
        RectTransform rt = CreateRect(name, parent, anchor, pos, size);
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = fontSize;
        t.color = color;
        t.fontStyle = style;
        t.alignment = TextAlignmentOptions.Center;
        t.richText = true;
        t.raycastTarget = false;
        return t;
    }
}
