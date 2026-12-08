using System.Collections;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [SerializeField] private int maxHealth = 3;
    [SerializeField] private float invincibilityDuration = 1.2f;
    [SerializeField] private SpriteRenderer spriteRenderer;

    private int currentHealth;
    private int tempDiamondHearts;
    private const int MaxTempDiamondHearts = 2;
    private bool isInvincible;
    private PlayerController playerController;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public int TempDiamondHearts => tempDiamondHearts;

    private void Awake()
    {
        currentHealth = maxHealth;
        tempDiamondHearts = 0;
        playerController = GetComponent<PlayerController>();
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }
    }

    private void Start()
    {
        if (UIManager.Instance != null)
        {
            UIManager.Instance.UpdateHealthUI(currentHealth, maxHealth, tempDiamondHearts);
        }
    }

    public void TakeDamage(int amount, Vector2 sourcePosition)
    {
        if (isInvincible || currentHealth <= 0) return;
        if (GameManager.Instance != null && (GameManager.Instance.IsGamePaused || GameManager.Instance.IsGameOver || GameManager.Instance.IsLevelComplete)) return;

        int remainingDamage = Mathf.Max(1, amount);
        bool absorbedByDiamond = false;
        if (tempDiamondHearts > 0)
        {
            int absorbed = Mathf.Min(tempDiamondHearts, remainingDamage);
            tempDiamondHearts -= absorbed;
            remainingDamage -= absorbed;
            absorbedByDiamond = true;
            if (ParticleFXManager.Instance != null)
            {
                ParticleFXManager.Instance.PlaySparklePickup(transform.position + Vector3.up * 0.4f);
            }
        }

        if (remainingDamage > 0)
        {
            currentHealth -= remainingDamage;
            if (currentHealth < 0) currentHealth = 0;
        }

        if (AudioManager.Instance != null)
        {
            if (absorbedByDiamond && remainingDamage == 0) AudioManager.Instance.PlayImpactSound();
            else AudioManager.Instance.PlayHurtSound();
        }

        if (CameraController.Instance != null)
        {
            CameraController.Instance.Shake(0.25f, 0.35f);
        }

        if (UIManager.Instance != null)
        {
            UIManager.Instance.UpdateHealthUI(currentHealth, maxHealth, tempDiamondHearts);
            if (absorbedByDiamond && remainingDamage == 0)
            {
                UIManager.Instance.ShowToastNotification("TEMPORARY DIAMOND HEART SHATTERED!", 1.8f);
            }
        }

        Vector2 knockbackDir = ((Vector2)transform.position - sourcePosition).normalized * 8f;
        knockbackDir.y = Mathf.Max(knockbackDir.y, 5f);
        if (playerController != null)
        {
            playerController.OnTakeDamage(knockbackDir);
        }

        if (currentHealth <= 0)
        {
            Die();
        }
        else
        {
            StartCoroutine(InvincibilityFlashRoutine());
        }
    }

    public void InstantKill()
    {
        if (currentHealth <= 0) return;
        if (GameManager.Instance != null && (GameManager.Instance.IsGamePaused || GameManager.Instance.IsGameOver || GameManager.Instance.IsLevelComplete)) return;
        currentHealth = 0;
        tempDiamondHearts = 0;
        if (UIManager.Instance != null)
        {
            UIManager.Instance.UpdateHealthUI(currentHealth, maxHealth, tempDiamondHearts);
        }
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayHurtSound();
        }
        Die();
    }

    private void Die()
    {
        RiftPortal.AbortAllActiveChallenges();
        if (ParticleFXManager.Instance != null)
        {
            ParticleFXManager.Instance.PlayDeathBurst(transform.position);
        }
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPlayerDied();
        }
    }

    public void Heal(int amount)
    {
        if (currentHealth <= 0) return;
        currentHealth = Mathf.Min(currentHealth + amount, maxHealth);
        if (UIManager.Instance != null)
        {
            UIManager.Instance.UpdateHealthUI(currentHealth, maxHealth, tempDiamondHearts);
        }
    }

    /// <summary>
    /// Rewards Kip upon completing a Zombie Rift Challenge:
    /// - If missing regular hearts, restores +1 regular heart.
    /// - If already at max hearts, grants +1 Temporary Diamond Heart (shown in diamond color on the HUD!).
    /// Returns true if a Temporary Diamond Heart was granted.
    /// </summary>
    public bool GrantRiftRewardHeart()
    {
        if (currentHealth <= 0) return false;
        if (currentHealth < maxHealth)
        {
            currentHealth = Mathf.Min(currentHealth + 1, maxHealth);
            if (UIManager.Instance != null) UIManager.Instance.UpdateHealthUI(currentHealth, maxHealth, tempDiamondHearts);
            return false;
        }

        tempDiamondHearts = Mathf.Min(tempDiamondHearts + 1, MaxTempDiamondHearts);
        if (ParticleFXManager.Instance != null)
        {
            ParticleFXManager.Instance.PlaySparklePickup(transform.position + Vector3.up * 0.55f);
        }
        if (UIManager.Instance != null)
        {
            UIManager.Instance.UpdateHealthUI(currentHealth, maxHealth, tempDiamondHearts);
        }
        return true;
    }

    public void Respawn(Vector3 checkpointPos)
    {
        StopAllCoroutines();
        RiftPortal.AbortAllActiveChallenges();
        MovingPlatform.DetachAllPlayers();
        CrumblingPlatform.ResetAllImmediate();
        FinalBoss.ResetAllOnPlayerRespawn();
        BossBarrierWall.HandlePlayerRespawn(checkpointPos);
        currentHealth = maxHealth;
        tempDiamondHearts = 0;
        isInvincible = false;
        if (spriteRenderer != null)
        {
            spriteRenderer.color = Color.white;
        }
        if (playerController != null)
        {
            playerController.ResetState(checkpointPos);
            playerController.EquipBlaster(false);
        }
        if (CameraController.Instance != null)
        {
            CameraController.Instance.RestoreDefaultBounds(checkpointPos);
        }
        if (UIManager.Instance != null)
        {
            UIManager.Instance.UpdateHealthUI(currentHealth, maxHealth, tempDiamondHearts);
        }
        StartCoroutine(InvincibilityFlashRoutine());
    }

    private IEnumerator InvincibilityFlashRoutine()
    {
        isInvincible = true;
        float elapsed = 0f;
        float flashInterval = 0.1f;

        while (elapsed < invincibilityDuration)
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.color = new Color(1f, 0.4f, 0.4f, 0.5f);
            }
            yield return new WaitForSeconds(flashInterval);
            if (spriteRenderer != null)
            {
                spriteRenderer.color = Color.white;
            }
            yield return new WaitForSeconds(flashInterval);
            elapsed += flashInterval * 2f;
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.color = Color.white;
        }
        isInvincible = false;
    }
}
