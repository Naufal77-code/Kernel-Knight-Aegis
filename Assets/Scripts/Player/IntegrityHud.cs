using UnityEngine;
using UnityEngine.UI;

namespace KernelKnight.Player
{
    public sealed class IntegrityHud : MonoBehaviour
    {
        private static readonly Color EmptyIntegrity = new Color(0.3f, 0.38f, 0.52f, 0.42f);
        private static readonly Color EnergyColor = new Color(0.12f, 0.72f, 1f, 1f);

        private const float PanelWidth = 370f;
        private const float PanelHeight = 160f;
        private const float EnergyBarMinX = 62f;
        private const float EnergyBarMaxX = 290f;
        private const int CriticalIntegrityThreshold = 2;

        private PlayerHealthController health;
        private GameObject canvasObject;
        private RectTransform panel;
        private RectTransform energyFill;
        private Image[] integrityIcons;
        private Sprite normalIntegrityIcon;
        private Sprite criticalIntegrityIcon;
        private Rect lastSafeArea;

        public void Initialize(PlayerHealthController owner)
        {
            health = owner;
            Build();
            RefreshIntegrity(health.CurrentIntegrity, health.MaxIntegrity);
            RefreshEnergy(health.CurrentBuffer, health.MaxBuffer);
            health.OnHealthChanged += RefreshIntegrity;
            health.OnBufferChanged += RefreshEnergy;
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
            normalIntegrityIcon = LoadIcon("UI/Icon_Ornate_Crystal_Heart");
            criticalIntegrityIcon = LoadIcon("UI/Icon_Crimson_Heart");

            integrityIcons = new Image[5];
            const float heartSize = 62f;
            const float heartSpacing = 68f;
            for (int i = 0; i < integrityIcons.Length; i++)
            {
                float x = i * heartSpacing;
                integrityIcons[i] = CreateIcon(panel, $"Bit life {i + 1}", normalIntegrityIcon,
                    new Vector2(x, 91f), new Vector2(x + heartSize, 91f + heartSize));
            }

            CreateIcon(panel, "Energy crystal", crystal, new Vector2(10f, 40f), new Vector2(50f, 80f));
            CreateBlock(panel, "Energy bar track", new Vector2(EnergyBarMinX, 56f),
                new Vector2(EnergyBarMaxX, 64f), new Color(0.13f, 0.18f, 0.28f, 0.78f));
            Image fill = CreateBlock(panel, "Energy bar fill", new Vector2(EnergyBarMinX, 56f),
                new Vector2(EnergyBarMaxX, 64f), EnergyColor);
            energyFill = fill.rectTransform;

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
            maximum = Mathf.Max(1, maximum);
            current = Mathf.Clamp(current, 0, maximum);
            if (integrityIcons == null) return;
            for (int i = 0; i < integrityIcons.Length; i++)
            {
                bool filled = i < current;
                integrityIcons[i].sprite = filled && current <= CriticalIntegrityThreshold
                    ? criticalIntegrityIcon
                    : normalIntegrityIcon;
                integrityIcons[i].color = filled ? Color.white : EmptyIntegrity;
            }
        }

        private void RefreshEnergy(float current, float maximum)
        {
            maximum = Mathf.Max(1f, maximum);
            current = Mathf.Clamp(current, 0f, maximum);
            if (energyFill != null)
                energyFill.offsetMax = new Vector2(Mathf.Lerp(EnergyBarMinX, EnergyBarMaxX, current / maximum), 64f);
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
            if (canvasObject != null)
                Destroy(canvasObject);
        }
    }
}
