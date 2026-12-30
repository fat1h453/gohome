"""Baut die Umgebungsmodelle fuer Unity/Assets/Resources/PropModels.bytes.

blender --background --factory-startup --python-exit-code 3 --python build_props.py -- --out <PropModels.bytes>

Teil 1 ersetzt schlichte Modelle aus Lumen.bytes (gleicher Name, gleicher Drehpunkt, gleiche Abmessungen, weil die
Kollisionskoerper in Fernlicht.Collision.cs darauf abgestimmt sind). Teil 2 sind neue Modelle fuer Fernlicht.Decor.cs.
Alle Masse stehen in Spielkoordinaten: x rechts, y oben, z vorne, in Metern.

Formensprache: dunkles Marineblau, Kupferringe, Elfenbein und tuerkis leuchtende Kerne aus den vorhandenen
Greifhaken-Stationen und Torboegen, dazu die Naturfarben des Bioms. Modelle, deren Name mit "fern" beginnt,
wiegen sich im Wind und bekommen das Pflanzenlicht (siehe IsPlant).
"""
import argparse
import math
import os
import random
import sys

import bpy

sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import lumen

NAVY, NAVY_LIGHT = (0.10, 0.19, 0.30), (0.17, 0.33, 0.44)
COPPER, COPPER_DARK = (0.74, 0.43, 0.24), (0.45, 0.25, 0.18)
BRASS, CREAM = (0.78, 0.56, 0.25), (0.88, 0.84, 0.74)
GLOW, GLOW_DEEP = (0.45, 1.0, 0.94), (0.20, 0.72, 0.80)
AMBER, RUST = (1.0, 0.89, 0.53), (0.55, 0.30, 0.20)
BARK, BARK_DARK = (0.33, 0.22, 0.20), (0.22, 0.17, 0.19)
SNOW, SNOW_BLUE = (0.88, 0.94, 1.0), (0.66, 0.79, 0.92)
BONE, BONE_DARK = (0.90, 0.83, 0.68), (0.70, 0.60, 0.47)


def mix(a, b, t):
    return tuple(x + (y - x) * t for x, y in zip(a, b))


class Model:
    """Sammelt Flaechen mit eigenen Punkten, damit jede Facette ihre eigene Farbe haben kann."""

    def __init__(self, name, seed=1):
        self.name, self.points, self.colors, self.faces = name, [], [], []
        self.rng = random.Random(seed)
        self.alpha = 1  # siehe lumen.py

    def face(self, corners, color, vary=0.05):
        """color: eine Farbe oder je Ecke eine. vary: zufaellige Helligkeit je Facette."""
        shade = 1 + self.rng.uniform(-vary, vary)
        colors = color if isinstance(color[0], tuple) else [color] * len(corners)
        start = len(self.points)
        self.points += corners
        self.colors += [tuple(min(1, c * shade) for c in q) for q in colors]
        self.faces.append(tuple(range(start, start + len(corners))))

    def rings(self, rings, colors, vary=0.05, cap=True):
        """Verbindet Punktringe gleicher Laenge. colors: Farbe je Zwischenraum."""
        for r in range(len(rings) - 1):
            a, b, n = rings[r], rings[r + 1], len(rings[r])
            color = colors[min(r, len(colors) - 1)]
            for i in range(n):
                j = (i + 1) % n
                self.face([a[i], a[j], b[j], b[i]], color, vary)
        if cap:
            self.face(rings[0], colors[0], vary)
            self.face(rings[-1], colors[-1], vary)

    def lathe(self, profile, sides, colors, at=(0, 0, 0), turn=0, vary=0.05, wobble=0, squash=1, cap=True):
        """Drehkoerper aus (Radius, Hoehe)."""
        rings = []
        for radius, height in profile:
            rings.append([])
            for i in range(sides):
                w = turn + i * math.tau / sides
                r = radius * (1 + self.rng.uniform(-wobble, wobble))
                rings[-1].append((at[0] + r * math.sin(w), at[1] + height, at[2] + r * math.cos(w) * squash))
        self.rings(rings, colors, vary, cap)

    def tube(self, path, radii, sides, colors, vary=0.05, cap=True):
        """Rohr entlang einer Punktfolge. radii: Zahl oder Liste."""
        if not isinstance(radii, (list, tuple)):
            radii = [radii] * len(path)
        rings = []
        for k, p in enumerate(path):
            a, b = path[max(0, k - 1)], path[min(len(path) - 1, k + 1)]
            d = unit(sub(b, a))
            side = unit(cross(d, (0, 1, 0) if abs(d[1]) < 0.92 else (1, 0, 0)))
            up = cross(side, d)
            rings.append(
                [
                    tuple(
                        p[c] + radii[k] * (math.cos(w) * side[c] + math.sin(w) * up[c]) for c in range(3)
                    )
                    for w in (i * math.tau / sides for i in range(sides))
                ]
            )
        self.rings(rings, colors, vary, cap)

    def torus(self, centre, radius, thick, color, sides=12, normal=(0, 1, 0), cut=5, vary=0.05):
        n = unit(normal)
        a = unit(cross(n, (0, 0, 1) if abs(n[2]) < 0.9 else (1, 0, 0)))
        b = cross(n, a)
        rings = []
        for i in range(sides):
            w = i * math.tau / sides
            out = tuple(math.cos(w) * a[c] + math.sin(w) * b[c] for c in range(3))
            rings.append(
                [
                    tuple(
                        centre[c]
                        + out[c] * (radius + thick * math.cos(q))
                        + n[c] * thick * math.sin(q)
                        for c in range(3)
                    )
                    for q in (j * math.tau / cut for j in range(cut))
                ]
            )
        self.rings(rings + rings[:1], [color], vary, False)

    def blob(self, centre, size, color, rough=0.12, top=None, detail=1, floor=None, vary=0.07):
        """Unregelmaessiger Stein oder Klumpen. top: Farbe nach oben zeigender Flaechen, floor: untere Grenze."""
        points, faces = sphere(detail)
        moved = []
        for p in points:
            f = 1 + self.rng.uniform(-rough, rough)
            q = [centre[c] + p[c] * size[c] * f for c in range(3)]
            if floor is not None:
                q[1] = max(floor, q[1])
            moved.append(tuple(q))
        for f in faces:
            corners = [moved[i] for i in f]
            n = unit(cross(sub(corners[1], corners[0]), sub(corners[2], corners[0])))
            if sum(n[c] * (corners[0][c] - centre[c]) for c in range(3)) < 0:
                n = tuple(-v for v in n)
            self.face(corners, top if top and n[1] > 0.55 else color, vary)

    def box(self, centre, size, color, turn=0, vary=0.05, taper=1, lean=0):
        """Quader. taper: Groesse der Oberseite, lean: Neigung um die z-Achse."""
        corners = []
        for y in (-1, 1):
            t = taper if y > 0 else 1
            for x, z in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                px, py, pz = x * size[0] / 2 * t, y * size[1] / 2, z * size[2] / 2 * t
                px, py = px * math.cos(lean) - py * math.sin(lean), px * math.sin(lean) + py * math.cos(lean)
                corners.append(
                    (
                        centre[0] + px * math.cos(turn) + pz * math.sin(turn),
                        centre[1] + py,
                        centre[2] + pz * math.cos(turn) - px * math.sin(turn),
                    )
                )
        for f in ((0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)):
            self.face([corners[i] for i in f], color, vary)

    def leaf(self, root, heading, rise, length, width, colors, droop=0.5, parts=4, fold=0.18):
        """Gefaltetes Blatt aus zwei Haelften. colors: (dunkle Haelfte, helle Haelfte)."""
        out, side = (math.sin(heading), math.cos(heading)), (math.cos(heading), -math.sin(heading))
        spine, edge = [], []
        for k in range(parts + 1):
            t = k / parts
            r = length * t * math.cos(rise * (1 - t * 0.4))
            y = length * (math.sin(rise) * t - droop * t * t)
            spine.append((root[0] + out[0] * r, root[1] + y, root[2] + out[1] * r))
            edge.append(width * math.sin(math.pi * min(1, t * 0.86 + 0.14)) if k < parts else 0)
        for s, color in ((-1, colors[0]), (1, colors[1])):
            rim = [
                (p[0] + side[0] * e * s, p[1] + e * fold * 2, p[2] + side[1] * e * s)
                for p, e in zip(spine, edge)
            ]
            for k in range(parts):
                last = k == parts - 1
                corners = [spine[k], spine[k + 1], rim[k]] if last else [spine[k], spine[k + 1], rim[k + 1], rim[k]]
                self.face(corners, color, 0.09)

    def maple(self, centre, size, turn, tilt, color):
        """Ahornblatt mit fuenf Spitzen."""
        shape = [(0, 1), (0.16, 0.45), (0.62, 0.62), (0.42, 0.2), (0.85, 0.02), (0.3, -0.18), (0.12, -0.5)]
        outline = shape + [(-x, y) for x, y in reversed(shape) if x > 0]
        points = []
        for x, z in outline:
            y = abs(x) * 0.25 * size + z * math.sin(tilt) * size
            z = z * math.cos(tilt)
            points.append(
                (
                    centre[0] + size * (x * math.cos(turn) + z * math.sin(turn)),
                    centre[1] + y,
                    centre[2] + size * (z * math.cos(turn) - x * math.sin(turn)),
                )
            )
        for i in range(len(points)):
            self.face([centre, points[i], points[(i + 1) % len(points)]], color, 0.1)

    def build(self):
        mesh = bpy.data.meshes.new(self.name)
        # Blender (x, y, z) wird beim Export zu Spiel (x, z, y)
        mesh.from_pydata([(p[0], p[2], p[1]) for p in self.points], [], self.faces)
        paint = mesh.color_attributes.new("Pigment", "FLOAT_COLOR", "POINT")
        for i, c in enumerate(self.colors):
            paint.data[i].color = (*c, self.alpha)
        obj = bpy.data.objects.new(self.name, mesh)
        bpy.context.scene.collection.objects.link(obj)
        return obj


