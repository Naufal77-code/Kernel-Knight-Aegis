using UnityEngine;
using UnityEngine.SceneManagement;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Audio Sources")]
    public AudioSource musicSource;
    public AudioSource sfxSource;

    [Header("Audio Clips")]
    public AudioClip backgroundMusic;
    public AudioClip buttonClick;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void Start()
    {
        musicSource.volume = PlayerPrefs.GetFloat(OptionsController.MusicVolumeKey, musicSource.volume);
        sfxSource.volume = PlayerPrefs.GetFloat(OptionsController.SoundVolumeKey, sfxSource.volume);

        // Memutar musik background
        musicSource.clip = backgroundMusic;
        musicSource.loop = true;
        musicSource.Play();
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        if (Instance == this)
            Instance = null;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode loadMode)
    {
        if (scene.name != "MainMenu" && scene.name != "SelectProfile")
            Destroy(gameObject);
    }

    // Memutar suara ketika tombol ditekan
    public void PlayButtonClick()
    {
        if (sfxSource == null || buttonClick == null)
        {
            Debug.LogError("AudioSource atau clip suara tombol belum diatur pada AudioManager.", this);
            return;
        }

        sfxSource.PlayOneShot(buttonClick, 3f);
    }

    // Mengatur volume musik
    public void SetMusicVolume(float volume)
    {
        musicSource.volume = volume;
    }

    // Mengatur volume efek suara
    public void SetSFXVolume(float volume)
    {
        sfxSource.volume = volume;
    }
}
