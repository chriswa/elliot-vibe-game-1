using Game1.App;
using Game1.Defs;

namespace Game1.Screens;

/// <summary>Picks the screen a run opens on. One place, so the windowed game and the
/// screenshot runner cannot disagree about what <c>GAME_SCREEN</c> means.</summary>
public static class Boot
{
    public static IScreen Initial(ScreenContext context) => Dev.StartScreen() switch
    {
        // Placeholder stats: this exists to photograph the layout, not to report a real run.
        "gameover" or "over" => new GameOverScreen(
            context, Dev.Seed(), Difficulties.Of(Dev.Level()), defeated: 12, survived: 47.5),
        "title" or "menu" => new TitleScreen(context, Dev.Level()),
        // Headless runners need the game itself, not a menu, so play is the default.
        _ => new PlayingScreen(context, Dev.Seed(), Difficulties.Of(Dev.Level()), Dev.StartTime()),
    };
}
