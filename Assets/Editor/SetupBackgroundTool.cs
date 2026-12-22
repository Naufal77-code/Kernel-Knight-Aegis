#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using KernelKnight.Environment;

namespace KernelKnight.Editor
{
    [InitializeOnLoad]
    public static class SetupBackgroundTool
    {
        private const string PrefKey = "KernelKnight_Room1RenameAndChasmRespawn_V31";
        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string SelectProfileScenePath = "Assets/Scenes/SelectProfile.unity";
        private const string Room1ScenePath = "Assets/Scenes/Room1_AethelCitadel.unity";
        private const string Room2ScenePath = "Assets/Scenes/Room2.unity";
        private const string Room3ScenePath = "Assets/Scenes/Room3_Underground.unity";
        private const string Room4ScenePath = "Assets/Scenes/Room4_DeepUnderground.unity";
        private const string Room1SceneName = "Room1_AethelCitadel";
        private const string Room2SceneName = "Room2";
        private const string Room3SceneName = "Room3_Underground";
        private const string Room4SceneName = "Room4_DeepUnderground";

        private const string Room1AssetPath = "Assets/Art/Backgrounds/CitadelBackground.jpg";
        private const string PlatformAssetPath = "Assets/Animation/land/platform.psd";
        private const string RoomsArtFolder = "Assets/Art/Backgrounds/CitadelRooms";
        private const string CorridorAssetPath = "Assets/Art/Backgrounds/CitadelRooms/Corridor_Transition.jpg";
        private const string SeamPillarAssetPath = "Assets/Art/Backgrounds/CitadelRooms/SeamPillar.png";
        private const string AegisKiriAssetPath = "Assets/Art/Backgrounds/CitadelRooms/aegis_room_kiri.png";
        private const string AegisTengahAssetPath = "Assets/Art/Backgrounds/CitadelRooms/aegis_room_tengah.png";
        private const string AegisKananAssetPath = "Assets/Art/Backgrounds/CitadelRooms/aegis_room_kanan.png";
        private const string AegisLowerP1AssetPath = "Assets/Art/Backgrounds/CitadelRooms/Aegis_Room_1_Color.png";
        private const string AegisLowerP2AssetPath = "Assets/Art/Backgrounds/CitadelRooms/Aegis_Room_2_Color.png";
        private const string AegisLowerP3AssetPath = "Assets/Art/Backgrounds/CitadelRooms/Aegis_Room_3_Color.png";
        private const string AegisLowerP4AssetPath = "Assets/Art/Backgrounds/CitadelRooms/Aegis_Room_4_Color.png";
        private const string AegisLowerP5AssetPath = "Assets/Art/Backgrounds/CitadelRooms/Aegis_Room_6_Color.png";
        private const string AegisLowerP6AssetPath = "Assets/Art/Backgrounds/CitadelRooms/Aegis_Room_5_Color.png";
        private const string AegisLowerP7AssetPath = "Assets/Art/Backgrounds/CitadelRooms/new.png";
        private const string AegisLowerP8AssetPath = "Assets/Art/Backgrounds/CitadelRooms/Benteng neon dengan dinding penutup.png";
        private const string DeepPostBossAssetPath = "Assets/Art/Backgrounds/CitadelRooms/Aegis_Underground_Ruang_Pasca_Bos.png";
        private const string DeepBossArenaAssetPath = "Assets/Art/Backgrounds/CitadelRooms/Aegis_Underground_06_Arena_Bos.png";
        private const string DeepKontrolAssetPath = "Assets/Art/Backgrounds/CitadelRooms/Aegis_Underground_05_Ruang_Kontrol.png";
        private const string DeepMaintenanceAssetPath = "Assets/Art/Backgrounds/CitadelRooms/Aegis_Underground_04_Ruang_Maintenance.png";
        private const string DeepRelayAssetPath = "Assets/Art/Backgrounds/CitadelRooms/Aegis_Underground_03_Ruang_Relay.png";
        private const string DeepKorsletAssetPath = "Assets/Art/Backgrounds/CitadelRooms/Aegis_Underground_02_Jalur_Korslet.png";
        private const string DeepPorosMasukAssetPath = "Assets/Art/Backgrounds/CitadelRooms/Aegis_Underground_01_Poros_Masuk.png";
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

        // Room 2 standard zones: 1024x576 @ 100 PPU * 3.0 = 30.72 x 17.28
        private const float ZoneScale = 3.0f;
        private const float ZoneWidth = 10.24f * ZoneScale;      // 30.72 units
        private const float ZoneHeight = 5.76f * ZoneScale;      // 17.28 units
        private const float ZoneHalfWidth = ZoneWidth * 0.5f;    // 15.36 units
        private const float ZoneHalfHeight = ZoneHeight * 0.5f;  // 8.64 units
        private const float Room2CameraOrthoSize = 6.2f;

        // New 3-panel seamless panorama (kiri + tengah + kanan: 3 x 724x724 @ 100 PPU)
        // Scaled to match exact ZoneHeight (17.28): scale = 17.28 / 7.24 = 2.3867403 -> each panel 17.28 x 17.28 (total 51.84 x 17.28)
        private const float AegisPanelScale = ZoneHeight / 7.24f;
        private const float AegisPanelRenderScale = AegisPanelScale + 0.002f;
        private const float AegisPanelWidth = ZoneHeight;        // 17.28 units (square 724x724)
        private const float AegisPanoramaWidth = AegisPanelWidth * 3f; // 51.84 units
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
                ImagePath = $"{RoomsArtFolder}/Room1_MoonlitApproach.jpg",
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
                ImagePath = $"{RoomsArtFolder}/Room2_CitadelHorizon.jpg",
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
                ImagePath = $"{RoomsArtFolder}/Room4_CitadelGate.jpg",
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
                ImagePath = $"{RoomsArtFolder}/Room6_CoreSanctum.jpg",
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
            if (EditorPrefs.GetBool(PrefKey, false))
            {
                return;
            }

            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                return;
            }

