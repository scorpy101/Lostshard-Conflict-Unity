using System.Numerics;
using Lostshard.Protocol;

internal sealed partial class ConstructionStore
{
    private const float TeleportRange = 24f;
    private const float TeleportStep = 0.12f;

    public (CombatNotice Notice, TravelPoint? Destination) Teleport(Guid player, PlayerPose pose)
    {
        lock (gate)
        {
            var profile = Profile(player);
            if (profile.Feathers == 0)
                return (CombatNotice.NoFeather, null);

            var eye = CombatAim.Eye(pose);
            var look = CombatAim.Forward(pose);
            TravelPoint? landing = null;
            var steps = (int)MathF.Round(TeleportRange / TeleportStep);
            var clearSteps = 0;
            for (var step = 1; step <= steps; step++)
            {
                var distance = step * TeleportStep;
                var point = eye + look * distance;
                var cell = TerrainCell.At(point.X, point.Y, point.Z);
                var solidBlock = PlacedSolidAt(point.X,point.Y,point.Z);
                var wall = TownLayout.SolidStructure(point.X, point.Y, point.Z, 0.12) ||
                    WorldSites.InWillowbankShelter(point.X, point.Y, point.Z);
                if (!wall && !solidBlock && !IsNaturalSolid(point.X, point.Y, point.Z))
                {
                    clearSteps = step;
                    continue;
                }

                var top = solidBlock&&blocks.TryGetValue((cell.X,cell.Y,cell.Z),out var built)&&BuildingPlan.IsSlope(built.Material)?(built.Y+BuildingPlan.Surface(built.Material,point.X/WorldBlock.CellSize-built.X,point.Z/WorldBlock.CellSize-built.Z))*WorldBlock.CellSize:solidBlock ? (float)((cell.Y + 1) * TerrainCell.Size) : SupportBelow(point);
                if(ModuleSolidAt(point.X,point.Y,point.Z))top=(float)ModuleSupport(point.X,point.Z,point.Y+.83f);
                var destination = new TravelPoint(point.X, top, point.Z);
                if (!wall && distance >= 0.85f && top <= point.Y + 0.83f && Reachable(destination))
                    landing = destination;
                break;
            }

            // With no usable hit, search back from the end of the clear ray for standable ground.
            for (var step = clearSteps; landing is null && step > 0; step--)
            {
                var point = eye + look * (step * TeleportStep);
                if (Vector2.DistanceSquared(new Vector2(point.X, point.Z), new Vector2(pose.X, pose.Z)) < 0.85f * 0.85f)
                    break;
                var ground = SupportBelow(point);
                var destination = new TravelPoint(point.X, ground, point.Z);
                if (ground <= point.Y + 0.27f && Reachable(destination))
                    landing = destination;
            }

            if (landing is null)
                return (CombatNotice.NoTeleportPath, null);

            return ReplaceProfile(profile with { Feathers = (byte)(profile.Feathers - 1) })
                ? (CombatNotice.Teleported, landing) : (CombatNotice.TravelSaveFailed, null);

            float SupportBelow(Vector3 point) =>
                (float)DestinationSupport(new TravelPoint(point.X, point.Y + 0.15f, point.Z));

            bool Reachable(TravelPoint destination)
            {
                if (!destination.IsValid || BlockedClaim(player, destination) || !CanLand(destination))
                    return false;
                var direction = new Vector3(destination.X, destination.Y + pose.EyeHeight, destination.Z) - eye;
                var length = direction.Length();
                return length is >= 0.85f and <= TeleportRange && !BlocksSight(eye, direction / length, length);
            }
        }
    }
}
