"""Erzeugt Klangschleifen und Einzelklaenge fuer Fernlicht. Braucht nur Python 3, keine Zusatzpakete.

    python Tools/generate_sounds.py                 alles nach Unity/Assets/Resources schreiben
    python Tools/generate_sounds.py twig bear       nur einzelne Klaenge
    python Tools/generate_sounds.py --measure       alle WAV-Dateien im Zielordner vermessen
    Option --out ORDNER                             anderer Zielordner

Jeder Klang hat einen festen Zufallsstart aus seinem Namen, das Ergebnis ist also immer gleich.
Format: 22050 Hz (Laubschritte 44100 Hz), 16 Bit, mono. Die Musik des Vorspanns ist stereo mit 32000 Hz. Namen: bed<Biom>_day / bed<Biom>_night sind nahtlose Schleifen,
Biome wie im Spiel: 0 Dschungel, 1 Herbst, 2 Wueste, 3 Schnee, 4 Wasser.
"""
import array
import cmath
import glob
import math
import multiprocessing
import os
import random
import sys
import wave
import zlib

SR = 22050
LEAF_SR = 44100  # Laubschritte: Ihre Risse sind so kurz, dass die halbe Rate sie dumpf macht
TAU = 2 * math.pi
LOOP = 26.0  # Laenge der Schleifen in Sekunden
BLEND = 3.0  # Ueberblendung am Schleifenpunkt in Sekunden


# ---------------------------------------------------------------- Bausteine


def noise(n, r):
    rnd = r.random
    return [rnd() * 2 - 1 for _ in range(n)]


def curve(points, n):
    """Weiche Kurve durch (Zeit, Wert)-Punkte, ein Wert je Sample."""
    out = [points[-1][1]] * n
    for (t0, v0), (t1, v1) in zip(points, points[1:]):
        a, b = int(t0 * SR), min(n, int(t1 * SR))
        span = max(1, int(t1 * SR) - a)
        for i in range(max(0, a), b):
            k = (i - a) / span
            out[i] = v0 + (v1 - v0) * k * k * (3 - 2 * k)
    for i in range(min(n, int(points[0][0] * SR))):
        out[i] = points[0][1]
    return out


def wander(n, r, spacing, low, high, shape=1.0):
    """Langsam wandernder Zufallswert zwischen low und high."""
    points, t = [], 0.0
    while t < n / SR + spacing * 2:
        points.append((t, low + (high - low) * r.random() ** shape))
        t += spacing * r.uniform(0.6, 1.4)
    return curve(points, n)


def svf(x, freq, q=0.7, mode="lp"):
    """Zustandsfilter. freq ist eine Zahl oder eine Liste mit einem Wert je Sample."""
    moving = isinstance(freq, list)
    s1 = s2 = 0.0
    k = 1.0 / q
    out = [0.0] * len(x)
    f = freq[0] if moving else freq
    kind = {"lp": 0, "bp": 1, "hp": 2}[mode]
    for start in range(0, len(x), 32 if moving else len(x)):
        end = start + 32 if moving else len(x)
        if moving:
            f = freq[start]
        g = math.tan(math.pi * min(f, SR * 0.46) / SR)
        a1 = 1 / (1 + g * (g + k))
        a2 = g * a1
        a3 = g * a2
        for i in range(start, min(end, len(x))):
            v3 = x[i] - s2
            v1 = a1 * s1 + a2 * v3
            v2 = s2 + a2 * s1 + a3 * v3
            s1 = 2 * v1 - s1
            s2 = 2 * v2 - s2
            out[i] = v2 if kind == 0 else (k * v1 if kind == 1 else x[i] - k * v1 - v2)
    return out


def mul(x, y):
    return [a * b for a, b in zip(x, y)] if isinstance(y, list) else [a * y for a in x]


def add(target, x, gain=1.0, at=0.0):
    start = int(at * SR)
    for i in range(max(0, -start), min(len(x), len(target) - start)):
        target[start + i] += x[i] * gain
    return target


def reverb(x, wet, decay=0.78, damp=0.45, tail=0.0):
    """Kleiner Raum: sechs Kammfilter und drei Allpaesse."""
    x = x + [0.0] * int(tail * SR)
    total = [0.0] * len(x)
    for size in (558, 594, 638, 678, 711, 745):
        buffer, pos, last = [0.0] * size, 0, 0.0
        for i, v in enumerate(x):
            y = buffer[pos]
            last = y * (1 - damp) + last * damp
            buffer[pos] = v * 0.16 + last * decay
            pos = pos + 1 if pos + 1 < size else 0
            total[i] += y
    for size in (278, 220, 113):
        buffer, pos = [0.0] * size, 0
        for i, v in enumerate(total):
            y = buffer[pos]
            buffer[pos] = v + y * 0.5
            total[i] = y - v
            pos = pos + 1 if pos + 1 < size else 0
    return [a * (1 - wet * 0.5) + b * wet for a, b in zip(x, total)]


def grains(n, r, rate, low, high, tau=(0.001, 0.004), density=None):
    """Dichter Teppich aus winzigen gedaempften Schlaegen: Blaetter, Regen, Sand, Knistern."""
    out = [0.0] * n
    for _ in range(int(rate * n / SR)):
        start = r.randrange(n)
        level = r.random() ** 2 * (density[start] if density else 1)
        if level < 0.01:
            continue
        f = low * (high / low) ** r.random()
        t = r.uniform(*tau)
        w, phase, fall = TAU * f / SR, r.random() * TAU, math.exp(-1 / (t * SR))
        for i in range(start, min(n, start + int(t * SR * 5))):
            out[i] += math.sin(phase) * level
            phase += w
            level *= fall
    return out


def voice(dur, pitch, formants, env, r, breath=0.12, rough=0.0, vibrato=(0, 0), drive=1.0, jitter=0.012):
    """Tierstimme: Stimmlippen-Impulse mit Atemrauschen durch bewegte Formanten (Start-Hz, End-Hz, Guete, Anteil)."""
    n = int(dur * SR)
    f0, level = curve(pitch, n), curve(env, n)
    source, phase, shake, side, tilt = [0.0] * n, r.random(), 0.0, 1.0, 0.0
    for i in range(n):
        if i % 90 == 0:
            shake = shake * 0.6 + r.uniform(-1, 1) * jitter
        step = f0[i] / SR * (1 + shake + vibrato[1] * math.sin(TAU * vibrato[0] * i / SR))
        phase += step
        if phase >= 1:
            phase -= 1
            side = 1 - rough * r.random()  # ungleiche Schwingungen machen die Stimme rau
        v = 1 - 2 * phase
        if phase < step:
            q = phase / step
            v -= q + q - q * q - 1
        elif phase > 1 - step:
            q = (phase - 1) / step
            v -= q * q + q + q + 1
        tilt += 0.45 * (v * side - tilt)
        source[i] = (tilt + (r.random() * 2 - 1) * breath * (1.4 - phase)) * level[i]
    out = [0.0] * n
    for f_from, f_to, q, gain in formants:
        track = [f_from + (f_to - f_from) * i / n for i in range(n)]
        add(out, svf(source, track, q, "bp"), gain)
    add(out, source, 0.06)
    return [math.tanh(v * drive * 1.6) for v in out]


def burst(dur, r, f_from, f_to, q, env, mode="bp"):
    """Rauschstoss mit wandernder Filterfrequenz."""
    n = int(dur * SR)
    track = curve([(0, f_from), (dur, f_to)], n)
    return mul(svf(noise(n, r), track, q, mode), curve(env, n))


def knock(freqs, tau, r, click=0.4):
    """Schlag auf einen Koerper mit mehreren Eigenschwingungen, zum Beispiel Holz oder Stein."""
    n = int(tau * 7 * SR)
    out = [0.0] * n
    for k, f in enumerate(freqs):
        w, phase, decay = TAU * f / SR, r.random() * 0.4, math.exp(-1 / (tau / (1 + k * 0.5) * SR))
        level = 1 / (1 + k * 0.7)
        for i in range(n):
            out[i] += math.sin(phase) * level
            phase += w
            level *= decay
    hiss = svf(noise(n, r), freqs[-1] * 1.5, 0.8, "bp")
    fall = math.exp(-1 / (0.004 * SR))
    level = click * 3
    for i in range(n):
        out[i] += hiss[i] * level
        level *= fall
    return out


def bell(freqs, tau, r, attack=0.004, shimmer=0.003):
    """Glasig-elektrischer Ton aus leicht verstimmten Teiltoenen."""
    n = int(tau * 5 * SR)
    out = [0.0] * n
    for k, f in enumerate(freqs):
        for detune in (1 - shimmer, 1 + shimmer):
            w, phase = TAU * f * detune / SR, r.random() * TAU
            decay, level = math.exp(-1 / (tau / (1 + k * 0.6) * SR)), 0.5 / (1 + k * 0.9)
            for i in range(n):
                out[i] += math.sin(phase + 0.35 * math.sin(phase * 2)) * level * min(1, i / (attack * SR))
                phase += w
                level *= decay
    return out


def finish(x, peak=0.8, fade=0.006, limit=1.0):
    """Entfernt Gleichanteil, begrenzt weich, pegelt aus und blendet die Raender."""
    x = svf(x, 28, 0.7, "hp")
    top = max(abs(v) for v in x) or 1
    if limit > 1:
        x = svf([math.tanh(v / top * limit) for v in x], 28, 0.7, "hp")
        top = max(abs(v) for v in x)
    x = [v * peak / top for v in x]
    k = int(fade * SR)
    for i in range(k):
        x[-1 - i] *= i / k
    # Kurze Anschlaege nicht wegblenden
    k = k if fade > 0.006 else int(0.001 * SR)
    for i in range(k):
        x[i] *= i / k
    return x


def seamless(x, rms):
    """Schleife: Das ueberzaehlige Ende wird in den Anfang geblendet, danach auf Lautheit gebracht."""
    x = svf(x, 28, 0.7, "hp")
    n, k = int(LOOP * SR), int(BLEND * SR)
    out = x[:n]
    for i in range(k):
        a = i / k * math.pi / 2
        out[i] = x[i] * math.sin(a) + x[n + i] * math.cos(a)
    level = math.sqrt(sum(v * v for v in out) / n)
    # Spitzen weich abfangen, damit einzelne Rufe das Bett nicht ueberragen
    out = [math.tanh(v * rms / level / 0.75) * 0.75 for v in out]
    mean = sum(out) / n
    return [v - mean for v in out]


def bed_length():
    return int((LOOP + BLEND) * SR)


# ---------------------------------------------------------------- Rufe fuer die Schleifen


def bird(r, base, count, sweep=0.35, length=0.09):
    """Vogelphrase aus kurzen Pfiffen mit Atem und Obertoenen."""
    out = [0.0] * int((count * (length * 1.9) + 0.2) * SR)
    t = 0.0
    for _ in range(count):
        d = length * r.uniform(0.7, 1.4)
        f = base * r.uniform(0.85, 1.2)
        n = int(d * SR)
        track = curve([(0, f), (d * r.uniform(0.3, 0.7), f * (1 + sweep * r.uniform(-0.4, 1))), (d, f * r.uniform(0.8, 1.05))], n)
        air = noise(n, r)
        phase, note = 0.0, [0.0] * n
        for i in range(n):
            phase += TAU * track[i] / SR
            note[i] = (math.sin(phase + 0.5 * math.sin(phase)) + 0.12 * math.sin(3 * phase) + 0.25 * air[i]) * math.sin(math.pi * i / n) ** 1.3
        add(out, svf(note, base, 1.2, "bp"), 1, t)
        t += d * r.uniform(1.15, 1.9)
    return out


def cricket(n, r, f, chirps, pause, pulses=3, rate=32):
    """Grille: Pulsgruppen aus schmalbandigem Rauschen und Ton."""
    out, t = [0.0] * n, r.random() * pause
    while t < n / SR:
        for p in range(pulses):
            start, length = int((t + p / rate) * SR), int(0.55 / rate * SR)
            phase, wobble = r.random() * TAU, r.uniform(0.985, 1.015)
            for i in range(start, min(n, start + length)):
                k = (i - start) / length
                phase += TAU * f * wobble / SR * (1 + 0.02 * k)
                out[i] += math.sin(math.pi * k) * (math.sin(phase) * 0.6 + math.sin(phase * 1.013 + 1) * 0.3 + r.uniform(-0.25, 0.25))
        t += pause * r.uniform(0.85, 1.25) + (r.uniform(1, 4) if r.random() < 1 / chirps else 0)
    return svf(out, f, 1.1, "bp")


def waterdrop(r, f, tau=0.05):
    """Wassertropfen: aufsteigende, rasch ausklingende Luftblase plus kleiner Spritzer."""
    n = int(tau * 7 * SR)
    phase, out = 0.0, [0.0] * n
    for i in range(n):
        t = i / SR
        phase += TAU * f * (1 + 1.7 * t / tau * 0.25) / SR
        out[i] = math.sin(phase) * math.exp(-t / tau) * min(1, i / 20) + r.uniform(-0.3, 0.3) * math.exp(-t / 0.003)
    return out


def scatter(target, r, every, make, gain, start=0.5):
    """Verteilt einen Ruf in unregelmaessigen Abstaenden."""
    t = start
    end = len(target) / SR
    while t < end:
        add(target, make(), gain * r.uniform(0.4, 1), t)
        t += every * r.uniform(0.5, 1.6)
    return target


# ---------------------------------------------------------------- Schleifen je Biom


def bed0_day(r):  # Dschungel: Blaetterdach, Zikaden, Voegel, Tropfen
    n = bed_length()
    air = noise(n, r)
    out = mul(svf(air, 420, 0.6, "bp"), wander(n, r, 3, 0.5, 1.1))
    add(out, mul(svf(air, 2300, 0.6, "bp"), wander(n, r, 2.2, 0.08, 0.4, 2)))
    add(out, grains(n, r, 230, 1800, 5200, density=wander(n, r, 1.7, 0.05, 1, 2.4)), 0.35)
    cicada = svf(svf(noise(n, r), 5200, 5, "bp"), 5200, 3, "bp")
    swell = wander(n, r, 4, 0.0, 1, 1.6)
    add(out, [c * s * (0.55 + 0.45 * math.sin(TAU * 38 * i / SR)) for i, (c, s) in enumerate(zip(cicada, swell))], 0.55)
    far = [0.0] * n
    scatter(far, r, 1.5, lambda: bird(r, r.choice((1700, 2300, 2900)), r.randint(2, 5)), 0.3)
    scatter(far, r, 4.5, lambda: bird(r, 1150, r.randint(1, 3), 0.7, 0.2), 0.32)
    scatter(far, r, 1.1, lambda: waterdrop(r, r.uniform(700, 1500), 0.03), 0.14)
    return seamless(add(out, reverb(far, 0.75)), 0.09)


def bed0_night(r):  # Dschungel nachts: Grillen, ferne Froesche, tiefe Luft
    n = bed_length()
    out = mul(svf(noise(n, r), 210, 0.8, "bp"), wander(n, r, 4, 0.5, 1.3))
    add(out, grains(n, r, 45, 1200, 3600, density=wander(n, r, 2.5, 0, 1, 4)), 0.3)
    insects = [0.0] * n
    for f, pause, gain in ((3650, 0.82, 0.3), (4150, 1.07, 0.2), (3300, 1.35, 0.17)):
        add(insects, mul(cricket(n, r, f, 14, pause), wander(n, r, 5, 0.15, 1)), gain)
    croak = lambda: voice(0.3, [(0, 92), (0.3, 78)], [(420, 380, 5, 1), (1050, 950, 6, 0.4)], [(0, 0), (0.05, 1), (0.2, 0.6), (0.3, 0)], r, 0.1, 0.6)
    scatter(insects, r, 3.4, croak, 0.32)
    return seamless(add(out, reverb(insects, 0.6)), 0.06)


def bed1_day(r):  # Herbst: warmer Wind, rollendes Laub, einzelne Voegel, Bienen
    n = bed_length()
    gusts = wander(n, r, 2.8, 0.25, 1.15, 1.3)
    air = noise(n, r)
    out = mul(svf(air, [260 + 330 * g for g in gusts], 0.8, "bp"), gusts)
    add(out, mul(svf(air, 1500, 0.5, "bp"), [g * g * 0.22 for g in gusts]))
    add(out, grains(n, r, 420, 2200, 6500, (0.001, 0.005), [g ** 3 for g in gusts]), 0.5)
    far = [0.0] * n
    scatter(far, r, 3.6, lambda: bird(r, r.choice((2100, 2600, 3300)), r.randint(3, 6), 0.25, 0.07), 0.24)
    hum = lambda: voice(1.9, [(0, 205), (0.8, 228), (1.9, 190)], [(420, 460, 2, 1), (1300, 1200, 3, 0.4)], [(0, 0), (0.8, 1), (1.9, 0)], r, 0.25, 0.25, (17, 0.02))
    scatter(far, r, 8, hum, 0.1, 3)
    return seamless(add(out, reverb(far, 0.55)), 0.085)


def bed1_night(r):  # Herbst nachts: hohler Wind, wenig Laub, eine einsame Grille
    n = bed_length()
    gusts = wander(n, r, 4, 0.2, 1, 1.5)
    air = noise(n, r)
    out = mul(svf(air, [170 + 160 * g for g in gusts], 1.3, "bp"), gusts)
    add(out, mul(svf(air, [430 + 200 * g for g in gusts], 7, "bp"), [g * g * 0.35 for g in gusts]))
    add(out, grains(n, r, 80, 1900, 4800, (0.001, 0.004), [g ** 4 for g in gusts]), 0.45)
    add(out, reverb(cricket(n, r, 3500, 7, 1.6, 2, 24), 0.5), 0.11)
    return seamless(out, 0.055)


def bed2_day(r):  # Wueste: trockener Wind, rieselnder Sand, flirrende Hitze
    n = bed_length()
    gusts = wander(n, r, 3.2, 0.2, 1.1, 1.3)
    air = noise(n, r)
    out = mul(svf(air, [230 + 420 * g for g in gusts], 1.0, "bp"), gusts)
    add(out, mul(svf(air, 4600, 0.8, "bp"), [0.04 + g * g * 0.22 for g in gusts]))
    add(out, grains(n, r, 700, 3800, 8200, (0.0006, 0.002), [0.08 + g ** 3 for g in gusts]), 0.4)
    heat = svf(svf(noise(n, r), 6700, 7, "bp"), 6700, 4, "bp")
    slow = wander(n, r, 3.5, 0.1, 1, 1.4)
    add(out, [h * s * (0.5 + 0.5 * math.sin(TAU * 61 * i / SR)) for i, (h, s) in enumerate(zip(heat, slow))], 0.75)
    # Schwebende Luft: tiefes, unruhiges Zittern
    low = svf(noise(n, r), 85, 4, "bp")
    add(out, [v * (0.6 + 0.4 * math.sin(TAU * 5.3 * i / SR + math.sin(i / SR))) for i, v in enumerate(low)], 0.9)
    return seamless(out, 0.08)


def bed2_night(r):  # Wueste nachts: kalte Weite, singende Duene
    n = bed_length()
    gusts = wander(n, r, 5, 0.2, 1, 1.4)
    air = noise(n, r)
    out = mul(svf(air, [150 + 130 * g for g in gusts], 1.2, "bp"), gusts)
    for f, gain in ((138, 0.7), (207, 0.35), (279, 0.2)):
        track = [f * (1 + 0.05 * g) for g in gusts]
        add(out, mul(svf(svf(air, track, 14, "bp"), track, 6, "bp"), wander(n, r, 6, 0.1, 1.2, 1.5)), gain * 2.2)
    add(out, grains(n, r, 60, 3500, 7000, (0.0006, 0.002), [g ** 4 for g in gusts]), 0.35)
    add(out, reverb(cricket(n, r, 4300, 4, 2.1, 2, 26), 0.6), 0.07)
    return seamless(out, 0.055)


def bed3_day(r):  # Schnee: anhaltender Sturm mit Pfeifen und Schneegriesel
    n = bed_length()
    gusts = wander(n, r, 2.1, 0.35, 1.2, 1.1)
    air = noise(n, r)
    out = mul(svf(air, [190 + 260 * g for g in gusts], 0.7, "bp"), gusts)
    add(out, mul(svf(air, [900 + 900 * g for g in gusts], 0.6, "bp"), [g * g * 0.4 for g in gusts]))
    for low, high, gain in ((520, 900, 1.2), (980, 1500, 0.65)):
        track = wander(n, r, 1.6, low, high)
        add(out, mul(svf(svf(air, track, 16, "bp"), track, 8, "bp"), wander(n, r, 1.9, 0, 1, 1.7)), gain)
    add(out, mul(svf(air, 5200, 0.7, "bp"), [0.05 + 0.2 * g * g for g in gusts]))
    add(out, grains(n, r, 300, 4000, 8500, (0.0005, 0.0015), [g * g for g in gusts]), 0.25)
    return seamless(out, 0.1)


def bed3_night(r):  # Schnee nachts: tiefer, hohler, mit langen Pausen im Pfeifen
    n = bed_length()
    gusts = wander(n, r, 3.6, 0.25, 1.1, 1.3)
    air = noise(n, r)
    out = mul(svf(air, [130 + 170 * g for g in gusts], 0.9, "bp"), gusts)
    track = wander(n, r, 3, 380, 640)
    add(out, mul(svf(svf(air, track, 20, "bp"), track, 10, "bp"), wander(n, r, 3.2, 0, 1, 2.4)), 1.8)
    add(out, mul(svf(air, 3600, 0.6, "bp"), [0.03 + 0.08 * g * g for g in gusts]))
    return seamless(out, 0.07)


def rain(n, r, rate, body, bright):
    air = noise(n, r)
    level = wander(n, r, 3.5, 0.7, 1.1)
    out = mul(svf(svf(air, 1100, 0.7, "hp"), 6500, 0.6, "lp"), [v * bright for v in level])
    add(out, mul(svf(air, 520, 0.6, "bp"), level), body)
    add(out, grains(n, r, rate, 1300, 6000, (0.0008, 0.004)), 0.4)
    return out


def downpour(n, r):
    """Wolkenbruch: breites Rauschen in Schwaden, dichter Tropfenteppich und das Trommeln auf Blaettern und Wasser."""
    gusts = wander(n, r, 2.2, 0.62, 1.15)
    out = mul(rain(n, r, 2600, 0.42, 0.34), gusts)
    add(out, mul(svf(noise(n, r), 210, 0.6, "bp"), gusts), 0.55)
    add(out, grains(n, r, 420, 500, 1900, (0.002, 0.009), gusts), 0.55)
    return out


def bed4_day(r):  # Wasser: Wolkenbruch, Teich, ferner Wasserfall
    n = bed_length()
    out = downpour(n, r)
    add(out, mul(svf(noise(n, r), 260, 0.6, "bp"), wander(n, r, 5, 0.7, 1)), 0.4)
    drops = [0.0] * n
    scatter(drops, r, 0.16, lambda: waterdrop(r, r.uniform(480, 1700), r.uniform(0.012, 0.035)), 0.4)
    scatter(drops, r, 1.4, lambda: waterdrop(r, r.uniform(260, 420), 0.06), 0.45)
    return seamless(add(out, reverb(drops, 0.45)), 0.165)


def bed4_night(r):  # Wasser nachts: dunkler gefaerbter Wolkenbruch, einzelne schwere Tropfen
    n = bed_length()
    out = svf(downpour(n, r), 3800, 0.6, "lp")
    add(out, mul(svf(noise(n, r), 170, 0.8, "bp"), wander(n, r, 4, 0.5, 1.2)), 0.6)
    drops = [0.0] * n
    scatter(drops, r, 0.55, lambda: waterdrop(r, r.uniform(420, 1200), r.uniform(0.02, 0.05)), 0.5)
    scatter(drops, r, 3.2, lambda: waterdrop(r, r.uniform(150, 240), 0.11), 0.6)
    return seamless(add(out, reverb(drops, 0.7, 0.84)), 0.15)


# ---------------------------------------------------------------- Umgebung: Einzelklaenge


def twig(r):
    out = [0.0] * int(0.7 * SR)
    t = 0.02
    for k in range(r.randint(3, 4)):
        add(out, knock([r.uniform(700, 1000), 1700, 2900], 0.008, r, 1.4), 1 - k * 0.22, t)
        t += r.uniform(0.02, 0.09)
    add(out, mul(grains(int(0.4 * SR), r, 260, 1500, 5000), curve([(0, 1), (0.4, 0)], int(0.4 * SR))), 0.5, 0.05)
    return finish(reverb(out, 0.35, tail=0.3), 0.7)


def creak(r, dur, f0, f1, body):
    """Knarren: ruckweises Haften und Gleiten regt den Holzkoerper an."""
    n = int(dur * SR)
    speed, out, t = curve([(0, f0), (dur * 0.6, f1), (dur, f0 * 0.8)], n), [0.0] * n, 0.0
    env = curve([(0, 0), (dur * 0.25, 1), (dur * 0.7, 0.7), (dur, 0)], n)
    while int(t * SR) < n:
        i = int(t * SR)
        for j in range(i, min(n, i + 40)):
            out[j] += (1 - (j - i) / 40) * env[i] * r.uniform(0.6, 1)
        t += 1 / (speed[i] * r.uniform(0.85, 1.2))
    total = [0.0] * n
    for f, q, g in body:
        add(total, svf(out, f, q, "bp"), g)
    return total


def vine(r):
    out = creak(r, 1.3, 26, 48, ((310, 9, 1), (760, 10, 0.7), (1500, 8, 0.3)))
    add(out, burst(1.1, r, 1800, 3200, 0.7, [(0, 0), (0.4, 1), (1.1, 0)]), 0.22, 0.1)
    return finish(reverb(out, 0.4, tail=0.4), 0.55)


def woodcreak(r):
    return finish(reverb(creak(r, 1.9, 17, 39, ((210, 10, 1), (520, 12, 0.8), (1130, 9, 0.35))), 0.45, tail=0.6), 0.6)


def woodpecker(r):
    out = [0.0] * int(1.3 * SR)
    for k in range(13):
        add(out, knock([880, 1480, 2300], 0.011, r, 0.9), math.sin(math.pi * (k + 1) / 15), 0.02 + k * 0.058 + r.uniform(0, 0.004))
    return finish(reverb(out, 0.6, 0.8, tail=0.6), 0.5)


def leafgust(r):
    n = int(2.6 * SR)
    env = curve([(0, 0), (0.9, 1), (1.5, 0.6), (2.6, 0)], n)
    out = grains(n, r, 1500, 1900, 6800, (0.001, 0.004), env)
    add(out, mul(svf(noise(n, r), [500 + 900 * e for e in env], 0.7, "bp"), env), 0.5)
    return finish(out, 0.5, 0.03)


def gust(r):
    n = int(3.4 * SR)
    env = curve([(0, 0), (1.3, 1), (2.0, 0.65), (3.4, 0)], n)
    air = noise(n, r)
    out = mul(svf(air, [180 + 620 * e for e in env], 1.1, "bp"), env)
    whistle = [420 + 420 * e for e in env]
    add(out, mul(svf(air, whistle, 12, "bp"), [e * e for e in env]), 0.6)
    return finish(add(out, mul(svf(air, 3200, 0.6, "bp"), [e ** 3 for e in env]), 0.14), 0.6, 0.04)


