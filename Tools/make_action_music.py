"""Erzeugt score7.wav: epische Actionmusik fuer den Figureneditor (eigenes Stueck).

Nur Standardbibliothek. Ausgabe: Unity/Assets/Resources/score7.wav, mono, 22050 Hz, 16 Bit, nahtlose Schleife.
Aufruf: py -3 Tools/make_action_music.py
"""

import math
import os
import random
import struct
import wave

RATE = 22050
BPM = 140
BEAT = 60.0 / BPM
BARS = 16
TAU = 2 * math.pi


def freq(midi):
    return 440.0 * 2 ** ((midi - 69) / 12.0)


# d-Moll: Dm Bb C A, je ein Takt
CHORDS = [(38, (62, 65, 69)), (34, (62, 65, 70)), (36, (64, 67, 72)), (33, (61, 64, 69))]
# Heldenthema, (Ton, Schlaege); 0 = Pause
THEME = [
    (74, 1.5), (72, .5), (74, 1), (77, 1), (76, 1.5), (74, .5), (70, 2),
    (72, 1.5), (74, .5), (76, 1), (79, 1), (81, 3), (0, 1),
    (81, 1.5), (79, .5), (77, 1), (76, 1), (77, 1.5), (74, .5), (70, 2),
    (79, 1), (77, 1), (76, 1), (72, 1), (73, 2), (76, 2),
]


def main():
    rnd = random.Random(11)
    n = int(BARS * 4 * BEAT * RATE)
    out = [0.0] * n

    def add(start, length, gain, sound, attack=.005, release=.06):
        first, count = int(start * RATE), int(length * RATE)
        for i in range(count):
            t = i / RATE
            env = min(1.0, t / attack) * min(1.0, (length - t) / release)
            out[(first + i) % n] += sound(t) * env * gain  # Ausklang laeuft in den Anfang, so bleibt die Schleife nahtlos

    def brass(f):
        return lambda t: sum(math.sin(TAU * f * h * t * (1 + .002 * math.sin(TAU * 5 * t))) / h for h in range(1, 8))

    def strings(f):
        return lambda t: sum(math.sin(TAU * f * d * h * t) / (h * h) for d in (.996, 1, 1.004) for h in (1, 2, 3, 5))

    def low(f):
        return lambda t: math.tanh(2.2 * (math.sin(TAU * f * t) + .5 * math.sin(TAU * f * 2 * t))) 

    def taiko(t):
        return math.sin(TAU * (48 * t + 55 * (1 - math.exp(-t * 18)) / 18)) * math.exp(-t * 7) + (rnd.random() * 2 - 1) * .35 * math.exp(-t * 45)

    def snare(t):
        return (rnd.random() * 2 - 1) * math.exp(-t * 22) + .4 * math.sin(TAU * 190 * t) * math.exp(-t * 30)

    def crash(t):
        return (rnd.random() * 2 - 1) * math.exp(-t * 2.4)

    for bar in range(BARS):
        root, tones = CHORDS[bar % 4]
        at = bar * 4 * BEAT
        # Treibendes Ostinato in Achteln
        for k in range(8):
            tone = tones[(0, 2, 1, 2, 0, 2, 1, 2)[k]]
            add(at + k * BEAT / 2, BEAT / 2 * .8, .075 if k % 2 else .1, strings(freq(tone)), .008, .05)
            add(at + k * BEAT / 2, BEAT / 2 * .7, .16, low(freq(root)), .006, .05)
        # Flaechen
        for tone in tones:
            add(at, 4 * BEAT, .035, strings(freq(tone - 12)), .25, .3)
        # Trommeln
        for beat, gain in ((0, .7), (.75, .35), (1.5, .45), (2, .6), (2.75, .35), (3.5, .45)):
            add(at + beat * BEAT, .45, gain, taiko, .002, .1)
        for beat in (1, 3):
            add(at + beat * BEAT, .22, .22, snare, .002, .05)
        if bar % 4 == 3:
            for k in range(8):
                add(at + (2 + k / 4) * BEAT, .18, .1 + .035 * k, snare, .002, .04)
        if bar % 8 == 0:
            add(at, 2.2, .22, crash, .002, .4)

    # Heldenthema zweimal ueber die 16 Takte, beim zweiten Mal mit Oktave
    for half in range(2):
        at = half * 32 * BEAT
        for tone, beats in THEME:
            if tone:
                add(at, beats * BEAT * .95, .085, brass(freq(tone - 12)), .03, .09)
                if half:
                    add(at, beats * BEAT * .95, .04, brass(freq(tone)), .03, .09)
            at += beats * BEAT

    peak = max(abs(v) for v in out)
    path = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Unity", "Assets", "Resources", "score7.wav")
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(b"".join(struct.pack("<h", int(math.tanh(v / peak * 1.8) * 30000)) for v in out))
    print(path, round(n / RATE, 1), "s")


if __name__ == "__main__":
    main()
