"""Checks an unpacked School Rush download: python3 tools/check_package.py <folder> <win-x64|linux-x64|osx-x64|osx-arm64>"""
import json
import os
import subprocess
import sys
from pathlib import Path

LAYOUT = {
    "win-x64": (".", ".", ["SchoolRush.exe", "SDL2.dll", "openal.dll", "soft_oal.dll"]),
    "linux-x64": ("SchoolRush", "SchoolRush", ["SchoolRush", "libSDL2-2.0.so.0", "libopenal.so"]),
    "osx": ("SchoolRush.app/Contents/MacOS", "SchoolRush.app/Contents/Resources", ["SchoolRush", "libSDL2-2.0.0.dylib", "libopenal.dylib"]),
}
# Software graphics drivers used by the build checks. Shipped by mistake, they would replace the player's graphics card.
FORBIDDEN = {"opengl32.dll", "libgallium_wgl.dll"}
AUDIO_CLIPS = 30


def main(root: Path, rid: str) -> list[str]:
    programs, resources, required = LAYOUT["osx" if rid.startswith("osx-") else rid]
    programs, resources = root / programs, root / resources
    problems = [f"missing {programs / name}" for name in required if not (programs / name).is_file()]
    problems += [f"must not ship {path}" for path in root.rglob("*") if path.name.lower() in FORBIDDEN]
    if os.name != "nt" and rid != "win-x64" and not os.access(programs / "SchoolRush", os.X_OK):
        problems.append("SchoolRush is not marked as a program")
    if rid.startswith("osx-") and sys.platform == "darwin":
        wanted = "arm64" if rid == "osx-arm64" else "x86_64"
        for name in required:
            found = subprocess.run(["lipo", "-archs", programs / name], capture_output=True, text=True).stdout.split()
            if wanted not in found:
                problems.append(f"{name} is for {found}, not {wanted}")

    assets = json.loads((resources / "Content/audio/elevenlabs/audio-manifest.json").read_text(encoding="utf-8"))["assets"]
    if len(assets) != AUDIO_CLIPS:
        problems.append(f"expected {AUDIO_CLIPS} audio clips in the manifest, found {len(assets)}")
    for asset in assets:
        clip = resources / asset["file"].removeprefix("src/SchoolRush/")
        if not clip.is_file() or clip.stat().st_size != asset["bytes"]:
            problems.append(f"missing or damaged {clip}")

    source = Path(__file__).parent.parent / "src/SchoolRush/Content"
    problems += [f"missing {resources / 'Content' / path.relative_to(source)}" for path in source.rglob("*")
                 if path.is_file() and not (resources / "Content" / path.relative_to(source)).is_file()]
    return problems


if __name__ == "__main__":
    found = main(Path(sys.argv[1]), sys.argv[2])
    print("\n".join(found) or f"{sys.argv[2]} package is complete")
    sys.exit(bool(found))
