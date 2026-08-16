using System.Runtime.InteropServices;
using Game1.Core;
using Game1.Defs;
using Game1.Screens;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Game1.App;

/// <summary>
/// Headless screenshot runner. Renders one frame into an off-screen
/// <see cref="RenderTarget2D"/> and saves it as a PNG. Run it with <c>tools/shot.sh</c>.
///
/// This is the single most useful thing in the repo for working on the game: it makes a
/// visual change something you can LOOK AT rather than reason about, without a window
/// appearing or stealing focus mid-edit.
///
/// Truly headless because it is driven by <c>RunOneFrame()</c> (see Program.cs), NOT
/// <c>Run()</c>: only MonoGame's <c>RunLoop()</c> calls <c>Sdl.Window.Show</c>, and
/// <c>RunOneFrame</c> never enters it — so the window (created with SDL_WINDOW_HIDDEN) is
/// never shown and never takes focus. It also declares the process a UI-less macOS app as
/// belt-and-braces. The GL context still works for off-screen rendering.
///
/// One RunOneFrame is one Update plus one Draw, so the whole warm-up runs inside that single
/// Update. Driven by env vars: GAME_SCREENSHOT, GAME_WARMUP, plus everything in Dev.
/// </summary>
public sealed class ScreenshotGame : Microsoft.Xna.Framework.Game
{
    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch = null!;
    private Assets _assets = null!;
    private IScreen _screen = null!;
    private readonly InputState _input = new();
    private readonly Microsoft.Xna.Framework.Input.Keys[] _held = Dev.HeldKeys();

    private readonly string _path;
    private readonly int _warmup;

    private static readonly GameTime Step = new(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 60.0));

    public ScreenshotGame(string path, int warmup)
    {
        _path = path;
        _warmup = Math.Max(0, warmup);

        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = 64, // we render to a full-size RenderTarget, not this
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
        // Audio deliberately left unbound, so the runner stays silent. The context goes
        // nowhere: if the player dies during the warm-up the frame still photographs the
        // playing screen, rather than a game over screen nobody asked for. Reach that one
        // deliberately with GAME_SCREEN=gameover.
        _screen = Boot.Initial(ScreenContext.Headless(_assets));
    }

    protected override void Update(GameTime gameTime)
    {
        for (int i = 0; i < _warmup; i++)
        {
            _input.UpdateScripted(_held);   // no keys unless GAME_HOLD says otherwise
            _screen.Update(Step, _input);
        }
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        using var rt = new RenderTarget2D(GraphicsDevice, GameConfig.Width, GameConfig.Height);
        GraphicsDevice.SetRenderTarget(rt);
        GraphicsDevice.Clear(Palette.Void.ToColor());
        _screen.Draw(_spriteBatch, Step);
        GraphicsDevice.SetRenderTarget(null);

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path))!);
        using var fs = File.Create(_path);
        rt.SaveAsPng(fs, GameConfig.Width, GameConfig.Height);

        Console.WriteLine($"wrote {_path}  (seed={Dev.Seed()} time={Dev.StartTime()}s warmup={_warmup} frames)");
    }
}

/// <summary>
/// Belt-and-braces: declare the process a UI-less ("prohibited") macOS app so that even if
/// some path tried to show a window, the window server would not display it or give it
/// focus. No-op off macOS. The GL context still works for off-screen rendering. Uses the
/// Objective-C runtime directly.
/// </summary>
internal static class MacApp
{
    private const long NSApplicationActivationPolicyProhibited = 2;
    private const string ObjC = "/usr/lib/libobjc.A.dylib";

    [DllImport(ObjC, EntryPoint = "objc_getClass")] private static extern IntPtr GetClass(string name);
    [DllImport(ObjC, EntryPoint = "sel_registerName")] private static extern IntPtr Sel(string name);
    [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern IntPtr MsgSend(IntPtr recv, IntPtr sel);
    [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern byte MsgSendPolicy(IntPtr recv, IntPtr sel, long policy);

    public static void MakeHeadless()
    {
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.OSX)) return;
        try
        {
            var app = MsgSend(GetClass("NSApplication"), Sel("sharedApplication"));
            if (app != IntPtr.Zero)
                MsgSendPolicy(app, Sel("setActivationPolicy:"), NSApplicationActivationPolicyProhibited);
        }
        catch { }
    }
}