def birdcall(r):
    out = bird(r, 2350, 4, 0.3, 0.1)
    return finish(reverb(add(out + [0.0] * (SR // 2), bird(r, 2900, 3, 0.2, 0.07), 0.6, 0.55), 0.6, 0.84, tail=0.5), 0.45)


def owl(r):
    out = [0.0] * int(2.3 * SR)
    for at, dur, f in ((0.0, 0.22, 372), (0.42, 0.16, 360), (0.72, 0.75, 388)):
        hoot = voice(dur, [(0, f * 0.93), (dur * 0.3, f), (dur, f * 0.9)], [(f, f * 0.95, 6, 1), (f * 2, f * 2, 7, 0.12)], [(0, 0), (dur * 0.25, 1), (dur * 0.7, 0.8), (dur, 0)], r, 0.35, 0.05, (6, 0.006))
        add(out, hoot, 1, at)
    return finish(reverb(out, 0.7, 0.85, tail=0.6), 0.5)


def nightcall(r):  # unbekanntes Nachttier im Dschungel, klagend
    call = voice(1.5, [(0, 300), (0.35, 540), (0.8, 470), (1.5, 230)], [(700, 480, 5, 1), (1500, 1100, 6, 0.5), (2700, 2300, 7, 0.15)], [(0, 0), (0.2, 0.9), (0.9, 0.7), (1.5, 0)], r, 0.3, 0.35, (7, 0.03))
    return finish(reverb(call, 0.8, 0.87, tail=1.2), 0.5)


def growlFar(r):
    growl = voice(2.0, [(0, 58), (0.7, 74), (2.0, 49)], [(260, 210, 3, 1), (620, 480, 4, 0.5)], [(0, 0), (0.6, 1), (1.3, 0.7), (2.0, 0)], r, 0.4, 0.75)
    return finish(reverb(svf(growl, 900, 0.7), 0.7, 0.86, tail=0.9), 0.55)


def icewhistle(r):
    n = int(3.2 * SR)
    env = curve([(0, 0), (1.1, 1), (1.9, 0.5), (2.4, 0.8), (3.2, 0)], n)
    track = curve([(0, 640), (1.2, 1080), (1.9, 860), (2.5, 980), (3.2, 590)], n)
    air = noise(n, r)
    out = mul(svf(svf(air, track, 22, "bp"), track, 14, "bp"), env)
    add(out, mul(svf(air, 420, 0.8, "bp"), env), 0.1)
    return finish(reverb(out, 0.5, 0.84, tail=0.5), 0.45, 0.04)


def icecrack(r):
    out = [0.0] * int(1.7 * SR)
    add(out, knock([190, 430, 910, 2100], 0.05, r, 1.5), 1, 0.01)
    t = 0.05
    for k in range(9):
        add(out, knock([r.uniform(900, 2600), 3600], 0.01, r, 1.2), 0.5 * 0.82 ** k, t)
        t += r.uniform(0.03, 0.13)
    sweep = burst(0.9, r, 4200, 700, 6, [(0, 0), (0.02, 1), (0.9, 0)])
    return finish(reverb(add(out, sweep, 0.35), 0.6, 0.85, tail=0.6), 0.65, limit=1.8)


def howl(r, f, dur, gain=1.0):
    return mul(voice(dur, [(0, f * 0.62), (dur * 0.22, f), (dur * 0.65, f * 0.97), (dur, f * 0.7)], [(f * 1.1, f, 4, 1), (980, 820, 6, 0.4), (2100, 1900, 7, 0.08)], [(0, 0), (dur * 0.2, 0.9), (dur * 0.7, 0.8), (dur, 0)], r, 0.12, 0.08, (5, 0.012)), gain)


def wolfFar(r):
    out = [0.0] * int(4.4 * SR)
    add(out, howl(r, 415, 2.7), 1, 0)
    add(out, howl(r, 498, 2.2), 0.55, 1.5)
    return finish(reverb(svf(out, 1500, 0.7), 0.85, 0.88, tail=0.9), 0.5)


def drips(r):
    out = [0.0] * int(1.5 * SR)
    for t in (0.02, 0.2, 0.31, 0.74, 0.98):
        add(out, waterdrop(r, r.uniform(520, 1300), r.uniform(0.03, 0.06)), r.uniform(0.4, 1), t)
    return finish(reverb(out, 0.6, 0.85, tail=0.5), 0.5)


def deepBubble(r):
    out = [0.0] * int(1.6 * SR)
    t = 0.0
    while t < 1.3:
        add(out, waterdrop(r, r.uniform(95, 260), r.uniform(0.06, 0.12)), r.uniform(0.3, 1), t)
        t += r.uniform(0.07, 0.24)
    return finish(reverb(svf(out, 900, 0.7), 0.5, 0.84, tail=0.6), 0.6)


def sandhiss(r):
    n = int(2.4 * SR)
    env = curve([(0, 0), (0.8, 1), (1.4, 0.5), (2.4, 0)], n)
    out = grains(n, r, 2600, 3600, 8500, (0.0005, 0.0018), env)
    return finish(add(out, mul(svf(noise(n, r), 5200, 0.8, "bp"), env), 0.3), 0.42, 0.03)


def heatping(r):  # Stein dehnt sich in der Hitze
    out = [0.0] * int(0.9 * SR)
    add(out, knock([1240, 2150, 3870], 0.03, r, 0.7), 1, 0.01)
    add(out, knock([980, 1760, 3100], 0.02, r, 0.7), 0.5, 0.16 + r.uniform(0, 0.1))
    return finish(reverb(out, 0.55, 0.82, tail=0.5), 0.45)


def buzzard(r):
    cry = voice(1.15, [(0, 1250), (0.16, 1780), (0.6, 1500), (1.15, 1050)], [(1900, 1500, 4, 1), (3300, 2800, 5, 0.6)], [(0, 0), (0.08, 1), (0.6, 0.6), (1.15, 0)], r, 0.4, 0.3, (11, 0.012))
    return finish(reverb(cry, 0.75, 0.86, tail=0.9), 0.45)


def dunesong(r):  # summende Duene
    n = int(4.0 * SR)
    air, env = noise(n, r), curve([(0, 0), (1.5, 1), (2.6, 0.7), (4, 0)], n)
    out = [0.0] * n
    for f, gain in ((92, 1), (138, 0.6), (187, 0.4), (276, 0.2)):
        track = wander(n, r, 1.2, f * 0.97, f * 1.03)
        add(out, mul(svf(svf(air, track, 26, "bp"), track, 10, "bp"), env), gain * 3)
    return finish(reverb(out, 0.4, 0.85, tail=0.4), 0.5, 0.05)


def coyote(r):
    out = [0.0] * int(2.6 * SR)
    for k in range(3):
        add(out, voice(0.13, [(0, 520), (0.13, 760)], [(900, 1100, 4, 1), (2100, 2300, 5, 0.4)], [(0, 0), (0.03, 1), (0.13, 0)], r, 0.2, 0.3), 0.7, k * 0.21)
    add(out, howl(r, 720, 1.7), 1, 0.7)
    return finish(reverb(svf(out, 2200, 0.7), 0.8, 0.87, tail=0.7), 0.45)


# ---------------------------------------------------------------- Tiere


def lizard(r):
    out = [0.0] * int(1.0 * SR)
    for at in (0.0, 0.34, 0.68):
        for k, f in enumerate((1500, 1050)):
            call = voice(0.09, [(0, f), (0.09, f * 0.72)], [(f * 1.3, f, 4, 1), (3100, 2700, 5, 0.6)], [(0, 0), (0.01, 1), (0.09, 0)], r, 0.5, 0.5)
            add(out, call, 1 - k * 0.2, at + k * 0.11)
    return finish(reverb(out, 0.15, tail=0.2), 0.6)


def lizardAtk(r):
    out = burst(0.75, r, 3000, 5200, 0.8, [(0, 0), (0.07, 1), (0.4, 0.6), (0.75, 0)])
    add(out, voice(0.35, [(0, 640), (0.12, 900), (0.35, 480)], [(1500, 1200, 4, 1), (3200, 2900, 5, 0.6)], [(0, 0), (0.03, 1), (0.35, 0)], r, 0.7, 0.8), 0.7)
    return finish(out, 0.75, limit=1.6)


def monkey(r):
    out, t = [0.0] * int(1.5 * SR), 0.0
    for k in range(7):
        d, f = r.uniform(0.09, 0.15), 330 + 60 * k
        add(out, voice(d, [(0, f), (d * 0.5, f * 1.5), (d, f * 0.95)], [(780, 1100, 4, 1), (1500, 1900, 5, 0.6), (2900, 3000, 6, 0.2)], [(0, 0), (d * 0.3, 1), (d, 0)], r, 0.25, 0.25), 0.5 + 0.07 * k, t)
        t += d + r.uniform(0.04, 0.09)
    return finish(reverb(out, 0.3, tail=0.3), 0.65)


def monkeyAtk(r):
    out = voice(0.85, [(0, 700), (0.1, 1350), (0.5, 1150), (0.85, 620)], [(1300, 1200, 3, 1), (2500, 2300, 4, 0.8), (3900, 3600, 5, 0.3)], [(0, 0), (0.04, 1), (0.55, 0.8), (0.85, 0)], r, 0.5, 0.7, (23, 0.05), 1.6)
    return finish(reverb(out, 0.2, tail=0.2), 0.75, limit=1.5)


def bark(r, f, size, dur=0.19, rough=0.45):
    env = [(0, 0), (0.012, 1), (dur * 0.5, 0.7), (dur, 0)]
    return voice(dur, [(0, f * 0.8), (dur * 0.2, f * 1.35), (dur, f * 0.75)], [(620 * size, 460 * size, 3, 1), (1350 * size, 1100 * size, 4, 0.7), (2600 * size, 2300 * size, 5, 0.3)], env, r, 0.45, rough, drive=1.7)


def growl(r, f, size, dur):
    return voice(dur, [(0, f * 0.85), (dur * 0.6, f), (dur, f * 1.15)], [(480 * size, 560 * size, 3, 1), (1150 * size, 1250 * size, 4, 0.5), (2300 * size, 2400 * size, 5, 0.2)], [(0, 0), (dur * 0.2, 0.7), (dur * 0.85, 1), (dur, 0)], r, 0.55, 0.85)


def husky(r):  # singendes "Wuhuu"
    out = [0.0] * int(1.9 * SR)
    add(out, voice(0.5, [(0, 300), (0.25, 460), (0.5, 380)], [(520, 760, 4, 1), (1050, 1300, 5, 0.5), (2400, 2500, 6, 0.15)], [(0, 0), (0.1, 0.8), (0.5, 0)], r, 0.15, 0.15), 0.8)
    add(out, voice(1.2, [(0, 420), (0.3, 590), (0.6, 500), (0.8, 570), (1.2, 330)], [(560, 700, 4, 1), (1150, 950, 5, 0.5), (2500, 2300, 6, 0.12)], [(0, 0), (0.2, 1), (0.8, 0.7), (1.2, 0)], r, 0.15, 0.15, (6, 0.02)), 1, 0.52)
    return finish(reverb(out, 0.3, tail=0.4), 0.65)


def huskyAtk(r):
    out = [0.0] * int(1.15 * SR)
    add(out, growl(r, 105, 1.05, 0.65), 0.7)
    add(out, bark(r, 330, 1.1), 1.2, 0.6)
    add(out, bark(r, 360, 1.1), 1, 0.85)
    return finish(reverb(out, 0.15, tail=0.15), 0.8, limit=1.6)


def rescueDog(r):  # zwei tiefe, freundliche Beller
    out = [0.0] * int(0.9 * SR)
    add(out, bark(r, 205, 0.8, 0.22, 0.25), 1)
    add(out, bark(r, 220, 0.8, 0.24, 0.25), 0.9, 0.42)
    return finish(reverb(out, 0.25, tail=0.3), 0.65)


def rescueDogAtk(r):
    out = [0.0] * int(1.2 * SR)
    add(out, growl(r, 78, 0.8, 0.7), 0.8)
    add(out, bark(r, 190, 0.8, 0.25, 0.7), 1.3, 0.66)
    return finish(reverb(out, 0.15, tail=0.2), 0.8, limit=1.6)


def bear(r):
    out = voice(1.7, [(0, 62), (0.5, 88), (1.1, 80), (1.7, 52)], [(330, 260, 2.5, 1), (760, 600, 3, 0.7), (1900, 1600, 4, 0.2)], [(0, 0), (0.35, 0.8), (1.1, 1), (1.7, 0)], r, 0.25, 0.7, drive=1.4)
    out = svf(out, 2200, 0.7)
    return finish(reverb(out, 0.3, tail=0.5), 0.7, limit=1.4)


def bearAtk(r):
    out = voice(1.45, [(0, 78), (0.35, 142), (0.9, 118), (1.45, 66)], [(480, 380, 2.5, 1), (1050, 820, 3, 0.9), (2400, 2100, 4, 0.4)], [(0, 0), (0.12, 0.9), (0.8, 1), (1.45, 0)], r, 0.25, 0.75, (19, 0.05), 2)
    add(out, burst(1.3, r, 700, 400, 0.8, [(0, 0), (0.2, 1), (1.3, 0)]), 0.18)
    out = svf(out, 2600, 0.7)
    return finish(reverb(out, 0.25, tail=0.4), 0.85, limit=1.8)


def shark(r):  # etwas Grosses schiebt Wasser
    n = int(1.6 * SR)
    env = curve([(0, 0), (0.5, 1), (1.6, 0)], n)
    out = mul(svf(noise(n, r), [130 + 260 * e for e in env], 1.4, "bp"), env)
    for _ in range(9):
        add(out, waterdrop(r, r.uniform(130, 420), r.uniform(0.04, 0.09)), r.uniform(0.05, 0.2), r.uniform(0.1, 1.2))
    return finish(reverb(out, 0.35, tail=0.3), 0.7)


def sharkAtk(r):
    out = burst(1.3, r, 420, 2600, 0.7, [(0, 0), (0.35, 0.5), (0.5, 1), (1.3, 0)])
    add(out, mul(grains(int(0.9 * SR), r, 1300, 700, 4500, (0.002, 0.008)), curve([(0, 1), (0.9, 0)], int(0.9 * SR))), 0.45, 0.45)
    add(out, knock([95, 170, 520], 0.06, r, 1), 0.9, 0.48)
    return finish(reverb(out, 0.2, tail=0.2), 0.85, limit=1.7)


def clicks(r, count, spacing, freqs, tau=0.006):
    out, t = [0.0] * int((count * spacing * 1.6 + 0.15) * SR), 0.01
    for _ in range(count):
        add(out, knock([f * r.uniform(0.9, 1.12) for f in freqs], tau, r, 1.1), r.uniform(0.45, 1), t)
        t += spacing * r.uniform(0.6, 1.5)
    return out


def scorpion(r):
    out = clicks(r, 14, 0.05, (1500, 2900, 4700), 0.009)
    return finish(reverb(out, 0.2, tail=0.15), 0.65, limit=2.5)


def scorpionAtk(r):
    out = [0.0] * int(0.95 * SR)
    add(out, clicks(r, 9, 0.03, (1500, 2900, 4700)), 0.7)
    add(out, burst(0.28, r, 900, 4200, 1.4, [(0, 0), (0.2, 1), (0.28, 0)]), 0.9, 0.38)
    add(out, knock([720, 1650, 3300], 0.025, r, 1.6), 1.2, 0.64)
    return finish(reverb(out, 0.12, tail=0.1), 0.8, limit=2.6)


def snake(r):  # Rassel mit an- und abschwellendem Tempo
    dur = 1.7
    n = int(dur * SR)
    env = curve([(0, 0), (0.25, 0.8), (1.2, 1), (dur, 0)], n)
    rate = curve([(0, 17), (0.6, 27), (dur, 21)], n)
    air, phase, out = svf(noise(n, r), 5600, 1.1, "bp"), 0.0, [0.0] * n
    for i in range(n):
        phase = (phase + rate[i] / SR) % 1
        out[i] = air[i] * env[i] * math.exp(-phase * 5.5)
    add(out, mul(svf(noise(n, r), 3800, 0.9, "bp"), env), 0.12)
    return finish(out, 0.6, 0.01)


def snakeAtk(r):
    out = burst(0.95, r, 6200, 3400, 0.8, [(0, 0), (0.05, 1), (0.35, 0.45), (0.95, 0)])
    add(out, burst(0.16, r, 700, 2600, 1.2, [(0, 0), (0.1, 1), (0.16, 0)]), 0.8, 0.3)
    return finish(out, 0.75, limit=1.5)


def crackle(n, r, env):
    return grains(n, r, 190, 900, 5200, (0.001, 0.006), env)


def fireDino(r):
    dur = 1.9
    n = int(dur * SR)
    out = voice(dur, [(0, 52), (0.6, 70), (dur, 44)], [(300, 240, 2.5, 1), (820, 640, 3.5, 0.6), (2200, 1900, 5, 0.15)], [(0, 0), (0.4, 0.9), (1.2, 0.8), (dur, 0)], r, 0.45, 0.9, (14, 0.04), 1.5)
    add(out, crackle(n, r, curve([(0, 0.1), (0.8, 1), (dur, 0.1)], n)), 0.4)
    return finish(reverb(out, 0.3, tail=0.4), 0.72, limit=1.4)


def fireDinoAtk(r):
    out = [0.0] * int(2.0 * SR)
    add(out, voice(1.2, [(0, 90), (0.3, 190), (0.75, 150), (1.2, 74)], [(520, 420, 2.5, 1), (1200, 950, 3, 0.9), (2700, 2300, 4, 0.4)], [(0, 0), (0.08, 0.9), (0.8, 1), (1.2, 0)], r, 0.28, 0.8, (21, 0.06), 2.1))
    out = svf(out, 3000, 0.7)
    n = int(1.3 * SR)
    env = curve([(0, 0), (0.12, 1), (0.6, 0.7), (1.3, 0)], n)
    fire = mul(svf(noise(n, r), [350 + 900 * e for e in env], 0.6, "bp"), env)
    add(fire, crackle(n, r, env), 0.5)
    add(out, fire, 1.1, 0.65)
    return finish(reverb(out, 0.2, tail=0.3), 0.88, limit=1.8)


def parrot(r):
    out = [0.0] * int(1.25 * SR)
    for at, d, f in ((0, 0.24, 980), (0.33, 0.17, 1150), (0.58, 0.42, 900)):
        add(out, voice(d, [(0, f * 0.8), (d * 0.25, f * 1.3), (d, f * 0.85)], [(1750, 1500, 3, 1), (2900, 2600, 4, 0.9), (4300, 4000, 5, 0.4)], [(0, 0), (0.02, 1), (d * 0.6, 0.8), (d, 0)], r, 0.55, 0.65, (31, 0.05), 1.4), 1, at)
    return finish(reverb(out, 0.4, 0.8, tail=0.5), 0.6)


# ---------------------------------------------------------------- Donner und Signale


def thunder(r, dur, crack, dark):
    """Donner. crack ist der Anteil des trockenen Knalls eines nahen Einschlags, dark die Tiefe des Rollens in Hz."""
    n = int(dur * SR)
    # Rollen: mehrere Schlaege aus verschiedenen Entfernungen ueberlagern sich
    env = [0.0] * n
    t, level = 0.03, 1.0
    while t < dur * 0.75:
        start, tau = int(t * SR), r.uniform(0.18, 0.6)
        for i in range(start, min(n, start + int(tau * 5 * SR))):
            k = (i - start) / SR
            env[i] += level * min(1, k / 0.02) * math.exp(-k / tau)
        t += r.uniform(0.14, 0.5)
        level *= r.uniform(0.76, 1.0)
    air = noise(n, r)
    out = mul(svf(air, [dark + 170 * min(1, e) for e in env], 0.7, "lp"), env)
    add(out, mul(svf(air, 420, 0.6, "bp"), [e * e for e in env]), 0.26)
    if crack:
        # Naher Einschlag: mehrere dicht aufeinander folgende Risse statt eines einzelnen Knalls
        for at, power in ((0.0, 1.0), (0.07, 0.7), (0.17, 0.85), (0.33, 0.5)):
            tear = burst(0.5, r, 3400, 500, 0.5, [(0, 0), (0.006, 1), (0.1, 0.4), (0.5, 0)])
            add(out, tear, 0.62 * crack * power, at)
    fade = curve([(0, 1), (dur * 0.72, 1), (dur, 0)], n)
    # Kraeftig begrenzt: Die Spitze bleibt unter der Vollaussteuerung, das Rollen dahinter wird viel lauter
    return finish(reverb(mul(out, fade), 0.35, 0.86, tail=0.3), 0.92, 0.01, 4.5)


def thunder0(r):
    return thunder(r, 5.2, 1.0, 130)


def thunder1(r):
    return thunder(r, 6.0, 0.45, 105)


def thunder2(r):
    return thunder(r, 7.0, 0, 85)


def gaugeHit(r):  # HP-Kugel: dumpfes Glas mit abfallendem Brummen
    out = [0.0] * int(0.55 * SR)
    add(out, knock([330, 610, 1420], 0.045, r, 0.8), 0.9)
    add(out, voice(0.4, [(0, 190), (0.4, 92)], [(380, 240, 3, 1), (900, 700, 4, 0.4)], [(0, 0), (0.02, 1), (0.4, 0)], r, 0.2, 0.3), 0.6)
    return finish(reverb(out, 0.2, tail=0.1), 0.65)


def arpeggio(r, notes, spacing, tau, partials=(1, 2.01, 3.02, 5.1)):
    out = [0.0] * int((len(notes) * spacing + tau * 4) * SR)
    for k, f in enumerate(notes):
        add(out, bell([f * p for p in partials], tau, r), 0.7 + 0.3 * k / len(notes), k * spacing)
    return out


def gaugeHeal(r):
    out = arpeggio(r, (523.3, 659.3, 784), 0.085, 0.16)
    add(out, burst(0.5, r, 900, 3800, 2, [(0, 0), (0.25, 1), (0.5, 0)]), 0.12)
    return finish(reverb(out, 0.45, tail=0.3), 0.5)


def gaugeLevel(r):
    out = arpeggio(r, (392, 523.3, 659.3, 784, 1046.5), 0.095, 0.26)
    add(out, burst(0.8, r, 500, 5200, 2.5, [(0, 0), (0.45, 1), (0.8, 0)]), 0.14)
    return finish(reverb(out, 0.5, 0.82, tail=0.5), 0.6)


def alert(r):  # zwei kurze, steigende Rufe wie ein altes Warngeraet
    out = [0.0] * int(0.42 * SR)
    for at, f in ((0, 620), (0.13, 930)):
        add(out, voice(0.13, [(0, f), (0.13, f * 1.06)], [(f * 1.5, f * 1.5, 2, 1), (2600, 2600, 4, 0.6)], [(0, 0), (0.01, 1), (0.08, 0.8), (0.13, 0)], r, 0.06, 0.1), 1, at)
    return finish(reverb(out, 0.2, tail=0.12), 0.6)


def beep(dur, tone, env, edge=2.2, mod=(0, 0), hold=2):
    """Ton eines Bedienfelds: angerundetes Rechteck, wahlweise frequenzmoduliert. hold wiederholt jeden Wert so oft
    wie ein billiger Wandler, daher der digitale Rand. Einschwingen und Abbruch sind hart, aber knackfrei."""
    n = int(dur * SR)
    track, level, phase, out, held = curve(tone, n), curve(env, n), 0.0, [0.0] * n, 0.0
    for i in range(n):
        phase += TAU * track[i] / SR
        if i % hold == 0:
            held = math.tanh(edge * math.sin(phase + mod[1] * math.sin(phase * mod[0])))
        out[i] = held * level[i]
    return svf(out, 7600, 0.7)


def key(f, dur=0.05, edge=2.2):
    """Kurzer Tastenton mit gerader Flanke."""
    return beep(dur, [(0, f), (dur, f)], [(0, 0), (0.0015, 1), (dur * 0.7, 0.8), (dur, 0)], edge)


def uiMove(r):  # ein einzelner Rasterschritt
    out = [0.0] * int(0.06 * SR)
    add(out, key(2350, 0.016, 1.4), 1)
    add(out, key(3520, 0.022, 1.2), 0.45, 0.014)
    return finish(out, 0.24, 0.002)


def uiOk(r):  # Eingabe angenommen: zwei steigende Toene, danach ein leises Datenknistern
    out = [0.0] * int(0.21 * SR)
    add(out, key(1318.5, 0.045), 0.9)
    add(out, key(1975.5, 0.075), 1, 0.052)
    for k in range(4):
        add(out, key(r.choice((2637, 3136, 3951)), 0.011, 1.2), 0.2, 0.135 + k * 0.014)
    return finish(reverb(out, 0.12, 0.6, tail=0.05), 0.28, 0.004)


def uiBack(r):  # Eingabe verworfen: fallend und dunkler
    out = [0.0] * int(0.17 * SR)
    add(out, key(1480, 0.045), 0.9)
    add(out, key(880, 0.085), 1, 0.052)
    return finish(reverb(out, 0.12, 0.6, tail=0.05), 0.22, 0.004)


def servo(dur, tone, env, r):
    """Kleiner Stellmotor: Zahnradton mit rauem Mitlauf."""
    n = int(dur * SR)
    whir = beep(dur, tone, env, 1.6, (0.5, 0.9), 3)
    grit = mul(svf(noise(n, r), curve([(t, f * 3.1) for t, f in tone], n), 3, "bp"), curve(env, n))
    return add(mul(whir, 0.6), grit, 0.35)


def menuOpen(r):  # Rueckengeraet loest sich, das Display klappt auf und faehrt hoch
    out = [0.0] * int(0.95 * SR)
    add(out, knock([410, 980, 2100], 0.012, r, 0.9), 0.8)
    add(out, servo(0.34, [(0, 210), (0.26, 520), (0.34, 430)], [(0, 0), (0.03, 1), (0.28, 0.8), (0.34, 0)], r), 0.55, 0.06)
    add(out, knock([620, 1500], 0.01, r, 0.7), 0.6, 0.4)
    add(out, beep(0.3, [(0, 420), (0.3, 1760)], [(0, 0), (0.1, 0.7), (0.3, 0)], 1.2, (2, 0.8)), 0.4, 0.42)
    for k, f in enumerate((988, 1318.5, 1975.5)):
        add(out, key(f, 0.05), 0.6, 0.56 + k * 0.06)
    return finish(reverb(out, 0.18, 0.7, tail=0.15), 0.5, limit=1.2)


def menuClose(r):  # Gegenstueck: Display geht aus, klappt ein, das Geraet rastet am Ruecken ein
    out = [0.0] * int(0.62 * SR)
    for k, f in enumerate((1568, 1046.5)):
        add(out, key(f, 0.045), 0.6, k * 0.055)
    add(out, beep(0.22, [(0, 1500), (0.22, 260)], [(0, 0), (0.03, 0.7), (0.22, 0)], 1.2, (2, 0.8)), 0.4, 0.06)
    add(out, servo(0.27, [(0, 480), (0.27, 190)], [(0, 0), (0.03, 0.9), (0.22, 0.8), (0.27, 0)], r), 0.5, 0.16)
    add(out, knock([330, 820, 1900], 0.014, r, 1.0), 1, 0.45)
    return finish(reverb(out, 0.15, 0.65, tail=0.12), 0.48, limit=1.2)


def flutter(n, rate, depth):
    """Flackern der Projektion als Lautstaerkeverlauf."""
    return [1 - depth * (0.5 + 0.5 * math.sin(TAU * rate * i / SR)) * (0.6 + 0.4 * math.sin(TAU * rate * 0.37 * i / SR)) for i in range(n)]


def holoOpen(r):  # Projektor zuendet: Summen steigt, flackert und rastet auf einem klaren Zweiklang ein
    out = [0.0] * int(1.05 * SR)
    rise = beep(0.62, [(0, 130), (0.35, 520), (0.62, 1174.7)], [(0, 0), (0.08, 0.7), (0.5, 1), (0.62, 0)], 1.1, (3.01, 1.6))
    add(out, mul(rise, flutter(len(rise), 34, 0.85)), 0.6)
    air = burst(0.6, r, 700, 5200, 3, [(0, 0), (0.4, 1), (0.6, 0)])
    add(out, mul(air, flutter(len(air), 34, 0.6)), 0.3)
    for f, gain in ((1174.7, 0.6), (1760, 0.42), (2637, 0.16)):
        add(out, beep(0.42, [(0, f), (0.42, f)], [(0, 0), (0.01, 1), (0.42, 0)], 0.8, (2, 0.25), 1), gain, 0.56)
    return finish(reverb(out, 0.38, 0.78, tail=0.3), 0.52, limit=1.2)


def holoClose(r):  # Strahl reisst ab: zwei Aussetzer, dann faellt der Ton in sich zusammen
    out = [0.0] * int(0.6 * SR)
    for at in (0, 0.07):
        add(out, beep(0.045, [(0, 1760), (0.045, 1568)], [(0, 0), (0.003, 1), (0.04, 0.7), (0.045, 0)], 1.1, (3.01, 1.2)), 0.6, at)
    drop = beep(0.38, [(0, 1320), (0.16, 330), (0.38, 70)], [(0, 0), (0.02, 1), (0.2, 0.6), (0.38, 0)], 1.1, (3.01, 1.6))
    add(out, mul(drop, flutter(len(drop), 27, 0.6)), 0.8, 0.14)
    add(out, burst(0.3, r, 4200, 500, 2.5, [(0, 0), (0.03, 1), (0.3, 0)]), 0.28, 0.14)
    return finish(reverb(out, 0.3, 0.74, tail=0.25), 0.5, limit=1.2)


def pad(r, notes, dur, bright):
    n = int(dur * SR)
    out = [0.0] * n
    env = curve([(0, 0), (dur * 0.4, 1), (dur, 0)], n)
    for k, f in enumerate(notes):
        tone = voice(dur, [(0, f), (dur, f * 0.997)], [(f * 1.5, f * 1.5, 1, 1), (bright, bright * 0.7, 2, 0.35)], [(0, 1), (dur, 1)], r, 0.08, 0.05, (4 + k * 0.7, 0.004), jitter=0.003)
        add(out, mul(tone, env), 0.5)
    return svf(out, [250 + bright * e for e in env], 0.7)


def nightfall(r):
    out = pad(r, (110, 130.8, 164.8, 220.9), 3.6, 700)
    add(out, mul(svf(noise(len(out), r), 240, 1.2, "bp"), curve([(0, 0), (1.8, 1), (3.6, 0)], len(out))), 0.6)
    return finish(reverb(out, 0.55, 0.88, tail=0.8), 0.5, 0.05)


def daybreak(r):
    out = pad(r, (174.6, 220, 261.6, 349.9), 3.2, 1500)
    add(out, arpeggio(r, (698.5, 880, 1046.5), 0.24, 0.4), 0.22, 0.9)
    scatter(out, r, 0.7, lambda: bird(r, 2500, 3), 0.06, 1.2)
    return finish(reverb(out, 0.55, 0.86, tail=0.8), 0.45, 0.05)


# ---------------------------------------------------------------- Laub im Herbstbiom


def crunch(dur, r, rate, env, low=700, high=6200, tau=(0.0012, 0.006)):
    """Dichter Knisterteppich fuer Blaetterfall und huschende Tiere. Fuer Schritte zu gleichmaessig, dort gilt tread."""
    n = int(dur * SR)
    level = curve(env, n)
    out = grains(n, r, rate, low, high, tau, level)
    # Einzelne groessere Blaetter knicken hoerbar heraus
    add(out, grains(n, r, rate * 0.05, 900, 2600, (0.004, 0.011), level), 1.5)
    return add(out, mul(svf(noise(n, r), r.uniform(2300, 3300), 0.7, "bp"), level), 0.3)


def leaf(r, bright, cracks, rub):
    """
    Ein trockenes Blatt wird bewegt: Es knickt in einer kurzen Folge von Rissen und reibt stockend an seinen Nachbarn.
    Beides regt dieselben breiten, stark gedaempften Eigenschwingungen an, deshalb klingt jedes Blatt anders.
    bright verschiebt die Eigenschwingungen, cracks ist die mittlere Zahl der Risse, rub die Staerke des Reibens.
    """
    span = r.uniform(0.015, 0.075)
    n = int((span + 0.012) * SR)
    push = [0.0] * n
    # Risse: wenige laute, viele leise (Potenzgesetz wie bei knitterndem Papier), jeder nur Bruchteile einer Millisekunde
    t = 0.0
    while t < span and cracks > 0:
        power = min(1.0, 0.07 * (1 - r.random()) ** -0.95)
        fall = math.exp(-1 / (r.uniform(0.00008, 0.0004 + 0.0007 * power) * SR))
        level = power * r.choice((-1, 1))
        for i in range(int(t * SR), min(n, int((t + 0.005) * SR))):
            push[i] += level * r.uniform(0.1, 1)
            level *= -fall if r.random() < 0.4 else fall
        t += r.expovariate(cracks / span)
    # Reiben: Die Blattflaeche haftet und rutscht im Wechsel, das ergibt lauter kurze Zischer statt eines Rauschens
    t = 0.0
    while t < span and rub > 0:
        width = r.uniform(0.0007, 0.004)
        level = rub * r.random() ** 2.5 * math.sin(math.pi * min(1, (t + 0.002) / span))
        first, count = int(t * SR), int(width * SR)
        for i in range(first, min(n, first + count)):
            push[i] += level * math.sin(math.pi * (i - first) / count) * r.uniform(-1, 1)
        t += width * r.uniform(0.4, 1.6)
    out = mul(svf(push, 3800, 0.6, "hp"), 0.12)
    f, gain = bright * 1000 * 2.5 ** r.random(), 1.0
    while f < 11000:
        add(out, svf(push, f, r.uniform(1.0, 2.4), "bp"), gain)
        f *= r.uniform(1.45, 2.1)
        gain *= r.uniform(0.55, 0.9)
    return out


def tread(dur, r, phases):
    """
    Ein Tritt ins Laub, zusammengesetzt aus einzelnen Blaettern. Jede Phase ist
    (Beginn, Ende, Blaetter, Lautstaerke, Helligkeit, Risse je Blatt, Reiben).
    Die Blaetter bewegen sich in unregelmaessigen Schueben, weil sie aneinander haengen und zusammen nachgeben.
    """
    out = [0.0] * int(dur * SR)
    for start, end, count, gain, bright, cracks, rub in phases:
        shoves = [(0.0, 1.0)]  # Der erste Schub sitzt am Anfang der Phase, damit der Tritt nicht verspaetet klingt
        for _ in range(max(1, round(count / 7))):
            shoves.append((r.random(), r.uniform(0.35, 1)))
        for _ in range(round(count * r.uniform(0.8, 1.2))):
            # Die meisten Blaetter folgen einem Schub, einige rascheln fuer sich und fuellen die Pausen
            place, force = r.choice(shoves) if r.random() < 0.72 else (r.random(), 0.45)
            at = start + (end - start) * place + r.expovariate(1 / 0.011)
            level = gain * force * r.uniform(0.25, 1) * min(1, max(0.0, (dur - at) / 0.12))
            add(out, leaf(r, bright * r.uniform(0.85, 1.2), cracks, rub), level, at)
    return svf(out, 10000, 0.6)  # duenne Blaetter strahlen die hoechsten Lagen kaum ab


def thud(r, dur, f):
    """Der weiche Waldboden unter dem Laub: tonloser, dumpfer Druck."""
    n = int(dur * SR)
    return mul(svf(svf(noise(n, r), f, 0.6), f, 0.6), curve([(0, 0), (0.008, 1), (dur, 0)], n))


def settle(x, fade, level=0.17):
    """
    Bringt alle Laubschritte auf dieselbe Lautheit, gemessen am lautesten Abschnitt von 50 ms ohne den Bodendruck.
    Nur einzelne sehr laute Risse werden abgerundet. Staerkeres Begrenzen macht aus dem Knistern wieder ein Rauschen.
    """
    x = svf(x, 28, 0.7, "hp")
    k = SR // 20
    energy = [v * v for v in svf(x, 500, 0.7, "hp")]
    loudest = max(sum(energy[i : i + k]) for i in range(0, len(x) - k, k // 4))
    x = [v * level / math.sqrt(loudest / k) for v in x]
    x = [v if abs(v) < 0.5 else math.copysign(0.5 + 0.42 * math.tanh((abs(v) - 0.5) / 0.42), v) for v in x]
    edge = int(0.001 * SR)
    for i in range(edge):
        x[i] *= i / edge
    edge = int(fade * SR)
    for i in range(edge):
        x[-1 - i] *= i / edge
    return x


def leaf_walk(r):
    """Gehen: Ferse drueckt das Laub zusammen, der Fuss rollt ab, beim Abheben rascheln die oberen Blaetter nach."""
    toe, lift = r.uniform(0.09, 0.13), r.uniform(0.2, 0.25)
    out = tread(0.54, r, [
        (0, 0.05, 20, 1.0, 0.9, 6, 0.6),
        (0, 0.1, 11, 1.0, 0.45, 5, 0.6),
        (toe - 0.05, toe + 0.09, 26, r.uniform(0.5, 0.8), 1.0, 5, 0.7),
        (lift, lift + 0.12, 22, r.uniform(0.4, 0.6), 1.45, 2, 0.9),
        (lift + 0.08, 0.46, r.uniform(6, 11), 0.2, 1.6, 1, 0.6),
    ])
    add(out, thud(r, 0.07, 170), 0.5)
    return settle(out, 0.02)


def leaf_run(r):
    """Rennen: kurzer harter Auftritt, danach reisst der Fuss Blaetter mit und wirbelt sie auf."""
    lift = r.uniform(0.085, 0.115)
    out = tread(0.46, r, [
        (0, 0.04, 30, 1.0, 0.85, 7, 0.6),
        (0, 0.07, 16, 1.0, 0.45, 6, 0.6),
        (lift - 0.03, lift + 0.1, 36, r.uniform(0.5, 0.75), 1.3, 3, 1.0),
        (lift + 0.08, 0.38, r.uniform(11, 17), 0.25, 1.6, 1, 0.7),
    ])
    add(out, thud(r, 0.08, 150), 0.9)
    return settle(out, 0.02)


def leaf_sneak(r):
    """Schleichen: Der Fuss senkt sich langsam, einzelne Blaetter geben nacheinander nach."""
    out = tread(0.62, r, [
        (0, 0.2, 14, 0.5, 1.0, 4, 0.7),
        (0.12, 0.33, 16, 0.8, 0.8, 5, 0.6),
        (0.32, 0.5, 12, 0.3, 1.45, 2, 0.8),
    ])
    return settle(out, 0.03)


def leaf_land(r):
    """Landen nach einem Sprung: Haufen gibt nach, Blaetter fliegen auf und rieseln zurueck."""
    out = tread(1.2, r, [
        (0, 0.06, 45, 1.0, 0.8, 8, 0.6),
        (0, 0.12, 22, 1.0, 0.45, 7, 0.5),
        (0.07, 0.3, 60, 0.5, 1.2, 3, 1.0),
        (0.25, 0.65, 34, 0.25, 1.5, 2, 0.8),
        (0.5, 1.1, 24, 0.14, 1.7, 1, 0.6),
    ])
    add(out, thud(r, 0.14, 130), 1.6)
    return settle(out, 0.04, 0.21)


# Mehrere Fassungen je Gangart, der Name gibt jeder einen eigenen Zufallsstart
LEAF_STEPS = {"leafstep": leaf_walk, "leaves": leaf_walk}
for _name, _make, _count in (("leafWalk", leaf_walk, 5), ("leafRun", leaf_run, 5), ("leafSneak", leaf_sneak, 4), ("leafLand", leaf_land, 2)):
    for _k in range(_count):
        LEAF_STEPS[_name + str(_k)] = _make


def leaffall(r):  # Blaetter loesen sich und rieseln durch die Zweige
    n = int(3.2 * SR)
    env = curve([(0, 0), (0.5, 0.8), (1.3, 1), (2.3, 0.4), (3.2, 0)], n)
    out = grains(n, r, 210, 2300, 7200, (0.0008, 0.003), env)
    for _ in range(11):  # einzelne Blaetter setzen auf
        at = r.uniform(0.2, 2.7)
        add(out, crunch(0.09, r, 1500, [(0, 0), (0.01, 1), (0.09, 0)], 1500, 4600), r.uniform(0.15, 0.5), at)
    return finish(out, 0.5, 0.04, 1.5)


def leafswirl(r):  # Windstoss dreht trockene Blaetter ueber den Boden
    n = int(3.0 * SR)
    env = curve([(0, 0), (0.7, 1), (1.2, 0.45), (1.8, 0.9), (3.0, 0)], n)
    turn = [e * (0.6 + 0.4 * math.sin(TAU * (2.1 + 0.9 * e) * i / SR)) for i, e in enumerate(env)]
    out = grains(n, r, 1900, 1500, 6400, (0.001, 0.005), turn)
    add(out, mul(svf(noise(n, r), [450 + 1300 * e for e in turn], 0.9, "bp"), turn), 0.6)
    return finish(out, 0.55, 0.04, 1.4)


def leafrustle(r):  # ein kleines Tier huscht durchs Laub
    out, t = [0.0] * int(1.7 * SR), 0.02
    while t < 1.35:
        for _ in range(r.randint(3, 6)):
            add(out, crunch(0.075, r, 2100, [(0, 0), (0.008, 1), (0.075, 0)], 1200, 5600), r.uniform(0.4, 1), t)
            t += r.uniform(0.045, 0.085)
        t += r.uniform(0.14, 0.34)
    return finish(reverb(out, 0.15, tail=0.15), 0.55, 0.02, 1.5)


# ---------------------------------------------------------------- Respawnkanister: Seestern mit zwei Propellern


def chirpy(r, notes, dur, gap, rough=0.05):
    """Stimme des Seesterns: runde, piepsige Silben. notes sind Paare aus Anfangs- und Endhoehe."""
    out = [0.0] * int((len(notes) * (dur + gap) + 0.05) * SR)
    for k, (f0, f1) in enumerate(notes):
        syllable = voice(dur, [(0, f0), (dur * 0.7, f1), (dur, f1 * 0.94)], [(f1 * 1.25, f1 * 1.4, 4, 1), (2300, 2700, 5, 0.35)], [(0, 0), (dur * 0.15, 1), (dur * 0.6, 0.8), (dur, 0)], r, 0.12, rough, (9, 0.012))
        add(out, syllable, 1, k * (dur + gap))
    return out


def props(r, dur, speed, env):
    """Zwei gegenlaeufige kleine Propeller: Blattschlag, Motorsurren und Luft. speed sind (Zeit, Hz)-Punkte."""
    n = int(dur * SR)
    rate, level, air = curve(speed, n), curve(env, n), svf(noise(n, r), 1500, 0.8, "bp")
    out, a, b = [0.0] * n, 0.0, 0.3
    for i in range(n):
        a = (a + rate[i] / SR) % 1
        b = (b + rate[i] * 1.07 / SR) % 1  # leicht verstimmt, daher das Schweben
        chop = math.exp(-a * 5) + 0.8 * math.exp(-b * 5)
        hum = math.sin(TAU * a * 4 + 0.6 * math.sin(TAU * a * 8)) + 0.7 * math.sin(TAU * b * 4)
        out[i] = (air[i] * chop * 1.5 + hum * 0.16 + math.sin(TAU * a) * 0.3) * level[i]
    return out


def starGet(r):
    out = arpeggio(r, (659.3, 784, 987.8, 1318.5), 0.075, 0.17)
    add(out, chirpy(r, [(520, 760), (700, 1080)], 0.12, 0.04), 0.4, 0.3)
    return finish(reverb(out, 0.4, tail=0.35), 0.6)


def starPlace(r):
    out = [0.0] * int(1.5 * SR)
    n = int(0.55 * SR)  # waechst auf volle Groesse
    track, phase, grow = curve([(0, 170), (0.55, 620)], n), 0.0, [0.0] * n
    for i in range(n):
        phase += TAU * track[i] / SR
        grow[i] = math.sin(phase + 0.7 * math.sin(phase * 2)) * math.sin(math.pi * i / n) ** 0.7
    add(out, grow, 0.55)
    add(out, knock([150, 290, 620], 0.05, r, 0.4), 0.9, 0.5)
    add(out, arpeggio(r, (523.3, 784, 1046.5), 0.06, 0.16), 0.5, 0.52)
    add(out, props(r, 0.95, [(0, 12), (0.95, 34)], [(0, 0), (0.3, 0.8), (0.95, 0)]), 0.35, 0.5)
    return finish(reverb(out, 0.35, tail=0.3), 0.65, limit=1.3)


def starHello(r):
    return finish(reverb(chirpy(r, [(480, 820), (760, 690), (640, 1040)], 0.15, 0.05), 0.3, tail=0.25), 0.55)


def starFly(r):
    out = props(r, 2.6, [(0, 20), (0.8, 44), (1.9, 38), (2.6, 24)], [(0, 0), (0.7, 1), (1.8, 0.9), (2.6, 0)])
    return finish(reverb(out, 0.2, tail=0.2), 0.6, 0.04, 1.3)


def starLift(r):
    dur = 2.6
    n = int(dur * SR)
    env = curve([(0, 0), (0.5, 0.8), (1.9, 1), (dur, 0)], n)
    out = [0.0] * n
    for base, gain in ((98, 1), (147, 0.7), (294, 0.4), (441, 0.22)):
        track, phase = curve([(0, base), (dur, base * 1.68)], n), r.random() * TAU
        for i in range(n):
            phase += TAU * track[i] * (1 + 0.012 * math.sin(TAU * 5.5 * i / SR)) / SR
            out[i] += math.sin(phase + 0.8 * math.sin(phase * 0.5)) * gain * env[i] * (0.75 + 0.25 * math.sin(TAU * (3 + 5 * i / n) * i / SR))
    add(out, mul(svf(noise(n, r), curve([(0, 500), (dur, 3200)], n), 5, "bp"), env), 0.5)
    return finish(reverb(out, 0.5, 0.84, tail=0.5), 0.6, 0.04, 1.2)


def starHug(r):
    out = [0.0] * int(1.7 * SR)
    add(out, burst(0.3, r, 500, 900, 0.8, [(0, 0), (0.12, 1), (0.3, 0)]), 0.35)  # weiches Druecken
    add(out, knock([120, 230], 0.05, r, 0.05), 0.5, 0.1)
    add(out, voice(0.85, [(0, 470), (0.3, 620), (0.85, 430)], [(700, 560, 4, 1), (1900, 1700, 5, 0.25)], [(0, 0), (0.15, 0.9), (0.5, 0.8), (0.85, 0)], r, 0.16, 0.04, (6, 0.015)), 0.8, 0.12)
    add(out, arpeggio(r, (523.3, 659.3, 784), 0.11, 0.24), 0.35, 0.45)
    return finish(reverb(out, 0.4, 0.8, tail=0.35), 0.55)


def starBye(r):
    out = [0.0] * int(3.2 * SR)
    add(out, chirpy(r, [(900, 760), (760, 520)], 0.24, 0.07), 0.8)
    away = props(r, 2.5, [(0, 26), (0.7, 46), (2.5, 62)], [(0, 0), (0.4, 1), (1.1, 0.7), (2.5, 0)])
    add(out, svf(away, curve([(0, 7000), (0.8, 5000), (2.5, 600)], len(away)), 0.7), 0.9, 0.6)
    add(out, arpeggio(r, (1046.5, 784, 659.3, 523.3), 0.16, 0.26), 0.3, 0.7)
    return finish(reverb(out, 0.45, 0.84, tail=0.5), 0.6, 0.04, 1.2)


# ---------------------------------------------------------------- Braunbaer, Duesenwespe, Flammenfaeuste


def chrome(r, at, out, gain):
    """Helles Klirren der verchromten Schuhe und Schlagringe."""
    return add(out, bell([1730 * r.uniform(0.96, 1.04), 2890, 4410], 0.07, r, 0.001, 0.004), gain, at)


def brownBear(r):  # brummelt durch die Nase, tiefer und kuerzer als der Eisbaer, mit klirrenden Schuhen
    out = [0.0] * int(1.75 * SR)
    add(out, voice(0.75, [(0, 74), (0.3, 96), (0.75, 64)], [(280, 230, 3, 1), (620, 540, 4, 0.5), (1500, 1300, 4, 0.15)], [(0, 0), (0.15, 1), (0.5, 0.7), (0.75, 0)], r, 0.3, 0.6, drive=1.3), 0.9)
    add(out, voice(0.8, [(0, 60), (0.3, 72), (0.8, 46)], [(250, 200, 3, 1), (560, 470, 4, 0.5)], [(0, 0), (0.25, 1), (0.8, 0)], r, 0.35, 0.7, drive=1.3), 1, 0.8)
    add(out, burst(0.22, r, 900, 420, 1.2, [(0, 0), (0.04, 1), (0.22, 0)]), 0.3, 0.72)
    out = svf(out, 1900, 0.7)
    chrome(r, 0.36, out, 0.09)
    chrome(r, 1.2, out, 0.07)
    return finish(reverb(out, 0.28, tail=0.35), 0.7, limit=1.4)


def brownBearAtk(r):  # kurzes Aufbruellen, dann stampfen die Chromschuhe
    out = [0.0] * int(1.5 * SR)
    add(out, voice(1.05, [(0, 96), (0.22, 168), (0.6, 140), (1.05, 70)], [(430, 340, 2.5, 1), (930, 760, 3, 0.9), (2100, 1800, 4, 0.35)], [(0, 0), (0.07, 0.9), (0.6, 1), (1.05, 0)], r, 0.28, 0.8, (24, 0.05), 2))
    out = svf(out, 2500, 0.7)
    for at in (0.78, 0.98):
        add(out, knock([68, 140, 310], 0.05, r, 0.4), 1, at)
        chrome(r, at, out, 0.28)
    return finish(reverb(out, 0.22, tail=0.3), 0.85, limit=3)


def wingbeat(r, dur, pitch, env, rough):
    """Wespensurren: harter, ungleichmaessiger Fluegelschlag."""
    return voice(dur, pitch, [(620, 700, 2, 1), (1500, 1700, 3, 0.8), (3400, 3700, 4, 0.35)], env, r, 0.25, rough, (31, 0.03), 1.6)


def jetwhine(r, dur, tone, env):
    """Kleine Duese: Turbinenton und zischender Strahl."""
    n = int(dur * SR)
    track, level, phase, out = curve(tone, n), curve(env, n), 0.0, [0.0] * n
    hiss = svf(noise(n, r), [f * 1.3 for f in track], 1.1, "bp")
    for i in range(n):
        phase += TAU * track[i] / SR
        out[i] = (hiss[i] * 0.9 + 0.22 * math.sin(phase + 0.5 * math.sin(phase * 0.5))) * level[i]
    return out


def wasp(r):
    env = [(0, 0), (0.2, 0.9), (0.9, 1), (1.4, 0)]
    out = wingbeat(r, 1.4, [(0, 150), (0.4, 205), (0.8, 180), (1.4, 160)], env, 0.35)
    add(out, jetwhine(r, 1.4, [(0, 1500), (0.5, 2300), (1.4, 1700)], env), 0.55)
    return finish(reverb(out, 0.12, tail=0.1), 0.6, 0.03, 1.3)


def waspAtk(r):  # Duese faehrt hoch, das Surren wird schrill: Warnung vor dem Schuss
    out = wingbeat(r, 1.0, [(0, 190), (0.6, 330), (1.0, 380)], [(0, 0), (0.05, 0.8), (0.75, 1), (1.0, 0)], 0.5)
    add(out, jetwhine(r, 1.0, [(0, 1300), (0.8, 4300), (1.0, 4500)], [(0, 0), (0.2, 0.6), (0.8, 1), (1.0, 0)]), 0.8)
    return finish(reverb(out, 0.1, tail=0.1), 0.78, limit=1.6)


def waspRocket(r):
    out = [0.0] * int(0.95 * SR)
    add(out, knock([210, 460, 1100], 0.018, r, 1.1), 0.8)
    add(out, jetwhine(r, 0.9, [(0, 3600), (0.12, 2900), (0.9, 1100)], [(0, 0), (0.025, 1), (0.3, 0.55), (0.9, 0)]), 1)
    add(out, crackle(int(0.7 * SR), r, curve([(0, 1), (0.7, 0)], int(0.7 * SR))), 0.3, 0.03)
    return finish(reverb(out, 0.15, tail=0.15), 0.75, limit=1.7)


def rocketHit(r):  # kleiner Einschlag: trockener Knall, kurzer Nachhall aus Funken
    out = [0.0] * int(0.75 * SR)
    add(out, knock([92, 190, 430], 0.05, r, 0.9), 1.1)
    add(out, burst(0.4, r, 2400, 320, 0.6, [(0, 0), (0.006, 1), (0.1, 0.4), (0.4, 0)]), 0.9)
    add(out, crackle(int(0.6 * SR), r, curve([(0, 0.9), (0.6, 0)], int(0.6 * SR))), 0.45, 0.06)
    return finish(reverb(out, 0.2, tail=0.2), 0.8, limit=2)


def flameFist(r):  # Schwung mit brennender Faust, dann Metall auf Koerper und auflodernde Flamme
    out = [0.0] * int(1.35 * SR)
    add(out, burst(0.34, r, 350, 1700, 0.8, [(0, 0), (0.24, 1), (0.34, 0)]), 0.7)
    add(out, knock([78, 165, 380], 0.05, r, 0.7), 1.2, 0.27)
    chrome(r, 0.27, out, 0.4)
    n = int(1.0 * SR)
    env = curve([(0, 0), (0.08, 1), (0.4, 0.55), (1.0, 0)], n)
    fire = mul(svf(noise(n, r), [300 + 1000 * e for e in env], 0.6, "bp"), env)
    add(out, add(fire, crackle(n, r, env), 0.55), 0.9, 0.28)
    return finish(reverb(out, 0.18, tail=0.2), 0.85, 0.02, 1.7)


# ---------------------------------------------------------------- Speicherterminal am Wrack


def zap(r, dur, snaps, hum):
    """Leiser Kurzschluss: einzelne harte Knackser, dazwischen feines Britzeln und ein Rest Netzbrummen."""
    n = int(dur * SR)
    env = [0.0] * n
    for at, level in snaps:
        start = int(at * SR)
        for i in range(start, n):
            env[i] = max(env[i], level * math.exp(-(i - start) / SR / 0.045))
    out = grains(n, r, 420, 2200, 8200, (0.0004, 0.002), env)
    buzz, phase = [0.0] * n, 0.0
    for i in range(n):  # Lichtbogen: 100 Hz mit scharfen Kanten
        phase += TAU * 100 / SR
        buzz[i] = math.tanh(5 * math.sin(phase)) * env[i] * (0.6 + 0.4 * r.random())
    add(out, svf(buzz, 2600, 0.8, "bp"), hum)
    for at, level in snaps:
        add(out, knock([3100, 4700, 6900], 0.0035, r, 1.0), 0.55 * level, at)
    return finish(reverb(out, 0.14, 0.6, tail=0.08), 0.5, 0.02, 1.2)


def termSpark0(r):
    return zap(r, 0.42, [(0.01, 1), (0.07, 0.5), (0.19, 0.7)], 0.5)


def termSpark1(r):
    return zap(r, 0.30, [(0.01, 0.7), (0.05, 1)], 0.35)


def termSpark2(r):
    return zap(r, 0.62, [(0.01, 0.6), (0.12, 0.4), (0.22, 1), (0.31, 0.5), (0.40, 0.3)], 0.65)


def termSave(r):
    """Taste rastet ein, Datenrattern, dann zwei steigende Toene: gespeichert."""
    out = [0.0] * int(0.95 * SR)
    add(out, knock([210, 540, 1250], 0.018, r, 0.7), 0.8)
    for k in range(7):  # kurze Digitalpiepser waehrend die Ziffern springen
        n = int(0.022 * SR)
        f = r.choice((1175, 1397, 1568, 1760, 2093))
        blip = [math.tanh(2 * math.sin(TAU * f * i / SR)) * math.sin(math.pi * i / n) for i in range(n)]
        add(out, blip, 0.16, 0.07 + k * 0.038)
    add(out, bell([784, 1571, 2360], 0.10, r), 0.5, 0.36)
    add(out, bell([1174.7, 2352, 3530], 0.20, r), 0.62, 0.47)
    return finish(reverb(out, 0.3, tail=0.25), 0.6, 0.03)
# ---------------------------------------------------------------- Greifhaken, Schneeball, Sprungstiefel


def gas(r, dur, f_from, f_to, env, spring=0.3):
    """Gasfeder: zischendes Gas mit Nachzittern der Druckfeder."""
    out = burst(dur, r, f_from, f_to, 1.1, env)
    n = len(out)
    level, phase = curve(env, n), 0.0
    for i in range(n):
        t = i / SR
        phase += TAU * (f_from * 0.16 + (f_to - f_from) * 0.16 * t / dur) * (1 + 0.05 * math.sin(TAU * 27 * t)) / SR
        out[i] += math.sin(phase + 0.9 * math.sin(phase * 2.02)) * level[i] * spring
    return out


def hookSnap(r):  # Magnet: kurzes Heranziehen, dann rastet Metall auf Metall ein
    out = [0.0] * int(0.7 * SR)
    n = int(0.09 * SR)
    track, phase = curve([(0, 180), (0.09, 1150)], n), 0.0
    for i in range(n):
        phase += TAU * track[i] / SR
        out[i] += math.sin(phase + 1.2 * math.sin(phase * 0.5)) * (i / n) ** 2 * 0.5
    add(out, knock([410, 905, 1730], 0.035, r, 0.7), 1.1, 0.088)
    add(out, bell([1240, 2310, 3720], 0.09, r, 0.001, 0.005), 0.5, 0.09)
    add(out, knock([96, 180], 0.05, r, 0.1), 0.7, 0.09)
    return finish(reverb(out, 0.25, tail=0.2), 0.75, limit=1.5)


def snowThrow(r):  # Wurf: Luftzug, dazu knirschender Schnee und ein heller Eishauch
    out = [0.0] * int(0.55 * SR)
    add(out, burst(0.3, r, 700, 2600, 0.9, [(0, 0), (0.03, 1), (0.12, 0.55), (0.3, 0)]), 1)
    n = int(0.16 * SR)
    add(out, grains(n, r, 900, 1500, 5200, (0.001, 0.003), curve([(0, 1), (0.16, 0)], n)), 0.5)
    add(out, knock([190, 340], 0.022, r, 0.2), 0.5)
    add(out, bell([2093, 3136, 4186], 0.07, r, 0.004, 0.004), 0.12, 0.03)
    return finish(reverb(out, 0.22, tail=0.15), 0.65, limit=1.3)


def snowBurst(r):  # Treffer: dumpfer Aufprall, der Ball zerfaellt, Kruemel und Eis rieseln nach
    out = [0.0] * int(0.95 * SR)
    add(out, knock([105, 215], 0.03, r, 0.3), 1)
    add(out, burst(0.26, r, 3000, 700, 0.6, [(0, 0), (0.004, 1), (0.07, 0.5), (0.26, 0)]), 0.95)
    n = int(0.75 * SR)
    add(out, grains(n, r, 1100, 1300, 6200, (0.001, 0.004), curve([(0, 1), (0.12, 0.6), (0.75, 0)], n)), 0.75, 0.015)
    for k in range(5):
        add(out, bell([r.uniform(2300, 4200), r.uniform(4500, 6000)], 0.04, r, 0.001), 0.13, 0.05 + 0.07 * k + r.uniform(0, 0.04))
    return finish(reverb(out, 0.2, tail=0.2), 0.75, limit=1.5)


def bootPress(r):  # Federn werden gestaucht
    out = gas(r, 0.14, 2600, 900, [(0, 0), (0.02, 1), (0.14, 0)], 0.5)
    add(out, knock([240, 520], 0.02, r, 0.4), 0.7)
    return finish(out + [0.0] * int(0.04 * SR), 0.5)


def bootSpring(r):  # Abstoss: Federschlag, Gasstoss und ein aufsteigender, lila schimmernder Ton
    out = [0.0] * int(1.1 * SR)
    add(out, knock([84, 172, 390], 0.05, r, 0.5), 1)
    add(out, gas(r, 0.42, 900, 4200, [(0, 0), (0.012, 1), (0.14, 0.5), (0.42, 0)], 0.55), 0.9)
    n = int(0.6 * SR)
    track, phase = curve([(0, 150), (0.22, 520), (0.6, 640)], n), 0.0
    env = curve([(0, 0), (0.02, 1), (0.6, 0)], n)
    for i in range(n):
        phase += TAU * track[i] * (1 + 0.06 * math.sin(TAU * 31 * i / SR) * (1 - i / n)) / SR
        out[i] += math.sin(phase + 1.1 * math.sin(phase)) * env[i] * 0.55
    add(out, bell([1318, 1976, 2637], 0.14, r, 0.01, 0.006), 0.2, 0.06)
    return finish(reverb(out, 0.28, tail=0.25), 0.78, limit=1.5)


def bootAir(r):  # Abstoss in der Luft: nur Gas und Ton, kein Schlag
    out = [0.0] * int(0.9 * SR)
    add(out, gas(r, 0.4, 1500, 5200, [(0, 0), (0.02, 1), (0.16, 0.45), (0.4, 0)], 0.45), 0.9)
    add(out, chirpy(r, [(420, 1050)], 0.24, 0.05), 0.5)
    add(out, bell([1760, 2637, 3520], 0.15, r, 0.01, 0.006), 0.25, 0.05)
    return finish(reverb(out, 0.3, tail=0.25), 0.7, limit=1.3)


def bootLand(r):  # weich abgefangenes Aufkommen: gedaempfter Schlag, Gas entweicht nach unten
    out = [0.0] * int(0.75 * SR)
    add(out, knock([72, 140], 0.06, r, 0.15), 1)
    add(out, gas(r, 0.4, 2600, 500, [(0, 0), (0.02, 1), (0.12, 0.45), (0.4, 0)], 0.4), 0.7)
    return finish(reverb(out, 0.18, tail=0.15), 0.72, limit=1.3)


def bootCharge(r):  # der Gorilla laedt seine Federn auf: ansteigendes, pulsierendes Surren
    dur = 0.8
    n = int(dur * SR)
    track, phase, env = curve([(0, 90), (dur, 330)], n), 0.0, curve([(0, 0), (0.1, 0.6), (0.7, 1), (dur, 0)], n)
    out = [0.0] * n
    for i in range(n):
        phase += TAU * track[i] / SR
        beat = 0.65 + 0.35 * math.sin(TAU * (9 + 14 * i / n) * i / SR)
        out[i] = math.sin(phase + 1.5 * math.sin(phase * 1.5)) * env[i] * beat
    add(out, mul(svf(noise(n, r), curve([(0, 800), (dur, 4200)], n), 2.5, "bp"), env), 0.45)
    return finish(reverb(out, 0.25, tail=0.15), 0.7, 0.02, 1.3)


# ---------------------------------------------------------------- Rueckkehr in den Dschungel


def boulderRub(r):  # die Affen stemmen sich gegen den Felsen: Stein mahlt auf Stein, er ruehrt sich kaum
    dur = 1.5
    n = int(dur * SR)
    env = mul(curve([(0, 0), (0.25, 1), (0.9, 0.8), (1.2, 0.35), (dur, 0)], n), wander(n, r, 0.05, 0.25, 1, 1.4))
    out = grains(n, r, 260, 160, 900, (0.002, 0.009), env)
    add(out, mul(svf(noise(n, r), 210, 1.4, "bp"), env), 1.1)
    for at in (0.5, 0.86, 1.12):
        add(out, knock([88, 176, 410], 0.03, r, 0.5), 0.35, at + r.uniform(-0.05, 0.05))
    return finish(reverb(out, 0.18, tail=0.2), 0.7, 0.02, 1.4)


def rodCreak(r):  # die Rute biegt sich bis kurz vor den Bruch, die Schnur singt immer hoeher
    dur = 1.9
    n = int(dur * SR)
    out = [0.0] * n
    rate, phase = curve([(0, 16), (1.3, 52), (dur, 74)], n), 0.0
    env = curve([(0, 0), (0.2, 0.6), (1.6, 1), (dur, 0)], n)
    for i in range(n):  # Haften und Rutschen des Bambus
        phase += rate[i] * (1 + 0.25 * math.sin(TAU * 1.7 * i / SR)) / SR
        out[i] = (1 - 2 * (phase % 1)) * env[i] * 0.8
    out = svf(out, curve([(0, 420), (dur, 980)], n), 3.5, "bp")
    tone, phase = curve([(0, 330), (1.5, 1180), (dur, 1420)], n), 0.0
    for i in range(n):  # gespannte Schnur
        phase += TAU * tone[i] * (1 + 0.006 * math.sin(TAU * 13 * i / SR)) / SR
        out[i] += (math.sin(phase) + 0.35 * math.sin(2 * phase)) * env[i] ** 2 * 0.2
    return finish(reverb(out, 0.2, tail=0.15), 0.62, 0.02, 1.2)


def rodFling(r):  # die Rute schnellt zurueck: Peitschenhieb, der Felsen faucht davon und wird leiser
    out = [0.0] * int(2.7 * SR)
    add(out, burst(0.28, r, 500, 3600, 0.8, [(0, 0), (0.16, 1), (0.28, 0)]), 0.9)
    add(out, knock([120, 260, 720, 1500], 0.03, r, 1.1), 1, 0.17)
    add(out, knock([46, 82, 150], 0.12, r, 0.2), 1.2, 0.2)
    n = int(2.3 * SR)
    env = curve([(0, 0), (0.08, 1), (0.6, 0.55), (2.3, 0)], n)
    add(out, mul(svf(noise(n, r), curve([(0, 420), (0.35, 1900), (2.3, 260)], n), 1.3, "bp"), env), 1.1, 0.22)
    track, phase = curve([(0, 190), (0.4, 1250), (2.3, 2300)], n), 0.0
    whistle = [0.0] * n
    for i in range(n):
        phase += TAU * track[i] * (1 + 0.01 * math.sin(TAU * 7 * i / SR)) / SR
        whistle[i] = math.sin(phase) * env[i]
    add(out, whistle, 0.24, 0.22)
    return finish(reverb(out, 0.3, 0.84, tail=0.3), 0.82, 0.03, 1.7)


def skyPing(r):  # der Felsen verschwindet als Funkeln am Himmel
    out = [0.0] * int(1.6 * SR)
    add(out, bell([2637, 3951, 5274], 0.34, r, 0.002, 0.005), 0.8)
    add(out, bell([3520, 5280], 0.25, r, 0.002, 0.005), 0.4, 0.09)
    add(out, arpeggio(r, (1568, 2093, 2637), 0.07, 0.2), 0.18, 0.12)
    return finish(reverb(out, 0.5, 0.86, tail=0.4), 0.42, 0.04)


def gorillaPlea(r):  # klaeglich, tief, mit Anstrengung: Er stemmt sich hoch und sackt zusammen
    out = [0.0] * int(1.9 * SR)
    add(out, voice(1.0, [(0, 92), (0.35, 150), (0.7, 138), (1.0, 104)], [(430, 360, 3, 1), (900, 720, 4, 0.55), (2100, 1800, 5, 0.12)], [(0, 0), (0.18, 0.9), (0.7, 1), (1.0, 0)], r, 0.24, 0.35, (9, 0.03), 1.3))
    add(out, voice(0.75, [(0, 122), (0.75, 70)], [(520, 330, 3, 1), (980, 700, 4, 0.4)], [(0, 0), (0.1, 0.8), (0.75, 0)], r, 0.45, 0.2, (5, 0.02)), 0.7, 1.05)
    return finish(reverb(out, 0.28, tail=0.35), 0.7, limit=1.4)


def gorillaHappy(r):  # weiches, federndes Brummen, dann drei lockere Schlaege auf die Brust
    out = [0.0] * int(1.6 * SR)
    for at, f in ((0, 118), (0.24, 140), (0.48, 168)):
        add(out, voice(0.24, [(0, f), (0.1, f * 1.22), (0.24, f * 0.95)], [(480, 420, 3, 1), (980, 860, 4, 0.5), (2300, 2100, 5, 0.12)], [(0, 0), (0.05, 1), (0.24, 0)], r, 0.16, 0.12, drive=1.2), 0.9, at)
    for k in range(4):
        add(out, knock([104 + 9 * (k % 2), 205, 340], 0.05, r, 0.12), 0.75, 0.82 + k * 0.13)
    return finish(reverb(out, 0.25, tail=0.3), 0.7, limit=1.4)


def monkeyHappy(r):  # Kichern in hellen, steigenden Rufen
    out = [0.0] * int(1.25 * SR)
    for k in range(6):
        f = 520 + 85 * k + r.uniform(-20, 20)
        add(out, voice(0.11, [(0, f), (0.05, f * 1.5), (0.11, f * 1.15)], [(1050, 1300, 3, 1), (2500, 2900, 4, 0.5)], [(0, 0), (0.02, 1), (0.11, 0)], r, 0.1, 0.05), 0.75, 0.02 + k * 0.13)
    add(out, voice(0.34, [(0, 760), (0.15, 1320), (0.34, 980)], [(1200, 1500, 3, 1), (2700, 2900, 4, 0.4)], [(0, 0), (0.05, 1), (0.34, 0)], r, 0.1, 0.04, (11, 0.04)), 0.9, 0.82)
    return finish(reverb(out, 0.25, tail=0.2), 0.6, limit=1.2)


def lizardHappy(r):  # Gurren und Zwitschern, die Halskrause schnurrt dazu
    out = [0.0] * int(1.2 * SR)
    add(out, chirpy(r, [(620, 980), (820, 1240), (1040, 1500)], 0.12, 0.06), 0.8)
    n = int(0.6 * SR)
    env = curve([(0, 0), (0.12, 1), (0.6, 0)], n)
    purr = [math.sin(TAU * 190 * i / SR) * max(0.0, math.sin(TAU * 24 * i / SR)) * env[i] for i in range(n)]
    add(out, purr, 0.55, 0.45)
    return finish(reverb(out, 0.25, tail=0.2), 0.55)


def parrotHappy(r):  # munteres Pfeifen mit Triller
    out = [0.0] * int(1.2 * SR)
    add(out, chirpy(r, [(1350, 1900), (1700, 2400), (1500, 2700)], 0.13, 0.04, 0.1), 0.8)
    add(out, bird(r, 2500, 6, 0.3, 0.05), 0.5, 0.55)
    return finish(reverb(out, 0.3, tail=0.25), 0.5)


def jungleSnore(r):  # tiefer Schlaf: einatmen mit leisem Rasseln, lang ausatmen
    out = [0.0] * int(2.7 * SR)
    add(out, voice(1.0, [(0, 66), (0.7, 88), (1.0, 80)], [(330, 420, 3, 1), (900, 1000, 4, 0.3)], [(0, 0), (0.5, 0.8), (0.9, 1), (1.0, 0)], r, 0.6, 0.65), 0.7)
    add(out, burst(1.3, r, 620, 300, 0.9, [(0, 0), (0.25, 1), (1.3, 0)]), 0.6, 1.15)
    return finish(reverb(svf(out, 1300, 0.7), 0.2, tail=0.2), 0.5, 0.03, 1.2)


def drill(r, up, soil):
    """
    Bohrmaschine im Boden eines Bioms. Getriebe und Motor sind auf allen Boeden gleich, soil beschreibt das Material:
    low bis high Hz und rate der Koerner, grit und hiss die Menge, hard die Haerte (Schlagwerk und Last), lid die
    Helligkeit an der Oberflaeche. up = False: Motor laeuft hoch, der Bohrer greift, quaelt sich und verschwindet dumpf
    in der Tiefe. up = True: kommt aus der Tiefe naeher, bricht durch, dreht frei und laeuft aus.
    """
    low, high, rate, grit, hiss, hard, lid, extra = soil
    dur = 2.3 if up else 2.5
    n = int(dur * SR)
    if up:  # Drehzahl, Last und Lautstaerke ueber die Zeit
        speed = curve([(0, 62), (0.9, 74), (1.35, 60), (1.5, 128), (1.8, 118), (dur, 24)], n)
        load = curve([(0, 0.8), (1.3, 1), (1.48, 0.12), (dur, 0)], n)
        level = curve([(0, 0), (0.25, 0.45), (1.3, 0.9), (1.5, 1), (1.85, 0.7), (dur, 0)], n)
        close = curve([(0, 420), (0.8, 900), (1.35, 2300), (1.5, 9800), (dur, 8000)], n)
    else:
        speed = curve([(0, 14), (0.32, 124), (0.45, 118), (0.62, 66), (1.7, 76), (dur, 50)], n)
        load = curve([(0, 0), (0.42, 0.05), (0.62, 1), (1.9, 0.9), (dur, 0.5)], n)
        level = curve([(0, 0), (0.08, 0.7), (0.6, 1), (1.7, 0.85), (2.2, 0.4), (dur, 0)], n)
        close = curve([(0, 9800), (0.6, lid), (1.5, lid * 0.4), (dur, 340)], n)
    wobble = wander(n, r, 0.05, 0.93, 1.05)
    out, chatter = [0.0] * n, [0.0] * n
    motor = gear = hammer = 0.0
    for i in range(n):
        turn = speed[i] * (1 + (wobble[i] - 1) * load[i]) / SR
        motor = (motor + turn) % 1  # Kollektormotor: raue Saege
        gear = (gear + turn * 13) % 1  # Zahnraeder: das typische Jaulen
        hammer = (hammer + turn * 0.42) % 1  # der Bohrkopf rattert im Boden
        blow = math.exp(-hammer * 7)
        chatter[i] = blow * load[i]
        whine = math.sin(TAU * gear) + 0.45 * math.sin(2 * TAU * gear + 0.6) + 0.25 * (1 - 2 * gear)
        out[i] = (
            (1 - 2 * motor) * (0.30 + 0.22 * load[i])
            + 0.16 * math.sin(4 * TAU * motor)
            + whine * (0.30 - 0.13 * load[i])
            + 1.1 * hard * blow * load[i] * math.sin(TAU * hammer * 5)
        ) * level[i]
    # Der Boden bricht im Takt des Bohrkopfs
    dig = [level[i] * (0.18 * load[i] + 1.3 * chatter[i]) for i in range(n)]
    add(out, grains(n, r, rate, low, high, (0.0012, 0.006), dig), grit)
    add(out, mul(svf(noise(n, r), (low * high) ** 0.5, 0.8, "bp"), dig), hiss)
    add(out, mul(svf(noise(n, r), 190, 1.1, "lp"), dig), 1.6 * hard)
    out = svf(out, close, 0.8)
    if up:  # Durchbruch: Schlag, dann regnet das Material herab
        add(out, knock([78, 160, 350], 0.05, r, 0.7), 0.9, 1.38)
        fall = curve([(0, 0), (1.4, 0), (1.46, 1), (dur, 0)], n)
        add(out, grains(n, r, rate * 0.5, low, high, (0.002, 0.008), fall), grit * 0.8)
    if extra:
        extra(out, r, up)
    return finish(reverb(out, 0.12, tail=0.15), 0.78, 0.02, 1.7)


def roots(out, r, up):  # Wurzeln reissen
    for at in (0.75, 1.02, 1.5, 1.78) if not up else (0.3, 0.75, 1.1, 1.4):
        add(out, knock([300 * r.uniform(0.8, 1.3), 760, 1500], 0.014, r, 0.9), 0.5, at)


def mud(out, r, up):  # Blasen steigen auf, Schlamm schmatzt
    for _ in range(26):
        f = r.uniform(180, 520)
        add(out, chirpy(r, [(f, f * r.uniform(1.6, 2.4))], r.uniform(0.05, 0.1), 0.01), 0.4, r.uniform(0.5, 2.0))


#         low, high, rate, grit, hiss, hard, lid, Zusatz
EARTH = (260, 2100, 460, 1.0, 0.7, 0.75, 4200, roots)
LEAVES = (1700, 7600, 1200, 1.0, 0.5, 0.45, 7600, None)
SAND = (2400, 9000, 2600, 0.6, 1.1, 0.25, 7000, None)
SNOW = (600, 3200, 620, 1.2, 0.5, 0.55, 3200, None)
MUD = (260, 1500, 260, 0.8, 0.6, 0.4, 2600, mud)


def burrowEarth(r):
    return drill(r, False, EARTH)


def burrowLeaves(r):
    return drill(r, False, LEAVES)


def burrowSand(r):
    return drill(r, False, SAND)


def burrowSnow(r):
    return drill(r, False, SNOW)


def burrowWater(r):
    return drill(r, False, MUD)


def riseEarth(r):
    return drill(r, True, EARTH)


def riseLeaves(r):
    return drill(r, True, LEAVES)


def riseSand(r):
    return drill(r, True, SAND)


def riseSnow(r):
    return drill(r, True, SNOW)


def riseWater(r):
    return drill(r, True, MUD)


def apeStrike(r):  # der Gorilla verteidigt seinen Freund: kurzer Kampflaut und ein satter Hieb
    out = [0.0] * int(0.95 * SR)
    add(out, voice(0.4, [(0, 130), (0.12, 210), (0.4, 120)], [(560, 430, 2.5, 1), (1150, 900, 3, 0.7)], [(0, 0), (0.05, 1), (0.4, 0)], r, 0.25, 0.5, drive=1.7), 0.8)
    add(out, knock([62, 128, 270, 520], 0.07, r, 0.6), 1.3, 0.22)
    add(out, burst(0.22, r, 1500, 300, 0.7, [(0, 0), (0.01, 1), (0.22, 0)]), 0.6, 0.22)
    return finish(reverb(out, 0.2, tail=0.2), 0.8, limit=1.8)


# ---------------------------------------------------------------- Stimme der Spielfigur
# Geschlechtsneutral: Grundton um 175 Hz, Formanten zwischen den ueblichen Lagen, viel Luft und wenig Stimme. Die
# Figur hoert man vor allem atmen, die Stimme schwingt nur kurz und leise mit.

THROAT = ((640, 1.0), (1320, 0.42), (2600, 0.16), (3800, 0.05))


def air(dur, env, r, start=1.0, end=1.0, inward=False):
    """Atemzug ohne Stimme: Rauschen durch den Rachen. inward klingt heller und enger wie beim Einatmen."""
    n = int(dur * SR)
    source, level, out = noise(n, r), curve(env, n), [0.0] * n
    for f, gain in THROAT:
        f *= 1.18 if inward else 1
        add(out, svf(source, curve([(0, f * start), (dur, f * end)], n), 2.6 if inward else 1.7, "bp"), gain)
    return mul(out, level)


def hum(dur, pitch, env, r, breath=0.55, rough=0.15, open_=1.0):
    """Leiser Stimmanteil in neutraler Lage."""
    formants = [(690 * open_, 640 * open_, 3.2, 1), (1400, 1330, 4, 0.55), (2720, 2640, 5, 0.2)]
    return voice(dur, pitch, formants, env, r, breath, rough, (5.3, 0.008), 1.0)


def breath(r):  # erleichtertes Ausatmen
    out = air(0.6, [(0, 0), (0.07, 1), (0.22, 0.6), (0.6, 0)], r, 1.12, 0.84)
    return finish(out, 0.4, 0.03)


def heal(r):  # tief einatmen, kurz halten, entspannt ausatmen
    out = [0.0] * int(1.25 * SR)
    add(out, air(0.46, [(0, 0), (0.3, 1), (0.4, 0.7), (0.46, 0)], r, 0.86, 1.2, True), 0.85)
    add(out, air(0.68, [(0, 0), (0.09, 1), (0.3, 0.55), (0.68, 0)], r, 1.08, 0.8), 1, 0.54)
    add(out, hum(0.5, [(0, 188), (0.12, 182), (0.5, 160)], [(0, 0), (0.08, 0.5), (0.25, 0.3), (0.5, 0)], r, 0.8, 0.05), 0.24, 0.56)
    return finish(reverb(out, 0.12, tail=0.06), 0.78, 0.02, 1.8)


def grunt(r, dur, start, end, hiss=0.5):
    """Kurzer Schmerzlaut: gepresste Luft, die Stimme bricht nach dem Ansatz weg."""
    out = [0.0] * int((dur + 0.12) * SR)
    add(out, hum(dur, [(0, start), (dur * 0.2, start * 1.08), (dur, end)], [(0, 0), (0.018, 1), (dur * 0.35, 0.55), (dur, 0)], r, 0.5, 0.4), 0.75)
    add(out, air(dur + 0.1, [(0, 0), (0.02, 1), (dur * 0.4, 0.5), (dur + 0.1, 0)], r, 1.1, 0.78), hiss)
    return out


def respirator(r):
    """Atemzug an der Maske: Das Ventil klickt, CO2 stroemt ein, dann ein ruhiges Ausatmen durch die Maske."""
    out = [0.0] * int(1.5 * SR)
    add(out, knock([1900, 3100], 0.003, r, 0.6), 0.10, 0.01)
    flow = air(0.62, [(0, 0), (0.1, 0.75), (0.42, 1), (0.62, 0)], r, 0.8, 1.3, True)
    add(out, flow, 0.9, 0.03)
    # Zischen der Leitung, leise unter dem Atem
    add(out, burst(0.55, r, 3400, 4300, 1.2, [(0, 0), (0.08, 1), (0.4, 0.7), (0.55, 0)]), 0.16, 0.04)
    add(out, knock([1300, 2300], 0.004, r, 0.6), 0.08, 0.68)
    gasp = air(0.74, [(0, 0), (0.1, 1), (0.34, 0.6), (0.74, 0)], r, 1.0, 0.74)
    add(out, gasp, 0.8, 0.72)
    add(out, svf(gasp, 320, 2.2, "bp"), 0.9, 0.72)  # der Hohlraum der Maske
    return finish(reverb(out, 0.14, 0.6), 0.72, 0.03, 1.6)


def choke(r):
    """Ersticken: drei Mal ringt die Figur nach Luft, die Kehle macht zu, am Ende verebbt ein letzter Hauch."""
    out = [0.0] * int(2.5 * SR)
    at = 0.0
    for k, (long_, size) in enumerate(((0.34, 1.0), (0.30, 0.85), (0.26, 0.6))):
        # Enge Kehle: Die Luft pfeift, die Stimme knarrt darunter
        pull = air(long_, [(0, 0), (long_ * 0.35, 1), (long_ * 0.8, 0.7), (long_, 0)], r, 0.92 + 0.08 * k, 1.35, True)
        add(out, pull, 0.75 * size, at)
        add(out, mul(svf(noise(int(long_ * SR), r), 1750 + 160 * k, 9, "bp"), curve([(0, 0), (long_ * 0.5, 1), (long_, 0)], int(long_ * SR))), 0.5 * size, at)
        add(out, hum(long_, [(0, 118), (long_, 146)], [(0, 0), (long_ * 0.4, 0.8), (long_, 0)], r, 0.75, 0.85, 0.82), 0.5 * size, at)
        # Der Atem reisst ab
        add(out, knock([210, 430, 900], 0.014, r, 0.7), 0.42 * size, at + long_ * 0.98)
        add(out, grunt(r, 0.13, 132, 104, 0.35), 0.5 * size, at + long_ + 0.05)
        at += long_ + 0.27 + 0.05 * k
    add(out, air(0.85, [(0, 0), (0.12, 0.8), (0.4, 0.35), (0.85, 0)], r, 0.95, 0.66), 0.55, at)
    add(out, hum(0.5, [(0, 122), (0.5, 88)], [(0, 0), (0.08, 0.5), (0.5, 0)], r, 0.85, 0.9, 0.8), 0.28, at + 0.02)
    return finish(reverb(out, 0.1), 0.86, 0.05, 2.0)


def starHum(r):
    """Propeller des wartenden Kanisters als nahtlose Schleife: ganze Umdrehungen, das Ende in den Anfang geblendet."""
    loop, blend = int(4.0 * SR), int(0.5 * SR)
    n, out, a, b = loop + blend, [], 0.0, 0.3
    wind = svf(noise(n, r), 1300, 0.7, "bp")
    for i in range(n):
        a, b = (a + 34 / SR) % 1, (b + 36.25 / SR) % 1  # 136 und 145 Umdrehungen in 4 s
        chop = math.exp(-a * 5) + 0.8 * math.exp(-b * 5)
        tone = math.sin(TAU * a * 4 + 0.6 * math.sin(TAU * a * 8)) + 0.7 * math.sin(TAU * b * 4)
        out.append(wind[i] * chop * 1.4 + tone * 0.15 + math.sin(TAU * a) * 0.28)
    for i in range(blend):
        k = i / blend * math.pi / 2
        out[i] = out[i] * math.sin(k) + out[loop + i] * math.cos(k)
    out = out[:loop]
    top, mean = max(map(abs, out)), sum(out) / loop
    return [(v - mean) / top * 0.6 for v in out]


def ouch(r):
    return finish(grunt(r, 0.36, 196, 158), 0.68, 0.02, 1.4)


def pain0(r):
    out = [0.0] * int(0.9 * SR)
    add(out, grunt(r, 0.34, 190, 152, 0.45))
    add(out, air(0.4, [(0, 0), (0.24, 0.6), (0.4, 0)], r, 0.9, 1.15, True), 0.7, 0.46)  # zieht danach Luft
    return finish(out, 0.86, 0.03, 1.9)


def pain1(r):
    out = [0.0] * int(0.92 * SR)
    add(out, air(0.16, [(0, 0), (0.1, 0.8), (0.16, 0)], r, 1.0, 1.25, True), 0.8)
    add(out, grunt(r, 0.42, 182, 166, 0.55), 1, 0.17)
    return finish(out, 0.86, 0.03, 1.9)


def panting(r):  # hecheln bei Hitze
    out = [0.0] * int(2.38 * SR)
    at = 0.0
    for k in range(4):
        size = 1 - 0.07 * k
        add(out, air(0.22, [(0, 0), (0.12, 1), (0.22, 0)], r, 0.95, 1.18, True), 0.62 * size, at)
        add(out, air(0.33, [(0, 0), (0.05, 1), (0.16, 0.5), (0.33, 0)], r, 1.05, 0.84), size, at + 0.23)
        at += 0.58 + r.uniform(-0.02, 0.02)
    return finish(out, 0.85, 0.02, 1.8)


def shudder(r, count, spacing, start):
    """Zitternder Atem mit Zaehneklappern."""
    out = [0.0] * int((count * spacing + 0.35) * SR)
    for k in range(count):
        at = k * spacing * r.uniform(0.96, 1.04)
        add(out, air(spacing * 1.15, [(0, 0), (spacing * 0.3, 1), (spacing * 1.15, 0)], r, start, start * 0.95, k < count * 0.4), 0.9 - 0.4 * k / count, at)
        if k % 2:
            add(out, knock([2350, 3600], 0.004, r, 0.5), 0.10, at + spacing * 0.5)
    return out


def shiver(r):
    out = shudder(r, 11, 0.115, 1.06)
    add(out, hum(0.9, [(0, 184), (0.9, 170)], [(0, 0), (0.2, 0.5), (0.9, 0)], r, 0.9, 0.2), 0.16, 0.45)
    return finish(out, 0.85, 0.03, 1.8)


def cold(r):
    out = [0.0] * int(2.15 * SR)
    add(out, shudder(r, 7, 0.10, 1.12), 0.8)
    add(out, air(0.9, [(0, 0), (0.12, 1), (0.4, 0.5), (0.9, 0)], r, 1.08, 0.78), 1, 1.0)
    return finish(out, 0.8, 0.04, 1.9)


def jump(r):  # kurzer Kraftaufwand
    out = air(0.3, [(0, 0), (0.03, 1), (0.12, 0.4), (0.3, 0)], r, 0.9, 1.15)
    add(out, hum(0.16, [(0, 168), (0.16, 196)], [(0, 0), (0.02, 0.8), (0.16, 0)], r, 0.7, 0.2, 0.8), 0.9)
    return finish(out, 0.45, 0.02)


SOUNDS = [
    bed0_day, bed0_night, bed1_day, bed1_night, bed2_day, bed2_night, bed3_day, bed3_night, bed4_day, bed4_night,
    twig, vine, woodcreak, woodpecker, leafgust, gust, birdcall, owl, nightcall, growlFar, icewhistle, icecrack, wolfFar,
    drips, deepBubble, sandhiss, heatping, buzzard, dunesong, coyote,
    lizard, lizardAtk, monkey, monkeyAtk, husky, huskyAtk, rescueDog, rescueDogAtk, bear, bearAtk, shark, sharkAtk,
    scorpion, scorpionAtk, snake, snakeAtk, fireDino, fireDinoAtk, parrot,
    thunder0, thunder1, thunder2, gaugeHit, gaugeHeal, gaugeLevel, alert, uiMove, uiOk, uiBack, nightfall, daybreak,
    leaffall, leafswirl, leafrustle, starGet, starPlace, starHello, starFly, starLift, starHug, starBye,
    brownBear, brownBearAtk, wasp, waspAtk, waspRocket, rocketHit, flameFist,
    termSpark0, termSpark1, termSpark2, termSave,
    hookSnap, snowThrow, snowBurst, bootPress, bootSpring, bootAir, bootLand, bootCharge,
    boulderRub, rodCreak, rodFling, skyPing, gorillaPlea, gorillaHappy, monkeyHappy, lizardHappy, parrotHappy,
    jungleSnore, burrowEarth, burrowLeaves, burrowSand, burrowSnow, burrowWater, apeStrike,
    riseEarth, riseLeaves, riseSand, riseSnow, riseWater,
    breath, heal, ouch, pain0, pain1, panting, shiver, cold, jump, respirator, choke, starHum,
    menuOpen, menuClose, holoOpen, holoClose,
]


# ---------------------------------------------------------------- Nachttiere und schlafender Inuit


def rubber(r, dur, notes, env, wobble=(17, 0.10)):
    """Gummi unter Zug: gleitender Ton, der federnd zittert."""
    n = int(dur * SR)
    tone, level = curve(notes, n), curve(env, n)
    out, phase = [0.0] * n, r.random() * TAU
    for i in range(n):
        phase += TAU * tone[i] * (1 + wobble[1] * math.sin(TAU * wobble[0] * i / SR)) / SR
        out[i] = (math.sin(phase + 0.9 * math.sin(phase)) + 0.35 * math.sin(phase * 3.01)) * level[i]
    return add(out, mul(svf(noise(n, r), [t * 5 for t in tone], 5, "bp"), level), 0.35)


def rubberOwl(r):  # hohles "Hu-huuu" mit Gummiquietschen
    out = [0.0] * int(1.9 * SR)
    for at, dur, f, gain in ((0.0, 0.3, 390, 0.7), (0.42, 0.95, 350, 1.0)):
        add(out, voice(dur, [(0, f * 0.9), (dur * 0.3, f), (dur, f * 0.82)], [(400, 370, 6, 1), (820, 760, 6, 0.3)], [(0, 0), (0.07, 1), (dur * 0.6, 0.8), (dur, 0)], r, 0.35, 0.1, (6, 0.02)), gain, at)
    add(out, rubber(r, 0.3, [(0, 620), (0.15, 880), (0.3, 540)], [(0, 0), (0.03, 0.4), (0.3, 0)]), 0.3, 1.32)
    return finish(reverb(out, 0.45, tail=0.4), 0.7)


def rubberOwlAtk(r):  # gellender Schrei, dazu wird das Gummibein knarrend gespannt
    out = [0.0] * int(1.25 * SR)
    add(out, voice(0.75, [(0, 620), (0.12, 1050), (0.75, 760)], [(1000, 900, 4, 1), (2300, 2000, 5, 0.6)], [(0, 0), (0.04, 1), (0.45, 0.7), (0.75, 0)], r, 0.4, 0.6, (24, 0.05)), 0.9)
    add(out, rubber(r, 1.1, [(0, 130), (1.0, 520), (1.1, 560)], [(0, 0), (0.15, 0.6), (1.0, 1), (1.1, 0)], (31, 0.14)), 0.7, 0.1)
    return finish(reverb(out, 0.2, tail=0.1), 0.8, limit=1.5)


def owlKick(r):  # Schnalzen, Luftzug, dann federt das Bein nach
    out = [0.0] * int(0.95 * SR)
    add(out, burst(0.2, r, 500, 3600, 1.2, [(0, 0), (0.09, 1), (0.2, 0)]), 1.1)
    add(out, knock([170, 390, 940], 0.03, r, 0.9), 0.9, 0.12)
    add(out, rubber(r, 0.75, [(0, 420), (0.2, 250), (0.75, 170)], [(0, 1), (0.4, 0.5), (0.75, 0)], (19, 0.3)), 0.8, 0.14)
    return finish(reverb(out, 0.12, tail=0.1), 0.8, limit=1.5)


def owlHop(r):  # Gummisohle landet
    out = [0.0] * int(0.3 * SR)
    add(out, rubber(r, 0.26, [(0, 150), (0.08, 260), (0.26, 190)], [(0, 1), (0.12, 0.6), (0.26, 0)], (26, 0.2)), 0.9)
    add(out, burst(0.07, r, 1600, 500, 1, [(0, 1), (0.07, 0)]), 0.4)
    return finish(out, 0.6)


def engine(r, dur, revs, env):
    """Kleiner Motor: Zuendungen als dumpfe Schlaege, die mit der Drehzahl zum Brummen verschmelzen."""
    n = int(dur * SR)
    turn, level = curve(revs, n), curve(env, n)
    out, phase, fire = [0.0] * n, 0.0, 1.0
    for i in range(n):
        phase += turn[i] / SR
        if phase >= 1:
            phase -= 1
            fire = r.uniform(0.75, 1)
        out[i] = (math.exp(-phase * 5) * 2 - 0.4 + 0.3 * (r.random() * 2 - 1) * math.exp(-phase * 9)) * fire * level[i]
    return svf(out, [300 + 9 * t for t in turn], 1.1)


def squeal(r, dur, notes, env):
    """Quietschende Reifen: enge, unruhige Baender im Rauschen."""
    n = int(dur * SR)
    tone, level = curve(notes, n), curve(env, n)
    shake = wander(n, r, 0.03, 0.94, 1.06)
    hiss = noise(n, r)
    out = [0.0] * n
    for ratio, gain in ((1, 1), (1.52, 0.6), (2.43, 0.35)):
        add(out, svf(hiss, [t * s * ratio for t, s in zip(tone, shake)], 22, "bp"), gain * 3)
    add(out, svf(hiss, 2600, 0.8, "bp"), 0.18)
    return mul(out, level)


def tireSnail(r):  # Leerlauf mit schleimigem Schmatzen
    out = [0.0] * int(1.9 * SR)
    add(out, engine(r, 1.8, [(0, 26), (0.5, 48), (0.9, 30), (1.8, 24)], [(0, 0), (0.12, 1), (1.4, 0.8), (1.8, 0)]), 1)
    for at in (0.3, 0.72, 1.2):
        add(out, burst(0.2, r, 380, 1300, 5, [(0, 0), (0.06, 1), (0.2, 0)]), 0.9, at)
    return finish(reverb(out, 0.15, tail=0.1), 0.7, limit=1.4)


def tireSnailAtk(r):  # Motor heult auf, Reifen drehen auf der Stelle durch
    out = [0.0] * int(1.5 * SR)
    add(out, engine(r, 1.4, [(0, 40), (0.4, 120), (0.6, 95), (1.4, 175)], [(0, 0), (0.08, 1), (1.2, 1), (1.4, 0)]), 1)
    add(out, squeal(r, 1.3, [(0, 700), (0.5, 980), (1.3, 1150)], [(0, 0), (0.25, 0.6), (1.1, 1), (1.3, 0)]), 0.7, 0.15)
    return finish(reverb(out, 0.12, tail=0.1), 0.85, limit=1.7)


def tireDrift(r):  # langes Reifenquietschen im Drift
    out = [0.0] * int(1.3 * SR)
    add(out, squeal(r, 1.2, [(0, 1180), (0.3, 1020), (1.2, 760)], [(0, 0), (0.06, 1), (0.7, 0.7), (1.2, 0)]), 1)
    add(out, engine(r, 1.1, [(0, 150), (1.1, 60)], [(0, 0.8), (0.7, 0.5), (1.1, 0)]), 0.5)
    return finish(reverb(out, 0.15, tail=0.1), 0.75, limit=1.4)


def yeti(r):  # tiefes, kehliges Grollen mit eisigem Atem
    out = [0.0] * int(1.9 * SR)
    add(out, growl(r, 62, 0.72, 1.4), 1)
    add(out, burst(1.0, r, 900, 2400, 0.8, [(0, 0), (0.4, 1), (1.0, 0)]), 0.28, 0.7)
    return finish(reverb(out, 0.45, 0.82, tail=0.4), 0.75, limit=1.4)


def saw(r, dur, notes, env):
    """Kreissaege: schneller Zahntakt, metallisches Singen."""
    n = int(dur * SR)
    tone, level = curve(notes, n), curve(env, n)
    out, phase = [0.0] * n, 0.0
    for i in range(n):
        phase += tone[i] / SR
        q = phase % 1
        out[i] = (1 - 2 * q) * 0.5 + 0.5 * math.sin(TAU * phase * 2.76) * (1 - q)
    out = add(svf(out, [t * 3.1 for t in tone], 2.5, "bp"), svf(noise(n, r), 5200, 1.4, "bp"), 0.3)
    return mul(out, level)


def yetiAtk(r):  # Gebruell, darunter laufen die Saegehaende hoch
    out = [0.0] * int(1.5 * SR)
    add(out, voice(1.1, [(0, 90), (0.25, 165), (1.1, 100)], [(520, 640, 3, 1), (1100, 1000, 4, 0.6), (2300, 2200, 5, 0.25)], [(0, 0), (0.08, 1), (0.7, 0.9), (1.1, 0)], r, 0.35, 0.7, (21, 0.05), 1.5), 1)
    add(out, saw(r, 1.35, [(0, 120), (1.1, 760), (1.35, 820)], [(0, 0), (0.5, 0.5), (1.2, 1), (1.35, 0)]), 0.6, 0.1)
    return finish(reverb(out, 0.25, tail=0.2), 0.85, limit=1.7)


def sawHands(r):  # Saegehaende auf voller Drehzahl
    n = int(1.2 * SR)
    out = add([0.0] * n, saw(r, 1.15, [(0, 800), (0.3, 860), (0.75, 830), (1.15, 640)], [(0, 0), (0.06, 1), (0.9, 0.8), (1.15, 0)]), 1)
    return finish(reverb(out, 0.15, tail=0.1), 0.65, limit=1.3)


def yetiLaugh(r):  # tiefes "Ho ho ho ho"
    out = [0.0] * int(2.0 * SR)
    for k in range(5):
        f = 128 - k * 7
        add(out, voice(0.27, [(0, f), (0.08, f * 1.15), (0.27, f * 0.8)], [(470, 400, 4, 1), (880, 800, 5, 0.6), (2300, 2200, 5, 0.15)], [(0, 0), (0.04, 1), (0.15, 0.8), (0.27, 0)], r, 0.35, 0.35), 1 - k * 0.1, 0.05 + k * 0.32)
    return finish(reverb(out, 0.35, 0.8, tail=0.3), 0.75, limit=1.4)


def bubbles(r, dur, count, low, high):
    """Aufsteigende Blaeschen: kurze, hochgleitende Sinustoene."""
    out = [0.0] * int(dur * SR)
    for k in range(count):
        span = r.uniform(0.05, 0.12)
        n, f = int(span * SR), low * (high / low) ** r.random()
        phase, tone = 0.0, []
        for i in range(n):
            t = i / n
            phase += TAU * f * (1 + 0.9 * t * t) / SR
            tone.append(math.sin(phase) * math.sin(math.pi * t) ** 0.7)
        add(out, tone, r.uniform(0.4, 1), (dur - span) * (k + r.random()) / count)
    return out


def kingSquid(r):  # Blubbern und zwei digitale Toene aus der Bildroehre
    out = [0.0] * int(1.5 * SR)
    add(out, bubbles(r, 1.1, 9, 170, 420), 0.9)
    for at, f in ((0.15, 660), (0.33, 495), (0.51, 880)):
        n = int(0.14 * SR)
        add(out, [(0.4 if math.sin(TAU * f * i / SR) > 0 else -0.4) * (1 - i / n) for i in range(n)], 0.55, at)
    return finish(reverb(svf(out, 3200, 0.7), 0.35, tail=0.3), 0.65)


def kingSquidAtk(r):  # Bildstoerung, wuetender Akkord, das Zepter laedt sich auf
    out = [0.0] * int(1.4 * SR)
    add(out, burst(0.22, r, 2600, 900, 0.8, [(0, 1), (0.22, 0)]), 0.7)
    n = int(1.2 * SR)
    rise = curve([(0, 150), (1.2, 460)], n)
    level = curve([(0, 0), (0.1, 0.7), (1.0, 1), (1.2, 0)], n)
    for ratio in (1, 1.26, 1.5):
        phase, tone = 0.0, []
        for i in range(n):
            phase += rise[i] * ratio / SR
            tone.append((1 if phase % 1 < 0.35 else -0.6) * level[i])
        add(out, svf(tone, 2400, 0.8), 0.3, 0.08)
    add(out, bubbles(r, 1.2, 14, 260, 900), 0.7, 0.1)
    return finish(reverb(out, 0.25, tail=0.2), 0.8, limit=1.4)


def squidHop(r):  # nasses Aufklatschen
    out = [0.0] * int(0.4 * SR)
    add(out, burst(0.18, r, 900, 260, 1.1, [(0, 1), (0.18, 0)]), 1)
    add(out, bubbles(r, 0.3, 3, 200, 480), 0.6, 0.06)
    return finish(out, 0.6)


def squidBubbles(r):  # Blaeschenschwall aus dem Zepter
    return finish(reverb(bubbles(r, 1.25, 30, 320, 1500), 0.3, tail=0.2), 0.7)


def bubblePop(r):
    out = bubbles(r, 0.12, 1, 700, 900)
    add(out, burst(0.03, r, 4200, 1800, 1, [(0, 1), (0.03, 0)]), 0.7, 0.07)
    return finish(out, 0.55)


def snore(r):  # rasselndes Einatmen, pfeifendes Ausatmen, durch die Tuer gedaempft
    out = [0.0] * int(3.4 * SR)
    add(out, voice(1.35, [(0, 48), (0.7, 62), (1.35, 54)], [(330, 420, 3, 1), (900, 1050, 4, 0.5)], [(0, 0), (0.5, 0.8), (1.1, 1), (1.35, 0)], r, 0.8, 0.8), 1)
    add(out, burst(1.4, r, 700, 420, 1.5, [(0, 0), (0.25, 1), (1.4, 0)]), 0.5, 1.75)
    n = int(1.1 * SR)
    pipe, level = curve([(0, 640), (0.4, 760), (1.1, 540)], n), curve([(0, 0), (0.3, 1), (1.1, 0)], n)
    phase, whistle = 0.0, []
    for i in range(n):
        phase += TAU * pipe[i] / SR
        whistle.append(math.sin(phase) * level[i])
    add(out, whistle, 0.16, 1.9)
    return finish(reverb(svf(out, 1500, 0.7), 0.3, tail=0.2), 0.7)


def iglooDoor(r):  # Schiebetuer: Motor, Reiben, schwerer Anschlag, Riegel
    out = [0.0] * int(1.9 * SR)
    add(out, engine(r, 1.3, [(0, 40), (0.3, 75), (1.3, 70)], [(0, 0), (0.1, 0.6), (1.2, 0.6), (1.3, 0)]), 0.7)
    add(out, burst(1.3, r, 600, 900, 1.0, [(0, 0), (0.1, 0.6), (1.2, 0.5), (1.3, 0)]), 0.3)
    add(out, knock([92, 180, 410], 0.06, r, 0.6), 1.1, 1.3)
    add(out, knock([720, 1450, 2600], 0.02, r, 0.8), 0.5, 1.55)
    return finish(reverb(out, 0.25, tail=0.2), 0.75, limit=1.4)


NIGHT_SOUNDS = [
    rubberOwl, rubberOwlAtk, owlKick, owlHop, tireSnail, tireSnailAtk, tireDrift, yeti, yetiAtk, sawHands, yetiLaugh,
    kingSquid, kingSquidAtk, squidHop, squidBubbles, bubblePop, snore, iglooDoor,
]  # fmt: skip


# ---------------------------------------------------------------- Speicherknopf, Antenne, Drache und Ritter


def keySpring(r):  # Sprungfeder unter dem Kissen: dumpfer Druck, dann ein federndes, abklingendes "Boing"
    out = [0.0] * int(1.0 * SR)
    add(out, knock([92, 185], 0.05, r, 0.2), 0.8)
    n = int(0.85 * SR)
    phase = 0.0
    for i in range(n):
        t = i / SR
        f = (165 + 240 * min(1, t / 0.12)) * (1 + 0.16 * math.sin(TAU * 21 * t) * math.exp(-3.2 * t))
        phase += TAU * f / SR
        level = min(1, t / 0.006) * math.exp(-5.2 * t)
        out[i + int(0.03 * SR)] += (math.sin(phase) + 0.45 * math.sin(2.01 * phase + 0.6) + 0.25 * math.sin(3.97 * phase)) * level * 0.7
    add(out, bell([1890, 3140], 0.09, r, 0.002), 0.16, 0.03)
    return finish(reverb(out, 0.18, tail=0.15), 0.78, limit=1.4)


def rotorHum(r):  # vier Hubpropeller: tiefes, schnell pulsierendes Brummen, blendet weich ein und aus
    dur = 1.15
    n = int(dur * SR)
    out, phase = [0.0] * n, 0.0
    air = svf(noise(n, r), 620, 0.8, "bp")
    env = curve([(0, 0), (0.18, 1), (0.95, 1), (dur, 0)], n)
    for i in range(n):
        t = i / SR
        phase += TAU * 88 / SR
        chop = 0.5 + 0.5 * math.sin(TAU * 23 * t)
        out[i] = (0.55 * math.sin(phase) + 0.3 * math.sin(2.02 * phase) + 0.9 * air[i] * chop) * env[i] * (0.65 + 0.35 * chop)
    return finish(out, 0.55, fade=0.03)


def trackClank(r):  # Panzerkette: drei schwere Glieder schlagen auf, darunter mahlt der Boden
    out = [0.0] * int(0.62 * SR)
    for k, at in enumerate((0.0, 0.17, 0.35)):
        add(out, knock([118 + 9 * k, 262, 655, 1480], 0.028, r, 0.7), 0.85 - 0.12 * k, at + r.uniform(0, 0.012))
    n = int(0.6 * SR)
    add(out, grains(n, r, 520, 300, 2100, (0.002, 0.008), curve([(0, 0.4), (0.1, 1), (0.6, 0)], n)), 0.55)
    return finish(reverb(out, 0.1, tail=0.08), 0.68, limit=1.4)


def antennaPing(r):  # Funksignal der Antenne: zwei klare Toene, die im Raum verhallen
    out = [0.0] * int(1.3 * SR)
    for at, f in ((0.0, 988), (0.16, 1480)):
        add(out, bell([f, f * 2.003, f * 3.01], 0.22, r, 0.004, 0.003), 0.5, at)
    add(out, chirpy(r, [(2100, 2900), (2500, 3300)], 0.09, 0.05), 0.18, 0.34)
    return finish(reverb(out, 0.5, 0.84, tail=0.5), 0.6)


def dragonRoar(r):  # riesiger Erddrache: tiefes Grollen, darueber ein aufreissender Schrei, Erde bebt nach
    out = [0.0] * int(3.4 * SR)
    add(out, growl(r, 41, 0.6, 2.5), 1)
    add(out, voice(2.1, [(0, 96), (0.35, 205), (1.2, 168), (2.1, 72)], [(420, 330, 3, 1), (1050, 760, 4, 0.6), (2300, 1700, 5, 0.25)], [(0, 0), (0.12, 1), (1.3, 0.8), (2.1, 0)], r, 0.55, 0.85, (13, 0.05), 1.8), 0.95, 0.15)
    add(out, burst(2.0, r, 1500, 380, 0.6, [(0, 0), (0.25, 1), (2.0, 0)]), 0.4, 0.2)
    return finish(reverb(out, 0.5, 0.86, tail=0.6), 0.82, limit=1.7)


def dragonWing(r):  # ein Fluegelschlag: schwerer Luftzug und das Klatschen der Haut
    out = [0.0] * int(0.95 * SR)
    add(out, burst(0.7, r, 160, 520, 0.6, [(0, 0), (0.2, 1), (0.42, 0.5), (0.7, 0)]), 1.3)
    add(out, knock([58, 96], 0.07, r, 0.12), 0.7, 0.2)
    return finish(reverb(out, 0.15, tail=0.1), 0.72, limit=1.4)


def dragonGrab(r):  # Krallen aus Horn und Eisen schliessen sich
    out = [0.0] * int(0.7 * SR)
    for k in range(4):
        add(out, knock([210 + 40 * k, 720 + 90 * k, 1650], 0.03, r, 0.8), 0.7, 0.035 * k)
    add(out, bell([1240, 2070, 3350], 0.12, r, 0.001), 0.25, 0.05)
    return finish(reverb(out, 0.2, tail=0.15), 0.75, limit=1.4)


def swordSwing(r):  # Lichtklinge: Luftzug und singender, wandernder Ton
    out = [0.0] * int(0.7 * SR)
    add(out, burst(0.24, r, 900, 4200, 1.1, [(0, 0), (0.1, 1), (0.24, 0)]), 0.9)
    n = int(0.6 * SR)
    phase = 0.0
    for i in range(n):
        t = i / SR
        phase += TAU * (330 + 90 * math.sin(TAU * 3.1 * t)) / SR
        out[i] += (math.sin(phase) + 0.5 * math.sin(phase * 1.503)) * math.exp(-5 * t) * min(1, t / 0.03) * 0.4
    return finish(reverb(out, 0.25, tail=0.15), 0.6)


def swordClash(r):  # zwei Klingen treffen sich
    out = [0.0] * int(0.9 * SR)
    add(out, bell([1170, 1890, 2740, 4210], 0.2, r, 0.0008, 0.004), 0.7)
    add(out, knock([390, 940], 0.02, r, 1.0), 0.6)
    return finish(reverb(out, 0.3, tail=0.25), 0.62)


def sixShooter(r):  # Revolver der Bueffel: trockener Knall mit Nachhall ueber der Ebene
    out = [0.0] * int(1.3 * SR)
    add(out, burst(0.05, r, 4200, 900, 0.5, [(0, 1), (0.012, 0.7), (0.05, 0)]), 1.6)
    add(out, burst(0.34, r, 700, 160, 0.6, [(0, 0), (0.004, 1), (0.1, 0.4), (0.34, 0)]), 1.2)
    add(out, knock([74, 150], 0.05, r, 0.2), 0.8)
    return finish(reverb(out, 0.42, 0.82, tail=0.45), 0.78, limit=1.9)


def fanfare(r):  # Empfang am Hof: drei Naturtrompeten, kurz und feierlich
    out = [0.0] * int(3.6 * SR)
    for at, dur, chord in ((0.0, 0.2, (392,)), (0.24, 0.2, (392,)), (0.48, 0.5, (392, 523)), (1.02, 0.24, (440, 523)), (1.3, 0.24, (494, 587)), (1.58, 1.25, (523, 659, 784))):
        n = int(dur * SR)
        for f in chord:
            phase = r.random() * TAU
            for i in range(n):
                t = i / SR
                phase += TAU * f * (1 + 0.004 * math.sin(TAU * 5.4 * t) * min(1, t * 3)) / SR
                swell = min(1, t / 0.035) * min(1, (dur - t) / 0.09)
                bright = 0.35 + 0.65 * swell
                out[int(at * SR) + i] += sum(math.sin(phase * k) * bright ** (k - 1) / k ** 1.1 for k in range(1, 7)) * swell * 0.24
    return finish(reverb(out, 0.42, 0.84, tail=0.5), 0.7, limit=1.2)


def iceMunch(r):  # der Gorilla beisst dreimal in die Eisbanane und schluckt
    out = [0.0] * int(1.7 * SR)
    for k in range(3):
        n = int(0.22 * SR)
        add(out, grains(n, r, 1500, 1900, 7200, (0.001, 0.004), curve([(0, 1), (0.06, 0.6), (0.22, 0)], n)), 0.8, 0.36 * k)
        add(out, knock([180, 420, 1300], 0.02, r, 0.8), 0.6, 0.36 * k)
    add(out, voice(0.3, [(0, 120), (0.3, 72)], [(340, 260, 5, 1)], [(0, 0), (0.08, 1), (0.3, 0)], r, 0.3), 0.7, 1.2)
    return finish(reverb(out, 0.12, tail=0.1), 0.72, limit=1.4)


def iceGrow(r):  # Eis schiesst aus den Schultern: Knistern, das zu einem hellen Klang waechst
    out = [0.0] * int(1.9 * SR)
    n = int(1.2 * SR)
    add(out, grains(n, r, 900, 1600, 8200, (0.001, 0.006), curve([(0, 0.2), (0.7, 1), (1.2, 0)], n)), 0.8)
    add(out, burst(1.0, r, 500, 3800, 1.4, [(0, 0), (0.8, 1), (1.0, 0)]), 0.5)
    add(out, bell([1046, 1568, 2093, 3136], 0.3, r, 0.02, 0.004), 0.5, 0.82)
    return finish(reverb(out, 0.4, tail=0.35), 0.75, limit=1.4)


def elfGiggle(r):  # helles, kurzes Kichern der Elfen
    out = [0.0] * int(0.95 * SR)
    for k in range(5):
        f = 760 * 1.07 ** (k % 3) * r.uniform(0.97, 1.03)
        add(out, voice(0.09, [(0, f * 1.1), (0.09, f * 0.92)], [(1100, 1000, 5, 1), (2900, 2700, 6, 0.5)], [(0, 0), (0.015, 1), (0.09, 0)], r, 0.3), 0.8 - 0.09 * k, 0.12 * k)
    return finish(reverb(out, 0.3, tail=0.2), 0.55)


def hearthFire(r):  # Kaminfeuer: weiches Rauschen mit knackenden Scheiten
    dur = 2.2
    n = int(dur * SR)
    out = mul(svf(noise(n, r), 420, 0.6), curve([(0, 0), (0.4, 1), (1.7, 1), (dur, 0)], n))
    out = [v * 0.35 for v in out]
    for _ in range(13):
        add(out, knock([r.uniform(500, 900), r.uniform(1500, 2800)], 0.008, r, 1.0), r.uniform(0.15, 0.6), r.uniform(0.15, dur - 0.3))
    return finish(out, 0.5, fade=0.03)


def fuseWhirl(r):  # eine Umdrehung beim Kombinieren: weicher Luftzug mit einem Hauch Klang
    out = [0.0] * int(0.42 * SR)
    add(out, burst(0.3, r, 420, 1700, 1.0, [(0, 0), (0.12, 1), (0.3, 0)]), 1.0)
    add(out, bell([523, 787, 1046], 0.09, r, 0.03, 0.004), 0.22, 0.05)
    return finish(reverb(out, 0.2, tail=0.1), 0.5)


def fusePop(r):  # das Atom platzt, der neue Gegenstand springt heraus: Druckwelle, Aufwaertsbogen, heller Akkord
    out = [0.0] * int(2.0 * SR)
    add(out, knock([62, 128, 240], 0.07, r, 0.3), 0.9)
    add(out, burst(0.5, r, 2600, 420, 0.7, [(0, 1), (0.08, 0.6), (0.5, 0)]), 0.6)
    for k, f in enumerate((523, 659, 784, 1046, 1568)):
        add(out, bell([f, f * 2.004, f * 3.01], 0.3, r, 0.004, 0.003), 0.34, 0.06 + 0.055 * k)
    add(out, chirpy(r, [(1700, 3300), (2300, 4100), (2900, 4900)], 0.07, 0.03), 0.12, 0.34)
    return finish(reverb(out, 0.4, 0.84, tail=0.4), 0.72, limit=1.4)


# ---- Die Reise hinter der Holzburg (Unity/Assets/Scripts/Story)


def featherShot(r):  # eine Pfauenfeder schnellt los
    out = [0.0] * int(0.32 * SR)
    add(out, burst(0.2, r, 1200, 5200, 1.2, [(0, 0), (0.04, 1), (0.2, 0)]), 1.0)
    add(out, bell([1900, 2870], 0.05, r, 0.002), 0.2, 0.01)
    return finish(out, 0.5)


def featherBind(r):  # sie legt sich als Fessel um den Koerper
    out = [0.0] * int(0.4 * SR)
    add(out, burst(0.12, r, 3000, 700, 0.8, [(0, 0), (0.02, 1), (0.12, 0)]), 0.8)
    add(out, knock([180, 330, 610], 0.04, r, 0.2), 0.8, 0.03)
    return finish(out, 0.55)


def royalMagic(r):  # der Stab laedt sich auf: anschwellender, schwebender Akkord
    n = int(1.9 * SR)
    out = [0.0] * n
    for k, f in enumerate((110, 165, 220.7, 329, 441, 662)):
        for i in range(n):
            t = i / SR
            out[i] += math.sin(TAU * f * (t + 0.10 * t * t)) * (t / 1.9) ** 1.6 * min(1, (1.9 - t) / 0.06) * (0.7 + 0.3 * math.sin(TAU * (5 + k) * t)) / (1 + 0.5 * k)
    add(out, chirpy(r, [(1500, 2600), (2100, 3400), (2700, 4400), (3300, 5200)], 0.12, 0.08), 0.35, 0.8)
    return finish(reverb(out, 0.4, tail=0.4), 0.62, limit=1.3)


def royalToss(r):  # Wurf durch Magie: Druckwelle und aufsteigendes Rauschen
    out = [0.0] * int(1.9 * SR)
    add(out, knock([48, 92, 170], 0.16, r, 0.3), 1.0)
    add(out, burst(1.5, r, 260, 3600, 0.7, [(0, 0), (0.08, 1), (1.5, 0)]), 0.9)
    add(out, bell([660, 990, 1485, 2227], 0.4, r, 0.004, 0.003), 0.35, 0.05)
    return finish(reverb(out, 0.35, tail=0.4), 0.8, limit=1.5)


def foxSlap(r):  # Rueckhandschelle: trockener Klatscher
    out = [0.0] * int(0.45 * SR)
    add(out, burst(0.10, r, 5200, 1500, 0.5, [(0, 1), (0.02, 0.7), (0.10, 0)]), 1.1)
    add(out, knock([260, 520, 940], 0.025, r, 0.4), 0.9)
    return finish(reverb(out, 0.3, tail=0.12), 0.78, limit=1.6)


def dragonCry(r):  # heller, langgezogener Ruf eines schlanken Drachen
    out = [0.0] * int(2.6 * SR)
    add(out, voice(1.9, [(0, 260), (0.3, 620), (0.9, 540), (1.9, 230)], [(900, 700, 3, 1), (1900, 1500, 4, 0.7), (3300, 2600, 5, 0.3)], [(0, 0), (0.1, 1), (1.2, 0.8), (1.9, 0)], r, 0.4, 0.6, (9, 0.06), 1.5), 1.0, 0.05)
    add(out, growl(r, 70, 0.3, 1.6), 0.4)
    return finish(reverb(out, 0.5, 0.86, tail=0.6), 0.74, limit=1.5)


def dragonGrowl(r):  # tiefes, kurzes Knurren im Kampf
    out = [0.0] * int(1.6 * SR)
    add(out, growl(r, 52, 0.35, 1.2), 1.0)
    add(out, voice(0.9, [(0, 120), (0.2, 170), (0.9, 90)], [(380, 300, 3, 1), (900, 700, 4, 0.5)], [(0, 0), (0.1, 1), (0.9, 0)], r, 0.6, 0.9, (17, 0.06), 1.8), 0.8, 0.1)
    return finish(reverb(out, 0.3, tail=0.3), 0.76, limit=1.7)


def iceRoar(r):  # Eisdrache: Bruellen mit klirrender Kaelte darueber
    out = [0.0] * int(2.8 * SR)
    add(out, voice(2.0, [(0, 140), (0.3, 330), (1.1, 290), (2.0, 120)], [(700, 560, 3, 1), (1700, 1400, 4, 0.7), (3600, 3000, 5, 0.4)], [(0, 0), (0.1, 1), (1.3, 0.8), (2.0, 0)], r, 0.6, 0.7, (11, 0.05), 1.7), 1.0, 0.05)
    add(out, burst(1.8, r, 5200, 2600, 0.9, [(0, 0), (0.3, 1), (1.8, 0)]), 0.35, 0.1)
    for k in range(9):
        add(out, bell([2100 + 260 * k, 3300 + 310 * k], 0.09, r, 0.001), 0.16, 0.3 + 0.13 * k)
    return finish(reverb(out, 0.5, 0.86, tail=0.5), 0.76, limit=1.6)


def dragonClaw(r):  # Hieb: Luftzug, dann Krallen auf Schuppen und Eisen
    out = [0.0] * int(0.9 * SR)
    add(out, burst(0.22, r, 500, 2400, 0.8, [(0, 0), (0.12, 1), (0.22, 0)]), 0.9)
    for k in range(4):
        add(out, burst(0.18, r, 3600 - 400 * k, 1100, 1.4, [(0, 1), (0.18, 0)]), 0.55, 0.16 + 0.035 * k)
    add(out, knock([90, 210, 640], 0.07, r, 0.5), 0.9, 0.17)
    return finish(reverb(out, 0.25, tail=0.2), 0.8, limit=1.6)


def iceShards(r):  # Eiskristalle schlagen ein und zersplittern
    out = [0.0] * int(1.2 * SR)
    for k in range(16):
        f = r.uniform(1500, 5200)
        add(out, bell([f, f * 1.51, f * 2.3], r.uniform(0.02, 0.09), r, 0.001), 0.4, r.uniform(0, 0.55))
    add(out, burst(0.5, r, 6000, 2200, 0.7, [(0, 1), (0.5, 0)]), 0.4)
    return finish(reverb(out, 0.3, tail=0.25), 0.66, limit=1.4)


def dragonDrown(r):  # Bruellen unter Wasser, das in Blasen untergeht
    out = [0.0] * int(4.2 * SR)
    add(out, voice(3.0, [(0, 130), (0.5, 150), (3.0, 48)], [(300, 180, 3, 1), (560, 300, 4, 0.3)], [(0, 0), (0.2, 1), (1.8, 0.6), (3.0, 0)], r, 0.3, 0.8, (6, 0.12), 1.4), 1.0)
    for k in range(38):
        f = r.uniform(170, 620)
        n = int(0.09 * SR)
        add(out, [math.sin(TAU * f * (i / SR) * (1 + 5 * i / SR)) * math.sin(math.pi * i / n) for i in range(n)], 0.3, 0.3 + 3.6 * (k / 38) ** 1.3)
    return finish(reverb(out, 0.4, 0.86, tail=0.4), 0.72, limit=1.4)


def bigSplash(r):  # zwei Drachen schlagen im Wasser ein
    out = [0.0] * int(3.4 * SR)
    add(out, knock([36, 61, 104], 0.4, r, 0.4), 1.2)
    add(out, burst(0.5, r, 3800, 600, 0.4, [(0, 1), (0.5, 0)]), 1.1)
    add(out, burst(2.8, r, 1500, 260, 0.4, [(0, 0), (0.25, 1), (2.8, 0)]), 0.9, 0.08)
    return finish(reverb(out, 0.4, tail=0.4), 0.86, limit=1.8)


def cloudRush(r):  # durch eine Wolke hindurch
    out = [0.0] * int(0.9 * SR)
    add(out, burst(0.8, r, 300, 1500, 0.5, [(0, 0), (0.25, 1), (0.8, 0)]), 1.0)
    return finish(out, 0.5)


def bubble(r):  # ein paar Luftblasen
    out = [0.0] * int(0.5 * SR)
    for k in range(4):
        f = r.uniform(420, 900)
        n = int(0.06 * SR)
        add(out, [math.sin(TAU * f * (i / SR) * (1 + 8 * i / SR)) * math.sin(math.pi * i / n) for i in range(n)], 0.7, 0.09 * k + r.uniform(0, 0.03))
    return finish(out, 0.5)


def springHum(r):  # Federn als Schiffsschraube, 0.8 s, ueberlappt sich selbst
    n = int(0.8 * SR)
    out = [0.0] * n
    for i in range(n):
        t = i / SR
        fade = math.sin(math.pi * i / n)
        out[i] = fade * (math.sin(TAU * 62 * t) + 0.5 * math.sin(TAU * 124 * t + 0.6 * math.sin(TAU * 12 * t))) * (0.7 + 0.3 * math.sin(TAU * 12 * t))
    add(out, burst(0.8, r, 500, 420, 0.4, [(0, 0), (0.4, 1), (0.8, 0)]), 0.35)
    return finish(out, 0.5)


def eelZap(r):  # Stromschlag
    out = [0.0] * int(0.6 * SR)
    for k in range(7):
        add(out, burst(0.05, r, 4200, 1600, 0.5, [(0, 1), (0.05, 0)]), 0.8, 0.055 * k + r.uniform(0, 0.02))
    add(out, [math.sin(TAU * 100 * i / SR) * abs(math.sin(TAU * 50 * i / SR)) ** 0.3 * (1 - i / (0.45 * SR)) for i in range(int(0.45 * SR))], 0.5)
    return finish(out, 0.6, limit=1.5)


def pufferGape(r):  # das Maul geht auf: tiefes Knarren und Gurgeln
    out = [0.0] * int(1.8 * SR)
    add(out, growl(r, 34, 0.3, 1.5), 1.0)
    add(out, voice(1.4, [(0, 60), (1.4, 105)], [(240, 420, 3, 1), (520, 800, 4, 0.5)], [(0, 0), (0.4, 1), (1.4, 0)], r, 0.3, 0.8, (7, 0.1), 1.4), 0.8)
    return finish(reverb(out, 0.4, tail=0.3), 0.72, limit=1.5)


def pufferSuck(r):  # Sog, der immer hoeher und lauter wird und abreisst
    out = [0.0] * int(2.7 * SR)
    add(out, burst(2.4, r, 220, 1700, 0.35, [(0, 0), (2.2, 1), (2.4, 0)]), 1.2)
    add(out, voice(2.3, [(0, 70), (2.3, 210)], [(300, 900, 3, 1)], [(0, 0), (2.1, 1), (2.3, 0)], r, 0.5, 0.5, (9, 0.1), 1.3), 0.7)
    add(out, knock([70, 130], 0.12, r, 0.3), 1.0, 2.36)
    return finish(out, 0.78, limit=1.5)


def faint(r):  # Ohnmacht: alles sackt nach unten weg
    n = int(2.6 * SR)
    out = [0.0] * n
    for f in (220, 277, 330):
        phase = 0.0
        for i in range(n):
            t = i / SR
            phase += TAU * f * math.exp(-0.55 * t) / SR
            out[i] += math.sin(phase + 0.5 * math.sin(TAU * 3 * t)) * math.exp(-1.0 * t) * min(1, t / 0.05)
    return finish(reverb(out, 0.5, 0.86, tail=0.4), 0.55)


def shipCreak(r):  # Holz knarrt im Fahrtwind
    out = [0.0] * int(2.2 * SR)
    for k in range(3):
        add(out, growl(r, 74 + 22 * k, 0.15, 0.6), 0.6, 0.55 * k)
    add(out, burst(2.0, r, 380, 620, 0.5, [(0, 0), (1, 1), (2, 0)]), 0.4)
    return finish(reverb(out, 0.3, tail=0.2), 0.5, limit=1.4)


def koalaCry(r):  # kurzer Kampfschrei
    out = [0.0] * int(0.7 * SR)
    add(out, voice(0.45, [(0, 210), (0.12, 330), (0.45, 190)], [(700, 560, 3, 1), (1500, 1300, 4, 0.6)], [(0, 0), (0.05, 1), (0.45, 0)], r, 0.5, 0.6, (24, 0.08), 1.5), 1.0)
    return finish(reverb(out, 0.2, tail=0.15), 0.62, limit=1.5)


def koalaYelp(r):  # getroffen
    out = [0.0] * int(0.5 * SR)
    add(out, voice(0.3, [(0, 380), (0.06, 620), (0.3, 300)], [(900, 700, 3, 1), (2100, 1700, 4, 0.5)], [(0, 0), (0.02, 1), (0.3, 0)], r, 0.3, 0.3, (18, 0.05), 1.3), 1.0)
    return finish(reverb(out, 0.2, tail=0.12), 0.62, limit=1.4)


def koalaFall(r):  # ueber Bord: der Schrei wird tiefer und leiser
    out = [0.0] * int(2.2 * SR)
    add(out, voice(1.7, [(0, 560), (0.2, 640), (1.7, 150)], [(900, 420, 3, 1), (2000, 900, 4, 0.5)], [(0, 0), (0.05, 1), (0.7, 0.6), (1.7, 0)], r, 0.3, 0.3, (8, 0.06), 1.3), 1.0)
    return finish(reverb(out, 0.4, tail=0.3), 0.62, limit=1.4)


def captainRattle(r):  # Bambus klappert
    out = [0.0] * int(0.7 * SR)
    for k in range(6):
        add(out, knock([420 + 60 * (k % 3), 980, 1700], 0.03, r, 0.2), 0.8, 0.07 * k)
    return finish(reverb(out, 0.2, tail=0.12), 0.6)


def cannonShot(r):
    out = [0.0] * int(1.4 * SR)
    add(out, knock([44, 78, 150], 0.2, r, 0.6), 1.2)
    add(out, burst(0.5, r, 2400, 200, 0.4, [(0, 1), (0.5, 0)]), 1.0)
    return finish(reverb(out, 0.35, tail=0.3), 0.8, limit=1.8)


def harpoonShot(r):  # Gasdruck und surrendes Seil
    out = [0.0] * int(0.9 * SR)
    add(out, knock([120, 260], 0.05, r, 0.5), 1.0)
    add(out, burst(0.18, r, 3800, 900, 0.5, [(0, 1), (0.18, 0)]), 0.9)
    add(out, burst(0.6, r, 1500, 2600, 3.0, [(0, 0), (0.1, 1), (0.6, 0)]), 0.6, 0.05)
    return finish(reverb(out, 0.2, tail=0.15), 0.7, limit=1.5)


def harpoonHit(r):  # schlaegt ins Holz ein
    out = [0.0] * int(0.6 * SR)
    add(out, knock([150, 310, 720], 0.06, r, 0.6), 1.0)
    add(out, bell([1250, 2210], 0.12, r, 0.001), 0.3, 0.01)
    return finish(reverb(out, 0.2, tail=0.15), 0.66, limit=1.5)


def ufoHit(r):  # Kugel auf Blech
    out = [0.0] * int(1.2 * SR)
    add(out, bell([210, 337, 561, 890], 0.35, r, 0.003, 0.002), 1.0)
    add(out, knock([90, 180], 0.06, r, 0.5), 0.8)
    return finish(reverb(out, 0.3, tail=0.2), 0.66, limit=1.4)


def netThrow(r):  # Netz faellt ueber die Figur und zieht sich zu
    out = [0.0] * int(0.9 * SR)
    add(out, burst(0.35, r, 700, 2200, 0.7, [(0, 0), (0.2, 1), (0.35, 0)]), 0.9)
    for k in range(8):
        add(out, knock([900 + 90 * k, 1700], 0.02, r, 0.4), 0.4, 0.3 + 0.04 * k)
    return finish(reverb(out, 0.2, tail=0.15), 0.64)


def fireBurst(r):  # das Schiff faengt Feuer
    out = [0.0] * int(2.0 * SR)
    add(out, burst(1.8, r, 260, 700, 0.35, [(0, 0), (0.1, 1), (0.6, 0.6), (1.8, 0)]), 1.2)
    for k in range(22):
        add(out, burst(0.03, r, 3200, 1500, 0.8, [(0, 1), (0.03, 0)]), 0.5, r.uniform(0.1, 1.7))
    return finish(reverb(out, 0.25, tail=0.2), 0.78, limit=1.6)


def warpRise(r):  # Antrieb laeuft hoch, 6 s
    n = int(6.0 * SR)
    out = [0.0] * n
    phase = 0.0
    for i in range(n):
        t = i / n
        phase += TAU * (50 * 2 ** (4.2 * t * t)) / SR
        out[i] = (math.sin(phase) + 0.5 * math.sin(1.5 * phase) + 0.35 * math.sin(2.01 * phase)) * (0.15 + 0.85 * t * t) * min(1, (1 - t) * 60)
    add(out, burst(5.9, r, 300, 3200, 0.4, [(0, 0), (5.7, 1), (5.9, 0)]), 0.8)
    return finish(out, 0.72, limit=1.5)


def warpJump(r):  # Knall der Ankunft
    out = [0.0] * int(2.6 * SR)
    add(out, knock([32, 57, 110], 0.5, r, 0.4), 1.2)
    add(out, burst(1.6, r, 5200, 300, 0.4, [(0, 1), (0.2, 0.5), (1.6, 0)]), 0.9)
    add(out, bell([523, 784, 1175, 1760], 0.7, r, 0.003, 0.003), 0.3, 0.04)
    return finish(reverb(out, 0.5, 0.86, tail=0.5), 0.86, limit=1.8)


def magClick(r):  # Magnetfessel schnappt zu
    out = [0.0] * int(0.5 * SR)
    add(out, knock([180, 420, 1130], 0.06, r, 0.6), 1.0)
    add(out, bell([1870, 2790], 0.16, r, 0.001, 0.002), 0.35, 0.015)
    return finish(out, 0.7, limit=1.5)


def apeDrum(r):  # grosse Trommel
    out = [0.0] * int(0.9 * SR)
    add(out, knock([52, 81, 133], 0.22, r, 0.35), 1.2)
    return finish(reverb(out, 0.25, 0.7), 0.8, limit=1.6)


def apeKing(r):  # Machtwort des Koenigs
    out = [0.0] * int(1.9 * SR)
    add(out, growl(r, 74, 0.8, 1.2), 1.1)
    add(out, growl(r, 58, 0.7, 0.8), 0.9, 0.95)
    return finish(reverb(out, 0.35, 0.8, tail=0.3), 0.86, limit=1.7)


def apeAwe(r):  # alle staunen: viele tiefe Stimmen steigen an
    n = int(2.2 * SR)
    out = [0.0] * n
    for k in range(7):
        base, start, phase = r.uniform(82, 150), r.uniform(0, 0.35), 0.0
        for i in range(int(start * SR), n):
            t = (i / SR - start) / (2.2 - start)
            phase += TAU * base * (1 + 0.45 * math.sin(math.pi * min(1, t * 1.2)) + 0.012 * math.sin(33 * t + k)) / SR
            out[i] += (math.sin(phase) + 0.55 * math.sin(2 * phase) + 0.3 * math.sin(3 * phase + k)) * max(0, math.sin(math.pi * t)) ** 0.7 / 7
    return finish(reverb(out, 0.4, 0.82, tail=0.4), 0.8, limit=1.5)


def ufoLift(r):  # hebt ab, 3 s
    n = int(3.0 * SR)
    out, phase = [0.0] * n, 0.0
    for i in range(n):
        t = i / n
        phase += TAU * (90 * 2 ** (2.6 * t) + 14 * math.sin(TAU * 7 * i / SR)) / SR
        out[i] = (math.sin(phase) + 0.4 * math.sin(2.01 * phase)) * min(1, t * 8) * min(1, (1 - t) * 6)
    add(out, burst(2.9, r, 200, 1800, 0.4, [(0, 0), (1.5, 1), (2.9, 0)]), 0.6)
    return finish(out, 0.72, limit=1.5)


def ufoLand(r):  # setzt auf, 2 s
    n = int(2.0 * SR)
    out, phase = [0.0] * n, 0.0
    for i in range(n):
        t = i / n
        phase += TAU * (420 * 2 ** (-2.4 * t) + 9 * math.sin(TAU * 7 * i / SR)) / SR
        out[i] = (math.sin(phase) + 0.4 * math.sin(2.01 * phase)) * 0.7 * min(1, t * 10) * min(1, (1 - t) * 5)
    add(out, knock([48, 90, 170], 0.3, r, 0.4), 1.1, 1.55)
    return finish(out, 0.75, limit=1.5)


def keyShine(r):  # goldener Zugang
    out = [0.0] * int(1.6 * SR)
    for k, f in enumerate((784, 988, 1175, 1568)):
        add(out, bell([f, f * 2.01], 0.5, r, 0.002, 0.002), 0.5, 0.09 * k)
    return finish(reverb(out, 0.35, 0.8, tail=0.3), 0.7, limit=1.5)


STORY_SOUNDS = [
    magClick, apeDrum, apeKing, apeAwe, ufoLift, ufoLand, keyShine,
    featherShot, featherBind, royalMagic, royalToss, foxSlap, dragonCry, dragonGrowl, iceRoar, dragonClaw, iceShards,
    dragonDrown, bigSplash, cloudRush, bubble, springHum, eelZap, pufferGape, pufferSuck, faint, shipCreak, koalaCry,
    koalaYelp, koalaFall, captainRattle, cannonShot, harpoonShot, harpoonHit, ufoHit, netThrow, fireBurst, warpRise,
    warpJump,
]  # fmt: skip


SAGA_SOUNDS = [
    keySpring, rotorHum, trackClank, antennaPing, dragonRoar, dragonWing, dragonGrab, swordSwing, swordClash, sixShooter,
    fanfare, iceMunch, iceGrow, elfGiggle, hearthFire, fuseWhirl, fusePop,
]  # fmt: skip


# ---------------------------------------------------------------- Diamantsuche: Burg, Troll, Erfinder, Musik


def sweep(dur, points, env, shape=(1, 0.4, 0.2)):
    """Gleitender Ton aus wenigen Teiltoenen. points sind (Zeit, Hz)-Paare."""
    n = int(dur * SR)
    track, level, phase, out = curve(points, n), curve(env, n), 0.0, [0.0] * n
    for i in range(n):
        phase += TAU * track[i] / SR
        out[i] = sum(a * math.sin((k + 1) * phase) for k, a in enumerate(shape)) * level[i]
    return out


def reactorHiss(r):  # Dampfstoss mit dumpfem Brummen und klapperndem Ventil
    out = burst(1.3, r, 5200, 2600, 0.7, [(0, 0), (0.04, 1), (0.5, 0.55), (1.3, 0)])
    add(out, burst(1.3, r, 900, 420, 0.9, [(0, 0), (0.05, 0.8), (1.3, 0)]), 0.7)
    add(out, sweep(1.3, [(0, 62), (1.3, 55)], [(0, 0), (0.2, 1), (1.3, 0)]), 0.5)
    for k in range(7):
        add(out, knock([720, 1340, 2210], 0.012, r, 0.5), 0.35 * (1 - k / 8), 0.06 + 0.055 * k)
    return finish(out, 0.6, limit=1.3)


def ravenCroak(r):  # drei raue Rufe
    out = [0.0] * int(1.35 * SR)
    for k, (at, f) in enumerate(((0, 270), (0.36, 250), (0.78, 225))):
        add(out, voice(0.3 + 0.08 * k, [(0, f), (0.08, f * 1.16), (0.36, f * 0.8)], [(1150, 980, 4, 1), (1900, 1700, 5, 0.7), (3100, 2900, 6, 0.25)], [(0, 0), (0.03, 1), (0.2, 0.8), (0.36, 0)], r, 0.35, 0.65, (31, 0.05), 2.2), 1, at)
    return finish(reverb(out, 0.18, tail=0.2), 0.7, limit=1.6)


def magpieCry(r):  # Schackern der Elster, erschrocken und fallend
    out = [0.0] * int(1.4 * SR)
    for k in range(9):
        f = 1350 - 55 * k + r.uniform(-40, 40)
        add(out, voice(0.075, [(0, f), (0.03, f * 1.2), (0.075, f * 0.9)], [(1900, 1700, 4, 1), (3300, 3000, 5, 0.6)], [(0, 0), (0.01, 1), (0.075, 0)], r, 0.5, 0.5, (0, 0), 1.8), 1 - 0.05 * k, 0.095 * k)
    add(out, voice(0.45, [(0, 1100), (0.1, 1500), (0.45, 520)], [(1800, 1200, 3, 1), (3200, 2500, 5, 0.4)], [(0, 0), (0.04, 1), (0.45, 0)], r, 0.4, 0.4), 0.9, 0.9)
    return finish(reverb(out, 0.25, tail=0.25), 0.72, limit=1.5)


def agony(r, notes, dur):
    out = [0.0] * int((dur + 0.5) * SR)
    add(out, voice(dur, notes, [(720, 560, 3, 1), (1180, 980, 4, 0.6), (2600, 2400, 5, 0.2)], [(0, 0), (0.08, 1), (dur * 0.6, 0.75), (dur, 0)], r, 0.35, 0.22, (6.5, 0.03), 1.3), 1)
    add(out, air(0.45, [(0, 0), (0.12, 0.8), (0.45, 0)], r, 0.95, 0.8), 0.35, dur)
    return finish(reverb(out, 0.3, tail=0.35), 0.62, limit=1.4)


def inuitAgony0(r):  # langes, zitterndes Stoehnen vor Hitze
    return agony(r, [(0, 205), (0.25, 262), (1.2, 150)], 1.2)


def inuitAgony1(r):  # kurzer Aufschrei
    return agony(r, [(0, 260), (0.12, 345), (0.75, 205)], 0.75)


def inuitAgony2(r):  # Wimmern in zwei Wellen
    return agony(r, [(0, 240), (0.2, 285), (0.5, 220), (0.75, 268), (1.35, 170)], 1.35)


def dashRush(r):  # Satz nach vorne
    out = burst(0.55, r, 500, 3800, 1.1, [(0, 0), (0.12, 1), (0.55, 0)])
    add(out, knock([95, 190], 0.05, r, 0.3), 0.7)
    return finish(out, 0.62, limit=1.3)


def domeSlide(r):  # Glaskuppel faehrt auf: Servomotor, Luft, Einrasten
    out = sweep(1.0, [(0, 180), (0.2, 420), (0.75, 460), (1.0, 240)], [(0, 0), (0.08, 0.7), (0.8, 0.6), (1.0, 0)], (1, 0.5, 0.35, 0.2))
    add(out, burst(1.0, r, 1800, 4200, 0.8, [(0, 0), (0.1, 1), (0.8, 0.4), (1.0, 0)]), 0.5)
    out += [0.0] * int(0.5 * SR)
    add(out, bell([1240, 2510, 3820], 0.09, r, 0.001), 0.6, 0.92)
    add(out, knock([210, 460, 900], 0.04, r, 0.6), 0.6, 0.9)
    return finish(out, 0.62, limit=1.3)


def trollGrunt(r):  # traeges, feuchtes Grunzen
    out = [0.0] * int(1.2 * SR)
    add(out, voice(0.75, [(0, 78), (0.2, 96), (0.75, 58)], [(330, 280, 3, 1), (760, 620, 4, 0.6), (1900, 1700, 5, 0.12)], [(0, 0), (0.08, 1), (0.5, 0.7), (0.75, 0)], r, 0.3, 0.5, (11, 0.05), 1.8), 1)
    add(out, bubbles(r, 0.5, 7, 180, 420), 0.18, 0.35)
    return finish(reverb(out, 0.15, tail=0.2), 0.72, limit=1.5)


def trollDrool(r):  # Schmatzen und Schlucken
    out = [0.0] * int(1.3 * SR)
    for k in range(4):
        add(out, waterdrop(r, 260 - 25 * k, 0.03), 0.8, 0.2 * k)
        add(out, burst(0.09, r, 900, 2400, 1.4, [(0, 0), (0.02, 1), (0.09, 0)]), 0.5, 0.2 * k + 0.05)
    add(out, voice(0.35, [(0, 90), (0.35, 62)], [(300, 220, 3, 1), (700, 500, 4, 0.4)], [(0, 0), (0.05, 1), (0.35, 0)], r, 0.3, 0.3), 0.9, 0.86)
    return finish(out, 0.55, limit=1.3)


def trollRoar(r):  # Kampfgebruell
    out = [0.0] * int(2.1 * SR)
    add(out, voice(1.8, [(0, 85), (0.35, 150), (1.1, 128), (1.8, 66)], [(520, 640, 3, 1), (1050, 880, 4, 0.7), (2300, 2000, 5, 0.25)], [(0, 0), (0.12, 0.8), (0.5, 1), (1.3, 0.8), (1.8, 0)], r, 0.4, 0.6, (17, 0.06), 2.6), 1)
    add(out, burst(1.8, r, 300, 900, 0.7, [(0, 0), (0.4, 1), (1.8, 0)]), 0.35)
    return finish(reverb(out, 0.3, 0.82, tail=0.4), 0.85, limit=2)


def trollStep(r):  # schwerer, dumpfer Tritt
    out = knock([44, 82, 150], 0.09, r, 0.3)
    add(out, burst(0.2, r, 700, 200, 0.8, [(0, 0), (0.01, 1), (0.2, 0)]), 0.4)
    return finish(out, 0.75, limit=1.4)


def trollCrash(r):  # gegen den Baum: Holz splittert, Blaetter rieseln
    out = [0.0] * int(2.2 * SR)
    add(out, knock([62, 118, 240, 410], 0.16, r, 0.9), 1.3)
    for k in range(9):
        add(out, knock([r.uniform(300, 1400), r.uniform(1500, 2600)], 0.02, r, 0.9), 0.5, 0.02 + 0.3 * r.random() ** 2)
    add(out, grains(int(1.7 * SR), r, 900, 1800, 6500, density=curve([(0, 1), (1.7, 0)], int(1.7 * SR))), 0.35, 0.2)
    return finish(reverb(out, 0.2, tail=0.2), 0.9, limit=2)


def trollBonk(r):  # Keule auf Schaedel, komisch hohl
    out = [0.0] * int(1.0 * SR)
    add(out, knock([310, 640, 1010], 0.07, r, 0.9), 1)
    add(out, sweep(0.6, [(0, 620), (0.6, 250)], [(0, 0), (0.02, 0.6), (0.6, 0)]), 0.35, 0.04)
    add(out, bell([1870, 2790], 0.12, r, 0.001), 0.25, 0.03)
    return finish(reverb(out, 0.18, tail=0.2), 0.82, limit=1.6)


def slimeSizzle(r):  # Schleim tropft ins Feuer
    out = burst(0.9, r, 6500, 3800, 0.8, [(0, 0), (0.03, 1), (0.3, 0.4), (0.9, 0)])
    add(out, waterdrop(r, 210, 0.045), 0.9)
    add(out, grains(int(0.9 * SR), r, 260, 1500, 5000), 0.35)
    return finish(out, 0.5)


def turtleSqueak(r):  # empoerte kleine Schildkroete
    out = [0.0] * int(0.6 * SR)
    for at, f in ((0, 620), (0.2, 780)):
        add(out, voice(0.2, [(0, f), (0.1, f * 1.45), (0.2, f * 0.9)], [(1300, 1600, 4, 1), (2700, 2500, 5, 0.4)], [(0, 0), (0.04, 1), (0.2, 0)], r, 0.3, 0.15), 1, at)
    return finish(out, 0.5, limit=1.2)


def shieldBlock(r):  # Keule auf Panzer
    out = [0.0] * int(0.8 * SR)
    add(out, knock([170, 390, 820], 0.07, r, 0.8), 1)
    add(out, bell([930, 1510], 0.07, r, 0.001), 0.3)
    return finish(out, 0.8, limit=1.6)


def magicDeflect(r):  # die Magie prallt ab: heller Schlag, Glitzern, Rueckflug
    out = [0.0] * int(1.6 * SR)
    add(out, knock([240, 520, 1120], 0.08, r, 0.7), 0.9)
    for k, f in enumerate((1320, 1760, 2217, 2637)):
        add(out, bell([f, f * 2.02], 0.2, r, 0.002), 0.35, 0.03 * k)
    add(out, burst(0.9, r, 700, 4200, 1.6, [(0, 0), (0.1, 1), (0.9, 0)]), 0.7, 0.05)
    return finish(reverb(out, 0.35, 0.82, tail=0.3), 0.8, limit=1.6)


def magnetHum(r):  # brummendes Kraftfeld, das naeher kommt
    out = sweep(1.4, [(0, 70), (0.7, 118), (1.4, 180)], [(0, 0), (0.5, 0.7), (1.2, 1), (1.4, 0)], (1, 0.7, 0.5, 0.4, 0.25))
    n = len(out)
    out = [v * (0.6 + 0.4 * math.sin(TAU * (8 + 14 * i / n) * i / SR)) for i, v in enumerate(out)]
    return finish(out, 0.55, 0.03, 1.4)


def magnetClang(r):  # Metall schnappt auf Horn
    out = [0.0] * int(1.2 * SR)
    add(out, bell([610, 1433, 2310, 3570], 0.16, r, 0.0008), 1)
    add(out, knock([180, 420], 0.04, r, 1), 0.7)
    return finish(reverb(out, 0.15, tail=0.15), 0.78, limit=1.6)


def tinker(r):  # Haemmerchen, Ratsche, elektrischer Funke
    out = [0.0] * int(0.5 * SR)
    add(out, bell([1720, 3110], 0.035, r, 0.0005), 0.9)
    for k in range(5):
        add(out, knock([1500 + 90 * k, 2900], 0.006, r, 0.8), 0.5, 0.12 + 0.028 * k)
    add(out, burst(0.14, r, 4800, 2600, 2, [(0, 0), (0.01, 1), (0.14, 0)]), 0.5, 0.3)
    return finish(out, 0.55, limit=1.3)


def flaskPour(r):  # Fluessigkeit gluckert in den Kolben, Tonhoehe steigt mit dem Fuellstand
    out = [0.0] * int(1.0 * SR)
    for k in range(12):
        add(out, waterdrop(r, 330 + 60 * k + r.uniform(-30, 30), 0.028), 0.8, 0.065 * k)
    add(out, bell([2350, 4120], 0.09, r, 0.001), 0.25)
    return finish(reverb(out, 0.2, tail=0.15), 0.55, limit=1.2)


def monitorPing(r):  # Bildschirm meldet sich
    out = [0.0] * int(0.8 * SR)
    for at, f in ((0, 880), (0.12, 1320), (0.24, 1760)):
        add(out, bell([f, f * 2], 0.08, r, 0.002), 0.7, at)
    return finish(out, 0.5)


def brewRise(r):  # Gebraeu kocht ueber: steigendes Heulen, Blubbern, Beben
    dur = 3.0
    out = sweep(dur, [(0, 110), (dur, 880)], [(0, 0), (0.4, 0.4), (2.8, 1), (dur, 0)], (1, 0.5, 0.4, 0.2))
    add(out, burst(dur, r, 300, 5200, 0.9, [(0, 0), (2.8, 1), (dur, 0)]), 0.8)
    add(out, bubbles(r, dur, 60, 160, 900), 0.5)
    return finish(out, 0.72, 0.02, 1.6)


def craftBoom(r):  # Explosion mit Nachhall und fallenden Scherben
    out = [0.0] * int(3.0 * SR)
    add(out, knock([38, 66, 120], 0.35, r, 0.9), 1.5)
    add(out, burst(2.0, r, 3800, 160, 0.6, [(0, 0), (0.01, 1), (0.35, 0.5), (2.0, 0)]), 1.2)
    for k in range(16):
        add(out, bell([r.uniform(2200, 5200)], 0.05, r, 0.0008), 0.2, 0.35 + 1.5 * r.random())
    return finish(reverb(out, 0.4, 0.86, tail=0.5), 0.95, limit=2.4)


def ufoFall(r):  # heulender Sturz mit stotterndem Antrieb
    dur = 5.6
    out = sweep(dur, [(0, 880), (2.4, 420), (3.0, 640), (dur, 130)], [(0, 0), (0.3, 0.8), (5.2, 1), (dur, 0)], (1, 0.45, 0.3))
    out = [v * (0.65 + 0.35 * math.sin(TAU * 9 * i / SR)) for i, v in enumerate(out)]
    add(out, burst(dur, r, 500, 2600, 0.7, [(0, 0), (1, 0.7), (5.2, 1), (dur, 0)]), 0.8)
    for k in range(9):
        add(out, knock([90, 210], 0.05, r, 0.9), 0.7, 0.4 + 0.55 * k + r.uniform(0, 0.2))
    return finish(out, 0.72, 0.03, 1.5)


def ufoCrash(r):  # Blech schlaegt in Eis ein und federt nach wie eine Frisbeescheibe
    out = [0.0] * int(3.2 * SR)
    add(out, knock([46, 88, 170, 330], 0.3, r, 1), 1.5)
    add(out, burst(1.1, r, 4200, 500, 0.7, [(0, 0), (0.01, 1), (1.1, 0)]), 1)
    for k in range(14):
        add(out, bell([r.uniform(1500, 4200)], 0.06, r, 0.0008), 0.3, 0.03 + 0.9 * r.random() ** 2)
    n = int(1.9 * SR)
    phase, twang = 0.0, []
    for i in range(n):
        t = i / n
        phase += TAU * (150 + 26 * math.sin(TAU * 11 * i / SR) * (1 - t)) / SR
        twang.append((math.sin(phase) + 0.5 * math.sin(2.7 * phase)) * math.exp(-3.2 * t) * min(1, i / 300))
    add(out, twang, 0.8, 0.25)
    return finish(reverb(out, 0.3, 0.82, tail=0.4), 0.95, limit=2.2)


def mysteryCall(r):  # mysterioese Laute, wenn der Drache naht: Borduntoene, Fluestern, Glasklaenge
    dur = 7.5
    n = int(dur * SR)
    env = [(0, 0), (1.6, 1), (5.4, 0.9), (dur, 0)]
    out = sweep(dur, [(0, 65.4), (4, 69.3), (dur, 61.7)], env, (1, 0.5, 0.35, 0.15))
    add(out, sweep(dur, [(0, 92.5), (3.5, 98), (dur, 87.3)], env, (1, 0.3)), 0.7)
    out = [v * (0.75 + 0.25 * math.sin(TAU * 0.9 * i / SR)) for i, v in enumerate(out)]
    whisper = svf(noise(n, r), wander(n, r, 0.35, 900, 3200), 5, "bp")
    add(out, mul(whisper, mul(curve(env, n), wander(n, r, 0.25, 0, 1, 2))), 1.1)
    for k, f in enumerate((622, 932, 740, 1109, 587, 880)):
        add(out, bell([f, f * 2.76], 0.55, r, 0.05, 0.006), 0.3, 0.8 + 0.95 * k)
    return finish(reverb(out, 0.6, 0.88, tail=0.9), 0.7, 0.05, 1.3)


def dragonBreathe(r):  # gewaltiger Atemzug: tief ein, grollend aus
    out = [0.0] * int(3.4 * SR)
    add(out, burst(1.3, r, 240, 720, 1.3, [(0, 0), (0.9, 1), (1.3, 0)]), 0.8)
    add(out, burst(1.9, r, 820, 170, 0.9, [(0, 0), (0.15, 1), (0.8, 0.6), (1.9, 0)]), 1.3, 1.4)
    add(out, voice(1.8, [(0, 48), (0.4, 56), (1.8, 36)], [(230, 180, 3, 1), (560, 420, 4, 0.5)], [(0, 0), (0.2, 1), (1.8, 0)], r, 0.6, 0.6, (9, 0.04), 1.8), 0.9, 1.4)
    return finish(reverb(out, 0.3, 0.84, tail=0.4), 0.8, 0.03, 1.5)


def colossus(r, base, dur, up):
    """Ruf eines riesigen Drachen: drei verstimmte Stimmen, Erdbeben darunter, langer Hall."""
    out = [0.0] * int((dur + 0.2) * SR)
    for k, part in enumerate((1, 1.49, 2.02)):
        f = base * part
        add(out, voice(dur, [(0, f * 0.8), (dur * 0.3, f * up), (dur * 0.7, f), (dur, f * 0.55)], [(360, 480, 3, 1), (820, 700, 4, 0.8), (1900, 1500, 5, 0.3)], [(0, 0), (0.15, 0.8), (dur * 0.4, 1), (dur * 0.8, 0.7), (dur, 0)], r, 0.35, 0.65, (13 + 3 * k, 0.05), 2.4), 1 / (1 + 0.6 * k), 0.04 * k)
    add(out, sweep(dur, [(0, 34), (dur, 27)], [(0, 0), (0.3, 1), (dur, 0)]), 0.7)
    add(out, burst(dur, r, 260, 1100, 0.7, [(0, 0), (dur * 0.4, 1), (dur, 0)]), 0.4)
    return finish(reverb(out, 0.5, 0.9, tail=1.4), 0.95, 0.03, 2)


def drakeColossus0(r):
    return colossus(r, 62, 3.0, 1.5)


def drakeColossus1(r):
    return colossus(r, 96, 2.5, 1.9)


def drakeColossus2(r):
    return colossus(r, 46, 3.5, 1.25)


# Kleines Orchester. Ein Instrument ist eine Wellentabelle aus Teiltoenen mit Huellkurve.


def table(partials):
    wave_ = [sum(a * math.sin(TAU * (k + 1) * i / 512) for k, a in enumerate(partials)) for i in range(512)]
    top = max(map(abs, wave_))
    return [v / top for v in wave_]


BRASS = [1, 0.85, 0.75, 0.6, 0.42, 0.3, 0.2, 0.12, 0.08]
STRINGS = [1, 0.5, 0.42, 0.26, 0.22, 0.14, 0.12, 0.08, 0.06, 0.04]
FLUTE = [1, 0.22, 0.1, 0.03]
REED = [1, 0.3, 0.75, 0.25, 0.5, 0.2, 0.3, 0.1, 0.16]
CHOIR = [1, 0.7, 0.55, 0.5, 0.12, 0.05, 0.04]
HARP = [1, 0.6, 0.3, 0.2, 0.12, 0.07]


def tone(wave_, midi, dur, attack=0.02, release=0.08, decay=0.0, detune=(1,), shake=(0, 0)):
    """Ein Ton. decay ueber 0 laesst ihn wie eine Saite ausklingen, detune legt mehrere Stimmen uebereinander."""
    n = int((dur + release) * SR)
    out = [0.0] * n
    base = 440 * 2 ** ((midi - 69) / 12) * 512 / SR
    for voice_, d in enumerate(detune):
        pos, step = 97.0 * voice_, base * d
        for i in range(n):
            t = i / SR
            level = min(1, t / attack) * min(1, (n - i) / (release * SR))
            if decay:
                level *= math.exp(-t / decay)
            pos += step * (1 + shake[1] * math.sin(TAU * shake[0] * t)) if shake[1] else step
            if pos >= 512:
                pos -= 512
            out[i] += wave_[int(pos) & 511] * level
    return mul(out, 1 / len(detune))


class Score:
    """Schleife mit genauer Laenge: Was ueber das Ende hinausklingt, beginnt wieder vorne."""

    def __init__(self, beats, tempo):
        self.beat = 60 / tempo
        self.out = [0.0] * int(beats * self.beat * SR)
        self.cache = {}

    def put(self, x, gain, at):
        n, start = len(self.out), int(at * self.beat * SR)
        out = self.out
        for i, v in enumerate(x):
            out[(start + i) % n] += v * gain

    def note(self, wave_, midi, at, beats, gain, **how):
        key = (id(wave_), midi, round(beats, 3), tuple(sorted(how.items())))
        if key not in self.cache:
            self.cache[key] = tone(wave_, midi, beats * self.beat, **how)
        self.put(self.cache[key], gain, at)

    def line(self, wave_, text, gain, start=0.0, shift=0, legato=0.92, **how):
        """Melodie als Text: 'D5:1 -:.5' heisst Ton und Laenge in Schlaegen, '-' ist eine Pause."""
        at = start
        for word in text.split():
            name, length = word.split(":")
            length = float(length)
            if name != "-":
                step = {"C": 0, "D": 2, "E": 4, "F": 5, "G": 7, "A": 9, "B": 11}[name[0]]
                step += {"#": 1, "b": -1}.get(name[1], 0)
                self.note(wave_, 12 * (int(name[-1]) + 1) + step + shift, at, length * legato, gain, **how)
            at += length

    def finish(self, rms, wet, decay):
        # Zweimal durch den Hall, damit der Nachklang vom Ende schon am Anfang liegt
        n = len(self.out)
        x = reverb(self.out + self.out, wet, decay)[n : 2 * n]
        level = math.sqrt(sum(v * v for v in x) / n) or 1
        return [math.tanh(v * rms / level / 0.85) * 0.85 for v in x]


ORGAN = [1, 0.9, 0.35, 0.75, 0.18, 0.28, 0.08, 0.42, 0.04, 0.12, 0.03, 0.14]  # Prinzipale in 8, 4, 2 2/3 und 2 Fuss
CEMBALO = [0.7, 1, 0.9, 0.75, 0.8, 0.55, 0.6, 0.4, 0.42, 0.3, 0.28, 0.2, 0.18, 0.12]


def musicRoyal(r):
    """Kroenungsmusik im Stil einer franzoesischen Ouvertuere, D-Dur: scharf punktierte Trompeten mit Trillern,
    Orgel, Cembalo, Streicher, Pauken, beim zweiten Mal mit Chor und Oberstimme."""
    s = Score(128, 84)
    trumpet, organ, cembalo = table(TRUMPET), table(ORGAN), table(CEMBALO)
    strings, choir, flute = table(STRINGS), table(CHOIR), table(FLUTE)

    def trill(main, above, beats):
        return " ".join("%s:.125 %s:.125" % (above, main) for _ in range(int(beats * 4)))

    theme = " ".join((
        "D5:1.5 E5:.25 F#5:.25 F#5:1.5 E5:.25 D5:.25",
        "E5:1.5 F#5:.25 G5:.25 E5:1 A4:1",
        "D5:1.5 C#5:.25 B4:.25 C#5:1.5 D5:.25 E5:.25",
        "D5:1.5 B4:.25 C#5:.25 D5:1 A4:1",
        "G5:1.5 F#5:.25 E5:.25 C#5:1 A5:1",
        "F#5:1.5 G5:.25 A5:.25 B5:1.5 A5:.25 G5:.25",
        "E5:1 C#5:1", trill("B4", "C#5", 1.5), "A4:.5",
        "A4:2 -:.5 A4:.5 B4:.5 C#5:.5",
        "D5:1.5 C#5:.25 D5:.25 F#5:2",
        "F#5:1 E5:.5 C#5:.5 Bb4:1.5 F#4:.5",
        "D5:1 B4:1 G#5:1.5 F#5:.25 E5:.25",
        "A5:1.5 G5:.25 F#5:.25 F#5:2",
        "B5:1.5 A5:.25 G5:.25 A5:1 D5:1",
        "G5:1 F#5:.5 E5:.5 E5:1.5 A4:.5",
        "F#5:1 G5:1", trill("E5", "F#5", 1.5), "D5:.5",
        "D5:3 -:1",
    ))
    # Generalbass: je halber Takt Basston und Akkord darueber
    D, A, Bm, Fm, G, Em, E, F = (62, 66, 69), (61, 64, 69), (59, 62, 66), (61, 66, 69), (59, 62, 67), (59, 64, 67), (59, 64, 68), (58, 61, 66)
    walk = [(38, D), (38, D), (37, A), (37, A), (35, Bm), (33, Fm), (43, G), (42, D), (40, Em), (45, A), (38, D), (43, G), (45, A), (40, E), (33, A), (45, A),
            (35, Bm), (35, Bm), (42, F), (42, F), (35, Bm), (40, E), (33, A), (38, D), (43, G), (42, D), (40, Em), (45, A), (42, D), (45, A), (38, D), (38, D)]
    low, high = knock([73, 110, 146], 0.42, r, 0.12), knock([55, 82, 110], 0.48, r, 0.12)
    cymbal = burst(1.8, r, 7400, 5000, 0.7, [(0, 0), (0.006, 1), (0.35, 0.35), (1.8, 0)])
    for turn in range(2):
        start = 64 * turn
        for k, (bass, chord) in enumerate(walk):
            at = start + 2 * k
            wide = dict(attack=0.05, release=0.3, detune=(0.998, 1, 1.002))
            s.note(organ, bass, at, 1.95, 0.42, attack=0.03, release=0.25)
            s.note(organ, bass - 12 if bass > 40 else bass, at, 1.95, 0.30, attack=0.04, release=0.25)
            for m in chord:
                s.note(organ, m, at, 1.95, 0.13, attack=0.03, release=0.25)
                s.note(strings, m, at, 1.9, 0.13, **wide)
                if turn:
                    s.note(choir, m, at, 1.95, 0.15, attack=0.16, release=0.4, detune=(0.994, 1, 1.006), shake=(5, 0.004))
            # Punktierte Baesse: lang, kurz
            s.note(strings, bass, at, 1.35, 0.36, attack=0.02, release=0.12, detune=(0.997, 1.003))
            s.note(strings, bass + (7 if k % 2 else 12), at + 1.75, 0.22, 0.30, attack=0.01, release=0.06, detune=(0.997, 1.003))
            # Cembalo bricht den Akkord nach oben
            for j, m in enumerate((bass + 12,) + chord + (chord[0] + 12, chord[1] + 12)):
                s.note(cembalo, m, at + 0.045 * j, 1.2, 0.10, attack=0.002, decay=0.55, release=0.1)
            for j in range(4):
                s.note(cembalo, chord[(j + k) % 3] + 12, at + 0.5 + 0.375 * j, 0.4, 0.075, attack=0.002, decay=0.3, release=0.08)
            drum = low if bass in (38, 42, 35, 43) else high
            s.put(drum, 0.62 if k % 2 == 0 else 0.38, at)
            s.put(drum, 0.30, at + 1.75)
            if k % 16 in (14, 15):  # Wirbel zur Kadenz
                for j in range(8):
                    s.put(high if k % 16 == 14 else low, 0.10 + 0.035 * j, at + 1 + j * 0.125)
        s.put(cymbal, 0.30, start)
        s.put(cymbal, 0.20, start + 32)
        ring = dict(attack=0.018, release=0.09, detune=(0.998, 1, 1.002), shake=(5.2, 0.003))
        s.line(trumpet, theme, 0.62 if turn else 0.54, start, legato=0.86, **ring)
        s.line(strings, theme, 0.26, start, legato=0.95, attack=0.03, release=0.12, detune=(0.996, 1.004))
        if turn:
            s.line(flute, theme, 0.20, start, 12, attack=0.03, release=0.1, shake=(5.4, 0.004))
            descant = "A5:4 A5:4 B5:2 A5:2 G5:2 F#5:2 B5:2 C#6:2 D6:2 D6:2 C#6:2 B5:2 C#6:4 D6:4 C#6:4 D6:2 E6:2 E6:2 D6:2 D6:2 D6:2 B5:2 C#6:2 D6:2 C#6:2 D6:3 -:1"
            s.line(trumpet, descant, 0.22, start, **ring)
    return s.finish(0.19, 0.40, 0.88)


def pluck(midi, dur, r, bright=0.5, slide=0.0, shake=0.0):
    """Gezupfte Stahlsaite nach Karplus und Strong. slide = Halbtoene, aus denen der Ton herangezogen wird."""
    f = 440 * 2 ** ((midi - 69) / 12)
    n = int(dur * SR) + int(0.05 * SR)
    period = SR / f - (0.5 - 0.3 * bright)  # das Filter in der Schleife verzoegert selbst um diesen Bruchteil
    size = int(period)
    line = [r.uniform(-1, 1) for _ in range(size + 1)]
    for _ in range(1 if bright > 0.6 else 3):  # weicher Daumen oder harter Fingernagel
        line = [0.5 * (line[i] + line[i - 1]) for i in range(size + 1)]
    pick = max(1, int(size * 0.18))  # Anschlag nahe am Steg nimmt Obertoene weg
    line = [line[i] - 0.7 * line[i - pick] for i in range(size + 1)]
    keep = 0.5 ** (period / SR / (1.9 if midi < 55 else 1.25))
    raw_, at, last = [0.0] * n, 0, 0.0
    part = period - size
    for i in range(n):
        value = line[at]
        raw_[i] = value
        mixed = keep * ((0.5 + 0.3 * bright) * value + (0.5 - 0.3 * bright) * last)
        last = value
        line[at] = mixed
        at = (at + 1) % (size + (1 if (i * part) % 1 > 1 - part else 0) or 1)
        if at >= len(line):
            at = 0
    out, pos = [0.0] * n, 0.0
    for i in range(n):
        t = i / SR
        bend = -slide * max(0.0, 1 - t / 0.11) + shake * min(1, max(0, t - 0.35) * 2) * math.sin(TAU * 5.1 * t)
        k = int(pos)
        if k + 1 >= n:
            break
        out[i] = (raw_[k] + (raw_[k + 1] - raw_[k]) * (pos - k)) * min(1, (n - i) / (0.05 * SR))
        pos += 2 ** (bend / 12)
    top = max(map(abs, out)) or 1
    return [v / top for v in out]


def musicWestern(r):
    """Einsame Westerngitarre auf dem Schrottplatz, a-Moll, langsam: gezupfte Begleitung, darueber eine klagende
    Melodie mit angezogenen Toenen, dazu ein tiefer Bass und leiser Wind."""
    s = Score(64, 66)
    cache = {}

    def play(midi, at, beats, gain, bright, slide=0.0, shake=0.0):
        key = (midi, beats, bright, slide, shake)
        if key not in cache:
            cache[key] = pluck(midi, beats * s.beat, r, bright, slide, shake)
        # Von Hand gespielt sitzt kein Ton genau auf dem Schlag
        s.put(cache[key], gain * r.uniform(0.86, 1.08), at + r.uniform(0, 0.022))

    Am, F, E, C, G, Dm = (57, 60, 64), (57, 60, 65), (56, 59, 64), (55, 60, 64), (55, 59, 62), (57, 62, 65)
    bars = [(45, Am), (43, Am), (41, F), (40, E), (45, Am), (48, C), (43, G), (40, E), (41, F), (48, C), (50, Dm), (45, Am), (41, F), (50, Dm), (40, E), (45, Am)]
    for bar, (bass, chord) in enumerate(bars):
        at = bar * 4
        play(bass, at, 3.6, 0.62, 0.35)
        play(bass + 7 if bass < 48 else bass - 5, at + 2, 1.9, 0.42, 0.35)
        for k, m in enumerate((0, 1, 2, 1, 2, 1)):
            play(chord[m] + (12 if k == 2 and bar % 2 else 0), at + (0.5, 1, 1.5, 2.5, 3, 3.5)[k], 1.6, (0.27, 0.24, 0.30, 0.24, 0.27, 0.20)[k], 0.45)
        if bar in (3, 7, 14):  # langsam durchgestrichener Akkord
            for k, m in enumerate((bass, *chord, chord[0] + 12)):
                play(m, at + 3 + 0.07 * k, 1.4, 0.22, 0.4)
    song = (
        "-:1 E5:1.5 D5:.5 C5:1 B4:.5 C5:.5 A4:2.5 -:.5 -:.5 A4:.5 C5:1 F5:1.5 E5:.5 D5:.5 C5:.5 B4:2.5 -:.5 "
        "-:1 E5:1 A5:1.5 G5:.5 G5:.5 E5:2.5 -:1 -:.5 D5:.5 D5:.5 E5:.5 D5:1 B4:1 G#4:3 -:1 "
        "-:.5 C5:.5 A5:1.5 G5:.5 F5:1 E5:1 G5:.5 E5:1.5 -:1 F5:1 E5:.5 D5:1 C5:.5 D5:1 C5:.5 B4:.5 A4:2 -:1 "
        "-:1 A4:.5 C5:.5 F5:1 E5:1 D5:1.5 C5:.5 A4:1 F4:1 E4:.5 G#4:.5 B4:1 D5:1 C5:.5 B4:.5 A4:3 -:1"
    )
    at = 0.0
    for word in song.split():
        name, length = word.split(":")
        length = float(length)
        if name != "-":
            step = {"C": 0, "D": 2, "E": 4, "F": 5, "G": 7, "A": 9, "B": 11}[name[0]] + (1 if name[1] == "#" else 0)
            midi = 12 * (int(name[-1]) + 1) + step
            long_ = length >= 1.5
            play(midi, at, max(1.2, length * 1.25), 0.74 if long_ else 0.62, 0.72, 1.0 if long_ else 0.0, 0.16 if length >= 1 else 0.0)
            if long_:
                play(midi - 12, at + 0.03, length, 0.16, 0.5)
        at += length
    n = len(s.out)
    wind = svf(noise(n, r), curve([(0, 420), (n / SR * 0.3, 760), (n / SR * 0.6, 380), (n / SR * 0.8, 620), (n / SR, 420)], n), 2.2, "bp")
    level = max(map(abs, wind)) or 1
    fade = int(2 * SR)
    for i, v in enumerate(wind):
        s.out[i] += v / level * 0.05 * min(1, i / fade, (n - i) / fade)
    return s.finish(0.135, 0.34, 0.86)


def musicEpic(r):
    """Wurf und Drachenflug, d-Moll: treibende Streicher, grosse Trommeln, Chor und Hoerner."""
    s = Score(64, 138)
    brass, strings, choir = table(BRASS), table(STRINGS), table(CHOIR)
    roots = [38, 34, 41, 36, 38, 34, 43, 45]
    thirds = [(0, 3, 7), (0, 4, 7), (0, 4, 7), (0, 4, 7), (0, 3, 7), (0, 4, 7), (0, 3, 7), (0, 4, 7)]
    low, mid = knock([41, 62, 96], 0.3, r, 0.4), knock([82, 131, 240], 0.12, r, 0.5)
    hat = burst(0.09, r, 6000, 4200, 0.8, [(0, 0), (0.004, 1), (0.09, 0)])
    for bar in range(16):
        root, triad = roots[bar % 8], thirds[bar % 8]
        for k in range(16):
            step = (0, 12, 7, 12, triad[1] + 12, 12, 7, 12)[k % 8]
            s.note(strings, root + 12 + step, bar * 4 + k * 0.25, 0.2, 0.3 if k % 4 == 0 else 0.2, attack=0.008, release=0.05, detune=(0.997, 1.003))
        s.note(strings, root - (12 if root > 39 else 0), bar * 4, 3.8, 0.42, attack=0.03, release=0.2, detune=(0.995, 1.005))
        for m in triad:
            s.note(choir, root + 24 + m, bar * 4, 3.9, 0.17, attack=0.25, release=0.4, detune=(0.994, 1, 1.006), shake=(5, 0.004))
        for at in (0, 1.5, 2.5, 3):
            s.put(low, 0.75 if at == 0 else 0.5, bar * 4 + at)
        for at in (0.75, 1, 2, 3.25, 3.5, 3.75):
            s.put(mid, 0.28, bar * 4 + at)
        for k in range(8):
            s.put(hat, 0.08, bar * 4 + k * 0.5)
    theme = (
        "D4:3 A4:1 Bb4:2 A4:1 G4:1 A4:3 F4:1 G4:4 "
        "D4:2 F4:1 A4:1 D5:3 C5:1 Bb4:2 G4:1 Bb4:1 A4:4"
    )
    s.line(brass, theme, 0.46, shift=0, attack=0.05, release=0.15, detune=(0.997, 1.003))
    s.line(brass, theme, 0.42, 32, attack=0.05, release=0.15, detune=(0.997, 1.003))
    s.line(brass, theme, 0.3, 32, 12, attack=0.05, release=0.15, detune=(0.997, 1.003))
    s.line(choir, theme, 0.3, 32, 12, attack=0.12, release=0.3, detune=(0.995, 1.005), shake=(5, 0.005))
    return s.finish(0.2, 0.34, 0.86)


def musicPirate(r):
    """Tanz an Deck, e-Moll im Sechsachteltakt: Ziehharmonika, Fiedel, Stampfen und Tamburin."""
    s = Score(96, 372)  # ein Schlag ist ein Achtel, 16 Takte zu 6
    reed, fiddle, bass = table(REED), table(STRINGS), table(FLUTE)
    first = "E4:2 G4:1 B4:2 A4:1 G4:1 A4:1 G4:1 F#4:2 D4:1 E4:2 G4:1 B4:2 C5:1 B4:3 -:2 B4:1 "
    turn = "C5:2 B4:1 A4:2 G4:1 F#4:1 G4:1 A4:1 B4:2 G4:1 A4:2 F#4:1 D#4:2 F#4:1 E4:3 -:3 "
    high = "E5:2 E5:1 D5:1 E5:1 D5:1 B4:2 G4:1 B4:3 C5:2 C5:1 B4:1 C5:1 B4:1 A4:2 F#4:1 D4:3 "
    close = "G4:2 A4:1 B4:2 D5:1 C5:1 B4:1 A4:1 G4:2 E4:1 F#4:2 G4:1 A4:1 F#4:1 D#4:1 E4:3 E4:3 "
    air_ = first + turn + high + close
    s.line(reed, air_, 0.42, legato=0.8, attack=0.02, release=0.05, detune=(0.994, 1.006), shake=(6, 0.003))
    s.line(fiddle, air_, 0.26, shift=12, legato=0.85, attack=0.025, release=0.06, shake=(6.5, 0.006))
    chords = [(40, 0, 3, 7), (38, 0, 4, 7), (40, 0, 3, 7), (35, 0, 4, 7), (45, 0, 3, 7), (43, 0, 4, 7), (47, 0, 4, 7), (40, 0, 3, 7)]
    chords += [(40, 0, 3, 7), (43, 0, 4, 7), (45, 0, 3, 7), (38, 0, 4, 7), (43, 0, 4, 7), (45, 0, 3, 7), (47, 0, 4, 7), (40, 0, 3, 7)]
    stomp, clap = knock([70, 128], 0.07, r, 0.5), knock([420, 910], 0.025, r, 1)
    ring = [a + 0.5 * b for a, b in zip(burst(0.16, r, 7800, 6800, 3, [(0, 0), (0.005, 1), (0.16, 0)]), noise(int(0.16 * SR), r))]
    ring = svf(ring, 6200, 0.8, "hp")
    for bar, (root, *steps) in enumerate(chords):
        at = bar * 6
        s.note(bass, root, at, 2, 0.6, attack=0.01, decay=0.4)
        s.note(bass, root + 7 if root < 42 else root - 5, at + 3, 2, 0.5, attack=0.01, decay=0.4)
        for k in (2, 5):
            for m in steps:
                s.note(reed, root + 12 + m, at + k, 0.7, 0.13, attack=0.01, release=0.04, detune=(0.995, 1.005))
        s.put(stomp, 0.8, at)
        s.put(stomp, 0.55, at + 3)
        s.put(clap, 0.3, at + 3)
        for k in range(6):
            s.put(ring, 0.16 if k % 3 == 0 else 0.08, at + k)
    return s.finish(0.16, 0.18, 0.76)


def inventorDance(r):  # verrueckter Tanz des Erfinders, 6 s
    s = Score(20, 200)
    reed, harp = table(REED), table(HARP)
    s.line(reed, "C5:.5 E5:.5 G5:.5 E5:.5 F#5:.5 D#5:.5 C5:1 " * 5, 0.4, legato=0.6, attack=0.008, release=0.03, detune=(0.99, 1.01))
    for k in range(20):
        s.note(harp, (36, 43, 42, 43)[k % 4], k, 0.8, 0.7, attack=0.003, decay=0.2)
        s.put(knock([900 + 200 * (k % 3), 2100], 0.015, r, 1), 0.35, k + 0.5)
        s.put(knock([90, 170], 0.05, r, 0.4), 0.6, k)
    out = s.out
    add(out, bubbles(r, 5.8, 50, 300, 1500), 0.12)
    return finish(reverb(out, 0.2, tail=0.2), 0.62, 0.02, 1.4)


def diamondTheme(r):  # majestaetischer Klang, wenn der Diamant erscheint, 10 s
    s = Score(24, 132)
    brass, strings, choir, harp = table(BRASS), table(STRINGS), table(CHOIR), table(HARP)
    how = dict(attack=0.12, release=0.5, detune=(0.995, 1, 1.005))
    for at, length, chord in ((0, 4, (41, 48, 53, 57)), (4, 4, (43, 50, 55, 59)), (8, 13, (36, 48, 55, 60, 64, 67))):
        for m in chord:
            s.note(strings, m, at, length - 0.2, 0.3, **how)
            s.note(choir, m + 12, at, length - 0.2, 0.24, shake=(5, 0.004), **how)
        s.put(knock([49, 74, 110], 0.4, r, 0.2), 0.9, at)
    s.line(brass, "F4:1.5 A4:.5 C5:2 G4:1.5 B4:.5 D5:2 E5:3 D5:.5 E5:.5 G5:7", 0.5, attack=0.05, release=0.3, detune=(0.997, 1.003))
    for k in range(30):
        s.note(harp, (72, 76, 79, 84, 88, 91, 96)[k % 7] if k > 9 else (65, 69, 72, 77, 81)[k % 5], 0.4 * k + (4 if k > 9 else 0), 1, 0.14, attack=0.003, decay=0.6, release=0.4)
    out = s.out
    n = len(out)
    out = mul(out, curve([(0, 1), (n / SR - 2.6, 1), (n / SR, 0)], n))
    return finish(reverb(out, 0.45, 0.88, tail=0.8), 0.9, 0.02, 1.6)


def rodSnap(r):  # die Angel bricht: Fasern knacken einzeln, dann der trockene Bruch, zwei Stuecke klappern nach
    out = [0.0] * int(1.25 * SR)
    for k in range(6):
        add(out, knock([1500 + 170 * k, 2700], 0.005, r, 0.9), 0.25 + 0.07 * k, 0.028 * k + r.uniform(0, 0.01))
    add(out, knock([235, 610, 1380, 2900], 0.028, r, 1.3), 1.3, 0.2)
    add(out, burst(0.09, r, 4200, 1300, 0.7, [(0, 0), (0.002, 1), (0.09, 0)]), 1.1, 0.2)
    for at, f in ((0.62, 760), (0.74, 910), (0.93, 690)):
        add(out, knock([f, f * 2.4], 0.022, r, 0.4), 0.3, at)
    return finish(reverb(out, 0.16, tail=0.2), 0.8, limit=1.5)


def luteRiff(r):  # der Frosch zupft eine kleine Weise in D-Dur, passend zur Burgmusik
    out = [0.0] * int(3.6 * SR)
    tune = ((0, 50), (0, 62), (0.25, 66), (0.5, 69), (0.75, 74), (1.0, 73), (1.25, 69), (1.5, 57), (1.5, 71), (1.75, 67),
            (2.0, 69), (2.25, 66), (2.5, 50), (2.5, 62), (2.54, 66), (2.58, 69), (2.62, 74))
    for at, midi in tune:
        add(out, pluck(midi, 1.0, r, 0.35), 0.55 if midi < 60 else 0.8, at)
    return finish(reverb(out, 0.28, tail=0.3), 0.62, 0.05, 1.2)


def frogSing(r):  # tiefes, gemuetliches Quaken in zwei Silben
    out = [0.0] * int(0.95 * SR)
    for at, f, gain in ((0, 118, 0.8), (0.3, 147, 1)):
        add(out, voice(0.34, [(0, f), (0.12, f * 1.24), (0.34, f)], [(420, 780, 4, 1), (1250, 1500, 5, 0.6), (2500, 2600, 6, 0.2)], [(0, 0), (0.03, 1), (0.22, 0.8), (0.34, 0)], r, 0.12, 0.5, (38, 0.05), 1.8), gain, at)
    return finish(reverb(out, 0.2, tail=0.2), 0.6, limit=1.4)


def anvilHit(r):  # Schmiedehammer: harter Schlag, heller Amboss klingt nach
    out = [0.0] * int(1.0 * SR)
    add(out, knock([310, 890, 2150], 0.02, r, 1.1), 0.8)
    add(out, bell([1174, 2790, 4310, 6020], 0.17, r, 0.0005, 0.002), 0.75)
    return finish(reverb(out, 0.2, tail=0.2), 0.6, limit=1.3)


def snailHide(r):  # die Schnecke zieht sich zurueck: feuchtes Schlupfen, das Burgtor klappt zu
    out = [0.0] * int(0.95 * SR)
    add(out, burst(0.4, r, 1500, 320, 2.5, [(0, 0), (0.06, 1), (0.4, 0)]), 0.8)
    for k in range(5):
        add(out, waterdrop(r, 620 - 70 * k, 0.022), 0.4, 0.05 * k)
    add(out, knock([140, 330, 720], 0.035, r, 0.6), 0.9, 0.42)
    return finish(reverb(out, 0.2, tail=0.2), 0.6, limit=1.3)


TALE_SOUNDS = [
    reactorHiss, ravenCroak, magpieCry, inuitAgony0, inuitAgony1, inuitAgony2, dashRush, domeSlide, trollGrunt, trollDrool,
    trollRoar, trollStep, trollCrash, trollBonk, slimeSizzle, turtleSqueak, shieldBlock, magicDeflect, magnetHum,
    magnetClang, tinker, flaskPour, monitorPing, brewRise, craftBoom, ufoFall, ufoCrash, mysteryCall, dragonBreathe,
    drakeColossus0, drakeColossus1, drakeColossus2, musicRoyal, musicEpic, musicPirate, inventorDance, diamondTheme,
    rodSnap, luteRiff, frogSing, anvilHit, snailHide,
]  # fmt: skip


# ---------------------------------------------------------------- Zellflug: Kriegsmusik, Trompeten, Explosionen, Brand

TRUMPET = [1, 0.95, 0.9, 0.78, 0.62, 0.5, 0.36, 0.27, 0.19, 0.13, 0.09, 0.06]


def snare(r, dur=0.16):
    x = burst(dur, r, 2600, 1700, 0.6, [(0, 0), (0.002, 1), (0.05, 0.4), (dur, 0)])
    return add(x, knock([185, 330], 0.03, r, 0.6), 0.6)


def musicWar(r):
    """Der Koenig zaubert die Figur in die Zelle, d-phrygisch: Kriegstrommeln ab dem ersten Schlag, tiefes Blech, Marschtrommel."""
    s = Score(32, 126)
    brass, strings, choir = table(BRASS), table(STRINGS), table(CHOIR)
    war, tom, side = knock([44, 67, 101], 0.34, r, 0.7), knock([88, 139, 220], 0.13, r, 0.7), snare(r)
    hard = dict(attack=0.018, release=0.09, detune=(0.994, 1, 1.006))
    roots = [38, 38, 39, 38, 38, 41, 39, 38]
    for bar, root in enumerate(roots):
        at = bar * 4
        for beat, power in ((0, 1.25), (0.75, 0.7), (1.5, 0.95), (2, 1.1), (2.75, 0.7), (3, 0.9), (3.5, 0.9)):
            s.put(war, power, at + beat)
        for k in range(16):
            if k % 4 != 0:
                s.put(tom, 0.3 if k % 2 else 0.42, at + k * 0.25)
            s.put(side, (0.34 if k % 4 == 0 else 0.15) + (0.03 * k if bar % 4 == 3 else 0), at + k * 0.25)
            step = (0, 0, 7, 0, 12, 0, 7, 1)[k % 8]
            s.note(strings, root + step, at + k * 0.25, 0.2, 0.34, attack=0.006, release=0.04, detune=(0.996, 1.004))
        # Blechstoesse im Rhythmus der Trommeln, die Quinte darueber, am Taktende die drohende kleine Sekunde
        for beat, length in ((0, 0.6), (1.5, 0.35), (2, 0.8)):
            for m, g in ((0, 0.55), (7, 0.4), (12, 0.42)):
                s.note(brass, root + m, at + beat, length, g, **hard)
        for m in (24, 27, 31):
            s.note(choir, root + m, at, 3.8, 0.15, attack=0.12, release=0.3, detune=(0.993, 1, 1.007))
    call = "D4:1 D4:.5 D4:.5 A4:1.5 Bb4:.5 A4:2 -:2 D4:1 D4:.5 D4:.5 Bb4:1.5 C5:.5 D5:3 -:1 "
    call += "D5:1 C5:.5 Bb4:.5 A4:2 G4:1 F4:.5 G4:.5 A4:2 Eb4:2 Eb4:1 F4:1 D4:3 -:1"
    s.line(brass, call, 0.6, attack=0.025, release=0.1, detune=(0.996, 1.004))
    s.line(brass, call, 0.36, shift=-12, attack=0.025, release=0.1, detune=(0.995, 1.005))
    return s.finish(0.23, 0.3, 0.84)


def musicTrumpets(r):
    """Flug der Zelle durch das Universum, D-Dur mit Ausweichung nach B: schnelle Trompeten ueber treibenden Trommeln, Blechstoessen und Streichern."""
    s = Score(64, 158)
    trumpet, brass, strings, choir = table(TRUMPET), table(BRASS), table(STRINGS), table(CHOIR)
    tom, crack = knock([92, 146, 233], 0.11, r, 0.6), burst(0.12, r, 3400, 1500, 0.6, [(0, 0), (0.001, 1), (0.12, 0)])
    rise = burst(1.4, r, 500, 6200, 1.4, [(0, 0), (1.35, 1), (1.4, 0)])
    drum, side = knock([46, 69, 104], 0.3, r, 0.6), snare(r, 0.13)
    shine = burst(1.7, r, 7600, 5200, 0.7, [(0, 0), (0.004, 1), (0.3, 0.4), (1.7, 0)])
    chords = [(38, 4, 7), (38, 4, 7), (34, 4, 7), (36, 4, 7), (38, 4, 7), (43, 4, 7), (34, 4, 7), (45, 4, 7)]
    chords += [(43, 4, 7), (45, 4, 7), (42, 3, 7), (47, 3, 7), (43, 4, 7), (34, 4, 7), (36, 4, 7), (38, 4, 7)]
    for bar, (root, third, fifth) in enumerate(chords):
        at = bar * 4
        for k in range(16):
            step = (0, 12, fifth, 12, third + 12, 12, fifth, 12)[k % 8]
            s.note(strings, root + 12 + step, at + k * 0.25, 0.21, 0.36 if k % 4 == 0 else 0.23, attack=0.005, release=0.05, detune=(0.997, 1.003))
        for m, g in ((0, 0.4), (fifth, 0.24), (12, 0.26), (12 + third, 0.2)):
            s.note(brass, root + m, at, 3.7, g, attack=0.05, release=0.25, detune=(0.996, 1.004))
        for m in (12, 12 + third, 12 + fifth):
            s.note(choir, root + 12 + m, at, 3.9, 0.12, attack=0.25, release=0.4, detune=(0.994, 1, 1.006), shake=(5, 0.004))
        for beat, power in ((0, 1.25), (0.75, 0.6), (1.5, 0.85), (2, 1.05), (2.75, 0.6), (3.25, 0.7), (3.5, 0.9)):
            s.put(drum, power, at + beat)
        for k in range(16):  # rollende Toms, am Ende jeder vierten Zeile ein Wirbel
            if k % 4 or bar % 4 == 3:
                s.put(tom, (0.22 if k % 2 else 0.34) + (0.03 * k if bar % 4 == 3 else 0), at + k * 0.25)
        for beat in (1, 3):
            s.put(crack, 0.55, at + beat)
        for beat, length in ((0, 0.35), (0.75, 0.2), (1.5, 0.35), (2.5, 0.2), (3, 0.5)):  # Blechstoesse gegen den Takt
            for m, g in ((12, 0.4), (12 + fifth, 0.3), (24, 0.26)):
                s.note(brass, root + m, at + beat, length, g, attack=0.01, release=0.07, detune=(0.995, 1, 1.005))
        if bar % 4 == 3:
            s.put(rise, 0.3, at + 0.3)
        for k in range(8):
            s.put(side, (0.2 if k % 2 else 0.3) + (0.035 * k if bar % 8 == 7 else 0), at + k * 0.5)
        if bar % 4 == 0:
            s.put(shine, 0.34, at)
    # Fanfare aus Triolen, dann die weite Melodie. Zweite Stimme eine Terz oder Quarte tiefer
    first = (
        "D5:.33 D5:.33 D5:.34 D5:1 A4:.5 D5:.5 F#5:1 A5:3 F#5:1 F5:1.5 D5:.5 Bb4:1 D5:1 E5:1.5 G5:.5 E5:2 "
        "F#5:.33 F#5:.33 F#5:.34 F#5:1 D5:.5 F#5:.5 A5:1 B5:2 A5:1 G5:1 F5:1.5 Bb5:.5 A5:1 F5:1 E5:3 -:1 "
        "D5:1.5 E5:.5 G5:1 B5:1 A5:2.5 G5:.5 E5:1 F#5:1.5 E5:.5 C#5:1 F#5:1 D5:3 F#5:1 "
        "G5:1 G5:.5 A5:.5 B5:1 G5:1 Bb5:2 A5:.5 G5:.5 F5:1 G5:1 E5:1 G5:1 C6:1 A5:4"
    )
    second = (
        "A4:.33 A4:.33 A4:.34 A4:1 F#4:.5 A4:.5 D5:1 F#5:3 D5:1 D5:1.5 Bb4:.5 F4:1 Bb4:1 C5:1.5 E5:.5 C5:2 "
        "D5:.33 D5:.33 D5:.34 D5:1 A4:.5 D5:.5 F#5:1 G5:2 F#5:1 D5:1 D5:1.5 F5:.5 F5:1 D5:1 C#5:3 -:1 "
        "B4:1.5 C5:.5 D5:1 G5:1 E5:2.5 E5:.5 C#5:1 C#5:1.5 C#5:.5 A4:1 C#5:1 B4:3 D5:1 "
        "D5:1 D5:.5 F#5:.5 G5:1 D5:1 F5:2 F5:.5 D5:.5 D5:1 E5:1 C5:1 E5:1 G5:1 F#5:4"
    )
    ring = dict(attack=0.02, release=0.1, detune=(0.9975, 1, 1.0025), shake=(5.4, 0.0035))
    s.line(trumpet, first, 0.78, **ring)
    s.line(trumpet, second, 0.5, **ring)
    s.line(brass, first, 0.3, shift=-12, attack=0.04, release=0.12, detune=(0.997, 1.003))
    return s.finish(0.25, 0.26, 0.82)


def cell_boom(r, base, dark):
    """Gewaltiger Aufprall: Knall, abtauchender Subbass, zweite Druckwelle, langes Grollen, Truemmer und singendes Eis."""
    out = [0.0] * int(4.4 * SR)
    add(out, burst(0.09, r, 6400, 1500, 0.5, [(0, 0), (0.001, 1), (0.09, 0)]), 2.0)
    add(out, knock([base, base * 1.72, base * 3.1, base * 5.3], 0.4, r, 1.2), 1.9, 0.004)
    n, phase, sub = int(2.6 * SR), 0.0, []
    for i in range(n):  # Subbass faellt von gut 130 auf 27 Hz
        t = i / SR
        phase += TAU * (27 + 2.4 * base * math.exp(-7 * t)) / SR
        sub.append(math.tanh(2.2 * math.sin(phase)) * min(1, t * 300) * math.exp(-1.5 * t))
    add(out, sub, 1.7)
    add(out, burst(3.6, r, 3600 * dark, 90, 0.55, [(0, 0), (0.012, 1), (0.3, 0.6), (1.4, 0.25), (3.6, 0)]), 1.7)
    add(out, burst(1.6, r, 1300 * dark, 120, 0.6, [(0, 0), (0.05, 1), (0.4, 0.4), (1.6, 0)]), 1.2, 0.24)
    add(out, knock([base * 0.8, base * 1.9], 0.4, r, 0.4), 1.1, 0.24)
    m = int(3.8 * SR)
    add(out, mul(svf(noise(m, r), 85, 0.8), curve([(0, 0), (0.05, 1), (1.0, 0.6), (3.8, 0)], m)), 3.4, 0.03)
    for k in range(34):
        at = 0.14 + 2.6 * r.random() ** 1.5
        add(out, burst(0.035, r, 3600, 1200, 0.9, [(0, 1), (0.035, 0)]), 0.6 * (1 - at / 3.4), at)
    for k in range(14):
        add(out, bell([r.uniform(1500, 4700)], 0.09, r, 0.0008), 0.17, 0.1 + 1.9 * r.random())
    return finish(reverb(out, 0.4, 0.88, tail=0.5), 0.96, 0.04, 3.0)


def cellBoom0(r):
    return cell_boom(r, 42, 1.0)


def cellBoom1(r):
    return cell_boom(r, 36, 0.8)


def cellBoom2(r):
    return cell_boom(r, 49, 1.25)


def cellBurn(r):
    """Die Zelle brennt: fauchende Flammen im Fahrtwind mit dichtem Knistern, nahtlose Schleife von 5 s."""
    n, over = int(5 * SR), int(0.6 * SR)
    m = n + over
    flame = mul(svf(noise(m, r), wander(m, r, 0.18, 260, 760), 0.6), wander(m, r, 0.11, 0.45, 1.25))
    hiss = mul(svf(noise(m, r), 2600, 0.6, "bp"), wander(m, r, 0.25, 0.3, 1))
    low = svf(noise(m, r), 120, 0.8)
    x = [1.7 * a + 0.5 * b + 1.6 * c for a, b, c in zip(flame, hiss, low)]
    add(x, grains(m, r, 95, 900, 5200, (0.0006, 0.004)), 1.5)
    for _ in range(26):
        add(x, burst(0.05, r, 1900, 700, 0.8, [(0, 0), (0.002, 1), (0.05, 0)]), r.uniform(0.4, 1.1), r.uniform(0, m / SR - 0.06))
    out = x[:n]
    for i in range(over):  # das ueberzaehlige Ende in den Anfang blenden
        a = i / over * math.pi / 2
        out[i] = x[i] * math.sin(a) + x[n + i] * math.cos(a)
    level = math.sqrt(sum(v * v for v in out) / n)
    out = [math.tanh(v * 0.2 / level / 0.8) * 0.8 for v in out]
    mean = sum(out) / n
    return [v - mean for v in out]


CELL_SOUNDS = [musicWar, musicTrumpets, cellBoom0, cellBoom1, cellBoom2, cellBurn]


# ---------------------------------------------------------------- Bergung auf dem Autoplaneten (KI-PLAN3)


def craneMotor(r):
    """Kranwinde: tiefer Diesel, darueber das Singen der Seiltrommel. Nahtlose Schleife von 3 s, alle Toene in ganzen Hertz-Dritteln."""
    n, over = int(3 * SR), int(0.4 * SR)
    m = n + over
    rough = svf(noise(m, r), 190, 0.7)
    x = []
    for i in range(m):
        t = i / SR
        beat = 0.62 + 0.38 * max(0.0, math.sin(TAU * 13 * t)) ** 2
        diesel = math.tanh(1.7 * (math.sin(TAU * 39 * t) + 0.6 * math.sin(TAU * 78 * t + 0.7) + 0.35 * math.sin(TAU * 117 * t)))
        whine = math.sin(TAU * 312 * t + 0.9 * math.sin(TAU * 3 * t)) + 0.4 * math.sin(TAU * 624 * t)
        x.append(0.5 * diesel * beat + 0.10 * whine + 1.4 * rough[i])
    for k in range(12):  # Klacken der Trommel
        add(x, bell([900 + 60 * (k % 3)], 0.03, r, 0.0008), 0.16, 0.25 * k)
    out = x[:n]
    for i in range(over):
        a = i / over * math.pi / 2
        out[i] = x[i] * math.sin(a) + x[n + i] * math.cos(a)
    mean = sum(out) / n
    top = max(abs(v) for v in out)
    return [(v - mean) * 0.72 / top for v in out]


def hookShot(r):
    """Abschlepphaken: Pressluft knallt, das Seil surrt hinterher, der Haken schlaegt in den Ring."""
    out = [0.0] * int(1.5 * SR)
    add(out, burst(0.09, r, 3800, 700, 0.6, [(0, 0), (0.001, 1), (0.09, 0)]), 1.4)
    add(out, knock([92, 158, 240], 0.16, r, 0.6), 1.2, 0.002)
    n = int(0.42 * SR)
    whirr = svf(noise(n, r), curve([(0, 700), (0.35, 2300), (0.42, 2500)], n), 2.2, "bp")
    add(out, mul(whirr, curve([(0, 0), (0.04, 1), (0.34, 0.7), (0.42, 0)], n)), 1.1, 0.03)
    add(out, bell([610, 1327, 2210, 3480], 0.55, r, 0.001), 0.7, 0.36)
    add(out, knock([210, 395], 0.09, r, 0.8), 0.9, 0.36)
    return finish(reverb(out, 0.2, 0.7, tail=0.2), 0.9, 0.02, 1.7)


def doorRip(r):
    """Die Zellentuer reisst auf: gequaeltes Metall, brechendes Eis, dann ein harter Schlag."""
    out = [0.0] * int(2.1 * SR)
    n, phase = int(0.8 * SR), 0.0
    pitch, scream = wander(n, r, 0.05, 230, 430), []
    for i in range(n):
        phase += TAU * pitch[i] * (1 + 0.5 * i / n) / SR
        scream.append(math.tanh(2.4 * (math.sin(phase) + 0.6 * math.sin(2.76 * phase) + 0.3 * math.sin(5.4 * phase))))
    add(out, mul(scream, curve([(0, 0), (0.12, 0.5), (0.6, 1), (0.8, 0)], n)), 0.42)
    for k in range(34):
        at = 0.25 + 1.1 * r.random()
        add(out, bell([r.uniform(1700, 5200)], 0.07, r, 0.0006), 0.2, at)
        add(out, burst(0.02, r, 5200, 1900, 0.9, [(0, 1), (0.02, 0)]), 0.3, at)
    add(out, knock([68, 121, 203], 0.24, r, 0.9), 1.6, 0.74)
    add(out, bell([288, 501, 830, 1390], 0.8, r, 0.001), 0.6, 0.74)
    return finish(reverb(out, 0.25, 0.75, tail=0.25), 0.92, 0.02, 2.2)


def headBonk(r):
    """Kopflandung: hohler Schlag, Blech scheppert nach, dazu ein federnder Nachklang."""
    out = [0.0] * int(1.2 * SR)
    add(out, knock([148, 262, 455], 0.13, r, 0.5), 1.6)
    add(out, burst(0.16, r, 900, 240, 0.7, [(0, 0), (0.004, 1), (0.16, 0)]), 0.9)
    add(out, bell([740, 1190, 1985], 0.32, r, 0.001), 0.34, 0.01)
    n, phase, spring = int(0.75 * SR), 0.0, []
    for i in range(n):
        t = i / SR
        phase += TAU * (215 + 60 * math.sin(TAU * 15 * t) * math.exp(-3 * t)) / SR
        spring.append(math.sin(phase) * math.exp(-5.5 * t))
    add(out, spring, 0.42, 0.05)
    return finish(reverb(out, 0.15, 0.6, tail=0.2), 0.92, 0.02, 1.3)


RESCUE_SOUNDS = [craneMotor, hookShot, doorRip, headBonk, musicWestern]


# ---------------------------------------------------------------- Kaenguru, Schnecke und Hologramm-Menue


def kangaroo(r):  # kurzes, heiseres Schnalzen und Schnauben
    out = [0.0] * int(0.5 * SR)
    for k, at in enumerate((0.0, 0.13, 0.24)):
        add(out, voice(0.11, [(0, 210 - 18 * k), (0.11, 150)], [(620, 480, 5, 1), (1500, 1200, 6, 0.5)], [(0, 0), (0.012, 1), (0.11, 0)], r, 0.55, 0.5), 0.8, at)
        add(out, knock([720, 1650], 0.012, r, 0.8), 0.25, at)
    return finish(reverb(out, 0.12, tail=0.1), 0.6)


def kangarooAtk(r):  # drohendes Fauchen vor dem Tritt
    out = voice(0.55, [(0, 120), (0.2, 190), (0.55, 105)], [(520, 900, 4, 1), (1700, 2100, 5, 0.6)], [(0, 0), (0.08, 0.8), (0.3, 1), (0.55, 0)], r, 0.8, 0.8)
    add(out, burst(0.5, r, 900, 2600, 1.0, [(0, 0), (0.25, 0.8), (0.5, 0)]), 0.4)
    return finish(reverb(out, 0.12, tail=0.1), 0.7)


def kangHop(r):  # "Hop": federnder Absprung, der Ton schnellt nach oben
    out = [0.0] * int(0.34 * SR)
    add(out, sweep(0.24, [(0, 165), (0.05, 215), (0.24, 560)], [(0, 0), (0.012, 1), (0.1, 0.65), (0.24, 0)], (1, 0.34, 0.12, 0.05)), 0.8)
    add(out, rubber(r, 0.22, [(0, 190), (0.22, 430)], [(0, 0.8), (0.1, 0.4), (0.22, 0)], (31, 0.16)), 0.35)
    add(out, burst(0.05, r, 900, 260, 1, [(0, 1), (0.05, 0)]), 0.5)
    return finish(reverb(out, 0.08, tail=0.06), 0.62)


def kangLand(r):  # beide Fuesse setzen auf, das Seil streift den Boden
    out = [0.0] * int(0.22 * SR)
    add(out, knock([92, 170], 0.035, r, 0.9), 0.8)
    add(out, burst(0.09, r, 3200, 900, 1, [(0, 0), (0.01, 1), (0.09, 0)]), 0.28, 0.01)
    return finish(out, 0.42)


def kangKick(r):  # wie ein satt getroffener Fussball: Klatschen, tiefer Knall, der Ball schwingt kurz nach
    out = [0.0] * int(0.62 * SR)
    add(out, burst(0.03, r, 5200, 1500, 0.9, [(0, 1), (0.03, 0)]), 1.0)
    add(out, sweep(0.26, [(0, 235), (0.035, 128), (0.26, 74)], [(0, 0), (0.003, 1), (0.08, 0.62), (0.26, 0)], (1, 0.35, 0.1)), 1.35)
    add(out, knock([182, 366, 540, 905], 0.045, r, 0.9), 0.75, 0.002)
    add(out, sweep(0.3, [(0, 420), (0.3, 385)], [(0, 0), (0.006, 0.5), (0.3, 0)], (1, 0.2)), 0.16, 0.01)
    add(out, burst(0.4, r, 1500, 380, 1.4, [(0, 0), (0.05, 1), (0.4, 0)]), 0.22, 0.03)
    return finish(reverb(out, 0.1, 0.6, tail=0.12), 0.95, 0.004, 1.7)


def kangOut(r):  # taumelt: drei fallende Toene, darueber Zwitschern
    out = [0.0] * int(1.25 * SR)
    for k, f in enumerate((620, 500, 390)):
        add(out, sweep(0.26, [(0, f), (0.26, f * 0.72)], [(0, 0), (0.03, 1), (0.26, 0)], (1, 0.25, 0.1)), 0.5, 0.17 * k)
    for k in range(5):
        add(out, sweep(0.09, [(0, 2300 + 240 * (k % 2)), (0.05, 2900), (0.09, 2500)], [(0, 0), (0.02, 1), (0.09, 0)], (1, 0.1)), 0.16, 0.5 + 0.13 * k)
    return finish(reverb(out, 0.2, tail=0.2), 0.6)


def snailBeep(r):  # Rueckwaertsgang: drei Warntoene wie bei einem Lastwagen
    out = [0.0] * int(1.15 * SR)
    for k in range(3):
        add(out, sweep(0.2, [(0, 1010), (0.2, 1010)], [(0, 0), (0.01, 1), (0.18, 0.9), (0.2, 0)], (1, 0, 0.3, 0, 0.12)), 0.6, 0.37 * k)
    return finish(reverb(out, 0.15, tail=0.15), 0.5)


def snailSquash(r):  # Reifen rumpeln ueber ein Tier: Quietschente und zwei dumpfe Stoesse
    out = [0.0] * int(0.6 * SR)
    for at in (0.0, 0.16):
        add(out, knock([78, 150, 260], 0.05, r, 0.9), 0.9, at)
    add(out, rubber(r, 0.3, [(0, 520), (0.1, 980), (0.3, 430)], [(0, 0), (0.03, 1), (0.3, 0)], (23, 0.25)), 0.6, 0.04)
    return finish(reverb(out, 0.1, tail=0.1), 0.8)


def touchTap(r):  # Fingerspitze auf dem Hologramm: heller, kurzer Glastropfen
    out = [0.0] * int(0.2 * SR)
    add(out, sweep(0.12, [(0, 1480), (0.03, 1760), (0.12, 1720)], [(0, 0), (0.004, 1), (0.12, 0)], (1, 0.3, 0.12)), 0.6)
    add(out, burst(0.02, r, 3800, 1800, 1, [(0, 1), (0.02, 0)]), 0.25)
    return finish(reverb(out, 0.16, tail=0.08), 0.42)


def touchSwipe(r):  # Wischen: Luftzug mit gleitendem Ton
    out = burst(0.24, r, 1200, 4800, 2.2, [(0, 0), (0.08, 1), (0.24, 0)])
    add(out, sweep(0.22, [(0, 700), (0.22, 1500)], [(0, 0), (0.05, 0.7), (0.22, 0)], (1, 0.2)), 0.35)
    return finish(reverb(out, 0.16, tail=0.08), 0.4)


def touchPinch(r):  # Zoomen: zwei Toene laufen auseinander
    out = [0.0] * int(0.42 * SR)
    add(out, sweep(0.36, [(0, 660), (0.36, 1320)], [(0, 0), (0.06, 1), (0.36, 0)], (1, 0.2)), 0.4)
    add(out, sweep(0.36, [(0, 660), (0.36, 330)], [(0, 0), (0.06, 1), (0.36, 0)], (1, 0.2)), 0.4)
    return finish(reverb(out, 0.2, tail=0.1), 0.42)


def tabletSlap(r):  # flache Hand klatscht seitlich gegen das Geraet, innen klappert es
    out = [0.0] * int(0.4 * SR)
    add(out, burst(0.035, r, 3600, 1100, 0.9, [(0, 1), (0.035, 0)]), 0.9)
    add(out, knock([210, 520, 1180], 0.03, r, 0.9), 0.8)
    for at in (0.06, 0.10, 0.15):
        add(out, knock([2300, 3400], 0.008, r, 0.7), 0.12, at)
    return finish(reverb(out, 0.1, tail=0.08), 0.75)


HOLO_SOUNDS = [kangaroo, kangarooAtk, kangHop, kangLand, kangKick, kangOut, snailBeep, snailSquash, touchTap, touchSwipe, touchPinch, tabletSlap]


# ---------------------------------------------------------------- Dateien und Messung


def write(job):
    global SR
    name, folder = job
    make, rate = LEAF_STEPS.get(name) or globals()[name], SR
    music = make in INTRO_MUSIC  # liefert zwei Kanaele
    try:  # Alle Bausteine rechnen mit SR, deshalb fuer Laubschritte so lange umschalten
        SR = LEAF_SR if name in LEAF_STEPS else INTRO_SR if music else rate
        x = make(random.Random(zlib.crc32(name.encode())))
        used = SR
    finally:
        SR = rate
    if music:
        x = [v for pair in zip(*x) for v in pair]
    data = array.array("h", (max(-32767, min(32767, round(v * 32767))) for v in x))
    with wave.open(os.path.join(folder, name + ".wav"), "wb") as w:
        w.setparams((2 if music else 1, 2, used, len(data), "NONE", ""))
        w.writeframes(data.tobytes())
    return name


def fft(x):
    n = len(x)
    if n == 1:
        return x
    even, odd = fft(x[::2]), fft(x[1::2])
    half = [cmath.exp(-2j * math.pi * k / n) * odd[k] for k in range(n // 2)]
    return [e + o for e, o in zip(even, half)] + [e - o for e, o in zip(even, half)]


# ---------------------------------------------------------------- Filmische Zellen- und Drachensequenz


def musicSoar(r):
    """Ruhiger Teil des Drachenflugs, F-lydisch im weiten Dreiertakt: Chor und Hoerner ueber fliessenden Streichern."""
    s = Score(48, 104)
    brass, strings, choir, flute = table(BRASS), table(STRINGS), table(CHOIR), table(FLUTE)
    low = knock([46, 69, 104], 0.4, r, 0.15)
    shine = burst(2.4, r, 5200, 7800, 0.7, [(0, 0), (1.5, 0.7), (2.4, 0)])
    chords = [(41, 0, 4, 7), (43, 0, 4, 7), (45, 0, 3, 7), (43, 0, 4, 7), (41, 0, 4, 7), (36, 0, 4, 7), (38, 0, 3, 7), (43, 0, 4, 7)]
    for part in range(2):
        for bar, (root, *triad) in enumerate(chords):
            at = part * 24 + bar * 3
            for k in range(12):
                step = (0, 7, 12, triad[1] + 12, 19, 24, 19, triad[1] + 12, 12, 7, 12, 7)[k]
                s.note(strings, root + 12 + step, at + k * 0.25, 0.24, 0.26 if k % 6 == 0 else 0.16, attack=0.012, release=0.09, detune=(0.997, 1.003))
            s.note(strings, root, at, 2.9, 0.42, attack=0.08, release=0.35, detune=(0.996, 1.004))
            for m in triad:
                s.note(choir, root + 24 + m, at, 2.95, 0.15 + 0.05 * part, attack=0.35, release=0.5, detune=(0.994, 1, 1.006), shake=(4.8, 0.004))
            s.put(low, 0.7 if bar % 4 == 0 else 0.4, at)
            if bar % 4 == 3:
                s.put(shine, 0.1, at)
    theme = "C5:2 B4:.5 A4:.5 B4:2 D5:1 E5:3 D5:2 B4:1 C5:2 A4:1 G4:2 C5:1 F5:1.5 E5:.5 D5:1 D5:3"
    s.line(flute, theme, 0.36, attack=0.06, release=0.2, shake=(5, 0.004))
    s.line(brass, theme, 0.46, 24, attack=0.07, release=0.2, detune=(0.997, 1.003))
    s.line(brass, theme, 0.3, 24, -12, attack=0.07, release=0.2, detune=(0.997, 1.003))
    s.line(choir, theme, 0.28, 24, 12, attack=0.14, release=0.3, detune=(0.995, 1.005), shake=(5, 0.005))
    return s.finish(0.19, 0.4, 0.88)


def musicRescue(r):
    """Bergung der Zelle, a-Moll: tickender Puls, tiefe Streicher und Hoerner, spannend und etwas verschmitzt."""
    s = Score(32, 100)
    brass, strings, choir = table(BRASS), table(STRINGS), table(CHOIR)
    pulse, tick = knock([52, 78], 0.22, r, 0.3), knock([1450, 2900], 0.012, r, 0.5)
    for bar, (root, third) in enumerate([(33, 3), (33, 3), (29, 4), (28, 4), (33, 3), (38, 3), (29, 4), (28, 4)]):
        at = bar * 4
        for beat, power in ((0, 0.9), (0.5, 0.45), (2, 0.8), (2.5, 0.4)):
            s.put(pulse, power, at + beat)
        for k in range(8):
            s.put(tick, 0.2 if k % 2 else 0.12, at + k * 0.5)
            s.note(strings, root + 24 + (0, 7, 12, 7, third + 12, 7, 12, 8)[k], at + k * 0.5, 0.16, 0.34, attack=0.006, release=0.07)
        s.note(strings, root, at, 3.8, 0.5, attack=0.12, release=0.3, detune=(0.995, 1.005))
        for m in (0, third, 7):
            s.note(choir, root + 24 + m, at, 3.9, 0.07 + 0.012 * bar, attack=0.5, release=0.5, detune=(0.994, 1.006))
    s.line(brass, "A3:3 C4:1 E4:4 F4:2 E4:2 G#3:4 A3:3 C4:1 F4:3 E4:1 C4:2 A3:2 B3:4", 0.42, attack=0.08, release=0.2, detune=(0.996, 1.004))
    return s.finish(0.16, 0.34, 0.84)


def cineBraam(r):  # tiefer Blechstoss fuer Schnitte und Wendepunkte
    n = int(3.2 * SR)
    out = [0.0] * n
    for m, g in ((26, 1), (33, 0.6), (38, 0.7), (50, 0.25)):
        for d in (0.994, 1, 1.007):
            f, phase = 440 * 2 ** ((m - 69) / 12) * d, r.random()
            for i in range(n):
                phase = (phase + f / SR) % 1
                out[i] += (2 * phase - 1) * g * 0.3
    out = svf(out, curve([(0, 240), (0.09, 1500), (0.7, 620), (3.2, 130)], n), 0.8)
    out = mul(out, curve([(0, 0), (0.03, 1), (0.6, 0.7), (3.2, 0)], n))
    add(out, knock([38, 57, 86], 0.45, r, 0.6), 1.1)
    return finish(reverb(out, 0.34, 0.86, tail=0.4), 0.88, 0.05, 1.9)


def cineRise(r):  # Spannung steigt 1,6 s lang an und bricht ab
    n = int(1.75 * SR)
    out = burst(1.75, r, 380, 5200, 1.6, [(0, 0), (1.5, 1), (1.6, 0.9), (1.75, 0)])
    phase = 0.0
    for i in range(n):
        k = min(1, i / (1.6 * SR))
        phase += TAU * (110 + 330 * k * k) * (1 + 0.012 * math.sin(TAU * 11 * i / SR)) / SR
        out[i] += 0.45 * k * k * (math.sin(phase) + 0.5 * math.sin(2.01 * phase)) * min(1, (n - i) / (0.12 * SR))
    return finish(reverb(out, 0.2, tail=0.2), 0.75, 0.03, 1.5)


def cineSwell(r):  # Chor und Glitzern: der Blick weitet sich
    n = int(4.2 * SR)
    out, choir = [0.0] * n, table(CHOIR)
    for k, m in enumerate((41, 53, 60, 64, 67, 71, 77)):
        add(out, tone(choir, m, 3.0 - 0.12 * k, attack=0.9, release=0.9, detune=(0.994, 1, 1.006), shake=(4.8, 0.004)), 0.3, 0.12 * k)
    for k in range(14):
        add(out, bell([440 * 2 ** ((r.choice((84, 88, 91, 95, 96)) - 69) / 12)], 0.4, r, 0.002), 0.07, 0.7 + 0.13 * k)
    return finish(reverb(out, 0.42, 0.88, tail=0.6), 0.72, 0.05, 1.3)


AH, OH, UH = [(760, 700, 5, 1), (1180, 1080, 7, 0.6), (2700, 2600, 8, 0.25)], [(520, 440, 5, 1), (900, 780, 7, 0.5), (2500, 2400, 8, 0.15)], [(400, 360, 5, 1), (1050, 980, 7, 0.3), (2300, 2200, 8, 0.1)]


def human(r, base, kind):
    """Kurze Laute der Insassen ohne Worte. base ist die Stimmlage in Hz."""
    out = [0.0] * int(1.9 * SR)
    if kind == "gasp":  # erschrockenes Luftholen, dann ein kleiner Ausruf
        add(out, burst(0.34, r, 900, 2700, 1.6, [(0, 0), (0.25, 1), (0.34, 0)]), 0.8)
        add(out, voice(0.3, [(0, base * 1.5), (0.08, base * 1.9), (0.3, base * 1.4)], AH, [(0, 0), (0.03, 1), (0.3, 0)], r, 0.3), 0.9, 0.36)
    elif kind == "strain":  # gepresst, die Fliehkraft drueckt
        add(out, voice(1.15, [(0, base * 1.1), (0.7, base * 1.45), (1.15, base * 1.2)], UH, [(0, 0), (0.08, 0.8), (0.8, 1), (1.15, 0)], r, 0.2, 0.55, (24, 0.03), 1.5), 0.95)
    elif kind == "awe":  # staunendes Ohh
        add(out, voice(1.35, [(0, base * 1.15), (0.35, base * 1.55), (1.35, base * 1.05)], OH, [(0, 0), (0.18, 1), (0.8, 0.7), (1.35, 0)], r, 0.22, 0, (5.2, 0.012)), 0.9)
    elif kind == "sigh":  # Erleichterung: ein Ton, der in Atem ausklingt
        add(out, voice(0.85, [(0, base * 1.35), (0.85, base * 0.8)], AH, [(0, 0), (0.08, 1), (0.85, 0)], r, 0.45), 0.7)
        add(out, burst(1.1, r, 1500, 600, 1.1, [(0, 0), (0.3, 1), (1.1, 0)]), 0.6, 0.3)
    else:  # groan: benommenes Stoehnen in zwei Wellen
        add(out, voice(0.8, [(0, base * 0.95), (0.25, base * 1.12), (0.8, base * 0.78)], UH, [(0, 0), (0.12, 1), (0.8, 0)], r, 0.22, 0.35, (6, 0.02)), 0.9)
        add(out, voice(0.7, [(0, base * 0.85), (0.7, base * 0.7)], OH, [(0, 0), (0.12, 0.8), (0.7, 0)], r, 0.28, 0.35, (5, 0.02)), 0.7, 0.95)
    return finish(reverb(out, 0.12, tail=0.1), 0.78, 0.02, 1.2)


def heroGasp(r):
    return human(r, 205, "gasp")


def heroStrain(r):
    return human(r, 205, "strain")


def heroAwe(r):
    return human(r, 205, "awe")


def heroSigh(r):
    return human(r, 205, "sigh")


def heroGroan(r):
    return human(r, 205, "groan")


def friendGasp(r):
    return human(r, 142, "gasp")


def friendStrain(r):
    return human(r, 142, "strain")


def friendAwe(r):
    return human(r, 142, "awe")


def friendSigh(r):
    return human(r, 142, "sigh")


def friendGroan(r):
    return human(r, 142, "groan")


CINE_SOUNDS = [musicSoar, musicRescue, cineBraam, cineRise, cineSwell, heroGasp, heroStrain, heroAwe, heroSigh, heroGroan,
               friendGasp, friendStrain, friendAwe, friendSigh, friendGroan]


def editSpray(r):
    """Farbdose: Ventil knackt, dann gleichmaessiges scharfes Zischen mit leichtem Flattern, am Ende ein kurzes Pffft."""
    n = int(0.86 * SR)
    hiss = mul(svf(noise(n, r), 5200, 0.6, "bp"), wander(n, r, 0.03, 0.75, 1.0))
    air = svf(noise(n, r), 2300, 0.9, "bp")
    env = curve([(0, 0), (0.018, 1), (0.10, 0.82), (0.74, 0.78), (0.79, 0.35), (0.86, 0)], n)
    out = mul([1.5 * a + 0.6 * b for a, b in zip(hiss, air)], env)
    add(out, knock([2100, 3400], 0.006, r, 0.8), 0.5)
    return finish(out, 0.62)


def editShake(r):
    """Dose schuetteln: die Mischkugel klackert viermal gegen das Blech."""
    out = [0.0] * int(0.42 * SR)
    for k in range(5):
        add(out, bell([2450 + 260 * (k % 2), 3900, 6100], 0.016, r, 0.0005), 0.5 + 0.1 * r.random(), 0.01 + 0.066 * k)
        add(out, burst(0.03, r, 3200, 1800, 0.8, [(0, 0), (0.002, 1), (0.03, 0)]), 0.35, 0.01 + 0.066 * k)
    return finish(out, 0.5)


def editSnip(r):
    """Schere: die Klingen gleiten hell aneinander, dann der trockene Schnitt und der Anschlag der Griffe."""
    out = [0.0] * int(0.19 * SR)
    add(out, burst(0.07, r, 4200, 7600, 2.2, [(0, 0), (0.03, 0.55), (0.062, 1), (0.07, 0)]), 0.9)
    add(out, burst(0.022, r, 7200, 3600, 0.8, [(0, 0), (0.001, 1), (0.022, 0)]), 1.3, 0.062)
    add(out, bell([3650, 5480, 7900], 0.02, r, 0.0004), 0.34, 0.063)
    add(out, knock([880, 1450], 0.008, r, 0.5), 0.3, 0.068)
    return finish(out, 0.62)


def editComb(r):
    """Kamm: die Zinken streichen durchs Haar, viele feine Zupfer ueber weichem Rauschen."""
    n = int(0.34 * SR)
    out = mul(svf(noise(n, r), 3000, 0.7, "bp"), curve([(0, 0), (0.06, 0.8), (0.24, 0.6), (0.34, 0)], n))
    for k in range(26):
        q = k / 26
        add(out, knock([1500 + 900 * q + 120 * r.random(), 3300 + 700 * q], 0.0035, r, 0.5), 0.45 * math.sin(math.pi * (0.1 + 0.85 * q)), 0.02 + 0.27 * q)
    return finish(out, 0.5)


def editTrimmer(r):
    """Haartrimmer: brummender Motor mit 118 Hz und vielen Obertoenen, das Messer schnarrt, beim Bartkontakt dunkler."""
    n = int(0.55 * SR)
    load = curve([(0, 1.0), (0.12, 1.0), (0.2, 0.94), (0.38, 0.95), (0.46, 1.0), (0.55, 1.0)], n)
    phase, out = 0.0, []
    for i in range(n):
        phase += TAU * 118 * load[i] / SR
        buzz = sum(math.sin(phase * h + h * h * 0.4) / h ** 0.75 for h in (1, 2, 3, 4, 6, 8, 11, 15, 20))
        out.append(math.tanh(0.6 * buzz))
    rasp = mul(svf(noise(n, r), 4300, 1.0, "bp"), [0.45 + 0.55 * abs(v) for v in out])
    env = curve([(0, 0), (0.035, 1), (0.48, 1), (0.55, 0)], n)
    out = mul([0.7 * a + 0.5 * b for a, b in zip(out, rasp)], env)
    for _ in range(16):
        add(out, burst(0.012, r, 5200, 2600, 0.9, [(0, 1), (0.012, 0)]), 0.35, 0.12 + 0.33 * r.random())
    return finish(out, 0.5)


def editRazor(r):
    """Rasiermesser: ein trockener kratzender Strich ueber Stoppeln, am Ende klingt die Klinge leise nach."""
    n = int(0.25 * SR)
    scrape = mul(svf(noise(n, r), curve([(0, 2600), (0.2, 4600), (0.25, 5200)], n), 1.3, "bp"), wander(n, r, 0.006, 0.25, 1.0))
    out = mul(scrape, curve([(0, 0), (0.03, 0.9), (0.17, 1), (0.21, 0.2), (0.25, 0)], n))
    add(out, grains(n, r, 260, 2400, 6400, (0.0005, 0.002)), 0.5)
    add(out, bell([5100, 7350], 0.02, r, 0.002), 0.12, 0.17)
    return finish(out, 0.55)


def roosterCrow(r):
    """Hahnenschrei am Morgen: Ki-ke-ri-kiii, aus einiger Entfernung, der letzte Ruf steigt an und kippt ab."""
    out = [0.0] * int(2.5 * SR)
    # Beginn, Dauer, Tonhoehe am Anfang, in der Mitte und am Ende, Lautstaerke
    for at, dur, low, high, last, gain in (
        (0.02, 0.17, 430, 610, 520, 0.75),
        (0.24, 0.20, 560, 790, 640, 0.9),
        (0.50, 0.30, 600, 850, 730, 0.95),
        (0.84, 1.25, 640, 940, 470, 1.0),
    ):
        long = dur > 1
        pitch = [(0, low), (dur * (0.16 if long else 0.4), high), (dur * (0.6 if long else 0.75), high * 0.95), (dur, last)]
        env = [(0, 0), (min(0.05, dur * 0.2), 1), (dur * (0.68 if long else 0.7), 0.85), (dur, 0)]
        # enger Schnabel: schrille Formanten um 1200, 2500 und 3800 Hz, etwas Rauheit in der Kehle
        crow = voice(dur, pitch, [(1050, 1250, 3.5, 1), (2500, 2300, 5, 0.75), (3900, 3500, 6, 0.3), (low, high * 0.8, 3, 0.35)], env, r, 0.14, 0.34, (23, 0.012), 1.5, 0.016)
        add(out, crow, gain, at)
    return finish(reverb(svf(out, 4600, 0.7), 0.32, 0.84, tail=0.8), 0.7)


def leverPull(r):
    """Schwerer Hebel: Federknarren beim Ziehen, Rastklicken, satter Schlag am Anschlag und summendes Nachfedern."""
    out = [0.0] * int(1.25 * SR)
    add(out, creak(r, 0.36, 210, 330, ((640, 7, 1), (1450, 8, 0.6), (2900, 9, 0.3))), 0.55, 0.02)
    for k in range(5):
        add(out, knock([1500 + 130 * k, 3100, 4700], 0.006, r, 0.9), 0.32, 0.05 + 0.075 * k)
    add(out, knock([92, 184, 410, 905], 0.075, r, 1.3), 1.15, 0.42)
    add(out, knock([1240, 2480], 0.02, r, 0.8), 0.5, 0.425)
    add(out, bell([520, 1310], 0.10, r, 0.002), 0.16, 0.44)
    return finish(reverb(out, 0.12, tail=0.15), 0.8, limit=1.5)


EDIT_SOUNDS = [roosterCrow, leverPull, editSpray, editShake, editSnip, editComb, editTrimmer, editRazor]


# ---------------------------------------------------------------- Stadt: Motoren, Bremsen, Autoradio, Luftverkehr


def looped(x, seconds, blend=0.25):
    """Nahtlose Schleife beliebiger Laenge: Das ueberzaehlige Ende geht mit gleicher Leistung in den Anfang ueber."""
    n, k = int(seconds * SR), int(blend * SR)
    out = x[:n]
    for i in range(k):
        q = i / k * math.pi / 2
        out[i] = x[i] * math.sin(q) + x[n + i] * math.cos(q)
    return out


def level(x, peak):
    top = max(abs(v) for v in x) or 1
    return [v * peak / top for v in x]


def sport(r, dur, revs, env):
    """Achtzylinder: Zuendungen, hohles Auspuffrohr und Ansaugfauchen. revs sind Zuendungen je Sekunde."""
    n = int(dur * SR)
    out = engine(r, dur, revs, env)
    turn = curve(revs, n)
    add(out, svf(out, [2.05 * t for t in turn], 3.5, "bp"), 0.9)
    add(out, mul(svf(noise(n, r), [900 + 7 * t for t in turn], 1.2, "bp"), curve(env, n)), 0.22)
    return [math.tanh(1.7 * v) for v in out]


def cityRev(r):  # zweimal Gas im Stand, das zweite Mal bis in den Begrenzer
    out = sport(r, 2.0, [(0, 60), (0.22, 210), (0.55, 85), (0.72, 90), (1.05, 330), (1.35, 320), (2.0, 70)],
                [(0, 0), (0.08, 0.7), (0.24, 1), (0.6, 0.45), (0.75, 0.6), (1.05, 1), (1.35, 0.9), (2.0, 0)])
    for k in range(5):
        add(out, burst(0.03, r, 1500, 400, 0.9, [(0, 1), (0.03, 0)]), 0.35, 1.1 + 0.055 * k)
    return finish(reverb(out, 0.14, tail=0.25), 0.72, limit=1.3)


def cityPass(r):  # Vorbeifahrt: Der Ton faellt am naechsten Punkt um knapp eine Terz
    out = sport(r, 2.4, [(0, 205), (0.95, 215), (1.4, 168), (2.4, 150)], [(0, 0), (0.6, 0.35), (1.1, 1), (1.45, 0.75), (2.4, 0)])
    add(out, burst(2.4, r, 700, 420, 0.7, [(0, 0), (0.7, 0.3), (1.15, 1), (1.6, 0.4), (2.4, 0)]), 0.7)
    return finish(reverb(out, 0.12, tail=0.2), 0.7, limit=1.2)


def cityShift(r):  # zwei Gangwechsel unter Last: Drehzahl steigt, bricht kurz ab und setzt tiefer wieder ein
    out = sport(r, 2.3, [(0, 110), (0.65, 260), (0.72, 180), (1.35, 285), (1.42, 200), (2.3, 235)],
                [(0, 0), (0.1, 0.8), (0.64, 1), (0.69, 0.12), (0.76, 1), (1.34, 1), (1.39, 0.12), (1.46, 0.9), (2.3, 0)])
    for at in (0.67, 1.37):
        add(out, knock([180, 420, 990], 0.018, r, 0.8), 0.45, at)
    return finish(reverb(out, 0.12, tail=0.2), 0.7, limit=1.3)


def cityBang(r):  # Fehlzuendungen: ein satter Knall, danach zwei bis drei kleinere aus dem Rohr
    out = [0.0] * int(0.8 * SR)
    for at, loud in ((0.0, 1), (0.13, 0.55), (0.21, 0.7), (0.36, 0.35)):
        add(out, burst(0.09, r, 2600, 260, 0.7, [(0, 1), (0.012, 0.7), (0.09, 0)]), 1.1 * loud, at)
        add(out, knock([74, 131, 236], 0.045, r, 0.6), 0.9 * loud, at)
        add(out, burst(0.12, r, 520, 330, 6, [(0, 0.8), (0.12, 0)]), 0.6 * loud, at + 0.008)
    return finish(reverb(out, 0.18, tail=0.25), 0.82, limit=1.6)


def cityEngine(r):  # Schleife: gleichmaessig schnurrender Motor
    return level(looped(svf(sport(r, 2.6, [(0, 92), (2.6, 92)], [(0, 1), (2.6, 1)]), 40, 0.7, "hp"), 2.2), 0.5)


def citySqueal(r):  # Vollbremsung: Reifen kreischen auf, werden tiefer und reissen ab
    out = [0.0] * int(1.05 * SR)
    add(out, squeal(r, 1.0, [(0, 1420), (0.12, 1560), (0.8, 1180), (1.0, 900)], [(0, 0), (0.03, 1), (0.75, 0.85), (1.0, 0)]), 1)
    add(out, burst(1.0, r, 760, 420, 1.0, [(0, 0), (0.05, 1), (0.8, 0.7), (1.0, 0)]), 0.4)
    return finish(reverb(out, 0.12, tail=0.1), 0.72, limit=1.3)


def cityRotor(r):  # Schleife: Hubschrauber, 12 Blattschlaege je Sekunde und das Pfeifen der Turbine
    dur, more = 2.0, 0.25
    n = int((dur + more) * SR)
    air, whine = svf(noise(n, r), 380, 0.8, "bp"), svf(noise(n, r), 2900, 9, "bp")
    out = [0.0] * n
    for i in range(n):
        t = i / SR
        q = (12 * t) % 1
        blow = math.exp(-q * 7) * min(1, q * 60)
        out[i] = 1.5 * blow * math.sin(TAU * 58 * q / 12) + (0.25 + 1.4 * blow) * air[i] + 0.16 * whine[i] + 0.05 * math.sin(TAU * 1210 * t)
    return level(looped(out, dur, more), 0.6)


def cityZep(r):  # Schleife: zwei traege Propeller, ganz leicht gegeneinander verstimmt
    dur, more = 4.0, 0.4
    n = int((dur + more) * SR)
    air = svf(noise(n, r), 260, 0.7, "bp")
    out = [0.0] * n
    for i in range(n):
        t = i / SR
        a, b = math.sin(TAU * 44 * t), math.sin(TAU * 44.5 * t)
        out[i] = 0.5 * (a + b) + 0.2 * (math.sin(TAU * 88 * t) + math.sin(TAU * 89 * t)) + 0.5 * air[i] * (0.7 + 0.3 * math.sin(TAU * 11 * t))
    return level(looped(out, dur, more), 0.5)


def cityAmbience(r):  # Schleife: Boulevard mit Stimmengewirr, fernem Verkehr, Brunnen, Glaesern und Absaetzen
    dur, more = 16.0, 2.0
    n = int((dur + more) * SR)
    out = [v * 0.5 for v in mul(svf(noise(n, r), 210, 0.7, "lp"), wander(n, r, 1.6, 0.5, 1))]
    for k in range(10):  # Gespraeche: Silben aus gefiltertem Rauschen und Brummen, unverstaendlich
        at = r.uniform(0, 1.5)
        while at < dur + more - 0.5:
            syllable, low = r.uniform(0.09, 0.2), r.uniform(110, 230)
            add(out, voice(syllable, [(0, low), (syllable, low * r.uniform(0.85, 1.15))],
                           [(r.uniform(350, 700), r.uniform(350, 700), 5, 1), (r.uniform(1000, 1900), r.uniform(1000, 1900), 7, 0.5)],
                           [(0, 0), (0.03, 1), (syllable, 0)], r), r.uniform(0.03, 0.09), at)
            at += syllable * r.uniform(1.0, 1.7) + (r.uniform(0.6, 2.2) if r.random() < 0.14 else 0)
    add(out, grains(n, r, 260, 900, 4200, (0.002, 0.006)), 0.05)
    for _ in range(9):
        add(out, bell([r.uniform(2300, 3600), r.uniform(4200, 5600)], 0.06, r), r.uniform(0.02, 0.05), r.uniform(0.5, dur))
    for walk in range(4):  # Absaetze auf Marmor
        at, pace = r.uniform(0, dur - 3), r.uniform(0.42, 0.56)
        for k in range(6):
            add(out, knock([1250, 2300], 0.006, r, 0.8), 0.05, at + k * pace)
    return level(looped(reverb(out, 0.25, 0.8), dur, more), 0.5)


def tunerNoise(r):  # Schleife: Senderrauschen mit wanderndem Pfeifen
    dur, more = 3.0, 0.3
    n = int((dur + more) * SR)
    out = svf(noise(n, r), wander(n, r, 0.35, 1500, 2600), 0.9, "bp")
    add(out, grains(n, r, 60, 1500, 5000, (0.0006, 0.002)), 0.7)
    return level(looped(svf(out, 320, 0.7, "hp"), dur, more), 0.5)


def tunerTurn(r):  # Drehen am Regler: feine Rasten, Ueberlagerungspfeifen und Fetzen fremder Sender
    dur = 1.3
    n = int(dur * SR)
    out = mul(svf(noise(n, r), curve([(0, 1300), (0.5, 3100), (0.9, 1500), (dur, 2300)], n), 1.4, "bp"), curve([(0, 0), (0.05, 0.8), (1.1, 0.8), (dur, 0)], n))
    for at, long, a, b in ((0.08, 0.3, 2500, 420), (0.44, 0.28, 380, 2100), (0.86, 0.32, 1900, 260)):
        add(out, sweep(long, [(0, a), (long, b)], [(0, 0), (0.04, 1), (long, 0)], (1, 0.25)), 0.4, at)
    for at in (0.3, 0.7):
        add(out, voice(0.14, [(0, 170), (0.14, 150)], [(600, 480, 5, 1), (1500, 1700, 7, 0.6)], [(0, 0), (0.03, 1), (0.14, 0)], r), 0.5, at)
    for k in range(13):
        add(out, knock([2600, 4300], 0.003, r, 0.9), 0.28, 0.04 + 0.09 * k)
    return finish(out, 0.6, fade=0.02)


def tunerBeep(r):  # Funksignal: Morsezeichen, Rauschsperre schliesst hoerbar
    out = burst(1.25, r, 1900, 1900, 0.8, [(0, 0), (0.02, 0.5), (1.1, 0.5), (1.14, 1), (1.25, 0)])
    at = 0.08
    for long in (0.06, 0.18, 0.06, 0.18, 0.18):
        add(out, sweep(long, [(0, 880), (long, 880)], [(0, 0), (0.006, 1), (long - 0.006, 1), (long, 0)], (1, 0.12)), 0.8, at)
        at += long + 0.06
    return finish(out, 0.55, fade=0.015)


def announcer(r, low, melody):
    """Radiosprecher: betonte Silben durch einen kleinen Lautsprecher, bewusst unverstaendlich, den Text zeigt das Spiel."""
    vowels = ((730, 1090), (270, 2290), (530, 1840), (570, 840), (300, 870), (440, 1020))
    out, at = [0.0] * int(4.4 * SR), 0.05
    k = 0
    while at < 3.9:
        long = r.uniform(0.1, 0.19) * (1.5 if k % 7 == 6 else 1)
        a, b = vowels[r.randrange(6)], vowels[r.randrange(6)]
        hz = low * melody[k % len(melody)]
        add(out, voice(long, [(0, hz * 1.04), (long, hz * 0.95)], [(a[0], b[0], 6, 1), (a[1], b[1], 9, 0.7), (2700, 2600, 8, 0.3)],
                       [(0, 0), (0.025, 1), (long * 0.7, 0.8), (long, 0)], r, 0.1, 0.08), 1, at)
        if r.random() < 0.45:
            add(out, burst(0.05, r, 4200, 3300, 1.2, [(0, 0), (0.01, 1), (0.05, 0)]), 0.35, at - 0.03)
        at += long * 0.93 + (0.3 if k % 7 == 6 else 0.015)
        k += 1
    out = svf(svf(out, 330, 0.8, "hp"), 3300, 0.8)  # kleiner Lautsprecher
    return finish([math.tanh(2 * v) for v in out], 0.6, fade=0.02)


def tunerVoice0(r):  # Boersenbericht, sachlich und schnell
    return announcer(r, 118, (1, 1.12, 1.06, 1.2, 1, 0.94, 0.86))


def tunerVoice1(r):  # Werbung, hell und ueberschwaenglich
    return announcer(r, 205, (1, 1.25, 1.1, 1.4, 1.2, 1.05, 1.32))


def tunerVoice2(r):  # Verkehrsfunk, tief und entspannt
    return announcer(r, 96, (1.1, 1, 1.05, 0.95, 1.02, 0.9, 0.82))


CITY_SOUNDS = [cityRev, cityPass, cityShift, cityBang, cityEngine, citySqueal, cityRotor, cityZep, cityAmbience,
               tunerNoise, tunerTurn, tunerBeep, tunerVoice0, tunerVoice1, tunerVoice2]


# ---------------------------------------------------------------- Vorspann: Weltraumflug (Orchester, stereo, 32 kHz)

INTRO_SR = 32000


class Orchestra:
    """Stereo-Schleife mit genauer Laenge. Jeder Ton blendet zwischen einer dunklen und einer hellen Wellenform, lauter
    heisst heller wie bei echten Instrumenten. Was ueber das Ende hinausklingt, beginnt wieder vorne."""

    # dunkel, hell, Stimmen (Verstimmung), Vibrato (Hz, Tiefe), Einschwingen, Ausklingen, Resonanzen des Koerpers (Hz, Breite, Anteil)
    KINDS = {
        "horn": ([1, .5, .22, .09, .04], [1, .92, .74, .5, .33, .2, .12, .07], (.9975, 1.0025), (5, .0022), .055, .16, ((480, 260, .5),)),
        "trumpet": ([1, .7, .5, .3, .16, .08], [1, .96, .98, .88, .74, .6, .46, .34, .24, .16, .1, .07], (.998, 1.0015), (5.6, .003), .022, .09, ((1250, 600, .5),)),
        "trombone": ([1, .7, .45, .25, .12], [1, .95, .9, .8, .66, .52, .4, .3, .22, .16, .1], (.996, 1, 1.004), (0, 0), .02, .1, ((620, 300, .4),)),
        "strings": ([1 / k for k in range(1, 9)], [1 / k ** .8 for k in range(1, 18)], (.9935, .9972, 1.0011, 1.0043, 1.0072), (5.4, .0032), .11, .28, ((290, 90, .5), (1100, 500, .5), (2700, 900, .4))),
        "spicc": ([1 / k for k in range(1, 9)], [1 / k ** .7 for k in range(1, 18)], (.995, 1, 1.0055), (0, 0), .006, .07, ((290, 90, .5), (1300, 500, .6))),
        "solo": ([1 / k for k in range(1, 10)], [1 / k ** .75 for k in range(1, 18)], (1, 1.0012), (5.7, .0062), .09, .2, ((270, 80, .8), (480, 120, .6), (1200, 400, .6), (2900, 900, .5))),
        "choir": ([1 / k ** .9 for k in range(1, 14)], [1 / k ** .7 for k in range(1, 18)], (.992, .997, 1.003, 1.008), (4.9, .0045), .3, .5, ((720, 130, 4), (1150, 180, 2.4), (2700, 350, 1))),
        "flute": ([1, .18, .06], [1, .42, .2, .07, .03], (1,), (5.2, .005), .05, .12, ()),
    }

    def __init__(self, beats, tempo, r):
        self.beat, self.r = 60 / tempo, r
        self.n = int(beats * self.beat * SR)
        self.dry = [[0.0] * self.n, [0.0] * self.n]
        self.cache, self.tables = {}, {}

    def shape(self, kind, midi):
        if (kind, midi) not in self.tables:
            f = 440 * 2 ** ((midi - 69) / 12)
            pair = []
            for partials in self.KINDS[kind][:2]:
                body = self.KINDS[kind][6]
                gains = [a * (1 + sum(g * 3 * math.exp(-((k + 1) * f - c) ** 2 / (2 * w * w)) for c, w, g in body)) for k, a in enumerate(partials) if (k + 1) * f < SR * .46]
                wave_ = [sum(a * math.sin(TAU * (k + 1) * i / 2048 + k * k * .7) for k, a in enumerate(gains)) for i in range(2048)]
                power = math.sqrt(sum(v * v for v in wave_) / 2048) or 1
                pair.append([v * .5 / power for v in wave_])
            self.tables[kind, midi] = pair
        return self.tables[kind, midi]

    def put(self, x, gain, at, pan=0.0):
        start, n = int(at * self.beat * SR) % self.n, self.n
        for side, share in ((0, math.cos((pan + 1) * math.pi / 4)), (1, math.sin((pan + 1) * math.pi / 4))):
            out, g = self.dry[side], gain * share * 1.41
            place = start
            for k in range(0, len(x), n):
                part = x[k : k + n]
                first = min(len(part), n - place)
                out[place : place + first] = [a + b * g for a, b in zip(out[place : place + first], part)]
                rest = part[first:]
                out[: len(rest)] = [a + b * g for a, b in zip(out, rest)]
                place = (place + len(part)) % n

    def note(self, kind, midi, at, beats, gain, pan=0.0, bright=.5, swell=0.0, attack=None):
        """swell ueber 0 laesst den Ton anschwellen, unter 0 abklingen."""
        key = (kind, midi, round(beats, 3), bright, swell, attack)
        if key not in self.cache:
            dark, light = self.shape(kind, midi)
            _, _, voices, (rate, deep), rise, fall, _ = self.KINDS[kind]
            rise, dur = attack or rise, beats * self.beat
            n, f = int((dur + fall) * SR), 440 * 2 ** ((midi - 69) / 12) * 2048 / SR
            out = [0.0] * n
            block = 64
            for v, detune in enumerate(voices):
                pos, beat = self.r.random() * 2048, self.r.random() * TAU
                for a in range(0, n, block):
                    t = a / SR
                    k = min(1.0, t / dur)
                    level = min(1.0, (t + .001) / rise) * (1 + swell * (k - .5)) * (1.0 if t < dur else max(0.0, 1 - (t - dur) / fall) ** 1.6)
                    late = min(1.0, max(0.0, t - .18) * 3.5)  # Vibrato erst, wenn der Ton steht
                    step = f * detune * (1 + deep * late * math.sin(TAU * rate * t + beat))
                    light_ = min(1.0, max(0.0, bright * level * (1 + .5 * math.exp(-t * 9))))
                    d, h = level * (1 - light_), level * light_
                    size = min(block, n - a)
                    for i in range(a, a + size):
                        p = int(pos) & 2047
                        out[i] += dark[p] * d + light[p] * h
                        pos += step
            # Stufen der Blocklautstaerke glaetten
            last, share = 0.0, 1 / math.sqrt(len(voices))
            for i in range(n):
                last += .72 * (out[i] - last)
                out[i] = last * share
            self.cache[key] = out
        self.put(self.cache[key], gain, max(0.0, at + self.r.uniform(0, .012)), pan)

    def line(self, kind, text, gain, start=0.0, shift=0, pan=0.0, legato=.97, bright=.5, swell=0.0):
        at = start
        for word in text.split():
            name, length = word.split(":")
            length = float(length)
            if name != "-":
                step = {"C": 0, "D": 2, "E": 4, "F": 5, "G": 7, "A": 9, "B": 11}[name[0]] + {"#": 1, "b": -1}.get(name[1], 0)
                self.note(kind, 12 * (int(name[-1]) + 1) + step + shift, at, length * legato, gain, pan, bright, swell)
            at += length

    def hall(self, x, sizes, decay, damp):
        """Konzertsaal: acht Kammfilter mit gedaempften Hoehen, vier Allpaesse. Laeuft zweimal, damit die Schleife nahtlos ist."""
        x = x + x
        total = [0.0] * len(x)
        for size in sizes:
            size = int(size * SR / 22050)
            buffer, last = [0.0] * size, 0.0
            pos = 0
            for i, v in enumerate(x):
                y = buffer[pos]
                last = y * (1 - damp) + last * damp
                buffer[pos] = v * .12 + last * decay
                pos = pos + 1 if pos + 1 < size else 0
                total[i] += y
        for size in (556, 441, 341, 225):
            size = int(size * SR / 22050 * (1 + .01 * (sizes[0] % 7)))
            buffer, pos = [0.0] * size, 0
            for i, v in enumerate(total):
                y = buffer[pos]
                buffer[pos] = v + y * .5
                total[i] = y - v * .5
                pos = pos + 1 if pos + 1 < size else 0
        return total[self.n :]

    def finish(self, rms, wet, decay=.86, damp=.34):
        both = []
        for side, sizes in ((0, (1116, 1188, 1277, 1356, 1422, 1491, 1557, 1617)), (1, (1139, 1211, 1300, 1379, 1445, 1514, 1580, 1640))):
            echo = self.hall([a * .7 + b * .3 for a, b in zip(self.dry[side], self.dry[1 - side])], sizes, decay, damp)
            both.append([a + b * wet for a, b in zip(self.dry[side], echo)])
        level = math.sqrt(sum(v * v for x in both for v in x) / (2 * self.n)) or 1
        done = []
        for x in both:
            mean = sum(x) / self.n
            done.append([math.tanh((v - mean) * rms / level / .92) * .92 for v in x])
        return tuple(done)


def drum(freq, dur, r, drop=.5, skin=.35, hard=22):
    """Grosse Trommel oder Pauke: Der Ton faellt beim Schlag, das Fell knallt kurz."""
    n, phase, out = int(dur * SR), 0.0, []
    for i in range(n):
        t = i / SR
        phase += TAU * freq * (1 + drop * math.exp(-t * 26)) / SR
        out.append((math.sin(phase) + .38 * math.sin(phase * 1.5 + 1) * math.exp(-t * 5) + .2 * math.sin(phase * 1.98) * math.exp(-t * 7)) * math.exp(-t * 4.6 / dur) * min(1, t * 900))
    return add(out, burst(min(.09, dur), r, 1900, 500, .6, [(0, 0), (.001, 1), (.03, .3), (.09, 0)]), skin * hard / 22)


def cymbal(r, dur, rising=False):
    env = [(0, 0), (dur * .93, 1), (dur, 0)] if rising else [(0, 0), (.004, 1), (.25, .42), (dur, 0)]
    out = burst(dur, r, 6200, 9400 if rising else 7000, .5, env, "hp")
    add(out, burst(dur, r, 3700, 4300, 2, env), .5)
    return out


def musicPeace(r):
    """Ruhe ueber der Erde, G-lydisch, 25 s: Hornsolo ueber weiten Streichern, Harfe, Celesta, ab Takt 5 Violinen und Chor."""
    s = Orchestra(32, 76, r)
    # Bass, dann die Lage der Streicher von unten nach oben, je halber Takt
    bars = [
        (43, 50, 59, 66, 69), (43, 50, 59, 66, 69), (43, 52, 61, 64, 69), (43, 52, 61, 64, 69), (40, 52, 59, 62, 66), (40, 52, 59, 62, 66), (36, 52, 55, 59, 67), (38, 50, 57, 60, 66),
        (47, 50, 57, 62, 66), (40, 52, 59, 62, 67), (36, 48, 55, 59, 64), (36, 48, 57, 60, 64), (45, 52, 57, 60, 67), (45, 52, 57, 60, 64), (38, 50, 57, 62, 67), (38, 50, 57, 60, 66),
    ]
    for k, (bass, *upper) in enumerate(bars):
        at, full = k * 2, .75 + .25 * (k >= 8)
        s.note("strings", bass, at, 2.05, .34 * full, .35, .3)
        s.note("strings", bass - 12 if bass > 40 else bass, at, 2.05, .2 * full, .4, .15)
        for j, m in enumerate(upper):
            s.note("strings", m, at, 2.1, (.2 + .015 * j) * full, (.45, .2, -.2, -.5)[j], .38, .25)
            if k >= 8:
                s.note("choir", m + (12 if j == 0 else 0), at, 2.1, .1, (-.6, .6, -.3, .3)[j], .3)
        # Harfe wandert durch den Akkord nach oben und zurueck
        for j, m in enumerate((bass, upper[0], upper[1], upper[2], upper[3], upper[1] + 12, upper[2] + 12, upper[3] + 12)):
            s.put(s.cache.setdefault(("harp", m), pluck(m, 1.5, r, .35)), .17 if j else .24, at + j * .25, -.35 + .09 * j)
        if k % 2 == 1:
            for j, m in enumerate((upper[3] + 24, upper[2] + 24, upper[1] + 24)):
                f = 440 * 2 ** ((m - 69) / 12)
                s.put(s.cache.setdefault(("bell", m), bell([f, f * 2.76], .5, r, .002, .001)), .05, at + .5 + j * .5, .5 - .3 * j)
    song = (
        "D5:2 B4:.5 C#5:.5 A4:1 E5:2.5 C#5:.5 A4:1 G4:1 B4:1 F#5:2 E5:1.5 D5:.5 C5:1 A4:1 "
        "D5:2 F#5:1 G5:1 B5:2 A5:.5 G5:.5 E5:1 C5:1.5 E5:.5 A5:1 G5:1 F#5:3 -:1"
    )
    half = " ".join(song.split()[:14])
    later = " ".join(song.split()[14:])
    s.line("horn", half, .5, 0, 0, -.15, bright=.42, swell=.25)
    s.line("strings", later, .36, 16, 12, -.4, bright=.6, swell=.3)
    s.line("strings", later, .32, 16, 0, -.25, bright=.5, swell=.3)
    s.line("horn", later, .4, 16, -12, .1, bright=.5, swell=.3)
    s.line("flute", "-:2 F#5:1 G5:1 -:2 A5:1.5 B5:.5 -:3 B5:.5 A5:.5 G5:2 F#5:2", .16, 0, 0, .3, bright=.4)
    s.put(cymbal(r, 2.6, True), .05, 12.6, .2)
    for at, g in ((0, .3), (16, .42), (24, .3)):
        s.put(drum(49, 1.8, r, .15, .08), g, at)
    return s.finish(.15, .62, .88)


def musicBattle(r):
    """Raumschlacht, c-Moll, 162 Schlaege, 24 s: hetzende Streicher in 3+3+2, Blechstoesse, Trompeten gegen Hoerner, Pauken, Marschtrommel."""
    s = Orchestra(64, 162, r)
    # Grundton und Akkord je Takt
    Cm, Ab, Fm, Db, G, Eb, Gb, Bb = (0, 3, 7), (8, 12, 15), (5, 8, 12), (1, 5, 8), (7, 11, 14), (3, 7, 10), (6, 10, 13), (10, 14, 17)
    bars = [Cm, Cm, Ab, Fm, Cm, Db, Fm, G, Cm, Eb, Ab, Gb, Fm, Db, Ab, G]
    boom, taiko, kettle = drum(46, 1.1, r, .9, .7), drum(78, .5, r, .7, .8), drum(65.4, 1.3, r, .12, .25)
    side, crash_, rise = snare(r, .14), cymbal(r, 2.4), cymbal(r, 1.4, True)
    for bar, chord in enumerate(bars):
        at, root, last = bar * 4, 36 + chord[0], bar % 4 == 3
        if root > 43:
            root -= 12
        tones = [48 + (m if m < 12 else m - 12) for m in chord]
        # Achtel und Sechzehntel der tiefen und hohen Streicher
        for k in range(16):
            heavy = k % 8 in (0, 3, 6)
            step = (0, 0, 12, 0, 1 if bar % 2 else 0, 12, 0, 7)[k % 8]
            s.note("spicc", root + step, at + k * .25, .2, .34 if heavy else .2, .3, .75 if heavy else .4)
            m = tones[(k + k // 8) % 3] + (24 if k % 8 > 4 else 12)
            s.note("spicc", m, at + k * .25, .2, .17 if heavy else .11, -.5, .7)
        # Stoesse im Blech auf 3+3+2, die Pausen wechseln, damit es nicht maschinell klingt
        for beat, length in ((0, .5), (.75, .3), (1.5, .4), (2, .5), (2.75, .3), (3.5, .4)) if not last else ((0, .4), (.75, .3), (1.5, .3), (2, .3), (2.5, .3), (3, .3), (3.5, .3)):
            if beat == .75 and bar % 2 or beat == 2.75 and not bar % 2:
                continue
            s.note("trombone", root, at + beat, length, .4, .35, .9)
            s.note("trombone", root + 7, at + beat, length, .25, .45, .8)
            for m in tones:
                s.note("horn", m, at + beat, length, .15, .1, .8)
        for m in tones:
            s.note("strings", m + 12, at, 3.9, .11, -.4, .5, .5)
            if bar >= 8:
                s.note("choir", m + 12, at, 3.9, .13, .3 if m % 2 else -.3, .5, .4)
        s.note("strings", root, at, 3.9, .24, .4, .5)
        for beat, power in ((0, 1), (.75, .5), (1.5, .8), (2, .9), (2.75, .5), (3.5, .75)):
            s.put(boom, .62 * power, at + beat, 0)
        for beat in (.5, 1, 1.25, 2.5, 3, 3.25):
            s.put(taiko, .3, at + beat, -.3 if beat < 2 else .35)
        for k in range(16):
            s.put(side, (.17 if k % 4 == 2 else .07) + (.018 * k if last else 0), at + k * .25, .15)
        if bar % 2 == 0:
            s.put(kettle, .4, at, -.1)
        if last:
            for k in range(8):
                s.put(kettle, .14 + .04 * k, at + 2 + k * .25, -.1)
            s.put(rise, .16, at + 4 - 1.4 / s.beat, -.2)
        if bar % 4 == 0:
            s.put(crash_, .22 if bar else .3, at, .3)
    first = (
        "-:4 -:2 G4:.5 Ab4:.5 B4:1 C5:1.5 Eb5:.5 D5:1 Ab4:1 F5:2.5 Eb5:.5 C5:1 "
        "G5:1.5 F5:.5 Eb5:.5 D5:.5 C5:1 Db5:1.5 F5:.5 Ab5:2 G5:.5 F5:.5 C5:1 F5:1 Ab5:1 G5:3 -:1 "
        "C6:1.5 G5:.5 Ab5:1 F5:1 Bb5:1.5 G5:.5 Eb5:2 Ab5:1 G5:.5 Ab5:.5 C6:1 Eb5:1 Db5:1 Gb5:1 Bb5:2 "
        "Ab5:.5 G5:.5 F5:1 C6:2 Bb5:.5 Ab5:.5 F5:1 Db6:2 C6:1.5 Bb5:.5 Ab5:1 Eb6:1 D6:2 B5:1 G5:1"
    )
    s.line("trumpet", first, .42, 0, 0, -.2, .9, .85, .15)
    s.line("horn", first, .34, 0, -12, .2, .92, .9, .15)
    # Gegenstimme der Hoerner, wenn die Trompeten Luft holen
    s.line("horn", "C4:1 C4:.5 Eb4:.5 G4:2 F#4:.5 G4:.5", .46, 0, 0, .25, .9, .95)
    s.line("trombone", "-:3 G3:.5 B3:.5", .4, 28, 0, .3, .9, 1)
    s.line("strings", first, .2, 0, 12, -.5, .95, .7)
    return s.finish(.2, .3, .8, .4)


def musicTragic(r):
    """Der Kampf ist verloren, f-Moll, 58 Schlaege, 33 s: fallender Bass, einsame Geige, dann Streicher und Chor, dumpfe Schlaege wie ein Herz."""
    s = Orchestra(32, 58, r)
    bars = [
        (41, 48, 56, 60, 65), (39, 48, 56, 60, 65), (37, 49, 56, 60, 65), (36, 48, 55, 58, 64), (34, 49, 58, 61, 65), (36, 48, 56, 60, 65), (36, 48, 52, 58, 60), (36, 48, 52, 58, 60),
        (37, 49, 56, 60, 63), (39, 51, 55, 58, 65), (32, 51, 56, 60, 63), (37, 49, 53, 60, 65), (43, 49, 55, 58, 64), (36, 48, 52, 58, 64), (41, 48, 53, 56, 60), (41, 48, 53, 56, 60),
    ]
    toll, heart = drum(41, 2.4, r, .3, .15), drum(55, .8, r, .4, .1)
    for k, (bass, *upper) in enumerate(bars):
        at, full = k * 2, (.75, .9, 1, .8)[k // 4]
        s.note("strings", bass, at, 2.05, .42 * full, .35, .4, .2)
        s.note("strings", bass - 12 if bass > 35 else bass, at, 2.05, .24, .3, .3)
        for j, m in enumerate(upper):
            s.note("strings", m, at, 2.08, .21 * full, (.4, .15, -.2, -.45)[j], .42, .3)
            s.note("choir", m, at, 2.1, (.07 if k < 4 else .13) * full, (.6, -.6, .3, -.3)[j], .35, .3)
        if k % 2 == 0:
            s.put(toll, .55 * full, at)
        s.put(heart, .22, at + 1, .1)
        s.put(heart, .15, at + 1.33, .1)
        if k in (4, 5, 8, 9, 10):
            for m in upper[1:]:
                s.note("horn", m - 12 if m > 60 else m, at, 2, .15, .2, .5, .5)
    song = (
        "C5:2.5 Db5:.5 C5:.5 Ab4:.5 F5:1.5 Eb5:.5 Db5:1 C5:1 Db5:1.5 F5:.5 Bb5:1 Ab5:1 G5:.5 F5:.5 E5:1 G5:.5 E5:.5 C5:1 "
        "Ab5:2 G5:.5 F5:.5 G5:.5 Eb5:.5 C5:1.5 Eb5:.5 Ab5:1 F5:1 E5:1.5 Db5:.5 C5:1 Bb4:.5 G4:.5 F4:3 -:1"
    )
    s.line("solo", song, .52, 0, 0, -.12, .98, .55, .2)
    s.line("strings", " ".join(song.split()[19:]), .3, 16, 0, -.45, .98, .55, .3)
    s.line("strings", " ".join(song.split()[19:]), .22, 16, 12, -.5, .98, .5, .3)
    s.line("horn", "F4:3 Eb4:1 E4:3 C4:1", .22, 8, 0, .3, .97, .4, .3)
    s.put(cymbal(r, 3, True), .1, 16 - 3 / s.beat, .1)
    s.put(cymbal(r, 3), .1, 16, .1)
    return s.finish(.17, .66, .89)


def sonicBoom(r):
    """Durchbruch der Schallmauer: kurzes Ansaugen, doppelter Knall der beiden Druckwellen, Subbass, rollendes Echo."""
    out = [0.0] * int(4.2 * SR)
    add(out, burst(.36, r, 500, 5200, 1, [(0, 0), (.33, 1), (.36, 0)]), .35)
    for at, g in ((.36, 1), (.47, .8)):
        add(out, burst(.13, r, 5200, 700, .5, [(0, 0), (.001, 1), (.13, 0)]), 2.2 * g, at)
        add(out, drum(38, 1.8, r, 2.6, .4), 1.7 * g, at)
    add(out, burst(3.3, r, 1500, 70, .5, [(0, 0), (.02, 1), (.5, .5), (1.5, .2), (3.3, 0)]), 1.6, .4)
    for at, g in ((1, .4), (1.55, .28), (2.3, .16)):
        add(out, burst(1.2, r, 420, 90, .6, [(0, 0), (.09, 1), (1.2, 0)]), g * 1.6, at)
    return finish(reverb(out, .35, .87, tail=.4), .94, .05, 2.6)


def zap(r, start, end, dur, grit):
    n, phase, out = int(dur * SR), 0.0, []
    for i in range(n):
        t = i / SR
        f = end + (start - end) * math.exp(-t * 5.5 / dur)
        phase += TAU * f / SR
        out.append(math.tanh(2 * math.sin(phase + grit * math.sin(phase * .503))) * math.exp(-3.6 * t / dur) * min(1, t * 700))
    return out


def spaceBotShot(r):
    """Puls des Kapselroboters: tuerkis, rund, mit hellem Anschlag und Rueckstoss."""
    out = zap(r, 1750, 190, .3, .5)
    add(out, zap(r, 3400, 520, .12, .2), .35)
    add(out, drum(74, .24, r, 1.2, .3), .8)
    return finish(reverb(out, .16, tail=.16), .72, .02, 1.6)


def spaceRocket(r):
    """Rakete aus seinem Arm: Zuendung, dann Fauchen in die Ferne."""
    out = burst(1.1, r, 2600, 420, .6, [(0, 0), (.012, 1), (.2, .6), (1.1, 0)])
    add(out, burst(.8, r, 300, 130, .7, [(0, 0), (.02, 1), (.8, 0)]), 1.4)
    add(out, drum(62, .3, r, 1.4, .8), .9)
    return finish(reverb(out, .2, tail=.2), .78, .04, 1.7)


def alienShot(r):
    """Geschoss der Ausserirdischen: saeuerlich schnarrend, nach unten gezogen, zwei Toene reiben sich."""
    out = zap(r, 980, 105, .36, 2.2)
    add(out, zap(r, 1130, 131, .34, 1.4), .7)
    return finish(reverb(svf(out, 3200, .8), .22, tail=.18), .66, .02, 1.5)


def hullHit(r):
    """Treffer am Flugzeug: Blech, Funken, dumpfer Stoss."""
    out = [0.0] * int(1.1 * SR)
    add(out, knock([164, 391, 702, 1290, 2110], .11, r, .9), 1)
    add(out, drum(56, .7, r, 1.5, .8), 1.4)
    add(out, burst(.5, r, 3000, 600, .6, [(0, 0), (.002, 1), (.5, 0)]), .9)
    for _ in range(16):
        add(out, burst(.02, r, 5200, 3000, 1, [(0, 1), (.02, 0)]), r.uniform(.15, .5), .03 + .5 * r.random() ** 2)
    return finish(reverb(out, .24, tail=.25), .85, .03, 2)


def space_blast(r, base, dur):
    out = [0.0] * int(dur * SR)
    add(out, burst(.07, r, 6000, 1300, .5, [(0, 0), (.001, 1), (.07, 0)]), 1.8)
    add(out, drum(base, dur * .7, r, 2.2, .6), 1.9)
    add(out, burst(dur * .9, r, 2900, 110, .5, [(0, 0), (.01, 1), (dur * .15, .55), (dur * .45, .2), (dur * .9, 0)]), 1.9)
    for _ in range(int(16 * dur)):
        at = .06 + dur * .6 * r.random() ** 1.6
        add(out, burst(.03, r, 3900, 1500, .9, [(0, 1), (.03, 0)]), .5 * (1 - at / dur), at)
    return finish(reverb(out, .32, .84, tail=.35), .92, .05, 2.6)


def spaceBlast0(r):  # ein Jaeger platzt
    return space_blast(r, 52, 1.7)


def spaceBlast1(r):  # ein zweiter, heller
    return space_blast(r, 63, 1.4)


def spaceDoom(r):  # der entscheidende Treffer am Flugzeug
    out = [0.0] * int(4 * SR)
    add(out, space_blast(r, 34, 3.4), 1)
    add(out, knock([88, 171, 333, 610], .5, r, .8), .5, .02)
    add(out, zap(r, 520, 40, 1.5, 1.8), .25, .1)
    return finish(reverb(out, .3, .88, tail=.4), .95, .06, 1.8)


def alienHorn(r):
    """Das Mutterschiff erscheint: tiefer, schiefer Ruf aus zwei gegeneinander gleitenden Toenen."""
    n = int(3.4 * SR)
    out = [0.0] * n
    for m, slide, g in ((33, .9, 1), (39, -.7, .8), (45.4, .5, .4), (51, -1.1, .3)):
        phase = r.random()
        for i in range(n):
            t = i / SR
            f = 440 * 2 ** ((m + slide * math.sin(t * 1.4) - 69) / 12)
            phase = (phase + f / SR) % 1
            out[i] += (2 * phase - 1) * g * .3
    out = svf(out, curve([(0, 160), (.5, 1300), (1.8, 700), (3.4, 120)], n), 2.2)
    out = mul(out, curve([(0, 0), (.25, 1), (2.2, .8), (3.4, 0)], n))
    return finish(reverb(out, .45, .89, tail=.5), .85, .06, 1.7)


def reentryRoar(r):
    """Wiedereintritt: anschwellendes Tosen und Zittern der Huelle, 6 s."""
    n = int(6.2 * SR)
    swell = curve([(0, 0), (3.6, 1), (4.7, .9), (6.2, 0)], n)
    out = mul(svf(noise(n, r), curve([(0, 180), (3.6, 1500), (6.2, 260)], n), .6), swell)
    add(out, mul(svf(noise(n, r), 95, 1), swell), 3)
    add(out, [math.sin(TAU * 31 * i / SR) * (.6 + .4 * math.sin(TAU * 8.3 * i / SR)) * v for i, v in enumerate(swell)], .5)
    return finish(out, .8, .2, 1.5)


def botOverload(r):  # der Arm des Roboters laedt sich ueber sein Limit: anschwellendes Heulen, Knistern, Risse
    n = int(2.0 * SR)
    out, phase = [0.0] * n, 0.0
    swell = curve([(0, 0), (.2, .25), (1.6, 1), (1.95, .9), (2.0, 0)], n)
    for i in range(n):
        t = i / SR
        f = 90 + 900 * (t / 2) ** 2.4
        phase += TAU * f / SR
        out[i] = math.tanh(1.8 * math.sin(phase + 1.5 * math.sin(phase * .497))) * (.7 + .3 * math.sin(TAU * (6 + 14 * t) * t)) * swell[i] * .7
    for _ in range(40):
        at = 1.9 * r.random() ** .45
        add(out, burst(.025, r, 5200, 2400, 1, [(0, 1), (.025, 0)]), .2 + .6 * at / 2, at)
    return finish(reverb(out, .18, tail=.2), .82, .02, 1.7)


def botBeam(r):  # der Kanonenstrahl: Schlag, dann breites Droehnen
    out = [0.0] * int(2.1 * SR)
    add(out, drum(42, 1.2, r, 2.4, .5), 1.8)
    add(out, burst(.1, r, 6500, 900, .5, [(0, 0), (.001, 1), (.1, 0)]), 1.8)
    add(out, burst(1.8, r, 2400, 500, .7, [(0, 0), (.03, 1), (1.3, .8), (1.8, 0)]), 1.5)
    add(out, zap(r, 420, 110, 1.6, 2.4), .8)
    return finish(reverb(out, .3, .86, tail=.35), .93, .04, 2.0)


def botShutdown(r):  # sein System bricht zusammen: Knall, sinkende Toene, letzte Funken
    out = [0.0] * int(2.6 * SR)
    add(out, space_blast(r, 70, .9), .6)
    add(out, zap(r, 640, 38, 2.2, .8), .8, .15)
    for at in (.6, .95, 1.5, 2.15):
        add(out, burst(.05, r, 4200, 1600, 1, [(0, 1), (.05, 0)]), .6 * (1 - at / 2.8), at)
    return finish(reverb(out, .22, tail=.25), .85, .05, 1.6)


INTRO_MUSIC = [musicPeace, musicBattle, musicTragic]
INTRO_SOUNDS = [sonicBoom, spaceBotShot, spaceRocket, alienShot, hullHit, spaceBlast0, spaceBlast1, spaceDoom, alienHorn, reentryRoar, botOverload, botBeam, botShutdown]


# ---------------------------------------------------------------- Arena (KI-Plan 06)


def crowdBed(r):  # Schleife: volles Stadion zwischen den Hoehepunkten, Raunen mit einzelnen Rufen
    dur, more = 9.0, 1.0
    n = int((dur + more) * SR)
    out = mul(svf(noise(n, r), 520, 0.8, "bp"), wander(n, r, 1.1, 0.55, 1))
    add(out, mul(svf(noise(n, r), 1250, 1.1, "bp"), wander(n, r, 0.7, 0.3, 1)), 0.55)
    for _ in range(46):
        long, hz = r.uniform(0.25, 0.7), r.uniform(150, 330)
        add(out, voice(long, [(0, hz), (long * 0.3, hz * 1.25), (long, hz * 0.9)], [(620, 700, 5, 1), (1150, 1250, 7, 0.6)],
                       [(0, 0), (0.06, 1), (long, 0)], r), r.uniform(0.05, 0.14), r.uniform(0, dur + more - 0.8))
    return level(looped(reverb(out, 0.35, 0.85), dur, more), 0.55)


def crowdRoar(r):  # Jubel brandet auf: Rauschen, Rufe, Pfiffe und Klatschen, langes Ausklingen
    dur = 4.2
    n = int(dur * SR)
    swell = curve([(0, 0), (0.25, 0.7), (0.7, 1), (1.8, 0.75), (dur, 0)], n)
    out = mul(svf(noise(n, r), curve([(0, 480), (0.7, 900), (dur, 520)], n), 0.9, "bp"), swell)
    add(out, mul(svf(noise(n, r), 1900, 1.0, "bp"), swell), 0.45)
    for _ in range(40):
        long, hz = r.uniform(0.5, 1.4), r.uniform(190, 420)
        add(out, voice(long, [(0, hz * 0.85), (long * 0.3, hz * 1.2), (long, hz)], [(700, 760, 5, 1), (1200, 1100, 7, 0.7)],
                       [(0, 0), (0.1, 1), (long * 0.6, 0.8), (long, 0)], r), r.uniform(0.08, 0.2), r.uniform(0, 1.9))
    for _ in range(5):
        long, hz = r.uniform(0.25, 0.5), r.uniform(1900, 2700)
        add(out, sweep(long, [(0, hz), (long * 0.5, hz * 1.25), (long, hz * 1.05)], [(0, 0), (0.05, 1), (long, 0)], (1, 0.1)), 0.09, r.uniform(0.3, 2.4))
    add(out, mul(grains(n, r, 190, 900, 2600, (0.002, 0.007)), swell), 0.5)
    return finish(reverb(out, 0.3, 0.84, tail=0.4), 0.85, 0.05, 1.5)


def crowdChant(r):  # Schleife: Sprechchor ohne Worte, acht Schlaege mit Trommel und Klatschen
    beat = 0.5
    dur, more = 16 * beat, 0.5
    out = [0.0] * int((dur + more) * SR)
    tune = ((0, 1.5, 196), (1.5, 0.5, 220), (2, 1, 247), (3, 1, 196), (4, 1.5, 220), (5.5, 0.5, 247), (6, 1.6, 294),
            (8, 1.5, 294), (9.5, 0.5, 262), (10, 1, 247), (11, 1, 220), (12, 1, 196), (13, 1, 220), (14, 1.6, 196))
    for at, long, hz in tune:
        for k in range(11):
            d, f = long * beat * r.uniform(0.9, 1.02), hz * (0.5 if k % 2 else 1) * r.uniform(0.985, 1.015)
            add(out, voice(d, [(0, f * 0.97), (0.06, f), (d, f * 0.99)], [(480, 420, 5, 1), (880, 800, 7, 0.6), (2500, 2500, 8, 0.15)],
                           [(0, 0), (0.05, 1), (d * 0.8, 0.9), (d, 0)], r, 0.2, 0.05), 0.12, max(0, at * beat + r.uniform(0, 0.05)))
    for k in range(16):
        add(out, drum(74, 0.4, r, 0.5, 0.3), 0.55 if k % 4 == 0 else 0.25, k * beat)
        if k % 2:
            for _ in range(9):
                add(out, burst(0.05, r, 1500, 1100, 0.9, [(0, 0), (0.002, 1), (0.05, 0)]), 0.16, k * beat + r.uniform(0, 0.04))
    return level(looped(reverb(out, 0.34, 0.85), dur, more), 0.6)


def crowdHonk(r):  # Hupkonzert: sieben verschiedene Hupen im Fanrhythmus
    out = [0.0] * int(2.5 * SR)
    for k in range(7):
        low, lag = r.choice((277, 311, 349, 392, 440, 494)) * r.uniform(0.98, 1.02), r.uniform(0, 0.05)
        for at, long in ((0, 0.2), (0.3, 0.2), (0.6, 0.12), (0.76, 0.12), (0.92, 0.3), (1.4, 0.12), (1.56, 0.5)):
            add(out, mul(sweep(long, [(0, low), (long, low)], [(0, 0), (0.015, 1), (long - 0.03, 0.9), (long, 0)], (1, 0.8, 0.55, 0.4, 0.2)),
                         [1] * int(long * SR)), 0.09 + 0.02 * (k % 3), at + lag)
            add(out, sweep(long, [(0, low * 1.26), (long, low * 1.26)], [(0, 0), (0.015, 1), (long - 0.03, 0.9), (long, 0)], (1, 0.7, 0.4)), 0.08, at + lag)
    return finish(reverb(svf(out, 2900, 0.7), 0.3, 0.82, tail=0.3), 0.7, 0.02, 1.3)


def commentator(r, low, melody, dur):
    """Stadionsprecher: aufgeregte Silben aus grossen Lautsprechern mit Hall, bewusst unverstaendlich."""
    vowels = ((730, 1090), (530, 1840), (570, 840), (440, 1020), (660, 1720))
    out, at, k = [0.0] * int((dur + 0.5) * SR), 0.03, 0
    while at < dur - 0.25:
        last = at > dur - 0.75
        long = 0.55 if last else r.uniform(0.08, 0.15)
        a, b = vowels[r.randrange(5)], vowels[r.randrange(5)]
        hz = low * melody[k % len(melody)] * (1 + 0.25 * at / dur)
        add(out, voice(long, [(0, hz), (long * 0.5, hz * 1.12), (long, hz * 0.94)], [(a[0], b[0], 6, 1), (a[1], b[1], 9, 0.8), (2700, 2600, 8, 0.35)],
                       [(0, 0), (0.02, 1), (long * 0.7, 0.85), (long, 0)], r, 0.1, 0.12), 1, at)
        if r.random() < 0.4:
            add(out, burst(0.04, r, 4300, 3300, 1.2, [(0, 0), (0.008, 1), (0.04, 0)]), 0.3, at)
        at += long * 0.95 + 0.012
        k += 1
        if last:
            break
    out = svf(svf([math.tanh(2.2 * v) for v in out], 300, 0.8, "hp"), 3600, 0.8)
    echo = list(out)
    add(echo, out, 0.3, 0.17)
    return finish(reverb(echo, 0.25, 0.82, tail=0.5), 0.75, 0.02, 1.2)


def hostTalk0(r):  # begeistert
    return commentator(r, 165, (1, 1.15, 1.3, 1.1, 1.4, 1.2), 2.0)


def hostTalk1(r):  # staunend
    return commentator(r, 150, (1, 1, 1.25, 1.45, 1.3), 1.5)


def hostTalk2(r):  # erzaehlend
    return commentator(r, 138, (1.1, 1, 1.15, 0.95, 1.05, 1.2), 2.6)


def snackBell(r):  # Verkaufswagen: kurze Glockenmelodie mit Doppelhupe
    out = [0.0] * int(1.5 * SR)
    for k, f in enumerate((1047, 1319, 1568, 1319, 2093)):
        add(out, bell([f, f * 2.01, f * 3.02], 0.16, r), 0.5, 0.13 * k)
    for at in (0.78, 0.96):
        add(out, sweep(0.11, [(0, 520), (0.11, 540)], [(0, 0), (0.01, 1), (0.11, 0)], (1, 0.5, 0.3)), 0.25, at)
    return finish(reverb(out, 0.18, tail=0.2), 0.6)


def camHum(r):  # Schleife: vier kleine Rotoren einer Kameradrohne
    dur, more = 2.0, 0.5
    n = int((dur + more) * SR)
    air = svf(noise(n, r), 2300, 0.9, "bp")
    out = [0.16 * sum(math.sin(TAU * f * i / SR) + 0.4 * math.sin(TAU * 2 * f * i / SR) for f in (211, 214.5, 218, 223)) + 0.35 * air[i] * (0.7 + 0.3 * math.sin(TAU * 43 * i / SR)) for i in range(n)]
    return level(looped(out, dur, more), 0.45)


def showLift(r):  # Rakete steigt pfeifend auf
    out = burst(1.1, r, 900, 3400, 1.2, [(0, 0), (0.05, 1), (0.8, 0.4), (1.1, 0)])
    add(out, sweep(1.1, [(0, 700), (0.9, 2600), (1.1, 2700)], [(0, 0), (0.1, 0.5), (0.9, 0.3), (1.1, 0)], (1, 0.1)), 0.3)
    return finish(reverb(out, 0.25, tail=0.2), 0.5, 0.03)


def showBurst(r):  # Feuerwerk platzt: weicher Schlag, dann knisterndes Gold
    out = [0.0] * int(2.6 * SR)
    add(out, drum(58, 0.9, r, 1.2, 0.5), 1.3)
    add(out, burst(0.5, r, 1600, 300, 0.6, [(0, 0), (0.002, 1), (0.1, 0.4), (0.5, 0)]), 0.9)
    n = int(2.1 * SR)
    add(out, grains(n, r, 150, 2200, 6500, (0.0008, 0.003), curve([(0, 0), (0.15, 1), (2.1, 0)], n)), 0.5, 0.25)
    return finish(reverb(out, 0.4, 0.86, tail=0.5), 0.85, 0.05, 1.5)


def confettiPop(r):  # Konfettikanone: Druckluft und flatterndes Papier
    out = [0.0] * int(1.6 * SR)
    add(out, drum(120, 0.25, r, 0.9, 0.6), 1.0)
    add(out, burst(0.5, r, 3800, 900, 0.7, [(0, 0), (0.003, 1), (0.12, 0.35), (0.5, 0)]), 0.9)
    n = int(1.3 * SR)
    add(out, grains(n, r, 210, 2500, 5200, (0.001, 0.004), curve([(0, 0), (0.1, 1), (1.3, 0)], n)), 0.35, 0.1)
    return finish(reverb(out, 0.2, tail=0.2), 0.75)


ARENA_SOUNDS = [crowdBed, crowdRoar, crowdChant, crowdHonk, hostTalk0, hostTalk1, hostTalk2, snackBell, camHum, showLift, showBurst, confettiPop]


def measure(path):
    """Spitze, Lautheit, Gleichanteil, Sprung am Schleifenpunkt im Verhaeltnis zum ueblichen Schritt, Klangschwerpunkt."""
    with wave.open(path) as w:
        channels, rate = w.getnchannels(), w.getframerate()
        data = array.array("h", w.readframes(w.getnframes()))[::channels]
    x = [v / 32768 for v in data]
    n = len(x)
    peak, rms, mean = max(map(abs, x)), math.sqrt(sum(v * v for v in x) / n), sum(x) / n
    typical = sum(abs(x[i + 1] - x[i]) for i in range(0, n - 1, 7)) / max(1, len(range(0, n - 1, 7)))
    size, total, weighted = 1024, 0.0, 0.0
    for k in range(12):
        start = (n - size) * k // 12
        if start < 0:
            break
        frame = [x[start + i] * (0.5 - 0.5 * math.cos(TAU * i / size)) for i in range(size)]
        for i, v in enumerate(fft(frame)[: size // 2]):
            total += abs(v) ** 2
            weighted += abs(v) ** 2 * i * rate / size
    clipped = sum(1 for v in data if abs(v) >= 32767)
    return (os.path.basename(path)[:-4], n / rate, peak, rms, mean, abs(x[0] - x[-1]) / (typical or 1), weighted / (total or 1), clipped)


def main(args):
    here = os.path.dirname(os.path.abspath(__file__))
    folder = os.path.join(here, "..", "Unity", "Assets", "Resources")
    if "--out" in args:
        k = args.index("--out")
        folder = args[k + 1]
        del args[k : k + 2]
    with multiprocessing.Pool(min(8, os.cpu_count() or 1)) as pool:
        if "--measure" in args:
            print("%-20s %6s %6s %6s %8s %7s %6s %5s" % ("Klang", "s", "Spitze", "RMS", "DC", "Sprung", "Hz", "Clip"))
            for row in pool.imap(measure, sorted(glob.glob(os.path.join(folder, "*.wav")))):
                print("%-20s %6.2f %6.3f %6.3f %8.4f %7.1f %6.0f %5d" % row)
            return
        names = args or [f.__name__ for f in SOUNDS + NIGHT_SOUNDS + SAGA_SOUNDS + STORY_SOUNDS + TALE_SOUNDS + CELL_SOUNDS + RESCUE_SOUNDS + HOLO_SOUNDS + CINE_SOUNDS + EDIT_SOUNDS + CITY_SOUNDS + INTRO_MUSIC + INTRO_SOUNDS + ARENA_SOUNDS] + list(LEAF_STEPS)
        for name in pool.imap_unordered(write, [(n, folder) for n in names]):
            print("geschrieben:", name)


if __name__ == "__main__":
    main(sys.argv[1:])
