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
        [SerializeField] private EnvironmentProfile environment;
        [SerializeField] private bool prototypeInventory = true;
        [SerializeField] private bool authoredTerrain;
        [SerializeField] private Material terrainMaterialOverride;
        private Material authoredGround;
        [SerializeField] private int seed = 317;
        [SerializeField, Range(1, 4)] private int radius = 2;
        [SerializeField, Range(1, 5)] private int chunksPerFrame = 2;

        private readonly Dictionary<Vector2Int, MeshFilter> loaded = new();
        private readonly List<Vector2Int> needed = new();
        private Vector2Int? center;
        private int next;
        private Mesh riverMesh;
        private Material riverMaterial;
        private LostshardGameplay terrainGameplay;
        private void Awake(){WorldTerrain.Grades=Array.Empty<TerrainGrade>();}

        public int Seed => seed;
        public int LoadedCount => loaded.Count;

        private void Start()
        {
            if (authoredTerrain && terrainMaterialOverride == null)
            {
                authoredGround = new Material(Shader.Find("Lostshard/Authored District"));
                authoredGround.SetFloat("_Terrain", 1);
                var paving = Resources.Load<Texture2D>("StandaloneDistricts/TownPaving");
                if (paving != null) authoredGround.SetTexture("_TownPaving", paving);
            }
            CreateRiverSurface();
            if (player != null)
                gameObject.AddComponent<ForestPresenter>().Configure(player, environment);
            var gameplay = FindFirstObjectByType<LostshardGameplay>();
            terrainGameplay=gameplay;
            if(terrainGameplay!=null)terrainGameplay.PlotStateReceived+=ApplyGrades;
            if (player != null && gameplay != null)
                gameObject.AddComponent<WorldLootPresenter>().Configure(player, gameplay);
            var camera = Camera.main;
            if (prototypeInventory && gameplay != null && camera != null && camera.TryGetComponent<PlayerCameraRig>(out var rig))
                gameObject.AddComponent<InventoryPanel>().Configure(gameplay, rig);
        }

        private void CreateRiverSurface()
        {
            var surface = new GameObject("River Surface", typeof(MeshFilter), typeof(MeshRenderer));
            surface.transform.SetParent(transform, false);
            const int segments = WorldTerrain.WorldEdge * 2;
            var vertices = new Vector3[(segments + 1) * 2];
            var triangles = new int[segments * 6];
            for (var i = 0; i <= segments; i++)
            {
                var x = i - WorldTerrain.WorldEdge;
                var center = (float)WorldTerrain.River(x);
                var width = (float)WorldTerrain.RiverHalfWidth;
                vertices[i * 2] = new Vector3(x, (float)WorldTerrain.WaterLevel, center - width);
                vertices[i * 2 + 1] = new Vector3(x, (float)WorldTerrain.WaterLevel, center + width);
                if (i == segments) continue;
                var v = i * 2;
                var t = i * 6;
                triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2;
                triangles[t + 3] = v + 1; triangles[t + 4] = v + 3; triangles[t + 5] = v + 2;
            }
            riverMesh = new Mesh { name = "River Surface", vertices = vertices, triangles = triangles };
            riverMesh.RecalculateNormals();
            surface.GetComponent<MeshFilter>().sharedMesh = riverMesh;
            riverMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"))
            {
                color = new Color(0.12f, 0.42f, 0.49f)
            };
            riverMaterial.SetFloat("_Smoothness", 0.75f);
            surface.GetComponent<MeshRenderer>().sharedMaterial = riverMaterial;
        }

        public void Configure(Transform target, Material material, GameObject prop = null)
        {
            player = target;
            groundMaterial = material;
            wildernessProp = prop;
        }

        private void ApplyGrades(PlotState state)
        {
            if(!state.HasChanges||state.Grades==null)return;
            var prior=WorldTerrain.Grades;var incoming=state.Grades;
            bool same=prior.Length==incoming.Length;
            for(int i=0;same&&i<prior.Length;i++)same=prior[i].X==incoming[i].X&&prior[i].Z==incoming[i].Z&&prior[i].Height==incoming[i].Height;
            if(same)return;WorldTerrain.Grades=incoming;
            foreach(var pair in loaded)
            {
                var old=pair.Value.sharedMesh;var mesh=CreateMesh(pair.Key);pair.Value.sharedMesh=mesh;
                pair.Value.GetComponent<MeshCollider>().sharedMesh=mesh;Destroy(old);
            }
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
            chunk.AddComponent<MeshRenderer>().sharedMaterial = terrainMaterialOverride != null ? terrainMaterialOverride : authoredGround != null ? authoredGround : environment != null && environment.groundMaterial != null ? environment.groundMaterial : groundMaterial;
            chunk.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
            loaded.Add(key, filter);
            ScatterEnvironment(chunk.transform, key);

            // RockFieldPresenter owns the harvestable rocks.

        }


        private void ScatterEnvironment(Transform parent, Vector2Int key)
        {
            if (environment == null) return;
            var hash = unchecked(seed * 73856093 ^ key.x * 19349663 ^ key.y * 83492791);
            var random = new System.Random(hash);
            for (var i = 0; i < environment.coverPerChunk; i++)
            {
                var x = key.x * WorldTerrain.ChunkSize + (float)random.NextDouble() * WorldTerrain.ChunkSize;
                var z = key.y * WorldTerrain.ChunkSize + (float)random.NextDouble() * WorldTerrain.ChunkSize;
                // Preserve the existing road and town corridors.
                if (OrderArea.Contains(x,z) || Math.Abs(z - WorldTerrain.River(x)) < 5 ||
                    Vector2.Distance(new Vector2(x, z), new Vector2(25.5f, -38.1f)) < 25 ||
                    Mathf.Abs(x - 3.5f) < 3) continue;
                var chaos = EnvironmentProfile.InChaos(x, z);
                var tropical = EnvironmentProfile.InTropics(x, z);
                var cover = i < environment.coverPerChunk;
                if (cover && chaos) continue;
                var choices = cover
                    ? (tropical ? environment.tropicalCover : environment.groundCover)
                    : (chaos ? environment.chaosRocks : tropical ? environment.tropicalRocks : environment.rocks);
                var prefab = EnvironmentProfile.Pick(choices, random.Next());                if (prefab == null) continue;
                var instance = Instantiate(prefab, new Vector3(x, (float)WorldTerrain.Height(x, z), z),
                    Quaternion.Euler(0, (float)random.NextDouble() * 360, 0), parent);
                if (cover)
                    foreach (var collider in instance.GetComponentsInChildren<Collider>()) collider.enabled = false;
                else EnvironmentCollision.MakeSolid(instance);
            }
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
            if(terrainGameplay!=null)terrainGameplay.PlotStateReceived-=ApplyGrades;
            if (authoredGround != null) Destroy(authoredGround);
            if (riverMesh != null) Destroy(riverMesh);
            if (riverMaterial != null) Destroy(riverMaterial);
            foreach (var filter in loaded.Values)
                if (filter != null)
                    Release(filter);
            loaded.Clear();
        }
    }
}
