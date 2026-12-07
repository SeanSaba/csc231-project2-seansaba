using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    public static bool SkipTitleOnNextLoad { get; set; } = false;

    [Header("Game State")]
    [SerializeField] private int levelIndex = 1;
    [SerializeField] private string levelDisplayName = "LEVEL 1: REACTOR CAVES";
    [SerializeField] private int totalCrystals = 20;
    [SerializeField] private int maxLives = 3;
    [SerializeField] private float autoRespawnDelay = 0.75f;
    [SerializeField] private Vector3 initialSpawnPoint = new Vector3(0f, 1.0f, 0f);

    private int collectedCrystals = 0;
    private bool hasOrangeGem = false;
    private int currentLives = 3;
    private float levelTimer = 0f;
    private bool isTimerRunning = false;
    private bool isPaused = false;
    private bool isGameOver = false;
    private bool isRespawning = false;
    private bool isLevelComplete = false;
    private Vector3 currentCheckpointPos;

    public int LevelIndex => levelIndex;
    public string LevelDisplayName => levelDisplayName;
    public bool IsGamePaused => isPaused;
    public bool IsGameOver => isGameOver || isRespawning;
    public bool IsLevelComplete => isLevelComplete;
    public int CollectedCrystals => collectedCrystals;
    public int TotalCrystals => totalCrystals;
    public bool HasOrangeGem => hasOrangeGem;
    public int MissingCrystalsCount => Mathf.Max(0, totalCrystals - collectedCrystals);
    public bool HasCollectedAllGems() => (collectedCrystals >= totalCrystals) && hasOrangeGem;
    public int CurrentLives => currentLives;
    public int MaxLives => maxLives;
    public float ElapsedTime => levelTimer;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        currentLives = maxLives;
        currentCheckpointPos = initialSpawnPoint;
    }

    private void Start()
    {
        isTimerRunning = true;
        totalCrystals = FindObjectsByType<Collectible>().Length;
        if (totalCrystals == 0) totalCrystals = 20;

        if (UIManager.Instance != null)
        {
            UIManager.Instance.UpdateCrystalUI(collectedCrystals, totalCrystals);
            UIManager.Instance.UpdateLivesUI(currentLives, maxLives);
        }
    }

    private void Update()
    {
        bool titleOpen = UIManager.Instance != null && UIManager.Instance.IsTitleScreenVisible;

        if (isTimerRunning && !titleOpen && !isPaused && !IsGameOver && !isLevelComplete)
        {
            levelTimer += Time.deltaTime;
            if (UIManager.Instance != null)
            {
                UIManager.Instance.UpdateTimerUI(levelTimer);
            }
        }

        if (!titleOpen)
        {
            if (UnityEngine.InputSystem.Keyboard.current != null)
            {
                if (UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame || UnityEngine.InputSystem.Keyboard.current.pKey.wasPressedThisFrame)
                {
                    TogglePause();
                }
            }
#if ENABLE_LEGACY_INPUT_MANAGER
            else if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
            {
                TogglePause();
            }
#endif
        }
    }

    public void AddCollectible(int amount = 1)
    {
        collectedCrystals += amount;
        if (UIManager.Instance != null)
        {
            UIManager.Instance.UpdateCrystalUI(collectedCrystals, totalCrystals);
        }
    }

    public void MarkOrangeGemCollected()
    {
        hasOrangeGem = true;
    }

    public void UpdateCheckpoint(Vector3 position)
    {
        currentCheckpointPos = position;
    }

    public void OnPlayerDied()
    {
        if (isRespawning || isGameOver || isLevelComplete) return;

        currentLives--;
        if (UIManager.Instance != null)
        {
            UIManager.Instance.UpdateLivesUI(Mathf.Max(0, currentLives), maxLives);
        }

        if (currentLives > 0)
        {
            StartCoroutine(AutoRespawnRoutine());
        }
        else
        {
            // Failed both lives (2 lives x 3 hearts each): automatically reset the entire level (NO checkpoint!)
            StartCoroutine(AutoResetLevelRoutine());
        }
    }

    private IEnumerator AutoResetLevelRoutine()
    {
        isGameOver = true;
        StopHitstopAndRestoreTimeScale();

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayPlayerDeathSound();
        }
        if (CameraController.Instance != null)
        {
            CameraController.Instance.ShakeSeismic(0.45f, 0.28f, 1.0f);
        }
        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowFinalDeathBanner("KIP HAS FALLEN", "ALL 3 LIVES LOST!");
        }

        // Play Kip's full 6-frame final defeat animation before presenting the Game Over screen!
        var player = GameObject.FindGameObjectWithTag("Player");
        var pc = (player != null) ? player.GetComponent<PlayerController>() : null;
        if (pc != null)
        {
            yield return StartCoroutine(pc.PlayFinalDeathAnimation());
        }
        else
        {
            yield return new WaitForSeconds(2.2f);
        }

        yield return new WaitForSeconds(0.25f);
        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowGameOverScreen();
        }
        else
        {
            RestartLevel();
        }
    }

    private IEnumerator AutoRespawnRoutine()
    {
        isRespawning = true;
        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowToastNotification($"RESPAWNING AT CHECKPOINT ({currentLives} LIVES LEFT)", 1.8f);
        }

        yield return new WaitForSeconds(autoRespawnDelay);

        isRespawning = false;
        RespawnPlayerAtCheckpoint();
    }

    public void RespawnPlayerAtCheckpoint()
    {
        isGameOver = false;
        isRespawning = false;
        if (currentLives <= 0)
        {
            currentLives = maxLives;
            if (UIManager.Instance != null)
            {
                UIManager.Instance.UpdateLivesUI(currentLives, maxLives);
            }
        }

        var player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            var health = player.GetComponent<PlayerHealth>();
            if (health != null)
            {
                health.Respawn(currentCheckpointPos);
            }
        }
        if (UIManager.Instance != null)
        {
            UIManager.Instance.HideGameOverScreen();
        }
    }

    public void CompleteLevel()
    {
        isLevelComplete = true;
        isTimerRunning = false;
        StopHitstopAndRestoreTimeScale();
        SaveManager.MarkLevelCompleted(levelIndex, levelTimer, collectedCrystals);
        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowWinScreen(levelTimer, collectedCrystals, totalCrystals);
        }
    }

    public void ReturnToWorldMap(bool skipTitle = true)
    {
        if (!skipTitle)
        {
            SaveManager.ShowGrandFinaleEndingOnMap = false;
            SaveManager.PendingUnlockAnimationFromLevel = 0;
            SaveManager.PendingUnlockAnimationToLevel = 0;
        }
        SaveManager.SkipTitleOnMapReturn = skipTitle;
        StopHitstopAndRestoreTimeScale();
        SceneManager.LoadScene("WorldMap");
    }

    public void TogglePause()
    {
        if (IsGameOver || isLevelComplete) return;
        if (UIManager.Instance != null && UIManager.Instance.IsTitleScreenVisible) return;

        if (hitstopRoutine != null)
        {
            StopCoroutine(hitstopRoutine);
            hitstopRoutine = null;
        }
        isPaused = !isPaused;
        Time.timeScale = isPaused ? 0f : 1f;

        if (UIManager.Instance != null)
        {
            UIManager.Instance.SetPauseMenuVisible(isPaused);
        }
    }

    public void RestartLevel()
    {
        SaveManager.ShowGrandFinaleEndingOnMap = false;
        SaveManager.PendingUnlockAnimationFromLevel = 0;
        SaveManager.PendingUnlockAnimationToLevel = 0;
        SkipTitleOnNextLoad = true;
        StopHitstopAndRestoreTimeScale();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void ReturnToTitle()
    {
        ReturnToWorldMap(false);
    }

    public void QuitGame()
    {
#if UNITY_WEBGL
        ReturnToWorldMap(false);
#elif UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private Coroutine hitstopRoutine;

    private void StopHitstopAndRestoreTimeScale()
    {
        if (hitstopRoutine != null)
        {
            StopCoroutine(hitstopRoutine);
            hitstopRoutine = null;
        }
        if (!isPaused)
        {
            Time.timeScale = 1f;
        }
    }

    private void OnDestroy()
    {
        if (hitstopRoutine != null)
        {
            StopCoroutine(hitstopRoutine);
            hitstopRoutine = null;
        }
        if (Instance == this)
        {
            Time.timeScale = 1f;
            Instance = null;
        }
    }

    public void TriggerHitstop(float duration = 0.045f)
    {
        if (isPaused || IsGameOver || isLevelComplete) return;
        if (UIManager.Instance != null && UIManager.Instance.IsTitleScreenVisible) return;
        if (hitstopRoutine != null) StopCoroutine(hitstopRoutine);
        hitstopRoutine = StartCoroutine(HitstopRoutine(duration));
    }

    private IEnumerator HitstopRoutine(float duration)
    {
        Time.timeScale = 0.05f;
        yield return new WaitForSecondsRealtime(duration);
        if (!isPaused && (UIManager.Instance == null || !UIManager.Instance.IsTitleScreenVisible))
        {
            Time.timeScale = 1f;
        }
        hitstopRoutine = null;
    }
}
