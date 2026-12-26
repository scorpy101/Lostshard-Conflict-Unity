using System;
using UnityEditor;
using UnityEngine;

namespace Lostshard.UnityGame.Editor
{
    public static class ImportedEnvironmentSetup
    {
        private const string Folder = "Assets/Lostshard/Environment/ImportedAdaptations";
        private const string ProfilePath = "Assets/Lostshard/Environment/Lostshard Environment Profile.asset";
        private const string Poly = "Assets/Polytope Studio/Lowpoly_Environments/Prefabs/";
        private const string Island = "Assets/JC_StylizedIsland/Prefabs/Nature/";
        private const string Fantasy = "Assets/FantasyEnvironments/Environments/";
        private const string Grass = "Assets/Stylized Grass Shader/Prefabs/";

        [MenuItem("Lostshard/Gameplay Prototype/Apply imported environment selection")]
        public static void Apply()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder("Assets/Lostshard/Environment", "ImportedAdaptations");
            var profile = AssetDatabase.LoadAssetAtPath<EnvironmentProfile>(ProfilePath);
            if (profile == null) throw new InvalidOperationException("Environment profile is missing.");
            var shader = Shader.Find("Lostshard/Environment Ground");
            if (shader == null) throw new InvalidOperationException("Ground shader is missing.");
            var groundPath = Folder + "/Stylized Ground.mat";
            var ground = AssetDatabase.LoadAssetAtPath<Material>(groundPath);
            if (ground == null)
            {
                ground = new Material(shader);
                AssetDatabase.CreateAsset(ground, groundPath);
            }
            ground.SetTexture("_GrassTex", Load<Texture2D>("Assets/Polytope Studio/Lowpoly_Environments/Sources/Textures/PT_Ground_Grass_Green_01.png"));
            ground.SetTexture("_RockTex", Load<Texture2D>(Fantasy + "Textures/ground_rock.png"));
            ground.SetColor("_GrassTint", Color.white);
            ground.SetColor("_AshTint", new Color(0.46f, 0.43f, 0.43f));
            EditorUtility.SetDirty(ground);

            var birch = Adapt("Birch URP", Fantasy + "Ambient-Occlusion-Trees/Prefabs/Birch_tree2.prefab", 0.65f, false);
            var rock1 = Adapt("Island Rock 01 URP", Island + "SM_Nature_Rock_01.prefab", 1.5f, false);
            var rock3 = Adapt("Island Rock 03 URP", Island + "SM_Nature_Rock_03.prefab", 1.4f, false);
            var ash1 = Adapt("Ash Rock 01 URP", Island + "SM_Nature_Rock_01.prefab", 2.2f, true);
            var ash3 = Adapt("Ash Rock 03 URP", Island + "SM_Nature_Rock_03.prefab", 2.0f, true);
            var palm = Adapt("Island Palm URP", Island + "SM_Nature_Tree_01.prefab", 1f, false);
            var largeAsh = Adapt("Ash Outcrop URP", Fantasy + "Prefabs/Rock1.prefab", 0.32f, true);
            Undo.RecordObject(profile, "Apply Lostshard environment selection");
            profile.groundMaterial = ground;
            profile.resourceTreeVisuals = new[] {
                Load<GameObject>(Poly + "Trees/PT_Fruit_Tree_01_green.prefab"),
                Load<GameObject>(Poly + "Trees/PT_Pine_Tree_03_green.prefab"), birch };
            profile.tropicalTrees = new[] { palm };
            profile.groundCover = new[] {
                Load<GameObject>(Grass + "GrassPatch.prefab"),
                Load<GameObject>(Grass + "GrassPatch.prefab"),
                Load<GameObject>(Grass + "Flowers/Groundcover_Clovers.prefab"),
                Load<GameObject>(Grass + "Flowers/Flower_Aster.prefab"),
                Load<GameObject>(Poly + "Plants/PT_Grass_02.prefab"),
                Load<GameObject>(Poly + "Flowers/PT_Poppy_02.prefab") };
            profile.tropicalCover = new[] {
                Load<GameObject>(Island + "SM_Nature_Plant_01.prefab"),
                Load<GameObject>(Island + "SM_Nature_Plant_02.prefab") };
            profile.rocks = new[] { rock1, rock3 };
            profile.tropicalRocks = new[] { rock1, rock3 };
            profile.chaosRocks = new[] { ash1, ash3, largeAsh };
            profile.coverPerChunk = 20;
            profile.rocksPerChunk = 2;
            PolytopeUrpSetup.ApplyProfile(profile);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            Selection.activeObject = profile;
        }

        private static T Load<T>(string path) where T : UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException("Missing asset " + path);

        private static GameObject Adapt(string name, string path, float scale, bool ash)
        {
            var output = Folder + "/" + name + ".prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(output);
            if (existing != null) return existing;
            var source = Load<GameObject>(path);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
            try
            {
                PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                instance.name = name;
                instance.transform.localScale *= scale;
                foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
                {
                    var materials = renderer.sharedMaterials;
                    for (var i = 0; i < materials.Length; i++)
                    {
                        var original = materials[i];
                        if (original == null) continue;
                        if (original.shader != null && original.shader.name.StartsWith("Shader Graphs/", StringComparison.Ordinal)) continue;
                        var materialPath = Folder + "/" + name + " " + original.name + ".mat";
                        var converted = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                        if (converted == null)
                        {
                            converted = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                            converted.name = name + " " + original.name;
                            converted.SetTexture("_BaseMap", original.HasProperty("_MainTex") ? original.GetTexture("_MainTex") : null);
                            var color = original.HasProperty("_Color") ? original.GetColor("_Color") : Color.white;
                            if (ash) color *= new Color(0.40f, 0.37f, 0.39f, 1);
                            converted.SetColor("_BaseColor", color);
                            converted.SetFloat("_Smoothness", 0.12f);
                            if (original.name.IndexOf("leav", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                converted.SetFloat("_AlphaClip", 1);
                                converted.SetFloat("_Cutoff", 0.35f);
                                converted.SetFloat("_Cull", 0);
                                converted.EnableKeyword("_ALPHATEST_ON");
                                converted.SetOverrideTag("RenderType", "TransparentCutout");
                                converted.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
                            }
                            AssetDatabase.CreateAsset(converted, materialPath);
                        }
                        materials[i] = converted;
                    }
                    renderer.sharedMaterials = materials;
                }
                return PrefabUtility.SaveAsPrefabAsset(instance, output);
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); }
        }
    }
}
