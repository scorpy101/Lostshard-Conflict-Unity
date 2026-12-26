using Lostshard.Protocol;
using System.Numerics;
internal sealed partial class ConstructionStore
{
    private readonly List<TerrainGrade> grades=[];
    private readonly Dictionary<Guid,long> nextGrade=[];
    private double GroundHeight(double x,double z)=>TerrainGrading.Height(x,z,grades,WorldTerrain.Height);
    private BuildNotice LevelTerrain(WorldBlock request,Guid owner,PlayerPose actor,PlayerPose[] occupants,bool creative)
    {
        int cx=request.X,cz=request.Z;double x=cx*.75,z=cz*.75;const float extent=TerrainGrading.Extent;
        if(Math.Abs(x)>138||Math.Abs(z)>138)return BuildNotice.Invalid;
        var target=new Vector3((float)x,(float)GroundHeight(x,z),(float)z);var eye=CombatAim.Eye(actor);var ray=target-eye;
        if(ray.Length()>6)return BuildNotice.OutOfReach;
        if(ray.Length()>.01f&&Vector3.Dot(ray/ray.Length(),CombatAim.Forward(actor))<.94f)return BuildNotice.AimAtTerrain;
        if(ray.Length()>.01f&&BlocksSight(eye,ray/ray.Length(),Math.Max(0,ray.Length()-.2f)))return BuildNotice.AimAtTerrain;
        if(Math.Abs(actor.X-x)<extent+.3&&Math.Abs(actor.Z-z)<extent+.3||occupants.Any(p=>Math.Abs(p.X-x)<extent+.3&&Math.Abs(p.Z-z)<extent+.3))return BuildNotice.DoorwayOccupied;
        var profile=Profile(owner);if(!creative&&(!profile.HasBuildingPlan||((profile.Survival??EmptyPack).Tools&SurvivalRules.Picks)==0))return BuildNotice.NeedPick;
        if(grades.Count>=TerrainGrading.MaxPatches)return BuildNotice.LimitReached;
        long now=Environment.TickCount64;if(nextGrade.GetValueOrDefault(owner)>now)return BuildNotice.HitCooldown;
        double height=GroundHeight(x,z),difference=0;
        for(int a=-5;a<=5;a++)for(int b=-5;b<=5;b++)
        {
            double px=x+a*.75,pz=z+b*.75;
            var cell=TerrainCell.At(px,GroundHeight(px,pz),pz);
            if(ExcavationRules.Reserved(cell)||Wilderness.Reserved(px,pz)||plots.Any(p=>p.Contains(cell.X,cell.Z)&&!CanEditPlot(p,owner)))return BuildNotice.Protected;
            double h=GroundHeight(px,pz);difference=Math.Max(difference,Math.Abs(h-height));if(h<WorldTerrain.WaterLevel+.15)return BuildNotice.Protected;
        }
        if(difference>TerrainGrading.MaxChange)return BuildNotice.Invalid;
        if(difference<.005)return BuildNotice.Invalid;
        bool Near(double px,double pz,double margin=0)=>Math.Abs(px-x)<extent+margin&&Math.Abs(pz-z)<extent+margin;
        if(modules.Values.Any(m=>Near(m.X,m.Z,3))||blocks.Values.Any(b=>Near((b.X+.5)*.75,(b.Z+.5)*.75,.75))||excavations.Any(c=>Near((c.X+.5)*.75,(c.Z+.5)*.75,.75)))return BuildNotice.Overlap;
        if(RockField.Deposits.Any(r=>RockActive(r.Index)&&Near(r.X,r.Z,2))||ForestRules.Near(x,z,extent+1).Any(t=>Near(t.X,t.Z,t.Radius)&&!forestCuts.GetValueOrDefault(t.Id).IsBaseFelled))return BuildNotice.Reserved;
        var patch=new TerrainGrade{X=cx,Z=cz,Height=(float)height};grades.Add(patch);
        if(!Save()){grades.RemoveAt(grades.Count-1);return BuildNotice.SaveFailed;}
        nextGrade[owner]=now+1000;return BuildNotice.Changed;
    }
}
