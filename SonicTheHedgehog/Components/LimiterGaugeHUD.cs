using RoR2;
using RoR2.UI;
using UnityEngine;
using UnityEngine.UI;

namespace SonicTheHedgehog.Components
{
    // On-screen Limiter gauge bar (bottom centre), only shown when you play Shadow.
    // Grey below the activation threshold, gold when X is ready, red-orange while limiters are off.
    public class LimiterGaugeHUD : MonoBehaviour
    {
        // ---- Look and position: tweak freely ----
        public static Vector2 size = new Vector2(300f, 14f);
        public static Vector2 position = new Vector2(0f, 150f); // from bottom centre of the screen
        public static Color backgroundColor = new Color(0f, 0f, 0f, 0.6f);
        public static Color notReadyColor = new Color(0.55f, 0.55f, 0.55f, 1f);
        public static Color readyColor = new Color(1f, 0.8f, 0.15f, 1f);
        public static Color activeColor = new Color(1f, 0.35f, 0.1f, 1f);

        public HUD hud;

        private GameObject root;
        private RectTransform fillRect;
        private Image fillImage;
        private RectTransform thresholdMark;
        private HGTextMeshProUGUI label;

        public static void Hook()
        {
            On.RoR2.UI.HUD.Awake += (orig, self) =>
            {
                orig(self);
                if (self.mainContainer && !self.GetComponent<LimiterGaugeHUD>())
                {
                    self.gameObject.AddComponent<LimiterGaugeHUD>().hud = self;
                }
            };
        }

        private void Start()
        {
            this.root = new GameObject("ShadowLimiterGauge", typeof(RectTransform));
            RectTransform rootRect = (RectTransform)this.root.transform;
            rootRect.SetParent(this.hud.mainContainer.transform, false);
            rootRect.anchorMin = rootRect.anchorMax = new Vector2(0.5f, 0f);
            rootRect.pivot = new Vector2(0.5f, 0f);
            rootRect.sizeDelta = size;
            rootRect.anchoredPosition = position;

            Image background = this.root.AddComponent<Image>();
            background.color = backgroundColor;
            background.raycastTarget = false;

            GameObject fill = new GameObject("Fill", typeof(RectTransform));
            this.fillRect = (RectTransform)fill.transform;
            this.fillRect.SetParent(rootRect, false);
            this.fillRect.anchorMin = Vector2.zero;
            this.fillRect.anchorMax = new Vector2(0f, 1f);
            this.fillRect.offsetMin = new Vector2(2f, 2f);
            this.fillRect.offsetMax = new Vector2(-2f, -2f);
            this.fillImage = fill.AddComponent<Image>();
            this.fillImage.raycastTarget = false;

            // Small tick showing where X becomes usable
            GameObject mark = new GameObject("Threshold", typeof(RectTransform));
            this.thresholdMark = (RectTransform)mark.transform;
            this.thresholdMark.SetParent(rootRect, false);
            float t = ShadowPowerController.minGaugeToActivate / (float)ShadowPowerController.maxGauge;
            this.thresholdMark.anchorMin = new Vector2(t, 0f);
            this.thresholdMark.anchorMax = new Vector2(t, 1f);
            this.thresholdMark.sizeDelta = new Vector2(2f, 0f);
            Image markImage = mark.AddComponent<Image>();
            markImage.color = new Color(1f, 1f, 1f, 0.7f);
            markImage.raycastTarget = false;

            GameObject text = new GameObject("Label", typeof(RectTransform));
            RectTransform textRect = (RectTransform)text.transform;
            textRect.SetParent(rootRect, false);
            textRect.anchorMin = new Vector2(0f, 1f);
            textRect.anchorMax = new Vector2(1f, 1f);
            textRect.pivot = new Vector2(0.5f, 0f);
            textRect.sizeDelta = new Vector2(0f, 22f);
            textRect.anchoredPosition = new Vector2(0f, 2f);
            this.label = text.AddComponent<HGTextMeshProUGUI>();
            this.label.fontSize = 16f;
            this.label.alignment = TMPro.TextAlignmentOptions.Center;
            this.label.raycastTarget = false;

            this.root.SetActive(false);
        }

        private void Update()
        {
            if (!this.root) return;
            ShadowPowerController shadow = this.hud && this.hud.targetBodyObject
                ? this.hud.targetBodyObject.GetComponent<ShadowPowerController>() : null;
            if (!shadow)
            {
                if (this.root.activeSelf) this.root.SetActive(false);
                return;
            }
            if (!this.root.activeSelf) this.root.SetActive(true);

            int gauge = shadow.Gauge;
            float fraction = gauge / (float)ShadowPowerController.maxGauge;
            this.fillRect.anchorMax = new Vector2(fraction, 1f);

            if (shadow.LimitersOff)
            {
                // Pulse while active
                float pulse = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 10f);
                this.fillImage.color = activeColor * pulse + new Color(0f, 0f, 0f, 1f - pulse);
                this.label.text = $"<color=#FF6A1A>LIMITERS OFF</color>  {gauge}%   <size=12>[{Modules.Config.LimiterReleaseKey().Value}] turn back</size>";
            }
            else if (gauge >= ShadowPowerController.minGaugeToActivate)
            {
                this.fillImage.color = readyColor;
                this.label.text = $"<color=#FFCC26>LIMITER</color>  {gauge}%   <size=12>[{Modules.Config.LimiterReleaseKey().Value}] release</size>";
            }
            else
            {
                this.fillImage.color = notReadyColor;
                this.label.text = $"LIMITER  {gauge}%";
            }
        }

        private void OnDestroy()
        {
            if (this.root) Destroy(this.root);
        }
    }
}
