using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed class LootPileVisual
{
    private const double Duration = 0.48;
    private readonly record struct Piece(TranslateTransform3D Position, AxisAngleRotation3D Spin,
        double X, double Y, double Z, double RestAngle);

    private static readonly Model3D coin = MakeCoin();
    private static readonly Model3D meat = MakeMeat();
    private static readonly Model3D feather = MakeFeather();
    private static readonly Model3D ember = MakeEmber();
    private static readonly Model3D berries = MakeBerries();
    private static readonly Model3D petal = MakePetal();
    private static readonly Model3D material = MakeMaterial();
    private static readonly Model3D equipment = MakeEquipment();
    private static readonly Model3D scroll = MakeScroll();
    private static readonly Material shadow = MakeShadowMaterial();
    private readonly Piece[] pieces;
    private double age;
    internal Model3DGroup Model { get; } = new();

    internal LootPileVisual(CreaturePose pose, bool scatter) :
        this(new TravelPoint(pose.X, pose.Y, pose.Z), pose.Id * 2.399963, CreatureGoods(pose.Kind), scatter)
    {
    }

    internal LootPileVisual(TravelPoint origin, int gold, LootKind kinds, bool scatter) :
        this(origin, origin.X * 0.43 + origin.Z * 0.67, PlayerGoods(gold, kinds), scatter)
    {
    }

    private static Model3D[] CreatureGoods(CreatureKind kind) => kind switch
    {
        CreatureKind.Briarback => [meat, coin, coin, ember, petal],
        CreatureKind.Cragwolf => [coin, coin, ember, feather, petal],
        CreatureKind.Emberwisp => [ember, ember, coin, coin, petal],
        CreatureKind.Fieldhen => [feather, feather, meat],
        _ => [meat, berries]
    };

    private static Model3D[] PlayerGoods(int gold, LootKind kinds)
    {
        var goods = new List<Model3D>(7);
        if (gold > 0)
        {
            goods.Add(coin);
            if (gold > 4) goods.Add(coin);
        }
        if (kinds.HasFlag(LootKind.Materials)) goods.Add(material);
        if (kinds.HasFlag(LootKind.Equipment)) goods.Add(equipment);
        if (kinds.HasFlag(LootKind.Food)) goods.Add(meat);
        if (kinds.HasFlag(LootKind.Reagents)) goods.Add(feather);
        if (kinds.HasFlag(LootKind.Scrolls)) goods.Add(scroll);
        return goods.ToArray();
    }

    private LootPileVisual(TravelPoint origin, double angle, Model3D[] goods, bool scatter)
    {
        pieces = new Piece[goods.Length];
        var shadowMeshes = new Model3DGroup();
        for (var i = 0; i < goods.Length; i++)
        {
            var distance = i == 0 ? 0.07 : 0.24 + (i % 2) * 0.14;
            var x = Math.Cos(angle) * distance;
            var z = Math.Sin(angle) * distance;
            var ground = WorldTerrain.GroundAt(origin.X + x, origin.Z + z);
            var onTerrain = Math.Abs(WorldTerrain.GroundAt(origin.X, origin.Z) - origin.Y) < 0.30;
            var floor = onTerrain ? Math.Clamp(ground - origin.Y, -0.30, 0.30) : 0;
            var offset = new TranslateTransform3D();
            var spin = new AxisAngleRotation3D(new Vector3D(Math.Sin(angle), 0.58, Math.Cos(angle)), 0);
            pieces[i] = new Piece(offset, spin, x, floor + 0.021, z, 13 * Math.Sin(angle));
            if (onTerrain)
                shadowMeshes.Children.Add(GroundShadow(origin, x, z, goods[i] == meat ? 0.22 : 0.15));
            Model.Children.Add(new Model3DGroup
            {
                Transform = new Transform3DGroup
                {
                    Children =
                    {
                        new RotateTransform3D(spin),
                        new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 1, 0), angle * 180 / Math.PI)),
                        offset
                    }
                },
                Children = { goods[i] }
            });
            angle += 2.399963;
        }
        shadowMeshes.Freeze();
        Model.Children.Insert(0, shadowMeshes);
        age = scatter ? 0 : Duration;
        Pose();
    }

    internal void Update(double seconds)
    {
        if (age >= Duration)
            return;
        age = Math.Min(Duration, age + seconds);
        Pose();
    }

    private void Pose()
    {
        var t = age / Duration;
        var spread = 1 - (1 - t) * (1 - t);
        var bounce = Math.Sin(Math.PI * t) * 0.16;
        foreach (var piece in pieces)
        {
            piece.Position.OffsetX = piece.X * spread;
            piece.Position.OffsetY = piece.Y * spread + (1 - t) * 0.20 + bounce;
            piece.Position.OffsetZ = piece.Z * spread;
            piece.Spin.Angle = piece.RestAngle + (1 - spread) * 98;
        }
    }

    private static Material MakeShadowMaterial()
    {
        var material = new DiffuseMaterial(new RadialGradientBrush(Color.FromArgb(99, 29, 26, 28), Colors.Transparent));
        material.Freeze();
        return material;
    }

    private static Model3D GroundShadow(TravelPoint origin, double centerX, double centerZ, double radius)
    {
        var mesh = new MeshGeometry3D();
        for (var z = 0; z < 3; z++)
        for (var x = 0; x < 3; x++)
        {
            var localX = centerX + (x - 1) * radius;
            var localZ = centerZ + (z - 1) * radius;
            var height = WorldTerrain.GroundAt(origin.X + localX, origin.Z + localZ) - origin.Y;
            mesh.Positions.Add(new Point3D(localX, height + 0.014, localZ));
            mesh.TextureCoordinates.Add(new Point(x / 2d, z / 2d));
            if (x == 0 || z == 0)
                continue;
            var end = z * 3 + x;
            mesh.TriangleIndices.Add(end - 4);
            mesh.TriangleIndices.Add(end - 1);
            mesh.TriangleIndices.Add(end);
            mesh.TriangleIndices.Add(end - 4);
            mesh.TriangleIndices.Add(end);
            mesh.TriangleIndices.Add(end - 3);
        }
        var model = new GeometryModel3D(mesh, shadow);
        model.Freeze();
        return model;
    }

    private static Model3D MakeCoin()
    {
        var model = new Shapes(12);
        model.Ellipsoid(0, 0.013, 0, 0.092, 0.020, 0.092, "#C99C4D", 12);
        model.Ellipsoid(0, 0.030, 0, 0.069, 0.010, 0.069, "#F3CE73", 12);
        return model.Build();
    }

    private static Model3D MakeMeat()
    {
        var model = new Shapes(12);
        model.Rounded(0, 0, 0, 0.13, 0.09, 0.20, "#AF6155", 12);
        model.Ellipsoid(-0.035, 0.078, -0.028, 0.052, 0.016, 0.11, "#D48973", 10);
        model.Ellipsoid(0, 0.042, -0.18, 0.042, 0.034, 0.074, "#E9D7BC", 9);
        return model.Build();
    }

    private static Model3D MakeFeather()
    {
        var model = new Shapes(10);
        model.Ellipsoid(0, 0.017, 0, 0.052, 0.020, 0.15, "#DED2B5", 10);
        model.Ellipsoid(0, 0.028, -0.02, 0.009, 0.009, 0.166, "#F7E6C9", 8);
        return model.Build();
    }

    private static Model3D MakeEmber()
    {
        var model = new Shapes(8);
        model.Form(0, -0.01, 0, 0.10, 0.13, 0.09, "#B05440", 7);
        model.Form(0.01, 0.052, -0.014, 0.075, 0.076, 0.075, "#EB914F", 6);
        return model.Build();
    }

    private static Model3D MakeBerries()
    {
        var model = new Shapes(10);
        for (var i = 0; i < 3; i++)
        {
            var angle = i * Math.Tau / 3;
            model.Ellipsoid(Math.Sin(angle) * 0.053, 0.043, Math.Cos(angle) * 0.053,
                0.052, 0.051, 0.052, "#8E4168", 8);
        }
        model.Ellipsoid(0, 0.074, 0, 0.061, 0.014, 0.032, "#70854F", 8);
        return model.Build();
    }

    private static Model3D MakePetal()
    {
        var model = new Shapes(10);
        for (var i = 0; i < 5; i++)
        {
            var angle = i * Math.Tau / 5;
            model.Ellipsoid(Math.Sin(angle) * 0.065, 0.026, Math.Cos(angle) * 0.065,
                0.046, 0.019, 0.044, "#C393AE", 8);
        }
        model.Ellipsoid(0, 0.039, 0, 0.043, 0.02, 0.043, "#DFBC75", 8);
        return model.Build();
    }

    private static Model3D MakeMaterial()
    {
        var model = new Blocks();
        model.Box(-0.14, 0, -0.085, 0.28, 0.06, 0.17, "#A77D55");
        model.Box(-0.12, 0.06, -0.07, 0.26, 0.052, 0.15, "#CAA076");
        return model.Build();
    }

    private static Model3D MakeEquipment()
    {
        var model = new Blocks();
        model.Box(-0.027, 0.011, -0.24, 0.054, 0.049, 0.12, "#705044");
        model.Box(-0.081, 0.016, -0.13, 0.162, 0.036, 0.049, "#C79F65");
        model.Box(-0.036, 0.018, -0.086, 0.072, 0.029, 0.25, "#B8CED1");
        return model.Build();
    }

    private static Model3D MakeScroll()
    {
        var model = new Shapes(8);
        model.Ellipsoid(0, 0.032, 0, 0.15, 0.039, 0.042, "#DDC59A", 10);
        model.Ellipsoid(0, 0.032, 0, 0.027, 0.041, 0.046, "#A74E48", 8);
        return model.Build();
    }
}
