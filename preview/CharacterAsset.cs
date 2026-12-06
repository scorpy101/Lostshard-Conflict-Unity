using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;

namespace Lostshard.Preview;

internal sealed class CharacterAsset(IReadOnlyDictionary<string, Model3D> parts)
{
    private static readonly string[] names = ["ragdoll", "flame-skull", "lizard", "ghost"];
    private static readonly Lazy<CharacterAsset?>[] portraits = MakeCache(null);
    private static readonly Lazy<CharacterAsset?>[] playModels = MakeCache("play.obj");
    private static readonly Lazy<CharacterAsset?>[] townModels = MakeCache("town.obj");
    private static readonly Dictionary<string, BitmapImage> textures = new(StringComparer.OrdinalIgnoreCase);

    public Model3D? Part(string name) => parts.GetValueOrDefault(name);

    public static CharacterAsset? For(AdventurerSpecies species, bool animate) =>
        (uint)species < names.Length ? (animate ? playModels : portraits)[(int)species].Value : null;

    public static CharacterAsset? ForTown(AdventurerSpecies species) =>
        (uint)species < names.Length ? townModels[(int)species].Value : null;

    private static Lazy<CharacterAsset?>[] MakeCache(string? variant) => names.Select((name, index) =>
        new Lazy<CharacterAsset?>(() => Find(name, (AdventurerSpecies)index, variant))).ToArray();

