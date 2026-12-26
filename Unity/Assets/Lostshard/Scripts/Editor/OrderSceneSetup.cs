using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lostshard.UnityGame.Editor
{
    public static class OrderSceneSetup
    {
        private const string Folder = "Assets/Lostshard/Art/Order";
        [Serializable] private sealed class Layout { public string[] solidNames; }
        private static readonly Dictionary<string, string> Palette = new()
        {
            ["Limestone"]="#A1A89C", ["Pale trim"]="#D4CCAB", ["Blue enamel"]="#0E3866", ["Slate roof"]="#1A3340",
            ["Warm timber"]="#472913", ["Plaster"]="#CAB88C", ["Gold"]="#C77D21", ["Terracotta"]="#80331B",
            ["Garden"]="#315721", ["Water"]="#146385", ["Dark iron"]="#141C1F", ["Window"]="#38828F"
        };

        [MenuItem("Lostshard/Order/Install authored Order")]
        public static void Install()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (!scene.path.EndsWith("Lostshard Playtest.unity")) throw new InvalidOperationException("Open Lostshard Playtest first.");
            if (GameObject.Find("Order - authored") != null) throw new InvalidOperationException("Authored Order is already installed; edit the saved prefab.");
            Directory.CreateDirectory(Folder + "/Materials");
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/Order Authored.fbx");
            if (model == null) throw new InvalidOperationException("Build/import the authored Order model first.");
            var layout = JsonUtility.FromJson<Layout>(File.ReadAllText(Path.GetFullPath("../ArtSource/Order/layout.json")));
            var solidNames = new HashSet<string>(layout.solidNames);
            var root = new GameObject("Order - authored");
            var art = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
            art.name = "Editable architecture";
            // The FBX axis conversion reflects X. Correct it once at the model root.
            art.transform.localScale = new Vector3(-1, 1, 1);
            var materials = new Dictionary<string, Material>();
            foreach (var pair in Palette)
            {
                var path = Folder + "/Materials/" + pair.Key + ".mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null) { material = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(material, path); }
                ColorUtility.TryParseHtmlString(pair.Value, out var color); material.color = color;
                material.SetFloat("_Smoothness", pair.Key is "Gold" or "Window" or "Water" ? .65f : .24f);
                material.SetFloat("_Metallic", pair.Key is "Gold" or "Dark iron" ? .6f : 0);
                EditorUtility.SetDirty(material); materials[pair.Key] = material;
            }
            foreach (var renderer in art.GetComponentsInChildren<MeshRenderer>(true))
            {
                renderer.sharedMaterials = renderer.sharedMaterials.Select(m => materials.TryGetValue(m.name, out var mapped) ? mapped : materials["Limestone"]).ToArray();
                renderer.shadowCastingMode = ShadowCastingMode.On; renderer.receiveShadows = true;
                if (solidNames.Contains(renderer.name))
                {
                    var collider = renderer.gameObject.AddComponent<MeshCollider>();
                    collider.sharedMesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                }
                renderer.gameObject.isStatic = true;
            }
            AddGardenTrees(root.transform);
            PrefabUtility.SaveAsPrefabAssetAndConnect(root, Folder + "/Order Town.prefab", InteractionMode.AutomatedAction);
            var districts = UnityEngine.Object.FindFirstObjectByType<AuthoredDistricts>();
            Set(districts, "authoredOrder", true);
            // Old decorative trees were authored against the previous landmark geometry.
            var oldPlants = districts.GetComponent<TownPlants>(); if (oldPlants != null) oldPlants.enabled = false;
            var groundPath = Folder + "/Materials/Order and wilderness ground.mat";
            var ground = AssetDatabase.LoadAssetAtPath<Material>(groundPath);
            if (ground == null) { ground = new Material(Shader.Find("Lostshard/Environment Ground")); AssetDatabase.CreateAsset(ground, groundPath); }
            ground.SetTexture("_GrassTex", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Stylized Grass Shader/_Demo/DemoAssets/Textures/SGS_TerrainGrass.png"));
            ground.SetTexture("_RockTex", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Stylized Grass Shader/_Demo/DemoAssets/Textures/SGS_TerrainCliff.png"));
            ground.SetColor("_GrassTint", new Color(.82f,.88f,.72f)); ground.SetColor("_AshTint", new Color(.48f,.44f,.41f));
            EditorUtility.SetDirty(ground);
            var world = UnityEngine.Object.FindFirstObjectByType<ChunkWorld>();
            var data = new SerializedObject(world); data.FindProperty("terrainMaterialOverride").objectReferenceValue = ground; data.ApplyModifiedPropertiesWithoutUndo();
            var sun = GameObject.Find("Sun").GetComponent<Light>(); sun.color = new Color(1,.94f,.83f); sun.intensity = 1.25f;
            sun.transform.rotation = Quaternion.Euler(42,-38,0); sun.shadows = LightShadows.Soft;
            RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(.50f,.62f,.73f);
            RenderSettings.ambientEquatorColor = new Color(.40f,.43f,.40f); RenderSettings.ambientGroundColor = new Color(.22f,.20f,.17f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = .0032f; RenderSettings.fogColor = new Color(.65f,.75f,.79f);
            AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        }
        private static void AddGardenTrees(Transform parent)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Lostshard/Environment/ImportedAdaptations/Polytope Fruit Tree URP.prefab");
            if (prefab == null) return;
            var garden = new GameObject("Editable garden trees"); garden.transform.SetParent(parent, false);
            foreach (var p in new[] { new Vector3(-13,.72f,27),new Vector3(-26,.72f,53),new Vector3(27,.72f,43),new Vector3(13,.72f,69),new Vector3(3,.72f,22),new Vector3(28,.72f,61) })
            {
                var tree = (GameObject)PrefabUtility.InstantiatePrefab(prefab, garden.transform);
                var renderers = tree.GetComponentsInChildren<Renderer>(); if (renderers.Length == 0) continue;
                var bounds = renderers[0].bounds; foreach(var r in renderers) bounds.Encapsulate(r.bounds);
                tree.transform.localScale *= 6 / Mathf.Max(.1f, bounds.size.y);
                bounds = renderers[0].bounds; foreach(var r in renderers) bounds.Encapsulate(r.bounds);
                tree.transform.position += p - new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
                foreach(var collider in tree.GetComponentsInChildren<Collider>()) collider.enabled = false;
            }
        }
        [MenuItem("Lostshard/Order/Refresh authored materials and collision")]
        public static void Refresh()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            var root = GameObject.Find("Order - authored");
            if (root == null) throw new InvalidOperationException("Install authored Order first.");
            var layout = JsonUtility.FromJson<Layout>(File.ReadAllText(Path.GetFullPath("../ArtSource/Order/layout.json")));
            var solids = new HashSet<string>(layout.solidNames);
            foreach (var renderer in root.transform.Find("Editable architecture").GetComponentsInChildren<MeshRenderer>(true))
            {
                renderer.sharedMaterials = renderer.sharedMaterials.Select(m => AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Materials/" + m.name + ".mat") ?? m).ToArray();
                if (!solids.Contains(renderer.name)) continue;
                var collider = renderer.GetComponent<MeshCollider>();
                if (collider == null) collider = renderer.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = renderer.GetComponent<MeshFilter>().sharedMesh;
            }
            PrefabUtility.ApplyPrefabInstance(root, InteractionMode.AutomatedAction);
            EditorSceneManager.MarkSceneDirty(root.scene); EditorSceneManager.SaveScene(root.scene);
        }
        private static void Set(UnityEngine.Object value, string field, bool enabled)
        {
            var data = new SerializedObject(value); data.FindProperty(field).boolValue = enabled; data.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
