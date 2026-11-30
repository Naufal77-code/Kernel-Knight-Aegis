using UnityEngine;

public class AudioManager : MonoBehaviour
{
    [Header("Audio Sources")]
    public AudioSource musicSource;
    public AudioSource sfxSource;

    [Header("Audio Clips")]
    public AudioClip backgroundMusic;
    public AudioClip buttonClick;

    private void Start()
    {
        musicSource.volume = PlayerPrefs.GetFloat(OptionsController.MusicVolumeKey, musicSource.volume);
        sfxSource.volume = PlayerPrefs.GetFloat(OptionsController.SoundVolumeKey, sfxSource.volume);

        // Memutar musik background
        musicSource.clip = backgroundMusic;
        musicSource.loop = true;
        musicSource.Play();
    }

    // Memutar suara ketika tombol ditekan
    public void PlayButtonClick()
    {
        if (sfxSource == null || buttonClick == null)
        {
            Debug.LogError("AudioSource atau clip suara tombol belum diatur pada AudioManager.", this);
            return;
        }

        sfxSource.PlayOneShot(buttonClick, 1.5f);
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
