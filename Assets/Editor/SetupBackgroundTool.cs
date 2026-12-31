#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using KernelKnight.Environment;
using KernelKnight.Gameplay;

namespace KernelKnight.Editor
{
    [InitializeOnLoad]
    public static class SetupBackgroundTool
    {
        private const string PrefKey = "KernelKnight_CyberLootInventory_V48";
        private const string Room4LootAndBossSyncPrefKey = "KernelKnight_Room4LootAndBossSync_V49";
        private const string ShowPlatformColorsPrefKey = "KernelKnight_ShowPlatformColors";
        private const string PlatformOverlayAssetPath = "Assets/Art/VFX/PlatformOverlayBox.png";
        private static Sprite cachedPlatformOverlaySprite;
        private static bool ShowPlatformColors => EditorPrefs.GetBool(ShowPlatformColorsPrefKey, true);
        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string SelectProfileScenePath = "Assets/Scenes/SelectProfile.unity";
        private const string TutorialIntroScenePath = "Assets/Scenes/TutorialIntro.unity";
        private const string IntroDialogueScenePath = "Assets/Scenes/IntroDialogue.unity";
        private const string Room1ScenePath = "Assets/Scenes/Room1_AethelCitadel.unity";
        private const string Cavern1ScenePath = "Assets/Scenes/Cavern1_Ethereal.unity";
        private const string Cavern2ScenePath = "Assets/Scenes/Cavern2_GothicArena.unity";
        private const string Room2ScenePath = "Assets/Scenes/Room2.unity";
        private const string Room3ScenePath = "Assets/Scenes/Room3_Underground.unity";
        private const string Room4ScenePath = "Assets/Scenes/Room4_DeepUnderground.unity";
        private const string IntroDialogueSceneName = "IntroDialogue";
        private const string Room1SceneName = "Room1_AethelCitadel";
        private const string Cavern1SceneName = "Cavern1_Ethereal";
        private const string Cavern2SceneName = "Cavern2_GothicArena";
        private const string Room2SceneName = "Room2";
        private const string Room3SceneName = "Room3_Underground";
        private const string Room4SceneName = "Room4_DeepUnderground";

        private const string RoomsArtFolder = "Assets/Art/Backgrounds/CitadelRooms";
        private const string CavernMapsFolder = "Assets/Art/Backgrounds/CavernMaps";
        private const string ObstaclesArtFolder = "Assets/Art/Obstacles";
        private const string ElectricArcVfxFolder = "Assets/Art/VFX/ElectricArc";
        private const string Floor1ArtFolder = RoomsArtFolder + "/Lantai_1_UpperCitadel";
        private const string Floor2ArtFolder = RoomsArtFolder + "/Lantai_2_Underground";
        private const string Floor3ArtFolder = RoomsArtFolder + "/Lantai_3_DeepUnderground";

        private const string Room1AssetPath = Floor1ArtFolder + "/CitadelBackground.jpg";
        private const string PlatformAssetPath = "Assets/Animation/land/platform.psd";
        private const string Lantai1P0aMoonlitAssetPath = Floor1ArtFolder + "/aegis_lantai1_00a_moonlit_entry.png";
        private const string Lantai1P0bRampartsAssetPath = Floor1ArtFolder + "/aegis_lantai1_00b_outer_ramparts.png";
        private const string Lantai1P1ApproachAssetPath = Floor1ArtFolder + "/aegis_lantai1_01_approach.png";
        private const string Lantai1P2KiriAssetPath = Floor1ArtFolder + "/aegis_lantai1_02_kiri.png";
        private const string Lantai1P3TengahAssetPath = Floor1ArtFolder + "/aegis_lantai1_03_tengah.png";
        private const string Lantai1P4KananAssetPath = Floor1ArtFolder + "/aegis_lantai1_04_kanan.png";
        private const string Lantai1P5SanctumAssetPath = Floor1ArtFolder + "/aegis_lantai1_05_coresanctum.png";
        private const string AegisLowerP1AssetPath = Floor2ArtFolder + "/Aegis_Room_1_Color.png";
        private const string AegisLowerP2AssetPath = Floor2ArtFolder + "/Aegis_Room_2_Color.png";
        private const string AegisLowerP3AssetPath = Floor2ArtFolder + "/Aegis_Room_3_Color.png";
        private const string AegisLowerP4AssetPath = Floor2ArtFolder + "/Aegis_Room_4_Color.png";
        private const string AegisLowerP5AssetPath = Floor2ArtFolder + "/Aegis_Room_6_Color.png";
        private const string AegisLowerP6AssetPath = Floor2ArtFolder + "/Aegis_Room_5_Color.png";
        private const string AegisLowerP7AssetPath = Floor2ArtFolder + "/new.png";
        private const string AegisLowerP8AssetPath = Floor2ArtFolder + "/Benteng neon dengan dinding penutup.png";
        private const string DeepPostBossAssetPath = Floor3ArtFolder + "/Aegis_Underground_Ruang_Pasca_Bos.png";
        private const string DeepBossArenaAssetPath = Floor3ArtFolder + "/Aegis_Underground_06_Arena_Bos.png";
        private const string DeepKontrolAssetPath = Floor3ArtFolder + "/Aegis_Underground_05_Ruang_Kontrol.png";
        private const string DeepMaintenanceAssetPath = Floor3ArtFolder + "/Aegis_Underground_04_Ruang_Maintenance.png";
        private const string DeepRelayAssetPath = Floor3ArtFolder + "/Aegis_Underground_03_Ruang_Relay.png";
        private const string DeepKorsletAssetPath = Floor3ArtFolder + "/Aegis_Underground_02_Jalur_Korslet.png";
        private const string DeepPorosMasukAssetPath = Floor3ArtFolder + "/Aegis_Underground_01_Poros_Masuk.png";
        private const string AdCrawlerPrefabPath = "Assets/Prefabs/Enemies/AdCrawler.prefab";
        private const string SpyMothPrefabPath = "Assets/Prefabs/Enemies/SpyMoth.prefab";
        private const float CorridorFloorNormY = 0.691f;
        private const float Room4CameraOrthoSize = 5.8f;

        private static readonly string[] ExtraScenesToRemove =
        {
            "Assets/Scenes/Room3_OuterRamparts.unity",
            "Assets/Scenes/Room4_CitadelGate.unity",
            "Assets/Scenes/Room5_CommandHall.unity",
            "Assets/Scenes/Room6_CoreSanctum.unity"
        };

        // Room 1 (Room1_AethelCitadel): 1024x512 @ 100 PPU -> 26.52 x 13.26
        private const float Room1Scale = 2.5898438f;
        private const float Room1HalfWidth = 13.26f;
        private const float Room1HalfHeight = 6.63f;
        private const float Room1CameraOrthoSize = 6.5f;

        // Hilmi Cavern Maps (4 seamless panels each, scaled to exact ZoneHeight = 17.28)
        // MapBolong: 4 x 448x592 -> scale = 17.28 / 5.92 = 2.91892, total width = 52.307u
        private const float MapBolongScale = ZoneHeight / 5.92f;
        private const float MapBolongRenderScale = MapBolongScale + 0.004f;
        private const float MapBolongPanelWidth = 4.48f * MapBolongScale;
        private const float MapBolongTotalWidth = MapBolongPanelWidth * 4f;
        // EtherealCavern & GothicCrystalArena: 4 x 512x684 -> scale = 17.28 / 6.84 = 2.52632, total width = 51.739u
        private const float CavernScale = ZoneHeight / 6.84f;
        private const float CavernRenderScale = CavernScale + 0.004f;
        private const float CavernPanelWidth = 5.12f * CavernScale;
        private const float CavernTotalWidth = CavernPanelWidth * 4f;

        // Room 2 standard zones: 1024x576 @ 100 PPU * 3.0 = 30.72 x 17.28
        private const float ZoneScale = 3.0f;
        private const float ZoneWidth = 10.24f * ZoneScale;      // 30.72 units
        private const float ZoneHeight = 5.76f * ZoneScale;      // 17.28 units
        private const float ZoneHalfWidth = ZoneWidth * 0.5f;    // 15.36 units
        private const float ZoneHalfHeight = ZoneHeight * 0.5f;  // 8.64 units
        private const float Room2CameraOrthoSize = 6.2f;

        // Seamless 7-panel Lantai 1 panorama:
        // P0a (925) + P0b (925) + P1 (925) + P2 (724) + P3 (724) + P4 (724) + P5 (925) x 724 @ 100 PPU -> total 5872x724
        // Scaled to match exact ZoneHeight (17.28): scale = 17.28 / 7.24 = 2.3867403
        private const float AegisPanelScale = ZoneHeight / 7.24f;
        private const float AegisPanelRenderScale = AegisPanelScale + 0.002f;
        private const float AegisPanelWidth = ZoneHeight;                       // 17.28 units (724px square)
        private const float AegisSidePanelWidth = 9.25f * AegisPanelScale;      // 22.07735 units (925px wide)
        // HD Lower Hall panels (1254x1254 @ 100 PPU -> scaled to exact ZoneHeight = 17.28)
        private const float LowerHDScale = ZoneHeight / 12.54f;
        private const float LowerHDRenderScale = LowerHDScale + 0.002f;
        private const float LowerP4BridgeOffset = AegisPanelWidth * 0.125f; // +2.16u so P3's left banner arch seamlessly bridges P2 -> P4

        private struct PlatformSpec
        {
            public string Name;
            public float MinX;
            public float MaxX;
            public float TopY;
            public float Thickness;
            public bool OneWay;
            public bool UseWideSprite;

            public PlatformSpec(string name, float minX, float maxX, float topY, float thickness, bool oneWay, bool useWideSprite)
            {
                Name = name;
                MinX = minX;
                MaxX = maxX;
                TopY = topY;
                Thickness = thickness;
                OneWay = oneWay;
                UseWideSprite = useWideSprite;
            }
        }

        private struct ObstacleSpritePack
        {
            public Sprite Spikes;
            public Sprite EmitterPylon;
            public Sprite VerticalLaser;
            public Sprite ElectricFloor;
            public Sprite CrumblingPlatform;
            public Sprite TerminalBeacon;
            public Sprite CheckpointConsole;
            public Sprite[] ElectricArcFrames;
        }

        private class ZoneSpec
        {
            public string ZoneName;
            public string ImagePath;
            public float EntryFloorNormY;
            public PlatformSpec[] Platforms;
        }

        private static readonly ZoneSpec[] Room2Zones = new ZoneSpec[]
        {
            // ZONE 1: Moonlit Sky-Bridge Approach
            new ZoneSpec
            {
                ZoneName = "Zone1_MoonlitApproach",
                ImagePath = $"{Floor1ArtFolder}/Room1_MoonlitApproach.jpg",
                EntryFloorNormY = 0.856f,
                Platforms = new[]
                {
                    new PlatformSpec("Floor_Main",         0.00f, 1.00f, 0.856f, 1.10f, oneWay: false, useWideSprite: true),
                    new PlatformSpec("Plat_LeftTerminal",  0.17f, 0.37f, 0.625f, 0.80f, oneWay: true,  useWideSprite: false),
                    new PlatformSpec("Plat_RightCrates",   0.57f, 0.78f, 0.767f, 0.80f, oneWay: true,  useWideSprite: false),
                    new PlatformSpec("Plat_RightBalcony",  0.83f, 1.00f, 0.415f, 0.80f, oneWay: true,  useWideSprite: false),
                }
            },

            // ZONE 2: Citadel Horizon Terrace
            new ZoneSpec
            {
                ZoneName = "Zone2_CitadelHorizon",
                ImagePath = $"{Floor1ArtFolder}/Room2_CitadelHorizon.jpg",
                EntryFloorNormY = 0.847f,
                Platforms = new[]
                {
                    new PlatformSpec("Floor_Main",          0.00f, 0.84f, 0.847f, 1.10f, oneWay: false, useWideSprite: true),
                    new PlatformSpec("Floor_RightStep",     0.82f, 1.00f, 0.788f, 1.10f, oneWay: false, useWideSprite: false),
                    new PlatformSpec("Plat_LeftBalcony",    0.00f, 0.17f, 0.542f, 0.80f, oneWay: true,  useWideSprite: false),
                    new PlatformSpec("Plat_RightBalcony",   0.85f, 1.00f, 0.385f, 0.80f, oneWay: true,  useWideSprite: false),
                }
            },

            // ZONE 4: The Grand Citadel Gate
            new ZoneSpec
            {
                ZoneName = "Zone4_CitadelGate",
                ImagePath = $"{Floor1ArtFolder}/Room4_CitadelGate.jpg",
                EntryFloorNormY = 0.735f,
                Platforms = new[]
                {
                    new PlatformSpec("Floor_Courtyard",     0.15f, 0.85f, 0.805f, 1.10f, oneWay: false, useWideSprite: true),
                    new PlatformSpec("Floor_LeftLedge",     0.00f, 0.18f, 0.735f, 1.00f, oneWay: false, useWideSprite: false),
                    new PlatformSpec("Floor_RightLedge",    0.83f, 1.00f, 0.735f, 1.00f, oneWay: false, useWideSprite: false),
                    new PlatformSpec("Plat_LeftUpper",      0.00f, 0.10f, 0.562f, 0.75f, oneWay: true,  useWideSprite: false),
                }
            },

            // ZONE 6: Kernel Core Sanctum (Final Boss Arena)
            new ZoneSpec
            {
                ZoneName = "Zone6_CoreSanctum",
                ImagePath = $"{Floor1ArtFolder}/Room6_CoreSanctum.jpg",
                EntryFloorNormY = 0.872f,
                Platforms = new[]
                {
                    new PlatformSpec("Floor_BossArena",        0.00f, 1.00f, 0.872f, 1.10f, oneWay: false, useWideSprite: true),
                    new PlatformSpec("Plat_LeftBalcony",       0.00f, 0.18f, 0.587f, 0.80f, oneWay: true,  useWideSprite: false),
                    new PlatformSpec("Plat_RightMidBalcony",   0.84f, 1.00f, 0.597f, 0.80f, oneWay: true,  useWideSprite: false),
                    new PlatformSpec("Plat_RightHighBalcony",  0.88f, 1.00f, 0.389f, 0.80f, oneWay: true,  useWideSprite: false),
                }
            }
        };

        static SetupBackgroundTool()
        {
            EditorApplication.delayCall += TryAutoSetup;
        }

        private static void TryAutoSetup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                return;
            }

            if (!File.Exists(Lantai1P0aMoonlitAssetPath))
            {
                return;
            }

            if (!EditorPrefs.GetBool(PrefKey, false))
            {
                if (BuildTwoScenesWithSixConnectedZonesInRoom2())
                {
                    EditorPrefs.SetBool(PrefKey, true);
                    EditorPrefs.SetBool(Room4LootAndBossSyncPrefKey, true);
                }
                return;
            }

