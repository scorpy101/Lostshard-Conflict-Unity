using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using Lostshard.UnityGame;
var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();var game=session.GetComponent<LostshardGameplay>();var ui=session.GetComponent<PlaytestInterface>();var presenter=session.GetComponent<ModularBuildingPresenter>();var plan=session.GetComponent<ModularBuildingController>();var motor=session.Player;var body=motor.GetComponent<CharacterController>();var rig=Camera.main.GetComponent<PlayerCameraRig>();
void Assert(bool value,string why){if(!value)throw new Exception(why);}
async Task Travel(Vector3 p){motor.enabled=false;while(Vector3.Distance(motor.transform.position,p)>1.3f){body.enabled=false;motor.transform.position=Vector3.MoveTowards(motor.transform.position,p,1.2f);body.enabled=true;await game.RefreshAsync();}body.enabled=false;motor.transform.position=p;body.enabled=true;await game.RefreshAsync();}
WorldBlock Encode(BuildingModule m)=>new WorldBlock{X=Mathf.RoundToInt(m.X*1000),Y=Mathf.RoundToInt(m.Y*1000),Z=Mathf.RoundToInt(m.Z*1000),Material=(int)m.Kind+((int)m.Tier<<5)+(Mathf.RoundToInt(m.Yaw/30)%12<<7)};
async Task<BuildingModule> Place(BuildingModule m)
{
    var existing=presenter.Modules.FirstOrDefault(p=>p.Kind==m.Kind&&p.Tier==m.Tier&&Mathf.Abs(p.X-m.X)<.01f&&Mathf.Abs(p.Y-m.Y)<.01f&&Mathf.Abs(p.Z-m.Z)<.01f);if(existing!=null)return existing;
    await Travel(new Vector3(m.X,(float)WorldTerrain.Height(m.X,m.Z-3.6f)+.04f,m.Z-3.6f));
    await game.ActAsync(CombatIntent.Operator,"/give UIReview "+(m.Tier==BuildingTier.Wood?"planks":m.Tier==BuildingTier.Stone?"stoneblocks":"iron")+" 64");
    var reply=await game.ModulesAsync(BuildAction.PlaceModule,Encode(m));Assert(reply.Notice==BuildNotice.Changed,"House "+m.Kind+" at "+m.X+", "+m.Y+", "+m.Z+" / "+m.Yaw+": "+reply.Notice);presenter.Apply(reply);return presenter.Modules.OrderByDescending(p=>p.Id).First();
}
BuildingModule Near(BuildingModule parent,BuildingKind kind,BuildingTier tier,Vector3 target)=>ModularBuilding.Attachments(parent,kind,tier).OrderBy(m=>(new Vector3(m.X,m.Y,m.Z)-target).sqrMagnitude).First();
presenter.Apply(await game.ModulesAsync(BuildAction.ReadModules));var a=presenter.Modules.First(m=>m.Kind==BuildingKind.Foundation&&Mathf.Abs(m.Z+75)<.01f);float x=a.X,y=a.Y,z=a.Z;
var c=presenter.Modules.First(m=>m.Kind==BuildingKind.Foundation&&Mathf.Abs(m.X-x)<.01f&&Mathf.Abs(m.Z-z-3)<.01f);
var oldRun=presenter.Modules.FirstOrDefault(m=>m.Kind==BuildingKind.Stairs&&Mathf.Abs(m.Yaw)<.1f);
if(oldRun!=null){await Travel(new Vector3(oldRun.X,y,z+7));var removed=await game.ModulesAsync(BuildAction.RemoveModule,new WorldBlock{X=oldRun.Id});Assert(removed.Notice==BuildNotice.Changed,"Old stair run removal failed");presenter.Apply(removed);}
var b=await Place(Near(a,BuildingKind.Foundation,BuildingTier.Wood,new Vector3(x-3,y,z)));
var d=await Place(Near(c,BuildingKind.Foundation,BuildingTier.Wood,new Vector3(x-3,y,z+3)));
var front=await Place(Near(b,BuildingKind.WindowWall,BuildingTier.Wood,new Vector3(x-3,y,z-1.5f)));
await Place(ModularBuilding.Attachments(front,BuildingKind.WindowBars,BuildingTier.Wood).First());
var east=await Place(Near(c,BuildingKind.Wall,BuildingTier.Wood,new Vector3(x+1.5f,y,z+3)));
await Place(Near(b,BuildingKind.Wall,BuildingTier.Stone,new Vector3(x-4.5f,y,z)));
var doubleFrame=await Place(Near(d,BuildingKind.DoubleDoorway,BuildingTier.Metal,new Vector3(x-4.5f,y,z+3)));
await Place(ModularBuilding.Attachments(doubleFrame,BuildingKind.DoubleDoor,BuildingTier.Wood).First());
var backA=await Place(Near(c,BuildingKind.Wall,BuildingTier.Wood,new Vector3(x,y,z+4.5f)));
var backB=await Place(Near(d,BuildingKind.WindowWall,BuildingTier.Stone,new Vector3(x-3,y,z+4.5f)));
await Place(ModularBuilding.Attachments(backB,BuildingKind.WindowBars,BuildingTier.Stone).First());
var floorB=await Place(ModularBuilding.Attachments(front,BuildingKind.Floor,BuildingTier.Wood).First());
var floorD=await Place(ModularBuilding.Attachments(backB,BuildingKind.Floor,BuildingTier.Wood).First());
// Rotate the stair run toward the upper landing, preserving an open stairwell.
var desiredStair=Near(c,BuildingKind.Stairs,BuildingTier.Wood,new Vector3(x,y,z+3));desiredStair.Yaw=270;
var stairs=await Place(desiredStair);
var roofA=presenter.Modules.First(m=>m.Kind==BuildingKind.Roof&&Mathf.Abs(m.Z-z)<.01f);
var roofB=await Place(Near(roofA,BuildingKind.Roof,BuildingTier.Wood,new Vector3(x-3,y+3,z)));
var roofC=await Place(ModularBuilding.Attachments(east,BuildingKind.Roof,BuildingTier.Wood).First());
await Place(Near(roofC,BuildingKind.Roof,BuildingTier.Wood,new Vector3(x-3,y+3,z+3)));
var frontA=presenter.Modules.First(m=>m.Kind==BuildingKind.Doorway&&Mathf.Abs(m.X-x)<.01f);
await Place(ModularBuilding.Attachments(frontA,BuildingKind.Gable,BuildingTier.Wood).First());
var gable=ModularBuilding.Attachments(front,BuildingKind.Gable,BuildingTier.Wood).First();gable.Yaw=(gable.Yaw+180)%360;await Place(gable);
gable=ModularBuilding.Attachments(backA,BuildingKind.Gable,BuildingTier.Wood).First();gable.Yaw=(gable.Yaw+180)%360;await Place(gable);await Place(ModularBuilding.Attachments(backB,BuildingKind.Gable,BuildingTier.Stone).First());
var floorA=presenter.Modules.First(m=>m.Kind==BuildingKind.Floor&&Mathf.Abs(m.X-x)<.01f&&Mathf.Abs(m.Z-z)<.01f);
// Keep the stairwell clear; a full-width railing here would intersect the low roof.
var ladder=await Place(Near(b,BuildingKind.Ladder,BuildingTier.Wood,new Vector3(x-4.72f,y,z)));
// Verify the stairwell and the upper landing through the actual CharacterController.
await Travel(new Vector3(x+1.15f,y+.03f,z+3));motor.enabled=false;Physics.SyncTransforms();float initial=motor.transform.position.y;
for(int i=0;i<110;i++){body.Move(new Vector3(-.035f,-.04f,0));await Task.Delay(16);}float rise=motor.transform.position.y-initial;
Assert(rise>2.5f,"CharacterController did not climb the full staircase: "+rise);Assert(Mathf.Abs(motor.transform.position.y-(y+3))<.1f,"Stair landing height wrong");
ui.Select(0);await Task.Delay(150);await Travel(new Vector3(x,y+.03f,z-.5f));rig.enabled=false;Camera.main.transform.position=new Vector3(x,y+1.4f,z-.5f);Camera.main.transform.rotation=Quaternion.Euler(0,180,0);await Task.Delay(150);ScreenCapture.CaptureScreenshot(Path.GetFullPath("../_codex_build/modular-building14/held-plan-house.png"));await Task.Delay(100);
var center=new Vector3(x-1.5f,y+2.6f,z+1.5f);Camera.main.transform.position=center+new Vector3(-10,7,-11);Camera.main.transform.LookAt(center);await Task.Delay(120);ScreenCapture.CaptureScreenshot(Path.GetFullPath("../_codex_build/modular-building14/house-exterior.png"));await Task.Delay(100);rig.enabled=true;
var result=new{result="PASS",modules=presenter.Modules.Length,pitchedRoof=true,gableInfill=true,threeWindowInsertTiers=true,doubleDoor=true,stairRise=rise,openLanding=true,ladder=ladder.Id};File.WriteAllText("../_codex_build/modular-building14/house-results.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));return result;
