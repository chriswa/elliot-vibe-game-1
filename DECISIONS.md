# Decisions and traps

This is the "why," and the "watch out," for choices in this codebase that are not obvious from
reading the code once. `CLAUDE.md` has the ground rules; this file is the history and the
sharp edges. Written for whoever (human or agent) touches this next.

## Test coverage is deliberately partial — know what's covered

`src/App/SelfTest.cs` has ~40 checks, but they only cover the *original* skeleton-era systems:
sprite/atlas layout, hash determinism and uniformity, tileable noise, camera zoom bounds, sword
arc geometry, enemy-field determinism, and the health/invulnerability/death rules.

**Towns, guards, sheep, house interiors, beef/campfires, mushroom pie, bosses, and the bow have
no self-test or soak-test coverage.** This isn't an oversight — partway through development the
project owner explicitly asked for fast iteration over test coverage ("don't do a whole bunch of
testing... I'm going to test"), so every feature after that point was verified by hand via
`tools/shot.sh` screenshots and manual play, not by adding `Check`s. If you're refactoring any
of those systems, there is nothing automated to catch a regression — screenshot before and after,
the way the commits that built them did.

`GAME_SOAK=1` still only exercises the base loop (stand still → die → game over → restart → die
again). It does not touch towns.

## Difficulty scales the *signature* stat harder than everything else

`Defs/Difficulty.cs`: each enemy kind has one `Trait` it's built around (Speed, Health, Damage,
or Fire). A difficulty's `Signature` multiplier only applies to that one stat; everything else
gets the milder `General` multiplier. Difficulty is deliberately *not* "everything gets bigger" —
harder means each kind becomes more itself (a snake gets faster, not tougher). If you add a kind,
give it exactly one signature trait, or `Difficulties.Scale` will apply `General` to a stat that
should have scaled harder.

There is intentionally no difficulty between Hard and Nightmare — Nightmare is a step off a
cliff, not the next rung on a ladder. Don't "smooth the curve" by inserting one unless asked.

## Wild-enemy density has a tipping point, not a slope

`GameConfig.EnemyDensity` interacts with `EnemyActivateRadius`: everything inside the activation
disc converges on the player and nothing ever loses interest. The number that matters is not the
density but the *count of cells inside the activation disc* — halving density alone barely moves
survival time, because the disc is still full of things converging. If you're rebalancing
difficulty, use `GAME_SOAK=1 GAME_HOLD=<keys>` to measure actual survival time before and after;
reasoning about the density number alone will mislead you.

## `Enemies.IsBoss` and house eaters share a sentinel — check kind first

Bosses are identified by `SpawnWeight <= 0f` (they're placed deliberately, never rolled by the
wild lattice's weighted table). **House eaters are also `SpawnWeight: 0f`**, for the same
reason — they're never rolled by the wild table either, only forced by `EnemyField.KindAt`
inside a town's peace radius. That means `Enemies.IsBoss(EnemyKind.HouseEater)` returns `true`.

`PlayingScreen.Defeat()` checks `enemy.Stats.Kind == EnemyKind.HouseEater` **before** it checks
`Enemies.IsBoss(...)`, specifically to avoid a house eater kill triggering the boss-defeat path
(full heal, "DEFEATED" banner, removal from `_bosses`). If you add another kind with
`SpawnWeight: 0` that isn't a boss, it needs the same early check, in the same order.

## House eaters and villagers share a sprite — and now share mobility too

`EnemyKind.HouseEater`'s `Sprite` field is `Sprite.Person` — the literal same atlas cell a
town's real villagers draw with. This was a deliberate design change (originally house eaters
had distinct rat art; the project owner asked for them to be indistinguishable from villagers).
The whole point is that nothing in the art tells them apart.

**This means anything that would visually distinguish the two defeats the mechanic.** When
villagers were first added they stood still while house eaters (as `Enemy` objects, chasing the
player) visibly moved — an instant tell. The fix was giving villagers a slow wander, driven by
`Hash` + `worldTime` (no stored state, same determinism rule as everything else) at a pace
slower than a house eater's actual chase speed, so movement alone still can't be used to spot
one. If you touch either villager or house-eater behaviour, keep this property: a screenshot of
one standing still should never be distinguishable from the other.

## The guard ring is one distance check, not 60

