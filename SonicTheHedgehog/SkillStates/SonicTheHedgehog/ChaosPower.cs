using EntityStates;
using RoR2;
using RoR2.Projectile;
using SonicTheHedgehog.Components;
using SonicTheHedgehog.Modules;
using UnityEngine;
using UnityEngine.Networking;

namespace SonicTheHedgehog.SkillStates
{
    // Special. What happens depends on how long you hold the button:
    //   Tap  (released before 2s)  -> Chaos Mode:    buffs for a while (regen, speed, attack speed, damage, damage reduction)
    //   Hold (released 2s to 5s)   -> Chaos Control: enemies are slowed by 80% and enemy projectiles can't hurt you
    //   Hold (5s)                  -> Chaos Blast:   huge explosion, uses up the whole boost meter
    // While holding you take 50% less damage.
    public class ChaosPower : BaseSkillState
    {
        // ---- Values you can tune ----
        public static float chaosControlHoldTime = 2f;
        public static float chaosBlastHoldTime = 5f;
        public static float holdMoveSpeedMultiplier = 0.5f;

        public static float chaosModeDuration = 10f;

        public static float chaosControlDuration = 7f;
        public static float chaosControlRange = 100f;
        public static float projectileSlowMultiplier = 0.2f;   // projectiles already in the air fly at 20% speed

        public static float blastRadius = 40f;
        public static float blastMinDamage = 5f;   // 500% damage with an empty boost meter
        public static float blastMaxDamage = 20f;  // 2000% damage with a full boost meter
        public static float blastForce = 3000f;

        // Limiters off: faster holds, and Chaos Blast is free and always at full power
        public static float limiterControlHoldTime = 1.25f;
        public static float limiterBlastHoldTime = 2.5f;

        // Read by the HUD to show which power you'd get if you let go now
        public float HoldTime => base.fixedAge;
        public float ControlHoldTime => this.controlHoldTime;
        public float BlastHoldTime => this.blastHoldTime;

        private bool reachedControl;
        private float controlHoldTime;
        private float blastHoldTime;
        private bool finished;

        public override void OnEnter()
        {
            base.OnEnter();
            if (NetworkServer.active) base.characterBody.AddBuff(Buffs.chaosChargeBuff);
            bool limitersOff = base.characterBody.HasBuff(Buffs.limiterBuff);
            this.controlHoldTime = limitersOff ? limiterControlHoldTime : chaosControlHoldTime;
            this.blastHoldTime = limitersOff ? limiterBlastHoldTime : chaosBlastHoldTime;
            Util.PlaySound("Play_mage_m2_charge", base.gameObject);
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            if (base.characterMotor && base.inputBank) base.characterMotor.moveDirection = base.inputBank.moveVector * holdMoveSpeedMultiplier; // walk slowly while holding
            base.characterBody.isSprinting = false;
            ChaosSpear.Hover(base.characterMotor);

            if (!this.reachedControl && base.fixedAge >= this.controlHoldTime)
            {
                this.reachedControl = true;
                Util.PlaySound("Play_hedgehogutils_lockon", base.gameObject); // "ding": Chaos Control is ready
            }

            if (!base.isAuthority || this.finished) return;

            if (base.fixedAge >= this.blastHoldTime)
            {
                Finish(2);
            }
            else if (!base.inputBank.skill4.down)
            {
                Finish(base.fixedAge >= this.controlHoldTime ? 1 : 0);
            }
        }

        // 0 = Chaos Mode, 1 = Chaos Control, 2 = Chaos Blast. Runs on the player's own game;
        // the effect is sent to the server through a short follow-up state.
        private void Finish(int power)
        {
            this.finished = true;
            this.outer.SetNextState(new ChaosPowerRelease { power = power });
        }

        public override void OnExit()
        {
            if (NetworkServer.active && base.characterBody.HasBuff(Buffs.chaosChargeBuff))
            {
                base.characterBody.RemoveBuff(Buffs.chaosChargeBuff);
            }
            base.OnExit();
        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.PrioritySkill;
        }
    }

    public class ChaosPowerRelease : BaseState
    {
        public int power;
        private const float duration = 0.3f;

        public override void OnEnter()
        {
            base.OnEnter();
            if (NetworkServer.active)
            {
                switch (this.power)
                {
                    case 0: ChaosMode(); break;
                    case 1: ChaosControlTime(); break;
                    case 2: ChaosBlast(); break;
                }
            }
        }

