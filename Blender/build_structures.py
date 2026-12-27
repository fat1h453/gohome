"""Baut Bauten, Gegenstaende und den Inuit fuer Unity/Assets/Resources/StructureModels.bytes.

blender --background --factory-startup --python-exit-code 3 --python build_structures.py -- --out <StructureModels.bytes>

Die Datei wird nach Lumen.bytes geladen, gleiche Namen ersetzen die alten Modelle. Drehpunkt und Abmessungen
entsprechen den alten Modellen, weil die Hindernisse in Fernlicht.Collision.cs (StaticHull, BuildHulls) und die
Gelenke in Fernlicht.PersonRendering.cs fest darauf abgestimmt sind. Farben, Modellklasse und Hilfen kommen aus
build_props.py. Alle Masse in Spielkoordinaten: x rechts, y oben, z vorne, in Metern.
"""
import argparse
import math
import os
import sys

sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import lumen
from build_props import (AMBER, BRASS, COPPER, COPPER_DARK, CREAM, GLOW, GLOW_DEEP, NAVY, NAVY_LIGHT, Model, arc,
                         cross, mix, sub, unit)  # fmt: skip

TAU = math.tau
HOT = (1.0, 0.93, 0.36)  # leuchtet nachts (siehe "shine" in Island.shader)
CYAN = (0.42, 1.0, 0.94)  # leuchtet nachts
DARK, SOOT = (0.10, 0.12, 0.17), (0.14, 0.12, 0.13)
STEEL, STEEL_DARK = (0.62, 0.70, 0.74), (0.36, 0.43, 0.50)
TEAL, TEAL_DARK = (0.16, 0.42, 0.50), (0.11, 0.29, 0.37)
RED = (0.72, 0.30, 0.19)
LEATHER = (0.42, 0.25, 0.17)


# --- Hilfen -----------------------------------------------------------------------------------------------


def shine(color, factor):
    return tuple(max(0, min(1, c * factor)) for c in color)


def disc(m, centre, normal, radius, color, sides=10, rim=None, vary=0.03):
    """Flache Scheibe. rim: Randfarbe, ergibt einen weichen Verlauf zur Mitte."""
    n = unit(normal)
    a = unit(cross(n, (0, 1, 0) if abs(n[1]) < 0.9 else (1, 0, 0)))
    b = cross(n, a)
    ring = [tuple(centre[c] + radius * (math.cos(w) * a[c] + math.sin(w) * b[c]) for c in range(3))
            for w in (i * TAU / sides for i in range(sides))]  # fmt: skip
    if rim is None:
        m.face(ring, color, vary)
        return
    for i in range(sides):
        m.face([centre, ring[i], ring[(i + 1) % sides]], [color, rim, rim], vary)


def porthole(m, centre, normal, radius, glass, frame=BRASS, sides=12, bolts=0):
    """Bullauge: Messingring, gewoelbtes Glas mit hellem Glanzpunkt, auf Wunsch Nieten."""
    n = unit(normal)
    m.torus(centre, radius, radius * 0.17, frame, sides, n, 4)
    middle = tuple(centre[c] + n[c] * radius * 0.12 for c in range(3))
    disc(m, middle, n, radius * 0.95, mix(glass, (1, 1, 1), 0.18), sides, glass)
    if bolts:
        a = unit(cross(n, (0, 1, 0) if abs(n[1]) < 0.9 else (1, 0, 0)))
        b = cross(n, a)
        for i in range(bolts):
            w = (i + 0.5) * TAU / bolts
            at = tuple(centre[c] + n[c] * radius * 0.17 + radius * (math.cos(w) * a[c] + math.sin(w) * b[c]) for c in range(3))
            m.blob(at, (radius * 0.09,) * 3, mix(frame, CREAM, 0.4), 0, None, 0)


def loft(m, stations, sides, paint, axis="z", power=2.0, cap=True, vary=0.04, skip=None):
    """Huelle aus Querschnitten entlang einer Achse.

    stations: (Lage auf der Achse, Mitte quer, Mitte hoch, Halbmass quer, Halbmass hoch).
    paint: Farbe oder Funktion (k, i, w) mit Abschnitt, Seite und Winkel (0 = quer, Viertel = oben).
    power: 2 ergibt eine Ellipse, groessere Werte ein gerundetes Rechteck.
    """
    rings = []
    for s, a, b, ra, rb in stations:
        rings.append([])
        for i in range(sides):
            w = (i + 0.5) * TAU / sides
            ca, sa = math.cos(w), math.sin(w)
            f = (abs(ca) ** power + abs(sa) ** power) ** (-1 / power)
            q, h = a + ra * ca * f, b + rb * sa * f
            rings[-1].append({"z": (q, h, s), "x": (s, h, q), "y": (q, s, h)}[axis])
    color = paint if callable(paint) else lambda k, i, w: paint
    for k in range(len(rings) - 1):
        for i in range(sides):
            if skip and skip(k, i):
                continue
            j = (i + 1) % sides
            m.face([rings[k][i], rings[k][j], rings[k + 1][j], rings[k + 1][i]], color(k, i, (i + 1) * TAU / sides), vary)
    if cap:
        m.face(rings[0], color(0, 0, 0), vary)
        m.face(rings[-1], color(len(rings) - 2, 0, 0), vary)
    return rings


def chunk(m, outer, inner, color, gap=0.03, bevel=0.06, vary=0.05, plain=False):
    """Abgeschraegter Block zwischen vier aeusseren und vier inneren Eckpunkten. plain: Fase laeuft bis innen durch."""
    middle = tuple(sum(p[c] for p in outer) / 4 for c in range(3))
    wide = [tuple(p[c] + (middle[c] - p[c]) * gap for c in range(3)) for p in outer]
    small = [tuple(p[c] + (middle[c] - p[c]) * (gap + bevel * 2.2) for c in range(3)) for p in outer]
    waist = [tuple(w[c] + (q[c] - o[c]) * bevel * 2 for c in range(3)) for w, o, q in zip(wide, outer, inner)]
    m.face(small, color, vary)
    for i in range(4):
        j = (i + 1) % 4
        if plain:
            m.face([small[i], small[j], inner[j], inner[i]], shine(color, 0.84), vary)
            continue
        m.face([small[i], small[j], waist[j], waist[i]], shine(color, 0.94), vary)
        m.face([waist[i], waist[j], inner[j], inner[i]], shine(color, 0.78), vary)


def rivets(m, points, size, color=BRASS):
    for p in points:
        m.blob(p, (size,) * 3, color, 0, None, 0)


def pick(table, y):
    """Lineare Zwischenwerte aus einer Tabelle (Stelle, Wert)."""
    for (y0, r0), (y1, r1) in zip(table, table[1:]):
        if y <= y1:
            return r0 + (r1 - r0) * max(0, (y - y0) / (y1 - y0))
    return table[-1][1]


# --- Bauten -----------------------------------------------------------------------------------------------


def igloo():
    """Schneehaus des Funkers: Schneebloecke, kupferner Eingang, warm erleuchtete Bullaugen, Einrichtung innen.

    Freier Eingang nach +z: halbe Breite .92, Hoehe 2.08. Waende zwischen Radius 3.45 und 4.4.
    """
    m = Model("igloo", 4)
    outline = [(-0.28, 4.40), (0.4, 4.38), (0.95, 4.27), (1.45, 4.13), (2.08, 3.83), (2.52, 3.49), (2.95, 3.07),
               (3.36, 2.52), (3.72, 1.85), (4.02, 0.95)]  # fmt: skip
    snow = [(0.50, 0.59, 0.68), (0.55, 0.64, 0.73), (0.60, 0.68, 0.76)]
    seam, inside = (0.33, 0.43, 0.56), (0.47, 0.50, 0.58)

    def at(w, r, y):
        return (r * math.sin(w), y, r * math.cos(w))

    ports = [0.95, -0.95, 2.1, -2.1]
    for k in range(len(outline) - 1):
        (y0, r0), (y1, r1) = outline[k], outline[k + 1]
        count = [20, 20, 19, 19, 18, 16, 13, 10, 7][k]
        for i in range(count):
            a, b = ((i + 0.5 * (k % 2)) * TAU / count, (i + 1 + 0.5 * (k % 2)) * TAU / count)
            centre = (a + b) / 2 - (TAU if (a + b) / 2 > math.pi else 0)
            if y1 < 2.1:
                # Eingang frei lassen, Bloecke daneben passend kuerzen
                edge = 0.29
                a, b = a - (TAU if centre < 0 else 0), b - (TAU if centre < 0 else 0)
                if b <= -edge or a >= edge:
                    pass
                elif a < -edge:
                    b = -edge
                elif b > edge:
                    a = edge
                else:
                    continue
            tone = snow[m.rng.randrange(3)]
            chunk(m, [at(a, r0, y0), at(b, r0, y0), at(b, r1, y1), at(a, r1, y1)],
                  [at(a, r0 - 0.16, y0), at(b, r0 - 0.16, y0), at(b, r1 - 0.16, y1), at(a, r1 - 0.16, y1)], tone, 0.02, 0.05, plain=True)  # fmt: skip
        for i in range(22):
            a, b = i * TAU / 22, (i + 1) * TAU / 22
            if y1 < 2.1 and (i in (0, 21)):
                continue
            m.face([at(a, r0 - 0.12, y0), at(b, r0 - 0.12, y0), at(b, r1 - 0.12, y1), at(a, r1 - 0.12, y1)], seam, 0.03)
            m.face([at(a, r0 - 0.5, y0 * 0.95), at(b, r0 - 0.5, y0 * 0.95), at(b, r1 - 0.5, y1 * 0.95), at(a, r1 - 0.5, y1 * 0.95)],
                   mix(inside, (0.66, 0.52, 0.42), 0.35 if y1 < 2.6 else 0.1), 0.05)  # fmt: skip
    disc(m, (0, 3.81, 0), (0, 1, 0), 0.5, inside)
    m.lathe([(1.02, 3.86), (0.95, 4.03), (0.0, 4.05)], 12, [snow[1], snow[2]])
    # Abluft: Kupferring mit Haube
    m.lathe([(0.42, 3.95), (0.42, 4.06), (0.30, 4.08), (0.30, 4.0)], 12, [COPPER, COPPER_DARK, DARK], cap=False)
    disc(m, (0, 4.13, 0), (0, 1, 0), 0.34, BRASS, 12, COPPER)

    # Bullaugen mit Kupferkranz, innen und aussen warm
    for w in ports:
        n = (math.sin(w), 0.22, math.cos(w))
        porthole(m, at(w, 4.17, 1.42), n, 0.40, HOT, COPPER, 14, 5)
        disc(m, at(w, 3.40, 1.42), (n[0], 0, n[2]), 0.36, HOT, 10, AMBER)
    # Isolierband aus Emaille am Fuss, mit Kupferkanten, vor dem Eingang offen
    band = [0.36 + i * (TAU - 0.72) / 22 for i in range(23)]
    for y0, y1, r, color in ((0.0, 0.07, 4.44, COPPER), (0.07, 0.25, 4.43, TEAL), (0.25, 0.32, 4.44, COPPER)):
        for a, b in zip(band, band[1:]):
            m.face([at(a, r, y0), at(b, r, y0), at(b, r - 0.01, y1), at(a, r - 0.01, y1)], color, 0.05)
        for a, b in zip(band, band[1:]):
            if y1 > 0.3:
                m.face([at(a, r - 0.01, y1), at(b, r - 0.01, y1), at(b, r - 0.12, y1 + 0.02), at(a, r - 0.12, y1 + 0.02)], BRASS, 0.05)

    # Eingangstunnel aus Schneebloecken
    def vault(t, w, h):
        # t von 0 (links unten) bis 1 (rechts unten), Bogen ab Hoehe 1.05
        steps = [(-w, -0.28), (-w, 0.4), (-w, 1.05)]
        steps += [(-w * math.cos(q * math.pi / 6), 1.05 + (h - 1.05) * math.sin(q * math.pi / 6)) for q in range(1, 6)]
        steps += [(w, 1.05), (w, 0.4), (w, -0.28)]
        return steps[t]

    for s in range(4):
        z0, z1 = 3.45 + s * 0.53, 3.45 + (s + 1) * 0.53
        for t in range(10):
            a, b = vault(t, 1.40, 2.42), vault(t + 1, 1.40, 2.42)
            c, d = vault(t, 0.93, 2.08), vault(t + 1, 0.93, 2.08)
            tone = snow[(s + t * 2) % 3]
            chunk(m, [(*a, z0), (*b, z0), (*b, z1), (*a, z1)], [(*c, z0), (*d, z0), (*d, z1), (*c, z1)], tone, 0.02, 0.07, plain=True)
            m.face([(*c, z0), (*d, z0), (*d, z1), (*c, z1)], mix(inside, (0.70, 0.54, 0.42), 0.4), 0.05)
    # Portalrahmen: Kupfer mit Messingkante, Nieten und zwei Laternen
    for w, h, z0, z1, color in ((1.45, 2.47, 5.50, 5.66, COPPER_DARK), (1.36, 2.38, 5.66, 5.71, COPPER)):
        for t in range(10):
            a, b, c, d = vault(t, w, h), vault(t + 1, w, h), vault(t, 0.94, 2.09), vault(t + 1, 0.94, 2.09)
            m.face([(*a, z1), (*b, z1), (*d, z1), (*c, z1)], color, 0.05)
            m.face([(*a, z0), (*b, z0), (*b, z1), (*a, z1)], shine(color, 0.85), 0.05)
            m.face([(*c, z0), (*d, z0), (*d, z1), (*c, z1)], shine(color, 0.7), 0.05)
    rivets(m, [(*mix(vault(t, 1.36, 2.38), vault(t, 0.94, 2.09), 0.5), 5.72) for t in range(1, 10)], 0.035, CREAM)
    for s in (-1, 1):
        m.box((s * 1.20, 1.36, 5.70), (0.10, 0.07, 0.16), COPPER_DARK)
        m.lathe([(0.05, 0.0), (0.12, 0.03), (0.12, 0.07)], 8, [BRASS], (s * 1.20, 1.36, 5.78))
        m.lathe([(0.10, 0.07), (0.13, 0.17), (0.09, 0.29)], 8, [HOT], (s * 1.20, 1.36, 5.78), vary=0)
        m.lathe([(0.13, 0.29), (0.02, 0.38)], 8, [COPPER], (s * 1.20, 1.36, 5.78))
    # Tuerschild: Emaille mit Funkzeichen
    m.box((0, 2.27, 5.73), (0.52, 0.22, 0.05), TEAL)
    m.box((0, 2.27, 5.762), (0.10, 0.10, 0.02), CYAN, vary=0)
    for s in (-1, 1):
        m.box((s * 0.15, 2.27, 5.762), (0.035, 0.12, 0.02), CREAM)

    # Einrichtung, alles an der Wand, damit der begehbare Kreis frei bleibt
    disc(m, (0, 0.05, -0.2), (0, 1, 0), 2.3, (0.40, 0.21, 0.17), 14)
    for r, y, color in ((1.95, 0.055, (0.72, 0.60, 0.42)), (1.75, 0.06, (0.16, 0.30, 0.38)), (0.9, 0.065, (0.72, 0.60, 0.42)), (0.72, 0.07, (0.52, 0.26, 0.18))):
        disc(m, (0, y, -0.2), (0, 1, 0), r, color, 14)
    m.box((0, 0.42, -3.1), (2.5, 0.5, 0.75), COPPER_DARK, taper=0.96)
    m.box((0, 0.72, -3.1), (2.4, 0.14, 0.72), (0.72, 0.65, 0.55))
    m.blob((-0.8, 0.86, -3.12), (0.36, 0.13, 0.26), (0.55, 0.27, 0.20), 0.05)
    m.box((2.75, 0.62, -1.75), (0.9, 1.1, 0.45), TEAL_DARK, -1.0)
    m.box((2.66, 0.86, -1.69), (0.6, 0.3, 0.4), CREAM, -1.0)
    m.box((2.52, 0.86, -1.60), (0.4, 0.12, 0.3), CYAN, -1.0, 0)
    m.lathe([(0.34, 0.02), (0.38, 0.2), (0.38, 0.75), (0.2, 0.9), (0.09, 0.95), (0.09, 2.3)], 9, [COPPER_DARK, COPPER, COPPER, BRASS, COPPER_DARK], (-2.72, 0, -1.6))
    disc(m, (-2.45, 0.5, -1.33), (0.7, 0, 0.7), 0.17, HOT, 8)
    m.tube([(0, 3.5, 0), (0, 3.02, 0)], 0.02, 4, [DARK])
    m.lathe([(0.20, 2.72), (0.24, 2.86), (0.12, 3.02)], 8, [HOT, BRASS], vary=0)
    return m


