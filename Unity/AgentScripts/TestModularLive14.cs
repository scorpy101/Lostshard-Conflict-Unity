using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Lostshard.UnityGame;
var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();var game=session.GetComponent<LostshardGameplay>();var ui=session.GetComponent<PlaytestInterface>();var plan=session.GetComponent<ModularBuildingController>();var presenter=session.GetComponent<ModularBuildingPresenter>();
var motor=session.Player;var body=motor.GetComponent<CharacterController>();var rig=Camera.main.GetComponent<PlayerCameraRig>();var flags=BindingFlags.NonPublic|BindingFlags.Instance;
void Assert(bool value,string why){if(!value)throw new Exception(why);}
async Task Travel(Vector3 p){motor.enabled=false;while(Vector3.Distance(motor.transform.position,p)>1.3f){body.enabled=false;motor.transform.position=Vector3.MoveTowards(motor.transform.position,p,1.2f);body.enabled=true;await game.RefreshAsync();}body.enabled=false;motor.transform.position=p;body.enabled=true;await game.RefreshAsync();}
async Task Aim(Vector3 p){var d=p-(motor.transform.position+Vector3.up*1.38f);motor.transform.rotation=Quaternion.Euler(0,Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg,0);typeof(PlayerCameraRig).GetField("pitch",flags).SetValue(rig,Mathf.Atan2(-d.y,new Vector2(d.x,d.z).magnitude)*Mathf.Rad2Deg);await Task.Delay(100);}
WorldBlock Encode(BuildingModule m)=>new WorldBlock{X=Mathf.RoundToInt(m.X*1000),Y=Mathf.RoundToInt(m.Y*1000),Z=Mathf.RoundToInt(m.Z*1000),Material=(int)m.Kind+((int)m.Tier<<5)+(Mathf.RoundToInt(m.Yaw/30)%12<<7)};
async Task<BuildingModule> Place(BuildingModule m)
{
    var existing=presenter.Modules.FirstOrDefault(p=>p.Kind==m.Kind&&p.Tier==m.Tier&&Mathf.Abs(p.X-m.X)<.01f&&Mathf.Abs(p.Y-m.Y)<.01f&&Mathf.Abs(p.Z-m.Z)<.01f);if(existing!=null)return existing;
    var point=new Vector3(m.X-3.4f,(float)WorldTerrain.Height(m.X-3.4f,m.Z-3.2f)+.04f,m.Z-3.2f);await Travel(point);
    var reply=await game.ModulesAsync(BuildAction.PlaceModule,Encode(m));Assert(reply.Notice==BuildNotice.Changed,"Place "+m.Kind+" "+m.Tier+": "+reply.Notice);presenter.Apply(reply);return presenter.Modules.OrderByDescending(p=>p.Id).First();
}
async Task Give(string item){var reply=await game.ActAsync(CombatIntent.Operator,"/give UIReview "+item+" 64");Assert(reply.OperatorReply.StartsWith("Granted")||reply.OperatorReply.Contains("already"),"Give "+item+" failed: "+reply.OperatorReply);}
ui.Close();await game.ActAsync(CombatIntent.Operator,"/gamemode survival");await Give("buildingplan");await Give("planks");await Give("stoneblocks");await Give("iron");await Task.Delay(1700);
var inventory=await game.InventoryAsync();int source=Array.FindIndex(inventory.Slots,s=>s.Item==InventoryItem.BuildingPlan);Assert(source>=0,"No physical plan in inventory");if(source!=27)await game.InventoryAsync((InventoryAction)(96+27),source);await Task.Delay(1700);ui.Select(0);await Task.Delay(250);Assert(plan.Equipped,"Plan equip did not activate building");Assert(session.HeldItem==EquipmentLook.BuildingPlan,"Plan equipment look not projected");
var held=motor.GetComponentInChildren<SkeletonHeldItems>();var physical=(GameObject)typeof(SkeletonHeldItems).GetField("viewItem",flags).GetValue(held);Assert(physical!=null&&physical.GetComponentsInChildren<Renderer>().Length>0,"No native held plan");
// Real Input System press/release, wheel capture and movement while picker is held.
var screenCenter=new Vector2(Screen.width*.5f,Screen.height*.5f);
InputSystem.QueueStateEvent(Mouse.current,new MouseState{position=screenCenter}.WithButton(MouseButton.Right,true));await Task.Delay(130);Assert(plan.PickerOpen,"RMB did not open radial picker");
var yaw=motor.transform.eulerAngles.y;var start=motor.transform.position;motor.enabled=true;
InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(Key.W));InputSystem.QueueStateEvent(Mouse.current,new MouseState{position=screenCenter,scroll=new Vector2(0,120)}.WithButton(MouseButton.Right,true));await Task.Delay(160);
Assert(Vector3.Distance(start,motor.transform.position)>.1f,"Movement disabled by picker");Assert(Mathf.Abs(Mathf.DeltaAngle(yaw,motor.transform.eulerAngles.y))<.01f,"Camera moved while picker open");Assert(ui.SelectedInventoryItem==InventoryItem.BuildingPlan,"Wheel changed hotbar");
InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());InputSystem.QueueStateEvent(Mouse.current,new MouseState{position=screenCenter});await Task.Delay(130);Assert(!plan.PickerOpen,"RMB release did not close picker");Assert(Cursor.lockState==CursorLockMode.Locked,"Camera input not restored");motor.enabled=false;
plan.SetCategory(0);typeof(ModularBuildingController).GetField("index",flags).SetValue(plan,0);plan.SetTier(0);
BuildingModule foundation=presenter.Modules.FirstOrDefault(m=>m.Kind==BuildingKind.Foundation&&Mathf.Abs(m.Z+75)<.01f);foreach(var x in new[]{105f,-105f,90f,-90f})
{
    if(foundation!=null)break;float z=-75;var m=new BuildingModule{Kind=BuildingKind.Foundation,Tier=BuildingTier.Wood,X=x,Y=(float)WorldTerrain.Height(x,z)+.75f,Z=z};await Travel(new Vector3(x-3.4f,(float)WorldTerrain.Height(x-3.4f,z-3.2f)+.04f,z-3.2f));var reply=await game.ModulesAsync(BuildAction.PlaceModule,Encode(m));if(reply.Notice==BuildNotice.Changed){presenter.Apply(reply);foundation=presenter.Modules.OrderByDescending(p=>p.Id).First();break;}
}
Assert(foundation!=null,"No legal live foundation site");
await Give("planks");
var frame=await Place(ModularBuilding.Attachments(foundation,BuildingKind.Doorway,BuildingTier.Wood).First());
var door=await Place(ModularBuilding.Attachments(frame,BuildingKind.Door,BuildingTier.Wood).First());
var window=await Place(ModularBuilding.Attachments(foundation,BuildingKind.WindowWall,BuildingTier.Stone).ElementAt(1));
var bars=await Place(ModularBuilding.Attachments(window,BuildingKind.WindowBars,BuildingTier.Metal).First());
await Give("planks");
var second=await Place(ModularBuilding.Attachments(foundation,BuildingKind.Foundation,BuildingTier.Wood).ElementAt(2));
var stairs=await Place(ModularBuilding.Attachments(second,BuildingKind.Stairs,BuildingTier.Wood).First());
var floor=await Place(ModularBuilding.Attachments(frame,BuildingKind.Floor,BuildingTier.Wood).First());
var roof=await Place(ModularBuilding.Attachments(window,BuildingKind.Roof,BuildingTier.Wood).First());
await Task.Delay(150);
Assert(presenter.GetComponentsInChildren<ModularBuildingView>().Length==presenter.Modules.Length,"Snapshot/prefab count mismatch");
// Native mesh collider agrees with shared stair heights.
var stairTransform=presenter.GetComponentsInChildren<ModularBuildingView>().First(v=>v.Module.Id==stairs.Id).transform;
foreach(float t in new[]{.25f,.65f,1.35f,2.1f,2.85f}){var local=new Vector3(0,4,-1.5f+t);var ray=stairTransform.TransformPoint(local);Assert(Physics.Raycast(ray,Vector3.down,out var hit,5),"Stair ray missed");float height=Mathf.Ceil((t-.15f)/.2375f)*.25f;Assert(Mathf.Abs(hit.point.y-(stairs.Y+height))<.015f,"Stair collider differs from rule");}
// Open/close authority and independent hinge projection.
await Travel(new Vector3(door.X-3,door.Y,door.Z-1));var opened=await game.ModulesAsync(BuildAction.ToggleModule,new WorldBlock{X=door.Id});Assert(opened.Notice==BuildNotice.Changed,"Door toggle rejected "+opened.Notice);presenter.Apply(opened);await Task.Delay(450);var doorView=presenter.GetComponentsInChildren<ModularBuildingView>().First(v=>v.Module.Id==door.Id);Assert(Mathf.Abs(doorView.transform.Find("Left hinge").localEulerAngles.y-90)<.1f,"Door hinge not animated");var closed=await game.ModulesAsync(BuildAction.ToggleModule,new WorldBlock{X=door.Id});Assert(closed.Notice==BuildNotice.Changed,"Door close rejected");presenter.Apply(closed);
// Actual aim preview uses catalog mesh, is red on the occupied module, and reuses its instance.
await Travel(new Vector3(foundation.X-3.4f,foundation.Y,foundation.Z-3.2f));await Aim(new Vector3(foundation.X,foundation.Y,foundation.Z));plan.UpdatePreview();Assert(plan.PreviewValid&&plan.Candidate.Parent!=0,"Adjacent foundation did not snap validly");
rig.enabled=false;Camera.main.transform.position=new Vector3(foundation.X,foundation.Y+6,foundation.Z);Camera.main.transform.rotation=Quaternion.Euler(90,0,0);plan.UpdatePreview();Assert(!plan.PreviewValid,"Occupied preview shown valid");
var ghost=(GameObject)typeof(ModularBuildingController).GetField("preview",flags).GetValue(plan);Assert(ghost!=null,"No mesh preview");int instance=ghost.GetInstanceID();plan.UpdatePreview();Assert(((GameObject)typeof(ModularBuildingController).GetField("preview",flags).GetValue(plan)).GetInstanceID()==instance,"Preview recreated on movement");
var validMaterial=presenter.Catalog.validPreview;Assert(validMaterial.GetColor("_BaseColor").b>.9f,"Valid preview not blue");
rig.enabled=false;var center=new Vector3(foundation.X,foundation.Y+2,foundation.Z+1.5f);Camera.main.transform.position=center+new Vector3(-8,7,-10);Camera.main.transform.LookAt(center);ui.Close();await Task.Delay(180);ScreenCapture.CaptureScreenshot(Path.GetFullPath("../_codex_build/modular-building14/live-kit.png"));await Task.Delay(130);
plan.OpenPicker();await Task.Delay(100);ScreenCapture.CaptureScreenshot(Path.GetFullPath("../_codex_build/modular-building14/radial-picker.png"));await Task.Delay(130);plan.ClosePicker();rig.enabled=true;
ui.Select(1);await Task.Delay(130);Assert(!plan.Equipped&&!plan.PickerOpen,"Unequip did not restore controls");
var result=new{result="PASS",modules=presenter.Modules.Length,foundation=new[]{foundation.X,foundation.Y,foundation.Z},heldPlan=true,actualRmb=true,pickerMovement=true,wheelCaptured=true,doorAnimated=true,stairCollision=true,previewReuse=true,unequip=true};File.WriteAllText("../_codex_build/modular-building14/live-results.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));return result;
