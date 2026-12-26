using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Lostshard.UnityGame;
var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();var game=session.GetComponent<LostshardGameplay>();var ui=session.GetComponent<PlaytestInterface>();var plan=session.GetComponent<ModularBuildingController>();var presenter=session.GetComponent<ModularBuildingPresenter>();var motor=session.Player;var body=motor.GetComponent<CharacterController>();var rig=Camera.main.GetComponent<PlayerCameraRig>();var flags=BindingFlags.NonPublic|BindingFlags.Instance;
void Assert(bool value,string why){if(!value)throw new Exception(why);}
async Task Travel(Vector3 p){motor.enabled=false;while(Vector3.Distance(motor.transform.position,p)>1.3f){body.enabled=false;motor.transform.position=Vector3.MoveTowards(motor.transform.position,p,1.2f);body.enabled=true;await game.RefreshAsync();}body.enabled=false;motor.transform.position=p;body.enabled=true;await game.RefreshAsync();}
int Total(InventoryState state,InventoryItem item)=>state.Slots.Where(s=>s.Item==item).Sum(s=>s.Count);
ui.Close();ui.Select(0);rig.enabled=true;rig.SetUiMode(false);var foundation=presenter.Modules.First(m=>m.Kind==BuildingKind.Foundation&&Mathf.Abs(m.Z+75)<.01f);float x=foundation.X,z=foundation.Z;
await Travel(new Vector3(x,(float)WorldTerrain.Height(x,z-4.5f)+.04f,z-4.5f));motor.transform.rotation=Quaternion.identity;typeof(PlayerCameraRig).GetField("pitch",flags).SetValue(rig,3f);rig.SetUiMode(false);await Task.Delay(160);
var held=motor.GetComponentInChildren<SkeletonHeldItems>();var physical=(GameObject)typeof(SkeletonHeldItems).GetField("viewItem",flags).GetValue(held);Assert(physical!=null&&physical.activeInHierarchy,"Held plan not visible");var renderer=physical.GetComponentInChildren<Renderer>();var viewport=Camera.main.WorldToViewportPoint(renderer.bounds.center);Assert(viewport.z>0&&viewport.x>0&&viewport.x<1&&viewport.y>0&&viewport.y<1,"Held plan outside view: "+viewport);
ScreenCapture.CaptureScreenshot(Path.GetFullPath("../_codex_build/modular-building14/held-plan.png"));await Task.Delay(100);
// Ladder movement uses the normal motor and live Input System, without moving the rig procedurally.
var ladder=presenter.Modules.First(m=>m.Kind==BuildingKind.Ladder);var outward=Quaternion.Euler(0,ladder.Yaw,0)*Vector3.forward;var start=new Vector3(ladder.X,ladder.Y+.03f,ladder.Z)+outward*.3f;await Travel(start);motor.transform.rotation=Quaternion.Euler(0,ladder.Yaw+180,0);rig.SetUiMode(false);motor.enabled=true;float initial=motor.transform.position.y;
InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(Key.W));await Task.Delay(650);InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());await Task.Delay(30);float climb=motor.transform.position.y-initial;motor.enabled=false;Assert(climb>.8f,"Ladder did not climb: "+climb);
// Inventory opening, death and disconnection all close an active picker.
ui.Select(0);await Task.Delay(80);plan.OpenPicker();ui.Open(0);await Task.Delay(50);Assert(!plan.PickerOpen&&Cursor.lockState==CursorLockMode.None,"Inventory did not take input ownership");ui.Close();
plan.OpenPicker();int health=session.State.Health;session.enabled=false;session.State.Health=0;await Task.Delay(60);Assert(!plan.PickerOpen&&!plan.Equipped,"Death did not close picker");session.State.Health=health;await Task.Delay(50);
plan.OpenPicker();typeof(GameplaySession).GetProperty("Connected").SetValue(session,false);await Task.Delay(60);Assert(!plan.PickerOpen&&!plan.Equipped,"Disconnect did not close picker");typeof(GameplaySession).GetProperty("Connected").SetValue(session,true);session.enabled=true;await Task.Delay(650);ui.Close();
// Plan participates in legacy drop/recovery, then its saved crafting button creates a replacement.
await Travel(new Vector3(x-7,(float)WorldTerrain.Height(x-7,z-7)+.04f,z-7));rig.SetUiMode(false);await game.ActAsync(CombatIntent.Operator,"/give UIReview sticks 4");await game.ActAsync(CombatIntent.Operator,"/give UIReview planks 4");var inventory=await game.InventoryAsync();int source=Array.FindIndex(inventory.Slots,s=>s.Item==InventoryItem.BuildingPlan);
var dropped=await game.InventoryAsync(InventoryAction.DropStack,source);Assert(Total(dropped,InventoryItem.BuildingPlan)==0,"Drop retained the plan");var recovered=await game.ActAsync(CombatIntent.RecoverGold);Assert(Total(await game.InventoryAsync(),InventoryItem.BuildingPlan)==1,"Dropped plan did not recover: "+recovered.Notice);
inventory=await game.InventoryAsync();source=Array.FindIndex(inventory.Slots,s=>s.Item==InventoryItem.BuildingPlan);await game.InventoryAsync(InventoryAction.DropStack,source);var before=await game.InventoryAsync();ui.Open(1);var button=UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single(b=>b.name=="Craft Building Plan - 2 planks 1 stick");Assert(button.onClick.GetPersistentEventCount()==1,"Craft plan button not saved/wired");var scroll=button.GetComponentInParent<ScrollRect>();if(scroll!=null)scroll.verticalNormalizedPosition=0;Canvas.ForceUpdateCanvases();button.onClick.Invoke();await Task.Delay(250);var after=await game.InventoryAsync();Assert(Total(after,InventoryItem.BuildingPlan)==1&&Total(after,InventoryItem.Planks)==Total(before,InventoryItem.Planks)-2&&Total(after,InventoryItem.Sticks)==Total(before,InventoryItem.Sticks)-1,"Craft button did not atomically spend recipe");
ScreenCapture.CaptureScreenshot(Path.GetFullPath("../_codex_build/modular-building14/crafting-plan.png"));await Task.Delay(100);ui.Close();
var result=new{result="PASS",heldPlanInView=true,ladderRise=climb,inventoryInputOwnership=true,deathPickerClosed=true,disconnectPickerClosed=true,dropRecovery=true,savedCraftButton=true};File.WriteAllText("../_codex_build/modular-building14/controls-results.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));return result;
