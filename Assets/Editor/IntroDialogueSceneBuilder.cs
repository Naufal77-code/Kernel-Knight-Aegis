using System;
using System.Linq;
using KernelKnight.Environment;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class IntroDialogueSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/IntroDialogue.unity";
    private const string PlayerSourceScenePath = "Assets/Scenes/Room1_AethelCitadel.unity";
    private const string NextGameplayScenePath = "Assets/Scenes/Room2.unity";
    private const string NextGameplaySceneName = "Room2";
    private const string PreviousSceneName = "Cavern2_GothicArena";
    private const string ArtFolder = "Assets/Art/DialogueIntro/";
    private const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
    private const string NextGameplaySpawnId = "FromLeft";
    private const string PreviousReturnSpawnId = "FromIntro";
    private const string FromCavern2SpawnId = "FromCavern2";
    private const string ReturnSpawnId = "FromRoom2";
    private const float IntroBitWorldScale = 0.62f;
    private const float OldAdminWorldScale = 0.26f;
    private const float OldAdminVerticalOffset = -0.1f;

    [InitializeOnLoadMethod]
    private static void RegisterSceneViewAlignment()
    {
        EditorSceneManager.sceneOpened -= OnSceneOpened;
        EditorSceneManager.sceneOpened += OnSceneOpened;
    }

    [MenuItem("Tools/Kernel Knight/Build Intro Dialogue Scene")]
    public static void BuildAndWireIntroDialogue()
    {
        if (!BuildIntroDialogueSceneAsset())
            return;

        EnsureGameplaySpawnPoint();
        AddSceneToBuildSettings();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        Debug.Log("Intro dialogue scene created and connected: Cavern2_GothicArena <-> IntroDialogue <-> Room2.");
    }

    public static bool BuildIntroDialogueSceneAsset()
    {
        ImportDialogueArt();

        Sprite background = LoadSprite("CathedralDialogueBackground.png");
        Sprite bitFrame = LoadSprite("BitDialogueFrame.png");
        Sprite oldAdminFrame = LoadSprite("OldAdminDialogueFrame.png");
        Sprite questionBubble = LoadSprite("DialogueQuestionBubble.png");
        Sprite oldAdminIdle = LoadSprite("OldAdminIdle1.png");
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

        if (background == null || bitFrame == null || oldAdminFrame == null ||
            questionBubble == null || oldAdminIdle == null || font == null)
        {
            Debug.LogError("Intro dialogue assets or the TMP font could not be loaded.");
            return false;
        }

        BuildDialogueScene(background, bitFrame, oldAdminFrame, questionBubble, oldAdminIdle, font);
        return true;
    }

    [MenuItem("Tools/Kernel Knight/Align Scene View to Game Camera")]
    public static void AlignSceneViewToGameCamera()
    {
        GameObject cameraObject = GameObject.FindGameObjectWithTag("MainCamera");
        Camera camera = cameraObject != null ? cameraObject.GetComponent<Camera>() : null;
        SceneView sceneView = SceneView.lastActiveSceneView;

        if (camera == null)
        {
            Debug.LogError("The active scene does not have a Main Camera.");
            return;
        }

        if (sceneView == null)
        {
            Debug.LogWarning("Open the Scene view before aligning it to the Game camera.");
            return;
        }

        Vector3 forward = camera.transform.forward;
        if (Mathf.Abs(forward.z) < Mathf.Epsilon)
        {
            Debug.LogError("The Main Camera is parallel to the dialogue scene's 2D plane.");
            return;
        }

        float distanceToScenePlane = -camera.transform.position.z / forward.z;
        Vector3 focusPoint = camera.transform.position + forward * distanceToScenePlane;
        float sceneViewSize = camera.orthographicSize;
        if (camera.orthographic)
        {
            float sceneAspect = sceneView.camera.aspect;
            if (sceneAspect <= Mathf.Epsilon)
            {
                Debug.LogError("The Scene view has an invalid aspect ratio.");
                return;
            }

            sceneViewSize *= camera.aspect / sceneAspect;
        }

        sceneView.LookAt(focusPoint, camera.transform.rotation, sceneViewSize, camera.orthographic);
        sceneView.Repaint();
    }

    private static void OnSceneOpened(Scene scene, OpenSceneMode mode)
    {
        if (scene.name == "IntroDialogue")
            EditorApplication.delayCall += AlignSceneViewToGameCamera;
    }

    private static void ImportDialogueArt()
    {
        string[] filenames =
        {
            "CathedralDialogueBackground.png",
            "BitDialogueFrame.png",
            "OldAdminDialogueFrame.png",
            "DialogueQuestionBubble.png",
            "OldAdminIdle1.png"
        };

        foreach (string filename in filenames)
        {
            string path = ArtFolder + filename;
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
                continue;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 4096;
            importer.SaveAndReimport();
        }
    }

    private static Sprite LoadSprite(string filename)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(ArtFolder + filename);
    }

    private static void BuildDialogueScene(
        Sprite backgroundSprite,
        Sprite bitFrameSprite,
        Sprite oldAdminFrameSprite,
        Sprite questionBubbleSprite,
        Sprite oldAdminIdle,
        TMP_FontAsset font)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        scene.name = "IntroDialogue";

        GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = new Vector3(0f, 0f, -10f);
        Camera camera = cameraObject.GetComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black;
        camera.orthographic = true;
        camera.orthographicSize = backgroundSprite.bounds.extents.y;

        GameObject backgroundObject = new GameObject("Cathedral Background", typeof(SpriteRenderer));
        backgroundObject.transform.position = new Vector3(0f, 0f, 1f);
        SpriteRenderer backgroundRenderer = backgroundObject.GetComponent<SpriteRenderer>();
        backgroundRenderer.sprite = backgroundSprite;
        backgroundRenderer.sortingOrder = -100;

        GameObject player = CreateIntroPlayer(scene);
        player.transform.localScale = Vector3.one * IntroBitWorldScale;
        float floorY = -backgroundSprite.bounds.extents.y + backgroundSprite.bounds.size.y * 0.315f;
        player.transform.position = new Vector3(-backgroundSprite.bounds.extents.x * 0.62f, floorY + 0.02f, 0f);
        RoomTransitionTrigger gameplayExit = CreateIntroArena(backgroundSprite, floorY);

        SpriteRenderer playerRenderer = player.GetComponent<SpriteRenderer>();
        if (playerRenderer == null)
            throw new InvalidOperationException("The Room1_AethelCitadel Player has no SpriteRenderer.");

        GameObject oldAdminObject = new GameObject("Old Admin", typeof(SpriteRenderer));
        SpriteRenderer oldAdminRenderer = oldAdminObject.GetComponent<SpriteRenderer>();
        oldAdminRenderer.sprite = oldAdminIdle;
        oldAdminRenderer.flipX = true;
        oldAdminRenderer.sortingLayerID = playerRenderer.sortingLayerID;
        oldAdminRenderer.sortingOrder = playerRenderer.sortingOrder - 1;
        oldAdminObject.transform.localScale = Vector3.one * OldAdminWorldScale;
        oldAdminObject.transform.position = new Vector3(
            backgroundSprite.bounds.extents.x * 0.46f,
            floorY + oldAdminRenderer.bounds.extents.y + OldAdminVerticalOffset,
            player.transform.position.z);

        KernelKnight.Player.PlayerHealthController playerHealth =
            player.GetComponent<KernelKnight.Player.PlayerHealthController>();
        if (playerHealth != null)
        {
            SerializedObject health = new SerializedObject(playerHealth);
            health.FindProperty("showDebugHUD").boolValue = false;
            health.FindProperty("restoreSavedPositionFromProfile").boolValue = false;
            health.ApplyModifiedPropertiesWithoutUndo();
        }

        KernelKnight.Player.PlayerInputHandler playerInput =
            player.GetComponent<KernelKnight.Player.PlayerInputHandler>();
        if (playerInput == null)
            throw new InvalidOperationException("The intro player has no input handler.");

        SerializedObject input = new SerializedObject(playerInput);
        input.FindProperty("movementOnlyControls").boolValue = true;
        input.ApplyModifiedPropertiesWithoutUndo();

        GameObject canvasObject = new GameObject(
            "Intro Dialogue Canvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 0;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject eventSystemObject = new GameObject(
            "EventSystem",
            typeof(EventSystem),
            typeof(InputSystemUIInputModule));
        eventSystemObject.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

        Image bitDialoguePanel = CreateImage("Bit Dialogue Frame", canvasObject.transform, bitFrameSprite,
            new Vector2(0f, 0.04f), new Vector2(0.5f, 0.34f), Vector2.zero, Vector2.zero, true);
        Image oldAdminDialoguePanel = CreateImage("Old Admin Dialogue Frame", canvasObject.transform, oldAdminFrameSprite,
            new Vector2(0.5f, 0.04f), new Vector2(1f, 0.34f), Vector2.zero, Vector2.zero, true);
        bitDialoguePanel.raycastTarget = true;
        oldAdminDialoguePanel.raycastTarget = true;
        bitDialoguePanel.gameObject.SetActive(false);
        oldAdminDialoguePanel.gameObject.SetActive(false);

        Image bubbleImage = CreatePositionedImage(
            "Old Admin Question Bubble", canvasObject.transform, questionBubbleSprite,
            new Vector2(0.5f, 0.5f), new Vector2(88f, 88f));
        Button questionButton = bubbleImage.gameObject.AddComponent<Button>();
        questionButton.targetGraphic = bubbleImage;
        questionButton.transition = Selectable.Transition.None;
        questionButton.navigation = new Navigation { mode = Navigation.Mode.None };
        bubbleImage.raycastTarget = true;
        bubbleImage.gameObject.SetActive(false);

        TMP_Text bitText = CreateText("Bit Dialogue Text", bitDialoguePanel.transform, font,
            new Vector2(0.23f, 0.16f), new Vector2(0.9f, 0.76f), 30f, TextAlignmentOptions.MidlineLeft);
        TMP_Text oldAdminText = CreateText("Old Admin Dialogue Text", oldAdminDialoguePanel.transform, font,
            new Vector2(0.08f, 0.16f), new Vector2(0.73f, 0.76f), 30f, TextAlignmentOptions.MidlineLeft);
        bitText.fontSizeMin = 24f;
        oldAdminText.fontSizeMin = 24f;

        Button continueButton = CreateContinueButton(canvasObject.transform, font, out TMP_Text continueText);
        IntroDialogueController controller = canvasObject.AddComponent<IntroDialogueController>();
        controller.Configure(
            player.transform,
            oldAdminRenderer,
            bitDialoguePanel,
            oldAdminDialoguePanel,
            bubbleImage.gameObject,
            bitText,
            oldAdminText,
            continueText,
            continueButton,
            gameplayExit);

        EditorSceneManager.SaveScene(scene, ScenePath);
    }

    private static GameObject CreateIntroPlayer(Scene introScene)
    {
        Scene gameplayScene = EditorSceneManager.OpenScene(PlayerSourceScenePath, OpenSceneMode.Additive);
        try
        {
            GameObject sourcePlayer = gameplayScene.GetRootGameObjects()
                .FirstOrDefault(gameObject => gameObject.CompareTag("Player"));
            if (sourcePlayer == null)
            {
                throw new InvalidOperationException("Room1_AethelCitadel has no root GameObject tagged Player.");
            }

            GameObject player = UnityEngine.Object.Instantiate(sourcePlayer);
            player.name = "Bit";
            SceneManager.MoveGameObjectToScene(player, introScene);
            return player;
        }
        finally
        {
            EditorSceneManager.CloseScene(gameplayScene, true);
        }
    }

    private static RoomTransitionTrigger CreateIntroArena(Sprite backgroundSprite, float floorY)
    {
        float halfWidth = backgroundSprite.bounds.extents.x - 0.4f;
        RoomTransitionTrigger gameplayExit = null;

        GameObject ground = new GameObject("Intro Ground", typeof(BoxCollider2D));
        ground.transform.position = new Vector3(0f, floorY - 0.25f, 0f);
        ground.GetComponent<BoxCollider2D>().size = new Vector2((halfWidth + 2f) * 2f, 0.5f);

        // Arrival spawn from Cavern2_GothicArena (left entry, facing Old Admin on the right)
        GameObject cavernSpawnObject = new GameObject("Spawn_FromCavern2");
        cavernSpawnObject.transform.position = new Vector3(-backgroundSprite.bounds.extents.x * 0.62f, floorY + 0.02f, 0f);
        cavernSpawnObject.AddComponent<RoomSpawnPoint>().Configure(FromCavern2SpawnId, 1);

        // Return spawn when backtracking from Room2 (right side, facing left)
        GameObject returnSpawnObject = new GameObject("Spawn_FromRoom2");
        returnSpawnObject.transform.position = new Vector3(halfWidth - 1.5f, floorY + 0.02f, 0f);
        returnSpawnObject.AddComponent<RoomSpawnPoint>().Configure(ReturnSpawnId, -1);

        for (int direction = -1; direction <= 1; direction += 2)
        {
            bool isRightExit = direction > 0;
            GameObject boundary = new GameObject(
                isRightExit ? "Transition_ToRoom2" : "Transition_ToCavern2",
                typeof(BoxCollider2D));
            boundary.transform.position = new Vector3(direction * halfWidth, floorY + 4f, 0f);

            BoxCollider2D boundaryCollider = boundary.GetComponent<BoxCollider2D>();
            boundaryCollider.size = new Vector2(0.9f, 8f);

            if (isRightExit)
            {
                gameplayExit = boundary.AddComponent<RoomTransitionTrigger>();
                gameplayExit.Configure(NextGameplaySceneName, NextGameplaySpawnId);
                gameplayExit.SetTransitionActive(false);
            }
            else
            {
                RoomTransitionTrigger backToCavern = boundary.AddComponent<RoomTransitionTrigger>();
                backToCavern.Configure(PreviousSceneName, PreviousReturnSpawnId);
                backToCavern.SetTransitionActive(true);
            }
        }

        return gameplayExit;
    }

    private static Image CreateImage(
        string name,
        Transform parent,
        Sprite sprite,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 offsetMin,
        Vector2 offsetMax,
        bool preserveAspect)
    {
        GameObject imageObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        imageObject.transform.SetParent(parent, false);
        RectTransform rect = imageObject.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;

        Image image = imageObject.GetComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = preserveAspect;
        image.raycastTarget = false;
        return image;
    }

    private static Image CreatePositionedImage(
        string name,
        Transform parent,
        Sprite sprite,
        Vector2 anchorPosition,
        Vector2 size)
    {
        Image image = CreateImage(
            name, parent, sprite, anchorPosition, anchorPosition, Vector2.zero, Vector2.zero, true);
        RectTransform rect = image.rectTransform;
        rect.pivot = new Vector2(0.5f, 0f);
        rect.sizeDelta = size;
        return image;
    }

    private static TMP_Text CreateText(
        string name,
        Transform parent,
        TMP_FontAsset font,
        Vector2 anchorMin,
        Vector2 anchorMax,
        float fontSize,
        TextAlignmentOptions alignment)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.font = font;
        text.fontSize = fontSize;
        text.enableAutoSizing = true;
        text.fontSizeMin = 16f;
        text.fontSizeMax = fontSize;
        text.color = new Color(0.9f, 0.94f, 1f, 1f);
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.overflowMode = TextOverflowModes.Masking;
        text.raycastTarget = false;
        return text;
    }

    private static Button CreateContinueButton(Transform parent, TMP_FontAsset font, out TMP_Text label)
    {
        GameObject buttonObject = new GameObject(
            "Continue Button",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(Button),
            typeof(Outline));
        buttonObject.transform.SetParent(parent, false);

        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 18f);
        rect.sizeDelta = new Vector2(360f, 54f);

        Image image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.015f, 0.025f, 0.09f, 0f);
        image.raycastTarget = false;
        Outline outline = buttonObject.GetComponent<Outline>();
        outline.enabled = false;
        outline.effectColor = new Color(0.12f, 0.78f, 1f, 0.95f);
        outline.effectDistance = new Vector2(2f, 2f);

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.interactable = false;
        button.navigation = new Navigation { mode = Navigation.Mode.None };

        label = CreateText(
            "Continue Label",
            buttonObject.transform,
            font,
            Vector2.zero,
            Vector2.one,
            19f,
            TextAlignmentOptions.Center);
        label.text = "KLIK IKON ? UNTUK MULAI";
        label.raycastTarget = false;
        return button;
    }

    private static void EnsureGameplaySpawnPoint()
    {
        Scene scene = EditorSceneManager.OpenScene(NextGameplayScenePath, OpenSceneMode.Single);
        RoomSpawnPoint spawn = UnityEngine.Object.FindObjectsByType<RoomSpawnPoint>()
            .FirstOrDefault(point => point.SpawnId == NextGameplaySpawnId);
        if (spawn != null)
            return;

        spawn = new GameObject("Spawn_FromLeft").AddComponent<RoomSpawnPoint>();
        spawn.transform.position = new Vector3(3.0f, -4.58f, 0f);
        spawn.Configure(NextGameplaySpawnId, 1);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void AddSceneToBuildSettings()
    {
        EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
        if (scenes.Any(scene => scene.path == ScenePath))
            return;

        EditorBuildSettingsScene introScene = new EditorBuildSettingsScene(ScenePath, true);
        int insertionIndex = Array.FindIndex(scenes, scene => scene.path == "Assets/Scenes/Cavern2_GothicArena.unity") + 1;
        if (insertionIndex <= 0 || insertionIndex > scenes.Length)
            insertionIndex = scenes.Length;

        EditorBuildSettingsScene[] updatedScenes = new EditorBuildSettingsScene[scenes.Length + 1];
        Array.Copy(scenes, 0, updatedScenes, 0, insertionIndex);
        updatedScenes[insertionIndex] = introScene;
        Array.Copy(scenes, insertionIndex, updatedScenes, insertionIndex + 1, scenes.Length - insertionIndex);
        EditorBuildSettings.scenes = updatedScenes;
    }
}
