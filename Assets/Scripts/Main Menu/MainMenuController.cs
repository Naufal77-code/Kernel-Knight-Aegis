using KernelKnight.Player;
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
    }
}
