using System;
using System.Collections;
using System.Collections.Generic;
using KernelKnight.Player;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif

namespace KernelKnight.Environment
{
    public enum CutsceneSfxCue
    {
        None,
        BreachImpact,
        CorruptionRumble,
        BitAwaken,
        CallToAction
    }

    [Serializable]
    public sealed class CutsceneSlideData
    {
        public string chapterTag = "AETHEL-OS // LOG 01";
        [TextArea(2, 4)]
        public string subtitle = string.Empty;
        public Sprite artwork;
        public Color accentColor = new Color(0.24f, 0.88f, 1f, 1f);

        [Header("Ken Burns Camera")]
        public float startScale = 1.02f;
        public float endScale = 1.09f;
        public Vector2 startOffset = Vector2.zero;
        public Vector2 endOffset = new Vector2(0f, 12f);

        [Header("Timing & FX")]
        public float holdAfterRevealSeconds = 3.8f;
        [Range(0f, 1f)] public float glitchIntensity = 0f;
        public float ambientGlitchInterval = 0f;
        public float impactShakeStrength = 0f;
        public Color impactFlashColor = Color.clear;
        public CutsceneSfxCue sfxCue = CutsceneSfxCue.None;
    }

    public sealed class OpeningCutsceneController : MonoBehaviour
    {
        private const int AmbientMoteCount = 14;
        private const float DefaultCrossfadeDuration = 0.72f;
        private const float DefaultTypewriterCharsPerSec = 52f;
        private const float MinimumInputCooldown = 0.16f;

        private static readonly Color PipInactiveColor = new Color(0.32f, 0.44f, 0.56f, 0.42f);
        private static readonly Color PipCompletedColor = new Color(0.45f, 0.76f, 0.90f, 0.75f);

        [Header("Flow")]
        [SerializeField] private string nextSceneName = "TutorialIntro";
        [SerializeField] private string fallbackSceneName = "Room1_AethelCitadel";
        [SerializeField] private bool autoAdvanceSlides = true;
        [SerializeField] private float fadeInDuration = 0.75f;
        [SerializeField] private float fadeOutDuration = 0.65f;
        [SerializeField] private float crossfadeDuration = DefaultCrossfadeDuration;
        [SerializeField] private float typewriterCharsPerSecond = DefaultTypewriterCharsPerSec;

        [Header("UI References")]
        [SerializeField] private RectTransform stageViewport;
        [SerializeField] private UnityEngine.UI.Image artLayerA;
        [SerializeField] private UnityEngine.UI.Image artLayerB;
        [SerializeField] private UnityEngine.UI.Image glitchRedLayer;
        [SerializeField] private UnityEngine.UI.Image glitchCyanLayer;
        [SerializeField] private UnityEngine.UI.Image vignetteOverlay;
        [SerializeField] private UnityEngine.UI.Image scanlineOverlay;
        [SerializeField] private UnityEngine.UI.Image flashOverlay;
        [SerializeField] private UnityEngine.UI.Image bottomAccentLine;
        [SerializeField] private UnityEngine.UI.Image progressFillImage;
        [SerializeField] private UnityEngine.UI.Image fadeCurtain;
        [SerializeField] private RectTransform motesContainer;
        [SerializeField] private RectTransform pipsContainer;
        [SerializeField] private TMP_Text chapterTagText;
        [SerializeField] private TMP_Text subtitleText;
        [SerializeField] private TMP_Text continueLabelText;
        [SerializeField] private UnityEngine.UI.Button advanceClickArea;
        [SerializeField] private UnityEngine.UI.Button continueButton;
        [SerializeField] private UnityEngine.UI.Button skipButton;

        [Header("Slides")]
        [SerializeField] private List<CutsceneSlideData> slides = new List<CutsceneSlideData>();

        private sealed class AmbientMote
        {
            public RectTransform Rect;
            public UnityEngine.UI.Image Image;
            public float SpeedY;
            public float DriftAmpX;
            public float DriftFreq;
            public float Phase;
            public float BaseAlpha;
            public float AnchorX;
            public float PosY;
        }

        private readonly List<UnityEngine.UI.Image> pipImages = new List<UnityEngine.UI.Image>();
        private readonly List<AmbientMote> ambientMotes = new List<AmbientMote>();

        private Texture2D runtimeVignetteTex;
        private Sprite runtimeVignetteSprite;
        private Texture2D runtimeScanlineTex;
        private Sprite runtimeScanlineSprite;
        private Texture2D runtimeSoftDotTex;
        private Sprite runtimeSoftDotSprite;

        private bool usingLayerA = true;
        private int currentSlideIndex = -1;
        private bool isTyping;
        private bool skipTypewriterRequested;
        private bool advanceRequested;
        private bool skipAllRequested;
        private bool isFinished;
        private float lastInputTime = -10f;
        private float currentSlideElapsed;
        private float currentSlideTotalDuration = 6f;
        private float shakeTimeRemaining;
        private float shakeMagnitude;
        private float nextAmbientGlitchTime;
        private Color activeAccentColor = new Color(0.24f, 0.88f, 1f, 1f);
        private Vector2 stageBaseAnchoredPos;

