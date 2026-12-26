using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using Lostshard.UnityGame;
var path="Assets/Lostshard/UI/Inventory/Rounded panel.png";
var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spriteBorder=new Vector4(8,8,8,8);importer.SaveAndReimport();
var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);if(sprite==null)throw new System.Exception("Rounded panel sprite import failed");
var w=UnityEngine.Object.FindFirstObjectByType<InventoryWorkspace>(FindObjectsInactive.Include);
foreach(var image in w.GetComponentsInChildren<Image>(true))
{
    if(image.sprite!=null || image.name=="Item icon" || image.name=="Icon")continue;
    image.sprite=sprite;
    if(image.type==Image.Type.Filled)image.preserveAspect=false;
    else image.type=Image.Type.Sliced;
}
PrefabUtility.ApplyPrefabInstance(w.gameObject,InteractionMode.AutomatedAction);
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(w.gameObject.scene);UnityEditor.SceneManagement.EditorSceneManager.SaveScene(w.gameObject.scene);
return "Applied rounded panels and corrected skill progress fills";
