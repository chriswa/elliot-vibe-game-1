using Game1.Defs;

namespace Game1.ArtGen;

/// <summary>A mutable RGBA pixel buffer with the handful of primitives the sprite
/// generators need. Source-over blending; out-of-bounds writes are dropped.</summary>
public sealed class Canvas(int width, int height)
{
    public readonly int W = width, H = height;
    public readonly byte[] Px = new byte[width * height * 4];

    public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < W && y < H;

    public Rgba Get(int x, int y)
    {
        if (!InBounds(x, y)) return Rgba.Transparent;
        int i = (y * W + x) * 4;
        return new Rgba(Px[i], Px[i + 1], Px[i + 2], Px[i + 3]);
    }

    /// <summary>Replaces the pixel outright (no blending).</summary>
    public void Set(int x, int y, Rgba c)
    {
        if (!InBounds(x, y)) return;
        int i = (y * W + x) * 4;
        Px[i] = c.R; Px[i + 1] = c.G; Px[i + 2] = c.B; Px[i + 3] = c.A;
    }

    /// <summary>Source-over composite of <paramref name="c"/> onto the existing pixel.</summary>
    public void Blend(int x, int y, Rgba c)
    {
        if (!InBounds(x, y) || c.A == 0) return;
        if (c.A == 255) { Set(x, y, c); return; }

        var d = Get(x, y);
        float sa = c.A / 255f;
        float da = d.A / 255f;
        float oa = sa + da * (1f - sa);
        if (oa <= 0f) { Set(x, y, Rgba.Transparent); return; }

        byte Mix(byte s, byte dv) => (byte)((s / 255f * sa + dv / 255f * da * (1f - sa)) / oa * 255f);
        Set(x, y, new Rgba(Mix(c.R, d.R), Mix(c.G, d.G), Mix(c.B, d.B), (byte)(oa * 255f)));
    }

    public void Rect(int x, int y, int w, int h, Rgba c)
    {
        for (int yy = y; yy < y + h; yy++)
            for (int xx = x; xx < x + w; xx++)
                Blend(xx, yy, c);
    }

    /// <summary>Filled disc. Centre is in pixel-centre coordinates, so (7.5, 7.5) is the
    /// middle of a 16x16 sprite.</summary>
    public void Disc(float cx, float cy, float r, Rgba c)
    {
        int x0 = (int)MathF.Floor(cx - r), x1 = (int)MathF.Ceiling(cx + r);
        int y0 = (int)MathF.Floor(cy - r), y1 = (int)MathF.Ceiling(cy + r);
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                if (dx * dx + dy * dy <= r * r) Blend(x, y, c);
            }
    }

    /// <summary>Filled axis-aligned ellipse — squat bushes and mushroom caps.</summary>
    public void Ellipse(float cx, float cy, float rx, float ry, Rgba c)
    {
        int x0 = (int)MathF.Floor(cx - rx), x1 = (int)MathF.Ceiling(cx + rx);
        int y0 = (int)MathF.Floor(cy - ry), y1 = (int)MathF.Ceiling(cy + ry);
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                if (dx * dx + dy * dy <= 1f) Blend(x, y, c);
            }
    }

    /// <summary>Vertical stalk with optional lean, one pixel wide.</summary>
    public void Stalk(int x, int yBottom, int yTop, float lean, Rgba c)
    {
        for (int y = yTop; y <= yBottom; y++)
        {
            float t = yBottom == yTop ? 0f : (yBottom - y) / (float)(yBottom - yTop);
            Blend(x + (int)MathF.Round(lean * t), y, c);
        }
    }

    /// <summary>
    /// Surrounds every opaque pixel with a 1px outline in the transparent space around it.
    /// Sprites sit on terrain of unpredictable colour, so this is what keeps them readable.
    /// </summary>
    public void Outline(Rgba color)
    {
        var mask = new bool[W * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                if (Get(x, y).A != 0) continue;
                bool touches =
                    Get(x - 1, y).A > 128 || Get(x + 1, y).A > 128 ||
                    Get(x, y - 1).A > 128 || Get(x, y + 1).A > 128;
                if (touches) mask[y * W + x] = true;
            }
        for (int i = 0; i < mask.Length; i++)
            if (mask[i]) Set(i % W, i / W, color);
    }

    /// <summary>Copies this canvas into a larger sheet at the given offset.</summary>
    public void BlitInto(Canvas sheet, int ox, int oy)
    {
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
                sheet.Set(ox + x, oy + y, Get(x, y));
    }
}
