using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using Lostshard.UnityGame;
var ui=UnityEngine.Object.FindFirstObjectByType<PlaytestInterface>();var w=UnityEngine.Object.FindFirstObjectByType<InventoryWorkspace>(FindObjectsInactive.Include);var game=UnityEngine.Object.FindFirstObjectByType<LostshardGameplay>();ui.Open(0);
async Task Until(Func<bool> condition,string error){var end=DateTime.UtcNow.AddSeconds(7);while(!condition()){if(DateTime.UtcNow>end)throw new Exception(error);await Task.Delay(30);}}
await Until(()=>ui.Inventory?.Slots!=null,"Inventory missing");var slots=w.GetComponentsInChildren<InventoryWorkspaceSlot>(true).OrderBy(s=>s.Index).ToArray();
int Count(int i)=>ui.Inventory.Slots[i].Count;int Total()=>ui.Inventory.Slots.Sum(s=>(int)s.Count);
string Snapshot()=>string.Join(";",ui.Inventory.Slots.Select(s=>$"{s.Item}:{s.Count}"));
var total=Total();var source=Enumerable.Range(0,27).First(i=>Count(i)>3);var target=Enumerable.Range(27,9).First(i=>Count(i)==0);var amount=Count(source);var item=ui.Inventory.Slots[source].Item;
var original=Snapshot();slots[source].OnPointerClick(new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left});await Task.Delay(120);
if(Snapshot()!=original||Count(36)!=0)throw new Exception("Ordinary click picked up a stack");
var e=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left};
slots[source].OnBeginDrag(e);slots[target].OnPointerEnter(e);await Task.Delay(100);
if(Snapshot()!=original)throw new Exception("Drag changed server inventory before release");
e.pointerCurrentRaycast=new RaycastResult();slots[source].OnEndDrag(e);await Task.Delay(100);if(Snapshot()!=original)throw new Exception("Outside drop did not cancel");
// Repeat over a real background read and release onto a nested slot graphic.
typeof(PlaytestInterface).GetMethod("ReadInventory",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(ui,null);
e.pointerCurrentRaycast=new RaycastResult{gameObject=slots[target].transform.Find("Item icon").gameObject};
slots[source].OnBeginDrag(e);slots[target].OnPointerEnter(e);slots[source].OnEndDrag(e);
await Until(()=>Count(target)==amount&&Count(source)==0&&Count(36)==0,"Backpack-to-hotbar drag failed or stalled");
var target2=Enumerable.Range(27,9).First(i=>Count(i)==0&&i!=target);
e.pointerCurrentRaycast=new RaycastResult{gameObject=slots[target2].gameObject};slots[target].OnBeginDrag(e);slots[target2].OnPointerEnter(e);slots[target].OnEndDrag(e);
await Until(()=>Count(target2)==amount&&Count(target)==0,"Hotbar-to-hotbar drag failed");
var half=(amount+1)/2;var right=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Right,pointerCurrentRaycast=new RaycastResult{gameObject=slots[source].gameObject}};
slots[target2].OnBeginDrag(right);slots[source].OnPointerEnter(right);slots[target2].OnEndDrag(right);await Until(()=>Count(source)==half&&Count(target2)==amount-half,"Right-drag half failed");
var occupied=Enumerable.Range(0,36).First(i=>Count(i)>0&&ui.Inventory.Slots[i].Item!=item);var other=ui.Inventory.Slots[occupied];
e.pointerCurrentRaycast=new RaycastResult{gameObject=slots[occupied].gameObject};slots[source].OnBeginDrag(e);slots[occupied].OnPointerEnter(e);slots[source].OnEndDrag(e);
await Until(()=>ui.Inventory.Slots[source].Item==other.Item&&ui.Inventory.Slots[occupied].Item==item&&Count(36)==0,"Occupied swap was not atomic");
if(Total()!=total)throw new Exception("Drag gestures changed totals");
// Check a stack left on the cursor by the old interface can still be restored by dragging.
await game.InventoryAsync(InventoryAction.LeftClick,source);typeof(PlaytestInterface).GetMethod("ReadInventory",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(ui,null);await Until(()=>Count(36)>0,"Legacy cursor setup missing");
var recovery=Enumerable.Range(0,36).First(i=>Count(i)==0);e.pointerCurrentRaycast=new RaycastResult{gameObject=slots[recovery].gameObject};slots[source].OnBeginDrag(e);slots[recovery].OnPointerEnter(e);slots[source].OnEndDrag(e);
await Until(()=>Count(36)==0&&Count(recovery)==other.Count,"Legacy cursor drag recovery failed");
if(Total()!=total)throw new Exception("Legacy recovery changed totals");
return new{result="PASS",checks="No click pickup, no pre-release mutation, outside cancel, poll overlap, nested graphic target, backpack/hotbar and hotbar/hotbar, half stack, atomic swap, legacy cursor recovery and conservation",total};
