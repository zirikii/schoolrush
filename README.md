# School Rush

Native C# / MonoGame DesktopGL rewrite of School Rush for Windows (.NET 8).

Run a classroom, arrange furniture around the daily forecast, teach a 60–75 second period, survive the hallway bell, then sit Exam Day and pick upgrades. Solo play pits you against a quirky AI rival teacher. Two players can host or join a LAN room with a 4-letter code.

## Controls

- Title: type a teacher name, Left/Right or click Subject to cycle, Enter or Solo vs AI Rival to start
- Layout puzzle: drag furniture, R or the floating Rotate button to turn the selected piece, click a student then a desk to seat or swap, Ring Bell / Enter / Space to start the period
- Live class: WASD or arrows move, Shift dash, Space interact / help, Q pop quiz, click a nearby student to help
- Exam Day: wait for the score reveal in the centered window, click an upgrade card, R or Reroll spends 40 gold, G or Gadget spends 80 gold, then Start Term
- Year: four terms, then a Year Finale. Enter starts the next year
- First term shows a dismissible parchment hint near the object it talks about
- Esc, E, or Tab opens the pause menu (Students, Forecast, Layout, Upgrades, Map, Rival, Settings, Help)
- F11 or Alt+Enter switches full screen on and off anywhere; the title screen and Settings have it too
- The window can be resized or maximized, and its size and mode are remembered
- Settings covers volume, mute, window size, full screen, and key bindings
- M toggles audio
- Customize on the title screen, the Dorm Room wardrobe, or the pause menu opens the character customizer: arrows or WASD choose, Tab changes page, Q and E turn the preview, Space walks, N edits the alias, R randomizes, X resets, Z undoes, Enter keeps the look, Esc goes back
- Story scenes: Space turns the page, W/S and Space or 1 to 3 or a click answers, Backspace skips a scene you have already seen once. The scene still stops for its questions. Some goals ask you to hold a key, such as S to read a crib sheet. In co-op both players watch, and whoever started the talk answers
- Controller: left stick move, A help, X quiz, B dash, Start or Back opens the menu, LB/RB change tabs

## Run from source

Requires the .NET 8 SDK.

```bash
dotnet build SchoolRush.sln -c Release
dotnet test SchoolRush.sln -c Release
dotnet run --project src/SchoolRush/SchoolRush.csproj -c Release
```

Optional flags:

- `--period-seconds 65` (clamped 3–180)
- `--mute`
- `--capture <folder>` writes screenshots and frames, then exits
- `--hud-capture` with `--capture` tours each menu tab before the first bell

On Linux, native SDL2/OpenAL libraries are copied next to the build. If the machine has no sound device, the game continues silently.

## Windows build

Requires the .NET 8 SDK.

