using RoR2.Achievements;
using RoR2;
using ShadowTheHedgehog.SkillStates;
using System;
using System.Collections.Generic;
using UnityEngine;
using ShadowTheHedgehog.Modules.Survivors;

namespace ShadowTheHedgehog.Modules.Achievements
{
    // Shadow only: Sonic skin achievement, not registered
    // [RegisterAchievement(identifier, unlockableIdentifier, null, 5U, typeof(KillSolusHeartServerAchievement))]
    public class SonicPurgeAchievement : BasePerSurvivorPurgeAchievement
    {
        public const string identifier = ShadowTheHedgehogCharacter.SONIC_THE_HEDGEHOG_PREFIX + "PURGEACHIEVEMENT";
        public const string unlockableIdentifier = ShadowTheHedgehogCharacter.SONIC_THE_HEDGEHOG_PREFIX + "PURGEUNLOCKABLE";
        public override BodyIndex LookUpRequiredBodyIndex()
        {
            return BodyCatalog.FindBodyIndex("ShadowTheHedgehog");
        }
        protected class KillSolusHeartServerAchievement : BasePerSurvivorPurgeAchievement.BasePerSurvivorKillSolusHeartServerAchievement
        {
        }
    }
}