            if (!EditorPrefs.GetBool(Room4LootAndBossSyncPrefKey, false))
            {
                if (EnsureRoom4CollectiblesAndBossPresent())
                {
                    EditorPrefs.SetBool(Room4LootAndBossSyncPrefKey, true);
                }
            }
        }

        private static bool EnsureRoom4CollectiblesAndBossPresent()
        {
            if (!File.Exists(Room4ScenePath))
            {
                return false;
            }

            string previousScenePath = EditorSceneManager.GetActiveScene().path;
            var room4 = EditorSceneManager.OpenScene(Room4ScenePath, OpenSceneMode.Single);
            bool modified = false;

            GameObject arena = GameObject.Find("TestArena");
            if (arena != null)
            {
                Transform loot = GetOrCreateChild(arena.transform, "Collectibles");
                if (loot.Find("Chip_L3_FirewallPlating") == null ||
                    loot.Find("DataCore_L3_Maintenance") == null ||
                    loot.Find("Key_L3_KernelKey") == null)
                {
                    float postBossW = 15.36f * LowerHDScale;
                    float bossW = 18.81f * LowerHDScale;
                    float bossH = 18.34f * LowerHDScale;
                    float corrW = AegisPanelWidth;
                    float p0MinX = 0f;
                    float p6MinX = p0MinX + postBossW;
                    float p5MinX = p6MinX + bossW;
                    float p4MinX = p5MinX + corrW;
                    float p3MinX = p4MinX + corrW;
                    float p2MinX = p3MinX + corrW;
                    float p1MinX = p2MinX + corrW;
                    float bossFloorTopY = ZoneHalfHeight - (0.898f * bossH);

                    if (loot.Find("Chip_L3_FirewallPlating") == null)
                        AddWorldCollectible(loot, "Chip_L3_FirewallPlating", new Vector3(p1MinX + (0.510f * corrW), ZoneMapY(0.422f, 0f) + 0.90f, 0f), WorldCollectibleKind.KernelChip, ProfileSaveSystem.ChipFirewallPlating, "FIREWALL PLATING", "+1 Max Integrity Heart");
                    if (loot.Find("DataCore_L3_Maintenance") == null)
                        AddWorldCollectible(loot, "DataCore_L3_Maintenance", new Vector3(p4MinX + (0.780f * corrW), ZoneMapY(0.392f, 0f) + 0.90f, 0f), WorldCollectibleKind.DataCoreCube, string.Empty, "DATA CORE CUBE", "Maintenance Catwalk Cache", 50);
                    if (loot.Find("Key_L3_KernelKey") == null)
                        AddWorldCollectible(loot, "Key_L3_KernelKey", new Vector3(p0MinX + (0.360f * postBossW), bossFloorTopY + 1.05f, 0f), WorldCollectibleKind.BackupKey, ProfileSaveSystem.KeyKernel, "KERNEL BACKUP KEY", "Core Kernel Vault");

                    EditorUtility.SetDirty(loot.gameObject);
                    modified = true;
                }
            }

            if (GameObject.Find("Boss_TrojanGoliath") == null && SetupBossTool.EnsureBossInOpenRoom4Scene())
            {
                modified = true;
            }

            if (modified)
            {
                EditorSceneManager.MarkSceneDirty(room4);
                EditorSceneManager.SaveScene(room4);
                AssetDatabase.SaveAssets();
                Debug.Log("<color=cyan><b>[Kernel Knight]</b> Room4_DeepUnderground tersinkron: Boss Trojan Goliath + 3 Cyber Loot (Chip, Data Core, Kernel Backup Key) aktif bersama!</color>");
            }

            if (!string.IsNullOrEmpty(previousScenePath) && previousScenePath != Room4ScenePath && File.Exists(previousScenePath))
            {
                EditorSceneManager.OpenScene(previousScenePath, OpenSceneMode.Single);
            }

            return true;
        }

        [MenuItem("Tools/Kernel Knight/5. Gabungkan 6 Area Terhubung di Room 2 (Tanpa Scene Baru)", priority = 5)]
        public static void MenuBuildCombinedRoom2()
        {
            if (BuildTwoScenesWithSixConnectedZonesInRoom2())
            {
                EditorPrefs.SetBool(PrefKey, true);
            }
        }

        [MenuItem("Tools/Kernel Knight/6. Toggle Warna Platform (Tampilkan / Sembunyikan)", priority = 6)]
        public static void MenuTogglePlatformColors()
        {
            bool next = !ShowPlatformColors;
            EditorPrefs.SetBool(ShowPlatformColorsPrefKey, next);
            if (BuildTwoScenesWithSixConnectedZonesInRoom2())
            {
                EditorPrefs.SetBool(PrefKey, true);
            }
            Debug.Log($"<color=cyan><b>[Kernel Knight]</b> Warna platform sekarang: {(next ? "TAMPIL (Cyan=Tembus, Hijau=Solid)" : "TERSEMBUNYI (Bersih)")}</color>");
        }

        public static bool BuildTwoScenesWithSixConnectedZonesInRoom2()
        {
            var landSprites = AssetDatabase.LoadAllAssetsAtPath(PlatformAssetPath).OfType<Sprite>().ToArray();
            Sprite wideSprite = landSprites.FirstOrDefault(s => s.name == "platform_0");
            if (wideSprite == null) wideSprite = landSprites.ElementAtOrDefault(0);
            Sprite smallSprite = landSprites.FirstOrDefault(s => s.name == "platform_2");
            if (smallSprite == null) smallSprite = landSprites.ElementAtOrDefault(2);

            Sprite[] mapBolongSprites = new[]
            {
                ImportAndLoadBackgroundSprite(CavernMapsFolder + "/MapBolong/map_bolong_part_1.png"),
                ImportAndLoadBackgroundSprite(CavernMapsFolder + "/MapBolong/map_bolong_part_2.png"),
                ImportAndLoadBackgroundSprite(CavernMapsFolder + "/MapBolong/map_bolong_part_3.png"),
                ImportAndLoadBackgroundSprite(CavernMapsFolder + "/MapBolong/map_bolong_part_4.png")
            };
            Sprite[] etherealCavernSprites = new[]
            {
                ImportAndLoadBackgroundSprite(CavernMapsFolder + "/EtherealCavern/ethereal_cavern_part_1.png"),
                ImportAndLoadBackgroundSprite(CavernMapsFolder + "/EtherealCavern/ethereal_cavern_part_2.png"),
                ImportAndLoadBackgroundSprite(CavernMapsFolder + "/EtherealCavern/ethereal_cavern_part_3.png"),
                ImportAndLoadBackgroundSprite(CavernMapsFolder + "/EtherealCavern/ethereal_cavern_part_4.png")
            };
            Sprite[] gothicArenaSprites = new[]
            {
                ImportAndLoadBackgroundSprite(CavernMapsFolder + "/GothicCrystalArena/gothic_crystal_arena_part_1.png"),
                ImportAndLoadBackgroundSprite(CavernMapsFolder + "/GothicCrystalArena/gothic_crystal_arena_part_2.png"),
                ImportAndLoadBackgroundSprite(CavernMapsFolder + "/GothicCrystalArena/gothic_crystal_arena_part_3.png"),
                ImportAndLoadBackgroundSprite(CavernMapsFolder + "/GothicCrystalArena/gothic_crystal_arena_part_4.png")
            };
            Sprite[] lantai1Sprites = new[]
            {
                ImportAndLoadBackgroundSprite(Lantai1P0aMoonlitAssetPath),
                ImportAndLoadBackgroundSprite(Lantai1P0bRampartsAssetPath),
                ImportAndLoadBackgroundSprite(Lantai1P1ApproachAssetPath),
                ImportAndLoadBackgroundSprite(Lantai1P2KiriAssetPath),
                ImportAndLoadBackgroundSprite(Lantai1P3TengahAssetPath),
                ImportAndLoadBackgroundSprite(Lantai1P4KananAssetPath),
                ImportAndLoadBackgroundSprite(Lantai1P5SanctumAssetPath)
            };
            for (int i = 0; i < lantai1Sprites.Length; i++)
            {
                if (lantai1Sprites[i] == null)
                {
                    Debug.LogError($"[Kernel Knight] Gagal memuat panel seamless Lantai 1 index {i}");
                    return false;
                }
            }
            Sprite[] aegisLowerSprites = new[]
            {
                ImportAndLoadBackgroundSprite(AegisLowerP1AssetPath),
                ImportAndLoadBackgroundSprite(AegisLowerP2AssetPath),
                ImportAndLoadBackgroundSprite(AegisLowerP3AssetPath),
                ImportAndLoadBackgroundSprite(AegisLowerP4AssetPath),
                ImportAndLoadBackgroundSprite(AegisLowerP5AssetPath),
                ImportAndLoadBackgroundSprite(AegisLowerP6AssetPath),
                ImportAndLoadBackgroundSprite(AegisLowerP7AssetPath),
                ImportAndLoadBackgroundSprite(AegisLowerP8AssetPath)
            };
            Sprite[] deepSprites = new[]
            {
                ImportAndLoadBackgroundSprite(DeepPostBossAssetPath),
                ImportAndLoadBackgroundSprite(DeepBossArenaAssetPath),
                ImportAndLoadBackgroundSprite(DeepKontrolAssetPath),
                ImportAndLoadBackgroundSprite(DeepMaintenanceAssetPath),
                ImportAndLoadBackgroundSprite(DeepRelayAssetPath),
                ImportAndLoadBackgroundSprite(DeepKorsletAssetPath),
                ImportAndLoadBackgroundSprite(DeepPorosMasukAssetPath)
            };

            // Generate / load crisp neon obstacle & checkpoint sprites under Assets/Art/Obstacles/
            ObstacleSpritePack obstacleSprites = EnsureObstacleSprites();
            cachedPlatformOverlaySprite = LoadObstacleArtSprite(PlatformOverlayAssetPath);

            // 1. Build Room1_AethelCitadel (Prologue Start) using Hilmi's 4-panel MapBolong (closed right wall -> must drop down hole to Cavern1_Ethereal!)
            var room1Scene = EditorSceneManager.OpenScene(Room1ScenePath, OpenSceneMode.Single);
            ConfigureRoom1Scene(mapBolongSprites);
            EditorSceneManager.MarkSceneDirty(room1Scene);
            EditorSceneManager.SaveScene(room1Scene);

            // 2. Clean up legacy extra scenes
            foreach (string extraScene in ExtraScenesToRemove)
            {
                if (File.Exists(extraScene))
                {
                    AssetDatabase.DeleteAsset(extraScene);
                }
            }

            // 3. Clone canonical Room1_AethelCitadel into all connected gameplay scenes so Bit & Camera stay consistent everywhere
            EditorSceneManager.SaveScene(room1Scene, Cavern1ScenePath, saveAsCopy: true);
            EditorSceneManager.SaveScene(room1Scene, Cavern2ScenePath, saveAsCopy: true);
            EditorSceneManager.SaveScene(room1Scene, Room2ScenePath, saveAsCopy: true);
            EditorSceneManager.SaveScene(room1Scene, Room3ScenePath, saveAsCopy: true);
            EditorSceneManager.SaveScene(room1Scene, Room4ScenePath, saveAsCopy: true);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 3b. Open Cavern1_Ethereal.unity (Hilmi's EtherealCavern)
            var cavern1Scene = EditorSceneManager.OpenScene(Cavern1ScenePath, OpenSceneMode.Single);
            ConfigureCavern1EtherealScene(etherealCavernSprites);
            EditorSceneManager.MarkSceneDirty(cavern1Scene);
            EditorSceneManager.SaveScene(cavern1Scene);

            // 3c. Open Cavern2_GothicArena.unity (Hilmi's GothicCrystalArena -> right exit enters IntroDialogue NPC room!)
            var cavern2Scene = EditorSceneManager.OpenScene(Cavern2ScenePath, OpenSceneMode.Single);
            ConfigureCavern2GothicArenaScene(gothicArenaSprites);
            EditorSceneManager.MarkSceneDirty(cavern2Scene);
            EditorSceneManager.SaveScene(cavern2Scene);

            // 3d. Rebuild IntroDialogue.unity (Cathedral Old Admin NPC bridging Cavern2_GothicArena <-> Room2)
            global::IntroDialogueSceneBuilder.BuildIntroDialogueSceneAsset();

            // 4. Open Room2.unity and assemble the 7-panel 100% seamless Upper Citadel panorama + obstacles & checkpoints
            var room2Scene = EditorSceneManager.OpenScene(Room2ScenePath, OpenSceneMode.Single);
            ConfigureCombinedRoom2Scene(lantai1Sprites, obstacleSprites);
            EditorSceneManager.MarkSceneDirty(room2Scene);
            EditorSceneManager.SaveScene(room2Scene);

            // 5. Open Room3_Underground.unity and assemble the 8-panel Underground Hall + obstacles & checkpoints
            var room3Scene = EditorSceneManager.OpenScene(Room3ScenePath, OpenSceneMode.Single);
            ConfigureRoom3UndergroundScene(aegisLowerSprites, wideSprite, smallSprite, obstacleSprites);
            EditorSceneManager.MarkSceneDirty(room3Scene);
            EditorSceneManager.SaveScene(room3Scene);

            // 6. Open Room4_DeepUnderground.unity and assemble the 7-panel Deep Underground + Boss Arena + obstacles & checkpoint
            var room4Scene = EditorSceneManager.OpenScene(Room4ScenePath, OpenSceneMode.Single);
            ConfigureRoom4DeepUndergroundScene(deepSprites, wideSprite, smallSprite, obstacleSprites);
            EditorSceneManager.MarkSceneDirty(room4Scene);
            EditorSceneManager.SaveScene(room4Scene);

            // 7. Register all 10 scenes in chronological progression order and return to Room1_AethelCitadel!
            RegisterScenesInBuildSettings(new[]
            {
                MainMenuScenePath,
                SelectProfileScenePath,
                TutorialIntroScenePath,
                Room1ScenePath,
                Cavern1ScenePath,
                Cavern2ScenePath,
                IntroDialogueScenePath,
                Room2ScenePath,
                Room3ScenePath,
                Room4ScenePath
            });
            EditorSceneManager.OpenScene(Room1ScenePath, OpenSceneMode.Single);
            AssetDatabase.SaveAssets();

            Debug.Log("<color=cyan><b>[Kernel Knight]</b> SUKSES V48! Semua 6 room + IntroDialogue + TutorialIntro sudah dilengkapi Cyber Loot (3 Backup Keys, 4 Kernel Chips, 7 Data Core Cubes), Inventory [I], Minimap [Tab], Upgrade Checkpoint [U], & Corrupted Data Leak!</color>");
            return true;
        }

        private static void ConfigureRoom1Scene(Sprite[] mapBolongSprites)
        {
            DestroyIfExists("Background");
            DestroyIfExists("TestArena");
            DestroyIfExists("TestEnemies");
            DestroyIfExists("Enemies");
            DestroyIfExists("Obstacles");
            DestroyIfExists("Checkpoints");

            GameObject bgRoot = new GameObject("Background");
            bgRoot.transform.position = new Vector3(0f, 0f, 10f);

            GameObject mapGroup = new GameObject("MapBolong_BG");
            mapGroup.transform.SetParent(bgRoot.transform, false);
            for (int i = 0; i < 4; i++)
            {
                float centerX = (i * MapBolongPanelWidth) + (MapBolongPanelWidth * 0.5f);
                GameObject pGo = new GameObject($"MapBolong_Part_{i + 1}");
                pGo.transform.SetParent(mapGroup.transform, false);
                pGo.transform.localPosition = new Vector3(centerX, 0f, 0f);
                pGo.transform.localRotation = Quaternion.identity;
                pGo.transform.localScale = new Vector3(MapBolongRenderScale, MapBolongRenderScale, 1f);

                var sr = pGo.AddComponent<SpriteRenderer>();
                if (mapBolongSprites != null && i < mapBolongSprites.Length && mapBolongSprites[i] != null)
                {
                    sr.sprite = mapBolongSprites[i];
                }
                sr.sortingOrder = -100;
                sr.color = Color.white;
                EditorUtility.SetDirty(pGo);
            }
            EditorUtility.SetDirty(mapGroup);
            EditorUtility.SetDirty(bgRoot);

            GameObject arena = new GameObject("TestArena");
            GameObject platRoot = new GameObject("MapBolong_Platforms");
            platRoot.transform.SetParent(arena.transform, false);

            // Split main stone colonnade floor around the cracked open hole (29.5% .. 45.5% of total width)
            float floorTopY = ZoneMapY(0.720f, 0f); // -3.80
            AddCustomWidthPlatform(platRoot.transform, "MapBolong_FloorLeft", 0f, MapBolongTotalWidth, 0.000f, 0.295f, 0.720f, 1.10f, oneWay: false, null, 0f);
            AddCustomWidthPlatform(platRoot.transform, "MapBolong_FloorRight", 0f, MapBolongTotalWidth, 0.455f, 1.000f, 0.720f, 1.10f, oneWay: false, null, 0f);
            AddCustomWidthPlatform(platRoot.transform, "MapBolong_TPillarPlat", 0f, MapBolongTotalWidth, 0.555f, 0.675f, 0.365f, 0.55f, oneWay: true, null, 0f);
            EditorUtility.SetDirty(platRoot);

            Transform transitions = GetOrCreateChild(arena.transform, "RoomTransitions");
            EnsureInvisibleCollider(transitions, "Room1_WallLeft", new Vector3(-0.3f, 0f, 0f), new Vector2(0.6f, ZoneHeight + 2f));
            EnsureInvisibleCollider(transitions, "Room1_WallRight", new Vector3(MapBolongTotalWidth + 0.3f, 0f, 0f), new Vector2(0.6f, ZoneHeight + 2f));
            EnsureInvisibleCollider(transitions, "Room1_Ceiling", new Vector3(MapBolongTotalWidth * 0.5f, ZoneHalfHeight + 0.3f, 0f), new Vector2(MapBolongTotalWidth + 2f, 0.6f));

            // Starting spawn on the left colonnade (New Game spawns right here; right wall closed so player drops down hole -> Cavern1 -> Cavern2 -> NPC -> Room2!)
            Vector3 room1IntroSpawnPos = new Vector3(MapBolongTotalWidth * 0.12f, floorTopY + 0.15f, 0f);
            EnsureSpawnPoint(transitions, "Spawn_IntroStart", room1IntroSpawnPos, facingDirection: 1);

            // Dropping down the cracked floor hole -> Cavern1_Ethereal
            float holeCenterX = MapBolongTotalWidth * 0.375f; // ~19.62
            EnsureTransitionTrigger(
                transitions,
                "Transition_ToCavern1",
                new Vector3(holeCenterX, -ZoneHalfHeight + 0.45f, 0f),
                new Vector2(8.0f, 1.3f),
                Cavern1SceneName,
                "FromTop"
            );
            EnsureSpawnPoint(transitions, "Spawn_FromCavern", new Vector3(holeCenterX, floorTopY + 0.50f, 0f), facingDirection: 1, launchVelocityY: 16.5f);

            // Deep safety net well below Transition_ToCavern1 so Bit can never fall into infinite void
            EnsureChasmRespawnTrigger(
                transitions,
                "ChasmRespawn_Bottom",
                new Vector3(MapBolongTotalWidth * 0.5f, -12.5f, 0f),
                new Vector2(MapBolongTotalWidth + 12f, 2.5f),
                room1IntroSpawnPos
            );

            GameObject bit = FindPlayerObject();
            if (bit != null)
            {
                bit.transform.position = new Vector3(MapBolongTotalWidth * 0.12f, floorTopY + 0.15f, 0f);
                bit.transform.localScale = Vector3.one;
                EditorUtility.SetDirty(bit);
            }

            SetupCameraFollow(
                new Vector2(0f, -ZoneHalfHeight),
                new Vector2(MapBolongTotalWidth, ZoneHalfHeight),
                Room2CameraOrthoSize,
                hasLowerChamber: false
            );

            // Spawn starter enemies cleanly on the right side of MapBolong (keeping spawn & cracked hole safe!)
            GameObject crawlerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AdCrawlerPrefabPath);
            GameObject mothPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SpyMothPrefabPath);
            if (crawlerPrefab != null || mothPrefab != null)
            {
                GameObject enemiesRoot = new GameObject("Enemies");
                SpawnEnemyInstance(enemiesRoot.transform, crawlerPrefab, "AdCrawler_R1_Colonnade", new Vector3(34.0f, floorTopY + 0.05f, 0f));
                SpawnEnemyInstance(enemiesRoot.transform, mothPrefab, "SpyMoth_R1_SkyArch", new Vector3(42.5f, 0.80f, 0f));
                EditorUtility.SetDirty(enemiesRoot);
            }

            // Starter optional reward on MapBolong's elevated T-pillar platform
            Transform r1Loot = GetOrCreateChild(arena.transform, "Collectibles");
            AddWorldCollectible(
                r1Loot,
                "DataCore_R1_TPillar",
                new Vector3(MapBolongTotalWidth * 0.615f, ZoneMapY(0.365f, 0f) + 0.90f, 0f),
                WorldCollectibleKind.DataCoreCube,
                string.Empty,
                "DATA CORE CUBE",
                "Colonnade Pillar Cache",
                dataAmount: 35);

            EditorUtility.SetDirty(arena);
        }

        private static void ConfigureCavern1EtherealScene(Sprite[] cavernSprites)
        {
            DestroyIfExists("Background");
            DestroyIfExists("TestArena");
            DestroyIfExists("TestEnemies");
            DestroyIfExists("Enemies");
            DestroyIfExists("Obstacles");
            DestroyIfExists("Checkpoints");

            GameObject bgRoot = new GameObject("Background");
            bgRoot.transform.position = new Vector3(0f, 0f, 10f);

            GameObject mapGroup = new GameObject("EtherealCavern_BG");
            mapGroup.transform.SetParent(bgRoot.transform, false);
            for (int i = 0; i < 4; i++)
            {
                float centerX = (i * CavernPanelWidth) + (CavernPanelWidth * 0.5f);
                GameObject pGo = new GameObject($"EtherealCavern_Part_{i + 1}");
                pGo.transform.SetParent(mapGroup.transform, false);
                pGo.transform.localPosition = new Vector3(centerX, 0f, 0f);
                pGo.transform.localRotation = Quaternion.identity;
                pGo.transform.localScale = new Vector3(CavernRenderScale, CavernRenderScale, 1f);

                var sr = pGo.AddComponent<SpriteRenderer>();
                if (cavernSprites != null && i < cavernSprites.Length && cavernSprites[i] != null)
                {
                    sr.sprite = cavernSprites[i];
                }
                sr.sortingOrder = -100;
                sr.color = Color.white;
                EditorUtility.SetDirty(pGo);
            }
            EditorUtility.SetDirty(mapGroup);
            EditorUtility.SetDirty(bgRoot);

            GameObject arena = new GameObject("TestArena");
            GameObject platRoot = new GameObject("EtherealCavern_Platforms");
            platRoot.transform.SetParent(arena.transform, false);

            // Main cavern floor (2 gently stepped levels matching artwork)
            float leftFloorTopY = ZoneMapY(0.855f, 0f);  // -6.13
            float rightFloorTopY = ZoneMapY(0.895f, 0f); // -6.83
            AddCustomWidthPlatform(platRoot.transform, "Cavern1_FloorLeft", 0f, CavernTotalWidth, 0.000f, 0.545f, 0.855f, 1.10f, oneWay: false, null, 0f);
            AddCustomWidthPlatform(platRoot.transform, "Cavern1_FloorRight", 0f, CavernTotalWidth, 0.540f, 1.000f, 0.895f, 1.10f, oneWay: false, null, 0f);

            // Crystal ledges & rock platforms
            AddCustomWidthPlatform(platRoot.transform, "Cavern1_LeftArchUpper", 0f, CavernTotalWidth, 0.000f, 0.140f, 0.255f, 0.55f, oneWay: true, null, 0f);
            AddCustomWidthPlatform(platRoot.transform, "Cavern1_LeftLowLedge", 0f, CavernTotalWidth, 0.000f, 0.145f, 0.595f, 0.55f, oneWay: true, null, 0f);
            AddCustomWidthPlatform(platRoot.transform, "Cavern1_LeftMidRock", 0f, CavernTotalWidth, 0.130f, 0.285f, 0.490f, 0.55f, oneWay: true, null, 0f);
            AddCustomWidthPlatform(platRoot.transform, "Cavern1_CenterLowStep", 0f, CavernTotalWidth, 0.395f, 0.565f, 0.785f, 0.55f, oneWay: true, null, 0f);
            AddCustomWidthPlatform(platRoot.transform, "Cavern1_RightHighPlat", 0f, CavernTotalWidth, 0.755f, 0.865f, 0.340f, 0.55f, oneWay: true, null, 0f);
            AddCustomWidthPlatform(platRoot.transform, "Cavern1_RightMidDeck", 0f, CavernTotalWidth, 0.740f, 1.000f, 0.610f, 0.60f, oneWay: true, null, 0f);
            EditorUtility.SetDirty(platRoot);

            Transform transitions = GetOrCreateChild(arena.transform, "RoomTransitions");
            EnsureInvisibleCollider(transitions, "Cavern1_WallLeft", new Vector3(-0.3f, 0f, 0f), new Vector2(0.6f, ZoneHeight + 2f));

            // Ceiling split around the waterfall / entry opening (x: 16.60 .. 22.80) so Super Charge Jump launches back to Room1_AethelCitadel!
            float shaftCenterX = 19.70f;
            float leftCeilEnd = 16.60f;
            float rightCeilStart = 22.80f;
            EnsureInvisibleCollider(transitions, "Cavern1_CeilingLeft", new Vector3(leftCeilEnd * 0.5f, ZoneHalfHeight + 0.3f, 0f), new Vector2(leftCeilEnd, 0.6f));
            EnsureInvisibleCollider(transitions, "Cavern1_CeilingRight", new Vector3((rightCeilStart + CavernTotalWidth) * 0.5f, ZoneHalfHeight + 0.3f, 0f), new Vector2(CavernTotalWidth - rightCeilStart, 0.6f));

            EnsureTransitionTrigger(
                transitions,
                "Transition_ToRoom1",
                new Vector3(shaftCenterX, ZoneHalfHeight - 0.45f, 0f),
                new Vector2(5.8f, 1.0f),
                Room1SceneName,
                "FromCavern"
            );
            EnsureSpawnPoint(transitions, "Spawn_FromTop", new Vector3(shaftCenterX, 5.20f, 0f), facingDirection: 1);

            // Far right exit -> Cavern2_GothicArena
            EnsureTransitionTrigger(
                transitions,
                "Transition_ToCavern2",
                new Vector3(CavernTotalWidth - 0.35f, 0f, 0f),
                new Vector2(0.9f, ZoneHeight + 1f),
                Cavern2SceneName,
                "FromLeft"
            );
            EnsureSpawnPoint(transitions, "Spawn_FromRight", new Vector3(CavernTotalWidth - 2.6f, rightFloorTopY + 0.15f, 0f), facingDirection: -1);

            GameObject bit = FindPlayerObject();
            if (bit != null)
            {
                bit.transform.position = new Vector3(shaftCenterX, leftFloorTopY + 0.15f, 0f);
                bit.transform.localScale = Vector3.one;
                EditorUtility.SetDirty(bit);
            }

            SetupCameraFollow(
                new Vector2(0f, -ZoneHalfHeight),
                new Vector2(CavernTotalWidth, ZoneHalfHeight),
                Room2CameraOrthoSize,
                hasLowerChamber: false
            );

            GameObject crawlerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AdCrawlerPrefabPath);
            GameObject mothPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SpyMothPrefabPath);
            if (crawlerPrefab != null || mothPrefab != null)
            {
                GameObject enemiesRoot = new GameObject("Enemies");
                SpawnEnemyInstance(enemiesRoot.transform, crawlerPrefab, "AdCrawler_C1_LeftFloor", new Vector3(10.0f, leftFloorTopY + 0.05f, 0f));
                SpawnEnemyInstance(enemiesRoot.transform, mothPrefab, "SpyMoth_C1_Waterfall", new Vector3(26.0f, -0.50f, 0f));
                SpawnEnemyInstance(enemiesRoot.transform, crawlerPrefab, "AdCrawler_C1_RightFloor", new Vector3(37.0f, rightFloorTopY + 0.05f, 0f));
                SpawnEnemyInstance(enemiesRoot.transform, mothPrefab, "SpyMoth_C1_RightCliff", new Vector3(43.5f, -1.20f, 0f));
                EditorUtility.SetDirty(enemiesRoot);
            }

            // Hidden Kernel Chip reward on Cavern 1's high right crystal platform!
            Transform c1Loot = GetOrCreateChild(arena.transform, "Collectibles");
            AddWorldCollectible(
                c1Loot,
                "Chip_C1_SwiftHop",
                new Vector3(CavernTotalWidth * 0.810f, ZoneMapY(0.340f, 0f) + 0.90f, 0f),
                WorldCollectibleKind.KernelChip,
                ProfileSaveSystem.ChipSwiftHop,
                "SWIFT-HOP CHIP",
                "-40% Dash Cooldown");

            EditorUtility.SetDirty(arena);
        }

        private static void ConfigureCavern2GothicArenaScene(Sprite[] gothicSprites)
        {
            DestroyIfExists("Background");
            DestroyIfExists("TestArena");
            DestroyIfExists("TestEnemies");
            DestroyIfExists("Enemies");
            DestroyIfExists("Obstacles");
            DestroyIfExists("Checkpoints");

            GameObject bgRoot = new GameObject("Background");
            bgRoot.transform.position = new Vector3(0f, 0f, 10f);

            GameObject mapGroup = new GameObject("GothicCrystalArena_BG");
            mapGroup.transform.SetParent(bgRoot.transform, false);
            for (int i = 0; i < 4; i++)
            {
                float centerX = (i * CavernPanelWidth) + (CavernPanelWidth * 0.5f);
                GameObject pGo = new GameObject($"GothicArena_Part_{i + 1}");
                pGo.transform.SetParent(mapGroup.transform, false);
                pGo.transform.localPosition = new Vector3(centerX, 0f, 0f);
                pGo.transform.localRotation = Quaternion.identity;
                pGo.transform.localScale = new Vector3(CavernRenderScale, CavernRenderScale, 1f);

                var sr = pGo.AddComponent<SpriteRenderer>();
                if (gothicSprites != null && i < gothicSprites.Length && gothicSprites[i] != null)
                {
                    sr.sprite = gothicSprites[i];
                }
                sr.sortingOrder = -100;
                sr.color = Color.white;
                EditorUtility.SetDirty(pGo);
            }
            EditorUtility.SetDirty(mapGroup);
            EditorUtility.SetDirty(bgRoot);

            GameObject arena = new GameObject("TestArena");
            GameObject platRoot = new GameObject("GothicArena_Platforms");
            platRoot.transform.SetParent(arena.transform, false);

            // Left ruin entry + floating stepping island across the abyss + grand circular crystal boss arena!
            float entryFloorTopY = ZoneMapY(0.875f, 0f); // -6.48
            float arenaFloorTopY = ZoneMapY(0.785f, 0f); // -4.92
            AddCustomWidthPlatform(platRoot.transform, "Gothic_LeftEntryFloor", 0f, CavernTotalWidth, 0.000f, 0.195f, 0.875f, 1.10f, oneWay: false, null, 0f);
            AddCustomWidthPlatform(platRoot.transform, "Gothic_LeftLowLedge", 0f, CavernTotalWidth, 0.000f, 0.095f, 0.725f, 0.55f, oneWay: true, null, 0f);
            AddCustomWidthPlatform(platRoot.transform, "Gothic_LeftMidRock", 0f, CavernTotalWidth, 0.000f, 0.250f, 0.655f, 0.55f, oneWay: true, null, 0f);
            AddCustomWidthPlatform(platRoot.transform, "Gothic_LeftHighArch", 0f, CavernTotalWidth, 0.000f, 0.105f, 0.355f, 0.55f, oneWay: true, null, 0f);
            AddCustomWidthPlatform(platRoot.transform, "Gothic_FloatIsland", 0f, CavernTotalWidth, 0.245f, 0.355f, 0.600f, 0.55f, oneWay: true, null, 0f);
            AddCustomWidthPlatform(platRoot.transform, "Gothic_BossArenaFloor", 0f, CavernTotalWidth, 0.400f, 1.000f, 0.785f, 1.15f, oneWay: false, null, 0f);
            EditorUtility.SetDirty(platRoot);

            Transform transitions = GetOrCreateChild(arena.transform, "RoomTransitions");
            EnsureInvisibleCollider(transitions, "Gothic_Ceiling", new Vector3(CavernTotalWidth * 0.5f, ZoneHalfHeight + 0.3f, 0f), new Vector2(CavernTotalWidth + 2f, 0.6f));

            // Far right exit -> IntroDialogue (Old Admin NPC Cathedral) + return spawn when backtracking from IntroDialogue
            EnsureTransitionTrigger(
                transitions,
                "Transition_ToIntroDialogue",
                new Vector3(CavernTotalWidth - 0.35f, 0f, 0f),
                new Vector2(0.9f, ZoneHeight + 1f),
                IntroDialogueSceneName,
                "FromCavern2"
            );
            EnsureSpawnPoint(transitions, "Spawn_FromIntro", new Vector3(CavernTotalWidth - 2.6f, arenaFloorTopY + 0.15f, 0f), facingDirection: -1);

            // Abyss safety respawn if Bit misses the floating island jump
            EnsureChasmRespawnTrigger(
                transitions,
                "Gothic_AbyssRespawn",
                new Vector3(CavernTotalWidth * 0.30f, -ZoneHalfHeight + 0.30f, 0f),
                new Vector2(CavernTotalWidth * 0.24f, 1.0f),
                new Vector3(CavernTotalWidth * 0.14f, entryFloorTopY + 0.20f, 0f)
            );

            // Far left exit -> back to Cavern1_Ethereal
            EnsureTransitionTrigger(
                transitions,
                "Transition_ToCavern1",
                new Vector3(0.35f, 0f, 0f),
                new Vector2(0.9f, ZoneHeight + 1f),
                Cavern1SceneName,
                "FromRight"
            );
            Vector3 startSpawn = new Vector3(2.6f, entryFloorTopY + 0.15f, 0f);
            EnsureSpawnPoint(transitions, "Spawn_FromLeft", startSpawn, facingDirection: 1);

            GameObject bit = FindPlayerObject();
            if (bit != null)
            {
                bit.transform.position = startSpawn;
                bit.transform.localScale = Vector3.one;
                EditorUtility.SetDirty(bit);
            }

            SetupCameraFollow(
                new Vector2(0f, -ZoneHalfHeight),
                new Vector2(CavernTotalWidth, ZoneHalfHeight),
                Room2CameraOrthoSize,
                hasLowerChamber: false
            );

            GameObject crawlerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AdCrawlerPrefabPath);
            GameObject mothPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SpyMothPrefabPath);
            if (crawlerPrefab != null || mothPrefab != null)
            {
                GameObject enemiesRoot = new GameObject("Enemies");
                SpawnEnemyInstance(enemiesRoot.transform, mothPrefab, "SpyMoth_Gothic_Chasm", new Vector3(15.5f, -0.50f, 0f));
                SpawnEnemyInstance(enemiesRoot.transform, crawlerPrefab, "AdCrawler_Gothic_ArenaLeft", new Vector3(28.0f, arenaFloorTopY + 0.05f, 0f));
                SpawnEnemyInstance(enemiesRoot.transform, crawlerPrefab, "AdCrawler_Gothic_ArenaRight", new Vector3(42.0f, arenaFloorTopY + 0.05f, 0f));
                SpawnEnemyInstance(enemiesRoot.transform, mothPrefab, "SpyMoth_Gothic_ArenaHigh", new Vector3(35.5f, 0.80f, 0f));
                EditorUtility.SetDirty(enemiesRoot);
            }

            // Hidden Data Core Cube on Cavern 2's upper left gothic arch
            Transform c2Loot = GetOrCreateChild(arena.transform, "Collectibles");
            AddWorldCollectible(
                c2Loot,
                "DataCore_C2_LeftArch",
                new Vector3(CavernTotalWidth * 0.060f, ZoneMapY(0.355f, 0f) + 0.90f, 0f),
                WorldCollectibleKind.DataCoreCube,
                string.Empty,
                "DATA CORE CUBE",
                "Gothic Arch Cache",
                dataAmount: 40);

            EditorUtility.SetDirty(arena);
        }

        private static void ConfigureCombinedRoom2Scene(
            Sprite[] lantai1Sprites,
            ObstacleSpritePack obs)
        {
            DestroyIfExists("Background_Part2_Library");
            DestroyIfExists("Background_Part2");
            DestroyIfExists("Background_Room2");
            DestroyIfExists("Jembatan Neon di Kota Awan 1_0");
            DestroyIfExists("aegis_room_kiri_0");
            DestroyIfExists("aegis_room_tengah_0");
            DestroyIfExists("aegis_room_kanan_0");
            DestroyIfExists("Aegis_Lower_02_1_Kiri_0");
            DestroyIfExists("Aegis_Lower_02_2_Tengah_0");
            DestroyIfExists("Aegis_Lower_02_3_Kanan_0");
            DestroyRootObjectsStartingWith("Gambar ChatGPT");
            DestroyRootObjectsStartingWith("Aegis_Room_");
            DestroyRootObjectsStartingWith("new");
            DestroyRootObjectsStartingWith("Benteng neon");
            DestroyRootObjectsStartingWith("Ruang Benteng");
            DestroyIfExists("Floor_Center");
            DestroyIfExists("TestEnemies");
            DestroyIfExists("Background");
            DestroyIfExists("TestArena");

            GameObject bgRoot = new GameObject("Background");
            bgRoot.transform.position = new Vector3(0f, 0f, 10f);

            GameObject arena = new GameObject("TestArena");

            // === 7-PANEL 100% SEAMLESS LANTAI 1 (UPPER CITADEL) ===
            // P0a: Moonlit Entry (22.077u) | P0b: Outer Ramparts (22.077u) | P1: Approach (22.077u)
            // | P2: Kiri (17.28u) | P3: Tengah w/ Chasm (17.28u) | P4: Kanan (17.28u) | P5: Core Sanctum (22.077u)
            // Total seamless span: x = 0.00 .. 140.149, y = -8.64 .. +8.64
            float p0aMinX = 0f;
            float p0bMinX = p0aMinX + AegisSidePanelWidth;   //  22.077
            float p1MinX  = p0bMinX + AegisSidePanelWidth;   //  44.155
            float p2MinX  = p1MinX  + AegisSidePanelWidth;   //  66.232
            float p3MinX  = p2MinX  + AegisPanelWidth;       //  83.512
            float p4MinX  = p3MinX  + AegisPanelWidth;       // 100.792
            float p5MinX  = p4MinX  + AegisPanelWidth;       // 118.072
            float totalMinX = p0aMinX;                       //   0.000
            float totalMaxX = p5MinX + AegisSidePanelWidth;  // 140.149

            GameObject panoBgGroup = new GameObject("Lantai1_UpperCitadel_BG");
            panoBgGroup.transform.SetParent(bgRoot.transform, false);

            string[] pNames =
            {
                "Lantai1_00a_MoonlitEntry",
                "Lantai1_00b_OuterRamparts",
                "Lantai1_01_Approach",
                "Lantai1_02_Kiri",
                "Lantai1_03_Tengah",
                "Lantai1_04_Kanan",
                "Lantai1_05_CoreSanctum"
            };
            float[] pMinXs  = { p0aMinX, p0bMinX, p1MinX, p2MinX, p3MinX, p4MinX, p5MinX };
            float[] pWidths = { AegisSidePanelWidth, AegisSidePanelWidth, AegisSidePanelWidth, AegisPanelWidth, AegisPanelWidth, AegisPanelWidth, AegisSidePanelWidth };

            for (int p = 0; p < pNames.Length; p++)
            {
                float pCenterX = pMinXs[p] + (pWidths[p] * 0.5f);
                GameObject pGo = new GameObject(pNames[p]);
                pGo.transform.SetParent(panoBgGroup.transform, false);
                pGo.transform.localPosition = new Vector3(pCenterX, 0f, 0f);
                pGo.transform.localRotation = Quaternion.identity;
                pGo.transform.localScale = new Vector3(AegisPanelRenderScale, AegisPanelRenderScale, 1f);

                var sr = pGo.AddComponent<SpriteRenderer>();
                if (lantai1Sprites != null && p < lantai1Sprites.Length && lantai1Sprites[p] != null)
                {
                    sr.sprite = lantai1Sprites[p];
                }
                sr.sortingOrder = -100;
                sr.color = Color.white;
                EditorUtility.SetDirty(pGo);
            }
            EditorUtility.SetDirty(panoBgGroup);

            GameObject panoArena = new GameObject("Lantai1_Platforms");
            panoArena.transform.SetParent(arena.transform, false);

            // --- Panel 00a: MOONLIT ENTRY (x: 0.00 .. 22.08) — Solid platforms (thickness 0.55u for generous headroom) ---
            AddCustomWidthPlatform(panoArena.transform, "Moonlit_MainFloor", p0aMinX, AegisSidePanelWidth, 0.00f, 1.00f, 0.768f, 1.10f, oneWay: false, null);
            AddCustomWidthPlatform(panoArena.transform, "Moonlit_LeftUpperBalcony", p0aMinX, AegisSidePanelWidth, 0.00f, 0.270f, 0.362f, 0.55f, oneWay: false, null);
            AddCustomWidthPlatform(panoArena.transform, "Moonlit_MidFloatPlat", p0aMinX, AegisSidePanelWidth, 0.255f, 0.500f, 0.540f, 0.55f, oneWay: false, null);

            // --- Panel 00b: OUTER RAMPARTS (x: 22.08 .. 44.15) — Floor stepped cleanly down into recessed archway crystal pit (0.485 .. 0.865) ---
            AddCustomWidthPlatform(panoArena.transform, "Ramparts_FloorLeft", p0bMinX, AegisSidePanelWidth, 0.00f, 0.485f, 0.768f, 1.10f, oneWay: false, null);
            AddCustomWidthPlatform(panoArena.transform, "Ramparts_PitBottom", p0bMinX, AegisSidePanelWidth, 0.480f, 0.870f, 0.895f, 1.00f, oneWay: false, null);
            AddCustomWidthPlatform(panoArena.transform, "Ramparts_FloorRight", p0bMinX, AegisSidePanelWidth, 0.865f, 1.00f, 0.768f, 1.10f, oneWay: false, null);
            AddCustomWidthPlatform(panoArena.transform, "Ramparts_LeftFloatPlat", p0bMinX, AegisSidePanelWidth, 0.175f, 0.450f, 0.540f, 0.55f, oneWay: false, null);
            AddCustomWidthPlatform(panoArena.transform, "Ramparts_ArchTopDeck", p0bMinX, AegisSidePanelWidth, 0.455f, 0.945f, 0.348f, 0.65f, oneWay: false, null);

            // --- Panel 1: APPROACH (x: 44.15 .. 66.23) — AI BROKEN SKY-BRIDGE CHASM at 29.2% .. 66.2%! Floating platforms are SOLID; stairs stay oneWay for smooth walk-up! ---
            AddCustomWidthPlatform(panoArena.transform, "Approach_FloorLeft", p1MinX, AegisSidePanelWidth, 0.00f, 0.292f, 0.768f, 1.10f, oneWay: false, null);
            AddCustomWidthPlatform(panoArena.transform, "Approach_FloorRight", p1MinX, AegisSidePanelWidth, 0.662f, 1.00f, 0.768f, 1.10f, oneWay: false, null);
            AddCustomWidthPlatform(panoArena.transform, "Approach_StairStep", p1MinX, AegisSidePanelWidth, 0.78f, 0.90f, 0.715f, 0.60f, oneWay: true, null);
            AddCustomWidthPlatform(panoArena.transform, "Approach_RightRaisedDeck", p1MinX, AegisSidePanelWidth, 0.86f, 1.00f, 0.659f, 0.65f, oneWay: true, null);
            AddCustomWidthPlatform(panoArena.transform, "Approach_LowFloatPlat", p1MinX, AegisSidePanelWidth, 0.175f, 0.425f, 0.540f, 0.55f, oneWay: false, null);
            AddCustomWidthPlatform(panoArena.transform, "Approach_HighFloatPlat", p1MinX, AegisSidePanelWidth, 0.460f, 0.710f, 0.370f, 0.55f, oneWay: false, null);
            AddCustomWidthPlatform(panoArena.transform, "Approach_TopRightBalcony", p1MinX, AegisSidePanelWidth, 0.735f, 1.00f, 0.175f, 0.55f, oneWay: false, null);

            // --- Panel 2: KIRI (x: 66.23 .. 83.51) ---
            AddCustomWidthPlatform(panoArena.transform, "Kiri_LeftTerminalStep", p2MinX, AegisPanelWidth, 0.00f, 0.31f, 0.659f, 0.65f, oneWay: true, null);
            AddCustomWidthPlatform(panoArena.transform, "Kiri_TopLeftBalcony", p2MinX, AegisPanelWidth, 0.00f, 0.32f, 0.175f, 0.55f, oneWay: false, null);
            AddCustomWidthPlatform(panoArena.transform, "Kiri_MainFloor", p2MinX, AegisPanelWidth, 0.00f, 1.00f, 0.771f, 1.10f, oneWay: false, null);

            // --- Panel 3: TENGAH (x: 83.51 .. 100.79) — OPEN CHASM at 53.5% .. 82.0% drops straight into Room3_Underground! Chasm bridge stays oneWay so Bit drops smoothly under it! ---
            AddCustomWidthPlatform(panoArena.transform, "Tengah_LeftBridge", p3MinX, AegisPanelWidth, 0.00f, 0.535f, 0.715f, 1.05f, oneWay: false, null);
            AddCustomWidthPlatform(panoArena.transform, "Tengah_ChasmTerminalBridge", p3MinX, AegisPanelWidth, 0.55f, 0.80f, 0.623f, 0.55f, oneWay: true, null);
            AddCustomWidthPlatform(panoArena.transform, "Tengah_RightCliff", p3MinX, AegisPanelWidth, 0.820f, 1.00f, 0.722f, 1.05f, oneWay: false, null);

            // --- Panel 4: KANAN (x: 100.79 .. 118.07) — Floor stepped cleanly down into recessed crescent-moon crystal pit (0.225 .. 0.755); elevated platforms are SOLID! ---
            AddCustomWidthPlatform(panoArena.transform, "Kanan_LeftStep", p4MinX, AegisPanelWidth, 0.00f, 0.13f, 0.722f, 0.95f, oneWay: false, null);
            AddCustomWidthPlatform(panoArena.transform, "Kanan_FloorLeft", p4MinX, AegisPanelWidth, 0.11f, 0.225f, 0.762f, 1.10f, oneWay: false, null);
            AddCustomWidthPlatform(panoArena.transform, "Kanan_PitBottom", p4MinX, AegisPanelWidth, 0.220f, 0.760f, 0.852f, 1.00f, oneWay: false, null);
            AddCustomWidthPlatform(panoArena.transform, "Kanan_FloorRight", p4MinX, AegisPanelWidth, 0.755f, 1.00f, 0.762f, 1.10f, oneWay: false, null);
            AddCustomWidthPlatform(panoArena.transform, "Kanan_CenterFloatPlat", p4MinX, AegisPanelWidth, 0.335f, 0.665f, 0.548f, 0.55f, oneWay: false, null);
            AddCustomWidthPlatform(panoArena.transform, "Kanan_MidBalcony", p3MinX, AegisPanelWidth, 0.92f, 1.15f, 0.448f, 0.55f, oneWay: false, null);
            AddCustomWidthPlatform(panoArena.transform, "Kanan_FarRightHighBalcony", p4MinX, AegisPanelWidth, 0.78f, 1.00f, 0.304f, 0.55f, oneWay: false, null);

            // --- Panel 5: CORE SANCTUM (x: 118.07 .. 140.15) ---
            AddCustomWidthPlatform(panoArena.transform, "Sanctum_MainFloor", p5MinX, AegisSidePanelWidth, 0.00f, 1.00f, 0.762f, 1.10f, oneWay: false, null);
            AddCustomWidthPlatform(panoArena.transform, "Sanctum_ArchTopBalcony", p5MinX, AegisSidePanelWidth, 0.00f, 0.280f, 0.304f, 0.55f, oneWay: false, null);
            AddCustomWidthPlatform(panoArena.transform, "Sanctum_LeftBalcony", p5MinX, AegisSidePanelWidth, 0.215f, 0.405f, 0.468f, 0.55f, oneWay: false, null);
            AddCustomWidthPlatform(panoArena.transform, "Sanctum_RightBalcony", p5MinX, AegisSidePanelWidth, 0.685f, 0.900f, 0.468f, 0.55f, oneWay: false, null);

            // === LANTAI 1 ARCHITECTURAL HAZARDS & CHECKPOINT TERMINALS (100% matched to seamless AI V2 map art!) ===
            GameObject obstaclesRoot = new GameObject("Lantai1_Obstacles");
            obstaclesRoot.transform.SetParent(arena.transform, false);

            // 1. Contour-matched Recessed Crystal Pit hitboxes in Panel 00b Outer Ramparts (hugs exact drawn U-shaped crystal profile, zero air above!)
            Vector3 rampartsLeftSafe = new Vector3(p0bMinX + (0.37f * AegisSidePanelWidth), ZoneMapY(0.768f) + 0.15f, 0f);
            Vector3 rampartsRightSafe = new Vector3(p0bMinX + (0.94f * AegisSidePanelWidth), ZoneMapY(0.768f) + 0.15f, 0f);
            AddExactBoundsCrystalHazard(obstaclesRoot.transform, "RecessedCrystals_L1_RampartsL",   p0bMinX + (0.492f * AegisSidePanelWidth), p0bMinX + (0.595f * AegisSidePanelWidth), ZoneMapY(0.772f), ZoneMapY(0.865f), rampartsLeftSafe, rampartsRightSafe);
            AddExactBoundsCrystalHazard(obstaclesRoot.transform, "RecessedCrystals_L1_RampartsMid", p0bMinX + (0.595f * AegisSidePanelWidth), p0bMinX + (0.745f * AegisSidePanelWidth), ZoneMapY(0.822f), ZoneMapY(0.892f), rampartsLeftSafe, rampartsRightSafe);
            AddExactBoundsCrystalHazard(obstaclesRoot.transform, "RecessedCrystals_L1_RampartsR",   p0bMinX + (0.745f * AegisSidePanelWidth), p0bMinX + (0.855f * AegisSidePanelWidth), ZoneMapY(0.782f), ZoneMapY(0.870f), rampartsLeftSafe, rampartsRightSafe);

            // 2. AI Broken Sky-Bridge Chasm Trigger in Panel 01 Approach (normX: 0.292 .. 0.662 -> -1 HP & return to jump-off ledge!)
            float l1ApproachGapMinX = p1MinX + (0.292f * AegisSidePanelWidth);
            float l1ApproachGapMaxX = p1MinX + (0.662f * AegisSidePanelWidth);
            EnsureSideAwareChasmRespawnTrigger(
                obstaclesRoot.transform,
                "Chasm_L1_ApproachBridge",
                new Vector3((l1ApproachGapMinX + l1ApproachGapMaxX) * 0.5f, -ZoneHalfHeight + 0.65f, 0f),
                new Vector2((l1ApproachGapMaxX - l1ApproachGapMinX) + 0.6f, 1.6f),
                new Vector3(p1MinX + (0.18f * AegisSidePanelWidth), ZoneMapY(0.768f) + 0.15f, 0f),
                new Vector3(p1MinX + (0.74f * AegisSidePanelWidth), ZoneMapY(0.768f) + 0.15f, 0f)
            );

            // 3. Contour-matched Recessed Crystal Pit hitboxes in Panel 04 Kanan under Crescent Moon (hugs tall outer clusters & sunken center bed!)
            Vector3 kananLeftSafe = new Vector3(p4MinX + (0.11f * AegisPanelWidth), ZoneMapY(0.762f) + 0.15f, 0f);
            Vector3 kananRightSafe = new Vector3(p4MinX + (0.86f * AegisPanelWidth), ZoneMapY(0.762f) + 0.15f, 0f);
            AddExactBoundsCrystalHazard(obstaclesRoot.transform, "RecessedCrystals_L1_KananL",   p4MinX + (0.245f * AegisPanelWidth), p4MinX + (0.385f * AegisPanelWidth), ZoneMapY(0.745f), ZoneMapY(0.848f), kananLeftSafe, kananRightSafe);
            AddExactBoundsCrystalHazard(obstaclesRoot.transform, "RecessedCrystals_L1_KananMid", p4MinX + (0.385f * AegisPanelWidth), p4MinX + (0.560f * AegisPanelWidth), ZoneMapY(0.785f), ZoneMapY(0.848f), kananLeftSafe, kananRightSafe);
            AddExactBoundsCrystalHazard(obstaclesRoot.transform, "RecessedCrystals_L1_KananR",   p4MinX + (0.560f * AegisPanelWidth), p4MinX + (0.735f * AegisPanelWidth), ZoneMapY(0.745f), ZoneMapY(0.848f), kananLeftSafe, kananRightSafe);

            // 4. Minimal Holo-Crest Checkpoint Overlays hovering cleanly above the drawn cyan holographic terminals
            AddCheckpointTerminal(obstaclesRoot.transform, "Checkpoint_Moonlit", new Vector3(p0aMinX + (0.415f * AegisSidePanelWidth), ZoneMapY(0.540f), 0f), "MOONLIT OUTPOST", obs.TerminalBeacon, null);
            AddCheckpointTerminal(obstaclesRoot.transform, "Checkpoint_ChasmEdge", new Vector3(p2MinX + (0.105f * AegisPanelWidth), ZoneMapY(0.659f), 0f), "CITADEL BRIDGE", obs.TerminalBeacon, null);
            AddCheckpointTerminal(obstaclesRoot.transform, "Checkpoint_CoreSanctum", new Vector3(p5MinX + (0.405f * AegisSidePanelWidth), ZoneMapY(0.762f), 0f), "CORE SANCTUM", obs.TerminalBeacon, null);

            // 5. Lantai 1 Collectibles: Backup Key #1 (Core Sanctum), Overclock Core Chip (Ramparts top deck), & 2 Balcony Data Core Cubes
            Transform l1Loot = GetOrCreateChild(arena.transform, "Collectibles");
            AddWorldCollectible(l1Loot, "DataCore_L1_MoonlitBalcony", new Vector3(p0aMinX + (0.135f * AegisSidePanelWidth), ZoneMapY(0.362f) + 0.90f, 0f), WorldCollectibleKind.DataCoreCube, string.Empty, "DATA CORE CUBE", "Moonlit Balcony Cache", 40);
            AddWorldCollectible(l1Loot, "Chip_L1_OverclockCore",      new Vector3(p0bMinX + (0.700f * AegisSidePanelWidth), ZoneMapY(0.348f) + 0.90f, 0f), WorldCollectibleKind.KernelChip,   ProfileSaveSystem.ChipOverclockCore, "OVERCLOCK CORE", "+30% Slash, Pogo & Counter DMG");
            AddWorldCollectible(l1Loot, "DataCore_L1_KananHigh",      new Vector3(p4MinX  + (0.885f * AegisPanelWidth),     ZoneMapY(0.304f) + 0.90f, 0f), WorldCollectibleKind.DataCoreCube, string.Empty, "DATA CORE CUBE", "Crescent High Balcony", 50);
            AddWorldCollectible(l1Loot, "Key_L1_FirewallKey",         new Vector3(p5MinX  + (0.720f * AegisSidePanelWidth), ZoneMapY(0.762f) + 1.00f, 0f), WorldCollectibleKind.BackupKey,    ProfileSaveSystem.KeyFirewall, "FIREWALL BACKUP KEY", "Upper Citadel Core Sanctum");

            EditorUtility.SetDirty(obstaclesRoot);

            EditorUtility.SetDirty(panoArena);

            // World boundaries (right wall aligned to the closing citadel tower at 91.5% of Panel 5), exit back to IntroDialogue NPC room on far-left, and chasm drop to Room3_Underground!
            Transform transitions = GetOrCreateChild(arena.transform, "RoomTransitions");
            float rightTowerWallX = p5MinX + (0.915f * AegisSidePanelWidth); // ~94.12
            EnsureInvisibleCollider(transitions, "Room2_WallRight", new Vector3(rightTowerWallX, 0f, 0f), new Vector2(0.8f, ZoneHeight + 2f));
            EnsureInvisibleCollider(transitions, "Room2_Ceiling", new Vector3((totalMinX + totalMaxX) * 0.5f, ZoneHalfHeight + 0.3f, 0f), new Vector2((totalMaxX - totalMinX) + 2f, 0.6f));

            EnsureTransitionTrigger(
                transitions,
                "Transition_ToIntroDialogue",
                new Vector3(totalMinX + 0.25f, 0f, 0f),
                new Vector2(0.9f, ZoneHeight + 1f),
                IntroDialogueSceneName,
                "FromRoom2"
            );

            // Falling down the open chasm in Lantai1_03_Tengah transitions cleanly to Room3_Underground!
            float chasmCenterX = p3MinX + (0.6775f * AegisPanelWidth); // ~51.06
            EnsureTransitionTrigger(
                transitions,
                "Transition_ToLower",
                new Vector3(chasmCenterX, -ZoneHalfHeight + 0.45f, 0f),
                new Vector2(6.2f, 1.3f),
                Room3SceneName,
                "FromTop"
            );

            Vector3 startSpawnPos = new Vector3(totalMinX + 3.0f, ZoneMapY(0.768f) + 0.05f, 0f);
            EnsureSpawnPoint(transitions, "Spawn_FromLeft", startSpawnPos, facingDirection: 1);

            // Emerge directly above the chasm hole when Super Charge Jumping back up from Room3_Underground (pops through one-way bridge!)
            Vector3 fromLowerSpawnPos = new Vector3(chasmCenterX, ZoneMapY(0.715f) + 0.25f, 0f);
            EnsureSpawnPoint(transitions, "Spawn_FromLower", fromLowerSpawnPos, facingDirection: 1, launchVelocityY: 14.0f);

            // Safety nets: full bottom net below Transition_ToLower + left/right quick-respawn nets outside chasmCenterX +- 4.0f
            EnsureChasmRespawnTrigger(
                transitions,
                "ChasmRespawn_Bottom",
                new Vector3((totalMinX + totalMaxX) * 0.5f, -12.5f, 0f),
                new Vector2((totalMaxX - totalMinX) + 12f, 2.5f),
                startSpawnPos
            );

            float leftNetMinX = totalMinX - 6f;
            float leftNetMaxX = chasmCenterX - 4.0f;
            if (leftNetMaxX > leftNetMinX)
            {
                EnsureChasmRespawnTrigger(
                    transitions,
                    "ChasmRespawn_Left",
                    new Vector3((leftNetMinX + leftNetMaxX) * 0.5f, -9.5f, 0f),
                    new Vector2(leftNetMaxX - leftNetMinX, 2.0f),
                    startSpawnPos
                );
            }

            float rightNetMinX = chasmCenterX + 4.0f;
            float rightNetMaxX = totalMaxX + 6f;
            if (rightNetMaxX > rightNetMinX)
            {
                EnsureChasmRespawnTrigger(
                    transitions,
                    "ChasmRespawn_Right",
                    new Vector3((rightNetMinX + rightNetMaxX) * 0.5f, -9.5f, 0f),
                    new Vector2(rightNetMaxX - rightNetMinX, 2.0f),
                    startSpawnPos
                );
            }

            GameObject bit = FindPlayerObject();
            if (bit != null)
            {
                bit.transform.position = startSpawnPos;
                bit.transform.localScale = Vector3.one;
                EditorUtility.SetDirty(bit);
            }

            SetupCameraFollow(
                new Vector2(totalMinX, -ZoneHalfHeight),
                new Vector2(totalMaxX, ZoneHalfHeight),
                Room2CameraOrthoSize,
                hasLowerChamber: false
            );

            // Spread AdCrawler & SpyMoth enemies across all 5 seamless Upper Citadel panels
            SpawnRoom2Enemies();

            EditorUtility.SetDirty(bgRoot);
            EditorUtility.SetDirty(arena);
        }

        private static void ConfigureRoom3UndergroundScene(Sprite[] aegisLowerSprites, Sprite wideSprite, Sprite smallSprite, ObstacleSpritePack obs)
        {
            DestroyRootObjectsStartingWith("Gambar ChatGPT");
            DestroyRootObjectsStartingWith("Aegis_Room_");
            DestroyRootObjectsStartingWith("Aegis_Underground_");
            DestroyRootObjectsStartingWith("new");
            DestroyRootObjectsStartingWith("Benteng neon");
            DestroyRootObjectsStartingWith("Ruang Benteng");
            DestroyIfExists("TestEnemies");
            DestroyIfExists("Background");
            DestroyIfExists("TestArena");

            GameObject bgRoot = new GameObject("Background");
            bgRoot.transform.position = new Vector3(0f, 0f, 10f);

            GameObject arena = new GameObject("TestArena");

            // === 8-PANEL SEAMLESS HD UNDERGROUND HALL (y = 0 centered, x: 0.00 .. 123.12) ===
            // P1 (Left Wall) -> P2 (Skylight Shaft) -> P3 (Arch Bridge behind P4) + P4 (High Deck)
            //   -> P5 (Pillar Bridge) -> P6 (Trench Bridge) -> P7 (Twin Arch) -> P8 (Closing Right Wall)
            float lowerP1MinX = 0f;                                 //   0.00 (center   8.64)
            float lowerP2MinX = lowerP1MinX + AegisPanelWidth;      //  17.28 (center  25.92 - skylight entry/exit!)
            float lowerP3MinX = lowerP2MinX + AegisPanelWidth;      //  34.56 (center  43.20 - arch bridge behind P4)
            float lowerP4MinX = lowerP3MinX + LowerP4BridgeOffset;  //  36.72 (center  45.36)
            float lowerP5MinX = lowerP4MinX + AegisPanelWidth;      //  54.00 (center  62.64)
            float lowerP6MinX = lowerP5MinX + AegisPanelWidth;      //  71.28 (center  79.92)
            float lowerP7MinX = lowerP6MinX + AegisPanelWidth;      //  88.56 (center  97.20)
            float lowerP8MinX = lowerP7MinX + AegisPanelWidth;      // 105.84 (center 114.48)
            float lowerMinX = lowerP1MinX;                          //   0.00
            float lowerMaxX = lowerP8MinX + AegisPanelWidth;        // 123.12

            GameObject lowerBgGroup = new GameObject("Underground_BG");
            lowerBgGroup.transform.SetParent(bgRoot.transform, false);

            string[] lpNames =
            {
                "Lower_01_LeftWall",
                "Lower_02_Skylight",
                "Lower_03_ArchBridge",
                "Lower_04_HighDeck",
                "Lower_05_PillarBridge",
                "Lower_06_TrenchBridge",
                "Lower_07_TwinArch",
                "Lower_08_RightWall"
            };
            float[] lpMinXs =
            {
                lowerP1MinX, lowerP2MinX, lowerP3MinX, lowerP4MinX,
                lowerP5MinX, lowerP6MinX, lowerP7MinX, lowerP8MinX
            };
            int[] lpSortOrders = { -100, -100, -100, -99, -99, -99, -99, -99 };

            for (int p = 0; p < lpNames.Length; p++)
            {
                float pCenterX = lpMinXs[p] + (AegisPanelWidth * 0.5f);
                GameObject pGo = new GameObject(lpNames[p]);
                pGo.transform.SetParent(lowerBgGroup.transform, false);
                pGo.transform.localPosition = new Vector3(pCenterX, 0f, 0f);
                pGo.transform.localRotation = Quaternion.identity;
                pGo.transform.localScale = new Vector3(LowerHDRenderScale, LowerHDRenderScale, 1f);

                var sr = pGo.AddComponent<SpriteRenderer>();
                if (aegisLowerSprites != null && p < aegisLowerSprites.Length && aegisLowerSprites[p] != null)
                {
                    sr.sprite = aegisLowerSprites[p];
                }
                sr.sortingOrder = lpSortOrders[p];
                sr.color = Color.white;
                EditorUtility.SetDirty(pGo);
            }
            EditorUtility.SetDirty(lowerBgGroup);

            GameObject lowerArena = new GameObject("Underground_Platforms");
            lowerArena.transform.SetParent(arena.transform, false);

            // Main floor split cleanly around:
            //   1) Panel 4 recessed crystal pit (0.238 .. 0.635 -> stepped pit bottom at 0.868)
            //   2) Panel 5 DOUBLE BROKEN BRIDGE CHASMS (flanking the center pillar island)
            //   3) Panel 6 glowing vertical transition trench (67%..89% of Panel 6 = x: 82.86..86.66) into Room4_DeepUnderground
            //   4) Panel 7 recessed Twin Arch crystal pit (0.228 .. 0.788 -> stepped pit bottom at 0.822)
            float p4PitMinX = lowerP4MinX + (0.238f * AegisPanelWidth);       // 40.83
            float p4PitMaxX = lowerP4MinX + (0.635f * AegisPanelWidth);       // 47.69
            float p5LeftGapMinX = lowerP5MinX + (0.216f * AegisPanelWidth);   // 57.73 (AI V3 broken chasm left lip)
            float p5LeftGapMaxX = lowerP5MinX + (0.350f * AegisPanelWidth);   // 60.05 (AI V3 center pillar island left lip)
            float p5RightGapMinX = lowerP5MinX + (0.810f * AegisPanelWidth);  // 68.00 (AI V3 center pillar island right lip)
            float p5RightGapMaxX = lowerP5MinX + (0.898f * AegisPanelWidth);  // 69.52 (AI V3 right cliff lip)
            float trenchMinX = lowerP6MinX + (0.670f * AegisPanelWidth);      // 82.86
            float trenchMaxX = lowerP6MinX + (0.890f * AegisPanelWidth);      // 86.66
            float p7PitMinX = lowerP7MinX + (0.228f * AegisPanelWidth);       // 92.50
            float p7PitMaxX = lowerP7MinX + (0.788f * AegisPanelWidth);       // 102.18
            float floorTopY = ZoneMapY(0.745f, 0f);                           // -4.234
            AddWorldPlatform(lowerArena.transform, "Lower_Floor_P1toP4Left", lowerMinX, p4PitMinX, floorTopY, 1.15f, oneWay: false, null);
            AddWorldPlatform(lowerArena.transform, "Lower_Floor_P4PitBottom", p4PitMinX - 0.1f, p4PitMaxX + 0.1f, ZoneMapY(0.868f, 0f), 1.00f, oneWay: false, null);
            AddWorldPlatform(lowerArena.transform, "Lower_Floor_P4RightToP5Left", p4PitMaxX, p5LeftGapMinX, floorTopY, 1.15f, oneWay: false, null);
            AddWorldPlatform(lowerArena.transform, "Lower_Floor_P5CenterIsland", p5LeftGapMaxX, p5RightGapMinX, floorTopY, 1.15f, oneWay: false, null);
            AddWorldPlatform(lowerArena.transform, "Lower_Floor_P5RightToTrench", p5RightGapMaxX, trenchMinX, floorTopY, 1.15f, oneWay: false, null);
            AddWorldPlatform(lowerArena.transform, "Lower_Floor_TrenchToP7Left", trenchMaxX, p7PitMinX, floorTopY, 1.15f, oneWay: false, null);
            AddWorldPlatform(lowerArena.transform, "Lower_Floor_P7PitBottom", p7PitMinX - 0.1f, p7PitMaxX + 0.1f, ZoneMapY(0.822f, 0f), 1.00f, oneWay: false, null);
            AddWorldPlatform(lowerArena.transform, "Lower_Floor_P7RightToEnd", p7PitMaxX, lowerMaxX, floorTopY, 1.15f, oneWay: false, null);

            // Panel 1 (Left Wall, x: 0.00 .. 17.28) — All elevated platforms SOLID (0.55u thickness for clean headroom)
            AddCustomWidthPlatform(lowerArena.transform, "LowerP1_LeftHighPlat", lowerP1MinX, AegisPanelWidth, 0.170f, 0.535f, 0.390f, 0.55f, oneWay: false, null, 0f);
            AddCustomWidthPlatform(lowerArena.transform, "LowerP1_RightMidPlat", lowerP1MinX, AegisPanelWidth, 0.600f, 0.865f, 0.485f, 0.55f, oneWay: false, null, 0f);

            // Panel 2 (Skylight Shaft, x: 17.28 .. 34.56) — kept completely open for Super Charge Jump launch back to Room2!

            // Panel 4 (High Deck, x: 36.72 .. 54.00)
            AddCustomWidthPlatform(lowerArena.transform, "LowerP4_LeftMidPlat", lowerP4MinX, AegisPanelWidth, 0.010f, 0.205f, 0.478f, 0.55f, oneWay: false, null, 0f);
            AddCustomWidthPlatform(lowerArena.transform, "LowerP4_WideHighDeck", lowerP4MinX, AegisPanelWidth, 0.280f, 0.930f, 0.345f, 0.65f, oneWay: false, null, 0f);

            // Panel 5 (Pillar Bridge, x: 54.00 .. 71.28)
            AddCustomWidthPlatform(lowerArena.transform, "LowerP5_CenterPillarDeck", lowerP5MinX, AegisPanelWidth, 0.425f, 0.885f, 0.405f, 0.60f, oneWay: false, null, 0f);

            // Panel 6 (Trench Bridge, x: 71.28 .. 88.56)
            AddCustomWidthPlatform(lowerArena.transform, "LowerP6_LeftMidPlat", lowerP6MinX, AegisPanelWidth, 0.200f, 0.485f, 0.485f, 0.55f, oneWay: false, null, 0f);
            AddCustomWidthPlatform(lowerArena.transform, "LowerP6_RightHighBalcony", lowerP6MinX, AegisPanelWidth, 0.650f, 0.920f, 0.405f, 0.55f, oneWay: false, null, 0f);

            // Panel 7 (Twin Arch - AI V2 new.png, x: 88.56 .. 105.84): 3 SOLID overhead platforms above wide crystal pit!
            AddCustomWidthPlatform(lowerArena.transform, "LowerP7_LeftFloatPlat", lowerP7MinX, AegisPanelWidth, 0.182f, 0.394f, 0.560f, 0.52f, oneWay: false, null, 0f);
            AddCustomWidthPlatform(lowerArena.transform, "LowerP7_MidLongPlat", lowerP7MinX, AegisPanelWidth, 0.397f, 0.679f, 0.483f, 0.55f, oneWay: false, null, 0f);
            AddCustomWidthPlatform(lowerArena.transform, "LowerP7_RightHighPlat", lowerP7MinX, AegisPanelWidth, 0.700f, 0.959f, 0.423f, 0.52f, oneWay: false, null, 0f);

            // Panel 8 (Closing Right Wall, x: 105.84 .. 123.12)
            AddCustomWidthPlatform(lowerArena.transform, "LowerP8_CenterFloatPlat", lowerP8MinX, AegisPanelWidth, 0.470f, 0.740f, 0.470f, 0.55f, oneWay: false, null, 0f);

            // Side walls aligned to the inner stone faces of Panel 1 (left) and Panel 8 (right closing wall at 81%)
            float leftWallX = lowerP1MinX + (0.08f * AegisPanelWidth);
            float rightWallX = lowerP8MinX + (0.81f * AegisPanelWidth);
            EnsureInvisibleCollider(lowerArena.transform, "Lower_WallLeft", new Vector3(leftWallX, 0f, 0f), new Vector2(0.8f, ZoneHeight + 1f));
            EnsureInvisibleCollider(lowerArena.transform, "Lower_WallRight", new Vector3(rightWallX, 0f, 0f), new Vector2(0.8f, ZoneHeight + 1f));

            // Ceiling split around Panel 2's skylight opening (x: 22.80 .. 29.04) so Bit can jump out into Transition_ToRoom2
            float skylightCenterX = lowerP2MinX + (0.50f * AegisPanelWidth); // 25.92
            float skylightHalfGap = 3.10f;
            float leftCeilEnd = skylightCenterX - skylightHalfGap;
            float rightCeilStart = skylightCenterX + skylightHalfGap;
            EnsureInvisibleCollider(lowerArena.transform, "Lower_CeilingLeft", new Vector3((lowerMinX + leftCeilEnd) * 0.5f, ZoneHalfHeight + 0.3f, 0f), new Vector2(leftCeilEnd - lowerMinX, 0.6f));
            EnsureInvisibleCollider(lowerArena.transform, "Lower_CeilingRight", new Vector3((rightCeilStart + lowerMaxX) * 0.5f, ZoneHalfHeight + 0.3f, 0f), new Vector2(lowerMaxX - rightCeilStart, 0.6f));
            EditorUtility.SetDirty(lowerArena);

            // Transitions & SpawnPoints
            Transform transitions = GetOrCreateChild(arena.transform, "RoomTransitions");
            EnsureTransitionTrigger(
                transitions,
                "Transition_ToRoom2",
                new Vector3(skylightCenterX, ZoneHalfHeight - 0.45f, 0f),
                new Vector2(5.4f, 1.0f),
                Room2SceneName,
                "FromLower"
            );

            // Drop-in spawn point near the top of the purple skylight beam (falls smoothly onto the glowing floor circle)
            Vector3 fromTopSpawnPos = new Vector3(skylightCenterX, 5.20f, 0f);
            EnsureSpawnPoint(transitions, "Spawn_FromTop", fromTopSpawnPos, facingDirection: 1);

            // Trench drop trigger in Panel 6 -> transitions to Room4_DeepUnderground (Poros Masuk)!
            float trenchCenterX = (trenchMinX + trenchMaxX) * 0.5f; // 84.76
            EnsureTransitionTrigger(
                transitions,
                "Transition_ToDeep",
                new Vector3(trenchCenterX, -ZoneHalfHeight + 0.45f, 0f),
                new Vector2(4.2f, 1.3f),
                Room4SceneName,
                "FromTop"
            );

            // Emerge directly above Panel 6's vertical trench when Super Charge Jumping back up from Room4_DeepUnderground
            EnsureSpawnPoint(transitions, "Spawn_FromDeep", new Vector3(trenchCenterX, floorTopY + 0.25f, 0f), facingDirection: -1, launchVelocityY: 12.0f);

            // === LANTAI 2 (UNDERGROUND) ARCHITECTURAL HAZARDS & CHECKPOINT (100% matched to baked map art!) ===
            GameObject uObstacles = new GameObject("Underground_Obstacles");
            uObstacles.transform.SetParent(arena.transform, false);

            // 1. Minimal Holo-Crest aligned directly above the pre-drawn cyan monitor in Aegis_Room_1_Color.png (x = 29.82%)
            AddCheckpointTerminal(uObstacles.transform, "Checkpoint_UndergroundEntry", new Vector3(lowerP1MinX + (0.2982f * AegisPanelWidth), floorTopY, 0f), "UNDERGROUND CACHE", obs.TerminalBeacon, null);

            // 2. Contour-matched Recessed Crystal Pit hitboxes in Panel 4 lower archway (strictly inside sunken crystals, zero air above!)
            Vector3 u4LeftSafe = new Vector3(lowerP4MinX + (0.12f * AegisPanelWidth), floorTopY + 0.15f, 0f);
            Vector3 u4RightSafe = new Vector3(lowerP4MinX + (0.72f * AegisPanelWidth), floorTopY + 0.15f, 0f);
            AddExactBoundsCrystalHazard(uObstacles.transform, "RecessedCrystals_U4_Left",  lowerP4MinX + (0.242f * AegisPanelWidth), lowerP4MinX + (0.415f * AegisPanelWidth), ZoneMapY(0.765f, 0f), ZoneMapY(0.862f, 0f), u4LeftSafe, u4RightSafe);
            AddExactBoundsCrystalHazard(uObstacles.transform, "RecessedCrystals_U4_Mid",   lowerP4MinX + (0.415f * AegisPanelWidth), lowerP4MinX + (0.478f * AegisPanelWidth), ZoneMapY(0.822f, 0f), ZoneMapY(0.865f, 0f), u4LeftSafe, u4RightSafe);
            AddExactBoundsCrystalHazard(uObstacles.transform, "RecessedCrystals_U4_Right", lowerP4MinX + (0.478f * AegisPanelWidth), lowerP4MinX + (0.632f * AegisPanelWidth), ZoneMapY(0.765f, 0f), ZoneMapY(0.862f, 0f), u4LeftSafe, u4RightSafe);

            // 3. Double Broken Bridge Chasm Triggers in Panel 5 flanking the Center Pillar Sanctuary Island
            EnsureSideAwareChasmRespawnTrigger(
                uObstacles.transform,
                "Chasm_U5_LeftPit",
                new Vector3((p5LeftGapMinX + p5LeftGapMaxX) * 0.5f, -ZoneHalfHeight + 0.65f, 0f),
                new Vector2((p5LeftGapMaxX - p5LeftGapMinX) + 0.5f, 1.6f),
                new Vector3(p5LeftGapMinX - 1.6f, floorTopY + 0.15f, 0f),
                new Vector3(p5LeftGapMaxX + 1.8f, floorTopY + 0.15f, 0f)
            );
            EnsureSideAwareChasmRespawnTrigger(
                uObstacles.transform,
                "Chasm_U5_RightPit",
                new Vector3((p5RightGapMinX + p5RightGapMaxX) * 0.5f, -ZoneHalfHeight + 0.65f, 0f),
                new Vector2((p5RightGapMaxX - p5RightGapMinX) + 0.5f, 1.6f),
                new Vector3(p5RightGapMinX - 1.8f, floorTopY + 0.15f, 0f),
                new Vector3(p5RightGapMaxX + 1.8f, floorTopY + 0.15f, 0f)
            );

            // 4. Exact-bounds Recessed Crystal + Electric Pit in Panel 7 Twin Arch (strictly inside sunken crystals: normY 0.758 .. 0.818!)
            AddExactBoundsCrystalHazard(
                uObstacles.transform,
                "RecessedCrystals_U7_TwinArchWide",
                lowerP7MinX + (0.245f * AegisPanelWidth),
                lowerP7MinX + (0.770f * AegisPanelWidth),
                ZoneMapY(0.758f, 0f),
                ZoneMapY(0.818f, 0f),
                new Vector3(lowerP7MinX + (0.10f * AegisPanelWidth), floorTopY + 0.15f, 0f),
                new Vector3(lowerP7MinX + (0.90f * AegisPanelWidth), floorTopY + 0.15f, 0f)
            );
            // Subtle crackling animated electric arcs tucked flush over the recessed Twin Arch crystals
            AddDecorativeAnimatedArcs(
                uObstacles.transform,
                "ArcVFX_U7_TwinArchCrystals",
                lowerP7MinX + (0.245f * AegisPanelWidth),
                lowerP7MinX + (0.770f * AegisPanelWidth),
                ZoneMapY(0.768f, 0f),
                arcHeight: 0.66f,
                segmentCount: 3,
                arcFrames: obs.ElectricArcFrames,
                fps: 13f,
                tint: new Color(0.88f, 0.90f, 1f, 0.68f)
            );

            // 5. Lantai 2 Collectibles: Backup Key #2 (Panel 8 Vault), Packet Leech Chip (Panel 4 High Deck), & 2 Data Core Cubes
            Transform l2Loot = GetOrCreateChild(arena.transform, "Collectibles");
            AddWorldCollectible(l2Loot, "DataCore_L2_LeftHigh",    new Vector3(lowerP1MinX + (0.350f * AegisPanelWidth), ZoneMapY(0.390f, 0f) + 0.90f, 0f), WorldCollectibleKind.DataCoreCube, string.Empty, "DATA CORE CUBE", "West Catacomb Ledge", 45);
            AddWorldCollectible(l2Loot, "Chip_L2_PacketLeech",     new Vector3(lowerP4MinX + (0.620f * AegisPanelWidth), ZoneMapY(0.345f, 0f) + 0.90f, 0f), WorldCollectibleKind.KernelChip,   ProfileSaveSystem.ChipPacketLeech, "PACKET LEECH", "+50% Energy Gain on Kill");
            AddWorldCollectible(l2Loot, "DataCore_L2_PillarDeck",  new Vector3(lowerP5MinX + (0.655f * AegisPanelWidth), ZoneMapY(0.405f, 0f) + 0.90f, 0f), WorldCollectibleKind.DataCoreCube, string.Empty, "DATA CORE CUBE", "Pillar Sanctuary Cache", 50);
            AddWorldCollectible(l2Loot, "Key_L2_CatacombKey",      new Vector3(lowerP8MinX + (0.600f * AegisPanelWidth), floorTopY + 1.00f, 0f),            WorldCollectibleKind.BackupKey,    ProfileSaveSystem.KeyCatacomb, "CATACOMB BACKUP KEY", "Deep Cache Vault");

            EditorUtility.SetDirty(uObstacles);

            EnsureChasmRespawnTrigger(
                transitions,
                "ChasmRespawn_Bottom",
                new Vector3((lowerMinX + lowerMaxX) * 0.5f, -12.5f, 0f),
                new Vector2((lowerMaxX - lowerMinX) + 12f, 2.5f),
                new Vector3(skylightCenterX, floorTopY + 0.15f, 0f)
            );
            GameObject bit = FindPlayerObject();
            if (bit != null)
            {
                bit.transform.position = new Vector3(skylightCenterX, floorTopY + 0.10f, 0f);
                bit.transform.localScale = Vector3.one;
                EditorUtility.SetDirty(bit);
            }

            SetupCameraFollow(
                new Vector2(lowerMinX, -ZoneHalfHeight),
                new Vector2(lowerMaxX, ZoneHalfHeight),
                Room2CameraOrthoSize,
                hasLowerChamber: false
            );

            // Spread AdCrawler & SpyMoth enemies across the 8-panel underground hall (keeping Skylight & Trench spawns safe!)
            SpawnRoom3Enemies();

            EditorUtility.SetDirty(bgRoot);
            EditorUtility.SetDirty(arena);
        }

        private static void ConfigureRoom4DeepUndergroundScene(Sprite[] deepSprites, Sprite wideSprite, Sprite smallSprite, ObstacleSpritePack obs)
        {
            DestroyRootObjectsStartingWith("Gambar ChatGPT");
            DestroyRootObjectsStartingWith("Aegis_Room_");
            DestroyRootObjectsStartingWith("Aegis_Underground_");
            DestroyRootObjectsStartingWith("new");
            DestroyRootObjectsStartingWith("Benteng neon");
            DestroyRootObjectsStartingWith("Ruang Benteng");
            DestroyIfExists("TestEnemies");
            DestroyIfExists("Background");
            DestroyIfExists("TestArena");

            GameObject bgRoot = new GameObject("Background");
            bgRoot.transform.position = new Vector3(0f, 0f, 10f);

            GameObject arena = new GameObject("TestArena");

            // === 7-PANEL UNIFORM-SCALE DEEP UNDERGROUND (RIGHT -> LEFT: 01_Poros_Masuk .. 05_Kontrol -> 06_Arena_Bos -> Ruang_Pasca_Bos) ===
            // Uniform scale = LowerHDScale (17.28 / 12.54 = 1.37799) aligns every floor, ceiling, doorway, and pipe to the single pixel!
            float postBossW = 15.36f * LowerHDScale;   // 21.166
            float postBossH = 8.64f * LowerHDScale;    // 11.906
            float bossW = 18.81f * LowerHDScale;       // 25.920
            float bossH = 18.34f * LowerHDScale;       // 25.272
            float corrW = AegisPanelWidth;             // 17.280

            // Horizontal spans (LEFT -> RIGHT)
            float p0MinX = 0f;                         //   0.000 ..  21.166 (Ruang Pasca Bos)
            float p6MinX = p0MinX + postBossW;         //  21.166 ..  47.086 (06 Arena Bos)
            float p5MinX = p6MinX + bossW;             //  47.086 ..  64.366 (05 Ruang Kontrol)
            float p4MinX = p5MinX + corrW;             //  64.366 ..  81.646 (04 Ruang Maintenance)
            float p3MinX = p4MinX + corrW;             //  81.646 ..  98.926 (03 Ruang Relay)
            float p2MinX = p3MinX + corrW;             //  98.926 .. 116.206 (02 Jalur Korslet)
            float p1MinX = p2MinX + corrW;             // 116.206 .. 133.486 (01 Poros Masuk)
            float totalMaxX = p1MinX + corrW;          // 133.486

            // Vertical spans (Corridor 01..05 & Boss top flush at +8.64; Post-Boss bottom flush with Boss bottom at -16.632)
            float topY = ZoneHalfHeight;               // +8.640
            float bossBottomY = topY - bossH;          // -16.632
            float bossCenterY = topY - (bossH * 0.5f); //  -3.996
            float postBossTopY = bossBottomY + postBossH;          //  -4.726
            float postBossCenterY = bossBottomY + (postBossH * 0.5f); // -10.679

            GameObject deepBgGroup = new GameObject("DeepUnderground_BG");
            deepBgGroup.transform.SetParent(bgRoot.transform, false);

            string[] names =
            {
                "Deep_00_RuangPascaBos",
                "Deep_06_ArenaBos",
                "Deep_05_RuangKontrol",
                "Deep_04_RuangMaintenance",
                "Deep_03_RuangRelay",
                "Deep_02_JalurKorslet",
                "Deep_01_PorosMasuk"
            };
            float[] centersX =
            {
                p0MinX + (postBossW * 0.5f),
                p6MinX + (bossW * 0.5f),
                p5MinX + (corrW * 0.5f),
                p4MinX + (corrW * 0.5f),
                p3MinX + (corrW * 0.5f),
                p2MinX + (corrW * 0.5f),
                p1MinX + (corrW * 0.5f)
            };
            float[] centersY = { postBossCenterY, bossCenterY, 0f, 0f, 0f, 0f, 0f };

            for (int i = 0; i < names.Length; i++)
            {
                GameObject pGo = new GameObject(names[i]);
                pGo.transform.SetParent(deepBgGroup.transform, false);
                pGo.transform.localPosition = new Vector3(centersX[i], centersY[i], 0f);
                pGo.transform.localRotation = Quaternion.identity;
                pGo.transform.localScale = new Vector3(LowerHDRenderScale, LowerHDRenderScale, 1f);

                var sr = pGo.AddComponent<SpriteRenderer>();
                if (deepSprites != null && i < deepSprites.Length && deepSprites[i] != null)
                {
                    sr.sprite = deepSprites[i];
                }
                sr.sortingOrder = -100;
                sr.color = Color.white;
                EditorUtility.SetDirty(pGo);
            }
            EditorUtility.SetDirty(deepBgGroup);

            GameObject deepArena = new GameObject("DeepUnderground_Platforms");
            deepArena.transform.SetParent(arena.transform, false);

            // 1. Corridor Main Floor stepped cleanly down into every recessed pit/electric grate so hitboxes NEVER float above the floor!
            //    P4 Fan Pit: 0.302..0.702 (pit bottom 0.865) | P3 Wide Electric Grate: 0.210..0.815 (grate bottom 0.796) | P2 Wide Electric Grate: 0.152..0.818 (grate bottom 0.796)
            float corrFloorTopY = ZoneMapY(0.752f, 0f);                 // -4.355
            float grateFloorTopY = ZoneMapY(0.796f, 0f);                // -5.115
            float bossLedgeMinX = p6MinX + (0.830f * bossW);            // 42.680
            float d4PitMinX = p4MinX + (0.302f * corrW);
            float d4PitMaxX = p4MinX + (0.702f * corrW);
            float d3GrateMinX = p3MinX + (0.210f * corrW);
            float d3GrateMaxX = p3MinX + (0.815f * corrW);
            float d2GrateMinX = p2MinX + (0.152f * corrW);
            float d2GrateMaxX = p2MinX + (0.818f * corrW);

            AddWorldPlatform(deepArena.transform, "Deep_Floor_BossLedgeToD4Left", bossLedgeMinX, d4PitMinX, corrFloorTopY, 1.15f, oneWay: false, null);
            AddWorldPlatform(deepArena.transform, "Deep_Floor_D4PitBottom", d4PitMinX - 0.1f, d4PitMaxX + 0.1f, ZoneMapY(0.865f, 0f), 1.00f, oneWay: false, null);
            AddWorldPlatform(deepArena.transform, "Deep_Floor_D4RightToD3Grate", d4PitMaxX, d3GrateMinX, corrFloorTopY, 1.15f, oneWay: false, null);
            AddWorldPlatform(deepArena.transform, "Deep_Floor_D3GrateBottom", d3GrateMinX - 0.08f, d3GrateMaxX + 0.08f, grateFloorTopY, 1.00f, oneWay: false, null);
            AddWorldPlatform(deepArena.transform, "Deep_Floor_D3RightToD2Grate", d3GrateMaxX, d2GrateMinX, corrFloorTopY, 1.15f, oneWay: false, null);
            AddWorldPlatform(deepArena.transform, "Deep_Floor_D2GrateBottom", d2GrateMinX - 0.08f, d2GrateMaxX + 0.08f, grateFloorTopY, 1.00f, oneWay: false, null);
            AddWorldPlatform(deepArena.transform, "Deep_Floor_D2RightToShaft", d2GrateMaxX, totalMaxX, corrFloorTopY, 1.15f, oneWay: false, null);

            // 2. Boss Arena + Ruang Pasca Bos Main Floor (flush across p0 & p6) -> topY = -14.06
            float bossFloorTopY = topY - (0.898f * bossH);              // -14.055
            float bossFloorMaxX = p6MinX + (0.835f * bossW);            // 42.810
            AddWorldPlatform(deepArena.transform, "Deep_BossAndPostFloor", p0MinX, bossFloorMaxX, bossFloorTopY, 1.15f, oneWay: false, null);

            // Solid vertical step wall under Boss Arena's right entry ledge (prevents clipping into the cliff under 05_Ruang_Kontrol)
            float cliffHeight = corrFloorTopY - bossFloorTopY;
            EnsureInvisibleCollider(deepArena.transform, "Deep_BossRightCliffWall", new Vector3(bossLedgeMinX + 0.35f, bossFloorTopY + (cliffHeight * 0.5f), 0f), new Vector2(0.7f, cliffHeight));

            // 3. Elevated SOLID platforms on Room 4 Corridor Panels (01..04) — pixel-locked to V3 redrawn high-platform art!
            // Panel 1 (Poros Masuk): 0.557 & 0.422 (right shaft kept completely open for Super Charge Jump launch back to Room3!)
            AddCustomWidthPlatform(deepArena.transform, "DeepP1_LeftLowPlat", p1MinX, corrW, 0.158f, 0.394f, 0.557f, 0.52f, oneWay: false, null, 0f);
            AddCustomWidthPlatform(deepArena.transform, "DeepP1_MidRightPlat", p1MinX, corrW, 0.396f, 0.618f, 0.422f, 0.52f, oneWay: false, null, 0f);

            // Panel 2 (Jalur Korslet — 3 high platforms: 0.526 -> long center 0.423 -> 0.526 above wide animated electric grate!)
            AddCustomWidthPlatform(deepArena.transform, "DeepP2_LeftStepPlat", p2MinX, corrW, 0.118f, 0.272f, 0.526f, 0.52f, oneWay: false, null, 0f);
            AddCustomWidthPlatform(deepArena.transform, "DeepP2_MidLongPlat", p2MinX, corrW, 0.365f, 0.643f, 0.423f, 0.55f, oneWay: false, null, 0f);
            AddCustomWidthPlatform(deepArena.transform, "DeepP2_RightStepPlat", p2MinX, corrW, 0.728f, 0.880f, 0.526f, 0.52f, oneWay: false, null, 0f);

            // Panel 3 (Ruang Relay — 3 high platforms: 0.522 -> NEW long center walkway 0.423 -> 0.523 above wide animated electric grate!)
            AddCustomWidthPlatform(deepArena.transform, "DeepP3_LeftPlat", p3MinX, corrW, 0.008f, 0.219f, 0.522f, 0.52f, oneWay: false, null, 0f);
            AddCustomWidthPlatform(deepArena.transform, "DeepP3_MidLongPlat", p3MinX, corrW, 0.310f, 0.710f, 0.423f, 0.55f, oneWay: false, null, 0f);
            AddCustomWidthPlatform(deepArena.transform, "DeepP3_RightPlat", p3MinX, corrW, 0.780f, 0.992f, 0.523f, 0.52f, oneWay: false, null, 0f);

            // Panel 4 (Ruang Maintenance — 3 high ascending catwalks: 0.549 -> 0.470 -> 0.392 over recessed crystal pit!)
            AddCustomWidthPlatform(deepArena.transform, "DeepP4_LeftLowPlat", p4MinX, corrW, 0.132f, 0.378f, 0.549f, 0.52f, oneWay: false, null, 0f);
            AddCustomWidthPlatform(deepArena.transform, "DeepP4_MidLongCatwalk", p4MinX, corrW, 0.375f, 0.635f, 0.470f, 0.55f, oneWay: false, null, 0f);
            AddCustomWidthPlatform(deepArena.transform, "DeepP4_RightMidPlat", p4MinX, corrW, 0.646f, 0.905f, 0.392f, 0.52f, oneWay: false, null, 0f);

            // Panel 5 (Ruang Kontrol): kept completely open & calm (no low steps blocking the Pre-Boss Checkpoint console!)

            // 4. Elevated SOLID platforms inside 06_Arena_Bos (clear Super Charge Jump exit lane right of RightPlat!)
            float bossPlatTopY = topY - (0.398f * bossH); // -1.42
            AddWorldPlatform(deepArena.transform, "DeepBoss_LeftPlat", p6MinX + (0.160f * bossW), p6MinX + (0.300f * bossW), bossPlatTopY, 0.55f, oneWay: false, null);
            AddWorldPlatform(deepArena.transform, "DeepBoss_RightPlat", p6MinX + (0.630f * bossW), p6MinX + (0.760f * bossW), bossPlatTopY, 0.55f, oneWay: false, null);

            // 5. Enclosing walls & split ceilings
            float leftEndWallX = p0MinX + 1.05f;
            float rightEndWallX = p1MinX + (0.935f * corrW); // right wall of entry shaft (~132.36)
            EnsureInvisibleCollider(deepArena.transform, "Deep_WallLeft", new Vector3(leftEndWallX, postBossCenterY, 0f), new Vector2(0.8f, postBossH + 1f));
            EnsureInvisibleCollider(deepArena.transform, "Deep_WallRight", new Vector3(rightEndWallX, 0f, 0f), new Vector2(0.8f, ZoneHeight + 1f));

            // Post-Boss ceiling + Boss Arena upper-left wall (above doorway at y > postBossTopY)
            EnsureInvisibleCollider(deepArena.transform, "Deep_PostBossCeiling", new Vector3((p0MinX + p6MinX + 0.8f) * 0.5f, postBossTopY + 0.3f, 0f), new Vector2(postBossW + 0.8f, 0.6f));
            float bossUpperLeftWallH = topY - postBossTopY;
            EnsureInvisibleCollider(deepArena.transform, "Deep_BossUpperLeftWall", new Vector3(p6MinX + 0.4f, postBossTopY + (bossUpperLeftWallH * 0.5f), 0f), new Vector2(0.8f, bossUpperLeftWallH));

            // Main ceiling (split around Panel 1's vertical shaft x: 127.78 .. 132.00 so Bit can jump back up into Transition_ToRoom3)
            float shaftMinX = p1MinX + (0.670f * corrW); // 127.78
            float shaftMaxX = p1MinX + (0.915f * corrW); // 132.02
            float shaftCenterX = (shaftMinX + shaftMaxX) * 0.5f; // 129.90
            EnsureInvisibleCollider(deepArena.transform, "Deep_CeilingMain", new Vector3((p6MinX + shaftMinX) * 0.5f, topY + 0.3f, 0f), new Vector2(shaftMinX - p6MinX, 0.6f));
            EnsureInvisibleCollider(deepArena.transform, "Deep_CeilingRightCap", new Vector3((shaftMaxX + totalMaxX) * 0.5f, topY + 0.3f, 0f), new Vector2(totalMaxX - shaftMaxX, 0.6f));
            EditorUtility.SetDirty(deepArena);

            // 6. Transitions & SpawnPoints
            Transform transitions = GetOrCreateChild(arena.transform, "RoomTransitions");
            EnsureTransitionTrigger(
                transitions,
                "Transition_ToRoom3",
                new Vector3(shaftCenterX, topY - 0.45f, 0f),
                new Vector2(4.2f, 1.0f),
                Room3SceneName,
                "FromDeep"
            );

            // Drop-in spawn point dead-center in Poros Masuk's shaft (falls cleanly onto the floor facing left!)
            Vector3 fromTopSpawnPos = new Vector3(shaftCenterX, 5.20f, 0f);
            EnsureSpawnPoint(transitions, "Spawn_FromTop", fromTopSpawnPos, facingDirection: -1);

            // === LANTAI 3 (DEEP UNDERGROUND) ARCHITECTURAL HAZARDS & PRE-BOSS CHECKPOINT (AI V2 — Always-On Wide Electric Floors!) ===
            GameObject dObstacles = new GameObject("DeepUnderground_Obstacles");
            dObstacles.transform.SetParent(arena.transform, false);

            // 1. Panel 02 (02_Jalur_Korslet): Exact recessed electric grate hitbox (normY 0.756 .. 0.796 — strictly inside the recessed trough, ZERO protrusion above floor!)
            AddContinuousElectricFloor(
                dObstacles.transform,
                "ElectricFloor_D2_WideAlwaysOn",
                p2MinX + (0.155f * corrW),
                p2MinX + (0.815f * corrW),
                hitboxTopY: ZoneMapY(0.756f, 0f),
                hitboxBottomY: ZoneMapY(0.796f, 0f),
                visualCenterY: ZoneMapY(0.774f, 0f),
                arcHeight: 0.76f,
                segmentCount: 4,
                arcFrames: obs.ElectricArcFrames
            );

            // 2. Panel 03 (03_Ruang_Relay): Wide recessed always-on animated electric grate (normY 0.756 .. 0.796 — forces overhead 3-platform route!)
            AddContinuousElectricFloor(
                dObstacles.transform,
                "ElectricFloor_D3_WideAlwaysOn",
                p3MinX + (0.212f * corrW),
                p3MinX + (0.813f * corrW),
                hitboxTopY: ZoneMapY(0.756f, 0f),
                hitboxBottomY: ZoneMapY(0.796f, 0f),
                visualCenterY: ZoneMapY(0.774f, 0f),
                arcHeight: 0.76f,
                segmentCount: 4,
                arcFrames: obs.ElectricArcFrames
            );

            // 3. Panel 04 (04_Ruang_Maintenance): Contour-matched Recessed Crystal Service Pit hitboxes strictly hugging the sunken crystals & broken grate!
            Vector3 d4LeftSafe = new Vector3(p4MinX + (0.18f * corrW), corrFloorTopY + 0.15f, 0f);
            Vector3 d4RightSafe = new Vector3(p4MinX + (0.80f * corrW), corrFloorTopY + 0.15f, 0f);
            AddExactBoundsCrystalHazard(dObstacles.transform, "RecessedCrystals_D4_EdgeL",    p4MinX + (0.305f * corrW), p4MinX + (0.358f * corrW), ZoneMapY(0.818f, 0f), ZoneMapY(0.862f, 0f), d4LeftSafe, d4RightSafe);
            AddExactBoundsCrystalHazard(dObstacles.transform, "RecessedCrystals_D4_ClusterL", p4MinX + (0.358f * corrW), p4MinX + (0.482f * corrW), ZoneMapY(0.778f, 0f), ZoneMapY(0.862f, 0f), d4LeftSafe, d4RightSafe);
            AddExactBoundsCrystalHazard(dObstacles.transform, "RecessedCrystals_D4_Mid",      p4MinX + (0.482f * corrW), p4MinX + (0.518f * corrW), ZoneMapY(0.815f, 0f), ZoneMapY(0.862f, 0f), d4LeftSafe, d4RightSafe);
            AddExactBoundsCrystalHazard(dObstacles.transform, "RecessedCrystals_D4_ClusterR", p4MinX + (0.518f * corrW), p4MinX + (0.652f * corrW), ZoneMapY(0.772f, 0f), ZoneMapY(0.862f, 0f), d4LeftSafe, d4RightSafe);
            AddExactBoundsCrystalHazard(dObstacles.transform, "RecessedCrystals_D4_EdgeR",    p4MinX + (0.652f * corrW), p4MinX + (0.698f * corrW), ZoneMapY(0.818f, 0f), ZoneMapY(0.862f, 0f), d4LeftSafe, d4RightSafe);

            // 4. Minimal Holo-Crest Pre-Boss Checkpoint aligned directly in front of the built-in 3-screen console in 05_Ruang_Kontrol.png (normX: 0.5698)
            AddCheckpointTerminal(dObstacles.transform, "Checkpoint_D5_PreBoss", new Vector3(p5MinX + (0.5698f * corrW), corrFloorTopY, 0f), "CONTROL ROOM", obs.TerminalBeacon, null);

            // 5. Lantai 3 Collectibles: Firewall Plating Chip (Poros Masuk), Maintenance Data Core Cube, & Final Backup Key #3 (Ruang Pasca Bos!)
            Transform l3Loot = GetOrCreateChild(arena.transform, "Collectibles");
            AddWorldCollectible(l3Loot, "Chip_L3_FirewallPlating",  new Vector3(p1MinX + (0.510f * corrW),    ZoneMapY(0.422f, 0f) + 0.90f, 0f), WorldCollectibleKind.KernelChip,   ProfileSaveSystem.ChipFirewallPlating, "FIREWALL PLATING", "+1 Max Integrity Heart");
            AddWorldCollectible(l3Loot, "DataCore_L3_Maintenance",  new Vector3(p4MinX + (0.780f * corrW),    ZoneMapY(0.392f, 0f) + 0.90f, 0f), WorldCollectibleKind.DataCoreCube, string.Empty, "DATA CORE CUBE", "Maintenance Catwalk Cache", 50);
            AddWorldCollectible(l3Loot, "Key_L3_KernelKey",         new Vector3(p0MinX + (0.360f * postBossW), bossFloorTopY + 1.05f, 0f),       WorldCollectibleKind.BackupKey,    ProfileSaveSystem.KeyKernel, "KERNEL BACKUP KEY", "Core Kernel Vault");

            SetupBossTool.EnsureBossInOpenRoom4Scene();

            EditorUtility.SetDirty(dObstacles);

            EnsureChasmRespawnTrigger(
                transitions,
                "ChasmRespawn_Bottom",
                new Vector3((p0MinX + totalMaxX) * 0.5f, -18.5f, 0f),
                new Vector2((totalMaxX - p0MinX) + 12f, 2.5f),
                new Vector3(shaftCenterX, corrFloorTopY + 0.15f, 0f)
            );
            GameObject bit = FindPlayerObject();
            if (bit != null)
            {
                bit.transform.position = new Vector3(shaftCenterX, corrFloorTopY + 0.10f, 0f);
                bit.transform.localScale = Vector3.one;
                EditorUtility.SetDirty(bit);
            }

            // Stepped camera bounds cleanly covering Post-Boss (low) | Boss Arena (tall) | Corridor (upper) with zero void!
            SetupSteppedCameraFollow(
                new Vector2(p0MinX, bossBottomY),
                new Vector2(totalMaxX, topY),
                Room4CameraOrthoSize,
                leftRoomMaxX: p6MinX,
                leftRoomMaxY: postBossTopY,
                midBossMaxX: p5MinX,
                rightCorridorMinY: -ZoneHalfHeight
            );

            // Spread AdCrawler & SpyMoth enemies along Deep Underground corridors 01..05 (leaving Boss Arena & Post-Boss clear!)
            SpawnRoom4Enemies();

            EditorUtility.SetDirty(bgRoot);
            EditorUtility.SetDirty(arena);
        }

        private static void SpawnRoom2Enemies()
        {
            DestroyIfExists("Enemies");
            GameObject crawlerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AdCrawlerPrefabPath);
            GameObject mothPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SpyMothPrefabPath);
            if (crawlerPrefab == null && mothPrefab == null) return;

            GameObject root = new GameObject("Enemies");

            // Panel 00a: Moonlit Entry (x: 0..22.08, floor topY = -4.63; keep Spawn_FromLeft at x=3.0 safe)
            SpawnEnemyInstance(root.transform, crawlerPrefab, "AdCrawler_L1_Moonlit", new Vector3(13.5f, -4.58f, 0f));

            // Panel 00b: Outer Ramparts (x: 22.08..44.15; wide crystal pit below archway — place AdCrawler on top battlements deck!)
            SpawnEnemyInstance(root.transform, crawlerPrefab, "AdCrawler_L1_RampartsDeck", new Vector3(37.5f, ZoneMapY(0.348f) + 0.06f, 0f));
            SpawnEnemyInstance(root.transform, mothPrefab, "SpyMoth_L1_RampartsSky", new Vector3(33.5f, 2.90f, 0f));

            // Panel 1: Approach (x: 44.15..66.23; Broken Sky-Bridge Chasm at x=49.9..59.3 — keep crawler on solid left bridge!)
            SpawnEnemyInstance(root.transform, crawlerPrefab, "AdCrawler_L1_Approach", new Vector3(47.4f, -4.58f, 0f));
            SpawnEnemyInstance(root.transform, mothPrefab, "SpyMoth_L1_ApproachSky", new Vector3(55.0f, 0.30f, 0f));

            // Panel 2: Kiri (x: 66.23..83.51, floor topY = -4.68)
            SpawnEnemyInstance(root.transform, crawlerPrefab, "AdCrawler_L1_Kiri", new Vector3(75.5f, -4.63f, 0f));

            // Panel 3: Tengah (x: 83.51..100.79, chasm center 95.22; keep SpyMoth high enough above vertical climb-up pop!)
            SpawnEnemyInstance(root.transform, mothPrefab, "SpyMoth_L1_ChasmGuard", new Vector3(95.22f, 3.10f, 0f));

            // Panel 4: Kanan (x: 100.79..118.07; wide crystal pit 0.21..0.78 — AdCrawler patrols NEW floating platform above!)
            SpawnEnemyInstance(root.transform, crawlerPrefab, "AdCrawler_L1_KananFloat", new Vector3(109.4f, ZoneMapY(0.548f) + 0.06f, 0f));
            SpawnEnemyInstance(root.transform, mothPrefab, "SpyMoth_L1_KananAir", new Vector3(111.5f, 2.10f, 0f));

            // Panel 5: Core Sanctum (x: 118.07..140.15, floor topY = -4.53)
            SpawnEnemyInstance(root.transform, crawlerPrefab, "AdCrawler_L1_SanctumFloor", new Vector3(129.0f, -4.48f, 0f));
            SpawnEnemyInstance(root.transform, mothPrefab, "SpyMoth_L1_SanctumCrystal", new Vector3(130.0f, 0.80f, 0f));

            EditorUtility.SetDirty(root);
        }

        private static void SpawnRoom3Enemies()
        {
            DestroyIfExists("Enemies");
            GameObject crawlerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AdCrawlerPrefabPath);
            GameObject mothPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SpyMothPrefabPath);
            if (crawlerPrefab == null && mothPrefab == null) return;

            GameObject root = new GameObject("Enemies");

            // Panel 1: Left Wall (floor topY = -4.234; keep Checkpoint on drawn terminal at x=5.15 peaceful)
            SpawnEnemyInstance(root.transform, crawlerPrefab, "AdCrawler_U1_LeftHall", new Vector3(12.2f, -4.18f, 0f));
            SpawnEnemyInstance(root.transform, mothPrefab, "SpyMoth_U1_HighArch", new Vector3(12.5f, 1.80f, 0f));

            // Panel 4: High Deck (floor topY = -4.234, high deck topY = +2.68; Spikes at x=43.0..47.8)
            SpawnEnemyInstance(root.transform, crawlerPrefab, "AdCrawler_U4_LowerFloor", new Vector3(51.0f, -4.18f, 0f));
            SpawnEnemyInstance(root.transform, crawlerPrefab, "AdCrawler_U4_HighDeck", new Vector3(47.0f, 2.73f, 0f));

            // Panel 5: Pillar Bridge (Double Chasms at 56.7..60.9 & 67.3..69.9; keep SpyMoth patrolling above center island)
            SpawnEnemyInstance(root.transform, mothPrefab, "SpyMoth_U5_PillarAir", new Vector3(63.8f, 0.85f, 0f));

            // Panel 6: Trench Bridge (keep Spawn_FromDeep at x=81.20 safe; crawler on safe left deck)
            SpawnEnemyInstance(root.transform, crawlerPrefab, "AdCrawler_U6_TrenchApproach", new Vector3(74.2f, -4.18f, 0f));
            SpawnEnemyInstance(root.transform, mothPrefab, "SpyMoth_U6_TrenchWatcher", new Vector3(78.0f, 1.10f, 0f));

            // Panel 7: Twin Arch (Dual Recessed Crystal Pogo Gauntlet — kept clean for crisp platforming!)

            // Panel 8: Right Wall (Closing reward hall guarded by crawler & moth)
            SpawnEnemyInstance(root.transform, crawlerPrefab, "AdCrawler_U8_EndVault", new Vector3(111.0f, -4.18f, 0f));
            SpawnEnemyInstance(root.transform, mothPrefab, "SpyMoth_U8_EndGuard", new Vector3(114.0f, 0.20f, 0f));

            EditorUtility.SetDirty(root);
        }

        private static void SpawnRoom4Enemies()
        {
            DestroyIfExists("Enemies");
            GameObject crawlerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AdCrawlerPrefabPath);
            GameObject mothPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SpyMothPrefabPath);
            if (crawlerPrefab == null && mothPrefab == null) return;

            GameObject root = new GameObject("Enemies");

            // Panel 1: Poros Masuk (keep drop shaft at x=129.9..132 safe; corridor floor topY = -4.355)
            SpawnEnemyInstance(root.transform, crawlerPrefab, "AdCrawler_D1_EntryGuard", new Vector3(120.0f, -4.30f, 0f));

            // Panel 2: Jalur Korslet (Always-on wide electric floor below; AdCrawler patrols RAISED long center platform at 0.423 + SpyMoth above!)
            SpawnEnemyInstance(root.transform, crawlerPrefab, "AdCrawler_D2_LongPlat", new Vector3(107.6f, ZoneMapY(0.423f) + 0.06f, 0f));
            SpawnEnemyInstance(root.transform, mothPrefab, "SpyMoth_D2_ShortCircuit", new Vector3(107.5f, 3.60f, 0f));

            // Panel 3: Ruang Relay (Wide always-on electric floor below; AdCrawler patrols NEW raised long center platform at 0.423 + SpyMoth above!)
            SpawnEnemyInstance(root.transform, crawlerPrefab, "AdCrawler_D3_RelayLongPlat", new Vector3(90.46f, ZoneMapY(0.423f) + 0.06f, 0f));
            SpawnEnemyInstance(root.transform, mothPrefab, "SpyMoth_D3_RelayAir", new Vector3(90.46f, 3.70f, 0f));

            // Panel 4: Ruang Maintenance (AdCrawler on left floor before crystal pit; SpyMoth cleanly above raised 0.392 catwalk!)
            SpawnEnemyInstance(root.transform, crawlerPrefab, "AdCrawler_D4_FanHall", new Vector3(67.6f, -4.30f, 0f));
            SpawnEnemyInstance(root.transform, mothPrefab, "SpyMoth_D4_VentAir", new Vector3(75.0f, 3.90f, 0f));

            // Panel 5: Ruang Kontrol (Pre-Boss Checkpoint room kept 100% enemy-free and safe!)

            EditorUtility.SetDirty(root);
        }

        private static void SpawnEnemyInstance(Transform parent, GameObject prefab, string instanceName, Vector3 worldPos)
        {
            if (prefab == null) return;

            GameObject instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            if (instance == null) return;

            instance.name = instanceName;
            instance.transform.SetParent(parent, false);
            instance.transform.position = worldPos;
            instance.transform.rotation = Quaternion.identity;
            EditorUtility.SetDirty(instance);
        }

        private static void PlaceStandardZone(
            Transform bgRoot,
            Transform arenaRoot,
            ZoneSpec spec,
            Sprite bgSprite,
            float zoneMinX,
            float zoneCenterY,
            Sprite wideSprite,
            Sprite smallSprite,
            bool addLeftStep,
            bool addRightStep)
        {
            float centerX = zoneMinX + ZoneHalfWidth;
            CreateBackgroundPanel(bgRoot, spec.ZoneName + "_BG", bgSprite, centerX, zoneCenterY);

            GameObject zoneGroup = new GameObject(spec.ZoneName);
            zoneGroup.transform.SetParent(arenaRoot, false);

            foreach (var plat in spec.Platforms)
            {
                Sprite chosen = plat.UseWideSprite ? wideSprite : smallSprite;
                AddVisiblePlatform(zoneGroup.transform, zoneMinX, zoneCenterY, plat, chosen);
            }

            if (addLeftStep && spec.EntryFloorNormY - CorridorFloorNormY > 0.08f)
            {
                float midNormY = (spec.EntryFloorNormY + CorridorFloorNormY) * 0.5f;
                AddVisiblePlatform(
                    zoneGroup.transform,
                    zoneMinX,
                    zoneCenterY,
                    new PlatformSpec("Step_FromLeftCorridor", 0.01f, 0.11f, midNormY, 0.70f, oneWay: true, useWideSprite: false),
                    smallSprite
                );
            }

            if (addRightStep)
            {
                float rightFloorY = spec.EntryFloorNormY;
                foreach (var p in spec.Platforms)
                {
                    if (!p.OneWay && p.MaxX >= 0.95f)
                    {
                        rightFloorY = p.TopY;
                        break;
                    }
                }
                if (rightFloorY - CorridorFloorNormY > 0.08f)
                {
                    float midNormY = (rightFloorY + CorridorFloorNormY) * 0.5f;
                    AddVisiblePlatform(
                        zoneGroup.transform,
                        zoneMinX,
                        zoneCenterY,
                        new PlatformSpec("Step_ToRightCorridor", 0.89f, 0.99f, midNormY, 0.70f, oneWay: true, useWideSprite: false),
                        smallSprite
                    );
                }
            }
        }

        private static void PlaceCorridor(Transform bgRoot, Transform arenaRoot, string corridorName, Sprite corridorSprite, float corrMinX, Sprite wideSprite)
        {
            float corrCenterX = corrMinX + ZoneHalfWidth;
            CreateBackgroundPanel(bgRoot, corridorName + "_BG", corridorSprite, corrCenterX, 0f);

            GameObject corrGroup = new GameObject(corridorName);
            corrGroup.transform.SetParent(arenaRoot, false);
            AddVisiblePlatform(
                corrGroup.transform,
                corrMinX,
                0f,
                new PlatformSpec("Floor_Corridor", 0.00f, 1.00f, CorridorFloorNormY, 1.10f, oneWay: false, useWideSprite: true),
                wideSprite
            );
        }

        private static void AddWorldPlatform(
            Transform parent,
            string name,
            float minX,
            float maxX,
            float topY,
            float thickness,
            bool oneWay,
            Sprite sprite)
        {
            float width = Mathf.Max(0.5f, maxX - minX);

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3((minX + maxX) * 0.5f, topY - (thickness * 0.5f), 0f);
            go.transform.localRotation = Quaternion.identity;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 1;
            sr.color = Color.white;

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = false;
            col.usedByEffector = oneWay;

            if (sprite != null && sprite.bounds.size.x > 0f && sprite.bounds.size.y > 0f)
            {
                sr.sprite = sprite;
                go.transform.localScale = new Vector3(
                    width / sprite.bounds.size.x,
                    thickness / sprite.bounds.size.y,
                    1f
                );
                col.size = sprite.bounds.size;
                col.offset = sprite.bounds.center;
            }
            else if (ShowPlatformColors && cachedPlatformOverlaySprite != null && cachedPlatformOverlaySprite.bounds.size.x > 0f && cachedPlatformOverlaySprite.bounds.size.y > 0f)
            {
                bool isMainFloor = name.IndexOf("Floor", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                                   name.IndexOf("PitBottom", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                                   name.IndexOf("GrateBottom", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                                   name.IndexOf("LeftBridge", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                                   name.IndexOf("RightCliff", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                                   name.IndexOf("Kanan_LeftStep", System.StringComparison.OrdinalIgnoreCase) >= 0;
                sr.sprite = cachedPlatformOverlaySprite;
                sr.sortingOrder = 3;
                sr.color = oneWay
                    ? new Color(0.16f, 0.94f, 1f, 0.46f)
                    : (isMainFloor ? new Color(0.24f, 1f, 0.52f, 0.34f) : new Color(1f, 0.57f, 0.12f, 0.50f));
                go.transform.localScale = new Vector3(
                    width / cachedPlatformOverlaySprite.bounds.size.x,
                    thickness / cachedPlatformOverlaySprite.bounds.size.y,
                    1f
                );
                col.size = cachedPlatformOverlaySprite.bounds.size;
                col.offset = cachedPlatformOverlaySprite.bounds.center;
            }
            else
            {
                go.transform.localScale = Vector3.one;
                col.size = new Vector2(width, thickness);
                col.offset = Vector2.zero;
            }

            if (oneWay)
            {
                var eff = go.AddComponent<PlatformEffector2D>();
                eff.useOneWay = true;
                eff.surfaceArc = 170f;
                eff.useColliderMask = false;
                EditorUtility.SetDirty(eff);
            }

            EditorUtility.SetDirty(go);
        }

        private static void AddCustomWidthPlatform(
            Transform parent,
            string name,
            float panelMinX,
            float panelWidth,
            float normMinX,
            float normMaxX,
            float normTopY,
            float thickness,
            bool oneWay,
            Sprite sprite,
            float zoneCenterY = 0f)
        {
            float minX = panelMinX + (normMinX * panelWidth);
            float maxX = panelMinX + (normMaxX * panelWidth);
            float topY = ZoneMapY(normTopY, zoneCenterY);
            float width = Mathf.Max(0.5f, maxX - minX);

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3((minX + maxX) * 0.5f, topY - (thickness * 0.5f), 0f);
            go.transform.localRotation = Quaternion.identity;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 1;
            sr.color = Color.white;

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = false;
            col.usedByEffector = oneWay;

            if (sprite != null && sprite.bounds.size.x > 0f && sprite.bounds.size.y > 0f)
            {
                sr.sprite = sprite;
                go.transform.localScale = new Vector3(
                    width / sprite.bounds.size.x,
                    thickness / sprite.bounds.size.y,
                    1f
                );
                col.size = sprite.bounds.size;
                col.offset = sprite.bounds.center;
            }
            else if (ShowPlatformColors && cachedPlatformOverlaySprite != null && cachedPlatformOverlaySprite.bounds.size.x > 0f && cachedPlatformOverlaySprite.bounds.size.y > 0f)
            {
                bool isMainFloor = name.IndexOf("Floor", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                                   name.IndexOf("PitBottom", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                                   name.IndexOf("GrateBottom", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                                   name.IndexOf("LeftBridge", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                                   name.IndexOf("RightCliff", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                                   name.IndexOf("Kanan_LeftStep", System.StringComparison.OrdinalIgnoreCase) >= 0;
                sr.sprite = cachedPlatformOverlaySprite;
                sr.sortingOrder = 3;
                sr.color = oneWay
                    ? new Color(0.16f, 0.94f, 1f, 0.46f)
                    : (isMainFloor ? new Color(0.24f, 1f, 0.52f, 0.34f) : new Color(1f, 0.57f, 0.12f, 0.50f));
                go.transform.localScale = new Vector3(
                    width / cachedPlatformOverlaySprite.bounds.size.x,
                    thickness / cachedPlatformOverlaySprite.bounds.size.y,
                    1f
                );
                col.size = cachedPlatformOverlaySprite.bounds.size;
                col.offset = cachedPlatformOverlaySprite.bounds.center;
            }
            else
            {
                go.transform.localScale = Vector3.one;
                col.size = new Vector2(width, thickness);
                col.offset = Vector2.zero;
            }

            if (oneWay)
            {
                var eff = go.AddComponent<PlatformEffector2D>();
                eff.useOneWay = true;
                eff.surfaceArc = 170f;
                eff.useColliderMask = false;
                EditorUtility.SetDirty(eff);
            }

            EditorUtility.SetDirty(go);
        }

        private static void CreateBackgroundPanel(Transform parent, string name, Sprite sprite, float centerX, float centerY = 0f)
        {
            GameObject bgPanel = new GameObject(name);
            bgPanel.transform.SetParent(parent, false);
            bgPanel.transform.localPosition = new Vector3(centerX, centerY, 0f);
            bgPanel.transform.localRotation = Quaternion.identity;
            bgPanel.transform.localScale = new Vector3(ZoneScale, ZoneScale, 1f);

            var sr = bgPanel.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = -100;
            sr.color = Color.white;
            EditorUtility.SetDirty(bgPanel);
        }

        private static float ZoneMapY(float normYFromTop, float zoneCenterY = 0f) => (zoneCenterY + ZoneHalfHeight) - (normYFromTop * ZoneHeight);

        private static void AddVisiblePlatform(Transform parent, float zoneMinX, float zoneCenterY, PlatformSpec plat, Sprite sprite)
        {
            float minX = zoneMinX + (plat.MinX * ZoneWidth);
            float maxX = zoneMinX + (plat.MaxX * ZoneWidth);
            float topY = ZoneMapY(plat.TopY, zoneCenterY);
            float width = Mathf.Max(0.5f, maxX - minX);

            GameObject go = new GameObject(plat.Name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3((minX + maxX) * 0.5f, topY - (plat.Thickness * 0.5f), 0f);
            go.transform.localRotation = Quaternion.identity;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 1;
            sr.color = Color.white;

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = false;
            col.usedByEffector = plat.OneWay;

            if (sprite != null && sprite.bounds.size.x > 0f && sprite.bounds.size.y > 0f)
            {
                sr.sprite = sprite;
                go.transform.localScale = new Vector3(
                    width / sprite.bounds.size.x,
                    plat.Thickness / sprite.bounds.size.y,
                    1f
                );
                col.size = sprite.bounds.size;
                col.offset = sprite.bounds.center;
            }
            else
            {
                go.transform.localScale = Vector3.one;
                col.size = new Vector2(width, plat.Thickness);
                col.offset = Vector2.zero;
            }

            if (plat.OneWay)
            {
                var eff = go.AddComponent<PlatformEffector2D>();
                eff.useOneWay = true;
                eff.surfaceArc = 170f;
                eff.useColliderMask = false;
                EditorUtility.SetDirty(eff);
            }

            EditorUtility.SetDirty(go);
        }

        private static void EnsurePlatform(Transform parent, string name, Sprite sprite, Vector3 localPosition, Vector3 localScale, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = localScale;

            var sr = go.AddComponent<SpriteRenderer>();
            if (sprite != null) sr.sprite = sprite;
            sr.sortingOrder = 1;
            sr.color = color;

            var col = go.AddComponent<BoxCollider2D>();
            if (sprite != null)
            {
                col.size = sprite.bounds.size;
                col.offset = sprite.bounds.center;
            }
            col.isTrigger = false;

            EditorUtility.SetDirty(go);
        }

        private static void RegisterScenesInBuildSettings(string[] scenePaths)
        {
            var list = new List<EditorBuildSettingsScene>();
            foreach (string path in scenePaths)
            {
                if (File.Exists(path))
                {
                    list.Add(new EditorBuildSettingsScene(path, true));
                }
            }
            EditorBuildSettings.scenes = list.ToArray();
        }

        private static void AddCorruptedSpikes(
            Transform parent,
            string name,
            float minX,
            float maxX,
            float floorTopY,
            float height,
            Vector3 safeRespawnPos,
            Sprite spikeSprite)
        {
            float width = Mathf.Max(1.2f, maxX - minX);
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3((minX + maxX) * 0.5f, floorTopY + (height * 0.5f) - 0.06f, 0f);

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            // Forgiving inner hitbox so Pogo Slash catches above before Bit's feet touch the crystal base
            col.size = new Vector2(width * 0.92f, height * 0.68f);
            col.offset = new Vector2(0f, -height * 0.12f);

            if (spikeSprite != null && spikeSprite.bounds.size.x > 0f && spikeSprite.bounds.size.y > 0f)
            {
                // Tile crisp crystal clusters horizontally to preserve natural ~2:1 aspect ratio without stretching
                float naturalClusterW = height * (spikeSprite.bounds.size.x / spikeSprite.bounds.size.y);
                int count = Mathf.Max(1, Mathf.RoundToInt(width / Mathf.Max(0.8f, naturalClusterW)));
                float segW = width / count;

                for (int i = 0; i < count; i++)
                {
                    float offsetX = (-width * 0.5f) + ((i + 0.5f) * segW);
                    GameObject seg = new GameObject($"Cluster_{i + 1}");
                    seg.transform.SetParent(go.transform, false);
                    seg.transform.localPosition = new Vector3(offsetX, 0f, 0f);
                    seg.transform.localScale = new Vector3(
                        segW / spikeSprite.bounds.size.x,
                        height / spikeSprite.bounds.size.y,
                        1f
                    );
                    var sr = seg.AddComponent<SpriteRenderer>();
                    sr.sprite = spikeSprite;
                    sr.sortingOrder = 4;
                    sr.color = Color.white;
                    sr.flipX = (i % 2 == 1);
                }
            }

            var hazard = go.AddComponent<CorruptedSpikeHazard>();
            hazard.Configure(safeRespawnPos, shouldRespawn: true, hazardDamage: 1);
            EditorUtility.SetDirty(go);
        }

        private static void AddRecessedCrystalHazard(
            Transform parent,
            string name,
            float minX,
            float maxX,
            float floorTopY,
            Vector3 leftSafeRespawnPos,
            Vector3 rightSafeRespawnPos)
        {
            float width = Mathf.Max(1.0f, maxX - minX);
            const float hitboxHeight = 0.48f;

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            // Flush inside the baked recessed crystal pit (extends slightly above floor lip so Pogo Slash connects cleanly)
            go.transform.localPosition = new Vector3((minX + maxX) * 0.5f, floorTopY + (hitboxHeight * 0.48f), 0f);

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(width * 0.92f, hitboxHeight);
            col.offset = Vector2.zero;

            var hazard = go.AddComponent<CorruptedSpikeHazard>();
            hazard.ConfigureSideAware(leftSafeRespawnPos, rightSafeRespawnPos, hazardDamage: 1);
            EditorUtility.SetDirty(go);
        }

        private static void AddExactBoundsCrystalHazard(
            Transform parent,
            string name,
            float minX,
            float maxX,
            float topY,
            float bottomY,
            Vector3 leftSafeRespawnPos,
            Vector3 rightSafeRespawnPos)
        {
            float width = Mathf.Max(0.35f, maxX - minX);
            float height = Mathf.Max(0.25f, topY - bottomY);

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3((minX + maxX) * 0.5f, (topY + bottomY) * 0.5f, 0f);

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(width, height);
            col.offset = Vector2.zero;

            var hazard = go.AddComponent<CorruptedSpikeHazard>();
            hazard.ConfigureSideAware(leftSafeRespawnPos, rightSafeRespawnPos, hazardDamage: 1);
            EditorUtility.SetDirty(go);
        }

        private static void AddTimedLaser(
            Transform parent,
            string name,
            float centerX,
            float bottomY,
            float topY,
            float beamWidth,
            float offSec,
            float warnSec,
            float onSec,
            float phaseOffset,
            Sprite beamSprite,
            Sprite emitterSprite)
        {
            float height = Mathf.Max(1.4f, topY - bottomY);
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(centerX, (bottomY + topY) * 0.5f, 0f);

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(beamWidth * 0.36f, height * 0.90f);

            // Child 1: Animated Dual-Core Plasma Beam
            GameObject beamGo = new GameObject("Beam");
            beamGo.transform.SetParent(go.transform, false);
            beamGo.transform.localPosition = Vector3.zero;
            var beamSr = beamGo.AddComponent<SpriteRenderer>();
            beamSr.sortingOrder = 5;
            beamSr.color = Color.white;
            if (beamSprite != null && beamSprite.bounds.size.x > 0f && beamSprite.bounds.size.y > 0f)
            {
                beamSr.sprite = beamSprite;
                beamGo.transform.localScale = new Vector3(beamWidth / beamSprite.bounds.size.x, (height * 0.94f) / beamSprite.bounds.size.y, 1f);
            }

            // Child 2 & 3: Fixed Gothic Stone Emitter Pylons mounted flush at bottom floor & top arch/ceiling
            var emitters = new List<SpriteRenderer>();
            if (emitterSprite != null && emitterSprite.bounds.size.x > 0f && emitterSprite.bounds.size.y > 0f)
            {
                float capSize = Mathf.Clamp(beamWidth * 0.92f, 0.95f, 1.35f);
                Vector3 capScale = new Vector3(capSize / emitterSprite.bounds.size.x, capSize / emitterSprite.bounds.size.y, 1f);

                GameObject botCap = new GameObject("BottomEmitter");
                botCap.transform.SetParent(go.transform, false);
                botCap.transform.localPosition = new Vector3(0f, (-height * 0.5f) + (capSize * 0.46f), 0f);
                botCap.transform.localScale = capScale;
                var botSr = botCap.AddComponent<SpriteRenderer>();
                botSr.sprite = emitterSprite;
                botSr.sortingOrder = 6;
                emitters.Add(botSr);

                GameObject topCap = new GameObject("TopEmitter");
                topCap.transform.SetParent(go.transform, false);
                topCap.transform.localPosition = new Vector3(0f, (height * 0.5f) - (capSize * 0.46f), 0f);
                topCap.transform.localScale = capScale;
                var topSr = topCap.AddComponent<SpriteRenderer>();
                topSr.sprite = emitterSprite;
                topSr.flipY = true;
                topSr.sortingOrder = 6;
                emitters.Add(topSr);
            }

            var laser = go.AddComponent<TimedLaserHazard>();
            laser.Configure(offSec, warnSec, onSec, phaseOffset, horizontalFloor: false, customActiveColor: Color.white, customBeamTransform: beamGo.transform, customBeamRenderer: beamSr, customEmitters: emitters.ToArray());
            EditorUtility.SetDirty(go);
        }

        private static void AddElectricFloorSurge(
            Transform parent,
            string name,
            float minX,
            float maxX,
            float floorTopY,
            float surgeHeight,
            float offSec,
            float warnSec,
            float onSec,
            float phaseOffset,
            Sprite surgeSprite,
            Sprite emitterSprite)
        {
            float width = Mathf.Max(1.6f, maxX - minX);
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3((minX + maxX) * 0.5f, floorTopY + (surgeHeight * 0.42f), 0f);

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(width * 0.88f, surgeHeight * 0.52f);

            // Child 1: Animated Horizontal Electric Cyan Plasma Beam
            GameObject beamGo = new GameObject("Beam");
            beamGo.transform.SetParent(go.transform, false);
            beamGo.transform.localPosition = Vector3.zero;
            var beamSr = beamGo.AddComponent<SpriteRenderer>();
            beamSr.sortingOrder = 5;
            beamSr.color = Color.white;
            if (surgeSprite != null && surgeSprite.bounds.size.x > 0f && surgeSprite.bounds.size.y > 0f)
            {
                beamSr.sprite = surgeSprite;
                beamGo.transform.localScale = new Vector3((width * 0.92f) / surgeSprite.bounds.size.x, surgeHeight / surgeSprite.bounds.size.y, 1f);
            }

            // Child 2 & 3: Fixed Horizontal Emitter Caps on Left & Right ends of the surge!
            var emitters = new List<SpriteRenderer>();
            if (emitterSprite != null && emitterSprite.bounds.size.x > 0f && emitterSprite.bounds.size.y > 0f)
            {
                float capSize = Mathf.Clamp(surgeHeight * 0.85f, 0.78f, 1.05f);
                Vector3 capScale = new Vector3(capSize / emitterSprite.bounds.size.x, capSize / emitterSprite.bounds.size.y, 1f);

                GameObject leftCap = new GameObject("LeftEmitter");
                leftCap.transform.SetParent(go.transform, false);
                leftCap.transform.localPosition = new Vector3((-width * 0.5f) + (capSize * 0.35f), 0f, 0f);
                leftCap.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);
                leftCap.transform.localScale = capScale;
                var leftSr = leftCap.AddComponent<SpriteRenderer>();
                leftSr.sprite = emitterSprite;
                leftSr.sortingOrder = 6;
                emitters.Add(leftSr);

                GameObject rightCap = new GameObject("RightEmitter");
                rightCap.transform.SetParent(go.transform, false);
                rightCap.transform.localPosition = new Vector3((width * 0.5f) - (capSize * 0.35f), 0f, 0f);
                rightCap.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                rightCap.transform.localScale = capScale;
                var rightSr = rightCap.AddComponent<SpriteRenderer>();
                rightSr.sprite = emitterSprite;
                rightSr.sortingOrder = 6;
                emitters.Add(rightSr);
            }

            var laser = go.AddComponent<TimedLaserHazard>();
            laser.Configure(offSec, warnSec, onSec, phaseOffset, horizontalFloor: true, customActiveColor: Color.white, customBeamTransform: beamGo.transform, customBeamRenderer: beamSr, customEmitters: emitters.ToArray());
            EditorUtility.SetDirty(go);
        }

        private static void AddRecessedElectricGrate(
            Transform parent,
            string name,
            float minX,
            float maxX,
            float floorTopY,
            float offSec,
            float warnSec,
            float onSec,
            float phaseOffset,
            Sprite electricArcSprite)
        {
            float width = Mathf.Max(1.2f, maxX - minX);
            const float arcHeight = 0.56f;

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3((minX + maxX) * 0.5f, floorTopY + 0.14f, 0f);

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(width * 0.90f, 0.46f);
            col.offset = new Vector2(0f, 0.10f);

            // Subtle electric surge arc flush inside the pre-drawn recessed floor trough (invisible when Idle!)
            GameObject beamGo = new GameObject("Beam");
            beamGo.transform.SetParent(go.transform, false);
            beamGo.transform.localPosition = Vector3.zero;
            var beamSr = beamGo.AddComponent<SpriteRenderer>();
            beamSr.sortingOrder = 4;
            beamSr.color = new Color(0.45f, 0.96f, 1f, 0f);
            if (electricArcSprite != null && electricArcSprite.bounds.size.x > 0f && electricArcSprite.bounds.size.y > 0f)
            {
                beamSr.sprite = electricArcSprite;
                beamGo.transform.localScale = new Vector3((width * 0.96f) / electricArcSprite.bounds.size.x, arcHeight / electricArcSprite.bounds.size.y, 1f);
            }

            var laser = go.AddComponent<TimedLaserHazard>();
            laser.Configure(
                offSec,
                warnSec,
                onSec,
                phaseOffset,
                horizontalFloor: true,
                customActiveColor: new Color(0.85f, 0.98f, 1f, 0.95f),
                customBeamTransform: beamGo.transform,
                customBeamRenderer: beamSr,
                customEmitters: null,
                customIdleColor: new Color(0.35f, 0.92f, 1f, 0f)
            );
            EditorUtility.SetDirty(go);
        }

        private static void AddContinuousElectricFloor(
            Transform parent,
            string name,
            float minX,
            float maxX,
            float hitboxTopY,
            float hitboxBottomY,
            float visualCenterY,
            float arcHeight,
            int segmentCount,
            Sprite[] arcFrames)
        {
            float width = Mathf.Max(1.0f, maxX - minX);
            float height = Mathf.Max(0.25f, hitboxTopY - hitboxBottomY);
            float centerX = (minX + maxX) * 0.5f;
            float centerY = (hitboxTopY + hitboxBottomY) * 0.5f;

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(centerX, centerY, 0f);

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(width, height);
            col.offset = Vector2.zero;

            // Tile crisp multi-frame animated lightning sprites flush inside the exact recessed steel floor grate
            var segRenderers = CreateAnimatedArcSegments(
                go.transform,
                width,
                localY: visualCenterY - centerY,
                arcHeight: arcHeight,
                segmentCount: segmentCount,
                arcFrames: arcFrames,
                sortingOrder: 5
            );

            if (arcFrames != null && arcFrames.Length > 0 && segRenderers.Length > 0)
            {
                var anim = go.AddComponent<ElectricArcAnimator>();
                anim.Configure(arcFrames, segRenderers, fps: 15f, customTint: Color.white, enableFlips: true);
            }

            var laser = go.AddComponent<TimedLaserHazard>();
            laser.Configure(
                0.5f,
                0.5f,
                1.0f,
                0f,
                horizontalFloor: true,
                customActiveColor: Color.white,
                customBeamTransform: null,
                customBeamRenderer: null,
                customEmitters: null,
                customIdleColor: new Color(1f, 1f, 1f, 0f),
                continuousAlwaysActive: true
            );
            EditorUtility.SetDirty(go);
        }

        private static void AddDecorativeAnimatedArcs(
            Transform parent,
            string name,
            float minX,
            float maxX,
            float worldY,
            float arcHeight,
            int segmentCount,
            Sprite[] arcFrames,
            float fps,
            Color tint)
        {
            if (arcFrames == null || arcFrames.Length == 0) return;
            float width = Mathf.Max(1.0f, maxX - minX);

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3((minX + maxX) * 0.5f, worldY, 0f);

            var segRenderers = CreateAnimatedArcSegments(
                go.transform,
                width,
                localY: 0f,
                arcHeight: arcHeight,
                segmentCount: segmentCount,
                arcFrames: arcFrames,
                sortingOrder: 5
            );

            var anim = go.AddComponent<ElectricArcAnimator>();
            anim.Configure(arcFrames, segRenderers, fps: fps, customTint: tint, enableFlips: true);
            EditorUtility.SetDirty(go);
        }

        private static SpriteRenderer[] CreateAnimatedArcSegments(
            Transform parent,
            float totalWidth,
            float localY,
            float arcHeight,
            int segmentCount,
            Sprite[] arcFrames,
            int sortingOrder)
        {
            if (arcFrames == null || arcFrames.Length == 0 || arcFrames[0] == null)
            {
                return new SpriteRenderer[0];
            }

            int count = Mathf.Max(1, segmentCount);
            Sprite refSprite = arcFrames[0];
            float overlap = (count > 1) ? 0.24f : 0f;
            float segW = (totalWidth + overlap * (count - 1)) / count;
            float step = (count > 1) ? (totalWidth - segW) / (count - 1) : 0f;
            float startX = (count > 1) ? (-totalWidth * 0.5f) + (segW * 0.5f) : 0f;

            var list = new SpriteRenderer[count];
            for (int i = 0; i < count; i++)
            {
                GameObject segGo = new GameObject($"ArcSegment_{i + 1}");
                segGo.transform.SetParent(parent, false);
                segGo.transform.localPosition = new Vector3(startX + (i * step), localY, 0f);
                segGo.transform.localRotation = Quaternion.identity;
                if (refSprite.bounds.size.x > 0f && refSprite.bounds.size.y > 0f)
                {
                    segGo.transform.localScale = new Vector3(
                        segW / refSprite.bounds.size.x,
                        arcHeight / refSprite.bounds.size.y,
                        1f
                    );
                }

                var sr = segGo.AddComponent<SpriteRenderer>();
                sr.sprite = arcFrames[(i * 2) % arcFrames.Length];
                sr.sortingOrder = sortingOrder;
                sr.color = Color.white;
                list[i] = sr;
            }
            return list;
        }

        private static void AddCrumblingPlatform(
            Transform parent,
            string name,
            float centerX,
            float topY,
            float width,
            float visualHeight,
            float delaySec,
            float respawnSec,
            Sprite platSprite)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(centerX, topY - (visualHeight * 0.5f), 0f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 2;
            sr.color = Color.white;

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = false;
            col.usedByEffector = true;

            if (platSprite != null && platSprite.bounds.size.x > 0f && platSprite.bounds.size.y > 0f)
            {
                sr.sprite = platSprite;
                go.transform.localScale = new Vector3(width / platSprite.bounds.size.x, visualHeight / platSprite.bounds.size.y, 1f);
                // Align collider tightly to the top walkable stone deck (leaving hanging rubble purely decorative)
                col.size = new Vector2(platSprite.bounds.size.x * 0.96f, platSprite.bounds.size.y * 0.42f);
                col.offset = new Vector2(0f, platSprite.bounds.size.y * 0.28f);
            }
            else
            {
                col.size = new Vector2(width, visualHeight * 0.5f);
            }

            var eff = go.AddComponent<PlatformEffector2D>();
            eff.useOneWay = true;
            eff.surfaceArc = 170f;
            eff.useColliderMask = false;

            var crumble = go.AddComponent<CrumblingPlatform>();
            crumble.Configure(delaySec, respawnSec);
            EditorUtility.SetDirty(go);
        }

        private static void AddCheckpointTerminal(
            Transform parent,
            string name,
            Vector3 floorPos,
            string label,
            Sprite holoCrestSprite,
            Sprite standaloneConsoleSprite)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(floorPos.x, floorPos.y + 1.15f, 0f);

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(2.4f, 2.5f);

            float holoLocalY = 0.95f;

            // Optional standalone royal-indigo console pedestal (for Lantai 2 & 3 where no background monitor is drawn)
            if (standaloneConsoleSprite != null && standaloneConsoleSprite.bounds.size.x > 0f && standaloneConsoleSprite.bounds.size.y > 0f)
            {
                float consoleH = 1.65f;
                float consoleW = consoleH * (standaloneConsoleSprite.bounds.size.x / standaloneConsoleSprite.bounds.size.y);
                GameObject consoleGo = new GameObject("ConsolePedestal");
                consoleGo.transform.SetParent(go.transform, false);
                consoleGo.transform.localPosition = new Vector3(0f, -1.15f + (consoleH * 0.5f), 0f);
                consoleGo.transform.localScale = new Vector3(
                    consoleW / standaloneConsoleSprite.bounds.size.x,
                    consoleH / standaloneConsoleSprite.bounds.size.y,
                    1f
                );
                var cSr = consoleGo.AddComponent<SpriteRenderer>();
                cSr.sprite = standaloneConsoleSprite;
                cSr.sortingOrder = 2;
                cSr.color = Color.white;
                holoLocalY = -1.15f + consoleH + 0.72f;
            }

            // Floating Minimal Cyan Holo-Crest Projection above the monitor
            GameObject holoGo = new GameObject("HoloCrest");
            holoGo.transform.SetParent(go.transform, false);
            holoGo.transform.localPosition = new Vector3(0f, holoLocalY, 0f);
            var holoSr = holoGo.AddComponent<SpriteRenderer>();
            holoSr.sortingOrder = 4;
            holoSr.color = new Color(0.90f, 0.98f, 1f, 0.90f);
            if (holoCrestSprite != null && holoCrestSprite.bounds.size.x > 0f && holoCrestSprite.bounds.size.y > 0f)
            {
                holoSr.sprite = holoCrestSprite;
                const float crestSize = 1.85f;
                holoGo.transform.localScale = new Vector3(crestSize / holoCrestSprite.bounds.size.x, crestSize / holoCrestSprite.bounds.size.y, 1f);
            }

            var cp = go.AddComponent<CheckpointTerminal>();
            cp.Configure(label, new Vector3(0f, -1.0f, 0f), holoGo.transform, holoSr);
            EditorUtility.SetDirty(go);
        }

        private static ObstacleSpritePack EnsureObstacleSprites()
        {
            if (!Directory.Exists(ObstaclesArtFolder))
            {
                Directory.CreateDirectory(ObstaclesArtFolder);
            }

            var arcFrameList = new List<Sprite>();
            for (int i = 0; i < 6; i++)
            {
                Sprite f = LoadObstacleArtSprite($"{ElectricArcVfxFolder}/ElectricArc_{i}.png");
                if (f != null) arcFrameList.Add(f);
            }

            return new ObstacleSpritePack
            {
                Spikes = LoadObstacleArtSprite(ObstaclesArtFolder + "/CorruptedSpikes.png"),
                EmitterPylon = LoadObstacleArtSprite(ObstaclesArtFolder + "/LaserEmitterPylon.png"),
                VerticalLaser = LoadObstacleArtSprite(ObstaclesArtFolder + "/NeonLaserBeam.png"),
                ElectricFloor = LoadObstacleArtSprite(ObstaclesArtFolder + "/ElectricSurgeBeam.png"),
                CrumblingPlatform = LoadObstacleArtSprite(ObstaclesArtFolder + "/CrumblingPlat.png"),
                TerminalBeacon = LoadObstacleArtSprite(ObstaclesArtFolder + "/TerminalBeacon.png"),
                CheckpointConsole = LoadObstacleArtSprite(ObstaclesArtFolder + "/CheckpointConsole.png"),
                ElectricArcFrames = arcFrameList.ToArray()
            };
        }

        private static Sprite LoadObstacleArtSprite(string path)
        {
            if (!File.Exists(path))
            {
                Debug.LogWarning($"[Kernel Knight] Sprite obstacle tidak ditemukan: {path}");
                return null;
            }

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                bool needsReimport =
                    importer.textureType != TextureImporterType.Sprite ||
                    importer.spriteImportMode != SpriteImportMode.Single ||
                    !Mathf.Approximately(importer.spritePixelsToUnits, 100f) ||
                    !importer.alphaIsTransparency ||
                    importer.mipmapEnabled ||
                    importer.filterMode != FilterMode.Bilinear ||
                    importer.wrapMode != TextureWrapMode.Clamp ||
                    importer.maxTextureSize < 1024;

                if (needsReimport)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spritePixelsToUnits = 100f;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = false;
                    importer.filterMode = FilterMode.Bilinear;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.maxTextureSize = 1024;
                    importer.textureCompression = TextureImporterCompression.CompressedHQ;
                    importer.SaveAndReimport();
                }
            }

            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                sprite = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
            }
            return sprite;
        }

        private static Sprite CreateSoftShadowStripSprite()
        {
            const string shadowPath = Floor1ArtFolder + "/SeamShadowStrip.png";
            if (!File.Exists(shadowPath))
            {
                const int w = 64;
                const int h = 4;
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                for (int x = 0; x < w; x++)
                {
                    float u = Mathf.Abs((x / (float)(w - 1)) * 2f - 1f); // 0 at center, 1 at edges
                    float alpha = Mathf.Pow(Mathf.Clamp01(1f - u), 1.7f);
                    Color c = new Color(1f, 1f, 1f, alpha);
                    for (int y = 0; y < h; y++)
                    {
                        tex.SetPixel(x, y, c);
                    }
                }
                tex.Apply();
                File.WriteAllBytes(shadowPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(shadowPath, ImportAssetOptions.ForceSynchronousImport);
            }

            var importer = AssetImporter.GetAtPath(shadowPath) as TextureImporter;
            if (importer != null)
            {
                bool needsReimport =
                    importer.textureType != TextureImporterType.Sprite ||
                    importer.spriteImportMode != SpriteImportMode.Single ||
                    !Mathf.Approximately(importer.spritePixelsToUnits, 64f) ||
                    !importer.alphaIsTransparency ||
                    importer.wrapMode != TextureWrapMode.Clamp;

                if (needsReimport)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spritePixelsToUnits = 64f;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = false;
                    importer.filterMode = FilterMode.Bilinear;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.SaveAndReimport();
                }
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(shadowPath);
        }

        private static Sprite ImportAndLoadBackgroundSprite(string assetPath, bool alphaIsTransparency = false)
        {
            if (!File.Exists(assetPath))
            {
                Debug.LogError($"[Kernel Knight] File background tidak ditemukan di: {assetPath}");
                return null;
            }

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);

            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError($"[Kernel Knight] Gagal membaca TextureImporter untuk: {assetPath}");
                return null;
            }

            bool needsReimport =
                importer.textureType != TextureImporterType.Sprite ||
                importer.spriteImportMode != SpriteImportMode.Single ||
                !Mathf.Approximately(importer.spritePixelsToUnits, 100f) ||
                importer.mipmapEnabled ||
                importer.filterMode != FilterMode.Bilinear ||
                importer.wrapMode != TextureWrapMode.Clamp ||
                importer.alphaIsTransparency != alphaIsTransparency ||
                importer.maxTextureSize < 2048 ||
                importer.textureCompression != TextureImporterCompression.CompressedHQ;

            if (needsReimport)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsToUnits = 100f;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.alphaIsTransparency = alphaIsTransparency;
                importer.maxTextureSize = 2048;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }

            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (sprite == null)
            {
                sprite = AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>().FirstOrDefault();
            }
            return sprite;
        }

        private static void SetupCameraFollow(
            Vector2 minBounds,
            Vector2 maxBounds,
            float orthoSize,
            bool hasLowerChamber = false,
            float lowerMinX = 0f,
            float lowerMaxX = 0f,
            float lowerMinY = 0f,
            float chasmDropMinX = 102.0f,
            float chasmDropMaxX = 109.5f)
        {
            Camera cam = Camera.main;
            if (cam == null) cam = Object.FindAnyObjectByType<Camera>();
            if (cam == null) return;

            cam.orthographic = true;
            cam.orthographicSize = orthoSize;

            var follow = GetOrAddComponent<CameraFollow2D>(cam.gameObject);
            GameObject bit = FindPlayerObject();

            follow.Configure(bit != null ? bit.transform : null, minBounds, maxBounds, enableBounds: true);
            if (hasLowerChamber)
            {
                follow.ConfigureLowerChamber(lowerMinX, lowerMaxX, lowerMinY, chasmDropMinX, chasmDropMaxX);
            }
            follow.SnapToTarget();

            EditorUtility.SetDirty(cam);
            EditorUtility.SetDirty(follow);
            EditorUtility.SetDirty(cam.gameObject);
        }

        private static void SetupSteppedCameraFollow(
            Vector2 minBounds,
            Vector2 maxBounds,
            float orthoSize,
            float leftRoomMaxX,
            float leftRoomMaxY,
            float midBossMaxX,
            float rightCorridorMinY)
        {
            Camera cam = Camera.main;
            if (cam == null) cam = Object.FindAnyObjectByType<Camera>();
            if (cam == null) return;

            cam.orthographic = true;
            cam.orthographicSize = orthoSize;

            var follow = GetOrAddComponent<CameraFollow2D>(cam.gameObject);
            GameObject bit = FindPlayerObject();

            follow.Configure(bit != null ? bit.transform : null, minBounds, maxBounds, enableBounds: true);
            follow.ConfigureSteppedProfile(leftRoomMaxX, leftRoomMaxY, midBossMaxX, rightCorridorMinY);
            follow.SnapToTarget();

            EditorUtility.SetDirty(cam);
            EditorUtility.SetDirty(follow);
            EditorUtility.SetDirty(cam.gameObject);
        }

        private static GameObject FindPlayerObject()
        {
            GameObject bit = GameObject.Find("Bit");
            if (bit == null) bit = GameObject.FindWithTag("Player");
            return bit;
        }

        private static T GetOrAddComponent<T>(GameObject go) where T : Component
        {
            T comp = go.GetComponent<T>();
            if (comp == null) comp = go.AddComponent<T>();
            return comp;
        }

        private static Transform GetOrCreateChild(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child != null) return child;

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static void DestroyIfExists(string name)
        {
            GameObject go = GameObject.Find(name);
            while (go != null)
            {
                Object.DestroyImmediate(go);
                go = GameObject.Find(name);
            }
        }

        private static void DestroyRootObjectsStartingWith(string prefix)
        {
            var activeScene = EditorSceneManager.GetActiveScene();
            if (!activeScene.IsValid()) return;

            GameObject[] roots = activeScene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] != null && roots[i].name.StartsWith(prefix))
                {
                    Object.DestroyImmediate(roots[i]);
                }
            }
        }

        private static void EnsureInvisibleCollider(Transform parent, string name, Vector3 localPosition, Vector2 size)
        {
            Transform existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            var col = GetOrAddComponent<BoxCollider2D>(go);
            col.size = size;
            col.offset = Vector2.zero;
            col.isTrigger = false;

            EditorUtility.SetDirty(go);
        }

        private static void EnsureTransitionTrigger(Transform parent, string name, Vector3 localPosition, Vector2 size, string targetSceneName, string targetSpawnId)
        {
            Transform existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            var col = GetOrAddComponent<BoxCollider2D>(go);
            col.size = size;
            col.offset = Vector2.zero;
            col.isTrigger = true;

            var trigger = GetOrAddComponent<RoomTransitionTrigger>(go);
            trigger.Configure(targetSceneName, targetSpawnId);

            EditorUtility.SetDirty(go);
        }

        private static void AddWorldCollectible(
            Transform parent,
            string uniqueId,
            Vector3 worldPos,
            WorldCollectibleKind kind,
            string itemKey,
            string displayName,
            string subtitle,
            int dataAmount = 0)
        {
            GameObject go = new GameObject(uniqueId);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = worldPos;
            go.transform.localRotation = Quaternion.identity;

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.15f, 1.15f);

            var collectible = go.AddComponent<WorldCollectible>();
            collectible.Configure(uniqueId, kind, itemKey, displayName, subtitle, dataAmount);
            EditorUtility.SetDirty(go);
        }

        private static void EnsureSpawnPoint(Transform parent, string name, Vector3 localPosition, int facingDirection, float launchVelocityY = 0f)
        {
            Transform existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            var sp = GetOrAddComponent<RoomSpawnPoint>(go);
            sp.Configure(name.Replace("Spawn_", ""), facingDirection, launchVelocityY);

            EditorUtility.SetDirty(go);
        }

        private static void EnsureChasmRespawnTrigger(Transform parent, string name, Vector3 localPosition, Vector2 size, Vector3 safeRespawnPos)
        {
            Transform existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            var col = GetOrAddComponent<BoxCollider2D>(go);
            col.size = size;
            col.offset = Vector2.zero;
            col.isTrigger = true;

            var respawn = GetOrAddComponent<ChasmRespawnTrigger>(go);
            respawn.Configure(safeRespawnPos);

            EditorUtility.SetDirty(go);
        }

        private static void EnsureSideAwareChasmRespawnTrigger(Transform parent, string name, Vector3 localPosition, Vector2 size, Vector3 leftSafePos, Vector3 rightSafePos)
        {
            Transform existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            var col = GetOrAddComponent<BoxCollider2D>(go);
            col.size = size;
            col.offset = Vector2.zero;
            col.isTrigger = true;

            var respawn = GetOrAddComponent<ChasmRespawnTrigger>(go);
            respawn.Configure(leftSafePos, rightSafePos);

            EditorUtility.SetDirty(go);
        }
    }
}
#endif
