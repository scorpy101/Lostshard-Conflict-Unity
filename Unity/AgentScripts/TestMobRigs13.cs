using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using Lostshard.UnityGame;
var prior=GameObject.Find("Temporary mob review - not saved");if(prior!=null)UnityEngine.Object.Destroy(prior);
var catalog=Resources.Load<MobCatalog>("Mob catalog");var result=new System.Collections.Generic.List<object>();var root=new GameObject("Temporary mob review - not saved");
var rig=Camera.main.GetComponent<PlayerCameraRig>();var flags=BindingFlags.Instance|BindingFlags.NonPublic;typeof(PlayerCameraRig).GetField("mode",flags).SetValue(rig,1);rig.enabled=false;
for(int k=0;k<5;k++)
{
 var entry=catalog.creatures[k];var go=UnityEngine.Object.Instantiate(entry.prefab,root.transform);float x=14+k*2;go.transform.position=new Vector3(x,(float)WorldTerrain.Height(x,32.3f),32.3f);go.transform.rotation=Quaternion.Euler(0,180,0);var visual=go.GetComponent<AnimatedMobVisual>();visual.enabled=false;var a=visual.Animator;
 var states=new[]{"Idle","Walk","Run","Attack","Hurt","Death"};foreach(var state in states){a.Play(state,0,.35f);a.Update(0);foreach(var b in go.GetComponentsInChildren<Transform>())if(!float.IsFinite(b.position.x)||!float.IsFinite(b.position.y)||!float.IsFinite(b.position.z))throw new Exception(entry.name+" invalid pose "+state);}
 a.Play("Walk",0,.1f);a.Update(0);var mesh=new Mesh();var skin=go.GetComponentInChildren<SkinnedMeshRenderer>();skin.BakeMesh(mesh);var before=mesh.vertices;
 a.Play("Walk",0,.6f);a.Update(0);skin.BakeMesh(mesh);var after=mesh.vertices;float change=before.Zip(after,(b,c)=>Vector3.Distance(b,c)).Max();if(change<.001f)throw new Exception(entry.name+" gait is static");
 a.Play("Idle",0,0);a.Update(0);skin.BakeMesh(mesh);await Task.Delay(50);float sole=skin.bounds.min.y-go.transform.position.y,height=skin.bounds.size.y;if(Mathf.Abs(sole)>.14f)throw new Exception(entry.name+" ground offset "+sole);
 if(height<.2f||height>2.1f)throw new Exception(entry.name+" invalid scale "+height);result.Add(new{name=entry.name,kind=k,bones=skin.bones.Length,height,sole,walkVertexChange=change,human=a.isHuman,states});UnityEngine.Object.Destroy(mesh);
}
Camera.main.transform.position=new Vector3(18,4.3f,24.6f);Camera.main.transform.LookAt(new Vector3(18,1.25f,32.3f));await Task.Delay(100);ScreenCapture.CaptureScreenshot("../_codex_build/mob-integration13/mob-lineup.png");System.IO.File.WriteAllText("../_codex_build/mob-integration13/rig-results.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));return result;
