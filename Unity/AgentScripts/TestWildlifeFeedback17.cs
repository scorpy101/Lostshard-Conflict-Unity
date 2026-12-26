using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Lostshard.UnityGame;
var flags=BindingFlags.NonPublic|BindingFlags.Instance;void Assert(bool yes,string why){if(!yes)throw new Exception(why);}
var frame=Time.frameCount;await Task.Delay(150);Assert(Time.frameCount>frame,"Play Mode is not advancing");
var originals=new Dictionary<string,string>();foreach(var key in new[]{"lostshard.menu.host","lostshard.menu.port"})originals[key]=PlayerPrefs.HasKey(key)?PlayerPrefs.GetString(key):null;
var folder=Path.GetFullPath("../_codex_build/wildlife-feedback17");PlayerPrefs.SetString("lostshard.dev.identity.MobFeelReview17",File.ReadAllText(Path.Combine(folder,"review-id.txt")));
var login=UnityEngine.Object.FindFirstObjectByType<LocalLoginView>();var settings=new SerializedObject(login);settings.FindProperty("localProfileSlot").stringValue="MobFeelReview17";settings.ApplyModifiedPropertiesWithoutUndo();((InputField)settings.FindProperty("characterName").objectReferenceValue).text="MobFeelReview17";((InputField)settings.FindProperty("serverAddress").objectReferenceValue).text="127.0.0.1";((InputField)settings.FindProperty("serverPort").objectReferenceValue).text=File.ReadAllText(Path.Combine(folder,"server-port.txt"));
var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();if(!session.Connected)login.Connect();var until=DateTime.UtcNow.AddSeconds(12);while(login.Connecting&&DateTime.UtcNow<until)await Task.Delay(80);Assert(session.Connected,"Isolated connection failed: "+login.LastError);
var game=session.GetComponent<LostshardGameplay>();var motor=session.Player;var body=motor.GetComponent<CharacterController>();var camera=Camera.main;var rig=camera.GetComponent<PlayerCameraRig>();var feedback=session.GetComponent<PlayerDamageFeedback>();Assert(feedback!=null,"Saved player damage feedback missing");var tint=(Image)typeof(PlayerDamageFeedback).GetField("screenTint",flags).GetValue(feedback);var fov=camera.fieldOfView;
UnityEngine.Object.FindFirstObjectByType<PlaytestInterface>().Close();rig.SetUiMode(false);Cursor.lockState=CursorLockMode.Locked;motor.enabled=false;rig.enabled=false;camera.transform.rotation=Quaternion.identity;
var catalog=Resources.Load<MobCatalog>("Mob catalog");var cloneResults=new List<object>();GameObject clone=null;
try
{
 Assert(tint.raycastTarget==false&&tint.gameObject.activeInHierarchy,"Damage overlay blocks input or is inactive");
 for(byte kind=0;kind<5;kind++)
 {
  clone=UnityEngine.Object.Instantiate(catalog.Prefab(kind));var capsule=clone.GetComponent<CapsuleCollider>();Assert(capsule!=null&&capsule.isTrigger,"Mob needs a rounded aim trigger");clone.transform.position=camera.transform.position+Vector3.forward*2-Vector3.up*capsule.height*.5f;Physics.SyncTransforms();
  var center=clone.transform.TransformPoint(capsule.center);int rays=0;
  foreach(var target in new[]{center,center+Vector3.right*capsule.radius*.7f,clone.transform.position+Vector3.up*(capsule.height-.05f),clone.transform.position+Vector3.up*.05f}){Assert(capsule.Raycast(new Ray(camera.transform.position,(target-camera.transform.position).normalized),out _,3),"Capsule center/flank/top/bottom miss: "+kind);rays++;}
  var visual=clone.GetComponent<AnimatedMobVisual>();visual.Present(0,100,0);visual.Present(0,93,0);await Task.Delay(45);var renderer=clone.GetComponentInChildren<SkinnedMeshRenderer>();var block=new MaterialPropertyBlock();renderer.GetPropertyBlock(block);var red=block.GetColor("_BaseColor");Assert(red.r>red.g*3&&red.r>red.b*3,"Nonlethal flash is not red: "+kind+" "+red);Assert(visual.CurrentState=="Hurt","Hurt state absent");
  visual.Present(5,0,0);await Task.Delay(40);renderer.GetPropertyBlock(block);var deathRed=block.GetColor("_BaseColor");Assert(deathRed.r>deathRed.g*3&&visual.CurrentState=="Death","Killing hit lacks red/death feedback");await Task.Delay(300);renderer.GetPropertyBlock(block);var restored=block.GetColor("_BaseColor");var original=renderer.sharedMaterial.GetColor("_BaseColor");Assert(Mathf.Abs(restored.r-original.r)<.01f&&Mathf.Abs(restored.g-original.g)<.01f,"Mob tint did not restore");
  cloneResults.Add(new{kind,rays,radius=capsule.radius,height=capsule.height,red=red.ToString(),killingHitRed=true,restored=true});UnityEngine.Object.DestroyImmediate(clone);clone=null;
 }
 Assert(tint.color.a<.001f,"Dealing damage falsely flashes the player's screen");
 await game.ActAsync(CombatIntent.Operator,"/gamemode creative");await game.RefreshAsync();var visibleAtSpawn=session.State.Wildlife.Length;Assert(visibleAtSpawn>10,"Population still sparse at the starter area: "+visibleAtSpawn);
 var goblin=session.State.Wildlife.Where(w=>w.Kind==0&&w.Health>0&&w.Id>=184).OrderBy(w=>Vector3.Distance(w.Position,motor.transform.position)).FirstOrDefault();Assert(goblin.Health>0,"Added daytime goblin missing from starter view");
 var beside=goblin.Position-Vector3.forward*1.45f;beside.y=(float)WorldTerrain.Height(beside.x,beside.z)+.03f;
 string Num(float v)=>v.ToString("F3",System.Globalization.CultureInfo.InvariantCulture);
 await game.ActAsync(CombatIntent.Operator,"/tp self "+Num(beside.x)+" "+Num(beside.y)+" "+Num(beside.z));await game.RefreshAsync();rig.enabled=true;rig.SetUiMode(false);Cursor.lockState=CursorLockMode.Locked;
 goblin=session.State.Wildlife.First(w=>w.Id==goblin.Id);var aim=goblin.Position+Vector3.up*.7f-(motor.transform.position+Vector3.up*1.38f);motor.transform.rotation=Quaternion.Euler(0,Mathf.Atan2(aim.x,aim.z)*Mathf.Rad2Deg,0);typeof(PlayerCameraRig).GetField("pitch",flags).SetValue(rig,Mathf.Atan2(-aim.y,new Vector2(aim.x,aim.z).magnitude)*Mathf.Rad2Deg);session.SetHeldItem(EquipmentLook.Empty);motor.GetComponentInChildren<SkeletonCharacterVisual>().Swing();
 var hit=await game.ActAsync(CombatIntent.Punch);var struck=hit.Wildlife.First(w=>w.Id==goblin.Id);Assert(struck.Health<goblin.Health,"Actual goblin punch missed");var recoil=Vector3.Distance(struck.Position,goblin.Position);Assert(recoil>.15f,"Goblin did not recoil on authoritative hit");await Task.Delay(45);var presentation=UnityEngine.Object.FindFirstObjectByType<WildlifePresentation>();var actor=presentation.GetComponentsInChildren<AnimatedMobVisual>().First(v=>v.name=="Goblin - "+goblin.Id);var liveBlock=new MaterialPropertyBlock();actor.GetComponentInChildren<SkinnedMeshRenderer>().GetPropertyBlock(liveBlock);var liveRed=liveBlock.GetColor("_BaseColor");Assert(liveRed.r>liveRed.g*3,"Actual wire hit did not flash red");
 // Let a real creature attack exercise the owner event, server landing, UI and motor together.
 await game.ActAsync(CombatIntent.Operator,"/gamemode survival");var health=session.State.Health;var start=motor.transform.position;motor.enabled=true;Cursor.lockState=CursorLockMode.Locked;var deadline=DateTime.UtcNow.AddSeconds(9);
 while(session.State.Health>=health&&DateTime.UtcNow<deadline)await Task.Delay(20);
 Assert(session.State.Health<health,"No actual creature hit observed");var pushed=session.State.DamageKnockback;var landing=session.State.Relocation;await Task.Delay(35);float alpha=tint.color.a;float kick=Quaternion.Angle(Quaternion.identity,(Quaternion)typeof(PlayerCameraRig).GetMethod("DamageRotation",flags).Invoke(rig,null));Assert(alpha>.02f&&alpha<=.171f,"Screen damage tint absent/excessive: "+alpha);Assert(kick>.02f&&kick<1.0f,"Camera impact kick absent/excessive: "+kick);Assert(pushed&&landing.HasValue,"Owner did not decode damage knockback");await Task.Delay(210);float displaced=Vector3.Distance(start,motor.transform.position);Assert(displaced>.15f,"Player controller did not move after hit");Assert(Mathf.Abs(camera.fieldOfView-fov)<.001f,"Hit effect changed FOV");await game.ActAsync(CombatIntent.Operator,"/gamemode creative");await Task.Delay(350);Assert(tint.color.a<.001f,"Screen tint stuck after impact");
 var result=new{result="PASS",visibleAtSpawn,allFiveCapsules=true,cloneResults,liveGoblin=new{id=goblin.Id,before=goblin.Health,after=struck.Health,recoil,red=liveRed.ToString()},ownDamage=new{before=health,after=session.State.Health,alpha,kick,displaced,pushed,impact=session.State.ImpactSequence,tintFaded=true,fovPreserved=true},isolatedWorld=true};File.WriteAllText(Path.Combine(folder,"live-results.json"),Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));return result;
}
finally
{
 if(clone!=null)UnityEngine.Object.DestroyImmediate(clone);motor.enabled=true;rig.enabled=true;
 foreach(var entry in originals){if(entry.Value==null)PlayerPrefs.DeleteKey(entry.Key);else PlayerPrefs.SetString(entry.Key,entry.Value);}PlayerPrefs.Save();
}
