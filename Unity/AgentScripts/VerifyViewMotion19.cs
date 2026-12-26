using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using Lostshard.UnityGame;
var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();var game=session.GetComponent<LostshardGameplay>();var v=session.Player.GetComponentInChildren<SkeletonCharacterVisual>();var hands=UnityEngine.Object.FindFirstObjectByType<FirstPersonHands>();var flags=BindingFlags.Instance|BindingFlags.NonPublic;var update=typeof(FirstPersonHands).GetMethod("LateUpdate",flags);var a=v.ActiveAnimator;v.enabled=false;session.Player.enabled=false;Cursor.lockState=CursorLockMode.Locked;typeof(SkeletonCharacterVisual).GetField("swingAt",flags).SetValue(v,Time.time-10);a.SetBool("Grounded",true);a.SetBool("Crouched",false);a.SetFloat("Speed",4);a.SetFloat("GaitRate",1);for(int l=1;l<a.layerCount;l++)a.SetLayerWeight(l,0);
a.Play("Locomotion",0,.1f);a.Update(.00001f);update.Invoke(hands,null);var first=hands.RightHand.position;a.Play("Locomotion",0,.6f);a.Update(.00001f);update.Invoke(hands,null);var motion=Vector3.Distance(first,hands.RightHand.position);v.enabled=true;session.Player.enabled=true;if(motion<.005f)throw new Exception("View rig is not advancing its native animation: "+motion);
var until=DateTime.UtcNow.AddSeconds(38);bool returned=false;
while(DateTime.UtcNow<until){await Task.Delay(500);await game.RefreshAsync();if(session.State.Wildlife.Any(w=>w.Kind==3&&w.Health==14&&w.Mode!=5)){returned=true;break;}}
return new{movingNativeArms=motion,liveChickens=returned};