    private static CharacterAsset? Find(string name, AdventurerSpecies species, string? variant)
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "Characters", name);
        var path = Path.Combine(folder, variant ?? name + ".obj");
        if (!File.Exists(path) && variant is not null)
            path = Path.Combine(folder, name + ".obj");
        if (!File.Exists(path))
            return null;
        try
        {
            return Read(path, species);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or FormatException or
                                      ArgumentException or InvalidOperationException or NotSupportedException or OverflowException)
        {
            Trace.TraceWarning("Could not load character mesh {0}. {1}", name, error.Message);
            return null;
        }
    }

    internal static CharacterAsset Read(string path, AdventurerSpecies species)
    {
        var root = Path.GetDirectoryName(Path.GetFullPath(path))!;
        var points = new List<Point3D>();
        var normals = new List<Vector3D>();
        var uv = new List<Point>();
        var materials = new Dictionary<string, Material>(StringComparer.Ordinal);
        var batches = new Dictionary<(string Part, string Material), MeshBatch>();
        var part = "body";
        var material = "";
        foreach (var line in File.ReadLines(path))
        {
            var (key, value) = Directive(line);
            if (key is "g" or "o")
            {
                var name = Words(value).FirstOrDefault()?.ToLowerInvariant();
                part = name is "head" or "flame" or "left_arm" or "right_arm" or "left_leg" or "right_leg"
                    ? name : "body";
                continue;
            }
            if (key == "usemtl")
            {
                material = value;
                continue;
            }
            if (key == "mtllib")
            {
                ReadMaterials(AssetPath(root, root, value), root, materials);
                continue;
            }

            switch (key)
            {
                case "v":
                    var vertex = Numbers(value, 3);
                    points.Add(new Point3D(vertex[0], vertex[1], vertex[2]));
                    break;
                case "vt":
                    var texel = Numbers(value, 2);
                    uv.Add(new Point(texel[0], 1 - texel[1]));
                    break;
                case "vn":
                    var normal = Numbers(value, 3);
                    normals.Add(new Vector3D(normal[0], normal[1], normal[2]));
                    break;
                case "f":
                    var vertices = Words(value);
                    if (vertices.Length < 3)
                        throw new FormatException("An OBJ face needs at least three vertices.");
                    if (!batches.TryGetValue((part, material), out var batch))
                        batches.Add((part, material), batch = new MeshBatch());
                    var first = AddVertex(vertices[0], batch);
                    var previous = AddVertex(vertices[1], batch);
                    for (var i = 2; i < vertices.Length; i++)
                    {
                        var next = AddVertex(vertices[i], batch);
                        batch.Mesh.TriangleIndices.Add(first);
                        batch.Mesh.TriangleIndices.Add(previous);
                        batch.Mesh.TriangleIndices.Add(next);
                        previous = next;
                    }
                    break;
            }
        }

        var bound = Rect3D.Empty;
        foreach (var batch in batches.Values)
            bound.Union(batch.Mesh.Bounds);
        if (bound.IsEmpty || bound.SizeY < 0.001)
            throw new FormatException("The character mesh has no usable upright geometry.");

        var targetHeight = species switch
        {
            AdventurerSpecies.FlameSkull => 2.23,
            AdventurerSpecies.Lizard => 1.96,
            _ => 1.83
        };
        var scale = targetHeight / bound.SizeY;
        var transform = new Transform3DGroup
        {
            Children =
            {
                new TranslateTransform3D(-bound.X - bound.SizeX / 2, -bound.Y, -bound.Z - bound.SizeZ / 2),
                new ScaleTransform3D(scale, scale, scale)
            }
        };
        transform.Freeze();
        var parts = new Dictionary<string, Model3DGroup>(StringComparer.Ordinal);
        foreach (var ((region, surface), batch) in batches)
        {
            if (!parts.TryGetValue(region, out var group))
                parts.Add(region, group = new Model3DGroup { Transform = transform });
            if (!batch.HasNormals)
                batch.Mesh.Normals.Clear();
            if (!batch.HasUv)
                batch.Mesh.TextureCoordinates.Clear();
            var brush = materials.TryGetValue(surface, out var loaded)
                ? loaded : TerrainPalette.Material("#D8CBB8");
            group.Children.Add(new GeometryModel3D(batch.Mesh, brush));
        }
        foreach (var group in parts.Values)
            group.Freeze();
        return new CharacterAsset(parts.ToDictionary(entry => entry.Key, entry => (Model3D)entry.Value));

        int AddVertex(string token, MeshBatch batch)
        {
            var indices = token.Split('/');
            var p = Index(indices[0], points.Count);
            var t = indices.Length > 1 && indices[1].Length > 0 ? Index(indices[1], uv.Count) : -1;
            var n = indices.Length > 2 && indices[2].Length > 0 ? Index(indices[2], normals.Count) : -1;
            if (batch.Indices.TryGetValue((p, t, n), out var existing))
                return existing;
            var next = batch.Mesh.Positions.Count;
            batch.Indices.Add((p, t, n), next);
            batch.Mesh.Positions.Add(points[p]);
            batch.Mesh.TextureCoordinates.Add(t < 0 ? default : uv[t]);
            batch.Mesh.Normals.Add(n < 0 ? default : normals[n]);
            batch.HasUv &= t >= 0;
            batch.HasNormals &= n >= 0;
            return next;
        }
    }

    private static void ReadMaterials(string path, string root, Dictionary<string, Material> materials)
    {
        var folder = Path.GetDirectoryName(path)!;
        var name = "";
        double[] diffuse = [0.85, 0.80, 0.73];
        double[] emission = [0, 0, 0];
        var opacity = 1.0;
        string? texture = null;
        foreach (var line in File.ReadLines(path))
        {
            var (key, value) = Directive(line);
            switch (key)
            {
                case "newmtl":
                    Save();
                    name = value;
                    diffuse = [0.85, 0.80, 0.73];
                    emission = [0, 0, 0];
                    opacity = 1;
                    texture = null;
                    break;
                case "Kd": diffuse = Numbers(value, 3); break;
                case "Ke": emission = Numbers(value, 3); break;
                case "d": opacity = Number(value); break;
                case "Tr": opacity = 1 - Number(value); break;
                case "map_Kd": texture = AssetPath(root, folder, value); break;
            }
        }
        Save();

        void Save()
        {
            if (name.Length == 0)
                return;
            Brush paint = new SolidColorBrush(Color.FromRgb(Channel(diffuse[0]), Channel(diffuse[1]), Channel(diffuse[2])));
            if (texture is not null)
                paint = new ImageBrush(Texture(texture));
            paint.Opacity = Math.Clamp(opacity, 0, 1);
            var group = new MaterialGroup { Children = { new DiffuseMaterial(paint) } };
            if (emission.Any(value => value > 0))
                group.Children.Add(new EmissiveMaterial(new SolidColorBrush(
                    Color.FromRgb(Channel(emission[0]), Channel(emission[1]), Channel(emission[2])))));
            group.Freeze();
            materials[name] = group;
        }
    }

    private static BitmapImage Texture(string path)
    {
        lock (textures)
        {
            if (textures.TryGetValue(path, out var bitmap))
                return bitmap;
            using var stream = File.OpenRead(path);
            bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.StreamSource = stream;
            bitmap.EndInit();
            bitmap.Freeze();
            textures.Add(path, bitmap);
            return bitmap;
        }
    }

    private static string AssetPath(string root, string folder, string relative)
    {
        var text = relative.Trim('"');
        var path = Path.GetFullPath(Path.Combine(folder, text));
        if (Path.IsPathRooted(text) || !path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new FormatException("Character textures and materials must stay in their model folder.");
        return path;
    }

    private static (string Key, string Value) Directive(string line)
    {
        var content = line.Split('#', 2)[0].Trim();
        var split = content.IndexOfAny([' ', '\t']);
        return split < 0 ? (content, "") : (content[..split], content[(split + 1)..].Trim());
    }

    private static string[] Words(string value) =>
        value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

    private static double[] Numbers(string value, int count)
    {
        var words = Words(value);
        if (words.Length < count)
            throw new FormatException("A character asset attribute is missing coordinates.");
        return words.Take(count).Select(Number).ToArray();
    }

    private static double Number(string value)
    {
        var number = double.Parse(value, NumberStyles.Float, CultureInfo.InvariantCulture);
        return double.IsFinite(number) ? number : throw new FormatException("Character coordinates must be finite.");
    }

    private static int Index(string value, int size)
    {
        var index = int.Parse(value, CultureInfo.InvariantCulture);
        var offset = index < 0 ? size + index : index - 1;
        return offset >= 0 && offset < size ? offset : throw new FormatException("Invalid vertex index in character OBJ.");
    }

    private static byte Channel(double value) => (byte)Math.Round(Math.Clamp(value, 0, 1) * 255);

    private sealed class MeshBatch
    {
        public MeshGeometry3D Mesh { get; } = new();
        public Dictionary<(int Position, int Uv, int Normal), int> Indices { get; } = [];
        public bool HasUv { get; set; } = true;
        public bool HasNormals { get; set; } = true;
    }
}
