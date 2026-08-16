using Game1.App;
using Game1.Core;
using Game1.Defs;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Game1.Screens;

/// <summary>Pick a difficulty and start. Up/down or 1-4 to choose, Space to begin.</summary>
public sealed class TitleScreen : IScreen
{
    private readonly ScreenContext _context;
    private readonly Assets _assets;
    private int _index;

    public TitleScreen(ScreenContext context, Difficulty selected = Difficulty.Normal)
    {
        _context = context;
        _assets = context.Assets;
        _index = (int)selected;
    }

    public void Update(GameTime gameTime, InputState input)
    {
        if (input.Pressed(Keys.Escape)) { _context.Quit(); return; }

        if (input.Pressed(Keys.W) || input.Pressed(Keys.Up)) _index--;
        if (input.Pressed(Keys.S) || input.Pressed(Keys.Down)) _index++;
        _index = Math.Clamp(_index, 0, Difficulties.All.Length - 1);

        for (int i = 0; i < Difficulties.All.Length; i++)
            if (input.Pressed(Keys.D1 + i) || input.Pressed(Keys.NumPad1 + i)) _index = i;

        if (input.StartPressed)
            _context.Navigate(new PlayingScreen(_context, Dev.Seed(), Difficulties.All[_index]));
    }

    public void Draw(SpriteBatch sb, GameTime gameTime)
    {
        sb.Begin(samplerState: SamplerState.PointClamp, blendState: BlendState.NonPremultiplied);

        Gfx.Rect(sb, _assets.Pixel, new Rectangle(0, 0, GameConfig.Width, GameConfig.Height),
            Palette.DeathBackdrop.ToColor());

        var title = _assets.Font(64);
        var item = _assets.Font(26);
        var hint = _assets.Font(17);

        Centred(sb, title, "GAME1", 110f, Palette.HudText.ToColor());
        Centred(sb, hint, "sword survival", 190f, Palette.HudDebug.ToColor());

        float y = 250f;
        for (int i = 0; i < Difficulties.All.Length; i++)
        {
            bool on = i == _index;
            string label = (on ? "> " : "  ") + Difficulties.All[i].Name + (on ? " <" : "  ");
            Centred(sb, item, label, y,
                (on ? Palette.HudAccent : Palette.HudDebug).ToColor());
            y += 34f;
        }

        // Says what the setting actually does, so the choice is informed rather than a guess.
        var rules = Difficulties.All[_index];
        Centred(sb, hint,
            $"x{rules.Density:0.##} enemies    x{rules.Signature:0.##} to what makes each kind dangerous",
            y + 20f, Palette.HudDebug.ToColor());

        Centred(sb, item, "SPACE to start", y + 70f, Palette.DeathPrompt.ToColor());

        sb.End();
    }

    private static void Centred(SpriteBatch sb, FontStashSharp.SpriteFontBase font,
        string text, float y, Color color)
        => Gfx.TextShadowed(sb, font, text,
            (GameConfig.Width - font.MeasureString(text).X) / 2f, y, color);
}
