using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Hand-builds the Project 3 Unity scenes:
/// - Assets/Scenes/WorldMap.unity (Interactive 3-Level Overworld Map, Title Screen, Separate Music/SFX Settings, Unlock Animations)
/// - Assets/Scenes/Level2.unity (Gale & Rift Catacombs: Wind Zones, 2 Zombie Rift Chambers + Aether Blaster, Double Dash, 18 HP Storm Rift Overseer)
/// - Assets/Scenes/Level3.unity (Abyssal Obsidian Citadel: Propeller Flight + Double Dash, Heavy Winds, 2 Zombie Rifts, 24 HP Omega Abyssal Overseer)
/// </summary>
public static class Project3SceneBuilder
{
    internal static bool SkipImporters = false;

    [MenuItem("Tools/Build World Map Scene")]
    public static void BuildWorldMapScene()
    {
        if (!Directory.Exists("Assets/Scenes")) Directory.CreateDirectory("Assets/Scenes");
        if (!SkipImporters)
        {
            AssetDatabase.Refresh();
            LevelBuilder.ConfigureSpriteImporters();
            LevelBuilder.ConfigureAudioImporters();
        }

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Main Camera + Audio Listener
        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        Camera cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5.5f;
        cam.backgroundColor = new Color(0.02f, 0.03f, 0.08f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        UniversalAdditionalCameraData urpCamData = camGo.AddComponent<UniversalAdditionalCameraData>();
        urpCamData.renderPostProcessing = false;
        camGo.AddComponent<AudioListener>();
        camGo.transform.position = new Vector3(0f, 0f, -10f);

        // AudioManager (persists separate Music & SFX settings + plays pleasant World Map soundtrack & Map Unlock SFX!)
        GameObject mgrGo = new GameObject("WorldMapManagers");
        AudioManager am = mgrGo.AddComponent<AudioManager>();
        WireAudioManager(am, "Assets/Audio/music_worldmap.wav");

        // WorldMapController (Title Screen + Interactive 3-Node Map + Settings + Grand Finale)
        WorldMapController wmc = mgrGo.AddComponent<WorldMapController>();
        mgrGo.AddComponent<LivePlaytestBot>();
        SerializedObject wSo = new SerializedObject(wmc);
        wSo.FindProperty("worldMapBackdropTex").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/UI/UI_WorldMapBackdrop.png");
        wSo.FindProperty("titleBackdropTex").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/UI/UI_TitleBackdrop.png");
        wSo.FindProperty("panelFrameTex").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/UI/UI_PanelFrame.png");
        wSo.FindProperty("buttonFrameTex").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/UI/UI_ButtonFrame.png");
        wSo.FindProperty("bossFrameTex").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/UI/UI_BossFrame.png");
        wSo.FindProperty("barFrameTex").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/UI/UI_BarFrame.png");
        wSo.FindProperty("ribbonFrameTex").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/UI/UI_RibbonFrame.png");
        wSo.FindProperty("padlockTex").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/UI/UI_Padlock.png");
        wSo.FindProperty("kipMarkerTex").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/Characters/Kip_Idle_0.png");
        wSo.FindProperty("kipJumpTex").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/Characters/Kip_Jump_1.png");
        wSo.FindProperty("kipFallTex").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/Characters/Kip_Fall_1.png");
        SerializedProperty idleTexProp = wSo.FindProperty("kipIdleTextures");
        idleTexProp.arraySize = 4;
        for (int i = 0; i < 4; i++)
        {
            idleTexProp.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Sprites/Characters/Kip_Idle_{i}.png");
        }
        wSo.FindProperty("dashIconTex").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/UI/DashIcon.png");
        wSo.ApplyModifiedProperties();

        string scenePath = "Assets/Scenes/WorldMap.unity";
        EditorSceneManager.SaveScene(scene, scenePath);
        Debug.Log($"WorldMap Scene built cleanly and saved to {scenePath}!");
    }

    [MenuItem("Tools/Build Level 2 Scene")]
    public static void BuildLevel2Scene()
    {
        BuildExtendedLevel(2);
    }

    [MenuItem("Tools/Build Level 3 Scene")]
    public static void BuildLevel3Scene()
    {
        BuildExtendedLevel(3);
    }

    private static void WireAudioManager(AudioManager am, string customMusicPath)
    {
        SerializedObject amSo = new SerializedObject(am);
        amSo.FindProperty("jumpClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_jump.wav");
        amSo.FindProperty("landClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_land.wav");
        amSo.FindProperty("impactClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_impact.wav");
        amSo.FindProperty("dashClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_dash.wav");
        amSo.FindProperty("collectClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_collect.wav");
        amSo.FindProperty("hurtClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_hurt.wav");
        amSo.FindProperty("playerDeathClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_player_death.wav");
        amSo.FindProperty("checkpointClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_checkpoint.wav");
        amSo.FindProperty("winClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_win.wav");
        amSo.FindProperty("musicLoopClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(customMusicPath);
        amSo.FindProperty("musicPeaceLoopClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/music_peace_loop.wav");
        amSo.FindProperty("jumpPeaceClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_jump_peace.wav");
        amSo.FindProperty("landPeaceClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_land_peace.wav");
        amSo.FindProperty("dashPeaceClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_dash_peace.wav");
        amSo.FindProperty("collectPeaceClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_collect_peace.wav");
        amSo.FindProperty("bossIntroClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_boss_intro.wav");
        amSo.FindProperty("bossRoarClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_boss_roar.wav");
        amSo.FindProperty("bossTauntClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_boss_taunt.wav");
        amSo.FindProperty("bossStepClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_boss_step.wav");
        amSo.FindProperty("bossChargeClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_boss_charge.wav");
        amSo.FindProperty("gunShootClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_gun_shoot.wav");
        amSo.FindProperty("zombieGroanClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_zombie_groan.wav");
        amSo.FindProperty("zombieDieClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_zombie_die.wav");
        amSo.FindProperty("riftWarpClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_rift_warp.wav");
        amSo.FindProperty("windWhooshClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_wind_whoosh.wav");
        amSo.FindProperty("flightHumClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_flight_hum.wav");
        amSo.FindProperty("mapUnlockClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_map_unlock.wav");
        amSo.FindProperty("zombiesComingClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_zombies_coming.wav");
        amSo.FindProperty("zombieHordeClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_zombie_horde.wav");
        amSo.ApplyModifiedProperties();
    }

    private static void BuildExtendedLevel(int levelNum)
    {
        bool isL3 = (levelNum == 3);
        string scenePath = isL3 ? "Assets/Scenes/Level3.unity" : "Assets/Scenes/Level2.unity";

        if (!Directory.Exists("Assets/Materials")) Directory.CreateDirectory("Assets/Materials");
        if (!Directory.Exists("Assets/Scenes")) Directory.CreateDirectory("Assets/Scenes");
        if (!Directory.Exists("Assets/Animations")) Directory.CreateDirectory("Assets/Animations");

        if (!SkipImporters)
        {
            AssetDatabase.Refresh();
            LevelBuilder.ConfigureSpriteImporters();
            LevelBuilder.ConfigureAudioImporters();
        }

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        Material dustMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/ParticleDustMat.mat");
        Material sparkleMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/ParticleSparkleMat.mat");
        Texture2D dustTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/Particles/DustParticle.png");
        Texture2D sparkleTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/Particles/SparkleParticle.png");

        if (dustMat == null || sparkleMat == null)
        {
            Shader particleShader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (dustMat == null) { dustMat = new Material(particleShader); if (dustTex != null) dustMat.mainTexture = dustTex; AssetDatabase.CreateAsset(dustMat, "Assets/Materials/ParticleDustMat.mat"); }
            if (sparkleMat == null) { sparkleMat = new Material(particleShader); if (sparkleTex != null) sparkleMat.mainTexture = sparkleTex; AssetDatabase.CreateAsset(sparkleMat, "Assets/Materials/ParticleSparkleMat.mat"); }
        }

        // 1. Camera & Audio Listener
        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        Camera cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5.5f;
        cam.backgroundColor = isL3 ? new Color(0.08f, 0.02f, 0.05f) : new Color(0.04f, 0.03f, 0.12f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        UniversalAdditionalCameraData urpCamData = camGo.AddComponent<UniversalAdditionalCameraData>();
        urpCamData.renderPostProcessing = false;
        camGo.AddComponent<AudioListener>();
        CameraController camCtrl = camGo.AddComponent<CameraController>();
        camGo.transform.position = new Vector3(0f, 1.5f, -10f);

        SerializedObject camSo = new SerializedObject(camCtrl);
        camSo.FindProperty("minBounds").vector2Value = new Vector2(-1.5f, -2.0f);
        camSo.FindProperty("maxBounds").vector2Value = isL3 ? new Vector2(360.2f, 14.0f) : new Vector2(303.2f, 11.0f);
        camSo.ApplyModifiedProperties();

        // 2. Global Managers
        GameObject mgrGo = new GameObject("GameManagers");
        GameManager gm = mgrGo.AddComponent<GameManager>();
        SerializedObject gmSo = new SerializedObject(gm);
        gmSo.FindProperty("levelIndex").intValue = levelNum;
        gmSo.FindProperty("levelDisplayName").stringValue = isL3 ? "LEVEL 3: ABYSSAL CITADEL" : "LEVEL 2: GALE & RIFT CATACOMBS";
        gmSo.FindProperty("totalCrystals").intValue = isL3 ? 32 : 27;
        gmSo.ApplyModifiedProperties();

        UIManager uim = mgrGo.AddComponent<UIManager>();
        AudioManager am = mgrGo.AddComponent<AudioManager>();
        ParticleFXManager pfx = mgrGo.AddComponent<ParticleFXManager>();
        mgrGo.AddComponent<LivePlaytestBot>();

        SerializedObject pfxSo = new SerializedObject(pfx);
        pfxSo.FindProperty("dustTexture").objectReferenceValue = dustTex;
        pfxSo.FindProperty("sparkleTexture").objectReferenceValue = sparkleTex;
        pfxSo.ApplyModifiedProperties();

        SerializedObject uiSo = new SerializedObject(uim);
        uiSo.FindProperty("titleBackdropTex").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/UI/UI_TitleBackdrop.png");
        uiSo.FindProperty("panelFrameTex").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/UI/UI_PanelFrame.png");
        uiSo.FindProperty("buttonFrameTex").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/UI/UI_ButtonFrame.png");
        uiSo.FindProperty("bossFrameTex").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/UI/UI_BossFrame.png");
        uiSo.FindProperty("barFrameTex").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/UI/UI_BarFrame.png");
        uiSo.FindProperty("ribbonFrameTex").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/UI/UI_RibbonFrame.png");
        uiSo.FindProperty("heartFullTex").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/UI/Heart.png");
        uiSo.FindProperty("heartEmptyTex").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/UI/HeartEmpty.png");
        uiSo.FindProperty("heartDiamondTex").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/UI/HeartDiamond.png");
        uiSo.FindProperty("crystalIconTex").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/Collectibles/AetherCrystal_Frame_0.png");
        uiSo.FindProperty("orangeGemIconTex").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/Collectibles/OrangeDoubleJumpGem_0.png");
        uiSo.FindProperty("dashIconTex").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/UI/DashIcon.png");
        uiSo.FindProperty("livesIconTex").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/UI/LivesIcon.png");
        uiSo.ApplyModifiedProperties();

        WireAudioManager(am, isL3 ? "Assets/Audio/music_level3_abyssal.wav" : "Assets/Audio/music_level2_gale.wav");

        // 3. Dedicated Bespoke Themed Parallax Background + Level-Specific Ground/Foundation Art!
        Sprite bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>(
            isL3 ? "Assets/Sprites/Environment/BG_Level3_AbyssalCitadel.png"
                 : "Assets/Sprites/Environment/BG_Level2_GaleRift.png");
        if (bgSprite == null) bgSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Environment/Cavern_Background.png");

        Sprite wallArchSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Environment/Wall_AncientStone.png");
        Sprite foundationSprite = AssetDatabase.LoadAssetAtPath<Sprite>(
            isL3 ? "Assets/Sprites/Environment/L3_Foundation_ObsidianMagma.png"
                 : "Assets/Sprites/Environment/L2_Foundation_VioletStone.png");
        if (foundationSprite == null) foundationSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Environment/Foundation_DarkStone.png");

        Color bgTint = isL3 ? new Color(0.96f, 0.90f, 0.88f, 1f) : new Color(0.92f, 0.90f, 1.0f, 1f);
        Color stoneTint = Color.white; // Preserve full crisp 16-bit detail of our bespoke L2 & L3 tilesets!

        GameObject bgParent = new GameObject("Backgrounds");
        if (bgSprite != null)
        {
            GameObject farLayer = new GameObject("Parallax_Far");
            farLayer.transform.SetParent(bgParent.transform);
            ParallaxLayer farPl = farLayer.AddComponent<ParallaxLayer>();
            SerializedObject farPlSo = new SerializedObject(farPl);
            farPlSo.FindProperty("parallaxFactor").vector2Value = new Vector2(0.70f, 0.35f);
            farPlSo.ApplyModifiedProperties();

            int panelCount = isL3 ? 22 : 18;
            for (int i = 0; i < panelCount; i++)
            {
                GameObject bgObj = new GameObject($"Themed_BG_{i}");
                bgObj.transform.SetParent(farLayer.transform);
                bgObj.transform.position = new Vector3(-16f + (i * 27.5f), isL3 ? 5.6f : 4.2f, 20f);
                bgObj.transform.localScale = new Vector3(2.0f, isL3 ? 2.85f : 2.45f, 1f);
                SpriteRenderer sr = bgObj.AddComponent<SpriteRenderer>();
                sr.sprite = bgSprite;
                sr.flipX = (i % 2 == 1);
                sr.sortingOrder = -60;
                sr.color = bgTint;
            }
        }

        // Level 3 Volcanic Sky Falling Fire-Rocks (Atmospheric Background Meteor Shower!)
        if (isL3)
        {
            GameObject meteorSpawnerGo = new GameObject("VolcanicSkyFireRocks");
            meteorSpawnerGo.transform.SetParent(bgParent.transform);
            BackgroundFireRocks bfr = meteorSpawnerGo.AddComponent<BackgroundFireRocks>();
            SerializedObject bfrSo = new SerializedObject(bfr);
            bfrSo.FindProperty("fireRockSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Environment/L3_BgFireRock.png");
            bfrSo.FindProperty("emberMaterial").objectReferenceValue = sparkleMat;
            bfrSo.FindProperty("spawnInterval").floatValue = 0.65f;
            bfrSo.FindProperty("maxActiveRocks").intValue = 16;
            bfrSo.ApplyModifiedProperties();
        }

        // 4. Player Character ("Kip") + Aether Blaster + Escalated Abilities
        Sprite[] idleRaw = LevelBuilder.LoadFrames("Assets/Sprites/Characters/Kip_Idle_{0}.png", 4);
        Sprite[] idleFrames = new Sprite[] { idleRaw[0], idleRaw[1], idleRaw[2], idleRaw[3], idleRaw[0], idleRaw[1] };
        Sprite[] runFrames = LevelBuilder.LoadFrames("Assets/Sprites/Characters/Kip_Run_{0}.png", 8);
        Sprite[] jumpFrames = LevelBuilder.LoadFrames("Assets/Sprites/Characters/Kip_Jump_{0}.png", 3);
        Sprite[] fallFrames = LevelBuilder.LoadFrames("Assets/Sprites/Characters/Kip_Fall_{0}.png", 3);
        Sprite[] dashFrames = LevelBuilder.LoadFrames("Assets/Sprites/Characters/Kip_Dash_{0}.png", 3);
        Sprite[] hurtFrames = LevelBuilder.LoadFrames("Assets/Sprites/Characters/Kip_Hurt_{0}.png", 3);
        Sprite[] deathFrames = LevelBuilder.LoadFrames("Assets/Sprites/Characters/Kip_Death_{0}.png", 6);

        AnimatorController kipController = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animations/KipAnimator.controller");
        if (kipController == null)
        {
            kipController = LevelBuilder.CreateKipAnimatorController(idleFrames, runFrames, jumpFrames, fallFrames, hurtFrames, dashFrames);
        }

        GameObject playerGo = new GameObject("Player_Kip");
        playerGo.tag = "Player";
        playerGo.transform.position = new Vector3(0f, 0.84f, 0f);

        Rigidbody2D playerRb = playerGo.AddComponent<Rigidbody2D>();
        playerRb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        playerRb.interpolation = RigidbodyInterpolation2D.Interpolate;
        playerRb.freezeRotation = true;
        playerRb.gravityScale = 3f;

        BoxCollider2D playerCol = playerGo.AddComponent<BoxCollider2D>();
        playerCol.size = new Vector2(0.72f, 1.56f);

        GameObject visualsGo = new GameObject("Visuals");
        visualsGo.transform.SetParent(playerGo.transform);
        visualsGo.transform.localScale = new Vector3(0.70f, 0.70f, 1f);
        visualsGo.transform.localPosition = new Vector3(0f, -0.04f, 0f);

        SpriteRenderer playerSr = visualsGo.AddComponent<SpriteRenderer>();
        playerSr.sprite = idleFrames[0];
        playerSr.sortingOrder = 10;

        GameObject blasterGo = new GameObject("AetherBlasterVisual");
        blasterGo.transform.SetParent(visualsGo.transform);
        blasterGo.transform.localPosition = new Vector3(0.42f, -0.34f, 0f);
        blasterGo.transform.localScale = new Vector3(0.56f, 0.56f, 1f);
        SpriteRenderer blasterSr = blasterGo.AddComponent<SpriteRenderer>();
        blasterSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Characters/Kip_AetherBlaster.png");
        blasterSr.sortingOrder = 12;
        blasterSr.enabled = false;

        Animator playerAnim = visualsGo.AddComponent<Animator>();
        playerAnim.runtimeAnimatorController = kipController;
        playerAnim.applyRootMotion = false;

        GameObject groundCheck = new GameObject("GroundCheck");
        groundCheck.transform.SetParent(playerGo.transform);
        groundCheck.transform.localPosition = new Vector3(0f, -0.80f, 0f);

        PlayerController pc = playerGo.AddComponent<PlayerController>();
        SerializedObject pcSo = new SerializedObject(pc);
        pcSo.FindProperty("groundCheckPoint").objectReferenceValue = groundCheck.transform;
        pcSo.FindProperty("groundLayer").intValue = ~0;
        pcSo.FindProperty("canDoubleDash").boolValue = true; // Level 2 & Level 3 BOTH have Double Air Dash!
        pcSo.FindProperty("canFly").boolValue = isL3;        // Level 3 unlocks Propeller Flight!
        pcSo.FindProperty("maxFlightFuel").floatValue = 2.6f;
        pcSo.FindProperty("flightLiftSpeed").floatValue = 7.8f;
        pcSo.FindProperty("blasterRenderer").objectReferenceValue = blasterSr;
        pcSo.FindProperty("blasterBoltSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Hazards/BlasterBolt.png");
        pcSo.FindProperty("visualTransform").objectReferenceValue = visualsGo.transform;
        pcSo.FindProperty("spriteRenderer").objectReferenceValue = playerSr;
        pcSo.FindProperty("animator").objectReferenceValue = playerAnim;
        pcSo.FindProperty("idleSprite").objectReferenceValue = idleFrames[0];
        pcSo.FindProperty("runSprite").objectReferenceValue = runFrames[0];
        pcSo.FindProperty("jumpSprite").objectReferenceValue = jumpFrames[0];
        pcSo.FindProperty("fallSprite").objectReferenceValue = fallFrames[0];
        pcSo.FindProperty("hurtSprite").objectReferenceValue = hurtFrames[0];
        pcSo.FindProperty("dashSprite").objectReferenceValue = dashFrames[0];
        SerializedProperty dfProp = pcSo.FindProperty("deathFrames");
        dfProp.arraySize = deathFrames.Length;
        for (int i = 0; i < deathFrames.Length; i++) dfProp.GetArrayElementAtIndex(i).objectReferenceValue = deathFrames[i];
        pcSo.ApplyModifiedProperties();

        PlayerHealth ph = playerGo.AddComponent<PlayerHealth>();
        SerializedObject phSo = new SerializedObject(ph);
        phSo.FindProperty("spriteRenderer").objectReferenceValue = playerSr;
        phSo.ApplyModifiedProperties();

        camCtrl.SetTarget(playerGo.transform);

        // 5. Containers & Sprites
        GameObject levelParent = new GameObject("LevelGeometry");
        GameObject platformsParent = new GameObject("Platforms"); platformsParent.transform.SetParent(levelParent.transform);
        GameObject foundationsParent = new GameObject("Foundations"); foundationsParent.transform.SetParent(levelParent.transform);
        GameObject hazardsParent = new GameObject("Hazards"); hazardsParent.transform.SetParent(levelParent.transform);
        GameObject enemiesParent = new GameObject("Enemies"); enemiesParent.transform.SetParent(levelParent.transform);
        GameObject collectiblesParent = new GameObject("Collectibles"); collectiblesParent.transform.SetParent(levelParent.transform);
        GameObject propsParent = new GameObject("DecorProps"); propsParent.transform.SetParent(levelParent.transform);
        GameObject ambienceParent = new GameObject("Ambience"); ambienceParent.transform.SetParent(levelParent.transform);
        GameObject tutorialsParent = new GameObject("Tutorials"); tutorialsParent.transform.SetParent(levelParent.transform);
        GameObject riftsParent = new GameObject("ZombieRifts"); riftsParent.transform.SetParent(levelParent.transform);
        GameObject windParent = new GameObject("WindZones"); windParent.transform.SetParent(levelParent.transform);

        Sprite mossLeft = AssetDatabase.LoadAssetAtPath<Sprite>(
            isL3 ? "Assets/Sprites/Environment/L3_Platform_Left.png" : "Assets/Sprites/Environment/L2_Platform_Left.png")
            ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Environment/Platform_Moss_Left.png");
        Sprite mossMid = AssetDatabase.LoadAssetAtPath<Sprite>(
            isL3 ? "Assets/Sprites/Environment/L3_Platform_Mid.png" : "Assets/Sprites/Environment/L2_Platform_Mid.png")
            ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Environment/Platform_Moss_Mid.png");
        Sprite mossRight = AssetDatabase.LoadAssetAtPath<Sprite>(
            isL3 ? "Assets/Sprites/Environment/L3_Platform_Right.png" : "Assets/Sprites/Environment/L2_Platform_Right.png")
            ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Environment/Platform_Moss_Right.png");
        // 100% Themed Level 2 (Crystal) & Level 3 (Volcanic Fire) decks & moving slabs — ZERO Level 1 machines!
        Sprite movingPlatformSpr = AssetDatabase.LoadAssetAtPath<Sprite>(
            isL3 ? "Assets/Sprites/Environment/L3_Platform_Moving.png" : "Assets/Sprites/Environment/L2_Platform_Moving.png");
        Sprite[] l3PlatformFlameFrames = isL3
            ? LevelBuilder.LoadFrames("Assets/Sprites/Environment/L3_Platform_Flame_{0}.png", 4)
            : null;
        Sprite[] l2PlatformGemSprites = !isL3
            ? LevelBuilder.LoadFrames("Assets/Sprites/Environment/L2_Platform_Gem_{0}.png", 4)
            : null;
        Sprite sparkleGlowSpr = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Particles/SparkleParticle.png");
        Sprite metalConduit = AssetDatabase.LoadAssetAtPath<Sprite>(
            isL3 ? "Assets/Sprites/Environment/L3_Platform_RiftDeck.png" : "Assets/Sprites/Environment/L2_Platform_RiftDeck.png")
            ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Environment/Platform_MetalConduit.png");
        Sprite floatingLedge = AssetDatabase.LoadAssetAtPath<Sprite>(
            isL3 ? "Assets/Sprites/Environment/L3_Platform_Mid.png" : "Assets/Sprites/Environment/L2_FloatingLedge.png")
            ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Environment/Platform_FloatingLedge.png");

        Sprite shroomSpr = AssetDatabase.LoadAssetAtPath<Sprite>(
            isL3 ? "Assets/Sprites/Environment/L3_Prop_FireBrazier_0.png" : "Assets/Sprites/Environment/L2_Prop_RiftCrystal_0.png")
            ?? AssetDatabase.LoadAssetAtPath<Sprite>(isL3 ? "Assets/Sprites/Environment/L3_Prop_FireBrazier.png" : "Assets/Sprites/Environment/L2_Prop_RiftCrystal.png");
        Sprite clusterSpr = shroomSpr;
        Sprite[] propAnimFrames = LevelBuilder.LoadFrames(
            isL3 ? "Assets/Sprites/Environment/L3_Prop_FireBrazier_{0}.png" : "Assets/Sprites/Environment/L2_Prop_RiftCrystal_{0}.png", 4);
        Sprite lanternSpr = AssetDatabase.LoadAssetAtPath<Sprite>(
            isL3 ? "Assets/Sprites/Environment/L3_Prop_FireLamp_0.png" : "Assets/Sprites/Environment/L2_Prop_CrystalLamp_0.png")
            ?? AssetDatabase.LoadAssetAtPath<Sprite>(isL3 ? "Assets/Sprites/Environment/L3_Prop_FireLamp.png" : "Assets/Sprites/Environment/L2_Prop_CrystalLamp.png");
        Sprite[] lanternAnimFrames = LevelBuilder.LoadFrames(
            isL3 ? "Assets/Sprites/Environment/L3_Prop_FireLamp_{0}.png" : "Assets/Sprites/Environment/L2_Prop_CrystalLamp_{0}.png", 4);

        Sprite[] crystalFrames = LevelBuilder.LoadFrames("Assets/Sprites/Collectibles/AetherCrystal_Frame_{0}.png", 4);
        Sprite[] beaconInactiveFrames = LevelBuilder.LoadFrames(
            isL3 ? "Assets/Sprites/Collectibles/L3_Beacon_Inactive_{0}.png" : "Assets/Sprites/Collectibles/L2_Beacon_Inactive_{0}.png", 4);
        Sprite[] beaconActiveFrames = LevelBuilder.LoadFrames(
            isL3 ? "Assets/Sprites/Collectibles/L3_Beacon_Active_{0}.png" : "Assets/Sprites/Collectibles/L2_Beacon_Active_{0}.png", 4);
        Sprite beaconInactiveSpr = (beaconInactiveFrames != null && beaconInactiveFrames.Length > 0 && beaconInactiveFrames[0] != null)
            ? beaconInactiveFrames[0]
            : AssetDatabase.LoadAssetAtPath<Sprite>(isL3 ? "Assets/Sprites/Collectibles/L3_Beacon_Inactive.png" : "Assets/Sprites/Collectibles/L2_Beacon_Inactive.png");
        Sprite beaconActiveSpr = (beaconActiveFrames != null && beaconActiveFrames.Length > 0 && beaconActiveFrames[0] != null)
            ? beaconActiveFrames[0]
            : AssetDatabase.LoadAssetAtPath<Sprite>(isL3 ? "Assets/Sprites/Collectibles/L3_Beacon_Active.png" : "Assets/Sprites/Collectibles/L2_Beacon_Active.png");
        Sprite[] crawlerFrames = LevelBuilder.LoadFrames(
            isL3 ? "Assets/Sprites/Enemies/L3_MagmaCrawler_Frame_{0}.png" : "Assets/Sprites/Enemies/L2_CrystalCrawler_Frame_{0}.png", 4);
        Sprite[] sentryFrames = LevelBuilder.LoadFrames(
            isL3 ? "Assets/Sprites/Enemies/L3_FireSentry_Frame_{0}.png" : "Assets/Sprites/Enemies/L2_CrystalSentry_Frame_{0}.png", 4);
        Sprite[] zombieFrames = LevelBuilder.LoadFrames("Assets/Sprites/Enemies/CavernZombie_{0}.png", 4);
        Sprite[] spitterFrames = LevelBuilder.LoadFrames("Assets/Sprites/Enemies/VoidSpitter_{0}.png", 4);
        Sprite[] juggernautFrames = LevelBuilder.LoadFrames("Assets/Sprites/Enemies/RiftJuggernaut_{0}.png", 4);
        Sprite[] wraithFrames = LevelBuilder.LoadFrames("Assets/Sprites/Enemies/AbyssalWraith_{0}.png", 4);
        Sprite[] magmaImpFrames = LevelBuilder.LoadFrames("Assets/Sprites/Enemies/MagmaImp_{0}.png", 4);
        Sprite[] riftPortalFrames = LevelBuilder.LoadFrames("Assets/Sprites/Environment/RiftPortal_{0}.png", 4);
        Sprite spikesSpr = AssetDatabase.LoadAssetAtPath<Sprite>(
            isL3 ? "Assets/Sprites/Hazards/L3_FireSpikes.png" : "Assets/Sprites/Hazards/L2_CrystalSpikes.png")
            ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Hazards/TeslaSpikes.png");
        Sprite spikeSlotSpr = AssetDatabase.LoadAssetAtPath<Sprite>(
            isL3 ? "Assets/Sprites/Hazards/L3_SpikeFloorSlot.png" : "Assets/Sprites/Hazards/L2_SpikeFloorSlot.png")
            ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Hazards/SpikeFloorSlot.png");
        Sprite sawSpr = AssetDatabase.LoadAssetAtPath<Sprite>(
            isL3 ? "Assets/Sprites/Hazards/L3_FireSawblade.png" : "Assets/Sprites/Hazards/L2_CrystalSawblade.png")
            ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Hazards/Sawblade.png");
        Sprite sawRailSpr = AssetDatabase.LoadAssetAtPath<Sprite>(
            isL3 ? "Assets/Sprites/Hazards/L3_SawbladeRail.png" : "Assets/Sprites/Hazards/L2_SawbladeRail.png")
            ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Hazards/SawbladeRail.png");
        Sprite[] acidFrames = LevelBuilder.LoadFrames("Assets/Sprites/Hazards/AcidPool_Frame_{0}.png", 6);
        Sprite stalactiteSpr = AssetDatabase.LoadAssetAtPath<Sprite>(
            isL3 ? "Assets/Sprites/Hazards/L3_FireStalactite.png" : "Assets/Sprites/Hazards/L2_CrystalStalactite.png")
            ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Hazards/Acid_Stalactite.png");
        Sprite[] portalFrames = LevelBuilder.LoadFrames(
            isL3 ? "Assets/Sprites/Environment/L3_CoreReactorPortal_{0}.png" : "Assets/Sprites/Environment/L2_CoreReactorPortal_{0}.png", 8);
        Sprite[] orangeGemFrames = LevelBuilder.LoadFrames("Assets/Sprites/Collectibles/OrangeDoubleJumpGem_{0}.png", 4);
        Sprite[] bossFrames = LevelBuilder.LoadFrames(
            isL3 ? "Assets/Sprites/Enemies/L3_FinalBoss_{0}.png" : "Assets/Sprites/Enemies/L2_FinalBoss_{0}.png", 8);
        Sprite[] bossWalkFrames = LevelBuilder.LoadFrames(
            isL3 ? "Assets/Sprites/Enemies/L3_FinalBoss_Walk_{0}.png" : "Assets/Sprites/Enemies/L2_FinalBoss_Walk_{0}.png", 4);
        Sprite[] bossAngryWalkFrames = LevelBuilder.LoadFrames(
            isL3 ? "Assets/Sprites/Enemies/L3_FinalBoss_AngryWalk_{0}.png" : "Assets/Sprites/Enemies/L2_FinalBoss_AngryWalk_{0}.png", 4);
        Sprite[] bossProjFrames = LevelBuilder.LoadFrames(
            isL3 ? "Assets/Sprites/Hazards/L3_BossProjectile_{0}.png" : "Assets/Sprites/Hazards/L2_BossProjectile_{0}.png", 4);

        List<LevelBuilder.PlatformSweepBounds> platformSweeps = new List<LevelBuilder.PlatformSweepBounds>();

        // ==================== LOCAL BUILD HELPERS ====================
        System.Action<GameObject, SpriteRenderer, Sprite[], float, bool, bool, bool> addFrameAnimator =
            (go, sr, frames, fps, randomStart, sway, pulse) =>
        {
            SpriteFrameAnimator anim = go.AddComponent<SpriteFrameAnimator>();
            SerializedObject so = new SerializedObject(anim);
            so.FindProperty("targetRenderer").objectReferenceValue = sr;
            SerializedProperty framesProp = so.FindProperty("frames");
            framesProp.arraySize = frames != null ? frames.Length : 0;
            for (int i = 0; i < framesProp.arraySize; i++) framesProp.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
            so.FindProperty("frameRate").floatValue = fps;
            so.FindProperty("randomizeStartFrame").boolValue = randomStart;
            so.FindProperty("gentleSway").boolValue = sway;
            so.FindProperty("gentlePulse").boolValue = pulse;
            so.ApplyModifiedProperties();
        };

        System.Action<float, float, float, bool> createFoundation = (centerX, topOfFoundationY, width, includeArch) =>
        {
            float bottomY = -9.5f;
            float height = Mathf.Max(1.0f, topOfFoundationY - bottomY);
            // Always use Level-specific themed foundation masonry (NEVER green Level 1 mossy arch in L2/L3!)
            float inset = isL3 ? 0.68f : 0.04f;
            float pierW = Mathf.Max(1.6f, width - inset);
            GameObject pier = new GameObject("FoundationPier");
            pier.transform.SetParent(foundationsParent.transform);
            pier.transform.position = new Vector3(centerX, bottomY + height * 0.5f, 0f);
            SpriteRenderer psr = pier.AddComponent<SpriteRenderer>();
            psr.sprite = foundationSprite;
            psr.drawMode = SpriteDrawMode.Tiled;
            psr.size = new Vector2(pierW, height);
            psr.sortingOrder = -6;
            psr.color = stoneTint * 0.94f;
        };

        System.Func<float, float, int, string, bool, bool, GameObject> createStonePlatform =
            (centerX, topY, tileCount, name, withFoundation, withArch) =>
        {
            float tileW = 1.2f;
            float totalW = tileCount * tileW;
            float centerY = topY - tileW * 0.5f;

            GameObject plat = new GameObject(name);
            plat.transform.SetParent(platformsParent.transform);
            plat.transform.position = new Vector3(centerX, centerY, 0f);
            BoxCollider2D col = plat.AddComponent<BoxCollider2D>();
            col.size = new Vector2(totalW, tileW);

            float startX = -totalW * 0.5f + tileW * 0.5f;
            for (int i = 0; i < tileCount; i++)
            {
                GameObject tile = new GameObject($"Tile_{i}");
                tile.transform.SetParent(plat.transform);
                tile.transform.localPosition = new Vector3(startX + i * tileW, 0f, 0f);
                tile.transform.localScale = new Vector3(1.015f, 1.0f, 1f);
                SpriteRenderer sr = tile.AddComponent<SpriteRenderer>();
                sr.sprite = (tileCount == 1) ? mossMid : (i == 0 ? mossLeft : (i == tileCount - 1 ? mossRight : mossMid));
                sr.sortingOrder = 2;
                sr.color = stoneTint;
            }

            if (withFoundation) createFoundation(centerX, topY - tileW + 0.06f, totalW, withArch);

            // Level 3 Volcanic Citadel: Living fire & magma embers glowing directly out of EVERY ground block + blazing fire braziers!
            if (isL3 && totalW >= 5.5f)
            {
                // Glowing molten fire flames & rising embers erupting from the lava-cracked ground interior!
                LevelBuilder.CreateAmbientParticles(plat.transform, "GroundMagmaFire", new Vector3(0f, -0.10f, 0f),
                    new Vector3(totalW * 0.84f, 0.55f, 0.1f),
                    new Color(1f, 0.42f, 0.06f, 0.92f), Mathf.Clamp(totalW * 1.4f, 8f, 26f),
                    1.05f, 0.34f, 1.45f, sparkleMat, 3, true, -0.35f, true);
                LevelBuilder.CreateAmbientParticles(plat.transform, "GroundFireSparks", new Vector3(0f, 0.45f, 0f),
                    new Vector3(totalW * 0.88f, 0.25f, 0.1f),
                    new Color(1f, 0.82f, 0.22f, 0.88f), Mathf.Clamp(totalW * 0.9f, 5f, 16f),
                    1.65f, 0.18f, 0.95f, sparkleMat, 4, true, -0.22f, true);

                // Plant blazing Fire Braziers at the ends of major volcanic stone decks (NEVER inside water/acid basins, BossArena, Spawn, or Rift1 left!)
                if (shroomSpr != null && totalW >= 10.0f && !name.Contains("BossArena") && !name.Contains("SpawnSanctuary")
                    && !name.Contains("Basin") && !name.Contains("Acid") && !name.Contains("Pool") && !name.Contains("Water"))
                {
                    float bx = totalW * 0.5f - 1.35f;
                    foreach (float sign in new[] { -1f, 1f })
                    {
                        if (sign < 0f && name.Contains("ZombieRift1")) continue;
                        GameObject brz = new GameObject("VolcanicFireBrazier");
                        brz.transform.SetParent(propsParent.transform);
                        brz.transform.position = new Vector3(centerX + sign * bx, topY + 0.58f, 0f);
                        brz.transform.localScale = new Vector3(0.82f, 0.82f, 1f);
                        SpriteRenderer bsr = brz.AddComponent<SpriteRenderer>();
                        bsr.sprite = shroomSpr;
                        bsr.sortingOrder = 1;
                        if (propAnimFrames != null && propAnimFrames.Length > 0 && propAnimFrames[0] != null)
                        {
                            addFrameAnimator(brz, bsr, propAnimFrames, 10.5f, true, false, false);
                        }

                        LevelBuilder.CreateAmbientParticles(brz.transform, "BrazierFlames", new Vector3(0f, 0.32f, 0f),
                            new Vector3(0.55f, 0.25f, 0.1f),
                            new Color(1f, 0.56f, 0.10f, 0.95f), 14f, 0.75f, 0.28f, 1.35f, sparkleMat, 2, true, -0.45f, true);
                    }
                }
            }
            // Level 2 Gale & Rift Catacombs: Glowing animated arcane rift crystals planted firmly into major catacomb decks (skip Spawn & Rift1 to avoid Lamp overlap!)
            else if (!isL3 && shroomSpr != null && totalW >= 11.0f && !name.Contains("BossArena") && !name.Contains("SpawnSanctuary") && !name.Contains("ZombieRift1"))
            {
                GameObject cryProp = new GameObject("RiftCrystalPillar");
                cryProp.transform.SetParent(propsParent.transform);
                cryProp.transform.position = new Vector3(centerX - totalW * 0.5f + 1.4f, topY + 0.58f, 0f);
                cryProp.transform.localScale = new Vector3(0.82f, 0.82f, 1f);
                SpriteRenderer csr = cryProp.AddComponent<SpriteRenderer>();
                csr.sprite = shroomSpr;
                csr.sortingOrder = 1;
                if (propAnimFrames != null && propAnimFrames.Length > 0 && propAnimFrames[0] != null)
                {
                    addFrameAnimator(cryProp, csr, propAnimFrames, 6.0f, true, false, false);
                }
                LevelBuilder.CreateAmbientParticles(cryProp.transform, "CrystalPillarSparkles", new Vector3(0f, 0.35f, 0f),
                    new Vector3(0.50f, 0.65f, 0.1f),
                    new Color(0.62f, 0.85f, 1f, 0.78f), 5f, 1.1f, 0.16f, 0.45f, sparkleMat, 2, true, -0.10f, true);
            }

            platformSweeps.Add(new LevelBuilder.PlatformSweepBounds
            {
                Name = name,
                IsMoving = false,
                Bounds = new Rect(centerX - totalW * 0.5f, topY - tileW, totalW, tileW)
            });
            return plat;
        };

        System.Func<float, float, float, float, Sprite, string, bool, GameObject> createTiledPlatform =
            (centerX, topY, w, h, sprite, name, crumbling) =>
        {
            float centerY = topY - h * 0.5f;
            GameObject plat = new GameObject(name);
            plat.transform.SetParent(platformsParent.transform);
            plat.transform.position = new Vector3(centerX, centerY, 0f);
            SpriteRenderer sr = plat.AddComponent<SpriteRenderer>();
            sr.sprite = sprite ?? floatingLedge;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(w, h);
            sr.sortingOrder = 2;
            sr.color = crumbling ? new Color(0.95f, 0.84f, 0.78f, 1f) : stoneTint;
            BoxCollider2D col = plat.AddComponent<BoxCollider2D>();
            col.size = new Vector2(w, h);
            if (crumbling) plat.AddComponent<CrumblingPlatform>();

            platformSweeps.Add(new LevelBuilder.PlatformSweepBounds
            {
                Name = name,
                IsMoving = false,
                Bounds = new Rect(centerX - w * 0.5f, topY - h, w, h)
            });
            return plat;
        };

        System.Action<float, float, float, string> createCavernCeiling = (centerX, ceilingBottomY, width, name) =>
        {
            float ceilingH = 3.8f;
            GameObject ceil = new GameObject(name);
            ceil.transform.SetParent(foundationsParent.transform);
            ceil.transform.position = new Vector3(centerX, ceilingBottomY + ceilingH * 0.5f, 0f);
            SpriteRenderer sr = ceil.AddComponent<SpriteRenderer>();
            sr.sprite = foundationSprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(width, ceilingH);
            sr.sortingOrder = 2;
            sr.color = stoneTint * 0.75f;
        };

        System.Action<float, float, float, Vector3, float, float, string> createMovingPlatform =
            (startX, topY, w, moveOffset, speed, phase, name) =>
        {
            float h = 1.0f;
            float startCenterY = topY - h * 0.5f;
            GameObject mpGo = new GameObject(name);
            mpGo.transform.SetParent(platformsParent.transform);
            mpGo.transform.position = new Vector3(startX, startCenterY, 0f);
            SpriteRenderer sr = mpGo.AddComponent<SpriteRenderer>();
            if (movingPlatformSpr != null)
            {
                // Bespoke sculpted Level 2 Crystal Slab / Level 3 Volcanic Fire Slab (300x100 @ PPU 100 = 3.0 x 1.0)!
                sr.sprite = movingPlatformSpr;
                sr.drawMode = SpriteDrawMode.Simple;
                mpGo.transform.localScale = new Vector3(w / 3.0f, h, 1f);
                BoxCollider2D col = mpGo.AddComponent<BoxCollider2D>();
                col.size = new Vector2(3.0f, 0.58f);
                col.offset = new Vector2(0f, 0.21f);
            }
            else
            {
                sr.sprite = metalConduit;
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.size = new Vector2(w, h);
                BoxCollider2D col = mpGo.AddComponent<BoxCollider2D>();
                col.size = new Vector2(w, h);
            }
            sr.sortingOrder = 2;

            MovingPlatform mp = mpGo.AddComponent<MovingPlatform>();
            SerializedObject mpSo = new SerializedObject(mp);
            mpSo.FindProperty("moveOffset").vector3Value = moveOffset;
            mpSo.FindProperty("speed").floatValue = speed;
            mpSo.FindProperty("phaseOffset").floatValue = phase;

            if (isL3 && l3PlatformFlameFrames != null && l3PlatformFlameFrames.Length > 0 && l3PlatformFlameFrames[0] != null)
            {
                // Attach 2 animated flickering volcanic jet flames directly into the left & right thruster nozzles!
                float[] nozzleX = new[] { -0.50f, 0.48f };
                SerializedProperty pivProp = mpSo.FindProperty("thrusterFlamePivots");
                SerializedProperty renProp = mpSo.FindProperty("thrusterFlameRenderers");
                pivProp.arraySize = 2;
                renProp.arraySize = 2;
                for (int n = 0; n < 2; n++)
                {
                    GameObject piv = new GameObject($"ThrusterFlamePivot_{n}");
                    piv.transform.SetParent(mpGo.transform, false);
                    piv.transform.localPosition = new Vector3(nozzleX[n], 0.03f, 0f);

                    GameObject fVis = new GameObject($"ThrusterFlameSprite_{n}");
                    fVis.transform.SetParent(piv.transform, false);
                    fVis.transform.localPosition = new Vector3(0f, -0.31f, 0f);
                    SpriteRenderer fsr = fVis.AddComponent<SpriteRenderer>();
                    fsr.sprite = l3PlatformFlameFrames[n % l3PlatformFlameFrames.Length];
                    fsr.sortingOrder = 1;

                    pivProp.GetArrayElementAtIndex(n).objectReferenceValue = piv.transform;
                    renProp.GetArrayElementAtIndex(n).objectReferenceValue = fsr;

                    LevelBuilder.CreateThrusterParticles(mpGo.transform, $"NozzleEmbers_{n}",
                        new Vector3(nozzleX[n], -0.22f, 0f), 0.24f,
                        new Color(1f, 0.52f, 0.14f, 0.92f), sparkleMat, 1);
                }
                AssignSpriteArray(mpSo.FindProperty("thrusterFlameFrames"), l3PlatformFlameFrames);
            }
            else if (!isL3 && l2PlatformGemSprites != null && l2PlatformGemSprites.Length > 0 && l2PlatformGemSprites[0] != null)
            {
                // Attach 4 animated levitating amethyst & cyan crystal gems bobbing & twinkling below the crystal slab!
                Vector2[] gemLocalPos = new[]
                {
                    new Vector2(-0.62f, -0.20f),
                    new Vector2(-0.32f, -0.23f),
                    new Vector2( 0.29f, -0.35f),
                    new Vector2( 0.72f, -0.21f)
                };
                SerializedProperty gtProp = mpSo.FindProperty("floatingGemTransforms");
                SerializedProperty grProp = mpSo.FindProperty("floatingGemRenderers");
                gtProp.arraySize = gemLocalPos.Length;
                grProp.arraySize = gemLocalPos.Length;
                for (int g = 0; g < gemLocalPos.Length; g++)
                {
                    GameObject gemGo = new GameObject($"FloatingCrystalGem_{g}");
                    gemGo.transform.SetParent(mpGo.transform, false);
                    gemGo.transform.localPosition = new Vector3(gemLocalPos[g].x, gemLocalPos[g].y, 0f);
                    SpriteRenderer gsr = gemGo.AddComponent<SpriteRenderer>();
                    gsr.sprite = l2PlatformGemSprites[g % l2PlatformGemSprites.Length];
                    gsr.sortingOrder = 1;
                    gtProp.GetArrayElementAtIndex(g).objectReferenceValue = gemGo.transform;
                    grProp.GetArrayElementAtIndex(g).objectReferenceValue = gsr;
                }
                LevelBuilder.CreateThrusterParticles(mpGo.transform, "CrystalLevitationSparkles",
                    new Vector3(0f, -0.34f, 0f), w * 0.45f,
                    new Color(0.68f, 0.42f, 1f, 0.85f), sparkleMat, 1);
            }
            else
            {
                LevelBuilder.CreateThrusterParticles(mpGo.transform, "ConduitThrusters",
                    new Vector3(0f, -0.45f, 0f), w * 0.50f,
                    isL3 ? new Color(1f, 0.45f, 0.14f, 0.90f) : new Color(0.68f, 0.36f, 1f, 0.90f), sparkleMat, 1);
            }
            mpSo.ApplyModifiedProperties();

            float minX = Mathf.Min(startX, startX + moveOffset.x) - w * 0.5f;
            float maxX = Mathf.Max(startX, startX + moveOffset.x) + w * 0.5f;
            float minY = Mathf.Min(startCenterY, startCenterY + moveOffset.y) - h * 0.5f;
            float maxY = Mathf.Max(startCenterY, startCenterY + moveOffset.y) + h * 0.5f;
            platformSweeps.Add(new LevelBuilder.PlatformSweepBounds
            {
                Name = name,
                IsMoving = true,
                Bounds = Rect.MinMaxRect(minX, minY, maxX, maxY)
            });
        };

        System.Action<float, float, float, bool, float> createPopUpSpikes =
            (x, surfaceTopY, width, proximityTriggered, phaseOffset) =>
        {
            GameObject trap = new GameObject(proximityTriggered ? "PopUpSpikes_Ambush" : "PopUpSpikes_Wave");
            trap.transform.SetParent(hazardsParent.transform);
            trap.transform.position = new Vector3(x, surfaceTopY, 0f);

            GameObject vis = new GameObject("SpikesVisual");
            vis.transform.SetParent(trap.transform);
            vis.transform.localPosition = new Vector3(0f, -0.48f, 0f);
            SpriteRenderer sr = vis.AddComponent<SpriteRenderer>();
            sr.sprite = spikesSpr;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(width, 0.76f);
            sr.sortingOrder = 1;

            GameObject slot = new GameObject("FloorSlotBezel");
            slot.transform.SetParent(trap.transform);
            slot.transform.localPosition = new Vector3(0f, -0.11f, 0f);
            SpriteRenderer slotSr = slot.AddComponent<SpriteRenderer>();
            slotSr.sprite = spikeSlotSpr;
            slotSr.drawMode = SpriteDrawMode.Tiled;
            slotSr.size = new Vector2(width + 0.16f, 0.22f);
            slotSr.sortingOrder = 3;

            BoxCollider2D col = trap.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(width - 0.14f, 0.62f);
            col.offset = new Vector2(0f, 0.32f);

            PopUpSpikes pus = trap.AddComponent<PopUpSpikes>();
            SerializedObject so = new SerializedObject(pus);
            so.FindProperty("spikesVisual").objectReferenceValue = vis.transform;
            so.FindProperty("damageCollider").objectReferenceValue = col;
            so.FindProperty("retractedLocalY").floatValue = -0.48f;
            so.FindProperty("peekLocalY").floatValue = -0.22f;
            so.FindProperty("extendedLocalY").floatValue = 0.28f;
            so.FindProperty("proximityTriggered").boolValue = proximityTriggered;
            so.FindProperty("triggerRadiusX").floatValue = Mathf.Max(2.0f, width * 0.65f + 1.1f);
            so.FindProperty("phaseOffset").floatValue = phaseOffset;
            so.ApplyModifiedProperties();
        };

        System.Action<float, float, Vector3, float, float> createSawblade = (x, y, moveOffset, speed, phase) =>
        {
            if (sawRailSpr != null && moveOffset.sqrMagnitude > 0.1f)
            {
                GameObject rail = new GameObject("SawbladeTrackRail");
                rail.transform.SetParent(hazardsParent.transform);
                SpriteRenderer rsr = rail.AddComponent<SpriteRenderer>();
                rsr.sprite = sawRailSpr;
                rsr.drawMode = SpriteDrawMode.Tiled;
                rsr.sortingOrder = -1;

                if (Mathf.Abs(moveOffset.y) > 0.1f && Mathf.Abs(moveOffset.x) < 0.1f)
                {
                    // Anchor vertical sawblade rail firmly into the platform directly below, or down to cavern floor (-9.5) over chasms!
                    float railTopY = Mathf.Max(y, y + moveOffset.y) + 0.30f;
                    float railBottomY = -9.5f;
                    foreach (var sw in platformSweeps)
                    {
                        if (sw.IsMoving) continue;
                        if (x >= sw.Bounds.xMin - 0.15f && x <= sw.Bounds.xMax + 0.15f && sw.Bounds.yMax <= y + 0.65f)
                        {
                            if (sw.Bounds.yMax - 0.18f > railBottomY)
                                railBottomY = sw.Bounds.yMax - 0.18f;
                        }
                    }
                    float railLen = Mathf.Max(moveOffset.magnitude + 0.6f, railTopY - railBottomY);
                    rail.transform.position = new Vector3(x, (railTopY + railBottomY) * 0.5f, 0f);
                    rail.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
                    rsr.size = new Vector2(railLen, 0.38f);
                }
                else
                {
                    rail.transform.position = new Vector3(x, y, 0f) + moveOffset * 0.5f;
                    rail.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(moveOffset.y, moveOffset.x) * Mathf.Rad2Deg);
                    rsr.size = new Vector2(moveOffset.magnitude + 0.6f, 0.38f);
                }
            }

            GameObject saw = new GameObject("SawbladeTrap");
            saw.transform.SetParent(hazardsParent.transform);
            saw.transform.position = new Vector3(x, y, 0f);
            saw.transform.localScale = new Vector3(0.82f, 0.82f, 1f);
            SpriteRenderer sr = saw.AddComponent<SpriteRenderer>();
            sr.sprite = sawSpr;
            sr.sortingOrder = 6;
            CircleCollider2D col = saw.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.50f;
            MovingTrap mt = saw.AddComponent<MovingTrap>();
            SerializedObject mtSo = new SerializedObject(mt);
            mtSo.FindProperty("moveOffset").vector3Value = moveOffset;
            mtSo.FindProperty("moveSpeed").floatValue = speed;
            mtSo.FindProperty("phaseOffset").floatValue = phase;
            mtSo.ApplyModifiedProperties();

            LevelBuilder.CreateSparkShowerParticles(saw.transform, "SawGrindSparks", Vector3.zero,
                new Color(1f, 0.78f, 0.25f, 0.95f), 14f, sparkleMat, 7);
        };

        System.Action<float, float, float> createAcidPool = (centerX, rimTopY, width) =>
        {
            float poolH = 1.24f;
            float centerY = (rimTopY - 0.12f) - poolH * 0.5f;

            GameObject pool = new GameObject("AcidPool");
            pool.transform.SetParent(hazardsParent.transform);
            pool.transform.position = new Vector3(centerX, centerY, 0f);
            SpriteRenderer sr = pool.AddComponent<SpriteRenderer>();
            sr.sprite = acidFrames[0];
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(width, poolH);
            sr.sortingOrder = 1;
            sr.color = isL3 ? new Color(1f, 0.46f, 0.22f, 1f) : new Color(0.72f, 0.48f, 1f, 1f); // Magma pool (L3) or Crystal Rift energy pool (L2)!
            addFrameAnimator(pool, sr, acidFrames, 7.5f, false, false, false);

            BoxCollider2D col = pool.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(width - 0.15f, poolH * 0.72f);
            col.offset = new Vector2(0f, -0.14f);
            Hazard haz = pool.AddComponent<Hazard>();
            SerializedObject hSo = new SerializedObject(haz);
            hSo.FindProperty("isLiquidHazard").boolValue = true;
            hSo.ApplyModifiedProperties();

            Color bubbleCol = isL3 ? new Color(1f, 0.45f, 0.15f, 0.92f) : new Color(0.68f, 0.35f, 1f, 0.92f);
            LevelBuilder.CreateAmbientParticles(pool.transform, "AcidBubbles", new Vector3(0f, 0.36f, 0f), new Vector3(width * 0.86f, 0.22f, 0.1f),
                bubbleCol, 14f, 1.15f, 0.22f, 1.15f, sparkleMat, 4, true, -0.25f, true);
        };

        System.Action<float, float, float, float> createCrawler = (x, surfaceTopY, dist, speed) =>
        {
            GameObject enemy = new GameObject("ScrapCrawler");
            enemy.transform.SetParent(enemiesParent.transform);
            enemy.transform.position = new Vector3(x, surfaceTopY + 0.41f, 0f);
            enemy.transform.localScale = new Vector3(0.62f, 0.62f, 1f);
            SpriteRenderer sr = enemy.AddComponent<SpriteRenderer>();
            sr.sprite = crawlerFrames[0];
            sr.sortingOrder = 5;
            addFrameAnimator(enemy, sr, crawlerFrames, 9f, true, false, false);
            BoxCollider2D col = enemy.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.75f, 1.35f);
            PatrolEnemy pe = enemy.AddComponent<PatrolEnemy>();
            SerializedObject peSo = new SerializedObject(pe);
            peSo.FindProperty("patrolDistance").floatValue = dist;
            peSo.FindProperty("moveSpeed").floatValue = speed;
            peSo.FindProperty("spriteRenderer").objectReferenceValue = sr;
            peSo.ApplyModifiedProperties();
        };

        System.Action<float, float, float, float> createSentry = (x, y, hRange, hoverAmp) =>
        {
            GameObject enemy = new GameObject("BuzzSentry");
            enemy.transform.SetParent(enemiesParent.transform);
            enemy.transform.position = new Vector3(x, y, 0f);
            enemy.transform.localScale = new Vector3(0.60f, 0.60f, 1f);
            SpriteRenderer sr = enemy.AddComponent<SpriteRenderer>();
            sr.sprite = sentryFrames[0];
            sr.sortingOrder = 5;
            addFrameAnimator(enemy, sr, sentryFrames, 14f, true, false, false);
            CircleCollider2D col = enemy.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.82f;
            FlyingEnemy fe = enemy.AddComponent<FlyingEnemy>();
            SerializedObject feSo = new SerializedObject(fe);
            feSo.FindProperty("horizontalRange").floatValue = hRange;
            feSo.FindProperty("hoverAmplitude").floatValue = hoverAmp;
            feSo.FindProperty("spriteRenderer").objectReferenceValue = sr;
            feSo.ApplyModifiedProperties();

            LevelBuilder.CreateThrusterParticles(enemy.transform, "RotorWash", new Vector3(0f, -0.55f, 0f), 0.5f,
                new Color(1f, 0.42f, 0.28f, 0.55f), dustMat, 4);
        };

        System.Action<float, float> createStalactite = (x, ceilingBottomY) =>
        {
            GameObject stal = new GameObject("AcidStalactite");
            stal.transform.SetParent(hazardsParent.transform);
            stal.transform.position = new Vector3(x, ceilingBottomY - 0.50f, 0f);
            stal.transform.localScale = new Vector3(0.95f, 1.0f, 1f);
            SpriteRenderer sr = stal.AddComponent<SpriteRenderer>();
            sr.sprite = stalactiteSpr;
            sr.sortingOrder = 3;
            BoxCollider2D col = stal.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.85f, 1.05f);
            stal.AddComponent<FallingHazard>();

            // Animated dripping molten lava embers (L3) or arcane crystal dust (L2) off every ceiling stalactite!
            LevelBuilder.CreateAmbientParticles(stal.transform, "StalactiteDrips", new Vector3(0f, -0.52f, 0f), new Vector3(0.24f, 0.08f, 0.1f),
                isL3 ? new Color(1f, 0.45f, 0.10f, 0.92f) : new Color(0.75f, 0.48f, 1f, 0.90f),
                2.8f, 1.1f, 0.15f, 0.35f, sparkleMat, 4, true, 0.95f, false);
        };

        System.Action<float, float> createCrystal = (x, y) =>
        {
            GameObject crystal = new GameObject("AetherCrystal");
            crystal.transform.SetParent(collectiblesParent.transform);
            crystal.transform.position = new Vector3(x, y, 0f);
            crystal.transform.localScale = new Vector3(0.62f, 0.62f, 1f);
            SpriteRenderer sr = crystal.AddComponent<SpriteRenderer>();
            sr.sprite = crystalFrames[0];
            sr.sortingOrder = 5;
            addFrameAnimator(crystal, sr, crystalFrames, 7f, true, false, false);
            CircleCollider2D col = crystal.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.68f;
            crystal.AddComponent<Collectible>();

            LevelBuilder.CreateAmbientParticles(crystal.transform, "CrystalAura", Vector3.zero, new Vector3(0.75f, 0.9f, 0.1f),
                new Color(0.35f, 1f, 1f, 0.75f), 4f, 0.9f, 0.16f, 0.55f, sparkleMat, 6, true, -0.08f, true);
        };

        System.Action<float, float, string> createCheckpoint = (x, surfaceTopY, name) =>
        {
            GameObject cp = new GameObject(name);
            cp.transform.SetParent(collectiblesParent.transform);
            // 140x200 @ PPU 100 = 2.0 tall; scale 0.94 => halfH = 0.94, sink 0.08 into floor => +0.86 flush on ground!
            cp.transform.position = new Vector3(x, surfaceTopY + 0.86f, 0f);
            cp.transform.localScale = new Vector3(0.94f, 0.94f, 1f);
            SpriteRenderer sr = cp.AddComponent<SpriteRenderer>();
            sr.sprite = beaconInactiveSpr;
            sr.sortingOrder = 3;
            BoxCollider2D col = cp.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.45f, 2.25f);

            // Soft luminous pre-activation beacon glow behind the crystal + gentle rising hint sparkles so checkpoints are 100% clear BEFORE touching!
            SpriteRenderer idleGlowSr = null;
            if (sparkleGlowSpr != null)
            {
                GameObject glowGo = new GameObject("BeaconIdleGlow");
                glowGo.transform.SetParent(cp.transform, false);
                glowGo.transform.localPosition = new Vector3(0f, 0.56f, 0f);
                glowGo.transform.localScale = new Vector3(2.8f, 2.8f, 1f);
                idleGlowSr = glowGo.AddComponent<SpriteRenderer>();
                idleGlowSr.sprite = sparkleGlowSpr;
                idleGlowSr.color = isL3 ? new Color(1f, 0.78f, 0.36f, 0.55f) : new Color(0.62f, 0.92f, 1f, 0.58f);
                idleGlowSr.sortingOrder = 2;
            }
            ParticleSystem idleHintPS = LevelBuilder.CreateAmbientParticles(cp.transform, "BeaconIdleHintSparks",
                new Vector3(0f, 0.35f, 0f), new Vector3(0.85f, 1.35f, 0.1f),
                isL3 ? new Color(1f, 0.82f, 0.42f, 0.80f) : new Color(0.65f, 0.96f, 1f, 0.82f),
                6.5f, 1.15f, 0.18f, 0.65f, sparkleMat, 4, true, -0.14f, true);

            ParticleSystem auraPS = LevelBuilder.CreateOrbitalVortexParticles(cp.transform, "BeaconAura", Vector3.zero,
                isL3 ? new Color(1f, 0.56f, 0.16f, 0.95f) : new Color(0.20f, 1f, 0.92f, 0.95f),
                16f, 1.2f, 0.24f, 0.48f, 3.6f, sparkleMat, 5, false);
            Checkpoint comp = cp.AddComponent<Checkpoint>();
            SerializedObject so = new SerializedObject(comp);
            so.FindProperty("spriteRenderer").objectReferenceValue = sr;
            so.FindProperty("inactiveSprite").objectReferenceValue = beaconInactiveSpr;
            so.FindProperty("activeSprite").objectReferenceValue = beaconActiveSpr;
            AssignSpriteArray(so.FindProperty("inactiveFrames"), beaconInactiveFrames);
            AssignSpriteArray(so.FindProperty("activeFrames"), beaconActiveFrames);
            so.FindProperty("beaconAuraPS").objectReferenceValue = auraPS;
            so.FindProperty("idleHintPS").objectReferenceValue = idleHintPS;
            so.FindProperty("idleGlowRenderer").objectReferenceValue = idleGlowSr;
            so.FindProperty("inactiveColor").colorValue = Color.white;
            so.FindProperty("idleGlowColor").colorValue = isL3 ? new Color(1f, 0.78f, 0.36f, 0.55f) : new Color(0.62f, 0.92f, 1f, 0.58f);
            so.ApplyModifiedProperties();
        };

