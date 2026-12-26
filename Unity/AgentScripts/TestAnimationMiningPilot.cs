using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Lostshard.UnityGame;
var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();
if(!session.Connected)await session.ConnectAsync(new Guid("3207785c-1219-4fd5-bc5e-e54df9631f02"),"UIReview",6328125);
if(!session.Connected)throw new Exception("Review profile not connected");
UnityEngine.Object.FindFirstObjectByType<PlaytestInterface>().Close();
var results=new List<object>();
var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Lostshard/Characters/Skeletons/Skeleton Avatar.prefab");
var clone=UnityEngine.Object.Instantiate(prefab);clone.transform.position=new Vector3(1000,0,0);
var visual=clone.GetComponent<SkeletonCharacterVisual>();
void Assert(bool condition,string message){if(!condition)throw new Exception(message);}
try
{
 for(byte variant=0;variant<3;variant++)
 {
  foreach(var entry in new[]{(item:EquipmentLook.Empty,state:"Punch"),(item:EquipmentLook.StoneSword,state:"Sword"),(item:EquipmentLook.StoneAxe,state:"Chop"),(item:EquipmentLook.WoodenPick,state:"Mine")})
  {
   visual.PresentRemote(new RemotePose{Pose=new PlayerPose{Outfit=variant,Held=entry.item,X=1000},Alignment=Alignment.Lawful});await Task.Delay(70);
   var animator=visual.ActiveAnimator;var hand=animator.GetBoneTransform(HumanBodyBones.RightHand);var before=hand.position;
   visual.Swing();await Task.Delay(240);
   Assert(visual.CurrentAction==entry.state,"Incorrect tool action "+entry.item);
   Assert(animator.GetCurrentAnimatorStateInfo(1).IsName(entry.state),"Missing action state "+entry.state);
   Assert(Vector3.Distance(before,hand.position)>.015f,"Hand motion missing "+entry.state);
   Assert(!animator.applyRootMotion,"Root motion unexpectedly enabled");
   Assert(!float.IsNaN(hand.position.x),"Invalid pose");
   results.Add(new{variant,entry.state,handTravel=Vector3.Distance(before,hand.position)});
   await Task.Delay(620);
  }
  visual.PresentRemote(new RemotePose{Pose=new PlayerPose{Outfit=variant,Flags=8,X=1000},Alignment=Alignment.Lawful});await Task.Delay(250);
  Assert(visual.ActiveAnimator.GetCurrentAnimatorStateInfo(0).IsName("Crouch"),"Crouch state missing");
  Assert(Mathf.Abs(visual.ActiveAnimator.transform.localScale.y-visual.ActiveAnimator.transform.localScale.x)<.001f,"Crouching still squashes mesh");
 }
 var node=UnityEngine.Object.FindObjectsByType<ResourceNodeView>(FindObjectsSortMode.None).First(n=>n.name=="Stone node 4");
 var filter=node.GetComponentInChildren<MeshFilter>(true);
 Assert(filter.sharedMesh.name=="Faceted stone outcrop","Rock visual missing");
 Assert(filter.GetComponent<MeshCollider>().enabled,"Rock hit area missing");
 Assert(filter.GetComponents<Collider>().Count(c=>c.enabled)==1,"Duplicate active resource colliders");
 var start=Time.frameCount;await Task.Delay(100);Assert(Time.frameCount>start,"Frames frozen");
 System.IO.Directory.CreateDirectory("../_codex_build/animation-mining-pilot");
 System.IO.File.WriteAllText("../_codex_build/animation-mining-pilot/action-results.json",Newtonsoft.Json.JsonConvert.SerializeObject(results,Newtonsoft.Json.Formatting.Indented));
 return new{result="PASS",actions=results.Count,crouchVariants=3,rockTriangles=filter.sharedMesh.triangles.Length/3,frames=Time.frameCount-start};
}
finally{UnityEngine.Object.DestroyImmediate(clone);}
