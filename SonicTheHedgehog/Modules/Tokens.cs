using R2API;
using ShadowTheHedgehog.Components;
using ShadowTheHedgehog.Modules.Achievements;
using System;
using System.Drawing;
using System.Text;
using System.Xml.Linq;
using UnityEngine;
using UnityEngine.SocialPlatforms.Impl;

namespace ShadowTheHedgehog.Modules
{
    internal static class Tokens
    {
        // Skill names: purple. Doom Mode / Ultimate Life Form parts: red (like the Sasuke mod)
        public const string purple = "#9D6BFF";
        public const string red = "#E8323C";
        public static string Purple(string text) => $"<color={purple}>{text}</color>";
        public static string Red(string text) => $"<color={red}>{text}</color>";

        internal static void AddTokens()
        {
            #region ShadowTheHedgehog

            string prefix = ShadowTheHedgehogPlugin.DEVELOPER_PREFIX + "_SONIC_THE_HEDGEHOG_BODY_";

            string desc =
                "Sonic is a fast melee fighter who specializes in movement and single target damage.<color=#CCD3E0>" +
                Environment.NewLine + Environment.NewLine;
            desc = desc +
                   "< ! > Melee is your go-to tool for just about any situation. Use Sonic's close range attacks for a consistent rush of damage. Use homing attacks to close the gap or quickly take down weak enemies." +
                   Environment.NewLine + Environment.NewLine;
            desc = desc +
                   "< ! > Sonic boom is a fast barrage of projectiles. All charges refill at the same time, so you can quickly keep attacking." +
                   Environment.NewLine + Environment.NewLine;
            desc = desc +
                   "< ! > Boost lets you move significantly faster than normal. Use it to dodge attacks or traverse the map." +
                   Environment.NewLine + Environment.NewLine;
            desc = desc +
                   "< ! > Grand Slam is a powerful attack that closes in on an enemy and does major single target damage." +
                   Environment.NewLine + Environment.NewLine;

            string outro = "..and so he left, racing off to the next adventure.";
            string outroFailure = "..and so he vanished, as quickly as he arrived.";
            //..and so he left, still treading new ground.
            //..and so he left, onwards to new frontiers.
            //..and so he left, looking for the next thrill.
            //..and so he left, racing off to the next adventure.

            //..and so he vanished, a brilliant light within the abyss.
            //..and so he vanished, finishing his last run.
            //..and so he vanished, as quickly as he arrived.

            LanguageAPI.Add(prefix + "NAME", "Shadow");
            LanguageAPI.Add(prefix + "DESCRIPTION", desc);
            LanguageAPI.Add(prefix + "SUBTITLE", "The Ultimate Life Form");

            LanguageAPI.Add(prefix + "LORE", "<style=cMono>UES Planetary Observation Network Logs\nVessel: Contact Light</style>\n\n>Welcome captain. Please enter log id…\n>082303\n\n[LOG 082303]\nSummation: Third observation of unknown organic entity 072391 by PON Control AI.\n[07:32:15:76] - [Satellite M2Y]: high speed mass detected in atmosphere; Rallypoint Epsilon potentially within initial estimated trajectory; issuing intercontinental bombardment warning to Epsilon; time to impact <9.35 seconds.\r\n[07:32:23:22] - [Satellite M2Y]: Trajectory has abruptly shifted 86.7 degrees at speeds exceeding atmospheric re-entry levels; rescinding warning and requesting additional observation; potential enemy aircraft.\n[07:32:34:62] - [Satellite T3I]: Target is moving less than 20 feet above sea level; speed exceeds 19,300 mph.\n[07:32:38:17] - [PON Control]: 072391 suspected; initiating capture protocol; observation drones S2, S6 and BR to convene at attached waypoint; observation drones T2, K3 and AC to pursue and direct target toward waypoint.\n[07:32:38:23] - [Drones AC/BR/K3/S2/S6/T2]: Orders received; moving out.\n[07:33:14:33] - [Drone T2]: Visual established; confirmed 072391; target traveling across the northern ocean’s surface; appears to be running on the water; assuming high-speed formation with K3 and AC; pursuing.\n[07:33:27:86] - [Drone T2]: Target’s speed exceeds onboard thrusters; target approaching limit of camera range.\n[07:33:29:02] - [PON Control]: Override 767 issued; continue pursuit.\n[07:33:31:07] - [Drones AC/K3/T2]: Overclocking thrusters; speed exceeding 19,500 mph.\n[07:33:34:21] - [Drones AC/K3/T2] : WARNING; thrusters overheating - explosion imminent.\n[07:33:40:87] - [Drone T2]: Re-established visual; target appears to be running backwards; target appears to be winking at this unit.\n[07:33:44:43] - [Drone T2]: Massive increase to target’s speed; target exceeding camera range; shockwave incoming. \n[07:33:45:14] - [Drones AC/K3/T2]: WARNING thrusters’ structural integrity compromised; internal combustion detected; losing altitude.\n[07:33:46:14] - [Drones AC/K3/T2]: WARNING waterlogging detected; systems failing.\n[07:33:47:01] -  [AC/K3/T2 LOST]\n[07:33:49:65] - [PON Control]: Target approaching intercept point; speed exceeding 20,000 mph; drones prepare stun field.\n[07:33:51:01] - [Drones BR/S2/S6]: Stun emitters deployed; ready to fire.\n[07:33:53:13] - [PON Control]: Massive increase to target’s speed; tracking lost; estimated time to intercept point <2 seconds; fire stun field.\n[07:33:54:01] - [Drones BR/S2/S6]: ERROR: Stun emitters missing.\n[07:33:55:23] -  [Drone S2] Audio parsed: \"You’re.\"\n[07:33:55:25] -  [S2 LOST]\n[07:33:56:37] -  [Drone BR] Audio parsed: \"Too.\"\n[07:33:56:40] -  [BR LOST]\n[07:33:57:33] -  [Drone S6] Audio parsed: \"Slow.\"\n[07:33:57:36] -  [S6 LOST]\n[07:34:01:02] -  [TARGET LOST]\n\n<style=cMono>[END LOG]</style>\n\n>Officer commentary appended to case file: \"He’s definitely messing with us.\"");
            //lore idea: something about ancients getting scooped up by providence before their planet got blown up, drew chaos emeralds to ror planet

            LanguageAPI.Add(prefix + "OUTRO_FLAVOR", outro);
            LanguageAPI.Add(prefix + "OUTRO_FAILURE", outroFailure);

            #region Skins

            LanguageAPI.Add(prefix + "MASTERY_SKIN_NAME", "Metal");
            LanguageAPI.Add(prefix + "ANOINTED_SKIN_NAME", "Arthur"); // not currently used

            #endregion

            LanguageAPI.Add(prefix + "HOMING_KEYWORD",
                "<style=CKeywordName>Homing</style><style=cSub>Targets the enemy closest to the crosshair, indicated by the blue reticle.</style>");

            #region Primary

            LanguageAPI.Add(prefix + "PRIMARY_MELEE_NAME", Purple("Chaos Snap"));
            string meleeDescription =
                $". Fast melee combo. Aim at a distant enemy to <style=cIsUtility>teleport behind it</style> and strike for <style=cIsDamage>{100f * StaticValues.homingAttackDamageCoefficient}%</style>, <style=cIsUtility>invincible</style> during the strike. <style=cIsDamage>Attack speed</style> adds extra slashes." +
                "";
            LanguageAPI.Add(prefix + "PRIMARY_MELEE_DESCRIPTION", "<style=cIsUtility>Launching</style>"+meleeDescription);

            #endregion

            #region Super Primary

            LanguageAPI.Add(prefix + "SUPER_PRIMARY_MELEE_NAME", HedgehogUtils.Helpers.SuperFormText("Super Melee"));
            LanguageAPI.Add(prefix + "SUPER_PRIMARY_MELEE_DESCRIPTION",
                $"{HedgehogUtils.Helpers.SuperFormText("Launching")}"+meleeDescription +
                $"\n{HedgehogUtils.Helpers.SuperFormText($"Every close range attack fires a projectile dealing {(100f * StaticValues.superMeleeExtraDamagePercent)}% of the attack's damage.")}");

            #endregion

            #region Sonic Boom

            LanguageAPI.Add(prefix + "SECONDARY_CHAOS_SPEAR_NAME", Purple("Chaos Spear"));
            LanguageAPI.Add(prefix + "SECONDARY_CHAOS_SPEAR_DESCRIPTION",
                "<style=cIsDamage>Stunning</style>. Hold to charge up to <style=cIsUtility>3 levels</style>, release to throw <style=cIsUtility>homing</style> spears at every enemy in front of you. Level 3 <style=cIsDamage>shreds armor</style> and uses all 3 charges. <style=cIsDamage>Attack speed</style> adds more spears.");
            LanguageAPI.Add(prefix + "SECONDARY_SONIC_BOOM_NAME", "Sonic Boom");
            LanguageAPI.Add(prefix + "SECONDARY_SONIC_BOOM_DESCRIPTION",
                $"Fire shockwaves dealing <style=cIsDamage>{Modules.StaticValues.sonicBoomCount}x{100f * StaticValues.sonicBoomDamageCoefficient}% damage</style> and reducing <style=cIsDamage>armor</style> by <style=cIsDamage>{Modules.StaticValues.sonicBoomCount}x{StaticValues.sonicBoomDebuffArmorReduction}</style>.");

            #endregion

            #region Super Sonic Boom

            LanguageAPI.Add(prefix + "SUPER_SECONDARY_SONIC_BOOM_NAME", HedgehogUtils.Helpers.SuperFormText("Cross Slash"));
            LanguageAPI.Add(prefix + "SUPER_SECONDARY_SONIC_BOOM_DESCRIPTION",
                $"Fire shockwaves dealing <style=cIsDamage>{Modules.StaticValues.sonicBoomCount}x</style>{HedgehogUtils.Helpers.SuperFormText((100f * StaticValues.superSonicBoomDamageCoefficient).ToString())}<style=cIsDamage>% damage</style> and reducing <style=cIsDamage>armor</style> by <style=cIsDamage>{Modules.StaticValues.sonicBoomCount}x</style>{HedgehogUtils.Helpers.SuperFormText(StaticValues.superSonicBoomDebuffArmorReduction.ToString())}.");

            #endregion

            #region Parry

            LanguageAPI.Add(prefix + "SECONDARY_PARRY_NAME", "Parry");
            string parryOnHitDescription =
                $"Getting hit in this stance will <style=cIsHealing>nullify incoming damage</style>, give +{StaticValues.parryAttackSpeedBuff * 100}% <style=cIsDamage>attack speed</style> and <style=cIsUtility>movement speed</style>, <style=cIsUtility>reduce</style> all other skill cooldowns by <style=cIsUtility>{StaticValues.parryCooldownReduction}s</style>,";
            LanguageAPI.Add(prefix + "SECONDARY_PARRY_DESCRIPTION",
                $"Press or hold to briefly enter the <style=cIsUtility>parry stance</style>. {parryOnHitDescription} and temporarily <style=cIsUtility>replace this skill</style> with a wide <style=cIsUtility>Launching kick attack</style>.");

            #endregion

            #region Follow Up
            LanguageAPI.Add(prefix + "SECONDARY_PARRY_FOLLOW_UP_NAME", "Follow Up");
            LanguageAPI.Add(prefix + "SECONDARY_PARRY_FOLLOW_UP_DESCRIPTION",
                $"Perform a wide kick dealing <style=cIsDamage>{StaticValues.followUpDamageCoefficient * 100f}%</style> and <style=cIsUtility>Launching</style> heavier enemies.");

            #endregion

            #region Super Follow Up
            LanguageAPI.Add(prefix + "SUPER_SECONDARY_PARRY_FOLLOW_UP_NAME", HedgehogUtils.Helpers.SuperFormText("Super Follow Up"));
            LanguageAPI.Add(prefix + "SUPER_SECONDARY_PARRY_FOLLOW_UP_DESCRIPTION",
                $"Perform a wide kick dealing <style=cIsDamage>{StaticValues.followUpDamageCoefficient * 100f}%</style> and {HedgehogUtils.Helpers.SuperFormText("Launching")} heavier enemies.");

            #endregion

            #region Super Parry
            string idwAttackName = $"IDW Attack";
            LanguageAPI.Add(prefix + "SUPER_SECONDARY_PARRY_NAME", HedgehogUtils.Helpers.SuperFormText("Perfect Parry"));
            LanguageAPI.Add(prefix + "SUPER_SECONDARY_PARRY_DESCRIPTION",
                $"{HedgehogUtils.Helpers.SuperFormText("Very briefly")} enter the <style=cIsUtility>parry stance</style>. {parryOnHitDescription} {HedgehogUtils.Helpers.SuperFormText($"reduce all nearby enemies' attack speed and movement speed by {(1 / StaticValues.superParryAttackSpeedDebuff) * 100}%, reduce armor by {StaticValues.superParryArmorDebuff}, and replace this skill with \"{idwAttackName}\" which deals damage in an area around the targeted enemy. \n\nThis can only be triggered once.")}");

            #endregion

            #region IDW Attack
            LanguageAPI.Add(prefix + "SUPER_SECONDARY_IDW_ATTACK_NAME", $"{HedgehogUtils.Helpers.SuperFormText(idwAttackName)}");
            LanguageAPI.Add(prefix + "SUPER_SECONDARY_IDW_ATTACK_DESCRIPTION",
                $"<style=cIsUtility>Homing</style>. With an incredible display of speed, repeatedly deal <style=cIsDamage>{StaticValues.idwAttackDamageCoefficient * 100f}% damage</style> in a large area around the targeted enemy. \n\n{HedgehogUtils.Helpers.SuperFormText("This can only be triggered once")}");

            #endregion

            #region Boost

            LanguageAPI.Add(prefix + "UTILITY_BOOST_NAME", Purple("Chaos Boost"));
            string boostDescription =
                "Spend boost meter to <style=cIsUtility>run faster</style>; more speed means a bigger meter. In the air: <style=cIsUtility>Chaos Control</style>, teleport ahead <style=cIsUtility>invincible</style> and keep your momentum.";
            LanguageAPI.Add(prefix + "UTILITY_BOOST_DESCRIPTION", boostDescription);

            #endregion

            #region Scepter Boost

            LanguageAPI.Add(prefix + "SCEPTER_UTILITY_BOOST_NAME", $"Thunderous Boost");
            string scepterBoostDescription = Helpers.ScepterDescription(
                $"Run into enemies to deal {StaticValues.scepterBoostDamageCoefficient * 100f}% damage and launch them. Damage increases based on your movement speed.");
            LanguageAPI.Add(prefix + "SCEPTER_UTILITY_BOOST_DESCRIPTION", boostDescription + scepterBoostDescription);

            #endregion

            #region Super Boost

            LanguageAPI.Add(prefix + "SUPER_UTILITY_BOOST_NAME", HedgehogUtils.Helpers.SuperFormText("Super Boost"));
            string superBoostDescription =
                $"<style=cIsUtility>Move {HedgehogUtils.Helpers.SuperFormText((100f * StaticValues.superBoostListedSpeedCoefficient).ToString())}% faster</style> than normal.";
            LanguageAPI.Add(prefix + "SUPER_UTILITY_BOOST_DESCRIPTION", superBoostDescription);

            #endregion

            #region Super Scepter Boost

            LanguageAPI.Add(prefix + "SUPER_SCEPTER_UTILITY_BOOST_NAME", HedgehogUtils.Helpers.SuperFormText("Super Thunderous Boost"));
            LanguageAPI.Add(prefix + "SUPER_SCEPTER_UTILITY_BOOST_DESCRIPTION",
                superBoostDescription + scepterBoostDescription);

            #endregion

            #region Special

            LanguageAPI.Add(prefix + "PASSIVE_NAME", Purple("Chaos Energy"));
            LanguageAPI.Add(prefix + "PASSIVE_DESCRIPTION",
                "Hits and kills <style=cIsUtility>refill your boost meter</style>. Build speed running downhill. " +
                "Dealing damage fills the <style=cIsDamage>Limiter Gauge</style> for the <style=cIsDamage>Ultimate Life Form</style> [X].");
            LanguageAPI.Add(prefix + "SPECIAL_CHAOS_POWER_NAME", Purple("Chaos Power"));
            LanguageAPI.Add(prefix + "SPECIAL_CHAOS_POWER_DESCRIPTION",
                $"<style=cIsUtility>Tap</style>: " + Red("Doom Mode") + $" for {SkillStates.ChaosPower.chaosModeDuration:0}s (+{SkillStates.ChaosPower.chaosModeDurationPerLevel}s per level). <style=cIsDamage>Damage, attack speed, speed, armor, regen and lifesteal</style> that grow with your level and items. " +
                "Chaos Spear becomes " + Red("Doom Spear") + ", Chaos Snap teleports <style=cIsUtility>instantly</style> and Chaos Boost gets <style=cIsUtility>twice the teleports</style>. " +
                $"<style=cIsUtility>Hold</style> for <style=cIsUtility>Chaos Control</style> ({SkillStates.ChaosPower.chaosControlHoldTime:0}s) or <style=cIsDamage>Chaos Blast</style> ({SkillStates.ChaosPower.chaosBlastHoldTime:0}s), taking <style=cIsUtility>less damage</style> while you hold.");

            // Character select: the Ultimate Life Form section under the main skills (Modules/SkillList.cs)
            LanguageAPI.Add(prefix + "LIST_ULTIMATE_NAME", Red("Ultimate Life Form"));
            LanguageAPI.Add(prefix + "LIST_ULTIMATE_DESCRIPTION",
                $"From <style=cIsDamage>{Components.ShadowPowerController.minGaugeToActivate}%</style> of the Limiter Gauge, which fills as you deal damage. Take your inhibitor rings off: " +
                $"all of Doom Mode's powers, <style=cIsDamage>{(Components.ShadowPowerController.ultimateMultiplier - 1f) * 100f:0}% stronger</style>. Kills refill the gauge, Chaos Spear charges <style=cIsUtility>twice as fast</style> and <style=cIsUtility>pierces</style>, and Chaos Power charges in half the time. " +
                $"The gauge drains, <style=cIsUtility>slower every level</style>. Run it dry and you're <style=cIsHealth>exhausted for {Components.ShadowPowerController.exhaustedDuration:0}s</style>.");
            LanguageAPI.Add(prefix + "LIST_DOOM_SPEAR_NAME", Red("Doom Spear"));
            LanguageAPI.Add(prefix + "LIST_DOOM_SPEAR_DESCRIPTION",
                $"Chaos Spear in Doom Mode. Spears hit <style=cIsDamage>{(SkillStates.ChaosSpear.doomSpearDamageMultiplier - 1f) * 100f:0}% harder</style> and every hit adds a <style=cIsDamage>Doom mark</style> and <style=cIsHealing>heals you</style>. " +
                $"At <style=cIsDamage>{DoomPowers.marksToBurst} marks</style> the enemy bursts for <style=cIsDamage>{DoomPowers.burstMaxHealthFraction * 100f:0}% of its max health</style> (bosses {DoomPowers.burstBossMaxHealthFraction * 100f:0}%). A marked enemy that dies <style=cIsDamage>spreads its marks</style>.");
            LanguageAPI.Add(prefix + "LIST_CHAOS_CONTROL_NAME", "<color=#5AFF7A>Chaos Control</color>");
            LanguageAPI.Add(prefix + "LIST_CHAOS_CONTROL_DESCRIPTION",
                $"Hold Chaos Power for <style=cIsUtility>{SkillStates.ChaosPower.chaosControlHoldTime:0}s</style> ({SkillStates.ChaosPower.limiterControlHoldTime}s with limiters off). <style=cIsUtility>Time slows</style> for {SkillStates.ChaosPower.chaosControlDuration:0}s: " +
                $"enemies within {SkillStates.ChaosPower.chaosControlRange:0}m slow down step by step, up to <style=cIsUtility>{SkillStates.ChaosPower.slowStageAmounts[SkillStates.ChaosPower.slowStageAmounts.Length - 1] * 100f:0}%</style>, and projectiles in the air crawl at {SkillStates.ChaosPower.projectileSlowMultiplier * 100f:0}% speed.");
            LanguageAPI.Add(prefix + "LIST_CHAOS_BLAST_NAME", Red("Chaos Blast"));
            LanguageAPI.Add(prefix + "LIST_CHAOS_BLAST_DESCRIPTION",
                $"Hold Chaos Power for <style=cIsUtility>{SkillStates.ChaosPower.chaosBlastHoldTime:0}s</style> ({SkillStates.ChaosPower.limiterBlastHoldTime}s with limiters off). A <style=cIsDamage>huge explosion</style> of {SkillStates.ChaosPower.blastRadius:0}m that grows every level: " +
                $"<style=cIsDamage>{SkillStates.ChaosBlastDetonate.tickMinDamage * 100f:0}-{SkillStates.ChaosBlastDetonate.tickMaxDamage * 100f:0}%</style> bursts for {SkillStates.ChaosBlastDetonate.tickPhaseDuration:0}s, then a final <style=cIsDamage>{SkillStates.ChaosPower.blastMinDamage * 100f:0}-{SkillStates.ChaosPower.blastMaxDamage * 100f:0}%</style>; the fuller your boost meter, the harder it hits. " +
                Red("Doom Blast") + $": tentacles <style=cIsUtility>drag enemies in</style> and every hit adds Doom marks. Ultimate Life Form: <style=cIsDamage>{(SkillStates.ChaosPower.doomRadiusMultiplier - 1f) * 100f:0}% bigger</style>.");
            LanguageAPI.Add(prefix + "SPECIAL_GRAND_SLAM_NAME", "Grand Slam");
            string grandSlamDescription =
                $"<style=cIsUtility>Homing</style>. Dash forward into an enemy to attack with <style=cIsDamage>{100f * StaticValues.grandSlamSpinDamageCoefficient}% damage</style> repeatedly before unleashing a powerful attack from above dealing <style=cIsDamage>{100f * StaticValues.grandSlamFinalDamageCoefficient}% damage</style>";
            LanguageAPI.Add(prefix + "SPECIAL_GRAND_SLAM_DESCRIPTION", grandSlamDescription + " and <style=cIsUtility>Launching</style> enemies.");

            #endregion

            #region Super Special

            LanguageAPI.Add(prefix + "SUPER_SPECIAL_GRAND_SLAM_NAME", HedgehogUtils.Helpers.SuperFormText("Super Grand Slam"));
            LanguageAPI.Add(prefix + "SUPER_SPECIAL_GRAND_SLAM_DESCRIPTION",
                grandSlamDescription +
                $" and {HedgehogUtils.Helpers.SuperFormText("Launching")} enemies.\n{HedgehogUtils.Helpers.SuperFormText($"Create afterimages that rain down from the sky dealing {100f * (Modules.StaticValues.superGrandSlamDOTDamage * 3)}% damage per second.")}");

            #endregion

            #region Cyloop
            // Achievement ideas:
            // Defeat 4 mountain shrines in one run (reference to the 4 titans) "Tearing down walls" "Tall as titans"
            // Enter A Moment, Whole or the Neural Sanctum "Walls Between Dimensions"
            // Complete Void Fields "Break Free" "Tearing down walls"
            LanguageAPI.Add(prefix + "SPECIAL_CYLOOP_NAME", "Cyloop");
            LanguageAPI.Add(prefix + "SPECIAL_CYLOOP_DESCRIPTION", $"Leave a trail behind you. Create a <style=cIsUtility>closed shape</style> and release to deal <style=cIsDamage>{StaticValues.cyloopDamageCoefficient * 100f}% damage</style> and <style=cIsUtility>Constrict</style> enemies inside. Cyloop again to <style=cIsUtility>Launch</style> them downwards for <style=cIsDamage>{StaticValues.cyloopDoubleDamageCoefficient * 100f}% damage</style>. Use your primary skill to perform a <style=cIsUtility>homing Quick Cyloop</style>.");
            LanguageAPI.Add(prefix + "CYLOOP_KEYWORD",
                $"<style=CKeywordName>Constrict</style><style=cSub>Immobilize and hold the enemy in the air. Increase damage taken from <style=cIsUtility>skills</style> by <style=cIsDamage>{StaticValues.cyloopConstrictSkillDamageMultiplier * 100f}%</style>.</style>");

            LanguageAPI.Add(prefix + "SPECIAL_QUICK_CYLOOP_NAME", "Quick Cyloop");
            LanguageAPI.Add(prefix + "SPECIAL_QUICK_CYLOOP_DESCRIPTION", $"Dash forward into an enemy and quickly Cyloop them.");

            LanguageAPI.Add(prefix + "SUPER_SPECIAL_CYLOOP_NAME", HedgehogUtils.Helpers.SuperFormText("Super Cyloop"));
            LanguageAPI.Add(prefix + "SUPER_SPECIAL_CYLOOP_DESCRIPTION", $"Leave a trail behind you. Create a <style=cIsUtility>closed shape</style> and release to deal <style=cIsDamage>{StaticValues.cyloopDamageCoefficient * 100f}% damage</style> and {HedgehogUtils.Helpers.SuperFormText("Constrict")} enemies inside. Cyloop again to <style=cIsUtility>Launch</style> them downwards for {HedgehogUtils.Helpers.SuperFormText((StaticValues.superCyloopDoubleDamageCoefficient * 100f).ToString())}<style=cIsDamage>% damage</style>. Use your primary skill to perform a <style=cIsUtility>homing Super Quick Cyloop</style>.");
            LanguageAPI.Add(prefix + "SUPER_SPECIAL_QUICK_CYLOOP_NAME", HedgehogUtils.Helpers.SuperFormText("Super Quick Cyloop"));
            LanguageAPI.Add(prefix + "SUPER_SPECIAL_QUICK_CYLOOP_DESCRIPTION", $"Dash forward into an enemy and quickly {HedgehogUtils.Helpers.SuperFormText("Super Cyloop")} them.");
            #endregion

            #region Voicelines
            LanguageAPI.Add(prefix + "VOICELINES_ENABLE_DESCRIPTION", $"Voicelines recorded by <style=cIsUtility>Jehtt</style>.");
            #endregion

            #region Achievements

            LanguageAPI.Add("ACHIEVEMENT_" + ShadowTheHedgehogPlugin.DEVELOPER_PREFIX + "SONICMASTERYUNLOCKABLE_NAME", 
                "Sonic: Mastery");
            LanguageAPI.Add("ACHIEVEMENT_" + ShadowTheHedgehogPlugin.DEVELOPER_PREFIX + "SONICMASTERYUNLOCKABLE_DESCRIPTION",
                "As Sonic, beat the game or obliterate on Monsoon.");

            LanguageAPI.Add("ACHIEVEMENT_" + SonicGrandMasteryAchievement.identifier + "_NAME",
                "Sonic: Grand Mastery");
            LanguageAPI.Add("ACHIEVEMENT_" + SonicGrandMasteryAchievement.identifier + "_DESCRIPTION",
                "As Sonic, beat the game or obliterate on Typhoon or Eclipse.");

            LanguageAPI.Add("ACHIEVEMENT_" + SonicMeridianEventTriggerAchievement.identifier + "_NAME",
                "Sonic: Cleared Prime Meridian");
            LanguageAPI.Add("ACHIEVEMENT_" + SonicMeridianEventTriggerAchievement.identifier + "_DESCRIPTION",
                "As Sonic, complete the Event on Prime Meridian.");

            LanguageAPI.Add("ACHIEVEMENT_" + SonicDecompileAchievement.identifier + "_NAME",
                "Sonic: Accept and Decompile");
            LanguageAPI.Add("ACHIEVEMENT_" + SonicDecompileAchievement.identifier + "_DESCRIPTION",
                "As Sonic, accept the offering of the Collective.");

            LanguageAPI.Add("ACHIEVEMENT_" + SonicPurgeAchievement.identifier + "_NAME",
                "Sonic: Purge");
            LanguageAPI.Add("ACHIEVEMENT_" + SonicPurgeAchievement.identifier + "_DESCRIPTION",
                "As Sonic, reject the offering of the Collective.");

            LanguageAPI.Add("ACHIEVEMENT_" + SonicClearGameHexesAchievement.identifier + "_NAME",
                "Sonic: Against All Odds");
            LanguageAPI.Add("ACHIEVEMENT_" + SonicClearGameHexesAchievement.identifier + "_DESCRIPTION",
                "As Sonic, complete a run while holding 10 Hexes.");

            LanguageAPI.Add("ACHIEVEMENT_" + SonicClearUltimaAchievement.identifier + "_NAME",
                "Sonic: Memento Mori");
            LanguageAPI.Add("ACHIEVEMENT_" + SonicClearUltimaAchievement.identifier + "_DESCRIPTION",
                "As Sonic, defeat what lies beyond the door of Soulbound Threshold.");

            LanguageAPI.Add("ACHIEVEMENT_" + SonicClearChampRushAchievement.identifier + "_NAME",
                "Sonic: Dying to Meet You");
            LanguageAPI.Add("ACHIEVEMENT_" + SonicClearChampRushAchievement.identifier + "_DESCRIPTION",
                "As Sonic, complete Soulbound Threshold before the 4th Teleporter event.");

            LanguageAPI.Add("ACHIEVEMENT_" + ShadowTheHedgehogPlugin.DEVELOPER_PREFIX + "SONICPARRYUNLOCKABLE_NAME",
                "Sonic: Spinning Upside Down");
            LanguageAPI.Add("ACHIEVEMENT_" + ShadowTheHedgehogPlugin.DEVELOPER_PREFIX + "SONICPARRYUNLOCKABLE_DESCRIPTION",
                $"As Sonic, hit {Achievements.SonicHomingAttackAirborneAchievement.countRequired} different enemies with the homing attack without touching the ground.");

            /*LanguageAPI.Add("ACHIEVEMENT_" + SonicDieAchievement.identifier + "_NAME",
                "Sonic: The Murder of...");
            LanguageAPI.Add("ACHIEVEMENT_" + SonicDieAchievement.identifier + "_DESCRIPTION",
                "As Sonic, be murdered.");*/

            LanguageAPI.Add("ACHIEVEMENT_" + SonicMountainShrinesAchievement.identifier + "_NAME",
                "Sonic: Tearing Down Titans");
            LanguageAPI.Add("ACHIEVEMENT_" + SonicMountainShrinesAchievement.identifier + "_DESCRIPTION",
                $"As Sonic, complete {SonicMountainShrinesAchievement.requiredMountainShrines} total Shrines of the Mountain.");

            #endregion

            #endregion
        }
    }
}