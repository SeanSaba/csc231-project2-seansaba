using System.Collections;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Audio Sources")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioSource voiceSource;

    [Header("Clips (Apocalyptic / Heroic Pre-Boss)")]
    [SerializeField] private AudioClip jumpClip;
    [SerializeField] private AudioClip landClip;
    [SerializeField] private AudioClip impactClip;
    [SerializeField] private AudioClip dashClip;
    [SerializeField] private AudioClip collectClip;
    [SerializeField] private AudioClip hurtClip;
    [SerializeField] private AudioClip playerDeathClip;
    [SerializeField] private AudioClip checkpointClip;
    [SerializeField] private AudioClip winClip;
    [SerializeField] private AudioClip musicLoopClip;
    [SerializeField] private AudioClip musicPeaceLoopClip;

    [Header("Clips (Peace & Freedom Post-Boss)")]
    [SerializeField] private AudioClip jumpPeaceClip;
    [SerializeField] private AudioClip landPeaceClip;
    [SerializeField] private AudioClip dashPeaceClip;
    [SerializeField] private AudioClip collectPeaceClip;

    [Header("Clips (Boss)")]
    [SerializeField] private AudioClip bossIntroClip;
    [SerializeField] private AudioClip bossRoarClip;
    [SerializeField] private AudioClip bossTauntClip;
    [SerializeField] private AudioClip bossStepClip;
    [SerializeField] private AudioClip bossChargeClip;

    [Header("Clips (Project 3: Gun, Zombies, Rift, Wind, Flight, Map)")]
    [SerializeField] private AudioClip gunShootClip;
    [SerializeField] private AudioClip zombieGroanClip;
    [SerializeField] private AudioClip zombieDieClip;
    [SerializeField] private AudioClip riftWarpClip;
    [SerializeField] private AudioClip windWhooshClip;
    [SerializeField] private AudioClip flightHumClip;
    [SerializeField] private AudioClip mapUnlockClip;
    [SerializeField] private AudioClip zombiesComingClip;
    [SerializeField] private AudioClip zombieHordeClip;

    private bool isMuted = false;
    private float musicVolume = 0.85f;
    private float sfxVolume = 1.0f;
    private float startupSilenceUntil = 0f;
    private float musicDuckMultiplier = 1f;
    private float musicFadeMultiplier = 1f;
    private bool isPeaceMusicActive = false;
    private Coroutine musicDuckRoutine;
    private Coroutine musicSwitchRoutine;
    private AudioSource[] sfxPool;
    private int sfxPoolIndex;

    public bool IsMuted => isMuted;
    public float MusicVolume => musicVolume;
    public float SfxVolume => sfxVolume;
    public float MasterVolume => musicVolume; // Backward compatibility alias

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        startupSilenceUntil = Time.unscaledTime + 0.40f;

        // Restore persisted Music & SFX settings!
        musicVolume = SaveManager.MusicVolume;
        sfxVolume = SaveManager.SfxVolume;
        isMuted = SaveManager.IsMuted;

        if (musicSource == null) musicSource = gameObject.AddComponent<AudioSource>();
        if (sfxSource == null) sfxSource = gameObject.AddComponent<AudioSource>();
        if (voiceSource == null) voiceSource = gameObject.AddComponent<AudioSource>();

        musicSource.loop = true;
        musicSource.playOnAwake = false;
        musicSource.spatialBlend = 0f;
        musicSource.ignoreListenerPause = true;
        musicSource.priority = 10;
        musicSource.mute = isMuted;

        sfxSource.loop = false;
        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 0f;
        sfxSource.ignoreListenerPause = true;
        sfxSource.priority = 32;
        sfxSource.mute = isMuted;

        // Small round-robin SFX AudioSource pool so per-call pitch jitter never warps already-playing SFX!
        sfxPool = new AudioSource[5];
        sfxPool[0] = sfxSource;
        for (int i = 1; i < sfxPool.Length; i++)
        {
            AudioSource src = gameObject.AddComponent<AudioSource>();
            src.loop = false;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.ignoreListenerPause = true;
            src.priority = 32;
            src.mute = isMuted;
            sfxPool[i] = src;
        }

        voiceSource.loop = false;
        voiceSource.playOnAwake = false;
        voiceSource.spatialBlend = 0f;
        voiceSource.ignoreListenerPause = true;
        voiceSource.priority = 0;
        voiceSource.mute = isMuted;
    }

    private void Start()
    {
        TryStartMusic();
    }

    private void Update()
    {
        AudioClip desiredMusic = (isPeaceMusicActive && musicPeaceLoopClip != null) ? musicPeaceLoopClip : musicLoopClip;
        if (desiredMusic != null && !isMuted && !musicSource.isPlaying && musicSwitchRoutine == null)
        {
            TryStartMusic();
        }
        if (musicSource != null && musicSource.isPlaying)
        {
            float baseMusicVol = isPeaceMusicActive ? 0.68f : 0.62f;
            musicSource.volume = baseMusicVol * musicVolume * musicDuckMultiplier * musicFadeMultiplier;
        }
    }

    private void TryStartMusic()
    {
        if (musicSwitchRoutine != null) return;
        AudioClip desiredMusic = (isPeaceMusicActive && musicPeaceLoopClip != null) ? musicPeaceLoopClip : musicLoopClip;
        if (desiredMusic == null || isMuted || musicSource.isPlaying) return;

        if (desiredMusic.loadState == AudioDataLoadState.Unloaded)
        {
            desiredMusic.LoadAudioData();
        }

        if (desiredMusic.loadState == AudioDataLoadState.Loaded)
        {
            musicSource.clip = desiredMusic;
            float baseMusicVol = isPeaceMusicActive ? 0.68f : 0.62f;
            musicSource.volume = baseMusicVol * musicVolume * musicDuckMultiplier * musicFadeMultiplier;
            musicSource.Play();
        }
    }

    public void SwitchToPeaceMusic()
    {
        if (isPeaceMusicActive || musicPeaceLoopClip == null) return;
        isPeaceMusicActive = true;
        if (musicSwitchRoutine != null) StopCoroutine(musicSwitchRoutine);
        musicSwitchRoutine = StartCoroutine(CrossfadeToPeaceRoutine());
    }

    private IEnumerator CrossfadeToPeaceRoutine()
    {
        float fadeOut = 0.75f;
        float elapsed = 0f;
        while (elapsed < fadeOut)
        {
            musicFadeMultiplier = Mathf.Lerp(1f, 0f, elapsed / fadeOut);
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
        musicFadeMultiplier = 0f;
        musicSource.Stop();

        if (musicPeaceLoopClip.loadState == AudioDataLoadState.Unloaded)
        {
            musicPeaceLoopClip.LoadAudioData();
        }
        float waitLoad = 0f;
        while (musicPeaceLoopClip.loadState == AudioDataLoadState.Loading && waitLoad < 1.5f)
        {
            waitLoad += Time.unscaledDeltaTime;
            yield return null;
        }
        musicSource.clip = musicPeaceLoopClip;
        musicSource.volume = 0f;
        if (!isMuted && musicPeaceLoopClip.loadState == AudioDataLoadState.Loaded) musicSource.Play();

        float fadeIn = 1.25f;
        elapsed = 0f;
        while (elapsed < fadeIn)
        {
            musicFadeMultiplier = Mathf.Lerp(0f, 1f, elapsed / fadeIn);
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
        musicFadeMultiplier = 1f;
        musicSwitchRoutine = null;
    }

    public void PlayJumpSound()
    {
        AudioClip c = (isPeaceMusicActive && jumpPeaceClip != null) ? jumpPeaceClip : jumpClip;
        PlaySFX(c, isPeaceMusicActive ? 0.56f : 0.66f, Random.Range(0.96f, 1.04f));
    }

    public void PlayLandSound()
    {
        AudioClip c = (isPeaceMusicActive && landPeaceClip != null) ? landPeaceClip : landClip;
        PlaySFX(c, isPeaceMusicActive ? 0.50f : 0.60f, Random.Range(0.95f, 1.06f));
    }

    public void PlayImpactSound() => PlaySFX(impactClip != null ? impactClip : landClip, 0.86f, Random.Range(0.92f, 1.08f));

    public void PlayDashSound()
    {
        AudioClip c = (isPeaceMusicActive && dashPeaceClip != null) ? dashPeaceClip : dashClip;
        PlaySFX(c, isPeaceMusicActive ? 0.72f : 0.86f);
    }

    public void PlayCollectSound()
    {
        AudioClip c = (isPeaceMusicActive && collectPeaceClip != null) ? collectPeaceClip : collectClip;
        PlaySFX(c, 0.88f);
    }

    public void PlayHurtSound() => PlaySFX(hurtClip, 0.94f);

    public void PlayPlayerDeathSound()
    {
        if (playerDeathClip == null || isMuted) return;
        if (musicDuckRoutine != null) StopCoroutine(musicDuckRoutine);
        musicDuckRoutine = StartCoroutine(DuckMusicTemporarily(0.12f, 2.4f));
        voiceSource.pitch = 1.0f;
        voiceSource.volume = 1.0f;
        voiceSource.PlayOneShot(playerDeathClip, 1.0f * sfxVolume);
    }

    public void PlayCheckpointSound() => PlaySFX(checkpointClip, 0.90f);
    public void PlayWinSound() => PlaySFX(winClip, 1f);

    public void PlayBossIntroSound()
    {
        if (bossIntroClip == null || isMuted) return;
        if (musicDuckRoutine != null) StopCoroutine(musicDuckRoutine);
        musicDuckRoutine = StartCoroutine(DuckMusicTemporarily(0.10f, 2.95f));
        voiceSource.pitch = 1.0f;
        voiceSource.volume = 1.0f;
        voiceSource.PlayOneShot(bossIntroClip, 1.0f * sfxVolume);
    }

    public void PlayBossRoarSound() => PlaySFX(bossRoarClip, 0.96f, Random.Range(0.88f, 1.06f));
    public void PlayBossTauntSound() => PlaySFX(bossTauntClip, 0.82f, Random.Range(0.84f, 1.14f));
    public void PlayBossStepSound() => PlaySFX(bossStepClip != null ? bossStepClip : impactClip, 0.96f, Random.Range(0.92f, 1.04f));
    public void PlayBossChargeSound() => PlaySFX(bossChargeClip, 0.76f, Random.Range(0.96f, 1.06f));

    // Project 3 SFX
    public void PlayGunShootSound() => PlaySFX(gunShootClip != null ? gunShootClip : dashClip, 0.82f, Random.Range(0.94f, 1.08f));
    public void PlayZombieGroanSound() => PlaySFX(zombieGroanClip != null ? zombieGroanClip : bossTauntClip, 0.85f, Random.Range(0.84f, 1.14f));
    public void PlayZombieHordeSound() => PlaySFX(zombieHordeClip != null ? zombieHordeClip : zombieGroanClip, 0.92f, Random.Range(0.86f, 1.10f));

    public void PlayZombiesComingVoice()
    {
        if (zombiesComingClip == null || isMuted) return;
        if (musicDuckRoutine != null) StopCoroutine(musicDuckRoutine);
        musicDuckRoutine = StartCoroutine(DuckMusicTemporarily(0.14f, 2.35f));
        voiceSource.pitch = 1.0f;
        voiceSource.volume = 1.0f;
        voiceSource.PlayOneShot(zombiesComingClip, 1.0f * sfxVolume);
    }
    public void PlayZombieDieSound() => PlaySFX(zombieDieClip != null ? zombieDieClip : impactClip, 0.86f, Random.Range(0.92f, 1.08f));
    public void PlayRiftWarpSound() => PlaySFX(riftWarpClip != null ? riftWarpClip : checkpointClip, 0.90f, 1.0f);
    public void PlayWindWhooshSound() => PlaySFX(windWhooshClip, 0.42f, Random.Range(0.92f, 1.08f));
    public void PlayFlightPulseSound() => PlaySFX(flightHumClip, 0.44f, Random.Range(0.96f, 1.06f));
    public void PlayMapUnlockSound() => PlaySFXUnblocked(mapUnlockClip != null ? mapUnlockClip : winClip, 0.95f, 1.0f);
    public void PlayUIClickSound() => PlaySFXUnblocked(collectClip, 0.55f, 1.15f);
    public void PlayUILockedSound() => PlaySFXUnblocked(impactClip != null ? impactClip : hurtClip, 0.68f, 0.80f);

    private IEnumerator DuckMusicTemporarily(float targetMult, float holdSeconds)
    {
        musicDuckMultiplier = targetMult;
        yield return new WaitForSecondsRealtime(holdSeconds);
        float elapsed = 0f;
        while (elapsed < 0.65f)
        {
            musicDuckMultiplier = Mathf.Lerp(targetMult, 1f, elapsed / 0.65f);
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
        musicDuckMultiplier = 1f;
        musicDuckRoutine = null;
    }

    private AudioSource NextSfxSource()
    {
        if (sfxPool == null || sfxPool.Length == 0) return sfxSource;
        AudioSource src = sfxPool[sfxPoolIndex];
        sfxPoolIndex = (sfxPoolIndex + 1) % sfxPool.Length;
        return src != null ? src : sfxSource;
    }

    private void PlaySFX(AudioClip clip, float volume = 1f, float pitch = 1f)
    {
        if (clip == null || isMuted) return;
        if (Time.unscaledTime < startupSilenceUntil) return;
        if (UIManager.Instance != null && UIManager.Instance.IsTitleScreenVisible) return;
        AudioSource src = NextSfxSource();
        src.pitch = pitch;
        src.PlayOneShot(clip, volume * sfxVolume);
    }

    private void PlaySFXUnblocked(AudioClip clip, float volume = 1f, float pitch = 1f)
    {
        if (clip == null || isMuted) return;
        AudioSource src = NextSfxSource();
        src.pitch = pitch;
        src.PlayOneShot(clip, volume * sfxVolume);
    }

    public void ToggleMute()
    {
        isMuted = !isMuted;
        SaveManager.IsMuted = isMuted;
        musicSource.mute = isMuted;
        sfxSource.mute = isMuted;
        if (sfxPool != null)
        {
            for (int i = 0; i < sfxPool.Length; i++)
            {
                if (sfxPool[i] != null) sfxPool[i].mute = isMuted;
            }
        }
        if (voiceSource != null) voiceSource.mute = isMuted;
    }

    public void SetMusicVolume(float volume)
    {
        musicVolume = Mathf.Clamp01(volume);
        SaveManager.MusicVolume = musicVolume;
        float baseMusicVol = isPeaceMusicActive ? 0.68f : 0.62f;
        if (musicSource != null)
        {
            musicSource.volume = baseMusicVol * musicVolume * musicDuckMultiplier * musicFadeMultiplier;
        }
    }

    public void SetSfxVolume(float volume)
    {
        sfxVolume = Mathf.Clamp01(volume);
        SaveManager.SfxVolume = sfxVolume;
    }

    public void SetVolume(float volume)
    {
        SetMusicVolume(volume);
        SetSfxVolume(volume);
    }
}
