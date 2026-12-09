using EntityStates;
using RoR2;
using ShadowTheHedgehog.Components;
using ShadowTheHedgehog.Modules;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Networking;

namespace ShadowTheHedgehog.SkillStates
{
    // Shadow's homing attack ("Chaos Snap"):
    // Shadow vanishes, reappears just behind (and slightly above) the locked-on enemy, and the normal
    // homing attack fires from there: same hit, freeze, launch-up and backflip.
    // Normally there is a short moment between vanishing and reappearing; in Chaos Mode or with limiters off it is instant.
    // With no target, he blinks a short distance in the aim direction instead.
    public class ChaosBlink : BaseSkillState
    {
        // ---- Values you can tune ----
        public static bool onlyWhenLimitersOff = false;  // false: always snap. true: normal dash, snap only in Chaos Mode / limiters off
        public static float normalSnapDelay = 0.12f;     // time spent vanished before reappearing (normal mode)
        public static float fastSnapDelay = 0f;          // same, in Chaos Mode / limiters off (0 = instant)
        public static float distanceBehindTarget = 1.5f; // gap between you and the enemy's back (added to its size)
        public static float heightAboveTarget = 0.5f;    // appear slightly above the enemy's back
        public static float noTargetBlinkDistance = 12f;
        public static float noTargetDuration = 0.15f;

        private static GameObject blinkEffect;

        public HurtBox target; // set by MeleeSkillDef.DecideNextState

        private Vector3 blinkDirection;
        private float snapDelay;
        private bool snapped;
        private float snapTime;
        private bool hidden;
        private bool blue;
        private CharacterModel characterModel;

        public override void OnEnter()
        {
            base.OnEnter();
            if (!blinkEffect)
            {
                blinkEffect = ChaosBlastEffects.chaosBlinkEffect ? ChaosBlastEffects.chaosBlinkEffect : Addressables.LoadAssetAsync<GameObject>("RoR2/Base/Huntress/HuntressBlinkEffect.prefab").WaitForCompletion(); // red Chaos flash
            }

            bool fast = base.characterBody.HasBuff(Buffs.chaosModeBuff) || base.characterBody.HasBuff(Buffs.limiterBuff);
            this.snapDelay = (fast ? fastSnapDelay : normalSnapDelay) / this.attackSpeedStat; // attack speed = quicker snap

            this.blinkDirection = this.target
                ? (this.target.transform.position - base.transform.position).normalized
                : base.GetAimRay().direction;

            // Doom Mode: red. Ultimate Life Form / Super Shadow: light blue.
            this.blue = base.characterBody.HasBuff(Buffs.limiterBuff) || Modules.SuperShadow.IsSuper(base.characterBody);
            Util.PlaySound("Play_shadow_chaossnap", base.gameObject);
            Components.Afterimage.Spawn(base.GetModelTransform(), this.blue ? ChaosBlastEffects.chaosBlue : new Color(1f, 0.12f, 0.06f, 1f)); // left behind where he vanished
            PlayBlinkEffect(base.characterBody.corePosition);

            if (this.snapDelay > 0f)
            {
                // Vanish while "in transit"
                Transform modelTransform = base.GetModelTransform();
                if (modelTransform) this.characterModel = modelTransform.GetComponent<CharacterModel>();
                if (this.characterModel)
                {
                    this.characterModel.invisibilityCount++;
                    this.hidden = true;
                }
                if (NetworkServer.active) base.characterBody.AddBuff(RoR2Content.Buffs.HiddenInvincibility);
            }
            else
            {
                Snap();
            }
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            if (!this.snapped)
            {
                if (base.isAuthority) base.characterMotor.velocity = Vector3.zero;
                if (base.fixedAge >= this.snapDelay) Snap();
                return;
            }

            // Only reached with no target: a short pause after the blink
            if (base.isAuthority)
            {
                base.characterMotor.velocity = Vector3.zero;
                if (base.fixedAge - this.snapTime >= noTargetDuration) this.outer.SetNextStateToMain();
            }
        }

        private void Snap()
        {
            this.snapped = true;
            this.snapTime = base.fixedAge;
            Reappear();

            if (!base.isAuthority) return;

            // The enemy might have died while we were vanished
            if (this.target && (!this.target.healthComponent || !this.target.healthComponent.alive)) this.target = null;

            base.characterMotor.Motor.ForceUnground();
            Vector3 destination = FindDestination();
            base.characterMotor.Motor.SetPositionAndRotation(destination, Quaternion.identity, true);
            base.characterMotor.velocity = Vector3.zero;

            Vector3 facing = this.target ? this.target.transform.position - destination : this.blinkDirection;
            facing.y = 0f;
            if (facing.sqrMagnitude > 0.01f) base.characterDirection.forward = facing.normalized;
            if (this.target && facing.sqrMagnitude > 0.01f && Modules.Config.ChaosSnapCamera().Value) TurnCamera(facing.normalized); // look at the enemy he just appeared behind

            PlayBlinkEffect(destination, true); // only the owner runs this, so send it to everyone

            if (this.target)
            {
                // Straight into the normal homing attack from right behind the enemy
                this.outer.SetNextState(new ChaosSnapAttack
                {
                    target = this.target,
                    activatorSkillSlot = this.activatorSkillSlot
                });
            }
        }

