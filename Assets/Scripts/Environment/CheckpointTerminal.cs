using System.Collections;
using UnityEngine;
using KernelKnight.Player;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace KernelKnight.Environment
{
    /// <summary>
    /// Interactive Aegis Holographic Checkpoint Terminal (Bench-style Rest & Save).
    /// Press [W] / [Up] / [E] while standing by the terminal to restore full Integrity,
    /// set the scene respawn point, and save active profile progress.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class CheckpointTerminal : MonoBehaviour
    {
        [Header("Checkpoint Settings")]
        [SerializeField] private string terminalLabel = "AEGIS TERMINAL";
        [SerializeField] private Vector3 respawnOffset = new Vector3(0f, 0.15f, 0f);
        [SerializeField] private Transform holoTransform;
        [SerializeField] private SpriteRenderer holoRenderer;
        [SerializeField] private Color idleGlowColor = new Color(0.88f, 0.98f, 1f, 0.88f);
        [SerializeField] private Color activeGlowColor = new Color(0.65f, 1f, 0.85f, 1f);

        private PlayerHealthController nearbyHealth;
        private bool isPlayerInRange;
        private float savedBannerUntil = -10f;
        private float lastInteractTime = -10f;
        private Vector3 holoBaseScale = Vector3.one;
        private Vector3 holoBaseLocalPos = Vector3.zero;
        private GUIStyle promptStyle;
        private GUIStyle savedStyle;
        private Texture2D pillBgTex;

        public void Configure(
            string label,
            Vector3 customRespawnOffset,
            Transform customHoloTransform = null,
            SpriteRenderer customHoloRenderer = null)
        {
            terminalLabel = string.IsNullOrWhiteSpace(label) ? "AEGIS TERMINAL" : label;
            respawnOffset = customRespawnOffset;
            if (customHoloTransform != null) holoTransform = customHoloTransform;
            if (customHoloRenderer != null) holoRenderer = customHoloRenderer;

            var col = GetComponent<BoxCollider2D>();
            if (col != null) col.isTrigger = true;
        }

        private void Awake()
        {
            if (holoTransform == null)
            {
                Transform childHolo = transform.Find("HoloCrest");
                holoTransform = (childHolo != null) ? childHolo : transform;
            }
            if (holoRenderer == null && holoTransform != null)
            {
                holoRenderer = holoTransform.GetComponent<SpriteRenderer>();
            }
            if (holoTransform != null)
            {
                holoBaseScale = holoTransform.localScale;
                holoBaseLocalPos = holoTransform.localPosition;
            }

            var col = GetComponent<BoxCollider2D>();
            if (col != null) col.isTrigger = true;

            pillBgTex = new Texture2D(1, 1);
            pillBgTex.SetPixel(0, 0, new Color(0.05f, 0.06f, 0.16f, 0.86f));
            pillBgTex.Apply();
        }

        private void OnDestroy()
        {
            if (pillBgTex != null) Destroy(pillBgTex);
        }

        private void Update()
        {
            if (holoRenderer != null && holoTransform != null)
            {
                float speed = (Time.time < savedBannerUntil) ? 7.5f : 2.6f;
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * speed);
                Color baseCol = (Time.time < savedBannerUntil) ? activeGlowColor : idleGlowColor;
                Color c = baseCol;
                c.a = Mathf.Lerp(baseCol.a * 0.68f, baseCol.a, pulse);
                holoRenderer.color = c;

                float s = Mathf.Lerp(0.96f, 1.05f, pulse);
                holoTransform.localScale = new Vector3(holoBaseScale.x * s, holoBaseScale.y * s, holoBaseScale.z);
                if (holoTransform != transform)
                {
                    holoTransform.localPosition = holoBaseLocalPos + new Vector3(0f, Mathf.Sin(Time.time * 2.2f) * 0.06f, 0f);
                }
            }

            if (!isPlayerInRange || nearbyHealth == null || nearbyHealth.IsDead) return;
            if (SceneTransitionManager.IsTransitioning || KernelKnight.UI.PauseMenuController.IsPaused) return;

            if (WasUpgradePressedThisFrame())
            {
                KernelKnight.UI.InventoryMenuController.OpenCheckpointUpgrade(terminalLabel);
                return;
            }

            if (Time.time - lastInteractTime >= 0.4f && WasInteractPressedThisFrame())
            {
                ActivateCheckpoint();
            }
        }

        private bool WasUpgradePressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && kb.uKey.wasPressedThisFrame)
                return true;
            var pad = Gamepad.current;
            if (pad != null && pad.buttonNorth.wasPressedThisFrame)
                return true;
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.U))
                return true;
