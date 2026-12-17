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
/// Style: red and gold Aztec temple theme. The game over screen, temple shop
/// and in-run HUD text are restyled to match when the scene loads (their scene
/// objects aren't edited, so there are no merge conflicts in Main.unity).
///
/// The existing distance counter (DistanceUI) is left as-is.
/// </summary>
public class GameUI : MonoBehaviour
{
    // True on first launch and after "Main Menu"; false after PLAY so that
    // GameOverManager's "Start New Run" (a scene reload) skips the menu.
    private static bool showMenuOnLoad = true;

    // Red and gold temple palette.
    private readonly Color goldColor = new Color(1f, 0.8f, 0.25f);          // trim, title, PLAY button
    private readonly Color goldHover = new Color(1f, 0.89f, 0.52f);         // PLAY button hover
    private readonly Color paleGold = new Color(1f, 0.91f, 0.7f);           // secondary text
    private readonly Color deepRed = new Color(0.31f, 0.07f, 0.07f);        // text on gold
    private readonly Color panelColor = new Color(0.42f, 0.1f, 0.1f);       // panels, secondary buttons
    private readonly Color grooveColor = new Color(0.64f, 0.18f, 0.18f);    // grooves, hover, pyramid step
    private readonly Color overlayColor = new Color(0.06f, 0.01f, 0.01f, 0.55f);
    private readonly Color textColor = Color.white;
    private readonly Color32 titleOutlineColor = new Color32(60, 10, 10, 255);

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
    private readonly List<RectTransform> teammateButtons = new List<RectTransform>();

    // Outlines can only be added to text that has been shown at least once,
    // so outlines for hidden screens wait here until that screen appears.
    private readonly List<(TMP_Text text, float width, Color32 color)> pendingOutlines =
        new List<(TMP_Text text, float width, Color32 color)>();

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

        // A restyle problem should never stop the menu from working.
        try
        {
            OutlineRunHudText();
            RestyleGameOver();
            RestyleTempleShop();
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("GameUI: couldn't restyle a teammate screen: " + e.Message);
        }

        if (player != null)
            player.OnPlayerDied += HandlePlayerDied;

