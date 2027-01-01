using System.Collections.Generic;
using KernelKnight.Environment;
using KernelKnight.Player;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.UI;
#endif

namespace KernelKnight.UI
{
    /// <summary>
    /// Persistent Screen Space Overlay Pause, Options, and Controls menu for all gameplay scenes.
    /// Styled directly from AEGIS Main Menu crystalline neon panels & ornate buttons, with Controls
    /// separated cleanly into its own dedicated panel.
    /// </summary>
    public sealed class PauseMenuController : MonoBehaviour
    {
        private const string MainMenuSceneName = "MainMenu";
        private const string SelectProfileSceneName = "SelectProfile";
        private const string OpeningCutsceneSceneName = "OpeningCutscene";
        private const string TutorialIntroSceneName = "TutorialIntro";

        // MainMenu-matched UI artwork in Assets/Resources/UI/
        private const string PausePanelResourcePath = "UI/PausePanelFrame";
        private const string OptionsPanelResourcePath = "UI/OptionsPanelFrame";
        private const string ControlsPanelResourcePath = "UI/ControlsPanelFrame";
        private const string ResumeButtonResourcePath = "UI/PauseResumeButton";
        private const string OptionsButtonResourcePath = "UI/PauseOptionsButton";
        private const string ControlsButtonResourcePath = "UI/PauseControlsButton";
        private const string MainMenuButtonResourcePath = "UI/PauseMainMenuButton";
        private const string BackButtonResourcePath = "UI/PauseBackButton";
        private const string FallbackButtonFramePath = "UI/PauseButtonFrame";
        private const string DefaultTmpFontResourcePath = "Fonts & Materials/LiberationSans SDF";

        private const float FadeDuration = 0.14f;
        private const float JoystickNavCooldown = 0.20f;
        private const float JoystickDeadzone = 0.35f;
        private const float SliderStep = 0.05f;

        // Exact AEGIS MainMenu crystal blue / electric cyan / violet palette tokens
        private static readonly Color BackdropColor = new Color(0.015f, 0.025f, 0.090f, 0.76f);
        private static readonly Color FallbackPanelBg = new Color(0.045f, 0.125f, 0.420f, 0.96f);
        private static readonly Color InnerRowBg = new Color(0.032f, 0.082f, 0.275f, 0.86f);
        private static readonly Color AccentCyan = new Color(0.24f, 0.88f, 1f, 1f);
        private static readonly Color AccentCyanDim = new Color(0.24f, 0.88f, 1f, 0.40f);
        private static readonly Color AccentMagenta = new Color(0.78f, 0.32f, 1f, 1f);
        private static readonly Color TextPrimary = new Color(0.88f, 0.96f, 1f, 1f);
        private static readonly Color TextSecondary = new Color(0.62f, 0.80f, 0.96f, 1f);
        private static readonly Color TrackDark = new Color(0.020f, 0.050f, 0.175f, 0.96f);
        private static readonly Color KeyBadgeBg = new Color(0.065f, 0.145f, 0.390f, 0.92f);
        private static readonly Color TabActiveBg = new Color(0.11f, 0.36f, 0.72f, 0.95f);
        private static readonly Color TabInactiveBg = new Color(0.035f, 0.085f, 0.270f, 0.85f);

        private enum MenuView
        {
            None,
            Pause,
            Options,
            Controls
        }

        public static PauseMenuController Instance { get; private set; }
        public static bool IsPauseMenuOpen { get; private set; }
        public static bool IsPaused => IsPauseMenuOpen || InventoryMenuController.IsOpen;
        public static bool WasUnpausedThisFrame => Time.frameCount == unpausedFrameCount || InventoryMenuController.WasClosedThisFrame;

        private static int unpausedFrameCount = -1;

        private Canvas rootCanvas;
        private CanvasGroup overlayGroup;
        private GameObject overlayRoot;
        private GameObject pauseCard;
        private GameObject optionsCard;
        private GameObject controlsCard;
        private GameObject quickPauseButtonObject;

        private TMP_FontAsset uiFont;
        private Sprite pausePanelSprite;
        private Sprite optionsPanelSprite;
        private Sprite controlsPanelSprite;
        private Sprite resumeButtonSprite;
        private Sprite optionsButtonSprite;
        private Sprite controlsButtonSprite;
        private Sprite mainMenuButtonSprite;
        private Sprite backButtonSprite;
        private Sprite fallbackButtonSprite;
        private Sprite whiteSquareSprite;
        private Texture2D whiteTexture;

        // Pause view controls
        private TMP_Text pauseLocationText;
        private UnityEngine.UI.Button resumeButton;
        private UnityEngine.UI.Button optionsButton;
        private UnityEngine.UI.Button controlsButton;
        private UnityEngine.UI.Button mainMenuButton;

        // Options view controls (Audio & Display only)
        private UnityEngine.UI.Slider musicSlider;
        private UnityEngine.UI.Slider sfxSlider;
        private UnityEngine.UI.Toggle fullscreenToggle;
        private UnityEngine.UI.Button optionsBackButton;
        private TMP_Text musicValueText;
        private TMP_Text sfxValueText;
        private TMP_Text fullscreenValueText;

        // Controls view controls (Dedicated Keyboard / Gamepad panel)
        private UnityEngine.UI.Button keyboardTabButton;
        private UnityEngine.UI.Button gamepadTabButton;
        private UnityEngine.UI.Image keyboardTabBg;
        private UnityEngine.UI.Image gamepadTabBg;
        private TMP_Text keyboardTabLabel;
        private TMP_Text gamepadTabLabel;
        private GameObject keyboardRowsContainer;
        private GameObject gamepadRowsContainer;
        private UnityEngine.UI.Button controlsBackButton;
        private bool showingGamepadControls;

        private MenuView currentView = MenuView.None;
        private bool isGameplayScene;
        private bool isTutorialIntroScene;
        private float targetOverlayAlpha;
        private float nextNavTime;
        private float lastSfxPreviewTime = -10f;
        private GameObject lastSelectedObject;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            Instance = null;
            IsPauseMenuOpen = false;
            unpausedFrameCount = -1;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void BootstrapOnLoad()
        {
            EnsureInstance();
        }

        public static PauseMenuController EnsureInstance()
        {
            if (Instance != null)
                return Instance;

            GameObject go = new GameObject("PauseMenuManager");
            Instance = go.AddComponent<PauseMenuController>();
            DontDestroyOnLoad(go);
            return Instance;
        }

        public static void TogglePauseFromOutside()
        {
            EnsureInstance().HandlePauseToggleInput();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            LoadResources();
            BuildUiHierarchy();

            SceneManager.sceneLoaded += HandleSceneLoaded;
            RefreshForScene(SceneManager.GetActiveScene().name);
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;

            if (IsPauseMenuOpen)
            {
                IsPauseMenuOpen = false;
                if (!InventoryMenuController.IsOpen)
                    Time.timeScale = 1f;
            }

            if (whiteSquareSprite != null)
                Destroy(whiteSquareSprite);
            if (whiteTexture != null)
                Destroy(whiteTexture);

            if (Instance == this)
                Instance = null;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            RefreshForScene(scene.name);
        }

