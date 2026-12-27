"""Baut Questausruestung und Stammroute und schreibt Unity/Assets/Resources/QuestModels.bytes.

blender --background --factory-startup --python-exit-code 3 --python Blender/build_quest_gear.py

Alle Masse in Spielkoordinaten (x rechts, y oben, z vorne, Meter). Der Vorsatz "kit" waehlt im Spiel das
Standardmaterial, "kitGlow" das Material mit Aufhelllicht, siehe QuestMaterial in Player/Fernlicht.SnowGlove.cs.
Feste Vorgaben aus dem Spiel:
  - kitGlove sitzt wie newfore am Ellbogen, der Unterarm zeigt nach -y, die Handflaeche nach +z.
  - kitBootLow und kitBootTop umschliessen einen Fuss mit den Massen REF (Drehpunkt Knoechel). Das Spiel streckt sie auf
    jeden Fuss.
  - kitSpring reicht von y = 0 (Sohle) bis -1, das Spiel staucht ihn auf die Federhoehe.
  - kitTrunk und kitPerch haben ihren Ursprung auf der Standflaeche. Die Hindernisse dazu stehen in
    World/Fernlicht.RodRoute.cs.
  - kitChair, kitTable und kitIglooRoom stehen im Iglu, siehe World/Fernlicht.IglooVisit.cs. kitBoulder hat den
    Halbmesser 1, die Groesse legt Creatures/Fernlicht.BoulderRescue.cs fest.
"""
import math
import os
import random
import sys

import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.append(HERE)
import lumen  # noqa: E402

RESOURCES = os.path.join(HERE, "..", "Unity", "Assets", "Resources")

WHITE = (238, 243, 250)
CLOUD = (212, 224, 240)
BLUE = (58, 118, 214)
DEEP = (32, 66, 146)
ICE = (168, 208, 246)
SNOW = (166, 190, 224)
SHADE = (70, 128, 206)
PURPLE = (150, 74, 236)
VIOLET = (98, 44, 172)
LILAC = (206, 160, 255)
CHROME = (186, 196, 212)
DARK = (44, 46, 60)

TAU = math.tau


def frame(axis):
    length = math.sqrt(sum(a * a for a in axis))
    ax = [a / length for a in axis]
    side = (0, 1, 0) if abs(ax[1]) < 0.8 else (1, 0, 0)
    u = [ax[1] * side[2] - ax[2] * side[1], ax[2] * side[0] - ax[0] * side[2], ax[0] * side[1] - ax[1] * side[0]]
    length = math.sqrt(sum(a * a for a in u))
    u = [a / length for a in u]
    v = [ax[1] * u[2] - ax[2] * u[1], ax[2] * u[0] - ax[0] * u[2], ax[0] * u[1] - ax[1] * u[0]]
    return ax, u, v


class Shape:
    """Sammelt Punkte, Farben und Flaechen eines Modells."""

    def __init__(self, name):
        self.name, self.points, self.colors, self.faces = name, [], [], []

    def add(self, points, faces, color):
        base = len(self.points)
        self.points += points
        self.colors += color if isinstance(color, list) else [color] * len(points)
        self.faces += [tuple(base + i for i in f) for f in faces]

    def rings(self, rings, color, caps=(True, True)):
        """Verbindet gleich lange Punktringe. color darf eine Liste mit einer Farbe je Ring sein."""
        n = len(rings[0])
        points = [p for ring in rings for p in ring]
        faces = [
            (r * n + i, r * n + (i + 1) % n, (r + 1) * n + (i + 1) % n, (r + 1) * n + i)
            for r in range(len(rings) - 1)
            for i in range(n)
        ]
        if caps[0]:
            faces.append(tuple(range(n)))
        if caps[1]:
            faces.append(tuple(range((len(rings) - 1) * n, len(rings) * n)))
        colors = [c for c in color for _ in range(n)] if isinstance(color, list) else color
        self.add(points, faces, colors)

    def lathe(self, centre, axis, profile, color, sides=16, caps=(True, True)):
        ax, u, v = frame(axis)
        self.rings(
            [
                [
                    tuple(
                        centre[k] + ax[k] * along + radius * (u[k] * math.cos(t) + v[k] * math.sin(t)) for k in range(3)
                    )
                    for t in (TAU * i / sides for i in range(sides))
                ]
                for along, radius in profile
            ],
            color,
            caps,
        )

    def tube(self, path, radius, color, sides=8):
        """Rohr entlang eines Pfads. radius ist eine Zahl oder eine Liste je Punkt."""
        rings = []
        for i, p in enumerate(path):
            a, b = path[max(0, i - 1)], path[min(len(path) - 1, i + 1)]
            _, u, v = frame([b[k] - a[k] for k in range(3)])
            r = radius[i] if isinstance(radius, list) else radius
            rings.append(
                [
                    tuple(p[k] + r * (u[k] * math.cos(t) + v[k] * math.sin(t)) for k in range(3))
                    for t in (TAU * j / sides for j in range(sides))
                ]
            )
        self.rings(rings, color)

    def blob(self, centre, size, color, sides=12, steps=7):
        """Ellipsoid."""
        rings = []
        for s in range(steps + 1):
            t = math.pi * (0.04 + 0.92 * s / steps)
            r, y = math.sin(t), -math.cos(t)
            rings.append(
                [
                    (
                        centre[0] + size[0] * r * math.cos(TAU * i / sides),
                        centre[1] + size[1] * y,
                        centre[2] + size[2] * r * math.sin(TAU * i / sides),
                    )
                    for i in range(sides)
                ]
            )
        self.rings(rings, color)

    def torus(self, centre, axis, radius, thick, color, sides=24, ring=6):
        ax, u, v = frame(axis)
        rings = []
        for i in range(sides + 1):
            t = TAU * i / sides
            out = [u[k] * math.cos(t) + v[k] * math.sin(t) for k in range(3)]
            rings.append(
                [
                    tuple(
                        centre[k] + out[k] * (radius + thick * math.cos(q)) + ax[k] * thick * math.sin(q)
                        for k in range(3)
                    )
                    for q in (TAU * j / ring for j in range(ring))
                ]
            )
        self.rings(rings, color, (False, False))

    def build(self):
        mesh = bpy.data.meshes.new(self.name)
        mesh.from_pydata([(x, z, y) for x, y, z in self.points], [], self.faces)
        # Vorderseiten einheitlich nach aussen drehen, der Shader verlaesst sich darauf
        import bmesh

        bm = bmesh.new()
        bm.from_mesh(mesh)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bm.to_mesh(mesh)
        bm.free()
        pigment = mesh.color_attributes.new("Pigment", "FLOAT_COLOR", "POINT")
        for slot, color in zip(pigment.data, self.colors):
            slot.color = (color[0] / 255, color[1] / 255, color[2] / 255, 1)
        obj = bpy.data.objects.new(self.name, mesh)
        bpy.context.scene.collection.objects.link(obj)
        return obj


