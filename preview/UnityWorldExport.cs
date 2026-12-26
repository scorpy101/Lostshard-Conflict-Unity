using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using Lostshard.Protocol;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private static string exportTextures = "";
    private static readonly Dictionary<Brush, string> exportedBrushes = new();

    private static void ExportUnityDistricts(string directory)
    {
        Directory.CreateDirectory(directory);
        exportTextures = Path.Combine(directory, "Textures");
        Directory.CreateDirectory(exportTextures);
        exportedBrushes.Clear();
        for (var x = -6; x < 6; x++)
        for (var z = -6; z < 6; z++)
        {
            var model = MakeDistrict(x, z, false);
            if (model != null) WriteModel(model, Path.Combine(directory, $"district_{x}_{z}.bytes"));
        }
        var plants = new List<object>();
        foreach (var (x, z, scale) in OrderGarden.Trees)
            plants.Add(new { x, z, y = WorldTerrain.GroundAt(x, z), scale, crown = false });
        foreach (var (x, z) in TownLandmarks.CrownTrees)
            plants.Add(new { x, z, y = OrderSpiralWalk.GardenFloor, scale = 0.52, crown = true });
        File.WriteAllText(Path.Combine(directory, "town_plants.json"), JsonSerializer.Serialize(new { plants }));
        // Keep Unity's visible, hittable trees on the same IDs and footprint as the server.
        var forest = ForestRules.Near(0, 0, 1000)
            .Select(tree => new { id = (int)tree.Id, x = tree.X, z = tree.Z, size = tree.Size })
            .OrderBy(tree => tree.id).ToArray();
        var resourceDirectory = Path.GetDirectoryName(Path.GetFullPath(directory).TrimEnd(Path.DirectorySeparatorChar))!;
        File.WriteAllText(Path.Combine(resourceDirectory, "ForestLayout.json"),
            JsonSerializer.Serialize(new { trees = forest }));
        WriteTownPaving(Path.Combine(directory, "TownPaving.png"));
        WriteModel(DrawChaosCavern(), Path.Combine(directory, "chaos_cavern.bytes"));
        ExportUnitySkullLava(Path.Combine(directory, "chaos_skull_lava.bytes"));
        ExportUnityWildlife(directory);
        foreach (var species in Enum.GetValues<AdventurerSpecies>())
        {
            var asset = CharacterAsset.For(species, true);
            if (asset?.Part("body") is { } model)
                WriteModel(model, Path.Combine(directory, $"avatar_{(int)species}.bytes"));
        }
    }

    private static void ExportUnitySkullLava(string path) =>
        WriteModel(new GeometryModel3D(MakeLavaSurface(), new DiffuseMaterial(Brushes.White)), path);

    private static void ExportUnityWildlife(string directory)
    {
        Directory.CreateDirectory(directory);
        exportTextures = Path.Combine(directory, "Textures");
        Directory.CreateDirectory(exportTextures);
        var models = new[] { (Model3D)Briarback(false), WispModel(false), HareModel(), FieldhenModel(), CragwolfModel(false) };
        for (var i = 0; i < models.Length; i++)
            WriteModel(models[i], Path.Combine(directory, $"wildlife_{i}.bytes"));
    }

    private static void WriteTownPaving(string path)
    {
        const int width = 960, height = 1200;
        var pixels = new byte[width * height * 4];
        var colors = new Dictionary<string, Color>();
        for (var row = 0; row < height; row++)
        for (var col = 0; col < width; col++)
        {
            var x = -80 + (col + 0.5) * 160 / width;
            var z = 120 - (row + 0.5) * 200 / height;
            var paving = TownLayout.Paving(x, z);
            if (paving == null) continue;
            if (!colors.TryGetValue(paving, out var color))
                colors[paving] = color = (Color)ColorConverter.ConvertFromString(paving);
            var i = (row * width + col) * 4;
            pixels[i] = color.B; pixels[i+1] = color.G; pixels[i+2] = color.R; pixels[i+3] = 255;
        }
        var bitmap = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, width * 4);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var file = File.Create(path);
        encoder.Save(file);
    }

    private static void WriteModel(Model3D model, string path)
    {
        var temporary = path + ".tmp";
        using (var writer = new BinaryWriter(File.Create(temporary)))
        {
            writer.Write(0x4C534432);
            WriteNode(model, Matrix3D.Identity, writer);
        }
        File.Move(temporary, path, true);
    }

    private static void WriteNode(Model3D node, Matrix3D parent, BinaryWriter writer)
    {
        var transform = node.Transform?.Value ?? Matrix3D.Identity;
        transform.Append(parent);
        if (node is Model3DGroup group)
        {
            foreach (var child in group.Children) WriteNode(child, transform, writer);
            return;
        }
        if (node is not GeometryModel3D { Geometry: MeshGeometry3D mesh } geometry ||
            mesh.Positions.Count == 0 || mesh.TriangleIndices.Count == 0) return;
        var brush = FindBrush(geometry.Material);
        var color = brush is SolidColorBrush solid ? solid.Color : Colors.Gray;
        var texture = mesh.TextureCoordinates.Count == mesh.Positions.Count ? ExportBrush(brush) : "";
        if (texture.Length > 0) color = Colors.White;
        writer.Write((uint)(color.R << 24 | color.G << 16 | color.B << 8 | color.A));
        writer.Write(texture);
        writer.Write(mesh.Positions.Count);
        writer.Write(mesh.TriangleIndices.Count);
        for (var i = 0; i < mesh.Positions.Count; i++)
        {
            var p = transform.Transform(mesh.Positions[i]);
            if (color.R == 0x31 && color.G == 0x63 && color.B == 0xAA)
            {
                // The original raised ORDER letters face the opposite handedness in Unity.
                foreach (var gate in TownGates.Order)
                {
                    if (Math.Abs(gate.Along(p.X, p.Z)) > 2 || Math.Abs(gate.Across(p.X, p.Z)) > 9 ||
                        p.Y < gate.Ground + 6) continue;
                    p = gate.CrossesX
                        ? new Point3D(p.X, p.Y, 2 * gate.Z - p.Z)
                        : new Point3D(2 * gate.X - p.X, p.Y, p.Z);
                    break;
                }
            }
            if (color.R == 0xE7 && color.G == 0xB9 && color.B == 0x50 &&
                p.X > -21 && p.X < -19.5 && p.Y > TownBanks.Order.Floor + 4)
            {
                var center = TownLandmarks.OrderDistrict.CenterZ - 14.5 * TownLandmarks.OrderDistrict.CellDepth;
                if (Math.Abs(p.Z - center) < 1.2)
                    p = new Point3D(p.X, p.Y, 2 * center - p.Z);
            }
            writer.Write((float)p.X); writer.Write((float)p.Y); writer.Write((float)p.Z);
            var uv = mesh.TextureCoordinates.Count == mesh.Positions.Count ? mesh.TextureCoordinates[i] : default;
            // Unity views the authored sign faces from the opposite horizontal side.
            writer.Write((float)(brush is DrawingBrush ? 1 - uv.X : uv.X)); writer.Write((float)(1 - uv.Y));
        }
        foreach (var index in mesh.TriangleIndices) writer.Write(index);
    }

    private static Brush? FindBrush(Material? material) => material switch
    {
        DiffuseMaterial diffuse => diffuse.Brush,
        EmissiveMaterial emissive => emissive.Brush,
        MaterialGroup group => group.Children.Select(FindBrush).FirstOrDefault(b => b != null),
        _ => null
    };

    private static string ExportBrush(Brush? brush)
    {
        if (brush == null) return "";
        if (exportedBrushes.TryGetValue(brush, out var found)) return found;
        BitmapSource bitmap;
        if (brush is ImageBrush { ImageSource: BitmapSource image }) bitmap = image;
        else if (brush is DrawingBrush drawing)
        {
            var visual = new DrawingVisual();
            using (var context = visual.RenderOpen())
                context.DrawRectangle(drawing, null, new Rect(0, 0, 512, 116));
            var rendered = new RenderTargetBitmap(512, 116, 96, 96, PixelFormats.Pbgra32);
            rendered.Render(visual);
            bitmap = rendered;
        }
        else return "";
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var data = new MemoryStream();
        encoder.Save(data);
        var bytes = data.ToArray();
        var name = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        var path = Path.Combine(exportTextures, name + ".png");
        if (!File.Exists(path)) File.WriteAllBytes(path, bytes);
        exportedBrushes.Add(brush, name);
        return name;
    }
}
