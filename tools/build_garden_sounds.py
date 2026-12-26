"""Builds the sounds of the School Garden: water on soil, a seed going in, a crop coming out, straw, a hen and a bunny.

    python3 tools/build_garden_sounds.py

Needs numpy. The result is the same on every run. AudioCatalog in SchoolRush.Core says when each one plays.
"""

import wave
from pathlib import Path

import numpy as np

RATE = 44100
OUT = Path(__file__).resolve().parent.parent / "src/SchoolRush/Content/audio/garden"


def times(seconds):
    return np.arange(int(seconds * RATE)) / RATE


def ease(x):
    return 0.5 - 0.5 * np.cos(np.pi * np.clip(x, 0.0, 1.0))


def air(rng, n, center, width):
    """Noise that lives round one pitch, which is what rustling and running water are made of."""
    freq = np.fft.rfftfreq(n, 1 / RATE)
    sound = np.fft.irfft(np.fft.rfft(rng.standard_normal(n)) * np.exp(-(((freq - center) / width) ** 2)), n)
    return sound / np.sqrt(np.mean(sound**2))


def tone(pitch, overtones=()):
    """A note whose pitch may slide, given in Hz for every sample."""
    turn = 2 * np.pi * np.cumsum(np.broadcast_to(pitch, pitch.shape)) / RATE
    return np.sin(turn) + sum(level * np.sin(turn * k) for k, level in enumerate(overtones, start=2))


def add(sound, at, part):
    start = int(at * RATE)
    part = part[: len(sound) - start]
    sound[start : start + len(part)] += part


def water_pour(rng):
    t = times(0.85)
    sound = 0.16 * air(rng, len(t), 2600, 1500) * ease(t / 0.08) * ease((0.85 - t) / 0.45)
    # Drops of every size, each a short note that rises as its bubble closes.
    for _ in range(46):
        d = times(0.05)
        start = rng.uniform(500, 1500)
        add(sound, rng.uniform(0.02, 0.68), rng.uniform(0.12, 0.34) * tone(start * (1 + d * 9)) * ease(d / 0.003) * np.exp(-d * 95))
    return sound


def seed_planted(rng):
    t = times(0.26)
    sound = 0.9 * tone(150 * np.exp(-t * 5) + 70) * ease(t / 0.004) * np.exp(-t * 24)
    sound += 0.2 * air(rng, len(t), 1100, 700) * ease(t / 0.01) * np.exp(-t * 26)
    d = times(0.12)
    add(sound, 0.11, 0.16 * air(rng, len(d), 1700, 900) * ease(d / 0.02) * np.exp(-d * 34))
    return sound


def harvest_pop(rng):
    t = times(0.34)
    sound = 0.25 * air(rng, len(t), 1900, 900) * ease(t / 0.01) * np.exp(-t * 40)
    d = times(0.09)
    add(sound, 0.035, 0.9 * tone(330 + 900 * d / 0.09, (0.12,)) * ease(d / 0.004) * np.exp(-d * 34))
    ring = times(0.22)
    add(sound, 0.085, 0.34 * tone(np.full(len(ring), 1046.5), (0.1,)) * ease(ring / 0.005) * np.exp(-ring * 20))
    return sound


def straw_rustle(rng):
    t = times(0.5)
    sound = np.zeros(len(t))
    for at, level in ((0.0, 0.5), (0.12, 0.8), (0.27, 0.5)):
        d = times(0.2)
        grain = 0.35 + 0.65 * np.repeat(rng.random(len(d) // 220 + 1), 220)[: len(d)]
        add(sound, at, level * air(rng, len(d), 3100, 1500) * grain * ease(d / 0.03) * np.exp(-d * 17))
    return sound


def hen_cluck(rng):
    """Bok, bok, and a longer one that goes up at the end, like a question."""
    sound = np.zeros(int(0.72 * RATE))
    for at, seconds, low, high in ((0.0, 0.09, 390, 330), (0.17, 0.09, 410, 340), (0.36, 0.26, 400, 640)):
        d = times(seconds)
        slide = low + (high - low) * ease(d / seconds)
        throat = 1 + 0.35 * np.sin(2 * np.pi * 38 * d)
        call = tone(slide, (0.42, 0.26, 0.12)) * throat + 0.1 * air(rng, len(d), 1500, 600)
        add(sound, at, 0.5 * call * ease(d / 0.008) * ease((seconds - d) / (seconds * 0.6)))
    return sound


def bunny_squeak(rng):
    """Two very small, pleased noises and a sniff."""
    sound = np.zeros(int(0.5 * RATE))
    for at, seconds, low, high in ((0.0, 0.08, 980, 1220), (0.13, 0.12, 1060, 1390)):
        d = times(seconds)
        add(sound, at, 0.4 * tone(low + (high - low) * ease(d / seconds), (0.09,)) * ease(d / 0.014) * ease((seconds - d) / (seconds * 0.7)))
    for at in (0.29, 0.37):
        d = times(0.06)
        add(sound, at, 0.09 * air(rng, len(d), 2400, 800) * ease(d / 0.015) * ease((0.06 - d) / 0.04))
    return sound


SOUNDS = {
    "water_pour": (water_pour, 0.42),
    "seed_planted": (seed_planted, 0.6),
    "harvest_pop": (harvest_pop, 0.55),
    "straw_rustle": (straw_rustle, 0.45),
    "hen_cluck": (hen_cluck, 0.5),
    "bunny_squeak": (bunny_squeak, 0.38),
}

if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    for number, (name, (build, peak)) in enumerate(SOUNDS.items()):
        sound = build(np.random.default_rng(1000 + number))
        sound[-220:] *= np.linspace(1, 0, 220)
        samples = np.round(sound / np.max(np.abs(sound)) * peak * 32767).astype("<i2")
        with wave.open(str(OUT / f"{name}.wav"), "wb") as f:
            f.setnchannels(1)
            f.setsampwidth(2)
            f.setframerate(RATE)
            f.writeframes(samples.tobytes())
        print(f"{name}: {len(samples) / RATE:.2f} s")
