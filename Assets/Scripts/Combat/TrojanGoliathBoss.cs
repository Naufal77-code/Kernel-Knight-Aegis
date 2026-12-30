using System;
using System.Collections;
using System.Collections.Generic;
using KernelKnight.Player;
using UnityEngine;

namespace KernelKnight.Combat
{
    public class TrojanGoliathBoss : EnemyBase, IParryable, IBossEncounter
    {
        public enum BossState
        {
            Dormant,
            Idle,
            Walk,
            Guard,
            ShieldBashTelegraph,
            ShieldBash,
            AreaSlamTelegraph,
            AreaSlam,
            EnergyWaveTelegraph,
            EnergyWave,
            SummonPillars,
            PhaseTransition,
            Stun,
            Death
        }

        private enum BossAction
        {
            None,
            Guard,
            ShieldBash,
            AreaSlam,
            EnergyWave,
            SummonPillars
        }

        [Header("Arena Bounds")]
        [SerializeField] private float arenaMinX = 23.0f;
        [SerializeField] private float arenaMaxX = 41.0f;
        [SerializeField] private float arenaFloorY = -14.055f;

        [Header("Boss Movement & Timing")]
        [SerializeField] private float walkSpeed = 3.2f;
        [SerializeField] private float walkSpeedPhase2 = 4.2f;
        [SerializeField] private float guardDuration = 1.15f;
        [SerializeField] private float guardDurationPhase2 = 0.95f;
        [SerializeField] private float shieldBashTelegraph = 0.55f;
        [SerializeField] private float shieldBashTelegraphPhase2 = 0.45f;
        [SerializeField] private float shieldBashSpeed = 13.5f;
        [SerializeField] private float shieldBashSpeedPhase2 = 15.5f;
        [SerializeField] private float shieldBashDuration = 0.55f;
        [SerializeField] private float areaSlamTelegraph = 0.65f;
        [SerializeField] private float areaSlamTelegraphPhase2 = 0.55f;
        [SerializeField] private float energyWaveTelegraph = 0.60f;
        [SerializeField] private float energyWaveTelegraphPhase2 = 0.48f;
        [SerializeField] private float energyWaveSpeed = 11.5f;
        [SerializeField] private float energyWaveSpeedPhase2 = 13.5f;
        [SerializeField] private float summonPillarsTelegraph = 0.50f;
        [SerializeField] private float stunDuration = 2.0f;
        [SerializeField] private float phaseTransitionDuration = 0.85f;
        [SerializeField] private float parryBufferReward = 12f;
        [SerializeField] private float phase2BufferReward = 15f;

        [Header("Boss Projectile Prefabs (Optional Runtime Fallback)")]
        [SerializeField] private BossEnergyWave energyWavePrefab;
        [SerializeField] private BossEnergyPillar energyPillarPrefab;

        // IBossEncounter
        public string BossName => "TROJAN GOLIATH";
        public int CurrentPhase { get; private set; } = 1;
        public bool IsEncounterActive { get; private set; }
        public bool IsDefeated => IsDead;
        public BossState CurrentState { get; private set; } = BossState.Dormant;

        public event Action<IBossEncounter> OnEncounterStarted;
        public event Action<float, float> OnBossHealthChanged;
        public event Action<int> OnBossPhaseChanged;
        public event Action<IBossEncounter> OnBossDefeated;

        private readonly List<GameObject> activeHazards = new List<GameObject>();
        private GameObject activeLeftShockwave;
        private GameObject activeRightShockwave;
        private Coroutine aiLoopRoutine;
        private Coroutine activeActionRoutine;
        private Coroutine shieldFlashRoutine;
        private BossAction lastAction = BossAction.None;
        private bool phaseTransitionPending;

        // Procedural child VFX (never overwrite final sprite base color)
        private SpriteRenderer shieldVfx;
        private SpriteRenderer phase2AuraVfx;
        private SpriteRenderer stunHaloVfx;

        private static Sprite cachedShieldSprite;
        private static Sprite cachedGlowSprite;
        private static Sprite cachedRectSprite;

        private void Reset()
        {
            maxHealth = 24f;
            currentHealth = 24f;
            contactDamage = 1f;
            knockbackForceToPlayer = 8.5f;
            knockbackResistance = 1f;
            bufferRewardOnKill = 35f;
            autoDestroyOnDeath = false;
            stayDefeatedPermanently = true;
            deathAnimDuration = 1.4f;
            contactCheckPadding = -0.15f;
        }

        protected override void Awake()
        {
            maxHealth = Mathf.Max(1f, maxHealth);
            knockbackResistance = 1f;
            autoDestroyOnDeath = false;
            stayDefeatedPermanently = true;
            base.Awake();
            if (IsDead)
                return;
            if (rb != null)
            {
                rb.gravityScale = 3f;
                rb.freezeRotation = true;
            }

            CreateProceduralVfxChildren();
            UpdateProceduralVfx();
            PlayAnimState("Idle", true);
        }

