using Game1.Core;
using Game1.Defs;
using Microsoft.Xna.Framework;

namespace Game1.Entities;

/// <summary>
/// Mushrooms growing on a hashed lattice, exactly like the boulders and enemies: endless,
/// reproducible from the seed, and stored nowhere. The only state is the set of ones already
/// picked, which grows one entry per mushroom taken.
///
/// They are deliberately not dropped by enemies. Foraging is meant to be a reason to walk
/// somewhere, which is the opposite of what a drop rewards.
/// </summary>
public sealed class MushroomField(int seed, Vector2 safeCentre, TownField towns)
{
    private const float CellSize = GameConfig.MushroomLatticeTiles * GameConfig.TileSize;

    private readonly int _seed = seed ^ 0x27D4EB2F;
    private readonly HashSet<(int X, int Y)> _picked = new();

    public int Picked => _picked.Count;

    /// <summary>Nothing grows in a town's streets — foraging is a reason to walk the wild, and a
    /// mushroom underfoot in the middle of a house ring would only be confusing.</summary>
    public bool Has((int X, int Y) cell)
        => !_picked.Contains(cell)
        && Hash.Float01(cell.X, cell.Y, _seed) < GameConfig.MushroomDensity
        && !towns.IsPeaceful(Position(cell));

    /// <summary>Which kind grows there. A separate hash from the one deciding existence, so
    /// changing the density does not reshuffle which kind is where.</summary>
    public ItemKind KindAt((int X, int Y) cell)
        => Hash.Float01(cell.X, cell.Y, _seed ^ 0x165667B1) < 0.5f
            ? ItemKind.EmberCap
            : ItemKind.DewCap;

    public Vector2 Position((int X, int Y) cell)
    {
        float ox = Hash.Float01(cell.X, cell.Y, _seed ^ unchecked((int)0x9E3779B1));
        float oy = Hash.Float01(cell.X, cell.Y, _seed ^ unchecked((int)0x85EBCA77));
        return new Vector2((cell.X + ox) * CellSize, (cell.Y + oy) * CellSize);
    }

    /// <summary>Picks up anything within reach and returns what was gathered, or null. Only one
    /// per call, so walking through a patch collects them one at a time rather than in a lump.</summary>
    public ItemKind? TryPick(Vector2 from)
    {
        int cx = (int)MathF.Floor(from.X / CellSize);
        int cy = (int)MathF.Floor(from.Y / CellSize);
        float reach2 = GameConfig.MushroomPickupRadius * GameConfig.MushroomPickupRadius;

        for (int y = cy - 1; y <= cy + 1; y++)
            for (int x = cx - 1; x <= cx + 1; x++)
            {
                var cell = (x, y);
                if (!Has(cell) || (Position(cell) - from).LengthSquared() > reach2) continue;

                _picked.Add(cell);
                return KindAt(cell);
            }

        return null;
    }

    /// <summary>Mushrooms overlapping a view, for drawing.</summary>
    public IEnumerable<(Vector2 At, ItemKind Kind)> Visible(RectangleF view)
    {
        int x0 = (int)MathF.Floor(view.Left / CellSize) - 1;
        int y0 = (int)MathF.Floor(view.Top / CellSize) - 1;
        int x1 = (int)MathF.Ceiling(view.Right / CellSize) + 1;
        int y1 = (int)MathF.Ceiling(view.Bottom / CellSize) + 1;

        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
                if (Has((x, y))) yield return (Position((x, y)), KindAt((x, y)));
    }
}
