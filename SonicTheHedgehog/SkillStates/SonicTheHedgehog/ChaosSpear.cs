using EntityStates;
using RoR2;
using RoR2.Projectile;
using SonicTheHedgehog.Modules;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SonicTheHedgehog.SkillStates
{
    // Hold to charge (3 levels), release to fire a stream of auto-aimed spears.
    // Each spear picks an enemy in front of you; with several enemies the spears are spread between them.
    // Reaching max level fires automatically after a short moment.
    public class ChaosSpear : BaseSkillState
    {
        // ---- Values you can tune ----
        public static int[] spearsPerLevel = { 3, 9, 15 };
        public static float[] damagePerSpear = { 1.0f, 0.8f, 0.7f }; // 100% / 80% / 70% damage each
        public static float baseChargeTimePerLevel = 0.6f;  // time to reach the next level (faster with attack speed)
        public static float autoFireDelayAtMax = 0.6f;      // fires by itself this long after reaching level 3
        public static float baseFireDuration = 0.45f;       // time to fire the whole stream (faster with attack speed)
        public static float baseEndLag = 0.2f;
        public static float targetRange = 60f;
        public static float targetConeAngle = 45f;          // enemies within this angle of your aim can be picked
        public static float spreadWithoutTarget = 4f;       // random spread (degrees) when there's nothing to aim at
        public static float projectileSpeed = 140f;
        public static float force = 100f;
        public static float movementWhileCharging = 0.5f;   // move speed multiplier while charging

        private float chargeTimePerLevel;
        private int level = 1;
        private float maxLevelTime = -1f;
        private bool firing;
        private float fireStartTime;
        private float fireInterval;
        private int spearsToFire;
        private int spearsFired;
        private float endTime;
        private List<HurtBox> targets;
        private bool limitersOff;

        public override void OnEnter()
        {
            base.OnEnter();
            this.limitersOff = base.characterBody.HasBuff(Buffs.limiterBuff);
            this.chargeTimePerLevel = baseChargeTimePerLevel / this.attackSpeedStat;
            if (this.limitersOff) this.chargeTimePerLevel *= 0.5f; // Limiters off: charges twice as fast
            base.characterBody.SetAimTimer(2f);
            base.characterMotor.disableAirControlUntilCollision = false;
            Util.PlaySound("Play_mage_m2_charge", base.gameObject);
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            base.characterBody.SetAimTimer(2f);

            if (!this.firing)
            {
                base.characterBody.isSprinting = false;
                if (base.characterMotor) base.characterMotor.moveDirection *= movementWhileCharging;

                int newLevel = Mathf.Min(spearsPerLevel.Length, 1 + Mathf.FloorToInt(base.fixedAge / this.chargeTimePerLevel));
                if (newLevel > this.level)
                {
                    this.level = newLevel;
                    Util.PlaySound("Play_hedgehogutils_lockon", base.gameObject); // little "ding" per level
                    if (this.level == spearsPerLevel.Length) this.maxLevelTime = base.fixedAge;
                }

                if (base.isAuthority)
                {
                    bool released = !base.inputBank.skill2.down;
                    bool autoFire = this.maxLevelTime >= 0f && base.fixedAge - this.maxLevelTime >= autoFireDelayAtMax;
                    if (released || autoFire) StartFiring();
                }
                return;
            }

            // Fire the stream one spear at a time
            float fireAge = base.fixedAge - this.fireStartTime;
            while (this.spearsFired < this.spearsToFire && fireAge >= this.spearsFired * this.fireInterval)
            {
                FireSpear();
            }

            if (base.isAuthority && this.spearsFired >= this.spearsToFire && base.fixedAge >= this.endTime)
            {
                this.outer.SetNextStateToMain();
            }
        }

        private void StartFiring()
        {
            this.firing = true;
            this.fireStartTime = base.fixedAge;
            this.spearsToFire = spearsPerLevel[this.level - 1];
            float fireDuration = baseFireDuration / this.attackSpeedStat;
            this.fireInterval = fireDuration / this.spearsToFire;
            this.endTime = this.fireStartTime + fireDuration + baseEndLag / this.attackSpeedStat;
            this.targets = FindTargets();
        }

        private List<HurtBox> FindTargets()
        {
            Ray aimRay = base.GetAimRay();
            BullseyeSearch search = new BullseyeSearch
            {
                teamMaskFilter = TeamMask.GetEnemyTeams(base.GetTeam()),
                filterByLoS = true,
                searchOrigin = aimRay.origin,
                searchDirection = aimRay.direction,
                sortMode = BullseyeSearch.SortMode.Angle,
                maxDistanceFilter = targetRange,
                maxAngleFilter = targetConeAngle,
            };
            search.RefreshCandidates();
            search.FilterOutGameObject(base.gameObject);
            // One hurtbox per enemy, closest to your aim first
            return search.GetResults()
                .Where(h => h && h.healthComponent && h.healthComponent.alive)
                .GroupBy(h => h.healthComponent)
                .Select(g => g.First())
                .ToList();
        }

        private void FireSpear()
        {
            int index = this.spearsFired;
            this.spearsFired++;
            Util.PlaySound("Play_sonicthehedgehog_sonic_boom_fire", base.gameObject);
            if (!base.isAuthority) return;

            Ray aimRay = base.GetAimRay();
            Vector3 origin = aimRay.origin;
            Vector3 direction;

            // Drop targets that died mid-stream
            this.targets.RemoveAll(h => !h || !h.healthComponent || !h.healthComponent.alive);
            if (this.targets.Count > 0)
            {
                HurtBox target = this.targets[index % this.targets.Count];
                direction = (target.transform.position - origin).normalized;
            }
            else
            {
                direction = Util.ApplySpread(aimRay.direction, 0f, spreadWithoutTarget, 1f, 1f);
            }

            base.characterBody.AddSpreadBloom(0.3f);
            ProjectileManager.instance.FireProjectile(this.limitersOff ? Projectiles.chaosSpearPiercePrefab : Projectiles.chaosSpearPrefab, origin, Util.QuaternionSafeLookRotation(direction), base.gameObject,
                damagePerSpear[this.level - 1] * this.damageStat, force, base.RollCrit(), DamageColorIndex.Default, null, projectileSpeed);
        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.PrioritySkill;
        }
    }
}
