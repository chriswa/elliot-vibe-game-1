using Game1.Core;
using Game1.Defs;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Game1.Render;

/// <summary>
/// Draws the world pass. Everything it emits comes from <see cref="Assets.Atlas"/>, which is
/// what keeps the pass to a single batch — see <see cref="Defs.Atlas"/> for why that matters.
///
/// The per-frame counters are not decoration: <see cref="TextureSwitches"/> is the live check
/// on that rule and must stay at 1. The debug overlay shows all three.
/// </summary>
public sealed class SceneRenderer(Assets assets)
{
    private readonly Assets _assets = assets;

    public int SpritesDrawn { get; private set; }
    public int TextureSwitches { get; private set; }
    private Texture2D? _lastTexture;

    /// <summary>Call once at the top of the world pass, before <c>sb.Begin</c>'s first draw.</summary>
    public void BeginFrame()
    {
        SpritesDrawn = 0;
        TextureSwitches = 0;
        _lastTexture = null;
    }

    private void Count(Texture2D tex)
    {
        SpritesDrawn++;
        if (!ReferenceEquals(tex, _lastTexture)) { TextureSwitches++; _lastTexture = tex; }
    }

    /// <summary>Fills the visible rectangle with ground tiles. Culled to the view, so cost
    /// tracks the screen rather than the world.</summary>
    public void DrawGround(SpriteBatch sb, Camera camera)
    {
        var (x0, y0, x1, y1) = TileBounds(camera);
        for (int ty = y0; ty <= y1; ty++)
            for (int tx = x0; tx <= x1; tx++)
            {
                Count(_assets.Atlas);
                Gfx.Sprite(sb, _assets.Atlas, Sprite.Tile,
                    tx * GameConfig.TileSize, ty * GameConfig.TileSize, Color.White);
            }
    }

    /// <summary>Draws one sprite centred at a world position.</summary>
    public void DrawSprite(SpriteBatch sb, Sprite sprite, Vector2 centre, Color tint)
    {
        Count(_assets.Atlas);
        Gfx.SpriteCentered(sb, _assets.Atlas, sprite, centre, tint);
    }

    /// <summary>Draws one sprite centred and magnified — bosses are the same art, drawn big.</summary>
    public void DrawSpriteScaled(SpriteBatch sb, Sprite sprite, Vector2 centre, float scale, Color tint)
    {
        Count(_assets.Atlas);
        Gfx.SpriteCentredScaled(sb, _assets.Atlas, sprite, centre, scale, tint);
    }

    /// <summary>Draws one sprite rotated about a world position — the swinging sword.</summary>
    public void DrawSpriteRotated(SpriteBatch sb, Sprite sprite, Vector2 centre, float rotation, Color tint)
    {
        Count(_assets.Atlas);
        Gfx.SpriteRotated(sb, _assets.Atlas, sprite, centre, rotation, tint);
    }

    /// <summary>
    /// The sword's reach and arc, as the hit test actually computes them. Debug overlay only.
    ///
    /// Worth having because "that should have hit" is the complaint combat generates, and it
    /// is unanswerable from a screenshot of a blade sprite — the sprite is drawn art, this is
    /// the rule. Drawn as a fan of spokes from the white cell, so it stays in the world batch.
    /// </summary>
    public void DrawSwordArc(SpriteBatch sb, Vector2 origin, Vector2 facing)
    {
        const int spokes = 15;
        var color = new Color(255, 240, 160, 46);
        float centreAngle = MathF.Atan2(Combat.Facing(facing).Y, Combat.Facing(facing).X);

        for (int i = 0; i <= spokes; i++)
        {
            float angle = centreAngle + MathHelper.Lerp(
                -GameConfig.SwordArcHalf, GameConfig.SwordArcHalf, i / (float)spokes);
            var step = new Vector2(MathF.Cos(angle), MathF.Sin(angle));

            for (float d = 4f; d <= GameConfig.SwordReach; d += 3f)
            {
                var p = origin + step * d;
                Count(_assets.Atlas);
                Gfx.WorldRect(sb, _assets.Atlas,
                    new Rectangle((int)MathF.Round(p.X), (int)MathF.Round(p.Y), 1, 1), color);
            }
        }
    }

