# Game1

A top-down 2D survival game. MonoGame DesktopGL, .NET 8, macOS.

Walk an endless procedurally-placed wilderness: wild enemies, boulders, mushrooms, roads, and
towns (cook pot, houses, villagers, a guard ring, sometimes a campfire). Sword + bow combat,
four bosses summoned by kill counts, foraging/cooking/roasting, and a house-eater-in-disguise
mechanic in towns. Read `README.md` for the player-facing tour and `DECISIONS.md` for the
non-obvious reasoning behind specific choices — read that one before you change spawn density,
difficulty scaling, town geometry, or the house-interior coordinate reuse.

## Commands

```sh
dotnet run                          # play — opens on the difficulty menu
GAME_SELFTEST=1 dotnet run          # headless invariant checks — run this after any change
GAME_SOAK=1 dotnet run              # play a whole run unattended and check it ends properly
tools/shot.sh /tmp/x.png            # headless screenshot, no window, no focus steal
tools/art.sh                        # regenerate all art from code
tools/art.sh --preview /tmp/art     # magnified sprite sheet + tiling check
GAME_BENCH=1 dotnet run -c Release  # render benchmark across a zoom sweep
```

Useful env (all in `src/App/Dev.cs`): `GAME_SEED=<int|random>`, `GAME_DIFFICULTY=easy|casual|
normal|tough|hard|nightmare`, `GAME_TIME=<seconds>` (fast-forward the world clock),
`GAME_ZOOM=<fraction>` (headless equivalent of holding `-`), `GAME_DEBUG=1` (overlay on),
`GAME_AT=<tileX>,<tileY>` (start somewhere other than spawn — **also moves what the town lattice
treats as "the first town"**, see `DECISIONS.md`), `GAME_HOLD=<keys>` (scripted, *mashed* input
for the headless runners — a held key reads as newly-pressed every frame, so it can trigger a
swing/roast/talk on every warmup frame, not just the first), `GAME_SCREEN=gameover|title`,
`GAME_WARMUP=<frames>`, `GAME_AUTOCLOSE=1` (exit after 5s — CI smoke test).

In game: WASD move, **SPACE sword** (`S` is movement; `J` also swings), **R bow** (hold), **F**
eat, **C** cook (needs a cook pot), **G** roast (needs a campfire, separate from a pot), **T**
talk (to a nearby villager), **1**-**8**/**Q**/**E** select inventory slot, `-`/`=` zoom, **F3**
debug overlay, **ESC** quit.

**Balance lives in `src/Core/GameConfig.cs`** (one file, every tunable, grouped by system with
a comment banner) plus `src/Game1.Defs/EnemyKind.cs` (per-kind stats, boss trigger rules) and
`src/Game1.Defs/Difficulty.cs` (the six levels and how they scale a kind). `GAME_SOAK=1` with
`GAME_HOLD` set reports how long a given strategy survives — the fastest way to see what a
tunable actually did, without touching a keyboard.

Time anything in `-c Release`. A debug build will mislead you about where the cost is.

**Look at your changes.** `tools/shot.sh` and `tools/art.sh --preview` render PNGs without
opening a window or stealing focus. If you can't easily reach the thing you changed (a specific
town, a boss, mid-swing), add a `GAME_` env hook to `src/App/Dev.cs` rather than reasoning about
it from the code — every existing hook exists because something was otherwise unphotographable.

## Ground rules

- **`src/Game1.Defs` is the single source of truth** for anything the game and the art
  generator both need to agree on — the sprite enum, the atlas layout, the palette, per-kind
  enemy stats, item stats, difficulty scaling. It has **no dependencies, not even MonoGame**,
  which is what lets `tools/ArtGen` reference it without dragging in a graphics stack. Never
  duplicate a constant across the two; put it here.
- **All art is generated.** There are no hand-authored images. To change how something looks,
  change `Defs/Palette.cs` or `ArtGen/Sprites.cs` and re-run `tools/art.sh`. Do not commit an
  image the generator cannot reproduce, and never hand-edit `Assets/atlas.png` — the next
  `tools/art.sh` silently overwrites it.
- **One texture for the whole world pass.** Everything drawn between the world
  `sb.Begin`/`sb.End` comes from `Assets/atlas.png` via `Defs/Atlas.cs` — including tinted
  primitives (roads, house-interior walls/floor, the debug grid), which use the atlas's white
  cell (`Gfx.WorldRect` / `SceneRenderer.DrawWorldRect`) rather than a 1x1 pixel texture.
  SpriteBatch flushes on every texture change, so a second texture here costs a draw call per
  sprite, not one. The debug overlay shows the live count; it must stay at 1, and
  `GAME_BENCH=1` measures it.
