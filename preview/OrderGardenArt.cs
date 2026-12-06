using System.Windows.Media.Media3D;
using Lostshard.Protocol;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private static Model3D DrawOrderGarden(int chunkX, int chunkZ)
    {
        var trees = new Shapes();
        foreach (var (x, z, scale) in OrderGarden.Trees)
        {
            if (!WithinChunk(x, z, chunkX, chunkZ))
                continue;
            var y = GroundAt(x, z);
            trees.Form(x, y - 0.12, z, 0.50 * scale, 5.50 * scale, 0.53 * scale, "#745A48", 8);
            trees.Rounded(x - scale * 1.14, y + scale * 3.86, z + 0.30, scale * 1.83, scale * 2.68,
                scale * 1.73, "#537F53", 12);
            trees.Rounded(x + scale * 0.96, y + scale * 4.03, z + 0.52, scale * 1.96, scale * 2.87,
                scale * 1.76, "#638F56", 12);
            trees.Rounded(x - 0.06, y + scale * 5.03, z - 0.50, scale * 2.18, scale * 3.02,
                scale * 1.98, "#79A461", 14);
        }
        return trees.Build();
    }
}
