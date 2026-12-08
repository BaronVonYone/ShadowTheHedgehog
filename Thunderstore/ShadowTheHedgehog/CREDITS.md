# Shadow the Hedgehog – Risk of Rain 2 survivor mod

Made by **BaronVonYone**.

## Credits

- **Code base:** [Sonic the Hedgehog mod](https://github.com/DS-GAMING-SE/Sonic) by **DS-GAMING-SE (ds_gaming)**,
  licensed under the Apache License 2.0 (see `LICENSE`). This mod is a modified version of it; see "Changes" below.
- **HedgehogUtils** by **ds_gaming** (dependency: boost, momentum, launch and form systems).
- **Shadow model, textures, animations, sounds and icons:** from the **ShadowTheHedgehog** mod by **CAG774**,
  licensed under the Apache License 2.0. Packed in `SonicTheHedgehog/ShadowAssets/` and used by
  `Modules/ShadowModel.cs` (model, textures, icons, sound bank). His animation player is adapted in
  `Components/ShadowAnimator.cs`, and his glowing jet-shoe trails in `Components/ShadowJetTrails.cs`.
  The red Chaos Mode flames follow his approach too. Huge thanks for the work on these.
- **Planned model (not used yet):** "Shadow The Hedgehog" by **HiddenMatrixYT** on Sketchfab,
  licensed under CC Attribution (CC BY 4.0):
  https://sketchfab.com/3d-models/shadow-the-hedgehog-14bd84573d5a437e89dbcd752d5993c1
- **Inspiration:**
  - **ShadowTheHedgehog** mod by **CAG774** – the Shadow survivor itself, Chaos Snap homing, Chaos Control
    momentum and the multi-hit Chaos Blast.
  - The **Sasuke** survivor mod – the gauge on its own key shown as an extra skill icon.
  - The skill code in this mod (Chaos Spear, Chaos Snap, Chaos Control, Chaos Power, Limiter Release) is our own.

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
- Shadow's model, textures, icons and sounds from CAG774's mod added in `SonicTheHedgehog/ShadowAssets/` and
  `Modules/ShadowModel.cs`; skill icons, portrait and sounds switched over in the skill files and `Content/MyCharacter.cs`.
- Shadow's animations: `Components/ShadowAnimator.cs` (adapted from CAG774's mod), hooked into Chaos Power,
  Chaos Blast, Chaos Mode and Limiter Release / End; Limiter Release now plays the ring-removal animation.
- Effects recolored for Shadow: red homing attack, orange Chaos Control flash, dark red flames in Chaos Mode,
  yellow body glow with limiters off
  (`Modules/ChaosBlastEffects.cs`); jet-shoe trails while sprinting (`Components/ShadowJetTrails.cs`).
- Standalone mod: own plugin ID (`com.BaronVonYone.ShadowTheHedgehog`), DLL (`ShadowTheHedgehog.dll`), namespace,
  body name, text and unlock IDs, and its own copy of the asset bundle (`shadowthehedgehogassetbundle`), so it can be
  installed next to the original Sonic mod. Package in `Thunderstore/ShadowTheHedgehog/`.
- Doom Powers while limiters are off (Doom Spear marks/bursts/healing, Doom Blast tentacles), inspired by
  Shadow Generations (`Modules/DoomPowers.cs`).

## Voice lines
- Shadow's voice lines: *Sonic X Shadow Generations* (Sonic Team / SEGA), English voice of Shadow. Packed into ShadowGensVoice.bnk for this mod.
- A few more Shadow lines (character select, teleporter, victory and others) from the sound bank of **ShadowVoiceMod** by **Dannyduartemgs**. Shadow the Hedgehog voice © SEGA.
