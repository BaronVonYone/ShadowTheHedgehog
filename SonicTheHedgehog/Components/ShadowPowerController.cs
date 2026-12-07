using EntityStates;
using RoR2;
using SonicTheHedgehog.Modules;
using SonicTheHedgehog.SkillStates;
using UnityEngine;
using UnityEngine.Networking;

namespace SonicTheHedgehog.Components
{
    // Limiter gauge + Limiter Release on its own key (default X, set in the config / Risk of Options).
    // The gauge (0-100) fills from damage you deal and is shown as the number on the gauge buff icon.
    // X from 25% gauge: limiters off (gauge drains). X again: turn back with a shockwave from what's left.
    // Letting the gauge run out leaves you exhausted for a few seconds.
    public class ShadowPowerController : MonoBehaviour
    {
        // ---- Values you can tune ----
        public static float gaugePerDamageCoefficient = 1f; // +1 gauge per 100% damage dealt
        public static int minGaugeToActivate = 25;
        public static float gaugeDrainPerSecond = 5f;
        public static float exhaustedDuration = 6f;
        public const int maxGauge = 100;

        private CharacterBody body;
        private PowerBoostLogic boostLogic;
        private EntityStateMachine bodyStateMachine;
        private float gaugeRemainder; // fractions of a gauge point, server only

        // Visuals while limiters are off (runs for every player, so everyone sees it)
        private EffectManagerHelper auraHelper;
        private GameObject aura;
        private TemporaryOverlayInstance overlay;

        public int Gauge => this.body ? this.body.GetBuffCount(Buffs.limiterGaugeBuff) : 0;
        public bool LimitersOff => this.body && this.body.HasBuff(Buffs.limiterBuff);

        private void Awake()
        {
            this.body = GetComponent<CharacterBody>();
            this.boostLogic = GetComponent<PowerBoostLogic>();
        }

        private void Start()
        {
            this.bodyStateMachine = EntityStateMachine.FindByCustomName(gameObject, "Body");
            AttachShadowAnimator();
        }

        private void Update()
        {
            UpdateVisuals();
            if (Modules.ShadowModel.mesh && this.body && this.body.modelLocator) Modules.ShadowModel.Enforce(this.body.modelLocator.modelTransform); // keep Shadow's mesh if anything puts Sonic's back
            if (!this.body || !this.body.hasEffectiveAuthority || !this.bodyStateMachine) return;
            if (!Config.LimiterReleaseKey().Value.IsDown()) return;

            // Don't trigger while typing in chat or in menus
            LocalUser localUser = LocalUserManager.GetFirstLocalUser();
            if (localUser != null && localUser.isUIFocused) return;
            if (!this.body.healthComponent || !this.body.healthComponent.alive) return;

            if (LimitersOff)
            {
                this.bodyStateMachine.SetInterruptState(new LimiterEnd(), InterruptPriority.PrioritySkill);
            }
            else if (Gauge >= minGaugeToActivate)
            {
                this.bodyStateMachine.SetInterruptState(new LimiterRelease(), InterruptPriority.PrioritySkill);
            }
        }

        // Shadow's own animations (Components/ShadowAnimator.cs) go on the model's Animator
        private void AttachShadowAnimator()
        {
            Transform model = this.body && this.body.modelLocator ? this.body.modelLocator.modelTransform : null;
            Animator animator = model ? model.GetComponentInChildren<Animator>(true) : null;
            if (animator && !animator.GetComponent<ShadowAnimator>()) animator.gameObject.AddComponent<ShadowAnimator>();
            // Glowing jet-shoe trails while sprinting (Components/ShadowJetTrails.cs)
            if (model && !model.GetComponentInChildren<ShadowJetTrails>(true)) model.gameObject.AddComponent<ShadowJetTrails>();
        }

        private void FixedUpdate()
        {
            if (!NetworkServer.active || !this.body) return;

            bool active = LimitersOff;
            if (this.boostLogic)
            {
                this.boostLogic.alwaysMaxBoost = active; // infinite boost while limiters are off
            }

            if (active)
            {
                this.gaugeRemainder -= gaugeDrainPerSecond * Time.fixedDeltaTime;
                if (this.gaugeRemainder <= -1f)
                {
                    int drain = Mathf.FloorToInt(-this.gaugeRemainder);
                    this.gaugeRemainder += drain;
                    int newGauge = Mathf.Max(0, Gauge - drain);
                    SetGauge(newGauge);
                    if (newGauge <= 0)
                    {
                        // Burned out
                        this.body.RemoveBuff(Buffs.limiterBuff);
                        this.body.AddTimedBuff(Buffs.limiterExhaustedDebuff, exhaustedDuration);
                        this.gaugeRemainder = 0f;
                    }
                }
            }
        }

