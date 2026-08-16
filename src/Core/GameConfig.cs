using Game1.Defs;

namespace Game1.Core;

/// <summary>
/// Global tunables.
///
/// Two coordinate systems are in play and it is worth being precise about them:
///   WORLD UNITS   — the same scale the art is authored at, so one tile is
///                   <see cref="TileSize"/> = 16 world units. All simulation (positions,
///                   speeds, radii, collision) is in world units.
///   SCREEN PIXELS — world units multiplied by <see cref="Zoom"/>, applied once by the
///                   camera matrix at draw time. Nothing in the simulation knows about it.
/// </summary>
public static class GameConfig
{
    // Deliberately under 1920x1080 so it stays windowed on a typical laptop.
    public const int Width = 1280;
    public const int Height = 720;

    /// <summary>Screen pixels per world unit. A whole number so point sampling stays crisp.
    /// Also the maximum the debug zoom may reach — this is "100%".</summary>
    public const int Zoom = 3;

    /// <summary>Furthest the debug zoom may pull back, as a fraction of <see cref="Zoom"/>.</summary>
    public const float MinZoomFraction = 0.05f;

    public const float MinZoom = Zoom * MinZoomFraction;

    /// <summary>At or above this zoom fraction the view is the normal playing one; below it
    /// the debug zoom is active. The slack is for float drift — zooming back in clamps to
    /// exactly 1, but nothing should depend on hitting it to the last bit.</summary>
    public const float NormalZoomFraction = 0.999f;

    public const int TileSize = Atlas.Cell;          // 16 world units
    public const int TilePixels = TileSize * Zoom;   // 48 screen pixels

    /// <summary>Player speed in world units per second (~4.4 tiles/sec).</summary>
    public const float PlayerSpeed = 70f;

    /// <summary>Player collision radius in world units.</summary>
    public const float PlayerRadius = 5f;

    // ---- health -------------------------------------------------------------------------

    /// <summary>Health is counted in QUARTER hearts everywhere in the simulation, because
    /// mushrooms move it a quarter at a time. Whole hearts exist only in the HUD and in the
    /// damage numbers on Defs/EnemyKind.cs.</summary>
    public const int QuartersPerHeart = 4;

    public const int PlayerMaxHealth = 5;

    public const int PlayerMaxQuarters = PlayerMaxHealth * QuartersPerHeart;

    /// <summary>Seconds of invulnerability after taking a hit. This — not the enemy's attack
    /// rate — is what caps incoming damage, so standing in a crowd costs one heart per second
    /// rather than one per enemy per frame. The player flickers while it runs.</summary>
    public const float InvulnerableTime = 1.1f;

    /// <summary>How far a hit shoves the player, in world units per second, decaying. Enough
    /// to break contact, so a hit gives you a chance to get out rather than locking you in.</summary>
    public const float HitKnockback = 150f;

    // ---- the sword ----------------------------------------------------------------------

    /// <summary>Seconds the swing animation lasts.</summary>
    public const float SwingTime = 0.26f;

    /// <summary>Seconds from the start of the swing during which the blade can connect. Less
    /// than <see cref="SwingTime"/>, so the sword lands early and the rest is follow-through
    /// — a swing that hurts for its whole animation feels mushy.</summary>
    public const float SwingActiveTime = 0.16f;

    /// <summary>Seconds between swings, measured from the start of one to the next.</summary>
    public const float SwingCooldown = 0.38f;

    /// <summary>How far the blade reaches from the player's centre, in world units.</summary>
    public const float SwordReach = 27f;

    /// <summary>Half the width of the arc the blade covers, in radians. A cone rather than a
    /// point, so hitting something roughly in front of you does not demand precision.</summary>
    public const float SwordArcHalf = 65f * MathF.PI / 180f;

    public const int SwordDamage = 1;

    public const float SwordKnockback = 190f;

    // ---- the bow ------------------------------------------------------------------------

    /// <summary>Arrows you start a run with. Enough to matter, not enough to lean on.</summary>
    public const int StartingArrows = 12;

    public const int MaxArrows = 60;

    /// <summary>Seconds between arrows while R is held.</summary>
    public const float BowCooldown = 0.3f;

    /// <summary>Seconds the bow stays drawn on screen after a shot. Purely visual.</summary>
    public const float BowRecovery = 0.18f;

    public const float ArrowSpeed = 250f;
    public const int ArrowDamage = 1;
    public const float ArrowRadius = 3.5f;
    public const float ArrowLife = 1.6f;

    // ---- enemies ------------------------------------------------------------------------

    // Per-kind health, speed, damage and radius live in Defs/EnemyKind.cs; difficulty scales
    // them in Defs/Difficulty.cs. Only what every kind shares is here.