def sub(a, b):
    return tuple(p - q for p, q in zip(a, b))


def cross(a, b):
    return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])


def unit(a):
    n = math.sqrt(sum(p * p for p in a)) or 1
    return tuple(p / n for p in a)


def sphere(detail):
    """Ikosaeder, je Stufe einmal unterteilt."""
    g = (1 + 5**0.5) / 2
    points = [unit(p) for p in (
        (-1, g, 0), (1, g, 0), (-1, -g, 0), (1, -g, 0), (0, -1, g), (0, 1, g),
        (0, -1, -g), (0, 1, -g), (g, 0, -1), (g, 0, 1), (-g, 0, -1), (-g, 0, 1))]  # fmt: skip
    faces = [(0, 11, 5), (0, 5, 1), (0, 1, 7), (0, 7, 10), (0, 10, 11), (1, 5, 9), (5, 11, 4), (11, 10, 2),
             (10, 7, 6), (7, 1, 8), (3, 9, 4), (3, 4, 2), (3, 2, 6), (3, 6, 8), (3, 8, 9), (4, 9, 5),
             (2, 4, 11), (6, 2, 10), (8, 6, 7), (9, 8, 1)]  # fmt: skip
    for _ in range(detail):
        cache, finer = {}, []

        def half(a, b):
            key = (min(a, b), max(a, b))
            if key not in cache:
                points.append(unit(tuple((p + q) / 2 for p, q in zip(points[a], points[b]))))
                cache[key] = len(points) - 1
            return cache[key]

        for a, b, c in faces:
            ab, bc, ca = half(a, b), half(b, c), half(c, a)
            finer += [(a, ab, ca), (b, bc, ab), (c, ca, bc), (ab, bc, ca)]
        faces = finer
    return points, faces


def arc(points, steps):
    """Weiche Kurve (Catmull-Rom) durch Stuetzpunkte."""
    out = []
    for i in range(len(points) - 1):
        p0, p1, p2, p3 = points[max(0, i - 1)], points[i], points[i + 1], points[min(len(points) - 1, i + 2)]
        for s in range(steps):
            t = s / steps
            out.append(tuple(
                0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t**3)
                for a, b, c, d in zip(p0, p1, p2, p3)))  # fmt: skip
    return out + [points[-1]]


# --- Teil 1: Ersatz fuer vorhandene Modelle ---------------------------------------------------------------


def rock():
    """Geschichteter Stein aus drei Bloecken. Liegt in allen Biomen, deshalb neutral und ohne Moos."""
    m = Model("rock", 11)
    dark, light = (0.27, 0.31, 0.41), (0.38, 0.45, 0.55)

    def slab(cx, cz, rx, rz, layers, turn):
        rings, colors = [], []
        for k, (y, scale) in enumerate(layers):
            rings.append([])
            for i in range(7):
                w = turn + i * math.tau / 7
                f = scale * (0.9 + 0.16 * math.sin(i * 2.6 + turn * 3))
                rings[-1].append((cx + rx * f * math.sin(w), y + 0.07 * math.sin(i * 1.9 + turn), cz + rz * f * math.cos(w)))
            colors.append(mix(dark, light, k / (len(layers) - 1)))
        m.rings(rings, colors, 0.09)

    slab(-0.08, 0.0, 0.86, 0.72, [(-0.5, 0.86), (-0.1, 1.05), (0.2, 1.0), (0.24, 0.9), (0.62, 0.8), (0.9, 0.42)], 0.3)
    slab(0.5, 0.22, 0.47, 0.5, [(-0.5, 1.0), (-0.12, 1.02), (0.16, 0.86), (0.2, 0.74), (0.42, 0.34)], 1.1)
    slab(-0.5, 0.34, 0.42, 0.4, [(-0.5, 1.0), (-0.2, 1.02), (0.05, 0.5)], 2.0)
    return m


