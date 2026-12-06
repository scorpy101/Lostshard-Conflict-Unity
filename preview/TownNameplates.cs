using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private readonly Canvas townNameplates = new() { IsHitTestVisible = false, ClipToBounds = true };
    private readonly Dictionary<TownName, Border> townLabels = [];
    private static readonly Lazy<TownName[]> townNames = new(CreateTownNames);

    private readonly record struct TownName(string Text, Point3D Anchor);

    private static TownName[] CreateTownNames()
    {
        var names = new List<TownName>();
        foreach (var guard in OrderGuardPosts.All)
            Add(guard.Name, guard.X, guard.Y, guard.Z, TownRole.Guard);
        foreach (var shop in OrderVendors.All)
            Add(shop.Name, shop.X, shop.Floor + 0.28, shop.Z, TownRole.Vendor);
        foreach (var bank in new[] { TownBanks.Order, TownBanks.Chaos })
            for (var i = 0; i < bank.Counters.Length; i++)
                Add(bank.TellerNames[i], bank.X + bank.Counters[i], bank.Floor + TownBank.TellerPlatform,
                    bank.Z - 0.84, TownRole.Vendor);
        Add("Bunt", ChaosHall.Smith.X, ChaosHall.Smith.Y, ChaosHall.Smith.Z - 0.12, TownRole.Vendor);
        Add("Marvin", ChaosHall.MagicShop.X, ChaosHall.MagicShop.Y, ChaosHall.MagicShop.Z - 0.12, TownRole.Vendor);
        Add("Ashwatch outfitter", TownLayout.AshShopX, ChaosCavern.Floor, TownLayout.AshShopZ - 0.76, TownRole.Vendor);
        Add("Willowbank outfitter", MarketStatus.ShopX, GroundAt(MarketStatus.ShopX, MarketStatus.ShopZ - 0.78),
            MarketStatus.ShopZ - 0.78, TownRole.Vendor);
        return names.ToArray();

        void Add(string name, double x, double y, double z, TownRole role) =>
            names.Add(new TownName(name, new Point3D(x, y + NameHeight(NpcSpecies(name), role), z)));
    }

    private void PresentTownNames(Point3D eye, Vector3D look, double fov)
    {
        var width = viewport.ActualWidth;
        var height = viewport.ActualHeight;
        if (!playing || width <= 0 || height <= 0 || inventoryOpen || paused)
        {
            townNameplates.Visibility = Visibility.Collapsed;
            return;
        }

        townNameplates.Visibility = Visibility.Visible;
        look.Normalize();
        var right = Vector3D.CrossProduct(look, gameCamera.UpDirection);
        right.Normalize();
        var up = Vector3D.CrossProduct(right, look);
        var lens = width / (2 * Math.Tan(fov * Math.PI / 360));
        foreach (var name in townNames.Value)
        {
            var delta = name.Anchor - eye;
            var depth = Vector3D.DotProduct(delta, look);
            if (depth <= 0.35 || delta.LengthSquared > 20 * 20)
            {
                Hide(name);
                continue;
            }
            var x = width / 2 + Vector3D.DotProduct(delta, right) * lens / depth;
            var y = height / 2 - Vector3D.DotProduct(delta, up) * lens / depth;
            if (x < 0 || x > width || y < 0 || y > height || !NameInSight(eye, delta))
            {
                Hide(name);
                continue;
            }

            if (!townLabels.TryGetValue(name, out var label))
            {
                label = new Border
                {
                    Background = Brush("#BB191923"), Padding = new Thickness(5, 1, 5, 1),
                    CornerRadius = new CornerRadius(2), Child = Label(name.Text, 13, "#FFF6DD")
                };
                label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                townLabels.Add(name, label);
                townNameplates.Children.Add(label);
            }
            label.Visibility = Visibility.Visible;
            Canvas.SetLeft(label, x - label.DesiredSize.Width / 2);
            Canvas.SetTop(label, y - label.DesiredSize.Height / 2);
        }
    }

    private void Hide(TownName name)
    {
        if (townLabels.TryGetValue(name, out var label))
            label.Visibility = Visibility.Collapsed;
    }

    private bool NameInSight(Point3D eye, Vector3D delta)
    {
        var distance = delta.Length;
        var direction = delta / distance;
        for (var step = 0.24; step < distance - 0.14; step += 0.30)
        {
            var point = eye + direction * step;
            if (NaturalSolid(point.X, point.Y, point.Z) ||
                TownLayout.SolidStructure(point.X, point.Y, point.Z) ||
                SolidPlacedBlock(CellAt(point)))
                return false;
        }
        return true;
    }
}
