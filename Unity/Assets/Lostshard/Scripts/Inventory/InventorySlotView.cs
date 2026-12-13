using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Lostshard.UnityGame
{
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class InventorySlotView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
    {
        [SerializeField] private InventoryHotbar inventory;
        [SerializeField] private Text label;
        [SerializeField, Range(-1, 8)] private int hotbarIndex = -1;
        [SerializeField] private ChestItem backpackItem;
        private CanvasGroup hitArea;

        private ChestItem? Item => hotbarIndex < 0 ? backpackItem : inventory.At(hotbarIndex);

        private void Awake() => hitArea = GetComponent<CanvasGroup>();

        private void OnEnable()
        {
            if (inventory == null)
                return;
            inventory.Changed += Repaint;
            Repaint();
        }

        private void OnDisable()
        {
            if (inventory != null)
                inventory.Changed -= Repaint;
            if (hitArea != null)
                hitArea.blocksRaycasts = true;
        }

        public void OnBeginDrag(PointerEventData data)
        {
            if (inventory == null || Item is not { } item || inventory.Count(item) == 0)
                return;
            hitArea.blocksRaycasts = false;
        }

        public void OnDrag(PointerEventData data) { }

        public void OnEndDrag(PointerEventData data) => hitArea.blocksRaycasts = true;

        public void OnDrop(PointerEventData data)
        {
            if (hotbarIndex < 0 || inventory == null || data.pointerDrag == null ||
                !data.pointerDrag.TryGetComponent<InventorySlotView>(out var source) ||
                source.inventory != inventory || source.Item is not { } item || inventory.Count(item) == 0)
                return;

            if (source.hotbarIndex >= 0)
                inventory.Move(source.hotbarIndex, hotbarIndex);
            else
                inventory.Assign(hotbarIndex, item);
        }

        private void Repaint()
        {
            if (label == null)
                return;
            label.text = Item is { } item && inventory.Count(item) > 0
                ? $"{item}  {inventory.Count(item)}" : "";
        }
    }
}
