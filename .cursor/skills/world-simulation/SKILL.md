---
name: world-simulation
description: >
  Makes Willow Creek hold up as a real place for the people in it: where objects stand, how big they
  are, what is solid, what is in front of what, and how doors, seats, props and people behave, with
  a video playtest checklist. Use when adding or moving a prop, wall, door, map or NPC, writing a
  schedule, drawing world art, or when something floats, clips, blocks nothing, blocks thin air,
  sorts wrongly or makes no sense in the world. Not for contact, attack and step maths
  (`physics-tuning`), making art files (`create-game-assets`) or framing (`camera-systems`).
---

# World simulation for School Rush

Treat every map as a real building that people live in. A prop is there because someone put it
there, it stands on the floor, it takes up room, and people go round it. If a player asks "why is
that there?" or "how did he get past that?", the world needs an answer.

The feel is warm and homely, in the spirit of Stardew Valley and Sun Haven: worn paths, leaves under
the tree that dropped them, a cop's trunk at the foot of a school bed. Realism serves that warmth.
It means the world makes sense to the characters, not that it looks grim or photographic.

`physics-tuning` owns how bodies move and touch. This skill owns what they move among.

## When to use

- Adding, moving or resizing a prop, wall, doorway, sign, tile pattern or whole map.
- Giving an NPC a place to be, or a scene somewhere to happen.
- Someone walks through furniture, stops at nothing, stands on a table, or is drawn over a roof.
- Checking a finished map before review.

## Who owns what

| Question | Owner |
|---|---|
| A prop's footprint, solids, depth line, art, and the side it is used from | `PropCatalog` |
| Where props stand on a map, its tiles, doors and daily schedules | `WillowCreekWorld` |
| Which props are in a zone now, and what is in reach | `PropLayout` (`For`, `IsWithinReach`) |
| Actor and tile sizes, feet, seats, sort lines | `WorldGeometry` |
| How people get from one place in their day to the next | `NpcWalks` |
| Walls, ground edges, wall decor, shadows, draw order | `ZoneRenderer`, `Act1Fixtures` |

Drawing, collision, sorting, reach and the dorm editor all read the same `PropCatalog` entry. Fix a
wrong prop there. Never patch one map, or copy a size into other code.

## Workflow

1. **Say what it is in the world.** Who put it there, who uses it, from which side, and how do they
   get to it? If there is no answer, leave it out.
2. **Look first.** Film the map as it is (see the checklist) and note the time of each fault.
3. **Place it by the rules below**, and change the shared definition before the single map.
4. **Add a test** that fails without the fix. `ZoneLayoutTests`, `PropCatalogTests` and
   `NpcWalkTests` already loop over every zone, prop and hour, so a new prop is often covered.
5. **Film it again** over the same route and compare the same moments.

## Rules

### 1. Placement

- Everything rests on something. Floor props stand on floor, wall props hang on a wall face, flat
  props lie down. `PropMount` says which.
- Furniture backs onto walls or groups with what it serves: chairs at desks, planters by doors, a
  bin near food. Loose items keep to edges and corners.
- Keep every route at least one clear tile wide, and two where people pass or fight.
- A wall item must fit on the wall it hangs on. If it is taller than the wall, build the wall
  taller. Don't let it stick up over the floor behind.
- Ground wear follows feet and weather. Paths lead to doors, trodden earth rings a stall, and
  leaves lie under trees. Never use a repeating pattern such as `(x + y) % 3` for wear.
- Repeats need a reason. Six windows are a school front; six identical oil stains are a mistake.

### 2. Scale

One tile is 32 px, about a metre. A standing person is 54 to 60 px tall in a 32 x 64 cell, with
feet 0.56 x 0.22 tiles.

| Thing | Against a person | Sprite height now in use |
|---|---|---|
| Door | Taller than the tallest person | 62 px, 1 tile wide; main doors 2 tiles |
| Chair | Up to the hip, back included | 30 px |
| Desk, counter | Waist high, with its top showing | 36 to 50 px |
| Locker, wardrobe, vending machine | A head taller | 66 to 72 px |
| Indoor wall face with something on it | Room for the whole item | 2 tiles |
| Tree | Close to twice as tall | 100 px |
| Water tower | More than twice as tall | 136 px |

Compare new art with Sam standing next to it at game scale, never on its own.

### 3. What you see is what you bump into

- A solid covers the base of the object, where it meets the floor. The upper part is only a
  picture, so people can walk behind it.
- The solid is as wide as the art at floor level. Overhangs such as leaves, awnings and signs are
  not solid.
- Anything that looks like it would stop you, stops you: empty chairs, crates, posts, a boiler.
- Nothing else does. Open floor is always open, and an arch is two posts with a gap.
- A deep object (bed, stall) is solid over its whole depth, so nobody stands on its far end.
- Leave no slit that feet can enter and not leave.

### 4. Depth

- Sort by where things touch the ground. People use `WorldGeometry.ActorSortY`, props use their
  part's `Anchor`, tall wall tiles use their bottom edge.
