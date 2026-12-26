using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lostshard.UnityGame.Editor
{
    public sealed class TownSitePreview : EditorWindow
    {
        private const string TownFolder = "Assets/Lostshard/Prefabs/Towns";
        private int seed = 317;

        [MenuItem("Lostshard/Town Previews/Save both town prefabs")]
        private static void SaveBoth()
        {
            GameObject order = null, chaos = null;
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (root.name == "Order_Town") order = root;
                if (root.name == "Chaos_Town") chaos = root;
            }
            if (order == null || chaos == null)
            {
                EditorUtility.DisplayDialog("Town prefabs", "Open a Both town preview first.", "OK");
                return;
            }
            Directory.CreateDirectory(TownFolder);
            AssetDatabase.Refresh();
            if ((File.Exists(TownFolder + "/Order_Town.prefab") || File.Exists(TownFolder + "/Chaos_Town.prefab")) &&
                !EditorUtility.DisplayDialog("Town prefabs", "Replace the saved town templates with this scene's towns?", "Replace", "Cancel")) return;
            SaveTemplate(order); SaveTemplate(chaos);
            AssetDatabase.SaveAssets();
            Debug.Log("Town templates saved in " + TownFolder);
        }

        private static void SaveTemplate(GameObject source)
        {
            var copy = Instantiate(source);
            try
            {
                copy.name = source.name;
                copy.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                copy.transform.localScale = Vector3.one;
                PrefabUtility.SaveAsPrefabAsset(copy, TownFolder + "/" + source.name + ".prefab");
            }
            finally { DestroyImmediate(copy); }
        }

        [MenuItem("Lostshard/Town Previews/Seeded terrain preview")]
        private static void Open() => GetWindow<TownSitePreview>("Town sites");

        private void OnGUI()
        {
            seed = EditorGUILayout.IntField("World seed", seed);
            EditorGUILayout.HelpBox("Preview two flattened town sites using the saved town templates. This does not change server generation.", MessageType.Info);
            if (GUILayout.Button("Create terrain preview")) CreatePreview();
        }

        private static uint Hash(int seedValue, int x, int z)
        {
            uint h = unchecked((uint)seedValue ^ (uint)x * 0x9E3779B9u ^ (uint)z * 0x85EBCA6Bu);
            h = unchecked((h ^ (h >> 16)) * 0x7FEB352Du);
            h = unchecked((h ^ (h >> 15)) * 0x846CA68Bu);
            return h ^ (h >> 16);
        }

        private static List<Vector2Int> Sites(int value)
        {
            var candidates = new List<Vector2Int>();
            for (int x = -88; x <= 88; x += 16)
            for (int z = -88; z <= 88; z += 16)
            {
                // Reserve existing landmarks and the river, including the transition apron.
                if (Math.Abs(z - WorldTerrain.River(x)) < 58) continue;
                if (Math.Abs(x - 2.5) < 48 + 39 && Math.Abs(z - 44.3) < 48 + 35) continue;
                if (Math.Abs(x - 25.5) < 48 + 30 && Math.Abs(z + 38.1) < 48 + 30) continue;
                candidates.Add(new Vector2Int(x, z));
            }
            candidates.Sort((a, b) => Hash(value, a.x, a.y).CompareTo(Hash(value, b.x, b.y)));
            var result = new List<Vector2Int>();
            foreach (var candidate in candidates)
            {
                if (result.Count != 0 && Math.Max(Math.Abs(candidate.x - result[0].x), Math.Abs(candidate.y - result[0].y)) < 96) continue;
                result.Add(candidate);
                if (result.Count == 2) break;
            }
            return result;
        }

        private void CreatePreview()
        {
            var order = AssetDatabase.LoadAssetAtPath<GameObject>(TownFolder + "/Order_Town.prefab");
            var chaos = AssetDatabase.LoadAssetAtPath<GameObject>(TownFolder + "/Chaos_Town.prefab");
            if (order == null || chaos == null)
            {
                EditorUtility.DisplayDialog("Town sites", "Save both town prefabs first.", "OK"); return;
            }
            var sites = Sites(seed);
            if (sites.Count != 2)
            {
                EditorUtility.DisplayDialog("Town sites", "No two separated sites found for this map.", "OK"); return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("Seeded town sites " + seed);
            for (int i = 0; i < 2; i++)
            {
                var site = sites[i];
                float grade = (float)WorldTerrain.Height(site.x, site.y);
                var patch = new GameObject(i == 0 ? "Order terrain preview" : "Chaos terrain preview");
                patch.transform.SetParent(root.transform, false);
                patch.transform.localPosition = new Vector3(site.x, 0, site.y);
                var mesh = TerrainPatch(site, grade);
                patch.AddComponent<MeshFilter>().sharedMesh = mesh;
                patch.AddComponent<MeshRenderer>().sharedMaterial = i == 0 ? TownLayoutArt.Meadow : TownLayoutArt.Ash;
                patch.AddComponent<MeshCollider>().sharedMesh = mesh;
                var town = (GameObject)PrefabUtility.InstantiatePrefab(i == 0 ? order : chaos);
                town.transform.SetParent(root.transform, false);
                town.transform.localPosition = new Vector3(site.x, grade + 0.12f, site.y);
            }
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.3f;
            sun.transform.rotation = Quaternion.Euler(50, -35, 0);
            EditorSceneManager.SaveScene(scene, AssetDatabase.GenerateUniqueAssetPath("Assets/Lostshard/SeededTownPreview.unity"));
            Selection.activeGameObject = root;
            if (SceneView.lastActiveSceneView != null) SceneView.lastActiveSceneView.FrameSelected();
        }

        private static Mesh TerrainPatch(Vector2Int site, float grade)
        {
            const int radius = 48, stride = radius * 2 + 1;
            var vertices = new Vector3[stride * stride];
            var triangles = new int[(stride - 1) * (stride - 1) * 6];
            for (int z = 0; z < stride; z++)
            for (int x = 0; x < stride; x++)
            {
                int dx = x - radius, dz = z - radius;
                float original = (float)WorldTerrain.Height(site.x + dx, site.y + dz);
                float blend = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(42, radius, Math.Max(Math.Abs(dx), Math.Abs(dz))));
                vertices[z * stride + x] = new Vector3(dx, Mathf.Lerp(grade, original, blend), dz);
            }
            int t = 0;
            for (int z = 0; z < stride - 1; z++)
            for (int x = 0; x < stride - 1; x++)
            {
                int a = z * stride + x, b = a + 1, d = a + stride, c = d + 1;
                triangles[t++] = a; triangles[t++] = d; triangles[t++] = c;
                triangles[t++] = a; triangles[t++] = c; triangles[t++] = b;
            }
            var mesh = new Mesh { name = "Town terrain preview", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }
    }
}
