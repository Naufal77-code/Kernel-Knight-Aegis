using KernelKnight.Environment;
using KernelKnight.Gameplay;
using KernelKnight.Player;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

namespace KernelKnight.UI
{
    /// <summary>
    /// Persistent MainMenu-styled Inventory (I), Checkpoint Upgrade modal (U at terminal),
    /// and Cyber Acquisition Toast Banner across all gameplay scenes.
    /// </summary>
    public sealed class InventoryMenuController : MonoBehaviour
    {
        private const string MainMenuSceneName = "MainMenu";
        private const string SelectProfileSceneName = "SelectProfile";
        private const string OpeningCutsceneSceneName = "OpeningCutscene";
        private const string TutorialIntroSceneName = "TutorialIntro";
        private const string InventoryFramePath = "UI/InventoryPanelFrame";
        private const string UpgradeFramePath = "UI/UpgradePanelFrame";
        private const string BackButtonPath = "UI/PauseBackButton";
        private const string ButtonFramePath = "UI/PauseButtonFrame";
        private const string DataPacketIconPath = "Items/DataPacket";
        private const string BackupKeyIconPath = "Items/BackupKey";
        private const string KernelChipIconPath = "Items/KernelChip";
        private const string HeartIconPath = "UI/Icon_Ornate_Crystal_Heart";
        private const string DefaultTmpFontPath = "Fonts & Materials/LiberationSans SDF";

        private static readonly Color BackdropColor = new Color(0.015f, 0.025f, 0.090f, 0.76f);
        private static readonly Color InnerCardBg = new Color(0.032f, 0.082f, 0.275f, 0.90f);
        private static readonly Color InnerCardEquippedBg = new Color(0.080f, 0.235f, 0.520f, 0.95f);
        private static readonly Color InnerCardLockedBg = new Color(0.022f, 0.045f, 0.145f, 0.84f);
        private static readonly Color AccentCyan = new Color(0.24f, 0.88f, 1f, 1f);
        private static readonly Color AccentCyanDim = new Color(0.24f, 0.88f, 1f, 0.38f);
        private static readonly Color AccentGold = new Color(1f, 0.86f, 0.34f, 1f);
        private static readonly Color AccentGreen = new Color(0.32f, 1f, 0.72f, 1f);
        private static readonly Color AccentCrimson = new Color(1f, 0.36f, 0.54f, 1f);
        private static readonly Color TextPrimary = new Color(0.90f, 0.97f, 1f, 1f);
        private static readonly Color TextSecondary = new Color(0.62f, 0.80f, 0.96f, 1f);
        private static readonly Color TextMuted = new Color(0.42f, 0.54f, 0.72f, 1f);

        private enum ActivePanel
        {
            None,
            Inventory,
            Upgrade
        }

        private readonly struct KeyInfo
        {
            public readonly string Id;
            public readonly string ShortName;
            public readonly string FullName;
            public readonly string Hint;

            public KeyInfo(string id, string shortName, string fullName, string hint)
            {
                Id = id;
                ShortName = shortName;
                FullName = fullName;
                Hint = hint;
            }
        }

        private readonly struct ChipInfo
        {
            public readonly string Id;
            public readonly string Name;
            public readonly string ShortStat;
            public readonly string Description;
            public readonly string Hint;

            public ChipInfo(string id, string name, string shortStat, string desc, string hint)
            {
                Id = id;
                Name = name;
                ShortStat = shortStat;
                Description = desc;
                Hint = hint;
            }
        }

        private static readonly KeyInfo[] BackupKeyCatalog =
        {
            new KeyInfo(ProfileSaveSystem.KeyFirewall, "FIREWALL", "FIREWALL BACKUP KEY", "Room 2 — Core Sanctum"),
            new KeyInfo(ProfileSaveSystem.KeyCatacomb, "CATACOMB", "CATACOMB BACKUP KEY", "Room 3 — Closing Vault"),
            new KeyInfo(ProfileSaveSystem.KeyKernel,   "KERNEL",   "KERNEL BACKUP KEY",   "Room 4 — Post-Boss Vault")
        };

        private static readonly ChipInfo[] KernelChipCatalog =
        {
            new ChipInfo(ProfileSaveSystem.ChipOverclockCore,   "OVERCLOCK CORE",   "+30% ATK DMG",   "Boosts Slash, Pogo & Counterattack damage by +30%.", "Room 2 — Outer Ramparts"),
            new ChipInfo(ProfileSaveSystem.ChipFirewallPlating, "FIREWALL PLATING", "+1 MAX HP",      "Reinforces shell integrity for +1 extra Max HP.",    "Room 4 — Entry Shaft"),
            new ChipInfo(ProfileSaveSystem.ChipPacketLeech,     "PACKET LEECH",     "+50% ENERGY",    "Extracts +50% more Buffer Energy on enemy kills.",   "Room 3 — High Deck"),
            new ChipInfo(ProfileSaveSystem.ChipSwiftHop,        "SWIFT-HOP CHIP",   "-40% DASH CD",   "Cuts Packet-Hop Dash cooldown from 0.60s to 0.36s.", "Cavern 1 — High Crystal")
        };

        public static InventoryMenuController Instance { get; private set; }
        public static bool IsOpen { get; private set; }
        public static bool WasClosedThisFrame => Time.frameCount == closedFrameCount;

        private static int closedFrameCount = -1;

        private Canvas rootCanvas;
        private CanvasGroup overlayGroup;
        private GameObject overlayRoot;
        private GameObject inventoryCard;
        private GameObject upgradeCard;
        private GameObject quickBagButtonObject;

        // Toast notification banner
        private CanvasGroup toastGroup;
        private UnityEngine.UI.Image toastBorder;
        private TMP_Text toastTitleText;
        private TMP_Text toastSubText;
        private float toastTimer;

        // Loaded sprites & font
        private TMP_FontAsset uiFont;
        private Sprite inventoryFrameSprite;
        private Sprite upgradeFrameSprite;
        private Sprite backButtonSprite;
        private Sprite buttonFrameSprite;
        private Sprite dataPacketSprite;
        private Sprite backupKeySprite;
        private Sprite kernelChipSprite;
        private Sprite heartSprite;
        private Sprite whiteSquareSprite;
        private Texture2D whiteTexture;

        // Inventory card elements
        private TMP_Text invDataValueText;
        private TMP_Text invKeyCountText;
        private TMP_Text invChipHeaderText;
        private TMP_Text invDetailTitleText;
        private TMP_Text invDetailBodyText;
        private TMP_Text invStatsBarText;
        private UnityEngine.UI.Image[] keySlotBgs;
        private UnityEngine.UI.Image[] keySlotIcons;
        private TMP_Text[] keySlotLabels;
        private UnityEngine.UI.Image[] chipCardBgs;
        private UnityEngine.UI.Outline[] chipCardOutlines;
        private UnityEngine.UI.Image[] chipCardIcons;
        private TMP_Text[] chipCardNames;
        private TMP_Text[] chipCardSubtitles;
        private UnityEngine.UI.Button[] chipCardButtons;
        private UnityEngine.UI.Button invBackBtn;

