using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;
using Silk.NET.OpenGL;

namespace Lostshard.Engine;

internal sealed unsafe class ObjCharacter : IDisposable
{
    public uint VertexArray { get; }
    public uint Texture { get; }
    public uint VertexCount { get; }
    private readonly GL gl;
    private readonly uint buffer;

    public ObjCharacter(GL gl, string name)
    {
        this.gl = gl;
        var folder = Path.Combine(AppContext.BaseDirectory, "Characters", name);
        // Use the original Meshy export for the playable cast. play.obj is the
        // decimated preview mesh (about one tenth the faces) and looked visibly
        // coarse beside the supplied concept art.
        var objPath = Path.Combine(folder, name + ".obj");
        if (!File.Exists(objPath)) objPath = Path.Combine(folder, "play.obj");
        var sourcePositions = new List<Vector3>();
        var sourceNormals = new List<Vector3>();
        var sourceUv = new List<Vector2>();
        var output = new List<float>();
        foreach (var line in File.ReadLines(objPath))
        {
            var fields = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (fields.Length == 0) continue;
            switch (fields[0])
            {
                case "v" when fields.Length >= 4:
                    sourcePositions.Add(new Vector3(Parse(fields[1]), Parse(fields[2]), Parse(fields[3])));
                    break;
                case "vn" when fields.Length >= 4:
                    sourceNormals.Add(Vector3.Normalize(new Vector3(Parse(fields[1]), Parse(fields[2]), Parse(fields[3]))));
                    break;
                case "vt" when fields.Length >= 3:
                    sourceUv.Add(new Vector2(Parse(fields[1]), Parse(fields[2])));
                    break;
                case "f" when fields.Length >= 4:
                    for (var i = 2; i < fields.Length - 1; i++)
                    {
                        Add(fields[1]); Add(fields[i]); Add(fields[i + 1]);
                    }
                    break;
            }
        }
        if (output.Count == 0) throw new InvalidDataException($"No triangles found in {objPath}.");
        var min = new Vector3(output.WhereIndex(0).Min(), output.WhereIndex(1).Min(), output.WhereIndex(2).Min());
        var max = new Vector3(output.WhereIndex(0).Max(), output.WhereIndex(1).Max(), output.WhereIndex(2).Max());
        var center = (min + max) * 0.5f;
        var scale = 1.82f / Math.Max(0.01f, max.Y - min.Y);
        for (var i = 0; i < output.Count; i += 8)
        {
            output[i] = (output[i] - center.X) * scale;
            output[i + 1] = (output[i + 1] - min.Y) * scale;
            output[i + 2] = (output[i + 2] - center.Z) * scale;
        }
        VertexCount = (uint)(output.Count / 8);
        VertexArray = gl.GenVertexArray(); gl.BindVertexArray(VertexArray);
        buffer = gl.GenBuffer(); gl.BindBuffer(BufferTargetARB.ArrayBuffer, buffer);
        fixed (float* ptr = output.ToArray())
            gl.BufferData(BufferTargetARB.ArrayBuffer, (nuint)(output.Count * sizeof(float)), ptr, BufferUsageARB.StaticDraw);
        var stride = 8 * sizeof(float);
        gl.EnableVertexAttribArray(0); gl.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, (uint)stride, (void*)0);
        gl.EnableVertexAttribArray(1); gl.VertexAttribPointer(1, 3, VertexAttribPointerType.Float, false, (uint)stride, (void*)(3 * sizeof(float)));
        gl.EnableVertexAttribArray(3); gl.VertexAttribPointer(3, 2, VertexAttribPointerType.Float, false, (uint)stride, (void*)(6 * sizeof(float)));
        Texture = LoadTexture(Path.Combine(folder, name + ".png"));

        void Add(string face)
        {
            var ids = face.Split('/');
            var p = Index(ids[0], sourcePositions.Count);
            var t = ids.Length > 1 && ids[1].Length > 0 ? Index(ids[1], sourceUv.Count) : -1;
            var n = ids.Length > 2 && ids[2].Length > 0 ? Index(ids[2], sourceNormals.Count) : -1;
            var pos = sourcePositions[p];
            var normal = n >= 0 ? sourceNormals[n] : Vector3.UnitY;
            var uv = t >= 0 ? sourceUv[t] : Vector2.Zero;
            output.AddRange([pos.X, pos.Y, pos.Z, normal.X, normal.Y, normal.Z, uv.X, uv.Y]);
        }
    }

    private uint LoadTexture(string path)
    {
        using var bitmap = new Bitmap(path);
        using var normalized = new Bitmap(bitmap.Width, bitmap.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using (var paint = Graphics.FromImage(normalized)) paint.DrawImage(bitmap, 0, 0, bitmap.Width, bitmap.Height);
        var area = new Rectangle(0, 0, normalized.Width, normalized.Height);
        var bits = normalized.LockBits(area, ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        try
        {
            var stride = Math.Abs(bits.Stride);
            var pixels = new byte[stride * normalized.Height];
            Marshal.Copy(bits.Scan0, pixels, 0, pixels.Length);
            var packed = new byte[normalized.Width * normalized.Height * 4];
            for (var y = 0; y < normalized.Height; y++)
            for (var x = 0; x < normalized.Width; x++)
            {
                var src = y * stride + x * 4;
                var dst = ((normalized.Height - y - 1) * normalized.Width + x) * 4;
                packed[dst] = pixels[src]; packed[dst + 1] = pixels[src + 1];
                packed[dst + 2] = pixels[src + 2]; packed[dst + 3] = pixels[src + 3];
            }
            var tex = gl.GenTexture(); gl.BindTexture(TextureTarget.Texture2D, tex);
            gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)GLEnum.Repeat);
            gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)GLEnum.Repeat);
            gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)GLEnum.LinearMipmapLinear);
            gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)GLEnum.Linear);
            fixed (byte* ptr = packed)
                // Imported character textures are authored in sRGB color space. Let GL
                // linearize them before the scene lighting and display transfer curve.
                gl.TexImage2D(TextureTarget.Texture2D, 0, InternalFormat.Srgb8Alpha8, (uint)normalized.Width,
                    (uint)normalized.Height, 0, Silk.NET.OpenGL.PixelFormat.Bgra, PixelType.UnsignedByte, ptr);
            gl.GenerateMipmap(TextureTarget.Texture2D);
            return tex;
        }
        finally { normalized.UnlockBits(bits); }
    }

    public void Dispose()
    {
        gl.DeleteBuffer(buffer); gl.DeleteVertexArray(VertexArray); gl.DeleteTexture(Texture);
    }

    private static float Parse(string value) => float.Parse(value, NumberStyles.Float, CultureInfo.InvariantCulture);
    private static int Index(string value, int count)
    {
        var item = int.Parse(value, CultureInfo.InvariantCulture);
        var index = item < 0 ? count + item : item - 1;
        return index >= 0 && index < count ? index : throw new InvalidDataException("OBJ index outside the asset.");
    }
}

internal static class FloatListExtensions
{
    public static IEnumerable<float> WhereIndex(this IReadOnlyList<float> values, int index)
    {
        for (var i = index; i < values.Count; i += 8) yield return values[i];
    }
}
