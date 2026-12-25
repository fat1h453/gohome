"""Baut Baeume, Farne, Graeser, Blueten, Wolken und Berge fuer Unity/Assets/Resources/PlantModels.bytes.

blender --background --factory-startup --python-exit-code 3 --python build_plants.py -- --out <PlantModels.bytes>

Jedes Modell ersetzt das gleichnamige aus Lumen.bytes. Drehpunkt, Stammradius, Stellflaeche, Hoehe und Kronenbreite
bleiben wie dort, weil Weltdaten, Kollision und Kamera darauf abgestimmt sind. Masse in Spielkoordinaten: x rechts,
y oben, z vorne, in Metern.

Baeume, Farne und Leuchtblumen gibt es zweimal: das volle Modell und mit angehaengtem "~" ein einfaches fuer mehr als
30 m Abstand und fuer Schatten (Rendering/Fernlicht.Batches.cs). Beide entstehen aus denselben Zufallszahlen und haben
deshalb denselben Umriss. Diese Namen darf build_far_models.py nicht noch einmal erzeugen.

Formensprache je Biom: Dschungel = flache Blattetagen und Leuchtkapseln, Herbst = runde Ahornballen und Saftlaternen,
Wasser = Kuppel mit haengenden Straengen, Schnee = gezackte Zweige mit Schneekappen, dazu ueberall sparsam Messing.
Der Shader laesst Farben leuchten, die hell gelb (rot und gruen ueber 0.75) oder hell tuerkis sind. Laub bleibt darunter.
"""
import argparse
import math
import os
import random
import sys

sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import lumen
from build_props import (AMBER, BARK, BRASS, COPPER, COPPER_DARK, CREAM, GLOW, GLOW_DEEP, NAVY, SNOW, SNOW_BLUE,
                         Model, arc, cross, mix, sub, unit)  # fmt: skip

TAU = math.tau
HONEY = (1.0, 0.88, 0.40)  # warmes Laternenlicht, satter als AMBER


def add(a, b, f=1.0):
    return tuple(p + q * f for p, q in zip(a, b))


def polar(w, r, y=0.0):
    return (r * math.sin(w), y, r * math.cos(w))


def clamp(v):
    return max(0.0, min(1.0, v))


# --- Bausteine --------------------------------------------------------------------------------------------


def blade(m, root, tip, width, colors, lift=0.12, belly=0.45):
    """Gefaltetes Blatt aus vier Dreiecken: Mittelrippe, linke Haelfte dunkel, rechte hell."""
    d = sub(tip, root)
    side = unit(cross(d, (0, 1, 0) if abs(unit(d)[1]) < 0.95 else (1, 0, 0)))
    up = cross(side, unit(d))
    if up[1] < 0:
        up = tuple(-v for v in up)
    mid = add(add(root, d, belly), up, width * lift * 2)
    for s, color in zip((-1, 1), colors):
        edge = add(add(root, d, belly * 0.9), side, s * width / 2)
        m.face([root, mid, edge], color, 0.05)
        m.face([mid, tip, edge], color, 0.05)


def card(m, root, tip, width, color):
    """Fernfassung eines Blatts: ein Dreieck."""
    side = unit(cross(sub(tip, root), (0.02, 1, 0.01)))
    m.face([add(root, side, -width / 2), tip, add(root, side, width / 2)], color, 0.05)


def star(m, centre, d, side, size, color):
    """Ahornblatt mit fuenf Spitzen in der Ebene aus d und side."""
    shape = ((0, 1.0), (0.2, 0.42), (0.8, 0.5), (0.36, 0.05), (0.6, -0.42), (0, -0.28))
    outline = [add(add(centre, side, x * size), d, y * size) for x, y in shape]
    outline += [add(add(centre, side, -x * size), d, y * size) for x, y in reversed(shape[1:5])]
    n = cross(side, d)
    middle = add(centre, n, size * 0.16)
    dark = mix(color, (0.2, 0.05, 0.08), 0.25)
    for i in range(0, 10, 2):
        a, tip, b = outline[i - 1], outline[i], outline[(i + 1) % 10]
        m.face([middle, a, tip], color if i < 5 else dark, 0.05)
        m.face([middle, tip, b], color if i < 5 else dark, 0.05)


def clump(m, centre, size, tones, core, kind, count, length, width, far, seed, reach=(0.96, -0.5)):
    """Blattballen: dunkler Kern, darauf Blaetter wie Schindeln. tones: (tief, hell) oder Liste solcher Paare."""
    m.rng, kept = random.Random(seed), m.rng
    pair = tones[seed % len(tones)]
    m.blob(centre, tuple(s * 0.94 for s in size), mix(core, pair[0], 0.75) if far else core, 0.1,
           mix(pair[0], pair[1], 0.75) if far else mix(core, pair[0], 0.6), 1, None, 0.07 if far else 0.17)  # fmt: skip
    for i in range(count):
        y = reach[0] + (reach[1] - reach[0]) * (i + 0.5) / count
        w, r = i * 2.39996 + seed, math.sqrt(1 - y * y)
        p = (r * math.sin(w), y, r * math.cos(w))
        jitter, scale, tone = m.rng.uniform(-0.25, 0.25), m.rng.uniform(0.8, 1.2), m.rng.random()
        if far and i % 3:
            continue
        n = unit(tuple(p[c] / size[c] for c in range(3)))
        away = unit(add(polar(w + jitter, 1), n, -sum(q * v for q, v in zip(polar(w + jitter, 1), n))))
        root = add(centre, tuple(p[c] * size[c] * 0.93 for c in range(3)))
        light = clamp(0.5 + 0.55 * y + (tone - 0.5) * 0.5)
        mine = tones[(seed + 1) % len(tones)] if (i * 7) % 9 == 0 else pair
        color = mix(mine[0], mine[1], light)
        if kind == "willow":
            d = unit(add(add(away, n, 0.35), (0, -1, 0), 0.5))
        else:
            d = unit(add(away, n, 0.42))
        long = length * scale * (1.3 if far else 1)
        if far:
            card(m, root, add(root, d, long * 0.75), width * 1.7, color)
        elif kind == "maple":
            side = unit(cross(n, d))
            star(m, add(root, d, long * 0.35), d, side, long * 0.62, color)
        else:
            tip = add(add(root, d, long), (0, -1, 0), long * 0.16)
            blade(m, root, tip, width * scale, (mix(color, core, 0.35), color))
    m.rng = kept


def trunk(m, path, radii, colors, ribs, depth, far, sides=10):
    """Gerippter Stamm. ribs/depth: Zahl und Tiefe der Laengsrippen, nach oben auslaufend."""
    count = 6 if far else sides
    rings = []
    for k, (p, r) in enumerate(zip(path, radii)):
        fade = depth * (1 - k / len(path))
        ring = []
        for i in range(count):
            w = i * TAU / count + k * 0.06
            ring.append(add(p, polar(w, r * (1 + fade * math.cos(ribs * w) + (0 if far else m.rng.uniform(-0.03, 0.03))))))
        rings.append(ring)
    m.rings(rings, colors, 0.07, False)


