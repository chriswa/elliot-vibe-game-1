using Game1.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Game1.Entities;

/// <summary>
/// The one the camera follows: walks, swings a sword, and has hearts to lose.
///
/// Position is the CENTRE, in world units, and movement is normalised so diagonals are not
/// faster than the axes.
/// </summary>
public sealed class Player(Vector2 position)
{
    public Vector2 Position = position;

    /// <summary>Unit vector the sword swings along. Kept from the last direction moved rather
    /// than zeroed on release, so a player who stops still faces somewhere.</summary>
    public Vector2 Facing = new(0f, 1f);

    /// <summary>Health in QUARTER hearts — mushrooms move it a quarter at a time, so quarters
    /// are the unit the simulation counts in. Whole hearts exist only in the HUD.</summary>
    public int Quarters { get; private set; } = GameConfig.PlayerMaxQuarters;

    /// <summary>Extra maximum from a braised dew cap or a mushroom pie. Permanent until a hit
    /// burns it down — see <see cref="TryHit"/> — never on a timer.</summary>
    public int BonusQuarters { get; private set; }

    /// <summary>Forced down to <see cref="GameConfig.SheepQuarters"/> while transformed — see
    /// <see cref="TurnIntoSheep"/> — which is what makes a sheep fragile: the real maximum, and
    /// any active bonus, are only suspended, not lost.</summary>
    public int MaxQuarters => IsSheep ? GameConfig.SheepQuarters : GameConfig.PlayerMaxQuarters + BonusQuarters;

    /// <summary>Whole hearts the bar is drawn with, rounded up so a bonus quarter shows.</summary>
    public int MaxHearts =>
        (MaxQuarters + GameConfig.QuartersPerHeart - 1) / GameConfig.QuartersPerHeart;

    public bool IsAlive => Quarters > 0;

    /// <summary>Seconds of invulnerability left. Drives the flicker as well as the rule.</summary>
    public float Invulnerable { get; private set; }

    /// <summary>Seconds since the current swing began; past <see cref="GameConfig.SwingTime"/>
    /// there is no swing. Starts "long finished" so the first attack is not on cooldown.</summary>
    public float SwingElapsed { get; private set; } = float.MaxValue;

    /// <summary>Counts swings. An enemy records the id of the swing that hit it, which is what
    /// stops one swing damaging the same enemy on every frame the blade is out.</summary>
    public int SwingId { get; private set; }

    /// <summary>Arrows left. Spent by shooting, refilled only by defeating things — so the bow
    /// is what the sword pays for, not an alternative to using it.</summary>
    public int Arrows { get; private set; } = GameConfig.StartingArrows;

    /// <summary>Set on the frame an arrow should be loosed; the screen spawns it and clears
    /// this. Player owns the ammo and the timing, the world owns the projectile.</summary>
    public bool ArrowQueued { get; private set; }

    private float _bowElapsed = float.MaxValue;
    private Vector2 _knockback;

    private float _sheepTime;

    /// <summary>Real health, stashed the moment the transformation starts so it can be restored
    /// afterward — the sheep's fragility is borrowed against it, not a loss of it.</summary>
    private int _preSheepQuarters;

    public bool IsSheep => _sheepTime > 0f;

    /// <summary>True while the bow should be drawn on screen.</summary>
    public bool IsDrawingBow => _bowElapsed < GameConfig.BowRecovery;

    public bool IsSwinging => SwingElapsed < GameConfig.SwingTime;

    /// <summary>True only during the early part of the swing — see SwingActiveTime.</summary>
    public bool SwordIsLive => SwingElapsed < GameConfig.SwingActiveTime;

    /// <summary>0 at the start of the swing, 1 at the end. For drawing the arc.</summary>
    public float SwingProgress => Math.Clamp(SwingElapsed / GameConfig.SwingTime, 0f, 1f);

    public int TileX => (int)MathF.Floor(Position.X / GameConfig.TileSize);
    public int TileY => (int)MathF.Floor(Position.Y / GameConfig.TileSize);

