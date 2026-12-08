using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using KernelKnight.Combat;

namespace KernelKnight.Editor
{
    public static class SetupEnemiesTool
    {
        private const string AdCrawlerFolder = "Assets/Animation/Enemies/AdClawlers";
        private const string SpyMothFolder = "Assets/Animation/Enemies/SpyMoth";
        private const string PrefabsFolder = "Assets/Prefabs/Enemies";

        private struct SheetSpec
        {
            public string AssetPath;
            public int FallbackWidth;
            public int FallbackHeight;
            public int[] Cuts;
            public float Ppu;
            public Vector2 Pivot;
        }

        private static readonly SheetSpec AdWalkSpec = new SheetSpec
        {
            AssetPath = AdCrawlerFolder + "/ADWALK.png",
            FallbackWidth = 2172,
            FallbackHeight = 724,
            Cuts = new[] { 0, 543, 1076, 1613, 2172 },
            Ppu = 142.0f,
            Pivot = new Vector2(0.5f, 0.2707f)
        };

        private static readonly SheetSpec AdAttackSpec = new SheetSpec
        {
            AssetPath = AdCrawlerFolder + "/ADATTACK.png",
            FallbackWidth = 2172,
            FallbackHeight = 724,
            Cuts = new[] { 0, 496, 1030, 1696, 2172 },
            Ppu = 142.0f,
            Pivot = new Vector2(0.5f, 0.2438f)
        };

        private static readonly SheetSpec AdDeathSpec = new SheetSpec
        {
            AssetPath = AdCrawlerFolder + "/ADDEATH.png",
            FallbackWidth = 2172,
            FallbackHeight = 724,
            Cuts = new[] { 0, 536, 1087, 1678, 2172 },
            Ppu = 142.0f,
            Pivot = new Vector2(0.5f, 0.2472f)
        };

        private static readonly SheetSpec SpyWalkSpec = new SheetSpec
        {
            AssetPath = SpyMothFolder + "/SPYWALK.png",
            FallbackWidth = 2172,
            FallbackHeight = 724,
            Cuts = new[] { 0, 513, 1050, 1618, 2172 },
            Ppu = 205.0f,
            Pivot = new Vector2(0.5f, 0.5f)
        };

        private static readonly SheetSpec SpyAttackSpec = new SheetSpec
        {
            AssetPath = SpyMothFolder + "/SPYATTACK.png",
            FallbackWidth = 2172,
            FallbackHeight = 724,
            Cuts = new[] { 0, 491, 1047, 1666, 2172 },
            Ppu = 205.0f,
            Pivot = new Vector2(0.5f, 0.5f)
        };

        private static readonly SheetSpec SpyDeathSpec = new SheetSpec
        {
            AssetPath = SpyMothFolder + "/SPYDEATH.png",
            FallbackWidth = 1774,
            FallbackHeight = 887,
            Cuts = new[] { 0, 442, 903, 1352, 1774 },
            Ppu = 178.0f,
            Pivot = new Vector2(0.5f, 0.5f)
        };

