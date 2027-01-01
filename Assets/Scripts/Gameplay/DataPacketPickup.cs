using UnityEngine;
using KernelKnight.Player;
using KernelKnight.UI;

namespace KernelKnight.Gameplay
{
    /// <summary>
    /// Bouncy magnetic Data Packet dropped by defeated enemies (AdCrawler, SpyMoth).
    /// Pops out in a short physics arc, hovers briefly, then magnetically zips into Bit!
    /// </summary>
    public sealed class DataPacketPickup : MonoBehaviour
    {
        private const string SpriteResourcePath = "Items/DataPacket";
        private static Sprite cachedSprite;

        private int dataValue = 5;
        private Vector2 velocity;
        private float age;
        private float pickupDelay = 0.26f;
        private float magnetRadius = 3.4f;
        private float collectRadius = 0.58f;
        private float gravity = 20f;
        private float groundY;
        private bool hasLanded;
        private bool isCollected;
        private LayerMask groundMask;
        private Transform playerTransform;
        private PlayerHealthController playerHealth;
        private SpriteRenderer sr;
        private Vector3 baseScale = Vector3.one;
        private readonly RaycastHit2D[] groundHitBuffer = new RaycastHit2D[4];

        public static void SpawnBurst(Vector3 origin, int packetCount, int valuePerPacket = 5)
        {
            if (packetCount <= 0 || valuePerPacket <= 0) return;

            if (cachedSprite == null)
                cachedSprite = Resources.Load<Sprite>(SpriteResourcePath);

            for (int i = 0; i < packetCount; i++)
            {
                GameObject go = new GameObject("DataPacketDrop");
                go.transform.position = origin + new Vector3(Random.Range(-0.18f, 0.18f), Random.Range(0.15f, 0.45f), 0f);

                var pickup = go.AddComponent<DataPacketPickup>();
                float spread = (packetCount > 1)
                    ? Mathf.Lerp(-3.2f, 3.2f, (float)i / (packetCount - 1)) + Random.Range(-0.55f, 0.55f)
                    : Random.Range(-1.4f, 1.4f);
                Vector2 initialVel = new Vector2(spread, Random.Range(5.2f, 7.6f));
                pickup.Initialize(valuePerPacket, initialVel, cachedSprite);
            }
        }

        private void Initialize(int value, Vector2 initialVelocity, Sprite sprite)
        {
            dataValue = Mathf.Max(1, value);
            velocity = initialVelocity;
            groundMask = ~LayerMask.GetMask("Ignore Raycast", "Player", "Enemy");

            sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 8;
            sr.color = Color.white;

            const float desiredWorldSize = 0.50f;
            if (sprite != null && sprite.bounds.size.x > 0f)
            {
                sr.sprite = sprite;
                float scale = desiredWorldSize / sprite.bounds.size.x;
                baseScale = new Vector3(scale, scale, 1f);
                transform.localScale = baseScale;
            }
            else
            {
                baseScale = Vector3.one * 0.45f;
                transform.localScale = baseScale;
            }

            // Pre-sample ground height below origin as fallback floor (ignoring trigger colliders)
            ContactFilter2D filter = new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = groundMask,
                useTriggers = false
            };
            int hitCount = Physics2D.Raycast(transform.position, Vector2.down, filter, groundHitBuffer, 18f);
            groundY = hitCount > 0 ? groundHitBuffer[0].point.y + 0.34f : transform.position.y - 0.8f;
        }

        private void Update()
        {
            if (isCollected || PauseMenuController.IsPaused) return;

            float dt = Time.deltaTime;
            age += dt;

            if (playerTransform == null)
            {
                GameObject playerObj = GameObject.FindWithTag("Player");
                if (playerObj != null)
                {
                    playerTransform = playerObj.transform;
                    playerHealth = playerObj.GetComponent<PlayerHealthController>();
                }
            }

            bool playerAlive = playerTransform != null && (playerHealth == null || !playerHealth.IsDead);
            Vector3 playerTarget = playerAlive ? playerTransform.position + new Vector3(0f, 0.85f, 0f) : Vector3.zero;
            float distToPlayer = playerAlive ? Vector2.Distance(transform.position, playerTarget) : float.MaxValue;

            if (age >= pickupDelay && playerAlive && distToPlayer <= magnetRadius)
            {
                float speed = Mathf.Lerp(11f, 22f, 1f - Mathf.Clamp01(distToPlayer / magnetRadius));
                transform.position = Vector3.MoveTowards(transform.position, playerTarget, speed * dt);

                if (distToPlayer <= collectRadius)
                {
                    Collect();
                    return;
                }
            }
            else if (!hasLanded)
            {
                velocity.y -= gravity * dt;
                Vector3 nextPos = transform.position + (Vector3)(velocity * dt);

                // Refresh ground below X while arcing horizontally (ignoring trigger colliders)
                if (velocity.y <= 0f)
                {
                    ContactFilter2D filter = new ContactFilter2D
                    {
                        useLayerMask = true,
                        layerMask = groundMask,
                        useTriggers = false
                    };
                    int hitCount = Physics2D.Raycast(new Vector2(nextPos.x, transform.position.y + 0.25f), Vector2.down, filter, groundHitBuffer, 2.5f);
                    if (hitCount > 0)
                    {
                        groundY = groundHitBuffer[0].point.y + 0.34f;
                    }
                }

                if (nextPos.y <= groundY && velocity.y < 0f)
                {
                    nextPos.y = groundY;
                    if (Mathf.Abs(velocity.y) > 2.2f)
                    {
                        velocity.y = -velocity.y * 0.42f;
                        velocity.x *= 0.62f;
                    }
                    else
                    {
                        velocity = Vector2.zero;
                        hasLanded = true;
                    }
                }

                transform.position = nextPos;
            }
            else
            {
                // Gentle digital hover once settled on ground
                Vector3 p = transform.position;
                p.y = groundY + Mathf.Sin(age * 4.5f) * 0.08f;
                transform.position = p;
            }

            // Subtle pulse sheen
            float pulse = 1f + 0.07f * Mathf.Sin(age * 7.5f);
            transform.localScale = baseScale * pulse;

            // Despawn only after generous duration (60s) to keep scene tidy
            if (age > 60f)
            {
                Destroy(gameObject);
            }
        }

        private void Collect()
        {
            if (isCollected) return;
            isCollected = true;

            ProfileSaveSystem.AddDataBytes(dataValue);
            AudioManager.Instance?.PlaySfx(AudioManager.Instance.buttonClick, 0.38f, 0.14f);
            Destroy(gameObject);
        }
    }
}
