"""Builds the talking sound: a small, round note that repeats softly while dialogue appears.

It is the sound of a felt mallet on a wooden bar. A note swells for a few milliseconds, rings with hardly any overtones
and is gone before the next one. TalkVoice in SchoolRush.Core gives each person a tone and a pitch.

    python3 tools/build_talk_voices.py

Needs numpy. The result is the same on every run.
"""

import wave
from dataclasses import dataclass
from pathlib import Path

import numpy as np

RATE = 44100
PEAK = 0.5
OUT = Path(__file__).resolve().parent.parent / "src/SchoolRush/Content/audio/talk"

NOTE = 392.0
"""G4, where most of the voices sit. The game moves it up or down for each person."""


@dataclass(frozen=True)
class Tone:
    overtones: tuple[float, ...]
    """How strong the second, third... harmonics are, in dB below the note itself."""
    swell: float = 0.008
    fade: float = 0.0175
    """Seconds for the note to fall to about a third. It lets go slowly at first, which keeps it full and round."""
    note: float = NOTE
    seconds: float = 0.062
    breath: float = 0.0


TONES = {
    "soft": Tone(overtones=(-13, -30)),
    "mellow": Tone(overtones=(-17, -36), swell=0.009, fade=0.0190),
    "bright": Tone(overtones=(-11, -25), swell=0.007, fade=0.0160),
    # Lou's walkie-talkie: thinner, as if from a small speaker, but no crackle.
    "radio": Tone(overtones=(-5, -14, -24), swell=0.006, fade=0.0140),
    "whisper": Tone(overtones=(-22,), swell=0.012, fade=0.0150, breath=0.22),
    # From inside a police dog costume.
    "muffled": Tone(overtones=(-32,), swell=0.012, fade=0.0190),
    # A page turning: the same bar, an octave down.
    "page": Tone(overtones=(-15, -30), fade=0.0250, note=NOTE / 2, seconds=0.090),
    # Clara's and Julian's: between soft and mellow, with a little more of the wood in it.
    "warm": Tone(overtones=(-15, -26), swell=0.009, fade=0.0185),
}


def ease(x):
    return 0.5 - 0.5 * np.cos(np.pi * np.clip(x, 0.0, 1.0))


def pip(tone, rng):
    n = int(tone.seconds * RATE)
    t = np.arange(n) / RATE
    sound = np.sin(2 * np.pi * tone.note * t)
    for k, db in enumerate(tone.overtones, start=2):
        # High overtones die first on a real bar, which is what keeps the note round.
        sound += 10 ** (db / 20) * np.sin(2 * np.pi * tone.note * k * t) * np.exp(-t * 18 * (k - 1))
    if tone.breath:
        spectrum = np.fft.rfft(rng.standard_normal(n))
        freq = np.fft.rfftfreq(n, 1 / RATE)
        air = np.fft.irfft(spectrum * np.exp(-(((freq - 900) / 450) ** 2)), n)
        sound += tone.breath * air / rms(air)
    ring = np.exp(-((np.maximum(t - tone.swell, 0) / tone.fade) ** 1.4))
    return sound * ease(t / tone.swell) * ring * (1 - ease((t - tone.seconds + 0.020) / 0.020))


def loudness(sound):
    """How loud ears find a sound (A-weighted), so all the tones can be made to match."""
    freq = np.fft.rfftfreq(len(sound), 1 / RATE)
    f2 = freq**2
    weight = 12194**2 * f2**2 / ((f2 + 20.6**2) * np.sqrt((f2 + 107.7**2) * (f2 + 737.9**2)) * (f2 + 12194**2))
    return rms(np.fft.irfft(np.fft.rfft(sound) * weight, len(sound)))


def rms(sound):
    return np.sqrt(np.mean(sound**2))


def save(name, sound):
    with wave.open(str(OUT / name), "wb") as out:
        out.setnchannels(1)
        out.setsampwidth(2)
        out.setframerate(RATE)
        out.writeframes((sound * 32767).round().astype("<i2").tobytes())
    print(f"{name:20} {len(sound) / RATE * 1000:4.0f} ms  peak {np.max(np.abs(sound)):.2f}")


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    rng = np.random.default_rng(204)
    sounds = {f"talk_{name}.wav": pip(tone, rng) for name, tone in TONES.items()}
    sounds = {file: sound / loudness(sound) for file, sound in sounds.items()}
    loudest = max(np.max(np.abs(sound)) for sound in sounds.values())
    for file, sound in sounds.items():
        save(file, sound * PEAK / loudest)


if __name__ == "__main__":
    main()
