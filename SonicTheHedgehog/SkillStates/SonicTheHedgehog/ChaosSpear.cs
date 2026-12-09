using EntityStates;
using RoR2;
using RoR2.Projectile;
using ShadowTheHedgehog.Modules;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ShadowTheHedgehog.SkillStates
{
    // Hold to charge (3 levels), release to fire a stream of auto-aimed spears.
    // Each spear picks an enemy in front of you; with several enemies the spears are spread between them.
    // Reaching max level fires automatically after a short moment.
    public class ChaosSpear : BaseSkillState
    {
        // ---- Values you can tune ----
        public static int[] spearsPerLevel = { 5, 9, 15 };
        public static float[] damagePerSpear = { 2.0f, 1.5f, 1.25f }; // 200% / 150% / 125% damage each
        public static float doomSpearDamageMultiplier = 1.25f;        // Doom Spears (Doom Mode / Ultimate Life Form) hit 25% harder
        public static float armorShredPerHit = 3f;           // Lv3: each spear hit removes 3 armor (stacks)
        public static float armorShredDuration = 8f;
        public static int armorShredMaxStacks = 30;
        public static float baseChargeTimePerLevel = 0.6f;  // time to reach the next level (faster with attack speed)
        public static float autoFireDelayAtMax = 0.6f;      // fires by itself this long after reaching level 3
        public static float timeBetweenSpears = 0.07f;      // 15 spears take about 1s, 3 spears about 0.2s (faster with attack speed)
        public static float spawnRadius = 1.4f;             // spears appear around Shadow in a ring this wide
        public static float baseEndLag = 0.2f;
        public static float targetRange = 70f;
        public static float targetConeAngle = 75f;          // enemies within this angle of your aim are all targeted, spears are shared between them
        public static float spreadWithoutTarget = 4f;       // random spread (degrees) when there's nothing to aim at
        public static float launchSpread = 40f;             // spears leave in a fan this wide, then curve onto their target
        public static float projectileSpeed = 110f;
        public static float force = 100f;
        public static float chargeAnimDuration = 0.3f;  // how fast the parry pose plays when you start charging
        public static float releaseAnimDuration = 0.35f; // parry release pose when the spears fly
        public static float extraSpearsPerAttackSpeed = 0.5f;
        public static float maxSpearMultiplier = 2f;
        public static int lv3ExtraStockCost = 2;            // Lv3 eats this many extra charges (so all 3 in total)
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
        private bool doom;  // Doom Mode or Ultimate Life Form: Doom Spears

        public override void OnEnter()
        {
            base.OnEnter();
            this.limitersOff = base.characterBody.HasBuff(Buffs.limiterBuff);
            this.doom = Components.ShadowPowerController.HasDoomPowers(base.characterBody);
            this.chargeTimePerLevel = baseChargeTimePerLevel / this.attackSpeedStat;
            if (this.limitersOff) this.chargeTimePerLevel *= 0.5f; // Limiters off: charges twice as fast
            base.characterBody.SetAimTimer(2f);
            base.characterMotor.disableAirControlUntilCollision = false;
            this.chargeSoundId = Util.PlaySound("Play_shadow_spear_chargeup", base.gameObject);
            Components.ShadowVoice.Say(base.characterBody, Components.ShadowVoice.spear);
            base.PlayAnimation("FullBody, Override", "ParryEnter", "Slash.playbackRate", chargeAnimDuration); // Sonic's parry pose as the charge-up
        }

        public override void FixedUpdate()
        {
            base.FixedUpdate();
            base.characterBody.SetAimTimer(2f);
            Hover(base.characterMotor);

            if (!this.firing)
            {
                base.characterBody.isSprinting = false;
                if (base.characterMotor) base.characterMotor.moveDirection *= movementWhileCharging;

                int newLevel = Mathf.Min(MaxReachableLevel(), 1 + Mathf.FloorToInt(base.fixedAge / this.chargeTimePerLevel));
                if (newLevel > this.level)
                {
                    this.level = newLevel;
                    Util.PlaySound("Play_hedgehogutils_lockon", base.gameObject); // little "ding" per level
                    if (this.level == MaxReachableLevel()) this.maxLevelTime = base.fixedAge;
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

        // Each level uses that many charges (Lv1: 1, Lv2: 2, Lv3: 3). One was already spent when the skill
        // started, so a level is only reachable while enough more are stored (limiters off: no extra cost).
        private int MaxReachableLevel()
        {
            if (this.limitersOff) return spearsPerLevel.Length;
            GenericSkill slot = this.activatorSkillSlot;
            int stored = slot ? slot.stock : spearsPerLevel.Length;
            return Mathf.Clamp(stored + 1, 1, spearsPerLevel.Length);
        }

        public override void OnExit()
        {
            StopChargeSound();
            base.PlayAnimation("FullBody, Override", "BufferEmpty");
            base.OnExit();
        }

        private uint chargeSoundId;
        private float lastShootSound = -10f;

        private void StopChargeSound()
        {
            if (this.chargeSoundId != 0) AkSoundEngine.StopPlayingID(this.chargeSoundId);
            this.chargeSoundId = 0;
        }

        private void StartFiring()
        {
            this.firing = true;
            StopChargeSound();
            base.PlayAnimation("FullBody, Override", "ParryRelease", "Slash.playbackRate", releaseAnimDuration);
            if (this.level > 1 && !this.limitersOff && this.activatorSkillSlot)
            {
                this.activatorSkillSlot.DeductStock(this.level - 1); // Lv2: 1 more charge, Lv3: 2 more
            }
            this.fireStartTime = base.fixedAge;
            this.spearsToFire = spearsPerLevel[this.level - 1];
            // Attack speed adds spears: +50% of the base count per +100% attack speed, up to double
            this.spearsToFire = Mathf.RoundToInt(this.spearsToFire * Mathf.Clamp(1f + (this.attackSpeedStat - 1f) * extraSpearsPerAttackSpeed, 1f, maxSpearMultiplier));
            float fireDuration = timeBetweenSpears * this.spearsToFire / this.attackSpeedStat;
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
            // One shoot sound every so often, not one per spear (a big volley stacked them into a long tail)
            if (base.fixedAge - this.lastShootSound >= 0.25f)
            {
                this.lastShootSound = base.fixedAge;
                Util.PlaySound("Play_shadow_spear_shoot", base.gameObject);
            }
            if (!base.isAuthority) return;

            Ray aimRay = base.GetAimRay();
            // Appear at a random spot on a ring around Shadow (sideways and up/down from the aim), slightly behind
            Vector3 side = Vector3.Cross(aimRay.direction, Vector3.up);
            if (side.sqrMagnitude < 0.01f) side = Vector3.right;
            side.Normalize();
            Vector3 up = Vector3.Cross(side, aimRay.direction).normalized;
            float angle = Random.Range(0f, Mathf.PI * 2f);
            Vector3 origin = aimRay.origin + (side * Mathf.Cos(angle) + up * Mathf.Abs(Mathf.Sin(angle))) * spawnRadius - aimRay.direction * 0.5f;
            Vector3 direction;
            GameObject targetObject = null;

            // Drop targets that died mid-stream
            this.targets.RemoveAll(h => !h || !h.healthComponent || !h.healthComponent.alive);
            if (this.targets.Count > 0)
            {
                HurtBox target = this.targets[index % this.targets.Count];
                targetObject = target.gameObject;
                // Leave in a fan around the target direction; the spear then curves onto the target
                direction = Util.ApplySpread((target.transform.position - origin).normalized, launchSpread * 0.3f, launchSpread, 1f, 1f);
            }
            else
            {
                direction = Util.ApplySpread(aimRay.direction, 0f, spreadWithoutTarget, 1f, 1f);
            }

            base.characterBody.AddSpreadBloom(0.3f);
            ProjectileManager.instance.FireProjectile(new FireProjectileInfo
            {
                projectilePrefab = this.limitersOff ? Projectiles.chaosSpearPiercePrefab : this.doom ? Projectiles.doomSpearPrefab : Projectiles.chaosSpearPrefab,
                position = origin,
                rotation = Util.QuaternionSafeLookRotation(direction),
                owner = base.gameObject,
                target = targetObject, // locks the spear onto this enemy
                damage = damagePerSpear[this.level - 1] * this.damageStat * (this.doom ? doomSpearDamageMultiplier : 1f),
                damageTypeOverride = SpearDamageType(this.level == spearsPerLevel.Length, this.doom),
                force = force,
                crit = base.RollCrit(),
                speedOverride = projectileSpeed,
            });
        }

        public static R2API.DamageAPI.ModdedDamageType armorShredDamageType;

        private static DamageTypeCombo SpearDamageType(bool shred, bool doom)
        {
            DamageTypeCombo combo = new DamageTypeCombo(DamageType.Stun1s, DamageTypeExtended.Generic, DamageSource.Secondary);
            if (shred) R2API.DamageAPI.AddModdedDamageType(ref combo, armorShredDamageType);
            if (doom) R2API.DamageAPI.AddModdedDamageType(ref combo, Modules.DoomPowers.doomDamageType); // Doom Spear
            return combo;
        }

        // In the air: stop falling while charging and throwing (you can still drift sideways)
        public static void Hover(CharacterMotor motor)
        {
            if (motor && !motor.isGrounded && motor.velocity.y < 0f)
            {
                motor.velocity = new Vector3(motor.velocity.x, 0f, motor.velocity.z);
            }
        }

        public override InterruptPriority GetMinimumInterruptPriority()
        {
            return InterruptPriority.PrioritySkill;
        }
    }
}