        protected override void Start()
        {
            base.Start();
            SetFacing(1);
            OnBossHealthChanged?.Invoke(currentHealth, maxHealth);
        }

        protected override void Update()
        {
            base.Update();
            if (IsDead)
                return;

            UpdateProceduralVfx();
        }

        private void FixedUpdate()
        {
            if (IsDead || rb == null)
                return;

            // Clamp boss position safely inside arena walls
            if (rb.position.x < arenaMinX)
            {
                rb.position = new Vector2(arenaMinX, rb.position.y);
                if (rb.linearVelocity.x < 0f)
                    rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            }
            else if (rb.position.x > arenaMaxX)
            {
                rb.position = new Vector2(arenaMaxX, rb.position.y);
                if (rb.linearVelocity.x > 0f)
                    rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            }

            // Keep horizontal velocity zero during stationary states
            if (CurrentState == BossState.Dormant ||
                CurrentState == BossState.Idle ||
                CurrentState == BossState.Guard ||
                CurrentState == BossState.ShieldBashTelegraph ||
                CurrentState == BossState.AreaSlamTelegraph ||
                CurrentState == BossState.AreaSlam ||
                CurrentState == BossState.EnergyWaveTelegraph ||
                CurrentState == BossState.EnergyWave ||
                CurrentState == BossState.SummonPillars ||
                CurrentState == BossState.PhaseTransition ||
                CurrentState == BossState.Stun)
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            }

            // Body contact damage during active encounter (disabled when Dormant, Transitioning, ShieldBashing, Stunned, Dead)
            if (IsEncounterActive &&
                CurrentState != BossState.Dormant &&
                CurrentState != BossState.PhaseTransition &&
                CurrentState != BossState.ShieldBash &&
                CurrentState != BossState.Stun &&
                CurrentState != BossState.Death)
            {
                TryDealContactOrAttackDamage(false, contactDamage, out _);
            }
        }

        public void StartEncounter()
        {
            if (IsEncounterActive || IsDead)
                return;

            IsEncounterActive = true;
            CurrentState = BossState.Idle;
            FindPlayerReference();
            FacePlayer();

            OnEncounterStarted?.Invoke(this);
            OnBossHealthChanged?.Invoke(currentHealth, maxHealth);
            AudioManager.Instance?.PlayBossMusic();

            if (aiLoopRoutine != null)
                StopCoroutine(aiLoopRoutine);
            aiLoopRoutine = StartCoroutine(BossAILoopRoutine());
        }

        public void ConfigureArena(float minX, float maxX, float floorY)
        {
            arenaMinX = Mathf.Min(minX, maxX);
            arenaMaxX = Mathf.Max(minX, maxX);
            arenaFloorY = floorY;
        }

        public override void TakeDamage(float damage, Vector2 knockbackDirection, float knockbackForce)
        {
            if (IsDead || damage <= 0f)
                return;

            if (CurrentState == BossState.Dormant)
            {
                StartEncounter();
            }

            // Shield Guard counterplay: blocked from front, bypassed by Pogo (above) or flanking from behind!
            if (CurrentState == BossState.Guard)
            {
                bool isPogoFromAbove = knockbackDirection.y < -0.5f;
                bool isHitFromBehind = playerTransform != null &&
                                       Mathf.Abs(playerTransform.position.x - transform.position.x) > 0.1f &&
                                       Mathf.Sign(playerTransform.position.x - transform.position.x) != FacingDirection;

                if (!isPogoFromAbove && !isHitFromBehind)
                {
                    AudioManager.Instance?.PlaySfx(AudioManager.Instance.bossGuardSfx, 0.95f);
                    TriggerShieldBlockFlash();

                    if (playerTransform != null)
                    {
                        PlayerController pCtrl = playerTransform.GetComponentInParent<PlayerController>();
                        if (pCtrl != null)
                        {
                            pCtrl.ApplyKnockback(new Vector2(-pCtrl.FacingDirection * 4.5f, 0f), 0.08f);
                        }
                    }
                    return;
                }
            }

            currentHealth = Mathf.Max(0f, currentHealth - damage);
            TriggerHitFlash();
            AudioManager.Instance?.PlaySfx(AudioManager.Instance.enemyHitSfx, 1.0f, 0.08f);
            OnBossHealthChanged?.Invoke(currentHealth, maxHealth);

            if (currentHealth <= 0f)
            {
                Die();
                return;
            }

            // Phase 2 transition at <= 50% HP
            if (CurrentPhase == 1 && currentHealth <= maxHealth * 0.5f)
            {
                CurrentPhase = 2;
                phaseTransitionPending = true;
                OnBossPhaseChanged?.Invoke(2);
                GrantBufferToPlayer(phase2BufferReward);

                if (activeActionRoutine != null)
                {
                    StopCoroutine(activeActionRoutine);
                    activeActionRoutine = null;
                }
                CleanupActiveShockwaves();
                if (aiLoopRoutine != null)
                {
                    StopCoroutine(aiLoopRoutine);
                    aiLoopRoutine = null;
                }

                IsStaggered = false;
                aiLoopRoutine = StartCoroutine(PhaseTransitionThenResumeRoutine());
            }
        }

