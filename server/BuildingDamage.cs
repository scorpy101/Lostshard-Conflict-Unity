using Lostshard.Protocol;

internal sealed partial class ConstructionStore
{
    private readonly Dictionary<Guid,long> nextModuleStrike=[];
    private Func<long> moduleStrikeClock=()=>Environment.TickCount64;
    private static BuildingModule TrackRefund(BuildingModule module)
    {
        if(module.RefundTracked)return module;
        module.RefundTracked=true;AddPaidCost(module,module.Tier);return module;
    }
    private static void AddPaidCost(BuildingModule module,BuildingTier tier)
    {
        int cost=ModularBuilding.Cost(module.Kind,tier);
        if(tier==BuildingTier.Wood)module.PaidWood+=cost;else if(tier==BuildingTier.Stone)module.PaidStone+=cost;else module.PaidMetal+=cost;
    }
    private BuildNotice StrikeModule(WorldBlock request,Guid player,PlayerPose actor,bool creative)
    {
        if(!modules.TryGetValue(request.X,out var target))return BuildNotice.Invalid;
        if(!CanEditModule(target,player)||plots.Any(p=>p.Contains(Cell(target.X),Cell(target.Z))&&!CanEditPlot(p,player)))return BuildNotice.Protected;
        var tool=SurvivalRules.ReadTool(actor.Held.ToString());
        bool axe=tool is ToolsOwned.WoodenAxe or ToolsOwned.StoneAxe;
        bool pick=tool is ToolsOwned.WoodenPick or ToolsOwned.StonePick or ToolsOwned.CopperPick;
        if(target.Tier==BuildingTier.Wood?!axe:!pick)return target.Tier==BuildingTier.Wood?BuildNotice.NeedAxe:BuildNotice.NeedPick;
        if(!OwnsTool(player,tool))return BuildNotice.NeedMaterial;
        var eye=CombatAim.Eye(actor);var aim=CombatAim.Forward(actor);var source=new BuildPoint(eye.X,eye.Y,eye.Z);var direction=new BuildPoint(aim.X,aim.Y,aim.Z);
        float distance=ModularBuilding.RayDistance(target,source,direction,CombatAim.ToolReach);
        if(float.IsPositiveInfinity(distance))return BuildNotice.OutOfReach;
        foreach(var other in modules.Values)if(other.Id!=target.Id&&ModularBuilding.RayDistance(other,source,direction,CombatAim.ToolReach)<distance-.01f)return BuildNotice.OutOfReach;
        if(BlocksSight(eye,aim,Math.Max(0,distance-.08f)))return BuildNotice.OutOfReach;
        long now=moduleStrikeClock();if(nextModuleStrike.GetValueOrDefault(player)>now)return BuildNotice.HitCooldown;
        int damage=creative?target.Health:tool switch{ToolsOwned.StoneAxe or ToolsOwned.StonePick=>100,ToolsOwned.CopperPick=>150,_=>50};
        var old=target.Copy();
        if(target.Health>damage)
        {
            target.Health-=damage;if(!Save()){modules[old.Id]=old;return BuildNotice.SaveFailed;}
            nextModuleStrike[player]=now+ModularBuilding.StrikeIntervalMilliseconds;return BuildNotice.Changed;
        }
        // Follow the saved support graph. No independent structural simulation or floating children.
        var removed=new Dictionary<int,BuildingModule>{{target.Id,target.Copy()}};bool added;
        do{added=false;foreach(var module in modules.Values)if(removed.ContainsKey(module.Parent)&&!removed.ContainsKey(module.Id)){removed[module.Id]=module.Copy();added=true;}}while(added);
        if(removed.Values.Any(m=>!CanEditModule(m,player)))return BuildNotice.Protected;
        int wood=0,stone=0,metal=0;
        foreach(var module in removed.Values){var paid=TrackRefund(module.Copy());wood+=Math.Max(0,paid.PaidWood);stone+=Math.Max(0,paid.PaidStone);metal+=Math.Max(0,paid.PaidMetal);}
        int dropCount=(Math.Max(wood,Math.Max(stone,metal))+MaterialLimit-1)/MaterialLimit;
        if(purses.Count+dropCount>MaxPurses)return BuildNotice.LimitReached;
        foreach(var module in removed.Values)modules.Remove(module.Id);
        var drops=new List<DroppedPurse>();
        var point=eye+aim*Math.Max(.1f,distance-.15f);float ground=(float)DestinationSupport(new TravelPoint(point.X,actor.Y,point.Z));
        if(!float.IsFinite(ground))ground=(float)GroundHeight(point.X,point.Z);
        while(wood>0||stone>0||metal>0)
        {
            byte w=(byte)Math.Min(MaterialLimit,wood),s=(byte)Math.Min(MaterialLimit,stone),m=(byte)Math.Min(MaterialLimit,metal);wood-=w;stone-=s;metal-=m;
            drops.Add(new DroppedPurse(Guid.NewGuid(),new TravelPoint(point.X,ground,point.Z),0,new LootSupplies(new SurvivalPack(TimberBlocks:w,StoneBlocks:s,Iron:m))));
        }
        foreach(var drop in drops)purses.Add(drop.Id,drop);
        if(!Save()) {foreach(var module in removed.Values)modules[module.Id]=module;foreach(var drop in drops)purses.Remove(drop.Id);return BuildNotice.SaveFailed;}
        nextModuleStrike[player]=now+ModularBuilding.StrikeIntervalMilliseconds;return BuildNotice.Changed;
    }
    public bool GrantBuildingTestKit(Guid player)
    {
        lock(gate)
        {
            var profile=Profile(player);
            foreach(string item in new[]{"buildingplan","stoneaxe","copperpick"})if(!ChangeCarriedItem(profile,item,1,out profile,out _))return false;
            return ReplaceProfile(profile);
        }
    }
}