def tint(color, k):
    return tuple(max(0, min(255, round(c * k))) for c in color)


def oval(y, rx, rz, cx=0.0, cz=0.0, sides=16):
    return [(cx + rx * math.cos(TAU * i / sides), y, cz + rz * math.sin(TAU * i / sides)) for i in range(sides)]


# ---------------------------------------------------------------- Handschuh und Schneeball


def glove():
    """Rechter Handschuh, weit genug fuer die nackte Hand und den Aermel des Schneeanzugs."""
    s = Shape("kitGlove")
    # Stulpe mit blauem Bund
    s.rings(
        [
            oval(-0.150, 0.100, 0.098),
            oval(-0.158, 0.122, 0.119),
            oval(-0.196, 0.124, 0.121),
            oval(-0.204, 0.116, 0.113),
        ],
        BLUE,
    )
    s.rings([oval(-0.200, 0.115, 0.112), oval(-0.252, 0.108, 0.106), oval(-0.268, 0.098, 0.098)], WHITE)
    s.rings([oval(-0.262, 0.102, 0.101), oval(-0.268, 0.108, 0.107), oval(-0.282, 0.108, 0.107), oval(-0.288, 0.1, 0.1)], DEEP)
    # Handteller: flach auf der Oberseite (+z), gewoelbt auf dem Handruecken
    palm = []
    for y, w, back, front in (
        (-0.280, 0.086, -0.080, 0.088),
        (-0.305, 0.100, -0.088, 0.104),
        (-0.345, 0.106, -0.088, 0.108),
        (-0.385, 0.102, -0.080, 0.106),
        (-0.404, 0.092, -0.064, 0.098),
    ):
        palm.append(
            [
                (-w, y, 0.3 * front),
                (-w * 0.86, y, front * 0.92),
                (-w * 0.4, y, front),
                (w * 0.4, y, front),
                (w * 0.86, y, front * 0.92),
                (w, y, 0.3 * front),
                (w * 0.9, y, back * 0.6),
                (w * 0.45, y, back),
                (-w * 0.45, y, back),
                (-w * 0.9, y, back * 0.6),
            ]
        )
    s.rings(palm, WHITE)
    # Blaues Polster auf der Handflaeche
    pad = []
    for z, k in ((0.100, 1.0), (0.113, 0.94), (0.116, 0.8)):
        pad.append(
            [
                (0.066 * k * math.cos(TAU * i / 14), -0.342 + 0.046 * k * math.sin(TAU * i / 14), z)
                for i in range(14)
            ]
        )
    s.rings(pad, BLUE)
    # Vier Finger, leicht nach oben gebogen, als Schale unter dem Ball
    for x, length in ((-0.076, 0.086), (-0.026, 0.108), (0.026, 0.112), (0.076, 0.098)):
        path, radius = [], []
        for i in range(6):
            t = i / 5
            path.append((x * (1 + 0.12 * t), -0.392 - length * (t - 0.18 * t * t), 0.050 + 0.052 * t * t))
            radius.append(0.0285 * (1 - 0.16 * t) if i < 5 else 0.013)
        s.tube(path, radius, WHITE, 8)
        a = path[4]
        s.blob((a[0], a[1] - 0.008, a[2] + 0.004), (0.0265, 0.019, 0.0265), BLUE, 8, 4)
    # Daumen aussen: rechte Hand mit der Flaeche nach oben
    thumb = [(0.084, -0.300, 0.040), (0.122, -0.322, 0.058), (0.146, -0.352, 0.078), (0.154, -0.384, 0.100), (0.153, -0.400, 0.112)]
    s.tube(thumb, [0.036, 0.034, 0.031, 0.027, 0.012], WHITE, 8)
    s.blob((0.154, -0.386, 0.102), (0.0265, 0.021, 0.0265), BLUE, 8, 4)
    # Knoechelstreifen auf dem Handruecken
    for y in (-0.318, -0.352):
        s.tube([(-0.074, y, -0.072), (-0.03, y, -0.092), (0.03, y, -0.092), (0.074, y, -0.072)], 0.0105, BLUE, 6)
    return s


def snowball():
    """Schneeball mit Radius 1. Mulden und Eiskanten machen die Drehung sichtbar."""
    s = Shape("kitGlowBall")
    r = random.Random(7)
    bumps = [(r.uniform(-1, 1), r.uniform(-1, 1), r.uniform(-1, 1), r.uniform(0.05, 0.12)) for _ in range(12)]
    points, colors, faces = [], [], []
    sides, steps = 14, 9
    for i in range(steps + 1):
        t = math.pi * i / steps
        for j in range(sides):
            q = TAU * (j + 0.5 * (i % 2)) / sides
            d = (math.sin(t) * math.cos(q), math.cos(t), math.sin(t) * math.sin(q))
            size = 0.94 + r.uniform(-0.025, 0.025)
            for bx, by, bz, h in bumps:
                length = math.sqrt(bx * bx + by * by + bz * bz) or 1
                near = (d[0] * bx + d[1] * by + d[2] * bz) / length
                if near > 0.8:
                    size += h * (near - 0.8) * 5
            points.append(tuple(c * size for c in d))
            blue = max(0, math.sin(3 * q + 2.2 * t) * math.sin(2.6 * t)) ** 1.4
            # Dunkler angelegt als gewuenscht, das Aufhelllicht der kitGlow-Modelle kommt im Spiel dazu
            colors.append(tuple(round(SNOW[k] + (SHADE[k] - SNOW[k]) * blue) for k in range(3)))
    for i in range(steps):
        for j in range(sides):
            a, b = i * sides + j, i * sides + (j + 1) % sides
            c, d = a + sides, b + sides
            faces += [(a, b, c), (b, d, c)] if i % 2 else [(a, d, c), (a, b, d)]
    s.add(points, faces, colors)
    return s


