using System.Numerics;

namespace Lostshard.Engine;

internal sealed class SceneGeometry
{
    private readonly List<float> vertices = [];
    public float[] Vertices => vertices.ToArray();
    public uint VertexCount => (uint)(vertices.Count / 9);

    public void BuildReferenceValley()
    {
        Terrain();
        Road();
        for (var z = 4; z <= 72; z += 5)
        for (var side = -1; side <= 1; side += 2)
        {
            if (z < 15) continue;
            if (side == 1 && z < 19) continue;
            var x = side * (7.5f + (float)(Math.Sin(z * 0.17) * 2.3));
            if (Math.Abs(z - 26) < 8 && side == 1) continue;
            Tree(x, z, z < 11 ? 1.45f : z > 48 ? 0.72f : 1.0f);
        }
        Tree(14.0f, 6.0f, 2.0f);
        Tree(8.2f, 25.0f, 1.2f);
        Boulder(-9.4f, 10.0f, 1.2f);
        Cottage(7.8f, 11.4f, 1.25f);
        AncientArch(-5.5f, Height(-5.5f, 27), 27);
        DistantTown();
        Wildflowers();
    }

    private void Terrain()
    {
        const int across = 72, deep = 128;
        const float left = -43, back = -12, stepX = 1.2f, stepZ = 0.9f;
        for (var iz = 0; iz < deep; iz++)
        for (var ix = 0; ix < across; ix++)
        {
            var x = left + ix * stepX;
            var z = back + iz * stepZ;
            var a = At(x, z);
            var b = At(x + stepX, z);
            var c = At(x, z + stepZ);
            var d = At(x + stepX, z + stepZ);
            var noise = MathF.Sin(x * 0.27f + z * 0.13f) * 0.025f;
            var grass = new Vector3(0.43f + noise, 0.64f + noise, 0.24f + noise * 0.5f);
            if (Math.Abs(x) > 16) grass = Vector3.Lerp(grass, new Vector3(0.46f, 0.55f, 0.37f), 0.48f);
            Triangle(a, c, b, grass); Triangle(b, c, d, grass);
        }
    }

    private static Vector3 At(float x, float z) => new(x, Height(x, z), z);

    private static float Height(float x, float z)
    {
        var rolling = MathF.Sin(x * 0.13f + z * 0.035f) * 0.55f + MathF.Sin(z * 0.12f - x * 0.05f) * 0.38f;
        var valley = MathF.Max(0, MathF.Abs(x) - 9) * 0.20f;
        var rise = MathF.Max(0, z - 39) * 0.028f;
        var mountains = Peak(x, z, -24, 82, 10, 16, 9.0f) +
                        Peak(x, z, 1, 88, 13, 18, 12.5f) +
                        Peak(x, z, 25, 80, 11, 15, 8.5f);
        return rolling + valley + rise + mountains;
    }

    private static float Peak(float x, float z, float cx, float cz, float rx, float rz, float height)
    {
        var dx = (x - cx) / rx;
        var dz = (z - cz) / rz;
        return height * MathF.Exp(-(dx * dx + dz * dz));
    }

    private void Road()
    {
        for (var z = -13f; z < 79; z += 0.8f)
        {
            var bendA = MathF.Sin(z * 0.043f) * 1.6f;
            var bendB = MathF.Sin((z + 0.8f) * 0.043f) * 1.6f;
            var a = new Vector3(bendA - 2.45f, Height(bendA - 2.45f, z) + 0.035f, z);
            var b = new Vector3(bendA + 2.45f, Height(bendA + 2.45f, z) + 0.035f, z);
            var c = new Vector3(bendB - 2.45f, Height(bendB - 2.45f, z + 0.8f) + 0.035f, z + 0.8f);
            var d = new Vector3(bendB + 2.45f, Height(bendB + 2.45f, z + 0.8f) + 0.035f, z + 0.8f);
            var color = ((int)((z + 13) * 4) % 7) switch
            {
                0 => new Vector3(0.64f, 0.43f, 0.29f),
                1 => new Vector3(0.72f, 0.51f, 0.35f),
                _ => new Vector3(0.68f, 0.47f, 0.33f)
            };
            Triangle(a, b, c, color); Triangle(b, d, c, color);
        }
        var random = new Random(812);
        for (var i = 0; i < 240; i++)
        {
            var z = random.NextSingle() * 48 - 9;
            var center = MathF.Sin(z * 0.043f) * 1.6f;
            var x = center + (random.NextSingle() * 2 - 1) * 2.2f;
            var y = Height(x, z) + 0.06f;
            var shade = 0.42f + random.NextSingle() * 0.18f;
            Sphere(new Vector3(x, y, z), new Vector3(0.06f + random.NextSingle() * 0.10f,
                0.018f, 0.05f + random.NextSingle() * 0.11f),
                new Vector3(shade, shade * 0.76f, shade * 0.61f), 5, 7);
        }
    }

