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
        // The boost meter gets bigger with it: see StaticValues.boostMeterPerItemSpeed.
        public float itemSpeedBonus = 0f;

        // ---- Regen pause after air Chaos Control (server only) ----
        // While paused the meter can't go above pausedMeter (natural regen is cancelled),
        // but Chaos Energy (hits/kills) still raises it. Ends when you land.
        private bool regenPaused;
        private float pausedMeter;

        public void PauseRegenUntilLanding()
        {
            if (!NetworkServer.active) return;
            regenPaused = true;
            pausedMeter = boostMeter;
        }

        public void AddChaosEnergy(float amount)
        {
            if (!NetworkServer.active || amount <= 0f) return;
            AddBoost(amount);
            if (regenPaused) pausedMeter = Mathf.Min(maxBoostMeter, pausedMeter + amount);
        }

        // Called every physics tick by ShadowPowerController
        public void UpdateRegenPause()
        {
            if (!NetworkServer.active || !regenPaused || !body) return;
            bool landed = body.characterMotor && body.characterMotor.isGrounded;
            if (landed || alwaysMaxBoost)
            {
                regenPaused = false;
                return;
            }
            pausedMeter = Mathf.Min(pausedMeter, boostMeter); // spending (boost, more Chaos Control) lowers it
            if (boostMeter > pausedMeter) NetworkboostMeter = pausedMeter;
        }

        private void LateUpdate()
        {
            UpdateRegenPause(); // also after the boost system's own refill this frame
        }

        public override void CalculateBoostVariables(CharacterBody body)
        {
            base.CalculateBoostVariables(body);
            if (!body) return;

            // Measure speed bonus (stats are final at this point). Skip while boosting so Boost doesn't count itself.
            if (!body.HasBuff(Buffs.boostBuff) && !body.HasBuff(Buffs.superBoostBuff))
            {
                float nakedSpeed = body.baseMoveSpeed + body.levelMoveSpeed * (body.level - 1f);
                float speed = body.moveSpeed;
                if (body.isSprinting && body.sprintingSpeedMultiplier > 0f) speed /= body.sprintingSpeedMultiplier;
                itemSpeedBonus = nakedSpeed > 0f ? Mathf.Max(0f, speed / nakedSpeed - 1f) : 0f;
            }

            if (NetworkServer.active)
            {
                maxBoostMeter += Mathf.Round(100f * itemSpeedBonus * StaticValues.boostMeterPerItemSpeed);
                NetworkmaxBoostMeter = maxBoostMeter;
            }
        }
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