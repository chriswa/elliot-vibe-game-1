using Game1.Core;
using Game1.Defs;
using Game1.Entities;
using Microsoft.Xna.Framework;

namespace Game1.App;

/// <summary>
/// Headless checks over the parts of the game that have no business needing a GPU. No window,
/// no graphics device, so it runs anywhere — in CI, over SSH, or while the game is open.
///
///   GAME_SELFTEST=1 dotnet run
///
/// Returns a non-zero exit code if anything fails.
///
/// This is where invariants go. Anything the game relies on but does not check at runtime —
/// a layout two files compute independently, a generator that must be deterministic, a bound
/// on a tunable — belongs here, stated as a <see cref="Check"/> with the reason in the
/// method's doc comment. Grow it alongside the game; a check written when the invariant is
/// fresh in mind costs minutes, and one written after it broke costs an afternoon.
/// </summary>
public static class SelfTest
{
    private static int _failures;

    public static int Run()
    {
        Console.WriteLine("Game1 self-test");
        Console.WriteLine(new string('-', 68));

        AtlasLayoutIsConsistent();
        HashingIsDeterministicAndUniform();
        TileableNoiseActuallyWraps();
        ZoomStaysWithinItsBounds();
        TheSwordHitsWhatIsInFrontOfIt();
        EnemiesDieInAKnownNumberOfHits();
        InvulnerabilityCapsIncomingDamage();
        DeathIsReachableAndFinal();
        TheEnemyFieldIsDeterministicAndSpawnIsSafe();

        Console.WriteLine(new string('-', 68));
        Console.WriteLine(_failures == 0 ? "PASS" : $"FAIL ({_failures} failing checks)");
        return _failures == 0 ? 0 : 1;
    }

    private static void Check(bool condition, string label, string? detail = null)
    {
        if (condition)
        {
            Console.WriteLine($"  ok   {label}" + (detail is null ? "" : $"  [{detail}]"));
        }
        else
        {
            Console.WriteLine($"  FAIL {label}" + (detail is null ? "" : $"  [{detail}]"));
            _failures++;
        }
    }

    // -------------------------------------------------------------------------------------

    /// <summary>
    /// The atlas is addressed arithmetically from <see cref="Sprite"/> values, and the art
    /// generator and the renderer compute that arithmetic independently. If the enum ever
    /// stopped being contiguous from zero, every cell below the gap would silently shift and
    /// the game would draw the wrong sprites — with no error, just wrong pixels.
    /// </summary>
    private static void AtlasLayoutIsConsistent()
    {
        var values = Atlas.All;

        bool contiguous = true;
        for (int i = 0; i < values.Length; i++)
            if ((int)values[i] != i) contiguous = false;
        Check(contiguous, "sprite ids are contiguous from zero", $"{values.Length} sprites");

        Check((int)Sprite.White == 0, "the white cell is first",
            "tinted primitives in the world batch depend on it");

        // Every cell must land inside the sheet the generator sizes from the same numbers.
        var outside = values.Where(s =>
        {
            var (x, y, w, h) = Atlas.Rect(s);
            return x < 0 || y < 0 || x + w > Atlas.Width || y + h > Atlas.Height;
        }).ToList();
        Check(outside.Count == 0, "every sprite cell lies inside the sheet",
            outside.Count == 0 ? $"{Atlas.Width}x{Atlas.Height} px" : string.Join(", ", outside));

        // Two sprites sharing a cell would each draw the other's art.
        int distinct = values.Select(s => (Atlas.Column(s), Atlas.Row(s))).Distinct().Count();
        Check(distinct == values.Length, "no two sprites share a cell",
            $"{distinct} distinct of {values.Length}");
    }

    /// <summary>
    /// Everything procedural is meant to be a pure function of position, so that generation
    /// order never matters. Cheap to check and easy to break the moment someone reaches for
    /// <c>Random</c>.
    /// </summary>
    private static void HashingIsDeterministicAndUniform()
    {
        bool stable = true;
        for (int y = -20; y < 20 && stable; y++)
            for (int x = -20; x < 20; x++)
                if (Hash.U32(x, y, 1337) != Hash.U32(x, y, 1337)) { stable = false; break; }
        Check(stable, "hashing the same position twice gives the same value");

        Check(Hash.U32(3, 7, 1) != Hash.U32(3, 7, 2), "the seed changes the field");
        Check(Hash.U32(3, 7, 1) != Hash.U32(7, 3, 1), "x and y are not interchangeable",
            "a symmetric hash mirrors the world along the diagonal");

        // A crude uniformity check: bucket a large sample and require every bucket within
        // 10% of even. Enough to catch a hash that clumps, which shows up as visible
        // structure in anything built on it.
        const int buckets = 16, side = 200;
        var counts = new int[buckets];
        for (int y = 0; y < side; y++)
            for (int x = 0; x < side; x++)
                counts[(int)(Hash.Float01(x, y, 99) * buckets) % buckets]++;

        int expected = side * side / buckets;
        int worst = counts.Max(c => Math.Abs(c - expected));
        Check(worst < expected * 0.1, "hash output is roughly uniform",
            $"worst bucket off by {worst} of {expected}");

        bool inRange = true;
        for (int i = 0; i < 10000; i++)
        {
            float v = Hash.Float01(i, i * 3, 5);
            if (v < 0f || v >= 1f) { inRange = false; break; }
        }
        Check(inRange, "Float01 stays in [0, 1)");
    }

