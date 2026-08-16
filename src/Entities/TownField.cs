using Game1.Core;
using Game1.Defs;
using Microsoft.Xna.Framework;

namespace Game1.Entities;

/// <summary>
/// Towns: peaceful pockets in the wild, placed on their own hashed lattice — like everything
/// else procedural here, endless and reproducible from the seed. Each town is a cook pot and a
/// fixed ring of houses around a centre point, all pure functions of the town's lattice cell.
///
/// Ordinary enemies never spawn within <see cref="GameConfig.TownPeaceRadius"/> of a town
/// centre; the only thing that lives there is the house eater, drawn from the same enemy
/// lattice as everything else but forced to that one kind while inside a peace radius — see
/// <c>EnemyField.KindAt</c>.
///
/// The only state is which houses are broken and, for each, the eater that broke it — killing
/// that specific eater is what repairs the house — plus a timer for the reinforcements a broken
/// house keeps calling in. Everything else about a town is computed on demand, never stored.
/// </summary>
public sealed class TownField
{
    private const float CellSize = GameConfig.TownLatticeTiles * GameConfig.TileSize;

    private readonly int _seed;

    private sealed class BrokenHouse(Enemy guardian)
    {
        public readonly Enemy Guardian = guardian;
        public float SpawnCooldown = GameConfig.BrokenHouseSpawnInterval;
    }

    private readonly Dictionary<(int TX, int TY, int House), BrokenHouse> _broken = new();

    /// <summary>Villagers already talked to — one gift each, ever. Keyed the same as houses,
    /// since there is exactly one villager per house.</summary>
    private readonly HashSet<(int TX, int TY, int House)> _gifted = new();

    /// <summary>Spawn to the nearest town, computed once — there is exactly one, and it never
    /// moves, so there is nothing to gain by recomputing it every frame.</summary>
    private readonly (Vector2 A, Vector2 B)? _spawnRoad;

    /// <summary>The town nearest to spawn — the one you find first. It never gets a campfire;
    /// see <see cref="HasCampfire"/>. A player's first beef should be a mistake they get to
    /// survive learning about, not a death before they know the rule exists.</summary>
    private readonly (int X, int Y)? _firstTownCell;

    /// <param name="spawn">Where the player starts. A road is laid from here to the nearest
    /// town, so a run never opens with no way to find one.</param>
    public TownField(int seed, Vector2 spawn)
    {
        _seed = seed ^ 0x6A09E667;

        if (NearestTownCell(spawn, GameConfig.RoadSearchCells * 3) is { } nearest)
        {
            _firstTownCell = nearest;
            _spawnRoad = (spawn, Centre(nearest));
        }
    }

    public int BrokenCount => _broken.Count;

    public bool Has((int X, int Y) cell)
        => Hash.Float01(cell.X, cell.Y, _seed) < GameConfig.TownDensity;

    public Vector2 Centre((int X, int Y) cell)
    {
        float ox = Hash.Float01(cell.X, cell.Y, _seed ^ unchecked((int)0x9E3779B1));
        float oy = Hash.Float01(cell.X, cell.Y, _seed ^ unchecked((int)0x85EBCA77));
        return new Vector2((cell.X + ox) * CellSize, (cell.Y + oy) * CellSize);
    }

    /// <summary>Position of one house, spread evenly around the centre with a little hashed
    /// jitter so the ring does not read as mechanical.</summary>
    public Vector2 House((int X, int Y) cell, int index)
    {
        float baseAngle = index / (float)GameConfig.HousesPerTown * (2f * MathF.PI);
        float jitter = Hash.Signed(cell.X * 31 + index, cell.Y * 17 + index, _seed ^ unchecked((int)0xC2B2AE35)) * 0.35f;
        float radiusJitter = 1f + Hash.Signed(cell.X, cell.Y * 7 + index, _seed ^ unchecked((int)0x27D4EB2F)) * 0.25f;

        var direction = new Vector2(MathF.Cos(baseAngle + jitter), MathF.Sin(baseAngle + jitter));
        return Centre(cell) + direction * (GameConfig.TownHouseRingRadius * radiusJitter);
    }

    public bool IsBroken((int TX, int TY, int House) key) => _broken.ContainsKey(key);

