using System.Collections;
using KernelKnight.Combat;
using KernelKnight.Player;
using KernelKnight.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace KernelKnight.Environment
{
    public sealed class TutorialIntroController : MonoBehaviour
    {
        private enum TutorialStage
        {
            MoveWASD,
            JumpAndSuperJump,
            Dash,
            Attack,
            WalkToNarrative,
            Narrative,
            Finished
        }

        private static readonly string[] NarrativeLines =
        {
            "Di balik layar kaca yang tenang, kerajaan digital Aethel-OS pernah berdiri stabil—hingga satu klik ceroboh The User membuka lampiran mencurigakan.",
            "Dari celah itu, infeksi malware bernama The Breach menyebar dari dalam, menghancurkan pertahanan dan melilit inti sistem.",
            "Kau adalah Bit, protokol pemindai heuristik mungil yang kesadarannya menyala kembali dari tidur panjang di pinggiran Aethel Citadel.",
            "Dengan senjata jarum Cleanse-Needle yang tersisa, hanya kau yang mampu menembus kekacauan ini.",
            "Bangkitlah, Bit—temukan sumber kerusakan, dan pulihkan Aethel-OS."
        };

        private static readonly string[] BootCompleteLines =
        {
            "Protokol pemindaian dasar aktif. Cleanse-Needle terkalibrasi penuh.",
            "Melangkah keluar menuju Teras Atas Aethel Citadel..."
        };

        // Palette tokens matching AEGIS MainMenu / PauseMenu aesthetic
        private static readonly Color AccentCyan = new Color(0.24f, 0.88f, 1f, 1f);
        private static readonly Color AccentCyanDim = new Color(0.18f, 0.60f, 0.80f, 0.55f);
        private static readonly Color CompletedGreen = new Color(0.35f, 1f, 0.65f, 1f);
        private static readonly Color CompletedBg = new Color(0.05f, 0.24f, 0.16f, 0.90f);
        private static readonly Color KeyBadgeBg = new Color(0.04f, 0.08f, 0.18f, 0.92f);
        private static readonly Color TextPrimary = new Color(0.90f, 0.96f, 1f, 1f);
        private static readonly Color TextSecondary = new Color(0.62f, 0.78f, 0.92f, 1f);

        private sealed class KeyBadge
        {
            public Image Background;
            public Image Border;
            public TMP_Text Label;
            public bool Completed;

            public void SetCompleted(bool completed)
            {
                if (Completed == completed) return;
                Completed = completed;
                if (Background != null) Background.color = completed ? CompletedBg : KeyBadgeBg;
                if (Border != null) Border.color = completed ? CompletedGreen : AccentCyanDim;
                if (Label != null) Label.color = completed ? CompletedGreen : TextPrimary;
            }
        }

        [Header("Scene References")]
        [SerializeField] private Transform playerTransform;
        [SerializeField] private Camera targetCamera;
        private SpriteRenderer floorLineRenderer;
        [SerializeField] private BoxCollider2D temporaryRightWall;
        [SerializeField] private GameObject groundEnemyPrefab;
        [SerializeField] private TMP_FontAsset uiFont;
        [SerializeField] private string nextGameplayScene = "Room1_AethelCitadel";

        [Header("Tuning")]
        [SerializeField] private float floorSurfaceY = 0f;
        [SerializeField] private float walkDistanceAfterSuccess = 7.0f;
        [SerializeField] private float walkDistanceToNarrative = 8.0f;
        [SerializeField] private float enemySpawnOffsetX = 6.5f;
        [SerializeField] private float cameraFollowSmooth = 7.5f;
        [SerializeField] private float cameraBaseY = 2.6f;

        private PlayerController playerController;
        private PlayerInputHandler inputHandler;
        private PlayerHealthController healthController;
        private PlayerCombatController combatController;
        private Rigidbody2D playerRb;
        private SpriteRenderer playerSprite;

        private Canvas rootCanvas;
        private RectTransform promptRoot;
        private CanvasGroup promptGroup;
        private TMP_Text titleText;
        private TMP_Text subtitleText;
        private RectTransform badgesContainer;

        private CanvasGroup narrativeGroup;
        private TMP_Text narrativeText;
        private TMP_Text skipHintText;

        private KeyBadge keyA, keyD;
        private KeyBadge keySpace, keyC;
        private KeyBadge keyShift;
        private KeyBadge keyAttackMouse, keyAttackEnter;

        private TutorialStage stage = TutorialStage.MoveWASD;
        private float stageAdvanceStartX;
        private bool stageGoalCompleted;
        private float walkHintTimer;

        // Per-step completion flags
        private bool pressedA, pressedD;
        private bool didJump, didSuperJump;
        private bool didDash;
        private bool enemySpawned;
        private EnemyBase spawnedEnemy;
        private bool enemyDefeatedTransitionQueued;
        private bool attackPromptSwapped;

        private Coroutine activePromptRoutine;
        private bool narrativeSkipRequested;
        private bool transitionStarted;
        private Texture2D runtimeFloorTex;
        private Sprite runtimeFloorSprite;

        public void Configure(
            Transform player,
            Camera cam,
            SpriteRenderer floorLine,
            BoxCollider2D enemyRightWall,
            GameObject enemyPrefab,
            TMP_FontAsset font,
            float floorY,
            string gameplaySceneName)
        {
            playerTransform = player;
            targetCamera = cam;
            floorLineRenderer = floorLine;
            temporaryRightWall = enemyRightWall;
            groundEnemyPrefab = enemyPrefab;
            uiFont = font;
            floorSurfaceY = floorY;
            if (!string.IsNullOrWhiteSpace(gameplaySceneName))
                nextGameplayScene = gameplaySceneName;
        }

        private void Start()
        {
            if (playerTransform == null)
            {
                GameObject playerGo = GameObject.FindWithTag("Player");
                if (playerGo != null) playerTransform = playerGo.transform;
            }

            if (targetCamera == null) targetCamera = Camera.main;

            if (playerTransform != null)
            {
                playerController = playerTransform.GetComponent<PlayerController>();
                inputHandler = playerTransform.GetComponent<PlayerInputHandler>();
                healthController = playerTransform.GetComponent<PlayerHealthController>();
                combatController = playerTransform.GetComponent<PlayerCombatController>();
                playerRb = playerTransform.GetComponent<Rigidbody2D>();
                playerSprite = playerTransform.GetComponent<SpriteRenderer>();
            }

            if (uiFont == null)
            {
                uiFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            }

            if (targetCamera != null)
            {
                targetCamera.clearFlags = CameraClearFlags.SolidColor;
                targetCamera.backgroundColor = Color.black;
                if (playerTransform != null)
                {
                    targetCamera.transform.position = new Vector3(playerTransform.position.x + 1.5f, cameraBaseY, -10f);
                }
            }

            if (temporaryRightWall != null)
                temporaryRightWall.gameObject.SetActive(false);

            if (healthController != null)
            {
                healthController.OnHealthChanged += KeepPlayerAliveInTutorial;
            }
            if (combatController != null)
            {
                combatController.OnAttackHitEnemy += HandleAttackHitEnemy;
            }

            if (floorLineRenderer == null)
            {
                CreateSubtleFloorHairline();
            }

            AudioManager.Instance?.FadeOutAndStopMusic(0.6f);

            BuildUi();
            ApplyAbilityGates(TutorialStage.MoveWASD);
            ShowMovePrompt();
        }

        private void OnDestroy()
        {
            if (healthController != null)
            {
                healthController.OnHealthChanged -= KeepPlayerAliveInTutorial;
            }
            if (combatController != null)
            {
                combatController.OnAttackHitEnemy -= HandleAttackHitEnemy;
            }
            if (runtimeFloorSprite != null)
                Destroy(runtimeFloorSprite);
            if (runtimeFloorTex != null)
                Destroy(runtimeFloorTex);
        }

        private void HandleAttackHitEnemy()
        {
            if (stage == TutorialStage.Attack && !attackPromptSwapped)
            {
                attackPromptSwapped = true;
                keyAttackMouse?.SetCompleted(true);
                keyAttackEnter?.SetCompleted(true);
            }
        }

        private void CreateSubtleFloorHairline()
        {
            runtimeFloorTex = new Texture2D(1, 1);
            runtimeFloorTex.SetPixel(0, 0, Color.white);
            runtimeFloorTex.Apply();
            runtimeFloorSprite = Sprite.Create(runtimeFloorTex, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 1f), 1f);

            GameObject lineGo = new GameObject("Tutorial Floor Hairline");
            lineGo.transform.SetParent(transform, false);
            lineGo.transform.position = new Vector3(57.5f, floorSurfaceY, 0.1f);
            lineGo.transform.localScale = new Vector3(165f, 0.045f, 1f);

            floorLineRenderer = lineGo.AddComponent<SpriteRenderer>();
            floorLineRenderer.sprite = runtimeFloorSprite;
            floorLineRenderer.color = new Color(0.14f, 0.34f, 0.48f, 0.55f);
            floorLineRenderer.sortingOrder = -5;
        }

        private void KeepPlayerAliveInTutorial(int current, int max)
        {
            if (current <= 1 && healthController != null && !healthController.IsDead)
            {
                healthController.RestoreFullHealth();
            }
        }

        private void Update()
        {
            if (PauseMenuController.IsPaused || playerTransform == null)
                return;

            UpdateCamera();

            switch (stage)
            {
                case TutorialStage.MoveWASD:
                    UpdateMoveStage();
                    break;
                case TutorialStage.JumpAndSuperJump:
                    UpdateJumpStage();
                    break;
                case TutorialStage.Dash:
                    UpdateDashStage();
                    break;
                case TutorialStage.Attack:
                    UpdateAttackStage();
                    break;
                case TutorialStage.WalkToNarrative:
                    UpdateWalkToNarrativeStage();
                    break;
                case TutorialStage.Narrative:
                    if (ReadSkipPressed())
                        narrativeSkipRequested = true;
                    break;
            }
        }

        private void UpdateCamera()
        {
            if (targetCamera == null || playerTransform == null)
                return;

            float lookAhead = (playerController != null ? playerController.FacingDirection : 1) * 1.4f;
            float targetX = playerTransform.position.x + lookAhead;
            float targetY = Mathf.Max(cameraBaseY, playerTransform.position.y + 1.2f);

            Vector3 current = targetCamera.transform.position;
            float smooth = 1f - Mathf.Exp(-cameraFollowSmooth * Time.deltaTime);
            targetCamera.transform.position = new Vector3(
                Mathf.Lerp(current.x, targetX, smooth),
                Mathf.Lerp(current.y, targetY, smooth),
                -10f);
        }

        private void ApplyAbilityGates(TutorialStage targetStage)
        {
            if (inputHandler == null)
                return;

            switch (targetStage)
            {
                case TutorialStage.MoveWASD:
                    inputHandler.AllowJump = false;
                    inputHandler.AllowSuperJump = false;
                    inputHandler.AllowDash = false;
                    inputHandler.AllowAttack = false;
                    inputHandler.AllowParry = false;
                    inputHandler.AllowHeal = false;
                    break;
                case TutorialStage.JumpAndSuperJump:
                    inputHandler.AllowJump = true;
                    inputHandler.AllowSuperJump = true;
                    inputHandler.AllowDash = false;
                    inputHandler.AllowAttack = false;
                    inputHandler.AllowParry = false;
                    inputHandler.AllowHeal = false;
                    break;
                case TutorialStage.Dash:
                    inputHandler.AllowJump = true;
                    inputHandler.AllowSuperJump = true;
                    inputHandler.AllowDash = true;
                    inputHandler.AllowAttack = false;
                    inputHandler.AllowParry = false;
                    inputHandler.AllowHeal = false;
                    break;
                default:
                    inputHandler.AllowJump = true;
                    inputHandler.AllowSuperJump = true;
                    inputHandler.AllowDash = true;
                    inputHandler.AllowAttack = true;
                    inputHandler.AllowParry = false;
                    inputHandler.AllowHeal = false;
                    break;
            }
        }

        private void UpdateMoveStage()
        {
            if (inputHandler != null)
            {
                if (inputHandler.RawHorizontal < -0.4f || inputHandler.MoveInput.x < -0.25f) pressedA = true;
                if (inputHandler.RawHorizontal > 0.4f || inputHandler.MoveInput.x > 0.25f) pressedD = true;
            }

#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) pressedA = true;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) pressedD = true;
            }
#endif

            keyA?.SetCompleted(pressedA);
            keyD?.SetCompleted(pressedD);

            if (!stageGoalCompleted && pressedA && pressedD)
            {
                stageGoalCompleted = true;
                stageAdvanceStartX = playerTransform.position.x;
                SetSubtitle("Berjalanlah ke kanan  [D]  →", CompletedGreen);
            }

            if (stageGoalCompleted && playerTransform.position.x >= stageAdvanceStartX + walkDistanceAfterSuccess)
            {
                TransitionToStage(TutorialStage.JumpAndSuperJump);
            }
        }

        private void UpdateJumpStage()
        {
            if (!didJump && playerController != null && !playerController.IsGrounded && !playerController.IsSuperJumping)
            {
                bool rising = playerRb != null && playerRb.linearVelocity.y > 1.0f;
                if (rising || (inputHandler != null && inputHandler.JumpHeld))
                {
                    didJump = true;
                    keySpace?.SetCompleted(true);
                }
            }

            if (!didSuperJump && playerController != null && playerController.IsSuperJumping)
            {
                didSuperJump = true;
                keyC?.SetCompleted(true);
            }

            if (!stageGoalCompleted && didJump && didSuperJump)
            {
                stageGoalCompleted = true;
                stageAdvanceStartX = playerTransform.position.x;
                SetSubtitle("Berjalanlah ke kanan  [D]  →", CompletedGreen);
            }

            if (stageGoalCompleted && playerTransform.position.x >= stageAdvanceStartX + walkDistanceAfterSuccess)
            {
                TransitionToStage(TutorialStage.Dash);
            }
        }

        private void UpdateDashStage()
        {
            if (!didDash && playerController != null && playerController.IsDashing)
            {
                didDash = true;
                keyShift?.SetCompleted(true);
            }

            if (!stageGoalCompleted && didDash)
            {
                stageGoalCompleted = true;
                stageAdvanceStartX = playerTransform.position.x;
                SetSubtitle("Berjalanlah ke kanan  [D]  →", CompletedGreen);
            }

            if (stageGoalCompleted && playerTransform.position.x >= stageAdvanceStartX + walkDistanceAfterSuccess)
            {
                TransitionToStage(TutorialStage.Attack);
            }
        }

        private void UpdateAttackStage()
        {
            if (!attackPromptSwapped && inputHandler != null && inputHandler.AttackPressed)
            {
                attackPromptSwapped = true;
                keyAttackMouse?.SetCompleted(true);
                keyAttackEnter?.SetCompleted(true);
            }

            if (!enemySpawned || enemyDefeatedTransitionQueued)
                return;

            bool enemyGone = spawnedEnemy == null || spawnedEnemy.IsDead;
            if (enemyGone)
            {
                enemyDefeatedTransitionQueued = true;
                stageGoalCompleted = true;
                if (temporaryRightWall != null)
                    temporaryRightWall.gameObject.SetActive(false);

                SetSubtitle("✓  Ancaman berhasil dimusnahkan", CompletedGreen);
                StartCoroutine(AdvanceToWalkAfterDelay(0.8f));
            }
        }

        private IEnumerator AdvanceToWalkAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            TransitionToStage(TutorialStage.WalkToNarrative);
        }

        private void UpdateWalkToNarrativeStage()
        {
            walkHintTimer += Time.deltaTime;
            if (promptGroup != null && walkHintTimer > 1.2f && promptGroup.alpha < 0.72f)
            {
                promptGroup.alpha = Mathf.MoveTowards(promptGroup.alpha, 0.72f, Time.deltaTime * 0.65f);
            }

            if (playerTransform.position.x >= stageAdvanceStartX + walkDistanceToNarrative)
            {
                TransitionToStage(TutorialStage.Narrative);
            }
        }

        private void TransitionToStage(TutorialStage next)
        {
            stage = next;
            stageGoalCompleted = false;
            stageAdvanceStartX = playerTransform != null ? playerTransform.position.x : 0f;
            ApplyAbilityGates(next);

            switch (next)
            {
                case TutorialStage.JumpAndSuperJump:
                    SwapPrompt(ShowJumpPrompt);
                    break;
                case TutorialStage.Dash:
                    SwapPrompt(ShowDashPrompt);
                    break;
                case TutorialStage.Attack:
                    SpawnTutorialEnemy();
                    SwapPrompt(ShowAttackPrompt);
                    break;
                case TutorialStage.WalkToNarrative:
                    walkHintTimer = 0f;
                    SwapPrompt(ShowWalkHintPrompt, targetAlpha: 0f);
                    break;
                case TutorialStage.Narrative:
                    StartCoroutine(PlayNarrativeAndTransition());
                    break;
            }
        }

        private void SpawnTutorialEnemy()
        {
            if (enemySpawned || playerTransform == null)
                return;

            if (groundEnemyPrefab == null)
            {
                Debug.LogError("[TutorialIntroController] groundEnemyPrefab belum terpasang! Jalankan Tools > Kernel Knight > Build Tutorial Intro Scene.", this);
                return;
            }

            enemySpawned = true;
            float spawnX = playerTransform.position.x + enemySpawnOffsetX;
            Vector3 spawnPos = new Vector3(spawnX, floorSurfaceY + 0.05f, 0f);

            GameObject enemyGo = Instantiate(groundEnemyPrefab, spawnPos, Quaternion.identity);
            enemyGo.name = "Tutorial_AdCrawler";
            spawnedEnemy = enemyGo.GetComponent<EnemyBase>();
            if (spawnedEnemy != null)
            {
                spawnedEnemy.SetCountTowardProfileProgress(false);
                spawnedEnemy.SetInitialFacing(-1);
            }

            if (temporaryRightWall != null)
            {
                temporaryRightWall.transform.position = new Vector3(spawnX + 10.5f, floorSurfaceY + 4f, 0f);
                temporaryRightWall.gameObject.SetActive(true);
            }
        }

        private void SwapPrompt(System.Action buildContent, float targetAlpha = 1f)
        {
            if (activePromptRoutine != null)
                StopCoroutine(activePromptRoutine);
            activePromptRoutine = StartCoroutine(SwapPromptRoutine(buildContent, targetAlpha));
        }

        private IEnumerator SwapPromptRoutine(System.Action buildContent, float targetAlpha)
        {
            yield return FadeCanvasGroup(promptGroup, 0f, 0.25f);
            ClearBadges();
            buildContent?.Invoke();
            if (targetAlpha > 0f)
                yield return FadeCanvasGroup(promptGroup, targetAlpha, 0.35f);
            activePromptRoutine = null;
        }

        private void ShowMovePrompt()
        {
            ClearBadges();
            titleText.text = "PERGERAKAN";
            SetSubtitle("Tekan  A  dan  D  untuk bergerak kiri dan kanan", TextSecondary);

            keyA = CreateKeyBadge("A", 64f);
            CreateInlineLabel("Kiri", 68f);
            CreateSpacer(28f);
            keyD = CreateKeyBadge("D", 64f);
            CreateInlineLabel("Kanan", 82f);
            StartCoroutine(FadeCanvasGroup(promptGroup, 1f, 0.5f));
        }

        private void ShowJumpPrompt()
        {
            titleText.text = "LOMPAT & SUPER JUMP";
            SetSubtitle("Coba lompat dan tahan C untuk Super Jump", TextSecondary);

            keySpace = CreateKeyBadge("SPACE", 128f);
            CreateInlineLabel("Lompat", 92f);
            CreateSpacer(36f);
            keyC = CreateKeyBadge("C", 58f);
            CreateInlineLabel("Tahan  •  Super Jump", 210f);
        }

        private void ShowDashPrompt()
        {
            titleText.text = "PACKET-HOP (DASH)";
            SetSubtitle("Tekan Shift untuk meluncur cepat", TextSecondary);

            keyShift = CreateKeyBadge("SHIFT", 128f);
            CreateInlineLabel("Dash", 72f);
        }

        private void ShowAttackPrompt()
        {
            titleText.text = "CLEANSE-NEEDLE";
            SetSubtitle("Kalahkan ancaman di depanmu", TextSecondary);

            keyAttackMouse = CreateKeyBadge("KLIK KIRI", 150f);
            CreateInlineLabel("atau", 60f);
            keyAttackEnter = CreateKeyBadge("ENTER", 118f);
            CreateInlineLabel("Serang", 92f);
        }

        private void ShowWalkHintPrompt()
        {
            titleText.text = string.Empty;
            SetSubtitle("Terus berjalan ke kanan  →", TextSecondary);
        }

        private void SetSubtitle(string text, Color color)
        {
            if (subtitleText == null) return;
            subtitleText.text = text;
            subtitleText.color = color;
        }

        private IEnumerator PlayNarrativeAndTransition()
        {
            if (activePromptRoutine != null)
            {
                StopCoroutine(activePromptRoutine);
                activePromptRoutine = null;
            }

            if (playerController != null)
                playerController.SetMovementHalted(true);
            if (playerRb != null)
                playerRb.linearVelocity = Vector2.zero;

            // Fade out prompt, floor hairline, and Bit so screen becomes pure black
            StartCoroutine(FadeCanvasGroup(promptGroup, 0f, 0.45f));
            StartCoroutine(FadeSpriteAlpha(floorLineRenderer, 0f, 0.7f));
            StartCoroutine(FadeSpriteAlpha(playerSprite, 0f, 0.85f));
            yield return new WaitForSeconds(0.9f);

            narrativeGroup.alpha = 1f;
            skipHintText.text = "SPASI / ENTER / KLIK  •  LANJUT";

            string[] activeLines = ProfileSaveSystem.IsOpeningCutsceneCompleted()
                ? BootCompleteLines
                : NarrativeLines;

            for (int i = 0; i < activeLines.Length; i++)
            {
                string line = activeLines[i];
                narrativeSkipRequested = false;
                narrativeText.text = line;
                narrativeText.maxVisibleCharacters = 0;
                narrativeText.alpha = 1f;

                // Subtle typewriter reveal
                float revealSpeed = 62f;
                float shown = 0f;
                int totalChars = line.Length;
                while (narrativeText.maxVisibleCharacters < totalChars && !narrativeSkipRequested)
                {
                    shown += Time.unscaledDeltaTime * revealSpeed;
                    narrativeText.maxVisibleCharacters = Mathf.Clamp(Mathf.FloorToInt(shown), 0, totalChars);
                    yield return null;
                }
                narrativeText.maxVisibleCharacters = totalChars;

                // Brief hold time (skippable)
                if (narrativeSkipRequested)
                {
                    narrativeSkipRequested = false;
                    yield return new WaitForSecondsRealtime(0.12f);
                }

                float holdDuration = Mathf.Clamp(1.3f + totalChars * 0.012f, 1.8f, 3.0f);
                float holdElapsed = 0f;
                while (holdElapsed < holdDuration && !narrativeSkipRequested)
                {
                    holdElapsed += Time.unscaledDeltaTime;
                    yield return null;
                }

                // Fade line out smoothly
                float fadeOutElapsed = 0f;
                const float fadeOutTime = 0.45f;
                while (fadeOutElapsed < fadeOutTime)
                {
                    fadeOutElapsed += Time.unscaledDeltaTime;
                    narrativeText.alpha = Mathf.Lerp(1f, 0f, Mathf.Clamp01(fadeOutElapsed / fadeOutTime));
                    yield return null;
                }

                yield return new WaitForSecondsRealtime(0.22f);
            }

            skipHintText.text = string.Empty;
            stage = TutorialStage.Finished;

            if (!transitionStarted)
            {
                transitionStarted = true;
                ProfileSaveSystem.MarkTutorialCompleted();
                SceneTransitionManager.TransitionToScene(nextGameplayScene, string.Empty);
            }
        }

        private static bool ReadSkipPressed()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
                return true;
            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
                return true;
            for (int i = 0; i < Gamepad.all.Count; i++)
            {
                Gamepad pad = Gamepad.all[i];
                if (pad != null && pad.added && pad.buttonSouth.wasPressedThisFrame)
                    return true;
            }
