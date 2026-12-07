using UnityEngine;

public class Hazard : MonoBehaviour
{
    [SerializeField] private int damage = 1;
    [SerializeField] private bool isInstantKill = false;
    [SerializeField] private bool isLiquidHazard = false;

    private float lastSplashTime = -10f;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        ApplyHazard(collision, true);
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        ApplyHazard(collision, false);
    }

    private void ApplyHazard(Collider2D collision, bool isEnter)
    {
        if (!collision.CompareTag("Player")) return;
        if (GameManager.Instance != null && (GameManager.Instance.IsGamePaused || GameManager.Instance.IsGameOver || GameManager.Instance.IsLevelComplete)) return;

        if (isLiquidHazard && ParticleFXManager.Instance != null && (isEnter || Time.time - lastSplashTime >= 0.45f))
        {
            lastSplashTime = Time.time;
            ParticleFXManager.Instance.PlayAcidSplash(collision.transform.position);
        }

        var health = collision.GetComponent<PlayerHealth>();
        if (health != null)
        {
            if (isInstantKill)
            {
                health.InstantKill();
            }
            else
            {
                health.TakeDamage(damage, transform.position);
            }
        }
    }
}
