using Lostshard.Protocol;
using System.Numerics;

internal sealed partial class ConstructionStore
{
    private readonly Dictionary<int,BuildingModule> modules=[];
    private int nextModuleId=1;
    private BuildSnapshot ReadModules(long known,BuildNotice notice=BuildNotice.None)=>new(notice,revision,known==revision?null:ModularBuilding.Encode(modules.Values.ToArray()),known==revision?null:[],known==revision?null:[],Wilderness.Generation);
    private static bool ModuleAction(BuildAction action)=>action is >=BuildAction.ReadModules and <=BuildAction.StrikeModule;
    private BuildNotice EditModule(BuildAction action,WorldBlock request,Guid owner,PlayerPose actor,PlayerPose[] occupants,bool creative)
    {
        if(action==BuildAction.StrikeModule)return StrikeModule(request,owner,actor,creative);
        if(action==BuildAction.CraftBuildingPlan)
        {
            var priorPlan=travel.GetValueOrDefault(owner);var p=Profile(owner);
            if(p.HasBuildingPlan)return BuildNotice.Invalid;
            if(!creative){if(!ChangeCarriedItem(p,"planks",-2,out p,out var used)||used!=-2)return BuildNotice.NeedMaterial;if(!ChangeCarriedItem(p,"sticks",-1,out p,out used)||used!=-1)return BuildNotice.NeedMaterial;}
            p=p with{HasBuildingPlan=true};var inventory=ReconcileInventory(p);if(inventory.Overflow)return BuildNotice.PackFull;
            travel[owner]=p with{Inventory=inventory.Slots};if(Save())return BuildNotice.Changed;RestoreDoorProfile(owner,priorPlan);return BuildNotice.SaveFailed;
        }
        if(action==BuildAction.PlaceModule)
        {
            if(modules.Count>=ModularBuilding.MaxModules)return BuildNotice.LimitReached;
            int code=request.Material;int kind=code&31,tier=(code>>5)&3,angle=(code>>7)&15;
            if(code<0||(code>>11)!=0||kind>=ModularBuilding.Names.Length||tier>2||angle>11)return BuildNotice.Invalid;
            var m=new BuildingModule{Kind=(BuildingKind)kind,Tier=(BuildingTier)tier,X=request.X/1000f,Y=request.Y/1000f,Z=request.Z/1000f,Yaw=angle*30,Owner=owner};
            if(!ModularBuilding.Valid(m))return BuildNotice.Invalid;
            if(!creative&&!Profile(owner).HasBuildingPlan)return BuildNotice.NeedMaterial;
            bool foundation=m.Kind is BuildingKind.Foundation or BuildingKind.TriangleFoundation;
            // Server rediscovers a compatible socket; parent IDs are never trusted client input.
            foreach(var parent in modules.Values)
            {
                if(foundation&&parent.Kind is not (BuildingKind.Foundation or BuildingKind.TriangleFoundation))continue;
                if(!CanEditModule(parent,owner))continue;
                foreach(var candidate in ModularBuilding.Attachments(parent,m.Kind,m.Tier))if(Match(m,candidate)){m.Parent=parent.Id;break;}
                if(m.Parent!=0)break;
            }
            if(!foundation&&m.Parent==0)return BuildNotice.Invalid;
            if(modules.Values.Any(other=>other.Kind==m.Kind&&Match(m,other)))return BuildNotice.Overlap;
            var hulls=ModularBuilding.Hulls(m).Select(h=>h.Transform(m)).ToArray();
            var validation=ValidateModule(m,hulls,owner,actor,occupants,foundation&&m.Parent==0);
            if(validation!=BuildNotice.None)return validation;
            var oldProfile=travel.GetValueOrDefault(owner);var profile=Profile(owner);
            if(!creative&&!SpendModule(profile,m.Kind,m.Tier,false,out profile))return BuildNotice.NeedMaterial;
            m.RefundTracked=true;if(!creative)AddPaidCost(m,m.Tier);
            m.Id=nextModuleId++;m.Health=ModularBuilding.MaxHealth(m.Kind,m.Tier);modules.Add(m.Id,m);
            if(!creative)travel[owner]=profile;
            if(Save())return BuildNotice.Changed;
            modules.Remove(m.Id);RestoreDoorProfile(owner,oldProfile);return BuildNotice.SaveFailed;
        }
        if(!modules.TryGetValue(request.X,out var existing))return BuildNotice.Invalid;
        if(!CanEditModule(existing,owner))return BuildNotice.Protected;
        if(Vector3.DistanceSquared(new Vector3(existing.X,existing.Y+1,existing.Z),CombatAim.Eye(actor))>7*7)return BuildNotice.OutOfReach;
        var old=existing.Copy();var prior=travel.GetValueOrDefault(owner);
        if(action==BuildAction.ToggleModule)
        {
            if(!ModularBuilding.IsDoor(existing.Kind))return BuildNotice.Invalid;
            var changed=existing.Copy();changed.Open=!changed.Open;
            var doorHulls=ModularBuilding.Hulls(changed).Select(h=>h.Transform(changed)).ToArray();
            // Conservative sweep also checks the volume between each open and closed leaf.
            var sweep=ModularBuilding.Box(existing.X,existing.Y+1.2f,existing.Z,existing.Kind==BuildingKind.Door?2.5f:3,2.4f,2.5f,0,existing.Yaw);
            if(doorHulls.Any(h=>Occupies(h,actor)||occupants.Any(p=>Occupies(h,p)))||Occupies(sweep,actor)||occupants.Any(p=>Occupies(sweep,p)))return BuildNotice.DoorwayOccupied;
            if(doorHulls.Any(h=>modules.Values.Where(m=>m.Id!=existing.Id&&m.Id!=existing.Parent).Any(m=>ModularBuilding.Hulls(m).Any(p=>h.Intersects(p.Transform(m))))))return BuildNotice.Overlap;
            existing.Open=changed.Open;
        }
        else if(action==BuildAction.UpgradeModule)
        {
            if(existing.Tier==BuildingTier.Metal)return BuildNotice.Invalid;
            if(!creative&&!Profile(owner).HasBuildingPlan)return BuildNotice.NeedMaterial;
            var next=(BuildingTier)((int)existing.Tier+1);var p=Profile(owner);
            if(!creative&&!SpendModule(p,existing.Kind,next,true,out p))return BuildNotice.NeedMaterial;
            TrackRefund(existing);if(!creative)AddPaidCost(existing,next);
            if(!creative)travel[owner]=p;existing.Tier=next;existing.Health=ModularBuilding.MaxHealth(existing.Kind,next);
        }
        else if(action==BuildAction.RemoveModule)
        {
            if(modules.Values.Any(m=>m.Parent==existing.Id))return BuildNotice.Invalid;
            modules.Remove(existing.Id); // No material refund; avoids introducing a duplication/refund path.
        }
        else return BuildNotice.Invalid;
        if(Save())return BuildNotice.Changed;
        modules[old.Id]=old;RestoreDoorProfile(owner,prior);return BuildNotice.SaveFailed;
    }
    private static bool Match(BuildingModule a,BuildingModule b)
    {int step=ModularBuilding.RotationStep(a.Kind);int period=step==0?360:step;float delta=((a.Yaw-b.Yaw)%period+period)%period;return Math.Abs(a.X-b.X)<.012f&&Math.Abs(a.Y-b.Y)<.012f&&Math.Abs(a.Z-b.Z)<.012f&&(delta<.05f||delta>period-.05f);}
    private bool CanEditModule(BuildingModule m,Guid player)=>m.Owner==player||plots.Any(p=>p.Contains(Cell(m.X),Cell(m.Z))&&CanEditPlot(p,player));
    private bool SpendModule(TravelProfile p,BuildingKind kind,BuildingTier tier,bool upgrade,out TravelProfile result)
    {
        string resource=tier==BuildingTier.Wood?"planks":tier==BuildingTier.Stone?"stoneblocks":"iron";int cost=ModularBuilding.Cost(kind,tier);
        if(!ChangeCarriedItem(p,resource,-cost,out result,out var changed)||changed!=-cost)return false;
        var reconciled=ReconcileInventory(result);if(reconciled.Overflow)return false;result=result with{Inventory=reconciled.Slots};return true;
    }
    private BuildNotice ValidateModule(BuildingModule m,BuildingHull[] hulls,Guid owner,PlayerPose actor,PlayerPose[] occupants,bool groundFoundation)
    {
        float maxGround=float.MinValue,minGround=float.MaxValue;
        foreach(var h in hulls)
        {
            foreach(var rock in RockField.Deposits)if(RockActive(rock.Index))
            {
                if(h.Intersects(RockHull(rock)))return BuildNotice.Reserved;
            }
            foreach(var tree in ForestRules.Near(m.X,m.Z,4))
            {
                var state=forestCuts.GetValueOrDefault(tree.Id);if(state.IsBaseFelled)continue;float height=(float)(state.IsTopFelled?tree.UpperCut:tree.TrunkHeight);
                if(h.Intersects(ModularBuilding.Box((float)tree.X,(float)tree.Y+height/2,(float)tree.Z,(float)tree.Radius*2,height,(float)tree.Radius*2)))return BuildNotice.Overlap;
            }
            var center=new BuildPoint();foreach(var vertex in h.Vertices)center+=vertex*(1f/h.Vertices.Length);
            foreach(var p in h.Vertices.Append(center))
            {
                if(Math.Abs(p.X)>143||Math.Abs(p.Z)>143||p.Y>29)return BuildNotice.Invalid;
                if(Vector3.DistanceSquared(new Vector3(p.X,p.Y,p.Z),CombatAim.Eye(actor))>8*8)return BuildNotice.OutOfReach;
                if(WorldSites.HasPublicClaim(p.X,p.Z)||Wilderness.Reserved(p.X,p.Z)||PublicCrossing.Reserved(p.X,p.Z)||plots.Any(plot=>plot.Contains(Cell(p.X),Cell(p.Z))&&!CanEditPlot(plot,owner)))return BuildNotice.Protected;
                float ground=(float)GroundHeight(p.X,p.Z);maxGround=Math.Max(maxGround,ground);minGround=Math.Min(minGround,ground);
                if(m.Kind is not (BuildingKind.Foundation or BuildingKind.TriangleFoundation)&&p.Y<ground-.2f)return BuildNotice.Invalid;
                if(TownLayout.SolidStructure(p.X,p.Y,p.Z)||OrderGeometry.Solid(p.X,p.Y,p.Z))return BuildNotice.Overlap;
            }
            if(Occupies(h,actor)||occupants.Any(p=>Occupies(h,p)))return BuildNotice.DoorwayOccupied;
            foreach(var other in modules.Values)
            {
                if(Math.Abs(other.X-m.X)>7||Math.Abs(other.Z-m.Z)>7||Math.Abs(other.Y-m.Y)>7)continue;
                if(ModularBuilding.Hulls(other).Any(shape=>h.Intersects(shape.Transform(other),ModularBuilding.JointTolerance(m,other))))return BuildNotice.Overlap;
            }
            foreach(var b in blocks.Values)
            {
                if(Math.Abs((b.X+.5f)*.75f-m.X)>6||Math.Abs((b.Z+.5f)*.75f-m.Z)>6||Math.Abs((b.Y+.5f)*.75f-m.Y)>6||DoorBlock.IsOpen(b.Material))continue;
                if(h.Intersects(ModularBuilding.Box((b.X+.5f)*.75f,(b.Y+.5f)*.75f,(b.Z+.5f)*.75f,.75f,.75f,.75f)))return BuildNotice.Overlap;
            }
        }
        if(m.Kind is BuildingKind.Foundation or BuildingKind.TriangleFoundation)if(m.Y-.75f>minGround+.15f||m.Y<maxGround+.10f||maxGround-minGround>.65f)return BuildNotice.Invalid;
        return BuildNotice.None;
    }
    private static bool Occupies(BuildingHull hull,PlayerPose p)=>hull.Intersects(ModularBuilding.Box(p.X,p.Y+.725f,p.Z,.46f,1.45f,.46f),.01f);
    private bool ModuleIntersectsCell(WorldBlock cell)
    {
        var hull=ModularBuilding.Box((cell.X+.5f)*.75f,(cell.Y+.5f)*.75f,(cell.Z+.5f)*.75f,.75f,.75f,.75f);
        return modules.Values.Where(m=>Math.Abs(m.X-(cell.X+.5f)*.75f)<5&&Math.Abs(m.Z-(cell.Z+.5f)*.75f)<5).Any(m=>ModularBuilding.Hulls(m).Any(h=>hull.Intersects(h.Transform(m))));
    }
    private bool ModuleSolidAt(double x,double y,double z)
    {
        foreach(var m in modules.Values){if(Math.Abs(x-m.X)>4||Math.Abs(z-m.Z)>4||y<m.Y-1||y>m.Y+4)continue;var p=BuildPoint.Rotate(new BuildPoint((float)x-m.X,(float)y-m.Y,(float)z-m.Z),-m.Yaw);if(ModularBuilding.Hulls(m).Any(h=>h.Contains(p)))return true;}return false;
    }
    private double ModuleSupport(double x,double z,double ceiling)
    {
        double best=double.NegativeInfinity;
        foreach(var m in modules.Values)
        {
            if(Math.Abs(x-m.X)>4||Math.Abs(z-m.Z)>4)continue;
            foreach(var local in ModularBuilding.Hulls(m))
            {
                var h=local.Transform(m);
                for(int i=0;i<h.Triangles.Length;i+=3)
                {
                    var a=h.Vertices[h.Triangles[i]];var b=h.Vertices[h.Triangles[i+1]];var c=h.Vertices[h.Triangles[i+2]];var normal=BuildPoint.Cross(b-a,c-a);if(normal.Y<=.01f)continue;
                    double yy=a.Y-(normal.X*(x-a.X)+normal.Z*(z-a.Z))/normal.Y;
                    if(yy<=ceiling+.02&&yy>best&&h.Contains(new BuildPoint((float)x,(float)yy-.001f,(float)z)))best=yy;
                }
            }
        }return best;
    }
}
