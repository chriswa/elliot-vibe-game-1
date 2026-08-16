namespace Game1.Defs;

public enum Difficulty { Easy, Casual, Normal, Tough, Hard, Nightmare }

/// <param name="Density">Multiplies how many enemies exist.</param>
/// <param name="General">Multiplies a kind's non-signature stats — a mild, across-the-board lift.</param>
/// <param name="Signature">Multiplies the one stat that kind is built around. Larger than
/// General on purpose: harder does not mean "everything bigger", it means each kind becomes
/// more itself, so the snake gets fast rather than merely tougher.</param>
public sealed record DifficultyRules(
    Difficulty Level, string Name, float Density, float General, float Signature);

public static class Difficulties
{
    /// <summary>Indexed by <see cref="Difficulty"/>, so order must match the enum.</summary>
    public static readonly DifficultyRules[] All =
    [
        new(Difficulty.Easy,      "EASY",      Density: 0.55f, General: 0.90f, Signature: 0.85f),
        new(Difficulty.Casual,    "CASUAL",    Density: 0.75f, General: 0.95f, Signature: 0.92f),
        new(Difficulty.Normal,    "NORMAL",    Density: 1.00f, General: 1.00f, Signature: 1.00f),
        new(Difficulty.Tough,     "TOUGH",     Density: 1.28f, General: 1.07f, Signature: 1.20f),
        new(Difficulty.Hard,      "HARD",      Density: 1.60f, General: 1.15f, Signature: 1.45f),

        // Nothing between Hard and Nightmare on purpose — Nightmare is meant to be a step off
        // a cliff, not the next rung.
        new(Difficulty.Nightmare, "NIGHTMARE", Density: 1.85f, General: 1.20f, Signature: 1.60f),
    ];

    public static DifficultyRules Of(Difficulty level) => All[(int)level];

    /// <summary>Applies a difficulty to a kind's base stats. Damage only ever scales for kinds
    /// whose whole point is damage — a general damage lift wipes the health bar everywhere and
    /// makes every difficulty above Normal feel identical.</summary>
    public static EnemyStats Scale(EnemyStats b, DifficultyRules d)
    {
        float sig = d.Signature, gen = d.General;

        return b with
        {
            Health = Math.Max(1, (int)MathF.Round(b.Health * (b.Signature == Trait.Health ? sig : gen))),
            Speed = b.Speed * (b.Signature == Trait.Speed ? sig : gen),
            Damage = b.Signature == Trait.Damage ? Math.Max(1, (int)MathF.Round(b.Damage * sig)) : b.Damage,
            FireInterval = b.Signature == Trait.Fire ? b.FireInterval / sig : b.FireInterval,
            ShotSpeed = b.Signature == Trait.Fire ? b.ShotSpeed * MathF.Sqrt(sig) : b.ShotSpeed,
        };
    }
}
