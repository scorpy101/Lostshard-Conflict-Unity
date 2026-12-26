using System;
using UnityEngine;
namespace Lostshard.UnityGame
{
    [CreateAssetMenu(menuName="Lostshard/Modular building catalog")]
    public sealed class ModularBuildingCatalog:ScriptableObject
    {
        [Serializable]public sealed class Entry
        {
            public BuildingKind kind;public BuildingTier tier;public GameObject prefab;public Sprite icon;
        }
        public Entry[] entries;
        public Material validPreview,invalidPreview;
        public GameObject buildingPlan;
        public Sprite planIcon;
        public Entry Find(BuildingKind kind,BuildingTier tier){if(entries!=null)foreach(var entry in entries)if(entry.kind==kind&&entry.tier==tier)return entry;return null;}
    }
}
