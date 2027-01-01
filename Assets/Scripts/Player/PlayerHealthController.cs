using System;
using System.Collections;
using UnityEngine;
using KernelKnight.Combat;

namespace KernelKnight.Player
{
    [RequireComponent(typeof(PlayerController))]
    [RequireComponent(typeof(PlayerInputHandler))]
    public class PlayerHealthController : MonoBehaviour, IDamageable
    {
        [Header("Integrity (Mask / HP Nodes)")]
        [SerializeField] private int maxIntegrity = 5;
        [SerializeField] private int currentIntegrity = 5;
        [SerializeField] private float invulnerabilityDuration = 1.2f;
        [SerializeField] private float hitStopDuration = 0.08f;
        [SerializeField] private float hitKnockbackHorizontal = 7.5f;
        [SerializeField] private float hitKnockbackVertical = 4.5f;
        [SerializeField] private float hitStunDuration = 0.22f;
        [SerializeField] private float hurtAnimDuration = 0.35f;

        [Header("Buffer Energy & Patching (Heal)")]
        [SerializeField] private float maxBuffer = 100f;
        [SerializeField] private float currentBuffer = 0f;
        [SerializeField] private float bufferGainPerHit = 0f;
        [SerializeField] private float healCost = 33f;
        [SerializeField] private float healChannelDuration = 0.85f;

        [Header("Save System")]
        [SerializeField, Min(1f)] private float autoSaveInterval = 10f;
        [SerializeField] private bool restoreSavedPositionFromProfile = true;
        [SerializeField] private bool allowAutoSave = true;

        [Header("Death Respawn")]
        [SerializeField] private bool autoRespawnAtCheckpoint = true;
        [SerializeField, Min(0.3f)] private float autoRespawnDelay = 1.5f;

        [Header("Debug")]
        [SerializeField] private bool showDebugHUD = true;
        [SerializeField] private bool showIntegrityHud = true;
        [SerializeField] private bool enableDebugShortcuts = false;

        // Public Properties
        public int MaxIntegrity => maxIntegrity;
        public int CurrentIntegrity => currentIntegrity;
        public float MaxBuffer => maxBuffer;
        public float CurrentBuffer => currentBuffer;
        public bool IsInvulnerable => iFrameRoutine != null || tempInvulnRoutine != null;
        public bool IsHurting => hurtAnimRoutine != null;
        public bool IsHealing => isHealing;
        public bool IsDead { get; private set; }
        public float HealProgress => (healChannelDuration > 0f) ? Mathf.Clamp01(healTimer / healChannelDuration) : 0f;
        public float PlayTimeSeconds => savedPlayTimeSeconds + playSessionSeconds;

        // Events for HUD / Audio / VFX
        public event Action<int, int> OnHealthChanged;
        public event Action<float, float> OnBufferChanged;
        public event Action OnPlayerDied;

        // Components
        private PlayerController playerController;
        private PlayerCombatController combatController;
        private PlayerInputHandler inputHandler;
        private SpriteRenderer spriteRenderer;
        private Animator animator;
        private Rigidbody2D playerRigidbody;

        private bool isHealing;
        private bool isRespawning;
        private float healTimer;
        private float autoSaveTimer;
        private float savedPlayTimeSeconds;
        private float playSessionSeconds;
        private int baseMaxIntegrity = 5;
        private Vector3 initialSceneSpawnPosition;
        private Coroutine iFrameRoutine;
        private Coroutine tempInvulnRoutine;
        private Coroutine hurtAnimRoutine;
        private Coroutine deathRespawnRoutine;
        private IntegrityHud integrityHud;

        private static readonly int IsHealingHash = Animator.StringToHash("IsHealing");
        private static readonly int HealStateHash = Animator.StringToHash("Heal");
        private static readonly int HurtTrigger = Animator.StringToHash("Hurt");
        private static readonly int IsHurtingHash = Animator.StringToHash("IsHurting");
        private static readonly int HurtStateHash = Animator.StringToHash("Hurt");
        private static readonly int IsDeadHash = Animator.StringToHash("IsDead");
        private static readonly int DeathTrigger = Animator.StringToHash("Death");
        private static readonly int DeathStateHash = Animator.StringToHash("Death");

