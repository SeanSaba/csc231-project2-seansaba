using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// NEW ENEMY ARCHETYPE #1: VOID SPITTER
/// Perched on higher Rift Arena tiers and cavern ridges. Patrols slightly, then stops,
/// telegraphs with an inhaling glowing plasma jaw (Frame 1), and spits arcing toxic acid orbs (Frame 2) at Kip!
/// Killed in 3 Blaster hits, Air Dash, or Head Stomp.
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class VoidSpitterEnemy : MonoBehaviour
{
    [SerializeField] private int maxHealth = 3;
    [SerializeField] private float moveSpeed = 1.9f;
    [SerializeField] private float patrolMinX = -5f;
    [SerializeField] private float patrolMaxX = 5f;
    [SerializeField] private float fireInterval = 2.6f;
    [SerializeField] private float attackRange = 16.5f;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite[] frames; // 0:Idle 1:Windup 2:Spit 3:Walk
    [SerializeField] private RiftPortal linkedReturnPortal;

    private int currentHealth;
    private bool isDefeated;
    private bool isAttacking;
    private int moveDir = -1;
    private float fireTimer;
    private float animTimer;
    private float stompHitCooldown;
    private Transform playerTransform;
    private EnemyHealthBar hpBar;
    private Action onDefeatedCallback;

    public bool IsDefeated => isDefeated;

    public void Configure(float minX, float maxX, int hp, float speed, Sprite[] animFrames, RiftPortal returnPortal = null, Action onDefeated = null)
    {
        patrolMinX = minX;
        patrolMaxX = maxX;
        maxHealth = Mathf.Max(1, hp);
        currentHealth = maxHealth;
        moveSpeed = speed;
        if (animFrames != null && animFrames.Length > 0) frames = animFrames;
        if (returnPortal != null) linkedReturnPortal = returnPortal;
        onDefeatedCallback = onDefeated;
    }

    private void Awake()
    {
        currentHealth = maxHealth;
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        fireTimer = UnityEngine.Random.Range(1.0f, fireInterval);
    }

    private void Start()
    {
        hpBar = EnemyHealthBar.AttachTo(transform, new Vector3(0f, 1.38f, 0f), 1.2f);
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

        if (isAttacking) return;

        // Patrol back and forth within ledge bounds
        float nextX = transform.position.x + moveDir * moveSpeed * Time.deltaTime;
        if (nextX <= patrolMinX) { nextX = patrolMinX; moveDir = 1; }
        else if (nextX >= patrolMaxX) { nextX = patrolMaxX; moveDir = -1; }
        transform.position = new Vector3(nextX, transform.position.y, transform.position.z);

        // Animate idle/walk frames (0 & 3)
        animTimer += Time.deltaTime * 6.5f;
        if (frames != null && frames.Length >= 4 && spriteRenderer != null)
        {
            spriteRenderer.sprite = ((int)animTimer % 2 == 0) ? frames[0] : frames[3];
            spriteRenderer.flipX = (moveDir < 0);
        }

        // Check range to Kip and fire telegraphed toxic spit!
        if (playerTransform != null)
        {
            float dist = Vector2.Distance(transform.position, playerTransform.position);
            if (dist <= attackRange && Mathf.Abs(playerTransform.position.y - transform.position.y) <= 10f)
            {
                fireTimer -= Time.deltaTime;
                if (fireTimer <= 0f)
                {
                    fireTimer = fireInterval;
                    StartCoroutine(SpitAttackRoutine());
                }
            }
        }
    }

    private IEnumerator SpitAttackRoutine()
    {
        isAttacking = true;
        if (playerTransform != null && spriteRenderer != null)
        {
            moveDir = (playerTransform.position.x >= transform.position.x) ? 1 : -1;
            spriteRenderer.flipX = (moveDir < 0);
        }

        // Frame 1: Glowing jaw windup telegraph (0.42s)
        if (frames != null && frames.Length >= 2 && spriteRenderer != null)
        {
            spriteRenderer.sprite = frames[1];
            spriteRenderer.color = new Color(0.82f, 1f, 0.72f, 1f);
        }
        yield return new WaitForSeconds(0.42f);
        if (isDefeated) yield break;
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver)
        {
            if (spriteRenderer != null) spriteRenderer.color = Color.white;
            isAttacking = false;
            yield break;
        }

        // Frame 2: Spit toxic orb at Kip!
        if (frames != null && frames.Length >= 3 && spriteRenderer != null)
        {
            spriteRenderer.sprite = frames[2];
            spriteRenderer.color = Color.white;
        }
        if (playerTransform != null)
        {
            Vector3 spawnPos = transform.position + new Vector3(moveDir * 0.55f, 0.12f, 0f);
            Vector2 dir = ((Vector2)(playerTransform.position - spawnPos)).normalized;
            dir.y = Mathf.Clamp(dir.y + 0.16f, -0.55f, 0.65f);
            EnemyProjectile.Spawn(spawnPos, dir.normalized * 9.8f, new Color(0.32f, 1f, 0.25f, 1f), 4.2f, 0.44f);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayZombieGroanSound();
        }

        yield return new WaitForSeconds(0.28f);
        if (!isDefeated && spriteRenderer != null && frames != null && frames.Length > 0)
        {
            spriteRenderer.sprite = frames[0];
        }
        isAttacking = false;
    }

    public void TakeBulletDamage(int amount, Vector2 knockDir)
    {
        if (isDefeated) return;
        currentHealth -= amount;
        if (hpBar != null) hpBar.SetHealth(currentHealth, maxHealth);

        float pushSign = (Mathf.Abs(knockDir.x) > 0.01f) ? Mathf.Sign(knockDir.x) : -moveDir;
        float pushedX = Mathf.Clamp(transform.position.x + pushSign * 0.35f, patrolMinX, patrolMaxX);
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
        spriteRenderer.color = new Color(0.6f, 1f, 0.6f, 1f);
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
            pc.Bounce(11.5f);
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
