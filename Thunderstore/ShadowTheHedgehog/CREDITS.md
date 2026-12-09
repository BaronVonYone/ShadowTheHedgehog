# Shadow the Hedgehog – Risk of Rain 2 survivor mod

Made by **BaronVonYone**.

Shadow the Hedgehog and related characters, names, voices and sounds are © **SEGA**.
Risk of Rain 2 is © **Hopoo Games / Gearbox Publishing**.
This is a free, non-commercial fan mod. It is not affiliated with or endorsed by SEGA, Hopoo Games or Gearbox,
and none of the game assets below are ours: all credit goes to their owners.

## A note from me

I can't code. I just really wanted to play Shadow my way in Risk of Rain 2, so I put this together with the help of AI,
on top of the amazing work of the people credited below. It's free, it always will be, and none of the game assets are mine.
The skill icons, portrait and mod icon were made for this mod with the help of AI; the model, animations and sounds come from the mods and games credited below.

If you made something used here and you're not happy about it, just message me and I'll change it or take the mod down, no hard feelings.

**Contact:** Discord `.o_null_o.` (bugs, ideas or anything about the mod).

## Code

- **Sonic the Hedgehog mod** by **DS-GAMING-SE (ds_gaming)**: https://github.com/DS-GAMING-SE/Sonic
  Licensed under the Apache License 2.0 (see `LICENSE`). This mod is a modified version of it (see "Changes" below).
  Original Sonic mod credits: Presti, FORCED_REASSEMBLY, Shader Forge, Sandwich.
- **HedgehogUtils** by **ds_gaming**: boost, momentum, launch and form systems (dependency).
- **ShadowTheHedgehog** mod by **CAG774** (Apache License 2.0): Shadow's animation player
  (`Components/ShadowAnimator.cs`) and jet-shoe trails (`Components/ShadowJetTrails.cs`) are adapted from it.
- Built on **BepInEx**, **R2API** (Risk of Thunder), **HookGenPatcher** and, optionally, **RiskOfOptions** (Rune580).

## Icons

- Made for this mod with the help of AI (Google Gemini image generation): Chaos Energy, Chaos Snap, Chaos Spear, Doom Spear,
  Chaos Boost, Chaos Control, Chaos Blast, Doom Mode and Ultimate Life Form icons, Shadow's portrait and the mod icon.
- All based on Sonic / Shadow imagery; Shadow the Hedgehog © SEGA.

## Shadow's model, animations and sound effects

From the **ShadowTheHedgehog** mod by **CAG774** (Apache License 2.0), who credits:

- **Model:** Sonic Generations, submitted to The Models Resource by **Apoc Hedgie**
  (export script / mouth fixes by **Random Talking Bush**).
- **Animations:** *Sonic X Shadow Generations*, imported with the Hedgehog Engine PXD Animation Tools by **AdelQ** and contributors.
- **Sound effects:** *Shadow the Hedgehog* (2005), *Sonic X Shadow Generations* and *Sonic the Hedgehog* (2006).
- **Super Shadow texture:** from CAG774's mod, recolored here to a darker, movie-style look.

All of these © SEGA / Sonic Team.

## Voice lines

- *Sonic X Shadow Generations* (Sonic Team / SEGA): Shadow's English voice clips, packed into `ShadowGensVoice.bnk`.
- A few extra Shadow lines (character select, teleporter, victory, Ultimate Life Form, Doom Mode / Chaos Blast)
  taken from the sound bank of **ShadowVoiceMod** by **Dannyduartemgs**. Voice © SEGA.

## Effects

- Skill effects (Chaos Blast, Doom Blast, Chaos Spear, flames, overlays, tentacles, the character select flash) are recolored
  or built from Risk of Rain 2's own effects and materials © Hopoo Games / Gearbox.
- Super Chaos Blast uses the Wandering Vagrant's nova warning zone, explosion and sounds from Risk of Rain 2.

## Inspiration

