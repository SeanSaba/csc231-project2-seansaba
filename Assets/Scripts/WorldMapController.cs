using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Interactive 3-Level Overworld Map + Title Screen + Settings Menu (Separate Music & SFX Volume).
/// - Starts on the bespoke Title Screen ("PLAY / WORLD MAP", "SETTINGS", "QUIT") OR returns directly
///   to the World Map after completing a level.
/// - Shows Level 1, Level 2, and Level 3 nodes connected by animated conduit paths.
/// - Locks Level 2 & Level 3 with a Steampunk Padlock until the previous level is finished.
/// - When returning from finishing Level 1 or Level 2, plays a celebratory conduit path-lighting +
///   padlock-shatter + Mini-Kip walking animation across the cavern bridge to the newly unlocked level!
/// </summary>
public class WorldMapController : MonoBehaviour
{
    [Header("Artwork References")]
    [SerializeField] private Texture2D worldMapBackdropTex;
    [SerializeField] private Texture2D titleBackdropTex;
    [SerializeField] private Texture2D panelFrameTex;
    [SerializeField] private Texture2D buttonFrameTex;
    [SerializeField] private Texture2D bossFrameTex;
    [SerializeField] private Texture2D barFrameTex;
    [SerializeField] private Texture2D ribbonFrameTex;
    [SerializeField] private Texture2D padlockTex;
    [SerializeField] private Texture2D kipMarkerTex;
    [SerializeField] private Texture2D[] kipIdleTextures;
    [SerializeField] private Texture2D kipJumpTex;
    [SerializeField] private Texture2D kipFallTex;
    [SerializeField] private Texture2D dashIconTex;

    private Font uiFont;
    private Sprite mapBackdropSpr, titleBackdropSpr, panelSpr, buttonSpr, bossSpr, barSpr, ribbonSpr, padlockSpr, kipSpr, kipJumpSpr, kipFallSpr, knobSpr, whiteSpr;
    private Sprite[] kipIdleSprites;
    private Image kipMarkerImg;
    private float kipIdleAnimTimer;
    private int kipIdleFrameIdx;
    private Coroutine[] nodeShakeRoutines = new Coroutine[3];
    private const float KipStandOffsetY = 64f; // Boots planted cleanly on top of the 134px-tall level card brass frame!

    private GameObject titleOverlay;
    private GameObject mapRoot;
    private GameObject settingsOverlay;
    private GameObject grandFinaleOverlay;

    private Button[] levelButtons = new Button[3];
    private Image[] levelPadlocks = new Image[3];
    private Text[] levelStatusTexts = new Text[3];
    private RectTransform[] levelNodeRects = new RectTransform[3];
    private Image[] pathDots12;
    private Image[] pathDots23;
    private RectTransform kipMarkerRt;
    private Text mapBannerText;
    private Text settingsMuteBtnText;
    private Text settingsFullscreenBtnText;
    private Slider musicSlider;
    private Slider sfxSlider;
    private bool isAnimatingUnlock;

    // Exact focal coordinates on our 1280x720 World Map matching the 3 cavern regions!
    private static readonly Vector2[] NodePositions = new Vector2[]
    {
        new Vector2(-408f, -20f),  // Level 1: Mossy Aether Crystal Caves (Left clearing)
        new Vector2(8f, -54f),     // Level 2: Gale & Rift Suspension Bridge (Center pedestal)
        new Vector2(412f, -18f)    // Level 3: Abyssal Obsidian Citadel (Right volcanic plateau)
    };

    private static readonly string[] LevelTitles = new string[]
    {
        "LEVEL 1\nREACTOR CAVES",
        "LEVEL 2\nGALE & RIFT CATACOMBS",
        "LEVEL 3\nABYSSAL CITADEL"
    };

    private static readonly string[] LevelSubtitles = new string[]
    {
        "Air Dash + Overseer Boss",
        "Wind + Zombie Rifts + Gun + 2x Dash",
        "Flight + Rifts + Omega Boss"
    };

    private static readonly string[] LevelScenes = new string[] { "Level1", "Level2", "Level3" };

    private void Awake()
    {
        Time.timeScale = 1f;
        LoadFont();
        PrepareSprites();
        EnsureEventSystem();
        BuildMapUI();
    }

    private void Start()
    {
        bool skipTitle = SaveManager.SkipTitleOnMapReturn;
        SaveManager.SkipTitleOnMapReturn = false;

        if (titleOverlay != null) titleOverlay.SetActive(!skipTitle);
        if (settingsOverlay != null) settingsOverlay.SetActive(false);
        if (grandFinaleOverlay != null) grandFinaleOverlay.SetActive(false);

        RefreshNodeVisuals();

        if (SaveManager.ShowGrandFinaleEndingOnMap)
        {
            SaveManager.ShowGrandFinaleEndingOnMap = false;
            if (titleOverlay != null) titleOverlay.SetActive(false);
            if (AudioManager.Instance != null) AudioManager.Instance.SwitchToPeaceMusic();
            PlaceKipAtNode(2);
            if (grandFinaleOverlay != null) grandFinaleOverlay.SetActive(true);
            return;
        }

        if (SaveManager.PendingUnlockAnimationFromLevel > 0 && SaveManager.PendingUnlockAnimationToLevel > 0)
        {
            int fromLvl = SaveManager.PendingUnlockAnimationFromLevel;
            int toLvl = SaveManager.PendingUnlockAnimationToLevel;
            SaveManager.PendingUnlockAnimationFromLevel = 0;
            SaveManager.PendingUnlockAnimationToLevel = 0;
            if (titleOverlay != null) titleOverlay.SetActive(false);
            StartCoroutine(AnimateLevelUnlockRoutine(fromLvl, toLvl));
        }
        else
        {
            int currentIdx = Mathf.Clamp(SaveManager.HighestUnlockedLevel - 1, 0, 2);
            PlaceKipAtNode(currentIdx);
        }
    }

