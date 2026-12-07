using EntityStates;
using RoR2;
using SonicTheHedgehog.Components;
using SonicTheHedgehog.Modules;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.AddressableAssets;

namespace SonicTheHedgehog.SkillStates
{
    // Replaces the Homing Attack: the character vanishes and reappears BEHIND the
    // locked-on enemy, facing it, and hits it (and anything right next to it).
    // Because the enemy is now close, the next primary press does the normal melee combo.
    // With no target, it blinks a short distance in the aim direction.
    public class ChaosBlink : BaseSkillState
    {
        // ---- Values you can tune ----
        public static bool onlyWhenLimitersOff = true;  // true: normal dash homing attack, blink only with limiters off. false: always blink
        public static float vanishDuration = 0.08f;   // time spent invisible before reappearing
        public static float baseEndLag = 0.1f;        // short pause after reappearing before you can attack
        public static float noTargetBlinkDistance = 12f;
        public static float distanceBehindTarget = 1.5f; // gap between you and the enemy's back (added to its size)
        public static float heightAboveTarget = 0.5f;    // appear slightly above the enemy's back
        public static float kickDelay = 0.08f;           // time between appearing and the kick landing
        public static float hitStopDuration = 0.1f;      // short freeze on hit, like the homing attack
        public static float hitHopVelocity = 12f;        // launch up after the kick, so you can chain in the air
        public static float afterKickLag = 0.3f;         // recovery after the hop (shorter with attack speed)
        public static float damageCoefficient = StaticValues.homingAttackDamageCoefficient; // 600% damage, same as Sonic's homing attack
        public static float strikeRadius = 4f;         // enemies this close to the target are hit too
        public static float strikeForce = 300f;        // knockback, pushes the enemy away from you

        private static GameObject blinkEffect;

        public HurtBox target; // set by MeleeSkillDef.DecideNextState

        private CharacterModel characterModel;
        private HomingTracker homingTracker;
        private Animator animator;
        private Vector3 blinkDirection;
        private bool invisible;
        private bool hasBlinked;
        private bool hasKicked;
        private bool hasHopped;
        private float kickTime;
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

            if (!this.target)
            {
                // No target: just a short blink forward
                if (base.isAuthority && base.fixedAge >= vanishDuration + this.endLag) this.outer.SetNextStateToMain();
                return;
            }

            // Kick lands shortly after appearing
            if (!this.hasKicked)
            {
                if (base.isAuthority) base.characterMotor.velocity = Vector3.zero;
                if (base.fixedAge >= vanishDuration + kickDelay)
                {
                    this.hasKicked = true;
                    this.kickTime = base.fixedAge;
                    if (base.isAuthority && this.target) Strike(base.characterMotor.transform.position);
                }
                return;
            }

            // Hit stop, then launch slightly up with a backflip (like the homing attack)
            if (!this.hasHopped)
            {
                if (base.isAuthority) base.characterMotor.velocity = Vector3.zero;
                if (base.fixedAge >= this.kickTime + hitStopDuration)
                {
                    this.hasHopped = true;
                    if (base.isAuthority) base.SmallHop(base.characterMotor, hitHopVelocity);
                    base.PlayAnimation("FullBody, Override", "BufferEmpty");
                    base.PlayAnimation("Body", "Backflip", "Slash.playbackRate", afterKickLag * 2f / this.attackSpeedStat);
                }
                return;
            }

            if (base.isAuthority && base.fixedAge >= this.kickTime + hitStopDuration + afterKickLag / this.attackSpeedStat)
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
                // Face the enemy (or keep facing the blink direction with no target)
                Vector3 facing = this.target ? this.target.transform.position - destination : this.blinkDirection;
                facing.y = 0f;
                if (facing.sqrMagnitude > 0.01f) base.characterDirection.forward = facing.normalized;
                base.characterMotor.velocity = Vector3.zero;
            }

            EndInvisibility();
            if (this.target)
            {
                base.PlayAnimation("FullBody, Override", "Kick", "Slash.playbackRate", kickDelay + hitStopDuration);
            }
            PlayBlinkEffect(base.characterBody.corePosition);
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
                // Go up, but not into a ceiling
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

        private void Strike(Vector3 from)
        {
            Vector3 targetPos = this.target.transform.position;
            Vector3 pushDir = targetPos - from;
            pushDir.y = 0f;

            BlastAttack blast = new BlastAttack
            {
                attacker = base.gameObject,
                inflictor = base.gameObject,
                teamIndex = base.GetTeam(),
                position = targetPos,
                radius = strikeRadius,
                falloffModel = BlastAttack.FalloffModel.None,
                baseDamage = damageCoefficient * this.damageStat,
                procCoefficient = StaticValues.homingAttackProcCoefficient,
                crit = base.RollCrit(),
                damageType = DamageType.Generic,
                baseForce = 0f,
                bonusForce = pushDir.normalized * strikeForce,
                attackerFiltering = AttackerFiltering.NeverHitSelf,
                impactEffect = EffectCatalog.FindEffectIndexFromPrefab(Modules.Assets.meleeImpactEffect),
            };
            blast.damageType.damageSource = DamageSource.Primary;
            blast.Fire();

            EffectManager.SimpleEffect(Modules.Assets.homingAttackHitEffect, targetPos, Util.QuaternionSafeLookRotation(pushDir), true);
            Util.PlaySound("Play_sonicthehedgehog_homing_impact", base.gameObject);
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
