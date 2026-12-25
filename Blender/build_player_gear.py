"""Baut das Rueckengeraet der Spielfigur und schreibt Unity/Assets/Resources/PlayerModels.bytes.

blender --background --factory-startup --python-exit-code 3 --python Blender/build_player_gear.py

Alle Masse stehen in Spielkoordinaten (x rechts, y oben, z vorne, Meter) relativ zur Huefte der Figur.
Feste Vorgaben aus dem Spiel:
  - Mitte der HP-Kugel (0, .432, -.466), Radius .100. Der Shader erkennt die Linse an der Farbe LENS;
    keine andere Flaeche darf aehnlich tuerkis sein.
  - harness0 gehoert zur normalen Kleidung, harness1 zum Schneeanzug.
  - Bewegliche Teile heissen newGear...; der Vorsatz "new" waehlt im Spiel das ungetoente Material.
Die Schultergurte stammen aus den alten Modellen in Lumen.bytes, weil sie genau am Koerper anliegen.
"""
import math
import os
import struct
import sys

import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.append(HERE)
import lumen  # noqa: E402

RESOURCES = os.path.join(HERE, "..", "Unity", "Assets", "Resources")

LENS = (9, 219, 250)
ENAMEL = (30, 104, 112)
ENAMEL_DARK = (18, 64, 76)
CREAM = (226, 204, 164)
COPPER = (205, 104, 52)
COPPER_DARK = (134, 62, 36)
BRASS = (232, 168, 62)
BRASS_DARK = (158, 104, 38)
IRON = (40, 42, 54)
SOOT = (20, 21, 28)
LEATHER = (112, 62, 38)
FELT = (206, 190, 168)


class Shape:
    """Sammelt Punkte, Farben und Flaechen eines Modells."""

    def __init__(self, name):
        self.name, self.points, self.colors, self.faces = name, [], [], []

    def add(self, points, faces, color):
        base = len(self.points)
        self.points += points
        self.colors += [color] * len(points)
        self.faces += [tuple(base + i for i in f) for f in faces]

    def rings(self, rings, color, caps=True):
        """Verbindet gleich lange Punktringe zu einer Huelle."""
        n = len(rings[0])
        points = [p for ring in rings for p in ring]
        faces = [
            (r * n + i, r * n + (i + 1) % n, (r + 1) * n + (i + 1) % n, (r + 1) * n + i)
            for r in range(len(rings) - 1)
            for i in range(n)
        ]
        if caps:
            faces += [tuple(range(n)), tuple(range((len(rings) - 1) * n, len(rings) * n))]
        self.add(points, faces, color)

    def lathe(self, centre, axis, profile, color, sides=16, caps=True):
        """Drehkoerper. profile = [(Abstand entlang der Achse, Radius), ...]"""
        ax, u, v = frame(axis)
        rings = []
        for along, radius in profile:
            ring = []
            for i in range(sides):
                t = math.tau * i / sides
                ring.append(
                    tuple(
                        centre[k] + ax[k] * along + radius * (u[k] * math.cos(t) + v[k] * math.sin(t))
                        for k in range(3)
                    )
                )
            rings.append(ring)
        self.rings(rings, color, caps)

    def tube(self, path, radius, color, sides=8):
        """Rohr entlang eines Pfads."""
        rings = []
        for i, p in enumerate(path):
            a, b = path[max(0, i - 1)], path[min(len(path) - 1, i + 1)]
            _, u, v = frame([b[k] - a[k] for k in range(3)])
            rings.append(
                [
                    tuple(
                        p[k]
                        + radius * (u[k] * math.cos(math.tau * j / sides) + v[k] * math.sin(math.tau * j / sides))
                        for k in range(3)
                    )
                    for j in range(sides)
                ]
            )
        self.rings(rings, color)

    def torus(self, centre, axis, radius, thick, color, sides=32, ring=8):
        ax, u, v = frame(axis)
        points, faces = [], []
        for i in range(sides):
            t = math.tau * i / sides
            out = [u[k] * math.cos(t) + v[k] * math.sin(t) for k in range(3)]
            for j in range(ring):
                q = math.tau * j / ring
                points.append(
                    tuple(
                        centre[k] + out[k] * (radius + thick * math.cos(q)) + ax[k] * thick * math.sin(q)
                        for k in range(3)
                    )
                )
                faces.append(
                    (
                        i * ring + j,
                        i * ring + (j + 1) % ring,
                        (i + 1) % sides * ring + (j + 1) % ring,
                        (i + 1) % sides * ring + j,
                    )
                )
        self.add(points, faces, color)

    def slab(self, centre, size, corner, bevel, color):
        """Platte mit runden Ecken in der xy-Ebene und gebrochenen Kanten vorn und hinten."""
        hx, hy, hz = (s / 2 for s in size)

        def outline(inset, z):
            ring = []
            r = max(corner - inset, 0.002)
            for sx, sy, start in ((1, 1, 0), (-1, 1, 1), (-1, -1, 2), (1, -1, 3)):
                for step in range(5):
                    t = (start + step / 4) * math.pi / 2
                    ring.append(
                        (
                            centre[0] + sx * (hx - inset - r) + r * math.cos(t),
                            centre[1] + sy * (hy - inset - r) + r * math.sin(t),
                            centre[2] + z,
                        )
                    )
            return ring

        self.rings(
            [outline(bevel, -hz), outline(0, -hz + bevel), outline(0, hz - bevel), outline(bevel, hz)], color
        )

    def bolt(self, x, y, z, radius=0.0075, color=BRASS_DARK):
        self.lathe((x, y, z), (0, 0, -1), [(-0.006, radius), (0.003, radius), (0.006, radius * 0.6)], color, 6)

    def build(self):
        mesh = bpy.data.meshes.new(self.name)
        mesh.from_pydata([(x, z, y) for x, y, z in self.points], [], self.faces)
        pigment = mesh.color_attributes.new("Pigment", "FLOAT_COLOR", "POINT")
        for slot, color in zip(pigment.data, self.colors):
            alpha = color[3] / 255 if len(color) > 3 else 1
            slot.color = (color[0] / 255, color[1] / 255, color[2] / 255, alpha)
        obj = bpy.data.objects.new(self.name, mesh)
        bpy.context.scene.collection.objects.link(obj)
        return obj