        private Coroutine playbackRoutine;
        private Coroutine glitchRoutine;

        public int CurrentSlideIndex => currentSlideIndex;
        public int SlideCount => slides != null ? slides.Count : 0;
        public bool IsFinished => isFinished;

        public void ConfigureReferences(
            RectTransform stage,
            UnityEngine.UI.Image layerA,
            UnityEngine.UI.Image layerB,
            UnityEngine.UI.Image glitchRed,
            UnityEngine.UI.Image glitchCyan,
            UnityEngine.UI.Image vignette,
            UnityEngine.UI.Image scanlines,
            UnityEngine.UI.Image flash,
            UnityEngine.UI.Image accentLine,
            UnityEngine.UI.Image progressFill,
            UnityEngine.UI.Image curtain,
            RectTransform motesRoot,
            RectTransform pipsRoot,
            TMP_Text chapterTag,
            TMP_Text subtitle,
            TMP_Text continueLabel,
            UnityEngine.UI.Button clickArea,
            UnityEngine.UI.Button nextBtn,
            UnityEngine.UI.Button skipBtn,
            List<CutsceneSlideData> slideList,
            string nextScene)
        {
            stageViewport = stage;
            artLayerA = layerA;
            artLayerB = layerB;
            glitchRedLayer = glitchRed;
            glitchCyanLayer = glitchCyan;
            vignetteOverlay = vignette;
            scanlineOverlay = scanlines;
            flashOverlay = flash;
            bottomAccentLine = accentLine;
            progressFillImage = progressFill;
            fadeCurtain = curtain;
            motesContainer = motesRoot;
            pipsContainer = pipsRoot;
            chapterTagText = chapterTag;
            subtitleText = subtitle;
            continueLabelText = continueLabel;
            advanceClickArea = clickArea;
            continueButton = nextBtn;
            skipButton = skipBtn;
            slides = slideList ?? new List<CutsceneSlideData>();
            if (!string.IsNullOrWhiteSpace(nextScene))
                nextSceneName = nextScene;
        }

        public void SetSlides(List<CutsceneSlideData> newSlides)
        {
            slides = newSlides ?? new List<CutsceneSlideData>();
            RebuildSlidePips();
        }

        public void AdvanceOrComplete()
        {
            if (isFinished)
                return;

            if (Time.unscaledTime - lastInputTime < MinimumInputCooldown)
                return;

            lastInputTime = Time.unscaledTime;
            AudioManager.Instance?.PlayButtonClick();

            if (isTyping)
            {
                skipTypewriterRequested = true;
            }
            else
            {
                advanceRequested = true;
            }
        }

        public void SkipCutscene()
        {
            if (isFinished || skipAllRequested)
                return;

            lastInputTime = Time.unscaledTime;
            skipAllRequested = true;
            skipTypewriterRequested = true;
            advanceRequested = true;
            AudioManager.Instance?.PlayButtonClick();
        }

        public void ShowSlide(int index)
        {
            if (slides == null || slides.Count == 0)
                return;

            int clamped = Mathf.Clamp(index, 0, slides.Count - 1);
            if (playbackRoutine != null)
            {
                StopCoroutine(playbackRoutine);
                playbackRoutine = null;
            }

            playbackRoutine = StartCoroutine(PlayFromIndexRoutine(clamped));
        }

        private void Awake()
        {
            Time.timeScale = 1f;
            if (stageViewport != null)
                stageBaseAnchoredPos = stageViewport.anchoredPosition;

            WireButtons();
            BuildRuntimeOverlays();
            RebuildSlidePips();
            BuildAmbientMotes();
        }

        private void Start()
        {
            if (slides == null || slides.Count == 0)
            {
                slides = CreateDefaultSlides();
                RebuildSlidePips();
            }

            if (fadeCurtain != null)
            {
                fadeCurtain.gameObject.SetActive(true);
                fadeCurtain.color = new Color(0f, 0f, 0f, 1f);
            }

            if (flashOverlay != null)
                flashOverlay.color = new Color(1f, 1f, 1f, 0f);

            if (glitchRedLayer != null)
                glitchRedLayer.color = new Color(1f, 0.16f, 0.48f, 0f);

            if (glitchCyanLayer != null)
                glitchCyanLayer.color = new Color(0.18f, 0.94f, 1f, 0f);

            playbackRoutine = StartCoroutine(PlayFromIndexRoutine(0));
        }

        private void OnDestroy()
        {
            if (advanceClickArea != null) advanceClickArea.onClick.RemoveListener(AdvanceOrComplete);
            if (continueButton != null) continueButton.onClick.RemoveListener(AdvanceOrComplete);
            if (skipButton != null) skipButton.onClick.RemoveListener(SkipCutscene);

            if (runtimeVignetteSprite != null) Destroy(runtimeVignetteSprite);
            if (runtimeVignetteTex != null) Destroy(runtimeVignetteTex);
            if (runtimeScanlineSprite != null) Destroy(runtimeScanlineSprite);
            if (runtimeScanlineTex != null) Destroy(runtimeScanlineTex);
            if (runtimeSoftDotSprite != null) Destroy(runtimeSoftDotSprite);
            if (runtimeSoftDotTex != null) Destroy(runtimeSoftDotTex);
        }

