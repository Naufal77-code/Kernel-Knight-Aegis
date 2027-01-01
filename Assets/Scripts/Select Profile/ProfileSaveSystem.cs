using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ProfileSaveSystem
{
    public static event Action<int> DefeatedEnemyCountChanged;
    public static event Action<int> DataBytesChanged;
    public static event Action ProgressionChanged;

    public const int SlotCount = 3;
    public const int MaxEquippedChips = 2;
    public const int MaxIntegrityUpgradeLevel = 2;
    public const int MaxDamageUpgradeLevel = 3;
    public const float NormalBufferMax = 100f;
    public const float CrackedBufferMax = 66f;

    public const string ChipOverclockCore = "overclock_core";
    public const string ChipFirewallPlating = "firewall_plating";
    public const string ChipPacketLeech = "packet_leech";
    public const string ChipSwiftHop = "swift_hop";

    public const string KeyFirewall = "firewall_key";
    public const string KeyCatacomb = "catacomb_key";
    public const string KeyKernel = "kernel_key";

    private static readonly int[] IntegrityUpgradeCosts = { 80, 160 };
    private static readonly int[] DamageUpgradeCosts = { 60, 120, 200 };

    private const string ActiveSlotKey = "ActiveProfileSlot";
    private const string LegacySaveKey = "KernelKnightAegis.Save.v1";
    private const string UnprofiledEnemyKeyPrefix = "KernelKnightAegis.DefeatedEnemy.Unprofiled.";

    private static bool runtimeHasCheckpoint;
    private static string runtimeCheckpointScene = string.Empty;
    private static Vector3 runtimeCheckpointPosition;
    private static bool runtimeIntroDialogueCompleted;
    private static bool runtimeOpeningCutsceneCompleted;
    private static bool runtimeTutorialCompleted;

    // Runtime fallback storage when playing a scene directly in Editor without selecting a profile slot
    private static int runtimeDataBytes;
    private static readonly HashSet<string> runtimeCollectedWorldItems = new HashSet<string>();
    private static readonly HashSet<string> runtimeBackupKeys = new HashSet<string>();
    private static readonly HashSet<string> runtimeUnlockedChips = new HashSet<string>();
    private static readonly List<string> runtimeEquippedChips = new List<string>();
    private static int runtimeIntegrityUpgradeLevel;
    private static int runtimeDamageUpgradeLevel;
    private static bool runtimeHasDataLeak;
    private static int runtimeDataLeakAmount;
    private static string runtimeDataLeakScene = string.Empty;
    private static Vector3 runtimeDataLeakPos;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRuntimeCheckpoint()
    {
        runtimeHasCheckpoint = false;
        runtimeCheckpointScene = string.Empty;
        runtimeCheckpointPosition = Vector3.zero;
        runtimeIntroDialogueCompleted = false;
        runtimeOpeningCutsceneCompleted = false;
        runtimeTutorialCompleted = false;
        runtimeDataBytes = 0;
        runtimeCollectedWorldItems.Clear();
        runtimeBackupKeys.Clear();
        runtimeUnlockedChips.Clear();
        runtimeEquippedChips.Clear();
        runtimeIntegrityUpgradeLevel = 0;
        runtimeDamageUpgradeLevel = 0;
        runtimeHasDataLeak = false;
        runtimeDataLeakAmount = 0;
        runtimeDataLeakScene = string.Empty;
        runtimeDataLeakPos = Vector3.zero;
        DataBytesChanged = null;
        ProgressionChanged = null;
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

    public static bool IsPlayableGameplayScene(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
            return false;

        return !string.Equals(sceneName, "MainMenu", StringComparison.OrdinalIgnoreCase) &&
               !string.Equals(sceneName, "SelectProfile", StringComparison.OrdinalIgnoreCase) &&
               !string.Equals(sceneName, "OpeningCutscene", StringComparison.OrdinalIgnoreCase) &&
               !string.Equals(sceneName, "TutorialIntro", StringComparison.OrdinalIgnoreCase);
    }

    private static string ResolveSceneFromLocation(string location)
    {
        if (string.IsNullOrWhiteSpace(location))
            return "Room1_AethelCitadel";

        return location.Trim().ToUpperInvariant() switch
        {
            "CORE KERNEL" => "Room4_DeepUnderground",
            "DEEP CACHE CATACOMBS" => "Room3_Underground",
            "FIREWALL SPIRE" => "Room2",
            "CATHEDRAL GATE" => "IntroDialogue",
            "GOTHIC CRYSTAL ARENA" => "Cavern2_GothicArena",
            "ETHEREAL CAVERN" => "Cavern1_Ethereal",
            _ => "Room1_AethelCitadel"
        };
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
        if (data.collectedWorldItemIds == null)
            data.collectedWorldItemIds = new List<string>();
        if (data.collectedBackupKeys == null)
            data.collectedBackupKeys = new List<string>();
        if (data.unlockedChipIds == null)
            data.unlockedChipIds = new List<string>();
        if (data.equippedChipIds == null)
            data.equippedChipIds = new List<string>();

        if (string.Equals(data.lastSceneName, "SampleScene", StringComparison.OrdinalIgnoreCase))
        {
            data.lastSceneName = "Room1_AethelCitadel";
        }

        if (!IsPlayableGameplayScene(data.lastSceneName))
        {
            if (data.hasCheckpoint && IsPlayableGameplayScene(data.checkpointSceneName))
            {
                data.lastSceneName = data.checkpointSceneName;
                data.playerPosition = data.checkpointPosition;
                data.hasGameplayState = true;
            }
            else
            {
                data.lastSceneName = ResolveSceneFromLocation(data.lastLocation);
                data.playerPosition = Vector3.zero;
                data.hasGameplayState = false;
            }
        }

        if (data.hasDataLeak && !IsPlayableGameplayScene(data.dataLeakSceneName))
        {
            data.hasDataLeak = false;
            data.dataLeakAmount = 0;
            data.dataLeakSceneName = string.Empty;
            data.dataLeakPosition = Vector3.zero;
        }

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
            createdUtcTicks = DateTime.UtcNow.Ticks,
            lastPlayedUtcTicks = DateTime.UtcNow.Ticks,
            progress = 0,
            totalSkull = 0,
            crystals = 0,
            playTimeSeconds = 0f,
            lastLocation = GetLocationName(AegisLocation.AethelCitadel),
            isCompleted = false,
            hasGameplayState = false,
            lastSceneName = "Room1_AethelCitadel",
            playerPosition = Vector3.zero,
            currentIntegrity = 5,
            currentBuffer = 0f,
            hasCompletedIntroDialogue = false,
            hasCompletedOpeningCutscene = false,
            hasCompletedTutorial = false,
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
        string activeSceneName = SceneManager.GetActiveScene().name;
        if (!IsPlayableGameplayScene(activeSceneName))
            return;

        ProfileData data = Load(slotId);
        if (data == null)
            throw new InvalidOperationException($"Cannot save gameplay state: profile slot {slotId} is empty.");

        data.hasGameplayState = true;
        if (!string.IsNullOrWhiteSpace(activeSceneName))
        {
            data.lastSceneName = activeSceneName;
        }
        data.playerPosition = playerPosition;
        data.currentIntegrity = currentIntegrity;
        data.currentBuffer = currentBuffer;
        data.playTimeSeconds += Mathf.Max(0f, elapsedSeconds);
        data.lastPlayedUtcTicks = DateTime.UtcNow.Ticks;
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

    public static bool IsIntroDialogueCompleted()
    {
        int slotId = ActiveSlot;
        if (slotId > 0 && Exists(slotId))
        {
            ProfileData data = Load(slotId);
            if (data != null && data.hasCompletedIntroDialogue)
                return true;
        }

        return runtimeIntroDialogueCompleted;
    }

    public static void MarkIntroDialogueCompleted()
    {
        runtimeIntroDialogueCompleted = true;

        int slotId = ActiveSlot;
        if (slotId == 0 || !Exists(slotId))
            return;

        ProfileData data = Load(slotId);
        if (data == null || data.hasCompletedIntroDialogue)
            return;

        data.hasCompletedIntroDialogue = true;
        Save(data);
    }

    public static bool IsOpeningCutsceneCompleted()
    {
        int slotId = ActiveSlot;
        if (slotId > 0 && Exists(slotId))
        {
            ProfileData data = Load(slotId);
            if (data != null && (data.hasCompletedOpeningCutscene || data.hasCompletedTutorial))
                return true;
        }

        return runtimeOpeningCutsceneCompleted;
    }

    public static void MarkOpeningCutsceneCompleted()
    {
        runtimeOpeningCutsceneCompleted = true;

        int slotId = ActiveSlot;
        if (slotId == 0 || !Exists(slotId))
            return;

        ProfileData data = Load(slotId);
        if (data == null || data.hasCompletedOpeningCutscene)
            return;

        data.hasCompletedOpeningCutscene = true;
        Save(data);
    }

    public static bool IsTutorialCompleted()
    {
        int slotId = ActiveSlot;
        if (slotId > 0 && Exists(slotId))
        {
            ProfileData data = Load(slotId);
            if (data != null && data.hasCompletedTutorial)
                return true;
        }

        return runtimeTutorialCompleted;
    }

    public static void MarkTutorialCompleted()
    {
        runtimeTutorialCompleted = true;

        int slotId = ActiveSlot;
        if (slotId == 0 || !Exists(slotId))
            return;

        ProfileData data = Load(slotId);
        if (data == null || data.hasCompletedTutorial)
            return;

        data.hasCompletedTutorial = true;
        Save(data);
    }

    public static bool IsEnemyDefeated(string enemyId)
    {
        if (string.IsNullOrWhiteSpace(enemyId))
            throw new ArgumentException("Enemy ID cannot be null or whitespace.", nameof(enemyId));

        int slotId = ActiveSlot;
        if (slotId == 0 || !Exists(slotId))
            return PlayerPrefs.GetInt(GetUnprofiledEnemyKey(enemyId), 0) == 1;

        ProfileData profile = Load(slotId);
        return profile != null && profile.defeatedEnemyIds.Contains(enemyId);
    }

    public static bool RecordEnemyDefeated(string enemyId)
    {
        if (string.IsNullOrWhiteSpace(enemyId))
            throw new ArgumentException("Enemy ID cannot be null or whitespace.", nameof(enemyId));

        int slotId = ActiveSlot;
        if (slotId == 0 || !Exists(slotId))
        {
            string key = GetUnprofiledEnemyKey(enemyId);
            if (PlayerPrefs.GetInt(key, 0) == 1)
                return false;

            PlayerPrefs.SetInt(key, 1);
            PlayerPrefs.Save();
            return true;
        }

        ProfileData profile = LoadActiveProfile();
        if (profile.defeatedEnemyIds.Contains(enemyId))
            return false;

        profile.defeatedEnemyIds.Add(enemyId);
        profile.progress++;
        Save(profile);
        DefeatedEnemyCountChanged?.Invoke(profile.progress);
        return true;
    }

    private static string GetUnprofiledEnemyKey(string enemyId)
    {
        return UnprofiledEnemyKeyPrefix + enemyId;
    }

    public static int GetDefeatedEnemyCount()
    {
        int slotId = ActiveSlot;
        if (slotId == 0 || !Exists(slotId))
            return 0;

        ProfileData profile = Load(slotId);
        return profile != null ? profile.progress : 0;
    }

    public static void SetProgressTarget(int target)
    {
        if (target < 0)
            throw new ArgumentOutOfRangeException(nameof(target), target, "Progress target cannot be negative.");

        ProfileData profile = LoadActiveProfile();
        profile.totalSkull = target;
        Save(profile);
    }

    public static void MarkPlayed(int slotId)
    {
        ProfileData profile = Load(slotId);
        if (profile == null)
            throw new InvalidOperationException($"Cannot mark profile as played: profile slot {slotId} is empty.");

        long now = DateTime.UtcNow.Ticks;
        if (profile.createdUtcTicks <= 0L)
            profile.createdUtcTicks = now;
        profile.lastPlayedUtcTicks = now;
        Save(profile);
    }

    public static void AddCrystals(int amount)
    {
        AddDataBytes(amount);
    }

    public static bool TrySpendCrystals(int amount)
    {
        return TrySpendDataBytes(amount);
    }

    public static int GetDataBytes()
    {
        int slotId = ActiveSlot;
        if (slotId > 0 && Exists(slotId))
        {
            ProfileData profile = Load(slotId);
            return profile != null ? Mathf.Max(0, profile.crystals) : 0;
        }
        return Mathf.Max(0, runtimeDataBytes);
    }

    public static void AddDataBytes(int amount)
    {
        if (amount <= 0) return;

        int slotId = ActiveSlot;
        int newTotal;
        if (slotId > 0 && Exists(slotId))
        {
            ProfileData profile = Load(slotId);
            if (profile == null) return;
            profile.crystals = Mathf.Max(0, profile.crystals) + amount;
            newTotal = profile.crystals;
            Save(profile);
        }
        else
        {
            runtimeDataBytes = Mathf.Max(0, runtimeDataBytes) + amount;
            newTotal = runtimeDataBytes;
        }

        DataBytesChanged?.Invoke(newTotal);
    }

    public static bool TrySpendDataBytes(int amount)
    {
        if (amount < 0) return false;
        if (amount == 0) return true;

        int slotId = ActiveSlot;
        int newTotal;
        if (slotId > 0 && Exists(slotId))
        {
            ProfileData profile = Load(slotId);
            if (profile == null || profile.crystals < amount) return false;
            profile.crystals -= amount;
            newTotal = profile.crystals;
            Save(profile);
        }
        else
        {
            if (runtimeDataBytes < amount) return false;
            runtimeDataBytes -= amount;
            newTotal = runtimeDataBytes;
        }

        DataBytesChanged?.Invoke(newTotal);
        return true;
    }

    public static bool IsWorldItemCollected(string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId)) return false;

        int slotId = ActiveSlot;
        if (slotId > 0 && Exists(slotId))
        {
            ProfileData profile = Load(slotId);
            return profile != null && profile.collectedWorldItemIds.Contains(itemId);
        }
        return runtimeCollectedWorldItems.Contains(itemId);
    }

    public static bool MarkWorldItemCollected(string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId)) return false;

        int slotId = ActiveSlot;
        if (slotId > 0 && Exists(slotId))
        {
            ProfileData profile = Load(slotId);
            if (profile == null || profile.collectedWorldItemIds.Contains(itemId)) return false;
            profile.collectedWorldItemIds.Add(itemId);
            Save(profile);
            return true;
        }
        return runtimeCollectedWorldItems.Add(itemId);
    }

    public static bool HasBackupKey(string keyId)
    {
        if (string.IsNullOrWhiteSpace(keyId)) return false;

        int slotId = ActiveSlot;
        if (slotId > 0 && Exists(slotId))
        {
            ProfileData profile = Load(slotId);
            return profile != null && profile.collectedBackupKeys.Contains(keyId);
        }
        return runtimeBackupKeys.Contains(keyId);
    }

    public static int GetCollectedBackupKeyCount()
    {
        int slotId = ActiveSlot;
        if (slotId > 0 && Exists(slotId))
        {
            ProfileData profile = Load(slotId);
            return profile != null ? profile.collectedBackupKeys.Count : 0;
        }
        return runtimeBackupKeys.Count;
    }

    public static bool CollectBackupKey(string keyId)
    {
        if (string.IsNullOrWhiteSpace(keyId)) return false;

        bool added;
        int slotId = ActiveSlot;
        if (slotId > 0 && Exists(slotId))
        {
            ProfileData profile = Load(slotId);
            if (profile == null || profile.collectedBackupKeys.Contains(keyId)) return false;
            profile.collectedBackupKeys.Add(keyId);
            Save(profile);
            added = true;
        }
        else
        {
            added = runtimeBackupKeys.Add(keyId);
        }

        if (added) ProgressionChanged?.Invoke();
        return added;
    }

    public static bool IsChipUnlocked(string chipId)
    {
        if (string.IsNullOrWhiteSpace(chipId)) return false;

        int slotId = ActiveSlot;
        if (slotId > 0 && Exists(slotId))
        {
            ProfileData profile = Load(slotId);
            return profile != null && profile.unlockedChipIds.Contains(chipId);
        }
        return runtimeUnlockedChips.Contains(chipId);
    }

    public static bool UnlockChip(string chipId)
    {
        if (string.IsNullOrWhiteSpace(chipId)) return false;

        bool added;
        int slotId = ActiveSlot;
        if (slotId > 0 && Exists(slotId))
        {
            ProfileData profile = Load(slotId);
            if (profile == null || profile.unlockedChipIds.Contains(chipId)) return false;
            profile.unlockedChipIds.Add(chipId);
            Save(profile);
            added = true;
        }
        else
        {
            added = runtimeUnlockedChips.Add(chipId);
        }

        if (added) ProgressionChanged?.Invoke();
        return added;
    }

    public static bool IsChipEquipped(string chipId)
    {
        if (string.IsNullOrWhiteSpace(chipId)) return false;

        int slotId = ActiveSlot;
        if (slotId > 0 && Exists(slotId))
        {
            ProfileData profile = Load(slotId);
            return profile != null && profile.equippedChipIds.Contains(chipId);
        }
        return runtimeEquippedChips.Contains(chipId);
    }

    public static int GetEquippedChipCount()
    {
        int slotId = ActiveSlot;
        if (slotId > 0 && Exists(slotId))
        {
            ProfileData profile = Load(slotId);
            return profile != null ? profile.equippedChipIds.Count : 0;
        }
        return runtimeEquippedChips.Count;
    }

    public static bool ToggleEquipChip(string chipId)
    {
        if (string.IsNullOrWhiteSpace(chipId) || !IsChipUnlocked(chipId)) return false;

        int slotId = ActiveSlot;
        if (slotId > 0 && Exists(slotId))
        {
            ProfileData profile = Load(slotId);
            if (profile == null) return false;
            if (profile.equippedChipIds.Contains(chipId))
            {
                profile.equippedChipIds.Remove(chipId);
            }
            else
            {
                if (profile.equippedChipIds.Count >= MaxEquippedChips) return false;
                profile.equippedChipIds.Add(chipId);
            }
            Save(profile);
        }
        else
        {
            if (runtimeEquippedChips.Contains(chipId))
            {
                runtimeEquippedChips.Remove(chipId);
            }
            else
            {
                if (runtimeEquippedChips.Count >= MaxEquippedChips) return false;
                runtimeEquippedChips.Add(chipId);
            }
        }

        ProgressionChanged?.Invoke();
        return true;
    }

    public static int GetIntegrityUpgradeLevel()
    {
        int slotId = ActiveSlot;
        if (slotId > 0 && Exists(slotId))
        {
            ProfileData profile = Load(slotId);
            return profile != null ? Mathf.Clamp(profile.integrityUpgradeLevel, 0, MaxIntegrityUpgradeLevel) : 0;
        }
        return Mathf.Clamp(runtimeIntegrityUpgradeLevel, 0, MaxIntegrityUpgradeLevel);
    }

    public static int GetNextIntegrityUpgradeCost()
    {
        int lv = GetIntegrityUpgradeLevel();
        return lv < IntegrityUpgradeCosts.Length ? IntegrityUpgradeCosts[lv] : -1;
    }

    public static bool TryPurchaseIntegrityUpgrade()
    {
        int cost = GetNextIntegrityUpgradeCost();
        if (cost < 0 || !TrySpendDataBytes(cost)) return false;

        int slotId = ActiveSlot;
        if (slotId > 0 && Exists(slotId))
        {
            ProfileData profile = Load(slotId);
            if (profile == null) return false;
            profile.integrityUpgradeLevel = Mathf.Min(MaxIntegrityUpgradeLevel, profile.integrityUpgradeLevel + 1);
            Save(profile);
        }
        else
        {
            runtimeIntegrityUpgradeLevel = Mathf.Min(MaxIntegrityUpgradeLevel, runtimeIntegrityUpgradeLevel + 1);
        }

        ProgressionChanged?.Invoke();
        return true;
    }

    public static int GetDamageUpgradeLevel()
    {
        int slotId = ActiveSlot;
        if (slotId > 0 && Exists(slotId))
        {
            ProfileData profile = Load(slotId);
            return profile != null ? Mathf.Clamp(profile.damageUpgradeLevel, 0, MaxDamageUpgradeLevel) : 0;
        }
        return Mathf.Clamp(runtimeDamageUpgradeLevel, 0, MaxDamageUpgradeLevel);
    }

    public static int GetNextDamageUpgradeCost()
    {
        int lv = GetDamageUpgradeLevel();
        return lv < DamageUpgradeCosts.Length ? DamageUpgradeCosts[lv] : -1;
    }

    public static bool TryPurchaseDamageUpgrade()
    {
        int cost = GetNextDamageUpgradeCost();
        if (cost < 0 || !TrySpendDataBytes(cost)) return false;

        int slotId = ActiveSlot;
        if (slotId > 0 && Exists(slotId))
        {
            ProfileData profile = Load(slotId);
            if (profile == null) return false;
            profile.damageUpgradeLevel = Mathf.Min(MaxDamageUpgradeLevel, profile.damageUpgradeLevel + 1);
            Save(profile);
        }
        else
        {
            runtimeDamageUpgradeLevel = Mathf.Min(MaxDamageUpgradeLevel, runtimeDamageUpgradeLevel + 1);
        }

        ProgressionChanged?.Invoke();
        return true;
    }

    public static int GetBonusMaxIntegrity()
    {
        return GetIntegrityUpgradeLevel() + (IsChipEquipped(ChipFirewallPlating) ? 1 : 0);
    }

    public static float GetDamageMultiplier()
    {
        float upgradeMult = 1f + (GetDamageUpgradeLevel() * 0.25f);
        float chipMult = IsChipEquipped(ChipOverclockCore) ? 1.30f : 1f;
        return upgradeMult * chipMult;
    }

    public static float GetBufferGainMultiplier()
    {
        return IsChipEquipped(ChipPacketLeech) ? 1.50f : 1f;
    }

    public static float GetDashCooldownMultiplier()
    {
        return IsChipEquipped(ChipSwiftHop) ? 0.60f : 1f;
    }

    public static bool HasActiveDataLeak()
    {
        int slotId = ActiveSlot;
        if (slotId > 0 && Exists(slotId))
        {
            ProfileData profile = Load(slotId);
            return profile != null && profile.hasDataLeak && !string.IsNullOrWhiteSpace(profile.dataLeakSceneName);
        }
        return runtimeHasDataLeak && !string.IsNullOrWhiteSpace(runtimeDataLeakScene);
    }

    public static float GetEffectiveMaxBuffer()
    {
        return HasActiveDataLeak() ? CrackedBufferMax : NormalBufferMax;
    }

    public static bool TryGetDataLeak(out string sceneName, out Vector3 position, out int amount)
    {
        int slotId = ActiveSlot;
        if (slotId > 0 && Exists(slotId))
        {
            ProfileData profile = Load(slotId);
            if (profile != null && profile.hasDataLeak && !string.IsNullOrWhiteSpace(profile.dataLeakSceneName))
            {
                sceneName = profile.dataLeakSceneName;
                position = profile.dataLeakPosition;
                amount = Mathf.Max(0, profile.dataLeakAmount);
                return true;
            }
        }
        else if (runtimeHasDataLeak && !string.IsNullOrWhiteSpace(runtimeDataLeakScene))
        {
            sceneName = runtimeDataLeakScene;
            position = runtimeDataLeakPos;
            amount = Mathf.Max(0, runtimeDataLeakAmount);
            return true;
        }

        sceneName = string.Empty;
        position = Vector3.zero;
        amount = 0;
        return false;
    }

    public static void DropDataLeakOnDeath(string sceneName, Vector3 safePos, out int droppedAmount, out int overwrittenPreviousAmount)
    {
        droppedAmount = 0;
        overwrittenPreviousAmount = 0;
        if (!IsPlayableGameplayScene(sceneName)) return;

        int slotId = ActiveSlot;
        if (slotId > 0 && Exists(slotId))
        {
            ProfileData profile = Load(slotId);
            if (profile == null) return;
            if (profile.hasDataLeak)
            {
                overwrittenPreviousAmount = Mathf.Max(0, profile.dataLeakAmount);
            }
            droppedAmount = Mathf.Max(0, profile.crystals);
            profile.crystals = 0;
            profile.hasDataLeak = true;
            profile.dataLeakAmount = droppedAmount;
            profile.dataLeakSceneName = sceneName;
            profile.dataLeakPosition = safePos;
            profile.currentBuffer = 0f;
            Save(profile);
        }
        else
        {
            if (runtimeHasDataLeak)
            {
                overwrittenPreviousAmount = Mathf.Max(0, runtimeDataLeakAmount);
            }
            droppedAmount = Mathf.Max(0, runtimeDataBytes);
            runtimeDataBytes = 0;
            runtimeHasDataLeak = true;
            runtimeDataLeakAmount = droppedAmount;
            runtimeDataLeakScene = sceneName;
            runtimeDataLeakPos = safePos;
        }

        DataBytesChanged?.Invoke(0);
        ProgressionChanged?.Invoke();
    }

    public static bool RecoverDataLeak(out int recoveredAmount)
    {
        recoveredAmount = 0;
        int slotId = ActiveSlot;
        int newTotal;

        if (slotId > 0 && Exists(slotId))
        {
            ProfileData profile = Load(slotId);
            if (profile == null || !profile.hasDataLeak) return false;
            recoveredAmount = Mathf.Max(0, profile.dataLeakAmount);
            profile.crystals = Mathf.Max(0, profile.crystals) + recoveredAmount;
            profile.hasDataLeak = false;
            profile.dataLeakAmount = 0;
            profile.dataLeakSceneName = string.Empty;
            profile.dataLeakPosition = Vector3.zero;
            newTotal = profile.crystals;
            Save(profile);
        }
        else
        {
            if (!runtimeHasDataLeak) return false;
            recoveredAmount = Mathf.Max(0, runtimeDataLeakAmount);
            runtimeDataBytes = Mathf.Max(0, runtimeDataBytes) + recoveredAmount;
            runtimeHasDataLeak = false;
            runtimeDataLeakAmount = 0;
            runtimeDataLeakScene = string.Empty;
            runtimeDataLeakPos = Vector3.zero;
            newTotal = runtimeDataBytes;
        }

        DataBytesChanged?.Invoke(newTotal);
        ProgressionChanged?.Invoke();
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
        }

        PlayerPrefs.DeleteKey("KernelKnight_VisitedRooms_Slot" + slotId);
        PlayerPrefs.DeleteKey("KernelKnight_LastScene_Slot" + slotId);
        PlayerPrefs.Save();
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
            "room1aethelcitadel" => GetLocationName(AegisLocation.AethelCitadel),
            "samplescene" => GetLocationName(AegisLocation.AethelCitadel),
            "aethelcitadel" => GetLocationName(AegisLocation.AethelCitadel),
            "cavern1ethereal" => "ETHEREAL CAVERN",
            "etherealcavern" => "ETHEREAL CAVERN",
            "cavern2gothicarena" => "GOTHIC CRYSTAL ARENA",
            "gothiccrystalarena" => "GOTHIC CRYSTAL ARENA",
            "introdialogue" => "CATHEDRAL GATE",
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
