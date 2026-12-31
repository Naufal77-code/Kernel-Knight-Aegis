using System;
using System.Collections;
using UnityEngine;
using KernelKnight.Player;

namespace KernelKnight.Combat
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Collider2D))]
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(Animator))]
    public abstract class EnemyBase : MonoBehaviour, IDamageable, IPogoable
    {
        [Header("Base Stats")]
        [SerializeField] protected float maxHealth = 60f;
        [SerializeField] protected float currentHealth;
        [SerializeField] protected float contactDamage = 1f;
        [SerializeField] protected float knockbackForceToPlayer = 7.5f;
        [Range(0f, 1f)]
        [SerializeField] protected float knockbackResistance = 0.25f;
        [SerializeField] protected float bufferRewardOnKill = 8f;
        [SerializeField] protected int dataPacketDropCount = 3;
        [SerializeField] protected int dataValuePerPacket = 5;

        [Header("Feedback & Timing")]
        [SerializeField] protected float hitFlashDuration = 0.08f;
        [SerializeField] protected float hitKnockbackLockDuration = 0.16f;
        [SerializeField] protected float deathAnimDuration = 0.55f;
        [SerializeField] protected float contactCheckPadding = -0.12f;
        [SerializeField] protected float parryCheckPadding = 0.35f;
        [SerializeField] protected bool autoDestroyOnDeath = true;
        [SerializeField] protected bool stayDefeatedPermanently = false;
        [SerializeField] protected bool countTowardProfileProgress = true;
        [SerializeField] protected Color hitFlashColor = new Color(1f, 0.55f, 0.55f, 1f);

        public float MaxHealth => maxHealth;
        public float CurrentHealth => currentHealth;
        public bool IsDead { get; protected set; }
        public bool IsStaggered { get; protected set; }
        public int FacingDirection { get; protected set; } = 1;

        public event Action OnEnemyDied;

        protected Rigidbody2D rb;
        protected Collider2D bodyCollider;
        protected SpriteRenderer spriteRenderer;
        protected Animator animator;

        protected Transform playerTransform;
        protected PlayerCombatController playerCombat;
        protected PlayerHealthController playerHealth;

        protected Color baseColor = Color.white;
        protected Color activeTint = Color.white;
        protected Vector3 initialScale = Vector3.one;
        protected float knockbackLockTimer;
        private string persistentEnemyId;

        private Coroutine hitFlashRoutine;
        private Coroutine pogoSquishRoutine;

        protected virtual void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<Collider2D>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            animator = GetComponent<Animator>();

            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer != -1)
            {
                gameObject.layer = enemyLayer;
            }

            if (rb != null)
            {
                rb.freezeRotation = true;
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            }

            if (spriteRenderer != null)
            {
                baseColor = spriteRenderer.color;
                activeTint = baseColor;
            }

            initialScale = transform.localScale;
            currentHealth = maxHealth;

            persistentEnemyId = $"{gameObject.scene.name}/{gameObject.name}";
            if (stayDefeatedPermanently && ProfileSaveSystem.IsEnemyDefeated(persistentEnemyId))
            {
                IsDead = true;
                gameObject.SetActive(false);
            }
        }

        protected virtual void Start()
        {
            FindPlayerReference();
        }

        protected virtual void Update()
        {
            if (IsDead) return;

            if (knockbackLockTimer > 0f)
            {
                knockbackLockTimer -= Time.deltaTime;
            }

            if (playerTransform == null)
            {
                FindPlayerReference();
            }
        }

        protected void FindPlayerReference()
        {
            if (playerCombat == null)
            {
                playerCombat = FindAnyObjectByType<PlayerCombatController>();
            }

            if (playerCombat != null)
            {
                playerTransform = playerCombat.transform;
                playerHealth = playerTransform.GetComponentInParent<PlayerHealthController>();
                IgnorePlayerCollisions();
                return;
            }

            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                playerTransform = playerObj.transform;
                playerCombat = playerObj.GetComponent<PlayerCombatController>();
                playerHealth = playerObj.GetComponentInParent<PlayerHealthController>();
                IgnorePlayerCollisions();
            }
        }

        protected bool IsPlayerDead()
        {
            if (playerHealth == null && playerTransform != null)
            {
                playerHealth = playerTransform.GetComponentInParent<PlayerHealthController>();
            }
            return playerHealth != null && playerHealth.IsDead;
        }

        private void IgnorePlayerCollisions()
        {
            if (bodyCollider == null || playerTransform == null) return;

            Collider2D[] playerColliders = playerTransform.GetComponentsInChildren<Collider2D>(true);
            foreach (Collider2D pCol in playerColliders)
            {
                if (pCol != null && pCol != bodyCollider)
                {
                    Physics2D.IgnoreCollision(bodyCollider, pCol, true);
                }
            }
        }

        public void SetCountTowardProfileProgress(bool enabled)
        {
            countTowardProfileProgress = enabled;
        }

        public void SetInitialFacing(int direction)
        {
            SetFacing(direction);
        }

        public virtual void TakeDamage(float damage, Vector2 knockbackDirection, float knockbackForce)
        {
            if (IsDead || damage <= 0f) return;

            currentHealth = Mathf.Max(0f, currentHealth - damage);

            TriggerHitFlash();
            AudioManager.Instance?.PlaySfx(AudioManager.Instance.enemyHitSfx, 1.0f, 0.08f);

            float effectiveForce = knockbackForce * (1f - Mathf.Clamp01(knockbackResistance));
            if (rb != null && effectiveForce > 0.01f)
            {
                Vector2 dir = knockbackDirection.sqrMagnitude > 0.0001f
                    ? knockbackDirection.normalized
                    : new Vector2(-FacingDirection, 0f);

                float vy = rb.gravityScale > 0f
                    ? Mathf.Max(rb.linearVelocity.y, 2.2f)
                    : dir.y * effectiveForce;

                rb.linearVelocity = new Vector2(dir.x * effectiveForce, vy);
                knockbackLockTimer = hitKnockbackLockDuration;
            }

            if (currentHealth <= 0f)
            {
                Die();
            }
        }

        protected void TriggerHitFlash()
        {
            if (hitFlashRoutine != null) StopCoroutine(hitFlashRoutine);
            hitFlashRoutine = StartCoroutine(HitFlashCoroutine());
        }

        protected virtual void Die()
        {
            if (IsDead) return;

            IsDead = true;
            IsStaggered = false;
            StopAllCoroutines();

            if (bodyCollider != null)
            {
                bodyCollider.enabled = false;
            }

            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.gravityScale = 0f;
                rb.bodyType = RigidbodyType2D.Kinematic;
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.color = baseColor;
            }

            transform.localScale = initialScale;
            PlayAnimState("Death", true);
            AudioManager.Instance?.PlaySfx(AudioManager.Instance.enemyDeathSfx, 0.85f, 0.05f);

            PlayerHealthController rewardHealth = playerHealth != null
                ? playerHealth
                : (playerTransform != null ? playerTransform.GetComponentInParent<PlayerHealthController>() : null);
            if (rewardHealth == null)
            {
                rewardHealth = FindAnyObjectByType<PlayerHealthController>();
            }
            if (rewardHealth != null && bufferRewardOnKill > 0f)
            {
                rewardHealth.AddBuffer(bufferRewardOnKill * ProfileSaveSystem.GetBufferGainMultiplier());
            }

            if (dataPacketDropCount > 0 && dataValuePerPacket > 0)
            {
                KernelKnight.Gameplay.DataPacketPickup.SpawnBurst(transform.position, dataPacketDropCount, dataValuePerPacket);
            }

            KernelKnight.UI.AegisCyberOsOverlay.NotifyEnemyPurged(gameObject.name, dataPacketDropCount * dataValuePerPacket);

            if (countTowardProfileProgress)
            {
                try
                {
                    ProfileSaveSystem.RecordEnemyDefeated(persistentEnemyId);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[EnemyBase] RecordEnemyDefeated skipped: {ex.Message}");
                }
            }

            OnEnemyDied?.Invoke();

            if (autoDestroyOnDeath)
            {
                Destroy(gameObject, deathAnimDuration);
            }
        }

        public virtual bool OnPogoHit(Vector2 hitPoint)
        {
            if (IsDead) return false;

            if (pogoSquishRoutine != null) StopCoroutine(pogoSquishRoutine);
            pogoSquishRoutine = StartCoroutine(PogoSquishCoroutine());
            return true;
        }

        protected bool TryDealContactOrAttackDamage(bool allowParry, float damageAmount, out bool wasParried)
        {
            wasParried = false;
            if (IsDead || IsStaggered || bodyCollider == null || IsPlayerDead()) return false;

            Bounds b = bodyCollider.bounds;

            if (allowParry)
            {
                Vector2 parryBoxSize = new Vector2(
                    Mathf.Max(0.4f, b.size.x + parryCheckPadding * 2f),
                    Mathf.Max(0.4f, b.size.y + parryCheckPadding * 2f));
                Collider2D[] parryHits = Physics2D.OverlapBoxAll(b.center, parryBoxSize, 0f);
                foreach (Collider2D pHit in parryHits)
                {
                    if (pHit == null || pHit.gameObject == gameObject) continue;
                    if (!pHit.CompareTag("Player") && pHit.GetComponentInParent<PlayerCombatController>() == null) continue;

                    PlayerCombatController combat = pHit.GetComponentInParent<PlayerCombatController>();
                    if (combat != null && combat.CheckParrySuccess(gameObject))
                    {
                        wasParried = true;
                        return false;
                    }
                }
            }

            Vector2 boxSize = new Vector2(
                Mathf.Max(0.25f, b.size.x + contactCheckPadding * 2f),
                Mathf.Max(0.25f, b.size.y + contactCheckPadding * 2f));
            Collider2D[] hits = Physics2D.OverlapBoxAll(b.center, boxSize, 0f);

            foreach (Collider2D hit in hits)
            {
                if (hit == null || hit.gameObject == gameObject) continue;
                if (!hit.CompareTag("Player") && hit.GetComponentInParent<PlayerCombatController>() == null) continue;

                IDamageable playerDamageable = hit.GetComponentInParent<IDamageable>();
                if (playerDamageable != null)
                {
                    Vector2 kbDir = (hit.transform.position - transform.position).normalized;
                    if (Mathf.Abs(kbDir.x) < 0.25f)
                    {
                        kbDir.x = (hit.transform.position.x >= transform.position.x) ? 1f : -1f;
                    }

                    playerDamageable.TakeDamage(damageAmount, kbDir.normalized, knockbackForceToPlayer);
                    return true;
                }
            }

            return false;
        }

        protected bool TryDealBoxAttackDamage(
            Vector2 center,
            Vector2 size,
            bool allowParry,
            float damageAmount,
            out bool wasParried,
            GameObject parryTargetOverride = null)
        {
            wasParried = false;
            if (IsDead || IsStaggered || IsPlayerDead()) return false;

            if (allowParry)
            {
                Vector2 parryBoxSize = new Vector2(
                    Mathf.Max(0.4f, size.x + parryCheckPadding * 2f),
                    Mathf.Max(0.4f, size.y + parryCheckPadding * 2f));
                Collider2D[] parryHits = Physics2D.OverlapBoxAll(center, parryBoxSize, 0f);
                foreach (Collider2D pHit in parryHits)
                {
                    if (pHit == null || pHit.gameObject == gameObject) continue;
                    if (!pHit.CompareTag("Player") && pHit.GetComponentInParent<PlayerCombatController>() == null) continue;

                    PlayerCombatController combat = pHit.GetComponentInParent<PlayerCombatController>();
                    if (combat != null && combat.CheckParrySuccess(parryTargetOverride != null ? parryTargetOverride : gameObject))
                    {
                        wasParried = true;
                        return false;
                    }
                }
            }

            Vector2 damageBoxSize = new Vector2(
                Mathf.Max(0.25f, size.x),
                Mathf.Max(0.25f, size.y));
            Collider2D[] hits = Physics2D.OverlapBoxAll(center, damageBoxSize, 0f);

            foreach (Collider2D hit in hits)
            {
                if (hit == null || hit.gameObject == gameObject) continue;
                if (!hit.CompareTag("Player") && hit.GetComponentInParent<PlayerCombatController>() == null) continue;

                IDamageable playerDamageable = hit.GetComponentInParent<IDamageable>();
                if (playerDamageable != null)
                {
                    Vector2 kbDir = (hit.transform.position - (Vector3)center).normalized;
                    if (Mathf.Abs(kbDir.x) < 0.25f)
                    {
                        kbDir.x = (hit.transform.position.x >= center.x) ? 1f : -1f;
                    }

                    playerDamageable.TakeDamage(damageAmount, kbDir.normalized, knockbackForceToPlayer);
                    return true;
                }
            }

            return false;
        }

        protected void SetFacing(int dir)
        {
            FacingDirection = dir >= 0 ? 1 : -1;
            if (spriteRenderer != null)
            {
                spriteRenderer.flipX = FacingDirection < 0;
            }
        }

        protected void Flip()
        {
            SetFacing(-FacingDirection);
        }

        protected void SetTint(Color color)
        {
            activeTint = color;
            if (spriteRenderer != null)
            {
                spriteRenderer.color = color;
            }
        }

        protected void PlayAnimState(string stateName, bool restart = false)
        {
            if (animator == null || animator.runtimeAnimatorController == null) return;

            int hash = Animator.StringToHash(stateName);
            if (!animator.HasState(0, hash)) return;

            if (restart)
            {
                animator.Play(hash, 0, 0f);
            }
            else
            {
                AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
                if (info.shortNameHash != hash)
                {
                    animator.Play(hash, 0, 0f);
                }
            }
        }

        private IEnumerator HitFlashCoroutine()
        {
            if (spriteRenderer != null)
            {
                // Keep flash clearly visible even when sprite base tint is Color.white
                spriteRenderer.color = hitFlashColor;
                transform.localScale = new Vector3(initialScale.x * 1.07f, initialScale.y * 1.07f, initialScale.z);
                yield return new WaitForSeconds(hitFlashDuration * 0.5f);
                spriteRenderer.color = Color.white;
                yield return new WaitForSeconds(hitFlashDuration * 0.5f);
                spriteRenderer.color = activeTint;
                transform.localScale = initialScale;
            }

            hitFlashRoutine = null;
        }

        private IEnumerator PogoSquishCoroutine()
        {
            transform.localScale = new Vector3(initialScale.x * 1.22f, initialScale.y * 0.78f, initialScale.z);
            yield return new WaitForSeconds(0.10f);
            transform.localScale = initialScale;
            pogoSquishRoutine = null;
        }
    }
}
