using System.Collections.Concurrent;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private static readonly ConcurrentDictionary<(string Color, byte Shade), string> terrainTints = new();

    private static float[]? BakeTownShadows(int chunkX, int chunkZ, int cells, double spacing)
    {
        var left = chunkX * ChunkSize;
        var near = chunkZ * ChunkSize;
        var stride = cells + 1;
        var map = new float[stride * stride];
        var any = false;
        foreach (var (x, z, size) in OrderGarden.Trees)
        {
            // The same direction is used by the sun light.
            Stamp(x - 3.2 * size, z - 3.2 * size, 2.35 * size, 2.22 * size);
            Stamp(x - 0.35, z - 0.35, 0.88 * size, 1.03 * size);
        }

        var bank = TownBanks.Order;
        Stamp(bank.X - 2.5, bank.Z - 2.1, TownBank.Width * 0.57, TownBank.Depth * 0.60);
        Stamp(bank.X - 2.6, bank.Z - 2.0, TownBank.Width * 0.38, TownBank.Depth * 0.47);

        var cottage = TownLayout.WillowbankCabin;
        Stamp(cottage.X - 2.35, cottage.Z - 2.15, cottage.Width * 0.64, cottage.Depth * 0.64);
        Stamp(cottage.X - 1.15, cottage.Z - 0.82, cottage.Width * 0.53, cottage.Depth * 0.55);

        return any ? map : null;

        void Stamp(double x, double z, double rx, double rz)
        {
            var minX = Math.Max(0, (int)Math.Floor((x - rx - left) / spacing));
            var maxX = Math.Min(cells, (int)Math.Ceiling((x + rx - left) / spacing));
            var minZ = Math.Max(0, (int)Math.Floor((z - rz - near) / spacing));
            var maxZ = Math.Min(cells, (int)Math.Ceiling((z + rz - near) / spacing));
            for (var ix = minX; ix <= maxX; ix++)
            for (var iz = minZ; iz <= maxZ; iz++)
            {
                var dx = (left + ix * spacing - x) / rx;
                var dz = (near + iz * spacing - z) / rz;
                var distance = dx * dx + dz * dz;
                if (distance < 1)
                {
                    any = true;
                    var index = ix * stride + iz;
                    var weight = 1 - Math.Clamp((distance - 0.18) / 0.82, 0, 1);
                    map[index] = Math.Max(map[index], (float)(weight * weight));
                }
            }
        }
    }

    private static string ShadeTerrain(string color, byte shade) => shade == 0 ? color :
        terrainTints.GetOrAdd((color, shade), static key =>
        {
            var value = Convert.ToInt32(key.Color[1..], 16);
            var scale = key.Shade == 1 ? 0.94 : 0.86;
            var red = (int)((value >> 16) * scale);
            var green = (int)(((value >> 8) & 255) * scale);
            var blue = (int)((value & 255) * (scale + 0.025));
            return $"#{red:X2}{green:X2}{blue:X2}";
        });
}
