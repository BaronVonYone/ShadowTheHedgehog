using EntityStates;
using RoR2;
using ShadowTheHedgehog.Components;
using ShadowTheHedgehog.Modules;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Networking;

namespace ShadowTheHedgehog.SkillStates
{
    // Pressing Boost (Left Alt) in the air: Chaos Control.
    // Shadow turns invisible and zips very fast (about 25m in 0.2s) in the direction of the movement keys
    // (W/A/S/D; nothing held = where the camera faces, level). Invincible while doing it.
    // Costs boost meter: 3 from a normal full meter, 6 in Chaos Mode, free with limiters off.
    // The last one uses up whatever is left; at 0 the meter turns red and boost is locked until it refills.
    // Chain it by pressing Left Alt again while you have meter.
    public class ChaosControl : BaseState
    {
        // ---- Values you can tune ----
        public static float meterCostFraction = 0.3f;        // 30% of the NORMAL boost meter: 3 teleports from full
        public static float chaosModeCostMultiplier = 0.55f; // Chaos Mode: 16.5%, so 6 teleports from full
        public static float lastTeleportMinFraction = 0.5f;  // a last teleport needs at least half a cost left; it empties the meter
        public static float distance = 25f;                  // grows with your move speed (speed items)
        public static float duration = 0.2f;                 // time spent zipping (invincible the whole time)
        public static float freezeRadius = 10f;
        public static float freezeDuration = 2f;
        public static float hangVelocity = 4f;               // small upward push at the end so chains don't drop you
        public static bool keepMomentum = true;        // true: you keep flying forward after the zip (free). false: stop after the zip
        public static float exitSpeedMultiplier = 1.7f; // forward speed right after the zip, times your move speed (boost is +70%)
        public static float carryDuration = 0.35f;     // how long that speed is held before normal air control takes over
        // Tired (a few seconds after the Ultimate Life Form ends): no teleport, just a short visible air dash
        public static float tiredDistanceFraction = 0.4f; // 40% of the normal distance
        public static float tiredCostFraction = 0.5f;     // costs half of a normal full boost meter
        public static float tiredDuration = 0.15f;

        private static GameObject blinkEffect;

        private CharacterModel characterModel;
        private Vector3 direction;
        private float speed;
        private bool invisible;
        private bool tired;
        private float zipDuration;

        public static float Cost(CharacterBody body)
        {
            if (Modules.SuperShadow.IsTired(body)) return StaticValues.baseBoostMeter * tiredCostFraction;
            if (body && body.HasBuff(Buffs.limiterBuff)) return 0f;
            float cost = StaticValues.baseBoostMeter * meterCostFraction;
            if (body && body.HasBuff(Buffs.chaosModeBuff)) cost *= chaosModeCostMultiplier;
            return cost;
        }

        public static bool CanUse(PowerBoostLogic boostLogic, CharacterMotor motor)
        {
            if (!boostLogic || !motor || motor.isGrounded) return false;
            CharacterBody body = motor.body;
            if (Modules.SuperShadow.IsSpent(body)) return false; // spent after Super Chaos Blast
            if (Modules.SuperShadow.IsTired(body)) return boostLogic.boostAvailable && boostLogic.boostMeter >= Cost(body); // tired: needs the full cost
            if (body && body.HasBuff(Buffs.limiterBuff)) return true;
            // Any meter left is enough; the last teleport takes the rest and locks the meter (red) at 0
            return boostLogic.boostAvailable && boostLogic.boostMeter >= Cost(body) * lastTeleportMinFraction;
        }

