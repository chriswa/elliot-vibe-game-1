using Game1.Core;
using Game1.Defs;
using Game1.Screens;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Game1.App;

/// <summary>
/// The MonoGame host: owns the window, the assets and the current <see cref="IScreen"/>, and
/// pumps input/update/draw. All game logic lives in screens, entities and the renderer —
/// nothing but plumbing belongs here.
/// </summary>
public sealed class MainGame : Microsoft.Xna.Framework.Game
{
    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch = null!;

    private Assets _assets = null!;
    private IScreen _screen = null!;
    private readonly InputState _input = new();

    // Smoke-test hook: GAME_AUTOCLOSE=1 exits after a few seconds, so CI can prove the game
    // opens, loads its assets and renders without a human closing the window.
    private readonly bool _autoClose = Environment.GetEnvironmentVariable("GAME_AUTOCLOSE") == "1";
    private double _elapsed;

    public MainGame()
    {
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = GameConfig.Width,
            PreferredBackBufferHeight = GameConfig.Height,
        };
        IsMouseVisible = true;
        Window.Title = "Game1";
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _assets = new Assets(GraphicsDevice);
        Audio.Bind(new AudioManager(_assets));

        // Navigation is a plain assignment: a screen requests the swap during its Update, and
        // the next Update/Draw uses the new one. Only one screen is ever live.
        var context = new ScreenContext(_assets, next => _screen = next, Exit);
        // The windowed game opens on the menu unless GAME_SCREEN says otherwise;
        // Boot handles both.
        _screen = Dev.StartScreen() == "play" ? new TitleScreen(context, Dev.Level())
                                             : Boot.Initial(context);
    }

    protected override void Update(GameTime gameTime)
    {
        _input.Update();

        _elapsed += gameTime.ElapsedGameTime.TotalSeconds;
        if (_autoClose && _elapsed > 5.0) Exit();

        _screen.Update(gameTime, _input);
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Palette.Void.ToColor());
        _screen.Draw(_spriteBatch, gameTime);
        base.Draw(gameTime);
    }
}
