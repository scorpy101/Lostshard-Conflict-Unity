using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Lostshard.UnityGame;
var flags=BindingFlags.NonPublic|BindingFlags.Instance;var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();var visual=session.Player.GetComponentInChildren<SkeletonCharacterVisual>();var hands=UnityEngine.Object.FindFirstObjectByType<FirstPersonHands>();var poses=(FirstPersonHands.ArmPose[])typeof(FirstPersonHands).GetField("poses",flags).GetValue(hands);var results=new System.Collections.Generic.List<object>();
visual.enabled=false;session.Player.enabled=false;session.SetHeldItem(EquipmentLook.Empty);Camera.main.GetComponent<PlayerCameraRig>().enabled=false;Camera.main.transform.rotation=Quaternion.identity;Cursor.lockState=CursorLockMode.Locked;
try
{
 for(int v=0;v<3;v++)
 {
  visual.SetVariant(v);var a=visual.ActiveAnimator;a.cullingMode=AnimatorCullingMode.AlwaysAnimate;a.SetBool("Grounded",true);a.SetFloat("Speed",0);a.SetFloat("GaitRate",1);a.Play("Locomotion",0,.5f);a.Play("Punch",1,.4f);a.SetLayerWeight(1,1);a.Update(.00001f);
  typeof(SkeletonCharacterVisual).GetField("swingAt",flags).SetValue(visual,Time.time-10);visual.Swing();typeof(SkeletonCharacterVisual).GetField("swingAt",flags).SetValue(visual,Time.time-.48f*.4f);typeof(FirstPersonHands).GetMethod("LateUpdate",flags).Invoke(hands,null);
  float maxEdge=0;int vertices=0;
  foreach(var skin in poses[v].root.GetComponentsInChildren<SkinnedMeshRenderer>())
  {
   var mesh=new Mesh();skin.BakeMesh(mesh,true);var points=mesh.vertices.Select(p=>skin.transform.TransformPoint(p)).ToArray();var tri=mesh.triangles;
   foreach(var p in points)if(float.IsNaN(p.x)||float.IsInfinity(p.x)||float.IsNaN(p.y)||float.IsInfinity(p.y)||float.IsNaN(p.z)||float.IsInfinity(p.z))throw new Exception("Invalid jab skin vertex");
   for(int i=0;i<tri.Length;i+=3)for(int edge=0;edge<3;edge++)maxEdge=Mathf.Max(maxEdge,Vector3.Distance(points[tri[i+edge]],points[tri[i+(edge+1)%3]]));vertices+=points.Length;UnityEngine.Object.DestroyImmediate(mesh);
  }
  if(maxEdge>.65f)throw new Exception("Jab stretches skin excessively: "+maxEdge);results.Add(new{variant=v,vertices,maxEdge});
 }
 System.IO.File.WriteAllText("../_codex_build/idle-punch14/jab-skin-results.json",Newtonsoft.Json.JsonConvert.SerializeObject(results,Newtonsoft.Json.Formatting.Indented));return results;
}
finally{visual.enabled=true;session.Player.enabled=true;Camera.main.GetComponent<PlayerCameraRig>().enabled=true;}
