using UnityEngine;

namespace KernelKnight.Environment
{
    [RequireComponent(typeof(BoxCollider2D))]
    public class ChasmRespawnTrigger : MonoBehaviour
    {
        [Tooltip("Posisi aman tempat Bit kembali jika jatuh ke jurang")]
        [SerializeField] private Vector3 safeRespawnPosition = new Vector3(33.8f, -5.25f, 0f);

        public void Configure(Vector3 respawnPos)
        {
            safeRespawnPosition = respawnPos;
            var col = GetComponent<BoxCollider2D>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        private void Reset()
        {
            var col = GetComponent<BoxCollider2D>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;

            var health = other.GetComponentInParent<KernelKnight.Player.PlayerHealthController>();
            if (health != null && health.IsDead) return;

            var playerCtrl = other.GetComponentInParent<KernelKnight.Player.PlayerController>();
            var combat = other.GetComponentInParent<KernelKnight.Player.PlayerCombatController>();

            playerCtrl?.CancelDash();
            playerCtrl?.CancelSuperJump();
            health?.CancelHealing();
            combat?.CancelActiveCombatForDash();

            other.transform.position = safeRespawnPosition;
            var rb = other.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.position = safeRespawnPosition;
                rb.linearVelocity = Vector2.zero;
            }

            health?.TakeHazardDamage(1);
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
        }
    }
}
