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
        }

        private void Update()
        {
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

        private void FixedUpdate()
        {
            if (!NetworkServer.active || !this.body) return;

            bool active = LimitersOff;
            if (this.boostLogic) this.boostLogic.alwaysMaxBoost = active; // infinite boost while limiters are off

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
