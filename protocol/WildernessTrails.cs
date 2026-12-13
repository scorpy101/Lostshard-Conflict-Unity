namespace Lostshard.Protocol;

public readonly record struct TrailPoint(double X, double Z);

public sealed class WildernessTrail(int ruinId, TrailPoint[] points)
{
    public int RuinId { get; } = ruinId;
    public ReadOnlySpan<TrailPoint> Points => points;
}

public sealed class WildernessTrails
{
    private const double Step = 1.5;
    private const int Bound = 90;
    private const double MaxGrade = 0.57, TrailWidth = 1.18;
    private static readonly Dictionary<ushort, TreeState> Uncut = [];
    private static readonly (int X, int Z)[] Directions =
        [(1, 0), (0, 1), (-1, 0), (0, -1), (1, 1), (-1, 1), (-1, -1), (1, -1)];

    private static readonly Lazy<TrailPoint[]> overland = new(MakeOverlandCrossing);
    private readonly WildernessTrail[] trails;
    private readonly HashSet<(int X, int Z)> paintedCells = [];
    public ReadOnlySpan<WildernessTrail> Routes => trails;
    public ReadOnlySpan<TrailPoint> OverlandCrossing => overland.Value;
    public bool Covers(int x, int z) => paintedCells.Contains((x, z));

    internal WildernessTrails(WildernessRuin[] ruins)
    {
        var built = new List<WildernessTrail>();
        var edges = new Dictionary<((int X, int Z) A, (int X, int Z) B), double>();
        var mainRoad = OverlandCrossing;
        for (var i = 1; i < mainRoad.Length; i++)
            MarkTrail(mainRoad[i - 1], mainRoad[i]);
        foreach (var ruin in ruins)
        {
            var (x, z) = ruin.LocalToWorld(0, 3.65);
            var doorway = new TrailPoint(x, z);
            var anchor = Anchor(ruin);
            var route = FindRoute(anchor, doorway, edges);
            if (route.Length < 2)
                continue;
            built.Add(new WildernessTrail(ruin.Id, route));
            for (var i = 1; i < route.Length; i++)
                MarkTrail(route[i - 1], route[i]);
        }
        trails = built.ToArray();
    }

    private static TrailPoint[] MakeOverlandCrossing()
    {
        var source = PublicCrossing.Order.Arrival;
        var origin = new TrailPoint(source.X, source.Z);
        var destination = ChaosCavern.Skull.Surface;
        var edges = new Dictionary<((int X, int Z) A, (int X, int Z) B), double>();
        var path = FindRoute(origin, new TrailPoint(destination.X, destination.Z), edges);
        if (path.Length >= 2)
            return path;
        destination = ChaosCavern.Back.Surface;
        return FindRoute(origin, new TrailPoint(destination.X, destination.Z), edges);
    }

    private static TrailPoint Anchor(WildernessRuin ruin)
    {
        if (ruin.Z < 0)
        {
            if (ruin.X > 0)
                return new(25.5, -31.0);
            const double roadZ = 5;
            return new(2.6 + Math.Sin(roadZ * 0.13) * 2, roadZ);
        }
        return ruin.X < 0
            ? new(OrderPlan.X(-40.5), OrderPlan.Z(29.75))
            : new(OrderPlan.X(47.7), OrderPlan.Z(51.74));
    }

