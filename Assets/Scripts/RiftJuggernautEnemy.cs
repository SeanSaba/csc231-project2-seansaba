using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// NEW ENEMY ARCHETYPE #2: RIFT JUGGERNAUT (Armored Shield-Knight Charger)
/// Heavy 5-HP armored brute that stomps aggressively toward Kip, telegraphs with a blazing crimson core
/// (Frame 2), and launches a high-speed Shield-Bash Charge across the ground!
/// Takes 5 Blaster shots OR Air Dash breaks its armor for 3 heavy damage + crisp hitstop!
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class RiftJuggernautEnemy : MonoBehaviour
{
    [SerializeField] private int maxHealth = 5;
    [SerializeField] private float walkSpeed = 2.1f;
    [SerializeField] private float chargeSpeed = 7.8f;
    [SerializeField] private float patrolMinX = -8f;
    [SerializeField] private float patrolMaxX = 8f;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite[] frames; // 0:Idle 1:Stride 2:ChargeWindup 3:SmashLunge
    [SerializeField] private RiftPortal linkedReturnPortal;

    private int currentHealth;
    private bool isDefeated;
    private bool isCharging;
    private int moveDir = -1;
    private float chargeCooldown = 2.2f;
    private float animTimer;
    private float dashHitCooldown;
    private float stompHitCooldown;
    private Transform playerTransform;
    private EnemyHealthBar hpBar;
    private Action onDefeatedCallback;

    public bool IsDefeated => isDefeated;

    public void Configure(float minX, float maxX, int hp, float speed, Sprite[] animFrames, RiftPortal returnPortal = null, Action onDefeated = null)
    {
        patrolMinX = minX;
        patrolMaxX = maxX;
        maxHealth = Mathf.Max(3, hp);
        currentHealth = maxHealth;
        walkSpeed = speed;
        if (animFrames != null && animFrames.Length > 0) frames = animFrames;
        if (returnPortal != null) linkedReturnPortal = returnPortal;
        onDefeatedCallback = onDefeated;
    }

    private void Awake()
    {
        currentHealth = maxHealth;
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    private void Start()
    {
        hpBar = EnemyHealthBar.AttachTo(transform, new Vector3(0f, 1.55f, 0f), 1.45f);
        if (currentHealth < maxHealth && hpBar != null) hpBar.SetHealth(currentHealth, maxHealth);
        if (linkedReturnPortal != null) linkedReturnPortal.RegisterChamberEnemy(this);
    }

    private void Update()
    {
        if (isDefeated) return;
        if (GameManager.Instance != null && (GameManager.Instance.IsGamePaused || GameManager.Instance.IsGameOver)) return;
        if (dashHitCooldown > 0f) dashHitCooldown -= Time.deltaTime;
        if (stompHitCooldown > 0f) stompHitCooldown -= Time.deltaTime;
        if (chargeCooldown > 0f) chargeCooldown -= Time.deltaTime;

        if (playerTransform == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerTransform = p.transform;
        }

        if (isCharging) return;

        if (playerTransform != null)
        {
            float px = playerTransform.position.x;
            float dx = px - transform.position.x;
            float dy = Mathf.Abs(playerTransform.position.y - transform.position.y);
            // Only chase Kip's direction when Kip is reachable within our patrol span so we NEVER get pinned at a platform edge!
            if (px >= patrolMinX - 0.4f && px <= patrolMaxX + 0.4f && dy <= 10f && Mathf.Abs(dx) > 0.35f)
            {
                moveDir = dx >= 0f ? 1 : -1;
            }

            // Trigger heavy shield-bash charge if Kip is on roughly the same elevation within 10u AND we have room to charge!
            int chargeDir = dx >= 0f ? 1 : -1;
            bool hasRoom = (chargeDir > 0 && transform.position.x < patrolMaxX - 1.2f) ||
                           (chargeDir < 0 && transform.position.x > patrolMinX + 1.2f);
            if (hasRoom && chargeCooldown <= 0f && dy <= 2.4f && Mathf.Abs(dx) <= 10.5f && Mathf.Abs(dx) >= 2.2f)
            {
                chargeCooldown = 3.6f;
                StartCoroutine(ShieldChargeRoutine(chargeDir));
                return;
            }
        }

        float nextX = transform.position.x + moveDir * walkSpeed * Time.deltaTime;
        if (nextX <= patrolMinX) { nextX = patrolMinX; moveDir = 1; }
        else if (nextX >= patrolMaxX) { nextX = patrolMaxX; moveDir = -1; }
        transform.position = new Vector3(nextX, transform.position.y, transform.position.z);

        animTimer += Time.deltaTime * 5.5f;
        if (frames != null && frames.Length >= 2 && spriteRenderer != null)
        {
            spriteRenderer.sprite = ((int)animTimer % 2 == 0) ? frames[0] : frames[1];
            spriteRenderer.flipX = (moveDir < 0);
        }
    }

    private IEnumerator ShieldChargeRoutine(int dir)
    {
        isCharging = true;
        moveDir = dir;
        if (spriteRenderer != null) spriteRenderer.flipX = (moveDir < 0);

        // Telegraph crimson core flare (0.48s)
        if (frames != null && frames.Length >= 3 && spriteRenderer != null)
        {
            spriteRenderer.sprite = frames[2];
            spriteRenderer.color = new Color(1f, 0.55f, 0.72f, 1f);
        }
        if (AudioManager.Instance != null) AudioManager.Instance.PlayBossChargeSound();
        yield return new WaitForSeconds(0.48f);
        if (isDefeated) yield break;
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver)
        {
            if (spriteRenderer != null) spriteRenderer.color = Color.white;
            isCharging = false;
            yield break;
        }

        // High-speed bull charge (0.68s)
        if (frames != null && frames.Length >= 4 && spriteRenderer != null)
        {
            spriteRenderer.sprite = frames[3];
            spriteRenderer.color = Color.white;
        }
        if (AudioManager.Instance != null) AudioManager.Instance.PlayBossStepSound();
        if (CameraController.Instance != null) CameraController.Instance.Shake(0.14f, 0.14f);

        float elapsed = 0f;
        while (elapsed < 0.68f && !isDefeated)
        {
            if (GameManager.Instance != null && GameManager.Instance.IsGameOver) break;
            float nx = transform.position.x + moveDir * chargeSpeed * Time.deltaTime;
            if (nx <= patrolMinX || nx >= patrolMaxX)
            {
                transform.position = new Vector3(Mathf.Clamp(nx, patrolMinX, patrolMaxX), transform.position.y, transform.position.z);
                break;
            }
            transform.position = new Vector3(nx, transform.position.y, transform.position.z);
            if (ParticleFXManager.Instance != null && UnityEngine.Random.value < 0.35f)
            {
                ParticleFXManager.Instance.EmitFootstepDust(transform.position + Vector3.down * 0.85f);
            }
            elapsed += Time.deltaTime;
            yield return null;
        }

        // Brief post-charge recovery pause so Kip can punish!
        if (!isDefeated && frames != null && frames.Length > 0 && spriteRenderer != null) spriteRenderer.sprite = frames[0];
        yield return new WaitForSeconds(0.35f);
        isCharging = false;
    }

    public void TakeBulletDamage(int amount, Vector2 knockDir)
    {
        if (isDefeated) return;
        currentHealth -= amount;
        if (hpBar != null) hpBar.SetHealth(currentHealth, maxHealth);

        float pushSign = (Mathf.Abs(knockDir.x) > 0.01f) ? Mathf.Sign(knockDir.x) : -moveDir;
        float pushedX = Mathf.Clamp(transform.position.x + pushSign * 0.22f, patrolMinX, patrolMaxX);
        transform.position = new Vector3(pushedX, transform.position.y, transform.position.z);

        if (currentHealth <= 0) Die();
        else
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayImpactSound();
            if (ParticleFXManager.Instance != null) ParticleFXManager.Instance.PlaySparklePickup(transform.position);
            StartCoroutine(HitFlash());
        }
    }

    private IEnumerator HitFlash()
    {
        if (spriteRenderer == null) yield break;
        spriteRenderer.color = new Color(1f, 0.85f, 0.55f, 1f);
        yield return new WaitForSeconds(0.10f);
        if (!isDefeated && spriteRenderer != null) spriteRenderer.color = Color.white;
    }

    private void OnTriggerEnter2D(Collider2D col) => HandleContact(col);
    private void OnTriggerStay2D(Collider2D col) => HandleContact(col);

    private void HandleContact(Collider2D collision)
    {
        if (isDefeated || !collision.CompareTag("Player")) return;
        var pc = collision.GetComponent<PlayerController>();
        var ph = collision.GetComponent<PlayerHealth>();

        if (pc != null && pc.IsDashing)
        {
            if (dashHitCooldown <= 0f)
            {
                dashHitCooldown = 0.24f;
                if (GameManager.Instance != null) GameManager.Instance.TriggerHitstop(0.045f);
                TakeBulletDamage(3, new Vector2(transform.position.x - collision.transform.position.x, 0f));
            }
            return;
        }

        if (stompHitCooldown > 0f) return;

        Bounds myBounds = GetComponent<Collider2D>().bounds;
        Rigidbody2D prb = collision.attachedRigidbody;
        float playerBottom = collision.bounds.min.y;
        float stompLine = myBounds.center.y + myBounds.extents.y * 0.15f;
        if (playerBottom >= stompLine && (prb == null || prb.linearVelocity.y <= 1.0f) && pc != null)
        {
            stompHitCooldown = 0.25f;
            pc.Bounce(12.2f);
            TakeBulletDamage(2, new Vector2(transform.position.x - collision.transform.position.x, 0f));
        }
        else if (ph != null)
        {
            ph.TakeDamage(1, transform.position);
        }
    }

    private void Die()
    {
        if (isDefeated) return;
        isDefeated = true;
        if (GameManager.Instance != null) GameManager.Instance.TriggerHitstop(0.055f);
        if (CameraController.Instance != null) CameraController.Instance.Shake(0.20f, 0.18f);
        if (ParticleFXManager.Instance != null) ParticleFXManager.Instance.PlayEnemyDefeated(transform.position);
        if (AudioManager.Instance != null) AudioManager.Instance.PlayZombieDieSound();
        if (linkedReturnPortal != null) linkedReturnPortal.NotifyEnemyKilled();
        onDefeatedCallback?.Invoke();
        Destroy(gameObject);
    }
}
