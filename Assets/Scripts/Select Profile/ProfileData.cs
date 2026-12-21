using UnityEngine;

public enum AegisLocation
{
    Unknown,
    AethelCitadel,
    RamWastes,
    DeepCacheCatacombs,
    FirewallSpire,
    CoreKernel
}

[System.Serializable]
public class ProfileData
{
    public int slotId;
    public int progress;
    public int totalSkull;
    public int crystals;
    public float playTimeSeconds;
    public string lastLocation;
    public bool isCompleted;

    public bool hasGameplayState;
    public string lastSceneName = "Room1_AethelCitadel";
    public Vector3 playerPosition;
    public int currentIntegrity = 5;
    public float currentBuffer;
}
