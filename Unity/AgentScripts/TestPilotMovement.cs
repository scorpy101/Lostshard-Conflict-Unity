using System;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Lostshard.UnityGame;
var motor=UnityEngine.Object.FindFirstObjectByType<PlayerMotor>();motor.enabled=true;
var ui=UnityEngine.Object.FindFirstObjectByType<PlaytestInterface>();ui.Close();
var rig=Camera.main.GetComponent<PlayerCameraRig>();typeof(PlayerCameraRig).GetField("pitch",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(rig,0f);
var visual=motor.GetComponentInChildren<SkeletonCharacterVisual>();var animator=visual.ActiveAnimator;
var hands=UnityEngine.Object.FindFirstObjectByType<FirstPersonHands>();
var poses=(FirstPersonHands.ArmPose[])typeof(FirstPersonHands).GetField("poses",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(hands);
var hip=animator.GetBoneTransform(HumanBodyBones.Hips);await Task.Delay(150);var standing=hip.position.y;
var keyboard=InputSystem.AddDevice<Keyboard>("AnimationPilotReview");
try
{
 InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.LeftCtrl));await Task.Delay(260);
 if(!animator.GetCurrentAnimatorStateInfo(0).IsName("Crouch")||motor.GetComponent<CharacterController>().height>1.1f)throw new Exception("Actual crouch input not connected");
 var crouched=hip.position.y;if(crouched>=standing-.1f)throw new Exception("Crouch pose did not lower hips");
 InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.LeftCtrl,Key.S,Key.D));await Task.Delay(430);
 if(Mathf.Abs(Mathf.DeltaAngle(visual.FacingYaw,-45))>9)throw new Exception("Crouch back-right facing regressed");
 var pose=poses[visual.CurrentVariant];
 for(int i=0;i<pose.bones.Length;i++)if(Quaternion.Angle(pose.bones[i].localRotation,pose.source[i].localRotation)>.15f)throw new Exception("Native arm pose copy regressed");
 InputSystem.QueueStateEvent(keyboard,new KeyboardState());await Task.Delay(250);
 if(animator.GetCurrentAnimatorStateInfo(0).IsName("Crouch"))throw new Exception("Standing transition stuck");
 InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Space));await Task.Delay(170);InputSystem.QueueStateEvent(keyboard,new KeyboardState());
 if(!animator.GetCurrentAnimatorStateInfo(0).IsName("Jump"))throw new Exception("Jump regressed");await Task.Delay(1100);
 return new{result="PASS",standingHip=standing,crouchedHip=crouched,checks="Real crouch input, hips lower without squash, back-right facing, native bone copying, stand clearance flow, jump state"};
}
finally{InputSystem.QueueStateEvent(keyboard,new KeyboardState());InputSystem.RemoveDevice(keyboard);motor.enabled=true;}
