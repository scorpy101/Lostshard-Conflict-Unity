using System.Windows.Media.Media3D;
using System.Windows;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private static Model3D TownHouse(TownBuilding house)
    {
        var northFacing = house.NorthFacing;
        house = house with { NorthFacing = false };
        var cabin = house == TownLayout.WillowbankCabin;
        var blocks = new Blocks();
        var shapes = new Shapes();
        var x = house.X;
        var z = house.Z;
        var floor = house.Floor;
        var left = x - house.Width / 2;
        var front = z + house.Depth / 2;
        var wall = cabin ? "#CBB18A" : house.Ashwatch ? "#A38B85" : "#A87F59";
        var foundation = house.Ashwatch ? "#675C65" : "#8E999C";
        var beam = house.Ashwatch ? "#664B50" : "#6F513D";
        var cloth = house.Ashwatch ? "#884D5B" : "#42688A";
        var tower = house.Kind == TownBuildingKind.Watchtower;
        var height = house.WallHeight;
        var roof = house.Roof switch
        {
            0 => ("#4D708C", "#698DAB"),
            1 => ("#965D5B", "#B27165"),
            2 => ("#714A59", "#965564"),
            _ => ("#5F4D61", "#826780")
        };
        blocks.Box(left, floor - 0.24, front - house.Depth, house.Width, 0.27, house.Depth, foundation);
        if (!house.HasInterior)
            blocks.Box(left, floor, front - house.Depth, house.Width, height, house.Depth, wall);
        else
        {
            var back = front - house.Depth;
            var low = house.LeftFurnishing;
            var cabinet = house.RightFurnishing;
            blocks.Box(low.X - low.Width / 2, floor + 0.04, low.Z - low.Depth / 2,
                low.Width, low.Height - 0.12, low.Depth, beam);
            blocks.Box(low.X - low.Width / 2, floor + low.Height - 0.12, low.Z - low.Depth / 2,
                low.Width, 0.12, low.Depth, house.Kind == TownBuildingKind.House ? cloth : "#C09A71");
            blocks.Box(cabinet.X - cabinet.Width / 2, floor + 0.04, cabinet.Z - cabinet.Depth / 2,
                cabinet.Width, cabinet.Height, cabinet.Depth, beam);
            for (var shelf = 0; shelf < 3; shelf++)
            {
                var shelfY = floor + 0.19 + 0.38 * shelf;
                blocks.Box(cabinet.X - 0.29, shelfY, cabinet.Z + cabinet.Depth / 2,
                    0.58, 0.26, 0.018, wall);
                blocks.Box(cabinet.X - 0.038, shelfY + 0.10, cabinet.Z + cabinet.Depth / 2 + 0.016,
                    0.076, 0.04, 0.025, "#CBA57C");
            }
            var thickness = TownBuilding.Wall;
            var side = (house.Width - TownBuilding.DoorWidth) / 2;
            blocks.Box(left, floor, back, house.Width, height, thickness, wall);
            blocks.Box(left, floor, back + thickness, thickness, height, house.Depth - 2 * thickness, wall);
            blocks.Box(left + house.Width - thickness, floor, back + thickness, thickness, height, house.Depth - 2 * thickness, wall);
            blocks.Box(left, floor, front - thickness, side, height, thickness, wall);
            blocks.Box(left + side + TownBuilding.DoorWidth, floor, front - thickness, side, height, thickness, wall);
            blocks.Box(left + side, floor + TownBuilding.DoorHeight, front - thickness,
                TownBuilding.DoorWidth, height - TownBuilding.DoorHeight, thickness, wall);
            if (house.ArchedEntry)
            {
                const int segments = 24;
                for (var segment = 0; segment < segments; segment++)
                {
                    var a = -TownBuilding.DoorWidth / 2 + segment * TownBuilding.DoorWidth / segments;
                    var b = a + TownBuilding.DoorWidth / segments;
                    var lowA = floor + house.EntryHeight(a);
                    var lowB = floor + house.EntryHeight(b);
                    var top = floor + TownBuilding.DoorHeight;
                    var outsideA = new Point3D(x + a, lowA, front);
                    var outsideB = new Point3D(x + b, lowB, front);
                    var insideA = outsideA - new Vector3D(0, 0, thickness);
                    var insideB = outsideB - new Vector3D(0, 0, thickness);
                    shapes.Quad(outsideA, outsideB, new(x + b, top, front), new(x + a, top, front), wall);
                    shapes.Quad(insideB, insideA, new(x + a, top, front - thickness), new(x + b, top, front - thickness), wall);
                    shapes.Quad(outsideB, outsideA, insideA, insideB, beam);
                }
            }
            if (house.UpperStory)
            {
                var bottom = floor + TownBuilding.UpperRise - 0.16;
                var stairLeft = x + house.StairLeft;
                var stairRight = stairLeft + TownBuilding.StairWidth;
                var topZ = z + house.StairLanding;
                var footZ = z + house.StairStart;
                var roomLeft = left + thickness;
                var roomRight = left + house.Width - thickness;
                blocks.Box(roomLeft, bottom, back + thickness, roomRight - roomLeft, 0.16, topZ - back - thickness, "#A3825E");
                blocks.Box(roomLeft, bottom, footZ, roomRight - roomLeft, 0.16, front - thickness - footZ, "#A3825E");
                blocks.Box(roomLeft, bottom, topZ, stairLeft - roomLeft, 0.16, footZ - topZ, "#A3825E");
                blocks.Box(stairRight, bottom, topZ, roomRight - stairRight, 0.16, footZ - topZ, "#A3825E");
                for (var step = 0; step < TownBuilding.StairSteps; step++)
                {
                    var top = floor + house.StepTop(step);
                    blocks.Box(stairLeft, top - 0.22, footZ - (step + 1) * house.StairStepDepth,
                        TownBuilding.StairWidth, 0.22, house.StairStepDepth, step % 2 == 0 ? "#B1906E" : "#AB8962");
                }
            }
            if (!house.Ashwatch && !cabin)
            {
                for (var slat = 0; slat < 8; slat++)
                {
                    var y = floor + 0.17 + slat * 0.40;
                    blocks.Box(left, y, back - 0.013, house.Width, 0.038, 0.021, beam);
                    blocks.Box(left - 0.013, y, back, 0.021, 0.038, house.Depth, beam);
                    blocks.Box(left + house.Width - 0.008, y, back, 0.021, 0.038, house.Depth, beam);
                    if (y < floor + TownBuilding.DoorHeight)
                    {
                        blocks.Box(left, y, front - 0.008, side, 0.038, 0.021, beam);
                        blocks.Box(left + side + TownBuilding.DoorWidth, y, front - 0.008, side, 0.038, 0.021, beam);
                    }
                    else
                        blocks.Box(left, y, front - 0.008, house.Width, 0.038, 0.021, beam);
                }
            }
            foreach (var sign in new[] { -1, 1 })
                blocks.Box(x + sign * TownBuilding.DoorWidth / 2 + (sign < 0 ? -0.11 : 0), floor,
                    front - thickness, 0.11, TownBuilding.DoorHeight, thickness + 0.035, beam);
        }
        foreach (var post in new[] { left + 0.05, left + house.Width - 0.20 })
        {
            blocks.Box(post, floor + 0.15, front, 0.19, height, 0.12, beam);
            blocks.Box(post, floor + 0.15, front - house.Depth - 0.08, 0.19, height, 0.12, beam);
        }
        blocks.Box(left, floor + height + 0.16, front + 0.06, house.Width, 0.16, 0.12, beam);

        foreach (var direction in new[] { -1, 1 })
        {
            var wallZ = direction > 0 ? front + 0.012 : front - house.Depth - 0.105;
            if (!house.HasInterior)
                blocks.Box(x - 0.46, floor + 0.03, wallZ, 0.92, 1.97, 0.105, "#604B46");
            foreach (var side in new[] { -1, 1 })
            {
                if (cabin && direction > 0)
                    continue;
                var wx = x + side * house.Width * 0.29 - 0.25;
                var windowY = floor + (tower ? 2.85 : 1.27);
                blocks.Box(wx - 0.07, windowY - 0.08, wallZ, 0.66, 0.76, 0.105, beam);
                blocks.Box(wx, windowY, wallZ + direction * 0.045, 0.52, 0.59, 0.09, "#4E636A");
                blocks.Box(wx + 0.22, windowY, wallZ + direction * 0.065, 0.08, 0.58, 0.09, "#C7AA77");
            }
        }
        if (tower)
        {
            for (var step = 0; step <= 4; step++)
            {
                var width = house.Width + 0.26 - step * 0.60;
                if (width <= 0)
                    break;
                var depth = house.Depth + 0.26 - step * 0.60;
                blocks.Box(x - width / 2, floor + height + 0.25 + step * 0.25, z - depth / 2, width, 0.25, depth,
                    step % 2 == 0 ? roof.Item1 : roof.Item2);
            }
            blocks.Box(x - 0.045, floor + height + 1.25, z - 0.045, 0.09, 1.22, 0.09, beam);
            blocks.Box(x, floor + height + 1.90, z, 0.72, 0.32, 0.065, cloth);
        }
        else
        {
            if (cabin)
                DrawWillowbankRoof(shapes, house, roof, wall);
            else
                shapes.Roof(left - 0.30, left + house.Width + 0.30, front - house.Depth - 0.32, front + 0.32,
                    floor + height - 0.015, floor + height + house.RoofRise, roof.Item1, roof.Item2, wall);
            if (!house.Ashwatch)
            {
                DrawRoofTiles(shapes, x, house.Width / 2 + 0.30, front - house.Depth - 0.32, front + 0.32,
                    floor + height - 0.015, house.RoofRise, roof,
                    cabin ? sample => floor + house.RoofHeightAt(sample, 0.30) : null);
                blocks.Box(x + 0.74, floor + height + 0.42, z - 0.51, 0.54, 1.53, 0.45, foundation);
            }
        }
        if (house.Kind is TownBuildingKind.Bank or TownBuildingKind.Tavern)
        {
            var face = house.Ashwatch ? left - 0.12 : left + house.Width + 0.01;
            blocks.Box(face, floor + 1.12, z - 0.43, 0.11, 1.38, 0.88, cloth);
            for (var i = 0; i < 3; i++)
                shapes.Form(face + 0.04, floor + 1.31 + i * 0.23, z + (i % 2 == 0 ? 0.16 : -0.09), 0.09,
                    0.19, 0.11, "#E6C479", 5);
        }
        var result = new Model3DGroup
        {
            Children =
            {
                blocks.Build(cabin ? ArchitectureMaterials.Willowbank : null, tileBySize: cabin),
                shapes.Build(surfaceMaterial: cabin ? ArchitectureMaterials.Willowbank : null,
                    project: point => new Point(point.X, point.Y + 0.7 * point.Z))
            }
        };
        if (cabin)
            result.Children.Add(DrawWillowbankFacade(house));
        if (northFacing)
            result.Transform = new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 1, 0), 180),
                new Point3D(x, floor, z));
        result.Freeze();
        return result;
    }

    private static void DrawRoofTiles(Shapes shapes, double center, double run, double back, double front,
        double eave, double rise, (string Dark, string Light) roof, Func<double, double>? roofHeight = null)
    {
        const int courses = 9;
        const double length = 0.58;
        const double joint = 0.022;
        foreach (var side in new[] { -1, 1 })
        for (var row = 0; row < courses; row++)
        {
            var outer = center + side * run * (1 - row / (double)courses);
            var inner = center + side * run * (1 - (row + 1) / (double)courses);
            var start = back - (row % 2) * length / 2;
            for (var tile = 0; start + tile * length < front; tile++)
            {
                var near = Math.Max(back, start + tile * length + joint);
                var far = Math.Min(front, start + (tile + 1) * length);
                if (far - near < joint)
                    continue;
                var outside = Height(outer) + 0.064;
                var inside = Height(inner) + 0.019;
                var a = new Point3D(outer, outside, near);
                var b = new Point3D(outer, outside, far);
                var c = new Point3D(inner, inside, far);
                var d = new Point3D(inner, inside, near);
                var color = (tile * 13 + row * 7) % 9 < 3 ? roof.Dark : roof.Light;
                if (side < 0)
                    shapes.Quad(a, b, c, d, color);
                else
                    shapes.Quad(d, c, b, a, color);
                var lipA = new Point3D(outer, Height(outer) + 0.012, near);
                var lipB = new Point3D(outer, Height(outer) + 0.012, far);
                if (side < 0)
                    shapes.Quad(lipA, lipB, b, a, roof.Dark);
                else
                    shapes.Quad(lipB, lipA, a, b, roof.Dark);
            }
        }

        double Height(double x) => roofHeight?.Invoke(x) ?? eave + rise * (1 - Math.Abs(x - center) / run);
    }

    private static Model3D DrawOrderMerchant(OrderVendor vendor)
    {
        var color = vendor.Trade switch
        {
            OrderTrade.Equipment => "#53667D", OrderTrade.Meals => "#855B50", _ => "#527C82"
        };
        var stand = new Blocks();
        stand.Box(vendor.X - 0.57, vendor.Floor, vendor.Z - 0.29, 1.14, 0.28, 0.66, "#8D6D55");
        var group = new Model3DGroup
        {
            Children =
            {
                stand.Build(), AtTownPoint(VendorModel(color), vendor.X, vendor.CounterZ, 180),
                AtTownPoint(Character(NpcSpecies(vendor.Name), TownRole.Vendor, detail: 16).Model, vendor.X, vendor.Z, 180,
                    playerScale: true, floor: vendor.Floor + 0.28)
            }
        };
        group.Freeze();
        return group;
    }

    private static Model3D AtTownPoint(Model3D mesh, double x, double z, double yaw = 0, bool playerScale = false, double? floor = null)
    {
        var result = new Model3DGroup
        {
            Transform = playerScale
                ? new Transform3DGroup { Children = { new ScaleTransform3D(PlayerPose.AvatarScale, PlayerPose.AvatarScale, PlayerPose.AvatarScale), Located(new Point3D(x, floor ?? GroundAt(x, z), z), yaw) } }
                : Located(new Point3D(x, floor ?? GroundAt(x, z), z), yaw)
        };
        result.Children.Add(mesh);
        result.Freeze();
        return result;
    }

    private static Model3D WorkbenchModel()
    {
        var blocks = new Blocks();
        foreach (var x in new[] { -0.44, 0.32 })
            blocks.Box(x, -0.12, -0.29, 0.13, 0.91, 0.58, "#735748");
        blocks.Box(-0.60, 0.78, -0.39, 1.20, 0.18, 0.78, "#BB9168");
        blocks.Box(-0.19, 0.96, -0.11, 0.38, 0.13, 0.23, "#879699");
        return blocks.Build();
    }
}