        private IEnumerator PhaseTransitionThenResumeRoutine()
        {
            phaseTransitionPending = false;
            CurrentState = BossState.PhaseTransition;
            PlayAnimState("PhaseTransition", true);
            AudioManager.Instance?.PlaySfx(AudioManager.Instance.bossEnergySfx, 0.90f, 0.04f);

            if (rb != null)
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

            float elapsed = 0f;
            while (elapsed < phaseTransitionDuration && !IsDead)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            if (IsDead)
                yield break;

            CurrentState = BossState.Idle;
            PlayAnimState("Idle");
            aiLoopRoutine = StartCoroutine(BossAILoopRoutine());
        }

        private IEnumerator BossAILoopRoutine()
        {
            while (!IsDead && IsEncounterActive)
            {
                if (IsPlayerDead())
                {
                    CurrentState = BossState.Idle;
                    PlayAnimState("Idle");
                    if (rb != null)
                        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                    yield return new WaitForSeconds(0.25f);
                    continue;
                }

                if (phaseTransitionPending)
                {
                    yield return null;
                    continue;
                }

                // Brief breathing room / approach walk between attacks
                float approachTime = CurrentPhase == 2 ? 0.55f : 0.85f;
                float elapsed = 0f;
                var waitFixed = new WaitForFixedUpdate();

                while (elapsed < approachTime && !IsDead && !IsPlayerDead() && !phaseTransitionPending)
                {
                    FacePlayer();
                    float dist = GetHorizontalDistanceToPlayer();
                    if (dist > 3.8f)
                    {
                        CurrentState = BossState.Walk;
                        PlayAnimState("Walk");
                        float spd = CurrentPhase == 2 ? walkSpeedPhase2 : walkSpeed;
                        if (rb != null)
                            rb.linearVelocity = new Vector2(FacingDirection * spd, rb.linearVelocity.y);
                    }
                    else
                    {
                        CurrentState = BossState.Idle;
                        PlayAnimState("Idle");
                        if (rb != null)
                            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                    }

                    elapsed += Time.fixedDeltaTime;
                    yield return waitFixed;
                }

                if (IsDead || IsPlayerDead() || phaseTransitionPending)
                    continue;

                BossAction nextAction = ChooseNextAction();
                lastAction = nextAction;
                FacePlayer();

                IEnumerator routine = nextAction switch
                {
                    BossAction.Guard => GuardRoutine(),
                    BossAction.ShieldBash => ShieldBashRoutine(),
                    BossAction.AreaSlam => AreaSlamRoutine(),
                    BossAction.EnergyWave => EnergyWaveRoutine(),
                    BossAction.SummonPillars => SummonPillarsRoutine(),
                    _ => ShieldBashRoutine()
                };

                activeActionRoutine = StartCoroutine(routine);
                yield return activeActionRoutine;
                activeActionRoutine = null;
            }
        }

        private BossAction ChooseNextAction()
        {
            float dist = GetHorizontalDistanceToPlayer();
            var candidates = new List<(BossAction action, int weight)>(5);

            void AddCandidate(BossAction action, int weight)
            {
                if (action == lastAction || weight <= 0)
                    return;
                candidates.Add((action, weight));
            }

            if (dist < 4.5f)
            {
                AddCandidate(BossAction.Guard, 32);
                AddCandidate(BossAction.AreaSlam, 34);
                AddCandidate(BossAction.ShieldBash, 24);
                AddCandidate(BossAction.EnergyWave, 10);
                if (CurrentPhase == 2)
                    AddCandidate(BossAction.SummonPillars, 22);
            }
            else if (dist < 9.0f)
            {
                AddCandidate(BossAction.ShieldBash, 34);
                AddCandidate(BossAction.EnergyWave, 28);
                AddCandidate(BossAction.AreaSlam, 20);
                AddCandidate(BossAction.Guard, 14);
                if (CurrentPhase == 2)
                    AddCandidate(BossAction.SummonPillars, 28);
            }
            else
            {
                AddCandidate(BossAction.EnergyWave, 40);
                AddCandidate(BossAction.ShieldBash, 34);
                if (CurrentPhase == 2)
                    AddCandidate(BossAction.SummonPillars, 34);
                AddCandidate(BossAction.AreaSlam, 8);
            }

            if (candidates.Count == 0)
                return BossAction.ShieldBash;

            int totalWeight = 0;
            for (int i = 0; i < candidates.Count; i++)
                totalWeight += candidates[i].weight;

            int roll = UnityEngine.Random.Range(0, totalWeight);
            int acc = 0;
            for (int i = 0; i < candidates.Count; i++)
            {
                acc += candidates[i].weight;
                if (roll < acc)
                    return candidates[i].action;
            }

            return candidates[0].action;
        }

