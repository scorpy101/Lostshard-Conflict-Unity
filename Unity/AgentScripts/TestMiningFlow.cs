using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using Lostshard.UnityGame;
var player=UnityEngine.Object.FindFirstObjectByType<PlayerMotor>();player.enabled=false;var body=player.GetComponent<CharacterController>();
var game=UnityEngine.Object.FindFirstObjectByType<LostshardGameplay>();var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();
var ui=UnityEngine.Object.FindFirstObjectByType<PlaytestInterface>();ui.Close();
async Task Travel(Vector3 destination)
{
    while(Vector3.Distance(player.transform.position,destination)>1){body.enabled=false;player.transform.position=Vector3.MoveTowards(player.transform.position,destination,1);body.enabled=true;await game.RefreshAsync();}
    body.enabled=false;player.transform.position=destination;body.enabled=true;await game.RefreshAsync();
}
await game.ActAsync(CombatIntent.CraftWoodenPick);
var pack=await game.InventoryAsync();var slot=Array.FindIndex(pack.Slots,s=>s.Item==InventoryItem.WoodenPick);
if(slot<0)throw new Exception("Could not craft wooden pick from review supplies");
await game.InventoryAsync(InventoryAction.SwapHotbar2,slot);
var end=DateTime.UtcNow.AddSeconds(8);
while(ui.Inventory.Slots[28].Item!=InventoryItem.WoodenPick){if(DateTime.UtcNow>end)throw new Exception("Crafted pick did not reach hotbar");await Task.Delay(40);}
ui.Select(1);
const float nx=52,nz=-7;
var pos=new Vector3(nx,(float)WorldTerrain.Height(nx,nz-1.8)+.04f,nz-1.8f);await Travel(pos);
player.transform.rotation=Quaternion.identity;
var rig=Camera.main.GetComponent<PlayerCameraRig>();rig.enabled=true;
var targetHeight=(float)WorldTerrain.Height(nx,nz)+.65f;
var pitch=Mathf.Atan2(player.transform.position.y+1.38f-targetHeight,1.8f)*Mathf.Rad2Deg;
typeof(PlayerCameraRig).GetField("pitch",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(rig,pitch);
var stone=session.State.Stone;
for(var i=0;i<6 && (session.State.ExhaustedResources&(1u<<4))==0;i++){await Task.Delay(80);ui.UseSelected(false);await Task.Delay(500);}
if(session.State.Stone<=stone || (session.State.ExhaustedResources&(1u<<4))==0)throw new Exception("Primary-use mining did not award stone and exhaust visible node");
var view=UnityEngine.Object.FindObjectsByType<ResourceNodeView>(FindObjectsSortMode.None).First(v=>v.name=="Stone node 4");
if(view.transform.Find("Resource visual").gameObject.activeSelf)throw new Exception("Exhausted node remains visible/collidable");
typeof(PlayerCameraRig).GetField("pitch",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(rig,0f);
return new {result="PASS",checks="craft and equip pick, aim at authored resource, primary-use mining awards stone, server depletion hides node",stone=session.State.Stone,miningLevel=session.State.Mining*5};