        private void Awake()
        {
            playerController = GetComponent<PlayerController>();
            combatController = GetComponent<PlayerCombatController>();
            inputHandler = GetComponent<PlayerInputHandler>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            animator = GetComponent<Animator>();
            playerRigidbody = GetComponent<Rigidbody2D>();
            initialSceneSpawnPosition = transform.position;
            baseMaxIntegrity = Mathf.Max(1, maxIntegrity);

            currentIntegrity = Mathf.Clamp(currentIntegrity, 1, maxIntegrity);
            currentBuffer = Mathf.Clamp(currentBuffer, 0f, maxBuffer);
        }

        public void RefreshStatsFromProgression(bool healBonusDelta = false)
        {
            int previousMax = maxIntegrity;
            maxIntegrity = Mathf.Clamp(baseMaxIntegrity + ProfileSaveSystem.GetBonusMaxIntegrity(), 1, 8);

            if (healBonusDelta && maxIntegrity > previousMax && !IsDead)
            {
                currentIntegrity = Mathf.Min(maxIntegrity, currentIntegrity + (maxIntegrity - previousMax));
            }
            else if (!IsDead)
            {
                currentIntegrity = Mathf.Clamp(currentIntegrity, 1, maxIntegrity);
            }

            maxBuffer = ProfileSaveSystem.GetEffectiveMaxBuffer();
            currentBuffer = Mathf.Clamp(currentBuffer, 0f, maxBuffer);

            OnHealthChanged?.Invoke(currentIntegrity, maxIntegrity);
            OnBufferChanged?.Invoke(currentBuffer, maxBuffer);
        }

        private const string LastScenePrefPrefix = "KernelKnight_LastScene_Slot";

        public void SetRespawnPosition(Vector3 position)
        {
            initialSceneSpawnPosition = position;
        }

        private void Start()
        {
            RefreshStatsFromProgression();
            int activeSlot = ProfileSaveSystem.ActiveSlot;
            if (activeSlot > 0 && ProfileSaveSystem.Exists(activeSlot))
            {
                ProfileData profile = ProfileSaveSystem.Load(activeSlot);
                if (profile != null)
                    savedPlayTimeSeconds = Mathf.Max(0f, profile.playTimeSeconds);

                if (profile != null && profile.hasGameplayState)
                {
                    string activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
                    string savedSceneName = PlayerPrefs.GetString(LastScenePrefPrefix + activeSlot, string.Empty);
                    bool hasExplicitScene = !string.IsNullOrWhiteSpace(profile.lastSceneName);
                    bool sameScene = hasExplicitScene
                        ? string.Equals(profile.lastSceneName, activeScene, StringComparison.OrdinalIgnoreCase)
                        : (string.IsNullOrEmpty(savedSceneName) || string.Equals(savedSceneName, activeScene, StringComparison.OrdinalIgnoreCase));

                    if (restoreSavedPositionFromProfile &&
                        !KernelKnight.Environment.SceneTransitionManager.IsTransitioning &&
                        sameScene)
                    {
                        transform.position = profile.playerPosition;
                        if (playerRigidbody != null)
                        {
                            playerRigidbody.position = profile.playerPosition;
                            playerRigidbody.linearVelocity = Vector2.zero;
                        }

                        var camFollow = FindAnyObjectByType<KernelKnight.Environment.CameraFollow2D>();
                        if (camFollow != null)
                        {
                            camFollow.SnapToTarget();
                        }
                    }

                    SetState(Mathf.Max(1, profile.currentIntegrity), profile.currentBuffer);
                }
            }

            if (!KernelKnight.Environment.SceneTransitionManager.IsTransitioning)
            {
                SaveProgress();
            }

            if (showIntegrityHud)
            {
                integrityHud = gameObject.AddComponent<IntegrityHud>();
                integrityHud.Initialize(this);
            }
        }

        private void OnEnable()
        {
            // Buffer Energy is now rewarded strictly on enemy kill via AddBuffer().
        }

