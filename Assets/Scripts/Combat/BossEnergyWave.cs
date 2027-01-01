using KernelKnight.Player;
using UnityEngine;

namespace KernelKnight.Combat
{
    public class BossEnergyWave : MonoBehaviour, IParryable
    {
        [Header("Wave Settings")]
        [SerializeField] private float speed = 11.5f;
        [SerializeField] private int direction = 1;
        [SerializeField] private float damage = 1f;
        [SerializeField] private float minX = 23f;
        [SerializeField] private float maxX = 41f;
        [SerializeField] private float maxLifetime = 3.5f;
        [SerializeField] private float parryBufferReward = 10f;
        [SerializeField] private float reflectedDamageToBoss = 4f;

        [Header("Hitbox")]
        [SerializeField] private Vector2 hitboxSize = new Vector2(1.5f, 1.25f);
        [SerializeField] private Vector2 parryPadding = new Vector2(0.45f, 0.30f);

        private SpriteRenderer spriteRenderer;
        private float elapsed;
        private bool hasResolved;
        private bool isReflected;
        private bool isInitialized;

        private static Sprite cachedWaveSprite;

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer == null)
            {
                spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
                spriteRenderer.sortingOrder = 14;
            }
            EnsureVisual();
        }

        public void Initialize(int dir, float moveSpeed, float arenaMinX, float arenaMaxX, float dmg = 1f, float reflectDmg = 4f)
        {
            direction = dir >= 0 ? 1 : -1;
            speed = Mathf.Max(0.5f, moveSpeed);
            minX = Mathf.Min(arenaMinX, arenaMaxX);
            maxX = Mathf.Max(arenaMinX, arenaMaxX);
            damage = dmg;
            reflectedDamageToBoss = reflectDmg;
            elapsed = 0f;
            hasResolved = false;
            isReflected = false;
            isInitialized = true;

            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
                if (spriteRenderer == null)
                {
                    spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
                    spriteRenderer.sortingOrder = 14;
                }
            }

            EnsureVisual();
            spriteRenderer.flipX = direction < 0;
        }

        private void EnsureVisual()
        {
            if (spriteRenderer == null || spriteRenderer.sprite != null)
                return;

            spriteRenderer.sprite = GetOrCreateWaveSprite();
            spriteRenderer.color = Color.white;
        }

        private static Sprite GetOrCreateWaveSprite()
        {
            if (cachedWaveSprite != null)
                return cachedWaveSprite;

            const int w = 96;
            const int h = 80;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            Color outerPurple = new Color(0.55f, 0.14f, 0.90f, 0.85f);
            Color neonPurple = new Color(0.72f, 0.30f, 1.00f, 1.00f); // #B84DFF
            Color brightCore = new Color(0.95f, 0.85f, 1.00f, 1.00f);

            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1); // 0 bottom, 1 top
                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)(w - 1); // 0 tail, 1 leading edge (facing right)
                    // Sweeping crescent blade curve
                    float curveX = 0.82f - 0.52f * Mathf.Pow(ny, 1.55f);
                    float thickness = Mathf.Lerp(0.42f, 0.08f, ny);
                    float distFromFront = curveX - nx;

                    if (distFromFront < -0.06f || distFromFront > thickness)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float frontFactor = 1f - Mathf.Clamp01(Mathf.Abs(distFromFront) / 0.12f);
                    float trailFade = distFromFront > 0f ? 1f - Mathf.Clamp01(distFromFront / thickness) : 1f;
                    float alpha = Mathf.Clamp01(trailFade * (0.4f + 0.6f * (1f - ny * 0.45f)));

                    Color c = Color.Lerp(outerPurple, neonPurple, trailFade);
                    c = Color.Lerp(c, brightCore, frontFactor * 0.85f);
                    c.a = alpha;
                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            cachedWaveSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 64f);
            cachedWaveSprite.hideFlags = HideFlags.HideAndDontSave;
            return cachedWaveSprite;
        }

        private void Update()
        {
            if (isReflected && !hasResolved)
            {
                TryHitBossWhenReflected();
            }
        }

        private void FixedUpdate()
        {
            if (hasResolved)
                return;

            float dt = Time.fixedDeltaTime;
            elapsed += dt;

            transform.position += new Vector3(direction * speed * dt, 0f, 0f);

            // Subtle energy pulse (keep bright cyan tint when reflected)
            if (spriteRenderer != null)
            {
                if (isReflected)
                {
                    spriteRenderer.color = new Color(0.45f, 1f, 1f, 1f);
                }
                else
                {
                    float pulse = 0.88f + 0.12f * Mathf.Sin(elapsed * 26f);
                    spriteRenderer.color = new Color(1f, pulse, 1f, 1f);
                }
            }

            if (elapsed >= maxLifetime ||
                (isInitialized && (transform.position.x < minX - 1.0f || transform.position.x > maxX + 1.0f)))
            {
                hasResolved = true;
                Destroy(gameObject);
                return;
            }

            if (isReflected)
            {
                TryHitBossWhenReflected();
                return;
            }

            Vector2 center = transform.position;

            // 1. Directional Parry check first (slightly generous box for crisp feel)
            Vector2 parryBox = hitboxSize + parryPadding;
            Collider2D[] parryHits = Physics2D.OverlapBoxAll(center, parryBox, 0f);
            for (int i = 0; i < parryHits.Length; i++)
            {
                Collider2D hit = parryHits[i];
                if (hit == null || hit.gameObject == gameObject) continue;
                if (!hit.CompareTag("Player") && hit.GetComponentInParent<PlayerCombatController>() == null) continue;

                PlayerHealthController health = hit.GetComponentInParent<PlayerHealthController>();
                if (health != null && health.IsDead) continue;

                PlayerCombatController combat = hit.GetComponentInParent<PlayerCombatController>();
                if (combat != null && combat.CheckParrySuccess(gameObject))
                {
                    if (!hasResolved)
                    {
                        OnParried(combat.gameObject);
                    }
                    return;
                }
            }

            // 2. Player damage check
            Collider2D[] hits = Physics2D.OverlapBoxAll(center, hitboxSize, 0f);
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
                    hasResolved = true;
                    damageable.TakeDamage(damage, new Vector2(direction, 0.2f), 8f);
                    Destroy(gameObject);
                    return;
                }
            }
        }

        private void TryHitBossWhenReflected()
        {
            if (hasResolved)
                return;

            Collider2D[] hits = Physics2D.OverlapBoxAll(transform.position, hitboxSize, 0f);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D hit = hits[i];
                if (hit == null || hit.gameObject == gameObject) continue;
                if (hit.CompareTag("Player") || hit.GetComponentInParent<PlayerCombatController>() != null) continue;

                TrojanGoliathBoss boss = hit.GetComponentInParent<TrojanGoliathBoss>();
                IDamageable target = boss != null ? (IDamageable)boss : hit.GetComponentInParent<IDamageable>();
                if (target != null)
                {
                    hasResolved = true;
                    target.TakeDamage(reflectedDamageToBoss, new Vector2(direction, 0f), 0f);
                    Destroy(gameObject);
                    return;
                }
            }
        }

        public void OnParried(GameObject parrier)
        {
            if (isReflected || hasResolved)
                return;

            if (parrier != null)
            {
                PlayerHealthController health = parrier.GetComponentInParent<PlayerHealthController>();
                if (health != null && parryBufferReward > 0f)
                {
                    health.AddBuffer(parryBufferReward);
                }
            }

            isReflected = true;
            direction = -direction;
            speed *= 1.35f;
            elapsed = 0f;

            if (spriteRenderer != null)
            {
                spriteRenderer.flipX = direction < 0;
                spriteRenderer.color = new Color(0.45f, 1f, 1f, 1f);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.72f, 0.30f, 1f, 0.85f);
            Gizmos.DrawWireCube(transform.position, hitboxSize);
        }
    }
}
