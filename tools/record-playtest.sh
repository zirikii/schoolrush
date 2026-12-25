#!/usr/bin/env bash
# Films a scripted playtest. The game films itself, so this also works with no screen, as on a build server.
#
#   tools/record-playtest.sh [script] [film.mp4] [more game options]
#   tools/record-playtest.sh tools/playtests/toolkit-tour.txt tour.mp4
#   tools/record-playtest.sh my-script.txt rocco.mp4 --jump 2.3
#
# Needs the .NET 8 SDK and ffmpeg, and xvfb on a Linux machine with no screen. On Windows, run in PowerShell:
#   dotnet run --project src/SchoolRush -c Release -- --dev --mute --input tools/playtests/toolkit-tour.txt --record tour.mp4
set -euo pipefail

if [[ "${1:-}" == -h || "${1:-}" == --help ]]; then
  sed -n '2,11s/^# \{0,1\}//p' "$0"
  exit 0
fi

root=$(cd "$(dirname "$0")/.." && pwd)
script=${1:-$root/tools/playtests/toolkit-tour.txt}
film=${2:-playtest.mp4}
shift $(($# < 2 ? $# : 2))

export PATH="$PATH:$HOME/.dotnet:/usr/local/share/dotnet:/opt/homebrew/bin"
for tool in dotnet ffmpeg; do
  command -v "$tool" > /dev/null || { echo "$tool is needed and was not found." >&2; exit 1; }
done

screen=()
if [[ $(uname) == Linux && -z "${DISPLAY:-}${WAYLAND_DISPLAY:-}" ]]; then
  command -v xvfb-run > /dev/null || { echo "There is no screen, and xvfb-run was not found. Try: sudo apt install xvfb" >&2; exit 1; }
  screen=(xvfb-run -a -s "-screen 0 1920x1080x24")
fi

# Built from the repository, because global.json there picks the SDK. The paths given are from where this was started.
(cd "$root" && dotnet build src/SchoolRush -c Release -v quiet -clp:ErrorsOnly -p:RestoreSources=https://api.nuget.org/v3/index.json)
${screen[@]+"${screen[@]}"} dotnet "$root/src/SchoolRush/bin/Release/net8.0/SchoolRush.dll" --dev --mute --input "$script" --record "$film" "$@"

[[ -s "$film" ]] || { echo "No film was made." >&2; exit 1; }
if command -v ffprobe > /dev/null; then
  echo "$film: $(ffprobe -v error -show_entries format=duration -of csv=p=0 "$film") seconds"
fi
