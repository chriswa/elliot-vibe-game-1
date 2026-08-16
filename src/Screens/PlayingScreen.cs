using Game1.App;
using Game1.Core;
using Game1.Defs;
using Game1.Entities;
using Game1.Render;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Game1.Screens;

/// <summary>
/// The game: walk an endless plane, swing a sword at the things that walk at you, dodge the
/// shots, take cover behind boulders. Towns are the exception — peaceful, except for the house
/// eaters that gnaw their way in and have to be fought off before they wreck the place. At zero
/// hearts the run ends on <see cref="GameOverScreen"/>.
/// </summary>
public sealed class PlayingScreen : IScreen
{
    private readonly ScreenContext _context;
    private readonly Assets _assets;

    private readonly Player _player;
    private readonly EnemyField _enemies;
    private readonly BoulderField _boulders;
    private readonly MushroomField _mushrooms;
    private readonly TownField _towns;

    /// <summary>Which house the player is inside, if any. While set, Update and Draw both
    /// branch to a small fixed room instead of the outdoor world — see UpdateInsideHouse and
    /// DrawInterior.</summary>
    private (int TX, int TY, int House)? _insideHouse;

    /// <summary>Where outdoors to reappear when stepping back out.</summary>
    private Vector2 _exteriorReturn;
    private readonly Inventory _inventory = new();

    /// <summary>Seconds left on the cook in progress, and what is on the fire.</summary>
    private float _cookLeft;
    private ItemKind _cooking;

    /// <summary>Seconds left roasting over a campfire, and what is on it. A separate pipeline
    /// from cooking — see UpdateForaging.</summary>
    private float _roastLeft;
    private ItemKind _roasting;

    /// <summary>Counts completed cooks, so each roll for a mushroom pie is a fresh hash input
    /// rather than the same one repeating.</summary>
    private int _cooksCompleted;
    private readonly List<Projectile> _shots = new();
    private readonly List<Projectile> _arrows = new();
    private readonly List<Pickup> _pickups = new();

    private readonly Camera _camera = new();
    private readonly SceneRenderer _renderer;

    private readonly int _seed;
    private readonly DifficultyRules _rules;
    private double _worldTime;
    private bool _showDebug = Dev.Debug();

    private float _deathPause;
    private bool _handedOver;

    /// <summary>Kills since each boss was last summoned, indexed by kind. Resets on a summon,
    /// so every boss keeps coming back rather than being a one-off. See Defs/Bosses.</summary>
    private readonly int[] _slain = new int[Enemies.All.Length];

    /// <summary>Bosses currently alive. More than one can be out at a time — nothing stops you
    /// earning a second while the first is still chasing you.</summary>
    private readonly List<Enemy> _bosses = new();
    private int _bossesSlain;
    private string? _banner;
    private float _bannerLeft;

    /// <summary>Reused so the per-frame depth sort does not allocate.</summary>
    private readonly List<(float SortY, Vector2 Position, Sprite Sprite, Color Tint, float Scale)> _standing = new();

    public PlayingScreen(ScreenContext context, int seed, DifficultyRules rules, double startTime = 0)
    {
        _context = context;
        _assets = context.Assets;
        _seed = seed;
        _rules = rules;
        _worldTime = startTime;

        _renderer = new SceneRenderer(_assets);

        var (startX, startY) = Dev.StartTile() ?? (0, 0);
        var spawn = new Vector2(
            (startX + 0.5f) * GameConfig.TileSize,
            (startY + 0.5f) * GameConfig.TileSize);

        _player = new Player(spawn);
        _towns = new TownField(seed, spawn);
        _boulders = new BoulderField(seed, spawn, _towns);
        _mushrooms = new MushroomField(seed, spawn, _towns);
        _enemies = new EnemyField(seed, spawn, rules, _towns);

        _camera.SetZoomFraction(Dev.ZoomFraction());
        _camera.SnapTo(spawn);
    }

    /// <summary>Exposed for the headless benchmark — see src/App/BenchGame.cs.</summary>
    public SceneRenderer Renderer => _renderer;

    public void SetZoom(float fraction)
    {
        _camera.SetZoomFraction(fraction);
        _camera.SnapTo(_player.Position);
    }

    public void Update(GameTime gameTime, InputState input)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        _worldTime += dt;

        if (input.Pressed(Keys.Escape)) { _context.Quit(); return; }
        if (input.Pressed(Keys.F3)) _showDebug = !_showDebug;

        float zoom = 0f;
        if (input.Down(Keys.OemMinus) || input.Down(Keys.Subtract)) zoom -= 1f;
        if (input.Down(Keys.OemPlus) || input.Down(Keys.Add)) zoom += 1f;
        _camera.AdjustZoom(zoom, dt);

        // Dead takes priority over everything, including being indoors — beef eaten in a
        // house is just as fatal as anywhere else, and without this check first, dying while
        // inside would leave the run stuck: UpdateInsideHouse never looks at IsAlive.
        //
        // The world keeps running for a moment so you can see what got you, then the run is
        // handed over. Guarded, because Navigate must not be called every frame if the host
        // chooses to ignore it — as the headless runners do.
        if (!_player.IsAlive)
        {
            // Only outdoors, where enemies and shots are real things near the player's actual
            // position — indoors that position is room-local and means nothing to them.
            if (_insideHouse == null)
            {
                _enemies.Update(dt, _player.Position, _boulders);
                UpdateShots(dt);
                _camera.Follow(_player.Position, 1f - MathF.Exp(-dt * 12f));
            }

            _deathPause += dt;
            if (_deathPause >= GameConfig.DeathPause && !_handedOver)
            {
                _handedOver = true;
                _context.Navigate(new GameOverScreen(
                    _context, _seed, _rules, _enemies.Defeated, _worldTime));
            }
            return;
        }

