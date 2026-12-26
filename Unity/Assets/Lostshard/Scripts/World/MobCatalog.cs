using UnityEngine;
namespace Lostshard.UnityGame
{
    [CreateAssetMenu(menuName="Lostshard/Mob catalog")]
    public sealed class MobCatalog:ScriptableObject
    {
        [System.Serializable]public sealed class Entry{public string name;public GameObject prefab;}
        public Entry[] creatures=new Entry[5];
        public GameObject Prefab(byte kind)=>kind<creatures.Length?creatures[kind]?.prefab:null;
    }
}
