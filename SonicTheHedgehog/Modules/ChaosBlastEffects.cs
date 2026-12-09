using R2API;
using RoR2;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace ShadowTheHedgehog.Modules
{
    // Red/black Chaos Blast visuals, made in code from the game's own effects:
    //   areaIndicator: the Wandering Vagrant's nova warning sphere (we scale it ourselves)
    //   burstEffect:   the Wandering Vagrant's tracking bomb explosion
    // Both are cloned and recolored with a black -> dark red -> red color ramp.
    public static class ChaosBlastEffects
    {
        // ---- Colors: tweak freely ----
        public static Color mainColor = new Color(0.9f, 0.05f, 0.05f, 1f);
        public static Color[] rampColors =
        {
            new Color(0f, 0f, 0f, 0f),          // faint parts: black / see-through
            new Color(0.08f, 0f, 0f, 0.6f),     // dark
            new Color(0.55f, 0f, 0f, 0.9f),     // deep red
            new Color(1f, 0.08f, 0.05f, 1f),    // Shadow red
            new Color(1f, 0.55f, 0.45f, 1f),    // hottest spots, almost white
        };

        public static GameObject areaIndicator;
        public static GameObject superAreaIndicator; // Super Chaos Blast warning sphere: orange-gold
        public static Color superBlastColor = new Color(1f, 0.6f, 0.1f, 1f);
        public static Color[] superBlastRampColors =
        {
            new Color(0f, 0f, 0f, 0f),
            new Color(0.4f, 0.15f, 0f, 0.6f),    // deep orange
            new Color(1f, 0.5f, 0.05f, 0.9f),    // orange
            new Color(1f, 0.78f, 0.2f, 1f),      // gold
            new Color(1f, 0.96f, 0.75f, 1f),     // hottest spots, almost white
        };
        public static GameObject burstEffect;
        public static GameObject chaosBlinkEffect;     // red flash for Chaos Snap / Chaos Control
        public static GameObject menuEntranceEffect;   // green Chaos Control flash when Shadow appears in character select
        public static Material chaosModeOverlay;       // red glow on Shadow's body in Chaos Mode
        public static Color chaosModeGlowColor = new Color(1f, 0.15f, 0.08f, 1f);
        public static GameObject chaosControlFlash;    // light blue flash for the air Chaos Control
        public static GameObject chaosBlinkBlueEffect; // light blue Chaos Snap flash (Ultimate Life Form / Super)
        public static Color chaosBlue = new Color(0.35f, 0.75f, 1f, 1f); // Chaos Control light blue
        public static Color chaosControlColor = new Color(0.973f, 0.635f, 0.173f, 1f); // Shadow orange
        public static Color[] orangeRampColors =
        {
            new Color(0f, 0f, 0f, 0f),
            new Color(0.25f, 0.08f, 0f, 0.6f),
            new Color(0.85f, 0.4f, 0.05f, 0.9f),
            new Color(1f, 0.7f, 0.2f, 1f),
            new Color(1f, 0.95f, 0.75f, 1f),
        };
        public static Color homingColor = new Color(1f, 0.1f, 0.05f, 1f); // homing attack launch/hit/trail
        public static BurnEffectController.EffectParams chaosModeFire;
        public static Color chaosFireColor = new Color(0.55f, 0.02f, 0.02f, 1f); // dark red Doom Mode flames
        public static Color chaosFireOverlayColor = new Color(0.25f, 0.01f, 0.01f, 1f); // the flames' tint on the body: faint so his black stays black
        public static Color[] darkRedRampColors =
        {
            new Color(0f, 0f, 0f, 0f),
            new Color(0.12f, 0f, 0f, 0.6f),
            new Color(0.35f, 0f, 0f, 0.85f),
            new Color(0.65f, 0.02f, 0.02f, 1f),
            new Color(0.9f, 0.12f, 0.08f, 1f),   // hottest spots stay red, never yellow
        };
        public static Material limiterGlowOverlay;
        public static Material doomModeOverlay;      // Doom Mode body glow: dark crimson, faint so he doesn't wash out
        public static Color doomModeGlowColor = new Color(0.22f, 0.0f, 0.02f, 1f);   // yellow body glow with limiters off (rings mode)
        public static Color limiterGlowColor = new Color(1f, 0.82f, 0.2f, 1f);
        public static Color[] yellowRampColors =
        {
            new Color(0f, 0f, 0f, 0f),
            new Color(0.3f, 0.2f, 0f, 0.5f),
            new Color(0.9f, 0.7f, 0.1f, 0.85f),
            new Color(1f, 0.88f, 0.3f, 1f),
            new Color(1f, 1f, 0.8f, 1f),
        };
        private static Texture2D darkRedRamp;
        private static Texture2D yellowRamp;  // red flames on the body in Chaos Mode

        private static Texture2D ramp;
        private static Texture2D orangeRamp;

        public static void Create()
        {
            ramp = MakeRamp(rampColors);
            orangeRamp = MakeRamp(orangeRampColors);
            darkRedRamp = MakeRamp(darkRedRampColors);
            yellowRamp = MakeRamp(yellowRampColors);

            // Homing attack effects: Sonic's blue -> Shadow's red (same prefabs, recolored in place)
            HueShift(Assets.homingAttackLaunchEffect, homingColor);
            HueShift(Assets.homingAttackHitEffect, homingColor);
            HueShift(Assets.homingAttackTrailEffect, homingColor);

            // Red Chaos Snap / Chaos Control flash (the Huntress blink, recolored)
            GameObject blink = Load("RoR2/Base/Huntress/HuntressBlinkEffect.prefab");
            if (blink)
            {
                chaosBlinkEffect = PrefabAPI.InstantiateClone(blink, "ShadowChaosBlinkEffect", false);
                Recolor(chaosBlinkEffect);
                EffectComponent blinkComponent = chaosBlinkEffect.GetComponent<EffectComponent>();
                if (blinkComponent)
                {
                    blinkComponent.soundName = "";
                    Modules.Content.AddEffectDef(new EffectDef
                    {
                        prefab = chaosBlinkEffect,
                        prefabEffectComponent = blinkComponent,
                        prefabName = chaosBlinkEffect.name,
                        prefabVfxAttributes = chaosBlinkEffect.GetComponent<VFXAttributes>(),
                        spawnSoundEventName = ""
                    });
                }
            }

            // Light blue Chaos Snap flash (Ultimate Life Form / Super Shadow)
            if (blink)
            {
                chaosBlinkBlueEffect = PrefabAPI.InstantiateClone(blink, "ShadowChaosBlinkBlueEffect", false);
                Recolor(chaosBlinkBlueEffect, chaosBlue, MakeRamp(new Color[]
                {
                    new Color(0f, 0f, 0f, 0f),
                    new Color(0.05f, 0.2f, 0.45f, 0.8f),
                    new Color(0.35f, 0.75f, 1f, 1f),
                    new Color(0.85f, 0.95f, 1f, 1f),
                }));
                EffectComponent blueComponent = chaosBlinkBlueEffect.GetComponent<EffectComponent>();
                if (blueComponent)
                {
                    blueComponent.soundName = "";
                    Modules.Content.AddEffectDef(new EffectDef
                    {
                        prefab = chaosBlinkBlueEffect,
                        prefabEffectComponent = blueComponent,
                        prefabName = chaosBlinkBlueEffect.name,
                        prefabVfxAttributes = chaosBlinkBlueEffect.GetComponent<VFXAttributes>(),
                        spawnSoundEventName = ""
                    });
                }
            }

            // Light blue Chaos Control flash for the character select entrance
            if (blink)
            {
                menuEntranceEffect = PrefabAPI.InstantiateClone(blink, "ShadowMenuEntranceEffect", false);
                Recolor(menuEntranceEffect, chaosBlue, MakeRamp(new Color[]
                {
                    new Color(0f, 0f, 0f, 0f),
                    new Color(0.05f, 0.2f, 0.45f, 0.8f),
                    new Color(0.35f, 0.75f, 1f, 1f),
                    new Color(0.85f, 0.95f, 1f, 1f),
                }));
                EffectComponent entranceComponent = menuEntranceEffect.GetComponent<EffectComponent>();
                if (entranceComponent)
                {
                    entranceComponent.soundName = "";
                    entranceComponent.applyScale = true;
                    Modules.Content.AddEffectDef(new EffectDef
                    {
                        prefab = menuEntranceEffect,
                        prefabEffectComponent = entranceComponent,
                        prefabName = menuEntranceEffect.name,
                        prefabVfxAttributes = menuEntranceEffect.GetComponent<VFXAttributes>(),
                        spawnSoundEventName = ""
                    });
                }
            }

            // Orange Chaos Control flash (air boost teleport)
            if (blink)
            {
                chaosControlFlash = PrefabAPI.InstantiateClone(blink, "ShadowChaosControlFlash", false);
                Recolor(chaosControlFlash, chaosBlue, MakeRamp(new Color[]
                {
                    new Color(0f, 0f, 0f, 0f),
                    new Color(0.05f, 0.2f, 0.45f, 0.8f),
                    new Color(0.35f, 0.75f, 1f, 1f),
                    new Color(0.85f, 0.95f, 1f, 1f),
                }));
                EffectComponent flashComponent = chaosControlFlash.GetComponent<EffectComponent>();
                if (flashComponent)
                {
                    flashComponent.soundName = "";
                    Modules.Content.AddEffectDef(new EffectDef
                    {
                        prefab = chaosControlFlash,
                        prefabEffectComponent = flashComponent,
                        prefabName = chaosControlFlash.name,
                        prefabVfxAttributes = chaosControlFlash.GetComponent<VFXAttributes>(),
                        spawnSoundEventName = ""
                    });
                }
            }

            // Red body glow for Chaos Mode (the game's energized glow, recolored)
            Material energized = LegacyResourcesAPI.Load<Material>("Materials/matMercEnergized");
            if (energized)
            {
                chaosModeOverlay = new Material(energized);
                chaosModeOverlay.name = "matShadowChaosMode";
                if (chaosModeOverlay.HasProperty("_TintColor")) chaosModeOverlay.SetColor("_TintColor", chaosModeGlowColor);
                if (chaosModeOverlay.HasProperty("_Color")) chaosModeOverlay.SetColor("_Color", chaosModeGlowColor);
                if (chaosModeOverlay.HasProperty("_RemapTex")) chaosModeOverlay.SetTexture("_RemapTex", ramp);

                // Doom Mode: deep crimson glow
                doomModeOverlay = new Material(energized);
                doomModeOverlay.name = "matShadowDoomMode";
                if (doomModeOverlay.HasProperty("_TintColor")) doomModeOverlay.SetColor("_TintColor", doomModeGlowColor);
                if (doomModeOverlay.HasProperty("_Color")) doomModeOverlay.SetColor("_Color", doomModeGlowColor);
                if (doomModeOverlay.HasProperty("_RemapTex")) doomModeOverlay.SetTexture("_RemapTex", darkRedRamp);

                // Yellow glow (unused now, kept for tweaking)
                limiterGlowOverlay = new Material(energized);
                limiterGlowOverlay.name = "matShadowLimiterGlow";
                if (limiterGlowOverlay.HasProperty("_TintColor")) limiterGlowOverlay.SetColor("_TintColor", limiterGlowColor);
                if (limiterGlowOverlay.HasProperty("_Color")) limiterGlowOverlay.SetColor("_Color", limiterGlowColor);
                if (limiterGlowOverlay.HasProperty("_RemapTex")) limiterGlowOverlay.SetTexture("_RemapTex", yellowRamp);
            }

            GameObject sphere = Load("RoR2/Base/Vagrant/VagrantNovaAreaIndicator.prefab");
            if (sphere)
            {
                areaIndicator = PrefabAPI.InstantiateClone(sphere, "ShadowChaosBlastArea", false);
                // We control its size and lifetime ourselves
                foreach (ObjectScaleCurve curve in areaIndicator.GetComponentsInChildren<ObjectScaleCurve>(true)) Object.DestroyImmediate(curve);
                foreach (DestroyOnTimer timer in areaIndicator.GetComponentsInChildren<DestroyOnTimer>(true)) Object.DestroyImmediate(timer);
                Recolor(areaIndicator);

                superAreaIndicator = PrefabAPI.InstantiateClone(sphere, "ShadowSuperChaosBlastArea", false);
                foreach (ObjectScaleCurve curve in superAreaIndicator.GetComponentsInChildren<ObjectScaleCurve>(true)) Object.DestroyImmediate(curve);
                foreach (DestroyOnTimer timer in superAreaIndicator.GetComponentsInChildren<DestroyOnTimer>(true)) Object.DestroyImmediate(timer);
                Recolor(superAreaIndicator, superBlastColor, MakeRamp(superBlastRampColors));
            }

            GameObject explosion = Load("RoR2/Base/Vagrant/VagrantTrackingBombExplosion.prefab")
                ?? Load("RoR2/Base/Common/VFX/OmniExplosionVFX.prefab");
            if (explosion)
            {
                burstEffect = PrefabAPI.InstantiateClone(explosion, "ShadowChaosBlastBurst", false);
                Recolor(burstEffect);
                EffectComponent effectComponent = burstEffect.GetComponent<EffectComponent>();
                if (effectComponent)
                {
                    effectComponent.applyScale = true;
                    effectComponent.soundName = ""; // we play our own sounds
                }
                if (effectComponent)
                {
                    Modules.Content.AddEffectDef(new EffectDef
                    {
                        prefab = burstEffect,
                        prefabEffectComponent = effectComponent,
                        prefabName = burstEffect.name,
                        prefabVfxAttributes = burstEffect.GetComponent<VFXAttributes>(),
                        spawnSoundEventName = ""
                    });
                }
            }

            // Doom Powers (limiters off): black/crimson versions of the Chaos Blast effects
            DoomPowers.CreateEffects(areaIndicator, burstEffect, ChaosSpearGhost.doomGlow);
        }

        private static GameObject Load(string path)
        {
            try
            {
                return Addressables.LoadAssetAsync<GameObject>(path).WaitForCompletion();
            }
            catch (System.Exception e)
            {
                Log.Warning("[Shadow] Couldn't load " + path + ": " + e.Message);
                return null;
            }
        }

        // Red flames for Chaos Mode: the game's burning effect, recolored. Made on first use
        // because the game sets up BurnEffectController.normalEffect after our content loads.
        public static BurnEffectController.EffectParams GetChaosModeFire()
        {
            if (chaosModeFire == null && BurnEffectController.normalEffect != null)
            {
                BurnEffectController.EffectParams normal = BurnEffectController.normalEffect;
                GameObject fire = null;
                if (normal.fireEffectPrefab)
                {
                    fire = PrefabAPI.InstantiateClone(normal.fireEffectPrefab, "ShadowChaosModeFire", false);
                    Recolor(fire, chaosFireColor, darkRedRamp);
                    HueShift(fire, chaosFireColor);
                }
                Material overlay = null;
                if (normal.overlayMaterial)
                {
                    overlay = new Material(normal.overlayMaterial);
                    if (overlay.HasProperty("_TintColor")) overlay.SetColor("_TintColor", chaosFireOverlayColor);
                    if (overlay.HasProperty("_Color")) overlay.SetColor("_Color", chaosFireOverlayColor);
                    if (overlay.HasProperty("_RemapTex")) overlay.SetTexture("_RemapTex", darkRedRamp);
                }
                chaosModeFire = new BurnEffectController.EffectParams
                {
                    fireEffectPrefab = fire,
                    overlayMaterial = overlay,
                    startSound = null,
                    stopSound = null
                };
            }
            return chaosModeFire;
        }

        // Swap the hue of every particle/light color to 'target', keeping brightness and alpha,
        // so white stays white, black stays black and blue becomes the target color.
        public static void HueShift(GameObject effect, Color target)
        {
            if (!effect) return;
            foreach (ParticleSystem ps in effect.GetComponentsInChildren<ParticleSystem>(true))
            {
                ParticleSystem.MainModule main = ps.main;
                main.startColor = Shift(main.startColor, target);
                ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
                if (col.enabled) col.color = Shift(col.color, target);
                ParticleSystem.TrailModule trails = ps.trails;
                if (trails.enabled)
                {
                    trails.colorOverLifetime = Shift(trails.colorOverLifetime, target);
                    trails.colorOverTrail = Shift(trails.colorOverTrail, target);
                }
            }
            foreach (TrailRenderer trail in effect.GetComponentsInChildren<TrailRenderer>(true))
            {
                trail.colorGradient = Shift(trail.colorGradient, target);
            }
            foreach (Light light in effect.GetComponentsInChildren<Light>(true))
            {
                light.color = Shift(light.color, target);
            }
        }

        private static Color Shift(Color c, Color target)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            Color.RGBToHSV(target, out float th, out float ts, out float tv);
            Color result = Color.HSVToRGB(th, Mathf.Clamp01(s * ts), v, true);
            result.a = c.a;
            return result;
        }

        private static Gradient Shift(Gradient g, Color target)
        {
            if (g == null) return null;
            GradientColorKey[] keys = g.colorKeys;
            for (int i = 0; i < keys.Length; i++) keys[i].color = Shift(keys[i].color, target);
            Gradient n = new Gradient();
            n.mode = g.mode;
            n.SetKeys(keys, g.alphaKeys);
            return n;
        }

        private static ParticleSystem.MinMaxGradient Shift(ParticleSystem.MinMaxGradient m, Color target)
        {
            switch (m.mode)
            {
                case ParticleSystemGradientMode.Color:
                    return new ParticleSystem.MinMaxGradient(Shift(m.color, target));
                case ParticleSystemGradientMode.TwoColors:
                    return new ParticleSystem.MinMaxGradient(Shift(m.colorMin, target), Shift(m.colorMax, target));
                case ParticleSystemGradientMode.Gradient:
                    return new ParticleSystem.MinMaxGradient(Shift(m.gradient, target));
                case ParticleSystemGradientMode.TwoGradients:
                    return new ParticleSystem.MinMaxGradient(Shift(m.gradientMin, target), Shift(m.gradientMax, target));
                case ParticleSystemGradientMode.RandomColor:
                    ParticleSystem.MinMaxGradient r = new ParticleSystem.MinMaxGradient(Shift(m.gradient, target));
                    r.mode = ParticleSystemGradientMode.RandomColor;
                    return r;
            }
            return m;
        }

        public static Texture2D MakeRampTexture(Color[] colors) => MakeRamp(colors);

        private static Texture2D MakeRamp(Color[] rampColors)
        {
            Texture2D tex = new Texture2D(256, 8, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int x = 0; x < 256; x++)
            {
                float t = x / 255f * (rampColors.Length - 1);
                int i = Mathf.Min(rampColors.Length - 2, Mathf.FloorToInt(t));
                Color c = Color.Lerp(rampColors[i], rampColors[i + 1], t - i);
                for (int y = 0; y < 8; y++) tex.SetPixel(x, y, c);
            }
            tex.Apply();
            return tex;
        }

        public static void Recolor(GameObject effect)
        {
            Recolor(effect, mainColor, ramp);
        }

        public static void Recolor(GameObject effect, Color mainColor, Texture2D ramp)
        {
            foreach (ParticleSystem ps in effect.GetComponentsInChildren<ParticleSystem>(true))
            {
                ParticleSystem.MainModule main = ps.main;
                float alpha = main.startColor.color.a;
                Color start = mainColor;
                start.a = alpha > 0f ? alpha : 1f;
                main.startColor = start;

                ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
                if (col.enabled)
                {
                    // Keep the fade-out, swap the colors for red -> black
                    Gradient old = col.color.gradient;
                    Gradient g = new Gradient();
                    g.SetKeys(
                        new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.4f, 0.4f, 0.4f), 1f) },
                        old != null ? old.alphaKeys : new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
                    col.color = g;
                }
            }

            foreach (Renderer renderer in effect.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = renderer.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (!mats[i]) continue;
                    Material m = new Material(mats[i]);
                    if (m.HasProperty("_TintColor")) m.SetColor("_TintColor", mainColor);
                    if (m.HasProperty("_Color")) m.SetColor("_Color", mainColor);
                    if (m.HasProperty("_RemapTex")) m.SetTexture("_RemapTex", ramp);
                    mats[i] = m;
                }
                renderer.sharedMaterials = mats;
            }

            foreach (Light light in effect.GetComponentsInChildren<Light>(true))
            {
                light.color = mainColor;
            }
        }
    }
}