        public override void OnEnter()
        {
            base.OnEnter();
            if (!blinkEffect)
            {
                blinkEffect = ChaosBlastEffects.chaosControlFlash ? ChaosBlastEffects.chaosControlFlash : Addressables.LoadAssetAsync<GameObject>("RoR2/Base/Huntress/HuntressBlinkEffect.prefab").WaitForCompletion(); // light blue Chaos Control flash
            }

            // Direction: movement keys (relative to the camera, but always level).
            // Nothing held: the way the camera faces, flattened.
            Vector3 move = base.inputBank ? base.inputBank.moveVector : Vector3.zero;
            move.y = 0f;
            if (move.sqrMagnitude < 0.01f && base.inputBank) move = base.inputBank.aimDirection;
            move.y = 0f;
            if (move.sqrMagnitude < 0.01f && base.characterDirection) move = base.characterDirection.forward;
            this.direction = move.sqrMagnitude > 0.0001f ? move.normalized : base.transform.forward;

            // Further with more move speed (from items), like his
            float normalSpeed = base.characterBody.baseMoveSpeed * (base.characterBody.isSprinting ? base.characterBody.sprintingSpeedMultiplier : 1f);
            float scale = normalSpeed > 0f ? Mathf.Max(1f, base.moveSpeedStat / normalSpeed) : 1f;
            this.tired = Modules.SuperShadow.IsTired(base.characterBody);
            this.zipDuration = this.tired ? tiredDuration : duration;
            this.speed = distance * (this.tired ? tiredDistanceFraction : 1f) * scale / this.zipDuration;

            Transform modelTransform = base.GetModelTransform();
            if (modelTransform) this.characterModel = modelTransform.GetComponent<CharacterModel>();
            if (this.characterModel && !this.tired)
            {
                this.characterModel.invisibilityCount++;
                this.invisible = true;
            }

            if (this.tired)
            {
                Util.PlaySound("Play_hedgehogutils_boost", base.gameObject); // just a boost, no Chaos power
                if (Modules.Assets.boostFlashEffect)
                {
                    EffectManager.SimpleMuzzleFlash(Modules.Assets.boostFlashEffect, base.gameObject, "MainHurtbox", false);
                }
            }
            else
            {
                Util.PlaySound("Play_shadow_chaossnap", base.gameObject);
                PlayEffect();
            }

            if (NetworkServer.active)
            {
                PowerBoostLogic boostLogic = base.GetComponent<PowerBoostLogic>();
                if (boostLogic)
                {
                    float cost = Mathf.Min(Cost(base.characterBody), boostLogic.boostMeter);
                    if (cost > 0f) boostLogic.RemoveBoost(cost); // reaching 0 turns the meter red until it refills
                }
                if (!this.tired)
                {
                    base.characterBody.AddBuff(RoR2Content.Buffs.HiddenInvincibility);
                    FreezeNearbyEnemies();
                }
            }
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();

            // Zip along: moved by the character controller, so walls and floors stop you naturally
            if (base.characterMotor)
            {
                base.characterMotor.velocity = Vector3.zero;
                base.characterMotor.rootMotion += this.direction * (this.speed * Time.fixedDeltaTime);
            }

            if (base.isAuthority && base.fixedAge >= this.zipDuration)
            {
                if (base.characterDirection) base.characterDirection.forward = this.direction;

                // Keep the momentum: come out of the zip still flying forward. This costs no extra boost
                // (the zip already paid); after a short carry, normal air movement takes over and you keep your speed.
                if (keepMomentum)
                {
                    base.characterMotor.velocity = this.direction * (base.moveSpeedStat * exitSpeedMultiplier) + Vector3.up * hangVelocity;
                    this.outer.SetNextState(new ChaosControlCarry { direction = this.direction });
                }
                else
                {
                    base.characterMotor.velocity = Vector3.up * hangVelocity;
                    this.outer.SetNextStateToMain(); // press Left Alt again in the air to chain
                }
            }
        }

        private void FreezeNearbyEnemies()
        {
            TeamMask enemies = TeamMask.GetEnemyTeams(base.GetTeam());
            foreach (Collider collider in Physics.OverlapSphere(base.characterBody.corePosition, freezeRadius, LayerIndex.entityPrecise.mask, QueryTriggerInteraction.Collide))
            {
                HurtBox hurtBox = collider.GetComponent<HurtBox>();
                if (!hurtBox || !hurtBox.healthComponent || !hurtBox.healthComponent.alive) continue;
                CharacterBody body = hurtBox.healthComponent.body;
                if (!body || !enemies.HasTeam(body.teamComponent.teamIndex)) continue;
                SetStateOnHurt stateOnHurt = body.GetComponent<SetStateOnHurt>();
                if (stateOnHurt && stateOnHurt.canBeStunned) stateOnHurt.SetStun(freezeDuration);
            }
        }

        private void PlayEffect()
        {
            if (blinkEffect)
            {
                EffectManager.SpawnEffect(blinkEffect, new EffectData
                {
                    origin = base.characterBody.corePosition,
                    rotation = Util.QuaternionSafeLookRotation(this.direction)
                }, false);
            }
        }

        public override void OnExit()
        {
            if (this.invisible && this.characterModel) this.characterModel.invisibilityCount--;
            if (!this.tired && NetworkServer.active && base.characterBody.HasBuff(RoR2Content.Buffs.HiddenInvincibility))
            {
                base.characterBody.RemoveBuff(RoR2Content.Buffs.HiddenInvincibility);
            }
            if (!this.tired) PlayEffect();
            base.OnExit();
        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.PrioritySkill;
        }
    }

    // Short free "carry" after an air Chaos Control: holds your forward speed so you don't stop dead.
    // Uses no boost meter. Any skill (another Chaos Control, homing attack, etc.) can cancel it right away.
    public class ChaosControlCarry : GenericCharacterMain
    {
        public Vector3 direction;
        private float carrySpeed;

        public override void OnEnter()
        {
            base.OnEnter();
            Vector3 flat = base.characterMotor ? base.characterMotor.velocity : Vector3.zero;
            flat.y = 0f;
            this.carrySpeed = flat.magnitude;
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            if (!base.isAuthority || !base.characterMotor) return;

            if (base.isGrounded || base.fixedAge >= ChaosControl.carryDuration)
            {
                this.outer.SetNextStateToMain();
                return;
            }

            // Steer a little with the movement keys, but keep the speed
            Vector3 wanted = base.inputBank ? base.inputBank.moveVector : Vector3.zero;
            wanted.y = 0f;
            if (wanted.sqrMagnitude > 0.01f)
            {
                this.direction = Vector3.RotateTowards(this.direction, wanted.normalized, 4f * Time.fixedDeltaTime, 0f);
            }
            Vector3 v = base.characterMotor.velocity;
            Vector3 horizontal = this.direction * this.carrySpeed;
            base.characterMotor.velocity = new Vector3(horizontal.x, Mathf.Max(v.y, -5f), horizontal.z);
            if (base.characterDirection) base.characterDirection.forward = this.direction;
        }

        public override void OnSerialize(UnityEngine.Networking.NetworkWriter writer)
        {
            base.OnSerialize(writer);
            writer.Write(this.direction);
        }

        public override void OnDeserialize(UnityEngine.Networking.NetworkReader reader)
        {
            base.OnDeserialize(reader);
            this.direction = reader.ReadVector3();
        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.Any;
        }
    }
}
