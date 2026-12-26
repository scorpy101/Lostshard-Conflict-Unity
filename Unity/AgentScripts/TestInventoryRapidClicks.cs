using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using Lostshard.UnityGame;
var ui = UnityEngine.Object.FindFirstObjectByType<PlaytestInterface>();
var w = UnityEngine.Object.FindFirstObjectByType<InventoryWorkspace>();
var views = w.GetComponentsInChildren<InventoryWorkspaceSlot>().OrderBy(x => x.Index).ToArray();
var quantity = ui.Inventory.Slots[27].Count;
if (quantity == 0 || ui.Inventory.Slots[0].Count != 0 || ui.Inventory.Slots[36].Count != 0) throw new Exception("Unexpected rapid-click fixture.");
var total = ui.Inventory.Slots.Sum(x => (int)x.Count);
foreach (var index in new[] { 27, 0 })
    ExecuteEvents.Execute(views[index].gameObject, new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left }, ExecuteEvents.pointerClickHandler);
var until = DateTime.UtcNow.AddSeconds(8);
while (ui.Inventory.Slots[0].Count != quantity || ui.Inventory.Slots[36].Count != 0)
{
    if (DateTime.UtcNow > until) throw new Exception("Rapid clicks were lost or executed out of order.");
    await Task.Delay(40);
}
if (ui.Inventory.Slots.Sum(x => (int)x.Count) != total) throw new Exception("Rapid click altered total item count.");
ui.Open(1);
Canvas.ForceUpdateCanvases();
var rect = (RectTransform)w.transform.Find("Workspace layout");
var corners = new Vector3[4]; rect.GetWorldCorners(corners);
foreach (var corner in corners)
    if (corner.x < 0 || corner.y < 0 || corner.x > Screen.width || corner.y > Screen.height) throw new Exception("Workspace extends beyond the Game view.");
return new { result = "PASS", checks = "two immediate pointer clicks execute in order without losing or duplicating items; complete workspace fits current screen", quantity };
