using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Lostshard.UnityGame;
public static class StandingIdle14
{
 const string Folder="Assets/Lostshard/Characters/Skeletons";
 public static object Apply()
 {
  var path=Folder+"/Source/Standing Idle 9.fbx";
  var importer=(ModelImporter)AssetImporter.GetAtPath(path);
  var clips=importer.defaultClipAnimations;
  foreach(var c in clips){c.loopTime=true;c.loopPose=true;c.lockRootRotation=true;c.lockRootPositionXZ=true;c.lockRootHeightY=true;c.keepOriginalOrientation=true;c.keepOriginalPositionXZ=true;c.keepOriginalPositionY=true;}
  importer.clipAnimations=clips;importer.SaveAndReimport();
  var source=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Single(c=>c.name=="Idle_9");
  int changes=0;var results=new System.Collections.Generic.List<object>();
  var go=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/Skeleton Avatar.prefab"));go.hideFlags=HideFlags.HideAndDontSave;go.transform.position=Vector3.zero;
  try
  {
   var visual=go.GetComponent<SkeletonCharacterVisual>();int v=0;
   foreach(var name in new[]{"Blue","Grey","Red"})
   {
    var output=Folder+"/Animations/"+name+" Standing Idle 9.anim";var idle=AssetDatabase.LoadAssetAtPath<AnimationClip>(output);
    if(idle==null){idle=UnityEngine.Object.Instantiate(source);AssetDatabase.CreateAsset(idle,output);}else EditorUtility.CopySerialized(source,idle);
    idle.name=name+" Standing Idle 9";var settings=AnimationUtility.GetAnimationClipSettings(idle);settings.loopTime=true;settings.loopBlend=true;AnimationUtility.SetAnimationClipSettings(idle,settings);
    var controllerPath=Folder+"/Animations/"+name+" Locomotion.controller";
    foreach(var tree in AssetDatabase.LoadAllAssetsAtPath(controllerPath).OfType<BlendTree>())
    {
     var children=tree.children;bool changed=false;
     for(int i=0;i<children.Length;i++)if(children[i].motion!=null&&(children[i].motion.name==name+" Idle"||children[i].motion.name=="Standing Idle 9"||children[i].motion==idle)){children[i].motion=idle;changed=true;changes++;}
     if(changed){tree.children=children;EditorUtility.SetDirty(tree);}
    }
    var a=visual.AnimatorForVariant(v++);a.transform.parent.gameObject.SetActive(true);a.Rebind();a.SetFloat("GaitRate",1);a.SetBool("Grounded",true);a.SetFloat("Speed",0);
    float min=float.MaxValue;
    for(int f=0;f<=60;f++){a.Play("Locomotion",0,f/60f);a.Update(0);min=Mathf.Min(min,Sole(a));}
    var binding=AnimationUtility.GetCurveBindings(idle).Single(b=>b.propertyName=="RootT.y");var curve=AnimationUtility.GetEditorCurve(idle,binding);var keys=curve.keys;
    for(int i=0;i<keys.Length;i++)keys[i].value-=min/(a.humanScale*a.transform.lossyScale.y);
    curve.keys=keys;AnimationUtility.SetEditorCurve(idle,binding,curve);EditorUtility.SetDirty(idle);
    results.Add(new{name,soleCorrection=-min});
   }
  }
  finally{UnityEngine.Object.DestroyImmediate(go);}
  if(changes!=6)throw new Exception("Expected six forward/backward idle references, got "+changes);
  AssetDatabase.SaveAssets();return new{changes,results};
 }
 static float Sole(Animator a)
 {
  float min=float.MaxValue;
  foreach(var skin in a.GetComponentsInChildren<SkinnedMeshRenderer>()){var mesh=new Mesh();skin.BakeMesh(mesh,true);foreach(var p in mesh.vertices)min=Mathf.Min(min,skin.transform.TransformPoint(p).y);UnityEngine.Object.DestroyImmediate(mesh);}
  return min;
 }
 public static object Inspect()
 {
  var go=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/Skeleton Avatar.prefab"));go.hideFlags=HideFlags.HideAndDontSave;go.transform.position=Vector3.zero;
  var results=new System.Collections.Generic.List<object>();
  try
  {
   var visual=go.GetComponent<SkeletonCharacterVisual>();
   for(int v=0;v<3;v++)
   {
    var a=visual.AnimatorForVariant(v);a.transform.parent.gameObject.SetActive(true);a.Rebind();a.SetFloat("GaitRate",1);a.SetBool("Grounded",true);a.SetFloat("Speed",0);
    var samples=new System.Collections.Generic.List<object>();Vector3 start=Vector3.zero;float motion=0;
    foreach(float phase in new[]{0f,.25f,.5f,.75f,1f})
    {
     a.Play("Locomotion",0,phase);a.Update(0);float min=Sole(a);
     if(Mathf.Abs(min)>.006f)throw new Exception("Idle sole off ground: "+v+" "+min);
     var hand=a.GetBoneTransform(HumanBodyBones.RightHand);if(phase==0)start=hand.position;motion=Mathf.Max(motion,Vector3.Distance(start,hand.position));
     samples.Add(new{phase,min,hand=a.transform.InverseTransformPoint(hand.position).ToString("F5")});
    }
    if(motion<.01f)throw new Exception("Idle not animated");results.Add(new{variant=v,a.avatar.isValid,motion,samples});
   }
  }
  finally{UnityEngine.Object.DestroyImmediate(go);}
  System.IO.Directory.CreateDirectory("../_codex_build/idle-punch14");System.IO.File.WriteAllText("../_codex_build/idle-punch14/idle-import-results.json",Newtonsoft.Json.JsonConvert.SerializeObject(results,Newtonsoft.Json.Formatting.Indented));
  return results;
 }
}
