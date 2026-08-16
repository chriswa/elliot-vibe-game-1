using Game1.Core;
using Game1.Defs;
using Microsoft.Xna.Framework;

namespace Game1.Entities;

/// <summary>
/// Rocks you cannot walk through, placed on the same kind of hashed lattice as the enemies —
/// so the map is endless, reproducible from the seed, and stored nowhere.
///
/// Unlike enemies these are never "live": there is nothing to simulate, so the field is
/// queried on demand rather than populated. <see cref="Resolve"/> is the whole interface, and
/// everything that moves goes through it — player, enemies and shots alike. One notion of
/// where a rock is.
/// </summary>
public sealed class BoulderField(int seed, Vector2 safeCentre, TownField towns)
{
    private const float CellSize = GameConfig.BoulderLatticeTiles * GameConfig.TileSize;

    private readonly int _seed = seed ^ 0x1B873593;

    public bool Has((int X, int Y) cell)
    {
        if (Hash.Float01(cell.X, cell.Y, _seed) >= GameConfig.BoulderDensity) return false;

        var centre = Centre(cell);
        if (towns.IsPeaceful(centre)) return false;   // never blocks a street or a door

        float safe = GameConfig.BoulderSafeTiles * GameConfig.TileSize;
        return (centre - safeCentre).LengthSquared() > safe * safe;
    }

    public Vector2 Centre((int X, int Y) cell)
    {
        float ox = Hash.Float01(cell.X, cell.Y, _seed ^ 0x7E3A91C5);
        float oy = Hash.Float01(cell.X, cell.Y, _seed ^ 0x3C6EF372);
        return new Vector2((cell.X + ox) * CellSize, (cell.Y + oy) * CellSize);
    }

    /// <summary>
    /// Pushes a circle out of any boulder it overlaps, and reports whether it had to.
    ///
    /// Push-out rather than a blocked move, because it slides: walking into a rock at an angle
    /// carries you around it instead of stopping you dead against it. Only the 3x3 cells around
    /// the point are tested — a boulder further away cannot reach.
    /// </summary>
    public bool Resolve(ref Vector2 position, float radius)
    {
        int cx = (int)MathF.Floor(position.X / CellSize);
        int cy = (int)MathF.Floor(position.Y / CellSize);
        bool hit = false;

        for (int y = cy - 1; y <= cy + 1; y++)
            for (int x = cx - 1; x <= cx + 1; x++)
            {
                var cell = (x, y);
                if (!Has(cell)) continue;

                var centre = Centre(cell);
                float minimum = radius + GameConfig.BoulderRadius;
                var away = position - centre;
                float distance = away.Length();
                if (distance >= minimum) continue;

                // Exactly on the centre: shove in a fixed direction so the result is stable
                // rather than NaN.
                position = distance > 0.001f
                    ? centre + away / distance * minimum
                    : centre + new Vector2(0f, minimum);
                hit = true;
            }

        return hit;
    }

    /// <summary>Boulder centres overlapping a view, for drawing. Yielded rather than collected
    /// so the caller can sort them in with everything else that stands up.</summary>
    public IEnumerable<Vector2> Visible(RectangleF view)
    {
        int x0 = (int)MathF.Floor(view.Left / CellSize) - 1;
        int y0 = (int)MathF.Floor(view.Top / CellSize) - 1;
        int x1 = (int)MathF.Ceiling(view.Right / CellSize) + 1;
        int y1 = (int)MathF.Ceiling(view.Bottom / CellSize) + 1;

        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
                if (Has((x, y))) yield return Centre((x, y));
    }
}
