using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lostshard.UnityGame.Editor
{
    public static class TownEnvironmentPreview
    {
        [MenuItem("Lostshard/Gameplay Prototype/Create dressed town preview")]
        public static void Create()
        {
            const string source = "Assets/Lostshard/TownPreview 17.unity";
            var destination = AssetDatabase.GenerateUniqueAssetPath("Assets/Lostshard/TownPreview 18.unity");
            var profile = AssetDatabase.LoadAssetAtPath<EnvironmentProfile>(
                "Assets/Lostshard/Environment/Lostshard Environment Profile.asset");
            if (profile == null || profile.groundCover == null || profile.groundCover.Length == 0)
                throw new InvalidOperationException("Apply the imported environment selection first.");
            var previous = SceneManager.GetActiveScene();
            if (!AssetDatabase.CopyAsset(source, destination)) throw new InvalidOperationException("Scene copy failed.");
            var scene = EditorSceneManager.OpenScene(destination, OpenSceneMode.Additive);
            try
            {
                SceneManager.SetActiveScene(scene);
                var roots = scene.GetRootGameObjects();
                var order = roots.First(r => r.name == "Order_Town");
                var chaos = roots.First(r => r.name == "Chaos_Town");
                var bedMaterial = BedMaterial();
                Dress(order, profile, bedMaterial, false);
                Dress(chaos, profile, bedMaterial, true);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save dressed preview.");
                AssetDatabase.SaveAssets();
                Debug.Log("Dressed town preview saved at " + destination);
            }
            finally
            {
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static Material BedMaterial()
        {
            const string path = "Assets/Lostshard/Environment/ImportedAdaptations/Planted Beds.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/Polytope Studio/Lowpoly_Environments/Sources/Textures/PT_Ground_Grass_Green_01.png"));
            mat.SetTextureScale("_BaseMap", new Vector2(2, 2));
            mat.SetFloat("_Smoothness", 0.05f);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static void Dress(GameObject town, EnvironmentProfile profile, Material bed, bool chaos)
        {
            var blockers = town.GetComponentsInChildren<Renderer>(true)
                .Where(r => r.transform.parent == null ||
                    !r.transform.IsChildOf(town.transform.Find("Town foundation")))
                .Select(r => r.bounds).ToArray();
            var group = new GameObject(chaos ? "Ash landscape dressing" : "Planted gardens");
            group.transform.SetParent(town.transform, false);
            var used = new List<Vector3>();
            var random = new System.Random(chaos ? 913 : 317);
            for (var attempt = 0; attempt < 160 && used.Count < (chaos ? 7 : 8); attempt++)
            {
                var x = (float)(random.NextDouble() * 52 - 26);
                var z = (float)(random.NextDouble() * 52 - 26);
                if (Mathf.Abs(x) < 7 || Mathf.Abs(z) < 7) continue;
                var point = town.transform.TransformPoint(new Vector3(x, 0, z));
                var radius = chaos ? 1.7f : 2.7f;
                if (blockers.Any(b => Overlap(b, point, radius)) ||
                    used.Any(p => Vector2.Distance(new Vector2(p.x, p.z), new Vector2(point.x, point.z)) < radius * 2.3f))
                    continue;
                used.Add(point);
                if (chaos)
                {
                    Spawn(profile.chaosRocks[(used.Count - 1) % profile.chaosRocks.Length], group.transform,
                        point, random.Next(360), 0.7f);
                    continue;
                }
                var plot = GameObject.CreatePrimitive(PrimitiveType.Cube);
                plot.name = "Garden bed";
                plot.transform.SetParent(group.transform, true);
                plot.transform.position = point + Vector3.up * 0.04f;
                plot.transform.localScale = new Vector3(4.7f, 0.10f, 4.7f);
                plot.GetComponent<Renderer>().sharedMaterial = bed;
                for (var j = 0; j < 4; j++)
                {
                    var offset = new Vector3((j % 2 == 0 ? -1 : 1) * 1.15f, 0.10f,
                        (j < 2 ? -1 : 1) * 1.15f);
                    Spawn(profile.groundCover[(j + used.Count) % profile.groundCover.Length],
                        group.transform, point + offset, random.Next(360), 0.8f);
                }
                if (used.Count % 3 == 0 && profile.resourceTreeVisuals.Length > 0)
                    Spawn(profile.resourceTreeVisuals[(used.Count / 3 - 1) % profile.resourceTreeVisuals.Length],
                        group.transform, point + Vector3.up * 0.1f, random.Next(360), 0.55f);
            }
        }

        private static bool Overlap(Bounds b, Vector3 p, float radius) =>
            p.x + radius > b.min.x && p.x - radius < b.max.x &&
            p.z + radius > b.min.z && p.z - radius < b.max.z;

        private static void Spawn(GameObject prefab, Transform parent, Vector3 position, float yaw, float scale)
        {
            if (prefab == null) return;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.SetParent(parent, false);
            instance.transform.position = position;
            instance.transform.rotation = Quaternion.Euler(0, yaw, 0);
            instance.transform.localScale *= scale;
        }
    }
}