def ruin():
    """Tor einer alten Anlage: gerippte Emaillepfeiler, Steinbogen, Bullauge im Schlussstein, haengende Lampen.

    Durchgang zwischen x = +-1.87 frei bis Hoehe 3.38 (Pfeiler und Sturz in Collision.cs).
    """
    m = Model("ruin", 9)
    stone, stone2, worn = (0.44, 0.38, 0.38), (0.55, 0.47, 0.44), (0.66, 0.58, 0.50)
    for s in (-1, 1):
        x = s * 2.26
        m.lathe([(0.48, -0.6), (0.48, -0.02), (0.44, 0.1), (0.40, 0.14)], 8, [stone, worn, stone2], (x, 0, 0), TAU / 16, 0.07, 0.03)
        # Schaft mit abwechselnd vor- und zurueckspringenden Rippen
        shaft = []
        for y, r in ((0.12, 0.385), (0.9, 0.365), (1.7, 0.345), (2.5, 0.325)):
            shaft.append([(x + (r if i % 2 else r * 0.88) * math.sin(i * TAU / 16), y, (r if i % 2 else r * 0.88) * math.cos(i * TAU / 16)) for i in range(16)])
        for k in range(3):
            for i in range(16):
                j = (i + 1) % 16
                color = mix(TEAL_DARK, TEAL, 0.25 + 0.3 * k + (0.2 if i % 4 < 2 else 0))
                m.face([shaft[k][i], shaft[k][j], shaft[k + 1][j], shaft[k + 1][i]], color, 0.08)
        for y, r in ((0.2, 0.41), (1.28, 0.385), (2.42, 0.37)):
            m.torus((x, y, 0), r, 0.05, COPPER, 12)
        m.lathe([(0.36, 2.48), (0.45, 2.6), (0.45, 2.78), (0.38, 2.84)], 8, [COPPER, BRASS, COPPER], (x, 0, 0), TAU / 16)
        # Leuchtschlitze nach vorne und hinten
        for f in (-1, 1):
            m.box((x, 0.76, f * 0.365), (0.15, 0.62, 0.06), COPPER_DARK)
            m.box((x, 0.76, f * 0.395), (0.07, 0.48, 0.03), CYAN, vary=0)
            porthole(m, (x, 1.86, f * 0.335), (0, 0, f), 0.15, GLOW_DEEP, BRASS, 10)

    # Bogen aus Keilsteinen, einer links ist abgebrochen
    def rib(t, grow):
        w = math.pi * (1 - t)
        return ((2.26 + grow) * math.cos(w), 2.8 + (2.12 + grow) * math.sin(w))

    parts = 13
    for i in range(parts):
        a, b = i / parts + 0.004, (i + 1) / parts - 0.004
        grow, thick = (0.33, 0.36) if i % 2 else (0.27, 0.31)
        if i == 6:
            grow, thick = 0.34, 0.44
        if i == 3:
            grow = 0.10
        color = [stone, stone2, worn][(i * 5) % 3]
        corners = [(*rib(q, g), z) for z in (-thick, thick) for q, g in ((a, -0.27), (b, -0.27), (b, grow), (a, grow))]
        front = [corners[4], corners[5], corners[6], corners[7]]
        back = [corners[0], corners[1], corners[2], corners[3]]
        for f, z in ((front, 0.05), (back, -0.05)):
            middle = tuple(sum(p[c] for p in f) / 4 for c in range(3))
            face = [tuple(p[c] + (middle[c] - p[c]) * 0.16 + (z if c == 2 else 0) for c in range(3)) for p in f]
            m.face(face, shine(color, 1.06), 0.06)
            for q in range(4):
                m.face([face[q], face[(q + 1) % 4], f[(q + 1) % 4], f[q]], shine(color, 0.92), 0.06)
        for q in range(4):
            m.face([front[q], front[(q + 1) % 4], back[(q + 1) % 4], back[q]], shine(color, 0.86 if q == 0 else 1.0), 0.08)
    for f in (-1, 1):
        porthole(m, (0, 4.93, f * 0.50), (0, 0, f), 0.21, CYAN, BRASS, 12, 6)
        # Kupferband mit Kerben auf der Bogenflaeche
        band = [rib(0.06 + 0.88 * i / 22, 0.0) for i in range(23)]
        for i in range(22):
            if i in (4, 5, 6, 10, 11):
                continue
            m.tube([(*band[i], f * 0.385), (*band[i + 1], f * 0.385)], 0.035, 4, [COPPER], cap=False)
    # Haengende Lampen an Ketten, oberhalb der Durchgangshoehe
    for x, top, y in ((-0.92, 4.42, 3.42), (0.92, 4.42, 3.30)):
        for k in range(5):
            m.torus((x, top - (k + 0.5) * (top - y - 0.12) / 5, 0), 0.075, 0.018, COPPER_DARK, 6, (1, 0, 0) if k % 2 else (0, 0, 1), 3)
        m.lathe([(0.03, 0.13), (0.11, 0.05), (0.11, 0.02)], 8, [BRASS], (x, y, 0))
        m.lathe([(0.085, 0.02), (0.10, -0.07), (0.03, -0.17)], 8, [CYAN], (x, y, 0), vary=0)
    return m


def dock():
    """Greifhaken-Station: Dreibein, Emaillesaeule mit Bullauge, drei Fangarme und der Fangring auf 2.17 m."""
    m = Model("dock", 7)
    for i in range(3):
        w = i * TAU / 3 + 0.55
        s, c = math.sin(w), math.cos(w)
        foot, knee = (0.55 * s, -0.14, 0.55 * c), (0.36 * s, 0.42, 0.36 * c)
        m.tube([foot, knee, (0.17 * s, 1.02, 0.17 * c)], [0.085, 0.10, 0.075], 6, [NAVY_LIGHT, NAVY])
        m.lathe([(0.13, -0.21), (0.13, -0.13), (0.07, -0.09)], 7, [COPPER_DARK, COPPER], (foot[0], 0, foot[2]))
        m.torus((0.40 * s, 0.30, 0.40 * c), 0.105, 0.03, BRASS, 8, unit(sub(knee, foot)), 4)
        # Fangarm: Messingbuegel, Stahlklaue, leuchtende Spitze
        v = w + TAU / 6
        s, c = math.sin(v), math.cos(v)
        path = arc([(0.16 * s, 1.36, 0.16 * c), (0.46 * s, 1.22, 0.46 * c), (0.70 * s, 1.46, 0.70 * c), (0.70 * s, 1.95, 0.70 * c)], 3)
        m.tube(path, [0.085, 0.085, 0.082, 0.08, 0.078, 0.075, 0.072, 0.066, 0.06, 0.055], 6, [BRASS, BRASS, COPPER, BRASS, BRASS, COPPER, BRASS])
        m.torus((0.70 * s, 1.93, 0.70 * c), 0.06, 0.025, COPPER_DARK, 7, cut=4)
        m.tube([(0.70 * s, 1.94, 0.70 * c), (0.72 * s, 2.14, 0.72 * c), (0.60 * s, 2.36, 0.60 * c)], [0.05, 0.055, 0.006], 5, [STEEL, CYAN], 0.02)
        m.blob((0.47 * s, 1.235, 0.47 * c), (0.105, 0.105, 0.105), CYAN, 0, None, 1, vary=0)
    m.lathe([(0.30, -0.18), (0.30, -0.04), (0.23, 0.03), (0.21, 0.7), (0.245, 0.78), (0.245, 1.05), (0.19, 1.12), (0.20, 1.45), (0.15, 1.55), (0.13, 1.82)], 10,
            [COPPER_DARK, COPPER, NAVY, NAVY_LIGHT, TEAL, NAVY_LIGHT, NAVY, COPPER, NAVY_LIGHT])  # fmt: skip
    for y, r in ((0.12, 0.235), (0.74, 0.245), (1.09, 0.235), (1.58, 0.165)):
        m.torus((0, y, 0), r, 0.032, BRASS, 12, cut=4)
    for f in (-1, 1):
        porthole(m, (0, 0.915, f * 0.24), (0, 0, f), 0.105, CYAN, BRASS, 10)
    # Fangring mit Seilwicklung, zeigt zum Spieler
    m.lathe([(0.10, 1.80), (0.12, 1.86), (0.06, 1.92)], 8, [BRASS, COPPER])
    for i in range(16):
        a, b = i * TAU / 16, (i + 1) * TAU / 16
        ring = [(0.255 * math.sin(q), 2.185 + 0.255 * math.cos(q), 0) for q in (a, b)]
        m.tube(ring, 0.066 if i % 4 else 0.076, 6, [BRASS if i % 4 else COPPER], cap=i % 4 == 0)
    return m


def honeycomb():
    """Wabenwand: sechseckige Zellen mit Wachsraendern, Honig in verschiedenen Fuellstaenden, Kupferrahmen am Fuss."""
    m = Model("honeycomb", 6)
    wax, wax_dark, honey, deep = (0.80, 0.60, 0.13), (0.62, 0.40, 0.09), (0.98, 0.70, 0.10), (0.38, 0.17, 0.05)
    size = 0.348
    step_x, step_y = 1.5 * size, math.sqrt(3) * size
    cells = []
    for col in range(-2, 3):
        top = {-2: 3, -1: 4, 0: 5, 1: 4, 2: 3}[col]
        for row in range(top):
            y = 0.32 + (row + (0.5 if col % 2 else 0)) * step_y
            cells.append((col * step_x, y, col, row))

    def hexa(x, y, r, z):
        return [(x + r * math.cos(i * TAU / 6), y + r * 0.985 * math.sin(i * TAU / 6), z) for i in range(6)]

    for x, y, col, row in cells:
        depth = 0.30 + 0.05 * ((col * 3 + row * 2) % 3 - 1) - 0.02 * row
        kind = (col * 5 + row * 3) % 7
        for f in (-1, 1):
            rim, lip = hexa(x, y, size * 1.02, f * depth), hexa(x, y, size * 0.92, f * (depth + 0.045))
            hole, back = hexa(x, y, size * 0.74, f * (depth + 0.02)), hexa(x, y, size * 0.66, f * (depth - 0.17))
            for i in range(6):
                j = (i + 1) % 6
                m.face([rim[i], rim[j], lip[j], lip[i]], shine(wax, 0.9), 0.08)
                m.face([lip[i], lip[j], hole[j], hole[i]], shine(wax, 1.12), 0.06)
                if kind not in (1, 5):
                    m.face([hole[i], hole[j], back[j], back[i]], [wax, wax, wax_dark, wax_dark], 0.08)
            if kind in (1, 5):
                # verdeckelte Zelle, leicht gewoelbt
                for i in range(6):
                    m.face([(x, y, f * (depth + 0.075)), hole[i], hole[(i + 1) % 6]], (0.90, 0.76, 0.34), 0.07)
            elif kind in (0, 3):
                m.face(back, HOT if kind == 0 else honey, 0.02)
            else:
                m.face(back, deep, 0.04)
                # halb gefuellt: Honigspiegel in der unteren Haelfte
                low = hexa(x, y, size * 0.70, f * (depth - 0.08))
                m.face([low[3], low[4], low[5], low[0]], honey, 0.04)
        outer = [hexa(x, y, size * 1.02, z) for z in (-depth, depth)]
        for i in range(6):
            j = (i + 1) % 6
            m.face([outer[0][i], outer[0][j], outer[1][j], outer[1][i]], wax_dark, 0.08)
    # Honignasen
    for x, y, f, length in ((-0.52, 1.93, 1, 0.42), (0.0, 1.22, 1, 0.34), (0.52, 1.33, 1, 0.46), (1.04, 0.95, 1, 0.3), (-1.04, 0.95, -1, 0.4), (0.0, 1.83, -1, 0.38), (0.52, 0.73, -1, 0.32), (-0.52, 0.73, 1, 0.26)):
        z = f * 0.325
        m.tube([(x, y - 0.16, z), (x, y - 0.16 - length * 0.55, z + f * 0.02), (x, y - 0.16 - length, z + f * 0.01)], [0.05, 0.036, 0.055], 5, [honey, honey], 0.03)
        m.blob((x, y - 0.18 - length, z + f * 0.01), (0.058, 0.075, 0.058), HOT, 0, None, 0, vary=0)
    # Imkerrahmen: Kupferschiene und Pfosten am Fuss
    for f in (-1, 1):
        m.tube([(-1.44, 0.13, f * 0.34), (1.44, 0.13, f * 0.34)], 0.045, 6, [COPPER])
        rivets(m, [(x * 0.36, 0.13, f * 0.385) for x in range(-3, 4)], 0.024)
    for s in (-1, 1):
        m.box((s * 1.44, 0.24, 0), (0.12, 0.5, 0.72), COPPER_DARK, taper=0.9)
        m.box((s * 1.44, 0.51, 0), (0.14, 0.06, 0.7), BRASS)
    return m


def relay():
    """Funkmast, 12.9 m: Gittermast mit Bullaugenkabine, Schuessel nach vorne, Isolatoren und Korb fuer das Leuchtfeuer.

    Das Leuchtfeuer selbst zeichnet das Spiel auf Hoehe 12.45.
    """
    m = Model("relay", 14)
    white, orange = (0.80, 0.79, 0.74), (0.74, 0.34, 0.18)

    def half(y):
        return pick([(0, 0.68), (5.9, 0.44), (11.2, 0.26)], y)

    levels = [0.0, 1.55, 3.0, 4.35, 5.6, 7.35, 8.5, 9.55, 10.5, 11.3]
    corners = [(-1, -1), (1, -1), (1, 1), (-1, 1)]
    for k, (a, b) in enumerate(zip(levels, levels[1:])):
        if k == 4:
            continue  # hier sitzt die Kabine
        ha, hb = half(a), half(b)
        for i, (x, z) in enumerate(corners):
            m.tube([(x * ha, a, z * ha), (x * hb, b, z * hb)], 0.058, 5, [orange if k % 2 else white], cap=False)
            u, v = corners[(i + 1) % 4]
            m.tube([(x * ha, a, z * ha), (u * hb, b, v * hb)], 0.022, 3, [STEEL_DARK], cap=False)
            m.tube([(u * ha, a, v * ha), (x * hb, b, z * hb)], 0.022, 3, [STEEL_DARK], cap=False)
            m.tube([(x * hb, b, z * hb), (u * hb, b, v * hb)], 0.034, 4, [BRASS], cap=False)
    for x, z in corners:
        m.box((x * 0.66, 0.03, z * 0.66), (0.30, 0.18, 0.30), COPPER_DARK, taper=0.8)
        m.lathe([(0.10, 0.1), (0.10, 0.2)], 6, [BRASS], (x * 0.67, 0, z * 0.67))
    # Kabine: Emailletrommel mit Kupferringen und warmen Bullaugen
    m.lathe([(0.46, 5.55), (0.70, 5.75), (0.70, 7.0), (0.62, 7.14), (0.30, 7.38)], 12, [COPPER_DARK, TEAL, COPPER, white], turn=TAU / 24)
    for y in (5.78, 6.98):
        m.torus((0, y, 0), 0.71, 0.05, COPPER, 14, cut=4)
    for i in range(6):
        w = TAU / 12 + i * TAU / 6
        porthole(m, (0.70 * math.sin(w), 6.40, 0.70 * math.cos(w)), (math.sin(w), 0, math.cos(w)), 0.19, HOT if i % 3 else CYAN, BRASS, 10)
    # Umlauf ueber der Kabine
    for i in range(8):
        a, b = i * TAU / 8, (i + 1) * TAU / 8
        p, q = [(0.74 * math.sin(w), 7.62, 0.74 * math.cos(w)) for w in (a, b)]
        m.tube([p, q], 0.022, 4, [BRASS], cap=False)
        m.tube([p, (p[0] * 0.93, 7.1, p[2] * 0.93)], 0.018, 3, [BRASS], cap=False)
    # Parabolspiegel nach +z
    y, z = 4.35, 0.62
    bowl = []
    for r, d in ((0.10, 0.0), (0.45, 0.07), (0.80, 0.24), (1.00, 0.40)):
        bowl.append([(r * math.cos(i * TAU / 16), y + r * math.sin(i * TAU / 16) * 0.98 + d * 0.25, z + d - r * math.sin(i * TAU / 16) * 0.18) for i in range(16)])
    for k, color in enumerate((COPPER, white, white)):
        for i in range(16):
            j = (i + 1) % 16
            m.face([bowl[k][i], bowl[k][j], bowl[k + 1][j], bowl[k + 1][i]], shine(color, 1.0 if i % 2 else 0.92), 0.02)
    m.face(bowl[0], BRASS)
    for i in range(16):
        m.tube([bowl[3][i], bowl[3][(i + 1) % 16]], 0.035, 4, [COPPER], cap=False)
    tip = (0, y + 0.18, z + 0.72)
    for i in (1, 6, 12):
        m.tube([bowl[3][i], tip], 0.016, 3, [STEEL_DARK], cap=False)
    m.blob(tip, (0.09, 0.09, 0.12), CYAN, 0, None, 1, vary=0)
    m.tube([(0, y, 0.2), (0, y, z + 0.02)], 0.10, 7, [COPPER_DARK])
    # Richtfunktrommeln und Isolatoren
    for h, turn in ((8.5, 0.0), (9.75, TAU / 4)):
        for s in (-1, 1):
            x, q = s * math.cos(turn), s * math.sin(turn)
            m.tube([(x * 0.25, h, q * 0.25), (x * 0.70, h, q * 0.70)], 0.03, 4, [STEEL_DARK])
            m.tube([(x * 0.66, h, q * 0.66), (x * 0.86, h, q * 0.86)], [0.26, 0.26], 10, [white])
            disc(m, (x * 0.87, h, q * 0.87), (x, 0, q), 0.21, TEAL, 10)
            m.torus((x * 0.84, h, q * 0.84), 0.26, 0.03, COPPER, 10, (x, 0, q), 4)
    m.lathe([(0.34, 11.25), (0.34, 11.38), (0.16, 11.42), (0.13, 11.6)], 8, [COPPER, BRASS, COPPER_DARK], turn=TAU / 16)
    for k in range(3):
        m.lathe([(0.12, 0), (0.21, 0.05), (0.12, 0.12)], 9, [TEAL, CREAM], (0, 11.55 + k * 0.13, 0))
    # Korb um das Leuchtfeuer
    m.lathe([(0.12, 11.94), (0.32, 12.0), (0.32, 12.06)], 8, [BRASS, COPPER])
    for i in range(6):
        w = i * TAU / 6
        m.tube([(r * math.sin(w), h, r * math.cos(w)) for r, h in ((0.30, 12.04), (0.41, 12.32), (0.37, 12.62), (0.10, 12.86))], 0.022, 4, [BRASS], cap=False)
    m.lathe([(0.20, 12.18), (0.24, 12.42), (0.16, 12.64)], 8, [RED, (1.0, 0.45, 0.22)], vary=0)
    m.lathe([(0.12, 12.84), (0.10, 12.89), (0.02, 12.93)], 7, [COPPER])
    return m


