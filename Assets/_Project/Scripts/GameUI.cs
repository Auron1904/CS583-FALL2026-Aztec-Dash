using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using TMPro;

/// <summary>
/// Main Menu + High Score UI for Aztec Dash.
///
/// Builds its own canvas in code, so nothing has to be wired up in the scene:
/// it adds itself automatically to any scene that has a PlayerController.
///
///  - Main Menu: shown on launch (and from the Game Over "Main Menu" button).
///    Pauses the game until PLAY (or Enter) is pressed.
///  - HUD: "BEST xxx m" in the top-right corner; turns gold with
///    "NEW BEST!" once the current run passes the record.
///  - Game Over: shows this run's distance vs. the record, saves a new
///    record, and adds a "Main Menu" button under the existing buttons.
///
/// The existing distance counter (DistanceUI) is left as-is.
/// </summary>
public class GameUI : MonoBehaviour
{
    // True on first launch and after "Main Menu"; false after PLAY so that
    // GameOverManager's "Start New Run" (a scene reload) skips the menu.
    private static bool showMenuOnLoad = true;

    [Header("Colors")]
    public Color overlayColor = new Color(0.06f, 0.04f, 0.02f, 0.85f);
    public Color goldColor = new Color(1f, 0.8f, 0.25f);
    public Color buttonColor = new Color(0.52f, 0.3f, 0.1f);
    public Color buttonHoverColor = new Color(0.72f, 0.45f, 0.15f);
    public Color textColor = Color.white;

    // Scene references (found automatically)
    private PlayerController player;
    private GameOverManager gameOver;

    // UI built at runtime
    private GameObject menuPanel;
    private TMP_Text menuBestText;
    private TMP_Text menuCoinsText;
    private TMP_Text hudBestText;
    private GameObject resultPanel;
    private TMP_Text resultText;
    private GameObject mainMenuButton;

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
        gameOver = FindAnyObjectByType<GameOverManager>();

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

            Keyboard kb = Keyboard.current;
            if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
                StartRun();

            return;
        }

        UpdateHudBest();
        UpdateGameOverExtras();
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
        resultPanel.SetActive(false);
        mainMenuButton.SetActive(false);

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

    void GoToMainMenu()
    {
        showMenuOnLoad = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void ResetBest()
    {
        HighScoreManager.ResetBest();
        menuBestText.text = "BEST DISTANCE: --";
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
        int meters = Mathf.FloorToInt(CurrentDistance());
        bool isRecord = HighScoreManager.SubmitDistance(meters);
        string gold = "#" + ColorUtility.ToHtmlStringRGB(goldColor);

        if (isRecord)
        {
            resultText.text =
                "<color=" + gold + "><b>NEW HIGH SCORE!</b></color>\n" +
                "Distance: " + meters + " m";
        }
        else
        {
            resultText.text =
                "Distance: " + meters + " m\n" +
                "<color=" + gold + ">Best: " + HighScoreManager.BestDistance + " m</color>";
        }
    }

    void UpdateGameOverExtras()
    {
        bool gameOverShowing =
            gameOver != null &&
            gameOver.gameOverPanel != null &&
            gameOver.gameOverPanel.activeInHierarchy;

        resultPanel.SetActive(gameOverShowing);
        mainMenuButton.SetActive(gameOverShowing);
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
        // Above GameOverCanvas (100) and TempleCanvas (20) so our buttons get the clicks.
        canvas.sortingOrder = 500;

        CanvasScaler scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        Transform root = canvasGO.transform;
        Vector2 center = new Vector2(0.5f, 0.5f);
        Vector2 top = new Vector2(0.5f, 1f);

        // ---- HUD: best distance
        // Top-right, under the coin counter (top-center is used by blessing popups).
        hudBestText = CreateText("HudBestText", root, "BEST  --", 36,
            new Vector2(1f, 1f), new Vector2(-30, -95), new Vector2(500, 50), textColor, FontStyles.Bold);
        hudBestText.alignment = TextAlignmentOptions.Right;

        // ---- Game Over extras
        resultPanel = CreateRect("ResultPanel", root, top, new Vector2(0, -30), new Vector2(900, 150)).gameObject;
        Image resultBg = resultPanel.AddComponent<Image>();
        resultBg.color = new Color(0f, 0f, 0f, 0.55f);
        resultBg.raycastTarget = false;
        resultText = CreateText("ResultText", resultPanel.transform, "", 52,
            center, Vector2.zero, Vector2.zero, textColor, FontStyles.Normal);
        Stretch((RectTransform)resultText.transform);

        mainMenuButton = CreateButton("MainMenuButton", root, "Main Menu",
            center, new Vector2(0, -440), new Vector2(600, 90), 44, GoToMainMenu).gameObject;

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

        CreateText("Controls", menu,
            "A / D  change lanes & turn     SPACE  jump     S  slide\nPress ENTER to start", 32,
            center, new Vector2(0, -380), new Vector2(1600, 100), new Color(1f, 1f, 1f, 0.75f), FontStyles.Normal);

        CreateButton("ResetBestButton", menu, "Reset Best",
            new Vector2(1f, 0f), new Vector2(-30, 30), new Vector2(260, 60), 28, ResetBest);

        menuPanel.SetActive(false);
        resultPanel.SetActive(false);
        mainMenuButton.SetActive(false);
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
        img.color = Color.white; // tinted by the ColorBlock below

        Outline outline = rt.gameObject.AddComponent<Outline>();
        outline.effectColor = goldColor;
        outline.effectDistance = new Vector2(3f, -3f);

        Button btn = rt.gameObject.AddComponent<Button>();
        ColorBlock colors = btn.colors;
        colors.normalColor = buttonColor;
        colors.highlightedColor = buttonHoverColor;
        colors.selectedColor = buttonColor;
        colors.pressedColor = new Color(buttonColor.r * 0.7f, buttonColor.g * 0.7f, buttonColor.b * 0.7f, 1f);
        colors.colorMultiplier = 1f;
        btn.colors = colors;
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);

        TMP_Text t = CreateText("Label", rt, label, fontSize,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, textColor, FontStyles.Bold);
        Stretch((RectTransform)t.transform);

        return btn;
    }
}