# ---------------------------------------------------------------- Sprungstiefel

# Fuss, fuer den der Stiefel gebaut ist: halbe Breite, unten, oben, hinten, vorne
REF = (0.115, -0.080, 0.110, -0.135, 0.235)


def outline(half, back, front, y, sides=22, square=2.6):
    """Umriss einer Sohle: vorne breit, in der Mitte schmal, hinten rund."""
    middle, length = (front + back) / 2, (front - back) / 2
    ring = []
    for i in range(sides):
        t = TAU * i / sides
        c, q = math.cos(t), math.sin(t)
        x = math.copysign(abs(c) ** (2 / square), c)
        z = math.copysign(abs(q) ** (2 / square), q)
        ring.append((x * half * (0.93 + 0.07 * z), y, middle + z * length))
    return ring


def boot():
    """Schuh des Sprungstiefels bis zum Knoechel. Er folgt dem Fuss, der Schaft aus boot_top folgt dem Schienbein."""
    s = Shape("kitBootLow")
    # Dicke Sohle mit lila Daempfungsstreifen
    s.rings(
        [
            outline(0.128, -0.150, 0.250, -0.118),
            outline(0.140, -0.162, 0.264, -0.108),
            outline(0.142, -0.164, 0.266, -0.090),
        ],
        DARK,
    )
    s.rings(
        [
            outline(0.143, -0.165, 0.267, -0.092),
            outline(0.147, -0.169, 0.271, -0.086),
            outline(0.147, -0.169, 0.271, -0.068),
            outline(0.141, -0.163, 0.265, -0.062),
        ],
        PURPLE,
    )
    # Schuh: vorne niedrig, zum Schaft hin hoeher
    s.rings(
        [
            outline(0.137, -0.159, 0.261, -0.064),
            outline(0.140, -0.160, 0.262, -0.020),
            outline(0.137, -0.158, 0.254, 0.030),
            outline(0.130, -0.156, 0.228, 0.076),
            outline(0.122, -0.153, 0.184, 0.112),
            outline(0.121, -0.150, 0.146, 0.140),
        ],
        WHITE,
    )
    # Kappe und Ferse
    s.rings(
        [
            [(x, y, z) for x, y, z in outline(0.144, 0.120, 0.270, -0.060)],
            outline(0.146, 0.118, 0.271, -0.016),
            outline(0.140, 0.122, 0.262, 0.028),
            outline(0.110, 0.130, 0.240, 0.056),
        ],
        CLOUD,
    )
    s.rings([outline(0.090, -0.172, -0.060, -0.058), outline(0.094, -0.174, -0.056, 0.020), outline(0.070, -0.168, -0.070, 0.060)], VIOLET)
    # Dunkler Balg im Knoechel, damit beim Beugen keine Luecke entsteht
    s.blob((0, 0.090, -0.004), (0.117, 0.088, 0.136), DARK, 18, 8)
    s.rings(
        [oval(0.076, 0.134, 0.182, 0, 0.018, 20), oval(0.076, 0.140, 0.188, 0, 0.018, 20), oval(0.100, 0.140, 0.188, 0, 0.018, 20), oval(0.100, 0.134, 0.182, 0, 0.018, 20)],
        PURPLE,
        (False, False),
    )
    return s


def boot_top():
    """Schaft des Sprungstiefels, Drehpunkt Knoechel."""
    s = Shape("kitBootTop")
    s.rings(
        [
            oval(0.092, 0.112, 0.126, 0, 0.000, 20),
            oval(0.110, 0.126, 0.142, 0, 0.000, 20),
            oval(0.160, 0.128, 0.138, 0, -0.004, 20),
            oval(0.205, 0.132, 0.138, 0, -0.006, 20),
        ],
        WHITE,
        (False, False),
    )
    s.rings(
        [
            oval(0.196, 0.130, 0.136, 0, -0.006, 20),
            oval(0.200, 0.146, 0.152, 0, -0.006, 20),
            oval(0.222, 0.150, 0.156, 0, -0.006, 20),
            oval(0.238, 0.142, 0.148, 0, -0.006, 20),
            oval(0.236, 0.118, 0.124, 0, -0.006, 20),
            oval(0.200, 0.112, 0.118, 0, -0.006, 20),
        ],
        CLOUD,
        (False, False),
    )
    # Riemen und ein Ventil an der Aussenseite
    for y, z, wide, deep in ((0.150, 0.0, 0.130, 0.143),):
        s.rings(
            [oval(y - 0.012, wide, deep, 0, z, 20), oval(y - 0.012, wide + 0.006, deep + 0.006, 0, z, 20),
             oval(y + 0.012, wide + 0.006, deep + 0.006, 0, z, 20), oval(y + 0.012, wide, deep, 0, z, 20)],
            PURPLE,
            (False, False),
        )
    for side in (-1, 1):
        s.lathe((side * 0.134, 0.150, 0.0), (side, 0, 0), [(0, 0.022), (0.014, 0.022), (0.020, 0.013)], CHROME, 10)
    return s


def spring():
    """Gasfeder: verchromte Kolbenstange im weissen Zylinder, darum die Druckfeder. Je eine unter Ballen und Ferse."""
    s = Shape("kitSpring")
    for z, radius in ((0.150, 0.056), (-0.075, 0.052)):
        s.lathe((0, 0, z), (0, -1, 0), [(-0.02, 0.034), (0.52, 0.034), (0.56, 0.028)], WHITE, 12)
        s.lathe((0, 0, z), (0, -1, 0), [(0.44, 0.0355), (0.50, 0.0355)], PURPLE, 12)
        s.lathe((0, 0, z), (0, -1, 0), [(0.5, 0.018), (1.0, 0.018)], CHROME, 10)
        coils = 3.5
        path = [
            (radius * math.cos(TAU * coils * i / 46), -0.03 - 0.94 * i / 46, z + radius * math.sin(TAU * coils * i / 46))
            for i in range(47)
        ]
        # In y wird das Modell auf wenige Zentimeter gestaucht, der Draht ist deshalb hoch gebaut
        rings = []
        for i, p in enumerate(path):
            t = TAU * coils * i / 46
            out = (math.cos(t), math.sin(t))
            rings.append(
                [
                    (p[0] + a * out[0], p[1] + b, p[2] + a * out[1])
                    for a, b in ((0.009, 0), (0, 0.075), (-0.009, 0), (0, -0.075))
                ]
            )
        s.rings(rings, LILAC)
    return s


