## 1.8.11
- More multiplayer checks in the log: every Shadow body on screen is listed, with whether it is moving and how close it is to a T-pose.

## 1.8.10
- Multiplayer fix attempt: other players could see Shadow in a T-pose with no animations. Shadow's animations now keep trying to start if his model loads late on another player's game.
- Writes a short animation check to the log every few seconds (lines starting with [Shadow anim]), to find the multiplayer T-pose.

## 1.8.9
- Chaos Blast starts after 4s of holding Chaos Power (was 5s). Chaos Control still comes at 2s.
- After the Ultimate Life Form ends, Shadow is tired for 5s: no Chaos Spear or Chaos Power, and air Chaos Control becomes a short air dash (40% distance, no invincibility, costs half the boost bar).
- Air Chaos Control no longer stuns nearby enemies (it could stun-lock a single enemy).
- Super Chaos Blast: an orange-gold sphere grows steadily from Shadow across the map for 8.5s (was 3s), glowing brighter, then one big golden boom. No explosions inside the sphere while it charges, and no blue Wandering Vagrant lightning. Reach raised from 180m to 250m.
- Super Spears are golden and thicker.
- Chaos Blast is one big boom now: a sphere grows steadily from Shadow out to the full size of the explosion in 3.5s, then it goes off and every enemy inside takes one hit (1300–5400%, exactly the old total of all the explosions added up). No more 4s string of explosions. Doom Blast gives each enemy 8 Doom marks at once instead of pulling them in.
- Shadow takes 60% less damage while a Chaos Blast or Super Chaos Blast charges (50% while holding Chaos Power, as before).
- Chaos Blast in the Ultimate Life Form glows amber-gold with a red edge (Doom Mode stays dark crimson, Super stays bright gold).
- Chaos Spear sound fix: the spears themselves are silent now (no fireball booms on impact), so only Shadow's own Chaos Spear sound plays. The charge-up sound stops when you throw, and a big volley no longer stacks one sound per spear.

## 1.8.8
- Visual update for Shadow.
- Super Shadow teleports with Chaos Snap too, like in Doom Mode and the Ultimate Life Form.
- Chaos Snap turns the camera to face the enemy you appear behind (can be turned off in the options).
- Chaos Spear no longer leaves a sound hanging after the spears are gone (shorter hit sound, no flight hum).
- Ultimate Life Form cooldown is shown on the X icon: red pulsing border and the seconds left.

## 1.8.7
- Chaos Control: enemy projectiles fired during the time slow are slowed too (before, they flew at full speed).
- Slowed projectiles also last longer, so they don't fizzle out mid-air, and go back to normal speed when Chaos Control ends.

## 1.8.6
- Ultimate Life Form cooldown now starts directly when you turn back with X, when Chaos Blast uses it up, and when the gauge runs dry.

## 1.8.5
- Homing attack whoosh is quieter so Shadow can be heard over it.

## 1.8.4
- No normal running footsteps while sprinting, only Shadow's jet-shoe skate sounds. Walking keeps the footsteps.

## 1.8.3
- Chaos Spear: level 2 now uses 2 charges (level 1 uses 1, level 3 uses 3). Still 1 for every level with the rings off.

## 1.8.2
- Chaos Power cooldown: 18s after Doom Mode (was 15s), 24s after Chaos Control, 30s after Chaos Blast.
- Ultimate Life Form: 30s recharge after it ends. The gauge shows the time left.

## 1.8.1
- The shockwave when you turn back from the Ultimate Life Form with X no longer refills the gauge, so it can't be spammed.

## 1.8.0
- Chaos Control: darker, softer green screen tint and flash.
- Chaos Blast with the inhibitor rings off now ends the Ultimate Life Form and empties the gauge. Chaos Blast hits and kills no longer refill the gauge.

## 1.7.9
- Shorter character select descriptions so the text no longer runs into the next skill. Full details are on the mod page under "Skills in depth".

## 1.7.8
- New page text with a short skill list and a "Skills in depth" section.
- Super Shadow description no longer compares him to other Super forms.

## 1.7.7
- Fixed a startup error (left-over Cyloop unlock) that stopped Shadow from loading.

## 1.7.6
- Fixed Shadow not appearing in character select: the mod now waits for R2API TempVisualEffect, RecalculateStats and Loadout to load first.

