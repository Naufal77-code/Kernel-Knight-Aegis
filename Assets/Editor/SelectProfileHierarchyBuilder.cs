using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SelectProfileHierarchyBuilder
{
    private const string BackgroundMusicPath =
        "Assets/Audio/Background Music/alex-morgan-fantasy-adventure.mp3";
    private const string ButtonClickPath = "Assets/Audio/Button Sound Effect/click-button.mp3";

    [MenuItem("Tools/Select Profile/Build UI Hierarchy")]
    private static void Build()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != "Assets/Scenes/SelectProfile.unity")
        {
            Debug.LogError("Open Assets/Scenes/SelectProfile.unity before building its UI hierarchy.");
            return;
        }

        SelectProfileController controller = Object.FindAnyObjectByType<SelectProfileController>();
        if (controller == null)
        {
            Debug.LogError("No SelectProfileController exists in the open scene.");
            return;
        }

        Undo.RegisterFullObjectHierarchyUndo(controller.gameObject, "Build Select Profile UI");
        if (!ApplyVerticalLayout(controller, true))
            return;

        EditorSceneManager.MarkSceneDirty(activeScene);
        if (!EditorSceneManager.SaveScene(activeScene))
            Debug.LogError("Could not save the Select Profile UI hierarchy.", controller);
    }

    internal static bool ApplyVerticalLayout(SelectProfileController controller, bool recordUndo)
    {
        RectTransform root = controller.transform as RectTransform;
        if (root == null)
        {
            Debug.LogError("SelectProfileController must be attached to a Canvas.", controller);
            return false;
        }

        if (controller.slots == null || controller.slots.Length == 0)
        {
            SelectProfileUIBuilder.Build(controller);
            EditorUtility.SetDirty(controller);
            return controller.slots != null
                && controller.slots.Length == ProfileSaveSystem.SlotCount
                && EnsureAudioManager(controller, recordUndo);
        }

        if (controller.newGameButton == null)
        {
            Debug.LogError("Select Profile UI references are incomplete; migration was cancelled.", controller);
            return false;
        }

        if (controller.slots.Length < ProfileSaveSystem.SlotCount)
        {
            if (recordUndo)
                Undo.RecordObject(controller, "Add Select Profile slot");

            ProfileSlotUI[] expandedSlots = new ProfileSlotUI[ProfileSaveSystem.SlotCount];
            for (int i = 0; i < controller.slots.Length; i++)
                expandedSlots[i] = controller.slots[i];
            for (int i = controller.slots.Length; i < expandedSlots.Length; i++)
            {
                ProfileSlotUI newSlot = SelectProfileUIBuilder.CreateSlot(controller, root, i);
                expandedSlots[i] = newSlot;
                if (!recordUndo)
                    continue;

                Undo.RegisterCreatedObjectUndo(newSlot.button.gameObject, "Add Select Profile slot");
                Undo.RegisterCreatedObjectUndo(newSlot.selectedGlow.gameObject, "Add Select Profile slot");
                Undo.RegisterCreatedObjectUndo(newSlot.clearButton.gameObject, "Add Select Profile slot");
            }

            controller.slots = expandedSlots;
        }

        for (int i = 0; i < ProfileSaveSystem.SlotCount; i++)
        {
            ProfileSlotUI slot = controller.slots[i];
            if (
                slot == null ||
                slot.button == null ||
                slot.selectedGlow == null ||
                slot.clearButton == null
            )
            {
                Debug.LogError("A profile slot has missing UI references; migration was cancelled.", controller);
                return false;
            }
        }

        if (controller.slots.Length > ProfileSaveSystem.SlotCount)
        {
            for (int i = ProfileSaveSystem.SlotCount; i < controller.slots.Length; i++)
            {
                ProfileSlotUI extraSlot = controller.slots[i];
                if (extraSlot == null)
                    continue;

                DeleteObject(extraSlot.button == null ? null : extraSlot.button.gameObject, recordUndo);
                DeleteObject(
                    extraSlot.selectedGlow == null ? null : extraSlot.selectedGlow.gameObject,
                    recordUndo
                );
                DeleteObject(
                    extraSlot.clearButton == null ? null : extraSlot.clearButton.gameObject,
                    recordUndo
                );
            }

            if (recordUndo)
                Undo.RecordObject(controller, "Limit Select Profile slots");

            ProfileSlotUI[] retainedSlots = new ProfileSlotUI[ProfileSaveSystem.SlotCount];
            for (int i = 0; i < retainedSlots.Length; i++)
                retainedSlots[i] = controller.slots[i];
            controller.slots = retainedSlots;
        }

        ScrollRect scrollRect = controller.GetComponentInChildren<ScrollRect>(true);
        for (int i = 0; i < controller.slots.Length; i++)
        {
            ProfileSlotUI slot = controller.slots[i];
            Resize(
                slot.button.GetComponent<RectTransform>(),
                new Vector2(SelectProfileUIBuilder.ProfileSlotWidth, SelectProfileUIBuilder.ProfileSlotHeight),
                recordUndo
            );
            Resize(
                slot.selectedGlow.rectTransform,
                new Vector2(
                    SelectProfileUIBuilder.ProfileSlotWidth + 10f,
                    SelectProfileUIBuilder.ProfileSlotHeight + 10f
                ),
                recordUndo
            );
            MoveToStack(
                root,
                slot.button.GetComponent<RectTransform>(),
                i,
                Vector2.zero,
                recordUndo
            );
            MoveToStack(root, slot.selectedGlow.rectTransform, i, Vector2.zero, recordUndo);
            MoveToStack(
                root,
                slot.clearButton.GetComponent<RectTransform>(),
                i,
                new Vector2(
                    SelectProfileUIBuilder.ClearSaveOffsetX,
                    SelectProfileUIBuilder.ClearSaveOffsetY
                ),
                recordUndo
            );

            slot.button.gameObject.SetActive(i == 0);
            slot.clearButton.gameObject.SetActive(false);
            slot.dataContent.SetActive(false);
            slot.selectedGlow.gameObject.SetActive(false);
        }

        MoveToStack(
            root,
            controller.newGameButton.GetComponent<RectTransform>(),
            1,
            Vector2.zero,
            recordUndo
        );
        controller.newGameButton.gameObject.SetActive(true);
        Resize(
            controller.newGameButton.GetComponent<RectTransform>(),
            new Vector2(SelectProfileUIBuilder.NewGameWidth, SelectProfileUIBuilder.ProfileSlotHeight),
            recordUndo
        );

        if (scrollRect != null)
        {
            if (scrollRect.verticalScrollbar != null)
                DeleteObject(scrollRect.verticalScrollbar.gameObject, recordUndo);
            DeleteObject(scrollRect.gameObject, recordUndo);
        }

        if (!EnsureAudioManager(controller, recordUndo))
            return false;

        if (controller.confirmationPanel != null)
            controller.confirmationPanel.transform.SetAsLastSibling();

        EditorUtility.SetDirty(controller);
        return true;
    }

    private static bool EnsureAudioManager(SelectProfileController controller, bool recordUndo)
    {
        if (controller.audioManager != null)
            return true;

        foreach (GameObject sceneRoot in controller.gameObject.scene.GetRootGameObjects())
        {
            AudioManager existingAudioManager = sceneRoot.GetComponentInChildren<AudioManager>(true);
            if (existingAudioManager == null)
                continue;

            if (recordUndo)
                Undo.RecordObject(controller, "Assign Select Profile Audio");
            controller.audioManager = existingAudioManager;
            EditorUtility.SetDirty(controller);
            return true;
        }

        AudioClip backgroundMusic = AssetDatabase.LoadAssetAtPath<AudioClip>(BackgroundMusicPath);
        AudioClip buttonClick = AssetDatabase.LoadAssetAtPath<AudioClip>(ButtonClickPath);
        if (backgroundMusic == null || buttonClick == null)
        {
            Debug.LogError("Select Profile audio clips could not be loaded.", controller);
            return false;
        }

        GameObject audioManagerObject = new GameObject("AudioManager");
        SceneManager.MoveGameObjectToScene(audioManagerObject, controller.gameObject.scene);
        if (recordUndo)
            Undo.RegisterCreatedObjectUndo(audioManagerObject, "Create Select Profile Audio");

        AudioSource musicSource = recordUndo
            ? Undo.AddComponent<AudioSource>(audioManagerObject)
            : audioManagerObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.volume = 0.8f;

        AudioSource sfxSource = recordUndo
            ? Undo.AddComponent<AudioSource>(audioManagerObject)
            : audioManagerObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.volume = 1f;

        AudioManager audioManager = recordUndo
            ? Undo.AddComponent<AudioManager>(audioManagerObject)
            : audioManagerObject.AddComponent<AudioManager>();
        audioManager.musicSource = musicSource;
        audioManager.sfxSource = sfxSource;
        audioManager.backgroundMusic = backgroundMusic;
        audioManager.buttonClick = buttonClick;

        if (recordUndo)
            Undo.RecordObject(controller, "Assign Select Profile Audio");
        controller.audioManager = audioManager;
        EditorUtility.SetDirty(controller);
        return true;
    }

    private static void MoveToStack(
        RectTransform root,
        RectTransform item,
        int index,
        Vector2 offset,
        bool recordUndo
    )
    {
        if (recordUndo)
        {
            Undo.SetTransformParent(item, root, "Arrange Select Profile UI");
            Undo.RecordObject(item, "Arrange Select Profile UI");
        }
        else
        {
            item.SetParent(root, false);
        }

        SelectProfileUIBuilder.SetProfileStackPosition(item, index, offset);
    }

    private static void DeleteObject(GameObject gameObject, bool recordUndo)
    {
        if (gameObject == null)
            return;

        if (recordUndo)
            Undo.DestroyObjectImmediate(gameObject);
        else
            Object.DestroyImmediate(gameObject);
    }

    private static void Resize(RectTransform rect, Vector2 size, bool recordUndo)
    {
        if (recordUndo)
            Undo.RecordObject(rect, "Resize Select Profile UI");

        rect.sizeDelta = size;
    }
}
