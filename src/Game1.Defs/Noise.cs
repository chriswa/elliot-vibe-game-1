namespace Game1.Defs;

/// <summary>
/// Smooth value noise built on <see cref="Hash"/>.
///
/// Every function takes a <c>period</c>: when it is positive the integer lattice wraps at
/// that period, so the field is exactly tileable. Generated sprite art relies on that: a
/// texture authored from a field that wraps over the sprite has no seam when it repeats.
/// Pass <c>period = 0</c> for an unbounded field (world-scale terrain or biomes).
///
/// The axes may wrap at different periods, so a texture can stretch its noise along one axis
/// without losing tileability.
/// </summary>
public static class Noise
{
    private static float Lattice(int x, int y, int periodX, int periodY, int seed)
    {
        if (periodX > 0) x = ((x % periodX) + periodX) % periodX;
        if (periodY > 0) y = ((y % periodY) + periodY) % periodY;
        return Hash.Float01(x, y, seed);
    }

    /// <summary>Bilinear value noise with smoothstep interpolation. Returns 0..1.</summary>
    public static float Value(float x, float y, int period, int seed)
        => Value(x, y, period, period, seed);

    public static float Value(float x, float y, int periodX, int periodY, int seed)
    {
        int x0 = (int)MathF.Floor(x), y0 = (int)MathF.Floor(y);
        float fx = x - x0, fy = y - y0;
        float u = fx * fx * (3f - 2f * fx);
        float v = fy * fy * (3f - 2f * fy);

        float a = Lattice(x0, y0, periodX, periodY, seed);
        float b = Lattice(x0 + 1, y0, periodX, periodY, seed);
        float c = Lattice(x0, y0 + 1, periodX, periodY, seed);
        float d = Lattice(x0 + 1, y0 + 1, periodX, periodY, seed);

        return (a + (b - a) * u) + ((c + (d - c) * u) - (a + (b - a) * u)) * v;
    }

    /// <summary>
    /// Fractal (summed-octave) value noise, returns 0..1. The period doubles alongside the
    /// frequency so a tileable field stays tileable at every octave.
    /// </summary>
    public static float Fbm(float x, float y, int octaves, int period, int seed,
        float lacunarity = 2f, float gain = 0.5f)
        => Fbm(x, y, octaves, period, period, seed, lacunarity, gain);

    public static float Fbm(float x, float y, int octaves, int periodX, int periodY, int seed,
        float lacunarity = 2f, float gain = 0.5f)
    {
        float sum = 0f, amp = 1f, total = 0f, freq = 1f;
        int px = periodX, py = periodY;
        for (int i = 0; i < octaves; i++)
        {
            sum += Value(x * freq, y * freq, px, py, seed + i * 7919) * amp;
            total += amp;
            amp *= gain;
            freq *= lacunarity;
            if (px > 0) px = (int)MathF.Round(px * lacunarity);
            if (py > 0) py = (int)MathF.Round(py * lacunarity);
        }
        return total > 0f ? sum / total : 0f;
    }

    /// <summary>Same as <see cref="Fbm"/> but remapped to -1..1.</summary>
    public static float FbmSigned(float x, float y, int octaves, int period, int seed,
        float lacunarity = 2f, float gain = 0.5f)
        => Fbm(x, y, octaves, period, period, seed, lacunarity, gain) * 2f - 1f;

    public static float FbmSigned(float x, float y, int octaves, int periodX, int periodY, int seed,
        float lacunarity = 2f, float gain = 0.5f)
        => Fbm(x, y, octaves, periodX, periodY, seed, lacunarity, gain) * 2f - 1f;

    /// <summary>
    /// Ridged noise — <c>1 - |signed|</c>, giving sharp creases instead of smooth blobs.
    /// Used for wasteland cracks and for the terrain's river-ish channels.
    /// </summary>
    public static float Ridged(float x, float y, int octaves, int period, int seed)
    {
        float n = FbmSigned(x, y, octaves, period, seed);
        return 1f - MathF.Abs(n);
    }
}