    /// <summary>
    /// <paramref name="zoomFraction"/> scales speed by 1/zoom while the debug zoom is pulled
    /// back, so apparent speed on screen stays constant however far out you are. Without it,
    /// flying around a zoomed-out view is unusably slow.
    /// </summary>
    public void Update(float dt, InputState input, float zoomFraction, BoulderField boulders)
    {
        SwingElapsed += dt;
        Invulnerable = MathF.Max(0f, Invulnerable - dt);
        TickSheep(dt);

        var move = Vector2.Zero;
        if (input.Down(Keys.W) || input.Down(Keys.Up)) move.Y -= 1f;
        if (input.Down(Keys.S) || input.Down(Keys.Down)) move.Y += 1f;
        if (input.Down(Keys.A) || input.Down(Keys.Left)) move.X -= 1f;
        if (input.Down(Keys.D) || input.Down(Keys.Right)) move.X += 1f;

        if (move != Vector2.Zero)
        {
            move.Normalize();
            Facing = move;

            // Swinging roots you. It is the whole cost of attacking — without it the right
            // play is to walk into a crowd holding the attack key.
            if (!IsSwinging)
            {
                float speed = GameConfig.PlayerSpeed / MathF.Max(zoomFraction, 0.01f);
                Position += move * speed * dt;
            }
        }

        // Knockback applies whatever else is going on, so a hit always breaks contact.
        Position += _knockback * dt;
        _knockback *= MathF.Exp(-dt * 9f);

        // Last, so it has the final say — being shoved into a rock must not put you inside it.
        boulders.Resolve(ref Position, GameConfig.PlayerRadius);

        // S is "move down", so the attack lives on Space (or J).
        if ((input.Pressed(Keys.Space) || input.Pressed(Keys.J))
            && SwingElapsed >= GameConfig.SwingCooldown)
        {
            SwingElapsed = 0f;
            SwingId++;
        }

        // Hold R to keep loosing arrows. Held rather than tapped because the limit is meant to
        // be the quiver, not how fast you can press a key.
        _bowElapsed += dt;
        if (input.Down(Keys.R) && Arrows > 0 && !IsSwinging
            && _bowElapsed >= GameConfig.BowCooldown)
        {
            _bowElapsed = 0f;
            Arrows--;
            ArrowQueued = true;
        }
    }

    /// <summary>Called by the screen once it has spawned the arrow.</summary>
    public void ClearArrow() => ArrowQueued = false;

    public void AddArrows(int count)
        => Arrows = Math.Min(GameConfig.MaxArrows, Arrows + Math.Max(0, count));

    /// <summary>
    /// Takes a hit from something at <paramref name="source"/>. Returns false and does nothing
    /// while invulnerable — which is what makes damage a function of time in contact rather
    /// than of how many enemies happen to be touching you on one frame.
    /// </summary>
    /// <param name="damage">In whole hearts, as the enemy tables state it.</param>
    public bool TryHit(int damage, Vector2 source)
    {
        if (Invulnerable > 0f || !IsAlive) return false;

        int amount = damage * GameConfig.QuartersPerHeart;

        // Damage burns bonus max first, permanently — a bonus quarter a hit takes never comes
        // back, unlike ordinary health. It has no clock of its own; only getting hit spends it.
        BonusQuarters = Math.Max(0, BonusQuarters - amount);

        Quarters = Math.Max(0, Quarters - amount);
        Invulnerable = GameConfig.InvulnerableTime;
        _knockback = Combat.Away(source, Position) * GameConfig.HitKnockback;
        return true;
    }

    /// <summary>An unconditional death — no invulnerability check, no knockback, nothing to
    /// resist. Eating something fatal is not damage that can be mitigated; it is just the end.</summary>
    public void Kill() => Quarters = 0;

    /// <summary>Gives health back, capped at the maximum. Returns false if already full, so the
    /// caller can leave the pickup on the ground rather than wasting it.</summary>
    public bool TryHeal(int quarters = GameConfig.QuartersPerHeart)
    {
        if (Quarters >= MaxQuarters || !IsAlive || quarters <= 0) return false;
        Quarters = Math.Min(MaxQuarters, Quarters + quarters);
        return true;
    }

    /// <summary>
    /// Raises the maximum, permanently — until damage burns it back down; see
    /// <see cref="TryHit"/>. No clock: stacking two bonuses just adds them.
    ///
    /// The new quarters arrive FULL — an empty extra heart would be a bar that got longer while
    /// leaving you no better off, which is not what the mushroom is for.
    /// </summary>
    public void AddBonusMax(int quarters)
    {
        if (quarters <= 0 || !IsAlive) return;

        BonusQuarters += quarters;
        Quarters += quarters;
    }

    /// <summary>
    /// A guard's touch. Refreshing while already a sheep just holds the timer at
    /// <paramref name="seconds"/> rather than stacking it, so standing in contact does not
    /// extend the curse beyond "3 seconds since you last touched one" — but it does not shrink
    /// it either, which is what keeps a guard from being something you can shrug off by leaving
    /// early.
    /// </summary>
    public void TurnIntoSheep(float seconds)
    {
        if (!IsAlive) return;

        if (!IsSheep)
        {
            _preSheepQuarters = Quarters;
            Quarters = Math.Min(Quarters, GameConfig.SheepQuarters);
        }

        _sheepTime = MathF.Max(_sheepTime, seconds);
    }

    /// <summary>Counts the transformation down and restores real health when it lapses — but
    /// only if the sheep survived; a sheep that dies stays dead exactly like anything else.</summary>
    private void TickSheep(float dt)
    {
        if (_sheepTime <= 0f) return;

        _sheepTime -= dt;
        if (_sheepTime > 0f || !IsAlive) return;

        Quarters = _preSheepQuarters;
    }

    /// <summary>Flicker while invulnerable, so the state is visible rather than merely felt.
    /// Solid once it runs out.</summary>
    public bool IsVisibleThisFrame(double worldTime)
        => Invulnerable <= 0f || (int)(worldTime * 20.0) % 2 == 0;
}
