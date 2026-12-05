using KernelKnight.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [Header("Menu References")]
    [SerializeField] private GameObject panelOptions;
    [SerializeField] private GameObject[] menuElementsHiddenInOptions;
    [SerializeField] private AudioManager audioManager;
    [SerializeField] private Button playButton;
    [SerializeField] private Sprite playButtonSprite;
    [SerializeField] private Sprite playMenuFrame;
    [SerializeField] private TMP_FontAsset menuFont;

    private GameObject playMenuOverlay;
    private Button continueGameButton;
    private TMP_Text continueGameLabel;

    private void Awake()
    {
        Screen.fullScreen = PlayerPrefs.GetInt(OptionsController.FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;
        SetOptionsPanelActive(false);
        ConfigurePlayButton();
        CreatePlayMenu();
    }

    private void Start()
    {
        if (AudioManager.Instance != null)
            audioManager = AudioManager.Instance;

        ConfigureButtonClickSounds();
    }

    public void OpenPlayMenu()
    {
        if (playMenuOverlay == null)
        {
            Debug.LogError("Frame Play belum diatur pada MainMenuController.", this);
            return;
        }

        SetOptionsPanelActive(false);
        RefreshContinueButton();
        playMenuOverlay.SetActive(true);
    }

    public void StartNewGame()
    {
        if (!ProfileSaveSystem.HasAnyProfile())
            ProfileSaveSystem.MigrateLegacySave();

        ProfileSelectionFlow.Open(ProfileSelectionMode.NewGame);
    }

    public void ContinueGame()
    {
        if (!ProfileSaveSystem.HasUnfinishedProfile() && !ProfileSaveSystem.MigrateLegacySave())
        {
            RefreshContinueButton();
            if (continueGameLabel != null)
                continueGameLabel.text = "NO UNFINISHED SAVE";
            return;
        }

        ProfileSelectionFlow.Open(ProfileSelectionMode.ContinueGame);
    }

    public void ClosePlayMenu()
    {
        if (playMenuOverlay != null)
        {
            playMenuOverlay.SetActive(false);
        }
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
        ClosePlayMenu();
        SetOptionsPanelActive(true);
    }

    public void BackToMenu()
    {
        SetOptionsPanelActive(false);
    }

    private void ConfigurePlayButton()
    {
        if (playButton == null || playButton.image == null || playButtonSprite == null || menuFont == null)
        {
            Debug.LogError("Button Play, sprite, atau font belum diatur pada MainMenuController.", this);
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

    private void CreatePlayMenu()
    {
        if (playMenuFrame == null || menuFont == null)
        {
            Debug.LogError("Frame Play atau font belum diatur pada MainMenuController.", this);
            return;
        }

        playMenuOverlay = new GameObject("PlayMenuOverlay", typeof(RectTransform), typeof(Image));
        playMenuOverlay.transform.SetParent(transform, false);

        RectTransform overlayRect = playMenuOverlay.GetComponent<RectTransform>();
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;

        Image overlayImage = playMenuOverlay.GetComponent<Image>();
        overlayImage.color = new Color(0f, 0f, 0f, 0.72f);
        overlayImage.raycastTarget = true;

        GameObject frameObject = new GameObject("PlayMenuFrame", typeof(RectTransform), typeof(Image));
        frameObject.transform.SetParent(playMenuOverlay.transform, false);

        RectTransform frameRect = frameObject.GetComponent<RectTransform>();
        frameRect.anchorMin = new Vector2(0.5f, 0.5f);
        frameRect.anchorMax = new Vector2(0.5f, 0.5f);
        frameRect.sizeDelta = new Vector2(1020f, 680f);

        Image frameImage = frameObject.GetComponent<Image>();
        frameImage.sprite = playMenuFrame;
        frameImage.preserveAspect = true;
        frameImage.raycastTarget = false;

        CreateMenuButton(frameRect, "StartGameButton", "START GAME", 77f, StartNewGame);
        continueGameButton = CreateMenuButton(frameRect, "ContinueGameButton", "CONTINUE GAME", -28f, ContinueGame);
        continueGameLabel = continueGameButton.GetComponentInChildren<TMP_Text>();
        CreateMenuButton(frameRect, "BackButton", "BACK", -133f, ClosePlayMenu);

        playMenuOverlay.SetActive(false);
    }

    private Button CreateMenuButton(RectTransform parent, string objectName, string label, float yPosition, UnityEngine.Events.UnityAction onClick)
    {
        GameObject buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);

        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0.5f, 0.5f);
        buttonRect.anchorMax = new Vector2(0.5f, 0.5f);
        buttonRect.anchoredPosition = new Vector2(0f, yPosition);
        buttonRect.sizeDelta = new Vector2(640f, 70f);

        Image buttonImage = buttonObject.GetComponent<Image>();
        buttonImage.color = new Color(0f, 0f, 0f, 0.01f);

        Button button = buttonObject.GetComponent<Button>();
        button.onClick.AddListener(onClick);

        TMP_Text buttonLabel = AddButtonLabel(button, label, 30);
        button.targetGraphic = buttonLabel;
        button.transition = Selectable.Transition.ColorTint;

        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.85f, 0.96f, 1f, 1f);
        colors.highlightedColor = new Color(0.3f, 1f, 1f, 1f);
        colors.pressedColor = new Color(0.75f, 0.4f, 1f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color(0.85f, 0.96f, 1f, 0.6f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.1f;
        button.colors = colors;

        return button;
    }

    private TMP_Text AddButtonLabel(Button button, string label, float fontSize)
    {
        GameObject labelObject = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(button.transform, false);

        RectTransform labelRect = labelObject.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(18f, 0f);
        labelRect.offsetMax = new Vector2(-18f, 0f);

        TMP_Text text = labelObject.GetComponent<TMP_Text>();
        text.font = menuFont;
        text.text = label;
        text.fontSize = fontSize;
        text.fontStyle = FontStyles.Bold;
        text.color = new Color(0.85f, 0.96f, 1f, 1f);
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return text;
    }

    private void RefreshContinueButton()
    {
        if (continueGameButton == null)
        {
            return;
        }

        bool hasSave = ProfileSaveSystem.HasUnfinishedProfile() ||
                       (!ProfileSaveSystem.HasAnyProfile() && ProfileSaveSystem.HasLegacySave);
        continueGameButton.interactable = hasSave;
        continueGameLabel.text = "CONTINUE GAME";
        continueGameLabel.color = hasSave
            ? new Color(0.85f, 0.96f, 1f, 1f)
            : new Color(0.85f, 0.96f, 1f, 0.75f);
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
    }
}
