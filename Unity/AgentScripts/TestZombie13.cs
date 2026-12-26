using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using Lostshard.UnityGame;
var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();var game=session.GetComponent<LostshardGameplay>();var motor=session.Player;var body=motor.GetComponent<CharacterController>();var ui=UnityEngine.Object.FindFirstObjectByType<PlaytestInterface>();ui.Close();var presentation=UnityEngine.Object.FindFirstObjectByType<WildlifePresentation>();
async Task Travel(Vector3 p){motor.enabled=false;while(Vector3.Distance(motor.transform.position,p)>1.3f){body.enabled=false;motor.transform.position=Vector3.MoveTowards(motor.transform.position,p,1.2f);body.enabled=true;await game.RefreshAsync();}body.enabled=false;motor.transform.position=p;body.enabled=true;await game.RefreshAsync();}
await game.ActAsync(CombatIntent.Operator,"/gamemode creative");
try
{
 await Travel(new Vector3(64.5f,(float)WorldTerrain.Height(64.5,-35.3)+.04f,-35.3f));var hp=session.State.Health;await game.ActAsync(CombatIntent.Operator,"/gamemode survival");await Task.Delay(600);var far=await game.RefreshAsync();if(far.Health!=hp)throw new Exception("Unexpected ranged zombie damage");
 await game.ActAsync(CombatIntent.Operator,"/gamemode creative");var mob=session.State.Wildlife.First(w=>w.Id==2);var near=mob.Position-Vector3.forward*1.0f;near.y=(float)WorldTerrain.Height(near.x,near.z)+.04f;await Travel(near);await game.ActAsync(CombatIntent.Operator,"/gamemode survival");bool attacking=false,hurt=false;var until=DateTime.UtcNow.AddSeconds(7);
 while(DateTime.UtcNow<until)
 {
  await Task.Delay(80);var state=await game.RefreshAsync();var actor=presentation.GetComponentsInChildren<AnimatedMobVisual>().FirstOrDefault(v=>v.name=="Zombie - 2");if(actor!=null&&actor.CurrentState=="Attack")attacking=true;if(state.Health<hp){hurt=true;break;}
 }
 if(!attacking||!hurt)throw new Exception("Zombie melee/animation not observed: attack="+attacking+", damage="+hurt);
 var result=new{result="PASS",serverDrivenAttack=attacking,healthBefore=hp,healthAfter=session.State.Health,meleeDamage=true};System.IO.File.WriteAllText("../_codex_build/mob-integration13/zombie-results.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));return result;
}
finally{await game.ActAsync(CombatIntent.Operator,"/gamemode creative");await game.ActAsync(CombatIntent.Operator,"/tp order");await game.ActAsync(CombatIntent.Operator,"/gamemode survival");motor.enabled=true;}
