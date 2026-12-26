using System;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Lostshard.UnityGame;
var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();var game=UnityEngine.Object.FindFirstObjectByType<LostshardGameplay>();
var player=session.Player;var body=player.GetComponent<CharacterController>();var visual=player.GetComponentInChildren<SkeletonCharacterVisual>();var animator=visual.ActiveAnimator;
var ui=UnityEngine.Object.FindFirstObjectByType<PlaytestInterface>();ui.Close();
async Task Travel(Vector3 target){player.enabled=false;while(Vector3.Distance(player.transform.position,target)>1){body.enabled=false;player.transform.position=Vector3.MoveTowards(player.transform.position,target,1);body.enabled=true;await game.RefreshAsync();}body.enabled=false;player.transform.position=target;body.enabled=true;await game.RefreshAsync();player.enabled=true;}
void Assert(bool v,string why){if(!v)throw new Exception(why);}
await Travel(new Vector3(21.9208f,.77f,32));player.transform.rotation=Quaternion.identity;await Task.Delay(180);
var keyboard=InputSystem.AddDevice<Keyboard>("MovementSyncReview");var rows=new List<object>();
try
{
 InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W));await Task.Delay(160);
 var start=player.transform.position;var t=Time.time;var phase=animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
 while(Time.time-t<.65f)await Task.Delay(8);
 var speed=Vector3.Distance(start,player.transform.position)/(Time.time-t);var cycles=animator.GetCurrentAnimatorStateInfo(0).normalizedTime-phase;
 Assert(speed>3.7f&&speed<4.3f,"Unexpected physical walking speed");Assert(cycles>.75f,"Walk cycle still too slow for 4m/s");
 rows.Add(new{walkSpeed=speed,walkCycles=cycles});
 InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W,Key.LeftShift));await Task.Delay(220);Assert(animator.GetFloat("GaitRate")>1.05f,"Sprint gait did not scale to actual speed");
 InputSystem.QueueStateEvent(keyboard,new KeyboardState());await Task.Delay(400);
 InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Space));var jumpStart=Time.time;await Task.Delay(45);InputSystem.QueueStateEvent(keyboard,new KeyboardState());
 bool apex=false,descending=false,landed=false;float maximumY=player.transform.position.y;
 while(Time.time-jumpStart<1.2f)
 {
  var v=player.VerticalVelocity;var sample=animator.GetFloat("JumpPhase");maximumY=Mathf.Max(maximumY,player.transform.position.y);
  if(!body.isGrounded){var state=animator.GetCurrentAnimatorStateInfo(0);Assert(state.IsName("Jump")||Time.time-jumpStart<.09f,"Jump state late");if(Mathf.Abs(v)<1.2f){apex=true;Assert(Mathf.Abs(sample-.44f)<.05f,"Apex pose not synchronized");}if(v<-2){descending=true;Assert(sample>.48f,"Descent pose lagged behind descent");}}
  if(body.isGrounded&&Time.time-jumpStart>.2f){landed=true;await Task.Delay(110);Assert(animator.GetCurrentAnimatorStateInfo(0).IsName("Locomotion"),"Jump animation continued after landing");break;}
  await Task.Delay(8);
 }
 Assert(apex&&descending&&landed,"Physical jump stages not observed");Assert(maximumY>.72f+.8f,"Jump height regressed");rows.Add(new{jumpDuration=Time.time-jumpStart,maximumY,apex,descending,landed});
 await Travel(new Vector3(21.9208f,3.09f,23.033f));
 System.IO.File.WriteAllText("../_codex_build/movement-sync/movement-results.json",Newtonsoft.Json.JsonConvert.SerializeObject(rows,Newtonsoft.Json.Formatting.Indented));
 return new{result="PASS",checks="Actual input: 4m/s gait cadence, accelerated sprint and takeoff/apex/descent/landing synchronization. Animated arm synchronization is verified by TestAnimatedArms.",rows};
}
finally{InputSystem.QueueStateEvent(keyboard,new KeyboardState());InputSystem.RemoveDevice(keyboard);}
