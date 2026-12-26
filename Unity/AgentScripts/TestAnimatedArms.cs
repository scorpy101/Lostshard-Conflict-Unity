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
if(!EditorApplication.isPlaying)throw new Exception("This verification requires Play Mode.");
var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();var game=UnityEngine.Object.FindFirstObjectByType<LostshardGameplay>();
var player=session.Player;var body=player.GetComponent<CharacterController>();var visual=player.GetComponentInChildren<SkeletonCharacterVisual>();
var ui=UnityEngine.Object.FindFirstObjectByType<PlaytestInterface>();ui.Close();var rig=Camera.main.GetComponent<PlayerCameraRig>();rig.enabled=true;
typeof(PlayerCameraRig).GetField("mode",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(rig,0);
typeof(PlayerCameraRig).GetField("pitch",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(rig,0f);
var hands=UnityEngine.Object.FindFirstObjectByType<FirstPersonHands>();var poses=(FirstPersonHands.ArmPose[])typeof(FirstPersonHands).GetField("poses",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(hands);
void Assert(bool yes,string why){if(!yes)throw new Exception(why);}
async Task Travel(Vector3 target){player.enabled=false;while(Vector3.Distance(player.transform.position,target)>1){body.enabled=false;player.transform.position=Vector3.MoveTowards(player.transform.position,target,1);body.enabled=true;await game.RefreshAsync();}body.enabled=false;player.transform.position=target;body.enabled=true;await game.RefreshAsync();player.enabled=true;}
void Synced()
{
 var pose=poses[visual.CurrentVariant];Assert(pose.root.activeInHierarchy,"First-person arms hidden unexpectedly");
 for(int i=0;i<pose.bones.Length;i++)Assert(pose.source[i]!=null&&Quaternion.Angle(pose.bones[i].localRotation,pose.source[i].localRotation)<.15f,"View rig not following actual bone: "+pose.paths[i]);
 Assert(pose.root.GetComponentsInChildren<SkinnedMeshRenderer>().All(s=>s.sharedMesh.boneWeights.Length==s.sharedMesh.vertexCount),"Arms are not actually skinned");
 Assert(pose.root.GetComponentsInChildren<SkinnedMeshRenderer>().All(s=>s.localBounds.size.sqrMagnitude>0),"View renderer has invalid culling bounds");
}
var results=new List<object>();var keyboard=InputSystem.AddDevice<Keyboard>("AnimatedArmsReview");
try
{
 await Travel(new Vector3(21.9208f,.77f,32.3f));player.transform.rotation=Quaternion.identity;await Task.Delay(180);Synced();
 var sourceHand=visual.ActiveAnimator.GetBoneTransform(HumanBodyBones.RightHand);var path=AnimationUtility.CalculateTransformPath(sourceHand,visual.ActiveAnimator.transform);var index=Array.IndexOf(poses[0].paths,path);var viewHand=poses[0].bones[index];
 var idle=viewHand.localRotation;var start=viewHand.position;
 InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W));await Task.Delay(180);Synced();var first=viewHand.localRotation;await Task.Delay(130);Synced();
 Assert(Quaternion.Angle(idle,first)>1||Quaternion.Angle(first,viewHand.localRotation)>1,"Walking did not animate the actual hand bones");
 InputSystem.QueueStateEvent(keyboard,new KeyboardState());await Task.Delay(180);
 InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Space));await Task.Delay(170);InputSystem.QueueStateEvent(keyboard,new KeyboardState());Synced();
 Assert(visual.ActiveAnimator.GetCurrentAnimatorStateInfo(0).IsName("Jump"),"Jump state missing");
 var jump=viewHand.localRotation;Assert(Quaternion.Angle(jump,idle)>1,"Jump did not change hand pose");
 ScreenCapture.CaptureScreenshot(System.IO.Path.GetFullPath("../_codex_build/locomotion-review/jump-variant-regression.png"));await Task.Delay(850);
 // Movement direction controls visual facing while the player/camera yaw stays unchanged.
 foreach(var check in new[]{(keys:new[]{Key.W,Key.D},yaw:45f),(keys:new[]{Key.A},yaw:-90f),(keys:new[]{Key.S},yaw:0f),(keys:new[]{Key.S,Key.D},yaw:-45f),(keys:new[]{Key.W},yaw:0f)})
 {
  var before=visual.ActiveAnimator.transform.parent.localEulerAngles.y;InputSystem.QueueStateEvent(keyboard,new KeyboardState(check.keys));await Task.Delay(55);
  var early=visual.ActiveAnimator.transform.parent.localEulerAngles.y;await Task.Delay(420);var yaw=visual.ActiveAnimator.transform.parent.localEulerAngles.y;
  Assert(Mathf.Abs(Mathf.DeltaAngle(yaw,check.yaw))<7,"Facing failed for "+check.yaw+": "+yaw);
  Assert(Mathf.Abs(Mathf.DeltaAngle(player.transform.eulerAngles.y,0))<.1f,"Movement facing rotated the aim/camera root");
  if(Mathf.Abs(Mathf.DeltaAngle(before,check.yaw))>20)Assert(Mathf.Abs(Mathf.DeltaAngle(early,check.yaw))>1,"Visual turn snapped");
  results.Add(new{direction=check.yaw,early,settled=yaw});
 }
 InputSystem.QueueStateEvent(keyboard,new KeyboardState());await Task.Delay(220);var rest=player.transform.InverseTransformPoint(sourceHand.position);
 ui.Act(CombatIntent.Punch);await Task.Delay(155);Synced();var extended=player.transform.InverseTransformPoint(sourceHand.position);
 Assert(visual.ActiveAnimator.GetLayerWeight(1)>.8f,"Normal Punch action did not activate saved arm animation");
 Assert(extended.z>rest.z+.14f && Vector3.Distance(extended,rest)>.25f,"Punch did not extend forwards: "+rest+" to "+extended);
 var screen=Camera.main.WorldToViewportPoint(viewHand.position);Assert(screen.z>.05f&&screen.x>.05f&&screen.x<.95f&&screen.y>.05f&&screen.y<.95f,"Punch fist is outside the first-person view: "+screen);
 ScreenCapture.CaptureScreenshot(System.IO.Path.GetFullPath("../_codex_build/locomotion-review/punch-variant-regression.png"));await Task.Delay(320);Assert(visual.ActiveAnimator.GetLayerWeight(1)<.01f,"Punch layer did not release locomotion");
 results.Add(new{rest=rest.ToString(),extended=extended.ToString(),fistViewport=screen.ToString()});
 // Verify idle grounding and upright torso on every supplied variant, independently of the player's camera.
 var probe=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Lostshard/Characters/Skeletons/Skeleton Avatar.prefab"));probe.transform.position=new Vector3(1000,0,0);var v=probe.GetComponent<SkeletonCharacterVisual>();v.enabled=false;
 try
 {
  for(int variant=0;variant<3;variant++)
  {
   v.SetVariant(variant);var a=v.ActiveAnimator;a.Rebind();a.SetFloat("Speed",0);a.SetFloat("GaitRate",1);a.SetBool("Grounded",true);a.SetLayerWeight(1,0);a.Play("Locomotion",0,0);a.Update(0);
   float minimum=100;foreach(var skin in a.GetComponentsInChildren<SkinnedMeshRenderer>()){var mesh=new Mesh();skin.BakeMesh(mesh,true);foreach(var p in mesh.vertices)minimum=Mathf.Min(minimum,skin.transform.TransformPoint(p).y);UnityEngine.Object.DestroyImmediate(mesh);}
   var torso=a.GetBoneTransform(HumanBodyBones.Head).position-a.GetBoneTransform(HumanBodyBones.Hips).position;
   var left=a.GetBoneTransform(HumanBodyBones.LeftFoot).position;var right=a.GetBoneTransform(HumanBodyBones.RightFoot).position;
   Assert(Mathf.Abs(minimum)<.025f,"Idle foot contact failed for variant "+variant+": "+minimum);
   Assert(Mathf.Abs(left.y-right.y)<.035f,"Idle feet not level for "+variant);
   Assert(Mathf.Abs(torso.z)<.055f,"Idle torso leans for "+variant+": "+torso);
   results.Add(new{variant,minimum,feetDifference=left.y-right.y,torso=torso.ToString()});
  }
 }
 finally{UnityEngine.Object.DestroyImmediate(probe);}
 foreach(int count in new[]{5,10,0})
 {
  await game.ActAsync(CombatIntent.Operator,"/testmurders "+count);await Task.Delay(120);Synced();
  Assert(visual.CurrentVariant==(count<5?0:count<10?1:2),"Preview variant not selected for first-person arms");
 }
 await game.ActAsync(CombatIntent.Operator,"/testmurders clear");
 System.IO.File.WriteAllText("../_codex_build/locomotion-review/animated-arm-regression.json",Newtonsoft.Json.JsonConvert.SerializeObject(results,Newtonsoft.Json.Formatting.Indented));
 return new{result="PASS",checks="Skinned arms copy actual walk/jump/punch poses, forward visible fist through normal action, smooth diagonal/side/backward facing without camera changes, grounded upright idle on all three variants",results};
}
finally{InputSystem.QueueStateEvent(keyboard,new KeyboardState());InputSystem.RemoveDevice(keyboard);}
