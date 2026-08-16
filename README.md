# Game1

A top-down 2D survival game on MonoGame DesktopGL and .NET 8. Endless procedurally-placed
wilderness, wandering monsters, four bosses, a sword and a bow, foraging and cooking, and towns
with guards, villagers, and a house eater problem.

Read `CLAUDE.md` first if you're an agent picking this up — it has the commands, the ground
rules, and the layout. `DECISIONS.md` is the "why" behind the choices most likely to surprise
you. This file is the player-facing tour: what the game is and how the pieces fit together.

## Playing it

```sh
dotnet run
```

- **WASD** move, **SPACE** sword, **R** bow (hold), **F** eat, **C** cook, **G** roast, **T**
  talk, `-`/`=` zoom, **F3** debug overlay, **ESC** quit.
- Opens on a difficulty menu (**1**-**6**/arrows to pick, **SPACE** to start).
- Five hearts. Lose them all and the run ends; **SPACE** on the game over screen tries again on
  the same seed and difficulty, **T** goes back to the menu.

## What's actually in the world

Walking outward from spawn you'll cross, roughly in order of how often you meet them:

- **Wild enemies** — five kinds (blue slime, snake, treant, skull, and a shooting green
  slime), spawned on a hashed lattice, each with a "signature" stat difficulty leans on hardest
  (a snake gets *faster*, a treant gets *tougher*, rather than everything getting bigger evenly).
- **Boulders** — block movement and stop shots; nothing spawns inside a boulder.
- **Mushrooms** — two kinds (ember cap, dew cap), both worth a raw quarter-heart, but cooking
  them at a pot is where they diverge — see Foraging below.
- **Roads** — a dirt path from spawn to the nearest town, and one between each town and its
  nearest neighbour, so towns are findable by following a line rather than by luck.
- **Towns** — peaceful pockets. No wild enemies spawn inside one; the only hostile thing you'll
  find there is a house eater, and it looks *exactly* like a real villager. See Towns below.
- **Bosses** — not spawned by the world at all. Defeating enough of a kind (10 snakes, 6
  treants, or 8 skulls) summons its boss just off-screen. Full heal and a stash of arrows for
  beating one, and the counter resets so it can happen again.

### Combat

The sword is a cone (reach + half-arc), not a point — `Core/Combat.cs` is the actual hit test,
and F3 draws it live so "that should have hit" is answerable by looking, not guessing. Swinging
roots you in place, which is the entire cost of attacking. The bow is a separate, limited
resource: you start with 12 arrows, and the only way to get more is to defeat things (tougher
kinds pay better).

Health is capped by *time in contact*, not by how many enemies are touching you on one frame —
a hit starts an invulnerability window, so a crowd costs one heart per second, not one heart per
enemy. You flicker while it runs and get shoved clear, which is a chance to disengage, not just
cosmetic.

### Foraging and cooking

Raw mushrooms heal a flat quarter-heart regardless of kind — cooking is what makes them differ,
and it needs a cook pot, which only exists in a town:

| Raw | Cooked (at a pot) | Effect |
| --- | --- | --- |
| Ember cap | Roast ember | Full heart |
| Dew cap | Braised dew | +¼ max heart, **permanent** — until a hit burns it back down |
| *(either)* | 1% chance: Mushroom pie | Full heal **and** +3 max hearts, same permanent-until-hit rule |

Bonus max hearts have no timer. The only way to lose one is to get hit while you have it —
damage burns the bonus down before it ever touches your real, healable health. Once it's gone,
it's gone; there's nothing left to heal back.

There's a second, sharper-edged food chain: guards leave **meat** when they kill something (see
Towns). Cooking meat at a pot gives **beef** — and eating beef kills you, no exceptions. The
only way to make it safe is **roasting** it (`G`) at a **campfire**, a different structure from
the cook pot that only some towns have — never the very first one you find. Roasted beef fully
heals.

### Towns

Each town is a cook pot at the centre, five houses in a ring around it, and — around *that* — a
ring of 60 guards spaced so their circles overlap: there is no gap to walk through without
touching one. Some towns also have a campfire, opposite the pot.

- **Villagers** wander a slow loop near their house and give you one raw mushroom each, once
  ever, if you walk up and press **T** ("Take this.").
- **House eaters** use the *exact same sprite* as a villager — nothing in the art tells them
  apart. If one reaches a house, the house breaks and that specific eater becomes its
  "guardian," visibly the same, standing near the wreckage. A broken house keeps calling in
  reinforcements every few seconds until its guardian is defeated, which is also what repairs
  the house.
- **Guards** never move and never lose. Anything hostile that touches the ring — wild enemy,
  house eater, even a wandering boss — dies instantly and leaves meat. The player touching a
  guard becomes a **sheep** for 3 seconds: one quarter heart, so almost anything that touches
  you while transformed is fatal. Your real health is untouched and restored once it wears off,
  *if* you survive it.
- **Houses** can be walked into (broken or not) — you step into a small, fixed, enemy-free
  room with a door back out. Nothing outdoors is simulated while you're inside.

## The three engineering ideas worth understanding

### 1. No content pipeline

