using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KernelKnight.Player
{
    public sealed class IntegrityHud : MonoBehaviour
    {
        private static readonly Color EmptyIntegrity = new Color(0.3f, 0.38f, 0.52f, 0.42f);
        private static readonly Color EnergyColor = new Color(0.12f, 0.72f, 1f, 1f);
        private static readonly Color CrackedZoneColor = new Color(0.95f, 0.18f, 0.42f, 0.55f);

        private const int MaxHeartSlots = 8;
        private const float PanelWidth = 560f;
        private const float PanelHeight = 196f;
        private const float EnergyBarMinX = 62f;
        private const float EnergyBarMaxX = 290f;
        private const int CriticalIntegrityThreshold = 2;

        private PlayerHealthController health;
        private GameObject canvasObject;
        private RectTransform panel;
        private RectTransform energyFill;
        private GameObject energyCrackedOverlay;
        private Image[] integrityIcons;
        private Sprite normalIntegrityIcon;
        private Sprite criticalIntegrityIcon;
        private TMP_Text dataCounterText;
        private Rect lastSafeArea;

        public void Initialize(PlayerHealthController owner)
        {
            health = owner;
            Build();
            RefreshIntegrity(health.CurrentIntegrity, health.MaxIntegrity);
            RefreshEnergy(health.CurrentBuffer, health.MaxBuffer);
            RefreshDataCounter(ProfileSaveSystem.GetDataBytes());
            RefreshCrackedBufferVisual();

            health.OnHealthChanged += RefreshIntegrity;
            health.OnBufferChanged += RefreshEnergy;
            ProfileSaveSystem.DataBytesChanged += RefreshDataCounter;
            ProfileSaveSystem.ProgressionChanged += RefreshCrackedBufferVisual;
        }

        private void Build()
        {
            canvasObject = new GameObject("Gameplay HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            panel = CreateRect(canvasObject.transform, "Status HUD", new Vector2(PanelWidth, PanelHeight));
            panel.pivot = new Vector2(0f, 1f);

            Sprite crystal = LoadIcon("UI/Icon_Crystal");
            Sprite dataIcon = Resources.Load<Sprite>("Items/DataPacket");
            normalIntegrityIcon = LoadIcon("UI/Icon_Ornate_Crystal_Heart");
            criticalIntegrityIcon = LoadIcon("UI/Icon_Crimson_Heart");

            // Support up to 8 dynamic Integrity Hearts (5 base + 2 Upgrade + 1 Firewall Chip)
            integrityIcons = new Image[MaxHeartSlots];
            const float heartSize = 62f;
            const float heartSpacing = 66f;
            for (int i = 0; i < integrityIcons.Length; i++)
            {
                float x = i * heartSpacing;
                integrityIcons[i] = CreateIcon(panel, $"Bit life {i + 1}", normalIntegrityIcon,
                    new Vector2(x, 127f), new Vector2(x + heartSize, 127f + heartSize));
            }

            CreateIcon(panel, "Energy crystal", crystal, new Vector2(10f, 76f), new Vector2(50f, 116f));
            CreateBlock(panel, "Energy bar track", new Vector2(EnergyBarMinX, 92f),
                new Vector2(EnergyBarMaxX, 100f), new Color(0.13f, 0.18f, 0.28f, 0.78f));

            Image fill = CreateBlock(panel, "Energy bar fill", new Vector2(EnergyBarMinX, 92f),
                new Vector2(EnergyBarMaxX, 100f), EnergyColor);
            energyFill = fill.rectTransform;

            // Crimson cracked-capacity overlay on right 34% of bar when a Corrupted Data Leak is active
            float crackedStartX = Mathf.Lerp(EnergyBarMinX, EnergyBarMaxX, ProfileSaveSystem.CrackedBufferMax / ProfileSaveSystem.NormalBufferMax);
            Image crackedImg = CreateBlock(panel, "Energy bar cracked zone", new Vector2(crackedStartX, 91f),
                new Vector2(EnergyBarMaxX, 101f), CrackedZoneColor);
            energyCrackedOverlay = crackedImg.gameObject;
            energyCrackedOverlay.SetActive(false);

            // Cyber Data Bytes Counter right below Energy Bar
            Sprite packetSprite = dataIcon != null ? dataIcon : crystal;
            CreateIcon(panel, "Data packet icon", packetSprite, new Vector2(10f, 28f), new Vector2(46f, 64f));

            GameObject counterGo = new GameObject("DataBytesCounter", typeof(RectTransform), typeof(TextMeshProUGUI));
            counterGo.transform.SetParent(panel, false);
            RectTransform cRect = counterGo.GetComponent<RectTransform>();
            cRect.anchorMin = Vector2.zero;
            cRect.anchorMax = Vector2.zero;
            cRect.pivot = Vector2.zero;
            cRect.offsetMin = new Vector2(56f, 30f);
            cRect.offsetMax = new Vector2(280f, 64f);

            dataCounterText = counterGo.GetComponent<TextMeshProUGUI>();
            TMP_FontAsset font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            if (font != null) dataCounterText.font = font;
            dataCounterText.fontSize = 26f;
            dataCounterText.fontStyle = FontStyles.Bold;
            dataCounterText.color = new Color(0.55f, 0.94f, 1f, 1f);
            dataCounterText.alignment = TextAlignmentOptions.MidlineLeft;
            dataCounterText.raycastTarget = false;
            dataCounterText.text = "0";

            ApplySafeArea(true);
        }

        private static Sprite LoadIcon(string path)
        {
            Sprite sprite = Resources.Load<Sprite>(path);
            if (sprite == null)
                Debug.LogError($"HUD icon not found at Resources/{path}.");
            return sprite;
        }

        private void RefreshIntegrity(int current, int maximum)
        {
            maximum = Mathf.Clamp(maximum, 1, MaxHeartSlots);
            current = Mathf.Clamp(current, 0, maximum);
            if (integrityIcons == null) return;
            for (int i = 0; i < integrityIcons.Length; i++)
            {
                bool activeSlot = i < maximum;
                integrityIcons[i].gameObject.SetActive(activeSlot);
                if (!activeSlot) continue;

                bool filled = i < current;
                integrityIcons[i].sprite = filled && current <= CriticalIntegrityThreshold
                    ? criticalIntegrityIcon
                    : normalIntegrityIcon;
                integrityIcons[i].color = filled ? Color.white : EmptyIntegrity;
            }
        }

        private void RefreshEnergy(float current, float maximum)
        {
            float fullScale = Mathf.Max(1f, ProfileSaveSystem.NormalBufferMax);
            current = Mathf.Clamp(current, 0f, Mathf.Max(1f, maximum));
            if (energyFill != null)
                energyFill.offsetMax = new Vector2(Mathf.Lerp(EnergyBarMinX, EnergyBarMaxX, current / fullScale), 100f);
            RefreshCrackedBufferVisual();
        }

        private void RefreshDataCounter(int dataBytes)
        {
            if (dataCounterText != null)
                dataCounterText.text = dataBytes.ToString("N0");
        }

        private void RefreshCrackedBufferVisual()
        {
            if (energyCrackedOverlay != null)
                energyCrackedOverlay.SetActive(ProfileSaveSystem.HasActiveDataLeak());
        }

        private void LateUpdate() => ApplySafeArea(false);

        private void ApplySafeArea(bool force)
        {
            if (panel == null) return;
            Rect safe = Screen.safeArea;
            if (!force && safe == lastSafeArea) return;
            lastSafeArea = safe;
            panel.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMax / Screen.height);
            panel.anchorMax = panel.anchorMin;
            panel.anchoredPosition = new Vector2(16f, -16f);
        }

        private static RectTransform CreateRect(Transform parent, string name, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.zero;
            rect.sizeDelta = size;
            return rect;
        }

        private static Image CreateBlock(Transform parent, string name, Vector2 min, Vector2 max, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            Image image = go.GetComponent<Image>();
            RectTransform rect = image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.zero;
            rect.offsetMin = min;
            rect.offsetMax = max;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Image CreateIcon(Transform parent, string name, Sprite sprite, Vector2 min, Vector2 max)
        {
            Image icon = CreateBlock(parent, name, min, max, Color.white);
            icon.sprite = sprite;
            icon.preserveAspect = true;
            return icon;
        }

        private void OnDestroy()
        {
            if (health != null)
            {
                health.OnHealthChanged -= RefreshIntegrity;
                health.OnBufferChanged -= RefreshEnergy;
            }
            ProfileSaveSystem.DataBytesChanged -= RefreshDataCounter;
            ProfileSaveSystem.ProgressionChanged -= RefreshCrackedBufferVisual;

            if (canvasObject != null)
                Destroy(canvasObject);
        }
    }
}
