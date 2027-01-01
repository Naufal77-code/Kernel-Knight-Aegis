using UnityEngine;
using KernelKnight.Player;

namespace KernelKnight.Environment
{
    /// <summary>
    /// Periodic Firewall Laser Gate (vertical) or Electric Floor Surge (horizontal).
    /// Cycles cleanly through Idle -> Telegraph warning blink -> Active hazard -> Idle.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class TimedLaserHazard : MonoBehaviour
    {
        [Header("Cycle Timing (Seconds)")]
        [SerializeField] private bool alwaysActive = false;
        [SerializeField, Min(0.2f)] private float offDuration = 1.9f;
        [SerializeField, Min(0.15f)] private float telegraphDuration = 0.70f;
        [SerializeField, Min(0.2f)] private float activeDuration = 1.45f;
        [SerializeField] private float phaseOffset = 0f;

        [Header("Damage & Knockback")]
        [SerializeField] private int damage = 1;
        [SerializeField] private float knockbackForce = 8.5f;
        [SerializeField] private bool isHorizontalFloorSurge = false;

        [Header("Visuals")]
        [SerializeField] private Transform beamTransform;
        [SerializeField] private SpriteRenderer beamRenderer;
        [SerializeField] private SpriteRenderer[] emitterRenderers;
        [SerializeField] private ElectricArcAnimator arcAnimator;
        [SerializeField] private Color idleColor = new Color(0.75f, 0.35f, 1f, 0.08f);
        [SerializeField] private Color telegraphColor = new Color(0.45f, 0.96f, 1f, 0.72f);
        [SerializeField] private Color activeColor = new Color(1f, 1f, 1f, 1f);

        private BoxCollider2D hazardCollider;
        private Vector3 beamBaseScale = Vector3.one;
        private bool isActiveNow;

        public void Configure(
            float offSec,
            float warnSec,
            float onSec,
            float offsetSec,
            bool horizontalFloor = false,
            Color? customActiveColor = null,
            Transform customBeamTransform = null,
            SpriteRenderer customBeamRenderer = null,
            SpriteRenderer[] customEmitters = null,
            Color? customIdleColor = null,
            bool continuousAlwaysActive = false)
        {
            alwaysActive = continuousAlwaysActive;
            offDuration = Mathf.Max(0.2f, offSec);
            telegraphDuration = Mathf.Max(0.15f, warnSec);
            activeDuration = Mathf.Max(0.2f, onSec);
            phaseOffset = offsetSec;
            isHorizontalFloorSurge = horizontalFloor;
            if (customActiveColor.HasValue)
            {
                activeColor = customActiveColor.Value;
            }
            if (customIdleColor.HasValue)
            {
                idleColor = customIdleColor.Value;
            }
            if (customBeamTransform != null) beamTransform = customBeamTransform;
            if (customBeamRenderer != null) beamRenderer = customBeamRenderer;
            if (customEmitters != null) emitterRenderers = customEmitters;
            arcAnimator = GetComponent<ElectricArcAnimator>();

            var col = GetComponent<BoxCollider2D>();
            if (col != null) col.isTrigger = true;
        }

        private void Awake()
        {
            hazardCollider = GetComponent<BoxCollider2D>();
            if (arcAnimator == null) arcAnimator = GetComponent<ElectricArcAnimator>();
            if (beamTransform == null)
            {
                Transform childBeam = transform.Find("Beam");
                if (childBeam != null)
                {
                    beamTransform = childBeam;
                }
                else if (arcAnimator == null)
                {
                    beamTransform = transform;
                }
            }
            if (beamRenderer == null && beamTransform != null)
            {
                beamRenderer = beamTransform.GetComponent<SpriteRenderer>();
            }
            if (beamTransform != null)
            {
                beamBaseScale = beamTransform.localScale;
            }

            if (hazardCollider != null)
            {
                hazardCollider.isTrigger = true;
            }
        }

        private void Update()
        {
            if (alwaysActive)
            {
                float shimmer = 0.5f + 0.5f * Mathf.Sin((Time.time + phaseOffset) * 26f);
                Color c = activeColor;
                c.a = Mathf.Lerp(activeColor.a * 0.85f, activeColor.a, shimmer);
                SetState(true, c, thinFactor: Mathf.Lerp(0.92f, 1.08f, shimmer), emitterTint: Color.white);
                return;
            }

            float cycle = offDuration + telegraphDuration + activeDuration;
            if (cycle <= 0.01f) return;

            float t = Mathf.Repeat(Time.time + phaseOffset, cycle);

            if (t < offDuration)
            {
                SetState(false, idleColor, thinFactor: 0.22f, emitterTint: new Color(0.84f, 0.84f, 0.94f, 1f));
            }
            else if (t < offDuration + telegraphDuration)
            {
                float blink = 0.5f + 0.5f * Mathf.Sin((t - offDuration) * 34f);
                Color c = telegraphColor;
                c.a = Mathf.Lerp(0.18f, 0.82f, blink);
                Color eTint = Color.Lerp(Color.white, new Color(0.68f, 0.98f, 1f, 1f), blink * 0.65f);
                SetState(false, c, thinFactor: Mathf.Lerp(0.30f, 0.54f, blink), emitterTint: eTint);
            }
            else
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin((t - offDuration - telegraphDuration) * 28f);
                Color c = Color.Lerp(activeColor, Color.white, pulse * 0.20f);
                Color eTint = Color.Lerp(Color.white, new Color(1f, 0.82f, 1f, 1f), pulse * 0.35f);
                SetState(true, c, thinFactor: Mathf.Lerp(0.94f, 1.08f, pulse), emitterTint: eTint);
            }
        }

