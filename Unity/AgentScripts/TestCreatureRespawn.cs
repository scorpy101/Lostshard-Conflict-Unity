using System;
using System.Threading.Tasks;
using UnityEngine;
using Lostshard.UnityGame;
var game=UnityEngine.Object.FindFirstObjectByType<LostshardGameplay>();var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();var motor=session.Player;var body=motor.GetComponent<CharacterController>();var plan=UnityEngine.Object.FindFirstObjectByType<BuildingPlanController>();plan.Stop();
await game.ActAsync(CombatIntent.Operator,"/gamemode survival");var target=new Vector3(-16.4f,(float)WorldTerrain.Height(-16.4,-7.4)+.04f,-7.4f);motor.enabled=false;
try
{
 while(Vector3.Distance(motor.transform.position,target)>1.3f){body.enabled=false;motor.transform.position=Vector3.MoveTowards(motor.transform.position,target,1.2f);body.enabled=true;await game.RefreshAsync();}
 body.enabled=false;motor.transform.position=target;body.enabled=true;await game.RefreshAsync();
 var until=DateTime.UtcNow.AddSeconds(35);bool defeated=false;int damage=0;var previous=session.State.Health;
 while(DateTime.UtcNow<until)
 {
  await Task.Delay(150);await game.RefreshAsync();var state=session.State;
  var healed=state.Health>previous; if(state.Health<previous)damage+=previous-state.Health;previous=state.Health;
  if(state.Respawn!=RespawnSite.None||damage>0&&healed&&Vector3.Distance(motor.transform.position,new Vector3(21.9208f,3.05f,23.033f))<2.5f)defeated=true;
  if(defeated&&state.Health>0&&state.Respawn==RespawnSite.None)
  {
   if(Vector3.Distance(motor.transform.position,new Vector3(21.9208f,3.05f,23.033f))>2.5f)throw new Exception("Respawn not at designated Order spawn");
   var result=new{result="PASS",damage,defeated,restoredHealth=state.Health,position=motor.transform.position.ToString()};System.IO.File.WriteAllText("../_codex_build/world-feedback11/respawn-results.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));return result;
  }
 }
 throw new Exception("Creature defeat/respawn did not complete within 22 seconds");
}
finally{motor.enabled=true;}
