using System.Windows.Media.Media3D;
using System.Windows;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private static Point3D WillowbankLantern
    {
        get
        {
            var house = TownLayout.WillowbankCabin;
            return new Point3D(house.X, house.Floor + TownBuilding.DoorHeight + 0.38, house.DoorZ + 0.29);
        }
    }

    private static Model3DGroup DrawWillowbankFacade(TownBuilding house)
    {
        const string oak = "#AB7448", trim = "#785034", iron = "#534238";
        var stones = new[] { "#B4A28B", "#C7B69D", "#A59783", "#C0AB90" };
        var blocks = new Blocks();
        var carving = new Shapes(10);
        var lights = new Shapes(8);
        var left = house.X - house.Width / 2;
        var front = house.DoorZ;
        var floor = house.Floor;
        var opening = TownBuilding.DoorWidth / 2;

        for (var course = 0; course < 3; course++)
        for (var tile = 0; tile < 12; tile++)
        {
            var start = left + 0.04 + tile * 0.57 + (course % 2) * 0.20;
            var end = Math.Min(start + 0.54, left + house.Width - 0.04);
            if (end <= start || (start < house.X + opening && end > house.X - opening))
                continue;
            blocks.Box(start, floor - 0.10 + course * 0.28, front - 0.025,
                end - start, 0.253, 0.092, stones[(tile * 7 + course) % stones.Length]);
        }

        foreach (var side in new[] { -1, 1 })
        {
            var post = house.X + side * (opening + 0.15);
            blocks.Box(post - 0.15, floor + 0.025, front - 0.036, 0.30, TownBuilding.ArchSpring - 0.02, 0.195, oak);
            blocks.Box(post - 0.17, floor + 0.025, front + 0.005, 0.34, 0.39, 0.17, stones[1]);

            var window = house.X + side * 2.13;
            blocks.Box(window - 0.66, floor + 1.15, front, 1.32, 1.22, 0.13, trim);
            carving.Quad(new(window - 0.56, floor + 1.24, front + 0.132), new(window + 0.56, floor + 1.24, front + 0.132),
                new(window + 0.56, floor + 2.28, front + 0.132), new(window - 0.56, floor + 2.28, front + 0.132), "#9B6D46");
            carving.Quad(new(window - 0.49, floor + 1.35, front + 0.135), new(window - 0.32, floor + 1.35, front + 0.135),
                new(window + 0.36, floor + 2.24, front + 0.135), new(window + 0.21, floor + 2.24, front + 0.135), "#BC9466");
            blocks.Box(window - 0.033, floor + 1.22, front + 0.132, 0.066, 1.08, 0.027, oak);
            blocks.Box(window - 0.58, floor + 1.76, front + 0.132, 1.16, 0.066, 0.027, oak);
            blocks.Box(window - 0.73, floor + 1.09, front + 0.009, 1.46, 0.13, 0.24, oak);

            for (var bloom = 0; bloom < 6; bloom++)
            {
                var x = window - 0.55 + 0.22 * bloom;
                var y = floor + 1.15 + (bloom % 3) * 0.035;
                carving.Ellipsoid(x, y, front + 0.226, 0.11, 0.10, 0.09, "#608049", 7);
                carving.Ellipsoid(x, y + 0.09, front + 0.24, 0.06, 0.035, 0.052,
                    bloom % 2 == 0 ? "#F2E4AC" : "#DDA44C", 7);
            }
        }

        Arch(floor + TownBuilding.ArchSpring, opening, opening + 0.28, front + 0.16, oak);
        Arch(floor + TownBuilding.ArchSpring, opening + 0.22, opening + 0.29, front + 0.172, trim);
        var attic = floor + house.WallHeight + 0.22;
        const double atticRadius = 0.94;
        var atticFace = front + 0.352;
        Arch(attic + 0.28, atticRadius, atticRadius + 0.13, atticFace + 0.018, oak, 0.74);
        blocks.Box(house.X - atticRadius - 0.13, attic - 0.11, atticFace - 0.08,
            2 * (atticRadius + 0.13), 0.13, 0.20, oak);
        foreach (var side in new[] { -1, 1 })
            blocks.Box(house.X + side * atticRadius - 0.055, attic, atticFace - 0.045, 0.11, 0.30, 0.10, trim);
        for (var panel = 0; panel < 18; panel++)
        {
            var start = -atticRadius + panel * 2 * atticRadius / 18;
            var end = start + 2 * atticRadius / 18;
            double Top(double x) => attic + 0.28 + 0.74 * Math.Sqrt(Math.Max(0, atticRadius * atticRadius - x * x));
            carving.Quad(new(house.X + start, attic, atticFace), new(house.X + end, attic, atticFace),
                new(house.X + end, Top(end), atticFace), new(house.X + start, Top(start), atticFace),
                panel < 9 ? "#987356" : "#AB8563");
        }
        blocks.Box(house.X - 0.042, attic, atticFace + 0.008, 0.084, 0.97, 0.06, trim);
        blocks.Box(house.X - atticRadius, attic + 0.25, atticFace + 0.008, 2 * atticRadius, 0.066, 0.06, oak);

        var lantern = WillowbankLantern;
        var lanternY = lantern.Y - 0.12;
        blocks.Box(house.X - 0.028, lanternY + 0.23, front + 0.12, 0.056, 0.31, 0.055, iron);
        blocks.Box(house.X - 0.145, lanternY + 0.21, front + 0.095, 0.29, 0.08, 0.21, iron);
        blocks.Box(house.X - 0.145, lanternY - 0.05, front + 0.095, 0.29, 0.075, 0.21, iron);
        lights.Ellipsoid(lantern.X, lantern.Y, lantern.Z, 0.112, 0.125, 0.088, "#FFE0A1", 10);

        return new Model3DGroup
        {
            Children =
            {
                blocks.Build(ArchitectureMaterials.Willowbank, tileBySize: true),
                carving.Build(surfaceMaterial: ArchitectureMaterials.Willowbank,
                    project: point => new Point(point.X, -point.Y)),
                lights.Build(emissive: true)
            }
        };

        void Arch(double spring, double inner, double outer, double depth, string color, double rise = 1)
        {
            const int segments = 24;
            for (var segment = 0; segment < segments; segment++)
            {
                var a = segment * Math.PI / segments;
                var b = (segment + 1) * Math.PI / segments;
                carving.Quad(Point(a, outer, depth), Point(b, outer, depth),
                    Point(b, inner, depth), Point(a, inner, depth), color);
                carving.Quad(Point(a, inner, depth), Point(b, inner, depth),
                    Point(b, inner, depth - 0.13), Point(a, inner, depth - 0.13), trim);
            }

            Point3D Point(double angle, double radius, double z) =>
                new(house.X + Math.Cos(angle) * radius, spring + Math.Sin(angle) * radius * rise, z);
        }
    }

    private void CaptureWillowbankFrame(int frame)
    {
        var cabin = TownLayout.WillowbankCabin;
        if (frame == 0)
        {
            StartPlay(false);
            if (cabin.Solid(cabin.X, cabin.Floor + 2.42, cabin.DoorZ - 0.08, 0) ||
                !cabin.Solid(cabin.X + 0.66, cabin.Floor + 2.42, cabin.DoorZ - 0.08, 0))
                throw new InvalidOperationException("The arched entry did not match the cottage collision.");
            var x = cabin.X - 4.8;
            var z = cabin.DoorZ + 4.5;
            position = new Point3D(x, GroundAt(x, z), z);
            var face = new Point3D(cabin.X, cabin.Floor + cabin.TotalHeight * 0.49, cabin.DoorZ) - CombatEye();
            yaw = Math.Atan2(face.X, face.Z);
            pitch = Math.Atan2(face.Y, Math.Sqrt(face.X * face.X + face.Z * face.Z));
        }
        if (frame == 16)
        {
            skyPhase = 192;
            nextLightUpdate = 0;
        }
        if (frame == 28)
        {
            skyPhase = Daylight.Noon;
            nextLightUpdate = 0;
            position = GroundPoint(cabin.X, cabin.DoorZ + 1.4);
            lastFooting = position;
            yaw = Math.PI;
            pitch = 0;
            grounded = true;
        }
        if (frame is >= 29 and <= 64)
            for (var tick = 0; tick < 5; tick++)
                Step(1, 0, 1.7, 0.0125);
        if (frame == 65 && (position.Z > cabin.DoorZ - 1.5 || Math.Abs(position.Y - cabin.Floor) > 0.10))
            throw new InvalidOperationException($"The dressed Willowbank cottage entrance is blocked: {position}.");
        ViewPlayer();
        if (frame == 16 && (nearbyLamp.Content != willowbankGlow || willowbankGlow.Color.R < 200))
            throw new InvalidOperationException("The Willowbank lantern did not illuminate the cottage at night.");
    }
}
