using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 8.5f;
    [SerializeField] private float acceleration = 65f;
    [SerializeField] private float deceleration = 75f;

    [Header("Jump Settings")]
    [SerializeField] private float jumpForce = 14.5f;
    [SerializeField] private float doubleJumpForce = 13.8f;
    [SerializeField] private float fallMultiplier = 3.2f;
    [SerializeField] private float lowJumpMultiplier = 2.2f;
    [SerializeField] private float coyoteTime = 0.12f;
    [SerializeField] private float jumpBufferTime = 0.12f;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private Transform groundCheckPoint;
    [SerializeField] private Vector2 groundCheckSize = new Vector2(0.55f, 0.16f);

    [Header("Abilities")]
    [SerializeField] private bool canDoubleJump = false;
    [SerializeField] private bool canDoubleDash = false;
    [SerializeField] private bool canFly = false;
    [SerializeField] private float maxFlightFuel = 2.4f;
    [SerializeField] private float flightLiftSpeed = 7.4f;

    [Header("Aether Blaster Gun (Zombie Rift Chambers)")]
    [SerializeField] private SpriteRenderer blasterRenderer;
    [SerializeField] private Sprite blasterBoltSprite;
    [SerializeField] private float fireCooldown = 0.22f;

    [Header("Signature Move: Air Dash")]
    [SerializeField] private float dashSpeed = 20f;
    [SerializeField] private float dashDuration = 0.22f;
    [SerializeField] private float dashCooldown = 0.75f;
    [SerializeField] private bool canAirDash = true;

    [Header("Visuals & Animation")]
    [SerializeField] private Transform visualTransform;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Animator animator;
    [SerializeField] private Sprite idleSprite;
    [SerializeField] private Sprite idleSprite2;
    [SerializeField] private Sprite runSprite;
    [SerializeField] private Sprite runSprite2;
    [SerializeField] private Sprite jumpSprite;
    [SerializeField] private Sprite fallSprite;
    [SerializeField] private Sprite hurtSprite;
    [SerializeField] private Sprite dashSprite;
    [SerializeField] private Sprite[] deathFrames;
    [SerializeField] private float squashReturnSpeed = 14f;

    private Rigidbody2D rb;
    private bool isGrounded;
    private bool wasGrounded = true;
    private float spawnSilenceTimer = 0.55f;
    private float airTime = 0f;
    private float horizontalInput;
    private float coyoteCounter;
    private float jumpBufferCounter;
    private bool isDashing;
    private float dashTimer;
    private float dashTrailTimer;
    private float dashCooldownCounter;
    private int airDashesUsed;
    private bool hasDoubleJumped;
    private float flightFuel;
    private bool isFlying;
    private float flightSoundTimer;
    private bool hasBlasterEquipped;
    private float fireTimer;
    private float blasterRecoil;
    private float blasterBobTimer;
    private SpriteRenderer muzzleFlashRenderer;
    private Texture2D muzzleFlashTex;
    private Sprite muzzleFlashSprite;
    private float muzzleFlashTimer;
    private float jumpLockoutTimer;
    private float bounceLockTimer;
    private bool ignoreLowJumpGravity;
    private float initialGravityScale = 3f;
    private RigidbodyConstraints2D initialConstraints = RigidbodyConstraints2D.FreezeRotation;
    private int facingDirection = 1;
    private Vector2 dashDirection = Vector2.right;
    private readonly HashSet<WindZone2D> activeWindZones = new HashSet<WindZone2D>();
    private Vector2 activeWindForce = Vector2.zero;
    private float activeWindMaxPush = 6.5f;
    private float windClearTimer = 0f;
    private float afterimageTimer = 0f;
    private bool isHurt;
    private bool isPlayingFinalDeath;
    private bool useDemoInput;
    private float demoMoveX;
    private bool demoJumpQueued;
    private bool demoJumpHeld;
    private bool demoDashQueued;
    private Vector3 baseVisualScale = Vector3.one;

    public void SetDemoInput(bool active, float moveX = 0f, bool jumpPressed = false, bool jumpHeld = false, bool dashPressed = false)
    {
        useDemoInput = active;
        demoMoveX = moveX;
        if (jumpPressed) demoJumpQueued = true;
        demoJumpHeld = jumpHeld;
        if (dashPressed) demoDashQueued = true;
    }
    private float animTimer;
    private float steamPuffTimer;
    private float footstepDustTimer;

    private static readonly int AnimSpeedHash = Animator.StringToHash("Speed");
    private static readonly int AnimGroundedHash = Animator.StringToHash("IsGrounded");
    private static readonly int AnimVelYHash = Animator.StringToHash("VerticalVelocity");
    private static readonly int AnimDashingHash = Animator.StringToHash("IsDashing");
    private static readonly int AnimHurtHash = Animator.StringToHash("IsHurt");

    public bool IsDashing => isDashing;
    public bool IsGrounded => isGrounded;
    public bool HasDoubleJump => canDoubleJump;
    public bool CanDoubleDash => canDoubleDash;
    public int MaxAirDashes => canDoubleDash ? 2 : 1;
    public int RemainingAirDashes => Mathf.Max(0, MaxAirDashes - airDashesUsed);
    public bool CanFly => canFly;
    public bool IsFlying => isFlying;
    public float FlightFuelProgress => (maxFlightFuel > 0.01f) ? Mathf.Clamp01(flightFuel / maxFlightFuel) : 0f;
    public bool HasBlasterEquipped => hasBlasterEquipped;
    public float DashCooldownProgress => Mathf.Clamp01(1f - (dashCooldownCounter / dashCooldown));

    public void EquipBlaster(bool equipped)
    {
        hasBlasterEquipped = equipped;
        if (blasterRenderer != null) blasterRenderer.enabled = equipped;
        if (UIManager.Instance != null) UIManager.Instance.SetBlasterEquippedUI(equipped);
    }

    public void UnlockDoubleJump()
    {
        canDoubleJump = true;
        hasDoubleJumped = false;
    }

    public void LockDoubleJump()
    {
        canDoubleJump = false;
        hasDoubleJumped = false;
    }

    private void Awake()
    {
        // Always start with Double Jump strictly disabled until the Special Orange Gem is collected
        canDoubleJump = false;
        hasDoubleJumped = false;
        wasGrounded = true;
        spawnSilenceTimer = 0.55f;
        airTime = 0f;
        flightFuel = maxFlightFuel;
        hasBlasterEquipped = false;
        if (blasterRenderer != null) blasterRenderer.enabled = false;
        rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            // Interpolate physics transforms so high-refresh camera tracking never double-blurs Kip while running
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            initialGravityScale = rb.gravityScale;
            initialConstraints = rb.constraints;
        }
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }
        if (visualTransform == null && spriteRenderer != null)
        {
            visualTransform = spriteRenderer.transform;
        }
        if (visualTransform != null)
        {
            baseVisualScale = visualTransform.localScale;
        }
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }
    }

    private void Update()
    {
        if (isPlayingFinalDeath) return;
        if (UIManager.Instance != null && UIManager.Instance.IsTitleScreenVisible) return;
        if (GameManager.Instance != null && (GameManager.Instance.IsGamePaused || GameManager.Instance.IsLevelComplete || GameManager.Instance.IsGameOver)) return;
        if (isHurt)
        {
            UpdateAnimatorParameters();
            return;
        }

        ReadInput();
        UpdateTimers();
        HandleJumpBuffer();
        HandleDash();
        UpdateSquashAndStretch();
        UpdateSpriteVisuals();
        UpdateAnimatorParameters();
    }

    private void FixedUpdate()
    {
        if (isPlayingFinalDeath) return;
        if (UIManager.Instance != null && UIManager.Instance.IsTitleScreenVisible) return;
        if (GameManager.Instance != null && (GameManager.Instance.IsGamePaused || GameManager.Instance.IsLevelComplete || GameManager.Instance.IsGameOver))
        {
            if (GameManager.Instance.IsLevelComplete || GameManager.Instance.IsGameOver)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            }
            return;
        }

        CheckGround();

        if (isDashing)
        {
            PerformDashMovement();
            return;
        }

        if (isHurt) return;

        ApplyHorizontalMovement();
        ApplyCustomGravity();
    }

    private void ReadInput()
    {
        if (useDemoInput)
        {
            horizontalInput = demoMoveX;
            if (demoJumpQueued)
            {
                jumpBufferCounter = jumpBufferTime;
                demoJumpQueued = false;
            }
            if (demoDashQueued)
            {
                TriggerDash();
                demoDashQueued = false;
            }
            if (horizontalInput > 0.05f) facingDirection = 1;
            else if (horizontalInput < -0.05f) facingDirection = -1;
            return;
        }

        horizontalInput = 0f;
        bool pointerOverUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        bool mouseShoot = !pointerOverUI && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        bool keyShoot = false;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) horizontalInput -= 1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) horizontalInput += 1f;

            if (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.wKey.wasPressedThisFrame || Keyboard.current.upArrowKey.wasPressedThisFrame)
            {
                jumpBufferCounter = jumpBufferTime;
            }

            if (Keyboard.current.leftShiftKey.wasPressedThisFrame || Keyboard.current.rightShiftKey.wasPressedThisFrame || Keyboard.current.jKey.wasPressedThisFrame)
            {
                TriggerDash();
            }

            keyShoot = Keyboard.current.fKey.wasPressedThisFrame || Keyboard.current.kKey.wasPressedThisFrame;
        }