        // Upgrade card elements
        private TMP_Text upgTerminalSubtitle;
        private TMP_Text upgDataBalanceText;
        private TMP_Text upgIntegrityLevelText;
        private TMP_Text upgIntegrityBtnLabel;
        private UnityEngine.UI.Button upgIntegrityBtn;
        private TMP_Text upgDamageLevelText;
        private TMP_Text upgDamageBtnLabel;
        private UnityEngine.UI.Button upgDamageBtn;
        private UnityEngine.UI.Button upgBackBtn;
        private TMP_Text upgFeedbackText;

        private ActivePanel activePanel = ActivePanel.None;
        private bool isGameplayScene;
        private bool wasRightTriggerPressed;
        private string activeUpgradeTerminalName = "AEGIS TERMINAL";
        private string selectedDetailMessage = string.Empty;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            Instance = null;
            IsOpen = false;
            closedFrameCount = -1;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void BootstrapOnLoad()
        {
            EnsureInstance();
        }

        public static InventoryMenuController EnsureInstance()
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("InventoryMenuManager");
            Instance = go.AddComponent<InventoryMenuController>();
            DontDestroyOnLoad(go);
            return Instance;
        }

        public static void OpenCheckpointUpgrade(string terminalName)
        {
            EnsureInstance().OpenUpgradePanel(terminalName);
        }

        public static void ShowAcquisitionToast(string title, string subtitle, Color accentColor)
        {
            EnsureInstance().ShowToastInternal(title, subtitle, accentColor);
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

            LoadResources();
            BuildUiHierarchy();

            SceneManager.sceneLoaded += HandleSceneLoaded;
            ProfileSaveSystem.DataBytesChanged += HandleDataBytesChanged;
            ProfileSaveSystem.ProgressionChanged += HandleProgressionChanged;

            RefreshForScene(SceneManager.GetActiveScene().name);
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            ProfileSaveSystem.DataBytesChanged -= HandleDataBytesChanged;
            ProfileSaveSystem.ProgressionChanged -= HandleProgressionChanged;

            if (IsOpen)
            {
                IsOpen = false;
                Time.timeScale = 1f;
            }

            if (whiteSquareSprite != null) Destroy(whiteSquareSprite);
            if (whiteTexture != null) Destroy(whiteTexture);
            if (Instance == this) Instance = null;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            RefreshForScene(scene.name);
        }

        private void HandleDataBytesChanged(int newTotal)
        {
            if (IsOpen)
                RefreshActivePanelContents();
        }

        private void HandleProgressionChanged()
        {
            if (IsOpen)
                RefreshActivePanelContents();
        }

        private void RefreshForScene(string sceneName)
        {
            ClosePanelImmediate(recordCloseFrame: false);

            isGameplayScene = !string.IsNullOrWhiteSpace(sceneName) &&
                              !string.Equals(sceneName, MainMenuSceneName, System.StringComparison.OrdinalIgnoreCase) &&
                              !string.Equals(sceneName, SelectProfileSceneName, System.StringComparison.OrdinalIgnoreCase) &&
                              !string.Equals(sceneName, OpeningCutsceneSceneName, System.StringComparison.OrdinalIgnoreCase) &&
                              !string.Equals(sceneName, TutorialIntroSceneName, System.StringComparison.OrdinalIgnoreCase);

            UpdateCornerButtonVisibility();

            if (isGameplayScene)
            {
                EnsureSceneEventSystem();
                CorruptedDataLeakPickup.SpawnIfPresentInScene(sceneName);
            }
        }

        private void UpdateCornerButtonVisibility()
        {
            if (quickBagButtonObject != null)
            {
                bool show = isGameplayScene && !IsOpen && !PauseMenuController.IsPaused;
                if (quickBagButtonObject.activeSelf != show)
                    quickBagButtonObject.SetActive(show);
            }
        }

        private void Update()
        {
            UpdateToastBanner();

            if (!isGameplayScene)
                return;

            UpdateCornerButtonVisibility();

            if (overlayGroup != null && overlayRoot != null && overlayRoot.activeSelf)
            {
                overlayGroup.alpha = Mathf.MoveTowards(overlayGroup.alpha, 1f, Time.unscaledDeltaTime / 0.14f);
            }

            if (SceneTransitionManager.IsTransitioning)
                return;

            bool inventoryKeyPressed = false;
            bool escOrBackPressed = false;

#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.iKey.wasPressedThisFrame)
                    inventoryKeyPressed = true;
                if (kb.escapeKey.wasPressedThisFrame)
                    escOrBackPressed = true;
            }

            bool anyGamepadActivity = false;
            float maxRightTrigger = 0f;
            for (int i = 0; i < Gamepad.all.Count; i++)
            {
                Gamepad pad = Gamepad.all[i];
                if (pad == null || !pad.added) continue;
                float rt = pad.rightTrigger.ReadValue();
                if (rt > maxRightTrigger) maxRightTrigger = rt;

                if (IsOpen && pad.buttonEast.wasPressedThisFrame)
                    escOrBackPressed = true;

                if (pad.leftStick.ReadValue().sqrMagnitude > 0.12f ||
                    pad.dpad.ReadValue().sqrMagnitude > 0.01f ||
                    pad.buttonSouth.wasPressedThisFrame)
                {
                    anyGamepadActivity = true;
                }
            }

            if (!wasRightTriggerPressed && maxRightTrigger > 0.5f)
            {
                wasRightTriggerPressed = true;
                inventoryKeyPressed = true;
            }
            else if (wasRightTriggerPressed && maxRightTrigger <= 0.35f)
            {
                wasRightTriggerPressed = false;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.I))
                inventoryKeyPressed = true;
            if (Input.GetKeyDown(KeyCode.Escape))
                escOrBackPressed = true;
