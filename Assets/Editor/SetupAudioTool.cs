using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SetupAudioTool
{
    private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
    private const string ResourcesFolderPath = "Assets/Resources";
    private const string AudioManagerPrefabPath = "Assets/Resources/AudioManager.prefab";

    private static readonly (string fieldName, string assetPath)[] AudioClipBindings =
    {
        // Menu
        ("backgroundMusic", "Assets/Audio/Background Music/alex-morgan-fantasy-adventure.mp3"),
        ("buttonClick", "Assets/Audio/Button Sound Effect/click-button.mp3"),

        // Gameplay BGM
        ("citadelMusic", "Assets/Audio/BGM/BGM_Citadel.ogg"),
        ("undergroundMusic", "Assets/Audio/BGM/BGM_Underground.ogg"),
        ("bossMusic", "Assets/Audio/BGM/BGM_Boss_TrojanGoliath.ogg"),

        // Player SFX
        ("slashSfx", "Assets/Audio/SFX/Player/SFX_Slash.wav"),
        ("pogoHitSfx", "Assets/Audio/SFX/Player/SFX_Pogo_Hit.ogg"),
        ("parryClangSfx", "Assets/Audio/SFX/Player/SFX_Parry_Clang.ogg"),
        ("counterattackSfx", "Assets/Audio/SFX/Player/SFX_Counterattack.wav"),
        ("jumpSfx", "Assets/Audio/SFX/Player/SFX_Jump.wav"),
        ("landSfx", "Assets/Audio/SFX/Player/SFX_Land.ogg"),
        ("dashSfx", "Assets/Audio/SFX/Player/SFX_Dash.wav"),
        ("superJumpChargeSfx", "Assets/Audio/SFX/Player/SFX_SuperJump_Charge.ogg"),
        ("superJumpLaunchSfx", "Assets/Audio/SFX/Player/SFX_SuperJump_Launch.wav"),
        ("healChannelSfx", "Assets/Audio/SFX/Player/SFX_Heal_Channel.ogg"),
        ("healCompleteSfx", "Assets/Audio/SFX/Player/SFX_Heal_Complete.wav"),
        ("bitHurtSfx", "Assets/Audio/SFX/Player/SFX_Bit_Hurt.mp3"),
        ("bitDeathSfx", "Assets/Audio/SFX/Player/SFX_Bit_Death.ogg"),

        // Enemy SFX
        ("enemyHitSfx", "Assets/Audio/SFX/Enemies/SFX_Enemy_Hit.mp3"),
        ("enemyDeathSfx", "Assets/Audio/SFX/Enemies/SFX_Enemy_Death.ogg"),
        ("enemyTelegraphSfx", "Assets/Audio/SFX/Enemies/SFX_Enemy_Telegraph.wav"),

        // Boss SFX
        ("bossSlamSfx", "Assets/Audio/SFX/Boss/SFX_Boss_Slam.ogg"),
        ("bossEnergySfx", "Assets/Audio/SFX/Boss/SFX_Boss_Energy.wav"),
        ("bossGuardSfx", "Assets/Audio/SFX/Boss/SFX_Boss_Guard.ogg"),
    };

    private static readonly string[] BgmPaths =
    {
        "Assets/Audio/Background Music/alex-morgan-fantasy-adventure.mp3",
        "Assets/Audio/BGM/BGM_Citadel.ogg",
        "Assets/Audio/BGM/BGM_Underground.ogg",
        "Assets/Audio/BGM/BGM_Boss_TrojanGoliath.ogg",
    };

    private static readonly string[] SfxPaths =
    {
        "Assets/Audio/Button Sound Effect/click-button.mp3",
        "Assets/Audio/SFX/Player/SFX_Slash.wav",
        "Assets/Audio/SFX/Player/SFX_Pogo_Hit.ogg",
        "Assets/Audio/SFX/Player/SFX_Parry_Clang.ogg",
        "Assets/Audio/SFX/Player/SFX_Counterattack.wav",
        "Assets/Audio/SFX/Player/SFX_Jump.wav",
        "Assets/Audio/SFX/Player/SFX_Land.ogg",
        "Assets/Audio/SFX/Player/SFX_Dash.wav",
        "Assets/Audio/SFX/Player/SFX_SuperJump_Charge.ogg",
        "Assets/Audio/SFX/Player/SFX_SuperJump_Launch.wav",
        "Assets/Audio/SFX/Player/SFX_Heal_Channel.ogg",
        "Assets/Audio/SFX/Player/SFX_Heal_Complete.wav",
        "Assets/Audio/SFX/Player/SFX_Bit_Hurt.mp3",
        "Assets/Audio/SFX/Player/SFX_Bit_Death.ogg",
        "Assets/Audio/SFX/Enemies/SFX_Enemy_Hit.mp3",
        "Assets/Audio/SFX/Enemies/SFX_Enemy_Death.ogg",
        "Assets/Audio/SFX/Enemies/SFX_Enemy_Telegraph.wav",
        "Assets/Audio/SFX/Boss/SFX_Boss_Slam.ogg",
        "Assets/Audio/SFX/Boss/SFX_Boss_Energy.wav",
        "Assets/Audio/SFX/Boss/SFX_Boss_Guard.ogg",
    };

    [MenuItem("Tools/Kernel Knight/Setup Audio Clips")]
    public static void SetupAudioClips()
    {
        AssetDatabase.Refresh();

        int reimportedCount = 0;
        foreach (string path in BgmPaths)
        {
            if (ConfigureAudioImporter(path, AudioClipLoadType.Streaming, AudioCompressionFormat.Vorbis, 0.7f))
                reimportedCount++;
        }

        foreach (string path in SfxPaths)
        {
            if (ConfigureAudioImporter(path, AudioClipLoadType.DecompressOnLoad, AudioCompressionFormat.Vorbis, 0.85f))
                reimportedCount++;
        }

        List<string> missingClips = new List<string>();
        foreach (var binding in AudioClipBindings)
        {
            if (AssetDatabase.LoadAssetAtPath<AudioClip>(binding.assetPath) == null)
                missingClips.Add(binding.assetPath);
        }

        // Wire AudioManager in MainMenu.unity
        string previousScenePath = SceneManager.GetActiveScene().path;
        bool sceneWired = false;
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            Scene menuScene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            AudioManager menuAudio = Object.FindFirstObjectByType<AudioManager>(FindObjectsInactive.Include);
            if (menuAudio != null)
            {
                EnsureLoopSfxSourceOnObject(menuAudio);
                DisablePlayOnAwake(menuAudio.musicSource);
                DisablePlayOnAwake(menuAudio.sfxSource);
                DisablePlayOnAwake(menuAudio.loopSfxSource);
                AssignAllClips(menuAudio, missingClips);
                EditorSceneManager.MarkSceneDirty(menuScene);
                EditorSceneManager.SaveScene(menuScene);
                sceneWired = true;
            }
            else
            {
                Debug.LogError("[SetupAudioTool] AudioManager tidak ditemukan di MainMenu.unity.");
            }

            if (!string.IsNullOrEmpty(previousScenePath) && previousScenePath != MainMenuScenePath)
            {
                EditorSceneManager.OpenScene(previousScenePath, OpenSceneMode.Single);
            }
        }

        // Build / update Resources fallback prefab for direct-scene Play or standalone testing
        bool prefabCreated = CreateOrUpdateResourcesPrefab();

        AssetDatabase.SaveAssets();

        if (missingClips.Count > 0)
        {
            Debug.LogWarning($"[SetupAudioTool] {missingClips.Count} clip tidak ditemukan:\n- " + string.Join("\n- ", missingClips));
        }

        Debug.Log(
            $"[SetupAudioTool] Selesai! AudioImporter diperbarui: {reimportedCount} | " +
            $"MainMenu wired: {sceneWired} | Resources prefab updated: {prefabCreated} | " +
            $"Total bindings: {AudioClipBindings.Length - missingClips.Count}/{AudioClipBindings.Length}");
    }

    private static bool ConfigureAudioImporter(
        string assetPath,
        AudioClipLoadType loadType,
        AudioCompressionFormat compressionFormat,
        float quality)
    {
        AudioImporter importer = AssetImporter.GetAtPath(assetPath) as AudioImporter;
        if (importer == null)
        {
            Debug.LogWarning($"[SetupAudioTool] AudioImporter tidak ditemukan untuk: {assetPath}");
            return false;
        }

        AudioImporterSampleSettings settings = importer.defaultSampleSettings;
        bool changed = false;

        if (settings.loadType != loadType)
        {
            settings.loadType = loadType;
            changed = true;
        }
        if (settings.compressionFormat != compressionFormat)
        {
            settings.compressionFormat = compressionFormat;
            changed = true;
        }
        if (Mathf.Abs(settings.quality - quality) > 0.01f)
        {
            settings.quality = quality;
            changed = true;
        }

        if (changed)
        {
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }

        return changed;
    }

    private static void DisablePlayOnAwake(AudioSource source)
    {
        if (source == null)
            return;

        if (source.playOnAwake)
        {
            source.playOnAwake = false;
            EditorUtility.SetDirty(source);
        }
    }

    private static void EnsureLoopSfxSourceOnObject(AudioManager audioManager)
    {
        if (audioManager.loopSfxSource != null)
            return;

        Transform existing = audioManager.transform.Find("LoopSFXSource");
        GameObject child = existing != null ? existing.gameObject : new GameObject("LoopSFXSource");
        if (existing == null)
        {
            child.transform.SetParent(audioManager.transform, false);
        }

        AudioSource src = child.GetComponent<AudioSource>();
        if (src == null)
        {
            src = child.AddComponent<AudioSource>();
        }

        src.playOnAwake = false;
        src.loop = true;
        src.spatialBlend = 0f;

        SerializedObject so = new SerializedObject(audioManager);
        so.FindProperty("loopSfxSource").objectReferenceValue = src;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AssignAllClips(AudioManager audioManager, List<string> missingClips)
    {
        SerializedObject so = new SerializedObject(audioManager);
        foreach (var binding in AudioClipBindings)
        {
            SerializedProperty prop = so.FindProperty(binding.fieldName);
            if (prop == null)
            {
                Debug.LogWarning($"[SetupAudioTool] Field '{binding.fieldName}' tidak ditemukan pada AudioManager.");
                continue;
            }

            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(binding.assetPath);
            if (clip != null)
            {
                prop.objectReferenceValue = clip;
            }
            else if (missingClips != null && !missingClips.Contains(binding.assetPath))
            {
                missingClips.Add(binding.assetPath);
            }
        }

        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(audioManager);
    }

    private static bool CreateOrUpdateResourcesPrefab()
    {
        if (!AssetDatabase.IsValidFolder(ResourcesFolderPath))
        {
            AssetDatabase.CreateFolder("Assets", "Resources");
        }

        GameObject tempRoot = new GameObject("AudioManager");
        try
        {
            AudioManager manager = tempRoot.AddComponent<AudioManager>();

            AudioSource musicSrc = CreateChildSource(tempRoot.transform, "MusicSource", true);
            AudioSource sfxSrc = CreateChildSource(tempRoot.transform, "SFXSource", false);
            AudioSource loopSrc = CreateChildSource(tempRoot.transform, "LoopSFXSource", true);

            SerializedObject so = new SerializedObject(manager);
            so.FindProperty("musicSource").objectReferenceValue = musicSrc;
            so.FindProperty("sfxSource").objectReferenceValue = sfxSrc;
            so.FindProperty("loopSfxSource").objectReferenceValue = loopSrc;
            so.ApplyModifiedPropertiesWithoutUndo();

            AssignAllClips(manager, null);

            PrefabUtility.SaveAsPrefabAsset(tempRoot, AudioManagerPrefabPath, out bool success);
            return success;
        }
        finally
        {
            Object.DestroyImmediate(tempRoot);
        }
    }

    private static AudioSource CreateChildSource(Transform parent, string childName, bool loop)
    {
        GameObject child = new GameObject(childName);
        child.transform.SetParent(parent, false);
        AudioSource src = child.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = loop;
        src.spatialBlend = 0f;
        return src;
    }
}