    private void Update()
    {
        SaveManager.CheckFullscreenHotkey();
        if (settingsFullscreenBtnText != null)
        {
            string expected = Screen.fullScreen ? "DISPLAY: FULLSCREEN [F11]" : "DISPLAY: WINDOWED [F11]";
            if (settingsFullscreenBtnText.text != expected) settingsFullscreenBtnText.text = expected;
        }

        // Kip stands firmly planted on top of the current level card with subtle breathing/blink idle animation!
        if (kipMarkerRt != null && !isAnimatingUnlock)
        {
            int idx = Mathf.Clamp(SaveManager.HighestUnlockedLevel - 1, 0, 2);
            kipMarkerRt.anchoredPosition = NodePositions[idx] + new Vector2(0f, KipStandOffsetY);
            kipMarkerRt.localScale = Vector3.one;

            if (kipMarkerImg != null && kipIdleSprites != null && kipIdleSprites.Length > 0)
            {
                kipIdleAnimTimer += Time.unscaledDeltaTime;
                if (kipIdleAnimTimer >= 0.22f)
                {
                    kipIdleAnimTimer = 0f;
                    kipIdleFrameIdx = (kipIdleFrameIdx + 1) % kipIdleSprites.Length;
                    kipMarkerImg.sprite = kipIdleSprites[kipIdleFrameIdx];
                }
            }

            // Animate flowing cyan energy pulse along unlocked conduit path dots!
            float wave = Time.unscaledTime * 3.6f;
            int unlockedLvl = SaveManager.HighestUnlockedLevel;
            if (pathDots12 != null && unlockedLvl >= 2)
            {
                for (int i = 0; i < pathDots12.Length; i++)
                {
                    if (pathDots12[i] == null) continue;
                    float p = 0.5f + 0.5f * Mathf.Sin(wave - i * 0.62f);
                    float sc = Mathf.Lerp(0.88f, 1.24f, p);
                    pathDots12[i].rectTransform.localScale = new Vector3(sc, sc, 1f);
                    pathDots12[i].color = Color.Lerp(new Color(0.14f, 0.78f, 0.92f, 0.9f), new Color(0.70f, 1f, 1f, 1f), p);
                }
            }
            if (pathDots23 != null && unlockedLvl >= 3)
            {
                for (int i = 0; i < pathDots23.Length; i++)
                {
                    if (pathDots23[i] == null) continue;
                    float p = 0.5f + 0.5f * Mathf.Sin(wave - i * 0.62f);
                    float sc = Mathf.Lerp(0.88f, 1.24f, p);
                    pathDots23[i].rectTransform.localScale = new Vector3(sc, sc, 1f);
                    pathDots23[i].color = Color.Lerp(new Color(0.14f, 0.78f, 0.92f, 0.9f), new Color(0.70f, 1f, 1f, 1f), p);
                }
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
        mapBackdropSpr = ToSprite(worldMapBackdropTex);
        titleBackdropSpr = ToSprite(titleBackdropTex);
        panelSpr = ToSliced(panelFrameTex, new Vector4(76f, 72f, 76f, 72f));
        buttonSpr = ToSliced(buttonFrameTex, new Vector4(72f, 26f, 72f, 26f));
        bossSpr = ToSliced(bossFrameTex, new Vector4(104f, 62f, 104f, 62f));
        barSpr = ToSliced(barFrameTex, new Vector4(96f, 24f, 96f, 24f));
        ribbonSpr = ToSliced(ribbonFrameTex, new Vector4(84f, 24f, 84f, 24f));
        padlockSpr = ToSprite(padlockTex);
        kipSpr = ToSprite(kipMarkerTex);
        kipJumpSpr = ToSprite(kipJumpTex) ?? kipSpr;
        kipFallSpr = ToSprite(kipFallTex) ?? kipSpr;
        if (kipIdleTextures != null && kipIdleTextures.Length > 0)
        {
            kipIdleSprites = new Sprite[kipIdleTextures.Length];
            for (int i = 0; i < kipIdleTextures.Length; i++) kipIdleSprites[i] = ToSprite(kipIdleTextures[i]) ?? kipSpr;
        }
        else if (kipSpr != null)
        {
            kipIdleSprites = new[] { kipSpr };
        }
        knobSpr = ToSprite(dashIconTex);
    }

    private void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }
    }

