using System.Buffers.Binary;
using System.IO.Compression;
using System.Runtime.InteropServices;

namespace SchoolRush.Tests;

/// <summary>Reads the 8-bit RGBA PNGs in the game's Content folder.</summary>
internal sealed class PngImage
{
    private readonly byte[] _pixels;

    public int Width { get; }
    public int Height { get; }

    private PngImage(int width, int height, byte[] pixels)
    {
        Width = width;
        Height = height;
        _pixels = pixels;
    }

    /// <summary>One value per pixel with red in the lowest byte, as the game reads textures.</summary>
    public uint[] PackedPixels() => MemoryMarshal.Cast<byte, uint>(_pixels).ToArray();

    public bool IsOpaque(int x, int y) => _pixels[(y * Width + x) * 4 + 3] > 0;

    public static string ContentPath(string name)
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
        {
            var path = Path.Combine(dir.FullName, "src", "SchoolRush", "Content", name);
            if (File.Exists(path)) return path;
        }
        throw new FileNotFoundException(name);
    }

    public static PngImage Load(string name)
    {
        var data = File.ReadAllBytes(ContentPath(name));
        int width = 0, height = 0;
        using var packed = new MemoryStream();
        for (var at = 8; at < data.Length;)
        {
            var length = BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(at));
            var type = System.Text.Encoding.ASCII.GetString(data, at + 4, 4);
            var body = data.AsSpan(at + 8, length);
            if (type == "IHDR")
            {
                width = BinaryPrimitives.ReadInt32BigEndian(body);
                height = BinaryPrimitives.ReadInt32BigEndian(body[4..]);
                if (body[8] != 8 || body[9] != 6 || body[12] != 0) throw new NotSupportedException($"{name} is not a plain 8-bit RGBA PNG.");
            }
            else if (type == "IDAT")
            {
                packed.Write(body);
            }
            at += length + 12;
        }

        packed.Position = 0;
        using var raw = new ZLibStream(packed, CompressionMode.Decompress);
        var stride = width * 4;
        var pixels = new byte[stride * height];
        var line = new byte[stride + 1];
        for (var y = 0; y < height; y++)
        {
            raw.ReadExactly(line);
            for (var i = 0; i < stride; i++)
            {
                var here = y * stride + i;
                int left = i >= 4 ? pixels[here - 4] : 0;
                int up = y > 0 ? pixels[here - stride] : 0;
                int corner = i >= 4 && y > 0 ? pixels[here - stride - 4] : 0;
                var predicted = line[0] switch
                {
                    0 => 0,
                    1 => left,
                    2 => up,
                    3 => (left + up) / 2,
                    4 => Paeth(left, up, corner),
                    _ => throw new InvalidDataException($"{name} has an unknown row filter.")
                };
                pixels[here] = (byte)(line[i + 1] + predicted);
            }
        }
        return new PngImage(width, height, pixels);
    }

    private static int Paeth(int left, int up, int corner)
    {
        var estimate = left + up - corner;
        int dl = Math.Abs(estimate - left), du = Math.Abs(estimate - up), dc = Math.Abs(estimate - corner);
        return dl <= du && dl <= dc ? left : du <= dc ? up : corner;
    }
}
