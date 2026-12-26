using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using Lostshard.UnityGame;
var session=UnityEngine.Object.FindFirstObjectByType<GameplaySession>();var game=UnityEngine.Object.FindFirstObjectByType<LostshardGameplay>();var ui=UnityEngine.Object.FindFirstObjectByType<PlaytestInterface>();ui.Close();
var motor=session.Player;var body=motor.GetComponent<CharacterController>();var rig=Camera.main.GetComponent<PlayerCameraRig>();
var tree=UnityEngine.Object.FindObjectsByType<HarvestableTree>(FindObjectsSortMode.None).Where(t=>!session.State.Trees.TryGetValue((ushort)t.Id,out var bits)||(bits&7)<4).OrderBy(t=>Vector3.Distance(t.transform.position,motor.transform.position)).First();
var target=tree.transform.position-Vector3.forward*1.9f;target.y=(float)WorldTerrain.Height(target.x,target.z)+.04f;
motor.enabled=false;
try
{
 while(Vector3.Distance(motor.transform.position,target)>1){body.enabled=false;motor.transform.position=Vector3.MoveTowards(motor.transform.position,target,1);body.enabled=true;await game.RefreshAsync();}
 body.enabled=false;motor.transform.position=target;body.enabled=true;await game.RefreshAsync();motor.transform.rotation=Quaternion.identity;
 var flags=BindingFlags.NonPublic|BindingFlags.Instance;
 typeof(PlayerCameraRig).GetField("mode",flags).SetValue(rig,0);
 typeof(PlayerCameraRig).GetField("pitch",flags).SetValue(rig,Mathf.Atan2(target.y+1.38f-(tree.transform.position.y+.9f),1.9f)*Mathf.Rad2Deg);
 await game.ActAsync(CombatIntent.CraftWoodenAxe);var pack=await game.InventoryAsync();var slot=Array.FindIndex(pack.Slots,s=>s.Item==InventoryItem.WoodenAxe);if(slot<0)throw new Exception("Review axe could not be crafted");
 await game.InventoryAsync(InventoryAction.SwapHotbar3,slot);
 var until=DateTime.UtcNow.AddSeconds(5);while(ui.Inventory.Slots[29].Item!=InventoryItem.WoodenAxe){if(DateTime.UtcNow>until)throw new Exception("Axe not in hotbar 3");await Task.Delay(40);}
 ui.Select(2);await Task.Delay(150);
 if(!(bool)typeof(PlaytestInterface).GetMethod("AimingAtTree",flags).Invoke(ui,null))throw new Exception("Own capsule or other geometry still masks tree target");
 session.State.Trees.TryGetValue((ushort)tree.Id,out var before);ui.UseSelected(false);await Task.Delay(570);session.State.Trees.TryGetValue((ushort)tree.Id,out var after);
 if(before==after)throw new Exception("Tree primary-use did not change authoritative cuts");
 if(motor.GetComponentInChildren<SkeletonCharacterVisual>().CurrentAction!="Chop")throw new Exception("Tree did not use the axe stroke");
 var chips=UnityEngine.Object.FindObjectsByType<GatheringImpactFeedback>(FindObjectsSortMode.None).Any();if(!chips)throw new Exception("No wood chips");
 ScreenCapture.CaptureScreenshot(System.IO.Path.GetFullPath("../_codex_build/animation-mining-pilot/tree-chop.png"));await Task.Delay(450);
 typeof(PlayerCameraRig).GetField("pitch",flags).SetValue(rig,-60f);await Task.Delay(80);ui.UseSelected(false);await Task.Delay(150);
 if(motor.GetComponentInChildren<SkeletonCharacterVisual>().CurrentAction!="Chop")throw new Exception("Melee axe did not reuse chop");
 var result=new{result="PASS",tree=tree.Id,before,after,chips,sharedMeleeAnimation=true};
 System.IO.File.WriteAllText("../_codex_build/animation-mining-pilot/axe-results.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));return result;
}
finally{motor.enabled=true;}