    private void Tree(float x, float z, float scale)
    {
        var floor = Height(x, z);
        var trunk = new Vector3(x, floor, z);
        var crown = floor + 3.8f * scale;
        Cylinder(new Vector3(x, floor, z), 0.24f * scale, 4.1f * scale,
            new Vector3(0.30f, 0.19f, 0.11f), 12, taper: 0.62f);
        Sphere(new Vector3(x, floor + 4.0f * scale, z), new Vector3(1.9f, 1.42f, 1.7f) * scale,
            new Vector3(0.25f, 0.44f, 0.17f), 24, 28);
        for (var i = 0; i < 6; i++)
        {
            var angle = MathF.Tau * i / 6;
            var dx = MathF.Cos(angle) * 1.35f * scale;
            var dz = MathF.Sin(angle) * 1.10f * scale;
            var center = new Vector3(x + dx, crown + (i % 2) * 0.28f * scale, z + dz);
            Tube(new Vector3(x, floor + 2.35f * scale, z), center, 0.15f * scale, 0.055f * scale,
                new Vector3(0.31f, 0.20f, 0.11f));
            var shade = (i % 3) switch { 0 => new Vector3(0.29f, 0.48f, 0.18f), 1 => new Vector3(0.34f, 0.51f, 0.20f), _ => new Vector3(0.25f, 0.44f, 0.16f) };
            Sphere(center, new Vector3(1.08f, 0.93f, 1.04f) * scale, shade, 18, 22);
        }
        Sphere(new Vector3(x, floor + 5.05f * scale, z), new Vector3(1.08f, 0.98f, 1.05f) * scale,
            new Vector3(0.37f, 0.54f, 0.19f), 18, 22);
    }

    private void Boulder(float x, float z, float scale)
    {
        var y = Height(x, z);
        Sphere(new Vector3(x, y + 1.0f * scale, z), new Vector3(2.7f, 1.5f, 2.0f) * scale,
            new Vector3(0.39f, 0.40f, 0.43f), 14, 18);
        Sphere(new Vector3(x + 1.6f * scale, y + 0.72f * scale, z - 0.7f * scale), new Vector3(1.6f, 1.0f, 1.6f) * scale,
            new Vector3(0.47f, 0.43f, 0.41f), 12, 16);
        Sphere(new Vector3(x - 1.4f * scale, y + 0.68f * scale, z + 0.9f * scale), new Vector3(1.5f, 0.9f, 1.3f) * scale,
            new Vector3(0.34f, 0.36f, 0.41f), 12, 16);
    }