`TownField.TouchesGuardRing` doesn't iterate the 60 individual guards. `GuardsPerTown`,
`GuardRadius`, and `TownGuardRingRadius` are chosen so consecutive guards' circles overlap
(`2 * R * sin(pi/N) < 2 * GuardRadius`), which means the ring is a solid annulus by
construction — "is this point between `ring - guardRadius` and `ring + guardRadius` from the
town centre" is exactly equivalent to "does this point touch some guard," and it's one
subtraction and a compare instead of 60. **If you change any of the three constants, re-check
the chord inequality** (the derivation is in the doc comment on `GameConfig.GuardsPerTown`) —
get it wrong and the ring silently grows gaps that nothing will flag, because the band test
doesn't know it stopped being exact.

Guards themselves are undrawable individually for gameplay purposes — `Visible()` still
enumerates all 60 per town for *drawing*, using the same evenly-spaced (no jitter) formula as
the touch test, so the two agree visually and mechanically.

## `GAME_AT` changes what "the first town" means — a real testing trap

`TownField`'s constructor takes `spawn` and, from it, finds the nearest town once and remembers
its cell (`_firstTownCell`) — the one that never gets a campfire (see below), and the one the
spawn road connects to. `PlayingScreen` passes the *same* `spawn` value to both `new Player(...)`
and `new TownField(seed, spawn)`.

`GAME_AT=<tileX>,<tileY>` overrides `Dev.StartTile()`, which becomes that `spawn` value. **This
means using `GAME_AT` to teleport near a second town does not let you test that town as
"non-first" — the game will treat wherever you teleported to as the new "first town,"** since
that's now the nearest town to the (fake) spawn. This bit during development: a screenshot meant
to show a second town's campfire showed none, because teleporting onto it made the game think
*it* was the first town.

To actually test something at a distance from the real first town, either don't set `GAME_AT`
and use `GAME_HOLD` with enough warmup frames to walk there, or pick a different `GAME_SEED`
where the thing you want to look at is close to real spawn (a short brute-force search over
seeds, reproducing the hash in Python — see below — is faster than a multi-thousand-frame walk).

## House interiors reuse `Player.Position` as room-local coordinates

Walking into a house doesn't switch to a different `IScreen` — it's simpler to keep everything
in `PlayingScreen` and just change what `Update`/`Draw` do while `_insideHouse` is set. The
room is small (`HouseInteriorSize` = 140 world units) and centred on the origin, and
**`_player.Position` is reused to mean "position within the room," not a real outdoor
position**, while indoors. The real exterior position is stashed in `_exteriorReturn` and
restored (with a push clear of the entry radius — see below) on exit.

**This means no outdoor system may read `_player.Position` while `_insideHouse != null`.**
Room-local coordinates are small numbers (roughly -70..70) that can coincidentally land near
real structures if a house happens to be close to world-origin-ish coordinates. Concretely:
`BoulderField.Resolve`, `EnemyField.Update`, `TownField.IsNearCookPot`/`IsNearCampfire`, and
`TownField.NearestHouse` must never be called with the player's position while indoors — they'd
silently query the real outdoor world at coordinates that don't mean what they look like they
mean. `Update()` branches to `UpdateInsideHouse` before any outdoor system runs; `DrawHud`'s
inventory hint explicitly guards its cook-pot/campfire checks with `_insideHouse == null`. If
you add a new outdoor spatial query, it needs the same guard.

