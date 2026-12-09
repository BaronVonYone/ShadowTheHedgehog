# Shadow the Hedgehog

Adds **Shadow the Hedgehog**, the Ultimate Life Form, as a playable survivor in Risk of Rain 2.

Works on its own, or side by side with the original **Sonic the Hedgehog** mod: both show up as separate survivors.

## Skills

- **Chaos Energy (passive):** build Chaos Energy by fighting; kills refill it.
- **Primary – Chaos Snap:** melee combo; aim at a distant enemy to teleport behind it.
- **Secondary – Chaos Spear:** charge and throw homing spears.
- **Utility – Chaos Boost:** run fast; in the air, Chaos Control teleports you forward.
- **Special – Chaos Power:** tap for Doom Mode, hold for Chaos Control, keep holding for Chaos Blast.
- **Ultimate Life Form (X):** take off your inhibitor rings and unleash more of your power.
- **Super Shadow:** transform with the seven Chaos Emeralds.

## Skills in depth

**Chaos Energy (passive)**
- Hits and kills refill your boost meter, and you build speed running downhill.
- Dealing damage fills the Limiter Gauge for the Ultimate Life Form.

**Chaos Snap (primary)**
- A fast melee combo that launches enemies.
- Aim at a distant enemy to teleport behind it and strike for 600% damage, invincible during the strike. Great for dodging.
- Attack speed adds extra slashes.
- In Doom Mode, the Ultimate Life Form and Super Shadow, the teleport is instant and leaves an afterimage behind (red in Doom Mode, light blue otherwise). The camera turns with you to face the enemy (can be turned off in the options).

**Chaos Spear (secondary)**
- Hold to charge up to 3 levels, release to throw homing spears at every enemy in front of you. Spears stun.
- Each level uses that many charges: level 1 uses 1, level 2 uses 2, level 3 uses all 3 and shreds armor. With the rings off, every level uses only 1. Attack speed adds more spears.

**Chaos Boost (utility)**
- Spend boost meter to run faster; the faster you are, the bigger the meter.
- In the air: Chaos Control teleports you ahead, invincible, and keeps your momentum.
- Boosting shows orange jet flames and a glow around Shadow.

**Chaos Power (special)**
- **Tap – Doom Mode:** 10s (+0.7s per level). Damage, attack speed, speed, armor, regen and lifesteal that grow with your level and items. Chaos Snap teleports instantly and Chaos Boost gets twice the teleports.
- **Doom Spear:** in Doom Mode, Chaos Spear throws orange spears with a dark trail that hit 25% harder. Every hit adds a Doom mark and heals you. At 10 marks the enemy bursts for 20% of its max health (6% for bosses). A marked enemy that dies spreads its marks.
- **Hold – Chaos Control:** hold until the screen flashes green (2s), then let go. Time slows for 11s: enemies within 100m slow down step by step, up to 80%, and enemy projectiles crawl at 20% speed, including ones fired during it.
- **Keep holding – Chaos Blast:** starts by itself after 4s of holding. Shadow slowly gathers his power for 2.5s, then one big boom: a sphere of energy bursts out from Shadow (40m, grows every level) and every enemy it reaches takes one hit of 1300–5400%. The fuller your boost meter, the harder it hits. In Doom Mode it becomes a Doom Blast that gives each enemy 8 Doom marks and heals you.
- Cooldown: 18s after Doom Mode, 24s after Chaos Control, 30s after Chaos Blast.
- You take less damage while holding.

**Ultimate Life Form (X by default)**
- Usable from 25% of the Limiter Gauge. Take your inhibitor rings off: every Doom Mode power is 50% stronger.
- Chaos Spear charges twice as fast and pierces. Chaos Control is ready in 1.25s and Chaos Blast in 2.5s. Doom Blast is 50% bigger.
- The gauge drains, slower every level. Hits give a little back and kills refill it. Run it dry and you're exhausted for 6s.
- Chaos Blast with the rings off glows amber-gold with a red edge instead of Doom's dark crimson. It uses up the Ultimate Life Form: it ends when the blast is over and the gauge is emptied. The blast itself gives no gauge back.
- Press X again to turn back early with a shockwave that grows with the gauge you have left. The shockwave gives no gauge back.
- After it ends (however it ends), it needs 30s to recharge before you can use it again. The X icon gets a red pulsing border and shows the seconds left.
- Shadow is also tired for 5s after it ends: no Chaos Spear or Chaos Power, and air Chaos Control is only a short air dash instead of the teleport (40% of the distance, no invincibility, costs half the boost bar).
- The key can be changed in the options.

