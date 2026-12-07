using EntityStates;
using RoR2;
using SonicTheHedgehog.Modules;
using UnityEngine;
using UnityEngine.Networking;

namespace SonicTheHedgehog.SkillStates
{
    // Limiter Release (extra key, default X): take the limiters off for a few seconds.
    // A shockwave on activation, then big stat boosts and an infinite boost meter.
    public class LimiterRelease : BaseState
    {
        // ---- Values you can tune ----
        public static float buffDuration = 10f;
        public static float cooldown = 60f;           // counted from activation
        public static float shockwaveRadius = 15f;
        public static float shockwaveDamage = 3f;     // 300% damage
        public static float shockwaveForce = 2500f;
        // Stat bonuses are in SonicPlugin.SonicRecalculateStats ("Limiter Release")

        private const float duration = 0.4f;

        public override void OnEnter()
        {
            base.OnEnter();
            Util.PlaySound("Play_item_proc_crit_cooldown", base.gameObject);
            if (base.characterMotor) base.characterMotor.velocity = Vector3.zero;

            if (NetworkServer.active)
            {
                base.characterBody.AddTimedBuff(Buffs.limiterBuff, buffDuration);
                base.characterBody.AddTimedBuff(Buffs.limiterCooldownDebuff, cooldown);
            }

            if (base.isAuthority)
            {
                new BlastAttack
                {
                    attacker = base.gameObject,
                    inflictor = base.gameObject,
                    teamIndex = base.GetTeam(),
                    position = base.characterBody.corePosition,
                    radius = shockwaveRadius,
                    falloffModel = BlastAttack.FalloffModel.None,
                    baseDamage = shockwaveDamage * this.damageStat,
                    baseForce = shockwaveForce,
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
                        scale = shockwaveRadius
                    }, true);
                }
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
}
