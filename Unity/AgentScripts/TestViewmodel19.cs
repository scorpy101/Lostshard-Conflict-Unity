using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using Lostshard.UnityGame;
var f=BindingFlags.Instance|BindingFlags.NonPublic;void Assert(bool b,string s){if(!b)throw new Exception(s);}
var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();var game=session.GetComponent<LostshardGameplay>();var v=session.Player.GetComponentInChildren<SkeletonCharacterVisual>();var hands=UnityEngine.Object.FindFirstObjectByType<FirstPersonHands>();var poses=(FirstPersonHands.ArmPose[])typeof(FirstPersonHands).GetField("poses",f).GetValue(hands);var update=typeof(FirstPersonHands).GetMethod("LateUpdate",f);session.Player.enabled=false;v.enabled=false;var rig=Camera.main.GetComponent<PlayerCameraRig>();rig.enabled=false;Camera.main.transform.rotation=Quaternion.identity;Cursor.lockState=CursorLockMode.Locked;
float spread=0;int checks=0;
try{
for(int variant=0;variant<3;variant++){
 v.SetVariant(variant);var a=v.ActiveAnimator;a.cullingMode=AnimatorCullingMode.AlwaysAnimate;
 foreach(var action in new[]{"Locomotion","Jump","Sword","Chop","Mine","Punch"}){
  session.SetHeldItem(action=="Sword"?EquipmentLook.StoneSword:action=="Chop"?EquipmentLook.StoneAxe:action=="Mine"?EquipmentLook.CopperPick:EquipmentLook.Empty);
  Vector3[] baseline=null;
  foreach(var yaw in new[]{0f,90f,-90f,180f})foreach(var backward in new[]{0f,1f}){
   typeof(SkeletonCharacterVisual).GetField("facingAngle",f).SetValue(v,yaw);a.transform.localRotation=Quaternion.Euler(0,yaw,0);a.SetFloat("Speed",4);a.SetFloat("GaitRate",1);a.SetFloat("Backward",backward);a.SetBool("Grounded",action!="Jump");a.SetFloat("JumpPhase",.44f);a.SetFloat("CrouchX",yaw/90);a.SetFloat("CrouchZ",backward>0?-1:1);
   typeof(SkeletonCharacterVisual).GetField("swingAt",f).SetValue(v,Time.time-10);
   if(action!="Locomotion"&&action!="Jump"){v.Swing();typeof(SkeletonCharacterVisual).GetField("swingAt",f).SetValue(v,Time.time-.2f);}
   a.Play(action=="Jump"?"Jump":"Locomotion",0,.35f);a.SetLayerWeight(1,action=="Locomotion"||action=="Jump"?0:1);if(action!="Locomotion"&&action!="Jump")a.Play(action,1,.4f);a.Update(.00001f);
   update.Invoke(hands,null);Assert(poses[variant].root.activeInHierarchy,"View hidden");var points=poses[variant].bones.Select(b=>Camera.main.transform.InverseTransformPoint(b.position)).ToArray();
   if(baseline==null)baseline=points;else for(int i=0;i<points.Length;i++)spread=Mathf.Max(spread,Vector3.Distance(points[i],baseline[i]));checks++;
  }
 }
}
Assert(spread<.003f,"Direction-dependent view pose: "+spread);
}finally{v.SetVariant(0);v.enabled=true;session.Player.enabled=true;rig.enabled=true;session.SetHeldItem(EquipmentLook.Empty);}
await game.ActAsync(CombatIntent.Operator,"/gamemode creative");await game.RefreshAsync();var chicken=session.State.Wildlife.Where(w=>w.Kind==3&&w.Health>0).OrderBy(w=>Vector3.Distance(w.Position,session.Player.transform.position)).First();var id=chicken.Id;
string N(float x)=>x.ToString("F3",System.Globalization.CultureInfo.InvariantCulture);
async Task Near(WildlifePose p,float distance){var t=p.Position-Vector3.forward*distance;t.y=(float)WorldTerrain.Height(t.x,t.z)+.03f;await game.ActAsync(CombatIntent.Operator,"/tp self "+N(t.x)+" "+N(t.y)+" "+N(t.z));await game.RefreshAsync();}
for(int hit=0;hit<4&&chicken.Health>0;hit++){
 await Near(chicken,1);var d=chicken.Position+Vector3.up*.3f-(session.Player.transform.position+Vector3.up*1.38f);session.Player.transform.rotation=Quaternion.Euler(0,Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg,0);typeof(PlayerCameraRig).GetField("pitch",f).SetValue(rig,Mathf.Atan2(-d.y,new Vector2(d.x,d.z).magnitude)*Mathf.Rad2Deg);await game.ActAsync(CombatIntent.Punch);chicken=session.State.Wildlife.First(w=>w.Id==id);await Task.Delay(560);
}
Assert(chicken.Health==0&&chicken.Mode==5,"Chicken not defeated");await Task.Delay(700);var presentation=UnityEngine.Object.FindFirstObjectByType<WildlifePresentation>();var actor=presentation.GetComponentsInChildren<AnimatedMobVisual>().First(x=>x.name=="Chicken - "+id);var pivot=(Transform)typeof(AnimatedMobVisual).GetField("deathPivot",f).GetValue(actor);Assert(Quaternion.Angle(pivot.localRotation,Quaternion.Euler(0,0,90))<1,"Chicken not lying sideways");Assert(!actor.GetComponent<Collider>().enabled,"Corpse still intercepts aim");
var min=float.MaxValue;foreach(var skin in actor.GetComponentsInChildren<SkinnedMeshRenderer>()){var mesh=new Mesh();skin.BakeMesh(mesh,true);foreach(var p in mesh.vertices)min=Mathf.Min(min,skin.transform.TransformPoint(p).y-actor.transform.position.y);UnityEngine.Object.DestroyImmediate(mesh);}Assert(Mathf.Abs(min)<.08f,"Chicken corpse floats/clips: "+min);
await Near(chicken,.5f);var loot=await game.ActAsync(CombatIntent.LootCreature);await Task.Delay(120);Assert(!presentation.GetComponentsInChildren<AnimatedMobVisual>().Any(x=>x.name=="Chicken - "+id),"Looted chicken remains");var result=new{result="PASS",checks,spread,chickenId=id,chickenSideFall=true,corpseGround=min,colliderDisabled=true,loot=loot.Notice.ToString(),corpseRemoved=true};System.IO.Directory.CreateDirectory("../_codex_build/viewmodel19");System.IO.File.WriteAllText("../_codex_build/viewmodel19/live-results.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));return result;