def frame(axis):
    length = math.sqrt(sum(a * a for a in axis))
    ax = [a / length for a in axis]
    side = (0, 1, 0) if abs(ax[1]) < 0.8 else (1, 0, 0)
    u = [ax[1] * side[2] - ax[2] * side[1], ax[2] * side[0] - ax[0] * side[2], ax[0] * side[1] - ax[1] * side[0]]
    length = math.sqrt(sum(a * a for a in u))
    u = [a / length for a in u]
    v = [ax[1] * u[2] - ax[2] * u[1], ax[2] * u[0] - ax[0] * u[2], ax[0] * u[1] - ax[1] * u[0]]
    return ax, u, v


def arc(a, b, c, steps=8):
    """Quadratische Kurve von a nach c mit Zugpunkt b."""
    return [
        tuple((1 - t) ** 2 * a[k] + 2 * t * (1 - t) * b[k] + t * t * c[k] for k in range(3))
        for t in (i / steps for i in range(steps + 1))
    ]


def old_straps(name):
    """Holt die Schultergurte aus Lumen.bytes: alle Einzelteile, die bis vor den Ruecken reichen."""
    data = open(os.path.join(RESOURCES, "Lumen.bytes"), "rb").read()
    (count,), o = struct.unpack_from("<i", data, 0), 4
    for _ in range(count):
        n, m = struct.unpack_from("<ii", data, o + 16)
        found = data[o : o + 16].rstrip(b"\0").decode("ascii")
        p = o + 24
        o = p + 16 * n + 4 * m
        if found != name:
            continue
        points = [struct.unpack_from("<3f", data, p + 16 * i) for i in range(n)]
        tris = struct.unpack_from("<%di" % m, data, p + 16 * n)
        weld, parent = {}, list(range(n))

        def root(i):
            while parent[i] != i:
                parent[i] = parent[parent[i]]
                i = parent[i]
            return i

        for i, q in enumerate(points):
            key = tuple(round(c, 4) for c in q)
            parent[root(i)] = root(weld.setdefault(key, i))
        for i in range(0, m, 3):
            parent[root(tris[i])] = root(tris[i + 1])
            parent[root(tris[i])] = root(tris[i + 2])
        front = {root(i) for i, q in enumerate(points) if q[2] > 0.05}
        keep = [i for i in range(n) if root(i) in front]
        index = {i: k for k, i in enumerate(keep)}
        faces = [
            tuple(index[t] for t in tris[i : i + 3]) for i in range(0, m, 3) if tris[i] in index
        ]
        print(name, "Gurte:", len(keep), "Punkte,", len(faces), "Dreiecke")
        return [points[i] for i in keep], faces
    raise RuntimeError(name + " fehlt in Lumen.bytes")