        private IEnumerator GuardRoutine()
        {
            CurrentState = BossState.Guard;
            PlayAnimState("Guard", true);
            FacePlayer();

            if (rb != null)
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

            float dur = CurrentPhase == 2 ? guardDurationPhase2 : guardDuration;
            yield return new WaitForSeconds(dur);
        }

        private IEnumerator ShieldBashRoutine()
        {
            // 1. Telegraph (PARRYABLE charge!)
            CurrentState = BossState.ShieldBashTelegraph;
            PlayAnimState("ShieldBashTelegraph", true);
            FacePlayer();
            AudioManager.Instance?.PlaySfxAtWorldPosition(AudioManager.Instance.enemyTelegraphSfx, transform.position, 22f, 0.70f, 0.04f);

            if (rb != null)
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

            float telegraph = CurrentPhase == 2 ? shieldBashTelegraphPhase2 : shieldBashTelegraph;
            yield return new WaitForSeconds(telegraph);

            if (IsDead || IsStaggered)
                yield break;

            // 2. Active Shield Bash Charge
            CurrentState = BossState.ShieldBash;
            PlayAnimState("ShieldBash", true);

            float speed = CurrentPhase == 2 ? shieldBashSpeedPhase2 : shieldBashSpeed;
            float elapsed = 0f;
            bool hitPlayerOnce = false;
            var waitFixed = new WaitForFixedUpdate();

            while (elapsed < shieldBashDuration && !IsDead && CurrentState == BossState.ShieldBash)
            {
                if ((FacingDirection < 0 && transform.position.x <= arenaMinX + 0.1f) ||
                    (FacingDirection > 0 && transform.position.x >= arenaMaxX - 0.1f))
                {
                    break;
                }

                if (rb != null)
                {
                    rb.linearVelocity = new Vector2(FacingDirection * speed, rb.linearVelocity.y);
                }

                if (!hitPlayerOnce)
                {
                    Vector2 frontCenter = new Vector2(transform.position.x + FacingDirection * 1.1f, transform.position.y + 1.4f);
                    bool dealt = TryDealBoxAttackDamage(frontCenter, new Vector2(2.2f, 2.8f), true, 1f, out bool wasParried);
                    if (wasParried)
                    {
                        yield break; // OnParried already switched to StunRoutine
                    }
                    if (dealt)
                    {
                        hitPlayerOnce = true;
                    }
                }

                elapsed += Time.fixedDeltaTime;
                yield return waitFixed;
            }

            if (rb != null)
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

            CurrentState = BossState.Idle;
            PlayAnimState("Idle");
            yield return new WaitForSeconds(0.32f);
        }