## 1.7.5
- Added contact info (Discord) to the page and credits.

## 1.7.4
- RiskOfOptions is now installed with the mod, so the in-game settings menu (voice lines, rings key) is always there.
- New mod icon.

## 1.7.3
- New, shorter overview: teleporting and dodging, the Limiter Gauge, the inhibitor rings and Super Shadow.
- With the rings off, hits now give back a little of the gauge (a quarter of the normal rate); kills still give more.

## 1.7.2
- Chaos Power: no more "RELEASE: ..." text. The screen flashes green when Chaos Control is ready (golden while Super); keep holding and Chaos Blast goes off by itself.
- New character overview and tips; skill descriptions explain the hold.

## 1.7.1
- Super Shadow: no regen; extra +25% damage, +15% attack speed, +30% speed, +10% crit, plus the Ultimate Life Form's stats built in. Doom Mode and the Ultimate Life Form can't be used while Super (and end when you transform).
- Super melee spears are red-orange Super Spears.
- Doom Spears are now the normal spear, a bit more orange, with a dark smoke trail.

## 1.7.0
- **Super Shadow** (Chaos Emerald artifact, 7 emeralds, G):
  - Movie look: pale fur, crimson stripes, dark red glow.
  - Stronger than Super Sonic: +50% damage, +30% attack speed, +30% speed, +20% crit, +5 regen on top of the Super form.
  - Every melee hit throws 2 golden homing Chaos Spears (40% of the hit each, they trigger item effects).
  - Golden Chaos Control: slowed enemies take +15% damage.
  - Super Chaos Blast: 3s of warning while a huge zone grows (like the Wandering Vagrant's nova), then 8000% to everything in 180m with a red-gold screen flash. It ends the Super form; for 5s Shadow is 40% slower, takes 20% more damage and can't use Chaos Spear, Chaos Power or the air teleport.
- Character select lists Super Shadow under the Ultimate Life Form section.

## 1.6.2
- Shadow only, nothing from Sonic triggers any more:
  - Sonic's achievements (which unlocked Sonic skins) are off, and so are their unlock options in the settings.
  - Shadow can't turn into Super Sonic with the Chaos Emerald artifact (no Super Sonic model or skills).

## 1.6.1
- Shadow only: removed Sonic's leftover skills (Sonic Boom, Parry, Grand Slam, Cyloop) and the Metal skin.
- Loadout: new **Limiter** row showing the Ultimate Life Form.
- Character select: Shadow appears with a green Chaos Control flash and the Chaos Snap sound.
- New overview, tips, lore, ending lines and achievement text written for Shadow.
- New Chaos Boost icon.

## 1.6.0
- Character select now lists an **Ultimate Life Form [X]** section under the main skills (like the Sasuke mod), with Doom Spear, Chaos Control and Chaos Blast as their own entries.
- New Ultimate Life Form icon (the inhibitor rings).
- Chaos Power's icon is now the Doom eye; while held it still switches to Chaos Control and Chaos Blast.
- Shorter, cleaner skill descriptions; the Doom details moved to the new entries.
- Doom Spears hit 25% harder.

## 1.5.5
- While holding Chaos Power, its icon shows what releasing does: Doom Mode, then Chaos Control, then Chaos Blast.

## 1.5.4
- Chaos Blast icon: the Chaos Power icon switches to it while you hold long enough to fire Chaos Blast.

## 1.5.3
- New icons for Chaos Snap, Chaos Control, Doom Mode and the Chaos Energy passive.

## 1.5.2
- New Chaos Spear and Doom Spear icons.

## 1.5.1
- New painted icons for Chaos Control, Chaos Spear, Doom Spear and Doom Mode, and a new Shadow portrait.

## 1.5.0
- New skill icons and mod icon, drawn for this mod: Chaos Energy (gold ring), Chaos Snap (lock-on), Chaos Spear (lightning), Chaos Boost (hover shoe), Chaos Power (green Chaos Emerald), Ultimate Life Form (inhibitor rings).
- In Doom Mode / Ultimate Life Form the Chaos Spear and Chaos Power icons switch to Doom Spear and the Doom eye.

## 1.4.11
- Chaos Spear, Chaos Control, Chaos Blast, Doom Mode and Ultimate Life Form voice lines are about 15% louder so they cut through the game's noise.

## 1.4.10
- Chaos Spear and homing attack / Chaos Snap lines now stack on top of each other (spam them for a Shadow choir). Other lines still cut each other off.

## 1.4.9
- Skill voice lines now play every time: Chaos Spear, homing attack / Chaos Snap, Chaos Control, Chaos Blast, Doom Mode, Ultimate Life Form. A new line cuts off the one he is still saying, so they never overlap.

## 1.4.8
- More voice lines (33 clips): Chaos Blast, item pickups (always for red / yellow / lunar / void items, sometimes for white / green), teleporter start and finish, and victory.
- More variety for Doom Mode, Ultimate Life Form, boss kills and low health.

## 1.4.7
- Shadow now has his own voice lines from Sonic X Shadow Generations, built into the mod (no extra download).
- 23 clips: character select, stage start, homing attack / Chaos Snap, Chaos Spear, Chaos Control, Doom Mode, Ultimate Life Form, getting hurt, low health, boss kills, level up and death. Lines with several clips pick one at random.
- He won't talk over himself, and attack lines have a chance + cooldown so he isn't chatty. "Voice Lines" option turns them off.

## 1.4.6
- Voice lines: if ShadowSoundbank.sound (from ShadowVoiceMod by Dannyduartemgs) is anywhere in the plugins folder, Shadow speaks: character select, spawn, Chaos Spear, Chaos Power, getting hurt, low health, level up, teleporter, victory, death. Can be turned off in the options ("Voice Lines").

## 1.4.5
- Chaos Control: time now slows gradually over 2 seconds (10% -> 30% -> 60% -> 80%) with a green screen tint that fades in alongside it. Lasts 11 seconds (was 8).
- Removed the countdown timers from the hold hint.
- Doom Mode: fainter, darker red glow.

## 1.4.4
- New skill names (purple) and shorter descriptions; Doom Mode parts in red. Chaos Snap, Chaos Spear, Chaos Boost, Chaos Power, Chaos Energy, Ultimate Life Form [X].

## 1.4.3
- Doom Mode lifesteal: heal 1% of damage dealt, +0.1% per level (about 3.9% at level 30). Ultimate Life Form: 1.5x.

## 1.4.2
- Doom Mode lasts 10s at level 1, +0.7s per level (about 30s at level 30).

## 1.4.1
- Chaos Mode (tap the special) is now Doom Mode: deep crimson glow and dark red flames, Doom Spears and Doom Blast.
- Doom Mode starts weaker and grows: +20% damage/attack speed (+3% per level), +15% move speed (+1% per level), +5 armor (+1 per level), regen, +1% damage/attack speed and +0.5 armor per item. Lasts 8s, +0.5s per level.
- Limiters off (X) is the Ultimate Life Form: golden glow, 1.5x the Doom Mode buffs, Doom Powers, lasts longer as you level (drain 7/s at level 1, ~2.5/s at level 30), kills refill it.

## 1.3.0
- Limiters off is now the Ultimate Life Form:
  - +1% damage and attack speed and +0.5 armor for every item you hold (up to 150 items).
  - Kills refill the gauge (1, elites 3, bosses 15), so it lasts longer in big fights.
- Chaos Blast grows +2.5% per level, and 50% bigger in Ultimate Life Form (up to 150m).

## 1.2.1
- Limiter Release no longer locks you in place: the limiters come off right away and the ring animation plays only while you stand still (move, jump or attack to cancel it), like Chaos Mode.

## 1.2.0
- Doom Powers while limiters are off:
  - Doom Spear: near-black spears with a crimson core. Each hit adds a Doom mark and heals you a little. 10 marks burst for 20% max health (6% on bosses). Marks spread when a marked enemy dies.
  - Doom Blast: Chaos Blast turns black/crimson, tentacles drag enemies in, every hit adds Doom marks.

## 1.1.0
- Better late-game scaling:
  - Chaos Snap (homing attack): invincible during the strike; attack speed adds extra slashes (150% each, can trigger items) and makes the snap quicker.
  - Chaos Spear: attack speed adds more spears (up to double).
  - Chaos Mode / Limiter Release: +2% damage and attack speed per level on top of the base bonus.

## 1.0.0
- First standalone release. Can be installed alongside the original Sonic mod.
