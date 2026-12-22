using System.Collections;
using UnityEngine;

namespace KernelKnight.Combat
{
    public class AdCrawlerEnemy : EnemyBase, IParryable
    {
        public enum CrawlerState
        {
            Patrol,
            Telegraph,
            Charging,
            Recover,
            Staggered
        }

        [Header("Ad-Crawler Patrol & Charge")]
        [SerializeField] private float patrolSpeed = 2.5f;
        [SerializeField] private float chargeSpeed = 9.5f;
        [SerializeField] private float detectionRange = 6.5f;
        [SerializeField] private float detectionVerticalTolerance = 1.5f;
        [SerializeField] private float telegraphDuration = 0.55f;
        [SerializeField] private float chargeDuration = 0.45f;
        [SerializeField] private float recoverDuration = 0.45f;
        [SerializeField] private float staggerDuration = 1.5f;
        [SerializeField] private float attackCooldown = 1.6f;

        [Header("Environment Checks")]
        [SerializeField] private LayerMask groundLayer = 1;
        [SerializeField] private float wallCheckDistance = 0.45f;
        [SerializeField] private float crawlerCheckDistance = 0.28f;
        [SerializeField] private float ledgeCheckAhead = 0.55f;
        [SerializeField] private float ledgeCheckDepth = 1.1f;
        [SerializeField] private Color staggerTint = new Color(0.45f, 0.92f, 1f, 1f);

        public CrawlerState CurrentState { get; private set; } = CrawlerState.Patrol;

        private float cooldownTimer;
        private float flipCooldownTimer;
        private Coroutine stateRoutine;
        private readonly RaycastHit2D[] envHitBuffer = new RaycastHit2D[8];
        private readonly Collider2D[] crawlerOverlapBuffer = new Collider2D[8];

        private void Reset()
        {
            maxHealth = 2f;
            currentHealth = 2f;
            contactDamage = 1f;
            knockbackForceToPlayer = 7.5f;
            knockbackResistance = 0.25f;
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
                rb.gravityScale = 3f;
            }
        }

        protected override void Start()
        {
            base.Start();
            PlayAnimState("Walk", true);
        }

        protected override void Update()
        {
            base.Update();
            if (IsDead) return;

            if (cooldownTimer > 0f)
            {
                cooldownTimer -= Time.deltaTime;
            }
            if (flipCooldownTimer > 0f)
            {
                flipCooldownTimer -= Time.deltaTime;
            }

            if (CurrentState == CrawlerState.Patrol && cooldownTimer <= 0f && CanSeePlayerInFront())
            {
                StartStateRoutine(ChargeAttackRoutine());
            }
        }