    /// <summary>A flat-tinted world-space rectangle, from the atlas's white cell — the floor
    /// and walls of a house interior are not photographed enough to earn a real sprite.</summary>
    public void DrawWorldRect(SpriteBatch sb, Rectangle rect, Color color)
    {
        Count(_assets.Atlas);
        Gfx.WorldRect(sb, _assets.Atlas, rect, color);
    }

    /// <summary>
    /// A dirt road between two points, so a town can be found by following one rather than by
    /// wandering. Drawn as overlapping tinted stamps from the atlas's white cell — the same
    /// trick the debug grid uses — so it costs no second texture.
    ///
    /// Roads can run for thousands of world units; only stamps that land near the current view
    /// (with a margin for the stamp's own width) are drawn, so the cost tracks the screen and
    /// not the road's full length.
    /// </summary>
    public void DrawRoad(SpriteBatch sb, Vector2 a, Vector2 b, Camera camera)
    {
        var delta = b - a;
        float length = delta.Length();
        if (length < 1f) return;

        var step = delta / length * GameConfig.RoadStepSize;
        int steps = (int)(length / GameConfig.RoadStepSize);

        var v = camera.Visible;
        float margin = GameConfig.RoadWidth;
        var padded = new RectangleF(v.Left - margin, v.Top - margin,
            v.Width + margin * 2f, v.Height + margin * 2f);

        var p = a;
        for (int i = 0; i <= steps; i++)
        {
            if (padded.Contains(p))
            {
                Count(_assets.Atlas);
                Gfx.WorldRect(sb, _assets.Atlas, new Rectangle(
                    (int)(p.X - GameConfig.RoadWidth / 2f), (int)(p.Y - GameConfig.RoadWidth / 2f),
                    (int)GameConfig.RoadWidth, (int)GameConfig.RoadWidth), Palette.Road.ToColor());
            }
            p += step;
        }
    }

    /// <summary>Tile-boundary lines, one world unit thick. Debug overlay only.</summary>
    public void DrawGrid(SpriteBatch sb, Camera camera)
    {
        var (x0, y0, x1, y1) = TileBounds(camera);
        var color = new Color(255, 255, 255, 40);
        int h = (y1 - y0 + 1) * GameConfig.TileSize;
        int w = (x1 - x0 + 1) * GameConfig.TileSize;

        for (int tx = x0; tx <= x1 + 1; tx++)
        {
            Count(_assets.Atlas);
            Gfx.WorldRect(sb, _assets.Atlas,
                new Rectangle(tx * GameConfig.TileSize, y0 * GameConfig.TileSize, 1, h), color);
        }
        for (int ty = y0; ty <= y1 + 1; ty++)
        {
            Count(_assets.Atlas);
            Gfx.WorldRect(sb, _assets.Atlas,
                new Rectangle(x0 * GameConfig.TileSize, ty * GameConfig.TileSize, w, 1), color);
        }
    }

    /// <summary>Inclusive tile range covering the view, with a one-tile margin so a sprite
    /// straddling the edge is not popped in and out as the camera moves.</summary>
    private static (int X0, int Y0, int X1, int Y1) TileBounds(Camera camera)
    {
        var v = camera.Visible;
        return ((int)MathF.Floor(v.Left / GameConfig.TileSize) - 1,
                (int)MathF.Floor(v.Top / GameConfig.TileSize) - 1,
                (int)MathF.Ceiling(v.Right / GameConfig.TileSize) + 1,
                (int)MathF.Ceiling(v.Bottom / GameConfig.TileSize) + 1);
    }
}