        private void OnDisable()
        {
            if (!IsDead && !isRespawning && Application.isPlaying && !KernelKnight.Environment.SceneTransitionManager.IsTransitioning)
            {
                SaveProgress();
            }
            StopHealing();
        }

        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused)
            {
                SaveProgress();
            }
        }

        private void OnApplicationQuit()
        {
            SaveProgress();
        }

        private void Update()
        {
            if (KernelKnight.UI.PauseMenuController.IsPaused)
                return;

            if (!KernelKnight.Environment.SceneTransitionManager.IsTransitioning)
            {
                bool respawnPressed = false;
                if (inputHandler != null)
                {
                    respawnPressed = IsDead && inputHandler.RespawnPressed;
                }
                else
                {
#if ENABLE_INPUT_SYSTEM
                    if (UnityEngine.InputSystem.Keyboard.current != null)
                    {
                        respawnPressed = IsDead && UnityEngine.InputSystem.Keyboard.current.rKey.wasPressedThisFrame;
                    }
#elif ENABLE_LEGACY_INPUT_MANAGER
                    respawnPressed = IsDead && Input.GetKeyDown(KeyCode.R);
#endif
                }

                if (respawnPressed && !isRespawning)
                {
                    TriggerCheckpointRespawn();
                    return;
                }
            }

            if (!IsDead)
            {
                float elapsed = Time.unscaledDeltaTime;
                autoSaveTimer += elapsed;
                playSessionSeconds += elapsed;
                if (autoSaveTimer >= autoSaveInterval)
                {
                    autoSaveTimer = 0f;
                    SaveProgress();
                }
            }

            if (IsDead || inputHandler == null || playerController == null) return;

#if UNITY_EDITOR && ENABLE_INPUT_SYSTEM
            // Debug shortcut [K]: test damage (down to 0 / Death) + buffer gain quickly in Editor when explicitly enabled
            if (enableDebugShortcuts && showDebugHUD && UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.kKey.wasPressedThisFrame)
            {
                if (iFrameRoutine != null)
                {
                    StopCoroutine(iFrameRoutine);
                    iFrameRoutine = null;
                }
                if (tempInvulnRoutine != null)
                {
                    StopCoroutine(tempInvulnRoutine);
                    tempInvulnRoutine = null;
                }
                if (spriteRenderer != null)
                {
                    Color c = spriteRenderer.color;
                    c.a = 1f;
                    spriteRenderer.color = c;
                }

                TakeDamage(1f, Vector2.zero, 0f);
                if (!IsDead)
                {
                    currentBuffer = Mathf.Min(maxBuffer, currentBuffer + 35f);
                    OnBufferChanged?.Invoke(currentBuffer, maxBuffer);
                }
            }
#endif

            HandlePatchingInput();
        }

        public void SaveProgress()
        {
            string activeSceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (!ProfileSaveSystem.IsPlayableGameplayScene(activeSceneName))
                return;

            if (!allowAutoSave)
                return;

            int activeSlot = ProfileSaveSystem.ActiveSlot;
            if (IsDead || activeSlot == 0 || !ProfileSaveSystem.Exists(activeSlot))
                return;

            ProfileSaveSystem.SaveGameplayState(
                activeSlot,
                transform.position,
                currentIntegrity,
                currentBuffer,
                playSessionSeconds
            );
            PlayerPrefs.SetString(LastScenePrefPrefix + activeSlot, UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
            PlayerPrefs.Save();
            savedPlayTimeSeconds += playSessionSeconds;
            playSessionSeconds = 0f;
        }

        public void AddBuffer(float amount)
        {
            if (IsDead || amount <= 0f || currentBuffer >= maxBuffer) return;
            currentBuffer = Mathf.Min(maxBuffer, currentBuffer + amount);
            OnBufferChanged?.Invoke(currentBuffer, maxBuffer);
        }

        private static bool IsSceneInBuildSettings(string sceneName)
        {
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCountInBuildSettings; i++)
            {
                string path = UnityEngine.SceneManagement.SceneUtility.GetScenePathByBuildIndex(i);
                if (string.Equals(System.IO.Path.GetFileNameWithoutExtension(path), sceneName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private void HandlePatchingInput()
        {
            bool canChannel = (playerRigidbody == null || playerRigidbody.simulated) &&
                              playerController.IsGrounded &&
                              !playerController.IsDashing &&
                              !playerController.IsChargingSuperJump &&
                              !playerController.IsSuperJumping &&
                              (combatController == null || (!combatController.IsAttacking && combatController.CurrentParryState == PlayerCombatController.ParryState.Inactive)) &&
                              currentIntegrity < maxIntegrity &&
                              currentBuffer >= healCost &&
                              inputHandler.HealHeld;

            if (canChannel)
            {
                if (!isHealing)
                {
                    isHealing = true;
                    healTimer = 0f;
                    playerController.SetMovementHalted(true);
                    if (animator != null)
                    {
                        animator.SetBool(IsHealingHash, true);
                        if (animator.HasState(0, HealStateHash))
                        {
                            animator.Play(HealStateHash, 0, 0f);
                        }
                    }
                    AudioManager.Instance?.PlayLoopSfx(AudioManager.Instance.healChannelSfx, 0.40f);
                }

                healTimer += Time.deltaTime;
                if (healTimer >= healChannelDuration)
                {
                    CompletePatch();
                }
            }
            else if (isHealing)
            {
                StopHealing();
            }
        }

        private void CompletePatch()
        {
            currentBuffer = Mathf.Max(0f, currentBuffer - healCost);
            currentIntegrity = Mathf.Min(maxIntegrity, currentIntegrity + 1);
            healTimer = 0f;

            OnBufferChanged?.Invoke(currentBuffer, maxBuffer);
            OnHealthChanged?.Invoke(currentIntegrity, maxIntegrity);
            AudioManager.Instance?.PlaySfx(AudioManager.Instance.healCompleteSfx, 0.75f);
            KernelKnight.UI.AegisCyberOsOverlay.NotifyPatchApplied(currentIntegrity, maxIntegrity);

            if (currentIntegrity >= maxIntegrity || currentBuffer < healCost || !inputHandler.HealHeld)
            {
                StopHealing();
            }
        }

        public void CancelHealing() => StopHealing();

        private void StopHealing()
        {
            if (!isHealing) return;

            isHealing = false;
            healTimer = 0f;
            AudioManager.Instance?.StopLoopSfx(AudioManager.Instance.healChannelSfx);
            if (playerController != null) playerController.SetMovementHalted(false);
            if (animator != null) animator.SetBool(IsHealingHash, false);
        }

        public void TakeDamage(float damage, Vector2 knockbackDirection, float knockbackForce)
        {
            if (IsDead || IsInvulnerable) return;
            if (playerController != null && playerController.IsDashing && playerController.IsInvulnerableDuringDash) return;

            // Cancel heal channeling, super jump, and active combat swings/parry on hit
            StopHealing();
            combatController?.CancelActiveCombatForDash();
            playerController?.CancelSuperJump();

            // Each enemy hit deducts 1 Integrity node (Hollow Knight Mask style)
            currentIntegrity = Mathf.Max(0, currentIntegrity - 1);
            OnHealthChanged?.Invoke(currentIntegrity, maxIntegrity);

            if (currentIntegrity <= 0)
            {
                HandleDeath();
                return;
            }

            AudioManager.Instance?.PlaySfx(AudioManager.Instance.bitHurtSfx, 1.05f);
            KernelKnight.UI.AegisCyberOsOverlay.NotifyPlayerDamaged(currentIntegrity, maxIntegrity);
            TriggerHurtAnimation();

            if (combatController != null)
            {
                combatController.TriggerHitStop(hitStopDuration);
            }

            if (playerController != null)
            {
                float dirX = Mathf.Abs(knockbackDirection.x) > 0.01f
                    ? Mathf.Sign(knockbackDirection.x)
                    : -playerController.FacingDirection;
                float hForce = (knockbackForce > 0f) ? knockbackForce : hitKnockbackHorizontal;
                playerController.ApplyKnockback(new Vector2(dirX * hForce, hitKnockbackVertical), hitStunDuration);
            }

            if (iFrameRoutine != null) StopCoroutine(iFrameRoutine);
            iFrameRoutine = StartCoroutine(InvulnerabilityRoutine());
        }

        private void HandleDeath(bool diedFromHazard = false)
        {
            IsDead = true;

            if (iFrameRoutine != null)
            {
                StopCoroutine(iFrameRoutine);
                iFrameRoutine = null;
            }
            if (tempInvulnRoutine != null)
            {
                StopCoroutine(tempInvulnRoutine);
                tempInvulnRoutine = null;
            }
            if (hurtAnimRoutine != null)
            {
                StopCoroutine(hurtAnimRoutine);
                hurtAnimRoutine = null;
            }

            if (spriteRenderer != null)
            {
                Color c = spriteRenderer.color;
                c.a = 1f;
                spriteRenderer.color = c;
            }

            if (playerController != null)
            {
                playerController.OnPlayerDeath();
            }
            if (combatController != null)
            {
                combatController.OnPlayerDeath();
            }

            if (animator != null)
            {
                animator.ResetTrigger(HurtTrigger);
                animator.ResetTrigger(DeathTrigger);
                foreach (var param in animator.parameters)
                {
                    if (param.nameHash == IsHurtingHash && param.type == AnimatorControllerParameterType.Bool)
                    {
                        animator.SetBool(IsHurtingHash, false);
                    }
                    else if (param.nameHash == IsDeadHash && param.type == AnimatorControllerParameterType.Bool)
                    {
                        animator.SetBool(IsDeadHash, true);
                    }
                }
                if (animator.HasState(0, DeathStateHash))
                {
                    animator.Play(DeathStateHash, 0, 0f);
                }
            }

            AudioManager.Instance?.StopLoopSfx();
            AudioManager.Instance?.PlaySfx(AudioManager.Instance.bitDeathSfx, 1.0f);

            // Drop all carried Data Bytes as a Corrupted Data Leak at a reachable ground spot & crack Buffer cap to 66%
            string activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (ProfileSaveSystem.IsPlayableGameplayScene(activeScene))
            {
                Vector3 leakPos = (playerController != null && playerController.HasSafeGroundPosition && (diedFromHazard || !playerController.IsGrounded))
                    ? playerController.LastSafeGroundPosition
                    : transform.position;
                ProfileSaveSystem.DropDataLeakOnDeath(activeScene, leakPos, out int droppedBytes, out int overwrittenPrev);
                KernelKnight.UI.AegisCyberOsOverlay.NotifyDataLeakDropped(droppedBytes, overwrittenPrev);
                currentBuffer = 0f;
                maxBuffer = ProfileSaveSystem.GetEffectiveMaxBuffer();
                OnBufferChanged?.Invoke(currentBuffer, maxBuffer);

                if (overwrittenPrev > 0)
                {
                    KernelKnight.UI.InventoryMenuController.ShowAcquisitionToast(
                        "PREVIOUS DATA OVERWRITTEN!",
                        $"{overwrittenPrev} Bytes lost  •  New Leak: {droppedBytes} Bytes  •  Buffer 66%",
                        new Color(1f, 0.34f, 0.50f, 1f));
                }
                else if (droppedBytes > 0)
                {
                    KernelKnight.UI.InventoryMenuController.ShowAcquisitionToast(
                        "CORRUPTED DATA LEAK",
                        $"{droppedBytes} Bytes dropped at defeat site  •  Buffer capped at 66%",
                        new Color(1f, 0.36f, 0.54f, 1f));
                }
                else
                {
                    KernelKnight.UI.InventoryMenuController.ShowAcquisitionToast(
                        "BUFFER FRACTURED (66%)",
                        "Recover your Data Leak at defeat site to restore 100% Buffer",
                        new Color(1f, 0.36f, 0.54f, 1f));
                }
            }

            OnPlayerDied?.Invoke();

            if (autoRespawnAtCheckpoint)
            {
                if (deathRespawnRoutine != null) StopCoroutine(deathRespawnRoutine);
                deathRespawnRoutine = StartCoroutine(AutoRespawnAfterDeathRoutine());
            }
        }

        private IEnumerator AutoRespawnAfterDeathRoutine()
        {
            yield return new WaitForSecondsRealtime(autoRespawnDelay);
            deathRespawnRoutine = null;
            if (IsDead && !KernelKnight.Environment.SceneTransitionManager.IsTransitioning)
            {
                TriggerCheckpointRespawn();
            }
        }

        public void TriggerCheckpointRespawn()
        {
            if (isRespawning || KernelKnight.Environment.SceneTransitionManager.IsTransitioning) return;
            isRespawning = true;

            if (deathRespawnRoutine != null)
            {
                StopCoroutine(deathRespawnRoutine);
                deathRespawnRoutine = null;
            }

            Time.timeScale = 1f;
            string activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            string targetScene = activeScene;
            Vector3 targetPos = initialSceneSpawnPosition;

            if (ProfileSaveSystem.TryGetCheckpoint(out string cpScene, out Vector3 cpPos) && IsSceneInBuildSettings(cpScene))
            {
                targetScene = cpScene;
                targetPos = cpPos;
            }

            KernelKnight.Environment.SceneTransitionManager.RespawnAtCheckpoint(targetScene, targetPos);
        }

        private void TriggerHurtAnimation()
        {
            if (animator == null) return;
            if (hurtAnimRoutine != null) StopCoroutine(hurtAnimRoutine);
            hurtAnimRoutine = StartCoroutine(HurtAnimationRoutine());
        }

        private IEnumerator HurtAnimationRoutine()
        {
            try
            {
                foreach (var param in animator.parameters)
                {
                    if (param.nameHash == IsHurtingHash && param.type == AnimatorControllerParameterType.Bool)
                    {
                        animator.SetBool(IsHurtingHash, true);
                        break;
                    }
                }

                animator.ResetTrigger(HurtTrigger);
                if (animator.HasState(0, HurtStateHash))
                {
                    animator.Play(HurtStateHash, 0, 0f);
                }

                yield return new WaitForSeconds(hurtAnimDuration);
            }
            finally
            {
                if (animator != null)
                {
                    foreach (var param in animator.parameters)
                    {
                        if (param.nameHash == IsHurtingHash && param.type == AnimatorControllerParameterType.Bool)
                        {
                            animator.SetBool(IsHurtingHash, false);
                            break;
                        }
                    }
                }
                hurtAnimRoutine = null;
            }
        }

        /// <summary>
        /// Public API for Room / Save-Node systems to restore saved player state.
        /// </summary>
        public void SetState(int integrity, float buffer)
        {
            bool wasDead = IsDead;
            StopHealing();
            currentIntegrity = Mathf.Clamp(integrity, 0, maxIntegrity);
            currentBuffer = Mathf.Clamp(buffer, 0f, maxBuffer);
            IsDead = currentIntegrity <= 0;

            if (wasDead && !IsDead)
            {
                HandleRespawnFromDeath();
            }

            OnHealthChanged?.Invoke(currentIntegrity, maxIntegrity);
            OnBufferChanged?.Invoke(currentBuffer, maxBuffer);
        }

        /// <summary>
        /// Public API for Save-Node / Bench rest to fully restore Integrity.
        /// </summary>
        public void RestoreFullHealth()
        {
            bool wasDead = IsDead;
            StopHealing();
            currentIntegrity = maxIntegrity;
            IsDead = false;

            if (wasDead)
            {
                HandleRespawnFromDeath();
            }

            OnHealthChanged?.Invoke(currentIntegrity, maxIntegrity);
        }

        private void HandleRespawnFromDeath()
        {
            if (playerController != null)
            {
                playerController.OnPlayerRespawn();
            }
            combatController?.CancelActiveCombatForDash();
            combatController?.ResetHitStop();

            if (animator != null)
            {
                animator.ResetTrigger(DeathTrigger);
                foreach (var param in animator.parameters)
                {
                    if (param.nameHash == IsDeadHash && param.type == AnimatorControllerParameterType.Bool)
                    {
                        animator.SetBool(IsDeadHash, false);
                        break;
                    }
                }

                int idleHash = Animator.StringToHash("Idle");
                if (animator.HasState(0, idleHash))
                {
                    animator.Play(idleHash, 0, 0f);
                }
            }
        }

        /// <summary>
        /// Public API for environmental hazards (spikes/void). Returns true if damage was applied.
        /// </summary>
        public bool TakeHazardDamage(int damage = 1)
        {
            if (IsDead || IsInvulnerable) return false;

            StopHealing();
            playerController?.CancelDash();
            playerController?.CancelSuperJump();
            combatController?.CancelActiveCombatForDash();
            int loss = Mathf.Max(1, damage);
            currentIntegrity = Mathf.Max(0, currentIntegrity - loss);
            OnHealthChanged?.Invoke(currentIntegrity, maxIntegrity);

            if (currentIntegrity <= 0)
            {
                HandleDeath(diedFromHazard: true);
                return true;
            }

            AudioManager.Instance?.PlaySfx(AudioManager.Instance.bitHurtSfx, 1.05f);
            KernelKnight.UI.AegisCyberOsOverlay.NotifyPlayerDamaged(currentIntegrity, maxIntegrity);
            TriggerHurtAnimation();
            if (combatController != null) combatController.TriggerHitStop(hitStopDuration);

            if (iFrameRoutine != null) StopCoroutine(iFrameRoutine);
            iFrameRoutine = StartCoroutine(InvulnerabilityRoutine());
            return true;
        }

        private IEnumerator InvulnerabilityRoutine()
        {
            float elapsed = 0f;
            const float blinkInterval = 0.08f;

            try
            {
                while (elapsed < invulnerabilityDuration)
                {
                    if (spriteRenderer != null)
                    {
                        Color c = spriteRenderer.color;
                        c.a = (c.a > 0.5f) ? 0.3f : 1f;
                        spriteRenderer.color = c;
                    }
                    yield return new WaitForSeconds(blinkInterval);
                    elapsed += blinkInterval;
                }
            }
            finally
            {
                if (spriteRenderer != null)
                {
                    Color c = spriteRenderer.color;
                    c.a = 1f;
                    spriteRenderer.color = c;
                }
                iFrameRoutine = null;
            }
        }

        public void GrantTemporaryInvulnerability(float duration)
        {
            if (IsDead || duration <= 0f) return;
            if (tempInvulnRoutine != null) StopCoroutine(tempInvulnRoutine);
            tempInvulnRoutine = StartCoroutine(TemporaryInvulnerabilityRoutine(duration));
        }

        private IEnumerator TemporaryInvulnerabilityRoutine(float duration)
        {
            try
            {
                yield return new WaitForSeconds(duration);
            }
            finally
            {
                tempInvulnRoutine = null;
            }
        }

        private void OnGUI()
        {
            if (!showDebugHUD || integrityHud != null) return;

            GUIStyle boxStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 13,
                alignment = TextAnchor.UpperLeft,
                richText = true
            };

            GUILayout.BeginArea(new Rect(Screen.width - 372, 12, 360, 130), boxStyle);
            GUILayout.Label($"<b>Integrity:</b> {currentIntegrity} / {maxIntegrity}");

            string healReadyTag = (currentBuffer >= healCost && currentIntegrity < maxIntegrity)
                ? " <color=#66FF88><b>[HEAL READY - Hold E/Q]</b></color>"
                : "";
            GUILayout.Label($"<b>Buffer Energy:</b> {currentBuffer:F0} / {maxBuffer:F0}{healReadyTag}");

            if (combatController != null && combatController.IsCounterattackWindowOpen)
            {
                GUILayout.Label($"<color=#FFEE33><b>>>> COUNTERATTACK READY! (Press Attack) [{combatController.CounterattackTimeRemaining:F1}s] <<<</b></color>");
            }

            if (isHealing)
            {
                GUILayout.Label($"<color=#66FF88><b>Heal Progress:</b> {Mathf.RoundToInt(HealProgress * 100f)}%</color>");
            }
            else if (playerController != null && playerController.IsChargingSuperJump)
            {
                GUILayout.Label($"<color=#55EEFF><b>Super Jump Charge:</b> {Mathf.RoundToInt(playerController.SuperJumpChargeProgress * 100f)}%</color>");
            }
            else if (IsDead)
            {
                GUILayout.Label("<color=red><b>[DEFEATED]</b></color> <color=#55EEFF>Returning to Checkpoint... [R / A / Start] Now | [Esc / Select] Main Menu</color>");
            }
            else
            {
                GUILayout.Label("<size=11><color=#CCCCCC>[C / S+Space] Super Jump | [K] Test Damage +35 Buffer | [Esc] Main Menu</color></size>");
            }
            GUILayout.EndArea();
        }
    }
}
