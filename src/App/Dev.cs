using Game1.Core;
using Game1.Defs;
using Microsoft.Xna.Framework.Input;

namespace Game1.App;

/// <summary>
/// Environment-variable hooks for development, all prefixed <c>GAME_</c>.
///
/// They exist because the headless runners cannot press a key: anything you would set up by
/// playing — where you are standing, how far out the view is, whether the overlay is on, how
/// far the world has run — has to be reachable from the command line, or it cannot appear in
/// a screenshot. Add a hook here whenever you find yourself unable to photograph something.
///
/// The world seed defaults to a fixed value rather than the clock, so every run — and every
/// screenshot — reproduces the same world unless you deliberately ask for another one.
/// </summary>
public static class Dev
{
    public const int DefaultSeed = 1337;

    /// <summary>GAME_SEED=&lt;int&gt; picks a different world. GAME_SEED=random rolls one.</summary>
    public static int Seed()
    {
        var raw = Environment.GetEnvironmentVariable("GAME_SEED");
        if (string.IsNullOrEmpty(raw)) return DefaultSeed;
        if (raw == "random") return Environment.TickCount;
        return int.TryParse(raw, out int s) ? s : DefaultSeed;
    }

    /// <summary>GAME_TIME=&lt;seconds&gt; starts the world clock ahead, so anything that grows,
    /// settles or animates begins part-way through instead of at zero.</summary>
    public static double StartTime()
        => double.TryParse(Environment.GetEnvironmentVariable("GAME_TIME"), out double t) ? t : 0.0;

    /// <summary>GAME_DEBUG=1 opens with the debug overlay already on, so a headless screenshot
    /// can capture it without anyone pressing F3.</summary>
    public static bool Debug() => Environment.GetEnvironmentVariable("GAME_DEBUG") == "1";

    /// <summary>GAME_ZOOM=&lt;fraction&gt; opens at that zoom, where 1 is the normal view — the
    /// headless equivalent of holding "-". Clamped to the same range as the keys.</summary>
    public static float ZoomFraction()
        => float.TryParse(Environment.GetEnvironmentVariable("GAME_ZOOM"), out float z)
            ? Math.Clamp(z, GameConfig.MinZoomFraction, 1f)
            : 1f;

    /// <summary>
    /// GAME_HOLD=&lt;keys&gt; feeds the headless runners a scripted input — a comma-separated list
    /// of key names, e.g. <c>GAME_HOLD=W,Space</c>. Unknown names are ignored.
    ///
    /// This is how a screenshot catches the game doing something rather than standing still:
    /// without it the runner presses nothing, so the sword is never swung and the player
    /// never moves. See <see cref="Core.InputState.UpdateScripted"/> for what "held" means
    /// here — it mashes.
    /// </summary>
    public static Keys[] HeldKeys()
    {
        var raw = Environment.GetEnvironmentVariable("GAME_HOLD");
        if (string.IsNullOrWhiteSpace(raw)) return [];

        return raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(name => Enum.TryParse<Keys>(name, ignoreCase: true, out var key) ? key : (Keys?)null)
            .Where(key => key.HasValue)
            .Select(key => key!.Value)
            .ToArray();
    }

    /// <summary>GAME_DIFFICULTY=easy|normal|hard|nightmare. Defaults to Normal.</summary>
    public static Difficulty Level()
        => Enum.TryParse<Difficulty>(Environment.GetEnvironmentVariable("GAME_DIFFICULTY"),
            ignoreCase: true, out var level) ? level : Difficulty.Normal;

    /// <summary>
    /// GAME_SCREEN=gameover opens straight on the game over screen. It is otherwise
    /// unreachable headlessly — you would have to actually die to see it, and the screenshot
    /// runner cannot play. The stats shown are placeholders.
    /// </summary>
    public static string StartScreen()
        => Environment.GetEnvironmentVariable("GAME_SCREEN")?.Trim().ToLowerInvariant() ?? "play";

    /// <summary>GAME_AT=&lt;tileX&gt;,&lt;tileY&gt; starts the player somewhere other than spawn.
    /// Worth having as soon as anything interesting is not at the origin: reaching it would
    /// otherwise mean walking, and a headless screenshot cannot walk.</summary>
    public static (int X, int Y)? StartTile()
    {
        var raw = Environment.GetEnvironmentVariable("GAME_AT");
        if (string.IsNullOrEmpty(raw)) return null;

        var parts = raw.Split(',');
        return parts.Length == 2
            && int.TryParse(parts[0].Trim(), out int x)
            && int.TryParse(parts[1].Trim(), out int y)
                ? (x, y) : null;
    }
}
