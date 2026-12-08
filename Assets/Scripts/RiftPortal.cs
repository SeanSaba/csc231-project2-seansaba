using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Dimensional Rift Arena Portal (Level 2 & Level 3):
/// - ZERO enemies exist in the chamber before Kip enters!
/// - Entering an Entry Rift warps Kip into the 3-tiered Rift Arena, EQUIPS Kip's Aether Blaster Gun,
///   plays "ZOMBIES ARE COMING!" voice + banner, starts a high-pressure 30-second countdown timer,
///   and dynamically spawns a MIXED ELITE HORDE across ALL 3 FLOORS (Ground + Mid-Tier + Upper-Tier):
///     * Cavern Zombies (3 hits, chasing all the way to the far right!)
///     * Void Spitters (3 hits, perched on Upper-Tier high floors spitting arcing acid orbs!)
///     * Rift Juggernauts (5 hits / Dash armor-break, heavy armored charger on the ground floor!)
///     * Abyssal Wraiths (2 hits, spectral phantom swoop-diving across all 3 tiers!)
///     * Volcanic Magma Imps (3 hits, leaping fire gremlins in Level 3!)
/// - Conquering the Rift unlocks the Return Portal, heals Kip +1 Heart, and PERMANENTLY REMOVES
///   the Entry Rift Portal ONLY upon completing the challenge!
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class RiftPortal : MonoBehaviour
{
    private static readonly List<RiftPortal> ActiveReturnPortals = new List<RiftPortal>();

    [Header("Portal Routing")]
    [SerializeField] private bool isReturnPortal = false;
    [SerializeField] private Vector3 destinationPos;
    [SerializeField] private Vector2 chamberCameraMin = new Vector2(-10f, -22f);
    [SerializeField] private Vector2 chamberCameraMax = new Vector2(30f, -19.5f);
    [SerializeField] private RiftPortal linkedReturnPortal;
    [SerializeField] private RiftPortal linkedEntryPortal;
    [SerializeField] private SpriteRenderer portalRenderer;

    [Header("Dynamic Multi-Archetype Horde & 30s Pressure Timer (Return Portal)")]
    [SerializeField] private Sprite[] zombieFrames;
    [SerializeField] private Sprite[] spitterFrames;
    [SerializeField] private Sprite[] juggernautFrames;
    [SerializeField] private Sprite[] wraithFrames;
    [SerializeField] private Sprite[] magmaImpFrames;
    [SerializeField] private bool isVolcanicLevel = false;
    [SerializeField] private int waveZombieCount = 6;
    [SerializeField] private int waveZombieHp = 3;
    [SerializeField] private float waveZombieSpeed = 3.1f;
    [SerializeField] private float challengeTimeLimit = 30.0f;
    [SerializeField] private float chamberMinX = -15f;
    [SerializeField] private float chamberMaxX = 15f;
    [SerializeField] private float chamberFloorY = -26f;
    [SerializeField] private Vector3[] highFloorSpawns; // [0..2]=MidLeft/Center/Right, [3..4]=UpperLeft/Right

    private readonly List<GameObject> spawnedEnemies = new List<GameObject>();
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
    public bool IsChallengeActive => isChallengeActive;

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
        var pObj = GameObject.FindGameObjectWithTag("Player");
        if (pObj != null)
        {
            var pc = pObj.GetComponent<PlayerController>();
            if (pc != null) pc.EquipBlaster(false);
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
                portalRenderer.color = new Color(0.45f, 0.25f, 0.50f, 0.55f);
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

        timeRemaining -= Time.deltaTime;
        int remaining = Mathf.Max(0, waveZombieCount - killsInCurrentWave);

        if (UIManager.Instance != null)
        {
            UIManager.Instance.UpdateRiftTimerUI(true, Mathf.Max(0f, timeRemaining), remaining);
        }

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
            UIManager.Instance.ShowZombieRiftIntroBanner("ZOMBIES ARE COMING", $"SURVIVE {challengeTimeLimit:0}s — SLAY ALL {waveZombieCount} RIFT MONSTERS!");
            UIManager.Instance.UpdateRiftTimerUI(true, timeRemaining, waveZombieCount);
        }

        spawnWaveRoutine = StartCoroutine(SpawnMixedEliteHordeRoutine());
    }

    private IEnumerator SpawnMixedEliteHordeRoutine()
    {
        float spawnBackX = chamberMaxX - 1.3f;
        yield return new WaitForSeconds(0.18f);

        // Guaranteed multi-tier distribution so Ground, Mid-Tier AND Upper-Tier floors ALL come alive!
        // Pattern:
        //  0: Ground Cavern Zombie (from back — chases Kip all the way to far right!)
        //  1: Upper-Right Void Spitter (spits acid from Upper-Tier high floor!)
        //  2: Ground Rift Juggernaut (5 HP armored shield-charger from back!)
        //  3: Aerial Abyssal Wraith (swoops across all 3 tiers!)
        //  4: Upper-Left Void Spitter (or Volcanic Magma Imp on Mid-Right in L3!)
        //  5: Ground Cavern Zombie / Volcanic Magma Imp (from back!)
        //  6+: Extra Wraith / Mid-Center Zombie!
        for (int i = 0; i < waveZombieCount; i++)
        {
            if (!isChallengeActive) yield break;

            if (i == 0)
            {
                SpawnGroundZombie(i, spawnBackX, chamberFloorY, chamberMinX + 0.55f, chamberMaxX - 0.55f);
            }
            else if (i == 1 && HasFloor(4) && spitterFrames != null && spitterFrames.Length > 0)
            {
                Vector3 f = highFloorSpawns[4]; // UpperRight high floor!
                SpawnVoidSpitter(i, f.x + f.z * 0.4f, f.y, f.x - f.z + 0.55f, f.x + f.z - 0.55f);
            }
            else if (i == 2 && juggernautFrames != null && juggernautFrames.Length > 0)
            {
                SpawnRiftJuggernaut(i, spawnBackX, chamberFloorY, chamberMinX + 0.7f, chamberMaxX - 0.7f);
            }
            else if (i == 3 && wraithFrames != null && wraithFrames.Length > 0)
            {
                SpawnAbyssalWraith(i, new Vector3(chamberMaxX - 3.5f, chamberFloorY + 7.2f, 0f));
            }
            else if (i == 4 && HasFloor(3))
            {
                Vector3 f = highFloorSpawns[3]; // UpperLeft high floor!
                if (spitterFrames != null && spitterFrames.Length > 0)
                    SpawnVoidSpitter(i, f.x, f.y, f.x - f.z + 0.55f, f.x + f.z - 0.55f);
                else
                    SpawnGroundZombie(i, f.x, f.y, f.x - f.z + 0.55f, f.x + f.z - 0.55f);
            }
            else if (i == 5 && isVolcanicLevel && magmaImpFrames != null && magmaImpFrames.Length > 0)
            {
                SpawnMagmaImp(i, spawnBackX, chamberFloorY, chamberMinX + 0.65f, chamberMaxX - 0.65f);
            }
            else if (i == 6 && HasFloor(1))
            {
                Vector3 f = highFloorSpawns[1]; // MidCenter elevated floor!
                if (isVolcanicLevel && magmaImpFrames != null && magmaImpFrames.Length > 0)
                    SpawnMagmaImp(i, f.x, f.y, f.x - f.z + 0.55f, f.x + f.z - 0.55f);
                else
                    SpawnGroundZombie(i, f.x, f.y, f.x - f.z + 0.55f, f.x + f.z - 0.55f);
            }
            else
            {
                SpawnGroundZombie(i, spawnBackX, chamberFloorY, chamberMinX + 0.55f, chamberMaxX - 0.55f);
            }

            yield return new WaitForSeconds(0.65f);
        }

        spawnWaveRoutine = null;
    }

    private bool HasFloor(int idx) => highFloorSpawns != null && idx >= 0 && idx < highFloorSpawns.Length;

    private void SpawnGroundZombie(int index, float spawnX, float floorTopY, float patrolMin, float patrolMax)
    {
        GameObject zObj = new GameObject($"RiftZombie_{index + 1}");
        zObj.transform.SetParent(transform.parent);
        zObj.transform.position = new Vector3(spawnX, floorTopY + 0.99f, 0f);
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
        ze.Configure(patrolMin, patrolMax, Mathf.Max(3, waveZombieHp), waveZombieSpeed + (index % 2) * 0.30f, null, this);
        spawnedEnemies.Add(zObj);
        PlaySpawnFX(zObj.transform.position, index % 2 == 0);
    }

    private void SpawnVoidSpitter(int index, float spawnX, float floorTopY, float patrolMin, float patrolMax)
    {
        GameObject obj = new GameObject($"RiftVoidSpitter_{index + 1}");
        obj.transform.SetParent(transform.parent);
        obj.transform.position = new Vector3(spawnX, floorTopY + 0.96f, 0f);
        obj.transform.localScale = new Vector3(0.82f, 0.82f, 1f);

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = spitterFrames[0];
        sr.sortingOrder = 6;

        BoxCollider2D col = obj.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(1.45f, 1.75f);

        VoidSpitterEnemy sp = obj.AddComponent<VoidSpitterEnemy>();
        sp.Configure(patrolMin, patrolMax, 3, 1.85f, spitterFrames, this);
        spawnedEnemies.Add(obj);
        PlaySpawnFX(obj.transform.position, false);
    }

    private void SpawnRiftJuggernaut(int index, float spawnX, float floorTopY, float patrolMin, float patrolMax)
    {
        GameObject obj = new GameObject($"RiftJuggernaut_{index + 1}");
        obj.transform.SetParent(transform.parent);
        obj.transform.position = new Vector3(spawnX, floorTopY + 1.18f, 0f);
        obj.transform.localScale = new Vector3(0.98f, 0.98f, 1f);

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = juggernautFrames[0];
        sr.sortingOrder = 6;

        BoxCollider2D col = obj.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(1.55f, 2.15f);

        RiftJuggernautEnemy jg = obj.AddComponent<RiftJuggernautEnemy>();
        jg.Configure(patrolMin, patrolMax, 5, 2.15f, juggernautFrames, this);
        spawnedEnemies.Add(obj);
        PlaySpawnFX(obj.transform.position, true);
    }

    private void SpawnAbyssalWraith(int index, Vector3 spawnPos)
    {
        GameObject obj = new GameObject($"RiftAbyssalWraith_{index + 1}");
        obj.transform.SetParent(transform.parent);
        obj.transform.position = spawnPos;
        obj.transform.localScale = new Vector3(0.84f, 0.84f, 1f);

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = wraithFrames[0];
        sr.sortingOrder = 7;

        CircleCollider2D col = obj.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.82f;

        AbyssalWraithEnemy wr = obj.AddComponent<AbyssalWraithEnemy>();
        wr.Configure(new Vector2(chamberMinX + 1.2f, chamberFloorY + 1.4f),
                     new Vector2(chamberMaxX - 1.2f, chamberFloorY + 9.8f),
                     2, 2.85f, wraithFrames, this);
        spawnedEnemies.Add(obj);
        PlaySpawnFX(spawnPos, true);
    }

    private void SpawnMagmaImp(int index, float spawnX, float floorTopY, float patrolMin, float patrolMax)
    {
        GameObject obj = new GameObject($"RiftMagmaImp_{index + 1}");
        obj.transform.SetParent(transform.parent);
        obj.transform.position = new Vector3(spawnX, floorTopY + 0.88f, 0f);
        obj.transform.localScale = new Vector3(0.78f, 0.78f, 1f);

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = magmaImpFrames[0];
        sr.sortingOrder = 6;

        BoxCollider2D col = obj.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(1.30f, 1.65f);

        MagmaImpEnemy imp = obj.AddComponent<MagmaImpEnemy>();
        imp.Configure(patrolMin, patrolMax, floorTopY, 3, 3.6f, magmaImpFrames, this);
        spawnedEnemies.Add(obj);
        PlaySpawnFX(obj.transform.position, false);
    }

    private void PlaySpawnFX(Vector3 pos, bool hordeSnarl)
    {
        if (ParticleFXManager.Instance != null) ParticleFXManager.Instance.PlayPortalOpenBurst(pos);
        if (AudioManager.Instance != null)
        {
            if (hordeSnarl) AudioManager.Instance.PlayZombieHordeSound();
            else AudioManager.Instance.PlayZombieGroanSound();
        }
    }

    public void RegisterChamberZombie(ZombieEnemy z) { if (z != null && !spawnedEnemies.Contains(z.gameObject)) spawnedEnemies.Add(z.gameObject); }
    public void RegisterChamberEnemy(Component c) { if (c != null && !spawnedEnemies.Contains(c.gameObject)) spawnedEnemies.Add(c.gameObject); }

    public void NotifyZombieKilled() => NotifyEnemyKilled();

    public void NotifyEnemyKilled()
    {
        if (!isReturnPortal || !isChallengeActive) return;

        killsInCurrentWave++;
        int remaining = Mathf.Max(0, waveZombieCount - killsInCurrentWave);

        if (remaining <= 0 && !isReturnUnlocked)
        {
            isChallengeActive = false;
            isReturnUnlocked = true;
            if (spawnWaveRoutine != null) { StopCoroutine(spawnWaveRoutine); spawnWaveRoutine = null; }

            // Clear any in-flight chamber projectiles so Kip cannot be unfairly hit after clearing the Rift!
            EnemyProjectile[] orbs = FindObjectsByType<EnemyProjectile>(FindObjectsSortMode.None);
            for (int o = 0; o < orbs.Length; o++)
            {
                if (orbs[o] != null && orbs[o].transform.position.y < -12f)
                {
                    Destroy(orbs[o].gameObject);
                }
            }

            if (portalRenderer != null) portalRenderer.color = new Color(0.30f, 1f, 0.90f, 1f);
            if (ParticleFXManager.Instance != null) ParticleFXManager.Instance.PlayPortalOpenBurst(transform.position);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayMapUnlockSound();

            // Reward Kip upon clearing the Rift Arena (+1 Heart, OR +1 Temporary Diamond Heart even if already at max hearts!)
            bool earnedDiamondHeart = false;
            GameObject pObj = activePlayerObj != null ? activePlayerObj : GameObject.FindGameObjectWithTag("Player");
            if (pObj != null)
            {
                PlayerHealth ph = pObj.GetComponent<PlayerHealth>();
                if (ph != null) earnedDiamondHeart = ph.GrantRiftRewardHeart();
            }

            if (UIManager.Instance != null)
            {
                UIManager.Instance.UpdateRiftTimerUI(false, 0f, 0);
                string rewardMsg = earnedDiamondHeart
                    ? "RIFT CLEARED (+1 TEMPORARY DIAMOND HEART)! ENTER THE GLOWING RETURN PORTAL!"
                    : "RIFT CLEARED (+1 HEART RESTORED)! ENTER THE GLOWING RETURN PORTAL!";
                UIManager.Instance.ShowToastNotification(rewardMsg, 3.4f);
            }
        }
        else if (UIManager.Instance != null)
        {
            UIManager.Instance.UpdateRiftTimerUI(true, Mathf.Max(0f, timeRemaining), remaining);
            UIManager.Instance.ShowToastNotification($"RIFT MONSTER SLAIN! {remaining} LEFT — {timeRemaining:0.0}s!", 1.4f);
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
            if (ph != null) ph.InstantKill();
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

        for (int i = spawnedEnemies.Count - 1; i >= 0; i--)
        {
            if (spawnedEnemies[i] != null) Destroy(spawnedEnemies[i]);
        }
        spawnedEnemies.Clear();

        // Also clear any stray enemy plasma orbs in the chamber
        EnemyProjectile[] orbs = FindObjectsByType<EnemyProjectile>(FindObjectsSortMode.None);
        for (int i = 0; i < orbs.Length; i++)
        {
            if (orbs[i] != null && orbs[i].transform.position.y < -12f) Destroy(orbs[i].gameObject);
        }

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
        if (GameManager.Instance != null && (GameManager.Instance.IsGameOver || GameManager.Instance.IsGamePaused)) return;
        if (!col.CompareTag("Player")) return;

        PlayerController pc = col.GetComponent<PlayerController>();
        Rigidbody2D rb = col.GetComponent<Rigidbody2D>();
        if (pc == null) return;

        if (!isReturnPortal)
        {
            if (isCompleted || (linkedReturnPortal != null && linkedReturnPortal.IsCompleted)) return;
            reenterCooldown = 1.4f;

            // Cancel any mid-air dash velocity cleanly before warping!
            pc.CancelDash();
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
                        UIManager.Instance.ShowToastNotification($"PORTAL SEALED! KILL {rem} MORE MONSTER(S) [CLICK / F]!", 2.0f);
                    }
                    if (AudioManager.Instance != null) AudioManager.Instance.PlayImpactSound();
                }
                return;
            }

            reenterCooldown = 1.5f;
            isCompleted = true;
            isChallengeActive = false;

            pc.CancelDash();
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

            // Permanently remove the Entry Rift Portal ONLY after finishing the challenge!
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
