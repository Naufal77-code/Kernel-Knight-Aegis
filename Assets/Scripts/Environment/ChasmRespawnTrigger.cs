using UnityEngine;
using KernelKnight.Player;

namespace KernelKnight.Environment
{
    /// <summary>
    /// Hollow Knight-style chasm fall recovery: deals 1 hazard damage and returns Bit
    /// to the safe ledge on the side they jumped from (preventing backtracking skips).
    /// If Integrity hits 0, PlayerHealthController automatically returns Bit to the last Checkpoint.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class ChasmRespawnTrigger : MonoBehaviour
    {
        [Tooltip("Posisi aman default (atau sisi kiri) tempat Bit kembali jika jatuh ke jurang")]
        [SerializeField] private Vector3 safeRespawnPosition = new Vector3(33.8f, -5.25f, 0f);

        [Tooltip("Prioritaskan posisi pijak aman terakhir sebelum jatuh ke jurang (saat tidak memakai side-aware respawn)")]
        [SerializeField] private bool preferLastSafeGroundPosition = true;

        [Tooltip("Opsional: posisi aman sisi kanan untuk jembatan putus dua arah")]
        [SerializeField] private bool useSideAwareRespawn = false;
        [SerializeField] private Vector3 rightSafeRespawnPosition;
        [SerializeField] private int hazardDamage = 1;
        [SerializeField] private float retriggerCooldown = 0.25f;

        private PlayerController cachedPlayer;
        private bool lastGroundedOnRight;
        private float nextAllowedTriggerTime = -10f;

        public void Configure(Vector3 respawnPos, int damage = 1)
        {
            safeRespawnPosition = respawnPos;
            rightSafeRespawnPosition = respawnPos;
            useSideAwareRespawn = false;
            hazardDamage = Mathf.Max(1, damage);
            EnsureTriggerCollider();
        }

        public void Configure(Vector3 leftRespawnPos, Vector3 rightRespawnPos, int damage = 1)
        {
            safeRespawnPosition = leftRespawnPos;
            rightSafeRespawnPosition = rightRespawnPos;
            useSideAwareRespawn = true;
            hazardDamage = Mathf.Max(1, damage);
            EnsureTriggerCollider();
        }

        private void Reset()
        {
            EnsureTriggerCollider();
        }

        private void Awake()
        {
            EnsureTriggerCollider();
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
                lastGroundedOnRight = cachedPlayer.transform.position.x > transform.position.x;
            }
        }

        private void EnsureTriggerCollider()
        {
            var col = GetComponent<BoxCollider2D>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (Time.time < nextAllowedTriggerTime) return;
            if (SceneTransitionManager.IsTransitioning) return;
            if (other == null) return;

            var health = other.GetComponentInParent<PlayerHealthController>();
            if (!other.CompareTag("Player") && health == null) return;
            if (health == null || health.IsDead) return;

            nextAllowedTriggerTime = Time.time + retriggerCooldown;

            Transform playerRoot = health.transform;
            var playerCtrl = other.GetComponentInParent<PlayerController>();
            var combat = other.GetComponentInParent<PlayerCombatController>();
            var rb = playerRoot.GetComponent<Rigidbody2D>();
            if (rb == null) rb = other.GetComponentInParent<Rigidbody2D>();

            playerCtrl?.CancelDash();
            playerCtrl?.CancelSuperJump();
            health.CancelHealing();
            combat?.CancelActiveCombatForDash();

            Vector3 targetPos;
            if (useSideAwareRespawn)
            {
                targetPos = lastGroundedOnRight ? rightSafeRespawnPosition : safeRespawnPosition;
            }
            else if (preferLastSafeGroundPosition && playerCtrl != null && playerCtrl.HasSafeGroundPosition)
            {
                targetPos = playerCtrl.LastSafeGroundPosition + Vector3.up * 0.15f;
            }
            else
            {
                targetPos = safeRespawnPosition;
            }

            playerRoot.position = targetPos;
            if (rb != null)
            {
                rb.position = targetPos;
                rb.linearVelocity = Vector2.zero;
            }

            var camFollow = FindFirstObjectByType<CameraFollow2D>();
            if (camFollow != null)
            {
                camFollow.SnapToTarget();
            }
            health.TakeHazardDamage(hazardDamage);
        }

        private void OnDrawGizmos()
        {
            var col = GetComponent<BoxCollider2D>();
            if (col == null) return;

            Gizmos.color = new Color(1f, 0.2f, 0.4f, 0.35f);
            Vector3 center = transform.TransformPoint(col.offset);
            Vector3 size = Vector3.Scale(col.size, transform.lossyScale);
            Gizmos.DrawCube(center, size);

            Gizmos.color = new Color(1f, 0.2f, 0.4f, 0.95f);
            Gizmos.DrawWireCube(center, size);
            Gizmos.DrawLine(center, safeRespawnPosition);
            Gizmos.DrawWireSphere(safeRespawnPosition, 0.3f);

            if (useSideAwareRespawn)
            {
                Gizmos.color = new Color(0.3f, 0.95f, 1f, 0.95f);
                Gizmos.DrawLine(center, rightSafeRespawnPosition);
                Gizmos.DrawWireSphere(rightSafeRespawnPosition, 0.3f);
            }
        }
    }
}
