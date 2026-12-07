using HedgehogUtils.Forms;
using HedgehogUtils.Forms.SuperForm;
using RoR2;
using ShadowTheHedgehog.Modules;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShadowTheHedgehog.Components
{
    // Glowing jet-shoe trails while sprinting, like the games.
    // Adapted from CAG774's ShadowTheHedgehog mod (Apache 2.0): the hole positions on Shadow's shoes,
    // the trail look and when it shows are his. See CREDITS.md.
    public class ShadowJetTrails : MonoBehaviour
    {
        // ---- Values you can tune ----
        public static float trailTime = 0.09f;      // how long the trail is (seconds)
        public static float trailWidth = 0.09f;
        public static float minSpeed = 3f;          // horizontal speed needed to show them
        public static Gradient trailColors = MakeGradient(); // yellow-white -> orange -> red

        private static readonly Vector3[] heelHoles =
        {
            new Vector3(0.148f, 0.016f, -0.089f),
            new Vector3(0.148f, 0.016f, -0.014f)
        };

        private static readonly Vector3[] toeHoles =
        {
            new Vector3(0.148f, 0.016f, 0.158f),
            new Vector3(0.148f, 0.016f, 0.225f),
            new Vector3(0.148f, 0.034f, 0.301f)
        };

        private static Material trailMaterial;
        private readonly List<TrailRenderer> trails = new List<TrailRenderer>();
        private CharacterModel characterModel;
        private FormComponent formComponent;
        private bool emitting = true;

        private static Gradient MakeGradient()
        {
            Gradient g = new Gradient();
            g.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1f, 0.95f, 0.65f), 0f),
                    new GradientColorKey(new Color(1f, 0.55f, 0.08f), 0.3f),
                    new GradientColorKey(new Color(0.95f, 0.18f, 0.02f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(0.8f, 0.4f),
                    new GradientAlphaKey(0f, 1f)
                });
            return g;
        }

        private void Start()
        {
            this.characterModel = GetComponentInParent<CharacterModel>();
            SkinnedMeshRenderer shoes = null;
            foreach (SkinnedMeshRenderer r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (r.sharedMesh && (r.sharedMesh == ShadowModel.mesh || r.sharedMesh.name.StartsWith("SonicMesh")))
                {
                    shoes = r;
                    if (r.sharedMesh == ShadowModel.mesh) break;
                }
            }
            if (!shoes || !shoes.sharedMesh)
            {
                enabled = false;
                return;
            }
            Matrix4x4[] bindposes = shoes.sharedMesh.bindposes;
            Transform[] bones = shoes.bones;
            AddHoles(bones, bindposes, "Foot_R", heelHoles, 1f);
            AddHoles(bones, bindposes, "Toe_R", toeHoles, 1f);
            AddHoles(bones, bindposes, "Foot_L", heelHoles, -1f);
            AddHoles(bones, bindposes, "Toe_L", toeHoles, -1f);
            SetEmitting(false);
        }

        private void AddHoles(Transform[] bones, Matrix4x4[] bindposes, string boneName, Vector3[] holes, float side)
        {
            int bone = -1;
            for (int i = 0; i < bones.Length && i < bindposes.Length; i++)
            {
                if (bones[i] && bones[i].name == boneName)
                {
                    bone = i;
                    break;
                }
            }
            if (bone < 0) return;

            foreach (Vector3 hole in holes)
            {
                Vector3 meshPoint = new Vector3(hole.x * side, hole.y - 0.01f, hole.z);
                GameObject holeObject = new GameObject("ShadowJetTrail");
                holeObject.transform.SetParent(bones[bone], false);
                holeObject.transform.localPosition = bindposes[bone].MultiplyPoint3x4(meshPoint);

                TrailRenderer trail = holeObject.AddComponent<TrailRenderer>();
                trail.time = trailTime;
                trail.minVertexDistance = 0.02f;
                trail.widthMultiplier = 1f;
                trail.widthCurve = new AnimationCurve(new Keyframe(0f, trailWidth), new Keyframe(1f, 0f));
                trail.colorGradient = trailColors;
                trail.material = GetMaterial();
                trail.shadowCastingMode = ShadowCastingMode.Off;
                trail.receiveShadows = false;
                trail.numCapVertices = 2;
                this.trails.Add(trail);
            }
        }

        private static Material GetMaterial()
        {
            if (!trailMaterial)
            {
                Material bundleTrail = ShadowTheHedgehog.Modules.Assets.mainAssetBundle ? ShadowTheHedgehog.Modules.Assets.mainAssetBundle.LoadAsset<Material>("matTrail1") : null;
                trailMaterial = bundleTrail ? new Material(bundleTrail) : new Material(Shader.Find("Sprites/Default"));
                trailMaterial.name = "matShadowJetTrail";
                trailMaterial.SetColor("_Color", new Color(2f, 1.6f, 1.2f, 1f)); // over-bright so it glows
                if (trailMaterial.HasProperty("_SrcBlend")) trailMaterial.SetInt("_SrcBlend", 5); // additive
                if (trailMaterial.HasProperty("_DstBlend")) trailMaterial.SetInt("_DstBlend", 1);
                if (trailMaterial.HasProperty("_ZWrite")) trailMaterial.SetInt("_ZWrite", 0);
                trailMaterial.renderQueue = 3100;
            }
            return trailMaterial;
        }

        private void SetEmitting(bool on)
        {
            if (on == this.emitting) return;
            this.emitting = on;
            foreach (TrailRenderer trail in this.trails)
            {
                if (trail) trail.emitting = on;
            }
        }

        private void LateUpdate()
        {
            CharacterBody body = this.characterModel ? this.characterModel.body : null;
            if (body && !this.formComponent) this.formComponent = body.GetComponent<FormComponent>();
            bool super = this.formComponent && this.formComponent.activeForm == SuperFormDef.superFormDef;

            bool show = false;
            if (body && !super && body.healthComponent && body.healthComponent.alive && body.isSprinting
                && body.characterMotor && body.characterMotor.isGrounded)
            {
                Vector3 velocity = body.characterMotor.velocity;
                velocity.y = 0f;
                show = velocity.sqrMagnitude > minSpeed * minSpeed;
            }
            SetEmitting(show);
        }
    }
}