    /// <summary>The nearest house within reach, if any — broken or not. Read-only: unlike
    /// <see cref="TryBreakHouseAt"/>, walking up to one changes nothing about the town, only
    /// where the player is.</summary>
    public (int TX, int TY, int House, Vector2 At)? NearestHouse(Vector2 point, float radius)
    {
        int cx = (int)MathF.Floor(point.X / CellSize);
        int cy = (int)MathF.Floor(point.Y / CellSize);
        float radius2 = radius * radius;

        for (int y = cy - 1; y <= cy + 1; y++)
            for (int x = cx - 1; x <= cx + 1; x++)
            {
                var cell = (x, y);
                if (!Has(cell)) continue;

                for (int i = 0; i < GameConfig.HousesPerTown; i++)
                {
                    var at = House(cell, i);
                    if ((at - point).LengthSquared() <= radius2) return (x, y, i, at);
                }
            }

        return null;
    }

    /// <summary>
    /// Where a house's resident is right now. One villager per house, sharing its key.
    ///
    /// They wander a small loop around their front door rather than standing still — a static
    /// villager next to a house eater that visibly chases the player would be a tell that gives
    /// the disguise away for free, which defeats the entire point of the two sharing a sprite.
    ///
    /// The loop is a pure function of the house's identity and <paramref name="worldTime"/>, not
    /// stored state, so it looks the same however and whenever you arrive — the same principle
    /// as everything else procedural here, just walked forward by the clock instead of position.
    /// </summary>
    public Vector2 Villager((int X, int Y) cell, int index, double worldTime)
    {
        var home = House(cell, index) + new Vector2(0f, GameConfig.VillagerOffset);

        float phase = Hash.Float01(cell.X * 131 + index, cell.Y, _seed ^ unchecked((int)0x1B873593))
            * (2f * MathF.PI);
        float t = (float)worldTime * GameConfig.VillagerWanderSpeed + phase;

        // Two out-of-phase axes rather than one circle, so the path reads as an idle wander
        // rather than a perfect orbit.
        var offset = new Vector2(MathF.Cos(t), MathF.Sin(t * 1.7f)) * GameConfig.VillagerWanderRadius;
        return home + offset;
    }

    /// <summary>Position of one guard in the ring, evenly spaced with no jitter — unlike the
    /// houses, the ring has to be perfectly regular or it stops being gap-free.</summary>
    public Vector2 Guard((int X, int Y) cell, int index)
    {
        float angle = index / (float)GameConfig.GuardsPerTown * (2f * MathF.PI);
        return Centre(cell) + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * GameConfig.TownGuardRingRadius;
    }

    // ---- roads -----------------------------------------------------------------------------

    /// <summary>The closest town to an arbitrary point, searching outward up to
    /// <paramref name="cellRadius"/> lattice cells. Null if nothing was found that close.</summary>
    private (int X, int Y)? NearestTownCell(Vector2 from, int cellRadius)
    {
        int cx = (int)MathF.Floor(from.X / CellSize);
        int cy = (int)MathF.Floor(from.Y / CellSize);

        (int X, int Y)? best = null;
        float bestDist2 = float.MaxValue;

        for (int y = cy - cellRadius; y <= cy + cellRadius; y++)
            for (int x = cx - cellRadius; x <= cx + cellRadius; x++)
            {
                var cell = (x, y);
                if (!Has(cell)) continue;

                float d2 = (Centre(cell) - from).LengthSquared();
                if (d2 < bestDist2) { bestDist2 = d2; best = cell; }
            }

        return best;
    }

    /// <summary>The nearest OTHER town to a given town cell, within
    /// <see cref="GameConfig.RoadSearchCells"/>. What a town's one outgoing road connects to.</summary>
    private (int X, int Y)? NearestNeighborCell((int X, int Y) cell)
    {
        var centre = Centre(cell);
        (int X, int Y)? best = null;
        float bestDist2 = float.MaxValue;

        for (int y = cell.Y - GameConfig.RoadSearchCells; y <= cell.Y + GameConfig.RoadSearchCells; y++)
            for (int x = cell.X - GameConfig.RoadSearchCells; x <= cell.X + GameConfig.RoadSearchCells; x++)
            {
                var other = (x, y);
                if (other == cell || !Has(other)) continue;

                float d2 = (Centre(other) - centre).LengthSquared();
                if (d2 < bestDist2) { bestDist2 = d2; best = other; }
            }

        return best;
    }