**Super Shadow (Chaos Emerald artifact)**
- Gather all seven Chaos Emeralds and press G to transform.
- The Ultimate Life Form's power is built in, plus +25% damage, +15% attack speed, +30% speed and +10% crit. No Doom Mode or Ultimate Life Form while Super.
- Every melee hit throws 2 thick golden Super Spears at nearby enemies.
- Chaos Control turns golden: slowed enemies take 15% more damage.
- Super Chaos Blast: an orange-gold sphere slowly gathers around Shadow for 5s, then sweeps out across the map as a warning zone and goes off 2s later: 8000% damage to everything within 250m. It ends your Super form, and for 5s you're 40% slower, take 20% more damage and can't use Chaos skills.

Shadow also has voice lines from *Sonic X Shadow Generations* (can be turned off in the options).

## Latest changes (1.8.x)

- **Cooldowns:** Chaos Power 18s after Doom Mode, 24s after Chaos Control, 30s after Chaos Blast. Ultimate Life Form recharges for 30s after it ends.
- **No more spamming the Ultimate Life Form:** the X shockwave and Chaos Blast give no gauge back. Chaos Blast with the rings off uses it up. Afterwards Shadow is tired for 5s: no Chaos skills, and only a short air dash instead of the teleport.
- **Chaos Spear:** level 2 uses 2 charges. No lingering flight sound.
- **Chaos Control:** softer, darker green. Enemy projectiles fired during the time slow are slowed too.
- **Sound:** quieter homing whoosh, no running footsteps while sprinting.
- **Visual update for Shadow.**
- **1.8.9 big patch:** Chaos Blast is one big boom after a slow charge (starts at 4s of holding). Cinematic gold Super Chaos Blast, golden Super Spears, amber-gold Chaos Blast in the Ultimate Life Form. Shadow is tired for 5s after the Ultimate Life Form. Air Chaos Control no longer stuns. Chaos Spear sound fixed.

Full list in `CHANGELOG.md`.

## Installing

Use r2modman / Thunderstore Mod Manager, or copy this folder into `BepInEx/plugins/`.
Requires HedgehogUtils, R2API and RiskOfOptions (see dependencies).

## A note from me

I can't code. I just really wanted to play Shadow my way in Risk of Rain 2, so I put this together with the help of AI,
on top of the amazing work of the people credited below. It's free, it always will be, and none of the game assets are mine.
The skill icons, portrait and mod icon were made for this mod with the help of AI; the model, animations and sounds come from the mods and games credited below.

If you made something used here and you're not happy about it, just message me and I'll change it or take the mod down, no hard feelings.

**Contact:** Discord `.o_null_o.` (bugs, ideas or anything about the mod).

## Credits

- Code base: the Sonic the Hedgehog mod by **DS-GAMING-SE (ds_gaming)**, Apache 2.0. **HedgehogUtils** by ds_gaming.
- Skill icons, portrait and mod icon: made for this mod with the help of AI.
- Shadow model, animations and sound effects: the ShadowTheHedgehog mod by **CAG774**, Apache 2.0
  (model by Apoc Hedgie / Random Talking Bush via The Models Resource; animations imported with AdelQ's tools).
- Voice lines: *Sonic X Shadow Generations* (Sonic Team / SEGA), plus a few from **ShadowVoiceMod** by **Dannyduartemgs**.
- Inspiration: **SasukeMangekyouMod** by **Zerneas** (skill list layout, gauge skill icon, voice lines) and CAG774's Shadow mod.
- Mod by **BaronVonYone**. Full credits and list of changes in `CREDITS.md`.

Shadow the Hedgehog is © SEGA. Risk of Rain 2 is © Hopoo Games / Gearbox. This is a free, non-commercial fan mod,
not affiliated with or endorsed by SEGA, Hopoo Games or Gearbox. All game assets belong to their owners.
