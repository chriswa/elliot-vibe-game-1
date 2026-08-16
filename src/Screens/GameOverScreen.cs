using Game1.Core;
using Game1.Defs;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Game1.Screens;

/// <summary>
/// The run is over. Shows what you managed and offers another go.
///
/// Input is ignored for the first <see cref="InputDelay"/> seconds. The attack key is also the
/// restart key, so without that a player mashing it as they die restarts before they have read
/// the screen — and never finds out how they did.
/// </summary>
public sealed class GameOverScreen : IScreen
{
    private const float InputDelay = 0.6f;

    private readonly ScreenContext _context;
    private readonly Assets _assets;
    private readonly int _seed;
    private readonly DifficultyRules _rules;
    private readonly int _defeated;
    private readonly double _survived;

    private double _elapsed;

    public GameOverScreen(ScreenContext context, int seed, DifficultyRules rules,
        int defeated, double survived)
    {
        _context = context;
        _assets = context.Assets;
        _seed = seed;
        _rules = rules;
        _defeated = defeated;
        _survived = survived;
    }

    public void Update(GameTime gameTime, InputState input)
    {
        _elapsed += gameTime.ElapsedGameTime.TotalSeconds;
        if (_elapsed < InputDelay) return;

        if (input.Pressed(Keys.Escape)) { _context.Quit(); return; }

        // T goes back to the menu, which is the only way to change difficulty.
        if (input.Pressed(Keys.T)) { _context.Navigate(new TitleScreen(_context, _rules.Level)); return; }

        // Same seed and difficulty, so the world you lost to is the world you try again.
        if (input.StartPressed || input.Pressed(Keys.J))
            _context.Navigate(new PlayingScreen(_context, _seed, _rules));
    }

    public void Draw(SpriteBatch sb, GameTime gameTime)
    {
        sb.Begin(samplerState: SamplerState.PointClamp, blendState: BlendState.NonPremultiplied);

        Gfx.Rect(sb, _assets.Pixel, new Rectangle(0, 0, GameConfig.Width, GameConfig.Height),
            Palette.DeathBackdrop.ToColor());

        var title = _assets.Font(72);
        var body = _assets.Font(22);
        var prompt = _assets.Font(18);

        Centred(sb, title, "GAME OVER", 210f, Palette.DeathTitle.ToColor());

        Centred(sb, body, $"enemies defeated   {_defeated}", 320f, Palette.HudText.ToColor());
        Centred(sb, body, $"survived   {_survived:F1}s", 352f, Palette.HudText.ToColor());
        Centred(sb, prompt, $"{_rules.Name}    seed {_seed}", 388f, Palette.HudDebug.ToColor());

        // Only offered once it will actually be honoured, so the screen never invites a press
        // it is going to swallow.
        if (_elapsed >= InputDelay)
            Centred(sb, body, "SPACE retry     T change difficulty     ESC quit", 470f,
                Palette.DeathPrompt.ToColor());

        sb.End();
    }

    private static void Centred(SpriteBatch sb, FontStashSharp.SpriteFontBase font,
        string text, float y, Color color)
        => Gfx.TextShadowed(sb, font, text,
            (GameConfig.Width - font.MeasureString(text).X) / 2f, y, color);
}
