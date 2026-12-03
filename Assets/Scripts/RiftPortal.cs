using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Dimensional Zombie Rift Portal (Level 2 & Level 3):
/// - ZERO zombies exist in the chamber before Kip enters!
/// - Entering an Entry Rift warps Kip into the sealed Zombie Rift Chamber, EQUIPS his Aether Blaster Gun,
///   starts a high-pressure 30-second countdown timer, and dynamically spawns Cavern Zombies from the BACK
///   of the chamber (3 gun hits each to kill)!
/// - If the 30-second timer runs out (or Kip dies), Kip loses 1 life, returns to his Checkpoint,
///   the chamber resets cleanly, and the Entry Rift Portal STAYS so he can retry!
/// - Once Kip eliminates all zombies and enters the unlocked Return Rift Portal, he returns to the main level
///   and the Entry Rift Portal is PERMANENTLY REMOVED from the game!
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class RiftPortal : MonoBehaviour
{
    private static readonly List<RiftPortal> ActiveReturnPortals = new List<RiftPortal>();

    [Header("Portal Routing")]
    [SerializeField] private bool isReturnPortal = false;
    [SerializeField] private Vector3 destinationPos;
    [SerializeField] private Vector2 chamberCameraMin = new Vector2(-10f, -30f);
    [SerializeField] private Vector2 chamberCameraMax = new Vector2(30f, -18f);
    [SerializeField] private RiftPortal linkedReturnPortal;
    [SerializeField] private RiftPortal linkedEntryPortal;
    [SerializeField] private SpriteRenderer portalRenderer;

    [Header("Dynamic Zombie Wave & 30s Pressure Timer (Return Portal)")]
    [SerializeField] private Sprite[] zombieFrames;
    [SerializeField] private int waveZombieCount = 5;
    [SerializeField] private int waveZombieHp = 3;
    [SerializeField] private float waveZombieSpeed = 3.0f;
    [SerializeField] private float challengeTimeLimit = 30.0f;
    [SerializeField] private float chamberMinX = -15f;
    [SerializeField] private float chamberMaxX = 15f;
    [SerializeField] private float chamberFloorY = -26f;
    [SerializeField] private Vector3[] highFloorSpawns; // (x, topY, halfWidth) for higher-floor zombies!

    private readonly List<ZombieEnemy> spawnedZombies = new List<ZombieEnemy>();
    private bool isChallengeActive;
    private bool isReturnUnlocked;
    private bool isCompleted;
    private int killsInCurrentWave;
    private float timeRemaining;
    private int lastWarningSecond = -1;
    private float toastCooldown;
    private float reenterCooldown;
    private Coroutine spawnWaveRoutine;
    private GameObject activePlayerObj;

    public bool IsReturnUnlocked => isReturnUnlocked;
    public bool IsCompleted => isCompleted;

    public static void AbortAllActiveChallenges()
    {
        for (int i = ActiveReturnPortals.Count - 1; i >= 0; i--)
        {
            if (ActiveReturnPortals[i] != null)
            {
                ActiveReturnPortals[i].AbortAndResetChallenge();
            }
        }
        if (UIManager.Instance != null)
        {
            UIManager.Instance.UpdateRiftTimerUI(false, 0f, 0);
        }
    }

    private void Awake()
    {
        if (portalRenderer == null) portalRenderer = GetComponent<SpriteRenderer>();
        if (isReturnPortal)
        {
            if (!ActiveReturnPortals.Contains(this)) ActiveReturnPortals.Add(this);
            if (portalRenderer != null)
            {
                portalRenderer.color = new Color(0.45f, 0.25f, 0.50f, 0.55f); // Dim locked return rift until all zombies die!
            }
        }
    }

    private void OnDestroy()
    {
        ActiveReturnPortals.Remove(this);
    }

    private void Update()
    {
        if (toastCooldown > 0f) toastCooldown -= Time.deltaTime;
        if (reenterCooldown > 0f) reenterCooldown -= Time.deltaTime;

        if (!isReturnPortal || !isChallengeActive) return;
        if (GameManager.Instance != null && (GameManager.Instance.IsGamePaused || GameManager.Instance.IsGameOver)) return;

        // Tick the high-pressure 30-second countdown timer while zombies are alive!
        timeRemaining -= Time.deltaTime;
        int remainingZombies = Mathf.Max(0, waveZombieCount - killsInCurrentWave);

        if (UIManager.Instance != null)
        {
            UIManager.Instance.UpdateRiftTimerUI(true, Mathf.Max(0f, timeRemaining), remainingZombies);
        }

        // Urgent warning audio ticks during the final 10 seconds!
        int wholeSec = Mathf.CeilToInt(timeRemaining);
        if (wholeSec <= 10 && wholeSec > 0 && wholeSec != lastWarningSecond)
        {
            lastWarningSecond = wholeSec;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUILockedSound();
        }

        if (timeRemaining <= 0f)
        {
            HandleChallengeTimeout();
        }
    }

    public void BeginRiftChallenge(GameObject playerObj)
    {
        if (!isReturnPortal || isCompleted) return;

        // Clean any leftover state first
        AbortAndResetChallenge();

        activePlayerObj = playerObj;
        isChallengeActive = true;
        isReturnUnlocked = false;
        killsInCurrentWave = 0;
        timeRemaining = challengeTimeLimit;
        lastWarningSecond = -1;

        if (portalRenderer != null)
        {
            portalRenderer.color = new Color(0.45f, 0.25f, 0.50f, 0.55f);
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayZombiesComingVoice();
        }

        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowZombieRiftIntroBanner("ZOMBIES ARE COMING", $"SURVIVE {challengeTimeLimit:0}s — CLEAR ALL {waveZombieCount} ZOMBIES!");
            UIManager.Instance.UpdateRiftTimerUI(true, timeRemaining, waveZombieCount);
        }

        spawnWaveRoutine = StartCoroutine(SpawnZombiesFromBackRoutine());
    }

    private IEnumerator SpawnZombiesFromBackRoutine()
    {
        // Spawn zombies dynamically from the BACK on ground floor AND on higher floors so the whole arena comes alive!
        float spawnBackX = chamberMaxX - 1.4f;
        yield return new WaitForSeconds(0.20f);

        int highFloorIdx = 0;
        for (int i = 0; i < waveZombieCount; i++)
        {
            if (!isChallengeActive) yield break;

            // Alternate between aggressive Ground-Floor back-spawners (following Kip all the way to the far right!)
            // and Higher-Floor ambush zombies on the elevated catwalk tiers!
            bool spawnOnHighFloor = (highFloorSpawns != null && highFloorSpawns.Length > 0) && (i % 2 == 1);
            if (spawnOnHighFloor)
            {
                Vector3 hf = highFloorSpawns[highFloorIdx % highFloorSpawns.Length];
                highFloorIdx++;
                float minX = hf.x - Mathf.Max(1.6f, hf.z - 0.55f);
                float maxX = hf.x + Mathf.Max(1.6f, hf.z - 0.55f);
                // Spawn on the far-right back edge of that higher floor!
                SpawnChamberZombie(i, maxX - 0.3f, hf.y, minX, maxX);
            }
            else
            {
                // Full chamber width bounds [chamberMinX+0.55 .. chamberMaxX-0.55] so zombies follow Kip ALL THE WAY to the far right!
                SpawnChamberZombie(i, spawnBackX, chamberFloorY, chamberMinX + 0.55f, chamberMaxX - 0.55f);
            }

            yield return new WaitForSeconds(0.68f);
        }

        spawnWaveRoutine = null;
    }

    private void SpawnChamberZombie(int index, float spawnX, float floorTopY, float patrolMin, float patrolMax)
    {
        GameObject zObj = new GameObject($"RiftZombie_Wave_{index + 1}");
        zObj.transform.SetParent(transform.parent);
        // Boots planted solidly flush on floorTopY!
        zObj.transform.position = new Vector3(spawnX, floorTopY + 0.90f, 0f);
        zObj.transform.localScale = new Vector3(0.86f, 0.86f, 1f);

        SpriteRenderer zSr = zObj.AddComponent<SpriteRenderer>();
        if (zombieFrames != null && zombieFrames.Length > 0)
        {
            zSr.sprite = zombieFrames[0];
            SpriteFrameAnimator anim = zObj.AddComponent<SpriteFrameAnimator>();
            anim.Configure(zSr, zombieFrames, 8.2f);
        }
        zSr.sortingOrder = 6;

        BoxCollider2D zCol = zObj.AddComponent<BoxCollider2D>();
        zCol.isTrigger = true;
        zCol.size = new Vector2(1.22f, 1.95f);

        ZombieEnemy ze = zObj.AddComponent<ZombieEnemy>();
        float spd = waveZombieSpeed + (index % 3) * 0.28f;
        ze.Configure(patrolMin, patrolMax, Mathf.Max(3, waveZombieHp), spd, null, this);
        spawnedZombies.Add(ze);

        if (ParticleFXManager.Instance != null) ParticleFXManager.Instance.PlayPortalOpenBurst(zObj.transform.position);
        if (AudioManager.Instance != null)
        {
            if (index % 2 == 0) AudioManager.Instance.PlayZombieHordeSound();
            else AudioManager.Instance.PlayZombieGroanSound();
        }
    }

    public void RegisterChamberZombie(ZombieEnemy z)
    {
        if (z != null && !spawnedZombies.Contains(z))
        {
            spawnedZombies.Add(z);
        }
    }

    public void NotifyZombieKilled()
    {
        if (!isReturnPortal || !isChallengeActive) return;

        killsInCurrentWave++;
        int remaining = Mathf.Max(0, waveZombieCount - killsInCurrentWave);

        if (remaining <= 0 && !isReturnUnlocked)
        {
            isChallengeActive = false;
            isReturnUnlocked = true;
            if (spawnWaveRoutine != null) { StopCoroutine(spawnWaveRoutine); spawnWaveRoutine = null; }

            if (portalRenderer != null) portalRenderer.color = new Color(0.30f, 1f, 0.90f, 1f);
            if (ParticleFXManager.Instance != null) ParticleFXManager.Instance.PlayPortalOpenBurst(transform.position);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayMapUnlockSound();
            if (UIManager.Instance != null)
            {
                UIManager.Instance.UpdateRiftTimerUI(false, 0f, 0);
                UIManager.Instance.ShowToastNotification("ALL ZOMBIES SLAIN! ENTER THE GLOWING RETURN PORTAL!", 3.2f);
            }
        }
        else if (UIManager.Instance != null)
        {
            UIManager.Instance.UpdateRiftTimerUI(true, Mathf.Max(0f, timeRemaining), remaining);
            UIManager.Instance.ShowToastNotification($"ZOMBIE SLAIN! {remaining} LEFT — {timeRemaining:0.0}s REMAINING!", 1.5f);
        }
    }

    private void HandleChallengeTimeout()
    {
        AbortAndResetChallenge();

        if (UIManager.Instance != null)
        {
            UIManager.Instance.UpdateRiftTimerUI(false, 0f, 0);
            UIManager.Instance.ShowToastNotification("TIME'S UP! YOU LOST A LIFE — BACK TO CHECKPOINT!", 3.0f);
        }

        GameObject pObj = activePlayerObj != null ? activePlayerObj : GameObject.FindGameObjectWithTag("Player");
        if (pObj != null)
        {
            PlayerHealth ph = pObj.GetComponent<PlayerHealth>();
            if (ph != null)
            {
                ph.InstantKill(); // Deducts 1 life and returns Kip to his Checkpoint (or Game Over if 0 lives)!
            }
        }
    }

    public void AbortAndResetChallenge()
    {
        isChallengeActive = false;
        isReturnUnlocked = false;
        killsInCurrentWave = 0;
        lastWarningSecond = -1;

        if (spawnWaveRoutine != null)
        {
            StopCoroutine(spawnWaveRoutine);
            spawnWaveRoutine = null;
        }

        for (int i = spawnedZombies.Count - 1; i >= 0; i--)
        {
            if (spawnedZombies[i] != null)
            {
                Destroy(spawnedZombies[i].gameObject);
            }
        }
        spawnedZombies.Clear();

        if (portalRenderer != null)
        {
            portalRenderer.color = new Color(0.45f, 0.25f, 0.50f, 0.55f);
        }
    }

    private void OnTriggerEnter2D(Collider2D col) => TryWarp(col);
    private void OnTriggerStay2D(Collider2D col) => TryWarp(col);

    private void TryWarp(Collider2D col)
    {
        if (reenterCooldown > 0f) return;
        if (!col.CompareTag("Player")) return;

        PlayerController pc = col.GetComponent<PlayerController>();
        Rigidbody2D rb = col.GetComponent<Rigidbody2D>();
        if (pc == null) return;

        if (!isReturnPortal)
        {
            if (isCompleted || (linkedReturnPortal != null && linkedReturnPortal.IsCompleted)) return;
            reenterCooldown = 1.4f;

            // Warp Kip into the Zombie Rift Chamber, EQUIP Blaster, and spawn zombies from the back!
            col.transform.position = destinationPos;
            if (rb != null) rb.linearVelocity = Vector2.zero;
            pc.EquipBlaster(true);

            if (CameraController.Instance != null)
            {
                CameraController.Instance.SetTemporaryBounds(chamberCameraMin, chamberCameraMax, destinationPos);
                CameraController.Instance.Shake(0.32f, 0.22f);
            }
            if (AudioManager.Instance != null) AudioManager.Instance.PlayRiftWarpSound();
            if (ParticleFXManager.Instance != null) ParticleFXManager.Instance.PlayPortalOpenBurst(destinationPos);

            if (linkedReturnPortal != null)
            {
                linkedReturnPortal.BeginRiftChallenge(col.gameObject);
            }
        }
        else
        {
            if (!isReturnUnlocked)
            {
                if (toastCooldown <= 0f)
                {
                    toastCooldown = 1.8f;
                    int rem = Mathf.Max(1, waveZombieCount - killsInCurrentWave);
                    if (UIManager.Instance != null)
                    {
                        UIManager.Instance.ShowToastNotification($"PORTAL SEALED! KILL {rem} MORE ZOMBIE(S) WITH [F / CLICK]!", 2.0f);
                    }
                    if (AudioManager.Instance != null) AudioManager.Instance.PlayImpactSound();
                }
                return;
            }

            // CHALLENGE COMPLETED! Return Kip to the main level & REMOVE the Entry Rift Portal from the game!
            reenterCooldown = 1.5f;
            isCompleted = true;
            isChallengeActive = false;

            col.transform.position = destinationPos;
            if (rb != null) rb.linearVelocity = Vector2.zero;
            pc.EquipBlaster(false);

            if (CameraController.Instance != null)
            {
                CameraController.Instance.RestoreDefaultBounds(destinationPos);
                CameraController.Instance.Shake(0.28f, 0.20f);
            }
            if (AudioManager.Instance != null) AudioManager.Instance.PlayRiftWarpSound();
            if (ParticleFXManager.Instance != null) ParticleFXManager.Instance.PlayPortalOpenBurst(destinationPos);

            // Permanently remove the Entry Rift Portal ONLY now that the player finished the challenge!
            if (linkedEntryPortal != null)
            {
                if (ParticleFXManager.Instance != null)
                {
                    ParticleFXManager.Instance.PlayPortalOpenBurst(linkedEntryPortal.transform.position);
                }
                Destroy(linkedEntryPortal.gameObject);
            }

            if (UIManager.Instance != null)
            {
                UIManager.Instance.UpdateRiftTimerUI(false, 0f, 0);
                UIManager.Instance.ShowToastNotification("RIFT CHALLENGE CONQUERED! PORTAL SEALED & REMOVED!", 2.8f);
            }
        }
    }
}
