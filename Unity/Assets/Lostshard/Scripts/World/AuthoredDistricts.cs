using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lostshard.UnityGame
{
    // Streams the authored desktop district meshes in the same world coordinates.
    [DisallowMultipleComponent]
    public sealed class AuthoredDistricts : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private Shader districtShader;
        [SerializeField, Range(1, 4)] private int radius = 2;
        [SerializeField] private bool authoredOrder;
        private readonly Dictionary<Vector2Int, TextAsset> sources = new();
        private readonly Dictionary<Vector2Int, GameObject> active = new();
        private TextAsset cavernSource;
        private GameObject cavern;

        private Vector2Int last = new(int.MinValue, int.MinValue);

        private void Awake()
        {
            if (player != null)
                gameObject.AddComponent<ChaosFortressPresentation>().Configure(player);
            var gameplay = FindFirstObjectByType<LostshardGameplay>();
            if (gameplay != null)
                gameObject.AddComponent<WildlifePresentation>().Configure(gameplay);
            if (districtShader == null) districtShader = Shader.Find("Lostshard/Authored District");
            if (districtShader == null) { Debug.LogError("Lostshard district shader is missing.", this); enabled = false; return; }

            foreach (var asset in Resources.LoadAll<TextAsset>("StandaloneDistricts"))
            {
                if (asset.name == "chaos_cavern") { cavernSource = asset; continue; }
                var parts = asset.name.Split('_');
                if (parts.Length == 3 && int.TryParse(parts[1], out var x) && int.TryParse(parts[2], out var z))
                    sources[new Vector2Int(x, z)] = asset;
            }
        }

        private void Update()
        {
            if (player == null) return;
            var key = new Vector2Int(Mathf.FloorToInt(player.position.x / 24), Mathf.FloorToInt(player.position.z / 24));
            if (key != last)
            {
                last = key;
                var remove = new List<Vector2Int>();
                foreach (var pair in active)
                    if (Mathf.Max(Mathf.Abs(pair.Key.x - key.x), Mathf.Abs(pair.Key.y - key.y)) > radius)
                        remove.Add(pair.Key);
                foreach (var p in remove) { Release(active[p]); active.Remove(p); }
                for (var x = -radius; x <= radius; x++)
                for (var z = -radius; z <= radius; z++)
                {
                    var p = key + new Vector2Int(x, z);
                    if (!active.ContainsKey(p) && sources.TryGetValue(p, out var source))
                        active.Add(p, Create(source));
                }
            }
            var underground = player.position.y < -1 && player.position.x > 0 && player.position.x < 76 &&
                player.position.z > -68 && player.position.z < 2;
            if (underground && cavern == null && cavernSource != null) cavern = Create(cavernSource);
            if (cavern != null && cavern.activeSelf != underground) cavern.SetActive(underground);
        }

        private GameObject Create(TextAsset source)
        {
            var (mesh, surfaces) = AuthoredMesh.Read(source, districtShader, authoredOrder);
            var go = new GameObject(source.name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = surfaces;
            // Static, non-convex geometry keeps doorways and stair openings traversable.
            var hasTriangles = false;
            for (var i = 0; i < mesh.subMeshCount; i++) if (mesh.GetIndexCount(i) >= 3) { hasTriangles = true; break; }
            if (hasTriangles) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            return go;
        }

        private static void Release(GameObject go)
        {
            if (go == null) return;
            var filter = go.GetComponent<MeshFilter>();
            if (filter != null && filter.sharedMesh != null) Destroy(filter.sharedMesh);
            Destroy(go);
        }

        private void OnDestroy()
        {
            foreach (var go in active.Values) Release(go);
            Release(cavern);

        }
    }
}
