using System.Windows.Media;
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
        if (ChaosHall.Near(point, ChaosHall.Entry))
            return "E  Descend into the Old Hall";
        return ChaosHall.Near(point, ChaosHall.Landing) ? "E  Return to the refuge" : null;
    }

    private static Model3D MarkChaosStair(TravelPoint point)
    {
        var shapes = new Shapes();
        shapes.Form(point.X, point.Y + 0.015, point.Z, 0.46, 0.09, 0.46, "#544D62", 8);
        for (var side = -1; side <= 1; side += 2)
        {
            var x = point.X + side * 0.49;
            shapes.Form(x, point.Y, point.Z + 0.23, 0.095, 0.75, 0.10, "#614B54", 6);
            shapes.Form(x, point.Y + 0.69, point.Z + 0.23, 0.116, 0.26, 0.11, "#E19360", 6);
        }
        return shapes.Build();
    }

    private static Model3D HallMerchant(TravelPoint point, bool smith)
    {
        var outfit = NpcWardrobe(smith ? "Bunt" : "Marvin");
        outfit.Shirt.Selected = smith ? 1 : 4;
        outfit.Beard.Selected = smith ? 2 : 0;
        outfit.Hat.Selected = smith ? 0 : 4;
        outfit.Pack.Selected = 1;
        var shop = new Model3DGroup();
        shop.Children.Add(AtTownPoint(Character(outfit, detail: 12).Model, point.X, point.Z - 0.12,
            playerScale: true, floor: point.Y));
        var props = smith ? WorkbenchModel() : VendorModel("#735782");
        shop.Children.Add(new Model3DGroup
        {
            Transform = Located(new Point3D(point.X + (smith ? 0.83 : -0.84), point.Y, point.Z - 0.22), 0),
            Children = { props }
        });
        shop.Freeze();
        return shop;
    }

    private static Model3D DrawChaosHall()
    {
        var model = new Shapes();
        Span<Point3D> vertices = stackalloc Point3D[8];
        foreach (var cell in ChaosHall.Shell)
        {
            var color = cell.Material switch
            {
                6 => "#F1CC7D", 7 => "#DBAE6C", 8 => "#FFDEAC", 9 => "#A25747", 11 => "#62848B",
                15 => "#6F7274", 19 => "#66755C", 21 => "#A4A3AA", 22 => "#96724E", 23 => "#816347",
                24 => "#90908E", 25 => "#876F70", 26 => "#777883", 27 => "#6C5858", 28 => "#C49751",
                29 => "#9F7050", 30 => "#BBA685", _ => (cell.X + cell.Y + cell.Z) % 5 == 0 ? "#73717E" : "#686771"
            };
            for (var i = 0; i < vertices.Length; i++)
                vertices[i] = new Point3D(
                    ChaosHall.CenterX + (cell.X + (i & 1)) * ChaosHall.CellWidth,
                    ChaosHall.DatumY + (cell.Y + ((i >> 1) & 1)) * ChaosHall.CellHeight,
                    ChaosHall.CenterZ + (cell.Z + (i >> 2)) * ChaosHall.CellWidth);
            foreach (var (dx, dy, dz, a, b, c, d) in landmarkFaces)
            {
                if (!ChaosHall.IsOpenCell(cell.X + dx, cell.Y + dy, cell.Z + dz))
                    continue;
                model.Triangle(vertices[a], vertices[b], vertices[c], color);
                model.Triangle(vertices[a], vertices[c], vertices[d], color);
            }
        }
        var hall = new Model3DGroup { Children = { model.Build() } };
        hall.Freeze();
        return hall;
    }
}
