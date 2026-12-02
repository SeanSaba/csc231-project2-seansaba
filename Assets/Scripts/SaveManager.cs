using UnityEngine;

/// <summary>
/// Persists 3-level progression, best stats, and separate Music & SFX volume settings
/// via PlayerPrefs (works seamlessly on both Windows Standalone and WebGL / itch.io!).
/// </summary>
public static class SaveManager
{
    private const string KeyUnlockedLevel = "KipCC_HighestUnlockedLevel";
    private const string KeyCompletedLevel = "KipCC_HighestCompletedLevel";
    private const string KeyMusicVol = "KipCC_MusicVolume";
    private const string KeySfxVol = "KipCC_SfxVolume";
    private const string KeyMuted = "KipCC_IsMuted";

    // Runtime transient flags for animating Kip's journey across the World Map after finishing a level!
    public static int PendingUnlockAnimationFromLevel { get; set; } = 0; // 1 => animate 1->2, 2 => animate 2->3
    public static int PendingUnlockAnimationToLevel { get; set; } = 0;
    public static bool SkipTitleOnMapReturn { get; set; } = false;
    public static bool ShowGrandFinaleEndingOnMap { get; set; } = false;

    public static int HighestUnlockedLevel
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt(KeyUnlockedLevel, 1), 1, 3);
        set
        {
            int clamped = Mathf.Clamp(value, 1, 3);
            if (clamped > HighestUnlockedLevel)
            {
                PlayerPrefs.SetInt(KeyUnlockedLevel, clamped);
                PlayerPrefs.Save();
            }
        }
    }

    public static int HighestCompletedLevel
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt(KeyCompletedLevel, 0), 0, 3);
        set
        {
            int clamped = Mathf.Clamp(value, 0, 3);
            if (clamped > HighestCompletedLevel)
            {
                PlayerPrefs.SetInt(KeyCompletedLevel, clamped);
                PlayerPrefs.Save();
            }
        }
    }

    public static bool IsLevelUnlocked(int levelIndex)
    {
        return levelIndex <= 1 || levelIndex <= HighestUnlockedLevel;
    }

    public static void MarkLevelCompleted(int levelIndex, float elapsedSeconds, int crystalsCollected)
    {
        int prevUnlocked = HighestUnlockedLevel;
        HighestCompletedLevel = Mathf.Max(HighestCompletedLevel, levelIndex);

        if (levelIndex == 1 && prevUnlocked < 2)
        {
            HighestUnlockedLevel = 2;
            PendingUnlockAnimationFromLevel = 1;
            PendingUnlockAnimationToLevel = 2;
        }
        else if (levelIndex == 2 && prevUnlocked < 3)
        {
            HighestUnlockedLevel = 3;
            PendingUnlockAnimationFromLevel = 2;
            PendingUnlockAnimationToLevel = 3;
        }
        else if (levelIndex == 3)
        {
            PendingUnlockAnimationFromLevel = 0;
            PendingUnlockAnimationToLevel = 0;
            ShowGrandFinaleEndingOnMap = true;
        }

        string timeKey = $"KipCC_BestTime_L{levelIndex}";
        float oldBest = PlayerPrefs.GetFloat(timeKey, 99999f);
        if (elapsedSeconds > 0f && elapsedSeconds < oldBest)
        {
            PlayerPrefs.SetFloat(timeKey, elapsedSeconds);
        }

        string gemKey = $"KipCC_BestGems_L{levelIndex}";
        int oldGems = PlayerPrefs.GetInt(gemKey, 0);
        if (crystalsCollected > oldGems)
        {
            PlayerPrefs.SetInt(gemKey, crystalsCollected);
        }

        PlayerPrefs.Save();
    }

    public static float GetBestTime(int levelIndex) => PlayerPrefs.GetFloat($"KipCC_BestTime_L{levelIndex}", 0f);
    public static int GetBestGems(int levelIndex) => PlayerPrefs.GetInt($"KipCC_BestGems_L{levelIndex}", 0);

    public static float MusicVolume
    {
        get => Mathf.Clamp01(PlayerPrefs.GetFloat(KeyMusicVol, 0.85f));
        set
        {
            PlayerPrefs.SetFloat(KeyMusicVol, Mathf.Clamp01(value));
            PlayerPrefs.Save();
        }
    }

    public static float SfxVolume
    {
        get => Mathf.Clamp01(PlayerPrefs.GetFloat(KeySfxVol, 1.0f));
        set
        {
            PlayerPrefs.SetFloat(KeySfxVol, Mathf.Clamp01(value));
            PlayerPrefs.Save();
        }
    }

    public static bool IsMuted
    {
        get => PlayerPrefs.GetInt(KeyMuted, 0) == 1;
        set
        {
            PlayerPrefs.SetInt(KeyMuted, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    public static void ResetAllProgress()
    {
        PlayerPrefs.DeleteKey(KeyUnlockedLevel);
        PlayerPrefs.DeleteKey(KeyCompletedLevel);
        for (int i = 1; i <= 3; i++)
        {
            PlayerPrefs.DeleteKey($"KipCC_BestTime_L{i}");
            PlayerPrefs.DeleteKey($"KipCC_BestGems_L{i}");
        }
        PendingUnlockAnimationFromLevel = 0;
        PendingUnlockAnimationToLevel = 0;
        ShowGrandFinaleEndingOnMap = false;
        PlayerPrefs.Save();
    }

    public static bool IsFullscreen => Screen.fullScreen;

    public static void ToggleFullscreen()
    {
        bool goFullscreen = !Screen.fullScreen;
        if (goFullscreen)
        {
            int w = Display.main != null && Display.main.systemWidth > 0 ? Display.main.systemWidth : Screen.currentResolution.width;
            int h = Display.main != null && Display.main.systemHeight > 0 ? Display.main.systemHeight : Screen.currentResolution.height;
            if (w < 640 || h < 480) { w = 1920; h = 1080; }
            Screen.SetResolution(w, h, FullScreenMode.FullScreenWindow);
        }
        else
        {
            Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
        }
    }

    public static bool CheckFullscreenHotkey()
    {
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb == null) return false;

        bool f11 = kb.f11Key.wasPressedThisFrame;
        bool altEnter = (kb.leftAltKey.isPressed || kb.rightAltKey.isPressed) && kb.enterKey.wasPressedThisFrame;
        if (f11 || altEnter)
        {
            ToggleFullscreen();
            return true;
        }
        return false;
    }
}