def ice():
    """Kristallgruppe mit geschliffenen Spitzen und hellen Kanten."""
    m = Model("ice", 5)
    deep, clear, tip = (0.22, 0.52, 0.74), (0.42, 0.74, 0.88), (0.80, 0.96, 1.0)

    def crystal(x, z, radius, height, lean, sides, turn):
        rings = []
        for r, y in ((0.8, -0.12), (1.0, height * 0.18), (0.92, height * 0.7), (0.42, height * 0.9), (0.02, height)):
            rings.append([
                (x + lean[0] * y + radius * r * math.sin(turn + i * math.tau / sides), y,
                 z + lean[1] * y + radius * r * math.cos(turn + i * math.tau / sides) * 0.85) for i in range(sides)])  # fmt: skip
        for r, (low, high) in enumerate(((deep, clear), (clear, mix(clear, tip, 0.25)), (mix(clear, tip, 0.35), tip), (tip, tip))):
            for i in range(sides):
                j = (i + 1) % sides
                bright = 1.12 if i % 2 else 0.88
                a, b = (tuple(min(1, c * bright) for c in q) for q in (low, high))
                m.face([rings[r][i], rings[r][j], rings[r + 1][j], rings[r + 1][i]], [a, a, b, b], 0.04)

    crystal(0.02, 0.0, 0.40, 3.17, (0.02, -0.02), 6, 0.2)
    crystal(-0.62, 0.1, 0.33, 1.95, (-0.09, 0.03), 6, 0.6)
    crystal(0.66, -0.06, 0.31, 1.7, (0.1, -0.03), 5, 0.1)
    crystal(0.36, 0.34, 0.2, 1.05, (0.1, 0.05), 5, 0.9)
    crystal(-0.3, -0.36, 0.19, 0.85, (-0.12, -0.02), 5, 0.4)
    m.blob((0, -0.02, 0), (0.98, 0.2, 0.52), SNOW_BLUE, 0.15, SNOW, 1, -0.12)
    return m


def spire():
    """Verwitterter Felsturm mit Gesteinsbaendern und dem Ring einer alten Messstation."""
    m = Model("spire", 21)
    bands = [(0.0, 3.86), (1.0, 3.62), (2.1, 3.2), (2.5, 3.42), (3.9, 3.12), (4.4, 2.72), (5.0, 2.98), (6.6, 2.72),
             (7.1, 2.36), (7.6, 2.62), (9.0, 2.42), (9.5, 2.05), (10.0, 2.3), (11.4, 2.1), (12.1, 1.6), (12.47, 0.9)]  # fmt: skip
    tones = [(0.34, 0.25, 0.27), (0.44, 0.30, 0.27), (0.76, 0.47, 0.30), (0.52, 0.35, 0.28), (0.66, 0.42, 0.29),
             (0.86, 0.60, 0.38), (0.56, 0.37, 0.29)]  # fmt: skip
    rings = []
    for k, (y, r) in enumerate(bands):
        rings.append([])
        for i in range(12):
            w = i * math.tau / 12
            notch = 0.9 + 0.1 * math.cos(i * 3.1 + 0.4) + 0.045 * math.sin(k * 1.7 + i * 2.2)
            rings[-1].append((r * notch * math.sin(w), y, r * notch * math.cos(w)))
    m.rings(rings, [tones[k % 7] for k in range(len(bands))], 0.08)
    m.torus((0, 8.35, 0), 2.76, 0.13, COPPER, 16)
    for i in range(4):
        w = 0.5 + i * math.tau / 4
        at = (2.86 * math.sin(w), 8.35, 2.86 * math.cos(w))
        m.box(at, (0.5, 0.62, 0.34), NAVY_LIGHT, w)
        m.box((at[0] * 1.07, 8.38, at[2] * 1.07), (0.24, 0.2, 0.08), GLOW, w, 0)
    return m


def cactus():
    """Saeulenkaktus mit Rippen, hellen Stacheln und Blueten."""
    m = Model("cactus", 3)
    valley, ridge = (0.14, 0.37, 0.36), (0.36, 0.60, 0.40)

    def limb(path, radii):
        ribs, rings = 7, []
        steps = arc(path, 3)
        count = len(steps)
        sizes = [radii[0] + (radii[1] - radii[0]) * k / (count - 1) for k in range(count)]
        end = unit(sub(steps[-1], steps[-2]))
        steps += [tuple(p + d * radii[1] * f for p, d in zip(steps[-1], end)) for f in (0.55, 0.85)]
        sizes += [radii[1] * 0.78, radii[1] * 0.3]
        for k, p in enumerate(steps):
            d = unit(sub(steps[min(len(steps) - 1, k + 1)], steps[max(0, k - 1)]))
            side = unit(cross(d, (0, 0, 1)))
            up = cross(side, d)
            rings.append([])
            for i in range(ribs * 2):
                w, r = i * math.pi / ribs, sizes[k] * (1.0 if i % 2 else 0.74)
                rings[-1].append(tuple(p[c] + r * (math.cos(w) * side[c] + math.sin(w) * up[c]) for c in range(3)))
        for k in range(len(rings) - 1):
            for i in range(ribs * 2):
                j = (i + 1) % (ribs * 2)
                a, b = (valley, ridge) if j % 2 else (ridge, valley)
                m.face([rings[k][i], rings[k][j], rings[k + 1][j], rings[k + 1][i]], [a, b, b, a], 0.05)
        m.face(rings[-1], ridge)
        for k in range(1, len(steps) - 2, 2):
            for i in range(1, ribs * 2, 4):
                a, centre = rings[k][i], steps[k]
                d = unit(sub(a, centre))
                tip = tuple(a[c] + d[c] * 0.13 + (0.05 if c == 1 else 0) for c in range(3))
                m.face([a, (a[0], a[1] + 0.05, a[2]), tip], CREAM)
        return steps[-1]

    def flower(at, size, color):
        for i in range(6):
            m.leaf(at, i * math.tau / 6, 0.75, size, size * 0.34, (color, mix(color, CREAM, 0.35)), 0.1, 2)
        m.lathe([(size * 0.2, 0), (size * 0.12, size * 0.32)], 5, [AMBER], at)

    top = limb([(0, 0, 0), (0.02, 1.0, 0), (-0.02, 2.0, 0), (0, 2.95, 0)], (0.31, 0.27))
    left = limb([(-0.18, 1.22, 0), (-0.55, 1.2, 0), (-0.77, 1.5, 0), (-0.78, 2.15, 0)], (0.19, 0.17))
    right = limb([(0.18, 0.92, 0), (0.5, 0.9, 0.02), (0.76, 1.15, 0.02), (0.78, 1.72, 0)], (0.2, 0.18))
    flower((top[0], 3.12, top[2]), 0.24, (0.94, 0.42, 0.34))
    flower((left[0], left[1], left[2]), 0.19, (0.96, 0.52, 0.32))
    flower((right[0], right[1], right[2]), 0.18, (0.90, 0.36, 0.42))
    m.lathe([(0.42, -0.02), (0.36, 0.09), (0.3, 0.12)], 9, [(0.62, 0.46, 0.30)], wobble=0.12)
    return m


