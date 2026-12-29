"""Bodenplatten land0 bis land144 der fuenf Biome.

Lage und Biom jeder Platte stehen in Unity/Assets/Scripts/World/Fernlicht.WorldData.Land.cs. Die Platten liegen im
ungedrehten Biom. y ist hier nur das Relief ueber der Gelaendehoehe H(), das Spiel legt H() beim Aufbau der Welt darunter
(World/Fernlicht.LandForms.cs). Die ersten GRID * GRID Punkte sind das Raster, zeilenweise nach z. Danach folgen
aufgesetzte Kleinteile. Randpunkte bleiben auf der Kante, damit Nachbarplatten ohne Spalt schliessen.
"""
import os
import re

from world_forms import *

GRID, SIZE = 33, 26.0
SOURCE = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Unity", "Assets", "Scripts", "World", "Fernlicht.WorldData.Land.cs")


def n(x, z, f, seed=0):
    return noise.noise(Vector((x * f, z * f, seed * 9.7)))


def jungle(x, z):
    c = mix((58, 112, 72), (112, 158, 88), .5 + .9 * n(x, z, .09, 1))
    c = mix(c, (44, 92, 80), (n(x, z, .21, 2) - .12) * 3)  # Moos
    return mix(c, (126, 98, 72), (n(x, z, .06, 3) - .24) * 5)  # Erdstellen


def autumn(x, z):
    c = mix((150, 98, 56), (196, 142, 76), .5 + .9 * n(x, z, .10, 4))
    c = mix(c, (178, 96, 52), (n(x, z, .19, 5) - .16) * 2.5)
    return mix(c, (112, 72, 56), (n(x, z, .07, 6) - .26) * 5)


def desert(x, z):
    w = x * .55 + z * .9 + 3.2 * n(x, z, .05, 7)
    c = mix((198, 132, 74), (232, 178, 104), .5 + .32 * sin(w) + .5 * n(x, z, .08, 8))
    c = mix(c, (178, 98, 66), (n(x, z, .045, 9) - .18) * 4)  # Terrakotta
    return mix(c, (222, 200, 162), (n(x, z, .07, 10) - .34) * 6)  # Salzpfannen


def snow(x, z):
    c = mix((166, 190, 220), (232, 240, 250), .56 + .9 * n(x, z, .10, 11))
    return mix(c, (134, 178, 214), (n(x, z, .055, 12) - .25) * 6)  # Eisflaechen


def water(x, z):
    c = mix((62, 126, 116), (118, 172, 138), .5 + .9 * n(x, z, .10, 13))
    c = mix(c, (40, 104, 112), (n(x, z, .2, 14) - .14) * 3)
    return mix(c, (174, 166, 130), (n(x, z, .06, 15) - .24) * 5)  # Sandbaenke


PAINT = (jungle, autumn, desert, snow, water)
SWELL = (.030, .034, .045, .050, .024)  # sanfte Wellen im Raster (m), niedriger als eine Schuhsohle
STONES = (((86, 100, 96), (138, 152, 136)), ((104, 84, 78), (158, 130, 108)), ((158, 104, 74), (214, 162, 112)), ((150, 178, 208), (226, 238, 250)), ((78, 106, 112), (146, 172, 164)))


def relief(k, x, z):
    if k == 2:  # Windrippeln
        return SWELL[2] * .5 * (sin(x * 1.9 + z * 3.1 + 2.5 * n(x, z, .12, 7)) + 1) * .6
    return SWELL[k] * (.5 + n(x, z, .42, 20 + k))


def tile(name, k, a, c):
    m = W(name, int(name[4:]) + 1)
    r, step, half = m.r, SIZE / (GRID - 1), SIZE / 2
    rough = k == 2 and 60 < a < 100  # Schluchtkante der Wueste bleibt gerade, dort springt die Hoehe
    vs, cols, spots = [], [], []
    for j in range(GRID):
        for i in range(GRID):
            x, z = a - half + i * step, c - half + j * step
            edge = i in (0, GRID - 1) or j in (0, GRID - 1)
            if not edge and not rough:
                x, z = x + r.uniform(-.2, .2) * step, z + r.uniform(-.2, .2) * step
            vs.append((x, relief(k, x, z), z))
            cols.append(dim(PAINT[k](x, z), 1 + .22 * n(x, z, .9, 30)))
    fs = []
    for j in range(GRID - 1):
        for i in range(GRID - 1):
            p, q, s, t = j * GRID + i, j * GRID + i + 1, (j + 1) * GRID + i + 1, (j + 1) * GRID + i
            fs += [(p, t, q), (q, t, s)] if (i + j) % 2 else [(p, t, s), (p, s, q)]
    m.add(vs, fs, lambda i, p: cols[i])
    if rough: return m
    for _ in range(22):  # kleine Steinnester
        x, z = a + r.uniform(-12.4, 12.4), c + r.uniform(-12.4, 12.4)
        if n(x, z, .11, 40) < -.15: continue
        for q in range(r.randint(1, 3)):
            u, v, s_ = x + r.uniform(-.3, .3), z + r.uniform(-.3, .3), r.uniform(.06, .17)
            tone, turn = mix(*STONES[k], r.random()), r.uniform(0, tau)
            ring = lambda f, y: [(u + s_ * f * sin(turn + i * tau / 6) * 1.2, y, v + s_ * f * cos(turn + i * tau / 6)) for i in range(6)]
            m.loft([ring(1, -.02), ring(.86, s_ * .42), ring(.4, s_ * .62)], lambda j, i, p: dim(tone, .8 + .14 * j), (0, 1))
    for i in range(70 if k in (0, 1, 4) else 0):  # Laub und Klee, auf dem Boden liegend
        x, z, w = a + r.uniform(-12.5, 12.5), c + r.uniform(-12.5, 12.5), r.uniform(0, tau)
        tone = r.choice(((( 84, 136, 74), (146, 172, 84), (62, 112, 78)), ((222, 118, 46), (186, 62, 44), (232, 160, 74), (150, 82, 48)), None, None, ((78, 146, 124), (132, 178, 132), (54, 118, 116)))[k])
        m.leaf((x, .035, z), polar(w, 1, .05), polar(w + 1.57, 1), r.uniform(.2, .34), r.uniform(.2, .32), tone, BROAD, .2)
    if k == 3:  # Eissplitter
        for i in range(16):
            x, z, w = a + r.uniform(-12.4, 12.4), c + r.uniform(-12.4, 12.4), r.uniform(0, tau)
            for q in range(3):
                p, h, s_ = Vector((x, -.02, z)) + polar(w + q * 2.1, .09), r.uniform(.10, .26), r.uniform(.03, .05)
                m.add([tuple(p + polar(i * tau / 4, s_)) for i in range(4)] + [tuple(p + polar(w + q * 2.1, .06, h))], [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4)], lambda i, p: (222, 244, 252) if i == 4 else (118, 178, 218))
    if k == 2:  # trockene Halme
        for i in range(14):
            m.grass((a + r.uniform(-12.4, 12.4), -.02, c + r.uniform(-12.4, 12.4)), 5, .10, .26, (156, 104, 58), (206, 160, 92), .02)
    return m


def tiles():
    text = open(SOURCE, encoding="utf-8").read()
    return [tile(name, int(k), float(a), float(c)) for name, k, a, c in re.findall(r'Ground\("(land\d+)",(\d),(-?\d+),(-?\d+)\)', text)]
