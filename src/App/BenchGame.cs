using System.Diagnostics;
using Game1.Core;
using Game1.Defs;
using Game1.Screens;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Game1.App;

/// <summary>
/// Headless render benchmark. Sweeps a set of zoom levels and reports frame cost for each,
/// alongside the sprite count and — the number that usually explains it — how many texture
/// switches the world pass causes.
///
///   GAME_BENCH=1 dotnet run          (optionally GAME_BENCH_FRAMES=&lt;n&gt;, GAME_SEED, GAME_TIME)
///
/// Time this in <c>-c Release</c>; a debug build will mislead you about where the cost is.
///
/// Each iteration ends with a one-pixel read back off the render target. That is a full
/// pipeline stall, which is exactly what we want here: without it the CPU races ahead and
/// the timings measure how fast we can queue commands rather than how long a frame takes.
/// </summary>
public sealed class BenchGame : Microsoft.Xna.Framework.Game
{
    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch = null!;
    private Assets _assets = null!;
    private PlayingScreen _screen = null!;
    private RenderTarget2D _target = null!;

    private readonly int _frames;
    private static readonly float[] ZoomSweep = [1f, 0.5f, 0.25f, 1f / 6f];
    private static readonly GameTime Step = new(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 60.0));

    public BenchGame(int frames)
    {
        _frames = Math.Max(1, frames);
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = 64,
            PreferredBackBufferHeight = 64,
            SynchronizeWithVerticalRetrace = false,
        };
        IsFixedTimeStep = false;
    }

    protected override void Initialize()
    {
        MacApp.MakeHeadless();
        base.Initialize();
        MacApp.MakeHeadless();
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _assets = new Assets(GraphicsDevice);
        _screen = new PlayingScreen(ScreenContext.Headless(_assets), Dev.Seed(),
            Difficulties.Of(Dev.Level()), Dev.StartTime());
        _target = new RenderTarget2D(GraphicsDevice, GameConfig.Width, GameConfig.Height);
    }

    protected override void Draw(GameTime gameTime)
    {
        // Let the world settle before measuring, so the numbers describe a running game
        // rather than its first frame.
        for (int i = 0; i < 240; i++) _screen.Update(Step, new InputState());

        Console.WriteLine($"render benchmark — {_frames} frames per level, "
                        + $"{GameConfig.Width}x{GameConfig.Height}, seed {Dev.Seed()}");

        // Cost of an empty frame: target switch, clear, and the one-pixel readback. That
        // readback is a deliberate pipeline stall, and it is a large fixed cost that has
        // nothing to do with the scene — quoted separately so it is not mistaken for
        // rendering work.
        for (int i = 0; i < 10; i++) RenderOnce(drawScene: false);
        double baseline = Measure(_frames, drawScene: false);
        Console.WriteLine($"empty-frame baseline {baseline:F2} ms (render target + clear + GPU sync)");
        Console.WriteLine();
        Console.WriteLine("  zoom   scene ms   headroom   sprites   tex switches");
        Console.WriteLine("  " + new string('-', 52));

        foreach (float zoom in ZoomSweep)
        {
            _screen.SetZoom(zoom);
            for (int i = 0; i < 10; i++) RenderOnce();   // warm up caches and shaders

            double total = Measure(_frames, drawScene: true);
            double scene = Math.Max(0.01, total - baseline);

            var r = _screen.Renderer;
            Console.WriteLine($"  {zoom,5:P0}  {scene,9:F2}  {16.67 / scene,7:F1}x  "
                            + $"{r.SpritesDrawn,8}  {r.TextureSwitches,13}");
        }

        Console.WriteLine();
        Console.WriteLine("headroom = how many times over the scene fits in a 60 fps frame budget.");
        Exit();
    }

    private double Measure(int frames, bool drawScene)
    {
        var sw = Stopwatch.StartNew();
        for (int i = 0; i < frames; i++) RenderOnce(drawScene);
        sw.Stop();
        return sw.Elapsed.TotalMilliseconds / frames;
    }

    private readonly Color[] _readback = new Color[1];

    private void RenderOnce(bool drawScene = true)
    {
        GraphicsDevice.SetRenderTarget(_target);
        GraphicsDevice.Clear(Palette.Void.ToColor());
        if (drawScene) _screen.Draw(_spriteBatch, Step);
        GraphicsDevice.SetRenderTarget(null);

        // Force the GPU to actually finish before the clock is read again.
        _target.GetData(0, new Rectangle(0, 0, 1, 1), _readback, 0, 1);
    }

    protected override void UnloadContent() => _target?.Dispose();
}
