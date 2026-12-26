// Run in-memory with Unity Pipeline. No scene or gameplay modifications.
using UnityEditor;
using UnityEngine;

AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
var path = "Assets/Art/Generated/LocalImportFixture/LocalImportFixture.fbx";
var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
if (model == null) throw new System.Exception("FBX did not import");
var renderers = model.GetComponentsInChildren<Renderer>(true);
if (renderers.Length == 0) throw new System.Exception("No mesh renderer");
var mat = renderers[0].sharedMaterial;
if (mat == null || mat.shader.name != "Universal Render Pipeline/Lit")
    throw new System.Exception("URP material was not remapped");
if (mat.GetTexture("_BaseMap") == null || mat.GetTexture("_BumpMap") == null || mat.GetTexture("_MetallicGlossMap") == null)
    throw new System.Exception("Generated maps are not bound");
var normal = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(mat.GetTexture("_BumpMap")));
if (normal.textureType != TextureImporterType.NormalMap) throw new System.Exception("Normal import mode incorrect");
return new { passed = true, shader = mat.shader.name, material = AssetDatabase.GetAssetPath(mat),
    texture = AssetDatabase.GetAssetPath(mat.GetTexture("_BaseMap")), renderers = renderers.Length,
    normalImport = normal.textureType.ToString(), playModeUnchanged = EditorApplication.isPlaying };
