using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class OptionsController : MonoBehaviour
{
    public const string MusicVolumeKey = "KernelKnightAegis.MusicVolume";
    public const string SoundVolumeKey = "KernelKnightAegis.SoundVolume";
    public const string FullscreenKey = "KernelKnightAegis.Fullscreen";

    [SerializeField] private AudioManager audioManager;
    [SerializeField] private Slider musicVolumeSlider;
    [SerializeField] private Slider soundVolumeSlider;
    [SerializeField] private Toggle fullscreenToggle;
    [SerializeField] private TMP_Text musicVolumeLabel;
    [SerializeField] private TMP_Text soundVolumeLabel;
    [SerializeField] private TMP_FontAsset optionsFont;

    private void Awake()
    {
        if (AudioManager.Instance != null)
            audioManager = AudioManager.Instance;

        if (audioManager == null || musicVolumeSlider == null || soundVolumeSlider == null ||
            fullscreenToggle == null || musicVolumeLabel == null || soundVolumeLabel == null || optionsFont == null)
        {
            Debug.LogError("Referensi panel Options belum lengkap.", this);
            return;
        }

        ConfigureLayout();
        ConfigureAudio();
        ConfigureFullscreen();
        CreateOptionsContent();
    }

    private void OnDisable()
    {
        PlayerPrefs.Save();
    }

    private void ConfigureLayout()
    {
        SetRect(musicVolumeLabel.rectTransform, new Vector2(-35f, 234f), new Vector2(400f, 34f));
        SetRect(musicVolumeSlider.GetComponent<RectTransform>(), new Vector2(0f, 195f), new Vector2(400f, 30f));
        SetRect(soundVolumeSlider.GetComponent<RectTransform>(), new Vector2(0f, 103f), new Vector2(400f, 30f));
        SetRect(soundVolumeLabel.rectTransform, new Vector2(-40f, 24.5f), new Vector2(400f, 34f));

        Transform backButton = transform.Find("Button_Back");
        if (backButton == null)
        {
            Debug.LogError("Tombol Back tidak ditemukan di panel Options.", this);
            return;
        }

        SetRect(backButton.GetComponent<RectTransform>(), new Vector2(0f, -318f), new Vector2(205f, 65f));
        Image backButtonImage = backButton.GetComponent<Image>();
        if (backButtonImage == null)
        {
            Debug.LogError("Komponen Image pada tombol Back tidak ditemukan.", this);
        }
        else
        {
            backButtonImage.preserveAspect = true;
        }

        ConfigureFullscreenLayout();
    }

    private void ConfigureFullscreenLayout()
    {
        SetRect(fullscreenToggle.GetComponent<RectTransform>(), new Vector2(2.5f, -16f), new Vector2(210f, 32f));

        Transform background = fullscreenToggle.transform.Find("Background");
        Transform label = fullscreenToggle.transform.Find("Label");
        Text labelText = label != null ? label.GetComponent<Text>() : null;
        if (background == null || labelText == null)
        {
            Debug.LogError("Background atau label Toggle Fullscreen tidak ditemukan.", this);
            return;
        }

        SetRect(background.GetComponent<RectTransform>(), new Vector2(-78f, 0f), new Vector2(20f, 20f));
        SetRect(label.GetComponent<RectTransform>(), new Vector2(20f, 0f), new Vector2(140f, 30f));
        labelText.alignment = TextAnchor.MiddleLeft;
        labelText.fontSize = 20;
    }

    private void ConfigureAudio()
    {
        float musicVolume = PlayerPrefs.GetFloat(MusicVolumeKey, 1f);
        float soundVolume = PlayerPrefs.GetFloat(SoundVolumeKey, 1f);

        musicVolumeSlider.SetValueWithoutNotify(musicVolume);
        soundVolumeSlider.SetValueWithoutNotify(soundVolume);
        audioManager.SetMusicVolume(musicVolume);
        audioManager.SetSFXVolume(soundVolume);

        musicVolumeSlider.onValueChanged.AddListener(SetMusicVolume);
        soundVolumeSlider.onValueChanged.AddListener(SetSoundVolume);

        musicVolumeLabel.text = "MUSIC";
        soundVolumeLabel.text = "SOUND EFFECTS";
        musicVolumeLabel.alignment = TextAlignmentOptions.Center;
        soundVolumeLabel.alignment = TextAlignmentOptions.Center;
        musicVolumeLabel.fontSize = 22f;
        soundVolumeLabel.fontSize = 22f;
        musicVolumeLabel.raycastTarget = false;
        soundVolumeLabel.raycastTarget = false;
    }

    private void ConfigureFullscreen()
    {
        bool isFullscreen = PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;
        fullscreenToggle.SetIsOnWithoutNotify(isFullscreen);
        Screen.fullScreen = isFullscreen;
        fullscreenToggle.onValueChanged.AddListener(SetFullscreen);
    }

    private void CreateOptionsContent()
    {
        CreateSectionLabel("AudioHeading", "AUDIO", new Vector2(0f, 280f), 30f);
        CreateSectionLabel("DisplayHeading", "DISPLAY", new Vector2(0f, 28f), 30f);
        CreateSectionLabel("KeyboardHeading", "KEYBOARD", new Vector2(0f, -94f), 30f);

        CreateSectionLabel(
            "KeyboardControls",
            "MOVE  W/A/S/D or Arrows\nJUMP  Space\nATTACK  J/X/Z/Enter or Click\nDASH  Shift\nPARRY  F\nHEAL  E/Q\nSUPER JUMP  C / Down + Space\nRESPAWN  R (after defeat)\nPAUSE / SETTINGS  Esc",
            new Vector2(0f, -205f),
            15f,
            new Vector2(470f, 180f));
    }

    private void SetMusicVolume(float volume)
    {
        audioManager.SetMusicVolume(volume);
        PlayerPrefs.SetFloat(MusicVolumeKey, volume);
    }

    private void SetSoundVolume(float volume)
    {
        audioManager.SetSFXVolume(volume);
        PlayerPrefs.SetFloat(SoundVolumeKey, volume);
    }

    private void SetFullscreen(bool isFullscreen)
    {
        Screen.fullScreen = isFullscreen;
        PlayerPrefs.SetInt(FullscreenKey, isFullscreen ? 1 : 0);
    }

    private void CreateSectionLabel(string objectName, string label, Vector2 position, float fontSize, Vector2? size = null)
    {
        GameObject labelObject = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(transform, false);

        RectTransform labelRect = labelObject.GetComponent<RectTransform>();
        labelRect.anchorMin = new Vector2(0.5f, 0.5f);
        labelRect.anchorMax = new Vector2(0.5f, 0.5f);
        labelRect.anchoredPosition = position;
        labelRect.sizeDelta = size ?? new Vector2(460f, 40f);

        TMP_Text text = labelObject.GetComponent<TMP_Text>();
        text.font = optionsFont;
        text.text = label;
        text.fontSize = fontSize;
        text.fontStyle = FontStyles.Bold;
        text.color = new Color(0.85f, 0.96f, 1f, 1f);
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
    }

    private static void SetRect(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}
