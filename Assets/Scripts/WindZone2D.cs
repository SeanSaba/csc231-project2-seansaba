using UnityEngine;

/// <summary>
/// Environmental Wind Gust Zone (Level 2 & Level 3):
/// Pushes Kip horizontally or lifts him upward with strong cavern gales while emitting visible wind streaks.
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class WindZone2D : MonoBehaviour
{
    [SerializeField] private Vector2 windForce = new Vector2(-14f, 0f);
    [SerializeField] private float maxWindPushSpeed = 6.5f;
    [SerializeField] private float audioInterval = 1.6f;

    private float audioCooldown;

    private void Update()
    {
        if (audioCooldown > 0f) audioCooldown -= Time.deltaTime;
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        if (GameManager.Instance != null && (GameManager.Instance.IsGamePaused || GameManager.Instance.IsGameOver)) return;

        Rigidbody2D rb = other.GetComponent<Rigidbody2D>();
        PlayerController pc = other.GetComponent<PlayerController>();
        if (rb == null || (pc != null && pc.IsDashing)) return;

        // Apply crisp directional gale acceleration without breaking physics
        Vector2 delta = windForce * Time.fixedDeltaTime;
        Vector2 vel = rb.linearVelocity;
        if (Mathf.Abs(windForce.x) > 0.1f)
        {
            float targetX = vel.x + delta.x;
            if (Mathf.Sign(windForce.x) < 0f) vel.x = Mathf.Max(targetX, -maxWindPushSpeed - 6f);
            else vel.x = Mathf.Min(targetX, maxWindPushSpeed + 6f);
        }
        if (Mathf.Abs(windForce.y) > 0.1f)
        {
            vel.y = Mathf.Min(vel.y + delta.y, maxWindPushSpeed + 5f);
        }
        rb.linearVelocity = vel;

        if (audioCooldown <= 0f)
        {
            audioCooldown = audioInterval;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayWindWhooshSound();
        }
    }
}
