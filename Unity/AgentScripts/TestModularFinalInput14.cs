using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Lostshard.UnityGame;
var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();var game=session.GetComponent<LostshardGameplay>();var ui=session.GetComponent<PlaytestInterface>();var plan=session.GetComponent<ModularBuildingController>();var presenter=session.GetComponent<ModularBuildingPresenter>();var motor=session.Player;var body=motor.GetComponent<CharacterController>();var rig=Camera.main.GetComponent<PlayerCameraRig>();var flags=BindingFlags.NonPublic|BindingFlags.Instance;
void Assert(bool value,string why){if(!value)throw new Exception(why);}
async Task KeyPress(Key key){InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(key));await Task.Delay(60);InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());await Task.Delay(60);}
async Task Travel(Vector3 p){motor.enabled=false;while(Vector3.Distance(motor.transform.position,p)>1.3f){body.enabled=false;motor.transform.position=Vector3.MoveTowards(motor.transform.position,p,1.2f);body.enabled=true;await game.RefreshAsync();}body.enabled=false;motor.transform.position=p;body.enabled=true;await game.RefreshAsync();}
async Task Aim(Vector3 p){var d=p-(motor.transform.position+Vector3.up*1.38f);motor.transform.rotation=Quaternion.Euler(0,Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg,0);typeof(PlayerCameraRig).GetField("pitch",flags).SetValue(rig,Mathf.Atan2(-d.y,new Vector2(d.x,d.z).magnitude)*Mathf.Rad2Deg);await Task.Delay(80);}
var inventory=await game.InventoryAsync();int slot=Array.FindIndex(inventory.Slots,s=>s.Item==InventoryItem.BuildingPlan);Assert(slot>=0,"No plan for input check");if(slot!=27)await game.InventoryAsync((InventoryAction)(96+27),slot);await Task.Delay(1650);ui.Close();ui.Select(0);rig.enabled=true;rig.SetUiMode(false);await Task.Delay(100);Assert(plan.Equipped,"Plan not equipped");
plan.OpenPicker();await KeyPress(Key.I);Assert(ui.IsOpen&&!plan.PickerOpen,"I did not transfer input to inventory");ui.Close();await Task.Delay(80);
await KeyPress(Key.Escape);var ghost=(GameObject)typeof(ModularBuildingController).GetField("preview",flags).GetValue(plan);await Task.Delay(130);Assert(ghost==null||!ghost.activeSelf,"Escape cancellation did not persist");plan.OpenPicker();plan.SetCategory(0);plan.SetTier(0);plan.ClosePicker();typeof(ModularBuildingController).GetField("rotation",flags).SetValue(plan,0);
// Find a legal free footing through the same continuously updated preview the player uses.
bool found=false;foreach(float x in new[]{-105f,-111f,-117f,105f,111f})
{
    float z=-90;await Travel(new Vector3(x,(float)WorldTerrain.Height(x,z-3.2f)+.04f,z-3.2f));await Aim(new Vector3(x,(float)WorldTerrain.Height(x,z),z));rig.SetUiMode(false);await Task.Delay(80);plan.UpdatePreview();if(plan.PreviewValid&&plan.Candidate.Parent==0){found=true;break;}
}
Assert(found,"No legal free preview for actual LMB check");float yaw=plan.Candidate.Yaw;await KeyPress(Key.R);Assert(Mathf.Abs(Mathf.DeltaAngle(yaw,plan.Candidate.Yaw))>20,"R did not rotate free preview");await KeyPress(Key.R);await KeyPress(Key.R);await KeyPress(Key.R);await KeyPress(Key.R);await KeyPress(Key.R);await KeyPress(Key.R);await KeyPress(Key.R);await KeyPress(Key.R);await KeyPress(Key.R);await KeyPress(Key.R);await KeyPress(Key.R);plan.UpdatePreview();Assert(plan.PreviewValid,"Rotation did not return to valid footing");
await game.ActAsync(CombatIntent.Operator,"/give UIReview planks 64");int before=(await game.InventoryAsync()).Slots.Where(s=>s.Item==InventoryItem.Planks).Sum(s=>s.Count);int count=presenter.Modules.Length;
ScreenCapture.CaptureScreenshot(Path.GetFullPath("../_codex_build/modular-building14/valid-preview.png"));await Task.Delay(80);
InputSystem.QueueStateEvent(Mouse.current,new MouseState{position=new Vector2(Screen.width/2f,Screen.height/2f)}.WithButton(MouseButton.Left,true));await Task.Delay(180);InputSystem.QueueStateEvent(Mouse.current,new MouseState{position=new Vector2(Screen.width/2f,Screen.height/2f)});await Task.Delay(100);presenter.Apply(await game.ModulesAsync(BuildAction.ReadModules));Assert(presenter.Modules.Length==count+1,"LMB did not place exactly one module");int after=(await game.InventoryAsync()).Slots.Where(s=>s.Item==InventoryItem.Planks).Sum(s=>s.Count);Assert(before-after==12,"LMB did not debit exactly 12 planks");
var placed=presenter.Modules.OrderByDescending(m=>m.Id).First();await Aim(new Vector3(placed.X,placed.Y,placed.Z));await game.ActAsync(CombatIntent.Operator,"/give UIReview stoneblocks 64");await KeyPress(Key.U);await Task.Delay(180);presenter.Apply(await game.ModulesAsync(BuildAction.ReadModules));Assert(presenter.Modules.Single(m=>m.Id==placed.Id).Tier==BuildingTier.Stone,"U did not upgrade aimed foundation");
var result=new{result="PASS",reloadedModules=count,inventoryShortcut=true,escapeCancellation=true,actualRRotation=true,actualLmbPlacement=true,oneDebit=true,actualUUpgrade=true};File.WriteAllText("../_codex_build/modular-building14/final-input-results.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));return result;