    private void Cottage(float x, float z, float s)
    {
        var y = Height(x, z);
        var wall = new Vector3(0.79f, 0.65f, 0.46f);
        // Build the shell around a real open doorway rather than a solid cube with a
        // decorative door pasted on its face.
        Box(new Vector3(x, y + 1.25f * s, z + 2.12f * s), new Vector3(5.6f, 2.5f, 0.18f) * s, wall);
        Box(new Vector3(x - 2.71f * s, y + 1.25f * s, z), new Vector3(0.18f, 2.5f, 4.4f) * s, wall);
        Box(new Vector3(x + 2.71f * s, y + 1.25f * s, z), new Vector3(0.18f, 2.5f, 4.4f) * s, wall);
        Box(new Vector3(x - 1.72f * s, y + 1.25f * s, z - 2.12f * s), new Vector3(2.16f, 2.5f, 0.18f) * s, wall);
        Box(new Vector3(x + 1.72f * s, y + 1.25f * s, z - 2.12f * s), new Vector3(2.16f, 2.5f, 0.18f) * s, wall);
        Box(new Vector3(x, y + 2.30f * s, z - 2.12f * s), new Vector3(1.28f, 0.40f, 0.18f) * s, wall);
        Box(new Vector3(x, y + 0.10f * s, z), new Vector3(5.3f, 0.18f, 4.1f) * s, new(0.43f, 0.29f, 0.18f));
        Box(new Vector3(x, y + 2.57f * s, z), new Vector3(6.6f, 0.28f, 5.4f) * s, new(0.34f, 0.22f, 0.17f));
        RoofHalf(x, y + 3.55f * s, z, -1, s);
        RoofHalf(x, y + 3.55f * s, z, 1, s);
        Box(new Vector3(x - 0.68f * s, y + 1.0f * s, z - 2.27f * s), new Vector3(0.14f, 2.0f, 0.18f) * s, new(0.39f, 0.24f, 0.15f));
        Box(new Vector3(x + 0.68f * s, y + 1.0f * s, z - 2.27f * s), new Vector3(0.14f, 2.0f, 0.18f) * s, new(0.39f, 0.24f, 0.15f));
        Box(new Vector3(x, y + 2.0f * s, z - 2.27f * s), new Vector3(1.4f, 0.14f, 0.18f) * s, new(0.39f, 0.24f, 0.15f));
        for (var side = -1; side <= 1; side += 2)
        {
            Box(new Vector3(x + side * 1.8f * s, y + 1.62f * s, z - 2.23f * s), new Vector3(0.78f, 0.82f, 0.10f) * s, new(0.36f, 0.25f, 0.16f));
            Box(new Vector3(x + side * 1.8f * s, y + 1.62f * s, z - 2.30f * s), new Vector3(0.54f, 0.56f, 0.035f) * s, new(0.98f, 0.63f, 0.30f));
        }
        Box(new Vector3(x, y + 0.12f * s, z - 2.48f * s), new Vector3(7.4f, 0.20f, 0.26f) * s, new(0.42f, 0.27f, 0.16f));
    }

    private void RoofHalf(float x, float y, float z, int side, float s)
    {
        var a = new Vector3(x, y, z - 2.9f * s);
        var b = new Vector3(x + side * 3.5f * s, y - 1.05f * s, z - 2.9f * s);
        var c = new Vector3(x, y, z + 2.9f * s);
        var d = new Vector3(x + side * 3.5f * s, y - 1.05f * s, z + 2.9f * s);
        Quad(a, b, d, c, new Vector3(0.42f, 0.22f, 0.16f));
        for (var row = 0; row < 4; row++)
        for (var col = 0; col < 8; col++)
        {
            var u = (row + 0.5f) / 4;
            var v = (col + 0.5f) / 8;
            var point = Vector3.Lerp(Vector3.Lerp(a, b, u), Vector3.Lerp(c, d, u), v);
            Box(point + new Vector3(0, 0.035f, 0), new Vector3(0.88f * s, 0.08f * s, 0.67f * s),
                (row + col) % 3 == 0 ? new Vector3(0.54f, 0.29f, 0.20f) : new Vector3(0.47f, 0.24f, 0.17f));
        }
    }