#endif
            return false;
        }

        private bool WasInteractPressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame)
                {
                    return true;
                }
            }
            var pad = Gamepad.current;
            if (pad != null)
            {
                if (pad.dpad.up.wasPressedThisFrame)
                {
                    return true;
                }
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.E))
            {
                return true;
            }
#endif
            return false;
        }

        private void ActivateCheckpoint()
        {
            lastInteractTime = Time.time;
            savedBannerUntil = Time.time + 2.4f;

            Vector3 respawnPos = transform.position + respawnOffset;
            string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            ProfileSaveSystem.SaveCheckpoint(currentScene, respawnPos);

            nearbyHealth.RestoreFullHealth();
            nearbyHealth.SetRespawnPosition(respawnPos);
            nearbyHealth.SaveProgress();

            KernelKnight.UI.AegisCyberOsOverlay.ShowCheckpointAdvisory(currentScene, terminalLabel);
            Debug.Log($"<color=cyan><b>[CHECKPOINT]</b> {terminalLabel} activated! Integrity full & checkpoint saved at {currentScene} {respawnPos}.</color>");
            StartCoroutine(PulseFeedbackRoutine());
        }

        private IEnumerator PulseFeedbackRoutine()
        {
            if (holoTransform == null) yield break;
            float elapsed = 0f;
            const float dur = 0.25f;
            while (elapsed < dur)
            {
                float t = Mathf.Sin((elapsed / dur) * Mathf.PI);
                holoTransform.localScale = holoBaseScale * (1f + 0.30f * t);
                elapsed += Time.deltaTime;
                yield return null;
            }
            holoTransform.localScale = holoBaseScale;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other == null || !other.CompareTag("Player")) return;
            nearbyHealth = other.GetComponentInParent<PlayerHealthController>();
            if (nearbyHealth != null) isPlayerInRange = true;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other == null || !other.CompareTag("Player")) return;
            isPlayerInRange = false;
            nearbyHealth = null;
        }

        private void OnGUI()
        {
            if (KernelKnight.UI.PauseMenuController.IsPaused) return;
            bool showSaved = Time.time < savedBannerUntil;
            if (!isPlayerInRange && !showSaved) return;

            Camera cam = Camera.main;
            if (cam == null) return;

            Vector3 screenPos = cam.WorldToScreenPoint(transform.position + new Vector3(0f, 1.85f, 0f));
            if (screenPos.z < 0f) return;

            EnsureStyles();

            string text = showSaved
                ? $"✓ {terminalLabel}: RESTORED & SAVED   |   [U] Upgrade"
                : $"[W / E] Rest & Save   |   [U] Upgrade ({terminalLabel})";

            GUIStyle style = showSaved ? savedStyle : promptStyle;
            Vector2 textSize = style.CalcSize(new GUIContent(text));
            float w = textSize.x + 22f;
            float h = textSize.y + 10f;
            float x = Mathf.Clamp(screenPos.x - (w * 0.5f), 12f, Screen.width - w - 12f);
            float y = Mathf.Clamp((Screen.height - screenPos.y) - (h * 0.5f), 12f, Screen.height - h - 12f);

            Rect rect = new Rect(x, y, w, h);
            if (pillBgTex != null) GUI.DrawTexture(rect, pillBgTex);
            GUI.Label(rect, text, style);
        }

        private void EnsureStyles()
        {
            if (promptStyle == null)
            {
                promptStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 13,
                    fontStyle = FontStyle.Bold
                };
                promptStyle.normal.textColor = new Color(0.52f, 0.95f, 1f, 1f);
            }

            if (savedStyle == null)
            {
                savedStyle = new GUIStyle(promptStyle);
                savedStyle.normal.textColor = new Color(0.45f, 1f, 0.72f, 1f);
            }
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.25f, 0.95f, 1f, 0.85f);
            Gizmos.DrawWireSphere(transform.position, 0.65f);
            Gizmos.DrawLine(transform.position, transform.position + respawnOffset);
        }
    }
}
