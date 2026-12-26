using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using Lostshard.UnityGame;
var game=UnityEngine.Object.FindFirstObjectByType<LostshardGameplay>();var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();var motor=session.Player;var rig=Camera.main.GetComponent<PlayerCameraRig>();var ui=UnityEngine.Object.FindFirstObjectByType<PlaytestInterface>();var controller=UnityEngine.Object.FindFirstObjectByType<BuildingPlanController>();ui.Close();
var flags=BindingFlags.NonPublic|BindingFlags.Instance;var mode=typeof(PlayerCameraRig).GetField("mode",flags);
var dir=System.IO.Path.GetFullPath("../_codex_build/world-feedback11");
async Task Capture(string name)
{
 ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir,name+".png"));await Task.Delay(100);
 var until=DateTime.UtcNow.AddSeconds(5);while(ShaderUtil.anythingCompiling&&DateTime.UtcNow<until)await Task.Delay(100);
 ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir,name+".png"));await Task.Delay(100);
}
await game.ActAsync(CombatIntent.Operator,"/gamemode creative");
try
{
 var menu=(GameObject)new SerializedObject(controller).FindProperty("menu").objectReferenceValue;menu.SetActive(true);rig.SetUiMode(true);await Capture("building-menu");controller.Stop();
 mode.SetValue(rig,1);rig.enabled=false;
 var bush=UnityEngine.Object.FindObjectsByType<ResourceNodeView>(FindObjectsSortMode.None).First(n=>n.DisplayName=="Berries"&&n.transform.Find("Resource visual").gameObject.activeSelf);
 var focus=bush.transform.position+Vector3.up*.43f;Camera.main.transform.position=focus+new Vector3(-1.5f,1,-2);Camera.main.transform.LookAt(focus);await Capture("berry-bush");
 var snapshot=await game.ReadPlotsAsync();var foundation=snapshot.Blocks.First(b=>b.X==123&&b.Y==2&&b.Z==-123);var center=new Vector3((foundation.X+2.5f)*.75f,(foundation.Y+3)*.75f,(foundation.Z+1.5f)*.75f);
 Camera.main.transform.position=center+new Vector3(-5,5,-6);Camera.main.transform.LookAt(center);await Capture("building-kit-verified");
 rig.enabled=true;mode.SetValue(rig,0);typeof(PlayerCameraRig).GetField("pitch",flags).SetValue(rig,0f);
 controller.Choose(BuildingPlan.Foundation);await Task.Delay(150);await Capture("plan-in-hand");controller.Stop();
 return "Captured saved B menu, foliage, constructed kit and native held plan after shader compilation";
}
finally{controller.Stop();rig.enabled=true;mode.SetValue(rig,0);await game.ActAsync(CombatIntent.Operator,"/gamemode survival");motor.enabled=true;}
