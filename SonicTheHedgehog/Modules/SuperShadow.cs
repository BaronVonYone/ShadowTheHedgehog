using RoR2;
using RoR2.Projectile;
using RoR2.Skills;
using System.Linq;
using UnityEngine;
using UnityEngine.Networking;

namespace ShadowTheHedgehog.Modules
{
    // Super Shadow (the Chaos Emerald Super form from HedgehogUtils, on Shadow):
    //   - stronger than Super Sonic: extra damage, attack speed, speed, crit and regen on top of the form's own bonuses
    //   - every melee hit also fires golden Chaos Spears that home in on nearby enemies
    //   - Chaos Control turns golden and slowed enemies take more damage
    //   - Chaos Blast becomes the Super Chaos Blast (SkillStates.SuperChaosBlast): huge, but it ends the form and
    //     leaves Shadow "spent" for a few seconds (slower, takes more damage, no Chaos skills)
    public static class SuperShadow
    {
        // ---- Values you can tune ----
        // On top of the Super form's own bonuses. Doom Mode and the Ultimate Life Form can't be used while Super,
        // so Super Shadow gets their stats built in instead (Ultimate Life Form strength, growing with level and items).
        public static float bonusDamage = 0.25f;       // +25% damage
        public static float bonusAttackSpeed = 0.15f;  // +15% attack speed
        public static float bonusMoveSpeed = 0.3f;     // +30% speed
        public static float bonusCrit = 10f;           // +10% crit chance
        public static float doomStatsMultiplier = 1.5f; // Doom Mode stats x1.5, same as the Ultimate Life Form

        public static int spearsPerHit = 2;            // golden spears per melee hit
        public static float spearDamageFraction = 0.4f; // each spear: 40% of the hit's damage
        public static float spearRange = 60f;

        public static float goldenTimeDamageBonus = 0.15f; // golden Chaos Control: enemies take +15% damage

        public static float spentDuration = 5f;        // after Super Chaos Blast...
        public static float spentSlow = 0.4f;          // ...40% slower...
        public static float spentDamageTaken = 0.2f;   // ...takes 20% more damage...
                                                       // ...and Chaos Spear, Chaos Power and the air teleport are locked

        public static Color goldTint = new Color(1f, 0.8f, 0.25f, 0.16f); // golden time-stop tint

        private static SkillDef lockedSpear, lockedPower;

        public static bool IsSuper(CharacterBody body)
        {
            BuffDef super = HedgehogUtils.Buffs.superFormBuff;
            return body && super && body.HasBuff(super);
        }

        public static bool IsSpent(CharacterBody body) => body && Buffs.superSpentDebuff && body.HasBuff(Buffs.superSpentDebuff);

        public static bool IsTired(CharacterBody body) => body && Buffs.ultimateTiredDebuff && body.HasBuff(Buffs.ultimateTiredDebuff);

        public static bool IsShadow(CharacterBody body) =>
            body && body.baseNameToken == ShadowTheHedgehogPlugin.DEVELOPER_PREFIX + "_SONIC_THE_HEDGEHOG_BODY_NAME";

        public static void Stats(CharacterBody body, R2API.RecalculateStatsAPI.StatHookEventArgs stats)
        {
            if (IsShadow(body) && IsSuper(body))
            {
                stats.damageMultAdd += bonusDamage;
                stats.attackSpeedMultAdd += bonusAttackSpeed;
                stats.moveSpeedMultAdd += bonusMoveSpeed;
                stats.critAdd += bonusCrit;
                if (!body.HasBuff(Buffs.limiterBuff) && !body.HasBuff(Buffs.chaosModeBuff))
                    Components.ShadowPowerController.DoomModeStats(body, stats, doomStatsMultiplier);
            }
            if (IsSpent(body))
            {
                stats.moveSpeedReductionMultAdd += spentSlow / (1f - spentSlow); // 40% slower
            }
        }

        // Server, from the damage hook
        public static float DamageTakenMultiplier(CharacterBody victim)
        {
            if (!victim) return 1f;
            float mult = 1f;
            if (Buffs.goldenTimeDebuff && victim.HasBuff(Buffs.goldenTimeDebuff)) mult *= 1f + goldenTimeDamageBonus;
            if (IsSpent(victim)) mult *= 1f + spentDamageTaken;
            return mult;
        }

