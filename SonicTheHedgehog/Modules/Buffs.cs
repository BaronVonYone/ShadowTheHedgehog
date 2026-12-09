using RoR2;
using ShadowTheHedgehog.Modules.Survivors;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace ShadowTheHedgehog.Modules
{
    public static class Buffs
    {
        // armor buff gained during roll
        internal static BuffDef boostBuff;
        internal static BuffDef chaosModeBuff;
        internal static BuffDef chaosSpearArmorShred;
        internal static BuffDef limiterBuff;
        internal static BuffDef doomMarkBuff;
        internal static BuffDef limiterGaugeBuff;
        internal static BuffDef limiterExhaustedDebuff;
        internal static BuffDef limiterCooldownDebuff;
        internal static BuffDef ultimateTiredDebuff; // a few seconds after the Ultimate Life Form ends: no Chaos skills, air dash only
        internal static BuffDef chaosChargeBuff;
        internal static BuffDef blastChargeBuff; // while a Chaos Blast charges: extra armor on top of chaosChargeBuff
        internal static BuffDef chaosControlBuff;
        internal static BuffDef chaosControlSlowDebuff;
        internal static BuffDef superSpentDebuff;   // after Super Chaos Blast: slower, takes more damage, no Chaos skills
        internal static BuffDef goldenTimeDebuff;   // golden Chaos Control (Super): takes more damage
        internal static BuffDef superBoostBuff;
        internal static BuffDef ballBuff;
        internal static BuffDef parryBuff;
        internal static BuffDef superParryDebuff;
        internal static BuffDef grandSlamJuggleDebuff;
        internal static BuffDef sonicBoomDebuff;
        internal static BuffDef crossSlashDebuff;
        internal static BuffDef cyloopDebuff;
        internal static BuffDef superCyloopDebuff;

        internal static void RegisterBuffs()
        {
            limiterBuff = AddNewBuff("bdShadowLimiterRelease",
                LegacyResourcesAPI.Load<BuffDef>("BuffDefs/FullCrit").iconSprite,
                new Color(1f, 0.85f, 0.1f), false, false);
            // The limiter gauge: its stack count (0-100) is the gauge, shown as the number on the icon
            limiterGaugeBuff = AddNewBuff("bdShadowLimiterGauge",
                LegacyResourcesAPI.Load<BuffDef>("BuffDefs/FullCrit").iconSprite,
                new Color(0.6f, 0.6f, 0.6f), true, false, true); // hidden: shown as the gauge bar instead
            limiterExhaustedDebuff = AddNewBuff("bdShadowLimiterExhausted",
                LegacyResourcesAPI.Load<BuffDef>("BuffDefs/Slow50").iconSprite,
                new Color(0.4f, 0.4f, 0.4f), false, true);
            limiterCooldownDebuff = AddNewBuff("bdShadowLimiterCooldown",
                LegacyResourcesAPI.Load<BuffDef>("BuffDefs/FullCrit").iconSprite,
                new Color(0.35f, 0.35f, 0.35f), false, true); // Ultimate Life Form recharging
            ultimateTiredDebuff = AddNewBuff("bdShadowUltimateTired",
                LegacyResourcesAPI.Load<BuffDef>("BuffDefs/Slow50").iconSprite,
                new Color(0.45f, 0.6f, 0.85f), false, true); // tired after the Ultimate Life Form
            chaosSpearArmorShred = AddNewBuff("bdShadowChaosSpearShred",
                LegacyResourcesAPI.Load<BuffDef>("BuffDefs/Pulverized").iconSprite,
                new Color(1f, 0.85f, 0.2f), true, true);
            doomMarkBuff = AddNewBuff("bdShadowDoomMark",
                LegacyResourcesAPI.Load<BuffDef>("BuffDefs/Pulverized").iconSprite,
                new Color(0.55f, 0.02f, 0.05f), true, true);
            chaosModeBuff = AddNewBuff("bdShadowChaosMode",
                LegacyResourcesAPI.Load<BuffDef>("BuffDefs/WarCryBuff").iconSprite,
                new Color(1f, 0.15f, 0.15f), false, false);
            chaosChargeBuff = AddNewBuff("bdShadowChaosCharge",
                LegacyResourcesAPI.Load<BuffDef>("BuffDefs/ArmorBoost").iconSprite,
                new Color(1f, 0.15f, 0.15f), false, false);
            blastChargeBuff = AddNewBuff("bdShadowBlastCharge",
                LegacyResourcesAPI.Load<BuffDef>("BuffDefs/ArmorBoost").iconSprite,
                new Color(1f, 0.6f, 0.15f), false, false);
            chaosControlBuff = AddNewBuff("bdShadowChaosControl",
                LegacyResourcesAPI.Load<BuffDef>("BuffDefs/HiddenInvincibility").iconSprite,
                new Color(0.6f, 0.9f, 1f), false, false);
            chaosControlSlowDebuff = AddNewBuff("bdShadowChaosControlSlow",
                LegacyResourcesAPI.Load<BuffDef>("BuffDefs/Slow80").iconSprite,
                new Color(0.4f, 1f, 0.5f), true, true);   // stacks = how far time has slowed
            superSpentDebuff = AddNewBuff("bdShadowSuperSpent",
                LegacyResourcesAPI.Load<BuffDef>("BuffDefs/Slow50").iconSprite,
                new Color(1f, 0.55f, 0.2f), false, true);
            goldenTimeDebuff = AddNewBuff("bdShadowGoldenTime",
                LegacyResourcesAPI.Load<BuffDef>("BuffDefs/DeathMark").iconSprite,
                new Color(1f, 0.8f, 0.25f), false, true);
            boostBuff = AddNewBuff("bdShadowSonicBoost",
                LegacyResourcesAPI.Load<BuffDef>("BuffDefs/CloakSpeed").iconSprite,
                ShadowTheHedgehogCharacter.sonicColor2, 
                false, 
                false);
            superBoostBuff = AddNewBuff("bdShadowSuperSonicBoost",
                LegacyResourcesAPI.Load<BuffDef>("BuffDefs/CloakSpeed").iconSprite,
                new Color(1f, 0.9f, 0),
                false,
                false);
            ballBuff = AddNewBuff("bdShadowSonicBallArmor",
                //LegacyResourcesAPI.Load<BuffDef>("BuffDefs/HiddenInvincibility").iconSprite,
                HedgehogUtils.Assets.mainAssetBundle.LoadAsset<Sprite>("texBallBuffIcon"),
                ShadowTheHedgehogCharacter.sonicColor,
                false,
                false);
            parryBuff = AddNewBuff("bdShadowSonicParry",
                Assets.mainAssetBundle.LoadAsset<Sprite>("texParryBuffIcon"),
                ShadowTheHedgehogCharacter.sonicColor2,
                false,
                false);
            superParryDebuff = AddNewBuff("bdShadowSonicSuperParryDebuff",
                Assets.mainAssetBundle.LoadAsset<Sprite>("texSuperParryDebuffIcon"),
                new Color(1f, 0.9f, 0.2f),
                false,
                true);
            grandSlamJuggleDebuff = AddNewBuff("bdShadowSonicGrandSlamJuggleDebuff",
                LegacyResourcesAPI.Load<BuffDef>("BuffDefs/Weak").iconSprite,
                new Color(0, 0.2f, 0.6f),
                false,
                true,
                true);
            sonicBoomDebuff = AddNewBuff("bdShadowSonicSonicBoomDebuff",
                Assets.mainAssetBundle.LoadAsset<Sprite>("texSonicBoomDebuffIcon"),
                new Color(1f, 1f, 1f),
                true,
                true);
            crossSlashDebuff = AddNewBuff("bdShadowSonicCrossSlashDebuff",
                Assets.mainAssetBundle.LoadAsset<Sprite>("texCrossSlashDebuffIcon"),
                new Color(1f, 1f, 1f),
                true,
                true);
            cyloopDebuff = AddNewBuff("bdShadowSonicCyloopDebuff",
                Assets.mainAssetBundle.LoadAsset<Sprite>("texCyloopBuffIcon"),
                ShadowTheHedgehogCharacter.sonicColor2,
                false,
                true);
            superCyloopDebuff = AddNewBuff("bdShadowSonicSuperCyloopDebuff",
                Assets.mainAssetBundle.LoadAsset<Sprite>("texCyloopBuffIcon"),
                ShadowTheHedgehogCharacter.superSonicColor,
                false,
                true);
            cyloopDebuff.flags |= BuffDef.Flags.ExcludeFromNoxiousThorns;
            superCyloopDebuff.flags |= BuffDef.Flags.ExcludeFromNoxiousThorns;
        }

        public static bool HasCyloopDebuff(CharacterBody body)
        {
            return body.HasBuff(Buffs.cyloopDebuff) || body.HasBuff(Buffs.superCyloopDebuff);
        }
        public static void RemoveCyloop(CharacterBody target)
        {
            target.ClearTimedBuffs(Buffs.cyloopDebuff);
            target.ClearTimedBuffs(Buffs.superCyloopDebuff);
        }

        // simple helper method
        internal static BuffDef AddNewBuff(string buffName, Sprite buffIcon, Color buffColor, bool canStack, bool isDebuff)
        {
            return AddNewBuff(buffName, buffIcon, buffColor, canStack, isDebuff, false);
        }
        internal static BuffDef AddNewBuff(string buffName, Sprite buffIcon, Color buffColor, bool canStack, bool isDebuff, bool isHidden)
        {
            BuffDef buffDef = ScriptableObject.CreateInstance<BuffDef>();
            buffDef.name = buffName;
            buffDef.buffColor = buffColor;
            buffDef.canStack = canStack;
            buffDef.isDebuff = isDebuff;
            buffDef.eliteDef = null;
            buffDef.iconSprite = buffIcon;
            buffDef.isHidden = isHidden;

            Modules.Content.AddBuffDef(buffDef);

            return buffDef;
        }
    }
}