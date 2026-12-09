using R2API;
using RoR2;
using RoR2.Projectile;
using UnityEngine;

namespace ShadowTheHedgehog.Modules
{
    // Builds the Chaos Spear look in code from the game's own glow material:
    // a bright stretched core, a fading trail, flickering energy sparks and a light.
    // Yellow for normal spears, red for limiters-off spears.
    public static class ChaosSpearGhost
    {
        public static Color yellow = new Color(1f, 0.9f, 0.15f, 1f);
        public static Color red = new Color(1f, 0.15f, 0.08f, 1f);

        public static GameObject yellowGhost;
        public static GameObject redGhost;
        public static GameObject doomGhost;   // Doom Spear: the normal spear, a bit more orange, with a dark smoke trail
        public static GameObject superGhost;  // Super Shadow's spears: red-orange
        public static Color doomOrange = new Color(1f, 0.62f, 0.1f, 1f);
        public static Color superRedOrange = new Color(1f, 0.32f, 0.06f, 1f);
        public static Color superGold = new Color(1f, 0.74f, 0.12f, 1f);
        public static float superThickness = 1.8f; // Super spears are this much thicker
        public static Material doomGlow;
        public static Color doomCrimson = new Color(0.6f, 0.02f, 0.05f, 1f);

        private static Material baseGlow;

        public static void Create()
        {
            try
            {
                baseGlow = FindGlowMaterial();
                yellowGhost = Build("ShadowChaosSpearGhost", yellow);
                redGhost = Build("ShadowChaosSpearGhostRed", red);
                doomGlow = Glow(doomCrimson, false);
                doomGhost = Build("ShadowDoomSpearGhost", doomOrange, true);
                superGhost = Build("ShadowSuperSpearGhost", superGold, false, superThickness);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[Shadow] Chaos Spear look could not be built, using the default: " + e);
            }
        }

        // An additive "cloud remap" material from a base game explosion; falls back to a plain sprite shader
        private static Material FindGlowMaterial()
        {
            GameObject explosion = LegacyResourcesAPI.Load<GameObject>("Prefabs/Effects/OmniEffect/OmniExplosionVFX");
            if (explosion)
            {
                foreach (Renderer renderer in explosion.GetComponentsInChildren<Renderer>(true))
                {
                    foreach (Material material in renderer.sharedMaterials)
                    {
                        if (material && material.shader && material.shader.name.Contains("Cloud Remap")) return material;
                    }
                }
            }
            return null;
        }

        private static Material Glow(Color color) => Glow(color, true);

        private static Material Glow(Color color, bool whiteHot)
        {
            Material material = baseGlow ? new Material(baseGlow) : new Material(Shader.Find("Sprites/Default"));
            if (material.HasProperty("_TintColor")) material.SetColor("_TintColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", SoftDot());
            if (material.HasProperty("_RemapTex")) material.SetTexture("_RemapTex", Gradient(color, whiteHot));
            if (material.HasProperty("_Cloud1Tex")) material.SetTexture("_Cloud1Tex", Texture2D.whiteTexture);
            if (material.HasProperty("_Cloud2Tex")) material.SetTexture("_Cloud2Tex", Texture2D.whiteTexture);
            if (material.HasProperty("_Boost")) material.SetFloat("_Boost", 3f);
            if (material.HasProperty("_AlphaBoost")) material.SetFloat("_AlphaBoost", 1.5f);
            return material;
        }

        // Transparent -> colour -> white, used by the remap shader to colour the glow
        private static Texture2D Gradient(Color color, bool whiteHot = true)
        {
            Color hot = whiteHot ? Color.white : new Color(0.85f, 0.08f, 0.1f, 1f); // Doom: hottest parts stay crimson
            Texture2D texture = new Texture2D(64, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < 64; x++)
            {
                float t = x / 63f;
                Color c = t < 0.6f
                    ? new Color(color.r, color.g, color.b, Mathf.SmoothStep(0f, 1f, t / 0.6f))
                    : Color.Lerp(color, hot, (t - 0.6f) / 0.4f);
                texture.SetPixel(x, 0, c);
            }
            texture.Apply();
            return texture;
        }

