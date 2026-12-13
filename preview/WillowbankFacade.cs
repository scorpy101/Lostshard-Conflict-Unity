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
        DrawWillowbankBeds(blocks, carving);
        DressWillowbankRoadside(house, blocks, carving);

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

    private static void DressWillowbankRoadside(TownBuilding house, Blocks blocks, Shapes carving)
    {
        var back = house.DoorZ - house.Depth;
        var floor = house.Floor;
        var left = house.X - house.Width / 2;
        const string oak = "#AB7448", darkOak = "#785034";
        const int stones = 12;
        var stoneWidth = house.Width / stones;
        for (var course = 0; course < 3; course++)
        for (var stone = 0; stone <= stones; stone++)
        {
            var start = Math.Max(0, (stone - course % 2 * 0.5) * stoneWidth);
            var end = Math.Min(house.Width, (stone + 1 - course % 2 * 0.5) * stoneWidth);
            if (end - start > 0.02)
                blocks.Box(left + start, floor - 0.13 + course * 0.272, back - 0.126,
                    end - start - 0.014, 0.254, 0.148, (stone + course) % 3 == 0 ? "#C4AF92" : "#AD9C84");
        }

        var sill = floor + house.WallHeight + 0.13;
        var panelZ = back - 0.236;
        const double panelWidth = 0.76, spring = 0.35;
        for (var segment = 0; segment < 18; segment++)
        {
            var a = -panelWidth + 2 * panelWidth * segment / 18;
            var b = -panelWidth + 2 * panelWidth * (segment + 1) / 18;
            var topA = sill + spring + 0.60 * Math.Sqrt(Math.Max(0, 1 - a * a / (panelWidth * panelWidth)));
            var topB = sill + spring + 0.60 * Math.Sqrt(Math.Max(0, 1 - b * b / (panelWidth * panelWidth)));
            var lowA = new Point3D(house.X + a, sill, panelZ);
            var lowB = new Point3D(house.X + b, sill, panelZ);
            var highB = new Point3D(house.X + b, topB, panelZ);
            var highA = new Point3D(house.X + a, topA, panelZ);
            var trim = new Vector3D(0, 0, -0.022);
            var lintel = new Vector3D(0, 0.105, 0);
            carving.Quad(lowB, lowA, highA, highB, segment < 9 ? "#997044" : "#B18556");
            carving.Quad(highB + trim, highA + trim, highA + trim + lintel, highB + trim + lintel, oak);
        }
        blocks.Box(house.X - 0.83, sill - 0.085, panelZ - 0.053, 1.66, 0.11, 0.17, oak);
        blocks.Box(house.X - 0.043, sill, panelZ - 0.053, 0.086, 0.94, 0.067, darkOak);
        blocks.Box(house.X - panelWidth, sill + 0.29, panelZ - 0.051, 2 * panelWidth, 0.074, 0.063, darkOak);
        foreach (var offset in new[] { -1.08, 0.0, 1.08 })
            blocks.Box(house.X + offset - 0.063, floor + 0.20, back - 0.12, 0.126, house.WallHeight - 0.20, 0.13, darkOak);
        foreach (var height in new[] { 0.70, 2.58, 3.73 })
            blocks.Box(left, floor + height, back - 0.10, house.Width, 0.13, 0.12, oak);
        foreach (var face in new[] { left - 0.078, left + house.Width - 0.01 })
        {
            foreach (var height in new[] { 0.71, 3.73 })
                blocks.Box(face, floor + height, back, 0.088, 0.15, house.Depth, oak);
            for (var bay = 1; bay < 3; bay++)
                blocks.Box(face, floor + 0.65, back + house.Depth * bay / 3 - 0.076,
                    0.088, 3.1, 0.152, darkOak);
        }
    }

    private static void DrawWillowbankRoof(Shapes shapes, TownBuilding house,
        (string Dark, string Light) roof, string wall)
    {
        const int bays = 18;
        var run = house.Width / 2 + 0.30;
        var front = house.DoorZ + 0.32;
        var back = house.DoorZ - house.Depth - 0.32;
        var eave = house.Floor + house.WallHeight;
        // Close the underside of the overhang so it reads as timber from the path and indoors.
        shapes.Quad(new(house.X - run, eave - 0.02, back), new(house.X + run, eave - 0.02, back),
            new(house.X + run, eave - 0.02, front), new(house.X - run, eave - 0.02, front), "#785034");
        for (var bay = 0; bay < bays; bay++)
        {
            var left = house.X + (2.0 * bay / bays - 1) * run;
            var right = house.X + (2.0 * (bay + 1) / bays - 1) * run;
            var leftTop = house.Floor + house.RoofHeightAt(left, 0.30);
            var rightTop = house.Floor + house.RoofHeightAt(right, 0.30);
            shapes.Quad(new(left, leftTop, back), new(left, leftTop, front),
                new(right, rightTop, front), new(right, rightTop, back), bay < bays / 2 ? roof.Dark : roof.Light);

            Gable(front - 0.095, wall);
            Gable(back + 0.095, wall);
            var trim = front + 0.018;
            shapes.Quad(new(left, leftTop - 0.16, trim), new(right, rightTop - 0.16, trim),
                new(right, rightTop + 0.04, trim), new(left, leftTop + 0.04, trim), "#AB7448");
            shapes.Quad(new(left, leftTop + 0.04, trim), new(right, rightTop + 0.04, trim),
                new(right, rightTop + 0.04, front - 0.16), new(left, leftTop + 0.04, front - 0.16), "#785034");

            var rearTrim = back - 0.018;
            shapes.Quad(new(right, rightTop - 0.16, rearTrim), new(left, leftTop - 0.16, rearTrim),
                new(left, leftTop + 0.04, rearTrim), new(right, rightTop + 0.04, rearTrim), "#AB7448");
            shapes.Quad(new(left, leftTop + 0.04, back + 0.16), new(right, rightTop + 0.04, back + 0.16),
                new(right, rightTop + 0.04, rearTrim), new(left, leftTop + 0.04, rearTrim), "#785034");

            void Gable(double z, string color)
            {
                var a = new Point3D(left, eave - 0.06, z);
                var b = new Point3D(right, eave - 0.06, z);
                var c = new Point3D(right, rightTop, z);
                var d = new Point3D(left, leftTop, z);
                if (z > house.Z)
                    shapes.Quad(a, b, c, d, color);
                else
                    shapes.Quad(d, c, b, a, color);
            }
        }
    }

    private static void DrawWillowbankBeds(Blocks blocks, Shapes plants)
    {
        var random = new Random(751);
        foreach (var bed in TownLayout.WillowbankBeds)
        {
            var left = bed.X - bed.Width / 2;
            var back = bed.Z - bed.Depth / 2;
            var bottom = TownLayout.WillowbankBedBase(bed);
            var top = bottom + bed.Height;
            const double rim = 0.085;
            blocks.Box(left, bottom - 0.12, back, bed.Width, 0.24, bed.Depth, "#A59783");
            blocks.Box(left, bottom + 0.12, back, bed.Width, 0.15, bed.Depth, "#785034");
            blocks.Box(left, bottom + 0.287, back, bed.Width, 0.13, bed.Depth, "#AB7448");
            blocks.Box(left, top - rim, back, bed.Width, rim, rim, "#AB7448");
            blocks.Box(left, top - rim, back + bed.Depth - rim, bed.Width, rim, rim, "#AB7448");
            blocks.Box(left + rim, top - 0.15, back + rim, bed.Width - 2 * rim, 0.08, bed.Depth - 2 * rim, "#534238");
            foreach (var post in new[] { left, left + bed.Width - 0.12 })
                blocks.Box(post, bottom + 0.10, back, 0.12, bed.Height - 0.10, bed.Depth, "#785034");

            for (var bloom = 0; bloom < 19; bloom++)
            {
                var x = left + 0.15 + random.NextDouble() * (bed.Width - 0.30);
                var z = back + 0.14 + random.NextDouble() * (bed.Depth - 0.28);
                var y = top - 0.072;
                var height = 0.15 + random.NextDouble() * 0.32;
                var turn = random.NextDouble() * Math.Tau;
                var direction = new Vector3D(Math.Cos(turn), 0, Math.Sin(turn));
                var root = new Point3D(x, y, z);
                var end = root + direction * 0.035 + new Vector3D(0, height, 0);
                var across = new Vector3D(-direction.Z, 0, direction.X);
                plants.Triangle(root - across * 0.015, root + across * 0.015, end, "#668246");
                plants.Triangle(root + across * 0.015, root - across * 0.015, end, "#668246");
                GardenLeaf(plants, root + new Vector3D(0, height * 0.40, 0), direction, 0.12, "#6D8648");
                GardenLeaf(plants, root + new Vector3D(0, height * 0.58, 0), -direction, 0.09, "#879B53");

                if (bloom % 4 == 0)
                {
                    for (var bud = 0; bud < 4; bud++)
                        plants.Ellipsoid(end.X, end.Y + bud * 0.040, end.Z,
                            0.042 - bud * 0.006, 0.028, 0.044 - bud * 0.006, bud % 2 == 0 ? "#9170BC" : "#B78BCD", 7);
                    continue;
                }
                for (var petal = 0; petal < 5; petal++)
                {
                    var a = turn + petal * Math.Tau / 5;
                    plants.Ellipsoid(end.X + Math.Cos(a) * 0.043, end.Y, end.Z + Math.Sin(a) * 0.043,
                        0.031, 0.017, 0.031, bloom % 3 == 0 ? "#E6BB52" : "#F4E9CB", 6);
                }
                plants.Ellipsoid(end.X, end.Y + 0.008, end.Z, 0.033, 0.024, 0.033, "#B97D34", 7);
            }
        }
    }

    private static void GardenLeaf(Shapes plants, Point3D root, Vector3D direction, double length, string color)
    {
        var across = new Vector3D(-direction.Z, 0, direction.X) * (length * 0.24);
        var center = root + direction * (length * 0.5) + new Vector3D(0, 0.025, 0);
        var tip = root + direction * length + new Vector3D(0, 0.044, 0);
        plants.Quad(root, center - across, tip, center + across, color);
        plants.Quad(center + across, tip, center - across, root, color);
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
            var outerRoof = cabin.X + cabin.Width * 0.44;
            var roofHeight = cabin.Floor + cabin.RoofHeightAt(outerRoof, 0.30);
            if (!cabin.Solid(outerRoof, roofHeight - 0.10, cabin.Z, 0) ||
                cabin.Solid(outerRoof, roofHeight + 0.18, cabin.Z, 0))
                throw new InvalidOperationException("The curved roof did not match cottage collision.");
            foreach (var bed in TownLayout.WillowbankBeds)
            {
                var floor = TownLayout.WillowbankBedBase(bed);
                if (!TownLayout.SolidStructure(bed.X, floor + 0.22, bed.Z) ||
                    Math.Abs(TownLayout.BuildingSupport(bed.X, bed.Z, floor + 0.60) - (floor + bed.Height)) > 0.01 ||
                    !ExcavationRules.Reserved(TerrainCell.At(bed.X, floor - 0.10, bed.Z)))
                    throw new InvalidOperationException("The Willowbank planting bed needs solid, protected footing.");
            }
            FrameCottage(5.4, 5.5);
        }
        if (frame == 16)
        {
            FrameCottage(4.8, 4.5);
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

        void FrameCottage(double west, double forward)
        {
            position = GroundPoint(cabin.X - west, cabin.DoorZ + forward);
            var face = new Point3D(cabin.X, cabin.Floor + cabin.TotalHeight * 0.49, cabin.DoorZ) - CombatEye();
            yaw = Math.Atan2(face.X, face.Z);
            pitch = Math.Atan2(face.Y, Math.Sqrt(face.X * face.X + face.Z * face.Z));
        }
    }
}
