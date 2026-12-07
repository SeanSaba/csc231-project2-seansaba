using UnityEngine;

public class MovingPlatform : MonoBehaviour
{
    [SerializeField] private Vector3 moveOffset = new Vector3(5f, 0f, 0f);
    [SerializeField] private float speed = 1.6f;
    [SerializeField] private float phaseOffset = 0f;

    private Vector3 startPos;
    private Vector3 lastPos;
    private Transform carriedPlayer;
    private Rigidbody2D carriedRb;
    private BoxCollider2D boxCol;

    public static void DetachAllPlayers()
    {
        var all = FindObjectsByType<MovingPlatform>(FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null)
            {
                all[i].carriedPlayer = null;
                all[i].carriedRb = null;
            }
        }
    }

    private void Awake()
    {
        startPos = transform.position;
        lastPos = startPos;
        boxCol = GetComponent<BoxCollider2D>();
    }

    private void FixedUpdate()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGamePaused) return;

        float t = 0.5f * (1f - Mathf.Cos((Time.time * speed) + phaseOffset));
        Vector3 nextPos = startPos + moveOffset * t;
        Vector3 delta = nextPos - lastPos;

        transform.position = nextPos;
        if (carriedPlayer != null)
        {
            bool invalid = !carriedPlayer.gameObject.activeInHierarchy ||
                           (GameManager.Instance != null && (GameManager.Instance.IsGameOver || GameManager.Instance.IsLevelComplete));
            if (!invalid && boxCol != null)
            {
                Bounds b = boxCol.bounds;
                float dx = Mathf.Abs(carriedPlayer.position.x - b.center.x);
                float dy = carriedPlayer.position.y - b.max.y;
                if (dx > b.extents.x + 1.2f || dy < -0.5f || dy > 2.2f)
                {
                    invalid = true;
                }
            }

            if (invalid)
            {
                carriedPlayer = null;
                carriedRb = null;
            }
            else if (carriedRb != null && carriedRb.simulated && carriedRb.bodyType == RigidbodyType2D.Dynamic)
            {
                carriedRb.position += (Vector2)delta;
            }
            else
            {
                carriedPlayer.position += delta;
            }
        }

        lastPos = nextPos;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        TryAttachPlayer(collision);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if (carriedPlayer == null)
        {
            TryAttachPlayer(collision);
        }
    }

    private void TryAttachPlayer(Collision2D collision)
    {
        if (!collision.collider.CompareTag("Player")) return;
        if (GameManager.Instance != null && GameManager.Instance.IsGameOver) return;

        for (int i = 0; i < collision.contactCount; i++)
        {
            if (collision.GetContact(i).normal.y < -0.5f)
            {
                carriedPlayer = collision.transform;
                carriedRb = collision.rigidbody;
                return;
            }
        }
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.collider.CompareTag("Player") && carriedPlayer == collision.transform)
        {
            carriedPlayer = null;
            carriedRb = null;
        }
    }
}
