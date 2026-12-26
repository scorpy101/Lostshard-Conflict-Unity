using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using Lostshard.UnityGame;
var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();var game=session.GetComponent<LostshardGameplay>();var motor=session.Player;var body=motor.GetComponent<CharacterController>();var rig=Camera.main.GetComponent<PlayerCameraRig>();var presentation=UnityEngine.Object.FindFirstObjectByType<WildlifePresentation>();var flags=BindingFlags.NonPublic|BindingFlags.Instance;
async Task Travel(Vector3 p){motor.enabled=false;while(Vector3.Distance(motor.transform.position,p)>1.3f){body.enabled=false;motor.transform.position=Vector3.MoveTowards(motor.transform.position,p,1.2f);body.enabled=true;await game.RefreshAsync();}body.enabled=false;motor.transform.position=p;body.enabled=true;await game.RefreshAsync();}
await game.ActAsync(CombatIntent.Operator,"/gamemode creative");
try
{
 bool attacked=false,dropped=false;int accepted=0;
 for(int i=0;i<8;i++)
 {
  await Travel(new Vector3(-16.4f,(float)WorldTerrain.Height(-16.4,-8)+.04f,-8));await Task.Delay(600);await game.RefreshAsync();var target=session.State.Wildlife.First(w=>w.Id==0);if(target.Health==0){dropped=true;break;}
  var p=target.Position-Vector3.forward*1.1f;p.y=(float)WorldTerrain.Height(p.x,p.z)+.04f;await Travel(p);var until=DateTime.UtcNow.AddMilliseconds(1200);
  while(DateTime.UtcNow<until){await Task.Delay(80);await game.RefreshAsync();var native=presentation.GetComponentsInChildren<AnimatedMobVisual>().FirstOrDefault(v=>v.name=="Goblin - 0");if(native!=null&&native.CurrentState=="Attack")attacked=true;}
  target=session.State.Wildlife.First(w=>w.Id==0);var d=target.Position+Vector3.up*.5984f-(motor.transform.position+Vector3.up*1.38f);motor.transform.rotation=Quaternion.Euler(0,Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg,0);typeof(PlayerCameraRig).GetField("pitch",flags).SetValue(rig,Mathf.Atan2(-d.y,new Vector2(d.x,d.z).magnitude)*Mathf.Rad2Deg);session.SetHeldItem(EquipmentLook.StoneSword);
  var hit=await game.ActAsync(CombatIntent.Sword,"StoneSword");if(hit.Wildlife.First(w=>w.Id==0).Health<target.Health)accepted++;await Task.Delay(100);
 }
 if(!dropped)throw new Exception("No authoritative defeat after "+accepted+" accepted hits");await Task.Delay(200);var actor=presentation.GetComponentsInChildren<AnimatedMobVisual>().First(v=>v.name=="Goblin - 0");if(actor.CurrentState!="Death"||actor.GetComponent<Collider>().enabled)throw new Exception("Death pose/collider not projected");
 var last=session.State.Wildlife.First(w=>w.Id==0);await Travel(last.Position-Vector3.forward*.5f);var loot=await game.ActAsync(CombatIntent.LootCreature);await Task.Delay(100);if(presentation.GetComponentsInChildren<AnimatedMobVisual>().Any(v=>v.name=="Goblin - 0"))throw new Exception("Looted mob not removed");if(!attacked)throw new Exception("No server-driven attack clip observed");
 var result=new{result="PASS",acceptedHits=accepted,serverDrivenAttack=attacked,deathAndDisabledCollider=true,loot=loot.Notice.ToString(),removed=true};System.IO.File.WriteAllText("../_codex_build/mob-integration13/combat-results.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));return result;
}
finally{await game.ActAsync(CombatIntent.Operator,"/tp order");await game.ActAsync(CombatIntent.Operator,"/gamemode survival");motor.enabled=true;}
