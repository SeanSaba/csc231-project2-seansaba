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

    private void Awake()
    {
        if (padRenderer == null) padRenderer = GetComponent<SpriteRenderer>();
        baseScale = transform.localScale;
    }

    private void Update()
    {
        if (cooldown > 0f) cooldown -= Time.deltaTime;
        transform.localScale = Vector3.Lerp(transform.localScale, baseScale, Time.deltaTime * 12f);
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
