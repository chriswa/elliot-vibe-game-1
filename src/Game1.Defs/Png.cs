using System.IO.Compression;

namespace Game1.Defs;

/// <summary>
/// Minimal 8-bit RGBA PNG encoder — enough to emit sprite sheets, nothing more.
///
/// Hand-rolled rather than pulled from a package because generating pixel art is raw
/// buffer work (every pixel is decided by a formula, not composited from shapes), so an
/// imaging library would add a dependency without saving any code. This also keeps the
/// art generator buildable with no network access.
/// </summary>
public static class Png
{
    public static void Write(string path, int width, int height, byte[] rgba)
    {
        if (rgba.Length != width * height * 4)
            throw new ArgumentException($"expected {width * height * 4} bytes, got {rgba.Length}");

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        using var fs = File.Create(path);

        fs.Write([0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A]);

        // IHDR: 8-bit, colour type 6 (RGBA), no interlace.
        var ihdr = new byte[13];
        WriteBigEndian(ihdr, 0, (uint)width);
        WriteBigEndian(ihdr, 4, (uint)height);
        ihdr[8] = 8; ihdr[9] = 6; ihdr[10] = 0; ihdr[11] = 0; ihdr[12] = 0;
        Chunk(fs, "IHDR", ihdr);

        // Scanlines, each prefixed with filter type 0 (None). Pixel art compresses fine
        // without per-line filter heuristics.
        int stride = width * 4;
        var raw = new byte[height * (stride + 1)];
        for (int y = 0; y < height; y++)
        {
            raw[y * (stride + 1)] = 0;
            Array.Copy(rgba, y * stride, raw, y * (stride + 1) + 1, stride);
        }

        using var deflated = new MemoryStream();
        using (var z = new ZLibStream(deflated, CompressionLevel.Optimal, leaveOpen: true))
            z.Write(raw, 0, raw.Length);
        Chunk(fs, "IDAT", deflated.ToArray());

        Chunk(fs, "IEND", []);
    }

    private static void WriteBigEndian(byte[] dst, int offset, uint v)
    {
        dst[offset] = (byte)(v >> 24);
        dst[offset + 1] = (byte)(v >> 16);
        dst[offset + 2] = (byte)(v >> 8);
        dst[offset + 3] = (byte)v;
    }

    private static void Chunk(Stream fs, string type, byte[] data)
    {
        var len = new byte[4];
        WriteBigEndian(len, 0, (uint)data.Length);
        fs.Write(len);

        var body = new byte[4 + data.Length];
        for (int i = 0; i < 4; i++) body[i] = (byte)type[i];
        Array.Copy(data, 0, body, 4, data.Length);
        fs.Write(body);

        var crc = new byte[4];
        WriteBigEndian(crc, 0, Crc32(body));
        fs.Write(crc);
    }

    private static readonly uint[] CrcTable = BuildCrcTable();

    private static uint[] BuildCrcTable()
    {
        var t = new uint[256];
        for (uint i = 0; i < 256; i++)
        {
            uint c = i;
            for (int k = 0; k < 8; k++)
                c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            t[i] = c;
        }
        return t;
    }

    private static uint Crc32(byte[] data)
    {
        uint c = 0xFFFFFFFFu;
        foreach (var b in data) c = CrcTable[(c ^ b) & 0xFF] ^ (c >> 8);
        return c ^ 0xFFFFFFFFu;
    }
}
