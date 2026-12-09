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
    // [RegisterAchievement(identifier, unlockableIdentifier, null, 5U, typeof(SonicClearUltimaServerAchievement))]
    public class SonicClearUltimaAchievement : BasePerSurvivorClearGameHexesAchievement
    {
        public const string identifier = ShadowTheHedgehogCharacter.SONIC_THE_HEDGEHOG_PREFIX + "CLEARULTIMAACHIEVEMENT";
        public const string unlockableIdentifier = ShadowTheHedgehogCharacter.SONIC_THE_HEDGEHOG_PREFIX + "CLEARULTIMAUNLOCKABLE";
        public override BodyIndex LookUpRequiredBodyIndex()
        {
            return BodyCatalog.FindBodyIndex("ShadowTheHedgehog");
        }
        protected class SonicClearUltimaServerAchievement : BasePerSurvivorClearUltimaAchievement.BasePerSurvivorClearUltimaServerAchievement
        {
        }
    }
}