        private IEnumerator AreaSlamRoutine()
        {
            // 1. Telegraph
            CurrentState = BossState.AreaSlamTelegraph;
            PlayAnimState("AreaSlamTelegraph", true);
            FacePlayer();
            AudioManager.Instance?.PlaySfxAtWorldPosition(AudioManager.Instance.enemyTelegraphSfx, transform.position, 22f, 0.55f, 0.02f);

            float telegraph = CurrentPhase == 2 ? areaSlamTelegraphPhase2 : areaSlamTelegraph;
            yield return new WaitForSeconds(telegraph);

            if (IsDead || IsStaggered)
                yield break;

            // 2. Slam & Left/Right Low Shockwaves (Counterplay: Jump / Pogo)
            CurrentState = BossState.AreaSlam;
            PlayAnimState("AreaSlam", true);
            AudioManager.Instance?.PlaySfx(AudioManager.Instance.bossSlamSfx, 0.90f, 0.05f);

            CleanupActiveShockwaves();
            activeLeftShockwave = SpawnShockwaveVisual(-1);
            activeRightShockwave = SpawnShockwaveVisual(1);

            const float slamDuration = 0.30f;
            float elapsed = 0f;
            bool hitLeftOrRight = false;
            var waitFixed = new WaitForFixedUpdate();

            while (elapsed < slamDuration && !IsDead && CurrentState == BossState.AreaSlam)
            {
                float t = Mathf.Clamp01(elapsed / slamDuration);
                float waveOffsetX = Mathf.Lerp(1.6f, 3.2f, t);
                float waveWidth = Mathf.Lerp(2.2f, 4.2f, t);
                float waveAlpha = 1f - t * 0.85f;

                UpdateShockwaveVisual(activeLeftShockwave, -1, waveOffsetX, waveWidth, waveAlpha);
                UpdateShockwaveVisual(activeRightShockwave, 1, waveOffsetX, waveWidth, waveAlpha);

                if (!hitLeftOrRight)
                {
                    Vector2 leftCenter = new Vector2(transform.position.x - 2.6f, arenaFloorY + 0.62f);
                    Vector2 rightCenter = new Vector2(transform.position.x + 2.6f, arenaFloorY + 0.62f);
                    Vector2 shockSize = new Vector2(4.2f, 1.25f);

                    if (TryDealBoxAttackDamage(leftCenter, shockSize, false, 1f, out _) ||
                        TryDealBoxAttackDamage(rightCenter, shockSize, false, 1f, out _))
                    {
                        hitLeftOrRight = true;
                    }
                }

                elapsed += Time.fixedDeltaTime;
                yield return waitFixed;
            }

            CleanupActiveShockwaves();

            CurrentState = BossState.Idle;
            PlayAnimState("Idle");
            yield return new WaitForSeconds(0.28f);
        }

        private IEnumerator EnergyWaveRoutine()
        {
            // 1. Telegraph
            CurrentState = BossState.EnergyWaveTelegraph;
            PlayAnimState("EnergyWaveTelegraph", true);
            FacePlayer();

            float telegraph = CurrentPhase == 2 ? energyWaveTelegraphPhase2 : energyWaveTelegraph;
            yield return new WaitForSeconds(telegraph);

            if (IsDead || IsStaggered)
                yield break;

            // 2. Launch Wave toward Bit
            CurrentState = BossState.EnergyWave;
            PlayAnimState("EnergyWave", true);
            AudioManager.Instance?.PlaySfx(AudioManager.Instance.bossEnergySfx, 0.72f, 0.05f);

            int dir = FacingDirection;
            float spawnX = Mathf.Clamp(transform.position.x + dir * 1.45f, arenaMinX + 0.4f, arenaMaxX - 0.4f);
            Vector3 spawnPos = new Vector3(spawnX, arenaFloorY + 0.65f, 0f);
            float waveSpeed = CurrentPhase == 2 ? energyWaveSpeedPhase2 : energyWaveSpeed;

            BossEnergyWave wave;
            if (energyWavePrefab != null)
            {
                wave = Instantiate(energyWavePrefab, spawnPos, Quaternion.identity);
            }
            else
            {
                GameObject go = new GameObject("BossEnergyWave_Runtime");
                go.transform.position = spawnPos;
                wave = go.AddComponent<BossEnergyWave>();
            }

            wave.Initialize(dir, waveSpeed, arenaMinX, arenaMaxX, 1f);
            RegisterHazard(wave.gameObject);

            yield return new WaitForSeconds(0.32f);
        }

        private IEnumerator SummonPillarsRoutine()
        {
            CurrentState = BossState.SummonPillars;
            PlayAnimState("SummonPillars", true);
            FacePlayer();
            AudioManager.Instance?.PlaySfx(AudioManager.Instance.bossEnergySfx, 0.75f, 0.06f);

            yield return new WaitForSeconds(summonPillarsTelegraph);

            if (IsDead || IsStaggered)
                yield break;

            int pillarCount = currentHealth <= 6f ? 4 : 3;
            float minSpawnX = arenaMinX + 1.4f;
            float maxSpawnX = arenaMaxX - 1.4f;
            const float minSpacing = 3.6f;

            var chosenX = new List<float>(pillarCount);

            // Always place 1 pillar on Bit's current X (clamped inside arena)
            float playerX = playerTransform != null
                ? Mathf.Clamp(playerTransform.position.x, minSpawnX, maxSpawnX)
                : (minSpawnX + maxSpawnX) * 0.5f;
            chosenX.Add(playerX);

            // Fill remaining pillars with guaranteed >= 3.6u spacing so Bit always has a safe dash gap
            int attempts = 0;
            while (chosenX.Count < pillarCount && attempts < 60)
            {
                attempts++;
                float candidate = UnityEngine.Random.Range(minSpawnX, maxSpawnX);
                bool valid = true;
                for (int i = 0; i < chosenX.Count; i++)
                {
                    if (Mathf.Abs(candidate - chosenX[i]) < minSpacing)
                    {
                        valid = false;
                        break;
                    }
                }
                if (valid)
                {
                    chosenX.Add(candidate);
                }
            }

            for (int i = 0; i < chosenX.Count; i++)
            {
                Vector3 pos = new Vector3(chosenX[i], arenaFloorY, 0f);
                BossEnergyPillar pillar;
                if (energyPillarPrefab != null)
                {
                    pillar = Instantiate(energyPillarPrefab, pos, Quaternion.identity);
                }
                else
                {
                    GameObject go = new GameObject("BossEnergyPillar_Runtime");
                    go.transform.position = pos;
                    pillar = go.AddComponent<BossEnergyPillar>();
                }

                pillar.Initialize(0.75f, 0.45f, 1f);
                RegisterHazard(pillar.gameObject);
            }

            yield return new WaitForSeconds(0.55f);
        }

