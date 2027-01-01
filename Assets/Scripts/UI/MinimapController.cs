using System;
using System.Collections.Generic;
using KernelKnight.Environment;
using KernelKnight.Player;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace KernelKnight.UI
{
    /// <summary>
    /// Persistent Screen Space Overlay Metroidvania minimap toggled with [TAB] in gameplay scenes.
    /// Shows the interconnected Aethel-OS rooms, connectors, visited state, checkpoint terminals,
    /// and a live pulsing marker tracking Bit's exact world position inside the current room.
    /// </summary>
    public sealed class MinimapController : MonoBehaviour
    {
        private const string MainMenuSceneName = "MainMenu";
        private const string SelectProfileSceneName = "SelectProfile";
        private const string OpeningCutsceneSceneName = "OpeningCutscene";
        private const string TutorialIntroSceneName = "TutorialIntro";
        private const string DefaultTmpFontResourcePath = "Fonts & Materials/LiberationSans SDF";
        private const string VisitedRoomsPrefPrefix = "KernelKnight_VisitedRooms_Slot";

        private const float FadeSpeed = 8.5f;

        // AEGIS MainMenu / PauseMenu crystalline neon palette
        private static readonly Color PanelBackdrop = new Color(0.015f, 0.032f, 0.095f, 0.90f);
        private static readonly Color ViewportBg = new Color(0.010f, 0.020f, 0.062f, 0.94f);
        private static readonly Color AccentCyan = new Color(0.24f, 0.88f, 1f, 1f);
        private static readonly Color AccentCyanDim = new Color(0.20f, 0.70f, 0.88f, 0.48f);
        private static readonly Color AccentMagenta = new Color(0.80f, 0.36f, 1f, 1f);
        private static readonly Color CheckpointGreen = new Color(0.32f, 1f, 0.68f, 1f);
        private static readonly Color TextPrimary = new Color(0.90f, 0.96f, 1f, 1f);
        private static readonly Color TextSecondary = new Color(0.60f, 0.78f, 0.94f, 1f);

        private static readonly Color RoomActiveFill = new Color(0.09f, 0.34f, 0.56f, 0.92f);
        private static readonly Color RoomVisitedFill = new Color(0.05f, 0.16f, 0.32f, 0.86f);
        private static readonly Color RoomUnvisitedFill = new Color(0.025f, 0.055f, 0.13f, 0.62f);
        private static readonly Color RoomVisitedBorder = new Color(0.24f, 0.68f, 0.88f, 0.72f);
        private static readonly Color RoomUnvisitedBorder = new Color(0.22f, 0.36f, 0.55f, 0.36f);
        private static readonly Color ConnectorColor = new Color(0.24f, 0.82f, 1f, 0.65f);
        private static readonly Color ConnectorDimColor = new Color(0.22f, 0.42f, 0.60f, 0.32f);

        private sealed class MapRoomRect
        {
            public Vector2 MapMin;
            public Vector2 MapMax;
            public Vector2 WorldMin;
            public Vector2 WorldMax;
            public bool IsBossArea;
            public Image FillImage;
            public Image BorderImage;
        }

        private sealed class MapRoomDef
        {
            public string SceneName;
            public string DisplayName;
            public Vector2 MapMin;
            public Vector2 MapMax;
            public Vector2 WorldMin;
            public Vector2 WorldMax;
            public MapRoomRect[] SubRects;
        }

        private sealed class MapConnectorDef
        {
            public string FromScene;
            public string ToScene;
            public Vector2 Start;
            public Vector2 End;
            public Image Image;
        }

        private sealed class RoomVisual
        {
            public MapRoomDef Def;
            public readonly List<MapRoomRect> Rects = new List<MapRoomRect>(3);
        }

        public static MinimapController Instance { get; private set; }
        public static bool IsOpen { get; private set; }

        // Interconnected world graph matching SetupBackgroundTool.cs coordinates (Y-up in map space)
        private static readonly MapRoomDef[] RoomDefs =
        {
            new MapRoomDef
            {
                SceneName = "Room1_AethelCitadel",
                DisplayName = "AETHEL CITADEL",
                MapMin = new Vector2(0f, 22f),
                MapMax = new Vector2(52.31f, 39.28f),
                WorldMin = new Vector2(0f, -8.64f),
                WorldMax = new Vector2(52.31f, 8.64f)
            },
            new MapRoomDef
            {
                SceneName = "Cavern1_Ethereal",
                DisplayName = "ETHEREAL CAVERN",
                MapMin = new Vector2(0f, 0f),
                MapMax = new Vector2(51.74f, 17.28f),
                WorldMin = new Vector2(0f, -8.64f),
                WorldMax = new Vector2(51.74f, 8.64f)
            },
            new MapRoomDef
            {
                SceneName = "Cavern2_GothicArena",
                DisplayName = "GOTHIC CRYSTAL ARENA",
                MapMin = new Vector2(55.5f, 0f),
                MapMax = new Vector2(107.24f, 17.28f),
                WorldMin = new Vector2(0f, -8.64f),
                WorldMax = new Vector2(51.74f, 8.64f)
            },
            new MapRoomDef
            {
                SceneName = "IntroDialogue",
                DisplayName = "CATHEDRAL GATE",
                MapMin = new Vector2(111f, 1.5f),
                MapMax = new Vector2(131f, 15.78f),
                WorldMin = new Vector2(-12f, -6.5f),
                WorldMax = new Vector2(12f, 6.5f)
            },
            new MapRoomDef
            {
                SceneName = "Room2",
                DisplayName = "FIREWALL SPIRE",
                MapMin = new Vector2(134.8f, 0f),
                MapMax = new Vector2(274.95f, 17.28f),
                WorldMin = new Vector2(0f, -8.64f),
                WorldMax = new Vector2(140.15f, 8.64f)
            },
            new MapRoomDef
            {
                SceneName = "Room3_Underground",
                DisplayName = "DEEP CACHE CATACOMBS",
                MapMin = new Vector2(204.1f, -22f),
                MapMax = new Vector2(327.22f, -4.72f),
                WorldMin = new Vector2(0f, -8.64f),
                WorldMax = new Vector2(123.12f, 8.64f)
            },
            new MapRoomDef
            {
                SceneName = "Room4_DeepUnderground",
                DisplayName = "CORE KERNEL",
                MapMin = new Vector2(159f, -52f),
                MapMax = new Vector2(292.49f, -26.73f),
                WorldMin = new Vector2(0f, -16.63f),
                WorldMax = new Vector2(133.49f, 8.64f),
                SubRects = new[]
                {
                    // Post-Boss chamber
                    new MapRoomRect
                    {
                        MapMin = new Vector2(159f, -52f),
                        MapMax = new Vector2(180.17f, -40.09f),
                        WorldMin = new Vector2(0f, -16.63f),
                        WorldMax = new Vector2(21.17f, -4.73f)
                    },
                    // Boss Arena (taller vertical shaft)
                    new MapRoomRect
                    {
                        MapMin = new Vector2(180.17f, -52f),
                        MapMax = new Vector2(206.09f, -26.73f),
                        WorldMin = new Vector2(21.17f, -16.63f),
                        WorldMax = new Vector2(47.09f, 8.64f),
                        IsBossArea = true
                    },
                    // Deep Underground Corridor (panels 01..05)
                    new MapRoomRect
                    {
                        MapMin = new Vector2(206.09f, -44.01f),
                        MapMax = new Vector2(292.49f, -26.73f),
                        WorldMin = new Vector2(47.09f, -8.64f),
                        WorldMax = new Vector2(133.49f, 8.64f)
                    }
                }
            }
        };

        private static readonly MapConnectorDef[] ConnectorDefs =
        {
            // Room1 cracked hole <-> Cavern1 skylight
            new MapConnectorDef
            {
                FromScene = "Room1_AethelCitadel",
                ToScene = "Cavern1_Ethereal",
                Start = new Vector2(19.65f, 22f),
                End = new Vector2(19.65f, 17.28f)
            },
            // Cavern1 <-> Cavern2
            new MapConnectorDef
            {
                FromScene = "Cavern1_Ethereal",
                ToScene = "Cavern2_GothicArena",
                Start = new Vector2(51.74f, 8.64f),
                End = new Vector2(55.5f, 8.64f)
            },
            // Cavern2 <-> IntroDialogue
            new MapConnectorDef
            {
                FromScene = "Cavern2_GothicArena",
                ToScene = "IntroDialogue",
                Start = new Vector2(107.24f, 8.64f),
                End = new Vector2(111f, 8.64f)
            },
            // IntroDialogue <-> Room2
            new MapConnectorDef
            {
                FromScene = "IntroDialogue",
                ToScene = "Room2",
                Start = new Vector2(131f, 8.64f),
                End = new Vector2(134.8f, 8.64f)
            },
            // Room2 chasm <-> Room3 skylight
            new MapConnectorDef
            {
                FromScene = "Room2",
                ToScene = "Room3_Underground",
                Start = new Vector2(230.02f, 0f),
                End = new Vector2(230.02f, -4.72f)
            },
            // Room3 trench <-> Room4 entry shaft
            new MapConnectorDef
            {
                FromScene = "Room3_Underground",
                ToScene = "Room4_DeepUnderground",
                Start = new Vector2(288.86f, -22f),
                End = new Vector2(288.86f, -26.73f)
            }
        };

        private readonly HashSet<string> visitedScenes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, RoomVisual> roomVisuals = new Dictionary<string, RoomVisual>(StringComparer.OrdinalIgnoreCase);
        private readonly List<RectTransform> checkpointMarkers = new List<RectTransform>(8);

        private Canvas rootCanvas;
        private CanvasGroup mapOverlayGroup;
        private GameObject mapOverlayObject;
        private GameObject miniHintBadge;
        private RectTransform mapContentRect;
        private RectTransform playerMarker;
        private RectTransform playerPulseRing;
        private Image playerPulseImage;
        private RectTransform playerFacingArrow;
        private TMP_Text locationLabel;
        private TMP_Text coordLabel;
        private TMP_Text activeRoomTag;
        private TMP_FontAsset uiFont;

        private string currentSceneName = string.Empty;
        private bool isGameplayScene;
        private float targetAlpha;
        private float mapScale = 1f;
        private Vector2 mapOrigin;
        private Vector2 activeWorldMin;
        private Vector2 activeWorldMax;
        private bool hasCustomActiveBounds;
        private int lastLoadedSlot = -1;

        private Transform cachedPlayerTransform;
        private PlayerController cachedPlayerController;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            Instance = null;
            IsOpen = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void BootstrapOnLoad()
        {
            EnsureInstance();
        }

        public static MinimapController EnsureInstance()
        {
            if (Instance != null)
                return Instance;

            GameObject go = new GameObject("MinimapManager");
            Instance = go.AddComponent<MinimapController>();
            DontDestroyOnLoad(go);
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            uiFont = Resources.Load<TMP_FontAsset>(DefaultTmpFontResourcePath);
            BuildUiHierarchy();

            SceneManager.sceneLoaded += HandleSceneLoaded;
            RefreshForScene(SceneManager.GetActiveScene().name);
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            IsOpen = false;
            if (Instance == this)
                Instance = null;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            RefreshForScene(scene.name);
        }

        private void RefreshForScene(string sceneName)
        {
            currentSceneName = sceneName ?? string.Empty;
            cachedPlayerTransform = null;
            cachedPlayerController = null;
            hasCustomActiveBounds = false;

            isGameplayScene = !string.IsNullOrWhiteSpace(currentSceneName) &&
                              !string.Equals(currentSceneName, MainMenuSceneName, StringComparison.OrdinalIgnoreCase) &&
                              !string.Equals(currentSceneName, SelectProfileSceneName, StringComparison.OrdinalIgnoreCase) &&
                              !string.Equals(currentSceneName, OpeningCutsceneSceneName, StringComparison.OrdinalIgnoreCase) &&
                              !string.Equals(currentSceneName, TutorialIntroSceneName, StringComparison.OrdinalIgnoreCase);

            SetOpenImmediate(false);

            if (miniHintBadge != null)
                miniHintBadge.SetActive(isGameplayScene);

            if (!isGameplayScene)
                return;

            LoadVisitedRoomsIfSlotChanged();
            MarkSceneVisited(currentSceneName);
            ResolveDynamicBoundsIfNeeded();
            RebuildCheckpointMarkers();
            RefreshRoomVisualStates();
            UpdateHeaderLabels();
        }

        private void Update()
        {
            if (!isGameplayScene)
                return;

            if (PauseMenuController.IsPaused || InventoryMenuController.IsOpen)
            {
                if (IsOpen) SetOpenImmediate(false);
                if (miniHintBadge != null && miniHintBadge.activeSelf) miniHintBadge.SetActive(false);
                return;
            }

            if (miniHintBadge != null)
            {
                bool showHint = !IsOpen && !SceneTransitionManager.IsTransitioning;
                if (miniHintBadge.activeSelf != showHint)
                    miniHintBadge.SetActive(showHint);
            }

            if (!SceneTransitionManager.IsTransitioning && WasTabPressedThisFrame())
            {
                ToggleMinimap();
            }

            if (mapOverlayGroup != null && mapOverlayObject != null && mapOverlayObject.activeSelf)
            {
                mapOverlayGroup.alpha = Mathf.MoveTowards(mapOverlayGroup.alpha, targetAlpha, Time.unscaledDeltaTime * FadeSpeed);
                if (targetAlpha <= 0f && mapOverlayGroup.alpha <= 0.01f)
                {
                    mapOverlayObject.SetActive(false);
                }
            }

            if (IsOpen || (mapOverlayObject != null && mapOverlayObject.activeSelf))
            {
                UpdatePlayerMarker();
            }
        }

        public static void CloseIfOpen()
        {
            if (Instance != null && IsOpen)
            {
                Instance.SetOpenImmediate(false);
            }
        }

        public void ToggleMinimap()
        {
            if (!isGameplayScene || PauseMenuController.IsPaused || InventoryMenuController.IsOpen || SceneTransitionManager.IsTransitioning)
                return;

            bool nextOpen = !IsOpen;
            IsOpen = nextOpen;
            targetAlpha = nextOpen ? 1f : 0f;

            if (nextOpen)
            {
                LoadVisitedRoomsIfSlotChanged();
                MarkSceneVisited(currentSceneName);
                ResolveDynamicBoundsIfNeeded();
                RebuildCheckpointMarkers();
                RefreshRoomVisualStates();
                UpdateHeaderLabels();
                if (mapOverlayObject != null)
                    mapOverlayObject.SetActive(true);
                UpdatePlayerMarker();
                AudioManager.Instance?.PlayButtonClick();
            }
        }

        private void SetOpenImmediate(bool open)
        {
            IsOpen = open;
            targetAlpha = open ? 1f : 0f;
            if (mapOverlayGroup != null)
                mapOverlayGroup.alpha = targetAlpha;
            if (mapOverlayObject != null)
                mapOverlayObject.SetActive(open);
        }

        private static bool WasTabPressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.tabKey.wasPressedThisFrame)
                return true;
            for (int i = 0; i < Gamepad.all.Count; i++)
            {
                Gamepad pad = Gamepad.all[i];
                if (pad != null && pad.added && pad.selectButton.wasPressedThisFrame)
                    return true;
            }
            return false;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Tab);