        private void Reappear()
        {
            if (this.hidden && this.characterModel)
            {
                this.characterModel.invisibilityCount--;
                this.hidden = false;
            }
            if (NetworkServer.active && base.characterBody.HasBuff(RoR2Content.Buffs.HiddenInvincibility))
            {
                base.characterBody.RemoveBuff(RoR2Content.Buffs.HiddenInvincibility);
            }
        }

        public override void OnExit()
        {
            Reappear();
            base.OnExit();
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

        // Player's own camera: turn to face the way Shadow now faces, keeping the current up/down angle
        private void TurnCamera(Vector3 flatForward)
        {
            try
            {
                foreach (CameraRigController rig in CameraRigController.readOnlyInstancesList)
                {
                    if (!rig || rig.target != base.gameObject || rig.cameraMode == null) continue;
                    RoR2.CameraModes.CameraModePlayerBasic.InstanceData data = rig.cameraMode.DebugGetInstanceData(rig) as RoR2.CameraModes.CameraModePlayerBasic.InstanceData;
                    if (data == null) continue;
                    float yaw = Mathf.Atan2(flatForward.x, flatForward.z) * Mathf.Rad2Deg;
                    data.pitchYaw = new PitchYawPair(data.pitchYaw.pitch, yaw);
                }
            }
            catch (System.Exception e)
            {
                Log.Warning("Chaos Snap camera turn skipped: " + e.Message); // never let the camera break the skill
            }
        }

        private void PlayBlinkEffect(Vector3 position, bool transmit = false)
        {
            GameObject effect = this.blue && ChaosBlastEffects.chaosBlinkBlueEffect ? ChaosBlastEffects.chaosBlinkBlueEffect : blinkEffect;
            if (effect)
            {
                EffectManager.SpawnEffect(effect, new EffectData
                {
                    origin = position,
                    rotation = Util.QuaternionSafeLookRotation(this.blinkDirection)
                }, transmit);
            }
        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.PrioritySkill;
        }
    }

    // The homing attack that follows a Chaos Snap. Same hit and launch as the normal one, but snappier:
    // shorter freeze, shorter backflip, and once the hit has landed you can cancel it right away
    // into another homing attack, Chaos Control (air boost) or any other skill.
    public class ChaosSnapAttack : HomingAttack
    {
        public static float snapHitStop = 0.05f;
        public static float snapEndLag = 0.15f;

        // ---- Late-game scaling ----
        public static bool invincibleDuringStrike = true;   // like Mercenary: can't be hit from vanish until the strike ends
        public static float attackSpeedPerExtraHit = 0.3f;  // every +30% attack speed adds one extra Chaos slash
        public static int maxExtraHits = 10;
        public static float extraHitDamage = 1.5f;          // 150% damage each
        public static float extraHitProcCoefficient = 1f;   // each slash can trigger items
        public static float extraHitRadius = 6f;            // slashes also hit enemies right next to the target

        private bool invincible;

        protected override float baseHomingAttackEndLag => snapEndLag;

        public override void OnEnter()
        {
            base.OnEnter();
            this.hitStopDuration = snapHitStop;
            if (invincibleDuringStrike && NetworkServer.active)
            {
                base.characterBody.AddBuff(RoR2Content.Buffs.HiddenInvincibility);
                this.invincible = true;
            }
        }

        public override void OnExit()
        {
            if (this.invincible && NetworkServer.active && base.characterBody.HasBuff(RoR2Content.Buffs.HiddenInvincibility))
            {
                base.characterBody.RemoveBuff(RoR2Content.Buffs.HiddenInvincibility);
            }
            this.invincible = false;
            base.OnExit();
        }

        protected override void OnHitEnemyAuthority()
        {
            base.OnHitEnemyAuthority();
            FireExtraHits();
        }

        // Attack speed turns one Chaos Snap hit into a flurry: each extra slash hits the target
        // (and anything right next to it) and can trigger on-hit items.
        private void FireExtraHits()
        {
            int extra = Mathf.Min(maxExtraHits, Mathf.FloorToInt((this.attackSpeedStat - 1f) / attackSpeedPerExtraHit + 0.001f));
            if (extra <= 0) return;
            Vector3 center = this.target ? this.target.transform.position : base.transform.position;
            for (int i = 0; i < extra; i++)
            {
                new BlastAttack
                {
                    attacker = base.gameObject,
                    inflictor = base.gameObject,
                    teamIndex = base.teamComponent.teamIndex,
                    position = center,
                    radius = extraHitRadius,
                    baseDamage = extraHitDamage * this.damageStat,
                    procCoefficient = extraHitProcCoefficient,
                    crit = base.RollCrit(),
                    damageType = DamageType.Generic,
                    falloffModel = BlastAttack.FalloffModel.None,
                    baseForce = 0f,
                    attackerFiltering = AttackerFiltering.NeverHitSelf
                }.Fire();
                if (i < 3 && Modules.Assets.homingAttackHitEffect)
                {
                    EffectManager.SimpleEffect(Modules.Assets.homingAttackHitEffect, center + Random.insideUnitSphere * 1.5f, Random.rotation, true);
                }
            }
        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            // After the hit (and its short freeze): anything can cancel it
            if (this.HasFired && !this.inHitPause) return InterruptPriority.Any;
            return InterruptPriority.PrioritySkill;
        }
    }
}
