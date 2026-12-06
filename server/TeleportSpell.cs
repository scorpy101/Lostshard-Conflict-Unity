using Lostshard.Protocol;

internal sealed partial class ConstructionStore
{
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
            var metSurface = false;
            for (var distance = 0.2f; distance <= 15; distance += 0.12f)
            {
                var point = eye + look * distance;
                var cell = TerrainCell.At(point.X, point.Y, point.Z);
                var solidBlock = blocks.ContainsKey((cell.X, cell.Y, cell.Z));
                var wall = TownLayout.SolidStructure(point.X, point.Y, point.Z, 0.12) ||
                    WorldSites.InWillowbankShelter(point.X, point.Y, point.Z);
                var sampled = new TravelPoint(point.X, point.Y + 0.15f, point.Z);
                var natural = NaturalSupportNear(sampled);
                var landmark = TownLandmarks.Support(point.X, point.Z, sampled.Y);
                var ground = (float)Math.Max(double.IsFinite(natural) ? natural : double.NegativeInfinity, landmark);
                if (wall || solidBlock || IsNaturalSolid(point.X, point.Y, point.Z))
                {
                    metSurface = true;
                    var top = solidBlock ? (float)((cell.Y + 1) * TerrainCell.Size) : ground;
                    var destination = new TravelPoint(point.X, top, point.Z);
                    if (!wall && float.IsFinite(top) && distance >= 0.85f && top <= point.Y + 0.83f &&
                        !BlockedClaim(player, destination) && CanLand(destination))
                        landing = destination;
                    break;
                }

                if (distance < 0.85f)
                    continue;
                var column = new TravelPoint(point.X, ground, point.Z);
                if (float.IsFinite(ground) && ground <= point.Y + 0.27f && point.Y - ground < 2.1f &&
                    !BlockedClaim(player, column) && CanLand(column))
                    landing = column;
            }

            if (!metSurface || landing is null)
                return (CombatNotice.NoTeleportPath, null);

            return ReplaceProfile(profile with { Feathers = (byte)(profile.Feathers - 1) })
                ? (CombatNotice.Teleported, landing) : (CombatNotice.TravelSaveFailed, null);
        }
    }
}
