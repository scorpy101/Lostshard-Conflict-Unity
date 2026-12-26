using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Lostshard.UnityGame;
var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();var ui=UnityEngine.Object.FindFirstObjectByType<PlaytestInterface>();ui.Close();
var visual=session.Player.GetComponentInChildren<SkeletonCharacterVisual>();var hands=UnityEngine.Object.FindFirstObjectByType<FirstPersonHands>();var animator=visual.ActiveAnimator;
session.SetHeldItem(EquipmentLook.Empty);visual.Swing();
typeof(SkeletonCharacterVisual).GetField("swingAt",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(visual,Time.time-.24f);
var positions=new System.Collections.Generic.List<Vector3>();var rotations=new System.Collections.Generic.List<Quaternion>();var original=animator.speed;
try
{
 animator.speed=0;
 foreach(float speed in new[]{0f,4f,6f})
 {
  animator.SetFloat("Speed",speed);animator.SetFloat("GaitRate",1);animator.SetFloat("Backward",0);animator.SetBool("Grounded",true);animator.Play("Locomotion",0,.5f);animator.Play("Punch",1,.5f);animator.SetLayerWeight(1,1);
  var layer=animator.GetLayerIndex("Punch posture");animator.Play("Running upper body",layer,.5f);animator.SetLayerWeight(layer,1);animator.Update(0);
  typeof(FirstPersonHands).GetMethod("LateUpdate",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(hands,null);
  positions.Add(Camera.main.transform.InverseTransformPoint(hands.RightHand.position));rotations.Add(Quaternion.Inverse(Camera.main.transform.rotation)*hands.RightHand.rotation);
 }
 var positionSpread=positions.Max(p=>Vector3.Distance(p,positions[0]));var rotationSpread=rotations.Max(q=>Quaternion.Angle(q,rotations[0]));
 if(positionSpread>.005f||rotationSpread>.25f)throw new Exception("Punch framing differs: "+positionSpread+"m / "+rotationSpread+" degrees");
 var result=new{result="PASS",positionSpread,rotationSpread,states="standing, walking, running"};
 System.IO.File.WriteAllText("../_codex_build/world-feedback11/punch-results.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));return result;
}
finally{animator.speed=original;ui.Select(0);}