        // Authority: a melee hit landed while Super, fire golden homing Chaos Spears at the nearest enemies
        public static void FireSpears(CharacterBody body, float hitDamage, bool crit)
        {
            if (!body || !body.hasEffectiveAuthority || !IsSuper(body) || !Projectiles.superSpearPrefab) return;
            BullseyeSearch search = new BullseyeSearch
            {
                searchOrigin = body.corePosition,
                maxDistanceFilter = spearRange,
                teamMaskFilter = TeamMask.GetEnemyTeams(body.teamComponent ? body.teamComponent.teamIndex : TeamIndex.Player),
                sortMode = BullseyeSearch.SortMode.Distance,
                filterByLoS = true,
                viewer = body,
            };
            search.RefreshCandidates();
            search.FilterOutGameObject(body.gameObject);
            HurtBox[] targets = search.GetResults().ToArray();
            if (targets.Length == 0) return;

            for (int i = 0; i < spearsPerHit; i++)
            {
                HurtBox target = targets[i % targets.Length];
                Vector3 origin = body.corePosition + Random.insideUnitSphere * 1.2f + Vector3.up * 0.8f;
                Vector3 direction = (target.transform.position - origin).normalized;
                ProjectileManager.instance.FireProjectile(new FireProjectileInfo
                {
                    projectilePrefab = Projectiles.superSpearPrefab,
                    position = origin,
                    rotation = Util.QuaternionSafeLookRotation(Util.ApplySpread(direction, 0f, 8f, 1f, 1f)),
                    owner = body.gameObject,
                    target = target.gameObject,
                    damage = hitDamage * spearDamageFraction,
                    damageTypeOverride = new DamageTypeCombo(DamageType.Generic, DamageTypeExtended.Generic, DamageSource.Primary),
                    crit = crit,
                    force = 200f,
                });
            }
            if (Time.time - lastSpearSound >= 0.2f) // fast melee would stack the sound
            {
                lastSpearSound = Time.time;
                Util.PlaySound("Play_shadow_spear_shoot", body.gameObject);
            }
        }
        private static float lastSpearSound = -10f;

        // Server: Super Chaos Blast went off. End the Super form and leave Shadow spent.
        public static void SpendServer(CharacterBody body)
        {
            if (!NetworkServer.active || !body) return;
            BuffDef super = HedgehogUtils.Buffs.superFormBuff;
            if (super)
            {
                body.ClearTimedBuffs(super);
                while (body.HasBuff(super)) body.RemoveBuff(super);
            }
            body.AddTimedBuff(Buffs.superSpentDebuff, spentDuration);
        }

        // Every client, every frame (ShadowPowerController): lock Chaos Spear and Chaos Power while spent
        public static void UpdateLocks(CharacterBody body, ref bool locked)
        {
            if (!body || !body.skillLocator) return;
            bool spent = IsSpent(body) || IsTired(body); // also tired after the Ultimate Life Form
            if (spent == locked) return;
            GenericSkill secondary = body.skillLocator.secondary;
            GenericSkill special = body.skillLocator.special;
            if (spent)
            {
                if (secondary && lockedSpear) secondary.SetSkillOverride(body, lockedSpear, GenericSkill.SkillOverridePriority.Contextual);
                if (special && lockedPower) special.SetSkillOverride(body, lockedPower, GenericSkill.SkillOverridePriority.Contextual);
            }
            else
            {
                if (secondary && lockedSpear) secondary.UnsetSkillOverride(body, lockedSpear, GenericSkill.SkillOverridePriority.Contextual);
                if (special && lockedPower) special.UnsetSkillOverride(body, lockedPower, GenericSkill.SkillOverridePriority.Contextual);
            }
            locked = spent;
        }

        // Called once while the character is being set up (so the skills are in the game's skill list)
        public static void CreateLockedSkills(SkillDef spear, SkillDef power)
        {
            lockedSpear = MakeLocked("ShadowSpentSpear", spear);
            lockedPower = MakeLocked("ShadowSpentPower", power);
        }

        private static SkillDef MakeLocked(string name, SkillDef copyFrom)
        {
            LockedSkillDef def = ScriptableObject.CreateInstance<LockedSkillDef>();
            (def as ScriptableObject).name = name;
            def.skillName = name;
            def.skillNameToken = copyFrom ? copyFrom.skillNameToken : "";
            def.skillDescriptionToken = copyFrom ? copyFrom.skillDescriptionToken : "";
            def.icon = copyFrom ? copyFrom.icon : null;
            def.activationState = new EntityStates.SerializableEntityStateType(typeof(EntityStates.Idle));
            def.activationStateMachineName = "Weapon";
            def.baseMaxStock = 1;
            def.baseRechargeInterval = 0f;
            def.rechargeStock = 1;
            def.requiredStock = 1;
            def.stockToConsume = 0;
            def.isCombatSkill = false;
            Content.AddSkillDef(def);
            return def;
        }

        // A skill that can never be used (shown dimmed on the HUD)
        public class LockedSkillDef : SkillDef
        {
            public override bool IsReady(GenericSkill skillSlot) => false;
        }
    }
}
