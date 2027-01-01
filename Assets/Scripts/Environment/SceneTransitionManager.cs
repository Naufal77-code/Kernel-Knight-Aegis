using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KernelKnight.Environment
{
    public class SceneTransitionManager : MonoBehaviour
    {
        private static SceneTransitionManager instance;
        private static string pendingSpawnId;
        private static bool isTransitioning;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            pendingSpawnId = null;
            isTransitioning = false;
        }

        [SerializeField] private float fadeOutDuration = 0.22f;
        [SerializeField] private float fadeInDuration = 0.25f;
        [SerializeField] private float postTransitionCooldown = 0.25f;

        private float fadeAlpha;
        private Texture2D fadeTexture;

        public static bool IsTransitioning => isTransitioning;
        public static string PendingSpawnId => pendingSpawnId;

        private static SceneTransitionManager EnsureInstance()
        {
            if (instance != null) return instance;

            var go = new GameObject("SceneTransitionManager");
            instance = go.AddComponent<SceneTransitionManager>();
            DontDestroyOnLoad(go);
            return instance;
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);

            fadeTexture = new Texture2D(1, 1);
            fadeTexture.SetPixel(0, 0, Color.black);
            fadeTexture.Apply();
        }

        private void OnDestroy()
        {
            if (fadeTexture != null)
            {
                Destroy(fadeTexture);
            }
        }

        public static void TransitionToScene(string sceneName, string spawnId)
        {
            if (isTransitioning || string.IsNullOrEmpty(sceneName)) return;

            var mgr = EnsureInstance();
            mgr.StartCoroutine(mgr.TransitionRoutine(sceneName, spawnId));
        }

        public static void RespawnAtCheckpoint(string sceneName, Vector3 checkpointPosition)
        {
            if (isTransitioning || string.IsNullOrEmpty(sceneName)) return;

            var mgr = EnsureInstance();
            mgr.StartCoroutine(mgr.CheckpointRespawnRoutine(sceneName, checkpointPosition));
        }

        private IEnumerator CheckpointRespawnRoutine(string sceneName, Vector3 checkpointPosition)
        {
            isTransitioning = true;
            pendingSpawnId = null;

            FreezePlayer(true);
            Time.timeScale = 1f;

            yield return FadeRoutine(0f, 1f, Mathf.Max(fadeOutDuration, 0.35f));

            GameObject.FindWithTag("Player")?.GetComponent<KernelKnight.Player.PlayerCombatController>()?.CancelActiveCombatForDash();
            Time.timeScale = 1f;

            AsyncOperation loadOp = SceneManager.LoadSceneAsync(sceneName);
            if (loadOp == null)
            {
                Debug.LogError($"[Kernel Knight] Gagal memuat scene checkpoint '{sceneName}'. Pastikan scene terdaftar di Build Settings!");
                yield return FadeRoutine(1f, 0f, fadeInDuration);
                FreezePlayer(false);
                isTransitioning = false;
                yield break;
            }

            while (!loadOp.isDone)
            {
                yield return null;
            }

            yield return null;

            GameObject player = GameObject.FindWithTag("Player");
            if (player != null)
            {
                player.transform.position = checkpointPosition;
                var rb = player.GetComponent<Rigidbody2D>();
                if (rb != null)
                {
                    rb.position = checkpointPosition;
                    rb.linearVelocity = Vector2.zero;
                }
                player.GetComponent<KernelKnight.Player.PlayerController>()?.SetSafeGroundPosition(checkpointPosition);

                var health = player.GetComponent<KernelKnight.Player.PlayerHealthController>();
                if (health != null)
                {
                    health.RestoreFullHealth();
                    health.SetRespawnPosition(checkpointPosition);
                    health.SaveProgress();
                }
            }

            var camFollow = FindAnyObjectByType<CameraFollow2D>();
            if (camFollow != null)
            {
                camFollow.SnapToTarget();
            }

            FreezePlayer(true);
            yield return FadeRoutine(1f, 0f, Mathf.Max(fadeInDuration, 0.35f));
            FreezePlayer(false);

            yield return new WaitForSeconds(postTransitionCooldown);
            isTransitioning = false;
        }

        private IEnumerator TransitionRoutine(string sceneName, string spawnId)
        {
            isTransitioning = true;
            pendingSpawnId = spawnId;

            // Freeze player momentum gently during fade out
            FreezePlayer(true);

            // Persist health and energy before the destination room starts.
            // Otherwise its PlayerHealthController can load an older autosave.
            GameObject.FindWithTag("Player")
                ?.GetComponent<KernelKnight.Player.PlayerHealthController>()
                ?.SaveProgress();

            // 1. Fade to black (Hollow Knight style room transition)
            yield return FadeRoutine(0f, 1f, fadeOutDuration);

            // Cancel any active combat/HitStop right before switching scenes
            GameObject.FindWithTag("Player")?.GetComponent<KernelKnight.Player.PlayerCombatController>()?.CancelActiveCombatForDash();
            Time.timeScale = 1f;

            // 2. Load target room scene
            AsyncOperation loadOp = SceneManager.LoadSceneAsync(sceneName);
            if (loadOp == null)
            {
                Debug.LogError($"[Kernel Knight] Gagal memuat scene '{sceneName}'. Pastikan scene sudah terdaftar di Build Settings!");
                yield return FadeRoutine(1f, 0f, fadeInDuration);
                FreezePlayer(false);
                pendingSpawnId = null;
                isTransitioning = false;
                yield break;
            }

            while (!loadOp.isDone)
            {
                yield return null;
            }

            // Wait one frame for Awake/Start in the new scene
            yield return null;

            // 3. Position Bit at matching RoomSpawnPoint & snap camera
            float launchVelocityY = PlacePlayerAtPendingSpawn();
            FreezePlayer(true);

            // 4. Fade back in
            yield return FadeRoutine(1f, 0f, fadeInDuration);
            FreezePlayer(false);

            // Apply upward launch pop when emerging from a vertical hole/shaft below
            if (launchVelocityY > 0.01f)
            {
                GameObject emergedPlayer = GameObject.FindWithTag("Player");
                if (emergedPlayer != null)
                {
                    var emergedRb = emergedPlayer.GetComponent<Rigidbody2D>();
                    if (emergedRb != null)
                    {
                        emergedRb.linearVelocity = new Vector2(0f, launchVelocityY);
                    }
                    AudioManager.Instance?.PlaySfx(AudioManager.Instance.superJumpLaunchSfx, 0.50f, 0.04f);
                }
            }

            pendingSpawnId = null;

            // Brief cooldown to prevent instant bounce-back
            yield return new WaitForSeconds(postTransitionCooldown);
            isTransitioning = false;
        }

        private float PlacePlayerAtPendingSpawn()
        {
            float launchVelocityY = 0f;
            GameObject player = GameObject.FindWithTag("Player");
            if (player == null) return 0f;

            if (!string.IsNullOrEmpty(pendingSpawnId))
            {
                RoomSpawnPoint[] spawnPoints = FindObjectsByType<RoomSpawnPoint>(FindObjectsSortMode.None);
                foreach (var sp in spawnPoints)
                {
                    if (sp != null && sp.SpawnId == pendingSpawnId)
                    {
                        launchVelocityY = sp.LaunchVelocityY;
                        player.transform.position = sp.transform.position;

                        var rb = player.GetComponent<Rigidbody2D>();
                        if (rb != null)
                        {
                            rb.position = sp.transform.position;
                            rb.linearVelocity = Vector2.zero;
                        }

                        var spawnHealth = player.GetComponent<KernelKnight.Player.PlayerHealthController>();
                        if (launchVelocityY <= 0.01f)
                        {
                            spawnHealth?.SetRespawnPosition(sp.transform.position);
                        }

                        var playerCtrl = player.GetComponent<KernelKnight.Player.PlayerController>();
                        if (playerCtrl != null)
                        {
                            playerCtrl.SetFacingDirection(sp.FacingDirection);
                            if (!string.Equals(sp.SpawnId, "FromTop", System.StringComparison.OrdinalIgnoreCase) &&
                                launchVelocityY <= 0.01f)
                            {
                                playerCtrl.SetSafeGroundPosition(sp.transform.position);
                            }
                        }
                        else
                        {
                            var sr = player.GetComponent<SpriteRenderer>();
                            if (sr != null)
                            {
                                sr.flipX = sp.FacingDirection < 0;
                            }
                        }
                        break;
                    }
                }
            }

            var camFollow = FindAnyObjectByType<CameraFollow2D>();
            if (camFollow != null)
            {
                camFollow.SnapToTarget();
            }

            var health = player.GetComponent<KernelKnight.Player.PlayerHealthController>();
            if (health != null)
            {
                health.SaveProgress();
            }

            return launchVelocityY;
        }

        private void FreezePlayer(bool freeze)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player == null) return;

            var rb = player.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                if (freeze)
                {
                    rb.linearVelocity = Vector2.zero;
                }
                rb.simulated = !freeze;
            }

            if (freeze)
            {
                var pc = player.GetComponent<KernelKnight.Player.PlayerController>();
                pc?.CancelDash();
                pc?.CancelSuperJump();
                player.GetComponent<KernelKnight.Player.PlayerHealthController>()?.CancelHealing();
                var combat = player.GetComponent<KernelKnight.Player.PlayerCombatController>();
                combat?.CancelActiveCombatForDash();
                combat?.ResetHitStop();
            }
        }

        private IEnumerator FadeRoutine(float from, float to, float duration)
        {
            if (duration <= 0f)
            {
                fadeAlpha = to;
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                fadeAlpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }

            fadeAlpha = to;
        }

        private void OnGUI()
        {
            if (fadeAlpha <= 0.001f || fadeTexture == null) return;

            GUI.depth = -1000;
            Color prevColor = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, fadeAlpha);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), fadeTexture);
            GUI.color = prevColor;
        }
    }
}