def harness(name, winter):
    s = Shape(name)
    points, faces = old_straps(name)
    s.add(points, faces, LEATHER)
    w = 1.07 if winter else 1.0
    front = -0.20 if winter else -0.165  # Rueckenflaeche der Kleidung

    # Traggestell und Gehaeuse
    s.slab((0, 0.375, front - 0.02), (0.31 * w, 0.46, 0.05), 0.05, 0.010, IRON)
    s.slab((0, 0.385, -0.315), (0.255 * w, 0.44, 0.23), 0.055, 0.022, ENAMEL)
    # Kupferne Spannbaender
    for y in (0.205, 0.572):
        s.slab((0, y, -0.315), (0.268 * w, 0.030, 0.243), 0.012, 0.005, COPPER)
    # Helle Emailleplatte als ruhiger Hintergrund der Anzeige
    s.slab((0, 0.425, -0.428), (0.222 * w, 0.262, 0.026), 0.045, 0.008, CREAM)
    for x in (-0.092 * w, 0.092 * w):
        for y in (0.315, 0.538):
            s.bolt(x, y, -0.441)

    # HP-Kugel mit Messingring
    s.lathe((0, 0.432, -0.436), (0, 0, -1), [(0, 0.124), (0.016, 0.124), (0.024, 0.116)], COPPER_DARK, 32)
    s.torus((0, 0.432, -0.462), (0, 0, 1), 0.108, 0.0125, BRASS, 40, 8)
    dome = [(-0.004, 0.1005)] + [
        (0.040 * math.sin(t), 0.0985 * math.cos(t)) for t in (i / 8 * math.pi / 2 for i in range(8))
    ]
    s.lathe((0, 0.432, -0.458), (0, 0, -1), dome + [(0.0405, 0.004)], LENS, 40)
    for i in range(8):
        t = math.tau * (i + 0.5) / 8
        s.bolt(0.108 * math.cos(t), 0.432 + 0.108 * math.sin(t), -0.472, 0.0065, COPPER_DARK)

    # Lueftungsschlitze unter der Anzeige
    s.slab((0, 0.248, -0.430), (0.176 * w, 0.066, 0.020), 0.014, 0.005, SOOT)
    for i in range(4):
        y = 0.226 + i * 0.0148
        s.slab((0, y, -0.443), (0.156 * w, 0.0062, 0.014), 0.003, 0.0015, COPPER)

    # Seitliche Drucktanks mit Kappen und Rohren zur Anzeige
    for side in (-1, 1):
        x, z = side * 0.158 * w, -0.30
        color = COPPER if not winter else FELT
        s.lathe(
            (x, 0.215, z),
            (0, 1, 0),
            [(-0.040, 0.012), (-0.030, 0.034), (-0.008, 0.047), (0.28, 0.047), (0.302, 0.034), (0.312, 0.012)],
            COPPER,
            14,
        )
        for y in (0.232, 0.468):
            s.torus((x, y, z), (0, 1, 0), 0.047, 0.0065, BRASS, 14, 6)
        if winter:  # Filzwickel gegen Einfrieren
            for i in range(5):
                s.lathe((x, 0.262 + i * 0.037, z), (0, 1, 0), [(0, 0.050), (0.008, 0.056), (0.026, 0.056), (0.034, 0.050)], color, 12)
        s.tube(
            arc((x, 0.522, z), (x, 0.60, z - 0.02), (side * 0.10 * w, 0.585, -0.40), 6)
            + arc((side * 0.10 * w, 0.585, -0.40), (side * 0.085 * w, 0.58, -0.452), (side * 0.066, 0.520, -0.458), 5)[1:],
            0.0105,
            BRASS,
        )
        s.lathe((side * 0.066, 0.524, -0.458), (0, -1, 0), [(-0.006, 0.016), (0.012, 0.016)], COPPER_DARK, 8)
        s.tube(
            arc((x, 0.19, z), (x, 0.14, z - 0.02), (side * 0.06, 0.150, -0.37), 7), 0.009, COPPER_DARK
        )

    # Kopfstueck: Druckdom, Antennenfuss, Auspuff
    s.lathe((0, 0.592, -0.315), (0, 1, 0), [(0, 0.082), (0.012, 0.082), (0.030, 0.066), (0.042, 0.036), (0.046, 0.006)], CREAM, 20)
    s.torus((0, 0.600, -0.315), (0, 1, 0), 0.083, 0.008, BRASS, 24, 6)
    s.lathe((0.092 * w, 0.575, -0.36), (0, 1, 0), [(0, 0.024), (0.026, 0.024), (0.034, 0.015), (0.050, 0.013)], IRON, 10)
    s.lathe((-0.092 * w, 0.575, -0.36), (0, 1, 0), [(0, 0.022), (0.050, 0.022), (0.058, 0.029), (0.066, 0.029)], IRON, 10)
    # Fassungen der beiden Meldelampen
    for side in (-1, 1):
        s.lathe((side * 0.094 * w, 0.288, -0.436), (0, 0, -1), [(0, 0.019), (0.010, 0.019), (0.013, 0.013)], BRASS_DARK, 10)
    # Unterer Ablass
    s.lathe((0, 0.172, -0.33), (0, -1, 0), [(0, 0.045), (0.018, 0.045), (0.030, 0.026), (0.050, 0.024)], COPPER_DARK, 12)
    s.torus((0, 0.128, -0.33), (0, 1, 0), 0.026, 0.007, BRASS, 12, 6)
    return s


