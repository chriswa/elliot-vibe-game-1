using Game1.Core;
using Game1.Defs;
using Microsoft.Xna.Framework;

namespace Game1.Entities;

/// <summary>
/// One enemy. Everything that varies between kinds — health, speed, damage, size, whether it
/// shoots — comes from <see cref="Stats"/>, already scaled for the difficulty, so this class
/// has no idea which kind it is and never needs a switch.
/// </summary>
public sealed class Enemy(EnemyStats stats, Vector2 home, (int X, int Y) cell)
{
    /// <summary>The spawn lattice cell this came from — its identity, used to remember that it
    /// is dead. See <see cref="EnemyField"/>.</summary>
    public readonly (int X, int Y) Cell = cell;

    /// <summary>Difficulty-scaled stats. Not the base table entry.</summary>
    public readonly EnemyStats Stats = stats;

    public Vector2 Position = home;
    public int Health = stats.Health;

    /// <summary>Seconds of stun left. Stunned enemies are shoved but do not chase or shoot.</summary>
    public float Stun;

    /// <summary>The <see cref="Player.SwingId"/> that last connected. One swing cannot hit the
    /// same enemy twice, however many frames its blade is out for.</summary>
    public int LastHitBySwing = -1;

    private Vector2 _knockback;
    private float _fireCooldown = 0.6f;   // a beat before the first shot, so nothing opens fire on sight

    /// <summary>Bosses — and house-eater guardians — are placed rather than generated, so there
    /// is no lattice cell to bring them back from. Forgetting one would delete it outright.</summary>
    public bool Persistent;

    /// <summary>Set the moment a house eater gets inside a house. Defeating this specific enemy
    /// is what repairs that house — see TownField and PlayingScreen.Defeat.</summary>
    public (int TX, int TY, int House)? GuardingHouse;

    public bool IsDead => Health <= 0;
    public bool IsFlashing => Stun > 0f;
    public float Radius => Stats.Radius;

    public void Update(float dt, Vector2 target, IReadOnlyList<Enemy> others, BoulderField boulders)
    {
        Stun = MathF.Max(0f, Stun - dt);
        _fireCooldown -= dt;

        if (Stun <= 0f)
        {
            var toward = target - Position;
            float distance = toward.Length();

            if (distance > 0.001f)
            {
                toward /= distance;

                // Shooters hold their ground at range and back off if crowded, so their threat
                // is the shot rather than the body. Everything else closes.
                float step = Stats.Standoff > 0f && distance < Stats.Standoff ? -0.7f : 1f;
                Position += toward * Stats.Speed * step * dt;
            }
        }

        Position += _knockback * dt;
        _knockback *= MathF.Exp(-dt * 12f);

        Separate(dt, others);
        boulders.Resolve(ref Position, Radius);
    }

    /// <summary>
    /// True if this should fire at the target now, and resets the cooldown when it is. Kept
    /// here rather than in the screen so the timing lives with the thing that owns it, but the
    /// projectile itself is the screen's to spawn.
    /// </summary>
    public bool WantsToFire(Vector2 target)
    {
        if (Stats.FireInterval <= 0f || Stun > 0f || _fireCooldown > 0f) return false;
        if ((target - Position).LengthSquared() > Stats.FireRange * Stats.FireRange) return false;

        _fireCooldown = Stats.FireInterval;
        return true;
    }

    /// <summary>
    /// Pushes apart from overlapping neighbours. Without it a pack converges to a single point
    /// and reads as one enemy — you cannot tell what you are fighting, and the sword appears to
    /// do nothing because it is killing them one at a time out of a stack.
    /// </summary>
    private void Separate(float dt, IReadOnlyList<Enemy> others)
    {
        const float strength = 60f;

        var push = Vector2.Zero;
        foreach (var other in others)
        {
            if (ReferenceEquals(other, this)) continue;
            float minimum = Radius + other.Radius;

            var away = Position - other.Position;
            float distance = away.Length();
            if (distance >= minimum) continue;

            push += distance > 0.001f
                ? away / distance * (1f - distance / minimum)
                // Exactly coincident: nudge by identity so the pair separates deterministically
                // rather than staying welded together.
                : new Vector2(Cell.X - other.Cell.X, Cell.Y - other.Cell.Y + 0.5f);
        }

        if (push != Vector2.Zero) Position += push * strength * dt;
    }

    /// <summary>Takes a sword hit from <paramref name="source"/>. Returns true if this killed
    /// it, so the caller can score it.</summary>
    public bool TakeHit(int damage, Vector2 source, int swingId)
    {
        Health -= damage;
        LastHitBySwing = swingId;
        Stun = GameConfig.EnemyStunTime;
        // Heavier things are shoved less, so a boss is not punted across the screen by a poke.
        _knockback = Combat.Away(source, Position) * (GameConfig.SwordKnockback / Stats.DrawScale);
        return IsDead;
    }
}