def lamp():
    """Wegleuchte: Marineblauer Mast, Kupferringe, Glaskoerper mit Leuchtkern. Lichtpunkt des Spiels bei 1,62 m."""
    m = Model("lamp", 9)
    m.lathe([(0.24, 0), (0.22, 0.08), (0.13, 0.16), (0.075, 0.3), (0.06, 1.24)], 8, [COPPER_DARK, COPPER, NAVY_LIGHT, NAVY])
    for y in (0.36, 0.8, 1.2):
        m.torus((0, y, 0), 0.075, 0.025, COPPER, 8, cut=4)
    m.lathe([(0.07, 1.24), (0.2, 1.33), (0.2, 1.37)], 8, [NAVY_LIGHT, COPPER])
    m.lathe([(0.14, 1.37), (0.185, 1.48), (0.185, 1.7), (0.13, 1.8)], 8, [AMBER, (1.0, 0.93, 0.6), AMBER], vary=0.02)
    for i in range(4):
        w = i * math.tau / 4 + 0.4
        m.tube([(0.19 * math.sin(w), 1.36, 0.19 * math.cos(w)), (0.215 * math.sin(w), 1.58, 0.215 * math.cos(w)),
                (0.16 * math.sin(w), 1.8, 0.16 * math.cos(w))], 0.017, 4, [COPPER])  # fmt: skip
    m.lathe([(0.315, 1.77), (0.3, 1.8), (0.17, 1.89), (0.06, 1.93), (0.03, 1.94)], 10, [COPPER_DARK, COPPER, COPPER, BRASS])
    m.lathe([(0.02, 1.93), (0.032, 1.96), (0.0, 1.998)], 5, [GLOW], vary=0)
    return m


def crate():
    """Versorgungskiste mit Blechrahmen, Verschluessen und Statusleuchte."""
    m = Model("crate", 14)
    wood, plank = (0.55, 0.32, 0.20), (0.66, 0.42, 0.25)
    m.box((0, 0.5, 0), (1.26, 1.06, 1.14), (0.30, 0.18, 0.15))
    for side in (-1, 1):
        for k in range(4):
            y, tone = 0.13 + k * 0.25, wood if k % 2 else plank
            m.box((0, y, side * 0.6), (1.2, 0.215, 0.07), tone, vary=0.1)
            m.box((side * 0.655, y, 0), (0.07, 0.215, 1.08), tone, vary=0.1)
    for k in range(5):
        m.box((-0.5 + k * 0.25, 1.045, 0), (0.22, 0.07, 1.12), plank if k % 2 else wood, vary=0.1)
    for x in (-1, 1):
        for z in (-1, 1):
            m.box((x * 0.66, 0.51, z * 0.6), (0.17, 1.17, 0.17), NAVY_LIGHT)
            m.box((x * 0.66, 1.09, z * 0.6), (0.19, 0.055, 0.19), COPPER)
            m.box((x * 0.66, -0.03, z * 0.6), (0.19, 0.09, 0.19), COPPER)
    m.box((0, 0.98, 0.64), (0.34, 0.2, 0.07), COPPER)
    m.box((0, 0.98, 0.675), (0.16, 0.07, 0.02), GLOW, vary=0)
    m.box((0, 0.5, 0.645), (0.42, 0.26, 0.03), CREAM)
    m.box((-0.08, 0.5, 0.662), (0.12, 0.16, 0.012), RUST)
    m.box((0.09, 0.53, 0.662), (0.12, 0.04, 0.012), NAVY_LIGHT)
    return m


# --- Teil 2: neue Dekoration ------------------------------------------------------------------------------


def fern_vine():
    """Rankenbogen mit haengenden Lianen und Leuchtknospen."""
    m = Model("fernVine", 31)
    green, dark = (0.20, 0.42, 0.24), (0.10, 0.28, 0.24)
    paths = [[(-1.9, -0.2, 0.1), (-1.6, 1.1, 0), (-0.7, 2.35, -0.1), (0.5, 2.5, 0.1), (1.5, 1.5, 0.15), (1.85, -0.2, 0)],
             [(-1.55, -0.2, -0.25), (-1.45, 1.0, -0.1), (-0.8, 2.1, 0.12), (0.4, 2.62, -0.1), (1.25, 1.8, -0.05), (1.5, -0.2, -0.3)]]  # fmt: skip
    for index, path in enumerate(paths):
        line = arc(path, 5)
        m.tube(line, [0.15 - 0.05 * math.sin(math.pi * k / (len(line) - 1)) for k in range(len(line))], 5, [BARK if index else (0.28, 0.30, 0.22)], 0.12)
        for k in range(3, len(line) - 3, 2):
            m.leaf(line[k], m.rng.uniform(0, 6.28), m.rng.uniform(0.1, 0.8), 0.52, 0.15, (dark, green), 0.4, 3)
    for x, drop in ((-0.95, 1.0), (-0.3, 1.45), (0.35, 0.8), (0.95, 1.15)):
        top = 2.45 - 0.35 * x * x
        line = arc([(x, top, 0), (x + 0.08, top - drop * 0.5, 0.06), (x, top - drop, 0)], 3)
        m.tube(line, 0.022, 4, [green])
        m.leaf(line[2], x * 9, 0.2, 0.3, 0.09, (dark, green), 0.5, 2)
        m.leaf(line[4], x * 5 + 2, 0.2, 0.26, 0.08, (dark, green), 0.5, 2)
        m.lathe([(0.02, 0.1), (0.075, 0.0), (0.05, -0.09), (0.0, -0.14)], 6, [green, GLOW, GLOW], (x, top - drop, 0), vary=0)
    return m


def branch_pile():
    """Umgestuerzter Ast mit Moos, Zweigen und kleinen Pilzen."""
    m = Model("branchPile", 32)
    moss = (0.30, 0.50, 0.24)
    line = arc([(-1.7, 0.12, 0.2), (-0.7, 0.3, -0.05), (0.4, 0.26, 0.05), (1.5, 0.62, -0.25)], 4)
    m.tube(line, [0.22 - 0.012 * k for k in range(len(line))], 7, [BARK, BARK_DARK, BARK], 0.1)
    for k in range(1, 11):
        p = line[k]
        m.blob((p[0], p[1] + 0.17 - 0.01 * k, p[2]), (0.2, 0.07, 0.14), moss, 0.25, (0.42, 0.63, 0.28), 0)
    for a, b, r in (((-0.6, 0.3, -0.05), (-0.95, 0.95, -0.5), 0.07), ((0.5, 0.3, 0.05), (0.75, 0.55, 0.75), 0.06),
                    ((0.2, 0.05, 0.5), (-1.2, 0.1, 0.75), 0.06), ((1.0, 0.06, -0.6), (-0.5, 0.1, -0.7), 0.05)):  # fmt: skip
        mid = tuple((p + q) / 2 + 0.06 for p, q in zip(a, b))
        m.tube(arc([a, mid, b], 3), [r, r, r * 0.9, r * 0.8, r * 0.6, r * 0.5, r * 0.3], 5, [BARK], 0.1)
    for i, (x, z, s) in enumerate(((0.05, 0.3, 1.0), (0.22, 0.36, 0.7), (-0.12, 0.34, 0.6))):
        m.lathe([(0.03 * s, 0), (0.026 * s, 0.2 * s)], 5, [CREAM], (x, 0.02, z))
        m.lathe([(0.12 * s, 0.17 * s), (0.09 * s, 0.25 * s), (0.02, 0.3 * s)], 7, [GLOW_DEEP, GLOW], (x, 0.02, z))
    return m


