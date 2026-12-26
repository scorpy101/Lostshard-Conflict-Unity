using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using Lostshard.UnityGame;
void Assert(bool ok,string message){if(!ok)throw new Exception(message);}
var nodes=UnityEngine.Object.FindObjectsByType<ResourceNodeView>(FindObjectsSortMode.None);
Assert(nodes.Length==21,"Resource IDs/count changed");
foreach(var node in nodes.Where(n=>n.DisplayName!="Branches"))Assert(node.GetComponentsInChildren<MeshFilter>(true).All(f=>f.sharedMesh.name!="Sphere"),"Old sphere survives: "+node.name);
foreach(var bush in nodes.Where(n=>n.DisplayName=="Berries"))Assert(bush.GetComponentsInChildren<MeshFilter>(true).Count(f=>AssetDatabase.GetAssetPath(f.sharedMesh)=="Assets/Lostshard/Art/Resources/Bush leaf.asset")>=60,"Bush is missing authored foliage");
var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();
var boundary=session.GetComponent<PlotBoundaryNotifications>();
Assert(boundary.AreaAt(new Vector3(2.5f,.72f,44.3f))=="Order","Order area mismatch");Assert(boundary.AreaAt(new Vector3(25,-8,-30))=="Chaos","Chaos area mismatch");Assert(boundary.AreaAt(new Vector3(-120,1,-120))=="","Wilderness incorrectly protected");
var clones=new System.Collections.Generic.List<GameObject>();var samples=new System.Collections.Generic.List<Vector3>();
try
{
 foreach(byte movement in new byte[]{0,1,3})
 {
  var go=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Lostshard/Characters/Skeletons/Skeleton Avatar.prefab"));go.transform.position=new Vector3(1000,0,0);clones.Add(go);
  var v=go.GetComponent<SkeletonCharacterVisual>();v.PresentRemote(new RemotePose{Pose=new PlayerPose{Flags=movement,X=1000},Alignment=Alignment.Lawful});await Task.Delay(120);v.Swing();await Task.Delay(210);
  var a=v.ActiveAnimator;var layer=a.GetLayerIndex("Punch posture");Assert(layer>=0&&a.GetLayerWeight(layer)>.99f,"Punch posture not overriding movement");
  a.speed=0;a.Play("Punch",1,.5f);a.Play("Running upper body",layer,.5f);a.SetLayerWeight(1,1);a.SetLayerWeight(layer,1);a.Update(0);
  samples.Add(a.transform.InverseTransformPoint(a.GetBoneTransform(HumanBodyBones.RightHand).position));
 }
 var spread=samples.Max(p=>Vector3.Distance(p,samples[0]));
 System.IO.Directory.CreateDirectory("../_codex_build/world-feedback11");
 var result=new{result="PASS",nodes=nodes.Length,bushes=nodes.Count(n=>n.DisplayName=="Berries"),postureHandSpread=spread,poses=samples.Select(p=>p.ToString()).ToArray()};
 System.IO.File.WriteAllText("../_codex_build/world-feedback11/visual-results.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));return result;
}
finally{foreach(var go in clones)UnityEngine.Object.DestroyImmediate(go);}