    /// <summary>
    /// Generated art relies on noise with a positive period being exactly tileable — a field
    /// that does not wrap puts a seam through every repeat of the sprite it textures. Checked
    /// exactly rather than approximately, because the failure is a hard line, not a blur.
    /// </summary>
    private static void TileableNoiseActuallyWraps()
    {
        const int period = 16;
        float worst = 0f;
        for (int i = 0; i < period * 4; i++)
        {
            float t = i * 0.25f;
            worst = MathF.Max(worst, MathF.Abs(
                Noise.Value(t, 3f, period, 7) - Noise.Value(t + period, 3f, period, 7)));
            worst = MathF.Max(worst, MathF.Abs(
                Noise.Value(3f, t, period, 7) - Noise.Value(3f, t + period, period, 7)));
        }
        Check(worst < 1e-5f, "periodic value noise wraps on both axes", $"worst delta {worst:E1}");

        float worstFbm = 0f;
        for (int i = 0; i < period * 4; i++)
        {
            float t = i * 0.25f;
            worstFbm = MathF.Max(worstFbm, MathF.Abs(
                Noise.Fbm(t, 3f, 4, period, 7) - Noise.Fbm(t + period, 3f, 4, period, 7)));
        }
        Check(worstFbm < 1e-5f, "fbm stays tileable across its octaves", $"worst delta {worstFbm:E1}");

        // period = 0 means unbounded; if it wrapped, the world would repeat.
        Check(Noise.Value(1f, 1f, 0, 7) != Noise.Value(1f + period, 1f, 0, 7),
            "period 0 gives an unbounded field");
    }

    /// <summary>
    /// The camera clamps zoom at both ends and the config declares the same bounds. They are
    /// separate statements of one fact, so they are checked against each other.
    /// </summary>
    private static void ZoomStaysWithinItsBounds()
    {
        var camera = new Render.Camera();

        for (int i = 0; i < 600; i++) camera.AdjustZoom(-1f, 1f / 60f);
        Check(camera.Zoom >= GameConfig.MinZoom - 1e-4f && camera.Zoom <= GameConfig.Zoom,
            "zooming all the way out stops at the floor", $"{camera.ZoomFraction:P1}");

        for (int i = 0; i < 600; i++) camera.AdjustZoom(1f, 1f / 60f);
        Check(Math.Abs(camera.Zoom - GameConfig.Zoom) < 1e-4f,
            "zooming back in returns to exactly 100%", $"{camera.ZoomFraction:P4}");
        Check(!camera.IsZoomedOut, "and reads as the normal playing view");

        // The visible rectangle is what culling is built on; it must track the zoom.
        camera.SetZoomFraction(0.5f);
        camera.SnapTo(new Microsoft.Xna.Framework.Vector2(100f, 100f));
        var v = camera.Visible;
        Check(Math.Abs(v.X + v.Width / 2f - 100f) < 0.01f
            && Math.Abs(v.Y + v.Height / 2f - 100f) < 0.01f,
            "the visible rect is centred on the camera", $"{v.Width:F0}x{v.Height:F0} world units");
        Check(v.Contains(new Microsoft.Xna.Framework.Vector2(100f, 100f)),
            "and contains the point it follows");
    }