def plate():
    """Untere Platte der Gasfeder, Oberseite bei y = 0."""
    s = Shape("kitPlate")
    s.rings(
        [
            outline(0.120, -0.142, 0.240, 0.000),
            outline(0.134, -0.156, 0.256, -0.006),
            outline(0.134, -0.156, 0.256, -0.018),
        ],
        CHROME,
    )
    s.rings([outline(0.136, -0.158, 0.258, -0.017), outline(0.136, -0.158, 0.258, -0.030), outline(0.124, -0.146, 0.244, -0.036)], DARK)
    return s


# ---------------------------------------------------------------- Leuchteffekte


def glow_ring():
    """Flacher Ring mit Radius 1 fuer Stosswellen und Magnetpuls."""
    s = Shape("kitGlowRing")
    s.torus((0, 0, 0), (0, 1, 0), 0.93, 0.07, PURPLE, 32, 5)
    return s


def glow_disc(name, color, edge):
    """Kleiner Funke: Oktaeder."""
    s = Shape(name)
    points = [(1, 0, 0), (0, 0, 1), (-1, 0, 0), (0, 0, -1), (0, 1.25, 0), (0, -1.25, 0)]
    faces = [(i, (i + 1) % 4, 4) for i in range(4)] + [((i + 1) % 4, i, 5) for i in range(4)]
    s.add(points, faces, [edge] * 4 + [color] * 2)
    return s


# ---------------------------------------------------------------- Stammroute

BARK = (112, 70, 46)
BARK_LIGHT = (148, 98, 62)
WOOD = (226, 176, 112)
WOOD_DARK = (190, 134, 78)
MOSS = (176, 128, 40)
STONE = (134, 116, 104)
STONE_LIGHT = (170, 148, 128)
STONE_DARK = (98, 84, 82)


def trunk(index, tall):
    """Abgesaegter Baumstamm. y = 0 ist die Schnittflaeche, tall die Hoehe bis zum Boden."""
    s = Shape("kitTrunk%d" % index)
    r = random.Random(31 + index)
    sides = 18
    ridge = [r.uniform(-0.05, 0.05) + (0.05 if i % 3 == 0 else 0) for i in range(sides)]
    lean = (r.uniform(-0.12, 0.12), r.uniform(-0.12, 0.12))
    root = [max(0, math.sin(2.5 * TAU * i / sides + index)) for i in range(sides)]

    def ring(y, radius, flare=0.0, bump=1.0):
        out = []
        for i in range(sides):
            t = TAU * i / sides
            k = radius * (1 + ridge[i] * bump + r.uniform(-0.012, 0.012) * bump) + flare * (0.35 + 0.65 * root[i])
            out.append((k * math.cos(t) + lean[0] * y / tall, y, k * math.sin(t) + lean[1] * y / tall))
        return out

    rows = [(-0.02, 0.93, 0), (-0.10, 0.95, 0)]
    steps = 3 + 2 * index
    for i in range(1, steps + 1):
        rows.append((-0.1 - (tall - 0.9) * i / steps, 0.90 + 0.05 * i / steps, 0))
    rows += [(-tall + 0.35, 0.98, 0.16), (-tall - 0.05, 1.02, 0.55), (-tall - 1.5, 1.05, 1.0)]
    colors = [BARK_LIGHT] + [tint(BARK, r.uniform(0.86, 1.12)) for _ in rows[1:]]
    s.rings([ring(*row) for row in rows], colors, (False, True))
    # Schnittflaeche mit Jahresringen, am Rand Rinde
    top, shades = [], []
    for k, (radius, color) in enumerate(
        ((0.94, BARK_LIGHT), (0.86, WOOD_DARK), (0.85, WOOD), (0.62, WOOD), (0.61, WOOD_DARK), (0.58, WOOD), (0.36, WOOD), (0.35, WOOD_DARK), (0.32, WOOD), (0.08, WOOD_DARK))
    ):
        top.append([(radius * (1 + ridge[i] * 0.7) * math.cos(TAU * i / sides), 0.0 if k else -0.03, radius * (1 + ridge[i] * 0.7) * math.sin(TAU * i / sides)) for i in range(sides)])
        shades.append(color)
    s.rings(top, shades, (False, True))
    # Moos am Rand, Baumpilze an der Seite, ein Aststumpf
    for i in range(5):
        t = r.uniform(0, TAU)
        s.blob((0.9 * math.cos(t), -0.06, 0.9 * math.sin(t)), (0.2, 0.06, 0.16), tint(MOSS, r.uniform(0.85, 1.15)), 8, 4)
    for i in range(3 + index * 2):
        t, y = r.uniform(0, TAU), -0.6 - r.random() * (tall - 1.2)
        x, z = 0.95 * math.cos(t), 0.95 * math.sin(t)
        size = r.uniform(0.13, 0.24)
        s.lathe((x, y, z), (0, 1, 0), [(-0.05, size * 0.5), (0, size), (0.03, size * 0.92), (0.07, size * 0.4)], [WOOD_DARK, (222, 96, 44), (236, 122, 58), (244, 150, 84)], 10)
    t = r.uniform(0, TAU)
    y = -tall * 0.42
    s.tube(
        [(0.8 * math.cos(t), y, 0.8 * math.sin(t)), (1.15 * math.cos(t), y + 0.12, 1.15 * math.sin(t)), (1.36 * math.cos(t), y + 0.3, 1.36 * math.sin(t))],
        [0.2, 0.16, 0.13],
        BARK,
        8,
    )
    return s


