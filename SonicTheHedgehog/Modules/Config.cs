using BepInEx.Configuration;
using RiskOfOptions.Options;
using RiskOfOptions.Utils;
using UnityEngine;

namespace ShadowTheHedgehog.Modules
{
    public static class Config
    {
        public static void ReadConfig()
        {

        }

        // this helper automatically makes config entries for disabling survivors
        public static ConfigEntry<bool> CharacterEnableConfig(string characterName, string description = "Set to false to disable this character", bool enabledDefault = true) {

            return ShadowTheHedgehogPlugin.instance.Config.Bind<bool>("General",
                                                          "Enable " + characterName,
                                                          enabledDefault,
                                                          description);
        }

        private static ConfigEntry<KeyboardShortcut> limiterReleaseKey;
        public static ConfigEntry<KeyboardShortcut> LimiterReleaseKey()
        {
            if (limiterReleaseKey == null)
            {
                limiterReleaseKey = ShadowTheHedgehogPlugin.instance.Config.Bind<KeyboardShortcut>("Controls", "Limiter Release Key", new KeyboardShortcut(KeyCode.X), "Key for Shadow's extra ability, Limiter Release.");
            }
            return limiterReleaseKey;
        }

        private static ConfigEntry<bool> snapCamera;
        public static ConfigEntry<bool> ChaosSnapCamera()
        {
            if (snapCamera == null)
            {
                snapCamera = ShadowTheHedgehogPlugin.instance.Config.Bind<bool>("Controls", "Chaos Snap Turns Camera", true, "When Chaos Snap teleports you behind an enemy, the camera turns to face it.");
            }
            return snapCamera;
        }

        private static ConfigEntry<bool> voiceLines;
        public static ConfigEntry<bool> VoiceLines()
        {
            if (voiceLines == null)
            {
                voiceLines = ShadowTheHedgehogPlugin.instance.Config.Bind<bool>("General", "Voice Lines", true, "Shadow speaks (voice clips from Sonic X Shadow Generations).");
            }
            return voiceLines;
        }

        public static ConfigEntry<bool> KeyPressHomingAttack()
        {
            return ShadowTheHedgehogPlugin.instance.Config.Bind<bool>("Controls", "Key-press Homing Attack", false, "Determines whether you need to press the primary skill key to use the homing attack. If false, you will also be able to activate a homing attack by pressing or holding the primary skill key. Default is false.");
        }

        public static ConfigEntry<bool> ForceUnlockParry()
        {
            return ShadowTheHedgehogPlugin.instance.Config.Bind<bool>("Unlockables", "Sonic: Spinning Upside Down", false, "Automatically unlock the achievement \"Sonic: Spinning Upside Down\". Turning this setting off will relock the achievement. Relocking the achievement may require restarting the game to make it possible to achieve again.");
        }

        public static ConfigEntry<bool> ForceUnlockMastery()
        {
            return ShadowTheHedgehogPlugin.instance.Config.Bind<bool>("Unlockables", "Sonic: Mastery", false, "Automatically unlock the achievement \"Sonic: Mastery\". Turning this setting off will relock the achievement. Relocking the achievement may require restarting the game to make it possible to achieve again.");
        }
        public static ConfigEntry<bool> ForceUnlockGrandMastery()
        {
            return ShadowTheHedgehogPlugin.instance.Config.Bind<bool>("Unlockables", "Sonic: Grand Mastery", false, "Automatically unlock the achievement \"Sonic: Grand Mastery\". Turning this setting off will relock the achievement. Relocking the achievement may require restarting the game to make it possible to achieve again.");
        }
        public static ConfigEntry<bool> ForceUnlockMeridian()
        {
            return ShadowTheHedgehogPlugin.instance.Config.Bind<bool>("Unlockables", "Sonic: Cleared Prime Meridian", false, "Automatically unlock the achievement \"Sonic: Cleared Prime Meridian\". Turning this setting off will relock the achievement. Relocking the achievement may require restarting the game to make it possible to achieve again.");
        }
        public static ConfigEntry<bool> ForceUnlockDecompile()
        {
            return ShadowTheHedgehogPlugin.instance.Config.Bind<bool>("Unlockables", "Sonic: Accept and Decompile", false, "Automatically unlock the achievement \"Sonic: Accept and Decompile\". Turning this setting off will relock the achievement. Relocking the achievement may require restarting the game to make it possible to achieve again.");
        }
        public static ConfigEntry<bool> ForceUnlockPurge()
        {
            return ShadowTheHedgehogPlugin.instance.Config.Bind<bool>("Unlockables", "Sonic: Purge", false, "Automatically unlock the achievement \"Sonic: Purge\". Turning this setting off will relock the achievement. Relocking the achievement may require restarting the game to make it possible to achieve again.");
        }
        public static ConfigEntry<bool> ForceUnlockClearChampRush()
        {
            return ShadowTheHedgehogPlugin.instance.Config.Bind<bool>("Unlockables", "Sonic: Dying to Meet You", false, "Automatically unlock the achievement \"Sonic: Dying to Meet You\". Turning this setting off will relock the achievement. Relocking the achievement may require restarting the game to make it possible to achieve again.");
        }
        public static ConfigEntry<bool> ForceUnlockClearGameHexes()
        {
            return ShadowTheHedgehogPlugin.instance.Config.Bind<bool>("Unlockables", "Sonic: Against All Odds", false, "Automatically unlock the achievement \"Sonic: Against All Odds\". Turning this setting off will relock the achievement. Relocking the achievement may require restarting the game to make it possible to achieve again.");
        }
        public static ConfigEntry<bool> ForceUnlockClearUltima()
        {
            return ShadowTheHedgehogPlugin.instance.Config.Bind<bool>("Unlockables", "Sonic: Memento Mori", false, "Automatically unlock the achievement \"Sonic: Memento Mori\". Turning this setting off will relock the achievement. Relocking the achievement may require restarting the game to make it possible to achieve again.");
        }

        public static ConfigEntry<bool> EnableLogs()
        {
            return ShadowTheHedgehogPlugin.instance.Config.Bind<bool>("Misc.", "Enable Logs", false, "This controls whether this mod will put any information in the logs. This information can help the mod creator fix issues should any come up, but it does impact performance a bit. Default is false.");
        }
    }
}