    /// <summary>Radius used for hit tests before a kind is known — the self-test and the
    /// sword's reach maths. Real enemies use their own.</summary>
    public const float EnemyRadius = 6f;

    /// <summary>Seconds an enemy is stunned after being hit, and how fast its knockback decays.</summary>
    public const float EnemyStunTime = 0.22f;

    /// <summary>Side of one spawn lattice cell, in tiles. See <c>EnemyField</c>.</summary>
    public const int EnemyLatticeTiles = 6;

    /// <summary>
    /// Fraction of lattice cells holding an enemy.
    ///
    /// Tuned against <c>GAME_SOAK=1</c> rather than guessed. It interacts with
    /// <see cref="EnemyActivateRadius"/>, because everything woken converges and nothing ever
    /// loses interest: the count that matters is not the density but the number of cells
    /// inside the activation disc, which is why halving the density alone barely moved the
    /// survival time.
    /// </summary>
    public const float EnemyDensity = 0.09f;

    /// <summary>No enemy spawns within this many tiles of where the player starts, so the
    /// first second of a run is never lost before you have hold of the controls.</summary>
    public const float EnemySafeTiles = 7f;

    /// <summary>Enemies come alive inside this radius (world units) and are forgotten outside
    /// <see cref="EnemyForgetRadius"/>. The first is comfortably beyond the ~245-unit
    /// half-diagonal of the normal view, so nothing is ever seen to pop into existence.</summary>
    public const float EnemyActivateRadius = 330f;

    public const float EnemyForgetRadius = 700f;

    /// <summary>Seconds the world keeps running after the last heart goes, before the game
    /// over screen takes over — long enough to see what killed you.</summary>
    public const float DeathPause = 0.9f;

    // ---- bosses ---------------------------------------------------------------------------

    // Which kills summon which boss, and how many it takes, live in Defs/EnemyKind.cs (Bosses).

    /// <summary>How far away it arrives — just off screen, so it is seen coming rather than
    /// appearing on top of you.</summary>
    public const float BossSpawnDistance = 300f;

    /// <summary>Seconds the arrival banner stays up.</summary>
    public const float BannerTime = 2.6f;

    // ---- mushrooms ------------------------------------------------------------------------

    public const int MushroomLatticeTiles = 5;
    public const float MushroomDensity = 0.34f;

    /// <summary>Mushrooms are picked up by walking near them, like hearts.</summary>
    public const float MushroomPickupRadius = 12f;

    /// <summary>Seconds a cook takes. Long enough to be a decision made before a fight rather
    /// than during one.</summary>
    public const float CookTime = 1.4f;

    // ---- towns ----------------------------------------------------------------------------

    /// <summary>Side of one town lattice cell, in tiles — far larger than the enemy lattice,
    /// since towns are landmarks, not something you pass every few steps.</summary>
    public const int TownLatticeTiles = 90;

    public const float TownDensity = 0.22f;

    /// <summary>Radius around a town centre where no ordinary enemy spawns. A town's whole
    /// point is somewhere you are not fighting the wild things — see EnemyField.</summary>
    public const float TownPeaceRadius = 190f;

    public const int HousesPerTown = 5;

    /// <summary>Distance from the town centre the houses sit at.</summary>
    public const float TownHouseRingRadius = 130f;

    /// <summary>How close a house eater must get to be considered "inside" a house, and the
    /// footprint used to draw one.</summary>
    public const float HouseRadius = 16f;

    public const float HouseDrawScale = 2.4f;

    // ---- house interiors --------------------------------------------------------------------

    /// <summary>How close the player must walk to a house — broken or not — to step inside.
    /// Bigger than <see cref="HouseRadius"/> because the house is drawn at
    /// <see cref="HouseDrawScale"/>; this should match what it looks like, not its hitbox.</summary>
    public const float HouseEnterRadius = 26f;

    /// <summary>Side length of the room you find inside — a fixed, self-contained space,
    /// nothing to do with a house's size outdoors.</summary>
    public const float HouseInteriorSize = 140f;

    public const float HouseWallThickness = 10f;

    /// <summary>Width of the gap in the bottom wall that steps you back outside.</summary>
    public const float HouseDoorWidth = 30f;

    /// <summary>Density of house eaters within a town's peace radius. A separate, calmer knob
    /// from <see cref="EnemyDensity"/> — a town should never feel like the wild.</summary>
    public const float TownEnemyDensity = 0.10f;

    /// <summary>Seconds between reinforcements a broken house calls in. Ongoing pressure to go
    /// deal with it, not a one-off nuisance.</summary>
    public const float BrokenHouseSpawnInterval = 7f;

