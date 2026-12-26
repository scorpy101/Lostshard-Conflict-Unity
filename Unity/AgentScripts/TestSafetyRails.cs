using System;
using System.Collections.Generic;
using UnityEngine;
using Lostshard.UnityGame;
void Assert(bool v,string why){if(!v)throw new Exception(why);}
var probe=new GameObject("Temporary railing collision probe");var c=probe.AddComponent<CharacterController>();c.height=1.55f;c.center=Vector3.up*.775f;c.radius=.22f;c.stepOffset=.3f;c.skinWidth=.025f;c.slopeLimit=55;
var center=new Vector3(2.5f,0,44.3f);var results=new List<object>();
void Put(Vector3 p){c.enabled=false;probe.transform.position=p;c.enabled=true;Physics.SyncTransforms();}
Vector3 P(float r,float a,float y)=>center+new Vector3(r*Mathf.Cos(a),y,r*Mathf.Sin(a));
try
{
 for(int dark=0;dark<2;dark++)
 {
  float t=.41f,a=-Mathf.PI/2+dark*Mathf.PI+6*Mathf.PI*t,y=Mathf.Lerp(.72f,14.6f,t);var radial=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
  Put(P(2.3f,a,y+.06f));for(int i=0;i<30;i++)c.Move(radial*.08f+Vector3.down*.03f);
  var radius=new Vector2(probe.transform.position.x-center.x,probe.transform.position.z-center.z).magnitude;Assert(radius<3.12f,"Walked through outer spiral railing");
  Put(P(2.1f,a,y+.06f));for(int i=0;i<30;i++)c.Move(-radial*.08f+Vector3.down*.03f);
  var inner=new Vector2(probe.transform.position.x-center.x,probe.transform.position.z-center.z).magnitude;Assert(inner>1.22f,"Walked through inner spiral railing");
  // A deliberately elevated crossing represents the feet at the normal 1.1m jump apex.
  Put(P(2.65f,a,y+1.12f));for(int i=0;i<16;i++)c.Move(radial*.07f);
  var jumped=new Vector2(probe.transform.position.x-center.x,probe.transform.position.z-center.z).magnitude;// The next helix is overhead here; verify jumping at the open-air terrace below.
  // Traverse the whole helix: additional guards must not obstruct its center.
  Put(P(2.14f,-Mathf.PI/2+dark*Mathf.PI,.8f));float maximumError=0;
  for(int i=1;i<=768;i++){float s=i/768f;var target=P(2.14f,-Mathf.PI/2+dark*Mathf.PI+6*Mathf.PI*s,Mathf.Lerp(.72f,14.6f,s)+.04f);c.Move(target-probe.transform.position);maximumError=Mathf.Max(maximumError,Vector3.Distance(target,probe.transform.position));}
  Assert(maximumError<.35f,"Guard obstructed spiral route: "+maximumError);results.Add(new{dark,outer=radius,inner,jumped,maximumRouteError=maximumError});
 }
 Put(P(7.6f,.7f,15.72f));var outward=new Vector3(Mathf.Cos(.7f),0,Mathf.Sin(.7f));for(int i=0;i<16;i++)c.Move(outward*.07f);Assert(Vector3.Distance(new Vector3(probe.transform.position.x,0,probe.transform.position.z),center)>8.3f,"Open-air jump clearance blocked");
 foreach(float radius in new[]{5.3f,8.05f})
 {
  float a=.7f;var radial=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));Put(P(radius<6?6.1f:7.3f,a,14.66f));
  for(int i=0;i<25;i++)c.Move(radial*(radius<6?-.08f:.08f)+Vector3.down*.03f);
  var reached=new Vector2(probe.transform.position.x-center.x,probe.transform.position.z-center.z).magnitude;Assert(radius<6?reached>5.3f:reached<8.05f,"Terrace edge unguarded");
 }
 foreach(int sign in new[]{-1,1}){Put(center+new Vector3(0,14.66f,sign*3));for(int i=0;i<30;i++)c.Move(new Vector3(0,-.02f,sign*.08f));Assert(Mathf.Abs(probe.transform.position.z-center.z)>5.2f,"Landing opening blocked");}
 System.IO.File.WriteAllText("../_codex_build/movement-sync/rail-results.json",Newtonsoft.Json.JsonConvert.SerializeObject(results,Newtonsoft.Json.Formatting.Indented));
 return new{result="PASS",checks="Actual CharacterController: both spiral inner/outer guards, full ascending routes, open-air jump-height clearance, terrace inner/outer guards and both open landing bridges. Overhead turns limit jumping within the spiral.",results};
}
finally{UnityEngine.Object.DestroyImmediate(probe);}
