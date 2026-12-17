using System.Collections.Generic;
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
/// Menu style: while the game is playing, select "GameUI" in the Hierarchy and
/// change the theme / checkboxes in the Inspector. The UI rebuilds instantly.
/// (Play-mode changes reset when you stop, so set the defaults below to keep them.)
///
/// The existing distance counter (DistanceUI) is left as-is.
/// </summary>
public class GameUI : MonoBehaviour
{
    public enum MenuTheme { StoneAndGold, JadeTemple, RedAndGold }

    // True on first launch and after "Main Menu"; false after PLAY so that
    // GameOverManager's "Start New Run" (a scene reload) skips the menu.
    private static bool showMenuOnLoad = true;

    [Header("Menu style (change while playing to preview)")]
    public MenuTheme theme = MenuTheme.RedAndGold;

    [Tooltip("Panel behind the menu with an edge, a carved inner groove and corner diamonds")]
    public bool panelBehindMenu = true;
    [Tooltip("Three stacked steps on top of the panel, like a temple roof")]
    public bool pyramidCrown = true;
    [Tooltip("Dark outline around the big title letters")]
    public bool titleOutline = true;
    [Tooltip("Title drops in when the menu opens, then gently pulses")]
    public bool titleDropInAndPulse = true;
    [Tooltip("Thin lines with diamonds above and below the main content")]
    public bool diamondBands = false;
    [Tooltip("Buttons get a colored border and an inner groove (off = flat buttons)")]
    public bool styledButtons = true;
    [Tooltip("Buttons grow slightly when the mouse is over them")]
    public bool buttonsGrowOnHover = true;
    [Tooltip("Menu fades in instead of popping up")]
    public bool menuFadesIn = true;
    [Tooltip("Lighter dark overlay so more of the jungle shows behind the menu")]
    public bool showMoreJungle = true;
    [Tooltip("Game over Distance/Best box uses the theme (off = plain dark box)")]
    public bool styledResultBox = true;
    [Tooltip("Dark outline on the in-game BEST label so it's easier to read")]
    public bool hudBestOutline = true;

    // Palette, filled in from the theme by ApplyTheme().
    private readonly Color goldColor = new Color(1f, 0.8f, 0.25f);
    private readonly Color textColor = Color.white;
    private Color overlayColor, panelColor, grooveColor, trimColor, softText, pyramidMid, bandSmall;
    private Color32 titleOutlineColor;
    private Color primaryFace, primaryHover, primaryEdge, primaryLabel;
    private Color secondaryFace, secondaryHover, secondaryEdge, secondaryLabel;

    // Scene references (found automatically)
    private PlayerController player;
    private GameOverManager gameOver;

    // UI built at runtime
    private GameObject canvasGO;
    private GameObject menuPanel;
    private TMP_Text menuBestText;
    private TMP_Text menuCoinsText;
    private TMP_Text hudBestText;
    private GameObject resultPanel;
    private TMP_Text resultText;
    private GameObject mainMenuButton;

    // Animation
    private CanvasGroup menuGroup;
    private RectTransform titleRect;
    private const float TitleY = 300f;
    private float menuOpenedAt;
    private readonly List<RectTransform> hoverButtons = new List<RectTransform>();

    private bool menuOpen;
    private bool newBestThisRun;
    private bool needsRebuild;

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

