using KernelKnight.Environment;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class IntroDialogueController : MonoBehaviour
{
    private const float QuestionBubbleRevealDistance = 3f;
    private const float HeadBubbleGap = 0.08f;
    private const float HeadTopNormalizedY = 0.846f;
    private const float HeadCenterNormalizedX = 0.13f;
    private const float OldAdminTextHorizontalOffset = 12f;
    private const int CompactDialogueLineLength = 100;
    private const string GameplayReturnSpawnId = "FromRoom2";

    private enum Speaker
    {
        Bit,
        OldAdmin
    }

    private readonly struct DialogueLine
    {
        public readonly Speaker speaker;
        public readonly string text;
        public readonly float textVerticalOffset;

        public DialogueLine(Speaker speaker, string text, float textVerticalOffset = 0f)
        {
            this.speaker = speaker;
            this.text = text;
            this.textVerticalOffset = textVerticalOffset;
        }
    }

    private static readonly DialogueLine[] Dialogue =
    {
        new DialogueLine(Speaker.OldAdmin, "Siapa kau? ada apa kau datang kesini?"),
        new DialogueLine(Speaker.Bit, "Aku Bit. Protokol pemindai. Aku datang untuk mencari jalan ke Core Kernel."),
        new DialogueLine(Speaker.OldAdmin, "Kalau begitu… kau terlambat. Benteng Firewall sudah runtuh."),
        new DialogueLine(Speaker.Bit, "Apa yang terjadi?"),
        new DialogueLine(Speaker.OldAdmin, "Aku menjaga gerbang ini bertahun-tahun. Tapi aku memakai kata sandi lama yang mudah ditebak.", -12f),
        new DialogueLine(Speaker.Bit, "Jadi The Breach masuk lewat gerbangmu?"),
        new DialogueLine(Speaker.OldAdmin, "Ya. Tapi jangan salahkan satu pintu saja. Banyak peringatan diabaikan."),
        new DialogueLine(Speaker.OldAdmin, "Pembaruan ditunda dan cadangan data tak pernah dibuat."),
        new DialogueLine(Speaker.Bit, "Masih ada cara untuk menyelamatkan Aethel-OS?"),
        new DialogueLine(Speaker.OldAdmin, "Kumpulkan Backup Keys yang tersebar di seluruh kerajaan.", -12f),
        new DialogueLine(Speaker.OldAdmin, "Dengan semuanya, protokol Cold Backup bisa diaktifkan.", -12f),
        new DialogueLine(Speaker.Bit, "Aku akan menemukannya."),
        new DialogueLine(Speaker.OldAdmin, "Kalau begitu, pergilah, Bit. Dan ingat! Jangan pernah mengira satu lapis pertahanan sudah cukup.", -12f)
    };

    [SerializeField] private SpriteRenderer oldAdminIdleRenderer;
    [SerializeField] private Image bitDialoguePanel;
    [SerializeField] private Image oldAdminDialoguePanel;
    [SerializeField] private GameObject questionBubble;
    [SerializeField] private TMP_Text bitDialogueText;
    [SerializeField] private TMP_Text oldAdminDialogueText;
    [SerializeField] private TMP_Text continueButtonText;
    [SerializeField] private Button continueButton;
    [SerializeField] private RectTransform continueButtonRect;
    [SerializeField] private RoomTransitionTrigger gameplayExit;

    [SerializeField] private Transform bitTransform;
    private RectTransform questionBubbleRect;
    private RectTransform dialogueCanvasRect;
    private Camera dialogueCamera;
    private int lineIndex;
    private int lastAdvanceFrame = -1;
    private Button bitDialogueButton;
    private Button oldAdminDialogueButton;
    private bool dialogueStarted;

    public void Configure(
        Transform playerTransform,
        SpriteRenderer oldAdminRenderer,
        Image bitPanel,
        Image oldAdminPanel,
        GameObject bubble,
        TMP_Text bitText,
        TMP_Text oldAdminText,
        TMP_Text continueText,
        Button continueButton,
        RoomTransitionTrigger gameplayExit)
    {
        bitTransform = playerTransform;
        oldAdminIdleRenderer = oldAdminRenderer;
        bitDialoguePanel = bitPanel;
        oldAdminDialoguePanel = oldAdminPanel;
        questionBubble = bubble;
        bitDialogueText = bitText;
        oldAdminDialogueText = oldAdminText;
        continueButtonText = continueText;
        this.continueButton = continueButton;
        continueButtonRect = continueButton.GetComponent<RectTransform>();
        this.gameplayExit = gameplayExit;
    }

    private void Start()
    {
        if (questionBubble != null)
            questionBubble.SetActive(false);
        if (bitDialoguePanel != null)
            bitDialoguePanel.gameObject.SetActive(false);
        if (oldAdminDialoguePanel != null)
            oldAdminDialoguePanel.gameObject.SetActive(false);

        Canvas dialogueCanvas = questionBubble != null ? questionBubble.GetComponentInParent<Canvas>() : null;
        Camera mainCamera = Camera.main;
        if (gameplayExit == null)
        {
            foreach (RoomTransitionTrigger trigger in FindObjectsByType<RoomTransitionTrigger>(FindObjectsSortMode.None))
            {
                if (trigger != null && (trigger.name == "Transition_ToRoom2" || trigger.transform.position.x > 0f))
                {
                    gameplayExit = trigger;
                    break;
                }
            }
        }

        if (oldAdminIdleRenderer == null ||
            oldAdminIdleRenderer.sprite == null ||
            bitTransform == null ||
            bitDialoguePanel == null || oldAdminDialoguePanel == null ||
            bitDialogueText == null || oldAdminDialogueText == null ||
            questionBubble == null || !questionBubble.TryGetComponent(out Button questionButton) ||
            questionBubble.GetComponent<RectTransform>() == null ||
            dialogueCanvas == null || mainCamera == null ||
            continueButtonText == null || continueButton == null || continueButtonRect == null)
        {
            Debug.LogError("Intro dialogue scene is missing one or more UI references.", this);
            enabled = false;
            return;
        }

        if (gameplayExit == null)
            Debug.LogError("Intro dialogue scene is missing its Room2 exit trigger.", this);

        if (dialogueCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            Debug.LogError("Intro dialogue question bubble requires a Screen Space Overlay canvas.", this);
            enabled = false;
            return;
        }

        bool returningFromRoom2 = SceneTransitionManager.PendingSpawnId == GameplayReturnSpawnId;
        if (returningFromRoom2)
            ProfileSaveSystem.MarkIntroDialogueCompleted();

        if (returningFromRoom2 || ProfileSaveSystem.IsIntroDialogueCompleted())
        {
            dialogueStarted = true;
            gameplayExit?.SetTransitionActive(true);
            continueButton.interactable = false;
            continueButtonText.text = "JALAN KE KANAN UNTUK LANJUT";
            return;
        }

        questionBubbleRect = questionBubble.GetComponent<RectTransform>();
        dialogueCanvasRect = dialogueCanvas.GetComponent<RectTransform>();
        dialogueCamera = mainCamera;
        questionBubbleRect.anchorMin = new Vector2(0.5f, 0.5f);
        questionBubbleRect.anchorMax = new Vector2(0.5f, 0.5f);
        questionBubbleRect.pivot = new Vector2(0.5f, 0f);

        oldAdminIdleRenderer.gameObject.SetActive(true);
        oldAdminIdleRenderer.enabled = true;
        bitDialogueButton = ConfigureDialoguePanel(bitDialoguePanel);
        oldAdminDialogueButton = ConfigureDialoguePanel(oldAdminDialoguePanel);
        bitDialogueButton.onClick.AddListener(Advance);
        oldAdminDialogueButton.onClick.AddListener(Advance);
        questionButton.onClick.AddListener(BeginDialogue);
        PositionQuestionBubble();
        continueButton.interactable = false;
        continueButtonText.text = "KLIK IKON ? UNTUK MULAI";
    }

    private void Update()
    {
        if (dialogueStarted)
        {
            if (!KernelKnight.UI.PauseMenuController.IsPaused)
            {
                bool panelActive = (bitDialoguePanel != null && bitDialoguePanel.gameObject.activeSelf) ||
                                   (oldAdminDialoguePanel != null && oldAdminDialoguePanel.gameObject.activeSelf);
                if (panelActive && ReadInteractOrAdvancePressed())
                {
                    Advance();
                }
            }
            return;
        }

        PositionQuestionBubble();
        bool isNearby = Mathf.Abs(
            bitTransform.position.x - oldAdminIdleRenderer.transform.position.x) <= QuestionBubbleRevealDistance;
        if (questionBubble.activeSelf != isNearby)
            questionBubble.SetActive(isNearby);

        if (isNearby && !KernelKnight.UI.PauseMenuController.IsPaused && ReadInteractOrAdvancePressed())
        {
            BeginDialogue();
        }
    }

    private static bool ReadInteractOrAdvancePressed()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        if (kb != null && (kb.eKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
            return true;
        for (int i = 0; i < Gamepad.all.Count; i++)
        {
            Gamepad pad = Gamepad.all[i];
            if (pad != null && pad.added && pad.buttonSouth.wasPressedThisFrame)
                return true;
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
            return true;
#endif
        return false;
    }

    public void Advance()
    {
        if (!dialogueStarted || lastAdvanceFrame == Time.frameCount)
            return;

        lastAdvanceFrame = Time.frameCount;
        if (lineIndex == Dialogue.Length - 1)
        {
            if (gameplayExit == null)
            {
                Debug.LogError("Cannot unlock the Room2 exit because its transition trigger is missing.", this);
                return;
            }

            ProfileSaveSystem.MarkIntroDialogueCompleted();
            continueButton.interactable = false;
            bitDialogueButton.interactable = false;
            oldAdminDialogueButton.interactable = false;
            bitDialoguePanel.gameObject.SetActive(false);
            oldAdminDialoguePanel.gameObject.SetActive(false);
            gameplayExit.SetTransitionActive(true);
            continueButtonText.text = "JALAN KE KANAN UNTUK LANJUT";
            return;
        }

        lineIndex++;
        RenderLine();
    }

    private void BeginDialogue()
    {
        if (dialogueStarted)
            return;

        dialogueStarted = true;
        lastAdvanceFrame = Time.frameCount;
        questionBubble.SetActive(false);
        RenderLine();
    }

    private void RenderLine()
    {
        DialogueLine line = Dialogue[lineIndex];
        bool bitIsSpeaking = line.speaker == Speaker.Bit;
        TMP_Text speakerText = bitIsSpeaking ? bitDialogueText : oldAdminDialogueText;
        bool useCompactFont = line.text.Length > CompactDialogueLineLength;
        speakerText.enableAutoSizing = true;
        speakerText.fontSizeMin = useCompactFont ? 20f : 24f;
        speakerText.fontSizeMax = useCompactFont ? 22f : 30f;
        speakerText.fontSize = speakerText.fontSizeMax;
        speakerText.rectTransform.anchoredPosition = new Vector2(
            bitIsSpeaking ? 0f : OldAdminTextHorizontalOffset,
            line.textVerticalOffset);

        bitDialoguePanel.gameObject.SetActive(bitIsSpeaking);
        oldAdminDialoguePanel.gameObject.SetActive(!bitIsSpeaking);
        bitDialogueButton.interactable = bitIsSpeaking;
        oldAdminDialogueButton.interactable = !bitIsSpeaking;
        bitDialogueText.text = bitIsSpeaking ? line.text : string.Empty;
        oldAdminDialogueText.text = bitIsSpeaking ? string.Empty : line.text;

        continueButtonRect.anchorMin = new Vector2(0.5f, 0f);
        continueButtonRect.anchorMax = new Vector2(0.5f, 0f);
        continueButtonRect.pivot = new Vector2(0.5f, 0f);
        continueButtonRect.anchoredPosition = new Vector2(0f, 18f);

        continueButtonText.text = lineIndex == Dialogue.Length - 1
            ? "KLIK PANEL UNTUK SELESAI"
            : "KLIK PANEL DIALOG UNTUK LANJUT";
    }

    private static Button ConfigureDialoguePanel(Image panel)
    {
        panel.raycastTarget = true;
        Button button = panel.GetComponent<Button>();
        if (button == null)
            button = panel.gameObject.AddComponent<Button>();

        button.targetGraphic = panel;
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        return button;
    }

    private void PositionQuestionBubble()
    {
        Bounds bounds = oldAdminIdleRenderer.bounds;
        Vector3 worldPosition = bounds.center;
        float facingDirection = oldAdminIdleRenderer.flipX ? -1f : 1f;
        worldPosition.x += facingDirection * bounds.extents.x * HeadCenterNormalizedX;
        worldPosition.y = bounds.min.y + bounds.size.y * HeadTopNormalizedY + HeadBubbleGap;
        Vector3 screenPosition = dialogueCamera.WorldToScreenPoint(worldPosition);
        if (screenPosition.z <= 0f)
            return;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                dialogueCanvasRect, screenPosition, null, out Vector2 canvasPosition))
        {
            Debug.LogError("Could not position the Old Admin question bubble on the dialogue canvas.", this);
            return;
        }

        questionBubbleRect.anchoredPosition = canvasPosition;
    }

}