        private void Update()
        {
            if (isFinished)
                return;

            PollInputs();
            UpdateKenBurnsMotion();
            UpdateStageShake();
            UpdateAmbientMotes();
            UpdateContinuePromptPulse();
            UpdateAmbientGlitch();
        }

        private void WireButtons()
        {
            if (advanceClickArea != null)
            {
                advanceClickArea.onClick.RemoveListener(AdvanceOrComplete);
                advanceClickArea.onClick.AddListener(AdvanceOrComplete);
            }

            if (continueButton != null)
            {
                continueButton.onClick.RemoveListener(AdvanceOrComplete);
                continueButton.onClick.AddListener(AdvanceOrComplete);
            }

            if (skipButton != null)
            {
                skipButton.onClick.RemoveListener(SkipCutscene);
                skipButton.onClick.AddListener(SkipCutscene);
            }
        }

        private void PollInputs()
        {
#if ENABLE_INPUT_SYSTEM
            bool pressedAdvance = false;
            bool pressedSkip = false;

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.spaceKey.wasPressedThisFrame ||
                    kb.enterKey.wasPressedThisFrame ||
                    kb.numpadEnterKey.wasPressedThisFrame ||
                    kb.rightArrowKey.wasPressedThisFrame ||
                    kb.dKey.wasPressedThisFrame)
                {
                    pressedAdvance = true;
                }

                if (kb.escapeKey.wasPressedThisFrame)
                {
                    pressedSkip = true;
                }
            }

            for (int i = 0; i < Gamepad.all.Count; i++)
            {
                Gamepad pad = Gamepad.all[i];
                if (pad == null || !pad.added) continue;

                if (pad.buttonSouth.wasPressedThisFrame || pad.dpad.right.wasPressedThisFrame)
                    pressedAdvance = true;

                if (pad.startButton.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame)
                    pressedSkip = true;
            }

            for (int i = 0; i < Joystick.all.Count; i++)
            {
                Joystick joy = Joystick.all[i];
                if (joy == null || !joy.added || joy is Gamepad) continue;

                List<ButtonControl> btns = PlayerInputHandler.GetDeviceButtons(joy);
                bool triggerDown = btns.Count < 4 && joy.trigger != null && joy.trigger.wasPressedThisFrame;
                if (PlayerInputHandler.IsBtnDown(btns, 2) || triggerDown)
                    pressedAdvance = true;
                if (PlayerInputHandler.IsBtnDown(btns, 1))
                    pressedSkip = true;
            }

