using UnityEngine;
using UnityEngine.SceneManagement;

public enum ProfileSelectionMode
{
    NewGame,
    ContinueGame
}

public static class ProfileSelectionFlow
{
    private const string SceneName = "SelectProfile";
    private const string ScenePath = "Assets/Scenes/SelectProfile.unity";

    public static ProfileSelectionMode CurrentMode { get; private set; } = ProfileSelectionMode.NewGame;

    public static bool Open(ProfileSelectionMode mode)
    {
        if (mode == ProfileSelectionMode.ContinueGame && !ProfileSaveSystem.HasUnfinishedProfile())
            return false;

        if (SceneUtility.GetBuildIndexByScenePath(ScenePath) < 0)
        {
            Debug.LogError($"Scene is missing from Build Settings: {ScenePath}");
            return false;
        }

        CurrentMode = mode;
        SceneManager.LoadScene(SceneName);
        return true;
    }
}
