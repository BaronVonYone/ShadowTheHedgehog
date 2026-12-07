using EntityStates;
using RoR2;
using SonicTheHedgehog.Components;
using SonicTheHedgehog.Modules;
using UnityEngine;
using UnityEngine.Networking;

namespace SonicTheHedgehog.SkillStates
{
    // X with at least 25% gauge: take the limiters off.
    // While off: Chaos Mode stats, infinite boost meter and upgraded skills. The gauge drains.
    public class LimiterRelease : BaseState
    {
        private const float duration = 0.4f;

        public override void OnEnter()
        {
            base.OnEnter();
            Util.PlaySound("Play_item_proc_crit_cooldown", base.gameObject);
            if (base.characterMotor) base.characterMotor.velocity = Vector3.zero;

            if (NetworkServer.active && !base.characterBody.HasBuff(Buffs.limiterBuff))
            {
                base.characterBody.AddBuff(Buffs.limiterBuff);
            }
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            if (base.characterMotor) base.characterMotor.velocity = Vector3.zero; // short power-up pose
            if (base.isAuthority && base.fixedAge >= duration) this.outer.SetNextStateToMain();
        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.Frozen;
        }
    }

    // X again while limiters are off: turn back. The gauge that's left becomes a shockwave:
    // the more is left, the bigger and stronger it is.
    public class LimiterEnd : BaseState
    {
        // ---- Values you can tune ----
        public static float minRadius = 10f;
        public static float maxRadius = 30f;       // with a full gauge left
        public static float minDamage = 3f;        // 300%
        public static float maxDamage = 15f;       // 1500% with a full gauge left
        public static float force = 2500f;

        private const float duration = 0.4f;

        public override void OnEnter()
        {
            base.OnEnter();
            if (base.characterMotor) base.characterMotor.velocity = Vector3.zero;

            ShadowPowerController controller = base.GetComponent<ShadowPowerController>();
            float left = controller ? controller.Gauge / (float)ShadowPowerController.maxGauge : 0f;
            float radius = Mathf.Lerp(minRadius, maxRadius, left);

            if (NetworkServer.active)
            {
                if (base.characterBody.HasBuff(Buffs.limiterBuff)) base.characterBody.RemoveBuff(Buffs.limiterBuff);
                if (controller) controller.SetGauge(0);
            }

            if (base.isAuthority)
            {
                new BlastAttack
                {
                    attacker = base.gameObject,
                    inflictor = base.gameObject,
                    teamIndex = base.GetTeam(),
                    position = base.characterBody.corePosition,
                    radius = radius,
                    falloffModel = BlastAttack.FalloffModel.None,
                    baseDamage = Mathf.Lerp(minDamage, maxDamage, left) * this.damageStat,
                    baseForce = force,
                    procCoefficient = 1f,
                    crit = base.RollCrit(),
                    attackerFiltering = AttackerFiltering.NeverHitSelf,
                }.Fire();

                GameObject effect = LegacyResourcesAPI.Load<GameObject>("Prefabs/Effects/OmniEffect/OmniExplosionVFX");
                if (effect)
                {
                    EffectManager.SpawnEffect(effect, new EffectData
                    {
                        origin = base.characterBody.corePosition,
                        scale = radius
                    }, true);
                }
            }
            Util.PlaySound("Play_item_use_BFG_explode", base.gameObject);
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            if (base.characterMotor) base.characterMotor.velocity = Vector3.zero;
            if (base.isAuthority && base.fixedAge >= duration) this.outer.SetNextStateToMain();
        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.Frozen;
        }
    }
}