    private void AncientArch(float x, float y, float z)
    {
        var stone = new Vector3(0.60f, 0.53f, 0.43f);
        var lightStone = new Vector3(0.71f, 0.63f, 0.50f);
        var leftFoot = new Vector3(x - 4.9f, y, z);
        var rightFoot = new Vector3(x + 4.9f, y, z);
        Cylinder(leftFoot, 0.90f, 5.0f, stone, 10, 0.68f);
        Cylinder(rightFoot, 0.90f, 5.0f, stone, 10, 0.68f);
        Box(new Vector3(x - 4.9f, y + 4.7f, z), new Vector3(1.85f, 0.55f, 1.85f), lightStone);
        Box(new Vector3(x + 4.9f, y + 4.7f, z), new Vector3(1.85f, 0.55f, 1.85f), lightStone);

        // Broken stone voussoirs follow a genuine semicircular opening.
        var previous = new Vector3(x - 4.9f, y + 5.0f, z);
        for (var i = 1; i <= 20; i++)
        {
            var angle = MathF.PI * i / 20;
            var next = new Vector3(x - MathF.Cos(angle) * 4.9f, y + 5.0f + MathF.Sin(angle) * 5.0f, z);
            Tube(previous, next, i % 4 == 0 ? 0.70f : 0.58f,
                i % 4 == 0 ? 0.70f : 0.58f, i % 3 == 0 ? lightStone : stone);
            previous = next;
        }

        var arcane = new Vector3(0.35f, 0.16f, 0.69f);
        var centerY = y + 4.05f;
        previous = new Vector3(x + 3.55f, centerY, z - 0.22f);
        for (var i = 1; i <= 32; i++)
        {
            var angle = MathF.Tau * i / 32;
            var next = new Vector3(x + MathF.Cos(angle) * 3.55f,
                centerY + MathF.Sin(angle) * 3.95f, z - 0.22f);
            Tube(previous, next, 0.075f, 0.075f, arcane);
            previous = next;
        }

        // Small, readable purple shards mark the portal without filling its opening.
        for (var i = 0; i < 5; i++)
        {
            var shardX = x - 2.8f + i * 1.4f;
            var shardY = y + 0.22f + (i % 2) * 0.11f;
            var tip = new Vector3(shardX + 0.12f, shardY + 1.45f + (i % 3) * 0.22f, z - 0.38f);
            var a = new Vector3(shardX - 0.24f, shardY, z - 0.38f);
            var b = new Vector3(shardX + 0.42f, shardY + 0.05f, z - 0.38f);
            var c = new Vector3(shardX + 0.02f, shardY, z + 0.15f);
            Triangle(a, b, tip, arcane); Triangle(b, c, tip, new Vector3(0.53f, 0.25f, 0.82f));
            Triangle(c, a, tip, new Vector3(0.25f, 0.12f, 0.57f));
        }

        for (var side = -1; side <= 1; side += 2)
        {
            var bannerX = x + side * 6.0f;
            Box(new Vector3(bannerX, y + 5.75f, z - 0.85f), new Vector3(0.12f, 1.6f, 0.12f),
                new Vector3(0.33f, 0.24f, 0.17f));
            Box(new Vector3(bannerX - side * 0.42f, y + 5.18f, z - 0.82f), new Vector3(0.84f, 1.2f, 0.08f),
                side < 0 ? new Vector3(0.36f, 0.15f, 0.40f) : new Vector3(0.20f, 0.27f, 0.52f));
        }
    }

