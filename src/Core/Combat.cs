using Microsoft.Xna.Framework;

namespace Game1.Core;

/// <summary>
/// The geometry of hitting things, as pure functions.
///
/// It lives apart from the entities on purpose: whether a swing connects is the rule most
/// likely to be argued with ("that should have hit"), and a pure function is one the
/// self-test can interrogate directly instead of by simulating a fight.
/// </summary>
public static class Combat
{
    /// <summary>
    /// True if a target of the given radius is inside the sword's arc — within reach, and
    /// within <see cref="GameConfig.SwordArcHalf"/> of the direction faced.
    ///
    /// The arc is widened by the angle the target's own radius subtends, so a wide enemy
    /// standing close does not slip out of the side of the cone. Without that, the cone
    /// narrows in practice exactly where the player expects it to be most forgiving.
    /// </summary>
    public static bool InSwordArc(Vector2 attacker, Vector2 facing, Vector2 target, float targetRadius)
    {
        var to = target - attacker;
        float distance = to.Length();

        if (distance > GameConfig.SwordReach + targetRadius) return false;
        if (distance < 0.001f) return true;   // standing inside you: always connects

        to /= distance;
        var forward = Facing(facing);

        float half = GameConfig.SwordArcHalf + MathF.Atan2(targetRadius, MathF.Max(distance, 1f));
        float angle = MathF.Acos(Math.Clamp(Vector2.Dot(forward, to), -1f, 1f));
        return angle <= half;
    }

    /// <summary>True when two circles overlap — the contact test enemies damage you with.</summary>
    public static bool Touching(Vector2 a, float radiusA, Vector2 b, float radiusB)
        => (b - a).LengthSquared() <= (radiusA + radiusB) * (radiusA + radiusB);

    /// <summary>Normalises a facing, falling back to "down" so a stationary player still has
    /// a direction to swing in.</summary>
    public static Vector2 Facing(Vector2 facing)
        => facing.LengthSquared() > 0.0001f ? Vector2.Normalize(facing) : new Vector2(0f, 1f);

    /// <summary>Unit vector away from <paramref name="from"/>, for knockback. Falls back to
    /// "up" when the two are exactly coincident, so the result is never NaN.</summary>
    public static Vector2 Away(Vector2 from, Vector2 to)
    {
        var d = to - from;
        return d.LengthSquared() > 0.0001f ? Vector2.Normalize(d) : new Vector2(0f, -1f);
    }
}
