using System.Numerics;
using Lostshard.Protocol;

internal sealed partial class ConstructionStore
{
    private BuildNotice PlacePlan(WorldBlock origin,Guid id,PlayerPose actor,PlayerPose[] occupants,bool creative)
    {
        var cells=BuildingPlan.Cells(origin);if(cells.Length==0)return BuildNotice.Invalid;
        if(blocks.Count+cells.Length>ConstructionWire.MaxBlocks)return BuildNotice.LimitReached;
        bool supported=false;var eye=CombatAim.Eye(actor);var size=WorldBlock.CellSize;
        foreach(var cell in cells)
        {
            if(ModuleIntersectsCell(cell))return BuildNotice.Overlap;
            if(!cell.ValidLocation||!cell.ValidMaterial||blocks.ContainsKey((cell.X,cell.Y,cell.Z)))return BuildNotice.Invalid;
            var center=new Vector3((cell.X+.5f)*size,(cell.Y+.5f)*size,(cell.Z+.5f)*size);
            if(Vector3.DistanceSquared(center,eye)>6.1f*6.1f)return BuildNotice.OutOfReach;
            if(plots.Any(p=>p.Contains(cell.X,cell.Z)&&!CanEditPlot(p,id))||WorldSites.HasPublicClaim(center.X,center.Z)||Wilderness.Reserved(center.X,center.Z)||PublicCrossing.Reserved(center.X,center.Z))return BuildNotice.Protected;
            if((cell.Y+1)*size<=GroundHeight(center.X,center.Z))return BuildNotice.Invalid;
            if(Overlaps(cell,actor)||occupants.Any(p=>Overlaps(cell,p)))return BuildNotice.DoorwayOccupied;
            if(cell.Y*size-GroundHeight(center.X,center.Z)<=.78f)supported=true;
            foreach(var d in new[]{(1,0,0),(-1,0,0),(0,1,0),(0,-1,0),(0,0,1),(0,0,-1)})if(HasSolidPlacedBlock(cell.X+d.Item1,cell.Y+d.Item2,cell.Z+d.Item3))supported=true;
        }
        if(!supported)return BuildNotice.Invalid;
        if((origin.Material&15)==BuildingPlan.Door)return EditBlock(BuildAction.Place,cells.First(c=>DoorBlock.Section(c.Material)==0),id,actor,occupants,creative);
        var prior=travel.GetValueOrDefault(id);var profile=prior??Profile(id);var pack=profile.Survival??EmptyPack;
        var timber=cells.Count(c=>c.Material==0||BuildingPlan.IsSlope(c.Material));var stone=cells.Count(c=>c.Material==1);var clay=cells.Count(c=>c.Material==2);var glass=cells.Count(c=>BuildingPlan.IsWindow(c.Material));
        if(!creative&&(pack.TimberBlocks<timber||pack.StoneBlocks<stone||pack.TerracottaBlocks<clay||pack.GlassBlocks<glass))return BuildNotice.NeedMaterial;
        foreach(var cell in cells)blocks.Add((cell.X,cell.Y,cell.Z),cell);
        if(!creative)travel[id]=profile with{Survival=pack with{TimberBlocks=(byte)(pack.TimberBlocks-timber),StoneBlocks=(byte)(pack.StoneBlocks-stone),TerracottaBlocks=(byte)(pack.TerracottaBlocks-clay),GlassBlocks=(byte)(pack.GlassBlocks-glass)}};
        if(Save())return BuildNotice.Changed;
        foreach(var cell in cells)blocks.Remove((cell.X,cell.Y,cell.Z));RestoreDoorProfile(id,prior);return BuildNotice.SaveFailed;
    }
    private static bool Overlaps(WorldBlock cell,PlayerPose actor)
    {
        float size=WorldBlock.CellSize,x=cell.X*size,y=cell.Y*size,z=cell.Z*size;
        return actor.X+.23f>x&&actor.X-.23f<x+size&&actor.Z+.23f>z&&actor.Z-.23f<z+size&&actor.Y+1.45f>y&&actor.Y<y+size;
    }
    private bool PlacedSolidAt(double x,double y,double z)
    {
        if(ModuleSolidAt(x,y,z))return true;
        if(!blocks.TryGetValue((Cell((float)x),Cell((float)y),Cell((float)z)),out var block)||DoorBlock.IsOpen(block.Material))return false;
        if(!BuildingPlan.IsSlope(block.Material))return true;
        var size=WorldBlock.CellSize;return y-block.Y*size<BuildingPlan.Surface(block.Material,(float)(x/size-block.X),(float)(z/size-block.Z))*size-.01;
    }
}
