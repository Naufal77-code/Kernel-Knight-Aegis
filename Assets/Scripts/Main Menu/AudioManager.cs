using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class AudioManager : MonoBehaviour
{
    private const int GameplaySfxPoolSize = 12;
    private const float DefaultCrossfadeDuration = 0.4f;
    private const float BgmMasterHeadroom = 0.38f;

    public static AudioManager Instance { get; private set; }

    [Header("Audio Sources")]
    public AudioSource musicSource;
    public AudioSource sfxSource;
    public AudioSource loopSfxSource;

    [Header("Audio Clips")]
    public AudioClip backgroundMusic;
    public AudioClip buttonClick;

    [Header("Gameplay BGM")]
    public AudioClip citadelMusic;
    public AudioClip undergroundMusic;
    public AudioClip bossMusic;

    [Header("Player SFX")]
    public AudioClip slashSfx;
    public AudioClip pogoHitSfx;
    public AudioClip parryClangSfx;
    public AudioClip counterattackSfx;
    public AudioClip jumpSfx;
    public AudioClip landSfx;
    public AudioClip dashSfx;
    public AudioClip superJumpChargeSfx;
    public AudioClip superJumpLaunchSfx;
    public AudioClip healChannelSfx;
    public AudioClip healCompleteSfx;
    public AudioClip bitHurtSfx;
    public AudioClip bitDeathSfx;

    [Header("Enemy SFX")]
    public AudioClip enemyHitSfx;
    public AudioClip enemyDeathSfx;
    public AudioClip enemyTelegraphSfx;

    [Header("Boss SFX")]
    public AudioClip bossSlamSfx;
    public AudioClip bossEnergySfx;
    public AudioClip bossGuardSfx;

    private AudioSource[] gameplaySfxPool;
    private int gameplaySfxIndex;
    private float musicVolume = 1f;
    private float sfxVolume = 1f;
    private float currentLoopVolumeScale = 1f;
    private float musicFadeMultiplier = 1f;
    private bool isBossMusicActive;
    private Coroutine crossfadeRoutine;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void BootstrapOnLoad()
    {
        EnsureInstanceAndLoadClips();
    }

    public static void EnsureInstanceAndLoadClips()
    {
        if (Instance == null)
        {
            GameObject prefab = Resources.Load<GameObject>("AudioManager");
            if (prefab != null)
            {
                Instantiate(prefab);
            }
            else
            {
                GameObject go = new GameObject("AudioManager");
                go.AddComponent<AudioManager>();
            }
        }

        if (Instance == null)
            return;

        Instance.EnsureAudioSources();
        Instance.LoadSavedVolumes();
#if UNITY_EDITOR
        Instance.TryLoadMissingClipsInEditor();
#endif
        if (Instance.musicSource != null && !Instance.musicSource.isPlaying)
        {
            Instance.PlayMusicForScene(SceneManager.GetActiveScene().name, false);
        }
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

        EnsureAudioSources();
#if UNITY_EDITOR
        TryLoadMissingClipsInEditor();
#endif
        LoadSavedVolumes();

        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void Start()
    {
        EnsureAudioSources();
        LoadSavedVolumes();
        PlayMusicForScene(SceneManager.GetActiveScene().name, false);
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        if (Instance == this)
            Instance = null;
    }

    private void EnsureAudioSources()
    {
        if (musicSource == null)
        {
            musicSource = CreateChildAudioSource("MusicSource", true);
        }
        if (sfxSource == null)
        {
            sfxSource = CreateChildAudioSource("SFXSource", false);
        }
        if (loopSfxSource == null)
        {
            loopSfxSource = CreateChildAudioSource("LoopSFXSource", true);
        }

        if (gameplaySfxPool == null || gameplaySfxPool.Length != GameplaySfxPoolSize)
        {
            gameplaySfxPool = new AudioSource[GameplaySfxPoolSize];
            for (int i = 0; i < GameplaySfxPoolSize; i++)
            {
                Transform existing = transform.Find($"GameplaySFXSource_{i}");
                AudioSource src = existing != null ? existing.GetComponent<AudioSource>() : null;
                if (src == null)
                {
                    src = CreateChildAudioSource($"GameplaySFXSource_{i}", false);
                }
                gameplaySfxPool[i] = src;
            }
        }
    }

    private AudioSource CreateChildAudioSource(string childName, bool loop)
    {
        Transform existing = transform.Find(childName);
        GameObject child = existing != null ? existing.gameObject : new GameObject(childName);
        if (existing == null)
        {
            child.transform.SetParent(transform, false);
        }

        AudioSource src = child.GetComponent<AudioSource>();
        if (src == null)
        {
            src = child.AddComponent<AudioSource>();
        }

        src.playOnAwake = false;
        src.loop = loop;
        src.spatialBlend = 0f;
        return src;
    }

    private void LoadSavedVolumes()
    {
        float defaultMusic = musicSource != null ? musicSource.volume : 1f;
        float defaultSfx = sfxSource != null ? sfxSource.volume : 1f;

        musicVolume = PlayerPrefs.GetFloat(OptionsController.MusicVolumeKey, defaultMusic);
        sfxVolume = PlayerPrefs.GetFloat(OptionsController.SoundVolumeKey, defaultSfx);

        ApplyMusicVolume();
        ApplySfxVolume();
    }

    private void ApplyMusicVolume()
    {
        if (musicSource != null)
        {
            musicSource.volume = Mathf.Clamp01(musicVolume * musicFadeMultiplier * BgmMasterHeadroom);
        }
    }

    private void ApplySfxVolume()
    {
        if (sfxSource != null)
        {
            sfxSource.volume = sfxVolume;
        }
        if (loopSfxSource != null)
        {
            loopSfxSource.volume = sfxVolume * currentLoopVolumeScale;
        }
        if (gameplaySfxPool != null)
        {
            for (int i = 0; i < gameplaySfxPool.Length; i++)
            {
                if (gameplaySfxPool[i] != null)
                {
                    gameplaySfxPool[i].volume = sfxVolume;
                }
            }
        }
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode loadMode)
    {
        StopLoopSfx();
        isBossMusicActive = false;
        PlayMusicForScene(scene.name, true);
    }

    public AudioClip GetMusicClipForScene(string sceneName)
    {
        switch (sceneName)
        {
            case "MainMenu":
            case "SelectProfile":
                return backgroundMusic;
            case "OpeningCutscene":
                return citadelMusic != null ? citadelMusic : backgroundMusic;
            case "TutorialIntro":
                return null;
            case "Room1_AethelCitadel":
            case "Room2":
            case "SampleScene":
                return citadelMusic != null ? citadelMusic : backgroundMusic;
            case "Cavern1_Ethereal":
            case "Cavern2_GothicArena":
            case "Room3_Underground":
            case "Room4_DeepUnderground":
                return undergroundMusic != null ? undergroundMusic : (citadelMusic != null ? citadelMusic : backgroundMusic);
            default:
                return citadelMusic != null ? citadelMusic : backgroundMusic;
        }
    }

    public void PlayMusicForScene(string sceneName, bool crossfade = true)
    {
        if (isBossMusicActive)
            return;

        AudioClip targetClip = GetMusicClipForScene(sceneName);
        if (targetClip == null)
        {
            FadeOutAndStopMusic(crossfade ? DefaultCrossfadeDuration : 0f);
            return;
        }
        PlayMusicClip(targetClip, crossfade ? DefaultCrossfadeDuration : 0f);
    }

    public void FadeOutAndStopMusic(float duration = DefaultCrossfadeDuration)
    {
        EnsureAudioSources();
        if (musicSource == null)
            return;

        if (crossfadeRoutine != null)
        {
            StopCoroutine(crossfadeRoutine);
            crossfadeRoutine = null;
        }

        if (duration <= 0f || !musicSource.isPlaying)
        {
            musicSource.Stop();
            musicSource.clip = null;
            musicFadeMultiplier = 1f;
            ApplyMusicVolume();
            return;
        }

        crossfadeRoutine = StartCoroutine(FadeOutMusicRoutine(duration));
    }

    private IEnumerator FadeOutMusicRoutine(float duration)
    {
        float startFade = musicFadeMultiplier;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            musicFadeMultiplier = Mathf.Lerp(startFade, 0f, Mathf.Clamp01(elapsed / duration));
            ApplyMusicVolume();
            yield return null;
        }

        musicSource.Stop();
        musicSource.clip = null;
        musicFadeMultiplier = 1f;
        ApplyMusicVolume();
        crossfadeRoutine = null;
    }

    public void PlayBossMusic()
    {
        if (bossMusic == null)
            return;

        isBossMusicActive = true;
        PlayMusicClip(bossMusic, DefaultCrossfadeDuration);
    }

    public void ResumeSceneMusic()
    {
        isBossMusicActive = false;
        AudioClip targetClip = GetMusicClipForScene(SceneManager.GetActiveScene().name);
        PlayMusicClip(targetClip, DefaultCrossfadeDuration);
    }

    private void PlayMusicClip(AudioClip clip, float fadeDuration)
    {
        EnsureAudioSources();
        if (musicSource == null || clip == null)
            return;

        if (musicSource.clip == clip && musicSource.isPlaying)
        {
            if (crossfadeRoutine == null)
            {
                musicFadeMultiplier = 1f;
                ApplyMusicVolume();
            }
            return;
        }

        if (crossfadeRoutine != null)
        {
            StopCoroutine(crossfadeRoutine);
            crossfadeRoutine = null;
        }

        if (fadeDuration <= 0f || !musicSource.isPlaying)
        {
            musicSource.clip = clip;
            musicSource.loop = true;
            musicFadeMultiplier = 1f;
            ApplyMusicVolume();
            musicSource.Play();
            return;
        }

        crossfadeRoutine = StartCoroutine(CrossfadeMusicRoutine(clip, fadeDuration));
    }

    private IEnumerator CrossfadeMusicRoutine(AudioClip nextClip, float duration)
    {
        float halfDuration = Mathf.Max(0.05f, duration * 0.5f);
        float startFade = musicFadeMultiplier;

        float elapsed = 0f;
        while (elapsed < halfDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / halfDuration);
            musicFadeMultiplier = Mathf.Lerp(startFade, 0f, t);
            ApplyMusicVolume();
            yield return null;
        }

        musicSource.clip = nextClip;
        musicSource.loop = true;
        musicSource.Play();

        elapsed = 0f;
        while (elapsed < halfDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / halfDuration);
            musicFadeMultiplier = Mathf.Lerp(0f, 1f, t);
            ApplyMusicVolume();
            yield return null;
        }

        musicFadeMultiplier = 1f;
        ApplyMusicVolume();
        crossfadeRoutine = null;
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

    public void PlaySfx(AudioClip clip, float volumeScale = 1f, float pitchJitter = 0f)
    {
        if (clip == null)
            return;

        EnsureAudioSources();
        if (gameplaySfxPool == null || gameplaySfxPool.Length == 0)
            return;

        AudioSource src = null;
        for (int i = 0; i < gameplaySfxPool.Length; i++)
        {
            AudioSource candidate = gameplaySfxPool[i];
            if (candidate != null && !candidate.isPlaying)
            {
                src = candidate;
                break;
            }
        }

        if (src == null)
        {
            src = gameplaySfxPool[gameplaySfxIndex];
            gameplaySfxIndex = (gameplaySfxIndex + 1) % gameplaySfxPool.Length;
        }

        if (src == null)
            return;

        src.pitch = pitchJitter > 0f ? 1f + Random.Range(-pitchJitter, pitchJitter) : 1f;
        src.volume = sfxVolume;
        src.PlayOneShot(clip, Mathf.Max(0f, volumeScale));
    }

    public void PlaySfxAtWorldPosition(AudioClip clip, Vector3 worldPos, float maxDistance = 16f, float volumeScale = 1f, float pitchJitter = 0f)
    {
        if (clip == null)
            return;

        Camera cam = Camera.main;
        if (cam == null || maxDistance <= 0.01f)
        {
            PlaySfx(clip, volumeScale, pitchJitter);
            return;
        }

        float dist = Vector2.Distance(cam.transform.position, worldPos);
        if (dist >= maxDistance)
            return;

        float atten = Mathf.Clamp01(1f - (dist / maxDistance));
        PlaySfx(clip, volumeScale * atten * atten, pitchJitter);
    }

    public void PlayLoopSfx(AudioClip clip, float volumeScale = 1f)
    {
        if (clip == null)
            return;

        EnsureAudioSources();
        if (loopSfxSource == null)
            return;

        currentLoopVolumeScale = Mathf.Max(0f, volumeScale);
        loopSfxSource.volume = sfxVolume * currentLoopVolumeScale;

        if (loopSfxSource.clip == clip && loopSfxSource.isPlaying)
            return;

        loopSfxSource.clip = clip;
        loopSfxSource.loop = true;
        loopSfxSource.Play();
    }

    public void StopLoopSfx(AudioClip onlyIfClip = null)
    {
        if (loopSfxSource == null)
            return;

        if (onlyIfClip != null && loopSfxSource.clip != onlyIfClip)
            return;

        if (loopSfxSource.isPlaying)
        {
            loopSfxSource.Stop();
        }
        loopSfxSource.clip = null;
        currentLoopVolumeScale = 1f;
    }

    // Mengatur volume musik
    public void SetMusicVolume(float volume)
    {
        musicVolume = Mathf.Clamp01(volume);
        ApplyMusicVolume();
    }

    // Mengatur volume efek suara
    public void SetSFXVolume(float volume)
    {
        sfxVolume = Mathf.Clamp01(volume);
        ApplySfxVolume();
    }

