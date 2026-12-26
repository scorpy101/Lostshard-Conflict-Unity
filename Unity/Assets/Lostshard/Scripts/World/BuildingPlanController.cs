using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
namespace Lostshard.UnityGame
{
    [DefaultExecutionOrder(50)]
    public sealed class BuildingPlanController:MonoBehaviour
    {
        [SerializeField] GameplaySession session;
        [SerializeField] LostshardGameplay gameplay;
        [SerializeField] PlaytestInterface ui;
        [SerializeField] PlayerCameraRig cameraRig;
        [SerializeField] Camera aim;
        [SerializeField] ConstructionPalette palette;
        [SerializeField] GameObject menu;
        [SerializeField] Text guidance;
        readonly Dictionary<Vector3Int,int> occupied=new();LandPlot[] plots=Array.Empty<LandPlot>();
        GameObject ghost;WorldBlock origin;WorldBlock[] cells=Array.Empty<WorldBlock>();int piece,rotation,material;bool active,busy,valid;string reason="";Vector3Int previous=new(int.MinValue,0,0);int previousCode=-1;
        public static BuildingPlanController Instance{get;private set;}
        public bool PlanActive=>active;
        public bool MenuOpen=>menu!=null&&menu.activeSelf;
        public bool PreviewValid=>valid;
        public WorldBlock PreviewOrigin=>origin;
        public string PreviewReason=>reason;
        void Awake(){Instance=this;if(menu!=null)menu.SetActive(false);}
        void OnEnable(){if(gameplay!=null)gameplay.PlotStateReceived+=Read;}
        void OnDisable(){if(gameplay!=null)gameplay.PlotStateReceived-=Read;}
        void OnDestroy(){if(Instance==this)Instance=null;if(ghost!=null)Destroy(ghost);}
        void Read(PlotState state)
        {
            if(state.Blocks!=null){occupied.Clear();foreach(var b in state.Blocks)occupied[new Vector3Int(b.X,b.Y,b.Z)]=b.Material;}
            if(state.Plots!=null)plots=state.Plots;
        }
        public void BeginFor(InventoryItem item)
        {
            material=item==InventoryItem.StoneBlocks?1:item==InventoryItem.Terracotta?2:0;
            piece=item==InventoryItem.Doors?BuildingPlan.Door:item==InventoryItem.GlassBlocks?BuildingPlan.Window:BuildingPlan.Foundation;
            active=true;previousCode=-1;ui.Notify("Building plan · B choose a piece · R rotate · Left click place · Right click remove · Escape exit");
        }
        public void Choose(int value){piece=Mathf.Clamp(value,0,7);active=true;previousCode=-1;menu.SetActive(false);cameraRig.SetUiMode(false);}
        public void SetMaterial(int value){material=Mathf.Clamp(value,0,2);previousCode=-1;}
        public void Stop(){active=false;if(menu!=null)menu.SetActive(false);if(ghost!=null)ghost.SetActive(false);if(guidance!=null)guidance.gameObject.SetActive(false);cameraRig.SetUiMode(false);ui.RestoreHeldSelection();}
        void Update()
        {
            if(session==null||!session.Connected){if(ghost!=null)ghost.SetActive(false);return;}
            var keys=Keyboard.current;if(keys==null)return;
            if(keys.bKey.wasPressedThisFrame&&active&&!ui.IsOpen){menu.SetActive(!MenuOpen);cameraRig.SetUiMode(MenuOpen);}
            if(MenuOpen){if(keys.escapeKey.wasPressedThisFrame){menu.SetActive(false);cameraRig.SetUiMode(false);}return;}
            if(!active||ui.IsOpen){if(ghost!=null)ghost.SetActive(false);if(guidance!=null)guidance.gameObject.SetActive(false);return;}
            if(keys.escapeKey.wasPressedThisFrame){Stop();return;}
            session.SetHeldItem(EquipmentLook.Planks);
            if(keys.rKey.wasPressedThisFrame){rotation=(rotation+1)%4;previousCode=-1;}
            if(!AimTargeting.TryHit(aim,session.Player.transform,5.5f,out var hit)){if(ghost!=null)ghost.SetActive(false);return;}
            var point=hit.point+hit.normal*.025f;float size=WorldBlock.CellSize;
            int x=Mathf.FloorToInt(point.x/(size*3))*3,z=Mathf.FloorToInt(point.z/(size*3))*3;
            int y=Mathf.RoundToInt(point.y/size);
            var support=hit.collider.GetComponentInParent<PlacedBuildCell>();
            if(piece==BuildingPlan.Foundation){y=support!=null&&Mathf.Abs(hit.normal.y)<.5f?support.Block.Y:Mathf.FloorToInt(hit.point.y/size);}
            origin=new WorldBlock{X=x,Y=y,Z=z,Material=BuildingPlan.Encode(piece,rotation,material)};cells=BuildingPlan.Cells(origin);
            valid=Validate(out reason);var key=new Vector3Int(x,y,z);
            if(ghost==null||key!=previous||origin.Material!=previousCode)
            {
                if(ghost!=null)Destroy(ghost);ghost=new GameObject("Building plan preview");
                foreach(var cell in cells){var model=ConstructionModels.Create(cell,ghost.transform,palette,valid?palette.validPreview:palette.blockedPreview,false);foreach(var t in model.GetComponentsInChildren<Transform>(true))t.gameObject.layer=2;}
                previous=key;previousCode=origin.Material;
            }
            ghost.SetActive(true);foreach(var renderer in ghost.GetComponentsInChildren<Renderer>())renderer.sharedMaterial=valid?palette.validPreview:palette.blockedPreview;
            if(guidance!=null){guidance.gameObject.SetActive(true);guidance.text=BuildingPlan.Names[piece]+" · "+CostText()+"\n"+(valid?"Left click place · R rotate · B change piece":reason);}
        }
        string CostText()=>piece==BuildingPlan.Door?"1 crafted door":cells.Count(c=>BuildingPlan.IsWindow(c.Material))>0?(cells.Length-2)+" blocks + 2 glass":cells.Length+" "+(piece==BuildingPlan.Roof||piece==BuildingPlan.Stairs?"planks":material==1?"stone blocks":material==2?"terracotta":"planks");
        bool Validate(out string why)
        {
            why="";var state=session.State;if(state==null){why="Waiting for world";return false;}
            var boundary=GetComponent<PlotBoundaryNotifications>();
            bool supported=false;var own=PublicIdentity(gameplay.ProfileIdentity);
            foreach(var c in cells)
            {
                var center=(new Vector3(c.X,c.Y,c.Z)+Vector3.one*.5f)*WorldBlock.CellSize;
                if(Vector3.Distance(center,aim.transform.position)>6.1f){why="Out of reach";return false;}
                if(occupied.ContainsKey(new Vector3Int(c.X,c.Y,c.Z))){why="Overlaps an existing piece";return false;}
                if(boundary!=null){var name=boundary.AreaAt(center);if(name=="Order"||name=="Chaos"){why="Protected town";return false;}}
                if(plots.Any(p=>Mathf.Abs(c.X-p.X)<=LandPlot.Radius&&Mathf.Abs(c.Z-p.Z)<=LandPlot.Radius&&p.Owner!=own&&p.TrustedBuilder!=own)){why="Protected plot";return false;}
                var actor=session.Player.transform.position;
                if(Mathf.Abs(center.x-actor.x)<.375f+.23f&&Mathf.Abs(center.z-actor.z)<.375f+.23f&&actor.y+1.45f>center.y-.375f&&actor.y<center.y+.375f){why="Move clear of the preview";return false;}
                var ground=(float)WorldTerrain.Height(center.x,center.z);
                if((c.Y+1)*WorldBlock.CellSize<=ground){why="Below the ground";return false;}
                if(c.Y*WorldBlock.CellSize-ground<=.78f)supported=true;
                foreach(var delta in new[]{Vector3Int.up,Vector3Int.down,Vector3Int.left,Vector3Int.right,new Vector3Int(0,0,1),new Vector3Int(0,0,-1)})if(occupied.TryGetValue(new Vector3Int(c.X,c.Y,c.Z)+delta,out var m)&&!ConstructionModels.IsOpen(m))supported=true;
            }
            if(!supported){why="Needs ground or an adjoining piece";return false;}
            if(state.Creative)return true;
            if(piece==BuildingPlan.Door){if(state.Doors<1){why="Craft a door first";return false;}return true;}
            int glass=cells.Count(c=>BuildingPlan.IsWindow(c.Material)),count=cells.Length-glass;int available=piece==BuildingPlan.Roof||piece==BuildingPlan.Stairs?state.Planks:material==1?state.StoneBlocks:material==2?ui.Inventory?.Slots.Where(s=>s.Item==InventoryItem.Terracotta).Sum(s=>s.Count)??0:state.Planks;
            if(available<count||state.GlassBlocks<glass){why="Not enough materials · "+CostText();return false;}return true;
        }
        static Guid PublicIdentity(Guid secret){using var hash=System.Security.Cryptography.SHA256.Create();var bytes=hash.ComputeHash(secret.ToByteArray());var id=new byte[16];Array.Copy(bytes,id,16);return new Guid(id);}
        public async void Use(bool remove)
        {
            if(busy||MenuOpen)return;busy=true;
            try
            {
                PlotState result;
                if(remove)
                {
                    if(!AimTargeting.TryHit(aim,session.Player.transform,6,out var hit)||hit.collider.GetComponentInParent<PlacedBuildCell>() is not PlacedBuildCell cell){ui.Notify("Aim at a placed piece to remove it");return;}
                    result=await gameplay.RemoveBlockAsync(cell.Block);
                }
                else{if(!valid){ui.Notify(reason);return;}result=await gameplay.PlacePlanAsync(origin);}
                ui.Notify(result.Notice==BuildNotice.Changed?remove?"Removed":"Placed "+BuildingPlan.Names[piece]:System.Text.RegularExpressions.Regex.Replace(result.Notice.ToString(),"([a-z])([A-Z])","$1 $2"));previousCode=-1;
            }
            catch(Exception error){ui.Notify(error.Message);}
            finally{busy=false;}
        }
        public bool TryDoor()
        {
            if(!AimTargeting.TryHit(aim,session.Player.transform,3,out var hit)||hit.collider.GetComponentInParent<PlacedBuildCell>() is not PlacedBuildCell cell||!ConstructionModels.IsDoor(cell.Block.Material))return false;
            Toggle(cell.Block);return true;
        }
        async void Toggle(WorldBlock door){if(busy)return;busy=true;try{var result=await gameplay.ToggleDoorAsync(door);ui.Notify(result.Notice==BuildNotice.Changed?"Door toggled":result.Notice.ToString());}catch(Exception error){ui.Notify(error.Message);}finally{busy=false;}}
    }
}
