using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using KernelKnight.Combat;

namespace KernelKnight.Player
{
    [RequireComponent(typeof(PlayerController))]
    [RequireComponent(typeof(PlayerInputHandler))]
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerCombatController : MonoBehaviour
    {
        [Header("Cleanse-Needle (Basic Attack)")]
        [SerializeField] private float attackDamage = 1f;
        [SerializeField] private float attackCooldown = 0.40f;
        [SerializeField] private int maxAirBasicAttacks = 1;
        [SerializeField] private float attackActiveDuration = 0.16f;
        [SerializeField] private float attackRecoilForce = 3.5f;
        [SerializeField] private float attackRecoilDuration = 0.08f;
        [SerializeField] private Vector2 forwardHitboxSize = new Vector2(2.25f, 1.35f);
        [SerializeField] private Vector2 forwardHitboxOffset = new Vector2(1.15f, 0.95f);
        [SerializeField] private Vector2 upHitboxSize = new Vector2(2.15f, 1.75f);
        [SerializeField] private Vector2 upHitboxOffset = new Vector2(0f, 1.85f);
        [SerializeField] private Vector2 downHitboxSize = new Vector2(1.2f, 1.0f);
        [SerializeField] private Vector2 downHitboxOffset = new Vector2(0f, 0.2f);
        [SerializeField] private LayerMask targetLayers;

        [Header("Pogo Slash")]
        [SerializeField] private float pogoDamage = 1f;
        [SerializeField] private float pogoCooldown = 0.32f;
        [SerializeField] private float pogoBounceForce = 13.5f;
        [SerializeField] private Vector2 pogoHitboxSize = new Vector2(1.95f, 1.45f);
        [SerializeField] private Vector2 pogoHitboxOffset = new Vector2(0f, -0.15f);
        [SerializeField] private LayerMask pogoLayers;

        [Header("Parry System (Keyboard: F | Gamepad: LB)")]
        [SerializeField] private float parryStartupDuration = 0.01f;
        [SerializeField] private float parryActiveDuration = 0.26f;
        [SerializeField] private float parryRecoveryDuration = 0.06f;
        [SerializeField] private float parryCooldown = 0.12f;
        [SerializeField] private float parryCenterTolerance = 0.15f;
        [SerializeField] private bool useParryColorTint = false;

        [Header("Counterattack Window")]
        [SerializeField] private float counterattackWindowDuration = 1.2f;
        [SerializeField] private float counterattackDamage = 2f;
        [SerializeField] private float counterattackKnockback = 8f;
        [SerializeField] private bool useCounterattackScalePunch = false;
        [SerializeField] private bool autoCounterattackOnParry = false;

        [Header("Debug")]
        [SerializeField] private bool showDebugHUD = false;

        // Components
        private PlayerController playerController;
        private PlayerInputHandler inputHandler;
        private PlayerHealthController healthController;
        private Rigidbody2D rb;
        private SpriteRenderer spriteRenderer;
        private Animator animator;

        // Combat States
        public enum ParryState { Inactive, Startup, Active, Recovery }
        public ParryState CurrentParryState { get; private set; } = ParryState.Inactive;

        public bool IsCounterattackWindowOpen { get; private set; }
        public float CounterattackTimeRemaining { get; private set; }

        public enum AttackDirection { Forward, Up, Down, Pogo }
        public AttackDirection LastAttackDirection { get; private set; }

        public bool IsAttacking => isAttacking;
        public event System.Action OnAttackHitEnemy;

        private bool isAttacking;
        private bool isCounterattacking;
        private float lastAttackTime = -10f;
        private float currentAttackCooldown;
        private float lastParryTime = -10f;
        private float attackBufferCounter;
        private int airBasicAttacksUsed = 0;
        private bool hasPogoBouncedInCurrentAttack;
        private readonly HashSet<Collider2D> alreadyHitColliders = new HashSet<Collider2D>();
        private readonly HashSet<IDamageable> alreadyHitDamageables = new HashSet<IDamageable>();
        private Coroutine activeAttackRoutine;
        private Coroutine activeParryRoutine;
        private Coroutine activeHitStopRoutine;
        private Coroutine counterVisualRoutine;
        private Vector3 originalScale = Vector3.one;

        // Animator Hashes
        private static readonly int SlashTrigger = Animator.StringToHash("Slash");
        private static readonly int SlashStateHash = Animator.StringToHash("Slash");
        private static readonly int UpSlashStateHash = Animator.StringToHash("UpSlash");
        private static readonly int CounterattackStateHash = Animator.StringToHash("Counterattack");
        private static readonly int PogoTrigger = Animator.StringToHash("Pogo");
        private static readonly int ParryTrigger = Animator.StringToHash("Parry");
        private static readonly int IsAttackingHash = Animator.StringToHash("IsAttacking");
        private static readonly int IsParryingHash = Animator.StringToHash("IsParrying");

        private void Awake()
        {
            playerController = GetComponent<PlayerController>();
            inputHandler = GetComponent<PlayerInputHandler>();
            healthController = GetComponent<PlayerHealthController>();
            rb = GetComponent<Rigidbody2D>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            animator = GetComponent<Animator>();
            originalScale = transform.localScale;

            if (targetLayers.value == 0) targetLayers = ~LayerMask.GetMask("Ignore Raycast", "Player");
            if (pogoLayers.value == 0) pogoLayers = ~LayerMask.GetMask("Ignore Raycast", "Player");
        }

        private void OnDisable()
        {
            ResetHitStop();
        }

        private void OnDestroy()
        {
            ResetHitStop();
        }

        private void Update()
        {
            if (healthController == null) healthController = GetComponent<PlayerHealthController>();
            if (healthController != null && healthController.IsDead) return;

            if (rb != null && !rb.simulated)
            {
                CancelActiveCombatForDash();
                attackBufferCounter = 0f;
                return;
            }

            if (inputHandler == null) inputHandler = GetComponent<PlayerInputHandler>();
            if (playerController == null) playerController = GetComponent<PlayerController>();

            if (playerController != null && playerController.IsGrounded)
            {
                airBasicAttacksUsed = 0;
            }

            UpdateTimers();
            HandleCombatInput();
        }

        private void UpdateTimers()
        {
            if (attackBufferCounter > 0f)
            {
                attackBufferCounter -= Time.deltaTime;
            }

            if (IsCounterattackWindowOpen)
            {
                CounterattackTimeRemaining -= Time.deltaTime;
                if (CounterattackTimeRemaining <= 0f)
                {
                    CloseCounterattackWindow();
                }
            }
        }

        private void HandleCombatInput()
        {
            if (inputHandler == null || playerController == null) return;
            if (healthController != null && healthController.IsHurting) return;

            // 1. Parry Input (F on KBM, LB on Gamepad) - Instant & Spammable
            if (inputHandler.ParryPressed && CanParry())
            {
                if (healthController != null && healthController.IsHealing) healthController.CancelHealing();
                StartParry();
                return;
            }

            // 2. Attack Input (LMB on KBM, X on Gamepad, J / X / Z on Keyboard) - Buffered & Spammable
            if (inputHandler.AttackPressed)
            {
                attackBufferCounter = IsCounterattackWindowOpen ? 0.22f : 0.14f;
            }

            if (attackBufferCounter > 0f && IsCounterattackWindowOpen && !IsMovementBlockingCombat())
            {
                if (healthController != null && healthController.IsHealing) healthController.CancelHealing();
                attackBufferCounter = 0f;
                ExecuteCounterattack();
                return;
            }

            if (attackBufferCounter > 0f)
            {
                bool isDownInput = inputHandler.IsHoldingDown || (inputHandler.MoveInput.y < -0.4f);
                bool isUpInput = inputHandler.IsLookingUp || (inputHandler.MoveInput.y > 0.4f);
                bool bypassAirLimit = IsCounterattackWindowOpen || (!playerController.IsGrounded && (isDownInput || isUpInput));

                if (CanAttack(bypassAirLimit))
                {
                    if (healthController != null && healthController.IsHealing) healthController.CancelHealing();
                    attackBufferCounter = 0f;

                    if (IsCounterattackWindowOpen)
                    {
                        ExecuteCounterattack();
                    }
                    else if (!playerController.IsGrounded && isDownInput)
                    {
                        ExecutePogoSlash();
                    }
                    else
                    {
                        ExecuteBasicAttack();
                    }
                }
            }
        }

        private bool IsMovementBlockingCombat() =>
            playerController != null &&
            (playerController.IsDashing || playerController.IsChargingSuperJump || playerController.IsSuperJumping);

        private bool CanAttack(bool isPogoOrCounter = false)
        {
            bool airBasicAllowed = isPogoOrCounter ||
                                   playerController == null ||
                                   playerController.IsGrounded ||
                                   maxAirBasicAttacks <= 0 ||
                                   airBasicAttacksUsed < maxAirBasicAttacks;

            return !isAttacking &&
                   airBasicAllowed &&
                   !IsMovementBlockingCombat() &&
                   CurrentParryState != ParryState.Active &&
                   Time.time >= lastAttackTime + currentAttackCooldown;
        }

        private bool CanParry()
        {
            return !IsMovementBlockingCombat() &&
                   Time.time >= lastParryTime + parryCooldown;
        }

        #region Basic Attack (Cleanse-Needle)
        private void ExecuteBasicAttack()
        {
            lastAttackTime = Time.time;
            currentAttackCooldown = attackCooldown;

            if (inputHandler.IsLookingUp || (inputHandler.MoveInput.y > 0.4f))
            {
                LastAttackDirection = AttackDirection.Up;
            }
            else
            {
                LastAttackDirection = AttackDirection.Forward;
            }

            // Only limit airborne forward slashes; UpSlash and Pogo remain repeatable mid-air on cooldown
            if (playerController != null && !playerController.IsGrounded && LastAttackDirection == AttackDirection.Forward)
            {
                airBasicAttacksUsed++;
            }

            // Stop prior attack routine BEFORE setting IsAttacking = true so its finally block cannot clear it
            if (activeAttackRoutine != null)
            {
                StopCoroutine(activeAttackRoutine);
                activeAttackRoutine = null;
            }

            if (animator != null)
            {
                animator.ResetTrigger(SlashTrigger);
                animator.SetBool(IsAttackingHash, true);
                int stateHash = (LastAttackDirection == AttackDirection.Up && animator.HasState(0, UpSlashStateHash))
                    ? UpSlashStateHash
                    : SlashStateHash;
                animator.Play(stateHash, 0, 0f);
            }

            activeAttackRoutine = StartCoroutine(PerformAttackHitboxRoutine(attackDamage, false));
            AudioManager.Instance?.PlaySfx(AudioManager.Instance.slashSfx, 0.50f, 0.08f);
        }

        private void ExecutePogoSlash()
        {
            lastAttackTime = Time.time;
            currentAttackCooldown = pogoCooldown;
            LastAttackDirection = AttackDirection.Pogo;
            hasPogoBouncedInCurrentAttack = false;

            if (activeAttackRoutine != null)
            {
                StopCoroutine(activeAttackRoutine);
                activeAttackRoutine = null;
            }

            if (animator != null)
            {
                animator.ResetTrigger(PogoTrigger);
                animator.SetBool(IsAttackingHash, true);
                animator.Play("Pogo", 0, 0f);
            }

            activeAttackRoutine = StartCoroutine(PerformPogoHitboxRoutine());
            AudioManager.Instance?.PlaySfx(AudioManager.Instance.slashSfx, 0.50f, 0.06f);
        }

        private void ExecuteCounterattack()
        {
            Debug.Log("<color=yellow><b>[COUNTERATTACK]</b> Executing powerful Counterattack following parry!</color>");
            CloseCounterattackWindow();

            if (activeAttackRoutine != null)
            {
                StopCoroutine(activeAttackRoutine);
                activeAttackRoutine = null;
            }

            if (activeHitStopRoutine != null)
            {
                StopCoroutine(activeHitStopRoutine);
                activeHitStopRoutine = null;
            }
            Time.timeScale = 1f;

            lastAttackTime = Time.time;
            currentAttackCooldown = attackCooldown;
            LastAttackDirection = AttackDirection.Forward;

            if (playerController != null)
            {
                playerController.ApplyKnockback(new Vector2(playerController.FacingDirection * 6.5f, 0f), 0.10f);
            }

            if (animator != null)
            {
                animator.ResetTrigger(SlashTrigger);
                animator.SetBool(IsAttackingHash, true);
                bool hasCounterState = animator.HasState(0, CounterattackStateHash);
                if (!hasCounterState)
                {
                    Debug.LogWarning("[COUNTERATTACK] State 'Counterattack' tidak ditemukan di Bit_Controller! Jalankan Tools -> Kernel Knight -> 3. Re-Build Animator Controller & Clips.");
                }
                int stateHash = hasCounterState ? CounterattackStateHash : SlashStateHash;
                animator.Play(stateHash, 0, 0f);
                animator.Update(0f);
            }

            if (counterVisualRoutine != null) StopCoroutine(counterVisualRoutine);
            counterVisualRoutine = StartCoroutine(CounterattackVisualPunchRoutine());

            activeAttackRoutine = StartCoroutine(PerformAttackHitboxRoutine(counterattackDamage, true));
            AudioManager.Instance?.PlaySfx(AudioManager.Instance.counterattackSfx, 0.80f);
        }

        private IEnumerator PerformAttackHitboxRoutine(float damage, bool isCounter)
        {
            isAttacking = true;
            isCounterattacking = isCounter;
            alreadyHitColliders.Clear();
            alreadyHitDamageables.Clear();

            try
            {
                float elapsed = 0f;
                const float counterWindup = 0.10f;

                if (isCounter)
                {
                    bool loggedDiag = false;
                    while (elapsed < counterWindup && !IsMovementBlockingCombat())
                    {
                        yield return null;
                        elapsed += Time.deltaTime;
                        if (!loggedDiag)
                        {
                            loggedDiag = true;
                            if (showDebugHUD)
                            {
                                var clips = animator != null ? animator.GetCurrentAnimatorClipInfo(0) : null;
                                string clipName = (clips != null && clips.Length > 0 && clips[0].clip != null) ? clips[0].clip.name : "NONE";
                                string spriteName = (spriteRenderer != null && spriteRenderer.sprite != null) ? spriteRenderer.sprite.name : "NONE";
                                Debug.Log($"<color=cyan><b>[COUNTERATTACK DIAG]</b> Active Clip: {clipName} | Sprite: {spriteName}</color>");
                            }
                        }
                    }
                }

                float activeEndTime = (isCounter ? counterWindup : 0f) + attackActiveDuration;
                while (elapsed < activeEndTime && !IsMovementBlockingCombat())
                {
                    GetAttackHitbox(out Vector2 center, out Vector2 size);
                    if (isCounter && LastAttackDirection == AttackDirection.Forward)
                    {
                        size.x += 0.7f;
                        center.x += 0.35f * playerController.FacingDirection;
                    }
                    Collider2D[] hits = Physics2D.OverlapBoxAll(center, size, 0f, targetLayers);

                    bool hitAny = false;
                    foreach (var hit in hits)
                    {
                        if (hit != null && hit.gameObject != gameObject && !hit.transform.IsChildOf(transform) && !alreadyHitColliders.Contains(hit))
                        {
                            alreadyHitColliders.Add(hit);

                            var damageable = hit.GetComponentInParent<IDamageable>();
                            if (damageable != null && !alreadyHitDamageables.Contains(damageable))
                            {
                                alreadyHitDamageables.Add(damageable);
                                Vector2 kbDir = isCounter ? new Vector2(playerController.FacingDirection, 0.2f) : new Vector2(playerController.FacingDirection, 0f);
                                float kbForce = isCounter ? counterattackKnockback : 3.5f;
                                damageable.TakeDamage(damage, kbDir, kbForce);

                                // Horizontal recoil on normal forward slash for Hollow Knight-style spacing (never push back on Counterattack lunge)
                                if (!isCounter && LastAttackDirection == AttackDirection.Forward && playerController != null)
                                {
                                    playerController.ApplyKnockback(
                                        new Vector2(-playerController.FacingDirection * attackRecoilForce, rb.linearVelocity.y),
                                        attackRecoilDuration);
                                }

                                OnAttackHitEnemy?.Invoke();
                                hitAny = true;
                            }
                        }
                    }

                    if (hitAny)
                    {
                        TriggerHitStop(isCounter ? 0.09f : 0.04f);
                    }

                    elapsed += Time.deltaTime;
                    yield return null;
                }

                // Keep Animator's IsAttacking true for the rest of the Slash/UpSlash/Counterattack clip
                // so Jump/Fall doesn't cut off the airborne attack animation early!
                float animDuration = isCounter ? 0.46f : ((LastAttackDirection == AttackDirection.Up) ? 0.32f : 0.33f);
                while (elapsed < animDuration && !IsMovementBlockingCombat())
                {
                    elapsed += Time.deltaTime;
                    yield return null;
                }
            }
            finally
            {
                isAttacking = false;
                isCounterattacking = false;
                if (animator != null) animator.SetBool(IsAttackingHash, false);
            }
        }

        private IEnumerator PerformPogoHitboxRoutine()
        {
            isAttacking = true;
            alreadyHitColliders.Clear();
            alreadyHitDamageables.Clear();

            try
            {
                float elapsed = 0f;
                while (elapsed < attackActiveDuration && !IsMovementBlockingCombat())
                {
                    Vector2 center = (Vector2)transform.position + pogoHitboxOffset;
                    Collider2D[] hits = Physics2D.OverlapBoxAll(center, pogoHitboxSize, 0f, pogoLayers);

                    bool hitAnyForStop = false;
                    foreach (var hit in hits)
                    {
                        if (hit != null && hit.gameObject != gameObject && !hit.transform.IsChildOf(transform) && !alreadyHitColliders.Contains(hit))
                        {
                            alreadyHitColliders.Add(hit);

                            bool pogoSuccess = false;
                            var pogoable = hit.GetComponentInParent<IPogoable>();
                            if (pogoable != null)
                            {
                                pogoSuccess = pogoable.OnPogoHit(center);
                            }

                            var damageable = hit.GetComponentInParent<IDamageable>();
                            if (damageable != null && !alreadyHitDamageables.Contains(damageable))
                            {
                                alreadyHitDamageables.Add(damageable);
                                damageable.TakeDamage(pogoDamage, Vector2.down, 0f);
                                OnAttackHitEnemy?.Invoke();
                                pogoSuccess = true;
                            }

                            // Trigger pogo bounce launch
                            if (pogoSuccess && !hasPogoBouncedInCurrentAttack)
                            {
                                hasPogoBouncedInCurrentAttack = true;
                                rb.gravityScale = 1f;
                                rb.linearVelocity = new Vector2(rb.linearVelocity.x, pogoBounceForce);
                                airBasicAttacksUsed = 0;
                                playerController.OnPogoSuccessful();
                                AudioManager.Instance?.PlaySfx(AudioManager.Instance.pogoHitSfx, 0.75f, 0.05f);

                                hitAnyForStop = true;
                                Debug.Log($"<color=cyan><b>[POGO SUCCESS]</b> Bounced off {hit.name} with force {pogoBounceForce}!</color>");
                                break;
                            }
                        }
                    }

                    if (hitAnyForStop)
                    {
                        TriggerHitStop(0.06f);
                    }

                    elapsed += Time.deltaTime;
                    yield return null;
                }

                // Keep Animator's IsAttacking true for the rest of the 4-frame Bit_Pogo clip (~0.28s @ 14 FPS)
                // so Any State -> Jump/Fall doesn't cut off Frame 3 (shockwave) and Frame 4 (rebound) early.
                const float pogoAnimDuration = 0.28f;
                while (elapsed < pogoAnimDuration && !IsMovementBlockingCombat())
                {
                    elapsed += Time.deltaTime;
                    yield return null;
                }
            }
            finally
            {
                isAttacking = false;
                isCounterattacking = false;
                if (animator != null) animator.SetBool(IsAttackingHash, false);
            }
        }

        private void GetAttackHitbox(out Vector2 center, out Vector2 size)
        {
            Vector2 origin = transform.position;
            int dir = playerController.FacingDirection;

            switch (LastAttackDirection)
            {
                case AttackDirection.Up:
                    center = origin + upHitboxOffset;
                    size = upHitboxSize;
                    break;
                case AttackDirection.Down:
                    center = origin + downHitboxOffset;
                    size = downHitboxSize;
                    break;
                case AttackDirection.Forward:
                default:
                    center = origin + new Vector2(forwardHitboxOffset.x * dir, forwardHitboxOffset.y);
                    size = forwardHitboxSize;
                    break;
            }
        }
        #endregion

        #region Parry System
        private void StartParry()
        {
            lastParryTime = Time.time;
            if (activeParryRoutine != null) StopCoroutine(activeParryRoutine);
            activeParryRoutine = StartCoroutine(ParryRoutine());
        }

        private IEnumerator ParryRoutine()
        {
            if (animator != null)
            {
                animator.ResetTrigger(ParryTrigger);
                animator.SetBool(IsParryingHash, true);
                animator.Play("Parry", 0, 0f);
            }

            Color origColor = (spriteRenderer != null) ? spriteRenderer.color : Color.white;

            try
            {
                // 1. Startup State (instant guard stance)
                CurrentParryState = ParryState.Startup;
                if (useParryColorTint && spriteRenderer != null) spriteRenderer.color = new Color(0.6f, 0.9f, 1f, 1f);
                yield return new WaitForSeconds(parryStartupDuration);

                // 2. Active Window (Active parry detection)
                CurrentParryState = ParryState.Active;
                if (useParryColorTint && spriteRenderer != null) spriteRenderer.color = new Color(0.15f, 1.0f, 1.0f, 1f);
                yield return new WaitForSeconds(parryActiveDuration);

                // 3. Recovery State (brief whiff recovery)
                CurrentParryState = ParryState.Recovery;
                if (useParryColorTint && spriteRenderer != null) spriteRenderer.color = new Color(0.85f, 0.85f, 0.95f, 1f);
                yield return new WaitForSeconds(parryRecoveryDuration);
            }
            finally
            {
                CurrentParryState = ParryState.Inactive;
                if (useParryColorTint && spriteRenderer != null) spriteRenderer.color = origColor;
                if (animator != null) animator.SetBool(IsParryingHash, false);
            }
        }

        /// <summary>
        /// Called by incoming enemy attack or check. Returns true if parry succeeded.
        /// </summary>
        public bool CheckParrySuccess(GameObject attacker)
        {
            if (CurrentParryState == ParryState.Active && IsFacingAttackerForParry(attacker))
            {
                OnParrySuccess(attacker);
                return true;
            }
            return false;
        }

        private bool IsFacingAttackerForParry(GameObject attacker)
        {
            if (attacker == null) return true;

            int facing = (playerController != null) ? playerController.FacingDirection : 1;
            float dx = attacker.transform.position.x - transform.position.x;

            if (Mathf.Abs(dx) > parryCenterTolerance)
            {
                return (dx * facing) > 0f;
            }

            // Directly overhead or overlapping center: accept only head-on horizontal velocity or pure vertical drop
            Rigidbody2D attackerRb = attacker.GetComponentInParent<Rigidbody2D>();
            if (attackerRb != null && Mathf.Abs(attackerRb.linearVelocity.x) > 0.5f)
            {
                return (attackerRb.linearVelocity.x * facing) < 0f;
            }

            return true;
        }

        private void OnParrySuccess(GameObject attacker)
        {
            Debug.Log("<color=cyan><b>[PARRY SUCCESS]</b> Bit parried attack from " + attacker.name + "!</color>");

            // Cancel parry recovery & allow immediate counterattack
            if (activeParryRoutine != null) StopCoroutine(activeParryRoutine);
            if (activeAttackRoutine != null)
            {
                StopCoroutine(activeAttackRoutine);
                activeAttackRoutine = null;
            }
            isAttacking = false;
            CurrentParryState = ParryState.Inactive;
            lastAttackTime = -999f;
            airBasicAttacksUsed = 0;
            if (animator != null)
            {
                animator.SetBool(IsParryingHash, false);
                animator.SetBool(IsAttackingHash, false);
            }

            // Grant brief i-frames so Bit isn't immediately clipped by another enemy during parry follow-through
            if (healthController == null) healthController = GetComponent<PlayerHealthController>();
            if (healthController != null)
            {
                healthController.GrantTemporaryInvulnerability(0.35f);
            }

            // Notify attacker to stagger/interrupt
            var parryable = attacker.GetComponentInParent<IParryable>();
            parryable?.OnParried(gameObject);

            // Open Counterattack Window
            OpenCounterattackWindow();

            // Hit stop & feedback
            TriggerHitStop(0.12f);
            AudioManager.Instance?.PlaySfx(AudioManager.Instance.parryClangSfx, 0.95f);

            if (autoCounterattackOnParry)
            {
                ExecuteCounterattack();
            }
        }

        public void CancelActiveCombatForDash()
        {
            if (activeAttackRoutine != null)
            {
                StopCoroutine(activeAttackRoutine);
                activeAttackRoutine = null;
            }
            if (activeParryRoutine != null)
            {
                StopCoroutine(activeParryRoutine);
                activeParryRoutine = null;
            }

            isAttacking = false;
            isCounterattacking = false;
            CurrentParryState = ParryState.Inactive;

            if (animator != null)
            {
                animator.SetBool(IsAttackingHash, false);
                animator.SetBool(IsParryingHash, false);
            }
        }

        public void ResetHitStop()
        {
            if (activeHitStopRoutine != null)
            {
                StopCoroutine(activeHitStopRoutine);
                activeHitStopRoutine = null;
            }
            Time.timeScale = 1f;
        }

        public void OnPlayerDeath()
        {
            if (activeAttackRoutine != null)
            {
                StopCoroutine(activeAttackRoutine);
                activeAttackRoutine = null;
            }
            if (activeParryRoutine != null)
            {
                StopCoroutine(activeParryRoutine);
                activeParryRoutine = null;
            }
            if (counterVisualRoutine != null)
            {
                StopCoroutine(counterVisualRoutine);
                counterVisualRoutine = null;
            }

            ResetHitStop();
            CloseCounterattackWindow();
            isAttacking = false;
            isCounterattacking = false;
            attackBufferCounter = 0f;
            CurrentParryState = ParryState.Inactive;

            if (animator != null)
            {
                animator.SetBool(IsAttackingHash, false);
                animator.SetBool(IsParryingHash, false);
            }
        }

        private void OpenCounterattackWindow()
        {
            IsCounterattackWindowOpen = true;
            CounterattackTimeRemaining = counterattackWindowDuration;
            Debug.Log($"<color=gold><b>[COUNTERATTACK WINDOW OPEN]</b> Window open for {counterattackWindowDuration}s. Press Attack to strike!</color>");
        }

        private void CloseCounterattackWindow()
        {
            IsCounterattackWindowOpen = false;
            CounterattackTimeRemaining = 0f;
        }

        private IEnumerator CounterattackVisualPunchRoutine()
        {
            try
            {
                if (useCounterattackScalePunch) transform.localScale = originalScale * 1.18f;
                yield return new WaitForSeconds(0.08f);
            }
            finally
            {
                if (useCounterattackScalePunch) transform.localScale = originalScale;
                counterVisualRoutine = null;
            }
        }

        public void TriggerHitStop(float duration)
        {
            if (activeHitStopRoutine != null) StopCoroutine(activeHitStopRoutine);
            activeHitStopRoutine = StartCoroutine(HitStop(duration));
        }

        private IEnumerator HitStop(float duration)
        {
            try
            {
                Time.timeScale = 0.05f;
                yield return new WaitForSecondsRealtime(duration);
            }
            finally
            {
                Time.timeScale = KernelKnight.UI.PauseMenuController.IsPaused ? 0f : 1f;
                activeHitStopRoutine = null;
            }
        }
        #endregion

        #region Debug Visualization
        private void OnDrawGizmos()
        {
            Vector2 origin = transform.position;
            int dir = (playerController != null) ? playerController.FacingDirection : 1;

            // 1. Attack Hitbox Visualization
            if (isAttacking)
            {
                if (LastAttackDirection == AttackDirection.Pogo)
                {
                    Gizmos.color = Color.cyan;
                    Gizmos.DrawWireCube(origin + pogoHitboxOffset, pogoHitboxSize);
                }
                else
                {
                    Gizmos.color = (isCounterattacking || IsCounterattackWindowOpen) ? Color.yellow : Color.red;
                    GetAttackHitbox(out Vector2 c, out Vector2 s);
                    Gizmos.DrawWireCube(c, s);
                }
            }

            // 2. Pogo Range
            Gizmos.color = new Color(0f, 1f, 1f, 0.3f);
            Gizmos.DrawWireCube(origin + pogoHitboxOffset, pogoHitboxSize);

            // 3. Parry State Ring
            if (CurrentParryState != ParryState.Inactive)
            {
                Gizmos.color = CurrentParryState switch
                {
                    ParryState.Startup => Color.yellow,
                    ParryState.Active => Color.cyan,
                    ParryState.Recovery => Color.gray,
                    _ => Color.white
                };
                Gizmos.DrawWireSphere(origin + new Vector2(0, 0.95f), 1.2f);
            }
        }

        private void OnGUI()
        {
            if (!showDebugHUD || inputHandler == null || playerController == null) return;

            // On-screen testing HUD for Combat & Input
            GUIStyle boxStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 12,
                alignment = TextAnchor.UpperLeft
            };

            GUILayout.BeginArea(new Rect(10, 10, 380, 245), boxStyle);
            GUILayout.Label("<b>=== BIT CORE COMBAT & INPUT HUD ===</b>");
            GUILayout.Label($"Device: <b>{inputHandler.CurrentDevice}</b>");
            GUILayout.Label($"Controllers: <b>{inputHandler.DetectedControllerInfo}</b>");
            GUILayout.Label($"MoveInput: ({inputHandler.MoveInput.x:F2}, {inputHandler.MoveInput.y:F2})");
            GUILayout.Label($"Grounded: <b>{playerController.IsGrounded}</b> | Dashing: <b>{playerController.IsDashing}</b>");

            // Parry State Display
            string parryColor = CurrentParryState switch
            {
                ParryState.Active => "<color=cyan><b>ACTIVE (PARRYING!)</b></color>",
                ParryState.Startup => "<color=yellow>STARTUP</color>",
                ParryState.Recovery => "<color=red>RECOVERY (Vulnerable)</color>",
                _ => "INACTIVE"
            };
            GUILayout.Label($"Parry State (F / LB): {parryColor}");

            // Counterattack Window
            if (IsCounterattackWindowOpen)
            {
                GUILayout.Label($"<color=yellow><b>>>> COUNTERATTACK READY: {CounterattackTimeRemaining:F2}s <<<</b>\n(Press LMB / Gamepad X to Strike!)</color>");
            }
            else
            {
                GUILayout.Label("Counterattack Window: Closed");
            }

            GUILayout.Label("<size=10>Controls: A/D/LeftStick: Move | Space/A: Jump | LMB/X: Attack\nW/S: Up/Down Attack | Shift/B: Dash | F/LB: Parry\nAirborne S+LMB/Down+X: Pogo Slash | T: Trigger Dummy Attack</size>");
            GUILayout.EndArea();
        }
        #endregion
    }
}