#if UNITY_EDITOR
    private void TryLoadMissingClipsInEditor()
    {
        backgroundMusic = LoadIfNull(backgroundMusic, "Assets/Audio/Background Music/alex-morgan-fantasy-adventure.mp3");
        buttonClick = LoadIfNull(buttonClick, "Assets/Audio/Button Sound Effect/click-button.mp3");

        citadelMusic = LoadIfNull(citadelMusic, "Assets/Audio/BGM/BGM_Citadel.ogg");
        undergroundMusic = LoadIfNull(undergroundMusic, "Assets/Audio/BGM/BGM_Underground.ogg");
        bossMusic = LoadIfNull(bossMusic, "Assets/Audio/BGM/BGM_Boss_TrojanGoliath.ogg");

        slashSfx = LoadIfNull(slashSfx, "Assets/Audio/SFX/Player/SFX_Slash.wav");
        pogoHitSfx = LoadIfNull(pogoHitSfx, "Assets/Audio/SFX/Player/SFX_Pogo_Hit.ogg");
        parryClangSfx = LoadIfNull(parryClangSfx, "Assets/Audio/SFX/Player/SFX_Parry_Clang.ogg");
        counterattackSfx = LoadIfNull(counterattackSfx, "Assets/Audio/SFX/Player/SFX_Counterattack.wav");
        jumpSfx = LoadIfNull(jumpSfx, "Assets/Audio/SFX/Player/SFX_Jump.wav");
        landSfx = LoadIfNull(landSfx, "Assets/Audio/SFX/Player/SFX_Land.ogg");
        dashSfx = LoadIfNull(dashSfx, "Assets/Audio/SFX/Player/SFX_Dash.wav");
        superJumpChargeSfx = LoadIfNull(superJumpChargeSfx, "Assets/Audio/SFX/Player/SFX_SuperJump_Charge.ogg");
        superJumpLaunchSfx = LoadIfNull(superJumpLaunchSfx, "Assets/Audio/SFX/Player/SFX_SuperJump_Launch.wav");
        healChannelSfx = LoadIfNull(healChannelSfx, "Assets/Audio/SFX/Player/SFX_Heal_Channel.ogg");
        healCompleteSfx = LoadIfNull(healCompleteSfx, "Assets/Audio/SFX/Player/SFX_Heal_Complete.wav");
        bitHurtSfx = LoadIfNull(bitHurtSfx, "Assets/Audio/SFX/Player/SFX_Bit_Hurt.mp3");
        bitDeathSfx = LoadIfNull(bitDeathSfx, "Assets/Audio/SFX/Player/SFX_Bit_Death.ogg");

        enemyHitSfx = LoadIfNull(enemyHitSfx, "Assets/Audio/SFX/Enemies/SFX_Enemy_Hit.mp3");
        enemyDeathSfx = LoadIfNull(enemyDeathSfx, "Assets/Audio/SFX/Enemies/SFX_Enemy_Death.ogg");
        enemyTelegraphSfx = LoadIfNull(enemyTelegraphSfx, "Assets/Audio/SFX/Enemies/SFX_Enemy_Telegraph.wav");

        bossSlamSfx = LoadIfNull(bossSlamSfx, "Assets/Audio/SFX/Boss/SFX_Boss_Slam.ogg");
        bossEnergySfx = LoadIfNull(bossEnergySfx, "Assets/Audio/SFX/Boss/SFX_Boss_Energy.wav");
        bossGuardSfx = LoadIfNull(bossGuardSfx, "Assets/Audio/SFX/Boss/SFX_Boss_Guard.ogg");
    }

    private static AudioClip LoadIfNull(AudioClip current, string assetPath)
    {
        if (current != null)
            return current;
        return UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
    }
#endif
}
