using EntityStates;
using RoR2;
using SonicTheHedgehog.Components;
using SonicTheHedgehog.Modules;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Networking;

namespace SonicTheHedgehog.SkillStates
{
    // Chaos Mode / limiters-off homing attack ("Chaos Snap"):
    // Shadow instantly snaps to just behind the locked-on enemy and the normal homing attack fires
    // from there right away, so you get the same hit, freeze, launch-up and backflip with no travel time.
    // With no target, he blinks a short distance in the aim direction instead.
    public class ChaosBlink : BaseSkillState
    {
        // ---- Values you can tune ----
        public static bool onlyWhenLimitersOff = true;   // true: normal dash homing attack, snap only in Chaos Mode or with limiters off. false: always snap
        public static float distanceBehindTarget = 1.5f; // gap between you and the enemy's back (added to its size)
        public static float heightAboveTarget = 0.5f;    // appear slightly above the enemy's back
        public static float noTargetBlinkDistance = 12f;
        public static float noTargetDuration = 0.15f;

        private static GameObject blinkEffect;

        public HurtBox target; // set by MeleeSkillDef.DecideNextState

        private Vector3 blinkDirection;

        public override void OnEnter()
        {
            base.OnEnter();
            if (!blinkEffect)
            {
                blinkEffect = Addressables.LoadAssetAsync<GameObject>("RoR2/Base/Huntress/HuntressBlinkEffect.prefab").WaitForCompletion();
            }

            this.blinkDirection = this.target
                ? (this.target.transform.position - base.transform.position).normalized
                : base.GetAimRay().direction;

            Util.PlaySound("Play_huntress_shift_mini_blink", base.gameObject);
            PlayBlinkEffect(base.characterBody.corePosition);

            if (!base.isAuthority) return;

            base.characterMotor.Motor.ForceUnground();
            Vector3 destination = FindDestination();
            base.characterMotor.Motor.SetPositionAndRotation(destination, Quaternion.identity, true);
            base.characterMotor.velocity = Vector3.zero;

            Vector3 facing = this.target ? this.target.transform.position - destination : this.blinkDirection;
            facing.y = 0f;
            if (facing.sqrMagnitude > 0.01f) base.characterDirection.forward = facing.normalized;

            PlayBlinkEffect(destination);

            if (this.target)
            {
                // Straight into the normal homing attack from right behind the enemy
                this.outer.SetNextState(new HomingAttack
                {
                    target = this.target,
                    activatorSkillSlot = this.activatorSkillSlot
                });
            }
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            // Only reached with no target: a short pause after the blink
            if (base.isAuthority)
            {
                base.characterMotor.velocity = Vector3.zero;
                if (base.fixedAge >= noTargetDuration) this.outer.SetNextStateToMain();
            }
        }

        private Vector3 FindDestination()
        {
            Vector3 start = base.characterMotor.transform.position;
            float radius = base.characterMotor.capsuleRadius;

            if (this.target)
            {
                Vector3 targetPos = this.target.transform.position;
                // "Behind" = on the far side of the enemy, seen from where you are now
                Vector3 behindDir = targetPos - start;
                behindDir.y = 0f;
                if (behindDir.sqrMagnitude < 0.01f) behindDir = base.characterDirection.forward;
                behindDir.Normalize();

                float targetSize = 1f;
                CharacterBody targetBody = this.target.healthComponent ? this.target.healthComponent.body : null;
                if (targetBody) targetSize = targetBody.radius;

                float distance = targetSize + radius + distanceBehindTarget;
                // Don't end up inside a wall behind the enemy
                if (Physics.SphereCast(targetPos, radius, behindDir, out RaycastHit wallHit, distance, LayerIndex.world.mask, QueryTriggerInteraction.Ignore))
                {
                    distance = Mathf.Max(0f, wallHit.distance - 0.3f);
                }
                Vector3 behind = targetPos + behindDir * distance;
                float up = heightAboveTarget;
                if (Physics.SphereCast(behind, radius, Vector3.up, out RaycastHit ceilingHit, up, LayerIndex.world.mask, QueryTriggerInteraction.Ignore))
                {
                    up = Mathf.Max(0f, ceilingHit.distance - 0.3f);
                }
                return behind + Vector3.up * up;
            }

            Vector3 toWanted = this.blinkDirection * noTargetBlinkDistance;
            if (Physics.SphereCast(start, radius, toWanted.normalized, out RaycastHit hit, toWanted.magnitude, LayerIndex.world.mask, QueryTriggerInteraction.Ignore))
            {
                return start + toWanted.normalized * Mathf.Max(0f, hit.distance - 0.5f);
            }
            return start + toWanted;
        }

        private void PlayBlinkEffect(Vector3 position)
        {
            if (blinkEffect)
            {
                EffectManager.SpawnEffect(blinkEffect, new EffectData
                {
                    origin = position,
                    rotation = Util.QuaternionSafeLookRotation(this.blinkDirection)
                }, false);
            }
        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.PrioritySkill;
        }
    }
}
