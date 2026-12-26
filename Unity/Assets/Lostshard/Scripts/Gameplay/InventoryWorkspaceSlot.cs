using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Lostshard.UnityGame
{
    public sealed class InventoryWorkspaceSlot : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler,
        IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField, Range(0, 35)] private int index;
        [SerializeField] private Text itemLabel, countLabel;
        [SerializeField] private Image highlight;
        [SerializeField] private Image itemIcon;
        private InventoryWorkspace workspace;
        private InventorySlot stack;
        public int Index => index;
        public void Bind(InventoryWorkspace value) => workspace = value;
        public void Present(InventorySlot value)
        {
            stack = value;
            var sprite = workspace != null ? workspace.Icon(stack.Item) : null;
            if (itemIcon != null) { itemIcon.sprite = sprite; itemIcon.enabled = stack.Count > 0 && sprite != null; }
            itemLabel.text = stack.Count > 0 && sprite == null ? PlaytestInterface.ItemName(stack.Item) : "";
            countLabel.text = stack.Count > 1 ? stack.Count.ToString() : "";
        }
        public void OnPointerClick(PointerEventData eventData) => workspace?.Click(index, eventData.button);
        public void OnBeginDrag(PointerEventData eventData) { eventData.eligibleForClick = false; workspace?.BeginDrag(index, eventData.button); }
        public void OnDrag(PointerEventData eventData) { }
        public void OnEndDrag(PointerEventData eventData)
        {
            var target = eventData.pointerCurrentRaycast.gameObject;
            var slot = target != null ? target.GetComponentInParent<InventoryWorkspaceSlot>() : null;
            workspace?.EndDrag(slot != null ? slot.Index : -1);
        }
        public void OnPointerEnter(PointerEventData eventData)
        {
            highlight.enabled = true;
            workspace?.Hover(index, stack);
        }
        public void OnPointerExit(PointerEventData eventData)
        {
            highlight.enabled = false;
            workspace?.Leave(index);
        }
        private void OnDisable() { if (highlight != null) highlight.enabled = false; }
    }
}
