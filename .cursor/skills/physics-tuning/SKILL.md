---
name: physics-tuning
description: >
  Movement, collision and combat-contact rules for SchoolRush's C# MonoGame simulation, with a
  playtest checklist. Use when people overlap, get stuck, slide or jitter, a hit does not match its
  warning, fast moves skip through things, or when changing walking, attacks, charges, knockback or
  colliders. Not for where props stand, their footprints, depth or shadows (`world-simulation`),
  screen shake or hit-stop feel (`game-feel`), camera follow (`camera-systems`) or HUD layout
  (`game-ui-ux`).
---

# Physics tuning for SchoolRush

There is no physics engine here. `SchoolRush.Core` moves foot boxes over a tile grid and is the
only place that decides contact; `SchoolRush` draws the result. Most bugs come from two pieces of
code holding different ideas of the same shape, or from a move that skips the ground in between.

This skill owns how bodies move and touch. `world-simulation` owns the place they move in: what is
solid and why, footprints that match the art, what is in front of what, and where people spend their
day. If someone stops at thin air or walks through a chair, fix the prop there, not the movement here.

## Units

- Positions are in tiles; one tile is 32 px (`Constants.TileSize`).
- A person's `WorldX/WorldY` is mid-body. Their feet are at `WorldGeometry.FootY(WorldY)`, and
  the solid part is `WorldGeometry.FootBox`. Draw ground effects at the feet, not at `WorldY`.

## Before changing anything

1. Reproduce it in a test or a probe capture (see the checklist), and note the number.
2. Find which row of the table below owns it. Change one value at a time.
3. Rerun the same check, then the fight numbers if combat was touched.

| Question | Owner |
|---|---|
| What is solid, can feet stand here, move and slide | `ZoneCollision` |
| Is the straight line walkable or in sight, where does it stop | `ZoneSweeps` |
| Which people block, nudge or ignore each other, and how they part | `ActorBodies` |
| Walk animation, knockback, facing from movement | `ActorMotion` |
| Walking to the next place in their day, round people and through doors | `NpcWalks` |
| Where an attack hits, for both sides | `CombatShapes` / `StrikeShape` |
| Presses made during a freeze or a busy moment | `CombatInputBuffer`; `GuestInput` for LAN |

Get solids from `ZoneCollision.GetColliders(zone, state)`. Never copy a prop's size into other code.
The sizes themselves live in `PropCatalog`; `world-simulation` has the rules for them.

## Rules

### 1. The step

The game already runs at a fixed 60 steps a second: MonoGame's `IsFixedTimeStep` default is on.
`SchoolRushGame.Update` caps a step at 0.05 s and `CombatSystem.Step` at 0.1 s, so a hitch gives
slow motion, not a jump. Check this first; it rules out most "depends on frame rate" theories.

- Move things only in Core, using the `dt` passed in. Drawing must never change a position.
- A plain `position += velocity * dt` with decaying velocity covers a different distance at another
  step length. Use `ActorMotion.StepKnockback`, which gives the same distance at any.
- Tests may step at 30, 60 or 144 a second. The results should agree.

### 2. Fast moves

Never assign a destination. Cross the ground over several steps and test the part covered in each.

```csharp
var (endX, endY) = ZoneSweeps.Cast(zone, enemy.WorldX, enemy.WorldY, targetX, targetY, colliders);
var swept = CombatShapes.Lane(fromX, fromY, enemy.WorldX, enemy.WorldY);   // this step only
```

A charge hits each person at most once (`DashMetPlayerIds`), and stops at walls.

### 3. Who blocks whom

`ActorBodies.Between(a, b)` is the whole table. Add a `BodyLayer` rather than an `if` elsewhere.

| | Player | Enemy | Bystander, follower |
|---|---|---|---|
| Player | nudge | block | nudge |
| Enemy | block | block | ignore |

Rolling players, charging enemies and downed players ignore everyone.

- Only walls and props may stop someone for good. People outside fights only nudge, so nobody can
  seal a doorway. In a fight, a dodge must always get out of a corner.
- Every push goes through `ZoneCollision`, so nobody is shoved into a wall.
- `Between` must give the same answer both ways round.

### 4. Hits and warnings

