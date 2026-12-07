using EntityStates;
using R2API;
using RoR2;
using RoR2.Audio;
using RoR2.Skills;
using ShadowTheHedgehog.Components;
using ShadowTheHedgehog.Modules;
using ShadowTheHedgehog.Modules.Survivors;
using ShadowTheHedgehog.SkillStates.Cyloop;
using System;
using UnityEngine;
using UnityEngine.Networking;

namespace ShadowTheHedgehog.SkillStates.SuperUpgrades
{
    public class SuperQuickCyloop : Cyloop.QuickCyloop
    {
        public override Color cyloopTrailColor { get { return ShadowTheHedgehogCharacter.superSonicColor; } }
        public override Color cyloopTrailSpawningColor { get { return ShadowTheHedgehogCharacter.sonicColor2; } }
        public override Color cyloopTrailIntersectColor { get { return new Color(0.2f, 0.6f, 1f); } }
        public override float cyloopTrailSizeMultiplier { get { return 2f; } }
        public override GameObject hitEffectPrefab { get { return CyloopManager.GetSuperCyloopHitVFX(); } }
        public override GameObject doubleHitEffectPrefab { get { return CyloopManager.GetSuperCyloopDoubleHitVFX(); } }
        public override Material temporaryOverlayMaterial { get { return null; } }
        public override float cyloopDoublePushForce { get { return 11000f; } }
        public override void PrepareAttack(ref DamageInfo damageInfo)
        {
            base.PrepareAttack(ref damageInfo);
            damageInfo.force = Vector3.up * 50f;
            damageInfo.damageType.attackIdentityIndex = DamageTypes.superCyloopIndex;
        }
        public override void PrepareDoubleAttack(ref DamageInfo damageInfo)
        {
            base.PrepareDoubleAttack(ref damageInfo);
            damageInfo.damage = StaticValues.superCyloopDoubleDamageCoefficient * damageStat;
            damageInfo.force = Vector3.down * cyloopDoublePushForce;
        }
    }
}