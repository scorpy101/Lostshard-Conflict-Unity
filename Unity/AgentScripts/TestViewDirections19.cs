using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using Lostshard.UnityGame;
var f=BindingFlags.Instance|BindingFlags.NonPublic;void Assert(bool b,string s){if(!b)throw new Exception(s);}
var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();var game=session.GetComponent<LostshardGameplay>();var v=session.Player.GetComponentInChildren<SkeletonCharacterVisual>();var hands=UnityEngine.Object.FindFirstObjectByType<FirstPersonHands>(FindObjectsInactive.Include);var poses=(FirstPersonHands.ArmPose[])typeof(FirstPersonHands).GetField("poses",f).GetValue(hands);var update=typeof(FirstPersonHands).GetMethod("LateUpdate",f);session.Player.enabled=false;v.enabled=false;var rig=Camera.main.GetComponent<PlayerCameraRig>();typeof(PlayerCameraRig).GetField("mode",f).SetValue(rig,0);hands.gameObject.SetActive(true);rig.enabled=false;Camera.main.transform.rotation=Quaternion.identity;Cursor.lockState=CursorLockMode.Locked;
var connected=typeof(GameplaySession).GetField("<Connected>k__BackingField",f);var wasConnected=session.Connected;connected.SetValue(session,true);float spread=0;int checks=0;
try{
for(int variant=0;variant<3;variant++){
 v.SetVariant(variant);var a=v.ActiveAnimator;a.cullingMode=AnimatorCullingMode.AlwaysAnimate;
 foreach(var action in new[]{"Locomotion","Crouch","Jump","Sword","Chop","Mine","Punch"}){
  session.SetHeldItem(action=="Sword"?EquipmentLook.StoneSword:action=="Chop"?EquipmentLook.StoneAxe:action=="Mine"?EquipmentLook.CopperPick:EquipmentLook.Empty);
  foreach(float gait in new[]{0f,4f,6f}){Vector3[] baseline=null;
  foreach(var yaw in new[]{0f,90f,-90f,180f})foreach(var backward in new[]{0f,1f}){
   typeof(SkeletonCharacterVisual).GetField("facingAngle",f).SetValue(v,yaw);a.transform.localRotation=Quaternion.Euler(0,yaw,0);a.SetFloat("Speed",gait);a.SetBool("Crouched",action=="Crouch");a.SetFloat("GaitRate",1);a.SetFloat("Backward",backward);a.SetBool("Grounded",action!="Jump");a.SetFloat("JumpPhase",.44f);a.SetFloat("CrouchX",yaw/90);a.SetFloat("CrouchZ",backward>0?-1:1);
   typeof(SkeletonCharacterVisual).GetField("swingAt",f).SetValue(v,Time.time-10);
   if(action!="Locomotion"&&action!="Crouch"&&action!="Jump"){v.Swing();typeof(SkeletonCharacterVisual).GetField("swingAt",f).SetValue(v,Time.time-.2f);}
   a.Play(action=="Jump"?"Jump":action=="Crouch"?"Crouch":"Locomotion",0,.35f);a.SetLayerWeight(1,action=="Locomotion"||action=="Crouch"||action=="Jump"?0:1);if(action!="Locomotion"&&action!="Crouch"&&action!="Jump")a.Play(action,1,.4f);a.Update(.00001f);
   update.Invoke(hands,null);Assert(poses[variant].root.activeInHierarchy,"View hidden");var points=poses[variant].bones.Select(b=>Camera.main.transform.InverseTransformPoint(b.position)).ToArray();
   if(baseline==null)baseline=points;else for(int i=0;i<points.Length;i++)spread=Mathf.Max(spread,Vector3.Distance(points[i],baseline[i]));checks++;
  }
 }
}
}
Assert(spread<.003f,"Direction-dependent view pose: "+spread);
}finally{connected.SetValue(session,wasConnected);v.SetVariant(0);v.enabled=true;session.Player.enabled=true;rig.enabled=true;session.SetHeldItem(EquipmentLook.Empty);}
var result=new{result="PASS",checks,spread,speeds="idle/walk/sprint",crouch=true};System.IO.File.WriteAllText("../_codex_build/viewmodel19/directions-results.json",Newtonsoft.Json.JsonConvert.SerializeObject(result));return result;
