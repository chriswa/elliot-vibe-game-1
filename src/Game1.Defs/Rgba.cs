namespace Game1.Defs;

/// <summary>
/// A plain 8-bit RGBA colour. Exists so this assembly can describe palettes without
/// referencing MonoGame; the game converts to <c>Microsoft.Xna.Framework.Color</c> at the
/// boundary and the art generator writes the bytes straight into a PNG.
/// </summary>
public readonly struct Rgba(byte r, byte g, byte b, byte a = 255)
{
    public readonly byte R = r, G = g, B = b, A = a;

    public static readonly Rgba Transparent = new(0, 0, 0, 0);

    /// <summary>Linear blend; <paramref name="t"/> is clamped to 0..1 (0 = this, 1 = other).</summary>
    public Rgba Lerp(Rgba o, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return new Rgba(
            (byte)(R + (o.R - R) * t),
            (byte)(G + (o.G - G) * t),
            (byte)(B + (o.B - B) * t),
            (byte)(A + (o.A - A) * t));
    }

    /// <summary>Brightens (t &gt; 0) or darkens (t &lt; 0) towards white/black, preserving alpha.</summary>
    public Rgba Shade(float t) => t >= 0f
        ? Lerp(new Rgba(255, 255, 255, A), t)
        : Lerp(new Rgba(0, 0, 0, A), -t);

    public Rgba WithAlpha(byte a) => new(R, G, B, a);
}
