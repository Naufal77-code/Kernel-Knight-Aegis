using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ProfileSaveSystem
{
    public const int SlotCount = 3;
    private const string ActiveSlotKey = "ActiveProfileSlot";
    private const string LegacySaveKey = "KernelKnightAegis.Save.v1";

    private static bool runtimeHasCheckpoint;
    private static string runtimeCheckpointScene = string.Empty;
    private static Vector3 runtimeCheckpointPosition;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRuntimeCheckpoint()
    {
        runtimeHasCheckpoint = false;
        runtimeCheckpointScene = string.Empty;
        runtimeCheckpointPosition = Vector3.zero;
    }

    [Serializable]
    private sealed class LegacySaveData
    {
        public string sceneName = string.Empty;
        public Vector3 playerPosition = Vector3.zero;
        public int currentIntegrity = 5;
        public float currentBuffer = 0f;
    }

    public static int ActiveSlot
    {
        get
        {
            int slotId = PlayerPrefs.GetInt(ActiveSlotKey, 0);
            return IsValidSlot(slotId) ? slotId : 0;
        }
    }

    public static bool HasLegacySave => PlayerPrefs.HasKey(LegacySaveKey);

    public static bool Exists(int slotId)
    {
        ValidateSlot(slotId);
        return File.Exists(GetPath(slotId));
    }

    public static bool HasAnyProfile()
    {
        for (int slotId = 1; slotId <= SlotCount; slotId++)
        {
            if (File.Exists(GetPath(slotId)))
                return true;
        }

        return false;
    }

    public static bool HasUnfinishedProfile()
    {
        for (int slotId = 1; slotId <= SlotCount; slotId++)
        {
            if (!Exists(slotId))
                continue;

            ProfileData profile = Load(slotId);
            if (profile != null && !profile.isCompleted)
                return true;
        }

        return false;
    }

    public static ProfileData Load(int slotId)
    {
        ValidateSlot(slotId);

        string path = GetPath(slotId);
        if (!File.Exists(path))
            return null;

        string json = File.ReadAllText(path);
        ProfileData data;
        try
        {
            data = JsonUtility.FromJson<ProfileData>(json);
        }
        catch (ArgumentException exception)
        {
            throw new InvalidDataException($"Profile slot {slotId} contains invalid JSON.", exception);
        }

        if (data == null || data.slotId != slotId)
            throw new InvalidDataException($"Profile slot {slotId} contains invalid profile data.");

        if (data.defeatedEnemyIds == null)
            data.defeatedEnemyIds = new List<string>();

        string resolvedLocation = !string.IsNullOrWhiteSpace(data.lastSceneName)
            ? GetLocationForScene(data.lastSceneName)
            : null;
        if (string.IsNullOrWhiteSpace(resolvedLocation) && !string.IsNullOrWhiteSpace(data.lastLocation))
        {
            resolvedLocation = GetLocationForScene(data.lastLocation) ?? data.lastLocation;
        }
        data.lastLocation = string.IsNullOrWhiteSpace(resolvedLocation) ? "UNKNOWN" : resolvedLocation;
        return data;
    }

    public static void Save(ProfileData data)
    {
        if (data == null)
            throw new ArgumentNullException(nameof(data));

        ValidateSlot(data.slotId);

        string path = GetPath(data.slotId);
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllText(path, JsonUtility.ToJson(data, true));
    }

    public static ProfileData Create(int slotId)
    {
        ValidateSlot(slotId);
        if (Exists(slotId))
            throw new InvalidOperationException($"Profile slot {slotId} is already occupied.");

        ProfileData data = new ProfileData
        {
            slotId = slotId,
            progress = 0,
            totalSkull = 0,
            crystals = 0,
            playTimeSeconds = 0f,
            lastLocation = "UNKNOWN",
            isCompleted = false,
            hasGameplayState = false,
            lastSceneName = "SampleScene",
            playerPosition = Vector3.zero,
            currentIntegrity = 5,
            currentBuffer = 0f,
            defeatedEnemyIds = new List<string>()
        };

        Save(data);
        return data;
    }

    public static void SaveGameplayState(
        int slotId,
        Vector3 playerPosition,
        int currentIntegrity,
        float currentBuffer,
        float elapsedSeconds
    )
    {
        ProfileData data = Load(slotId);
        if (data == null)
            throw new InvalidOperationException($"Cannot save gameplay state: profile slot {slotId} is empty.");

        string activeSceneName = SceneManager.GetActiveScene().name;
        data.hasGameplayState = true;
        if (!string.IsNullOrWhiteSpace(activeSceneName))
        {
            data.lastSceneName = activeSceneName;
        }
        data.playerPosition = playerPosition;
        data.currentIntegrity = currentIntegrity;
        data.currentBuffer = currentBuffer;
        data.playTimeSeconds += Mathf.Max(0f, elapsedSeconds);
        string currentLocation = GetLocationForScene(activeSceneName);
        if (currentLocation != null)
            data.lastLocation = currentLocation;
        Save(data);
    }

    public static void SaveCheckpoint(string sceneName, Vector3 position)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
            return;

        runtimeHasCheckpoint = true;
        runtimeCheckpointScene = sceneName;
        runtimeCheckpointPosition = position;

        int slotId = ActiveSlot;
        if (slotId == 0 || !Exists(slotId))
            return;

        ProfileData data = Load(slotId);
        if (data == null)
            return;

        data.hasCheckpoint = true;
        data.checkpointSceneName = sceneName;
        data.checkpointPosition = position;
        data.hasGameplayState = true;
        data.lastSceneName = sceneName;
        data.playerPosition = position;
        string currentLocation = GetLocationForScene(sceneName);
        if (currentLocation != null)
            data.lastLocation = currentLocation;
        Save(data);
    }

    public static bool TryGetCheckpoint(out string sceneName, out Vector3 position)
    {
        int slotId = ActiveSlot;
        if (slotId > 0 && Exists(slotId))
        {
            ProfileData data = Load(slotId);
            if (data != null && data.hasCheckpoint && !string.IsNullOrWhiteSpace(data.checkpointSceneName))
            {
                sceneName = data.checkpointSceneName;
                position = data.checkpointPosition;
                return true;
            }
        }

        if (runtimeHasCheckpoint && !string.IsNullOrWhiteSpace(runtimeCheckpointScene))
        {
            sceneName = runtimeCheckpointScene;
            position = runtimeCheckpointPosition;
            return true;
        }

        sceneName = string.Empty;
        position = Vector3.zero;
        return false;
    }

    public static bool IsEnemyDefeated(string enemyId)
    {
        if (string.IsNullOrWhiteSpace(enemyId))
            throw new ArgumentException("Enemy ID cannot be null or whitespace.", nameof(enemyId));

        int slotId = ActiveSlot;
        if (slotId == 0 || !Exists(slotId))
            return false;

        ProfileData profile = Load(slotId);
        return profile != null && profile.defeatedEnemyIds.Contains(enemyId);
    }

    public static bool RecordEnemyDefeated(string enemyId)
    {
        if (string.IsNullOrWhiteSpace(enemyId))
            throw new ArgumentException("Enemy ID cannot be null or whitespace.", nameof(enemyId));

        ProfileData profile = LoadActiveProfile();
        if (profile.defeatedEnemyIds.Contains(enemyId))
            return false;

        profile.defeatedEnemyIds.Add(enemyId);
        profile.progress++;
        Save(profile);
        return true;
    }

    public static void SetProgressTarget(int target)
    {
        if (target < 0)
            throw new ArgumentOutOfRangeException(nameof(target), target, "Progress target cannot be negative.");

        ProfileData profile = LoadActiveProfile();
        profile.totalSkull = target;
        Save(profile);
    }

    public static void AddCrystals(int amount)
    {
        if (amount < 0)
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "Crystal amount cannot be negative.");

        ProfileData profile = LoadActiveProfile();
        profile.crystals = checked(profile.crystals + amount);
        Save(profile);
    }

    public static bool TrySpendCrystals(int amount)
    {
        if (amount < 0)
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "Crystal cost cannot be negative.");

        ProfileData profile = LoadActiveProfile();
        if (profile.crystals < amount)
            return false;

        profile.crystals -= amount;
        Save(profile);
        return true;
    }

    public static void SetLastLocation(AegisLocation location)
    {
        ProfileData profile = LoadActiveProfile();
        profile.lastLocation = GetLocationName(location);
        Save(profile);
    }

    public static void MarkActiveProfileCompleted()
    {
        ProfileData profile = LoadActiveProfile();
        profile.isCompleted = true;
        Save(profile);
    }

    public static void SetActiveSlot(int slotId)
    {
        ValidateSlot(slotId);
        PlayerPrefs.SetInt(ActiveSlotKey, slotId);
        PlayerPrefs.Save();
    }

    public static void Delete(int slotId)
    {
        ValidateSlot(slotId);

        string path = GetPath(slotId);
        if (File.Exists(path))
            File.Delete(path);

        if (ActiveSlot == slotId)
        {
            PlayerPrefs.DeleteKey(ActiveSlotKey);
            PlayerPrefs.Save();
        }
    }

    public static bool MigrateLegacySave()
    {
        if (HasAnyProfile() || !HasLegacySave)
            return false;

        LegacySaveData legacyData;
        try
        {
            legacyData = JsonUtility.FromJson<LegacySaveData>(PlayerPrefs.GetString(LegacySaveKey));
        }
        catch (ArgumentException exception)
        {
            Debug.LogError($"Legacy save could not be migrated: {exception.Message}");
            return false;
        }

        if (legacyData == null ||
            string.IsNullOrWhiteSpace(legacyData.sceneName) ||
            legacyData.currentIntegrity < 1 ||
            legacyData.currentBuffer < 0f)
        {
            Debug.LogError("Legacy save is incomplete and was left untouched.");
            return false;
        }

        ProfileData profile = Create(1);
        profile.hasGameplayState = true;
        profile.lastSceneName = legacyData.sceneName;
        profile.playerPosition = legacyData.playerPosition;
        profile.currentIntegrity = legacyData.currentIntegrity;
        profile.currentBuffer = legacyData.currentBuffer;
        profile.lastLocation = GetLocationForScene(legacyData.sceneName) ?? "UNKNOWN";
        Save(profile);

        PlayerPrefs.DeleteKey(LegacySaveKey);
        PlayerPrefs.Save();
        return true;
    }

    private static ProfileData LoadActiveProfile()
    {
        int slotId = ActiveSlot;
        if (slotId == 0)
            throw new InvalidOperationException("There is no active profile.");

        ProfileData profile = Load(slotId);
        if (profile == null)
            throw new InvalidOperationException($"Active profile slot {slotId} is empty.");
        if (profile.isCompleted)
            throw new InvalidOperationException($"Active profile slot {slotId} is already completed.");

        return profile;
    }

    public static string GetLocationForScene(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
            return null;

        string normalizedName = sceneName.Replace(" ", string.Empty)
            .Replace("_", string.Empty)
            .ToLowerInvariant();

        return normalizedName switch
        {
            "samplescene" => GetLocationName(AegisLocation.AethelCitadel),
            "aethelcitadel" => GetLocationName(AegisLocation.AethelCitadel),
            "cavern1ethereal" => "ETHEREAL CAVERN",
            "etherealcavern" => "ETHEREAL CAVERN",
            "cavern2gothicarena" => "GOTHIC CRYSTAL ARENA",
            "gothiccrystalarena" => "GOTHIC CRYSTAL ARENA",
            "room2" => GetLocationName(AegisLocation.FirewallSpire),
            "firewallspire" => GetLocationName(AegisLocation.FirewallSpire),
            "room3underground" => GetLocationName(AegisLocation.DeepCacheCatacombs),
            "deepcachecatacombs" => GetLocationName(AegisLocation.DeepCacheCatacombs),
            "room4deepunderground" => GetLocationName(AegisLocation.CoreKernel),
            "corekernel" => GetLocationName(AegisLocation.CoreKernel),
            "ramwastes" => GetLocationName(AegisLocation.RamWastes),
            _ => null
        };
    }

    private static string GetLocationName(AegisLocation location)
    {
        return location switch
        {
            AegisLocation.AethelCitadel => "AETHEL CITADEL",
            AegisLocation.RamWastes => "RAM WASTES",
            AegisLocation.DeepCacheCatacombs => "DEEP CACHE CATACOMBS",
            AegisLocation.FirewallSpire => "FIREWALL SPIRE",
            AegisLocation.CoreKernel => "CORE KERNEL",
            _ => "UNKNOWN"
        };
    }

    private static string GetPath(int slotId)
    {
        return Path.Combine(Application.persistentDataPath, $"profile_{slotId}.json");
    }

    private static bool IsValidSlot(int slotId)
    {
        return slotId >= 1 && slotId <= SlotCount;
    }

    private static void ValidateSlot(int slotId)
    {
        if (!IsValidSlot(slotId))
            throw new ArgumentOutOfRangeException(nameof(slotId), slotId, $"Slot ID must be between 1 and {SlotCount}.");
    }
}