    private void DistantTown()
    {
        var stone = new Vector3(0.75f, 0.68f, 0.54f);
        var darkStone = new Vector3(0.56f, 0.50f, 0.41f);
        var roof = new Vector3(0.52f, 0.28f, 0.19f);

        // Broad walled settlement set on the distant ridge, with roofs and warm
        // windows breaking the box silhouettes into a lived-in skyline.
        for (var row = 0; row < 3; row++)
        for (var col = 0; col < 8; col++)
        {
            var x = -32f + col * 4.1f + (row % 2) * 1.0f;
            var z = 51f + row * 4.5f;
            var y = Height(x, z);
            var width = 3.5f + (col % 3) * 0.35f;
            var height = 3.6f + ((col + row) % 4) * 0.7f;
            Box(new Vector3(x, y + height * 0.5f, z), new Vector3(width, height, 3.5f),
                (col + row) % 3 == 0 ? stone : new Vector3(0.82f, 0.73f, 0.57f));
            var front = z - 1.80f;
            for (var side = -1; side <= 1; side += 2)
            {
                Box(new Vector3(x + side * 0.85f, y + 1.7f, front - 0.035f),
                    new Vector3(0.52f, 0.95f, 0.07f), darkStone);
                Box(new Vector3(x + side * 0.85f, y + 1.72f, front - 0.08f),
                    new Vector3(0.32f, 0.63f, 0.035f), new Vector3(1.0f, 0.70f, 0.34f));
            }
            var ridge = y + height + 1.25f;
            Quad(new Vector3(x - width * 0.62f, y + height, z - 2.1f),
                new Vector3(x, ridge, z - 2.1f), new Vector3(x, ridge, z + 2.1f),
                new Vector3(x - width * 0.62f, y + height, z + 2.1f), roof);
            Quad(new Vector3(x, ridge, z - 2.1f), new Vector3(x + width * 0.62f, y + height, z - 2.1f),
                new Vector3(x + width * 0.62f, y + height, z + 2.1f), new Vector3(x, ridge, z + 2.1f), roof);
            if ((col + row) % 3 == 0)
                Box(new Vector3(x, y + height + 2.6f, z), new Vector3(0.38f, 2.6f, 0.38f), stone);
        }

        var wallY = Height(-18, 60);
        Box(new Vector3(-34, wallY + 2.2f, 59), new Vector3(0.9f, 4.4f, 20), darkStone);
        Box(new Vector3(2, wallY + 2.2f, 59), new Vector3(0.9f, 4.4f, 20), darkStone);
        Box(new Vector3(-16, wallY + 2.2f, 69), new Vector3(37, 4.4f, 0.9f), darkStone);
        for (var side = -1; side <= 1; side += 2)
            Box(new Vector3(-16 + side * 19, wallY + 5.0f, 59), new Vector3(2.3f, 6.2f, 2.3f), stone);

        // Order's ring silhouette, raised over the rooftops on four pillars.
        var ringX = -34f;
        var ringZ = 56f;
        var ringBase = Height(ringX, ringZ);
        var gold = new Vector3(0.88f, 0.73f, 0.47f);
        for (var pillar = 0; pillar < 4; pillar++)
        {
            var px = ringX + (pillar % 2 == 0 ? -3.3f : 3.3f);
            var pz = ringZ + (pillar < 2 ? -1.8f : 1.8f);
            Cylinder(new Vector3(px, ringBase, pz), 0.40f, 17.5f, stone, 10, 0.82f);
        }
        var center = new Vector3(ringX, ringBase + 22.0f, ringZ);
        var radiusX = 6.0f;
        var radiusY = 5.5f;
        var previous = center + new Vector3(radiusX, 0, 0);
        for (var segment = 1; segment <= 40; segment++)
        {
            var angle = MathF.Tau * segment / 40;
            var next = center + new Vector3(MathF.Cos(angle) * radiusX, MathF.Sin(angle) * radiusY, 0);
            Tube(previous, next, 0.29f, 0.29f, gold);
            previous = next;
        }
    }

