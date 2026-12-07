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
    public class SuperCyloop : Cyloop.Cyloop
    {
        public override float cyloopLineIntersectWidth { get { return StaticValues.superCyloopLineIntersectWidth; } }
        public override float cyloopCollisionWidth { get { return StaticValues.superCyloopCollisionWidth; } }
        public override Color cyloopTrailColor { get { return ShadowTheHedgehogCharacter.superSonicColor; } }
        public override Color cyloopTrailSpawningColor { get { return ShadowTheHedgehogCharacter.sonicColor2; } }
        public override Color cyloopTrailIntersectColor { get { return new Color(0.2f, 0.6f, 1f); } }
        public override float cyloopTrailSizeMultiplier { get { return 2f; } }
        public override Material temporaryOverlayMaterial { get { return null; } }
        public override float cyloopDoublePushForce { get { return 11000f; } }
        public override void PrepareAttack(ref OverlapAttack overlapAttack)
        {
            base.PrepareAttack(ref overlapAttack);
            overlapAttack.forceVector = Vector3.up * 50f;
            overlapAttack.hitEffectPrefab = CyloopManager.GetSuperCyloopHitVFX();
            overlapAttack.damageType.attackIdentityIndex = DamageTypes.superCyloopIndex;
        }
        public override void PrepareDoubleAttack(ref OverlapAttack overlapAttack)
        {
            base.PrepareDoubleAttack(ref overlapAttack);
            overlapAttack.hitEffectPrefab = CyloopManager.GetSuperCyloopDoubleHitVFX();
            overlapAttack.damage = StaticValues.superCyloopDoubleDamageCoefficient * characterBody.damage;
            overlapAttack.damageType.attackIdentityIndex = DamageTypes.superCyloopIndex;
        }
    }
}