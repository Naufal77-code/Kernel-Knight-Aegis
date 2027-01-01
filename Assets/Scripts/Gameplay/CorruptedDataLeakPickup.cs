using UnityEngine;
using KernelKnight.Combat;
using KernelKnight.Player;
using KernelKnight.UI;

namespace KernelKnight.Gameplay
{
    /// <summary>
    /// Crimson-magenta glitching Corrupted Data Leak left behind where Bit died.
    /// Touching OR slashing/pogoing the Leak recovers all dropped Data Bytes and restores Buffer capacity to 100%.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class CorruptedDataLeakPickup : MonoBehaviour, IDamageable, IPogoable
    {
        private const string SpriteResourcePath = "Items/CorruptedDataLeak";
        private static CorruptedDataLeakPickup activeInstance;

        private int storedAmount;
        private Vector3 basePos;
        private Vector3 baseScale = Vector3.one;
        private SpriteRenderer sr;
        private bool recovered;
        private float nextGlitchTime;
        private Vector3 glitchOffset;
        private GUIStyle labelStyle;
        private Texture2D pillBgTex;

        public static void SpawnIfPresentInScene(string sceneName)
        {
            if (activeInstance != null)
            {
                Destroy(activeInstance.gameObject);
                activeInstance = null;
            }

            if (!ProfileSaveSystem.TryGetDataLeak(out string leakScene, out Vector3 leakPos, out int leakAmount))
                return;

            if (!string.Equals(leakScene, sceneName, System.StringComparison.OrdinalIgnoreCase))
                return;

            GameObject go = new GameObject("CorruptedDataLeak");
            go.transform.position = leakPos + new Vector3(0f, 1.05f, 0f);
            var leak = go.AddComponent<CorruptedDataLeakPickup>();
            leak.Initialize(leakAmount);
            activeInstance = leak;
        }

        private void Initialize(int amount)
        {
            storedAmount = Mathf.Max(0, amount);
            basePos = transform.position;

            var col = GetComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.45f, 1.45f);

            sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 9;
            Sprite sprite = Resources.Load<Sprite>(SpriteResourcePath);
            if (sprite != null && sprite.bounds.size.x > 0f)
            {
                sr.sprite = sprite;
                float scale = 1.32f / sprite.bounds.size.x;
                baseScale = new Vector3(scale, scale, 1f);
                transform.localScale = baseScale;
                if (col != null)
                {
                    float inv = 1f / Mathf.Max(0.01f, scale);
                    col.size = new Vector2(1.45f * inv, 1.45f * inv);
                }
            }

            pillBgTex = new Texture2D(1, 1);
            pillBgTex.SetPixel(0, 0, new Color(0.16f, 0.02f, 0.08f, 0.84f));
            pillBgTex.Apply();
        }

        private void OnDestroy()
        {
            if (pillBgTex != null) Destroy(pillBgTex);
            if (activeInstance == this) activeInstance = null;
        }

        private void Update()
        {
            if (recovered || PauseMenuController.IsPaused) return;

            float t = Time.time;
            if (t >= nextGlitchTime)
            {
                nextGlitchTime = t + Random.Range(0.08f, 0.30f);
                glitchOffset = Random.value < 0.35f
                    ? new Vector3(Random.Range(-0.08f, 0.08f), Random.Range(-0.03f, 0.03f), 0f)
                    : Vector3.zero;
            }

            transform.position = basePos + new Vector3(0f, Mathf.Sin(t * 3.4f) * 0.16f, 0f) + glitchOffset;
            float pulse = 1f + 0.07f * Mathf.Sin(t * 6.5f);
            transform.localScale = baseScale * pulse;

            if (sr != null)
            {
                float flash = 0.82f + 0.18f * Mathf.Sin(t * 9f);
                sr.color = new Color(1f, flash, flash, 0.96f);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (recovered || other == null || !other.CompareTag("Player")) return;

            PlayerHealthController health = other.GetComponentInParent<PlayerHealthController>();
            if (health != null && health.IsDead) return;

            Recover(health);
        }

        public void TakeDamage(float damage, Vector2 knockbackDirection, float knockbackForce)
        {
            if (recovered) return;
            GameObject player = GameObject.FindWithTag("Player");
            PlayerHealthController health = player != null ? player.GetComponent<PlayerHealthController>() : null;
            Recover(health);
        }

        public bool OnPogoHit(Vector2 hitPoint)
        {
            if (recovered) return false;
            GameObject player = GameObject.FindWithTag("Player");
            PlayerHealthController health = player != null ? player.GetComponent<PlayerHealthController>() : null;
            Recover(health);
            return true;
        }

        private void Recover(PlayerHealthController health)
        {
            if (recovered) return;
            recovered = true;

            ProfileSaveSystem.RecoverDataLeak(out int recoveredBytes);

            if (health != null && !health.IsDead)
            {
                health.RefreshStatsFromProgression();
                health.AddBuffer(33f);
                health.SaveProgress();
            }

            AudioManager.Instance?.PlaySfx(AudioManager.Instance.healCompleteSfx, 0.85f);
            AegisCyberOsOverlay.NotifyDataLeakRecovered(recoveredBytes);
            string detail = recoveredBytes > 0
                ? $"+{recoveredBytes} DATA RESTORED  •  BUFFER CAP 100%"
                : "BUFFER CAPACITY RESTORED TO 100%";
            InventoryMenuController.ShowAcquisitionToast(
                "DATA LEAK RECOVERED",
                detail,
                new Color(0.28f, 0.95f, 1f, 1f));

            Destroy(gameObject);
        }

        private void OnGUI()
        {
            if (recovered || PauseMenuController.IsPaused || MinimapController.IsOpen) return;
            Camera cam = Camera.main;
            if (cam == null) return;

            Vector3 screenPos = cam.WorldToScreenPoint(basePos + new Vector3(0f, 1.15f, 0f));
            if (screenPos.z < 0f) return;

            if (labelStyle == null)
            {
                labelStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 12,
                    fontStyle = FontStyle.Bold
                };
                labelStyle.normal.textColor = new Color(1f, 0.42f, 0.62f, 1f);
            }

            string text = storedAmount > 0
                ? $"DATA LEAK: {storedAmount} BYTES — TOUCH / SLASH"
                : "DATA LEAK — TOUCH / SLASH TO REPAIR BUFFER";
            Vector2 sz = labelStyle.CalcSize(new GUIContent(text));
            float w = sz.x + 18f;
            float h = sz.y + 8f;
            Rect r = new Rect(
                Mathf.Clamp(screenPos.x - w * 0.5f, 8f, Screen.width - w - 8f),
                Mathf.Clamp((Screen.height - screenPos.y) - h * 0.5f, 8f, Screen.height - h - 8f),
                w,
                h);

            if (pillBgTex != null) GUI.DrawTexture(r, pillBgTex);
            GUI.Label(r, text, labelStyle);
        }
    }
}
