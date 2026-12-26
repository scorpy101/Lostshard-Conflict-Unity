using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using Lostshard.UnityGame;
const string folder="Assets/Lostshard/Characters/Mobs";
string[] names={"Goblin","Zombie","Rabbit","Chicken","Wolf"};float[] heights={1.35f,1.65f,.53f,.58f,1f};
var catalog=ScriptableObject.CreateInstance<MobCatalog>();catalog.creatures=new MobCatalog.Entry[5];var report=new List<object>();
AnimationClip SaveClip(AnimationClip source,string path,string label,bool loop)
{
 var c=UnityEngine.Object.Instantiate(source);c.name=label;var settings=AnimationUtility.GetAnimationClipSettings(c);settings.loopTime=loop;settings.loopBlend=loop;settings.keepOriginalPositionXZ=false;settings.keepOriginalOrientation=true;settings.loopBlendPositionXZ=true;AnimationUtility.SetAnimationClipSettings(c,settings);AssetDatabase.CreateAsset(c,path);return c;
}
for(int kind=0;kind<5;kind++)
{
 string name=names[kind],dir=folder+"/"+name;var path=AssetDatabase.FindAssets("t:Model",new[]{dir+"/Source"}).Select(AssetDatabase.GUIDToAssetPath).First(p=>p.EndsWith(".fbx"));
 var importer=(ModelImporter)AssetImporter.GetAtPath(path);importer.animationType=kind<2?ModelImporterAnimationType.Human:ModelImporterAnimationType.Generic;importer.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;importer.importCameras=false;importer.importLights=false;importer.materialImportMode=ModelImporterMaterialImportMode.None;
 var settings=importer.defaultClipAnimations;foreach(var c in settings){var n=c.name.ToLowerInvariant();c.loopTime=n.Contains("idle")||n.Contains("walk")||n.Contains("run")||n.Contains("gallop");c.lockRootRotation=true;c.lockRootPositionXZ=true;c.lockRootHeightY=true;c.keepOriginalPositionXZ=false;c.keepOriginalOrientation=true;}importer.clipAnimations=settings;importer.SaveAndReimport();
 var sources=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__")).ToArray();
 AnimationClip Find(params string[] patterns)=>sources.First(c=>patterns.Any(p=>c.name.IndexOf(p,StringComparison.OrdinalIgnoreCase)>=0));
 AnimationClip idle=Find(name=="Wolf"?"wolf_idle":name=="Rabbit"?"rabbit_Idle":"Idle"),walk=Find(name=="Wolf"?"wolf_walk":name=="Rabbit"?"1Hop":"Walk"),run=Find(name=="Wolf"?"wolf_run":name=="Rabbit"?"Gallop":"Run"),death=Find("Dead","Death","_dead");
 var root=new GameObject(name);var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));model.name="Model - editable imported rig";model.transform.SetParent(root.transform,false);var animator=model.GetComponent<Animator>();if(animator==null)animator=model.AddComponent<Animator>();
 if(kind<2&&(animator.avatar==null||!animator.avatar.isValid||!animator.avatar.isHuman))throw new Exception(name+" invalid Humanoid Avatar");
 var skins=model.GetComponentsInChildren<SkinnedMeshRenderer>();foreach(var r in skins)r.updateWhenOffscreen=true;
 var tex=AssetDatabase.FindAssets("t:Texture2D",new[]{dir+"/Source"}).Select(AssetDatabase.GUIDToAssetPath).ToArray();var basePath=tex.First(p=>!p.Contains("normal")&&!p.Contains("roughness")&&!p.Contains("metallic"));var normal=tex.First(p=>p.Contains("normal"));var ni=(TextureImporter)AssetImporter.GetAtPath(normal);ni.textureType=TextureImporterType.NormalMap;ni.SaveAndReimport();
 var material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name+" - editable"};material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(basePath));material.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(normal));material.EnableKeyword("_NORMALMAP");material.SetFloat("_Smoothness",.12f);AssetDatabase.CreateAsset(material,dir+"/"+name+".mat");foreach(var r in skins)r.sharedMaterial=material;
 var clipsDir=dir+"/Clips";AssetDatabase.CreateFolder(dir,"Clips");var states=new Dictionary<string,AnimationClip>{{"Idle",SaveClip(idle,clipsDir+"/Idle.anim","Idle",true)},{"Walk",SaveClip(walk,clipsDir+"/Walk.anim","Walk",true)},{"Run",SaveClip(run,clipsDir+"/Run.anim","Run",true)},{"Death",SaveClip(death,clipsDir+"/Death.anim","Death",false)}};
 AnimationClip Temporary(string action,float length)
 {
  var clip=new AnimationClip{name=action,frameRate=30};var bones=skins.SelectMany(r=>r.bones).Where(t=>t!=null).Distinct().ToArray();var values=bones.ToDictionary(t=>t,t=>new List<(float,Vector3,Quaternion)>());
  for(int frame=0;frame<=15;frame++)
  {
   float t=frame/15f;idle.SampleAnimation(model,t*Mathf.Min(idle.length,length));float pulse=Mathf.Sin(t*Mathf.PI);
   foreach(var bone in bones)
   {
    var r=bone.localRotation;if(bone.name=="head"||bone.name=="chest")r*=Quaternion.Euler((action=="Attack"?27:-12)*pulse,0,0);
    values[bone].Add((t*length,bone.localPosition,r));
   }
  }
  foreach(var b in bones){var binding=AnimationUtility.CalculateTransformPath(b,model.transform);var v=values[b];for(int i=0;i<3;i++){int axis=i;clip.SetCurve(binding,typeof(Transform),"m_LocalPosition."+"xyz"[i],new AnimationCurve(v.Select(a=>new Keyframe(a.Item1,a.Item2[axis])).ToArray()));}for(int i=0;i<4;i++){int axis=i;clip.SetCurve(binding,typeof(Transform),"m_LocalRotation."+"xyzw"[i],new AnimationCurve(v.Select(a=>new Keyframe(a.Item1,a.Item3[axis])).ToArray()));}}
  clip.EnsureQuaternionContinuity();AssetDatabase.CreateAsset(clip,clipsDir+"/"+action+".anim");return clip;
 }
 states["Attack"]=kind<2?SaveClip(Find(kind==0?"Right_Jab":"Attack"),clipsDir+"/Attack.anim","Attack",false):kind==4?Temporary("Attack",.75f):states["Idle"];
 states["Hurt"]=kind<2||kind==3?SaveClip(Find("Hit_Reaction","Hurt"),clipsDir+"/Hurt.anim","Hurt",false):Temporary("Hurt",.24f);
 var controller=AnimatorController.CreateAnimatorControllerAtPath(dir+"/"+name+".controller");var sm=controller.layers[0].stateMachine;foreach(var entry in states){var st=sm.AddState(entry.Key);st.motion=entry.Value;st.writeDefaultValues=true;if(entry.Key=="Idle")sm.defaultState=st;}animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
 states["Idle"].SampleAnimation(model,0);var bounds=new Bounds();bool first=true;foreach(var r in skins){if(first){bounds=r.bounds;first=false;}else bounds.Encapsulate(r.bounds);}float scale=heights[kind]/Mathf.Max(.01f,bounds.size.y);model.transform.localScale*=scale;model.transform.localPosition-=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z)*scale;
 foreach(var r in skins){var b=r.localBounds;b.Expand(2f);r.localBounds=b;}
 var visual=root.AddComponent<AnimatedMobVisual>();var so=new SerializedObject(visual);so.FindProperty("animator").objectReferenceValue=animator;var rs=so.FindProperty("skins");rs.arraySize=skins.Length;for(int i=0;i<skins.Length;i++)rs.GetArrayElementAtIndex(i).objectReferenceValue=skins[i];so.FindProperty("passive").boolValue=kind==2||kind==3;so.FindProperty("windupSeconds").floatValue=kind==1?.95f:kind==4?.51f:.72f;so.FindProperty("attackLength").floatValue=states["Attack"].length;so.ApplyModifiedPropertiesWithoutUndo();
 root.AddComponent<WildlifeTarget>();var collider=root.AddComponent<BoxCollider>();collider.isTrigger=true;collider.center=new Vector3(0,heights[kind]*.48f,0);collider.size=new Vector3(kind==4?.58f:heights[kind]*.48f,heights[kind],kind==4?1.1f:heights[kind]*.55f);
 catalog.creatures[kind]=new MobCatalog.Entry{name=name,prefab=PrefabUtility.SaveAsPrefabAsset(root,dir+"/"+name+".prefab")};report.Add(new{name,kind,height=heights[kind],human=animator.isHuman,clips=states.Select(k=>k.Key).ToArray(),bones=skins.Sum(s=>s.bones.Length)});UnityEngine.Object.DestroyImmediate(root);
}
AssetDatabase.CreateAsset(catalog,"Assets/Lostshard/Resources/Mob catalog.asset");AssetDatabase.SaveAssets();System.IO.File.WriteAllText("../_codex_build/mob-integration13/import-results.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));return report;
