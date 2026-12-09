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
                "The Ultimate Life Form. Shadow fights up close, teleports behind anything that runs, and gets stronger the longer he stays in the fight. " +
                "Keep the pressure on and you'll be able to take off your rings.<color=#CCD3E0>" +
                Environment.NewLine + Environment.NewLine;
            desc = desc +
                   "< ! > Chaos Snap is your main attack. Aim at a far enemy to appear behind it; nothing can hit you during the strike." +
                   Environment.NewLine + Environment.NewLine;
            desc = desc +
                   "< ! > Charge Chaos Spear fully against big targets: level 3 shreds their armor for everyone." +
                   Environment.NewLine + Environment.NewLine;
            desc = desc +
                   "< ! > Chaos Boost in the air teleports you forward and keeps your speed. It's your dodge, too." +
                   Environment.NewLine + Environment.NewLine;
            desc = desc +
                   "< ! > Chaos Power: a quick tap is Doom Mode. Hold until the screen flashes green and let go to slow time down. Keep holding and Chaos Blast goes off, stronger the fuller your boost meter is." +
                   Environment.NewLine + Environment.NewLine;
            desc = desc +
                   "< ! > Every hit fills the Limiter Gauge. Once it's a quarter full, take off your inhibitor rings to become the Ultimate Life Form, but don't let it run dry mid-fight." +
                   Environment.NewLine + Environment.NewLine;

            string outro = "..and so he left, the Ultimate Life Form, alone as always.";
            string outroFailure = "..and so he vanished, his limiters spent at last.";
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

            LanguageAPI.Add(prefix + "LORE", "<style=cMono>UES Planetary Observation Network Logs\nVessel: Contact Light</style>\n\n>Welcome captain. Please enter log id…\n>091105\n\n[LOG 091105]\nSummation: First observation of unknown organic entity 050405 by PON Control AI.\n[02:14:07:12] - [Satellite M2Y]: Unidentified energy surge detected; signature resembles no known element; source: a small bipedal lifeform, black with red markings.\n[02:14:09:40] - [Satellite M2Y]: Entity has displaced 300 meters with no recorded travel time; recalibrating sensors.\n[02:14:15:02] - [PON Control]: Recalibration complete; sensors nominal; displacement confirmed. Dispatching observation drones K1 and K4.\n[02:15:31:88] - [Drone K1]: Visual established; entity wears four golden rings, two at the wrists, two at the ankles; rings appear to suppress the energy surge.\n[02:15:33:10] - [Drone K1]: Entity is looking at this unit.\n[02:15:33:11] - [Drone K1] Audio parsed: \"Chaos...\"\n[02:15:33:11] - [Drone K4]: WARNING: local time flow reading 0.2x; all systems slowed.\n[02:15:33:12] - [Drone K1] Audio parsed: \"...Control.\"\n[02:15:33:12] - [K1/K4 LOST]\n[02:16:02:45] - [Satellite M2Y]: Rings removed; energy readings exceed sensor limits.\n[02:16:02:46] - [TARGET LOST]\n\n<style=cMono>[END LOG]</style>\n\n>Officer commentary appended to case file: \"Whatever he is, he is not here to make friends.\"");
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
                "<style=cIsUtility>Hold</style> until the screen <style=cIsUtility>flashes green</style> and let go for <style=cIsUtility>Chaos Control</style>. Keep holding and <style=cIsDamage>Chaos Blast</style> goes off by itself. You take <style=cIsUtility>less damage</style> while you hold.");

            // Character select: the Ultimate Life Form section under the main skills (Modules/SkillList.cs)
            LanguageAPI.Add(prefix + "LIST_SUPER_NAME", "<color=#FF8C5A>Super Shadow</color>");
            LanguageAPI.Add(prefix + "LIST_SUPER_DESCRIPTION",
                "With the <style=cIsUtility>Chaos Emerald</style> artifact: gather all 7 emeralds and press the Super form key (G). " +
                $"Stronger than any Super form: the <style=cIsDamage>Ultimate Life Form's power built in</style> plus extra damage, attack speed, speed and crit. <style=cIsHealth>No Doom Mode or Ultimate Life Form while Super.</style> " +
                $"Every melee hit throws <style=cIsDamage>{SuperShadow.spearsPerHit} red-orange Super Spears</style> at nearby enemies. Chaos Control turns <style=cIsDamage>golden</style>: slowed enemies take <style=cIsDamage>+{SuperShadow.goldenTimeDamageBonus * 100f:0}% damage</style>. " +
                $"Chaos Blast becomes the <style=cIsDamage>Super Chaos Blast</style>: {SkillStates.SuperChaosBlast.chargeTime:0}s of warning, then <style=cIsDamage>{SkillStates.SuperChaosBlast.damageCoefficient * 100f:0}%</style> to everything in {SkillStates.SuperChaosBlast.radius:0}m. " +
                $"It <style=cIsHealth>ends your Super form</style> and for {SuperShadow.spentDuration:0}s you're <style=cIsHealth>{SuperShadow.spentSlow * 100f:0}% slower, take {SuperShadow.spentDamageTaken * 100f:0}% more damage and can't use Chaos skills</style>.");
            LanguageAPI.Add(prefix + "LOADOUT_LIMITER", "Limiter");   // loadout row title (Primary / Secondary / ... / Limiter)
            LanguageAPI.Add(prefix + "LIST_ULTIMATE_NAME", Red("Ultimate Life Form"));
            LanguageAPI.Add(prefix + "LIST_ULTIMATE_DESCRIPTION",
                $"From <style=cIsDamage>{Components.ShadowPowerController.minGaugeToActivate}%</style> of the Limiter Gauge, which fills as you deal damage. Take your inhibitor rings off: " +
                $"all of Doom Mode's powers, <style=cIsDamage>{(Components.ShadowPowerController.ultimateMultiplier - 1f) * 100f:0}% stronger</style>. Kills refill the gauge, Chaos Spear charges <style=cIsUtility>twice as fast</style> and <style=cIsUtility>pierces</style>, and Chaos Power charges in half the time. " +
                $"The gauge drains, <style=cIsUtility>slower every level</style>. Run it dry and you're <style=cIsHealth>exhausted for {Components.ShadowPowerController.exhaustedDuration:0}s</style>.");
            LanguageAPI.Add(prefix + "LIST_DOOM_SPEAR_NAME", Red("Doom Spear"));
            LanguageAPI.Add(prefix + "LIST_DOOM_SPEAR_DESCRIPTION",
                $"Chaos Spear in Doom Mode. Orange spears with a dark trail that hit <style=cIsDamage>{(SkillStates.ChaosSpear.doomSpearDamageMultiplier - 1f) * 100f:0}% harder</style> and every hit adds a <style=cIsDamage>Doom mark</style> and <style=cIsHealing>heals you</style>. " +
                $"At <style=cIsDamage>{DoomPowers.marksToBurst} marks</style> the enemy bursts for <style=cIsDamage>{DoomPowers.burstMaxHealthFraction * 100f:0}% of its max health</style> (bosses {DoomPowers.burstBossMaxHealthFraction * 100f:0}%). A marked enemy that dies <style=cIsDamage>spreads its marks</style>.");
            LanguageAPI.Add(prefix + "LIST_CHAOS_CONTROL_NAME", "<color=#5AFF7A>Chaos Control</color>");
            LanguageAPI.Add(prefix + "LIST_CHAOS_CONTROL_DESCRIPTION",
                $"Hold Chaos Power until the screen <style=cIsUtility>flashes green</style> ({SkillStates.ChaosPower.chaosControlHoldTime:0}s, {SkillStates.ChaosPower.limiterControlHoldTime}s with limiters off), then let go. <style=cIsUtility>Time slows</style> for {SkillStates.ChaosPower.chaosControlDuration:0}s: " +
                $"enemies within {SkillStates.ChaosPower.chaosControlRange:0}m slow down step by step, up to <style=cIsUtility>{SkillStates.ChaosPower.slowStageAmounts[SkillStates.ChaosPower.slowStageAmounts.Length - 1] * 100f:0}%</style>, and projectiles in the air crawl at {SkillStates.ChaosPower.projectileSlowMultiplier * 100f:0}% speed.");
            LanguageAPI.Add(prefix + "LIST_CHAOS_BLAST_NAME", Red("Chaos Blast"));
            LanguageAPI.Add(prefix + "LIST_CHAOS_BLAST_DESCRIPTION",
                $"Keep holding Chaos Power past Chaos Control and it <style=cIsDamage>goes off by itself</style> ({SkillStates.ChaosPower.chaosBlastHoldTime:0}s, {SkillStates.ChaosPower.limiterBlastHoldTime}s with limiters off). A <style=cIsDamage>huge explosion</style> of {SkillStates.ChaosPower.blastRadius:0}m that grows every level: " +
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
                "Shadow: Mastery");
            LanguageAPI.Add("ACHIEVEMENT_" + ShadowTheHedgehogPlugin.DEVELOPER_PREFIX + "SONICMASTERYUNLOCKABLE_DESCRIPTION",
                "As Shadow, beat the game or obliterate on Monsoon.");

            LanguageAPI.Add("ACHIEVEMENT_" + SonicGrandMasteryAchievement.identifier + "_NAME",
                "Shadow: Grand Mastery");
            LanguageAPI.Add("ACHIEVEMENT_" + SonicGrandMasteryAchievement.identifier + "_DESCRIPTION",
                "As Shadow, beat the game or obliterate on Typhoon or Eclipse.");

            LanguageAPI.Add("ACHIEVEMENT_" + SonicMeridianEventTriggerAchievement.identifier + "_NAME",
                "Shadow: Cleared Prime Meridian");
            LanguageAPI.Add("ACHIEVEMENT_" + SonicMeridianEventTriggerAchievement.identifier + "_DESCRIPTION",
                "As Shadow, complete the Event on Prime Meridian.");

            LanguageAPI.Add("ACHIEVEMENT_" + SonicDecompileAchievement.identifier + "_NAME",
                "Shadow: Accept and Decompile");
            LanguageAPI.Add("ACHIEVEMENT_" + SonicDecompileAchievement.identifier + "_DESCRIPTION",
                "As Shadow, accept the offering of the Collective.");

            LanguageAPI.Add("ACHIEVEMENT_" + SonicPurgeAchievement.identifier + "_NAME",
                "Shadow: Purge");
            LanguageAPI.Add("ACHIEVEMENT_" + SonicPurgeAchievement.identifier + "_DESCRIPTION",
                "As Shadow, reject the offering of the Collective.");

            LanguageAPI.Add("ACHIEVEMENT_" + SonicClearGameHexesAchievement.identifier + "_NAME",
                "Shadow: Against All Odds");
            LanguageAPI.Add("ACHIEVEMENT_" + SonicClearGameHexesAchievement.identifier + "_DESCRIPTION",
                "As Shadow, complete a run while holding 10 Hexes.");

            LanguageAPI.Add("ACHIEVEMENT_" + SonicClearUltimaAchievement.identifier + "_NAME",
                "Shadow: Memento Mori");
            LanguageAPI.Add("ACHIEVEMENT_" + SonicClearUltimaAchievement.identifier + "_DESCRIPTION",
                "As Shadow, defeat what lies beyond the door of Soulbound Threshold.");

            LanguageAPI.Add("ACHIEVEMENT_" + SonicClearChampRushAchievement.identifier + "_NAME",
                "Shadow: Dying to Meet You");
            LanguageAPI.Add("ACHIEVEMENT_" + SonicClearChampRushAchievement.identifier + "_DESCRIPTION",
                "As Shadow, complete Soulbound Threshold before the 4th Teleporter event.");

            LanguageAPI.Add("ACHIEVEMENT_" + ShadowTheHedgehogPlugin.DEVELOPER_PREFIX + "SONICPARRYUNLOCKABLE_NAME",
                "Shadow: Spinning Upside Down");
            LanguageAPI.Add("ACHIEVEMENT_" + ShadowTheHedgehogPlugin.DEVELOPER_PREFIX + "SONICPARRYUNLOCKABLE_DESCRIPTION",
                $"As Shadow, hit {Achievements.SonicHomingAttackAirborneAchievement.countRequired} different enemies with the homing attack without touching the ground.");

            /*LanguageAPI.Add("ACHIEVEMENT_" + SonicDieAchievement.identifier + "_NAME",
                "Shadow: The Murder of...");
            LanguageAPI.Add("ACHIEVEMENT_" + SonicDieAchievement.identifier + "_DESCRIPTION",
                "As Shadow, be murdered.");*/

            LanguageAPI.Add("ACHIEVEMENT_" + SonicMountainShrinesAchievement.identifier + "_NAME",
                "Shadow: Tearing Down Titans");
            LanguageAPI.Add("ACHIEVEMENT_" + SonicMountainShrinesAchievement.identifier + "_DESCRIPTION",
                $"As Shadow, complete {SonicMountainShrinesAchievement.requiredMountainShrines} total Shrines of the Mountain.");

            #endregion

            #endregion
        }
    }
}