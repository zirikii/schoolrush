"""Builds the band: every note, tap and clap heard in the Music Room, from nothing but arithmetic.

    python3 tools/build_music_notes.py

Needs numpy. The result is the same on every run. The pitched instruments get one recording an octave, and the game
moves the nearest one up or down for the notes between (InstrumentSounds in SchoolRush.Core).
"""

import wave
from pathlib import Path

import numpy as np

RATE = 44100
OUT = Path(__file__).resolve().parent.parent / "src/SchoolRush/Content/audio/instruments"


def hz(midi):
    return 440.0 * 2 ** ((midi - 69) / 12)


def ease(x):
    return 0.5 - 0.5 * np.cos(np.pi * np.clip(x, 0.0, 1.0))


def let_go(sound, seconds):
    """Brings the end down to silence, so nothing clicks when it stops."""
    n = int(seconds * RATE)
    sound[-n:] *= 1 - ease(np.arange(n) / n)
    return sound


def band(sound, low, high, slope=2):
    """Keeps what is between two pitches, with soft shoulders."""
    freq = np.fft.rfftfreq(len(sound), 1 / RATE)
    keep = 1 / np.sqrt(1 + (freq / high) ** (2 * slope))
    if low:
        keep = keep * (freq**slope / np.sqrt(low ** (2 * slope) + freq ** (2 * slope)))
    return np.fft.irfft(np.fft.rfft(sound) * keep, len(sound))


def guitar(midi, rng, seconds=1.9):
    """A nylon string: each harmonic rings on its own and the high ones die first. A finger, then a wooden box."""
    t = np.arange(int(seconds * RATE)) / RATE
    note = hz(midi)
    sound = np.zeros_like(t)
    for k in range(1, 15):
        pitch = note * k * (1 + 0.00004 * k * k)
        if pitch > 7000:
            break
        # Plucked a fifth of the way along, with the soft side of a fingertip.
        level = abs(np.sin(np.pi * k * 0.21)) / k**1.45
        fade = np.exp(-t * (1.5 + 0.55 * k + note * k / 1400))
        # Two planes of the same string, a hair apart, are what makes it sing.
        sound += level * fade * (np.sin(2 * np.pi * pitch * t) + 0.35 * np.sin(2 * np.pi * pitch * 1.0011 * t + 0.6))
    box = np.exp(-t * 26) * (0.30 * np.sin(2 * np.pi * 104 * t) + 0.18 * np.sin(2 * np.pi * 212 * t))
    finger = band(rng.standard_normal(len(t)), 300, 1500) * np.exp(-t * 190)
    return let_go((sound + 0.4 * box + 0.12 * finger) * ease(t / 0.004), 0.25)


def piano(midi, rng, seconds=2.1):
    """An upright with the soft pedal down: felt hammers, three strings that don't quite agree, and a warm lid."""
    t = np.arange(int(seconds * RATE)) / RATE
    note = hz(midi)
    sound = np.zeros_like(t)
    for k in range(1, 13):
        pitch = note * k * np.sqrt(1 + 0.00032 * k * k)
        if pitch > 6000:
            break
        level = np.exp(-0.52 * (k - 1)) * (0.75 if k == 7 else 1.0)
        fade = 0.72 * np.exp(-t * (2.2 + 0.7 * k)) + 0.28 * np.exp(-t * (0.7 + 0.28 * k))
        for cents, weight in ((-1.6, 0.5), (0.0, 1.0), (1.9, 0.5)):
            sound += level * weight * fade * np.sin(2 * np.pi * pitch * 2 ** (cents / 1200) * t + k * 0.4)
    felt = band(rng.standard_normal(len(t)), 90, 520) * np.exp(-t * 70)
    return let_go((sound + 0.10 * felt) * ease(t / 0.006), 0.3)


def glockenspiel(midi, rng, seconds=1.8):
    """A steel bar and a soft beater. Bars ring at 1, 2.76 and 5.4 times the note, not at whole numbers."""
    t = np.arange(int(seconds * RATE)) / RATE
    note = hz(midi)
    sound = np.zeros_like(t)
    for ratio, level, fade in ((1.0, 1.0, 2.6), (2.756, 0.20, 8.0), (5.404, 0.05, 20.0)):
        if note * ratio < 14000:
            sound += level * np.exp(-t * fade) * np.sin(2 * np.pi * note * ratio * t)
    # The bars sit over open tubes, which hum the octave below.
    sound += 0.16 * np.exp(-t * 5) * np.sin(np.pi * note * t)
    return let_go(sound * ease(t / 0.003), 0.3)


