namespace Game1.Defs;

/// <summary>What makes a kind dangerous. Difficulty leans hardest on this stat, so a snake
/// gets faster on hard while a tree just gets tougher.</summary>
public enum Trait { None, Speed, Health, Damage, Fire }

public enum EnemyKind { BlueSlime, Snake, Tree, Skull, GreenSlime, HouseEater, SnakeBoss, TreeBoss, SkullBoss }

/// <param name="SpawnWeight">Relative share of spawns. Not a probability — normalised.</param>
/// <param name="FireInterval">Seconds between shots; 0 means it does not shoot.</param>
/// <param name="Standoff">Distance it tries to keep. 0 means it closes all the way in.</param>
/// <param name="DrawScale">Sprite magnification. Everything is authored at 16px, so a boss is
/// the same art drawn larger — and its hit radius is set to match.</param>
/// <param name="ArrowDrop">Arrows recovered for killing one. Tougher kinds pay better, so the
/// bow is refilled by fighting rather than by avoiding fights.</param>
public sealed record EnemyStats(
    EnemyKind Kind,
    Sprite Sprite,
    string Name,
    int Health,
    float Speed,
    int Damage,
    float Radius,
    float SpawnWeight,
    Trait Signature,
    float FireInterval = 0f,
    float FireRange = 0f,
    float ShotSpeed = 0f,
    float Standoff = 0f,
    int ArrowDrop = 1,
    float DrawScale = 1f);

/// <summary>Defeat <paramref name="Required"/> of <paramref name="Trigger"/> and its boss turns
/// up. One rule per boss; the count resets on each summon, so they keep coming.</summary>
public sealed record BossRule(EnemyKind Trigger, EnemyKind Boss, int Required);

public static class Bosses
{
    public static readonly BossRule[] All =
    [
        new(EnemyKind.Snake, EnemyKind.SnakeBoss, Required: 10),
        // Treants are rarer and take six hits each, so fewer are asked for.
        new(EnemyKind.Tree, EnemyKind.TreeBoss, Required: 6),
        new(EnemyKind.Skull, EnemyKind.SkullBoss, Required: 8),
    ];

    public static BossRule? For(EnemyKind trigger)
        => All.FirstOrDefault(r => r.Trigger == trigger);
}

public static class Enemies
{
    /// <summary>Indexed by <see cref="EnemyKind"/>, so order must match the enum.</summary>
    public static readonly EnemyStats[] All =
    [
        new(EnemyKind.BlueSlime, Sprite.BlueSlime, "slime",
            Health: 1, Speed: 34f, Damage: 1, Radius: 6f, SpawnWeight: 3.0f, Trait.None, ArrowDrop: 1),

        new(EnemyKind.Snake, Sprite.Snake, "snake",
            Health: 1, Speed: 78f, Damage: 1, Radius: 5.5f, SpawnWeight: 1.6f, Trait.Speed, ArrowDrop: 2),

        new(EnemyKind.Tree, Sprite.Tree, "treant",
            Health: 6, Speed: 22f, Damage: 1, Radius: 8f, SpawnWeight: 1.2f, Trait.Health, ArrowDrop: 4),

        new(EnemyKind.Skull, Sprite.Skull, "skull",
            Health: 2, Speed: 40f, Damage: 2, Radius: 6f, SpawnWeight: 1.0f, Trait.Damage, ArrowDrop: 3),

        new(EnemyKind.GreenSlime, Sprite.GreenSlime, "spitter",
            Health: 2, Speed: 26f, Damage: 1, Radius: 6f, SpawnWeight: 1.4f, Trait.Fire, ArrowDrop: 3,
            FireInterval: 1.9f, FireRange: 210f, ShotSpeed: 130f),

        // As easy as a blue slime, on purpose. Only ever found inside a town's peace radius —
        // EnemyField.KindAt forces this kind there instead of rolling the normal table, so
        // SpawnWeight 0 keeps it out of the wild. Defeating one always drops a mushroom instead
        // of arrows; see PlayingScreen.Defeat.
        //
        // Sprite.Person, deliberately — it uses the exact same art as a town's real villagers,
        // so there is nothing to see that tells the two apart. A guard that catches one wandering
        // the ring kills it like anything else; see TownField.TouchesGuardRing.
        new(EnemyKind.HouseEater, Sprite.Person, "house eater",
            Health: 1, Speed: 34f, Damage: 1, Radius: 6f, SpawnWeight: 0f, Trait.None, ArrowDrop: 0),

        // SpawnWeight 0 keeps it out of the lattice entirely — a boss is placed deliberately by
        // PlayingScreen when you have earned it, never rolled by the world.
        new(EnemyKind.SnakeBoss, Sprite.SnakeBoss, "SNAKE BOSS",
            Health: 34, Speed: 88f, Damage: 2, Radius: 15f, SpawnWeight: 0f, Trait.Speed,
            ArrowDrop: 20, DrawScale: 2.5f),

        new(EnemyKind.TreeBoss, Sprite.TreeBoss, "ELDER TREANT",
            Health: 60, Speed: 20f, Damage: 2, Radius: 19f, SpawnWeight: 0f, Trait.Health,
            ArrowDrop: 26, DrawScale: 3f),

        // The only boss that shoots. Its kind is built around damage, so difficulty leans on
        // that rather than on its fire rate.
        new(EnemyKind.SkullBoss, Sprite.SkullBoss, "BONE KING",
            Health: 40, Speed: 48f, Damage: 3, Radius: 15f, SpawnWeight: 0f, Trait.Damage,
            ArrowDrop: 24, DrawScale: 2.5f,
            FireInterval: 1.3f, FireRange: 260f, ShotSpeed: 170f),
    ];

    public static EnemyStats Of(EnemyKind kind) => All[(int)kind];

    /// <summary>True for anything placed deliberately rather than rolled by the world.</summary>
    public static bool IsBoss(EnemyKind kind) => Of(kind).SpawnWeight <= 0f;

    public static readonly float TotalWeight = All.Sum(e => e.SpawnWeight);

    /// <summary>Picks a kind from a 0..1 roll, by spawn weight.</summary>
    public static EnemyKind Pick(float roll)
    {
        float target = Math.Clamp(roll, 0f, 0.9999f) * TotalWeight;
        foreach (var e in All)
        {
            target -= e.SpawnWeight;
            if (target < 0f) return e.Kind;
        }
        return EnemyKind.BlueSlime;
    }
}