def aircraft(name, broken):
    """Kolbenflugboot im Stil alter Zukunftsbilder. broken: Wrack am Start, sonst die Rettungsfaehre am Ende."""
    m = Model(name, 31)
    shell = (0.78, 0.76, 0.68) if broken else (0.86, 0.85, 0.77)
    trim = TEAL_DARK if broken else TEAL
    burn = (1.75, 0.0, -1.0)  # hier steigt im Spiel der Rauch auf

    def sooty(color, p):
        if not broken:
            return color
        d = math.dist(p, burn)
        return mix(SOOT, color, min(1, max(0.12, (d - 0.7) / 1.5)))

    # Rumpf
    hull = [(-6.45, 0, 0.62, 0.10, 0.14), (-5.9, 0, 0.56, 0.26, 0.30), (-5.0, 0, 0.46, 0.46, 0.50), (-3.9, 0, 0.32, 0.76, 0.80), (-2.7, 0, 0.17, 1.06, 1.10),
            (-1.4, 0, 0.08, 1.25, 1.33), (0.0, 0, 0.05, 1.32, 1.42), (1.4, 0, 0.05, 1.31, 1.42), (2.6, 0, 0.0, 1.23, 1.30), (3.7, 0, -0.1, 1.06, 1.08),
            (4.6, 0, -0.22, 0.82, 0.80), (5.25, 0, -0.32, 0.55, 0.52)]  # fmt: skip

    def paint(k, i, w):
        up = math.sin(w)
        s, _, b, ra, rb = hull[k]
        color = trim if up < -0.35 else (COPPER if up < -0.12 else shell)
        if up > 0.88 and k > 1:
            color = shine(shell, 0.92)
        return sooty(color, (ra * math.cos(w), b + rb * up, s + 0.6))

    loft(m, hull, 18, paint, vary=0.03)
    # Nase: Kupferkranz und Scheinwerfer
    m.torus((0, -0.32, 5.27), 0.52, 0.07, COPPER, 14, (0, 0, 1), 5)
    loft(m, [(5.25, 0, -0.32, 0.46, 0.44), (5.6, 0, -0.34, 0.38, 0.36), (5.84, 0, -0.35, 0.2, 0.19)], 12, STEEL_DARK if broken else HOT, vary=0.02)
    # Kanzel: Glas in vier Feldern mit Messingspanten
    glass, bright = ((0.10, 0.24, 0.33), (0.20, 0.42, 0.52)) if broken else ((0.14, 0.40, 0.50), (0.36, 0.72, 0.78))
    canopy = [(1.55, 0.62, 1.38), (2.0, 0.84, 1.72), (2.7, 0.90, 1.79), (3.35, 0.84, 1.60), (4.0, 0.70, 1.12), (4.45, 0.50, 0.68)]
    rows = []
    for z, w, top in canopy:
        base = pick([(1.5, 0.55), (3.0, 0.45), (4.5, 0.12)], z)
        rows.append([(w * math.cos(i * math.pi / 8) * 1.05, base + (top - base) * math.sin(i * math.pi / 8) ** 0.8, z) for i in range(9)])
    for k in range(len(rows) - 1):
        for i in range(8):
            if broken and (k, i) in ((3, 2), (2, 5), (3, 3)):
                color = DARK
            else:
                color = [glass, bright, bright, glass][k % 4] if i in (2, 3) else mix(glass, bright, 0.25)
            m.face([rows[k][i], rows[k][i + 1], rows[k + 1][i + 1], rows[k + 1][i]], color, 0.05)
    m.face(rows[0], shell)
    for k in range(6):
        m.tube(rows[k], 0.04 if k in (0, 5) else 0.028, 4, [BRASS], cap=False)
    for i in (2, 4, 6):
        m.tube([row[i] for row in rows], 0.026, 4, [BRASS], cap=False)
    # Kupferspanten und Bullaugen
    for z in (1.42, -1.45, -3.0):
        s = [q for q in hull if q[0] <= z][-1], [q for q in hull if q[0] > z][0]
        t = (z - s[0][0]) / (s[1][0] - s[0][0])
        b, ra, rb = (s[0][c] + (s[1][c] - s[0][c]) * t for c in (2, 3, 4))
        ring = [((ra + 0.02) * math.cos(i * TAU / 18), b + (rb + 0.02) * math.sin(i * TAU / 18), z) for i in range(19)]
        m.tube(ring, 0.045, 4, [COPPER], cap=False)
    for f in (-1, 1):
        for i, z in enumerate((0.95, 0.15, -0.65, -2.1)):
            x = pick([(-3, 1.0), (-2.1, 1.12), (-1.4, 1.2), (0, 1.255), (1.4, 1.25)], z)
            dead = broken and not (f == -1 and i == 1)
            porthole(m, (f * x, 0.52, z), (f, 0.3, 0), 0.24, (0.15, 0.31, 0.40) if dead else (HOT if i % 2 else CYAN), BRASS, 12)
    # Einstiegsluke links, beim Wrack einen Spalt offen
    m.box((-1.33, -0.02, -1.35), (0.05, 1.3, 0.8), TEAL if not broken else DARK, vary=0.02)
    if broken:
        m.box((-1.50, -0.1, -0.82), (0.07, 1.25, 0.78), TEAL_DARK, 0.45)

    # Tragflaechen: Profil aus acht Punkten je Schnitt
    def wing_cut(x, front, back, thick, y):
        shape = ((1, 0), (0.86, 0.6), (0.5, 1), (0.0, 0.8), (-1, 0.06), (0.0, -0.5), (0.5, -0.62), (0.86, -0.42))
        return [(x, y + thick * h, front * u if u > 0 else -back * u) for u, h in shape]

    for f in (-1, 1):
        cuts = [(1.0, 1.35, -1.42, 0.27), (2.4, 1.32, -1.40, 0.25), (4.1, 1.22, -1.32, 0.21), (5.1, 1.12, -1.24, 0.18), (6.0, 1.0, -1.15, 0.15), (6.85, 0.82, -1.0, 0.12), (7.25, 0.45, -0.65, 0.07)]
        rings = [wing_cut(f * x, a, b, t, -0.36 + 0.02 * x) for x, a, b, t in cuts]
        torn = 3 if broken and f == 1 else -1
        for k in range(len(rings) - 1):
            for i in range(8):
                p, q = rings[k][i], rings[k + 1][i]
                color = shell if i in (1, 2, 3) else (COPPER if i in (0, 7) else trim)
                if k == 5:
                    color = COPPER if not broken else RED
                if k == torn:
                    if i in (1, 2, 3):
                        continue
                    color = shine(color, 0.75)
                m.face([rings[k][i], rings[k][(i + 1) % 8], rings[k + 1][(i + 1) % 8], q], sooty(color, mix(p, q, 0.5)), 0.05)
        m.face(rings[0], shell)
        m.face(rings[-1], COPPER)
        if torn > 0:
            # offene Flaeche: Holme, Rippen, aufgebogenes Blech
            for z in (0.55, -0.45):
                m.tube([(f * 5.05, -0.15, z), (f * 6.05, -0.15, z)], 0.05, 5, [COPPER_DARK])
            for x in (5.3, 5.65):
                m.box((f * x, -0.22, -0.05), (0.04, 0.16, 1.9), STEEL_DARK)
            m.face([(f * 5.1, -0.10, 0.5), (f * 5.1, -0.10, -0.6), (f * 5.32, 0.22, -0.4), (f * 5.28, 0.16, 0.3)], shell)
            m.face([(f * 6.0, -0.10, 0.3), (f * 6.0, -0.13, -0.7), (f * 5.75, 0.12, -0.5)], shine(shell, 0.85))
        # Positionslicht
        m.blob((f * 7.22, -0.2, 0.25), (0.10, 0.09, 0.2), (0.42, 0.20, 0.16) if broken else (CYAN if f == 1 else HOT), 0, None, 1, vary=0)
        # Querruderfugen und Verstrebung
        m.tube([(f * 4.3, -0.14, -0.72), (f * 6.7, -0.10, -0.6)], 0.018, 3, [COPPER_DARK], cap=False)
        m.tube([(f * 1.22, -0.95, 0.3), (f * 2.55, -0.52, 0.25)], 0.05, 5, [BRASS])

        # Triebwerk in der Tonne
        x, y = f * 3.23, -0.2
        body = [(2.02, 0.60), (2.08, 0.76), (1.75, 0.82), (1.1, 0.80), (0.0, 0.78), (-1.1, 0.68), (-1.85, 0.46), (-2.1, 0.32)]

        def nacelle(k, i, w):
            color = [COPPER, COPPER, trim, shell, trim, COPPER, COPPER_DARK][k]
            return sooty(color, (x, y, body[k][0] - 0.3))

        loft(m, [(z, x, y, r, r) for z, r in body], 14, nacelle, cap=False)
        disc(m, (x, y, 1.85), (0, 0, 1), 0.62, DARK, 14)
        disc(m, (x, y, -2.08), (0, 0, -1), 0.32, SOOT if broken else HOT, 10)
        for i in range(7):
            w = i * TAU / 7
            m.box((x + 0.40 * math.sin(w), y + 0.40 * math.cos(w), 1.88), (0.14, 0.14, 0.10), STEEL_DARK)
        for z, r in ((1.1, 0.82), (-1.1, 0.70)):
            m.torus((x, y, z), r, 0.04, BRASS, 14, (0, 0, 1), 4)
        m.tube([(x, y, 1.85), (x, y, 2.2), (x, y, 2.42), (x, y, 2.56)], [0.2, 0.2, 0.13, 0.02], 8, [BRASS, COPPER, BRASS])
        for i in range(3):
            w = 0.5 + i * TAU / 3 + (0.7 if f == 1 else 0)
            s, c = math.sin(w), math.cos(w)
            if broken and f == 1 and i == 1:
                m.tube([(x + 0.15 * s, y + 0.15 * c, 2.24), (x + 0.42 * s, y + 0.42 * c, 2.26)], [0.07, 0.03], 4, [STEEL_DARK])
                continue
            bend = (0.35 if broken and f == -1 and i == 0 else 0) + (0.2 if broken and i == 2 else 0)
            blade = []
            for r, wide, back in ((0.15, 0.07, 0), (0.5, 0.13, 0), (0.95, 0.12, bend * 0.4), (1.32, 0.06, bend)):
                px, py = x + r * s, y + r * c
                blade.append(((px + wide * c, py - wide * s, 2.28 - back), (px - wide * c, py + wide * s, 2.20 - back)))
            for k in range(3):
                m.face([blade[k][0], blade[k][1], blade[k + 1][1], blade[k + 1][0]], RED if k == 2 else STEEL_DARK, 0.04)
                m.face([(q[0], q[1], q[2] - 0.03) for q in (blade[k][0], blade[k][1], blade[k + 1][1], blade[k + 1][0])], shine(STEEL_DARK, 0.8), 0.04)
        # Auspuffrohre
        for i in range(3):
            m.tube([(x + f * 0.62, y + 0.42 - i * 0.22, 0.9 - i * 0.3), (x + f * 0.80, y + 0.42 - i * 0.24, 0.55 - i * 0.3), (x + f * 0.82, y + 0.40 - i * 0.25, 0.2 - i * 0.3)], 0.05, 5, [COPPER_DARK, SOOT])
        if not broken:
            # Schwebeduesen der Faehre: das Spiel zeichnet die Ringe ab y = -1.19 nach unten
            m.lathe([(0.42, -0.95), (0.56, -1.02), (0.60, -1.16)], 12, [COPPER, BRASS], (x, 0, 0))
            disc(m, (x, -1.13, 0), (0, 1, 0), 0.52, CYAN, 12)
            # Kufen
            for z in (1.4, -1.4):
                m.tube([(x, -0.8, z * 0.8), (x + f * 0.1, -1.82, z)], 0.055, 5, [STEEL])
            m.tube([(x + f * 0.1, -1.72, 2.0), (x + f * 0.1, -1.88, 1.65), (x + f * 0.1, -1.88, -1.75)], 0.09, 6, [COPPER])
            # Endscheiben an den Fluegeln
            m.face([(f * 7.2, -0.25, 0.75), (f * 7.2, -0.25, -1.0), (f * 7.3, 0.75, -1.25), (f * 7.3, 0.75, -0.55)], TEAL)
            m.tube([(f * 7.2, -0.25, 0.75), (f * 7.3, 0.75, -0.55), (f * 7.3, 0.75, -1.25)], 0.035, 4, [CYAN], 0)

    # Leitwerk
    for f in (-1, 1):
        cut = [(0.15, -4.75, -5.95, 0.07), (1.6, -4.95, -5.9, 0.06), (2.6, -5.2, -5.85, 0.045), (2.97, -5.45, -5.75, 0.03)]
        for k in range(3):
            (x0, a0, b0, t0), (x1, a1, b1, t1) = cut[k], cut[k + 1]
            for s in (-1, 1):
                m.face([(f * x0, 0.72 + s * t0, a0), (f * x1, 0.76 + s * t1, a1), (f * x1, 0.76 + s * t1, b1), (f * x0, 0.72 + s * t0, b0)], RED if k == 2 else (shell if s == 1 else trim), 0.05)
        m.tube([(f * q[0], 0.72 + 0.013 * q[0], q[1]) for q in cut] + [(f * q[0], 0.72 + 0.013 * q[0], q[2]) for q in reversed(cut)], 0.05, 4, [COPPER], cap=False)
    fin = [(0.75, -4.35, -6.15), (1.5, -4.85, -6.25), (2.3, -5.35, -6.35), (2.78, -5.8, -6.38)]
    for k in range(3):
        (y0, a0, b0), (y1, a1, b1) = fin[k], fin[k + 1]
        for s in (-1, 1):
            t0, t1 = 0.08 - 0.015 * k, 0.065 - 0.015 * k
            m.face([(s * t0, y0, a0), (s * t0, y0, b0), (s * t1, y1, b1), (s * t1, y1, a1)], [trim, CREAM, RED][k], 0.04)
    m.tube([(0, y, a) for y, a, b in fin] + [(0, y, b) for y, a, b in reversed(fin)], 0.055, 4, [COPPER], cap=False)
    for s in (-1, 1):
        disc(m, (s * 0.10, 1.85, -5.65), (s, 0, 0), 0.24, BRASS, 12)
        disc(m, (s * 0.11, 1.85, -5.65), (s, 0, 0), 0.15, TEAL, 10)
    # Funkmast auf dem Ruecken
    m.tube([(0, 1.42, -0.6), (0, 1.75 if broken else 2.05, -0.75)], 0.03, 4, [COPPER])
    if broken:
        # Notflicken und lose Bleche an der Brandstelle
        for x, y, z, turn in ((1.05, 0.95, -0.7, 0.3), (0.85, 1.12, -1.6, -0.2)):
            m.face([(x - 0.05, y + 0.08, z - 0.3), (x + 0.22, y - 0.22, z - 0.25), (x + 0.3 + turn * 0.3, y - 0.1, z + 0.28), (x, y + 0.14, z + 0.22)], COPPER_DARK)
    else:
        # Bodenluke, durch die die Figur an Bord schwebt
        m.lathe([(0.70, -1.40), (0.78, -1.44), (0.70, -1.48)], 14, [COPPER, BRASS], cap=False)
        disc(m, (0, -1.42, 0), (0, 1, 0), 0.70, CYAN, 14)
    return m


