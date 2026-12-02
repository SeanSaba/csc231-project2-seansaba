using UnityEngine;

/// <summary>
/// Glowing cyan plasma bolt fired from Kip's Steampunk Aether Blaster Gun.
/// </summary>
[RequireComponent(typeof(CircleCollider2D))]
public class PlayerBlasterBolt : MonoBehaviour
{
    private Vector2 velocity;
    private float lifetime = 1.6f;
    private int damage = 1;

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
        if (GameManager.Instance != null && GameManager.Instance.IsGamePaused) return;
        transform.position += (Vector3)(velocity * Time.deltaTime);
        lifetime -= Time.deltaTime;
        if (lifetime <= 0f) Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D col)
    {
        if (col.CompareTag("Player")) return;

        ZombieEnemy zombie = col.GetComponent<ZombieEnemy>();
        if (zombie != null)
        {
            zombie.TakeBulletDamage(damage, velocity);
            if (ParticleFXManager.Instance != null) ParticleFXManager.Instance.PlaySparklePickup(transform.position);
            Destroy(gameObject);
            return;
        }

        FinalBoss boss = col.GetComponent<FinalBoss>();
        if (boss != null)
        {
            boss.TakeGunChipDamage();
            if (ParticleFXManager.Instance != null) ParticleFXManager.Instance.PlaySparklePickup(transform.position);
            Destroy(gameObject);
            return;
        }

        if (!col.isTrigger)
        {
            if (ParticleFXManager.Instance != null) ParticleFXManager.Instance.PlaySparklePickup(transform.position);
            Destroy(gameObject);
        }
    }
}
