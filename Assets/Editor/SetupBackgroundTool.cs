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
        private const string PrefKey = "KernelKnight_Room2_AegisLowerAligned_V23";
        private const string Room1ScenePath = "Assets/Scenes/SampleScene.unity";
        private const string Room2ScenePath = "Assets/Scenes/Room2.unity";
        private const string Room1SceneName = "SampleScene";
        private const string Room2SceneName = "Room2";

        private const string Room1AssetPath = "Assets/Art/Backgrounds/CitadelBackground.jpg";
        private const string PlatformAssetPath = "Assets/Animation/land/platform.psd";
        private const string RoomsArtFolder = "Assets/Art/Backgrounds/CitadelRooms";
        private const string CorridorAssetPath = "Assets/Art/Backgrounds/CitadelRooms/Corridor_Transition.jpg";
        private const string SeamPillarAssetPath = "Assets/Art/Backgrounds/CitadelRooms/SeamPillar.png";
        private const string AegisKiriAssetPath = "Assets/Art/Backgrounds/CitadelRooms/aegis_room_kiri.png";
        private const string AegisTengahAssetPath = "Assets/Art/Backgrounds/CitadelRooms/aegis_room_tengah.png";
        private const string AegisKananAssetPath = "Assets/Art/Backgrounds/CitadelRooms/aegis_room_kanan.png";
        private const string AegisLowerKiriAssetPath = "Assets/Art/Backgrounds/CitadelRooms/Aegis_Lower_02_1_Kiri.png";
        private const string AegisLowerTengahAssetPath = "Assets/Art/Backgrounds/CitadelRooms/Aegis_Lower_02_2_Tengah.png";
        private const string AegisLowerKananAssetPath = "Assets/Art/Backgrounds/CitadelRooms/Aegis_Lower_02_3_Kanan.png";
        private const float CorridorFloorNormY = 0.691f;

        private static readonly string[] ExtraScenesToRemove =
        {
            "Assets/Scenes/Room3_OuterRamparts.unity",
            "Assets/Scenes/Room4_CitadelGate.unity",
            "Assets/Scenes/Room5_CommandHall.unity",
            "Assets/Scenes/Room6_CoreSanctum.unity"
        };

        // Room 1 (SampleScene): 1024x512 @ 100 PPU -> 26.52 x 13.26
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
        private const float LowerPanelShiftX = 3.40f;            // User-aligned shift so lower skylight beam sits dead-center under upper chasm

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

            // ZONE 3: Outer Ramparts & Cloud Chasm
            new ZoneSpec
            {
                ZoneName = "Zone3_OuterRamparts",
                ImagePath = $"{RoomsArtFolder}/Room3_OuterRamparts.jpg",
                EntryFloorNormY = 0.753f,
                Platforms = new[]
                {
                    new PlatformSpec("Floor_LeftEntry",        0.00f, 0.23f, 0.753f, 1.05f, oneWay: false, useWideSprite: false),
                    new PlatformSpec("Plat_ChasmMid",          0.34f, 0.42f, 0.780f, 0.75f, oneWay: true,  useWideSprite: false),
                    new PlatformSpec("Floor_MidRightStep",     0.53f, 0.87f, 0.797f, 1.05f, oneWay: false, useWideSprite: true),
                    new PlatformSpec("Floor_FarRightStep",     0.85f, 1.00f, 0.696f, 1.05f, oneWay: false, useWideSprite: false),
                    new PlatformSpec("Plat_FarLeftHigh",       0.00f, 0.09f, 0.668f, 0.75f, oneWay: true,  useWideSprite: false),
                    new PlatformSpec("Plat_TerminalBridge",    0.63f, 0.85f, 0.649f, 0.75f, oneWay: true,  useWideSprite: false),
                    new PlatformSpec("Plat_FarRightBalcony",   0.90f, 1.00f, 0.380f, 0.75f, oneWay: true,  useWideSprite: false),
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

            // ZONE 5: Inner Citadel Command Hall
            new ZoneSpec
            {
                ZoneName = "Zone5_CommandHall",
                ImagePath = $"{RoomsArtFolder}/Room5_CommandHall.jpg",
                EntryFloorNormY = 0.819f,
                Platforms = new[]
                {
                    new PlatformSpec("Floor_MainHall",          0.00f, 1.00f, 0.819f, 1.10f, oneWay: false, useWideSprite: true),
                    new PlatformSpec("Plat_LeftBalcony",        0.00f, 0.22f, 0.436f, 0.80f, oneWay: true,  useWideSprite: false),
                    new PlatformSpec("Plat_LeftTerminal",       0.18f, 0.29f, 0.681f, 0.75f, oneWay: true,  useWideSprite: false),
                    new PlatformSpec("Plat_CenterReticle",      0.44f, 0.56f, 0.545f, 0.80f, oneWay: true,  useWideSprite: false),
                    new PlatformSpec("Plat_RightBalcony",       0.83f, 1.00f, 0.488f, 0.80f, oneWay: true,  useWideSprite: false),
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
            Sprite aegisLowerKiriSprite = ImportAndLoadBackgroundSprite(AegisLowerKiriAssetPath);
            Sprite aegisLowerTengahSprite = ImportAndLoadBackgroundSprite(AegisLowerTengahAssetPath);
            Sprite aegisLowerKananSprite = ImportAndLoadBackgroundSprite(AegisLowerKananAssetPath);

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

            // 1. Restore SampleScene (Room 1) with its original CitadelBackground + 6 platforms + transition to Room2
            var room1Scene = EditorSceneManager.OpenScene(Room1ScenePath, OpenSceneMode.Single);
            ConfigureRoom1Scene(room1Sprite, wideSprite, smallSprite);
            EditorSceneManager.MarkSceneDirty(room1Scene);
            EditorSceneManager.SaveScene(room1Scene);

            // 2. Clean up extra scenes (Room3..Room6) so ONLY SampleScene and Room2 exist
            foreach (string extraScene in ExtraScenesToRemove)
            {
                if (File.Exists(extraScene))
                {
                    AssetDatabase.DeleteAsset(extraScene);
                }
            }

            // 3. Ensure Room2.unity exists (clone from canonical SampleScene if missing)
            if (!File.Exists(Room2ScenePath))
            {
                EditorSceneManager.SaveScene(room1Scene, Room2ScenePath, saveAsCopy: true);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }

            // 4. Open Room2.unity and assemble the full connected map including Upper + Lower 3-panel Aegis Panoramas
            var room2Scene = EditorSceneManager.OpenScene(Room2ScenePath, OpenSceneMode.Single);
            ConfigureCombinedRoom2Scene(
                zoneSprites,
                corridorSprite,
                seamPillarSprite,
                new[] { aegisKiriSprite, aegisTengahSprite, aegisKananSprite },
                new[] { aegisLowerKiriSprite, aegisLowerTengahSprite, aegisLowerKananSprite },
                wideSprite,
                smallSprite
            );
            EditorSceneManager.MarkSceneDirty(room2Scene);
            EditorSceneManager.SaveScene(room2Scene);

            // 5. Register ONLY SampleScene & Room2 in Build Settings
            RegisterScenesInBuildSettings(new[] { Room1ScenePath, Room2ScenePath });
            AssetDatabase.SaveAssets();

            Debug.Log("<color=cyan><b>[Kernel Knight]</b> SUKSES! Room2 dirapikan: Panorama Atas 3-panel + Panorama Bawah 3-panel (Aegis_Lower_02), platform, dan kamera mulus siap!</color>");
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
            Sprite[] aegisLowerSprites,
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
            DestroyIfExists("Floor_Center");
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
            PlaceStandardZone(bgRoot.transform, arena.transform, Room2Zones[3], zoneSprites[3], cursorX, 0f, wideSprite, smallSprite, addLeftStep: false, addRightStep: false);
            cursorX += ZoneWidth;
            seamPositions.Add(cursorX);

            // 6. Corridor 4 -> 6: +159.36 .. +190.08
            PlaceCorridor(bgRoot.transform, arena.transform, "Corridor_4to6", corridorSprite, cursorX, wideSprite);
            cursorX += ZoneWidth;
            seamPositions.Add(cursorX);

            // 7. Zone 6 (Core Sanctum - Final Boss Arena): +190.08 .. +220.80
            PlaceStandardZone(bgRoot.transform, arena.transform, Room2Zones[5], zoneSprites[5], cursorX, 0f, wideSprite, smallSprite, addLeftStep: true, addRightStep: false);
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

            // === LOWER 3-PANEL UNDERGROUND PANORAMA (Aegis_Lower_02_1_Kiri + 2_Tengah + 3_Kanan) ===
            // Preserves user's +3.40 horizontal shift so Aegis_Lower_02_2_Tengah skylight beam sits directly under aegis_room_tengah's chasm!
            // Panels span x: 80.20 .. 132.04 (centers: 88.84, 106.12, 123.40), y: -25.92 .. -8.64
            float lowerCenterY = -ZoneHeight;                          // -17.28
            float lowerMinX = panoramaMinX + LowerPanelShiftX;         // +80.20
            float lowerTengahMinX = lowerMinX + AegisPanelWidth;       // +97.48
            float lowerKananMinX = lowerMinX + (AegisPanelWidth * 2f); // +114.76
            float lowerMaxX = lowerMinX + AegisPanoramaWidth;          // +132.04
            float lowerMinY = lowerCenterY - ZoneHalfHeight;           // -25.92
            {
                GameObject lowerBgGroup = new GameObject("Zone3_AegisLower_BG");
                lowerBgGroup.transform.SetParent(bgRoot.transform, false);

                string[] lpNames = { "Aegis_Lower_02_1_Kiri", "Aegis_Lower_02_2_Tengah", "Aegis_Lower_02_3_Kanan" };
                for (int p = 0; p < 3; p++)
                {
                    float pCenterX = lowerMinX + (p * AegisPanelWidth) + (AegisPanelWidth * 0.5f);
                    GameObject pGo = new GameObject(lpNames[p]);
                    pGo.transform.SetParent(lowerBgGroup.transform, false);
                    pGo.transform.localPosition = new Vector3(pCenterX, lowerCenterY, 0f);
                    pGo.transform.localRotation = Quaternion.identity;
                    pGo.transform.localScale = new Vector3(AegisPanelRenderScale, AegisPanelRenderScale, 1f);

                    var sr = pGo.AddComponent<SpriteRenderer>();
                    if (aegisLowerSprites != null && p < aegisLowerSprites.Length && aegisLowerSprites[p] != null)
                    {
                        sr.sprite = aegisLowerSprites[p];
                    }
                    sr.sortingOrder = -100;
                    sr.color = Color.white;
                    EditorUtility.SetDirty(pGo);
                }
                EditorUtility.SetDirty(lowerBgGroup);

                GameObject lowerArena = new GameObject("Zone3_AegisLower");
                lowerArena.transform.SetParent(arena.transform, false);

                // Continuous flat main floor across all 3 lower panels (x: 80.20 .. 132.04, 76.0% down -> topY = -21.77)
                AddCustomWidthPlatform(lowerArena.transform, "Lower_MainFloor", lowerMinX, AegisPanoramaWidth, 0.00f, 1.00f, 0.760f, 1.15f, oneWay: false, wideSprite, lowerCenterY);

                // Lower Kiri elevated platforms aligned to Aegis_Lower_02_1_Kiri (x: 80.20 .. 97.48)
                AddCustomWidthPlatform(lowerArena.transform, "LowerKiri_LeftHighPlat", lowerMinX, AegisPanelWidth, 0.17f, 0.53f, 0.391f, 0.75f, oneWay: true, smallSprite, lowerCenterY);
                AddCustomWidthPlatform(lowerArena.transform, "LowerKiri_RightMidPlat", lowerMinX, AegisPanelWidth, 0.60f, 0.87f, 0.486f, 0.75f, oneWay: true, smallSprite, lowerCenterY);

                // Lower Tengah climbing steps dead-center inside BOTH the upper chasm (103.32..108.25) AND lower skylight beam (106.12)
                AddCustomWidthPlatform(lowerArena.transform, "LowerTengah_ClimbLow", lowerTengahMinX, AegisPanelWidth, 0.39f, 0.57f, 0.500f, 0.75f, oneWay: true, smallSprite, lowerCenterY);
                AddCustomWidthPlatform(lowerArena.transform, "LowerTengah_ClimbMid", lowerTengahMinX, AegisPanelWidth, 0.39f, 0.57f, 0.250f, 0.75f, oneWay: true, smallSprite, lowerCenterY);
                AddCustomWidthPlatform(lowerArena.transform, "LowerTengah_ClimbHigh", lowerTengahMinX, AegisPanelWidth, 0.39f, 0.57f, 0.010f, 0.75f, oneWay: true, smallSprite, lowerCenterY);

                // Lower Kanan elevated platforms aligned to Aegis_Lower_02_3_Kanan (x: 114.76 .. 132.04)
                AddCustomWidthPlatform(lowerArena.transform, "LowerKanan_LeftMidPlat", lowerKananMinX, AegisPanelWidth, 0.14f, 0.33f, 0.486f, 0.75f, oneWay: true, smallSprite, lowerCenterY);
                AddCustomWidthPlatform(lowerArena.transform, "LowerKanan_RightHighDeck", lowerKananMinX, AegisPanelWidth, 0.41f, 1.00f, 0.365f, 0.85f, oneWay: true, wideSprite, lowerCenterY);

                // Side walls enclosing the shifted 3-panel underground hall (x: 80.20 .. 132.04)
                EnsureInvisibleCollider(lowerArena.transform, "Lower_WallLeft", new Vector3(lowerMinX - 0.3f, lowerCenterY, 0f), new Vector2(0.6f, ZoneHeight + 0.5f));
                EnsureInvisibleCollider(lowerArena.transform, "Lower_WallRight", new Vector3(lowerMaxX + 0.3f, lowerCenterY, 0f), new Vector2(0.6f, ZoneHeight + 0.5f));

                EditorUtility.SetDirty(lowerArena);
            }

            // World boundaries & exit back to Room 1 on far-left of Zone 1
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

            Vector3 startSpawnPos = new Vector3(totalMinX + (0.10f * ZoneWidth), ZoneMapY(Room2Zones[0].EntryFloorNormY) + 0.05f, 0f);
            EnsureSpawnPoint(transitions, "Spawn_FromLeft", startSpawnPos, facingDirection: 1);

            GameObject bit = FindPlayerObject();
            if (bit != null)
            {
                bit.transform.position = startSpawnPos;
                bit.transform.localScale = Vector3.one;
                EditorUtility.SetDirty(bit);
            }

            // Continuous camera following Bit smoothly across upper path AND seamlessly down into Zone3_AegisLower!
            float chasmDropMinX = tengahMinX + (0.46f * AegisPanelWidth); // ~102.03
            float chasmDropMaxX = tengahMinX + (0.89f * AegisPanelWidth); // ~109.46
            SetupCameraFollow(
                new Vector2(totalMinX, -ZoneHalfHeight),
                new Vector2(totalMaxX, ZoneHalfHeight),
                Room2CameraOrthoSize,
                hasLowerChamber: true,
                lowerMinX: lowerMinX,
                lowerMaxX: lowerMaxX,
                lowerMinY: lowerMinY,
                chasmDropMinX: chasmDropMinX,
                chasmDropMaxX: chasmDropMaxX
            );

            EditorUtility.SetDirty(bgRoot);
            EditorUtility.SetDirty(arena);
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
