# School Rush

Native C# / MonoGame DesktopGL rewrite of School Rush for Windows, Ubuntu and Mac (.NET 8).

Run a classroom, arrange furniture around the daily forecast, teach a 60–75 second period, survive the hallway bell, then sit Exam Day and pick upgrades. Solo play pits you against a quirky AI rival teacher. Two players can host or join a LAN room with a 4-letter code.

## Download and play

Every change to `main` puts new builds on the [latest release](https://github.com/zirikii/schoolrush/releases/tag/latest). Each one is the whole game, with nothing else to install.

| Computer | Download | First start |
| --- | --- | --- |
| Windows 10 or 11 | `SchoolRush-win-x64-selfcontained.zip` | Extract everything, then open `SchoolRush.exe`. If SmartScreen appears, choose More info, then Run anyway |
| Ubuntu 22.04 or newer | `SchoolRush-linux-x64.tar.gz` | `tar -xzf SchoolRush-linux-x64.tar.gz`, then `./SchoolRush/SchoolRush` |
| Mac with Apple silicon, macOS 12 or newer | `SchoolRush-mac-apple-silicon.zip` | Open the zip, move `SchoolRush.app` to Applications, and see below |
| Mac with Intel, macOS 12 or newer | `SchoolRush-mac-intel.zip` | Same as above |

macOS blocks the first start because the game is not notarized by Apple. Open it once, then choose System Settings > Privacy & Security > Open Anyway. Running `xattr -dr com.apple.quarantine /Applications/SchoolRush.app` in Terminal does the same. The first time you host or join a LAN room, macOS asks to use the local network; choose Allow.

Saves and settings are kept apart from the game, so a new download carries on where you left off:

- Windows: `%LOCALAPPDATA%\SchoolRush`
- Ubuntu: `~/.local/share/SchoolRush`
- Mac: `~/Library/Application Support/SchoolRush`

## Controls

- Title: type a teacher name, Left/Right or click Subject to cycle, Enter or Solo vs AI Rival to start
- Layout puzzle: drag furniture, R or the floating Rotate button to turn the selected piece, click a student then a desk to seat or swap, Ring Bell / Enter / Space to start the period
- Live class: WASD or arrows move, Shift dash, Space interact / help, Q pop quiz, click a nearby student to help
- Exam Day: wait for the score reveal in the centered window, click an upgrade card, R or Reroll spends 40 gold, G or Gadget spends 80 gold, then Start Term
- Year: four terms, then a Year Finale. Enter starts the next year
- First term shows a dismissible parchment hint near the object it talks about
- Esc, E, or Tab opens the pause menu (Case Board, Skills, People, Campus Map, Dorm & Bag, Settings)
- J, or a click on the badge under the clock, opens the Student Planner: A/D or 1 to 5 turn the page, W/S pick a line of today's list and Space opens the page about it. J or Esc puts it away. The key can be changed in Settings
- F11 or Alt+Enter switches full screen on and off anywhere; the title screen and Settings have it too. On a Mac, where F11 shows the desktop, use Ctrl+Cmd+F or Option+Enter
- Ctrl sneaks. On a Mac, Option does too, because Ctrl with an arrow key switches spaces
- The window can be resized or maximized, and its size and mode are remembered
- Settings covers volume, mute, window size, full screen, and key bindings
- M toggles audio
- Customize on the title screen, the Dorm Room wardrobe, or the pause menu opens the character customizer: arrows or WASD choose, Tab changes page, Q and E turn the preview, Space walks, N edits the alias, R randomizes, X resets, Z undoes, Enter keeps the look, Esc goes back
- Talking: words appear as the character says them. Space or a click shows the rest of the line, then turns the page
- Story scenes: W/S and Space or 1 to 3 or a click answers, here and when a talk gives you a choice. Backspace skips a scene you have already seen once. The scene still stops for its questions. Some goals ask you to hold a key, such as S to read a crib sheet. In co-op both players watch, and whoever started the talk answers
- Songs: A, S and D, or the arrow keys, play the low, middle and high notes when they reach their rings. Cozy Easy needs only Space. A click on a lane works too. In the song book, W/S picks a song, Left/Right an instrument, E turns Cozy Easy on or off, M makes the recital a medley, Space practises, R starts the recital and U upgrades the room
- Controller: left stick move, A help, X quiz, B dash, Y opens the Student Planner (outside a fight), Start or Back opens the menu, LB/RB change tabs

## Run from source

Requires the .NET SDK named in `global.json` (8.0.428, or a newer 8.0 patch). The commands are the same on every system, and need no internet.

```bash
dotnet build SchoolRush.sln -c Release
dotnet test SchoolRush.sln -c Release
dotnet run --project src/SchoolRush -c Release
```

Optional flags:

- `--mute`
- `--capture-final <folder>` saves a picture of the main places in the game, then exits
- `--self-check <folder>` tries drawing, the lighting, window modes, the mouse, sound, saving and a LAN room on this computer, writes pictures and `self-check.json`, then exits. The exit code is 1 if anything failed

- `--capture-render <folder>` saves six places at set times of day, for comparing the picture between two versions
- `--graphics full` always lights the world, and `--graphics classic` never does. Without either, the game times the lighting when it starts and uses it if there is still room for 60 frames a second

If the machine has no sound device, the game says so in the terminal and continues silently.

## Publish

Name the platform to get a complete game that needs no .NET installed. The first time, this downloads the .NET runtime for that platform from nuget.org.

```bash
dotnet publish src/SchoolRush -c Release -r win-x64
dotnet publish src/SchoolRush -c Release -r linux-x64
dotnet publish src/SchoolRush -c Release -r osx-arm64
dotnet publish src/SchoolRush -c Release -r osx-x64
```

The result is in `src/SchoolRush/bin/Release/net8.0/<platform>/publish/`. Add `-o <folder>` to put it elsewhere. Keep the SDL2 and OpenAL libraries beside the program, because MonoGame loads them from there; `native/README.md` says where they come from.

Any system can publish for any other, with one exception: `SchoolRush.app` has to be signed on a Mac before Apple silicon will start it. Publishing on a Mac does that. Otherwise run `codesign --force --deep --sign - SchoolRush.app` there.

`.github/workflows/release.yml` builds, tests, packages and starts the game on all four platforms for every pull request, and replaces the latest release after every push to `main`. If one platform fails, the release stays as it was. When GitHub has no free machine for a job, `retry.yml` runs that job again, up to five times. The pictures each run took are attached to it.

## LAN multiplayer

Create Room starts a host on TCP port 24765 and broadcasts UDP beacons on port 24766 as `SRUSH|CODE|PORT`, on every network the computer is connected to. The guest looks for that beacon, then connects. The beacon also goes to the computer itself, so two copies on one machine work without a network. Windows, Ubuntu and Mac players can join each other. If a firewall asks, allow School Rush on private networks. The host simulates the match and sends snapshots; the guest sends input.

## Story

A new campaign opens on Civic Day with a short film of the fair (`Narrate`, `Pan` and `Fade` beats), then the theft and the chase. The players are the "Dog Mascot" to everyone until the mask comes off in the Chief's office, where the student ID form is the character customizer. After that come the school gate and Monday morning in the dorm. Monday itself is Uncle Lou's briefing, Ms. Mercer's pop quiz and Danny at the lockers, and ends when you go to bed in the dorm, or are home from 20:00. Tuesday is lunch with Danny at the Courtyard bleachers, then band practice with Nadia outside Homeroom. On Wednesday Rocco teaches guard, dodge and strike before the first fight, which the story means you to lose, and the evening ends with Uncle Lou on the roof. After that come three afternoons of training with friends, one friend a day out of Lou, Nadia, Tessa and Danny, and then the night Rocco sneaks out past Mr. Pembrook. The rooftop rematch is three rounds, each about something one of those friends taught you, and ends with what Rocco owes. The next days are the case. Nadia, Tessa and Danny each have a loose end, in any order, and with all three you pin a suspect on the corkboard. Ms. Mercer wants a word after class, and the day after that Rocco waits at the shed gate, where you sneak in or walk in with him. That evening Danny finds the police badge in your trunk. He stays away until you have sat the term exam and found him at the bleachers, and the last two days follow. Everybody hangs lanterns at the fairground at dusk, you give each friend a post for tomorrow, and you sit with one of them under the lanterns on the roof. In the morning the School Fair opens, with booths to visit before Viper's show. His fight is three rounds, chalk, mirrors and confetti: each friend helps from the post you gave them, better the more you trained with them, and Ms. Mercer holds the gate if you told her the truth. If you lose, you go back in at the round you reached with full health. Then come the goodbyes, the group photo and the Chief's phone call, and the school stays open to walk around in. `FightLesson` runs the three lessons, `RooftopRounds` the three rounds on the roof and `FairRounds` the three at the fair. `StoryPlan` decides what is ready: big moments wait until the players have slept, and once ready they wait for as long as the players like. The scenes live in `src/SchoolRush.Core/Story`: `SceneLibrary` holds the scripts as lists of beats (lines, choices, walks, goals), `SceneDirector` runs them, and `SceneLayout` places their HUD. Everything anyone says, in a scene, a free-roam chat or a fight, goes through one panel along the bottom of the screen: `DialogueLayout` places it, `Conversation` reveals the words and `DialoguePanel` draws it. `WorldCamera` lifts the picture while people talk or fight so nobody is behind the panel. Every answer is kept as a world flag so later scenes can bring it up. Each script names its music track, so swapping a track is one word, and a script marked `Hushed` turns the music down for a serious talk.

## School life

The School Garden is through the wooden gate in the west hedge of the courtyard, and the Music Room is through the door at the east end of the hallway. Each part has its state on `GameState` and its rules in one class: `GardenSystem` and `AnimalSystem`, `MusicSystem`, `AcademicRecordSystem` for grades, and `CampusUpgrades`. `CozyLife` is the only place they join the rest of the game: a new morning, repairing a loaded save, and requests from a co-op guest. Anything that earns school credit calls `AcademicRecordSystem.Earn`, which counts up to 8 points a day in each subject. A prop with `Tiers` stands on its map only at those tiers of an upgrade, so an upgrade changes what people see and what they bump into together. In co-op a guest sends a `GardenRequest`, `MusicRequest`, `CampusRequest`, `GradesRequest` or `RomanceRequest`, and the host checks it. In the garden one button plants, waters and picks the square the player faces, 1 to 6 choose the seed, and F opens the basket to eat, brew or give away what grew. `GardenShop` holds the prices, what each thing is good for and which friend likes it. Crops grow and animals lay overnight, in `CozyLife.StartNewDay`. Upgrades at the seed crate add a third bed and a pump, then glass over that bed and hoses that water at dawn, and for the pen two more animals, then a trough that fills itself. Saves are version 5. Those from before version 4 start all of this fresh, except that the last paper Ms. Mercer marked becomes the homeroom score.

A term is one school week. The menu's Report Card button shows the four subjects and the average so far, in pencil. On Monday morning Ms. Mercer hands over the stamped card, which pays a scholarship and sets the perks for the week:

| Average | Standing | Scholarship | Perks |
| --- | --- | --- | --- |
| 2.5 | Good Standing | $35 | |
| 3.3 | Honor Roll | $65 | Your name on the plaque outside Dorm 204, 15% less Suspicion from everything, and Mr. Pembrook goes easier on your room |
| 3.8 | Dean's List | $100 | The Honor Roll perks, a gold star on the plaque, and Mr. Pembrook passes the room every time |

Each subject then starts the new term halfway back to 73. `TermReports.cs` holds the card, and `HallwayFittings` the plaque and the planters, which take three harvests to fill. The dorm desk and punching bag have a sprite for each of their three tiers, all standing on the same floor space, so an upgrade never blocks a room. Some of the dorm decor has to be earned (`Earned` in `DormCustomization.PlaceableSpecs`).

**The Student Planner.** Five pages about the day: Today, Grades, Garden, Music and Notebook. `StudentPlanner` reads everything out of `GameState` and changes nothing, so the planner adds nothing to the save or to the LAN messages, and a guest's says the same as the host's. `PlannerPages` writes a page as a list of `PlannerMark`s, each with the place it takes up, and `PlannerOverlay` only draws them, so the tests can check every page of every kind of day for overlaps without a screen. To add a page, add a `PlannerTab`; the row has room for a sixth. The badge under the clock shows how much of the day is done, the average letter, what the beds want and how the band is doing. It blinks when a line gets ticked, and goes away during fights and scenes.

People bring up the rest of a player's day when they chat. `CampusChatter` holds what each of them makes of a recital, the Honor Roll, ripe beds, happy hens, a class and band practice. A new ribbon or a new place on the Honor Roll comes first, and otherwise the news takes turns with their usual line from day to day. The four who can be courted talk to a student until that player has shown them the badge.

## Friends and romance

The students are friends, with up to 5 hearts. The four grown-ups on the staff can be courted, with up to 10: Ms. Evelyn Mercer, Mr. Arthur Pembrook, Clara Osei, who keeps the School Garden, and Julian Brooks, who runs the Music Room. `RomanceSystem` has the rules. The first talk of a day is worth 10 points. Each of them takes one present a day and two a week, and the week starts on Monday; a loved present is worth 30, a liked one 18 and a neutral one 8. To them the player is a student until they have seen the badge, so nobody goes past 5 hearts before that, and nobody goes past 8 before they have been asked with a Willow Pressed-Blossom Pin. A player can be with all four at once, and nobody is jealous. None of it waits for the story: it can all start on the first day.

Each of the four has a heart event at 2, 5, 8 and 10 hearts. A heart over someone's head means one is ready, and it comes first in the answers when you talk to them. At 5 hearts the player shows the badge, at 8 they ask with a pin, and 10 brings the last scene. `RomanceEvents` says when each one is ready and what it leaves behind, the scripts are in `SceneLibrary.Romance.*.cs`, and in co-op each player has their own events, with the other one keeping a lookout. `BlossomPins` has the pin: Tessa sells it for $180 for as long as somebody is left to ask, or the flower press at the seed crate makes one from a chamomile, a lavender and $80. The Romance tab of the F9 menu plays any of the sixteen events. None of them starts while a co-op partner is giving a recital; the answer offers to wait until it is over.

`RomanceCatalog` holds what each of them likes and says, and `RomanceTalk` the answers in a talk. Co-op players each have their own hearts. A save from before version 5 starts Ms. Mercer and Mr. Pembrook from the friendship it had.

Anyone with 4 hearts who has seen the badge can be asked out in a talk (`RomanceDates`): a stroll in the School Garden (7:00 to 19:00), tea on the Rooftop (16:00 to 19:00, when Mr. Pembrook takes his break there), a duet in the Music Room (8:00 to 21:00) or a picnic under the courtyard willow (8:00 to 20:00). They walk there through the real doors, and saying hello there starts the date. A player goes out once a day, and once a week with somebody who isn't a partner yet. The scenes are in `SceneLibrary.CampusDates.cs` and what everybody says is in `DateTalk`.

Partners do more than that:

- **Mornings** (`MorningHelp`): at most one partner a day calls before the player is up. The chance is 35%, 50%, 65% or 80% with one to four partners. They take turns, unless the player asks one of them to have the mornings, under "Talk about the two of you". The office believes only one alibi a day, whoever gives it.
- **Recitals** (`RecitalCheering`): every partner comes to every recital and gets the front row, from the left. A friend whose chair that was moves along or sits in the row behind, so nobody shares one. The timing window of every note is 8% wider with one partner there, and 2% more for each one after the first, up to 14%. Each partner is worth 15 points on top of what the medal gives, with or without a medal.
- **Keepsakes** (`DormKeepsakes`): at 10 hearts each of them gives the player something for Dorm 204. Each is worth 3 Cozy and has a small bonus of its own for as long as it stands there.
- **Mr. Pembrook's rounds**: his partner's room passes every inspection, whatever is on the corkboard. From 22:00 to 23:00 his partner is on his round too, so nobody is looking for them (`CurfewWalk`), and once a night they can walk it with him, back to the door of Dorm 204. The clock runs at a quarter of its usual speed for the walk. When 23:00 comes he gives them 12 seconds to get home before he looks again.

**Songs and recitals.** Any instrument in the Music Room opens the song book, with four songs that open as the band's rank goes up. `SongCharts` holds the notes and chords of each, `RhythmSession` judges presses, and both know nothing about the screen. `RhythmPlay` runs a song on the player's own machine, because a round trip to the host would spoil the timing, and sends the host only how it went. Practice counts once a day and raises that song's mastery and the band's readiness. At 60 readiness, from 15:00 to 21:00, the player can hold an End-of-Term Recital, as often as they like. `Recitals` runs it in the ordinary world: friends walk in through the door to the front row of the 3 rows of 6 chairs, Julian watches from the side of the stage unless he is a partner, the lights go down, they talk in the panel along the bottom while the song plays, and a medal pays money, friendship and a ribbon that stays on the wall. A recital with no medal costs nothing. Room tiers add the piano, cedar panels, banner and fairy lights, then the drums, glockenspiel, curtains, spotlights and trophy.

## Art

World art is the Sun Haven-style atlas set on `main`. The overlay HUD slices `src/SchoolRush/Content/ui-kit.png` using the regions in `ui-kit.README.md`. The player is painted at run time from the part maps in `act1-player-body.png` and `act1-player-heads.png`; rebuild them with `python3 tools/build_player_layers.py`. Wall tops, wide doors, stairs, shadows and other building parts are in `act1-fixtures.png`, made by `python3 tools/build_world_fixtures.py`. The School Garden and the Music Room are in `act1-garden.png` and `act1-music.png`, made by `python3 tools/build_garden_art.py` and `python3 tools/build_music_art.py`, which also print the sprite tables for `PropCatalog.Garden.cs` and `PropCatalog.Music.cs`. Clara and Julian are in `act1-romance-cast.png`, made by `python3 tools/build_romance_cast_art.py`, and what people bring on a date or give as a keepsake is in `act1-keepsakes.png`, made by `python3 tools/build_keepsake_art.py`. `python3 tools/build_crop_art.py` and `python3 tools/build_animal_art.py` draw the crops and the animals, and `python3 tools/build_garden_sounds.py` makes their sounds. The dorm desk and bag tiers, the earned decor, the planters and the plaque are in `act1-cozy-props.png`, made by `python3 tools/build_cozy_art.py` for `PropCatalog.Cozy.cs`. The icons on menu tabs, settings and buttons are in `menu-icons.png`, made by `python3 tools/build_menu_icons.py` (needs Pillow). It draws each icon at five sizes, so one is always sharp at the size of the window; to add one, draw it there and add its name to `MenuIcon`. Provenance is in `ASSET-PROVENANCE.md`.

## Lighting

The world is painted in pixels and then lit at the same size, so every art pixel keeps its place and its edge. The HUD and the menus never go through it. It needs OpenGL 3.2 and a graphics card. With an older driver, or one that draws in software and is too slow, the game leaves it out and says so in the terminal. Screenshots, recordings and the self-check always use it if they can.

1. `ZoneRenderer` and the others draw into a `WorldBatch`, which takes the same calls as a `SpriteBatch`. Set `Surface` before drawing to say how the next pictures stand: `Standing` on a row, `Floor`, `Raised`, `InAir` for glows, `Underfoot` for soft shadows, or `OnTop` for names and marks that no light may touch.
2. `MaterialBank` bakes normal and material maps from the art when the game starts, so no sheet needs a second one drawn. What things are made of is in `MaterialCatalog`: add a line there when a new prop isn't plain wood.
3. `SceneLighting` turns the clock into light, with one table for outdoors and one for rooms. `LightProbe` paints the high dynamic range surroundings for each time of day, which give soft light from all around and the reflections in water, glass and wax.
4. `WorldPipeline` runs the passes: surfaces, a shadow map, what floors reflect, the sun, the lamps, light shafts, bloom and a filmic grade. Only the light is averaged from frame to frame, never the art. The shaders are plain GLSL in `WorldShaders`, packed by `EffectContainer` at start, so nothing has to be compiled beforehand.

`--self-check` draws all six showcase places, saves them, and reports the time for a frame and that the lighting leaves nothing for the garbage collector.

## Audio

`src/SchoolRush/Content/audio/elevenlabs/` holds the Act 1 music, effects and voices, listed in `audio-manifest.json`. `AudioCatalog` in `SchoolRush.Core` maps each clip to its file and each `SimSoundEvent` to its clip, and `AudioMix` holds the levels. `AudioDirector` picks the music, voice lines and effects for each frame, and `AudioBank` plays them.

While someone's words appear, a small round note repeats softly on an even beat, like a felt mallet on a wooden bar. The notes are in `Content/audio/talk/`, made by `python3 tools/build_talk_voices.py` (needs numpy). The two romance chimes use the same bar and come from `python3 tools/build_romance_sfx.py`. `TalkVoice` gives each character a tone and a pitch from one shared scale, and `TalkPhrase` renders each run of words, from a breath to the next, as a single clip so the beat never stutters. The notes stay quiet while a recorded voice line plays, and the music dips a little under them. `AudioMix.TalkLevel` sets how loud they are.

The songs are played note by note from short recordings in `Content/audio/instruments/`, which `python3 tools/build_music_notes.py` (needs numpy) works out from plain arithmetic: plucked strings, struck strings, metal bars, a drum kit and applause. `InstrumentSounds` picks the nearest one and says how far to bend it. The background music stops while someone plays.

To check the output on a machine with no speakers, point OpenAL Soft at a config with `drivers=wave` through the `ALSOFT_CONF` environment variable. It records what the game plays to a WAV file.

## Playtesting

Start with `--dev` to get the playtest tools. Without it none of these keys do anything.

```bash
dotnet run --project src/SchoolRush -c Release -- --dev
```

With a downloaded build, start the game itself with the same flag, such as `SchoolRush.exe --dev`.

| Key | What it does |
| --- | --- |
| F9, or the key left of 1 | Menu: jump to any part of Act 1, change story flags, friends, skills, day, time and health, set up the garden, band, grades, campus and dorm upgrades, romances, dates and partner visits, read or stamp the report card, play any song, start a recital, see the Music Room at each tier, go straight to any map, and every tool below as a button |
| F2 / F3 / F4 | God mode / heal / skip to the next beat, round or fight |
| F5 | Save to `saves/playtest.json`, beside your own save, which playtests never touch |
| F6 / F7 | Slower / faster, from a quarter of the usual speed to four times it |
| F8 | Auto-play: the game walks, talks and really fights by itself |
| F10 | Physics view: solids, feet, doors, talking reach, sort lines, facing, paths and sight, attacks |
| F12 | Screenshot, named by date and time, in `School Rush` in your Pictures folder |

On a Mac, hold Fn for the F keys, or use the menu.

A jump plays the story up to that point in an instant, so the flags, friends and skills are the ones a player would have. The menu chooses which answers were given and whose training was skipped. `Act1Sequences` lists the parts.

More flags:

- `--jump 2.3` or `--jump 2.3.2` starts at that part, and `--answers 2` picks the answers given on the way
- `--save <file>` opens that save instead of yours. Dropping a `.json` save on the game does the same
- `--input <script>` plays a script of key presses, walks and clicks. `tools/playtests` has ten, and `--help` lists the words they use
- `--record <file.mp4>` films the game, with its sound, until the script ends or you close it. It needs `ffmpeg`
- `--screenshots <folder>` changes where F12 saves

**Checkpoint saves.** This writes a save for every part of Act 1, with files to double-click on Windows, Ubuntu and Mac:

```bash
dotnet run --project tools/PlaytestProbe -c Release -- saves checkpoints
```

**Videos.** On Ubuntu and Mac, `tools/record-playtest.sh [script] [film.mp4]` builds the game and films a script. It also works on a Linux machine with no screen. On Windows, or anywhere without the script:

```bash
dotnet run --project src/SchoolRush -c Release -- --dev --mute --input tools/playtests/toolkit-tour.txt --record tour.mp4
```

Get `ffmpeg` with `winget install Gyan.FFmpeg`, `sudo apt install ffmpeg` or `brew install ffmpeg`.

## Tests

Rules, layout synergies, simulation, AI, room codes, and a headless balance sim live in `SchoolRush.Core` and are covered by `tests/SchoolRush.Tests`. The balance test prints idle, skilled, and AI-vs-AI win rates. `CampaignPlaythroughTests` plays all of Act 1 with key presses alone and wins every fight by fighting.

`tools/PlaytestProbe` compares fight difficulty and saves collision-overlay screenshots. `walk <file.mp4>` films a player walking through every Act 1 map, bumping into things and going through each door (it needs `ffmpeg`). Add `cozy` to film only the way to the Music Room and the School Garden and back. `film <file.mp4> <part> <parts>` films the last two days from the lanterns to free roam; run every part at once, then join them with the sound that part 0 saves. `story <folder> [width height]` plays the story scenes and saves a picture of every line at any window size. `upgrades <folder>` saves every dorm tier, the hallway and a report card for each standing; `.cursor/skills/physics-tuning/SKILL.md` has the commands, and `.cursor/skills/world-simulation/SKILL.md` has the rules for a believable world and the video checklist.
