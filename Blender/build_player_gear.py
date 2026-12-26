"""Baut das Rueckengeraet der Spielfigur und schreibt Unity/Assets/Resources/PlayerModels.bytes.

blender --background --factory-startup --python-exit-code 3 --python Blender/build_player_gear.py

Alle Masse stehen in Spielkoordinaten (x rechts, y oben, z vorne, Meter) relativ zur Huefte der Figur.
Feste Vorgaben aus dem Spiel:
  - Mitte der HP-Kugel (0, .432, -.466), Radius .100. Der Shader erkennt die Linse an der Farbe LENS;
    keine andere Flaeche darf aehnlich tuerkis sein.
  - harness0 gehoert zur normalen Kleidung, harness1 zum Schneeanzug.
  - Bewegliche Teile heissen newGear...; der Vorsatz "new" waehlt im Spiel das ungetoente Material.
Kleidung, Schultergurte und Brustanzeige stehen in player_clothes.py, die Gesichter in player_faces.py, gemeinsame
Grundformen in player_shapes.py und player_cloth.py.
"""
import math
import os
import sys

import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.append(HERE)
sys.dont_write_bytecode = True
import lumen  # noqa: E402
import player_clothes  # noqa: E402
import player_faces  # noqa: E402
from player_shapes import Shape, arc, frame  # noqa: E402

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
FELT = (206, 190, 168)


def harness(name, winter):
    s = Shape(name)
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
    """Geknickte Antenne, Drehpunkt am Fuss: Der Stab ist auf halber Hoehe weggebrochen und haengt nur noch am Kabel."""
    s = Shape("newGearMast")
    s.tube([(0, 0, 0), (0.002, 0.075, 0)], 0.0085, BRASS_DARK, 8)
    s.tube([(0.002, 0.07, 0), (0.006, 0.150, -0.002)], 0.0055, BRASS, 6)
    # Erster Ring sitzt noch, ist aber verbogen
    s.torus((0.004, 0.110, 0), (0.35, 1, 0.1), 0.030, 0.0042, COPPER, 14, 5)
    s.tube([(-0.026, 0.119, 0), (0.033, 0.101, 0)], 0.0028, BRASS_DARK, 4)
    # Knickstelle: aufgerissenes Rohr, blanke Adern und ein Rest Klebeband
    s.lathe((0.006, 0.146, -0.002), (0.25, 1, 0), [(-0.012, 0.0075), (0.002, 0.0085), (0.010, 0.0030)], IRON, 7)
    s.lathe((0.005, 0.132, -0.001), (0.05, 1, 0), [(-0.009, 0.0092), (0.007, 0.0098)], CREAM, 8)
    bend, tip = (0.024, 0.158, -0.004), (0.150, 0.088, -0.022)
    s.tube(arc((0.006, 0.148, -0.002), (0.010, 0.172, -0.003), bend, 5), 0.0032, SOOT, 5)
    for dx, dy, dz in ((-0.012, 0.022, 0.006), (0.004, 0.028, -0.008), (-0.004, 0.018, -0.014)):
        s.tube([(0.007, 0.152, -0.002), (0.007 + dx * 0.4, 0.152 + dy * 0.7, dz * 0.4), (0.007 + dx, 0.152 + dy, dz)], 0.0013, COPPER, 4)
    along = [tip[k] - bend[k] for k in range(3)]
    point = lambda t: tuple(bend[k] + along[k] * t for k in range(3))
    s.tube([point(0), point(0.5), point(1)], 0.0050, BRASS, 6)
    s.lathe(point(0), along, [(-0.004, 0.0030), (0.002, 0.0078), (0.012, 0.0070)], IRON, 7)
    # Zweiter Ring haengt schief, vom dritten ist nur ein Bogen uebrig
    s.torus(point(0.38), (along[0], along[1] * 2.4, 0.04), 0.024, 0.0042, COPPER, 14, 5)
    s.tube([(point(0.72)[0] + 0.017 * math.cos(q) * 0.45, point(0.72)[1] + 0.017 * math.cos(q) * 0.9, point(0.72)[2] + 0.017 * math.sin(q)) for q in (0.3 + i * 0.5 for i in range(7))], 0.0040, COPPER_DARK, 5)
    # Zerbrochene Kugel an der Spitze: halbe Schale, dunkler Kern, Zacken
    s.lathe(point(0.97), along, [(0, 0.004), (0.005, 0.014), (0.013, 0.0185)], (206, 62, 36), 10, caps=False)
    s.lathe(point(1.0), along, [(0, 0.003), (0.004, 0.0115), (0.008, 0.004)], SOOT, 8)
    _, u, v = frame(along)
    end = point(1.09)
    for i in range(5):
        q = math.tau * i / 5
        rim = [tuple(end[k] + 0.0180 * (u[k] * math.cos(q + d) + v[k] * math.sin(q + d)) for k in range(3)) for d in (-0.32, 0.32)]
        peak = tuple(end[k] + along[k] * 0.055 + 0.0165 * (u[k] * math.cos(q) + v[k] * math.sin(q)) for k in range(3))
        s.add([*rim, peak], [(0, 1, 2)], (232, 84, 46))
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
shapes += player_clothes.build() + player_faces.build()
lumen.save(os.path.join(RESOURCES, "PlayerModels.bytes"), [s.build() for s in shapes])
