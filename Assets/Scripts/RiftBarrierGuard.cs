using UnityEngine;

/// <summary>
/// Full-height magical Rift Energy Barrier attached to every Entry Zombie Rift Portal
/// so Kip CANNOT jump, double-dash, or fly over the portal to skip the challenge.
/// Automatically destroyed alongside the Entry Portal once the Rift Challenge is completed!
/// </summary>
public class RiftBarrierGuard : MonoBehaviour
{
    [SerializeField] private SpriteRenderer beamRenderer;
    [SerializeField] private Color baseBeamColor = new Color(0.74f, 0.28f, 1f, 0.42f);

    private float toastCooldown;
    private float pulseTime;

    private void Update()
    {
        if (toastCooldown > 0f) toastCooldown -= Time.deltaTime;
        if (beamRenderer != null)
        {
            pulseTime += Time.deltaTime;
            float p = 0.5f + 0.5f * Mathf.Sin(pulseTime * 4.2f);
            Color c = baseBeamColor;
            c.a = Mathf.Lerp(baseBeamColor.a * 0.65f, Mathf.Min(0.85f, baseBeamColor.a * 1.45f), p);
            beamRenderer.color = c;
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        NotifyBlocked(collision);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        NotifyBlocked(collision);
    }

    private void NotifyBlocked(Collision2D collision)
    {
        if (toastCooldown > 0f) return;
        if (!collision.collider.CompareTag("Player")) return;

        toastCooldown = 2.0f;
        if (AudioManager.Instance != null) AudioManager.Instance.PlayImpactSound();
        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowToastNotification("RIFT BARRIER! ENTER THE PORTAL BELOW TO PASS!", 2.2f);
        }
    }
}
