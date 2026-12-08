using UnityEngine;

/// <summary>
/// Interactive Steampunk Conduit Bounce Pad:
/// Launches Kip high into the air (resetting air dashes & double jump!) with a crisp spring animation & burst FX.
/// Used inside the 3-tier Zombie Rift Arenas and vertical platforming challenges!
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class BouncePad : MonoBehaviour
{
    [SerializeField] private float launchVelocityY = 20.5f;
    [SerializeField] private SpriteRenderer padRenderer;

    private float cooldown;
    private Vector3 baseScale;
    private Color baseColor = Color.white;
    private float idlePulseTime;

    private void Awake()
    {
        if (padRenderer == null) padRenderer = GetComponent<SpriteRenderer>();
        if (padRenderer != null) baseColor = padRenderer.color;
        baseScale = transform.localScale;
    }

    private void Update()
    {
        if (cooldown > 0f) cooldown -= Time.deltaTime;
        idlePulseTime += Time.deltaTime;
        float pulse = 0.5f + 0.5f * Mathf.Sin(idlePulseTime * 4.5f);
        Vector3 targetScale = new Vector3(
            baseScale.x * (1f + pulse * 0.035f),
            baseScale.y * (1f + (1f - pulse) * 0.06f),
            baseScale.z);
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.deltaTime * 12f);
        if (padRenderer != null)
        {
            float boost = 0.88f + pulse * 0.24f;
            padRenderer.color = new Color(
                Mathf.Min(1f, baseColor.r * boost),
                Mathf.Min(1f, baseColor.g * boost),
                Mathf.Min(1f, baseColor.b * boost),
                baseColor.a);
        }
    }

    private void OnTriggerEnter2D(Collider2D col) => TryBounce(col);
    private void OnTriggerStay2D(Collider2D col) => TryBounce(col);

    private void TryBounce(Collider2D col)
    {
        if (cooldown > 0f || !col.CompareTag("Player")) return;
        PlayerController pc = col.GetComponent<PlayerController>();
        if (pc == null) return;

        cooldown = 0.25f;
        pc.Bounce(launchVelocityY, true);
        transform.localScale = new Vector3(baseScale.x * 1.28f, baseScale.y * 0.65f, baseScale.z);

        if (AudioManager.Instance != null) AudioManager.Instance.PlayJumpSound();
        if (ParticleFXManager.Instance != null) ParticleFXManager.Instance.PlayDashEffect(transform.position, 1);
    }
}