#else
            return false;
#endif
        }

        private void ResolvePlayerReference()
        {
            if (cachedPlayerTransform != null)
                return;

            GameObject player = GameObject.FindWithTag("Player");
            if (player != null)
            {
                cachedPlayerTransform = player.transform;
                cachedPlayerController = player.GetComponent<PlayerController>();
            }
        }

        private void ResolveDynamicBoundsIfNeeded()
        {
            if (string.Equals(currentSceneName, "IntroDialogue", StringComparison.OrdinalIgnoreCase))
            {
                GameObject bg = GameObject.Find("Cathedral Background");
                SpriteRenderer sr = bg != null ? bg.GetComponent<SpriteRenderer>() : null;
                if (sr != null && sr.sprite != null)
                {
                    Bounds b = sr.bounds;
                    activeWorldMin = new Vector2(b.min.x, b.min.y);
                    activeWorldMax = new Vector2(b.max.x, b.max.y);
                    hasCustomActiveBounds = true;
                }
            }
        }

        private void UpdateHeaderLabels()
        {
            if (locationLabel == null)
                return;

            string loc = ProfileSaveSystem.GetLocationForScene(currentSceneName);
            if (string.IsNullOrWhiteSpace(loc) && roomVisuals.TryGetValue(currentSceneName, out RoomVisual visual))
                loc = visual.Def.DisplayName;

            locationLabel.text = string.IsNullOrWhiteSpace(loc) ? currentSceneName.ToUpperInvariant() : loc.ToUpperInvariant();
        }

        private void RefreshRoomVisualStates()
        {
            foreach (var kvp in roomVisuals)
            {
                RoomVisual rv = kvp.Value;
                bool isCurrent = string.Equals(rv.Def.SceneName, currentSceneName, StringComparison.OrdinalIgnoreCase);
                bool isVisited = isCurrent || visitedScenes.Contains(rv.Def.SceneName);

                for (int i = 0; i < rv.Rects.Count; i++)
                {
                    MapRoomRect rect = rv.Rects[i];
                    if (rect.FillImage != null)
                    {
                        if (isCurrent)
                            rect.FillImage.color = rect.IsBossArea ? new Color(0.24f, 0.14f, 0.42f, 0.94f) : RoomActiveFill;
                        else if (isVisited)
                            rect.FillImage.color = rect.IsBossArea ? new Color(0.16f, 0.08f, 0.28f, 0.86f) : RoomVisitedFill;
                        else
                            rect.FillImage.color = RoomUnvisitedFill;
                    }

                    if (rect.BorderImage != null)
                    {
                        if (isCurrent)
                            rect.BorderImage.color = rect.IsBossArea ? AccentMagenta : AccentCyan;
                        else if (isVisited)
                            rect.BorderImage.color = rect.IsBossArea ? new Color(0.72f, 0.34f, 0.90f, 0.72f) : RoomVisitedBorder;
                        else
                            rect.BorderImage.color = RoomUnvisitedBorder;
                    }
                }
            }

            for (int i = 0; i < builtConnectors.Count; i++)
            {
                MapConnectorDef conn = builtConnectors[i];
                if (conn.Image == null) continue;
                bool lit = visitedScenes.Contains(conn.FromScene) || visitedScenes.Contains(conn.ToScene);
                conn.Image.color = lit ? ConnectorColor : ConnectorDimColor;
            }
        }

        private void UpdatePlayerMarker()
        {
            if (playerMarker == null)
                return;

            ResolvePlayerReference();
            if (cachedPlayerTransform == null || !roomVisuals.TryGetValue(currentSceneName, out RoomVisual rv))
            {
                playerMarker.gameObject.SetActive(false);
                if (activeRoomTag != null) activeRoomTag.gameObject.SetActive(false);
                if (coordLabel != null) coordLabel.text = "POS: --";
                return;
            }

            Vector3 p = cachedPlayerTransform.position;
            Vector2 wMin = hasCustomActiveBounds ? activeWorldMin : rv.Def.WorldMin;
            Vector2 wMax = hasCustomActiveBounds ? activeWorldMax : rv.Def.WorldMax;

            float tx = Mathf.InverseLerp(wMin.x, wMax.x, p.x);
            float ty = Mathf.InverseLerp(wMin.y, wMax.y, p.y);
            Vector2 mapPos = new Vector2(
                Mathf.Lerp(rv.Def.MapMin.x, rv.Def.MapMax.x, tx),
                Mathf.Lerp(rv.Def.MapMin.y, rv.Def.MapMax.y, ty));

            Vector2 uiPos = MapToLocalUi(mapPos);
            playerMarker.gameObject.SetActive(true);
            playerMarker.anchoredPosition = uiPos;

            // Facing chevron points left or right based on Bit's actual facing direction
            if (playerFacingArrow != null)
            {
                int facing = cachedPlayerController != null ? cachedPlayerController.FacingDirection : 1;
                playerFacingArrow.localRotation = Quaternion.Euler(0f, 0f, facing >= 0 ? 0f : 180f);
                playerFacingArrow.anchoredPosition = new Vector2(facing >= 0 ? 11f : -11f, 0f);
            }

            // Soft radar pulse ring around Bit's marker
            if (playerPulseRing != null && playerPulseImage != null)
            {
                float t = Mathf.Repeat(Time.unscaledTime * 1.45f, 1f);
                float scale = Mathf.Lerp(0.8f, 2.5f, t);
                playerPulseRing.localScale = new Vector3(scale, scale, 1f);
                Color c = AccentCyan;
                c.a = Mathf.Lerp(0.85f, 0f, t);
                playerPulseImage.color = c;
            }

            // Small "YOU" indicator anchored cleanly above the current room block
            if (activeRoomTag != null)
            {
                activeRoomTag.gameObject.SetActive(true);
                Vector2 topCenter = MapToLocalUi(new Vector2((rv.Def.MapMin.x + rv.Def.MapMax.x) * 0.5f, rv.Def.MapMax.y));
                activeRoomTag.rectTransform.anchoredPosition = topCenter + new Vector2(0f, 14f);
                activeRoomTag.text = rv.Def.DisplayName;
            }

            if (coordLabel != null)
            {
                coordLabel.text = $"POS  X:{p.x:F1}   Y:{p.y:F1}";
            }
        }

        private void RebuildCheckpointMarkers()
        {
            for (int i = 0; i < checkpointMarkers.Count; i++)
            {
                if (checkpointMarkers[i] != null)
                    Destroy(checkpointMarkers[i].gameObject);
            }
            checkpointMarkers.Clear();

            if (mapContentRect == null || !roomVisuals.TryGetValue(currentSceneName, out RoomVisual rv))
                return;

            CheckpointTerminal[] terminals = FindObjectsByType<CheckpointTerminal>(FindObjectsSortMode.None);
            if (terminals == null || terminals.Length == 0)
                return;

            Vector2 wMin = hasCustomActiveBounds ? activeWorldMin : rv.Def.WorldMin;
            Vector2 wMax = hasCustomActiveBounds ? activeWorldMax : rv.Def.WorldMax;

            for (int i = 0; i < terminals.Length; i++)
            {
                CheckpointTerminal term = terminals[i];
                if (term == null) continue;

                Vector3 pos = term.transform.position;
                float tx = Mathf.InverseLerp(wMin.x, wMax.x, pos.x);
                float ty = Mathf.InverseLerp(wMin.y, wMax.y, pos.y);
                Vector2 mapPos = new Vector2(
                    Mathf.Lerp(rv.Def.MapMin.x, rv.Def.MapMax.x, tx),
                    Mathf.Lerp(rv.Def.MapMin.y, rv.Def.MapMax.y, ty));

                GameObject dotGo = new GameObject($"CP_{term.name}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                dotGo.transform.SetParent(mapContentRect, false);
                RectTransform rect = dotGo.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(9f, 9f);
                rect.localRotation = Quaternion.Euler(0f, 0f, 45f);
                rect.anchoredPosition = MapToLocalUi(mapPos);

                Image img = dotGo.GetComponent<Image>();
                img.color = CheckpointGreen;
                img.raycastTarget = false;

                checkpointMarkers.Add(rect);
            }

            if (playerMarker != null)
                playerMarker.SetAsLastSibling();
        }

        private void LoadVisitedRoomsIfSlotChanged()
        {
            int slot = ProfileSaveSystem.ActiveSlot;
            if (slot == lastLoadedSlot)
                return;

            lastLoadedSlot = slot;
            visitedScenes.Clear();

            string raw = PlayerPrefs.GetString(VisitedRoomsPrefPrefix + slot, string.Empty);
            if (string.IsNullOrWhiteSpace(raw))
                return;

            string[] parts = raw.Split(',');
            for (int i = 0; i < parts.Length; i++)
            {
                if (!string.IsNullOrWhiteSpace(parts[i]))
                    visitedScenes.Add(parts[i].Trim());
            }
        }

        private void MarkSceneVisited(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
                return;

            if (!visitedScenes.Add(sceneName))
                return;

            int slot = ProfileSaveSystem.ActiveSlot;
            string serialized = string.Join(",", visitedScenes);
            PlayerPrefs.SetString(VisitedRoomsPrefPrefix + slot, serialized);
            PlayerPrefs.Save();
        }

        private readonly List<MapConnectorDef> builtConnectors = new List<MapConnectorDef>(8);

        private Vector2 MapToLocalUi(Vector2 mapPos)
        {
            return (mapPos - mapOrigin) * mapScale;
        }

        private void BuildUiHierarchy()
        {
            GameObject canvasGo = new GameObject("Minimap Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            rootCanvas = canvasGo.GetComponent<Canvas>();
            rootCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            rootCanvas.sortingOrder = 35;

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            BuildHintBadge(canvasGo.transform);
            BuildMapOverlay(canvasGo.transform);
        }

        private void BuildHintBadge(Transform parent)
        {
            miniHintBadge = new GameObject("Minimap Hint Badge", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            miniHintBadge.transform.SetParent(parent, false);
            RectTransform rect = miniHintBadge.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-24f, -86f);
            rect.sizeDelta = new Vector2(128f, 34f);

            Image bg = miniHintBadge.GetComponent<Image>();
            bg.color = new Color(0.02f, 0.05f, 0.14f, 0.72f);
            bg.raycastTarget = false;

            TMP_Text txt = CreateText("Hint Text", miniHintBadge.transform, 14f, AccentCyan, FontStyles.Bold, TextAlignmentOptions.Center);
            StretchFull(txt.rectTransform);
            txt.text = "[TAB]  MAP";
            txt.characterSpacing = 3f;

            miniHintBadge.SetActive(false);
        }

        private void BuildMapOverlay(Transform parent)
        {
            mapOverlayObject = new GameObject("Minimap Overlay", typeof(RectTransform), typeof(CanvasGroup));
            mapOverlayObject.transform.SetParent(parent, false);
            RectTransform overlayRect = mapOverlayObject.GetComponent<RectTransform>();
            StretchFull(overlayRect);

            mapOverlayGroup = mapOverlayObject.GetComponent<CanvasGroup>();
            mapOverlayGroup.alpha = 0f;
            mapOverlayGroup.interactable = false;
            mapOverlayGroup.blocksRaycasts = false;

            // Main centered holographic card
            GameObject borderGo = new GameObject("Map Panel Border", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            borderGo.transform.SetParent(mapOverlayObject.transform, false);
            RectTransform borderRect = borderGo.GetComponent<RectTransform>();
            borderRect.anchorMin = new Vector2(0.5f, 0.5f);
            borderRect.anchorMax = new Vector2(0.5f, 0.5f);
            borderRect.pivot = new Vector2(0.5f, 0.5f);
            borderRect.sizeDelta = new Vector2(1180f, 560f);
            Image borderImg = borderGo.GetComponent<Image>();
            borderImg.color = AccentCyanDim;
            borderImg.raycastTarget = false;

            GameObject panelGo = new GameObject("Map Panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panelGo.transform.SetParent(borderGo.transform, false);
            RectTransform panelRect = panelGo.GetComponent<RectTransform>();
            StretchFull(panelRect, 2f);
            Image panelImg = panelGo.GetComponent<Image>();
            panelImg.color = PanelBackdrop;
            panelImg.raycastTarget = false;

            // Header title & current location
            TMP_Text headerTitle = CreateText("Header Title", panelGo.transform, 16f, TextSecondary, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            headerTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
            headerTitle.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            headerTitle.rectTransform.pivot = new Vector2(0f, 1f);
            headerTitle.rectTransform.anchoredPosition = new Vector2(28f, -18f);
            headerTitle.rectTransform.sizeDelta = new Vector2(400f, 26f);
            headerTitle.text = "AEGIS  SECTOR  MAP";
            headerTitle.characterSpacing = 6f;

            locationLabel = CreateText("Location Label", panelGo.transform, 28f, AccentCyan, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            locationLabel.rectTransform.anchorMin = new Vector2(0f, 1f);
            locationLabel.rectTransform.anchorMax = new Vector2(0.65f, 1f);
            locationLabel.rectTransform.pivot = new Vector2(0f, 1f);
            locationLabel.rectTransform.anchoredPosition = new Vector2(28f, -42f);
            locationLabel.rectTransform.sizeDelta = new Vector2(680f, 38f);
            locationLabel.text = "AETHEL CITADEL";

            coordLabel = CreateText("Coord Label", panelGo.transform, 16f, TextSecondary, FontStyles.Normal, TextAlignmentOptions.MidlineRight);
            coordLabel.rectTransform.anchorMin = new Vector2(1f, 1f);
            coordLabel.rectTransform.anchorMax = new Vector2(1f, 1f);
            coordLabel.rectTransform.pivot = new Vector2(1f, 1f);
            coordLabel.rectTransform.anchoredPosition = new Vector2(-28f, -38f);
            coordLabel.rectTransform.sizeDelta = new Vector2(320f, 30f);
            coordLabel.text = "POS  X:0.0   Y:0.0";
            coordLabel.characterSpacing = 2f;

            // Inner map viewport
            GameObject viewportGo = new GameObject("Map Viewport", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(RectMask2D));
            viewportGo.transform.SetParent(panelGo.transform, false);
            RectTransform vpRect = viewportGo.GetComponent<RectTransform>();
            vpRect.anchorMin = new Vector2(0f, 0f);
            vpRect.anchorMax = new Vector2(1f, 1f);
            vpRect.offsetMin = new Vector2(26f, 54f);
            vpRect.offsetMax = new Vector2(-26f, -90f);
            Image vpImg = viewportGo.GetComponent<Image>();
            vpImg.color = ViewportBg;
            vpImg.raycastTarget = false;

            // Content root centered inside viewport
            GameObject contentGo = new GameObject("Map Content", typeof(RectTransform));
            contentGo.transform.SetParent(viewportGo.transform, false);
            mapContentRect = contentGo.GetComponent<RectTransform>();
            mapContentRect.anchorMin = new Vector2(0.5f, 0.5f);
            mapContentRect.anchorMax = new Vector2(0.5f, 0.5f);
            mapContentRect.pivot = new Vector2(0.5f, 0.5f);
            mapContentRect.sizeDelta = new Vector2(1060f, 380f);

            ComputeMapFitTransform(1060f, 360f);
            BuildConnectors(mapContentRect);
            BuildRoomRects(mapContentRect);
            BuildActiveRoomTag(mapContentRect);
            BuildPlayerMarker(mapContentRect);

            // Footer legend (pure UI shapes to avoid missing font glyphs) & close hint
            BuildFooterLegend(panelGo.transform);

            TMP_Text closeHint = CreateText("Close Hint", panelGo.transform, 14f, AccentCyan, FontStyles.Bold, TextAlignmentOptions.MidlineRight);
            closeHint.rectTransform.anchorMin = new Vector2(1f, 0f);
            closeHint.rectTransform.anchorMax = new Vector2(1f, 0f);
            closeHint.rectTransform.pivot = new Vector2(1f, 0f);
            closeHint.rectTransform.anchoredPosition = new Vector2(-28f, 14f);
            closeHint.rectTransform.sizeDelta = new Vector2(220f, 28f);
            closeHint.text = "[TAB]  TUTUP";
            closeHint.characterSpacing = 3f;

            mapOverlayObject.SetActive(false);
        }

        private void ComputeMapFitTransform(float maxWidth, float maxHeight)
        {
            Vector2 totalMin = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 totalMax = new Vector2(float.MinValue, float.MinValue);

            for (int i = 0; i < RoomDefs.Length; i++)
            {
                totalMin = Vector2.Min(totalMin, RoomDefs[i].MapMin);
                totalMax = Vector2.Max(totalMax, RoomDefs[i].MapMax);
            }

            Vector2 span = totalMax - totalMin;
            float sx = maxWidth / Mathf.Max(1f, span.x);
            float sy = maxHeight / Mathf.Max(1f, span.y);
            mapScale = Mathf.Min(sx, sy);
            mapOrigin = (totalMin + totalMax) * 0.5f;
        }

        private void BuildConnectors(Transform parent)
        {
            builtConnectors.Clear();
            const float thickness = 4f;

            for (int i = 0; i < ConnectorDefs.Length; i++)
            {
                MapConnectorDef def = ConnectorDefs[i];
                Vector2 a = MapToLocalUi(def.Start);
                Vector2 b = MapToLocalUi(def.End);
                Vector2 mid = (a + b) * 0.5f;
                Vector2 delta = b - a;
                bool isVertical = Mathf.Abs(delta.y) > Mathf.Abs(delta.x);

                GameObject go = new GameObject($"Conn_{def.FromScene}_{def.ToScene}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                go.transform.SetParent(parent, false);
                RectTransform rect = go.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = mid;
                rect.sizeDelta = isVertical
                    ? new Vector2(thickness, Mathf.Max(thickness, Mathf.Abs(delta.y) + 2f))
                    : new Vector2(Mathf.Max(thickness, Mathf.Abs(delta.x) + 2f), thickness);

                Image img = go.GetComponent<Image>();
                img.color = ConnectorDimColor;
                img.raycastTarget = false;

                def.Image = img;
                builtConnectors.Add(def);
            }
        }

        private void BuildRoomRects(Transform parent)
        {
            roomVisuals.Clear();

            for (int i = 0; i < RoomDefs.Length; i++)
            {
                MapRoomDef def = RoomDefs[i];
                RoomVisual visual = new RoomVisual { Def = def };

                MapRoomRect[] rects = (def.SubRects != null && def.SubRects.Length > 0)
                    ? def.SubRects
                    : new[]
                    {
                        new MapRoomRect
                        {
                            MapMin = def.MapMin,
                            MapMax = def.MapMax,
                            WorldMin = def.WorldMin,
                            WorldMax = def.WorldMax
                        }
                    };

                for (int r = 0; r < rects.Length; r++)
                {
                    MapRoomRect mr = rects[r];
                    Vector2 minUi = MapToLocalUi(mr.MapMin);
                    Vector2 maxUi = MapToLocalUi(mr.MapMax);
                    Vector2 size = maxUi - minUi;
                    Vector2 center = (minUi + maxUi) * 0.5f;

                    GameObject borderGo = new GameObject($"Room_{def.SceneName}_{r}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    borderGo.transform.SetParent(parent, false);
                    RectTransform borderRect = borderGo.GetComponent<RectTransform>();
                    borderRect.anchorMin = new Vector2(0.5f, 0.5f);
                    borderRect.anchorMax = new Vector2(0.5f, 0.5f);
                    borderRect.pivot = new Vector2(0.5f, 0.5f);
                    borderRect.anchoredPosition = center;
                    borderRect.sizeDelta = size;
                    Image borderImg = borderGo.GetComponent<Image>();
                    borderImg.color = RoomUnvisitedBorder;
                    borderImg.raycastTarget = false;

                    GameObject fillGo = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    fillGo.transform.SetParent(borderGo.transform, false);
                    RectTransform fillRect = fillGo.GetComponent<RectTransform>();
                    StretchFull(fillRect, 2f);
                    Image fillImg = fillGo.GetComponent<Image>();
                    fillImg.color = RoomUnvisitedFill;
                    fillImg.raycastTarget = false;

                    mr.BorderImage = borderImg;
                    mr.FillImage = fillImg;
                    visual.Rects.Add(mr);
                }

                roomVisuals[def.SceneName] = visual;
            }
        }

        private void BuildActiveRoomTag(Transform parent)
        {
            activeRoomTag = CreateText("Active Room Tag", parent, 11f, TextPrimary, FontStyles.Bold, TextAlignmentOptions.Center);
            RectTransform rect = activeRoomTag.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(260f, 20f);
            activeRoomTag.characterSpacing = 2f;
            activeRoomTag.gameObject.SetActive(false);
        }

        private void BuildPlayerMarker(Transform parent)
        {
            GameObject markerGo = new GameObject("Bit Marker", typeof(RectTransform));
            markerGo.transform.SetParent(parent, false);
            playerMarker = markerGo.GetComponent<RectTransform>();
            playerMarker.anchorMin = new Vector2(0.5f, 0.5f);
            playerMarker.anchorMax = new Vector2(0.5f, 0.5f);
            playerMarker.pivot = new Vector2(0.5f, 0.5f);
            playerMarker.sizeDelta = new Vector2(18f, 18f);

            // Outer pulsing diamond ring
            GameObject pulseGo = new GameObject("Pulse Ring", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            pulseGo.transform.SetParent(playerMarker, false);
            playerPulseRing = pulseGo.GetComponent<RectTransform>();
            playerPulseRing.anchorMin = new Vector2(0.5f, 0.5f);
            playerPulseRing.anchorMax = new Vector2(0.5f, 0.5f);
            playerPulseRing.pivot = new Vector2(0.5f, 0.5f);
            playerPulseRing.sizeDelta = new Vector2(12f, 12f);
            playerPulseRing.localRotation = Quaternion.Euler(0f, 0f, 45f);
            playerPulseImage = pulseGo.GetComponent<Image>();
            playerPulseImage.color = AccentCyan;
            playerPulseImage.raycastTarget = false;

            // Inner glowing diamond core
            GameObject coreGo = new GameObject("Core", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            coreGo.transform.SetParent(playerMarker, false);
            RectTransform coreRect = coreGo.GetComponent<RectTransform>();
            coreRect.anchorMin = new Vector2(0.5f, 0.5f);
            coreRect.anchorMax = new Vector2(0.5f, 0.5f);
            coreRect.pivot = new Vector2(0.5f, 0.5f);
            coreRect.sizeDelta = new Vector2(10f, 10f);
            coreRect.localRotation = Quaternion.Euler(0f, 0f, 45f);
            Image coreImg = coreGo.GetComponent<Image>();
            coreImg.color = Color.white;
            coreImg.raycastTarget = false;

            // Pure-UI chevron facing indicator (zero font glyph dependency)
            GameObject arrowGo = new GameObject("Facing Arrow", typeof(RectTransform));
            arrowGo.transform.SetParent(playerMarker, false);
            playerFacingArrow = arrowGo.GetComponent<RectTransform>();
            playerFacingArrow.anchorMin = new Vector2(0.5f, 0.5f);
            playerFacingArrow.anchorMax = new Vector2(0.5f, 0.5f);
            playerFacingArrow.pivot = new Vector2(0.5f, 0.5f);
            playerFacingArrow.sizeDelta = new Vector2(8f, 10f);

            GameObject upperBar = new GameObject("BarUp", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            upperBar.transform.SetParent(arrowGo.transform, false);
            RectTransform uRect = upperBar.GetComponent<RectTransform>();
            uRect.sizeDelta = new Vector2(6f, 2f);
            uRect.anchoredPosition = new Vector2(0f, 2f);
            uRect.localRotation = Quaternion.Euler(0f, 0f, -45f);
            Image uImg = upperBar.GetComponent<Image>();
            uImg.color = AccentCyan;
            uImg.raycastTarget = false;

            GameObject lowerBar = new GameObject("BarDown", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            lowerBar.transform.SetParent(arrowGo.transform, false);
            RectTransform lRect = lowerBar.GetComponent<RectTransform>();
            lRect.sizeDelta = new Vector2(6f, 2f);
            lRect.anchoredPosition = new Vector2(0f, -2f);
            lRect.localRotation = Quaternion.Euler(0f, 0f, 45f);
            Image lImg = lowerBar.GetComponent<Image>();
            lImg.color = AccentCyan;
            lImg.raycastTarget = false;

            playerMarker.gameObject.SetActive(false);
        }

        private void BuildFooterLegend(Transform parent)
        {
            GameObject rowGo = new GameObject("Legend Row", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            rowGo.transform.SetParent(parent, false);
            RectTransform rowRect = rowGo.GetComponent<RectTransform>();
            rowRect.anchorMin = new Vector2(0f, 0f);
            rowRect.anchorMax = new Vector2(0.76f, 0f);
            rowRect.pivot = new Vector2(0f, 0f);
            rowRect.anchoredPosition = new Vector2(28f, 14f);
            rowRect.sizeDelta = new Vector2(780f, 28f);

            HorizontalLayoutGroup hlg = rowGo.GetComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.spacing = 8f;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            AddLegendItem(rowGo.transform, Color.white, true, "BIT (POSISI)", 118f);
            AddLegendItem(rowGo.transform, CheckpointGreen, true, "TERMINAL", 96f);
            AddLegendItem(rowGo.transform, RoomActiveFill, false, "TERJELAJAHI", 112f, AccentCyan);
            AddLegendItem(rowGo.transform, new Color(0.24f, 0.14f, 0.42f, 1f), false, "CORE / BOSS", 118f, AccentMagenta);
        }

        private void AddLegendItem(Transform parent, Color fillColor, bool diamond, string text, float textWidth, Color? borderColor = null)
        {
            GameObject swatchWrap = new GameObject($"Swatch_{text}", typeof(RectTransform));
            swatchWrap.transform.SetParent(parent, false);
            swatchWrap.GetComponent<RectTransform>().sizeDelta = new Vector2(14f, 14f);

            GameObject swatch = new GameObject("Box", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            swatch.transform.SetParent(swatchWrap.transform, false);
            RectTransform sr = swatch.GetComponent<RectTransform>();
            sr.anchorMin = new Vector2(0.5f, 0.5f);
            sr.anchorMax = new Vector2(0.5f, 0.5f);
            sr.pivot = new Vector2(0.5f, 0.5f);
            sr.sizeDelta = diamond ? new Vector2(9f, 9f) : new Vector2(11f, 11f);
            if (diamond) sr.localRotation = Quaternion.Euler(0f, 0f, 45f);
            Image simg = swatch.GetComponent<Image>();
            simg.color = borderColor ?? fillColor;
            simg.raycastTarget = false;

            if (borderColor.HasValue)
            {
                GameObject inner = new GameObject("Inner", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                inner.transform.SetParent(swatch.transform, false);
                StretchFull(inner.GetComponent<RectTransform>(), 1.5f);
                Image iimg = inner.GetComponent<Image>();
                iimg.color = fillColor;
                iimg.raycastTarget = false;
            }

            TMP_Text lbl = CreateText($"Lbl_{text}", parent, 13f, TextSecondary, FontStyles.Normal, TextAlignmentOptions.MidlineLeft);
            lbl.rectTransform.sizeDelta = new Vector2(textWidth, 24f);
            lbl.text = text;
        }

        private TMP_Text CreateText(string name, Transform parent, float fontSize, Color color, FontStyles style, TextAlignmentOptions alignment)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            if (uiFont != null) tmp.font = uiFont;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.fontStyle = style;
            tmp.alignment = alignment;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void StretchFull(RectTransform rect, float inset = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }
    }
}
