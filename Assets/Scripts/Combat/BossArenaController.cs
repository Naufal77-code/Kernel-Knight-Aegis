using KernelKnight.Player;
using KernelKnight.UI;
using UnityEngine;

namespace KernelKnight.Combat
{
    public class BossArenaController : MonoBehaviour
    {
        [Header("Arena References")]
        [SerializeField] private TrojanGoliathBoss boss;
        [SerializeField] private Collider2D encounterTrigger;
        [SerializeField] private GameObject postBossGate;

        [Header("Victory Banner")]
        [SerializeField] private float victoryBannerDuration = 3.0f;

        [Header("UI")]
        [SerializeField] private bool showBossHealthBar = false;

        private bool encounterLocked;
        private float victoryBannerTimer;
        private float displayedHpRatio = 1f;
        private float trailHpRatio = 1f;

        private Texture2D whiteTex;
        private GUIStyle nameStyle;
        private GUIStyle subStyle;
        private GUIStyle bannerStyle;
        private GUIStyle stateHintStyle;

        private void Awake()
        {
            if (boss == null)
            {
                boss = GetComponentInChildren<TrojanGoliathBoss>(true);
            }

            if (encounterTrigger != null)
            {
                BossEncounterTriggerRelay relay = encounterTrigger.GetComponent<BossEncounterTriggerRelay>();
                if (relay == null)
                {
                    relay = encounterTrigger.gameObject.AddComponent<BossEncounterTriggerRelay>();
                }
                relay.Bind(this);
            }
        }

        private void Start()
        {
            if (postBossGate != null)
            {
                postBossGate.SetActive(false);
            }

            if (boss != null)
            {
                boss.OnEncounterStarted += HandleEncounterStarted;
                boss.OnBossDefeated += HandleBossDefeated;
                displayedHpRatio = boss.MaxHealth > 0f ? boss.CurrentHealth / boss.MaxHealth : 1f;
                trailHpRatio = displayedHpRatio;
            }
        }

        private void OnDestroy()
        {
            if (boss != null)
            {
                boss.OnEncounterStarted -= HandleEncounterStarted;
                boss.OnBossDefeated -= HandleBossDefeated;
            }
        }

        private void Update()
        {
            if (victoryBannerTimer > 0f && !PauseMenuController.IsPaused)
            {
                victoryBannerTimer = Mathf.Max(0f, victoryBannerTimer - Time.unscaledDeltaTime);
            }

            if (boss != null && boss.MaxHealth > 0f)
            {
                float target = Mathf.Clamp01(boss.CurrentHealth / boss.MaxHealth);
                displayedHpRatio = Mathf.Lerp(displayedHpRatio, target, Time.unscaledDeltaTime * 14f);
                trailHpRatio = target < trailHpRatio
                    ? Mathf.MoveTowards(trailHpRatio, target, Time.unscaledDeltaTime * 0.35f)
                    : target;
            }

            // Safety bounds fallback in case trigger event was bypassed
            if (!encounterLocked && boss != null && !boss.IsDefeated && encounterTrigger != null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null && encounterTrigger.bounds.Contains(player.transform.position))
                {
                    PlayerHealthController health = player.GetComponentInParent<PlayerHealthController>();
                    if (health == null || !health.IsDead)
                    {
                        ActivateEncounter();
                    }
                }
            }
        }

        public void ActivateEncounter()
        {
            if (encounterLocked || boss == null || boss.IsDefeated)
                return;

            encounterLocked = true;
            if (postBossGate != null)
            {
                postBossGate.SetActive(true);
            }
            if (encounterTrigger != null)
            {
                encounterTrigger.enabled = false;
            }

            boss.StartEncounter();
        }

        private void HandleEncounterStarted(IBossEncounter encounter)
        {
            encounterLocked = true;
            if (postBossGate != null && !encounter.IsDefeated)
            {
                postBossGate.SetActive(true);
            }
            if (encounterTrigger != null)
            {
                encounterTrigger.enabled = false;
            }
            KernelKnight.UI.AegisCyberOsOverlay.NotifyBossEncounterStarted(encounter.BossName);
        }

        private void HandleBossDefeated(IBossEncounter encounter)
        {
            if (postBossGate != null)
            {
                postBossGate.SetActive(false);
            }

            victoryBannerTimer = victoryBannerDuration;
            KernelKnight.UI.AegisCyberOsOverlay.NotifyBossPurged(encounter.BossName);
        }

        private void EnsureGuiResources()
        {
            if (whiteTex == null)
            {
                whiteTex = Texture2D.whiteTexture;
            }

            if (nameStyle == null)
            {
                nameStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 18,
                    fontStyle = FontStyle.Bold,
                    richText = true
                };
                nameStyle.normal.textColor = new Color(0.95f, 0.90f, 1f, 1f);
            }

