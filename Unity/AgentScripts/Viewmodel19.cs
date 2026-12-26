using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Lostshard.UnityGame;
public static class Viewmodel19
{
 public static object Apply()
 {
  var hands=UnityEngine.Object.FindFirstObjectByType<FirstPersonHands>();var poses=(FirstPersonHands.ArmPose[])typeof(FirstPersonHands).GetField("poses",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(hands);
  var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Lostshard/Characters/Skeletons/Skeleton Avatar.prefab").GetComponent<SkeletonCharacterVisual>();
  for(int i=0;i<3;i++){var p=poses[i];p.viewRotation=p.root.transform.localRotation;var a=p.root.GetComponent<Animator>();if(a==null)a=p.root.AddComponent<Animator>();a.avatar=source.AnimatorForVariant(i).avatar;a.runtimeAnimatorController=source.AnimatorForVariant(i).runtimeAnimatorController;a.applyRootMotion=false;a.cullingMode=AnimatorCullingMode.AlwaysAnimate;a.enabled=false;p.viewAnimator=a;}
  EditorUtility.SetDirty(hands);EditorSceneManager.MarkSceneDirty(hands.gameObject.scene);EditorSceneManager.SaveScene(hands.gameObject.scene);
  var path="Assets/Lostshard/Characters/Mobs/Chicken/Chicken.prefab";var root=PrefabUtility.LoadPrefabContents(path);
  try{
   var visual=root.GetComponent<AnimatedMobVisual>();var a=root.GetComponentInChildren<Animator>();var pivot=new GameObject("Death fall - editable").transform;pivot.SetParent(root.transform,false);a.transform.SetParent(pivot,true);
   a.Rebind();a.Play("Death",0,1);a.Update(0);pivot.localRotation=Quaternion.Euler(0,0,90);float min=float.MaxValue;
   foreach(var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>()){var m=new Mesh();skin.BakeMesh(m,true);foreach(var v in m.vertices)min=Mathf.Min(min,skin.transform.TransformPoint(v).y);UnityEngine.Object.DestroyImmediate(m);}
   pivot.localRotation=Quaternion.identity;a.Rebind();a.Play("Idle",0,0);a.Update(0);
   var s=new SerializedObject(visual);s.FindProperty("deathPivot").objectReferenceValue=pivot;s.FindProperty("deathOffset").vector3Value=new Vector3(0,-min+.015f,0);s.ApplyModifiedPropertiesWithoutUndo();PrefabUtility.SaveAsPrefabAsset(root,path);
  }finally{PrefabUtility.UnloadPrefabContents(root);}AssetDatabase.SaveAssets();return new{views=3,chickenSideFall=true};
 }
}
