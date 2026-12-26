using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lostshard.UnityGame
{
    internal static class AuthoredMesh
    {
        private static readonly Dictionary<string, Material> materials = new();
        private static Shader shader;

        internal static (Mesh mesh, Material[] materials) Read(TextAsset source, Shader selectedShader = null, bool omitOrder = false)
        {
            if (selectedShader != null) shader = selectedShader;
            if (shader == null) shader = Shader.Find("Lostshard/Authored District");
            if (shader == null) throw new InvalidOperationException("Authored district shader is missing.");
            using var stream = new MemoryStream(source.bytes);
            using var reader = new BinaryReader(stream);
            if (reader.ReadInt32() != 0x4C534432) throw new InvalidDataException(source.name);
            var vertices = new List<Vector3>();
            var colors = new List<Color32>();
            var uv = new List<Vector2>();
            var groups = new Dictionary<string, List<int>>();
            while (stream.Position < stream.Length)
            {
                var rgba = reader.ReadUInt32();
                var color = new Color32((byte)(rgba >> 24), (byte)(rgba >> 16), (byte)(rgba >> 8), (byte)rgba);
                var texture = reader.ReadString();
                if (!groups.TryGetValue(texture, out var triangles)) groups.Add(texture, triangles = new List<int>());
                var count = reader.ReadInt32();
                var indexCount = reader.ReadInt32();
                var offset = vertices.Count;
                for (var i = 0; i < count; i++)
                {
                    vertices.Add(new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle()));
                    uv.Add(new Vector2(reader.ReadSingle(), reader.ReadSingle()));
                    colors.Add(color);
                }
                for (var i = 0; i < indexCount; i += 3)
                {
                    var a = offset + reader.ReadInt32(); var b = offset + reader.ReadInt32(); var c = offset + reader.ReadInt32();
                    var center = (vertices[a] + vertices[b] + vertices[c]) / 3;
                    if (omitOrder && OrderArea.ReplacesLegacy(center.x, center.z)) continue;
                    triangles.Add(a); triangles.Add(b); triangles.Add(c);
                }
            }
            var mesh = new Mesh { name = source.name, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uv);
            mesh.subMeshCount = groups.Count;
            var result = new Material[groups.Count];
            var submesh = 0;
            foreach (var group in groups)
            {
                mesh.SetTriangles(group.Value, submesh);
                result[submesh++] = MaterialFor(group.Key);
            }
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return (mesh, result);
        }

        private static Material MaterialFor(string texture)
        {
            if (materials.TryGetValue(texture, out var existing) && existing != null) return existing;
            var material = new Material(shader) { name = "Authored surface " + (texture.Length == 0 ? "color" : texture.Substring(0, 8)) };
            if (texture.Length != 0)
            {
                var image = Resources.Load<Texture2D>("StandaloneDistricts/Textures/" + texture);
                if (image != null) material.SetTexture("_BaseMap", image);
            }
            materials[texture] = material;
            return material;
        }
    }
}