#endif
            return false;
        }

        private static IEnumerator FadeCanvasGroup(CanvasGroup group, float target, float duration)
        {
            if (group == null) yield break;
            float start = group.alpha;
            if (duration <= 0f)
            {
                group.alpha = target;
                yield break;
            }
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(start, target, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }
            group.alpha = target;
        }

        private static IEnumerator FadeSpriteAlpha(SpriteRenderer renderer, float target, float duration)
        {
            if (renderer == null) yield break;
            Color start = renderer.color;
            float startAlpha = start.a;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                Color c = renderer.color;
                c.a = Mathf.Lerp(startAlpha, target, Mathf.Clamp01(elapsed / duration));
                renderer.color = c;
                yield return null;
            }
            Color finalColor = renderer.color;
            finalColor.a = target;
            renderer.color = finalColor;
        }

        private void BuildUi()
        {
            GameObject canvasGo = new GameObject("Tutorial Intro Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            rootCanvas = canvasGo.GetComponent<Canvas>();
            rootCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            rootCanvas.sortingOrder = 15;

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Prompt container (upper-middle of black screen so Bit sits cleanly below)
            GameObject promptGo = new GameObject("Tutorial Prompt", typeof(RectTransform), typeof(CanvasGroup));
            promptGo.transform.SetParent(canvasGo.transform, false);
            promptRoot = promptGo.GetComponent<RectTransform>();
            promptRoot.anchorMin = new Vector2(0.5f, 0.72f);
            promptRoot.anchorMax = new Vector2(0.5f, 0.72f);
            promptRoot.pivot = new Vector2(0.5f, 0.5f);
            promptRoot.sizeDelta = new Vector2(1100f, 220f);
            promptGroup = promptGo.GetComponent<CanvasGroup>();
            promptGroup.alpha = 0f;
            promptGroup.interactable = false;
            promptGroup.blocksRaycasts = false;

            titleText = CreateText("Title", promptRoot, 24f, AccentCyan, FontStyles.Bold, TextAlignmentOptions.Center);
            titleText.rectTransform.anchorMin = new Vector2(0f, 0.76f);
            titleText.rectTransform.anchorMax = new Vector2(1f, 1f);
            titleText.rectTransform.offsetMin = Vector2.zero;
            titleText.rectTransform.offsetMax = Vector2.zero;
            titleText.characterSpacing = 8f;

            GameObject badgesGo = new GameObject("Key Badges", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            badgesGo.transform.SetParent(promptRoot, false);
            badgesContainer = badgesGo.GetComponent<RectTransform>();
            badgesContainer.anchorMin = new Vector2(0.5f, 0.44f);
            badgesContainer.anchorMax = new Vector2(0.5f, 0.44f);
            badgesContainer.pivot = new Vector2(0.5f, 0.5f);
            badgesContainer.sizeDelta = new Vector2(980f, 70f);
            HorizontalLayoutGroup hlg = badgesGo.GetComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.spacing = 14f;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            subtitleText = CreateText("Subtitle", promptRoot, 22f, TextSecondary, FontStyles.Normal, TextAlignmentOptions.Center);
            subtitleText.rectTransform.anchorMin = new Vector2(0f, 0f);
            subtitleText.rectTransform.anchorMax = new Vector2(1f, 0.24f);
            subtitleText.rectTransform.offsetMin = Vector2.zero;
            subtitleText.rectTransform.offsetMax = Vector2.zero;
            subtitleText.characterSpacing = 2f;

            // Narrative overlay (centered on pure black)
            GameObject narrativeGo = new GameObject("Narrative Overlay", typeof(RectTransform), typeof(CanvasGroup));
            narrativeGo.transform.SetParent(canvasGo.transform, false);
            RectTransform narrRect = narrativeGo.GetComponent<RectTransform>();
            narrRect.anchorMin = Vector2.zero;
            narrRect.anchorMax = Vector2.one;
            narrRect.offsetMin = Vector2.zero;
            narrRect.offsetMax = Vector2.zero;
            narrativeGroup = narrativeGo.GetComponent<CanvasGroup>();
            narrativeGroup.alpha = 0f;
            narrativeGroup.interactable = false;
            narrativeGroup.blocksRaycasts = false;

            narrativeText = CreateText("Narrative Text", narrRect, 36f, TextPrimary, FontStyles.Normal, TextAlignmentOptions.Center);
            narrativeText.rectTransform.anchorMin = new Vector2(0.14f, 0.34f);
            narrativeText.rectTransform.anchorMax = new Vector2(0.86f, 0.66f);
            narrativeText.rectTransform.offsetMin = Vector2.zero;
            narrativeText.rectTransform.offsetMax = Vector2.zero;
            narrativeText.textWrappingMode = TextWrappingModes.Normal;
            narrativeText.lineSpacing = 18f;
            narrativeText.alpha = 0f;

            skipHintText = CreateText("Skip Hint", narrRect, 16f, new Color(0.55f, 0.72f, 0.85f, 0.55f), FontStyles.Normal, TextAlignmentOptions.Center);
            skipHintText.rectTransform.anchorMin = new Vector2(0.5f, 0.06f);
            skipHintText.rectTransform.anchorMax = new Vector2(0.5f, 0.12f);
            skipHintText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            skipHintText.rectTransform.sizeDelta = new Vector2(520f, 36f);
            skipHintText.characterSpacing = 4f;
        }

        private void ClearBadges()
        {
            if (badgesContainer == null) return;
            for (int i = badgesContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(badgesContainer.GetChild(i).gameObject);
            }
            keyA = keyD = null;
            keySpace = keyC = keyShift = null;
            keyAttackMouse = keyAttackEnter = null;
        }

        private KeyBadge CreateKeyBadge(string labelText, float width)
        {
            GameObject borderGo = new GameObject($"Key_{labelText}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            borderGo.transform.SetParent(badgesContainer, false);
            RectTransform borderRect = borderGo.GetComponent<RectTransform>();
            borderRect.sizeDelta = new Vector2(width, 56f);
            Image borderImg = borderGo.GetComponent<Image>();
            borderImg.color = AccentCyanDim;
            borderImg.raycastTarget = false;

            GameObject bgGo = new GameObject("Inner", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            bgGo.transform.SetParent(borderGo.transform, false);
            RectTransform bgRect = bgGo.GetComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = new Vector2(2f, 2f);
            bgRect.offsetMax = new Vector2(-2f, -2f);
            Image bgImg = bgGo.GetComponent<Image>();
            bgImg.color = KeyBadgeBg;
            bgImg.raycastTarget = false;

            TMP_Text label = CreateText("Label", bgRect, 22f, TextPrimary, FontStyles.Bold, TextAlignmentOptions.Center);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = Vector2.zero;
            label.rectTransform.offsetMax = Vector2.zero;
            label.text = labelText;

            return new KeyBadge
            {
                Background = bgImg,
                Border = borderImg,
                Label = label
            };
        }

        private void CreateInlineLabel(string text, float width)
        {
            TMP_Text label = CreateText($"Inline_{text}", badgesContainer, 20f, TextSecondary, FontStyles.Normal, TextAlignmentOptions.Center);
            label.rectTransform.sizeDelta = new Vector2(width, 56f);
            label.text = text;
        }

        private void CreateSpacer(float width)
        {
            GameObject spacer = new GameObject("Spacer", typeof(RectTransform));
            spacer.transform.SetParent(badgesContainer, false);
            spacer.GetComponent<RectTransform>().sizeDelta = new Vector2(width, 10f);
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
    }
}
