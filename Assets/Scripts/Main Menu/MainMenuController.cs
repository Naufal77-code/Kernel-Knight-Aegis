using System.Collections.Generic;
using KernelKnight.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif

public class MainMenuController : MonoBehaviour
{
    private const float JoystickNavCooldown = 0.22f;
    private const float JoystickDeadzone = 0.35f;

    [Header("Menu References")]
    [SerializeField] private GameObject panelOptions;
    [SerializeField] private GameObject[] menuElementsHiddenInOptions;
    [SerializeField] private AudioManager audioManager;
    [SerializeField] private Button playButton;
    [SerializeField] private Sprite playButtonSprite;

    private float nextJoystickNavTime;
    private GameObject lastSelectedObject;

    private void Awake()
    {
        Screen.fullScreen = PlayerPrefs.GetInt(OptionsController.FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;
        SetOptionsPanelActive(false);
        ConfigurePlayButton();
    }

    private void Start()
    {
        if (AudioManager.Instance != null)
            audioManager = AudioManager.Instance;

        ConfigureButtonClickSounds();
        SelectDefaultControl();
    }

#if ENABLE_INPUT_SYSTEM
    private void Update()
    {
        try
        {
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != lastSelectedObject)
            {
                nextJoystickNavTime = Time.unscaledTime + JoystickNavCooldown;
            }

            bool optionsOpen = panelOptions != null && panelOptions.activeSelf;

        bool cancelPressed = false;
        bool anyControllerInput = false;
        Vector2 joyDir = Vector2.zero;
        bool joySubmitPressed = false;

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            cancelPressed = true;

        for (int i = 0; i < Gamepad.all.Count; i++)
        {
            Gamepad pad = Gamepad.all[i];
            if (pad == null || !pad.added) continue;

            if (pad.buttonEast.wasPressedThisFrame)
            {
                cancelPressed = true;
                anyControllerInput = true;
            }

            if (pad.leftStick.ReadValue().sqrMagnitude > JoystickDeadzone * JoystickDeadzone ||
                pad.dpad.ReadValue().sqrMagnitude > 0.01f ||
                pad.buttonSouth.wasPressedThisFrame ||
                pad.buttonWest.wasPressedThisFrame ||
                pad.buttonNorth.wasPressedThisFrame ||
                pad.startButton.wasPressedThisFrame)
            {
                anyControllerInput = true;
            }
        }

        for (int i = 0; i < Joystick.all.Count; i++)
        {
            Joystick joy = Joystick.all[i];
            if (joy == null || !joy.added || joy is Gamepad) continue;

            Vector2 dir = PlayerInputHandler.ReadJoystickDirection(joy, JoystickDeadzone);
            if (dir.sqrMagnitude > joyDir.sqrMagnitude)
                joyDir = dir;

            List<ButtonControl> btns = PlayerInputHandler.GetDeviceButtons(joy);
            bool triggerDown = btns.Count < 4 && joy.trigger != null && joy.trigger.wasPressedThisFrame;

            if (PlayerInputHandler.IsBtnDown(btns, 1))
            {
                cancelPressed = true;
                anyControllerInput = true;
            }

            if (PlayerInputHandler.IsBtnDown(btns, 2) || triggerDown)
            {
                joySubmitPressed = true;
                anyControllerInput = true;
            }

            if (dir.sqrMagnitude > 0.01f)
                anyControllerInput = true;
        }

        if (Gamepad.all.Count == 0 && Joystick.all.Count == 0)
        {
            var devices = InputSystem.devices;
            for (int i = 0; i < devices.Count; i++)
            {
                InputDevice dev = devices[i];
                if (!PlayerInputHandler.IsFallbackHidController(dev)) continue;
                if (!PlayerInputHandler.TryReadFallbackHidDirection(dev, JoystickDeadzone, out Vector2 hidDir)) continue;

                if (hidDir.sqrMagnitude > joyDir.sqrMagnitude)
                    joyDir = hidDir;

                List<ButtonControl> btns = PlayerInputHandler.GetDeviceButtons(dev);
                if (PlayerInputHandler.IsBtnDown(btns, 1))
                {
                    cancelPressed = true;
                    anyControllerInput = true;
                }

                if (PlayerInputHandler.IsBtnDown(btns, 2))
                {
                    joySubmitPressed = true;
                    anyControllerInput = true;
                }

                if (hidDir.sqrMagnitude > 0.01f)
                    anyControllerInput = true;
            }
        }

        if (optionsOpen && cancelPressed)
        {
            BackToMenu();
            return;
        }

        if (EventSystem.current == null)
            return;

        if (anyControllerInput && !IsSelectionValid(optionsOpen))
            SelectDefaultControl();

        GameObject selectedGo = EventSystem.current.currentSelectedGameObject;
        if (joySubmitPressed && selectedGo != null && selectedGo.activeInHierarchy)
        {
            ExecuteEvents.Execute(selectedGo, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
            return;
        }

            if (joyDir.magnitude > 0.5f && Time.unscaledTime >= nextJoystickNavTime)
            {
                nextJoystickNavTime = Time.unscaledTime + JoystickNavCooldown;
                HandleJoystickNavigation(joyDir, optionsOpen);
            }
        }
        finally
        {
            lastSelectedObject = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        }
    }

    private void HandleJoystickNavigation(Vector2 dir, bool optionsOpen)
    {
        if (EventSystem.current == null)
            return;

        GameObject selectedGo = EventSystem.current.currentSelectedGameObject;
        Selectable current = selectedGo != null ? selectedGo.GetComponent<Selectable>() : null;
        if (current == null || !current.gameObject.activeInHierarchy || !current.interactable)
        {
            SelectDefaultControl();
            return;
        }

        bool horizontal = Mathf.Abs(dir.x) >= Mathf.Abs(dir.y);
        if (horizontal && current is Slider slider)
        {
            float step = slider.wholeNumbers ? 1f : (slider.maxValue - slider.minValue) * 0.1f;
            slider.value = Mathf.Clamp(slider.value + Mathf.Sign(dir.x) * step, slider.minValue, slider.maxValue);
            return;
        }

        Selectable next = null;
        if (horizontal)
            next = dir.x > 0f ? current.FindSelectableOnRight() : current.FindSelectableOnLeft();
        else
            next = dir.y > 0f ? current.FindSelectableOnUp() : current.FindSelectableOnDown();

        if (next != null && IsSelectableInCurrentContext(next, optionsOpen))
        {
            EventSystem.current.SetSelectedGameObject(next.gameObject);
            return;
        }

        List<Selectable> candidates = CollectContextSelectables(optionsOpen);
        if (candidates.Count == 0)
            return;

        int currentIndex = candidates.IndexOf(current);
        int delta = (horizontal ? (dir.x > 0f ? 1 : -1) : (dir.y < 0f ? 1 : -1));
        int nextIndex = currentIndex < 0 ? 0 : (currentIndex + delta + candidates.Count) % candidates.Count;
        EventSystem.current.SetSelectedGameObject(candidates[nextIndex].gameObject);
    }
#endif

    private bool IsSelectionValid(bool optionsOpen)
    {
        if (EventSystem.current == null)
            return false;

        GameObject currentGo = EventSystem.current.currentSelectedGameObject;
        if (currentGo == null || !currentGo.activeInHierarchy)
            return false;

        Selectable sel = currentGo.GetComponent<Selectable>();
        return sel != null && sel.interactable && IsSelectableInCurrentContext(sel, optionsOpen);
    }

    private bool IsSelectableInCurrentContext(Selectable sel, bool optionsOpen)
    {
        if (sel == null || !sel.gameObject.activeInHierarchy || !sel.interactable)
            return false;

        bool insideOptions = panelOptions != null && sel.transform.IsChildOf(panelOptions.transform);
        return optionsOpen ? insideOptions : !insideOptions;
    }

    private List<Selectable> CollectContextSelectables(bool optionsOpen)
    {
        var result = new List<Selectable>(8);
        Selectable[] source = optionsOpen && panelOptions != null
            ? panelOptions.GetComponentsInChildren<Selectable>(false)
            : GetComponentsInChildren<Selectable>(false);

        for (int i = 0; i < source.Length; i++)
        {
            if (IsSelectableInCurrentContext(source[i], optionsOpen))
                result.Add(source[i]);
        }

        return result;
    }

    private void SelectDefaultControl()
    {
        if (EventSystem.current == null)
            return;

        bool optionsOpen = panelOptions != null && panelOptions.activeSelf;
        if (optionsOpen)
        {
            Selectable[] optionSelectables = panelOptions.GetComponentsInChildren<Selectable>(false);
            for (int i = 0; i < optionSelectables.Length; i++)
            {
                if (optionSelectables[i] != null && optionSelectables[i].gameObject.activeInHierarchy && optionSelectables[i].interactable)
                {
                    EventSystem.current.SetSelectedGameObject(optionSelectables[i].gameObject);
                    return;
                }
            }
            return;
        }

        if (playButton != null && playButton.gameObject.activeInHierarchy && playButton.interactable)
        {
            EventSystem.current.SetSelectedGameObject(playButton.gameObject);
            return;
        }

        List<Selectable> menuSelectables = CollectContextSelectables(false);
        if (menuSelectables.Count > 0)
            EventSystem.current.SetSelectedGameObject(menuSelectables[0].gameObject);
    }

    public void OpenPlayMenu()
    {
        StartNewGame();
    }

    public void StartNewGame()
    {
        if (!ProfileSaveSystem.HasAnyProfile())
            ProfileSaveSystem.MigrateLegacySave();

        ProfileSelectionFlow.Open(ProfileSelectionMode.NewGame);
    }

    public void QuitGame()
    {
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    public void OpenOptions()
    {
        SetOptionsPanelActive(true);
    }

    public void BackToMenu()
    {
        SetOptionsPanelActive(false);
    }

    private void ConfigurePlayButton()
    {
        if (playButton == null || playButton.image == null || playButtonSprite == null)
        {
            Debug.LogError("Button Play atau sprite belum diatur pada MainMenuController.", this);
            return;
        }

        playButton.image.sprite = playButtonSprite;
        playButton.image.preserveAspect = true;
    }

    private void ConfigureButtonClickSounds()
    {
        if (audioManager == null)
        {
            Debug.LogError("AudioManager belum dihubungkan pada MainMenuController.", this);
            return;
        }

        foreach (Button button in GetComponentsInChildren<Button>(true))
        {
            button.onClick.AddListener(audioManager.PlayButtonClick);
        }
    }

    private void SetOptionsPanelActive(bool isActive)
    {
        if (panelOptions == null)
        {
            Debug.LogError("Options panel belum dihubungkan pada MainMenuController.", this);
            return;
        }

        if (menuElementsHiddenInOptions == null || menuElementsHiddenInOptions.Length == 0)
        {
            Debug.LogError("Elemen menu yang disembunyikan saat Options dibuka belum diatur.", this);
        }
        else
        {
            foreach (GameObject menuElement in menuElementsHiddenInOptions)
            {
                if (menuElement == null)
                {
                    Debug.LogError("Ada elemen menu Options yang belum dihubungkan.", this);
                    continue;
                }

                menuElement.SetActive(!isActive);
            }
        }

        panelOptions.SetActive(isActive);
        SelectDefaultControl();
    }
}
