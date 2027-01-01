using System.Collections;
using UnityEngine;
using KernelKnight.Combat;
using KernelKnight.Player;

namespace KernelKnight.Environment
{
    /// <summary>
    /// Hollow Knight-style corrupted spikes: touching deals hazard damage and optionally
    /// respawns Bit at a safe nearby ledge, while Pogo-Slashing from above bounces Bit cleanly.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class CorruptedSpikeHazard : MonoBehaviour, IPogoable
    {
        [Header("Hazard Settings")]
        [SerializeField] private int damage = 1;
        [SerializeField] private bool respawnOnTouch = true;
        [SerializeField] private Vector3 safeRespawnPosition;
        [SerializeField] private bool useSideAwareRespawn = false;
        [SerializeField] private Vector3 rightSafeRespawnPosition;
        [SerializeField] private float pogoGraceDuration = 0.22f;

        [Header("Pogo Feedback")]
        [SerializeField] private Color pogoFlashColor = new Color(0.45f, 0.96f, 1f, 1f);

        private SpriteRenderer[] spriteRenderers;
        private Color[] baseColors;
        private Vector3 baseScale = Vector3.one;
        private float pogoGraceUntil = -10f;
        private Coroutine flashRoutine;
        private PlayerController cachedPlayer;
        private bool lastGroundedOnRight;

        public void Configure(Vector3 respawnPos, bool shouldRespawn = true, int hazardDamage = 1)
        {
            safeRespawnPosition = respawnPos;
            rightSafeRespawnPosition = respawnPos;
            useSideAwareRespawn = false;
            respawnOnTouch = shouldRespawn;
            damage = Mathf.Max(1, hazardDamage);

            var col = GetComponent<BoxCollider2D>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        public void ConfigureSideAware(Vector3 leftRespawnPos, Vector3 rightRespawnPos, int hazardDamage = 1)
        {
            safeRespawnPosition = leftRespawnPos;
            rightSafeRespawnPosition = rightRespawnPos;
            useSideAwareRespawn = true;
            respawnOnTouch = true;
            damage = Mathf.Max(1, hazardDamage);

            var col = GetComponent<BoxCollider2D>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        private void Awake()
        {
            spriteRenderers = GetComponentsInChildren<SpriteRenderer>();
            baseColors = new Color[spriteRenderers.Length];
            for (int i = 0; i < spriteRenderers.Length; i++)
            {
                baseColors[i] = spriteRenderers[i].color;
            }
            baseScale = transform.localScale;

            var col = GetComponent<BoxCollider2D>();
            if (col != null) col.isTrigger = true;
        }

        private void LateUpdate()
        {
            if (!useSideAwareRespawn) return;
            if (cachedPlayer == null)
            {
                GameObject playerObj = GameObject.FindWithTag("Player");
                if (playerObj != null) cachedPlayer = playerObj.GetComponent<PlayerController>();
            }
            if (cachedPlayer != null && cachedPlayer.IsGrounded)
            {
                float px = cachedPlayer.transform.position.x;
                float leftEdge = Mathf.Min(safeRespawnPosition.x, rightSafeRespawnPosition.x);
                float rightEdge = Mathf.Max(safeRespawnPosition.x, rightSafeRespawnPosition.x);
                if (px <= leftEdge + 1.2f)
                {
                    lastGroundedOnRight = false;
                }
                else if (px >= rightEdge - 1.2f)
                {
                    lastGroundedOnRight = true;
                }
            }
        }

        public bool OnPogoHit(Vector2 hitPoint)
        {
            pogoGraceUntil = Time.time + pogoGraceDuration;

            if (flashRoutine != null) StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(PogoFlashRoutine());
            return true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryDamagePlayer(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            TryDamagePlayer(other);
        }

        private void TryDamagePlayer(Collider2D other)
        {
            if (SceneTransitionManager.IsTransitioning || KernelKnight.UI.PauseMenuController.IsPaused) return;
            if (Time.time < pogoGraceUntil) return;
            if (other == null || !other.CompareTag("Player")) return;

            var health = other.GetComponentInParent<PlayerHealthController>();
            if (health == null || health.IsDead || health.IsInvulnerable) return;

            var playerCtrl = other.GetComponentInParent<PlayerController>();
            var combat = other.GetComponentInParent<PlayerCombatController>();

            // Give extra grace if Bit is currently rising from a Pogo bounce
            var rb = other.GetComponentInParent<Rigidbody2D>();
            if (rb != null && rb.linearVelocity.y > 4.5f && combat != null && combat.IsAttacking)
            {
                return;
            }

            if (respawnOnTouch)
            {
                playerCtrl?.CancelDash();
                playerCtrl?.CancelSuperJump();
                health.CancelHealing();
                combat?.CancelActiveCombatForDash();

                bool applied = health.TakeHazardDamage(damage);
                if (applied && !health.IsDead)
                {
                    Vector3 targetPos = (useSideAwareRespawn && lastGroundedOnRight)
                        ? rightSafeRespawnPosition
                        : safeRespawnPosition;
                    Transform root = health.transform;
                    root.position = targetPos;
                    if (rb != null)
                    {
                        rb.position = targetPos;
                        rb.linearVelocity = Vector2.zero;
                    }
                    FindAnyObjectByType<CameraFollow2D>()?.SnapToTarget();
                }
            }
            else
            {
                float dirX = Mathf.Sign(health.transform.position.x - transform.position.x);
                if (Mathf.Approximately(dirX, 0f)) dirX = -1f;
                health.TakeDamage(damage, new Vector2(dirX, 0.8f), 7.5f);
            }
        }

        private IEnumerator PogoFlashRoutine()
        {
            try
            {
                transform.localScale = new Vector3(baseScale.x * 1.04f, baseScale.y * 0.84f, baseScale.z);
                if (spriteRenderers != null)
                {
                    for (int i = 0; i < spriteRenderers.Length; i++)
                    {
                        if (spriteRenderers[i] != null) spriteRenderers[i].color = pogoFlashColor;
                    }
                }
                yield return new WaitForSeconds(0.11f);
            }
            finally
            {
                transform.localScale = baseScale;
                if (spriteRenderers != null && baseColors != null)
                {
                    for (int i = 0; i < spriteRenderers.Length; i++)
                    {
                        if (spriteRenderers[i] != null && i < baseColors.Length)
                        {
                            spriteRenderers[i].color = baseColors[i];
                        }
                    }
                }
                flashRoutine = null;
            }
        }

        private void OnDrawGizmos()
        {
            var col = GetComponent<BoxCollider2D>();
            if (col == null) return;

            Vector3 center = transform.TransformPoint(col.offset);
            Vector3 size = Vector3.Scale(col.size, transform.lossyScale);

            Gizmos.color = new Color(1f, 0.15f, 0.55f, 0.35f);
            Gizmos.DrawCube(center, size);
            Gizmos.color = new Color(1f, 0.2f, 0.65f, 0.95f);
            Gizmos.DrawWireCube(center, size);

            if (respawnOnTouch)
            {
                Gizmos.color = new Color(0.3f, 1f, 0.85f, 0.9f);
                Gizmos.DrawLine(center, safeRespawnPosition);
                Gizmos.DrawWireSphere(safeRespawnPosition, 0.25f);
            }
        }
    }
}
