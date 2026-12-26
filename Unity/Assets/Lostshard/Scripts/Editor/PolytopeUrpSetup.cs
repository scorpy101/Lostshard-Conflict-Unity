using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lostshard.UnityGame.Editor
{
    public static class PolytopeUrpSetup
    {
        private const string Folder = "Assets/Lostshard/Environment/ImportedAdaptations/";
        private const string Source = "Assets/Polytope Studio/Lowpoly_Environments/Prefabs/";

        [MenuItem("Lostshard/Gameplay Prototype/Fix Polytope vegetation for URP")]
        public static void Fix()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            var scene = SceneManager.GetActiveScene();
            if (scene.path == "Assets/Lostshard/TownPreview 18.unity" && scene.isDirty)
                throw new InvalidOperationException("Save your scene changes first.");
            var profile = AssetDatabase.LoadAssetAtPath<EnvironmentProfile>(
                "Assets/Lostshard/Environment/Lostshard Environment Profile.asset");
            if (profile == null) throw new InvalidOperationException("Environment profile is missing.");
            var map = ApplyProfile(profile);
            if (scene.path == "Assets/Lostshard/TownPreview 18.unity")
            {
                var roots = scene.GetRootGameObjects();
                foreach (var root in roots)
                {
                    var garden = root.transform.Find("Planted gardens");
                    if (garden == null) continue;
                    var children = new List<Transform>();
                    foreach (Transform child in garden) children.Add(child);
                    foreach (var child in children)
                    {
                        var original = PrefabUtility.GetCorrespondingObjectFromSource(child.gameObject);
                        if (original == null || !map.TryGetValue(original, out var replacement)) continue;
                        var instance = (GameObject)PrefabUtility.InstantiatePrefab(replacement, scene);
                        instance.transform.SetParent(child.parent, false);
                        instance.transform.localPosition = child.localPosition;
                        instance.transform.localRotation = child.localRotation;
                        instance.transform.localScale = child.localScale;
                        instance.transform.SetSiblingIndex(child.GetSiblingIndex());
                        UnityEngine.Object.DestroyImmediate(child.gameObject);
                    }
                }
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();
        }

        public static Dictionary<GameObject, GameObject> ApplyProfile(EnvironmentProfile profile)
        {
            var map = new Dictionary<GameObject, GameObject>();
            Add(map, "Trees/PT_Fruit_Tree_01_green.prefab", "Fruit Tree");
            Add(map, "Trees/PT_Pine_Tree_03_green.prefab", "Pine Tree");
            Add(map, "Plants/PT_Grass_02.prefab", "Grass");
            Add(map, "Flowers/PT_Poppy_02.prefab", "Poppy");
            Undo.RecordObject(profile, "Convert vegetation to URP");
            Replace(profile.resourceTreeVisuals, map);
            Replace(profile.groundCover, map);
            EditorUtility.SetDirty(profile);
            return map;
        }

        private static void Replace(GameObject[] array, Dictionary<GameObject, GameObject> map)
        {
            if (array == null) return;
            for (int i = 0; i < array.Length; i++)
                if (array[i] != null && map.TryGetValue(array[i], out var replacement)) array[i] = replacement;
        }

        private static void Add(Dictionary<GameObject, GameObject> map, string path, string name)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(Source + path);
            if (source == null) throw new InvalidOperationException("Missing " + path);
            var output = Folder + "Polytope " + name + " URP.prefab";
            var result = AssetDatabase.LoadAssetAtPath<GameObject>(output);
            if (result == null)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
                try
                {
                    PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    instance.name = "Polytope " + name + " URP";
                    foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
                    {
                        var materials = renderer.sharedMaterials;
                        for (int i = 0; i < materials.Length; i++)
                        {
                            var old = materials[i];
                            if (old == null || old.shader == null || !old.shader.name.StartsWith("Polytope Studio/")) continue;
                            var materialPath = Folder + "URP " + old.name + ".mat";
                            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                            if (material == null)
                            {
                                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                                var texture = old.HasProperty("_BaseTexture") ? old.GetTexture("_BaseTexture")
                                    : old.HasProperty("_BASETEXTURE") ? old.GetTexture("_BASETEXTURE") : null;
                                material.SetTexture("_BaseMap", texture);
                                material.SetColor("_BaseColor", Color.white);
                                material.SetFloat("_Smoothness", 0.08f);
                                var cutout = old.shader.name.Contains("Foliage") || old.shader.name.Contains("Plants") ||
                                    old.shader.name.Contains("Flowers");
                                if (cutout)
                                {
                                    material.SetFloat("_AlphaClip", 1);
                                    material.SetFloat("_Cutoff", 0.35f);
                                    material.SetFloat("_Cull", 0);
                                    material.EnableKeyword("_ALPHATEST_ON");
                                    material.SetOverrideTag("RenderType", "TransparentCutout");
                                    material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
                                    material.doubleSidedGI = true;
                                }
                                AssetDatabase.CreateAsset(material, materialPath);
                            }
                            materials[i] = material;
                        }
                        renderer.sharedMaterials = materials;
                    }
                    result = PrefabUtility.SaveAsPrefabAsset(instance, output);
                }
                finally { UnityEngine.Object.DestroyImmediate(instance); }
            }
            map.Add(source, result);
        }
    }
}
