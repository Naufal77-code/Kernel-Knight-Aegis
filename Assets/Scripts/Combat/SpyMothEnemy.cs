using System.Collections;
using UnityEngine;

namespace KernelKnight.Combat
{
    public class SpyMothEnemy : EnemyBase, IParryable
    {
        public enum MothState
        {
            HoverPatrol,
            Telegraph,
            Dashing,
            Recover,
            Staggered
        }

        [Header("Spy-Moth Hover & Dive Dash")]
        [SerializeField] private float hoverSpeed = 2.5f;
        [SerializeField] private float patrolDistance = 3.5f;
        [SerializeField] private float bobAmplitude = 0.25f;
        [SerializeField] private float bobFrequency = 3f;
        [SerializeField] private float dashSpeed = 11f;
        [SerializeField] private float detectionRange = 7.5f;
        [SerializeField] private float telegraphDuration = 0.6f;
        [SerializeField] private float dashDuration = 0.45f;
        [SerializeField] private float recoverDuration = 0.55f;
        [SerializeField] private float staggerDuration = 1.5f;
        [SerializeField] private float attackCooldown = 2.0f;

        [Header("Environment Checks")]
        [SerializeField] private LayerMask groundLayer = 1;
        [SerializeField] private float wallCheckDistance = 0.55f;
        [SerializeField] private Color staggerTint = new Color(0.45f, 0.92f, 1f, 1f);

        public MothState CurrentState { get; private set; } = MothState.HoverPatrol;

        private Vector3 spawnPosition;
        private float hoverBaseY;
        private float bobTimer;
        private float cooldownTimer;
        private float flipCooldownTimer;
        private Vector2 lockedDashDirection = Vector2.right;
        private Coroutine stateRoutine;
        private readonly RaycastHit2D[] envHitBuffer = new RaycastHit2D[8];

        private void Reset()
        {
            maxHealth = 1f;
            currentHealth = 1f;
            contactDamage = 1f;
            knockbackForceToPlayer = 7.5f;
            knockbackResistance = 0.3f;
            bufferRewardOnKill = 8f;
            deathAnimDuration = 0.45f;
            groundLayer = 1;
        }

        protected override void Awake()
        {
            base.Awake();
            if (groundLayer.value == 0 || groundLayer.value == 1)
            {
                groundLayer = ~LayerMask.GetMask("Ignore Raycast", "Player", "Enemy");
            }
            if (rb != null)
            {
                rb.gravityScale = 0f;
            }
        }

        protected override void Start()
        {
            base.Start();
            spawnPosition = transform.position;
            hoverBaseY = spawnPosition.y;
            PlayAnimState("Fly", true);
        }

        protected override void Update()
        {
            base.Update();
            if (IsDead) return;

            bobTimer += Time.deltaTime;

            if (cooldownTimer > 0f)
            {
                cooldownTimer -= Time.deltaTime;
            }
            if (flipCooldownTimer > 0f)
            {
                flipCooldownTimer -= Time.deltaTime;
            }

            if (CurrentState == MothState.HoverPatrol && cooldownTimer <= 0f && CanDetectPlayer())
            {
                StartStateRoutine(DiveDashRoutine());
            }
        }

        private void FixedUpdate()
        {
            if (IsDead || rb == null) return;

            if (CurrentState == MothState.HoverPatrol)
            {
                if (knockbackLockTimer <= 0f)
                {
                    if (flipCooldownTimer <= 0f &&
                        ((FacingDirection > 0 && transform.position.x >= spawnPosition.x + patrolDistance) ||
                        (FacingDirection < 0 && transform.position.x <= spawnPosition.x - patrolDistance) ||
                        HitObstacleAhead()))
                    {
                        Flip();
                        flipCooldownTimer = 0.18f;
                    }

                    float targetY = hoverBaseY + Mathf.Sin(bobTimer * bobFrequency) * bobAmplitude;
                    float verticalVel = (targetY - transform.position.y) * 5f;
                    rb.linearVelocity = new Vector2(FacingDirection * hoverSpeed, verticalVel);
                }

                PlayAnimState("Fly");
                TryDealContactOrAttackDamage(false, contactDamage, out _);
            }
            else if ((CurrentState == MothState.Telegraph || CurrentState == MothState.Staggered) && knockbackLockTimer <= 0f)
            {
                rb.linearVelocity = Vector2.zero;
            }
        }

        private bool CanDetectPlayer()
        {
            if (playerTransform == null || IsPlayerDead()) return false;
            return Vector2.Distance(transform.position, playerTransform.position + Vector3.up * 0.6f) <= detectionRange;
        }

        private ContactFilter2D CreateSolidEnvironmentFilter()
        {
            return new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = groundLayer,
                useTriggers = false
            };
        }

        private bool HitObstacleAhead()
        {
            int hitCount = Physics2D.Raycast(
                transform.position,
                Vector2.right * FacingDirection,
                CreateSolidEnvironmentFilter(),
                envHitBuffer,
                wallCheckDistance
            );

            for (int i = 0; i < hitCount; i++)
            {
                Collider2D col = envHitBuffer[i].collider;
                if (col == null || col == bodyCollider) continue;
                if (col.usedByEffector && col.GetComponent<PlatformEffector2D>() != null) continue;
                return true;
            }

            return false;
        }