        System.Action<float, float, string, string> createTutorial = (x, surfaceTopY, title, body) =>
        {
            // Prop_LanternSign.png is 96x128 @ PPU 100 with visible base bottom at 0.62 below center.
            // Plant lamp firmly INTO the stone floor (sink 0.08u behind sortingOrder 2 deck) — ZERO floating lamps!
            float lampScale = 0.88f;
            float lampCenterY = surfaceTopY + (0.62f * lampScale) - 0.08f;
            GameObject sign = new GameObject($"TutorialSign_{title}");
            sign.transform.SetParent(tutorialsParent.transform);
            sign.transform.position = new Vector3(x, lampCenterY, 0f);
            sign.transform.localScale = new Vector3(lampScale, lampScale, 1f);
            SpriteRenderer sr = sign.AddComponent<SpriteRenderer>();
            sr.sprite = lanternSpr;
            sr.sortingOrder = 1;
            if (lanternAnimFrames != null && lanternAnimFrames.Length > 0 && lanternAnimFrames[0] != null)
            {
                addFrameAnimator(sign, sr, lanternAnimFrames, isL3 ? 9.5f : 5.8f, true, false, false);
            }
            LevelBuilder.CreateAmbientParticles(sign.transform, "LampGlowSparks", new Vector3(isL3 ? 0f : 0.24f, 0.28f, 0f),
                new Vector3(0.32f, 0.30f, 0.1f),
                isL3 ? new Color(1f, 0.56f, 0.14f, 0.85f) : new Color(0.55f, 0.90f, 1f, 0.80f),
                5f, 0.85f, 0.14f, 0.42f, sparkleMat, 2, true, -0.15f, true);
            TutorialSign ts = sign.AddComponent<TutorialSign>();
            SerializedObject so = new SerializedObject(ts);
            so.FindProperty("title").stringValue = title;
            so.FindProperty("instructionText").stringValue = body;
            so.FindProperty("triggerRadius").floatValue = 4.6f;
            so.ApplyModifiedProperties();
        };