- **Straight alpha everywhere.** Assets are decoded raw from PNG and MonoGame does not
  premultiply them, so both batches run with `BlendState.NonPremultiplied`. Drop that and every
  partially transparent colour blows out.
- **Adding a sprite is two edits.** One entry in `Defs/Sprite`, one case in
  `ArtGen/Sprites.Draw`. The sheet resizes itself, the self-test checks the layout, and the
  generator refuses to build a sprite it has no art for. Do not hardcode a cell index anywhere.
- **Determinism.** Anything procedural is a pure function of position (and, now, time for
  villager wandering — still a pure function, just of `worldTime` too) via `Hash` and `Noise`,
  never a stateful RNG, so generation order never matters and the default seed is fixed. Do not
  introduce `System.Random` or wall-clock time into generation — unpredictable-feeling outcomes
  (mushroom pie chance, which mushroom a villager gives) are rolled via `Hash` on a counter or
  identity instead. See `DECISIONS.md` for why this matters more than it looks like it should.
- **World units, not pixels.** All simulation is in world units, where one tile is
  `Atlas.Cell` = 16. Zoom is applied once by the camera matrix at draw time and nothing in the
  simulation knows about it.
- **Every dev affordance is an env var, not an argument.** `dotnet run` stays the way to play,
  and the headless runners can set one variable without fighting `--` forwarding.
- **Invariants go in `src/App/SelfTest.cs`.** Anything the game relies on but does not check at
  runtime — a layout computed independently in two places, a generator that must be
  deterministic, a bound on a tunable — belongs there as a `Check` with the reason in the
  method's doc comment.
- **Combat geometry is a pure function.** Whether a swing connects lives in `Core/Combat.cs`,
  not inside the entities. The F3 overlay draws the sword arc as the hit test actually computes
  it — the blade sprite is art and proves nothing.
- **Correctness is asserted; balance is reported.** `GAME_SOAK=1` asserts only that *doing
  nothing loses*. How long a real strategy survives is a design opinion, so it is printed, not
  turned into a passing check that would fail the next time someone tunes a constant.
- **Placement systems follow one pattern: a hashed lattice, queried on demand, with a small
  set of mutable exceptions.** `BoulderField` and `MushroomField` are pure (nothing to
  simulate). `EnemyField` and `TownField` add the minimum mutable state the mechanic actually
  needs (which cells are dead/broken/gifted, and the enemies currently near the player) and
  nothing more. When adding a new placed thing, look at whichever of these four it's most like
  before inventing a fifth pattern.

## Layout

```
Program.cs              entry point; env vars select the headless modes
src/Game1.Defs/         no dependencies — shared by the game AND tools/ArtGen
  Atlas.cs                the Sprite enum and the sheet layout
  Palette.cs              every colour the game commits to
  EnemyKind.cs             per-kind stats (health/speed/damage/radius/sprite) + Bosses rules
  Difficulty.cs            the six levels; Difficulties.Scale applies one to a kind
  Item.cs                  mushrooms/cooked food/beef: HealQuarters, BonusMaxQuarters,
                           CooksInto, RoastsInto, Lethal
  Hash.cs / Noise.cs       position-addressable randomness — the basis of all placement
src/Core/               engine
  GameConfig.cs            every tunable, grouped by system with a comment banner — start here
  Combat.cs                pure hit-test geometry (sword arc, circle-touch)
  Assets.cs / Audio.cs / Draw.cs / InputState.cs
src/Render/             Camera, SceneRenderer (draw-call counters + DrawWorldRect/DrawRoad)
src/Entities/           Player, Enemy, EnemyField, BoulderField, MushroomField, TownField,
                        Inventory, Projectile (also defines Pickup)
src/Screens/            IScreen, ScreenContext (navigation), TitleScreen, PlayingScreen
                        (by far the largest file — see DECISIONS.md before extending it further),
                        GameOverScreen, Boot
src/App/                MainGame + headless runners (Screenshot, Bench, SelfTest, Soak) + Dev
tools/ArtGen/           generates Assets/atlas.png from code
Assets/                 shipped raw, loaded at runtime — no content pipeline
```

`PlayingScreen.cs` has grown past 1000 lines by accretion (sword/bow → bosses → foraging →
towns → guards/sheep → house interiors). If you're adding another whole system to it, consider
whether it wants its own file the way `TownField` does, rather than another region in
`PlayingScreen`.
