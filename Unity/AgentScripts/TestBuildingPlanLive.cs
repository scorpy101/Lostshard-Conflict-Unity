using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using Lostshard.UnityGame;
var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();var game=UnityEngine.Object.FindFirstObjectByType<LostshardGameplay>();var ui=UnityEngine.Object.FindFirstObjectByType<PlaytestInterface>();ui.Close();
var motor=session.Player;var body=motor.GetComponent<CharacterController>();var rig=Camera.main.GetComponent<PlayerCameraRig>();var plan=UnityEngine.Object.FindFirstObjectByType<BuildingPlanController>();
var flags=BindingFlags.NonPublic|BindingFlags.Instance;
void Assert(bool ok,string why){if(!ok)throw new Exception(why);}
async Task Travel(Vector3 point){motor.enabled=false;while(Vector3.Distance(motor.transform.position,point)>1.3f){body.enabled=false;motor.transform.position=Vector3.MoveTowards(motor.transform.position,point,1.2f);body.enabled=true;await game.RefreshAsync();}body.enabled=false;motor.transform.position=point;body.enabled=true;await game.RefreshAsync();}
async Task Aim(Vector3 point){var delta=point-(motor.transform.position+Vector3.up*1.38f);motor.transform.rotation=Quaternion.Euler(0,Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg,0);typeof(PlayerCameraRig).GetField("pitch",flags).SetValue(rig,Mathf.Atan2(-delta.y,new Vector2(delta.x,delta.z).magnitude)*Mathf.Rad2Deg);await Task.Delay(100);}
await game.ActAsync(CombatIntent.Operator,"/give UIReview planks 64");await game.ActAsync(CombatIntent.Operator,"/give UIReview glass 8");await game.ActAsync(CombatIntent.Operator,"/give UIReview doors 2");
WorldBlock origin=default;PlotState foundation=null;
foreach(var x in new[]{123,141,105,-123})
{
 int z=-123;float ground=(float)WorldTerrain.Height((x+.5f)*.75f,(z+.5f)*.75f);if(ground<0)continue;
 int y=Mathf.FloorToInt(ground/.75f);var point=new Vector3(x*.75f-1.2f,ground+.04f,(z+1.5f)*.75f);await Travel(point);
 origin=new WorldBlock{X=x,Y=y,Z=z,Material=0};foundation=await game.PlacePlanAsync(origin);if(foundation.Notice==BuildNotice.Changed)break;
}
Assert(foundation!=null&&foundation.Notice==BuildNotice.Changed,"No legal live foundation site: "+foundation?.Notice);
try
{
 async Task Place(int piece,int dx=0,int dy=1,int rotation=0)
 {
  var value=new WorldBlock{X=origin.X+dx,Y=origin.Y+dy,Z=origin.Z,Material=BuildingPlan.Encode(piece,rotation,0)};var result=await game.PlacePlanAsync(value);Assert(result.Notice==BuildNotice.Changed,"Piece failed "+BuildingPlan.Names[piece]+": "+result.Notice);
 }
 await Place(BuildingPlan.Doorway);await Place(BuildingPlan.Door);await Place(BuildingPlan.Window,rotation:2);await Place(BuildingPlan.Roof,dy:5);await Place(BuildingPlan.Foundation,dx:3,dy:0);await Place(BuildingPlan.Stairs,dx:3);
 var snapshot=await game.ReadPlotsAsync();await Task.Delay(150);
 var baseCells=snapshot.Blocks.Where(b=>b.X>=origin.X&&b.X<=origin.X+5&&b.Z>=origin.Z&&b.Z<=origin.Z+3).ToArray();
 foreach(var b in baseCells)Assert(UnityEngine.Object.FindObjectsByType<PlacedBuildCell>(FindObjectsSortMode.None).Any(c=>c.Block.X==b.X&&c.Block.Y==b.Y&&c.Block.Z==b.Z),"Placed cell not rendered");
 var door=baseCells.First(b=>b.Material==40);var opened=await game.ToggleDoorAsync(door);Assert(opened.Notice==BuildNotice.Changed,"Tall door did not open");
 await Task.Delay(100);Assert(UnityEngine.Object.FindObjectsByType<PlacedBuildCell>(FindObjectsSortMode.None).Where(c=>c.Block.Material>=40&&c.Block.Material<=51).All(c=>c.GetComponentsInChildren<Collider>().All(h=>!h.enabled)),"Open door blocks the doorway");
 await game.ToggleDoorAsync(new WorldBlock{X=door.X,Y=door.Y,Z=door.Z,Material=42});
 await Aim(new Vector3((origin.X+1.5f)*.75f,(origin.Y+.5f)*.75f,(origin.Z+1.5f)*.75f));
 plan.Choose(BuildingPlan.Foundation);await Task.Delay(150);Assert(!plan.PreviewValid,"Overlapping foundation preview was green");
 var held=motor.GetComponentInChildren<SkeletonHeldItems>();var paper=(GameObject)typeof(SkeletonHeldItems).GetField("viewItem",flags).GetValue(held);Assert(paper!=null,"No physical building plan in native hand");
 ScreenCapture.CaptureScreenshot(System.IO.Path.GetFullPath("../_codex_build/world-feedback11/building-preview.png"));await Task.Delay(100);plan.Stop();
 // Ray probes cover the same quarter-metre stair profile used by the server.
 var stair=baseCells.First(b=>BuildingPlan.IsStair(b.Material));float previous=-100;
 foreach(float t in new[]{.15f,.5f,.85f})
 {
  var ray=new Vector3((stair.X+.5f)*.75f,(stair.Y+2)*.75f,(stair.Z+t)*.75f);
  Assert(Physics.Raycast(ray,Vector3.down,out var hit,2,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore),"Stair ray missed");var expected=(stair.Y+BuildingPlan.Surface(stair.Material,.5f,t))*.75f;
  Assert(Mathf.Abs(hit.point.y-expected)<.015f,"Client/server stair surface differs");Assert(hit.point.y>previous,"Stairs not ascending");previous=hit.point.y;
 }
 // Preserve the assembled kit in the isolated review save, with an overhead review capture.
 rig.enabled=false;var center=new Vector3((origin.X+2.5f)*.75f,(origin.Y+3)*.75f,(origin.Z+1.5f)*.75f);Camera.main.transform.position=center+new Vector3(-5,5,-6);Camera.main.transform.LookAt(center);
 ScreenCapture.CaptureScreenshot(System.IO.Path.GetFullPath("../_codex_build/world-feedback11/building-kit.png"));await Task.Delay(100);rig.enabled=true;
 var result=new{result="PASS",cells=baseCells.Length,origin=new[]{origin.X,origin.Y,origin.Z},checks="Actual protocol placement, all pieces render, tall door toggles, overlap preview red, native held plan, shared stair profile"};
 System.IO.File.WriteAllText("../_codex_build/world-feedback11/building-live-results.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));return result;
}
finally{plan.Stop();rig.enabled=true;motor.enabled=true;}
