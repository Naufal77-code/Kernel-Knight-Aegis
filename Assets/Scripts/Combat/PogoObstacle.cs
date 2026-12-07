using UnityEngine;

namespace KernelKnight.Combat
{
    [RequireComponent(typeof(Collider2D))]
    public class PogoObstacle : MonoBehaviour, IPogoable
    {
        [Header("Pogo Reaction")]
        [SerializeField] private bool squishOnBounce = true;
        [SerializeField] private Color flashColor = Color.cyan;

        private SpriteRenderer sr;
        private MeshRenderer mr;
        private Color originalColor = Color.white;
        private Vector3 initialScale = Vector3.one;
        private Coroutine squishRoutine;

        private void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            mr = GetComponent<MeshRenderer>();
            initialScale = transform.localScale;

            if (sr != null) originalColor = sr.color;
            else if (mr != null && mr.sharedMaterial != null) originalColor = mr.sharedMaterial.color;
        }

        public bool OnPogoHit(Vector2 hitPoint)
        {
            Debug.Log($"<color=cyan><b>[POGO OBSTACLE]</b> Bit successfully bounced on {gameObject.name}!</color>");
            if (squishOnBounce)
            {
                if (squishRoutine != null) StopCoroutine(squishRoutine);
                squishRoutine = StartCoroutine(SquishFeedbackRoutine());
            }
            return true;
        }

        private System.Collections.IEnumerator SquishFeedbackRoutine()
        {
            try
            {
                transform.localScale = new Vector3(initialScale.x * 1.25f, initialScale.y * 0.75f, initialScale.z);
                SetColor(flashColor);

                yield return new WaitForSeconds(0.12f);
            }
            finally
            {
                transform.localScale = initialScale;
                SetColor(originalColor);
                squishRoutine = null;
            }
        }

        private void SetColor(Color c)
        {
            if (sr != null) sr.color = c;
            else if (mr != null && mr.material != null) mr.material.color = c;
        }
    }
}
