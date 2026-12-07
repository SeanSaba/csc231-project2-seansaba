using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// NEW ENEMY ARCHETYPE #4: VOLCANIC MAGMA IMP (Leaping Fire Gremlin for Level 3!)
/// Scurries fast, crouches, leaps high in fiery arcs across platforms toward Kip,
/// and spits a blazing magma ember bolt on landing!
/// Killed in 3 Blaster hits, Air Dash, or Head Stomp.
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class MagmaImpEnemy : MonoBehaviour
{
    [SerializeField] private int maxHealth = 3;
    [SerializeField] private float runSpeed = 3.4f;
    [SerializeField] private float patrolMinX = -6f;
    [SerializeField] private float patrolMaxX = 6f;
    [SerializeField] private float groundY = 4.8f;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite[] frames; // 0:Crouch 1:MidAirLeap 2:EmberSpit 3:Run
    [SerializeField] private RiftPortal linkedReturnPortal;

    private int currentHealth;
    private bool isDefeated;
    private bool isLeaping;
    private int moveDir = -1;
    private float leapTimer = 1.6f;
    private float animTimer;
    private float stompHitCooldown;
    private Transform playerTransform;
    private EnemyHealthBar hpBar;
    private Action onDefeatedCallback;

    public bool IsDefeated => isDefeated;

    public void Configure(float minX, float maxX, float floorTopY, int hp, float speed, Sprite[] animFrames, RiftPortal returnPortal = null, Action onDefeated = null)
    {
        patrolMinX = minX;
        patrolMaxX = maxX;
        groundY = floorTopY;
        maxHealth = Mathf.Max(1, hp);
        currentHealth = maxHealth;
        runSpeed = speed;
        if (animFrames != null && animFrames.Length > 0) frames = animFrames;
        if (returnPortal != null) linkedReturnPortal = returnPortal;
        onDefeatedCallback = onDefeated;
    }

    private void Awake()
    {
        currentHealth = maxHealth;
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        leapTimer = UnityEngine.Random.Range(1.1f, 2.2f);
    }

    private void Start()
    {
        hpBar = EnemyHealthBar.AttachTo(transform, new Vector3(0f, 1.32f, 0f), 1.15f);
        if (currentHealth < maxHealth && hpBar != null) hpBar.SetHealth(currentHealth, maxHealth);
        if (linkedReturnPortal != null) linkedReturnPortal.RegisterChamberEnemy(this);
    }

    private void Update()
    {
        if (isDefeated) return;
        if (GameManager.Instance != null && (GameManager.Instance.IsGamePaused || GameManager.Instance.IsGameOver)) return;
        if (stompHitCooldown > 0f) stompHitCooldown -= Time.deltaTime;

        if (playerTransform == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerTransform = p.transform;
        }

        if (isLeaping) return;

        bool chasingPlayer = false;
        if (playerTransform != null)
        {
            float px = playerTransform.position.x;
            float dx = px - transform.position.x;
            float dy = Mathf.Abs(playerTransform.position.y - transform.position.y);

            // Only steer toward Kip if Kip is actually reachable inside our platform patrol span (prevents getting stuck at platform edges!)
            if (px >= patrolMinX - 0.35f && px <= patrolMaxX + 0.35f && dy <= 8.5f && Mathf.Abs(dx) > 0.4f)
            {
                moveDir = dx >= 0f ? 1 : -1;
                chasingPlayer = true;
            }

            if (Mathf.Abs(dx) <= 15f && dy <= 9.5f)
            {
                leapTimer -= Time.deltaTime;
                if (leapTimer <= 0f)
                {
                    leapTimer = UnityEngine.Random.Range(1.8f, 2.8f);
                    StartCoroutine(FieryLeapAndSpitRoutine());
                    return;
                }
            }
        }

        float nextX = transform.position.x + moveDir * runSpeed * Time.deltaTime;
        if (nextX <= patrolMinX)
        {
            nextX = patrolMinX;
            if (!chasingPlayer || (playerTransform != null && playerTransform.position.x > patrolMinX)) moveDir = 1;
        }
        else if (nextX >= patrolMaxX)
        {
            nextX = patrolMaxX;
            if (!chasingPlayer || (playerTransform != null && playerTransform.position.x < patrolMaxX)) moveDir = -1;
        }
        transform.position = new Vector3(nextX, groundY + 0.88f, transform.position.z);

        animTimer += Time.deltaTime * 9.0f;
        if (frames != null && frames.Length >= 4 && spriteRenderer != null)
        {
            spriteRenderer.sprite = ((int)animTimer % 2 == 0) ? frames[3] : frames[0];
            spriteRenderer.flipX = (moveDir < 0);
        }
    }

    private IEnumerator FieryLeapAndSpitRoutine()
    {
        isLeaping = true;
        if (frames != null && frames.Length > 0 && spriteRenderer != null) spriteRenderer.sprite = frames[0];
        yield return new WaitForSeconds(0.22f);
        if (isDefeated) yield break;
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver) { isLeaping = false; yield break; }

        // Parabolic fiery leap across the platform (always leap INWARD if already near a platform edge!)
        float startX = transform.position.x;
        int leapDir = moveDir;
        if (playerTransform != null)
        {
            leapDir = (playerTransform.position.x >= startX) ? 1 : -1;
        }
        float targetX = Mathf.Clamp(startX + leapDir * 4.2f, patrolMinX, patrolMaxX);
        if (Mathf.Abs(targetX - startX) < 1.0f)
        {
            leapDir = -leapDir;
            targetX = Mathf.Clamp(startX + leapDir * 4.2f, patrolMinX, patrolMaxX);
        }
        moveDir = leapDir;
        if (spriteRenderer != null) spriteRenderer.flipX = (moveDir < 0);

        if (frames != null && frames.Length >= 2 && spriteRenderer != null) spriteRenderer.sprite = frames[1];
        float baseY = groundY + 0.88f;
        float leapDur = 0.56f;
        float elapsed = 0f;
        while (elapsed < leapDur && !isDefeated)
        {
            if (GameManager.Instance != null && GameManager.Instance.IsGameOver)
            {
                transform.position = new Vector3(transform.position.x, baseY, transform.position.z);
                isLeaping = false;
                yield break;
            }
            float t = elapsed / leapDur;
            float x = Mathf.Lerp(startX, targetX, t);
            float y = baseY + 4f * t * (1f - t) * 2.75f;
            transform.position = new Vector3(x, y, transform.position.z);
            elapsed += Time.deltaTime;
            yield return null;
        }
        if (isDefeated) yield break;
        transform.position = new Vector3(targetX, baseY, transform.position.z);

        // Spit blazing magma ember on landing!
        if (frames != null && frames.Length >= 3 && spriteRenderer != null) spriteRenderer.sprite = frames[2];
        if (playerTransform != null)
        {
            int faceDir = (playerTransform.position.x >= transform.position.x) ? 1 : -1;
            if (spriteRenderer != null) spriteRenderer.flipX = (faceDir < 0);
            Vector3 mouth = transform.position + new Vector3(faceDir * 0.5f, 0.12f, 0f);
            Vector2 dir = ((Vector2)(playerTransform.position - mouth)).normalized;
            EnemyProjectile.Spawn(mouth, dir * 10.6f, new Color(1f, 0.52f, 0.08f, 1f), 2.5f, 0.40f);
        }

        // Resume patrolling cleanly away from whichever edge we landed near!
        if (targetX <= patrolMinX + 0.3f) moveDir = 1;
        else if (targetX >= patrolMaxX - 0.3f) moveDir = -1;

        yield return new WaitForSeconds(0.26f);
        isLeaping = false;
    }

    public void TakeBulletDamage(int amount, Vector2 knockDir)
    {
        if (isDefeated) return;
        currentHealth -= amount;
        if (hpBar != null) hpBar.SetHealth(currentHealth, maxHealth);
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
        spriteRenderer.color = new Color(1f, 0.9f, 0.4f, 1f);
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

        if (pc != null && pc.IsDashing) { Die(); return; }

        if (stompHitCooldown > 0f) return;

        Bounds myBounds = GetComponent<Collider2D>().bounds;
        Rigidbody2D prb = collision.attachedRigidbody;
        float playerBottom = collision.bounds.min.y;
        float stompLine = myBounds.center.y + myBounds.extents.y * 0.15f;
        if (playerBottom >= stompLine && (prb == null || prb.linearVelocity.y <= 1.0f) && pc != null)
        {
            stompHitCooldown = 0.25f;
            pc.Bounce(12f);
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
        if (GameManager.Instance != null) GameManager.Instance.TriggerHitstop(0.04f);
        if (ParticleFXManager.Instance != null) ParticleFXManager.Instance.PlayEnemyDefeated(transform.position);
        if (AudioManager.Instance != null) AudioManager.Instance.PlayZombieDieSound();
        if (linkedReturnPortal != null) linkedReturnPortal.NotifyEnemyKilled();
        onDefeatedCallback?.Invoke();
        Destroy(gameObject);
    }
}
