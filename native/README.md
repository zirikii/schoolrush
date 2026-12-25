# Native libraries

SDL2 (window, input, controllers) and OpenAL Soft (sound), one folder per platform. The build copies them beside the game, where MonoGame looks for them. Keep every platform on the same versions.

| Folder | SDL2 | OpenAL Soft | Source |
|---|---|---|---|
| `win-x64` | 2.32.10 | 1.24.3 | Upstream release builds. `soft_oal.dll` is a copy of `openal.dll` |
| `linux-x64` | 2.32.10 | 1.24.3 | NuGet `MonoGame.Library.SDL` 2.32.10.3 and `MonoGame.Library.OpenAL` 1.24.3.4 |
| `osx` | 2.32.10 | 1.24.3 | The same two packages. Universal files for Intel and Apple Silicon |

The Linux files need only glibc 2.34 and libstdc++, so they run on Ubuntu 22.04 and later. They open X11, Wayland, PulseAudio, PipeWire and ALSA if the machine has them. Do not swap in the copies from `apt`: those are linked to about twenty other packages and to the glibc of the release they came from.

SDL2 is under the zlib license and OpenAL Soft under the LGPL 2.1. Both are shipped as separate, replaceable files.
