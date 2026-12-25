#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace KernelKnight.Editor
{
    [InitializeOnLoad]
    public static class PlayModeStartSceneSetup
    {
        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string MenuPath = "Tools/Kernel Knight/Play Mode Starts From MainMenu";
        private const string PrefKey = "KernelKnight_PlayFromMainMenu";

        static PlayModeStartSceneSetup()
        {
            EditorApplication.delayCall += ApplyStartScene;
        }

        private static bool IsEnabled
        {
            get => EditorPrefs.GetBool(PrefKey, true);
            set => EditorPrefs.SetBool(PrefKey, value);
        }

        private static void ApplyStartScene()
        {
            if (IsEnabled)
            {
                SceneAsset mainMenu = AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenuScenePath);
                if (mainMenu != null)
                {
                    EditorSceneManager.playModeStartScene = mainMenu;
                }
                else
                {
                    Debug.LogWarning($"[PlayModeStartSceneSetup] MainMenu scene tidak ditemukan di '{MainMenuScenePath}'.");
                }
            }
            else
            {
                EditorSceneManager.playModeStartScene = null;
            }
        }

        [MenuItem(MenuPath, false, 100)]
        private static void ToggleStartFromMainMenu()
        {
            IsEnabled = !IsEnabled;
            ApplyStartScene();
            Debug.Log($"[PlayModeStartSceneSetup] Play Mode Starts From MainMenu: {(IsEnabled ? "ON" : "OFF")}");
        }

        [MenuItem(MenuPath, true)]
        private static bool ValidateToggleStartFromMainMenu()
        {
            Menu.SetChecked(MenuPath, IsEnabled);
            return true;
        }
    }
}
#endif
