using FontStashSharp;
using Game1.Defs;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Game1.Core;

/// <summary>Small drawing helpers shared by the renderer and the HUD.</summary>
public static class Gfx
{
    // ---- in-world: everything here draws from the single atlas texture -------------------

    /// <summary>Draws an atlas sprite with its top-left at a world position, 1:1 scale.</summary>
    public static void Sprite(SpriteBatch sb, Texture2D atlas, Defs.Sprite sprite,
        float x, float y, Color tint)
    {
        var (sx, sy, w, h) = Defs.Atlas.Rect(sprite);
        sb.Draw(atlas, new Rectangle((int)MathF.Round(x), (int)MathF.Round(y), w, h),
            new Rectangle(sx, sy, w, h), tint);
    }

    /// <summary>Draws an atlas sprite centred on a world position.</summary>
    public static void SpriteCentered(SpriteBatch sb, Texture2D atlas, Defs.Sprite sprite,
        Vector2 centre, Color tint)
        => Sprite(sb, atlas, sprite, centre.X - Defs.Atlas.Cell / 2f,
            centre.Y - Defs.Atlas.Cell / 2f, tint);

    /// <summary>
    /// Draws the left <paramref name="fraction"/> of a magnified atlas sprite. Health is counted
    /// in quarter hearts, and this is what draws a quarter of one — clipping the source rect
    /// rather than needing four more sprites for every partial state.
    /// </summary>
    public static void SpriteScaledClipped(SpriteBatch sb, Texture2D atlas, Defs.Sprite sprite,
        float x, float y, int scale, float fraction, Color tint)
    {
        fraction = Math.Clamp(fraction, 0f, 1f);
        if (fraction <= 0f) return;

        var (sx, sy, w, h) = Defs.Atlas.Rect(sprite);
        int cut = Math.Max(1, (int)MathF.Round(w * fraction));

        sb.Draw(atlas,
            new Rectangle((int)MathF.Round(x), (int)MathF.Round(y), cut * scale, h * scale),
            new Rectangle(sx, sy, cut, h), tint);
    }

    /// <summary>Draws an atlas sprite centred on a world position, magnified by any factor.
    /// Uses the rotation overload with rotation 0, so a fractional scale stays centred.</summary>
    public static void SpriteCentredScaled(SpriteBatch sb, Texture2D atlas, Defs.Sprite sprite,
        Vector2 centre, float scale, Color tint)
    {
        var (sx, sy, w, h) = Defs.Atlas.Rect(sprite);
        sb.Draw(atlas, centre, new Rectangle(sx, sy, w, h), tint, 0f,
            new Vector2(w / 2f, h / 2f), scale, SpriteEffects.None, 0f);
    }

    /// <summary>
    /// Draws an atlas sprite rotated about its centre. <paramref name="rotation"/> is in
    /// radians, clockwise, with 0 leaving the sprite as authored.
    ///
    /// Deliberately NOT pixel-snapped: rounding a rotating sprite to the pixel grid makes it
    /// jerk between angles. A swinging blade is the case this exists for, and it moves fast
    /// enough that the softer edge never registers.
    /// </summary>
    public static void SpriteRotated(SpriteBatch sb, Texture2D atlas, Defs.Sprite sprite,
        Vector2 centre, float rotation, Color tint)
    {
        var (sx, sy, w, h) = Defs.Atlas.Rect(sprite);
        sb.Draw(atlas, centre, new Rectangle(sx, sy, w, h), tint, rotation,
            new Vector2(w / 2f, h / 2f), 1f, SpriteEffects.None, 0f);
    }

    /// <summary>Draws an atlas sprite magnified by a whole number — for the HUD, where a
    /// 16px sprite is too small to read. Whole numbers only, so point sampling stays exact.</summary>
    public static void SpriteScaled(SpriteBatch sb, Texture2D atlas, Defs.Sprite sprite,
        float x, float y, int scale, Color tint)
    {
        var (sx, sy, w, h) = Defs.Atlas.Rect(sprite);
        sb.Draw(atlas, new Rectangle((int)MathF.Round(x), (int)MathF.Round(y), w * scale, h * scale),
            new Rectangle(sx, sy, w, h), tint);
    }

