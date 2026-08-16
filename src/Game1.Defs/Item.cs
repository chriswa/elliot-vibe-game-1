namespace Game1.Defs;

public enum ItemKind { EmberCap, DewCap, RoastEmber, BraisedDew, MushroomPie, Meat, Beef, RoastedBeef }

/// <param name="HealQuarters">Quarter-hearts restored when eaten. Every RAW mushroom gives one,
/// whichever kind it is — cooking is what makes the kinds differ.</param>
/// <param name="BonusMaxQuarters">Quarter-hearts added to the MAXIMUM, permanently — until a
/// hit burns it back down. No timer.</param>
/// <param name="CooksInto">What a cook pot turns it into. Null means a pot cannot touch it.</param>
/// <param name="RoastsInto">What a campfire turns it into. A separate pipeline from
/// <paramref name="CooksInto"/> — beef becomes safe over a fire, not in a pot.</param>
/// <param name="Lethal">Eating this does not heal — it kills, unconditionally. Beef is the
/// only one; see PlayingScreen.Eat.</param>
public sealed record ItemStats(
    ItemKind Kind,
    Sprite Sprite,
    string Name,
    int HealQuarters = 0,
    int BonusMaxQuarters = 0,
    ItemKind? CooksInto = null,
    ItemKind? RoastsInto = null,
    bool Lethal = false);

public static class Items
{
    /// <summary>A heal large enough to fill the bar outright however high a bonus maximum has
    /// pushed it, so "fully heals" never has to track the ceiling by hand — TryHeal already
    /// clamps to whatever the maximum is.</summary>
    public const int FullHeal = 999;

    /// <summary>Indexed by <see cref="ItemKind"/>, so order must match the enum.</summary>
    public static readonly ItemStats[] All =
    [
        // Raw. Both give the same quarter heart — picking mushrooms is never a wasted trip, but
        // eating them straight away is always the worse of the two options.
        new(ItemKind.EmberCap, Sprite.EmberCap, "ember cap",
            HealQuarters: 1, CooksInto: ItemKind.RoastEmber),

        new(ItemKind.DewCap, Sprite.DewCap, "dew cap",
            HealQuarters: 1, CooksInto: ItemKind.BraisedDew),

        // Cooked. This is where the two kinds part company: one is healing, the other is a
        // permanently bigger bar — until a hit burns the extra back down.
        new(ItemKind.RoastEmber, Sprite.RoastEmber, "roast ember",
            HealQuarters: 4),

        new(ItemKind.BraisedDew, Sprite.BraisedDew, "braised dew",
            BonusMaxQuarters: 1),

        // A rare, better result out of the same pot — see PlayingScreen.UpdateForaging. Never
        // grows on its own and is never chosen as a CooksInto target; it replaces one.
        new(ItemKind.MushroomPie, Sprite.MushroomPie, "mushroom pie",
            HealQuarters: FullHeal, BonusMaxQuarters: 12),

        // What an enemy leaves when a guard gets it, rather than the mushroom a player kill
        // leaves. Safe raw, and cooks at a pot — into something that is not.
        new(ItemKind.Meat, Sprite.Meat, "meat",
            HealQuarters: 1, CooksInto: ItemKind.Beef),

        // A pot only half-does the job. Eating this is not a bad heal, it is a death — see
        // Eat. The only way through it is a campfire, not a pot; see RoastsInto.
        new(ItemKind.Beef, Sprite.Beef, "beef",
            Lethal: true, RoastsInto: ItemKind.RoastedBeef),

        new(ItemKind.RoastedBeef, Sprite.RoastedBeef, "roasted beef",
            HealQuarters: FullHeal),
    ];

    public static ItemStats Of(ItemKind kind) => All[(int)kind];

    public static bool IsRaw(ItemKind kind) => Of(kind).CooksInto is not null;
    public static bool IsRoastable(ItemKind kind) => Of(kind).RoastsInto is not null;
}