**Death is checked before the indoor branch, not after.** Beef is lethal even indoors (there's
no reason it shouldn't be), and `UpdateInsideHouse` never checks `IsAlive` — it doesn't need to,
because `Update()` already routed dead players to the death-handling branch first. If you
reorder the top of `Update()`, keep the `!_player.IsAlive` check ahead of the `_insideHouse`
check, or dying inside a house soft-locks the run (stuck in `UpdateInsideHouse` forever, which
has no death handling of its own).

**Exiting pushes the player `HouseEnterRadius + 6` units from the house, away from the
direction they entered from** — not back to the literal saved position. The saved position
*is* inside the entry radius (that's how you triggered entering in the first place), so
restoring it verbatim would re-trigger entry on the very next frame. This is also why exiting a
house that happens to sit close to a town's guard ring can immediately turn you into a sheep —
that's a real, accepted interaction, not a bug: the push can land you inside the ring band if
the house was already near its outer edge.

## Bonus max hearts are damage-limited, not time-limited

This was a deliberate reversal mid-project: bonus max hearts (from braised dew or mushroom pie)
originally decayed on a timer. The project owner changed the rule to "no time limit, you just
can't heal them back" — implemented as: a hit burns `BonusQuarters` down by the damage amount
*before or alongside* reducing real `Quarters`, permanently shrinking `MaxQuarters`. There is no
`BonusLeft` field or countdown anymore; if you see a HUD or comment referencing a bonus timer,
it's stale. `Player.TryHit` is the only place bonus quarters are ever reduced.

## Nothing here uses `System.Random` — including gameplay rolls, not just world gen

The "determinism" rule in `CLAUDE.md` is usually framed around world generation (terrain,
enemy placement) reproducing identically for a given seed. It's applied more broadly than that
in practice: the 1% mushroom-pie chance, which mushroom kind a villager gifts, and which
mushroom kind a house eater drops are all rolled via `Hash.Float01` keyed by a per-run counter
or an entity's identity (its lattice cell), never `System.Random`. Follow the same pattern for
any new "feels random" outcome — it costs nothing and keeps `GAME_SEED` meaningful for
literally everything that happens in a run, not just terrain.

## Locating a specific thing in an infinite hashed world

Because everything is placed by hashing lattice coordinates (`Hash.U32` in `Defs/Hash.cs`), the
fastest way to find/screenshot a specific town, boss trigger, or rare structure during
development is reproducing that hash in a throwaway Python script and brute-forcing nearby
lattice cells, rather than walking there in the game. Worked example (used repeatedly while
building towns/roads/campfires):

```python
def rotl(h, n): return ((h << n) | (h >> (32 - n))) & 0xFFFFFFFF
def u32(x, y, seed):
    h = (seed * 2654435761) & 0xFFFFFFFF
    h ^= (x * 2246822519) & 0xFFFFFFFF
    h = rotl(h, 13)
    h ^= (y * 3266489917) & 0xFFFFFFFF
    h = (h * 668265263) & 0xFFFFFFFF
    h ^= h >> 15
    h = (h * 2246822519) & 0xFFFFFFFF
    h ^= h >> 13
    return h & 0xFFFFFFFF

def to_i32(u): return u - 0x100000000 if u >= 0x80000000 else u
def float01(x, y, seed): return (u32(x, y, seed) >> 8) * (1 / 16777216)
```

Match the seed XOR-ing each system does (e.g. `TownField` uses `seed ^ 0x6A09E667` as its base,
then XORs again per sub-purpose — `Centre`, `HasCampfire`, etc. each have their own constant).
Read the relevant `Field` class to get the exact constants; they're all inline hex literals.
Remember `unchecked((int)0x...)` casts matter for constants above `int.MaxValue` — mask with
`& 0xFFFFFFFF` after any XOR in Python to keep the bit pattern correct before converting back to
a signed 32-bit value with `to_i32`.

## A few smaller things worth knowing

- `GameConfig.RoastTime = CookTime` and `CampfireUseRadius = CookPotUseRadius` are literal
  references to other constants in the same class, not independent knobs that happen to match.
  Change `CookTime` and roasting speed moves with it unless you split them out on purpose.
- `RoadSearchCells` does double duty: it's both how far a town looks for its nearest neighbour
  (to draw one road) and how far around the camera towns are considered at all for drawing a
  road. The two have to agree — a road's midpoint can be up to that far from its nearer
  endpoint, so scanning any smaller radius around the camera could miss a road passing directly
  through the current view.
- Mutual-nearest-neighbour town pairs get their connecting road drawn twice (once from each
  town's perspective) rather than deduplicated. This is an accepted, deliberate simplicity
  trade-off, not a bug — a redundant draw call was judged cheaper than the bookkeeping to avoid
  one.
- `PlayingScreen.cs` is over 1000 lines and growing by accretion as each new mechanic gets
  bolted on. Before adding another whole system to it, check whether it deserves its own file
  the way `TownField` does — most new placement/interaction systems have followed that pattern
  (`BoulderField`, `MushroomField`, `EnemyField`, `TownField`), and `PlayingScreen` mainly wires
  them together plus draws the HUD.