            if (pressedSkip)
            {
                SkipCutscene();
            }
            else if (pressedAdvance)
            {
                AdvanceOrComplete();
            }
#endif
        }

        private IEnumerator PlayFromIndexRoutine(int startIndex)
        {
            skipAllRequested = false;

            for (int i = startIndex; i < slides.Count; i++)
            {
                if (skipAllRequested)
                    break;

                yield return PresentSlideRoutine(i, isFirstSlide: i == startIndex);

                if (skipAllRequested)
                    break;
            }

            yield return FinishAndTransitionRoutine();
        }

        private IEnumerator PresentSlideRoutine(int index, bool isFirstSlide)
        {
            currentSlideIndex = index;
            CutsceneSlideData slide = slides[index];
            activeAccentColor = slide.accentColor;

            float revealSeconds = Mathf.Max(0.35f, (slide.subtitle != null ? slide.subtitle.Length : 0) / Mathf.Max(10f, typewriterCharsPerSecond));
            currentSlideElapsed = 0f;
            currentSlideTotalDuration = revealSeconds + Mathf.Max(1.2f, slide.holdAfterRevealSeconds);
            nextAmbientGlitchTime = slide.ambientGlitchInterval > 0.1f
                ? Time.unscaledTime + slide.ambientGlitchInterval
                : float.PositiveInfinity;

            UpdateSlidePips(index);
            UpdateMoodAccent(slide);

            if (chapterTagText != null)
            {
                chapterTagText.text = slide.chapterTag;
                chapterTagText.color = Color.Lerp(slide.accentColor, Color.white, 0.35f);
            }

            if (continueLabelText != null)
            {
                continueLabelText.text = index == slides.Count - 1
                    ? "MULAI  [SPASI / KLIK]"
                    : "LANJUT  [SPASI / KLIK]";
            }

            if (subtitleText != null)
            {
                subtitleText.text = slide.subtitle;
                subtitleText.maxVisibleCharacters = 0;
                subtitleText.alpha = 1f;
            }

            SetProgressFill(0f);

            // Crossfade artwork into active layer
            UnityEngine.UI.Image incoming = usingLayerA ? artLayerA : artLayerB;
            UnityEngine.UI.Image outgoing = usingLayerA ? artLayerB : artLayerA;
            usingLayerA = !usingLayerA;

            PrepareIncomingArtLayer(incoming, slide);

            if (isFirstSlide)
            {
                if (outgoing != null)
                    outgoing.color = new Color(1f, 1f, 1f, 0f);
                if (incoming != null)
                    incoming.color = Color.white;

                TriggerSlideFx(slide);
                yield return FadeCurtainRoutine(1f, 0f, fadeInDuration);
            }
            else
            {
                TriggerSlideFx(slide);
                yield return CrossfadeArtRoutine(incoming, outgoing, crossfadeDuration);
            }

            // Typewriter reveal
            isTyping = true;
            skipTypewriterRequested = false;
            advanceRequested = false;

            if (subtitleText != null && !string.IsNullOrEmpty(slide.subtitle))
            {
                int totalChars = slide.subtitle.Length;
                float shown = 0f;
                while (subtitleText.maxVisibleCharacters < totalChars && !skipTypewriterRequested && !skipAllRequested)
                {
                    float dt = Time.unscaledDeltaTime;
                    shown += dt * Mathf.Max(15f, typewriterCharsPerSecond);
                    subtitleText.maxVisibleCharacters = Mathf.Clamp(Mathf.FloorToInt(shown), 0, totalChars);
                    UpdateProgressFill(dt);
                    yield return null;
                }

                subtitleText.maxVisibleCharacters = totalChars;
            }

            isTyping = false;
            skipTypewriterRequested = false;

            // Wait for hold duration (auto-advance) or player advance
            float holdElapsed = 0f;
            float holdDuration = Mathf.Max(1.2f, slide.holdAfterRevealSeconds);
            while (!advanceRequested && !skipAllRequested)
            {
                float dt = Time.unscaledDeltaTime;
                holdElapsed += dt;
                UpdateProgressFill(dt);

                if (autoAdvanceSlides && holdElapsed >= holdDuration)
                    break;

                yield return null;
            }

            SetProgressFill(1f);

            // Subtle subtitle fade-out between slides
            if (!skipAllRequested && index < slides.Count - 1 && subtitleText != null)
            {
                float fadeTime = 0.24f;
                float t = 0f;
                while (t < fadeTime && !skipAllRequested)
                {
                    t += Time.unscaledDeltaTime;
                    subtitleText.alpha = Mathf.Lerp(1f, 0f, Mathf.Clamp01(t / fadeTime));
                    yield return null;
                }
            }
        }

        private void PrepareIncomingArtLayer(UnityEngine.UI.Image layer, CutsceneSlideData slide)
        {
            if (layer == null)
                return;

            layer.sprite = slide.artwork;
            layer.preserveAspect = false;
            layer.transform.SetAsLastSibling();
            if (glitchRedLayer != null) glitchRedLayer.transform.SetAsLastSibling();
            if (glitchCyanLayer != null) glitchCyanLayer.transform.SetAsLastSibling();

            RectTransform rt = layer.rectTransform;
            rt.localScale = Vector3.one * slide.startScale;
            rt.anchoredPosition = slide.startOffset;
        }

        private IEnumerator CrossfadeArtRoutine(UnityEngine.UI.Image incoming, UnityEngine.UI.Image outgoing, float duration)
        {
            if (duration <= 0f)
            {
                if (incoming != null) incoming.color = Color.white;
                if (outgoing != null) outgoing.color = new Color(1f, 1f, 1f, 0f);
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration && !skipAllRequested)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                if (incoming != null) incoming.color = new Color(1f, 1f, 1f, t);
                if (outgoing != null) outgoing.color = new Color(1f, 1f, 1f, 1f - t);
                yield return null;
            }

            if (incoming != null) incoming.color = Color.white;
            if (outgoing != null) outgoing.color = new Color(1f, 1f, 1f, 0f);
        }

        private void TriggerSlideFx(CutsceneSlideData slide)
        {
            if (slide.impactShakeStrength > 0.01f)
            {
                shakeMagnitude = slide.impactShakeStrength;
                shakeTimeRemaining = 0.42f;
            }

            if (slide.impactFlashColor.a > 0.01f && flashOverlay != null)
            {
                StartCoroutine(FlashRoutine(slide.impactFlashColor, 0.38f));
            }

            if (slide.glitchIntensity > 0.01f)
            {
                TriggerGlitchBurst(slide.artwork, slide.glitchIntensity, 0.42f);
            }

            PlaySlideSfx(slide.sfxCue);
        }

        private void PlaySlideSfx(CutsceneSfxCue cue)
        {
            AudioManager audio = AudioManager.Instance;
            if (audio == null)
                return;

            switch (cue)
            {
                case CutsceneSfxCue.BreachImpact:
                    if (audio.bossEnergySfx != null)
                        audio.PlaySfx(audio.bossEnergySfx, 0.58f, 0.04f);
                    break;
                case CutsceneSfxCue.CorruptionRumble:
                    if (audio.bossSlamSfx != null)
                        audio.PlaySfx(audio.bossSlamSfx, 0.42f, 0.03f);
                    break;
                case CutsceneSfxCue.BitAwaken:
                    if (audio.healCompleteSfx != null)
                        audio.PlaySfx(audio.healCompleteSfx, 0.48f, 0.03f);
                    break;
                case CutsceneSfxCue.CallToAction:
                    if (audio.parryClangSfx != null)
                        audio.PlaySfx(audio.parryClangSfx, 0.36f, 0.02f);
                    break;
            }
        }

        private void TriggerGlitchBurst(Sprite art, float intensity, float duration)
        {
            if (glitchRedLayer == null || glitchCyanLayer == null || art == null)
                return;

            if (glitchRoutine != null)
                StopCoroutine(glitchRoutine);

            glitchRoutine = StartCoroutine(GlitchBurstRoutine(art, intensity, duration));
        }

        private IEnumerator GlitchBurstRoutine(Sprite art, float intensity, float duration)
        {
            glitchRedLayer.sprite = art;
            glitchCyanLayer.sprite = art;
            glitchRedLayer.preserveAspect = false;
            glitchCyanLayer.preserveAspect = false;

            float elapsed = 0f;
            while (elapsed < duration && !skipAllRequested)
            {
                elapsed += Time.unscaledDeltaTime;
                float decay = 1f - Mathf.Clamp01(elapsed / duration);
                float jitterX = Mathf.Lerp(10f, 34f, intensity) * decay;
                float jitterY = Mathf.Lerp(2f, 8f, intensity) * decay;
                float alpha = Mathf.Lerp(0.18f, 0.52f, intensity) * decay;

                UnityEngine.UI.Image activeArt = usingLayerA ? artLayerB : artLayerA;
                Vector3 activeScale = activeArt != null ? activeArt.rectTransform.localScale : Vector3.one;
                Vector2 activePos = activeArt != null ? activeArt.rectTransform.anchoredPosition : Vector2.zero;

                glitchRedLayer.rectTransform.localScale = activeScale;
                glitchCyanLayer.rectTransform.localScale = activeScale;
                glitchRedLayer.rectTransform.anchoredPosition = activePos + new Vector2(UnityEngine.Random.Range(jitterX * 0.4f, jitterX), UnityEngine.Random.Range(-jitterY, jitterY));
                glitchCyanLayer.rectTransform.anchoredPosition = activePos + new Vector2(-UnityEngine.Random.Range(jitterX * 0.4f, jitterX), UnityEngine.Random.Range(-jitterY, jitterY));

                glitchRedLayer.color = new Color(1f, 0.16f, 0.48f, alpha);
                glitchCyanLayer.color = new Color(0.18f, 0.94f, 1f, alpha * 0.85f);

                yield return new WaitForSecondsRealtime(0.035f);
            }

            glitchRedLayer.color = new Color(1f, 0.16f, 0.48f, 0f);
            glitchCyanLayer.color = new Color(0.18f, 0.94f, 1f, 0f);
            glitchRoutine = null;
        }

        private IEnumerator FlashRoutine(Color flashColor, float duration)
        {
            if (flashOverlay == null)
                yield break;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = 1f - Mathf.Clamp01(elapsed / duration);
                flashOverlay.color = new Color(flashColor.r, flashColor.g, flashColor.b, flashColor.a * t * t);
                yield return null;
            }

            flashOverlay.color = new Color(flashColor.r, flashColor.g, flashColor.b, 0f);
        }

        private IEnumerator FadeCurtainRoutine(float fromAlpha, float toAlpha, float duration)
        {
            if (fadeCurtain == null)
                yield break;

            fadeCurtain.gameObject.SetActive(true);
            if (duration <= 0f)
            {
                fadeCurtain.color = new Color(0f, 0f, 0f, toAlpha);
                if (toAlpha <= 0.001f) fadeCurtain.gameObject.SetActive(false);
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float a = Mathf.Lerp(fromAlpha, toAlpha, Mathf.Clamp01(elapsed / duration));
                fadeCurtain.color = new Color(0f, 0f, 0f, a);
                yield return null;
            }

            fadeCurtain.color = new Color(0f, 0f, 0f, toAlpha);
            if (toAlpha <= 0.001f)
                fadeCurtain.gameObject.SetActive(false);
        }

        private IEnumerator FinishAndTransitionRoutine()
        {
            if (isFinished)
                yield break;

            isFinished = true;
            ProfileSaveSystem.MarkOpeningCutsceneCompleted();

            AudioManager.Instance?.FadeOutAndStopMusic(Mathf.Max(0.35f, fadeOutDuration));
            yield return FadeCurtainRoutine(0f, 1f, fadeOutDuration);

            string destination = IsSceneInBuildSettings(nextSceneName)
                ? nextSceneName
                : fallbackSceneName;

            if (IsSceneInBuildSettings(destination))
            {
                SceneManager.LoadScene(destination);
            }
            else
            {
                Debug.LogError($"[OpeningCutsceneController] Scene tujuan '{destination}' tidak ditemukan di Build Settings.", this);
            }
        }

        private void UpdateKenBurnsMotion()
        {
            if (currentSlideIndex < 0 || currentSlideIndex >= slides.Count)
                return;

            CutsceneSlideData slide = slides[currentSlideIndex];
            UnityEngine.UI.Image activeLayer = usingLayerA ? artLayerB : artLayerA;
            if (activeLayer == null)
                return;

            currentSlideElapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(currentSlideElapsed / Mathf.Max(0.5f, currentSlideTotalDuration));
            float eased = Mathf.SmoothStep(0f, 1f, progress);

            float scale = Mathf.Lerp(slide.startScale, slide.endScale, eased);
            Vector2 offset = Vector2.Lerp(slide.startOffset, slide.endOffset, eased);

            activeLayer.rectTransform.localScale = Vector3.one * scale;
            activeLayer.rectTransform.anchoredPosition = offset;
        }

        private void UpdateStageShake()
        {
            if (stageViewport == null)
                return;

            if (shakeTimeRemaining > 0f)
            {
                shakeTimeRemaining = Mathf.Max(0f, shakeTimeRemaining - Time.unscaledDeltaTime);
                float damper = shakeTimeRemaining / 0.42f;
                Vector2 jitter = UnityEngine.Random.insideUnitCircle * (shakeMagnitude * damper);
                stageViewport.anchoredPosition = stageBaseAnchoredPos + jitter;
            }
            else if (stageViewport.anchoredPosition != stageBaseAnchoredPos)
            {
                stageViewport.anchoredPosition = stageBaseAnchoredPos;
            }
        }

        private void UpdateAmbientGlitch()
        {
            if (currentSlideIndex < 0 || currentSlideIndex >= slides.Count)
                return;

            CutsceneSlideData slide = slides[currentSlideIndex];
            if (slide.ambientGlitchInterval <= 0.1f || Time.unscaledTime < nextAmbientGlitchTime)
                return;

            nextAmbientGlitchTime = Time.unscaledTime + slide.ambientGlitchInterval + UnityEngine.Random.Range(-0.4f, 0.7f);
            TriggerGlitchBurst(slide.artwork, Mathf.Max(0.28f, slide.glitchIntensity * 0.65f), 0.18f);
        }

        private void UpdateProgressFill(float dt)
        {
            if (progressFillImage == null)
                return;

            float current = progressFillImage.rectTransform.anchorMax.x;
            float target = Mathf.Clamp01(currentSlideElapsed / Mathf.Max(0.5f, currentSlideTotalDuration));
            SetProgressFill(Mathf.MoveTowards(current, target, dt * 1.5f));
        }

        private void SetProgressFill(float normalized)
        {
            if (progressFillImage == null)
                return;

            RectTransform rt = progressFillImage.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new Vector2(Mathf.Clamp01(normalized), 1f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private void UpdateContinuePromptPulse()
        {
            if (continueLabelText == null)
                return;

            float pulse = isTyping
                ? 0.52f
                : 0.74f + 0.26f * Mathf.Sin(Time.unscaledTime * 3.4f);

            Color c = continueLabelText.color;
            c.a = pulse;
            continueLabelText.color = c;
        }

        private void UpdateMoodAccent(CutsceneSlideData slide)
        {
            if (bottomAccentLine != null)
                bottomAccentLine.color = new Color(slide.accentColor.r, slide.accentColor.g, slide.accentColor.b, 0.85f);

            if (progressFillImage != null)
                progressFillImage.color = slide.accentColor;

            if (continueLabelText != null)
                continueLabelText.color = Color.Lerp(slide.accentColor, Color.white, 0.45f);
        }

        private void RebuildSlidePips()
        {
            pipImages.Clear();
            if (pipsContainer == null)
                return;

            for (int i = pipsContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(pipsContainer.GetChild(i).gameObject);
            }

            int count = slides != null ? slides.Count : 0;
            for (int i = 0; i < count; i++)
            {
                GameObject pipGo = new GameObject($"SlidePip_{i + 1}", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.LayoutElement));
                pipGo.transform.SetParent(pipsContainer, false);

                UnityEngine.UI.LayoutElement le = pipGo.GetComponent<UnityEngine.UI.LayoutElement>();
                le.preferredWidth = 28f;
                le.preferredHeight = 5f;

                UnityEngine.UI.Image img = pipGo.GetComponent<UnityEngine.UI.Image>();
                img.color = PipInactiveColor;
                img.raycastTarget = false;
                pipImages.Add(img);
            }
        }

        private void UpdateSlidePips(int activeIndex)
        {
            for (int i = 0; i < pipImages.Count; i++)
            {
                UnityEngine.UI.Image img = pipImages[i];
                if (img == null) continue;

                UnityEngine.UI.LayoutElement le = img.GetComponent<UnityEngine.UI.LayoutElement>();
                if (i == activeIndex)
                {
                    img.color = activeAccentColor;
                    if (le != null) le.preferredWidth = 46f;
                }
                else if (i < activeIndex)
                {
                    img.color = PipCompletedColor;
                    if (le != null) le.preferredWidth = 26f;
                }
                else
                {
                    img.color = PipInactiveColor;
                    if (le != null) le.preferredWidth = 22f;
                }
            }
        }

        private void BuildRuntimeOverlays()
        {
            // Soft dark radial vignette
            if (vignetteOverlay != null)
            {
                const int size = 128;
                runtimeVignetteTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                runtimeVignetteTex.wrapMode = TextureWrapMode.Clamp;
                for (int y = 0; y < size; y++)
                {
                    float ny = (y / (float)(size - 1)) * 2f - 1f;
                    for (int x = 0; x < size; x++)
                    {
                        float nx = (x / (float)(size - 1)) * 2f - 1f;
                        float dist = Mathf.Sqrt(nx * nx * 0.85f + ny * ny * 1.15f);
                        float alpha = Mathf.SmoothStep(0.55f, 1.32f, dist) * 0.72f;
                        runtimeVignetteTex.SetPixel(x, y, new Color(0.01f, 0.02f, 0.05f, alpha));
                    }
                }
                runtimeVignetteTex.Apply();
                runtimeVignetteSprite = Sprite.Create(runtimeVignetteTex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
                vignetteOverlay.sprite = runtimeVignetteSprite;
                vignetteOverlay.color = Color.white;
                vignetteOverlay.raycastTarget = false;
            }

            // Ultra-subtle cyber scanlines
            if (scanlineOverlay != null)
            {
                runtimeScanlineTex = new Texture2D(2, 6, TextureFormat.RGBA32, false);
                runtimeScanlineTex.wrapMode = TextureWrapMode.Repeat;
                runtimeScanlineTex.filterMode = FilterMode.Point;
                for (int y = 0; y < 6; y++)
                {
                    float a = (y == 0) ? 0.09f : 0f;
                    Color c = new Color(0.04f, 0.12f, 0.22f, a);
                    runtimeScanlineTex.SetPixel(0, y, c);
                    runtimeScanlineTex.SetPixel(1, y, c);
                }
                runtimeScanlineTex.Apply();
                runtimeScanlineSprite = Sprite.Create(runtimeScanlineTex, new Rect(0f, 0f, 2f, 6f), new Vector2(0.5f, 0.5f));
                scanlineOverlay.sprite = runtimeScanlineSprite;
                scanlineOverlay.type = UnityEngine.UI.Image.Type.Tiled;
                scanlineOverlay.pixelsPerUnitMultiplier = 0.5f;
                scanlineOverlay.color = Color.white;
                scanlineOverlay.raycastTarget = false;
            }
        }

        private void BuildAmbientMotes()
        {
            ambientMotes.Clear();
            if (motesContainer == null)
                return;

            const int texSize = 24;
            runtimeSoftDotTex = new Texture2D(texSize, texSize, TextureFormat.RGBA32, false);
            runtimeSoftDotTex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < texSize; y++)
            {
                float ny = (y / (float)(texSize - 1)) * 2f - 1f;
                for (int x = 0; x < texSize; x++)
                {
                    float nx = (x / (float)(texSize - 1)) * 2f - 1f;
                    float dist = Mathf.Clamp01(Mathf.Sqrt(nx * nx + ny * ny));
                    float a = Mathf.Pow(1f - dist, 2.2f);
                    runtimeSoftDotTex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            runtimeSoftDotTex.Apply();
            runtimeSoftDotSprite = Sprite.Create(runtimeSoftDotTex, new Rect(0f, 0f, texSize, texSize), new Vector2(0.5f, 0.5f));

            for (int i = 0; i < AmbientMoteCount; i++)
            {
                GameObject moteGo = new GameObject($"AmbientMote_{i}", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                moteGo.transform.SetParent(motesContainer, false);
                RectTransform rt = moteGo.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                float size = UnityEngine.Random.Range(6f, 16f);
                rt.sizeDelta = new Vector2(size, size);

                UnityEngine.UI.Image img = moteGo.GetComponent<UnityEngine.UI.Image>();
                img.sprite = runtimeSoftDotSprite;
                img.raycastTarget = false;

                AmbientMote mote = new AmbientMote
                {
                    Rect = rt,
                    Image = img,
                    AnchorX = UnityEngine.Random.Range(-880f, 880f),
                    PosY = UnityEngine.Random.Range(-420f, 420f),
                    SpeedY = UnityEngine.Random.Range(14f, 36f),
                    DriftAmpX = UnityEngine.Random.Range(12f, 34f),
                    DriftFreq = UnityEngine.Random.Range(0.45f, 1.1f),
                    Phase = UnityEngine.Random.Range(0f, Mathf.PI * 2f),
                    BaseAlpha = UnityEngine.Random.Range(0.16f, 0.45f)
                };

                ambientMotes.Add(mote);
            }
        }

        private void UpdateAmbientMotes()
        {
            if (ambientMotes.Count == 0)
                return;

            float dt = Time.unscaledDeltaTime;
            float t = Time.unscaledTime;
            for (int i = 0; i < ambientMotes.Count; i++)
            {
                AmbientMote mote = ambientMotes[i];
                if (mote.Rect == null || mote.Image == null) continue;

                mote.PosY += mote.SpeedY * dt;
                if (mote.PosY > 440f)
                {
                    mote.PosY = -440f;
                    mote.AnchorX = UnityEngine.Random.Range(-880f, 880f);
                }

                float x = mote.AnchorX + Mathf.Sin(t * mote.DriftFreq + mote.Phase) * mote.DriftAmpX;
                mote.Rect.anchoredPosition = new Vector2(x, mote.PosY);

                float edgeFade = 1f - Mathf.InverseLerp(280f, 440f, Mathf.Abs(mote.PosY));
                float twinkle = 0.65f + 0.35f * Mathf.Sin(t * 2.1f + mote.Phase);
                Color c = Color.Lerp(activeAccentColor, Color.white, 0.4f);
                c.a = mote.BaseAlpha * edgeFade * twinkle;
                mote.Image.color = c;
            }
        }

        private static bool IsSceneInBuildSettings(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
                return false;

            for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
            {
                string path = SceneUtility.GetScenePathByBuildIndex(i);
                if (string.Equals(System.IO.Path.GetFileNameWithoutExtension(path), sceneName, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        public static List<CutsceneSlideData> CreateDefaultSlides()
        {
            return new List<CutsceneSlideData>
            {
                new CutsceneSlideData
                {
                    chapterTag = "AETHEL-OS // LOG 01 — KERAJAAN DIGITAL",
                    subtitle = "Di balik layar kaca yang tenang, kerajaan digital Aethel-OS pernah berdiri megah dan teratur.",
                    accentColor = new Color(0.24f, 0.88f, 1f, 1f),
                    startScale = 1.02f,
                    endScale = 1.09f,
                    startOffset = new Vector2(0f, -10f),
                    endOffset = new Vector2(0f, 14f),
                    holdAfterRevealSeconds = 3.6f,
                    glitchIntensity = 0f,
                    ambientGlitchInterval = 0f,
                    impactShakeStrength = 0f,
                    impactFlashColor = Color.clear,
                    sfxCue = CutsceneSfxCue.None
                },
                new CutsceneSlideData
                {
                    chapterTag = "AETHEL-OS // PERINGATAN — THE BREACH",
                    subtitle = "Hingga satu klik ceroboh The User pada lampiran mencurigakan—diperparah sandi usang dan pembaruan yang tertunda—membuka celah bagi The Breach.",
                    accentColor = new Color(1f, 0.24f, 0.50f, 1f),
                    startScale = 1.05f,
                    endScale = 1.13f,
                    startOffset = new Vector2(-12f, 6f),
                    endOffset = new Vector2(12f, -10f),
                    holdAfterRevealSeconds = 4.4f,
                    glitchIntensity = 0.85f,
                    ambientGlitchInterval = 2.6f,
                    impactShakeStrength = 14f,
                    impactFlashColor = new Color(0.85f, 0.14f, 0.45f, 0.36f),
                    sfxCue = CutsceneSfxCue.BreachImpact
                },
                new CutsceneSlideData
                {
                    chapterTag = "AETHEL-OS // KORUPSI — BENTENG FIREWALL RUNTUH",
                    subtitle = "Malware menyebar dari dalam, meruntuhkan benteng Firewall, dan mengunci jalur menuju inti sistem di bawah cengkeraman para penjaga korup.",
                    accentColor = new Color(0.72f, 0.32f, 1f, 1f),
                    startScale = 1.09f,
                    endScale = 1.02f,
                    startOffset = new Vector2(-22f, 0f),
                    endOffset = new Vector2(22f, 0f),
                    holdAfterRevealSeconds = 4.2f,
                    glitchIntensity = 0.52f,
                    ambientGlitchInterval = 3.2f,
                    impactShakeStrength = 8f,
                    impactFlashColor = new Color(0.55f, 0.15f, 0.85f, 0.24f),
                    sfxCue = CutsceneSfxCue.CorruptionRumble
                },
                new CutsceneSlideData
                {
                    chapterTag = "SEKTOR BOOTING // PROTOKOL DARURAT AKTIF",
                    subtitle = "Di tengah keheningan Sektor Booting, kesadaranmu menyala kembali—Bit, protokol pemindai heuristik terakhir dengan Cleanse-Needle di tangan.",
                    accentColor = new Color(0.30f, 0.94f, 1f, 1f),
                    startScale = 1.01f,
                    endScale = 1.09f,
                    startOffset = new Vector2(14f, -8f),
                    endOffset = new Vector2(-8f, 10f),
                    holdAfterRevealSeconds = 4.0f,
                    glitchIntensity = 0.18f,
                    ambientGlitchInterval = 0f,
                    impactShakeStrength = 0f,
                    impactFlashColor = new Color(0.24f, 0.88f, 1f, 0.16f),
                    sfxCue = CutsceneSfxCue.BitAwaken
                },
                new CutsceneSlideData
                {
                    chapterTag = "AETHEL CITADEL // MISI PEMULIHAN",
                    subtitle = "Bangkitlah, Bit. Temukan Backup Keys, tumbangkan garis depan The Breach, dan selamatkan Aethel-OS.",
                    accentColor = new Color(0.38f, 0.92f, 1f, 1f),
                    startScale = 1.10f,
                    endScale = 1.01f,
                    startOffset = new Vector2(0f, 14f),
                    endOffset = new Vector2(0f, -8f),
                    holdAfterRevealSeconds = 4.2f,
                    glitchIntensity = 0f,
                    ambientGlitchInterval = 0f,
                    impactShakeStrength = 0f,
                    impactFlashColor = new Color(0.35f, 0.90f, 1f, 0.14f),
                    sfxCue = CutsceneSfxCue.CallToAction
                }
            };
        }
    }
}
