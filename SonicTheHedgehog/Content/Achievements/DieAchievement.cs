using RoR2.Achievements;
using RoR2;
using ShadowTheHedgehog.SkillStates;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShadowTheHedgehog.Modules.Achievements
{
    // Remember to uncomment the tokens and the unlockable def
    /*[RegisterAchievement(identifier, unlockableIdentifier, null, 1)]
    public class SonicDieAchievement : BaseAchievement
    {
        public const string identifier = ShadowTheHedgehogPlugin.DEVELOPER_PREFIX + "SONICSAILORUNLOCKABLE";
        public const string unlockableIdentifier = "Skin.ShadowTheHedgehog.Sailor";
        public override BodyIndex LookUpRequiredBodyIndex()
        {
            return BodyCatalog.FindBodyIndex("ShadowTheHedgehog");
        }

        public override void OnBodyRequirementMet()
        {
            GlobalEventManager.onCharacterDeathGlobal += SonicMurdered;
        }

        public override void OnBodyRequirementBroken()
        {
            GlobalEventManager.onCharacterDeathGlobal -= SonicMurdered;
        }

        private void SonicMurdered(DamageReport damageReport)
        {
            if (damageReport.victimBody == base.localUser.cachedBody)
            {
                Grant();
            }
        }
    }*/
}