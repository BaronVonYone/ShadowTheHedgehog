using EntityStates;
using RoR2;
using ShadowTheHedgehog.Components;
using ShadowTheHedgehog.Modules;
using UnityEngine;
using UnityEngine.Networking;

namespace ShadowTheHedgehog.SkillStates
{
    // X with at least 25% gauge: take the limiters off.
    // Shadow plays his inhibitor-ring removal (invincible while it plays), then the limiters are off:
    // Chaos Mode stats, infinite boost meter and upgraded skills while the gauge drains.
    public class LimiterRelease : BaseState
    {
        // ---- Values you can tune ----
        public static float animSpeed = 1.5f;       // 1 = his full 3.7s animation, higher = quicker
        public static float ringOneTime = 1.157f;   // moments in the animation where a ring comes off (at speed 1)
        public static float ringTwoTime = 2.5f;
        public const float animLength = 3.67f;

        private float duration;
        private bool ringOne;
        private bool ringTwo;
        private bool released;

        public override void OnEnter()
        {
            base.OnEnter();
            this.duration = animLength / Mathf.Max(0.1f, animSpeed);
            Util.PlaySound("Play_shadow_chaosmode_start", base.gameObject);
            if (base.characterMotor) base.characterMotor.velocity = Vector3.zero;
            ShadowAnimator.Play(base.GetModelTransform(), base.isGrounded ? "Shadow_Uninhibit" : "Shadow_UninhibitAir",
                loop: false, stopOnMove: false, holdAtEnd: true, speed: animSpeed, restart: true);
            if (NetworkServer.active) base.characterBody.AddBuff(RoR2Content.Buffs.HiddenInvincibility);
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            if (base.characterMotor) base.characterMotor.velocity = Vector3.zero; // hang in place while the rings come off

            if (!this.ringOne && base.fixedAge >= ringOneTime / animSpeed)
            {
                this.ringOne = true;
                Util.PlaySound("Play_shadow_ring_release", base.gameObject);
            }
            if (!this.ringTwo && base.fixedAge >= ringTwoTime / animSpeed)
            {
                this.ringTwo = true;
                Util.PlaySound("Play_shadow_ring_release", base.gameObject);
            }

            if (base.fixedAge >= this.duration)
            {
                Release();
                if (base.isAuthority) this.outer.SetNextStateToMain();
            }
        }

        // Limiters come off at the end of the animation (so the gauge doesn't drain while it plays)
        private void Release()
        {
            if (this.released) return;
            this.released = true;
            if (NetworkServer.active && !base.characterBody.HasBuff(Buffs.limiterBuff) && base.healthComponent && base.healthComponent.alive)
            {
                base.characterBody.AddBuff(Buffs.limiterBuff);
            }
        }

        public override void OnExit()
        {
            Release(); // also if something interrupted it
            if (NetworkServer.active && base.characterBody.HasBuff(RoR2Content.Buffs.HiddenInvincibility))
            {
                base.characterBody.RemoveBuff(RoR2Content.Buffs.HiddenInvincibility);
            }
            ShadowAnimator.Stop(base.GetModelTransform());
            base.OnExit();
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
            // Shadow puts his rings back on; moving cancels the rest of the animation
            ShadowAnimator.Play(base.GetModelTransform(), base.isGrounded ? "Shadow_Reinhibit" : "Shadow_ReinhibitAir",
                loop: false, stopOnMove: true, restart: true);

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