def fern_glow():
    """Grosser Farn mit eingerollten Trieben, deren Spitzen leuchten."""
    m = Model("fernGlow", 33)
    dark, light = (0.07, 0.30, 0.30), (0.18, 0.55, 0.40)
    for i in range(9):
        w = i * math.tau / 9 + m.rng.uniform(-0.15, 0.15)
        m.leaf((0, 0.02, 0), w, m.rng.uniform(0.75, 1.15), m.rng.uniform(1.0, 1.35), 0.19, (dark, light), 0.62, 5)
    for i in range(4):
        w, h = i * 1.62 + 0.5, 0.95 + 0.24 * (i % 3)
        bend = (math.sin(w), math.cos(w))
        line = [(0.05 * bend[0], 0, 0.05 * bend[1]), (0.1 * bend[0], h * 0.5, 0.1 * bend[1])]
        for k in range(9):
            q, r = k * 0.72, 0.15 * (1 - k * 0.095)
            line.append(((0.27 - r * math.cos(q)) * bend[0], h + r * math.sin(q), (0.27 - r * math.cos(q)) * bend[1]))
        m.tube(line, [0.032 - 0.0015 * k for k in range(len(line))], 5, [light])
        tip = line[-1]
        m.lathe([(0.0, -0.07), (0.075, 0.0), (0.0, 0.08)], 6, [GLOW], tip, vary=0)
    return m


def leaf_pile():
    """Zusammengewehtes Laub."""
    m = Model("leafPile", 41)
    tones = [(0.80, 0.32, 0.16), (0.92, 0.55, 0.20), (0.68, 0.20, 0.17), (0.86, 0.70, 0.28)]
    m.blob((0, 0.0, 0), (1.0, 0.5, 0.82), (0.74, 0.34, 0.16), 0.16, (0.90, 0.50, 0.20), 1, -0.03, 0.12)
    m.blob((0.7, -0.02, 0.35), (0.55, 0.28, 0.45), (0.78, 0.38, 0.16), 0.18, (0.94, 0.58, 0.22), 1, -0.03, 0.12)
    for i in range(46):
        w, r = m.rng.uniform(0, 6.28), math.sqrt(m.rng.random()) * 1.15
        x, z = r * math.sin(w), r * math.cos(w) * 0.85
        y = 0.5 * math.sqrt(max(0, 1 - r * r)) + 0.05
        m.maple((x, y, z), m.rng.uniform(0.1, 0.17), m.rng.uniform(0, 6.28), m.rng.uniform(-0.7, 0.7), tones[i % 4])
    return m


def fern_maple():
    """Junger Ahorn mit geschichteter Krone aus einzelnen Blaettern."""
    m = Model("fernMaple", 42)
    tones = [(0.86, 0.24, 0.16), (0.95, 0.48, 0.18), (0.72, 0.15, 0.18), (0.98, 0.68, 0.26)]
    trunk = arc([(0, -0.1, 0), (0.06, 0.8, 0.02), (-0.04, 1.6, -0.03), (0.02, 2.5, 0)], 3)
    m.tube(trunk, [0.085 - 0.0065 * k for k in range(len(trunk))], 6, [BARK, BARK_DARK])
    for i in range(7):
        w, y = i * 2.4, 0.95 + i * 0.23
        reach = 0.95 - i * 0.09
        tip = (reach * math.sin(w), y + 0.42, reach * math.cos(w))
        m.tube([(0, y, 0), (tip[0] * 0.55, y + 0.28, tip[2] * 0.55), tip], [0.035, 0.024, 0.01], 4, [BARK])
        for k in range(12):
            q = m.rng.uniform(0, 6.28)
            r = m.rng.uniform(0.05, 0.5)
            at = (tip[0] * 0.85 + r * math.sin(q), tip[1] + m.rng.uniform(-0.16, 0.2), tip[2] * 0.85 + r * math.cos(q))
            m.maple(at, m.rng.uniform(0.24, 0.34), m.rng.uniform(0, 6.28), m.rng.uniform(-0.9, 0.5), tones[(i + k) % 4])
    for k in range(6):
        m.maple((0.18 * math.sin(k), 2.55 + 0.07 * k, 0.18 * math.cos(k)), 0.25, k * 1.1, -0.5, tones[k % 4])
    return m


def log_stack():
    """Holzstapel mit sichtbaren Jahresringen und Kupferband."""
    m = Model("logStack", 43)
    cut, ring = (0.84, 0.64, 0.42), (0.66, 0.44, 0.28)
    for row, count in enumerate((4, 3, 2)):
        for k in range(count):
            x, y = (k - (count - 1) / 2) * 0.37, 0.17 + row * 0.315
            length, r = 0.74 + m.rng.uniform(-0.07, 0.07), 0.178 + m.rng.uniform(-0.012, 0.008)
            m.tube([(x, y, -length), (x, y, length)], r, 8, [mix(BARK, COPPER_DARK, m.rng.random() * 0.5)], 0.12, False)
            for end in (-1, 1):
                for radius, color, off in ((r, ring, 0), (r * 0.78, cut, 0.004), (r * 0.42, ring, 0.008), (r * 0.27, cut, 0.012)):
                    m.face([(x + radius * math.sin(i * math.tau / 8), y + radius * math.cos(i * math.tau / 8), end * (length + off)) for i in range(8)], color, 0.05)
    for z in (-0.42, 0.42):
        outline = [(-0.75, 0.02), (-0.77, 0.2), (-0.4, 0.86), (-0.18, 1.0), (0.18, 1.0), (0.4, 0.86), (0.77, 0.2), (0.75, 0.02)]
        m.tube([(x, y, z) for x, y in outline], 0.028, 4, [COPPER])
    for x in (-0.78, 0.78):
        m.box((x, 0.3, 0), (0.07, 0.62, 0.09), NAVY_LIGHT)
    return m