    /// <summary>How close you must stand to a town's cook pot to use it.</summary>
    public const float CookPotUseRadius = 28f;

    // ---- campfires ------------------------------------------------------------------------

    /// <summary>Chance a town (other than the first) has a campfire. Rolled per town, so it is
    /// fixed the moment the town exists, not something that can regenerate if you leave and
    /// come back.</summary>
    public const float CampfireChance = 0.4f;

    /// <summary>How far a campfire sits from the town centre, opposite the cook pot.</summary>
    public const float CampfireOffset = 26f;

    /// <summary>Seconds a roast over a campfire takes. Same pace as a pot; two different fires,
    /// not two different rhythms.</summary>
    public const float RoastTime = CookTime;

    /// <summary>How close you must stand to a campfire to use it.</summary>
    public const float CampfireUseRadius = CookPotUseRadius;

    // ---- guards ---------------------------------------------------------------------------

    /// <summary>Radius of the guard ring around a town, from its centre. Bigger than
    /// <see cref="TownHouseRingRadius"/> so guards patrol outside the houses, not among them.</summary>
    public const float TownGuardRingRadius = 170f;

    /// <summary>
    /// How many guards stand in the ring. Chosen together with <see cref="GuardRadius"/> so
    /// consecutive guards' circles overlap and there is no gap — the chord between neighbours
    /// (2 * R * sin(pi/N)) works out under 2 * GuardRadius. <c>TownField.TouchesGuardRing</c>
    /// exploits that: rather than testing 60 individual guards, it treats the ring as a solid
    /// band and tests distance from the centre once.
    /// </summary>
    public const int GuardsPerTown = 60;

    public const float GuardRadius = 10f;

    /// <summary>Seconds a guard's touch turns the player into a sheep for.</summary>
    public const float SheepDuration = 3f;

    /// <summary>A sheep's health, in quarters — one quarter heart, so almost anything that
    /// touches you while transformed is lethal. See Player.TurnIntoSheep.</summary>
    public const int SheepQuarters = 1;

    // ---- villagers ------------------------------------------------------------------------

    /// <summary>How far in front of their house a town's villager's wander is centred.</summary>
    public const float VillagerOffset = 14f;

    /// <summary>How far a villager strays from that spot while wandering.</summary>
    public const float VillagerWanderRadius = 22f;

    /// <summary>Pace of the wander cycle. Deliberately slower than a house eater's real walking
    /// speed — chasing you at full speed would give an impostor away as surely as standing
    /// still would give a real villager away.</summary>
    public const float VillagerWanderSpeed = 0.4f;

    public const float TalkRadius = 20f;

    // ---- cooking --------------------------------------------------------------------------

    /// <summary>Chance any cook turns out a mushroom pie instead of the mushroom's usual
    /// result — a rare, better outcome from the same pot, rolled per cook rather than tied to
    /// a raw kind. See PlayingScreen.UpdateForaging.</summary>
    public const float MushroomPieChance = 0.01f;

    // ---- roads ----------------------------------------------------------------------------

    /// <summary>How many town lattice cells out a town looks for its nearest neighbour to draw
    /// a road to — and how far out from the camera a town is considered for one at all. The two
    /// have to match: a road's midpoint can be this far from its nearer endpoint, so scanning
    /// any less than this around the camera could miss a road passing right through it.</summary>
    public const int RoadSearchCells = 4;

    /// <summary>World units between road stamps. Small enough that consecutive stamps overlap
    /// into a continuous strip rather than a dotted line.</summary>
    public const float RoadStepSize = 10f;

    /// <summary>Side of one road stamp, in world units.</summary>
    public const float RoadWidth = 14f;

    // ---- boulders -----------------------------------------------------------------------

    public const int BoulderLatticeTiles = 4;
    public const float BoulderDensity = 0.3f;
    public const float BoulderRadius = 7f;

    /// <summary>Boulders are cleared from a wider circle than enemies, so a run never opens
    /// wedged between two of them.</summary>
    public const float BoulderSafeTiles = 4f;

    // ---- heart drops --------------------------------------------------------------------

    /// <summary>Chance a defeated enemy leaves a heart. Rolled from the enemy's lattice cell,
    /// not a live RNG, so the same fight always drops the same hearts.</summary>
    public const float HeartDropChance = 0.22f;

    /// <summary>How close you must get to pick one up, in world units.</summary>
    public const float PickupRadius = 11f;

    /// <summary>Seconds a dropped heart lasts before fading. Long enough to finish the fight
    /// you dropped it in, short enough that you cannot bank them.</summary>
    public const float PickupLife = 14f;

    // ---- projectiles --------------------------------------------------------------------

    public const float ShotRadius = 3f;
    public const float ShotLife = 2.6f;
}