def perch(tall):
    """Felsnadel, auf der die Angel steckt. y = 0 ist die Standflaeche."""
    s = Shape("kitPerch")
    r = random.Random(5)
    sides = 14
    wobble = [r.uniform(-0.09, 0.09) for _ in range(sides)]

    def ring(y, radius, rough=1.0):
        return [
            (
                radius * (1 + wobble[(i + int(y)) % sides] * rough + r.uniform(-0.03, 0.03) * rough) * math.cos(TAU * i / sides),
                y,
                radius * (1 + wobble[(i + int(y)) % sides] * rough + r.uniform(-0.03, 0.03) * rough) * math.sin(TAU * i / sides),
            )
            for i in range(sides)
        ]

    rows, colors, y, level = [ring(-0.02, 1.62, 0.5), ring(-0.35, 1.78, 0.7)], [STONE_LIGHT, STONE], -0.35, 0
    while y > -tall:
        step = r.uniform(0.9, 1.5)
        shelf = 1.36 + 0.75 * (min(1, -y / tall)) ** 1.6
        rows += [ring(y - step * 0.25, shelf), ring(y - step, shelf * 1.1)]
        colors += [STONE_DARK, [STONE, STONE_LIGHT, tint(STONE, 0.9)][level % 3]]
        y -= step
        level += 1
    rows.append(ring(-tall - 1.6, 2.7))
    colors.append(STONE_DARK)
    s.rings(rows, colors, (False, True))
    # Oberseite: Stein mit Herbstmoos
    s.rings([ring(-0.03, 1.60, 0.5), ring(0.0, 1.42, 0.4), ring(0.0, 0.7, 0.3), ring(0.0, 0.12, 0)], [STONE_LIGHT, MOSS, tint(MOSS, 1.1), STONE_LIGHT], (False, True))
    for i in range(7):
        t = r.uniform(0, TAU)
        s.blob((1.5 * math.cos(t), -0.08, 1.5 * math.sin(t)), (0.3, 0.09, 0.24), tint(MOSS, r.uniform(0.85, 1.15)), 8, 4)
    # Steinhaufen, der die Angel haelt
    for i in range(5):
        t = TAU * i / 5
        s.blob((0.17 * math.cos(t), 0.07, 0.17 * math.sin(t)), (0.13, 0.12, 0.13), tint(STONE_LIGHT, r.uniform(0.85, 1.05)), 7, 4)
    return s


# ---------------------------------------------------------------- Besuch im Iglu, Riesenfelsen und Zubehoer

ENAMEL = (46, 128, 140)
ENAMEL_DARK = (28, 78, 92)
BRASS = (226, 172, 74)
COPPER = (188, 104, 62)
CUSHION = (206, 82, 58)
CUSHION_LIGHT = (232, 124, 84)
CREAM = (246, 232, 204)
WOODEN = (150, 96, 58)


def chair():
    """Stuhl mit sechs Beinen. Sitzhoehe .46, wer darauf sitzt, schaut nach +z. Ursprung am Boden."""
    s = Shape("kitChair")
    s.lathe((0, 0.36, 0), (0, 1, 0), [(0, 0.17), (0.02, 0.25), (0.05, 0.26), (0.065, 0.24)], [ENAMEL_DARK, ENAMEL, ENAMEL, BRASS], 18)
    s.lathe((0, 0.42, 0), (0, 1, 0), [(0, 0.23), (0.02, 0.255), (0.045, 0.24), (0.055, 0.17)], [CUSHION, CUSHION_LIGHT, CUSHION, CUSHION_LIGHT], 18)
    for i in range(6):
        t = TAU * i / 6 + TAU / 12
        x, z = math.sin(t), math.cos(t)
        s.tube([(0.15 * x, 0.38, 0.15 * z), (0.235 * x, 0.24, 0.235 * z), (0.27 * x, 0.10, 0.27 * z), (0.34 * x, 0.035, 0.34 * z)], [0.026, 0.022, 0.019, 0.017], [BRASS, COPPER, ENAMEL_DARK, ENAMEL_DARK], 7)
        s.blob((0.345 * x, 0.03, 0.345 * z), (0.034, 0.03, 0.034), BRASS, 8, 4)
    s.torus((0, 0.20, 0), (0, 1, 0), 0.245, 0.012, BRASS, 24, 5)
    # Lehne: zwei Rohre und eine gewoelbte Schale mit Polster
    for side in (-1, 1):
        s.tube([(0.13 * side, 0.38, -0.19), (0.16 * side, 0.58, -0.275), (0.15 * side, 0.80, -0.31)], 0.018, BRASS, 7)
    for color, grow, back, lift in ((ENAMEL, 0.0, 0.0, 0.0), (CUSHION_LIGHT, -0.05, 0.028, 0.0)):
        rows = []
        for y, w in ((0.56, 0.17), (0.64, 0.235), (0.80, 0.245), (0.90, 0.19), (0.94, 0.10)):
            w += grow
            y = 0.75 + (y - 0.75) * (1 + grow * 2.6)
            ring = []
            for i in range(9):
                q = -1 + 2 * i / 8
                ring.append((w * q, y, -0.325 + 0.075 * q * q + back))
            for i in range(8, -1, -1):
                q = -1 + 2 * i / 8
                ring.append((w * q * 0.98, y, -0.352 + 0.075 * q * q + back))
            rows.append(ring)
        s.rings(rows, [color, tint(color, 1.08), color, color, tint(color, 0.9)])
    return s


def table():
    """Runder Tisch mit zwei dampfenden Schuesseln Fischsuppe. Ursprung am Boden, Platte auf .60."""
    s = Shape("kitTable")
    s.lathe((0, 0, 0), (0, 1, 0), [(0, 0.23), (0.03, 0.24), (0.05, 0.16), (0.09, 0.06), (0.48, 0.045), (0.54, 0.12)], [ENAMEL_DARK, ENAMEL, BRASS, COPPER, COPPER, BRASS], 16)
    s.lathe((0, 0.55, 0), (0, 1, 0), [(0, 0.30), (0.012, 0.365), (0.04, 0.37), (0.05, 0.355)], [BRASS, BRASS, WOODEN, tint(WOODEN, 1.2)], 24)
    for side in (-1, 1):
        x = 0.19 * side
        s.lathe((x, 0.60, 0.02), (0, 1, 0), [(0, 0.05), (0.015, 0.055), (0.05, 0.098), (0.066, 0.105), (0.066, 0.094), (0.054, 0.09)], [CREAM, ENAMEL, ENAMEL, CREAM, CREAM, (232, 146, 70)], 16)
        s.blob((x + 0.02, 0.655, 0.04), (0.03, 0.012, 0.018), (246, 214, 150), 7, 4)
        s.blob((x - 0.035, 0.655, 0.0), (0.022, 0.011, 0.02), (112, 168, 84), 7, 4)
        s.tube([(x + 0.10 * side, 0.606, 0.13), (x + 0.02 * side, 0.606, 0.16)], [0.009, 0.007], BRASS, 5)
        s.blob((x - 0.0 * side, 0.607, 0.165), (0.026, 0.008, 0.018), BRASS, 7, 4)
    return s


