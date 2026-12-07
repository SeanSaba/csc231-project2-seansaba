using UnityEngine;

public class MovingPlatform : MonoBehaviour
{
    [SerializeField] private Vector3 moveOffset = new Vector3(5f, 0f, 0f);
    [SerializeField] private float speed = 1.6f;
    [SerializeField] private float phaseOffset = 0f;

    [Header("Level 3 Animated Volcanic Thruster Flames")]
    [SerializeField] private Transform[] thrusterFlamePivots;
    [SerializeField] private SpriteRenderer[] thrusterFlameRenderers;
    [SerializeField] private Sprite[] thrusterFlameFrames;

    [Header("Level 2 Animated Floating Crystal Gems")]
    [SerializeField] private Transform[] floatingGemTransforms;
    [SerializeField] private SpriteRenderer[] floatingGemRenderers;

    private Vector3 startPos;
    private Vector3 lastPos;
    private Vector3 currentVelocity;
    private Vector3[] gemBaseLocalPositions;
    private Transform carriedPlayer;
    private Rigidbody2D carriedRb;
    private BoxCollider2D boxCol;
    private float fxTime;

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
        if (floatingGemTransforms != null && floatingGemTransforms.Length > 0)
        {
            gemBaseLocalPositions = new Vector3[floatingGemTransforms.Length];
            for (int i = 0; i < floatingGemTransforms.Length; i++)
            {
                if (floatingGemTransforms[i] != null)
                {
                    gemBaseLocalPositions[i] = floatingGemTransforms[i].localPosition;
                }
            }
        }
    }

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGamePaused) return;
        fxTime += Time.deltaTime;

        // Level 3: Animated flickering volcanic thruster jets under both nozzles!
        if (thrusterFlamePivots != null && thrusterFlamePivots.Length > 0 && thrusterFlameFrames != null && thrusterFlameFrames.Length > 0)
        {
            float vx = currentVelocity.x;
            float vy = currentVelocity.y;
            float liftBoost = Mathf.Clamp(vy * 0.055f, -0.10f, 0.24f);
            float tiltAngle = Mathf.Clamp(-vx * 2.1f, -15f, 15f);

            for (int i = 0; i < thrusterFlamePivots.Length; i++)
            {
                Transform piv = thrusterFlamePivots[i];
                if (piv == null) continue;

                float phase = i * 1.73f + phaseOffset;
                if (thrusterFlameRenderers != null && i < thrusterFlameRenderers.Length && thrusterFlameRenderers[i] != null)
                {
                    int frameIdx = ((int)(fxTime * 15f) + i * 2) % thrusterFlameFrames.Length;
                    thrusterFlameRenderers[i].sprite = thrusterFlameFrames[frameIdx];
                    float heatGlow = 0.90f + 0.10f * Mathf.Sin(fxTime * 22f + phase);
                    thrusterFlameRenderers[i].color = new Color(1f, heatGlow, 0.85f + 0.15f * heatGlow, 1f);
                }

                float stretchY = 0.92f + liftBoost + 0.14f * Mathf.Sin(fxTime * 18.5f + phase) + 0.06f * Mathf.Sin(fxTime * 31f + phase * 1.4f);
                float widthX = 0.96f + 0.08f * Mathf.Cos(fxTime * 21f + phase);
                float flickerTilt = tiltAngle + Mathf.Sin(fxTime * 16f + phase) * 3.5f;

                piv.localScale = new Vector3(widthX, Mathf.Max(0.68f, stretchY), 1f);
                piv.localRotation = Quaternion.Euler(0f, 0f, flickerTilt);
            }
        }

        // Level 2: Animated levitating crystal gems bobbing, swaying & twinkling beneath the crystal slab!
        if (floatingGemTransforms != null && gemBaseLocalPositions != null)
        {
            float trailLagX = Mathf.Clamp(-currentVelocity.x * 0.016f, -0.08f, 0.08f);
            for (int i = 0; i < floatingGemTransforms.Length; i++)
            {
                Transform gt = floatingGemTransforms[i];
                if (gt == null) continue;

                float p = i * 1.55f + phaseOffset;
                float bobY = Mathf.Sin(fxTime * (3.1f + (i % 2) * 0.65f) + p) * 0.085f;
                float swayX = Mathf.Cos(fxTime * (1.9f + (i % 3) * 0.35f) + p) * 0.04f + trailLagX * (0.7f + (i % 2) * 0.45f);
                gt.localPosition = gemBaseLocalPositions[i] + new Vector3(swayX, bobY, 0f);

                float rotZ = Mathf.Sin(fxTime * 2.6f + p * 1.2f) * 11f;
                gt.localRotation = Quaternion.Euler(0f, 0f, rotZ);

                float pulse = 0.5f + 0.5f * Mathf.Sin(fxTime * 4.4f + p);
                float sc = Mathf.Lerp(0.92f, 1.12f, pulse);
                gt.localScale = new Vector3(sc, sc, 1f);

                if (floatingGemRenderers != null && i < floatingGemRenderers.Length && floatingGemRenderers[i] != null)
                {
                    float glow = Mathf.Lerp(0.86f, 1.15f, pulse);
                    floatingGemRenderers[i].color = new Color(Mathf.Min(1f, glow), Mathf.Min(1f, 0.90f + pulse * 0.14f), 1f, 1f);
                }
            }
        }
    }

    private void FixedUpdate()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsGamePaused) return;

        float t = 0.5f * (1f - Mathf.Cos((Time.time * speed) + phaseOffset));
        Vector3 nextPos = startPos + moveOffset * t;
        Vector3 delta = nextPos - lastPos;
        if (Time.fixedDeltaTime > 0.0001f)
        {
            currentVelocity = delta / Time.fixedDeltaTime;
        }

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
