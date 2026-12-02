using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Atmospheric volcanic sky meteor shower for Level 3 (Abyssal Obsidian Citadel):
/// Spawns blazing fire-rocks falling diagonally across the fiery volcanic background sky
/// with ember particle trails, purely in the background layer (sortingOrder -35) for epic depth!
/// </summary>
public class BackgroundFireRocks : MonoBehaviour
{
    [SerializeField] private Sprite fireRockSprite;
    [SerializeField] private Material emberMaterial;
    [SerializeField] private float spawnInterval = 0.72f;
    [SerializeField] private int maxActiveRocks = 14;

    private class FallingRock
    {
        public GameObject Go;
        public Vector3 Velocity;
        public float SpinSpeed;
        public float Life;
        public float MaxLife;
    }

    private readonly List<FallingRock> activeRocks = new List<FallingRock>();
    private float spawnTimer;
    private Camera mainCam;

    private void Start()
    {
        mainCam = Camera.main;
        // Pre-seed a few rocks across the sky immediately so frame 1 already feels volcanic & alive!
        for (int i = 0; i < 4; i++)
        {
            SpawnRock(true);
        }
    }

    private void Update()
    {
        if (mainCam == null) mainCam = Camera.main;
        if (mainCam == null || fireRockSprite == null) return;

        // Pause spawning inside underground Zombie Rift Chambers (Y < -14)
        bool inRiftChamber = mainCam.transform.position.y < -14f;

        if (!inRiftChamber)
        {
            spawnTimer -= Time.deltaTime;
            if (spawnTimer <= 0f && activeRocks.Count < maxActiveRocks)
            {
                spawnTimer = Random.Range(spawnInterval * 0.55f, spawnInterval * 1.35f);
                SpawnRock(false);
            }
        }

        for (int i = activeRocks.Count - 1; i >= 0; i--)
        {
            var r = activeRocks[i];
            if (r.Go == null)
            {
                activeRocks.RemoveAt(i);
                continue;
            }
            r.Life += Time.deltaTime;
            r.Go.transform.position += r.Velocity * Time.deltaTime;
            r.Go.transform.Rotate(0f, 0f, r.SpinSpeed * Time.deltaTime);

            if (r.Life >= r.MaxLife || r.Go.transform.position.y < mainCam.transform.position.y - 11f)
            {
                Destroy(r.Go);
                activeRocks.RemoveAt(i);
            }
        }
    }

    private void SpawnRock(bool midFlight)
    {
        if (mainCam == null || fireRockSprite == null) return;
        Vector3 camPos = mainCam.transform.position;

        float spawnX = camPos.x + Random.Range(-10f, 16f);
        float spawnY = midFlight
            ? camPos.y + Random.Range(-1.5f, 7.5f)
            : camPos.y + Random.Range(7.2f, 9.8f);

        float scale = Random.Range(0.45f, 1.05f);
        bool isFarLayer = scale < 0.72f;

        GameObject rockGo = new GameObject("BgFireRock");
        rockGo.transform.SetParent(transform);
        rockGo.transform.position = new Vector3(spawnX, spawnY, isFarLayer ? 12f : 8f);
        rockGo.transform.localScale = new Vector3(scale, scale, 1f);

        SpriteRenderer sr = rockGo.AddComponent<SpriteRenderer>();
        sr.sprite = fireRockSprite;
        sr.sortingOrder = isFarLayer ? -42 : -32;
        sr.color = isFarLayer
            ? new Color(1f, 0.72f, 0.45f, 0.76f)
            : new Color(1f, 0.90f, 0.75f, 0.94f);

        // Attach fiery ember trail behind each falling volcanic rock!
        GameObject trailGo = new GameObject("FireRockTrail");
        trailGo.transform.SetParent(rockGo.transform);
        trailGo.transform.localPosition = Vector3.zero;
        ParticleSystem ps = trailGo.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.playOnAwake = true;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.55f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.18f * scale, 0.42f * scale);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.2f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.75f, 0.15f, 0.9f), new Color(1f, 0.22f, 0.05f, 0.85f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var em = ps.emission;
        em.enabled = true;
        em.rateOverTime = isFarLayer ? 12f : 22f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.28f * scale;

        var colLife = ps.colorOverLifetime;
        colLife.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(new Color(1f, 0.92f, 0.4f), 0f), new GradientColorKey(new Color(1f, 0.35f, 0.05f), 0.5f), new GradientColorKey(new Color(0.25f, 0.08f, 0.05f), 1f) },
            new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0f, 1f) }
        );
        colLife.color = new ParticleSystem.MinMaxGradient(g);

        var renderer = trailGo.GetComponent<ParticleSystemRenderer>();
        renderer.sortingOrder = sr.sortingOrder - 1;
        if (emberMaterial != null) renderer.material = emberMaterial;

        float speedScale = isFarLayer ? 0.78f : 1.15f;
        activeRocks.Add(new FallingRock
        {
            Go = rockGo,
            Velocity = new Vector3(Random.Range(-4.8f, -2.2f) * speedScale, Random.Range(-7.2f, -4.6f) * speedScale, 0f),
            SpinSpeed = Random.Range(-110f, 110f),
            Life = 0f,
            MaxLife = 4.2f
        });
    }
}
