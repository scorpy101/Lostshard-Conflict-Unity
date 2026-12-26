using Lostshard.Protocol;

internal sealed partial class ConstructionStore
{
    private bool HasSolidPlacedBlock(int x,int y,int z)=>blocks.TryGetValue((x,y,z),out var block)&&!DoorBlock.IsOpen(block.Material);
    private BuildNotice PlaceDoor(WorldBlock bottom,Guid actorId,PlayerPose actor,PlayerPose[] occupants,bool creative)
    {
        if(!DoorBlock.IsNewDoor(bottom.Material))return BuildNotice.Invalid;
        var height=DoorBlock.Height(bottom.Material);
        if(blocks.Count>ConstructionWire.MaxBlocks-height)return BuildNotice.LimitReached;
        var cells=Enumerable.Range(0,height).Select(i=>bottom with{Y=bottom.Y+i,Material=bottom.Material+i*4}).ToArray();
        if(cells.Any(c=>!c.ValidLocation||blocks.ContainsKey((c.X,c.Y,c.Z)))||IsDoorwayOccupied(bottom,actor,occupants))return BuildNotice.DoorNeedsSpace;
        var size=WorldBlock.CellSize;var x=(bottom.X+.5f)*size;var z=(bottom.Z+.5f)*size;
        var floor=NaturalSupportNear(new TravelPoint(x,bottom.Y*size+.12f,z));
        if(floor>bottom.Y*size+.24f||(floor<bottom.Y*size-.25f&&!HasSolidPlacedBlock(bottom.X,bottom.Y-1,bottom.Z)))return BuildNotice.DoorNeedsSpace;
        var prior=travel.GetValueOrDefault(actorId);var profile=prior??Profile(actorId);var pack=profile.Survival??EmptyPack;
        if(!creative&&pack.Doors==0)return BuildNotice.NeedMaterial;
        foreach(var cell in cells)blocks.Add((cell.X,cell.Y,cell.Z),cell);
        if(!creative)travel[actorId]=profile with{Survival=pack with{Doors=(byte)(pack.Doors-1)}};
        if(Save())return BuildNotice.Changed;
        foreach(var cell in cells)blocks.Remove((cell.X,cell.Y,cell.Z));RestoreDoorProfile(actorId,prior);return BuildNotice.SaveFailed;
    }
    private BuildNotice EditDoor(WorldBlock clicked,Guid actorId,PlayerPose actor,PlayerPose[] occupants,BuildAction action,bool creative)
    {
        if(!DoorBlock.IsDoor(clicked.Material))return BuildNotice.Invalid;
        var rootY=clicked.Y-DoorBlock.Section(clicked.Material);var lowerKey=(clicked.X,rootY,clicked.Z);
        if(!blocks.TryGetValue(lowerKey,out var lower))return BuildNotice.Invalid;
        var cells=Enumerable.Range(0,DoorBlock.Height(lower.Material)).Select(i=>new WorldBlock(lower.X,lower.Y+i,lower.Z,lower.Material+i*4)).ToArray();
        if(cells.Any(c=>!blocks.TryGetValue((c.X,c.Y,c.Z),out var found)||found.Material!=c.Material))return BuildNotice.Invalid;
        var prior=travel.GetValueOrDefault(actorId);var profile=prior??Profile(actorId);var pack=profile.Survival??EmptyPack;
        if(action==BuildAction.ToggleDoor)
        {
            if(DoorBlock.IsOpen(lower.Material)&&IsDoorwayOccupied(lower,actor,occupants))return BuildNotice.DoorwayOccupied;
            foreach(var cell in cells)blocks[(cell.X,cell.Y,cell.Z)]=cell with{Material=DoorBlock.Toggle(cell.Material)};
        }
        else
        {
            if(!creative&&pack.Doors>=MaterialLimit)return BuildNotice.PackFull;
            if(!creative&&!BlockBroken(actorId,lower,action,HeldBreakingTool(pack,actor)))return BuildNotice.Breaking;
            if(!creative)travel[actorId]=profile with{Survival=pack with{Doors=(byte)(pack.Doors+1)}};
            foreach(var cell in cells)blocks.Remove((cell.X,cell.Y,cell.Z));
        }
        if(Save()){if(action==BuildAction.Remove)ClearBlockDamage(lower);return BuildNotice.Changed;}
        foreach(var cell in cells)blocks[(cell.X,cell.Y,cell.Z)]=cell;RestoreDoorProfile(actorId,prior);return BuildNotice.SaveFailed;
    }
    private void RestoreDoorProfile(Guid id,TravelProfile? prior){if(prior is null)travel.Remove(id);else travel[id]=prior;}
    private static bool IsDoorwayOccupied(WorldBlock bottom,PlayerPose actor,PlayerPose[] occupants)=>BodyInDoorway(bottom,actor)||occupants.Any(p=>BodyInDoorway(bottom,p));
    private static bool BodyInDoorway(WorldBlock bottom,PlayerPose actor)
    {
        var s=WorldBlock.CellSize;var x=bottom.X*s;var y=bottom.Y*s;var z=bottom.Z*s;
        return actor.X+.23f>x&&actor.X-.23f<x+s&&actor.Z+.23f>z&&actor.Z-.23f<z+s&&actor.Y+1.45f>y&&actor.Y<y+s*DoorBlock.Height(bottom.Material);
    }
}
