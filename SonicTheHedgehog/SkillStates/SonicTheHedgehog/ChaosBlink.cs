using EntityStates;
using RoR2;
using SonicTheHedgehog.Components;
using SonicTheHedgehog.Modules;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.AddressableAssets;

namespace SonicTheHedgehog.SkillStates
{
    // Replaces the Homing Attack: instead of dashing at the target, the character
    // vanishes, reappears next to the target and hits it.
    // With no target, it blinks a short distance in the aim direction.
    public class ChaosBlink : BaseSkillState
    {
        // ---- Values you can tune ----
        public static float vanishDuration = 0.08f;   // time spent invisible before reappearing
        public static float baseEndLag = 0.3f;        // recovery after the strike (shorter with attack speed)
        public static float noTargetBlinkDistance = 12f;
        public static float stopDistanceFromTarget = 2.5f; // how far in front of the enemy you appear
        public static float strikeRadius = 5f;
        public static float hitHopVelocity = 12f;
        public static float launchForce = 250f;

        private static GameObject blinkEffect;

        public HurtBox target; // set by MeleeSkillDef.DecideNextState

        private CharacterModel characterModel;
        private HomingTracker homingTracker;
        private Animator animator;
        private Vector3 blinkDirection;
        private bool invisible;
        private bool hasBlinked;
        private float endLag;

        public override void OnEnter()
        {
            base.OnEnter();
            if (!blinkEffect)
            {
                blinkEffect = Addressables.LoadAssetAsync<GameObject>("RoR2/Base/Huntress/HuntressBlinkEffect.prefab").WaitForCompletion();
            }

            this.homingTracker = base.GetComponent<HomingTracker>();
            this.animator = base.GetModelAnimator();
            Transform modelTransform = base.GetModelTransform();
            if (modelTransform) this.characterModel = modelTransform.GetComponent<CharacterModel>();

            this.endLag = baseEndLag / this.attackSpeedStat;
            base.characterBody.outOfCombatStopwatch = 0f;
            base.characterBody.bodyFlags |= CharacterBody.BodyFlags.IgnoreFallDamage;

            this.blinkDirection = this.target
                ? (this.target.transform.position - base.transform.position).normalized
                : base.GetAimRay().direction;

            Util.PlaySound("Play_huntress_shift_mini_blink", base.gameObject);
            PlayBlinkEffect(base.characterBody.corePosition);

            if (this.characterModel)
            {
                this.characterModel.invisibilityCount++;
                this.invisible = true;
            }
            if (NetworkServer.active)
            {
                base.characterBody.AddBuff(RoR2Content.Buffs.HiddenInvincibility);
            }

            if (base.isAuthority)
            {
                if (this.homingTracker)
                {
                    this.homingTracker.visible = true;
                    this.homingTracker.locked = true;
                }
                base.characterMotor.Motor.ForceUnground();
                base.characterMotor.velocity = Vector3.zero;
            }
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();

            if (!this.hasBlinked)
            {
                // Hang in place while invisible
                if (base.isAuthority) base.characterMotor.velocity = Vector3.zero;

                if (base.fixedAge >= vanishDuration)
                {
                    this.hasBlinked = true;
                    Reappear();
                }
                return;
            }

            if (base.isAuthority && base.fixedAge >= vanishDuration + this.endLag)
            {
                this.outer.SetNextStateToMain();
            }
        }

        private void Reappear()
        {
            if (base.isAuthority)
            {
                Vector3 destination = FindDestination();
                base.characterMotor.Motor.SetPositionAndRotation(destination, Quaternion.identity, true);
                base.characterDirection.forward = new Vector3(this.blinkDirection.x, 0f, this.blinkDirection.z);
                base.characterMotor.velocity = Vector3.zero;

                if (this.target)
                {
                    Strike();
                    base.SmallHop(base.characterMotor, hitHopVelocity);
                }
            }

            EndInvisibility();
            PlayBlinkEffect(base.characterBody.corePosition);
            if (this.animator)
            {
                base.PlayAnimation("Body", "Backflip", "Slash.playbackRate", this.endLag * 2);
            }
        }

        private Vector3 FindDestination()
        {
            Vector3 start = base.characterMotor.transform.position;
            Vector3 wanted;
            if (this.target)
            {
                Vector3 targetPos = this.target.transform.position;
                Vector3 fromTarget = start - targetPos;
                fromTarget.y = 0f;
                if (fromTarget.sqrMagnitude < 0.01f) fromTarget = -base.characterDirection.forward;
                wanted = targetPos + fromTarget.normalized * stopDistanceFromTarget + Vector3.up * 0.5f;
            }
            else
            {
                wanted = start + this.blinkDirection * noTargetBlinkDistance;
            }

            // Don't teleport into walls: stop short of anything in the way
            Vector3 toWanted = wanted - start;
            float radius = base.characterMotor.capsuleRadius;
            if (Physics.SphereCast(start, radius, toWanted.normalized, out RaycastHit hit, toWanted.magnitude, LayerIndex.world.mask, QueryTriggerInteraction.Ignore))
            {
                wanted = start + toWanted.normalized * Mathf.Max(0f, hit.distance - 0.5f);
            }
            return wanted;
        }

        private void Strike()
        {
            BlastAttack blast = new BlastAttack
            {
                attacker = base.gameObject,
                inflictor = base.gameObject,
                teamIndex = base.GetTeam(),
                position = this.target.transform.position,
                radius = strikeRadius,
                falloffModel = BlastAttack.FalloffModel.None,
                baseDamage = StaticValues.homingAttackDamageCoefficient * this.damageStat,
                procCoefficient = StaticValues.homingAttackProcCoefficient,
                crit = base.RollCrit(),
                damageType = DamageType.Generic,
                baseForce = launchForce,
                bonusForce = this.blinkDirection * launchForce,
                attackerFiltering = AttackerFiltering.NeverHitSelf,
                impactEffect = EffectCatalog.FindEffectIndexFromPrefab(Modules.Assets.meleeImpactEffect),
            };
            blast.damageType.damageSource = DamageSource.Primary;
            blast.Fire();

            EffectManager.SimpleEffect(Modules.Assets.homingAttackHitEffect, this.target.transform.position, Util.QuaternionSafeLookRotation(this.blinkDirection), true);
            base.AddRecoil(-3f, -6f, -1.5f, 1.5f);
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

        private void EndInvisibility()
        {
            if (this.invisible && this.characterModel)
            {
                this.characterModel.invisibilityCount--;
            }
            this.invisible = false;
            if (NetworkServer.active && base.characterBody.HasBuff(RoR2Content.Buffs.HiddenInvincibility))
            {
                base.characterBody.RemoveBuff(RoR2Content.Buffs.HiddenInvincibility);
            }
        }

        public override void OnExit()
        {
            EndInvisibility();
            base.characterBody.bodyFlags &= ~CharacterBody.BodyFlags.IgnoreFallDamage;
            if (base.isAuthority && this.homingTracker)
            {
                this.homingTracker.locked = false;
                this.homingTracker.visible = false;
            }
            base.OnExit();
        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.PrioritySkill;
        }
    }
}