        private void RefreshForScene(string sceneName)
        {
            ForceResumeImmediate(recordUnpauseFrame: false);

            isGameplayScene = !string.IsNullOrWhiteSpace(sceneName) &&
                              !string.Equals(sceneName, MainMenuSceneName, System.StringComparison.OrdinalIgnoreCase) &&
                              !string.Equals(sceneName, SelectProfileSceneName, System.StringComparison.OrdinalIgnoreCase) &&
                              !string.Equals(sceneName, OpeningCutsceneSceneName, System.StringComparison.OrdinalIgnoreCase);

            isTutorialIntroScene = string.Equals(sceneName, TutorialIntroSceneName, System.StringComparison.OrdinalIgnoreCase);
            if (quickPauseButtonObject != null)
                quickPauseButtonObject.SetActive(isGameplayScene && !isTutorialIntroScene);

            if (isGameplayScene)
            {
                EnsureSceneEventSystem();
                UpdateLocationLabel(sceneName);
            }
        }

        private void UpdateLocationLabel(string sceneName)
        {
            if (pauseLocationText == null)
                return;

            string loc = ProfileSaveSystem.GetLocationForScene(sceneName);
            pauseLocationText.text = string.IsNullOrWhiteSpace(loc) ? "AEGIS CITADEL" : loc.ToUpperInvariant();
        }

        private void Update()
        {
            if (!isGameplayScene)
                return;

            // When Inventory or Checkpoint Upgrade modal is open, let it own Esc and hide corner Pause button
            if (InventoryMenuController.IsOpen)
            {
                if (quickPauseButtonObject != null && quickPauseButtonObject.activeSelf)
                    quickPauseButtonObject.SetActive(false);
                return;
            }
            else if (!IsPauseMenuOpen && !isTutorialIntroScene && quickPauseButtonObject != null && !quickPauseButtonObject.activeSelf)
            {
                quickPauseButtonObject.SetActive(true);
            }

            if (overlayGroup != null && overlayRoot != null && overlayRoot.activeSelf)
            {
                float step = (FadeDuration > 0f) ? (Time.unscaledDeltaTime / FadeDuration) : 1f;
                overlayGroup.alpha = Mathf.MoveTowards(overlayGroup.alpha, targetOverlayAlpha, step);
            }

            if (SceneTransitionManager.IsTransitioning)
                return;

            bool pauseTogglePressed = false;
            bool cancelPressed = false;
            bool joySubmitPressed = false;
            bool anyNavDeviceActive = false;
            Vector2 joyDir = Vector2.zero;

            ReadMenuInput(
                ref pauseTogglePressed,
                ref cancelPressed,
                ref joySubmitPressed,
                ref anyNavDeviceActive,
                ref joyDir);

            if (pauseTogglePressed)
            {
                HandlePauseToggleInput();
                return;
            }

            if (!IsPauseMenuOpen)
                return;

            if (cancelPressed)
            {
                if (currentView == MenuView.Options || currentView == MenuView.Controls)
                    ShowPauseView();
                else
                    ResumeGame();
                return;
            }

            UpdateControllerAndKeyboardNavigation(anyNavDeviceActive, joySubmitPressed, joyDir);
        }

        private void HandlePauseToggleInput()
        {
            if (!isGameplayScene || SceneTransitionManager.IsTransitioning || InventoryMenuController.IsOpen)
                return;

            if (!IsPauseMenuOpen)
            {
                PlayerHealthController health = FindPlayerHealth();
                if (health != null && health.IsDead)
                    return;

                PauseGame();
                return;
            }

            if (currentView == MenuView.Options || currentView == MenuView.Controls)
                ShowPauseView();
            else
                ResumeGame();
        }

        public void PauseGame()
        {
            if (IsPauseMenuOpen || InventoryMenuController.IsOpen || !isGameplayScene)
                return;

            MinimapController.CloseIfOpen();
            EnsureSceneEventSystem();
            AudioManager.EnsureInstanceAndLoadClips();

            GameObject player = GameObject.FindWithTag("Player");
            if (player != null)
            {
                player.GetComponent<PlayerCombatController>()?.ResetHitStop();
                player.GetComponent<PlayerHealthController>()?.CancelHealing();
            }

            AudioManager.Instance?.StopLoopSfx();
            AudioManager.Instance?.PlayButtonClick();

            IsPauseMenuOpen = true;
            Time.timeScale = 0f;

            UpdateLocationLabel(SceneManager.GetActiveScene().name);
            SyncOptionsControlsFromPrefs();

            if (quickPauseButtonObject != null)
                quickPauseButtonObject.SetActive(false);

            if (overlayRoot != null)
                overlayRoot.SetActive(true);
            if (overlayGroup != null)
            {
                overlayGroup.alpha = 0f;
                overlayGroup.interactable = true;
                overlayGroup.blocksRaycasts = true;
            }
            targetOverlayAlpha = 1f;

            ShowPauseView(playClick: false);
        }

        public void ResumeGame()
        {
            if (!IsPauseMenuOpen)
                return;

            PlayerPrefs.Save();
            AudioManager.Instance?.PlayButtonClick();
            ForceResumeImmediate(recordUnpauseFrame: true);

            bool isTutorialIntro = string.Equals(SceneManager.GetActiveScene().name, TutorialIntroSceneName, System.StringComparison.OrdinalIgnoreCase);
            if (quickPauseButtonObject != null)
                quickPauseButtonObject.SetActive(isGameplayScene && !isTutorialIntro);
        }

        private void ForceResumeImmediate(bool recordUnpauseFrame)
        {
            bool wasPaused = IsPauseMenuOpen;
            IsPauseMenuOpen = false;
            currentView = MenuView.None;
            targetOverlayAlpha = 0f;

            if (wasPaused)
            {
                if (!InventoryMenuController.IsOpen)
                    Time.timeScale = 1f;
                if (recordUnpauseFrame)
                    unpausedFrameCount = Time.frameCount;
            }

            if (overlayRoot != null) overlayRoot.SetActive(false);
            if (pauseCard != null) pauseCard.SetActive(false);
            if (optionsCard != null) optionsCard.SetActive(false);
            if (controlsCard != null) controlsCard.SetActive(false);

            if (EventSystem.current != null &&
                EventSystem.current.currentSelectedGameObject != null &&
                rootCanvas != null &&
                EventSystem.current.currentSelectedGameObject.transform.IsChildOf(rootCanvas.transform))
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }

        public void ShowPauseView() => ShowPauseView(playClick: true);

        private void ShowPauseView(bool playClick)
        {
            if (playClick)
            {
                PlayerPrefs.Save();
                AudioManager.Instance?.PlayButtonClick();
            }

            currentView = MenuView.Pause;
            if (pauseCard != null) pauseCard.SetActive(true);
            if (optionsCard != null) optionsCard.SetActive(false);
            if (controlsCard != null) controlsCard.SetActive(false);

            SelectControl(resumeButton);
        }

        public void ShowOptionsView()
        {
            AudioManager.Instance?.PlayButtonClick();
            SyncOptionsControlsFromPrefs();

            currentView = MenuView.Options;
            if (pauseCard != null) pauseCard.SetActive(false);
            if (optionsCard != null) optionsCard.SetActive(true);
            if (controlsCard != null) controlsCard.SetActive(false);

            SelectControl(musicSlider);
        }