            if (!File.Exists(Room2Zones[0].ImagePath))
            {
                return;
            }

            if (BuildTwoScenesWithSixConnectedZonesInRoom2())
            {
                EditorPrefs.SetBool(PrefKey, true);
            }
        }

        [MenuItem("Tools/Kernel Knight/5. Gabungkan 6 Area Terhubung di Room 2 (Tanpa Scene Baru)", priority = 5)]
        public static void MenuBuildCombinedRoom2()
        {
            if (BuildTwoScenesWithSixConnectedZonesInRoom2())
            {
                EditorPrefs.SetBool(PrefKey, true);
            }
        }

        public static bool BuildTwoScenesWithSixConnectedZonesInRoom2()
        {
            var landSprites = AssetDatabase.LoadAllAssetsAtPath(PlatformAssetPath).OfType<Sprite>().ToArray();
            Sprite wideSprite = landSprites.FirstOrDefault(s => s.name == "platform_0");
            if (wideSprite == null) wideSprite = landSprites.ElementAtOrDefault(0);
            Sprite smallSprite = landSprites.FirstOrDefault(s => s.name == "platform_2");
            if (smallSprite == null) smallSprite = landSprites.ElementAtOrDefault(2);

            Sprite room1Sprite = ImportAndLoadBackgroundSprite(Room1AssetPath);
            Sprite corridorSprite = ImportAndLoadBackgroundSprite(CorridorAssetPath);
            if (corridorSprite == null)
            {
                Debug.LogError($"[Kernel Knight] Gagal memuat gambar lorong: {CorridorAssetPath}");
                return false;
            }
            Sprite seamPillarSprite = File.Exists(SeamPillarAssetPath)
                ? ImportAndLoadBackgroundSprite(SeamPillarAssetPath, alphaIsTransparency: true)
                : null;
            Sprite aegisKiriSprite = ImportAndLoadBackgroundSprite(AegisKiriAssetPath);
            Sprite aegisTengahSprite = ImportAndLoadBackgroundSprite(AegisTengahAssetPath);
            Sprite aegisKananSprite = ImportAndLoadBackgroundSprite(AegisKananAssetPath);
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

            var zoneSprites = new Sprite[Room2Zones.Length];
            for (int i = 0; i < Room2Zones.Length; i++)
            {
                zoneSprites[i] = ImportAndLoadBackgroundSprite(Room2Zones[i].ImagePath);
                if (zoneSprites[i] == null)
                {
                    Debug.LogError($"[Kernel Knight] Gagal memuat gambar untuk {Room2Zones[i].ZoneName}");
                    return false;
                }
            }

            // 1. Restore Room1_AethelCitadel (Room 1) with its original CitadelBackground + 6 platforms + transition to Room2
            var room1Scene = EditorSceneManager.OpenScene(Room1ScenePath, OpenSceneMode.Single);
            ConfigureRoom1Scene(room1Sprite, wideSprite, smallSprite);
            EditorSceneManager.MarkSceneDirty(room1Scene);
            EditorSceneManager.SaveScene(room1Scene);

            // 2. Clean up extra scenes (Room3..Room6) so ONLY Room1_AethelCitadel and Room2 exist
            foreach (string extraScene in ExtraScenesToRemove)
            {
                if (File.Exists(extraScene))
                {
                    AssetDatabase.DeleteAsset(extraScene);
                }
            }

            // 3. Clone canonical Room1_AethelCitadel into Room2, Room3_Underground & Room4_DeepUnderground so all gameplay scenes receive the latest upgraded Bit
            EditorSceneManager.SaveScene(room1Scene, Room2ScenePath, saveAsCopy: true);
            EditorSceneManager.SaveScene(room1Scene, Room3ScenePath, saveAsCopy: true);
            EditorSceneManager.SaveScene(room1Scene, Room4ScenePath, saveAsCopy: true);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 4. Open Room2.unity and assemble the Upper Citadel path with chasm scene-transition trigger to Room3_Underground
            var room2Scene = EditorSceneManager.OpenScene(Room2ScenePath, OpenSceneMode.Single);
            ConfigureCombinedRoom2Scene(
                zoneSprites,
                corridorSprite,
                seamPillarSprite,
                new[] { aegisKiriSprite, aegisTengahSprite, aegisKananSprite },
                wideSprite,
                smallSprite
            );
            EditorSceneManager.MarkSceneDirty(room2Scene);
            EditorSceneManager.SaveScene(room2Scene);

            // 5. Open Room3_Underground.unity and assemble the 8-panel Underground Hall with open trench shaft to Room4_DeepUnderground
            var room3Scene = EditorSceneManager.OpenScene(Room3ScenePath, OpenSceneMode.Single);
            ConfigureRoom3UndergroundScene(aegisLowerSprites, wideSprite, smallSprite);
            EditorSceneManager.MarkSceneDirty(room3Scene);
            EditorSceneManager.SaveScene(room3Scene);

            // 6. Open Room4_DeepUnderground.unity and assemble the 7-panel Deep Underground + Boss Arena + Post-Boss Room scene
            var room4Scene = EditorSceneManager.OpenScene(Room4ScenePath, OpenSceneMode.Single);
            ConfigureRoom4DeepUndergroundScene(deepSprites, wideSprite, smallSprite);
            EditorSceneManager.MarkSceneDirty(room4Scene);
            EditorSceneManager.SaveScene(room4Scene);

            // 7. Register all 6 scenes in Build Settings
            RegisterScenesInBuildSettings(new[]
            {
                MainMenuScenePath,
                SelectProfileScenePath,
                Room1ScenePath,
                Room2ScenePath,
                Room3ScenePath,
                Room4ScenePath
            });
            AssetDatabase.SaveAssets();

            Debug.Log("<color=cyan><b>[Kernel Knight]</b> SUKSES! Room2 + Room3_Underground (lubang trench terbuka) + Room4_DeepUnderground (7 panel + Arena Bos + Pasca Bos) siap!</color>");
            return true;
        }

        private static void ConfigureRoom1Scene(Sprite room1Sprite, Sprite p0, Sprite p2)
        {
            DestroyIfExists("Background");
            GameObject bg = new GameObject("Background");
            bg.transform.position = new Vector3(0f, 0f, 10f);
            bg.transform.rotation = Quaternion.identity;
            bg.transform.localScale = new Vector3(Room1Scale, Room1Scale, 1f);

            var sr = bg.AddComponent<SpriteRenderer>();
            if (room1Sprite != null) sr.sprite = room1Sprite;
            sr.sortingOrder = -100;
            sr.color = Color.white;
            EditorUtility.SetDirty(bg);

            DestroyIfExists("TestArena");
            GameObject arena = new GameObject("TestArena");

            EnsurePlatform(arena.transform, "Floor_Left", p0, new Vector3(-12.17f, -1.57f, 0f), Vector3.one, new Color(0.21960786f, 0.21960786f, 0.21960786f, 0f));
            EnsurePlatform(arena.transform, "Floor_Center", p0, new Vector3(-7.678f, -5.46f, 0f), new Vector3(1.7037f, 1f, 1f), Color.white);
            EnsurePlatform(arena.transform, "Floor_Right", p0, new Vector3(4.4147f, -5.88f, 0f), new Vector3(1.5562f, 1f, 1f), Color.white);
            EnsurePlatform(arena.transform, "Platform_HighCenter", p2, new Vector3(10.9f, 1.44f, 0f), Vector3.one, Color.white);
            EnsurePlatform(arena.transform, "Platform_HighCenter (1)", p2, new Vector3(12.09f, -5.48f, 0f), Vector3.one, Color.white);
            EnsurePlatform(arena.transform, "Platform_HighCenter (2)", p2, new Vector3(6.97f, -1.68f, 0f), Vector3.one, Color.white);

            Transform transitions = GetOrCreateChild(arena.transform, "RoomTransitions");
            EnsureInvisibleCollider(transitions, "Room1_WallLeft", new Vector3(-Room1HalfWidth - 0.3f, 0f, 0f), new Vector2(0.6f, 16f));

            EnsureTransitionTrigger(
                transitions,
                "Transition_ToRoom2",
                new Vector3(Room1HalfWidth - 0.25f, 0f, 0f),
                new Vector2(0.9f, 15f),
                Room2SceneName,
                "FromLeft"
            );
            EnsureSpawnPoint(transitions, "Spawn_FromRight", new Vector3(10.8f, -4.85f, 0f), facingDirection: -1);
            EnsureChasmRespawnTrigger(
                transitions,
                "ChasmRespawn_Bottom",
                new Vector3(0f, -8.8f, 0f),
                new Vector2(36f, 2.2f),
                new Vector3(0f, -2.22f, 0f)
            );

            GameObject bit = FindPlayerObject();
            if (bit != null)
            {
                bit.transform.position = new Vector3(0f, -2.22f, 0f);
                bit.transform.localScale = Vector3.one;
                EditorUtility.SetDirty(bit);
            }

            SetupCameraFollow(
                new Vector2(-Room1HalfWidth, -Room1HalfHeight),
                new Vector2(Room1HalfWidth, Room1HalfHeight),
                Room1CameraOrthoSize
            );
        }

        private static void ConfigureCombinedRoom2Scene(
            Sprite[] zoneSprites,
            Sprite corridorSprite,
            Sprite seamPillarSprite,
            Sprite[] aegisPanoramaSprites,
            Sprite wideSprite,
            Sprite smallSprite)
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

            GameObject pillarsRoot = new GameObject("SeamPillars");
            pillarsRoot.transform.SetParent(bgRoot.transform, false);

            GameObject arena = new GameObject("TestArena");

            // Upper Main Path (exact seamless cursorX progression, y = 0):
            // Zone1 (30.72) | Pillar | Corridor_1to2 (30.72) | Pillar | Zone2 (30.72) | Pillar
            //   | Zone3_AegisPanorama: kiri+tengah+kanan (51.84, seamless!) | Pillar
            //   | Zone4 (30.72) | Pillar | Corridor_4to6 (30.72) | Pillar | Zone6 (30.72)
            float totalMinX = -ZoneHalfWidth; // -15.36
            float cursorX = totalMinX;
            var seamPositions = new List<float>();

            // 1. Zone 1 (Moonlit Approach): -15.36 .. +15.36
            PlaceStandardZone(bgRoot.transform, arena.transform, Room2Zones[0], zoneSprites[0], cursorX, 0f, wideSprite, smallSprite, addLeftStep: false, addRightStep: true);
            cursorX += ZoneWidth;
            seamPositions.Add(cursorX);

            // 2. Corridor 1 -> 2: +15.36 .. +46.08
            PlaceCorridor(bgRoot.transform, arena.transform, "Corridor_1to2", corridorSprite, cursorX, wideSprite);
            cursorX += ZoneWidth;
            seamPositions.Add(cursorX);

            // 3. Zone 2 (Citadel Horizon): +46.08 .. +76.80
            PlaceStandardZone(bgRoot.transform, arena.transform, Room2Zones[1], zoneSprites[1], cursorX, 0f, wideSprite, smallSprite, addLeftStep: true, addRightStep: false);
            cursorX += ZoneWidth;
            seamPositions.Add(cursorX);

            // 4. Zone 3 — Seamless 3-Panel Aegis Panorama (kiri + tengah + kanan): +76.80 .. +128.64 (width 51.84)
            float panoramaMinX = cursorX;
            float tengahMinX = panoramaMinX + AegisPanelWidth;       // +94.08
            float kananMinX = panoramaMinX + (AegisPanelWidth * 2f); // +111.36

            {
                GameObject panoBgGroup = new GameObject("Zone3_AegisPanorama_BG");
                panoBgGroup.transform.SetParent(bgRoot.transform, false);

                string[] pNames = { "aegis_room_kiri", "aegis_room_tengah", "aegis_room_kanan" };
                for (int p = 0; p < 3; p++)
                {
                    float pCenterX = panoramaMinX + (p * AegisPanelWidth) + (AegisPanelWidth * 0.5f);
                    GameObject pGo = new GameObject(pNames[p]);
                    pGo.transform.SetParent(panoBgGroup.transform, false);
                    pGo.transform.localPosition = new Vector3(pCenterX, 0f, 0f);
                    pGo.transform.localRotation = Quaternion.identity;
                    pGo.transform.localScale = new Vector3(AegisPanelRenderScale, AegisPanelRenderScale, 1f);

                    var sr = pGo.AddComponent<SpriteRenderer>();
                    if (aegisPanoramaSprites != null && p < aegisPanoramaSprites.Length && aegisPanoramaSprites[p] != null)
                    {
                        sr.sprite = aegisPanoramaSprites[p];
                    }
                    sr.sortingOrder = -100;
                    sr.color = Color.white;
                    EditorUtility.SetDirty(pGo);
                }
                EditorUtility.SetDirty(panoBgGroup);

                GameObject panoArena = new GameObject("Zone3_AegisPanorama");
                panoArena.transform.SetParent(arena.transform, false);

                // --- Panel KIRI (x: 76.80 .. 94.08) ---
                AddCustomWidthPlatform(panoArena.transform, "Kiri_LeftTerminalStep", panoramaMinX, AegisPanelWidth, 0.00f, 0.31f, 0.659f, 0.85f, oneWay: true, smallSprite);
                AddCustomWidthPlatform(panoArena.transform, "Kiri_TopLeftBalcony", panoramaMinX, AegisPanelWidth, 0.00f, 0.32f, 0.175f, 0.75f, oneWay: true, smallSprite);
                AddCustomWidthPlatform(panoArena.transform, "Kiri_MainFloor", panoramaMinX, AegisPanelWidth, 0.00f, 1.00f, 0.771f, 1.10f, oneWay: false, wideSprite);

                // --- Panel TENGAH (x: 94.08 .. 111.36) — OPEN CHASM at 53.5% .. 82.0% drops straight into Zone 5 below! ---
                AddCustomWidthPlatform(panoArena.transform, "Tengah_LeftBridge", tengahMinX, AegisPanelWidth, 0.00f, 0.535f, 0.715f, 1.05f, oneWay: false, wideSprite);
                AddCustomWidthPlatform(panoArena.transform, "Tengah_ChasmTerminalBridge", tengahMinX, AegisPanelWidth, 0.55f, 0.80f, 0.623f, 0.75f, oneWay: true, smallSprite);
                AddCustomWidthPlatform(panoArena.transform, "Tengah_RightCliff", tengahMinX, AegisPanelWidth, 0.820f, 1.00f, 0.722f, 1.05f, oneWay: false, smallSprite);

                // --- Panel KANAN (x: 111.36 .. 128.64) ---
                AddCustomWidthPlatform(panoArena.transform, "Kanan_LeftStep", kananMinX, AegisPanelWidth, 0.00f, 0.13f, 0.722f, 0.95f, oneWay: false, smallSprite);
                AddCustomWidthPlatform(panoArena.transform, "Kanan_MainFloor", kananMinX, AegisPanelWidth, 0.11f, 1.00f, 0.762f, 1.10f, oneWay: false, wideSprite);
                AddCustomWidthPlatform(panoArena.transform, "Kanan_MidBalcony", tengahMinX, AegisPanelWidth, 0.92f, 1.15f, 0.448f, 0.75f, oneWay: true, smallSprite);
                AddCustomWidthPlatform(panoArena.transform, "Kanan_FarRightHighBalcony", kananMinX, AegisPanelWidth, 0.78f, 1.00f, 0.304f, 0.80f, oneWay: true, smallSprite);

                EditorUtility.SetDirty(panoArena);
            }

            cursorX += AegisPanoramaWidth;
            seamPositions.Add(cursorX);

            // 5. Zone 4 (Citadel Gate): +128.64 .. +159.36
            PlaceStandardZone(bgRoot.transform, arena.transform, Room2Zones[2], zoneSprites[2], cursorX, 0f, wideSprite, smallSprite, addLeftStep: false, addRightStep: false);
            cursorX += ZoneWidth;
            seamPositions.Add(cursorX);

            // 6. Corridor 4 -> 6: +159.36 .. +190.08
            PlaceCorridor(bgRoot.transform, arena.transform, "Corridor_4to6", corridorSprite, cursorX, wideSprite);
            cursorX += ZoneWidth;
            seamPositions.Add(cursorX);

            // 7. Zone 6 (Core Sanctum - Final Boss Arena): +190.08 .. +220.80
            PlaceStandardZone(bgRoot.transform, arena.transform, Room2Zones[3], zoneSprites[3], cursorX, 0f, wideSprite, smallSprite, addLeftStep: true, addRightStep: false);
            cursorX += ZoneWidth;

            float totalMaxX = cursorX; // +220.80

            // Place decorative Seam Pillars + soft shadow backing cleanly at all 6 junctions (NONE inside the seamless 3-panel panorama!)
            if (seamPillarSprite != null)
            {
                Sprite shadowStripSprite = CreateSoftShadowStripSprite();
                float pillarScale = (ZoneHeight + 0.5f) / seamPillarSprite.bounds.size.y;

                for (int s = 0; s < seamPositions.Count; s++)
                {
                    float seamX = seamPositions[s];

                    if (shadowStripSprite != null)
                    {
                        GameObject shadowGo = new GameObject($"SeamShadow_{s + 1}");
                        shadowGo.transform.SetParent(pillarsRoot.transform, false);
                        shadowGo.transform.localPosition = new Vector3(seamX, 0f, -1f);
                        shadowGo.transform.localScale = new Vector3(
                            7.5f / shadowStripSprite.bounds.size.x,
                            (ZoneHeight + 0.5f) / shadowStripSprite.bounds.size.y,
                            1f
                        );
                        var shadowSr = shadowGo.AddComponent<SpriteRenderer>();
                        shadowSr.sprite = shadowStripSprite;
                        shadowSr.sortingOrder = -20;
                        shadowSr.color = new Color(0.055f, 0.039f, 0.118f, 0.88f);
                        EditorUtility.SetDirty(shadowGo);
                    }

                    GameObject pillarGo = new GameObject($"SeamPillar_{s + 1}");
                    pillarGo.transform.SetParent(pillarsRoot.transform, false);
                    pillarGo.transform.localPosition = new Vector3(seamX, 0f, -2f);
                    pillarGo.transform.localScale = new Vector3(pillarScale, pillarScale, 1f);
                    var pSr = pillarGo.AddComponent<SpriteRenderer>();
                    pSr.sprite = seamPillarSprite;
                    pSr.sortingOrder = -10;
                    pSr.color = Color.white;
                    EditorUtility.SetDirty(pillarGo);
                }
            }

            // World boundaries, exit back to Room 1 on far-left, and chasm scene transition to Room3_Underground!
            Transform transitions = GetOrCreateChild(arena.transform, "RoomTransitions");
            EnsureInvisibleCollider(transitions, "Room2_WallRight", new Vector3(totalMaxX + 0.3f, 0f, 0f), new Vector2(0.6f, ZoneHeight + 2f));
            EnsureInvisibleCollider(transitions, "Room2_Ceiling", new Vector3((totalMinX + totalMaxX) * 0.5f, ZoneHalfHeight + 0.3f, 0f), new Vector2((totalMaxX - totalMinX) + 2f, 0.6f));

            EnsureTransitionTrigger(
                transitions,
                "Transition_ToRoom1",
                new Vector3(totalMinX + 0.25f, 0f, 0f),
                new Vector2(0.9f, ZoneHeight + 1f),
                Room1SceneName,
                "FromRight"
            );

            // Falling down the open chasm in aegis_room_tengah transitions cleanly to Room3_Underground!
            float chasmCenterX = tengahMinX + (0.6775f * AegisPanelWidth); // ~105.79
            EnsureTransitionTrigger(
                transitions,
                "Transition_ToLower",
                new Vector3(chasmCenterX, -ZoneHalfHeight + 0.45f, 0f),
                new Vector2(6.2f, 1.3f),
                Room3SceneName,
                "FromTop"
            );

            Vector3 startSpawnPos = new Vector3(totalMinX + (0.10f * ZoneWidth), ZoneMapY(Room2Zones[0].EntryFloorNormY) + 0.05f, 0f);
            EnsureSpawnPoint(transitions, "Spawn_FromLeft", startSpawnPos, facingDirection: 1);

            // Safe landing spot beside the chasm lip when climbing back up from Room3_Underground
            Vector3 fromLowerSpawnPos = new Vector3(tengahMinX + (0.44f * AegisPanelWidth), ZoneMapY(0.715f) + 0.15f, 0f);
            EnsureSpawnPoint(transitions, "Spawn_FromLower", fromLowerSpawnPos, facingDirection: 1);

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

            // Clean upper-world camera bounds (no lower chamber inside Room2 anymore!)
            SetupCameraFollow(
                new Vector2(totalMinX, -ZoneHalfHeight),
                new Vector2(totalMaxX, ZoneHalfHeight),
                Room2CameraOrthoSize,
                hasLowerChamber: false
            );

            // Spread AdCrawler & SpyMoth enemies across all upper zones (keeping spawn & transition points safe!)
            SpawnRoom2Enemies();

            EditorUtility.SetDirty(bgRoot);
            EditorUtility.SetDirty(arena);
        }

        private static void ConfigureRoom3UndergroundScene(Sprite[] aegisLowerSprites, Sprite wideSprite, Sprite smallSprite)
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

            // Main floor split cleanly around Panel 6's glowing vertical trench (67%..89% of Panel 6 = x: 82.86..86.66) so Bit can drop into Room4_DeepUnderground!
            float trenchMinX = lowerP6MinX + (0.670f * AegisPanelWidth); // 82.86
            float trenchMaxX = lowerP6MinX + (0.890f * AegisPanelWidth); // 86.66
            float floorTopY = ZoneMapY(0.745f, 0f);                      // -4.234
            AddWorldPlatform(lowerArena.transform, "Lower_MainFloor_Left", lowerMinX, trenchMinX, floorTopY, 1.15f, oneWay: false, wideSprite);
            AddWorldPlatform(lowerArena.transform, "Lower_MainFloor_Right", trenchMaxX, lowerMaxX, floorTopY, 1.15f, oneWay: false, wideSprite);

            // Panel 1 (Left Wall, x: 0.00 .. 17.28)
            AddCustomWidthPlatform(lowerArena.transform, "LowerP1_LeftHighPlat", lowerP1MinX, AegisPanelWidth, 0.170f, 0.535f, 0.390f, 0.75f, oneWay: true, smallSprite, 0f);
            AddCustomWidthPlatform(lowerArena.transform, "LowerP1_RightMidPlat", lowerP1MinX, AegisPanelWidth, 0.600f, 0.865f, 0.485f, 0.75f, oneWay: true, smallSprite, 0f);

            // Panel 2 (Skylight Shaft, x: 17.28 .. 34.56) — kept completely open for Super Charge Jump launch back to Room2!

            // Panel 4 (High Deck, x: 36.72 .. 54.00)
            AddCustomWidthPlatform(lowerArena.transform, "LowerP4_LeftMidPlat", lowerP4MinX, AegisPanelWidth, 0.010f, 0.205f, 0.478f, 0.75f, oneWay: true, smallSprite, 0f);
            AddCustomWidthPlatform(lowerArena.transform, "LowerP4_WideHighDeck", lowerP4MinX, AegisPanelWidth, 0.280f, 0.930f, 0.345f, 0.85f, oneWay: true, wideSprite, 0f);

            // Panel 5 (Pillar Bridge, x: 54.00 .. 71.28)
            AddCustomWidthPlatform(lowerArena.transform, "LowerP5_CenterPillarDeck", lowerP5MinX, AegisPanelWidth, 0.425f, 0.885f, 0.405f, 0.85f, oneWay: true, wideSprite, 0f);

            // Panel 6 (Trench Bridge, x: 71.28 .. 88.56)
            AddCustomWidthPlatform(lowerArena.transform, "LowerP6_LeftMidPlat", lowerP6MinX, AegisPanelWidth, 0.200f, 0.485f, 0.485f, 0.75f, oneWay: true, smallSprite, 0f);
            AddCustomWidthPlatform(lowerArena.transform, "LowerP6_RightHighBalcony", lowerP6MinX, AegisPanelWidth, 0.650f, 0.920f, 0.405f, 0.75f, oneWay: true, smallSprite, 0f);

            // Panel 7 (Twin Arch - new.png, x: 88.56 .. 105.84)
            AddCustomWidthPlatform(lowerArena.transform, "LowerP7_LeftFloatPlat", lowerP7MinX, AegisPanelWidth, 0.245f, 0.475f, 0.525f, 0.75f, oneWay: true, smallSprite, 0f);
            AddCustomWidthPlatform(lowerArena.transform, "LowerP7_RightHighPlat", lowerP7MinX, AegisPanelWidth, 0.675f, 0.925f, 0.420f, 0.75f, oneWay: true, smallSprite, 0f);

            // Panel 8 (Closing Right Wall, x: 105.84 .. 123.12)
            AddCustomWidthPlatform(lowerArena.transform, "LowerP8_CenterFloatPlat", lowerP8MinX, AegisPanelWidth, 0.470f, 0.740f, 0.470f, 0.75f, oneWay: true, smallSprite, 0f);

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

            // Safe landing spot beside Panel 6's trench when climbing back up from Room4_DeepUnderground
            EnsureSpawnPoint(transitions, "Spawn_FromDeep", new Vector3(trenchMinX - 1.65f, floorTopY + 0.15f, 0f), facingDirection: -1);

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

        private static void ConfigureRoom4DeepUndergroundScene(Sprite[] deepSprites, Sprite wideSprite, Sprite smallSprite)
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

            // 1. Corridor Main Floor (including Boss Arena's flush right entry ledge at x = 83%..100% of p6) -> topY = -4.355
            float corrFloorTopY = ZoneMapY(0.752f, 0f);                 // -4.355
            float bossLedgeMinX = p6MinX + (0.830f * bossW);            // 42.680
            AddWorldPlatform(deepArena.transform, "Deep_CorridorFloor", bossLedgeMinX, totalMaxX, corrFloorTopY, 1.15f, oneWay: false, wideSprite);

            // 2. Boss Arena + Ruang Pasca Bos Main Floor (flush across p0 & p6) -> topY = -14.06
            float bossFloorTopY = topY - (0.898f * bossH);              // -14.055
            float bossFloorMaxX = p6MinX + (0.835f * bossW);            // 42.810
            AddWorldPlatform(deepArena.transform, "Deep_BossAndPostFloor", p0MinX, bossFloorMaxX, bossFloorTopY, 1.15f, oneWay: false, wideSprite);

            // Solid vertical step wall under Boss Arena's right entry ledge (prevents clipping into the cliff under 05_Ruang_Kontrol)
            float cliffHeight = corrFloorTopY - bossFloorTopY;
            EnsureInvisibleCollider(deepArena.transform, "Deep_BossRightCliffWall", new Vector3(bossLedgeMinX + 0.35f, bossFloorTopY + (cliffHeight * 0.5f), 0f), new Vector2(0.7f, cliffHeight));

            // 3. Elevated platforms on Corridor Panels (01..05)
            // Panel 1 (Poros Masuk): 2 platforms (shaft kept completely open for Super Charge Jump launch back to Room3!)
            AddCustomWidthPlatform(deepArena.transform, "DeepP1_LeftLowPlat", p1MinX, corrW, 0.160f, 0.395f, 0.625f, 0.75f, oneWay: true, smallSprite, 0f);
            AddCustomWidthPlatform(deepArena.transform, "DeepP1_MidRightPlat", p1MinX, corrW, 0.395f, 0.620f, 0.500f, 0.75f, oneWay: true, smallSprite, 0f);

            // Panel 2 (Jalur Korslet)
            AddCustomWidthPlatform(deepArena.transform, "DeepP2_LeftLowPlat", p2MinX, corrW, 0.220f, 0.405f, 0.645f, 0.75f, oneWay: true, smallSprite, 0f);
            AddCustomWidthPlatform(deepArena.transform, "DeepP2_MidPlat", p2MinX, corrW, 0.515f, 0.700f, 0.545f, 0.75f, oneWay: true, smallSprite, 0f);

            // Panel 3 (Ruang Relay)
            AddCustomWidthPlatform(deepArena.transform, "DeepP3_LeftPlat", p3MinX, corrW, 0.165f, 0.310f, 0.568f, 0.75f, oneWay: true, smallSprite, 0f);
            AddCustomWidthPlatform(deepArena.transform, "DeepP3_RightPlat", p3MinX, corrW, 0.710f, 0.855f, 0.568f, 0.75f, oneWay: true, smallSprite, 0f);

            // Panel 4 (Ruang Maintenance)
            AddCustomWidthPlatform(deepArena.transform, "DeepP4_LeftLowPlat", p4MinX, corrW, 0.150f, 0.400f, 0.625f, 0.75f, oneWay: true, smallSprite, 0f);
            AddCustomWidthPlatform(deepArena.transform, "DeepP4_RightMidPlat", p4MinX, corrW, 0.725f, 0.990f, 0.470f, 0.75f, oneWay: true, smallSprite, 0f);

            // Panel 5 (Ruang Kontrol)
            AddCustomWidthPlatform(deepArena.transform, "DeepP5_LeftLowStep", p5MinX, corrW, 0.235f, 0.430f, 0.695f, 0.75f, oneWay: true, smallSprite, 0f);
            AddCustomWidthPlatform(deepArena.transform, "DeepP5_RightLowStep", p5MinX, corrW, 0.685f, 0.880f, 0.675f, 0.75f, oneWay: true, smallSprite, 0f);

            // 4. Elevated platforms inside 06_Arena_Bos (clean arena — use Super Charge Jump to exit up to entry ledge!)
            float bossPlatTopY = topY - (0.398f * bossH); // -1.42
            AddWorldPlatform(deepArena.transform, "DeepBoss_LeftPlat", p6MinX + (0.160f * bossW), p6MinX + (0.300f * bossW), bossPlatTopY, 0.75f, oneWay: true, smallSprite);
            AddWorldPlatform(deepArena.transform, "DeepBoss_RightPlat", p6MinX + (0.630f * bossW), p6MinX + (0.760f * bossW), bossPlatTopY, 0.75f, oneWay: true, smallSprite);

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

            // Zone 1: Moonlit Approach (floor topY = -6.15)
            SpawnEnemyInstance(root.transform, crawlerPrefab, "AdCrawler_Z1_Bridge", new Vector3(3.5f, -6.10f, 0f));
            SpawnEnemyInstance(root.transform, mothPrefab, "SpyMoth_Z1_Sky", new Vector3(9.5f, -1.80f, 0f));

            // Corridor 1 -> 2 (floor topY = -3.30)
            SpawnEnemyInstance(root.transform, crawlerPrefab, "AdCrawler_Corr12_Mid", new Vector3(28.0f, -3.25f, 0f));
            SpawnEnemyInstance(root.transform, mothPrefab, "SpyMoth_Corr12_Air", new Vector3(38.5f, 0.40f, 0f));

            // Zone 2: Citadel Horizon (floor topY = -6.00)
            SpawnEnemyInstance(root.transform, crawlerPrefab, "AdCrawler_Z2_Terrace", new Vector3(58.0f, -5.95f, 0f));
            SpawnEnemyInstance(root.transform, mothPrefab, "SpyMoth_Z2_Horizon", new Vector3(68.5f, -1.50f, 0f));

            // Zone 3: Aegis Panorama (Kiri -4.68, Chasm 105.8, Kanan -4.53)
            SpawnEnemyInstance(root.transform, crawlerPrefab, "AdCrawler_Z3_Kiri", new Vector3(86.5f, -4.63f, 0f));
            SpawnEnemyInstance(root.transform, mothPrefab, "SpyMoth_Z3_ChasmGuard", new Vector3(105.8f, 1.50f, 0f));
            SpawnEnemyInstance(root.transform, crawlerPrefab, "AdCrawler_Z3_Kanan", new Vector3(120.5f, -4.48f, 0f));

            // Zone 4: Citadel Gate (courtyard topY = -5.27)
            SpawnEnemyInstance(root.transform, crawlerPrefab, "AdCrawler_Z4_Courtyard", new Vector3(143.5f, -5.22f, 0f));
            SpawnEnemyInstance(root.transform, mothPrefab, "SpyMoth_Z4_GateAir", new Vector3(151.0f, -0.80f, 0f));

            // Corridor 4 -> 6 (floor topY = -3.30)
            SpawnEnemyInstance(root.transform, crawlerPrefab, "AdCrawler_Corr46_Guard", new Vector3(174.5f, -3.25f, 0f));

            // Zone 6: Core Sanctum (arena topY = -6.43)
            SpawnEnemyInstance(root.transform, mothPrefab, "SpyMoth_Z6_Sanctum", new Vector3(206.0f, -1.60f, 0f));

            EditorUtility.SetDirty(root);
        }

        private static void SpawnRoom3Enemies()
        {
            DestroyIfExists("Enemies");
            GameObject crawlerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AdCrawlerPrefabPath);
            GameObject mothPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SpyMothPrefabPath);
            if (crawlerPrefab == null && mothPrefab == null) return;

            GameObject root = new GameObject("Enemies");

            // Panel 1: Left Wall (floor topY = -4.234)
            SpawnEnemyInstance(root.transform, crawlerPrefab, "AdCrawler_U1_LeftHall", new Vector3(9.0f, -4.18f, 0f));
            SpawnEnemyInstance(root.transform, mothPrefab, "SpyMoth_U1_HighArch", new Vector3(11.5f, 1.80f, 0f));

            // Panel 4: High Deck (floor topY = -4.234, high deck topY = +2.68)
            SpawnEnemyInstance(root.transform, crawlerPrefab, "AdCrawler_U4_LowerFloor", new Vector3(45.5f, -4.18f, 0f));
            SpawnEnemyInstance(root.transform, crawlerPrefab, "AdCrawler_U4_HighDeck", new Vector3(47.0f, 2.73f, 0f));

            // Panel 5: Pillar Bridge
            SpawnEnemyInstance(root.transform, mothPrefab, "SpyMoth_U5_PillarAir", new Vector3(62.5f, -0.40f, 0f));
            SpawnEnemyInstance(root.transform, crawlerPrefab, "AdCrawler_U5_BridgeFloor", new Vector3(64.0f, -4.18f, 0f));

            // Panel 6: Trench Bridge (keep Spawn_FromDeep at x=81.20 safe)
            SpawnEnemyInstance(root.transform, mothPrefab, "SpyMoth_U6_TrenchWatcher", new Vector3(77.5f, 0.80f, 0f));

            // Panel 7: Twin Arch
            SpawnEnemyInstance(root.transform, crawlerPrefab, "AdCrawler_U7_TwinArch", new Vector3(97.0f, -4.18f, 0f));

            // Panel 8: Right Wall
            SpawnEnemyInstance(root.transform, mothPrefab, "SpyMoth_U8_EndGuard", new Vector3(112.5f, -0.20f, 0f));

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

            // Panel 2: Jalur Korslet
            SpawnEnemyInstance(root.transform, mothPrefab, "SpyMoth_D2_ShortCircuit", new Vector3(107.5f, 0.20f, 0f));
            SpawnEnemyInstance(root.transform, crawlerPrefab, "AdCrawler_D2_Floor", new Vector3(110.5f, -4.30f, 0f));

            // Panel 3: Ruang Relay
            SpawnEnemyInstance(root.transform, mothPrefab, "SpyMoth_D3_RelayAir", new Vector3(90.3f, 0.80f, 0f));
            SpawnEnemyInstance(root.transform, crawlerPrefab, "AdCrawler_D3_RelayFloor", new Vector3(93.5f, -4.30f, 0f));

            // Panel 4: Ruang Maintenance
            SpawnEnemyInstance(root.transform, crawlerPrefab, "AdCrawler_D4_FanHall", new Vector3(73.0f, -4.30f, 0f));
            SpawnEnemyInstance(root.transform, mothPrefab, "SpyMoth_D4_VentAir", new Vector3(75.0f, 1.20f, 0f));

            // Panel 5: Ruang Kontrol (right before Boss Arena)
            SpawnEnemyInstance(root.transform, mothPrefab, "SpyMoth_D5_PreBossGuard", new Vector3(55.5f, 0.40f, 0f));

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

        private static void CreateCameraZoneRect(Transform parent, string name, Vector2 minBounds, Vector2 maxBounds)
        {
            GameObject camZoneGo = new GameObject(name);
            camZoneGo.transform.SetParent(parent, false);
            camZoneGo.transform.localPosition = new Vector3(
                (minBounds.x + maxBounds.x) * 0.5f,
                (minBounds.y + maxBounds.y) * 0.5f,
                0f
            );
            var camZone = camZoneGo.AddComponent<RoomCameraZone>();
            camZone.Configure(minBounds, maxBounds);
            EditorUtility.SetDirty(camZoneGo);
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

        private static Sprite CreateSoftShadowStripSprite()
        {
            const string shadowPath = "Assets/Art/Backgrounds/CitadelRooms/SeamShadowStrip.png";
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
            if (cam == null) cam = Object.FindFirstObjectByType<Camera>();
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
            if (cam == null) cam = Object.FindFirstObjectByType<Camera>();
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

        private static void EnsureSpawnPoint(Transform parent, string name, Vector3 localPosition, int facingDirection)
        {
            Transform existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            var sp = GetOrAddComponent<RoomSpawnPoint>(go);
            sp.Configure(name.Replace("Spawn_", ""), facingDirection);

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
    }
}
#endif