        // Inside a house: a small, fixed, self-contained room. Nothing outdoors is simulated
        // while here — no enemies, no shots, no foraging — it resumes exactly where it left
        // off the moment you step back out.
        if (_insideHouse != null) { UpdateInsideHouse(dt, input); return; }

        _player.Update(dt, input, _camera.ZoomFraction, _boulders);
        _enemies.Update(dt, _player.Position, _boulders);

        FireShots();
        LooseArrow();
        UpdateShots(dt);
        UpdateArrows(dt);
        UpdatePickups(dt);
        UpdateForaging(dt, input);
        UpdateTalk(input);
        UpdateTowns(dt);
        UpdateGuards();

        ResolveSword();
        ResolveContact();

        _bannerLeft = MathF.Max(0f, _bannerLeft - dt);
        _bosses.RemoveAll(b => b.IsDead);

        // Checked last, after everything that could have moved the player this frame — walking
        // up to a house steps inside it. SnapTo (not Follow) because the interior is a
        // different place entirely; easing the camera there would pan across nothing.
        if (_towns.NearestHouse(_player.Position, GameConfig.HouseEnterRadius) is { } found)
        {
            EnterHouse((found.TX, found.TY, found.House));
            _camera.SnapTo(_player.Position);
            return;
        }

        _camera.Follow(_player.Position, 1f - MathF.Exp(-dt * 12f));
    }

    /// <summary>Steps inside. The player's outdoor position is exactly where they were standing
    /// when they reached the house, which is what makes it safe to hand straight to
    /// <see cref="ExitHouse"/> later — it already knows how to stand clear of the entry radius.</summary>
    private void EnterHouse((int TX, int TY, int House) key)
    {
        _insideHouse = key;
        _exteriorReturn = _player.Position;

        _player.Position = new Vector2(0f, GameConfig.HouseInteriorSize / 2f - 20f);
        _player.Facing = new Vector2(0f, -1f);
        Banner("you step inside");
    }

    /// <summary>Steps back out, just clear of the house's own entry radius — otherwise the very
    /// next frame's entry check would trigger again and the door would never let go.</summary>
    private void ExitHouse()
    {
        if (_insideHouse is not { } key) return;

        var houseAt = _towns.House((key.TX, key.TY), key.House);
        var away = Combat.Away(houseAt, _exteriorReturn);
        _player.Position = houseAt + away * (GameConfig.HouseEnterRadius + 6f);
        _player.Facing = away;

        _insideHouse = null;
        _camera.SnapTo(_player.Position);
        Banner("you step back outside");
    }

    /// <summary>
    /// Movement inside the room: a plain clamp to the walls, not <see cref="BoulderField"/> or
    /// anything else that reads world position — the room reuses the player's Position field
    /// for room-local coordinates, and those are not meaningfully related to outdoor world
    /// coordinates, so nothing outdoor may touch them while this is active.
    /// </summary>
    private void UpdateInsideHouse(float dt, InputState input)
    {
        var move = Vector2.Zero;
        if (input.Down(Keys.W) || input.Down(Keys.Up)) move.Y -= 1f;
        if (input.Down(Keys.S) || input.Down(Keys.Down)) move.Y += 1f;
        if (input.Down(Keys.A) || input.Down(Keys.Left)) move.X -= 1f;
        if (input.Down(Keys.D) || input.Down(Keys.Right)) move.X += 1f;

        if (move != Vector2.Zero)
        {
            move.Normalize();
            _player.Facing = move;
            _player.Position += move * GameConfig.PlayerSpeed * dt;
        }

        float half = GameConfig.HouseInteriorSize / 2f - GameConfig.PlayerRadius;
        _player.Position = new Vector2(
            Math.Clamp(_player.Position.X, -half, half),
            Math.Clamp(_player.Position.Y, -half, half));

        // The door: a gap in the bottom wall. Reaching it steps back outside.
        bool atDoor = _player.Position.Y >= half - 1f
            && MathF.Abs(_player.Position.X) <= GameConfig.HouseDoorWidth / 2f;
        if (atDoor) { ExitHouse(); return; }

        // Slot selection and eating still work indoors — there is no reason a house should
        // lock you out of your own bag. Cooking and roasting do not: those need a real pot or
        // campfire, and there is neither in here.
        for (int i = 0; i < Items.All.Length; i++)
            if (input.Pressed(Keys.D1 + i) || input.Pressed(Keys.NumPad1 + i)) _inventory.Select(i);
        if (input.Pressed(Keys.Q)) _inventory.Step(-1);
        if (input.Pressed(Keys.E)) _inventory.Step(1);
        if (input.Pressed(Keys.F) && _inventory.HasSelected) Eat(_inventory.SelectedKind);

        _bannerLeft = MathF.Max(0f, _bannerLeft - dt);
        _camera.SnapTo(_player.Position);
    }

    private void FireShots()
    {
        foreach (var enemy in _enemies.Live)
        {
            if (!enemy.WantsToFire(_player.Position)) continue;

            var direction = Combat.Away(enemy.Position, _player.Position);
            _shots.Add(new Projectile(
                enemy.Position + direction * enemy.Radius,
                direction * enemy.Stats.ShotSpeed,
                enemy.Stats.Damage));
        }
    }

    /// <summary>Spawns the arrow the player has queued this frame, if any.</summary>
    private void LooseArrow()
    {
        if (!_player.ArrowQueued) return;
        _player.ClearArrow();

        var direction = Combat.Facing(_player.Facing);
        _arrows.Add(new Projectile(
            _player.Position + direction * (GameConfig.PlayerRadius + 2f),
            direction * GameConfig.ArrowSpeed,
            GameConfig.ArrowDamage,
            GameConfig.ArrowLife));

        Audio.Sfx("bow", 0.5f);
    }

    /// <summary>
    /// Arrows against enemies. An arrow is spent on the first thing it touches, so it does not
    /// mow through a line — the sword is still what clears a crowd.
    /// </summary>
    private void UpdateArrows(float dt)
    {
        for (int i = _arrows.Count - 1; i >= 0; i--)
        {
            var arrow = _arrows[i];
            arrow.Update(dt, _boulders);

            for (int e = _enemies.Live.Count - 1; e >= 0 && !arrow.IsSpent; e--)
            {
                var enemy = _enemies.Live[e];
                if (!Combat.Touching(arrow.Position, GameConfig.ArrowRadius,
                        enemy.Position, enemy.Radius)) continue;

                if (enemy.TakeHit(arrow.Damage, arrow.Position, swingId: -1)) Defeat(enemy);
                else Audio.Sfx("hit", 0.4f);

                arrow.Consume();
            }

            if (arrow.IsSpent) _arrows.RemoveAt(i);
        }
    }

    /// <summary>Scores a kill, drops what it drops, and pays out its arrows. One place, so the
    /// sword and the bow cannot reward differently.</summary>
    private void Defeat(Enemy enemy)
    {
        _player.AddArrows(enemy.Stats.ArrowDrop);
        bool droppedHeart = _enemies.Remove(enemy);
        Audio.Sfx("kill", 0.5f);

        // Checked before the boss/heart handling below: a house eater is never a boss and always
        // drops a mushroom rather than rolling for a heart.
        if (enemy.Stats.Kind == EnemyKind.HouseEater)
        {
            if (enemy.GuardingHouse is { } key)
            {
                _towns.Repair(key);
                Banner("a house has been fixed");
            }

            var mushroom = Hash.Float01(enemy.Cell.X, enemy.Cell.Y, _seed ^ 0x5BD1E995) < 0.5f
                ? ItemKind.EmberCap : ItemKind.DewCap;
            _pickups.Add(new Pickup(enemy.Position, mushroom));
            return;
        }

        if (droppedHeart) _pickups.Add(new Pickup(enemy.Position));

        if (Enemies.IsBoss(enemy.Stats.Kind))
        {
            _bosses.Remove(enemy);
            _bossesSlain++;

            // A boss is worth a full heal, which is what makes taking one on worthwhile rather
            // than something to run away from.
            for (int i = 0; i < GameConfig.PlayerMaxHealth; i++) _pickups.Add(new Pickup(
                enemy.Position + new Vector2((i - 2) * 16f, 0f)));

            Banner($"{enemy.Stats.Name} DEFEATED");
            return;
        }

        if (Bosses.For(enemy.Stats.Kind) is not { } rule) return;

        _slain[(int)rule.Trigger]++;
        if (_slain[(int)rule.Trigger] < rule.Required) return;
        if (_bosses.Any(b => b.Stats.Kind == rule.Boss)) return;   // one of each at a time

        _slain[(int)rule.Trigger] = 0;
        SummonBoss(rule.Boss);
    }

    /// <summary>
    /// Brings the boss in just off screen, on the side the player is facing away from — so it
    /// arrives behind you and you have to turn and deal with it, rather than walking into it.
    /// </summary>
    private void SummonBoss(EnemyKind kind)
    {
        var behind = -Combat.Facing(_player.Facing);
        var at = _player.Position + behind * GameConfig.BossSpawnDistance;

        var boss = _enemies.Place(kind, at);
        _bosses.Add(boss);

        Banner($"{boss.Stats.Name} APPROACHES");
        Audio.Sfx("boss", 0.8f);
    }

    private void Banner(string text)
    {
        _banner = text;
        _bannerLeft = GameConfig.BannerTime;
    }

    /// <summary>
    /// A house eater that reaches a house gets inside it: the house breaks, and that specific
    /// eater becomes its guardian — persistent so it is never forgotten while you are away, and
    /// tagged so defeating it later is what fixes the house. Every broken house also keeps
    /// calling in reinforcements on its own timer, which is the ongoing cost of leaving one be.
    /// </summary>
    private void UpdateTowns(float dt)
    {
        foreach (var enemy in _enemies.Live)
        {
            if (enemy.Stats.Kind != EnemyKind.HouseEater || enemy.GuardingHouse != null) continue;

            if (_towns.TryBreakHouseAt(enemy.Position, enemy.Radius, enemy) is not { } key) continue;

            enemy.GuardingHouse = key;
            enemy.Persistent = true;
            Banner("a house eater got inside a house!");
            Audio.Sfx("crunch", 0.6f);
        }

        _towns.Update(dt, at => _enemies.Place(EnemyKind.HouseEater, at));
    }

    /// <summary>
    /// The guard ring: instant death for any enemy that touches it — reduced to meat, not a
    /// normal kill, so it pays neither arrows nor boss progress — and the sheep curse for the
    /// player. Checked as one solid band per <see cref="TownField.TouchesGuardRing"/> rather
    /// than against 60 individual guards; see that method for why that is exact, not a shortcut.
    /// </summary>
    private void UpdateGuards()
    {
        for (int i = _enemies.Live.Count - 1; i >= 0; i--)
        {
            var enemy = _enemies.Live[i];
            if (_towns.TouchesGuardRing(enemy.Position, enemy.Radius)) KillByGuard(enemy);
        }

        if (_towns.TouchesGuardRing(_player.Position, GameConfig.PlayerRadius))
        {
            if (!_player.IsSheep) Banner("baaaa! turned into a sheep");
            _player.TurnIntoSheep(GameConfig.SheepDuration);
        }
    }

    /// <summary>An enemy a guard caught. Not a real defeat: no arrows, no heart-drop roll, no
    /// boss progress — just gone, and meat left where it stood.</summary>
    private void KillByGuard(Enemy enemy)
    {
        _enemies.Remove(enemy);
        _bosses.Remove(enemy);
        if (enemy.GuardingHouse is { } key) _towns.Repair(key);

        _pickups.Add(new Pickup(enemy.Position, ItemKind.Meat));
        Audio.Sfx("kill", 0.4f);
    }

    /// <summary>
    /// T talks to the nearest un-gifted villager in reach. Deliberately never distinguishes a
    /// real villager from a house eater wearing the same face — walking up to one is the whole
    /// risk; see Defs/EnemyKind.cs.
    /// </summary>
    private void UpdateTalk(InputState input)
    {
        if (!input.Pressed(Keys.T)) return;
        if (_towns.TryTalk(_player.Position, _worldTime) is not { } gift) return;

        _inventory.Add(gift);
        _inventory.SettleSelection();
        Banner("Take this.");
        Audio.Sfx("talk", 0.5f);
    }

    private void UpdateShots(float dt)
    {
        for (int i = _shots.Count - 1; i >= 0; i--)
        {
            var shot = _shots[i];
            shot.Update(dt, _boulders);

            if (_player.IsAlive
                && Combat.Touching(_player.Position, GameConfig.PlayerRadius,
                    shot.Position, GameConfig.ShotRadius))
            {
                if (_player.TryHit(shot.Damage, shot.Position)) Audio.Sfx("hurt", 0.6f);
                shot.Consume();
            }

            if (shot.IsSpent) _shots.RemoveAt(i);
        }
    }

    /// <summary>
    /// Picking mushrooms, choosing one, eating it and cooking it.
    ///
    /// Cooking takes time and is cancelled by nothing, so it is a decision made between fights
    /// rather than a panic button — which is the whole reason a raw mushroom is worth only a
    /// quarter heart.
    /// </summary>
    private void UpdateForaging(float dt, InputState input)
    {
        if (_mushrooms.TryPick(_player.Position) is { } found)
        {
            _inventory.Add(found);
            _inventory.SettleSelection();
            Audio.Sfx("pick", 0.5f);
        }

        // Slot selection: number keys jump, Q/E step over what you actually have.
        for (int i = 0; i < Items.All.Length; i++)
            if (input.Pressed(Keys.D1 + i) || input.Pressed(Keys.NumPad1 + i)) _inventory.Select(i);
        if (input.Pressed(Keys.Q)) _inventory.Step(-1);
        if (input.Pressed(Keys.E)) _inventory.Step(1);

        if (_cookLeft > 0f)
        {
            _cookLeft -= dt;
            if (_cookLeft <= 0f)
            {
                // A rare, better result from the same pot — rolled per cook via Hash on a
                // counter rather than System.Random, matching how everything else in this game
                // gets its unpredictability. See GameConfig.MushroomPieChance.
                bool pie = Hash.Float01(_cooksCompleted++, 0, _seed ^ unchecked((int)0x9747B28C))
                    < GameConfig.MushroomPieChance;

                _inventory.Add(pie ? ItemKind.MushroomPie : Items.Of(_cooking).CooksInto!.Value);
                _inventory.SettleSelection();
                if (pie) Banner("the pot made a mushroom pie!");
                Audio.Sfx("cook", 0.6f);
            }
            return;   // one pot, one mushroom
        }

        // A separate fire from the pot, with its own recipe (RoastsInto, not CooksInto) — beef
        // is only ever made safe over a campfire, never in a pot.
        if (_roastLeft > 0f)
        {
            _roastLeft -= dt;
            if (_roastLeft <= 0f)
            {
                _inventory.Add(Items.Of(_roasting).RoastsInto!.Value);
                _inventory.SettleSelection();
                Audio.Sfx("cook", 0.6f);
            }
            return;
        }

        if (input.Pressed(Keys.C) && _inventory.HasSelected
            && Items.IsRaw(_inventory.SelectedKind)
            && _towns.IsNearCookPot(_player.Position)
            && _inventory.Remove(_inventory.SelectedKind))
        {
            _cooking = _inventory.SelectedKind;
            _cookLeft = GameConfig.CookTime;
            _inventory.SettleSelection();
        }

        if (input.Pressed(Keys.G) && _inventory.HasSelected
            && Items.IsRoastable(_inventory.SelectedKind)
            && _towns.IsNearCampfire(_player.Position)
            && _inventory.Remove(_inventory.SelectedKind))
        {
            _roasting = _inventory.SelectedKind;
            _roastLeft = GameConfig.RoastTime;
            _inventory.SettleSelection();
        }

        if (input.Pressed(Keys.F) && _inventory.HasSelected) Eat(_inventory.SelectedKind);
    }

    /// <summary>
    /// Eats one of a kind. Lethal items (beef) skip every other check and always go through —
    /// refusing to let a player eat something because it would be wasteful makes no sense once
    /// "wasteful" means "fatal", so that whole guard is beside the point here.
    ///
    /// Otherwise refused when it would do nothing, so a full-health player cannot burn their
    /// last roast by leaning on the key.
    /// </summary>
    private void Eat(ItemKind kind)
    {
        var item = Items.Of(kind);

        if (item.Lethal)
        {
            if (!_inventory.Remove(kind)) return;
            _inventory.SettleSelection();
            Banner($"{item.Name}... that was a mistake");
            Audio.Sfx("hurt", 0.8f);
            _player.Kill();
            return;
        }

        bool useful = (item.HealQuarters > 0 && _player.Quarters < _player.MaxQuarters)
                   || item.BonusMaxQuarters > 0;
        if (!useful || !_inventory.Remove(kind)) return;

        _player.TryHeal(item.HealQuarters);
        _player.AddBonusMax(item.BonusMaxQuarters);
        _inventory.SettleSelection();

        Banner(item.BonusMaxQuarters > 0
            ? $"{item.Name}  +{item.BonusMaxQuarters}/4 max heart"
            : $"{item.Name}  +{item.HealQuarters}/4 heart");
        Audio.Sfx("eat", 0.6f);
    }

    private void UpdatePickups(float dt)
    {
        for (int i = _pickups.Count - 1; i >= 0; i--)
        {
            var pickup = _pickups[i];
            pickup.Update(dt);

            if (Combat.Touching(_player.Position, GameConfig.PickupRadius, pickup.Position, 0f))
            {
                if (pickup.Item is { } item)
                {
                    _inventory.Add(item);
                    _inventory.SettleSelection();
                    Audio.Sfx("pick", 0.5f);
                    pickup.Consume();
                }
                else if (_player.TryHeal())
                {
                    Audio.Sfx("heal", 0.6f);
                    pickup.Consume();
                }
            }

            if (pickup.IsSpent) _pickups.RemoveAt(i);
        }
    }

    /// <summary>
    /// The sword against everything in reach. Runs on every frame the blade is live rather than
    /// once at the start of the swing, so an enemy that walks into a swing already in progress
    /// is still hit — <see cref="Enemy.LastHitBySwing"/> is what keeps that to one hit each.
    /// </summary>
    private void ResolveSword()
    {
        if (!_player.SwordIsLive) return;

        for (int i = _enemies.Live.Count - 1; i >= 0; i--)
        {
            var enemy = _enemies.Live[i];
            if (enemy.LastHitBySwing == _player.SwingId) continue;
            if (!Combat.InSwordArc(_player.Position, _player.Facing, enemy.Position, enemy.Radius))
                continue;

            if (enemy.TakeHit(GameConfig.SwordDamage, _player.Position, _player.SwingId))
            {
                Defeat(enemy);
            }
            else
            {
                Audio.Sfx("hit", 0.4f);
            }
        }
    }

    private void ResolveContact()
    {
        foreach (var enemy in _enemies.Live)
        {
            if (!Combat.Touching(_player.Position, GameConfig.PlayerRadius,
                    enemy.Position, enemy.Radius)) continue;

            if (_player.TryHit(enemy.Stats.Damage, enemy.Position))
            {
                Audio.Sfx("hurt", 0.6f);
                break;
            }
        }
    }

    public void Draw(SpriteBatch sb, GameTime gameTime)
    {
        // PointClamp because pixel art must never be smoothed. NonPremultiplied because every
        // asset is loaded raw from a PNG and so carries straight alpha.
        sb.Begin(samplerState: SamplerState.PointClamp,
            blendState: BlendState.NonPremultiplied,
            transformMatrix: _camera.View);

        _renderer.BeginFrame();

        if (_insideHouse != null)
        {
            DrawInterior(sb);
        }
        else
        {
            _renderer.DrawGround(sb, _camera);
            if (_showDebug) _renderer.DrawGrid(sb, _camera);

            // Roads sit on the ground and under everything else — they mark the way, not the
            // way's width, so nothing should ever be occluded by one.
            foreach (var (a, b) in _towns.Roads(_player.Position))
                _renderer.DrawRoad(sb, a, b, _camera);

            // Mushrooms and dropped hearts lie flat on the ground, so they go under everything
            // that stands up.
            foreach (var (at, kind) in _mushrooms.Visible(_camera.Visible))
                _renderer.DrawSprite(sb, Items.Of(kind).Sprite, at, Color.White);

            foreach (var pickup in _pickups)
                _renderer.DrawSprite(sb,
                    pickup.Item is { } item ? Items.Of(item).Sprite : Sprite.Heart,
                    pickup.DrawPosition(_worldTime), Color.White * pickup.Alpha);

            DrawStanding(sb);

            foreach (var shot in _shots)
                _renderer.DrawSprite(sb, Sprite.Shot, shot.Position, Color.White);

            foreach (var arrow in _arrows)
                _renderer.DrawSpriteRotated(sb, Sprite.Arrow, arrow.Position,
                    arrow.Heading + MathF.PI / 2f, Color.White);

            DrawSword(sb);
            DrawBow(sb);
            if (_showDebug) _renderer.DrawSwordArc(sb, _player.Position, _player.Facing);
        }

        sb.End();

        sb.Begin(samplerState: SamplerState.PointClamp, blendState: BlendState.NonPremultiplied);
        DrawHud(sb);
        sb.End();
    }

    /// <summary>
    /// A house's interior: floor, four walls with a gap for the door, and the player. Nothing
    /// else lives in here, so there is no depth sort to do — the player just draws last.
    /// </summary>
    private void DrawInterior(SpriteBatch sb)
    {
        float half = GameConfig.HouseInteriorSize / 2f;
        float wall = GameConfig.HouseWallThickness;
        int size = (int)GameConfig.HouseInteriorSize;

        _renderer.DrawWorldRect(sb, new Rectangle((int)-half, (int)-half, size, size),
            Palette.InteriorFloor.ToColor());

        int outer = (int)(GameConfig.HouseInteriorSize + wall * 2);
        _renderer.DrawWorldRect(sb,
            new Rectangle((int)(-half - wall), (int)(-half - wall), outer, (int)wall),
            Palette.InteriorWall.ToColor());
        _renderer.DrawWorldRect(sb,
            new Rectangle((int)(-half - wall), (int)half, outer, (int)wall),
            Palette.InteriorWall.ToColor());
        _renderer.DrawWorldRect(sb,
            new Rectangle((int)(-half - wall), (int)(-half - wall), (int)wall, outer),
            Palette.InteriorWall.ToColor());
        _renderer.DrawWorldRect(sb,
            new Rectangle((int)half, (int)(-half - wall), (int)wall, outer),
            Palette.InteriorWall.ToColor());

        // The door: a lighter gap punched through the bottom wall, drawn over it.
        _renderer.DrawWorldRect(sb,
            new Rectangle((int)(-GameConfig.HouseDoorWidth / 2f), (int)half,
                (int)GameConfig.HouseDoorWidth, (int)wall),
            Palette.InteriorDoor.ToColor());

        _renderer.DrawSprite(sb, Sprite.Player, _player.Position, Color.White);
    }

    /// <summary>
    /// Player, enemies and boulders in one north-to-south sweep. They have to share a pass:
    /// whoever is further down the screen is nearer the viewer and must overlap whoever is
    /// behind them, and separate passes cannot express that.
    /// </summary>
    private void DrawStanding(SpriteBatch sb)
    {
        _standing.Clear();

        foreach (var rock in _boulders.Visible(_camera.Visible))
            _standing.Add((rock.Y, rock, Sprite.Boulder, Color.White, 1f));

        foreach (var (at, sprite) in _towns.Visible(_camera.Visible, _worldTime))
            _standing.Add((at.Y, at, sprite, Color.White,
                sprite is Sprite.House or Sprite.BrokenHouse ? GameConfig.HouseDrawScale : 1f));

        foreach (var enemy in _enemies.Live)
            _standing.Add((enemy.Position.Y, enemy.Position, enemy.Stats.Sprite,
                enemy.IsFlashing ? Color.White : new Color(240, 240, 240), enemy.Stats.DrawScale));

        // While invulnerable the player flickers, which is drawn by simply leaving them out.
        if (_player.IsVisibleThisFrame(_worldTime))
            _standing.Add((_player.Position.Y, _player.Position,
                _player.IsSheep ? Sprite.Sheep : Sprite.Player,
                _player.IsAlive ? Color.White : new Color(150, 140, 140), 1f));

        _standing.Sort(static (a, b) => a.SortY.CompareTo(b.SortY));

        foreach (var (_, position, sprite, tint, scale) in _standing)
            if (scale == 1f) _renderer.DrawSprite(sb, sprite, position, tint);
            else _renderer.DrawSpriteScaled(sb, sprite, position, scale, tint);
    }

    private void DrawSword(SpriteBatch sb)
    {
        if (!_player.IsSwinging || !_player.IsAlive) return;

        var facing = Combat.Facing(_player.Facing);
        float facingAngle = MathF.Atan2(facing.Y, facing.X);

        float sweep = MathHelper.Lerp(-GameConfig.SwordArcHalf, GameConfig.SwordArcHalf,
            _player.SwingProgress);
        float angle = facingAngle + sweep;

        var offset = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * (GameConfig.SwordReach * 0.55f);

        // The sprite is authored pointing up (-Y); +PI/2 turns that to point along `angle`.
        _renderer.DrawSpriteRotated(sb, Sprite.Sword, _player.Position + offset,
            angle + MathF.PI / 2f, Color.White);
    }

    /// <summary>
    /// The inventory, along the bottom. Every kind always has a slot, in a fixed order, so the
    /// key you press for a roast is the same key it was last time — a bar that repacks itself as
    /// things run out cannot be used without looking at it.
    /// </summary>
    private void DrawInventory(SpriteBatch sb)
    {
        const int scale = 2, cell = Atlas.Cell * scale, pad = 8, step = cell + pad * 2;
        var slots = Inventory.Slots;

        int width = slots.Count * step;
        int x0 = (GameConfig.Width - width) / 2;
        int y = GameConfig.Height - cell - 34;

        var small = _assets.Font(14);

        for (int i = 0; i < slots.Count; i++)
        {
            int x = x0 + i * step;
            int count = _inventory.Count(slots[i].Kind);
            bool selected = i == _inventory.Selected;

            Gfx.Rect(sb, _assets.Pixel, new Rectangle(x, y, step, cell + pad * 2),
                new Color(0, 0, 0, selected ? 165 : 105));
            if (selected)
                Gfx.Outline(sb, _assets.Pixel, new Rectangle(x, y, step, cell + pad * 2), 2,
                    Palette.HudAccent.ToColor());

            // Empty slots are dimmed rather than blank, so the layout still teaches you what
            // exists and which key finds it.
            Gfx.SpriteScaled(sb, _assets.Atlas, slots[i].Sprite, x + pad, y + pad, scale,
                count > 0 ? Color.White : new Color(255, 255, 255, 55));

            Gfx.TextShadowed(sb, small, $"{i + 1}", x + 4f, y + 2f,
                (selected ? Palette.HudAccent : Palette.HudDebug).ToColor());

            if (count > 0)
                Gfx.TextShadowed(sb, small, $"x{count}", x + step - 24f, y + cell + 2f,
                    Palette.HudText.ToColor());
        }

        // Room-local coordinates while indoors are not real world positions, so proximity to an
        // actual town's pot or campfire cannot be asked about here — they would coincidentally
        // overlap real structures near the same small numbers. Cooking and roasting are simply
        // unavailable inside; only eating and slot selection still work.
        bool nearPot = _insideHouse == null && _towns.IsNearCookPot(_player.Position);
        bool nearFire = _insideHouse == null && _towns.IsNearCampfire(_player.Position);
        bool busy = _cookLeft > 0f || _roastLeft > 0f;

        string hint = _insideHouse != null ? "1-4 / Q E select     F eat     (walk to the door to leave)"
            : _cookLeft > 0f ? $"cooking {Items.Of(_cooking).Name}...  {_cookLeft:F1}s"
            : _roastLeft > 0f ? $"roasting {Items.Of(_roasting).Name}...  {_roastLeft:F1}s"
            : nearPot && nearFire ? "1-4 / Q E select     F eat     C cook     G roast"
            : nearPot ? "1-4 / Q E select     F eat     C cook     (find a campfire to roast)"
            : nearFire ? "1-4 / Q E select     F eat     G roast     (find a cook pot to cook)"
            : "1-4 / Q E select     F eat     (find a cook pot or campfire)";

        Gfx.TextShadowed(sb, small, hint,
            (GameConfig.Width - small.MeasureString(hint).X) / 2f, y + cell + pad * 2 + 4f,
            (busy ? Palette.HudAccent : nearPot || nearFire ? Palette.HudText : Palette.HudDebug).ToColor());
    }

    /// <summary>A boss health bar across the top. The one enemy whose remaining health you have
    /// to be able to read, because it is the one that takes long enough to matter.</summary>
    private void DrawBossBars(SpriteBatch sb)
    {
        const int width = 520, height = 14;
        var font = _assets.Font(16);
        int y = GameConfig.Height - 46;

        // Stacked upwards, so the newest arrival is always on the bottom line where the eye
        // already is.
        foreach (var boss in _bosses)
        {
            int x = (GameConfig.Width - width) / 2;
            float fraction = Math.Clamp(boss.Health / (float)boss.Stats.Health, 0f, 1f);

            Gfx.Rect(sb, _assets.Pixel, new Rectangle(x - 2, y - 2, width + 4, height + 4),
                new Color(0, 0, 0, 170));
            Gfx.Rect(sb, _assets.Pixel, new Rectangle(x, y, width, height), new Color(52, 30, 34));
            Gfx.Rect(sb, _assets.Pixel, new Rectangle(x, y, (int)(width * fraction), height),
                Palette.DeathTitle.ToColor());

            string label = $"{boss.Stats.Name}   {boss.Health}/{boss.Stats.Health}";
            Gfx.TextShadowed(sb, font, label,
                (GameConfig.Width - font.MeasureString(label).X) / 2f, y - 20f,
                Palette.HudText.ToColor());

            y -= 44;
        }
    }

    /// <summary>Fades out over its last second, so it clears itself rather than snapping away.</summary>
    private void DrawBanner(SpriteBatch sb)
    {
        var font = _assets.Font(40);
        float alpha = Math.Clamp(_bannerLeft, 0f, 1f);
        Gfx.TextShadowed(sb, font, _banner!,
            (GameConfig.Width - font.MeasureString(_banner).X) / 2f, 210f,
            Palette.DeathTitle.ToColor() * alpha);
    }

    /// <summary>The bow, held out along the facing while it is drawn.</summary>
    private void DrawBow(SpriteBatch sb)
    {
        if (!_player.IsDrawingBow || !_player.IsAlive) return;

        var facing = Combat.Facing(_player.Facing);
        float angle = MathF.Atan2(facing.Y, facing.X);

        _renderer.DrawSpriteRotated(sb, Sprite.Bow, _player.Position + facing * 7f,
            angle + MathF.PI / 2f, Color.White);
    }

    private void DrawHud(SpriteBatch sb)
    {
        var font = _assets.Font(18);
        var small = _assets.Font(15);

        int panelHeight = _showDebug ? 156 : 68;
        Gfx.Rect(sb, _assets.Pixel, new Rectangle(0, 0, GameConfig.Width, panelHeight),
            Palette.HudPanel.ToColor());

        const int scale = 2, step = Atlas.Cell * scale + 4;
        for (int i = 0; i < _player.MaxHearts; i++)
        {
            float x = 12f + i * step;

            // Empty heart first, then the filled one clipped to however much of this heart is
            // left — which is how a quarter heart gets drawn without four more sprites.
            Gfx.SpriteScaled(sb, _assets.Atlas, Sprite.HeartEmpty, x, 8f, scale, Color.White);

            float filled = Math.Clamp(
                (_player.Quarters - i * GameConfig.QuartersPerHeart) / (float)GameConfig.QuartersPerHeart,
                0f, 1f);

            // Hearts past the normal maximum are bonus — permanent until a hit burns them down,
            // never on a timer — so they are tinted to mark them as the part that does not heal
            // back once lost.
            bool borrowed = (i + 1) * GameConfig.QuartersPerHeart > GameConfig.PlayerMaxQuarters;
            Gfx.SpriteScaledClipped(sb, _assets.Atlas, Sprite.Heart, x, 8f, scale, filled,
                borrowed ? Palette.HudAccent.ToColor() : Color.White);
        }

        // Right after however many hearts are actually showing right now, bonus included, so
        // the quiver sits next to the bar rather than under a heart that has not appeared yet.
        float ammoX = 12f + _player.MaxHearts * step + 10f;
        Gfx.SpriteScaled(sb, _assets.Atlas, Sprite.Arrow, ammoX, 8f, scale,
            _player.Arrows > 0 ? Color.White : new Color(90, 86, 92));
        Gfx.TextShadowed(sb, font, $"x{_player.Arrows}", ammoX + Atlas.Cell * scale + 4f, 14f,
            (_player.Arrows > 0 ? Palette.HudText : Palette.HudDebug).ToColor());

        Gfx.TextShadowed(sb, font,
            "WASD move   SPACE sword   R bow   F eat   C cook   G roast   T talk   F3 debug   ESC quit",
            12f, 40f, Palette.HudText.ToColor());

        string right = $"{_rules.Name}    defeated {_enemies.Defeated}"
            + (_bossesSlain > 0 ? $"    bosses {_bossesSlain}" : "");
        float rightWidth = font.MeasureString(right).X;
        Gfx.TextShadowed(sb, font, right, GameConfig.Width - rightWidth - 12f, 12f,
            Palette.HudAccent.ToColor());

        if (_camera.IsZoomedOut)
        {
            string zoom = $"zoom {_camera.ZoomFraction:P0}";
            float w = font.MeasureString(zoom).X;
            Gfx.TextShadowed(sb, font, zoom, GameConfig.Width - w - 12f, 40f,
                Palette.HudAccent.ToColor());
        }

        // How close the next boss is. Only shown once you have started on it, so it introduces
        // itself rather than sitting there from the first frame.
        var progress = Bosses.All
            .Where(r => _slain[(int)r.Trigger] > 0)
            .Select(r => $"{Enemies.Of(r.Trigger).Name} {_slain[(int)r.Trigger]}/{r.Required}")
            .ToList();

        if (progress.Count > 0)
            Gfx.TextShadowed(sb, _assets.Font(16),
                "toward a boss:   " + string.Join("    ", progress),
                12f, 62f, Palette.HudAccent.ToColor());

        DrawBossBars(sb);
        DrawInventory(sb);
        if (_bannerLeft > 0f && _banner != null) DrawBanner(sb);

        if (!_showDebug) return;

        var counts = new int[Enemies.All.Length];
        foreach (var enemy in _enemies.Live) counts[(int)enemy.Stats.Kind]++;

        float y = 70f;
        string[] lines =
        [
            $"tile ({_player.TileX}, {_player.TileY})   seed {_seed}   {_rules.Name}"
                + $" (x{_rules.Density:0.##} count, x{_rules.Signature:0.##} signature)",
            $"health {_player.Quarters}/{_player.MaxQuarters} quarters"
                + (_player.BonusQuarters > 0 ? $" (+{_player.BonusQuarters} bonus)" : "") + "   "
                + $"invulnerable {_player.Invulnerable:F2}s   "
                + $"swing {(_player.SwordIsLive ? "LIVE" : _player.IsSwinging ? "follow" : "-")}"
                + $" #{_player.SwingId}   quiver {_player.Arrows}",
            "live   " + string.Join("  ", Enemies.All.Select(e => $"{e.Name} {counts[(int)e.Kind]}"))
                + $"   shots {_shots.Count}   arrows out {_arrows.Count}   pickups {_pickups.Count}"
                + $"   picked {_mushrooms.Picked}   carrying {_inventory.Total}",
            $"defeated {_enemies.Defeated}   cells remembered {_enemies.RememberedKills}   "
                + $"broken houses {_towns.BrokenCount}   sprites {_renderer.SpritesDrawn}",
            $"texture switches {_renderer.TextureSwitches} (want 1 — see Defs/Atlas.cs)",
        ];

        foreach (var line in lines)
        {
            Gfx.TextShadowed(sb, small, line, 12f, y, Palette.HudDebug.ToColor());
            y += 20f;
        }
    }
}
