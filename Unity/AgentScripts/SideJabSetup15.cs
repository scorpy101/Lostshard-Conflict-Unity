using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Lostshard.UnityGame;
public static class SideJabSetup15
{
 public static object Apply()
 {
  if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode before saving jab poses.");
  var hands=UnityEngine.Object.FindFirstObjectByType<FirstPersonHands>(FindObjectsInactive.Include);
  var poses=(FirstPersonHands.ArmPose[])typeof(FirstPersonHands).GetField("poses",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(hands);
  var go=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Lostshard/Characters/Skeletons/Skeleton Avatar.prefab"));go.hideFlags=HideFlags.HideAndDontSave;
  var results=new System.Collections.Generic.List<object>();
  try
  {
   var visual=go.GetComponent<SkeletonCharacterVisual>();
   for(int v=0;v<3;v++)
   {
    var a=visual.AnimatorForVariant(v);a.transform.parent.gameObject.SetActive(true);a.cullingMode=AnimatorCullingMode.AlwaysAnimate;a.Rebind();a.SetBool("Grounded",true);a.SetFloat("Speed",6);a.SetFloat("GaitRate",1);a.Play("Locomotion",0,.4f);a.Play("Punch",1,.4f);a.SetLayerWeight(1,1);
    int posture=a.GetLayerIndex("Punch posture");if(posture>=0){a.Play("Running upper body",posture,.4f);a.SetLayerWeight(posture,1);}a.Update(.00001f);
    var forearm=a.GetBoneTransform(HumanBodyBones.RightLowerArm);var wrist=a.GetBoneTransform(HumanBodyBones.RightHand);var knuckle=a.GetBoneTransform(HumanBodyBones.RightMiddleProximal);var thumb=a.GetBoneTransform(HumanBodyBones.RightThumbProximal);
    forearm.rotation=Quaternion.FromToRotation(wrist.position-forearm.position,Vector3.forward)*forearm.rotation;
    var forward=(knuckle.position-wrist.position).normalized;var up=Vector3.Cross(forward,wrist.position-thumb.position).normalized;
    wrist.rotation=Quaternion.Inverse(Quaternion.LookRotation(forward,up))*wrist.rotation;
    var source=poses[v].paths.Select(p=>a.transform.Find(p)).ToArray();
    var indices=Enumerable.Range(0,source.Length).Where(i=>source[i]!=null&&source[i]!=forearm&&source[i].IsChildOf(forearm)).ToArray();
    if(indices.Length<4)throw new Exception("Incomplete jab rig for variant "+v);
    poses[v].jabBoneIndices=indices;poses[v].jabLocalPositions=indices.Select(i=>source[i].localPosition).ToArray();poses[v].jabLocalRotations=indices.Select(i=>source[i].localRotation).ToArray();poses[v].jabForearmRotation=forearm.rotation;
    results.Add(new{variant=v,bones=indices.Length,axis=Vector3.Dot((knuckle.position-wrist.position).normalized,(wrist.position-forearm.position).normalized)});
   }
  }
  finally{UnityEngine.Object.DestroyImmediate(go);}
  EditorUtility.SetDirty(hands);var data=new SerializedObject(hands);
  data.FindProperty("jabChamber").vector3Value=new Vector3(.24f,-.16f,.26f);data.FindProperty("jabContact").vector3Value=new Vector3(0,0,.5f);data.FindProperty("punchAimOffset").vector2Value=Vector2.zero;
  data.FindProperty("jabExtension").animationCurveValue=new AnimationCurve(new Keyframe(0,0),new Keyframe(.10f,0),new Keyframe(.34f,1),new Keyframe(.42f,1),new Keyframe(.82f,0),new Keyframe(1,0));data.ApplyModifiedProperties();
  EditorSceneManager.MarkSceneDirty(hands.gameObject.scene);EditorSceneManager.SaveScene(hands.gameObject.scene);return results;
 }
}
