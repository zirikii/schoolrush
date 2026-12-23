# School Rush

Native C# / MonoGame DesktopGL rewrite of School Rush for Windows (.NET 8).

Run a classroom, arrange furniture around the daily forecast, teach a 60–75 second period, survive the hallway bell, then sit Exam Day and pick upgrades. Solo play pits you against a quirky AI rival teacher. Two players can host or join a LAN room with a 4-letter code.

## Controls

- Title: type a teacher name, Left/Right or click Subject to cycle, Enter or Solo vs AI Rival to start
- Layout puzzle: drag furniture, R or Rotate to turn the selected piece, click a student then a desk to seat or swap, Ring Bell / Enter / Space to start the period
- Live class: WASD or arrows move, Shift dash, Space interact / help, Q pop quiz, click a nearby student to help
- Exam Day: click an upgrade card, then Start Term
- M or the Mute button toggles audio
- Esc returns to the title screen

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

On Linux, native SDL2/OpenAL libraries are copied next to the build. If the machine has no sound device, the game continues silently.

## Windows build

The intended player build is a self-contained single-file `win-x64` publish:

```bash
dotnet publish src/SchoolRush/SchoolRush.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

That publish needs the .NET 8 Windows runtime and host packs. This worker VM could not download those packs (`nuget.org` redirects to `www.nuget.org`, and `builds.dotnet.microsoft.com` does not resolve), so the zip in `builds/` is a Windows folder build: managed assemblies, `Content/`, and the Windows SDL2/OpenAL DLLs. On a Windows PC with the .NET 8 Desktop Runtime installed, run:

```bat
dotnet SchoolRush.dll
```

Or, on a machine that can restore NuGet packages, run the publish command above and launch `SchoolRush.exe`.

The Windows executable has not been launched on a real Windows PC from this environment.

## LAN multiplayer

Create Room starts a host on TCP port 24765 and broadcasts UDP beacons on port 24766 as `SRUSH|CODE|PORT`. The guest looks for that beacon, then connects. If broadcast is blocked, join falls back to localhost so two copies on one PC still work. The host simulates the match and sends snapshots; the guest sends input.

## Tests

Rules, layout synergies, simulation, AI, and room codes live in `SchoolRush.Core` and are covered by `tests/SchoolRush.Tests`.