def room():
    """Weitere Einrichtung des Iglus: Suppentopf auf dem Ofen, Regal, Trockenleine, Funkgeraet, Fellteppiche.

    Ursprung in der Mitte des Iglus am Boden, gleiche Achsen wie das Modell igloo.
    """
    s = Shape("kitIglooRoom")
    # Topf auf dem Ofen bei (-2.72, -1.6), der dort eine Platte auf .95 hat
    s.lathe((-2.52, 0.90, -1.42), (0, 1, 0), [(0, 0.16), (0.03, 0.20), (0.20, 0.205), (0.215, 0.22), (0.215, 0.19), (0.18, 0.185)], [COPPER, COPPER, tint(COPPER, 1.15), BRASS, BRASS, (232, 146, 70)], 18)
    s.tube([(-2.44, 1.06, -1.38), (-2.36, 1.32, -1.30)], 0.012, WOODEN, 6)
    # Rundes Regal an der Wand gegenueber dem Bett links
    for k, y in enumerate((0.55, 1.0, 1.45)):
        a, b = 1.38, 1.98
        ring = []
        for i in range(9):
            t = -(a + (b - a) * i / 8)
            ring.append((3.32 * math.sin(t), 3.32 * math.cos(t)))
        for i in range(8, -1, -1):
            t = -(a + (b - a) * i / 8)
            ring.append((3.02 * math.sin(t), 3.02 * math.cos(t)))
        s.rings([[(x, y, z) for x, z in ring], [(x, y + 0.035, z) for x, z in ring]], WOODEN)
        r = random.Random(3 + k)
        for i in range(5):
            t = -(a + 0.06 + (b - a - 0.12) * i / 4)
            x, z = 3.17 * math.sin(t), 3.17 * math.cos(t)
            color = [(206, 82, 58), (70, 150, 150), (232, 188, 92), (128, 90, 160), (96, 160, 92)][(i + 2 * k) % 5]
            tall = r.uniform(0.13, 0.24)
            s.lathe((x, y + 0.035, z), (0, 1, 0), [(0, 0.058), (tall, 0.062), (tall + 0.01, 0.045), (tall + 0.035, 0.045)], [color, tint(color, 1.12), BRASS, BRASS], 10)
    # Leine mit Trockenfischen, haengt hinten ueber dem Bett
    line = [(-1.55 + 3.1 * i / 10, 2.05 - 0.16 * math.sin(math.pi * i / 10), -2.72) for i in range(11)]
    s.tube(line, 0.009, CREAM, 5)
    for i in (1, 3, 5, 7, 9):
        x, y, z = line[i]
        color = (222, 130, 92) if i % 4 == 1 else (150, 176, 190)
        s.tube([(x, y - 0.02, z), (x, y - 0.08, z), (x, y - 0.18, z), (x, y - 0.28, z), (x, y - 0.31, z)], [0.008, 0.035, 0.052, 0.026, 0.012], color, 8)
        s.rings([[(x - 0.012, y - 0.30, z), (x + 0.012, y - 0.30, z), (x + 0.012, y - 0.30, z + 0.01), (x - 0.012, y - 0.30, z + 0.01)], [(x - 0.06, y - 0.37, z), (x + 0.06, y - 0.37, z), (x + 0.06, y - 0.37, z + 0.01), (x - 0.06, y - 0.37, z + 0.01)]], tint(color, 0.85))
    # Funkgeraet mit Trichter auf dem Schrank rechts bei (2.75, -1.75)
    s.lathe((2.62, 1.18, -1.62), (0, 1, 0), [(0, 0.20), (0.02, 0.21), (0.16, 0.19), (0.18, 0.16)], [BRASS, ENAMEL, ENAMEL, CREAM], 14)
    s.lathe((2.58, 1.42, -1.55), (-0.75, 0.25, 0.5), [(0, 0.03), (0.12, 0.05), (0.22, 0.12), (0.26, 0.17), (0.255, 0.15), (0.12, 0.02)], [COPPER, COPPER, BRASS, BRASS, COPPER, ENAMEL_DARK], 14)
    # Fell unter jedem Stuhl
    r = random.Random(9)
    for side in (-1, 1):
        ring = [(1.2 * side + 0.52 * math.cos(TAU * i / 18) * r.uniform(0.88, 1.1), 0.0, 0.2 + 0.46 * math.sin(TAU * i / 18) * r.uniform(0.88, 1.1)) for i in range(18)]
        s.rings([[(x, 0.055, z) for x, _, z in ring], [(1.2 * side + (x - 1.2 * side) * 0.93, 0.095, 0.2 + (z - 0.2) * 0.93) for x, _, z in ring]], [(214, 206, 196), (240, 236, 228)], (False, True))
    return s


def bulbs():
    """Lichterkette unter der Kuppel, leuchtet im Dunkeln."""
    s = Shape("kitGlowBulbs")
    for i in range(16):
        t = TAU * i / 16
        dip = 0.06 * math.cos(4 * t)
        s.blob((2.52 * math.sin(t), 2.50 + dip, 2.52 * math.cos(t)), (0.055, 0.075, 0.055), [(255, 196, 96), (255, 140, 84), (255, 226, 150)][i % 3], 8, 5)
    return s