    private static TrailPoint[] FindRoute(TrailPoint anchor, TrailPoint doorway,
        Dictionary<((int X, int Z) A, (int X, int Z) B), double> edges)
    {
        var start = Connect(anchor);
        var end = Connect(doorway);
        if (start is not { } source || end is not { } goal)
            return [];

        var queue = new PriorityQueue<((int X, int Z) Tile, double Cost), (double Score, int Tie)>();
        var prior = new Dictionary<(int X, int Z), (int X, int Z)>();
        var costs = new Dictionary<(int X, int Z), double> { [source] = 0 };
        var order = 0;
        queue.Enqueue((source, 0), (Estimate(source, goal), order++));
        while (queue.TryDequeue(out var item, out _))
        {
            var (tile, cost) = item;
            if (cost > costs[tile])
                continue;
            if (tile == goal)
            {
                var path = new List<TrailPoint> { doorway, Point(goal) };
                while (tile != source)
                {
                    tile = prior[tile];
                    path.Add(Point(tile));
                }
                path.Add(anchor);
                path.Reverse();
                return path.ToArray();
            }
            foreach (var (dx, dz) in Directions)
            {
                var neighbor = (X: tile.X + dx, Z: tile.Z + dz);
                if (Math.Abs(neighbor.X) > Bound || Math.Abs(neighbor.Z) > Bound)
                    continue;
                var key = tile.CompareTo(neighbor) < 0 ? (tile, neighbor) : (neighbor, tile);
                if (!edges.TryGetValue(key, out var edge))
                    edges[key] = edge = SegmentCost(Point(key.Item1), Point(key.Item2));
                var next = cost + edge;
                if (!double.IsFinite(next) || costs.TryGetValue(neighbor, out var saved) && next >= saved)
                    continue;
                costs[neighbor] = next;
                prior[neighbor] = tile;
                queue.Enqueue((neighbor, next), (next + Estimate(neighbor, goal), order++));
            }
        }
        return [];

        static (int X, int Z)? Connect(TrailPoint point)
        {
            var x = (int)Math.Round(point.X / Step);
            var z = (int)Math.Round(point.Z / Step);
            var best = double.PositiveInfinity;
            (int X, int Z)? candidate = null;
            for (var dx = -4; dx <= 4; dx++)
            for (var dz = -4; dz <= 4; dz++)
            {
                var node = (x + dx, z + dz);
                var score = SegmentCost(point, Point(node));
                if (score < best)
                {
                    best = score;
                    candidate = node;
                }
            }
            return candidate;
        }

        static double Estimate((int X, int Z) a, (int X, int Z) b)
        {
            var x = a.X - b.X;
            var z = a.Z - b.Z;
            return Step * Math.Sqrt(x * x + z * z);
        }

        static TrailPoint Point((int X, int Z) node) => new(node.X * Step, node.Z * Step);
    }

    public static bool Walkable(TrailPoint from, TrailPoint to) => double.IsFinite(SegmentCost(from, to));

    private static double SegmentCost(TrailPoint from, TrailPoint to)
    {
        var dx = to.X - from.X;
        var dz = to.Z - from.Z;
        var length = Math.Sqrt(dx * dx + dz * dz);
        var parts = Math.Max(1, (int)Math.Ceiling(length / 0.55));
        var limit = Math.Max(0.06, length / parts * MaxGrade);
        var previous = WorldTerrain.GroundAt(from.X, from.Z);
        var climb = 0.0;
        for (var part = 0; part <= parts; part++)
        {
            var t = (double)part / parts;
            var x = from.X + dx * t;
            var z = from.Z + dz * t;
            var ground = WorldTerrain.GroundAt(x, z);
            var grade = Math.Abs(ground - previous);
            if (grade > limit || WorldTerrain.InRiver(x, z) && !WorldTerrain.OnBridge(x, z) ||
                OrderPlan.Contains(x, z) && TownLayout.Paving(x, z) is null ||
                ForestRules.BlocksBody(x, ground, z, Uncut) ||
                TownLayout.SolidStructure(x, ground + 0.9, z, 0.32))
                return double.PositiveInfinity;
            climb += grade;
            previous = ground;
        }
        return length + climb * 2.8;
    }

    private void MarkTrail(TrailPoint a, TrailPoint b)
    {
        var minX = TerrainCell.Index(Math.Min(a.X, b.X) - TrailWidth);
        var maxX = TerrainCell.Index(Math.Max(a.X, b.X) + TrailWidth);
        var minZ = TerrainCell.Index(Math.Min(a.Z, b.Z) - TrailWidth);
        var maxZ = TerrainCell.Index(Math.Max(a.Z, b.Z) + TrailWidth);
        var dx = b.X - a.X;
        var dz = b.Z - a.Z;
        var length = dx * dx + dz * dz;
        for (var x = minX; x <= maxX; x++)
        for (var z = minZ; z <= maxZ; z++)
        {
            var across = (x + 0.5) * TerrainCell.Size - a.X;
            var along = (z + 0.5) * TerrainCell.Size - a.Z;
            var t = length < 0.0001 ? 0 : Math.Clamp((across * dx + along * dz) / length, 0, 1);
            var offsetX = across - t * dx;
            var offsetZ = along - t * dz;
            if (offsetX * offsetX + offsetZ * offsetZ <= TrailWidth * TrailWidth)
                paintedCells.Add((x, z));
        }
    }
}
