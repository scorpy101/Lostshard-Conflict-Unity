using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Lostshard.UnityGame;
var ui=UnityEngine.Object.FindFirstObjectByType<PlaytestInterface>();
var w=UnityEngine.Object.FindFirstObjectByType<InventoryWorkspace>(FindObjectsInactive.Include);
var game=UnityEngine.Object.FindFirstObjectByType<LostshardGameplay>();
ui.Open(0);
async Task Until(Func<bool> condition,string error)
{var end=DateTime.UtcNow.AddSeconds(8);while(!condition()){if(DateTime.UtcNow>end)throw new Exception(error);await Task.Delay(30);}}
await Until(()=>ui.Inventory?.Slots!=null && ui.Inventory.Slots.Any(s=>s.Count>3),"Inventory not loaded or no review supplies");
var slots=w.GetComponentsInChildren<InventoryWorkspaceSlot>(true).OrderBy(x=>x.Index).ToArray();
int Count(int i)=>ui.Inventory.Slots[i].Count;
int Total()=>ui.Inventory.Slots.Sum(s=>(int)s.Count);
if(Count(36)>0){var vacant=Enumerable.Range(0,36).First(i=>Count(i)==0);slots[vacant].OnPointerClick(new PointerEventData(EventSystem.current));await Until(()=>Count(36)==0,"Could not park carried stack");}
var source=Enumerable.Range(0,36).First(i=>Count(i)>3);
var target=Enumerable.Range(27,9).First(i=>Count(i)==0);
var crossed=Enumerable.Range(0,27).First(i=>i!=source&&Count(i)==0);
var total=Total();var heldCount=Count(source);var item=ui.Inventory.Slots[source].Item;
// Force a real background read to overlap the pointer gesture.
typeof(PlaytestInterface).GetMethod("ReadInventory",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(ui,null);
var drag=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left,pointerCurrentRaycast=new RaycastResult{gameObject=slots[target].gameObject}};
slots[source].OnBeginDrag(drag);slots[crossed].OnPointerEnter(drag);slots[target].OnPointerEnter(drag);slots[source].OnEndDrag(drag);
await Until(()=>Count(target)==heldCount&&Count(source)==0&&Count(36)==0,"Direct hotbar drag stalled or split unexpectedly");
if(Count(crossed)!=0||Total()!=total)throw new Exception("Crossed-slot mutation or item loss");
// Dropping on a different item should swap it onto the cursor.
var occupied=Enumerable.Range(0,36).First(i=>Count(i)>0&&ui.Inventory.Slots[i].Item!=item);
var swappedItem=ui.Inventory.Slots[occupied].Item;var swappedCount=Count(occupied);
drag.pointerCurrentRaycast=new RaycastResult{gameObject=slots[occupied].gameObject};
slots[target].OnBeginDrag(drag);slots[occupied].OnPointerEnter(drag);slots[target].OnEndDrag(drag);
await Until(()=>ui.Inventory.Slots[occupied].Item==item&&ui.Inventory.Slots[36].Item==swappedItem,"Drag onto occupied slot did not swap");
slots[target].OnPointerClick(new PointerEventData(EventSystem.current));await Until(()=>Count(36)==0&&Count(target)==swappedCount,"Swapped cursor stack could not be placed");
// Painting remains available when starting with a carried stack.
slots[occupied].OnPointerClick(new PointerEventData(EventSystem.current));await Until(()=>Count(36)==heldCount,"Paint pickup failed");
var paintTargets=Enumerable.Range(0,27).Where(i=>Count(i)==0&&i!=occupied).Take(2).ToArray();
slots[paintTargets[0]].OnBeginDrag(drag);slots[paintTargets[1]].OnPointerEnter(drag);slots[paintTargets[0]].OnEndDrag(drag);
var each=heldCount/2;
await Until(()=>paintTargets.All(i=>Count(i)==each),"Carried-stack painting failed");
if(Count(36)>0){slots[occupied].OnPointerClick(new PointerEventData(EventSystem.current));await Until(()=>Count(36)==0,"Could not park remainder");}
if(Total()!=total)throw new Exception("Inventory conservation failed");
// Actual public chat through the server, then observe a second registered client.
ui.Close();var chat=UnityEngine.Object.FindFirstObjectByType<GameplayUIController>();
var data=new UnityEditor.SerializedObject(chat);var input=(InputField)data.FindProperty("chatInput").objectReferenceValue;var output=(Text)data.FindProperty("chatHistory").objectReferenceValue;
var first="Order review "+DateTime.UtcNow.ToString("HHmmss");chat.OpenChat();input.text=first;chat.SubmitChat();
await Until(()=>output.text.Contains(first),"Server chat did not reach HUD");
var probe=new GameObject("Temporary second chat client");var remote=probe.AddComponent<LostshardGameplay>();remote.Configure(UnityEngine.Object.FindFirstObjectByType<PlayerMotor>().transform);
try
{
 await remote.RegisterAsync(new Guid("d7b1f3c6-c11a-4efe-b3c8-83a85bb31111"),"ChatReview");
 await Task.Delay(850);
 var second="Literal <b>chat</b>";var reply=await remote.ExchangeClanAsync(ClanSocialAction.SpeakPublic,second);
 if(reply.Result!=ClanSocialResult.Sent)throw new Exception("Second client send failed: "+reply.Result);
 await Until(()=>output.text.Contains(second),"Other player's chat did not reach HUD");
 if(output.supportRichText)throw new Exception("Player-controlled rich text must remain literal");
}
finally{UnityEngine.Object.Destroy(probe);}
chat.OpenChat();Canvas.ForceUpdateCanvases();
return new{result="PASS",checks="Direct hotbar drag across slots, poll/drag overlap, occupied-slot swap, carried-stack painting, item conservation, server-confirmed chat, second-client chat, literal markup",total,chatText=output.text};
