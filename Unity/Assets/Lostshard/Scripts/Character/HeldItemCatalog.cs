using System;
using UnityEngine;

namespace Lostshard.UnityGame
{
    [CreateAssetMenu(menuName="Lostshard/Held item catalog")]
    public sealed class HeldItemCatalog : ScriptableObject
    {
        [Serializable] public sealed class Entry
        {
            public EquipmentLook item;
            public GameObject prefab;
        }
        public Entry[] entries;
        public GameObject Find(EquipmentLook item)
        {
            if(entries!=null)foreach(var entry in entries)if(entry.item==item)return entry.prefab;
            return null;
        }
    }
}