#if ENABLE_LEGACY_INPUT_MANAGER
        else
        {
            horizontalInput = Input.GetAxisRaw("Horizontal");
            if (Input.GetButtonDown("Jump") || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
            {
                jumpBufferCounter = jumpBufferTime;
            }
            if (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift) || Input.GetKeyDown(KeyCode.J))
            {
                TriggerDash();
            }
            if (!mouseShoot && !pointerOverUI && Input.GetMouseButtonDown(0)) mouseShoot = true;
            keyShoot = Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.K);
        }
#endif

        if ((keyShoot || mouseShoot) && hasBlasterEquipped)
        {
            FireBlaster(mouseShoot);
        }

        if (horizontalInput > 0.05f) facingDirection = 1;
        else if (horizontalInput < -0.05f) facingDirection = -1;
    }

    public void RegisterWindZone(WindZone2D zone)
    {
        if (zone != null) activeWindZones.Add(zone);
        RecalculateWindFromZones();
    }

    public void UnregisterWindZone(WindZone2D zone)
    {
        if (zone != null) activeWindZones.Remove(zone);
        RecalculateWindFromZones();
    }

    private void RecalculateWindFromZones()
    {
        activeWindZones.RemoveWhere(z => z == null || !z.isActiveAndEnabled);
        if (activeWindZones.Count == 0)
        {
            if (windClearTimer <= 0f) activeWindForce = Vector2.zero;
            return;
        }

        Vector2 sum = Vector2.zero;
        float maxPush = 0f;
        foreach (WindZone2D z in activeWindZones)
        {
            sum += z.WindForce;
            if (z.MaxWindPushSpeed > maxPush) maxPush = z.MaxWindPushSpeed;
        }
        activeWindForce = sum;
        activeWindMaxPush = maxPush > 0.1f ? maxPush : 6.5f;
    }

    public void SetActiveWind(Vector2 windForce, float maxPush)
    {
        activeWindForce = windForce;
        activeWindMaxPush = maxPush;
        windClearTimer = 0.10f;
    }

    public void ClearActiveWind()
    {
        activeWindZones.Clear();
        activeWindForce = Vector2.zero;
        windClearTimer = 0f;
    }

    private void OnDisable()
    {
        activeWindZones.Clear();
    }

    private void OnDestroy()
    {
        if (muzzleFlashSprite != null) Destroy(muzzleFlashSprite);
        if (muzzleFlashTex != null) Destroy(muzzleFlashTex);
    }

    public void CancelDash()
    {
        isDashing = false;
        dashTimer = 0f;
    }

    private void SpawnDashAfterimage()
    {
        if (spriteRenderer == null || spriteRenderer.sprite == null) return;
        GameObject ghost = new GameObject("DashAfterimage");
        ghost.transform.position = spriteRenderer.transform.position;
        ghost.transform.localScale = spriteRenderer.transform.lossyScale;
        SpriteRenderer gsr = ghost.AddComponent<SpriteRenderer>();
        gsr.sprite = spriteRenderer.sprite;
        gsr.flipX = spriteRenderer.flipX;
        gsr.sortingOrder = spriteRenderer.sortingOrder - 1;
        gsr.color = (canDoubleDash && airDashesUsed >= 2)
            ? new Color(1f, 0.85f, 0.25f, 0.65f)
            : new Color(0.18f, 0.95f, 1f, 0.62f);
        StartCoroutine(FadeAfterimageRoutine(gsr, 0.18f));
    }

    private IEnumerator FadeAfterimageRoutine(SpriteRenderer gsr, float dur)
    {
        float e = 0f;
        Color startCol = gsr.color;
        while (e < dur && gsr != null)
        {
            float t = e / dur;
            gsr.color = new Color(startCol.r, startCol.g, startCol.b, Mathf.Lerp(startCol.a, 0f, t));
            e += Time.deltaTime;
            yield return null;
        }
        if (gsr != null) Destroy(gsr.gameObject);
    }

    private void UpdateTimers()
    {
        if (jumpLockoutTimer > 0f)
        {
            jumpLockoutTimer -= Time.deltaTime;
        }
        if (bounceLockTimer > 0f)
        {
            bounceLockTimer -= Time.deltaTime;
        }
        if (spawnSilenceTimer > 0f)
        {
            spawnSilenceTimer -= Time.deltaTime;
        }

        if (isGrounded)
        {
            coyoteCounter = coyoteTime;
            airDashesUsed = 0;
            hasDoubleJumped = false;
            airTime = 0f;
            isFlying = false;
            if (canFly)
            {
                flightFuel = Mathf.MoveTowards(flightFuel, maxFlightFuel, maxFlightFuel * 1.4f * Time.deltaTime);
            }
        }
        else
        {
            coyoteCounter -= Time.deltaTime;
            airTime += Time.deltaTime;
        }

        if (fireTimer > 0f) fireTimer -= Time.deltaTime;
        if (activeWindZones.Count > 0)
        {
            RecalculateWindFromZones();
        }
        else if (windClearTimer > 0f)
        {
            windClearTimer -= Time.deltaTime;
            if (windClearTimer <= 0f) activeWindForce = Vector2.zero;
        }
        if (blasterRecoil > 0f) blasterRecoil = Mathf.MoveTowards(blasterRecoil, 0f, Time.deltaTime * 6.5f);
        if (muzzleFlashTimer > 0f)
        {
            muzzleFlashTimer -= Time.deltaTime;
            if (muzzleFlashRenderer != null)
            {
                float t = Mathf.Clamp01(muzzleFlashTimer / 0.085f);
                muzzleFlashRenderer.enabled = (t > 0.01f);
                muzzleFlashRenderer.transform.localScale = Vector3.one * Mathf.Lerp(1.35f, 0.65f, 1f - t);
                muzzleFlashRenderer.color = new Color(0.75f, 1f, 1f, t);
            }
        }
        blasterBobTimer += Time.deltaTime * (Mathf.Abs(horizontalInput) > 0.1f && isGrounded ? 12f : 3.2f);
        if (flightSoundTimer > 0f) flightSoundTimer -= Time.deltaTime;

        jumpBufferCounter -= Time.deltaTime;
        dashCooldownCounter -= Time.deltaTime;
        animTimer += Time.deltaTime;

        steamPuffTimer -= Time.deltaTime;
        if (steamPuffTimer <= 0f && !isDashing && ParticleFXManager.Instance != null)
        {
            steamPuffTimer = Mathf.Abs(horizontalInput) > 0.1f ? 0.38f : 0.75f;
            Vector3 packPos = transform.position + new Vector3(-facingDirection * 0.38f, 0.26f, 0f);
            ParticleFXManager.Instance.EmitSteamPackPuff(packPos);
        }

        if (footstepDustTimer > 0f)
        {
            footstepDustTimer -= Time.deltaTime;
        }
    }

    private void CheckGround()
    {
        Vector2 checkPos = groundCheckPoint != null ? (Vector2)groundCheckPoint.position : (Vector2)transform.position + Vector2.down * 0.84f;
        Collider2D[] hits = Physics2D.OverlapBoxAll(checkPos, groundCheckSize, 0f, groundLayer);

        bool groundedNow = false;
        if (jumpLockoutTimer <= 0f)
        {
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i];
                if (col != null && col.gameObject != gameObject && !col.isTrigger)
                {
                    groundedNow = true;
                    break;
                }
            }
        }
        isGrounded = groundedNow;
        if (isGrounded)
        {
            ignoreLowJumpGravity = false;
        }

        if (isGrounded && !wasGrounded && rb.linearVelocity.y <= 3.5f && spawnSilenceTimer <= 0f && airTime >= 0.12f)
        {
            ApplySquash(1.15f, 0.85f);
            if (ParticleFXManager.Instance != null)
            {
                ParticleFXManager.Instance.PlayLandingDust(checkPos);
            }
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayLandSound();
            }
        }

        wasGrounded = isGrounded;
    }

    private void HandleJumpBuffer()
    {
        if (jumpBufferCounter > 0f && !isDashing)
        {
            if (coyoteCounter > 0f)
            {
                ExecuteJump();
            }
            else if (canDoubleJump && !hasDoubleJumped)
            {
                ExecuteDoubleJump();
            }
        }
    }

    private void ExecuteDoubleJump()
    {
        hasDoubleJumped = true;
        jumpBufferCounter = 0f;
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, doubleJumpForce);
        ApplySquash(0.86f, 1.18f);

        if (ParticleFXManager.Instance != null)
        {
            Vector3 feetPos = groundCheckPoint != null ? groundCheckPoint.position : transform.position + Vector3.down * 0.75f;
            ParticleFXManager.Instance.PlayDoubleJumpBurst(feetPos);
        }
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayJumpSound();
        }
    }

    private void ExecuteJump()
    {
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
        jumpBufferCounter = 0f;
        coyoteCounter = 0f;
        jumpLockoutTimer = 0.15f;
        isGrounded = false;
        ApplySquash(0.90f, 1.12f);

        if (ParticleFXManager.Instance != null)
        {
            Vector3 dustPos = groundCheckPoint != null ? groundCheckPoint.position : transform.position + Vector3.down * 0.8f;
            ParticleFXManager.Instance.PlayJumpDust(dustPos);
        }
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayJumpSound();
        }
    }

    private void TriggerDash()
    {
        if (isDashing) return;
        // Allow immediate 2nd mid-air dash in Level 2 & 3 (Double Dash!) while still respecting cooldown on ground/single dash!
        if (!isGrounded)
        {
            if (!canAirDash || airDashesUsed >= MaxAirDashes) return;
            if (airDashesUsed == 0 && dashCooldownCounter > 0f) return;
        }
        else
        {
            if (dashCooldownCounter > 0f) return;
        }

        isDashing = true;
        dashTimer = dashDuration;
        dashTrailTimer = 0f;
        dashCooldownCounter = canDoubleDash ? (dashCooldown * 0.65f) : dashCooldown;
        dashDirection = new Vector2(facingDirection, 0f);
        ApplySquash(1.20f, 0.82f);

        if (!isGrounded)
        {
            airDashesUsed++;
        }

        if (ParticleFXManager.Instance != null)
        {
            ParticleFXManager.Instance.PlayDashEffect(transform.position, facingDirection);
        }
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayDashSound();
        }
        if (CameraController.Instance != null)
        {
            CameraController.Instance.Shake(0.12f, 0.14f);
        }
    }

    private void EnsureMuzzleFlashVisual()
    {
        if (muzzleFlashRenderer != null || blasterRenderer == null) return;

        GameObject mfGo = new GameObject("BlasterMuzzleFlash");
        mfGo.transform.SetParent(blasterRenderer.transform);
        mfGo.transform.localPosition = new Vector3(0.72f, 0.08f, 0f);
        muzzleFlashRenderer = mfGo.AddComponent<SpriteRenderer>();
        muzzleFlashRenderer.sortingOrder = 14;
        muzzleFlashRenderer.enabled = false;

        // Crisp procedural glowing cyan-white 6-point plasma muzzle burst sprite!
        int sz = 32;
        Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        float c = (sz - 1) * 0.5f;
        for (int y = 0; y < sz; y++)
        {
            for (int x = 0; x < sz; x++)
            {
                float dx = (x - c) / c;
                float dy = (y - c) / c;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float ang = Mathf.Atan2(dy, dx);
                float rays = 0.65f + 0.35f * Mathf.Abs(Mathf.Cos(ang * 3f));
                float alpha = Mathf.Clamp01(1f - r / rays);
                if (alpha > 0.08f)
                {
                    Color col = Color.Lerp(new Color(0.15f, 0.95f, 1f, alpha), new Color(1f, 1f, 0.92f, alpha), Mathf.Clamp01(1f - r * 1.4f));
                    tex.SetPixel(x, y, col);
                }
                else
                {
                    tex.SetPixel(x, y, Color.clear);
                }
            }
        }
        tex.Apply();
        muzzleFlashTex = tex;
        muzzleFlashSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 64f);
        muzzleFlashRenderer.sprite = muzzleFlashSprite;
    }

    public void FireBlaster(bool aimAtMouse = false, Vector2? explicitDir = null)
    {
        if (!hasBlasterEquipped || fireTimer > 0f) return;
        fireTimer = fireCooldown;
        blasterRecoil = 1.0f;

        // Compute smart aim direction: Mouse cursor on Left-Click, or directional W/Up angle with F/K!
        Vector2 aimDir = new Vector2(facingDirection, 0f);
        if (explicitDir.HasValue && explicitDir.Value.sqrMagnitude > 0.01f)
        {
            aimDir = explicitDir.Value.normalized;
            if (Mathf.Abs(aimDir.x) > 0.05f) facingDirection = aimDir.x >= 0f ? 1 : -1;
        }
        else if (aimAtMouse && Camera.main != null && Mouse.current != null)
        {
            Vector2 mScreen = Mouse.current.position.ReadValue();
            Vector3 mWorld = Camera.main.ScreenToWorldPoint(new Vector3(mScreen.x, mScreen.y, -Camera.main.transform.position.z));
            Vector2 delta = (Vector2)(mWorld - transform.position);
            if (delta.sqrMagnitude > 0.04f)
            {
                aimDir = delta.normalized;
                if (Mathf.Abs(aimDir.x) > 0.05f) facingDirection = aimDir.x >= 0f ? 1 : -1;
            }
        }
        else if (Keyboard.current != null && (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed))
        {
            aimDir = new Vector2(facingDirection * 0.78f, 0.62f).normalized;
        }

        EnsureMuzzleFlashVisual();
        if (muzzleFlashRenderer != null)
        {
            muzzleFlashRenderer.transform.localPosition = new Vector3(facingDirection * 0.68f, 0.08f, 0f);
            muzzleFlashRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 90f));
            muzzleFlashRenderer.enabled = true;
            muzzleFlashTimer = 0.085f;
        }

        // Fire plasma bolt cleanly from the exact barrel tip of Kip's held pistol!
        Vector3 muzzle = (blasterRenderer != null)
            ? blasterRenderer.transform.position + new Vector3(aimDir.x * 0.42f, aimDir.y * 0.35f + 0.05f, 0f)
            : transform.position + new Vector3(aimDir.x * 0.62f, aimDir.y * 0.45f - 0.16f, 0f);

        GameObject boltGo = new GameObject("AetherBlasterBolt");
        boltGo.transform.position = muzzle;
        boltGo.transform.localScale = new Vector3(0.78f, 0.78f, 1f);
        float angle = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg;
        if (aimDir.x < 0f) angle += 180f;
        boltGo.transform.rotation = Quaternion.Euler(0f, 0f, angle);

        SpriteRenderer bsr = boltGo.AddComponent<SpriteRenderer>();
        bsr.sortingOrder = 13;
        boltGo.AddComponent<Rigidbody2D>();
        CircleCollider2D col = boltGo.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.34f;

        PlayerBlasterBolt bolt = boltGo.AddComponent<PlayerBlasterBolt>();
        bolt.Launch(aimDir, 23f, blasterBoltSprite, 1);

        if (AudioManager.Instance != null) AudioManager.Instance.PlayGunShootSound();
        if (ParticleFXManager.Instance != null) ParticleFXManager.Instance.EmitDashTrail(muzzle);
        if (CameraController.Instance != null) CameraController.Instance.Shake(0.06f, 0.07f);
        ApplySquash(0.94f, 1.05f);
    }

    private void HandleDash()
    {
        if (!isDashing) return;

        dashTimer -= Time.deltaTime;
        dashTrailTimer -= Time.deltaTime;
        afterimageTimer -= Time.deltaTime;
        if (afterimageTimer <= 0f)
        {
            afterimageTimer = 0.045f;
            SpawnDashAfterimage();
        }
        if (dashTrailTimer <= 0f)
        {
            dashTrailTimer = 0.025f;
            if (ParticleFXManager.Instance != null)
            {
                ParticleFXManager.Instance.EmitDashTrail(transform.position);
            }
        }

        if (dashTimer <= 0f)
        {
            isDashing = false;
            rb.linearVelocity = new Vector2(dashDirection.x * moveSpeed, 0f);
        }
    }

    private void PerformDashMovement()
    {
        rb.linearVelocity = dashDirection * dashSpeed;
    }

    private void ApplyHorizontalMovement()
    {
        // Preserve knock-away launch momentum briefly after bouncing off the Final Boss's head
        if (bounceLockTimer > 0f) return;

        // Genuine physical Wind Gale resistance/push (headwinds truly push Kip back & slow forward runs!)
        float windOffsetX = Mathf.Clamp(activeWindForce.x * 0.24f, -activeWindMaxPush, activeWindMaxPush);
        float targetSpeed = horizontalInput * moveSpeed + windOffsetX;
        float accelRate = (Mathf.Abs(horizontalInput) > 0.01f) ? acceleration : (Mathf.Abs(windOffsetX) > 0.2f ? 28f : deceleration);
        float newSpeed = Mathf.MoveTowards(rb.linearVelocity.x, targetSpeed, accelRate * Time.fixedDeltaTime);
        rb.linearVelocity = new Vector2(newSpeed, rb.linearVelocity.y);

        if (isGrounded && Mathf.Abs(horizontalInput) > 0.1f && footstepDustTimer <= 0f && ParticleFXManager.Instance != null)
        {
            footstepDustTimer = 0.17f;
            Vector3 dustPos = (groundCheckPoint != null ? groundCheckPoint.position : transform.position + Vector3.down * 0.8f)
                + new Vector3(-facingDirection * 0.25f, 0.04f, 0f);
            ParticleFXManager.Instance.EmitFootstepDust(dustPos);
        }
    }

    private void ApplyCustomGravity()
    {
        // Genuine physical Thermal Wind Updraft lift (overrides gravity so updrafts actually launch Kip upward!)
        if (activeWindForce.y > 0.5f)
        {
            float targetUpY = Mathf.Clamp(activeWindForce.y * 0.52f, 5.5f, 10.5f);
            float liftedY = Mathf.MoveTowards(rb.linearVelocity.y, targetUpY, 62f * Time.fixedDeltaTime);
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, liftedY);
            return;
        }

        // Level 3 Propeller Flight: Only waits until near apex/descent (vy <= 2.2) to engage, then lifts smoothly to full flightLiftSpeed while held!
        if (canFly && !isGrounded && airTime >= 0.20f && (isFlying || rb.linearVelocity.y <= 2.2f) && IsJumpHeld() && flightFuel > 0.02f)
        {
            isFlying = true;
            ignoreLowJumpGravity = false;
            flightFuel = Mathf.Max(0f, flightFuel - Time.fixedDeltaTime);
            float liftY = Mathf.MoveTowards(rb.linearVelocity.y, flightLiftSpeed, 42f * Time.fixedDeltaTime);
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, liftY);

            if (ParticleFXManager.Instance != null && Random.value < 0.45f)
            {
                Vector3 packPos = transform.position + new Vector3(-facingDirection * 0.36f, -0.10f, 0f);
                ParticleFXManager.Instance.EmitSteamPackPuff(packPos);
                ParticleFXManager.Instance.EmitDashTrail(packPos);
            }
            if (flightSoundTimer <= 0f && AudioManager.Instance != null)
            {
                flightSoundTimer = 0.20f;
                AudioManager.Instance.PlayFlightPulseSound();
            }
            return;
        }

        isFlying = false;
        if (rb.linearVelocity.y <= 0f)
        {
            ignoreLowJumpGravity = false;
        }

        if (rb.linearVelocity.y < 0f)
        {
            rb.linearVelocity += Vector2.up * Physics2D.gravity.y * (fallMultiplier - 1f) * Time.fixedDeltaTime;
        }
        else if (rb.linearVelocity.y > 0f && !IsJumpHeld() && !ignoreLowJumpGravity)
        {
            rb.linearVelocity += Vector2.up * Physics2D.gravity.y * (lowJumpMultiplier - 1f) * Time.fixedDeltaTime;
        }
    }

    private bool IsJumpHeld()
    {
        if (useDemoInput) return demoJumpHeld;
        if (Keyboard.current != null)
        {
            return Keyboard.current.spaceKey.isPressed || Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed;
        }
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetButton("Jump") || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
#else
        return false;
#endif
    }

    private void ApplySquash(float xMult, float yMult)
    {
        if (visualTransform != null && visualTransform != transform)
        {
            visualTransform.localScale = new Vector3(baseVisualScale.x * xMult, baseVisualScale.y * yMult, baseVisualScale.z);
        }
    }

    private void UpdateSquashAndStretch()
    {
        if (visualTransform != null && visualTransform != transform)
        {
            visualTransform.localScale = Vector3.Lerp(visualTransform.localScale, baseVisualScale, squashReturnSpeed * Time.deltaTime);
        }
    }

    private void UpdateSpriteVisuals()
    {
        if (spriteRenderer == null) return;

        spriteRenderer.flipX = (facingDirection < 0);

        if (blasterRenderer != null)
        {
            blasterRenderer.flipX = (facingDirection < 0);
            float kickBack = blasterRecoil * 0.18f;
            float runBob = Mathf.Sin(blasterBobTimer) * (Mathf.Abs(horizontalInput) > 0.1f && isGrounded ? 0.045f : 0.015f);
            // Realistic brass-gauntlet hand placement (right at Kip's outstretched hand!) + crisp recoil kickback & muzzle climb!
            blasterRenderer.transform.localPosition = new Vector3(facingDirection * (0.42f - kickBack), -0.34f + runBob + blasterRecoil * 0.05f, 0f);
            blasterRenderer.transform.localScale = new Vector3(0.56f, 0.56f, 1f);
            blasterRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, facingDirection * (blasterRecoil * 24f));
            blasterRenderer.color = Color.Lerp(Color.white, new Color(0.68f, 1f, 1f, 1f), blasterRecoil);
        }

        // If an Animator controller is actively driving sprites, let it handle frame swapping
        if (animator != null && animator.runtimeAnimatorController != null) return;

        if (isDashing)
        {
            if (dashSprite != null) spriteRenderer.sprite = dashSprite;
            return;
        }

        if (isGrounded)
        {
            if (Mathf.Abs(horizontalInput) > 0.1f)
            {
                bool useSecond = ((int)(animTimer * 10f) % 2) == 1;
                spriteRenderer.sprite = (useSecond && runSprite2 != null) ? runSprite2 : runSprite;
            }
            else
            {
                bool useSecond = ((int)(animTimer * 2.5f) % 2) == 1;
                spriteRenderer.sprite = (useSecond && idleSprite2 != null) ? idleSprite2 : idleSprite;
            }
        }
        else
        {
            if (rb.linearVelocity.y > 0.5f)
            {
                if (jumpSprite != null) spriteRenderer.sprite = jumpSprite;
            }
            else
            {
                if (fallSprite != null) spriteRenderer.sprite = fallSprite;
            }
        }
    }

    private void UpdateAnimatorParameters()
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;

        animator.SetFloat(AnimSpeedHash, Mathf.Abs(horizontalInput));
        animator.SetBool(AnimGroundedHash, isGrounded);
        animator.SetFloat(AnimVelYHash, rb.linearVelocity.y);
        animator.SetBool(AnimDashingHash, isDashing);
        animator.SetBool(AnimHurtHash, isHurt);
    }

    public void OnTakeDamage(Vector2 knockbackDir, float duration = 0.35f)
    {
        if (isHurt) return;
        StartCoroutine(HurtRoutine(knockbackDir, duration));
    }

    private IEnumerator HurtRoutine(Vector2 knockbackDir, float duration)
    {
        isHurt = true;
        isDashing = false;
        rb.linearVelocity = knockbackDir;
        ApplySquash(1.18f, 0.82f);

        if (hurtSprite != null && spriteRenderer != null && (animator == null || animator.runtimeAnimatorController == null))
        {
            spriteRenderer.sprite = hurtSprite;
        }

        yield return new WaitForSeconds(duration);
        isHurt = false;
    }

    /// <summary>
    /// Dramatic 6-frame final defeat animation played when Kip loses all 3 lives before level reset.
    /// </summary>
    public IEnumerator PlayFinalDeathAnimation()
    {
        isPlayingFinalDeath = true;
        isDashing = false;
        isHurt = true;

        // Disable Animator so Idle/Hurt transitions never override our 6-frame collapse sequence!
        if (animator != null) animator.enabled = false;

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            // If Kip died by falling into the deep abyss, bring Kip cleanly into lower-center camera view so the player sees the entire death animation!
            Camera cam = Camera.main;
            if (cam != null && transform.position.y < cam.transform.position.y - 4.2f)
            {
                transform.position = new Vector3(transform.position.x, cam.transform.position.y - 2.1f, transform.position.z);
                rb.gravityScale = 0f;
                rb.bodyType = RigidbodyType2D.Kinematic;
            }
            else
            {
                rb.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;
            }
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.color = Color.white;
        }
        if (visualTransform != null && visualTransform != transform)
        {
            visualTransform.localScale = baseVisualScale;
        }

        float[] frameDurations = { 0.30f, 0.32f, 0.36f, 0.38f, 0.44f, 0.72f };
        int count = (deathFrames != null && deathFrames.Length > 0) ? deathFrames.Length : 6;

        for (int i = 0; i < count; i++)
        {
            if (spriteRenderer != null && deathFrames != null && i < deathFrames.Length && deathFrames[i] != null)
            {
                spriteRenderer.sprite = deathFrames[i];
            }

            // Dramatic synced FX on each beat of Kip's collapse!
            if (i == 0)
            {
                ApplySquash(1.16f, 0.86f);
                if (ParticleFXManager.Instance != null)
                {
                    ParticleFXManager.Instance.PlayDeathBurst(transform.position);
                    ParticleFXManager.Instance.EmitBossEmber(transform.position + Vector3.up * 0.25f);
                }
            }
            else if (i == 1)
            {
                if (ParticleFXManager.Instance != null)
                {
                    Vector3 pack = transform.position + new Vector3(-facingDirection * 0.35f, 0.35f, 0f);
                    ParticleFXManager.Instance.EmitSteamPackPuff(pack);
                    ParticleFXManager.Instance.EmitSteamPackPuff(pack + Vector3.up * 0.15f);
                }
            }
            else if (i == 2)
            {
                if (ParticleFXManager.Instance != null)
                {
                    ParticleFXManager.Instance.PlayLandingDust(transform.position + Vector3.down * 0.65f);
                }
            }
            else if (i == 3)
            {
                if (ParticleFXManager.Instance != null)
                {
                    ParticleFXManager.Instance.EmitRubbleDust(transform.position + Vector3.down * 0.55f);
                    ParticleFXManager.Instance.PlaySparklePickup(transform.position + Vector3.up * 0.35f);
                }
                if (CameraController.Instance != null)
                {
                    CameraController.Instance.Shake(0.18f, 0.16f);
                }
            }
            else if (i == 4)
            {
                if (ParticleFXManager.Instance != null)
                {
                    ParticleFXManager.Instance.PlaySparklePickup(transform.position + Vector3.up * 0.15f);
                }
            }

            float wait = (i < frameDurations.Length) ? frameDurations[i] : 0.35f;
            float elapsed = 0f;
            while (elapsed < wait)
            {
                if (visualTransform != null && visualTransform != transform)
                {
                    visualTransform.localScale = Vector3.Lerp(visualTransform.localScale, baseVisualScale, 10f * Time.deltaTime);
                }
                if (i == count - 1 && spriteRenderer != null)
                {
                    float fadeT = Mathf.Clamp01(elapsed / wait);
                    spriteRenderer.color = Color.Lerp(Color.white, new Color(0.65f, 0.78f, 0.92f, 0.30f), fadeT);
                    if (UIManager.Instance != null)
                    {
                        UIManager.Instance.SetDeathFade(fadeT * 0.85f);
                    }
                }
                elapsed += Time.deltaTime;
                yield return null;
            }
        }
    }

    public void Bounce(float bounceForce = 11f, bool fromPad = false)
    {
        isDashing = false;
        dashTimer = 0f;
        isGrounded = false;
        coyoteCounter = 0f;
        jumpBufferCounter = 0f;
        jumpLockoutTimer = fromPad ? 0.18f : 0.14f;
        ignoreLowJumpGravity = fromPad;
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, bounceForce);
        airDashesUsed = 0;
        hasDoubleJumped = false;
        ApplySquash(0.88f, 1.15f);
    }

    /// <summary>
    /// Vaults Kip cleanly up AND away in another direction (used when stomping the Final Boss's head
    /// so Kip cannot repeatedly chain head-stomps in place).
    /// </summary>
    public void BounceAway(Vector2 launchVelocity, float controlLockDuration = 0.30f)
    {
        isDashing = false;
        dashTimer = 0f;
        ignoreLowJumpGravity = true;
        rb.linearVelocity = launchVelocity;
        bounceLockTimer = controlLockDuration;
        jumpLockoutTimer = 0.18f;
        isGrounded = false;
        coyoteCounter = 0f;
        jumpBufferCounter = 0f;
        airDashesUsed = 0;
        hasDoubleJumped = false;
        if (canFly) flightFuel = Mathf.Min(maxFlightFuel, flightFuel + 0.9f);
        if (Mathf.Abs(launchVelocity.x) > 0.1f)
        {
            facingDirection = launchVelocity.x > 0f ? 1 : -1;
        }
        ApplySquash(0.85f, 1.18f);
    }

    public void ResetState(Vector3 position)
    {
        StopAllCoroutines();
        transform.position = position;
        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = initialGravityScale;
            rb.constraints = initialConstraints;
            rb.linearVelocity = Vector2.zero;
        }
        isDashing = false;
        dashTimer = 0f;
        isHurt = false;
        isFlying = false;
        isPlayingFinalDeath = false;
        ignoreLowJumpGravity = false;
        flightFuel = maxFlightFuel;
        airDashesUsed = 0;
        hasDoubleJumped = false;
        bounceLockTimer = 0f;
        jumpLockoutTimer = 0f;
        dashCooldownCounter = 0f;
        coyoteCounter = 0f;
        jumpBufferCounter = 0f;
        activeWindZones.Clear();
        activeWindForce = Vector2.zero;
        windClearTimer = 0f;
        wasGrounded = true;
        spawnSilenceTimer = 0.45f;
        airTime = 0f;
        if (animator != null) animator.enabled = true;
        if (spriteRenderer != null) spriteRenderer.color = Color.white;
        if (UIManager.Instance != null) UIManager.Instance.SetDeathFade(0f);
        if (visualTransform != null && visualTransform != transform)
        {
            visualTransform.localScale = baseVisualScale;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Vector2 checkPos = groundCheckPoint != null ? (Vector2)groundCheckPoint.position : (Vector2)transform.position + Vector2.down * 0.84f;
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(checkPos, groundCheckSize);
    }
}