    private void BuildMapUI()
    {
        GameObject canvasGo = new GameObject("WorldMapCanvas");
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

        Color cyan = new Color(0.18f, 0.96f, 1f);
        Color gold = new Color(1f, 0.86f, 0.44f);

        // ==================== WORLD MAP ROOT ====================
        mapRoot = CreateObj("WorldMapRoot", root);
        StretchFull(mapRoot.GetComponent<RectTransform>());
        Image bgImg = mapRoot.AddComponent<Image>();
        if (mapBackdropSpr != null) { bgImg.sprite = mapBackdropSpr; bgImg.color = Color.white; }
        else bgImg.color = new Color(0.03f, 0.05f, 0.11f, 1f);

        // Top Header Ribbon
        GameObject header = CreatePanel("MapHeader", mapRoot.transform, ribbonSpr, Color.white, 2.5f,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(680f, 64f), new Vector2(0.5f, 1f));
        mapBannerText = CreateText("MapBannerText", header.transform, "CAVERN WORLD MAP — SELECT AN UNLOCKED LEVEL", 18, FontStyle.Bold, gold, TextAnchor.MiddleCenter,
            Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-86f, -8f), new Vector2(0.5f, 0.5f));

        // Top-Right Settings & Title Buttons (blocked during celebratory unlock animation so state cannot be corrupted!)
        CreateSteampunkButton("MapSettingsBtn", mapRoot.transform, "SETTINGS", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -18f), new Vector2(165f, 48f), new Vector2(1f, 1f), () =>
        {
            if (isAnimatingUnlock) return;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClickSound();
            OpenSettings();
        });
        CreateSteampunkButton("MapTitleBtn", mapRoot.transform, "TITLE", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -18f), new Vector2(145f, 48f), new Vector2(0f, 1f), () =>
        {
            if (isAnimatingUnlock) return;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClickSound();
            if (titleOverlay != null) titleOverlay.SetActive(true);
        });

        // Glowing Conduit Path Dots connecting Level 1 -> Level 2 -> Level 3!
        pathDots12 = BuildConduitPath(mapRoot.transform, NodePositions[0], NodePositions[1], 10, "Path12");
        pathDots23 = BuildConduitPath(mapRoot.transform, NodePositions[1], NodePositions[2], 10, "Path23");

        // 3 Interactive Level Nodes
        for (int i = 0; i < 3; i++)
        {
            int levelNum = i + 1;
            GameObject node = CreatePanel($"LevelNode_{levelNum}", mapRoot.transform, (i == 2 ? bossSpr : panelSpr), Color.white, (i == 2 ? 2.8f : 3.2f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), NodePositions[i], new Vector2(246f, 134f), new Vector2(0.5f, 0.5f));
            levelNodeRects[i] = node.GetComponent<RectTransform>();

            Button btn = node.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            cb.pressedColor = new Color(0.72f, 0.95f, 1f, 1f);
            btn.colors = cb;
            int capturedLevel = levelNum;
            btn.onClick.AddListener(() => OnLevelNodeClicked(capturedLevel));
            levelButtons[i] = btn;

            CreateText($"LTitle_{levelNum}", node.transform, LevelTitles[i], 15, FontStyle.Bold, (i == 2 ? new Color(1f, 0.42f, 0.30f) : cyan), TextAnchor.MiddleCenter,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -18f), new Vector2(-34f, 44f), new Vector2(0.5f, 1f));
            CreateText($"LSub_{levelNum}", node.transform, LevelSubtitles[i], 11, FontStyle.Normal, new Color(0.90f, 0.94f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, -10f), new Vector2(-36f, 30f), new Vector2(0.5f, 0.5f));
            levelStatusTexts[i] = CreateText($"LStat_{levelNum}", node.transform, "READY", 13, FontStyle.Bold, gold, TextAnchor.MiddleCenter,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 18f), new Vector2(-36f, 24f), new Vector2(0.5f, 0f));

            // Steampunk Padlock overlay on locked levels
            GameObject lockGo = CreateObj($"Padlock_{levelNum}", node.transform);
            RectTransform lRt = lockGo.GetComponent<RectTransform>();
            lRt.anchorMin = lRt.anchorMax = new Vector2(0.5f, 0.5f);
            lRt.pivot = new Vector2(0.5f, 0.5f);
            lRt.anchoredPosition = new Vector2(0f, 2f);
            lRt.sizeDelta = new Vector2(68f, 68f);
            Image lockImg = lockGo.AddComponent<Image>();
            lockImg.preserveAspect = true;
            if (padlockSpr != null) lockImg.sprite = padlockSpr;
            else lockImg.color = gold;
            lockImg.raycastTarget = false;
            levelPadlocks[i] = lockImg;
        }

        // Animated Kip Scout standing right on top of each level card (bottom-center pivot at boots!)
        GameObject kipGo = CreateObj("KipMapMarker", mapRoot.transform);
        kipMarkerRt = kipGo.GetComponent<RectTransform>();
        kipMarkerRt.anchorMin = kipMarkerRt.anchorMax = new Vector2(0.5f, 0.5f);
        kipMarkerRt.pivot = new Vector2(0.5f, 0f);
        kipMarkerRt.sizeDelta = new Vector2(96f, 96f);
        kipMarkerImg = kipGo.AddComponent<Image>();
        kipMarkerImg.preserveAspect = true;
        if (kipSpr != null) kipMarkerImg.sprite = kipSpr;
        kipMarkerImg.raycastTarget = false;

        // Bottom Map Controls Legend Plaque
        GameObject botPlaque = CreatePanel("MapFooter", mapRoot.transform, ribbonSpr, Color.white, 3.0f,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(740f, 46f), new Vector2(0.5f, 0f));
        CreateText("MapFooterTxt", botPlaque.transform, "COMPLETE EACH LEVEL TO UNLOCK THE NEXT  |  PROGRESS & VOLUME SETTINGS AUTO-SAVE", 13, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter,
            Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-88f, -6f), new Vector2(0.5f, 0.5f));

        // ==================== TITLE SCREEN OVERLAY ====================
        titleOverlay = CreateObj("TitleOverlay", root);
        StretchFull(titleOverlay.GetComponent<RectTransform>());
        Image tBg = titleOverlay.AddComponent<Image>();
        if (titleBackdropSpr != null) { tBg.sprite = titleBackdropSpr; tBg.color = Color.white; }
        else tBg.color = new Color(0.02f, 0.03f, 0.07f, 0.94f);

        GameObject tBox = CreatePanel("TitleBox", titleOverlay.transform, panelSpr, new Color(1f, 1f, 1f, 0.96f), 2.2f,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680f, 540f), new Vector2(0.5f, 0.5f));
        CreateText("TitleMain", tBox.transform, "KIP: CAVERN CONDUIT", 36, FontStyle.Bold, cyan, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -44f), new Vector2(580f, 48f), new Vector2(0.5f, 1f), 2.5f);
        CreateText("TitleSub", tBox.transform, "CSC 231 - Project 3: Full 3-Level Edition", 17, FontStyle.Italic, gold, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -94f), new Vector2(580f, 28f), new Vector2(0.5f, 1f));
        CreateText("TitleDesc", tBox.transform,
            "Guide Kip across three escalating subterranean worlds:\n" +
            "Master Air Dash, Double Dash, Wind Gales, Zombie Rift Blasters, and Propeller Flight\n" +
            "to conquer the Dread Conduit Overseers and save the Sunken Archive!\n\n" +
            "[A/D] Move  |  [SPACE] Jump / Fly  |  [SHIFT] Dash  |  [F / Click] Blaster",
            14, FontStyle.Normal, new Color(0.92f, 0.96f, 1f), TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -134f), new Vector2(560f, 130f), new Vector2(0.5f, 1f));

        CreateSteampunkButton("PlayMapBtn", tBox.transform, "OPEN WORLD MAP", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -26f), new Vector2(340f, 56f), new Vector2(0.5f, 0.5f), () =>
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClickSound();
            titleOverlay.SetActive(false);
        });
        CreateSteampunkButton("TitleSettingsBtn", tBox.transform, "SETTINGS (AUDIO)", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -96f), new Vector2(340f, 50f), new Vector2(0.5f, 0.5f), () =>
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClickSound();
            OpenSettings();
        });
        CreateSteampunkButton("TitleQuitBtn", tBox.transform, "QUIT GAME", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -160f), new Vector2(340f, 50f), new Vector2(0.5f, 0.5f), QuitApp);

        // ==================== SETTINGS OVERLAY (SEPARATE MUSIC & SFX VOLUME + FULLSCREEN!) ====================
        settingsOverlay = CreateFlat("SettingsOverlay", root, new Color(0.01f, 0.02f, 0.06f, 0.84f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
        GameObject sBox = CreatePanel("SettingsBox", settingsOverlay.transform, panelSpr, Color.white, 2.3f,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(540f, 500f), new Vector2(0.5f, 0.5f));
        CreateText("SettingsTitle", sBox.transform, "AUDIO & SETTINGS", 28, FontStyle.Bold, cyan, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(440f, 40f), new Vector2(0.5f, 1f), 2f);

        musicSlider = CreateAudioSlider(sBox.transform, "MUSIC:", new Vector2(0f, 94f), SaveManager.MusicVolume, (v) =>
        {
            if (AudioManager.Instance != null) AudioManager.Instance.SetMusicVolume(v);
            else SaveManager.MusicVolume = v;
        });
        sfxSlider = CreateAudioSlider(sBox.transform, "SFX:", new Vector2(0f, 38f), SaveManager.SfxVolume, (v) =>
        {
            if (AudioManager.Instance != null) AudioManager.Instance.SetSfxVolume(v);
            else SaveManager.SfxVolume = v;
        });

        settingsFullscreenBtnText = CreateSteampunkButton("SettingsFullscreenBtn", sBox.transform,
            Screen.fullScreen ? "DISPLAY: FULLSCREEN [F11]" : "DISPLAY: WINDOWED [F11]",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -22f), new Vector2(330f, 46f), new Vector2(0.5f, 0.5f), () =>
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClickSound();
            SaveManager.ToggleFullscreen();
            if (settingsFullscreenBtnText != null)
            {
                settingsFullscreenBtnText.text = !Screen.fullScreen ? "DISPLAY: FULLSCREEN [F11]" : "DISPLAY: WINDOWED [F11]";
            }
        });
        settingsMuteBtnText = CreateSteampunkButton("SettingsMuteBtn", sBox.transform, SaveManager.IsMuted ? "UNMUTE ALL AUDIO" : "MUTE ALL AUDIO",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -78f), new Vector2(330f, 46f), new Vector2(0.5f, 0.5f), () =>
        {
            if (AudioManager.Instance != null) AudioManager.Instance.ToggleMute();
            else SaveManager.IsMuted = !SaveManager.IsMuted;
            if (settingsMuteBtnText != null) settingsMuteBtnText.text = SaveManager.IsMuted ? "UNMUTE ALL AUDIO" : "MUTE ALL AUDIO";
        });
        CreateSteampunkButton("ResetSaveBtn", sBox.transform, "RESET SAVED PROGRESS", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -134f), new Vector2(330f, 44f), new Vector2(0.5f, 0.5f), () =>
        {
            if (isAnimatingUnlock) return;
            SaveManager.ResetAllProgress();
            RefreshNodeVisuals();
            PlaceKipAtNode(0);
            if (mapBannerText != null) mapBannerText.text = "PROGRESS RESET — START AT LEVEL 1!";
        });
        CreateSteampunkButton("CloseSettingsBtn", sBox.transform, "BACK", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -194f), new Vector2(260f, 46f), new Vector2(0.5f, 0.5f), () =>
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClickSound();
            settingsOverlay.SetActive(false);
        });
        settingsOverlay.SetActive(false);

        // ==================== GRAND FINALE ENDING SCREEN (AFTER BEATING LEVEL 3!) ====================
        grandFinaleOverlay = CreateFlat("GrandFinaleOverlay", root, new Color(0.01f, 0.03f, 0.07f, 0.85f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
        GameObject fBox = CreatePanel("FinaleBox", grandFinaleOverlay.transform, panelSpr, Color.white, 2.2f,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, 480f), new Vector2(0.5f, 0.5f));
        CreateText("FinaleTitle", fBox.transform, "VICTORY — THE CAVERN IS SAVED!", 30, FontStyle.Bold, cyan, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -44f), new Vector2(560f, 46f), new Vector2(0.5f, 1f), 2.5f);
        CreateText("FinaleSub", fBox.transform, "All 3 Levels Completed & Omega Dread Overseer Destroyed!", 17, FontStyle.Italic, gold, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -96f), new Vector2(560f, 30f), new Vector2(0.5f, 1f));
        CreateText("FinaleBody", fBox.transform,
            "With every Aether Crystal reclaimed, every Rift sealed, and all three\n" +
            "Dread Overseers vanquished, Kip has restored light, peace, and freedom\n" +
            "to the Sunken Archive forever.\n\nThank you for playing KIP: CAVERN CONDUIT!",
            15, FontStyle.Normal, Color.white, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -142f), new Vector2(540f, 120f), new Vector2(0.5f, 1f));

        CreateSteampunkButton("FinaleBackBtn", fBox.transform, "BACK", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -48f), new Vector2(330f, 52f), new Vector2(0.5f, 0.5f), () =>
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClickSound();
            grandFinaleOverlay.SetActive(false);
        });
        CreateSteampunkButton("FinaleRestartBtn", fBox.transform, "RESTART FROM LEVEL 1", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -110f), new Vector2(330f, 48f), new Vector2(0.5f, 0.5f), () =>
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClickSound();
            SaveManager.ResetAllProgress();
            GameManager.SkipTitleOnNextLoad = true;
            SceneManager.LoadScene("Level1");
        });
        CreateSteampunkButton("FinaleQuitBtn", fBox.transform, "QUIT GAME", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -168f), new Vector2(330f, 46f), new Vector2(0.5f, 0.5f), QuitApp);
        grandFinaleOverlay.SetActive(false);
    }

    private Image[] BuildConduitPath(Transform parent, Vector2 fromPos, Vector2 toPos, int count, string prefix)
    {
        Image[] dots = new Image[count];
        for (int i = 0; i < count; i++)
        {
            float t = (i + 1f) / (count + 1f);
            Vector2 p = Vector2.Lerp(fromPos, toPos, t);
            // Gentle bridge arc curve between nodes!
            p.y -= Mathf.Sin(t * Mathf.PI) * 28f;
            GameObject dot = CreateObj($"{prefix}_{i}", parent);
            RectTransform rt = dot.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = p;
            rt.sizeDelta = new Vector2(18f, 18f);
            Image img = dot.AddComponent<Image>();
            img.sprite = whiteSpr;
            img.color = new Color(0.25f, 0.30f, 0.38f, 0.75f);
            img.raycastTarget = false;
            dots[i] = img;
        }
        return dots;
    }

    private void RefreshNodeVisuals()
    {
        int unlocked = SaveManager.HighestUnlockedLevel;
        int completed = SaveManager.HighestCompletedLevel;

        for (int i = 0; i < 3; i++)
        {
            int levelNum = i + 1;
            bool isUnlocked = (levelNum <= unlocked);
            bool isDone = (levelNum <= completed);

            if (levelPadlocks[i] != null) levelPadlocks[i].gameObject.SetActive(!isUnlocked);
            Image nodeImg = levelButtons[i].GetComponent<Image>();
            if (nodeImg != null) nodeImg.color = isUnlocked ? Color.white : new Color(0.42f, 0.44f, 0.50f, 0.92f);

            if (levelStatusTexts[i] != null)
            {
                if (isDone)
                {
                    float bestT = SaveManager.GetBestTime(levelNum);
                    int bestG = SaveManager.GetBestGems(levelNum);
                    string stats = (bestT > 0.1f)
                        ? $"CLEAR  |  {(int)(bestT / 60):00}:{(int)(bestT % 60):00}  |  {bestG} GEMS"
                        : "COMPLETED  [PLAY AGAIN]";
                    levelStatusTexts[i].text = stats;
                    levelStatusTexts[i].color = new Color(0.32f, 1f, 0.62f);
                }
                else if (isUnlocked)
                {
                    levelStatusTexts[i].text = "UNLOCKED — CLICK TO PLAY";
                    levelStatusTexts[i].color = new Color(1f, 0.88f, 0.38f);
                }
                else
                {
                    levelStatusTexts[i].text = $"LOCKED (FINISH LEVEL {levelNum - 1})";
                    levelStatusTexts[i].color = new Color(1f, 0.42f, 0.36f);
                }
            }
        }

        Color litCol = new Color(0.18f, 0.96f, 1f, 1f);
        Color dimCol = new Color(0.22f, 0.28f, 0.36f, 0.65f);
        for (int i = 0; i < pathDots12.Length; i++) pathDots12[i].color = (unlocked >= 2) ? litCol : dimCol;
        for (int i = 0; i < pathDots23.Length; i++) pathDots23[i].color = (unlocked >= 3) ? litCol : dimCol;
    }

    private void PlaceKipAtNode(int nodeIdx)
    {
        if (kipMarkerRt != null)
        {
            kipMarkerRt.anchoredPosition = NodePositions[Mathf.Clamp(nodeIdx, 0, 2)] + new Vector2(0f, KipStandOffsetY);
            kipMarkerRt.localScale = Vector3.one;
        }
        if (kipMarkerImg != null && kipSpr != null)
        {
            kipMarkerImg.sprite = kipSpr;
        }
    }

    private IEnumerator AnimateLevelUnlockRoutine(int fromLevel, int toLevel)
    {
        isAnimatingUnlock = true;
        int fromIdx = Mathf.Clamp(fromLevel - 1, 0, 2);
        int toIdx = Mathf.Clamp(toLevel - 1, 0, 2);
        Image[] pathDots = (fromLevel == 1) ? pathDots12 : pathDots23;

        // Keep destination visually locked until Kip leaps onto its top and shatters the padlock!
        if (levelPadlocks[toIdx] != null) levelPadlocks[toIdx].gameObject.SetActive(true);
        for (int i = 0; i < pathDots.Length; i++) pathDots[i].color = new Color(0.22f, 0.28f, 0.36f, 0.65f);
        PlaceKipAtNode(fromIdx);

        if (mapBannerText != null)
        {
            mapBannerText.text = $"LEVEL {fromLevel} COMPLETE! KIP LEAPS TO LEVEL {toLevel}!";
        }
        if (AudioManager.Instance != null) AudioManager.Instance.PlayMapUnlockSound();

        yield return new WaitForSecondsRealtime(0.42f);

        // 1. Crouch anticipation right on top of the completed level card!
        float crouchDur = 0.18f;
        float ce = 0f;
        while (ce < crouchDur)
        {
            float ct = ce / crouchDur;
            kipMarkerRt.localScale = new Vector3(Mathf.Lerp(1f, 1.18f, ct), Mathf.Lerp(1f, 0.78f, ct), 1f);
            ce += Time.unscaledDeltaTime;
            yield return null;
        }

        // 2. Heroic parabolic jump directly from top of accomplished level to top of next level!
        if (AudioManager.Instance != null) AudioManager.Instance.PlayJumpSound();
        if (kipMarkerImg != null && kipJumpSpr != null) kipMarkerImg.sprite = kipJumpSpr;

        Vector2 startPos = NodePositions[fromIdx] + new Vector2(0f, KipStandOffsetY);
        Vector2 endPos = NodePositions[toIdx] + new Vector2(0f, KipStandOffsetY);
        float jumpDur = 0.92f;
        float arcHeight = 205f;
        float elapsed = 0f;
        int litDotCursor = 0;

        while (elapsed < jumpDur)
        {
            float t = Mathf.Clamp01(elapsed / jumpDur);
            // Smooth horizontal ease + true parabolic vertical arc: 4*t*(1-t) peaks cleanly at 1.0 when t=0.5!
            Vector2 p = Vector2.Lerp(startPos, endPos, t);
            p.y += 4f * t * (1f - t) * arcHeight;
            kipMarkerRt.anchoredPosition = p;

            // Stretch on takeoff, switch to Fall sprite after apex!
            if (t < 0.22f)
            {
                kipMarkerRt.localScale = new Vector3(0.86f, 1.16f, 1f);
            }
            else if (t < 0.52f)
            {
                kipMarkerRt.localScale = Vector3.one;
            }
            else
            {
                if (kipMarkerImg != null && kipFallSpr != null) kipMarkerImg.sprite = kipFallSpr;
                kipMarkerRt.localScale = new Vector3(0.94f, 1.08f, 1f);
            }

            // Light up conduit path dots progressively underneath Kip's leap!
            int targetDot = Mathf.FloorToInt(t * pathDots.Length);
            while (litDotCursor <= targetDot && litDotCursor < pathDots.Length)
            {
                pathDots[litDotCursor].color = new Color(0.18f, 0.96f, 1f, 1f);
                pathDots[litDotCursor].rectTransform.localScale = new Vector3(1.42f, 1.42f, 1f);
                if (litDotCursor > 0) pathDots[litDotCursor - 1].rectTransform.localScale = Vector3.one;
                litDotCursor++;
            }

            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
        for (int i = 0; i < pathDots.Length; i++)
        {
            pathDots[i].color = new Color(0.18f, 0.96f, 1f, 1f);
            pathDots[i].rectTransform.localScale = Vector3.one;
        }

        // 3. Land squarely on top of the next level card with squash-and-stretch impact!
        kipMarkerRt.anchoredPosition = endPos;
        if (kipMarkerImg != null && kipSpr != null) kipMarkerImg.sprite = kipSpr;
        if (AudioManager.Instance != null) AudioManager.Instance.PlayLandSound();

        float landDur = 0.22f;
        float le = 0f;
        while (le < landDur)
        {
            float lt = le / landDur;
            float sq = Mathf.Sin(lt * Mathf.PI);
            kipMarkerRt.localScale = new Vector3(1f + sq * 0.24f, 1f - sq * 0.22f, 1f);
            le += Time.unscaledDeltaTime;
            yield return null;
        }
        kipMarkerRt.localScale = Vector3.one;

        // 4. Padlock dramatic shake & pop open right beneath Kip's boots!
        if (levelPadlocks[toIdx] != null)
        {
            RectTransform lRt = levelPadlocks[toIdx].rectTransform;
            float sDur = 0.35f;
            float se = 0f;
            while (se < sDur)
            {
                float u = se / sDur;
                lRt.anchoredPosition = new Vector2(Mathf.Sin(u * 42f) * 8f, 2f);
                lRt.localScale = Vector3.one * (1f + u * 0.45f);
                levelPadlocks[toIdx].color = new Color(1f, 1f, 1f, 1f - u);
                se += Time.unscaledDeltaTime;
                yield return null;
            }
            lRt.anchoredPosition = new Vector2(0f, 2f);
            lRt.localScale = Vector3.one;
            levelPadlocks[toIdx].color = Color.white;
            levelPadlocks[toIdx].gameObject.SetActive(false);
        }

        RefreshNodeVisuals();
        if (mapBannerText != null)
        {
            mapBannerText.text = $"LEVEL {toLevel} UNLOCKED! CLICK LEVEL {toLevel} TO BEGIN!";
        }

        // Celebratory pulse on newly unlocked node
        RectTransform nRt = levelNodeRects[toIdx];
        float pDur = 0.36f;
        float pe = 0f;
        while (pe < pDur)
        {
            float s = 1f + Mathf.Sin((pe / pDur) * Mathf.PI) * 0.14f;
            nRt.localScale = new Vector3(s, s, 1f);
            pe += Time.unscaledDeltaTime;
            yield return null;
        }
        nRt.localScale = Vector3.one;
        isAnimatingUnlock = false;
    }

    private void OnLevelNodeClicked(int levelNumber)
    {
        if (isAnimatingUnlock) return;
        if (!SaveManager.IsLevelUnlocked(levelNumber))
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUILockedSound();
            if (mapBannerText != null) mapBannerText.text = $"LEVEL {levelNumber} IS LOCKED! COMPLETE LEVEL {levelNumber - 1} FIRST!";
            int idx = levelNumber - 1;
            if (nodeShakeRoutines[idx] != null) StopCoroutine(nodeShakeRoutines[idx]);
            nodeShakeRoutines[idx] = StartCoroutine(ShakeNodeRoutine(idx));
            return;
        }

        if (AudioManager.Instance != null) AudioManager.Instance.PlayUIClickSound();
        GameManager.SkipTitleOnNextLoad = true;
        SceneManager.LoadScene(LevelScenes[levelNumber - 1]);
    }

    private IEnumerator ShakeNodeRoutine(int idx)
    {
        RectTransform rt = levelNodeRects[idx];
        if (rt == null) yield break;
        Vector2 orig = NodePositions[idx]; // Always anchor back to exact NodePositions[idx] — ZERO drift on spam clicks!
        float elapsed = 0f;
        while (elapsed < 0.25f)
        {
            rt.anchoredPosition = orig + new Vector2(Mathf.Sin(elapsed * 55f) * 8f, 0f);
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
        rt.anchoredPosition = orig;
        nodeShakeRoutines[idx] = null;
    }

    private void OpenSettings()
    {
        if (musicSlider != null) musicSlider.SetValueWithoutNotify(SaveManager.MusicVolume);
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(SaveManager.SfxVolume);
        if (settingsMuteBtnText != null) settingsMuteBtnText.text = SaveManager.IsMuted ? "UNMUTE ALL AUDIO" : "MUTE ALL AUDIO";
        if (settingsOverlay != null) settingsOverlay.SetActive(true);
    }

    private void QuitApp()
    {
#if UNITY_WEBGL
        if (titleOverlay != null) titleOverlay.SetActive(true);
        if (grandFinaleOverlay != null) grandFinaleOverlay.SetActive(false);
#elif UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ==================== UGUI HELPERS ====================

    private Sprite ToSprite(Texture2D t) => t == null ? null : Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f);
    private Sprite ToSliced(Texture2D t, Vector4 b) => t == null ? null : Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, b);
    private Sprite MakeWhiteSprite()
    {
        Texture2D t = new Texture2D(2, 2);
        t.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
        t.Apply();
        return Sprite.Create(t, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f));
    }
    private GameObject CreateObj(string n, Transform p)
    {
        GameObject g = new GameObject(n);
        g.transform.SetParent(p, false);
        g.AddComponent<RectTransform>();
        return g;
    }
    private void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }
    private GameObject CreateFlat(string n, Transform p, Color c, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 sz, Vector2 piv)
    {
        GameObject g = CreateObj(n, p);
        RectTransform rt = g.GetComponent<RectTransform>();
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = piv; rt.anchoredPosition = pos; rt.sizeDelta = sz;
        g.AddComponent<Image>().color = c;
        return g;
    }
    private GameObject CreatePanel(string n, Transform p, Sprite s, Color c, float ppu, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 sz, Vector2 piv)
    {
        GameObject g = CreateObj(n, p);
        RectTransform rt = g.GetComponent<RectTransform>();
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = piv; rt.anchoredPosition = pos; rt.sizeDelta = sz;
        Image img = g.AddComponent<Image>();
        if (s != null) { img.sprite = s; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = ppu; img.color = c; }
        else img.color = new Color(0.06f, 0.09f, 0.16f, 0.94f);
        return g;
    }
    private Text CreateText(string n, Transform p, string txt, int fs, FontStyle st, Color c, TextAnchor al, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 sz, Vector2 piv, float ol = 1.5f)
    {
        GameObject g = CreateObj(n, p);
        RectTransform rt = g.GetComponent<RectTransform>();
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = piv; rt.anchoredPosition = pos; rt.sizeDelta = sz;
        Text t = g.AddComponent<Text>();
        t.font = uiFont; t.text = txt; t.fontSize = fs; t.fontStyle = st; t.color = c; t.alignment = al;
        t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
        Outline o = g.AddComponent<Outline>();
        o.effectColor = new Color(0.02f, 0.03f, 0.06f, 0.95f);
        o.effectDistance = new Vector2(ol, -ol);
        return t;
    }
    private Text CreateSteampunkButton(string n, Transform p, string lbl, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 sz, Vector2 piv, UnityEngine.Events.UnityAction act)
    {
        GameObject g = CreatePanel(n, p, buttonSpr, Color.white, 2.5f, aMin, aMax, pos, sz, piv);
        Button b = g.AddComponent<Button>();
        ColorBlock cb = b.colors;
        cb.normalColor = new Color(0.95f, 0.96f, 1f, 1f);
        cb.highlightedColor = Color.white;
        cb.pressedColor = new Color(0.65f, 0.92f, 1f, 1f);
        b.colors = cb;
        b.onClick.AddListener(act);
        return CreateText("Label", g.transform, lbl, 16, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-40f, -4f), new Vector2(0.5f, 0.5f), 1.6f);
    }
    private Slider CreateAudioSlider(Transform p, string lbl, Vector2 pos, float initVal, UnityEngine.Events.UnityAction<float> onVal)
    {
        GameObject row = CreateObj("SliderRow_" + lbl, p);
        RectTransform rRt = row.GetComponent<RectTransform>();
        rRt.anchorMin = rRt.anchorMax = new Vector2(0.5f, 0.5f); rRt.pivot = new Vector2(0.5f, 0.5f);
        rRt.anchoredPosition = pos; rRt.sizeDelta = new Vector2(360f, 34f);

        CreateText("Lbl", row.transform, lbl, 16, FontStyle.Bold, new Color(1f, 0.86f, 0.44f), TextAnchor.MiddleLeft,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(96f, 28f), new Vector2(0f, 0.5f));

        GameObject slGo = CreateObj("Slider", row.transform);
        RectTransform slRt = slGo.GetComponent<RectTransform>();
        slRt.anchorMin = slRt.anchorMax = new Vector2(1f, 0.5f); slRt.pivot = new Vector2(1f, 0.5f);
        slRt.anchoredPosition = Vector2.zero; slRt.sizeDelta = new Vector2(256f, 28f);

        CreatePanel("Bg", slGo.transform, barSpr, Color.white, 3.2f, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));

        GameObject fillArea = CreateObj("FillArea", slGo.transform);
        RectTransform fa = fillArea.GetComponent<RectTransform>();
        fa.anchorMin = Vector2.zero; fa.anchorMax = Vector2.one; fa.offsetMin = new Vector2(28f, 7f); fa.offsetMax = new Vector2(-28f, -7f);
        GameObject fill = CreateFlat("Fill", fillArea.transform, new Color(0.14f, 0.94f, 1f, 1f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));

        GameObject handleArea = CreateObj("HandleArea", slGo.transform);
        RectTransform ha = handleArea.GetComponent<RectTransform>();
        ha.anchorMin = Vector2.zero; ha.anchorMax = Vector2.one; ha.offsetMin = new Vector2(30f, 0f); ha.offsetMax = new Vector2(-30f, 0f);

        GameObject handle = CreateObj("Handle", handleArea.transform);
        RectTransform hRt = handle.GetComponent<RectTransform>();
        hRt.anchorMin = hRt.anchorMax = new Vector2(0.5f, 0.5f); hRt.pivot = new Vector2(0.5f, 0.5f); hRt.sizeDelta = new Vector2(24f, 24f);
        Image hImg = handle.AddComponent<Image>();
        if (knobSpr != null) { hImg.sprite = knobSpr; hImg.preserveAspect = true; }
        else hImg.color = new Color(1f, 0.86f, 0.44f);

        Slider sl = slGo.AddComponent<Slider>();
        sl.fillRect = fill.GetComponent<RectTransform>();
        sl.handleRect = hRt;
        sl.minValue = 0f; sl.maxValue = 1f;
        sl.value = initVal;
        sl.onValueChanged.AddListener(onVal);
        return sl;
    }
}
