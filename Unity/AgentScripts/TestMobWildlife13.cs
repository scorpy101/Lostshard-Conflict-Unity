using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using Lostshard.UnityGame;
var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();var game=UnityEngine.Object.FindFirstObjectByType<LostshardGameplay>();var ui=UnityEngine.Object.FindFirstObjectByType<PlaytestInterface>();ui.Close();var motor=session.Player;var body=motor.GetComponent<CharacterController>();var rig=Camera.main.GetComponent<PlayerCameraRig>();var flags=BindingFlags.NonPublic|BindingFlags.Instance;
async Task Travel(Vector3 point){motor.enabled=false;while(Vector3.Distance(motor.transform.position,point)>1.3f){body.enabled=false;motor.transform.position=Vector3.MoveTowards(motor.transform.position,point,1.2f);body.enabled=true;await game.RefreshAsync();}body.enabled=false;motor.transform.position=point;body.enabled=true;await game.RefreshAsync();await Task.Delay(80);}
void Assert(bool ok,string why){if(!ok)throw new Exception(why);}
await game.ActAsync(CombatIntent.Operator,"/gamemode creative");
try
{
 var boundary=game.GetComponent<PlotBoundaryNotifications>();
 await Travel(new Vector3(-16.4f,(float)WorldTerrain.Height(-16.4,-11.3)+.04f,-11.3f));
 await Travel(new Vector3(21.92f,.77f,32.3f));await Task.Delay(100);Assert(boundary.CurrentArea=="Order","Order entry not tracked");
 var notice=(UnityEngine.UI.Text)typeof(PlaytestInterface).GetField("notice",flags).GetValue(ui);
 Assert(notice.text.Contains("You have entered Order"),"Named Order entry message missing: "+notice.text);
 await Travel(new Vector3(-16.4f,(float)WorldTerrain.Height(-16.4,-11.3)+.04f,-11.3f));
 Assert(boundary.CurrentArea=="","Wilderness exit not tracked");Assert(notice.text.Contains("You have left Order"),"Named Order exit missing");
 var first=session.State.Wildlife.First(w=>w.Id==0);float before=Vector3.Distance(first.Position,motor.transform.position);
 await Task.Delay(1500);await game.RefreshAsync();var chased=session.State.Wildlife.First(w=>w.Id==0);float after=Vector3.Distance(chased.Position,motor.transform.position);
 Assert(Vector3.Distance(first.Position,chased.Position)>.2f,"Briarback remains frozen");Assert(after<before-.15f,"Briarback did not close distance");
 await Travel(chased.Position-Vector3.forward*1.25f);session.SetHeldItem(EquipmentLook.StoneSword);
 var target=session.State.Wildlife.First(w=>w.Id==0);var delta=target.Position+Vector3.up*.60f-(motor.transform.position+Vector3.up*1.38f);motor.transform.rotation=Quaternion.Euler(0,Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg,0);typeof(PlayerCameraRig).GetField("pitch",flags).SetValue(rig,Mathf.Atan2(-delta.y,new Vector2(delta.x,delta.z).magnitude)*Mathf.Rad2Deg);await Task.Delay(80);
 var hit=await game.ActAsync(CombatIntent.Sword,"StoneSword");var struck=hit.Wildlife.First(w=>w.Id==0);
 Assert(struck.Health<target.Health,"Sword hit did not damage target: "+hit.Notice);var recoil=Vector3.Distance(struck.Position,target.Position);Assert(recoil>.07f,"No authoritative immediate recoil");
 var text=(string)typeof(PlaytestInterface).GetMethod("NoticeText",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{CombatNotice.CreatureHit});Assert(text=="","Creature-hit notice not removed");
 await Task.Delay(70);var presentation=UnityEngine.Object.FindFirstObjectByType<WildlifePresentation>();var hits=(System.Collections.Generic.Dictionary<byte,float>)typeof(WildlifePresentation).GetField("hitUntil",flags).GetValue(presentation);Assert(hits.TryGetValue(0,out var until)&&until>Time.time,"No creature hit reaction");
 var native=presentation.GetComponentsInChildren<AnimatedMobVisual>().First(v=>v.name=="Goblin - 0");Assert(native.CurrentState=="Hurt","Native hit animation not selected");
 var result=new{result="PASS",chaseDistanceBefore=before,chaseDistanceAfter=after,healthBefore=target.Health,healthAfter=struck.Health,recoil,plotMessages=true};System.IO.File.WriteAllText("../_codex_build/mob-integration13/wildlife-results.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));return result;
}
finally{await game.ActAsync(CombatIntent.Operator,"/tp order");await game.ActAsync(CombatIntent.Operator,"/gamemode survival");motor.enabled=true;}

