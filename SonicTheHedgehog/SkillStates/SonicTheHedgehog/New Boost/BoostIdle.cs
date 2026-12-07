using EntityStates;
using RoR2;
using RoR2.Audio;
using RoR2.Skills;
using ShadowTheHedgehog.Components;
using ShadowTheHedgehog.Modules;
using System;
using UnityEngine;
using UnityEngine.Networking;
using HedgehogUtils.Boost;

namespace ShadowTheHedgehog.SkillStates
{
    public class BoostIdle : HedgehogUtils.Boost.EntityStates.BoostIdle
    {
        public override void OnEnter()
        {
            base.OnEnter();
            if (base.modelLocator)
            {
                modelLocator.normalizeToFloor = true;
            }
        }

        public override void EnterBoost()
        {
            // In the air with enough meter: Chaos Control instead of the normal air dash
            if (base.isAuthority && ChaosControl.CanUse(base.GetComponent<PowerBoostLogic>(), base.characterMotor))
            {
                this.outer.SetNextState(new ChaosControl());
                return;
            }
            base.EnterBoost();
        }

        public override void OnExit()
        {
            if (base.modelLocator)
            {
                modelLocator.normalizeToFloor = false;
            }
            base.OnExit();
        }
    }
}