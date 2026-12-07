using UnityEngine;

/// <summary>
/// Physical Environmental Wind Gust Zone (Level 2 & Level 3):
/// Feeds wind directly into PlayerController.SetActiveWind() so horizontal headwinds genuinely
/// resist Kip (forcing timed Air Dashes) and vertical thermal updrafts truly launch Kip upward!
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class WindZone2D : MonoBehaviour
{
    [SerializeField] private Vector2 windForce = new Vector2(-14f, 0f);
    [SerializeField] private float maxWindPushSpeed = 6.5f;
    [SerializeField] private float audioInterval = 1.6f;

    private float audioCooldown;

    public Vector2 WindForce => windForce;
    public float MaxWindPushSpeed => maxWindPushSpeed;

    private void Update()
    {
        if (audioCooldown > 0f) audioCooldown -= Time.deltaTime;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        PlayerController pc = other.GetComponent<PlayerController>();
        if (pc != null)
        {
            pc.RegisterWindZone(this);
        }
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        if (GameManager.Instance != null && (GameManager.Instance.IsGamePaused || GameManager.Instance.IsGameOver)) return;

        PlayerController pc = other.GetComponent<PlayerController>();
        if (pc != null)
        {
            pc.RegisterWindZone(this);
        }

        if (audioCooldown <= 0f)
        {
            audioCooldown = audioInterval;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayWindWhooshSound();
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        PlayerController pc = other.GetComponent<PlayerController>();
        if (pc != null)
        {
            pc.UnregisterWindZone(this);
        }
    }
}
