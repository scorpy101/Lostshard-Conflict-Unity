using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lostshard.UnityGame
{
    public sealed class ForestPresenter : MonoBehaviour
    {
        [Serializable] private class Layout { public Tree[] trees; }
        [Serializable] private class Tree { public int id; public float x, z, size; }

        private readonly Dictionary<int, GameObject> visible = new();
        private readonly Dictionary<int, byte> renderedStates = new();
        private Dictionary<ushort, byte> states = new();
        private Tree[] trees;
        private Transform player;
        private LostshardGameplay gameplay;
        private Material bark, leaves;
        private EnvironmentProfile environment;
        private float nextRefresh;

        public void Configure(Transform target, EnvironmentProfile profile = null)
        {
            player = target;
            environment = profile;
            var layout = Resources.Load<TextAsset>("ForestLayout");
            if (layout == null) return;
            trees = JsonUtility.FromJson<Layout>(layout.text).trees;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            bark = new Material(shader) { color = new Color(0.27f, 0.15f, 0.08f) };
            leaves = new Material(shader) { color = new Color(0.20f, 0.40f, 0.16f) };
            gameplay = FindFirstObjectByType<LostshardGameplay>();
            if (gameplay != null) gameplay.PresenceReceived += OnPresence;
        }

        private void OnPresence(PresenceState state)
        {
            states = state.Trees;
        }

        private void Update()
        {
            if (player == null || trees == null || Time.time < nextRefresh) return;
            nextRefresh = Time.time + 0.5f;
            var nearby = new HashSet<int>();
            foreach (var tree in trees)
            {
                var dx = tree.x - player.position.x;
                var dz = tree.z - player.position.z;
                if (dx * dx + dz * dz > 40 * 40) continue;
                states.TryGetValue((ushort)tree.id, out var state);
                var stage = (byte)((state & 7) == 7 ? 2 : ((state >> 3) & 7) == 7 ? 1 : 0);
                nearby.Add(tree.id);
                if (visible.ContainsKey(tree.id))
                {
                    var previous = renderedStates[tree.id];
                    var previousStage = (previous & 7) == 7 ? 2 : ((previous >> 3) & 7) == 7 ? 1 : 0;
                    renderedStates[tree.id] = state;
                    if (previousStage == stage) continue;
                }
                if (visible.TryGetValue(tree.id, out var old)) Destroy(old);
                visible[tree.id] = MakeTree(tree, stage, state);
                renderedStates[tree.id] = state;
            }
            var removed = new List<int>();
            foreach (var entry in visible)
                if (!nearby.Contains(entry.Key))
                {
                    Destroy(entry.Value);
                    removed.Add(entry.Key);
                }
            foreach (var id in removed) { visible.Remove(id); renderedStates.Remove(id); }
        }

        private GameObject MakeTree(Tree tree, int stage, byte state)
        {
            GameObject root = null;
            var imported = false;
            if (stage == 0 && environment != null)
            {
                var prefab = environment.Tree(tree.x, tree.z, tree.id);
                if (prefab != null)
                {
                    root = Instantiate(prefab,
                        new Vector3(tree.x, (float)WorldTerrain.Height(tree.x, tree.z), tree.z),
                        Quaternion.Euler(0, (tree.id * 137) % 360, 0));
                    root.name = $"Tree {tree.id}";
                    imported = true;
                    var renderers = root.GetComponentsInChildren<Renderer>();
                    if (renderers.Length > 0)
                    {
                        var bounds = renderers[0].bounds;
                        for (var i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
                        var targetHeight = 4.7f * tree.size;
                        root.transform.localScale *= targetHeight / Mathf.Max(.1f, bounds.size.y);
                        var ground = (float)WorldTerrain.Height(tree.x, tree.z);
                        root.transform.position += Vector3.up * (ground - (ground + (bounds.min.y - ground) *
                            targetHeight / Mathf.Max(.1f, bounds.size.y)));
                    }
                    foreach (var collider in root.GetComponentsInChildren<Collider>()) Destroy(collider);
                }
            }
            root ??= new GameObject($"Tree {tree.id}");
            if (root.transform.position == Vector3.zero)
                root.transform.position = new Vector3(tree.x, (float)WorldTerrain.Height(tree.x, tree.z), tree.z);
            var height = (stage == 2 ? 0.4f : stage == 1 ? 1.65f : 4.7f) * tree.size;
            if (!imported)
            {
                var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                trunk.name = "Trunk";
                trunk.transform.SetParent(root.transform, false);
                trunk.transform.localPosition = Vector3.up * (height / 2);
                trunk.transform.localScale = new Vector3(0.86f * tree.size, height / 2, 0.86f * tree.size);
                trunk.GetComponent<Renderer>().sharedMaterial = bark;
                if (stage == 0)
                {
                    var crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    crown.name = "Canopy";
                    crown.transform.SetParent(root.transform, false);
                    crown.transform.localPosition = Vector3.up * (height * 0.85f);
                    crown.transform.localScale = new Vector3(3.1f, 2.7f, 3.1f) * tree.size;
                    crown.GetComponent<Renderer>().sharedMaterial = leaves;
                    Destroy(crown.GetComponent<Collider>());
                }
            }
            var capsule = root.AddComponent<CapsuleCollider>();
            var harvestable = root.AddComponent<HarvestableTree>();
            harvestable.Id = tree.id; harvestable.UpperCut = 1.65f * tree.size;
            var worldScale = Mathf.Max(.01f, root.transform.lossyScale.x);
            capsule.radius = .43f * tree.size / worldScale;
            capsule.height = height / worldScale;
            capsule.center = Vector3.up * (height / 2 / worldScale);
            return root;
        }

        private void OnDestroy()
        {
            if (gameplay != null) gameplay.PresenceReceived -= OnPresence;
            foreach (var tree in visible.Values) if (tree != null) Destroy(tree);
            if (bark != null) Destroy(bark);
            if (leaves != null) Destroy(leaves);
        }
    }
}
