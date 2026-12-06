using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private TravelPoint HallPosition() => new((float)position.X, (float)position.Y, (float)position.Z);

    private string? ChaosPrompt()
    {
        var here = HallPosition();
        return ChaosStairPrompt() ??
            (ChaosHall.Near(here, ChaosHall.MagicShop, 1.6f) ? "E  Marvin’s magic shop" :
                ChaosHall.Near(here, ChaosHall.Smith, 1.6f) ? "E  Bunt’s smithy" : null);
    }

    private string? ChaosStairPrompt()
    {
        var point = HallPosition();
        if (ChaosCavern.TryPassage(point, out var destination, out var passage))
            return destination.Y < 0 ? $"E  Descend through {passage}" : $"E  Leave through {passage}";
        return null;
    }

    private static Model3D HallMerchant(TravelPoint point, bool smith)
    {
        var shop = new Model3DGroup();
        shop.Children.Add(AtTownPoint(Character(NpcSpecies(smith ? "Bunt" : "Marvin"), TownRole.Vendor, detail: 16).Model, point.X, point.Z - 0.12,
            playerScale: true, floor: point.Y));
        var props = smith ? WorkbenchModel() : VendorModel("#735782");
        shop.Children.Add(new Model3DGroup
        {
            Transform = Located(new Point3D(point.X + (smith ? 0.83 : -0.84), point.Y, point.Z - 0.22), 0),
            Children = { props }
        });
        var lantern = new Shapes(10);
        lantern.Ellipsoid(point.X + (smith ? -1.0 : 0.91), point.Y + 1.35, point.Z - 0.20,
            0.12, 0.19, 0.12, "#F1B26E", 10);
        shop.Children.Add(lantern.Build(emissive: true));
        shop.Children.Add(TownServiceSign(smith ? "BUNT'S SMITHY" : "MARVIN'S MAGIC", point.X, point.Z + 0.18,
            point.Y + 2.0 - GroundAt(point.X, point.Z + 0.18)));
        shop.Freeze();
        return shop;
    }

}