    /// <summary>
    /// Every road worth drawing near a point: the one from spawn, plus each nearby town's link
    /// to its nearest neighbour. Mutual pairs are yielded from both ends rather than deduplicated
    /// — a redundant draw call is cheaper than the bookkeeping to avoid one.
    ///
    /// <see cref="GameConfig.RoadSearchCells"/> bounds both how far a town looks for its
    /// neighbour AND how far out towns are considered here, and the two have to agree: a road's
    /// midpoint can be up to that far from its nearer endpoint, so scanning any less around
    /// <paramref name="near"/> could miss a road that passes right through it.
    /// </summary>
    public IEnumerable<(Vector2 A, Vector2 B)> Roads(Vector2 near)
    {
        if (_spawnRoad is { } spawnRoad) yield return spawnRoad;

        int cx = (int)MathF.Floor(near.X / CellSize);
        int cy = (int)MathF.Floor(near.Y / CellSize);

        for (int y = cy - GameConfig.RoadSearchCells; y <= cy + GameConfig.RoadSearchCells; y++)
            for (int x = cx - GameConfig.RoadSearchCells; x <= cx + GameConfig.RoadSearchCells; x++)
            {
                var cell = (x, y);
                if (!Has(cell)) continue;
                if (NearestNeighborCell(cell) is not { } neighbor) continue;

                yield return (Centre(cell), Centre(neighbor));
            }
    }

    // ---- zones -----------------------------------------------------------------------------

    /// <summary>True inside any town's peace radius — where ordinary enemies do not spawn and
    /// only the house eater is found.</summary>
    public bool IsPeaceful(Vector2 point) => AnyTownWithin(point, GameConfig.TownPeaceRadius);

    public bool IsNearCookPot(Vector2 point) => AnyTownWithin(point, GameConfig.CookPotUseRadius);

    private bool AnyTownWithin(Vector2 point, float radius)
    {
        int cx = (int)MathF.Floor(point.X / CellSize);
        int cy = (int)MathF.Floor(point.Y / CellSize);
        float radius2 = radius * radius;

        for (int y = cy - 1; y <= cy + 1; y++)
            for (int x = cx - 1; x <= cx + 1; x++)
            {
                var cell = (x, y);
                if (Has(cell) && (Centre(cell) - point).LengthSquared() <= radius2) return true;
            }

        return false;
    }

    // ---- campfires -------------------------------------------------------------------------

    /// <summary>
    /// Whether this town has a campfire — rolled once per town cell, except the very first town
    /// you find, which never does. That exception is deliberate, not a special case bolted on:
    /// a player who has not yet learned that beef can kill them should get to make that mistake
    /// somewhere they can also fix it, and the first town is guaranteed to be reachable early.
    /// </summary>
    public bool HasCampfire((int X, int Y) cell)
    {
        if (!Has(cell) || cell == _firstTownCell) return false;
        return Hash.Float01(cell.X, cell.Y, _seed ^ unchecked((int)0xC3A5C85C)) < GameConfig.CampfireChance;
    }

    /// <summary>Sits opposite the cook pot, so the two are never mistaken for one another even
    /// at a glance.</summary>
    public Vector2 Campfire((int X, int Y) cell) => Centre(cell) + new Vector2(-GameConfig.CampfireOffset, 0f);

    public bool IsNearCampfire(Vector2 point)
    {
        int cx = (int)MathF.Floor(point.X / CellSize);
        int cy = (int)MathF.Floor(point.Y / CellSize);
        float radius2 = GameConfig.CampfireUseRadius * GameConfig.CampfireUseRadius;

        for (int y = cy - 1; y <= cy + 1; y++)
            for (int x = cx - 1; x <= cx + 1; x++)
            {
                var cell = (x, y);
                if (HasCampfire(cell) && (Campfire(cell) - point).LengthSquared() <= radius2) return true;
            }

        return false;
    }

    // ---- guards ----------------------------------------------------------------------------

    /// <summary>
    /// True if a circle at <paramref name="point"/> overlaps the guard ring of any nearby town.
    ///
    /// Rather than testing all <see cref="GameConfig.GuardsPerTown"/> individual guards, this
    /// treats the ring as the solid band it is by construction: since consecutive guards'
    /// circles overlap (see <see cref="GameConfig.GuardsPerTown"/>), any point at the ring's
    /// radius touches SOME guard, so one distance-from-centre check answers for the whole ring.
    /// </summary>
    public bool TouchesGuardRing(Vector2 point, float radius)
    {
        int cx = (int)MathF.Floor(point.X / CellSize);
        int cy = (int)MathF.Floor(point.Y / CellSize);
        float inner = GameConfig.TownGuardRingRadius - GameConfig.GuardRadius - radius;
        float outer = GameConfig.TownGuardRingRadius + GameConfig.GuardRadius + radius;

        for (int y = cy - 1; y <= cy + 1; y++)
            for (int x = cx - 1; x <= cx + 1; x++)
            {
                var cell = (x, y);
                if (!Has(cell)) continue;

                float d = (point - Centre(cell)).Length();
                if (d >= inner && d <= outer) return true;
            }

        return false;
    }

    // ---- villagers -------------------------------------------------------------------------