def mushrooms():
    """Gruppe Herbstpilze."""
    m = Model("mushrooms", 44)
    for x, z, s, tone in ((0, 0, 1.0, (0.80, 0.26, 0.17)), (0.32, 0.16, 0.68, (0.87, 0.42, 0.20)),
                          (-0.27, 0.2, 0.56, (0.74, 0.22, 0.17)), (0.12, -0.3, 0.44, (0.88, 0.47, 0.22)),
                          (-0.3, -0.18, 0.34, (0.80, 0.30, 0.18))):  # fmt: skip
        lean = (x * 0.25, z * 0.25)
        m.tube([(x, -0.03, z), (x + lean[0] * 0.4, 0.2 * s, z + lean[1] * 0.4), (x + lean[0], 0.42 * s, z + lean[1])], [0.085 * s, 0.06 * s, 0.055 * s], 7, [CREAM])
        at = (x + lean[0], 0.36 * s, z + lean[1])
        m.lathe([(0.06 * s, 0.05 * s), (0.29 * s, 0.0), (0.30 * s, 0.05 * s), (0.22 * s, 0.17 * s), (0.09 * s, 0.24 * s), (0.01, 0.25 * s)], 9,
                [mix(CREAM, BONE_DARK, 0.4), tone, tone, mix(tone, AMBER, 0.15)], at)  # fmt: skip
        for i in range(5):
            w = i * 1.3 + s * 5
            r = 0.2 * s if i % 2 else 0.11 * s
            m.blob((at[0] + r * math.sin(w), at[1] + (0.185 if i % 2 else 0.24) * s, at[2] + r * math.cos(w)), (0.035 * s, 0.018 * s, 0.035 * s), CREAM, 0.05, None, 0)
    return m


def snow_drift():
    """Windgeformte Schneewehe mit ueberhaengender Kante."""
    m = Model("snowDrift", 51)
    rows, cols, grid = 7, 11, []
    for r in range(rows):
        v = r / (rows - 1)
        line = []
        for c in range(cols):
            u = c / (cols - 1) * 2 - 1
            height = max(0, 1 - u * u) * 0.78 * math.sin(math.pi * v**1.7) ** 0.8
            z = (v - 0.5) * 1.9 + 0.38 * height + 0.24 * u * u
            line.append((u * 1.95, height - 0.06 + 0.03 * math.sin(c * 2.1 + r), z))
        grid.append(line)
    for r in range(rows - 1):
        for c in range(cols - 1):
            color = SNOW if r < 4 else SNOW_BLUE
            m.face([grid[r][c], grid[r][c + 1], grid[r + 1][c + 1]], color, 0.035)
            m.face([grid[r][c], grid[r + 1][c + 1], grid[r + 1][c]], color, 0.035)
    return m


def icicles():
    """Vereister Felsueberhang mit Zapfen."""
    m = Model("icicles", 52)
    stone = (0.27, 0.34, 0.47)
    m.blob((-0.85, 0.65, 0), (0.42, 0.95, 0.42), stone, 0.14, SNOW, 1, -0.12)
    m.blob((0.95, 0.5, 0.05), (0.38, 0.85, 0.4), stone, 0.14, SNOW, 1, -0.12)
    m.blob((0.02, 1.62, 0), (1.42, 0.34, 0.55), stone, 0.14, SNOW, 1)
    m.blob((0.0, 1.85, 0), (1.2, 0.2, 0.45), SNOW_BLUE, 0.1, SNOW, 1)
    for i in range(13):
        x = -0.98 + i * 0.165
        size = 0.28 + 0.52 * abs(math.sin(i * 2.3))
        z = 0.32 * math.sin(i * 1.9)
        m.lathe([(0.065, 0), (0.045, -size * 0.45), (0.0, -size)], 5, [(0.55, 0.82, 0.93), (0.74, 0.94, 1.0)], (x, 1.42, z), i, 0.08)
    return m


def signal_mast():
    """Alter Signalmast: schief, vereist, mit Fluegelsignal. Die Lampe blinkt im Spiel (Hoehe 4,30 m)."""
    m = Model("signalMast", 53)
    m.lathe([(0.55, -0.15), (0.5, 0.16), (0.3, 0.3)], 8, [(0.28, 0.33, 0.43), SNOW], wobble=0.08)
    m.lathe([(0.17, 0.25), (0.13, 1.6), (0.1, 3.0), (0.085, 4.05)], 8, [NAVY, NAVY_LIGHT, NAVY])
    for y, r in ((0.5, 0.17), (1.6, 0.14), (3.0, 0.11)):
        m.torus((0, y, 0), r, 0.04, COPPER, 9, cut=4)
    for y, tilt in ((3.45, 0.28), (2.75, -0.5)):
        for k in range(3):
            a, b = 0.12 + k * 0.4, 0.5 + k * 0.4
            m.box(((a + b) / 2 * math.cos(tilt), y + (a + b) / 2 * math.sin(tilt), 0.12), (0.39, 0.25, 0.05), RUST if k % 2 == 0 else CREAM, lean=tilt)
        m.torus((0, y, 0.13), 0.1, 0.03, BRASS, 8, (0, 0, 1), 4)
    m.lathe([(0.09, 4.05), (0.19, 4.12), (0.19, 4.16)], 8, [NAVY_LIGHT, COPPER])
    m.lathe([(0.13, 4.16), (0.15, 4.3), (0.11, 4.42)], 8, [(0.72, 0.30, 0.18), (0.86, 0.40, 0.22)], vary=0.02)
    m.lathe([(0.22, 4.42), (0.13, 4.52), (0.02, 4.58)], 8, [COPPER_DARK, SNOW, SNOW])
    for i in range(8):
        k = i // 4
        x = 0.25 + (i % 4) * 0.3
        t = (0.28, -0.5)[k]
        y = (3.45, 2.75)[k] + x * math.sin(t) - 0.12
        m.lathe([(0.03, 0), (0.0, -0.2 - 0.1 * (i % 3))], 4, [SNOW_BLUE], (x * math.cos(t), y, 0.12))
    m.tube(arc([(0.1, 3.9, -0.05), (-0.45, 2.4, -0.2), (-0.8, 0.05, -0.3)], 3), 0.014, 3, [(0.12, 0.14, 0.2)])
    return m


def shore(i):
    """Unregelmaessiger Umriss, gemeinsam fuer Wasser und Rand."""
    w = i * math.tau / 18
    return 1 + 0.13 * math.sin(2 * w + 0.7) + 0.09 * math.sin(3 * w + 2.0)


def puddle():
    """Flache Wasserflaeche, wird mit dem Meer-Material gezeichnet."""
    m = Model("puddle", 61)
    outline = [(1.15 * shore(i) * math.sin(i * math.tau / 18), 0.0, 0.85 * shore(i) * math.cos(i * math.tau / 18)) for i in range(18)]
    for i in range(18):
        m.face([(0, 0, 0), outline[i], outline[(i + 1) % 18]], (0.07, 0.45, 0.55), 0)
    return m


