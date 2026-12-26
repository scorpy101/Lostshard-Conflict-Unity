using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Lostshard.UnityGame.Editor
{
    public static class TownPrefabBuilder
    {
        private const string Staging = "Assets/Lostshard/Generated/TownAssets";
        private const string HighQualityStaging = "Assets/Lostshard/Generated/TownAssets_HQ";

        [Serializable] private class MaterialInfo
        {
            public string name, baseColor, normal;
        }

        [Serializable] private class AssetInfo
        {
            public string town, name;
            public MaterialInfo[] materials;
        }

        [MenuItem("Lostshard/Build staged town prefabs")]
        public static void Build() => BuildFolder(Staging);

        [MenuItem("Lostshard/Build high-quality town prefabs")]
        public static void BuildHighQuality() => BuildFolder(HighQualityStaging);

        private static void BuildFolder(string staging)
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            if (!Directory.Exists(staging))
            {
                Debug.Log("No staged town assets found.");
                return;
            }

            foreach (var path in Directory.GetFiles(staging, "assetinfo.json", SearchOption.AllDirectories))
            {
                var folder = Path.GetDirectoryName(path).Replace('\\', '/');
                var prefabPath = folder + "/" + Path.GetFileName(folder) + ".prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null)
                    continue;
                try { BuildOne(folder, prefabPath); }
                catch (Exception error) { Debug.LogError($"Could not build {folder}: {error.Message}"); }
            }
            AssetDatabase.SaveAssets();
        }

        internal static void BuildOne(string folder, string prefabPath)
        {
            var info = JsonUtility.FromJson<AssetInfo>(File.ReadAllText(folder + "/assetinfo.json"));
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "/Model.fbx");
            if (model == null) throw new InvalidOperationException("Model.fbx could not be imported.");

            var root = new GameObject(info.name);
            try
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
                instance.transform.SetParent(root.transform, false);
                foreach (var renderer in instance.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var materials = renderer.sharedMaterials;
                    for (var i = 0; i < materials.Length; i++)
                    {
                        var original = materials[i];
                        if (original == null) continue;
                        var entry = Array.Find(info.materials, item => item.name == original.name);
                        if (entry == null) continue;
                        var materialPath = folder + "/" + Array.IndexOf(info.materials, entry) + "_URP.mat";
                        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                        if (material == null)
                        {
                            var shader = Shader.Find("Universal Render Pipeline/Lit");
                            if (shader == null) throw new InvalidOperationException("URP Lit shader unavailable.");
                            material = new Material(shader);
                            if (!string.IsNullOrEmpty(entry.baseColor))
                            {
                                if (folder.StartsWith(HighQualityStaging)) AllowHighResolution(folder + "/" + entry.baseColor);
                                material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "/" + entry.baseColor));
                            }
                            material.SetColor("_BaseColor", Color.white);
                            if (!string.IsNullOrEmpty(entry.normal))
                            {
                                var normalPath = folder + "/" + entry.normal;
                                if (folder.StartsWith(HighQualityStaging)) AllowHighResolution(normalPath);
                                if (AssetImporter.GetAtPath(normalPath) is TextureImporter importer && importer.textureType != TextureImporterType.NormalMap)
                                {
                                    importer.textureType = TextureImporterType.NormalMap;
                                    importer.SaveAndReimport();
                                }
                                material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
                                material.EnableKeyword("_NORMALMAP");
                            }
                            AssetDatabase.CreateAsset(material, materialPath);
                        }
                        materials[i] = material;
                    }
                    renderer.sharedMaterials = materials;
                }
                foreach (var filter in instance.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (filter.sharedMesh == null) continue;
                    var collider = filter.GetComponent<MeshCollider>();
                    if (collider == null) collider = filter.gameObject.AddComponent<MeshCollider>();
                    collider.convex = false;
                    collider.sharedMesh = filter.sharedMesh;
                }
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        private static void AllowHighResolution(string path)
        {
            if (AssetImporter.GetAtPath(path) is TextureImporter importer && importer.maxTextureSize < 4096)
            {
                importer.maxTextureSize = 4096;
                importer.SaveAndReimport();
            }
        }
    }
}

