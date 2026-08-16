using Game1.Defs;

namespace Game1.ArtGen;

/// <summary>
/// Inspection sheets — PNGs written for a human to look at, never shipped.
///
///   tools/art.sh --preview /tmp/art
///
/// The point is that a sprite is 16px, so judging it in the atlas is impossible. These blow
/// each one up, put it on backgrounds of different brightness (which is what the outline has
/// to survive), and tile it so a seam in a repeating texture is obvious. Look at these before
/// deciding art is finished.
/// </summary>
public static class Preview
{
    private const int Scale = 8;
    private const int Pad = 4;

    public static void Generate(string dir)
    {
        Directory.CreateDirectory(dir);
        Contact(Path.Combine(dir, "sprites.png"));
        Tiled(Path.Combine(dir, "tiled.png"));
        Console.WriteLine($"wrote {dir}/sprites.png, {dir}/tiled.png");
    }

    /// <summary>Every sprite, magnified, in a row over three background bands: dark, mid and
    /// light. A sprite that vanishes into one of them needs a stronger outline.</summary>
    private static void Contact(string path)
    {
        int cell = Atlas.Cell * Scale + Pad * 2;
        var bands = new[] { new Rgba(20, 20, 26), new Rgba(120, 120, 128), new Rgba(232, 232, 238) };

        var sheet = new Canvas(cell * Atlas.All.Length, cell * bands.Length);

        for (int b = 0; b < bands.Length; b++)
        {
            sheet.Rect(0, b * cell, sheet.W, cell, bands[b]);
            for (int i = 0; i < Atlas.All.Length; i++)
                BlitScaled(Sprites.Draw(Atlas.All[i], AtlasSheet.Seed + (int)Atlas.All[i] * 7919),
                    sheet, i * cell + Pad, b * cell + Pad);
        }

        Png.Write(path, sheet.W, sheet.H, sheet.Px);
    }

    /// <summary>The ground tile repeated 6x6 at 4x. Any seam or repeat the eye can latch onto
    /// shows up here and nowhere else — see the wrapping note in Sprites.Tile.</summary>
    private static void Tiled(string path)
    {
        const int scale = 4, reps = 6;
        var tile = Sprites.Draw(Sprite.Tile, AtlasSheet.Seed + (int)Sprite.Tile * 7919);
        var sheet = new Canvas(Atlas.Cell * scale * reps, Atlas.Cell * scale * reps);

        for (int ty = 0; ty < reps; ty++)
            for (int tx = 0; tx < reps; tx++)
                BlitScaled(tile, sheet, tx * Atlas.Cell * scale, ty * Atlas.Cell * scale, scale);

        Png.Write(path, sheet.W, sheet.H, sheet.Px);
    }

    /// <summary>Nearest-neighbour magnification — pixel art must never be smoothed.</summary>
    private static void BlitScaled(Canvas src, Canvas dst, int ox, int oy, int scale = Scale)
    {
        for (int y = 0; y < src.H * scale; y++)
            for (int x = 0; x < src.W * scale; x++)
                dst.Blend(ox + x, oy + y, src.Get(x / scale, y / scale));
    }
}