def puddle_rim():
    """Nasser Rand mit Kieseln um eine Pfuetze."""
    m = Model("puddleRim", 62)
    inner, outer = [], []
    for i in range(18):
        f = shore(i)
        s, c = math.sin(i * math.tau / 18), math.cos(i * math.tau / 18)
        inner.append((f * 1.08 * s, 0.035, f * 0.79 * c))
        outer.append((f * 1.42 * s, -0.09, f * 1.1 * c))
    for i in range(18):
        j = (i + 1) % 18
        m.face([inner[i], inner[j], outer[j], outer[i]], (0.13, 0.30, 0.31), 0.1)
    for i in range(9):
        w = i * 0.7 + 0.3
        s = m.rng.uniform(0.06, 0.13)
        m.blob((1.38 * math.sin(w), 0.02, 1.03 * math.cos(w)), (s, s * 0.6, s), (0.28, 0.36, 0.44), 0.15, (0.42, 0.52, 0.58), 0)
    return m


def fern_reed():
    """Schilf mit Rohrkolben."""
    m = Model("fernReed", 63)
    dark, light = (0.12, 0.36, 0.30), (0.42, 0.62, 0.32)
    for i in range(13):
        w, r = i * 2.4, 0.09 * math.sqrt(i)
        m.leaf((r * math.sin(w), -0.1, r * math.cos(w)), w + 0.4, m.rng.uniform(1.25, 1.45), m.rng.uniform(1.1, 1.8), 0.045, (dark, light), 0.12, 4)
    for i in range(5):
        w, r, h = i * 1.9 + 0.8, 0.08 + 0.05 * i, 1.35 + 0.2 * (i % 3)
        x, z = r * math.sin(w), r * math.cos(w)
        m.tube([(x, -0.1, z), (x * 1.2, h, z * 1.2)], 0.014, 4, [light])
        m.lathe([(0.018, 0), (0.05, 0.03), (0.05, 0.26), (0.018, 0.3), (0.006, 0.44)], 6, [(0.42, 0.24, 0.17), (0.36, 0.20, 0.15), (0.42, 0.24, 0.17), light], (x * 1.2, h, z * 1.2))
    return m


def pipe_fall():
    """Altes Kuehlrohr im Fels, aus dem Wasser stuerzt. Muendung bei (0, 2,05, 0,75), Becken bei z = 1,15."""
    m = Model("pipeFall", 64)
    stone, wet = (0.24, 0.32, 0.41), (0.17, 0.40, 0.40)
    m.blob((-0.1, 0.75, -0.85), (1.45, 1.35, 0.85), stone, 0.14, (0.25, 0.48, 0.36), 1, -0.2)
    m.blob((0.95, 0.35, -0.3), (0.65, 0.65, 0.6), stone, 0.15, wet, 1, -0.2)
    m.blob((-1.1, 0.3, -0.2), (0.6, 0.55, 0.55), stone, 0.15, wet, 1, -0.2)
    m.tube([(0, 2.25, -1.4), (0, 2.25, 0.6)], 0.42, 12, [NAVY_LIGHT], 0.07, False)
    m.tube([(0, 2.25, -0.2), (0, 2.25, 0.62)], 0.35, 12, [(0.06, 0.13, 0.18)], 0.03)
    for z in (-0.75, -0.05, 0.6):
        m.torus((0, 2.25, z), 0.43, 0.075, COPPER, 12, (0, 0, 1))
    m.box((0.36, 2.68, 0.25), (0.26, 0.2, 0.32), NAVY)
    m.box((0.36, 2.71, 0.42), (0.12, 0.08, 0.02), GLOW, vary=0)
    for i in range(11):
        w = -1.9 + i * 0.38
        s = m.rng.uniform(0.17, 0.3)
        m.blob((1.05 * math.sin(w), 0.02, 1.15 + 0.72 * math.cos(w)), (s, s * 0.75, s), stone, 0.16, wet, 0, -0.15)
    return m


def fall_stream():
    """Wasserstrahl zum Kuehlrohr, wird im Spiel leicht bewegt."""
    m = Model("fallStream", 65)
    water, foam = (0.30, 0.68, 0.80), (0.74, 0.93, 0.97)
    path = [(0, 2.06, 0.45), (0, 2.02, 0.78), (0, 1.7, 1.0), (0, 1.0, 1.13), (0, 0.06, 1.2)]
    widths = [0.27, 0.27, 0.22, 0.2, 0.3]
    for k in range(4):
        a, b = path[k], path[k + 1]
        for i in range(4):
            u, v = -1 + i * 0.5, -0.5 + i * 0.5
            bend = lambda q: 0.09 * (1 - q * q)
            m.face([(u * widths[k], a[1], a[2] + bend(u)), (v * widths[k], a[1], a[2] + bend(v)),
                    (v * widths[k + 1], b[1], b[2] + bend(v)), (u * widths[k + 1], b[1], b[2] + bend(u))],
                   foam if (i + k) % 3 == 0 else water, 0.05)  # fmt: skip
    return m


def tumbleweed():
    """Steppenlaeufer: verflochtene Zweige um einen lockeren Kern. Ursprung in der Mitte, Radius 0,5 m."""
    m = Model("tumbleweed", 71)
    tones = [(0.72, 0.52, 0.29), (0.56, 0.38, 0.22), (0.82, 0.64, 0.38)]
    for i in range(15):
        axis = unit(tuple(m.rng.uniform(-1, 1) for _ in range(3)))
        side = unit(cross(axis, (0.3, 1, 0.2)))
        up = cross(side, axis)
        start, sweep, r0 = m.rng.uniform(0, 6.28), m.rng.uniform(2.6, 4.6), m.rng.uniform(0.27, 0.43)
        path = []
        for k in range(9):
            w = start + sweep * k / 8
            r = r0 * (0.75 + 0.35 * math.sin(k * 0.8 + i))
            path.append(tuple(r * (math.cos(w) * side[c] + math.sin(w) * up[c]) + axis[c] * 0.16 * math.sin(k + i) for c in range(3)))
        m.tube(path, [0.032 - 0.002 * k for k in range(9)], 3, [tones[i % 3]], 0.1, False)
        for k in (2, 4, 6, 8):
            p = path[k]
            d = unit(p)
            m.tube([p, tuple(p[c] + d[c] * 0.12 + axis[c] * 0.05 for c in range(3))], [0.012, 0.003], 3, [tones[(i + 1) % 3]], 0.1, False)
    return m


