using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
var path=AssetDatabase.FindAssets("t:Model",new[]{"Assets/Skeleton_Variants/Blue"}).Select(AssetDatabase.GUIDToAssetPath).First(p=>p.Contains("animated"));
var clips=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__")).ToArray();
var avatar=UnityEngine.Object.FindFirstObjectByType<Lostshard.UnityGame.GameplaySession>().Player.GetComponentInChildren<Lostshard.UnityGame.SkeletonCharacterVisual>().ActiveAnimator;
AnimationCurve Curve(AnimationClip c,string property){var b=AnimationUtility.GetCurveBindings(c).FirstOrDefault(b=>b.propertyName==property);return AnimationUtility.GetEditorCurve(c,b);}
var scale=avatar.humanScale;
var result=clips.Select(c=>new{name=c.name,c.length,scale,points=Enumerable.Range(0,17).Select(i=>{float t=c.length*i/16f;return new{t,y=Curve(c,"RootT.y")?.Evaluate(t),z=Curve(c,"RootT.z")?.Evaluate(t),ly=Curve(c,"LeftFootT.y")?.Evaluate(t),lz=Curve(c,"LeftFootT.z")?.Evaluate(t),ry=Curve(c,"RightFootT.y")?.Evaluate(t),rz=Curve(c,"RightFootT.z")?.Evaluate(t)};}).ToArray()}).ToArray();
System.IO.Directory.CreateDirectory("../_codex_build/movement-sync");System.IO.File.WriteAllText("../_codex_build/movement-sync/source-motion.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));
return result.Select(c=>new{c.name,c.length,c.scale,samples=c.points.Where((p,i)=>i%4==0).ToArray()}).ToArray();
