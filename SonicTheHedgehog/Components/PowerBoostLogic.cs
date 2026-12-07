using HedgehogUtils.Boost;
using RoR2;
using RoR2.HudOverlay;
using SonicTheHedgehog.Modules;
using SonicTheHedgehog.SkillStates;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Networking;

namespace SonicTheHedgehog.Components
{
    public class PowerBoostLogic : HedgehogUtils.Boost.BoostLogic
    {  
        public bool powerBoosting = false;

        // Extra move speed you have from items/buffs (0.5 = +50%), measured while NOT boosting.
        // Boost gets faster with it: see StaticValues.boostItemSpeedScaling.
        public float itemSpeedBonus = 0f;
        private OverlayController powerBoostOverlayController;

        private GameObject boostHUD;
        public new void OnDestroy()
        {
            base.OnDestroy();
            if (powerBoostOverlayController != null) powerBoostOverlayController.onInstanceAdded -= PreparePowerBoostHUD;
        }
        protected override void BoostHUDCreated(GameObject hud)
        {
            boostHUD = hud;
            powerBoostOverlayController = HudOverlayManager.AddOverlay(base.gameObject, new OverlayCreationParams
            {
                prefab = Modules.Assets.powerBoostHud,
                childLocatorEntry = "CrosshairExtras"
            });
            powerBoostOverlayController.onInstanceAdded += PreparePowerBoostHUD;
        }
        private void PreparePowerBoostHUD(OverlayController overlayController, GameObject instance)
        {
            if (instance.TryGetComponent<PowerBoostHUD>(out var powerBoostHud))
            {
                if (boostHUD)
                {
                    powerBoostHud.Reparent(boostHUD.transform);
                }
                powerBoostHud.boostLogic = this;
            }

        }
        public static bool ShouldPowerBoost(CharacterBody body)
        {
            return ShouldPowerBoost(body.healthComponent);
        }

        public static bool ShouldPowerBoost(HealthComponent health)
        {
            // Health-based "power boost" removed: boost is always the same speed now
            return false;
        }

        public void UpdatePowerBoosting()
        {
            powerBoosting = ShouldPowerBoost(body);
        }
    }
}