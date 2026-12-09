using RoR2;
using UnityEngine;

namespace ShadowTheHedgehog.Components
{
    // A see-through snapshot of Shadow's pose that fades out where he was (Chaos Snap).
    // Purely visual: made locally on every player's game, nothing to do with hit boxes or the network.
    public class Afterimage : MonoBehaviour
    {
        public static float lifetime = 0.45f;
        private static Material baseMaterial;

        private Material material;
        private Mesh mesh;
        private Color color;
        private float age;

        public static void Spawn(Transform modelTransform, Color color)
        {
            try
            {
                if (!modelTransform) return;
                CharacterModel model = modelTransform.GetComponent<CharacterModel>();
                if (!model || model.invisibilityCount > 0) return;
                if (!baseMaterial)
                {
                    baseMaterial = LegacyResourcesAPI.Load<Material>("Materials/matHuntressFlashBright");
                    if (!baseMaterial) baseMaterial = LegacyResourcesAPI.Load<Material>("Materials/matOnHelfire");
                    if (!baseMaterial) return;
                }
                foreach (CharacterModel.RendererInfo info in model.baseRendererInfos)
                {
                    SkinnedMeshRenderer skinned = info.renderer as SkinnedMeshRenderer;
                    if (!skinned || !skinned.enabled || !skinned.gameObject.activeInHierarchy || !skinned.sharedMesh) continue;

                    Mesh baked = new Mesh();
                    skinned.BakeMesh(baked, true);
                    GameObject go = new GameObject("ShadowAfterimage");
                    go.transform.SetPositionAndRotation(skinned.transform.position, skinned.transform.rotation);
                    go.AddComponent<MeshFilter>().sharedMesh = baked;
                    MeshRenderer renderer = go.AddComponent<MeshRenderer>();
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    renderer.receiveShadows = false;

                    Afterimage image = go.AddComponent<Afterimage>();
                    image.mesh = baked;
                    image.color = color;
                    image.material = new Material(baseMaterial);
                    Material[] mats = new Material[Mathf.Max(1, baked.subMeshCount)];
                    for (int i = 0; i < mats.Length; i++) mats[i] = image.material;
                    renderer.sharedMaterials = mats;
                    image.Apply(1f);
                }
            }
            catch (System.Exception e)
            {
                Log.Warning("Afterimage skipped: " + e.Message); // never let a visual break the skill
            }
        }

        private void Apply(float strength)
        {
            if (!this.material) return;
            Color c = this.color * strength;
            c.a = strength;
            if (this.material.HasProperty("_TintColor")) this.material.SetColor("_TintColor", c);
            if (this.material.HasProperty("_Color")) this.material.SetColor("_Color", c);
        }

        private void Update()
        {
            this.age += Time.deltaTime;
            float t = Mathf.Clamp01(1f - this.age / lifetime);
            Apply(t * t);
            if (this.age >= lifetime) Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (this.mesh) Destroy(this.mesh);
            if (this.material) Destroy(this.material);
        }
    }
}
