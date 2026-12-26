using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
var rows=new System.Collections.Generic.List<object>();
foreach(var name in new[]{"Blue","Grey","Red"}){
 var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Lostshard/Characters/Skeletons/Animations/"+name+" Locomotion.controller");
 var state=controller.layers[0].stateMachine.states.First(s=>s.state.name=="Locomotion").state;
 var tree=(BlendTree)state.motion;var forward=(BlendTree)tree.children[0].motion;var backward=(BlendTree)tree.children[1].motion;
 for(int motion=1;motion<forward.children.Length;motion++){
  var original=(UnityEngine.AnimationClip)forward.children[motion].motion;var reversed=(UnityEngine.AnimationClip)backward.children[motion].motion;float maximum=0;
  foreach(var binding in AnimationUtility.GetCurveBindings(original)){
   var a=AnimationUtility.GetEditorCurve(original,binding);var b=AnimationUtility.GetEditorCurve(reversed,binding);if(b==null)throw new Exception("Missing reverse curve");
   for(int sample=0;sample<=16;sample++){var t=original.length*sample/16;maximum=UnityEngine.Mathf.Max(maximum,UnityEngine.Mathf.Abs(a.Evaluate(t)-b.Evaluate(original.length-t)));}
  }
  if(maximum>.001f)throw new Exception("Reverse motion deviates from source time reversal: "+reversed.name+" "+maximum);
  rows.Add(new{clip=reversed.name,maximumCurveError=maximum});
 }
}
System.IO.File.WriteAllText("../_codex_build/locomotion-review/reversed-clips.json",Newtonsoft.Json.JsonConvert.SerializeObject(rows,Newtonsoft.Json.Formatting.Indented));
return new{result="PASS",clips=rows};
