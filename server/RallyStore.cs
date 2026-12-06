using Lostshard.Protocol;

internal sealed partial class ConstructionStore
{
    public bool ClanExists(Guid id)
    {
        lock (gate)
            return clans.ContainsKey(id);
    }

    public TravelPoint? FindRallyLanding(Guid caster, TravelPoint target)
    {
        lock (gate)
        {
            if (BlockedClaim(caster, target))
                return null;
            for (var i = 0; i < 8; i++)
            {
                var angle = i * Math.PI / 4.0;
                var x = target.X + (float)(Math.Cos(angle) * 1.45);
                var z = target.Z + (float)(Math.Sin(angle) * 1.45);
                var surface = (float)WorldTerrain.GroundAt(x, z);
                var atHeight = new TravelPoint(x, target.Y, z);
                if (!BlockedClaim(caster, atHeight) && CanLand(atHeight))
                    return atHeight;
                var grounded = atHeight with { Y = surface };
                if (Math.Abs(surface - target.Y) <= 1.8f && !BlockedClaim(caster, grounded) && CanLand(grounded))
                    return grounded;
            }
            return null;
        }
    }

    public CombatNotice SpendRally(Guid caster, TravelPoint landing, int dust)
    {
        lock (gate)
        {
            if (BlockedClaim(caster, landing) || !CanLand(landing))
                return CombatNotice.RallyLost;
            var profile = Profile(caster);
            if (profile.RuneDust < dust)
                return CombatNotice.NeedRuneDust;
            return ReplaceProfile(profile with { RuneDust = (byte)(profile.RuneDust - dust) })
                ? CombatNotice.Rallied : CombatNotice.TravelSaveFailed;
        }
    }

    private bool BlockedClaim(Guid caster, TravelPoint location) => plots.Any(plot =>
        plot.Contains(Cell(location.X), Cell(location.Z)) && !CanEditPlot(plot, caster));
}
