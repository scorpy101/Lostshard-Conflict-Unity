using System;
using System.Reflection;
using System.Threading.Tasks;
using System.Linq;
using UnityEngine;
using Lostshard.UnityGame;
var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();var game=UnityEngine.Object.FindFirstObjectByType<LostshardGameplay>();
var ui=UnityEngine.Object.FindFirstObjectByType<PlaytestInterface>();ui.Close();
var motor=session.Player;var body=motor.GetComponent<CharacterController>();var visual=motor.GetComponentInChildren<SkeletonCharacterVisual>();
var rig=Camera.main.GetComponent<PlayerCameraRig>();var flags=BindingFlags.Instance|BindingFlags.NonPublic;
var mode=typeof(PlayerCameraRig).GetField("mode",flags);var pitch=typeof(PlayerCameraRig).GetField("pitch",flags);
var directory=System.IO.Path.GetFullPath("../_codex_build/animation-mining-pilot");System.IO.Directory.CreateDirectory(directory);
async Task Capture(string name){ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(directory,name+".png"));await Task.Delay(85);}
motor.enabled=false;rig.enabled=true;motor.transform.rotation=Quaternion.identity;
var node=UnityEngine.Object.FindObjectsByType<ResourceNodeView>(FindObjectsSortMode.None).First(n=>n.name=="Stone node 4");
var nodeVisual=node.transform.Find("Resource visual").gameObject;var original=nodeVisual.activeSelf;
var approach=new Vector3(52,(float)WorldTerrain.Height(52,-9)+.04f,-9);
while(Vector3.Distance(motor.transform.position,approach)>1){body.enabled=false;motor.transform.position=Vector3.MoveTowards(motor.transform.position,approach,1);body.enabled=true;await game.RefreshAsync();}
body.enabled=false;motor.transform.position=approach;body.enabled=true;await game.RefreshAsync();
try
{
 // Temporary visual preview only: server depletion/rewards remain unchanged.
 node.enabled=false;nodeVisual.SetActive(true);
 mode.SetValue(rig,0);
 var target=node.transform.position+Vector3.up*.15f;
 pitch.SetValue(rig,Mathf.Atan2(motor.transform.position.y+1.38f-target.y,2f)*Mathf.Rad2Deg);
 session.SetHeldItem(EquipmentLook.WoodenPick);await Task.Delay(250);
 await Capture("stone-outcrop-preview");
 visual.Swing();await Task.Delay(520);await Capture("mining-first-person");await Task.Delay(650);
}
finally{nodeVisual.SetActive(original);node.enabled=true;}
// Open view for a front F5 camera, without changing a saved transform or profile law.
var location=new Vector3(21.9208f,.77f,32.3f);
while(Vector3.Distance(motor.transform.position,location)>1){body.enabled=false;motor.transform.position=Vector3.MoveTowards(motor.transform.position,location,1);body.enabled=true;await game.RefreshAsync();}
body.enabled=false;motor.transform.position=location;body.enabled=true;await game.RefreshAsync();pitch.SetValue(rig,0f);
foreach(var entry in new[]{(item:EquipmentLook.Empty,name:"punch"),(item:EquipmentLook.StoneSword,name:"sword"),(item:EquipmentLook.StoneAxe,name:"axe")})
{
 session.SetHeldItem(entry.item);mode.SetValue(rig,0);await Task.Delay(100);visual.Swing();await Task.Delay(300);await Capture(entry.name+"-first-person");await Task.Delay(650);
 mode.SetValue(rig,2);await Task.Delay(100);visual.Swing();await Task.Delay(300);await Capture(entry.name+"-f5");await Task.Delay(650);
}
mode.SetValue(rig,0);ui.Select(0);motor.enabled=true;
return "Captured rock visual preview plus mining/punch/sword/axe FP and F5";