        private void ChaosMode()
        {
            Util.PlaySound("Play_item_proc_crit_cooldown", base.gameObject);
            base.characterBody.AddTimedBuff(Buffs.chaosModeBuff, ChaosPower.chaosModeDuration);
        }

        private void ChaosControlTime()
        {
            Util.PlaySound("Play_huntress_shift_mini_blink", base.gameObject);
            base.characterBody.AddTimedBuff(Buffs.chaosControlBuff, ChaosPower.chaosControlDuration);

            Vector3 center = base.characterBody.corePosition;
            float rangeSqr = ChaosPower.chaosControlRange * ChaosPower.chaosControlRange;
            TeamIndex myTeam = base.GetTeam();

            // Slow every enemy in range
            foreach (CharacterBody body in CharacterBody.readOnlyInstancesList)
            {
                if (!body || !body.healthComponent || !body.healthComponent.alive) continue;
                if (!FriendlyFireManager.ShouldDirectHitProceed(body.healthComponent, myTeam)) continue;
                if (body.teamComponent && body.teamComponent.teamIndex == myTeam) continue;
                if ((body.corePosition - center).sqrMagnitude > rangeSqr) continue;
                body.AddTimedBuff(Buffs.chaosControlSlowDebuff, ChaosPower.chaosControlDuration);
            }

            // Slow enemy projectiles that are already flying
            foreach (ProjectileController projectile in InstanceTracker.GetInstancesList<ProjectileController>())
            {
                if (!projectile || projectile.teamFilter.teamIndex == myTeam) continue;
                if ((projectile.transform.position - center).sqrMagnitude > rangeSqr) continue;
                ProjectileSimple simple = projectile.GetComponent<ProjectileSimple>();
                if (simple) simple.desiredForwardSpeed *= ChaosPower.projectileSlowMultiplier;
                Rigidbody rb = projectile.GetComponent<Rigidbody>();
                if (rb) rb.velocity *= ChaosPower.projectileSlowMultiplier;
            }
        }

        private void ChaosBlast()
        {
            float meterFraction = 0f;
            PowerBoostLogic boostLogic = base.GetComponent<PowerBoostLogic>();
            if (base.characterBody.HasBuff(Buffs.limiterBuff))
            {
                meterFraction = 1f; // Limiters off: free and always full power
            }
            else if (boostLogic && boostLogic.maxBoostMeter > 0f)
            {
                meterFraction = Mathf.Clamp01(boostLogic.boostMeter / boostLogic.maxBoostMeter);
                boostLogic.RemoveBoost(boostLogic.boostMeter); // all of it
            }
            float damageCoefficient = Mathf.Lerp(ChaosPower.blastMinDamage, ChaosPower.blastMaxDamage, meterFraction);

            new BlastAttack
            {
                attacker = base.gameObject,
                inflictor = base.gameObject,
                teamIndex = base.GetTeam(),
                position = base.characterBody.corePosition,
                radius = ChaosPower.blastRadius,
                falloffModel = BlastAttack.FalloffModel.None,
                baseDamage = damageCoefficient * this.damageStat,
                baseForce = ChaosPower.blastForce,
                procCoefficient = 1f,
                crit = base.RollCrit(),
                damageType = new DamageTypeCombo(DamageType.Generic, DamageTypeExtended.Generic, DamageSource.Special),
                attackerFiltering = AttackerFiltering.NeverHitSelf,
            }.Fire();

            GameObject explosion = LegacyResourcesAPI.Load<GameObject>("Prefabs/Effects/OmniEffect/OmniExplosionVFX");
            if (explosion)
            {
                EffectManager.SpawnEffect(explosion, new EffectData
                {
                    origin = base.characterBody.corePosition,
                    scale = ChaosPower.blastRadius
                }, true);
            }
            Util.PlaySound("Play_item_use_BFG_explode", base.gameObject);
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            ChaosSpear.Hover(base.characterMotor);
            if (base.isAuthority && base.fixedAge >= duration) this.outer.SetNextStateToMain();
        }

        public override void OnSerialize(NetworkWriter writer)
        {
            base.OnSerialize(writer);
            writer.Write(this.power);
        }

        public override void OnDeserialize(NetworkReader reader)
        {
            base.OnDeserialize(reader);
            this.power = reader.ReadInt32();
        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.PrioritySkill;
        }
    }
}
