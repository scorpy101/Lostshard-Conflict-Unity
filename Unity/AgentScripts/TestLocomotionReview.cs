using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Lostshard.UnityGame;

var session=Object.FindFirstObjectByType<GameplaySession>();var game=Object.FindFirstObjectByType<LostshardGameplay>();
if(!session.Connected)await session.ConnectAsync(new Guid("3207785c-1219-4fd5-bc5e-e54df9631f02"),"UIReview");
if(!session.Connected)throw new Exception("Review connection failed");
var login=Object.FindFirstObjectByType<LocalLoginView>();((GameObject)new SerializedObject(login).FindProperty("loginPanel").objectReferenceValue).SetActive(false);
var player=session.Player;var body=player.GetComponent<CharacterController>();var rig=Camera.main.GetComponent<PlayerCameraRig>();rig.enabled=true;rig.SetUiMode(false);player.enabled=true;
var ui=Object.FindFirstObjectByType<PlaytestInterface>();ui.Close();
typeof(PlayerCameraRig).GetField("mode",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(rig,0);
typeof(PlayerCameraRig).GetField("pitch",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(rig,0f);
var visual=player.GetComponentInChildren<SkeletonCharacterVisual>();var hands=Object.FindFirstObjectByType<FirstPersonHands>();
var hand=(Transform)new SerializedObject(hands).FindProperty("hand").objectReferenceValue;
var poses=(FirstPersonHands.ArmPose[])typeof(FirstPersonHands).GetField("poses",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(hands);
void Assert(bool value,string message){if(!value)throw new Exception(message);}
async Task Travel(Vector3 target){player.enabled=false;while(Vector3.Distance(player.transform.position,target)>1){body.enabled=false;player.transform.position=Vector3.MoveTowards(player.transform.position,target,1);body.enabled=true;await game.RefreshAsync();}body.enabled=false;player.transform.position=target;body.enabled=true;await game.RefreshAsync();player.enabled=true;}
void Synced(){var pose=poses[visual.CurrentVariant];Assert(pose.root.activeInHierarchy,"View arms hidden");for(int i=0;i<pose.bones.Length;i++)Assert(pose.source[i]==null||Quaternion.Angle(pose.source[i].localRotation,pose.bones[i].localRotation)<.25f,"View bone not synchronized: "+pose.paths[i]);}
var rows=new List<object>();var keyboard=InputSystem.AddDevice<Keyboard>("LocomotionReview");
System.IO.Directory.CreateDirectory("../_codex_build/locomotion-review");
try{
 await Travel(new Vector3(21.9208f,.77f,32.3f));player.transform.rotation=Quaternion.identity;await Task.Delay(220);session.SetHeldItem(EquipmentLook.Empty);await Task.Delay(60);Synced();var restMount=hand.localPosition;
 foreach(var check in new[]{(keys:new[]{Key.W,Key.A},yaw:-45f,back:false),(keys:new[]{Key.S,Key.D},yaw:-45f,back:true),(keys:new[]{Key.S},yaw:0f,back:true),(keys:new[]{Key.S,Key.A},yaw:45f,back:true),(keys:new[]{Key.W},yaw:0f,back:false)}){
  InputSystem.QueueStateEvent(keyboard,new KeyboardState(check.keys));await Task.Delay(500);Synced();
  Assert(Mathf.Abs(Mathf.DeltaAngle(visual.FacingYaw,check.yaw))<7,"Unexpected body heading: "+visual.FacingYaw+" expected "+check.yaw);
  Assert(visual.MovingBackward==check.back,"Wrong backward selection");
  Assert(Mathf.Abs(Mathf.DeltaAngle(player.transform.eulerAngles.y,0))<.2f,"Aim root rotated");
  Assert(visual.ActiveAnimator.GetFloat("Backward")>(check.back?.95f:-.01f),"Reverse blend did not settle");
  rows.Add(new{heading=visual.FacingYaw,reverse=visual.MovingBackward,clips=visual.ActiveAnimator.GetCurrentAnimatorClipInfo(0).Where(c=>c.weight>.05f).Select(c=>c.clip.name).ToArray()});
 }
 InputSystem.QueueStateEvent(keyboard,new KeyboardState());await Task.Delay(250);await Travel(new Vector3(21.9208f,3.09f,23.033f));
 InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W,Key.LeftShift));var start=Time.time;int stairsJump=0,samples=0;float mountDelta=0;
 while(Time.time-start<1.25f){await Task.Delay(12);samples++;if(!visual.VisuallyGrounded)stairsJump++;mountDelta=Mathf.Max(mountDelta,Vector3.Distance(hand.localPosition,restMount));}
 InputSystem.QueueStateEvent(keyboard,new KeyboardState());Synced();Assert(mountDelta<.025f,"Stair descent moved/zoomed the arm rig: "+mountDelta);
 rows.Add(new{stairsSamples=samples,stairsAirSamples=stairsJump,mountDelta,end=player.transform.position.ToString()});
 await Travel(new Vector3(21.9208f,.77f,32.3f));await Task.Delay(160);
 InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Space));await Task.Delay(45);InputSystem.QueueStateEvent(keyboard,new KeyboardState());
 await Task.Delay(140);Synced();Assert(!visual.VisuallyGrounded,"Actual jump did not animate");Assert(Vector3.Distance(hand.localPosition,restMount)<.025f,"Jump changed arm framing");
 var jumpPose=poses[visual.CurrentVariant];
 foreach(var bone in new[]{HumanBodyBones.LeftHand,HumanBodyBones.RightHand}){
  var source=visual.ActiveAnimator.GetBoneTransform(bone);var bonePath=AnimationUtility.CalculateTransformPath(source,visual.ActiveAnimator.transform);
  var point=Camera.main.WorldToViewportPoint(jumpPose.bones[Array.IndexOf(jumpPose.paths,bonePath)].position);
  Assert(point.z>.08f&&point.x>0&&point.x<1&&point.y>0&&point.y<.8f,"Jump hand not safely framed: "+bone+" "+point);
  rows.Add(new{jumpHand=bone.ToString(),viewport=point.ToString()});
 }
 ScreenCapture.CaptureScreenshot(System.IO.Path.GetFullPath("../_codex_build/locomotion-review/jump-draft.png"));await Task.Delay(850);
 var wrist=visual.ActiveAnimator.GetBoneTransform(HumanBodyBones.RightHand);var before=player.transform.InverseTransformPoint(wrist.position);
 ui.Act(CombatIntent.Punch);await Task.Delay(150);Synced();var after=player.transform.InverseTransformPoint(wrist.position);
 Assert(after.z>before.z+.14f,"Punch does not extend naturally forward: "+before+" to "+after);Assert(Vector3.Distance(hand.localPosition,restMount)<.025f,"Punch moved the whole arm rig");
 var pose=poses[visual.CurrentVariant];var path=AnimationUtility.CalculateTransformPath(wrist,visual.ActiveAnimator.transform);var viewWrist=pose.bones[Array.IndexOf(pose.paths,path)];var viewport=Camera.main.WorldToViewportPoint(viewWrist.position);
 rows.Add(new{punchBefore=before.ToString(),punchAfter=after.ToString(),fistViewport=viewport.ToString()});
 ScreenCapture.CaptureScreenshot(System.IO.Path.GetFullPath("../_codex_build/locomotion-review/punch-draft.png"));await Task.Delay(450);
 Assert(visual.PunchWeight<.01f,"Punch never settled");
 var probe=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Lostshard/Characters/Skeletons/Skeleton Avatar.prefab"));probe.transform.position=new Vector3(1000,0,0);
 try{var v=probe.GetComponent<SkeletonCharacterVisual>();v.enabled=false;for(int index=0;index<3;index++){
  v.SetVariant(index);var a=v.ActiveAnimator;a.Rebind();a.SetFloat("Speed",0);a.SetFloat("Backward",0);a.SetFloat("GaitRate",1);a.SetBool("Grounded",true);a.SetLayerWeight(1,0);a.Play("Locomotion",0,0);a.Update(0);
  var hips=a.GetBoneTransform(HumanBodyBones.Hips).position;var head=a.GetBoneTransform(HumanBodyBones.Head).position;var lf=a.GetBoneTransform(HumanBodyBones.LeftFoot).position;var rf=a.GetBoneTransform(HumanBodyBones.RightFoot).position;
  var plumb=hips.z-(lf.z+rf.z)*.5f;Assert(Mathf.Abs(plumb)<.035f,"Idle hips remain behind feet: "+index+" "+plumb);Assert(Mathf.Abs(head.z-hips.z)<.06f,"Torso still tilted");
  float minimum=float.MaxValue;foreach(var skin in a.GetComponentsInChildren<SkinnedMeshRenderer>()){var mesh=new Mesh();skin.BakeMesh(mesh,true);foreach(var p in mesh.vertices)minimum=Mathf.Min(minimum,skin.transform.TransformPoint(p).y);Object.DestroyImmediate(mesh);}Assert(Mathf.Abs(minimum)<.03f,"Idle floating/sunk");
  rows.Add(new{variant=index,hipFootOffset=plumb,footMinimum=minimum,torsoOffset=head.z-hips.z});
 }}finally{Object.DestroyImmediate(probe);}
 Assert(GameObject.Find("Meshy pilot previews - visual only")==null,"Rejected preview objects remain");
 await Travel(new Vector3(21.9208f,.77f,32.3f));
 System.IO.File.WriteAllText("../_codex_build/locomotion-review/results.json",Newtonsoft.Json.JsonConvert.SerializeObject(rows,Newtonsoft.Json.Formatting.Indented));
 return new{result="PASS",rows};
}finally{InputSystem.QueueStateEvent(keyboard,new KeyboardState());InputSystem.RemoveDevice(keyboard);}