        // Round soft spot, brightest in the middle
        private static Texture2D SoftDot()
        {
            const int size = 32;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - size / 2f + 0.5f) / (size / 2f);
                    float dy = (y - size / 2f + 0.5f) / (size / 2f);
                    float v = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    v = v * v;
                    texture.SetPixel(x, y, new Color(v, v, v, v));
                }
            }
            texture.Apply();
            return texture;
        }

        private static GameObject Build(string name, Color color, bool doom = false, float thick = 1f)
        {
            GameObject temp = new GameObject(name);
            GameObject ghost = PrefabAPI.InstantiateClone(temp, name, false);
            Object.Destroy(temp);

            ProjectileGhostController controller = ghost.AddComponent<ProjectileGhostController>();
            controller.inheritScaleFromProjectile = false;
            VFXAttributes vfx = ghost.AddComponent<VFXAttributes>();
            vfx.DoNotPool = true;

            Material glow = Glow(color);  // Doom Spear keeps the normal bright core; only its trail is dark
            Material black = null;
            if (doom)
            {
                Shader sprites = Shader.Find("Sprites/Default");
                if (sprites) black = new Material(sprites) { name = "matShadowDoomSmoke", color = new Color(0.02f, 0f, 0f, 0.9f) };
            }

            // Core: a long thin bright shape pointing forward
            GameObject core = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            core.name = "Core";
            Object.Destroy(core.GetComponent<Collider>());
            core.transform.SetParent(ghost.transform, false);
            core.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // capsule points along z (flight direction)
            core.transform.localScale = new Vector3(0.18f * thick, 0.9f * Mathf.Sqrt(thick), 0.18f * thick);
            MeshRenderer coreRenderer = core.GetComponent<MeshRenderer>();
            coreRenderer.sharedMaterial = glow;
            coreRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Fading trail behind it
            TrailRenderer trail = ghost.AddComponent<TrailRenderer>();
            trail.sharedMaterial = glow;
            trail.time = 0.12f;
            trail.minVertexDistance = 0.2f;
            trail.widthCurve = AnimationCurve.Linear(0f, 0.45f * thick, 1f, 0f);
            trail.startColor = color;
            trail.endColor = new Color(color.r, color.g, color.b, 0f);
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Doom: a wider black smoke trail around the crimson one
            if (black)
            {
                GameObject smoke = new GameObject("DoomSmoke");
                smoke.transform.SetParent(ghost.transform, false);
                TrailRenderer smokeTrail = smoke.AddComponent<TrailRenderer>();
                smokeTrail.sharedMaterial = black;
                smokeTrail.time = 0.22f;
                smokeTrail.minVertexDistance = 0.2f;
                smokeTrail.widthCurve = AnimationCurve.Linear(0f, 0.8f, 1f, 0.1f);
                smokeTrail.startColor = new Color(0.02f, 0f, 0f, 0.9f);
                smokeTrail.endColor = new Color(0f, 0f, 0f, 0f);
                smokeTrail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            // Flickering energy sparks around the trail
            ChaosSpearSparks sparks = ghost.AddComponent<ChaosSpearSparks>();
            sparks.lines = new LineRenderer[2];
            for (int i = 0; i < sparks.lines.Length; i++)
            {
                GameObject lineObject = new GameObject("Spark" + i);
                lineObject.transform.SetParent(ghost.transform, false);
                LineRenderer line = lineObject.AddComponent<LineRenderer>();
                line.sharedMaterial = black && i == 0 ? black : glow; // Doom: one black tendril, one crimson
                line.useWorldSpace = false;
                line.positionCount = ChaosSpearSparks.points;
                line.widthCurve = AnimationCurve.Linear(0f, 0.12f * thick, 1f, 0.02f);
                line.startColor = color;
                line.endColor = new Color(color.r, color.g, color.b, 0f);
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                sparks.lines[i] = line;
            }

            // Light so it glows on the ground and walls
            Light light = ghost.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = 6f * thick;
            light.intensity = doom ? 1.5f : 3f;
            sparks.flickerLight = light;

            return ghost;
        }
    }

    // Redraws a few jagged lines behind the spear many times a second, so it crackles
    public class ChaosSpearSparks : MonoBehaviour
    {
        public const int points = 6;
        public static float length = 2.2f;
        public static float jitter = 0.25f;
        public static float interval = 0.035f;

        public LineRenderer[] lines;
        public Light flickerLight;
        private float timer;

        private void Update()
        {
            this.timer -= Time.deltaTime;
            if (this.timer > 0f) return;
            this.timer = interval;

            if (this.lines != null)
            {
                foreach (LineRenderer line in this.lines)
                {
                    if (!line) continue;
                    for (int i = 0; i < points; i++)
                    {
                        float t = i / (points - 1f);
                        Vector3 offset = i == 0 ? Vector3.zero : (Vector3)(Random.insideUnitCircle * jitter * t);
                        line.SetPosition(i, new Vector3(offset.x, offset.y, -t * length)); // behind the spear
                    }
                }
            }
            if (this.flickerLight) this.flickerLight.intensity = Random.Range(2f, 4f);
        }
    }
}
