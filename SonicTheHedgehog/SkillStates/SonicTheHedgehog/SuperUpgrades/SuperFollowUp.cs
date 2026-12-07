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
    public class SuperFollowUp : FollowUp
    {

        protected override float launchPushForce
        {
            get { return 1000f; }
        }
        protected override void RemoveFollowUpAttack()
        {

        }
    }
}