            if (subStyle == null)
            {
                subStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 12,
                    fontStyle = FontStyle.Bold,
                    richText = true
                };
                subStyle.normal.textColor = new Color(0.84f, 0.56f, 1f, 1f);
            }

            if (stateHintStyle == null)
            {
                stateHintStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 13,
                    fontStyle = FontStyle.Bold,
                    richText = true
                };
                stateHintStyle.normal.textColor = new Color(1f, 0.92f, 0.35f, 1f);
            }

            if (bannerStyle == null)
            {
                bannerStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 30,
                    fontStyle = FontStyle.Bold,
                    richText = true
                };
                bannerStyle.normal.textColor = new Color(0.88f, 0.62f, 1f, 1f);
            }
        }

        private void OnGUI()
        {
            if (boss == null || PauseMenuController.IsPaused || MinimapController.IsOpen)
                return;

            EnsureGuiResources();

            if (showBossHealthBar && boss.IsEncounterActive && !boss.IsDefeated)
            {
                DrawBossHealthBar();
            }

            if (victoryBannerTimer > 0f)
            {
                DrawVictoryBanner();
            }
        }

        private void DrawBossHealthBar()
        {
            float barWidth = Mathf.Min(Screen.width * 0.62f, 680f);
            float barHeight = 16f;
            float x = (Screen.width - barWidth) * 0.5f;
            float y = Screen.height - 64f;

            string title = boss.CurrentPhase == 2
                ? $"{boss.BossName}  <color=#D28CFF>[PHASE II - OVERCLOCKED]</color>"
                : boss.BossName;

            // Title shadow + text
            GUI.color = new Color(0f, 0f, 0f, 0.85f);
            GUI.Label(new Rect(x + 1f, y - 31f, barWidth, 28f), title, nameStyle);
            GUI.color = Color.white;
            GUI.Label(new Rect(x, y - 32f, barWidth, 28f), title, nameStyle);

            // Obsidian frame
            DrawRect(new Rect(x - 4f, y - 4f, barWidth + 8f, barHeight + 8f), new Color(0.06f, 0.04f, 0.10f, 0.92f));
            DrawRect(new Rect(x - 2f, y - 2f, barWidth + 4f, barHeight + 4f), new Color(0.72f, 0.30f, 1f, 0.65f));
            DrawRect(new Rect(x, y, barWidth, barHeight), new Color(0.11f, 0.08f, 0.16f, 0.95f));

            // Trailing white/lavender damage bar
            DrawRect(new Rect(x, y, barWidth * trailHpRatio, barHeight), new Color(0.95f, 0.82f, 1f, 0.80f));

            // Neon purple HP fill
            Color hpColor = boss.CurrentPhase == 2
                ? new Color(0.84f, 0.32f, 1f, 1f)
                : new Color(0.72f, 0.30f, 1f, 1f);
            DrawRect(new Rect(x, y, barWidth * displayedHpRatio, barHeight), hpColor);
            // Subtle top highlight
            DrawRect(new Rect(x, y, barWidth * displayedHpRatio, 3f), new Color(1f, 0.86f, 1f, 0.55f));

            // Compact state hint
            if (boss.CurrentState == TrojanGoliathBoss.BossState.Stun)
            {
                GUI.Label(new Rect(x, y + barHeight + 6f, barWidth, 22f), "<color=#55FFEE>STUNNED — COUNTERATTACK!</color>", stateHintStyle);
            }
            else if (boss.CurrentState == TrojanGoliathBoss.BossState.Guard)
            {
                GUI.Label(new Rect(x, y + barHeight + 6f, barWidth, 22f), "<color=#D28CFF>SHIELD GUARD — POGO OR ATTACK FROM BEHIND</color>", subStyle);
            }
        }

        private void DrawVictoryBanner()
        {
            float alpha = victoryBannerTimer < 0.8f ? Mathf.Clamp01(victoryBannerTimer / 0.8f) : 1f;
            float w = Mathf.Min(Screen.width * 0.8f, 760f);
            float h = 72f;
            float x = (Screen.width - w) * 0.5f;
            float y = Screen.height * 0.30f;

            DrawRect(new Rect(x, y, w, h), new Color(0.05f, 0.03f, 0.09f, 0.82f * alpha));
            DrawRect(new Rect(x, y, w, 2f), new Color(0.72f, 0.30f, 1f, 0.90f * alpha));
            DrawRect(new Rect(x, y + h - 2f, w, 2f), new Color(0.72f, 0.30f, 1f, 0.90f * alpha));

            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.Label(new Rect(x, y + 6f, w, h - 12f), "TROJAN GOLIATH PURGED", bannerStyle);
            GUI.color = Color.white;
        }

        private void DrawRect(Rect rect, Color color)
        {
            Color prev = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, whiteTex);
            GUI.color = prev;
        }
    }

    public class BossEncounterTriggerRelay : MonoBehaviour
    {
        private BossArenaController owner;

        public void Bind(BossArenaController arenaController)
        {
            owner = arenaController;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (owner == null || other == null)
                return;

            if (!other.CompareTag("Player") && other.GetComponentInParent<PlayerHealthController>() == null)
                return;

            PlayerHealthController health = other.GetComponentInParent<PlayerHealthController>();
            if (health != null && health.IsDead)
                return;

            owner.ActivateEncounter();
        }
    }
}
