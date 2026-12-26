using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
namespace Lostshard.UnityGame
{
    [DefaultExecutionOrder(-150)]
    public sealed class ModularBuildingController:MonoBehaviour
    {
        [SerializeField] GameplaySession session;
        [SerializeField] LostshardGameplay gameplay;
        [SerializeField] PlaytestInterface ui;
        [SerializeField] PlayerCameraRig cameraRig;
        [SerializeField] Camera aim;
        [SerializeField] ModularBuildingPresenter presenter;
        [SerializeField] GameObject picker;
        [SerializeField] Text title,costLabel,help,guidance;
        [SerializeField] Image[] icons,highlights;
        [SerializeField] Text[] labels;
        [SerializeField] Text[] categoryLabels;
        static readonly BuildingKind[][] Categories={new[]{BuildingKind.Foundation,BuildingKind.TriangleFoundation,BuildingKind.Floor,BuildingKind.TriangleFloor},new[]{BuildingKind.Wall,BuildingKind.HalfWall,BuildingKind.Doorway,BuildingKind.DoubleDoorway,BuildingKind.WindowWall,BuildingKind.Gable},new[]{BuildingKind.Roof,BuildingKind.TriangleRoof},new[]{BuildingKind.Stairs,BuildingKind.CornerStairs,BuildingKind.Ramp,BuildingKind.Pillar,BuildingKind.Beam,BuildingKind.Railing,BuildingKind.Ladder},new[]{BuildingKind.Door,BuildingKind.DoubleDoor,BuildingKind.WindowBars}};
        int category,index,rotation,releaseFrame=-1,inputFrame=-1;BuildingTier tier;BuildingKind renderedKind=(BuildingKind)(-1);BuildingTier renderedTier;
        GameObject preview;Renderer[] previewRenderers=Array.Empty<Renderer>();bool equipped,busy,valid,cancelled;int previewState=-1;BuildingModule candidate;string reason="";
        public static ModularBuildingController Instance{get;private set;}
        public bool PickerOpen=>picker!=null&&picker.activeSelf;
        public bool Equipped=>equipped;
        public bool SuppressActions=>equipped||PickerOpen||Time.frameCount==releaseFrame;
        public bool HandledUiInputThisFrame=>inputFrame==Time.frameCount;
        public bool PreviewValid=>valid;
        public string PreviewReason=>reason;
        public BuildingModule Candidate=>candidate;
        public BuildingKind Selected=>Categories[category][index];
        void Awake(){Instance=this;if(picker!=null)picker.SetActive(false);}
        void OnDisable(){ClosePicker();HidePreview();equipped=false;}
        void OnDestroy(){if(Instance==this)Instance=null;if(preview!=null)Destroy(preview);}
        public void SetCategory(int value){category=Mathf.Clamp(value,0,Categories.Length-1);index=0;RefreshPicker();}
        public void SetTier(int value){tier=(BuildingTier)Mathf.Clamp(value,0,2);RefreshPicker();}
        public void OpenPicker(){if(!equipped||ui.IsOpen)return;cancelled=false;picker.SetActive(true);cameraRig.SetUiMode(true);RefreshPicker();HidePreview();}
        public void ClosePicker(){if(picker!=null)picker.SetActive(false);releaseFrame=Time.frameCount;if(cameraRig!=null)cameraRig.SetUiMode(ui!=null&&ui.IsOpen||session==null||!session.Connected);}
        void HidePreview(){if(preview!=null)preview.SetActive(false);if(guidance!=null)guidance.gameObject.SetActive(false);}
        void Update()
        {
            if(PlayerViewSettings.Instance!=null&&PlayerViewSettings.Instance.BlocksInput){if(PickerOpen)ClosePicker();HidePreview();return;}
            bool now=session!=null&&session.Connected&&session.State!=null&&session.State.Health>0&&ui.SelectedInventoryItem==InventoryItem.BuildingPlan;
            if(!now){if(equipped||PickerOpen){ClosePicker();HidePreview();}equipped=false;cancelled=false;return;}equipped=true;
            if(ui.IsOpen){if(PickerOpen)ClosePicker();HidePreview();return;}
            var mouse=Mouse.current;var keys=Keyboard.current;if(mouse==null||keys==null)return;
            if(keys.escapeKey.wasPressedThisFrame){if(PickerOpen)ClosePicker();else {cancelled=true;HidePreview();cameraRig.SetUiMode(false);}return;}
            if(mouse.rightButton.wasPressedThisFrame)OpenPicker();
            if(PickerOpen)
            {
                int page=keys.iKey.wasPressedThisFrame?0:keys.cKey.wasPressedThisFrame?1:keys.lKey.wasPressedThisFrame?2:keys.nKey.wasPressedThisFrame?3:keys.vKey.wasPressedThisFrame?4:keys.kKey.wasPressedThisFrame?5:-1;
                if(page>=0){inputFrame=Time.frameCount;ClosePicker();ui.Open(page);return;}
                if(keys.tabKey.wasPressedThisFrame)SetCategory((category+1)%Categories.Length);
                if(keys.tKey.wasPressedThisFrame)SetTier(((int)tier+1)%3);
                float wheel=mouse.scroll.ReadValue().y;if(Mathf.Abs(wheel)>.01f){index=(index+(wheel>0?1:Categories[category].Length-1))%Categories[category].Length;RefreshPicker();}
                var rect=picker.GetComponent<RectTransform>();RectTransformUtility.ScreenPointToLocalPointInRectangle(rect,mouse.position.ReadValue(),null,out var local);
                if(local.magnitude>105){float angle=Mathf.Atan2(local.x,local.y)*Mathf.Rad2Deg;index=Mathf.RoundToInt((angle+360)%360/(360f/Categories[category].Length))%Categories[category].Length;RefreshPicker();}
                for(int i=0;i<9;i++)if(keys[(Key)((int)Key.Digit1+i)].wasPressedThisFrame){inputFrame=Time.frameCount;ui.Select(i);ClosePicker();equipped=false;return;}
                if(mouse.rightButton.wasReleasedThisFrame)ClosePicker();return;
            }
            if(cancelled){if(mouse.leftButton.wasPressedThisFrame){cancelled=false;releaseFrame=Time.frameCount;}else {HidePreview();return;}}
            if(keys.tKey.wasPressedThisFrame)SetTier(((int)tier+1)%3);
            if(keys.rKey.wasPressedThisFrame)rotation=(rotation+1)%12;
            UpdatePreview();
            if(keys.gKey.wasPressedThisFrame){inputFrame=Time.frameCount;LevelGround();return;}
            if(Time.frameCount!=releaseFrame&&mouse.leftButton.wasPressedThisFrame)Place();
            if(keys.uKey.wasPressedThisFrame)Upgrade();
            if(keys.deleteKey.wasPressedThisFrame)Remove();
        }
        public int Available(BuildingTier value)
        {
            var resource=value==BuildingTier.Wood?InventoryItem.Planks:value==BuildingTier.Stone?InventoryItem.StoneBlocks:InventoryItem.Iron;
            return ui.Inventory?.Slots?.Where(s=>s.Item==resource).Sum(s=>s.Count)??0;
        }
        public async void LevelGround()
        {
            if(busy||!equipped||PickerOpen)return;
            if(!AimTargeting.TryHit(aim,session.Player.transform,6,out var hit)||hit.collider.GetComponent<MeshFilter>()==null||!hit.collider.name.StartsWith("Terrain ")){ui.Notify("Aim at bare terrain to level a building pad");return;}
            busy=true;
            try
            {
                await gameplay.RefreshAsync();var result=await gameplay.LevelTerrainAsync(new WorldBlock{X=Mathf.RoundToInt(hit.point.x/.75f),Z=Mathf.RoundToInt(hit.point.z/.75f)});
                ui.Notify(result.Notice switch{BuildNotice.Changed=>"Ground leveled · 4.5 m building pad",BuildNotice.NeedPick=>"Keep a pickaxe in your inventory to level ground",BuildNotice.Reserved=>"Mine rocks and fell trees around the pad first",BuildNotice.Protected=>"Protected terrain cannot be leveled",BuildNotice.Overlap=>"Keep leveling clear of buildings and excavations",BuildNotice.DoorwayOccupied=>"Everyone must stand outside the 7.5 m work area",BuildNotice.Invalid=>"Choose a smaller slope (maximum change 1.5 m)",BuildNotice.OutOfReach=>"Aim closer to level ground",_=>result.Notice.ToString()});
                UpdatePreview();
            }
            catch(Exception e){if(this!=null)ui.Notify(e.Message);}finally{busy=false;}
        }
        string CostText(){if(session.State?.Creative==true)return "Unlimited materials · admin";int amount=ModularBuilding.Cost(Selected,tier);return amount+" "+(tier==BuildingTier.Wood?"planks":tier==BuildingTier.Stone?"stone blocks":"iron")+"  /  "+Available(tier)+" available";}
        void RefreshPicker()
        {
            if(title==null)return;title.text=ModularBuilding.Names[(int)Selected];costLabel.text=tier+"\n"+CostText();costLabel.color=Available(tier)>=ModularBuilding.Cost(Selected,tier)||session.State?.Creative==true?new Color(.78f,.91f,.81f):new Color(1,.47f,.40f);help.text="Release RMB to choose\nTAB category  ·  T material";
            for(int i=0;i<icons.Length;i++)
            {
                bool visible=i<Categories[category].Length;icons[i].transform.parent.gameObject.SetActive(visible);if(!visible)continue;float a=i*Mathf.PI*2/Categories[category].Length;((RectTransform)icons[i].transform.parent).anchoredPosition=new Vector2(Mathf.Sin(a),Mathf.Cos(a))*205;
                icons[i].sprite=presenter.Catalog.Find(Categories[category][i],tier)?.icon;labels[i].text=ModularBuilding.Names[(int)Categories[category][i]];highlights[i].color=i==index?new Color(.39f,.29f,.15f,.98f):new Color(.055f,.10f,.13f,.94f);
            }
            for(int i=0;i<categoryLabels.Length;i++)categoryLabels[i].color=i==category?new Color(1,.82f,.42f):new Color(.75f,.79f,.81f);
        }
        public void UpdatePreview()
        {
            if(!AimTargeting.TryHit(aim,session.Player.transform,7,out var hit)){HidePreview();valid=false;reason="Aim at terrain or a building socket";return;}
            float best=float.MaxValue;BuildingModule snap=null;bool foundation=Selected is BuildingKind.Foundation or BuildingKind.TriangleFoundation;
            foreach(var m in presenter.Modules)
            {
                if(foundation&&m.Kind is not (BuildingKind.Foundation or BuildingKind.TriangleFoundation))continue;
                if((new Vector3(m.X,m.Y,m.Z)-hit.point).sqrMagnitude>50)continue;
                foreach(var option in ModularBuilding.Attachments(m,Selected,tier))
                {
                    var p=new Vector3(option.X,option.Y,option.Z);float score=(p-hit.point).sqrMagnitude;
                    // R chooses the facing when several compatible sockets occupy the aim area.
                    float facing=Mathf.Abs(Mathf.DeltaAngle(option.Yaw,rotation*30));score+=facing*.002f;
                    if(score<best){best=score;snap=option;}
                }
            }
            if(snap!=null&&best<(foundation?5:20)){candidate=snap;candidate.Yaw=(candidate.Yaw+rotation*ModularBuilding.RotationStep(Selected))%360;}
            else
            {
                candidate=new BuildingModule{Kind=Selected,Tier=tier,X=Mathf.Round(hit.point.x*4)/4,Z=Mathf.Round(hit.point.z*4)/4,Yaw=rotation*30};
                float ground=float.MaxValue;foreach(var h in ModularBuilding.Hulls(candidate))foreach(var v in h.Transform(candidate).Vertices)ground=Mathf.Min(ground,(float)WorldTerrain.Height(v.X,v.Z));candidate.Y=ground+.75f;
            }
            if(!foundation&&snap==null){valid=false;reason="Needs a compatible building socket";}else valid=ValidateCandidate(out reason);
            if(preview==null||renderedKind!=Selected||renderedTier!=tier)
            {
                if(preview!=null)Destroy(preview);var prefab=presenter.Catalog.Find(Selected,tier)?.prefab;if(prefab==null)return;preview=Instantiate(prefab);preview.name="Modular building preview";foreach(var c in preview.GetComponentsInChildren<Collider>())c.enabled=false;foreach(var t in preview.GetComponentsInChildren<Transform>())t.gameObject.layer=2;previewRenderers=preview.GetComponentsInChildren<Renderer>();renderedKind=Selected;renderedTier=tier;
                previewState=-1;foreach(var r in previewRenderers){r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;}
            }
            preview.SetActive(true);preview.transform.SetPositionAndRotation(new Vector3(candidate.X,candidate.Y,candidate.Z),Quaternion.Euler(0,candidate.Yaw,0));
            if(previewState!=(valid?1:0)){previewState=valid?1:0;foreach(var r in previewRenderers){var mats=r.sharedMaterials;for(int i=0;i<mats.Length;i++)mats[i]=valid?presenter.Catalog.validPreview:presenter.Catalog.invalidPreview;r.sharedMaterials=mats;}}
            guidance.gameObject.SetActive(true);guidance.text=ModularBuilding.Names[(int)Selected]+" · "+tier+" · "+CostText()+"\n"+(valid?"LMB place  ·  RMB hold picker  ·  R rotate  ·  T material  ·  U upgrade":reason);
        }
        bool ValidateCandidate(out string why)
        {
            why="";if(candidate.Parent==0&&Selected is not (BuildingKind.Foundation or BuildingKind.TriangleFoundation)){why="Needs a compatible building socket";return false;}
            if(!session.State.Creative&&Available(tier)<ModularBuilding.Cost(Selected,tier)){why="Not enough resources";return false;}
            var hulls=ModularBuilding.Hulls(candidate).Select(h=>h.Transform(candidate)).ToArray();float minimumGround=float.MaxValue,maximumGround=float.MinValue;
            foreach(var h in hulls)
            {
                foreach(var v in h.Vertices)
                {
                    var point=new Vector3(v.X,v.Y,v.Z);if(Vector3.Distance(point,aim.transform.position)>8){why="Out of reach";return false;}
                    float terrain=(float)WorldTerrain.Height(v.X,v.Z);minimumGround=Mathf.Min(minimumGround,terrain);maximumGround=Mathf.Max(maximumGround,terrain);
                    var area=GetComponent<PlotBoundaryNotifications>()?.AreaAt(point);if(area=="Order"||area=="Chaos"){why="Protected town";return false;}
                    var own=PublicIdentity(gameplay.ProfileIdentity);if(presenter.Plots.Any(plot=>Mathf.Abs(Mathf.FloorToInt(v.X/.75f)-plot.X)<=LandPlot.Radius&&Mathf.Abs(Mathf.FloorToInt(v.Z/.75f)-plot.Z)<=LandPlot.Radius&&plot.Owner!=own&&plot.TrustedBuilder!=own)){why="Protected plot";return false;}
                    if(Selected is not (BuildingKind.Foundation or BuildingKind.TriangleFoundation)&&v.Y<WorldTerrain.Height(v.X,v.Z)-.2f){why="Intersects terrain";return false;}
                }
                var actor=session.Player.transform.position;if(h.Intersects(ModularBuilding.Box(actor.x,actor.y+.725f,actor.z,.46f,1.45f,.46f),.01f)){why="Move clear of the preview";return false;}
                foreach(var other in presenter.Modules){if(Mathf.Abs(other.X-candidate.X)>7||Mathf.Abs(other.Z-candidate.Z)>7||Mathf.Abs(other.Y-candidate.Y)>7)continue;float tolerance=ModularBuilding.JointTolerance(other,candidate);if(ModularBuilding.Hulls(other).Any(s=>h.Intersects(s.Transform(other),tolerance))){why="Overlaps an existing piece";return false;}}
                foreach(var b in presenter.LegacyBlocks){if(Mathf.Abs((b.X+.5f)*.75f-candidate.X)>6||Mathf.Abs((b.Z+.5f)*.75f-candidate.Z)>6||Mathf.Abs((b.Y+.5f)*.75f-candidate.Y)>6||ConstructionModels.IsOpen(b.Material))continue;if(h.Intersects(ModularBuilding.Box((b.X+.5f)*.75f,(b.Y+.5f)*.75f,(b.Z+.5f)*.75f,.75f,.75f,.75f))){why="Overlaps an existing block";return false;}}
                var bounds=new Bounds(new Vector3(h.Vertices[0].X,h.Vertices[0].Y,h.Vertices[0].Z),Vector3.zero);foreach(var p in h.Vertices)bounds.Encapsulate(new Vector3(p.X,p.Y,p.Z));
                foreach(var collider in Physics.OverlapBox(bounds.center,bounds.extents,Quaternion.identity,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))if(collider.GetComponentInParent<HarvestableTree>()!=null||collider.GetComponentInParent<ResourceNodeView>()!=null){var b=collider.bounds;if(h.Intersects(ModularBuilding.Box(b.center.x,b.center.y,b.center.z,b.size.x,b.size.y,b.size.z))){why="Clear the tree or resource obstruction";return false;}}
            }
            if(Selected is BuildingKind.Foundation or BuildingKind.TriangleFoundation)if(candidate.Y-.75f>minimumGround+.15f||candidate.Y<maximumGround+.10f||maximumGround-minimumGround>.65f){why="Uneven footing � G to level ground (pickaxe in inventory)";return false;}
            return true;
        }
        static Guid PublicIdentity(Guid id){using var hash=System.Security.Cryptography.SHA256.Create();return new Guid(hash.ComputeHash(id.ToByteArray()).Take(16).ToArray());}
        public bool TryClimb(Vector3 position,out float top)
        {
            foreach(var m in presenter.Modules){if(m.Kind!=BuildingKind.Ladder)continue;var p=BuildPoint.Rotate(new BuildPoint(position.x-m.X,position.y-m.Y,position.z-m.Z),-m.Yaw);if(Mathf.Abs(p.X)<.5f&&Mathf.Abs(p.Z)<.6f&&p.Y>-.15f&&p.Y<3.15f){top=m.Y+3;return true;}}top=0;return false;
        }
        public async void Place()
        {
            if(busy||PickerOpen||!valid){if(!valid)ui.Notify(reason);return;}busy=true;
            var m=candidate.Copy();var request=new WorldBlock{X=Mathf.RoundToInt(m.X*1000),Y=Mathf.RoundToInt(m.Y*1000),Z=Mathf.RoundToInt(m.Z*1000),Material=(int)m.Kind+((int)m.Tier<<5)+(Mathf.RoundToInt(m.Yaw/30)%12<<7)};
            try{var state=await gameplay.ModulesAsync(BuildAction.PlaceModule,request);if(this==null)return;presenter.Apply(state);ui.Notify(state.Notice==BuildNotice.Changed?"Placed "+ModularBuilding.Names[(int)m.Kind]:state.Notice.ToString());}
            catch(Exception e){if(this!=null&&ui!=null)ui.Notify(e.Message);}finally{busy=false;}
        }
        ModularBuildingView Aimed(){if(AimTargeting.TryHit(aim,session.Player.transform,6,out var hit))return hit.collider.GetComponentInParent<ModularBuildingView>();return null;}
        public bool TryStrike(InventoryItem item)
        {
            if(item is not (InventoryItem.WoodenAxe or InventoryItem.StoneAxe or InventoryItem.WoodenPick or InventoryItem.StonePick or InventoryItem.CopperPick))return false;
            if(!AimTargeting.TryHit(aim,session.Player.transform,3.1f,out var hit,QueryTriggerInteraction.Collide))return false;
            var view=hit.collider.GetComponentInParent<ModularBuildingView>();if(view==null)return false;
            Strike(view.Module.Id);return true;
        }
        async void Strike(int id)
        {
            if(busy)return;busy=true;session.Player.GetComponentInChildren<SkeletonCharacterVisual>()?.Swing();
            try
            {
                await gameplay.RefreshAsync();var state=await gameplay.ModulesAsync(BuildAction.StrikeModule,new WorldBlock{X=id});if(this==null)return;presenter.Apply(state);
                var remaining=presenter.Modules.FirstOrDefault(m=>m.Id==id);
                ui.Notify(state.Notice==BuildNotice.Changed?remaining==null?"Broken · paid materials dropped · E to collect":ModularBuilding.Names[(int)remaining.Kind]+" · "+remaining.Health+" / "+ModularBuilding.MaxHealth(remaining.Kind,remaining.Tier):state.Notice==BuildNotice.NeedAxe?"Use an axe on wood":state.Notice==BuildNotice.NeedPick?"Use a pickaxe on stone or metal":state.Notice==BuildNotice.HitCooldown?"":state.Notice.ToString());
            }
            catch(Exception e){if(this!=null&&ui!=null)ui.Notify(e.Message);}finally{busy=false;}
        }
        public bool TryDoor(){var view=Aimed();if(view==null||!ModularBuilding.IsDoor(view.Module.Kind))return false;Edit(BuildAction.ToggleModule,view.Module.Id);return true;}
        public void Upgrade(){var view=Aimed();if(view!=null)Edit(BuildAction.UpgradeModule,view.Module.Id);}
        public void Remove(){var view=Aimed();if(view!=null)Edit(BuildAction.RemoveModule,view.Module.Id);}
        public async void CraftPlan(){if(busy)return;busy=true;try{var state=await gameplay.ModulesAsync(BuildAction.CraftBuildingPlan);if(this==null)return;ui.Notify(state.Notice==BuildNotice.Changed?"Building Plan crafted · move it to your hotbar":state.Notice.ToString());}catch(Exception e){if(this!=null&&ui!=null)ui.Notify(e.Message);}finally{busy=false;}}
        async void Edit(BuildAction action,int id){if(busy)return;busy=true;try{var state=await gameplay.ModulesAsync(action,new WorldBlock{X=id});if(this==null)return;presenter.Apply(state);ui.Notify(state.Notice==BuildNotice.Changed?action==BuildAction.ToggleModule?"Door toggled":action==BuildAction.UpgradeModule?"Upgraded":"Removed (no refund)":state.Notice.ToString());}catch(Exception e){if(this!=null&&ui!=null)ui.Notify(e.Message);}finally{busy=false;}}
    }
}