    /// <summary>
    /// Talks to the nearest un-gifted villager in reach, if any — one gift each, ever. Returns
    /// what they hand over: always a raw mushroom, the kind hashed from their house so it is
    /// fixed the moment the town exists rather than rolled fresh each visit.
    /// </summary>
    public ItemKind? TryTalk(Vector2 from, double worldTime)
    {
        int cx = (int)MathF.Floor(from.X / CellSize);
        int cy = (int)MathF.Floor(from.Y / CellSize);
        float reach2 = GameConfig.TalkRadius * GameConfig.TalkRadius;

        for (int y = cy - 1; y <= cy + 1; y++)
            for (int x = cx - 1; x <= cx + 1; x++)
            {
                var cell = (x, y);
                if (!Has(cell)) continue;

                for (int i = 0; i < GameConfig.HousesPerTown; i++)
                {
                    var key = (x, y, i);
                    if (_gifted.Contains(key)) continue;
                    if ((Villager(cell, i, worldTime) - from).LengthSquared() > reach2) continue;

                    _gifted.Add(key);
                    return Hash.Float01(x * 131 + i, y, _seed ^ unchecked((int)0x2545F491)) < 0.5f
                        ? ItemKind.EmberCap : ItemKind.DewCap;
                }
            }

        return null;
    }

    // ---- houses --------------------------------------------------------------------------

    /// <summary>
    /// If <paramref name="eaterPosition"/> has reached an unbroken house, breaks it and marks
    /// <paramref name="eater"/> as its guardian — the one thing that, once defeated, repairs it.
    /// Returns the house's key on success, so the caller can tag the enemy with it.
    /// </summary>
    public (int TX, int TY, int House)? TryBreakHouseAt(Vector2 eaterPosition, float eaterRadius, Enemy eater)
    {
        int cx = (int)MathF.Floor(eaterPosition.X / CellSize);
        int cy = (int)MathF.Floor(eaterPosition.Y / CellSize);
        float minimum = eaterRadius + GameConfig.HouseRadius;
        float minimum2 = minimum * minimum;

        for (int y = cy - 1; y <= cy + 1; y++)
            for (int x = cx - 1; x <= cx + 1; x++)
            {
                var cell = (x, y);
                if (!Has(cell)) continue;

                for (int i = 0; i < GameConfig.HousesPerTown; i++)
                {
                    var key = (x, y, i);
                    if (_broken.ContainsKey(key)) continue;
                    if ((House(cell, i) - eaterPosition).LengthSquared() > minimum2) continue;

                    _broken[key] = new BrokenHouse(eater);
                    return key;
                }
            }

        return null;
    }

    /// <summary>Fixes a house and ends its reinforcements. Called when its guardian is defeated.</summary>
    public void Repair((int TX, int TY, int House) key) => _broken.Remove(key);

    /// <summary>Ticks every broken house's reinforcement timer, calling <paramref name="spawn"/>
    /// with a spot near the house whenever one comes due.</summary>
    public void Update(float dt, Action<Vector2> spawn)
    {
        foreach (var ((tx, ty, index), state) in _broken)
        {
            state.SpawnCooldown -= dt;
            if (state.SpawnCooldown > 0f) continue;

            state.SpawnCooldown = GameConfig.BrokenHouseSpawnInterval;
            spawn(House((tx, ty), index));
        }
    }

    // ---- drawing ---------------------------------------------------------------------------

    /// <summary>Everything a town is made of, overlapping a view, for drawing: the cook pot,
    /// houses (broken or not), their villagers, and the guard ring.</summary>
    public IEnumerable<(Vector2 At, Sprite Sprite)> Visible(RectangleF view, double worldTime)
    {
        int x0 = (int)MathF.Floor(view.Left / CellSize) - 1;
        int y0 = (int)MathF.Floor(view.Top / CellSize) - 1;
        int x1 = (int)MathF.Ceiling(view.Right / CellSize) + 1;
        int y1 = (int)MathF.Ceiling(view.Bottom / CellSize) + 1;

        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                var cell = (x, y);
                if (!Has(cell)) continue;

                yield return (Centre(cell), Sprite.CookPot);
                if (HasCampfire(cell)) yield return (Campfire(cell), Sprite.Campfire);

                for (int i = 0; i < GameConfig.HousesPerTown; i++)
                {
                    yield return (House(cell, i),
                        IsBroken((x, y, i)) ? Sprite.BrokenHouse : Sprite.House);
                    yield return (Villager(cell, i, worldTime), Sprite.Person);
                }

                for (int i = 0; i < GameConfig.GuardsPerTown; i++)
                    yield return (Guard(cell, i), Sprite.Guard);
            }
    }
}
