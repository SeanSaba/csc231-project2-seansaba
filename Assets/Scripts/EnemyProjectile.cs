using UnityEngine;

/// <summary>
/// Ranged acid/magma plasma orb fired by Void Spitters, Volcanic Magma Imps, and L2/L3 Buzz Sentries.
/// Supports dash-through phasing (if Kip air-dashes cleanly through it, he dodges!).
/// </summary>
[RequireComponent(typeof(CircleCollider2D))]
[RequireComponent(typeof(Rigidbody2D))]
public class EnemyProjectile : MonoBehaviour
{
    private Vector2 velocity;
    private float gravity;
    private float lifetime = 3.2f;
    private int damage = 1;
    private float baseScale = 0.42f;
    private bool hasImpacted;
    private Color orbColor = new Color(0.35f, 1f, 0.25f, 1f);
    private static Sprite cachedOrbSprite;

    public static EnemyProjectile Spawn(Vector3 pos, Vector2 vel, Color color, float gravityScale = 0f, float scale = 0.42f)
    {
        GameObject go = new GameObject("EnemyPlasmaOrb");
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * scale;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetOrbSprite();
        sr.color = color;
        sr.sortingOrder = 11;

        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;

        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.42f;

        EnemyProjectile proj = go.AddComponent<EnemyProjectile>();
        proj.velocity = vel;
        proj.gravity = gravityScale;
        proj.orbColor = color;
        proj.baseScale = scale;
        return proj;
    }

    private static Sprite GetOrbSprite()
    {
        if (cachedOrbSprite != null) return cachedOrbSprite;
        int sz = 32;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        float c = (sz - 1) * 0.5f;
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                if (d > 1f) tex.SetPixel(x, y, Color.clear);
                else if (d < 0.42f) tex.SetPixel(x, y, new Color(1f, 1f, 0.92f, 1f));
                else if (d < 0.78f) tex.SetPixel(x, y, new Color(0.95f, 0.95f, 0.95f, 0.95f));
                else tex.SetPixel(x, y, new Color(0.85f, 0.85f, 0.85f, Mathf.Clamp01((1f - d) * 3.5f)));
            }
        }
        tex.Apply();
        cachedOrbSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 32f);
        return cachedOrbSprite;
    }

    private void Update()
    {
        if (hasImpacted) return;
        if (GameManager.Instance != null && (GameManager.Instance.IsGamePaused || GameManager.Instance.IsGameOver)) return;
        velocity.y -= gravity * Time.deltaTime;
        transform.position += (Vector3)(velocity * Time.deltaTime);
        float pulse = 1f + 0.14f * Mathf.Sin(Time.time * 24f);
        transform.localScale = Vector3.one * (baseScale * pulse);

        lifetime -= Time.deltaTime;
        if (lifetime <= 0f) Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D col)
    {
        if (hasImpacted) return;
        if (col.CompareTag("Player"))
        {
            PlayerController pc = col.GetComponent<PlayerController>();
            if (pc != null && pc.IsDashing) return; // Clean Air-Dash dodge!

            hasImpacted = true;
            PlayerHealth ph = col.GetComponent<PlayerHealth>();
            if (ph != null) ph.TakeDamage(damage, transform.position);
            if (ParticleFXManager.Instance != null) ParticleFXManager.Instance.PlaySparklePickup(transform.position);
            Destroy(gameObject);
            return;
        }

        if (!col.isTrigger)
        {
            hasImpacted = true;
            if (ParticleFXManager.Instance != null) ParticleFXManager.Instance.PlaySparklePickup(transform.position);
            Destroy(gameObject);
        }
    }
}