def bones():
    """Halb verwehtes Gerippe."""
    m = Model("bones", 72)
    spine = arc([(0, 0.2, -1.6), (0, 0.72, -0.8), (0, 0.8, 0.1), (0, 0.42, 1.0)], 4)
    m.tube(spine, 0.06, 6, [BONE_DARK])
    for p in spine[1:]:
        m.blob((p[0], p[1] + 0.05, p[2]), (0.1, 0.12, 0.07), BONE, 0.1, None, 0)
    for i, k in enumerate(range(3, 11)):
        p, size = spine[k], 0.55 + 0.3 * math.sin(i * 0.45)
        for s in (-1, 1):
            if (i, s) in ((2, 1), (6, -1)):
                continue
            rib = [p, (s * size * 0.75, p[1] + 0.02, p[2] + 0.05), (s * size, p[1] * 0.45, p[2] + 0.12), (s * size * 0.72, -0.1, p[2] + 0.2)]
            m.tube(arc(rib, 3), [0.068, 0.072, 0.072, 0.07, 0.066, 0.06, 0.055, 0.05, 0.045, 0.04], 5, [BONE])
    m.blob((0.12, 0.2, 1.75), (0.3, 0.25, 0.4), BONE, 0.08, None, 1)
    m.blob((0.14, 0.1, 2.15), (0.19, 0.14, 0.3), BONE, 0.08, None, 1)
    for s in (-1, 1):
        m.blob((0.12 + s * 0.2, 0.27, 1.9), (0.075, 0.09, 0.09), (0.20, 0.15, 0.16), 0.05, None, 0)
        m.tube(arc([(0.12 + s * 0.2, 0.36, 1.55), (0.12 + s * 0.48, 0.5, 1.4), (0.12 + s * 0.58, 0.8, 1.55)], 3), [0.07, 0.065, 0.06, 0.05, 0.04, 0.025, 0.008], 5, [BONE_DARK])
    return m


def solar_wreck():
    """Umgestuerzter Solarfluegel einer alten Sonde, halb im Sand."""
    m = Model("solarWreck", 73)
    cell, cell2 = (0.09, 0.17, 0.36), (0.13, 0.26, 0.47)
    m.lathe([(0.62, -0.2), (0.72, 0.15), (0.66, 0.6), (0.4, 0.92), (0.16, 1.0)], 10, [NAVY_LIGHT, CREAM, CREAM, COPPER], (-1.0, 0, 0))
    m.torus((-1.0, 0.2, 0), 0.71, 0.06, COPPER, 12)
    m.box((-1.0, 0.45, 0.66), (0.3, 0.17, 0.08), NAVY)
    m.box((-1.0, 0.45, 0.705), (0.2, 0.07, 0.02), GLOW, vary=0)
    m.tube([(-0.95, 0.9, 0), (-0.8, 1.45, -0.1), (-0.55, 1.75, -0.12)], 0.025, 4, [COPPER_DARK])
    m.blob((-0.53, 1.79, -0.12), (0.075, 0.075, 0.075), (0.80, 0.30, 0.20), 0, None, 0)
    m.tube([(-0.5, 0.5, 0), (0.35, 0.62, 0)], 0.055, 6, [COPPER])
    slope = 0.27

    def at(u, v, lift):
        # u entlang des Fluegels, v quer dazu
        return (0.35 + u * math.cos(slope), 0.62 - u * math.sin(slope) + v * 0.42 + lift, v * 0.9)

    m.face([at(-0.06, -0.86, -0.03), at(2.66, -0.86, -0.03), at(2.66, 0.86, -0.03), at(-0.06, 0.86, -0.03)], COPPER_DARK, 0)
    for i in range(5):
        for j in range(3):
            if (i, j) in ((3, 2), (4, 0)):
                continue
            a, b = i * 0.52 + 0.02, -0.8 + j * 0.54
            m.face([at(a, b, 0.01), at(a + 0.47, b, 0.01), at(a + 0.47, b + 0.49, 0.01), at(a, b + 0.49, 0.01)], cell if (i + j) % 2 else cell2, 0.1)
    for v in (-0.88, 0.88):
        m.tube([at(-0.08, v, 0), at(2.68, v, 0)], 0.04, 4, [COPPER])
    m.box((1.8, 0.05, 1.35), (0.5, 0.03, 0.44), cell2, 0.6)
    m.blob((1.9, -0.05, 0.1), (1.3, 0.26, 1.1), (0.78, 0.53, 0.31), 0.1, (0.86, 0.61, 0.36), 1, -0.1)
    return m


FIREFLY_TINT = 120 / 255  # Alpha 120: Der Shader multipliziert mit _PackTint, die Leuchtfarbe setzt das Spiel


def firefly():
    """Gluehwuermchen: weisse Leuchtkugel mit Strahlenkranz, Drehpunkt Mitte. Kugel 4 cm, Kranz 10 cm breit."""
    m = Model("firefly")
    m.alpha = FIREFLY_TINT
    white, tip = (1.0, 1.0, 1.0), (0.62, 0.62, 0.62)
    at = lambda r, h, w: (r * math.sin(w) * math.cos(h), r * math.sin(h), r * math.cos(w) * math.cos(h))
    top, low = (0, 0.02, 0), (0, -0.02, 0)
    bands = [[at(0.02, math.pi * (j / 6 - 0.5), math.tau * i / 10) for i in range(10)] for j in range(1, 6)]
    m.rings(bands, [white], 0, False)
    for i in range(10):
        m.face([bands[0][i], bands[0][(i + 1) % 10], low], white, 0)
        m.face([bands[-1][i], bands[-1][(i + 1) % 10], top], white, 0)
    # Strahlen als schmale dreiseitige Spitzen, lang und kurz im Wechsel, mit Abstand zur Kugel, von jeder Seite sichtbar
    rays = [(k * math.tau / 8, 0.0, 0.050 if k % 2 == 0 else 0.038) for k in range(8)]
    rays += [((k + 0.5) * math.tau / 4, s * 0.80, 0.044) for k in range(4) for s in (-1, 1)] + [(0, s * math.pi / 2, 0.050) for s in (-1, 1)]
    for w, h, far in rays:
        out = at(1, h, w)
        side = (math.cos(w), 0, -math.sin(w))
        up = tuple(out[(c + 1) % 3] * side[(c + 2) % 3] - out[(c + 2) % 3] * side[(c + 1) % 3] for c in range(3))
        foot = [tuple(out[c] * 0.0245 + 0.0021 * (side[c] * math.cos(q) + up[c] * math.sin(q)) for c in range(3)) for q in (0, math.tau / 3, 2 * math.tau / 3)]
        end = tuple(v * far for v in out)
        for k in range(3):
            m.face([foot[k], foot[(k + 1) % 3], end], [white, white, tip], 0)
    return m


BUILDERS = [rock, ice, spire, cactus, lamp, crate, fern_vine, branch_pile, fern_glow, leaf_pile, fern_maple, log_stack,
            mushrooms, snow_drift, icicles, signal_mast, puddle, puddle_rim, fern_reed, pipe_fall, fall_stream,
            tumbleweed, bones, solar_wreck, firefly]  # fmt: skip

if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--out", required=True)
    options = parser.parse_args(sys.argv[sys.argv.index("--") + 1 :])
    objects = [build().build() for build in BUILDERS]
    for o in objects:
        low, high = [min(v.co[c] for v in o.data.vertices) for c in (0, 2, 1)], [max(v.co[c] for v in o.data.vertices) for c in (0, 2, 1)]
        print("  %-12s min (%.2f %.2f %.2f) max (%.2f %.2f %.2f)" % (o.name, *low, *high))
    lumen.save(options.out, objects)
