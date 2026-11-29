using UnityEngine;

namespace KernelKnight.Environment
{
    public class RoomSpawnPoint : MonoBehaviour
    {
        [Tooltip("ID unik titik masuk (misal: FromLeft, FromRight, FromTop, FromBottom)")]
        [SerializeField] private string spawnId = "FromLeft";

        [Tooltip("Arah hadap karakter saat spawn: 1 = kanan, -1 = kiri")]
        [SerializeField] private int facingDirection = 1;

        public string SpawnId => spawnId;
        public int FacingDirection => facingDirection >= 0 ? 1 : -1;

        public void Configure(string id, int facingDir)
        {
            spawnId = id;
            facingDirection = facingDir >= 0 ? 1 : -1;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.2f, 1f, 0.45f, 0.85f);
            Gizmos.DrawWireSphere(transform.position, 0.35f);
            Gizmos.DrawLine(transform.position, transform.position + new Vector3(FacingDirection * 0.9f, 0f, 0f));
        }
    }
}