        [MenuItem("Tools/Kernel Knight/Setup Enemies (AdCrawler & SpyMoth)")]
        public static void SetupEnemies()
        {
            EnsureFolder(AdCrawlerFolder + "/Animations");
            EnsureFolder(SpyMothFolder + "/Animations");
            EnsureFolder(PrefabsFolder);

            // 1. Slice & Reimport Ad-Crawler sprites
            Sprite[] adWalkSprites = SliceAndLoadSprites(AdWalkSpec);
            Sprite[] adAttackSprites = SliceAndLoadSprites(AdAttackSpec);
            Sprite[] adDeathSprites = SliceAndLoadSprites(AdDeathSpec);

            // 2. Slice & Reimport Spy-Moth sprites
            Sprite[] spyWalkSprites = SliceAndLoadSprites(SpyWalkSpec);
            Sprite[] spyAttackSprites = SliceAndLoadSprites(SpyAttackSpec);
            Sprite[] spyDeathSprites = SliceAndLoadSprites(SpyDeathSpec);

            // 3. Create Animation Clips & Controllers
            AnimationClip adWalkClip = CreateOrReplaceClip(AdCrawlerFolder + "/Animations/AdCrawler_Walk.anim", adWalkSprites, 10f, true);
            Sprite[] adTelegraphFrames = adAttackSprites.Length >= 1 ? new[] { adAttackSprites[0] } : adAttackSprites;
            Sprite[] adAttackLoopFrames = adAttackSprites.Length >= 3 ? new[] { adAttackSprites[1], adAttackSprites[2] } : adAttackSprites;
            Sprite[] adRecoverFrames = adAttackSprites.Length >= 4 ? new[] { adAttackSprites[3] } : adAttackSprites;

            AnimationClip adTelegraphClip = CreateOrReplaceClip(AdCrawlerFolder + "/Animations/AdCrawler_Telegraph.anim", adTelegraphFrames, 10f, false);
            AnimationClip adAttackClip = CreateOrReplaceClip(AdCrawlerFolder + "/Animations/AdCrawler_Attack.anim", adAttackLoopFrames, 12f, true);
            AnimationClip adRecoverClip = CreateOrReplaceClip(AdCrawlerFolder + "/Animations/AdCrawler_Recover.anim", adRecoverFrames, 10f, false);
            AnimationClip adDeathClip = CreateOrReplaceClip(AdCrawlerFolder + "/Animations/AdCrawler_Death.anim", adDeathSprites, 10f, false);

            AnimatorController adController = BuildEnemyController(
                AdCrawlerFolder + "/AdCrawler_Controller.controller",
                ("Walk", adWalkClip, true),
                ("Telegraph", adTelegraphClip, false),
                ("Attack", adAttackClip, false),
                ("Recover", adRecoverClip, false),
                ("Death", adDeathClip, false));

            AnimationClip spyFlyClip = CreateOrReplaceClip(SpyMothFolder + "/Animations/SpyMoth_Fly.anim", spyWalkSprites, 12f, true);
            Sprite[] spyTelegraphFrames = spyAttackSprites.Length >= 1 ? new[] { spyAttackSprites[0] } : spyAttackSprites;
            Sprite[] spyAttackLoopFrames = spyAttackSprites.Length >= 3 ? new[] { spyAttackSprites[1], spyAttackSprites[2] } : spyAttackSprites;
            Sprite[] spyRecoverFrames = spyAttackSprites.Length >= 4 ? new[] { spyAttackSprites[3] } : spyAttackSprites;

            AnimationClip spyTelegraphClip = CreateOrReplaceClip(SpyMothFolder + "/Animations/SpyMoth_Telegraph.anim", spyTelegraphFrames, 10f, false);
            AnimationClip spyAttackClip = CreateOrReplaceClip(SpyMothFolder + "/Animations/SpyMoth_Attack.anim", spyAttackLoopFrames, 12f, true);
            AnimationClip spyRecoverClip = CreateOrReplaceClip(SpyMothFolder + "/Animations/SpyMoth_Recover.anim", spyRecoverFrames, 10f, false);
            AnimationClip spyDeathClip = CreateOrReplaceClip(SpyMothFolder + "/Animations/SpyMoth_Death.anim", spyDeathSprites, 10f, false);

            AnimatorController spyController = BuildEnemyController(
                SpyMothFolder + "/SpyMoth_Controller.controller",
                ("Fly", spyFlyClip, true),
                ("Telegraph", spyTelegraphClip, false),
                ("Attack", spyAttackClip, false),
                ("Recover", spyRecoverClip, false),
                ("Death", spyDeathClip, false));

            // 4. Create Prefabs
            Sprite adDefaultSprite = adWalkSprites.FirstOrDefault();
            Sprite spyDefaultSprite = spyWalkSprites.FirstOrDefault();

            BuildAdCrawlerPrefab(PrefabsFolder + "/AdCrawler.prefab", adDefaultSprite, adController);
            BuildSpyMothPrefab(PrefabsFolder + "/SpyMoth.prefab", spyDefaultSprite, spyController);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("<color=green><b>[SetupEnemiesTool]</b> AdCrawler & SpyMoth sprites, animations, controllers, and prefabs built successfully!</color>");
        }