        public void ShowControlsView()
        {
            AudioManager.Instance?.PlayButtonClick();

            currentView = MenuView.Controls;
            if (pauseCard != null) pauseCard.SetActive(false);
            if (optionsCard != null) optionsCard.SetActive(false);
            if (controlsCard != null) controlsCard.SetActive(true);

            // Auto-open the tab matching whichever device the player used last
            PlayerInputHandler input = FindPlayerInput();
            bool preferGamepad = input != null && input.CurrentDevice == PlayerInputHandler.ActiveDeviceType.Gamepad;
            SetControlsTab(preferGamepad, playClick: false);

            SelectControl(controlsBackButton);
        }

        private void SetControlsTab(bool showGamepad, bool playClick)
        {
            if (playClick && showingGamepadControls != showGamepad)
                AudioManager.Instance?.PlayButtonClick();

            showingGamepadControls = showGamepad;

            if (keyboardRowsContainer != null) keyboardRowsContainer.SetActive(!showGamepad);
            if (gamepadRowsContainer != null) gamepadRowsContainer.SetActive(showGamepad);

            if (keyboardTabBg != null) keyboardTabBg.color = !showGamepad ? TabActiveBg : TabInactiveBg;
            if (gamepadTabBg != null) gamepadTabBg.color = showGamepad ? TabActiveBg : TabInactiveBg;
            if (keyboardTabLabel != null) keyboardTabLabel.color = !showGamepad ? TextPrimary : TextSecondary;
            if (gamepadTabLabel != null) gamepadTabLabel.color = showGamepad ? TextPrimary : TextSecondary;
        }

        public void ReturnToMainMenu()
        {
            AudioManager.Instance?.PlayButtonClick();
            PlayerPrefs.Save();

            PlayerHealthController health = FindPlayerHealth();
            if (health != null && !health.IsDead)
            {
                health.SaveProgress();
            }

            ForceResumeImmediate(recordUnpauseFrame: true);
            Time.timeScale = 1f;

            if (IsSceneInBuildSettings(MainMenuSceneName))
            {
                SceneManager.LoadScene(MainMenuSceneName);
            }
            else
            {
                Debug.LogError("[PauseMenuController] Scene 'MainMenu' tidak ditemukan di Build Settings.", this);
            }
        }

        private void SyncOptionsControlsFromPrefs()
        {
            float musicVol = PlayerPrefs.GetFloat(OptionsController.MusicVolumeKey, 1f);
            float sfxVol = PlayerPrefs.GetFloat(OptionsController.SoundVolumeKey, 1f);
            bool isFullscreen = PlayerPrefs.GetInt(OptionsController.FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;

            if (musicSlider != null)
                musicSlider.SetValueWithoutNotify(Mathf.Clamp01(musicVol));
            if (sfxSlider != null)
                sfxSlider.SetValueWithoutNotify(Mathf.Clamp01(sfxVol));
            if (fullscreenToggle != null)
                fullscreenToggle.SetIsOnWithoutNotify(isFullscreen);

            UpdateMusicLabel(musicVol);
            UpdateSfxLabel(sfxVol);
            UpdateFullscreenLabel(isFullscreen);
        }

        private void OnMusicVolumeChanged(float value)
        {
            float clamped = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(OptionsController.MusicVolumeKey, clamped);
            AudioManager.Instance?.SetMusicVolume(clamped);
            UpdateMusicLabel(clamped);
        }

        private void OnSfxVolumeChanged(float value)
        {
            float clamped = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(OptionsController.SoundVolumeKey, clamped);
            AudioManager.Instance?.SetSFXVolume(clamped);
            UpdateSfxLabel(clamped);

            if (Time.unscaledTime - lastSfxPreviewTime >= 0.14f)
            {
                lastSfxPreviewTime = Time.unscaledTime;
                AudioManager.Instance?.PlayButtonClick();
            }
        }

        private void OnFullscreenChanged(bool isFullscreen)
        {
            Screen.fullScreen = isFullscreen;
            PlayerPrefs.SetInt(OptionsController.FullscreenKey, isFullscreen ? 1 : 0);
            PlayerPrefs.Save();
            AudioManager.Instance?.PlayButtonClick();
            UpdateFullscreenLabel(isFullscreen);
        }

        private void UpdateMusicLabel(float value)
        {
            if (musicValueText != null)
                musicValueText.text = $"{Mathf.RoundToInt(Mathf.Clamp01(value) * 100f)}%";
        }

        private void UpdateSfxLabel(float value)
        {
            if (sfxValueText != null)
                sfxValueText.text = $"{Mathf.RoundToInt(Mathf.Clamp01(value) * 100f)}%";
        }

        private void UpdateFullscreenLabel(bool isFullscreen)
        {
            if (fullscreenValueText != null)
            {
                fullscreenValueText.text = isFullscreen ? "ON" : "OFF";
                fullscreenValueText.color = isFullscreen ? AccentCyan : TextSecondary;
            }
        }

        private void ReadMenuInput(
            ref bool pauseTogglePressed,
            ref bool cancelPressed,
            ref bool joySubmitPressed,
            ref bool anyNavDeviceActive,
            ref Vector2 joyDir)
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.escapeKey.wasPressedThisFrame)
                    pauseTogglePressed = true;

                if (IsPaused &&
                    (kb.upArrowKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame ||
                     kb.leftArrowKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame ||
                     kb.wKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame ||
                     kb.aKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame ||
                     kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
                {
                    anyNavDeviceActive = true;
                }
            }

            PlayerHealthController health = !IsPaused ? FindPlayerHealth() : null;
            bool playerDead = health != null && health.IsDead;

            for (int i = 0; i < Gamepad.all.Count; i++)
            {
                Gamepad pad = Gamepad.all[i];
                if (pad == null || !pad.added) continue;

                if (!playerDead && pad.startButton.wasPressedThisFrame)
                {
                    pauseTogglePressed = true;
                    anyNavDeviceActive = true;
                }

                if (!IsPaused) continue;

                if (pad.buttonEast.wasPressedThisFrame)
                {
                    cancelPressed = true;
                    anyNavDeviceActive = true;
                }

                if (pad.leftStick.ReadValue().sqrMagnitude > JoystickDeadzone * JoystickDeadzone ||
                    pad.dpad.ReadValue().sqrMagnitude > 0.01f ||
                    pad.buttonSouth.wasPressedThisFrame)
                {
                    anyNavDeviceActive = true;
                }
            }

            for (int i = 0; i < Joystick.all.Count; i++)
            {
                Joystick joy = Joystick.all[i];
                if (joy == null || !joy.added || joy is Gamepad) continue;

                List<ButtonControl> btns = PlayerInputHandler.GetDeviceButtons(joy);
                if (PlayerInputHandler.IsBtnDown(btns, 8) || (!playerDead && PlayerInputHandler.IsBtnDown(btns, 9)))
                {
                    pauseTogglePressed = true;
                    anyNavDeviceActive = true;
                }

                if (!IsPaused) continue;

                if (PlayerInputHandler.IsBtnDown(btns, 1))
                {
                    cancelPressed = true;
                    anyNavDeviceActive = true;
                }

                bool triggerDown = btns.Count < 4 && joy.trigger != null && joy.trigger.wasPressedThisFrame;
                if (PlayerInputHandler.IsBtnDown(btns, 2) || triggerDown)
                {
                    joySubmitPressed = true;
                    anyNavDeviceActive = true;
                }

                Vector2 dir = PlayerInputHandler.ReadJoystickDirection(joy, JoystickDeadzone);
                if (dir.sqrMagnitude > joyDir.sqrMagnitude)
                {
                    joyDir = dir;
                    anyNavDeviceActive = true;
                }
            }

            if (Gamepad.all.Count == 0 && Joystick.all.Count == 0)
            {
                var devices = InputSystem.devices;
                for (int i = 0; i < devices.Count; i++)
                {
                    InputDevice dev = devices[i];
                    if (!PlayerInputHandler.IsFallbackHidController(dev)) continue;

                    List<ButtonControl> btns = PlayerInputHandler.GetDeviceButtons(dev);
                    if (PlayerInputHandler.IsBtnDown(btns, 8) || (!playerDead && PlayerInputHandler.IsBtnDown(btns, 9)))
                    {
                        pauseTogglePressed = true;
                        anyNavDeviceActive = true;
                    }

                    if (!IsPaused) continue;

                    if (PlayerInputHandler.IsBtnDown(btns, 1))
                    {
                        cancelPressed = true;
                        anyNavDeviceActive = true;
                    }

                    if (PlayerInputHandler.IsBtnDown(btns, 2))
                    {
                        joySubmitPressed = true;
                        anyNavDeviceActive = true;
                    }

                    if (PlayerInputHandler.TryReadFallbackHidDirection(dev, JoystickDeadzone, out Vector2 hidDir) &&
                        hidDir.sqrMagnitude > joyDir.sqrMagnitude)
                    {
                        joyDir = hidDir;
                        anyNavDeviceActive = true;
                    }
                }
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Escape))
                pauseTogglePressed = true;
#endif
        }

