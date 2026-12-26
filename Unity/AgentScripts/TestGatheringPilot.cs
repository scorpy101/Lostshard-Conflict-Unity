using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using Lostshard.UnityGame;
var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();var game=UnityEngine.Object.FindFirstObjectByType<LostshardGameplay>();var ui=UnityEngine.Object.FindFirstObjectByType<PlaytestInterface>();ui.Close();
var player=session.Player;var body=player.GetComponent<CharacterController>();var rig=Camera.main.GetComponent<PlayerCameraRig>();
var flags=BindingFlags.NonPublic|BindingFlags.Instance;
var node=UnityEngine.Object.FindObjectsByType<ResourceNodeView>(FindObjectsSortMode.None).First(n=>n.name=="Stone node 4");
var view=node.transform.Find("Resource visual").gameObject;
void Assert(bool value,string why){if(!value)throw new Exception(why);}
async Task Travel(Vector3 target)
{
 player.enabled=false;while(Vector3.Distance(player.transform.position,target)>1){body.enabled=false;player.transform.position=Vector3.MoveTowards(player.transform.position,target,1);body.enabled=true;await game.RefreshAsync();}
 body.enabled=false;player.transform.position=target;body.enabled=true;await game.RefreshAsync();
}
await Travel(new Vector3(52,(float)WorldTerrain.Height(52,-9)+.04f,-9));player.transform.rotation=Quaternion.identity;
typeof(PlayerCameraRig).GetField("mode",flags).SetValue(rig,0);
var targetHeight=node.transform.position.y+.22f;
typeof(PlayerCameraRig).GetField("pitch",flags).SetValue(rig,Mathf.Atan2(player.transform.position.y+1.38f-targetHeight,2)*Mathf.Rad2Deg);
ui.Select(1);await Task.Delay(180);
Assert(ui.Inventory.Slots[28].Item==InventoryItem.WoodenPick,"Review pick is not in hotbar 2");
Assert((session.State.ExhaustedResources&(1u<<4))==0,"Stone still recovering; retry this probe after the existing 45-second recovery");
var before=session.State.Stone;bool chips=false;
for(int i=0;i<8&&(session.State.ExhaustedResources&(1u<<4))==0;i++)
{
 ui.UseSelected(false);await Task.Delay(570);
 chips|=UnityEngine.Object.FindObjectsByType<GatheringImpactFeedback>(FindObjectsSortMode.None).Length>0;
 await Task.Delay(280);
}
Assert(session.State.Stone>before,"No mining reward");Assert((session.State.ExhaustedResources&(1u<<4))!=0,"No authoritative depletion");Assert(!view.activeSelf,"Depleted visual/collider remains enabled");Assert(chips,"Accepted hit did not emit local chips");
var harvested=session.State.Stone;var repeat=await game.ActAsync(CombatIntent.Harvest,"WoodenPick");Assert(session.State.Stone==harvested,"Depleted node granted a second reward");
Assert(repeat.Notice==CombatNotice.HarvestDepleted,"Repeat hit did not target the depleted resource: "+repeat.Notice);
// Exercise the presentation callback without waiting or modifying authoritative recovery clocks.
var present=typeof(ResourceNodeView).GetMethod("Present",flags);
present.Invoke(node,new object[]{new PresenceState{ExhaustedResources=0}});Assert(view.activeSelf,"Recovery presentation did not restore node");
present.Invoke(node,new object[]{session.State});Assert(!view.activeSelf,"Actual depletion state not restored");
player.enabled=true;
var result=new{result="PASS",stoneBefore=before,stoneAfter=harvested,chips,repeatedHit=repeat.Notice.ToString(),recoveryPresentation=true};
System.IO.File.WriteAllText("../_codex_build/animation-mining-pilot/gathering-results.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));return result;