        private void SetState(bool active, Color visualColor, float thinFactor, Color emitterTint)
        {
            isActiveNow = active;
            if (hazardCollider != null && hazardCollider.enabled != active)
            {
                hazardCollider.enabled = active;
            }

            if (beamRenderer != null)
            {
                beamRenderer.color = visualColor;
            }

            if (beamTransform != null)
            {
                if (isHorizontalFloorSurge)
                {
                    beamTransform.localScale = new Vector3(beamBaseScale.x, beamBaseScale.y * thinFactor, beamBaseScale.z);
                }
                else
                {
                    beamTransform.localScale = new Vector3(beamBaseScale.x * thinFactor, beamBaseScale.y, beamBaseScale.z);
                }
            }

            if (arcAnimator != null)
            {
                arcAnimator.SetExternalVisualState(visualColor, thinFactor);
            }

            if (emitterRenderers != null)
            {
                for (int i = 0; i < emitterRenderers.Length; i++)
                {
                    if (emitterRenderers[i] != null)
                    {
                        emitterRenderers[i].color = emitterTint;
                    }
                }
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryHitPlayer(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            TryHitPlayer(other);
        }

        private void TryHitPlayer(Collider2D other)
        {
            if (SceneTransitionManager.IsTransitioning || KernelKnight.UI.PauseMenuController.IsPaused) return;
            if (!isActiveNow || other == null || !other.CompareTag("Player")) return;

            var health = other.GetComponentInParent<PlayerHealthController>();
            if (health == null || health.IsDead || health.IsInvulnerable) return;

            var playerCtrl = other.GetComponentInParent<PlayerController>();
            if (playerCtrl != null && playerCtrl.IsDashing && playerCtrl.IsInvulnerableDuringDash) return;

            float dirX = Mathf.Sign(health.transform.position.x - transform.position.x);
            if (Mathf.Approximately(dirX, 0f))
            {
                dirX = (playerCtrl != null) ? -playerCtrl.FacingDirection : -1f;
            }

            Vector2 knockDir = isHorizontalFloorSurge ? new Vector2(dirX * 0.5f, 1f) : new Vector2(dirX, 0.45f);
            health.TakeDamage(damage, knockDir.normalized, knockbackForce);
        }

        private void OnDrawGizmos()
        {
            var col = GetComponent<BoxCollider2D>();
            if (col == null) return;

            Vector3 center = transform.TransformPoint(col.offset);
            Vector3 size = Vector3.Scale(col.size, transform.lossyScale);
            Gizmos.color = isHorizontalFloorSurge
                ? new Color(0.25f, 0.9f, 1f, 0.35f)
                : new Color(1f, 0.18f, 0.82f, 0.35f);
            Gizmos.DrawCube(center, size);
            Gizmos.color = new Color(1f, 0.35f, 0.9f, 0.95f);
            Gizmos.DrawWireCube(center, size);
        }
    }
}