        needsRebuild = false;
    }

    // Called by the editor when a value changes in the Inspector.
    void OnValidate()
    {
        if (Application.isPlaying)
            needsRebuild = true;
    }

    void Update()
    {
        if (needsRebuild && canvasGO != null)
        {
            needsRebuild = false;
            RebuildUI();
        }

        AnimateUI();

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

    // Menu fades in, title drops in and "breathes", buttons grow under the mouse.
    // Uses unscaled time because the game is paused (timeScale 0) behind the menu.
    void AnimateUI()
    {
        float t = Time.unscaledTime;

        if (menuOpen && menuGroup != null && titleRect != null)
        {
            float k = Mathf.Clamp01((t - menuOpenedAt) / 0.6f);
            float ease = 1f - Mathf.Pow(1f - k, 3f);

            menuGroup.alpha = menuFadesIn ? ease : 1f;

            if (titleDropInAndPulse)
            {
                titleRect.anchoredPosition = new Vector2(0f, Mathf.Lerp(TitleY + 140f, TitleY, ease));
                float pulse = 1f + 0.025f * Mathf.Sin(t * 2f);
                titleRect.localScale = new Vector3(pulse, pulse, 1f);
            }
            else
            {
                titleRect.anchoredPosition = new Vector2(0f, TitleY);
                titleRect.localScale = Vector3.one;
            }
        }

        Vector2 mouse = Mouse.current != null
            ? Mouse.current.position.ReadValue()
            : new Vector2(-9999f, -9999f);

        foreach (RectTransform b in hoverButtons)
        {
            if (b == null || !b.gameObject.activeInHierarchy)
                continue;

            bool over = buttonsGrowOnHover && RectTransformUtility.RectangleContainsScreenPoint(b, mouse, null);
            float s = Mathf.MoveTowards(b.localScale.x, over ? 1.07f : 1f, Time.unscaledDeltaTime * 1.5f);
            b.localScale = new Vector3(s, s, 1f);
        }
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
        ShowMenu();

        // Freeze the world and the player behind the menu.
        if (player != null)
            player.enabled = false;

        Time.timeScale = 0f;
    }

    void ShowMenu()
    {
        menuOpenedAt = Time.unscaledTime;
        menuGroup.alpha = menuFadesIn ? 0f : 1f;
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

    // ------------------------------------------------------------ theme

    void ApplyTheme()
    {
        Color gold = goldColor;
        Color overlayTint;

        switch (theme)
        {
            case MenuTheme.StoneAndGold:
                Color darkGold = new Color(0.6f, 0.43f, 0.12f);
                Color sand = new Color(0.96f, 0.89f, 0.72f);
                Color stoneButton = new Color(0.3f, 0.24f, 0.16f);
                Color stoneHover = new Color(0.5f, 0.38f, 0.2f);

                overlayTint = new Color(0.03f, 0.02f, 0.01f);
                panelColor = new Color(0.17f, 0.14f, 0.1f);
                grooveColor = darkGold;
                titleOutlineColor = new Color32(70, 35, 5, 255);
                softText = sand;
                pyramidMid = darkGold;
                bandSmall = darkGold;
                primaryFace = stoneButton; primaryHover = stoneHover; primaryEdge = gold; primaryLabel = gold;
                secondaryFace = stoneButton; secondaryHover = stoneHover; secondaryEdge = gold; secondaryLabel = gold;
                break;

            case MenuTheme.JadeTemple:
                Color jadeDeep = new Color(0.016f, 0.204f, 0.173f);
                Color jadeDark = new Color(0.031f, 0.314f, 0.255f);
                Color jadeMid = new Color(0.059f, 0.431f, 0.337f);
                Color jadeBright = new Color(0.114f, 0.62f, 0.459f);
                Color jadeHover = new Color(0.365f, 0.792f, 0.647f);
                Color jadeLight = new Color(0.62f, 0.882f, 0.796f);

                overlayTint = new Color(0.01f, 0.05f, 0.04f);
                panelColor = jadeDark;
                grooveColor = jadeMid;
                titleOutlineColor = new Color32(4, 52, 44, 255);
                softText = jadeLight;
                pyramidMid = jadeMid;
                bandSmall = jadeLight;
                primaryFace = jadeBright; primaryHover = jadeHover; primaryEdge = gold; primaryLabel = jadeDeep;
                secondaryFace = jadeDark; secondaryHover = jadeMid; secondaryEdge = jadeLight; secondaryLabel = jadeLight;
                break;

            default: // RedAndGold
                Color deepRed = new Color(0.31f, 0.07f, 0.07f);
                Color red = new Color(0.42f, 0.1f, 0.1f);
                Color brightRed = new Color(0.64f, 0.18f, 0.18f);
                Color paleGold = new Color(1f, 0.91f, 0.7f);

                overlayTint = new Color(0.06f, 0.01f, 0.01f);
                panelColor = red;
                grooveColor = brightRed;
                titleOutlineColor = new Color32(60, 10, 10, 255);
                softText = paleGold;
                pyramidMid = brightRed;
                bandSmall = paleGold;
                primaryFace = gold; primaryHover = new Color(1f, 0.89f, 0.52f); primaryEdge = deepRed; primaryLabel = deepRed;
                secondaryFace = red; secondaryHover = brightRed; secondaryEdge = gold; secondaryLabel = paleGold;
                break;
        }

        trimColor = gold;
        overlayColor = new Color(overlayTint.r, overlayTint.g, overlayTint.b, showMoreJungle ? 0.55f : 0.85f);
    }

    // Throw the canvas away and build it again with the current theme/checkboxes.
    void RebuildUI()
    {
        string savedResult = resultText != null ? resultText.text : "";

        Destroy(canvasGO);
        hoverButtons.Clear();
        BuildUI();

        resultText.text = savedResult;

        if (menuOpen)
            ShowMenu();
        else
            hudBestText.gameObject.SetActive(player == null || !player.IsDead);
    }

    // ------------------------------------------------------------ UI building

    void BuildUI()
    {
        ApplyTheme();

        // Canvas on top of the existing HUD / Game Over / Temple canvases.
        canvasGO = new GameObject("GameUICanvas",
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
        if (hudBestOutline)
        {
            hudBestText.outlineWidth = 0.2f;
            hudBestText.outlineColor = new Color32(20, 12, 4, 255);
        }

        // ---- Game Over extras
        RectTransform resultContent;
        if (styledResultBox)
        {
            resultContent = CreatePanel("ResultPanel", root, top, new Vector2(0, -30), new Vector2(900, 150), 3f);
            resultPanel = resultContent.parent.gameObject;
            CreateFrame(resultContent, 6f, 2f, grooveColor);
        }
        else
        {
            Image plain = CreateImage("ResultPanel", root, top, new Vector2(0, -30), new Vector2(900, 150),
                new Color(0f, 0f, 0f, 0.55f));
            resultContent = plain.rectTransform;
            resultPanel = plain.gameObject;
        }
        resultText = CreateText("ResultText", resultContent, "", 52,
            center, Vector2.zero, Vector2.zero, textColor, FontStyles.Normal);
        Stretch((RectTransform)resultText.transform);

        mainMenuButton = CreateButton("MainMenuButton", root, "Main Menu",
            center, new Vector2(0, -440), new Vector2(600, 90), 44, GoToMainMenu, false).gameObject;

        // ---- Main Menu (full-screen, blocks clicks to everything behind it)
        RectTransform menuRect = CreateRect("MainMenuPanel", root, center, Vector2.zero, Vector2.zero);
        Stretch(menuRect);
        menuPanel = menuRect.gameObject;
        menuPanel.AddComponent<Image>().color = overlayColor;
        menuGroup = menuPanel.AddComponent<CanvasGroup>();

        Transform menu = menuPanel.transform;

        if (panelBehindMenu)
        {
            RectTransform panel = CreatePanel("MenuPanel", menu, center, new Vector2(0, -10), new Vector2(1040, 880), 4f);
            CreateFrame(panel, 14f, 3f, grooveColor);
            CreateCornerDiamonds(panel, 32f, 22f);
        }

        if (pyramidCrown)
            CreateStepPyramid(menu, 430f);

        TMP_Text title = CreateText("Title", menu, "AZTEC DASH", 130,
            center, new Vector2(0, TitleY), new Vector2(940, 160), goldColor, FontStyles.Bold);
        // Shrink to fit the panel instead of overflowing it.
        title.enableAutoSizing = true;
        title.fontSizeMin = 70f;
        title.fontSizeMax = 130f;
        if (titleOutline)
        {
            title.outlineWidth = 0.18f;
            title.outlineColor = titleOutlineColor;
        }
        title.characterSpacing = 6f;
        titleRect = title.rectTransform;

        CreateText("Subtitle", menu, "Outrun the temple. Go the distance.", 38,
            center, new Vector2(0, 205), new Vector2(950, 55), softText, FontStyles.Italic);

        if (diamondBands)
            CreateBand(menu, 160f, 760f);

        menuBestText = CreateText("BestText", menu, "BEST DISTANCE: --", 52,
            center, new Vector2(0, 100), new Vector2(950, 70), softText, FontStyles.Bold);

        menuCoinsText = CreateText("CoinsText", menu, "COINS: 0", 38,
            center, new Vector2(0, 40), new Vector2(950, 55), goldColor, FontStyles.Bold);

        CreateButton("PlayButton", menu, "PLAY",
            center, new Vector2(0, -70), new Vector2(520, 110), 64, StartRun, true);

        CreateButton("QuitButton", menu, "QUIT",
            center, new Vector2(0, -200), new Vector2(520, 86), 42, QuitGame, false);

        if (diamondBands)
            CreateBand(menu, -275f, 760f);

        CreateText("Controls", menu,
            "A / D  change lanes & turn     SPACE  jump     S  slide\nPress ENTER to start", 28,
            center, new Vector2(0, -345), new Vector2(950, 90),
            new Color(softText.r, softText.g, softText.b, 0.75f), FontStyles.Normal);

        CreateButton("ResetBestButton", menu, "Reset Best",
            new Vector2(1f, 0f), new Vector2(-30, 30), new Vector2(260, 60), 28, ResetBest, false);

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
        t.textWrappingMode = TextWrappingModes.NoWrap; // never break onto a second line
        return t;
    }

    Button CreateButton(string name, Transform parent, string label, Vector2 anchor,
        Vector2 pos, Vector2 size, float fontSize, UnityEngine.Events.UnityAction onClick, bool primary)
    {
        // Primary = the main action (PLAY). Secondary = everything else.
        Color face = primary ? primaryFace : secondaryFace;
        Color faceHover = primary ? primaryHover : secondaryHover;
        Color edge = styledButtons ? (primary ? primaryEdge : secondaryEdge) : face;
        Color labelColor = styledButtons ? (primary ? primaryLabel : secondaryLabel) : textColor;
        float border = styledButtons ? 3f : 0f;

        RectTransform rt = CreateRect(name, parent, anchor, pos, size);

        // Border (also the click area) with a tinted "face" inside it.
        Image edgeImage = rt.gameObject.AddComponent<Image>();
        edgeImage.color = edge;

        RectTransform faceRect = CreateRect("Face", rt, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        faceRect.anchorMin = Vector2.zero;
        faceRect.anchorMax = Vector2.one;
        faceRect.offsetMin = new Vector2(border, border);
        faceRect.offsetMax = new Vector2(-border, -border);
        Image img = faceRect.gameObject.AddComponent<Image>();
        img.color = Color.white; // tinted by the ColorBlock below
        img.raycastTarget = false;

        if (styledButtons)
            CreateFrame(faceRect, 5f, 2f, new Color(primaryLabel.r, primaryLabel.g, primaryLabel.b, 0.35f));

        Button btn = rt.gameObject.AddComponent<Button>();
        ColorBlock colors = btn.colors;
        colors.normalColor = face;
        colors.highlightedColor = faceHover;
        colors.selectedColor = face;
        colors.pressedColor = new Color(face.r * 0.75f, face.g * 0.75f, face.b * 0.75f, 1f);
        colors.colorMultiplier = 1f;
        btn.colors = colors;
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);

        TMP_Text t = CreateText("Label", rt, label, fontSize,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, labelColor, FontStyles.Bold);
        Stretch((RectTransform)t.transform);
        t.characterSpacing = 4f;

        hoverButtons.Add(rt);
        return btn;
    }

    // ------------------------------------------------------------ decoration helpers

    Image CreateImage(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color color)
    {
        RectTransform rt = CreateRect(name, parent, anchor, pos, size);
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    // Trim-colored edge with the theme's panel color inside. Returns the inner rect to put content in.
    RectTransform CreatePanel(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, float border)
    {
        Image edge = CreateImage(name, parent, anchor, pos, size, trimColor);

        RectTransform fill = CreateRect("Fill", edge.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = Vector2.one;
        fill.offsetMin = new Vector2(border, border);
        fill.offsetMax = new Vector2(-border, -border);

        Image inner = fill.gameObject.AddComponent<Image>();
        inner.color = panelColor;
        inner.raycastTarget = false;
        return fill;
    }

    // Four thin bars just inside a rect, like a groove carved into stone.
    void CreateFrame(RectTransform target, float inset, float thickness, Color color)
    {
        AddBar(target, new Vector2(0, 1), new Vector2(1, 1),
            new Vector2(inset, -inset - thickness), new Vector2(-inset, -inset), color);
        AddBar(target, new Vector2(0, 0), new Vector2(1, 0),
            new Vector2(inset, inset), new Vector2(-inset, inset + thickness), color);
        AddBar(target, new Vector2(0, 0), new Vector2(0, 1),
            new Vector2(inset, inset), new Vector2(inset + thickness, -inset), color);
        AddBar(target, new Vector2(1, 0), new Vector2(1, 1),
            new Vector2(-inset - thickness, inset), new Vector2(-inset, -inset), color);
    }

    void AddBar(RectTransform parent, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 offsetMin, Vector2 offsetMax, Color color)
    {
        GameObject go = new GameObject("Groove", typeof(RectTransform));
        go.transform.SetParent(parent, false);

        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;

        Image img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
    }

    // A thin line studded with diamonds (a simple Aztec-style band).
    void CreateBand(Transform parent, float y, float width)
    {
        Vector2 c = new Vector2(0.5f, 0.5f);
        CreateImage("BandLine", parent, c, new Vector2(0, y), new Vector2(width, 3f), grooveColor);

        int count = 12;
        for (int i = 0; i <= count; i++)
        {
            float x = -width / 2f + i * (width / count);
            bool big = i % 2 == 0;
            float size = big ? 16f : 9f;

            Image d = CreateImage("BandDiamond", parent, c, new Vector2(x, y), new Vector2(size, size),
                big ? goldColor : bandSmall);
            d.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }
    }

    // Three stacked steps sitting on top of the panel, like a temple roof.
    void CreateStepPyramid(Transform parent, float baseY)
    {
        Vector2 c = new Vector2(0.5f, 0.5f);
        float[] widths = { 820f, 560f, 300f };
        Color[] colors = { goldColor, pyramidMid, goldColor };
        const float stepHeight = 26f;

        for (int i = 0; i < widths.Length; i++)
        {
            CreateImage("PyramidStep", parent, c,
                new Vector2(0f, baseY + stepHeight / 2f + i * stepHeight),
                new Vector2(widths[i], stepHeight), colors[i]);
        }
    }

    // Gold diamonds in the four corners of a panel.
    void CreateCornerDiamonds(RectTransform target, float inset, float size)
    {
        Vector2[] corners = { new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 0), new Vector2(1, 0) };

        foreach (Vector2 corner in corners)
        {
            Vector2 pos = new Vector2(corner.x == 0 ? inset : -inset, corner.y == 0 ? inset : -inset);
            Image d = CreateImage("CornerDiamond", target, corner, pos, new Vector2(size, size), goldColor);
            d.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            d.rectTransform.anchoredPosition = pos;
            d.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }
    }
}
