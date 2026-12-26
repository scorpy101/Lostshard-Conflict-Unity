using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Lostshard.UnityGame;
var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();var game=UnityEngine.Object.FindFirstObjectByType<LostshardGameplay>();
var player=session.Player;var body=player.GetComponent<CharacterController>();var ui=UnityEngine.Object.FindFirstObjectByType<PlaytestInterface>();ui.Close();
var visual=player.GetComponentInChildren<SkeletonCharacterVisual>();var rig=Camera.main.GetComponent<PlayerCameraRig>();rig.enabled=true;
void Assert(bool value,string message){if(!value)throw new Exception(message);}
async Task Until(Func<bool> condition,string error){var end=DateTime.UtcNow.AddSeconds(7);while(!condition()){if(DateTime.UtcNow>end)throw new Exception(error);await Task.Delay(30);}}
async Task Travel(Vector3 target){player.enabled=false;while(Vector3.Distance(player.transform.position,target)>1){body.enabled=false;player.transform.position=Vector3.MoveTowards(player.transform.position,target,1);body.enabled=true;await game.RefreshAsync();}body.enabled=false;player.transform.position=target;body.enabled=true;await game.RefreshAsync();player.enabled=true;}
Assert(session.Connected&&visual.CurrentVariant==0,"New character is not blue");Assert(visual.ActiveAnimator.isHuman&&visual.ActiveAnimator.avatar.isValid,"Invalid supplied avatar");
Assert(player.GetComponents<LostshardCharacterVisual>().All(x=>!x.enabled),"Old species renderer still enabled");
Assert(!UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Any(t=>t.name=="Species selection"),"Species UI still present");
var hand=Camera.main.transform.Find("First person presentation/Animated Meshy arms");Assert(hand!=null&&hand.childCount==3,"Supplied first-person arms missing");
var keyboard=InputSystem.AddDevice<Keyboard>("SkeletonAnimationReview");
try
{
 typeof(PlayerCameraRig).GetField("mode",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(rig,0);
 for(var i=1;i<=3;i++){InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.F5));await Task.Delay(70);InputSystem.QueueStateEvent(keyboard,new KeyboardState());await Task.Delay(50);Assert((int)typeof(PlayerCameraRig).GetField("mode",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(rig)==i%3,"F5 cycle failed");}
 await Travel(new Vector3(21.9208f,.77f,32));player.transform.rotation=Quaternion.identity;await Task.Delay(150);
 var leg=visual.ActiveAnimator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);var before=leg.localRotation;
 InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W));await Task.Delay(180);var first=leg.localRotation;await Task.Delay(180);var second=leg.localRotation;
 Assert(Quaternion.Angle(before,first)>1&&Quaternion.Angle(first,second)>1,"Walking bones did not animate");Assert(visual.ActiveAnimator.GetFloat("Speed")>2,"Movement did not drive Animator");
 InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W,Key.LeftShift));await Task.Delay(250);Assert(visual.ActiveAnimator.GetFloat("Speed")>4.1f,"Sprint did not reach run blend");
 InputSystem.QueueStateEvent(keyboard,new KeyboardState());await Task.Delay(180);
 InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Space));await Task.Delay(160);Assert(visual.ActiveAnimator.GetCurrentAnimatorStateInfo(0).IsName("Jump"),"Supplied jump did not play");
 InputSystem.QueueStateEvent(keyboard,new KeyboardState());await Task.Delay(850);
 InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.LeftCtrl));await Task.Delay(180);Assert(body.height<1.3f,"Crouch stopped working");InputSystem.QueueStateEvent(keyboard,new KeyboardState());await Task.Delay(150);
 var systems=visual.GetComponentsInChildren<ParticleSystem>();Assert(systems.All(p=>p.particleCount>0),"Head effects not emitting");Assert(systems.Single(p=>p.name=="Drifting smoke").main.simulationSpace==ParticleSystemSimulationSpace.World,"Smoke does not trail in world space");
 var light=visual.GetComponentInChildren<Light>();Assert(light.intensity>0&&light.color.b>light.color.r,"Blue head glow missing");
 await Travel(new Vector3(21.9208f,3.09f,23.033f));
 return new{result="PASS",checks="Supplied humanoid and native arms, removed species UI, actual F5 input cycle, walk/run blend, animated leg poses, jump, crouch, live flame/smoke and blue light",variant=visual.CurrentVariant};
}
finally{InputSystem.QueueStateEvent(keyboard,new KeyboardState());InputSystem.RemoveDevice(keyboard);}
