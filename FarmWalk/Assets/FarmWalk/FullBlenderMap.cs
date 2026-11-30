using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace FarmWalk
{
    public sealed class FullBlenderMap : MonoBehaviour
    {
        const uint Magic = 0x46574232;
        readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
        readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        readonly Dictionary<string, Transform> roots = new Dictionary<string, Transform>();
        readonly List<Mesh> meshes = new List<Mesh>();
        string directory;
        Shader shader;

        [Serializable]
        sealed class Manifest
        {
            public string[] source_objects;
            public string ground_texture;
            public WaterInfo water;
        }

        [Serializable]
        sealed class WaterInfo
        {
            public string name;
            public string texture;
        }

        public Texture2D GroundTexture { get; private set; }
        public Texture2D WaterTexture { get; private set; }
        public string WaterName { get; private set; }
        public int ObjectCount => roots.Count;
        public int TriangleCount { get; private set; }

        public static FullBlenderMap Load(Transform parent)
        {
            var root = new GameObject("中央岛与池岸 · Blender 原场景裁切");
            root.transform.SetParent(parent, false);
            var map = root.AddComponent<FullBlenderMap>();
            map.Read();
            return map;
        }

        void Read()
        {
            directory = Path.Combine(Application.streamingAssetsPath, "BlenderMaps");
            shader = Resources.Load<Shader>("CentralVisual");
            if (!shader || !shader.isSupported) throw new InvalidOperationException("Blender surface shader is unavailable");
            var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(Path.Combine(directory, "source.json")));
            GroundTexture = ReadTexture(manifest.ground_texture);
            WaterTexture = ReadTexture(manifest.water.texture);
            WaterName = manifest.water.name;

            using var input = new BinaryReader(File.OpenRead(Path.Combine(directory, "campus-blender.bin")));
            if (input.ReadUInt32() != Magic) throw new InvalidDataException("Unexpected Blender campus archive format");
            int batches = input.ReadInt32();
            if (batches < 1 || batches > 100) throw new InvalidDataException("Invalid Blender object count");
            for (int i = 0; i < batches; i++) ReadBatch(input);
            if (input.BaseStream.Position != input.BaseStream.Length || manifest.source_objects.Length != ObjectCount + 1)
                throw new InvalidDataException("Blender scene archive is incomplete");
            foreach (string obj in manifest.source_objects)
                if (obj != WaterName && !roots.ContainsKey(obj)) throw new InvalidDataException("Missing Blender object: " + obj);
            Debug.Log($"FARM_BLENDER_MAP objects={ObjectCount + 1} batches={batches} triangles={TriangleCount} textures={textures.Count}");
        }

        static string ReadName(BinaryReader input)
        {
            int count = input.ReadUInt16();
            if (count > 1024) throw new InvalidDataException("Blender mesh or texture name is too long");
            return Encoding.UTF8.GetString(input.ReadBytes(count));
        }

        Texture2D ReadTexture(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (textures.TryGetValue(name, out var existing)) return existing;
            if (Path.GetFileName(name) != name) throw new InvalidDataException("Invalid Blender texture path");
            var texture = new Texture2D(2, 2, TextureFormat.RGB24, true);
            if (!texture.LoadImage(File.ReadAllBytes(Path.Combine(directory, name)), true))
                throw new InvalidDataException("Could not read Blender texture " + name);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Trilinear;
            texture.anisoLevel = 4;
            textures.Add(name, texture);
            return texture;
        }

        void ReadBatch(BinaryReader input)
        {
            string label = ReadName(input);
            string image = ReadName(input);
            bool vegetation = input.ReadByte() != 0;
            int vertexCount = input.ReadInt32();
            int indexCount = input.ReadInt32();
            long bytes = (long)vertexCount * 24 + (long)indexCount * 4;
            if (vertexCount < 3 || vertexCount > 2_000_000 || indexCount < 3 || indexCount > 9_000_000 ||
                indexCount % 3 != 0 || bytes > input.BaseStream.Length - input.BaseStream.Position)
                throw new InvalidDataException("Invalid Blender mesh dimensions: " + label);

            var vertices = new Vector3[vertexCount];
            var colors = new Color32[vertexCount];
            var uv = new Vector2[vertexCount];
            var indices = new int[indexCount];
            for (int i = 0; i < vertexCount; i++)
            {
                vertices[i] = new Vector3(input.ReadSingle(), input.ReadSingle(), input.ReadSingle());
                colors[i] = new Color32(input.ReadByte(), input.ReadByte(), input.ReadByte(), input.ReadByte());
                uv[i] = new Vector2(input.ReadSingle(), input.ReadSingle());
            }
            for (int i = 0; i < indexCount; i++)
            {
                int index = input.ReadInt32();
                if ((uint)index >= (uint)vertexCount) throw new InvalidDataException("Invalid Blender mesh index: " + label);
                indices[i] = index;
            }

            if (!roots.TryGetValue(label, out var section))
            {
                section = new GameObject(label).transform;
                section.SetParent(transform, false);
                roots.Add(label, section);
            }
            var mesh = new Mesh { name = label, indexFormat = vertexCount > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            meshes.Add(mesh);
            mesh.vertices = vertices;
            mesh.colors32 = colors;
            mesh.uv = uv;
            mesh.SetTriangles(indices, 0);
            if (vegetation) mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var batch = new GameObject(string.IsNullOrEmpty(image) ? "顶点着色" : image);
            batch.transform.SetParent(section, false);
            batch.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = batch.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sharedMaterial = MaterialFor(image, vegetation);
            mesh.UploadMeshData(true);
            TriangleCount += indexCount / 3;
        }

        Material MaterialFor(string image, bool vegetation)
        {
            string key = vegetation ? "vegetation" : image;
            if (materials.TryGetValue(key, out var cached)) return cached;
            var material = new Material(shader) { name = string.IsNullOrEmpty(key) ? "Blender vertex colors" : key };
            material.SetFloat("_Vegetation", vegetation ? 1f : 0f);
            var texture = ReadTexture(image);
            if (texture) material.SetTexture("_MainTex", texture);
            materials.Add(key, material);
            return material;
        }

        void OnDestroy()
        {
            foreach (var mesh in meshes) Destroy(mesh);
            foreach (var material in materials.Values) Destroy(material);
            foreach (var texture in textures.Values) Destroy(texture);
        }
    }
}