- North of an object is behind it, south is in front. Test both sides of every new prop.
- Order: floor, flat props, contact shadows, then everything standing sorted together, then tints,
  then names and prompts.
- Something tall enough to hide a person sets `FadesWhenBehind`.
- A wall shows a face only where there is floor to its south. Elsewhere you see its top.
- If one prop has a near and a far part, give it two `PropPart`s with their own anchors, like the
  chair whose back covers a sitter.

### 5. Grounding

- Everything standing has a soft contact shadow at its base, drawn with
  `Act1Fixtures.DrawShadow` or `DrawActorShadow`. No hard ovals or outlined boxes.
- The shadow is as wide as the base. A tree also shades the ground under its leaves.
- Walls throw a thin strip of shade on the floor at their foot.
- Light falls from above, so shadows sit under things and don't stretch to one side.

### 6. Cause and effect

- **Doors.** A doorway goes somewhere, looks like a door from both sides, and you come out of the
  matching one facing away from it. A locked door shows its lock.
- **Seats.** People sit facing what the seat faces, and get up before they walk off.
- **Reach.** You use an object from its front and never through a wall. Set `UseSide` for anything
  with a back. People can be spoken to across a desk, but not through a wall.
- **People.** Nobody appears, vanishes or jumps while a player can see them. Change the schedule in
  `WillowCreekWorld.ScheduledPlacement` and `NpcWalks` walks them there through real doors. A new
  way off the map needs an exit in `NpcWalks`. Only cuts, fades and new days may place people
  directly, with `RpgSimulation.RefreshNpcSchedules`.
- **Paths.** People walk round furniture and each other, stop when spoken to, and never stand in a
  doorway for long.
- **Time.** Windows darken and classes end. If the hour changes what a place is for,
  its people and props change with it.
- **Story.** Objects keep their history. The case that held the badge stays empty.

## Video playtest checklist

Play and film every visual change, and give the film to Opus 5.6 High for the visual check. Stills
and tests support the film. They don't replace it.

```bash
export PATH=$HOME/.dotnet:$PATH
dotnet build tools/PlaytestProbe -c Release -p:RestoreSources=https://api.nuget.org/v3/index.json
xvfb-run -a dotnet tools/PlaytestProbe/bin/Release/net8.0/PlaytestProbe.dll walk /tmp/after.mp4
```

`walk` drives a player through every Act 1 map with ordinary key presses. The strip under the picture
says what is being checked and which key is held, and the log prints where a push stopped and what was
in reach. It needs `ffmpeg`. Add new places to the route in `WalkthroughProbe`. Make the "before"
film from the old code with the same route.

Look at frames, not only the log: `ffmpeg -ss 42 -i after.mp4 -frames:v 1 frame.png`. Take at least
one frame per caption, and four a second where something moves. For each map, answer with a time code:

1. **Solid:** push into every kind of prop from each open side. Does Sam stop where the art starts?
2. **Open:** cross all the floor that looks open. Does he ever stop at nothing?
3. **Behind and in front:** pass north and south of each tall prop and wall. Is the right one on top?
4. **Grounded:** does anything float, lack a shadow, or stand half in a wall?
5. **Scale:** is any door shorter than a person, or any chair as big as a desk?
6. **Reach:** stand behind walls and benches. Is the prompt only for things you could touch?
7. **Doors:** does each one bring you out of the matching door, facing the right way?
8. **People:** stay for a change of hour (13:00 in the hallway is the busiest). Does everyone walk
   out by a door, round each other and the furniture?
9. **Sense:** pause on each map for ten seconds. What would a visitor find odd? Does it feel like
   somewhere you would want to spend an afternoon?

Also run `shots <folder>` for solids drawn in red over the art, and `story <folder>` if a scene is set
where you changed something. `physics-tuning` explains both.

A fix counts as done when its own frame in the "after" film shows it. Report the fault, the time code
in both films, and anything you could not check.

## Gotchas

- **A solid copied from the picture's full height** makes a wall of thin air behind the object.
- **An invisible blocker added to stop one bad route** hides the real fault. Fix the footprint.
- **Moving a wall or prop breaks scenes and followers.** Scene marks, schedules and Danny's path all
  depend on the floor plan. Run all tests and `story`.
- **Half-transparent pixels turn dark or glow.** Textures load without premultiplying, so save soft
  shadows and edges premultiplied, as `tools/build_world_fixtures.py` does.
- **A checked still can hide a fault in motion.** Sorting pops, jumps and jitter only show on film.
- **Realism that costs comfort.** A true-to-life corridor may be too narrow to dodge in. Keep the
  logic, and give people room.

## Related skills

- `physics-tuning`: feet, movement, sweeps, contact and hits. Use both when a solid changes.
- `create-game-assets`: making art at the right scale, with a base line and provenance.
- `camera-systems`: what part of the map is in view.
- `game-feel`: dust, footsteps and shake on top of a world that already makes sense.
- `audio-design`: what a place and its surfaces sound like.
- `game-ui-ux`: names, prompts and panels, which must not cover what they describe.
