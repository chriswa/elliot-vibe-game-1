using Game1.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Game1.Screens;

/// <summary>One top-level game state. Screens own their own SpriteBatch.Begin/End so each
/// can apply its own transform (the world pass uses the camera matrix, the HUD does not).
///
/// <paramref name="gameTime"/> is passed in rather than read from a clock so the headless
/// runners can step a screen at a fixed rate, faster than real time.</summary>
public interface IScreen
{
    void Update(GameTime gameTime, InputState input);
    void Draw(SpriteBatch sb, GameTime gameTime);
}
