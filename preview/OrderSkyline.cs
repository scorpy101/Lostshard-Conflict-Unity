using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private readonly Dictionary<(int X, int Z), Model3DGroup> orderSkyline = [];

    private Model3DGroup? DistantOrderSector(int chunkX, int chunkZ)
    {
        var key = (chunkX, chunkZ);
        if (orderSkyline.TryGetValue(key, out var existing))
            return existing;
        var left = chunkX * ChunkSize;
        var near = chunkZ * ChunkSize;
        var perimeter = TownLandmarks.OrderPerimeter;
        var district = TownLandmarks.OrderDistrict;
        var wallsVisible = perimeter.IntersectsFootprint(left, left + ChunkSize, near, near + ChunkSize);
        var districtVisible = district.IntersectsFootprint(left, left + ChunkSize, near, near + ChunkSize);
        var crownVisible = WithinChunk(OrderSpiralWalk.CenterX, OrderSpiralWalk.CenterZ, chunkX, chunkZ);
        if (!wallsVisible && !districtVisible && !crownVisible)
            return null;

        var model = new Model3DGroup();
        if (wallsVisible)
            model.Children.Add(DrawImportedLandmark(perimeter, key, distant: true));
        if (districtVisible)
            model.Children.Add(DrawImportedLandmark(district, key, distant: true));
        if (crownVisible)
        {
            model.Children.Add(DrawImportedLandmark(TownLandmarks.Order, distant: true));
            var foliage = new Shapes(6);
            foreach (var (x, z) in TownLandmarks.CrownTrees)
                foliage.Ellipsoid(x, OrderSpiralWalk.GardenFloor + 1.78, z, 1.0, 1.15, 1.0, "#748367", 6);
            model.Children.Add(foliage.Build());
        }
        model.Freeze();
        orderSkyline.Add(key, model);
        return model;
    }

    private void CaptureOrderSkylineFrame(int frame)
    {
        if (frame == 0)
        {
            StartPlay(false);
            options = options with { ShortView = true };
            activeChunk = null;
            position = new Point3D(4.4, GroundAt(4.4, -18), -18);
            yaw = -0.03;
            pitch = 0.08;
        }
        if (frame == 35)
        {
            position = new Point3D(3.1, GroundAt(3.1, 23.1), 23.1);
            yaw = -0.02;
            pitch = 0.12;
        }
        ViewPlayer();
        var key = ForestRules.ChunkAt(OrderSpiralWalk.CenterX, OrderSpiralWalk.CenterZ);
        if (frame is 0 or 35 &&
            (distantTerrain.Content is not Model3DGroup landscape ||
             !orderSkyline.TryGetValue(key, out var skyline) ||
             landscape.Children.Contains(skyline) != (frame == 0) ||
             visibleTerrain.ContainsKey(key) != (frame == 35)))
            throw new InvalidOperationException("Order's fuller district did not replace its distant silhouette.");
    }
}