        private void StartStateRoutine(IEnumerator routine)
        {
            if (stateRoutine != null) StopCoroutine(stateRoutine);
            stateRoutine = StartCoroutine(routine);
        }

        private IEnumerator DiveDashRoutine()
        {
            // 1. Telegraph
            CurrentState = MothState.Telegraph;
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
            }

            if (playerTransform != null)
            {
                Vector3 targetPos = playerTransform.position + Vector3.up * 0.65f;
                Vector2 toTarget = (targetPos - transform.position).normalized;
                lockedDashDirection = toTarget.sqrMagnitude > 0.001f ? toTarget : Vector2.right * FacingDirection;
                SetFacing(lockedDashDirection.x >= 0f ? 1 : -1);
            }
            else
            {
                lockedDashDirection = Vector2.right * FacingDirection;
            }

            PlayAnimState("Telegraph", true);
            AudioManager.Instance?.PlaySfxAtWorldPosition(AudioManager.Instance.enemyTelegraphSfx, transform.position, 14f, 0.45f, 0.06f);
            yield return new WaitForSeconds(telegraphDuration);

            if (IsDead) yield break;

            // 2. Dashing toward locked Bit position
            CurrentState = MothState.Dashing;
            PlayAnimState("Attack", true);
            float elapsed = 0f;
            bool hitPlayerOnce = false;
            var waitFixed = new WaitForFixedUpdate();

            while (elapsed < dashDuration && !IsDead && CurrentState == MothState.Dashing)
            {
                int wallHits = Physics2D.CircleCast(
                    transform.position,
                    0.35f,
                    lockedDashDirection,
                    CreateSolidEnvironmentFilter(),
                    envHitBuffer,
                    0.3f
                );

                bool hitSolidWall = false;
                for (int i = 0; i < wallHits; i++)
                {
                    Collider2D col = envHitBuffer[i].collider;
                    if (col == null || col == bodyCollider || col.isTrigger) continue;
                    if (col.usedByEffector && col.GetComponent<PlatformEffector2D>() != null) continue;
                    hitSolidWall = true;
                    break;
                }

                if (hitSolidWall)
                {
                    break;
                }

                if (rb != null && knockbackLockTimer <= 0f)
                {
                    rb.linearVelocity = lockedDashDirection * dashSpeed;
                }

                if (!hitPlayerOnce)
                {
                    bool hitDealt = TryDealContactOrAttackDamage(true, contactDamage, out bool wasParried);
                    if (wasParried)
                    {
                        yield break;
                    }

                    if (hitDealt)
                    {
                        hitPlayerOnce = true;
                    }
                }

                elapsed += Time.fixedDeltaTime;
                yield return waitFixed;
            }

            if (IsDead) yield break;

            // 3. Recover smoothly back to patrol hover height
            CurrentState = MothState.Recover;
            PlayAnimState("Recover", true);

            float recElapsed = 0f;
            while (recElapsed < recoverDuration && !IsDead && CurrentState == MothState.Recover)
            {
                if (rb != null && knockbackLockTimer <= 0f)
                {
                    float vy = (hoverBaseY - transform.position.y) * 4.5f;
                    float vx = Mathf.Clamp((spawnPosition.x - transform.position.x) * 1.5f, -hoverSpeed, hoverSpeed);
                    rb.linearVelocity = new Vector2(vx, vy);
                }

                recElapsed += Time.fixedDeltaTime;
                yield return waitFixed;
            }

            if (IsDead) yield break;

            cooldownTimer = attackCooldown;
            CurrentState = MothState.HoverPatrol;
            PlayAnimState("Fly", true);
            stateRoutine = null;
        }

        public void OnParried(GameObject parrier)
        {
            if (IsDead || CurrentState == MothState.Staggered) return;

            StartStateRoutine(StaggerRoutine());
        }

        private IEnumerator StaggerRoutine()
        {
            CurrentState = MothState.Staggered;
            IsStaggered = true;
            SetTint(staggerTint);

            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
            }

            PlayAnimState("Fly", true);
            yield return new WaitForSeconds(staggerDuration);

            if (IsDead) yield break;

            IsStaggered = false;
            SetTint(baseColor);
            cooldownTimer = attackCooldown * 0.5f;
            CurrentState = MothState.HoverPatrol;
            PlayAnimState("Fly", true);
            stateRoutine = null;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = CurrentState switch
            {
                MothState.Telegraph => new Color(1f, 0.7f, 0f, 0.7f),
                MothState.Dashing => new Color(1f, 0.9f, 0.1f, 0.85f),
                MothState.Staggered => new Color(0.2f, 0.9f, 1f, 0.8f),
                _ => new Color(1f, 1f, 0f, 0.25f)
            };

            Gizmos.DrawWireSphere(transform.position, detectionRange);

            Vector3 center = Application.isPlaying ? spawnPosition : transform.position;
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(center + Vector3.left * patrolDistance, center + Vector3.right * patrolDistance);
        }
    }
}
