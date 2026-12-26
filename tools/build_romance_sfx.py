"""Builds the two romance chimes: a heart gained, and somebody saying yes.

Both are the felt-mallet bar of build_talk_voices.py, played as a tune. The first is two soft notes going up. The second is
a slow rising chord that opens out at the top.

    python3 tools/build_romance_sfx.py

Needs numpy. The result is the same on every run.
"""

import wave
from pathlib import Path

import numpy as np

RATE = 44100
PEAK = 0.55
OUT = Path(__file__).resolve().parent.parent / "src/SchoolRush/Content/audio"

G4, B4, D5, E5, G5, A5, B5, D6 = 392.00, 493.88, 587.33, 659.26, 783.99, 880.00, 987.77, 1174.66

HEART = [(0.00, D5, 0.8), (0.11, G5, 1.0), (0.11, B4, 0.35)]
"""When each note is struck, its pitch, and how hard."""

CONFESSION = [
    (0.00, G4, 0.8), (0.16, B4, 0.8), (0.32, D5, 0.85), (0.48, G5, 0.9),
    (0.74, E5, 0.55), (0.74, A5, 0.75), (1.02, G4, 0.6), (1.02, D5, 0.6), (1.02, B5, 0.85), (1.34, D6, 0.5),
]


def bar(pitch, seconds, ring):
    t = np.arange(int(seconds * RATE)) / RATE
    sound = np.sin(2 * np.pi * pitch * t)
    for harmonic, level in ((2, 0.16), (3, 0.05), (4, 0.02)):
        sound += level * np.sin(2 * np.pi * pitch * harmonic * t) * np.exp(-t * 7 * harmonic)
    # Two bars a hair apart in pitch, which is where the warmth comes from.
    sound += 0.35 * np.sin(2 * np.pi * pitch * 1.003 * t)
    swell = 0.5 - 0.5 * np.cos(np.pi * np.clip(t / 0.014, 0, 1))
    return sound * swell * np.exp(-t / ring)


def tune(notes, seconds, ring):
    out = np.zeros(int(seconds * RATE))
    for at, pitch, level in notes:
        start = int(at * RATE)
        out[start:] += level * bar(pitch, seconds, ring)[: len(out) - start]
    # A small wooden room.
    for delay, level in ((0.043, 0.18), (0.071, 0.12), (0.113, 0.08)):
        shift = int(delay * RATE)
        out[shift:] += level * out[:-shift].copy()
    fade = int(0.12 * RATE)
    out[-fade:] *= 0.5 + 0.5 * np.cos(np.linspace(0, np.pi, fade))
    return out * PEAK / np.abs(out).max()


def save(name, sound):
    with wave.open(str(OUT / name), "wb") as out:
        out.setnchannels(1)
        out.setsampwidth(2)
        out.setframerate(RATE)
        out.writeframes((sound * 32767).round().astype("<i2").tobytes())


if __name__ == "__main__":
    save("romance_heart_chime.wav", tune(HEART, 0.9, 0.24))
    save("romance_confession.wav", tune(CONFESSION, 2.6, 0.42))
