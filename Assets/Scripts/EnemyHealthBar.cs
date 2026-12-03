using UnityEngine;

/// <summary>
/// Crisp diegetic world-space health bar that appears cleanly above multi-hit enemies
/// once damaged, giving instant tactile combat feedback!
/// </summary>
public class EnemyHealthBar : MonoBehaviour
{
    private SpriteRenderer bgRenderer;
    private SpriteRenderer fillRenderer;
    private Transform fillTransform;
    private float barWidth = 1.15f;
    private float barHeight = 0.14f;
    private static Sprite cachedWhiteSprite;

    public static EnemyHealthBar AttachTo(Transform parent, Vector3 localOffset, float width = 1.15f)
    {
        GameObject barGo = new GameObject("EnemyHPBar");
        barGo.transform.SetParent(parent);
        barGo.transform.localPosition = localOffset;
        barGo.transform.localScale = Vector3.one;
        EnemyHealthBar bar = barGo.AddComponent<EnemyHealthBar>();
        bar.Init(width);
        return bar;
    }

    private static Sprite GetWhiteSprite()
    {
        if (cachedWhiteSprite != null) return cachedWhiteSprite;
        Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        Color[] cols = new Color[16];
        for (int i = 0; i < 16; i++) cols[i] = Color.white;
        tex.SetPixels(cols);
        tex.Apply();
        cachedWhiteSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        return cachedWhiteSprite;
    }

    private void Init(float width)
    {
        barWidth = width;
        Sprite spr = GetWhiteSprite();

        GameObject borderGo = new GameObject("Border");
        borderGo.transform.SetParent(transform);
        borderGo.transform.localPosition = Vector3.zero;
        borderGo.transform.localScale = new Vector3(barWidth + 0.08f, barHeight + 0.08f, 1f);
        SpriteRenderer bdr = borderGo.AddComponent<SpriteRenderer>();
        bdr.sprite = spr;
        bdr.color = new Color(0.05f, 0.04f, 0.08f, 0.92f);
        bdr.sortingOrder = 18;

        GameObject bgGo = new GameObject("Bg");
        bgGo.transform.SetParent(transform);
        bgGo.transform.localPosition = Vector3.zero;
        bgGo.transform.localScale = new Vector3(barWidth, barHeight, 1f);
        bgRenderer = bgGo.AddComponent<SpriteRenderer>();
        bgRenderer.sprite = spr;
        bgRenderer.color = new Color(0.22f, 0.08f, 0.12f, 0.95f);
        bgRenderer.sortingOrder = 19;

        GameObject fillGo = new GameObject("Fill");
        fillGo.transform.SetParent(transform);
        fillGo.transform.localPosition = Vector3.zero;
        fillGo.transform.localScale = new Vector3(barWidth, barHeight, 1f);
        fillTransform = fillGo.transform;
        fillRenderer = fillGo.AddComponent<SpriteRenderer>();
        fillRenderer.sprite = spr;
        fillRenderer.color = new Color(0.28f, 1f, 0.45f, 1f);
        fillRenderer.sortingOrder = 20;

        gameObject.SetActive(false);
    }

    public void SetHealth(int current, int max)
    {
        if (max <= 0) return;
        float ratio = Mathf.Clamp01((float)current / max);
        gameObject.SetActive(current > 0 && current < max);
        if (fillTransform != null)
        {
            fillTransform.localScale = new Vector3(barWidth * ratio, barHeight, 1f);
            fillTransform.localPosition = new Vector3(-barWidth * (1f - ratio) * 0.5f, 0f, 0f);
        }
        if (fillRenderer != null)
        {
            fillRenderer.color = ratio > 0.55f
                ? new Color(0.28f, 1f, 0.45f, 1f)
                : (ratio > 0.28f ? new Color(1f, 0.78f, 0.18f, 1f) : new Color(1f, 0.24f, 0.18f, 1f));
        }
    }
}
