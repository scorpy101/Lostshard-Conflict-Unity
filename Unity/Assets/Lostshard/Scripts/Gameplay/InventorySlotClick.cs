using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Lostshard.UnityGame
{
    public sealed class InventorySlotClick : MonoBehaviour, IPointerClickHandler
    {
        public Action<PointerEventData.InputButton> Click;
        public void OnPointerClick(PointerEventData eventData) => Click?.Invoke(eventData.button);
    }
}