def roots(m, spots, colors, far):
    """Wurzelanlaeufe: (Winkel, Reichweite, Ansatzhoehe, Dicke)."""
    for w, reach, height, thick in spots:
        path = [polar(w, 0.3, height), polar(w + 0.05, reach * 0.48, height * 0.42), polar(w + 0.12, reach * 0.86, -0.12), polar(w + 0.16, reach - 0.1, -0.33)]
        if far:
            m.tube([path[0], path[3]], [thick, thick * 0.5], 3, colors, 0.05, False)
        else:
            m.tube(path, [thick * 0.8, thick, thick * 0.75, thick * 0.4], 6, colors, 0.07, False)


def limb(m, points, thick, color, far):
    if far:
        m.tube([points[0], points[-1]], [thick, thick * 0.45], 3, [color], 0.05, False)
        return
    line = arc(points, 2)
    m.tube(line, [thick * (1 - 0.62 * k / (len(line) - 1)) for k in range(len(line))], 5, [color], 0.07, False)


def band(m, centre, radius, height, metal, far, lens=None, turn=0.0, bolts=6):
    """Metallmanschette um einen Stamm, auf Wunsch mit rundem Leuchtauge."""
    if far:
        m.lathe([(radius, -height / 2), (radius, height / 2)], 6, [metal], centre, cap=False)
        return
    rim = mix(metal, (1, 0.8, 0.5), 0.12)
    m.lathe([(radius * 0.94, -height / 2 - 0.03), (radius * 1.05, -height / 2), (radius, -height / 2 + 0.05),
             (radius, height / 2 - 0.05), (radius * 1.05, height / 2), (radius * 0.94, height / 2 + 0.03)], 10,
            [rim, rim, metal, rim, rim], centre, cap=False)  # fmt: skip
    for i in range(bolts):
        at = add(centre, polar(turn + (i + 0.5) * TAU / bolts, radius))
        m.lathe([(0.035, -0.035), (0.035, 0.035)], 4, [rim], at)
    if lens:
        out = polar(turn, 1)
        for r, off, color in ((0.17, 0.0, metal), (0.17, 0.09, rim), (0.115, 0.1, lens)):
            at = add(centre, out, radius * 0.95 + off)
            side = (out[2], 0, -out[0])
            ring = [add(add(at, side, r * math.cos(q)), (0, 1, 0), r * math.sin(q)) for q in (j * TAU / 8 for j in range(8))]
            if off == 0:
                back = ring
            elif color == rim:
                m.rings([back, ring], [metal], 0.04, False)
                m.face(ring, NAVY)
            else:
                m.face(ring, color, 0)


def pod(m, at, size, shell, glow, far):
    """Haengende Leuchtkapsel mit Metallkappe."""
    if far:
        m.lathe([(0.0, -size * 1.6), (size, -size * 0.3), (0.0, size * 0.7)], 3, [glow], at, vary=0, cap=False)
        return
    m.lathe([(0.0, -size * 1.7), (size * 0.8, -size * 0.9), (size, -size * 0.1), (size * 0.62, size * 0.5)], 6, [glow], at, vary=0.03, cap=False)
    m.lathe([(size * 0.95, size * 0.34), (size * 0.6, size * 0.8), (size * 0.16, size * 1.05)], 6, [shell], at)
    if size > 0.12:
        # Laternenkaefig: sechs Streben und ein Bodenring
        for i in range(6):
            line = [add(at, polar(i * TAU / 6, size * f, size * y)) for f, y in ((1.0, 0.36), (1.07, -0.1), (0.87, -0.92))]
            m.tube(line, size * 0.075, 3, [shell], 0.05, False)
        m.lathe([(size * 0.86, -size * 0.86), (size * 0.9, -size * 1.02), (size * 0.5, -size * 1.34)], 6, [shell], at, cap=False)


