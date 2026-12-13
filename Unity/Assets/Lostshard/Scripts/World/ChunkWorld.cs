using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lostshard.UnityGame
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-100)]
    public sealed class ChunkWorld : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private Material groundMaterial;
        [SerializeField] private GameObject wildernessProp;
        [SerializeField] private int seed = 317;
        [SerializeField, Range(1, 4)] private int radius = 2;
        [SerializeField, Range(1, 5)] private int chunksPerFrame = 2;

        private readonly Dictionary<Vector2Int, MeshFilter> loaded = new();
        private readonly List<Vector2Int> needed = new();
        private Vector2Int? center;
        private int next;

        public int Seed => seed;
        public int LoadedCount => loaded.Count;

        public void Configure(Transform target, Material material, GameObject prop = null)
        {
            player = target;
            groundMaterial = material;
            wildernessProp = prop;
        }

        private void Update()
        {
            if (player == null)
                return;
            var current = ChunkAt(player.position);
            if (center != current)
            {
                center = current;
                Refresh(current);
            }

            var budget = chunksPerFrame;
            while (budget-- > 0 && next < needed.Count)
                AddChunk(needed[next++]);
        }

        private void Refresh(Vector2Int current)
        {
            needed.Clear();
            foreach (var key in loaded.Keys)
                if (Distance(key, current) > radius + 1)
                    needed.Add(key);
            foreach (var key in needed)
            {
                Release(loaded[key]);
                loaded.Remove(key);
            }

            needed.Clear();
            // Collision immediately around the player is available before new movement.
            for (var dx = -radius; dx <= radius; dx++)
            for (var dz = -radius; dz <= radius; dz++)
            {
                var key = current + new Vector2Int(dx, dz);
                if (!InsideBounds(key) || loaded.ContainsKey(key))
                    continue;
                if (Distance(key, current) <= 1)
                    AddChunk(key);
                else
                    needed.Add(key);
            }
            needed.Sort((a, b) => (a - current).sqrMagnitude.CompareTo((b - current).sqrMagnitude));
            next = 0;
        }

        public static Vector2Int ChunkAt(Vector3 point) => new(
            Mathf.FloorToInt(point.x / WorldTerrain.ChunkSize),
            Mathf.FloorToInt(point.z / WorldTerrain.ChunkSize));

        private static int Distance(Vector2Int a, Vector2Int b) =>
            Math.Max(Math.Abs(a.x - b.x), Math.Abs(a.y - b.y));

        private static bool InsideBounds(Vector2Int key)
        {
            const int edge = WorldTerrain.WorldEdge / WorldTerrain.ChunkSize;
            return key.x >= -edge && key.x < edge && key.y >= -edge && key.y < edge;
        }

        private void AddChunk(Vector2Int key)
        {
            var chunk = new GameObject($"Terrain {key.x}, {key.y}");
            chunk.transform.SetParent(transform, false);
            chunk.transform.localPosition = new Vector3(key.x * WorldTerrain.ChunkSize, 0, key.y * WorldTerrain.ChunkSize);
            var filter = chunk.AddComponent<MeshFilter>();
            filter.sharedMesh = CreateMesh(key);
            chunk.AddComponent<MeshRenderer>().sharedMaterial = groundMaterial;
            chunk.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
            loaded.Add(key, filter);

            if (wildernessProp == null)
                return;
            var candidate = PropPosition(key, seed);
            if (Math.Abs(candidate.z - WorldTerrain.River(candidate.x)) < 5 ||
                candidate.z > 18 && candidate.z < 108 ||
                Vector2.Distance(new Vector2(candidate.x, candidate.z), new Vector2(25.5f, -38.1f)) < 25)
                return;
            var prop = Instantiate(wildernessProp, candidate, Quaternion.identity, chunk.transform);
            foreach (var collider in prop.GetComponentsInChildren<Collider>())
                collider.enabled = false;
        }

        public static Vector3 PropPosition(Vector2Int key, int worldSeed)
        {
            var hash = unchecked((uint)worldSeed + (uint)key.x * 0x9E3779B9u + (uint)key.y * 0x85EBCA6Bu);
            hash = unchecked((hash ^ (hash >> 16)) * 0x7FEB352Du);
            hash = unchecked((hash ^ (hash >> 15)) * 0x846CA68Bu);
            hash ^= hash >> 16;
            var x = key.x * WorldTerrain.ChunkSize + 4 + (hash & 255) * (16f / 255);
            var z = key.y * WorldTerrain.ChunkSize + 4 + ((hash >> 8) & 255) * (16f / 255);
            return new Vector3(x, (float)WorldTerrain.Height(x, z), z);
        }

        public static Mesh CreateMesh(Vector2Int key)
        {
            const int cells = (int)(WorldTerrain.ChunkSize / WorldTerrain.CellSize);
            const int stride = cells + 1;
            const float spacing = (float)WorldTerrain.CellSize;
            var positions = new Vector3[stride * stride];
            var normals = new Vector3[positions.Length];
            var uv = new Vector2[positions.Length];
            var triangles = new int[cells * cells * 6];

            for (var z = 0; z < stride; z++)
            for (var x = 0; x < stride; x++)
            {
                var index = z * stride + x;
                var worldX = key.x * WorldTerrain.ChunkSize + x * spacing;
                var worldZ = key.y * WorldTerrain.ChunkSize + z * spacing;
                positions[index] = new Vector3(x * spacing, Height(worldX, worldZ), z * spacing);
                normals[index] = new Vector3(
                    Height(worldX - spacing, worldZ) - Height(worldX + spacing, worldZ),
                    2 * spacing,
                    Height(worldX, worldZ - spacing) - Height(worldX, worldZ + spacing)).normalized;
                uv[index] = new Vector2(worldX, worldZ) * 0.25f;
            }

            var offset = 0;
            for (var z = 0; z < cells; z++)
            for (var x = 0; x < cells; x++)
            {
                var a = z * stride + x;
                var b = a + 1;
                var d = a + stride;
                var c = d + 1;
                triangles[offset++] = a;
                triangles[offset++] = d;
                triangles[offset++] = c;
                triangles[offset++] = a;
                triangles[offset++] = c;
                triangles[offset++] = b;
            }

            var mesh = new Mesh
            {
                name = $"Terrain {key.x}, {key.y}",
                vertices = positions,
                normals = normals,
                uv = uv,
                triangles = triangles
            };
            mesh.RecalculateBounds();
            return mesh;

            static float Height(float x, float z) => (float)WorldTerrain.Height(x, z);
        }

        private static void Release(MeshFilter filter)
        {
            var chunk = filter.gameObject;
            chunk.SetActive(false);
            Destroy(filter.sharedMesh);
            Destroy(chunk);
        }

        private void OnDestroy()
        {
            foreach (var filter in loaded.Values)
                if (filter != null)
                    Release(filter);
            loaded.Clear();
        }
    }
}