        [MenuItem("Tools/Kernel Knight/Spawn Test Enemies in Current Scene")]
        public static void SpawnTestEnemiesInScene()
        {
            string adPrefabPath = PrefabsFolder + "/AdCrawler.prefab";
            string spyPrefabPath = PrefabsFolder + "/SpyMoth.prefab";

            GameObject adPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(adPrefabPath);
            GameObject spyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(spyPrefabPath);

            if (adPrefab == null || spyPrefab == null)
            {
                SetupEnemies();
                adPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(adPrefabPath);
                spyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(spyPrefabPath);
            }

            if (adPrefab == null || spyPrefab == null)
            {
                Debug.LogError("[SetupEnemiesTool] Could not load enemy prefabs.");
                return;
            }

            DestroyExistingByName("TestEnemies");
            DestroyExistingByName("Test_AdCrawler");
            DestroyExistingByName("Test_SpyMoth");
            foreach (var crawler in Object.FindObjectsByType<AdCrawlerEnemy>(FindObjectsSortMode.None))
            {
                if (crawler != null && (crawler.name.StartsWith("Test_") || crawler.name.StartsWith("AdCrawler_")))
                {
                    Object.DestroyImmediate(crawler.gameObject);
                }
            }
            foreach (var moth in Object.FindObjectsByType<SpyMothEnemy>(FindObjectsSortMode.None))
            {
                if (moth != null && (moth.name.StartsWith("Test_") || moth.name.StartsWith("SpyMoth_")))
                {
                    Object.DestroyImmediate(moth.gameObject);
                }
            }

            Vector3 basePos = Vector3.zero;
            GameObject bit = GameObject.Find("Bit") ?? GameObject.FindGameObjectWithTag("Player");
            if (bit != null)
            {
                basePos = bit.transform.position;
            }

            GameObject testRoot = new GameObject("TestEnemies");
            Undo.RegisterCreatedObjectUndo(testRoot, "Spawn Test Enemies");

            Vector2[] crawlerOffsets =
            {
                new Vector2(-6.5f, 0.08f),
                new Vector2(4.8f, 0.08f),
                new Vector2(9.0f, 0.08f)
            };

            for (int i = 0; i < crawlerOffsets.Length; i++)
            {
                GameObject adObj = (GameObject)PrefabUtility.InstantiatePrefab(adPrefab, testRoot.transform);
                adObj.name = $"Test_AdCrawler_{i + 1}";
                adObj.transform.position = new Vector3(basePos.x + crawlerOffsets[i].x, basePos.y + crawlerOffsets[i].y, 0f);
                Undo.RegisterCreatedObjectUndo(adObj, "Spawn Test AdCrawler");
            }

            Vector2[] mothOffsets =
            {
                new Vector2(-4.0f, 3.1f),
                new Vector2(6.5f, 3.2f)
            };

            for (int i = 0; i < mothOffsets.Length; i++)
            {
                GameObject spyObj = (GameObject)PrefabUtility.InstantiatePrefab(spyPrefab, testRoot.transform);
                spyObj.name = $"Test_SpyMoth_{i + 1}";
                spyObj.transform.position = new Vector3(basePos.x + mothOffsets[i].x, basePos.y + mothOffsets[i].y, 0f);
                Undo.RegisterCreatedObjectUndo(spyObj, "Spawn Test SpyMoth");
            }

            var activeScene = EditorSceneManager.GetActiveScene();
            if (activeScene.IsValid())
            {
                EditorSceneManager.MarkSceneDirty(activeScene);
            }

            Selection.activeGameObject = testRoot;
            Debug.Log("<color=cyan><b>[SetupEnemiesTool]</b> Spawned 3 Ad-Crawler & 2 Spy-Moth under TestEnemies in the active scene.</color>");
        }

        private static Sprite[] SliceAndLoadSprites(SheetSpec spec)
        {
            var importer = AssetImporter.GetAtPath(spec.AssetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[SetupEnemiesTool] Missing texture at {spec.AssetPath}");
                return System.Array.Empty<Sprite>();
            }

            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            if (width <= 0) width = spec.FallbackWidth;
            if (height <= 0) height = spec.FallbackHeight;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.isReadable = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = (width > 2048) ? 4096 : 2048;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.spritePixelsToUnits = spec.Ppu;
            importer.alphaIsTransparency = true;

            string baseName = Path.GetFileNameWithoutExtension(spec.AssetPath);
            int frameCount = spec.Cuts.Length - 1;
            var metaList = new List<SpriteMetaData>(frameCount);

            for (int i = 0; i < frameCount; i++)
            {
                int x0 = spec.Cuts[i];
                int x1 = spec.Cuts[i + 1];
                int w = Mathf.Max(1, x1 - x0);

                metaList.Add(new SpriteMetaData
                {
                    name = $"{baseName}_{i}",
                    rect = new Rect(x0, 0, w, height),
                    alignment = (int)SpriteAlignment.Custom,
                    pivot = spec.Pivot
                });
            }

#pragma warning disable CS0618 // Unity TextureImporter.spritesheet matches project convention
            importer.spritesheet = metaList.ToArray();
#pragma warning restore CS0618
            EditorUtility.SetDirty(importer);
            importer.SaveAndReimport();

            return AssetDatabase.LoadAllAssetsAtPath(spec.AssetPath)
                .OfType<Sprite>()
                .OrderBy(s => GetSpriteIndex(s.name))
                .ToArray();
        }

        private static int GetSpriteIndex(string spriteName)
        {
            int idx = spriteName.LastIndexOf('_');
            if (idx >= 0 && int.TryParse(spriteName.Substring(idx + 1), out int parsed))
            {
                return parsed;
            }
            return 0;
        }

        private static AnimationClip CreateOrReplaceClip(string assetPath, Sprite[] sprites, float fps, bool loop)
        {
            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(assetPath) != null)
            {
                AssetDatabase.DeleteAsset(assetPath);
            }