def spaceship():
    """Abgestuerztes Raumschiff am Start: Hitzekacheln, Raketentriebwerke, schraege Leitflossen, aufgerissene Huelle.

    Der Umriss passt zu den Hindernissen in BuildHulls (Rumpf, Tragflaechen, Leitwerk, zwei Triebwerke). Die Brandstellen
    stehen auch in Fernlicht.CrashFire.cs (WreckFires), beide muessen zusammenpassen.
    """
    m = Model("plane", 31)
    shell, warm = (0.80, 0.79, 0.73), (0.76, 0.74, 0.67)
    tile, tile_light = (0.13, 0.15, 0.20), (0.20, 0.23, 0.29)
    hot, ember = (1.0, 0.86, 0.34), (0.95, 0.36, 0.10)
    burns = [((1.15, 0.75, -1.0), 1.7), ((5.55, -0.1, 0.0), 1.1), ((3.23, 0.4, -1.3), 1.0), ((-0.35, 1.0, -4.5), 1.1)]

    def sooty(color, p):
        """Russ rund um die Brandstellen, Schmauch an der Nase."""
        clean = min(1, max(0.1, min((math.dist(p, at) - reach * 0.35) / reach for at, reach in burns)))
        nose = min(1, max(0.35, (6.2 - p[2]) / 1.6))
        return mix(SOOT, color, clean * nose)

    # Rumpf: Tropfenform mit spitzer Nase, in kurzen Abschnitten, damit Kacheln und Nahtstellen entstehen
    length = [(-5.3, 0.42, 0.62, 0.64), (-4.9, 0.40, 0.80, 0.82), (-4.3, 0.33, 0.96, 0.98), (-3.6, 0.25, 1.09, 1.12), (-2.8, 0.16, 1.19, 1.23), (-2.0, 0.10, 1.26, 1.32), (-1.5, 0.08, 1.29, 1.36), (-1.0, 0.06, 1.31, 1.39),
              (-0.5, 0.05, 1.32, 1.41), (0.1, 0.05, 1.32, 1.42), (0.8, 0.05, 1.32, 1.42), (1.5, 0.05, 1.30, 1.40), (2.2, 0.02, 1.26, 1.34), (2.9, -0.04, 1.17, 1.22), (3.6, -0.12, 1.03, 1.05), (4.2, -0.19, 0.86, 0.86), (4.8, -0.26, 0.65, 0.63), (5.3, -0.31, 0.44, 0.42)]  # fmt: skip
    hull = [(z, 0, y, rx, ry) for z, y, rx, ry in length]
    sides = 24
    # Das Leck: fehlende Bleche rechts oben an der groessten Brandstelle, ein kleineres am Heck
    leak = {(6, 2), (6, 3), (7, 1), (7, 2), (7, 3), (7, 4), (8, 1), (8, 2), (8, 3), (5, 3), (1, 7), (1, 8), (2, 7)}

    def paint(k, i, w):
        up = math.sin(w - math.pi / sides)
        z, _, b, ra, rb = hull[k]
        if up < -0.30:
            color = tile if (k + i) % 2 else tile_light
        elif up < -0.05:
            color = COPPER if k % 5 else BRASS
        elif up > 0.93:
            color = TEAL_DARK
        else:
            color = shell if (k + i // 3) % 4 else warm
        if k in (12, 13) and -0.05 < up < 0.93:
            color = RED
        return sooty(color, (ra * math.cos(w), b + rb * up, z + 0.25))

    loft(m, hull, sides, paint, vary=0.035, skip=lambda k, i: (k, i) in leak)
    # Innenleben hinter dem Leck: dunkle Wanne, Spanten, gluehende Leitungen
    loft(m, [(z, 0, b, ra * 0.8, rb * 0.8) for z, _, b, ra, rb in hull[:11]], 12, lambda k, i, w: SOOT if (k + i) % 3 else DARK, vary=0.08)
    for z in (-1.75, -1.25, -0.75, -0.2):
        rib = [(1.22 * math.cos(w), 0.06 + 1.3 * math.sin(w), z) for w in (0.1 + j * 0.2 for j in range(8))]
        m.tube(rib, 0.045, 4, [STEEL_DARK], cap=False)
    for y, x, color in ((0.45, 1.10, ember), (0.72, 1.0, hot), (0.98, 0.78, CYAN)):
        m.tube(arc([(x - 0.05, y, -2.0), (x + 0.08, y + 0.05, -1.4), (x - 0.02, y - 0.06, -0.8), (x + 0.05, y + 0.02, -0.1)], 2), 0.035, 5, [color], 0)
    # aufgebogene Bleche rund um das Leck
    for p, q, tip in (((1.32, 0.18, -1.45), (1.32, 0.18, -0.75), (1.78, 0.02, -1.0)), ((0.75, 1.24, -1.4), (0.70, 1.26, -0.6), (1.0, 1.72, -0.85)), ((1.22, 0.55, -0.02), (0.98, 0.98, -0.05), (1.45, 1.0, 0.18)), ((1.18, 0.62, -2.0), (0.92, 1.0, -1.98), (1.42, 1.02, -2.2))):
        m.face([p, q, tip], warm, 0.05)
        m.face([(c[0] - 0.02, c[1] - 0.02, c[2]) for c in (q, p, tip)], SOOT, 0.05)

    # Nase: gestauchter Hitzeschild mit Messsonde
    m.torus((0, -0.31, 5.3), 0.44, 0.065, COPPER, 16, (0, 0, 1), 5)
    loft(m, [(5.3, 0, -0.31, 0.42, 0.40), (5.6, 0.02, -0.34, 0.33, 0.31), (5.85, 0.05, -0.39, 0.19, 0.17), (5.98, 0.09, -0.43, 0.06, 0.05)], 14, lambda k, i, w: [COPPER_DARK, SOOT, SOOT][k], vary=0.08)
    m.tube([(0.07, -0.42, 5.9), (0.12, -0.36, 6.2), (0.30, -0.20, 6.38)], [0.035, 0.025, 0.012], 5, [BRASS])
    # Spantringe
    for k in (3, 6, 11, 14):
        z, _, b, ra, rb = hull[k]
        ring = [((ra + 0.015) * math.cos(j * TAU / 24), b + (rb + 0.015) * math.sin(j * TAU / 24), z) for j in range(25)]
        ring = [p for p in ring if k != 6 or not (p[0] > 0.7 and p[1] > 0.1)]
        for part in ([ring] if k != 6 else [ring[:1], ring[1:]]):
            if len(part) > 1:
                m.tube(part, 0.035, 4, [COPPER], cap=False)

    # Kanzel: flaches Panzerglas, das in den Rumpf uebergeht, zwei Felder geborsten
    glass, bright = (0.08, 0.20, 0.30), (0.20, 0.44, 0.54)
    canopy = [(1.25, 0.50, 1.36), (1.8, 0.74, 1.66), (2.5, 0.82, 1.72), (3.2, 0.78, 1.48), (3.9, 0.62, 0.98), (4.4, 0.40, 0.56)]
    rows = []
    for z, w, top in canopy:
        base = pick([(1.2, 0.85), (2.5, 0.62), (4.4, 0.18)], z)
        rows.append([(w * math.cos(j * math.pi / 10) * 1.06, base + (top - base) * math.sin(j * math.pi / 10) ** 0.75, z) for j in range(11)])
    for k in range(len(rows) - 1):
        for i in range(10):
            broken = (k, i) in ((3, 2), (3, 3), (2, 6))
            color = DARK if broken else (bright if (i + k) % 5 in (1, 2) else glass)
            m.face([rows[k][i], rows[k][i + 1], rows[k + 1][i + 1], rows[k + 1][i]], color, 0.05)
    m.face(rows[0], shell)
    for k in range(6):
        m.tube(rows[k], 0.045 if k in (0, 5) else 0.026, 4, [COPPER if k in (0, 5) else NAVY], cap=False)
    for i in (0, 3, 5, 7, 10):
        m.tube([row[i] for row in rows], 0.028, 4, [COPPER if i in (0, 10) else NAVY], cap=False)
    # Sprungkanten im Glas
    m.tube([rows[3][3], mix(rows[3][3], rows[4][2], 0.5), rows[4][2]], 0.012, 3, [CREAM], cap=False)

    # Bullaugen, eines leuchtet noch
    for f in (-1, 1):
        for i, z in enumerate((0.75, 0.05, -2.75, -3.45)):
            if f == 1 and i == 1:
                continue
            ra = pick([(-3.6, 1.09), (-2.8, 1.19), (0, 1.31), (1, 1.31)], z)
            porthole(m, (f * ra * 0.965, 0.42, z), (f, 0.28, 0), 0.2, CYAN if (f, i) == (-1, 1) else (0.13, 0.28, 0.37), BRASS, 14, 0)
    # Einstiegsluke links, einen Spalt offen, innen brennt noch Licht
    loft(m, [(-1.345, 0.0, -1.35, 0.62, 0.40), (-1.30, 0.0, -1.35, 0.62, 0.40)], 12, BRASS, "x", 5.0, vary=0.02)
    m.box((-1.352, 0.0, -1.35), (0.02, 1.08, 0.64), hot, vary=0)
    m.box((-1.56, -0.03, -0.83), (0.08, 1.16, 0.74), TEAL_DARK, 0.5)
    m.box((-1.60, -0.03, -0.83), (0.06, 0.12, 0.40), HOT, 0.5, vary=0)

    # Lagesteuerduesen: je vier kleine Glocken an Bug und Heck
    for f in (-1, 1):
        for z, r, y in ((4.0, 0.86, 0.05), (-4.35, 0.92, 0.62)):
            m.box((f * r, y, z), (0.16, 0.24, 0.34), NAVY)
            for dy, dz in ((0.09, 0.09), (0.09, -0.09), (-0.07, 0.09), (-0.07, -0.09)):
                m.tube([(f * (r + 0.06), y + dy, z + dz), (f * (r + 0.17), y + dy * 1.3, z + dz * 1.2)], [0.025, 0.05], 6, [COPPER_DARK])

    def bell(x, y, z, r, depth, glow):
        """Raketenglocke nach hinten, innen dunkel mit gluehendem Hals."""
        curve = [(0.0, 0.42), (0.18, 0.36), (0.45, 0.60), (0.75, 0.84), (1.0, 1.0)]
        loft(m, [(z - depth * t, x, y, r * q, r * q) for t, q in curve], 16, lambda k, i, w: [STEEL_DARK, COPPER, STEEL if i % 2 else STEEL_DARK, COPPER_DARK][k], cap=False, vary=0.04)
        loft(m, [(z - depth * t - 0.005, x, y, r * q * 0.93, r * q * 0.93) for t, q in curve[1:]], 16, lambda k, i, w: [glow, SOOT, SOOT][k], cap=False, vary=0.05)
        disc(m, (x, y, z - depth * 0.2), (0, 0, -1), r * 0.36, glow, 12, vary=0)
        m.torus((x, y, z - depth), r, 0.035, BRASS, 16, (0, 0, 1), 4)
        for i in range(4):
            w = (i + 0.5) * TAU / 4
            m.tube([(x + r * 0.55 * math.cos(w), y + r * 0.55 * math.sin(w), z + 0.05), (x + r * 0.72 * math.cos(w), y + r * 0.72 * math.sin(w), z - depth * 0.5)], 0.03, 5, [BRASS])

    # Haupttriebwerk am Heck, dazu zwei kleine
    m.torus((0, 0.42, -5.3), 0.63, 0.07, COPPER, 18, (0, 0, 1), 5)
    bell(0, 0.42, -5.3, 0.66, 0.95, ember)
    for f in (-1, 1):
        bell(f * 0.66, 0.02, -5.0, 0.24, 0.5, SOOT)

    # Tragflaechen: duenne Deltafluegel mit Hitzekante, rechts abgerissen
    def cut(x, front, back, thick, y):
        shape = ((1, 0), (0.8, 0.55), (0.3, 1), (-0.4, 0.8), (-1, 0.1), (-0.4, -0.6), (0.3, -0.8), (0.8, -0.5))
        middle, half = (front + back) / 2, (front - back) / 2
        return [(x, y + thick * h, middle + half * u) for u, h in shape]

    for f in (-1, 1):
        plan = [(1.0, 1.55, -1.45, 0.25), (2.4, 1.38, -1.42, 0.23), (3.6, 1.20, -1.38, 0.19), (4.6, 1.02, -1.34, 0.16), (5.4, 0.84, -1.30, 0.13), (6.1, 0.64, -1.26, 0.10), (6.75, 0.42, -1.22, 0.07)]
        rings = [cut(f * x, a, b, t, -0.36 + 0.02 * x) for x, a, b, t in plan]
        torn = 4 if f == 1 else -1
        for k in range(len(rings) - 1):
            for i in range(8):
                j = (i + 1) % 8
                if i in (0, 7):
                    color = tile if k % 2 else tile_light
                elif i in (4, 5, 6):
                    color = tile if (i + k) % 2 else tile_light
                else:
                    color = (RED if k == 4 else shell) if i != 3 else TEAL_DARK
                if k == torn and i in (1, 2, 3):
                    continue
                m.face([rings[k][i], rings[k][j], rings[k + 1][j], rings[k + 1][i]], sooty(color, mix(rings[k][i], rings[k + 1][i], 0.5)), 0.05)
        m.face(rings[-1], COPPER)
        if torn > 0:
            for z in (0.45, -0.2, -0.85):
                m.tube([(f * 5.35, -0.24, z), (f * 6.15, -0.22, z)], 0.045, 5, [STEEL_DARK])
            for x in (5.55, 5.85):
                m.box((f * x, -0.24, -0.25), (0.04, 0.16, 1.8), STEEL_DARK)
            m.tube([(f * 5.45, -0.18, 0.2), (f * 5.7, -0.10, 0.0), (f * 6.0, -0.20, -0.3)], 0.03, 5, [ember], 0)
            for p, q, tip in (((5.4, -0.12, 0.5), (5.4, -0.12, -0.4), (5.72, 0.28, 0.0)), ((6.1, -0.14, 0.2), (6.1, -0.15, -0.9), (5.8, 0.14, -0.5))):
                m.face([p, q, tip], shell, 0.05)
                m.face([(c[0], c[1] - 0.02, c[2]) for c in (q, p, tip)], SOOT, 0.05)
        # Fluegelohren, das rechte ist abgeknickt
        tip = [(0.42, 0.0), (-1.22, 0.0), (-1.45, 0.95), (-0.75, 0.95)]
        lean = 0.22 if f == -1 else 1.0
        ear = [(f * (6.75 + h * lean), -0.22 + h * (1 if f == -1 else 0.45), z) for z, h in tip]
        m.face(ear, TEAL, 0.03)
        m.face([(p[0] + f * 0.05, p[1], p[2]) for p in ear], RED, 0.03)
        m.tube(ear + ear[:1], 0.04, 4, [COPPER], cap=False)
        m.blob((f * 6.78, -0.2, 0.3), (0.08, 0.08, 0.14), CYAN if f == -1 else (0.40, 0.18, 0.15), 0, None, 1, vary=0)
        # Klappenfuge und Nietenreihe
        m.tube([(f * 1.6, -0.17, -1.08), (f * 5.2, -0.13, -1.0)], 0.016, 3, [NAVY], cap=False)

        # Raketengondel
        x, y = f * 3.23, -0.2
        pod = [(2.1, 0.04), (1.95, 0.24), (1.65, 0.45), (1.2, 0.64), (0.6, 0.76), (-0.1, 0.80), (-0.8, 0.78), (-1.3, 0.68), (-1.6, 0.54)]
        open_pod = {(5, 2), (5, 3), (5, 4), (6, 2), (6, 3), (6, 4), (6, 5)} if f == 1 else set()

        def nacelle(k, i, w):
            color = [RED, RED, COPPER, shell, shell, TEAL_DARK if i % 4 else BRASS, NAVY, COPPER_DARK][k]
            return sooty(color, (x + pod[k][1] * math.cos(w), y + pod[k][1] * math.sin(w), pod[k][0] - 0.3))

        loft(m, [(z, x, y, r, r) for z, r in pod], 16, nacelle, cap=False, skip=lambda k, i: (k, i) in open_pod)
        if open_pod:
            # freigelegte Brennkammer mit gluehender Spule
            m.tube([(x, y, 0.1), (x, y, -1.4)], 0.42, 12, [DARK])
            for i in range(5):
                m.torus((x, y, -0.15 - i * 0.24), 0.47, 0.05, ember if i % 2 else COPPER_DARK, 14, (0, 0, 1), 4, vary=0.02)
        for z, r in ((1.2, 0.66), (0.0, 0.82)):
            m.torus((x, y, z), r, 0.035, BRASS, 16, (0, 0, 1), 4)
        for i in range(6):
            # Kuehlrippen
            w = 0.4 + i * TAU / 6
            c, s = math.cos(w), math.sin(w)
            m.face([(x + 0.72 * c, y + 0.72 * s, 0.85), (x + 0.92 * c, y + 0.92 * s, 0.55), (x + 0.92 * c, y + 0.92 * s, 0.15), (x + 0.80 * c, y + 0.80 * s, 0.05)], COPPER_DARK, 0.03)
            m.face([(x + 0.72 * c - 0.02 * s, y + 0.72 * s + 0.02 * c, 0.85), (x + 0.92 * c - 0.02 * s, y + 0.92 * s + 0.02 * c, 0.55), (x + 0.92 * c - 0.02 * s, y + 0.92 * s + 0.02 * c, 0.15), (x + 0.80 * c - 0.02 * s, y + 0.80 * s + 0.02 * c, 0.05)], COPPER, 0.03)
        bell(x, y, -1.55, 0.6, 0.62, ember if f == 1 else SOOT)

        # Schraege Leitflossen
        fin = [(0.45, 0.80, -3.7, -5.35, 0.09), (1.05, 1.55, -4.35, -5.75, 0.07), (1.62, 2.25, -4.95, -6.05, 0.05), (1.95, 2.65, -5.35, -6.15, 0.03)]
        if f == 1:
            fin = fin[:3] + [(1.72, 2.36, -5.30, -5.95, 0.03)]  # Spitze abgebrochen
        for k in range(3):
            (x0, y0, a0, b0, t0), (x1, y1, a1, b1, t1) = fin[k], fin[k + 1]
            for s in (-1, 1):
                quad = [(f * x0 + s * t0, y0, a0), (f * x0 + s * t0, y0, b0), (f * x1 + s * t1, y1, b1), (f * x1 + s * t1, y1, a1)]
                m.face(quad, sooty([TEAL_DARK, shell, RED][k], quad[0]), 0.04)
        edge = [(f * q[0], q[1], q[2]) for q in fin] + [(f * q[0], q[1], q[3]) for q in reversed(fin)]
        m.tube(edge, 0.05, 4, [COPPER], cap=False)
        disc(m, (f * 1.42, 1.86, -5.3), (f * 0.8, -0.6, 0), 0.2, BRASS, 14)
        disc(m, (f * 1.44, 1.85, -5.3), (f * 0.8, -0.6, 0), 0.13, TEAL, 12)

    # Richtantenne auf dem Ruecken, geknickt
    m.tube([(0, 1.38, 0.1), (0, 1.78, 0.0), (-0.12, 1.95, -0.15)], 0.035, 5, [COPPER])
    axis = unit((-0.5, 0.65, 0.55))
    dish = [(0.03, 0.0), (0.16, 0.03), (0.27, 0.09), (0.34, 0.17)]
    a = unit(cross(axis, (0, 1, 0)))
    b = cross(axis, a)
    base = (-0.14, 1.97, -0.15)
    rings = [[tuple(base[c] + axis[c] * h + r * (math.cos(j * TAU / 12) * a[c] + math.sin(j * TAU / 12) * b[c]) for c in range(3)) for j in range(12)] for r, h in dish]
    m.rings(rings, [CREAM, CREAM, COPPER], 0.03, False)
    m.rings([[tuple(p[c] + axis[c] * 0.012 for c in range(3)) for p in ring] for ring in rings], [TEAL_DARK], 0.03, False)
    m.tube([base, tuple(base[c] + axis[c] * 0.3 for c in range(3))], [0.014, 0.01], 4, [BRASS])
    return m


def shuttle():
    return aircraft("shuttle", False)


def chest():
    """Ausruestungstruhe mit dem Kaelteanzug: Emaillekorpus, gewoelbter Deckel, Kupferbaender, Drehverschluss."""
    m = Model("chest", 3)
    m.box((0, 0.05, 0), (1.70, 0.10, 0.96), COPPER_DARK)
    m.box((0, 0.35, 0), (1.62, 0.54, 0.90), TEAL, taper=1.03)
    # Deckel als halbe Tonne
    lid = [(-0.50, 0.62), (-0.50, 0.74), (-0.40, 0.92), (-0.20, 1.02), (0.20, 1.02), (0.40, 0.92), (0.50, 0.74), (0.50, 0.62)]
    for k in range(7):
        (z0, y0), (z1, y1) = lid[k], lid[k + 1]
        m.face([(-0.85, y0, z0), (0.85, y0, z0), (0.85, y1, z1), (-0.85, y1, z1)], CREAM if 0 < k < 6 else COPPER, 0.03)
    for s in (-1, 1):
        m.face([(s * 0.85, y, z) for z, y in lid], shine(CREAM, 0.9))
    m.face([(-0.85, 0.62, -0.5), (0.85, 0.62, -0.5), (0.85, 0.62, 0.5), (-0.85, 0.62, 0.5)], COPPER_DARK)
    # Baender ueber Korpus und Deckel
    for x in (-0.58, 0.58):
        path = [(x, 0.02, -0.505), (x, 0.60, -0.525), (x, 0.76, -0.525), (x, 0.94, -0.42), (x, 1.045, -0.21), (x, 1.045, 0.21), (x, 0.94, 0.42), (x, 0.76, 0.525), (x, 0.60, 0.525), (x, 0.02, 0.505)]
        for p, q in zip(path, path[1:]):
            a, b = (0.075, 0, 0), sub(q, p)
            n = tuple(v * 0.03 for v in unit(cross(a, b)))
            quad = [(x - 0.075, p[1], p[2]), (x + 0.075, p[1], p[2]), (x + 0.075, q[1], q[2]), (x - 0.075, q[1], q[2])]
            top = [tuple(v + n[c] * 0.5 for c, v in enumerate(u)) for u in quad]
            low = [tuple(v - n[c] for c, v in enumerate(u)) for u in quad]
            m.face(top, COPPER, 0.05)
            m.face(low, COPPER, 0.05)
            for i in (1, 3):
                m.face([top[i], top[(i + 1) % 4], low[(i + 1) % 4], low[i]], COPPER_DARK, 0.05)
        rivets(m, [(x, y, f * 0.535) for y in (0.14, 0.44, 0.70) for f in (-1, 1)], 0.028)
    for f in (-1, 1):
        # Drehverschluss in der Mitte, Leuchtanzeige daneben
        m.box((0, 0.58, f * 0.49), (0.32, 0.30, 0.07), BRASS)
        porthole(m, (0, 0.58, f * 0.53), (0, 0, f), 0.10, CYAN, COPPER_DARK, 10)
        for s in (-1, 1):
            m.box((s * 0.32, 0.30, f * 0.468), (0.22, 0.09, 0.03), COPPER_DARK)
            m.box((s * 0.32, 0.30, f * 0.485), (0.17, 0.045, 0.02), CYAN, vary=0)
        m.box((0, 0.18, f * 0.462), (0.62, 0.05, 0.03), CREAM)
    for s in (-1, 1):
        # Tragegriffe und Eckbeschlaege
        m.tube([(s * 0.83, 0.42, -0.18), (s * 0.885, 0.36, -0.12), (s * 0.885, 0.36, 0.12), (s * 0.83, 0.42, 0.18)], 0.024, 5, [LEATHER])
        for z in (-1, 1):
            m.box((s * 0.80, 0.09, z * 0.44), (0.16, 0.18, 0.14), BRASS, taper=0.92)
            m.box((s * 0.82, 0.68, z * 0.46), (0.09, 0.13, 0.11), BRASS)
    return m


# --- Gegenstaende -----------------------------------------------------------------------------------------


def rope():
    """Kletterseil auf einer Kabeltrommel. Liegt in der Welt und haengt verkleinert am Rucksack."""
    m = Model("rope", 8)
    light, dark = (0.80, 0.60, 0.32), (0.60, 0.41, 0.21)
    m.lathe([(0.50, -0.06), (0.54, -0.03), (0.54, 0.02), (0.30, 0.04)], 14, [COPPER_DARK, COPPER, NAVY_LIGHT])
    m.lathe([(0.26, 0.0), (0.26, 0.6)], 10, [NAVY], cap=False)
    # Unterseite: zeigt am Rucksack nach aussen
    disc(m, (0, -0.063, 0), (0, -1, 0), 0.40, TEAL, 12)
    disc(m, (0, -0.066, 0), (0, -1, 0), 0.20, BRASS, 10, COPPER)
    for k in range(5):
        centre, r = (0.012 * math.sin(k * 2), 0.095 + k * 0.105, 0.012 * math.cos(k * 3)), 0.50 if k % 2 else 0.475
        rings = []
        for i in range(20):
            w = i * TAU / 20 + k * 0.4
            rings.append([(centre[0] + (r + 0.062 * math.cos(q)) * math.sin(w), centre[1] + 0.06 * math.sin(q), centre[2] + (r + 0.062 * math.cos(q)) * math.cos(w)) for q in (j * TAU / 5 for j in range(5))])
        for i in range(20):
            for q in range(5):
                # schraeg versetzte Farben ergeben die gedrehten Straenge
                a, b, n = rings[i], rings[(i + 1) % 20], (q + 1) % 5
                m.face([a[q], a[n], b[n], b[q]], light if (i + q) % 3 else dark, 0.05)
    m.lathe([(0.30, 0.575), (0.46, 0.585), (0.46, 0.625), (0.30, 0.64)], 14, [COPPER_DARK, COPPER, NAVY_LIGHT], cap=False)
    m.lathe([(0.30, 0.62), (0.22, 0.65), (0.10, 0.67)], 10, [BRASS, COPPER], cap=False)
    disc(m, (0, 0.665, 0), (0, 1, 0), 0.10, CYAN, 8)
    for i in range(4):
        w = i * TAU / 4 + 0.4
        m.blob((0.38 * math.sin(w), 0.64, 0.38 * math.cos(w)), (0.03, 0.02, 0.03), BRASS, 0, None, 0)
    # loses Ende mit Karabiner
    m.tube(arc([(0.40, 0.55, 0.32), (0.50, 0.38, 0.36), (0.46, 0.14, 0.38), (0.36, -0.02, 0.44)], 2), 0.05, 5, [light, dark])
    m.torus((0.33, 0.02, 0.50), 0.07, 0.018, STEEL, 8, (1, 0, 0.6), 4)
    return m


def jug():
    """Luftflasche: gelber Druckbehaelter mit Kupferbaendern, Messingventil, Druckanzeige und Atemschlauch."""
    m = Model("jug", 5)
    yellow, pale = (0.98, 0.84, 0.24), (0.98, 0.93, 0.55)
    m.lathe([(0.32, 0.03), (0.36, 0.06), (0.36, 0.13), (0.33, 0.15)], 14, [DARK, NAVY, DARK])
    m.lathe([(0.325, 0.14), (0.335, 0.30), (0.335, 0.53), (0.315, 0.60), (0.25, 0.655), (0.13, 0.68)], 14, [yellow, yellow, yellow, pale, yellow], vary=0.03)
    for y, color in ((0.24, COPPER), (0.53, COPPER)):
        m.torus((0, y, 0), 0.335, 0.022, color, 16, cut=4)
    # weisses Feld mit Kreuz aus Luftblasen: Versorgung, keine Gefahr
    for i in range(14):
        a, b = i * TAU / 14, (i + 1) * TAU / 14
        m.face([(0.342 * math.sin(q), y, 0.342 * math.cos(q)) for q, y in ((a, 0.33), (b, 0.33), (b, 0.41), (a, 0.41))], CREAM if i % 2 else TEAL, 0.03)
    # Hals, Ventilkopf und Handrad
    m.lathe([(0.13, 0.66), (0.13, 0.70), (0.08, 0.72), (0.08, 0.80)], 10, [BRASS, COPPER, BRASS])
    m.torus((0, 0.845, 0), 0.13, 0.024, RED, 12, cut=4)
    for i in range(3):
        w = i * TAU / 6
        m.tube([(0.13 * math.sin(w), 0.845, 0.13 * math.cos(w)), (-0.13 * math.sin(w), 0.845, -0.13 * math.cos(w))], 0.014, 4, [COPPER_DARK], cap=False)
    m.lathe([(0.035, 0.80), (0.045, 0.86), (0.02, 0.88)], 7, [BRASS])
    # Druckanzeige nach hinten (dort steht meist der Spieler) und Sichtfenster nach vorne
    m.tube([(0, 0.76, 0), (0, 0.735, -0.24), (0, 0.60, -0.34)], 0.028, 5, [COPPER])
    for z, y in ((-0.365, 0.46), (0.35, 0.46)):
        f = 1 if z > 0 else -1
        m.torus((0, y, z), 0.10, 0.022, BRASS, 12, (0, 0.25, f), 4)
        disc(m, (0, y + 0.004, z + f * 0.012), (0, 0.25, f), 0.095, CREAM, 12)
        m.tube([(0, y, z + f * 0.022), (0.05, y + 0.052, z + f * 0.018)], 0.008, 3, [RED])
        m.blob((0, y, z + f * 0.02), (0.016, 0.016, 0.012), DARK, 0, None, 0)
    # Schlauch mit Mundstueck an der Seite
    hose = arc([(0.07, 0.76, 0), (0.20, 0.755, 0.04), (0.335, 0.655, 0.07), (0.385, 0.50, 0.05), (0.375, 0.28, 0.02)], 3)
    m.tube(hose, [0.026 if k % 2 else 0.033 for k in range(len(hose))], 6, [DARK, NAVY])
    m.tube([(0.37, 0.30, 0.02), (0.375, 0.20, 0.0)], [0.045, 0.055], 7, [COPPER])
    disc(m, (0.376, 0.198, 0), (0, -1, 0), 0.05, CYAN, 7)
    # Tauchgurt gegenueber: flaches Lederband mit Messingschnalle
    for z0, z1, y0, y1 in ((-0.07, 0.07, 0.17, 0.60),):
        m.face([(-0.352, y0, z0), (-0.352, y0, z1), (-0.352, y1, z1), (-0.352, y1, z0)], LEATHER)
    m.box((-0.36, 0.42, 0), (0.03, 0.10, 0.19), BRASS)
    m.box((-0.40, 0.42, 0), (0.05, 0.05, 0.05), COPPER, taper=0.8)
    return m


def flame(name="flame", orange=(1.0, 0.45, 0.11), red=(0.90, 0.28, 0.08), core=(1.0, 0.80, 0.43)):
    """Flammenzunge fuer Feueratem und Funken: orange Huelle, heller Kern."""
    m = Model(name, 2)

    def tongue(x, z, r, h, lean, colors, sides, turn):
        path = [(0.35, 0.0), (0.95, 0.18), (1.0, 0.34), (0.62, 0.62), (0.22, 0.86), (0.0, 1.0)]
        rings = [[(x + lean[0] * (t * t) + r * q * math.sin(turn + t * 1.1 + i * TAU / sides), h * t, z + lean[1] * (t * t) + r * q * math.cos(turn + t * 1.1 + i * TAU / sides)) for i in range(sides)] for q, t in path]
        m.rings(rings, colors, 0.04, False)

    tongue(0.0, 0.0, 0.23, 0.94, (0.05, 0.0), [red, orange, core, core, core], 7, 0)
    for i, (x, z, r, h) in enumerate(((-0.20, 0.12, 0.16, 0.62), (0.17, 0.15, 0.15, 0.70), (0.02, -0.21, 0.16, 0.58))):
        tongue(x, z, r, h, (x * 0.35, z * 0.35), [red, orange, orange, orange, core], 5, i)
    return m


def wreck_fire():
    """Feuer am Raumschiff. Der Name kitGlow... gibt ihm das Aufhelllicht aus Fernlicht.SnowGlove.cs."""
    return flame("kitGlowFire", (1.0, 0.36, 0.05), (0.98, 0.22, 0.03), (1.0, 0.66, 0.16))


def smoke_puff():
    """Rauchballen aus mehreren Kugeln, unten dunkel, oben heller. Halbmesser etwa 1."""
    m = Model("smokePuff", 9)
    low, high = (0.17, 0.16, 0.19), (0.40, 0.39, 0.43)
    for x, y, z, r in ((0.0, 0.0, 0.0, 0.66), (0.48, 0.10, 0.22, 0.46), (-0.42, 0.16, 0.30, 0.44), (-0.20, -0.12, -0.50, 0.46), (0.30, 0.42, -0.28, 0.40), (-0.12, 0.52, 0.10, 0.42)):
        m.blob((x, y, z), (r, r, r), mix(low, high, (y + 0.2) / 0.8), 0.06, mix(low, high, (y + 0.7) / 0.9), 1, vary=0.03)
    return m


def gun2():
    """Strahler des Inuit: Emaillekoerper, Glasrohr mit Leuchtspule, Kupferrippen. Muendung auf y = .031."""
    m = Model("gun2", 12)
    loft(m, [(-0.16, 0, 0.032, 0.035, 0.040), (-0.13, 0, 0.032, 0.060, 0.066), (0.02, 0, 0.034, 0.066, 0.074), (0.17, 0, 0.032, 0.058, 0.064), (0.20, 0, 0.032, 0.045, 0.05)], 10,
         lambda k, i, w: [COPPER, TEAL, TEAL, COPPER][k] if math.sin(w) > -0.5 else NAVY)  # fmt: skip
    m.torus((0, 0.032, -0.13), 0.062, 0.014, BRASS, 10, (0, 0, 1), 4)
    porthole(m, (0.066, 0.045, 0.02), (1, 0.1, 0), 0.030, CYAN, BRASS, 8)
    porthole(m, (-0.066, 0.045, 0.02), (-1, 0.1, 0), 0.030, CYAN, BRASS, 8)
    # Leuchtrohr mit Rippen
    m.tube([(0, 0.032, 0.19), (0, 0.032, 0.40)], 0.034, 8, [CYAN], 0)
    for k, z in enumerate((0.225, 0.275, 0.325, 0.375)):
        m.torus((0, 0.032, z), 0.056 - k * 0.003, 0.012, COPPER, 10, (0, 0, 1), 4)
    for i in range(3):
        w = i * TAU / 3 + 0.5
        m.tube([(0.052 * math.sin(w), 0.032 + 0.052 * math.cos(w), z) for z in (0.19, 0.41)], 0.008, 3, [BRASS], cap=False)
    # Schutzscheibe und Muendungsring
    m.torus((0, 0.02, 0.205), 0.118, 0.018, BRASS, 14, (0, 0, 1), 4)
    for i in range(3):
        w = i * TAU / 3
        m.tube([(0.05 * math.sin(w), 0.03 + 0.05 * math.cos(w), 0.2), (0.115 * math.sin(w), 0.02 + 0.115 * math.cos(w), 0.205)], 0.010, 4, [COPPER_DARK], cap=False)
    m.tube([(0, 0.032, 0.40), (0, 0.032, 0.43), (0, 0.032, 0.50), (0, 0.032, 0.53)], [0.045, 0.062, 0.050, 0.066], 10, [NAVY, COPPER, BRASS], cap=False)
    disc(m, (0, 0.032, 0.515), (0, 0, 1), 0.052, HOT, 10)
    # Griff, Abzug, Kimme
    m.tube([(0, -0.02, -0.02), (0, -0.12, -0.035), (0, -0.215, -0.065)], [0.038, 0.034, 0.040], 6, [LEATHER, shine(LEATHER, 0.85)])
    m.tube([(0, -0.215, -0.065), (0, -0.23, -0.07)], 0.043, 6, [BRASS])
    m.tube([(0, -0.03, 0.09), (0, -0.09, 0.08), (0, -0.10, 0.02), (0, -0.08, -0.01)], 0.009, 4, [BRASS], cap=False)
    m.tube([(0, -0.03, 0.04), (0, -0.07, 0.055)], 0.010, 4, [COPPER])
    m.box((0, 0.118, -0.02), (0.024, 0.03, 0.14), COPPER, taper=0.8)
    m.blob((0, 0.142, 0.03), (0.014, 0.014, 0.014), CYAN, 0, None, 0, vary=0)
    return m


def grapnel():
    """Greifhaken: Seiloese oben, Emailleschaft mit Kupferringen, vier Stahlklauen mit Leuchtspitzen."""
    m = Model("grapnel", 13)
    m.torus((0, 0.035, 0), 0.056, 0.020, BRASS, 12, (0, 0, 1), 5)
    m.lathe([(0.034, -0.05), (0.042, -0.035), (0.030, -0.015)], 8, [COPPER, BRASS])
    m.lathe([(0.030, -0.31), (0.034, -0.27), (0.034, -0.05)], 8, [NAVY_LIGHT, TEAL])
    for k in range(4):
        m.torus((0, -0.09 - k * 0.05, 0), 0.038, 0.011, BRASS if k % 2 else COPPER, 9, cut=4)
    m.lathe([(0.030, -0.44), (0.055, -0.41), (0.060, -0.35), (0.036, -0.30)], 8, [BRASS, COPPER, BRASS])
    for i in range(4):
        w = i * TAU / 4 + TAU / 8
        s, c = math.sin(w), math.cos(w)
        path = arc([(0.035 * s, -0.36, 0.035 * c), (0.12 * s, -0.415, 0.12 * c), (0.195 * s, -0.36, 0.195 * c), (0.215 * s, -0.25, 0.215 * c)], 3)
        m.tube(path, [0.028, 0.028, 0.027, 0.026, 0.026, 0.025, 0.024, 0.022, 0.02, 0.018], 5, [STEEL, STEEL, STEEL_DARK, STEEL])
        m.tube([path[-1], (0.205 * s, -0.205, 0.205 * c), (0.165 * s, -0.175, 0.165 * c)], [0.019, 0.017, 0.002], 5, [CYAN], 0.02)
        m.blob((0.062 * s, -0.375, 0.062 * c), (0.018, 0.018, 0.018), CYAN, 0, None, 0, vary=0)
    return m


def fishing_rod():
    """Angelrute: Korkgriff, Messingrolle mit Kurbel, Emailleruten mit Kupferhuelsen, Schnur und Schwimmer."""
    m = Model("fishingRod", 10)
    cork = (0.72, 0.52, 0.34)
    m.lathe([(0.022, -0.85), (0.036, -0.835), (0.036, -0.80), (0.028, -0.785)], 8, [BRASS, COPPER])
    m.lathe([(0.028, -0.79), (0.034, -0.74), (0.030, -0.66), (0.034, -0.58), (0.026, -0.54)], 8, [cork, shine(cork, 0.9), cork, shine(cork, 0.9)])
    m.lathe([(0.028, -0.545), (0.028, -0.52), (0.020, -0.51), (0.020, -0.34), (0.026, -0.33), (0.026, -0.29), (0.018, -0.27)], 8, [BRASS, COPPER, NAVY, BRASS, COPPER, BRASS])
    m.lathe([(0.018, -0.27), (0.014, 0.12), (0.010, 0.55), (0.005, 1.02)], 6, [TEAL, NAVY_LIGHT, TEAL])
    # Rolle mit offenem Schnurwickel
    m.tube([(0.02, -0.43, 0), (0.07, -0.43, 0)], 0.018, 5, [COPPER_DARK])
    for z in (-0.045, 0.045):
        m.torus((0.105, -0.43, z), 0.062, 0.010, BRASS, 12, (0, 0, 1), 4)
        disc(m, (0.105, -0.43, z), (0, 0, 1), 0.058, COPPER, 10)
    m.tube([(0.105, -0.43, -0.042), (0.105, -0.43, 0.042)], 0.046, 9, [CREAM], cap=False)
    disc(m, (0.105, -0.43, 0.051), (0, 0, 1), 0.024, CYAN, 8)
    m.tube([(0.105, -0.43, -0.05), (0.105, -0.43, -0.058), (0.155, -0.475, -0.058)], 0.008, 4, [STEEL])
    m.blob((0.158, -0.478, -0.056), (0.018, 0.018, 0.018), RED, 0, None, 1)
    # Schnurfuehrungen und Schnur
    guides = [(-0.20, 0.036), (0.10, 0.032), (0.38, 0.027), (0.64, 0.022), (0.86, 0.017), (1.005, 0.012)]
    for y, r in guides:
        m.torus((r + 0.012, y, 0), r * 0.55, 0.0045, BRASS, 7, (0, 1, 0), 3)
        m.torus((0, y, 0), 0.016 if y < 0.4 else 0.010, 0.005, COPPER, 7, cut=3)
    m.tube([(0.10, -0.385, 0)] + [(r + 0.012, y, 0) for y, r in guides], 0.0035, 3, [CREAM], cap=False)
    # Schwimmer, an der Rute eingehakt
    m.tube([(0.024, 1.005, 0), (0.036, 0.6, 0.02), (0.045, 0.30, 0.02)], 0.003, 3, [CREAM], cap=False)
    m.lathe([(0.004, -0.045), (0.022, -0.012), (0.022, 0.0), (0.020, 0.012), (0.004, 0.04)], 7, [CREAM, CREAM, RED, RED], (0.047, 0.27, 0.02))
    return m


def sting():
    """Bienenstachel als Werkzeug: gebogener, leuchtender Stachel in einer Messingfassung mit Ledergriff."""
    m = Model("sting", 15)
    m.lathe([(0.030, 0.22), (0.040, 0.205), (0.040, 0.18), (0.032, 0.17)], 8, [BRASS, COPPER, BRASS])
    m.lathe([(0.032, 0.17), (0.037, 0.12), (0.032, 0.07), (0.037, 0.02), (0.034, 0.0)], 8, [LEATHER, shine(LEATHER, 0.85), LEATHER, shine(LEATHER, 0.85)])
    m.lathe([(0.045, 0.005), (0.066, -0.01), (0.066, -0.035), (0.046, -0.055)], 9, [COPPER, BRASS, COPPER])
    path = [(0, -0.04, 0), (0, -0.12, 0.004), (0, -0.20, 0.014), (0, -0.28, 0.030), (0, -0.34, 0.052)]
    m.tube(path, [0.046, 0.043, 0.032, 0.017, 0.001], 6, [(0.90, 0.62, 0.16), (0.72, 0.80, 0.52), CYAN, CYAN], 0.05)
    for s in (-1, 1):
        for y, z in ((-0.15, 0.007), (-0.21, 0.016)):
            m.tube([(s * 0.03, y, z), (s * 0.052, y + 0.03, z)], [0.010, 0.001], 4, [AMBER])
    return m


# --- Der Inuit --------------------------------------------------------------------------------------------
# Ein Funker und Mechaniker, der hier draussen lebt: Parka mit Pelzkragen und schmaler Webborte, Kamik-Stiefel,
# hochgeschobene Schneebrille mit Sehschlitz (eine Erfindung der Arktis) und ein beheizter Rucksack.

PARKA, PARKA_DARK, PARKA_LIGHT = (0.13, 0.27, 0.47), (0.09, 0.19, 0.36), (0.19, 0.37, 0.57)
FUR, FUR_DARK = (0.84, 0.79, 0.70), (0.66, 0.58, 0.49)
SKIN, SKIN_WARM, HAIR = (0.68, 0.45, 0.33), (0.76, 0.42, 0.33), (0.12, 0.10, 0.13)
OCHRE = (0.80, 0.50, 0.20)


def fur_ring(m, centre, normal, radius, thick, squash=1.0, count=18, sides=5):
    """Pelzkranz aus unregelmaessigen Bueschen."""
    n = unit(normal)
    a = unit(cross(n, (0, 1, 0) if abs(n[1]) < 0.9 else (1, 0, 0)))
    b = cross(n, a)
    rings = []
    for i in range(count):
        w = i * TAU / count
        t = thick * (1.12 if i % 2 else 0.88)
        out = tuple(math.cos(w) * a[c] + math.sin(w) * b[c] * squash for c in range(3))
        rings.append([tuple(centre[c] + out[c] * (radius + t * math.cos(q)) + n[c] * t * math.sin(q) for c in range(3)) for q in (j * TAU / sides for j in range(sides))])
    for i in range(count):
        m.rings([rings[i], rings[(i + 1) % count]], [FUR if i % 2 else mix(FUR, FUR_DARK, 0.45)], 0.05, False)


def braid(m, stations, sides, y0, y1, first, second):
    """Webborte: abwechselnd gefaerbte Dreiecke zwischen zwei Hoehen auf einer Huelle entlang y."""

    def at(w, y):
        rx, rz, cz = (pick([(s[0], s[c]) for s in stations], y) for c in (3, 4, 2))
        return ((rx + 0.006) * math.cos(w), y, cz + (rz + 0.006) * math.sin(w))

    for i in range(sides):
        a, b = i * TAU / sides, (i + 1) * TAU / sides
        half = (a + b) / 2
        m.face([at(a, y0), at(b, y0), at(half, y1)], first, 0.04)
        m.face([at(b, y0), at(half, y1), at(b + (b - a) / 2, y1)], second, 0.04)


def inuit_body():
    m = Model("body2", 41)
    # (Hoehe, Mitte x, Mitte z, Halbmass x, Halbmass z)
    coat = [(-0.26, 0, 0.0, 0.285, 0.225), (-0.18, 0, 0.0, 0.280, 0.222), (-0.08, 0, 0.0, 0.272, 0.215), (0.06, 0, 0.0, 0.262, 0.205), (0.20, 0, 0.0, 0.268, 0.205),
            (0.34, 0, 0.0, 0.275, 0.200), (0.46, 0, -0.005, 0.262, 0.185), (0.55, 0, -0.01, 0.205, 0.160), (0.62, 0, -0.01, 0.135, 0.125)]  # fmt: skip
    loft(m, coat, 16, lambda k, i, w: mix(PARKA_DARK, PARKA, min(1, k / 3)) if k < 6 else PARKA_LIGHT, "y", 2.3)
    braid(m, coat, 18, -0.17, -0.10, CREAM, RED)
    for y, color in ((-0.18, OCHRE), (-0.092, OCHRE)):
        rx, rz = (pick([(s[0], s[c]) for s in coat], y) for c in (3, 4))
        m.tube([((rx + 0.012) * math.cos(i * TAU / 18), y, (rz + 0.012) * math.sin(i * TAU / 18)) for i in range(19)], 0.011, 4, [color], cap=False)
    # Pelzsaum unten
    for i in range(18):
        a, b = i * TAU / 18, (i + 1) * TAU / 18
        grow = 0.035 if i % 2 else 0.02
        m.tube([((0.287 + grow) * math.cos(q), -0.245, (0.227 + grow) * math.sin(q)) for q in (a, b)], 0.038, 5, [FUR if i % 2 else mix(FUR, FUR_DARK, 0.4)], cap=False)
    # Knopfleiste mit Kupferknebeln und Brustbullauge
    m.box((0, 0.20, 0.205), (0.075, 0.56, 0.03), PARKA_LIGHT)
    for y in (0.0, 0.13, 0.26):
        m.tube([(-0.045, y, 0.225), (0.045, y, 0.225)], 0.013, 5, [CREAM])
    porthole(m, (0.135, 0.36, 0.188), (0.35, 0.1, 1), 0.045, HOT, BRASS, 10)
    # Taschen
    for s in (-1, 1):
        m.box((s * 0.165, 0.045, 0.172), (0.12, 0.11, 0.04), PARKA_DARK, s * 0.5)
        m.box((s * 0.165, 0.10, 0.176), (0.13, 0.025, 0.045), OCHRE, s * 0.5)
    # Guertel mit Werkzeugschlaufe
    m.tube([(0.277 * math.cos(i * TAU / 16), 0.115, 0.218 * math.sin(i * TAU / 16)) for i in range(17)], 0.022, 4, [LEATHER], cap=False)
    m.box((0, 0.115, 0.232), (0.07, 0.06, 0.02), BRASS)
    # Kragen aus Pelz, darunter sitzt der Kopf
    fur_ring(m, (0, 0.575, 0.0), (0, 1, 0.12), 0.165, 0.062, 1.0, 16)
    return m


def inuit_head(name="head2", sad=False):
    """sad: das leidvolle Gesicht in der Eiszelle, mit hochgezogenen Brauen, offenem Mund und Traenen."""
    m = Model(name, 42)
    # Kapuze: hinten rund, vorne offen
    hood = [(-0.33, 0, 0.02, 0.09, 0.12), (-0.28, 0, 0.02, 0.19, 0.22), (-0.18, 0, 0.02, 0.25, 0.285), (-0.05, 0, 0.02, 0.272, 0.31), (0.07, 0, 0.015, 0.262, 0.295)]
    loft(m, hood, 16, lambda k, i, w: PARKA_LIGHT if abs(math.cos(w)) < 0.16 and math.sin(w) > 0 else (PARKA if k % 2 else mix(PARKA, PARKA_DARK, 0.35)))
    m.tube([(0, 0.02 + 0.316 * math.sin(q), -0.05 - 0.285 * math.cos(q)) for q in (i * math.pi / 2 / 6 for i in range(7))], 0.012, 4, [OCHRE], cap=False)
    # Gesicht: flache, weiche Kugel
    face = [(-0.02, 0, -0.01, 0.225, 0.245), (0.06, 0, -0.01, 0.222, 0.240), (0.115, 0, -0.012, 0.200, 0.215), (0.150, 0, -0.015, 0.155, 0.165), (0.168, 0, -0.018, 0.085, 0.09)]

    def skin(k, i, w):
        low = math.sin(w) < -0.55
        return mix(SKIN, SKIN_WARM, 0.35) if low else SKIN

    loft(m, face, 18, skin, vary=0.015)

    def on(x, y, lift=0.0):
        # Punkt auf der Gesichtsflaeche
        r = min(1, math.hypot(x / 0.225, (y + 0.012) / 0.243))
        return (x, y, pick([(0, 0.170), (0.38, 0.168), (0.69, 0.150), (0.89, 0.115), (0.98, 0.06), (1, 0.0)], r) + lift)

    def patch(points, color, lift):
        m.face([on(x, y, lift) for x, y in points], color, 0.0)

    def oval(cx, cy, rx, ry, color, lift, sides=12, turn=0.0):
        points = []
        for i in range(sides):
            w = i * TAU / sides
            u, v = rx * math.cos(w), ry * math.sin(w)
            points.append((cx + u * math.cos(turn) - v * math.sin(turn), cy + u * math.sin(turn) + v * math.cos(turn)))
        centre = on(cx, cy, lift)
        for i in range(sides):
            m.face([centre, on(*points[i], lift), on(*points[(i + 1) % sides], lift)], color, 0.0)

    for s in (-1, 1):
        oval(s * 0.118, -0.062, 0.042, 0.028, (0.80, 0.42, 0.34), 0.004, 10)
        # Augen: dunkel, freundlich, mit Lidstrich, Glanzpunkt und Lachfalte
        oval(s * 0.080, 0.022, 0.033, 0.037, (0.93, 0.92, 0.88), 0.005)
        oval(s * 0.077, 0.018, 0.024, 0.031, (0.20, 0.11, 0.09), 0.009)
        oval(s * 0.077 + 0.009, 0.030, 0.008, 0.009, (1.0, 1.0, 1.0), 0.013, 7)
        lid = ((0.044, 0.056), (0.066, 0.056), (0.092, 0.040), (0.118, 0.014)) if sad else ((0.044, 0.040), (0.062, 0.060), (0.088, 0.063), (0.116, 0.044))
        m.tube([on(s * x, y, 0.010) for x, y in lid], 0.0095 if sad else 0.0055, 4, [HAIR])
        if sad:
            # Schwere Lider, Falten unter den Augen, Traenen auf den Wangen
            m.face([on(s * 0.046, 0.062, 0.016), on(s * 0.072, 0.066, 0.016), on(s * 0.118, 0.040, 0.012), on(s * 0.116, 0.014, 0.014), on(s * 0.090, 0.036, 0.018), on(s * 0.064, 0.048, 0.018)], mix(SKIN, SKIN_WARM, 0.4), 0.0)
            m.tube([on(s * x, y, 0.006) for x, y in ((0.050, -0.022), (0.078, -0.034), (0.108, -0.024))], 0.0035, 4, [mix(SKIN, HAIR, 0.35)])
            for x, y, r in ((0.084, -0.045, 0.010), (0.092, -0.085, 0.013), (0.086, -0.128, 0.009)):
                m.blob((s * x, y, on(x, y)[2] + 0.008), (r, r * 1.5, r * 0.7), (0.62, 0.90, 1.0), 0, None, 1, vary=0.0)
        m.tube([on(s * x, y, 0.004) for x, y in ((0.126, 0.030), (0.142, 0.036))], 0.0025, 3, [mix(SKIN, HAIR, 0.35)])
        # Brauen, etwas ergraut
        brow = ((0.030, 0.128), (0.070, 0.106), (0.122, 0.066)) if sad else ((0.042, 0.092), (0.075, 0.106), (0.118, 0.092))
        m.tube([on(s * x, y, 0.010) for x, y in brow], [0.009, 0.012, 0.005], 5, [(0.26, 0.23, 0.25)])
        # Schlaefenhaar unter der Kapuze
        m.tube([on(s * 0.150, 0.135, 0.0), on(s * 0.185, 0.060, 0.0), on(s * 0.190, -0.02, -0.01)], [0.030, 0.026, 0.008], 5, [HAIR])
    # Nase, Laecheln, Kinnbart in Grau
    m.blob((0, -0.022, 0.178), (0.026, 0.022, 0.024), mix(SKIN, SKIN_WARM, 0.5), 0, None, 1, vary=0.01)
    m.tube([on(0, 0.03, 0.0), on(0, -0.015, 0.006)], [0.010, 0.017], 5, [SKIN], 0.01)
    if sad:  # Mund weit offen, Mundwinkel nach unten
        oval(0, -0.094, 0.040, 0.026, (0.30, 0.09, 0.09), 0.008, 12)
        oval(0, -0.108, 0.024, 0.010, (0.80, 0.36, 0.34), 0.011, 9)
        m.tube([on(x, y, 0.009) for x, y in ((-0.066, -0.122), (-0.044, -0.090), (-0.020, -0.068), (0, -0.064), (0.020, -0.068), (0.044, -0.090), (0.066, -0.122))], [0.003, 0.006, 0.007, 0.007, 0.007, 0.006, 0.003], 4, [(0.38, 0.15, 0.13)])
        for x in (-0.018, 0, 0.018):  # Sorgenfalten auf der Stirn
            m.tube([on(x - 0.010, 0.120, 0.004), on(x, 0.136, 0.005), on(x + 0.010, 0.120, 0.004)], 0.0028, 3, [mix(SKIN, HAIR, 0.35)])
    else:
        m.tube([on(x, y, 0.006) for x, y in ((-0.060, -0.082), (-0.034, -0.097), (0, -0.102), (0.034, -0.097), (0.060, -0.082))], [0.003, 0.006, 0.007, 0.006, 0.003], 4, [(0.38, 0.15, 0.13)])
    beard, beard_light = (0.30, 0.27, 0.28), (0.44, 0.41, 0.41)
    edge = [(-0.050, -0.128), (-0.026, -0.136), (0.0, -0.132), (0.026, -0.136), (0.050, -0.128)]
    tip = [(-0.040, -0.175), (-0.022, -0.196), (0.0, -0.205), (0.022, -0.196), (0.040, -0.175)]
    for k in range(4):
        a, b, c, d = on(*edge[k], 0.003), on(*edge[k + 1], 0.003), tip[k + 1], tip[k]
        belly = [(q[0], q[1] + 0.022, on(*q)[2] + 0.024) for q in (c, d)]
        m.face([a, b, belly[0], belly[1]], beard if k in (0, 3) else beard_light, 0.05)
        m.face([belly[1], belly[0], (*c, on(*c)[2]), (*d, on(*d)[2])], beard, 0.05)
    # Haaransatz
    for i in range(5):
        x = -0.10 + i * 0.05
        m.tube([on(x, 0.200, 0.0), on(x + 0.012, 0.150 - 0.012 * (i % 2), 0.012), on(x + 0.030, 0.122, 0.004)], [0.034, 0.026, 0.004], 5, [HAIR], 0.04)
    # Pelzrand
    fur_ring(m, (0, 0.012, 0.098), (0, 0.06, 1), 0.226, 0.054, 1.09, 22, 6)
    # Schneebrille mit Sehschlitz, auf die Kapuze geschoben
    lens = [(0.150 * math.sin(w), 0.268 + 0.010 * math.cos(w * 2), 0.175 * math.cos(w) + 0.005) for w in (-1.15 + i * 2.3 / 8 for i in range(9))]
    for a, b in zip(lens, lens[1:]):
        m.face([(a[0], a[1] - 0.032, a[2] + 0.012), (b[0], b[1] - 0.032, b[2] + 0.012), (b[0], b[1] + 0.032, b[2]), (a[0], a[1] + 0.032, a[2])], (0.90, 0.84, 0.70), 0.03)
        m.face([(a[0], a[1] + 0.032, a[2]), (b[0], b[1] + 0.032, b[2]), (b[0] * 0.8, b[1] + 0.030, b[2] - 0.04), (a[0] * 0.8, a[1] + 0.030, a[2] - 0.04)], (0.74, 0.66, 0.53), 0.03)
    for s in (-1, 1):
        i = 2 if s < 0 else 5
        m.tube([(p[0], p[1], p[2] + 0.010) for p in lens[i : i + 2]], 0.0085, 4, [DARK])
        m.torus((lens[i][0] * 0.5 + lens[i + 1][0] * 0.5, 0.268, (lens[i][2] + lens[i + 1][2]) / 2 + 0.008), 0.040, 0.007, BRASS, 10, (s * 0.35, 0.1, 1), 4)
    for s in (-1, 1):
        m.tube([(s * 0.150, 0.268, 0.075), (s * 0.205, 0.215, -0.02), (s * 0.215, 0.18, -0.12)], 0.012, 4, [LEATHER])
    return m


def inuit_upper():
    m = Model("upper2", 43)
    sleeve = [(-0.34, 0, 0, 0.082, 0.084), (-0.27, 0, 0, 0.098, 0.100), (-0.16, 0, 0, 0.108, 0.110), (-0.05, 0, 0, 0.106, 0.110), (0.04, 0, 0, 0.088, 0.092), (0.09, 0, 0, 0.045, 0.05)]
    loft(m, sleeve, 10, lambda k, i, w: PARKA_LIGHT if k >= 3 else (PARKA if k % 2 else mix(PARKA, PARKA_DARK, 0.4)), "y")
    m.torus((0, -0.075, 0), 0.108, 0.010, OCHRE, 12, cut=4)
    braid(m, sleeve, 10, -0.135, -0.09, CREAM, RED)
    m.torus((0, -0.145, 0), 0.108, 0.010, OCHRE, 12, cut=4)
    return m


def inuit_fore():
    m = Model("fore2", 44)
    loft(m, [(-0.21, 0, 0, 0.080, 0.080), (-0.14, 0, 0, 0.090, 0.092), (-0.05, 0, 0, 0.090, 0.092), (0.03, 0, 0, 0.082, 0.084), (0.075, 0, 0, 0.05, 0.05)], 10,
         lambda k, i, w: PARKA if k % 2 else mix(PARKA, PARKA_DARK, 0.4), "y")  # fmt: skip
    fur_ring(m, (0, -0.195, 0), (0, 1, 0), 0.080, 0.028, 1.0, 12, 5)
    # Faeustling aus Leder mit abgesetztem Daumen und warmer Kupferspange
    loft(m, [(-0.365, 0, 0.012, 0.030, 0.036), (-0.340, 0, 0.012, 0.056, 0.070), (-0.285, 0, 0.010, 0.066, 0.080), (-0.225, 0, 0.004, 0.058, 0.066)], 9, (0.58, 0.36, 0.22), "y")
    m.tube([(0, -0.245, 0.050), (0, -0.275, 0.092), (0, -0.315, 0.104)], [0.026, 0.027, 0.018], 6, [(0.52, 0.31, 0.19)])
    m.torus((0, -0.232, 0.004), 0.064, 0.009, COPPER, 10, cut=4)
    return m


def inuit_thigh():
    m = Model("thigh2", 45)
    loft(m, [(-0.46, 0, 0, 0.075, 0.082), (-0.38, 0, 0, 0.094, 0.104), (-0.22, 0, 0, 0.110, 0.120), (-0.06, 0, 0, 0.118, 0.128), (0.05, 0, 0, 0.108, 0.12), (0.11, 0, 0, 0.07, 0.08)], 10,
         lambda k, i, w: (0.24, 0.27, 0.36) if k % 2 else (0.20, 0.23, 0.31), "y")  # fmt: skip
    # Knieflicken und Seitennaht
    m.box((0, -0.385, 0.100), (0.10, 0.12, 0.02), LEATHER)
    for s in (-1, 1):
        m.tube([(s * 0.120, -0.04, 0), (s * 0.113, -0.22, 0), (s * 0.097, -0.38, 0)], 0.007, 3, [OCHRE], cap=False)
    return m


def inuit_shin():
    m = Model("shin2", 46)
    boot = [(-0.38, 0, 0, 0.092, 0.100), (-0.30, 0, 0, 0.096, 0.100), (-0.18, 0, 0, 0.108, 0.110), (-0.08, 0, 0, 0.112, 0.114), (0.0, 0, 0, 0.086, 0.092), (0.08, 0, 0, 0.055, 0.06)]
    loft(m, boot, 10, lambda k, i, w: [(0.72, 0.62, 0.48), (0.76, 0.66, 0.52), (0.72, 0.62, 0.48), (0.24, 0.27, 0.36), (0.22, 0.25, 0.33)][k], "y")
    braid(m, boot, 10, -0.21, -0.15, (0.30, 0.18, 0.14), RED)
    for y in (-0.22, -0.142):
        m.torus((0, y, 0), 0.110, 0.009, OCHRE, 12, cut=4)
    fur_ring(m, (0, -0.075, 0), (0, 1, 0), 0.106, 0.026, 1.0, 12, 5)
    # Fuss mit Sohle, Wadenriemen mit Kupferschnalle
    loft(m, [(-0.105, 0, -0.385, 0.075, 0.045), (-0.04, 0, -0.370, 0.098, 0.062), (0.08, 0, -0.370, 0.106, 0.062), (0.17, 0, -0.385, 0.100, 0.048), (0.235, 0, -0.400, 0.060, 0.030)], 10, (0.68, 0.57, 0.43), power=2.4)
    sole = [(-0.118, 0.07), (-0.05, 0.105), (0.08, 0.116), (0.18, 0.108), (0.246, 0.06)]
    for (z0, w0), (z1, w1) in zip(sole, sole[1:]):
        for y in (-0.45, -0.418):
            m.face([(-w0, y, z0), (w0, y, z0), (w1, y, z1), (-w1, y, z1)], LEATHER, 0.03)
        for s in (-1, 1):
            m.face([(s * w0, -0.45, z0), (s * w0, -0.418, z0), (s * w1, -0.418, z1), (s * w1, -0.45, z1)], shine(LEATHER, 0.8), 0.03)
    for z, w in ((-0.118, 0.07), (0.246, 0.06)):
        m.face([(-w, -0.45, z), (w, -0.45, z), (w, -0.418, z), (-w, -0.418, z)], shine(LEATHER, 0.8))
    m.torus((0, -0.315, 0.004), 0.100, 0.010, LEATHER, 10, cut=4)
    m.box((0, -0.315, 0.112), (0.034, 0.034, 0.014), COPPER)
    return m


def inuit_pack():
    """Rucksack des Inuit: Heizkessel mit Bullauge, gerollte Decke, Funkantenne, Schultergurte."""
    m = Model("harness2", 47)
    z = -0.225
    m.box((0, 0.265, z - 0.10), (0.34, 0.40, 0.17), TEAL, taper=0.92)
    m.box((0, 0.265, z - 0.03), (0.38, 0.44, 0.05), COPPER_DARK)
    m.box((0, 0.055, z - 0.10), (0.37, 0.05, 0.19), COPPER)
    m.box((0, 0.475, z - 0.10), (0.34, 0.04, 0.18), COPPER)
    porthole(m, (0, 0.30, z - 0.187), (0, 0.05, -1), 0.090, HOT, BRASS, 12, 6)
    for i in range(4):
        m.box((0, 0.115 + i * 0.026, z - 0.190), (0.20, 0.012, 0.02), BRASS)
    for s in (-1, 1):
        # Luftflaeschchen an den Seiten
        m.lathe([(0.02, 0.10), (0.045, 0.12), (0.045, 0.34), (0.02, 0.37)], 8, [BRASS, CREAM, COPPER], (s * 0.215, 0, z - 0.10))
        m.torus((s * 0.215, 0.23, z - 0.10), 0.047, 0.008, COPPER_DARK, 8, cut=3)
        # Schultergurt: ueber die Schulter, vorne am Guertel befestigt
        strap = arc([(s * 0.150, 0.46, z - 0.01), (s * 0.165, 0.565, -0.10), (s * 0.165, 0.555, 0.08), (s * 0.150, 0.42, 0.205), (s * 0.155, 0.22, 0.228), (s * 0.185, 0.115, 0.195)], 2)
        for p, q in zip(strap, strap[1:]):
            m.face([(p[0] - 0.026, p[1], p[2]), (p[0] + 0.026, p[1], p[2]), (q[0] + 0.026, q[1], q[2]), (q[0] - 0.026, q[1], q[2])], LEATHER, 0.05)
            n = 0.012
            m.face([(p[0] - 0.026, p[1] + n, p[2] + n), (p[0] + 0.026, p[1] + n, p[2] + n), (q[0] + 0.026, q[1] + n, q[2] + n), (q[0] - 0.026, q[1] + n, q[2] + n)], shine(LEATHER, 1.2), 0.05)
        m.box((s * 0.152, 0.30, 0.232), (0.066, 0.036, 0.018), BRASS)
    # Decke obenauf, mit Webstreifen
    for k in range(6):
        a, b = -0.21 + k * 0.07, -0.14 + k * 0.07
        m.tube([(a, 0.545, z - 0.11), (b, 0.545, z - 0.11)], 0.062, 9, [[RED, CREAM, OCHRE][k % 3]], cap=k in (0, 5))
    for x in (-0.11, 0.11):
        m.torus((x, 0.545, z - 0.11), 0.066, 0.009, LEATHER, 9, (1, 0, 0), 3)
    # kurze Antenne
    m.tube([(0.150, 0.49, z - 0.16), (0.158, 0.70, z - 0.18)], [0.010, 0.005], 4, [COPPER])
    m.blob((0.158, 0.715, z - 0.18), (0.018, 0.018, 0.018), CYAN, 0, None, 1, vary=0)
    return m


# --- Speicherterminal am Wrack ------------------------------------------------------------------------------
# Die Vorderseite zeigt nach -z: Fuer den Betrachter ist rechts dann +x, Schrift und "E" sind nicht spiegelverkehrt.
# Ursprung ist die Mitte des Bildschirms. Die Projektion, Funken und das Schweben zeichnet das Spiel
# (Fernlicht.TerminalRendering.cs), dort stehen dieselben Masse.

NEON = (0.24, 1.0, 0.10)
TERM_W, TERM_H, TERM_CUT = 1.25, 0.80, 0.30  # halbe Breite, halbe Hoehe, abgeschraegte Ecken
TERM_BAR = 0.17  # Breite des Rahmens
TERM_BREAK = (0.98, 0.62, 0.0)  # hier fehlt die Ecke oben rechts


def terminal_soot(color, p, reach=0.62):
    d = math.dist(p, TERM_BREAK)
    return mix(SOOT, color, min(1, max(0.10, (d - 0.16) / reach)))


def terminal_frame():
    """Bedienterminal aus dem Cockpit: Emaillerahmen mit Kupferecken, zersprungene Bildroehre, Ecke abgerissen."""
    m = Model("termFrame", 71)
    w, h, cut, bar = TERM_W, TERM_H, TERM_CUT, TERM_BAR
    # Umriss von der Bruchstelle oben links herum bis zur Bruchstelle rechts
    outer = [(0.60, h), (0.0, h), (-w + cut, h), (-w, h - cut), (-w, 0.0), (-w, -h + cut), (-w + cut, -h), (0.0, -h),
             (w - cut, -h), (w, -h + cut), (w, 0.06)]  # fmt: skip
    iw, ih, ic = w - bar, h - bar, cut * 0.78
    inner = [(0.52, ih), (0.0, ih), (-iw + ic, ih), (-iw, ih - ic), (-iw, 0.0), (-iw, -ih + ic), (-iw + ic, -ih), (0.0, -ih),
             (iw - ic, -ih), (iw, -ih + ic), (iw, 0.13)]  # fmt: skip
    front, back, lip = -0.13, 0.10, 0.045
    corner = (2, 5, 8)  # Abschnitte ueber den schraegen Ecken
    for k in range(len(outer) - 1):
        o0, o1, i0, i1 = outer[k], outer[k + 1], inner[k], inner[k + 1]
        color = COPPER if k in corner else (0.80, 0.78, 0.70)

        def at(p, q, t, z):
            return (p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t, z)

        # Querschnitt aus sechs Punkten: abgeschraegte Kanten vorne
        cuts = []
        for o, i in ((o0, i0), (o1, i1)):
            cuts.append([at(o, i, 0, back), at(o, i, 0, front + lip), at(o, i, 0.24, front), at(o, i, 0.76, front),
                         at(o, i, 1, front + lip), at(o, i, 1, back)])  # fmt: skip
        steps = 4  # kurze Stuecke, damit der Russ weich verlaeuft
        for s in range(steps):
            a = [mix(p, q, s / steps) for p, q in zip(*cuts)]
            b = [mix(p, q, (s + 1) / steps) for p, q in zip(*cuts)]
            for j in range(6):
                n = (j + 1) % 6
                part = color if j in (1, 2, 3) else (TEAL if k not in corner else COPPER_DARK)
                m.face([a[j], a[n], b[n], b[j]], [terminal_soot(part, p) for p in (a[j], a[n], b[n], b[j])], 0.04)
    # Bruchkanten: gezacktes Blech, das aus dem Rahmen ragt
    for o, i, along in ((outer[0], inner[0], (1, 0)), (outer[-1], inner[-1], (0, 1))):
        for n in range(5):
            t0, t1 = n / 5, (n + 1) / 5
            a, b = mix(o, i, t0), mix(o, i, t1)
            tip = 0.05 + 0.13 * m.rng.random()
            bend = m.rng.uniform(-0.09, 0.05)
            for z in (front + 0.01, back - 0.01):
                m.face([(a[0], a[1], z), (b[0], b[1], z), ((a[0] + b[0]) / 2 + along[0] * tip, (a[1] + b[1]) / 2 + along[1] * tip, z + bend)],
                       mix(SOOT, STEEL_DARK, 0.35 + 0.4 * m.rng.random()), 0.1)  # fmt: skip
        m.face([(o[0], o[1], front), (i[0], i[1], front), (i[0], i[1], back), (o[0], o[1], back)], SOOT)
    # Messingringe und Nieten am Rahmen
    for x, y in ((-0.62, h - bar / 2), (0.30, h - bar / 2), (-0.62, -h + bar / 2), (0.62, -h + bar / 2)):
        m.box((x, y, front + 0.052), (0.055, bar + 0.035, 0.14), terminal_soot(BRASS, (x, y, 0)))
    for y in (0.34, -0.34):
        m.box((-w + bar / 2, y, front + 0.052), (bar + 0.035, 0.055, 0.14), BRASS)
    m.box((w - bar / 2, -0.30, front + 0.052), (bar + 0.035, 0.055, 0.14), BRASS)
    studs = [(-w + 0.20, h - 0.20), (-w + 0.20, -h + 0.20), (w - 0.20, -h + 0.20), (-0.30, h - bar / 2), (0.0, h - bar / 2),
             (-0.30, -h + bar / 2), (0.30, -h + bar / 2), (w - bar / 2, -0.12)]  # fmt: skip
    rivets(m, [(x, y, front - 0.004) for x, y in studs], 0.021)
    # Anzeigen im linken Holm: eine lebt noch
    porthole(m, (-w + bar / 2, 0.10, front - 0.004), (0, 0, -1), 0.052, HOT, BRASS, 10)
    porthole(m, (-w + bar / 2, -0.10, front - 0.004), (0, 0, -1), 0.052, (0.13, 0.20, 0.22), BRASS, 10)

    # Bildroehre: dunkles Glas, zur Bruchstelle hin herausgebrochen
    glass = (0.030, 0.085, 0.070)
    rim = [(-iw + ic, ih), (-iw, ih - ic), (-iw, -ih + ic), (-iw + ic, -ih), (iw - ic, -ih), (iw, -ih + ic), (iw, 0.02),
           (0.90, 0.13), (0.78, 0.10), (0.72, 0.27), (0.56, 0.30), (0.50, 0.47), (0.34, 0.52), (0.36, ih)]  # fmt: skip
    for k in range(len(rim)):
        p, q = rim[k], rim[(k + 1) % len(rim)]
        m.face([(-0.1, -0.05, 0.0), (p[0], p[1], -0.02), (q[0], q[1], -0.02)], [shine(glass, 1.5), glass, glass], 0.06)
        if 6 <= k <= 12:  # helle Bruchkante des Glases
            m.tube([(p[0], p[1], -0.026), (q[0], q[1], -0.026)], 0.009, 3, [(0.42, 0.62, 0.56)], cap=False)
    # Risse: von der Bruchstelle strahlenfoermig ins Glas, mit Seitenaesten und zwei Querringen
    crack = (0.40, 0.60, 0.54)
    for k, (angle, length) in enumerate(((3.30, 1.25), (3.62, 0.85), (3.93, 1.45), (4.25, 0.80), (4.52, 0.95))):
        x, y = 0.74 + 0.05 * math.cos(angle), 0.30 + 0.05 * math.sin(angle)
        path = [(x, y, -0.027)]
        for n in range(6):
            angle += m.rng.uniform(-0.28, 0.28)
            x, y = x + math.cos(angle) * length / 6, y + math.sin(angle) * length / 6
            if abs(x) > iw - 0.03 or y < -ih + 0.03:
                break
            path.append((x, y, -0.027))
            if n in (1, 3):
                side = angle + (0.8 if (n + k) % 2 else -0.8)
                m.tube([(x, y, -0.026), (x + 0.13 * math.cos(side), y + 0.13 * math.sin(side), -0.026)], [0.004, 0.001], 3, [crack], cap=False)
        m.tube(path, [0.007 - 0.006 * n / len(path) for n in range(len(path))], 3, [crack], cap=False)

    # Innenleben hinter der Bruchstelle: Platine, Roehren, Federn
    m.box((0.76, 0.34, 0.06), (0.58, 0.52, 0.03), (0.10, 0.23, 0.17), 0, 0.12)
    for x, y, r in ((0.60, 0.44, 0.030), (0.70, 0.42, 0.024), (0.86, 0.22, 0.032)):
        m.tube([(x, y, 0.05), (x, y, -0.04), (x, y, -0.07)], [r, r, r * 0.3], 7, [BRASS, (0.36, 0.42, 0.40)])
    for x, y in ((0.62, 0.32), (0.74, 0.30), (0.92, 0.38), (0.84, 0.46)):
        m.box((x, y, 0.03), (0.07, 0.035, 0.04), terminal_soot(COPPER, (x, y, 0), 0.4), 0, 0.15)
    # Holm der fehlenden Ecke, verbogen, und ein loses Blech
    m.tube([(0.58, 0.70, 0.02), (0.82, 0.73, 0.0), (0.94, 0.66, -0.07), (0.98, 0.54, -0.12)], [0.026, 0.024, 0.020, 0.012], 5, [COPPER_DARK, STEEL_DARK])
    m.tube([(1.16, 0.10, 0.02), (1.18, 0.26, 0.0), (1.12, 0.36, 0.05)], [0.024, 0.020, 0.010], 5, [STEEL_DARK])
    m.face([(1.10, 0.10, -0.12), (1.24, 0.08, -0.12), (1.33, 0.27, -0.20), (1.21, 0.33, -0.17)], mix(SOOT, CREAM, 0.45), 0.1)

    # Gehaeuse hinten: Wanne mit Kupferringen und Lueftungsschlitzen
    shell = [(0.09, 1.02, 0.60), (0.24, 0.92, 0.52), (0.40, 0.52, 0.34), (0.47, 0.30, 0.20)]
    rings = [[(x * a, y * b, z) for x, y in ((-1, -0.55), (-0.72, -1), (0.72, -1), (1, -0.55), (1, 0.30), (0.42, 1), (-0.72, 1), (-1, 0.55))]
             for z, a, b in shell]  # fmt: skip
    m.rings(rings, [TEAL_DARK, TEAL, COPPER_DARK], 0.05)
    for k in range(5):
        m.box((-0.42 + k * 0.17, -0.12, 0.455 - 0.02 * abs(k - 1.7)), (0.05, 0.26, 0.05), DARK)
    m.torus((-0.05, 0, 0.44), 0.18, 0.022, COPPER, 14, (0, 0, 1), 4)
    # Schwebeduesen unten: links in Betrieb, rechts ausgebrannt
    for s in (-1, 1):
        x = s * 0.66
        m.box((x, -h - 0.035, 0.0), (0.30, 0.10, 0.20), COPPER_DARK, taper=1.1)
        m.lathe([(0.085, -h - 0.17), (0.125, -h - 0.15), (0.105, -h - 0.07)], 10, [BRASS, COPPER], (x, 0, 0))
        disc(m, (x, -h - 0.165, 0), (0, 1, 0), 0.085, CYAN if s < 0 else SOOT, 10)
    # Projektoren: gruene Linsen in den Ecken, eine ist blind
    for x, y, alive in ((-0.98, 0.52, True), (-0.98, -0.52, True), (0.98, -0.52, True), (0.0, -0.60, False)):
        m.tube([(x, y, -0.05), (x, y, -0.155)], [0.050, 0.036], 8, [BRASS])
        disc(m, (x, y, -0.158), (0, 0, -1), 0.034, (0.36, 1.0, 0.46) if alive else (0.10, 0.17, 0.14), 8)
    # Geknickte Antenne
    m.tube([(-0.86, h - 0.02, 0.03), (-0.86, h + 0.05, 0.03)], 0.030, 6, [BRASS])
    m.tube([(-0.86, h + 0.05, 0.03), (-0.88, h + 0.30, 0.03), (-0.74, h + 0.42, 0.0)], [0.010, 0.008, 0.005], 4, [COPPER])
    m.blob((-0.735, h + 0.425, 0.0), (0.020, 0.020, 0.020), RED, 0, None, 1, vary=0)
    return m


def terminal_cable(name, seed, length, sheath, strands):
    """Abgerissenes Kabel, haengt vom Ursprung herab. Am Ende stehen blanke Kupferlitzen ab."""
    m = Model(name, seed)
    path = [(0.0, 0.03, 0.0), (0.02, -length * 0.22, -0.03), (-0.03, -length * 0.52, -0.05), (0.03, -length * 0.80, -0.02), (0.09, -length, 0.0)]
    path = arc(path, 3)
    m.tube(path, 0.019, 6, [sheath, shine(sheath, 0.8)])
    m.torus((0, 0, 0), 0.026, 0.009, BRASS, 8, (0, 1, 0), 3)
    end = path[-1]
    for k in range(strands):
        w = k * TAU / strands + m.rng.uniform(-0.3, 0.3)
        out, down = 0.045 + 0.05 * m.rng.random(), 0.05 + 0.07 * m.rng.random()
        m.tube([end, (end[0] + out * 0.5 * math.sin(w), end[1] - down * 0.7, end[2] + out * 0.5 * math.cos(w)),
                (end[0] + out * math.sin(w), end[1] - down, end[2] + out * math.cos(w))], [0.0065, 0.005, 0.003], 3, [(0.86, 0.50, 0.26)])  # fmt: skip
    return m


def terminal_cable_long():
    return terminal_cable("termCableA", 72, 0.62, (0.13, 0.14, 0.17), 6)


def terminal_cable_short():
    return terminal_cable("termCableB", 73, 0.40, (0.62, 0.20, 0.15), 5)


def terminal_key():
    """Speicherknopf: ein koerperliches "E", 0.40 m hoch, Vorderseite nach -z, Ruecken des Buchstabens links (-x)."""
    m = Model("termKey", 74)
    x0, x1, x2 = -0.15, -0.055, 0.15
    y = (-0.20, -0.112, -0.044, 0.044, 0.112, 0.20)
    # Umriss gegen den Uhrzeigersinn, der mittlere Balken ist etwas kuerzer
    outline = [(x0, y[0]), (x2, y[0]), (x2, y[1]), (x1, y[1]), (x1, y[2]), (x2 - 0.035, y[2]), (x2 - 0.035, y[3]), (x1, y[3]),
               (x1, y[4]), (x2, y[4]), (x2, y[5]), (x0, y[5])]  # fmt: skip
    blocks = [(x0, x1, y[0], y[5]), (x1, x2, y[0], y[1]), (x1, x2 - 0.035, y[2], y[3]), (x1, x2, y[4], y[5])]
    front, edge, back = -0.055, -0.035, 0.045
    size = 0.016  # Fase

    def inset(k):
        # Eckpunkt um die Fase nach innen versetzt: Summe der Normalen beider Kanten
        (ax, ay), (bx, by), (cx, cy) = outline[k - 1], outline[k], outline[(k + 1) % len(outline)]
        n0, n1 = unit((ay - by, bx - ax, 0)), unit((by - cy, cx - bx, 0))
        return (bx + size * (n0[0] + n1[0]), by + size * (n0[1] + n1[1]))

    small = [inset(k) for k in range(len(outline))]
    for k in range(len(outline)):
        n = (k + 1) % len(outline)
        p, q, a, b = outline[k], outline[n], small[k], small[n]
        m.face([(*p, edge), (*q, edge), (*b, front), (*a, front)], shine(NEON, 0.86), 0)
        m.face([(*p, edge), (*q, edge), (*q, back), (*p, back)], shine(NEON, 0.52), 0)
    s = size
    for k, (a, b, c, d) in enumerate(blocks):
        left = a + s if k == 0 else a - s
        m.face([(left, c + s, front), (b - s, c + s, front), (b - s, d - s, front), (left, d - s, front)], NEON, 0)
        m.face([(a, c, back), (b, c, back), (b, d, back), (a, d, back)], shine(NEON, 0.35), 0)
    return m


def inuit_sad():
    return inuit_head("head2Sad", True)


BUILDERS = [igloo, ruin, dock, honeycomb, relay, spaceship, shuttle, chest, rope, jug, flame, wreck_fire, smoke_puff, gun2, grapnel, fishing_rod,
            sting, inuit_body, inuit_head, inuit_sad, inuit_upper, inuit_fore, inuit_thigh, inuit_shin, inuit_pack,
            terminal_frame, terminal_cable_long, terminal_cable_short, terminal_key]  # fmt: skip

if __name__ == "__main__":
    here = os.path.dirname(os.path.abspath(__file__))
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", default=os.path.join(here, "..", "Unity", "Assets", "Resources", "StructureModels.bytes"))
    options = parser.parse_args(sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else [])
    objects = [build().build() for build in BUILDERS]
    for o in objects:
        low, high = ([f(v.co[c] for v in o.data.vertices) for c in (0, 2, 1)] for f in (min, max))
        print("  %-12s min (%.2f %.2f %.2f) max (%.2f %.2f %.2f)" % (o.name, *low, *high))
    lumen.save(options.out, objects)
