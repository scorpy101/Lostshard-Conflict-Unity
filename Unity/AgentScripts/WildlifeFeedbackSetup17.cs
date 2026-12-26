using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Lostshard.UnityGame;
public static class WildlifeFeedbackSetup17
{
 public sealed class Volume{public int kind;public string name;public float radius,height;}
 static void Ref(UnityEngine.Object target,string name,UnityEngine.Object value){var s=new SerializedObject(target);s.FindProperty(name).objectReferenceValue=value;s.ApplyModifiedPropertiesWithoutUndo();}
 public static object Apply()
 {
  if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode first.");
  var volumes=Newtonsoft.Json.JsonConvert.DeserializeObject<Volume[]>(File.ReadAllText("../_codex_build/wildlife-feedback17/body-volumes.json"));
  var catalog=AssetDatabase.LoadAssetAtPath<MobCatalog>("Assets/Lostshard/Resources/Mob catalog.asset");
  foreach(var v in volumes)
  {
   var path=AssetDatabase.GetAssetPath(catalog.Prefab((byte)v.kind));var root=PrefabUtility.LoadPrefabContents(path);
   try
   {
    foreach(var old in root.GetComponents<Collider>())UnityEngine.Object.DestroyImmediate(old);
    var hit=root.AddComponent<CapsuleCollider>();hit.isTrigger=true;hit.direction=1;hit.radius=v.radius;hit.height=v.height;hit.center=new Vector3(0,v.height*.5f,0);
    var visual=root.GetComponent<AnimatedMobVisual>();var s=new SerializedObject(visual);s.FindProperty("hitTint").colorValue=new Color(1.8f,.16f,.14f,1);s.FindProperty("hitFlashSeconds").floatValue=.26f;s.ApplyModifiedPropertiesWithoutUndo();PrefabUtility.SaveAsPrefabAsset(root,path);
   }
   finally{PrefabUtility.UnloadPrefabContents(root);}
  }
  var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();var camera=UnityEngine.Object.FindFirstObjectByType<PlayerCameraRig>();
  var ui=UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).First(t=>t.name=="Editable Lostshard UI");
  var found=ui.Find("Damage feedback - editable");GameObject panel;
  if(found==null){panel=new GameObject("Damage feedback - editable",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));panel.transform.SetParent(ui,false);}else panel=found.gameObject;
  var rect=(RectTransform)panel.transform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;panel.transform.SetAsLastSibling();
  var image=panel.GetComponent<Image>();image.color=new Color(.9f,.025f,.02f,0);image.raycastTarget=false;image.maskable=false;
  Directory.CreateDirectory("Assets/Lostshard/UI/Combat");
  PrefabUtility.SaveAsPrefabAssetAndConnect(panel,"Assets/Lostshard/UI/Combat/Damage feedback.prefab",InteractionMode.AutomatedAction);
  var feedback=session.GetComponent<PlayerDamageFeedback>();if(feedback==null)feedback=session.gameObject.AddComponent<PlayerDamageFeedback>();Ref(feedback,"session",session);Ref(feedback,"cameraRig",camera);Ref(feedback,"screenTint",image);
  var props=new SerializedObject(feedback);props.FindProperty("hitColor").colorValue=new Color(.9f,.025f,.02f,.17f);props.FindProperty("fadeSeconds").floatValue=.3f;props.ApplyModifiedPropertiesWithoutUndo();
  var cam=new SerializedObject(camera);cam.FindProperty("damageKickDegrees").floatValue=.7f;cam.FindProperty("damageKickSeconds").floatValue=.24f;cam.ApplyModifiedPropertiesWithoutUndo();
  var motor=new SerializedObject(session.Player);motor.FindProperty("hitPushSeconds").floatValue=.16f;motor.ApplyModifiedPropertiesWithoutUndo();
  AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(session.gameObject.scene);EditorSceneManager.SaveScene(session.gameObject.scene);
  return new{capsules=volumes.Length,overlay=panel.name,nonblocking=!image.raycastTarget};
 }
}