def woodblock(rng):
    t = np.arange(int(0.16 * RATE)) / RATE
    sound = np.exp(-t * 48) * np.sin(2 * np.pi * 880 * t) + 0.45 * np.exp(-t * 75) * np.sin(2 * np.pi * 1320 * t)
    return let_go(sound * ease(t / 0.0015), 0.03)


def drum(rng):
    """A soft beater on a small bass drum with a cushion in it."""
    t = np.arange(int(0.4 * RATE)) / RATE
    sweep = 62 * t + 42 / 34 * (1 - np.exp(-t * 34))
    felt = band(rng.standard_normal(len(t)), 100, 700) * np.exp(-t * 110)
    return let_go((np.exp(-t * 13) * np.sin(2 * np.pi * sweep) + 0.12 * felt) * ease(t / 0.003), 0.08)


def brush(rng):
    """Wire brushes across a snare."""
    t = np.arange(int(0.26 * RATE)) / RATE
    air = band(rng.standard_normal(len(t)), 900, 4200)
    air /= np.max(np.abs(air))
    return let_go(air * (0.8 * np.exp(-t * 26) + 0.2 * ease(t / 0.05) * np.exp(-t * 16)) * ease(t / 0.004), 0.06)


def dull(rng):
    """A finger on a string that isn't ringing: what a wrong press sounds like. Short, low and nobody's fault."""
    t = np.arange(int(0.14 * RATE)) / RATE
    thud = np.exp(-t * 40) * np.sin(2 * np.pi * 146 * t)
    return let_go((thud + 0.2 * band(rng.standard_normal(len(t)), 150, 600) * np.exp(-t * 60)) * ease(t / 0.003), 0.03)


def applause(rng, seconds, people, eager):
    """Every clap is a small burst of its own, and everyone keeps their own time."""
    out = np.zeros(int(seconds * RATE))
    for person in range(people):
        hands = rng.uniform(650, 1500)
        every = rng.uniform(0.19, 0.30) / eager
        at = rng.uniform(0.0, 0.45)
        stop = seconds - rng.uniform(0.5, 1.7)
        loud = rng.uniform(0.5, 1.0)
        while at < stop:
            n = int(0.055 * RATE)
            t = np.arange(n) / RATE
            clap = band(rng.standard_normal(n), hands * 0.6, hands * 1.7) * np.exp(-t * 95) * ease(t / 0.001)
            start = int(at * RATE)
            end = min(len(out), start + n)
            out[start:end] += loud * min(1.0, 0.4 + at) * min(1.0, (stop - at) * 1.2) * clap[: end - start]
            at += every * rng.uniform(0.88, 1.12)
    # The room answers a moment later, off the wooden walls.
    for late, level in ((0.021, 0.35), (0.037, 0.25), (0.058, 0.16)):
        n = int(late * RATE)
        out[n:] += level * out[:-n]
    return let_go(band(out, 180, 3800), 0.4)


def save(name, sound, peak):
    sound = sound * peak / np.max(np.abs(sound))
    with wave.open(str(OUT / name), "wb") as out:
        out.setnchannels(1)
        out.setsampwidth(2)
        out.setframerate(RATE)
        out.writeframes((sound * 32767).round().astype("<i2").tobytes())
    print(f"{name:22} {len(sound) / RATE:4.2f} s  peak {peak:.2f}")


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    rng = np.random.default_rng(1987)
    for midi in (48, 60, 72):
        save(f"guitar_{midi}.wav", guitar(midi, rng), 0.62)
        save(f"piano_{midi}.wav", piano(midi, rng), 0.60)
    for midi in (72, 84):
        save(f"glockenspiel_{midi}.wav", glockenspiel(midi, rng), 0.46)
    save("woodblock.wav", woodblock(rng), 0.40)
    save("drum.wav", drum(rng), 0.60)
    save("brush.wav", brush(rng), 0.26)
    save("dull.wav", dull(rng), 0.34)
    save("applause_polite.wav", applause(rng, 3.4, 7, 1.0), 0.42)
    save("applause_wild.wav", applause(rng, 5.2, 16, 1.25), 0.60)


if __name__ == "__main__":
    main()
