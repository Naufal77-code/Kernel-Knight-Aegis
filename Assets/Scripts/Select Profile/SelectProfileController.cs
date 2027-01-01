using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using KernelKnight.Player;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SelectProfileController : MonoBehaviour
{
    [Header("Profile Slots")]
    public ProfileSlotUI[] slots;

    [Header("Select Profile Artwork")]
    public Sprite backgroundArtwork;
    public Sprite logoArtwork;
    public Sprite titleArtwork;
    public Sprite profileSlotArtwork;
    public Sprite newGameArtwork;
    public Sprite clearSaveArtwork;
    public Sprite backArtwork;
    public Sprite skullIcon;
    public Sprite clockIcon;
    public Sprite crystalIcon;

    [Header("Typography")]
    public TMP_FontAsset profileFont;

    [Header("Audio")]
    public AudioManager audioManager;

    [Header("Main Buttons")]
    public Button newGameButton;
    public Button backButton;

    [Header("Confirmation")]
    public GameObject confirmationPanel;
    public Button confirmYesButton;
    public Button confirmCancelButton;

    [Header("Messages")]
    public TMP_Text statusText;

    [Header("Scene")]
    public string mainMenuScene = "MainMenu";
    public string openingCutsceneScene = "OpeningCutscene";
    public string tutorialIntroScene = "TutorialIntro";
    public string gameplayScene = "Room1_AethelCitadel";
    public string introDialogueScene = "IntroDialogue";

    private const float JoystickNavCooldown = 0.22f;
    private const float JoystickDeadzone = 0.35f;

    private int selectedSlot;
    private int pendingDeleteSlot;
    private int[] displayedSlotIds;
    private ProfileSelectionMode mode;
    private bool isSceneTransitionPending;
    private float nextJoystickNavTime;
    private GameObject lastSelectedObject;

    private void Awake()
    {
        if (slots != null && slots.Length == ProfileSaveSystem.SlotCount)
            return;

        Debug.LogError(
            "Select Profile UI hierarchy is missing or incomplete. Open the scene and run Tools > Select Profile > Build UI Hierarchy.",
            this);
        enabled = false;
    }

    private void Start()
    {
        mode = ProfileSelectionFlow.CurrentMode;

        if (AudioManager.Instance != null)
            audioManager = AudioManager.Instance;

        ConfigureButtonClickSounds();
        displayedSlotIds = new int[slots.Length];

        for (int i = 0; i < slots.Length; i++)
        {
            int index = i;
            slots[i].button.onClick.AddListener(() => SelectSlot(index));
            slots[i].clearButton.onClick.AddListener(() =>
            {
                if (index < displayedSlotIds.Length && displayedSlotIds[index] > 0)
                    OpenDeleteConfirmation(displayedSlotIds[index]);
            });
        }

        newGameButton.onClick.AddListener(CreateNewGame);
        backButton.onClick.AddListener(BackToMainMenu);
        confirmYesButton.onClick.AddListener(ConfirmDelete);
        confirmCancelButton.onClick.AddListener(CancelDelete);

        confirmationPanel.SetActive(false);
        confirmationPanel.transform.SetAsLastSibling();
        RefreshSlots();
        SelectDefaultControl();
    }

    private void Update()
    {
        try
        {
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != lastSelectedObject)
            {
                nextJoystickNavTime = Time.unscaledTime + JoystickNavCooldown;
            }

            SyncSelectedSlotWithEventSystem();
            UpdateSelectedFrameTint();

        if (isSceneTransitionPending)
            return;

        bool confirmOpen = confirmationPanel != null && confirmationPanel.activeSelf;
        bool cancelPressed = false;
        bool deletePressed = false;
        bool anyControllerInput = false;
        Vector2 joyDir = Vector2.zero;
        bool joySubmitPressed = false;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.escapeKey.wasPressedThisFrame)
                cancelPressed = true;

            if (!confirmOpen && keyboard.xKey.wasPressedThisFrame)
                deletePressed = true;
        }

        for (int i = 0; i < Gamepad.all.Count; i++)
        {
            Gamepad pad = Gamepad.all[i];
            if (pad == null || !pad.added) continue;

            if (pad.buttonEast.wasPressedThisFrame)
            {
                cancelPressed = true;
                anyControllerInput = true;
            }

            if (!confirmOpen && pad.buttonNorth.wasPressedThisFrame)
            {
                deletePressed = true;
                anyControllerInput = true;
            }

            if (pad.leftStick.ReadValue().sqrMagnitude > JoystickDeadzone * JoystickDeadzone ||
                pad.dpad.ReadValue().sqrMagnitude > 0.01f ||
                pad.buttonSouth.wasPressedThisFrame ||
                pad.buttonWest.wasPressedThisFrame ||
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

            if (!confirmOpen && PlayerInputHandler.IsBtnDown(btns, 0))
            {
                deletePressed = true;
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

                if (!confirmOpen && PlayerInputHandler.IsBtnDown(btns, 0))
                {
                    deletePressed = true;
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

        if (cancelPressed)
        {
            if (confirmOpen)
                CancelDelete();
            else
                BackToMainMenu();
            return;
        }

        if (!confirmOpen && deletePressed && selectedSlot >= 1)
        {
            OpenDeleteConfirmation(selectedSlot);
            return;
        }

        if (EventSystem.current == null)
            return;

        if (anyControllerInput && !IsSelectionValid(confirmOpen))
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
                HandleJoystickNavigation(joyDir, confirmOpen);
            }
        }
        finally
        {
            lastSelectedObject = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        }
    }

    private void SyncSelectedSlotWithEventSystem()
    {
        if (EventSystem.current == null || slots == null)
            return;

        GameObject current = EventSystem.current.currentSelectedGameObject;
        if (current == null)
            return;

        int matchedSlot = 0;
        for (int i = 0; i < slots.Length; i++)
        {
            ProfileSlotUI ui = slots[i];
            if ((ui.button != null && current == ui.button.gameObject) ||
                (ui.clearButton != null && current == ui.clearButton.gameObject))
            {
                matchedSlot = i + 1;
                break;
            }
        }

        if (matchedSlot == 0 || matchedSlot == selectedSlot)
            return;

        selectedSlot = matchedSlot;
    }

    private bool IsSelectionValid(bool confirmOpen)
    {
        if (EventSystem.current == null)
            return false;

        GameObject currentGo = EventSystem.current.currentSelectedGameObject;
        if (currentGo == null || !currentGo.activeInHierarchy)
            return false;

        Selectable sel = currentGo.GetComponent<Selectable>();
        return sel != null && sel.interactable && IsSelectableInCurrentContext(sel, confirmOpen);
    }

    private bool IsSelectableInCurrentContext(Selectable sel, bool confirmOpen)
    {
        if (sel == null || !sel.gameObject.activeInHierarchy || !sel.interactable)
            return false;

        bool insideConfirm = confirmationPanel != null && sel.transform.IsChildOf(confirmationPanel.transform);
        return confirmOpen ? insideConfirm : !insideConfirm;
    }

    private List<Selectable> CollectContextSelectables(bool confirmOpen)
    {
        var result = new List<Selectable>(12);
        if (confirmOpen)
        {
            if (confirmCancelButton != null && confirmCancelButton.gameObject.activeInHierarchy && confirmCancelButton.interactable)
                result.Add(confirmCancelButton);
            if (confirmYesButton != null && confirmYesButton.gameObject.activeInHierarchy && confirmYesButton.interactable)
                result.Add(confirmYesButton);
            return result;
        }

        if (slots != null)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i].button != null && slots[i].button.gameObject.activeInHierarchy && slots[i].button.interactable)
                    result.Add(slots[i].button);
                if (slots[i].clearButton != null && slots[i].clearButton.gameObject.activeInHierarchy && slots[i].clearButton.interactable)
                    result.Add(slots[i].clearButton);
            }
        }

        if (newGameButton != null && newGameButton.gameObject.activeInHierarchy && newGameButton.interactable)
            result.Add(newGameButton);
        if (backButton != null && backButton.gameObject.activeInHierarchy && backButton.interactable)
            result.Add(backButton);

        return result;
    }

    private void HandleJoystickNavigation(Vector2 dir, bool confirmOpen)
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
        Selectable next = horizontal
            ? (dir.x > 0f ? current.FindSelectableOnRight() : current.FindSelectableOnLeft())
            : (dir.y > 0f ? current.FindSelectableOnUp() : current.FindSelectableOnDown());

        if (next != null && IsSelectableInCurrentContext(next, confirmOpen))
        {
            EventSystem.current.SetSelectedGameObject(next.gameObject);
            return;
        }

        List<Selectable> candidates = CollectContextSelectables(confirmOpen);
        if (candidates.Count == 0)
            return;

        int currentIndex = candidates.IndexOf(current);
        int delta = horizontal ? (dir.x > 0f ? 1 : -1) : (dir.y < 0f ? 1 : -1);
        int nextIndex = currentIndex < 0 ? 0 : (currentIndex + delta + candidates.Count) % candidates.Count;
        EventSystem.current.SetSelectedGameObject(candidates[nextIndex].gameObject);
    }

    private void SelectDefaultControl()
    {
        if (EventSystem.current == null)
            return;

        if (confirmationPanel != null && confirmationPanel.activeSelf)
        {
            if (confirmCancelButton != null && confirmCancelButton.gameObject.activeInHierarchy && confirmCancelButton.interactable)
                EventSystem.current.SetSelectedGameObject(confirmCancelButton.gameObject);
            else if (confirmYesButton != null && confirmYesButton.gameObject.activeInHierarchy && confirmYesButton.interactable)
                EventSystem.current.SetSelectedGameObject(confirmYesButton.gameObject);
            return;
        }

        if (selectedSlot >= 1 && slots != null && selectedSlot <= slots.Length)
        {
            Button slotBtn = slots[selectedSlot - 1].button;
            if (slotBtn != null && slotBtn.gameObject.activeInHierarchy && slotBtn.interactable)
            {
                EventSystem.current.SetSelectedGameObject(slotBtn.gameObject);
                return;
            }
        }

        if (slots != null)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                Button slotBtn = slots[i].button;
                if (slotBtn != null && slotBtn.gameObject.activeInHierarchy && slotBtn.interactable)
                {
                    EventSystem.current.SetSelectedGameObject(slotBtn.gameObject);
                    return;
                }
            }
        }

        if (newGameButton != null && newGameButton.gameObject.activeInHierarchy && newGameButton.interactable)
        {
            EventSystem.current.SetSelectedGameObject(newGameButton.gameObject);
            return;
        }

        if (backButton != null && backButton.gameObject.activeInHierarchy && backButton.interactable)
            EventSystem.current.SetSelectedGameObject(backButton.gameObject);
    }

    private void UpdateSelectedFrameTint()
    {
        if (slots == null) return;
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i]?.frame == null) continue;
            bool selected = selectedSlot > 0 && displayedSlotIds != null &&
                            i < displayedSlotIds.Length && displayedSlotIds[i] == selectedSlot;
            slots[i].frame.color = selected
                ? new Color(0.82f, 0.92f, 1f, 1f)
                : Color.white;
        }
    }

    private void ConfigureButtonClickSounds()
    {
        if (audioManager == null)
        {
            Debug.LogError("AudioManager belum dihubungkan pada SelectProfileController.", this);
            return;
        }

        foreach (Button button in GetComponentsInChildren<Button>(true))
            button.onClick.AddListener(audioManager.PlayButtonClick);
    }

    private void SelectSlot(int index)
    {
        if (isSceneTransitionPending || index < 0 || index >= slots.Length)
            return;

        if (displayedSlotIds == null || index >= displayedSlotIds.Length || displayedSlotIds[index] <= 0)
            return;

        int slotId = displayedSlotIds[index];
        ProfileData profile = ProfileSaveSystem.Load(slotId);
        if (profile == null)
        {
            SetStatus(mode == ProfileSelectionMode.NewGame
                ? "EMPTY SLOT. SELECT NEW GAME."
                : "NO SAVED PROFILE IN THIS SLOT.");
            return;
        }

        if (profile.isCompleted)
        {
            SetStatus("THIS PROFILE IS COMPLETED.");
            return;
        }

        selectedSlot = slotId;
        ProfileSaveSystem.MarkPlayed(slotId);
        ProfileSaveSystem.SetActiveSlot(selectedSlot);

        bool canResumeLastScene = (profile.hasGameplayState || profile.playTimeSeconds > 0f) &&
                                  ProfileSaveSystem.IsPlayableGameplayScene(profile.lastSceneName) &&
                                  IsSceneInBuildSettings(profile.lastSceneName);
        string targetScene;
        if (canResumeLastScene)
        {
            targetScene = profile.lastSceneName;
        }
        else if (!profile.hasCompletedOpeningCutscene &&
                 !profile.hasCompletedTutorial &&
                 IsSceneInBuildSettings(openingCutsceneScene))
        {
            targetScene = openingCutsceneScene;
        }
        else if (!profile.hasCompletedTutorial && IsSceneInBuildSettings(tutorialIntroScene))
        {
            targetScene = tutorialIntroScene;
        }
        else
        {
            targetScene = gameplayScene;
        }
        QueueSceneLoad(targetScene);
    }

    private void RefreshSlots()
    {
        bool hasEmptySlot = false;
        bool hasUnfinishedProfile = false;
        ProfileData[] profiles = new ProfileData[slots.Length];
        var orderedSlotIds = new List<int>(slots.Length);
        int visibleProfileNumber = 0;

        for (int i = 0; i < slots.Length; i++)
        {
            int slotId = i + 1;
            ProfileData data = ProfileSaveSystem.Exists(slotId)
                ? ProfileSaveSystem.Load(slotId)
                : null;
            profiles[i] = data;
            if (data == null) hasEmptySlot = true;
            else orderedSlotIds.Add(slotId);
        }

        orderedSlotIds.Sort((a, b) =>
        {
            long orderA = GetProfileOrderTicks(profiles[a - 1]);
            long orderB = GetProfileOrderTicks(profiles[b - 1]);
            int order = orderA.CompareTo(orderB);
            return order != 0 ? order : a.CompareTo(b);
        });

        for (int row = 0; row < slots.Length; row++)
        {
            ProfileSlotUI ui = slots[row];
            if (row >= orderedSlotIds.Count)
            {
                displayedSlotIds[row] = 0;
                ui.button.gameObject.SetActive(false);
                ui.clearButton.gameObject.SetActive(false);
                ui.dataContent.SetActive(false);
                continue;
            }

            int slotId = orderedSlotIds[row];
            displayedSlotIds[row] = slotId;
            ProfileData data = profiles[slotId - 1];
            hasUnfinishedProfile |= !data.isCompleted;
            ui.button.gameObject.SetActive(true);
            ui.button.interactable = !data.isCompleted;
            ui.clearButton.gameObject.SetActive(true);
            ui.dataContent.SetActive(true);
            visibleProfileNumber++;
            ui.profileLabel.text = $"Profile {visibleProfileNumber}";
            ui.skullIcon.gameObject.SetActive(true);
            ui.progressText.gameObject.SetActive(true);
            ui.crystalIcon.gameObject.SetActive(true);
            ui.crystalText.gameObject.SetActive(true);
            ui.clockIcon.gameObject.SetActive(true);
            ui.playTimeText.gameObject.SetActive(true);
            ui.completionText.gameObject.SetActive(data.isCompleted);
            int bonusHp = Mathf.Clamp(data.integrityUpgradeLevel, 0, ProfileSaveSystem.MaxIntegrityUpgradeLevel)
                          + (data.equippedChipIds != null && data.equippedChipIds.Contains(ProfileSaveSystem.ChipFirewallPlating) ? 1 : 0);
            int profileMaxHp = Mathf.Clamp(5 + bonusHp, 1, 8);
            ui.progressText.text = $"{Mathf.Clamp(data.currentIntegrity, 0, profileMaxHp)}/{profileMaxHp}";
            ui.crystalText.text = Mathf.Max(0, data.crystals).ToString("N0");

            TimeSpan playTime = TimeSpan.FromSeconds(data.playTimeSeconds);
            ui.playTimeText.text = $"{(int)playTime.TotalHours}h {playTime.Minutes:D2}m";
            string location = string.IsNullOrWhiteSpace(data.lastLocation)
                ? "UNKNOWN"
                : data.lastLocation.ToUpperInvariant();
            ui.locationText.text = $"{visibleProfileNumber}. {location}";

            bool selected = selectedSlot == slotId;
            ui.frame.color = selected ? new Color(0.82f, 0.92f, 1f, 1f) : Color.white;
        }

        for (int visibleRow = 0; visibleRow < orderedSlotIds.Count; visibleRow++)
        {
            SetStackPosition(
                slots[visibleRow].button.GetComponent<RectTransform>(),
                visibleRow,
                Vector2.zero
            );
            SetStackPosition(
                slots[visibleRow].clearButton.GetComponent<RectTransform>(),
                visibleRow,
                new Vector2(
                    SelectProfileUIBuilder.ClearSaveOffsetX,
                    SelectProfileUIBuilder.ClearSaveOffsetY
                )
            );
        }

        bool showNewGame = hasEmptySlot;
        newGameButton.gameObject.SetActive(showNewGame);
        newGameButton.interactable = showNewGame;
        if (showNewGame)
        {
            SetStackPosition(
                newGameButton.GetComponent<RectTransform>(),
                orderedSlotIds.Count,
                Vector2.zero
            );
        }

        if (!hasEmptySlot)
            SetStatus("ALL PROFILE SLOTS ARE FULL.");
        else if (hasUnfinishedProfile)
            SetStatus("SELECT A PROFILE OR START NEW GAME.");
        else if (mode == ProfileSelectionMode.ContinueGame && !hasUnfinishedProfile)
            SetStatus("NO UNFINISHED PROFILES.");
        else
            SetStatus(string.Empty);

        SelectDefaultControl();
    }

    private void CreateNewGame()
    {
        if (isSceneTransitionPending)
            return;

        for (int slotId = 1; slotId <= ProfileSaveSystem.SlotCount; slotId++)
        {
            if (ProfileSaveSystem.Exists(slotId))
                continue;

            ProfileSaveSystem.Create(slotId);
            ProfileSaveSystem.SetActiveSlot(slotId);
            string startScene = IsSceneInBuildSettings(openingCutsceneScene)
                ? openingCutsceneScene
                : (IsSceneInBuildSettings(tutorialIntroScene) ? tutorialIntroScene : gameplayScene);
            QueueSceneLoad(startScene);
            return;
        }

        SetStatus("ALL PROFILE SLOTS ARE FULL.");
    }

    private static void SetStackPosition(RectTransform rect, int index, Vector2 offset)
    {
        SelectProfileUIBuilder.SetProfileStackPosition(rect, index, offset);
    }

    private static long GetProfileOrderTicks(ProfileData profile)
    {
        if (profile == null) return 0L;
        if (profile.lastPlayedUtcTicks > 0L) return profile.lastPlayedUtcTicks;
        return profile.createdUtcTicks;
    }

    private void OpenDeleteConfirmation(int slotId)
    {
        if (slotId < 1 || slotId > slots.Length || !ProfileSaveSystem.Exists(slotId))
            return;

        selectedSlot = slotId;
        pendingDeleteSlot = slotId;
        RefreshSlots();
        confirmationPanel.SetActive(true);
        SelectDefaultControl();
    }

    private void ConfirmDelete()
    {
        if (pendingDeleteSlot > 0 && ProfileSaveSystem.Exists(pendingDeleteSlot))
        {
            ProfileSaveSystem.Delete(pendingDeleteSlot);
            selectedSlot = 0;
            SetStatus("SAVE DELETED.");
        }

        pendingDeleteSlot = 0;
        confirmationPanel.SetActive(false);
        RefreshSlots();
        SelectDefaultControl();
    }

    private void CancelDelete()
    {
        pendingDeleteSlot = 0;
        confirmationPanel.SetActive(false);
        RefreshSlots();
        SelectDefaultControl();
    }

    private void BackToMainMenu()
    {
        QueueSceneLoad(mainMenuScene);
    }

    private void QueueSceneLoad(string sceneName)
    {
        if (isSceneTransitionPending)
            return;

        isSceneTransitionPending = true;
        StartCoroutine(LoadSceneAfterButtonClick(sceneName));
    }

    private IEnumerator LoadSceneAfterButtonClick(string sceneName)
    {
        if (
            audioManager != null &&
            audioManager.sfxSource != null &&
            audioManager.sfxSource.volume > 0f &&
            audioManager.buttonClick != null
        )
        {
            yield return new WaitForSecondsRealtime(audioManager.buttonClick.length);
        }

        isSceneTransitionPending = false;
        LoadScene(sceneName);
    }

    private bool IsSceneInBuildSettings(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
            return false;

        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            string path = SceneUtility.GetScenePathByBuildIndex(i);
            if (string.Equals(Path.GetFileNameWithoutExtension(path), sceneName, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private void LoadScene(string sceneName)
    {
        if (IsSceneInBuildSettings(sceneName))
        {
            SceneManager.LoadScene(sceneName);
            return;
        }

        SetStatus($"SCENE NOT FOUND IN BUILD SETTINGS: {sceneName}");
        Debug.LogError($"Scene is missing from Build Settings: {sceneName}", this);
    }

    private void SetStatus(string message)
    {
        if (statusText != null)
            statusText.text = message;
    }
}
