namespace Game1.Defs;

/// <summary>
/// Stateless, position-addressable hashing. Anything procedural should ask "what value
/// belongs at (x, y)?" rather than pull from a stateful RNG, so results are identical no
/// matter what order things are generated in or how many times they are regenerated.
/// </summary>
public static class Hash
{
    public static uint U32(int x, int y, int seed)
    {
        unchecked
        {
            uint h = (uint)seed * 2654435761u;
            h ^= (uint)x * 2246822519u;
            h = (h << 13) | (h >> 19);
            h ^= (uint)y * 3266489917u;
            h *= 668265263u;
            h ^= h >> 15;
            h *= 2246822519u;
            h ^= h >> 13;
            return h;
        }
    }

    public static uint U32(int a, int b, int c, int seed) => U32(a, b, unchecked((int)U32(c, 0x5bf03635, seed)));

    /// <summary>Uniform float in [0, 1).</summary>
    public static float Float01(int x, int y, int seed) => (U32(x, y, seed) >> 8) * (1f / 16777216f);

    /// <summary>Uniform float in [-1, 1).</summary>
    public static float Signed(int x, int y, int seed) => Float01(x, y, seed) * 2f - 1f;

    /// <summary>Mixes an existing hash forward one step — for deriving several values at one site.</summary>
    public static uint Next(uint h)
    {
        unchecked
        {
            h ^= h << 13;
            h ^= h >> 17;
            h ^= h << 5;
            return h;
        }
    }
}