            AnimationClip clip = new AnimationClip { frameRate = fps };
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            if (sprites != null && sprites.Length > 0)
            {
                EditorCurveBinding binding = new EditorCurveBinding
                {
                    type = typeof(SpriteRenderer),
                    path = "",
                    propertyName = "m_Sprite"
                };

                ObjectReferenceKeyframe[] keyframes = new ObjectReferenceKeyframe[sprites.Length];
                for (int i = 0; i < sprites.Length; i++)
                {
                    keyframes[i] = new ObjectReferenceKeyframe
                    {
                        time = i / fps,
                        value = sprites[i]
                    };
                }

                AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);
            }

            AssetDatabase.CreateAsset(clip, assetPath);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        private static AnimatorController BuildEnemyController(
            string controllerPath,
            params (string stateName, AnimationClip clip, bool isDefault)[] states)
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath) != null)
            {
                AssetDatabase.DeleteAsset(controllerPath);
            }

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            AnimatorStateMachine sm = controller.layers[0].stateMachine;

            for (int i = 0; i < states.Length; i++)
            {
                var (stateName, clip, isDefault) = states[i];
                AnimatorState st = sm.AddState(stateName, new Vector3(260, i * 70, 0));
                st.motion = clip;
                if (isDefault)
                {
                    sm.defaultState = st;
                }
            }

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static void BuildAdCrawlerPrefab(string prefabPath, Sprite defaultSprite, RuntimeAnimatorController controller)
        {
            GameObject root = new GameObject("AdCrawler");
            try
            {
                AssignEnemyTagAndLayer(root);

                var sr = root.AddComponent<SpriteRenderer>();
                sr.sprite = defaultSprite;
                sr.sortingOrder = 5;

                var anim = root.AddComponent<Animator>();
                anim.runtimeAnimatorController = controller;

                var rb = root.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Dynamic;
                rb.gravityScale = 3f;
                rb.freezeRotation = true;
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

                var col = root.AddComponent<BoxCollider2D>();
                col.size = new Vector2(2.1f, 1.55f);
                col.offset = new Vector2(0f, 0.775f);

                var ai = root.AddComponent<AdCrawlerEnemy>();
                SetEnemySerializedDefaults(ai, maxHealth: 2f, bufferRewardOnKill: 8f, deathDuration: 0.45f);

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void BuildSpyMothPrefab(string prefabPath, Sprite defaultSprite, RuntimeAnimatorController controller)
        {
            GameObject root = new GameObject("SpyMoth");
            try
            {
                AssignEnemyTagAndLayer(root);

                var sr = root.AddComponent<SpriteRenderer>();
                sr.sprite = defaultSprite;
                sr.sortingOrder = 5;

                var anim = root.AddComponent<Animator>();
                anim.runtimeAnimatorController = controller;

                var rb = root.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Dynamic;
                rb.gravityScale = 0f;
                rb.freezeRotation = true;
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

                var col = root.AddComponent<BoxCollider2D>();
                col.size = new Vector2(1.55f, 1.35f);
                col.offset = Vector2.zero;

                var ai = root.AddComponent<SpyMothEnemy>();
                SetEnemySerializedDefaults(ai, maxHealth: 1f, bufferRewardOnKill: 8f, deathDuration: 0.45f);

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void AssignEnemyTagAndLayer(GameObject go)
        {
            if (UnityEditorInternal.InternalEditorUtility.tags.Contains("Enemy"))
            {
                go.tag = "Enemy";
            }

            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer != -1)
            {
                go.layer = enemyLayer;
            }
        }

        private static void SetEnemySerializedDefaults(EnemyBase enemy, float maxHealth, float bufferRewardOnKill, float deathDuration)
        {
            var so = new SerializedObject(enemy);
            var maxHpProp = so.FindProperty("maxHealth");
            var curHpProp = so.FindProperty("currentHealth");
            var bufferProp = so.FindProperty("bufferRewardOnKill");
            var deathDurProp = so.FindProperty("deathAnimDuration");
            if (maxHpProp != null) maxHpProp.floatValue = maxHealth;
            if (curHpProp != null) curHpProp.floatValue = maxHealth;
            if (bufferProp != null) bufferProp.floatValue = bufferRewardOnKill;
            if (deathDurProp != null) deathDurProp.floatValue = deathDuration;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void DestroyExistingByName(string objName)
        {
            GameObject existing;
            while ((existing = GameObject.Find(objName)) != null)
            {
                Object.DestroyImmediate(existing);
            }
        }

        private static void EnsureFolder(string assetFolderPath)
        {
            string[] parts = assetFolderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