```bash
dotnet test SchoolRush.sln -c Release
dotnet publish src/SchoolRush/SchoolRush.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

The publish output is under `src/SchoolRush/bin/Release/net8.0/win-x64/publish/`. Launch `SchoolRush.exe` from that folder.

Keep `SDL2.dll`, `openal.dll`, and `soft_oal.dll` beside `SchoolRush.exe`. MonoGame loads those native libraries from the executable directory, so do not move the exe out of the publish folder or drop the DLLs.

## LAN multiplayer

Create Room starts a host on TCP port 24765 and broadcasts UDP beacons on port 24766 as `SRUSH|CODE|PORT`. The guest looks for that beacon, then connects. If broadcast is blocked, join falls back to localhost so two copies on one PC still work. The host simulates the match and sends snapshots; the guest sends input.

## Story

A new campaign opens on Civic Day, then the Chief's video call with the student ID form, the school gate and Monday morning in the dorm. Monday itself is Uncle Lou's briefing, Ms. Mercer's pop quiz and Danny at the lockers, and ends when you go to bed in the dorm, or are home from 20:00. Tuesday is lunch with Danny at the Courtyard bleachers, then band practice with Nadia outside Homeroom. On Wednesday Rocco teaches guard, dodge and strike before the first fight, which the story means you to lose, and the evening ends with Uncle Lou on the roof. After that come three afternoons of training with friends, one friend a day out of Lou, Nadia, Tessa and Danny, and then the night Rocco sneaks out past Mr. Pembrook. The rooftop rematch is three rounds, each about something one of those friends taught you, and ends with what Rocco owes. The next days are the case. Nadia, Tessa and Danny each have a loose end, in any order, and with all three you pin a suspect on the corkboard. Ms. Mercer wants a word after class, and the day after that Rocco waits at the shed gate, where you sneak in or walk in with him. That evening Danny finds the police badge in your trunk. He stays away until you have sat the term exam and found him at the bleachers, and the School Fair opens the morning after. `FightLesson` runs the three lessons and `RooftopRounds` the three rounds. `StoryPlan` decides what is ready: big moments wait until the players have slept, and once ready they wait for as long as the players like. The scenes live in `src/SchoolRush.Core/Story`: `SceneLibrary` holds the scripts as lists of beats (lines, choices, walks, goals), `SceneDirector` runs them, and `SceneLayout` places their HUD. Every answer is kept as a world flag so later scenes can bring it up. Each script names its music track, so swapping a track is one word, and a script marked `Hushed` turns the music down for a serious talk.

## Art

World art is the Sun Haven-style atlas set on `main`. The overlay HUD slices `src/SchoolRush/Content/ui-kit.png` using the regions in `ui-kit.README.md`. The player is painted at run time from the part maps in `act1-player-body.png` and `act1-player-heads.png`; rebuild them with `python3 tools/build_player_layers.py`. Provenance is in `ASSET-PROVENANCE.md`.

## Audio

`src/SchoolRush/Content/audio/elevenlabs/` holds the Act 1 music, effects and voices, listed in `audio-manifest.json`. `AudioCatalog` in `SchoolRush.Core` maps each clip to its file and each `SimSoundEvent` to its clip, and `AudioMix` holds the levels. `AudioDirector` picks the music, voice lines and effects for each frame, and `AudioBank` plays them.

To check the output on a machine with no speakers, point OpenAL Soft at a config with `drivers=wave` through the `ALSOFT_CONF` environment variable. It records what the game plays to a WAV file.

## Playtesting

Start with `--dev` to get the playtest tools. Without it none of these keys do anything.

```bash
dotnet run --project src/SchoolRush -c Release -- --dev
```

With a downloaded build, start the game itself with the same flag, such as `SchoolRush.exe --dev`.

| Key | What it does |
| --- | --- |
| F9, or the key left of 1 | Menu: jump to any part of Act 1, change story flags, friends, skills, day, time and health, and every tool below as a button |
| F2 / F3 / F4 | God mode / heal / skip to the next beat, round or fight |
| F5 | Save to `saves/playtest.json`, beside your own save, which playtests never touch |
| F6 / F7 | Slower / faster, from a quarter of the usual speed to four times it |
| F8 | Auto-play: the game walks, talks and really fights by itself |
| F10 | Physics view: solids, feet, doors, talking reach, sort lines, facing, paths and sight, attacks |
| F12 | Screenshot, named by date and time, in `School Rush` in your Pictures folder |

On a Mac, hold Fn for the F keys, or use the menu.

A jump plays the story up to that point in an instant, so the flags, friends and skills are the ones a player would have. The menu chooses which answers were given and whose training was skipped. `Act1Sequences` lists the parts. One that is not built yet shows as "Not built yet", and can be jumped to once its entry there has stops.

More flags:

- `--jump 2.3` or `--jump 2.3.2` starts at that part, and `--answers 2` picks the answers given on the way
- `--save <file>` opens that save instead of yours. Dropping a `.json` save on the game does the same
- `--input <script>` plays a script of key presses and clicks. `tools/playtests` has two, and `--help` lists the words they use
- `--record <file.mp4>` films the game, without sound, until the script ends or you close it. It needs `ffmpeg`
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

`tools/PlaytestProbe` compares fight difficulty and saves collision-overlay screenshots, and `story <folder> [width height]` plays the story scenes and saves a picture of every line at any window size; `.cursor/skills/physics-tuning/SKILL.md` has the commands.
