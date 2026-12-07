using EntityStates;
using RoR2;
using RoR2.Audio;
using RoR2.Skills;
using ShadowTheHedgehog.Components;
using ShadowTheHedgehog.Modules;
using ShadowTheHedgehog.SkillStates.Cyloop;
using System;
using UnityEngine;
using UnityEngine.Networking;

namespace ShadowTheHedgehog.SkillStates.SuperUpgrades
{
    public class SuperQuickCyloopDash : QuickCyloopDash
    {
        protected override void SetNextState()
        {
            this.outer.SetNextState(new SuperQuickCyloop { target = this.target });
        }
    }
}