        System.Action<float, float, Sprite, float, float> createGroundedProp = (x, surfaceTopY, spr, scale, sinkDepth) =>
        {
            if (spr == null) return;
            float worldHalfH = (spr.rect.height / 100f) * 0.5f * scale;
            float firmSink = Mathf.Max(sinkDepth, 0.28f);
            GameObject prop = new GameObject(spr.name);
            prop.transform.SetParent(propsParent.transform);
            prop.transform.position = new Vector3(x, surfaceTopY + worldHalfH - firmSink, 0f);
            prop.transform.localScale = new Vector3(scale, scale, 1f);
            SpriteRenderer sr = prop.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            sr.sortingOrder = 1;

            // Animate ALL grounded Fire Pots (L3) & Arcane Crystal Pillars (L2) — ZERO static pots or crystals anywhere!
            if (propAnimFrames != null && propAnimFrames.Length > 0 && propAnimFrames[0] != null)
            {
                addFrameAnimator(prop, sr, propAnimFrames, isL3 ? 10.5f : 6.0f, true, false, false);
            }
            if (isL3)
            {
                LevelBuilder.CreateAmbientParticles(prop.transform, "BrazierFlames", new Vector3(0f, 0.34f, 0f),
                    new Vector3(0.58f, 0.26f, 0.1f),
                    new Color(1f, 0.56f, 0.10f, 0.95f), 14f, 0.78f, 0.28f, 1.38f, sparkleMat, 2, true, -0.45f, true);
            }
            else
            {
                LevelBuilder.CreateAmbientParticles(prop.transform, "CrystalPillarSparkles", new Vector3(0f, 0.36f, 0f),
                    new Vector3(0.50f, 0.68f, 0.1f),
                    new Color(0.62f, 0.85f, 1f, 0.78f), 5f, 1.1f, 0.16f, 0.45f, sparkleMat, 2, true, -0.10f, true);
            }
        };

