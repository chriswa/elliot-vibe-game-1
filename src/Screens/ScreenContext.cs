using Game1.Core;

namespace Game1.Screens;

/// <summary>
/// Everything a screen is allowed to do to the world outside itself: reach the shared assets,
/// hand control to another screen, or close the game.
///
/// It exists so screens do not take a growing list of constructor callbacks, and so the
/// headless runners can supply a context whose <see cref="Navigate"/> does nothing — they
/// drive one screen deliberately and must not be steered somewhere else mid-capture.
/// </summary>
public sealed class ScreenContext(Assets assets, Action<IScreen> navigate, Action quit)
{
    public Assets Assets { get; } = assets;

    /// <summary>Replaces the running screen. Takes effect after the current update returns.</summary>
    public void Navigate(IScreen next) => navigate(next);

    public void Quit() => quit();

    /// <summary>A context that renders but goes nowhere — for the screenshot and benchmark
    /// runners.</summary>
    public static ScreenContext Headless(Assets assets) => new(assets, _ => { }, () => { });
}
