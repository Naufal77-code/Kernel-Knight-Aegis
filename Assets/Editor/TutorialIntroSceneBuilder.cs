#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using KernelKnight.Environment;
using KernelKnight.Player;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace KernelKnight.Editor
{
    public static class TutorialIntroSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/TutorialIntro.unity";
        private const string SceneName = "TutorialIntro";
        private const string PlayerSourceScenePath = "Assets/Scenes/Room1_AethelCitadel.unity";
        private const string NextGameplaySceneName = "Room1_AethelCitadel";
        private const string EnemyPrefabPath = "Assets/Prefabs/Enemies/AdCrawler.prefab";
        private const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
        private const float FloorSurfaceY = 0f;

        [InitializeOnLoadMethod]
        private static void EnsureSceneExistsOnLoad()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                    return;

                bool fileExists = File.Exists(ScenePath);
                bool inBuildSettings = EditorBuildSettings.scenes.Any(s => s.path == ScenePath);
                bool needsRepair = fileExists && !File.ReadAllText(ScenePath).Contains("groundEnemyPrefab:");

                if (!fileExists || needsRepair)
                {
                    if (EditorSceneManager.GetActiveScene().path == ScenePath)
                    {
                        if (RepairOpenTutorialIntroScene())
                        {
                            AddSceneToBuildSettings();
                            AssetDatabase.SaveAssets();
                            Debug.Log("<color=cyan><b>[TutorialIntro]</b> Referensi TutorialIntro.unity berhasil diperbaiki otomatis.</color>");
                        }
                    }
                    else if (BuildTutorialIntroSceneAdditive())
                    {
                        AddSceneToBuildSettings();
                        AssetDatabase.SaveAssets();
                        Debug.Log("<color=cyan><b>[TutorialIntro]</b> Scene TutorialIntro.unity berhasil dibuat/diperbarui dan didaftarkan ke Build Settings.</color>");
                    }
                }
                else if (!inBuildSettings)
                {
                    AddSceneToBuildSettings();
                    Debug.Log("<color=cyan><b>[TutorialIntro]</b> Scene TutorialIntro.unity ditambahkan ke Build Settings.</color>");
                }
            };
        }

        private static bool RepairOpenTutorialIntroScene()
        {
            TutorialIntroController controller = UnityEngine.Object.FindFirstObjectByType<TutorialIntroController>();
            GameObject enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPrefabPath);
            if (controller == null || enemyPrefab == null)
                return false;

            GameObject rightWallGo = GameObject.Find("Temp Enemy Right Wall");
            if (rightWallGo == null)
            {
                foreach (BoxCollider2D col in UnityEngine.Object.FindObjectsByType<BoxCollider2D>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (col != null && col.name == "Temp Enemy Right Wall")
                    {
                        rightWallGo = col.gameObject;
                        break;
                    }
                }
            }

            SerializedObject so = new SerializedObject(controller);
            SerializedProperty prefabProp = so.FindProperty("groundEnemyPrefab");
            if (prefabProp != null)
                prefabProp.objectReferenceValue = enemyPrefab;

            if (rightWallGo != null)
            {
                SerializedProperty wallProp = so.FindProperty("temporaryRightWall");
                if (wallProp != null)
                    wallProp.objectReferenceValue = rightWallGo.GetComponent<BoxCollider2D>();
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(controller);
            Scene activeScene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);
            return true;
        }

        [MenuItem("Tools/Kernel Knight/Build Tutorial Intro Scene")]
        public static void MenuBuildAndOpenTutorialIntro()
        {
            if (!BuildTutorialIntroSceneAdditive())
                return;

            AddSceneToBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Debug.Log("<color=green><b>[TutorialIntro]</b> Scene TutorialIntro siap digunakan: MainMenu -> SelectProfile -> TutorialIntro -> Room1_AethelCitadel.</color>");
        }

        private static bool BuildTutorialIntroSceneAdditive()
        {
            GameObject enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPrefabPath);
            if (enemyPrefab == null)
            {
                Debug.LogError($"[TutorialIntroSceneBuilder] Enemy prefab tidak ditemukan di '{EnemyPrefabPath}'.");
                return false;
            }

            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (font == null)
            {
                Debug.LogWarning($"[TutorialIntroSceneBuilder] Font TMP tidak ditemukan di '{FontPath}', akan memakai fallback saat runtime.");
            }

            Scene tutorialScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            tutorialScene.name = SceneName;

            try
            {
                // 1. Pure black orthographic camera
                GameObject camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                camGo.tag = "MainCamera";
                camGo.transform.position = new Vector3(1.5f, 2.6f, -10f);
                Camera cam = camGo.GetComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
                cam.orthographic = true;
                cam.orthographicSize = 6.0f;
                SceneManager.MoveGameObjectToScene(camGo, tutorialScene);

                // 2. Continuous flat platform collider (top surface at FloorSurfaceY)
                GameObject floorGo = new GameObject("Tutorial Floor", typeof(BoxCollider2D));
                floorGo.layer = 0; // Default layer so both Bit and AdCrawler detect ground
                floorGo.transform.position = new Vector3(57.5f, FloorSurfaceY - 1f, 0f);
                floorGo.GetComponent<BoxCollider2D>().size = new Vector2(165f, 2f);
                SceneManager.MoveGameObjectToScene(floorGo, tutorialScene);

                // 3. Left safety wall
                GameObject leftWallGo = new GameObject("Left Boundary", typeof(BoxCollider2D));
                leftWallGo.transform.position = new Vector3(-12f, FloorSurfaceY + 6f, 0f);
                leftWallGo.GetComponent<BoxCollider2D>().size = new Vector2(1f, 16f);
                SceneManager.MoveGameObjectToScene(leftWallGo, tutorialScene);

                // 4. Right wall toggled on while tutorial enemy is alive
                GameObject rightWallGo = new GameObject("Temp Enemy Right Wall", typeof(BoxCollider2D));
                rightWallGo.transform.position = new Vector3(25f, FloorSurfaceY + 6f, 0f);
                rightWallGo.GetComponent<BoxCollider2D>().size = new Vector2(1f, 16f);
                rightWallGo.SetActive(false);
                BoxCollider2D rightWallCol = rightWallGo.GetComponent<BoxCollider2D>();
                SceneManager.MoveGameObjectToScene(rightWallGo, tutorialScene);

                // 5. Clone Bit from Room1_AethelCitadel so appearance & physics match gameplay exactly
                GameObject player = ClonePlayerFromGameplayScene(tutorialScene);
                player.transform.position = new Vector3(0f, FloorSurfaceY + 0.02f, 0f);

                PlayerHealthController health = player.GetComponent<PlayerHealthController>();
                if (health != null)
                {
                    SerializedObject healthSo = new SerializedObject(health);
                    SetBoolIfFound(healthSo, "showDebugHUD", false);
                    SetBoolIfFound(healthSo, "showIntegrityHud", false);
                    SetBoolIfFound(healthSo, "restoreSavedPositionFromProfile", false);
                    SetBoolIfFound(healthSo, "allowAutoSave", false);
                    healthSo.ApplyModifiedPropertiesWithoutUndo();
                }

                PlayerInputHandler input = player.GetComponent<PlayerInputHandler>();
                if (input != null)
                {
                    SerializedObject inputSo = new SerializedObject(input);
                    SetBoolIfFound(inputSo, "movementOnlyControls", false);
                    inputSo.ApplyModifiedPropertiesWithoutUndo();
                }

                // 6. EventSystem
                GameObject esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                esGo.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
                SceneManager.MoveGameObjectToScene(esGo, tutorialScene);

                // 7. Tutorial controller
                GameObject controllerGo = new GameObject("TutorialIntroController");
                TutorialIntroController controller = controllerGo.AddComponent<TutorialIntroController>();
                controller.Configure(
                    player.transform,
                    cam,
                    null,
                    rightWallCol,
                    enemyPrefab,
                    font,
                    FloorSurfaceY,
                    NextGameplaySceneName);
                SceneManager.MoveGameObjectToScene(controllerGo, tutorialScene);

                EditorSceneManager.SaveScene(tutorialScene, ScenePath);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[TutorialIntroSceneBuilder] Gagal membuat scene TutorialIntro: {ex.Message}\n{ex.StackTrace}");
                return false;
            }
            finally
            {
                EditorSceneManager.CloseScene(tutorialScene, true);
            }
        }

        private static GameObject ClonePlayerFromGameplayScene(Scene targetScene)
        {
            Scene sourceScene = SceneManager.GetSceneByPath(PlayerSourceScenePath);
            bool openedAdditively = false;
            if (!sourceScene.IsValid() || !sourceScene.isLoaded)
            {
                sourceScene = EditorSceneManager.OpenScene(PlayerSourceScenePath, OpenSceneMode.Additive);
                openedAdditively = true;
            }

            try
            {
                GameObject sourcePlayer = sourceScene.GetRootGameObjects()
                    .FirstOrDefault(go => go.CompareTag("Player"));
                if (sourcePlayer == null)
                    throw new InvalidOperationException("Room1_AethelCitadel tidak memiliki root GameObject bertag 'Player'.");

                GameObject clone = UnityEngine.Object.Instantiate(sourcePlayer);
                clone.name = "Bit";
                SceneManager.MoveGameObjectToScene(clone, targetScene);
                return clone;
            }
            finally
            {
                if (openedAdditively)
                    EditorSceneManager.CloseScene(sourceScene, true);
            }
        }

        private static void SetBoolIfFound(SerializedObject so, string propName, bool value)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop != null)
                prop.boolValue = value;
        }

        private static void AddSceneToBuildSettings()
        {
            EditorBuildSettingsScene[] existing = EditorBuildSettings.scenes;
            if (existing.Any(s => s.path == ScenePath))
                return;

            EditorBuildSettingsScene entry = new EditorBuildSettingsScene(ScenePath, true);
            int insertIndex = Array.FindIndex(existing, s => s.path == "Assets/Scenes/SelectProfile.unity") + 1;
            if (insertIndex <= 0 || insertIndex > existing.Length)
                insertIndex = Math.Min(1, existing.Length);

            EditorBuildSettingsScene[] updated = new EditorBuildSettingsScene[existing.Length + 1];
            Array.Copy(existing, 0, updated, 0, insertIndex);
            updated[insertIndex] = entry;
            Array.Copy(existing, insertIndex, updated, insertIndex + 1, existing.Length - insertIndex);
            EditorBuildSettings.scenes = updated;
        }
    }
}
#endif
