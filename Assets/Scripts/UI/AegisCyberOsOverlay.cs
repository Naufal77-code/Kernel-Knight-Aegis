using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KernelKnight.UI
{
    /// <summary>
    /// Persistent non-intrusive Aethel-OS cyber overlay active across gameplay scenes:
    /// 1. OS Sector Mount Banner with decode animation on room entry.
    /// 2. Micro-Glitch edge FX + Live Scanner Mini-Log (damage, parry, patch, purge, data leak).
    /// 3. Security Advisory Card (AEGIS Terminal) & Backup Key Decryption Banner.
    /// </summary>
    public sealed class AegisCyberOsOverlay : MonoBehaviour
    {
        private const string MainMenuSceneName = "MainMenu";
        private const string SelectProfileSceneName = "SelectProfile";
        private const string OpeningCutsceneSceneName = "OpeningCutscene";
        private const string TutorialIntroSceneName = "TutorialIntro";
        private const string DefaultFontResourcePath = "Fonts & Materials/LiberationSans SDF";
        private const string ScrambleGlyphs = "01ABCDEF#@%$*+=-/:";

        private const int MaxLogEntries = 3;
        private const int GlitchBarCount = 4;

        // AEGIS Cyber-Gothic UI tokens
        private static readonly Color PanelBg = new Color(0.016f, 0.036f, 0.105f, 0.86f);
        private static readonly Color LogBg = new Color(0.014f, 0.030f, 0.088f, 0.78f);
        private static readonly Color AccentCyan = new Color(0.24f, 0.88f, 1f, 1f);
        private static readonly Color AccentIce = new Color(0.55f, 0.94f, 1f, 1f);
        private static readonly Color AccentAmber = new Color(1f, 0.78f, 0.28f, 1f);
        private static readonly Color AccentPurple = new Color(0.76f, 0.36f, 1f, 1f);
        private static readonly Color AccentCrimson = new Color(1f, 0.26f, 0.48f, 1f);
        private static readonly Color AccentGreen = new Color(0.32f, 1f, 0.68f, 1f);
        private static readonly Color AccentGold = new Color(1f, 0.84f, 0.32f, 1f);
        private static readonly Color TextPrimary = new Color(0.93f, 0.97f, 1f, 1f);
        private static readonly Color TextMuted = new Color(0.68f, 0.82f, 0.94f, 0.92f);

        private readonly struct SectorMeta
        {
            public readonly string Code;
            public readonly string Title;
            public readonly string Status;
            public readonly Color Accent;

            public SectorMeta(string code, string title, string status, Color accent)
            {
                Code = code;
                Title = title;
                Status = status;
                Accent = accent;
            }
        }

        private sealed class LogEntry
        {
            public string Text;
            public Color Accent;
            public float CreatedTime;
            public float Lifetime;
        }

        private sealed class LogRowUi
        {
            public GameObject Root;
            public CanvasGroup Group;
            public UnityEngine.UI.Image LeftAccent;
            public TMP_Text Label;
        }

        private static AegisCyberOsOverlay instance;

        private Canvas rootCanvas;
        private CanvasGroup masterGroup;
        private TMP_FontAsset uiFont;
        private bool isGameplayScene;

        // 1. OS Sector Mount Banner
        private CanvasGroup sectorGroup;
        private TMP_Text sectorHeaderText;
        private TMP_Text sectorTitleText;
        private TMP_Text sectorStatusText;
        private UnityEngine.UI.Image sectorLineImage;
        private RectTransform sectorLineRect;
        private Coroutine sectorBannerRoutine;

        // 2. Micro-Glitch FX & Edge Vignette
        private UnityEngine.UI.Image edgePulseImage;
        private readonly UnityEngine.UI.Image[] glitchBars = new UnityEngine.UI.Image[GlitchBarCount];
        private Texture2D runtimeEdgeTex;
        private Sprite runtimeEdgeSprite;
        private Coroutine glitchFxRoutine;

        // 2b. Live Scanner Mini-Log (bottom-left)
        private readonly List<LogEntry> activeLogs = new List<LogEntry>(MaxLogEntries + 1);
        private readonly LogRowUi[] logRows = new LogRowUi[MaxLogEntries];

        // 3a. Security Advisory Card (bottom-center, AEGIS Terminal)
        private CanvasGroup advisoryGroup;
        private UnityEngine.UI.Image advisoryLeftBar;
        private TMP_Text advisoryHeaderText;
        private TMP_Text advisoryBodyText;
        private Coroutine advisoryRoutine;

        // 3b. Backup Key Decryption Card (upper-center)
        private CanvasGroup keyCardGroup;
        private UnityEngine.UI.Image keyCardTopLine;
        private UnityEngine.UI.Image keyCardBottomLine;
        private TMP_Text keyCardHeaderText;
        private TMP_Text keyCardTitleText;
        private TMP_Text keyCardLessonText;
        private Coroutine keyCardRoutine;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            EnsureInstance();
        }

        private static AegisCyberOsOverlay EnsureInstance()
        {
            if (instance != null)
                return instance;

            GameObject go = new GameObject("AegisCyberOsOverlay");
            instance = go.AddComponent<AegisCyberOsOverlay>();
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

            uiFont = Resources.Load<TMP_FontAsset>(DefaultFontResourcePath);
            BuildOverlayCanvas();

            SceneManager.sceneLoaded += HandleSceneLoaded;
            HandleSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (runtimeEdgeSprite != null) Destroy(runtimeEdgeSprite);
            if (runtimeEdgeTex != null) Destroy(runtimeEdgeTex);
            if (instance == this) instance = null;
        }

        private void Update()
        {
            if (masterGroup == null)
                return;

            bool blockedByModal = !isGameplayScene ||
                                  PauseMenuController.IsPaused ||
                                  InventoryMenuController.IsOpen ||
                                  MinimapController.IsOpen;

            float targetAlpha = blockedByModal ? 0f : 1f;
            masterGroup.alpha = Mathf.MoveTowards(masterGroup.alpha, targetAlpha, Time.unscaledDeltaTime * 7f);

            UpdateLogEntries();
        }

        #region Public Static Hooks

        public static void PushSystemLog(string message, Color accent, float duration = 3.0f)
        {
            AegisCyberOsOverlay overlay = EnsureInstance();
            if (overlay == null || !overlay.isGameplayScene || string.IsNullOrWhiteSpace(message))
                return;

            overlay.AddLogEntry(message, accent, duration);
        }

        public static void NotifyPlayerDamaged(int remainingIntegrity, int maxIntegrity)
        {
            AegisCyberOsOverlay overlay = EnsureInstance();
            if (overlay == null || !overlay.isGameplayScene)
                return;

            overlay.TriggerGlitchPulse(AccentCrimson, intensity: 0.72f, duration: 0.22f, showBars: true);
            overlay.AddLogEntry(
                $"> [WARN]  INTEGRITY HIT  ({remainingIntegrity}/{maxIntegrity})",
                AccentCrimson,
                2.8f);
        }

        public static void NotifyPatchApplied(int currentIntegrity, int maxIntegrity)
        {
            AegisCyberOsOverlay overlay = EnsureInstance();
            if (overlay == null || !overlay.isGameplayScene)
                return;

            overlay.TriggerGlitchPulse(AccentCyan, intensity: 0.42f, duration: 0.26f, showBars: false);
            overlay.AddLogEntry(
                $"> [OK]    PATCH APPLIED  ({currentIntegrity}/{maxIntegrity} INTEGRITY)",
                AccentGreen,
                2.8f);
        }

        public static void NotifyParrySuccess()
        {
            AegisCyberOsOverlay overlay = EnsureInstance();
            if (overlay == null || !overlay.isGameplayScene)
                return;

            overlay.TriggerGlitchPulse(AccentIce, intensity: 0.50f, duration: 0.16f, showBars: false);
            overlay.AddLogEntry(
                "> [PARRY] PACKET DEFLECTED  //  COUNTER WINDOW OPEN",
                AccentIce,
                2.6f);
        }

        public static void NotifyEnemyPurged(string rawEnemyName, int dataBytes)
        {
            AegisCyberOsOverlay overlay = EnsureInstance();
            if (overlay == null || !overlay.isGameplayScene)
                return;

            string processName = FormatProcessName(rawEnemyName);
            string suffix = dataBytes > 0 ? $" (+{dataBytes} BYTES)" : string.Empty;
            overlay.AddLogEntry(
                $"> [PURGE] {processName} TERMINATED{suffix}",
                AccentCyan,
                2.6f);
        }

        public static void NotifyDataLeakDropped(int droppedBytes, int overwrittenPrev)
        {
            AegisCyberOsOverlay overlay = EnsureInstance();
            if (overlay == null || !overlay.isGameplayScene)
                return;

            overlay.TriggerGlitchPulse(AccentCrimson, intensity: 0.95f, duration: 0.36f, showBars: true);
            string text = overwrittenPrev > 0
                ? $"> [ERR]   DATA OVERWRITTEN ({overwrittenPrev}B LOST)  //  BUFFER 66%"
                : (droppedBytes > 0
                    ? $"> [ERR]   CORRUPTED_DATA_LEAK ({droppedBytes}B)  //  BUFFER 66%"
                    : "> [ERR]   BUFFER FRACTURED  //  CAP REDUCED TO 66%");
            overlay.AddLogEntry(text, AccentCrimson, 4.2f);
        }

        public static void NotifyDataLeakRecovered(int recoveredBytes)
        {
            AegisCyberOsOverlay overlay = EnsureInstance();
            if (overlay == null || !overlay.isGameplayScene)
                return;

            overlay.TriggerGlitchPulse(AccentGreen, intensity: 0.55f, duration: 0.28f, showBars: false);
            string text = recoveredBytes > 0
                ? $"> [OK]    DATA RECOVERED (+{recoveredBytes}B)  //  BUFFER 100%"
                : "> [OK]    BUFFER INTEGRITY RESTORED TO 100%";
            overlay.AddLogEntry(text, AccentGreen, 3.4f);
        }

        public static void NotifyBossEncounterStarted(string bossName)
        {
            AegisCyberOsOverlay overlay = EnsureInstance();
            if (overlay == null || !overlay.isGameplayScene)
                return;

            overlay.TriggerGlitchPulse(AccentPurple, intensity: 0.85f, duration: 0.34f, showBars: true);
            string process = FormatProcessName(bossName);
            overlay.AddLogEntry(
                $"> [ALERT] {process} ENGAGED  //  SECTOR LOCKED",
                AccentPurple,
                3.8f);
        }

        public static void NotifyBossPurged(string bossName)
        {
            AegisCyberOsOverlay overlay = EnsureInstance();
            if (overlay == null || !overlay.isGameplayScene)
                return;

            overlay.TriggerGlitchPulse(AccentCyan, intensity: 0.90f, duration: 0.42f, showBars: true);
            string process = FormatProcessName(bossName);
            overlay.AddLogEntry(
                $"> [PURGE] {process} NEUTRALIZED  //  LOCK RELEASED",
                AccentGold,
                4.5f);
        }

        public static void ShowCheckpointAdvisory(string sceneName, string terminalLabel)
        {
            AegisCyberOsOverlay overlay = EnsureInstance();
            if (overlay == null || !overlay.isGameplayScene)
                return;

            string advisory = GetCheckpointAdvisoryForScene(sceneName);
            string header = $"AEGIS SECURITY LOG  //  {(string.IsNullOrWhiteSpace(terminalLabel) ? "TERMINAL" : terminalLabel.ToUpperInvariant())}";
            overlay.ShowAdvisoryInternal(header, advisory, AccentCyan, 4.6f);
            overlay.AddLogEntry("> [SAVE]  CHECKPOINT SYNCED  //  INTEGRITY 100%", AccentGreen, 3.0f);
        }

        public static void ShowBackupKeyDecrypted(string keyId, string displayName, int collectedCount)
        {
            AegisCyberOsOverlay overlay = EnsureInstance();
            if (overlay == null || !overlay.isGameplayScene)
                return;

            string lesson = GetBackupKeyLesson(keyId);
            overlay.TriggerGlitchPulse(AccentGold, intensity: 0.60f, duration: 0.30f, showBars: false);
            overlay.ShowBackupKeyCardInternal(displayName, collectedCount, lesson);
            overlay.AddLogEntry(
                $"> [KEY]   {displayName.ToUpperInvariant()} DECRYPTED ({collectedCount}/3)",
                AccentGold,
                4.0f);
        }

        #endregion

        #region Scene Handling & Sector Banner (Point 1)

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            string sceneName = scene.name;
            isGameplayScene = IsGameplayScene(sceneName);

            ClearTransients();

            if (!isGameplayScene)
                return;

            if (TryGetSectorMeta(sceneName, out SectorMeta meta))
            {
                if (sectorBannerRoutine != null) StopCoroutine(sectorBannerRoutine);
                sectorBannerRoutine = StartCoroutine(ShowSectorBannerRoutine(meta));
            }
        }

        private void ClearTransients()
        {
            activeLogs.Clear();
            for (int i = 0; i < logRows.Length; i++)
            {
                if (logRows[i]?.Root != null)
                    logRows[i].Root.SetActive(false);
            }

            if (sectorBannerRoutine != null) { StopCoroutine(sectorBannerRoutine); sectorBannerRoutine = null; }
            if (advisoryRoutine != null) { StopCoroutine(advisoryRoutine); advisoryRoutine = null; }
            if (keyCardRoutine != null) { StopCoroutine(keyCardRoutine); keyCardRoutine = null; }
            if (glitchFxRoutine != null) { StopCoroutine(glitchFxRoutine); glitchFxRoutine = null; }

            if (sectorGroup != null) { sectorGroup.alpha = 0f; sectorGroup.gameObject.SetActive(false); }
            if (advisoryGroup != null) { advisoryGroup.alpha = 0f; advisoryGroup.gameObject.SetActive(false); }
            if (keyCardGroup != null) { keyCardGroup.alpha = 0f; keyCardGroup.gameObject.SetActive(false); }
            if (edgePulseImage != null) edgePulseImage.color = Color.clear;
            for (int i = 0; i < glitchBars.Length; i++)
            {
                if (glitchBars[i] != null) glitchBars[i].gameObject.SetActive(false);
            }
        }

        private IEnumerator ShowSectorBannerRoutine(SectorMeta meta)
        {
            // Wait briefly for scene fade-in to settle
            yield return new WaitForSecondsRealtime(0.28f);

            if (sectorGroup == null)
                yield break;

            sectorGroup.gameObject.SetActive(true);
            sectorGroup.alpha = 0f;

            sectorHeaderText.text = $"[ SYS://MOUNTING ]   {meta.Code}";
            sectorHeaderText.color = Color.Lerp(meta.Accent, Color.white, 0.30f);
            sectorStatusText.text = $"●  STATUS: {meta.Status}";
            sectorStatusText.color = meta.Accent;
            sectorLineImage.color = meta.Accent;
            sectorLineRect.sizeDelta = new Vector2(0f, 2f);

            // Fade in + decode title + expand hairline
            const float introDur = 0.42f;
            float elapsed = 0f;
            while (elapsed < introDur)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / introDur);
                float eased = Mathf.SmoothStep(0f, 1f, t);

                sectorGroup.alpha = eased;
                sectorLineRect.sizeDelta = new Vector2(Mathf.Lerp(24f, 540f, eased), 2f);
                sectorTitleText.text = BuildDecodedString(meta.Title, t);
                yield return null;
            }

            sectorGroup.alpha = 1f;
            sectorLineRect.sizeDelta = new Vector2(540f, 2f);
            sectorTitleText.text = meta.Title;

            yield return new WaitForSecondsRealtime(2.35f);

            const float fadeOutDur = 0.55f;
            elapsed = 0f;
            while (elapsed < fadeOutDur)
            {
                elapsed += Time.unscaledDeltaTime;
                sectorGroup.alpha = Mathf.Lerp(1f, 0f, Mathf.Clamp01(elapsed / fadeOutDur));
                yield return null;
            }

            sectorGroup.alpha = 0f;
            sectorGroup.gameObject.SetActive(false);
            sectorBannerRoutine = null;
        }

        private static bool IsGameplayScene(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
                return false;

            return !string.Equals(sceneName, MainMenuSceneName, StringComparison.OrdinalIgnoreCase) &&
                   !string.Equals(sceneName, SelectProfileSceneName, StringComparison.OrdinalIgnoreCase) &&
                   !string.Equals(sceneName, OpeningCutsceneSceneName, StringComparison.OrdinalIgnoreCase) &&
                   !string.Equals(sceneName, TutorialIntroSceneName, StringComparison.OrdinalIgnoreCase);
        }

        private static bool TryGetSectorMeta(string sceneName, out SectorMeta meta)
        {
            string key = sceneName.Replace("_", string.Empty).Replace(" ", string.Empty).ToLowerInvariant();
            switch (key)
            {
                case "room1aethelcitadel":
                case "aethelcitadel":
                    meta = new SectorMeta("SECTOR 01", "AETHEL CITADEL", "SURFACE BREACHED", AccentCyan);
                    return true;
                case "cavern1ethereal":
                case "etherealcavern":
                    meta = new SectorMeta("SECTOR 02A", "ETHEREAL CAVERN", "MEMORY DRIFT", AccentIce);
                    return true;
                case "cavern2gothicarena":
                case "gothiccrystalarena":
                    meta = new SectorMeta("SECTOR 02B", "GOTHIC CRYSTAL ARENA", "MALWARE PATROL ACTIVE", AccentAmber);
                    return true;
                case "introdialogue":
                    meta = new SectorMeta("GATEWAY", "CATHEDRAL GATE", "WEAK AUTH DETECTED", AccentAmber);
                    return true;
                case "room2":
                case "firewallspire":
                    meta = new SectorMeta("SECTOR 03", "FIREWALL SPIRE", "FIREWALL COLLAPSED", AccentPurple);
                    return true;
                case "room3underground":
                case "deepcachecatacombs":
                    meta = new SectorMeta("SECTOR 04", "DEEP CACHE CATACOMBS", "CORRUPTION CRITICAL", AccentPurple);
                    return true;
                case "room4deepunderground":
                case "corekernel":
                    meta = new SectorMeta("SECTOR 05", "DEEP UNDERGROUND", "TROJAN VANGUARD LOCK", AccentCrimson);
                    return true;
                default:
                    meta = new SectorMeta("SECTOR", sceneName.ToUpperInvariant(), "ACTIVE SCAN", AccentCyan);
                    return true;
            }
        }

        #endregion

        #region Micro-Glitch FX & Live Scanner Mini-Log (Point 2)

        private void TriggerGlitchPulse(Color color, float intensity, float duration, bool showBars)
        {
            if (glitchFxRoutine != null)
                StopCoroutine(glitchFxRoutine);

            glitchFxRoutine = StartCoroutine(GlitchPulseRoutine(color, intensity, duration, showBars));
        }

        private IEnumerator GlitchPulseRoutine(Color color, float intensity, float duration, bool showBars)
        {
            float elapsed = 0f;
            float nextBarShuffle = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float decay = 1f - Mathf.Clamp01(elapsed / duration);
                float edgeAlpha = Mathf.Clamp01(intensity * 0.42f) * decay * decay;

                if (edgePulseImage != null)
                {
                    edgePulseImage.color = new Color(color.r, color.g, color.b, edgeAlpha);
                }

                if (showBars && elapsed >= nextBarShuffle)
                {
                    nextBarShuffle = elapsed + 0.04f;
                    for (int i = 0; i < glitchBars.Length; i++)
                    {
                        UnityEngine.UI.Image bar = glitchBars[i];
                        if (bar == null) continue;

                        bool active = decay > 0.15f && UnityEngine.Random.value < 0.72f;
                        bar.gameObject.SetActive(active);
                        if (!active) continue;

                        RectTransform rt = bar.rectTransform;
                        float yNorm = UnityEngine.Random.Range(0.08f, 0.92f);
                        float height = UnityEngine.Random.Range(2f, 9f);
                        float width = UnityEngine.Random.Range(260f, 1180f);
                        float posX = UnityEngine.Random.Range(-560f, 560f);

                        rt.anchorMin = new Vector2(0.5f, yNorm);
                        rt.anchorMax = new Vector2(0.5f, yNorm);
                        rt.anchoredPosition = new Vector2(posX, 0f);
                        rt.sizeDelta = new Vector2(width, height);

                        Color barCol = (i % 2 == 0) ? color : AccentCyan;
                        barCol.a = Mathf.Clamp01(intensity * 0.34f * decay);
                        bar.color = barCol;
                    }
                }

                yield return null;
            }

            if (edgePulseImage != null)
                edgePulseImage.color = Color.clear;

            for (int i = 0; i < glitchBars.Length; i++)
            {
                if (glitchBars[i] != null)
                    glitchBars[i].gameObject.SetActive(false);
            }

            glitchFxRoutine = null;
        }

        private void AddLogEntry(string text, Color accent, float lifetime)
        {
            if (activeLogs.Count >= MaxLogEntries)
                activeLogs.RemoveAt(0);

            activeLogs.Add(new LogEntry
            {
                Text = text,
                Accent = accent,
                CreatedTime = Time.unscaledTime,
                Lifetime = Mathf.Max(1.5f, lifetime)
            });

            RefreshLogVisuals();
        }

        private void UpdateLogEntries()
        {
            if (activeLogs.Count == 0)
                return;

            float now = Time.unscaledTime;
            bool removedAny = false;
            for (int i = activeLogs.Count - 1; i >= 0; i--)
            {
                if (now - activeLogs[i].CreatedTime >= activeLogs[i].Lifetime)
                {
                    activeLogs.RemoveAt(i);
                    removedAny = true;
                }
            }

            if (removedAny)
            {
                RefreshLogVisuals();
                return;
            }

            for (int i = 0; i < activeLogs.Count && i < logRows.Length; i++)
            {
                LogEntry entry = activeLogs[i];
                LogRowUi row = logRows[i];
                if (row?.Group == null) continue;

                float age = now - entry.CreatedTime;
                float fadeIn = Mathf.Clamp01(age / 0.14f);
                float remaining = entry.Lifetime - age;
                float fadeOut = remaining < 0.55f ? Mathf.Clamp01(remaining / 0.55f) : 1f;
                row.Group.alpha = fadeIn * fadeOut;
            }
        }

        private void RefreshLogVisuals()
        {
            for (int i = 0; i < logRows.Length; i++)
            {
                LogRowUi row = logRows[i];
                if (row?.Root == null) continue;

                if (i < activeLogs.Count)
                {
                    LogEntry entry = activeLogs[i];
                    row.Root.SetActive(true);
                    row.Label.text = entry.Text;
                    row.Label.color = Color.Lerp(entry.Accent, TextPrimary, 0.45f);
                    row.LeftAccent.color = entry.Accent;
                    row.Group.alpha = 1f;
                }
                else
                {
                    row.Root.SetActive(false);
                }
            }
        }

        #endregion

        #region Security Advisory & Backup Key Decryption Cards (Point 3)

        private void ShowAdvisoryInternal(string header, string body, Color accent, float duration)
        {
            if (advisoryRoutine != null)
                StopCoroutine(advisoryRoutine);

            advisoryRoutine = StartCoroutine(ShowAdvisoryRoutine(header, body, accent, duration));
        }

        private IEnumerator ShowAdvisoryRoutine(string header, string body, Color accent, float duration)
        {
            if (advisoryGroup == null)
                yield break;

            advisoryGroup.gameObject.SetActive(true);
            advisoryLeftBar.color = accent;
            advisoryHeaderText.text = header;
            advisoryHeaderText.color = accent;
            advisoryBodyText.text = body;

            yield return FadeCanvasGroup(advisoryGroup, 0f, 1f, 0.25f);
            yield return new WaitForSecondsRealtime(Mathf.Max(1.5f, duration));
            yield return FadeCanvasGroup(advisoryGroup, 1f, 0f, 0.45f);

            advisoryGroup.gameObject.SetActive(false);
            advisoryRoutine = null;
        }

        private void ShowBackupKeyCardInternal(string displayName, int collectedCount, string lesson)
        {
            // Hide sector banner if currently overlapping upper-center
            if (sectorBannerRoutine != null)
            {
                StopCoroutine(sectorBannerRoutine);
                sectorBannerRoutine = null;
            }
            if (sectorGroup != null)
            {
                sectorGroup.alpha = 0f;
                sectorGroup.gameObject.SetActive(false);
            }

            if (keyCardRoutine != null)
                StopCoroutine(keyCardRoutine);

            keyCardRoutine = StartCoroutine(ShowBackupKeyCardRoutine(displayName, collectedCount, lesson));
        }

        private IEnumerator ShowBackupKeyCardRoutine(string displayName, int collectedCount, string lesson)
        {
            if (keyCardGroup == null)
                yield break;

            string upperTitle = string.IsNullOrWhiteSpace(displayName) ? "BACKUP KEY" : displayName.ToUpperInvariant();
            keyCardGroup.gameObject.SetActive(true);
            keyCardGroup.alpha = 0f;
            keyCardTopLine.color = AccentGold;
            keyCardBottomLine.color = new Color(AccentGold.r, AccentGold.g, AccentGold.b, 0.45f);
            keyCardHeaderText.text = $"[ KEY DECRYPTED  //  {collectedCount} OF 3 ]";
            keyCardHeaderText.color = AccentGold;
            keyCardLessonText.text = $"\"{lesson}\"";

            const float introDur = 0.38f;
            float elapsed = 0f;
            while (elapsed < introDur)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / introDur);
                keyCardGroup.alpha = Mathf.SmoothStep(0f, 1f, t);
                keyCardTitleText.text = BuildDecodedString(upperTitle, t);
                yield return null;
            }

            keyCardGroup.alpha = 1f;
            keyCardTitleText.text = upperTitle;

            yield return new WaitForSecondsRealtime(4.0f);
            yield return FadeCanvasGroup(keyCardGroup, 1f, 0f, 0.50f);

            keyCardGroup.gameObject.SetActive(false);
            keyCardRoutine = null;
        }

        private static string GetCheckpointAdvisoryForScene(string sceneName)
        {
            string key = (sceneName ?? string.Empty).Replace("_", string.Empty).ToLowerInvariant();
            if (key.Contains("room1") || key.Contains("citadel") || key.Contains("cavern"))
                return "\"Satu klik pada lampiran mencurigakan cukup membuka celah bagi penyusup.\"";
            if (key.Contains("room2") || key.Contains("firewall"))
                return "\"Kata sandi lama yang mudah ditebak membuat gerbang runtuh sebelum alarm berbunyi.\"";
            if (key.Contains("room3") || key.Contains("underground") && !key.Contains("room4"))
                return "\"Menunda pembaruan sistem (patching) membiarkan celah lama terus dieksploitasi.\"";
            if (key.Contains("room4") || key.Contains("deep"))
                return "\"Cold Backup yang terisolasi adalah pertahanan terakhir saat inti sistem terinfeksi.\"";
            return "\"Jangan pernah mengira satu lapis pertahanan sudah cukup.\"";
        }

        private static string GetBackupKeyLesson(string keyId)
        {
            switch (keyId)
            {
                case ProfileSaveSystem.KeyFirewall:
                    return "Pertahanan berlapis menahan penyusup meski satu gerbang jebol.";
                case ProfileSaveSystem.KeyCatacomb:
                    return "Rutin patching menutup celah sebelum malware menjalar ke memori dalam.";
                case ProfileSaveSystem.KeyKernel:
                    return "Cold Backup siap — salinan bersih adalah penyelamat terakhir sistem.";
                default:
                    return "Cadangan data terenkripsi menjaga sistem tetap bisa dipulihkan.";
            }
        }

        private static string FormatProcessName(string rawName)
        {
            if (string.IsNullOrWhiteSpace(rawName))
                return "MALWARE.BIN";

            string cleaned = rawName.Replace("(Clone)", string.Empty)
                .Replace("Tutorial_", string.Empty)
                .Trim();

            if (cleaned.IndexOf("AdCrawler", StringComparison.OrdinalIgnoreCase) >= 0)
                return "AD_CRAWLER.BIN";
            if (cleaned.IndexOf("SpyMoth", StringComparison.OrdinalIgnoreCase) >= 0)
                return "SPY_MOTH.EXE";
            if (cleaned.IndexOf("Trojan", StringComparison.OrdinalIgnoreCase) >= 0 ||
                cleaned.IndexOf("Goliath", StringComparison.OrdinalIgnoreCase) >= 0)
                return "TROJAN_GOLIATH.EXE";

            return cleaned.ToUpperInvariant().Replace(" ", "_") + ".BIN";
        }

        private static string BuildDecodedString(string target, float progress)
        {
            if (string.IsNullOrEmpty(target) || progress >= 0.99f)
                return target;

            int lockedChars = Mathf.FloorToInt(target.Length * progress);
            char[] buffer = new char[target.Length];
            for (int i = 0; i < target.Length; i++)
            {
                if (i < lockedChars || target[i] == ' ')
                {
                    buffer[i] = target[i];
                }
                else
                {
                    int glyphIdx = (i * 7 + Mathf.FloorToInt(Time.unscaledTime * 38f)) % ScrambleGlyphs.Length;
                    buffer[i] = ScrambleGlyphs[Mathf.Abs(glyphIdx)];
                }
            }
            return new string(buffer);
        }

        private static IEnumerator FadeCanvasGroup(CanvasGroup group, float from, float to, float duration)
        {
            if (group == null) yield break;
            if (duration <= 0f)
            {
                group.alpha = to;
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }

            group.alpha = to;
        }

        #endregion

        #region uGUI Hierarchy Builder (1920x1080 ScaleWithScreenSize Match 0.5)

        private void BuildOverlayCanvas()
        {
            GameObject canvasGo = new GameObject(
                "AegisCyberOsCanvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(UnityEngine.UI.CanvasScaler),
                typeof(CanvasGroup));
            canvasGo.transform.SetParent(transform, false);

            rootCanvas = canvasGo.GetComponent<Canvas>();
            rootCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            rootCanvas.sortingOrder = 18;

            UnityEngine.UI.CanvasScaler scaler = canvasGo.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            masterGroup = canvasGo.GetComponent<CanvasGroup>();
            masterGroup.alpha = 0f;
            masterGroup.interactable = false;
            masterGroup.blocksRaycasts = false;

            RectTransform rootRect = canvasGo.GetComponent<RectTransform>();

            BuildGlitchFxLayer(rootRect);
            BuildSectorBanner(rootRect);
            BuildScannerMiniLog(rootRect);
            BuildAdvisoryCard(rootRect);
            BuildBackupKeyCard(rootRect);
        }

        private void BuildGlitchFxLayer(RectTransform parent)
        {
            // Radial edge pulse texture (transparent center, glowing edges)
            const int size = 128;
            runtimeEdgeTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            runtimeEdgeTex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < size; y++)
            {
                float ny = (y / (float)(size - 1)) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f;
                    float edge = Mathf.Max(Mathf.Abs(nx), Mathf.Abs(ny));
                    float alpha = Mathf.SmoothStep(0.68f, 1.0f, edge);
                    runtimeEdgeTex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            runtimeEdgeTex.Apply();
            runtimeEdgeSprite = Sprite.Create(runtimeEdgeTex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));

            GameObject edgeGo = new GameObject("CyberEdgePulse", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            edgeGo.transform.SetParent(parent, false);
            RectTransform edgeRect = edgeGo.GetComponent<RectTransform>();
            edgeRect.anchorMin = Vector2.zero;
            edgeRect.anchorMax = Vector2.one;
            edgeRect.offsetMin = Vector2.zero;
            edgeRect.offsetMax = Vector2.zero;

            edgePulseImage = edgeGo.GetComponent<UnityEngine.UI.Image>();
            edgePulseImage.sprite = runtimeEdgeSprite;
            edgePulseImage.color = Color.clear;
            edgePulseImage.raycastTarget = false;

            for (int i = 0; i < GlitchBarCount; i++)
            {
                GameObject barGo = new GameObject($"GlitchSlice_{i}", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                barGo.transform.SetParent(parent, false);
                UnityEngine.UI.Image img = barGo.GetComponent<UnityEngine.UI.Image>();
                img.color = Color.clear;
                img.raycastTarget = false;
                barGo.SetActive(false);
                glitchBars[i] = img;
            }
        }

        private void BuildSectorBanner(RectTransform parent)
        {
            GameObject bannerGo = new GameObject("OsSectorBanner", typeof(RectTransform), typeof(CanvasGroup));
            bannerGo.transform.SetParent(parent, false);
            RectTransform rect = bannerGo.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -118f);
            rect.sizeDelta = new Vector2(680f, 114f);

            sectorGroup = bannerGo.GetComponent<CanvasGroup>();
            sectorGroup.alpha = 0f;
            sectorGroup.interactable = false;
            sectorGroup.blocksRaycasts = false;

            // Subtle dark translucent backing strip
            GameObject bgGo = new GameObject("Backdrop", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            bgGo.transform.SetParent(rect, false);
            RectTransform bgRect = bgGo.GetComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = new Vector2(40f, 0f);
            bgRect.offsetMax = new Vector2(-40f, 0f);
            UnityEngine.UI.Image bgImg = bgGo.GetComponent<UnityEngine.UI.Image>();
            bgImg.color = new Color(0.012f, 0.025f, 0.075f, 0.64f);
            bgImg.raycastTarget = false;

            sectorHeaderText = CreateText("SectorHeader", rect, 15f, AccentCyan, FontStyles.Bold, TextAlignmentOptions.Center);
            sectorHeaderText.characterSpacing = 5f;
            sectorHeaderText.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            sectorHeaderText.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            sectorHeaderText.rectTransform.pivot = new Vector2(0.5f, 1f);
            sectorHeaderText.rectTransform.anchoredPosition = new Vector2(0f, -10f);
            sectorHeaderText.rectTransform.sizeDelta = new Vector2(620f, 22f);

            GameObject lineGo = new GameObject("SectorAccentLine", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            lineGo.transform.SetParent(rect, false);
            sectorLineRect = lineGo.GetComponent<RectTransform>();
            sectorLineRect.anchorMin = new Vector2(0.5f, 1f);
            sectorLineRect.anchorMax = new Vector2(0.5f, 1f);
            sectorLineRect.pivot = new Vector2(0.5f, 0.5f);
            sectorLineRect.anchoredPosition = new Vector2(0f, -38f);
            sectorLineRect.sizeDelta = new Vector2(540f, 2f);
            sectorLineImage = lineGo.GetComponent<UnityEngine.UI.Image>();
            sectorLineImage.color = AccentCyan;
            sectorLineImage.raycastTarget = false;

            sectorTitleText = CreateText("SectorTitle", rect, 32f, TextPrimary, FontStyles.Bold, TextAlignmentOptions.Center);
            sectorTitleText.characterSpacing = 6f;
            sectorTitleText.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            sectorTitleText.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            sectorTitleText.rectTransform.pivot = new Vector2(0.5f, 1f);
            sectorTitleText.rectTransform.anchoredPosition = new Vector2(0f, -44f);
            sectorTitleText.rectTransform.sizeDelta = new Vector2(640f, 40f);

            sectorStatusText = CreateText("SectorStatus", rect, 14f, AccentCyan, FontStyles.Bold, TextAlignmentOptions.Center);
            sectorStatusText.characterSpacing = 3.5f;
            sectorStatusText.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            sectorStatusText.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            sectorStatusText.rectTransform.pivot = new Vector2(0.5f, 0f);
            sectorStatusText.rectTransform.anchoredPosition = new Vector2(0f, 8f);
            sectorStatusText.rectTransform.sizeDelta = new Vector2(620f, 22f);

            bannerGo.SetActive(false);
        }

        private void BuildScannerMiniLog(RectTransform parent)
        {
            GameObject containerGo = new GameObject("ScannerMiniLog", typeof(RectTransform));
            containerGo.transform.SetParent(parent, false);
            RectTransform containerRect = containerGo.GetComponent<RectTransform>();
            containerRect.anchorMin = new Vector2(0f, 0f);
            containerRect.anchorMax = new Vector2(0f, 0f);
            containerRect.pivot = new Vector2(0f, 0f);
            containerRect.anchoredPosition = new Vector2(32f, 26f);
            containerRect.sizeDelta = new Vector2(560f, 108f);

            for (int i = 0; i < MaxLogEntries; i++)
            {
                GameObject rowGo = new GameObject($"LogRow_{i}", typeof(RectTransform), typeof(CanvasGroup), typeof(UnityEngine.UI.Image));
                rowGo.transform.SetParent(containerRect, false);
                RectTransform rowRect = rowGo.GetComponent<RectTransform>();
                rowRect.anchorMin = new Vector2(0f, 0f);
                rowRect.anchorMax = new Vector2(1f, 0f);
                rowRect.pivot = new Vector2(0f, 0f);
                rowRect.anchoredPosition = new Vector2(0f, (MaxLogEntries - 1 - i) * 34f);
                rowRect.sizeDelta = new Vector2(0f, 28f);

                UnityEngine.UI.Image rowBg = rowGo.GetComponent<UnityEngine.UI.Image>();
                rowBg.color = LogBg;
                rowBg.raycastTarget = false;

                GameObject barGo = new GameObject("AccentBar", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                barGo.transform.SetParent(rowRect, false);
                RectTransform barRect = barGo.GetComponent<RectTransform>();
                barRect.anchorMin = new Vector2(0f, 0f);
                barRect.anchorMax = new Vector2(0f, 1f);
                barRect.pivot = new Vector2(0f, 0.5f);
                barRect.sizeDelta = new Vector2(3.5f, 0f);
                UnityEngine.UI.Image barImg = barGo.GetComponent<UnityEngine.UI.Image>();
                barImg.color = AccentCyan;
                barImg.raycastTarget = false;

                TMP_Text lbl = CreateText("Text", rowRect, 14f, TextPrimary, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
                lbl.characterSpacing = 1.5f;
                lbl.rectTransform.anchorMin = Vector2.zero;
                lbl.rectTransform.anchorMax = Vector2.one;
                lbl.rectTransform.offsetMin = new Vector2(12f, 0f);
                lbl.rectTransform.offsetMax = new Vector2(-10f, 0f);

                rowGo.SetActive(false);
                logRows[i] = new LogRowUi
                {
                    Root = rowGo,
                    Group = rowGo.GetComponent<CanvasGroup>(),
                    LeftAccent = barImg,
                    Label = lbl
                };
            }
        }

        private void BuildAdvisoryCard(RectTransform parent)
        {
            GameObject cardGo = new GameObject("SecurityAdvisoryCard", typeof(RectTransform), typeof(CanvasGroup), typeof(UnityEngine.UI.Image));
            cardGo.transform.SetParent(parent, false);
            RectTransform rect = cardGo.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 34f);
            rect.sizeDelta = new Vector2(780f, 70f);

            advisoryGroup = cardGo.GetComponent<CanvasGroup>();
            advisoryGroup.alpha = 0f;
            advisoryGroup.interactable = false;
            advisoryGroup.blocksRaycasts = false;

            UnityEngine.UI.Image bg = cardGo.GetComponent<UnityEngine.UI.Image>();
            bg.color = PanelBg;
            bg.raycastTarget = false;

            GameObject barGo = new GameObject("LeftBar", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            barGo.transform.SetParent(rect, false);
            RectTransform barRect = barGo.GetComponent<RectTransform>();
            barRect.anchorMin = new Vector2(0f, 0f);
            barRect.anchorMax = new Vector2(0f, 1f);
            barRect.pivot = new Vector2(0f, 0.5f);
            barRect.sizeDelta = new Vector2(4f, 0f);
            advisoryLeftBar = barGo.GetComponent<UnityEngine.UI.Image>();
            advisoryLeftBar.color = AccentCyan;
            advisoryLeftBar.raycastTarget = false;

            advisoryHeaderText = CreateText("Header", rect, 14f, AccentCyan, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            advisoryHeaderText.characterSpacing = 3.5f;
            advisoryHeaderText.rectTransform.anchorMin = new Vector2(0f, 0.52f);
            advisoryHeaderText.rectTransform.anchorMax = new Vector2(1f, 1f);
            advisoryHeaderText.rectTransform.offsetMin = new Vector2(18f, 0f);
            advisoryHeaderText.rectTransform.offsetMax = new Vector2(-18f, -6f);

            advisoryBodyText = CreateText("Body", rect, 16f, TextPrimary, FontStyles.Italic, TextAlignmentOptions.MidlineLeft);
            advisoryBodyText.enableAutoSizing = true;
            advisoryBodyText.fontSizeMin = 13f;
            advisoryBodyText.fontSizeMax = 16f;
            advisoryBodyText.rectTransform.anchorMin = new Vector2(0f, 0f);
            advisoryBodyText.rectTransform.anchorMax = new Vector2(1f, 0.54f);
            advisoryBodyText.rectTransform.offsetMin = new Vector2(18f, 6f);
            advisoryBodyText.rectTransform.offsetMax = new Vector2(-18f, 0f);

            cardGo.SetActive(false);
        }

        private void BuildBackupKeyCard(RectTransform parent)
        {
            GameObject cardGo = new GameObject("BackupKeyDecryptedCard", typeof(RectTransform), typeof(CanvasGroup), typeof(UnityEngine.UI.Image));
            cardGo.transform.SetParent(parent, false);
            RectTransform rect = cardGo.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -116f);
            rect.sizeDelta = new Vector2(720f, 130f);

            keyCardGroup = cardGo.GetComponent<CanvasGroup>();
            keyCardGroup.alpha = 0f;
            keyCardGroup.interactable = false;
            keyCardGroup.blocksRaycasts = false;

            UnityEngine.UI.Image bg = cardGo.GetComponent<UnityEngine.UI.Image>();
            bg.color = new Color(0.018f, 0.036f, 0.115f, 0.92f);
            bg.raycastTarget = false;

            GameObject topLineGo = new GameObject("TopLine", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            topLineGo.transform.SetParent(rect, false);
            RectTransform topRect = topLineGo.GetComponent<RectTransform>();
            topRect.anchorMin = new Vector2(0f, 1f);
            topRect.anchorMax = new Vector2(1f, 1f);
            topRect.pivot = new Vector2(0.5f, 1f);
            topRect.sizeDelta = new Vector2(0f, 3f);
            keyCardTopLine = topLineGo.GetComponent<UnityEngine.UI.Image>();
            keyCardTopLine.color = AccentGold;
            keyCardTopLine.raycastTarget = false;

            GameObject botLineGo = new GameObject("BottomLine", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            botLineGo.transform.SetParent(rect, false);
            RectTransform botRect = botLineGo.GetComponent<RectTransform>();
            botRect.anchorMin = new Vector2(0f, 0f);
            botRect.anchorMax = new Vector2(1f, 0f);
            botRect.pivot = new Vector2(0.5f, 0f);
            botRect.sizeDelta = new Vector2(0f, 2f);
            keyCardBottomLine = botLineGo.GetComponent<UnityEngine.UI.Image>();
            keyCardBottomLine.color = new Color(AccentGold.r, AccentGold.g, AccentGold.b, 0.45f);
            keyCardBottomLine.raycastTarget = false;

            keyCardHeaderText = CreateText("Header", rect, 15f, AccentGold, FontStyles.Bold, TextAlignmentOptions.Center);
            keyCardHeaderText.characterSpacing = 5f;
            keyCardHeaderText.rectTransform.anchorMin = new Vector2(0f, 1f);
            keyCardHeaderText.rectTransform.anchorMax = new Vector2(1f, 1f);
            keyCardHeaderText.rectTransform.pivot = new Vector2(0.5f, 1f);
            keyCardHeaderText.rectTransform.anchoredPosition = new Vector2(0f, -12f);
            keyCardHeaderText.rectTransform.sizeDelta = new Vector2(-36f, 22f);

            keyCardTitleText = CreateText("Title", rect, 28f, TextPrimary, FontStyles.Bold, TextAlignmentOptions.Center);
            keyCardTitleText.characterSpacing = 5f;
            keyCardTitleText.rectTransform.anchorMin = new Vector2(0f, 1f);
            keyCardTitleText.rectTransform.anchorMax = new Vector2(1f, 1f);
            keyCardTitleText.rectTransform.pivot = new Vector2(0.5f, 1f);
            keyCardTitleText.rectTransform.anchoredPosition = new Vector2(0f, -40f);
            keyCardTitleText.rectTransform.sizeDelta = new Vector2(-36f, 36f);

            keyCardLessonText = CreateText("Lesson", rect, 16f, TextMuted, FontStyles.Italic, TextAlignmentOptions.Center);
            keyCardLessonText.textWrappingMode = TextWrappingModes.Normal;
            keyCardLessonText.enableAutoSizing = true;
            keyCardLessonText.fontSizeMin = 13f;
            keyCardLessonText.fontSizeMax = 16f;
            keyCardLessonText.rectTransform.anchorMin = new Vector2(0f, 0f);
            keyCardLessonText.rectTransform.anchorMax = new Vector2(1f, 0f);
            keyCardLessonText.rectTransform.pivot = new Vector2(0.5f, 0f);
            keyCardLessonText.rectTransform.anchoredPosition = new Vector2(0f, 12f);
            keyCardLessonText.rectTransform.sizeDelta = new Vector2(-48f, 36f);

            cardGo.SetActive(false);
        }

        private TMP_Text CreateText(
            string name,
            RectTransform parent,
            float fontSize,
            Color color,
            FontStyles style,
            TextAlignmentOptions alignment)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            TextMeshProUGUI txt = go.GetComponent<TextMeshProUGUI>();
            if (uiFont != null) txt.font = uiFont;
            txt.fontSize = fontSize;
            txt.color = color;
            txt.fontStyle = style;
            txt.alignment = alignment;
            txt.raycastTarget = false;
            return txt;
        }

        #endregion
    }
}