        public void OnParried(GameObject parrier)
        {
            if (IsDead || CurrentState == BossState.Stun || CurrentState == BossState.PhaseTransition)
                return;

            if (activeActionRoutine != null)
            {
                StopCoroutine(activeActionRoutine);
                activeActionRoutine = null;
            }
            CleanupActiveShockwaves();
            if (aiLoopRoutine != null)
            {
                StopCoroutine(aiLoopRoutine);
                aiLoopRoutine = null;
            }

            if (parrier != null)
            {
                PlayerHealthController health = parrier.GetComponentInParent<PlayerHealthController>();
                if (health != null && parryBufferReward > 0f)
                {
                    health.AddBuffer(parryBufferReward);
                }
            }

            aiLoopRoutine = StartCoroutine(StunThenResumeRoutine());
        }

        private IEnumerator StunThenResumeRoutine()
        {
            IsStaggered = true;
            CurrentState = BossState.Stun;
            PlayAnimState("Stun", true);

            if (rb != null)
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

            float elapsed = 0f;
            while (elapsed < stunDuration && !IsDead && !phaseTransitionPending)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            IsStaggered = false;
            if (IsDead)
                yield break;

            CurrentState = BossState.Idle;
            PlayAnimState("Idle");
            aiLoopRoutine = StartCoroutine(BossAILoopRoutine());
        }

        protected override void Die()
        {
            if (IsDead)
                return;

            ClearActiveHazards();
            HideProceduralVfx();

            CurrentState = BossState.Death;
            IsEncounterActive = false;

            if (aiLoopRoutine != null)
            {
                StopCoroutine(aiLoopRoutine);
                aiLoopRoutine = null;
            }
            if (activeActionRoutine != null)
            {
                StopCoroutine(activeActionRoutine);
                activeActionRoutine = null;
            }
            CleanupActiveShockwaves();

            base.Die();

            AudioManager.Instance?.PlaySfx(AudioManager.Instance.bossSlamSfx, 0.95f);
            AudioManager.Instance?.ResumeSceneMusic();

            OnBossHealthChanged?.Invoke(0f, maxHealth);
            OnBossDefeated?.Invoke(this);

            StartCoroutine(DeathFadeRoutine());
        }

        private IEnumerator DeathFadeRoutine()
        {
            float elapsed = 0f;
            Color startColor = spriteRenderer != null ? spriteRenderer.color : Color.white;
            while (elapsed < deathAnimDuration)
            {
                elapsed += Time.deltaTime;
                if (spriteRenderer != null)
                {
                    float alpha = 1f - Mathf.Clamp01(elapsed / deathAnimDuration);
                    spriteRenderer.color = new Color(startColor.r, startColor.g, startColor.b, alpha);
                }
                yield return null;
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.enabled = false;
            }
        }

        private void GrantBufferToPlayer(float amount)
        {
            PlayerHealthController health = playerHealth != null
                ? playerHealth
                : (playerTransform != null ? playerTransform.GetComponentInParent<PlayerHealthController>() : null);
            if (health == null)
            {
                health = FindAnyObjectByType<PlayerHealthController>();
            }
            health?.AddBuffer(amount);
        }

        private void FacePlayer()
        {
            if (playerTransform == null)
                return;

            float dx = playerTransform.position.x - transform.position.x;
            if (Mathf.Abs(dx) > 0.1f)
            {
                SetFacing(dx >= 0f ? 1 : -1);
            }
        }

        private float GetHorizontalDistanceToPlayer()
        {
            if (playerTransform == null)
                return 99f;
            return Mathf.Abs(playerTransform.position.x - transform.position.x);
        }

        private void RegisterHazard(GameObject hazard)
        {
            activeHazards.RemoveAll(h => h == null);
            if (hazard != null)
            {
                activeHazards.Add(hazard);
            }
        }

        private void ClearActiveHazards()
        {
            for (int i = 0; i < activeHazards.Count; i++)
            {
                if (activeHazards[i] != null)
                {
                    Destroy(activeHazards[i]);
                }
            }
            activeHazards.Clear();
        }

