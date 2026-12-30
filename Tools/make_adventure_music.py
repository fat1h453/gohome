"""Erzeugt score6.wav: eine eigene Abenteuer-Fanfare für den Figureneditor (kein fremdes Stück).

Nur Standardbibliothek. Ausgabe: Unity/Assets/Resources/score6.wav, mono, 22050 Hz, 16 Bit, nahtlose Schleife.
Aufruf: py -3 Tools/make_adventure_music.py
"""

import math
import os
import random
import struct
import wave

RATE = 22050
BPM = 118
BEAT = 60.0 / BPM

# Tonhöhen in Halbtönen über A3 (MIDI 57)
NOTE = {"D": 50, "E": 52, "F": 53, "G": 55, "A": 57, "Bb": 58, "C": 60, "D5": 62, "F5": 65, "G5": 67, "A5": 69}


def freq(semi):
    return 440.0 * 2 ** ((semi - 57) / 12.0)


# Eigene Melodie in D-Dur-Moll: Thema als (Ton, Schläge)
LEAD = [
    ("D", 1), ("F", 1), ("A", 2), ("G", 1), ("F", 1), ("E", 2),
    ("F", 1), ("G", 1), ("A", 2), ("D5", 1), ("C", 1), ("Bb", 2),
    ("A", 1), ("G", 1), ("F", 1), ("E", 1), ("D", 4),
    ("D5", 1), ("C", 1), ("Bb", 1), ("A", 1), ("G", 2), ("A", 2),
    ("F", 1), ("G", 1), ("A", 1), ("D5", 1), ("F5", 2), ("D5", 2),
    ("C", 1), ("Bb", 1), ("A", 2), ("G", 2), ("D", 4),
]
BASS = ["D", "D", "Bb", "Bb", "C", "C", "A", "A"]  # je zwei Schläge pro Akkord


def brass(f, t):
    # Blech: Sägezahn-artig mit weichen Obertönen und kurzem Anschwellen
    s = 0.0
    for h in range(1, 9):
        s += math.sin(2 * math.pi * f * h * t) / h
    return s * 0.35


def bass(f, t):
    return math.sin(2 * math.pi * f * t) * 0.5


def drum(t, rnd):
    return (rnd.random() * 2 - 1) * math.exp(-t * 38) * 0.6


def main():
    rnd = random.Random(7)
    bars = 16
    total = bars * 4 * BEAT
    n = int(total * RATE)
    out = [0.0] * n

    # Melodie
    pos = 0.0
    for name, beats in LEAD:
        start = int(pos * BEAT * RATE)
        length = int(beats * BEAT * RATE * 0.92)
        f = freq(NOTE[name]) * 2
        for i in range(length):
            if start + i >= n:
                break
            t = i / RATE
            env = min(1.0, t * 40) * math.exp(-t * 1.2 / beats)
            out[start + i] += brass(f, t) * env * 0.55
        pos += beats

    # Bass und Schlagzeug
    for beat in range(bars * 4):
        t0 = beat * BEAT
        start = int(t0 * RATE)
        chord = BASS[(beat // 2) % len(BASS)]
        f = freq(NOTE[chord]) / 2
        length = int(BEAT * RATE)
        for i in range(length):
            if start + i >= n:
                break
            t = i / RATE
            out[start + i] += bass(f, t) * math.exp(-t * 3) * 0.35
        if beat % 2 == 1:
            for i in range(int(0.18 * RATE)):
                if start + i >= n:
                    break
                out[start + i] += drum(i / RATE, rnd) * 0.8
        if beat % 4 == 0:
            for i in range(int(0.3 * RATE)):
                if start + i >= n:
                    break
                t = i / RATE
                out[start + i] += math.sin(2 * math.pi * (110 - 60 * t) * t) * math.exp(-t * 9) * 0.7

    peak = max(1e-6, max(abs(v) for v in out))
    gain = 0.82 / peak
    root = os.path.dirname(os.path.abspath(__file__))
    target = os.path.join(root, "..", "Unity", "Assets", "Resources", "score6.wav")
    with wave.open(target, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        frames = b"".join(struct.pack("<h", int(max(-1, min(1, v * gain)) * 32767)) for v in out)
        w.writeframes(frames)
    print("score6.wav geschrieben:", os.path.normpath(target), f"{total:.1f} s")


if __name__ == "__main__":
    main()
