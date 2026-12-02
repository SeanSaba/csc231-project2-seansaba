using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Dimensional Zombie Rift Portal (Level 2 & Level 3):
/// - Entering an Entry Rift teleports Kip into a sealed Zombie Rift Chamber, EQUIPS Kip's Aether Blaster Gun,
///   and requires killing every Cavern Zombie inside to unlock the Return Rift Portal!
/// - Entering the unlocked Return Rift teleports Kip cleanly back into the main level right past the Entry Rift!
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class RiftPortal : MonoBehaviour
{
    [SerializeField] private bool isReturnPortal = false;
    [SerializeField] private Vector3 destinationPos;
    [SerializeField] private Vector2 chamberCameraMin = new Vector2(-10f, -30f);
    [SerializeField] private Vector2 chamberCameraMax = new Vector2(30f, -18f);
    [SerializeField] private RiftPortal linkedReturnPortal;
    [SerializeField] private SpriteRenderer portalRenderer;

    private readonly List<ZombieEnemy> chamberZombies = new List<ZombieEnemy>();
    private bool isCleared;
    private bool isReturnUnlocked;
    private float toastCooldown;
    private float reenterCooldown;

    public bool IsReturnUnlocked => isReturnUnlocked;

    public void RegisterChamberZombie(ZombieEnemy z)
    {
        if (z != null && !chamberZombies.Contains(z))
        {
            chamberZombies.Add(z);
        }
    }

    public void NotifyZombieKilled()
    {
        int alive = CountAliveZombies();
        if (alive <= 0 && !isReturnUnlocked)
        {
            isReturnUnlocked = true;
            if (portalRenderer != null) portalRenderer.color = new Color(0.35f, 1f, 0.92f, 1f);
            if (ParticleFXManager.Instance != null) ParticleFXManager.Instance.PlayPortalOpenBurst(transform.position);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayMapUnlockSound();
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowToastNotification("ALL RIFT ZOMBIES SLAIN! ENTER THE GLOWING RETURN PORTAL!", 3.2f);
            }
        }
        else if (alive > 0 && UIManager.Instance != null)
        {
            UIManager.Instance.ShowToastNotification($"ZOMBIE ELIMINATED! {alive} ZOMBIE(S) LEFT IN THE RIFT!", 1.8f);
        }
    }

    private int CountAliveZombies()
    {
        int alive = 0;
        for (int i = 0; i < chamberZombies.Count; i++)
        {
            if (chamberZombies[i] != null && !chamberZombies[i].IsDefeated) alive++;
        }
        return alive;
    }

    private void Awake()
    {
        if (portalRenderer == null) portalRenderer = GetComponent<SpriteRenderer>();
        if (isReturnPortal && portalRenderer != null)
        {
            portalRenderer.color = new Color(0.45f, 0.25f, 0.50f, 0.55f); // Dim locked return rift until zombies die!
        }
    }

    private void Update()
    {
        if (toastCooldown > 0f) toastCooldown -= Time.deltaTime;
        if (reenterCooldown > 0f) reenterCooldown -= Time.deltaTime;
    }

    private void OnTriggerEnter2D(Collider2D col)
    {
        TryWarp(col);
    }

    private void OnTriggerStay2D(Collider2D col)
    {
        TryWarp(col);
    }

    private void TryWarp(Collider2D col)
    {
        if (reenterCooldown > 0f) return;
        if (!col.CompareTag("Player")) return;

        PlayerController pc = col.GetComponent<PlayerController>();
        Rigidbody2D rb = col.GetComponent<Rigidbody2D>();
        if (pc == null) return;

        if (!isReturnPortal)
        {
            if (isCleared || (linkedReturnPortal != null && linkedReturnPortal.IsReturnUnlocked)) return;
            reenterCooldown = 1.5f;

            // Warp Kip into the Zombie Rift Chamber & EQUIP Aether Blaster Gun!
            col.transform.position = destinationPos;
            if (rb != null) rb.linearVelocity = Vector2.zero;
            pc.EquipBlaster(true);

            if (CameraController.Instance != null)
            {
                CameraController.Instance.SetTemporaryBounds(chamberCameraMin, chamberCameraMax, destinationPos);
                CameraController.Instance.Shake(0.32f, 0.22f);
            }
            if (AudioManager.Instance != null) AudioManager.Instance.PlayRiftWarpSound();
            if (ParticleFXManager.Instance != null) ParticleFXManager.Instance.PlayPortalOpenBurst(destinationPos);

            int count = (linkedReturnPortal != null) ? linkedReturnPortal.CountAliveZombies() : 0;
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowToastNotification($"ZOMBIE RIFT! PRESS [F / CLICK] TO SHOOT ALL {count} ZOMBIES!", 3.6f);
            }
            // Mark completed only once all chamber zombies are dead (so dying inside lets Kip re-enter!)
            if (count <= 0)
            {
                isCleared = true;
                if (portalRenderer != null) portalRenderer.color = new Color(0.35f, 0.95f, 0.85f, 0.35f);
            }
        }
        else
        {
            int alive = CountAliveZombies();
            if (alive > 0 && !isReturnUnlocked)
            {
                if (toastCooldown <= 0f)
                {
                    toastCooldown = 2.0f;
                    if (UIManager.Instance != null)
                    {
                        UIManager.Instance.ShowToastNotification($"RIFT SEALED! KILL {alive} MORE ZOMBIE(S) WITH [F / CLICK] TO RETURN!", 2.4f);
                    }
                    if (AudioManager.Instance != null) AudioManager.Instance.PlayImpactSound();
                }
                return;
            }

            reenterCooldown = 1.5f;
            col.transform.position = destinationPos;
            if (rb != null) rb.linearVelocity = Vector2.zero;
            pc.EquipBlaster(false);

            if (CameraController.Instance != null)
            {
                CameraController.Instance.RestoreDefaultBounds(destinationPos);
                CameraController.Instance.Shake(0.26f, 0.18f);
            }
            if (AudioManager.Instance != null) AudioManager.Instance.PlayRiftWarpSound();
            if (ParticleFXManager.Instance != null) ParticleFXManager.Instance.PlayPortalOpenBurst(destinationPos);
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowToastNotification("RETURNED TO THE CAVERN! KEEP PUSHING FORWARD!", 2.4f);
            }
        }
    }
}
