using Game1.Defs;

namespace Game1.ArtGen;

/// <summary>
/// Assembles every sprite into the single sheet the game draws from, laid out by
/// <see cref="Atlas"/> — the same type the renderer indexes it with, so the two cannot
/// disagree about where anything is.
/// </summary>
public static class AtlasSheet
{
    /// <summary>Fixed, so the sheet is reproducible. This is art, not a world.</summary>
    public const int Seed = 4242;

    public static (int Sprites, int Width, int Height) Generate(string path)
    {
        var sheet = new Canvas(Atlas.Width, Atlas.Height);

        foreach (var sprite in Atlas.All)
        {
            var (x, y, _, _) = Atlas.Rect(sprite);
            // Seed per sprite, so adding one does not reshuffle the texture of the others.
            Sprites.Draw(sprite, Seed + (int)sprite * 7919).BlitInto(sheet, x, y);
        }

        Png.Write(path, sheet.W, sheet.H, sheet.Px);
        return (Atlas.All.Length, sheet.W, sheet.H);
    }
}