def boulder():
    """Runder Riesenfelsen, Halbmesser 1, Ursprung in der Mitte. Moos oben, Schichten und Risse ringsum."""
    s = Shape("kitBoulder")
    r = random.Random(21)
    waves = [(r.uniform(1.5, 4.5), r.uniform(1.5, 4.5), r.uniform(1.5, 4.5), r.uniform(0, TAU)) for _ in range(7)]

    def bump(x, y, z):
        return sum(math.sin(a * x + b * y + c * z + d) for a, b, c, d in waves) / 7

    sides, steps = 30, 20
    rows, colors, faces = [], [], []
    points, tones = [], []
    for k in range(steps + 1):
        t = math.pi * (0.02 + 0.96 * k / steps)
        for i in range(sides):
            q = TAU * (i + 0.5 * (k % 2)) / sides
            x, y, z = math.sin(t) * math.cos(q), -math.cos(t), math.sin(t) * math.sin(q)
            b = bump(x, y, z)
            radius = 1 + 0.055 * b + 0.018 * math.sin(9 * y + 2 * b) + r.uniform(-0.008, 0.008)
            points.append((x * radius, y * radius, z * radius))
            band = 0.5 + 0.5 * math.sin(7.5 * y + 3 * b)
            base = tuple(STONE_DARK[j] + (STONE_LIGHT[j] - STONE_DARK[j]) * (0.25 + 0.6 * band) for j in range(3))
            moss = max(0.0, min(1.0, (y + 0.35 * b - 0.42) * 3.2))
            tones.append(tint(tuple(base[j] + (MOSS[j] - base[j]) * moss for j in range(3)), r.uniform(0.93, 1.06)))
    for k in range(steps):
        for i in range(sides):
            j = (i + 1) % sides
            a, b = k * sides, (k + 1) * sides
            if k % 2 == 0:
                faces += [(a + i, a + j, b + i), (a + j, b + j, b + i)]
            else:
                faces += [(a + i, a + j, b + j), (a + i, b + j, b + i)]
    faces.append(tuple(range(sides)))
    faces.append(tuple(range(steps * sides, (steps + 1) * sides)))
    s.add(points, faces, tones)
    # Farnbueschel und Pilze oben, damit man die Drehung im Flug sieht
    for i in range(9):
        t, h = r.uniform(0, TAU), r.uniform(0.72, 0.93)
        w = math.sqrt(1 - h * h)
        s.blob((w * math.cos(t) * 1.0, h * 1.0, w * math.sin(t) * 1.0), (0.13, 0.06, 0.13), tint(MOSS, r.uniform(0.85, 1.2)), 8, 4)
    for t in (0.4, 0.9, 3.6):
        s.lathe((0.72 * math.cos(t), 0.70, 0.72 * math.sin(t)), (0.5 * math.cos(t), 1, 0.5 * math.sin(t)), [(0, 0.03), (0.10, 0.025), (0.11, 0.075), (0.15, 0.05)], [CREAM, CREAM, (222, 96, 44), (236, 122, 58)], 9)
    return s


def clod(name="kitClod", color=(104, 74, 50), rough=1.0):
    """Klumpen aus dem Boden beim Bohren, Halbmesser etwa 1. rough staucht die Brocken flacher, zum Beispiel fuer Laub."""
    s = Shape(name)
    r = random.Random(4)
    s.blob((0, 0, 0), (0.9, 0.7 * rough, 0.8), color, 8, 5)
    for _ in range(5):
        t = r.uniform(0, TAU)
        s.blob((0.6 * math.cos(t), r.uniform(-0.3, 0.45), 0.6 * math.sin(t)), (0.42, 0.36 * rough, 0.4), tint(color, r.uniform(0.75, 1.3)), 7, 4)
    return s


TEAL = (70, 255, 236)


def drill():
    """Bohrer, zu dem besiegte Tiere ihren Unterkoerper formen. Oben Halbmesser 1 bei y = 0, Spitze bei y = -1."""
    s = Shape("kitDrill")
    steel, bright = (92, 104, 128), (176, 190, 212)
    s.lathe((0, 0, 0), (0, -1, 0), [(-0.05, 0.86), (-0.02, 1.02), (0.05, 1.04), (0.08, 0.92)], [DARK, bright, bright, DARK], 20)
    s.lathe((0, 0, 0), (0, -1, 0), [(0.08, 0.95), (0.12, 0.95)], TEAL, 20)
    s.lathe((0, 0, 0), (0, -1, 0), [(0.12, 0.86), (0.34, 0.70), (0.60, 0.46), (0.84, 0.21), (0.985, 0.03)], [steel, DARK, steel, DARK, bright], 18)
    # Drei Schneiden winden sich bis zur Spitze, jede mit leuchtender Kante
    for k in range(3):
        blade, edge = [], []
        for i in range(27):
            t = i / 26
            turn = k * TAU / 3 + t * 2.1 * TAU / 1.5
            y, r = -(0.13 + 0.85 * t), 0.90 * (1 - t) ** 0.92 + 0.035
            blade.append((r * math.cos(turn), y, r * math.sin(turn)))
            edge.append(((r + 0.075 * (1 - t * 0.7)) * math.cos(turn), y - 0.012, (r + 0.075 * (1 - t * 0.7)) * math.sin(turn)))
        s.tube(blade, [0.085 * (1 - 0.75 * i / 26) for i in range(27)], bright, 6)
        s.tube(edge, [0.026 * (1 - 0.6 * i / 26) for i in range(27)], TEAL, 5)
    return s


def branch():
    """Kraeftiger Ast, auf dem Papageien sitzen und an dem Affen haengen. Waechst vom Stamm nach +z, Laenge 2.2."""
    s = Shape("kitBranch")
    bark, light, moss = (66, 47, 58), (94, 66, 70), (70, 150, 84)
    path = [(0, -0.28, -0.25), (0.02, -0.08, 0.35), (-0.03, 0.0, 0.95), (0.03, 0.02, 1.5), (0.0, 0.08, 2.2)]
    s.tube(path, [0.17, 0.135, 0.11, 0.09, 0.035], [bark, light, bark, light, bark], 8)
    s.tube([(0.0, 0.02, 1.35), (0.22, 0.2, 1.62), (0.34, 0.42, 1.74)], [0.05, 0.035, 0.012], bark, 6)
    s.tube([(-0.02, 0.0, 0.8), (-0.24, 0.12, 1.02), (-0.4, 0.14, 1.22)], [0.045, 0.03, 0.012], light, 6)
    for x, y, z, r in ((0.02, 0.1, 0.55, 0.12), (-0.05, 0.1, 1.2, 0.10), (0.34, 0.46, 1.76, 0.16), (-0.42, 0.17, 1.26, 0.14), (0.0, 0.1, 2.2, 0.17)):
        s.blob((x, y, z), (r, r * 0.45, r * 1.2), moss, 8, 4)
    return s


