using EntityStates;
using RoR2;
using ShadowTheHedgehog.Components;
using ShadowTheHedgehog.Modules;
using UnityEngine;
using UnityEngine.Networking;

namespace ShadowTheHedgehog.SkillStates
{
    // X with at least 25% gauge: take the limiters off.
    // The limiters come off right away. Shadow plays his inhibitor-ring removal if you stand still
    // (like Chaos Mode): move, jump or attack to cancel the animation and get straight into the fight.
    public class LimiterRelease : BaseState
    {
        // ---- Values you can tune ----
        public static float animSpeed = 1.5f;        // 1 = his full 3.7s animation, higher = quicker
        public static float ringOneTime = 1.157f;    // moments in the animation where a ring comes off (at speed 1)
        public static float ringTwoTime = 2.5f;
        public const float animLength = 3.67f;
        public static float invincibleTime = 0.6f;   // short invincibility when the rings come off
        private const float duration = 0.15f;        // how long you're held before you can move/attack

        public override void OnEnter()
        {
            base.OnEnter();
            Util.PlaySound("Play_shadow_chaosmode_start", base.gameObject);
            Components.ShadowVoice.Say(base.characterBody, Components.ShadowVoice.ultimate);
            string clip = base.isGrounded ? "Shadow_Uninhibit" : "Shadow_UninhibitAir";
            ShadowAnimator.Play(base.GetModelTransform(), clip, loop: false, stopOnMove: true, holdAtEnd: false, speed: animSpeed, restart: true);
            LimiterRingSounds.Begin(base.gameObject, base.GetModelTransform(), clip, ringOneTime / animSpeed, ringTwoTime / animSpeed);

            if (NetworkServer.active)
            {
                if (!base.characterBody.HasBuff(Buffs.limiterBuff) && base.healthComponent && base.healthComponent.alive)
                {
                    base.characterBody.AddBuff(Buffs.limiterBuff);
                }
                base.characterBody.AddTimedBuff(RoR2Content.Buffs.HiddenInvincibility, invincibleTime);
            }
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            if (base.isAuthority && base.fixedAge >= duration) this.outer.SetNextStateToMain();
        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.Skill;
        }
    }

    // Plays the "ring comes off" sounds in time with the animation, but only while it's still playing
    public class LimiterRingSounds : MonoBehaviour
    {
        private Transform model;
        private string clip;
        private float[] times;
        private int next;
        private float age;

        public static void Begin(GameObject owner, Transform model, string clip, params float[] times)
        {
            LimiterRingSounds old = owner.GetComponent<LimiterRingSounds>();
            if (old) Destroy(old);
            LimiterRingSounds sounds = owner.AddComponent<LimiterRingSounds>();
            sounds.model = model;
            sounds.clip = clip;
            sounds.times = times;
        }

        private void Update()
        {
            this.age += Time.deltaTime;
            if (!ShadowAnimator.IsPlaying(this.model, this.clip) || this.next >= this.times.Length)
            {
                if (this.age > 0.1f) Destroy(this);
                return;
            }
            if (this.age >= this.times[this.next])
            {
                this.next++;
                Util.PlaySound("Play_shadow_ring_release", gameObject);
            }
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
                if (controller)
                {
                    controller.SetGauge(0);
                    controller.StartUltimateCooldown(); // turning back with X: 30s before it can be used again
                }
            }

            if (base.isAuthority)
            {
                BlastAttack shockwave = new BlastAttack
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
                };
                R2API.DamageAPI.AddModdedDamageType(shockwave, ShadowPowerController.noGaugeDamageType); // no gauge back, so it can't be spammed
                shockwave.Fire();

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
