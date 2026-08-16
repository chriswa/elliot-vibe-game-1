namespace Game1.Defs;

/// <summary>
/// Every sprite in the game, in atlas order. Adding one here is all it takes: the sheet
/// grows to fit, <c>tools/ArtGen</c> is forced to say how to draw it, and the renderer can
/// address it immediately.
/// </summary>
public enum Sprite
{
    /// <summary>A solid white cell. Lets tinted primitives — outlines, bars, the debug grid —
    /// be drawn inside the world batch without breaking it by binding a 1x1 pixel texture.
    /// Keep this first; it is the one cell nothing else may reorder away.</summary>
    White = 0,

    Player,
    Tile,

    BlueSlime,
    Snake,
    Tree,
    Skull,
    GreenSlime,
    SnakeBoss,
    TreeBoss,
    SkullBoss,

    Boulder,
    CookPot,

    /// <summary>Only some towns have one, and never the town nearest to spawn. See
    /// Entities/TownField.cs.</summary>
    Campfire,

    House,
    BrokenHouse,

    /// <summary>A townsperson — and, deliberately, the exact same sprite the house eater kind
    /// uses. See Defs/EnemyKind.cs. Nothing in the art tells them apart; that is the point.</summary>
    Person,

    Guard,

    /// <summary>What a guard's touch turns the player into. See Entities/Player.cs.</summary>
    Sheep,

    Shot,

    /// <summary>Authored pointing UP, like the sword — both are drawn rotated.</summary>
    Arrow,
    Bow,

    /// <summary>Drawn rotated, so it is authored pointing UP (towards -Y) with the hilt at
    /// the bottom. <c>Gfx.SpriteRotated</c> turns it to face wherever the player is.</summary>
    Sword,

    Heart,
    HeartEmpty,

    EmberCap,
    DewCap,
    RoastEmber,
    BraisedDew,
    MushroomPie,
    Meat,

    /// <summary>Eating this kills you outright — see Defs/Item.cs. A campfire is the only way
    /// through it; a cook pot cannot touch it.</summary>
    Beef,

    RoastedBeef,
}

/// <summary>
/// Layout of the single texture every in-world sprite is drawn from.
///
/// WHY ONE TEXTURE: SpriteBatch's deferred mode can only batch a run of draws that share a
/// texture, and flushes to the GPU whenever the texture changes. With one texture per sprite,
/// a scene that interleaves them forces a draw call per sprite. Putting everything in one
/// texture collapses the whole world pass into a single batch, which is worth far more than
/// any amount of culling. The debug overlay shows the live count; it must stay at 1.
///
/// The sheet is a row-major grid of <see cref="Cell"/>-sized cells, <see cref="Columns"/>
/// wide, indexed by <see cref="Sprite"/>. Sizing is derived, so the generator and the
/// renderer cannot disagree about where anything is.
/// </summary>
public static class Atlas
{
    /// <summary>Side of one atlas cell, in art pixels — also one tile, in world units.</summary>
    public const int Cell = 16;

    public const int Columns = 8;

    public static readonly Sprite[] All = Enum.GetValues<Sprite>();

    public static int Rows => (All.Length + Columns - 1) / Columns;

    public static int Width => Columns * Cell;
    public static int Height => Rows * Cell;

    public static int Column(Sprite s) => (int)s % Columns;
    public static int Row(Sprite s) => (int)s / Columns;

    /// <summary>Pixel bounds of a sprite's cell, as (x, y, w, h).</summary>
    public static (int X, int Y, int W, int H) Rect(Sprite s)
        => (Column(s) * Cell, Row(s) * Cell, Cell, Cell);
}
