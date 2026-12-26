using System;
using System.Collections.Generic;
using UnityEngine;
namespace Lostshard.UnityGame
{
    public sealed class ModularBuildingPresenter:MonoBehaviour
    {
        [SerializeField] ModularBuildingCatalog catalog;
        [SerializeField] LostshardGameplay gameplay;
        [SerializeField] GameplaySession session;
        readonly Dictionary<int,ModularBuildingView> views=new();
        public BuildingModule[] Modules{get;private set;}=Array.Empty<BuildingModule>();
        public LandPlot[] Plots{get;private set;}=Array.Empty<LandPlot>();
        public WorldBlock[] LegacyBlocks{get;private set;}=Array.Empty<WorldBlock>();
        public ModularBuildingCatalog Catalog=>catalog;
        bool polling;float nextRead;long revision;
        void OnEnable(){if(gameplay!=null)gameplay.PlotStateReceived+=ReadPlots;}
        void OnDisable(){if(gameplay!=null)gameplay.PlotStateReceived-=ReadPlots;}
        void ReadPlots(PlotState state){if(state.Plots!=null)Plots=state.Plots;if(state.Blocks!=null)LegacyBlocks=state.Blocks;}
        async void Update()
        {
            if(session==null||!session.Connected){if(Modules.Length>0)Clear();revision=0;return;}
            if(polling||Time.unscaledTime<nextRead)return;polling=true;
            try{Apply(await gameplay.ModulesAsync(BuildAction.ReadModules,default,revision));}
            catch(Exception e){if(this!=null)GetComponent<PlaytestInterface>()?.Notify(e.Message);}
            finally{polling=false;nextRead=Time.unscaledTime+.5f;}
        }
        public void Apply(PlotState state)
        {
            if(this==null||state.Blocks==null)return;
            Modules=ModularBuilding.Decode(state.Blocks);revision=state.Revision;var ids=new HashSet<int>();
            foreach(var m in Modules)
            {
                ids.Add(m.Id);
                if(views.TryGetValue(m.Id,out var view)&&view.Module.Kind==m.Kind&&view.Module.Tier==m.Tier){view.Present(m);continue;}
                if(view!=null)Destroy(view.gameObject);var entry=catalog.Find(m.Kind,m.Tier);if(entry?.prefab==null)continue;
                var go=Instantiate(entry.prefab,transform);go.name=ModularBuilding.Names[(int)m.Kind]+" #"+m.Id;view=go.AddComponent<ModularBuildingView>();views[m.Id]=view;view.Present(m,true);
            }
            foreach(var id in new List<int>(views.Keys))if(!ids.Contains(id)){Destroy(views[id].gameObject);views.Remove(id);}
        }
        void Clear(){foreach(var view in views.Values)if(view!=null)Destroy(view.gameObject);views.Clear();Modules=Array.Empty<BuildingModule>();}
        void OnDestroy()=>Clear();
    }
    public sealed class ModularBuildingView:MonoBehaviour
    {
        public BuildingModule Module{get;private set;}
        Transform left,right;float angle,target;
        public void Present(BuildingModule module,bool immediate=false)
        {
            if(Module!=null&&module.Health<Module.Health)StartCoroutine(HitFlash());
            Module=module;transform.SetPositionAndRotation(new Vector3(module.X,module.Y,module.Z),Quaternion.Euler(0,module.Yaw,0));
            if(left==null){left=transform.Find("Left hinge");right=transform.Find("Right hinge");}
            target=module.Open?90:0;if(immediate){angle=target;Rotate();}
            enabled=left!=null&&Mathf.Abs(angle-target)>.01f;
        }
        void Update(){angle=Mathf.MoveTowards(angle,target,240*Time.deltaTime);Rotate();if(Mathf.Abs(angle-target)<.01f)enabled=false;}
        void Rotate(){if(left!=null)left.localRotation=Quaternion.Euler(0,angle,0);if(right!=null)right.localRotation=Quaternion.Euler(0,-angle,0);}
        System.Collections.IEnumerator HitFlash()
        {
            var renderers=GetComponentsInChildren<Renderer>();var block=new MaterialPropertyBlock();block.SetColor("_BaseColor",new Color(1.6f,1.3f,.8f));foreach(var r in renderers)r.SetPropertyBlock(block);
            yield return new WaitForSeconds(.12f);foreach(var r in renderers)if(r!=null)r.SetPropertyBlock(null);
        }
    }
}
