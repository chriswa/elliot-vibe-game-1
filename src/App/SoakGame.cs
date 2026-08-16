using Game1.Core;
using Game1.Defs;
using Game1.Screens;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Game1.App;

/// <summary>
/// Plays a whole run unattended and reports what happened.
///
///   GAME_SOAK=1 dotnet run          (optionally GAME_SOAK_KEYS=Space, GAME_SEED)
///
/// It exists to cover the one seam the self-test cannot reach: screens need
/// <see cref="Assets"/>, which needs a graphics device, so the loss condition and the screen
/// handover can only be exercised somewhere a device exists. This runner gets one the same
/// headless way the screenshot runner does, then steps the real screens at a fixed rate with
/// a real navigating context — nothing stubbed.
///
/// With no keys held the player stands still and is killed, which is exactly the path worth
/// proving. Non-zero exit if the run does not end the way it should.
/// </summary>
public sealed class SoakGame : Microsoft.Xna.Framework.Game
{
    private readonly GraphicsDeviceManager _graphics;
    private Assets _assets = null!;

    private static readonly GameTime Step = new(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 60.0));
    private const int MaxFrames = 60 * 120;   // two minutes of game time; a run must end inside it

    public int ExitCode { get; private set; }

    public SoakGame()
    {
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
        _assets = new Assets(GraphicsDevice);
    }

    protected override void Draw(GameTime gameTime)
    {
        int failures = 0;
        void Check(bool ok, string label, string? detail = null)
        {
            Console.WriteLine($"  {(ok ? "ok  " : "FAIL")} {label}" + (detail is null ? "" : $"  [{detail}]"));
            if (!ok) failures++;
        }

        Console.WriteLine($"soak — seed {Dev.Seed()}");
        Console.WriteLine(new string('-', 68));

        IScreen screen = null!;
        var context = new ScreenContext(_assets, next => screen = next, () => { });
        screen = new PlayingScreen(context, Dev.Seed(), Difficulties.Of(Dev.Level()));

        var input = new InputState();

        // Phase 1: no input at all. Doing nothing MUST lose — that is the loss condition, and
        // it is the only survival time this runner is entitled to an opinion about. How long a
        // player who actually plays lasts is balance, not correctness; GAME_HOLD reports that
        // below without passing judgement on it.
        int frames = Run(ref screen, input, [], until: s => s is GameOverScreen);
        Check(screen is GameOverScreen, "doing nothing ends in a game over",
            frames < MaxFrames ? $"{frames / 60.0:F1}s of game time" : "never died");

        if (screen is not GameOverScreen)
        {
            Console.WriteLine(new string('-', 68));
            Console.WriteLine("FAIL (1 failing check)");
            ExitCode = 1;
            Exit();
            return;
        }

        // Phase 2: the restart. The game over screen ignores input briefly, so this also
        // proves that delay expires rather than latching the screen forever.
        int restart = Run(ref screen, input, [Keys.Space], until: s => s is PlayingScreen);
        Check(screen is PlayingScreen, "SPACE starts a new run",
            restart < MaxFrames ? $"after {restart} frames" : "never restarted");

        // Phase 3: and the new run is a real one that can also be lost, rather than a screen
        // that draws but no longer simulates.
        int second = Run(ref screen, input, [], until: s => s is GameOverScreen);
        Check(screen is GameOverScreen, "the second run plays and ends too",
            second < MaxFrames ? $"{second / 60.0:F1}s of game time" : "never died");

        // Balance, reported and not asserted. GAME_HOLD=W is kiting, GAME_HOLD=Space is
        // turtling; see InputState.UpdateScripted for why "held" means "mashed".
        var keys = Dev.HeldKeys();
        if (keys.Length > 0)
        {
            IScreen probe = null!;
            var probeContext = new ScreenContext(_assets, next => probe = next, () => { });
            probe = new PlayingScreen(probeContext, Dev.Seed(), Difficulties.Of(Dev.Level()));

            int lasted = Run(ref probe, input, keys, until: s => s is GameOverScreen);
            Console.WriteLine($"  --   holding {string.Join('+', keys)} survived "
                + (lasted < MaxFrames ? $"{lasted / 60.0:F1}s" : $"the full {MaxFrames / 60}s cap"));
        }

        Console.WriteLine(new string('-', 68));
        Console.WriteLine(failures == 0 ? "PASS" : $"FAIL ({failures} failing checks)");
        ExitCode = failures == 0 ? 0 : 1;
        Exit();
    }

    /// <summary>Steps the live screen until <paramref name="until"/> holds or the cap is hit.
    /// The screen may be replaced underneath — that is the thing being tested.</summary>
    private static int Run(ref IScreen screen, InputState input, Keys[] keys, Func<IScreen, bool> until)
    {
        for (int frame = 1; frame <= MaxFrames; frame++)
        {
            input.UpdateScripted(keys);
            screen.Update(Step, input);
            if (until(screen)) return frame;
        }
        return MaxFrames;
    }
}