    /// <summary>
    /// The sword's arc is the rule players argue with, so it is pinned down here rather than
    /// left to be discovered in a fight. Reach, the cone, and the fact that a swing never
    /// reaches behind you — a sword that hits backwards makes facing meaningless.
    /// </summary>
    private static void TheSwordHitsWhatIsInFrontOfIt()
    {
        var me = Vector2.Zero;
        var down = new Vector2(0f, 1f);
        const float r = GameConfig.EnemyRadius;

        Check(Combat.InSwordArc(me, down, new Vector2(0f, GameConfig.SwordReach - 2f), r),
            "a swing hits something directly in front", $"reach {GameConfig.SwordReach}");

        Check(!Combat.InSwordArc(me, down, new Vector2(0f, -GameConfig.SwordReach + 2f), r),
            "a swing never reaches behind you");

        Check(!Combat.InSwordArc(me, down, new Vector2(0f, GameConfig.SwordReach + r + 6f), r),
            "and stops at its reach");

        // The arc must be forgiving to the side but not a full circle, or facing stops
        // mattering. Sampled around the ring at a fixed distance.
        int hits = 0;
        const int samples = 72;
        for (int i = 0; i < samples; i++)
        {
            float a = i / (float)samples * MathF.Tau;
            var at = new Vector2(MathF.Cos(a), MathF.Sin(a)) * (GameConfig.SwordReach - 4f);
            if (Combat.InSwordArc(me, down, at, r)) hits++;
        }
        float covered = hits / (float)samples;
        Check(covered is > 0.25f and < 0.75f, "the arc is a cone, not a circle",
            $"{covered:P0} of directions covered");

        // Zero facing must not produce NaN — a stationary player can still swing.
        Check(Combat.InSwordArc(me, Vector2.Zero, new Vector2(0f, 10f), r),
            "a player who has never moved still swings somewhere", "facing falls back to down");

        Check(GameConfig.SwingActiveTime < GameConfig.SwingTime
            && GameConfig.SwingTime < GameConfig.SwingCooldown,
            "the blade goes live, follows through, then recovers",
            $"{GameConfig.SwingActiveTime}s < {GameConfig.SwingTime}s < {GameConfig.SwingCooldown}s");

        Check(Enemies.Of(EnemyKind.BlueSlime).Speed < GameConfig.PlayerSpeed,
            "enemies are slower than the player", "running away has to work");
    }

    /// <summary>
    /// Two hits to kill is a design decision, so it is stated once here — and the swing id is
    /// what stops one swing landing on every frame its blade is live. Get that wrong and an
    /// enemy dies the instant it is touched, which looks identical to it working.
    /// </summary>
    private static void EnemiesDieInAKnownNumberOfHits()
    {
        var stats = Enemies.Of(EnemyKind.Skull);
        var enemy = new Enemy(stats, new Vector2(20f, 0f), (0, 0));

        int hits = 0;
        for (int swing = 1; swing <= 10 && !enemy.IsDead; swing++)
        {
            enemy.TakeHit(GameConfig.SwordDamage, Vector2.Zero, swing);
            hits++;
        }

        Check(enemy.IsDead && hits == stats.Health,
            $"an enemy dies in exactly {stats.Health} hits", $"took {hits}");

        // One swing, many frames: the second frame must be refused by the caller's id check.
        var tough = new Enemy(stats, new Vector2(20f, 0f), (1, 1));
        tough.TakeHit(GameConfig.SwordDamage, Vector2.Zero, swingId: 7);
        Check(tough.LastHitBySwing == 7, "an enemy records the swing that hit it",
            "PlayingScreen.ResolveSword skips a repeat of the same id");
        Check(!tough.IsDead, "so one swing cannot kill it on its own");
    }

    /// <summary>
    /// Damage is capped by time, not by how many enemies happen to touch you on one frame.
    /// Without the invulnerability window a crowd removes the whole health bar in under a
    /// second, and the game is unplayable in a way that looks like bad luck.
    /// </summary>
    private static void InvulnerabilityCapsIncomingDamage()
    {
        var player = new Player(Vector2.Zero);
        var noRocks = new BoulderField(0, Vector2.Zero, new TownField(0, Vector2.Zero));
        Check(player.Quarters == GameConfig.PlayerMaxQuarters, "a run starts on full health",
            $"{player.Quarters} quarter hearts");

        // Five enemies all touching, on the same frame.
        int landed = 0;
        for (int i = 0; i < 5; i++)
            if (player.TryHit(1, new Vector2(i, 1f))) landed++;

        Check(landed == 1 && player.Quarters == GameConfig.PlayerMaxQuarters - GameConfig.QuartersPerHeart,
            "a crowd costs one heart, not one per enemy", $"{landed} of 5 landed");

        // And nothing lands again until the window has run out.
        var input = new InputState();   // never updated: every key reads as up
        int during = 0;
        for (float t = 0f; t < GameConfig.InvulnerableTime - 0.05f; t += 1f / 60f)
        {
            player.Update(1f / 60f, input, 1f, noRocks);
            if (player.TryHit(1, new Vector2(0f, 1f))) during++;
        }
        Check(during == 0, "and nothing lands while the window runs",
            $"{GameConfig.InvulnerableTime}s of grace");

        for (float t = 0f; t < 0.2f; t += 1f / 60f) player.Update(1f / 60f, input, 1f, noRocks);
        Check(player.TryHit(1, new Vector2(0f, 1f)),
            "once it expires, hits land again");
    }

