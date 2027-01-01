using System.Collections;
using KernelKnight.Player;
using UnityEngine;

namespace KernelKnight.Combat
{
    public class BossEnergyPillar : MonoBehaviour
    {
        [Header("Pillar Timing")]
        [SerializeField] private float warningDuration = 0.75f;
        [SerializeField] private float activeDuration = 0.45f;
        [SerializeField] private float fadeOutDuration = 0.20f;

        [Header("Pillar Damage & Size")]
        [SerializeField] private float damage = 1f;
        [SerializeField] private float pillarWidth = 1.45f;
        [SerializeField] private float pillarHeight = 7.5f;

        private SpriteRenderer pillarRenderer;
        private SpriteRenderer floorGlowRenderer;
        private bool hasHitPlayer;
        private bool lifecycleStarted;

        private static Sprite cachedPillarSprite;
        private static Sprite cachedFloorGlowSprite;

        private void Awake()
        {
            EnsureRenderers();
        }

        private void Start()
        {
            if (!lifecycleStarted)
            {
                lifecycleStarted = true;
                StartCoroutine(PillarLifecycleRoutine());
            }
        }

        public void Initialize(float warningDur, float activeDur, float dmg = 1f)
        {
            warningDuration = Mathf.Max(0.15f, warningDur);
            activeDuration = Mathf.Max(0.15f, activeDur);
            damage = dmg;
            hasHitPlayer = false;

            EnsureRenderers();

            if (!lifecycleStarted)
            {
                lifecycleStarted = true;
                StartCoroutine(PillarLifecycleRoutine());
            }
        }

        private void EnsureRenderers()
        {
            if (pillarRenderer == null)
            {
                pillarRenderer = GetComponent<SpriteRenderer>();
                if (pillarRenderer == null)
                {
                    pillarRenderer = gameObject.AddComponent<SpriteRenderer>();
                }
            }

            pillarRenderer.sortingOrder = 13;
            if (pillarRenderer.sprite == null)
            {
                pillarRenderer.sprite = GetOrCreatePillarSprite();
            }

            if (floorGlowRenderer == null)
            {
                Transform glowChild = transform.Find("FloorGlow");
                if (glowChild == null)
                {
                    GameObject glowObj = new GameObject("FloorGlow");
                    glowObj.transform.SetParent(transform, false);
                    glowObj.transform.localPosition = new Vector3(0f, 0.06f, 0f);
                    glowChild = glowObj.transform;
                }

                floorGlowRenderer = glowChild.GetComponent<SpriteRenderer>();
                if (floorGlowRenderer == null)
                {
                    floorGlowRenderer = glowChild.gameObject.AddComponent<SpriteRenderer>();
                }
                floorGlowRenderer.sprite = GetOrCreateFloorGlowSprite();
                floorGlowRenderer.sortingOrder = 14;
            }
        }

        private IEnumerator PillarLifecycleRoutine()
        {
            // 1. Warning Phase: thin flickering purple beam, 0 damage
            float elapsed = 0f;
            while (elapsed < warningDuration)
            {
                float t = elapsed / warningDuration;
                float flicker = 0.5f + 0.5f * Mathf.Sin(elapsed * 32f);
                float alpha = Mathf.Lerp(0.45f, 0.92f, flicker);
                float warnWidth = Mathf.Lerp(0.32f, 0.58f, t);

                transform.localScale = new Vector3(warnWidth, pillarHeight, 1f);
                if (pillarRenderer != null)
                {
                    pillarRenderer.color = Color.Lerp(
                        new Color(0.90f, 0.35f, 1f, alpha),
                        new Color(1f, 0.88f, 1f, alpha),
                        flicker * 0.55f);
                }
                if (floorGlowRenderer != null)
                {
                    float glowScaleX = (pillarWidth / Mathf.Max(0.01f, warnWidth)) * Mathf.Lerp(0.65f, 1.05f, t);
                    floorGlowRenderer.transform.localScale = new Vector3(glowScaleX, 0.35f / pillarHeight, 1f);
                    floorGlowRenderer.color = new Color(0.84f, 0.48f, 1f, Mathf.Lerp(0.45f, 0.95f, flicker));
                }

                elapsed += Time.deltaTime;
                yield return null;
            }

            // 2. Eruption Phase: wide neon purple crystal column, deals 1 damage once
            AudioManager.Instance?.PlaySfx(AudioManager.Instance.bossEnergySfx, 0.55f, 0.08f);

            elapsed = 0f;
            var waitFixed = new WaitForFixedUpdate();
            Vector2 hitSize = new Vector2(pillarWidth * 0.85f, pillarHeight);

            while (elapsed < activeDuration)
            {
                float pulse = 0.92f + 0.14f * Mathf.Sin(elapsed * 42f);
                float currentWidth = pillarWidth * (elapsed < 0.06f ? Mathf.Lerp(0.55f, 1.12f, elapsed / 0.06f) : pulse);
                transform.localScale = new Vector3(currentWidth, pillarHeight, 1f);

                if (pillarRenderer != null)
                {
                    pillarRenderer.color = new Color(0.88f, 0.56f, 1f, 0.98f);
                }
                if (floorGlowRenderer != null)
                {
                    floorGlowRenderer.transform.localScale = new Vector3((pillarWidth * 1.45f) / Mathf.Max(0.01f, currentWidth), 0.55f / pillarHeight, 1f);
                    floorGlowRenderer.color = new Color(0.95f, 0.78f, 1f, 1f);
                }

                if (!hasHitPlayer)
                {
                    Vector2 hitCenter = new Vector2(transform.position.x, transform.position.y + pillarHeight * 0.5f);
                    Collider2D[] hits = Physics2D.OverlapBoxAll(hitCenter, hitSize, 0f);
                    for (int i = 0; i < hits.Length; i++)
                    {
                        Collider2D hit = hits[i];
                        if (hit == null || hit.gameObject == gameObject) continue;
                        if (!hit.CompareTag("Player") && hit.GetComponentInParent<PlayerCombatController>() == null) continue;

                        PlayerHealthController health = hit.GetComponentInParent<PlayerHealthController>();
                        if (health != null && health.IsDead) continue;

                        IDamageable damageable = hit.GetComponentInParent<IDamageable>();
                        if (damageable != null)
                        {
                            hasHitPlayer = true;
                            float dirX = hit.transform.position.x >= transform.position.x ? 1f : -1f;
                            damageable.TakeDamage(damage, new Vector2(dirX, 0.35f), 7.5f);
                            break;
                        }
                    }
                }

                elapsed += Time.fixedDeltaTime;
                yield return waitFixed;
            }

            // 3. Fade Out
            elapsed = 0f;
            while (elapsed < fadeOutDuration)
            {
                float t = Mathf.Clamp01(elapsed / fadeOutDuration);
                float alpha = 1f - t;
                float currentWidth = Mathf.Lerp(pillarWidth, 0.08f, t);

                transform.localScale = new Vector3(currentWidth, pillarHeight, 1f);
                if (pillarRenderer != null)
                {
                    pillarRenderer.color = new Color(0.72f, 0.30f, 1f, alpha);
                }
                if (floorGlowRenderer != null)
                {
                    floorGlowRenderer.color = new Color(0.72f, 0.30f, 1f, alpha);
                }

                elapsed += Time.deltaTime;
                yield return null;
            }

            Destroy(gameObject);
        }

