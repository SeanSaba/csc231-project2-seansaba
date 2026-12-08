using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("Bespoke Generated UI Artwork")]
    [SerializeField] private Texture2D titleBackdropTex;
    [SerializeField] private Texture2D panelFrameTex;
    [SerializeField] private Texture2D buttonFrameTex;
    [SerializeField] private Texture2D bossFrameTex;
    [SerializeField] private Texture2D barFrameTex;
    [SerializeField] private Texture2D ribbonFrameTex;

    [Header("Bespoke HUD Icons")]
    [SerializeField] private Texture2D heartFullTex;
    [SerializeField] private Texture2D heartEmptyTex;
    [SerializeField] private Texture2D heartDiamondTex;
    [SerializeField] private Texture2D crystalIconTex;
    [SerializeField] private Texture2D orangeGemIconTex;
    [SerializeField] private Texture2D dashIconTex;
    [SerializeField] private Texture2D livesIconTex;

    private int playerHealth = 3;
    private int playerMaxHealth = 3;
    private int playerTempDiamondHearts = 0;
    private int playerLives = 3;
    private int crystalsCollected = 0;
    private int totalCrystals = 20;
    private int orangeGemsCollected = 0;
    private int totalOrangeGems = 1;
    private float levelTime = 0f;

    private bool showTitleScreen = true;
    private bool showPauseMenu = false;
    private bool showWinScreen = false;
    private bool showGameOverScreen = false;

    private TutorialSign activeTutorialSign;
    private string tutorialTitle = "";
    private string tutorialBody = "";
    private float toastTimer = 0f;

    // Cached bespoke 9-slice & icon Sprites
    private Font uiFont;
    private Sprite titleBackdropSpr;
    private Sprite panelFrameSpr;
    private Sprite buttonFrameSpr;
    private Sprite bossFrameSpr;
    private Sprite barFrameSpr;
    private Sprite ribbonFrameSpr;
    private Sprite heartFullSpr;
    private Sprite heartEmptySpr;
    private Sprite heartDiamondSpr;
    private Sprite whiteSpr;

    // UGUI References
    private GameObject hudRoot;
    private GameObject titlePanel;
    private GameObject pausePanel;
    private GameObject winPanel;
    private GameObject gameOverPanel;
    private GameObject tutorialBanner;
    private GameObject toastBanner;
    private GameObject bossHealthPanel;
    private Image bossHealthFill;
    private Text bossNameText;
    private GameObject bossIntroBanner;
    private CanvasGroup bossIntroGroup;
    private Text bossIntroTitleText;
    private Text bossIntroSubText;
    private bool isBossIntroActive;
    private Image bossDarknessImage;
    private Image bossLightningImage;
    private Image deathFadeImage;
    private GameObject finalDeathBanner;
    private Text finalDeathTitleText;
    private Text finalDeathSubText;
    private float bossStepVignettePulse;
    private GameObject doubleJumpBadge;
    private Text doubleJumpBadgeText;

    private Image[] heartImages;
    private Image[] diamondHeartImages;
    private Text livesText;
    private Text crystalText;
    private Text orangeGemText;
    private Image dashIconImg;
    private Image dashBarFill;
    private Text timerText;
    private Text tutorialTitleText;
    private Text tutorialBodyText;
    private Text toastText;
    private Text winStatsText;
    private Text titleMuteBtnText;
    private Text pauseMuteBtnText;
    private Text pauseFullscreenBtnText;
    private Slider titleMusicSlider;
    private Slider titleSfxSlider;
    private Slider pauseMusicSlider;
    private Slider pauseSfxSlider;
    private Text dashLabelText;
    private GameObject flightBarRow;
    private Image flightBarFill;
    private GameObject blasterBadge;
    private GameObject riftTimerBanner;
    private Text riftTimerText;
    private Text levelTagText;
    private Coroutine bossIntroCoroutine;
    private Coroutine zombieRiftBannerCoroutine;
    private bool hasSetLevelTag;

    private PlayerController cachedPlayer;

    public bool IsTitleScreenVisible => showTitleScreen;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (GameManager.SkipTitleOnNextLoad)
        {
            showTitleScreen = false;
            GameManager.SkipTitleOnNextLoad = false;
        }

        // Freeze physics/game immediately on Title Screen so zero startup collisions or sounds occur on frame 0!
        Time.timeScale = showTitleScreen ? 0f : 1f;

        LoadFont();
        PrepareSprites();
        EnsureEventSystem();
        BuildUGUI();
        RefreshPanelVisibility();
    }

    private void Start()
    {
        Time.timeScale = showTitleScreen ? 0f : 1f;
        UpdateHealthUI(playerHealth, playerMaxHealth);
        UpdateLivesUI(playerLives, 3);
        UpdateCrystalUI(crystalsCollected, totalCrystals);
        UpdateOrangeGemUI(orangeGemsCollected, totalOrangeGems);
    }

    private void Update()
    {
        SaveManager.CheckFullscreenHotkey();
        if (pauseFullscreenBtnText != null)
        {
            string expected = Screen.fullScreen ? "DISPLAY: FULLSCREEN [F11]" : "DISPLAY: WINDOWED [F11]";
            if (pauseFullscreenBtnText.text != expected) pauseFullscreenBtnText.text = expected;
        }

        if (bossStepVignettePulse > 0f)
        {
            bossStepVignettePulse = Mathf.MoveTowards(bossStepVignettePulse, 0f, Time.unscaledDeltaTime * 0.75f);
        }

        if (toastTimer > 0f)
        {
            toastTimer -= Time.unscaledDeltaTime;
            if (toastTimer <= 0f && toastBanner != null)
            {
                toastBanner.SetActive(false);
            }
        }

        if (hudRoot != null && hudRoot.activeSelf)
        {
            // Sparkling crystal shimmer animation on earned Temporary Diamond Hearts!
            if (diamondHeartImages != null && playerTempDiamondHearts > 0)
            {
                for (int d = 0; d < diamondHeartImages.Length; d++)
                {
                    if (diamondHeartImages[d] == null || !diamondHeartImages[d].gameObject.activeSelf) continue;
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5.2f + d * 1.4f);
                    float sc = Mathf.Lerp(0.98f, 1.12f, pulse);
                    diamondHeartImages[d].rectTransform.localScale = new Vector3(sc, sc, 1f);
                    diamondHeartImages[d].color = Color.Lerp(new Color(0.84f, 0.97f, 1f, 1f), Color.white, pulse);
                }
            }

            if (cachedPlayer == null)
            {
                cachedPlayer = FindAnyObjectByType<PlayerController>();
            }
            if (cachedPlayer != null && dashBarFill != null)
            {
                bool groundCooldownOnly = cachedPlayer.IsGrounded || cachedPlayer.RemainingAirDashes >= cachedPlayer.MaxAirDashes;
                bool hasDashReady = cachedPlayer.CanDoubleDash
                    ? (groundCooldownOnly ? cachedPlayer.DashCooldownProgress >= 0.99f : cachedPlayer.RemainingAirDashes > 0)
                    : (cachedPlayer.DashCooldownProgress >= 0.99f);
                float prog = cachedPlayer.CanDoubleDash
                    ? (groundCooldownOnly
                        ? cachedPlayer.DashCooldownProgress
                        : (cachedPlayer.RemainingAirDashes == 1 ? 0.55f + cachedPlayer.DashCooldownProgress * 0.45f : cachedPlayer.DashCooldownProgress))
                    : cachedPlayer.DashCooldownProgress;
                dashBarFill.fillAmount = prog;
                dashBarFill.color = hasDashReady ? new Color(0.12f, 0.96f, 1f) : new Color(0.18f, 0.54f, 0.80f);
                if (dashIconImg != null)
                {
                    dashIconImg.color = hasDashReady ? Color.white : new Color(0.55f, 0.58f, 0.65f, 0.85f);
                }
                if (dashLabelText != null)
                {
                    dashLabelText.text = cachedPlayer.CanDoubleDash ? $"2xDASH:{cachedPlayer.RemainingAirDashes}" : "DASH:";
                }
                if (flightBarRow != null)
                {
                    if (flightBarRow.activeSelf != cachedPlayer.CanFly) flightBarRow.SetActive(cachedPlayer.CanFly);
                    if (cachedPlayer.CanFly && flightBarFill != null)
                    {
                        float f = cachedPlayer.FlightFuelProgress;
                        flightBarFill.fillAmount = f;
                        flightBarFill.color = (f > 0.25f) ? new Color(1f, 0.82f, 0.24f) : new Color(1f, 0.30f, 0.22f);
                    }
                }
            }
            if (!hasSetLevelTag && levelTagText != null && GameManager.Instance != null)
            {
                levelTagText.text = GameManager.Instance.LevelDisplayName;
                hasSetLevelTag = true;
            }
        }
    }

    private void LoadFont()
    {
        uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (uiFont == null) uiFont = Font.CreateDynamicFontFromOSFont("Segoe UI", 20);
        if (uiFont == null) uiFont = Font.CreateDynamicFontFromOSFont("Arial", 20);
    }

    private void PrepareSprites()
    {
        whiteSpr = MakeWhiteSprite();
        titleBackdropSpr = TextureToSprite(titleBackdropTex);
        // 9-slice borders tuned precisely to our bespoke generated pixel-art frames!
        panelFrameSpr  = TextureToSlicedSprite(panelFrameTex,  new Vector4(76f, 72f, 76f, 72f));
        buttonFrameSpr = TextureToSlicedSprite(buttonFrameTex, new Vector4(72f, 26f, 72f, 26f));
        bossFrameSpr   = TextureToSlicedSprite(bossFrameTex,   new Vector4(104f, 62f, 104f, 62f));
        barFrameSpr    = TextureToSlicedSprite(barFrameTex,    new Vector4(96f, 24f, 96f, 24f));
        ribbonFrameSpr = TextureToSlicedSprite(ribbonFrameTex, new Vector4(84f, 24f, 84f, 24f));
        heartFullSpr    = TextureToSprite(heartFullTex);
        heartEmptySpr   = TextureToSprite(heartEmptyTex);
        heartDiamondSpr = TextureToSprite(heartDiamondTex);
    }

    private void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();
        }
    }

    private Sprite TextureToSprite(Texture2D tex)
    {
        if (tex == null) return null;
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
    }

    private Sprite TextureToSlicedSprite(Texture2D tex, Vector4 border)
    {
        if (tex == null) return null;
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
    }

    private void BuildUGUI()
    {
        GameObject canvasGo = new GameObject("GameUICanvas");
        canvasGo.transform.SetParent(transform);
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasGo.AddComponent<GraphicRaycaster>();
        Transform root = canvasGo.transform;

        Color overlayDim = new Color(0.02f, 0.03f, 0.07f, 0.78f);
        Color cyanAccent = new Color(0.18f, 0.96f, 1f);
        Color goldAccent = new Color(1f, 0.86f, 0.44f);
        Color crimsonAccent = new Color(1f, 0.28f, 0.24f);

        // ================= BOSS DARK SCARY LIGHTING & DEATH FADE (Rendered BEHIND all HUD text!) =================
        GameObject darkGo = CreateUIObject("BossDarknessVignette", root);
        StretchFull(darkGo.GetComponent<RectTransform>());
        bossDarknessImage = darkGo.AddComponent<Image>();
        bossDarknessImage.sprite = MakeVignetteSprite(128);
        bossDarknessImage.color = new Color(0.02f, 0.01f, 0.05f, 0f);
        bossDarknessImage.raycastTarget = false;

        GameObject lightGo = CreateUIObject("BossLightningFlash", root);
        StretchFull(lightGo.GetComponent<RectTransform>());
        bossLightningImage = lightGo.AddComponent<Image>();
        bossLightningImage.sprite = whiteSpr;
        bossLightningImage.color = new Color(0.75f, 0.80f, 1f, 0f);
        bossLightningImage.raycastTarget = false;

        GameObject fadeGo = CreateUIObject("DeathFadeOverlay", root);
        StretchFull(fadeGo.GetComponent<RectTransform>());
        deathFadeImage = fadeGo.AddComponent<Image>();
        deathFadeImage.sprite = whiteSpr;
        deathFadeImage.color = new Color(0.06f, 0.0f, 0.01f, 0f);
        deathFadeImage.raycastTarget = false;

        // ================= HUD =================
        hudRoot = CreateUIObject("HUD", root);
        StretchFull(hudRoot.GetComponent<RectTransform>());

        // Top-Left Ornate Steampunk Status Panel (X: [14 .. 358])
        GameObject tlPanel = CreateOrnatePanel("TopLeftHUD", hudRoot.transform, panelFrameSpr, Color.white, 3.3f,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -14f), new Vector2(344f, 224f), new Vector2(0f, 1f));

        CreateOutlinedText("HealthLabel", tlPanel.transform, "HP:", 16, FontStyle.Bold, goldAccent, TextAnchor.MiddleLeft,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -22f), new Vector2(40f, 28f), new Vector2(0f, 1f));

        heartImages = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            GameObject hGo = CreateUIObject($"Heart_{i}", tlPanel.transform);
            RectTransform hRt = hGo.GetComponent<RectTransform>();
            hRt.anchorMin = hRt.anchorMax = new Vector2(0f, 1f);
            hRt.pivot = new Vector2(0.5f, 0.5f);
            hRt.anchoredPosition = new Vector2(73f + i * 28f, -34f);
            hRt.sizeDelta = new Vector2(26f, 26f);
            Image hImg = hGo.AddComponent<Image>();
            hImg.preserveAspect = true;
            if (heartFullSpr != null) hImg.sprite = heartFullSpr;
            else hImg.color = new Color(1f, 0.25f, 0.35f);
            heartImages[i] = hImg;
        }

        // Temporary Diamond Hearts earned by conquering Zombie Rift Challenges at max HP!
        diamondHeartImages = new Image[2];
        for (int d = 0; d < 2; d++)
        {
            GameObject dhGo = CreateUIObject($"DiamondHeart_{d}", tlPanel.transform);
            RectTransform dhRt = dhGo.GetComponent<RectTransform>();
            dhRt.anchorMin = dhRt.anchorMax = new Vector2(0f, 1f);
            dhRt.pivot = new Vector2(0.5f, 0.5f);
            dhRt.anchoredPosition = new Vector2(159f + d * 28f, -34f);
            dhRt.sizeDelta = new Vector2(26f, 26f);
            Image dhImg = dhGo.AddComponent<Image>();
            dhImg.preserveAspect = true;
            if (heartDiamondSpr != null) dhImg.sprite = heartDiamondSpr;
            else if (heartFullSpr != null) { dhImg.sprite = heartFullSpr; dhImg.color = new Color(0.55f, 0.96f, 1f, 1f); }
            else dhImg.color = new Color(0.55f, 0.96f, 1f, 1f);
            dhGo.SetActive(false);
            diamondHeartImages[d] = dhImg;
        }

        // Bespoke Kip Scout Medallion Icon + Lives Counter
        Sprite livesSpr = TextureToSprite(livesIconTex);
        if (livesSpr != null)
        {
            GameObject lIconGo = CreateUIObject("LivesIcon", tlPanel.transform);
            RectTransform lRt = lIconGo.GetComponent<RectTransform>();
            lRt.anchorMin = lRt.anchorMax = new Vector2(1f, 1f);
            lRt.pivot = new Vector2(1f, 1f);
            lRt.anchoredPosition = new Vector2(-106f, -19f);
            lRt.sizeDelta = new Vector2(26f, 26f);
            Image lImg = lIconGo.AddComponent<Image>();
            lImg.sprite = livesSpr;
            lImg.preserveAspect = true;
        }
        livesText = CreateOutlinedText("LivesText", tlPanel.transform, "LIVES: x3", 14, FontStyle.Bold, goldAccent, TextAnchor.MiddleRight,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -21f), new Vector2(86f, 28f), new Vector2(1f, 1f));

        // Blue Crystals row
        Sprite crystalSpr = TextureToSprite(crystalIconTex);
        if (crystalSpr != null)
        {
            GameObject cGo = CreateUIObject("CrystalIcon", tlPanel.transform);
            RectTransform cRt = cGo.GetComponent<RectTransform>();
            cRt.anchorMin = cRt.anchorMax = new Vector2(0f, 1f);
            cRt.pivot = new Vector2(0f, 1f);
            cRt.anchoredPosition = new Vector2(24f, -58f);
            cRt.sizeDelta = new Vector2(26f, 26f);
            Image cImg = cGo.AddComponent<Image>();
            cImg.sprite = crystalSpr;
            cImg.preserveAspect = true;
        }
        crystalText = CreateOutlinedText("CrystalText", tlPanel.transform, "CRYSTALS: 0 / 20", 16, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(58f, -58f), new Vector2(262f, 26f), new Vector2(0f, 1f));

        // Orange Crystal row (directly below Blue Crystals, starts at 0 / 1)
        Sprite orangeSpr = TextureToSprite(orangeGemIconTex);
        if (orangeSpr != null)
        {
            GameObject ogGo = CreateUIObject("OrangeGemIcon", tlPanel.transform);
            RectTransform ogRt = ogGo.GetComponent<RectTransform>();
            ogRt.anchorMin = ogRt.anchorMax = new Vector2(0f, 1f);
            ogRt.pivot = new Vector2(0f, 1f);
            ogRt.anchoredPosition = new Vector2(24f, -92f);
            ogRt.sizeDelta = new Vector2(26f, 26f);
            Image ogImg = ogGo.AddComponent<Image>();
            ogImg.sprite = orangeSpr;
            ogImg.preserveAspect = true;
        }
        orangeGemText = CreateOutlinedText("OrangeGemText", tlPanel.transform, "ORANGE CRYSTAL: 0 / 1", 15, FontStyle.Bold, new Color(1f, 0.72f, 0.25f), TextAnchor.MiddleLeft,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(58f, -92f), new Vector2(262f, 26f), new Vector2(0f, 1f));

        // Bespoke Dash Row with Ornate Gear-Wing Lightning Icon & Clockwork Energy Tube Bar!
        Sprite dashSpr = TextureToSprite(dashIconTex);
        if (dashSpr != null)
        {
            GameObject dGo = CreateUIObject("DashIcon", tlPanel.transform);
            RectTransform dRt = dGo.GetComponent<RectTransform>();
            dRt.anchorMin = dRt.anchorMax = new Vector2(0f, 1f);
            dRt.pivot = new Vector2(0f, 1f);
            dRt.anchoredPosition = new Vector2(22f, -126f);
            dRt.sizeDelta = new Vector2(30f, 30f);
            dashIconImg = dGo.AddComponent<Image>();
            dashIconImg.sprite = dashSpr;
            dashIconImg.preserveAspect = true;
        }
        dashLabelText = CreateOutlinedText("DashLabel", tlPanel.transform, "DASH:", 13, FontStyle.Bold, cyanAccent, TextAnchor.MiddleLeft,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(56f, -129f), new Vector2(72f, 26f), new Vector2(0f, 1f));

        GameObject barBg = CreateOrnatePanel("DashBarFrame", tlPanel.transform, barFrameSpr, Color.white, 3.4f,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(128f, -129f), new Vector2(194f, 26f), new Vector2(0f, 1f));
        GameObject barFill = CreateUIObject("DashBarFill", barBg.transform);
        RectTransform bfRt = barFill.GetComponent<RectTransform>();
        bfRt.anchorMin = Vector2.zero;
        bfRt.anchorMax = Vector2.one;
        bfRt.offsetMin = new Vector2(28f, 6f);
        bfRt.offsetMax = new Vector2(-28f, -6f);
        dashBarFill = barFill.AddComponent<Image>();
        dashBarFill.sprite = whiteSpr;
        dashBarFill.type = Image.Type.Filled;
        dashBarFill.fillMethod = Image.FillMethod.Horizontal;
        dashBarFill.fillAmount = 1f;
        dashBarFill.color = cyanAccent;

        // Bespoke Ribbon Plaque for Double Jump Status
        doubleJumpBadge = CreateOrnatePanel("DoubleJumpBadge", tlPanel.transform, ribbonFrameSpr, new Color(0.70f, 0.72f, 0.80f, 1f), 3.6f,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -168f), new Vector2(300f, 34f), new Vector2(0f, 1f));
        doubleJumpBadgeText = CreateOutlinedText("DoubleJumpText", doubleJumpBadge.transform, "DOUBLE JUMP: LOCKED (ORANGE GEM)", 12, FontStyle.Bold,
            new Color(0.75f, 0.80f, 0.88f), TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-42f, -4f), new Vector2(0.5f, 0.5f));
        doubleJumpBadgeText.resizeTextForBestFit = true;
        doubleJumpBadgeText.resizeTextMinSize = 10;
        doubleJumpBadgeText.resizeTextMaxSize = 13;

        // Level 3 Propeller Flight Fuel Bar (sits cleanly beneath TopLeftHUD when Flight is enabled!)
        flightBarRow = CreateOrnatePanel("FlightFuelBar", hudRoot.transform, ribbonFrameSpr, Color.white, 3.2f,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -242f), new Vector2(344f, 40f), new Vector2(0f, 1f));
        CreateOutlinedText("FlightLbl", flightBarRow.transform, "FLIGHT [HOLD SPACE]:", 11, FontStyle.Bold, goldAccent, TextAnchor.MiddleLeft,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(32f, 0f), new Vector2(138f, 24f), new Vector2(0f, 0.5f));
        GameObject fBg = CreateFlatPanel("FlightTrack", flightBarRow.transform, new Color(0.10f, 0.14f, 0.22f, 1f),
            new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-34f, 0f), new Vector2(136f, 14f), new Vector2(1f, 0.5f));
        GameObject fFill = CreateUIObject("FlightFill", fBg.transform);
        StretchFull(fFill.GetComponent<RectTransform>(), 2f);
        flightBarFill = fFill.AddComponent<Image>();
        flightBarFill.sprite = whiteSpr;
        flightBarFill.type = Image.Type.Filled;
        flightBarFill.fillMethod = Image.FillMethod.Horizontal;
        flightBarFill.fillAmount = 1f;
        flightBarFill.color = goldAccent;
        flightBarRow.SetActive(false);

        // Zombie Rift Aether Blaster Active Badge (appears under TopRightHUD when Blaster is equipped!)
        blasterBadge = CreateOrnatePanel("BlasterActiveBadge", hudRoot.transform, ribbonFrameSpr, new Color(0.75f, 1f, 1f, 1f), 3.2f,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-14f, -126f), new Vector2(252f, 44f), new Vector2(1f, 1f));
        CreateOutlinedText("BlasterTxt", blasterBadge.transform, "BLASTER: [CLICK / F]", 12, FontStyle.Bold, cyanAccent, TextAnchor.MiddleCenter,
            Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-42f, -4f), new Vector2(0.5f, 0.5f));
        blasterBadge.SetActive(false);

        // Top-Right Ornate Steampunk Timer & Level Name Panel (Widened to 252px with BestFit so L2/L3 names NEVER wrap onto Timer!)
        GameObject trPanel = CreateOrnatePanel("TopRightHUD", hudRoot.transform, panelFrameSpr, Color.white, 3.6f,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-14f, -14f), new Vector2(252f, 108f), new Vector2(1f, 1f));
        levelTagText = CreateOutlinedText("LevelTag", trPanel.transform, "LEVEL 1", 12, FontStyle.Bold, cyanAccent, TextAnchor.MiddleCenter,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -16f), new Vector2(-34f, 22f), new Vector2(0.5f, 1f));
        levelTagText.resizeTextForBestFit = true;
        levelTagText.resizeTextMinSize = 9;
        levelTagText.resizeTextMaxSize = 12;
        timerText = CreateOutlinedText("TimerText", trPanel.transform, "TIME: 00:00", 16, FontStyle.Bold, goldAccent, TextAnchor.MiddleCenter,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -42f), new Vector2(-32f, 26f), new Vector2(0.5f, 1f));
        CreateOutlinedText("PauseHint", trPanel.transform, "[ESC / P] Pause  |  [F11] Full", 11, FontStyle.Normal, new Color(0.84f, 0.90f, 0.96f), TextAnchor.MiddleCenter,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -70f), new Vector2(-32f, 20f), new Vector2(0.5f, 1f));

        // Top-Center Ornate Ribbon Tutorial Banner — centered cleanly in open corridor [358 .. 1014] at X=+46 (spans [406 .. 966], clear margin on BOTH sides!)
        tutorialBanner = CreateOrnatePanel("TutorialBanner", hudRoot.transform, ribbonFrameSpr, Color.white, 2.8f,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(46f, -14f), new Vector2(548f, 92f), new Vector2(0.5f, 1f));
        tutorialTitleText = CreateOutlinedText("TutorialTitle", tutorialBanner.transform, "[TIP]", 15, FontStyle.Bold, goldAccent, TextAnchor.MiddleCenter,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -12f), new Vector2(-78f, 22f), new Vector2(0.5f, 1f));
        tutorialBodyText = CreateOutlinedText("TutorialBody", tutorialBanner.transform, "", 14, FontStyle.Normal, Color.white, TextAnchor.MiddleCenter,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -36f), new Vector2(-78f, 44f), new Vector2(0.5f, 1f));
        tutorialBodyText.resizeTextForBestFit = true;
        tutorialBodyText.resizeTextMinSize = 11;
        tutorialBodyText.resizeTextMaxSize = 14;
        tutorialBanner.SetActive(false);

        // Boss Health Bar Panel — centered cleanly in open corridor [358 .. 1014] at X=+42 (width 524 -> >45px margin on BOTH sides!)
        bossHealthPanel = CreateOrnatePanel("BossHealthPanel", hudRoot.transform, bossFrameSpr, Color.white, 2.8f,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(42f, -12f), new Vector2(524f, 94f), new Vector2(0.5f, 1f));
        bossNameText = CreateOutlinedText("BossNameText", bossHealthPanel.transform, "DREAD CONDUIT OVERSEER", 16, FontStyle.Bold, goldAccent, TextAnchor.MiddleCenter,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -18f), new Vector2(-92f, 24f), new Vector2(0.5f, 1f));
        GameObject bossBarBg = CreateOrnatePanel("BossBarBg", bossHealthPanel.transform, barFrameSpr, new Color(1f, 0.72f, 0.65f, 1f), 3.2f,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(416f, 28f), new Vector2(0.5f, 0f));
        GameObject bossBarFillGo = CreateUIObject("BossBarFill", bossBarBg.transform);
        RectTransform bbfRt = bossBarFillGo.GetComponent<RectTransform>();
        bbfRt.anchorMin = Vector2.zero;
        bbfRt.anchorMax = Vector2.one;
        bbfRt.offsetMin = new Vector2(30f, 7f);
        bbfRt.offsetMax = new Vector2(-30f, -7f);
        bossHealthFill = bossBarFillGo.AddComponent<Image>();
        bossHealthFill.sprite = whiteSpr;
        bossHealthFill.type = Image.Type.Filled;
        bossHealthFill.fillMethod = Image.FillMethod.Horizontal;
        bossHealthFill.fillAmount = 1f;
        bossHealthFill.color = new Color(1f, 0.56f, 0.14f);
        bossHealthPanel.SetActive(false);

        // Zombie Rift 30-Second High-Pressure Countdown Banner (centered cleanly at X=+42, width 524 — ZERO overlap on left or right!)
        riftTimerBanner = CreateOrnatePanel("RiftTimerBanner", hudRoot.transform, bossFrameSpr, new Color(0.92f, 0.72f, 1f, 1f), 2.8f,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(42f, -12f), new Vector2(524f, 86f), new Vector2(0.5f, 1f));
        riftTimerText = CreateOutlinedText("RiftTimerText", riftTimerBanner.transform, "RIFT CHALLENGE: 30.0s  |  ZOMBIES: 4", 19, FontStyle.Bold, goldAccent, TextAnchor.MiddleCenter,
            Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-92f, -12f), new Vector2(0.5f, 0.5f), 2.2f);
        riftTimerText.resizeTextForBestFit = true;
        riftTimerText.resizeTextMinSize = 13;
        riftTimerText.resizeTextMaxSize = 20;
        riftTimerBanner.SetActive(false);

        // Toast Banner — centered cleanly in open corridor at X=+42 below Tutorial/BossHealth!
        toastBanner = CreateOrnatePanel("ToastBanner", hudRoot.transform, ribbonFrameSpr, Color.white, 3.0f,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(42f, -112f), new Vector2(544f, 52f), new Vector2(0.5f, 1f));
        toastText = CreateOutlinedText("ToastText", toastBanner.transform, "", 15, FontStyle.Bold, cyanAccent, TextAnchor.MiddleCenter,
            new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, new Vector2(-84f, -10f), new Vector2(0.5f, 0.5f));
        toastText.resizeTextForBestFit = true;
        toastText.resizeTextMinSize = 11;
        toastText.resizeTextMaxSize = 15;
        toastBanner.SetActive(false);

        // Big Cinematic Center Banner ("FINAL BOSS / FIGHT!!" & "ZOMBIES ARE COMING / SURVIVE 30s!") — BestFit guarantees ZERO line overlap!
        bossIntroBanner = CreateOrnatePanel("BossIntroBanner", hudRoot.transform, bossFrameSpr, Color.white, 1.9f,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 24f), new Vector2(780f, 220f), new Vector2(0.5f, 0.5f));
        bossIntroGroup = bossIntroBanner.AddComponent<CanvasGroup>();
        bossIntroGroup.blocksRaycasts = false;
        bossIntroGroup.interactable = false;
        bossIntroTitleText = CreateOutlinedText("BossIntroTitle", bossIntroBanner.transform, "FINAL BOSS", 48, FontStyle.Bold, goldAccent, TextAnchor.MiddleCenter,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -34f), new Vector2(-120f, 64f), new Vector2(0.5f, 1f), 3f);
        bossIntroTitleText.resizeTextForBestFit = true;
        bossIntroTitleText.resizeTextMinSize = 24;
        bossIntroTitleText.resizeTextMaxSize = 52;
        bossIntroSubText = CreateOutlinedText("BossIntroSub", bossIntroBanner.transform, "FIGHT!!", 36, FontStyle.Bold, crimsonAccent, TextAnchor.MiddleCenter,
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 36f), new Vector2(-120f, 54f), new Vector2(0.5f, 0f), 2.5f);
        bossIntroSubText.resizeTextForBestFit = true;
        bossIntroSubText.resizeTextMinSize = 16;
        bossIntroSubText.resizeTextMaxSize = 44;
        bossIntroBanner.SetActive(false);

        // Dramatic Top-Center Final Death Banner (centered cleanly in open corridor between TopLeft & TopRight HUD, keeping center clear for Kip!)
        finalDeathBanner = CreateOrnatePanel("FinalDeathBanner", root, bossFrameSpr, new Color(1f, 0.72f, 0.72f, 0.98f), 2.4f,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(62f, -24f), new Vector2(580f, 148f), new Vector2(0.5f, 1f));
        finalDeathTitleText = CreateOutlinedText("DeathTitle", finalDeathBanner.transform, "KIP HAS FALLEN", 42, FontStyle.Bold, crimsonAccent, TextAnchor.MiddleCenter,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -26f), new Vector2(-120f, 54f), new Vector2(0.5f, 1f), 2.5f);
        finalDeathSubText = CreateOutlinedText("DeathSub", finalDeathBanner.transform, "ALL 3 LIVES LOST — RESETTING LEVEL...", 18, FontStyle.Bold, goldAccent, TextAnchor.MiddleCenter,
            new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 28f), new Vector2(-120f, 32f), new Vector2(0.5f, 0f));
        finalDeathBanner.SetActive(false);

        // Bottom Controls Ornate Plaque
        GameObject botPanel = CreateOrnatePanel("BottomControls", hudRoot.transform, ribbonFrameSpr, Color.white, 3.2f,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(760f, 44f), new Vector2(0.5f, 0f));
        CreateOutlinedText("ControlsHint", botPanel.transform, "CONTROLS: [A/D] Move  |  [SPACE] Jump/Fly  |  [SHIFT/J] Dash  |  [F/Click] Blaster  |  [ESC] Pause",
            13, FontStyle.Bold, new Color(0.92f, 0.96f, 1f), TextAnchor.MiddleCenter, new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, new Vector2(-92f, -6f), new Vector2(0.5f, 0.5f));

        // Ensure NO non-interactive HUD graphic or banner ever swallows Mouse Left-Click Aether Blaster shots!
        Graphic[] hudGraphics = hudRoot.GetComponentsInChildren<Graphic>(true);
        for (int g = 0; g < hudGraphics.Length; g++)
        {
            if (hudGraphics[g] != null) hudGraphics[g].raycastTarget = false;
        }
        Graphic[] deathGraphics = finalDeathBanner.GetComponentsInChildren<Graphic>(true);
        for (int g = 0; g < deathGraphics.Length; g++)
        {
            if (deathGraphics[g] != null) deathGraphics[g].raycastTarget = false;
        }

        // ================= TITLE SCREEN (Full Bespoke Generated Key-Art Backdrop + Ornate Steampunk Frame!) =================
        titlePanel = CreateUIObject("TitleOverlay", root);
        StretchFull(titlePanel.GetComponent<RectTransform>());
        Image titleBgImg = titlePanel.AddComponent<Image>();
        if (titleBackdropSpr != null)
        {
            titleBgImg.sprite = titleBackdropSpr;
            titleBgImg.color = Color.white;
        }
        else
        {
            titleBgImg.color = overlayDim;
        }
        // Subtle vignette framing over key art so center menu pops with dramatic contrast
        GameObject titleVig = CreateUIObject("TitleVignette", titlePanel.transform);
        StretchFull(titleVig.GetComponent<RectTransform>());
        Image tvImg = titleVig.AddComponent<Image>();
        tvImg.sprite = MakeVignetteSprite(128);
        tvImg.color = new Color(0.01f, 0.02f, 0.05f, 0.58f);
        tvImg.raycastTarget = false;

        GameObject tBox = CreateOrnatePanel("TitleBox", titlePanel.transform, panelFrameSpr, new Color(1f, 1f, 1f, 0.96f), 2.2f,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680f, 560f), new Vector2(0.5f, 0.5f));

        CreateOutlinedText("Title", tBox.transform, "KIP: CAVERN CONDUIT", 36, FontStyle.Bold, cyanAccent, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -44f), new Vector2(580f, 48f), new Vector2(0.5f, 1f), 2.5f);
        CreateOutlinedText("Subtitle", tBox.transform, "CSC 231 - Project 2: Platformer MVP (Level 1)", 16, FontStyle.Italic, goldAccent, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -94f), new Vector2(580f, 26f), new Vector2(0.5f, 1f));
        CreateOutlinedText("Briefing", tBox.transform,
            "Guide Kip the Clockwork Scout through the crumbling Reactor Caves.\n" +
            "Collect every Aether Crystal to unlock Conduit Beacons, absorb the\n" +
            "Special Orange Gem, defeat the Dread Overseer, and restore peace!\n\n" +
            "[A / D] Move   |   [SPACE / W] Jump   |   [SHIFT / J] Air Dash",
            15, FontStyle.Normal, new Color(0.92f, 0.96f, 1f), TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -132f), new Vector2(560f, 130f), new Vector2(0.5f, 1f));

        CreateSteampunkButton("StartBtn", tBox.transform, "START LEVEL", new Vector2(0f, -12f), new Vector2(330f, 52f), () =>
        {
            showTitleScreen = false;
            Time.timeScale = 1f;
            RefreshPanelVisibility();
        });

        titleMusicSlider = CreateSeparatedVolumeSlider(tBox.transform, "MUSIC:", new Vector2(0f, -72f), true);
        titleSfxSlider   = CreateSeparatedVolumeSlider(tBox.transform, "SFX:",   new Vector2(0f, -112f), false);
        string initialMuteLabel = SaveManager.IsMuted ? "UNMUTE AUDIO" : "MUTE AUDIO";
        titleMuteBtnText = CreateSteampunkButton("TitleMuteBtn", tBox.transform, initialMuteLabel, new Vector2(0f, -162f), new Vector2(330f, 44f), ToggleAudioMute);
        CreateSteampunkButton("TitleQuitBtn", tBox.transform, "WORLD MAP", new Vector2(0f, -214f), new Vector2(330f, 44f), () =>
        {
            if (GameManager.Instance != null) GameManager.Instance.ReturnToWorldMap(true);
        });

        // ================= PAUSE & SETTINGS MENU (Separate Music & SFX Volume + Fullscreen!) =================
        pausePanel = CreateFlatPanel("PauseOverlay", root, overlayDim, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
        GameObject pBox = CreateOrnatePanel("PauseBox", pausePanel.transform, panelFrameSpr, Color.white, 2.3f,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(500f, 594f), new Vector2(0.5f, 0.5f));

        CreateOutlinedText("PauseTitle", pBox.transform, "PAUSED & SETTINGS", 28, FontStyle.Bold, cyanAccent, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(400f, 40f), new Vector2(0.5f, 1f), 2f);

        CreateSteampunkButton("ResumeBtn", pBox.transform, "RESUME", new Vector2(0f, 174f), new Vector2(330f, 44f), () =>
        {
            if (GameManager.Instance != null) GameManager.Instance.TogglePause();
        });
        CreateSteampunkButton("PauseRestartBtn", pBox.transform, "RESTART LEVEL", new Vector2(0f, 122f), new Vector2(330f, 44f), () =>
        {
            if (GameManager.Instance != null) GameManager.Instance.RestartLevel();
        });
        pauseMusicSlider = CreateSeparatedVolumeSlider(pBox.transform, "MUSIC:", new Vector2(0f, 68f), true);
        pauseSfxSlider   = CreateSeparatedVolumeSlider(pBox.transform, "SFX:",   new Vector2(0f, 26f), false);
        pauseFullscreenBtnText = CreateSteampunkButton("PauseFullscreenBtn", pBox.transform,
            Screen.fullScreen ? "DISPLAY: FULLSCREEN [F11]" : "DISPLAY: WINDOWED [F11]",
            new Vector2(0f, -24f), new Vector2(330f, 44f), () =>
        {
            SaveManager.ToggleFullscreen();
            if (pauseFullscreenBtnText != null)
            {
                pauseFullscreenBtnText.text = !Screen.fullScreen ? "DISPLAY: FULLSCREEN [F11]" : "DISPLAY: WINDOWED [F11]";
            }
        });
        pauseMuteBtnText = CreateSteampunkButton("PauseMuteBtn", pBox.transform, SaveManager.IsMuted ? "UNMUTE AUDIO" : "MUTE AUDIO", new Vector2(0f, -76f), new Vector2(330f, 44f), ToggleAudioMute);
        CreateSteampunkButton("PauseMapBtn", pBox.transform, "WORLD MAP", new Vector2(0f, -128f), new Vector2(330f, 44f), () =>
        {
            if (GameManager.Instance != null) GameManager.Instance.ReturnToWorldMap(true);
        });
        CreateSteampunkButton("PauseQuitBtn", pBox.transform, "QUIT GAME", new Vector2(0f, -180f), new Vector2(330f, 44f), () =>
        {
            if (GameManager.Instance != null) GameManager.Instance.QuitGame();
        });

        // ================= WIN SCREEN (Continue to World Map Unlock Animation, Restart, or Quit!) =================
        winPanel = CreateFlatPanel("WinOverlay", root, overlayDim, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
        GameObject wBox = CreateOrnatePanel("WinBox", winPanel.transform, panelFrameSpr, Color.white, 2.2f,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(610f, 490f), new Vector2(0.5f, 0.5f));

        CreateOutlinedText("WinTitle", wBox.transform, "LEVEL COMPLETE!", 34, FontStyle.Bold, cyanAccent, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -42f), new Vector2(500f, 46f), new Vector2(0.5f, 1f), 2.5f);
        CreateOutlinedText("WinSub", wBox.transform, "Peace & Freedom Restored — Progress Saved!", 17, FontStyle.Italic, goldAccent, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -94f), new Vector2(500f, 28f), new Vector2(0.5f, 1f));
        winStatsText = CreateOutlinedText("WinStats", wBox.transform, "", 19, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -138f), new Vector2(480f, 70f), new Vector2(0.5f, 1f));

        CreateSteampunkButton("WinContinueMapBtn", wBox.transform, "CONTINUE TO WORLD MAP", new Vector2(0f, -34f), new Vector2(340f, 52f), () =>
        {
            if (GameManager.Instance != null) GameManager.Instance.ReturnToWorldMap(true);
        });
        CreateSteampunkButton("WinPlayAgainBtn", wBox.transform, "RESTART LEVEL", new Vector2(0f, -98f), new Vector2(340f, 48f), () =>
        {
            if (GameManager.Instance != null) GameManager.Instance.RestartLevel();
        });
        CreateSteampunkButton("WinQuitBtn", wBox.transform, "QUIT GAME", new Vector2(0f, -158f), new Vector2(340f, 48f), () =>
        {
            if (GameManager.Instance != null) GameManager.Instance.QuitGame();
        });

        // ================= GAME OVER SCREEN =================
        gameOverPanel = CreateFlatPanel("GameOverOverlay", root, overlayDim, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
        GameObject gBox = CreateOrnatePanel("GameOverBox", gameOverPanel.transform, bossFrameSpr, Color.white, 2.1f,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 460f), new Vector2(0.5f, 0.5f));

        CreateOutlinedText("GOTitle", gBox.transform, "OUT OF LIVES", 34, FontStyle.Bold, crimsonAccent, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -52f), new Vector2(440f, 46f), new Vector2(0.5f, 1f), 2.5f);
        CreateOutlinedText("GOSub", gBox.transform, "Kip ran out of backup power cells.", 17, FontStyle.Italic, goldAccent, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -104f), new Vector2(440f, 28f), new Vector2(0.5f, 1f));

        CreateSteampunkButton("GORestartBtn", gBox.transform, "RESTART LEVEL", new Vector2(0f, -10f), new Vector2(320f, 50f), () =>
        {
            if (GameManager.Instance != null) GameManager.Instance.RestartLevel();
        });
        CreateSteampunkButton("GOMapBtn", gBox.transform, "CONTINUE TO WORLD MAP", new Vector2(0f, -72f), new Vector2(320f, 48f), () =>
        {
            if (GameManager.Instance != null) GameManager.Instance.ReturnToWorldMap(true);
        });
        CreateSteampunkButton("GOQuitBtn", gBox.transform, "QUIT GAME", new Vector2(0f, -132f), new Vector2(320f, 48f), () =>
        {
            if (GameManager.Instance != null) GameManager.Instance.QuitGame();
        });
    }

    private void ToggleAudioMute()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.ToggleMute();
        }
        else
        {
            SaveManager.IsMuted = !SaveManager.IsMuted;
        }
        bool mutedNow = (AudioManager.Instance != null) ? AudioManager.Instance.IsMuted : SaveManager.IsMuted;
        string txt = mutedNow ? "UNMUTE AUDIO" : "MUTE AUDIO";
        if (titleMuteBtnText != null) titleMuteBtnText.text = txt;
        if (pauseMuteBtnText != null) pauseMuteBtnText.text = txt;
    }

    private void RefreshPanelVisibility()
    {
        if (titlePanel != null) titlePanel.SetActive(showTitleScreen);
        if (winPanel != null) winPanel.SetActive(!showTitleScreen && showWinScreen);
        if (gameOverPanel != null) gameOverPanel.SetActive(!showTitleScreen && !showWinScreen && showGameOverScreen);
        if (pausePanel != null) pausePanel.SetActive(!showTitleScreen && !showWinScreen && !showGameOverScreen && showPauseMenu);
        if (hudRoot != null) hudRoot.SetActive(!showTitleScreen && !showPauseMenu && !showWinScreen && !showGameOverScreen);
    }

    public void UpdateHealthUI(int current, int max, int tempDiamond = 0)
    {
        playerHealth = current;
        playerMaxHealth = max;
        playerTempDiamondHearts = Mathf.Max(0, tempDiamond);
        if (heartImages != null)
        {
            for (int i = 0; i < heartImages.Length; i++)
            {
                if (heartImages[i] != null)
                {
                    bool filled = (i < playerHealth);
                    if (filled && heartFullSpr != null)
                    {
                        heartImages[i].sprite = heartFullSpr;
                        heartImages[i].color = Color.white;
                    }
                    else if (!filled && heartEmptySpr != null)
                    {
                        heartImages[i].sprite = heartEmptySpr;
                        heartImages[i].color = Color.white;
                    }
                    else
                    {
                        heartImages[i].color = filled ? Color.white : new Color(0.25f, 0.25f, 0.25f, 0.45f);
                    }
                }
            }
        }
        if (diamondHeartImages != null)
        {
            for (int d = 0; d < diamondHeartImages.Length; d++)
            {
                if (diamondHeartImages[d] == null) continue;
                bool active = (d < playerTempDiamondHearts);
                diamondHeartImages[d].gameObject.SetActive(active);
                if (active)
                {
                    if (heartDiamondSpr != null) diamondHeartImages[d].sprite = heartDiamondSpr;
                    diamondHeartImages[d].color = Color.white;
                    diamondHeartImages[d].rectTransform.localScale = Vector3.one;
                }
            }
        }
    }

    public void UpdateLivesUI(int current, int max)
    {
        playerLives = current;
        if (livesText != null)
        {
            livesText.text = $"LIVES: x{playerLives}";
        }
    }

    public void UpdateCrystalUI(int collected, int total)
    {
        crystalsCollected = collected;
        totalCrystals = total;
        if (crystalText != null)
        {
            crystalText.text = $"CRYSTALS: {crystalsCollected} / {totalCrystals}";
        }
    }

    public void UpdateTimerUI(float time)
    {
        levelTime = time;
        if (timerText != null)
        {
            int mins = (int)(levelTime / 60);
            int secs = (int)(levelTime % 60);
            timerText.text = $"TIME: {mins:00}:{secs:00}";
        }
    }

    public void SetPauseMenuVisible(bool visible)
    {
        showPauseMenu = visible;
        if (visible && AudioManager.Instance != null)
        {
            if (pauseMusicSlider != null) pauseMusicSlider.SetValueWithoutNotify(AudioManager.Instance.MusicVolume);
            if (pauseSfxSlider != null) pauseSfxSlider.SetValueWithoutNotify(AudioManager.Instance.SfxVolume);
            if (pauseMuteBtnText != null) pauseMuteBtnText.text = AudioManager.Instance.IsMuted ? "UNMUTE AUDIO" : "MUTE AUDIO";
        }
        RefreshPanelVisibility();
    }

    public void SetBlasterEquippedUI(bool equipped)
    {
        if (blasterBadge != null) blasterBadge.SetActive(equipped);
    }

    public void UpdateRiftTimerUI(bool visible, float secondsRemaining, int zombiesRemaining)
    {
        if (riftTimerBanner == null) return;
        riftTimerBanner.SetActive(visible);
        if (visible && tutorialBanner != null) tutorialBanner.SetActive(false);
        if (!visible || riftTimerText == null) return;

        bool urgent = secondsRemaining <= 10.0f;
        riftTimerText.text = $"RIFT TIMER: {secondsRemaining:0.0}s   |   ZOMBIES LEFT: {zombiesRemaining}";
        if (urgent)
        {
            float flash = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 16f);
            riftTimerText.color = Color.Lerp(new Color(1f, 0.25f, 0.20f), Color.white, flash * 0.45f);
            riftTimerBanner.transform.localScale = Vector3.one * (1f + flash * 0.045f);
        }
        else
        {
            riftTimerText.color = new Color(1f, 0.86f, 0.32f);
            riftTimerBanner.transform.localScale = Vector3.one;
        }
    }

    public void ShowWinScreen(float time, int collected, int total)
    {
        showWinScreen = true;
        levelTime = time;
        crystalsCollected = collected;
        totalCrystals = total;
        if (winStatsText != null)
        {
            int mins = (int)(levelTime / 60);
            int secs = (int)(levelTime % 60);
            winStatsText.text = $"Completion Time: {mins:00}:{secs:00}\nAether Crystals Collected: {crystalsCollected} / {totalCrystals}";
        }
        RefreshPanelVisibility();
    }

    public void ShowGameOverScreen()
    {
        if (finalDeathBanner != null) finalDeathBanner.SetActive(false);
        showGameOverScreen = true;
        RefreshPanelVisibility();
    }

    public void HideGameOverScreen()
    {
        showGameOverScreen = false;
        RefreshPanelVisibility();
    }

    public void DismissTitleScreen()
    {
        showTitleScreen = false;
        Time.timeScale = 1f;
        RefreshPanelVisibility();
    }

    private void StopCenterBannerCoroutines()
    {
        if (bossIntroCoroutine != null) { StopCoroutine(bossIntroCoroutine); bossIntroCoroutine = null; }
        if (zombieRiftBannerCoroutine != null) { StopCoroutine(zombieRiftBannerCoroutine); zombieRiftBannerCoroutine = null; }
        isBossIntroActive = false;
    }

    public void ShowFinalDeathBanner(string title, string subtitle)
    {
        StopCenterBannerCoroutines();
        if (tutorialBanner != null) tutorialBanner.SetActive(false);
        if (toastBanner != null) toastBanner.SetActive(false);
        if (bossHealthPanel != null) bossHealthPanel.SetActive(false);
        if (bossIntroBanner != null) bossIntroBanner.SetActive(false);
        if (finalDeathTitleText != null) finalDeathTitleText.text = title;
        if (finalDeathSubText != null) finalDeathSubText.text = subtitle;
        if (finalDeathBanner != null) finalDeathBanner.SetActive(true);
    }

    public void SetDeathFade(float alpha)
    {
        if (deathFadeImage != null)
        {
            deathFadeImage.color = new Color(0.06f, 0.0f, 0.01f, Mathf.Clamp01(alpha));
        }
    }

    public void SetTutorialPrompt(TutorialSign source, string title, string body)
    {
        activeTutorialSign = source;
        tutorialTitle = title;
        tutorialBody = body;
        if (bossHealthPanel != null && bossHealthPanel.activeSelf) return;
        if (riftTimerBanner != null && riftTimerBanner.activeSelf) return;
        if (isBossIntroActive) return;
        if (finalDeathBanner != null && finalDeathBanner.activeSelf) return;
        if (tutorialBanner != null)
        {
            tutorialTitleText.text = $"[TIP] {tutorialTitle}";
            tutorialBodyText.text = tutorialBody;
            tutorialBanner.SetActive(true);
        }
    }

    public void ClearTutorialPrompt(TutorialSign source)
    {
        if (activeTutorialSign == source)
        {
            activeTutorialSign = null;
            tutorialTitle = "";
            tutorialBody = "";
            if (tutorialBanner != null)
            {
                tutorialBanner.SetActive(false);
            }
        }
    }

    public void ShowToastNotification(string message, float duration = 2.5f)
    {
        if (isBossIntroActive) return;
        if (finalDeathBanner != null && finalDeathBanner.activeSelf) return;
        toastTimer = duration;
        if (toastBanner != null && toastText != null)
        {
            toastText.text = message;
            toastBanner.SetActive(true);
        }
    }

    public void PlayBossIntroBanner(string title, string subtitle)
    {
        if (bossIntroBanner == null) return;
        StopCenterBannerCoroutines();
        bossIntroCoroutine = StartCoroutine(BossIntroBannerRoutine(title, subtitle));
    }

    private IEnumerator BossIntroBannerRoutine(string title, string subtitle)
    {
        isBossIntroActive = true;
        if (tutorialBanner != null) tutorialBanner.SetActive(false);
        if (toastBanner != null) toastBanner.SetActive(false);

        if (bossIntroTitleText != null)
        {
            bossIntroTitleText.text = title;
            bossIntroTitleText.resizeTextMaxSize = 52;
            bossIntroTitleText.color = new Color(1f, 0.85f, 0.32f);
        }
        if (bossIntroSubText != null)
        {
            bossIntroSubText.text = subtitle;
            bossIntroSubText.resizeTextMaxSize = 44;
            bossIntroSubText.color = new Color(1f, 0.22f, 0.16f);
        }
        bossIntroBanner.SetActive(true);

        RectTransform rt = bossIntroBanner.GetComponent<RectTransform>();
        float inTime = 0.30f;
        float elapsed = 0f;
        while (elapsed < inTime)
        {
            float t = elapsed / inTime;
            float easeOut = 1f - (1f - t) * (1f - t);
            if (bossIntroGroup != null) bossIntroGroup.alpha = easeOut;
            float s = Mathf.Lerp(1.26f, 1.0f, easeOut);
            if (rt != null) rt.localScale = new Vector3(s, s, 1f);
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
        if (bossIntroGroup != null) bossIntroGroup.alpha = 1f;
        if (rt != null) rt.localScale = Vector3.one;

        yield return new WaitForSecondsRealtime(2.55f);

        float outTime = 0.45f;
        elapsed = 0f;
        while (elapsed < outTime)
        {
            float t = elapsed / outTime;
            if (bossIntroGroup != null) bossIntroGroup.alpha = 1f - t;
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        bossIntroBanner.SetActive(false);
        isBossIntroActive = false;
        bossIntroCoroutine = null;
    }

    public void ShowZombieRiftIntroBanner(string title = "ZOMBIES ARE COMING", string subtitle = "SURVIVE 30s & CLEAR ALL FLOORS!")
    {
        if (bossIntroBanner == null) return;
        StopCenterBannerCoroutines();
        zombieRiftBannerCoroutine = StartCoroutine(ZombieRiftBannerRoutine(title, subtitle));
    }

    private IEnumerator ZombieRiftBannerRoutine(string title, string subtitle)
    {
        if (bossIntroTitleText != null)
        {
            bossIntroTitleText.text = title;
            bossIntroTitleText.resizeTextMaxSize = 46;
            bossIntroTitleText.color = new Color(0.55f, 1f, 0.35f); // Eerie toxic undead green!
        }
        if (bossIntroSubText != null)
        {
            bossIntroSubText.text = subtitle;
            bossIntroSubText.resizeTextMaxSize = 24;
            bossIntroSubText.color = new Color(0.95f, 0.42f, 1f); // Rift violet-magenta!
        }

        bossIntroBanner.SetActive(true);
        RectTransform rt = bossIntroBanner.GetComponent<RectTransform>();
        float inTime = 0.24f;
        float elapsed = 0f;
        while (elapsed < inTime)
        {
            float t = elapsed / inTime;
            float easeOut = 1f - (1f - t) * (1f - t);
            if (bossIntroGroup != null) bossIntroGroup.alpha = easeOut;
            float s = Mathf.Lerp(1.32f, 1.0f, easeOut);
            if (rt != null) rt.localScale = new Vector3(s, s, 1f);
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
        if (bossIntroGroup != null) bossIntroGroup.alpha = 1f;
        if (rt != null) rt.localScale = Vector3.one;

        yield return new WaitForSecondsRealtime(1.85f);

        float outTime = 0.35f;
        elapsed = 0f;
        while (elapsed < outTime)
        {
            float t = elapsed / outTime;
            if (bossIntroGroup != null) bossIntroGroup.alpha = 1f - t;
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        // Restore Boss Banner default colors & sizes for Boss Intro later!
        if (bossIntroTitleText != null)
        {
            bossIntroTitleText.resizeTextMaxSize = 52;
            bossIntroTitleText.color = new Color(1f, 0.85f, 0.32f);
        }
        if (bossIntroSubText != null)
        {
            bossIntroSubText.resizeTextMaxSize = 44;
            bossIntroSubText.color = new Color(1f, 0.22f, 0.16f);
        }
        bossIntroBanner.SetActive(false);
        zombieRiftBannerCoroutine = null;
    }

    public void UpdateOrangeGemUI(int collected, int total)
    {
        orangeGemsCollected = collected;
        totalOrangeGems = total;
        if (orangeGemText != null)
        {
            orangeGemText.text = $"ORANGE CRYSTAL: {collected} / {total}";
            orangeGemText.color = (collected > 0) ? new Color(1f, 0.88f, 0.32f) : new Color(1f, 0.65f, 0.24f);
        }
    }

    public void SetDoubleJumpUnlockedUI(bool unlocked, bool consumedAfterBoss = false)
    {
        if (doubleJumpBadge != null)
        {
            Image bg = doubleJumpBadge.GetComponent<Image>();
            if (bg != null)
            {
                bg.color = unlocked ? new Color(1f, 0.82f, 0.50f, 1f) : new Color(0.70f, 0.72f, 0.80f, 1f);
            }
        }
        if (doubleJumpBadgeText != null)
        {
            if (unlocked)
            {
                doubleJumpBadgeText.text = "DOUBLE JUMP: UNLOCKED [2x SPACE]";
                doubleJumpBadgeText.color = new Color(1f, 0.90f, 0.40f);
            }
            else if (consumedAfterBoss)
            {
                doubleJumpBadgeText.text = "DOUBLE JUMP: REMOVED (BOSS SLAIN)";
                doubleJumpBadgeText.color = new Color(0.75f, 0.80f, 0.88f);
            }
            else
            {
                doubleJumpBadgeText.text = "DOUBLE JUMP: LOCKED (ORANGE GEM)";
                doubleJumpBadgeText.color = new Color(0.75f, 0.80f, 0.88f);
            }
        }
    }

    public void UpdateBossHealthUI(string name, int hp, int maxHp, bool isAngry)
    {
        if (bossHealthPanel == null) return;
        bossHealthPanel.SetActive(true);
        if (tutorialBanner != null) tutorialBanner.SetActive(false);

        if (bossNameText != null)
        {
            bossNameText.text = isAngry ? $"{name}  [ENRAGED!]" : name;
            bossNameText.color = isAngry ? new Color(1f, 0.34f, 0.24f) : new Color(1f, 0.84f, 0.34f);
        }
        if (bossHealthFill != null)
        {
            bossHealthFill.fillAmount = (maxHp > 0) ? Mathf.Clamp01((float)hp / maxHp) : 0f;
            bossHealthFill.color = isAngry ? new Color(0.98f, 0.16f, 0.12f) : new Color(1f, 0.56f, 0.12f);
        }
    }

    public void HideBossHealthUI()
    {
        if (bossHealthPanel != null) bossHealthPanel.SetActive(false);
    }

    public void SetBossDarkness(float darknessAlpha, bool enraged, float lightningFlash = 0f)
    {
        if (bossDarknessImage != null)
        {
            float a = Mathf.Clamp01(darknessAlpha + bossStepVignettePulse);
            bossDarknessImage.color = enraged
                ? new Color(0.08f, 0.005f, 0.02f, a)
                : new Color(0.015f, 0.008f, 0.045f, a);
        }
        if (bossLightningImage != null)
        {
            float fa = Mathf.Clamp01(lightningFlash * 0.22f);
            bossLightningImage.color = enraged
                ? new Color(1f, 0.28f, 0.22f, fa)
                : new Color(0.70f, 0.78f, 1f, fa);
        }
    }

    public void PulseBossStepVignette(float pulseStrength)
    {
        bossStepVignettePulse = Mathf.Clamp(pulseStrength, 0f, 0.22f);
    }

    public void ResetBossAtmosphere()
    {
        StopCenterBannerCoroutines();
        bossStepVignettePulse = 0f;
        if (bossDarknessImage != null) bossDarknessImage.color = new Color(0.015f, 0.008f, 0.045f, 0f);
        if (bossLightningImage != null) bossLightningImage.color = new Color(0.70f, 0.78f, 1f, 0f);
        HideBossHealthUI();
        if (bossIntroBanner != null) bossIntroBanner.SetActive(false);
    }

    // ================= BESPOKE UGUI HELPER BUILDERS =================

    private Sprite MakeVignetteSprite(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color[] cols = new Color[size * size];
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x - half) / half;
                float ny = (y - half) / half;
                float dist = Mathf.Sqrt(nx * nx + ny * ny);
                float v = Mathf.Clamp01(0.16f + Mathf.Pow(Mathf.Clamp01((dist - 0.25f) / 0.92f), 1.65f) * 0.84f);
                cols[y * size + x] = new Color(1f, 1f, 1f, v);
            }
        }
        tex.SetPixels(cols);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    private Sprite MakeWhiteSprite()
    {
        Texture2D tex = new Texture2D(2, 2);
        Color[] cols = { Color.white, Color.white, Color.white, Color.white };
        tex.SetPixels(cols);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f));
    }

    private GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>();
        return go;
    }

    private void StretchFull(RectTransform rt, float padding = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(padding, padding);
        rt.offsetMax = new Vector2(-padding, -padding);
    }

    private GameObject CreateFlatPanel(string name, Transform parent, Color bgColor, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta, Vector2 pivot)
    {
        GameObject go = CreateUIObject(name, parent);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;
        Image img = go.AddComponent<Image>();
        img.color = bgColor;
        return go;
    }

    private GameObject CreateOrnatePanel(string name, Transform parent, Sprite frameSprite, Color tint, float ppuMult,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta, Vector2 pivot)
    {
        GameObject go = CreateUIObject(name, parent);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;
        Image img = go.AddComponent<Image>();
        if (frameSprite != null)
        {
            img.sprite = frameSprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = ppuMult;
            img.color = tint;
        }
        else
        {
            img.color = new Color(0.05f, 0.08f, 0.14f, 0.92f);
        }
        return go;
    }

    private Text CreateOutlinedText(string name, Transform parent, string content, int fontSize, FontStyle style, Color color, TextAnchor align,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta, Vector2 pivot, float outlineSize = 1.5f)
    {
        GameObject go = CreateUIObject(name, parent);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;

        Text t = go.AddComponent<Text>();
        t.font = uiFont;
        t.text = content;
        t.fontSize = fontSize;
        t.fontStyle = style;
        t.color = color;
        t.alignment = align;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;

        Outline ol = go.AddComponent<Outline>();
        ol.effectColor = new Color(0.02f, 0.03f, 0.06f, 0.95f);
        ol.effectDistance = new Vector2(outlineSize, -outlineSize);
        return t;
    }

    private Text CreateSteampunkButton(string name, Transform parent, string label, Vector2 anchoredPos, Vector2 sizeDelta, UnityEngine.Events.UnityAction onClick)
    {
        GameObject go = CreateOrnatePanel(name, parent, buttonFrameSpr, Color.white, 2.5f,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), anchoredPos, sizeDelta, new Vector2(0.5f, 0.5f));
        Button btn = go.AddComponent<Button>();
        ColorBlock cb = btn.colors;
        cb.normalColor = new Color(0.95f, 0.95f, 0.98f, 1f);
        cb.highlightedColor = new Color(1f, 1f, 1f, 1f);
        cb.pressedColor = new Color(0.65f, 0.92f, 1f, 1f);
        cb.selectedColor = Color.white;
        btn.colors = cb;
        btn.onClick.AddListener(onClick);

        return CreateOutlinedText("Label", go.transform, label, 17, FontStyle.Bold, new Color(0.96f, 0.98f, 1f), TextAnchor.MiddleCenter,
            Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-46f, -4f), new Vector2(0.5f, 0.5f), 1.6f);
    }

    private Slider CreateSeparatedVolumeSlider(Transform parent, string label, Vector2 anchoredPos, bool isMusic)
    {
        GameObject row = CreateUIObject("VolumeRow_" + label, parent);
        RectTransform rowRt = row.GetComponent<RectTransform>();
        rowRt.anchorMin = rowRt.anchorMax = new Vector2(0.5f, 0.5f);
        rowRt.pivot = new Vector2(0.5f, 0.5f);
        rowRt.anchoredPosition = anchoredPos;
        rowRt.sizeDelta = new Vector2(320f, 32f);

        CreateOutlinedText("VolLabel", row.transform, label, 14, FontStyle.Bold, new Color(1f, 0.86f, 0.44f), TextAnchor.MiddleLeft,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(82f, 26f), new Vector2(0f, 0.5f));

        GameObject slGo = CreateUIObject("Slider", row.transform);
        RectTransform slRt = slGo.GetComponent<RectTransform>();
        slRt.anchorMin = slRt.anchorMax = new Vector2(1f, 0.5f);
        slRt.pivot = new Vector2(1f, 0.5f);
        slRt.anchoredPosition = Vector2.zero;
        slRt.sizeDelta = new Vector2(232f, 26f);

        CreateOrnatePanel("Bg", slGo.transform, barFrameSpr, Color.white, 3.2f,
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));

        GameObject fillArea = CreateUIObject("FillArea", slGo.transform);
        RectTransform faRt = fillArea.GetComponent<RectTransform>();
        faRt.anchorMin = Vector2.zero;
        faRt.anchorMax = Vector2.one;
        faRt.offsetMin = new Vector2(28f, 7f);
        faRt.offsetMax = new Vector2(-28f, -7f);

        GameObject fill = CreateFlatPanel("Fill", fillArea.transform, isMusic ? new Color(0.14f, 0.94f, 1f, 1f) : new Color(1f, 0.78f, 0.24f, 1f),
            Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));

        GameObject handleArea = CreateUIObject("HandleArea", slGo.transform);
        RectTransform haRt = handleArea.GetComponent<RectTransform>();
        haRt.anchorMin = Vector2.zero;
        haRt.anchorMax = Vector2.one;
        haRt.offsetMin = new Vector2(30f, 0f);
        haRt.offsetMax = new Vector2(-30f, 0f);

        GameObject handle = CreateUIObject("Handle", handleArea.transform);
        RectTransform hRt = handle.GetComponent<RectTransform>();
        hRt.anchorMin = hRt.anchorMax = new Vector2(0.5f, 0.5f);
        hRt.pivot = new Vector2(0.5f, 0.5f);
        hRt.sizeDelta = new Vector2(22f, 22f);
        Image hImg = handle.AddComponent<Image>();
        Sprite knobSpr = TextureToSprite(dashIconTex);
        if (knobSpr != null)
        {
            hImg.sprite = knobSpr;
            hImg.preserveAspect = true;
            hImg.color = Color.white;
        }
        else
        {
            hImg.color = new Color(1f, 0.86f, 0.44f);
        }

        Slider slider = slGo.AddComponent<Slider>();
        slider.fillRect = fill.GetComponent<RectTransform>();
        slider.handleRect = hRt;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = isMusic
            ? ((AudioManager.Instance != null) ? AudioManager.Instance.MusicVolume : SaveManager.MusicVolume)
            : ((AudioManager.Instance != null) ? AudioManager.Instance.SfxVolume : SaveManager.SfxVolume);
        slider.onValueChanged.AddListener((v) =>
        {
            if (isMusic)
            {
                if (AudioManager.Instance != null) AudioManager.Instance.SetMusicVolume(v);
                else SaveManager.MusicVolume = v;
                if (titleMusicSlider != null && titleMusicSlider != slider) titleMusicSlider.SetValueWithoutNotify(v);
                if (pauseMusicSlider != null && pauseMusicSlider != slider) pauseMusicSlider.SetValueWithoutNotify(v);
            }
            else
            {
                if (AudioManager.Instance != null) AudioManager.Instance.SetSfxVolume(v);
                else SaveManager.SfxVolume = v;
                if (titleSfxSlider != null && titleSfxSlider != slider) titleSfxSlider.SetValueWithoutNotify(v);
                if (pauseSfxSlider != null && pauseSfxSlider != slider) pauseSfxSlider.SetValueWithoutNotify(v);
            }
        });
        return slider;
    }
}
