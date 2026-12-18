using System;
using System.Collections;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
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
    public string gameplayScene = "SampleScene";
    public string introDialogueScene = "IntroDialogue";

    private int selectedSlot;
    private int pendingDeleteSlot;
    private ProfileSelectionMode mode;
    private bool isSceneTransitionPending;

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

        for (int i = 0; i < slots.Length; i++)
        {
            int index = i;
            slots[i].button.onClick.AddListener(() => SelectSlot(index));
            slots[i].clearButton.onClick.AddListener(() => OpenDeleteConfirmation(index + 1));
        }

        newGameButton.onClick.AddListener(CreateNewGame);
        backButton.onClick.AddListener(BackToMainMenu);
        confirmYesButton.onClick.AddListener(ConfirmDelete);
        confirmCancelButton.onClick.AddListener(CancelDelete);

        confirmationPanel.SetActive(false);
        confirmationPanel.transform.SetAsLastSibling();
        RefreshSlots();
    }

    private void Update()
    {
        AnimateSelectedGlow();

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (!isSceneTransitionPending &&
            (confirmationPanel == null || !confirmationPanel.activeSelf) &&
            keyboard.xKey.wasPressedThisFrame)
            OpenDeleteConfirmation(selectedSlot);
    }

    private void AnimateSelectedGlow()
    {
        if (selectedSlot < 1 || selectedSlot > slots.Length)
            return;

        Image glow = slots[selectedSlot - 1].selectedGlow;
        if (glow == null || !glow.gameObject.activeSelf)
            return;

        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.4f);
        Color glowColor = Color.Lerp(
            new Color(0.08f, 0.68f, 1f),
            new Color(0.62f, 0.36f, 1f),
            pulse
        );
        glowColor.a = 0.25f + pulse * 0.2f;
        glow.color = glowColor;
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

        int slotId = index + 1;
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
        ProfileSaveSystem.SetActiveSlot(selectedSlot);

        string targetScene = (profile.hasGameplayState &&
                              !string.IsNullOrWhiteSpace(profile.lastSceneName) &&
                              IsSceneInBuildSettings(profile.lastSceneName))
            ? profile.lastSceneName
            : gameplayScene;
        QueueSceneLoad(targetScene);
    }

    private void RefreshSlots()
    {
        bool hasEmptySlot = false;
        bool hasUnfinishedProfile = false;
        ProfileData[] profiles = new ProfileData[slots.Length];
        int visibleProfileNumber = 0;

        for (int i = 0; i < slots.Length; i++)
        {
            int slotId = i + 1;
            ProfileSlotUI ui = slots[i];
            ProfileData data = ProfileSaveSystem.Exists(slotId)
                ? ProfileSaveSystem.Load(slotId)
                : null;
            profiles[i] = data;

            if (data == null)
            {
                hasEmptySlot = true;
                ui.button.gameObject.SetActive(false);
                ui.clearButton.gameObject.SetActive(false);
                ui.dataContent.SetActive(false);
                ui.selectedGlow.gameObject.SetActive(false);
                continue;
            }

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
            ui.progressText.text = data.totalSkull > 0
                ? $"{data.progress}/{data.totalSkull}"
                : data.progress.ToString("N0");
            ui.crystalText.text = data.crystals.ToString("N0");

            TimeSpan playTime = TimeSpan.FromSeconds(data.playTimeSeconds);
            ui.playTimeText.text = $"{(int)playTime.TotalHours}h {playTime.Minutes:D2}m";
            string location = string.IsNullOrWhiteSpace(data.lastLocation)
                ? "UNKNOWN"
                : data.lastLocation.ToUpperInvariant();
            ui.locationText.text = $"{visibleProfileNumber}. {location}";

            bool selected = selectedSlot == slotId;
            ui.frame.color = Color.white;
            ui.selectedGlow.gameObject.SetActive(selected);
        }

        int visibleRow = 0;
        for (int i = 0; i < profiles.Length; i++)
        {
            if (profiles[i] == null)
                continue;

            SetStackPosition(
                slots[i].button.GetComponent<RectTransform>(),
                visibleRow,
                Vector2.zero
            );
            SetStackPosition(
                slots[i].selectedGlow.rectTransform,
                visibleRow,
                Vector2.zero
            );
            SetStackPosition(
                slots[i].clearButton.GetComponent<RectTransform>(),
                visibleRow,
                new Vector2(
                    SelectProfileUIBuilder.ClearSaveOffsetX,
                    SelectProfileUIBuilder.ClearSaveOffsetY
                )
            );
            visibleRow++;
        }

        bool showNewGame = hasEmptySlot;
        newGameButton.gameObject.SetActive(showNewGame);
        newGameButton.interactable = showNewGame;
        if (showNewGame)
        {
            SetStackPosition(
                newGameButton.GetComponent<RectTransform>(),
                visibleRow,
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
            QueueSceneLoad(introDialogueScene);
            return;
        }

        SetStatus("ALL PROFILE SLOTS ARE FULL.");
    }

    private static void SetStackPosition(RectTransform rect, int index, Vector2 offset)
    {
        SelectProfileUIBuilder.SetProfileStackPosition(rect, index, offset);
    }

    private void OpenDeleteConfirmation(int slotId)
    {
        if (slotId < 1 || slotId > slots.Length || !ProfileSaveSystem.Exists(slotId))
            return;

        selectedSlot = slotId;
        pendingDeleteSlot = slotId;
        RefreshSlots();
        confirmationPanel.SetActive(true);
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
    }

    private void CancelDelete()
    {
        pendingDeleteSlot = 0;
        confirmationPanel.SetActive(false);
        RefreshSlots();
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