MonoGame normally compiles assets to `.xnb` through the Content Builder. This project skips
that: PNG, TTF and WAV files sit in `Assets/`, get copied next to the binary via the `.csproj`,
and are decoded at runtime by `src/Core/Assets.cs` — one `Texture2D.FromStream` call. Assets are
ordinary files; nothing has to be registered anywhere.

### 2. All art is generated from code

There are no hand-drawn images. `Assets/atlas.png` is written by `tools/ArtGen`, a pure function
of `src/Game1.Defs/Palette.cs` and the drawing code in `tools/ArtGen/Sprites.cs`. `Game1.Defs`
has no dependencies — not even MonoGame — so the tool and the game share the exact same `Sprite`
enum and atlas layout; neither can put something where the other won't look for it.

```sh
tools/art.sh                     # write Assets/atlas.png
tools/art.sh --preview /tmp/art  # sprites magnified over three backgrounds + a tiling check
```

Adding a sprite is two edits: one `Sprite` enum entry, one `case` in `ArtGen/Sprites.Draw`. Miss
the second and the generator throws instead of shipping a blank cell.

### 3. One texture, one draw call

`SpriteBatch` flushes to the GPU on every texture change, so *everything* drawn in the world
pass — including flat-tinted rectangles for roads, walls, and the debug grid — comes from the
single atlas via `Gfx.WorldRect`, never a second texture. The F3 overlay shows a live
texture-switch count that must read 1; `GAME_BENCH=1 dotnet run -c Release` measures frame cost
across a zoom sweep and reports it too.

## Working headlessly

Four of the five run modes never open a window — the reason a visual change is something you
look at, not something you reason about:

| Mode | Invocation | What it does |
| --- | --- | --- |
| Play | `dotnet run` | The only mode with a window |
| Screenshot | `tools/shot.sh out.png [warmup]` | One frame to an off-screen render target, saved as PNG |
| Self-test | `GAME_SELFTEST=1 dotnet run` | Invariant checks, no graphics device; non-zero exit on failure |
| Soak | `GAME_SOAK=1 dotnet run` | Plays a whole run unattended, checks it ends and restarts properly |
| Benchmark | `GAME_BENCH=1 dotnet run -c Release` | Frame cost across a zoom sweep |

Env hooks live in `src/App/Dev.cs`, all `GAME_`-prefixed: `GAME_SEED`, `GAME_DIFFICULTY`,
`GAME_TIME`, `GAME_ZOOM`, `GAME_DEBUG=1`, `GAME_AT=<tileX>,<tileY>`, `GAME_HOLD=<keys>`
(scripted, *mashed* input — see `Core/InputState.UpdateScripted`), `GAME_SCREEN=gameover|title`,
`GAME_WARMUP`, `GAME_AUTOCLOSE=1`.

```sh
GAME_DEBUG=1 tools/shot.sh /tmp/debug.png                # overlay already on
GAME_AT=-160,0 GAME_ZOOM=0.6 tools/shot.sh /tmp/town.png  # a known town, from outside
GAME_HOLD=Space tools/shot.sh /tmp/swing.png 260          # catch a swing mid-fight
GAME_SCREEN=gameover tools/shot.sh /tmp/over.png          # the losing screen, without losing
```

One thing worth knowing before you go hunting for a specific town or boss: everything
procedural is hashed from position (`Hash`, `Noise`), never a stateful RNG, so a given seed
always places the same things in the same spots. If you need to find one, a short Python script
that reproduces the hash (see the `Hash.U32` formula in `Defs/Hash.cs`) and brute-forces nearby
lattice cells is faster than walking there — `DECISIONS.md` has worked examples.

## Coordinates

- **World units** — the scale the art is authored at; one tile is `Atlas.Cell` = 16. All
  simulation lives here.
- **Screen pixels** — world units times the camera zoom, applied once by the camera matrix at
  draw time.

`Camera` rounds its translation to whole screen pixels before baking the matrix, or point
sampling makes the whole scene crawl as you walk.

## Layout

```
Program.cs              entry point; env vars select the headless modes
src/Game1.Defs/          no dependencies — shared by the game AND tools/ArtGen
  Atlas.cs                 the Sprite enum and the sheet layout
  Palette.cs                every colour the game commits to
  EnemyKind.cs               per-kind stats + boss trigger rules (Bosses)
  Difficulty.cs               the six difficulty levels and how they scale a kind
  Item.cs                       mushrooms, cooked food, beef — what eating/cooking/roasting do
  Hash.cs / Noise.cs               position-addressable randomness
src/Core/                engine: Assets, Audio, Draw/Gfx, GameConfig (all tunables), InputState,
                          Combat (pure hit-test geometry)
src/Render/               Camera, SceneRenderer (draw-call counters live here)
src/Entities/              Player, Enemy, EnemyField, BoulderField, MushroomField, TownField,
                          Inventory, Projectile
src/Screens/                IScreen, ScreenContext, TitleScreen, PlayingScreen, GameOverScreen
src/App/                     MainGame + headless runners (Screenshot, Bench, SelfTest, Soak) + Dev
tools/ArtGen/             generates Assets/atlas.png from code
Assets/                  shipped raw, loaded at runtime
```
