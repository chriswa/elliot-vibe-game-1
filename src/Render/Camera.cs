using Game1.Core;
using Microsoft.Xna.Framework;

namespace Game1.Render;

/// <summary>
/// Follows a world-space point and produces the SpriteBatch transform.
///
/// The translation is rounded to whole screen pixels before being baked into the matrix.
/// Without that, a camera at a fractional world position lands sprite edges on half pixels
/// and point sampling makes the scene crawl and shimmer as you walk.
/// </summary>
public sealed class Camera
{
    /// <summary>Centre of the view, in world units.</summary>
    public Vector2 Position;

    public float Zoom = GameConfig.Zoom;

    /// <summary>Current zoom as a fraction of the normal playing zoom, where 1 is 100%.</summary>
    public float ZoomFraction => Zoom / GameConfig.Zoom;

    /// <summary>True while the debug zoom is pulled back at all, i.e. this is not the normal
    /// playing view.</summary>
    public bool IsZoomedOut => ZoomFraction < GameConfig.NormalZoomFraction;

    /// <summary>e-foldings per second while a zoom key is held. Zoom is adjusted
    /// multiplicatively rather than by a fixed step, so pulling out from 100% feels the same
    /// as pushing back in — a linear rate would crawl when zoomed in and lurch when out.</summary>
    private const float ZoomRate = 1.8f;

    public Matrix View { get; private set; } = Matrix.Identity;

    /// <summary>The world-unit rectangle currently on screen.</summary>
    public RectangleF Visible { get; private set; }

    public Camera() => Recalculate();

    /// <summary>Eases towards a target rather than snapping, so movement reads smoothly.
    /// Pass a large <paramref name="lerp"/> (or call <see cref="SnapTo"/>) to jump.</summary>
    public void Follow(Vector2 target, float lerp)
    {
        Position += (target - Position) * Math.Clamp(lerp, 0f, 1f);
        Recalculate();
    }

    public void SnapTo(Vector2 target)
    {
        Position = target;
        Recalculate();
    }

    /// <summary>
    /// Debug zoom, held rather than stepped. <paramref name="direction"/> is +1 to zoom in,
    /// -1 to zoom out, 0 for no change.
    ///
    /// Clamped to <see cref="GameConfig.Zoom"/> at the top, so zooming in can only ever
    /// return to the normal playing view and never magnify past it.
    /// </summary>
    public void AdjustZoom(float direction, float dt)
    {
        if (direction == 0f) return;
        Zoom = Math.Clamp(Zoom * MathF.Exp(direction * ZoomRate * dt),
            GameConfig.MinZoom, GameConfig.Zoom);
        Recalculate();
    }

    /// <summary>Sets zoom directly, as a fraction of the normal view. For the headless
    /// runners, which cannot hold a key down.</summary>
    public void SetZoomFraction(float fraction)
    {
        Zoom = Math.Clamp(GameConfig.Zoom * fraction, GameConfig.MinZoom, GameConfig.Zoom);
        Recalculate();
    }

    /// <summary>Screen pixels to world units — the inverse of <see cref="View"/>. What the
    /// mouse position has to go through before it means anything to the simulation.</summary>
    public Vector2 ToWorld(Vector2 screen)
        => Vector2.Transform(screen, Matrix.Invert(View));

    private void Recalculate()
    {
        float tx = MathF.Round(-Position.X * Zoom + GameConfig.Width / 2f);
        float ty = MathF.Round(-Position.Y * Zoom + GameConfig.Height / 2f);
        View = Matrix.CreateScale(Zoom, Zoom, 1f) * Matrix.CreateTranslation(tx, ty, 0f);

        float halfW = GameConfig.Width / (2f * Zoom);
        float halfH = GameConfig.Height / (2f * Zoom);
        Visible = new RectangleF(Position.X - halfW, Position.Y - halfH, halfW * 2f, halfH * 2f);
    }
}
