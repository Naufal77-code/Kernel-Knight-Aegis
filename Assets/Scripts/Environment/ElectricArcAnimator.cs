using UnityEngine;

namespace KernelKnight.Environment
{
    /// <summary>
    /// Lightweight zero-allocation sprite frame animator for crackling high-voltage electric arcs.
    /// Cycles multi-frame lightning sprites across one or more horizontal tiled segments with
    /// staggered frame offsets and flip variations so the electricity looks continuously alive.
    /// </summary>
    public class ElectricArcAnimator : MonoBehaviour
    {
        [Header("Animation")]
        [SerializeField] private Sprite[] frames;
        [SerializeField] private SpriteRenderer[] segmentRenderers;
        [SerializeField, Min(1f)] private float framesPerSecond = 15f;
        [SerializeField] private bool randomizeFlips = true;
        [SerializeField, Range(0f, 0.4f)] private float flickerIntensity = 0.14f;
        [SerializeField] private Color baseTint = Color.white;

        private float frameTimer;
        private int stepCounter;
        private Vector3[] segmentBaseScales;
        private Color activeTint = Color.white;
        private float currentVerticalScale = 1f;

        public void Configure(
            Sprite[] arcFrames,
            SpriteRenderer[] segments,
            float fps = 15f,
            Color? customTint = null,
            bool enableFlips = true)
        {
            frames = arcFrames;
            segmentRenderers = segments;
            framesPerSecond = Mathf.Max(1f, fps);
            randomizeFlips = enableFlips;
            if (customTint.HasValue)
            {
                baseTint = customTint.Value;
                activeTint = customTint.Value;
            }
            CacheBaseScales();
            ApplyFrame(0);
        }

        public void SetExternalVisualState(Color tint, float verticalScale)
        {
            activeTint = new Color(
                baseTint.r * tint.r,
                baseTint.g * tint.g,
                baseTint.b * tint.b,
                baseTint.a * tint.a
            );
            currentVerticalScale = Mathf.Max(0.05f, verticalScale);
            ApplyTintAndScale();
        }

        private void Awake()
        {
            activeTint = baseTint;
            CacheBaseScales();
            ApplyFrame(0);
        }

        private void CacheBaseScales()
        {
            if (segmentRenderers == null)
            {
                segmentBaseScales = null;
                return;
            }
            segmentBaseScales = new Vector3[segmentRenderers.Length];
            for (int i = 0; i < segmentRenderers.Length; i++)
            {
                segmentBaseScales[i] = (segmentRenderers[i] != null)
                    ? segmentRenderers[i].transform.localScale
                    : Vector3.one;
            }
        }

        private void Update()
        {
            if (frames == null || frames.Length == 0 || segmentRenderers == null || segmentRenderers.Length == 0)
            {
                return;
            }

            float stepDur = 1f / Mathf.Max(1f, framesPerSecond);
            frameTimer += Time.deltaTime;
            if (frameTimer >= stepDur)
            {
                int advance = Mathf.Max(1, Mathf.FloorToInt(frameTimer / stepDur));
                frameTimer -= advance * stepDur;
                stepCounter += advance;
                ApplyFrame(stepCounter);
            }
            else if (flickerIntensity > 0.001f)
            {
                ApplyTintAndScale();
            }
        }

        private void ApplyFrame(int step)
        {
            if (frames == null || frames.Length == 0 || segmentRenderers == null) return;

            int count = frames.Length;
            for (int i = 0; i < segmentRenderers.Length; i++)
            {
                SpriteRenderer sr = segmentRenderers[i];
                if (sr == null) continue;

                int idx = (step + i * 2) % count;
                if (idx < 0) idx += count;
                sr.sprite = frames[idx];

                if (randomizeFlips)
                {
                    int cycleX = (step + i * 3) / count;
                    int cycleY = (step + i * 5) / (count * 2);
                    sr.flipX = ((cycleX + i) & 1) == 1;
                    sr.flipY = (cycleY & 1) == 1;
                }
            }

            ApplyTintAndScale();
        }

        private void ApplyTintAndScale()
        {
            if (segmentRenderers == null) return;

            for (int i = 0; i < segmentRenderers.Length; i++)
            {
                SpriteRenderer sr = segmentRenderers[i];
                if (sr == null) continue;

                float pulse = 0.5f + 0.5f * Mathf.Sin((Time.time * 38f) + (i * 1.9f));
                Color c = activeTint;
                c.a = Mathf.Clamp01(activeTint.a * (1f - flickerIntensity * (1f - pulse)));
                sr.color = c;

                if (segmentBaseScales != null && i < segmentBaseScales.Length)
                {
                    Vector3 bs = segmentBaseScales[i];
                    sr.transform.localScale = new Vector3(bs.x, bs.y * currentVerticalScale, bs.z);
                }
            }
        }
    }
}
