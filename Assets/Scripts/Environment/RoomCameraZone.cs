using UnityEngine;

namespace KernelKnight.Environment
{
    [RequireComponent(typeof(BoxCollider2D))]
    public class RoomCameraZone : MonoBehaviour
    {
        [SerializeField] private Vector2 minBounds;
        [SerializeField] private Vector2 maxBounds;

        public void Configure(Vector2 zoneMin, Vector2 zoneMax)
        {
            minBounds = zoneMin;
            maxBounds = zoneMax;

            var col = GetComponent<BoxCollider2D>();
            if (col != null)
            {
                col.isTrigger = true;
                col.size = new Vector2(zoneMax.x - zoneMin.x, zoneMax.y - zoneMin.y);
                col.offset = Vector2.zero;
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
            ApplyBoundsIfPlayer(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            ApplyBoundsIfPlayer(other);
        }

        private void ApplyBoundsIfPlayer(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;

            var cam = Camera.main;
            CameraFollow2D follow = cam != null ? cam.GetComponent<CameraFollow2D>() : null;
            if (follow == null)
            {
                follow = FindFirstObjectByType<CameraFollow2D>();
            }

            if (follow != null)
            {
                follow.SetWorldBounds(minBounds, maxBounds);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.95f, 0.4f, 1f, 0.85f);
            Vector3 center = new Vector3((minBounds.x + maxBounds.x) * 0.5f, (minBounds.y + maxBounds.y) * 0.5f, 0f);
            Vector3 size = new Vector3(maxBounds.x - minBounds.x, maxBounds.y - minBounds.y, 0.1f);
            Gizmos.DrawWireCube(center, size);
        }
    }
}
