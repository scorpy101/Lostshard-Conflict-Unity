using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using Lostshard.UnityGame;
var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();var motor=session.Player;var body=motor.GetComponent<CharacterController>();var old=motor.transform.position;
try
{
 motor.ApplyPresence(new PresenceState{Respawn=RespawnSite.Blue});if(Vector3.Distance(motor.transform.position,new Vector3(21.9208f,3.05f,23.033f))>.01f)throw new Exception("Order recovery projection");
 motor.ApplyPresence(new PresenceState{Respawn=RespawnSite.Outlaw});if(Vector3.Distance(motor.transform.position,new Vector3(25,-8.2f,-17))>.01f)throw new Exception("Chaos recovery projection");
 var palette=AssetDatabase.LoadAssetAtPath<ConstructionPalette>("Assets/Lostshard/Art/Construction/Construction palette.asset");
 for(int r=0;r<4;r++)
 {
  var cells=BuildingPlan.Cells(new WorldBlock{Material=BuildingPlan.Encode(BuildingPlan.Window,r,0)});var glass=cells.Where(c=>BuildingPlan.IsWindow(c.Material)).ToArray();if(glass.Length!=2||glass.Any(c=>c.Material!=14+r))throw new Exception("Rotated window encoding");
  var go=ConstructionModels.Create(glass[0],null,palette);try{if(Quaternion.Angle(go.transform.rotation,Quaternion.Euler(0,-90*r,0))>.01f)throw new Exception("Window frame rotation");}finally{UnityEngine.Object.Destroy(go);}
 }
 var result=new{result="PASS",respawn="Direct client projection for Blue and Outlaw; not an end-to-end defeat test",windowRotations=4};System.IO.File.WriteAllText("../_codex_build/world-feedback11/final-projection-results.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));return result;
}
finally{body.enabled=false;motor.transform.position=old;body.enabled=true;}
