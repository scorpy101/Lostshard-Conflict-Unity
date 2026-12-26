using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Lostshard.UnityGame;
var ui = UnityEngine.Object.FindFirstObjectByType<PlaytestInterface>();
var w = UnityEngine.Object.FindFirstObjectByType<InventoryWorkspace>(FindObjectsInactive.Include);
async Task Until(Func<bool> condition, string failure)
{
    var deadline = DateTime.UtcNow.AddSeconds(8);
    while (!condition()) { if (DateTime.UtcNow > deadline) throw new Exception(failure); await Task.Delay(40); }
}
await Until(() => ui.Inventory?.Slots != null, "Inventory did not load");
var root = w.transform.Find("Workspace layout");
var views = w.GetComponentsInChildren<InventoryWorkspaceSlot>(true).OrderBy(x => x.Index).ToArray();
var ids = views.Select(x => x.GetInstanceID()).ToArray();
int Count(int i) => ui.Inventory.Slots[i].Count;
int Total() => ui.Inventory.Slots.Sum(x => (int)x.Count);
async Task Click(int index, PointerEventData.InputButton button, Func<bool> expected)
{
    ExecuteEvents.Execute(views[index].gameObject, new PointerEventData(EventSystem.current) { button = button }, ExecuteEvents.pointerClickHandler);
    await Until(expected, "Inventory click did not produce expected state at slot " + index);
}
var total = Total();
if (Count(0) != 64 || Count(27) != 0) throw new Exception("Expected fresh seeded review inventory.");
await Click(0, PointerEventData.InputButton.Left, () => Count(36) == 64 && Count(0) == 0);
await Click(27, PointerEventData.InputButton.Left, () => Count(27) == 64 && Count(36) == 0);
await Click(27, PointerEventData.InputButton.Right, () => Count(27) == 32 && Count(36) == 32);
await Click(28, PointerEventData.InputButton.Right, () => Count(28) == 1 && Count(36) == 31);
await Click(29, PointerEventData.InputButton.Left, () => Count(29) == 31 && Count(36) == 0);
if (Total() != total) throw new Exception("Move/split changed the total item count.");
for (var page = 1; page <= 5; page++)
{
    root.Find("Side tabs").GetChild(page).GetComponent<Button>().onClick.Invoke();
    if (!root.Find("Backpack").gameObject.activeInHierarchy || !views[0].gameObject.activeInHierarchy)
        throw new Exception("Backpack disappeared when switching tabs.");
}
ui.Open(1);
var recipes = root.Find("Right extension/Crafting/Recipes/Viewport/Content");
recipes.Find("Planks/Craft").GetComponent<Button>().onClick.Invoke();
await Until(() => ui.Inventory.Slots.Where(x => x.Item == InventoryItem.Planks).Sum(x => (int)x.Count) == 74, "Craft button did not create four planks.");
if (ui.Inventory.Slots.Where(x => x.Item == InventoryItem.Timber).Sum(x => (int)x.Count) != 19)
    throw new Exception("Craft button did not spend one timber.");
ui.Close(); ui.Open(1);
if (!ids.SequenceEqual(w.GetComponentsInChildren<InventoryWorkspaceSlot>(true).OrderBy(x => x.Index).Select(x => x.GetInstanceID())))
    throw new Exception("Opening inventory rebuilt its authored slots.");
var services = root.Find("Right extension/Services/Service list").GetComponent<ScrollRect>();
ui.Open(4); services.verticalNormalizedPosition = 0; Canvas.ForceUpdateCanvases();
var lastService = services.content.GetChild(services.content.childCount - 1);
if (!RectTransformUtility.RectangleContainsScreenPoint(services.viewport, RectTransformUtility.WorldToScreenPoint(null, lastService.position)))
    throw new Exception("Last service cannot be reached by scrolling.");
ui.Open(1);
await Click(1, PointerEventData.InputButton.Left, () => Count(36) > 0);
var held = Count(36); ui.Close(); ui.Open(1);
if (Count(36) != held) throw new Exception("Closing inventory lost carried items.");
await Click(1, PointerEventData.InputButton.Left, () => Count(36) == 0);
return new { result = "PASS", checks = "actual pointer move / split / single placement, count conservation, all five side tabs, backpack retained, real crafting cost/output, saved scene slots reused, service scrolling, cursor retained across reopen", slots = views.Length };