def strand(m, top, drop, color, leaf, far, seed, count=4, glow=None, shell=COPPER):
    """Haengeranke mit Blaettchen, unten auf Wunsch eine Leuchtkapsel."""
    rng = random.Random(seed)
    sway = polar(rng.uniform(0, TAU), 0.12)
    end = add(add(top, (0, -1, 0), drop), sway)
    if far:
        card(m, top, end, 0.1, color)
        if glow:
            pod(m, end, 0.1, shell, glow, True)
        return
    line = arc([top, add(add(top, (0, -1, 0), drop * 0.5), sway, -0.6), end], 3)
    m.tube(line, 0.024, 3, [color], 0.05, False)
    for i in range(count):
        p = line[1 + i * (len(line) - 2) // count]
        w = i * 2.5 + seed
        blade(m, p, add(p, (math.sin(w) * 0.24, -0.26, math.cos(w) * 0.24)), 0.14, (mix(leaf, (0, 0, 0), 0.25), leaf))
    if glow:
        pod(m, end, 0.1, shell, glow, False)


# --- Baeume -----------------------------------------------------------------------------------------------


def canopy(index, far):
    """Die drei Waldbaeume. 0 Dschungel, 1 Herbst, 2 Wasser."""
    m = Model("canopy%d" % index + ("~" if far else ""), 70 + index)
    bark = ((0.24, 0.17, 0.22), (0.37, 0.21, 0.16), (0.20, 0.21, 0.24))[index]
    bright = ((0.36, 0.25, 0.27), (0.50, 0.31, 0.21), (0.32, 0.35, 0.34))[index]
    top = ((0.18, 4.3, 0.1), (0.05, 4.4, -0.05), (-0.1, 4.2, 0.12))[index]
    path = arc([(0, -0.4, 0), (0, 0.5, 0), (0.05, 1.7, -0.04), (0.02, 3.0, 0.05), top], 2)
    radii = [0.80, 0.66, 0.53, 0.47, 0.44, 0.42, 0.40, 0.37, 0.30]
    trunk(m, path, radii, [bark, mix(bark, bright, 0.5), bark], (5, 4, 6)[index], (0.10, 0.06, 0.13)[index], far)
    spots = [(i * TAU / 6 + m.rng.uniform(-0.2, 0.2), m.rng.uniform(1.5, 1.86), m.rng.uniform(0.75, 1.05), m.rng.uniform(0.2, 0.27)) for i in range(6)]
    roots(m, spots, [bright, bark, bark], far)

    if index == 0:
        core, leaf = (0.06, 0.25, 0.19), [((0.07, 0.34, 0.23), (0.30, 0.68, 0.33)), ((0.05, 0.30, 0.27), (0.17, 0.61, 0.40)), ((0.13, 0.39, 0.20), (0.48, 0.74, 0.32))]
        balls = [(0.4, 3.0, 5.05, (1.8, 0.72, 1.75)), (1.45, 3.05, 5.55, (1.65, 0.70, 1.8)), (2.5, 2.95, 5.0, (1.75, 0.72, 1.7)),
                 (3.55, 3.1, 5.45, (1.8, 0.75, 1.75)), (4.6, 2.7, 5.1, (1.7, 0.70, 1.8)), (5.6, 3.15, 5.7, (1.65, 0.70, 1.65)),
                 (0.9, 2.1, 7.0, (2.1, 0.82, 2.0)), (3.0, 2.2, 6.9, (2.0, 0.80, 2.1)), (5.1, 2.0, 7.15, (2.1, 0.80, 1.9)),
                 (0.0, 0.0, 6.2, (2.1, 0.9, 2.1)), (1.9, 0.75, 8.55, (2.15, 0.86, 2.0))]  # fmt: skip
        args = ("broad", 70, 1.12, 0.60, (0.96, -0.62))
    elif index == 1:
        core, leaf = (0.50, 0.19, 0.12), [((0.72, 0.24, 0.13), (1.0, 0.46, 0.16)), ((0.78, 0.36, 0.12), (1.0, 0.65, 0.20)), ((0.64, 0.17, 0.15), (0.96, 0.31, 0.18)), ((0.78, 0.48, 0.15), (0.98, 0.70, 0.25))]
        balls = [(0.2, 3.3, 5.75, (1.65, 1.35, 1.6)), (1.5, 3.7, 6.35, (1.75, 1.45, 1.7)), (2.8, 3.0, 5.7, (1.6, 1.3, 1.6)),
                 (3.9, 3.35, 6.4, (1.7, 1.45, 1.6)), (5.2, 3.4, 5.85, (1.65, 1.35, 1.65)), (0.0, 0.0, 6.3, (1.9, 1.7, 1.9)),
                 (0.8, 1.75, 7.85, (1.75, 1.45, 1.7)), (3.3, 1.6, 7.95, (1.8, 1.4, 1.75)), (5.4, 1.8, 7.6, (1.6, 1.35, 1.6))]  # fmt: skip
        args = ("maple", 44, 1.22, 0.62, (0.95, -0.86))
    else:
        core, leaf = (0.05, 0.18, 0.23), [((0.05, 0.25, 0.30), (0.17, 0.54, 0.50)), ((0.06, 0.30, 0.33), (0.30, 0.62, 0.52)), ((0.05, 0.21, 0.30), (0.13, 0.46, 0.50))]
        balls = [(i * TAU / 7 + 0.2, 2.95 + 0.25 * (i % 2), 5.75 + 0.3 * (i % 3), (1.55, 1.05, 1.5)) for i in range(7)]
        balls += [(i * TAU / 4 + 0.7, 1.9, 7.55 + 0.2 * (i % 2), (1.85, 1.0, 1.8)) for i in range(4)] + [(0.0, 0.0, 8.5, (1.75, 0.82, 1.75)), (0.0, 0.0, 6.4, (2.0, 1.0, 2.0))]
        args = ("willow", 60, 1.1, 0.38, (0.95, -0.55))
    for i, (w, r, y, size) in enumerate(balls):
        centre = add(polar(w, r, y), (0.25, 0, 0.2))
        clump(m, centre, size, leaf, core, *args[:4], far, index * 40 + i * 3 + i // 3, args[4])
        if r > 2.6:
            start = path[-1 - i % 3]
            limb(m, [add(start, (0, -0.25, 0)), add(polar(w, r * 0.45, (start[1] + y) / 2 - 0.05), (0.1, 0, 0.1)), add(centre, (0, -size[1] * 0.3, 0))], 0.21, mix(bark, bright, 0.35), far)
    limb(m, [top, (0.2, 5.8, 0.15), (0.3, 7.6, 0.2)], 0.3, bark, far)

    if index == 0:
        band(m, path[3], 0.53, 0.2, COPPER, far, GLOW, 0.9)
        for i, (w, r, y, drop) in enumerate(((0.5, 4.3, 4.85, 1.9), (1.7, 4.4, 5.2, 1.3), (2.6, 4.1, 4.75, 1.1), (3.7, 4.4, 5.1, 2.1), (4.8, 3.9, 4.8, 1.4), (5.7, 4.2, 5.4, 1.5))):
            strand(m, add(polar(w, r, y), (0.2, 0, 0.2)), drop, (0.16, 0.34, 0.20), (0.22, 0.52, 0.27), far, i, 4, GLOW if i % 2 == 0 else None)
    elif index == 1:
        # Zapfhahn mit Saftlaterne an der Manschette
        band(m, path[3], 0.53, 0.16, BRASS, far, None, 0.9)
        out = polar(0.9, 1)
        hook = add(path[3], out, 0.86)
        limb(m, [add(path[3], out, 0.42), add(add(path[3], out, 0.72), (0, 0.06, 0)), hook], 0.045, BRASS, far)
        pod(m, add(hook, (0, -0.26, 0)), 0.15, BRASS, HONEY, far)
        for i, (w, r) in enumerate(((2.2, 3.4), (4.4, 3.1))):
            strand(m, polar(w, r, 4.75), 0.55, (0.42, 0.24, 0.17), (0.80, 0.36, 0.15), far, i, 1, HONEY, BRASS)
    else:
        band(m, path[4], 0.47, 0.13, COPPER, far, GLOW, 2.2)
        for i in range(15):
            w = i * TAU / 15 + 0.1
            r = 3.95 + 0.4 * math.sin(i * 2.3)
            strand(m, add(polar(w, r, 5.35 + 0.15 * (i % 3)), (0.25, 0, 0.2)), 1.2 + 0.75 * ((i * 7) % 5) / 4 + 0.5 * (i % 4 == 1), (0.14, 0.36, 0.36), (0.20, 0.54, 0.48), far, i, 3, GLOW if i % 5 == 0 else None)
    return m


def palm_frond(m, root, w, rise, length, width, tones, far, fall=1.0, cuts=9):
    """Palmwedel: gebogene Rippe mit einzelnen, am Ansatz ueberlappenden Fiedern."""
    out, side = polar(w, 1), (math.cos(w), 0, -math.sin(w))
    spine = []
    for k in range(cuts + 1):
        t = k / cuts
        spine.append(add(add(root, out, length * t * (1 - 0.13 * t)), (0, 1, 0), length * (rise * t - fall * t * t)))
    if far:
        for s, color in ((-1, tones[0]), (1, tones[1])):
            for a, b, u in ((0, 3, 0.75), (2, 5, 1.05), (4, 7, 1.0), (6, 9, 0.75)):
                tip = add(add(spine[b], out, length * 0.05), side, s * width * u)
                m.face([spine[a], spine[b], add(tip, (0, -0.42 * width * u, 0))], color, 0.05)
        return
    m.tube([spine[0], spine[3], spine[6], spine[9]], [0.05, 0.04, 0.026, 0.01], 3, [mix(tones[1], BRASS, 0.35)], 0.04, False)
    for k in range(cuts):
        t = (k + 0.6) / cuts
        reach = width * (0.62 + 1.1 * t) * math.sqrt(max(0, 1 - t**3)) + 0.05
        for s, color in ((-1, tones[0]), (1, tones[1])):
            tip = add(add(spine[k], out, length / cuts * (1.5 + t)), side, s * reach)
            tip = add(tip, (0, spine[min(cuts, k + 2)][1] - spine[k][1] - 0.42 * reach, 0))
            m.face([spine[k], spine[k + 1], tip], color, 0.09)
            low = add(mix(spine[k], tip, 0.55), (0, -0.03, 0))
            m.face([spine[k], tip, add(low, out, -length / cuts * 0.28)], mix(color, tones[0], 0.5), 0.09)
    blade(m, spine[-2], add(spine[-1], sub(spine[-1], spine[-2]), 0.6), 0.16, tones)


def palm(far):
    """Kuestenpalme mit Kupferringen am Stamm und Laternenfrucht."""
    m = Model("palm" + ("~" if far else ""), 81)
    path = arc([(0, -0.18, 0), (0.03, 1.0, 0), (0.2, 2.5, 0.02), (0.5, 3.8, 0), (0.8, 4.85, 0)], 3)
    bark, light = (0.38, 0.23, 0.17), (0.58, 0.38, 0.23)
    if far:
        m.tube(path[::3], [0.3, 0.28, 0.27, 0.25, 0.22], 6, [mix(bark, light, 0.4)], 0.05, False)
    else:
        for k in range(len(path) - 1):
            a, b, r = path[k], path[k + 1], 0.29 - 0.006 * k
            metal = k in (3, 8)
            tone = COPPER if metal else (light if k % 2 else bark)
            m.tube([a, mix(a, b, 0.72), add(b, sub(b, a), 0.06)], [r * 0.86, r * (1.0 if metal else 1.1), r * 0.92], 8, [tone, mix(tone, bark, 0.45)], 0.08, False)
    head = path[-1]
    tones = [((0.17, 0.35, 0.21), (0.38, 0.53, 0.24)), ((0.12, 0.31, 0.22), (0.30, 0.48, 0.25)), ((0.26, 0.42, 0.20), (0.50, 0.60, 0.26))]
    for i in range(13):
        upper = i >= 8
        w = i * TAU / 8 + 0.2 if not upper else (i - 8) * TAU / 5 + 0.5
        length = (3.6 + 0.3 * (i % 3) + 0.2 * math.sin(w)) if not upper else 3.1 + 0.2 * (i % 2)
        palm_frond(m, add(head, polar(w, 0.12, 0.08)), w, 0.56 if not upper else 1.3, length, 0.54, tones[i % 3], far, 0.86 if not upper else 1.02)
    if far:
        m.blob(add(head, (0, -0.15, 0)), (0.42, 0.26, 0.42), bark, detail=0)
        return m
    m.lathe([(0.24, -0.3), (0.33, -0.05), (0.16, 0.3), (0.04, 0.75)], 7, [light, mix(light, tones[2][1], 0.5), tones[2][1]], head)
    for i in range(5):
        at = add(head, polar(i * TAU / 5 + 0.4, 0.38, -0.24 - 0.06 * (i % 2)))
        if i == 2:
            pod(m, at, 0.17, COPPER, HONEY, False)
        else:
            m.blob(at, (0.18, 0.21, 0.18), (0.36, 0.22, 0.15), 0.06, (0.52, 0.34, 0.2), 1)
    return m


def pine(far):
    """Schneetanne: gezackte Zweige mit eigener Schneekappe, je Etage versetzt."""
    m = Model("pine" + ("~" if far else ""), 82)
    dark, needle, tip_tone = (0.05, 0.17, 0.22), (0.08, 0.27, 0.31), (0.15, 0.40, 0.42)
    m.tube([(0, -0.22, 0), (0, 2.2, 0), (0, 5, 0)], [0.375, 0.33, 0.16], 6 if far else 8, [(0.27, 0.18, 0.20)], 0.08, False)
    levels = 10
    for k in range(levels):
        t = k / (levels - 1)
        y, radius = 1.52 + 6.55 * t**0.93, 2.5 * (1 - t) ** 0.92 + 0.32
        count, rise = max(5, round(14 - 9 * t)), 0.62 + 0.32 * (1 - t)
        # dunkler Innenkegel, damit man nicht durch die Zweige sieht
        m.lathe([(radius * 0.62, 0.12), (0.05, rise + 0.22 * (1 - t))], 5 if far else 9, [dark], (0, y, 0), k * 0.5, 0.05, cap=False)
        for i in range(count):
            w = i * TAU / count + k * 0.55 + m.rng.uniform(-0.08, 0.08)
            reach = radius * m.rng.uniform(0.9, 1.04)
            out, side = polar(w, 1), (math.cos(w), 0, -math.sin(w))
            half = max(0.17, math.pi * reach / count * 0.94)

            def at(s, u, lift=0.0):
                """Punkt auf dem Zweig: s laengs 0-1, u seitlich."""
                return add(add(add((0, y, 0), out, reach * s), side, u * half), (0, 1, 0), rise * (1 - s) ** 1.35 + lift - 0.16 * abs(u) + 0.09 * s * s)

            if far:
                for u, color in ((-1, needle), (1, tip_tone)):
                    m.face([at(0.12, 0), at(1, 0), at(0.66, u)], color, 0.06)
                m.face([at(0.1, 0, 0.06), at(0.6, -0.62, 0.08), at(0.9, 0, 0.06), at(0.6, 0.62, 0.08)], mix(SNOW, SNOW_BLUE, 0.35), 0.05)
                continue
            teeth = [(0.42, 0.62), (0.44, 0.40), (0.68, 1.0), (0.68, 0.56), (0.9, 0.72), (0.86, 0.30)] if k < 8 else [(0.6, 0.9), (0.62, 0.4)]
            for u, color in ((-1, needle), (1, mix(needle, tip_tone, 0.5))):
                line = [at(0.05, 0)] + [at(s, u * v, -0.05) for s, v in teeth] + [at(1, 0)]
                for a in range(len(line) - 1):
                    middle = at(0.1 + 0.75 * a / (len(line) - 1), 0, 0.02)
                    m.face([middle, line[a], line[a + 1]], tip_tone if a % 2 == 0 and a else color, 0.08)
            snow = mix(SNOW, SNOW_BLUE, m.rng.uniform(0, 0.5))
            peak = at(0.52, 0, 0.13)
            rim = [at(0.1, 0, 0.05), at(0.5, -0.5, 0.05), at(0.73, -0.55, 0.05), at(0.93, 0, 0.03), at(0.73, 0.55, 0.05), at(0.5, 0.5, 0.05)]
            for a in range(6):
                m.face([peak, rim[a], rim[(a + 1) % 6]], snow if a > 2 else mix(snow, SNOW_BLUE, 0.6), 0.03)
    m.lathe([(0.27, -0.42), (0.13, 0.08), (0.0, 0.62)], 5 if far else 7, [SNOW_BLUE, SNOW], (0, 8.5, 0), cap=False)
    # Wetterring und Lichter
    if not far:
        m.lathe([(0.40, 0.42), (0.42, 0.45), (0.42, 0.56), (0.40, 0.59)], 8, [BRASS], cap=False)
        for i in range(7):
            t = 0.08 + i * 0.12
            w, r = i * 2.4 + 0.4, (2.5 * (1 - t) ** 0.92 + 0.32) * 0.86
            pod(m, polar(w, r, 1.52 + 6.55 * t**0.93 - 0.1), 0.075, BRASS, HONEY, False)
    return m


def banana_leaf(m, root, w, rise, length, width, tones, far, fall):
    """Breites Blatt mit eingerissenem Rand."""
    out, side = polar(w, 1), (math.cos(w), 0, -math.sin(w))
    parts = 4 if far else 9
    spine = [add(add(root, out, length * t * (1 - 0.18 * t)), (0, 1, 0), length * (rise * t - fall * t * t)) for t in (k / parts for k in range(parts + 1))]
    if not far:
        m.tube(spine[::3], [0.075, 0.05, 0.035, 0.012], 4, [mix(tones[1], CREAM, 0.25)], 0.04, False)

    def edge(k, s, notch=0.0):
        t = k / parts
        e = width * math.sin(math.pi * clamp(0.1 + 0.88 * t)) ** 0.7 * (1 - notch)
        return add(add(spine[k], side, s * e), (0, -0.32 * e * (1 + t), 0))

    for s, color in ((-1, tones[0]), (1, tones[1])):
        for k in range(1 if not far else 0, parts):
            a, b = edge(k, s), edge(k + 1, s, 0.0 if far else (0.22 if k % 2 else 0.05))
            if k == parts - 1:
                b = spine[-1]
            m.face([spine[k], spine[k + 1], b], mix(color, tones[0], 0.3), 0.08)
            m.face([spine[k], b, a], color, 0.08)


def plantain(far):
    """Bananenstaude am Gorillaplatz mit vollen Fruchtstaenden und Erntering."""
    m = Model("plantain" + ("~" if far else ""), 83)
    path = arc([(0, -0.05, 0), (0.06, 1.3, 0), (0.22, 3.0, 0), (0.42, 4.6, 0.02)], 3)
    green, husk, husk_light = (0.46, 0.53, 0.24), (0.42, 0.33, 0.18), (0.62, 0.54, 0.26)
    if far:
        m.tube(path[::3], [0.36, 0.33, 0.29, 0.22], 6, [husk, husk_light, green], 0.05, False)
    else:
        for k in range(len(path) - 1):
            a, b, r = path[k], path[k + 1], 0.355 - 0.013 * k
            tone = mix(husk if k % 2 else husk_light, green, k / 14)
            m.tube([a, mix(a, b, 0.75), add(b, sub(b, a), 0.05)], [r * 0.9, r * 1.06, r * 0.9], 8, [tone, mix(tone, husk, 0.5)], 0.08, False)
            for i in range(3):
                w = i * TAU / 3 + k * 1.2
                p = add(mix(a, b, 0.6), polar(w, r * 0.98))
                blade(m, p, add(p, polar(w, 0.09, 0.34)), 0.2, (husk, mix(husk_light, green, 0.3)))
    band(m, path[3], 0.375, 0.13, COPPER, far, None, bolts=5)
    head = path[-1]
    tones = [((0.36, 0.48, 0.19), (0.58, 0.68, 0.26)), ((0.28, 0.44, 0.20), (0.48, 0.62, 0.25)), ((0.44, 0.52, 0.20), (0.66, 0.70, 0.30))]
    for i in range(10):
        upper = i >= 6
        w = i * TAU / 6 + 0.35 if not upper else (i - 6) * TAU / 4 + 0.1
        banana_leaf(m, add(head, polar(w, 0.1)), w, 1.1 if not upper else 1.95, 4.35 if not upper else 3.7, 0.62 if not upper else 0.52, tones[i % 3], far, 1.12 if not upper else 1.2)
    # Fruchtstaende haengen seitlich am Stiel, unten die Bluetenknospe
    yellow, gold = (0.93, 0.71, 0.16), (0.80, 0.55, 0.12)
    for b, w in enumerate((0.5, 2.6, 4.7)):
        hang = add(head, polar(w, 1.02, -0.5))
        limb(m, [add(head, (0, -0.1, 0)), add(head, polar(w, 0.65, 0.28)), add(hang, (0, 0.15, 0))], 0.08, green, far)
        if far:
            m.lathe([(0.3, 0.3), (0.66, 0.0), (0.52, -0.9), (0.12, -1.3)], 7, [yellow, yellow, gold], hang, b)
            m.lathe([(0.1, -1.4), (0.14, -1.65), (0.0, -1.95)], 3, [(0.45, 0.13, 0.28)], hang, cap=False)
            continue
        m.tube([add(hang, (0, 0.15, 0)), add(hang, (0, -1.5, 0))], [0.07, 0.04], 5, [husk], 0.05, False)
        for tier in range(5):
            count, size = 9 - tier // 2, 1.0 - 0.09 * tier
            for i in range(count):
                q = i * TAU / count + tier * 0.35 + b
                y = 0.02 - tier * 0.27
                curve = [add(hang, polar(q, 0.08, y - 0.04)), add(hang, polar(q, 0.40 * size, y - 0.12)), add(hang, polar(q, 0.60 * size, y + 0.07)), add(hang, polar(q, 0.62 * size, y + 0.29))]
                ripe = mix(gold, yellow, m.rng.uniform(0.35, 1))
                m.tube(curve, [0.04, 0.105, 0.1, 0.025], 4, [ripe, ripe, mix(ripe, green, 0.3)], 0.06, False)
        bud = add(hang, (0, -1.62, 0))
        m.lathe([(0.05, 0.14), (0.15, 0.0), (0.12, -0.2), (0.0, -0.42)], 6, [(0.55, 0.16, 0.32), (0.45, 0.12, 0.28)], bud, cap=False)
        for i in range(3):
            q = i * TAU / 3 + b
            blade(m, add(bud, polar(q, 0.06, 0.1)), add(bud, polar(q, 0.32, -0.12)), 0.2, ((0.45, 0.12, 0.28), (0.66, 0.22, 0.38)))
        m.lathe([(0.09, 0.0), (0.09, 0.08)], 6, [COPPER], add(hang, (0, 0.12, 0)), cap=False)
    return m


# --- Farne, Blueten, Seerose ------------------------------------------------------------------------------


def fern(index, far):
    """Bodenpflanzen. 0 Helikonie im Dschungel, 1 Farnkraut mit Lampionfrucht im Herbst, 2 Kannenpflanze am Wasser."""
    m = Model("fern%d" % index + ("~" if far else ""), 90 + index)
    if index == 0:
        tones = [((0.09, 0.37, 0.23), (0.25, 0.64, 0.33)), ((0.14, 0.43, 0.20), (0.44, 0.70, 0.30)), ((0.06, 0.32, 0.29), (0.17, 0.55, 0.41))]
        for i in range(13):
            w, inner = i * 2.39996, i > 8
            m.leaf(polar(w, 0.05, -0.12), w, 1.18 if inner else m.rng.uniform(0.62, 0.92), m.rng.uniform(0.78, 0.9) if inner else m.rng.uniform(1.0, 1.16),
                   0.18 if inner else 0.25, tones[i % 3], 0.18 if inner else 0.42, 2 if far else 5)  # fmt: skip
        red, tip = (0.80, 0.24, 0.18), (0.95, 0.60, 0.24)
        for i, (w, r, h) in enumerate(((0.6, 0.17, 0.62), (2.9, 0.22, 0.44), (4.7, 0.15, 0.52))):
            foot, top = polar(w, 0.05, -0.12), polar(w, r, h)
            m.tube([foot, top, add(top, polar(w, 0.06, 0.3))], [0.028, 0.024, 0.012], 3, [(0.20, 0.42, 0.22)], 0.05, False)
            out = polar(w + 1.57, 1)
            for k in range(2 if far else 5):
                s = -1 if k % 2 else 1
                p = add(top, polar(w, 0.012 * k, 0.065 * k))
                end = add(p, (out[0] * s * (0.25 - 0.03 * k), 0.1, out[2] * s * (0.25 - 0.03 * k)))
                if far:
                    card(m, p, end, 0.13, red)
                else:
                    blade(m, p, end, 0.105, (red, mix(red, tip, 0.45)))
                    blade(m, mix(p, end, 0.35), add(mix(p, end, 0.75), (0, 0.075, 0)), 0.045, (tip, tip))
            if not far:
                pod(m, add(top, polar(w, 0.07, 0.34)), 0.032, COPPER, GLOW, False)
    elif index == 1:
        tones = [((0.44, 0.19, 0.12), (0.72, 0.33, 0.14)), ((0.52, 0.30, 0.12), (0.80, 0.53, 0.19)), ((0.36, 0.13, 0.12), (0.58, 0.22, 0.14))]
        for i in range(11):
            w, length = i * 2.39996, m.rng.uniform(0.98, 1.2) * (0.86 if i > 7 else 1)
            rise, fall = (1.35, 0.62) if i > 7 else (m.rng.uniform(0.75, 1.0), 0.62)
            out, side = polar(w, 1), (math.cos(w), 0, -math.sin(w))
            steps = 3 if far else 8
            spine = [add(add((0, -0.12, 0), out, length * t * 0.95), (0, 1, 0), length * (rise * t - fall * t * t)) for t in (k / steps for k in range(steps + 1))]
            for k in range(steps):
                t = (k + 0.5) / steps
                reach = 0.33 * math.sin(math.pi * (0.22 + 0.74 * t))
                for s, color in zip((-1, 1), tones[i % 3]):
                    tip = add(add(mix(spine[k], spine[k + 1], 1.1), side, s * reach), (0, -0.05, 0))
                    m.face([spine[k], spine[k + 1], tip], color, 0.1)
                    if not far and 0 < k:
                        m.face([mix(spine[k], spine[k + 1], 0.2), add(mix(spine[k], tip, 0.62), out, -0.05), tip], mix(color, tones[i % 3][0], 0.5), 0.1)
        for i, (w, r, h) in enumerate(((0.3, 0.2, 1.0), (2.5, 0.3, 0.82), (4.4, 0.24, 0.92))):
            top = polar(w, r, h)
            stem = [polar(w, 0.04, -0.12), polar(w, r * 0.5, h * 0.8), top, polar(w, r + 0.15, h - 0.02)]
            if far:
                m.tube(stem[::3], 0.02, 3, [(0.46, 0.27, 0.16)], 0.05, False)
                m.lathe([(0.0, -0.22), (0.1, -0.08), (0.0, 0.04)], 4, [(0.95, 0.46, 0.16)], stem[-1], cap=False)
                continue
            m.tube(stem, [0.024, 0.02, 0.016, 0.01], 3, [(0.46, 0.27, 0.16)], 0.05, False)
            # Lampion: acht Streifen in zwei Tonwerten, unten offen mit Licht
            profile = ((0.025, 0.03), (0.085, -0.03), (0.105, -0.11), (0.075, -0.19))
            for k in range(8):
                q, v = k * TAU / 8, (k + 1) * TAU / 8
                tone = (0.90, 0.36, 0.12) if k % 2 else (0.97, 0.56, 0.19)
                for (r1, y1), (r2, y2) in zip(profile, profile[1:]):
                    m.face([add(stem[-1], polar(q, r1, y1)), add(stem[-1], polar(v, r1, y1)), add(stem[-1], polar(v, r2, y2)), add(stem[-1], polar(q, r2, y2))], mix(tone, (1, 0.7, 0.25), -y2), 0.04)
            m.lathe([(0.07, -0.18), (0.0, -0.225)], 8, [HONEY], stem[-1], vary=0, cap=False)
            m.lathe([(0.05, 0.015), (0.05, 0.045)], 5, [BRASS], stem[-1])
    else:
        tones = [((0.06, 0.26, 0.31), (0.15, 0.48, 0.44)), ((0.16, 0.40, 0.36), (0.46, 0.68, 0.50)), ((0.05, 0.22, 0.32), (0.10, 0.38, 0.42))]
        for i in range(12):
            w = i * 2.39996
            m.leaf(polar(w, 0.05, -0.12), w, m.rng.uniform(0.7, 1.15), m.rng.uniform(1.0, 1.2), 0.135, tones[i % 3], m.rng.uniform(0.35, 0.6), 2 if far else 5, 0.3)
        pink, pale = (0.62, 0.36, 0.52), (0.86, 0.62, 0.72)
        for i, (w, r, h, s) in enumerate(((0.9, 0.24, 0.66, 1.0), (3.0, 0.28, 0.5, 0.85), (5.0, 0.2, 0.4, 0.75))):
            at = polar(w, r, h)
            m.tube([polar(w, 0.05, -0.12), polar(w, r + 0.05, h * 0.4), at], [0.026, 0.022, 0.03], 3, [(0.12, 0.34, 0.34)], 0.05, False)
            if far:
                m.lathe([(0.03, 0), (0.09 * s, 0.2 * s), (0.13 * s, 0.38 * s)], 4, [pink, pale], at, cap=False)
                card(m, add(at, polar(w + math.pi, 0.1 * s, 0.36 * s)), add(at, polar(w, 0.12 * s, 0.56 * s)), 0.16, pale)
                continue
            m.lathe([(0.03 * s, 0), (0.09 * s, 0.1 * s), (0.085 * s, 0.26 * s), (0.135 * s, 0.38 * s), (0.17 * s, 0.37 * s)], 7, [mix(pink, tones[0][1], 0.5), pink, pink, pale], at, cap=False)
            m.lathe([(0.09 * s, 0.31 * s), (0.0, 0.29 * s)], 7, [GLOW], at, vary=0, cap=False)
            back = add(at, polar(w + math.pi, 0.13 * s, 0.37 * s))
            blade(m, back, add(at, polar(w, 0.12 * s, 0.6 * s)), 0.26 * s, (pink, pale))
            m.lathe([(0.037 * s, -0.02), (0.037 * s, 0.025)], 5, [COPPER], at, cap=False)
    return m


def bloom(far):
    """Leuchtblume: drei Gluehkelche auf Stielen mit Kupferfassung."""
    m = Model("bloom" + ("~" if far else ""), 95)
    stem, sepal, sepal_light = (0.08, 0.36, 0.38), (0.13, 0.38, 0.60), (0.26, 0.60, 0.80)
    for i, (x, z, h, s) in enumerate(((0.14, 0.2, 1.12, 1.0), (-0.3, 0.06, 0.72, 0.86), (0.2, -0.14, 0.44, 0.68))):
        at = (x, h, z)
        m.tube(arc([(x * 0.3, -0.14, z * 0.3), (x * 0.95, h * 0.45, z * 0.7), at], 1 if far else 2), 0.055 * s + 0.01, 4 if far else 6, [stem, mix(stem, sepal, 0.4)], 0.06, False)
        bulb = [(0.05, 0.0), (0.17, 0.2), (0.18, 0.38), (0.10, 0.6), (0.0, 0.7)]
        if far:
            m.lathe([(a * s, b * s) for a, b in bulb[::2]], 5, [GLOW, (0.80, 1.0, 1.0)], at, vary=0, cap=False)
        else:
            m.lathe([(a * s, b * s) for a, b in bulb], 8, [GLOW_DEEP, GLOW, GLOW, (0.80, 1.0, 1.0)], at, i, 0.03, cap=False)
            m.lathe([(0.085 * s, -0.1 * s), (0.105 * s, -0.06 * s), (0.105 * s, 0.0), (0.075 * s, 0.05 * s)], 8, [COPPER, COPPER_DARK, COPPER], at)
        for k in range(2):
            count = 5 if k == 0 else 4
            for j in range(count):
                w = j * TAU / count + k * 0.6 + i
                p = add(at, polar(w, 0.09 * s, 0.03))
                q = add(at, polar(w, (0.30 - 0.05 * k) * s, (0.42 + 0.17 * k) * s))
                if far:
                    if k == 0:
                        card(m, p, q, 0.2 * s, sepal)
                else:
                    blade(m, p, q, 0.19 * s, (sepal, sepal_light), -0.15)
        if not far:
            # Staubfaeden mit Lichtperlen
            for j in range(3):
                w = j * TAU / 3 + i * 0.7
                q = add(at, polar(w, 0.23 * s, 0.66 * s))
                m.tube([add(at, polar(w, 0.08 * s, 0.5 * s)), q], 0.008, 3, [BRASS], 0, False)
                m.blob(q, (0.028, 0.028, 0.028), AMBER, 0, detail=0, vary=0)
    for i in range(3 if far else 6):
        w = i * TAU / (3 if far else 6) + 0.4
        m.leaf((0, -0.13, 0), w, 0.75, 0.42, 0.09, (stem, mix(stem, sepal_light, 0.35)), 0.4, 2 if far else 3)
    return m


def lily(far):
    """Seerosenblatt mit Kerbe und aufgewoelbtem Rand, darauf eine Bluete mit Leuchtkern."""
    m = Model("lily" + ("~" if far else ""), 96)
    count = 8 if far else 15
    dark, light, rim = (0.12, 0.40, 0.37), (0.21, 0.52, 0.44), (0.44, 0.38, 0.42)
    angle = [0.22 + i * (TAU - 0.44) / count for i in range(count + 1)]
    inner, outer = [polar(w, 0.40, 0.012) for w in angle], [polar(w, 0.455, 0.045) for w in angle]
    for i in range(count):
        m.face([(0, 0.02, 0), inner[i], inner[i + 1]], light if i % 2 else dark, 0.05)
        m.face([inner[i], outer[i], outer[i + 1], inner[i + 1]], mix(light, rim, 0.55), 0.05)
        if not far:
            m.face([outer[i], add(polar(angle[i], 0.4), (0, -0.02, 0)), add(polar(angle[i + 1], 0.4), (0, -0.02, 0)), outer[i + 1]], rim, 0.05)
    pink, pale = (0.70, 0.40, 0.55), (0.95, 0.70, 0.74)
    for ring, (n, r, h, width) in enumerate(((9, 0.24, 0.10, 0.10), (7, 0.19, 0.165, 0.09), (5, 0.12, 0.2, 0.07))):
        for i in range(n):
            w = i * TAU / n + ring * 0.4
            p, q = polar(w, 0.03, 0.03), polar(w, r, h + 0.02)
            if far:
                card(m, p, q, width * 1.3, mix(pink, pale, ring / 2))
            else:
                blade(m, p, q, width, (mix(pink, pale, ring / 3), mix(pink, pale, 0.35 + ring / 3)), -0.2, 0.55)
    m.lathe([(0.045, 0.03), (0.05, 0.12), (0.0, 0.17)], 4 if far else 7, [BRASS, AMBER], cap=False)
    return m


# --- Graeser ----------------------------------------------------------------------------------------------

GRASS = [
    # Blattfarben (dunkel, hell), Bluetenfarben, Halmbreite, Hoehe, Neigung
    ([((0.16, 0.42, 0.17), (0.42, 0.70, 0.26)), ((0.13, 0.43, 0.25), (0.27, 0.68, 0.38)), ((0.30, 0.50, 0.16), (0.60, 0.80, 0.31))], [(0.95, 0.52, 0.28), (0.93, 0.72, 0.66)], 0.078, 0.44, 0.30),
    ([((0.52, 0.22, 0.10), (0.90, 0.42, 0.15)), ((0.60, 0.38, 0.12), (0.95, 0.68, 0.23)), ((0.50, 0.32, 0.14), (0.84, 0.62, 0.25))], [(0.94, 0.60, 0.20), (0.92, 0.70, 0.62)], 0.060, 0.47, 0.22),
    ([((0.48, 0.33, 0.14), (0.78, 0.56, 0.24)), ((0.42, 0.27, 0.15), (0.70, 0.46, 0.22)), ((0.44, 0.38, 0.19), (0.68, 0.60, 0.30))], [(0.90, 0.44, 0.26), (0.92, 0.64, 0.36)], 0.055, 0.46, 0.42),
    ([((0.34, 0.45, 0.58), (0.74, 0.85, 0.94)), ((0.28, 0.40, 0.55), (0.62, 0.74, 0.86)), ((0.40, 0.48, 0.58), (0.82, 0.90, 0.96))], [(0.80, 0.90, 0.98), (0.56, 0.70, 0.96)], 0.062, 0.42, 0.50),
    ([((0.10, 0.37, 0.29), (0.26, 0.65, 0.44)), ((0.16, 0.44, 0.25), (0.45, 0.73, 0.38)), ((0.08, 0.33, 0.34), (0.20, 0.56, 0.51))], [(0.93, 0.56, 0.36), (0.88, 0.62, 0.76)], 0.052, 0.48, 0.20),
]  # fmt: skip


def grass(index):
    """Grasteppich aus Horsten, hoechstens 316 Dreiecke. Halme sind laengs gefaltet: dunkle und helle Seite."""
    m = Model("grass%d" % index, 100 + index)
    tones, petals, width, height, lean = GRASS[index]
    width *= 1.3
    tufts = 29
    for i in range(tufts):
        w, r = i * 2.39996 + index, 2.06 * math.sqrt((i + 0.4) / tufts)
        cx, cz = r * math.sin(w) * m.rng.uniform(0.94, 1.06), r * math.cos(w) * m.rng.uniform(0.94, 1.06)
        pair, size = tones[m.rng.randrange(3)], m.rng.uniform(0.74, 1.06)
        for k in range(7):
            folded = k < 2
            q = k * TAU / 7 * 3 + m.rng.uniform(-0.4, 0.4)
            foot = add((cx, -0.14, cz), polar(q, m.rng.uniform(0.02, 0.10) if folded else m.rng.uniform(0.10, 0.27)))
            tall = (height + 0.14) * size * (1.0 if k == 0 else m.rng.uniform(0.58, 0.92))
            tip = add(foot, polar(q, tall * lean * m.rng.uniform(0.5, 1.4), tall))
            side = polar(q + math.pi / 2, width * size * (1.25 if folded else 1.0))
            left, right = add(foot, side, -0.5), add(foot, side, 0.5)
            if folded:
                ridge = add(foot, polar(q, width * 0.7, 0.02))
                m.face([left, tip, ridge], pair[0], 0.1)
                m.face([ridge, tip, right], pair[1], 0.1)
            else:
                m.face([left, tip, right], mix(pair[0], pair[1], m.rng.uniform(0.25, 0.95)), 0.08)
    # Bluetenstaende, je nach Biom Kelch, Aehre, Kugel, Eisbeere oder Kolben: zusammen 54 Dreiecke
    for i in range(6):
        w, r = i * 2.39996 + 1.1 + index, 1.8 * math.sqrt((i + 0.7) / 6)
        x, z, y = r * math.sin(w), r * math.cos(w), height * m.rng.uniform(0.62, 0.9)
        petal, top = petals[i % 2], (x + 0.03, y, z + 0.02)
        m.face([(x - 0.012, -0.12, z), top, (x + 0.012, -0.12, z)], tones[i % 3][0], 0.05)
        if index in (0, 4):
            for k in range(3):
                q = k * TAU / 3 + i
                a, b = add(top, polar(q - 0.75, 0.05, 0.045)), add(top, polar(q + 0.75, 0.05, 0.045))
                m.face([top, a, add(top, polar(q, 0.115, 0.06))], petal, 0.06)
                m.face([top, add(top, polar(q, 0.115, 0.06)), b], mix(petal, (1, 1, 1), 0.2), 0.06)
        else:
            wide, tall = ((0.035, 0.17), (0.05, 0.09), (0.045, 0.10))[index - 1]
            low, high = add(top, (0, -tall * 0.4, 0)), add(top, (0, tall * 0.6, 0))
            ring = [add(top, polar(i + k * TAU / 3, wide)) for k in range(3)]
            for k in range(3):
                m.face([low, ring[k], ring[k - 1]], mix(petal, tones[i % 3][0], 0.35), 0.05)
                m.face([high, ring[k], ring[k - 1]], petal, 0.05)
    return m


# --- Landschaft und Kleinteile ----------------------------------------------------------------------------


def peak():
    """Berg aus Graten und Baendern. Er steht weit im Dunst, darum zaehlt vor allem der Umriss."""
    m = Model("peak", 110)
    base, light, ridge = (0.21, 0.29, 0.38), (0.31, 0.42, 0.50), (0.46, 0.55, 0.62)
    levels = [(0, 9.3), (4.0, 9.0), (8.0, 8.2), (12.0, 7.0), (16.0, 5.5), (19.6, 3.8), (22.4, 1.8)]
    sides, rings = 14, []
    groove = [m.rng.uniform(0.76, 0.90) if i % 2 else m.rng.uniform(1.0, 1.1) for i in range(sides)]
    for k, (y, r) in enumerate(levels):
        ring = []
        for i in range(sides):
            f = min(1.0 + (groove[i] - 1.0) * (0.35 if k == 0 else 1.0), 9.3 / r) * m.rng.uniform(0.94, 1.0)
            shift = (0.5 * math.sin(k * 0.9), y + (0 if k == 0 else m.rng.uniform(-0.8, 0.8) + (0.5 if i % 2 == 0 else -0.5)), 0.4 * math.sin(k * 0.7))
            ring.append(add(polar(i * TAU / sides + k * 0.07, r * f), shift if k else (0, 0, 0)))
        rings.append(ring)
    for k in range(len(rings) - 1):
        for i in range(sides):
            j = (i + 1) % sides
            tone = mix(base, light, 0.2 + 0.1 * k) if i % 2 else mix(light, ridge, 0.12 * k)
            m.face([rings[k][i], rings[k][j], rings[k + 1][j], rings[k + 1][i]], tone, 0.07)
    crown = (0.5 * math.sin(5.4), 24.2, 0.4 * math.sin(4.2))
    for i in range(sides):
        m.face([rings[-1][i], rings[-1][(i + 1) % sides], crown], ridge, 0.05)
    # Nebengipfel lehnen am Hang, ein Band je Gipfel deutet Gesteinsschichten an
    for w, r, h, s in ((0.8, 5.9, 12.6, 2.7), (2.9, 6.0, 8.8, 2.9), (4.7, 5.6, 15.2, 2.9)):
        m.lathe([(s * 1.1, 0), (s * 0.82, h * 0.4), (s * 0.45, h * 0.72), (0, h)], 7, [base, light, ridge], polar(w, r), w, 0.08, 0.16, cap=False)
    return m


def cloud():
    """Gestaffelte Wolke mit flacher Unterseite."""
    m = Model("cloud", 111)
    shade, light = (0.57, 0.54, 0.54), (0.93, 0.90, 0.84)
    for x, y, z, a, b, c in ((-3.0, -0.9, -0.6, 2.8, 1.8, 2.6), (0.4, 0.4, 0.2, 3.3, 3.2, 3.2), (4.0, -0.4, 0.8, 3.0, 2.2, 2.7),
                             (2.1, 1.5, 1.9, 2.5, 2.7, 2.6), (-1.6, 0.3, -2.0, 2.4, 2.1, 2.4), (-0.6, -0.9, 2.5, 2.7, 1.7, 2.3),
                             (5.6, -1.3, -0.6, 1.5, 1.1, 1.6), (-4.7, -1.5, 0.9, 1.1, 0.9, 1.4), (2.3, -0.9, -2.4, 2.4, 1.6, 2.0)):  # fmt: skip
        m.blob((x, y, z), (a, b, c), mix(shade, light, clamp(0.35 + 0.12 * y)), 0.05, light, 1, -2.45, 0.04)
    return m


def leaf():
    """Einzelnes Herbstblatt, 1.7 m breit modelliert wie das alte."""
    m = Model("leaf", 112)
    star(m, (-0.2, 0, 0), (1, 0, 0), (0, 0, 1), 0.72, (0.96, 0.66, 0.22))
    m.tube([(-0.35, 0, 0), (-0.85, 0.06, 0)], [0.03, 0.02], 3, [(0.62, 0.36, 0.15)], 0)
    return m


def frond(index):
    """Kleine Zweige: 0 und 1 gruen, 2 und 3 als Bluete."""
    m = Model("frond%d" % index, 113 + index)
    stem = (0.82, 0.62, 0.36)
    m.tube([(0, 0, -1.2), (0, 0.03, 0.2)], [0.04, 0.02], 3, [stem], 0, False)
    if index < 2:
        color = ((0.30, 0.75, 0.46), (0.52, 0.76, 0.30))[index]
        for s in (-1, 1):
            blade(m, (0, 0.02, -0.3), (s * 0.40, 0.10, 0.25), 0.26, (mix(color, NAVY, 0.3), color))
        blade(m, (0, 0.02, 0.05), (0, -0.10, 1.0), 0.4, (mix(color, NAVY, 0.3), color))
    else:
        color = ((0.96, 0.62, 0.15), (0.98, 0.34, 0.23))[index - 2]
        for i in range(5):
            w = i * TAU / 5
            blade(m, (0, 0.02, 0.22), (0.84 * math.sin(w), 0.08, 0.22 + 0.86 * math.cos(w)), 0.42, (mix(color, BARK, 0.25), color))
    return m


BUILDERS = [lambda far, i=i: canopy(i, far) for i in range(3)] + [palm, pine, plantain] + [lambda far, i=i: fern(i, far) for i in range(3)] + [bloom, lily]
SINGLE = [lambda i=i: grass(i) for i in range(5)] + [peak, cloud, leaf] + [lambda i=i: frond(i) for i in range(4)]

if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", required=True)
    options = parser.parse_args(sys.argv[sys.argv.index("--") + 1 :])
    models = [build(far) for build in BUILDERS for far in (False, True)] + [build() for build in SINGLE]
    lumen.save(options.out, [m.build() for m in models])
