using UnityEngine;

/// <summary>
/// Two-stage Boss Arena One-Way Barrier used across ALL 3 levels (Level 1, Level 2, Level 3):
/// 1) Pre-Checkpoint Lock Barrier (left edge of the Final Checkpoint Sanctuary):
///    Activates the instant Kip steps onto the Final Boss Ground so Kip can only retreat
///    as far back as the Final Checkpoint — never back into the earlier level's traps/enemies.
/// 2) Boss Victory Arena Barrier (left edge of the Final Boss Ground):
///    Activates the instant Kip defeats the Final Boss (or the moment he steps onto the Boss Ground
///    if he finished the boss from across the gap) so Kip cannot return to the Checkpoint Ground —
///    his ONLY remaining option is to enter the unlocked Goal Portal!
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class BossBarrierWall : MonoBehaviour
{
    [Header("Mode & Trigger")]
    [SerializeField] private bool isPreCheckpointBarrier = true;
    [SerializeField] private float autoLockWhenPlayerReachesX = 99999f;
    [SerializeField] private string blockedToastMessage = "PATH SEALED! YOU CAN ONLY RETREAT TO THE FINAL CHECKPOINT!";

    [Header("Visuals")]
    [SerializeField] private GameObject visualRoot;
    [SerializeField] private SpriteRenderer beamRenderer;
    [SerializeField] private Color baseBeamColor = new Color(0.24f, 0.96f, 1f, 0.44f);

    private BoxCollider2D solidCol;
    private Transform playerTransform;
    private bool isLocked;
    private bool isArmedOneWay;
    private float armedRequiredPlayerX;
    private float toastCooldown;
    private float pulseTime;

    public bool IsLocked => isLocked;

    public static void HandlePlayerRespawn(Vector3 respawnPos)
    {
        var all = FindObjectsByType<BossBarrierWall>(FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null)
            {
                all[i].OnPlayerRespawned(respawnPos);
            }
        }
    }

    private void Awake()
    {
        solidCol = GetComponent<BoxCollider2D>();
        solidCol.isTrigger = false;
        SetLockedState(false, false);
    }

    private void Update()
    {
        if (toastCooldown > 0f) toastCooldown -= Time.deltaTime;
        if (GameManager.Instance != null && GameManager.Instance.IsGamePaused) return;

        if (playerTransform == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerTransform = p.transform;
        }

        if (!isLocked && playerTransform != null)
        {
            float px = playerTransform.position.x;

            // Stage 1: Auto-lock behind the Final Checkpoint the instant Kip reaches the Final Boss Ground!
            if (isPreCheckpointBarrier && px >= autoLockWhenPlayerReachesX)
            {
                SetLockedState(true, true);
            }
            // Stage 2: Armed after Boss Defeat — snap shut immediately once Kip is safely on the Boss Ground!
            else if (isArmedOneWay && px >= armedRequiredPlayerX)
            {
                isArmedOneWay = false;
                SetLockedState(true, true);
            }
        }

        if (isLocked && beamRenderer != null)
        {
            pulseTime += Time.deltaTime;
            float p = 0.5f + 0.5f * Mathf.Sin(pulseTime * 4.4f);
            Color c = baseBeamColor;
            c.a = Mathf.Lerp(baseBeamColor.a * 0.65f, Mathf.Min(0.88f, baseBeamColor.a * 1.48f), p);
            beamRenderer.color = c;
        }
    }

    /// <summary>
    /// Called by FinalBoss the instant the boss is defeated!
    /// Locks immediately if Kip is already on the Boss Ground, or arms one-way so it snaps shut
    /// the moment Kip crosses onto the Boss Ground (guaranteeing ZERO softlocks).
    /// </summary>
    public void ActivateOnBossDefeated()
    {
        float safeRightX = transform.position.x + 0.52f;
        if (playerTransform == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerTransform = p.transform;
        }

        if (playerTransform == null || playerTransform.position.x >= safeRightX)
        {
            isArmedOneWay = false;
            SetLockedState(true, true);
        }
        else
        {
            armedRequiredPlayerX = safeRightX;
            isArmedOneWay = true;
        }
    }

    private void OnPlayerRespawned(Vector3 respawnPos)
    {
        // Safeguard: If Kip had not reached the final checkpoint yet and respawned left of this pre-checkpoint wall,
        // reopen until he reaches the boss ground again so he can never be softlocked outside!
        if (isPreCheckpointBarrier && isLocked && respawnPos.x < transform.position.x + 0.35f)
        {
            SetLockedState(false, false);
        }
    }

    private void SetLockedState(bool locked, bool playFX)
    {
        isLocked = locked;
        if (solidCol != null) solidCol.enabled = locked;
        if (visualRoot != null) visualRoot.SetActive(locked);

        if (locked && playFX)
        {
            if (ParticleFXManager.Instance != null)
            {
                ParticleFXManager.Instance.PlayPortalOpenBurst(new Vector3(transform.position.x, transform.position.y - 8.5f, 0f));
            }
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayImpactSound();
            }
        }
    }

    private void OnCollisionEnter2D(Collision2D collision) => NotifyBlocked(collision);
    private void OnCollisionStay2D(Collision2D collision) => NotifyBlocked(collision);

    private void NotifyBlocked(Collision2D collision)
    {
        if (!isLocked || toastCooldown > 0f) return;
        if (!collision.collider.CompareTag("Player")) return;

        toastCooldown = 2.0f;
        if (AudioManager.Instance != null) AudioManager.Instance.PlayImpactSound();
        if (UIManager.Instance != null && !string.IsNullOrEmpty(blockedToastMessage))
        {
            UIManager.Instance.ShowToastNotification(blockedToastMessage, 2.2f);
        }
    }
}