        private void UpdateControllerAndKeyboardNavigation(bool anyNavDeviceActive, bool joySubmitPressed, Vector2 joyDir)
        {
            if (EventSystem.current == null)
                return;

            GameObject currentGo = EventSystem.current.currentSelectedGameObject;
            if (currentGo != lastSelectedObject)
            {
                nextNavTime = Time.unscaledTime + 0.10f;
                lastSelectedObject = currentGo;
            }

            UnityEngine.UI.Selectable current = currentGo != null ? currentGo.GetComponent<UnityEngine.UI.Selectable>() : null;
            bool validSelection = current != null && current.gameObject.activeInHierarchy && current.interactable && IsInActiveView(current);

            if (anyNavDeviceActive && !validSelection)
            {
                SelectControl(GetDefaultControlForActiveView());
                return;
            }

            if (joySubmitPressed && validSelection)
            {
                ExecuteEvents.Execute(current.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
                return;
            }

            if (joyDir.magnitude > 0.45f && Time.unscaledTime >= nextNavTime)
            {
                nextNavTime = Time.unscaledTime + JoystickNavCooldown;
                bool horizontal = Mathf.Abs(joyDir.x) >= Mathf.Abs(joyDir.y);

                if (horizontal && current is UnityEngine.UI.Slider slider)
                {
                    float delta = Mathf.Sign(joyDir.x) * SliderStep;
                    slider.value = Mathf.Clamp(slider.value + delta, slider.minValue, slider.maxValue);
                    return;
                }

                List<UnityEngine.UI.Selectable> list = GetActiveViewSelectables();
                if (list.Count == 0)
                    return;

                int idx = current != null ? list.IndexOf(current) : -1;
                int step = horizontal ? (joyDir.x > 0f ? 1 : -1) : (joyDir.y < 0f ? 1 : -1);
                int nextIdx = idx < 0 ? 0 : (idx + step + list.Count) % list.Count;
                SelectControl(list[nextIdx]);
            }
        }

        private UnityEngine.UI.Selectable GetDefaultControlForActiveView()
        {
            switch (currentView)
            {
                case MenuView.Options: return musicSlider;
                case MenuView.Controls: return controlsBackButton;
                default: return resumeButton;
            }
        }

        private bool IsInActiveView(UnityEngine.UI.Selectable sel)
        {
            if (sel == null) return false;
            GameObject activeCard = currentView == MenuView.Options
                ? optionsCard
                : (currentView == MenuView.Controls ? controlsCard : pauseCard);
            return activeCard != null && sel.transform.IsChildOf(activeCard.transform);
        }

        private List<UnityEngine.UI.Selectable> GetActiveViewSelectables()
        {
            var result = new List<UnityEngine.UI.Selectable>(6);
            if (currentView == MenuView.Pause)
            {
                if (resumeButton != null) result.Add(resumeButton);
                if (optionsButton != null) result.Add(optionsButton);
                if (controlsButton != null) result.Add(controlsButton);
                if (mainMenuButton != null) result.Add(mainMenuButton);
            }
            else if (currentView == MenuView.Options)
            {
                if (musicSlider != null) result.Add(musicSlider);
                if (sfxSlider != null) result.Add(sfxSlider);
                if (fullscreenToggle != null) result.Add(fullscreenToggle);
                if (optionsBackButton != null) result.Add(optionsBackButton);
            }
            else if (currentView == MenuView.Controls)
            {
                if (keyboardTabButton != null) result.Add(keyboardTabButton);
                if (gamepadTabButton != null) result.Add(gamepadTabButton);
                if (controlsBackButton != null) result.Add(controlsBackButton);
            }
            return result;
        }

        private void SelectControl(UnityEngine.UI.Selectable target)
        {
            if (EventSystem.current == null || target == null || !target.gameObject.activeInHierarchy)
                return;

            EventSystem.current.SetSelectedGameObject(target.gameObject);
            lastSelectedObject = target.gameObject;
        }

        private static void EnsureSceneEventSystem()
        {
            if (EventSystem.current != null)
                return;

            EventSystem existing = FindAnyObjectByType<EventSystem>();
            if (existing != null)
                return;

#if ENABLE_INPUT_SYSTEM
            GameObject esGo = new GameObject("GameplayEventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            esGo.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
#else
            new GameObject("GameplayEventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
#endif
        }

        private static PlayerHealthController FindPlayerHealth()
        {
            GameObject player = GameObject.FindWithTag("Player");
            return player != null ? player.GetComponent<PlayerHealthController>() : null;
        }

        private static PlayerInputHandler FindPlayerInput()
        {
            GameObject player = GameObject.FindWithTag("Player");
            return player != null ? player.GetComponent<PlayerInputHandler>() : null;
        }

        private static bool IsSceneInBuildSettings(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
                return false;

            for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
            {
                string path = SceneUtility.GetScenePathByBuildIndex(i);
                if (string.Equals(System.IO.Path.GetFileNameWithoutExtension(path), sceneName, System.StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private void LoadResources()
        {
            uiFont = Resources.Load<TMP_FontAsset>(DefaultTmpFontResourcePath);
            if (uiFont == null && TMP_Settings.defaultFontAsset != null)
                uiFont = TMP_Settings.defaultFontAsset;

            pausePanelSprite = Resources.Load<Sprite>(PausePanelResourcePath);
            optionsPanelSprite = Resources.Load<Sprite>(OptionsPanelResourcePath);
            controlsPanelSprite = Resources.Load<Sprite>(ControlsPanelResourcePath);
            resumeButtonSprite = Resources.Load<Sprite>(ResumeButtonResourcePath);
            optionsButtonSprite = Resources.Load<Sprite>(OptionsButtonResourcePath);
            controlsButtonSprite = Resources.Load<Sprite>(ControlsButtonResourcePath);
            mainMenuButtonSprite = Resources.Load<Sprite>(MainMenuButtonResourcePath);
            backButtonSprite = Resources.Load<Sprite>(BackButtonResourcePath);
            fallbackButtonSprite = Resources.Load<Sprite>(FallbackButtonFramePath);

            whiteTexture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            whiteTexture.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            whiteTexture.Apply();
            whiteSquareSprite = Sprite.Create(whiteTexture, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 100f);
        }

        #region UI Hierarchy Builder (MainMenu Crystalline Style @ 1920x1080)

        private void BuildUiHierarchy()
        {
            GameObject canvasGo = new GameObject(
                "PauseMenuCanvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(UnityEngine.UI.CanvasScaler),
                typeof(UnityEngine.UI.GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);

            rootCanvas = canvasGo.GetComponent<Canvas>();
            rootCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            rootCanvas.sortingOrder = 100;

            UnityEngine.UI.CanvasScaler scaler = canvasGo.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            BuildQuickPauseCornerButton(canvasGo.transform);

            overlayRoot = new GameObject("PauseOverlayRoot", typeof(RectTransform), typeof(CanvasGroup));
            overlayRoot.transform.SetParent(canvasGo.transform, false);
            StretchFull(overlayRoot.GetComponent<RectTransform>());
            overlayGroup = overlayRoot.GetComponent<CanvasGroup>();
            overlayGroup.alpha = 0f;

            UnityEngine.UI.Image backdrop = CreatePanelImage("DimBackdrop", overlayRoot.transform, BackdropColor, raycastTarget: true);
            StretchFull(backdrop.rectTransform);

            BuildPauseCard(overlayRoot.transform);
            BuildOptionsCard(overlayRoot.transform);
            BuildControlsCard(overlayRoot.transform);

            overlayRoot.SetActive(false);
        }

        private void BuildQuickPauseCornerButton(Transform canvasParent)
        {
            quickPauseButtonObject = new GameObject(
                "QuickPauseButton",
                typeof(RectTransform),
                typeof(UnityEngine.UI.Image),
                typeof(UnityEngine.UI.Button),
                typeof(UnityEngine.UI.Outline));
            quickPauseButtonObject.transform.SetParent(canvasParent, false);

            RectTransform rect = quickPauseButtonObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-28f, -24f);
            rect.sizeDelta = new Vector2(54f, 54f);

            UnityEngine.UI.Image bg = quickPauseButtonObject.GetComponent<UnityEngine.UI.Image>();
            bg.sprite = whiteSquareSprite;
            bg.color = new Color(0.035f, 0.085f, 0.28f, 0.72f);
            bg.raycastTarget = true;

            UnityEngine.UI.Outline border = quickPauseButtonObject.GetComponent<UnityEngine.UI.Outline>();
            border.effectColor = new Color(0.24f, 0.88f, 1f, 0.65f);
            border.effectDistance = new Vector2(1.8f, -1.8f);

            UnityEngine.UI.Image barL = CreatePanelImage("PauseBarLeft", quickPauseButtonObject.transform, TextPrimary, raycastTarget: false);
            SetCenterRect(barL.rectTransform, new Vector2(-7f, 0f), new Vector2(6f, 22f));
            UnityEngine.UI.Image barR = CreatePanelImage("PauseBarRight", quickPauseButtonObject.transform, TextPrimary, raycastTarget: false);
            SetCenterRect(barR.rectTransform, new Vector2(7f, 0f), new Vector2(6f, 22f));

            UnityEngine.UI.Button quickBtn = quickPauseButtonObject.GetComponent<UnityEngine.UI.Button>();
            quickBtn.targetGraphic = bg;
            quickBtn.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            quickBtn.colors = CreateIconButtonColors();
            quickBtn.onClick.AddListener(HandlePauseToggleInput);

            quickPauseButtonObject.SetActive(false);
        }

        private void BuildPauseCard(Transform parent)
        {
            // Exact 2:3 crystalline MainMenu Options panel proportion (620 x 930)
            pauseCard = CreateMainMenuCrystalFrame("PauseCard", parent, pausePanelSprite, "PAUSED", new Vector2(620f, 930f));

            pauseLocationText = CreateText("LocationSubtitle", pauseCard.transform, "AETHEL CITADEL", 18f, FontStyles.Bold, AccentCyan,
                TextAlignmentOptions.Center, new Vector2(0f, 250f), new Vector2(460f, 28f), characterSpacing: 4f);

            UnityEngine.UI.Image divider = CreatePanelImage("HeaderDivider", pauseCard.transform, AccentCyanDim, raycastTarget: false);
            SetCenterRect(divider.rectTransform, new Vector2(0f, 222f), new Vector2(360f, 2f));

            // 4 MainMenu-style ornate 3:1 buttons cleanly spaced inside the royal-blue frame
            resumeButton = CreateMainMenuButton("ResumeButton", pauseCard.transform, resumeButtonSprite, "RESUME", new Vector2(0f, 138f), new Vector2(384f, 128f));
            optionsButton = CreateMainMenuButton("OptionsButton", pauseCard.transform, optionsButtonSprite, "OPTIONS", new Vector2(0f, 16f), new Vector2(384f, 128f));
            controlsButton = CreateMainMenuButton("ControlsButton", pauseCard.transform, controlsButtonSprite, "CONTROLS", new Vector2(0f, -106f), new Vector2(384f, 128f));
            mainMenuButton = CreateMainMenuButton("MainMenuButton", pauseCard.transform, mainMenuButtonSprite, "MAIN MENU", new Vector2(0f, -228f), new Vector2(384f, 128f));

            resumeButton.onClick.AddListener(ResumeGame);
            optionsButton.onClick.AddListener(ShowOptionsView);
            controlsButton.onClick.AddListener(ShowControlsView);
            mainMenuButton.onClick.AddListener(ReturnToMainMenu);

            WireVerticalNavigation(resumeButton, optionsButton, controlsButton, mainMenuButton);

            CreateText("FooterHint", pauseCard.transform, "ESC Resume   •   Arrows / Stick Navigate",
                15f, FontStyles.Normal, TextSecondary, TextAlignmentOptions.Center, new Vector2(0f, -318f), new Vector2(460f, 26f));

            pauseCard.SetActive(false);
        }

        private void BuildOptionsCard(Transform parent)
        {
            // Exact MainMenu Options frame (Futuristic Neon Options Panel.png) — Audio & Display only!
            optionsCard = CreateMainMenuCrystalFrame("OptionsCard", parent, optionsPanelSprite, "OPTIONS", new Vector2(620f, 930f));

            // AUDIO section
            CreateText("AudioHeading", optionsCard.transform, "AUDIO", 28f, FontStyles.Bold, TextPrimary,
                TextAlignmentOptions.Center, new Vector2(0f, 232f), new Vector2(420f, 36f), characterSpacing: 5f);
            UnityEngine.UI.Image audioLine = CreatePanelImage("AudioLine", optionsCard.transform, AccentCyanDim, raycastTarget: false);
            SetCenterRect(audioLine.rectTransform, new Vector2(0f, 204f), new Vector2(390f, 2f));

            musicSlider = CreateSliderRow(optionsCard.transform, "Music", "MUSIC", 150f, 410f, out musicValueText);
            sfxSlider = CreateSliderRow(optionsCard.transform, "Sfx", "SOUND EFFECTS", 48f, 410f, out sfxValueText);

            musicSlider.onValueChanged.AddListener(OnMusicVolumeChanged);
            sfxSlider.onValueChanged.AddListener(OnSfxVolumeChanged);

            // DISPLAY section
            CreateText("DisplayHeading", optionsCard.transform, "DISPLAY", 28f, FontStyles.Bold, TextPrimary,
                TextAlignmentOptions.Center, new Vector2(0f, -44f), new Vector2(420f, 36f), characterSpacing: 5f);
            UnityEngine.UI.Image displayLine = CreatePanelImage("DisplayLine", optionsCard.transform, AccentCyanDim, raycastTarget: false);
            SetCenterRect(displayLine.rectTransform, new Vector2(0f, -72f), new Vector2(390f, 2f));

            fullscreenToggle = CreateToggleRow(optionsCard.transform, "Fullscreen", "FULLSCREEN", -124f, 410f, out fullscreenValueText);
            fullscreenToggle.onValueChanged.AddListener(OnFullscreenChanged);

            // MainMenu ornate Back button (exact 3:1 aspect -> 288x96)
            optionsBackButton = CreateMainMenuButton("OptionsBackButton", optionsCard.transform, backButtonSprite, "BACK", new Vector2(0f, -264f), new Vector2(288f, 96f));
            optionsBackButton.onClick.AddListener(ShowPauseView);

            WireVerticalNavigation(musicSlider, sfxSlider, fullscreenToggle, optionsBackButton);

            optionsCard.SetActive(false);
        }

        private void BuildControlsCard(Transform parent)
        {
            // Dedicated separate CONTROLS panel with identical MainMenu crystalline frame!
            controlsCard = CreateMainMenuCrystalFrame("ControlsCard", parent, controlsPanelSprite, "CONTROLS", new Vector2(620f, 930f));

            // Clean Keyboard / Gamepad selector tabs at top of interior
            keyboardTabButton = CreateTabButton("KeyboardTabButton", controlsCard.transform, "KEYBOARD", new Vector2(-106f, 232f), new Vector2(198f, 42f), out keyboardTabBg, out keyboardTabLabel);
            gamepadTabButton = CreateTabButton("GamepadTabButton", controlsCard.transform, "GAMEPAD", new Vector2(106f, 232f), new Vector2(198f, 42f), out gamepadTabBg, out gamepadTabLabel);

            keyboardTabButton.onClick.AddListener(() => SetControlsTab(false, playClick: true));
            gamepadTabButton.onClick.AddListener(() => SetControlsTab(true, playClick: true));

            UnityEngine.UI.Image tabDivider = CreatePanelImage("ControlsDivider", controlsCard.transform, AccentCyanDim, raycastTarget: false);
            SetCenterRect(tabDivider.rectTransform, new Vector2(0f, 198f), new Vector2(416f, 2f));

            // Keyboard rows container
            keyboardRowsContainer = new GameObject("KeyboardBindings", typeof(RectTransform));
            keyboardRowsContainer.transform.SetParent(controlsCard.transform, false);
            StretchFull(keyboardRowsContainer.GetComponent<RectTransform>());

            (string action, string keys)[] kbBindings =
            {
                ("MOVE", "W / A / S / D  or  Arrows"),
                ("JUMP", "Space"),
                ("ATTACK / POGO", "J / X / Z  or  Click"),
                ("DASH", "Shift"),
                ("PARRY", "F"),
                ("HEAL (HOLD)", "E / Q"),
                ("SUPER JUMP", "C  or  Down + Space"),
                ("PAUSE / INV / MAP", "Esc  /  I  /  Tab")
            };
            BuildControlRows(keyboardRowsContainer.transform, kbBindings, startY: 162f, rowStep: 46f);

            // Gamepad rows container
            gamepadRowsContainer = new GameObject("GamepadBindings", typeof(RectTransform));
            gamepadRowsContainer.transform.SetParent(controlsCard.transform, false);
            StretchFull(gamepadRowsContainer.GetComponent<RectTransform>());

            (string action, string keys)[] padBindings =
            {
                ("MOVE", "Left Stick  or  D-Pad"),
                ("JUMP", "A  /  Cross"),
                ("ATTACK / POGO", "X  /  Square"),
                ("DASH", "B  /  Circle"),
                ("PARRY", "LB  /  L1"),
                ("HEAL (HOLD)", "RB  /  R1"),
                ("SUPER JUMP", "LT  /  L2"),
                ("PAUSE / INV / MAP", "Start  /  RT  /  Select")
            };
            BuildControlRows(gamepadRowsContainer.transform, padBindings, startY: 162f, rowStep: 46f);

            // MainMenu ornate Back button
            controlsBackButton = CreateMainMenuButton("ControlsBackButton", controlsCard.transform, backButtonSprite, "BACK", new Vector2(0f, -264f), new Vector2(288f, 96f));
            controlsBackButton.onClick.AddListener(ShowPauseView);

            // Explicit 2D navigation for tabs + back button
            keyboardTabButton.navigation = new UnityEngine.UI.Navigation
            {
                mode = UnityEngine.UI.Navigation.Mode.Explicit,
                selectOnRight = gamepadTabButton,
                selectOnLeft = gamepadTabButton,
                selectOnDown = controlsBackButton,
                selectOnUp = controlsBackButton
            };
            gamepadTabButton.navigation = new UnityEngine.UI.Navigation
            {
                mode = UnityEngine.UI.Navigation.Mode.Explicit,
                selectOnLeft = keyboardTabButton,
                selectOnRight = keyboardTabButton,
                selectOnDown = controlsBackButton,
                selectOnUp = controlsBackButton
            };
            controlsBackButton.navigation = new UnityEngine.UI.Navigation
            {
                mode = UnityEngine.UI.Navigation.Mode.Explicit,
                selectOnUp = keyboardTabButton,
                selectOnDown = keyboardTabButton,
                selectOnLeft = keyboardTabButton,
                selectOnRight = gamepadTabButton
            };

            SetControlsTab(false, playClick: false);
            controlsCard.SetActive(false);
        }

        private void BuildControlRows(Transform parent, (string action, string keys)[] rows, float startY, float rowStep)
        {
            for (int i = 0; i < rows.Length; i++)
            {
                float y = startY - (i * rowStep);
                UnityEngine.UI.Image rowBg = CreatePanelImage($"Row_{i}", parent, InnerRowBg, raycastTarget: false);
                SetCenterRect(rowBg.rectTransform, new Vector2(0f, y), new Vector2(424f, 38f));

                UnityEngine.UI.Outline rowOutline = rowBg.gameObject.AddComponent<UnityEngine.UI.Outline>();
                rowOutline.effectColor = new Color(0.24f, 0.88f, 1f, 0.22f);
                rowOutline.effectDistance = new Vector2(1f, -1f);

                CreateText($"Action_{i}", rowBg.transform, rows[i].action, 16f, FontStyles.Bold, TextSecondary,
                    TextAlignmentOptions.MidlineLeft, new Vector2(-100f, 0f), new Vector2(196f, 30f), characterSpacing: 1.2f);

                UnityEngine.UI.Image badge = CreatePanelImage($"Badge_{i}", rowBg.transform, KeyBadgeBg, raycastTarget: false);
                SetCenterRect(badge.rectTransform, new Vector2(96f, 0f), new Vector2(214f, 28f));

                CreateText($"Keys_{i}", badge.transform, rows[i].keys, 15f, FontStyles.Bold, TextPrimary,
                    TextAlignmentOptions.Center, Vector2.zero, new Vector2(204f, 24f));
            }
        }

        private GameObject CreateMainMenuCrystalFrame(string name, Transform parent, Sprite frameSprite, string fallbackTitle, Vector2 size)
        {
            GameObject card = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            card.transform.SetParent(parent, false);
            SetCenterRect(card.GetComponent<RectTransform>(), Vector2.zero, size);

            UnityEngine.UI.Image bg = card.GetComponent<UnityEngine.UI.Image>();
            bg.raycastTarget = true;

            if (frameSprite != null)
            {
                bg.sprite = frameSprite;
                bg.preserveAspect = true;
                bg.color = Color.white;
            }
            else
            {
                bg.sprite = whiteSquareSprite;
                bg.color = FallbackPanelBg;
                UnityEngine.UI.Outline border = card.AddComponent<UnityEngine.UI.Outline>();
                border.effectColor = AccentCyan;
                border.effectDistance = new Vector2(2.5f, -2.5f);

                CreateText("FallbackTitle", card.transform, fallbackTitle, 40f, FontStyles.Bold, TextPrimary,
                    TextAlignmentOptions.Center, new Vector2(0f, size.y * 0.38f), new Vector2(size.x * 0.8f, 54f), characterSpacing: 6f);
            }

            return card;
        }

        private UnityEngine.UI.Button CreateMainMenuButton(
            string name,
            Transform parent,
            Sprite authoredSprite,
            string fallbackLabel,
            Vector2 anchoredPos,
            Vector2 size)
        {
            GameObject btnGo = new GameObject(
                name,
                typeof(RectTransform),
                typeof(UnityEngine.UI.Image),
                typeof(UnityEngine.UI.Button));
            btnGo.transform.SetParent(parent, false);
            SetCenterRect(btnGo.GetComponent<RectTransform>(), anchoredPos, size);

            UnityEngine.UI.Image img = btnGo.GetComponent<UnityEngine.UI.Image>();
            img.raycastTarget = true;

            bool hasAuthoredTextSprite = authoredSprite != null;
            if (hasAuthoredTextSprite)
            {
                img.sprite = authoredSprite;
                img.preserveAspect = true;
                img.color = Color.white;
            }
            else if (fallbackButtonSprite != null)
            {
                img.sprite = fallbackButtonSprite;
                img.preserveAspect = true;
                img.color = Color.white;
            }
            else
            {
                img.sprite = whiteSquareSprite;
                img.color = InnerRowBg;
                UnityEngine.UI.Outline outline = btnGo.AddComponent<UnityEngine.UI.Outline>();
                outline.effectColor = AccentCyan;
                outline.effectDistance = new Vector2(2f, -2f);
            }

            UnityEngine.UI.Button button = btnGo.GetComponent<UnityEngine.UI.Button>();
            button.targetGraphic = img;
            button.transition = UnityEngine.UI.Selectable.Transition.ColorTint;
            button.colors = CreateMainMenuButtonColors();

            if (!hasAuthoredTextSprite)
            {
                CreateText("Label", btnGo.transform, fallbackLabel, 24f, FontStyles.Bold, TextPrimary,
                    TextAlignmentOptions.Center, Vector2.zero, new Vector2(size.x * 0.72f, size.y * 0.55f), characterSpacing: 4f);
            }

            return button;
        }

        private UnityEngine.UI.Button CreateTabButton(
            string name,
            Transform parent,
            string label,
            Vector2 anchoredPos,
            Vector2 size,
            out UnityEngine.UI.Image bgImage,
            out TMP_Text textComponent)
        {
            GameObject go = new GameObject(
                name,
                typeof(RectTransform),
                typeof(UnityEngine.UI.Image),
                typeof(UnityEngine.UI.Button),
                typeof(UnityEngine.UI.Outline));
            go.transform.SetParent(parent, false);
            SetCenterRect(go.GetComponent<RectTransform>(), anchoredPos, size);

            bgImage = go.GetComponent<UnityEngine.UI.Image>();
            bgImage.sprite = whiteSquareSprite;
            bgImage.color = TabInactiveBg;
            bgImage.raycastTarget = true;

            UnityEngine.UI.Outline outline = go.GetComponent<UnityEngine.UI.Outline>();
            outline.effectColor = AccentCyan;
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            UnityEngine.UI.Button btn = go.GetComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = bgImage;
            btn.transition = UnityEngine.UI.Selectable.Transition.ColorTint;
            btn.colors = CreateToggleRowColors();

            textComponent = CreateText("TabLabel", go.transform, label, 17f, FontStyles.Bold, TextPrimary,
                TextAlignmentOptions.Center, Vector2.zero, new Vector2(size.x - 12f, size.y - 6f), characterSpacing: 3f);

            return btn;
        }

        private UnityEngine.UI.Slider CreateSliderRow(
            Transform parent,
            string prefix,
            string title,
            float yCenter,
            float width,
            out TMP_Text valueLabel)
        {
            CreateText($"{prefix}Label", parent, title, 19f, FontStyles.Bold, TextPrimary,
                TextAlignmentOptions.MidlineLeft, new Vector2(-width * 0.16f, yCenter + 18f), new Vector2(width * 0.68f, 28f), characterSpacing: 2f);

            valueLabel = CreateText($"{prefix}Value", parent, "100%", 20f, FontStyles.Bold, AccentCyan,
                TextAlignmentOptions.MidlineRight, new Vector2(width * 0.34f, yCenter + 18f), new Vector2(width * 0.32f, 28f));

            GameObject sliderGo = new GameObject($"{prefix}Slider", typeof(RectTransform), typeof(UnityEngine.UI.Slider));
            sliderGo.transform.SetParent(parent, false);
            SetCenterRect(sliderGo.GetComponent<RectTransform>(), new Vector2(0f, yCenter - 18f), new Vector2(width, 34f));

            UnityEngine.UI.Image bgTrack = CreatePanelImage("TrackBackground", sliderGo.transform, TrackDark, raycastTarget: true);
            RectTransform bgRect = bgTrack.rectTransform;
            bgRect.anchorMin = new Vector2(0f, 0.5f);
            bgRect.anchorMax = new Vector2(1f, 0.5f);
            bgRect.sizeDelta = new Vector2(0f, 14f);
            UnityEngine.UI.Outline trackOutline = bgTrack.gameObject.AddComponent<UnityEngine.UI.Outline>();
            trackOutline.effectColor = AccentCyanDim;
            trackOutline.effectDistance = new Vector2(1.4f, -1.4f);

            GameObject fillArea = new GameObject("FillArea", typeof(RectTransform));
            fillArea.transform.SetParent(sliderGo.transform, false);
            RectTransform fillAreaRect = fillArea.GetComponent<RectTransform>();
            fillAreaRect.anchorMin = new Vector2(0f, 0.5f);
            fillAreaRect.anchorMax = new Vector2(1f, 0.5f);
            fillAreaRect.sizeDelta = new Vector2(-14f, 10f);

            UnityEngine.UI.Image fillImg = CreatePanelImage("Fill", fillArea.transform, AccentCyan, raycastTarget: false);
            StretchFull(fillImg.rectTransform);

            GameObject handleArea = new GameObject("HandleSlideArea", typeof(RectTransform));
            handleArea.transform.SetParent(sliderGo.transform, false);
            RectTransform handleAreaRect = handleArea.GetComponent<RectTransform>();
            handleAreaRect.anchorMin = Vector2.zero;
            handleAreaRect.anchorMax = Vector2.one;
            handleAreaRect.offsetMin = new Vector2(12f, 0f);
            handleAreaRect.offsetMax = new Vector2(-12f, 0f);

            UnityEngine.UI.Image handleImg = CreatePanelImage("Handle", handleArea.transform, TextPrimary, raycastTarget: true);
            RectTransform handleRect = handleImg.rectTransform;
            handleRect.sizeDelta = new Vector2(22f, 28f);
            UnityEngine.UI.Outline handleRim = handleImg.gameObject.AddComponent<UnityEngine.UI.Outline>();
            handleRim.effectColor = AccentMagenta;
            handleRim.effectDistance = new Vector2(2f, -2f);

            UnityEngine.UI.Slider slider = sliderGo.GetComponent<UnityEngine.UI.Slider>();
            slider.fillRect = fillImg.rectTransform;
            slider.handleRect = handleRect;
            slider.targetGraphic = handleImg;
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.colors = CreateControlHighlightColors();

            return slider;
        }

        private UnityEngine.UI.Toggle CreateToggleRow(
            Transform parent,
            string prefix,
            string title,
            float yCenter,
            float width,
            out TMP_Text stateLabel)
        {
            GameObject toggleGo = new GameObject(
                $"{prefix}Toggle",
                typeof(RectTransform),
                typeof(UnityEngine.UI.Image),
                typeof(UnityEngine.UI.Toggle));
            toggleGo.transform.SetParent(parent, false);
            SetCenterRect(toggleGo.GetComponent<RectTransform>(), new Vector2(0f, yCenter), new Vector2(width, 54f));

            UnityEngine.UI.Image rowBg = toggleGo.GetComponent<UnityEngine.UI.Image>();
            rowBg.sprite = whiteSquareSprite;
            rowBg.color = InnerRowBg;
            rowBg.raycastTarget = true;

            UnityEngine.UI.Outline rowOutline = toggleGo.AddComponent<UnityEngine.UI.Outline>();
            rowOutline.effectColor = AccentCyanDim;
            rowOutline.effectDistance = new Vector2(1.4f, -1.4f);

            CreateText($"{prefix}Label", toggleGo.transform, title, 19f, FontStyles.Bold, TextPrimary,
                TextAlignmentOptions.MidlineLeft, new Vector2(-width * 0.16f, 0f), new Vector2(width * 0.58f, 34f), characterSpacing: 2f);

            stateLabel = CreateText($"{prefix}State", toggleGo.transform, "ON", 18f, FontStyles.Bold, AccentCyan,
                TextAlignmentOptions.MidlineRight, new Vector2(width * 0.24f, 0f), new Vector2(76f, 30f), characterSpacing: 2f);

            UnityEngine.UI.Image checkBox = CreatePanelImage("CheckBox", toggleGo.transform, TrackDark, raycastTarget: false);
            SetCenterRect(checkBox.rectTransform, new Vector2(width * 0.42f, 0f), new Vector2(28f, 28f));
            UnityEngine.UI.Outline boxOutline = checkBox.gameObject.AddComponent<UnityEngine.UI.Outline>();
            boxOutline.effectColor = AccentCyan;
            boxOutline.effectDistance = new Vector2(1.8f, -1.8f);

            UnityEngine.UI.Image checkMark = CreatePanelImage("Checkmark", checkBox.transform, AccentCyan, raycastTarget: false);
            SetCenterRect(checkMark.rectTransform, Vector2.zero, new Vector2(16f, 16f));

            UnityEngine.UI.Toggle toggle = toggleGo.GetComponent<UnityEngine.UI.Toggle>();
            toggle.targetGraphic = rowBg;
            toggle.graphic = checkMark;
            toggle.toggleTransition = UnityEngine.UI.Toggle.ToggleTransition.Fade;
            toggle.colors = CreateToggleRowColors();

            return toggle;
        }

        private UnityEngine.UI.Image CreatePanelImage(string name, Transform parent, Color color, bool raycastTarget)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(parent, false);
            UnityEngine.UI.Image img = go.GetComponent<UnityEngine.UI.Image>();
            img.sprite = whiteSquareSprite;
            img.color = color;
            img.raycastTarget = raycastTarget;
            return img;
        }

        private TMP_Text CreateText(
            string name,
            Transform parent,
            string content,
            float fontSize,
            FontStyles style,
            Color color,
            TextAlignmentOptions alignment,
            Vector2 anchoredPos,
            Vector2 size,
            float characterSpacing = 0f)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            SetCenterRect(go.GetComponent<RectTransform>(), anchoredPos, size);

            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            if (uiFont != null)
                tmp.font = uiFont;
            tmp.text = content;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.characterSpacing = characterSpacing;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void StretchFull(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void SetCenterRect(RectTransform rect, Vector2 anchoredPos, Vector2 size)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;
        }

        private static void WireVerticalNavigation(params UnityEngine.UI.Selectable[] controls)
        {
            for (int i = 0; i < controls.Length; i++)
            {
                if (controls[i] == null) continue;
                var nav = new UnityEngine.UI.Navigation
                {
                    mode = UnityEngine.UI.Navigation.Mode.Explicit,
                    selectOnUp = controls[(i - 1 + controls.Length) % controls.Length],
                    selectOnDown = controls[(i + 1) % controls.Length]
                };
                controls[i].navigation = nav;
            }
        }

        private static UnityEngine.UI.ColorBlock CreateMainMenuButtonColors()
        {
            return new UnityEngine.UI.ColorBlock
            {
                normalColor = new Color(0.92f, 0.96f, 1f, 0.96f),
                highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f),
                selectedColor = new Color(0.74f, 0.95f, 1f, 1f),
                pressedColor = new Color(0.62f, 0.82f, 1f, 1f),
                disabledColor = new Color(0.45f, 0.45f, 0.55f, 0.6f),
                colorMultiplier = 1f,
                fadeDuration = 0.12f
            };
        }

        private static UnityEngine.UI.ColorBlock CreateIconButtonColors()
        {
            return new UnityEngine.UI.ColorBlock
            {
                normalColor = new Color(0.85f, 0.92f, 1f, 0.78f),
                highlightedColor = new Color(0.45f, 0.92f, 1f, 1f),
                selectedColor = new Color(0.45f, 0.92f, 1f, 1f),
                pressedColor = new Color(0.28f, 0.72f, 0.95f, 1f),
                disabledColor = new Color(0.45f, 0.45f, 0.55f, 0.4f),
                colorMultiplier = 1f,
                fadeDuration = 0.10f
            };
        }

        private static UnityEngine.UI.ColorBlock CreateControlHighlightColors()
        {
            return new UnityEngine.UI.ColorBlock
            {
                normalColor = TextPrimary,
                highlightedColor = AccentCyan,
                selectedColor = AccentCyan,
                pressedColor = AccentMagenta,
                disabledColor = TextSecondary,
                colorMultiplier = 1f,
                fadeDuration = 0.10f
            };
        }

        private static UnityEngine.UI.ColorBlock CreateToggleRowColors()
        {
            return new UnityEngine.UI.ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1.30f, 1.42f, 1.75f, 1f),
                selectedColor = new Color(1.30f, 1.52f, 1.85f, 1f),
                pressedColor = new Color(0.95f, 1.12f, 1.45f, 1f),
                disabledColor = new Color(0.6f, 0.6f, 0.7f, 0.6f),
                colorMultiplier = 1f,
                fadeDuration = 0.10f
            };
        }

        #endregion
    }
}
