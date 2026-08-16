using Game1.Core;
using Game1.Defs;
using Microsoft.Xna.Framework;

namespace Game1.Entities;

/// <summary>A spitter's shot. Travels in a straight line, dies on the player, on a boulder, or
/// when its life runs out — so nothing accumulates off screen.</summary>
public sealed class Projectile(Vector2 position, Vector2 velocity, int damage, float life = GameConfig.ShotLife)
{
    public Vector2 Position = position;
    public readonly int Damage = damage;

    private Vector2 _velocity = velocity;
    private float _life = life;

    /// <summary>Direction of travel in radians — for drawing an arrow pointing where it goes.</summary>
    public float Heading { get; } = MathF.Atan2(velocity.Y, velocity.X);

    public bool IsSpent { get; private set; }

    public void Update(float dt, BoulderField boulders)
    {
        Position += _velocity * dt;
        _life -= dt;

        // Rocks stop shots, which is what makes them cover rather than decoration.
        var probe = Position;
        if (_life <= 0f || boulders.Resolve(ref probe, GameConfig.ShotRadius)) IsSpent = true;
    }

    public void Consume() => IsSpent = true;
}

/// <summary>
/// A heart — or an item — on the ground. Dropped by a defeated enemy; walking over it either
/// heals (a heart, the default) or is added to the inventory (<paramref name="item"/> set).
/// One type for both, since they behave identically except for what touching them does.
/// </summary>
public sealed class Pickup(Vector2 position, ItemKind? item = null)
{
    public readonly Vector2 Position = position;
    public readonly ItemKind? Item = item;

    private float _life = GameConfig.PickupLife;

    public bool IsSpent { get; private set; }

    /// <summary>Fades over the last two seconds, so it is obvious one is about to go rather
    /// than it simply vanishing.</summary>
    public float Alpha => Math.Clamp(_life / 2f, 0f, 1f);

    public void Update(float dt)
    {
        _life -= dt;
        if (_life <= 0f) IsSpent = true;
    }

    public void Consume() => IsSpent = true;

    /// <summary>Bobs, so a dropped heart catches the eye in a crowded fight.</summary>
    public Vector2 DrawPosition(double worldTime)
        => Position + new Vector2(0f, MathF.Sin((float)worldTime * 4f + Position.X) * 1.5f);
}