        // NEW PROJECT 3 ENEMY PLACEMENT HELPERS (Void Spitter, Rift Juggernaut, Abyssal Wraith, Volcanic Magma Imp, Bounce Pad!)
        System.Action<float, float, float, float> createSpitter = (x, surfaceTopY, patrolRadius, fireInt) =>
        {
            if (spitterFrames == null || spitterFrames[0] == null) return;
            GameObject obj = new GameObject("VoidSpitter");
            obj.transform.SetParent(enemiesParent.transform);
            obj.transform.position = new Vector3(x, surfaceTopY + 0.96f, 0f);
            obj.transform.localScale = new Vector3(0.82f, 0.82f, 1f);
            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = spitterFrames[0];
            sr.sortingOrder = 5;
            BoxCollider2D col = obj.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.45f, 1.75f);
            VoidSpitterEnemy comp = obj.AddComponent<VoidSpitterEnemy>();
            SerializedObject so = new SerializedObject(comp);
            so.FindProperty("maxHealth").intValue = 3;
            so.FindProperty("moveSpeed").floatValue = 1.8f;
            so.FindProperty("patrolMinX").floatValue = x - patrolRadius;
            so.FindProperty("patrolMaxX").floatValue = x + patrolRadius;
            so.FindProperty("fireInterval").floatValue = fireInt;
            so.FindProperty("spriteRenderer").objectReferenceValue = sr;
            AssignSpriteArray(so.FindProperty("frames"), spitterFrames);
            so.ApplyModifiedProperties();
        };

        System.Action<float, float, float> createJuggernaut = (x, surfaceTopY, patrolRadius) =>
        {
            if (juggernautFrames == null || juggernautFrames[0] == null) return;
            GameObject obj = new GameObject("RiftJuggernaut");
            obj.transform.SetParent(enemiesParent.transform);
            obj.transform.position = new Vector3(x, surfaceTopY + 1.14f, 0f);
            obj.transform.localScale = new Vector3(0.96f, 0.96f, 1f);
            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = juggernautFrames[0];
            sr.sortingOrder = 5;
            BoxCollider2D col = obj.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.55f, 2.15f);
            RiftJuggernautEnemy comp = obj.AddComponent<RiftJuggernautEnemy>();
            SerializedObject so = new SerializedObject(comp);
            so.FindProperty("maxHealth").intValue = 5;
            so.FindProperty("walkSpeed").floatValue = 2.0f;
            so.FindProperty("patrolMinX").floatValue = x - patrolRadius;
            so.FindProperty("patrolMaxX").floatValue = x + patrolRadius;
            so.FindProperty("spriteRenderer").objectReferenceValue = sr;
            AssignSpriteArray(so.FindProperty("frames"), juggernautFrames);
            so.ApplyModifiedProperties();
        };

        System.Action<float, float, float, float> createWraith = (x, y, rangeX, rangeY) =>
        {
            if (wraithFrames == null || wraithFrames[0] == null) return;
            GameObject obj = new GameObject("AbyssalWraith");
            obj.transform.SetParent(enemiesParent.transform);
            obj.transform.position = new Vector3(x, y, 0f);
            obj.transform.localScale = new Vector3(0.84f, 0.84f, 1f);
            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = wraithFrames[0];
            sr.sortingOrder = 6;
            CircleCollider2D col = obj.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.82f;
            AbyssalWraithEnemy comp = obj.AddComponent<AbyssalWraithEnemy>();
            SerializedObject so = new SerializedObject(comp);
            so.FindProperty("maxHealth").intValue = 2;
            so.FindProperty("hoverSpeed").floatValue = 2.6f;
            so.FindProperty("boundsMin").vector2Value = new Vector2(x - rangeX, y - rangeY);
            so.FindProperty("boundsMax").vector2Value = new Vector2(x + rangeX, y + rangeY);
            so.FindProperty("spriteRenderer").objectReferenceValue = sr;
            AssignSpriteArray(so.FindProperty("frames"), wraithFrames);
            so.ApplyModifiedProperties();
        };

        System.Action<float, float, float> createMagmaImp = (x, surfaceTopY, patrolRadius) =>
        {
            if (magmaImpFrames == null || magmaImpFrames[0] == null) return;
            GameObject obj = new GameObject("MagmaImp");
            obj.transform.SetParent(enemiesParent.transform);
            obj.transform.position = new Vector3(x, surfaceTopY + 0.88f, 0f);
            obj.transform.localScale = new Vector3(0.78f, 0.78f, 1f);
            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = magmaImpFrames[0];
            sr.sortingOrder = 5;
            BoxCollider2D col = obj.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.30f, 1.65f);
            MagmaImpEnemy comp = obj.AddComponent<MagmaImpEnemy>();
            SerializedObject so = new SerializedObject(comp);
            so.FindProperty("maxHealth").intValue = 3;
            so.FindProperty("runSpeed").floatValue = 3.5f;
            so.FindProperty("patrolMinX").floatValue = x - patrolRadius;
            so.FindProperty("patrolMaxX").floatValue = x + patrolRadius;
            so.FindProperty("groundY").floatValue = surfaceTopY;
            so.FindProperty("spriteRenderer").objectReferenceValue = sr;
            AssignSpriteArray(so.FindProperty("frames"), magmaImpFrames);
            so.ApplyModifiedProperties();
        };

        System.Action<Transform, float, float, float> createBouncePad = (parent, x, surfaceTopY, launchY) =>
        {
            GameObject pad = new GameObject("ConduitBouncePad");
            pad.transform.SetParent(parent);
            pad.transform.position = new Vector3(x, surfaceTopY + 0.16f, 0f);
            SpriteRenderer sr = pad.AddComponent<SpriteRenderer>();
            sr.sprite = metalConduit;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(2.2f, 0.36f);
            sr.sortingOrder = 4;
            sr.color = isL3 ? new Color(1f, 0.62f, 0.22f, 1f) : new Color(0.75f, 0.45f, 1f, 1f);
            BoxCollider2D col = pad.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(2.1f, 0.55f);
            BouncePad bp = pad.AddComponent<BouncePad>();
            SerializedObject so = new SerializedObject(bp);
            so.FindProperty("launchVelocityY").floatValue = launchY;
            so.FindProperty("padRenderer").objectReferenceValue = sr;
            so.ApplyModifiedProperties();
            LevelBuilder.CreateAmbientParticles(pad.transform, "PadLiftSparks", new Vector3(0f, 0.22f, 0f), new Vector3(1.8f, 0.25f, 0.1f),
                isL3 ? new Color(1f, 0.62f, 0.18f, 0.90f) : new Color(0.65f, 0.45f, 1f, 0.90f), 10f, 0.7f, 0.18f, 1.6f, sparkleMat, 5, true, -0.45f, false);
        };

        // NEW PROJECT 3 HELPER: Wind Gale Zone with Directional Visible Wind Streaks!
        System.Action<float, float, float, float, Vector2, string> createWindZone =
            (centerX, centerY, width, height, force, name) =>
        {
            GameObject wz = new GameObject(name);
            wz.transform.SetParent(windParent.transform);
            wz.transform.position = new Vector3(centerX, centerY, 0f);
            BoxCollider2D col = wz.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(width, height);

            WindZone2D comp = wz.AddComponent<WindZone2D>();
            SerializedObject wSo = new SerializedObject(comp);
            wSo.FindProperty("windForce").vector2Value = force;
            wSo.FindProperty("maxWindPushSpeed").floatValue = 6.2f;
            wSo.ApplyModifiedProperties();

            // Visible swirling wind particle stream matching exact wind direction!
            GameObject psGo = new GameObject("WindGaleParticles");
            psGo.transform.SetParent(wz.transform);
            psGo.transform.localPosition = Vector3.zero;
            ParticleSystem ps = psGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = true;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.34f);
            main.startSpeed = 0f;
            main.startColor = isL3 ? new Color(1f, 0.78f, 0.65f, 0.58f) : new Color(0.65f, 0.96f, 1f, 0.62f);
            main.prewarm = true;

            var em = ps.emission;
            em.enabled = true;
            em.rateOverTime = Mathf.Clamp(width * 3.5f, 14f, 45f);

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(width, height, 0.2f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(force.x * 0.42f);
            vel.y = new ParticleSystem.MinMaxCurve(force.y * 0.35f);

            var renderer = psGo.GetComponent<ParticleSystemRenderer>();
            renderer.sortingOrder = 8;
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 3.2f;
            renderer.velocityScale = 0.25f;
            renderer.material = dustMat;
        };

        // NEW PROJECT 3 HELPER: Dimensional Zombie Rift Portal + Creative 3-Tiered Zombie Rift Arena!
        System.Action<float, float, int, int, float, string> createZombieRiftEncounter =
            (entryX, entryFloorY, chamberIndex, zombieCount, zombieSpeed, name) =>
        {
            float chCenterX = entryX;
            float chFloorY = -26.0f;
            float chCeilY = -14.2f; // Tall 11.8-unit 3-tiered zombie combat arena!
            float chHalfW = 19.0f;  // 38 units wide chamber!
            float chMinX = chCenterX - chHalfW;
            float chMaxX = chCenterX + chHalfW;

            GameObject encRoot = new GameObject($"ZombieRiftEncounter_{name}");
            encRoot.transform.SetParent(riftsParent.transform);

            // 1. Sealed Underground Chamber Dark Cavern Backdrop
            if (bgSprite != null)
            {
                GameObject chBg = new GameObject("RiftChamber_Backdrop");
                chBg.transform.SetParent(encRoot.transform);
                chBg.transform.position = new Vector3(chCenterX, chFloorY + 6.0f, 15f);
                chBg.transform.localScale = new Vector3(2.85f, 1.75f, 1f);
                SpriteRenderer bsr = chBg.AddComponent<SpriteRenderer>();
                bsr.sprite = bgSprite;
                bsr.sortingOrder = -55;
                bsr.color = new Color(0.38f, 0.16f, 0.54f, 1f);
            }

            // 2. Chamber Solid Floor, Ceiling, Left Wall, Right Wall
            GameObject chFloor = new GameObject("RiftChamber_Floor");
            chFloor.transform.SetParent(encRoot.transform);
            chFloor.transform.position = new Vector3(chCenterX, chFloorY - 0.6f, 0f);
            SpriteRenderer flSr = chFloor.AddComponent<SpriteRenderer>();
            flSr.sprite = mossMid;
            flSr.drawMode = SpriteDrawMode.Tiled;
            flSr.size = new Vector2(chHalfW * 2f + 2f, 1.2f);
            flSr.sortingOrder = 2;
            flSr.color = stoneTint;
            BoxCollider2D flCol = chFloor.AddComponent<BoxCollider2D>();
            flCol.size = new Vector2(chHalfW * 2f + 2f, 1.2f);

            GameObject chCeil = new GameObject("RiftChamber_Ceiling");
            chCeil.transform.SetParent(encRoot.transform);
            chCeil.transform.position = new Vector3(chCenterX, chCeilY + 1.4f, 0f);
            SpriteRenderer clSr = chCeil.AddComponent<SpriteRenderer>();
            clSr.sprite = foundationSprite;
            clSr.drawMode = SpriteDrawMode.Tiled;
            clSr.size = new Vector2(chHalfW * 2f + 4f, 2.8f);
            clSr.sortingOrder = 2;
            clSr.color = isL3 ? new Color(0.85f, 0.58f, 0.50f, 1f) : new Color(0.62f, 0.45f, 0.85f, 1f);
            BoxCollider2D clCol = chCeil.AddComponent<BoxCollider2D>();
            clCol.size = new Vector2(chHalfW * 2f + 4f, 2.8f);

            foreach (float side in new[] { -1f, 1f })
            {
                GameObject wall = new GameObject(side < 0f ? "RiftChamber_WallL" : "RiftChamber_WallR");
                wall.transform.SetParent(encRoot.transform);
                wall.transform.position = new Vector3(chCenterX + side * (chHalfW + 0.8f), chFloorY + 6.0f, 0f);
                SpriteRenderer wsr = wall.AddComponent<SpriteRenderer>();
                wsr.sprite = foundationSprite;
                wsr.drawMode = SpriteDrawMode.Tiled;
                wsr.size = new Vector2(1.6f, 14.5f);
                wsr.sortingOrder = 3;
                wsr.color = isL3 ? new Color(0.88f, 0.62f, 0.52f, 1f) : new Color(0.65f, 0.48f, 0.88f, 1f);
                BoxCollider2D wCol = wall.AddComponent<BoxCollider2D>();
                wCol.size = new Vector2(1.6f, 14.5f);
            }

            // 3. Creative Multi-Tiered Higher Floors WITH Grounded Support Pillars (so every structure is attached to the ground!)
            //    Each entry stores (centerX, walkableTopY, halfWidth) for spawning higher-floor zombies!
            List<Vector3> highFloorList = new List<Vector3>();

            System.Action<float, float, float, string> addGroundedTierFloor = (fx, topY, width, floorName) =>
            {
                float deckH = 0.75f;
                GameObject deck = new GameObject(floorName);
                deck.transform.SetParent(encRoot.transform);
                deck.transform.position = new Vector3(fx, topY - deckH * 0.5f, 0f);
                SpriteRenderer lsr = deck.AddComponent<SpriteRenderer>();
                lsr.sprite = isL3 ? mossMid : floatingLedge;
                lsr.drawMode = SpriteDrawMode.Tiled;
                lsr.size = new Vector2(width, deckH);
                lsr.sortingOrder = 2;
                lsr.color = stoneTint;
                BoxCollider2D lCol = deck.AddComponent<BoxCollider2D>();
                lCol.size = new Vector2(width, deckH);

                // Grounded twin structural support columns descending flush to the chamber floor!
                float colTopY = topY - deckH + 0.08f;
                float colH = Mathf.Max(0.8f, colTopY - chFloorY);
                float colOffset = width * 0.38f;
                foreach (float s in new[] { -1f, 1f })
                {
                    GameObject pillar = new GameObject(floorName + "_SupportPillar");
                    pillar.transform.SetParent(encRoot.transform);
                    pillar.transform.position = new Vector3(fx + s * colOffset, chFloorY + colH * 0.5f, 0f);
                    SpriteRenderer psr = pillar.AddComponent<SpriteRenderer>();
                    psr.sprite = foundationSprite;
                    psr.drawMode = SpriteDrawMode.Tiled;
                    psr.size = new Vector2(0.65f, colH);
                    psr.sortingOrder = -2;
                    psr.color = new Color(0.45f, 0.30f, 0.60f, 1f);
                }

                highFloorList.Add(new Vector3(fx, topY, width * 0.5f));
            };

            // Mid-Tier Elevated Floors (+2.9 units above ground — crisp normal jump, with clear open launch corridors above both Bounce Pads at +-13.8!)
            addGroundedTierFloor(chCenterX - 8.8f, chFloorY + 2.9f, 5.4f, "RiftFloor_MidLeft");
            addGroundedTierFloor(chCenterX,        chFloorY + 2.9f, 6.2f, "RiftFloor_MidCenter");
            addGroundedTierFloor(chCenterX + 8.8f, chFloorY + 2.9f, 5.4f, "RiftFloor_MidRight");

            // Upper-Tier High Floors (+5.75 units above ground — jump from mid-tier or launch from Bounce Pads!)
            addGroundedTierFloor(chCenterX - 5.0f, chFloorY + 5.75f, 6.4f, "RiftFloor_UpperLeft");
            addGroundedTierFloor(chCenterX + 5.0f, chFloorY + 5.75f, 6.4f, "RiftFloor_UpperRight");

            // Twin Conduit Bounce Pads planted flush on the ground floor to launch Kip into the multi-tier firefight!
            createBouncePad(encRoot.transform, chCenterX - 13.8f, chFloorY, 20.5f);
            createBouncePad(encRoot.transform, chCenterX + 13.8f, chFloorY, 20.5f);

            // Ambient violet spores inside chamber
            LevelBuilder.CreateAmbientParticles(encRoot.transform, "RiftChamberSpores",
                new Vector3(chCenterX, chFloorY + 5.5f, 0f), new Vector3(34f, 9.5f, 1f),
                new Color(0.85f, 0.35f, 1f, 0.62f), 18f, 3.5f, 0.20f, 0.5f, sparkleMat, 1, true, -0.04f, true);

            // 4. Return Rift Portal planted FLUSH ON THE GROUND at the right side of the Zombie Chamber!
            Vector3 returnExitPos = new Vector3(entryX + 2.9f, entryFloorY + 1.05f, 0f);
            GameObject retPortalGo = new GameObject("RiftPortal_Return");
            retPortalGo.transform.SetParent(encRoot.transform);
            retPortalGo.transform.position = new Vector3(chMaxX - 2.4f, chFloorY + 1.24f, 0f);
            retPortalGo.transform.localScale = new Vector3(1.15f, 1.15f, 1f);
            SpriteRenderer retSr = retPortalGo.AddComponent<SpriteRenderer>();
            retSr.sprite = riftPortalFrames[0];
            retSr.sortingOrder = 1; // Grounded cleanly behind floor front lip!
            addFrameAnimator(retPortalGo, retSr, riftPortalFrames, 9f, false, false, true);
            BoxCollider2D retCol = retPortalGo.AddComponent<BoxCollider2D>();
            retCol.isTrigger = true;
            retCol.size = new Vector2(1.5f, 2.5f);

            RiftPortal retPortal = retPortalGo.AddComponent<RiftPortal>();

            LevelBuilder.CreateOrbitalVortexParticles(retPortalGo.transform, "ReturnRiftVortex", Vector3.zero,
                new Color(0.35f, 1f, 0.92f, 0.85f), 14f, 1.2f, 0.22f, 0.60f, 4.0f, sparkleMat, 5, true);

            // 5. Entry Rift Portal planted FLUSH ON THE GROUND on the Main Level Path (Removed ONLY after finishing challenge!)
            Vector3 chamberSpawnPos = new Vector3(chMinX + 2.6f, chFloorY + 1.05f, 0f);
            GameObject entryGo = new GameObject($"RiftPortal_Entry_{name}");
            entryGo.transform.SetParent(encRoot.transform);
            entryGo.transform.position = new Vector3(entryX, entryFloorY + 1.24f, 0f);
            entryGo.transform.localScale = new Vector3(1.15f, 1.15f, 1f);
            SpriteRenderer entrySr = entryGo.AddComponent<SpriteRenderer>();
            entrySr.sprite = riftPortalFrames[0];
            entrySr.sortingOrder = 1; // Grounded cleanly into stone surface!
            addFrameAnimator(entryGo, entrySr, riftPortalFrames, 9f, false, false, true);
            BoxCollider2D entryCol = entryGo.AddComponent<BoxCollider2D>();
            entryCol.isTrigger = true;
            entryCol.size = new Vector2(1.55f, 2.55f);

            RiftPortal entryPortal = entryGo.AddComponent<RiftPortal>();
            SerializedObject entSo = new SerializedObject(entryPortal);
            entSo.FindProperty("isReturnPortal").boolValue = false;
            entSo.FindProperty("destinationPos").vector3Value = chamberSpawnPos;
            entSo.FindProperty("chamberCameraMin").vector2Value = new Vector2(chMinX + 9.2f, chFloorY + 4.1f);
            entSo.FindProperty("chamberCameraMax").vector2Value = new Vector2(chMaxX - 9.2f, chFloorY + 5.8f);
            entSo.FindProperty("linkedReturnPortal").objectReferenceValue = retPortal;
            entSo.FindProperty("portalRenderer").objectReferenceValue = entrySr;
            entSo.ApplyModifiedProperties();

            // Wire dynamic mixed elite horde across ALL 3 floors, 30s timer & linkedEntryPortal onto Return Portal!
            SerializedObject retSo = new SerializedObject(retPortal);
            retSo.FindProperty("isReturnPortal").boolValue = true;
            retSo.FindProperty("destinationPos").vector3Value = returnExitPos;
            retSo.FindProperty("linkedEntryPortal").objectReferenceValue = entryPortal;
            retSo.FindProperty("portalRenderer").objectReferenceValue = retSr;
            AssignSpriteArray(retSo.FindProperty("zombieFrames"), zombieFrames);
            AssignSpriteArray(retSo.FindProperty("spitterFrames"), spitterFrames);
            AssignSpriteArray(retSo.FindProperty("juggernautFrames"), juggernautFrames);
            AssignSpriteArray(retSo.FindProperty("wraithFrames"), wraithFrames);
            AssignSpriteArray(retSo.FindProperty("magmaImpFrames"), magmaImpFrames);
            retSo.FindProperty("isVolcanicLevel").boolValue = isL3;
            retSo.FindProperty("waveZombieCount").intValue = zombieCount;
            retSo.FindProperty("waveZombieHp").intValue = 3; // Exactly 3 gun hits to kill each zombie!
            retSo.FindProperty("waveZombieSpeed").floatValue = zombieSpeed;
            retSo.FindProperty("challengeTimeLimit").floatValue = 30.0f; // 30-second high-pressure survival timer!
            retSo.FindProperty("chamberMinX").floatValue = chMinX;
            retSo.FindProperty("chamberMaxX").floatValue = chMaxX;
            retSo.FindProperty("chamberFloorY").floatValue = chFloorY;
            SerializedProperty hfProp = retSo.FindProperty("highFloorSpawns");
            hfProp.arraySize = highFloorList.Count;
            for (int h = 0; h < highFloorList.Count; h++)
            {
                hfProp.GetArrayElementAtIndex(h).vector3Value = highFloorList[h];
            }
            retSo.ApplyModifiedProperties();

            LevelBuilder.CreateOrbitalVortexParticles(entryGo.transform, "EntryRiftVortex", Vector3.zero,
                new Color(0.88f, 0.25f, 1f, 0.92f), 20f, 1.3f, 0.24f, 0.65f, 4.4f, sparkleMat, 5, true);

            // Mandatory Full-Height Rift Energy Barrier (Child of entryGo!) — Kip CANNOT jump, dash, or fly over the Zombie Portal!
            // Positioned slightly right of portal center so Kip walking into the portal hits the warp trigger FIRST,
            // and automatically destroyed together with entryGo the moment the Rift Challenge is completed!
            GameObject barrierGo = new GameObject($"RiftPassBarrier_{name}");
            barrierGo.transform.SetParent(entryGo.transform, false);
            barrierGo.transform.localPosition = new Vector3(0.75f, 10.5f, 0f);
            BoxCollider2D barrierCol = barrierGo.AddComponent<BoxCollider2D>();
            barrierCol.isTrigger = false;
            barrierCol.size = new Vector2(0.42f, 34.0f);

            // Visible glowing vertical Rift Seal beam rising straight up from the portal so players see the sky barrier!
            GameObject beamVis = new GameObject("RiftBarrierBeam");
            beamVis.transform.SetParent(barrierGo.transform, false);
            beamVis.transform.localPosition = new Vector3(0f, -1.5f, 0f);
            SpriteRenderer beamSr = beamVis.AddComponent<SpriteRenderer>();
            beamSr.sprite = sawRailSpr;
            beamSr.drawMode = SpriteDrawMode.Tiled;
            beamSr.size = new Vector2(22.0f, 0.34f);
            beamVis.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            beamSr.color = isL3 ? new Color(1f, 0.34f, 0.58f, 0.48f) : new Color(0.78f, 0.34f, 1f, 0.48f);
            beamSr.sortingOrder = 4;

            LevelBuilder.CreateAmbientParticles(barrierGo.transform, "RiftBarrierSparks",
                new Vector3(0f, -2.0f, 0f), new Vector3(0.40f, 18.0f, 0.1f),
                isL3 ? new Color(1f, 0.40f, 0.68f, 0.85f) : new Color(0.80f, 0.42f, 1f, 0.85f),
                18f, 1.4f, 0.18f, 0.9f, sparkleMat, 5, true, -0.25f, true);

            RiftBarrierGuard guard = barrierGo.AddComponent<RiftBarrierGuard>();
            SerializedObject gSo = new SerializedObject(guard);
            gSo.FindProperty("beamRenderer").objectReferenceValue = beamSr;
            gSo.FindProperty("baseBeamColor").colorValue = isL3 ? new Color(1f, 0.34f, 0.58f, 0.48f) : new Color(0.78f, 0.34f, 1f, 0.48f);
            gSo.ApplyModifiedProperties();
        };

        // ==================== LEVEL LAYOUT GEOMETRY ====================
        float bossSanctuaryX;
        float bossArenaCenterX;
        float bossX;
        float goalX;
        float endBarrierX;

        if (!isL3)
        {
            // =========================================================================
            // LEVEL 2: GALE & RIFT CATACOMBS (X: -5 .. 318 | 24 Crystals | Double Dash | Wind | 2 Zombie Rifts | 18 HP Storm Boss)
            // =========================================================================

            // SECTION 1 (X: -5 .. 32): Spawn & Double Air Dash Intro
            createStonePlatform(3.0f, 0.0f, 14, "L2_SpawnSanctuary", true, true);             // X=[-5.4 .. 11.4]
            createGroundedProp(-2.5f, 0.0f, clusterSpr, 0.95f, 0.25f);
            createGroundedProp(8.2f, 0.0f, shroomSpr, 0.85f, 0.22f);
            createTutorial(2.2f, 0.0f, "LEVEL 2 — DOUBLE AIR DASH!",
                "You unlocked DOUBLE AIR DASH [2x SHIFT]! Watch out for Gale Winds and Purple Zombie Rift Portals!");
            createCrystal(6.0f, 1.2f);
            createCrystal(9.5f, 1.5f);

            // Wide Double-Dash chasm with floating crystal
            createStonePlatform(23.5f, 0.8f, 8, "L2_DoubleDashLanding", true, false);         // X=[18.7 .. 28.3]
            createCrystal(15.0f, 2.4f);
            createCrawler(23.5f, 0.8f, 2.8f, 2.8f);
            createCrystal(23.5f, 2.2f);

            // SECTION 2 (X: 30 .. 76): First Gale Wind Canyon + Acid Trench + Updraft!
            createWindZone(36.0f, 2.6f, 13.0f, 6.2f, new Vector2(-14.5f, 0f), "WindZone_Headwind1");
            createTutorial(27.0f, 0.8f, "GALE WIND ZONE",
                "Strong cavern gales push Kip! Use your Double Air Dash [2x SHIFT] to punch straight through headwinds!");

            createTiledPlatform(34.0f, 1.2f, 4.5f, 1.0f, floatingLedge, "L2_WindStepping1", false);  // X=[31.75..36.25]
            createFoundation(34.0f, 0.32f, 3.2f, false); // Grounded masonry support pier!
            createCrystal(34.0f, 2.6f);
            createTiledPlatform(41.5f, 1.8f, 4.5f, 1.0f, floatingLedge, "L2_WindStepping2", true);   // X=[39.25..43.75]
            createCrystal(41.5f, 3.2f);

            // Acid Trench Platform with Updraft Wind Lift!
            createStonePlatform(52.5f, 1.6f, 9, "L2_UpdraftDeck", true, false);               // X=[47.1 .. 57.9]
            createPopUpSpikes(50.5f, 1.6f, 2.0f, true, 0f);
            createCrystal(54.5f, 2.8f);
            createWindZone(60.5f, 3.5f, 4.5f, 7.5f, new Vector2(2.0f, 18.0f), "WindZone_Updraft1");
            createCrystal(60.5f, 5.2f);

            // High Ledge reached via Updraft + Crystal Sawblade + Void Spitter (zero overlap between crystal & sawblade!)
            createStonePlatform(70.0f, 4.6f, 11, "L2_HighWindBridge", true, true);            // X=[63.4 .. 76.6]
            createSawblade(68.0f, 5.2f, new Vector3(0f, 2.4f, 0f), 2.4f, 0f);
            createCrystal(70.4f, 6.2f);
            createSpitter(73.4f, 4.6f, 2.0f, 2.7f);                                           // Ranged Void Spitter!
            createCrystal(73.2f, 6.2f);

            // SECTION 3 (X: 78 .. 114): CHECKPOINT #1 + ZOMBIE RIFT PORTAL #1!
            createStonePlatform(84.5f, 3.8f, 10, "L2_Checkpoint1Deck", true, false);          // X=[78.5 .. 90.5]
            createCheckpoint(81.5f, 3.8f, "Checkpoint_L2_1");
            createGroundedProp(85.5f, 3.8f, shroomSpr, 0.85f, 0.22f);
            createCrystal(88.2f, 5.0f);

            createStonePlatform(101.0f, 3.8f, 14, "L2_ZombieRift1Deck", true, true);          // X=[92.6 .. 109.4]
            createTutorial(94.2f, 3.8f, "ZOMBIE RIFT PORTAL + BLASTER",
                "Step into the swirling Purple Rift! Kip equips his Aether Blaster [F / Left-Click] — slay ALL zombies inside to return!");
            createZombieRiftEncounter(99.0f, 3.8f, 1, 5, 3.1f, "L2_Rift1");
            createCrystal(106.5f, 5.0f);

            // SECTION 4 (X: 112 .. 166): Moving Conduits, Acid Pools, Sentries & Headwind Ridge
            createMovingPlatform(113.5f, 3.8f, 3.2f, new Vector3(5.0f, 0f, 0f), 1.7f, 0f, "L2_Moving1"); // X sweep [111.9..120.1]
            createCrystal(116.5f, 5.5f);

            createStonePlatform(128.0f, 3.6f, 10, "L2_AcidRimL", true, false);                // X=[122.0 .. 134.0]
            createPopUpSpikes(126.0f, 3.6f, 2.2f, false, 0f);
            createCrystal(126.0f, 5.5f);
            // Solid stone Acid Pit Basin floor right underneath the Acid Pool (ZERO floating acid!)
            createStonePlatform(137.2f, 2.35f, 6, "L2_AcidPitBasinFloor", true, false);       // X=[133.6 .. 140.8]
            createAcidPool(137.2f, 3.6f, 6.5f);                                               // Trench [134.0 .. 140.4]
            createTiledPlatform(137.2f, 4.9f, 3.0f, 0.9f, floatingLedge, "L2_AcidBridgeCrumble", true);
            createCrystal(137.2f, 6.3f);

            createStonePlatform(147.0f, 3.6f, 11, "L2_SentryGorge", true, false);             // X=[140.4 .. 153.6]
            createCavernCeiling(147.0f, 10.6f, 12.0f, "L2_Ceiling1");
            createWraith(146.5f, 6.8f, 4.5f, 2.0f);                                           // Spectral Abyssal Wraith!
            createStalactite(144.2f, 10.6f);
            createStalactite(150.0f, 10.6f);
            createCrystal(146.5f, 5.0f);
            createCrystal(151.0f, 5.0f);

            createMovingPlatform(157.5f, 3.6f, 3.2f, new Vector3(0f, 2.6f, 0f), 1.8f, 0.5f, "L2_MovingLift"); // X=[155.9..159.1]
            createCrystal(157.5f, 6.8f);

            // SECTION 5 (X: 162 .. 222): CHECKPOINT #2 + GALE GAUNTLET + ZOMBIE RIFT PORTAL #2!
            createStonePlatform(169.0f, 4.8f, 11, "L2_Checkpoint2Deck", true, true);          // X=[162.4 .. 175.6]
            createCheckpoint(166.0f, 4.8f, "Checkpoint_L2_2");
            createCrystal(172.0f, 6.0f);

            createWindZone(185.0f, 5.8f, 14.0f, 6.0f, new Vector2(-16.5f, 0f), "WindZone_Headwind2");
            createTiledPlatform(181.0f, 4.8f, 4.0f, 1.0f, floatingLedge, "L2_StormLedge1", true);   // X=[179..183]
            createCrystal(181.0f, 6.3f);
            createSentry(186.0f, 7.6f, 2.0f, 0.7f);
            createTiledPlatform(189.0f, 5.0f, 4.0f, 1.0f, floatingLedge, "L2_StormLedge2", false);  // X=[187..191]
            createFoundation(189.0f, 4.12f, 2.8f, false); // Grounded masonry support pier!
            createCrystal(189.0f, 6.4f);

            createStonePlatform(205.0f, 4.6f, 16, "L2_ZombieRift2Deck", true, true);          // X=[195.4 .. 214.6]
            createCrawler(199.0f, 4.6f, 2.2f, 3.1f);
            createZombieRiftEncounter(205.5f, 4.6f, 2, 6, 3.4f, "L2_Rift2");
            createCrystal(212.0f, 5.8f);

            // SECTION 6 (X: 217 .. 272): High-Speed Conduit Gauntlet + Updraft + Pre-Boss Trial
            createMovingPlatform(219.0f, 4.6f, 3.2f, new Vector3(6.0f, 0f, 0f), 2.1f, 0f, "L2_MovingFast"); // X sweep [217.4..226.6]
            createCrystal(222.5f, 6.3f);

            createStonePlatform(235.5f, 4.2f, 12, "L2_PreBossGauntlet1", true, false);        // X=[228.3 .. 242.7]
            createPopUpSpikes(231.5f, 4.2f, 2.0f, true, 0f);
            createSawblade(235.5f, 4.8f, new Vector3(0f, 2.5f, 0f), 2.7f, 0f);
            createCrystal(235.5f, 6.8f);
            createSpitter(239.8f, 4.2f, 2.0f, 2.4f);                                          // Void Spitter guardian!
            createCrystal(240.5f, 5.4f);

            // Updraft + Final Pre-Boss Block guarded by Armored Rift Juggernaut!
            createWindZone(246.0f, 4.8f, 4.0f, 7.0f, new Vector2(2.5f, 18.0f), "WindZone_Updraft2");
            createStonePlatform(259.0f, 4.4f, 15, "L2_PreBossGauntlet2", true, false);        // X=[250.0 .. 268.0]
            createCavernCeiling(259.5f, 11.4f, 12.0f, "L2_Ceiling2");
            createJuggernaut(254.0f, 4.4f, 2.6f);                                             // Heavy Rift Juggernaut!
            createSawblade(257.5f, 5.0f, new Vector3(0f, 2.4f, 0f), 2.8f, 0.3f);
            createCrystal(257.5f, 6.8f);
            createSentry(261.5f, 7.6f, 2.2f, 0.8f);
            createStalactite(261.5f, 11.4f);
            createPopUpSpikes(264.5f, 4.4f, 2.0f, false, 0.2f);
            createCrystal(264.8f, 6.25f); // Final L2 Crystal (#27) — clear above spike tips!

            bossSanctuaryX = 276.0f;
            bossArenaCenterX = 297.5f; // BossArenaBlock spans [283.1 .. 311.9]
            bossX = 302.0f;
            goalX = 309.5f;            // Entire Core Reactor Portal [308.1 .. 310.9] sits 100% ON solid ground!
            endBarrierX = 310.7f;      // Solid invisible wall right behind portal — Kip CANNOT surpass it!
        }
        else
        {
            // =========================================================================
            // LEVEL 3: ABYSSAL OBSIDIAN CITADEL (X: -5 .. 376 | 28 Crystals | Flight + 2x Dash | Winds | 2 Zombie Rifts | 24 HP Omega Boss)
            // =========================================================================

            // SECTION 1 (X: -5 .. 40): Spawn & Propeller Flight Mastery!
            createStonePlatform(3.0f, 0.0f, 14, "L3_SpawnSanctuary", true, true);             // X=[-5.4 .. 11.4]
            createGroundedProp(-2.5f, 0.0f, clusterSpr, 1.0f, 0.25f);
            createGroundedProp(8.5f, 0.0f, shroomSpr, 0.85f, 0.22f);
            createTutorial(2.2f, 0.0f, "LEVEL 3 — PROPELLER FLIGHT UNLOCKED!",
                "Hold [SPACE / W] mid-air to FLY using your rechargeable Flight Fuel! Combine Flight + Double Dash to conquer the Citadel!");
            createCrystal(6.0f, 1.2f);
            createCrystal(10.0f, 2.8f);

            // Aerial Flight Canyon with Sawblade & Floating Crystals
            createSawblade(18.0f, 2.0f, new Vector3(0f, 3.6f, 0f), 2.5f, 0f);
            createCrystal(18.0f, 5.8f);
            createCrystal(24.0f, 5.2f);

            createStonePlatform(32.5f, 3.8f, 10, "L3_SkyLanding1", true, false);              // X=[26.5 .. 38.5]
            createMagmaImp(32.5f, 3.8f, 3.2f);                                                // Leaping Volcanic Magma Imp!
            createCrystal(31.2f, 5.5f);
            createCrystal(35.0f, 5.5f);

            // SECTION 2 (X: 40 .. 94): Heavy Gale Storm Tower + Sawblade Shaft + Grounded Magma-Acid River!
            createWindZone(48.0f, 5.2f, 14.0f, 7.5f, new Vector2(-17.5f, 0f), "L3_WindStorm1");
            createTiledPlatform(45.5f, 4.2f, 4.2f, 1.0f, floatingLedge, "L3_WindLedge1", true);
            createCrystal(45.5f, 5.8f);
            createWraith(51.0f, 7.6f, 4.5f, 2.2f);                                            // Spectral Abyssal Wraith!
            createTiledPlatform(53.5f, 4.8f, 4.2f, 1.0f, floatingLedge, "L3_WindLedge2", false);
            createFoundation(53.5f, 3.92f, 3.0f, false); // Grounded volcanic masonry support pier!
            createCrystal(53.5f, 6.4f);

            // Magma-Acid River WITH Solid Obsidian Basin Floor Underneath (ZERO floating lava!)
            createStonePlatform(64.0f, 3.6f, 9, "L3_MagmaRimL", true, false);                 // X=[58.6 .. 69.4]
            createPopUpSpikes(62.2f, 3.6f, 2.2f, true, 0f);
            createCrystal(62.2f, 5.2f);
            createStonePlatform(74.4f, 2.35f, 9, "L3_MagmaBasinFloor", true, false);          // X=[69.0 .. 79.8]
            createAcidPool(74.4f, 3.6f, 10.2f);                                               // Trench [69.4 .. 79.4]
            createSawblade(74.4f, 4.6f, new Vector3(0f, 3.2f, 0f), 2.8f, 0.4f);
            createCrystal(74.4f, 7.6f);

            createStonePlatform(86.0f, 4.2f, 11, "L3_SentryCitadel", true, true);             // X=[79.4 .. 92.6]
            createCavernCeiling(86.0f, 11.4f, 11.0f, "L3_Ceiling1");
            createSentry(85.0f, 7.4f, 2.4f, 0.8f);
            createStalactite(83.0f, 11.4f);
            createStalactite(89.0f, 11.4f);
            createCrystal(84.5f, 5.5f);
            createCrystal(89.5f, 5.5f);

            // SECTION 3 (X: 95 .. 138): CHECKPOINT #1 + ZOMBIE RIFT PORTAL #1 (5 Zombies)!
            createStonePlatform(101.0f, 4.2f, 10, "L3_Checkpoint1Deck", true, false);         // X=[95.0 .. 107.0]
            createCheckpoint(98.5f, 4.2f, "Checkpoint_L3_1");
            createCrystal(104.0f, 5.5f);

            createStonePlatform(118.0f, 4.2f, 15, "L3_ZombieRift1Deck", true, true);          // X=[109.0 .. 127.0]
            createTutorial(111.0f, 4.2f, "ABYSSAL RIFT ARENA #1",
                "Enter the Purple Rift and slay ALL 6 Rift Monsters (Zombies, Spitters, Wraiths & Juggernaut) in 30 seconds!");
            createZombieRiftEncounter(116.5f, 4.2f, 1, 6, 3.5f, "L3_Rift1");
            createCrystal(124.2f, 5.6f);

            // SECTION 4 (X: 130 .. 196): Vertical Sky-Flight Ascent + Moving Conduits + Wind Updrafts!
            createWindZone(132.5f, 6.2f, 5.0f, 9.5f, new Vector2(2.0f, 19.5f), "L3_WindUpdraft1");
            createCrystal(132.5f, 7.8f);
            createStonePlatform(142.5f, 7.2f, 10, "L3_SkySpire1", true, false);               // X=[136.5 .. 148.5]
            createPopUpSpikes(141.0f, 7.2f, 2.2f, false, 0f);
            createMagmaImp(145.0f, 7.2f, 2.5f);                                               // Leaping Magma Imp!
            createCrystal(142.5f, 8.8f);

            // Massive Flight Chasm with Double Sawblades, Abyssal Wraith & Mid-Air Crystals
            createSawblade(155.0f, 6.8f, new Vector3(0f, 3.4f, 0f), 2.9f, 0f);
            createCrystal(155.0f, 10.2f);
            createTiledPlatform(161.5f, 6.8f, 3.8f, 1.0f, floatingLedge, "L3_SkyRestCrumble", true);
            createCrystal(161.5f, 8.2f);
            createWraith(161.5f, 9.6f, 5.0f, 2.2f);                                           // Aerial Wraith ambush!
            createSawblade(168.0f, 6.4f, new Vector3(0f, 3.4f, 0f), 2.9f, 0.5f);
            createCrystal(168.0f, 9.8f);

            createStonePlatform(180.0f, 5.6f, 12, "L3_SkyBridge2", true, true);               // X=[172.8 .. 187.2]
            createSentry(178.0f, 8.6f, 2.6f, 0.8f);
            createSpitter(182.2f, 5.6f, 2.8f, 2.3f);                                          // Ranged Void Spitter!
            createCrystal(177.5f, 7.0f);
            createCrystal(184.0f, 7.0f);

            createMovingPlatform(191.5f, 5.6f, 3.2f, new Vector3(5.5f, -0.8f, 0f), 2.0f, 0f, "L3_Moving1"); // X sweep [189.9..198.6]
            createCrystal(194.5f, 7.2f);

            // SECTION 5 (X: 201 .. 270): CHECKPOINT #2 + WINDSTORM + ZOMBIE RIFT PORTAL #2 (6 Zombies)!
            createStonePlatform(207.5f, 4.8f, 11, "L3_Checkpoint2Deck", true, false);         // X=[200.9 .. 214.1]
            createCheckpoint(203.8f, 4.8f, "Checkpoint_L3_2");
            createCrystal(210.5f, 6.2f);

            createWindZone(225.0f, 6.0f, 15.0f, 7.0f, new Vector2(-18.5f, 0f), "L3_WindStorm2");
            createTiledPlatform(220.0f, 4.8f, 4.0f, 1.0f, floatingLedge, "L3_StormTile1", true);
            createCrystal(220.0f, 6.4f);
            createSawblade(225.5f, 5.6f, new Vector3(0f, 2.8f, 0f), 3.0f, 0.2f);
            createTiledPlatform(231.0f, 5.2f, 4.0f, 1.0f, floatingLedge, "L3_StormTile2", false);
            createFoundation(231.0f, 4.32f, 2.8f, false); // Grounded volcanic masonry support pier!
            createCrystal(231.0f, 6.8f);

            createStonePlatform(248.0f, 4.8f, 16, "L3_ZombieRift2Deck", true, true);          // X=[238.4 .. 257.6]
            createCrawler(242.0f, 4.8f, 2.2f, 3.5f);
            createZombieRiftEncounter(248.0f, 4.8f, 2, 7, 3.8f, "L3_Rift2");
            createCrystal(254.8f, 6.2f);

            // SECTION 6 (X: 260 .. 328): Final Obsidian Gauntlet + Checkpoint #3!
            createMovingPlatform(262.0f, 4.8f, 3.2f, new Vector3(6.0f, 0f, 0f), 2.3f, 0f, "L3_MovingFast"); // X sweep [260.4..269.6]
            createCrystal(265.5f, 6.8f);

            createStonePlatform(279.0f, 4.8f, 13, "L3_ObsidianHall1", true, false);           // X=[271.2 .. 286.8]
            createPopUpSpikes(274.5f, 4.8f, 2.2f, true, 0f);
            createSawblade(279.0f, 5.4f, new Vector3(0f, 2.8f, 0f), 3.1f, 0f);
            createCrystal(279.0f, 7.6f);
            createMagmaImp(283.2f, 4.8f, 2.5f);                                               // Leaping Volcanic Magma Imp!
            createCrystal(284.0f, 6.2f);

            // High-Wind Flight Leap to Final Pre-Boss Obsidian Citadel Hall!
            createWindZone(293.0f, 6.0f, 9.0f, 7.5f, new Vector2(-14.0f, 16.0f), "L3_WindFinale");
            createCrystal(293.0f, 8.2f);

            createStonePlatform(312.5f, 4.8f, 18, "L3_ObsidianHall2", true, true);            // X=[301.7 .. 323.3]
            createCavernCeiling(313.5f, 11.8f, 16.0f, "L3_Ceiling2");
            createJuggernaut(305.5f, 4.8f, 3.2f);                                             // Heavy Armored Rift Juggernaut!
            createPopUpSpikes(309.5f, 4.8f, 2.0f, true, 0f);
            createSawblade(313.5f, 5.4f, new Vector3(0f, 2.6f, 0f), 3.1f, 0.2f);
            createCrystal(313.5f, 7.8f);
            createSentry(318.0f, 8.2f, 2.2f, 0.8f);
            createStalactite(316.0f, 11.8f);
            createStalactite(320.2f, 11.8f);
            createPopUpSpikes(319.2f, 4.8f, 1.8f, false, 0.3f);
            createCrystal(319.2f, 6.7f); // Final L3 Crystal (#32) — clear of right-end Fire Brazier!

            bossSanctuaryX = 332.0f;
            bossArenaCenterX = 354.5f; // BossArenaBlock spans [340.1 .. 368.9]
            bossX = 359.0f;
            goalX = 366.5f;            // Entire Core Reactor Portal [365.1 .. 367.9] sits 100% ON solid obsidian ground!
            endBarrierX = 367.7f;      // Solid invisible wall right behind portal — Kip CANNOT walk/dash/fly past it!
        }

        // ==================== ORANGE GEM SANCTUARY + BOSS-GATE CHECKPOINT + ESCALATING FINAL BOSS ARENA ====================
        float arenaY = isL3 ? 4.8f : 4.4f;
        createStonePlatform(bossSanctuaryX, arenaY, 6, "OrangeGemSanctuary", true, false);
        createCheckpoint(bossSanctuaryX - 1.8f, arenaY, isL3 ? "Checkpoint_L3_BossGate" : "Checkpoint_L2_BossGate");
        createTutorial(bossSanctuaryX - 0.2f, arenaY,
            isL3 ? "OMEGA OVERSEER GATE" : "STORM OVERSEER GATE",
            isL3
                ? "Grab the Orange Gem to awaken the OMEGA ABYSSAL OVERSEER! Use Flight [HOLD SPACE], Double Dash, Blaster [F/Click], and Head Stomps!"
                : "Grab the Orange Gem to awaken the STORM RIFT OVERSEER! Use Double Jump + Double Dash to dodge his Meteor Storm and STOMP his head!");

        GameObject orangeGemObj = new GameObject("OrangeDoubleJumpGem");
        orangeGemObj.transform.SetParent(collectiblesParent.transform);
        orangeGemObj.transform.position = new Vector3(bossSanctuaryX + 1.4f, arenaY + 1.25f, 0f);
        orangeGemObj.transform.localScale = new Vector3(0.88f, 0.88f, 1f);
        SpriteRenderer ogSr = orangeGemObj.AddComponent<SpriteRenderer>();
        ogSr.sprite = orangeGemFrames[0];
        ogSr.sortingOrder = 6;
        addFrameAnimator(orangeGemObj, ogSr, orangeGemFrames, 8f, false, false, true);
        CircleCollider2D ogCol = orangeGemObj.AddComponent<CircleCollider2D>();
        ogCol.isTrigger = true;
        ogCol.radius = 0.78f;
        orangeGemObj.AddComponent<DoubleJumpGem>();
        LevelBuilder.CreateOrbitalVortexParticles(orangeGemObj.transform, "OrangeGemAura", Vector3.zero,
            new Color(1f, 0.58f, 0.10f, 0.95f), 16f, 1.1f, 0.22f, 0.55f, 3.8f, sparkleMat, 7, true);

        // Dedicated Wide Boss Arena Block (28.8 units wide!)
        GameObject bossArenaBlock = createStonePlatform(bossArenaCenterX, arenaY, 24, "BossArenaBlock", true, false);

        // Invisible Start & End Level Barriers
        GameObject startBarrier = new GameObject("StartOfLevelBarrier");
        startBarrier.transform.SetParent(levelParent.transform);
        startBarrier.transform.position = new Vector3(-5.55f, 6.0f, 0f);
        BoxCollider2D startBarrierCol = startBarrier.AddComponent<BoxCollider2D>();
        startBarrierCol.size = new Vector2(1.0f, 26.0f);

        GameObject endBarrier = new GameObject("EndOfLevelBarrier");
        endBarrier.transform.SetParent(levelParent.transform);
        endBarrier.transform.position = new Vector3(endBarrierX, 10.0f, 0f);
        BoxCollider2D endBarrierCol = endBarrier.AddComponent<BoxCollider2D>();
        endBarrierCol.isTrigger = false;
        endBarrierCol.size = new Vector2(1.2f, 36.0f);

        // Two-Stage Boss Zone One-Way Barriers for BOTH Level 2 and Level 3:
        // 1) PreCheckpointLockBarrier (left edge of OrangeGemSanctuary = bossSanctuaryX - 3.6 - 0.2):
        //    Locks the instant Kip reaches BossArenaBlock (bossArenaCenterX - 14.4 + 0.2) so Kip can only
        //    retreat back to the Final Checkpoint — NEVER back into the earlier level's traps/enemies!
        // 2) BossVictoryArenaBarrier (left edge of BossArenaBlock = bossArenaCenterX - 14.4 - 0.2):
        //    Locks the instant Kip kills the Boss so Kip cannot return to the Checkpoint ground — ONLY the Portal remains!
        float sanctuaryLeftEdgeX = bossSanctuaryX - 3.80f;
        float bossBlockLeftEdgeX = bossArenaCenterX - 14.60f;
        float bossGroundReachX   = bossArenaCenterX - 14.20f;
        Color preWallColor = isL3 ? new Color(1f, 0.42f, 0.16f, 0.48f) : new Color(0.68f, 0.36f, 1f, 0.48f);
        BossBarrierWall preCpBarrier = LevelBuilder.CreateBossBarrierWall(levelParent.transform, "PreCheckpointLockBarrier",
            sanctuaryLeftEdgeX, arenaY, true, bossGroundReachX,
            "RETURN PATH SEALED! YOU CAN ONLY RETREAT TO THE FINAL CHECKPOINT!",
            sawRailSpr, preWallColor, sparkleMat);
        BossBarrierWall bossVicBarrier = LevelBuilder.CreateBossBarrierWall(levelParent.transform, "BossVictoryArenaBarrier",
            bossBlockLeftEdgeX, arenaY, false, 99999f,
            "BOSS DEFEATED! ENTER THE GLOWING PORTAL AHEAD!",
            sawRailSpr, new Color(1f, 0.86f, 0.28f, 0.54f), sparkleMat);

        // Core Reactor Goal Portal (100% ON THE GROUND, Locked until Boss dies!)
        GameObject goalObj = new GameObject("CoreReactorGoal");
        goalObj.transform.SetParent(levelParent.transform);
        goalObj.transform.position = new Vector3(goalX, arenaY + 1.42f, 0f);
        goalObj.transform.localScale = new Vector3(1.12f, 1.12f, 1f);
        SpriteRenderer goalSr = goalObj.AddComponent<SpriteRenderer>();
        goalSr.sprite = portalFrames[0];
        goalSr.sortingOrder = 1;
        BoxCollider2D goalCol = goalObj.AddComponent<BoxCollider2D>();
        goalCol.isTrigger = true;
        goalCol.size = new Vector2(1.7f, 2.6f);

        ParticleSystem vortexPS = LevelBuilder.CreateOrbitalVortexParticles(goalObj.transform, "ReactorVortexSwirl", Vector3.zero,
            new Color(0.25f, 1f, 0.92f, 0.95f), 28f, 1.4f, 0.28f, 0.65f, 4.6f, sparkleMat, 6, false);
        ParticleSystem embersPS = LevelBuilder.CreateAmbientParticles(goalObj.transform, "ReactorGoldenEmbers", Vector3.zero, new Vector3(2.0f, 2.4f, 0.1f),
            new Color(1f, 0.88f, 0.35f, 0.88f), 18f, 1.8f, 0.24f, 0.75f, sparkleMat, 7, false, -0.22f, true);

        GoalZone gz = goalObj.AddComponent<GoalZone>();
        SerializedObject gzSo = new SerializedObject(gz);
        gzSo.FindProperty("portalRenderer").objectReferenceValue = goalSr;
        SerializedProperty openFramesProp = gzSo.FindProperty("openingFrames");
        openFramesProp.arraySize = 5;
        for (int i = 0; i < 5; i++) openFramesProp.GetArrayElementAtIndex(i).objectReferenceValue = portalFrames[i];
        SerializedProperty loopFramesProp = gzSo.FindProperty("openLoopFrames");
        loopFramesProp.arraySize = 4;
        for (int i = 0; i < 4; i++) loopFramesProp.GetArrayElementAtIndex(i).objectReferenceValue = portalFrames[4 + i];
        gzSo.FindProperty("vortexSwirlPS").objectReferenceValue = vortexPS;
        gzSo.FindProperty("goldenEmbersPS").objectReferenceValue = embersPS;
        gzSo.FindProperty("openTriggerDistance").floatValue = 8.5f;
        gzSo.FindProperty("recloseDistance").floatValue = 13.0f;
        gzSo.FindProperty("lockedByBoss").boolValue = true;
        gzSo.ApplyModifiedProperties();

        // ESCALATING FINAL BOSS (Tier 2 in Level 2, Tier 3 in Level 3 — Boots planted flush on arena floor!)
        GameObject bossObj = new GameObject(isL3 ? "FinalBoss_OmegaOverseer" : "FinalBoss_StormOverseer");
        bossObj.transform.SetParent(enemiesParent.transform);
        float bossScale = isL3 ? 1.38f : 1.24f;
        bossObj.transform.position = new Vector3(bossX, arenaY + 1.48f * bossScale, 0f);
        bossObj.transform.localScale = new Vector3(bossScale, bossScale, 1f);

        SpriteRenderer bossSr = bossObj.AddComponent<SpriteRenderer>();
        bossSr.sprite = bossFrames[0];
        bossSr.sortingOrder = 7;
        // True full-vibrancy Crystal Overseer (L2) and Volcanic Fire Titan (L3) pixel art!
        bossSr.color = Color.white;

        BoxCollider2D bossCol = bossObj.AddComponent<BoxCollider2D>();
        bossCol.isTrigger = true;
        bossCol.size = new Vector2(2.15f, 2.75f);

        FinalBoss fb = bossObj.AddComponent<FinalBoss>();
        SerializedObject fbSo = new SerializedObject(fb);
        fbSo.FindProperty("bossName").stringValue = isL3 ? "OMEGA ABYSSAL OVERSEER" : "STORM RIFT OVERSEER";
        fbSo.FindProperty("bossTier").intValue = levelNum;
        fbSo.FindProperty("maxHealth").intValue = isL3 ? 24 : 18;
        fbSo.FindProperty("contactDamage").intValue = 1;
        fbSo.FindProperty("activationDistance").floatValue = 18.0f;
        fbSo.FindProperty("arenaMinX").floatValue = bossArenaCenterX - 11.5f;
        fbSo.FindProperty("arenaMaxX").floatValue = bossArenaCenterX + 8.5f;
        fbSo.FindProperty("moveSpeed").floatValue = isL3 ? 3.5f : 3.1f;
        fbSo.FindProperty("angryMoveSpeed").floatValue = isL3 ? 5.1f : 4.5f;
        fbSo.FindProperty("spriteRenderer").objectReferenceValue = bossSr;
        fbSo.FindProperty("arenaGroundTransform").objectReferenceValue = bossArenaBlock.transform;
        fbSo.FindProperty("linkedPortal").objectReferenceValue = gz;
        fbSo.FindProperty("preCheckpointBarrier").objectReferenceValue = preCpBarrier;
        fbSo.FindProperty("bossVictoryBarrier").objectReferenceValue = bossVicBarrier;

        AssignSpriteArray(fbSo.FindProperty("bossFrames"), bossFrames);
        AssignSpriteArray(fbSo.FindProperty("walkFrames"), bossWalkFrames);
        AssignSpriteArray(fbSo.FindProperty("angryWalkFrames"), bossAngryWalkFrames);
        AssignSpriteArray(fbSo.FindProperty("projectileFrames"), bossProjFrames);
        AssignSpriteArray(fbSo.FindProperty("zombieMinionFrames"), zombieFrames);
        fbSo.ApplyModifiedProperties();

        // Ambient Themed Particles across full level
        int sporeCount = isL3 ? 13 : 11;
        Color sporeColor = isL3 ? new Color(1f, 0.52f, 0.14f, 0.82f) : new Color(0.64f, 0.45f, 1f, 0.65f);
        for (int s = 0; s < sporeCount; s++)
        {
            float sx = 8f + s * 30f;
            LevelBuilder.CreateAmbientParticles(ambienceParent.transform, $"ThemedAmbience_{s}", new Vector3(sx, 4.2f, 0f), new Vector3(28f, 9.5f, 1f),
                sporeColor, isL3 ? 20f : 13f, 3.6f, isL3 ? 0.24f : 0.18f, isL3 ? 0.95f : 0.50f, sparkleMat, 1, true, isL3 ? -0.18f : -0.03f, true);

            // Level 3: Blazing Volcanic Lava Inferno rising from the Abyss below across the ENTIRE level!
            if (isL3)
            {
                LevelBuilder.CreateAmbientParticles(ambienceParent.transform, $"AbyssVolcanicFire_{s}", new Vector3(sx, -4.2f, 0f), new Vector3(28f, 2.6f, 1f),
                    new Color(1f, 0.34f, 0.05f, 0.88f), 26f, 2.2f, 0.55f, 1.85f, sparkleMat, -4, true, -0.45f, true);
                LevelBuilder.CreateAmbientParticles(ambienceParent.transform, $"AbyssVolcanicGlow_{s}", new Vector3(sx, -3.5f, 0f), new Vector3(28f, 2.2f, 1f),
                    new Color(1f, 0.55f, 0.12f, 0.34f), 10f, 3.2f, 1.65f, 0.75f, dustMat, -5, true, -0.18f, true);
            }
        }

        // Abyss Kill Floor (Y = [-9.4 .. -6.2], strictly ABOVE the Zombie Rift Chambers at Y = -26!)
        GameObject abyss = new GameObject("AbyssKillFloor");
        abyss.transform.SetParent(hazardsParent.transform);
        abyss.transform.position = new Vector3(185f, -7.8f, 0f);
        BoxCollider2D abyssCol = abyss.AddComponent<BoxCollider2D>();
        abyssCol.isTrigger = true;
        abyssCol.size = new Vector2(420f, 3.2f);
        Hazard abyssHaz = abyss.AddComponent<Hazard>();
        SerializedObject abyssSo = new SerializedObject(abyssHaz);
        abyssSo.FindProperty("isInstantKill").boolValue = true;
        abyssSo.ApplyModifiedProperties();

        // Mathematical anti-collision check on all moving platforms!
        LevelBuilder.ValidateNoPlatformCollisions(platformSweeps);

        EditorSceneManager.SaveScene(scene, scenePath);
        CaptureExtendedScreenshots(levelNum, bossArenaCenterX, arenaY);
        Debug.Log($"Level {levelNum} Scene built cleanly with ZERO platform collisions and saved to {scenePath}!");
    }

    private static void AssignSpriteArray(SerializedProperty prop, Sprite[] sprites)
    {
        prop.arraySize = sprites != null ? sprites.Length : 0;
        for (int i = 0; i < prop.arraySize; i++)
        {
            prop.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
        }
    }

    private static void CaptureExtendedScreenshots(int levelNum, float bossArenaCenterX, float arenaY)
    {
        if (!Directory.Exists("Screenshots")) Directory.CreateDirectory("Screenshots");
        Camera cam = Camera.main;
        if (cam == null) return;

        Vector3 origPos = cam.transform.position;
        RenderTexture rt = new RenderTexture(1280, 720, 24);
        cam.targetTexture = rt;
        Texture2D tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);

        (string file, Vector3 pos)[] shots = (levelNum == 2)
            ? new[]
            {
                ("Screenshots/shot_L2_spawn_lamps.png", new Vector3(3.0f, 2.2f, -10f)),
                ("Screenshots/shot_L2_checkpoint_and_rift.png", new Vector3(91.5f, 5.2f, -10f)),
                ("Screenshots/shot_L2_traps_and_moving.png", new Vector3(119.5f, 4.8f, -10f)),
                ("Screenshots/shot_L2_zombie_rift_chamber.png", new Vector3(99.0f, -20.2f, -10f)),
                ("Screenshots/shot_L2_storm_boss.png", new Vector3(bossArenaCenterX + 5.5f, arenaY + 2.0f, -10f))
            }
            : new[]
            {
                ("Screenshots/shot_L3_spawn_lamps.png", new Vector3(3.0f, 2.2f, -10f)),
                ("Screenshots/shot_L3_magma_pool_clean.png", new Vector3(74.4f, 4.2f, -10f)),
                ("Screenshots/shot_L3_checkpoint_and_rift.png", new Vector3(109.0f, 5.6f, -10f)),
                ("Screenshots/shot_L3_moving_flames.png", new Vector3(193.0f, 6.2f, -10f)),
                ("Screenshots/shot_L3_zombie_rift_chamber.png", new Vector3(116.5f, -20.2f, -10f)),
                ("Screenshots/shot_L3_omega_boss.png", new Vector3(bossArenaCenterX + 5.5f, arenaY + 2.2f, -10f))
            };

        cam.transform.position = shots[0].pos;
        cam.Render();

        foreach (var shot in shots)
        {
            cam.transform.position = shot.pos;
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            File.WriteAllBytes(shot.file, tex.EncodeToPNG());
            Debug.Log("Captured Project 3 screenshot: " + shot.file);
        }

        RenderTexture.active = null;
        cam.targetTexture = null;
        cam.transform.position = origPos;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
    }
}
