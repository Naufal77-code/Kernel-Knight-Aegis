using System.Collections.Generic;
using System.IO;
using System.Linq;
using KernelKnight.Combat;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KernelKnight.Editor
{
    public static class SetupBossTool
    {
        private const string GoliathFolder = "Assets/Animation/Enemies/TrojanGoliath";
        private const string AnimationsFolder = GoliathFolder + "/Animations";
        private const string PrefabsFolder = "Assets/Prefabs/Enemies";
        private const string ControllerPath = GoliathFolder + "/TrojanGoliath_Controller.controller";
        private const string PlaceholderPngPath = GoliathFolder + "/GOLIATH_PLACEHOLDER.png";
        private const string GateBarrierPngPath = GoliathFolder + "/GOLIATH_GATE_BARRIER.png";
        private const string Room4ScenePath = "Assets/Scenes/Room4_DeepUnderground.unity";

        private const float TargetWorldHeight = 4.0f;

        private static readonly string[] RequiredStates =
        {
            "Idle",
            "Walk",
            "Guard",
            "ShieldBashTelegraph",
            "ShieldBash",
            "AreaSlamTelegraph",
            "AreaSlam",
            "EnergyWaveTelegraph",
            "EnergyWave",
            "SummonPillars",
            "PhaseTransition",
            "Stun",
            "Death",
            "SlashTelegraph",
            "Slash",
            "EnergyBlastTelegraph",
            "EnergyBlast"
        };

        [MenuItem("Tools/Kernel Knight/Setup Boss (Trojan Goliath)")]
        public static void SetupBoss()
        {
            EnsureFolder(GoliathFolder);
            EnsureFolder(AnimationsFolder);
            EnsureFolder(PrefabsFolder);

            // 1. Ensure placeholder Obsidian Titan sprite + energy gate sprite exist
            Sprite placeholderSprite = CreateOrLoadPlaceholderTitanSprite();
            Sprite gateBarrierSprite = CreateOrLoadGateBarrierSprite();

            // 2. Load/slice optional final PNG sheets if present, otherwise fall back to placeholder
            Sprite[] idleSprites = LoadSheetOrFallback("GOLIATH_IDLE.png", placeholderSprite);
            Sprite[] walkSprites = LoadSheetOrFallback("GOLIATH_WALK.png", placeholderSprite);
            Sprite[] guardSprites = LoadSheetOrFallback("GOLIATH_GUARD.png", placeholderSprite);
            Sprite[] bashSprites = LoadSheetOrFallback("GOLIATH_SHIELD_BASH.png", placeholderSprite);
            Sprite[] slamSprites = LoadSheetOrFallback("GOLIATH_AREA_SLAM.png", placeholderSprite);
            Sprite[] waveSprites = LoadSheetOrFallback("GOLIATH_ENERGY_WAVE.png", placeholderSprite);
            Sprite[] summonSprites = LoadSheetOrFallback("GOLIATH_SUMMON_PILLARS.png", placeholderSprite);
            Sprite[] stunSprites = LoadSheetOrFallback("GOLIATH_STUN.png", placeholderSprite);
            Sprite[] deathSprites = LoadSheetOrFallback("GOLIATH_DEATH.png", placeholderSprite);
            Sprite[] slashSprites = LoadSheetOrFallback("GOLIATH_SLASH.png", placeholderSprite);
            Sprite[] energyBlastSprites = LoadSheetOrFallback("GOLIATH_ENERGY_BLAST.png", placeholderSprite);

            Sprite[] bashTelegraphSprites = bashSprites.Length > 0 ? new[] { bashSprites[0] } : new[] { placeholderSprite };
            Sprite[] bashActiveSprites = bashSprites.Length > 1 ? bashSprites.Skip(1).ToArray() : bashSprites;
            Sprite[] slamTelegraphSprites = slamSprites.Length > 0 ? new[] { slamSprites[0] } : new[] { placeholderSprite };
            Sprite[] slamActiveSprites = slamSprites.Length > 1 ? slamSprites.Skip(1).ToArray() : slamSprites;
            Sprite[] waveTelegraphSprites = waveSprites.Length > 0 ? new[] { waveSprites[0] } : new[] { placeholderSprite };
            Sprite[] waveActiveSprites = waveSprites.Length > 1 ? waveSprites.Skip(1).ToArray() : waveSprites;
            Sprite[] slashTelegraphSprites = slashSprites.Length > 0 ? new[] { slashSprites[0] } : new[] { placeholderSprite };
            Sprite[] slashActiveSprites = slashSprites.Length > 1 ? slashSprites.Skip(1).ToArray() : slashSprites;
            Sprite[] blastTelegraphSprites = energyBlastSprites.Length > 0 ? new[] { energyBlastSprites[0] } : new[] { placeholderSprite };
            Sprite[] blastActiveSprites = energyBlastSprites.Length > 1 ? energyBlastSprites.Skip(1).ToArray() : energyBlastSprites;

            // 3. Create AnimationClips for all 17 Boss states
            var stateClips = new Dictionary<string, (AnimationClip clip, bool isDefault)>
            {
                { "Idle", (CreateOrReplaceClip(AnimationsFolder + "/Goliath_Idle.anim", idleSprites, 8f, true), true) },
                { "Walk", (CreateOrReplaceClip(AnimationsFolder + "/Goliath_Walk.anim", walkSprites, 10f, true), false) },
                { "Guard", (CreateOrReplaceClip(AnimationsFolder + "/Goliath_Guard.anim", guardSprites, 8f, true), false) },
                { "ShieldBashTelegraph", (CreateOrReplaceClip(AnimationsFolder + "/Goliath_ShieldBashTelegraph.anim", bashTelegraphSprites, 10f, false), false) },
                { "ShieldBash", (CreateOrReplaceClip(AnimationsFolder + "/Goliath_ShieldBash.anim", bashActiveSprites, 12f, true), false) },
                { "AreaSlamTelegraph", (CreateOrReplaceClip(AnimationsFolder + "/Goliath_AreaSlamTelegraph.anim", slamTelegraphSprites, 10f, false), false) },
                { "AreaSlam", (CreateOrReplaceClip(AnimationsFolder + "/Goliath_AreaSlam.anim", slamActiveSprites, 12f, false), false) },
                { "EnergyWaveTelegraph", (CreateOrReplaceClip(AnimationsFolder + "/Goliath_EnergyWaveTelegraph.anim", waveTelegraphSprites, 10f, false), false) },
                { "EnergyWave", (CreateOrReplaceClip(AnimationsFolder + "/Goliath_EnergyWave.anim", waveActiveSprites, 12f, false), false) },
                { "SummonPillars", (CreateOrReplaceClip(AnimationsFolder + "/Goliath_SummonPillars.anim", summonSprites, 10f, false), false) },
                { "PhaseTransition", (CreateOrReplaceClip(AnimationsFolder + "/Goliath_PhaseTransition.anim", summonSprites, 10f, false), false) },
                { "Stun", (CreateOrReplaceClip(AnimationsFolder + "/Goliath_Stun.anim", stunSprites, 8f, true), false) },
                { "Death", (CreateOrReplaceClip(AnimationsFolder + "/Goliath_Death.anim", deathSprites, 8f, false), false) },
                { "SlashTelegraph", (CreateOrReplaceClip(AnimationsFolder + "/Goliath_SlashTelegraph.anim", slashTelegraphSprites, 10f, false), false) },
                { "Slash", (CreateOrReplaceClip(AnimationsFolder + "/Goliath_Slash.anim", slashActiveSprites, 12f, false), false) },
                { "EnergyBlastTelegraph", (CreateOrReplaceClip(AnimationsFolder + "/Goliath_EnergyBlastTelegraph.anim", blastTelegraphSprites, 10f, false), false) },
                { "EnergyBlast", (CreateOrReplaceClip(AnimationsFolder + "/Goliath_EnergyBlast.anim", blastActiveSprites, 12f, false), false) },
            };

            // 4. Build AnimatorController with all 17 states
            AnimatorController controller = BuildBossController(ControllerPath, stateClips);

            // 5. Build 3 prefabs in Assets/Prefabs/Enemies/
            BossEnergyWave wavePrefab = BuildEnergyWavePrefab(PrefabsFolder + "/BossEnergyWave.prefab");
            BossEnergyPillar pillarPrefab = BuildEnergyPillarPrefab(PrefabsFolder + "/BossEnergyPillar.prefab");
            GameObject bossPrefab = BuildTrojanGoliathPrefab(
                PrefabsFolder + "/TrojanGoliath.prefab",
                idleSprites.FirstOrDefault() ?? placeholderSprite,
                controller,
                wavePrefab,
                pillarPrefab);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // 6. Place Boss encounter cleanly inside Room4_DeepUnderground.unity
            bool scenePlaced = PlaceBossInRoom4Scene(bossPrefab, gateBarrierSprite);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log(
                $"<color=green><b>[SetupBossTool]</b> Trojan Goliath setup complete! " +
                $"Controller: {ControllerPath} | Prefabs: 3 | Room4 placed: {scenePlaced}</color>");
        }

        private static Sprite[] LoadSheetOrFallback(string fileName, Sprite fallback)
        {
            string assetPath = GoliathFolder + "/" + fileName;
            if (!File.Exists(assetPath))
            {
                return new[] { fallback };
            }

            AssetDatabase.ImportAsset(assetPath);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                return new[] { fallback };
            }

            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            if (width <= 0 || height <= 0)
            {
                return new[] { fallback };
            }

            int frameCount = Mathf.Max(1, Mathf.RoundToInt(width / (float)height));
            float ppu = height / TargetWorldHeight;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = frameCount > 1 ? SpriteImportMode.Multiple : SpriteImportMode.Single;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = width > 2048 ? 4096 : 2048;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.spritePixelsToUnits = ppu;
            importer.alphaIsTransparency = true;

            if (frameCount > 1)
            {
                string baseName = Path.GetFileNameWithoutExtension(assetPath);
                int frameWidth = width / frameCount;
                var metaList = new List<SpriteMetaData>(frameCount);
                for (int i = 0; i < frameCount; i++)
                {
                    int x0 = i * frameWidth;
                    int w = (i == frameCount - 1) ? (width - x0) : frameWidth;
                    metaList.Add(new SpriteMetaData
                    {
                        name = $"{baseName}_{i}",
                        rect = new Rect(x0, 0, w, height),
                        alignment = (int)SpriteAlignment.BottomCenter,
                        pivot = new Vector2(0.5f, 0f)
                    });
                }

#pragma warning disable CS0618
                importer.spritesheet = metaList.ToArray();
#pragma warning restore CS0618
            }
            else
            {
                TextureImporterSettings settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                settings.spritePivot = new Vector2(0.5f, 0f);
                importer.SetTextureSettings(settings);
            }

            EditorUtility.SetDirty(importer);
            importer.SaveAndReimport();

            Sprite[] loaded = AssetDatabase.LoadAllAssetsAtPath(assetPath)
                .OfType<Sprite>()
                .OrderBy(s => GetSpriteIndex(s.name))
                .ToArray();

            return loaded.Length > 0 ? loaded : new[] { fallback };
        }

        private static Sprite CreateOrLoadPlaceholderTitanSprite()
        {
            const int w = 256;
            const int h = 320;
            const float ppu = h / TargetWorldHeight; // 80 PPU -> exactly 4.0u tall

            if (!File.Exists(PlaceholderPngPath))
            {
                Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                Color clear = new Color(0f, 0f, 0f, 0f);
                Color obsidian = new Color(0.10f, 0.09f, 0.14f, 1f);
                Color obsidianLight = new Color(0.20f, 0.18f, 0.27f, 1f);
                Color obsidianDark = new Color(0.05f, 0.04f, 0.08f, 1f);
                Color gold = new Color(0.88f, 0.70f, 0.26f, 1f);
                Color purple = new Color(0.72f, 0.30f, 1f, 1f); // #B84DFF
                Color purpleBright = new Color(0.95f, 0.80f, 1f, 1f);

                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        tex.SetPixel(x, y, clear);
                    }
                }

                // Legs & Greaves (y: 0..108)
                FillRect(tex, 66, 0, 108, 106, obsidianDark);
                FillRect(tex, 72, 4, 102, 102, obsidian);
                FillRect(tex, 128, 0, 170, 106, obsidianDark);
                FillRect(tex, 134, 4, 164, 102, obsidian);
                // Gold knee & boot trims
                FillRect(tex, 68, 46, 106, 54, gold);
                FillRect(tex, 130, 46, 168, 54, gold);
                FillRect(tex, 64, 0, 110, 12, gold);
                FillRect(tex, 126, 0, 172, 12, gold);

                // Heavy Armored Torso (y: 100..236)
                FillRect(tex, 50, 102, 186, 232, obsidianDark);
                FillRect(tex, 56, 108, 180, 226, obsidian);
                // Chestplate bevel & gold belt
                FillRect(tex, 68, 130, 168, 220, obsidianLight);
                FillRect(tex, 54, 106, 182, 120, gold);
                FillRect(tex, 108, 102, 128, 124, purple);

                // Huge Pauldrons (Shoulders)
                FillRect(tex, 24, 188, 72, 244, obsidianDark);
                FillRect(tex, 28, 194, 68, 238, obsidianLight);
                FillRect(tex, 24, 188, 72, 196, gold);
                FillRect(tex, 164, 188, 212, 244, obsidianDark);
                FillRect(tex, 168, 194, 208, 238, obsidianLight);
                FillRect(tex, 164, 188, 212, 196, gold);

                // Glowing Purple Chest Crystal (Diamond)
                FillDiamond(tex, 118, 174, 26, 36, purple);
                FillDiamond(tex, 118, 174, 13, 20, purpleBright);

                // Back Arm / Gauntlet (left side)
                FillRect(tex, 22, 104, 54, 192, obsidianDark);
                FillRect(tex, 28, 110, 48, 188, obsidian);
                FillRect(tex, 22, 104, 54, 112, gold);

                // Helmet & Crown Horns (y: 230..314)
                FillRect(tex, 82, 230, 154, 294, obsidianDark);
                FillRect(tex, 88, 236, 148, 288, obsidianLight);
                FillRect(tex, 84, 284, 152, 296, gold);
                // Horns
                FillRect(tex, 74, 286, 92, 314, gold);
                FillRect(tex, 144, 286, 162, 314, gold);
                // Glowing visor slit + eyes
                FillRect(tex, 96, 254, 148, 266, obsidianDark);
                FillRect(tex, 106, 257, 122, 263, purpleBright);
                FillRect(tex, 130, 257, 146, 263, purpleBright);

                // Floating Neon Purple Energy Shield (front / right side)
                FillRect(tex, 192, 82, 236, 218, new Color(0.55f, 0.14f, 0.90f, 0.72f));
                FillRect(tex, 198, 92, 230, 208, new Color(0.72f, 0.30f, 1f, 0.92f));
                FillRect(tex, 204, 98, 224, 202, obsidian);
                FillDiamond(tex, 214, 150, 10, 28, purpleBright);
                FillRect(tex, 198, 86, 230, 92, gold);
                FillRect(tex, 198, 208, 230, 214, gold);

                tex.Apply();
                File.WriteAllBytes(PlaceholderPngPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(PlaceholderPngPath);
            }

            TextureImporter importer = AssetImporter.GetAtPath(PlaceholderPngPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsToUnits = ppu;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency = true;

                TextureImporterSettings settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                settings.spritePivot = new Vector2(0.5f, 0f);
                importer.SetTextureSettings(settings);

                EditorUtility.SetDirty(importer);
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(PlaceholderPngPath);
        }

        private static Sprite CreateOrLoadGateBarrierSprite()
        {
            const int w = 64;
            const int h = 256;

            if (!File.Exists(GateBarrierPngPath))
            {
                Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                for (int y = 0; y < h; y++)
                {
                    float ny = y / (float)(h - 1);
                    float scan = 0.72f + 0.28f * Mathf.Sin(ny * Mathf.PI * 16f);
                    for (int x = 0; x < w; x++)
                    {
                        float nx = Mathf.Abs((x / (float)(w - 1)) * 2f - 1f);
                        float core = Mathf.Clamp01(1f - nx * nx);
                        Color c = Color.Lerp(new Color(0.55f, 0.14f, 0.90f, 0.65f), new Color(0.92f, 0.72f, 1f, 0.95f), core * core);
                        c.a *= scan * (0.45f + 0.55f * core);
                        tex.SetPixel(x, y, c);
                    }
                }
                tex.Apply();
                File.WriteAllBytes(GateBarrierPngPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(GateBarrierPngPath);
            }

            TextureImporter importer = AssetImporter.GetAtPath(GateBarrierPngPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsToUnits = 64f;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency = true;
                EditorUtility.SetDirty(importer);
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(GateBarrierPngPath);
        }

        private static void FillRect(Texture2D tex, int x0, int y0, int x1, int y1, Color color)
        {
            x0 = Mathf.Clamp(x0, 0, tex.width - 1);
            x1 = Mathf.Clamp(x1, 0, tex.width);
            y0 = Mathf.Clamp(y0, 0, tex.height - 1);
            y1 = Mathf.Clamp(y1, 0, tex.height);
            for (int y = y0; y < y1; y++)
            {
                for (int x = x0; x < x1; x++)
                {
                    tex.SetPixel(x, y, color);
                }
            }
        }

        private static void FillDiamond(Texture2D tex, int cx, int cy, int halfW, int halfH, Color color)
        {
            for (int y = cy - halfH; y <= cy + halfH; y++)
            {
                if (y < 0 || y >= tex.height) continue;
                float dy = Mathf.Abs(y - cy) / (float)Mathf.Max(1, halfH);
                int span = Mathf.RoundToInt((1f - dy) * halfW);
                for (int x = cx - span; x <= cx + span; x++)
                {
                    if (x < 0 || x >= tex.width) continue;
                    tex.SetPixel(x, y, color);
                }
            }
        }

        private static int GetSpriteIndex(string spriteName)
        {
            int idx = spriteName.LastIndexOf('_');
            if (idx >= 0 && int.TryParse(spriteName.Substring(idx + 1), out int parsed))
                return parsed;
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

        private static AnimatorController BuildBossController(
            string controllerPath,
            Dictionary<string, (AnimationClip clip, bool isDefault)> stateClips)
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath) != null)
            {
                AssetDatabase.DeleteAsset(controllerPath);
            }

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            AnimatorStateMachine sm = controller.layers[0].stateMachine;

            for (int i = 0; i < RequiredStates.Length; i++)
            {
                string stateName = RequiredStates[i];
                var (clip, isDefault) = stateClips[stateName];
                int col = i % 3;
                int row = i / 3;
                AnimatorState st = sm.AddState(stateName, new Vector3(260 + col * 240, row * 70, 0));
                st.motion = clip;
                if (isDefault)
                {
                    sm.defaultState = st;
                }
            }

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static BossEnergyWave BuildEnergyWavePrefab(string prefabPath)
        {
            GameObject root = new GameObject("BossEnergyWave");
            try
            {
                var sr = root.AddComponent<SpriteRenderer>();
                sr.sortingOrder = 14;
                var wave = root.AddComponent<BossEnergyWave>();
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                return saved != null ? saved.GetComponent<BossEnergyWave>() : null;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static BossEnergyPillar BuildEnergyPillarPrefab(string prefabPath)
        {
            GameObject root = new GameObject("BossEnergyPillar");
            try
            {
                var sr = root.AddComponent<SpriteRenderer>();
                sr.sortingOrder = 13;
                var pillar = root.AddComponent<BossEnergyPillar>();
                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                return saved != null ? saved.GetComponent<BossEnergyPillar>() : null;
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static GameObject BuildTrojanGoliathPrefab(
            string prefabPath,
            Sprite defaultSprite,
            RuntimeAnimatorController controller,
            BossEnergyWave wavePrefab,
            BossEnergyPillar pillarPrefab)
        {
            GameObject root = new GameObject("TrojanGoliath");
            try
            {
                int enemyLayer = LayerMask.NameToLayer("Enemy");
                if (enemyLayer != -1)
                    root.layer = enemyLayer;

                TryAssignTag(root, "Enemy");

                var sr = root.AddComponent<SpriteRenderer>();
                sr.sprite = defaultSprite;
                sr.sortingOrder = 6;

                var anim = root.AddComponent<Animator>();
                anim.runtimeAnimatorController = controller;

                var rb = root.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Dynamic;
                rb.gravityScale = 3f;
                rb.freezeRotation = true;
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

                var col = root.AddComponent<BoxCollider2D>();
                col.size = new Vector2(1.9f, 3.8f);
                col.offset = new Vector2(0f, 1.9f);

                var boss = root.AddComponent<TrojanGoliathBoss>();
                SerializedObject so = new SerializedObject(boss);
                so.FindProperty("maxHealth").floatValue = 75f;
                so.FindProperty("currentHealth").floatValue = 75f;
                so.FindProperty("contactDamage").floatValue = 1f;
                so.FindProperty("knockbackForceToPlayer").floatValue = 8.5f;
                so.FindProperty("knockbackResistance").floatValue = 1f;
                so.FindProperty("bufferRewardOnKill").floatValue = 35f;
                so.FindProperty("dataPacketDropCount").intValue = 12;
                so.FindProperty("dataValuePerPacket").intValue = 10;
                so.FindProperty("autoDestroyOnDeath").boolValue = false;
                so.FindProperty("stayDefeatedPermanently").boolValue = true;
                so.FindProperty("deathAnimDuration").floatValue = 1.4f;
                so.FindProperty("arenaMinX").floatValue = 23.0f;
                so.FindProperty("arenaMaxX").floatValue = 41.0f;
                so.FindProperty("arenaFloorY").floatValue = -14.055f;
                so.FindProperty("shieldBashTelegraph").floatValue = 0.85f;
                so.FindProperty("shieldBashTelegraphPhase2").floatValue = 0.72f;
                so.FindProperty("shieldBashSpeed").floatValue = 11.5f;
                so.FindProperty("shieldBashSpeedPhase2").floatValue = 13.0f;
                so.FindProperty("areaSlamTelegraph").floatValue = 0.90f;
                so.FindProperty("areaSlamTelegraphPhase2").floatValue = 0.75f;
                so.FindProperty("energyWaveTelegraph").floatValue = 0.85f;
                so.FindProperty("energyWaveTelegraphPhase2").floatValue = 0.72f;
                so.FindProperty("energyWaveSpeed").floatValue = 9.5f;
                so.FindProperty("energyWaveSpeedPhase2").floatValue = 11.2f;
                so.FindProperty("summonPillarsTelegraph").floatValue = 0.65f;
                so.FindProperty("stunDuration").floatValue = 2.2f;
                so.FindProperty("energyWavePrefab").objectReferenceValue = wavePrefab;
                so.FindProperty("energyPillarPrefab").objectReferenceValue = pillarPrefab;
                so.ApplyModifiedPropertiesWithoutUndo();

                return PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        public static bool EnsureBossInOpenRoom4Scene()
        {
            GameObject bossPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsFolder + "/TrojanGoliath.prefab");
            Sprite gateBarrierSprite = AssetDatabase.LoadAssetAtPath<Sprite>(GateBarrierPngPath);
            if (bossPrefab == null || gateBarrierSprite == null)
            {
                return false;
            }

            Scene room4 = EditorSceneManager.GetActiveScene();
            if (!room4.IsValid() || room4.path != Room4ScenePath)
            {
                return false;
            }

            PopulateBossInOpenScene(room4, bossPrefab, gateBarrierSprite);
            return true;
        }

        private static bool PlaceBossInRoom4Scene(GameObject bossPrefab, Sprite gateBarrierSprite)
        {
            if (bossPrefab == null || !File.Exists(Room4ScenePath))
            {
                Debug.LogWarning($"[SetupBossTool] Room4 scene or boss prefab missing ({Room4ScenePath}).");
                return false;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return false;

            string previousScenePath = SceneManager.GetActiveScene().path;
            Scene room4 = EditorSceneManager.OpenScene(Room4ScenePath, OpenSceneMode.Single);

            PopulateBossInOpenScene(room4, bossPrefab, gateBarrierSprite);

            EditorSceneManager.MarkSceneDirty(room4);
            EditorSceneManager.SaveScene(room4);

            if (!string.IsNullOrEmpty(previousScenePath) && previousScenePath != Room4ScenePath)
            {
                EditorSceneManager.OpenScene(previousScenePath, OpenSceneMode.Single);
            }

            return true;
        }

        private static void PopulateBossInOpenScene(Scene room4, GameObject bossPrefab, Sprite gateBarrierSprite)
        {
            // Remove old Boss_TrojanGoliath root cleanly without touching any SetupBackgroundTool objects
            GameObject[] rootObjects = room4.GetRootGameObjects();
            for (int i = 0; i < rootObjects.Length; i++)
            {
                if (rootObjects[i] != null && rootObjects[i].name == "Boss_TrojanGoliath")
                {
                    Object.DestroyImmediate(rootObjects[i]);
                }
            }

            GameObject arenaRoot = new GameObject("Boss_TrojanGoliath");
            BossArenaController arenaController = arenaRoot.AddComponent<BossArenaController>();

            // 1. Boss instance at (30.0, -14.05, 0), facing +1
            GameObject bossObj = (GameObject)PrefabUtility.InstantiatePrefab(bossPrefab);
            bossObj.name = "TrojanGoliath";
            bossObj.transform.SetParent(arenaRoot.transform, true);
            bossObj.transform.position = new Vector3(30.0f, -14.05f, 0f);
            TrojanGoliathBoss bossComp = bossObj.GetComponent<TrojanGoliathBoss>();
            if (bossComp != null)
            {
                SerializedObject bossSo = new SerializedObject(bossComp);
                bossSo.FindProperty("arenaMinX").floatValue = 23.0f;
                bossSo.FindProperty("arenaMaxX").floatValue = 41.0f;
                bossSo.FindProperty("arenaFloorY").floatValue = -14.055f;
                bossSo.ApplyModifiedPropertiesWithoutUndo();
            }

            // 2. Encounter trigger at (34.5, -11.5, 0), size (16.0, 6.0)
            GameObject triggerObj = new GameObject("BossEncounterTrigger");
            triggerObj.transform.SetParent(arenaRoot.transform, true);
            triggerObj.transform.position = new Vector3(34.5f, -11.5f, 0f);
            BoxCollider2D triggerCol = triggerObj.AddComponent<BoxCollider2D>();
            triggerCol.isTrigger = true;
            triggerCol.size = new Vector2(16.0f, 6.0f);

            // 3. Post-boss energy gate at (21.35, -9.40, 0), size (0.75, 9.40)
            GameObject gateObj = new GameObject("BossGate_PostBoss");
            gateObj.transform.SetParent(arenaRoot.transform, true);
            gateObj.transform.position = new Vector3(21.35f, -9.40f, 0f);
            BoxCollider2D gateCol = gateObj.AddComponent<BoxCollider2D>();
            gateCol.isTrigger = false;
            SpriteRenderer gateSr = gateObj.AddComponent<SpriteRenderer>();
            gateSr.sprite = gateBarrierSprite;
            gateSr.color = new Color(0.72f, 0.30f, 1f, 0.88f);
            gateSr.sortingOrder = 15;
            // Gate barrier texture is 64x256 @ 64 PPU => 1u x 4u native -> scale to (0.75, 9.40)
            gateObj.transform.localScale = new Vector3(0.75f, 9.40f / 4.0f, 1f);
            // Keep BoxCollider2D world size exactly (0.75, 9.40) under localScale (0.75, 2.35)
            gateCol.size = new Vector2(1.0f, 4.0f);
            gateObj.SetActive(false);

            // 4. Wire references on BossArenaController
            SerializedObject arenaSo = new SerializedObject(arenaController);
            arenaSo.FindProperty("boss").objectReferenceValue = bossComp;
            arenaSo.FindProperty("encounterTrigger").objectReferenceValue = triggerCol;
            arenaSo.FindProperty("postBossGate").objectReferenceValue = gateObj;
            arenaSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath))
                return;

            string[] parts = assetPath.Split('/');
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

        private static void TryAssignTag(GameObject go, string tagName)
        {
            foreach (string existing in UnityEditorInternal.InternalEditorUtility.tags)
            {
                if (existing == tagName)
                {
                    go.tag = tagName;
                    return;
                }
            }
        }
    }
}