    private void Wildflowers()
    {
        var random = new Random(29);
        var clusterZ = -2f;
        var clusterSide = -1f;
        var clusterOffset = 3.2f;
        for (var i = 0; i < 350; i++)
        {
            if (i % 5 == 0)
            {
                clusterZ = random.NextSingle() * 65 - 5;
                clusterSide = random.Next(2) == 0 ? -1f : 1f;
                clusterOffset = 3.0f + random.NextSingle() * 4.6f;
            }
            var z = clusterZ + (random.NextSingle() - 0.5f) * 2.0f;
            var center = MathF.Sin(z * 0.043f) * 1.6f;
            var x = center + clusterSide * clusterOffset + (random.NextSingle() - 0.5f) * 1.5f;
            var y = Height(x, z);
            var stem = 0.18f + random.NextSingle() * 0.24f;
            var tint = (i % 4) switch { 0 => new Vector3(1.0f, 0.78f, 0.28f), 1 => new(0.90f, 0.39f, 0.42f), 2 => new(0.93f, 0.82f, 0.61f), _ => new(0.60f, 0.42f, 0.78f) };
            Tube(new Vector3(x, y, z), new Vector3(x, y + stem, z), 0.012f, 0.008f, new Vector3(0.24f, 0.42f, 0.16f));
            var head = new Vector3(x, y + stem, z);
            var petal = 0.035f + random.NextSingle() * 0.018f;
            for (var p = 0; p < 5; p++)
            {
                var a = MathF.Tau * p / 5;
                var offset = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)) * petal * 1.4f;
                Sphere(head + offset, new Vector3(petal, petal * 0.52f, petal), tint, 6, 8);
            }
            Sphere(head, new Vector3(petal * 0.48f), new Vector3(0.92f, 0.64f, 0.18f), 6, 8);
        }
    }

    private void Adventurer(float x, float z, int species, int seed)
    {
        var y = Height(x, z) + 0.05f;
        var tilt = seed % 2 == 0 ? 1f : -1f;
        if (species == 0)
        {
            CapsuleTorso(x, y, z, new(0.58f, 0.67f, 0.44f), new(0.62f, 0.40f, 0.23f));
            Sphere(new(x, y + 1.28f, z), new(0.62f, 0.64f, 0.55f), new(0.68f, 0.48f, 0.31f));
            ButtonEye(x - 0.23f, y + 1.30f, z + 0.49f); ButtonEye(x + 0.23f, y + 1.30f, z + 0.49f);
            Sphere(new(x - 0.34f, y + 0.53f, z), new(0.19f, 0.34f, 0.20f), new(0.68f, 0.48f, 0.31f));
            Sphere(new(x + 0.34f, y + 0.53f, z), new(0.19f, 0.34f, 0.20f), new(0.68f, 0.48f, 0.31f));
        }
        else if (species == 1)
        {
            Sphere(new(x, y + 1.24f, z), new(0.58f, 0.62f, 0.50f), new(0.88f, 0.81f, 0.66f));
            Sphere(new(x - 0.22f, y + 1.26f, z + 0.46f), new(0.16f, 0.20f, 0.08f), new(0.055f, 0.035f, 0.028f));
            Sphere(new(x + 0.22f, y + 1.26f, z + 0.46f), new(0.16f, 0.20f, 0.08f), new(0.055f, 0.035f, 0.028f));
            Sphere(new(x, y + 0.58f, z), new(0.34f, 0.53f, 0.28f), new(0.89f, 0.82f, 0.70f));
            for (var rib = 0; rib < 3; rib++)
                for (var side = -1; side <= 1; side += 2)
                    Sphere(new(x + side * (0.20f + rib * 0.025f), y + 0.73f + rib * 0.18f, z + 0.18f), new(0.19f, 0.065f, 0.07f), new(0.89f, 0.82f, 0.70f));
            Fire(x, y + 1.72f, z - 0.02f);
        }
        else if (species == 2)
        {
            CapsuleTorso(x, y, z, new(0.55f, 0.70f, 0.43f), new(0.46f, 0.76f, 0.20f));
            Sphere(new(x, y + 1.31f, z), new(0.65f, 0.63f, 0.57f), new(0.58f, 0.78f, 0.22f));
            Sphere(new(x, y + 1.11f, z + 0.48f), new(0.29f, 0.19f, 0.31f), new(0.61f, 0.79f, 0.25f));
            Sphere(new(x - 0.24f, y + 1.36f, z + 0.46f), new(0.14f, 0.18f, 0.07f), new(0.96f, 0.77f, 0.34f));
            Sphere(new(x + 0.24f, y + 1.36f, z + 0.46f), new(0.14f, 0.18f, 0.07f), new(0.96f, 0.77f, 0.34f));
            Tube(new(x + 0.20f, y + 0.46f, z - 0.1f), new(x + 0.92f * tilt, y + 0.72f, z - 0.58f), 0.17f, 0.035f, new(0.45f, 0.66f, 0.19f));
            for (var i = -1; i <= 1; i++) Sphere(new(x + i * 0.15f, y + 0.04f, z + 0.15f), new(0.12f, 0.10f, 0.22f), new(0.95f, 0.80f, 0.48f));
        }
        else
        {
            Sphere(new(x, y + 1.2f, z), new(0.63f, 0.68f, 0.54f), new(0.67f, 0.84f, 0.91f));
            Sphere(new(x - 0.22f, y + 1.23f, z + 0.45f), new(0.14f, 0.18f, 0.07f), new(0.045f, 0.08f, 0.14f));
            Sphere(new(x + 0.22f, y + 1.23f, z + 0.45f), new(0.14f, 0.18f, 0.07f), new(0.045f, 0.08f, 0.14f));
            Tube(new(x, y + 0.72f, z), new(x + 0.2f, y + 0.15f, z - 0.1f), 0.4f, 0.04f, new(0.59f, 0.78f, 0.89f));
        }
        Sphere(new(x - 0.17f, y + 0.08f, z + 0.12f), new(0.23f, 0.13f, 0.30f), new(0.87f, 0.73f, 0.58f));
        Sphere(new(x + 0.17f, y + 0.08f, z + 0.12f), new(0.23f, 0.13f, 0.30f), new(0.87f, 0.73f, 0.58f));
    }

    private void Fire(float x, float y, float z)
    {
        for (var i = 0; i < 7; i++)
        {
            var xoff = (i - 3) * 0.12f;
            var height = 0.38f + (i % 3) * 0.13f;
            Cone(new Vector3(x + xoff, y, z), 0.16f - Math.Abs(i - 3) * 0.012f, height,
                i % 2 == 0 ? new(1.0f, 0.48f, 0.10f) : new(1.0f, 0.73f, 0.20f), 10);
        }
    }

    private void CapsuleTorso(float x, float y, float z, Vector3 head, Vector3 body)
    {
        Sphere(new(x, y + 0.68f, z), body, new(0.56f, 0.41f, 0.27f));
        Sphere(new(x, y + 1.42f, z), head, new(0.70f, 0.54f, 0.36f));
    }

    private void ButtonEye(float x, float y, float z)
    {
        Sphere(new(x, y, z), new(0.14f, 0.15f, 0.035f), new(0.18f, 0.10f, 0.07f));
        Sphere(new(x, y, z + 0.03f), new(0.07f, 0.08f, 0.015f), new(0.91f, 0.81f, 0.65f));
    }

    private void Sphere(Vector3 center, Vector3 radius, Vector3 color, int rings = 20, int segments = 24)
    {
        for (var lat = 0; lat < rings; lat++)
        {
            var p0 = -MathF.PI / 2 + MathF.PI * lat / rings;
            var p1 = -MathF.PI / 2 + MathF.PI * (lat + 1) / rings;
            for (var lon = 0; lon < segments; lon++)
            {
                var t0 = MathF.Tau * lon / segments; var t1 = MathF.Tau * (lon + 1) / segments;
                var a = Surface(p0, t0); var b = Surface(p0, t1); var c = Surface(p1, t0); var d = Surface(p1, t1);
                SmoothTriangle(a, Normal(a), c, Normal(c), b, Normal(b), color);
                SmoothTriangle(b, Normal(b), c, Normal(c), d, Normal(d), color);
            }
        }
        Vector3 Surface(float latitude, float longitude)
        {
            var n = new Vector3(MathF.Cos(latitude) * MathF.Cos(longitude), MathF.Sin(latitude), MathF.Cos(latitude) * MathF.Sin(longitude));
            return center + n * radius;
        }
        Vector3 Normal(Vector3 point) => Vector3.Normalize((point - center) / (radius * radius));
    }

    private void Cylinder(Vector3 foot, float radius, float height, Vector3 color, int sides, float taper = 1)
    {
        for (var i = 0; i < sides; i++)
        {
            var a = MathF.Tau * i / sides; var b = MathF.Tau * (i + 1) / sides;
            var p0 = new Vector3(foot.X + MathF.Cos(a) * radius, foot.Y, foot.Z + MathF.Sin(a) * radius);
            var p1 = new Vector3(foot.X + MathF.Cos(b) * radius, foot.Y, foot.Z + MathF.Sin(b) * radius);
            var p2 = new Vector3(foot.X + MathF.Cos(a) * radius * taper, foot.Y + height, foot.Z + MathF.Sin(a) * radius * taper);
            var p3 = new Vector3(foot.X + MathF.Cos(b) * radius * taper, foot.Y + height, foot.Z + MathF.Sin(b) * radius * taper);
            Triangle(p0, p2, p1, color); Triangle(p1, p2, p3, color);
        }
    }

    private void Cone(Vector3 foot, float radius, float height, Vector3 color, int sides)
    {
        var tip = foot + new Vector3(0.07f, height, 0.02f);
        for (var i = 0; i < sides; i++)
        {
            var a = MathF.Tau * i / sides; var b = MathF.Tau * (i + 1) / sides;
            Triangle(tip, foot + new Vector3(MathF.Cos(a) * radius, 0, MathF.Sin(a) * radius),
                foot + new Vector3(MathF.Cos(b) * radius, 0, MathF.Sin(b) * radius), color);
        }
    }

    private void Tube(Vector3 from, Vector3 to, float radiusFrom, float radiusTo, Vector3 color)
    {
        var direction = Vector3.Normalize(to - from);
        var axis = Math.Abs(direction.Y) > 0.91f ? Vector3.UnitX : Vector3.UnitY;
        var u = Vector3.Normalize(Vector3.Cross(direction, axis));
        var v = Vector3.Normalize(Vector3.Cross(direction, u));
        for (var i = 0; i < 12; i++)
        {
            var a = MathF.Tau * i / 12; var b = MathF.Tau * (i + 1) / 12;
            var p0 = from + (u * MathF.Cos(a) + v * MathF.Sin(a)) * radiusFrom;
            var p1 = from + (u * MathF.Cos(b) + v * MathF.Sin(b)) * radiusFrom;
            var p2 = to + (u * MathF.Cos(a) + v * MathF.Sin(a)) * radiusTo;
            var p3 = to + (u * MathF.Cos(b) + v * MathF.Sin(b)) * radiusTo;
            Triangle(p0, p2, p1, color); Triangle(p1, p2, p3, color);
        }
    }

    private void Box(Vector3 center, Vector3 size, Vector3 color)
    {
        var h = size * 0.5f;
        var p = new[] { center + new Vector3(-h.X,-h.Y,-h.Z), center + new Vector3(h.X,-h.Y,-h.Z),
            center + new Vector3(h.X,h.Y,-h.Z), center + new Vector3(-h.X,h.Y,-h.Z),
            center + new Vector3(-h.X,-h.Y,h.Z), center + new Vector3(h.X,-h.Y,h.Z),
            center + new Vector3(h.X,h.Y,h.Z), center + new Vector3(-h.X,h.Y,h.Z) };
        Quad(p[0],p[1],p[2],p[3],color); Quad(p[5],p[4],p[7],p[6],color);
        Quad(p[4],p[0],p[3],p[7],color); Quad(p[1],p[5],p[6],p[2],color);
        Quad(p[3],p[2],p[6],p[7],color); Quad(p[4],p[5],p[1],p[0],color);
    }

    private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 color)
    { Triangle(a, b, c, color); Triangle(a, c, d, color); }

    private void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 color)
    {
        var normal = Vector3.Normalize(Vector3.Cross(b - a, c - a));
        Add(a, normal, color); Add(b, normal, color); Add(c, normal, color);
    }

    private void SmoothTriangle(Vector3 a, Vector3 na, Vector3 b, Vector3 nb, Vector3 c, Vector3 nc, Vector3 color)
    {
        Add(a, na, color); Add(b, nb, color); Add(c, nc, color);
    }

    private void Add(Vector3 position, Vector3 normal, Vector3 color)
    {
        vertices.Add(position.X); vertices.Add(position.Y); vertices.Add(position.Z);
        vertices.Add(normal.X); vertices.Add(normal.Y); vertices.Add(normal.Z);
        vertices.Add(color.X); vertices.Add(color.Y); vertices.Add(color.Z);
    }
}
