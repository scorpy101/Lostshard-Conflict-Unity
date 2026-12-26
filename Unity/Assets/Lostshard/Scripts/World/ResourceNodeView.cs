using UnityEngine;

namespace Lostshard.UnityGame
{
    public sealed class ResourceNodeView : MonoBehaviour
    {
        [SerializeField] private LostshardGameplay gameplay;
        [SerializeField] private int resourceIndex;
        [SerializeField] private string displayName;
        [SerializeField] private GameObject visual;
        public string DisplayName => displayName;
        public int ResourceIndex => resourceIndex;
        public void Configure(LostshardGameplay source,int index,string kind,GameObject model)
        {
            if(gameplay!=null)gameplay.PresenceReceived-=Present;
            gameplay=source;resourceIndex=index;displayName=kind;visual=model;
            if(isActiveAndEnabled&&gameplay!=null){gameplay.PresenceReceived+=Present;var session=gameplay.GetComponent<GameplaySession>();if(session!=null&&session.State!=null)Present(session.State);}
        }
        private void OnEnable(){if(gameplay!=null)gameplay.PresenceReceived+=Present;}
        private void OnDisable(){if(gameplay!=null)gameplay.PresenceReceived-=Present;}
        private void Present(PresenceState state){if(visual!=null)visual.SetActive(resourceIndex<32?(state.ExhaustedResources & (1u<<resourceIndex))==0:!state.ExhaustedRocks.Contains(resourceIndex));}
    }
}
