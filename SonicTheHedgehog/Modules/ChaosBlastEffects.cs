using R2API;
using RoR2;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace SonicTheHedgehog.Modules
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
        public static GameObject burstEffect;
        public static GameObject chaosBlinkEffect;     // red flash for Chaos Snap / Chaos Control
        public static Material chaosModeOverlay;       // red glow on Shadow's body in Chaos Mode
        public static Color chaosModeGlowColor = new Color(1f, 0.15f, 0.08f, 1f);

        private static Texture2D ramp;

        public static void Create()
        {
            ramp = MakeRamp();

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

            // Red body glow for Chaos Mode (the game's energized glow, recolored)
            Material energized = LegacyResourcesAPI.Load<Material>("Materials/matMercEnergized");
            if (energized)
            {
                chaosModeOverlay = new Material(energized);
                chaosModeOverlay.name = "matShadowChaosMode";
                if (chaosModeOverlay.HasProperty("_TintColor")) chaosModeOverlay.SetColor("_TintColor", chaosModeGlowColor);
                if (chaosModeOverlay.HasProperty("_Color")) chaosModeOverlay.SetColor("_Color", chaosModeGlowColor);
                if (chaosModeOverlay.HasProperty("_RemapTex")) chaosModeOverlay.SetTexture("_RemapTex", ramp);
            }

            GameObject sphere = Load("RoR2/Base/Vagrant/VagrantNovaAreaIndicator.prefab");
            if (sphere)
            {
                areaIndicator = PrefabAPI.InstantiateClone(sphere, "ShadowChaosBlastArea", false);
                // We control its size and lifetime ourselves
                foreach (ObjectScaleCurve curve in areaIndicator.GetComponentsInChildren<ObjectScaleCurve>(true)) Object.DestroyImmediate(curve);
                foreach (DestroyOnTimer timer in areaIndicator.GetComponentsInChildren<DestroyOnTimer>(true)) Object.DestroyImmediate(timer);
                Recolor(areaIndicator);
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

        private static Texture2D MakeRamp()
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
