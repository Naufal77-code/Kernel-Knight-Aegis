using System.Collections;
using UnityEngine;

namespace KernelKnight.Player
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Collider2D))]
    [RequireComponent(typeof(PlayerInputHandler))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement (Spec: MaxSpeed=7, Accel=80, Decel=100)")]
        [SerializeField] private float maxMoveSpeed = 7f;
        [SerializeField] private float acceleration = 80f;
        [SerializeField] private float deceleration = 100f;
        [Range(0f, 1f)]
        [SerializeField] private float airControl = 1.0f; // 1.0 = equivalent to ground directional control

        [Header("Jump & Gravity")]
        [SerializeField] private float jumpForce = 11.5f;
        [SerializeField] private float maxJumpHoldTime = 0.22f;
        [SerializeField] private float jumpCutMultiplier = 0.35f;
        [SerializeField] private float fallMultiplier = 2.6f;
        [SerializeField] private float lowJumpMultiplier = 3.0f;
        [SerializeField] private float maxFallSpeed = 19f;
        [SerializeField] private float apexVelocityThreshold = 2.0f;
        [SerializeField] private float apexGravityMultiplier = 0.65f;
        [SerializeField] private float coyoteTime = 0.15f;
        [SerializeField] private float jumpBufferTime = 0.15f;

        [Header("Dash (Packet-Hop)")]
        [SerializeField] private float dashSpeed = 22f;
        [SerializeField] private float dashDuration = 0.28f;
        [SerializeField] private float dashCooldown = 0.60f;
        [SerializeField] private bool isInvulnerableDuringDash = false;

        [Header("Super Charge Jump (Vertical Launch)")]
        [SerializeField] private float superJumpChargeDuration = 0.60f;
        [SerializeField] private float superJumpLaunchSpeed = 26f;
        [SerializeField] private float superJumpDuration = 0.72f;
        [SerializeField] private float superJumpExitVelocityY = 6.5f;
        [SerializeField] private float superJumpAfterimageInterval = 0.045f;
        [SerializeField] private bool useSuperJumpColorTint = false;
        [SerializeField] private Color superJumpChargeColor = new Color(0.55f, 0.92f, 1f, 1f);
        [SerializeField] private Color superJumpLaunchColor = new Color(0.90f, 0.48f, 1f, 1f);

        [Header("Ground Detection")]
        [SerializeField] private Transform groundCheckPoint;
        [SerializeField] private Vector2 groundCheckSize = new Vector2(0.8f, 0.2f);
        [SerializeField] private LayerMask groundLayer = ~0;

        // Components
        private Rigidbody2D rb;
        private SpriteRenderer spriteRenderer;
        private Animator animator;
        private PlayerInputHandler inputHandler;
        private PlayerHealthController healthController;
        private PlayerCombatController combatController;
        private Collider2D bodyCollider;

        // State Properties
        public bool IsGrounded { get; private set; }
        public bool IsDashing { get; private set; }
        public bool IsChargingSuperJump { get; private set; }
        public bool IsSuperJumping { get; private set; }
        public float SuperJumpChargeProgress => (superJumpChargeDuration > 0f) ? Mathf.Clamp01(superJumpChargeTimer / superJumpChargeDuration) : 0f;
        public bool IsInvulnerableDuringDash => isInvulnerableDuringDash;
        public bool IsMovementLocked => knockbackTimer > 0f || isMovementHalted || IsChargingSuperJump;
        public int FacingDirection { get; private set; } = 1; // 1 = right, -1 = left
        public Vector3 LastSafeGroundPosition { get; private set; }
        public bool HasSafeGroundPosition { get; private set; }

        private bool canDash = true;
        private bool hasAirDashed = false;
        private float coyoteCounter;
        private float jumpBufferCounter;
        private bool isHoldingJump;
        private bool hasInitializedGroundState;
        private float airborneTime;
        private float jumpHoldCounter;
        private bool jumpStartedThisFrame;
        private float knockbackTimer;
        private bool isMovementHalted;
        private float superJumpChargeTimer;
        private Vector3 baseLocalScale = Vector3.one;
        private Coroutine activeDashRoutine;
        private Coroutine dashCooldownRoutine;
        private Coroutine activeSuperJumpRoutine;
        private readonly RaycastHit2D[] ceilingHitBuffer = new RaycastHit2D[6];
        private readonly RaycastHit2D[] safeGroundHitBuffer = new RaycastHit2D[4];

        // Animator Hashes
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int VerticalVelocityHash = Animator.StringToHash("VerticalVelocity");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int IsDashingHash = Animator.StringToHash("IsDashing");
        private static readonly int IsLookingUpHash = Animator.StringToHash("IsLookingUp");

        private void Awake()
        {
            // A room can be opened directly in the editor without passing
            // through MainMenu, so initialize audio before the first player SFX.
            AudioManager.EnsureInstanceAndLoadClips();

            rb = GetComponent<Rigidbody2D>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            animator = GetComponent<Animator>();
            inputHandler = GetComponent<PlayerInputHandler>();
            healthController = GetComponent<PlayerHealthController>();
            combatController = GetComponent<PlayerCombatController>();
            bodyCollider = GetComponent<Collider2D>();
            baseLocalScale = transform.localScale;
            LastSafeGroundPosition = transform.position;
            HasSafeGroundPosition = false;

            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.freezeRotation = true;

            int playerLayer = LayerMask.NameToLayer("Player");
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (playerLayer != -1)
            {
                gameObject.layer = playerLayer;
                if (enemyLayer != -1)
                {
                    // Allow Bit to pass through enemies freely without physical blocking (Metroidvania design)
                    Physics2D.IgnoreLayerCollision(playerLayer, enemyLayer, true);
                }
            }

            if (groundCheckPoint == null)
            {
                var existing = transform.Find("GroundCheck");
                if (existing != null) groundCheckPoint = existing;
                else
                {
                    var checkGo = new GameObject("GroundCheck");
                    checkGo.transform.SetParent(transform);
                    checkGo.transform.localPosition = new Vector3(0, 0.05f, 0);
                    groundCheckPoint = checkGo.transform;
                }
            }

            if (groundLayer.value == 0) groundLayer = ~0;
            groundLayer &= ~LayerMask.GetMask("Ignore Raycast", "Player", "Enemy");
        }

        private void Update()
        {
            if (healthController == null) healthController = GetComponent<PlayerHealthController>();
            if (combatController == null) combatController = GetComponent<PlayerCombatController>();
            if (healthController != null && healthController.IsDead) return;
            if (inputHandler == null) inputHandler = GetComponent<PlayerInputHandler>();
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();

            // Sync FacingDirection when an external script (e.g. SceneTransitionManager FromRight spawn) modifies spriteRenderer.flipX
            bool lockFacing = combatController != null &&
                              (combatController.IsAttacking || combatController.CurrentParryState != PlayerCombatController.ParryState.Inactive);
            if (!lockFacing && spriteRenderer != null)
            {
                int spriteFacing = spriteRenderer.flipX ? -1 : 1;
                bool noHorizontalInput = inputHandler == null || Mathf.Abs(inputHandler.MoveInput.x) <= 0.05f;
                if ((rb != null && !rb.simulated) || (noHorizontalInput && spriteFacing != FacingDirection))
                {
                    FacingDirection = spriteFacing;
                }
            }

            if (rb != null && !rb.simulated)
            {
                CancelDash();
                CancelSuperJump();
                healthController?.CancelHealing();
                isHoldingJump = false;
                jumpHoldCounter = 0f;
                jumpStartedThisFrame = false;
                return;
            }

            if (inputHandler == null) return;

            if (knockbackTimer > 0f)
            {
                knockbackTimer -= Time.deltaTime;
            }

            if (IsDashing) return;

            bool prevGrounded = IsGrounded;
            CheckGround();
            if (!hasInitializedGroundState)
            {
                hasInitializedGroundState = true;
                airborneTime = 0f;
            }
            else if (!IsGrounded)
            {
                airborneTime += Time.deltaTime;
            }
            else
            {
                if (!prevGrounded && airborneTime >= 0.12f)
                {
                    AudioManager.Instance?.PlaySfx(AudioManager.Instance.landSfx, 0.35f, 0.06f);
                }
                airborneTime = 0f;
            }

            if (IsGrounded && !IsDashing && !IsChargingSuperJump && !IsSuperJumping && (healthController == null || !healthController.IsDead))
            {
                TryRecordSafeGroundPosition();
            }

            // Super Charge Jump active launch (can cancel early into Air Dash!)
            if (IsSuperJumping)
            {
                if (inputHandler.DashPressed && canDash && !hasAirDashed)
                {
                    CancelSuperJump();
                    combatController?.CancelActiveCombatForDash();
                    healthController?.CancelHealing();
                    if (activeDashRoutine != null) StopCoroutine(activeDashRoutine);
                    activeDashRoutine = StartCoroutine(PerformDashRoutine());
                    return;
                }

                UpdateAnimator();
                return;
            }

            // Coyote Time logic
            if (IsGrounded)
            {
                coyoteCounter = coyoteTime;
                hasAirDashed = false; // Reset air dash upon landing
            }
            else
            {
                coyoteCounter -= Time.deltaTime;
            }

            // Super Charge Jump charging on ground (Hold C / LT or S + Space)
            bool combatBusy = combatController != null &&
                              (combatController.IsAttacking || combatController.CurrentParryState != PlayerCombatController.ParryState.Inactive);
            if (IsGrounded && knockbackTimer <= 0f && !isMovementHalted && !combatBusy && inputHandler.ChargeJumpHeld)
            {
                if (!IsChargingSuperJump)
                {
                    IsChargingSuperJump = true;
                    superJumpChargeTimer = 0f;
                    jumpBufferCounter = 0f;
                    combatController?.CancelActiveCombatForDash();
                    healthController?.CancelHealing();
                    AudioManager.Instance?.PlayLoopSfx(AudioManager.Instance.superJumpChargeSfx, 0.35f);
                }

                superJumpChargeTimer += Time.deltaTime;
                float p = SuperJumpChargeProgress;
                transform.localScale = new Vector3(
                    baseLocalScale.x * (1f + 0.18f * p),
                    baseLocalScale.y * (1f - 0.20f * p),
                    baseLocalScale.z
                );

                if (useSuperJumpColorTint && spriteRenderer != null)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 28f);
                    Color tint = Color.Lerp(Color.white, superJumpChargeColor, Mathf.Lerp(0.35f, 1f, p * (0.65f + 0.35f * pulse)));
                    tint.a = spriteRenderer.color.a;
                    spriteRenderer.color = tint;
                }

                if (superJumpChargeTimer >= superJumpChargeDuration)
                {
                    IsChargingSuperJump = false;
                    superJumpChargeTimer = 0f;
                    AudioManager.Instance?.StopLoopSfx(AudioManager.Instance.superJumpChargeSfx);
                    if (activeSuperJumpRoutine != null) StopCoroutine(activeSuperJumpRoutine);
                    activeSuperJumpRoutine = StartCoroutine(PerformSuperJumpRoutine());
                    return;
                }

                UpdateAnimator();
                return;
            }
            else if (IsChargingSuperJump)
            {
                CancelSuperJumpCharge();
            }

            if (IsMovementLocked)
            {
                UpdateAnimator();
                return;
            }

            // Jump Buffer logic (suppress normal jump when holding Down on ground so S + Space charges cleanly)
            if (inputHandler.JumpPressed && !(IsGrounded && inputHandler.IsHoldingDown))
            {
                jumpBufferCounter = jumpBufferTime;
            }
            else
            {
                jumpBufferCounter -= Time.deltaTime;
            }

            // Execute Jump
            if (jumpBufferCounter > 0f && coyoteCounter > 0f)
            {
                ExecuteJump();
            }

            // Instant variable jump cut when releasing Jump early
            if (isHoldingJump && !inputHandler.JumpHeld)
            {
                isHoldingJump = false;
                if (rb.linearVelocity.y > 0f)
                {
                    rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * jumpCutMultiplier);
                }
            }

            // Dash — Packet-Hop (once per airtime, replenished on ground or Pogo)
            if (inputHandler.DashPressed && canDash && (IsGrounded || !hasAirDashed))
            {
                combatController?.CancelActiveCombatForDash();
                healthController?.CancelHealing();
                if (activeDashRoutine != null) StopCoroutine(activeDashRoutine);
                activeDashRoutine = StartCoroutine(PerformDashRoutine());
            }

            // Facing Direction & Sprite Flip (locked while attacking or parrying so Bit never flips mid-animation)
            if (!lockFacing)
            {
                float hInput = inputHandler.MoveInput.x;
                if (hInput > 0.05f)
                {
                    FacingDirection = 1;
                    if (spriteRenderer != null) spriteRenderer.flipX = false;
                }
                else if (hInput < -0.05f)
                {
                    FacingDirection = -1;
                    if (spriteRenderer != null) spriteRenderer.flipX = true;
                }
            }

            UpdateAnimator();
        }

        private void FixedUpdate()
        {
            if (healthController == null) healthController = GetComponent<PlayerHealthController>();
            if (healthController != null && healthController.IsDead)
            {
                if (rb != null) rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                return;
            }

            if (rb != null && !rb.simulated)
            {
                CancelDash();
                CancelSuperJump();
                healthController?.CancelHealing();
                isHoldingJump = false;
                jumpHoldCounter = 0f;
                jumpStartedThisFrame = false;
                return;
            }

            if (inputHandler == null || rb == null) return;
            if (IsDashing || IsSuperJumping) return;
            if (IsChargingSuperJump)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                return;
            }

            ApplyHorizontalMovement();
            if (isHoldingJump)
            {
                bool hitCeiling = !jumpStartedThisFrame && rb.linearVelocity.y <= 0.05f;
                if (inputHandler.JumpHeld && jumpHoldCounter > 0f && !hitCeiling)
                {
                    rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
                    rb.gravityScale = 0.5f;
                    jumpHoldCounter -= Time.fixedDeltaTime;
                }
                else
                {
                    isHoldingJump = false;
                    ApplyJumpGravityModifiers();
                }
                jumpStartedThisFrame = false;
            }
            else
            {
                ApplyJumpGravityModifiers();
            }

            // Clamp terminal fall velocity
            if (rb.linearVelocity.y < -maxFallSpeed)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, -maxFallSpeed);
            }
        }

        private void CheckGround()
        {
            if (groundCheckPoint != null)
            {
                LayerMask mask = (groundLayer.value != 0) ? groundLayer : (LayerMask)~0;
                mask &= ~LayerMask.GetMask("Ignore Raycast", "Player", "Enemy");
                Collider2D[] hits = Physics2D.OverlapBoxAll(groundCheckPoint.position, groundCheckSize, 0f, mask);
                IsGrounded = false;
                foreach (var hit in hits)
                {
                    if (hit != null && hit.gameObject != gameObject && !hit.transform.IsChildOf(transform) && !hit.isTrigger)
                    {
                        IsGrounded = true;
                        break;
                    }
                }
            }
        }

        private void ExecuteJump()
        {
            isHoldingJump = true;
            jumpHoldCounter = maxJumpHoldTime;
            jumpStartedThisFrame = true;
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            jumpBufferCounter = 0f;
            coyoteCounter = 0f;
            AudioManager.Instance?.PlaySfx(AudioManager.Instance.jumpSfx, 0.45f, 0.05f);
        }

        private void ApplyHorizontalMovement()
        {
            if (knockbackTimer > 0f) return;
            if (isMovementHalted)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                return;
            }

            float targetSpeed = inputHandler.MoveInput.x * maxMoveSpeed;

            // Determine if accelerating or decelerating
            bool isStopping = Mathf.Abs(targetSpeed) < 0.01f;
            bool isReversing = (Mathf.Sign(targetSpeed) != Mathf.Sign(rb.linearVelocity.x)) && !isStopping && Mathf.Abs(rb.linearVelocity.x) > 0.01f;

            float rate = isStopping ? deceleration : (isReversing ? deceleration * 1.25f : acceleration);
            if (!IsGrounded) rate *= airControl;

            float newX = Mathf.MoveTowards(rb.linearVelocity.x, targetSpeed, rate * Time.fixedDeltaTime);
            rb.linearVelocity = new Vector2(newX, rb.linearVelocity.y);
        }

        private void ApplyJumpGravityModifiers()
        {
            // Apex hang time for responsive Pogo & Packet-Hop timing
            if (!IsGrounded && Mathf.Abs(rb.linearVelocity.y) < apexVelocityThreshold)
            {
                rb.gravityScale = apexGravityMultiplier;
            }
            // Fall faster for punchy platformer responsiveness
            else if (rb.linearVelocity.y < 0)
            {
                rb.gravityScale = fallMultiplier;
            }
            // Variable jump height: lower jump if jump button is released early
            else if (rb.linearVelocity.y > 0 && !inputHandler.JumpHeld)
            {
                rb.gravityScale = lowJumpMultiplier;
            }
            else
            {
                rb.gravityScale = 1f;
            }
        }

        public void ApplyKnockback(Vector2 velocity, float stunDuration = 0.18f)
        {
            if (rb == null) return;
            if (IsDashing) CancelDash();
            if (IsChargingSuperJump || IsSuperJumping) CancelSuperJump();
            isHoldingJump = false;
            jumpHoldCounter = 0f;
            jumpStartedThisFrame = false;
            knockbackTimer = Mathf.Max(knockbackTimer, stunDuration);
            rb.linearVelocity = velocity;
        }

        public void SetSafeGroundPosition(Vector3 pos)
        {
            LastSafeGroundPosition = pos;
            HasSafeGroundPosition = true;
        }

        private void TryRecordSafeGroundPosition()
        {
            if (bodyCollider == null) return;

            Bounds b = bodyCollider.bounds;
            LayerMask mask = (groundLayer.value != 0) ? groundLayer : (LayerMask)~0;
            mask &= ~LayerMask.GetMask("Ignore Raycast", "Player", "Enemy");

            var filter = new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = mask,
                useTriggers = false
            };

            float castDist = b.extents.y + 0.35f;
            int hitCount = Physics2D.Raycast(b.center, Vector2.down, filter, safeGroundHitBuffer, castDist);
            for (int i = 0; i < hitCount; i++)
            {
                Collider2D hitCol = safeGroundHitBuffer[i].collider;
                if (hitCol == null || hitCol.isTrigger) continue;
                if (hitCol.gameObject == gameObject || hitCol.transform.IsChildOf(transform)) continue;
                if (hitCol.GetComponentInParent<KernelKnight.Environment.CrumblingPlatform>() != null) continue;

                LastSafeGroundPosition = transform.position;
                HasSafeGroundPosition = true;
                return;
            }
        }

        public void SetFacingDirection(int direction)
        {
            FacingDirection = direction >= 0 ? 1 : -1;
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null)
            {
                spriteRenderer.flipX = FacingDirection < 0;
            }
        }

        public void SetMovementHalted(bool halted)
        {
            isMovementHalted = halted;
            if (halted && rb != null && !IsDashing)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            }
        }

        private IEnumerator PerformDashRoutine()
        {
            canDash = false;
            IsDashing = true;
            isHoldingJump = false;
            jumpHoldCounter = 0f;
            jumpStartedThisFrame = false;
            if (!IsGrounded) hasAirDashed = true;

            if (rb != null)
            {
                rb.gravityScale = 0f;
                // Dash direction follows movement input; if none, follows facing direction
                float dashDir = (inputHandler != null && Mathf.Abs(inputHandler.MoveInput.x) > 0.1f)
                    ? Mathf.Sign(inputHandler.MoveInput.x)
                    : FacingDirection;
                rb.linearVelocity = new Vector2(dashDir * dashSpeed, 0f);
            }

            if (animator != null) animator.SetBool(IsDashingHash, true);
            AudioManager.Instance?.PlaySfx(AudioManager.Instance.dashSfx, 0.60f, 0.05f);

            try
            {
                yield return new WaitForSeconds(dashDuration);
            }
            finally
            {
                if (rb != null) rb.gravityScale = 1f;
                IsDashing = false;
                if (animator != null) animator.SetBool(IsDashingHash, false);
                activeDashRoutine = null;
                StartDashCooldown();
            }
        }

        private void StartDashCooldown()
        {
            if (!isActiveAndEnabled || (healthController != null && healthController.IsDead))
            {
                canDash = true;
                return;
            }
            if (dashCooldownRoutine != null) StopCoroutine(dashCooldownRoutine);
            dashCooldownRoutine = StartCoroutine(DashCooldownRoutine());
        }

        private IEnumerator DashCooldownRoutine()
        {
            yield return new WaitForSeconds(dashCooldown * ProfileSaveSystem.GetDashCooldownMultiplier());
            canDash = true;
            dashCooldownRoutine = null;
        }

        public void CancelDash()
        {
            if (!IsDashing && activeDashRoutine == null) return;

            if (activeDashRoutine != null)
            {
                StopCoroutine(activeDashRoutine);
                activeDashRoutine = null;
            }

            IsDashing = false;
            if (rb != null) rb.gravityScale = 1f;
            if (animator != null) animator.SetBool(IsDashingHash, false);

            if (!canDash && dashCooldownRoutine == null)
            {
                StartDashCooldown();
            }
        }

        private void CancelSuperJumpCharge()
        {
            if (IsChargingSuperJump)
            {
                AudioManager.Instance?.StopLoopSfx(AudioManager.Instance.superJumpChargeSfx);
            }
            IsChargingSuperJump = false;
            superJumpChargeTimer = 0f;
            RestoreSuperJumpVisuals();
        }

        public void CancelSuperJump()
        {
            if (IsChargingSuperJump)
            {
                AudioManager.Instance?.StopLoopSfx(AudioManager.Instance.superJumpChargeSfx);
            }
            IsChargingSuperJump = false;
            superJumpChargeTimer = 0f;

            if (activeSuperJumpRoutine != null)
            {
                StopCoroutine(activeSuperJumpRoutine);
                activeSuperJumpRoutine = null;
            }

            if (IsSuperJumping)
            {
                IsSuperJumping = false;
                if (rb != null)
                {
                    rb.gravityScale = 1f;
                }
            }

            RestoreSuperJumpVisuals();
        }

        private void RestoreSuperJumpVisuals()
        {
            transform.localScale = baseLocalScale;
            if (useSuperJumpColorTint && spriteRenderer != null)
            {
                Color c = Color.white;
                c.a = spriteRenderer.color.a;
                spriteRenderer.color = c;
            }
        }

        private IEnumerator PerformSuperJumpRoutine()
        {
            IsSuperJumping = true;
            isHoldingJump = false;
            jumpHoldCounter = 0f;
            jumpStartedThisFrame = false;
            jumpBufferCounter = 0f;
            coyoteCounter = 0f;
            hasAirDashed = false;

            transform.localScale = new Vector3(baseLocalScale.x * 0.78f, baseLocalScale.y * 1.28f, baseLocalScale.z);
            if (useSuperJumpColorTint && spriteRenderer != null)
            {
                Color c = superJumpLaunchColor;
                c.a = spriteRenderer.color.a;
                spriteRenderer.color = c;
            }

            if (rb != null)
            {
                rb.gravityScale = 0f;
                rb.linearVelocity = new Vector2(0f, superJumpLaunchSpeed);
            }

            AudioManager.Instance?.PlaySfx(AudioManager.Instance.superJumpLaunchSfx, 0.65f);

            float elapsed = 0f;
            float afterimageTimer = 0f;
            var waitFixed = new WaitForFixedUpdate();

            try
            {
                while (elapsed < superJumpDuration)
                {
                    if (healthController != null && healthController.IsDead) break;
                    if (elapsed > 0.06f && HitSolidCeilingAbove()) break;

                    if (rb != null)
                    {
                        float steerX = (inputHandler != null) ? inputHandler.MoveInput.x * (maxMoveSpeed * 0.35f) : 0f;
                        rb.linearVelocity = new Vector2(steerX, superJumpLaunchSpeed);
                    }

                    afterimageTimer += Time.fixedDeltaTime;
                    if (afterimageTimer >= superJumpAfterimageInterval)
                    {
                        afterimageTimer = 0f;
                        SpawnSuperJumpAfterimage();
                    }

                    elapsed += Time.fixedDeltaTime;
                    yield return waitFixed;
                }
            }
            finally
            {
                IsSuperJumping = false;
                activeSuperJumpRoutine = null;
                RestoreSuperJumpVisuals();

                if (rb != null)
                {
                    rb.gravityScale = 1f;
                    if (rb.linearVelocity.y > superJumpExitVelocityY)
                    {
                        rb.linearVelocity = new Vector2(rb.linearVelocity.x, superJumpExitVelocityY);
                    }
                }
            }
        }

        private bool HitSolidCeilingAbove()
        {
            if (bodyCollider == null) return false;

            Bounds b = bodyCollider.bounds;
            LayerMask mask = (groundLayer.value != 0) ? groundLayer : (LayerMask)~0;
            mask &= ~LayerMask.GetMask("Ignore Raycast", "Player", "Enemy");

            var filter = new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = mask,
                useTriggers = false
            };

            Vector2 origin = new Vector2(b.center.x, b.max.y - 0.05f);
            Vector2 boxSize = new Vector2(Mathf.Max(0.25f, b.size.x * 0.75f), 0.12f);
            int hits = Physics2D.BoxCast(origin, boxSize, 0f, Vector2.up, filter, ceilingHitBuffer, 0.25f);
            for (int i = 0; i < hits; i++)
            {
                Collider2D col = ceilingHitBuffer[i].collider;
                if (col == null || col == bodyCollider || col.transform.IsChildOf(transform)) continue;
                // Pass right through one-way platforms!
                if (col.usedByEffector && col.GetComponent<PlatformEffector2D>() != null) continue;
                return true;
            }

            return false;
        }

        private void SpawnSuperJumpAfterimage()
        {
            if (spriteRenderer == null || spriteRenderer.sprite == null) return;

            GameObject ghost = new GameObject("Bit_SuperJumpTrail");
            ghost.transform.position = transform.position;
            ghost.transform.rotation = transform.rotation;
            ghost.transform.localScale = transform.localScale;

            var gsr = ghost.AddComponent<SpriteRenderer>();
            gsr.sprite = spriteRenderer.sprite;
            gsr.flipX = spriteRenderer.flipX;
            gsr.sortingLayerID = spriteRenderer.sortingLayerID;
            gsr.sortingOrder = spriteRenderer.sortingOrder - 1;
            gsr.color = new Color(0.55f, 0.90f, 1f, 0.55f);

            StartCoroutine(FadeAndDestroyAfterimage(ghost, gsr, 0.18f));
        }

        private static IEnumerator FadeAndDestroyAfterimage(GameObject ghost, SpriteRenderer gsr, float duration)
        {
            float t = 0f;
            Color start = gsr.color;
            while (t < duration && ghost != null && gsr != null)
            {
                t += Time.deltaTime;
                Color c = start;
                c.a = Mathf.Lerp(start.a, 0f, Mathf.Clamp01(t / duration));
                gsr.color = c;
                yield return null;
            }

            if (ghost != null)
            {
                Destroy(ghost);
            }
        }

        public void OnPlayerDeath()
        {
            CancelSuperJump();
            if (activeDashRoutine != null)
            {
                StopCoroutine(activeDashRoutine);
                activeDashRoutine = null;
            }
            if (dashCooldownRoutine != null)
            {
                StopCoroutine(dashCooldownRoutine);
                dashCooldownRoutine = null;
            }

            IsDashing = false;
            isHoldingJump = false;
            jumpHoldCounter = 0f;
            jumpStartedThisFrame = false;
            knockbackTimer = 0f;
            isMovementHalted = true;
            canDash = false;
            if (animator != null) animator.SetBool(IsDashingHash, false);

            if (rb != null)
            {
                rb.gravityScale = 1f;
                rb.linearVelocity = new Vector2(0f, Mathf.Min(rb.linearVelocity.y, 0f));
            }
        }

        public void OnPlayerRespawn()
        {
            CancelSuperJump();
            if (activeDashRoutine != null)
            {
                StopCoroutine(activeDashRoutine);
                activeDashRoutine = null;
            }
            if (dashCooldownRoutine != null)
            {
                StopCoroutine(dashCooldownRoutine);
                dashCooldownRoutine = null;
            }

            isMovementHalted = false;
            canDash = true;
            hasAirDashed = false;
            knockbackTimer = 0f;
            IsDashing = false;
            if (rb != null) rb.gravityScale = 1f;
            if (animator != null) animator.SetBool(IsDashingHash, false);
        }

        public void OnPogoSuccessful()
        {
            // Clear jump-hold state so FixedUpdate doesn't clamp pogo bounce down to normal jumpForce
            isHoldingJump = false;
            jumpHoldCounter = 0f;
            jumpStartedThisFrame = false;

            // Replenish coyote jump and air dash like in Hollow Knight!
            coyoteCounter = coyoteTime;
            hasAirDashed = false;
        }

        private void UpdateAnimator()
        {
            if (animator == null) return;

            animator.SetFloat(SpeedHash, Mathf.Abs(inputHandler.MoveInput.x));
            animator.SetFloat(VerticalVelocityHash, rb.linearVelocity.y);
            animator.SetBool(IsGroundedHash, IsGrounded);
            animator.SetBool(IsLookingUpHash, inputHandler.IsLookingUp);
        }

        private void OnDrawGizmosSelected()
        {
            if (groundCheckPoint != null)
            {
                Gizmos.color = IsGrounded ? Color.green : Color.red;
                Gizmos.DrawWireCube(groundCheckPoint.position, groundCheckSize);
            }
        }
    }
}
