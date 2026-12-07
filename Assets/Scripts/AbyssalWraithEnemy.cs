using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// NEW ENEMY ARCHETYPE #3: ABYSSAL WRAITH (Floating Spectral Diver)
/// Glides eerily through the air across all tiers of the Zombie Rift Arena & Level 2/3 chasms,
/// hovers while telegraphing glowing arcane eyes, then SWOOP-DIVES diagonally toward Kip!
/// Killed in 2 Blaster hits, Air Dash, or Head Stomp.
/// </summary>
[RequireComponent(typeof(CircleCollider2D))]
public class AbyssalWraithEnemy : MonoBehaviour
{
    [SerializeField] private int maxHealth = 2;
    [SerializeField] private float hoverSpeed = 2.6f;
    [SerializeField] private float diveSpeed = 7.4f;
    [SerializeField] private Vector2 boundsMin = new Vector2(-16f, -25f);
    [SerializeField] private Vector2 boundsMax = new Vector2(16f, -15.5f);
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite[] frames; // 0:Hover1 1:Hover2 2:Dive 3:SparkRecover
    [SerializeField] private RiftPortal linkedReturnPortal;

    private int currentHealth;
    private bool isDefeated;
    private bool isDiving;
    private float diveCooldown = 2.0f;
    private float animTimer;
    private Vector3 homePos;
    private Transform playerTransform;
    private EnemyHealthBar hpBar;
    private Action onDefeatedCallback;

    public bool IsDefeated => isDefeated;

    public void Configure(Vector2 minB, Vector2 maxB, int hp, float speed, Sprite[] animFrames, RiftPortal returnPortal = null, Action onDefeated = null)
    {
        boundsMin = minB;
        boundsMax = maxB;
        maxHealth = Mathf.Max(1, hp);
        currentHealth = maxHealth;
        hoverSpeed = speed;
        if (animFrames != null && animFrames.Length > 0) frames = animFrames;
        if (returnPortal != null) linkedReturnPortal = returnPortal;
        onDefeatedCallback = onDefeated;
    }

    private void Awake()
    {
        currentHealth = maxHealth;
        homePos = transform.position;
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        diveCooldown = UnityEngine.Random.Range(1.4f, 2.8f);
    }

    private void Start()
    {
        homePos = transform.position;
        hpBar = EnemyHealthBar.AttachTo(transform, new Vector3(0f, 1.15f, 0f), 1.05f);
        if (currentHealth < maxHealth && hpBar != null) hpBar.SetHealth(currentHealth, maxHealth);
        if (linkedReturnPortal != null) linkedReturnPortal.RegisterChamberEnemy(this);
    }

    private void Update()
    {
        if (isDefeated) return;
        if (GameManager.Instance != null && (GameManager.Instance.IsGamePaused || GameManager.Instance.IsGameOver)) return;

        if (playerTransform == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) playerTransform = p.transform;
        }

        if (isDiving) return;

        if (diveCooldown > 0f) diveCooldown -= Time.deltaTime;

        // Drift smoothly toward Kip's general aerial zone while bobbing spectrally!
        Vector3 target = homePos;
        if (playerTransform != null)
        {
            float dist = Vector2.Distance(transform.position, playerTransform.position);
            if (dist <= 24f)
            {
                target = new Vector3(
                    Mathf.Clamp(playerTransform.position.x + Mathf.Sin(Time.time * 1.4f) * 3.8f, boundsMin.x, boundsMax.x),
                    Mathf.Clamp(playerTransform.position.y + 2.8f + Mathf.Sin(Time.time * 2.6f) * 0.8f, boundsMin.y, boundsMax.y),
                    0f);

                if (diveCooldown <= 0f && dist <= 11.5f)
                {
                    diveCooldown = 3.2f;
                    StartCoroutine(SwoopDiveRoutine(playerTransform.position));
                    return;
                }
            }
        }

        Vector3 dir = target - transform.position;
        if (dir.sqrMagnitude > 0.04f)
        {
            transform.position += dir.normalized * (hoverSpeed * Time.deltaTime);
            if (spriteRenderer != null && Mathf.Abs(dir.x) > 0.1f) spriteRenderer.flipX = (dir.x < 0f);
        }

        animTimer += Time.deltaTime * 6.0f;
        if (frames != null && frames.Length >= 2 && spriteRenderer != null)
        {
            spriteRenderer.sprite = ((int)animTimer % 2 == 0) ? frames[0] : frames[1];
        }
    }

    private IEnumerator SwoopDiveRoutine(Vector3 targetPos)
    {
        isDiving = true;
        if (frames != null && frames.Length >= 4 && spriteRenderer != null)
        {
            spriteRenderer.sprite = frames[3]; // Arcane spark telegraph!
            spriteRenderer.color = new Color(0.85f, 0.65f, 1f, 1f);
            spriteRenderer.flipX = (targetPos.x < transform.position.x);
        }
        if (AudioManager.Instance != null) AudioManager.Instance.PlayZombieHordeSound();
        yield return new WaitForSeconds(0.38f);
        if (isDefeated) yield break;
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver)
        {
            if (spriteRenderer != null) spriteRenderer.color = Color.white;
            isDiving = false;
            yield break;
        }

        // Swoop diagonally toward Kip's snapshot position!
        if (frames != null && frames.Length >= 3 && spriteRenderer != null)
        {
            spriteRenderer.sprite = frames[2];
            spriteRenderer.color = Color.white;
        }
        Vector3 diveDir = (targetPos - transform.position).normalized;
        float elapsed = 0f;
        while (elapsed < 0.72f && !isDefeated)
        {
            if (GameManager.Instance != null && GameManager.Instance.IsGameOver) break;
            Vector3 next = transform.position + diveDir * (diveSpeed * Time.deltaTime);
            next.x = Mathf.Clamp(next.x, boundsMin.x, boundsMax.x);
            next.y = Mathf.Clamp(next.y, boundsMin.y, boundsMax.y);
            transform.position = next;
            elapsed += Time.deltaTime;
            yield return null;
        }

        yield return new WaitForSeconds(0.25f);
        isDiving = false;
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
        spriteRenderer.color = new Color(0.75f, 1f, 1f, 1f);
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

        Bounds myBounds = GetComponent<Collider2D>().bounds;
        Rigidbody2D prb = collision.attachedRigidbody;
        float playerBottom = collision.bounds.min.y;
        float stompLine = myBounds.center.y + myBounds.extents.y * 0.15f;
        if (playerBottom >= stompLine && (prb == null || prb.linearVelocity.y <= 1.0f) && pc != null)
        {
            pc.Bounce(12f);
            Die();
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
