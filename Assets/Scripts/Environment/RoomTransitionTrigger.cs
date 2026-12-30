using UnityEngine;

namespace KernelKnight.Environment
{
    [RequireComponent(typeof(BoxCollider2D))]
    public class RoomTransitionTrigger : MonoBehaviour
    {
        [Header("Target Scene")]
        [Tooltip("Nama scene tujuan (harus terdaftar di File -> Build Profiles / Build Settings)")]
        [SerializeField] private string targetSceneName;

        [Tooltip("SpawnId tujuan di scene target (misal: FromLeft atau FromRight)")]
        [SerializeField] private string targetSpawnId = "FromLeft";

        public void Configure(string sceneName, string spawnId)
        {
            targetSceneName = sceneName;
            targetSpawnId = spawnId;

            var col = GetComponent<BoxCollider2D>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        public void SetTransitionActive(bool active)
        {
            GetComponent<BoxCollider2D>().isTrigger = active;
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
            if (string.IsNullOrEmpty(targetSceneName)) return;
            if (!other.CompareTag("Player")) return;
            if (SceneTransitionManager.IsTransitioning) return;

            var health = other.GetComponentInParent<KernelKnight.Player.PlayerHealthController>();
            if (health != null && health.IsDead) return;

            SceneTransitionManager.TransitionToScene(targetSceneName, targetSpawnId);
        }

        private void OnDrawGizmos()
        {
            var col = GetComponent<BoxCollider2D>();
            if (col == null) return;

            Gizmos.color = new Color(0.15f, 0.95f, 1f, 0.35f);
            Vector3 center = transform.TransformPoint(col.offset);
            Vector3 size = Vector3.Scale(col.size, transform.lossyScale);
            Gizmos.DrawCube(center, size);

            Gizmos.color = new Color(0.15f, 0.95f, 1f, 0.95f);
            Gizmos.DrawWireCube(center, size);
        }
    }
}