        private void FixedUpdate()
        {
            if (IsDead || rb == null) return;

            if (CurrentState == CrawlerState.Patrol)
            {
                if (knockbackLockTimer <= 0f)
                {
                    if (flipCooldownTimer <= 0f)
                    {
                        AdCrawlerEnemy otherCrawler = FindCrawlerAhead();
                        if (otherCrawler != null)
                        {
                            float myX = transform.position.x;
                            TurnAwayFrom(otherCrawler.transform.position.x);
                            otherCrawler.TurnAwayFrom(myX);
                        }
                        else if (HitWallAhead() || !HasGroundAhead())
                        {
                            Flip();
                            flipCooldownTimer = 0.18f;
                        }
                    }

                    rb.linearVelocity = new Vector2(FacingDirection * patrolSpeed, rb.linearVelocity.y);
                }

                PlayAnimState("Walk");
                TryDealContactOrAttackDamage(false, contactDamage, out _);
            }
            else if ((CurrentState == CrawlerState.Telegraph || CurrentState == CrawlerState.Recover || CurrentState == CrawlerState.Staggered) && knockbackLockTimer <= 0f)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            }
        }

        private bool CanSeePlayerInFront()
        {
            if (playerTransform == null || IsPlayerDead()) return false;

            float dx = playerTransform.position.x - transform.position.x;
            float dy = playerTransform.position.y - transform.position.y;

            if (Mathf.Abs(dy) > detectionVerticalTolerance) return false;
            if (Mathf.Abs(dx) > detectionRange) return false;

            return Mathf.Sign(dx) == FacingDirection || Mathf.Abs(dx) < 0.35f;
        }

        private ContactFilter2D CreateSolidEnvironmentFilter()
        {
            var filter = new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = groundLayer,
                useTriggers = false
            };
            return filter;
        }

        private bool HitWallAhead()
        {
            if (bodyCollider == null) return false;

            Bounds b = bodyCollider.bounds;
            float castHeight = Mathf.Max(0.2f, b.size.y - 0.22f);
            Vector2 boxSize = new Vector2(0.12f, castHeight);
            Vector2 origin = new Vector2(b.center.x + FacingDirection * (b.extents.x - 0.04f), b.center.y);

            int hitCount = Physics2D.BoxCast(
                origin,
                boxSize,
                0f,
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

        private bool HasGroundAhead()
        {
            if (bodyCollider == null) return true;

            Bounds b = bodyCollider.bounds;
            ContactFilter2D filter = CreateSolidEnvironmentFilter();

            // Only enforce ledge flip if crawler itself is resting on ground
            Vector2 underSelf = new Vector2(b.center.x, b.min.y + 0.08f);
            int selfHits = Physics2D.Raycast(underSelf, Vector2.down, filter, envHitBuffer, 0.28f);
            bool grounded = false;
            for (int i = 0; i < selfHits; i++)
            {
                if (envHitBuffer[i].collider != null && envHitBuffer[i].collider != bodyCollider)
                {
                    grounded = true;
                    break;
                }
            }
            if (!grounded) return true;

            Vector2 ledgeOrigin = new Vector2(b.center.x + FacingDirection * (b.extents.x + ledgeCheckAhead), b.min.y + 0.15f);
            int aheadHits = Physics2D.Raycast(ledgeOrigin, Vector2.down, filter, envHitBuffer, ledgeCheckDepth);
            for (int i = 0; i < aheadHits; i++)
            {
                if (envHitBuffer[i].collider != null && envHitBuffer[i].collider != bodyCollider)
                {
                    return true;
                }
            }

            return false;
        }

        private AdCrawlerEnemy FindCrawlerAhead()
        {
            if (bodyCollider == null) return null;

            Bounds b = bodyCollider.bounds;
            float castHeight = Mathf.Max(0.2f, b.size.y - 0.16f);
            float checkDist = Mathf.Max(0.1f, crawlerCheckDistance);
            Vector2 boxSize = new Vector2(checkDist + 0.16f, castHeight);
            Vector2 center = new Vector2(
                b.center.x + FacingDirection * (b.extents.x + (checkDist * 0.5f) - 0.04f),
                b.center.y
            );

            var filter = new ContactFilter2D
            {
                useLayerMask = false,
                useTriggers = false
            };

            int hitCount = Physics2D.OverlapBox(center, boxSize, 0f, filter, crawlerOverlapBuffer);
            for (int i = 0; i < hitCount; i++)
            {
                Collider2D col = crawlerOverlapBuffer[i];
                if (col == null || col == bodyCollider) continue;

                AdCrawlerEnemy other = col.GetComponentInParent<AdCrawlerEnemy>();
                if (other == null || other == this || other.IsDead) continue;

                float dx = other.transform.position.x - transform.position.x;
                if (Mathf.Abs(dx) < 0.02f || Mathf.Sign(dx) == FacingDirection)
                {
                    return other;
                }
            }

            return null;
        }

        public void TurnAwayFrom(float otherX)
        {
            if (IsDead || CurrentState != CrawlerState.Patrol || flipCooldownTimer > 0f || knockbackLockTimer > 0f) return;

            int desiredFacing = (otherX >= transform.position.x) ? -1 : 1;
            if (FacingDirection != desiredFacing)
            {
                SetFacing(desiredFacing);
                flipCooldownTimer = 0.25f;
                if (rb != null)
                {
                    rb.linearVelocity = new Vector2(FacingDirection * patrolSpeed, rb.linearVelocity.y);
                }
            }
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            if (IsDead || CurrentState != CrawlerState.Patrol || flipCooldownTimer > 0f || knockbackLockTimer > 0f) return;
            if (collision == null || collision.collider == null) return;
            if (collision.collider.CompareTag("Player")) return;

            AdCrawlerEnemy otherCrawler = collision.collider.GetComponentInParent<AdCrawlerEnemy>();
            if (otherCrawler != null && otherCrawler != this && !otherCrawler.IsDead)
            {
                float myX = transform.position.x;
                TurnAwayFrom(otherCrawler.transform.position.x);
                otherCrawler.TurnAwayFrom(myX);
                return;
            }

            if (collision.collider.CompareTag("Enemy")) return;
            if (collision.collider.usedByEffector && collision.collider.GetComponent<PlatformEffector2D>() != null) return;

            for (int i = 0; i < collision.contactCount; i++)
            {
                Vector2 normal = collision.GetContact(i).normal;
                if (Mathf.Abs(normal.x) > 0.6f && Mathf.Sign(normal.x) == -FacingDirection)
                {
                    Flip();
                    flipCooldownTimer = 0.18f;
                    break;
                }
            }
        }

        private void StartStateRoutine(IEnumerator routine)
        {
            if (stateRoutine != null) StopCoroutine(stateRoutine);
            stateRoutine = StartCoroutine(routine);
        }

        private IEnumerator ChargeAttackRoutine()
        {
            // 1. Telegraph
            CurrentState = CrawlerState.Telegraph;
            if (playerTransform != null)
            {
                SetFacing(playerTransform.position.x >= transform.position.x ? 1 : -1);
            }

            if (rb != null)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            }

            PlayAnimState("Telegraph", true);
            AudioManager.Instance?.PlaySfxAtWorldPosition(AudioManager.Instance.enemyTelegraphSfx, transform.position, 14f, 0.45f, 0.06f);
            yield return new WaitForSeconds(telegraphDuration);

            if (IsDead) yield break;

            // 2. Charging
            CurrentState = CrawlerState.Charging;
            PlayAnimState("Attack", true);
            float elapsed = 0f;
            bool hitPlayerOnce = false;
            var waitFixed = new WaitForFixedUpdate();

            while (elapsed < chargeDuration && !IsDead && CurrentState == CrawlerState.Charging)
            {
                AdCrawlerEnemy blockerCrawler = FindCrawlerAhead();
                if (blockerCrawler != null)
                {
                    blockerCrawler.TurnAwayFrom(transform.position.x);
                    SetFacing(blockerCrawler.transform.position.x >= transform.position.x ? -1 : 1);
                    flipCooldownTimer = 0.25f;
                    break;
                }

                if (HitWallAhead() || !HasGroundAhead())
                {
                    break;
                }

                if (rb != null && knockbackLockTimer <= 0f)
                {
                    rb.linearVelocity = new Vector2(FacingDirection * chargeSpeed, rb.linearVelocity.y);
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

            // 3. Recover
            CurrentState = CrawlerState.Recover;
            PlayAnimState("Recover", true);
            if (rb != null)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            }

            yield return new WaitForSeconds(recoverDuration);

            if (IsDead) yield break;

            cooldownTimer = attackCooldown;
            CurrentState = CrawlerState.Patrol;
            PlayAnimState("Walk", true);
            stateRoutine = null;
        }

        public void OnParried(GameObject parrier)
        {
            if (IsDead || CurrentState == CrawlerState.Staggered) return;

            StartStateRoutine(StaggerRoutine());
        }

        private IEnumerator StaggerRoutine()
        {
            CurrentState = CrawlerState.Staggered;
            IsStaggered = true;
            SetTint(staggerTint);

            if (rb != null)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            }

            PlayAnimState("Walk", true);
            yield return new WaitForSeconds(staggerDuration);

            if (IsDead) yield break;

            IsStaggered = false;
            SetTint(baseColor);
            cooldownTimer = attackCooldown * 0.5f;
            CurrentState = CrawlerState.Patrol;
            PlayAnimState("Walk", true);
            stateRoutine = null;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = CurrentState switch
            {
                CrawlerState.Telegraph => new Color(1f, 0.65f, 0f, 0.7f),
                CrawlerState.Charging => new Color(1f, 0.15f, 0.15f, 0.85f),
                CrawlerState.Staggered => new Color(0.2f, 0.9f, 1f, 0.8f),
                _ => new Color(1f, 1f, 1f, 0.35f)
            };

            Vector3 dir = Vector3.right * (Application.isPlaying ? FacingDirection : 1);
            Gizmos.DrawLine(transform.position + Vector3.up * 0.45f, transform.position + Vector3.up * 0.45f + dir * detectionRange);

            if (bodyCollider != null)
            {
                Bounds b = bodyCollider.bounds;
                Vector3 wallOrigin = new Vector3(b.center.x + FacingDirection * (b.extents.x * 0.85f), b.center.y, 0f);
                Gizmos.color = Color.yellow;
                Gizmos.DrawLine(wallOrigin, wallOrigin + dir * wallCheckDistance);

                Vector3 ledgeOrigin = new Vector3(b.center.x + FacingDirection * (b.extents.x + ledgeCheckAhead), b.min.y + 0.15f, 0f);
                Gizmos.color = Color.green;
                Gizmos.DrawLine(ledgeOrigin, ledgeOrigin + Vector3.down * ledgeCheckDepth);
            }
        }
    }
}
