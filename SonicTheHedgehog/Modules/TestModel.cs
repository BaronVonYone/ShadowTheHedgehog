using BepInEx;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace SonicTheHedgehog.Modules
{
    // TEST ONLY - do not release with this turned on.
    // Borrows the Shadow mesh + texture packed inside CAG774's ShadowTheHedgehog.dll so you can feel the kit
    // with a Shadow body until your own model (HiddenMatrixYT's) is imported.
    // His mesh is weighted to Sonic's skeleton, so it plays all of our existing animations.
    // Needs ShadowTheHedgehog.dll somewhere in BepInEx/plugins (it doesn't have to be enabled), or a path in the config.
    // Turn it off in the config: [Testing] Borrow test Shadow model = false.
    public static class TestModel
    {
        public static Mesh testMesh;      // set when the borrowed model loaded
        private static Mesh originalMesh; // Sonic's mesh it replaces

        // Called every frame by ShadowPowerController: if anything (like the skin) put Sonic's mesh back, swap it again.
        public static void Enforce(Transform modelTransform)
        {
            if (!testMesh || !modelTransform) return;
            foreach (SkinnedMeshRenderer r in modelTransform.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (r.sharedMesh && r.sharedMesh != testMesh && (r.sharedMesh == originalMesh || r.sharedMesh.name.StartsWith("SonicMesh") || r.sharedMesh.name.StartsWith("SuperSonicMesh")))
                {
                    r.sharedMesh = testMesh;
                }
            }
        }

        public static bool Apply(GameObject sonicMeshObject)
        {
            try
            {
                if (!Config.UseTestModel().Value) return false;

                Assembly source = FindSourceAssembly();
                if (source == null)
                {
                    Log.Warning("[Test model] ShadowTheHedgehog.dll not found, keeping the normal model.");
                    return false;
                }

                SkinnedMeshRenderer renderer = sonicMeshObject ? sonicMeshObject.GetComponent<SkinnedMeshRenderer>() : null;
                if (!renderer || !renderer.sharedMesh) return false;

                Mesh mesh = ReadMesh(source, "shadowmesh.bin", renderer.sharedMesh);
                if (!mesh)
                {
                    Log.Warning("[Test model] shadowmesh.bin not found inside " + source.GetName().Name + ".");
                    return false;
                }

                Texture2D texture = ReadTexture(source, "texShadow");
                Texture2D superTexture = ReadTexture(source, "texSuperShadow");

                originalMesh = renderer.sharedMesh;
                testMesh = mesh;
                Log.Message($"[Test model] Loaded {mesh.vertexCount} vertices from {source.GetName().Name}; replacing {originalMesh.name}.");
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
                Log.Message("[Test model] Using the borrowed Shadow test model.");
                return true;
            }
            catch (Exception e)
            {
                Log.Error("[Test model] Failed, keeping the normal model: " + e);
                return false;
            }
        }

        private static Assembly FindSourceAssembly()
        {
            // Already loaded (his mod is installed and enabled)?
            Assembly loaded = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "ShadowTheHedgehog");
            if (loaded != null) return loaded;

            string path = Config.TestModelDllPath().Value;
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                path = Directory.GetFiles(Paths.PluginPath, "ShadowTheHedgehog.dll*", SearchOption.AllDirectories)
                    .FirstOrDefault(p => p.EndsWith("ShadowTheHedgehog.dll", StringComparison.OrdinalIgnoreCase)
                                      || p.EndsWith("ShadowTheHedgehog.dll.old", StringComparison.OrdinalIgnoreCase));
            }
            if (string.IsNullOrEmpty(path)) return null;
            // Only read it as a file of resources: nothing in it is run
            return Assembly.Load(File.ReadAllBytes(path));
        }

        private static Stream Resource(Assembly source, string name)
        {
            string full = source.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith("." + name, StringComparison.OrdinalIgnoreCase));
            return full != null ? source.GetManifestResourceStream(full) : null;
        }

        private static Texture2D ReadTexture(Assembly source, string baseName)
        {
            Stream stream = Resource(source, baseName + ".png") ?? Resource(source, baseName + ".jpg");
            if (stream == null) return null;
            using (stream)
            using (MemoryStream memory = new MemoryStream())
            {
                stream.CopyTo(memory);
                Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, true);
                ImageConversion.LoadImage(tex, memory.ToArray());
                tex.name = baseName;
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Bilinear;
                return tex;
            }
        }

        // Mesh file layout: "SHM2", vertex count, triangle count, bone count, bone names,
        // positions, normals, uvs, 4 bone indices + 4 weights per vertex, triangle indices.
        // Bones are in the same order as Sonic's skeleton, so Sonic's bind poses are reused.
        private static Mesh ReadMesh(Assembly source, string name, Mesh template)
        {
            Stream stream = Resource(source, name);
            if (stream == null) return null;
            using (BinaryReader reader = new BinaryReader(stream))
            {
                string magic = new string(reader.ReadChars(4));
                if (magic != "SHM2") throw new Exception("unexpected mesh format " + magic);
                int vertexCount = reader.ReadInt32();
                int triangleCount = reader.ReadInt32();
                int boneCount = reader.ReadInt32();
                for (int i = 0; i < boneCount; i++) reader.ReadChars(reader.ReadInt32()); // bone names, not needed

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

                Mesh mesh = new Mesh();
                mesh.name = "ShadowTestMesh";
                if (vertexCount > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; // must be set before the triangles
                mesh.vertices = positions;
                mesh.normals = normals;
                mesh.uv = uvs;
                mesh.boneWeights = weights;
                mesh.bindposes = template.bindposes;
                mesh.triangles = triangles;
                mesh.RecalculateBounds();
                mesh.RecalculateTangents();
                return mesh;
            }
        }
    }
}
