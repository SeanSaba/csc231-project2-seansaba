using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Shambling/hunting Cavern Zombie enemy spawned inside Dimensional Rift Chambers (Levels 2 & 3)
/// and summoned by the Level 3 Omega Boss. Defeated cleanly by Kip's Aether Blaster Gun, stomping, or dashing!
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class ZombieEnemy : MonoBehaviour
{
    [SerializeField] private int maxHealth = 3;
    [SerializeField] private float moveSpeed = 2.6f;
    [SerializeField] private float patrolMinX = -5f;
    [SerializeField] private float patrolMaxX = 5f;
    [SerializeField] private float chaseRange = 42.0f;
    [SerializeField] private int contactDamage = 1;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private RiftPortal linkedReturnPortal;

    private int currentHealth;
    private bool isDefeated;
    private int moveDir = -1;
    private float groanTimer;
    private float stompHitCooldown;
    private Transform playerTransform;
    private EnemyHealthBar hpBar;
    private Action onDefeatedCallback;

    public bool IsDefeated => isDefeated;

    public void Configure(float minX, float maxX, int hp, float speed, Action onDefeated, RiftPortal returnPortal = null)
    {
        patrolMinX = minX;
        patrolMaxX = maxX;
        maxHealth = Mathf.Max(1, hp);
        currentHealth = maxHealth;
        moveSpeed = speed;
        onDefeatedCallback = onDefeated;
        if (returnPortal != null)
        {
            linkedReturnPortal = returnPortal;
        }
    }

    private void Awake()
    {
        currentHealth = maxHealth;
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        groanTimer = UnityEngine.Random.Range(1.8f, 4.5f);
    }

    private void Start()
    {
        hpBar = EnemyHealthBar.AttachTo(transform, new Vector3(0f, 1.38f, 0f), 1.15f);
        if (currentHealth < maxHealth && hpBar != null) hpBar.SetHealth(currentHealth, maxHealth);
        if (linkedReturnPortal != null)
        {
            linkedReturnPortal.RegisterChamberZombie(this);
        }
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

        // Chase Kip aggressively across the ENTIRE chamber (including all the way to the far right & across floors)!
        if (playerTransform != null)
        {
            float dx = playerTransform.position.x - transform.position.x;
            float dy = Mathf.Abs(playerTransform.position.y - transform.position.y);
            if (Mathf.Abs(dx) <= chaseRange && dy <= 14.0f)
            {
                if (Mathf.Abs(dx) > 0.25f)
                {
                    moveDir = dx >= 0f ? 1 : -1;
                }
                groanTimer -= Time.deltaTime;
                if (groanTimer <= 0f)
                {
                    groanTimer = UnityEngine.Random.Range(2.4f, 4.6f);
                    if (AudioManager.Instance != null)
                    {
                        if (UnityEngine.Random.value < 0.45f) AudioManager.Instance.PlayZombieHordeSound();
                        else AudioManager.Instance.PlayZombieGroanSound();
                    }
                }
            }
        }

        float nextX = transform.position.x + moveDir * moveSpeed * Time.deltaTime;
        if (nextX <= patrolMinX) { nextX = patrolMinX; moveDir = 1; }
        else if (nextX >= patrolMaxX) { nextX = patrolMaxX; moveDir = -1; }
        transform.position = new Vector3(nextX, transform.position.y, transform.position.z);

        // CavernZombie sprites naturally face RIGHT -> flipX = true when moving LEFT!
        if (spriteRenderer != null) spriteRenderer.flipX = (moveDir < 0);
    }

    public void TakeBulletDamage(int amount, Vector2 knockDir)
    {
        if (isDefeated) return;
        currentHealth -= amount;
        if (hpBar != null) hpBar.SetHealth(currentHealth, maxHealth);

        // Slight hit knockback clamped inside chamber bounds (safe when knockDir == zero!)
        float pushSign = (Mathf.Abs(knockDir.x) > 0.01f) ? Mathf.Sign(knockDir.x) : -moveDir;
        float pushedX = Mathf.Clamp(transform.position.x + pushSign * 0.45f, patrolMinX, patrolMaxX);
        transform.position = new Vector3(pushedX, transform.position.y, transform.position.z);

        if (currentHealth <= 0)
        {
            Die();
        }
        else
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayImpactSound();
            if (ParticleFXManager.Instance != null) ParticleFXManager.Instance.PlaySparklePickup(transform.position);
            StartCoroutine(HitFlashRoutine());
        }
    }

    private IEnumerator HitFlashRoutine()
    {
        if (spriteRenderer == null) yield break;
        spriteRenderer.color = new Color(0.55f, 1f, 0.70f, 1f);
        yield return new WaitForSeconds(0.10f);
        if (!isDefeated && spriteRenderer != null) spriteRenderer.color = Color.white;
    }

    private void OnTriggerEnter2D(Collider2D collision) => HandlePlayerContact(collision);
    private void OnTriggerStay2D(Collider2D collision) => HandlePlayerContact(collision);

    private void HandlePlayerContact(Collider2D collision)
    {
        if (isDefeated || !collision.CompareTag("Player")) return;

        var pc = collision.GetComponent<PlayerController>();
        var ph = collision.GetComponent<PlayerHealth>();

        if (pc != null && pc.IsDashing)
        {
            Die();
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
            pc.Bounce(11f);
            TakeBulletDamage(2, new Vector2(transform.position.x - collision.transform.position.x, 0f));
        }
        else if (ph != null)
        {
            ph.TakeDamage(contactDamage, transform.position);
        }
    }

    private void Die()
    {
        if (isDefeated) return;
        isDefeated = true;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.TriggerHitstop(0.04f);
        }

        if (ParticleFXManager.Instance != null)
        {
            ParticleFXManager.Instance.PlayEnemyDefeated(transform.position);
        }
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayZombieDieSound();
        }

        if (linkedReturnPortal != null)
        {
            linkedReturnPortal.NotifyZombieKilled();
        }
        onDefeatedCallback?.Invoke();
        Destroy(gameObject);
    }
}
