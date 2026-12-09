using EntityStates;
using RoR2;
using ShadowTheHedgehog.Modules;
using ShadowTheHedgehog.SkillStates;
using RoR2.UI;
using UnityEngine;
using UnityEngine.UI;

namespace ShadowTheHedgehog.Components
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
        public static bool showGaugeBar = false; // the X skill icon (LimiterSkillIcon) shows the gauge now; true = also show this bar

        public HUD hud;

        private GameObject root;
        private RectTransform fillRect;
        private Image fillImage;
        private RectTransform thresholdMark;
        private HGTextMeshProUGUI label;

        // Chaos Power status: what releasing M3 gives right now, and how long Chaos Mode / the time slow have left
        public static Color timeSlowTint = new Color(0.3f, 1f, 0.4f, 0.14f);     // Chaos Control: Shadow's green
        public static float timeSlowFadeInTime = 2f;                             // the green creeps in as time slows down
        public static Color chaosBlastTint = new Color(1f, 0.1f, 0.05f, 0.15f);  // Chaos Blast: light red screen
        private Color tintColor = new Color(0.25f, 0.45f, 1f, 0f);
        private HGTextMeshProUGUI statusLabel;
        private Image timeSlowOverlay;
        private CharacterBody trackedBody;
        private EntityStateMachine bodyMachine;
        private float chaosModeEnd = -1f;
        private float chaosControlEnd = -1f;
        private bool hadChaosMode;
        private bool hadChaosControl;
        private EntityState lastReleaseState;

        public static void Hook()
        {
            On.RoR2.UI.HUD.Awake += (orig, self) =>
            {
                orig(self);
                if (self.mainContainer && !self.GetComponent<LimiterGaugeHUD>())
                {
                    self.gameObject.AddComponent<LimiterGaugeHUD>().hud = self;
                    self.gameObject.AddComponent<LimiterSkillIcon>().hud = self;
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

            // Status text above the limiter label
            GameObject status = new GameObject("ChaosStatus", typeof(RectTransform));
            RectTransform statusRect = (RectTransform)status.transform;
            statusRect.SetParent(rootRect, false);
            statusRect.anchorMin = new Vector2(0f, 1f);
            statusRect.anchorMax = new Vector2(1f, 1f);
            statusRect.pivot = new Vector2(0.5f, 0f);
            statusRect.sizeDelta = new Vector2(200f, 28f);
            statusRect.anchoredPosition = new Vector2(0f, 26f);
            this.statusLabel = status.AddComponent<HGTextMeshProUGUI>();
            this.statusLabel.fontSize = 20f;
            this.statusLabel.alignment = TMPro.TextAlignmentOptions.Center;
            this.statusLabel.raycastTarget = false;

            // Blue screen tint while time is slowed
            GameObject tint = new GameObject("ChaosControlTint", typeof(RectTransform));
            RectTransform tintRect = (RectTransform)tint.transform;
            tintRect.SetParent(this.hud.mainContainer.transform, false);
            tintRect.SetAsFirstSibling(); // behind the rest of the HUD
            tintRect.anchorMin = Vector2.zero;
            tintRect.anchorMax = Vector2.one;
            tintRect.offsetMin = tintRect.offsetMax = Vector2.zero;
            this.timeSlowOverlay = tint.AddComponent<Image>();
            this.timeSlowOverlay.color = timeSlowTint;
            this.timeSlowOverlay.raycastTarget = false;
            tint.SetActive(false);

            if (!showGaugeBar)
            {
                // Keep only the Chaos Power status text
                background.enabled = false;
                fill.SetActive(false);
                mark.SetActive(false);
                text.SetActive(false);
            }

            this.root.SetActive(false);
        }

        private void UpdateChaosStatus(CharacterBody body)
        {
            if (body != this.trackedBody)
            {
                this.trackedBody = body;
                this.bodyMachine = body ? EntityStateMachine.FindByCustomName(body.gameObject, "Body") : null;
                this.hadChaosMode = this.hadChaosControl = false;
                this.lastReleaseState = null;
            }

            float now = Time.time;
            EntityState state = this.bodyMachine ? this.bodyMachine.state : null;

            // A fresh activation restarts the countdown (also when it refreshes an active one)
            if (state is ChaosPowerRelease release && state != this.lastReleaseState)
            {
                this.lastReleaseState = state;
                if (release.power == 0) this.chaosModeEnd = now + ChaosPower.chaosModeDuration;
                if (release.power == 1) this.chaosControlEnd = now + ChaosPower.chaosControlDuration;
            }

            bool chaosMode = body.HasBuff(Buffs.chaosModeBuff);
            bool chaosControl = body.HasBuff(Buffs.chaosControlBuff);
            if (chaosMode && !this.hadChaosMode && this.chaosModeEnd < now) this.chaosModeEnd = now + ChaosPower.chaosModeDuration;
            if (chaosControl && !this.hadChaosControl && this.chaosControlEnd < now) this.chaosControlEnd = now + ChaosPower.chaosControlDuration;
            this.hadChaosMode = chaosMode;
            this.hadChaosControl = chaosControl;

            // Screen tint: light blue while time is stopped (Chaos Control), light red during Chaos Blast.
            // Fades in and out smoothly.
            bool blasting = state is ChaosBlastDetonate;
            Color slowTint = Modules.SuperShadow.IsSuper(body) ? Modules.SuperShadow.goldTint : timeSlowTint; // Super: golden time stop
            Color target = blasting ? chaosBlastTint : (chaosControl ? slowTint : new Color(slowTint.r, slowTint.g, slowTint.b, 0f));
            if (chaosControl && !blasting)
            {
                float left = Mathf.Clamp01(this.chaosControlEnd - now);
                target.a *= Mathf.Max(left, 0.3f); // fade out in the last second
            }
            float pulse = 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 3f);
            this.tintColor.r = Mathf.MoveTowards(this.tintColor.r, target.r, Time.unscaledDeltaTime * 4f);
            this.tintColor.g = Mathf.MoveTowards(this.tintColor.g, target.g, Time.unscaledDeltaTime * 4f);
            this.tintColor.b = Mathf.MoveTowards(this.tintColor.b, target.b, Time.unscaledDeltaTime * 4f);
            float alphaSpeed = chaosControl && !blasting && target.a > this.tintColor.a ? timeSlowTint.a / timeSlowFadeInTime : 0.5f;
            this.tintColor.a = Mathf.MoveTowards(this.tintColor.a, target.a, Time.unscaledDeltaTime * alphaSpeed);
            if (this.timeSlowOverlay)
            {
                bool show = this.tintColor.a > 0.002f;
                if (show != this.timeSlowOverlay.gameObject.activeSelf) this.timeSlowOverlay.gameObject.SetActive(show);
                Color shown = this.tintColor;
                shown.a *= pulse;
                this.timeSlowOverlay.color = shown;
            }

            // Only the hint while holding M3 (what you get if you let go now); active powers show as screen tints
            string text = "";
            if (state is ChaosPower charging)
            {
                float t = charging.HoldTime;
                if (t < charging.ControlHoldTime)
                {
                    text = Modules.SuperShadow.IsSuper(body) ? "<color=#FF8C5A>HOLD: CHAOS CONTROL</color>" : "<color=#E8323C>RELEASE: DOOM MODE</color>";
                }
                else
                {
                    text = t < charging.BlastHoldTime ? "<color=#5AFF7A>RELEASE: CHAOS CONTROL</color>" : "<color=#FF5A3A>RELEASE: CHAOS BLAST</color>";
                }
            }
            this.statusLabel.text = text;
        }

        private void Update()
        {
            if (!this.root) return;
            ShadowPowerController shadow = this.hud && this.hud.targetBodyObject
                ? this.hud.targetBodyObject.GetComponent<ShadowPowerController>() : null;
            if (!shadow)
            {
                if (this.root.activeSelf) this.root.SetActive(false);
                if (this.timeSlowOverlay && this.timeSlowOverlay.gameObject.activeSelf) this.timeSlowOverlay.gameObject.SetActive(false);
                return;
            }
            if (!this.root.activeSelf) this.root.SetActive(true);
            UpdateChaosStatus(shadow.GetComponent<CharacterBody>());

            int gauge = shadow.Gauge;
            float fraction = gauge / (float)ShadowPowerController.maxGauge;
            this.fillRect.anchorMax = new Vector2(fraction, 1f);

            if (shadow.LimitersOff)
            {
                // Pulse while active
                float pulse = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 10f);
                this.fillImage.color = activeColor * pulse + new Color(0f, 0f, 0f, 1f - pulse);
                this.label.text = $"<color=#FFCC26>ULTIMATE LIFE FORM</color>  {gauge}%   <size=12>[{Modules.Config.LimiterReleaseKey().Value}] turn back</size>";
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
            if (this.timeSlowOverlay) Destroy(this.timeSlowOverlay.gameObject);
        }
    }
}
