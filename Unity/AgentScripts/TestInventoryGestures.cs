using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Lostshard.UnityGame;
var ui=UnityEngine.Object.FindFirstObjectByType<PlaytestInterface>();
var w=UnityEngine.Object.FindFirstObjectByType<InventoryWorkspace>(FindObjectsInactive.Include);
ui.Open(1);
async Task Until(Func<bool> condition,string error)
{var end=DateTime.UtcNow.AddSeconds(8);while(!condition()){if(DateTime.UtcNow>end)throw new Exception(error);await Task.Delay(40);}}
await Until(()=>ui.Inventory?.Slots!=null,"Inventory missing");
var slots=w.GetComponentsInChildren<InventoryWorkspaceSlot>(true).OrderBy(x=>x.Index).ToArray();
int Count(int i)=>ui.Inventory.Slots[i].Count;
int Total()=>ui.Inventory.Slots.Sum(x=>(int)x.Count);
var total=Total();
var keyboard=InputSystem.AddDevice<Keyboard>("InventoryGestureReview");
try
{
    InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.LeftShift));await Task.Delay(80);
    ExecuteEvents.Execute(slots[0].gameObject,new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left},ExecuteEvents.pointerClickHandler);
    await Until(()=>Count(27)==64 && Count(0)==0,"Shift-click did not transfer backpack stack to hotbar");
    ExecuteEvents.Execute(slots[27].gameObject,new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left},ExecuteEvents.pointerClickHandler);
    await Until(()=>Count(27)==0 && Count(0)==6 && Count(1)==64,"Shift transfer did not merge before filling empty slots");
    InputSystem.QueueStateEvent(keyboard,new KeyboardState());await Task.Delay(80);
    slots[2].OnPointerEnter(new PointerEventData(EventSystem.current));
    InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Digit3));
    await Until(()=>ui.Inventory.Slots[29].Item==InventoryItem.Timber && Count(29)==20,"Hovered-slot number-key swap failed");
    InputSystem.QueueStateEvent(keyboard,new KeyboardState());await Task.Delay(80);
    var targets=Enumerable.Range(0,27).Where(i=>Count(i)==0 && i!=0).Take(3).ToArray();
    var drag=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left};
    slots[0].OnBeginDrag(drag);foreach(var target in targets)slots[target].OnPointerEnter(drag);slots[0].OnEndDrag(drag);
    await Until(()=>targets.All(i=>Count(i)==2) && Count(36)==0,"Left drag did not distribute six items evenly");
    var rightTargets=Enumerable.Range(0,27).Where(i=>Count(i)==0 && i!=1).Take(2).ToArray();
    var right=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Right};
    slots[1].OnBeginDrag(right);foreach(var target in rightTargets)slots[target].OnPointerEnter(right);slots[1].OnEndDrag(right);
    await Until(()=>rightTargets.All(i=>Count(i)==1) && Count(36)==30 && Count(1)==32,"Right drag did not place one per slot");
    if(Total()!=total)throw new Exception("Gesture sequence changed item totals");
    var empty=Enumerable.Range(0,27).First(i=>Count(i)==0);
    slots[empty].OnPointerClick(new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left});
    await Until(()=>Count(36)==0 && Count(empty)==30,"Carried remainder could not be placed");
    if(w.Icon(InventoryItem.Planks)==null || slots[empty].transform.Find("Item icon").GetComponent<UnityEngine.UI.Image>().sprite==null)
        throw new Exception("Item artwork not bound");
    ui.Open(5);Canvas.ForceUpdateCanvases();
    var data=new UnityEditor.SerializedObject(w);
    if(data.FindProperty("skillValues").arraySize!=10)throw new Exception("Expected ten skill rows");
    ui.Open(1);
    return new {result="PASS",checks="Shift transfer and merge, number-key swap, left/right drag distribution, item conservation, carried remainder, item artwork, ten skills",total};
}
finally{InputSystem.RemoveDevice(keyboard);}
