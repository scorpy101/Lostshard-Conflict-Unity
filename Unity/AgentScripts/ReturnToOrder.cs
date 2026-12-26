using System.Threading.Tasks;
using System.Reflection;
using UnityEngine;
using Lostshard.UnityGame;
var player=UnityEngine.Object.FindFirstObjectByType<PlayerMotor>();var body=player.GetComponent<CharacterController>();
var game=UnityEngine.Object.FindFirstObjectByType<LostshardGameplay>();var target=new Vector3(21.9208f,3.05f,23.033f);
while(Vector3.Distance(player.transform.position,target)>1)
{body.enabled=false;player.transform.position=Vector3.MoveTowards(player.transform.position,target,1);body.enabled=true;await game.RefreshAsync();}
body.enabled=false;player.transform.position=target;body.enabled=true;player.transform.rotation=Quaternion.identity;
await game.RefreshAsync();player.enabled=true;
var rig=Camera.main.GetComponent<PlayerCameraRig>();rig.enabled=true;
typeof(PlayerCameraRig).GetField("pitch",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(rig,0f);
foreach(var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))canvas.enabled=true;
UnityEngine.Object.FindFirstObjectByType<PlaytestInterface>().Open(1);
return "Returned review character to the welcome house with crafting open.";
