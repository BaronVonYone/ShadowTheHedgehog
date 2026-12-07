using EntityStates;
using RoR2;
using RoR2.Audio;
using RoR2.Skills;
using ShadowTheHedgehog.Components;
using ShadowTheHedgehog.Modules;
using System;
using UnityEngine;
using UnityEngine.Networking;

namespace ShadowTheHedgehog.SkillStates.SuperUpgrades
{
    public class SuperHomingAttack : HomingAttack
    {

        protected override float launchPushForce
        {
            get { return 400f; }
        }
        protected override float baseHomingAttackEndLag
        {
            get { return 0.1f; }
        }
    }
}