        private void CreateProceduralVfxChildren()
        {
            shieldVfx = CreateVfxChild("ShieldVfx", GetOrCreateShieldSprite(), 12);
            phase2AuraVfx = CreateVfxChild("Phase2AuraVfx", GetOrCreateGlowSprite(), 4);
            stunHaloVfx = CreateVfxChild("StunHaloVfx", GetOrCreateGlowSprite(), 13);

            phase2AuraVfx.transform.localPosition = new Vector3(0f, 1.9f, 0f);
            phase2AuraVfx.transform.localScale = new Vector3(3.8f, 4.8f, 1f);
            stunHaloVfx.transform.localPosition = new Vector3(0f, 3.65f, 0f);
            stunHaloVfx.transform.localScale = new Vector3(1.8f, 0.9f, 1f);
        }

        private SpriteRenderer CreateVfxChild(string childName, Sprite sprite, int sortingOrder)
        {
            Transform existing = transform.Find(childName);
            GameObject go = existing != null ? existing.gameObject : new GameObject(childName);
            if (existing == null)
            {
                go.transform.SetParent(transform, false);
            }

            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            if (sr == null)
            {
                sr = go.AddComponent<SpriteRenderer>();
            }

            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
            sr.enabled = false;
            return sr;
        }

        private void HideProceduralVfx()
        {
            if (shieldVfx != null) shieldVfx.enabled = false;
            if (phase2AuraVfx != null) phase2AuraVfx.enabled = false;
            if (stunHaloVfx != null) stunHaloVfx.enabled = false;
        }

        private void UpdateProceduralVfx()
        {
            float t = Time.time;

            if (shieldVfx != null)
            {
                bool showShield = CurrentState == BossState.Guard ||
                                  CurrentState == BossState.ShieldBashTelegraph ||
                                  CurrentState == BossState.ShieldBash;
                shieldVfx.enabled = showShield;
                if (showShield)
                {
                    shieldVfx.transform.localPosition = new Vector3(FacingDirection * 1.15f, 1.85f, 0f);
                    shieldVfx.flipX = FacingDirection < 0;
                    if (CurrentState == BossState.ShieldBashTelegraph)
                    {
                        float blink = 0.5f + 0.5f * Mathf.Sin(t * 36f);
                        shieldVfx.color = Color.Lerp(new Color(0.72f, 0.30f, 1f, 0.85f), new Color(1f, 0.86f, 0.35f, 1f), blink);
                        shieldVfx.transform.localScale = new Vector3(1.1f, 1.2f, 1f);
                    }
                    else if (CurrentState == BossState.ShieldBash)
                    {
                        shieldVfx.color = new Color(0.92f, 0.55f, 1f, 0.98f);
                        shieldVfx.transform.localScale = new Vector3(1.25f, 1.25f, 1f);
                    }
                    else if (shieldFlashRoutine == null)
                    {
                        shieldVfx.color = new Color(0.72f, 0.30f, 1f, 0.72f + 0.14f * Mathf.Sin(t * 8f));
                        shieldVfx.transform.localScale = new Vector3(1.0f, 1.1f, 1f);
                    }
                }
            }

            if (phase2AuraVfx != null)
            {
                bool showAura = CurrentPhase == 2 || CurrentState == BossState.PhaseTransition;
                phase2AuraVfx.enabled = showAura;
                if (showAura)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(t * 10f);
                    phase2AuraVfx.color = new Color(0.62f, 0.16f, 0.95f, Mathf.Lerp(0.18f, 0.38f, pulse));
                    float s = CurrentState == BossState.PhaseTransition ? 4.8f + pulse * 0.9f : 3.8f + pulse * 0.35f;
                    phase2AuraVfx.transform.localScale = new Vector3(s, s * 1.2f, 1f);
                }
            }

