using System.Collections;
using UnityEngine;

namespace KernelKnight.Environment
{
    /// <summary>
    /// Unstable holographic cyber-stone platform that shudders when Bit lands on it,
    /// collapses after a short grace window, and reconstructs cleanly after respawnDelay.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class CrumblingPlatform : MonoBehaviour
    {
        [Header("Timing")]
        [SerializeField, Min(0.15f)] private float crumbleDelay = 0.65f;
        [SerializeField, Min(0.5f)] private float respawnDelay = 2.8f;

        [Header("Visual Feedback")]
        [SerializeField] private float shakeAmplitude = 0.08f;
        [SerializeField] private Color warningColor = new Color(1f, 0.32f, 0.72f, 1f);
        [SerializeField] private float collapsedGhostAlpha = 0.14f;

        private BoxCollider2D platCollider;
        private SpriteRenderer sr;
        private Vector3 restLocalPos;
        private Vector3 restLocalScale;
        private Color baseColor = Color.white;
        private bool isCrumbling;

        public void Configure(float delaySeconds = 0.65f, float respawnSeconds = 2.8f)
        {
            crumbleDelay = Mathf.Max(0.15f, delaySeconds);
            respawnDelay = Mathf.Max(0.5f, respawnSeconds);
        }

        private void Awake()
        {
            platCollider = GetComponent<BoxCollider2D>();
            sr = GetComponent<SpriteRenderer>();
            restLocalPos = transform.localPosition;
            restLocalScale = transform.localScale;
            if (sr != null) baseColor = sr.color;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            TryTriggerCrumble(collision);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            TryTriggerCrumble(collision);
        }

        private void TryTriggerCrumble(Collision2D collision)
        {
            if (isCrumbling || collision == null || !collision.collider.CompareTag("Player")) return;

            bool landedOnTop = false;
            for (int i = 0; i < collision.contactCount; i++)
            {
                // Contact normal points from other collider toward this platform, so downward contact has normal.y < -0.35
                if (collision.GetContact(i).normal.y < -0.35f)
                {
                    landedOnTop = true;
                    break;
                }
            }

            if (!landedOnTop)
            {
                // Fallback check: player feet are at or above platform center
                if (collision.collider.bounds.min.y >= transform.position.y - 0.15f)
                {
                    landedOnTop = true;
                }
            }

            if (landedOnTop)
            {
                StartCoroutine(CrumbleCycleRoutine());
            }
        }

        private IEnumerator CrumbleCycleRoutine()
        {
            isCrumbling = true;

            // 1. Shake + magenta warning telegraph
            float elapsed = 0f;
            while (elapsed < crumbleDelay)
            {
                float progress = Mathf.Clamp01(elapsed / crumbleDelay);
                float amp = shakeAmplitude * Mathf.Lerp(0.45f, 1.35f, progress);
                transform.localPosition = restLocalPos + new Vector3(
                    Mathf.Sin(elapsed * 65f) * amp,
                    Mathf.Cos(elapsed * 52f) * (amp * 0.4f),
                    0f
                );

                if (sr != null)
                {
                    float flash = 0.5f + 0.5f * Mathf.Sin(elapsed * 28f);
                    sr.color = Color.Lerp(baseColor, warningColor, Mathf.Lerp(0.35f, 1f, progress) * (0.5f + 0.5f * flash));
                }

                elapsed += Time.deltaTime;
                yield return null;
            }

            // 2. Collapse (disable collision, keep faint ghost outline so player can read respawn spot)
            transform.localPosition = restLocalPos;
            if (platCollider != null) platCollider.enabled = false;
            if (sr != null)
            {
                Color ghost = baseColor;
                ghost.a = collapsedGhostAlpha;
                sr.color = ghost;
            }
            transform.localScale = new Vector3(restLocalScale.x, restLocalScale.y * 0.45f, restLocalScale.z);

            yield return new WaitForSeconds(respawnDelay);

            // 3. Reconstruct smoothly
            const float rebuildTime = 0.22f;
            float rebuildElapsed = 0f;
            while (rebuildElapsed < rebuildTime)
            {
                float t = Mathf.Clamp01(rebuildElapsed / rebuildTime);
                transform.localScale = new Vector3(
                    restLocalScale.x,
                    Mathf.Lerp(restLocalScale.y * 0.45f, restLocalScale.y, t),
                    restLocalScale.z
                );
                if (sr != null)
                {
                    Color c = Color.Lerp(new Color(0.45f, 0.95f, 1f, collapsedGhostAlpha), baseColor, t);
                    c.a = Mathf.Lerp(collapsedGhostAlpha, baseColor.a, t);
                    sr.color = c;
                }
                rebuildElapsed += Time.deltaTime;
                yield return null;
            }

            transform.localPosition = restLocalPos;
            transform.localScale = restLocalScale;
            if (sr != null) sr.color = baseColor;
            if (platCollider != null) platCollider.enabled = true;
            isCrumbling = false;
        }
    }
}
