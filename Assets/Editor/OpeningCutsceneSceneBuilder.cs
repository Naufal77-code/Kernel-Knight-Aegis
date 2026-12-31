#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KernelKnight.Environment;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace KernelKnight.Editor
{
    public static class OpeningCutsceneSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/OpeningCutscene.unity";
        private const string SceneName = "OpeningCutscene";
        private const string NextSceneName = "TutorialIntro";
        private const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        private static readonly string[] PanelAssetPaths =
        {
            "Assets/Art/Cutscenes/Opening/panel_01_aethel_os.png",
            "Assets/Art/Cutscenes/Opening/panel_02_the_breach_click.png",
            "Assets/Art/Cutscenes/Opening/panel_03_citadel_falls.png",
            "Assets/Art/Cutscenes/Opening/panel_04_bit_awakens.png",
            "Assets/Art/Cutscenes/Opening/panel_05_call_to_action.png"
        };

        // Visual design tokens (Dark Cyber-Gothic Cinema palette matching AEGIS)
        private static readonly Color VoidBlack = new Color(0.016f, 0.024f, 0.055f, 1f);
        private static readonly Color LetterboxBg = new Color(0.012f, 0.020f, 0.048f, 0.94f);
        private static readonly Color AccentCyan = new Color(0.24f, 0.88f, 1f, 1f);
        private static readonly Color TextPrimary = new Color(0.94f, 0.97f, 1f, 1f);
        private static readonly Color TextSecondary = new Color(0.66f, 0.82f, 0.94f, 1f);
        private static readonly Color SkipBgNormal = new Color(0.05f, 0.10f, 0.20f, 0.84f);
        private static readonly Color SkipBgHover = new Color(0.10f, 0.24f, 0.38f, 0.96f);
        private static readonly Color SkipBgPressed = new Color(0.16f, 0.36f, 0.52f, 1f);
        private static readonly Color ProgressTrackBg = new Color(0.12f, 0.20f, 0.30f, 0.45f);

        [InitializeOnLoadMethod]
        private static void EnsureSceneExistsOnLoad()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                    return;

                EnsurePanelSpritesImported();

                bool fileExists = File.Exists(ScenePath);
                bool inBuildSettings = EditorBuildSettings.scenes.Any(s => s.path == ScenePath);
                bool needsSpriteWiring = fileExists && SceneHasMissingArtworkSprites();

                if (!fileExists || needsSpriteWiring)
                {
                    if (EditorSceneManager.GetActiveScene().path == ScenePath)
                    {
                        if (BuildOpeningCutsceneSceneInActiveScene())
                        {
                            AddSceneToBuildSettings();
                            AssetDatabase.SaveAssets();
                            Debug.Log("<color=cyan><b>[OpeningCutscene]</b> Scene OpeningCutscene.unity diperbarui dengan ilustrasi terbaru.</color>");
                        }
                    }
                    else if (BuildOpeningCutsceneSceneAdditive())
                    {
                        AddSceneToBuildSettings();
                        AssetDatabase.SaveAssets();
                        Debug.Log("<color=cyan><b>[OpeningCutscene]</b> Scene OpeningCutscene.unity berhasil dibuat & didaftarkan ke Build Settings.</color>");
                    }
                }
                else if (!inBuildSettings)
                {
                    AddSceneToBuildSettings();
                    Debug.Log("<color=cyan><b>[OpeningCutscene]</b> Scene OpeningCutscene.unity ditambahkan ke Build Settings.</color>");
                }
            };
        }

        [MenuItem("Tools/Kernel Knight/Build Opening Cutscene Scene")]
        public static void MenuBuildAndOpenOpeningCutscene()
        {
            EnsurePanelSpritesImported();

            bool built = EditorSceneManager.GetActiveScene().path == ScenePath
                ? BuildOpeningCutsceneSceneInActiveScene()
                : BuildOpeningCutsceneSceneAdditive();

            if (!built)
                return;

            AddSceneToBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Debug.Log("<color=green><b>[OpeningCutscene]</b> Scene OpeningCutscene siap: MainMenu -> SelectProfile -> OpeningCutscene -> TutorialIntro -> Room1_AethelCitadel.</color>");
        }

        private static bool SceneHasMissingArtworkSprites()
        {
            try
            {
                bool anyArtOnDisk = PanelAssetPaths.Any(File.Exists);
                if (!anyArtOnDisk)
                    return false;

                string content = File.ReadAllText(ScenePath);
                return content.Contains("artwork: {fileID: 0}");
            }
            catch
            {
                return false;
            }
        }

        private static void EnsurePanelSpritesImported()
        {
            bool changed = false;
            for (int i = 0; i < PanelAssetPaths.Length; i++)
            {
                string path = PanelAssetPaths[i];
                if (!File.Exists(path))
                    continue;

                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                {
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                    importer = AssetImporter.GetAtPath(path) as TextureImporter;
                }

                if (importer == null)
                    continue;

                bool needsReimport = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    needsReimport = true;
                }
                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    needsReimport = true;
                }
                if (importer.maxTextureSize < 2048)
                {
                    importer.maxTextureSize = 2048;
                    needsReimport = true;
                }
                if (importer.wrapMode != TextureWrapMode.Clamp)
                {
                    importer.wrapMode = TextureWrapMode.Clamp;
                    needsReimport = true;
                }
                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    needsReimport = true;
                }

                if (needsReimport)
                {
                    importer.SaveAndReimport();
                    changed = true;
                }
            }

            if (changed)
                AssetDatabase.Refresh();
        }

        private static bool BuildOpeningCutsceneSceneInActiveScene()
        {
            Scene activeScene = EditorSceneManager.GetActiveScene();
            foreach (GameObject root in activeScene.GetRootGameObjects())
            {
                UnityEngine.Object.DestroyImmediate(root);
            }

            try
            {
                PopulateScene(activeScene);
                EditorSceneManager.MarkSceneDirty(activeScene);
                EditorSceneManager.SaveScene(activeScene, ScenePath);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[OpeningCutsceneSceneBuilder] Gagal memperbarui scene aktif: {ex.Message}\n{ex.StackTrace}");
                return false;
            }
        }

        private static bool BuildOpeningCutsceneSceneAdditive()
        {
            Scene cutsceneScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            cutsceneScene.name = SceneName;

            try
            {
                PopulateScene(cutsceneScene);
                EditorSceneManager.SaveScene(cutsceneScene, ScenePath);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[OpeningCutsceneSceneBuilder] Gagal membuat scene OpeningCutscene: {ex.Message}\n{ex.StackTrace}");
                return false;
            }
            finally
            {
                EditorSceneManager.CloseScene(cutsceneScene, true);
            }
        }

        private static void PopulateScene(Scene targetScene)
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (font == null)
                font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");

            // 1. Main Camera
            GameObject camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            Camera cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = VoidBlack;
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            SceneManager.MoveGameObjectToScene(camGo, targetScene);

            // 2. EventSystem (Input System package)
            GameObject esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            esGo.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            SceneManager.MoveGameObjectToScene(esGo, targetScene);

            // 3. Root Canvas (uGUI Screen Space Overlay, 1920x1080 Match 0.5)
            GameObject canvasGo = new GameObject(
                "OpeningCutsceneCanvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(UnityEngine.UI.CanvasScaler),
                typeof(UnityEngine.UI.GraphicRaycaster));
            SceneManager.MoveGameObjectToScene(canvasGo, targetScene);

            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            UnityEngine.UI.CanvasScaler scaler = canvasGo.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform canvasRect = canvasGo.GetComponent<RectTransform>();

            // 4. Backdrop
            UnityEngine.UI.Image backdrop = CreateStretchedImage("Backdrop", canvasRect, VoidBlack, raycastTarget: false);

            // 5. Masked Cinema Stage Viewport (between top and bottom letterbox, with subtle bleed under bars)
            GameObject stageGo = new GameObject("StageViewport", typeof(RectTransform), typeof(UnityEngine.UI.RectMask2D));
            stageGo.transform.SetParent(canvasRect, false);
            RectTransform stageRect = stageGo.GetComponent<RectTransform>();
            stageRect.anchorMin = Vector2.zero;
            stageRect.anchorMax = Vector2.one;
            stageRect.offsetMin = new Vector2(0f, 176f);
            stageRect.offsetMax = new Vector2(0f, -72f);

            // 16:9 EnvelopeParent container so artwork fills any aspect ratio cleanly while child layers freely animate Ken Burns scale/pan
            GameObject artFitGo = new GameObject("ArtStageFit", typeof(RectTransform), typeof(UnityEngine.UI.AspectRatioFitter));
            artFitGo.transform.SetParent(stageRect, false);
            RectTransform artFitRect = artFitGo.GetComponent<RectTransform>();
            artFitRect.anchorMin = Vector2.zero;
            artFitRect.anchorMax = Vector2.one;
            artFitRect.offsetMin = Vector2.zero;
            artFitRect.offsetMax = Vector2.zero;
            UnityEngine.UI.AspectRatioFitter stageFitter = artFitGo.GetComponent<UnityEngine.UI.AspectRatioFitter>();
            stageFitter.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.EnvelopeParent;
            stageFitter.aspectRatio = 16f / 9f;

            UnityEngine.UI.Image artLayerA = CreateArtLayer("ArtLayerA", artFitRect, Color.white);
            UnityEngine.UI.Image artLayerB = CreateArtLayer("ArtLayerB", artFitRect, new Color(1f, 1f, 1f, 0f));
            UnityEngine.UI.Image glitchRed = CreateArtLayer("GlitchRedLayer", artFitRect, new Color(1f, 0.16f, 0.48f, 0f));
            UnityEngine.UI.Image glitchCyan = CreateArtLayer("GlitchCyanLayer", artFitRect, new Color(0.18f, 0.94f, 1f, 0f));

            GameObject motesGo = new GameObject("AmbientMotes", typeof(RectTransform));
            motesGo.transform.SetParent(stageRect, false);
            RectTransform motesRect = motesGo.GetComponent<RectTransform>();
            motesRect.anchorMin = Vector2.zero;
            motesRect.anchorMax = Vector2.one;
            motesRect.offsetMin = Vector2.zero;
            motesRect.offsetMax = Vector2.zero;

            UnityEngine.UI.Image vignette = CreateStretchedImage("VignetteOverlay", stageRect, Color.clear, raycastTarget: false);
            UnityEngine.UI.Image scanlines = CreateStretchedImage("ScanlineOverlay", stageRect, Color.clear, raycastTarget: false);
            UnityEngine.UI.Image flash = CreateStretchedImage("FlashOverlay", stageRect, Color.clear, raycastTarget: false);

            // 6. Full-screen transparent click catcher (behind Top/Bottom buttons so clicks anywhere advance)
            GameObject clickCatcherGo = new GameObject("AdvanceClickArea", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            clickCatcherGo.transform.SetParent(canvasRect, false);
            RectTransform clickRect = clickCatcherGo.GetComponent<RectTransform>();
            clickRect.anchorMin = Vector2.zero;
            clickRect.anchorMax = Vector2.one;
            clickRect.offsetMin = Vector2.zero;
            clickRect.offsetMax = Vector2.zero;
            UnityEngine.UI.Image clickImg = clickCatcherGo.GetComponent<UnityEngine.UI.Image>();
            clickImg.color = new Color(0f, 0f, 0f, 0f);
            clickImg.raycastTarget = true;
            UnityEngine.UI.Button advanceClickArea = clickCatcherGo.GetComponent<UnityEngine.UI.Button>();
            advanceClickArea.transition = UnityEngine.UI.Selectable.Transition.None;
            advanceClickArea.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };

            // 7. Top Cinema Letterbox Bar (84px)
            GameObject topBarGo = new GameObject("TopLetterbox", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            topBarGo.transform.SetParent(canvasRect, false);
            RectTransform topRect = topBarGo.GetComponent<RectTransform>();
            topRect.anchorMin = new Vector2(0f, 1f);
            topRect.anchorMax = new Vector2(1f, 1f);
            topRect.pivot = new Vector2(0.5f, 1f);
            topRect.anchoredPosition = Vector2.zero;
            topRect.sizeDelta = new Vector2(0f, 84f);
            UnityEngine.UI.Image topBg = topBarGo.GetComponent<UnityEngine.UI.Image>();
            topBg.color = LetterboxBg;
            topBg.raycastTarget = false;

            // Thin subtle top divider hairline
            GameObject topLineGo = new GameObject("TopHairline", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            topLineGo.transform.SetParent(topRect, false);
            RectTransform topLineRect = topLineGo.GetComponent<RectTransform>();
            topLineRect.anchorMin = new Vector2(0f, 0f);
            topLineRect.anchorMax = new Vector2(1f, 0f);
            topLineRect.pivot = new Vector2(0.5f, 0f);
            topLineRect.sizeDelta = new Vector2(0f, 1.5f);
            UnityEngine.UI.Image topLineImg = topLineGo.GetComponent<UnityEngine.UI.Image>();
            topLineImg.color = new Color(0.24f, 0.88f, 1f, 0.22f);
            topLineImg.raycastTarget = false;

            TMP_Text chapterTagText = CreateText(
                "ChapterTagText",
                topRect,
                font,
                18f,
                AccentCyan,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineLeft);
            chapterTagText.characterSpacing = 5f;
            chapterTagText.rectTransform.anchorMin = new Vector2(0f, 0f);
            chapterTagText.rectTransform.anchorMax = new Vector2(0.75f, 1f);
            chapterTagText.rectTransform.offsetMin = new Vector2(48f, 0f);
            chapterTagText.rectTransform.offsetMax = new Vector2(-24f, 0f);
            chapterTagText.text = "AETHEL-OS // LOG 01 — KERAJAAN DIGITAL";

            // Skip Button Pill (top-right)
            UnityEngine.UI.Button skipButton = CreatePillButton(
                "SkipButton",
                topRect,
                font,
                "LEWATI  [ESC]",
                new Vector2(216f, 44f),
                new Vector2(-48f, 0f),
                anchorMin: new Vector2(1f, 0.5f),
                anchorMax: new Vector2(1f, 0.5f),
                pivot: new Vector2(1f, 0.5f));

            // 8. Bottom Cinema Letterbox Bar (204px)
            GameObject bottomBarGo = new GameObject("BottomLetterbox", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            bottomBarGo.transform.SetParent(canvasRect, false);
            RectTransform bottomRect = bottomBarGo.GetComponent<RectTransform>();
            bottomRect.anchorMin = new Vector2(0f, 0f);
            bottomRect.anchorMax = new Vector2(1f, 0f);
            bottomRect.pivot = new Vector2(0.5f, 0f);
            bottomRect.anchoredPosition = Vector2.zero;
            bottomRect.sizeDelta = new Vector2(0f, 204f);
            UnityEngine.UI.Image bottomBg = bottomBarGo.GetComponent<UnityEngine.UI.Image>();
            bottomBg.color = LetterboxBg;
            bottomBg.raycastTarget = false;

            // Dynamic mood-colored hairline along top edge of bottom bar
            GameObject accentLineGo = new GameObject("BottomAccentLine", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            accentLineGo.transform.SetParent(bottomRect, false);
            RectTransform accentLineRect = accentLineGo.GetComponent<RectTransform>();
            accentLineRect.anchorMin = new Vector2(0f, 1f);
            accentLineRect.anchorMax = new Vector2(1f, 1f);
            accentLineRect.pivot = new Vector2(0.5f, 1f);
            accentLineRect.anchoredPosition = Vector2.zero;
            accentLineRect.sizeDelta = new Vector2(0f, 2.5f);
            UnityEngine.UI.Image bottomAccentLine = accentLineGo.GetComponent<UnityEngine.UI.Image>();
            bottomAccentLine.color = AccentCyan;
            bottomAccentLine.raycastTarget = false;

            // Auto-advance progress track right beneath the accent line
            GameObject trackGo = new GameObject("ProgressTrack", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            trackGo.transform.SetParent(bottomRect, false);
            RectTransform trackRect = trackGo.GetComponent<RectTransform>();
            trackRect.anchorMin = new Vector2(0f, 1f);
            trackRect.anchorMax = new Vector2(1f, 1f);
            trackRect.pivot = new Vector2(0.5f, 1f);
            trackRect.anchoredPosition = new Vector2(0f, -2.5f);
            trackRect.sizeDelta = new Vector2(0f, 3f);
            UnityEngine.UI.Image trackBg = trackGo.GetComponent<UnityEngine.UI.Image>();
            trackBg.color = ProgressTrackBg;
            trackBg.raycastTarget = false;

            GameObject fillGo = new GameObject("ProgressFill", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            fillGo.transform.SetParent(trackRect, false);
            RectTransform fillRect = fillGo.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = new Vector2(0f, 1f);
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            UnityEngine.UI.Image progressFill = fillGo.GetComponent<UnityEngine.UI.Image>();
            progressFill.color = AccentCyan;
            progressFill.raycastTarget = false;

            // Narrative Subtitle Text (centered, generous margins, strong contrast)
            TMP_Text subtitleText = CreateText(
                "SubtitleText",
                bottomRect,
                font,
                30f,
                TextPrimary,
                FontStyles.Normal,
                TextAlignmentOptions.Center);
            subtitleText.textWrappingMode = TextWrappingModes.Normal;
            subtitleText.lineSpacing = 12f;
            subtitleText.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            subtitleText.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            subtitleText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            subtitleText.rectTransform.anchoredPosition = new Vector2(0f, 14f);
            subtitleText.rectTransform.sizeDelta = new Vector2(1460f, 112f);

            // Slide Progress Pips (bottom-left)
            GameObject pipsGo = new GameObject("SlidePipsContainer", typeof(RectTransform), typeof(UnityEngine.UI.HorizontalLayoutGroup));
            pipsGo.transform.SetParent(bottomRect, false);
            RectTransform pipsRect = pipsGo.GetComponent<RectTransform>();
            pipsRect.anchorMin = new Vector2(0f, 0f);
            pipsRect.anchorMax = new Vector2(0f, 0f);
            pipsRect.pivot = new Vector2(0f, 0f);
            pipsRect.anchoredPosition = new Vector2(48f, 24f);
            pipsRect.sizeDelta = new Vector2(300f, 16f);
            UnityEngine.UI.HorizontalLayoutGroup pipsHlg = pipsGo.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            pipsHlg.childAlignment = TextAnchor.MiddleLeft;
            pipsHlg.spacing = 10f;
            pipsHlg.childControlWidth = true;
            pipsHlg.childControlHeight = true;
            pipsHlg.childForceExpandWidth = false;
            pipsHlg.childForceExpandHeight = false;

            // Continue Button (bottom-right)
            GameObject continueGo = new GameObject("ContinueButton", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            continueGo.transform.SetParent(bottomRect, false);
            RectTransform continueRect = continueGo.GetComponent<RectTransform>();
            continueRect.anchorMin = new Vector2(1f, 0f);
            continueRect.anchorMax = new Vector2(1f, 0f);
            continueRect.pivot = new Vector2(1f, 0f);
            continueRect.anchoredPosition = new Vector2(-48f, 14f);
            continueRect.sizeDelta = new Vector2(320f, 38f);
            UnityEngine.UI.Image continueBg = continueGo.GetComponent<UnityEngine.UI.Image>();
            continueBg.color = new Color(0f, 0f, 0f, 0f);
            continueBg.raycastTarget = true;
            UnityEngine.UI.Button continueButton = continueGo.GetComponent<UnityEngine.UI.Button>();
            continueButton.transition = UnityEngine.UI.Selectable.Transition.None;
            continueButton.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };

            TMP_Text continueLabel = CreateText(
                "ContinueLabelText",
                continueRect,
                font,
                18f,
                TextSecondary,
                FontStyles.Bold,
                TextAlignmentOptions.MidlineRight);
            continueLabel.characterSpacing = 4f;
            continueLabel.rectTransform.anchorMin = Vector2.zero;
            continueLabel.rectTransform.anchorMax = Vector2.one;
            continueLabel.rectTransform.offsetMin = Vector2.zero;
            continueLabel.rectTransform.offsetMax = Vector2.zero;
            continueLabel.text = "LANJUT  [SPASI / KLIK]";

            // 9. Fade Curtain (top-most black veil for silky fade-in / fade-out)
            UnityEngine.UI.Image fadeCurtain = CreateStretchedImage("FadeCurtain", canvasRect, Color.black, raycastTarget: false);

            // 10. Prepare 5 default slides & wire artwork sprites
            List<CutsceneSlideData> slides = OpeningCutsceneController.CreateDefaultSlides();
            for (int i = 0; i < slides.Count && i < PanelAssetPaths.Length; i++)
            {
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PanelAssetPaths[i]);
                slides[i].artwork = sprite;
                if (sprite == null)
                {
                    Debug.LogWarning($"[OpeningCutsceneSceneBuilder] Sprite belum ditemukan di '{PanelAssetPaths[i]}'.");
                }
            }

            // Preview first slide in Scene View so designers see the art immediately
            if (slides.Count > 0 && slides[0].artwork != null)
            {
                artLayerA.sprite = slides[0].artwork;
            }

            // 11. Controller GameObject
            GameObject controllerGo = new GameObject("OpeningCutsceneController");
            SceneManager.MoveGameObjectToScene(controllerGo, targetScene);
            OpeningCutsceneController controller = controllerGo.AddComponent<OpeningCutsceneController>();
            controller.ConfigureReferences(
                stageRect,
                artLayerA,
                artLayerB,
                glitchRed,
                glitchCyan,
                vignette,
                scanlines,
                flash,
                bottomAccentLine,
                progressFill,
                fadeCurtain,
                motesRect,
                pipsRect,
                chapterTagText,
                subtitleText,
                continueLabel,
                advanceClickArea,
                continueButton,
                skipButton,
                slides,
                NextSceneName);

            // Keep backdrop cleanly behind everything
            backdrop.transform.SetAsFirstSibling();
        }

        private static UnityEngine.UI.Image CreateStretchedImage(string name, RectTransform parent, Color color, bool raycastTarget)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            UnityEngine.UI.Image img = go.GetComponent<UnityEngine.UI.Image>();
            img.color = color;
            img.raycastTarget = raycastTarget;
            return img;
        }

        private static UnityEngine.UI.Image CreateArtLayer(string name, RectTransform parent, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            UnityEngine.UI.Image img = go.GetComponent<UnityEngine.UI.Image>();
            img.color = color;
            img.preserveAspect = false;
            img.raycastTarget = false;

            return img;
        }

        private static TMP_Text CreateText(
            string name,
            RectTransform parent,
            TMP_FontAsset font,
            float fontSize,
            Color color,
            FontStyles style,
            TextAlignmentOptions alignment)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            TextMeshProUGUI txt = go.GetComponent<TextMeshProUGUI>();
            if (font != null) txt.font = font;
            txt.fontSize = fontSize;
            txt.color = color;
            txt.fontStyle = style;
            txt.alignment = alignment;
            txt.raycastTarget = false;
            return txt;
        }

        private static UnityEngine.UI.Button CreatePillButton(
            string name,
            RectTransform parent,
            TMP_FontAsset font,
            string label,
            Vector2 size,
            Vector2 anchoredPos,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot)
        {
            GameObject btnGo = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button), typeof(UnityEngine.UI.Outline));
            btnGo.transform.SetParent(parent, false);
            RectTransform rt = btnGo.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            UnityEngine.UI.Image bg = btnGo.GetComponent<UnityEngine.UI.Image>();
            bg.color = SkipBgNormal;
            bg.raycastTarget = true;

            UnityEngine.UI.Outline outline = btnGo.GetComponent<UnityEngine.UI.Outline>();
            outline.effectColor = new Color(0.24f, 0.88f, 1f, 0.50f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            UnityEngine.UI.Button button = btnGo.GetComponent<UnityEngine.UI.Button>();
            button.targetGraphic = bg;
            button.transition = UnityEngine.UI.Selectable.Transition.ColorTint;
            button.colors = new UnityEngine.UI.ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1.35f, 1.45f, 1.55f, 1f),
                pressedColor = SkipBgPressed,
                selectedColor = SkipBgHover,
                disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.5f),
                colorMultiplier = 1f,
                fadeDuration = 0.14f
            };
            button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };

            TMP_Text txt = CreateText("Label", rt, font, 17f, TextPrimary, FontStyles.Bold, TextAlignmentOptions.Center);
            txt.characterSpacing = 3f;
            txt.text = label;
            txt.rectTransform.anchorMin = Vector2.zero;
            txt.rectTransform.anchorMax = Vector2.one;
            txt.rectTransform.offsetMin = Vector2.zero;
            txt.rectTransform.offsetMax = Vector2.zero;

            return button;
        }

        private static void AddSceneToBuildSettings()
        {
            EditorBuildSettingsScene[] existing = EditorBuildSettings.scenes;
            if (existing.Any(s => s.path == ScenePath))
                return;

            EditorBuildSettingsScene entry = new EditorBuildSettingsScene(ScenePath, true);
            int insertIndex = Array.FindIndex(existing, s => s.path == "Assets/Scenes/SelectProfile.unity") + 1;
            if (insertIndex <= 0 || insertIndex > existing.Length)
                insertIndex = Math.Min(2, existing.Length);

            EditorBuildSettingsScene[] updated = new EditorBuildSettingsScene[existing.Length + 1];
            Array.Copy(existing, 0, updated, 0, insertIndex);
            updated[insertIndex] = entry;
            Array.Copy(existing, insertIndex, updated, insertIndex + 1, existing.Length - insertIndex);
            EditorBuildSettings.scenes = updated;
        }
    }
}
#endif