            if (stunHaloVfx != null)
            {
                bool showStun = CurrentState == BossState.Stun;
                stunHaloVfx.enabled = showStun;
                if (showStun)
                {
                    float blink = 0.5f + 0.5f * Mathf.Sin(t * 20f);
                    stunHaloVfx.color = Color.Lerp(new Color(0.25f, 0.95f, 1f, 0.85f), new Color(1f, 0.92f, 0.35f, 0.95f), blink);
                }
            }
        }

        private void TriggerShieldBlockFlash()
        {
            if (shieldFlashRoutine != null)
                StopCoroutine(shieldFlashRoutine);
            shieldFlashRoutine = StartCoroutine(ShieldBlockFlashRoutine());
        }

        private IEnumerator ShieldBlockFlashRoutine()
        {
            if (shieldVfx != null)
            {
                shieldVfx.color = new Color(1f, 0.95f, 1f, 1f);
                shieldVfx.transform.localScale = new Vector3(1.38f, 1.38f, 1f);
            }
            yield return new WaitForSeconds(0.10f);
            shieldFlashRoutine = null;
        }

        private void CleanupActiveShockwaves()
        {
            if (activeLeftShockwave != null)
            {
                Destroy(activeLeftShockwave);
                activeLeftShockwave = null;
            }
            if (activeRightShockwave != null)
            {
                Destroy(activeRightShockwave);
                activeRightShockwave = null;
            }
        }

        private GameObject SpawnShockwaveVisual(int dir)
        {
            GameObject go = new GameObject(dir < 0 ? "BossShockwave_L" : "BossShockwave_R");
            go.transform.position = new Vector3(transform.position.x + dir * 1.6f, arenaFloorY + 0.62f, 0f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GetOrCreateRectSprite();
            sr.sortingOrder = 14;
            sr.color = new Color(0.72f, 0.30f, 1f, 0.92f);
            go.transform.localScale = new Vector3(2.2f, 1.15f, 1f);
            RegisterHazard(go);
            return go;
        }

        private void UpdateShockwaveVisual(GameObject wave, int dir, float offsetX, float width, float alpha)
        {
            if (wave == null)
                return;
            wave.transform.position = new Vector3(transform.position.x + dir * offsetX, arenaFloorY + 0.62f, 0f);
            wave.transform.localScale = new Vector3(width, 1.15f * Mathf.Clamp01(alpha + 0.25f), 1f);
            SpriteRenderer sr = wave.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.color = new Color(0.78f, 0.38f, 1f, alpha);
            }
        }

        private static Sprite GetOrCreateShieldSprite()
        {
            if (cachedShieldSprite != null)
                return cachedShieldSprite;

            const int w = 48;
            const int h = 96;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            for (int y = 0; y < h; y++)
            {
                float ny = (y / (float)(h - 1)) * 2f - 1f;
                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)(w - 1);
                    float curve = 0.72f * (1f - ny * ny * 0.75f);
                    float dist = Mathf.Abs(nx - curve);
                    if (dist > 0.26f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }
                    float a = 1f - (dist / 0.26f);
                    Color c = Color.Lerp(new Color(0.72f, 0.30f, 1f, a), new Color(0.96f, 0.88f, 1f, a), a * a);
                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            cachedShieldSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
            cachedShieldSprite.hideFlags = HideFlags.HideAndDontSave;
            return cachedShieldSprite;
        }

        private static Sprite GetOrCreateGlowSprite()
        {
            if (cachedGlowSprite != null)
                return cachedGlowSprite;

            const int sq = 64;
            Texture2D tex = new Texture2D(sq, sq, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            for (int y = 0; y < sq; y++)
            {
                float ny = (y / (float)(sq - 1)) * 2f - 1f;
                for (int x = 0; x < sq; x++)
                {
                    float nx = (x / (float)(sq - 1)) * 2f - 1f;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = Mathf.Clamp01(1f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            }

            tex.Apply();
            cachedGlowSprite = Sprite.Create(tex, new Rect(0, 0, sq, sq), new Vector2(0.5f, 0.5f), sq);
            cachedGlowSprite.hideFlags = HideFlags.HideAndDontSave;
            return cachedGlowSprite;
        }

        private static Sprite GetOrCreateRectSprite()
        {
            if (cachedRectSprite != null)
                return cachedRectSprite;

            const int sq = 32;
            Texture2D tex = new Texture2D(sq, sq, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            for (int y = 0; y < sq; y++)
            {
                float ny = y / (float)(sq - 1);
                float aY = 1f - ny * 0.7f;
                for (int x = 0; x < sq; x++)
                {
                    float nx = Mathf.Abs((x / (float)(sq - 1)) * 2f - 1f);
                    float aX = Mathf.Clamp01(1f - nx * nx);
                    Color c = Color.Lerp(new Color(0.72f, 0.30f, 1f, 1f), new Color(0.95f, 0.85f, 1f, 1f), (1f - ny) * (1f - nx));
                    c.a = aX * aY;
                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            cachedRectSprite = Sprite.Create(tex, new Rect(0, 0, sq, sq), new Vector2(0.5f, 0.5f), sq);
            cachedRectSprite.hideFlags = HideFlags.HideAndDontSave;
            return cachedRectSprite;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.72f, 0.30f, 1f, 0.65f);
            float midX = (arenaMinX + arenaMaxX) * 0.5f;
            float width = Mathf.Max(0.5f, arenaMaxX - arenaMinX);
            Gizmos.DrawWireCube(new Vector3(midX, arenaFloorY + 2.5f, 0f), new Vector3(width, 5f, 0f));
        }
    }
}
