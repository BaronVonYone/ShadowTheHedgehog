using RoR2;
using RoR2.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShadowTheHedgehog.Components
{
    // Limiter Release as a 5th skill icon on the skill bar, sitting above the special (M3) icon,
    // so it looks and reads like a normal skill:
    //   - the gauge fills the icon like a cooldown sweep, with the % in the middle
    //   - grey until it can be used, bright + flash + "ready" sound once it reaches the threshold
    //   - red glow while limiters are off
    //   - key label (X by default) in the corner, tooltip on hover
    // It's a copy of the game's own special skill icon with its skill logic removed; we drive it ourselves.
    public class LimiterSkillIcon : MonoBehaviour
    {
        // ---- Look: tweak freely ----
        public static string iconName = "icoUltimateLifeForm";        // inhibitor rings icon (ShadowAssets/Icons)
        public static Color unusableColor = new Color(0.45f, 0.45f, 0.45f);
        public static Color glowColor = new Color(1f, 0.25f, 0.1f);    // limiters-off glow
        public static Color cooldownColor = new Color(1f, 0.05f, 0.05f); // red pulsing border while recharging
        private bool wasOnCooldown;
        private float cooldownEnd;
        public static Color fullGlowColor = new Color(1f, 0.8f, 0.15f); // pulsing glow when the gauge is full
        public static float gapAboveBar = 0.75f;                       // space above the skill bar, in icon heights
        public static string title = "Ultimate Life Form [X]";
        public static string description =
            $"From <style=cIsDamage>{ShadowPowerController.minGaugeToActivate}%</style> of the gauge: take off your inhibitor rings. " +
            "<color=#E8323C>Stronger Doom Mode buffs, Doom Powers and an endless boost meter.</color> " +
            "Kills refill the gauge and it lasts longer as you level. Press X again to turn back and release what's left as a shockwave.";

        public HUD hud;

        private bool built;
        private RectTransform root;
        private Transform skillPanel;
        private SkillIcon source;
        private Image picture;
        private RawImage sweep;
        private TextMeshProUGUI percentText;
        private TextMeshProUGUI keyText;
        private GameObject readyPanel;
        private GameObject flashPanel;
        private TooltipProvider tooltip;
        private Image glow;
        private Sprite sprite;

        private GameObject lastTarget;
        private ShadowPowerController shadow;
        private bool wasUsable;
        private bool primed;
        private readonly Vector3[] corners = new Vector3[4];

        private void Update()
        {
            GameObject target = this.hud ? this.hud.targetBodyObject : null;
            if (target != this.lastTarget)
            {
                this.lastTarget = target;
                this.shadow = target ? target.GetComponent<ShadowPowerController>() : null;
                this.primed = false;
            }

            if (!this.shadow)
            {
                if (this.root) this.root.gameObject.SetActive(false);
                return;
            }
            if (!this.built && !Build()) return;
            this.root.gameObject.SetActive(true);
            if (!Place()) return;

            int gauge = this.shadow.Gauge;
            float fill = Mathf.Clamp01(gauge / (float)ShadowPowerController.maxGauge);
            bool active = this.shadow.LimitersOff;
            // Recharging after the Ultimate Life Form ended: red pulsing border + seconds left
            bool onCooldown = !active && this.shadow.GetComponent<CharacterBody>() && this.shadow.GetComponent<CharacterBody>().HasBuff(Modules.Buffs.limiterCooldownDebuff);
            if (onCooldown && !this.wasOnCooldown) this.cooldownEnd = Time.time + ShadowPowerController.ultimateCooldown;
            this.wasOnCooldown = onCooldown;
            float cooldownLeft = 0f;
            if (onCooldown)
            {
                cooldownLeft = UnityEngine.Networking.NetworkServer.active ? this.shadow.UltimateCooldown : Mathf.Max(0f, this.cooldownEnd - Time.time);
                if (cooldownLeft <= 0f) cooldownLeft = 0.1f;
            }
            bool usable = !active && !onCooldown && gauge >= ShadowPowerController.minGaugeToActivate;
            bool full = gauge >= ShadowPowerController.maxGauge;

            // Flash + sound the moment it becomes usable
            if (!this.primed)
            {
                this.primed = true;
                this.wasUsable = usable;
            }
            if (usable && !this.wasUsable)
            {
                if (this.flashPanel) this.flashPanel.SetActive(true);
                Util.PlaySound("Play_shadow_ring_uninhibited_ready", RoR2Application.instance.gameObject);
            }
            this.wasUsable = usable;

            if (this.keyText) this.keyText.text = Modules.Config.LimiterReleaseKey().Value.ToString();

            this.picture.enabled = true;
            if (this.sprite) this.picture.sprite = this.sprite;
            this.picture.color = (active || usable) ? Color.white : unusableColor;

            if (this.readyPanel) this.readyPanel.SetActive(usable);
            if (this.sweep)
            {
                // Dark "cooldown" cover that shrinks as the gauge fills
                this.sweep.enabled = fill < 1f;
                this.sweep.color = new Color(1f, 1f, 1f, fill);
            }
            if (this.percentText)
            {
                this.percentText.text = onCooldown ? $"<color=#FF4040>{Mathf.CeilToInt(cooldownLeft)}s</color>"
                    : (full && !active) ? "" : gauge.ToString();
            }

            if (this.glow)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f);
                Color c = onCooldown ? cooldownColor : active ? glowColor : fullGlowColor;
                c.a = onCooldown ? Mathf.Lerp(0.35f, 0.8f, pulse) : active ? Mathf.Lerp(0.45f, 0.75f, pulse) : (full ? Mathf.Lerp(0.3f, 0.85f, pulse) : 0f);
                this.glow.color = c;
                this.glow.enabled = c.a > 0f;
            }
        }

        private bool Build()
        {
            SkillIcon[] icons = this.hud ? this.hud.skillIcons : null;
            if (icons == null || icons.Length < 4 || !icons[0] || !icons[3]) return false;
            this.skillPanel = CommonParent(icons);
            if (!this.skillPanel) return false;

            // Copy the special icon, then strip out its skill logic
            this.source = icons[3];
            GameObject copy = Instantiate(this.source.gameObject, this.source.transform.parent, false);
            copy.name = "ShadowLimiterSkillIcon";
            LayoutElement layout = copy.GetComponent<LayoutElement>();
            if (!layout) layout = copy.AddComponent<LayoutElement>();
            layout.ignoreLayout = true; // don't push the other icons around

            SkillIcon icon = copy.GetComponent<SkillIcon>();
            if (!icon)
            {
                Destroy(copy);
                return false;
            }
            this.root = (RectTransform)copy.transform;
            this.picture = icon.iconImage;
            this.sweep = icon.cooldownRemapPanel;
            this.percentText = icon.cooldownText;
            this.readyPanel = icon.isReadyPanelObject;
            this.flashPanel = icon.flashPanelObject;
            this.tooltip = icon.tooltipProvider ? icon.tooltipProvider : copy.GetComponentInChildren<TooltipProvider>(true);
            if (icon.stockText) icon.stockText.gameObject.SetActive(false);
            icon.targetSkill = null;
            Destroy(icon);

            // The key label: take over the text that showed the special's key binding
            foreach (InputBindingDisplayController binding in copy.GetComponentsInChildren<InputBindingDisplayController>(true))
            {
                if (!this.keyText) this.keyText = binding.GetComponent<TextMeshProUGUI>();
                Destroy(binding);
            }
            if (!this.picture) return false;

            if (this.tooltip)
            {
                this.tooltip.overrideTitleText = title;
                this.tooltip.overrideBodyText = description;
                this.tooltip.titleColor = new Color(0.91f, 0.2f, 0.235f); // red, like the Doom text
            }

            this.sprite = Modules.ShadowModel.IconOr(iconName, "texSuperMeleeIcon");
            this.glow = MakeGlow(this.picture);
            this.built = true;
            return true;
        }

        // A plain colored square slightly bigger than the picture, drawn behind it
        private static Image MakeGlow(Image picture)
        {
            RectTransform pictureRect = picture.rectTransform;
            GameObject go = new GameObject("LimiterGlow", typeof(RectTransform));
            RectTransform rect = (RectTransform)go.transform;
            rect.SetParent(pictureRect.parent, false);
            go.AddComponent<LayoutElement>().ignoreLayout = true;
            rect.SetSiblingIndex(pictureRect.GetSiblingIndex());
            rect.anchorMin = pictureRect.anchorMin;
            rect.anchorMax = pictureRect.anchorMax;
            rect.pivot = pictureRect.pivot;
            rect.anchoredPosition = pictureRect.anchoredPosition;
            float margin = pictureRect.rect.height * 0.12f;
            rect.sizeDelta = pictureRect.sizeDelta + new Vector2(margin, margin) * 2f;
            rect.localRotation = pictureRect.localRotation;
            rect.localScale = pictureRect.localScale;
            Image image = go.AddComponent<Image>();
            image.raycastTarget = false;
            image.enabled = false;
            return image;
        }

        // The closest parent that contains all four skill icons
        private static Transform CommonParent(SkillIcon[] icons)
        {
            Transform candidate = icons[0].transform.parent;
            while (candidate)
            {
                bool containsAll = true;
                foreach (SkillIcon icon in icons)
                {
                    if (icon && !icon.transform.IsChildOf(candidate))
                    {
                        containsAll = false;
                        break;
                    }
                }
                if (containsAll) return candidate;
                candidate = candidate.parent;
            }
            return null;
        }

        // Puts the icon straight above the special icon, a bit over the top of the skill bar.
        // Done every frame, so it follows HUD scaling and mods that move the skill bar.
        private bool Place()
        {
            float barTop = float.MinValue;
            float iconHeight = 0f;
            foreach (SkillIcon icon in this.hud.skillIcons)
            {
                if (!icon || !icon.gameObject.activeInHierarchy) continue;
                Bounds(icon, out Vector3 bottomLeft, out Vector3 topRight);
                barTop = Mathf.Max(barTop, topRight.y);
                iconHeight = Mathf.Max(iconHeight, topRight.y - bottomLeft.y);
            }
            if (iconHeight <= 0f) return false;

            float wantedBottom = barTop + iconHeight * gapAboveBar;
            Transform sourceTransform = this.source.transform;
            Transform parent = sourceTransform.parent;
            Bounds(this.source, out Vector3 sourceBottomLeft, out _);
            Vector3 from = parent.InverseTransformPoint(this.skillPanel.TransformPoint(sourceBottomLeft));
            Vector3 to = parent.InverseTransformPoint(this.skillPanel.TransformPoint(new Vector3(sourceBottomLeft.x, wantedBottom, sourceBottomLeft.z)));
            this.root.localRotation = sourceTransform.localRotation;
            this.root.localScale = sourceTransform.localScale;
            this.root.localPosition = sourceTransform.localPosition + (to - from);
            return true;
        }

        private void Bounds(SkillIcon icon, out Vector3 bottomLeft, out Vector3 topRight)
        {
            RectTransform rect = icon.iconImage ? icon.iconImage.rectTransform : (RectTransform)icon.transform;
            rect.GetWorldCorners(this.corners);
            bottomLeft = this.skillPanel.InverseTransformPoint(this.corners[0]);
            topRight = this.skillPanel.InverseTransformPoint(this.corners[2]);
        }

        private void OnDestroy()
        {
            if (this.root) Destroy(this.root.gameObject);
        }
    }
}
