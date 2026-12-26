using UnityEngine;

namespace Lostshard.UnityGame
{
    [CreateAssetMenu(menuName = "Lostshard/Inventory item art")]
    public sealed class InventoryItemArt : ScriptableObject
    {
        [SerializeField] private Sprite[] icons;
        public Sprite Icon(InventoryItem item) => icons != null && (int)item < icons.Length ? icons[(int)item] : null;
    }
}