    /// <summary>A tinted filled rectangle drawn from the atlas's white cell, so it can sit
    /// inside the world batch without forcing a texture switch.</summary>
    public static void WorldRect(SpriteBatch sb, Texture2D atlas, Rectangle rect, Color color)
    {
        var (sx, sy, _, _) = Defs.Atlas.Rect(Defs.Sprite.White);
        // A 1px source window, so no neighbouring cell can bleed in when it is stretched.
        sb.Draw(atlas, rect, new Rectangle(sx + 1, sy + 1, 1, 1), color);
    }

    /// <summary>A hollow world-space rectangle drawn as four fills from the white cell.</summary>
    public static void WorldOutline(SpriteBatch sb, Texture2D atlas, Rectangle r, int thickness, Color color)
    {
        WorldRect(sb, atlas, new Rectangle(r.X, r.Y, r.Width, thickness), color);
        WorldRect(sb, atlas, new Rectangle(r.X, r.Bottom - thickness, r.Width, thickness), color);
        WorldRect(sb, atlas, new Rectangle(r.X, r.Y, thickness, r.Height), color);
        WorldRect(sb, atlas, new Rectangle(r.Right - thickness, r.Y, thickness, r.Height), color);
    }

    // ---- HUD: outside the world batch, so a separate texture costs nothing --------------

    public static void Rect(SpriteBatch sb, Texture2D pixel, Rectangle rect, Color color)
        => sb.Draw(pixel, rect, color);

    /// <summary>A hollow rectangle drawn as four fills. <paramref name="thickness"/> is in
    /// whatever units the current transform is in.</summary>
    public static void Outline(SpriteBatch sb, Texture2D pixel, Rectangle r, int thickness, Color color)
    {
        sb.Draw(pixel, new Rectangle(r.X, r.Y, r.Width, thickness), color);
        sb.Draw(pixel, new Rectangle(r.X, r.Bottom - thickness, r.Width, thickness), color);
        sb.Draw(pixel, new Rectangle(r.X, r.Y, thickness, r.Height), color);
        sb.Draw(pixel, new Rectangle(r.Right - thickness, r.Y, thickness, r.Height), color);
    }

    public static void Text(SpriteBatch sb, SpriteFontBase font, string text, float x, float y, Color color)
        => font.DrawText(sb, text, new Vector2(x, y), color);

    /// <summary>Text with a 1px drop shadow, so the HUD stays readable over any background.</summary>
    public static void TextShadowed(SpriteBatch sb, SpriteFontBase font, string text, float x, float y, Color color)
    {
        font.DrawText(sb, text, new Vector2(x + 1, y + 1), new Color(0, 0, 0, 190));
        font.DrawText(sb, text, new Vector2(x, y), color);
    }
}

/// <summary>Bridges <see cref="Rgba"/> — which Defs uses so it need not reference MonoGame —
/// to the engine's colour type. Conversion happens at this boundary and nowhere else.
///
/// Both sides are STRAIGHT (non-premultiplied) alpha, which is why the batches run with
/// <c>BlendState.NonPremultiplied</c>. Assets are decoded raw from PNG and MonoGame does not
/// premultiply them, so straight alpha is what actually reaches the GPU either way; the
/// blend state is just the half of that agreement it is easy to forget.</summary>
public static class ColorExtensions
{
    public static Color ToColor(this Rgba c) => new(c.R, c.G, c.B, c.A);
}

/// <summary>Float rectangle used for view bounds and AABB tests.</summary>
public readonly struct RectangleF(float x, float y, float w, float h)
{
    public readonly float X = x, Y = y, Width = w, Height = h;

    public float Left => X;
    public float Right => X + Width;
    public float Top => Y;
    public float Bottom => Y + Height;

    public bool Contains(Vector2 p) => p.X >= Left && p.X < Right && p.Y >= Top && p.Y < Bottom;

    public bool Intersects(RectangleF o)
        => Left < o.Right && Right > o.Left && Top < o.Bottom && Bottom > o.Top;
}
