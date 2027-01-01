using UnityEngine;
using KernelKnight.Player;
using KernelKnight.UI;

namespace KernelKnight.Gameplay
{
    public enum WorldCollectibleKind
    {
        DataCoreCube,
        BackupKey,
        KernelChip
    }

    /// <summary>
    /// Permanent in-world cyber collectible (Data Core Cube, Backup Key, or Kernel Chip).
    /// Persists via ProfileSaveSystem so once acquired it stays permanently collected.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class WorldCollectible : MonoBehaviour
    {
        [Header("Collectible Identity")]
        [SerializeField] private string uniqueId;
        [SerializeField] private WorldCollectibleKind kind = WorldCollectibleKind.DataCoreCube;
        [SerializeField] private string itemKey;
        [SerializeField] private string displayName = "DATA CORE CUBE";
        [SerializeField] private string subtitle = "+40 DATA BYTES";
        [SerializeField] private int dataAmount = 40;

        private SpriteRenderer sr;
        private Vector3 basePos;
        private Vector3 baseScale = Vector3.one;
        private bool collected;

        public void Configure(
            string id,
            WorldCollectibleKind collectibleKind,
            string key,
            string title,
            string desc,
            int amount = 0)
        {
            uniqueId = id;
            kind = collectibleKind;
            itemKey = key;
            displayName = title;
            subtitle = desc;
            dataAmount = amount;

            var col = GetComponent<BoxCollider2D>();
            if (col != null)
            {
                col.isTrigger = true;
                col.size = new Vector2(1.15f, 1.15f);
            }

            EnsureVisualSprite();
        }

        private void Awake()
        {
            var col = GetComponent<BoxCollider2D>();
            if (col != null)
            {
                col.isTrigger = true;
            }
            EnsureVisualSprite();
        }

        private void Start()
        {
            basePos = transform.position;
            baseScale = transform.localScale;

            if (IsAlreadyCollected())
            {
                collected = true;
                gameObject.SetActive(false);
            }
        }

        private bool IsAlreadyCollected()
        {
            if (kind == WorldCollectibleKind.BackupKey && !string.IsNullOrWhiteSpace(itemKey))
                return ProfileSaveSystem.HasBackupKey(itemKey);
            if (kind == WorldCollectibleKind.KernelChip && !string.IsNullOrWhiteSpace(itemKey))
                return ProfileSaveSystem.IsChipUnlocked(itemKey);
            return !string.IsNullOrWhiteSpace(uniqueId) && ProfileSaveSystem.IsWorldItemCollected(uniqueId);
        }

        private void EnsureVisualSprite()
        {
            sr = GetComponent<SpriteRenderer>();
            if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 7;

            string resPath = kind switch
            {
                WorldCollectibleKind.BackupKey => "Items/BackupKey",
                WorldCollectibleKind.KernelChip => "Items/KernelChip",
                _ => "Items/DataCoreCube"
            };

            Sprite sprite = Resources.Load<Sprite>(resPath);
            float worldSize = kind == WorldCollectibleKind.BackupKey ? 1.25f : (kind == WorldCollectibleKind.KernelChip ? 1.05f : 1.00f);

            if (sprite != null && sprite.bounds.size.x > 0f)
            {
                sr.sprite = sprite;
                float scale = worldSize / sprite.bounds.size.x;
                transform.localScale = new Vector3(scale, scale, 1f);
                var col = GetComponent<BoxCollider2D>();
                if (col != null)
                {
                    float inv = 1f / Mathf.Max(0.01f, scale);
                    col.size = new Vector2(1.15f * inv, 1.15f * inv);
                }
            }
            sr.color = Color.white;
        }

        private void Update()
        {
            if (collected || PauseMenuController.IsPaused) return;

            float t = Time.time;
            transform.position = basePos + new Vector3(0f, Mathf.Sin(t * 2.8f) * 0.14f, 0f);
            float pulse = 1f + 0.05f * Mathf.Sin(t * 4.2f);
            transform.localScale = baseScale * pulse;

            if (sr != null)
            {
                float glow = 0.88f + 0.12f * Mathf.Sin(t * 5.0f);
                sr.color = new Color(glow, 1f, 1f, 1f);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (collected || other == null || !other.CompareTag("Player")) return;

            PlayerHealthController health = other.GetComponentInParent<PlayerHealthController>();
            if (health != null && health.IsDead) return;

            Collect();
        }

        private void Collect()
        {
            if (collected) return;
            collected = true;

            if (!string.IsNullOrWhiteSpace(uniqueId))
            {
                ProfileSaveSystem.MarkWorldItemCollected(uniqueId);
            }

            switch (kind)
            {
                case WorldCollectibleKind.DataCoreCube:
                    ProfileSaveSystem.AddDataBytes(Mathf.Max(1, dataAmount));
                    AudioManager.Instance?.PlaySfx(AudioManager.Instance.buttonClick, 0.70f, 0.06f);
                    InventoryMenuController.ShowAcquisitionToast(
                        $"+{dataAmount} DATA EXTRACTED",
                        string.IsNullOrWhiteSpace(subtitle) ? displayName : subtitle,
                        new Color(0.24f, 0.90f, 1f, 1f));
                    AegisCyberOsOverlay.PushSystemLog(
                        $"> [DATA]  +{dataAmount} BYTES EXTRACTED",
                        new Color(0.24f, 0.90f, 1f, 1f),
                        2.6f);
                    break;

                case WorldCollectibleKind.BackupKey:
                    ProfileSaveSystem.CollectBackupKey(itemKey);
                    int keyCount = ProfileSaveSystem.GetCollectedBackupKeyCount();
                    AudioManager.Instance?.PlaySfx(AudioManager.Instance.healCompleteSfx, 0.85f);
                    AegisCyberOsOverlay.ShowBackupKeyDecrypted(itemKey, displayName, keyCount);
                    InventoryMenuController.ShowAcquisitionToast(
                        $"BACKUP KEY ACQUIRED ({keyCount}/3)",
                        $"{displayName}  •  Press [I] to Inspect",
                        new Color(1f, 0.84f, 0.30f, 1f));
                    break;

                case WorldCollectibleKind.KernelChip:
                    ProfileSaveSystem.UnlockChip(itemKey);
                    AudioManager.Instance?.PlaySfx(AudioManager.Instance.healCompleteSfx, 0.85f);
                    InventoryMenuController.ShowAcquisitionToast(
                        $"CHIP UNLOCKED: {displayName}",
                        $"{subtitle}  •  Press [I] to Equip",
                        new Color(0.32f, 1f, 0.78f, 1f));
                    AegisCyberOsOverlay.PushSystemLog(
                        $"> [CHIP]  {displayName.ToUpperInvariant()} MODULE UNLOCKED",
                        new Color(0.32f, 1f, 0.78f, 1f),
                        3.2f);
                    break;
            }

            gameObject.SetActive(false);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = kind switch
            {
                WorldCollectibleKind.BackupKey => new Color(1f, 0.85f, 0.2f, 0.85f),
                WorldCollectibleKind.KernelChip => new Color(0.3f, 1f, 0.75f, 0.85f),
                _ => new Color(0.2f, 0.9f, 1f, 0.85f)
            };
            Gizmos.DrawWireSphere(transform.position, 0.55f);
        }
    }
}
