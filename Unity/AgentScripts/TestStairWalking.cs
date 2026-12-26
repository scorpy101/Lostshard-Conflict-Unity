using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Lostshard.UnityGame;
var game=UnityEngine.Object.FindFirstObjectByType<LostshardGameplay>();var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();var motor=session.Player;var body=motor.GetComponent<CharacterController>();var ui=UnityEngine.Object.FindFirstObjectByType<PlaytestInterface>();ui.Close();
var snapshot=await game.ReadPlotsAsync();var stair=snapshot.Blocks.Where(b=>b.Material==24).OrderBy(b=>b.Y).First();float x=(stair.X+.5f)*.75f,z=(stair.Z+.15f)*.75f,y=(stair.Y+1f/3)*.75f;
await game.ActAsync(CombatIntent.Operator,"/gamemode creative");
var teleport=await game.ActAsync(CombatIntent.Operator,$"/tp UIReview {x.ToString(System.Globalization.CultureInfo.InvariantCulture)} {(y+.03f).ToString(System.Globalization.CultureInfo.InvariantCulture)} {z.ToString(System.Globalization.CultureInfo.InvariantCulture)}");if(!teleport.OperatorReply.Contains("teleported"))throw new Exception("Stair setup teleport rejected: "+teleport.OperatorReply);await Task.Delay(200);
motor.enabled=true;motor.transform.rotation=Quaternion.identity;var rig=Camera.main.GetComponent<PlayerCameraRig>();typeof(PlayerCameraRig).GetField("pitch",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(rig,0f);
var keyboard=InputSystem.AddDevice<Keyboard>("StairWalkReview");var start=motor.transform.position;float highest=start.y;
try
{
 InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W));
 for(int i=0;i<16;i++){await Task.Delay(50);highest=Mathf.Max(highest,motor.transform.position.y);}
 InputSystem.QueueStateEvent(keyboard,new KeyboardState());
 if(highest-start.y<2.35f)throw new Exception("Could not walk up stairs: rise "+(highest-start.y)+", stepOffset "+body.stepOffset);
 var result=new{result="PASS",start=start.ToString(),highest,rise=highest-start.y,stepOffset=body.stepOffset};System.IO.File.WriteAllText("../_codex_build/world-feedback11/stair-walk-results.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));return result;
}
finally
{
 InputSystem.QueueStateEvent(keyboard,new KeyboardState());InputSystem.RemoveDevice(keyboard);
 await game.ActAsync(CombatIntent.Operator,"/tp UIReview 21.9208 0.77 32.3");await Task.Delay(100);await game.ActAsync(CombatIntent.Operator,"/gamemode survival");motor.enabled=true;
}
