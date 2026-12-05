using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class SelectProfileGridMigration
{
    private const string ScenePath = "Assets/Scenes/SelectProfile.unity";
    private static readonly string MigrationCompletedKey =
        $"KernelKnight.SelectProfile.VerticalLayoutV8.{Application.dataPath}";

    static SelectProfileGridMigration()
    {
        if (!EditorPrefs.GetBool(MigrationCompletedKey, false))
            EditorApplication.delayCall += MigrateAndSave;
    }

    private static void MigrateAndSave()
    {
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool wasAlreadyLoaded = scene.IsValid() && scene.isLoaded;
        if (!wasAlreadyLoaded)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

        if (!scene.IsValid() || !scene.isLoaded)
        {
            Debug.LogError($"Could not open scene to apply Select Profile layout: {ScenePath}");
            return;
        }

        SelectProfileController controller = null;
        foreach (GameObject sceneRoot in scene.GetRootGameObjects())
        {
            controller = sceneRoot.GetComponentInChildren<SelectProfileController>(true);
            if (controller != null)
                break;
        }

        if (controller == null)
        {
            Debug.LogError($"No SelectProfileController found in scene: {ScenePath}");
            CloseIfOpened(scene, wasAlreadyLoaded);
            return;
        }

        if (!SelectProfileHierarchyBuilder.ApplyVerticalLayout(controller, false))
        {
            CloseIfOpened(scene, wasAlreadyLoaded);
            return;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
        {
            Debug.LogError($"Could not save the vertical Select Profile layout: {ScenePath}");
        }
        else
        {
            EditorPrefs.SetBool(MigrationCompletedKey, true);
        }

        CloseIfOpened(scene, wasAlreadyLoaded);
    }

    private static void CloseIfOpened(Scene scene, bool wasAlreadyLoaded)
    {
        if (!wasAlreadyLoaded)
            EditorSceneManager.CloseScene(scene, true);
    }
}
