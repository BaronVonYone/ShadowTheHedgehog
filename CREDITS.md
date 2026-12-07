# Shadow the Hedgehog – Risk of Rain 2 survivor mod

Made by **BaronVonYone**.

## Credits

- **Code base:** [Sonic the Hedgehog mod](https://github.com/DS-GAMING-SE/Sonic) by **DS-GAMING-SE (ds_gaming)**,
  licensed under the Apache License 2.0 (see `LICENSE`). This mod is a modified version of it; see "Changes" below.
- **HedgehogUtils** by **ds_gaming** (dependency: boost, momentum, launch and form systems).
- **Shadow 3D model:** "Shadow The Hedgehog" by **HiddenMatrixYT** on Sketchfab,
  licensed under CC Attribution (CC BY 4.0):
  https://sketchfab.com/3d-models/shadow-the-hedgehog-14bd84573d5a437e89dbcd752d5993c1
- **Inspiration:**
  - **ShadowTheHedgehog** mod by **CAG774** – idea of a Shadow survivor with Chaos abilities.
  - The **Sasuke** survivor mod – idea of a transformation gauge on its own key with upgraded skills.
  - No code or assets from these mods are used.

Shadow the Hedgehog and related characters are © SEGA. This is a free, non-commercial fan mod
and is not affiliated with or endorsed by SEGA, Hopoo Games or Gearbox.

## Changes from the original Sonic mod (Apache 2.0, section 4b)

Modified or added by BaronVonYone:

- Primary: homing attack replaced by **Chaos Blink** (`SkillStates/SonicTheHedgehog/ChaosBlink.cs`, `Modules/SkillDefs.cs`).
- Secondary: new **Chaos Spear** (`ChaosSpear.cs`, `Modules/Projectiles.cs`).
- Utility: Boost changed to a flat speed bonus, meter scales with movement speed, new **Chaos Control** teleport
  (`New Boost/ChaosControl.cs`, `Components/PowerBoostLogic.cs`).
- Special: new **Chaos Power** – Chaos Mode / Chaos Control / Chaos Blast (`ChaosPower.cs`).
- Passive: **Chaos Energy** and **Limiter Release** with its gauge and HUD
  (`Components/ShadowPowerController.cs`, `Components/LimiterGaugeHUD.cs`, `LimiterRelease.cs`).
- Buffs, stats, text and registration updated in `Modules/Buffs.cs`, `Modules/States.cs`, `Modules/Tokens.cs`,
  `Modules/Config.cs`, `Modules/StaticValues.cs`, `Modules/Assets.cs`, `Content/MyCharacter.cs` and `SonicPlugin.cs`.