def vine():
    """Liane zum Schwingen. Haengt von y = 0 bis -1, das Spiel streckt sie auf ihre Laenge."""
    s = Shape("kitVine")
    leaf = (76, 190, 96)
    s.tube([(0.35 * math.sin(i * 1.7) * (0 < i < 12), -i / 12, 0.35 * math.cos(i * 1.7) * (0 < i < 12)) for i in range(13)], 1.0, (58, 104, 62), 6)
    r = random.Random(9)
    for i in range(11):
        t, y = r.uniform(0, TAU), -0.05 - 0.085 * i
        s.blob((1.7 * math.cos(t), y, 1.7 * math.sin(t)), (1.5, 0.008, 1.1), tint(leaf, r.uniform(0.8, 1.2)), 7, 4)
    return s


def brow():
    """Finstere Braue ueber einem Tierauge im Angriff: Halbmesser 1, innen spitz und tief (nach -x)."""
    s = Shape("kitBrow")
    s.rings(
        [
            [(x, y + h * math.sin(t), 0.55 * d * math.cos(t)) for t in (TAU * i / 8 for i in range(8))]
            for x, y, h, d in ((-1.25, -0.42, 0.10, 0.5), (-0.7, -0.12, 0.30, 1.0), (0.1, 0.22, 0.36, 1.1), (0.8, 0.45, 0.26, 0.9), (1.35, 0.66, 0.07, 0.4))
        ],
        [(26, 20, 34), (44, 30, 46), (52, 34, 52), (44, 30, 46), (26, 20, 34)],
    )
    return s


def sleep_z():
    """Buchstabe Z ueber schlafenden Tieren, Hoehe 1, beidseitig lesbar."""
    s = Shape("kitSleepZ")
    for a, b in (((-0.38, 0.45), (0.38, 0.45)), ((0.34, 0.40), (-0.34, -0.40)), ((-0.38, -0.45), (0.38, -0.45))):
        s.tube([(a[0], a[1], 0), (b[0], b[1], 0)], 0.10, CREAM, 6)
    return s


def lid(name, color):
    """Geschlossenes Lid ueber einem Tierauge: Halbmesser 1, dunkle Wimpernlinie knapp unter der Mitte."""
    s = Shape(name)
    s.blob((0, 0, 0), (1, 1, 1), color, 9, 6)
    s.tube([(1.0 * math.cos(TAU * i / 12), -0.24 - 0.10 * math.sin(TAU * i / 12), 1.0 * math.sin(TAU * i / 12)) for i in range(13)], 0.11, (24, 22, 34), 4)
    return s


def rod_grip():
    """Unterer Teil der Angel samt Rolle, gleiche Masse wie fishingRod, reicht von y = -.85 bis -.27."""
    s = Shape("kitRodGrip")
    cork = (184, 133, 87)
    s.lathe((0, 0, 0), (0, 1, 0), [(-0.85, 0.022), (-0.835, 0.036), (-0.80, 0.036), (-0.785, 0.028)], [BRASS, COPPER, COPPER, BRASS], 8)
    s.lathe((0, 0, 0), (0, 1, 0), [(-0.79, 0.028), (-0.74, 0.034), (-0.66, 0.030), (-0.58, 0.034), (-0.54, 0.026)], [cork, tint(cork, 0.9), cork, tint(cork, 0.9), cork], 8)
    s.lathe((0, 0, 0), (0, 1, 0), [(-0.545, 0.028), (-0.52, 0.028), (-0.51, 0.020), (-0.34, 0.020), (-0.33, 0.026), (-0.29, 0.026), (-0.27, 0.018)], [BRASS, COPPER, (24, 38, 66), (24, 38, 66), BRASS, COPPER, BRASS], 8)
    s.tube([(0.02, -0.43, 0), (0.07, -0.43, 0)], 0.018, COPPER, 5)
    s.lathe((0.105, -0.43, -0.05), (0, 0, 1), [(0, 0.062), (0.012, 0.066), (0.014, 0.046), (0.086, 0.046), (0.088, 0.066), (0.10, 0.062)], [COPPER, BRASS, CREAM, CREAM, BRASS, COPPER], 14)
    s.tube([(0.105, -0.43, -0.05), (0.155, -0.475, -0.058)], 0.008, CHROME, 4)
    s.blob((0.158, -0.478, -0.056), (0.018, 0.018, 0.018), CUSHION, 6, 4)
    return s


def rod_segment():
    """Ein Achtel des biegsamen Teils der Rute: Halbmesser 1, y von 0 bis 1. Das Spiel streckt es."""
    s = Shape("kitRodSeg")
    s.lathe((0, 0, 0), (0, 1, 0), [(0, 1.0), (0.10, 1.35), (0.20, 1.0), (1.0, 0.9)], [BRASS, COPPER, ENAMEL, (52, 84, 128)], 6)
    return s


shapes = [
    glove(),
    snowball(),
    boot(),
    boot_top(),
    spring(),
    plate(),
    glow_ring(),
    glow_disc("kitGlowSpark", LILAC, PURPLE),
    glow_disc("kitGlowFlake", WHITE, ICE),
    trunk(0, 2.6),
    trunk(1, 5.2),
    trunk(2, 7.8),
    perch(10.4),
    chair(),
    table(),
    room(),
    bulbs(),
    boulder(),
    clod(),
    clod("kitClodLeaf", (196, 92, 38), 0.45),
    clod("kitClodSand", (222, 176, 112)),
    clod("kitClodSnow", (222, 234, 248)),
    clod("kitClodMud", (72, 96, 104)),
    drill(),
    branch(),
    vine(),
    brow(),
    sleep_z(),
    lid("kitLidGreen", (44, 178, 84)),
    lid("kitLidPeach", (232, 174, 126)),
    lid("kitLidGray", (104, 96, 118)),
    rod_grip(),
    rod_segment(),
]
lumen.save(os.path.join(RESOURCES, "QuestModels.bytes"), [s.build() for s in shapes])
