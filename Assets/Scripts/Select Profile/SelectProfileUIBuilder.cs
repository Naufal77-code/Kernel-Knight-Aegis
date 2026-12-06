using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class SelectProfileUIBuilder
{
    internal const float ProfileStackCenterX = 165f;
    internal const float ProfileStackStartY = 220f;
    internal const float ProfileStackSpacing = 260f;
    public const float ProfileSlotWidth = 750f;
    public const float ProfileSlotHeight = 230f;
    public const float NewGameWidth = 771f;
    public const float ClearSaveOffsetX = 500f;
    public const float ClearSaveOffsetY = 0f;
    internal const float StatusTextCenterX = 523f;

    public static void Build(SelectProfileController controller)
    {
        RectTransform root = controller.transform as RectTransform;
        if (root == null)
        {
            Debug.LogError("SelectProfileController must be attached to a Canvas.", controller);
            return;
        }

        Image background = CreateImage(
            "Select Profile Background",
            root,
            controller.backgroundArtwork,
            Vector2.zero,
            Vector2.zero,
            true
        );
        background.preserveAspect = false;
        background.rectTransform.offsetMin = Vector2.zero;
        background.rectTransform.offsetMax = Vector2.zero;

        Image shade = CreateImage("Background Shade", root, null, Vector2.zero, Vector2.zero, true);
        shade.color = new Color(0.015f, 0.025f, 0.09f, 0.28f);
        shade.rectTransform.offsetMin = Vector2.zero;
        shade.rectTransform.offsetMax = Vector2.zero;

        Image logo = CreateImage(
            "AEGIS Logo",
            root,
            controller.logoArtwork,
            new Vector2(538.5459f, 215.3277f),
            new Vector2(-612f, 387f),
            false
        );
        logo.preserveAspect = true;

        Image title = CreateImage(
            "Select Profile Title",
            root,
            controller.titleArtwork,
            new Vector2(663.4911f, 199.2729f),
            new Vector2(0f, -28f),
            false
        );
        SetTopCentered(title.rectTransform);

        controller.slots = new ProfileSlotUI[ProfileSaveSystem.SlotCount];
        for (int i = 0; i < controller.slots.Length; i++)
        {
            controller.slots[i] = CreateSlot(controller, root, i);
            controller.slots[i].button.gameObject.SetActive(i == 0);
            controller.slots[i].clearButton.gameObject.SetActive(false);
            controller.slots[i].dataContent.SetActive(false);
        }

        controller.newGameButton = CreateArtworkButton(
            "New Game",
            root,
            controller.newGameArtwork,
            new Vector2(NewGameWidth, ProfileSlotHeight),
            Vector2.zero,
            false
        );
        SetProfileStackPosition(
            controller.newGameButton.GetComponent<RectTransform>(),
            1,
            Vector2.zero
        );
        controller.backButton = CreateArtworkButton(
            "Back",
            root,
            controller.backArtwork,
            new Vector2(260f, 78f),
            new Vector2(-650f, -470f)
        );

        controller.statusText = CreateText(
            root,
            "Status",
            string.Empty,
            22f,
            TextAlignmentOptions.MidlineRight,
            new Vector2(StatusTextCenterX, -470f),
            new Vector2(460f, 44f),
            controller.profileFont
        );
        controller.statusText.textWrappingMode = TextWrappingModes.NoWrap;

        controller.confirmationPanel = CreateConfirmationPanel(root, controller.profileFont);
        controller.confirmYesButton = controller.confirmationPanel.transform
            .Find("Dialog/Confirm")
            .GetComponent<Button>();
        controller.confirmCancelButton = controller.confirmationPanel.transform
            .Find("Dialog/Cancel")
            .GetComponent<Button>();
    }

    public static ProfileSlotUI CreateSlot(
        SelectProfileController controller,
        RectTransform root,
        int index
    )
    {
        int slotNumber = index + 1;
        Vector2 size = new Vector2(ProfileSlotWidth, ProfileSlotHeight);

        Image glow = CreateImage(
            $"Profile Slot {slotNumber} Selected Glow",
            root,
            controller.profileSlotArtwork,
            size + new Vector2(10f, 10f),
            Vector2.zero,
            false
        );
        SetProfileStackPosition(glow.rectTransform, index, Vector2.zero);
        glow.color = new Color(0.16f, 0.72f, 1f, 0.48f);
        glow.gameObject.SetActive(false);

        Button slotButton = CreateArtworkButton(
            $"Profile Slot {slotNumber}",
            root,
            controller.profileSlotArtwork,
            size,
            Vector2.zero,
            false
        );
        SetProfileStackPosition(
            slotButton.GetComponent<RectTransform>(),
            index,
            Vector2.zero
        );
        Image frame = slotButton.GetComponent<Image>();

        GameObject dataContent = CreateGroup(slotButton.transform, "Saved Profile Data", new Vector2(440f, 170f));
        dataContent.GetComponent<RectTransform>().anchoredPosition = new Vector2(75f, 0f);
        dataContent.AddComponent<RectMask2D>();
        TMP_Text profileLabel = CreateText(
            dataContent.transform,
            "Profile Label",
            string.Empty,
            18f,
            TextAlignmentOptions.MidlineLeft,
            new Vector2(-72f, 8f),
            new Vector2(160f, 28f),
            controller.profileFont
        );
        profileLabel.color = new Color(0.7f, 0.82f, 1f, 1f);
        TMP_Text completionText = CreateText(
            dataContent.transform,
            "Completion Status",
            "COMPLETED",
            13f,
            TextAlignmentOptions.MidlineRight,
            new Vector2(150f, 8f),
            new Vector2(120f, 24f),
            controller.profileFont
        );
        completionText.fontStyle = FontStyles.Bold;
        completionText.color = new Color(0.35f, 0.9f, 1f, 1f);
        completionText.gameObject.SetActive(false);
        Image skullIcon = CreateIcon(
            dataContent.transform,
            "Skull Icon",
            controller.skullIcon,
            new Vector2(85f, 20f),
            new Vector2(28f, 28f)
        );
        TMP_Text progressText = CreateText(
            dataContent.transform,
            "Progress",
            string.Empty,
            20f,
            TextAlignmentOptions.MidlineLeft,
            new Vector2(133f, 20f),
            new Vector2(60f, 30f),
            controller.profileFont
        );
        progressText.fontStyle = FontStyles.Bold;
        progressText.color = new Color(0.94f, 0.97f, 1f, 1f);
        Image crystalIcon = CreateIcon(
            dataContent.transform,
            "Crystal Icon",
            controller.crystalIcon,
            new Vector2(85f, -20f),
            new Vector2(28f, 28f)
        );
        TMP_Text crystalText = CreateText(
            dataContent.transform,
            "Crystals",
            string.Empty,
            20f,
            TextAlignmentOptions.MidlineLeft,
            new Vector2(133f, -19f),
            new Vector2(60f, 30f),
            controller.profileFont
        );
        crystalText.fontStyle = FontStyles.Bold;
        crystalText.color = new Color(0.94f, 0.97f, 1f, 1f);
        Image clockIcon = CreateIcon(
            dataContent.transform,
            "Clock Icon",
            controller.clockIcon,
            new Vector2(-145f, -28f),
            new Vector2(24f, 24f)
        );
        TMP_Text playTimeText = CreateText(
            dataContent.transform,
            "Play Time",
            string.Empty,
            18f,
            TextAlignmentOptions.MidlineLeft,
            new Vector2(-60f, -28f),
            new Vector2(140f, 30f),
            controller.profileFont
        );
        playTimeText.color = new Color(0.78f, 0.85f, 0.98f, 1f);
        TMP_Text locationText = CreateText(
            dataContent.transform,
            "Last Location",
            string.Empty,
            22f,
            TextAlignmentOptions.MidlineLeft,
            new Vector2(-100f, 34f),
            new Vector2(200f, 34f),
            controller.profileFont
        );
        locationText.fontStyle = FontStyles.Bold;
        locationText.color = new Color(0.94f, 0.97f, 1f, 1f);
        locationText.textWrappingMode = TextWrappingModes.NoWrap;
        profileLabel.textWrappingMode = TextWrappingModes.NoWrap;
        completionText.textWrappingMode = TextWrappingModes.NoWrap;
        progressText.textWrappingMode = TextWrappingModes.NoWrap;
        crystalText.textWrappingMode = TextWrappingModes.NoWrap;
        playTimeText.textWrappingMode = TextWrappingModes.NoWrap;

        Button clearButton = CreateArtworkButton(
            $"Clear Save {slotNumber}",
            root,
            controller.clearSaveArtwork,
            new Vector2(220f, 74f),
            Vector2.zero
        );
        SetProfileStackPosition(
            clearButton.GetComponent<RectTransform>(),
            index,
            new Vector2(ClearSaveOffsetX, ClearSaveOffsetY)
        );

        return new ProfileSlotUI
        {
            button = slotButton,
            clearButton = clearButton,
            frame = frame,
            selectedGlow = glow,
            skullIcon = skullIcon,
            crystalIcon = crystalIcon,
            clockIcon = clockIcon,
            profileLabel = profileLabel,
            completionText = completionText,
            progressText = progressText,
            crystalText = crystalText,
            playTimeText = playTimeText,
            locationText = locationText,
            dataContent = dataContent
        };
    }

    internal static Vector2 GetProfileStackPosition(int index)
    {
        return new Vector2(ProfileStackCenterX, ProfileStackStartY - index * ProfileStackSpacing);
    }

    public static void SetProfileStackPosition(RectTransform rect, int index, Vector2 offset)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = GetProfileStackPosition(index) + offset;
    }

    private static GameObject CreateConfirmationPanel(RectTransform root, TMP_FontAsset font)
    {
        Image overlay = CreateImage(
            "Delete Confirmation",
            root,
            null,
            Vector2.zero,
            Vector2.zero,
            true
        );
        overlay.color = new Color(0.005f, 0.01f, 0.04f, 0.78f);
        overlay.raycastTarget = true;

        Image dialog = CreateImage(
            "Dialog",
            overlay.rectTransform,
            null,
            new Vector2(680f, 330f),
            Vector2.zero,
            false
        );
        dialog.color = new Color(0.015f, 0.04f, 0.15f, 0.98f);
        dialog.raycastTarget = true;

        CreateText(
            dialog.transform,
            "Confirmation Message",
            "Are you sure you want to delete this save?",
            30f,
            TextAlignmentOptions.Center,
            new Vector2(0f, 70f),
            new Vector2(610f, 100f),
            font
        );
        CreateTextButton(dialog.transform, "Confirm", "YES", new Vector2(-145f, -86f), new Vector2(230f, 76f), font);
        CreateTextButton(dialog.transform, "Cancel", "CANCEL", new Vector2(145f, -86f), new Vector2(230f, 76f), font);

        overlay.gameObject.SetActive(false);
        return overlay.gameObject;
    }

    private static Button CreateArtworkButton(
        string objectName,
        RectTransform parent,
        Sprite sprite,
        Vector2 size,
        Vector2 position,
        bool preserveAspect = true
    )
    {
        Image image = CreateImage(objectName, parent, sprite, size, position, false);
        image.preserveAspect = preserveAspect;
        image.raycastTarget = true;
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;
        button.colors = new ColorBlock
        {
            normalColor = Color.white,
            highlightedColor = Color.white,
            pressedColor = new Color(0.72f, 0.86f, 1f, 1f),
            selectedColor = Color.white,
            disabledColor = new Color(0.55f, 0.62f, 0.72f, 0.5f),
            colorMultiplier = 1f,
            fadeDuration = 0.12f
        };
        return button;
    }

    private static Button CreateTextButton(
        Transform parent,
        string objectName,
        string label,
        Vector2 position,
        Vector2 size,
        TMP_FontAsset font
    )
    {
        GameObject buttonObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(Button)
        );
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image image = buttonObject.GetComponent<Image>();
        image.color = new Color(0.04f, 0.18f, 0.36f, 0.96f);
        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;

        TMP_Text text = CreateText(
            buttonObject.transform,
            "Label",
            label,
            27f,
            TextAlignmentOptions.Center,
            Vector2.zero,
            size,
            font
        );
        text.fontStyle = FontStyles.Bold;
        return button;
    }

    private static Image CreateIcon(
        Transform parent,
        string name,
        Sprite sprite,
        Vector2 position,
        Vector2 size
    )
    {
        Image icon = CreateImage(name, parent as RectTransform, sprite, size, position, false);
        icon.preserveAspect = true;
        return icon;
    }

    private static GameObject CreateGroup(Transform parent, string name, Vector2 size)
    {
        GameObject group = new GameObject(name, typeof(RectTransform));
        RectTransform rect = group.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        return group;
    }

    private static Image CreateImage(
        string objectName,
        RectTransform parent,
        Sprite sprite,
        Vector2 size,
        Vector2 position,
        bool stretch
    )
    {
        GameObject imageObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );
        RectTransform rect = imageObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image image = imageObject.GetComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = sprite != null;
        image.raycastTarget = false;

        if (stretch)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
        }

        return image;
    }

    private static TMP_Text CreateText(
        Transform parent,
        string objectName,
        string value,
        float fontSize,
        TextAlignmentOptions alignment,
        Vector2 position,
        Vector2 size,
        TMP_FontAsset font = null
    )
    {
        GameObject textObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI)
        );
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        TMP_Text text = textObject.GetComponent<TextMeshProUGUI>();
        text.text = value;
        text.font = font != null ? font : TMP_Settings.defaultFontAsset;
        text.fontSize = fontSize;
        text.color = new Color(0.91f, 0.95f, 1f, 1f);
        text.alignment = alignment;
        text.raycastTarget = false;
        text.enableAutoSizing = true;
        text.fontSizeMin = fontSize * 0.75f;
        text.fontSizeMax = fontSize;
        return text;
    }

    private static void SetTopCentered(RectTransform rect)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
    }
}