        private static Sprite GetOrCreatePillarSprite()
        {
            if (cachedPillarSprite != null)
                return cachedPillarSprite;

            const int sq = 32;
            Texture2D sqTex = new Texture2D(sq, sq, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            Color outer = new Color(0.50f, 0.12f, 0.85f, 0.65f);
            Color mid = new Color(0.72f, 0.30f, 1.00f, 0.95f); // #B84DFF
            Color core = new Color(0.96f, 0.88f, 1.00f, 1.00f);

            for (int y = 0; y < sq; y++)
            {
                float ny = y / (float)(sq - 1);
                float verticalFade = ny > 0.85f ? 1f - ((ny - 0.85f) / 0.15f) : 1f;
                for (int x = 0; x < sq; x++)
                {
                    float nx = Mathf.Abs((x / (float)(sq - 1)) * 2f - 1f);
                    float edgeAlpha = Mathf.Clamp01(1f - Mathf.Pow(nx, 2.0f));
                    Color c = nx < 0.35f
                        ? Color.Lerp(core, mid, nx / 0.35f)
                        : Color.Lerp(mid, outer, (nx - 0.35f) / 0.65f);
                    c.a = edgeAlpha * verticalFade;
                    sqTex.SetPixel(x, y, c);
                }
            }

            sqTex.Apply();
            cachedPillarSprite = Sprite.Create(sqTex, new Rect(0, 0, sq, sq), new Vector2(0.5f, 0f), sq);
            cachedPillarSprite.hideFlags = HideFlags.HideAndDontSave;
            return cachedPillarSprite;
        }

        private static Sprite GetOrCreateFloorGlowSprite()
        {
            if (cachedFloorGlowSprite != null)
                return cachedFloorGlowSprite;

            const int sq = 32;
            Texture2D tex = new Texture2D(sq, sq, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            for (int y = 0; y < sq; y++)
            {
                float ny = (y / (float)(sq - 1)) * 2f - 1f;
                for (int x = 0; x < sq; x++)
                {
                    float nx = (x / (float)(sq - 1)) * 2f - 1f;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = Mathf.Clamp01(1f - d);
                    tex.SetPixel(x, y, new Color(0.95f, 0.72f, 1f, a * a));
                }
            }

            tex.Apply();
            cachedFloorGlowSprite = Sprite.Create(tex, new Rect(0, 0, sq, sq), new Vector2(0.5f, 0.5f), sq);
            cachedFloorGlowSprite.hideFlags = HideFlags.HideAndDontSave;
            return cachedFloorGlowSprite;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.72f, 0.30f, 1f, 0.8f);
            Vector3 center = new Vector3(transform.position.x, transform.position.y + pillarHeight * 0.5f, 0f);
            Gizmos.DrawWireCube(center, new Vector3(pillarWidth, pillarHeight, 0f));
        }
    }
}