- **ShadowTheHedgehog** by **CAG774**: the Shadow survivor itself, Chaos Snap homing, Chaos Control momentum
  and the multi-hit Chaos Blast.
- **SasukeMangekyouMod** by **Zerneas**: the gauge on its own key shown as an extra skill icon, the character select
  skill list with a transformation section and its upgraded skills under it, frequent voice lines
  and the skill text style. No code was copied; the ideas were rebuilt for Shadow.
- *Sonic X Shadow Generations*: Doom Powers (Doom Spears) and the green Chaos Control time slow.
- The *Sonic the Hedgehog* movies: Super Shadow's look.

## Changes from the original Sonic mod (Apache 2.0, section 4b)

Modified or added by BaronVonYone:

- **Primary – Chaos Snap:** teleport-homing attack with an attack-speed flurry and short invincibility
  (`SkillStates/SonicTheHedgehog/ChaosBlink.cs`, `Modules/SkillDefs.cs`).
- **Secondary – Chaos Spear / Doom Spear:** chargeable spears, more with attack speed; Doom Spears mark, burst and heal
  (`ChaosSpear.cs`, `Modules/Projectiles.cs`, `Modules/ChaosSpearGhost.cs`, `Modules/DoomPowers.cs`).
- **Utility – Chaos Boost / Chaos Control:** flat-speed boost and an air teleport that keeps momentum
  (`New Boost/ChaosControl.cs`, `Components/PowerBoostLogic.cs`).
- **Special – Chaos Power:** tap for **Doom Mode** (level- and item-scaling buffs, lifesteal), hold for
  **Chaos Control** (gradual green time slow) or **Chaos Blast / Doom Blast** (level-scaling area, tentacles pull enemies in)
  (`ChaosPower.cs`, `Modules/ChaosBlastEffects.cs`, `Modules/DoomPowers.cs`).
- **Passive – Chaos Energy** and **Limiter Release → Ultimate Life Form** with its gauge, HUD and skill icon
  (`Components/ShadowPowerController.cs`, `Components/LimiterGaugeHUD.cs`, `Components/LimiterSkillIcon.cs`, `LimiterRelease.cs`).
- **Voice lines** with random picks per moment (`Components/ShadowVoice.cs`).
- **Super Shadow** (HedgehogUtils' Chaos Emerald form): extra stats, red-orange Super Spears on melee hits, golden Chaos Control,
  and the Super Chaos Blast that ends the form (`Modules/SuperShadow.cs`, `SkillStates/SonicTheHedgehog/SuperChaosBlast.cs`,
  `Components/ScreenFlash.cs`).
- **Character select:** Ultimate Life Form section with upgraded skills (`Modules/SkillList.cs`), Limiter loadout row,
  Chaos Control entrance (`Components/MenuSound.cs`), Shadow overview, lore and endings.
- **Shadow only:** Sonic's skills (Sonic Boom, Parry, Grand Slam, Cyloop), Metal skin, Super Sonic skills and Sonic skin
  achievements are removed or switched off.
- Shadow's model, textures, icons, animations and sounds from CAG774's mod (`SonicTheHedgehog/ShadowAssets/`,
  `Modules/ShadowModel.cs`, `Components/ShadowAnimator.cs`); recolored effects (red homing, orange Chaos Control flash,
  dark red Doom Mode flames, golden Ultimate Life Form glow) and jet-shoe trails (`Components/ShadowJetTrails.cs`).
- Buffs, stats, text and registration in `Modules/Buffs.cs`, `Modules/States.cs`, `Modules/Tokens.cs`, `Modules/Config.cs`,
  `Modules/StaticValues.cs`, `Modules/Assets.cs`, `Content/MyCharacter.cs` and `SonicPlugin.cs`.
- Standalone: own plugin ID (`com.BaronVonYone.ShadowTheHedgehog`), DLL, namespace, body name, text, unlock IDs and asset
  bundle copy, so it installs next to the original Sonic mod.
