using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Lostshard.UnityGame;
var session=Object.FindFirstObjectByType<GameplaySession>();var ui=Object.FindFirstObjectByType<PlaytestInterface>();ui.Close();
var player=session.Player;var visual=player.GetComponentInChildren<SkeletonCharacterVisual>();var presentation=visual.GetComponent<SkeletonHeldItems>();
var rig=Camera.main.GetComponent<PlayerCameraRig>();var mode=typeof(PlayerCameraRig).GetField("mode",BindingFlags.NonPublic|BindingFlags.Instance);mode.SetValue(rig,0);
var flags=BindingFlags.NonPublic|BindingFlags.Instance;var worldField=typeof(SkeletonHeldItems).GetField("worldItem",flags);var viewField=typeof(SkeletonHeldItems).GetField("viewItem",flags);
void Assert(bool value,string why){if(!value)throw new Exception(why);}
var rows=new List<object>();
foreach(EquipmentLook item in Enum.GetValues(typeof(EquipmentLook)))if(SkeletonHeldItems.IsActionable(item)){
 session.SetHeldItem(item);await Task.Delay(65);
 var world=(GameObject)worldField.GetValue(presentation);var view=(GameObject)viewField.GetValue(presentation);
 Assert(world!=null&&view!=null,"Missing held model "+item);Assert(world.transform.parent==visual.ActiveAnimator.GetBoneTransform(HumanBodyBones.RightHand),"World item not on native hand");
 Assert(view.transform.parent==Object.FindFirstObjectByType<FirstPersonHands>().RightHand,"View item not on native view hand");Assert(view.activeInHierarchy,"First-person item hidden");
 Assert(world.GetComponentsInChildren<Collider>(true).Length==0,"Cosmetic held item changes collision");
 var renderers=world.GetComponentsInChildren<Renderer>();Assert(renderers.All(r=>r.sharedMaterial!=null&&r.sharedMaterial.name!="Default-Material"),"Unauthored held material");
 var b=renderers[0].bounds;foreach(var r in renderers)b.Encapsulate(r.bounds);var size=Mathf.Max(b.size.x,b.size.y,b.size.z);
 Assert(size>.04f&&size<1.6f,"Held model scale wrong: "+item+" "+size);rows.Add(new{item=item.ToString(),metres=size,renderers=renderers.Length});
}
session.SetHeldItem(EquipmentLook.StoneSword);await Task.Delay(75);mode.SetValue(rig,2);await Task.Delay(60);
var currentWorld=(GameObject)worldField.GetValue(presentation);var currentView=(GameObject)viewField.GetValue(presentation);
Assert(currentWorld.GetComponentsInChildren<Renderer>().All(r=>r.shadowCastingMode==ShadowCastingMode.On),"F5 held model not visible");Assert(!currentView.activeInHierarchy,"First-person item doubles in F5");
ScreenCapture.CaptureScreenshot(System.IO.Path.GetFullPath("../_codex_build/locomotion-review/sword-f5.png"));await Task.Delay(50);mode.SetValue(rig,0);
// Existing packed equipment values (<=15) and expanded Held values both reach the remote hand.
var remote=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Lostshard/Characters/Skeletons/Skeleton Avatar.prefab"));remote.transform.position=new Vector3(1000,0,0);
try{
 var v=remote.GetComponent<SkeletonCharacterVisual>();var p=remote.GetComponent<SkeletonHeldItems>();
 foreach(var look in new[]{EquipmentLook.StoneSword,EquipmentLook.Bow}){
  v.PresentRemote(new RemotePose{Pose=new PlayerPose{Equipment=(byte)(look<=EquipmentLook.Campfire?(byte)look:0),Held=look>EquipmentLook.Campfire?look:EquipmentLook.Empty},Alignment=Alignment.Lawful});await Task.Delay(80);
  var model=(GameObject)worldField.GetValue(p);Assert(v.HeldItem==look&&model!=null,"Remote gear compatibility failed: "+look);Assert(viewField.GetValue(p)==null,"Remote actor created first-person duplicate");
 }
}finally{Object.DestroyImmediate(remote);}
session.SetHeldItem(EquipmentLook.Planks);await Task.Delay(60);Assert(worldField.GetValue(presentation)==null,"Building block is being wielded as a tool");
ui.Select(0);await Task.Delay(80);
ScreenCapture.CaptureScreenshot(System.IO.Path.GetFullPath("../_codex_build/locomotion-review/sword-first-person.png"));
System.IO.File.WriteAllText("../_codex_build/locomotion-review/held-results.json",Newtonsoft.Json.JsonConvert.SerializeObject(rows,Newtonsoft.Json.Formatting.Indented));
return new{result="PASS",checks="Ten saved held models; native hand attachments; metre scale; collider-free; F5/first-person visibility; packed/extended remote equipment; no wielded building blocks",rows};