#endif

            if (IsOpen)
            {
                if (escOrBackPressed || (inventoryKeyPressed && activePanel == ActivePanel.Inventory))
                {
                    ClosePanel();
                    return;
                }

#if ENABLE_INPUT_SYSTEM
                if (anyGamepadActivity &&
                    EventSystem.current != null &&
                    (EventSystem.current.currentSelectedGameObject == null ||
                     !EventSystem.current.currentSelectedGameObject.activeInHierarchy))
                {
                    SelectDefaultControlForActivePanel();
                }
#endif
                return;
            }

            // Don't open Inventory on top of the Pause Menu or while dead
            if (inventoryKeyPressed && !PauseMenuController.IsPaused)
            {
                PlayerHealthController health = FindPlayerHealth();
                if (health != null && health.IsDead) return;
                OpenInventoryPanel();
            }
        }

        public void OpenInventoryPanel()
        {
            if (!isGameplayScene || SceneTransitionManager.IsTransitioning) return;
            if (PauseMenuController.IsPauseMenuOpen) return;

            MinimapController.CloseIfOpen();
            EnsureSceneEventSystem();
            AudioManager.EnsureInstanceAndLoadClips();
            FreezePlayerEffectsBeforeOpen();

            AudioManager.Instance?.PlayButtonClick();
            IsOpen = true;
            activePanel = ActivePanel.Inventory;
            Time.timeScale = 0f;
            selectedDetailMessage = string.Empty;

            if (overlayRoot != null) overlayRoot.SetActive(true);
            if (overlayGroup != null) overlayGroup.alpha = 0f;
            if (inventoryCard != null) inventoryCard.SetActive(true);
            if (upgradeCard != null) upgradeCard.SetActive(false);

            RefreshInventoryView();
            UpdateCornerButtonVisibility();
            SelectDefaultControlForActivePanel();
        }

        public void OpenUpgradePanel(string terminalName)
        {
            if (!isGameplayScene || SceneTransitionManager.IsTransitioning) return;
            if (PauseMenuController.IsPauseMenuOpen) return;

            MinimapController.CloseIfOpen();
            EnsureSceneEventSystem();
            AudioManager.EnsureInstanceAndLoadClips();
            FreezePlayerEffectsBeforeOpen();

            AudioManager.Instance?.PlayButtonClick();
            activeUpgradeTerminalName = string.IsNullOrWhiteSpace(terminalName) ? "AEGIS TERMINAL" : terminalName.ToUpperInvariant();
            IsOpen = true;
            activePanel = ActivePanel.Upgrade;
            Time.timeScale = 0f;

            if (upgFeedbackText != null) upgFeedbackText.text = string.Empty;
            if (overlayRoot != null) overlayRoot.SetActive(true);
            if (overlayGroup != null) overlayGroup.alpha = 0f;
            if (inventoryCard != null) inventoryCard.SetActive(false);
            if (upgradeCard != null) upgradeCard.SetActive(true);

            RefreshUpgradeView();
            UpdateCornerButtonVisibility();
            SelectDefaultControlForActivePanel();
        }

        private void SelectDefaultControlForActivePanel()
        {
            if (EventSystem.current == null) return;

            if (activePanel == ActivePanel.Inventory)
            {
                if (chipCardButtons != null && chipCardButtons.Length > 0 && chipCardButtons[0] != null)
                {
                    EventSystem.current.SetSelectedGameObject(chipCardButtons[0].gameObject);
                }
                else if (invBackBtn != null)
                {
                    EventSystem.current.SetSelectedGameObject(invBackBtn.gameObject);
                }
            }
            else if (activePanel == ActivePanel.Upgrade)
            {
                if (upgIntegrityBtn != null && upgIntegrityBtn.interactable)
                {
                    EventSystem.current.SetSelectedGameObject(upgIntegrityBtn.gameObject);
                }
                else if (upgDamageBtn != null && upgDamageBtn.interactable)
                {
                    EventSystem.current.SetSelectedGameObject(upgDamageBtn.gameObject);
                }
                else if (upgBackBtn != null)
                {
                    EventSystem.current.SetSelectedGameObject(upgBackBtn.gameObject);
                }
            }
        }

        public void ClosePanel()
        {
            if (!IsOpen) return;
            AudioManager.Instance?.PlayButtonClick();
            ClosePanelImmediate(recordCloseFrame: true);
            UpdateCornerButtonVisibility();
        }

        private void ClosePanelImmediate(bool recordCloseFrame)
        {
            bool wasOpen = IsOpen;
            IsOpen = false;
            activePanel = ActivePanel.None;

            if (wasOpen)
            {
                if (!PauseMenuController.IsPauseMenuOpen)
                    Time.timeScale = 1f;
                if (recordCloseFrame)
                    closedFrameCount = Time.frameCount;
            }

            if (overlayRoot != null) overlayRoot.SetActive(false);
            if (inventoryCard != null) inventoryCard.SetActive(false);
            if (upgradeCard != null) upgradeCard.SetActive(false);

            if (EventSystem.current != null &&
                EventSystem.current.currentSelectedGameObject != null &&
                rootCanvas != null &&
                EventSystem.current.currentSelectedGameObject.transform.IsChildOf(rootCanvas.transform))
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }

        private static void FreezePlayerEffectsBeforeOpen()
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null)
            {
                player.GetComponent<PlayerCombatController>()?.ResetHitStop();
                player.GetComponent<PlayerHealthController>()?.CancelHealing();
            }
            AudioManager.Instance?.StopLoopSfx();
        }

        private void RefreshActivePanelContents()
        {
            if (activePanel == ActivePanel.Inventory) RefreshInventoryView();
            else if (activePanel == ActivePanel.Upgrade) RefreshUpgradeView();
        }

        private void RefreshInventoryView()
        {
            int dataBytes = ProfileSaveSystem.GetDataBytes();
            int keyCount = ProfileSaveSystem.GetCollectedBackupKeyCount();
            int equippedCount = ProfileSaveSystem.GetEquippedChipCount();

            if (invDataValueText != null) invDataValueText.text = $"{dataBytes:N0} DATA";
            if (invKeyCountText != null) invKeyCountText.text = $"BACKUP KEYS: {keyCount} / {BackupKeyCatalog.Length}";
            if (invChipHeaderText != null) invChipHeaderText.text = $"KERNEL CHIPS  (EQUIPPED {equippedCount} / {ProfileSaveSystem.MaxEquippedChips})";

            for (int i = 0; i < BackupKeyCatalog.Length; i++)
            {
                bool owned = ProfileSaveSystem.HasBackupKey(BackupKeyCatalog[i].Id);
                if (keySlotBgs != null && i < keySlotBgs.Length)
                    keySlotBgs[i].color = owned ? InnerCardEquippedBg : InnerCardLockedBg;
                if (keySlotIcons != null && i < keySlotIcons.Length)
                    keySlotIcons[i].color = owned ? Color.white : new Color(0.25f, 0.32f, 0.45f, 0.35f);
                if (keySlotLabels != null && i < keySlotLabels.Length)
                {
                    keySlotLabels[i].text = owned ? BackupKeyCatalog[i].ShortName : "LOCKED";
                    keySlotLabels[i].color = owned ? AccentGold : TextMuted;
                }
            }

            for (int i = 0; i < KernelChipCatalog.Length; i++)
            {
                ChipInfo chip = KernelChipCatalog[i];
                bool unlocked = ProfileSaveSystem.IsChipUnlocked(chip.Id);
                bool equipped = unlocked && ProfileSaveSystem.IsChipEquipped(chip.Id);

                if (chipCardBgs != null && i < chipCardBgs.Length)
                    chipCardBgs[i].color = equipped ? InnerCardEquippedBg : (unlocked ? InnerCardBg : InnerCardLockedBg);
                if (chipCardOutlines != null && i < chipCardOutlines.Length)
                    chipCardOutlines[i].effectColor = equipped ? AccentCyan : (unlocked ? AccentCyanDim : new Color(0.2f, 0.28f, 0.45f, 0.3f));
                if (chipCardIcons != null && i < chipCardIcons.Length)
                    chipCardIcons[i].color = unlocked ? Color.white : new Color(0.24f, 0.30f, 0.42f, 0.32f);
                if (chipCardNames != null && i < chipCardNames.Length)
                {
                    chipCardNames[i].text = unlocked ? chip.Name : "??? LOCKED";
                    chipCardNames[i].color = equipped ? AccentCyan : (unlocked ? TextPrimary : TextMuted);
                }
                if (chipCardSubtitles != null && i < chipCardSubtitles.Length)
                {
                    chipCardSubtitles[i].text = equipped
                        ? $"EQUIPPED  •  {chip.ShortStat}"
                        : (unlocked ? $"CLICK TO EQUIP  •  {chip.ShortStat}" : chip.Hint);
                    chipCardSubtitles[i].color = equipped ? AccentGreen : (unlocked ? TextSecondary : TextMuted);
                }
            }

            PlayerHealthController health = FindPlayerHealth();
            int curHp = health != null ? health.CurrentIntegrity : 5;
            int maxHp = health != null ? health.MaxIntegrity : (5 + ProfileSaveSystem.GetBonusMaxIntegrity());
            int dmgPct = Mathf.RoundToInt(ProfileSaveSystem.GetDamageMultiplier() * 100f);
            bool leaked = ProfileSaveSystem.HasActiveDataLeak();

            if (invStatsBarText != null)
            {
                string bufTag = leaked ? "<color=#FF5C8A>BUFFER 66% (LEAK!)</color>" : "BUFFER 100%";
                invStatsBarText.text = $"HP {curHp}/{maxHp}   •   ATK {dmgPct}%   •   {bufTag}";
            }

            if (string.IsNullOrEmpty(selectedDetailMessage))
            {
                if (invDetailTitleText != null) invDetailTitleText.text = leaked ? "WARNING: ACTIVE DATA LEAK" : "AETHEL-OS SYSTEM TELEMETRY";
                if (invDetailBodyText != null)
                {
                    invDetailBodyText.text = leaked && ProfileSaveSystem.TryGetDataLeak(out string leakScene, out _, out int leakAmt)
                        ? $"Recover {leakAmt} Data Bytes in {ProfileSaveSystem.GetLocationForScene(leakScene) ?? leakScene} to repair Buffer."
                        : "Click any unlocked Kernel Chip to Equip/Unequip (max 2 active slots).";
                    invDetailBodyText.color = leaked ? AccentCrimson : TextSecondary;
                }
            }
        }

        private void OnChipCardClicked(int index)
        {
            if (index < 0 || index >= KernelChipCatalog.Length) return;
            ChipInfo chip = KernelChipCatalog[index];

            if (!ProfileSaveSystem.IsChipUnlocked(chip.Id))
            {
                AudioManager.Instance?.PlayButtonClick();
                selectedDetailMessage = chip.Id;
                if (invDetailTitleText != null) invDetailTitleText.text = "LOCKED KERNEL CHIP";
                if (invDetailBodyText != null)
                {
                    invDetailBodyText.text = $"Location Hint: {chip.Hint}";
                    invDetailBodyText.color = TextSecondary;
                }
                return;
            }

            bool wasEquipped = ProfileSaveSystem.IsChipEquipped(chip.Id);
            bool toggled = ProfileSaveSystem.ToggleEquipChip(chip.Id);
            selectedDetailMessage = chip.Id;

            if (!toggled && !wasEquipped)
            {
                AudioManager.Instance?.PlayButtonClick();
                if (invDetailTitleText != null) invDetailTitleText.text = "ALL 2 CHIP SLOTS FULL";
                if (invDetailBodyText != null)
                {
                    invDetailBodyText.text = "Unequip an active chip first before equipping " + chip.Name + ".";
                    invDetailBodyText.color = AccentCrimson;
                }
                return;
            }

            AudioManager.Instance?.PlaySfx(AudioManager.Instance.healCompleteSfx, 0.55f, 0.08f);
            PlayerHealthController health = FindPlayerHealth();
            if (health != null)
            {
                health.RefreshStatsFromProgression();
                health.SaveProgress();
            }

            if (invDetailTitleText != null) invDetailTitleText.text = $"{chip.Name} ({(wasEquipped ? "UNEQUIPPED" : "EQUIPPED")})";
            if (invDetailBodyText != null)
            {
                invDetailBodyText.text = chip.Description;
                invDetailBodyText.color = wasEquipped ? TextSecondary : AccentGreen;
            }
            RefreshInventoryView();
        }

        private void RefreshUpgradeView()
        {
            int dataBytes = ProfileSaveSystem.GetDataBytes();
            if (upgTerminalSubtitle != null) upgTerminalSubtitle.text = activeUpgradeTerminalName;
            if (upgDataBalanceText != null) upgDataBalanceText.text = $"{dataBytes:N0} DATA AVAILABLE";

            int hpLv = ProfileSaveSystem.GetIntegrityUpgradeLevel();
            int hpCost = ProfileSaveSystem.GetNextIntegrityUpgradeCost();
            if (upgIntegrityLevelText != null) upgIntegrityLevelText.text = $"LEVEL {hpLv} / {ProfileSaveSystem.MaxIntegrityUpgradeLevel}   (+{hpLv} MAX HP)";
            if (upgIntegrityBtnLabel != null) upgIntegrityBtnLabel.text = hpCost >= 0 ? $"UPGRADE  •  {hpCost} DATA" : "MAX LEVEL";
            if (upgIntegrityBtn != null) upgIntegrityBtn.interactable = hpCost >= 0 && dataBytes >= hpCost;

            int dmgLv = ProfileSaveSystem.GetDamageUpgradeLevel();
            int dmgCost = ProfileSaveSystem.GetNextDamageUpgradeCost();
            if (upgDamageLevelText != null) upgDamageLevelText.text = $"LEVEL {dmgLv} / {ProfileSaveSystem.MaxDamageUpgradeLevel}   (+{dmgLv * 25}% DMG)";
            if (upgDamageBtnLabel != null) upgDamageBtnLabel.text = dmgCost >= 0 ? $"UPGRADE  •  {dmgCost} DATA" : "MAX LEVEL";
            if (upgDamageBtn != null) upgDamageBtn.interactable = dmgCost >= 0 && dataBytes >= dmgCost;

            if (activePanel == ActivePanel.Upgrade && EventSystem.current != null)
            {
                GameObject current = EventSystem.current.currentSelectedGameObject;
                UnityEngine.UI.Button currentBtn = current != null ? current.GetComponent<UnityEngine.UI.Button>() : null;
                if (currentBtn == null || !currentBtn.interactable)
                {
                    SelectDefaultControlForActivePanel();
                }
            }
        }

        private void OnPurchaseIntegrityUpgrade()
        {
            if (ProfileSaveSystem.TryPurchaseIntegrityUpgrade())
            {
                PlayerHealthController health = FindPlayerHealth();
                if (health != null)
                {
                    health.RefreshStatsFromProgression(healBonusDelta: true);
                    health.SaveProgress();
                }
                AudioManager.Instance?.PlaySfx(AudioManager.Instance.healCompleteSfx, 0.80f);
                if (upgFeedbackText != null)
                {
                    upgFeedbackText.text = "INTEGRITY MATRIX UPGRADED! (+1 MAX HP)";
                    upgFeedbackText.color = AccentGreen;
                }
            }
            else
            {
                AudioManager.Instance?.PlayButtonClick();
                if (upgFeedbackText != null)
                {
                    upgFeedbackText.text = "INSUFFICIENT DATA BYTES";
                    upgFeedbackText.color = AccentCrimson;
                }
            }
            RefreshUpgradeView();
        }

        private void OnPurchaseDamageUpgrade()
        {
            if (ProfileSaveSystem.TryPurchaseDamageUpgrade())
            {
                PlayerHealthController health = FindPlayerHealth();
                health?.SaveProgress();
                AudioManager.Instance?.PlaySfx(AudioManager.Instance.healCompleteSfx, 0.80f);
                if (upgFeedbackText != null)
                {
                    upgFeedbackText.text = "NEEDLE OVERDRIVE UPGRADED! (+25% DAMAGE)";
                    upgFeedbackText.color = AccentGreen;
                }
            }
            else
            {
                AudioManager.Instance?.PlayButtonClick();
                if (upgFeedbackText != null)
                {
                    upgFeedbackText.text = "INSUFFICIENT DATA BYTES";
                    upgFeedbackText.color = AccentCrimson;
                }
            }
            RefreshUpgradeView();
        }

        private void ShowToastInternal(string title, string subtitle, Color accentColor)
        {
            if (toastGroup == null) return;
            if (toastTitleText != null)
            {
                toastTitleText.text = title;
                toastTitleText.color = accentColor;
            }
            if (toastSubText != null) toastSubText.text = subtitle;
            if (toastBorder != null) toastBorder.color = accentColor;

            toastTimer = 3.2f;
            toastGroup.gameObject.SetActive(true);
            toastGroup.alpha = 1f;
        }

        private void UpdateToastBanner()
        {
            if (toastGroup == null || !toastGroup.gameObject.activeSelf) return;

            toastTimer -= Time.unscaledDeltaTime;
            if (toastTimer <= 0f)
            {
                toastGroup.alpha = 0f;
                toastGroup.gameObject.SetActive(false);
            }
            else if (toastTimer < 0.45f)
            {
                toastGroup.alpha = Mathf.Clamp01(toastTimer / 0.45f);
            }
        }

        private static void EnsureSceneEventSystem()
        {
            if (EventSystem.current != null || FindAnyObjectByType<EventSystem>() != null)
                return;

#if ENABLE_INPUT_SYSTEM
            GameObject esGo = new GameObject("GameplayEventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            esGo.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
#else
            new GameObject("GameplayEventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
#endif
        }

        private static PlayerHealthController FindPlayerHealth()
        {
            GameObject player = GameObject.FindWithTag("Player");
            return player != null ? player.GetComponent<PlayerHealthController>() : null;
        }

        private void LoadResources()
        {
            uiFont = Resources.Load<TMP_FontAsset>(DefaultTmpFontPath);
            if (uiFont == null && TMP_Settings.defaultFontAsset != null)
                uiFont = TMP_Settings.defaultFontAsset;

            inventoryFrameSprite = Resources.Load<Sprite>(InventoryFramePath);
            upgradeFrameSprite = Resources.Load<Sprite>(UpgradeFramePath);
            backButtonSprite = Resources.Load<Sprite>(BackButtonPath);
            buttonFrameSprite = Resources.Load<Sprite>(ButtonFramePath);
            dataPacketSprite = Resources.Load<Sprite>(DataPacketIconPath);
            backupKeySprite = Resources.Load<Sprite>(BackupKeyIconPath);
            kernelChipSprite = Resources.Load<Sprite>(KernelChipIconPath);
            heartSprite = Resources.Load<Sprite>(HeartIconPath);

            whiteTexture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            whiteTexture.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            whiteTexture.Apply();
            whiteSquareSprite = Sprite.Create(whiteTexture, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 100f);
        }

        #region UI Hierarchy Builder (MainMenu Crystalline Style @ 1920x1080)

        private void BuildUiHierarchy()
        {
            GameObject canvasGo = new GameObject(
                "InventoryMenuCanvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(UnityEngine.UI.CanvasScaler),
                typeof(UnityEngine.UI.GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);

            rootCanvas = canvasGo.GetComponent<Canvas>();
            rootCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            rootCanvas.sortingOrder = 95;

            UnityEngine.UI.CanvasScaler scaler = canvasGo.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            BuildQuickInventoryCornerButton(canvasGo.transform);
            BuildToastBanner(canvasGo.transform);

            overlayRoot = new GameObject("InventoryOverlayRoot", typeof(RectTransform), typeof(CanvasGroup));
            overlayRoot.transform.SetParent(canvasGo.transform, false);
            StretchFull(overlayRoot.GetComponent<RectTransform>());
            overlayGroup = overlayRoot.GetComponent<CanvasGroup>();
            overlayGroup.alpha = 0f;

            UnityEngine.UI.Image backdrop = CreateImage("DimBackdrop", overlayRoot.transform, whiteSquareSprite, BackdropColor, raycastTarget: true);
            StretchFull(backdrop.rectTransform);

            BuildInventoryCard(overlayRoot.transform);
            BuildUpgradeCard(overlayRoot.transform);

            overlayRoot.SetActive(false);
        }

        private void BuildQuickInventoryCornerButton(Transform parent)
        {
            quickBagButtonObject = new GameObject(
                "QuickInventoryButton",
                typeof(RectTransform),
                typeof(UnityEngine.UI.Image),
                typeof(UnityEngine.UI.Button),
                typeof(UnityEngine.UI.Outline));
            quickBagButtonObject.transform.SetParent(parent, false);

            RectTransform rect = quickBagButtonObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-94f, -24f);
            rect.sizeDelta = new Vector2(54f, 54f);

            UnityEngine.UI.Image bg = quickBagButtonObject.GetComponent<UnityEngine.UI.Image>();
            bg.sprite = whiteSquareSprite;
            bg.color = new Color(0.035f, 0.085f, 0.28f, 0.72f);
            bg.raycastTarget = true;

            UnityEngine.UI.Outline border = quickBagButtonObject.GetComponent<UnityEngine.UI.Outline>();
            border.effectColor = new Color(0.24f, 0.88f, 1f, 0.65f);
            border.effectDistance = new Vector2(1.8f, -1.8f);

            if (kernelChipSprite != null)
            {
                UnityEngine.UI.Image icon = CreateImage("BagIcon", quickBagButtonObject.transform, kernelChipSprite, Color.white, raycastTarget: false);
                icon.preserveAspect = true;
                SetCenterRect(icon.rectTransform, Vector2.zero, new Vector2(36f, 36f));
            }
            else
            {
                CreateText("InvLbl", quickBagButtonObject.transform, "I", 16f, FontStyles.Bold, TextPrimary, TextAlignmentOptions.Center, Vector2.zero, new Vector2(46f, 24f));
            }

            UnityEngine.UI.Button btn = quickBagButtonObject.GetComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = bg;
            btn.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            btn.onClick.AddListener(OpenInventoryPanel);

            quickBagButtonObject.SetActive(false);
        }

        private void BuildToastBanner(Transform parent)
        {
            GameObject toastGo = new GameObject("CyberToastBanner", typeof(RectTransform), typeof(CanvasGroup), typeof(UnityEngine.UI.Image));
            toastGo.transform.SetParent(parent, false);

            RectTransform rect = toastGo.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -26f);
            rect.sizeDelta = new Vector2(560f, 78f);

            toastGroup = toastGo.GetComponent<CanvasGroup>();
            toastGroup.blocksRaycasts = false;
            toastGroup.interactable = false;

            UnityEngine.UI.Image bg = toastGo.GetComponent<UnityEngine.UI.Image>();
            bg.sprite = whiteSquareSprite;
            bg.color = new Color(0.025f, 0.060f, 0.210f, 0.92f);
            bg.raycastTarget = false;

            toastBorder = CreateImage("TopAccentLine", toastGo.transform, whiteSquareSprite, AccentCyan, raycastTarget: false);
            RectTransform lineRect = toastBorder.rectTransform;
            lineRect.anchorMin = new Vector2(0f, 1f);
            lineRect.anchorMax = new Vector2(1f, 1f);
            lineRect.pivot = new Vector2(0.5f, 1f);
            lineRect.sizeDelta = new Vector2(0f, 4f);

            toastTitleText = CreateText("ToastTitle", toastGo.transform, "", 22f, FontStyles.Bold, AccentCyan,
                TextAlignmentOptions.Center, new Vector2(0f, 12f), new Vector2(520f, 30f), characterSpacing: 3f);
            toastSubText = CreateText("ToastSub", toastGo.transform, "", 15f, FontStyles.Normal, TextPrimary,
                TextAlignmentOptions.Center, new Vector2(0f, -18f), new Vector2(520f, 24f));

            toastGo.SetActive(false);
        }

        private void BuildInventoryCard(Transform parent)
        {
            inventoryCard = CreateCrystalFrame("InventoryCard", parent, inventoryFrameSprite, "INVENTORY", new Vector2(620f, 930f));

            // Top currency & key summary row
            if (dataPacketSprite != null)
            {
                UnityEngine.UI.Image dataIcon = CreateImage("DataIcon", inventoryCard.transform, dataPacketSprite, Color.white, raycastTarget: false);
                dataIcon.preserveAspect = true;
                SetCenterRect(dataIcon.rectTransform, new Vector2(-194f, 250f), new Vector2(32f, 32f));
            }
            invDataValueText = CreateText("DataVal", inventoryCard.transform, "0 DATA", 20f, FontStyles.Bold, AccentCyan,
                TextAlignmentOptions.MidlineLeft, new Vector2(-88f, 250f), new Vector2(170f, 30f), characterSpacing: 2f);
            invKeyCountText = CreateText("KeySummary", inventoryCard.transform, "BACKUP KEYS: 0 / 3", 17f, FontStyles.Bold, AccentGold,
                TextAlignmentOptions.MidlineRight, new Vector2(114f, 250f), new Vector2(204f, 28f), characterSpacing: 1.5f);

            UnityEngine.UI.Image div1 = CreateImage("Div1", inventoryCard.transform, whiteSquareSprite, AccentCyanDim, raycastTarget: false);
            SetCenterRect(div1.rectTransform, new Vector2(0f, 224f), new Vector2(424f, 2f));

            // 3 Backup Key Slots
            keySlotBgs = new UnityEngine.UI.Image[BackupKeyCatalog.Length];
            keySlotIcons = new UnityEngine.UI.Image[BackupKeyCatalog.Length];
            keySlotLabels = new TMP_Text[BackupKeyCatalog.Length];

            for (int i = 0; i < BackupKeyCatalog.Length; i++)
            {
                float x = (i - 1) * 144f;
                UnityEngine.UI.Image slotBg = CreateImage($"KeySlot_{i}", inventoryCard.transform, whiteSquareSprite, InnerCardLockedBg, raycastTarget: false);
                SetCenterRect(slotBg.rectTransform, new Vector2(x, 162f), new Vector2(134f, 102f));
                UnityEngine.UI.Outline o = slotBg.gameObject.AddComponent<UnityEngine.UI.Outline>();
                o.effectColor = AccentCyanDim;
                o.effectDistance = new Vector2(1.4f, -1.4f);

                UnityEngine.UI.Image icon = CreateImage($"KeyIcon_{i}", slotBg.transform, backupKeySprite != null ? backupKeySprite : whiteSquareSprite, Color.white, raycastTarget: false);
                icon.preserveAspect = true;
                SetCenterRect(icon.rectTransform, new Vector2(0f, 12f), new Vector2(62f, 62f));

                TMP_Text lbl = CreateText($"KeyLbl_{i}", slotBg.transform, "LOCKED", 13.5f, FontStyles.Bold, TextMuted,
                    TextAlignmentOptions.Center, new Vector2(0f, -34f), new Vector2(124f, 22f), characterSpacing: 1.5f);

                keySlotBgs[i] = slotBg;
                keySlotIcons[i] = icon;
                keySlotLabels[i] = lbl;
            }

            // Kernel Chips Header
            invChipHeaderText = CreateText("ChipHeader", inventoryCard.transform, "KERNEL CHIPS  (EQUIPPED 0 / 2)", 17f, FontStyles.Bold, TextPrimary,
                TextAlignmentOptions.Center, new Vector2(0f, 88f), new Vector2(430f, 26f), characterSpacing: 2f);

            // 4 Clickable Kernel Chip Cards (2x2 grid)
            chipCardBgs = new UnityEngine.UI.Image[KernelChipCatalog.Length];
            chipCardOutlines = new UnityEngine.UI.Outline[KernelChipCatalog.Length];
            chipCardIcons = new UnityEngine.UI.Image[KernelChipCatalog.Length];
            chipCardNames = new TMP_Text[KernelChipCatalog.Length];
            chipCardSubtitles = new TMP_Text[KernelChipCatalog.Length];
            chipCardButtons = new UnityEngine.UI.Button[KernelChipCatalog.Length];

            for (int i = 0; i < KernelChipCatalog.Length; i++)
            {
                int col = i % 2;
                int row = i / 2;
                float x = (col == 0) ? -108f : 108f;
                float y = (row == 0) ? 24f : -68f;

                GameObject cardGo = new GameObject($"ChipCard_{i}", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button), typeof(UnityEngine.UI.Outline));
                cardGo.transform.SetParent(inventoryCard.transform, false);
                SetCenterRect(cardGo.GetComponent<RectTransform>(), new Vector2(x, y), new Vector2(206f, 82f));

                UnityEngine.UI.Image bg = cardGo.GetComponent<UnityEngine.UI.Image>();
                bg.sprite = whiteSquareSprite;
                bg.color = InnerCardLockedBg;
                bg.raycastTarget = true;

                UnityEngine.UI.Outline ol = cardGo.GetComponent<UnityEngine.UI.Outline>();
                ol.effectColor = AccentCyanDim;
                ol.effectDistance = new Vector2(1.5f, -1.5f);

                UnityEngine.UI.Image icon = CreateImage($"ChipIcon_{i}", cardGo.transform, kernelChipSprite != null ? kernelChipSprite : whiteSquareSprite, Color.white, raycastTarget: false);
                icon.preserveAspect = true;
                SetCenterRect(icon.rectTransform, new Vector2(-72f, 0f), new Vector2(46f, 46f));

                TMP_Text nameLbl = CreateText($"ChipName_{i}", cardGo.transform, "LOCKED", 13.5f, FontStyles.Bold, TextPrimary,
                    TextAlignmentOptions.MidlineLeft, new Vector2(26f, 14f), new Vector2(138f, 24f), characterSpacing: 0.5f);
                TMP_Text subLbl = CreateText($"ChipSub_{i}", cardGo.transform, "", 11.5f, FontStyles.Normal, TextSecondary,
                    TextAlignmentOptions.MidlineLeft, new Vector2(26f, -14f), new Vector2(138f, 28f));
                subLbl.textWrappingMode = TextWrappingModes.Normal;

                int capturedIdx = i;
                UnityEngine.UI.Button btn = cardGo.GetComponent<UnityEngine.UI.Button>();
                btn.targetGraphic = bg;
                btn.onClick.AddListener(() => OnChipCardClicked(capturedIdx));

                chipCardBgs[i] = bg;
                chipCardOutlines[i] = ol;
                chipCardIcons[i] = icon;
                chipCardNames[i] = nameLbl;
                chipCardSubtitles[i] = subLbl;
                chipCardButtons[i] = btn;
            }

            // Detail & Telemetry Box
            UnityEngine.UI.Image detailBox = CreateImage("DetailBox", inventoryCard.transform, whiteSquareSprite, InnerCardBg, raycastTarget: false);
            SetCenterRect(detailBox.rectTransform, new Vector2(0f, -172f), new Vector2(424f, 94f));
            UnityEngine.UI.Outline detailOl = detailBox.gameObject.AddComponent<UnityEngine.UI.Outline>();
            detailOl.effectColor = AccentCyanDim;
            detailOl.effectDistance = new Vector2(1.3f, -1.3f);

            invDetailTitleText = CreateText("DetailTitle", detailBox.transform, "AETHEL-OS TELEMETRY", 15f, FontStyles.Bold, AccentCyan,
                TextAlignmentOptions.Center, new Vector2(0f, 28f), new Vector2(400f, 22f), characterSpacing: 1.5f);
            invDetailBodyText = CreateText("DetailBody", detailBox.transform, "", 13f, FontStyles.Normal, TextSecondary,
                TextAlignmentOptions.Center, new Vector2(0f, 2f), new Vector2(400f, 32f));
            invDetailBodyText.textWrappingMode = TextWrappingModes.Normal;
            invStatsBarText = CreateText("StatsBar", detailBox.transform, "", 13.5f, FontStyles.Bold, TextPrimary,
                TextAlignmentOptions.Center, new Vector2(0f, -30f), new Vector2(400f, 22f));

            // Ornate MainMenu Back Button
            invBackBtn = CreateBackButton("InvBackButton", inventoryCard.transform, new Vector2(0f, -280f), new Vector2(264f, 88f));
            invBackBtn.onClick.AddListener(ClosePanel);

            // Explicit 2D navigation for Gamepad D-Pad / Left Stick across the 2x2 Chip grid and Back button
            if (chipCardButtons != null && chipCardButtons.Length >= 4)
            {
                chipCardButtons[0].navigation = new UnityEngine.UI.Navigation
                {
                    mode = UnityEngine.UI.Navigation.Mode.Explicit,
                    selectOnRight = chipCardButtons[1],
                    selectOnLeft = chipCardButtons[1],
                    selectOnDown = chipCardButtons[2],
                    selectOnUp = invBackBtn
                };
                chipCardButtons[1].navigation = new UnityEngine.UI.Navigation
                {
                    mode = UnityEngine.UI.Navigation.Mode.Explicit,
                    selectOnLeft = chipCardButtons[0],
                    selectOnRight = chipCardButtons[0],
                    selectOnDown = chipCardButtons[3],
                    selectOnUp = invBackBtn
                };
                chipCardButtons[2].navigation = new UnityEngine.UI.Navigation
                {
                    mode = UnityEngine.UI.Navigation.Mode.Explicit,
                    selectOnRight = chipCardButtons[3],
                    selectOnLeft = chipCardButtons[3],
                    selectOnUp = chipCardButtons[0],
                    selectOnDown = invBackBtn
                };
                chipCardButtons[3].navigation = new UnityEngine.UI.Navigation
                {
                    mode = UnityEngine.UI.Navigation.Mode.Explicit,
                    selectOnLeft = chipCardButtons[2],
                    selectOnRight = chipCardButtons[2],
                    selectOnUp = chipCardButtons[1],
                    selectOnDown = invBackBtn
                };
                invBackBtn.navigation = new UnityEngine.UI.Navigation
                {
                    mode = UnityEngine.UI.Navigation.Mode.Explicit,
                    selectOnUp = chipCardButtons[2],
                    selectOnDown = chipCardButtons[0]
                };
            }

            inventoryCard.SetActive(false);
        }

        private void BuildUpgradeCard(Transform parent)
        {
            upgradeCard = CreateCrystalFrame("UpgradeCard", parent, upgradeFrameSprite, "UPGRADE", new Vector2(620f, 930f));

            upgTerminalSubtitle = CreateText("TermSub", upgradeCard.transform, "AEGIS TERMINAL", 16f, FontStyles.Bold, TextSecondary,
                TextAlignmentOptions.Center, new Vector2(0f, 256f), new Vector2(420f, 24f), characterSpacing: 4f);

            if (dataPacketSprite != null)
            {
                UnityEngine.UI.Image icon = CreateImage("UpgDataIcon", upgradeCard.transform, dataPacketSprite, Color.white, raycastTarget: false);
                icon.preserveAspect = true;
                SetCenterRect(icon.rectTransform, new Vector2(-128f, 220f), new Vector2(32f, 32f));
            }
            upgDataBalanceText = CreateText("UpgDataBal", upgradeCard.transform, "0 DATA AVAILABLE", 21f, FontStyles.Bold, AccentCyan,
                TextAlignmentOptions.Center, new Vector2(18f, 220f), new Vector2(300f, 30f), characterSpacing: 2f);

            UnityEngine.UI.Image div = CreateImage("UpgDiv", upgradeCard.transform, whiteSquareSprite, AccentCyanDim, raycastTarget: false);
            SetCenterRect(div.rectTransform, new Vector2(0f, 192f), new Vector2(420f, 2f));

            // Upgrade Row 1: INTEGRITY MATRIX (+1 Max HP)
            BuildUpgradeRow(
                upgradeCard.transform,
                "IntegrityUpg",
                heartSprite,
                "INTEGRITY MATRIX",
                "Permanently adds +1 Max Integrity Heart.",
                new Vector2(0f, 94f),
                out upgIntegrityLevelText,
                out upgIntegrityBtn,
                out upgIntegrityBtnLabel);
            upgIntegrityBtn.onClick.AddListener(OnPurchaseIntegrityUpgrade);

            // Upgrade Row 2: NEEDLE OVERDRIVE (+25% Damage)
            BuildUpgradeRow(
                upgradeCard.transform,
                "DamageUpg",
                kernelChipSprite,
                "NEEDLE OVERDRIVE",
                "Permanently adds +25% Slash, Pogo & Counter DMG.",
                new Vector2(0f, -72f),
                out upgDamageLevelText,
                out upgDamageBtn,
                out upgDamageBtnLabel);
            upgDamageBtn.onClick.AddListener(OnPurchaseDamageUpgrade);

            upgFeedbackText = CreateText("UpgFeedback", upgradeCard.transform, "", 15f, FontStyles.Bold, AccentGreen,
                TextAlignmentOptions.Center, new Vector2(0f, -182f), new Vector2(430f, 26f), characterSpacing: 1.5f);

            upgBackBtn = CreateBackButton("UpgBackButton", upgradeCard.transform, new Vector2(0f, -270f), new Vector2(276f, 92f));
            upgBackBtn.onClick.AddListener(ClosePanel);

            upgradeCard.SetActive(false);
        }

        private void BuildUpgradeRow(
            Transform parent,
            string prefix,
            Sprite iconSprite,
            string title,
            string desc,
            Vector2 anchoredPos,
            out TMP_Text levelText,
            out UnityEngine.UI.Button actionButton,
            out TMP_Text buttonLabel)
        {
            UnityEngine.UI.Image box = CreateImage(prefix, parent, whiteSquareSprite, InnerCardBg, raycastTarget: false);
            SetCenterRect(box.rectTransform, anchoredPos, new Vector2(424f, 146f));
            UnityEngine.UI.Outline ol = box.gameObject.AddComponent<UnityEngine.UI.Outline>();
            ol.effectColor = AccentCyanDim;
            ol.effectDistance = new Vector2(1.5f, -1.5f);

            if (iconSprite != null)
            {
                UnityEngine.UI.Image ic = CreateImage($"{prefix}_Icon", box.transform, iconSprite, Color.white, raycastTarget: false);
                ic.preserveAspect = true;
                SetCenterRect(ic.rectTransform, new Vector2(-164f, 24f), new Vector2(58f, 58f));
            }

            CreateText($"{prefix}_Title", box.transform, title, 19f, FontStyles.Bold, TextPrimary,
                TextAlignmentOptions.MidlineLeft, new Vector2(30f, 44f), new Vector2(310f, 26f), characterSpacing: 2f);
            levelText = CreateText($"{prefix}_Lv", box.transform, "LEVEL 0", 14.5f, FontStyles.Bold, AccentCyan,
                TextAlignmentOptions.MidlineLeft, new Vector2(30f, 20f), new Vector2(310f, 22f));
            CreateText($"{prefix}_Desc", box.transform, desc, 13.5f, FontStyles.Normal, TextSecondary,
                TextAlignmentOptions.MidlineLeft, new Vector2(30f, -4f), new Vector2(310f, 22f));

            GameObject btnGo = new GameObject($"{prefix}_Btn", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            btnGo.transform.SetParent(box.transform, false);
            SetCenterRect(btnGo.GetComponent<RectTransform>(), new Vector2(0f, -44f), new Vector2(276f, 46f));

            UnityEngine.UI.Image btnImg = btnGo.GetComponent<UnityEngine.UI.Image>();
            btnImg.raycastTarget = true;
            if (buttonFrameSprite != null)
            {
                btnImg.sprite = buttonFrameSprite;
                btnImg.preserveAspect = false;
                btnImg.color = Color.white;
            }
            else
            {
                btnImg.sprite = whiteSquareSprite;
                btnImg.color = InnerCardEquippedBg;
            }

            actionButton = btnGo.GetComponent<UnityEngine.UI.Button>();
            actionButton.targetGraphic = btnImg;
            buttonLabel = CreateText($"{prefix}_BtnLbl", btnGo.transform, "UPGRADE", 15f, FontStyles.Bold, TextPrimary,
                TextAlignmentOptions.Center, Vector2.zero, new Vector2(236f, 28f), characterSpacing: 2f);
        }

        private GameObject CreateCrystalFrame(string name, Transform parent, Sprite frameSprite, string fallbackTitle, Vector2 size)
        {
            GameObject card = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            card.transform.SetParent(parent, false);
            SetCenterRect(card.GetComponent<RectTransform>(), Vector2.zero, size);

            UnityEngine.UI.Image bg = card.GetComponent<UnityEngine.UI.Image>();
            bg.raycastTarget = true;
            if (frameSprite != null)
            {
                bg.sprite = frameSprite;
                bg.preserveAspect = true;
                bg.color = Color.white;
            }
            else
            {
                bg.sprite = whiteSquareSprite;
                bg.color = new Color(0.045f, 0.125f, 0.42f, 0.96f);
                CreateText("FallbackTitle", card.transform, fallbackTitle, 38f, FontStyles.Bold, TextPrimary,
                    TextAlignmentOptions.Center, new Vector2(0f, size.y * 0.38f), new Vector2(size.x * 0.8f, 50f), characterSpacing: 5f);
            }
            return card;
        }

        private UnityEngine.UI.Button CreateBackButton(string name, Transform parent, Vector2 anchoredPos, Vector2 size)
        {
            GameObject btnGo = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            btnGo.transform.SetParent(parent, false);
            SetCenterRect(btnGo.GetComponent<RectTransform>(), anchoredPos, size);

            UnityEngine.UI.Image img = btnGo.GetComponent<UnityEngine.UI.Image>();
            img.raycastTarget = true;
            if (backButtonSprite != null)
            {
                img.sprite = backButtonSprite;
                img.preserveAspect = true;
                img.color = Color.white;
            }
            else
            {
                img.sprite = whiteSquareSprite;
                img.color = InnerCardEquippedBg;
                CreateText("Lbl", btnGo.transform, "BACK", 20f, FontStyles.Bold, TextPrimary, TextAlignmentOptions.Center, Vector2.zero, size);
            }

            UnityEngine.UI.Button btn = btnGo.GetComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = img;
            return btn;
        }

        private static UnityEngine.UI.Image CreateImage(string name, Transform parent, Sprite sprite, Color color, bool raycastTarget)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            go.transform.SetParent(parent, false);
            UnityEngine.UI.Image img = go.GetComponent<UnityEngine.UI.Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = raycastTarget;
            return img;
        }

        private TMP_Text CreateText(
            string name,
            Transform parent,
            string content,
            float fontSize,
            FontStyles style,
            Color color,
            TextAlignmentOptions alignment,
            Vector2 anchoredPos,
            Vector2 size,
            float characterSpacing = 0f)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            SetCenterRect(go.GetComponent<RectTransform>(), anchoredPos, size);

            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            if (uiFont != null) tmp.font = uiFont;
            tmp.text = content;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.characterSpacing = characterSpacing;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void StretchFull(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void SetCenterRect(RectTransform rect, Vector2 anchoredPos, Vector2 size)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;
        }

        #endregion
    }
}
