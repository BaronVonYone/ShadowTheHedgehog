
using R2API;
using RoR2;
using System.Collections.Generic;
using UnityEngine;

namespace ShadowTheHedgehog.Modules
{
    public static class DamageTypes
    {
        public static AttackIdentityIndex grandSlamJuggleIndex;
        public static AttackIdentityIndex cyloopIndex;
        public static AttackIdentityIndex superCyloopIndex;
        [DamageMacroMethod(assignToStaticReference = "grandSlamJuggleIndex", index = AttackIdentityIndex.AssignAtRuntime, phase = (DamageMacroPhase.PostDamageCalculation), searchableName = "ShadowSonicGrandSlam")]
        private static void DamageMacroGrandSlam(ref DamageMacroData damageMacroData)
        {
            if (damageMacroData.victimCharacterBody
                && !damageMacroData.victimCharacterBody.bodyFlags.HasFlag(CharacterBody.BodyFlags.IgnoreKnockup)
                && !damageMacroData.victimCharacterBody.bodyFlags.HasFlag(CharacterBody.BodyFlags.Unmovable))
            {
                damageMacroData.victimCharacterBody.AddTimedBuff(Buffs.grandSlamJuggleDebuff, 0.6f, 1);
            }
        }
        [DamageMacroMethod(assignToStaticReference = "cyloopIndex", index = AttackIdentityIndex.AssignAtRuntime, phase = (DamageMacroPhase.PostDamageCalculation), searchableName = "ShadowSonicCyloop")]
        private static void DamageMacroCyloop(ref DamageMacroData damageMacroData)
        {
            if (Buffs.HasCyloopDebuff(damageMacroData.victimCharacterBody))
            {
                Buffs.RemoveCyloop(damageMacroData.victimCharacterBody);
            }
            else
            {
                damageMacroData.victimCharacterBody.AddTimedBuff(Buffs.cyloopDebuff, StaticValues.cyloopConstrictDuration);
            }
        }
        [DamageMacroMethod(assignToStaticReference = "superCyloopIndex", index = AttackIdentityIndex.AssignAtRuntime, phase = (DamageMacroPhase.PostDamageCalculation), searchableName = "ShadowSonicSuperCyloop")]
        private static void DamageMacroSuperCyloop(ref DamageMacroData damageMacroData)
        {
            if (Buffs.HasCyloopDebuff(damageMacroData.victimCharacterBody))
            {
                Buffs.RemoveCyloop(damageMacroData.victimCharacterBody);
            }
            else
            {
                damageMacroData.victimCharacterBody.AddTimedBuff(Buffs.superCyloopDebuff, StaticValues.superCyloopConstrictDuration);
            }
        }
    }
}