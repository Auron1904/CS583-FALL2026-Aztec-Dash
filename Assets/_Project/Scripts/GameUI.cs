using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Main Menu + High Score UI for Aztec Dash.
///
/// Builds its own canvas in code, so nothing has to be wired up in the scene:
/// it adds itself automatically to any scene that has a PlayerController.
///
///  - Main Menu: shown on launch. Pauses the game until PLAY is pressed.
///  - HUD: "BEST xxx m" in the top-right corner; turns gold with
///    "NEW BEST!" once the current run passes the record.
///  - Saves a new record when the player dies.
///
/// The existing distance counter (DistanceUI) is left as-is.
/// </summary>
public class GameUI : MonoBehaviour
{
    // True on first launch; false after PLAY so that
    // GameOverManager's "Start New Run" (a scene reload) skips the menu.
    private static bool showMenuOnLoad = true;

    [Header("Colors")]
    public Color overlayColor = new Color(0.06f, 0.04f, 0.02f, 0.85f);
    public Color goldColor = new Color(1f, 0.8f, 0.25f);
    public Color buttonColor = new Color(0.52f, 0.3f, 0.1f);
    public Color textColor = Color.white;

    // Scene references (found automatically)
    private PlayerController player;

    // UI built at runtime
    private GameObject menuPanel;
    private TMP_Text menuBestText;
    private TMP_Text menuCoinsText;
    private TMP_Text hudBestText;

    private bool menuOpen;
    private bool newBestThisRun;

    // ------------------------------------------------------------ auto setup

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void RegisterSceneHook()
    {
        showMenuOnLoad = true;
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

        if (showMenuOnLoad)
            OpenMenu();
        else
            StartRun();
    }

    void Update()
    {
        if (menuOpen)
        {
            // GameOverManager.Start() sets timeScale back to 1, so hold it here.
            Time.timeScale = 0f;
            return;
        }

        UpdateHudBest();
    }

    void OnDestroy()
    {
        if (player != null)
            player.OnPlayerDied -= HandlePlayerDied;
    }

    // ------------------------------------------------------------ main menu

    void OpenMenu()
    {
        menuOpen = true;
        menuPanel.SetActive(true);
        hudBestText.gameObject.SetActive(false);

        int best = HighScoreManager.BestDistance;
        menuBestText.text = best > 0 ? "BEST DISTANCE: " + best + " m" : "BEST DISTANCE: --";

        int coins = CoinManager.Instance != null
            ? CoinManager.Instance.GetCoins()
            : PlayerPrefs.GetInt("TotalGoldCoins", 0);
        menuCoinsText.text = "COINS: " + coins;

        // Freeze the world and the player behind the menu.
        if (player != null)
            player.enabled = false;

        Time.timeScale = 0f;
    }

    void StartRun()
    {
        menuOpen = false;
        showMenuOnLoad = false;
        menuPanel.SetActive(false);
        hudBestText.gameObject.SetActive(true);

        if (player != null)
            player.enabled = true;

        Time.timeScale = 1f;
    }

    void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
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
        Vector2 center = new Vector2(0.5f, 0.5f);

        // ---- HUD: best distance
        // Top-right, under the coin counter (top-center is used by blessing popups).
        hudBestText = CreateText("HudBestText", root, "BEST  --", 36,
            new Vector2(1f, 1f), new Vector2(-30, -95), new Vector2(500, 50), textColor, FontStyles.Bold);
        hudBestText.alignment = TextAlignmentOptions.Right;

        // ---- Main Menu (full-screen, blocks clicks to everything behind it)
        RectTransform menuRect = CreateRect("MainMenuPanel", root, center, Vector2.zero, Vector2.zero);
        Stretch(menuRect);
        menuPanel = menuRect.gameObject;
        menuPanel.AddComponent<Image>().color = overlayColor;

        Transform menu = menuPanel.transform;

        CreateText("Title", menu, "AZTEC DASH", 150,
            center, new Vector2(0, 300), new Vector2(1600, 180), goldColor, FontStyles.Bold);

        CreateText("Subtitle", menu, "Outrun the temple. Go the distance.", 42,
            center, new Vector2(0, 195), new Vector2(1400, 60), textColor, FontStyles.Italic);

        menuBestText = CreateText("BestText", menu, "BEST DISTANCE: --", 58,
            center, new Vector2(0, 95), new Vector2(1200, 75), textColor, FontStyles.Bold);

        menuCoinsText = CreateText("CoinsText", menu, "COINS: 0", 40,
            center, new Vector2(0, 30), new Vector2(1200, 55), goldColor, FontStyles.Normal);

        CreateButton("PlayButton", menu, "PLAY",
            center, new Vector2(0, -90), new Vector2(520, 110), 64, StartRun);

        CreateButton("QuitButton", menu, "QUIT",
            center, new Vector2(0, -225), new Vector2(520, 90), 44, QuitGame);

        menuPanel.SetActive(false);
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

    void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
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

    Button CreateButton(string name, Transform parent, string label, Vector2 anchor,
        Vector2 pos, Vector2 size, float fontSize, UnityEngine.Events.UnityAction onClick)
    {
        RectTransform rt = CreateRect(name, parent, anchor, pos, size);

        Image img = rt.gameObject.AddComponent<Image>();
        img.color = buttonColor;

        Button btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);

        TMP_Text t = CreateText("Label", rt, label, fontSize,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, textColor, FontStyles.Bold);
        Stretch((RectTransform)t.transform);

        return btn;
    }
}
