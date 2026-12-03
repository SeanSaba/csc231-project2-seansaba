using UnityEngine;

/// <summary>
/// Glowing cyan plasma bolt fired from Kip's Steampunk Aether Blaster Gun.
/// Uses BOTH a Kinematic Rigidbody2D AND per-frame OverlapCircle sweep so bullets ALWAYS register
/// crisp hits on Cavern Zombies (3 hits to kill) and the Level 3 Omega Boss with zero tunneling!
/// </summary>
[RequireComponent(typeof(CircleCollider2D))]
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerBlasterBolt : MonoBehaviour
{
    private Vector2 velocity;
    private float lifetime = 1.6f;
    private int damage = 1;
    private bool hasHit;
    private Rigidbody2D rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }
        CircleCollider2D col = GetComponent<CircleCollider2D>();
        if (col != null)
        {
            col.isTrigger = true;
            col.radius = 0.34f;
        }
    }

    public void Launch(Vector2 dir, float speed, Sprite boltSprite, int dmg = 1)
    {
        velocity = dir.normalized * speed;
        damage = dmg;
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null && boltSprite != null)
        {
            sr.sprite = boltSprite;
            sr.flipX = (dir.x < 0f);
        }
    }

    private void Update()
    {
        if (hasHit) return;
        if (GameManager.Instance != null && GameManager.Instance.IsGamePaused) return;

        Vector3 prevPos = transform.position;
        Vector3 step = (Vector3)(velocity * Time.deltaTime);
        transform.position = prevPos + step;

        // Reliable anti-tunneling sweep check along the bullet's exact segment!
        float dist = step.magnitude;
        RaycastHit2D[] hits = Physics2D.CircleCastAll(prevPos, 0.32f, velocity.normalized, dist + 0.08f);
        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i].collider != null && ProcessHit(hits[i].collider))
            {
                return;
            }
        }

        lifetime -= Time.deltaTime;
        if (lifetime <= 0f) Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D col)
    {
        if (hasHit) return;
        ProcessHit(col);
    }

    private bool ProcessHit(Collider2D col)
    {
        if (col == null || col.gameObject == gameObject || col.CompareTag("Player")) return false;

        ZombieEnemy zombie = col.GetComponent<ZombieEnemy>() ?? col.GetComponentInParent<ZombieEnemy>();
        if (zombie != null && !zombie.IsDefeated)
        {
            hasHit = true;
            zombie.TakeBulletDamage(damage, velocity);
            if (ParticleFXManager.Instance != null) ParticleFXManager.Instance.PlaySparklePickup(transform.position);
            Destroy(gameObject);
            return true;
        }

        VoidSpitterEnemy spitter = col.GetComponent<VoidSpitterEnemy>() ?? col.GetComponentInParent<VoidSpitterEnemy>();
        if (spitter != null && !spitter.IsDefeated)
        {
            hasHit = true;
            spitter.TakeBulletDamage(damage, velocity);
            if (ParticleFXManager.Instance != null) ParticleFXManager.Instance.PlaySparklePickup(transform.position);
            Destroy(gameObject);
            return true;
        }

        RiftJuggernautEnemy jugg = col.GetComponent<RiftJuggernautEnemy>() ?? col.GetComponentInParent<RiftJuggernautEnemy>();
        if (jugg != null && !jugg.IsDefeated)
        {
            hasHit = true;
            jugg.TakeBulletDamage(damage, velocity);
            if (ParticleFXManager.Instance != null) ParticleFXManager.Instance.PlaySparklePickup(transform.position);
            Destroy(gameObject);
            return true;
        }

        AbyssalWraithEnemy wraith = col.GetComponent<AbyssalWraithEnemy>() ?? col.GetComponentInParent<AbyssalWraithEnemy>();
        if (wraith != null && !wraith.IsDefeated)
        {
            hasHit = true;
            wraith.TakeBulletDamage(damage, velocity);
            if (ParticleFXManager.Instance != null) ParticleFXManager.Instance.PlaySparklePickup(transform.position);
            Destroy(gameObject);
            return true;
        }

        MagmaImpEnemy imp = col.GetComponent<MagmaImpEnemy>() ?? col.GetComponentInParent<MagmaImpEnemy>();
        if (imp != null && !imp.IsDefeated)
        {
            hasHit = true;
            imp.TakeBulletDamage(damage, velocity);
            if (ParticleFXManager.Instance != null) ParticleFXManager.Instance.PlaySparklePickup(transform.position);
            Destroy(gameObject);
            return true;
        }

        PatrolEnemy patrol = col.GetComponent<PatrolEnemy>() ?? col.GetComponentInParent<PatrolEnemy>();
        if (patrol != null)
        {
            hasHit = true;
            patrol.TakeBlasterHit();
            if (ParticleFXManager.Instance != null) ParticleFXManager.Instance.PlaySparklePickup(transform.position);
            Destroy(gameObject);
            return true;
        }

        FlyingEnemy flyer = col.GetComponent<FlyingEnemy>() ?? col.GetComponentInParent<FlyingEnemy>();
        if (flyer != null)
        {
            hasHit = true;
            flyer.TakeBlasterHit();
            if (ParticleFXManager.Instance != null) ParticleFXManager.Instance.PlaySparklePickup(transform.position);
            Destroy(gameObject);
            return true;
        }

        FinalBoss boss = col.GetComponent<FinalBoss>() ?? col.GetComponentInParent<FinalBoss>();
        if (boss != null)
        {
            hasHit = true;
            boss.TakeGunChipDamage();
            if (ParticleFXManager.Instance != null) ParticleFXManager.Instance.PlaySparklePickup(transform.position);
            Destroy(gameObject);
            return true;
        }

        if (!col.isTrigger)
        {
            hasHit = true;
            if (ParticleFXManager.Instance != null) ParticleFXManager.Instance.PlaySparklePickup(transform.position);
            Destroy(gameObject);
            return true;
        }

        return false;
    }
}