def mast():
    """Antenne, Drehpunkt am Fuss."""
    s = Shape("newGearMast")
    s.tube([(0, 0, 0), (0, 0.09, 0)], 0.0085, BRASS_DARK, 8)
    s.tube([(0, 0.08, 0), (0, 0.27, 0)], 0.0050, BRASS, 6)
    for y, r in ((0.115, 0.030), (0.150, 0.023), (0.182, 0.016)):
        s.torus((0, y, 0), (0, 1, 0), r, 0.0042, COPPER, 14, 5)
        s.tube([(-r, y, 0), (r, y, 0)], 0.0028, BRASS_DARK, 4)
    s.lathe((0, 0.262, 0), (0, 1, 0), [(0, 0.004), (0.006, 0.014), (0.015, 0.018), (0.024, 0.014), (0.030, 0.004)], (232, 74, 40), 10)
    return s


def valve():
    """Handrad, dreht sich um z."""
    s = Shape("newGearValve")
    s.torus((0, 0, 0), (0, 0, 1), 0.036, 0.0070, (206, 58, 38), 20, 7)
    for i in range(4):
        t = math.pi / 4 * (2 * i + 1)
        s.tube([(0, 0, 0), (0.034 * math.cos(t), 0.034 * math.sin(t), 0)], 0.0048, (166, 42, 30), 5)
    s.lathe((0, 0, 0.026), (0, 0, -1), [(0, 0.010), (0.026, 0.010), (0.036, 0.013), (0.042, 0.006)], BRASS, 10)
    return s


def flap():
    """Deckel des Auspuffs, Scharnier an der Vorderkante."""
    s = Shape("newGearFlap")
    s.lathe((0, 0, -0.029), (0, 1, 0), [(0, 0.031), (0.007, 0.031), (0.012, 0.022)], COPPER, 12)
    s.tube([(-0.016, 0.003, 0.002), (0.016, 0.003, 0.002)], 0.006, BRASS_DARK, 6)
    return s


def lamp(name, color):
    s = Shape(name)
    s.lathe((0, 0, 0), (0, 0, -1), [(-0.002, 0.0145), (0.006, 0.0135), (0.012, 0.008), (0.015, 0.002)], color, 10)
    return s


shapes = [harness("harness0", False), harness("harness1", True), mast(), valve(), flap()]
shapes += [
    lamp("newGearLampOff", (86, 62, 48)),
    lamp("newGearLampRed", (255, 62, 34)),
    lamp("newGearLampGrn", (150, 255, 120)),
    lamp("newGearLampAmb", (255, 224, 90)),
]
lumen.save(os.path.join(RESOURCES, "PlayerModels.bytes"), [s.build() for s in shapes])

import split_boots

split_boots.split()  # Stiefel als eigene Modelle anhaengen
