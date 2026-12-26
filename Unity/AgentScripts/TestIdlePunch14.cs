using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Lostshard.UnityGame;
var frame=Time.frameCount;await Task.Delay(150);if(frame==Time.frameCount)throw new Exception("Game frames stalled");
var login=UnityEngine.Object.FindFirstObjectByType<LocalLoginView>();var so=new SerializedObject(login);so.FindProperty("localProfileSlot").stringValue="IdlePunchReview14";so.ApplyModifiedPropertiesWithoutUndo();((InputField)so.FindProperty("characterName").objectReferenceValue).text="IdlePunchReview14";((InputField)so.FindProperty("serverAddress").objectReferenceValue).text="127.0.0.1";((InputField)so.FindProperty("serverPort").objectReferenceValue).text="26490";if(!UnityEngine.Object.FindFirstObjectByType<GameplaySession>().Connected)login.Connect();
var until=DateTime.UtcNow.AddSeconds(12);while(login.Connecting&&DateTime.UtcNow<until)await Task.Delay(80);
var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();if(!session.Connected)throw new Exception("Review login failed: "+login.LastError);
UnityEngine.Object.FindFirstObjectByType<PlaytestInterface>().Close();var camera=Camera.main;var rig=camera.GetComponent<PlayerCameraRig>();rig.enabled=true;rig.SetUiMode(false);Cursor.lockState=CursorLockMode.Locked;
var visual=session.Player.GetComponentInChildren<SkeletonCharacterVisual>();var hands=UnityEngine.Object.FindFirstObjectByType<FirstPersonHands>();session.SetHeldItem(EquipmentLook.Empty);
var keyboard=InputSystem.AddDevice<Keyboard>("IdlePunchReview14");var results=new System.Collections.Generic.List<object>();var flags=BindingFlags.NonPublic|BindingFlags.Instance;
void Assert(bool yes,string why){if(!yes)throw new Exception(why);}
string[] ActiveClips()=>visual.ActiveAnimator.GetCurrentAnimatorClipInfo(0).Where(c=>c.weight>.01f).Select(c=>c.clip.name).ToArray();
try
{
 session.Player.enabled=true;await Task.Delay(300);var a=visual.ActiveAnimator;a.cullingMode=AnimatorCullingMode.AlwaysAnimate;
 var start=a.GetBoneTransform(HumanBodyBones.RightHand).position;await Task.Delay(350);Assert(ActiveClips().Any(c=>c.Contains("Standing Idle 9")),"Standing did not select supplied idle: "+string.Join(",",ActiveClips()));
 var idleMotion=Vector3.Distance(start,a.GetBoneTransform(HumanBodyBones.RightHand).position);Assert(idleMotion>.001f,"Idle pose did not advance");
 InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W));await Task.Delay(500);Assert(ActiveClips().Any(c=>c.Contains("Walking")),"W did not blend into walk: "+string.Join(",",ActiveClips()));
 InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W,Key.LeftShift));await Task.Delay(500);Assert(ActiveClips().Any(c=>c.Contains("Running")||c.Contains("Run_02")),"Sprint clip missing");
 InputSystem.QueueStateEvent(keyboard,new KeyboardState());await Task.Delay(450);Assert(ActiveClips().Length==1&&ActiveClips()[0].Contains("Standing Idle 9"),"Release did not return to idle");
 InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Space));await Task.Delay(180);Assert(a.GetCurrentAnimatorStateInfo(0).IsName("Jump"),"Space did not select jump");InputSystem.QueueStateEvent(keyboard,new KeyboardState());await Task.Delay(1300);Assert(ActiveClips().Any(c=>c.Contains("Standing Idle 9")),"Landing did not return to idle");
 results.Add(new{check="live keyboard idle/walk/sprint/release/jump/landing",idleMotion,frames=Time.frameCount-frame});
 session.Player.enabled=false;visual.enabled=false;rig.enabled=false;
 foreach(int variant in new[]{0,1,2})
 {
  visual.SetVariant(variant);a=visual.ActiveAnimator;a.cullingMode=AnimatorCullingMode.AlwaysAnimate;a.speed=1;
  foreach(float speed in new[]{0f,4f,6f})foreach(float pitch in new[]{-65f,0f,65f})foreach(float yaw in new[]{0f,90f})foreach(float phase in new[]{.02f,.1f,.2f,.3f,.4f,.5f,.6f,.7f,.8f,.9f,.98f})
  {
   session.Player.transform.rotation=Quaternion.Euler(0,yaw,0);camera.transform.rotation=Quaternion.Euler(pitch,yaw,0);Cursor.lockState=CursorLockMode.Locked;
   typeof(SkeletonCharacterVisual).GetField("swingAt",flags).SetValue(visual,Time.time-10);visual.Swing();typeof(SkeletonCharacterVisual).GetField("swingAt",flags).SetValue(visual,Time.time-.48f*phase);
   a.SetBool("Grounded",true);a.SetFloat("Speed",speed);a.SetFloat("GaitRate",1);a.SetFloat("Backward",0);a.Play("Locomotion",0,.5f);a.Play("Punch",1,phase);a.SetLayerWeight(1,visual.PunchWeight);int layer=a.GetLayerIndex("Punch posture");a.Play("Running upper body",layer,phase);a.SetLayerWeight(layer,visual.PunchWeight);a.Update(.00001f);
   typeof(FirstPersonHands).GetMethod("LateUpdate",flags).Invoke(hands,null);
   var poses=(FirstPersonHands.ArmPose[])typeof(FirstPersonHands).GetField("poses",flags).GetValue(hands);Assert(poses[variant].root.activeInHierarchy,"View arms not active during punch sample");Assert(poses[variant].rightForearm!=null&&poses[variant].rightThumb!=null,"View jab bones not bound");var point=poses[variant].rightKnuckle??poses[variant].rightHand;var viewport=camera.WorldToViewportPoint(point.position);
   var jabForward=(poses[variant].rightKnuckle.position-poses[variant].rightHand.position).normalized;Assert(Vector3.Dot(jabForward,camera.transform.forward)>.999f,"Fist axis error: "+Vector3.Dot(jabForward,camera.transform.forward)+" variant "+variant+" speed "+speed+" pitch "+pitch+" yaw "+yaw+" phase "+phase+" knuckle "+camera.transform.InverseTransformDirection(jabForward));
   var expectedDepth=Mathf.Lerp(.38f,.78f,((AnimationCurve)typeof(FirstPersonHands).GetField("jabExtension",flags).GetValue(hands)).Evaluate(phase));Assert(Mathf.Abs(viewport.z-expectedDepth)<.001f,"Jab does not follow straight forward/retract travel");
   Assert(viewport.z>0,"Fist behind camera: "+variant+" "+pitch+" "+phase);
   Assert(Mathf.Abs(viewport.x-.5f)<.001f&&Mathf.Abs(viewport.y-.5f)<.001f,"Fist misses camera aim: "+viewport+" variant "+variant+" pitch "+pitch+" phase "+phase);
   results.Add(new{variant,speed,pitch,yaw,phase,x=viewport.x,y=viewport.y,z=viewport.z});
  }
 }
 int jumpSamples=0;
 foreach(int variant in new[]{0,1,2})
 {
  visual.SetVariant(variant);var aJump=visual.ActiveAnimator;aJump.cullingMode=AnimatorCullingMode.AlwaysAnimate;aJump.speed=1;
  foreach(float pitch in new[]{-65f,0f,65f})foreach(float phase in new[]{.27f,.44f,.63f})
  {
   camera.transform.rotation=Quaternion.Euler(pitch,35,0);Cursor.lockState=CursorLockMode.Locked;
   typeof(SkeletonCharacterVisual).GetField("swingAt",flags).SetValue(visual,Time.time-10);
   aJump.SetBool("Grounded",false);aJump.SetFloat("JumpPhase",phase);aJump.Play("Jump",0,phase);aJump.Update(.00001f);
   typeof(SkeletonCharacterVisual).GetField("airborne",flags).SetValue(visual,false);typeof(FirstPersonHands).GetField("jumpCenterWeight",flags).SetValue(hands,0f);typeof(FirstPersonHands).GetMethod("LateUpdate",flags).Invoke(hands,null);
   var pJump=((FirstPersonHands.ArmPose[])typeof(FirstPersonHands).GetField("poses",flags).GetValue(hands))[variant];
   var before=camera.transform.InverseTransformPoint((pJump.leftHand.position+pJump.rightHand.position)*.5f);
   typeof(SkeletonCharacterVisual).GetField("airborne",flags).SetValue(visual,true);typeof(FirstPersonHands).GetField("jumpCenterWeight",flags).SetValue(hands,1f);typeof(FirstPersonHands).GetMethod("LateUpdate",flags).Invoke(hands,null);
   var after=camera.transform.InverseTransformPoint((pJump.leftHand.position+pJump.rightHand.position)*.5f);
   Assert(Mathf.Abs(after.x)<.001f,"Jump arms off center: "+after);Assert(Mathf.Abs(after.y-before.y)<.001f&&Mathf.Abs(after.z-before.z)<.001f,"Jump framing changed height/depth");jumpSamples++;
  }
 }
 typeof(SkeletonCharacterVisual).GetField("airborne",flags).SetValue(visual,false);
 session.SetHeldItem(EquipmentLook.WoodenSword);typeof(SkeletonCharacterVisual).GetField("swingAt",flags).SetValue(visual,Time.time-10);visual.Swing();Assert(visual.CurrentAction=="Sword","Sword no longer chooses its own action");
 var result=new{result="PASS",keyboardTransitions=true,punchSamples=594,jumpSamples,variants=3,pitches="-65/0/65",speeds="standing/walk/sprint",yaw="0/90",swordActionPreserved=true,results};
 System.IO.File.WriteAllText("../_codex_build/idle-punch14/live-results.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));
 return new{result="PASS",keyboardTransitions=true,punchSamples=594,jumpSamples,variants=3,swordActionPreserved=true};
}
finally
{
 InputSystem.QueueStateEvent(keyboard,new KeyboardState());InputSystem.RemoveDevice(keyboard);session.SetHeldItem(EquipmentLook.Empty);visual.SetVariant(0);visual.enabled=true;session.Player.enabled=true;rig.enabled=true;
}
