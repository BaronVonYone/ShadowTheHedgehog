using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace ShadowTheHedgehog.Modules
{
    // Shadow's model, textures and icons, packed inside this DLL (folder ShadowAssets in the project).
    // The mesh, textures, icons, sounds and animations come from CAG774's ShadowTheHedgehog mod (Apache 2.0, see CREDITS.md).
    // The mesh is weighted to Sonic's skeleton, so it uses Sonic's rig and the Shadow animations in ShadowAnimator.
    public static class ShadowModel
    {
        public static Mesh mesh;
        public static Texture2D texture;
        public static Texture2D superTexture;
        private static Mesh originalMesh;
        private static readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();

        // ---- Reading files packed in the DLL ----

        public static Stream Open(string fileName)
        {
            Assembly asm = typeof(ShadowModel).Assembly;
            string full = asm.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith("ShadowAssets." + fileName, StringComparison.OrdinalIgnoreCase));
            return full != null ? asm.GetManifestResourceStream(full) : null;
        }

        public static byte[] ReadBytes(string fileName)
        {
            using (Stream stream = Open(fileName))
            {
                if (stream == null)
                {
                    Log.Warning("[Shadow] missing packed file " + fileName);
                    return null;
                }
                using (MemoryStream memory = new MemoryStream())
                {
                    stream.CopyTo(memory);
                    return memory.ToArray();
                }
            }
        }

        public static Texture2D LoadTexture(string fileName, bool clamp = true)
        {
            byte[] bytes = ReadBytes(fileName);
            if (bytes == null) return null;
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, true);
            ImageConversion.LoadImage(tex, bytes);
            tex.name = Path.GetFileNameWithoutExtension(fileName);
            tex.wrapMode = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;
            return tex;
        }

        // Skill / survivor icons from ShadowAssets/Icons
        public static Sprite Icon(string name)
        {
            if (icons.TryGetValue(name, out Sprite cached)) return cached;
            Sprite sprite = null;
            Texture2D tex = LoadTexture("Icons." + name + ".png");
            if (tex)
            {
                sprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                sprite.name = name;
            }
            icons[name] = sprite;
            return sprite;
        }

        // Shadow's icon if packed, otherwise the old one from the asset bundle
        public static Sprite IconOr(string shadowIcon, string fallback)
        {
            Sprite sprite = Icon(shadowIcon);
            return sprite ? sprite : Assets.mainAssetBundle.LoadAsset<Sprite>(fallback);
        }

        // ---- Model ----

        // Called once while loading assets: swaps Sonic's mesh + textures for Shadow's
        public static void Apply(GameObject sonicMeshObject)
        {
            try
            {
                SkinnedMeshRenderer renderer = sonicMeshObject ? sonicMeshObject.GetComponent<SkinnedMeshRenderer>() : null;
                if (!renderer || !renderer.sharedMesh) return;

                Mesh shadowMesh = ReadMesh("shadowmesh.bin", renderer.sharedMesh);
                if (!shadowMesh) return;

                texture = LoadTexture("texShadow.jpg");
                superTexture = LoadTexture("texSuperShadowMovie.jpg"); // Super Shadow, movie look: pale fur, crimson stripes

                originalMesh = renderer.sharedMesh;
                mesh = shadowMesh;
                renderer.sharedMesh = mesh;
                Assets.sonicMesh = mesh;
                Assets.superSonicMesh = mesh;
                GameObject super = Assets.mainAssetBundle.LoadAsset<GameObject>("SuperSonicMesh");
                if (super && super.GetComponent<SkinnedMeshRenderer>()) super.GetComponent<SkinnedMeshRenderer>().sharedMesh = mesh;

                Material mat = Assets.mainAssetBundle.LoadAsset<Material>("matSonic");
                if (mat && texture)
                {
                    mat.SetTexture("_MainTex", texture);
                    mat.SetColor("_Color", Color.white);
                }
                Material superMat = Assets.mainAssetBundle.LoadAsset<Material>("matSuperSonic");
                if (superMat && superTexture)
                {
                    superMat.SetTexture("_MainTex", superTexture);
                    if (superMat.HasProperty("_EmissionMap")) superMat.SetTexture("_EmissionMap", superTexture);
                }
                Log.Message($"[Shadow] model loaded ({mesh.vertexCount} vertices).");
            }
            catch (Exception e)
            {
                Log.Error("[Shadow] model failed to load, using Sonic's: " + e);
            }
        }

        // Called every frame by ShadowPowerController: if anything (like the skin) put Sonic's mesh back, swap it again.
        public static void Enforce(Transform modelTransform)
        {
            if (!mesh || !modelTransform) return;
            foreach (SkinnedMeshRenderer r in modelTransform.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Mesh current = r.sharedMesh;
                if (current && current != mesh && (current == originalMesh || current.name.StartsWith("SonicMesh") || current.name.StartsWith("SuperSonicMesh")))
                {
                    r.sharedMesh = mesh;
                }
            }
        }

        // Mesh file layout: "SHM2", vertex count, triangle count, bone count, bone names,
        // positions, normals, uvs, 4 bone indices + 4 weights per vertex, triangle indices.
        // Bones are in the same order as Sonic's skeleton, so Sonic's bind poses are reused.
        private static Mesh ReadMesh(string fileName, Mesh template)
        {
            Stream stream = Open(fileName);
            if (stream == null)
            {
                Log.Warning("[Shadow] " + fileName + " is not packed in the DLL.");
                return null;
            }
            using (BinaryReader reader = new BinaryReader(stream))
            {
                string magic = new string(reader.ReadChars(4));
                if (magic != "SHM2") throw new Exception("unexpected mesh format " + magic);
                int vertexCount = reader.ReadInt32();
                int triangleCount = reader.ReadInt32();
                int boneCount = reader.ReadInt32();
                for (int i = 0; i < boneCount; i++) reader.ReadChars(reader.ReadInt32()); // bone names, same order as Sonic's

                Vector3[] positions = new Vector3[vertexCount];
                Vector3[] normals = new Vector3[vertexCount];
                Vector2[] uvs = new Vector2[vertexCount];
                for (int i = 0; i < vertexCount; i++) positions[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                for (int i = 0; i < vertexCount; i++) normals[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                for (int i = 0; i < vertexCount; i++) uvs[i] = new Vector2(reader.ReadSingle(), reader.ReadSingle());

                int[] boneIndices = new int[vertexCount * 4];
                float[] boneWeights = new float[vertexCount * 4];
                for (int i = 0; i < boneIndices.Length; i++) boneIndices[i] = reader.ReadInt32();
                for (int i = 0; i < boneWeights.Length; i++) boneWeights[i] = reader.ReadSingle();

                int[] triangles = new int[triangleCount * 3];
                for (int i = 0; i < triangles.Length; i++) triangles[i] = reader.ReadInt32();

                BoneWeight[] weights = new BoneWeight[vertexCount];
                for (int v = 0; v < vertexCount; v++)
                {
                    int b = v * 4;
                    weights[v] = new BoneWeight
                    {
                        boneIndex0 = boneIndices[b], weight0 = boneWeights[b],
                        boneIndex1 = boneIndices[b + 1], weight1 = boneWeights[b + 1],
                        boneIndex2 = boneIndices[b + 2], weight2 = boneWeights[b + 2],
                        boneIndex3 = boneIndices[b + 3], weight3 = boneWeights[b + 3],
                    };
                }

                Mesh result = new Mesh();
                result.name = "ShadowMesh";
                if (vertexCount > 65535) result.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; // must be set before the triangles
                result.vertices = positions;
                result.normals = normals;
                result.uv = uvs;
                result.boneWeights = weights;
                result.bindposes = template.bindposes;
                result.triangles = triangles;
                result.RecalculateBounds();
                result.RecalculateTangents();
                return result;
            }
        }
    }
}
