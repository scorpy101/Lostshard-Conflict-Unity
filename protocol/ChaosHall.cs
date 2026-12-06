namespace Lostshard.Protocol;

public static class ChaosHall
{
    public static TravelPoint Smith => new(23.2f, (float)ChaosCavern.Floor, -20.2f);
    public static TravelPoint MagicShop => new(45.4f, (float)ChaosCavern.Floor, -15.4f);

    public static bool Near(TravelPoint point, TravelPoint endpoint, float radius = 1.15f) =>
        Math.Abs(point.Y - endpoint.Y) <= 0.75f &&
        WorldSites.Within(point.X, point.Z, endpoint.X, endpoint.Z, radius);
}