        // 0 = nothing, 1 = Chaos Mode, 2 = limiters off (limiters off wins if both are active)
        private int visualMode;
        public static string chaosModeOverlayMaterial = "Materials/matMercEnergized"; // fallback only; Chaos Mode uses the red glow from ChaosBlastEffects.chaosModeOverlay

        public bool ChaosModeOn => this.body && this.body.HasBuff(Buffs.chaosModeBuff);

        private void UpdateVisuals()
        {
            int wanted = LimitersOff ? 2 : (ChaosModeOn ? 1 : 0);
            if (wanted == this.visualMode) return;
            HideGlow();
            this.visualMode = wanted;
            if (wanted == 2) ShowGlow();
            else if (wanted == 1)
            {
                if (Modules.ChaosBlastEffects.chaosModeOverlay) AddOverlay(Modules.ChaosBlastEffects.chaosModeOverlay);
                else AddOverlay(chaosModeOverlayMaterial);
                AddChaosFire();
            }
        }

        private void ShowGlow()
        {
            // Flame aura around the body
            if (Modules.Assets.limiterAuraEffect && this.body.coreTransform)
            {
                this.auraHelper = EffectManager.GetAndActivatePooledEffect(Modules.Assets.limiterAuraEffect, this.body.coreTransform, true);
                if (this.auraHelper) this.aura = this.auraHelper.gameObject;
            }

            // Burning glow on the model itself
            AddOverlay("Materials/matOnHelfire");
        }

        private void AddOverlay(string materialPath)
        {
            AddOverlay(LegacyResourcesAPI.Load<Material>(materialPath));
        }

        private void AddOverlay(Material glow)
        {
            CharacterModel model = this.body.modelLocator && this.body.modelLocator.modelTransform
                ? this.body.modelLocator.modelTransform.GetComponent<CharacterModel>() : null;
            if (glow && model)
            {
                this.overlay = TemporaryOverlayManager.AddOverlay(model.gameObject);
                this.overlay.originalMaterial = glow;
                this.overlay.animateShaderAlpha = false; // stays until we remove it
                this.overlay.destroyComponentOnEnd = false;
                this.overlay.destroyObjectOnEnd = false;
                this.overlay.inspectorCharacterModel = model;
                this.overlay.Start();
            }
        }

        // Red flames licking off the body in Chaos Mode (the game's burn effect, recolored)
        private BurnEffectController chaosFire;

        private void AddChaosFire()
        {
            Transform model = this.body.modelLocator ? this.body.modelLocator.modelTransform : null;
            BurnEffectController.EffectParams fire = Modules.ChaosBlastEffects.GetChaosModeFire();
            if (model && fire != null)
            {
                this.chaosFire = model.gameObject.AddComponent<BurnEffectController>();
                this.chaosFire.effectType = fire;
                this.chaosFire.target = model.gameObject;
            }
        }

        private void HideGlow()
        {
            if (this.chaosFire)
            {
                Destroy(this.chaosFire);
                this.chaosFire = null;
            }

            if (this.auraHelper)
            {
                EffectManager.ReturnToPoolOrDestroyInstance(this.auraHelper, ref this.aura);
            }
            else if (this.aura)
            {
                Destroy(this.aura);
            }
            this.auraHelper = null;
            this.aura = null;

            if (this.overlay != null)
            {
                this.overlay.animateShaderAlpha = false;
                this.overlay.Destroy();
                this.overlay = null;
            }
        }

        private void OnDestroy()
        {
            HideGlow();
        }

        // Server: called from the damage hook
        public void AddGaugeFromDamage(float damageCoefficient)
        {
            if (!NetworkServer.active || LimitersOff || damageCoefficient <= 0f) return;
            this.gaugeRemainder += damageCoefficient * gaugePerDamageCoefficient;
            if (this.gaugeRemainder >= 1f)
            {
                int add = Mathf.FloorToInt(this.gaugeRemainder);
                this.gaugeRemainder -= add;
                SetGauge(Mathf.Min(maxGauge, Gauge + add));
            }
        }

        public void SetGauge(int value)
        {
            if (!NetworkServer.active || !this.body) return;
            this.body.SetBuffCount(Buffs.limiterGaugeBuff.buffIndex, Mathf.Clamp(value, 0, maxGauge));
        }
    }
}
