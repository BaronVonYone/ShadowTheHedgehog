using EntityStates;
using RoR2;
using SonicTheHedgehog.Components;
using SonicTheHedgehog.Modules;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Networking;

namespace SonicTheHedgehog.SkillStates
{
    // Pressing Boost in the air: spend 20% of the boost meter to teleport in the aim direction.
    // You are invincible while teleporting and enemies near where you vanished are frozen (stunned).
    // Press Boost again in the air to chain another one, as long as there is meter left.
    public class ChaosControl : BaseState
    {
        // ---- Values you can tune ----
        public static float meterCostFraction = 0.2f;  // 20% of the NORMAL boost meter (20 points); a bigger meter means more teleports
        public static float teleportDistance = 15f;
        public static float duration = 0.2f;           // how long the teleport lasts (invincible the whole time)
        public static float freezeRadius = 10f;
        public static float freezeDuration = 2f;
        public static float hangVelocity = 4f;         // small upward push after teleporting so chains don't drop you

        private static GameObject blinkEffect;

        private CharacterModel characterModel;
        private Vector3 direction;
        private bool invisible;
        private bool teleported;

        public static bool CanUse(PowerBoostLogic boostLogic, CharacterMotor motor)
        {
            return boostLogic && motor && !motor.isGrounded && boostLogic.boostAvailable
                && boostLogic.boostMeter >= StaticValues.baseBoostMeter * meterCostFraction;
        }

        public override void OnEnter()
        {
            base.OnEnter();
            if (!blinkEffect)
            {
                blinkEffect = Addressables.LoadAssetAsync<GameObject>("RoR2/Base/Huntress/HuntressBlinkEffect.prefab").WaitForCompletion();
            }

            Transform modelTransform = base.GetModelTransform();
            if (modelTransform) this.characterModel = modelTransform.GetComponent<CharacterModel>();
            if (this.characterModel)
            {
                this.characterModel.invisibilityCount++;
                this.invisible = true;
            }

            // Direction comes from the movement keys, not the camera: W forward, S back, A left, D right.
            // No key held: the way Shadow is facing. Always level (no up/down).
            Vector3 move = base.inputBank ? base.inputBank.moveVector : Vector3.zero;
            move.y = 0f;
            if (move.sqrMagnitude < 0.01f) move = base.characterDirection ? base.characterDirection.forward : base.transform.forward;
            move.y = 0f;
            this.direction = move.sqrMagnitude > 0.0001f ? move.normalized : Vector3.forward;
            Util.PlaySound("Play_huntress_shift_mini_blink", base.gameObject);
            PlayEffect();

            if (NetworkServer.active)
            {
                PowerBoostLogic boostLogic = base.GetComponent<PowerBoostLogic>();
                if (boostLogic) boostLogic.RemoveBoost(StaticValues.baseBoostMeter * meterCostFraction);
                base.characterBody.AddBuff(RoR2Content.Buffs.HiddenInvincibility);
                FreezeNearbyEnemies();
            }

            if (base.isAuthority)
            {
                base.characterMotor.velocity = Vector3.zero;
            }
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            if (!base.isAuthority) return;

            base.characterMotor.velocity = Vector3.zero;

            // Teleport halfway through, while invisible
            if (!this.teleported && base.fixedAge >= duration * 0.5f)
            {
                this.teleported = true;
                Teleport();
            }

            if (base.fixedAge >= duration)
            {
                base.characterMotor.velocity = Vector3.up * hangVelocity;
                this.outer.SetNextStateToMain(); // back to normal; press Left Alt again in the air to chain
            }
        }

        private void Teleport()
        {
            Vector3 start = base.characterMotor.transform.position;
            float radius = base.characterMotor.capsuleRadius;
            float distance = teleportDistance;
            if (Physics.SphereCast(start, radius, this.direction, out RaycastHit hit, distance, LayerIndex.world.mask, QueryTriggerInteraction.Ignore))
            {
                distance = Mathf.Max(0f, hit.distance - 0.5f);
            }
            Vector3 destination = start + this.direction * distance;
            base.characterMotor.Motor.SetPositionAndRotation(destination, Quaternion.identity, true);

            Vector3 facing = new Vector3(this.direction.x, 0f, this.direction.z);
            if (facing.sqrMagnitude > 0.01f) base.characterDirection.forward = facing.normalized;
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
            if (NetworkServer.active && base.characterBody.HasBuff(RoR2Content.Buffs.HiddenInvincibility))
            {
                base.characterBody.RemoveBuff(RoR2Content.Buffs.HiddenInvincibility);
            }
            PlayEffect();
            base.OnExit();
        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.PrioritySkill;
        }
    }
}