One `StrikeShape` decides the hit and paints the warning: `CombatRenderer` asks
`StrikeShape.Contains`. Never draw a separate circle for an attack. Red ground always means "step
out of here", so a move that cannot be avoided must not use it. All hits also need
`ZoneSweeps.HasClearLine`. Enemies follow their target during wind-up, then commit for the last
`EnemyAimLockSeconds`; keep that long enough to step aside.

### 5. New state

Saves and LAN snapshots serialize the whole `GameState`. Give new fields public setters and
defaults that are safe when an old save lacks them.

## Playtest checklist

Run from the repo root. If the SDK pinned in `global.json` is not installed, leave that file alone:
run the same commands from a folder outside the repo, with full paths.

**1. Rules**

```bash
dotnet build SchoolRush.sln -c Release
dotnet tests/SchoolRush.Tests/bin/Release/net8.0/SchoolRush.Tests.dll
```

Look for `Failed: 0`. `PhysicsRegressionTests` holds one test per past bug and
`PhysicsContractTests` the rules above. Add a test for each fix and see it fail without the fix.

**2. Fight difficulty**, before and after any combat change

```bash
dotnet run --project tools/PlaytestProbe -c Release -- fights 300
```

Compare win rate, seconds and health left. Every bot must lose `EarlyBullyAmbush`
(`RoccoFinisher` guarantees it), and every bot must win `GangHangoutRaid`. `RooftopShowdown` and
`SchoolFairFinale` are three rounds with something to do in each: the average and skilled bots win
nearly always, and the brawler, who only swings, should lose. The probe has no retries; the game
puts the player back at the round they reached with full health. The bots are scripts: use them to compare two versions, not to
judge how hard a fight feels.

**3. Film**

```bash
xvfb-run -a dotnet run --project tools/PlaytestProbe -c Release -- walk /tmp/walk.mp4
```

Film before and after every change to movement or solids, and have Opus 5.6 High check the frames.
`world-simulation` has the full video checklist. For movement, look for sliding feet, jitter against
walls, snagging on corners, and people who pass through each other or get stuck in doorways. The log
prints where each push stopped, so compare those numbers too.

**4. Pictures**

```bash
xvfb-run -a dotnet run --project tools/PlaytestProbe -c Release -- shots /tmp/shots
```

These freeze the moments a film goes past too fast. Leave out `xvfb-run -a` on a machine with a
display. Open and check:

- `zone-*.png`: red solids sit under the art, with no red over open floor; green exits are
  reachable; cyan and yellow foot boxes are clear of red.
- `bodies-*.png`: no two people share the same feet.
- `charge-*.png`, `swing-*.png`: Sam stands outside the warning and has taken no damage.
- `reach-*.png`: the slash stops short of Rocco and he has taken no damage.
- `torch-sneaking.png`: the bright part of the beam ends before Sam.
- `exit-during-fight.png`: the door reads LOCK.
- `finale-opening.png`: Victor starts dry.
- `rocco-finisher-*.png`: Rocco glows gold, is in the air, then Sam is flat. No red warning, because it
  cannot be dodged.

**5. Script**

```bash
tools/record-playtest.sh tools/playtests/toolkit-tour.txt tour.mp4
```

Write a short script that jumps to the place you changed and turns on the physics view (F10), which
draws the simulation's own boxes and attack shapes. `SchoolRush --help` lists the script words. The
README's Playtesting section has the rest of the tools.

**6. By hand**: start with `--dev`, walk into each person from all four sides, fight with your back in a corner, and
press attack or dodge during the freeze after a hit. For LAN, repeat as the guest.

## Common traps

- Someone placed inside a prop never gets out by walking. Use `ZoneCollision.NearestFree` when
  placing people.
- Comparing `WorldX/WorldY` distance with a shape drawn at the feet puts it half a tile out.
- Fixing input or reach changes difficulty. Retune health or damage and show the fight numbers.
- `default(RpgInputState)` selects hotbar slot 0. Start from `HotbarSelect: -1` for "nothing pressed".

## Related skills

- `world-simulation`: footprints, reach, depth, shadows, schedules and the video checklist.
- `game-feel`: hit-stop, shake and squash, which never change where a body is.
- `camera-systems`: following a body smoothly.
- `create-game-assets`: art whose base matches its solid.

---

Adapted from `physics-tuning` in awesome-gamedev-agent-skills v3.1.0, Apache-2.0. See `../LICENSE`,
`../NOTICE` and `../SOURCE.txt`.