        if (showMenuOnLoad)
            OpenMenu();
        else
            StartRun();
    }

    void Update()
    {
        AnimateUI();
        ApplyPendingOutlines();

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

            menuGroup.alpha = ease;
            titleRect.anchoredPosition = new Vector2(0f, Mathf.Lerp(TitleY + 140f, TitleY, ease));

            float pulse = 1f + 0.025f * Mathf.Sin(t * 2f);
            titleRect.localScale = new Vector3(pulse, pulse, 1f);
        }

        Vector2 mouse = Mouse.current != null
            ? Mouse.current.position.ReadValue()
            : new Vector2(-9999f, -9999f);

        foreach (RectTransform b in AllHoverButtons())
        {
            if (b == null || !b.gameObject.activeInHierarchy)
                continue;

            bool over = RectTransformUtility.RectangleContainsScreenPoint(b, mouse, null);
            float s = Mathf.MoveTowards(b.localScale.x, over ? 1.07f : 1f, Time.unscaledDeltaTime * 1.5f);
            b.localScale = new Vector3(s, s, 1f);
        }
    }

    void ApplyPendingOutlines()
    {
        for (int i = pendingOutlines.Count - 1; i >= 0; i--)
        {
            var pending = pendingOutlines[i];

            if (pending.text == null)
            {
                pendingOutlines.RemoveAt(i);
                continue;
            }

            if (!pending.text.isActiveAndEnabled)
                continue;

            pending.text.outlineWidth = pending.width;
            pending.text.outlineColor = pending.color;
            pendingOutlines.RemoveAt(i);
        }
    }

    IEnumerable<RectTransform> AllHoverButtons()
    {
        foreach (RectTransform b in hoverButtons)
            yield return b;
        foreach (RectTransform b in teammateButtons)
            yield return b;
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
        menuGroup.alpha = 0f;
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

    // ------------------------------------------------------------ restyle teammates' screens
    // These screens live in the shared scene. Instead of editing the scene file,
    // we find their objects when the game starts and recolor them here.

    // Only adds dark outlines; colors and panels stay the way the team made them.
    void OutlineRunHudText()
    {
        GameObject hud = GameObject.Find("EffectsCanvas");
        if (hud == null)
            return;

        foreach (TMP_Text text in hud.GetComponentsInChildren<TMP_Text>(true))
            pendingOutlines.Add((text, 0.2f, new Color32(20, 12, 4, 255)));
    }

    void RestyleGameOver()
    {
        if (gameOver == null || gameOver.gameOverPanel == null)
            return;

        Transform panel = gameOver.gameOverPanel.transform;

        Image background = gameOver.gameOverPanel.GetComponent<Image>();
        if (background != null)
            background.color = new Color(panelColor.r * 0.4f, panelColor.g * 0.4f, panelColor.b * 0.4f, 0.6f);

        StyleTitle(FindText(panel, "GameOverTitle"));

        TMP_Text subtitle = FindText(panel, "GameOverSubtitle");
        if (subtitle != null)
        {
            subtitle.color = paleGold;
            subtitle.fontStyle = FontStyles.Italic;
        }

        AddDarkOutline(FindText(panel, "RunCoinsText"));
        TMP_Text total = FindText(panel, "TotalCoinsText");
        if (total != null)
        {
            total.color = goldColor;
            AddDarkOutline(total);
        }

        StyleTeammateButton(gameOver.startNewRunButton, true);
        StyleTeammateButton(gameOver.continueRunButton, false);
        StyleTeammateButton(gameOver.templeOfBlessingsButton, false);
    }

    void RestyleTempleShop()
    {
        TempleManager temple = FindAnyObjectByType<TempleManager>();
        if (temple == null || temple.templePanel == null)
            return;

        Transform panel = temple.templePanel.transform;

        Image background = temple.templePanel.GetComponent<Image>();
        if (background != null)
            background.color = new Color(panelColor.r * 0.36f, panelColor.g * 0.36f, panelColor.b * 0.36f, 1f);

        StyleTitle(FindText(panel, "TempleTitle"));

        TMP_Text subtitle = FindText(panel, "TempleSubtitle");
        if (subtitle != null)
            subtitle.color = paleGold;

        TMP_Text balance = FindText(panel, "TempleBalanceText");
        if (balance != null)
        {
            balance.color = goldColor;
            AddDarkOutline(balance);
        }

        // Each blessing card becomes a gold-edged panel; its Buy button becomes a gold button.
        foreach (Transform child in panel)
        {
            if (!child.name.EndsWith("Card"))
                continue;

            StyleCard(child as RectTransform);

            foreach (Button buy in child.GetComponentsInChildren<Button>(true))
                StyleTeammateButton(buy, true);
        }

        StyleTeammateButton(temple.templeBackButton, false);
    }

    static TMP_Text FindText(Transform parent, string childName)
    {
        Transform t = parent.Find(childName);
        return t != null ? t.GetComponent<TMP_Text>() : null;
    }

    void StyleTitle(TMP_Text title)
    {
        if (title == null)
            return;

        title.color = goldColor;
        title.characterSpacing = 6f;
        pendingOutlines.Add((title, 0.18f, titleOutlineColor));
    }

    void AddDarkOutline(TMP_Text text)
    {
        if (text == null)
            return;

        pendingOutlines.Add((text, 0.15f, new Color32(30, 6, 6, 255)));
    }

    // Card's own image becomes the trim edge; a new fill goes behind its content.
    void StyleCard(RectTransform card)
    {
        if (card == null)
            return;

        Image edge = card.GetComponent<Image>();
        if (edge != null)
        {
            edge.sprite = null;
            edge.color = goldColor;
        }

        RectTransform fill = CreateRect("Fill", card, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = Vector2.one;
        fill.offsetMin = new Vector2(3f, 3f);
        fill.offsetMax = new Vector2(-3f, -3f);
        fill.SetAsFirstSibling(); // draw behind the card's title, description and button

        Image inner = fill.gameObject.AddComponent<Image>();
        inner.color = panelColor;
        inner.raycastTarget = false;
        CreateFrame(fill, 6f, 2f, grooveColor);

        foreach (TMP_Text t in card.GetComponentsInChildren<TMP_Text>(true))
        {
            if (t.GetComponentInParent<Button>() != null)
                continue; // button labels are styled with the button

            if (t.name.EndsWith("Title"))
                AddDarkOutline(t);
            else
                t.color = paleGold;
        }
    }

    // Same look as our own buttons: the button's image becomes the edge,
    // and a new tinted "face" goes inside it behind the label.
    void StyleTeammateButton(Button button, bool primary)
    {
        if (button == null)
            return;

        Color face = primary ? goldColor : panelColor;
        Color faceHover = primary ? goldHover : grooveColor;
        Color edge = primary ? deepRed : goldColor;
        Color labelColor = primary ? deepRed : paleGold;

        RectTransform rt = (RectTransform)button.transform;

        Image edgeImage = button.GetComponent<Image>();
        if (edgeImage != null)
        {
            edgeImage.sprite = null;
            edgeImage.color = edge;
        }

        RectTransform faceRect = CreateRect("Face", rt, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        faceRect.anchorMin = Vector2.zero;
        faceRect.anchorMax = Vector2.one;
        faceRect.offsetMin = new Vector2(3f, 3f);
        faceRect.offsetMax = new Vector2(-3f, -3f);
        faceRect.SetAsFirstSibling(); // behind the label

        Image faceImage = faceRect.gameObject.AddComponent<Image>();
        faceImage.color = Color.white; // tinted by the ColorBlock below
        faceImage.raycastTarget = false;
        CreateFrame(faceRect, 5f, 2f, primary ? new Color(deepRed.r, deepRed.g, deepRed.b, 0.35f) : grooveColor);

        ColorBlock colors = button.colors;
        colors.normalColor = face;
        colors.highlightedColor = faceHover;
        colors.selectedColor = face;
        colors.pressedColor = new Color(face.r * 0.75f, face.g * 0.75f, face.b * 0.75f, 1f);
        colors.disabledColor = new Color(face.r, face.g, face.b, 0.45f);
        colors.colorMultiplier = 1f;
        button.colors = colors;
        button.targetGraphic = faceImage;

        foreach (TMP_Text label in button.GetComponentsInChildren<TMP_Text>(true))
        {
            label.color = labelColor;
            label.characterSpacing = 3f;
        }

        teammateButtons.Add(rt);

        if (button.GetComponent<ButtonSounds>() == null)
        button.gameObject.AddComponent<ButtonSounds>();
        
    }

    // ------------------------------------------------------------ UI building

    void BuildUI()
    {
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
        hudBestText.outlineWidth = 0.2f;
        hudBestText.outlineColor = new Color32(20, 12, 4, 255);

        // ---- Game Over extras
        RectTransform resultContent = CreatePanel("ResultPanel", root, top, new Vector2(0, -30), new Vector2(900, 150), 3f);
        resultPanel = resultContent.parent.gameObject;
        CreateFrame(resultContent, 6f, 2f, grooveColor);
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

        // Gold-edged red panel with a stepped-pyramid crown on top.
        RectTransform panel = CreatePanel("MenuPanel", menu, center, new Vector2(0, -10), new Vector2(1040, 880), 4f);
        CreateFrame(panel, 14f, 3f, grooveColor);
        CreateCornerDiamonds(panel, 32f, 22f);
        CreateStepPyramid(menu, 430f);

        TMP_Text title = CreateText("Title", menu, "AZTEC DASH", 130,
            center, new Vector2(0, TitleY), new Vector2(940, 160), goldColor, FontStyles.Bold);
        // Shrink to fit the panel instead of overflowing it.
        title.enableAutoSizing = true;
        title.fontSizeMin = 70f;
        title.fontSizeMax = 130f;
        title.outlineWidth = 0.18f;
        title.outlineColor = titleOutlineColor;
        title.characterSpacing = 6f;
        titleRect = title.rectTransform;

        CreateText("Subtitle", menu, "Outrun the temple. Go the distance.", 38,
            center, new Vector2(0, 205), new Vector2(950, 55), paleGold, FontStyles.Italic);

        menuBestText = CreateText("BestText", menu, "BEST DISTANCE: --", 52,
            center, new Vector2(0, 100), new Vector2(950, 70), paleGold, FontStyles.Bold);

        menuCoinsText = CreateText("CoinsText", menu, "COINS: 0", 38,
            center, new Vector2(0, 40), new Vector2(950, 55), goldColor, FontStyles.Bold);

        CreateButton("PlayButton", menu, "PLAY",
            center, new Vector2(0, -70), new Vector2(520, 110), 64, StartRun, true);

        CreateButton("QuitButton", menu, "QUIT",
            center, new Vector2(0, -200), new Vector2(520, 86), 42, QuitGame, false);

        CreateText("Controls", menu,
            "A / D  change lanes & turn     SPACE  jump     S  slide\nPress ENTER to start", 28,
            center, new Vector2(0, -345), new Vector2(950, 90),
            new Color(paleGold.r, paleGold.g, paleGold.b, 0.75f), FontStyles.Normal);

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
        // Primary = solid gold with dark red text (PLAY). Secondary = red with a gold edge.
        Color face = primary ? goldColor : panelColor;
        Color faceHover = primary ? goldHover : grooveColor;
        Color edge = primary ? deepRed : goldColor;
        Color labelColor = primary ? deepRed : paleGold;
        const float border = 3f;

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

        CreateFrame(faceRect, 5f, 2f, primary ? new Color(deepRed.r, deepRed.g, deepRed.b, 0.35f) : grooveColor);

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
        rt.gameObject.AddComponent<ButtonSounds>();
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
        Image edge = CreateImage(name, parent, anchor, pos, size, goldColor);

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

    // Three stacked steps sitting on top of the panel, like a temple roof.
    void CreateStepPyramid(Transform parent, float baseY)
    {
        Vector2 c = new Vector2(0.5f, 0.5f);
        float[] widths = { 820f, 560f, 300f };
        Color[] colors = { goldColor, grooveColor, goldColor };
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
