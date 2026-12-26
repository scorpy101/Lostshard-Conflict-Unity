using System.Collections.Generic;
using UnityEngine;

namespace Lostshard.UnityGame
{
    public sealed class RockFieldPresenter : MonoBehaviour
    {
        [SerializeField] private GameObject[] variants;
        [SerializeField] private Transform player;
        [SerializeField] private LostshardGameplay gameplay;
        private readonly Dictionary<int,GameObject> visible=new();
        private float next;
        public void Configure(GameObject[] prefabs,Transform target,LostshardGameplay source){variants=prefabs;player=target;gameplay=source;}
        private void Update()
        {
            if(player==null||gameplay==null||Time.time<next)return;next=Time.time+.25f;
            foreach(var rock in RockField.Deposits)
            {
                if(rock.Authored)continue;
                bool nearby=Mathf.Abs(rock.X-player.position.x)<70&&Mathf.Abs(rock.Z-player.position.z)<70;
                if(!nearby){if(visible.TryGetValue(rock.Index,out var old)){Destroy(old);visible.Remove(rock.Index);}continue;}
                if(visible.ContainsKey(rock.Index))continue;
                var root=new GameObject("Mineable "+KindName(rock.Kind)+" "+rock.Index);root.transform.SetParent(transform,false);
                root.transform.position=new Vector3(rock.X,rock.Y,rock.Z);root.transform.rotation=Quaternion.Euler(0,rock.Yaw,0);root.transform.localScale=Vector3.one*rock.Scale;
                var model=Instantiate(variants[rock.Variant],root.transform,false);
                root.AddComponent<ResourceNodeView>().Configure(gameplay,rock.Index,KindName(rock.Kind),model);
                visible.Add(rock.Index,root);
            }
        }
        public static string KindName(int kind)=>kind==1?"LooseStone":kind==3?"Stone":kind==4?"Copper":kind==5?"Iron":kind==6?"Clay":kind==8?"Coal":"Stone";
    }
}
