"""Baut das ausklappbare Display des Rueckengeraets und schreibt Unity/Assets/Resources/MenuModels.bytes.

blender --background --factory-startup --python-exit-code 3 --python Blender/build_menu_device.py

Das Display erscheint nur beim Oeffnen des Pausemenues, siehe Unity/Assets/Scripts/UI/Fernlicht.PauseDevice.cs.
Masse in Spielkoordinaten (x rechts, y oben, z vorne, Meter). Drehpunkt ist das Scharnier unten in der Mitte, die
Scheibe zeigt nach -z zur Figur. Feste Vorgabe aus dem Spiel: Scheibe .32 x .20, Mitte bei (0, .142, -.021).
Der Vorsatz "new" waehlt im Spiel das ungetoente Material.
"""
import math
import os
import sys

import bpy

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.append(HERE)
import lumen  # noqa: E402

GLASS = (17, 13, 5)
GRID = (30, 23, 8)
ENAMEL = (30, 104, 112)
ENAMEL_DARK = (18, 64, 76)
IRON = (40, 42, 54)
COPPER = (205, 104, 52)
BRASS = (232, 168, 62)
CYAN = (60, 226, 250)

points, colors, faces = [], [], []


def add(new, polys, color):
    base = len(points)
    points.extend(new)
    colors.extend([color] * len(new))
    faces.extend(tuple(base + i for i in f) for f in polys)


def slab(centre, size, corner, bevel, color):
    """Platte mit runden Ecken in der xy-Ebene und gebrochenen Kanten."""
    hx, hy, hz = (s / 2 for s in size)
    rings = []
    for inset, z in ((bevel, -hz), (0, -hz + bevel), (0, hz - bevel), (bevel, hz)):
        r = max(corner - inset, 0.0005)
        for sx, sy, start in ((1, 1, 0), (-1, 1, 1), (-1, -1, 2), (1, -1, 3)):
            for step in range(4):
                t = (start + step / 3) * math.pi / 2
                rings.append(
                    (
                        centre[0] + sx * (hx - inset - r) + r * math.cos(t),
                        centre[1] + sy * (hy - inset - r) + r * math.sin(t),
                        centre[2] + z,
                    )
                )
    n = 16
    polys = [
        (k * n + i, k * n + (i + 1) % n, (k + 1) * n + (i + 1) % n, (k + 1) * n + i) for k in range(3) for i in range(n)
    ]
    polys += [tuple(range(n)), tuple(range(3 * n, 4 * n))]
    add(rings, polys, color)


def rod(a, b, radius, color, sides=10):
    """Runder Stab entlang x oder z."""
    along = max(range(3), key=lambda k: abs(b[k] - a[k]))
    u, v = [k for k in range(3) if k != along]
    ring = []
    for end in (a, b):
        for i in range(sides):
            p = list(end)
            p[u] += radius * math.cos(math.tau * i / sides)
            p[v] += radius * math.sin(math.tau * i / sides)
            ring.append(tuple(p))
    polys = [(i, (i + 1) % sides, sides + (i + 1) % sides, sides + i) for i in range(sides)]
    add(ring, polys + [tuple(range(sides)), tuple(range(sides, 2 * sides))], color)


W, H, MID, FRONT = 0.32, 0.20, 0.142, -0.021

# Scharnier und Rueckwand
rod((-0.10, 0.004, 0), (0.10, 0.004, 0), 0.010, BRASS)
for x in (-0.075, 0.075):
    slab((x, 0.020, 0), (0.026, 0.044, 0.016), 0.006, 0.003, IRON)
slab((0, MID, 0.004), (W + 0.036, H + 0.036, 0.024), 0.022, 0.007, ENAMEL)
slab((0, MID, 0.019), (W * 0.6, H * 0.5, 0.012), 0.012, 0.004, ENAMEL_DARK)
# Scheibe, davor ein Rahmen aus vier Leisten mit leuchtender Innenkante
slab((0, MID, FRONT + 0.006), (W + 0.012, H + 0.012, 0.012), 0.004, 0.0005, GLASS)
for k in range(1, 8):
    x = -W / 2 + W * k / 8
    slab((x, MID, FRONT), (0.0006, H, 0.0006), 0.0003, 0.0001, GRID)
for k in range(1, 5):
    slab((0, MID - H / 2 + H * k / 5, FRONT), (W, 0.0006, 0.0006), 0.0003, 0.0001, GRID)
for side in (-1, 1):
    slab((side * (W / 2 + 0.0095), MID, FRONT + 0.001), (0.017, H + 0.036, 0.018), 0.005, 0.004, ENAMEL)
    slab((0, MID + side * (H / 2 + 0.0095), FRONT + 0.001), (W + 0.036, 0.017, 0.018), 0.005, 0.004, ENAMEL)
    slab((side * (W / 2 + 0.0010), MID, FRONT - 0.002), (0.0024, H + 0.004, 0.006), 0.0008, 0.0005, CYAN)
    slab((0, MID + side * (H / 2 + 0.0010), FRONT - 0.002), (W + 0.004, 0.0024, 0.006), 0.0008, 0.0005, CYAN)
    # Eckschoner und Drehregler
    for up in (-1, 1):
        slab(
            (side * (W / 2 + 0.010), MID + up * (H / 2 + 0.010), FRONT - 0.001), (0.030, 0.030, 0.024), 0.008, 0.004, COPPER
        )
    rod((side * (W / 2 + 0.018), MID + 0.03, 0.002), (side * (W / 2 + 0.030), MID + 0.03, 0.002), 0.012, BRASS, 12)

mesh = bpy.data.meshes.new("newMenuScreen")
mesh.from_pydata([(x, z, y) for x, y, z in points], [], faces)
pigment = mesh.color_attributes.new("Pigment", "FLOAT_COLOR", "POINT")
for slot, color in zip(pigment.data, colors):
    slot.color = (color[0] / 255, color[1] / 255, color[2] / 255, 1)
screen = bpy.data.objects.new("newMenuScreen", mesh)
bpy.context.scene.collection.objects.link(screen)
lumen.save(os.path.join(HERE, "..", "Unity", "Assets", "Resources", "MenuModels.bytes"), [screen])
