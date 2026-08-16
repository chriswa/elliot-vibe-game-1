using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Game1.Core;

/// <summary>
/// Wraps the current and previous keyboard/mouse state so screens can ask for held inputs
/// (movement) and just-pressed edges (menu confirmation, clicks) uniformly.
///
/// Nothing polls the hardware except <see cref="Update"/>, which is what lets the headless
/// runners hand a screen an <c>InputState</c> that was never updated: every key reads as up
/// and the simulation advances without anyone touching a keyboard.
/// </summary>
public sealed class InputState
{
    private KeyboardState _keys, _prevKeys;
    private MouseState _mouse, _prevMouse;

    public void Update()
    {
        _prevKeys = _keys;
        _keys = Keyboard.GetState();
        _prevMouse = _mouse;
        _mouse = Mouse.GetState();
    }

    /// <summary>
    /// Drives input from a script instead of the hardware, for the headless runners.
    ///
    /// Every listed key reads as both held AND newly pressed on every frame — i.e. a player
    /// mashing the button as fast as it will accept. That is deliberate: a key merely held
    /// down produces one <see cref="Pressed"/> edge on the first frame of a 90-frame warm-up,
    /// so a swing triggered that way is long over by the time the frame is photographed.
    /// </summary>
    public void UpdateScripted(Keys[] held)
    {
        _prevKeys = new KeyboardState();
        _keys = new KeyboardState(held);
        _prevMouse = _mouse = new MouseState();
    }

    public bool Down(Keys key) => _keys.IsKeyDown(key);

    public bool Pressed(Keys key) => _keys.IsKeyDown(key) && _prevKeys.IsKeyUp(key);

    public bool Released(Keys key) => _keys.IsKeyUp(key) && _prevKeys.IsKeyDown(key);

    /// <summary>The canonical "start / confirm / continue" action used by every menu.</summary>
    public bool StartPressed => Pressed(Keys.Space) || Pressed(Keys.Enter);

    // ---- mouse -------------------------------------------------------------------------

    /// <summary>Cursor position in SCREEN PIXELS. Convert with <c>Camera.ToWorld</c> before
    /// comparing it to anything in the simulation.</summary>
    public Vector2 MouseScreen => new(_mouse.X, _mouse.Y);

    public bool MouseDown => _mouse.LeftButton == ButtonState.Pressed;

    public bool MousePressed
        => _mouse.LeftButton == ButtonState.Pressed && _prevMouse.LeftButton == ButtonState.Released;

    public bool RightMousePressed
        => _mouse.RightButton == ButtonState.Pressed && _prevMouse.RightButton == ButtonState.Released;

    /// <summary>Wheel movement since the last update, in notches (positive = away from you).</summary>
    public float Wheel => (_mouse.ScrollWheelValue - _prevMouse.ScrollWheelValue) / 120f;
}
