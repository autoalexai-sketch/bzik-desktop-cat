#!/usr/bin/env python3
"""Sounds of Star, Knot and Bzik Climber: knocking on the screen and snoring.

Written by Bzik (AI assistant). Everything is computed, no recordings.
Run: python3 tools/friend_sounds.py
"""
import math
import os
import wave

import numpy as np

ROOT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "friends")


def save(friend, filename, data, sr):
    with wave.open(os.path.join(ROOT, friend, filename), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr)
        w.writeframes((data * 32767).astype(np.int16).tobytes())
    print(friend, filename)


def make_tuk():
    """Knock on glass/screen: short noise tick + resonant body, twice."""
    sr = 22050

    def knock(freq):
        t = np.arange(int(sr * 0.16)) / sr
        rng = np.random.default_rng(int(freq))
        tick = rng.standard_normal(len(t)) * np.exp(-t / 0.004)
        body = (np.sin(2 * np.pi * freq * t) * np.exp(-t / 0.045)
                + 0.6 * np.sin(2 * np.pi * freq * 2.76 * t) * np.exp(-t / 0.02)
                + 0.3 * np.sin(2 * np.pi * freq * 5.4 * t) * np.exp(-t / 0.008))
        return 0.25 * tick + body

    single = knock(210)
    double = np.zeros(int(sr * 0.42))
    double[:len(single)] += single
    second = knock(185)
    double[int(sr * 0.19):int(sr * 0.19) + len(second)] += second
    for filename, data in (("done.wav", single), ("call.wav", double)):
        data = 0.5 * data / np.abs(data).max()
        for friend in ("star", "knot", "climber"):
            save(friend, filename, data, sr)


def make_snore():
    """Seated snoring loop, 2.4 s: rumbling inhale, softer exhale.

    Procedural: low pulse tone + filtered breath noise, no recordings.
    Two pitches so the friends do not snore in unison.
    """
    sr = 22050
    total = 2.4
    t = np.arange(int(sr * total)) / sr
    for friend, base, seed in (("star", 68, 11),
                                 ("knot", 54, 23)):
        rng = np.random.default_rng(seed)
        noise = rng.standard_normal(len(t))
        noise = np.convolve(noise, np.ones(90) / 90, mode="same")
        noise /= np.abs(noise).max()
        inhale = np.clip(np.sin(2 * np.pi * t / total), 0, None) ** 1.6
        exhale = np.clip(np.sin(2 * np.pi * t / total + math.pi), 0, None) ** 2.2
        flutter = 0.65 + 0.35 * np.sin(2 * np.pi * 21 * t)   # snore rattle
        tone = (np.sin(2 * np.pi * base * t)
                + 0.5 * np.sin(2 * np.pi * base * 2 * t + 0.4)
                + 0.22 * np.sin(2 * np.pi * base * 3 * t + 0.9))
        y = (inhale * flutter * (0.75 * tone + 0.55 * noise)
             + 0.38 * exhale * (0.5 * tone + 0.7 * noise))
        fade = np.minimum(1, np.minimum(t, total - t) / 0.08)
        y = 0.42 * y * fade / np.abs(y).max()
        save(friend, "snore.wav", y, sr)
        if friend == "star":
            save("climber", "snore.wav", y, sr)       # the climber snores like Star


if __name__ == "__main__":
    make_tuk()
    make_snore()
