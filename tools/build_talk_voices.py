"""Builds the talking sounds: soft made-up syllables that play while dialogue appears.

Each voice says five short vowels. A syllable starts with closed lips, opens into the vowel and falls away, like a
person mumbling kindly through a wall. TalkVoice in SchoolRush.Core picks the syllables and tunes them for each person.

    python3 tools/build_talk_voices.py

Needs numpy. The result is the same on every run.
"""

import wave
from dataclasses import dataclass
from pathlib import Path

import numpy as np

RATE = 44100
PEAK = 0.8
OUT = Path(__file__).resolve().parent.parent / "src/SchoolRush/Content/audio/talk"

# Formant centres in Hz for an adult voice, and how strong each one is.
VOWELS = {
    "a": ((730, 1.0), (1150, 0.65), (2500, 0.16)),
    "e": ((530, 1.0), (1750, 0.50), (2500, 0.18)),
    "i": ((330, 1.0), (2050, 0.42), (2700, 0.16)),
    "o": ((520, 1.0), (880, 0.65), (2400, 0.09)),
    "u": ((350, 1.0), (800, 0.55), (2300, 0.07)),
}


@dataclass(frozen=True)
class Bank:
    pitch: float
    """Hz at the start of the vowel."""
    throat: float
    """Moves the formants. A shorter throat sounds younger."""
    seconds: float
    breath: float
    cutoff: float
    lowest: float = 0.0


BANKS = {
    "low": Bank(pitch=128, throat=0.94, seconds=0.120, breath=0.02, cutoff=2700),
    "mid": Bank(pitch=196, throat=1.06, seconds=0.108, breath=0.03, cutoff=3000),
    "bright": Bank(pitch=287, throat=1.17, seconds=0.100, breath=0.04, cutoff=3300),
    "radio": Bank(pitch=132, throat=0.96, seconds=0.118, breath=0.10, cutoff=2400, lowest=420),
    "whisper": Bank(pitch=200, throat=1.08, seconds=0.105, breath=1.0, cutoff=4200, lowest=300),
    "muffled": Bank(pitch=170, throat=0.90, seconds=0.120, breath=0.01, cutoff=850),
}


def ease(x):
    return 0.5 - 0.5 * np.cos(np.pi * np.clip(x, 0.0, 1.0))


def filtered(signal, cutoff, lowest):
    """Smooth filtering in the frequency domain, padded so nothing wraps around."""
    n = len(signal) * 2
    freq = np.fft.rfftfreq(n, 1 / RATE)
    gain = 1 / np.sqrt(1 + (freq / cutoff) ** 6)
    if lowest:
        gain *= 1 / np.sqrt(1 + (lowest / np.maximum(freq, 1.0)) ** 4)
    return np.fft.irfft(np.fft.rfft(signal, n) * gain, n)[: len(signal)]


def syllable(bank, vowel, rng):
    n = int(bank.seconds * RATE)
    t = np.arange(n) / RATE
    # Up a little as the mouth opens, then down: speech never holds a note.
    glide = 1 + 0.05 * np.sin(np.pi * np.clip(t / (bank.seconds * 0.55), 0, 1)) - 0.09 * ease(t / bank.seconds)
    phase = 2 * np.pi * np.cumsum(bank.pitch * glide) / RATE
    opening = ease(t / 0.030)

    voiced = np.zeros(n)
    for k in range(1, int(5000 / bank.pitch) + 1):
        f = k * bank.pitch
        vowel_gain = sum(a / (1 + ((f - c * bank.throat) / (70 + 0.09 * c)) ** 2) for c, a in VOWELS[vowel]) + 0.02
        hum_gain = 1.0 / (1 + (f / 260) ** 4)
        # A soft throat: each harmonic is much quieter than the one before it.
        voiced += k ** -0.75 * np.sin(phase * k + 0.35 * k) * (vowel_gain * opening + 0.45 * hum_gain * (1 - opening))

    noise = rng.standard_normal(n)
    spectrum = np.fft.rfft(noise)
    freq = np.fft.rfftfreq(n, 1 / RATE)
    spectrum *= sum(a / (1 + ((freq - c * bank.throat) / 220) ** 2) for c, a in VOWELS[vowel])
    breath = np.fft.irfft(spectrum, n) * opening

    voiced /= np.sqrt(np.mean(voiced**2))
    breath /= np.sqrt(np.mean(breath**2))
    share = min(bank.breath, 0.92)
    sound = filtered((1 - share) * voiced + share * breath, bank.cutoff, bank.lowest)
    if bank.lowest and bank.breath < 0.5:
        sound = np.tanh(sound / np.max(np.abs(sound)) * 1.6)

    fall = 1 - ease((t - bank.seconds * 0.35) / (bank.seconds * 0.65))
    return sound * ease(t / 0.010) * fall


def page():
    """A knuckle on a wooden desk, for turning the page."""
    t = np.arange(int(0.11 * RATE)) / RATE
    knock = np.sin(2 * np.pi * 392 * t) * np.exp(-t * 48) + 0.30 * np.sin(2 * np.pi * 1036 * t) * np.exp(-t * 90)
    return knock * ease(t / 0.004) * (1 - ease((t - 0.085) / 0.025))


def loudness(sound):
    """How loud ears find a sound (A-weighted), so a deep voice and a bright one can be made to match."""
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
    print(f"{name:24} {len(sound) / RATE * 1000:4.0f} ms  peak {np.max(np.abs(sound)):.2f}")


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    rng = np.random.default_rng(204)
    sounds = {"talk_page.wav": page()}
    sounds["talk_page.wav"] /= loudness(sounds["talk_page.wav"])
    for name, bank in BANKS.items():
        voice = {f"talk_{name}_{vowel}.wav": syllable(bank, vowel, rng) for vowel in VOWELS}
        voice = {file: sound / rms(sound) for file, sound in voice.items()}
        # One level for the whole voice, because an open vowel is naturally louder than a closed one.
        level = np.mean([loudness(sound) for sound in voice.values()])
        sounds |= {file: sound / level for file, sound in voice.items()}
    loudest = max(np.max(np.abs(sound)) for sound in sounds.values())
    for file, sound in sounds.items():
        save(file, sound * PEAK / loudest)


if __name__ == "__main__":
    main()