    /// <summary>
    /// The losing condition, end to end: enough hits reach zero, zero means not alive, and a
    /// dead player cannot be hit further — which is what stops the game over screen reporting
    /// a negative health or being reached twice.
    /// </summary>
    private static void DeathIsReachableAndFinal()
    {
        var player = new Player(Vector2.Zero);
        var input = new InputState();
        var noRocks = new BoulderField(0, Vector2.Zero, new TownField(0, Vector2.Zero));

        int hits = 0;
        for (int i = 0; i < 100 && player.IsAlive; i++)
        {
            if (player.TryHit(1, new Vector2(0f, 1f))) hits++;
            for (float t = 0f; t < GameConfig.InvulnerableTime + 0.05f; t += 1f / 60f)
                player.Update(1f / 60f, input, 1f, noRocks);
        }

        Check(!player.IsAlive && player.Quarters == 0,
            "enough hits end the run", $"{hits} hits to lose {GameConfig.PlayerMaxHealth} hearts");

        Check(!player.TryHit(1, new Vector2(0f, 1f)),
            "a dead player takes no further damage");
        Check(player.Quarters == 0, "and health never goes below zero", $"{player.Quarters}");

        Check(GameConfig.DeathPause > 0f, "the world runs on briefly before the game over screen",
            $"{GameConfig.DeathPause}s");
    }

    /// <summary>
    /// Enemy placement is a pure function of lattice cell and seed, so the same seed always
    /// gives the same fight and a screenshot is reproducible. Also checks the safe zone: an
    /// enemy on top of the spawn point costs a heart before the player has hold of anything.
    /// </summary>
    private static void TheEnemyFieldIsDeterministicAndSpawnIsSafe()
    {
        var spawn = new Vector2(8f, 8f);
        var rules = Difficulties.Of(Difficulty.Normal);
        var a = new EnemyField(1337, spawn, rules, new TownField(1337, Vector2.Zero));
        var b = new EnemyField(1337, spawn, rules, new TownField(1337, Vector2.Zero));
        var other = new EnemyField(99, spawn, rules, new TownField(99, Vector2.Zero));

        int occupied = 0, differs = 0, mismatched = 0;
        for (int y = -12; y <= 12; y++)
            for (int x = -12; x <= 12; x++)
            {
                var cell = (x, y);
                if (a.HasEnemy(cell) != b.HasEnemy(cell) || a.Home(cell) != b.Home(cell)) mismatched++;
                if (a.HasEnemy(cell)) occupied++;
                if (a.HasEnemy(cell) != other.HasEnemy(cell)) differs++;
            }

        Check(mismatched == 0, "the same seed gives the same enemies", "625 cells compared");
        Check(differs > 0, "a different seed gives a different fight", $"{differs} cells differ");

        float density = occupied / 625f;
        Check(MathF.Abs(density - GameConfig.EnemyDensity) < 0.08f,
            "roughly the configured share of cells is occupied",
            $"{density:P0} against {GameConfig.EnemyDensity:P0}");

        float safe = GameConfig.EnemySafeTiles * GameConfig.TileSize;
        var intruders = new List<(int, int)>();
        for (int y = -4; y <= 4; y++)
            for (int x = -4; x <= 4; x++)
                if (a.HasEnemy((x, y)) && (a.Home((x, y)) - spawn).Length() <= safe)
                    intruders.Add((x, y));

        Check(intruders.Count == 0, "nothing spawns inside the safe radius around spawn",
            $"{GameConfig.EnemySafeTiles} tiles clear");

        // Homes must land inside their own cell, or the lattice stops bounding anything and
        // the activation scan can miss an enemy entirely.
        const float cellSize = GameConfig.EnemyLatticeTiles * GameConfig.TileSize;
        bool inside = true;
        for (int y = -6; y <= 6 && inside; y++)
            for (int x = -6; x <= 6; x++)
            {
                var home = a.Home((x, y));
                if (home.X < x * cellSize || home.X >= (x + 1) * cellSize
                    || home.Y < y * cellSize || home.Y >= (y + 1) * cellSize) { inside = false; break; }
            }
        Check(inside, "every enemy starts inside its own lattice cell", $"{cellSize} world units");

        Check(GameConfig.EnemyActivateRadius < GameConfig.EnemyForgetRadius,
            "enemies are forgotten further out than they are woken",
            "otherwise they flicker in and out on the boundary");
    }
}
