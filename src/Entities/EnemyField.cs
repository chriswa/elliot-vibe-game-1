using Game1.Core;
using Game1.Defs;
using Microsoft.Xna.Framework;

namespace Game1.Entities;

/// <summary>
/// Decides where enemies are, and of what kind, in an endless world, without storing one.
///
/// The world is cut into square lattice cells of <see cref="GameConfig.EnemyLatticeTiles"/>
/// tiles. Whether a cell holds an enemy, which kind, where inside the cell, and whether it
/// drops a heart are all hashed from the cell coordinate and the seed — so the answer is the
/// same however you arrive, and the same seed and difficulty always give the same fight.
///
/// Only two pieces of state exist: the enemies currently alive near the player, and the set of
/// cells whose enemy has been killed. That second set is the only thing that grows, and it
/// grows one entry per kill.
/// </summary>
public sealed class EnemyField
{
    private const float CellSize = GameConfig.EnemyLatticeTiles * GameConfig.TileSize;

    private readonly int _seed;
    private readonly Vector2 _safeCentre;
    private readonly DifficultyRules _rules;
    private readonly TownField _towns;
    private readonly float _density;
    private readonly float _townDensity;

    /// <summary>Difficulty-scaled stats, resolved once per kind rather than per enemy.</summary>
    private readonly EnemyStats[] _scaled;

    private readonly Dictionary<(int X, int Y), Enemy> _live = new();
    private readonly HashSet<(int X, int Y)> _killed = new();
    private readonly List<Enemy> _snapshot = new();
    private readonly List<(int X, int Y)> _scratch = new();

    /// <summary>Synthetic cell keys for placed enemies, far outside anything the lattice scan
    /// reaches, so a boss can never collide with a generated cell.</summary>
    private int _placed;

    /// <param name="safeCentre">Where the player starts. No enemy spawns within
    /// <see cref="GameConfig.EnemySafeTiles"/> of it.</param>
    public EnemyField(int seed, Vector2 safeCentre, DifficultyRules rules, TownField towns)
    {
        _seed = seed;
        _safeCentre = safeCentre;
        _rules = rules;
        _towns = towns;
        _density = Math.Clamp(GameConfig.EnemyDensity * rules.Density, 0f, 0.95f);
        _townDensity = Math.Clamp(GameConfig.TownEnemyDensity * rules.Density, 0f, 0.95f);
        _scaled = Enemies.All.Select(e => Difficulties.Scale(e, rules)).ToArray();
    }

    public IReadOnlyList<Enemy> Live => _snapshot;
    public DifficultyRules Rules => _rules;
    public int Defeated { get; private set; }
    public int RememberedKills => _killed.Count;

    public void Update(float dt, Vector2 playerPosition, BoulderField boulders)
    {
        Activate(playerPosition);
        Forget(playerPosition);

        // One snapshot per frame: enemies read each other while moving (separation), and a list
        // that mutates underneath that would be both wrong and a crash risk.
        _snapshot.Clear();
        _snapshot.AddRange(_live.Values);

        foreach (var enemy in _snapshot) enemy.Update(dt, playerPosition, _snapshot, boulders);
    }

    /// <summary>Removes a dead enemy and remembers that its cell is spent, so it never returns.
    /// Returns true if it should leave a heart behind.</summary>
    public bool Remove(Enemy enemy)
    {
        if (!_live.Remove(enemy.Cell)) return false;

        _killed.Add(enemy.Cell);
        Defeated++;
        _snapshot.Remove(enemy);

        return Hash.Float01(enemy.Cell.X, enemy.Cell.Y, _seed ^ 0x68E31DA4)
            < GameConfig.HeartDropChance;
    }

    /// <summary>Places an enemy at a chosen spot, outside the lattice. Returns it so the caller
    /// can keep hold of the one it just made.</summary>
    public Enemy Place(EnemyKind kind, Vector2 position)
    {
        var cell = (int.MinValue + ++_placed, int.MinValue);
        var enemy = new Enemy(_scaled[(int)kind], position, cell) { Persistent = true };
        _live[cell] = enemy;
        _snapshot.Add(enemy);
        return enemy;
    }

    /// <summary>
    /// Whether the lattice cell holds an enemy at all. Pure function of the cell, the seed and
    /// the difficulty — no chunk, no order, no state.
    ///
    /// Inside a town's peace radius this switches to a separate, calmer density and skips the
    /// player-spawn safe check entirely — a town is already safe by construction.
    /// </summary>
    public bool HasEnemy((int X, int Y) cell)
    {
        var home = Home(cell);
        bool peaceful = _towns.IsPeaceful(home);
        float density = peaceful ? _townDensity : _density;
        if (Hash.Float01(cell.X, cell.Y, _seed) >= density) return false;
        if (peaceful) return true;

        float safe = GameConfig.EnemySafeTiles * GameConfig.TileSize;
        return (home - _safeCentre).LengthSquared() > safe * safe;
    }

    /// <summary>
    /// Which kind lives in that cell. A separate hash from the one deciding existence, so
    /// raising the density does not reshuffle the kinds of the enemies already there.
    ///
    /// Forced to the house eater inside a town's peace radius — the only kind found there,
    /// regardless of what the weighted table would otherwise say.
    /// </summary>
    public EnemyKind KindAt((int X, int Y) cell)
        => _towns.IsPeaceful(Home(cell))
            ? EnemyKind.HouseEater
            : Enemies.Pick(Hash.Float01(cell.X, cell.Y, _seed ^ 0x2545F491));

    /// <summary>Where in the world that cell's enemy starts. Two more hashes, so enemies sit
    /// anywhere in their cell rather than on a visible grid.</summary>
    public Vector2 Home((int X, int Y) cell)
    {
        float ox = Hash.Float01(cell.X, cell.Y, _seed ^ 0x51ED2717);
        float oy = Hash.Float01(cell.X, cell.Y, _seed ^ 0x2F6A88B3);
        return new Vector2((cell.X + ox) * CellSize, (cell.Y + oy) * CellSize);
    }

    private void Activate(Vector2 playerPosition)
    {
        int reach = (int)MathF.Ceiling(GameConfig.EnemyActivateRadius / CellSize) + 1;
        int cx = (int)MathF.Floor(playerPosition.X / CellSize);
        int cy = (int)MathF.Floor(playerPosition.Y / CellSize);
        float radius2 = GameConfig.EnemyActivateRadius * GameConfig.EnemyActivateRadius;

        for (int y = cy - reach; y <= cy + reach; y++)
            for (int x = cx - reach; x <= cx + reach; x++)
            {
                var cell = (x, y);
                if (_live.ContainsKey(cell) || _killed.Contains(cell) || !HasEnemy(cell)) continue;

                var home = Home(cell);
                if ((home - playerPosition).LengthSquared() > radius2) continue;

                _live[cell] = new Enemy(_scaled[(int)KindAt(cell)], home, cell);
            }
    }

    /// <summary>
    /// Drops enemies that have been left far behind. They come back at full health from their
    /// home if you return — this is a spawn field, not a persistent world. The kill is what
    /// persists.
    /// </summary>
    private void Forget(Vector2 playerPosition)
    {
        float radius2 = GameConfig.EnemyForgetRadius * GameConfig.EnemyForgetRadius;

        _scratch.Clear();
        foreach (var (cell, enemy) in _live)
            if (!enemy.Persistent
                && (enemy.Position - playerPosition).LengthSquared() > radius2) _scratch.Add(cell);

        foreach (var cell in _scratch) _live.Remove(cell);
    }
}
