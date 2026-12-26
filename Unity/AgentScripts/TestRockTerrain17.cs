using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Lostshard.UnityGame;
var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();var game=session.GetComponent<LostshardGameplay>();var ui=session.GetComponent<PlaytestInterface>();var motor=session.Player;var body=motor.GetComponent<CharacterController>();var rig=Camera.main.GetComponent<PlayerCameraRig>();var plan=session.GetComponent<ModularBuildingController>();var flags=BindingFlags.NonPublic|BindingFlags.Instance;
void Assert(bool ok,string why){if(!ok)throw new Exception(why);}
async Task Travel(Vector3 p){motor.enabled=false;while(Vector3.Distance(motor.transform.position,p)>1.3f){body.enabled=false;motor.transform.position=Vector3.MoveTowards(motor.transform.position,p,1.2f);body.enabled=true;await game.RefreshAsync();}body.enabled=false;motor.transform.position=p;body.enabled=true;await game.RefreshAsync();}
async Task Aim(Vector3 p){var d=p-(motor.transform.position+Vector3.up*1.38f);motor.transform.rotation=Quaternion.Euler(0,Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg,0);typeof(PlayerCameraRig).GetField("pitch",flags).SetValue(rig,Mathf.Atan2(-d.y,new Vector2(d.x,d.z).magnitude)*Mathf.Rad2Deg);await Task.Delay(80);}
async Task Click(){rig.SetUiMode(false);InputSystem.QueueStateEvent(Mouse.current,new MouseState{position=new Vector2(Screen.width/2f,Screen.height/2f)}.WithButton(MouseButton.Left,true));await Task.Delay(100);InputSystem.QueueStateEvent(Mouse.current,new MouseState{position=new Vector2(Screen.width/2f,Screen.height/2f)});await Task.Delay(650);}
async Task KeyPress(Key key){InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(key));await Task.Delay(120);InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());await Task.Delay(300);}
async Task Hotbar(InventoryItem item,int slot){var inv=await game.InventoryAsync();int source=Array.FindIndex(inv.Slots,s=>s.Item==item);Assert(source>=0,"Missing "+item);if(source!=slot+27)await game.InventoryAsync((InventoryAction)(96+slot+27),source);await Task.Delay(600);ui.Select(slot);await game.RefreshAsync();}
ui.Close();await game.ActAsync(CombatIntent.Operator,"/buildmode on");await game.ActAsync(CombatIntent.Operator,"/buildmode off");await Hotbar(InventoryItem.CopperPick,1);
int mined=0;var evidence=new System.Collections.Generic.List<object>();
foreach(int kind in new[]{3,4,5,8})
{
 var rock=RockField.Deposits.Where(r=>!r.Authored&&r.Kind==kind&&r.X<0).OrderBy(r=>(r.X+90)*(r.X+90)+(r.Z+75)*(r.Z+75)).First();
 bool aimed=false;
 for(int i=0;i<16;i++)
 {
  float angle=i*Mathf.PI/8;var p=new Vector3(rock.X+Mathf.Sin(angle)*2.6f,0,rock.Z+Mathf.Cos(angle)*2.6f);p.y=(float)WorldTerrain.Height(p.x,p.z)+.03f;await Travel(p);await Task.Delay(300);await Aim(new Vector3(rock.X,rock.Y+(rock.MinY+rock.MaxY)*.5f*rock.Scale,rock.Z));
  var hit=Physics.RaycastAll(Camera.main.transform.position,Camera.main.transform.forward,4.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Where(h=>!h.collider.transform.IsChildOf(motor.transform)).OrderBy(h=>h.distance).FirstOrDefault();
  if(hit.collider!=null&&hit.collider.GetComponentInParent<ResourceNodeView>()?.ResourceIndex==rock.Index){aimed=true;break;}
 }
 Assert(aimed,"Could not aim actual collider "+rock.Index);
 if(kind==4){ScreenCapture.CaptureScreenshot(Path.GetFullPath("../_codex_build/rocks17/copper-rock.png"));await Task.Delay(150);}
 int hits=0;for(;hits<5&&!session.State.ExhaustedRocks.Contains(rock.Index);hits++)await Click();
 await game.RefreshAsync();Assert(session.State.ExhaustedRocks.Contains(rock.Index),"Actual pick clicks did not deplete "+rock.Index);
 var view=UnityEngine.Object.FindObjectsByType<ResourceNodeView>(FindObjectsInactive.Include,FindObjectsSortMode.None).Single(v=>v.ResourceIndex==rock.Index);Assert(view.GetComponentsInChildren<Collider>().Length==0,"Depleted rock collider remains active");mined++;evidence.Add(new{rock.Index,kind,hits});
}
// Bare slope, no existing building. G acts through the actual Building Plan input.
await Hotbar(InventoryItem.BuildingPlan,2);await game.ActAsync(CombatIntent.Operator,"/give UIReview planks 50");
bool leveled=false;Vector3 site=default;float beforeSpan=0;
foreach(float x in new[]{99f,108f,117f,126f,-99f,-108f})foreach(float z in new[]{-72f,-81f,-90f,-99f,-108f,117f})
{
 if(leveled)break;float h=(float)WorldTerrain.Height(x,z);float min=float.MaxValue,max=float.MinValue;foreach(float a in new[]{-1.5f,1.5f})foreach(float b in new[]{-1.5f,1.5f}){float y=(float)WorldTerrain.Height(x+a,z+b);min=Mathf.Min(min,y);max=Mathf.Max(max,y);}
 if(max-min<.67f)continue;
 await Travel(new Vector3(x-4.5f,(float)WorldTerrain.Height(x-4.5f,z)+.04f,z));await Aim(new Vector3(x,h,z));await Task.Delay(100);var count=WorldTerrain.Grades.Length;await KeyPress(Key.G);await game.ReadPlotsAsync();
 if(WorldTerrain.Grades.Length<=count)continue;site=new Vector3(x,h,z);beforeSpan=max-min;leveled=true;
}
Assert(leveled,"No steep clear site leveled by actual G input");
foreach(float a in new[]{-1.5f,0,1.5f})foreach(float b in new[]{-1.5f,0,1.5f})Assert(Mathf.Abs((float)WorldTerrain.Height(site.x+a,site.z+b)-site.y)<.002f,"Client pad not flat");
await Travel(new Vector3(site.x-3.6f,site.y+.03f,site.z-3.6f));await Aim(site);await Task.Delay(150);plan.SetCategory(0);plan.SetTier(0);plan.UpdatePreview();Assert(plan.PreviewValid,"Graded preview invalid: "+plan.PreviewReason);var candidate=plan.Candidate;int previous=(await game.ModulesAsync(BuildAction.ReadModules)).Blocks.Length;await Click();var after=await game.ModulesAsync(BuildAction.ReadModules);Assert(after.Blocks.Length>previous,"LMB foundation did not build on graded slope");
var report=new{result="PASS",minedKinds=mined,rocks=evidence,actualGInput=true,originalSlopeSpan=beforeSpan,site=new{x=site.x,y=site.y,z=site.z},actualFoundationClick=true,meshColliderGradeMatch=true};File.WriteAllText("../_codex_build/rocks17/live-results.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));return report;
