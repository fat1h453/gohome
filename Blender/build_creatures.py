"""Baut alle neueren Tiermodelle und schreibt sie nach Unity/Assets/Resources/CreatureModels.bytes.

blender --background --factory-startup --python-exit-code 3 --python Blender/build_creatures.py
Optional hinter "--": anderer Zielpfad.

Alle Angaben in Spielkoordinaten: x = rechts, y = oben, z = vorne, 1 Einheit = 1 Meter. Der Ursprung jedes Modells
ist sein Drehpunkt; zusammengesetzt und bewegt werden die Teile in Fernlicht.SpeciesRendering.cs und
Fernlicht.CreatureRendering.cs. Jede Flaeche bekommt eigene Punkte und eine leicht abweichende Farbe, damit der
handgeschnitzte Low-Poly-Look entsteht.
"""
import math
import os
import random
import sys

import bpy
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.append(HERE)
import lumen
from beast_forms import Beast, pelt_of
from face_sculpt import FaceSculpt

# Gemeinsame Farben der Technik-Details. GLOW und HOT bringt der Shader zum Leuchten.
COPPER = (0.86, 0.45, 0.22)
BRASS = (0.95, 0.70, 0.28)
STEEL = (0.50, 0.58, 0.68)
DARK = (0.12, 0.13, 0.19)
WHITE = (0.97, 0.98, 1.0)
GLOW = (0.16, 1.0, 0.96)
HOT = (1.0, 0.95, 0.20)
EMBER = (1.0, 0.48, 0.10)
# Neutrales Hellgrau: mit dem Chrom-Material (_Chrome im Shader) spiegeln genau diese Flaechen.
CHROME = (0.86, 0.88, 0.92)

PI = math.pi
models = []


def mix(a, b, t):
    return tuple(p + (q - p) * t for p, q in zip(a, b))


class Model(Beast, FaceSculpt):
    """Sammelt Flaechen und wird am Ende zu einem Blender-Objekt. Tiere bekommen die feinen Formen aus beast_forms.py."""

    def __init__(self, name, jitter=0.045):
        self.name, self.jitter = name, jitter
        self.faces = []
        self.rng = random.Random(name)
        self.pelt, self.grain = pelt_of(name) or (None, 0)
        self.salt = sum(map(ord, name)) % 97
        models.append(self)

    def face(self, points, color):
        if self.pelt:
            return self.raw(points, color)
        shade = 1 + self.rng.uniform(-self.jitter, self.jitter)
        if color in (GLOW, HOT):
            shade = 1
        self.faces.append(([Vector(p) for p in points], tuple(min(1, c * shade) for c in color)))

    def loft(self, rings, seg=9, belly=None, level=-0.35, caps=True, pattern=None):
        """Schlauch durch Ringe (Mitte, Radius x, Radius y, Farbe). belly faerbt die Unterseite."""
        if self.pelt:
            return self.fine_loft(rings, seg, belly, level, caps, pattern)
        centres = [Vector(r[0]) for r in rings]
        loops = []
        for i, (c, rx, ry, _) in enumerate(rings):
            t = (centres[min(i + 1, len(rings) - 1)] - centres[max(i - 1, 0)]).normalized()
            ref = Vector((0, 1, 0)) if abs(t.y) < 0.93 else Vector((0, 0, -1 if t.y > 0 else 1))
            right = ref.cross(t).normalized()
            up = t.cross(right)
            loops.append(
                [
                    centres[i]
                    + right * rx * math.cos(2 * PI * k / seg + PI / 2)
                    + up * ry * math.sin(2 * PI * k / seg + PI / 2)
                    for k in range(seg)
                ]
            )
        for i in range(len(rings) - 1):
            for k in range(seg):
                height = math.sin(2 * PI * (k + 0.5) / seg + PI / 2)
                color = belly if belly and height < level else rings[i][3]
                if pattern:
                    color = pattern(i, k, height, color) or color
                n = (k + 1) % seg
                self.face([loops[i][k], loops[i][n], loops[i + 1][n], loops[i + 1][k]], color)
        if caps:
            for loop, ring in ((loops[0], rings[0]), (loops[-1], rings[-1])):
                for k in range(seg):
                    self.face([loop[k], loop[(k + 1) % seg], centres[0 if loop is loops[0] else -1]], ring[3])
        return self

    def tube(self, points, radius, color, seg=5):
        radii = radius if isinstance(radius, (list, tuple)) else [radius] * len(points)
        return self.loft([(p, r, r, color) for p, r in zip(points, radii)], seg)

    def ball(self, c, r, color, seg=9, rows=6, turn=None):
        """Ellipsoid. color darf eine Funktion der Richtung (x, y, z) sein."""
        if self.pelt:
            return self.fine_ball(c, r, color, seg, rows, turn)
        r = r if isinstance(r, (list, tuple)) else (r, r, r)
        turn = turn or Matrix.Identity(3)

        def at(i, k):
            a, b = PI * i / rows - PI / 2, 2 * PI * (k + 0.5 * (i % 2)) / seg
            return Vector((math.cos(a) * math.cos(b), math.sin(a), math.cos(a) * math.sin(b)))

        def add(*dirs):
            mid = sum(dirs, Vector()) / len(dirs)
            tone = color(mid.normalized()) if callable(color) else color
            self.face([Vector(c) + turn @ Vector((d.x * r[0], d.y * r[1], d.z * r[2])) for d in dirs], tone)

        for i in range(rows):
            for k in range(seg):
                a, b, d, e = at(i, k), at(i, k + 1), at(i + 1, k), at(i + 1, k + 1)
                if i == 0:
                    add(a, d, e)
                elif i == rows - 1:
                    add(a, b, d)
                elif i % 2 == 0:
                    add(a, b, d)
                    add(b, e, d)
                else:
                    add(a, b, e)
                    add(a, e, d)
        return self

    def spike(self, base, tip, r, color, tip_color=None, seg=5, flat=1.0):
        """Spitzer Kegel. flat staucht den Querschnitt zu einem Blatt."""
        if self.pelt:
            return self.fine_spike(base, tip, r, color, tip_color, seg, flat)
        base, tip = Vector(base), Vector(tip)
        t = (tip - base).normalized()
        ref = Vector((1, 0, 0)) if abs(t.x) < 0.9 else Vector((0, 1, 0))
        u = t.cross(ref).normalized()
        w = t.cross(u)
        loop = [base + u * r * math.cos(2 * PI * k / seg) + w * r * flat * math.sin(2 * PI * k / seg) for k in range(seg)]
        mid = [base.lerp(tip, 0.55) + (p - base) * 0.62 for p in loop]
        for k in range(seg):
            n = (k + 1) % seg
            self.face([loop[k], loop[n], mid[n], mid[k]], color)
            self.face([mid[k], mid[n], tip], tip_color or color)
            self.face([loop[k], loop[n], base], color)
        return self

    def box(self, c, size, color, turn=(0, 0, 0), taper=1.0):
        """Quader; taper verjuengt die Oberseite. turn in Bogenmass um x, y, z."""
        if self.pelt:
            return self.fine_box(c, size, color, turn, taper)
        m = Matrix.Rotation(turn[1], 3, "Y") @ Matrix.Rotation(turn[0], 3, "X") @ Matrix.Rotation(turn[2], 3, "Z")
        p = []
        for y in (-1, 1):
            s = taper if y > 0 else 1
            for x, z in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                p.append(Vector(c) + m @ Vector((x * size[0] / 2 * s, y * size[1] / 2, z * size[2] / 2 * s)))
        for f in ((0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)):
            self.face([p[i] for i in f], color)
        return self

    def torus(self, c, normal, big, small, color, seg=12, ring=5, oval=1.0):
        if self.pelt:
            return self.fine_torus(c, normal, big, small, color, seg, ring, oval)
        n = Vector(normal).normalized()
        ref = Vector((0, 1, 0)) if abs(n.y) < 0.9 else Vector((0, 0, 1))
        u = ref.cross(n).normalized()
        w = n.cross(u)

        def at(i, k):
            a, b = 2 * PI * i / seg, 2 * PI * k / ring
            out = u * math.cos(a) + w * math.sin(a) * oval
            return Vector(c) + out * (big + small * math.cos(b)) + n * small * math.sin(b)

        for i in range(seg):
            for k in range(ring):
                self.face([at(i, k), at(i + 1, k), at(i + 1, k + 1), at(i, k + 1)], color)
        return self

    def port(self, c, normal, r, glow=GLOW, frame=BRASS, seg=10, ring=4):
        """Bullauge: Metallring mit leuchtender Kuppel."""
        if self.pelt:
            return self.fine_port(c, normal, r, glow, frame, seg, ring)
        n = Vector(normal).normalized()
        self.torus(c, n, r, r * 0.27, frame, seg, ring)
        ref = Vector((0, 1, 0)) if abs(n.y) < 0.9 else Vector((0, 0, 1))
        u = ref.cross(n).normalized()
        w = n.cross(u)
        top = Vector(c) + n * r * 0.42
        for k in range(8):
            a, b = 2 * PI * k / 8, 2 * PI * (k + 1) / 8
            self.face(
                [Vector(c) + (u * math.cos(a) + w * math.sin(a)) * r, Vector(c) + (u * math.cos(b) + w * math.sin(b)) * r, top],
                glow,
            )
        return self

    def sheet(self, outline, color, thick=0.02, axis=0, edge=None):
        """Flosse oder Platte: Umriss als Faecher um seine Mitte, entlang einer Achse verdickt."""
        if self.pelt:
            return self.fine_sheet(outline, color, thick, axis, edge)
        pts = [Vector(p) for p in outline]
        mid = sum(pts, Vector()) / len(pts)
        off = Vector((0, 0, 0))
        off[axis] = thick
        for k in range(len(pts)):
            a, b = pts[k], pts[(k + 1) % len(pts)]
            for s in (-1, 1):
                self.face([a, b, mid + off * s], edge if edge and k % 2 else color)
        return self

    def eye(self, c, r, iris=GLOW, look=(0.35, 0.05, 1), small=False):
        """Dunkles Auge mit farbiger Iris und Lichtpunkt; x-Vorzeichen folgt der Kopfseite. small spart Dreiecke."""
        if self.pelt:
            return self.fine_eye(c, r, iris, look, small)
        s = 1 if c[0] >= 0 else -1
        d = Vector((look[0] * s, look[1], look[2])).normalized()
        cut, first = 1 if small else 0, len(self.faces)
        self.ball(c, r, WHITE, 7 - cut, 5 - cut)
        self.ball(Vector(c) + d * r * 0.42, r * 0.74, iris, 7 - cut, 5 - cut)
        self.ball(Vector(c) + d * r * 0.86, r * 0.42, DARK, 6 - cut, 4)
        self.ball(Vector(c) + d * r * 1.1 + Vector((-0.2 * r, 0.32 * r, 0)), r * 0.17, WHITE, 5 - cut, 4 - cut)
        self.note_eye(c, r, d, first, small)
        return self

    def build(self):
        self.finish()  # Lider und Schattierung, siehe face_sculpt.py
        verts, faces, colors = [], [], []
        if self.pelt:
            verts, faces, colors = self.bake()
            verts = [(p.x, p.z, p.y) for p in verts]
            colors = [(*c, 1.0)[:4] for c in colors]
        for points, color in () if self.pelt else self.faces:
            start = len(verts)
            verts += [(p.x, p.z, p.y) for p in points]
            colors += [(*color, 1.0)[:4]] * len(points)  # eine vierte Zahl ist die Kennung fuer Haut oder Haar
            faces.append(tuple(range(start, start + len(points))))
        mesh = bpy.data.meshes.new(self.name)
        mesh.from_pydata(verts, [], faces)
        layer = mesh.color_attributes.new("Pigment", "FLOAT_COLOR", "POINT")
        for item, color in zip(layer.data, colors):
            item.color = color
        obj = bpy.data.objects.new(self.name, mesh)
        bpy.context.scene.collection.objects.link(obj)
        return obj


SIDES = (-1, 1)


# ---------------------------------------------------------------- Hunde
def dog(name, fur, light, gear, rescue):
    body = Model(name + "Body")
    body.loft(
        [
            ((0, 0.05, -0.56), 0.07, 0.08, fur),
            ((0, 0.05, -0.47), 0.18, 0.19, fur),
            ((0, 0.03, -0.24), 0.20, 0.215, fur),
            ((0, 0.01, 0.02), 0.19, 0.20, fur),
            ((0, 0.02, 0.24), 0.235, 0.26, fur),
            ((0, 0.09, 0.42), 0.20, 0.235, fur),
            ((0, 0.20, 0.53), 0.145, 0.16, fur),
        ],
        10,
        belly=light,
        level=-0.15,
    )
    # Halskrause aus Fellspitzen
    for row, (z, y, r) in enumerate(((0.44, 0.13, 0.20), (0.52, 0.19, 0.16))):
        for k in range(11):
            a = 2 * PI * (k + 0.5 * row) / 11
            d = Vector((math.cos(a), math.sin(a), 0))
            tone = light if d.y < 0.35 else fur
            start = Vector((0, y, z)) + d * r * 0.8
            body.spike(start, start + d * 0.09 + Vector((0, -0.03, -0.17)), 0.062, tone, mix(tone, WHITE, 0.3), 4, 0.5)
    if rescue:
        # Rote Weste mit weissem Kreuz, Rettungslampe und Faesschen
        for z0, z1 in ((-0.17, 0.0), (0.0, 0.17)):
            body.loft([((0, 0.025, z0), 0.225, 0.238, gear), ((0, 0.025, z1), 0.245, 0.262, gear)], 10, belly=mix(gear, DARK, 0.35), level=-0.75, caps=False)
        for z in (-0.17, 0.17):
            body.torus((0, 0.025, z), (0, 0, 1), 0.235 + z * 0.06, 0.016, BRASS, 12, 4, 1.06)
        for s in SIDES:
            body.box((s * 0.246, 0.05, 0.0), (0.02, 0.17, 0.055), WHITE)
            body.box((s * 0.246, 0.05, 0.0), (0.02, 0.055, 0.17), WHITE)
        body.box((0, 0.29, -0.02), (0.13, 0.05, 0.13), STEEL, taper=0.8)
        body.ball((0, 0.335, -0.02), (0.045, 0.05, 0.045), HOT, 7, 5)
        body.loft([((-0.12, -0.13, 0.50), 0.07, 0.07, COPPER), ((-0.06, -0.13, 0.50), 0.092, 0.092, COPPER), ((0.06, -0.13, 0.50), 0.092, 0.092, COPPER), ((0.12, -0.13, 0.50), 0.07, 0.07, COPPER)], 9)
        for x in (-0.062, 0.062):
            body.torus((x, -0.13, 0.50), (1, 0, 0), 0.092, 0.013, BRASS, 10, 4)
        body.port((0, -0.13, 0.592), (0, 0, 1), 0.032)
        for s in SIDES:
            body.tube([(s * 0.10, -0.06, 0.52), (s * 0.17, 0.08, 0.53), (s * 0.15, 0.24, 0.48)], 0.016, DARK)
    else:
        # Zuggeschirr mit leuchtendem Rueckenmodul
        for z, tilt in ((0.14, 0.25), (-0.12, -0.1)):
            body.torus((0, 0.02, z), (0, tilt, 1), 0.222, 0.018, gear, 12, 4, 1.06)
        body.box((0, 0.245, 0.01), (0.09, 0.05, 0.34), gear, taper=0.75)
        body.port((0, 0.272, 0.07), (0, 1, 0), 0.036)
        body.port((0, 0.272, -0.06), (0, 1, 0), 0.025)
        for s in SIDES:
            body.tube([(s * 0.05, 0.24, 0.12), (s * 0.17, 0.15, 0.10), (s * 0.215, 0.04, -0.12), (s * 0.16, 0.12, -0.32)], 0.011, GLOW)

    head = Model(name + "Head")

    def skull(d):
        if d.z > 0.25 and (abs(d.x) > 0.2 or d.y < 0.15):
            return light
        return light if d.y < -0.35 else fur

    head.ball((0, 0.10, 0.10), (0.185, 0.17, 0.18), skull, 10, 7)
    head.loft(
        [((0, 0.055, 0.21), 0.115, 0.10, light), ((0, 0.035, 0.33), 0.08, 0.07, light), ((0, 0.03, 0.42), 0.062, 0.052, light)], 8
    )
    head.ball((0, 0.068, 0.435), (0.036, 0.028, 0.026), DARK, 7, 5)
    head.loft([((0, 0.115, 0.215), 0.032, 0.022, fur), ((0, 0.095, 0.33), 0.026, 0.015, fur), ((0, 0.077, 0.42), 0.02, 0.012, fur)], 6)
    head.snout([(0.055, 0.22, 0.115, 0.10), (0.035, 0.33, 0.08, 0.07), (0.03, 0.415, 0.062, 0.052)], light, ((0, 0.068, 0.435), (0.036, 0.028, 0.026)), cheeks=((0.115, 0.055, 0.17), (0.068, 0.062, 0.065), light), whiskers=True)
    head.pair((0.052, 0.085, 0.27), (0.030, 0.026, 0.060), mix(light, fur, 0.35))  # Tränenfurche
    for s in SIDES:
        head.eye((s * 0.085, 0.135, 0.245), 0.036, (0.35, 0.78, 1.0) if not rescue else (0.86, 0.55, 0.2))
        head.ball((s * 0.075, 0.20, 0.225), (0.032, 0.016, 0.018), light if not rescue else BRASS, 6, 4)
        if rescue:  # Schlappohren
            head.loft([((s * 0.15, 0.22, 0.08), 0.05, 0.03, mix(fur, DARK, 0.35)), ((s * 0.22, 0.13, 0.09), 0.03, 0.065, mix(fur, DARK, 0.35)), ((s * 0.225, 0.0, 0.10), 0.022, 0.04, mix(fur, DARK, 0.45))], 6)
        else:
            head.spike((s * 0.105, 0.20, 0.07), (s * 0.145, 0.40, 0.05), 0.075, fur, mix(fur, DARK, 0.3), 5, 0.55)
            head.spike((s * 0.107, 0.215, 0.092), (s * 0.138, 0.35, 0.074), 0.042, (0.95, 0.66, 0.66), None, 4, 0.4)
    head.torus((0, 0.02, -0.02), (0, 0.45, 1), 0.15, 0.022, gear, 12, 4)
    head.port((0, -0.13, 0.055), (0, -0.4, 1), 0.03)
    head.tube([(0.15, 0.10, -0.01), (0.185, 0.24, -0.05), (0.19, 0.33, -0.07)], [0.012, 0.007, 0.005], STEEL, 4)
    head.ball((0.19, 0.345, -0.073), 0.02, HOT if rescue else GLOW, 6, 4)

    jaw = Model(name + "Jaw")
    jaw.loft([((0, 0, 0), 0.075, 0.028, light), ((0, -0.005, 0.11), 0.058, 0.024, light), ((0, 0, 0.19), 0.038, 0.016, light)], 7)
    jaw.loft([((0, 0.022, 0.03), 0.035, 0.01, (0.98, 0.45, 0.5)), ((0, 0.026, 0.13), 0.034, 0.009, (0.98, 0.45, 0.5)), ((0, 0.018, 0.18), 0.02, 0.007, (0.98, 0.5, 0.55))], 6)

    tail = Model(name + "Tail")
    curl = [(0, 0, 0), (0, 0.13, -0.10), (0, 0.28, -0.12), (0, 0.38, -0.03), (0, 0.38, 0.09), (0, 0.31, 0.14)]
    if rescue:
        curl = [(0, 0, 0), (0, 0.02, -0.14), (0, 0.06, -0.28), (0, 0.14, -0.40), (0, 0.24, -0.47)]
    size = [0.05, 0.085, 0.105, 0.10, 0.075, 0.025] if not rescue else [0.05, 0.075, 0.085, 0.07, 0.02]
    tail.loft([(p, r, r, light if i >= len(curl) - 3 else fur) for i, (p, r) in enumerate(zip(curl, size))], 7)

    leg = Model(name + "Leg")
    leg.loft([((0, 0.09, 0), 0.06, 0.085, fur), ((0, 0.0, 0.0), 0.085, 0.12, fur), ((0, -0.15, 0.0), 0.062, 0.08, fur), ((0, -0.29, 0), 0.045, 0.05, light)], 7)
    paw = Model(name + "Paw")
    paw.loft([((0, 0.03, 0), 0.044, 0.05, light), ((0, -0.13, 0), 0.036, 0.04, light), ((0, -0.24, 0.0), 0.042, 0.046, light)], 7)
    paw.ball((0, -0.275, 0.035), (0.062, 0.042, 0.088), light, 8, 5)
    for x in (-0.03, 0.0, 0.03):
        paw.ball((x, -0.285, 0.112), (0.017, 0.018, 0.02), DARK, 5, 4)
    paw.torus((0, -0.12, 0), (0, 1, 0), 0.041, 0.012, gear, 9, 4)


dog("husky", (0.36, 0.45, 0.62), (0.96, 0.97, 1.0), (1.0, 0.45, 0.16), False)
dog("rescue", (0.80, 0.44, 0.22), (1.0, 0.95, 0.88), (0.95, 0.17, 0.16), True)


# ---------------------------------------------------------------- Eisbaer
def bear():
    fur, shade = (1.0, 0.98, 0.93), (0.76, 0.86, 0.98)
    body = Model("bearBody")
    body.loft(
        [
            ((0, -0.02, -0.95), 0.16, 0.18, fur),
            ((0, 0.02, -0.80), 0.40, 0.40, fur),
            ((0, 0.05, -0.45), 0.50, 0.50, fur),
            ((0, 0.00, -0.05), 0.47, 0.47, fur),
            ((0, 0.06, 0.35), 0.48, 0.52, fur),
            ((0, 0.12, 0.65), 0.38, 0.42, fur),
            ((0, 0.16, 0.90), 0.26, 0.28, fur),
        ],
        12,
        belly=shade,
        level=-0.3,
    )
    for z, r in ((0.70, 0.33), (0.52, 0.42)):
        for k in range(12):
            a = PI + PI * (k + 0.5) / 12
            d = Vector((math.cos(a), math.sin(a), 0))
            start = Vector((0, 0.12, z)) + d * r * 0.85
            body.spike(start, start + d * 0.09 + Vector((0, -0.05, -0.20)), 0.09, shade if k % 2 else fur, None, 4, 0.5)
    # Schulterpanzer aus Kupfer mit Nieten, Leuchtadern und Heizkessel auf dem Ruecken
    for s in SIDES:
        for i, (y, z, w) in enumerate(((0.36, 0.42, 0.34), (0.22, 0.46, 0.30))):
            body.ball((s * (0.36 + 0.07 * i), y, z), (0.16, 0.15, w * 0.72), mix(COPPER, BRASS, i * 0.4), 9, 6)
        for k in range(4):
            body.ball((s * 0.535, 0.24, 0.30 + k * 0.10), 0.021, BRASS, 5, 4)
        body.tube([(s * 0.42, 0.36, 0.18), (s * 0.49, 0.16, -0.05), (s * 0.485, 0.24, -0.35), (s * 0.44, 0.10, -0.66)], 0.018, GLOW)
        body.tube([(s * 0.485, 0.24, -0.35), (s * 0.505, 0.02, -0.48)], 0.015, GLOW)
    body.box((0, 0.53, -0.28), (0.34, 0.14, 0.42), STEEL, taper=0.78)
    body.port((0, 0.612, -0.20), (0, 1, 0), 0.078)
    for x in (-0.09, 0.09):
        body.tube([(x, 0.56, -0.42), (x, 0.74, -0.46)], [0.035, 0.045], COPPER, 7)
        body.torus((x, 0.745, -0.462), (0, 1, 0), 0.043, 0.012, BRASS, 8, 4)
    body.ball((0, 0.10, -0.98), (0.08, 0.08, 0.09), fur, 7, 5)

    head = Model("bearHead")
    head.loft([((0, 0.0, -0.12), 0.24, 0.24, fur), ((0, 0.05, 0.10), 0.25, 0.235, fur), ((0, 0.05, 0.27), 0.20, 0.18, fur), ((0, 0.01, 0.40), 0.125, 0.115, fur), ((0, -0.005, 0.55), 0.095, 0.082, fur)], 10, belly=shade, level=-0.5)
    head.ball((0, 0.045, 0.57), (0.06, 0.045, 0.04), DARK, 7, 5)
    head.snout([(0.05, 0.27, 0.20, 0.18), (0.01, 0.40, 0.125, 0.115), (-0.005, 0.54, 0.095, 0.082)], fur, ((0, 0.045, 0.57), (0.06, 0.045, 0.04)), cheeks=((0.185, 0.02, 0.16), (0.085, 0.10, 0.11), mix(fur, WHITE, 0.2)), whiskers=True)
    head.loft([((0, 0.215, 0.20), 0.055, 0.030, fur), ((0, 0.130, 0.38), 0.045, 0.028, fur), ((0, 0.075, 0.54), 0.036, 0.018, fur)], 7)  # Nasenrücken
    for s in SIDES:
        head.ball((s * 0.19, 0.25, 0.02), (0.085, 0.09, 0.045), fur, 8, 5)
        head.ball((s * 0.192, 0.25, 0.045), (0.048, 0.052, 0.03), (0.42, 0.50, 0.66), 7, 4)
        head.eye((s * 0.115, 0.15, 0.30), 0.036, (0.25, 0.65, 0.95))
        head.box((s * 0.115, 0.205, 0.30), (0.10, 0.026, 0.05), shade, (0.2, 0, s * -0.35))
        for z in (0.44, 0.50):
            head.spike((s * 0.06, -0.06, z), (s * 0.058, -0.125, z + 0.005), 0.016, WHITE, None, 4)
    head.torus((0, 0.0, -0.10), (0, 0.15, 1), 0.245, 0.03, COPPER, 14, 5)
    head.port((0, -0.235, -0.055), (0, -1, 0.7), 0.05)
    head.box((0.21, 0.10, 0.10), (0.05, 0.13, 0.12), STEEL)
    head.port((0.24, 0.10, 0.10), (1, 0, 0), 0.036, HOT)

    jaw = Model("bearJaw")
    jaw.loft([((0, 0, 0), 0.13, 0.05, shade), ((0, -0.01, 0.17), 0.095, 0.045, fur), ((0, 0.0, 0.29), 0.06, 0.03, fur)], 8)
    jaw.loft([((0, 0.042, 0.04), 0.06, 0.014, (0.95, 0.42, 0.48)), ((0, 0.045, 0.24), 0.045, 0.012, (0.95, 0.42, 0.48))], 6)
    for s in SIDES:
        for z in (0.20, 0.26):
            jaw.spike((s * 0.05, 0.02, z), (s * 0.052, 0.085, z + 0.004), 0.014, WHITE, None, 4)

    leg = Model("bearLeg")
    leg.loft([((0, 0.20, 0), 0.13, 0.19, fur), ((0, 0.03, 0), 0.185, 0.24, fur), ((0, -0.20, 0), 0.155, 0.18, fur), ((0, -0.43, 0), 0.125, 0.135, shade)], 9)
    paw = Model("bearPaw")
    paw.loft([((0, 0.05, 0), 0.125, 0.135, fur), ((0, -0.18, 0), 0.115, 0.12, fur), ((0, -0.33, 0.01), 0.135, 0.145, shade)], 9)
    paw.ball((0, -0.36, 0.07), (0.165, 0.085, 0.21), fur, 9, 6)
    paw.torus((0, -0.14, 0), (0, 1, 0), 0.12, 0.024, COPPER, 10, 4)
    for x in (-0.10, -0.035, 0.035, 0.10):
        paw.spike((x, -0.37, 0.24), (x * 1.1, -0.42, 0.34), 0.026, DARK, STEEL, 4)


bear()


# ---------------------------------------------------------------- Kragenechse
def lizard():
    skin, stripe, belly = (0.20, 0.82, 0.38), (0.04, 0.50, 0.44), (0.98, 0.88, 0.45)
    body = Model("lizardBody")
    body.loft(
        [
            ((0, 0.0, -0.36), 0.075, 0.065, skin),
            ((0, 0.01, -0.25), 0.115, 0.085, stripe),
            ((0, 0.02, -0.14), 0.135, 0.10, skin),
            ((0, 0.02, -0.03), 0.145, 0.105, stripe),
            ((0, 0.02, 0.08), 0.14, 0.10, skin),
            ((0, 0.02, 0.19), 0.12, 0.09, stripe),
            ((0, 0.03, 0.29), 0.08, 0.07, skin),
            ((0, 0.045, 0.36), 0.065, 0.06, skin),
        ],
        9,
        belly=belly,
        level=-0.3,
    )
    for k in range(6):
        z = -0.27 + k * 0.10
        body.spike((0, 0.085, z), (0, 0.19 - abs(k - 2.5) * 0.012, z - 0.06), 0.042, COPPER, BRASS, 4, 0.35)
    for s in SIDES:
        for k in range(5):
            body.ball((s * (0.128 - abs(k - 2) * 0.006), 0.045, -0.22 + k * 0.10), 0.017, GLOW, 5, 4)

    head = Model("lizardHead")
    head.loft([((0, 0.0, -0.05), 0.07, 0.065, skin), ((0, 0.025, 0.06), 0.105, 0.075, skin), ((0, 0.015, 0.17), 0.085, 0.052, skin), ((0, 0.0, 0.27), 0.045, 0.03, stripe)], 9, belly=belly, level=-0.45)
    head.snout([(0.02, 0.10, 0.100, 0.068), (0.015, 0.17, 0.085, 0.052), (0.002, 0.255, 0.052, 0.034)], skin, lip=mix(skin, belly, 0.45), cheeks=((0.082, 0.0, 0.02), (0.045, 0.040, 0.060), mix(skin, stripe, 0.4)))
    head.crease([(0.035, 0.088, 0.12), (0.030, 0.066, 0.18), (0.022, 0.038, 0.245)], [0.012, 0.010, 0.006], mix(skin, WHITE, 0.18))
    for k in range(4):  # Schuppenkamm auf der Stirn
        head.ball((0, 0.098 - 0.012 * k, 0.045 + 0.038 * k), (0.017 - 0.002 * k, 0.012, 0.018), stripe, 6, 4)
    for s in SIDES:
        head.torus((s * 0.085, 0.075, 0.075), (s, 0.55, 0.35), 0.042, 0.014, BRASS, 9, 4)
        head.eye((s * 0.088, 0.078, 0.078), 0.04, (1.0, 0.72, 0.15), (0.9, 0.25, 0.5))
        head.ball((s * 0.022, 0.03, 0.255), 0.01, DARK, 5, 4)
    head.spike((0, 0.085, 0.0), (0, 0.19, -0.07), 0.04, COPPER, HOT, 4, 0.4)

    jaw = Model("lizardJaw")
    jaw.loft([((0, 0, 0), 0.085, 0.024, belly), ((0, 0, 0.12), 0.066, 0.02, belly), ((0, 0.005, 0.22), 0.034, 0.012, belly)], 7)
    jaw.loft([((0, 0.02, 0.02), 0.03, 0.007, (1, 0.3, 0.45)), ((0, 0.024, 0.20), 0.016, 0.005, (1, 0.3, 0.45))], 5)

    frill = Model("lizardFrill")
    ribs, reach = 13, 0.34
    edge = []
    for k in range(ribs):
        a = -0.62 + (PI + 1.24) * k / (ribs - 1)
        r = reach * (1.0 if k % 2 == 0 else 0.86)
        edge.append(Vector((math.cos(a) * r, math.sin(a) * r, -0.07)))
    for k in range(ribs - 1):
        inner_a, inner_b = edge[k] * 0.22, edge[k + 1] * 0.22
        inner_a.z = inner_b.z = 0.02
        mid_a, mid_b = inner_a.lerp(edge[k], 0.6), inner_b.lerp(edge[k + 1], 0.6)
        frill.face([inner_a, inner_b, mid_b, mid_a], (1.0, 0.62, 0.12) if k % 2 else (1.0, 0.50, 0.10))
        frill.face([mid_a, mid_b, edge[k + 1], edge[k]], (0.96, 0.20, 0.32) if k % 2 else (0.85, 0.12, 0.42))
    for k in range(0, ribs, 2):
        frill.tube([edge[k] * 0.22 + Vector((0, 0, 0.035)), edge[k] + Vector((0, 0, 0.008))], [0.013, 0.006], GLOW, 4)
        frill.ball(edge[k], 0.017, GLOW, 5, 4)

    tail = Model("lizardTail")
    tail.loft([((0, 0, 0.02), 0.075, 0.065, skin), ((0, 0, -0.09), 0.068, 0.058, stripe), ((0, 0, -0.18), 0.062, 0.052, skin), ((0, 0, -0.27), 0.056, 0.047, skin)], 8, belly=belly, level=-0.5)
    tail.spike((0, 0.04, -0.09), (0, 0.105, -0.14), 0.03, COPPER, BRASS, 4, 0.4)
    tail.spike((0, 0.035, -0.20), (0, 0.09, -0.25), 0.026, COPPER, BRASS, 4, 0.4)

    leg = Model("lizardLeg")  # zeigt nach rechts (+x), Fuss am Boden bei y = -0.22
    leg.loft([((-0.02, 0, 0), 0.05, 0.05, skin), ((0.10, 0.045, 0), 0.042, 0.045, stripe), ((0.17, 0.02, 0.01), 0.034, 0.036, skin), ((0.19, -0.10, 0.03), 0.026, 0.028, skin), ((0.20, -0.205, 0.04), 0.024, 0.024, skin)], 7)
    for a in (-0.5, 0.05, 0.6):
        leg.spike((0.20, -0.205, 0.04), (0.20 + 0.10 * math.sin(a + 0.4), -0.215, 0.04 + 0.10 * math.cos(a + 0.4)), 0.02, stripe, DARK, 4, 0.7)


lizard()


# ---------------------------------------------------------------- Affe
def monkey(name="monkey", fur=(0.62, 0.34, 0.17), dark=(0.40, 0.21, 0.14), skin=(1.0, 0.77, 0.56), crest=True):
    """Affe. Den Erfinder-Affen baut build_tale_models.py daraus."""
    body = Model(name + "Body")
    body.loft([((0, -0.20, -0.02), 0.09, 0.09, dark), ((0, -0.12, 0.0), 0.155, 0.14, fur), ((0, 0.02, 0.01), 0.15, 0.13, fur), ((0, 0.16, 0.0), 0.165, 0.13, fur), ((0, 0.25, 0.0), 0.10, 0.09, fur)], 9)
    body.ball((0, 0.0, 0.075), (0.105, 0.155, 0.08), skin, 8, 6)
    # Kleiner Raketenrucksack
    body.box((0, 0.06, -0.145), (0.13, 0.17, 0.06), STEEL, taper=0.85)
    for s in SIDES:
        body.loft([((s * 0.075, -0.07, -0.18), 0.036, 0.036, DARK), ((s * 0.075, -0.03, -0.18), 0.045, 0.045, COPPER), ((s * 0.075, 0.12, -0.18), 0.045, 0.045, COPPER), ((s * 0.075, 0.18, -0.18), 0.018, 0.018, BRASS)], 8)
        body.tube([(s * 0.10, 0.20, -0.09), (s * 0.12, 0.16, 0.10), (s * 0.13, -0.02, 0.10), (s * 0.12, -0.06, -0.09)], 0.014, DARK, 4)
    body.port((0, 0.07, -0.178), (0, 0, -1), 0.032)

    head = Model(name + "Head")
    head.ball((0, 0.13, 0.0), (0.175, 0.165, 0.16), fur, 10, 7)
    head.ball((0, 0.115, 0.065), (0.135, 0.115, 0.115), skin, 9, 6)
    head.ball((0, 0.05, 0.135), (0.09, 0.062, 0.075), mix(skin, WHITE, 0.25), 8, 6)
    # Lippen, Wangen, Stirnwulst und Nasenrücken
    head.tube([(-0.066, 0.052, 0.182), (-0.036, 0.034, 0.206), (0, 0.030, 0.212), (0.036, 0.034, 0.206), (0.066, 0.052, 0.182)], [0.003, 0.006, 0.006, 0.006, 0.003], DARK, 5)
    head.tube([(-0.046, 0.022, 0.194), (0, 0.012, 0.207), (0.046, 0.022, 0.194)], [0.008, 0.014, 0.008], mix(skin, (0.8, 0.35, 0.3), 0.3), 6)
    head.pair((0.098, 0.088, 0.128), (0.040, 0.034, 0.036), mix(skin, WHITE, 0.12))
    head.loft([((0, 0.175, 0.170), 0.020, 0.014, skin), ((0, 0.125, 0.196), 0.024, 0.018, skin), ((0, 0.092, 0.206), 0.036, 0.018, mix(skin, DARK, 0.12))], 7)
    head.loft([((-0.125, 0.195, 0.115), 0.014, 0.014, fur), ((-0.06, 0.222, 0.150), 0.024, 0.022, fur), ((0, 0.208, 0.162), 0.020, 0.018, fur), ((0.06, 0.222, 0.150), 0.024, 0.022, fur), ((0.125, 0.195, 0.115), 0.014, 0.014, fur)], 6)
    for s in SIDES:
        head.ball((s * 0.022, 0.082, 0.205), 0.009, DARK, 5, 4)
        head.ball((s * 0.185, 0.13, -0.005), (0.035, 0.075, 0.065), fur, 8, 5)
        head.ball((s * 0.20, 0.13, 0.012), (0.022, 0.05, 0.045), skin, 7, 4)
        # Messing-Fliegerbrille
        head.torus((s * 0.068, 0.155, 0.155), (s * 0.25, 0.1, 1), 0.052, 0.017, BRASS, 10, 5)
        head.eye((s * 0.068, 0.155, 0.138), 0.042, (0.95, 0.55, 0.12), (0.1, 0, 1))
    head.torus((0, 0.155, 0.0), (0, 1, 0.08), 0.172, 0.017, DARK, 14, 4)
    for x, z, h in ((-0.045, 0.02, 0.10), (0.0, 0.03, 0.15), (0.045, 0.02, 0.10)) if crest else ():
        head.spike((x, 0.27, z), (x * 1.6, 0.27 + h, z - 0.07), 0.042, dark, (0.95, 0.55, 0.18), 4, 0.6)

    jaw = Model(name + "Jaw")
    jaw.ball((0, -0.004, 0.055), (0.07, 0.03, 0.062), skin, 7, 5)
    jaw.ball((0, 0.012, 0.055), (0.052, 0.022, 0.048), (0.75, 0.18, 0.24), 7, 4)
    for s in SIDES:
        jaw.spike((s * 0.035, 0.02, 0.095), (s * 0.036, 0.055, 0.10), 0.01, WHITE, None, 4)

    arm = Model(name + "Arm")
    arm.loft([((0, 0.05, 0), 0.05, 0.05, fur), ((0, -0.04, 0), 0.058, 0.058, fur), ((0, -0.26, 0), 0.036, 0.036, fur)], 7)
    hand = Model(name + "Hand")
    hand.loft([((0, 0.03, 0), 0.036, 0.036, fur), ((0, -0.13, 0), 0.044, 0.044, dark), ((0, -0.23, 0), 0.03, 0.03, dark)], 7)
    hand.torus((0, -0.19, 0), (0, 1, 0), 0.036, 0.013, BRASS, 9, 4)
    hand.ball((0, -0.27, 0.01), (0.042, 0.045, 0.036), skin, 7, 5)
    for x in (-0.026, 0.0, 0.026):
        hand.tube([(x, -0.29, 0.015), (x * 1.3, -0.335, 0.03), (x * 1.3, -0.35, 0.06)], [0.014, 0.012, 0.008], skin, 4)
    hand.tube([(0.035, -0.26, 0.02), (0.06, -0.285, 0.04)], [0.013, 0.008], skin, 4)

    leg = Model(name + "Leg")
    leg.loft([((0, 0.05, 0), 0.06, 0.07, fur), ((0, -0.04, 0), 0.072, 0.085, fur), ((0, -0.21, 0), 0.042, 0.045, fur)], 7)
    foot = Model(name + "Foot")
    foot.loft([((0, 0.02, 0), 0.042, 0.045, fur), ((0, -0.12, 0), 0.032, 0.034, dark), ((0, -0.19, 0), 0.032, 0.034, skin)], 7)
    foot.ball((0, -0.205, 0.05), (0.042, 0.024, 0.085), skin, 7, 5)

    tail = Model(name + "Tail")
    pts = [(0, 0, 0), (0, 0.02, -0.14), (0, 0.10, -0.27), (0, 0.24, -0.33), (0, 0.38, -0.30), (0, 0.46, -0.20), (0, 0.44, -0.10), (0, 0.36, -0.09), (0, 0.33, -0.15)]
    tail.loft([(p, r, r, fur if i % 3 else dark) for i, (p, r) in enumerate(zip(pts, (0.034, 0.034, 0.033, 0.032, 0.03, 0.027, 0.024, 0.02, 0.01)))], 6)
    tail.torus((0, 0.31, -0.32), (0, 1, 0.1), 0.031, 0.011, BRASS, 8, 4)


monkey()


# ---------------------------------------------------------------- Hai
def shark():
    back, belly, seam = (0.20, 0.42, 0.62), (0.90, 0.96, 1.0), (0.12, 0.28, 0.46)
    body = Model("sharkBody")
    body.loft(
        [
            ((0, 0.0, -0.42), 0.27, 0.30, back),
            ((0, 0.0, -0.10), 0.34, 0.36, back),
            ((0, 0.0, 0.25), 0.36, 0.38, back),
            ((0, 0.01, 0.60), 0.33, 0.34, back),
            ((0, 0.09, 0.72), 0.31, 0.24, back),
            ((0, 0.11, 0.90), 0.26, 0.18, back),
            ((0, 0.12, 1.12), 0.18, 0.12, back),
            ((0, 0.115, 1.28), 0.06, 0.045, back),
        ],
        11,
        belly=belly,
        level=-0.25,
        pattern=lambda i, k, h, c: (0.70, 0.14, 0.24) if i >= 4 and h < -0.55 else None,
    )
    # Rueckenflosse: ragt etwa 55 cm aus dem Wasser
    fin = [(0, 0.28, 0.42), (0, 0.55, 0.26), (0, 0.80, 0.06), (0, 0.93, -0.16), (0, 0.86, -0.16), (0, 0.62, -0.10), (0, 0.45, -0.16), (0, 0.28, -0.26)]
    body.sheet(fin, back, 0.055, 0, seam)
    body.tube([(0, 0.30, 0.44), (0, 0.56, 0.28), (0, 0.81, 0.075), (0, 0.94, -0.15)], [0.03, 0.026, 0.022, 0.014], COPPER, 5)
    body.tube([(0, 0.40, 0.18), (0, 0.60, 0.06), (0, 0.76, -0.06)], 0.062, GLOW, 4)
    body.torus((0, 0.0, 0.42), (0, 0, 1), 0.362, 0.022, COPPER, 14, 4, 1.04)
    body.torus((0, 0.0, -0.18), (0, 0, 1), 0.335, 0.02, COPPER, 14, 4, 1.05)
    for s in SIDES:
        body.eye((s * 0.255, 0.11, 0.86), 0.05, HOT, (1.4, 0.1, 0.6))
        body.box((s * 0.24, 0.175, 0.88), (0.05, 0.03, 0.15), seam, (0.1, s * -0.35, s * 0.4))
        for k in range(3):
            body.box((s * 0.355, 0.0, 0.32 - k * 0.09), (0.03, 0.20, 0.025), GLOW, (0, 0, 0))
        body.port((s * 0.345, 0.10, -0.02), (s, 0.25, 0), 0.055)
        for k in range(6):
            body.spike((s * (0.24 - k * 0.030), -0.005 + k * 0.010, 0.80 + k * 0.060), (s * (0.23 - k * 0.030), -0.10 + k * 0.008, 0.81 + k * 0.060), 0.030, WHITE, None, 4)

    jaw = Model("sharkJaw")
    jaw.loft([((0, -0.10, -0.10), 0.29, 0.13, belly), ((0, -0.08, 0.08), 0.26, 0.10, belly), ((0, -0.05, 0.26), 0.20, 0.07, belly), ((0, -0.02, 0.40), 0.10, 0.035, belly)], 9)
    jaw.loft([((0, 0.018, 0.0), 0.21, 0.02, (0.90, 0.30, 0.40)), ((0, 0.02, 0.30), 0.13, 0.018, (0.90, 0.30, 0.40))], 8)
    for s in SIDES:
        for k in range(4):
            jaw.spike((s * (0.235 - k * 0.038), 0.005, 0.07 + k * 0.085), (s * (0.225 - k * 0.038), 0.095, 0.075 + k * 0.085), 0.028, WHITE, None, 4)

    tail = Model("sharkTail")
    tail.loft([((0, 0, 0.06), 0.27, 0.30, back), ((0, 0, -0.20), 0.20, 0.22, back), ((0, 0.01, -0.48), 0.115, 0.13, back), ((0, 0.03, -0.70), 0.055, 0.075, back)], 10, belly=belly, level=-0.35)
    tail.spike((0, 0.20, -0.22), (0, 0.36, -0.42), 0.075, seam, back, 4, 0.3)
    tail.torus((0, 0.01, -0.46), (0, 0, 1), 0.125, 0.018, COPPER, 10, 4, 1.1)
    fluke = Model("sharkFluke")
    fluke.sheet([(0, 0.05, 0.05), (0, 0.30, -0.18), (0, 0.55, -0.42), (0, 0.36, -0.34), (0, 0.04, -0.20), (0, -0.22, -0.30), (0, -0.34, -0.34), (0, -0.16, -0.12), (0, -0.04, 0.05)], back, 0.045, 0, seam)
    fluke.tube([(0, 0.07, 0.05), (0, 0.31, -0.165), (0, 0.55, -0.415)], [0.025, 0.02, 0.012], COPPER, 5)
    fin2 = Model("sharkFin")  # Brustflosse nach rechts
    fin2.sheet([(0, 0, 0.14), (0.26, -0.05, 0.02), (0.52, -0.12, -0.20), (0.30, -0.06, -0.16), (0, 0, -0.14)], back, 0.03, 1, seam)


shark()


# ---------------------------------------------------------------- Skorpion
def scorpion():
    shell, plate, edge = (0.46, 0.13, 0.30), (0.62, 0.20, 0.34), (0.98, 0.56, 0.24)
    body = Model("scorpBody")
    body.loft([((0, -0.01, -0.40), 0.10, 0.06, shell), ((0, 0.0, -0.28), 0.20, 0.09, shell), ((0, 0.0, 0.0), 0.255, 0.11, shell), ((0, 0.0, 0.24), 0.22, 0.10, shell), ((0, 0.0, 0.40), 0.13, 0.07, shell)], 10, belly=mix(shell, DARK, 0.5), level=-0.3)
    for k in range(5):  # ueberlappende Rueckenplatten
        z, w = 0.26 - k * 0.145, (0.20, 0.235, 0.24, 0.205, 0.14)[k]
        body.loft([((0, 0.035, z + 0.06), w * 0.92, 0.085, plate), ((0, 0.045, z - 0.03), w, 0.098, plate), ((0, 0.045, z - 0.085), w * 1.03, 0.10, edge)], 10, caps=False)
    for k in range(4):
        body.box((0, 0.133, 0.20 - k * 0.145), (0.075 - k * 0.008, 0.026, 0.05), GLOW, taper=0.7)
    for s in SIDES:
        body.eye((s * 0.055, 0.105, 0.36), 0.032, HOT, (0.2, 0.25, 1))
        body.ball((s * 0.115, 0.07, 0.36), 0.017, HOT, 5, 4)
        body.spike((s * 0.045, -0.01, 0.40), (s * 0.02, -0.05, 0.50), 0.034, edge, DARK, 4)

    leg = Model("scorpLeg")  # nach rechts, Fuss bei y = -0.30
    leg.loft([((0, 0, 0), 0.034, 0.034, shell), ((0.14, 0.11, 0), 0.036, 0.036, plate), ((0.27, 0.13, 0), 0.028, 0.028, plate), ((0.36, -0.06, 0), 0.02, 0.02, edge), ((0.42, -0.30, 0), 0.006, 0.006, DARK)], 6)
    leg.ball((0.27, 0.135, 0), 0.036, COPPER, 6, 4)

    arm = Model("scorpArm")  # Schulter -> Ellbogen nach vorne (+z)
    arm.loft([((0, 0, 0), 0.045, 0.045, shell), ((0, 0.03, 0.13), 0.052, 0.052, plate), ((0, 0.0, 0.27), 0.04, 0.04, plate)], 7)
    arm.ball((0, 0, 0.28), 0.05, COPPER, 7, 5)
    claw = Model("scorpClaw")
    claw.loft([((0, 0, 0), 0.04, 0.045, plate), ((0.0, 0.01, 0.09), 0.095, 0.08, plate), ((0.0, 0.01, 0.20), 0.10, 0.075, plate), ((0.05, 0.01, 0.28), 0.045, 0.045, edge), ((0.045, 0.01, 0.38), 0.03, 0.03, edge), ((0.005, 0.01, 0.46), 0.006, 0.006, DARK)], 7)
    claw.port((0.0, 0.082, 0.14), (0, 1, 0), 0.034)
    finger = Model("scorpFinger")
    finger.loft([((0, 0, 0), 0.036, 0.04, edge), ((-0.025, 0, 0.09), 0.032, 0.032, edge), ((-0.015, 0, 0.18), 0.022, 0.024, edge), ((0.03, 0, 0.25), 0.005, 0.005, DARK)], 6)

    tail = Model("scorpTail")  # ein Glied, entlang +y
    tail.loft([((0, -0.01, 0), 0.055, 0.055, shell), ((0, 0.04, 0), 0.078, 0.078, plate), ((0, 0.13, 0), 0.07, 0.07, plate), ((0, 0.175, 0), 0.05, 0.05, edge)], 7)
    tail.box((0, 0.08, -0.07), (0.035, 0.07, 0.025), GLOW)
    sting = Model("scorpSting")
    sting.ball((0, 0.07, 0), (0.085, 0.10, 0.085), HOT, 8, 6)
    sting.torus((0, 0.045, 0), (0, 1, 0), 0.08, 0.018, COPPER, 9, 4)
    sting.torus((0, 0.105, 0), (0, 1, 0), 0.077, 0.016, COPPER, 9, 4)
    sting.loft([((0, 0.14, 0), 0.05, 0.05, shell), ((0, 0.20, 0.03), 0.034, 0.034, shell), ((0, 0.25, 0.10), 0.02, 0.02, edge), ((0, 0.25, 0.19), 0.003, 0.003, WHITE)], 6)


scorpion()


# ---------------------------------------------------------------- Schlange
def snake():
    sand, band, belly = (0.98, 0.66, 0.24), (0.10, 0.42, 0.48), (1.0, 0.92, 0.70)
    for name, main, dots in (("snakeSegA", sand, True), ("snakeSegB", band, False)):
        seg = Model(name)
        seg.loft([((0, 0, 0.11), 0.092, 0.080, main), ((0, 0, 0.0), 0.106, 0.092, main), ((0, 0, -0.11), 0.092, 0.080, main)], 9, belly=belly, level=-0.45)
        if dots:
            for s in SIDES:
                seg.ball((s * 0.075, 0.062, 0), (0.026, 0.022, 0.045), band, 6, 4)
        else:
            seg.box((0, 0.088, 0), (0.05, 0.022, 0.10), GLOW, taper=0.7)
            seg.torus((0, 0, 0.075), (0, 0, 1), 0.098, 0.011, COPPER, 10, 4, 0.9)
            seg.torus((0, 0, -0.075), (0, 0, 1), 0.098, 0.011, COPPER, 10, 4, 0.9)

    head = Model("snakeHead")
    head.loft([((0, 0, -0.06), 0.085, 0.075, sand), ((0, 0.015, 0.05), 0.125, 0.08, sand), ((0, 0.015, 0.16), 0.11, 0.065, sand), ((0, 0.005, 0.26), 0.06, 0.035, sand)], 9, belly=belly, level=-0.5)
    head.snout([(0.015, 0.08, 0.120, 0.075), (0.015, 0.16, 0.11, 0.065), (0.006, 0.25, 0.066, 0.038)], sand, lip=mix(sand, belly, 0.5), low=0.36)
    head.pair((0.088, 0.035, 0.02), (0.050, 0.045, 0.070), mix(sand, band, 0.35))
    head.crease([(0.058, 0.074, 0.165), (0.045, 0.052, 0.215), (0.030, 0.036, 0.250)], [0.012, 0.010, 0.006], mix(sand, WHITE, 0.2))
    head.sheet([(0, 0.105, -0.04), (0.055, 0.10, 0.05), (0, 0.085, 0.20), (-0.055, 0.10, 0.05)], band, 0.02, 1)
    for s in SIDES:
        head.eye((s * 0.092, 0.05, 0.125), 0.034, HOT, (0.8, 0.2, 0.7))
        head.box((s * 0.085, 0.088, 0.125), (0.055, 0.02, 0.09), band, (0.1, 0, s * -0.4))
        head.spike((s * 0.04, -0.02, 0.20), (s * 0.038, -0.105, 0.20), 0.014, WHITE, None, 4)
        head.ball((s * 0.02, 0.022, 0.262), 0.008, DARK, 4, 3)
    jaw = Model("snakeJaw")
    jaw.loft([((0, 0, 0), 0.095, 0.022, belly), ((0, 0, 0.13), 0.075, 0.02, belly), ((0, 0.004, 0.22), 0.04, 0.012, belly)], 7)
    jaw.loft([((0, 0.02, 0.01), 0.055, 0.008, (0.9, 0.25, 0.35)), ((0, 0.02, 0.17), 0.035, 0.006, (0.9, 0.25, 0.35))], 6)
    tongue = Model("snakeTongue")
    tongue.tube([(0, 0, 0), (0, 0.005, 0.12)], 0.009, (1, 0.2, 0.35), 4)
    for s in SIDES:
        tongue.tube([(0, 0.005, 0.12), (s * 0.03, 0.02, 0.19)], [0.008, 0.003], (1, 0.2, 0.35), 4)
    hood = Model("snakeHood")
    for s in SIDES:
        outline = [(0, 0.10, 0.0), (s * 0.13, 0.12, -0.01), (s * 0.23, 0.0, -0.02), (s * 0.21, -0.16, -0.02), (s * 0.09, -0.30, 0.0), (0, -0.30, 0.0)]
        hood.sheet(outline, sand, 0.028, 2, mix(sand, EMBER, 0.45))
        hood.port((s * 0.125, -0.05, 0.035), (0, 0, 1), 0.045)
        hood.port((s * 0.125, -0.05, -0.045), (0, 0, -1), 0.045)
    rattle = Model("snakeRattle")
    for k in range(5):
        rattle.ball((0, 0.02 * k, -0.05 * k), (0.052 - k * 0.006, 0.045 - k * 0.005, 0.034), HOT if k % 2 else COPPER, 7, 5)


snake()


# ---------------------------------------------------------------- Feuer-Dino
def dino():
    hide, dark, belly = (0.88, 0.25, 0.14), (0.40, 0.11, 0.15), (1.0, 0.74, 0.34)
    body = Model("dinoBody")
    body.loft(
        [
            ((0, 0.02, -0.55), 0.19, 0.21, hide),
            ((0, 0.02, -0.30), 0.29, 0.32, hide),
            ((0, 0.0, 0.0), 0.31, 0.35, hide),
            ((0, 0.04, 0.28), 0.26, 0.30, hide),
            ((0, 0.16, 0.46), 0.19, 0.22, hide),
            ((0, 0.34, 0.56), 0.145, 0.16, hide),
            ((0, 0.50, 0.62), 0.125, 0.135, hide),
        ],
        11,
        belly=belly,
        level=-0.4,
        pattern=lambda i, k, h, c: dark if h > 0.75 else None,
    )
    crest = ((-0.46, 0.21, 0.22), (-0.28, 0.32, 0.32), (-0.07, 0.35, 0.38), (0.14, 0.33, 0.33), (0.32, 0.38, 0.27), (0.42, 0.52, 0.21))
    for z, y, h in crest:  # gluehender Rueckenkamm
        body.sheet([(0, y - 0.05, z + 0.12), (0, y + h * 0.55, z + 0.07), (0, y + h, z - 0.08), (0, y + h * 0.4, z - 0.12), (0, y - 0.05, z - 0.11)], EMBER, 0.045, 0, (1.0, 0.66, 0.14))
        body.tube([(0, y, z), (0, y + h * 0.72, z - 0.04)], [0.052, 0.02], HOT, 4)
    for s in SIDES:  # Lavarisse, Kupferplatten und Brennkammer-Bullauge
        body.tube([(s * 0.255, 0.20, 0.24), (s * 0.315, 0.06, 0.08), (s * 0.30, 0.10, -0.12), (s * 0.27, 0.0, -0.36)], 0.017, HOT, 4)
        body.tube([(s * 0.315, 0.06, 0.08), (s * 0.29, -0.12, 0.02)], 0.014, HOT, 4)
        body.ball((s * 0.235, 0.16, 0.30), (0.09, 0.15, 0.15), COPPER, 8, 6)
        body.port((s * 0.325, 0.16, 0.30), (s, 0.1, 0.2), 0.05, HOT)
    body.torus((0, 0.40, 0.585), (0, 0.9, 0.45), 0.14, 0.024, BRASS, 12, 5)

    head = Model("dinoHead")
    head.loft([((0, 0.02, -0.12), 0.13, 0.13, hide), ((0, 0.07, 0.04), 0.185, 0.17, hide), ((0, 0.07, 0.20), 0.165, 0.135, hide), ((0, 0.05, 0.38), 0.12, 0.095, hide), ((0, 0.035, 0.53), 0.085, 0.06, dark)], 10, belly=(0.62, 0.14, 0.12), level=-0.55)
    head.pair((0.130, 0.045, 0.02), (0.075, 0.090, 0.110), mix(hide, dark, 0.3))  # Kaumuskeln
    head.crease([(0.085, 0.170, 0.25), (0.078, 0.140, 0.37), (0.062, 0.100, 0.47)], [0.026, 0.022, 0.012], mix(hide, WHITE, 0.14))
    head.crease([(0.158, -0.010, 0.17), (0.122, -0.012, 0.36), (0.088, -0.006, 0.51)], [0.014, 0.018, 0.014], mix(hide, dark, 0.55))  # Lefzen
    for k in range(3):
        head.crease([(0.100 - 0.010 * k, 0.105, 0.36 + 0.045 * k), (0.112 - 0.012 * k, 0.060, 0.35 + 0.045 * k)], 0.006, dark)
    for s in SIDES:
        head.eye((s * 0.15, 0.135, 0.13), 0.045, HOT, (1.0, 0.15, 0.75))
        head.box((s * 0.145, 0.195, 0.13), (0.09, 0.04, 0.17), dark, (0.22, 0, s * -0.35))
        head.spike((s * 0.12, 0.20, 0.0), (s * 0.21, 0.40, -0.20), 0.055, COPPER, HOT, 5)
        head.ball((s * 0.05, 0.085, 0.50), 0.02, HOT, 5, 4)
        for k in range(5):
            head.spike((s * (0.125 - k * 0.013), -0.02, 0.18 + k * 0.075), (s * (0.122 - k * 0.013), -0.085, 0.185 + k * 0.075), 0.02, WHITE, None, 4)
    head.spike((0, 0.15, 0.36), (0, 0.31, 0.33), 0.05, COPPER, HOT, 5, 0.6)

    jaw = Model("dinoJaw")
    jaw.loft([((0, 0, 0), 0.14, 0.06, belly), ((0, -0.01, 0.20), 0.115, 0.05, belly), ((0, 0.0, 0.42), 0.075, 0.032, hide)], 9)
    jaw.loft([((0, 0.045, 0.0), 0.09, 0.02, HOT), ((0, 0.042, 0.20), 0.07, 0.016, EMBER), ((0, 0.03, 0.36), 0.045, 0.012, EMBER)], 7)
    for s in SIDES:
        for k in range(4):
            jaw.spike((s * (0.105 - k * 0.012), 0.02, 0.12 + k * 0.085), (s * (0.104 - k * 0.012), 0.085, 0.125 + k * 0.085), 0.018, WHITE, None, 4)

    tail = Model("dinoTail")  # Glied nach hinten, Laenge 0.42
    tail.loft([((0, 0, 0.05), 0.185, 0.205, hide), ((0, 0, -0.20), 0.155, 0.17, hide), ((0, 0, -0.42), 0.125, 0.135, hide)], 9, belly=belly, level=-0.45, pattern=lambda i, k, h, c: dark if h > 0.75 else None)
    for z, y, h in ((-0.06, 0.18, 0.22), (-0.27, 0.15, 0.19)):
        tail.sheet([(0, y - 0.03, z + 0.09), (0, y + h * 0.55, z + 0.04), (0, y + h, z - 0.08), (0, y - 0.03, z - 0.09)], EMBER, 0.036, 0, (1.0, 0.66, 0.14))
        tail.tube([(0, y - 0.02, z), (0, y + h * 0.7, z - 0.04)], [0.042, 0.016], HOT, 4)
    tip = Model("dinoTailTip")
    tip.loft([((0, 0, 0.03), 0.125, 0.135, hide), ((0, 0, -0.18), 0.085, 0.09, dark), ((0, 0, -0.36), 0.045, 0.05, dark)], 8)
    for a in (0.0, 1.05, 2.1, 3.15, 4.2, 5.25):
        tip.spike((0.03 * math.cos(a), 0.03 * math.sin(a), -0.32), (0.13 * math.cos(a), 0.13 * math.sin(a), -0.55), 0.045, EMBER, HOT, 4)
    tip.spike((0, 0, -0.33), (0, 0, -0.72), 0.06, EMBER, HOT, 5)

    thigh = Model("dinoThigh")
    thigh.loft([((0, 0.14, 0), 0.09, 0.16, hide), ((0, 0.0, 0.0), 0.15, 0.23, hide), ((0, -0.22, 0.0), 0.12, 0.155, hide), ((0, -0.48, 0), 0.075, 0.085, dark)], 9)
    thigh.torus((0, -0.36, 0), (0, 1, 0), 0.105, 0.02, COPPER, 10, 4)
    shin = Model("dinoShin")
    shin.loft([((0, 0.05, 0), 0.078, 0.09, hide), ((0, -0.12, 0), 0.07, 0.08, hide), ((0, -0.42, 0), 0.05, 0.055, dark)], 8)
    shin.ball((0, 0.0, 0.055), (0.06, 0.08, 0.05), COPPER, 7, 5)
    foot = Model("dinoFoot")  # Knoechel, Boden bei y = -0.16
    foot.loft([((0, 0.03, 0), 0.055, 0.06, dark), ((0, -0.08, 0.05), 0.065, 0.06, dark), ((0, -0.12, 0.13), 0.10, 0.04, dark)], 8)
    for x, a in ((-0.075, -0.3), (0, 0), (0.075, 0.3)):
        foot.loft([((x, -0.12, 0.11), 0.04, 0.036, dark), ((x + a * 0.12, -0.125, 0.22), 0.032, 0.03, dark)], 6)
        foot.spike((x + a * 0.12, -0.12, 0.22), (x + a * 0.2, -0.155, 0.33), 0.03, BRASS, WHITE, 4)
    arm = Model("dinoArm")
    arm.loft([((0, 0.03, 0), 0.05, 0.055, hide), ((0, -0.12, 0.02), 0.045, 0.045, hide), ((0, -0.19, 0.10), 0.034, 0.034, dark), ((0, -0.19, 0.19), 0.036, 0.036, dark)], 7)
    for x in (-0.024, 0.024):
        arm.spike((x, -0.19, 0.20), (x * 1.4, -0.25, 0.27), 0.017, BRASS, WHITE, 4)


dino()


# ---------------------------------------------------------------- Papagei
def parrot():
    red, blue, gold = (0.98, 0.18, 0.16), (0.10, 0.45, 0.98), (1.0, 0.80, 0.14)
    body = Model("parrot")
    body.loft([((0, 0.0, -0.26), 0.035, 0.03, red), ((0, 0.01, -0.13), 0.085, 0.08, red), ((0, 0.03, 0.04), 0.115, 0.115, red), ((0, 0.07, 0.17), 0.085, 0.09, red)], 9, belly=gold, level=-0.45)
    body.ball((0, 0.13, 0.23), (0.10, 0.10, 0.105), lambda d: WHITE if abs(d.x) > 0.55 and d.z > -0.1 and d.y < 0.4 else red, 9, 7)
    body.loft([((0, 0.145, 0.31), 0.045, 0.05, DARK), ((0, 0.13, 0.385), 0.032, 0.036, DARK), ((0, 0.075, 0.415), 0.008, 0.01, DARK)], 7)
    for s in SIDES:
        body.eye((s * 0.085, 0.155, 0.265), 0.026, HOT, (1.2, 0.1, 0.5))
        body.spike((s * 0.02, 0.0, -0.22), (s * 0.075, -0.02, -0.62), 0.042, blue, gold, 4, 0.4)
    body.spike((0, 0.015, -0.22), (0, 0.0, -0.78), 0.05, red, gold, 4, 0.4)
    body.torus((0, 0.08, 0.155), (0, -0.35, 1), 0.098, 0.014, BRASS, 11, 4)
    body.port((0, -0.03, 0.17), (0, -0.7, 1), 0.024)
    for x, h in ((-0.025, 0.09), (0.0, 0.13), (0.025, 0.09)):
        body.spike((x, 0.21, 0.21), (x * 1.5, 0.21 + h, 0.12), 0.024, blue, GLOW, 4, 0.5)
    wing = Model("parrotWing")  # nach rechts
    wing.sheet([(0, 0, 0.12), (0.22, 0.02, 0.15), (0.40, 0.01, 0.06), (0.36, 0, -0.10), (0.0, 0, -0.15)], red, 0.022, 1, mix(red, gold, 0.25))
    wing.sheet([(0.02, -0.004, -0.02), (0.36, 0, 0.0), (0.40, 0, -0.14), (0.02, 0, -0.24)], gold, 0.012, 1)
    for k in range(6):
        x = 0.07 + k * 0.058
        wing.spike((x, 0, -0.06 + k * 0.016), (x + 0.08 + k * 0.052, -0.01, -0.34 + k * 0.055), 0.013, blue, mix(blue, GLOW, 0.5), 4, 4)
    wing.tube([(0.02, 0.018, 0.10), (0.21, 0.034, 0.13), (0.39, 0.02, 0.055)], 0.011, BRASS, 4)


parrot()


# ---------------------------------------------------------------- Warnzeichen
def signs():
    for name, tone in (("alertSign", HOT), ("strikeSign", (1.0, 0.24, 0.10))):
        sign = Model(name, 0)
        sign.loft([((0, 0.02, 0), 0.030, 0.030, tone), ((0, 0.20, 0), 0.062, 0.05, tone), ((0, 0.25, 0), 0.03, 0.025, tone)], 6)
        sign.ball((0, -0.06, 0), 0.043, tone, 7, 5)
    # Klammern um das rote Zeichen; eigenes Modell, weil das Spiel beide mit verschiedenen Materialien zeichnet
    arrows = Model("strikeArrows", 0)
    for s in SIDES:
        arrows.tube([(s * 0.12, -0.08, 0), (s * 0.17, 0.09, 0), (s * 0.12, 0.26, 0)], [0.012, 0.024, 0.012], HOT, 4)


signs()

# ---------------------------------------------------------------- Neufassungen vorhandener Modelle
# Gleiche Namen, Drehpunkte und Abmessungen wie in Lumen.bytes; das Spiel nimmt automatisch diese Fassung.
def fox():
    fur, deep, cream, sock = (1.0, 0.42, 0.10), (0.86, 0.27, 0.08), (1.0, 0.93, 0.80), (0.25, 0.14, 0.17)
    body = Model("fox")
    body.loft(
        [
            ((0, 0.03, -0.55), 0.06, 0.07, deep),
            ((0, 0.03, -0.45), 0.16, 0.17, fur),
            ((0, 0.01, -0.24), 0.175, 0.185, fur),
            ((0, 0.0, 0.02), 0.16, 0.165, fur),
            ((0, 0.02, 0.24), 0.195, 0.21, fur),
            ((0, 0.12, 0.40), 0.165, 0.19, fur),
            ((0, 0.26, 0.48), 0.115, 0.12, fur),
        ],
        10,
        belly=cream,
        level=-0.4,
        pattern=lambda i, k, h, c: deep if h > 0.8 else None,
    )
    # Brustlatz und Halskrause
    for row, (y, z, r) in enumerate(((0.02, 0.36, 0.17), (0.13, 0.45, 0.14))):
        for k in range(9):
            a = 2 * PI * (k + 0.5 * row) / 9
            d = Vector((math.cos(a), math.sin(a), 0))
            tone = cream if d.y < 0.1 else fur
            start = Vector((0, y, z)) + d * r * 0.8
            body.spike(start, start + d * 0.07 + Vector((0, -0.05, -0.13)), 0.058, tone, mix(tone, WHITE, 0.25), 4, 0.5)
    # Kupferguertel mit Bullauge und Leuchtadern an den Flanken
    body.torus((0, 0.0, 0.03), (0, 0, 1), 0.165, 0.017, COPPER, 12, 4, 1.02)
    body.port((0, 0.17, 0.03), (0, 1, 0), 0.036)
    for s in SIDES:
        body.tube([(s * 0.165, 0.04, 0.01), (s * 0.18, 0.09, -0.14), (s * 0.182, 0.03, -0.25), (s * 0.165, 0.08, -0.38)], 0.010, GLOW, 4)
        body.tube([(s * 0.182, 0.03, -0.25), (s * 0.172, -0.05, -0.33)], 0.008, GLOW, 4)

    head = Model("foxHead")

    def skull(d):
        return cream if d.y < -0.25 or (abs(d.x) > 0.45 and d.z > 0.1 and d.y < 0.12) else fur

    head.ball((0, 0.05, 0.05), (0.205, 0.175, 0.18), skull, 10, 7)
    head.loft([((0, 0.02, 0.17), 0.12, 0.095, fur), ((0, -0.01, 0.28), 0.066, 0.056, fur), ((0, -0.025, 0.385), 0.030, 0.028, fur)], 8, belly=cream, level=0.1)
    head.snout([(0.02, 0.17, 0.12, 0.095), (-0.01, 0.28, 0.066, 0.056), (-0.023, 0.375, 0.034, 0.031)], cream, ((0, -0.012, 0.395), (0.034, 0.028, 0.026)), cheeks=((0.128, 0.020, 0.13), (0.062, 0.058, 0.062), cream), whiskers=True)
    head.loft([((0, 0.130, 0.17), 0.040, 0.024, fur), ((0, 0.060, 0.27), 0.028, 0.018, mix(fur, WHITE, 0.12)), ((0, 0.012, 0.37), 0.018, 0.010, fur)], 6)
    head.ball((0, -0.012, 0.395), (0.034, 0.028, 0.026), DARK, 7, 5)
    for s in SIDES:
        # Spitze Backen geben die typische Fuchsmaske
        for k in range(3):
            head.spike((s * 0.13, 0.02 - k * 0.045, 0.08), (s * (0.256 - k * 0.03), -0.02 - k * 0.055, 0.0), 0.05, cream, WHITE, 4, 0.5)
        head.eye((s * 0.092, 0.085, 0.183), 0.033, (1.0, 0.72, 0.12), (0.5, 0.0, 1))
        head.box((s * 0.092, 0.120, 0.190), (0.070, 0.016, 0.04), sock, (0.3, s * 0.45, s * 0.30))
        head.spike((s * 0.115, 0.13, 0.03), (s * 0.170, 0.36, 0.0), 0.115, fur, sock, 5, 0.45)
        head.spike((s * 0.118, 0.155, 0.075), (s * 0.158, 0.30, 0.042), 0.065, cream, None, 4, 0.35)
    head.torus((0, -0.03, -0.03), (0, 0.5, 1), 0.155, 0.018, COPPER, 12, 4)
    head.port((0, -0.165, 0.075), (0, -0.5, 1), 0.026)

    tail = Model("foxTail")
    tail.loft(
        [
            ((0, 0, 0.08), 0.045, 0.045, fur),
            ((0, 0.0, -0.10), 0.075, 0.075, fur),
            ((0, -0.02, -0.28), 0.125, 0.125, fur),
            ((0, -0.03, -0.46), 0.15, 0.145, cream),
            ((0, -0.02, -0.62), 0.105, 0.10, cream),
            ((0, 0.0, -0.80), 0.012, 0.012, cream),
        ],
        8,
    )
    # Zottiger Uebergang zur weissen Spitze und Fellspitzen am Ansatz
    for k in range(9):
        a = 2 * PI * k / 9
        d = Vector((math.cos(a), math.sin(a), 0))
        tail.spike(d * 0.115 + Vector((0, -0.02, -0.30)), d * 0.15 + Vector((0, -0.03, -0.53)), 0.058, fur, None, 4, 0.45)
        tail.spike(d * 0.075 + Vector((0, 0, -0.12)), d * 0.15 + Vector((0, -0.02, -0.33)), 0.050, fur, mix(fur, deep, 0.7), 4, 0.45)
    tail.torus((0, 0.0, -0.10), (0, 0, 1), 0.075, 0.014, COPPER, 10, 4)

    leg = Model("foxLeg")
    leg.loft([((0, 0.065, 0), 0.045, 0.06, fur), ((0, -0.03, 0), 0.075, 0.10, fur), ((0, -0.17, 0), 0.050, 0.062, fur), ((0, -0.24, -0.005), 0.036, 0.040, sock), ((0, -0.44, 0), 0.033, 0.036, sock)], 7)
    leg.ball((0, -0.452, 0.03), (0.052, 0.034, 0.08), sock, 8, 5)
    leg.torus((0, -0.235, 0), (0, 1, 0), 0.040, 0.010, COPPER, 9, 4)


def fish():
    teal, deep, cream, coral = (0.06, 0.72, 0.80), (0.05, 0.34, 0.62), (1.0, 0.94, 0.74), (1.0, 0.45, 0.20)
    body = Model("fish")
    body.loft(
        [
            ((0, 0.02, -0.46), 0.035, 0.06, coral),
            ((0, 0.02, -0.36), 0.065, 0.095, teal),
            ((0, 0.01, -0.18), 0.145, 0.185, teal),
            ((0, 0.0, 0.04), 0.19, 0.235, teal),
            ((0, 0.0, 0.24), 0.17, 0.205, teal),
            ((0, 0.0, 0.40), 0.105, 0.125, teal),
            ((0, -0.01, 0.485), 0.05, 0.05, coral),
        ],
        10,
        belly=cream,
        level=-0.4,
        pattern=lambda i, k, h, c: deep if h > 0.75 else coral if i == 2 and h > -0.4 else None,
    )
    # Kiemendeckel, Lippen, Augen
    for s in SIDES:
        body.sheet([(s * 0.185, 0.13, 0.20), (s * 0.198, 0.02, 0.12), (s * 0.18, -0.11, 0.19), (s * 0.165, 0.0, 0.29)], coral, 0.03, 0, BRASS)
        body.eye((s * 0.100, 0.07, 0.345), 0.052, HOT, (1.2, 0.05, 0.6))
        body.torus((s * 0.112, 0.07, 0.351), (s * 1.2, 0.05, 0.6), 0.052, 0.013, BRASS, 10, 4)
        # Brustflossen
        body.sheet([(s * 0.17, -0.07, 0.12), (s * 0.27, -0.13, 0.02), (s * 0.283, -0.20, -0.12), (s * 0.18, -0.12, 0.0)], coral, 0.014, 1, BRASS)
    body.torus((0, -0.012, 0.49), (0, 0, 1), 0.040, 0.016, mix(coral, WHITE, 0.2), 9, 4)
    # Segelartige Rueckenflosse mit Messingstrahlen
    crest = [(0, 0.20, 0.16), (0, 0.33, 0.06), (0, 0.355, -0.06), (0, 0.29, -0.16), (0, 0.24, -0.27), (0, 0.13, -0.24)]
    body.sheet(crest, coral, 0.014, 0, mix(coral, HOT, 0.45))
    for tip in crest[1:5]:
        body.tube([(0, 0.17, tip[2] * 0.7 + 0.02), tip], [0.012, 0.006], BRASS, 4)
    body.sheet([(0, -0.16, -0.06), (0, -0.24, -0.20), (0, -0.13, -0.26)], coral, 0.012, 0, BRASS)

    fin = Model("fin")
    lobe = [(0, 0.0, 0.034), (0, 0.10, -0.08), (0, 0.252, -0.30), (0, 0.10, -0.23), (0, 0.0, -0.17), (0, -0.10, -0.23), (0, -0.252, -0.328), (0, -0.10, -0.08)]
    fin.sheet(lobe, coral, 0.022, 0, mix(coral, HOT, 0.45))
    for s in SIDES:
        fin.tube([(0, 0, 0.0), (0, s * 0.10, -0.12), (0, s * 0.235, -0.295)], [0.014, 0.011, 0.005], BRASS, 4)

    # Technik des Fischs: Seitenlinie mit Leuchtpunkten
    side = Model("circuit5")
    for s in SIDES:
        line = [(s * 0.193, 0.035, 0.06), (s * 0.183, 0.075, -0.07), (s * 0.150, 0.045, -0.19), (s * 0.098, 0.06, -0.30)]
        side.tube(line, 0.009, GLOW, 4)
        for (px, py, pz), r in zip(line, (0.030, 0.027, 0.023, 0.018)):
            side.port((px, py, pz), (s, 0.1, 0), r)


def bird():
    back, breast, cream, slate = (0.38, 0.42, 0.56), (1.0, 0.46, 0.14), (1.0, 0.93, 0.80), (0.22, 0.25, 0.38)
    body = Model("bird")
    body.loft([((0, 0.0, -0.26), 0.035, 0.028, back), ((0, 0.0, -0.13), 0.08, 0.075, back), ((0, 0.0, 0.04), 0.115, 0.125, back), ((0, 0.05, 0.18), 0.092, 0.10, back)], 9, belly=breast, level=-0.2)
    body.ball((0, 0.095, 0.25), (0.095, 0.092, 0.10), lambda d: breast if d.y < 0.05 and d.z > -0.2 else back, 9, 7)
    body.spike((0, 0.085, 0.325), (0, 0.065, 0.439), 0.030, BRASS, HOT, 5)
    for s in SIDES:
        body.eye((s * 0.070, 0.115, 0.305), 0.022, (1.0, 0.72, 0.12), (1.1, 0.1, 0.6))
        body.torus((s * 0.071, 0.115, 0.306), (s * 1.1, 0.1, 0.6), 0.025, 0.007, COPPER, 9, 4)
        body.spike((s * 0.018, 0.0, -0.22), (s * 0.075, 0.0, -0.47), 0.045, slate, cream, 4, 0.35)
    body.spike((0, 0.01, -0.22), (0, 0.005, -0.489), 0.045, back, slate, 4, 0.35)
    body.torus((0, 0.045, 0.165), (0, -0.35, 1), 0.097, 0.012, COPPER, 11, 4)
    body.port((0, -0.045, 0.165), (0, -0.6, 1), 0.022)
    body.spike((0, 0.175, 0.24), (0, 0.208, 0.14), 0.022, slate, breast, 4, 0.5)

    wing = Model("birdWing")  # nach rechts
    wing.sheet([(0, 0, 0.12), (0.22, 0.02, 0.15), (0.42, 0.01, 0.08), (0.40, 0, -0.08), (0.0, 0, -0.16)], back, 0.022, 1, mix(back, slate, 0.5))
    wing.sheet([(0.02, -0.004, -0.03), (0.38, 0, 0.0), (0.42, 0, -0.13), (0.02, 0, -0.25)], breast, 0.012, 1)
    for k in range(7):
        x = 0.06 + k * 0.065
        wing.spike((x, 0, -0.07 + k * 0.018), (x + 0.03 + k * 0.026, -0.01, -0.36 + k * 0.048), 0.013, slate, cream if k > 3 else back, 4, 4)
    wing.tube([(0.02, 0.018, 0.10), (0.21, 0.034, 0.13), (0.41, 0.02, 0.07)], 0.010, COPPER, 4)


fox()
fish()
bird()

# ---------------------------------------------------------------- Gorilla
# Die folgenden Arten gab es schon in Lumen.bytes. Drehpunkte und Abmessungen sind uebernommen, Form und Farben neu.
def ring_of_fur(model, centre, rx, ry, count, length, tone, tip=None, width=0.09, z=-0.16, arc=(0, 2 * PI)):
    """Kranz aus Fellspitzen um die z-Achse; z ist die Neigung der Spitzen nach hinten."""
    for k in range(count):
        a = arc[0] + (arc[1] - arc[0]) * (k + 0.5) / count
        d = Vector((math.cos(a), math.sin(a), 0))
        start = Vector(centre) + Vector((d.x * rx, d.y * ry, 0)) * 0.86
        color = tone(d) if callable(tone) else tone
        model.spike(start, start + d * length + Vector((0, 0, z)), width, color, tip or mix(color, WHITE, 0.18), 4, 0.45)


def gorilla():
    fur, deep, silver, skin = (0.25, 0.28, 0.42), (0.15, 0.17, 0.28), (0.74, 0.83, 0.96), (0.47, 0.43, 0.52)

    def coat(i, k, h, c):
        return silver if i in (1, 2, 3) and h > 0.05 else None

    body = Model("silverback")
    body.loft(
        [
            ((0, -0.28, -0.74), 0.16, 0.17, fur),
            ((0, -0.25, -0.60), 0.38, 0.36, fur),
            ((0, -0.15, -0.34), 0.47, 0.45, fur),
            ((0, 0.02, -0.06), 0.54, 0.50, fur),
            ((0, 0.20, 0.16), 0.62, 0.50, fur),
            ((0, 0.36, 0.34), 0.48, 0.40, fur),
            ((0, 0.52, 0.46), 0.30, 0.29, fur),
        ],
        12,
        belly=deep,
        level=-0.5,
        pattern=coat,
    )
    for s in SIDES:
        body.ball((s * 0.60, 0.38, 0.12), (0.27, 0.27, 0.28), fur, 9, 6)
        body.ball((s * 0.20, 0.08, 0.50), (0.25, 0.20, 0.13), skin, 8, 5)
        # Schulterpanzer aus zwei Kupferschalen mit Nieten
        body.loft([((s * 0.52, 0.52, 0.12), 0.23, 0.25, COPPER), ((s * 0.70, 0.55, 0.12), 0.24, 0.26, COPPER), ((s * 0.80, 0.47, 0.12), 0.17, 0.19, BRASS), ((s * 0.86, 0.42, 0.12), 0.06, 0.07, BRASS)], 9)
        for z in (-0.05, 0.29):
            body.ball((s * 0.71, 0.715, z), 0.028, BRASS, 5, 3)
        body.port((s * 0.885, 0.42, 0.12), (s, 0.4, 0), 0.055, HOT)
        # Leuchtadern vom Brustreaktor ueber die Rippen
        body.tube([(s * 0.10, -0.08, 0.545), (s * 0.30, -0.16, 0.42), (s * 0.49, -0.08, 0.10), (s * 0.52, 0.06, -0.12)], 0.017, GLOW, 4)
    # Brustreaktor
    body.box((0, -0.02, 0.56), (0.26, 0.26, 0.10), STEEL, (0.25, 0, PI / 4))
    body.port((0, -0.015, 0.615), (0, -0.25, 1), 0.095)
    # Rueckengrat aus Lamellen: von hinten das Erkennungszeichen
    for k in range(5):
        z, y = 0.14 - k * 0.150, 0.75 - k * 0.112
        body.box((0, y, z), (0.22 - k * 0.018, 0.13, 0.085), DARK, (-0.55, 0, 0), 0.8)
        body.box((0, y + 0.062, z - 0.022), (0.150 - k * 0.014, 0.05, 0.045), GLOW, (-0.55, 0, 0), 0.8)
    ring_of_fur(body, (0, -0.10, -0.34), 0.49, 0.47, 15, 0.10, lambda d: silver if d.y > -0.1 else fur, None, 0.13, -0.26)
    ring_of_fur(body, (0, 0.10, -0.02), 0.58, 0.52, 13, 0.07, lambda d: silver if d.y > 0.0 else fur, None, 0.14, -0.27, (-0.35, PI + 0.35))
    ring_of_fur(body, (0, 0.48, 0.38), 0.42, 0.34, 9, 0.10, fur, None, 0.12, -0.20)

    face = Model("apeFace")
    face.ball((0, 0.10, 0.02), (0.29, 0.30, 0.29), fur, 10, 7)
    # Hoher Scheitelkamm: macht den Umriss unverwechselbar
    face.loft([((0, 0.28, 0.17), 0.12, 0.07, fur), ((0, 0.42, 0.06), 0.17, 0.13, fur), ((0, 0.44, -0.10), 0.18, 0.16, fur), ((0, 0.26, -0.28), 0.16, 0.15, fur)], 8)
    for k in range(4):
        face.spike((0, 0.46 - abs(k - 1) * 0.03, 0.10 - k * 0.09), (0, 0.635 - abs(k - 1) * 0.06, -0.02 - k * 0.12), 0.085, deep, silver, 4, 0.5)
    face.ball((0, 0.07, 0.17), (0.22, 0.20, 0.16), skin, 9, 6)
    face.pair((0.150, 0.075, 0.240), (0.070, 0.050, 0.055), mix(skin, WHITE, 0.10))  # Wangenknochen
    face.crease([(0.085, 0.100, 0.335), (0.140, 0.040, 0.335), (0.158, -0.030, 0.300)], [0.010, 0.016, 0.008], mix(skin, DARK, 0.45))
    for k in range(2):  # Falten unter den Augen
        face.crease([(0.050, 0.108 - 0.022 * k, 0.345), (0.100, 0.098 - 0.026 * k, 0.330), (0.150, 0.110 - 0.026 * k, 0.290)], [0.005, 0.009, 0.005], mix(skin, DARK, 0.30))
    face.tube([(-0.135, -0.010, 0.375), (-0.075, 0.004, 0.425), (0, 0.008, 0.440), (0.075, 0.004, 0.425), (0.135, -0.010, 0.375)], [0.010, 0.020, 0.018, 0.020, 0.010], mix(skin, WHITE, 0.16), 7)  # Oberlippe
    face.torus((-0.045, 0.045, 0.418), (-0.25, 0.1, 1), 0.028, 0.012, mix(deep, WHITE, 0.10), 9, 4)
    face.torus((0.045, 0.045, 0.418), (0.25, 0.1, 1), 0.028, 0.012, mix(deep, WHITE, 0.10), 9, 4)
    face.loft([((0, 0.02, 0.24), 0.17, 0.12, skin), ((0, -0.03, 0.36), 0.15, 0.09, skin), ((0, -0.05, 0.42), 0.10, 0.055, mix(skin, WHITE, 0.12))], 9)
    face.loft([((0, 0.13, 0.30), 0.045, 0.03, deep), ((0, 0.055, 0.385), 0.085, 0.045, deep), ((0, 0.02, 0.405), 0.06, 0.03, deep)], 7)
    for s in SIDES:
        face.ball((s * 0.045, 0.045, 0.415), 0.022, DARK, 5, 4)
        face.eye((s * 0.105, 0.165, 0.300), 0.045, HOT, (0.25, 0.0, 1), small=True)
        # Wuchtige Brauenplatte mit Kupferkante
        face.box((s * 0.105, 0.235, 0.315), (0.215, 0.065, 0.13), deep, (0.25, s * 0.25, s * 0.26))
        face.box((s * 0.105, 0.225, 0.378), (0.19, 0.025, 0.025), COPPER, (0.25, s * 0.25, s * 0.26))
        face.ball((s * 0.285, 0.13, 0.0), (0.045, 0.085, 0.06), skin, 7, 4)
        for k in range(4):
            face.spike((s * (0.23 - k * 0.012), 0.04 - k * 0.07, 0.12 - k * 0.015), (s * (0.37 - k * 0.035), -0.10 - k * 0.095, 0.03), 0.075, fur, deep, 4, 0.5)
        face.spike((s * 0.075, -0.075, 0.385), (s * 0.08, -0.155, 0.40), 0.024, WHITE, None, 4)

    jaw = Model("apeJaw")
    jaw.loft([((0, 0.02, -0.07), 0.16, 0.065, skin), ((0, -0.01, 0.08), 0.155, 0.075, skin), ((0, 0.0, 0.18), 0.10, 0.05, mix(skin, WHITE, 0.12))], 8)
    jaw.loft([((0, 0.052, -0.02), 0.09, 0.015, (0.72, 0.18, 0.26)), ((0, 0.058, 0.12), 0.085, 0.015, (0.9, 0.36, 0.42))], 6)
    for s in SIDES:
        jaw.spike((s * 0.085, 0.03, 0.12), (s * 0.09, 0.155, 0.125), 0.027, WHITE, None, 4)
        jaw.box((s * 0.03, 0.055, 0.165), (0.045, 0.045, 0.02), WHITE)

    arm = Model("apeArm")
    arm.loft([((0, 0.20, 0), 0.12, 0.14, fur), ((0, 0.02, 0), 0.215, 0.24, fur), ((0, -0.28, 0), 0.185, 0.20, fur), ((0, -0.55, 0), 0.135, 0.14, fur), ((0, -0.68, 0), 0.12, 0.12, deep)], 9)
    for y, r in ((-0.12, 0.20), (-0.36, 0.165)):
        for k in range(7):
            a = 2 * PI * k / 7
            d = Vector((math.cos(a), 0, math.sin(a)))
            start = Vector((0, y, 0)) + d * r * 0.85
            arm.spike(start, start + d * 0.075 + Vector((0, -0.25, 0)), 0.105, fur, mix(fur, silver, 0.3), 4, 0.45)
    arm.ball((0, -0.655, 0), (0.15, 0.10, 0.15), COPPER, 8, 5)

    wrist = Model("apeWrist")
    wrist.loft([((0, 0.06, 0), 0.12, 0.12, deep), ((0, -0.12, 0), 0.185, 0.19, fur), ((0, -0.34, 0), 0.20, 0.20, fur), ((0, -0.44, 0), 0.17, 0.17, deep)], 9)
    # Handgelenkpanzer mit Kolben und Anzeige
    wrist.loft([((0, -0.36, 0), 0.215, 0.215, BRASS), ((0, -0.40, 0), 0.225, 0.225, COPPER), ((0, -0.56, 0), 0.19, 0.19, COPPER), ((0, -0.60, 0), 0.18, 0.18, BRASS)], 10)
    wrist.port((0.21, -0.48, 0), (1, 0.12, 0), 0.055)
    for z in (-0.13, 0.13):
        wrist.tube([(0.15, -0.16, z), (0.175, -0.38, z)], 0.026, STEEL, 5)
    for k in range(6):
        a = 2 * PI * k / 6
        d = Vector((math.cos(a), 0, math.sin(a)))
        start = Vector((0, -0.10, 0)) + d * 0.15
        wrist.spike(start, start + d * 0.09 + Vector((0, -0.24, 0)), 0.11, fur, mix(fur, silver, 0.3), 4, 0.45)
    wrist.ball((0, -0.68, 0.02), (0.165, 0.135, 0.165), skin, 8, 5)
    for x in (-0.105, -0.035, 0.035, 0.105):
        wrist.ball((x, -0.755, 0.10), (0.042, 0.055, 0.075), mix(skin, DARK, 0.25), 6, 4)
    wrist.tube([(-0.13, -0.65, 0.08), (-0.17, -0.72, 0.16)], [0.05, 0.035], mix(skin, DARK, 0.25), 5)

    hip = Model("apeHip")
    hip.loft([((0, 0.14, 0), 0.12, 0.15, fur), ((0, 0.0, 0), 0.20, 0.25, fur), ((0, -0.26, 0), 0.165, 0.185, fur), ((0, -0.47, 0), 0.12, 0.13, deep)], 9)
    for k in range(6):
        a = 2 * PI * k / 6
        d = Vector((math.cos(a), 0, math.sin(a)))
        start = Vector((0, -0.12, 0)) + d * 0.17
        hip.spike(start, start + d * 0.06 + Vector((0, -0.24, 0)), 0.11, fur, deep, 4, 0.45)
    calf = Model("apeCalf")
    calf.loft([((0, 0.05, 0), 0.115, 0.12, deep), ((0, -0.12, -0.01), 0.145, 0.155, fur), ((0, -0.33, 0), 0.105, 0.11, fur), ((0, -0.42, 0), 0.10, 0.10, skin)], 9)
    calf.torus((0, -0.33, 0), (0, 1, 0), 0.12, 0.028, COPPER, 10, 4)
    calf.ball((0, -0.475, 0.09), (0.13, 0.065, 0.21), skin, 8, 5)
    for x in (-0.085, -0.03, 0.03, 0.085):
        calf.ball((x, -0.495, 0.285), (0.032, 0.035, 0.05), mix(skin, DARK, 0.25), 5, 4)


# ---------------------------------------------------------------- Frostwolf
def wolf():
    fur, deep, pale, ice = (0.25, 0.30, 0.48), (0.11, 0.13, 0.27), (0.88, 0.94, 1.0), (0.50, 0.82, 1.0)
    body = Model("wolf")
    body.loft(
        [
            ((0, 0.07, -0.74), 0.07, 0.08, fur),
            ((0, 0.06, -0.64), 0.17, 0.18, fur),
            ((0, 0.04, -0.42), 0.225, 0.235, fur),
            ((0, 0.07, -0.12), 0.195, 0.19, fur),
            ((0, 0.02, 0.18), 0.265, 0.30, fur),
            ((0, 0.05, 0.42), 0.26, 0.31, fur),
            ((0, 0.18, 0.58), 0.19, 0.22, fur),
            ((0, 0.29, 0.68), 0.13, 0.15, fur),
        ],
        11,
        belly=pale,
        level=-0.55,
        pattern=lambda i, k, h, c: deep if h > 0.55 else None,
    )
    # Zottige Maehne in drei Reihen, dahinter ein Kamm aus Eiskristallen mit leuchtenden Spitzen
    for z, y, r, count, long in ((0.26, 0.05, 0.27, 8, 0.19), (0.42, 0.09, 0.265, 9, 0.22), (0.58, 0.20, 0.20, 9, 0.21)):
        ring_of_fur(body, (0, y, z), r, r * 1.08, count, long, lambda d: pale if d.y < -0.25 else (deep if d.y > 0.6 else fur), None, 0.115, -0.27)
    for k in range(6):
        z = 0.30 - k * 0.165
        tall = (0.27, 0.33, 0.28, 0.22, 0.17, 0.12)[k]
        base = Vector((0, 0.27 - 0.012 * k if k < 2 else 0.22 + 0.006 * k, z))
        body.spike(base, base + Vector((0, tall, -tall * 0.62)), 0.062, ice, GLOW, 5, 0.6)
    # Schulterpanzer
    for s in SIDES:
        body.ball((s * 0.235, 0.12, 0.24), (0.085, 0.17, 0.17), STEEL, 8, 5)
        body.torus((s * 0.285, 0.12, 0.24), (s, 0.25, 0), 0.115, 0.017, COPPER, 9, 3)
    body.torus((0, 0.07, -0.14), (0, 0.1, 1), 0.205, 0.02, COPPER, 11, 3)

    head = Model("wolfHead")

    def skull(d):
        if d.y > 0.45:
            return deep
        return pale if d.y < -0.1 and d.z > -0.3 else fur

    head.ball((0, 0.10, 0.06), (0.205, 0.185, 0.21), skull, 9, 6)
    head.loft([((0, 0.075, 0.20), 0.13, 0.115, fur), ((0, 0.045, 0.34), 0.085, 0.075, fur), ((0, 0.03, 0.50), 0.062, 0.052, fur)], 8, belly=pale, level=-0.05)
    head.snout([(0.075, 0.20, 0.13, 0.115), (0.045, 0.34, 0.085, 0.075), (0.032, 0.49, 0.064, 0.053)], pale, ((0, 0.062, 0.515), (0.045, 0.036, 0.032)), cheeks=((0.130, 0.065, 0.13), (0.070, 0.070, 0.070), pale))
    for k in range(3):  # Falten auf dem Nasenrücken
        head.tube([(-0.050 + 0.006 * k, 0.092 - 0.006 * k, 0.31 + 0.050 * k), (0, 0.118 - 0.012 * k, 0.32 + 0.050 * k), (0.050 - 0.006 * k, 0.092 - 0.006 * k, 0.31 + 0.050 * k)], [0.006, 0.011, 0.006], deep, 5)
    head.ball((0, 0.062, 0.515), (0.045, 0.036, 0.032), DARK, 7, 5)
    for s in SIDES:
        head.eye((s * 0.098, 0.140, 0.225), 0.036, GLOW, (0.45, 0.0, 1), small=True)
        head.box((s * 0.098, 0.188, 0.238), (0.115, 0.03, 0.06), deep, (0.2, s * 0.4, s * 0.42))
        # Hohe Ohren
        head.spike((s * 0.115, 0.20, 0.03), (s * 0.175, 0.53, -0.03), 0.095, deep, deep, 5, 0.5)
        head.spike((s * 0.118, 0.215, 0.062), (s * 0.165, 0.45, 0.005), 0.055, ice, None, 4, 0.4)
        for k in range(3):
            head.spike((s * 0.155, 0.07 - k * 0.05, 0.09), (s * (0.345 - k * 0.04), 0.03 - k * 0.085, -0.06), 0.062, pale if k else fur, WHITE, 4, 0.5)
        for z, h in ((0.46, 0.085), (0.39, 0.055)):
            head.spike((s * 0.047, 0.005, z), (s * 0.048, 0.005 - h, z + 0.008), 0.016, WHITE, None, 4)
    # Stirnplatte mit Kristall, Halsring
    head.box((0, 0.225, 0.19), (0.075, 0.035, 0.17), STEEL, (0.6, 0, 0), 0.8)
    head.spike((0, 0.235, 0.19), (0, 0.345, 0.12), 0.03, ice, GLOW, 5)
    head.torus((0, 0.02, -0.06), (0, 0.5, 1), 0.185, 0.022, COPPER, 11, 3)
    jaw = Model("wolfJaw")
    jaw.loft([((0, 0, 0), 0.085, 0.032, deep), ((0, -0.008, 0.14), 0.062, 0.028, pale), ((0, 0.0, 0.26), 0.04, 0.018, pale)], 7)
    jaw.loft([((0, 0.026, 0.03), 0.045, 0.010, (0.95, 0.38, 0.46)), ((0, 0.028, 0.20), 0.034, 0.009, (0.95, 0.38, 0.46))], 6)
    for s in SIDES:
        jaw.spike((s * 0.034, 0.01, 0.235), (s * 0.036, 0.085, 0.243), 0.014, WHITE, None, 4)

    tail = Model("wolfTail")
    tail.loft([((0, 0, 0.06), 0.05, 0.05, fur), ((0, -0.02, -0.12), 0.085, 0.085, fur), ((0, -0.08, -0.34), 0.125, 0.13, fur), ((0, -0.14, -0.56), 0.115, 0.115, pale), ((0, -0.19, -0.82), 0.012, 0.012, pale)], 8, pattern=lambda i, k, h, c: deep if h > 0.4 and i < 2 else None)
    for z, y, r, tone in ((-0.14, -0.02, 0.085, fur), (-0.34, -0.08, 0.125, fur), (-0.54, -0.135, 0.11, pale)):
        ring_of_fur(tail, (0, y, z), r, r, 5, 0.055, tone, None, 0.062, -0.19)
    tail.torus((0, -0.012, -0.08), (0, 0.15, 1), 0.08, 0.016, COPPER, 8, 3)

    front = Model("wolfLeg")  # Oberschenkel vorne
    front.loft([((0, 0.10, 0), 0.07, 0.10, fur), ((0, 0.0, 0), 0.10, 0.145, fur), ((0, -0.20, 0), 0.068, 0.085, fur), ((0, -0.41, 0), 0.05, 0.055, fur)], 8)
    front.spike((0, -0.12, -0.06), (0, -0.30, -0.16), 0.06, fur, pale, 4, 0.5)
    back = Model("haunch")  # Oberschenkel hinten
    back.loft([((0, 0.12, 0), 0.08, 0.12, fur), ((0, -0.03, 0), 0.115, 0.185, fur), ((0, -0.23, 0), 0.075, 0.105, fur), ((0, -0.41, 0), 0.05, 0.055, fur)], 8)
    back.spike((0, -0.08, -0.10), (0, -0.30, -0.20), 0.07, fur, pale, 4, 0.5)
    paw = Model("houndPaw")
    paw.loft([((0, 0.04, 0), 0.05, 0.056, fur), ((0, -0.10, 0), 0.044, 0.05, fur), ((0, -0.24, 0), 0.040, 0.044, pale), ((0, -0.41, 0), 0.050, 0.055, pale)], 6)
    paw.loft([((0, -0.13, 0), 0.058, 0.064, COPPER), ((0, -0.23, 0), 0.052, 0.058, COPPER)], 6)
    paw.box((0.056, -0.18, 0), (0.014, 0.06, 0.022), GLOW)
    paw.ball((0, -0.445, 0.04), (0.075, 0.045, 0.105), pale, 6, 4)
    for x in (-0.04, 0.0, 0.04):
        paw.spike((x, -0.45, 0.125), (x * 1.15, -0.48, 0.20), 0.018, DARK, STEEL, 3)

    line = Model("circuit3")
    for s in SIDES:
        line.tube([(s * 0.262, -0.02, 0.10), (s * 0.215, 0.10, -0.08), (s * 0.228, 0.02, -0.28), (s * 0.236, 0.10, -0.44), (s * 0.18, 0.05, -0.62)], 0.012, GLOW, 3)
        line.tube([(s * 0.228, 0.02, -0.28), (s * 0.215, -0.09, -0.38)], 0.010, GLOW, 3)
        line.port((s * 0.318, 0.125, 0.24), (s, 0.25, 0), 0.05, seg=7, ring=3)
        line.port((s * 0.238, 0.02, -0.29), (s, 0, 0), 0.03, seg=7, ring=3)


# ---------------------------------------------------------------- Eichhoernchen
def squirrel():
    fur, deep, cream, tuft = (0.84, 0.35, 0.15), (0.48, 0.16, 0.13), (1.0, 0.89, 0.68), (1.0, 0.56, 0.18)
    body = Model("squirrel")
    body.loft([((0, -0.38, -0.02), 0.15, 0.15, fur), ((0, -0.27, -0.03), 0.27, 0.27, fur), ((0, -0.10, -0.03), 0.295, 0.28, fur), ((0, 0.10, 0.01), 0.24, 0.215, fur), ((0, 0.27, 0.06), 0.18, 0.165, fur), ((0, 0.38, 0.09), 0.12, 0.11, fur)], 10)
    body.ball((0, -0.08, 0.155), (0.19, 0.27, 0.125), cream, 8, 5)
    for s in SIDES:
        for k in range(3):
            body.spike((s * 0.09, 0.27 - k * 0.07, 0.16 + k * 0.022), (s * (0.17 + 0.01 * k), 0.16 - k * 0.08, 0.235 + k * 0.012), 0.055, cream, WHITE, 4, 0.5)
        # Tragegurte
        body.tube([(s * 0.13, 0.285, -0.08), (s * 0.155, 0.26, 0.13), (s * 0.20, 0.06, 0.20), (s * 0.255, -0.12, 0.13), (s * 0.24, -0.14, -0.14)], 0.018, DARK, 4)
        body.box((s * 0.193, 0.09, 0.205), (0.045, 0.05, 0.03), BRASS)
    # Rucksack: Kupfergestell mit leuchtender Eichel als Energiezelle
    body.box((0, 0.03, -0.245), (0.27, 0.27, 0.07), STEEL, taper=0.88)
    body.torus((0, -0.06, -0.33), (0, 1, 0), 0.105, 0.022, COPPER, 10, 4)
    body.loft([((0, -0.13, -0.33), 0.02, 0.02, BRASS), ((0, -0.09, -0.33), 0.075, 0.075, HOT), ((0, 0.02, -0.33), 0.098, 0.098, HOT), ((0, 0.09, -0.33), 0.088, 0.088, HOT)], 8)
    body.loft([((0, 0.07, -0.33), 0.115, 0.115, COPPER), ((0, 0.12, -0.33), 0.105, 0.105, COPPER), ((0, 0.165, -0.33), 0.05, 0.05, deep), ((0, 0.215, -0.33), 0.018, 0.018, BRASS)], 9)

    head = Model("squirrelHead")

    def mask(d):
        return cream if d.y < -0.2 and d.z > -0.1 else fur

    head.ball((0, 0.13, 0.0), (0.245, 0.215, 0.23), mask, 10, 6)
    head.loft([((0, 0.09, 0.17), 0.135, 0.11, fur), ((0, 0.065, 0.27), 0.085, 0.07, cream), ((0, 0.06, 0.33), 0.045, 0.036, cream)], 8)
    head.nostrils((0, 0.085, 0.335), (0.036, 0.028, 0.026))
    head.tube([(-0.080, 0.050, 0.262), (-0.045, 0.028, 0.300), (0, 0.040, 0.348), (0.045, 0.028, 0.300), (0.080, 0.050, 0.262)], [0.003, 0.006, 0.006, 0.006, 0.003], DARK, 5)
    head.pair((0.034, 0.055, 0.312), (0.036, 0.028, 0.034), mix(cream, WHITE, 0.4))
    head.loft([((0, 0.185, 0.20), 0.036, 0.022, fur), ((0, 0.130, 0.29), 0.024, 0.014, fur)], 6)
    head.ball((0, 0.085, 0.335), (0.036, 0.028, 0.026), DARK, 7, 5)
    head.box((0, -0.005, 0.285), (0.062, 0.075, 0.02), WHITE, taper=1.15)
    for s in SIDES:
        head.ball((s * 0.125, 0.045, 0.155), (0.095, 0.08, 0.08), cream, 7, 4)
        head.eye((s * 0.125, 0.165, 0.185), 0.056, (0.25, 0.75, 0.55), (0.55, 0.05, 1), small=True)
        head.box((s * 0.12, 0.245, 0.185), (0.12, 0.028, 0.05), deep, (0.1, s * 0.45, s * 0.35))
        # Ohren mit langen Pinseln
        head.spike((s * 0.14, 0.27, -0.02), (s * 0.20, 0.50, -0.05), 0.090, fur, deep, 5, 0.5)
        head.spike((s * 0.143, 0.285, 0.018), (s * 0.19, 0.43, -0.008), 0.052, tuft, None, 4, 0.4)
        for k in (0, 2):
            head.spike((s * (0.185 + 0.008 * k), 0.42, -0.04), (s * (0.17 + 0.05 * k), 0.61 - 0.03 * k, -0.08), 0.022, deep, tuft, 4)
    # Stirnlampe an einem Lederband
    head.torus((0, 0.225, -0.005), (0, 1, -0.30), 0.232, 0.015, DARK, 12, 3)
    head.loft([((0, 0.29, 0.19), 0.045, 0.045, COPPER), ((0, 0.295, 0.25), 0.058, 0.058, BRASS)], 9)
    head.port((0, 0.297, 0.255), (0, 0.05, 1), 0.044)
    jaw = Model("squirrelJaw")
    jaw.loft([((0, 0, 0), 0.075, 0.025, cream), ((0, -0.005, 0.07), 0.058, 0.022, cream), ((0, 0.0, 0.12), 0.03, 0.014, cream)], 7)
    jaw.loft([((0, 0.02, 0.01), 0.042, 0.009, (0.85, 0.25, 0.32)), ((0, 0.022, 0.09), 0.032, 0.008, (0.95, 0.42, 0.48))], 6)

    # Schwanz: ein Glied entlang +y, im Spiel fuenfmal aneinandergesetzt
    tail = Model("squirrelTail")
    tail.loft([((0, -0.03, 0), 0.075, 0.09, deep), ((0, 0.05, 0), 0.135, 0.155, fur), ((0, 0.15, 0), 0.115, 0.14, fur), ((0, 0.21, 0), 0.075, 0.09, deep)], 6)
    for k in range(5):
        a = 2 * PI * (k + 0.5) / 5
        d = Vector((math.cos(a), 0, math.sin(a)))
        start = Vector((0, 0.05, 0)) + Vector((d.x * 0.11, 0, d.z * 0.125))
        tail.spike(start, start + d * 0.095 + Vector((0, 0.15, 0)), 0.065, fur, tuft, 4, 0.45)
    tip = Model("squirrelTip")
    tip.loft([((0, -0.03, 0), 0.08, 0.10, fur), ((0, 0.06, 0), 0.15, 0.17, tuft), ((0, 0.17, 0), 0.12, 0.14, cream), ((0, 0.34, 0.02), 0.012, 0.012, cream)], 7)
    for k in range(6):
        a = 2 * PI * (k + 0.5) / 6
        d = Vector((math.cos(a), 0, math.sin(a)))
        start = Vector((0, 0.05, 0)) + Vector((d.x * 0.12, 0, d.z * 0.14))
        tip.spike(start, start + d * 0.08 + Vector((0, 0.19, 0)), 0.07, tuft, cream, 4, 0.45)
    tip.torus((0, -0.01, 0), (0, 1, 0), 0.105, 0.02, COPPER, 9, 3)

    paw = Model("paw")
    paw.ball((0, -0.04, 0), (0.115, 0.15, 0.155), fur, 7, 5)
    paw.loft([((0, -0.12, -0.02), 0.07, 0.08, fur), ((0, -0.27, -0.01), 0.05, 0.055, deep)], 7)
    paw.torus((0, -0.235, -0.01), (0, 1, 0), 0.058, 0.014, COPPER, 7, 3)
    paw.ball((0, -0.305, 0.08), (0.078, 0.045, 0.165), deep, 7, 4)
    for x in (-0.04, 0.0, 0.04):
        paw.ball((x, -0.315, 0.225), (0.021, 0.022, 0.035), DARK, 4, 3)
    arm = Model("clutch")
    arm.loft([((0, 0.05, -0.01), 0.05, 0.05, fur), ((0, -0.03, 0), 0.075, 0.075, fur), ((0, -0.14, 0.05), 0.055, 0.055, fur), ((0, -0.21, 0.14), 0.042, 0.042, deep)], 7)
    arm.torus((0, -0.185, 0.105), (0, -0.55, 0.8), 0.050, 0.014, BRASS, 7, 3)
    arm.ball((0, -0.23, 0.18), (0.050, 0.040, 0.055), deep, 6, 4)
    for x in (-0.03, 0.0, 0.03):
        arm.spike((x, -0.235, 0.215), (x * 1.4, -0.262, 0.29), 0.014, DARK, WHITE, 3)

    line = Model("circuit1")
    for s in SIDES:
        line.tube([(s * 0.285, -0.05, -0.10), (s * 0.302, -0.13, 0.03), (s * 0.275, -0.22, 0.10)], 0.012, GLOW, 3)
        line.tube([(s * 0.15, 0.10, -0.29), (s * 0.24, 0.05, -0.16), (s * 0.285, -0.05, -0.10)], 0.012, GLOW, 3)
        line.port((s * 0.288, -0.05, -0.10), (s, 0.1, -0.35), 0.042, seg=7, ring=3)
        line.port((s * 0.085, 0.145, -0.268), (0, 1, 0.1), 0.026, seg=7, ring=3)


# ---------------------------------------------------------------- Nashornkaefer
def beetle():
    hide, plate, gold, rim = (0.30, 0.12, 0.34), (0.52, 0.16, 0.42), (1.0, 0.70, 0.16), (0.95, 0.40, 0.12)
    body = Model("beetle")
    body.loft([((0, -0.02, -0.68), 0.10, 0.08, hide), ((0, 0.0, -0.54), 0.30, 0.20, hide), ((0, 0.01, -0.20), 0.41, 0.25, hide), ((0, 0.01, 0.10), 0.40, 0.24, hide), ((0, 0.0, 0.32), 0.33, 0.21, hide)], 12, belly=mix(hide, DARK, 0.5), level=-0.2)
    # Unter den Fluegeldecken: Kupferrippen und Reaktorschlitze, sichtbar wenn sie aufklappen
    for k in range(3):
        z = 0.04 - k * 0.15
        body.torus((0, 0.01, z), (0, 0, 1), 0.41 - 0.02 * k * k * 0.6, 0.016, COPPER, 10, 3, 0.62)
        body.box((0, 0.25 - 0.012 * k, z - 0.075), (0.30 - 0.03 * k, 0.05, 0.055), HOT, taper=0.8)
    # Halsschild mit Horn
    body.loft([((0, 0.03, 0.17), 0.43, 0.27, rim), ((0, 0.04, 0.22), 0.44, 0.285, plate), ((0, 0.04, 0.36), 0.39, 0.255, plate), ((0, 0.02, 0.50), 0.25, 0.18, plate), ((0, 0.01, 0.54), 0.16, 0.12, rim)], 12)
    body.loft([((0, 0.24, 0.32), 0.085, 0.085, plate), ((0, 0.37, 0.44), 0.060, 0.060, gold), ((0, 0.41, 0.60), 0.040, 0.040, gold), ((0, 0.36, 0.76), 0.006, 0.006, WHITE)], 7)
    body.torus((0, 0.30, 0.375), (0, 0.7, 0.75), 0.075, 0.016, COPPER, 8, 3)
    for s in SIDES:
        body.spike((s * 0.36, 0.08, 0.30), (s * 0.53, 0.17, 0.42), 0.06, rim, gold, 5)

    # Rechte Fluegeldecke. Drehpunkt vorne an der Naht, im Koerper bei (0, 0.20, 0.16)
    shell = Model("beetleShell")
    rows, cols = 7, 5

    def dome(i, k, grow=1.0):
        z = i / rows
        wide = math.sqrt(max(0.0, 1 - (1.08 * z - 0.08) ** 2 * 0.985)) * 0.92 + 0.02
        a = PI / 2 - (PI / 2 + 0.22) * k / cols
        return Vector((0.51 * wide * math.cos(a) * grow, 0.345 * wide * math.sin(a) * grow - 0.20, -0.90 * z))

    for i in range(rows):
        for k in range(cols):
            tone = rim if k == cols - 1 or i == rows - 1 else (mix(gold, rim, 0.35) if k % 2 else gold)
            shell.face([dome(i, k), dome(i, k + 1), dome(i + 1, k + 1), dome(i + 1, k)], tone)
            shell.face([dome(i, k, 0.94), dome(i, k + 1, 0.94), dome(i + 1, k + 1, 0.94), dome(i + 1, k, 0.94)], hide)
    for i, k in ((1.6, 1.5), (3.2, 2.4), (4.8, 1.4)):
        p = dome(i, k)
        shell.ball(p, (0.045, 0.03, 0.05), DARK, 6, 3)
        shell.ball(p + Vector((0.006, 0.014, 0)), (0.028, 0.026, 0.032), rim, 5, 3)

    head = Model("beetleHead")
    head.ball((0, -0.02, 0.06), (0.20, 0.155, 0.19), hide, 9, 6)
    # Wangenplatten, Kiefertaster und Kopfschild geben dem Käfer ein Gesicht mit Tiefe
    head.pair((0.120, -0.055, 0.150), (0.070, 0.050, 0.075), mix(hide, rim, 0.35))
    head.loft([((-0.095, -0.045, 0.215), 0.020, 0.018, rim), ((0, -0.060, 0.255), 0.040, 0.026, rim), ((0.095, -0.045, 0.215), 0.020, 0.018, rim)], 6)
    head.tube([(-0.080, -0.082, 0.225), (0, -0.098, 0.250), (0.080, -0.082, 0.225)], 0.009, DARK, 5)
    head.crease([(0.055, -0.095, 0.225), (0.075, -0.150, 0.265), (0.050, -0.185, 0.290)], [0.016, 0.012, 0.007], rim)
    head.loft([((0, 0.02, 0.17), 0.085, 0.075, gold), ((0, 0.07, 0.36), 0.065, 0.062, gold), ((0, 0.20, 0.51), 0.048, 0.046, gold), ((0, 0.42, 0.55), 0.008, 0.008, WHITE)], 8)
    head.torus((0, 0.045, 0.27), (0, 0.25, 1), 0.075, 0.018, COPPER, 8, 3)
    head.spike((0, 0.10, 0.40), (0, 0.24, 0.36), 0.035, gold, WHITE, 5)
    for s in SIDES:
        head.eye((s * 0.150, 0.045, 0.155), 0.052, HOT, (0.75, 0.15, 1), small=True)
        head.spike((s * 0.08, -0.10, 0.20), (s * 0.035, -0.13, 0.36), 0.035, rim, DARK, 5)
        head.tube([(s * 0.13, 0.08, 0.18), (s * 0.27, 0.19, 0.30), (s * 0.37, 0.17, 0.42)], [0.016, 0.012, 0.010], DARK, 4)
        head.ball((s * 0.375, 0.17, 0.43), (0.030, 0.026, 0.040), GLOW, 6, 4)

    # Beine zweiteilig, beide zeigen nach rechts (+x); Knie nach 0.34 m, Kralle nach weiteren 0.56 m
    upper = Model("bugLeg")
    upper.loft([((-0.04, 0, 0), 0.045, 0.045, hide), ((0.12, 0.01, 0), 0.062, 0.062, plate), ((0.34, 0, 0), 0.042, 0.042, plate)], 5)
    upper.ball((0.34, 0, 0), 0.062, rim, 5, 4)
    lower = Model("bugShin")
    lower.loft([((0, 0, 0), 0.040, 0.040, hide), ((0.14, 0.012, 0), 0.050, 0.050, hide), ((0.42, 0, 0), 0.026, 0.026, hide), ((0.56, 0, 0), 0.007, 0.007, DARK)], 5)
    lower.torus((0.30, 0.003, 0), (1, 0, 0), 0.040, 0.012, COPPER, 6, 3)
    for x in (0.18, 0.36):
        lower.spike((x, 0.03, 0), (x + 0.07, 0.105, 0), 0.018, rim, None, 3)

    line = Model("circuit2")
    for s in SIDES:
        line.tube([(s * 0.30, 0.225, 0.26), (s * 0.40, 0.09, 0.30), (s * 0.36, -0.06, 0.37)], 0.012, GLOW, 3)
        line.tube([(s * 0.10, 0.29, 0.27), (s * 0.30, 0.225, 0.26)], 0.012, GLOW, 3)
        line.port((s * 0.31, 0.215, 0.275), (s * 0.8, 0.8, 0.1), 0.04, seg=7, ring=3)
        line.port((s * 0.385, 0.06, 0.345), (s, 0.1, 0.3), 0.028, seg=7, ring=3)


# ---------------------------------------------------------------- Panzerkrabbe
def crab():
    shell, deep, belly, claw = (0.93, 0.27, 0.13), (0.50, 0.09, 0.17), (1.0, 0.83, 0.55), (1.0, 0.42, 0.12)
    body = Model("crab")

    def coat(d):
        if d.y < -0.25:
            return belly
        return mix(shell, claw, 0.6) if d.y > 0.75 else shell

    body.ball((0, 0.0, -0.02), (0.55, 0.235, 0.41), coat, 13, 7)
    # Gezackter Panzerrand
    for k in range(11):
        a = -0.25 + (PI + 0.5) * k / 10
        d = Vector((math.cos(a), 0, -math.sin(a)))
        start = Vector((d.x * 0.50, 0.045, d.z * 0.365 - 0.02))
        body.spike(start, start + Vector((d.x * 0.135, 0.055, d.z * 0.135)), 0.068, claw, WHITE, 4, 0.7)
    for x, h in ((-0.10, 0.09), (0.0, 0.12), (0.10, 0.09)):
        body.spike((x, 0.09, 0.33), (x * 1.1, 0.10 + h * 0.3, 0.33 + h), 0.05, claw, WHITE, 4)
    # Maul mit Kiefertastern
    body.box((0, -0.055, 0.355), (0.24, 0.09, 0.06), deep, (0.2, 0, 0))
    for s in SIDES:
        body.spike((s * 0.055, -0.03, 0.375), (s * 0.03, -0.155, 0.40), 0.036, belly, deep, 4)
        # Schwimmbeine hinten
        body.loft([((s * 0.30, 0.0, -0.32), 0.05, 0.05, deep), ((s * 0.50, 0.12, -0.46), 0.05, 0.05, deep), ((s * 0.62, 0.03, -0.56), 0.022, 0.075, claw), ((s * 0.70, -0.10, -0.62), 0.008, 0.02, claw)], 6)
    # Kuppel mit Nieten: der Antrieb
    body.loft([((0, 0.20, -0.08), 0.20, 0.17, DARK), ((0, 0.245, -0.08), 0.185, 0.155, STEEL), ((0, 0.265, -0.08), 0.14, 0.12, BRASS)], 12)
    body.port((0, 0.262, -0.08), (0, 1, 0), 0.105)
    for k in range(6):
        a = 2 * PI * k / 6
        body.ball((0.167 * math.cos(a), 0.252, -0.08 + 0.14 * math.sin(a)), 0.019, BRASS, 4, 3)

    # Stielaugen, Drehpunkt am Ansatz
    eyes = Model("crabEyes")
    for s in SIDES:
        eyes.tube([(s * 0.13, -0.04, 0), (s * 0.155, 0.10, 0.02), (s * 0.165, 0.20, 0.03)], [0.045, 0.034, 0.042], deep, 5)
        eyes.torus((s * 0.158, 0.13, 0.024), (0.05 * s, 1, 0.05), 0.040, 0.012, BRASS, 7, 3)
        eyes.ball((s * 0.165, 0.262, 0.012), (0.082, 0.080, 0.070), shell, 7, 5)  # Lid
        eyes.eye((s * 0.165, 0.255, 0.035), 0.075, HOT, (0.1, 0.0, 1), small=True)

    # Arm vom Panzer nach vorne (+z), dann Schere mit fester Oberseite und beweglichem Unterfinger
    arm = Model("crabArm")
    arm.loft([((0, 0, -0.05), 0.06, 0.06, deep), ((0, 0.02, 0.10), 0.085, 0.085, deep), ((0, 0.02, 0.24), 0.075, 0.075, deep), ((0, 0, 0.32), 0.055, 0.055, deep)], 8)
    arm.ball((0, 0, 0.32), 0.082, COPPER, 7, 4)
    pincer = Model("pincer")
    pincer.loft([((0, 0, 0.0), 0.06, 0.07, claw), ((0, 0.02, 0.10), 0.125, 0.16, claw), ((0, 0.03, 0.24), 0.14, 0.185, claw), ((0, 0.09, 0.34), 0.105, 0.115, claw), ((0, 0.13, 0.46), 0.075, 0.075, claw), ((0, 0.10, 0.58), 0.048, 0.048, WHITE), ((0, 0.03, 0.67), 0.006, 0.006, WHITE)], 9)
    for k in range(3):
        pincer.spike((0, 0.19 - k * 0.012, 0.20 + k * 0.10), (0, 0.285 - k * 0.018, 0.16 + k * 0.10), 0.034, belly, WHITE, 4)
        pincer.spike((0, 0.05, 0.36 + k * 0.075), (0, -0.005, 0.37 + k * 0.075), 0.026, WHITE, None, 4)
    pincer.box((0, 0.045, 0.40), (0.05, 0.022, 0.22), HOT)
    pincer.port((0.136, 0.03, 0.20), (1, 0.05, 0), 0.055, seg=8, ring=3)
    pincer.torus((0, 0.0, 0.03), (0, 0, 1), 0.085, 0.022, BRASS, 8, 3)
    finger = Model("crabFinger")  # Drehpunkt in der Schere bei (0, -0.06, 0.27)
    finger.loft([((0, 0.0, -0.03), 0.075, 0.075, claw), ((0, -0.045, 0.10), 0.080, 0.072, claw), ((0, -0.045, 0.22), 0.055, 0.050, claw), ((0, -0.02, 0.32), 0.034, 0.034, WHITE), ((0, 0.045, 0.385), 0.005, 0.005, WHITE)], 8)
    finger.box((0, 0.024, 0.14), (0.045, 0.02, 0.18), HOT)
    for k in range(2):
        finger.spike((0, 0.015, 0.11 + k * 0.085), (0, 0.068, 0.12 + k * 0.085), 0.024, WHITE, None, 4)

    # Laufbeine zweiteilig nach rechts (+x); Knie nach 0.32 m, Spitze nach weiteren 0.52 m
    upper = Model("crabLeg")
    upper.loft([((-0.05, 0, 0), 0.05, 0.05, deep), ((0.12, 0.012, 0), 0.050, 0.066, shell), ((0.32, 0, 0), 0.038, 0.046, shell)], 5)
    upper.ball((0.32, 0, 0), 0.055, COPPER, 5, 4)
    lower = Model("crabShin")
    lower.loft([((0, 0, 0), 0.036, 0.036, deep), ((0.13, 0.012, 0), 0.036, 0.052, deep), ((0.36, 0, 0), 0.024, 0.030, deep), ((0.52, -0.01, 0), 0.005, 0.005, WHITE)], 5)
    lower.torus((0.26, 0.004, 0), (1, 0, 0), 0.038, 0.011, BRASS, 6, 3)

    line = Model("circuit4")
    for s in SIDES:
        line.tube([(s * 0.19, 0.225, -0.05), (s * 0.31, 0.200, 0.03), (s * 0.42, 0.15, -0.04), (s * 0.50, 0.095, 0.03)], 0.014, GLOW, 3)
        line.tube([(s * 0.31, 0.200, 0.03), (s * 0.27, 0.175, 0.20)], 0.012, GLOW, 3)
        line.port((s * 0.27, 0.178, 0.205), (s * 0.35, 1, 0.5), 0.036, seg=7, ring=3)
        line.port((s * 0.34, 0.185, -0.17), (s * 0.45, 1, -0.3), 0.036, seg=7, ring=3)


# ---------------------------------------------------------------- Riesenbiene
BEE_GOLD, BEE_AMBER, BEE_BLACK, BEE_CREAM = (1.0, 0.74, 0.10), (1.0, 0.50, 0.08), (0.17, 0.13, 0.22), (1.0, 0.92, 0.66)


def bee_body(name="bee", pose=None):
    """Kopf, Brust, Beine. pose: None = Ruhe, "hurt" = getroffen, "flee" = Flucht (beide in build_sting_gear.py)."""
    gold, amber, black, cream = BEE_GOLD, BEE_AMBER, BEE_BLACK, BEE_CREAM
    body = Model(name)
    body.salt, body.rng = sum(map(ord, "bee")) % 97, random.Random("bee")  # gleiches Fell in jeder Haltung
    body.ball((0, 0.05, -0.02), (0.34, 0.335, 0.33), gold, 11, 8)
    ring_of_fur(body, (0, 0.05, 0.18), 0.28, 0.28, 13, 0.13, lambda d: cream if d.y > -0.2 else amber, WHITE, 0.10, -0.10)
    ring_of_fur(body, (0, 0.05, 0.02), 0.34, 0.33, 14, 0.09, amber, gold, 0.11, -0.17)
    # Messinggeschirr mit Fluegelmotoren
    body.torus((0, 0.05, -0.12), (0, 0, 1), 0.335, 0.026, BRASS, 14, 5)
    for s in SIDES:
        body.ball((s * 0.235, 0.25, -0.10), (0.085, 0.075, 0.12), COPPER, 8, 5)
        body.torus((s * 0.255, 0.265, -0.10), (s * 0.8, 0.6, 0), 0.065, 0.016, BRASS, 9, 4)
        body.port((s * 0.335, 0.03, -0.12), (s, 0, 0), 0.045)
        body.tube([(s * 0.09, 0.38, -0.12), (s * 0.12, 0.40, 0.02), (s * 0.07, 0.36, 0.14)], 0.014, GLOW, 4)
    body.port((0, 0.392, -0.12), (0, 1, 0), 0.055, HOT)
    # Kopf mit grossen Facettenaugen
    body.ball((0, 0.04, 0.40), (0.235, 0.225, 0.20), black, 10, 7)
    body.ball((0, 0.00, 0.50), (0.13, 0.125, 0.12), gold, 8, 6)
    if pose:
        bee_panic(body, pose)
        return
    for s in SIDES:
        body.ball((s * 0.165, 0.085, 0.475), (0.115, 0.145, 0.125), lambda d: (0.10, 0.44, 0.52) if d.y < 0.35 else (0.35, 0.85, 0.88), 9, 7)
        body.torus((s * 0.150, 0.085, 0.462), (s * 0.75, 0.1, 0.65), 0.128, 0.018, BRASS, 12, 4, 1.15)
        body.ball((s * 0.225, 0.150, 0.565), 0.024, WHITE, 5, 4)
        body.tube([(s * 0.07, 0.22, 0.49), (s * 0.12, 0.42, 0.60), (s * 0.21, 0.55, 0.78)], [0.020, 0.015, 0.012], black, 5)
        body.ball((s * 0.215, 0.56, 0.80), 0.042, HOT, 7, 5)
        body.spike((s * 0.055, -0.08, 0.56), (s * 0.02, -0.16, 0.64), 0.03, black, amber, 4)
        for z, reach in ((0.14, 0.10), (-0.02, 0.0), (-0.17, -0.14)):
            body.tube([(s * 0.18, -0.18, z), (s * 0.31, -0.24, z + reach * 0.5), (s * 0.27, -0.40, z + reach), (s * 0.24, -0.44, z + reach + 0.06)], [0.030, 0.028, 0.020, 0.012], black, 5)
        body.ball((s * 0.30, -0.27, -0.26), (0.05, 0.075, 0.055), HOT, 7, 5)  # Pollenhoeschen


def bee_panic(body, pose):
    """Gesicht, Fuehler und Beine der getroffenen und der fliehenden Biene. Augen und Beine sitzen wie in Ruhe."""
    gold, amber, black = BEE_GOLD, BEE_AMBER, BEE_BLACK
    hurt = pose == "hurt"
    for s in SIDES:
        eye = Vector((s * 0.165, 0.085, 0.475))
        body.torus((s * 0.150, 0.085, 0.462), (s * 0.75, 0.1, 0.65), 0.128, 0.018, BRASS, 12, 4, 1.15)
        look = Vector((s * 0.55, 0.05, 0.83)).normalized()
        side = Vector((0, 1, 0)).cross(look).normalized() * s  # nach aussen
        if hurt:  # fest zugekniffen: Lid mit einer Falte, die nach innen spitz zulaeuft
            body.ball(eye, (0.115, 0.145, 0.125), lambda d: amber if abs(d.y) > 0.55 else gold, 11, 8)

            def lid(a, b):  # Punkt auf dem Augapfel
                d = look * 0.115 + side * a + Vector((0, b, 0))
                return eye + d / math.sqrt((d.x / 0.115) ** 2 + (d.y / 0.145) ** 2 + (d.z / 0.125) ** 2) * 0.99

            body.tube([lid(0.050, 0.062), lid(0.012, 0.030), lid(-0.048, 0.0), lid(0.012, -0.030), lid(0.050, -0.062)], [0.010, 0.016, 0.020, 0.016, 0.010], black, 6)
        else:  # weit aufgerissen, kleine Pupille
            body.ball(eye, (0.122, 0.158, 0.128), WHITE, 11, 8)
            body.ball(eye + look * 0.098, (0.052, 0.062, 0.045), (0.10, 0.44, 0.52), 9, 6)
            body.ball(eye + look * 0.128, (0.026, 0.032, 0.024), black, 7, 5)
            body.ball(eye + look * 0.140 + Vector((0, 0.030, 0)) + side * 0.016, 0.014, WHITE, 5, 4)
            body.tube([(s * 0.060, 0.262, 0.545), (s * 0.130, 0.275, 0.560), (s * 0.215, 0.215, 0.520)], [0.012, 0.020, 0.010], black, 5)  # Braue
        # Fuehler: beim Treffer geknickt, auf der Flucht nach hinten geweht
        path = ([(0.07, 0.22, 0.49), (0.15, 0.37, 0.52), (0.13, 0.43, 0.40), (0.25, 0.53, 0.33)] if hurt
                else [(0.07, 0.22, 0.49), (0.11, 0.37, 0.44), (0.17, 0.46, 0.24), (0.24, 0.50, 0.00)])  # fmt: skip
        body.tube([(s * x, y, z) for x, y, z in path], [0.020, 0.016, 0.014, 0.012], black, 5)
        body.ball((s * path[-1][0], path[-1][1], path[-1][2]), 0.042, HOT, 7, 5)
        # Beine: beim Treffer steif abgespreizt, auf der Flucht unter dem Bauch nach hinten gestreckt
        for z, reach in ((0.14, 0.16), (-0.02, 0.0), (-0.17, -0.16)):
            leg = ([(0.18, -0.18, z), (0.36, -0.20, z + reach * 0.6), (0.50, -0.29, z + reach * 1.2), (0.56, -0.26, z + reach * 1.4)] if hurt
                   else [(0.17, -0.19, z), (0.24, -0.33, z - 0.05), (0.20, -0.39, z - 0.21), (0.17, -0.37, z - 0.29)])  # fmt: skip
            body.tube([(s * x, y, q) for x, y, q in leg], [0.030, 0.028, 0.020, 0.012], black, 5)
        body.ball((s * 0.30, -0.27, -0.26) if hurt else (s * 0.225, -0.33, -0.27), (0.05, 0.075, 0.055), HOT, 7, 5)  # Pollenhoeschen
    # Offener Mund: Schrei beim Treffer, kleines o auf der Flucht
    wide, high = (0.080, 0.062) if hurt else (0.042, 0.050)
    body.ball((0, -0.062, 0.592), (wide, high, 0.040), (0.38, 0.09, 0.12), 9, 6)
    if hurt:
        body.ball((0, -0.092, 0.612), (0.046, 0.024, 0.028), (0.95, 0.42, 0.40), 7, 5)


def bee_belly(name="beeBelly", bare=False):
    """Hinterleib: Drehpunkt an der Taille, im Koerper bei (0, 0.03, -0.30). bare = der Stachel ist weg."""
    gold, black = BEE_GOLD, BEE_BLACK
    belly = Model(name)
    belly.salt = sum(map(ord, "beeBelly")) % 97
    size = (0.10, 0.27, 0.345, 0.36, 0.33, 0.255, 0.15, 0.05)
    rings = []
    for i, r in enumerate(size):
        rings.append(((0, -0.008 * i * i * 0.5, 0.02 - i * 0.125), r, r * 0.98, black if i % 2 else gold))
    belly.loft(rings, 12)
    for i in (2, 4):
        (x, y, z), r = rings[i][0], size[i]
        belly.torus((x, y, z), (0, 0, 1), r, 0.022, BRASS, 14, 4)
    for s in SIDES:
        for i in (1, 3, 5):
            (x, y, z), r = rings[i][0], (size[i] + size[i + 1]) / 2
            belly.box((s * r * 0.97, y, z - 0.062), (0.035, 0.12 - 0.012 * i, 0.045), GLOW)
    if bare:  # leere Fassung mit Pflasterkreuz
        end, back = Vector((0, -0.188, -0.862)), Vector((0, -0.21, -0.98)).normalized()
        belly.torus(end, back, 0.046, 0.014, BRASS, 12, 5)
        up = Vector((1, 0, 0)).cross(back).normalized()
        for turn in (0.75, -0.75):
            way = Vector((1, 0, 0)) * math.cos(turn) + up * math.sin(turn)
            over = way.cross(back).normalized()
            lift = 0.052 if turn > 0 else 0.042
            strip = [way * t * 0.105 + back * (lift - 7.5 * (t * 0.105) ** 2) for t in (-1, -0.76, -0.55, -0.3, 0, 0.3, 0.55, 0.76, 1)]
            for a, b in zip(strip, strip[1:]):
                tone = (0.96, 0.74, 0.60) if abs((a + b).dot(way)) > 0.085 else (0.99, 0.90, 0.80)
                q = [end + a - over * 0.027, end + a + over * 0.027, end + b + over * 0.027, end + b - over * 0.027]
                belly.raw(q, tone)
                belly.raw([p - back * 0.012 for p in reversed(q)], tone)
                for i, j in ((0, 3), (1, 2)):
                    belly.raw([q[i], q[j], q[j] - back * 0.012, q[i] - back * 0.012], tone)
    else:
        belly.spike((0, -0.19, -0.84), (0, -0.235, -1.05), 0.045, STEEL, HOT, 6)


def bee_wing():
    wing = Model("wing")  # nach rechts, Hinterkante bei -z
    glass, edge = (0.72, 0.93, 1.0), BRASS
    wing.sheet([(0, 0, 0.05), (0.45, 0.03, 0.08), (0.90, 0.05, 0.03), (1.12, 0.05, -0.12), (1.05, 0.05, -0.30), (0.72, 0.03, -0.38), (0.30, 0.01, -0.25), (0, 0, -0.07)], glass, 0.012, 1, mix(glass, WHITE, 0.5))
    wing.sheet([(0.02, -0.01, -0.06), (0.35, -0.01, -0.24), (0.66, -0.01, -0.42), (0.62, -0.01, -0.62), (0.42, -0.01, -0.74), (0.20, -0.01, -0.58), (0.03, -0.01, -0.22)], mix(glass, (0.55, 0.8, 1.0), 0.6), 0.010, 1, glass)
    wing.tube([(0, 0.004, 0.05), (0.45, 0.034, 0.08), (0.90, 0.054, 0.03), (1.12, 0.054, -0.12)], [0.030, 0.022, 0.016, 0.008], edge, 5)
    wing.tube([(0.02, 0.006, 0.0), (0.45, 0.04, -0.10), (0.98, 0.06, -0.24)], [0.018, 0.012, 0.006], edge, 4)
    wing.tube([(0.30, 0.03, -0.05), (0.62, 0.045, -0.30)], [0.012, 0.006], edge, 4)
    wing.tube([(0.03, 0.0, -0.10), (0.30, 0.006, -0.38), (0.42, 0.004, -0.70)], [0.015, 0.010, 0.005], edge, 4)
    wing.ball((1.10, 0.055, -0.14), (0.035, 0.022, 0.045), GLOW, 6, 4)


def bee():
    bee_body()
    bee_belly()
    bee_wing()


gorilla()
wolf()
squirrel()
beetle()
crab()
bee()

# ---------------------------------------------------------------- Braunbaer
def brown_bear():
    """Gleiche Drehpunkte und Masse wie bear(), damit DrawBear nur die Namen tauscht."""
    fur, dark, tan = (0.47, 0.26, 0.13), (0.31, 0.16, 0.09), (0.80, 0.56, 0.33)
    strap = (0.13, 0.42, 0.36)
    body = Model("brownBody")
    body.loft(
        [
            ((0, -0.02, -0.95), 0.16, 0.18, dark),
            ((0, 0.02, -0.80), 0.40, 0.40, fur),
            ((0, 0.05, -0.45), 0.50, 0.50, fur),
            ((0, 0.00, -0.05), 0.47, 0.47, fur),
            ((0, 0.06, 0.35), 0.48, 0.52, fur),
            ((0, 0.12, 0.65), 0.38, 0.42, fur),
            ((0, 0.16, 0.90), 0.26, 0.28, dark),
        ],
        12,
        belly=dark,
        level=-0.3,
    )
    body.ball((0, 0.44, 0.40), (0.27, 0.20, 0.30), mix(fur, tan, 0.22), 10, 6)  # Schulterbuckel
    for row, (z, y, r) in enumerate(((0.72, 0.14, 0.33), (0.56, 0.12, 0.42), (0.34, 0.08, 0.49))):
        for k in range(12):
            a = PI * (k + 0.5 * (row % 2)) / 11 - 0.05
            d = Vector((math.cos(a), math.sin(a), 0))
            start = Vector((0, y, z)) + d * r * (0.92 if row else 0.85)
            body.spike(start, start + d * 0.09 + Vector((0, -0.03, -0.20)), 0.09, (fur, dark, mix(fur, tan, 0.3))[(k + row) % 3], None, 4, 0.5)
    body.ball((0, 0.02, 0.88), (0.17, 0.16, 0.08), tan, 8, 5)  # helle Brust
    # Tragegurte, Lederrolle mit Laub und leuchtendes Honigfass auf dem Ruecken
    for z, big in ((0.10, 0.478), (-0.50, 0.502)):
        body.torus((0, 0.03, z), (0, 0, 1), big, 0.026, strap, 16, 4)
        for s in SIDES:
            body.box((s * (big + 0.012), 0.10, z), (0.035, 0.10, 0.09), BRASS)
    for z0, z1, r0, r1 in ((-0.52, -0.40, 0.13, 0.17), (-0.40, -0.18, 0.17, 0.17), (-0.18, -0.06, 0.17, 0.13)):
        body.loft([((0, 0.64, z0), r0, r0, (0.62, 0.36, 0.17)), ((0, 0.64, z1), r1, r1, (0.62, 0.36, 0.17))], 10)
    for z in (-0.40, -0.18):
        body.torus((0, 0.64, z), (0, 0, 1), 0.172, 0.016, BRASS, 12, 4)
    for s in SIDES:
        body.port((s * 0.168, 0.66, -0.29), (s, 0.15, 0), 0.055, HOT)
    body.port((0, 0.64, -0.525), (0, 0, -1), 0.07, HOT)
    body.tube([(0, 0.80, -0.29), (0, 0.87, -0.29)], [0.05, 0.04], BRASS, 7)
    for k, (x, z, tone) in enumerate(((-0.13, 0.12, EMBER), (0.10, 0.20, (0.86, 0.22, 0.12)), (0.02, 0.05, (0.95, 0.72, 0.20)))):
        body.spike((x, 0.55 + 0.03 * k, z - 0.08), (x + 0.05, 0.63 + 0.03 * k, z + 0.08), 0.06, tone, None, 5, 0.25)
    body.ball((0, 0.10, -0.98), (0.08, 0.08, 0.09), dark, 7, 5)

    head = Model("brownHead")
    head.loft([((0, 0.0, -0.12), 0.24, 0.24, fur), ((0, 0.05, 0.10), 0.25, 0.235, fur), ((0, 0.05, 0.27), 0.20, 0.18, tan), ((0, 0.01, 0.40), 0.125, 0.115, tan), ((0, -0.005, 0.55), 0.095, 0.082, tan)], 10, belly=mix(tan, dark, 0.3), level=-0.5)
    head.ball((0, 0.045, 0.57), (0.06, 0.045, 0.04), DARK, 7, 5)
    head.snout([(0.05, 0.27, 0.20, 0.18), (0.01, 0.40, 0.125, 0.115), (-0.005, 0.54, 0.095, 0.082)], tan, ((0, 0.045, 0.57), (0.06, 0.045, 0.04)), cheeks=((0.185, 0.02, 0.16), (0.085, 0.10, 0.11), mix(fur, tan, 0.4)), whiskers=True)
    head.loft([((0, 0.225, 0.20), 0.055, 0.030, fur), ((0, 0.130, 0.38), 0.045, 0.028, mix(fur, tan, 0.4)), ((0, 0.075, 0.54), 0.036, 0.018, tan)], 7)  # Nasenrücken
    for s in SIDES:
        head.ball((s * 0.19, 0.25, 0.02), (0.085, 0.09, 0.045), dark, 8, 5)
        head.ball((s * 0.192, 0.25, 0.045), (0.048, 0.052, 0.03), tan, 7, 4)
        head.eye((s * 0.115, 0.15, 0.30), 0.036, (0.95, 0.58, 0.14))
        head.box((s * 0.115, 0.205, 0.30), (0.10, 0.026, 0.05), dark, (0.2, 0, s * -0.35))
        head.spike((s * 0.21, 0.02, 0.12), (s * 0.27, -0.08, 0.0), 0.085, mix(fur, tan, 0.3), dark, 5, 0.5)
        for z in (0.44, 0.50):
            head.spike((s * 0.06, -0.06, z), (s * 0.058, -0.125, z + 0.005), 0.016, WHITE, None, 4)
    head.torus((0, 0.0, -0.10), (0, 0.15, 1), 0.245, 0.03, strap, 14, 5)
    head.port((0, -0.235, -0.055), (0, -1, 0.7), 0.05, HOT)

    jaw = Model("brownJaw")
    jaw.loft([((0, 0, 0), 0.13, 0.05, dark), ((0, -0.01, 0.17), 0.095, 0.045, tan), ((0, 0.0, 0.29), 0.06, 0.03, tan)], 8)
    jaw.loft([((0, 0.042, 0.04), 0.06, 0.014, (0.95, 0.42, 0.48)), ((0, 0.045, 0.24), 0.045, 0.012, (0.95, 0.42, 0.48))], 6)
    for s in SIDES:
        for z in (0.20, 0.26):
            jaw.spike((s * 0.05, 0.02, z), (s * 0.052, 0.085, z + 0.004), 0.014, WHITE, None, 4)

    leg = Model("brownLeg")
    leg.loft([((0, 0.20, 0), 0.13, 0.19, fur), ((0, 0.03, 0), 0.185, 0.24, fur), ((0, -0.20, 0), 0.155, 0.18, fur), ((0, -0.43, 0), 0.125, 0.135, dark)], 9)
    paw = Model("brownPaw")
    paw.loft([((0, 0.05, 0), 0.125, 0.135, dark), ((0, -0.18, 0), 0.115, 0.12, dark), ((0, -0.33, 0.01), 0.135, 0.145, dark)], 9)
    paw.ball((0, -0.36, 0.07), (0.165, 0.085, 0.21), dark, 9, 6)
    for x in (-0.10, -0.035, 0.035, 0.10):
        paw.spike((x, -0.37, 0.24), (x * 1.1, -0.42, 0.34), 0.026, tan, WHITE, 4)


# ---------------------------------------------------------------- Chrom: Schuhe des Braunbaeren, Schlagring des Eisbaeren
def bear_chrome():
    """Drehpunkt wie bearPaw und brownPaw. Graue Flaechen spiegeln, bunte behalten ihre Farbe."""
    red, sole = (0.92, 0.16, 0.14), (0.15, 0.16, 0.22)
    shoe = Model("bearShoe", 0.02)
    # Schaft um das Bein, vorne offen fuer die Zunge
    shoe.loft([((0, -0.17, -0.005), 0.168, 0.172, CHROME), ((0, -0.25, 0.0), 0.172, 0.180, CHROME), ((0, -0.36, 0.0), 0.185, 0.20, CHROME)], 14, caps=False)
    shoe.torus((0, -0.17, -0.005), (0, 1, 0), 0.165, 0.024, CHROME, 14, 6)
    # Fuss von der Ferse bis zur runden Kappe
    shoe.loft(
        [
            ((0, -0.355, -0.225), 0.09, 0.05, CHROME),
            ((0, -0.345, -0.18), 0.155, 0.095, CHROME),
            ((0, -0.335, -0.02), 0.190, 0.115, CHROME),
            ((0, -0.340, 0.12), 0.200, 0.112, CHROME),
            ((0, -0.350, 0.25), 0.200, 0.100, CHROME),
            ((0, -0.362, 0.35), 0.165, 0.080, CHROME),
            ((0, -0.375, 0.405), 0.090, 0.045, CHROME),
        ],
        14,
    )
    shoe.torus((0, -0.335, 0.215), (0, 0.35, 1), 0.200, 0.014, CHROME, 16, 5, 0.53)  # Naht der Kappe
    # Sohle: umlaufendes dunkles Gummi mit rotem Streifen
    outline = [(0.0, -0.245), (0.10, -0.225), (0.165, -0.15), (0.19, 0.0), (0.212, 0.15), (0.208, 0.28), (0.165, 0.375), (0.08, 0.43)]
    outline += [(-x, z) for x, z in reversed(outline[1:])]
    for y0, y1, tone, grow in ((-0.460, -0.415, sole, 1.0), (-0.415, -0.392, red, 1.02)):
        for k in range(len(outline)):
            (ax, az), (bx, bz) = outline[k], outline[(k + 1) % len(outline)]
            low = [Vector((x * grow, y0, z * grow)) for x, z in ((ax, az), (bx, bz))]
            high = [Vector((p.x, y1, p.z)) for p in low]
            shoe.face([low[0], low[1], high[1], high[0]], tone)
            shoe.face([low[0], low[1], (0, y0, 0.08)], tone)
            shoe.face([high[0], high[1], (0, y1, 0.08)], tone)
    # Zunge, Schnuersenkel und Leuchtstreifen an der Ferse
    shoe.box((0, -0.175, 0.185), (0.15, 0.15, 0.035), sole, (-0.25, 0, 0))
    for y, z in ((-0.205, 0.178), (-0.232, 0.20), (-0.247, 0.235)):
        shoe.tube([(-0.085, y - 0.012, z - 0.004), (0, y + 0.012, z + 0.022), (0.085, y - 0.012, z - 0.004)], 0.013, red, 4)
    for s in SIDES:
        shoe.spike((s * 0.05, -0.205, 0.215), (s * 0.13, -0.225, 0.235), 0.028, red, None, 4, 0.5)
        shoe.port((s * 0.196, -0.325, 0.03), (s, 0.1, 0), 0.036, GLOW, CHROME)
    shoe.box((0, -0.27, -0.186), (0.05, 0.12, 0.02), GLOW)

    ring = Model("bearKnuckle", 0.02)
    xs = (-0.126, -0.042, 0.042, 0.126)
    for x in xs:
        z = 0.262 - abs(x) * 0.42
        turn = x * 1.3
        ring.torus((x, -0.352, z), (turn, 0.1, 1), 0.050, 0.021, CHROME, 10, 6, 1.15)
        ring.box((x, -0.285, z + 0.012), (0.082, 0.062, 0.075), CHROME, (0.1, -turn * 0.8, 0), 0.8)
        d = Vector((turn, 0.12, 1)).normalized()
        ring.spike(Vector((x, -0.292, z + 0.035)), Vector((x, -0.292, z + 0.035)) + d * 0.10, 0.034, CHROME, None, 5)
    # Buegel ueber den Handruecken und Leuchtsteg
    ring.tube([(-0.178, -0.36, 0.05), (-0.155, -0.292, 0.13), (-0.06, -0.250, 0.20), (0.06, -0.250, 0.20), (0.155, -0.292, 0.13), (0.178, -0.36, 0.05)], 0.026, CHROME, 7)
    ring.tube([(-0.11, -0.243, 0.195), (0, -0.226, 0.215), (0.11, -0.243, 0.195)], 0.013, EMBER, 5)

    # Flammenzunge: Fuss im Ursprung, Hoehe 1
    flame = Model("knuckleFlame", 0.03)
    red = (1.0, 0.25, 0.06)
    flame.loft(
        [((0, 0, 0), 0.07, 0.07, HOT), ((0.01, 0.12, 0), 0.17, 0.15, HOT), ((-0.01, 0.30, 0.01), 0.19, 0.16, HOT), ((-0.05, 0.52, 0.02), 0.135, 0.12, EMBER), ((0.0, 0.76, 0.0), 0.07, 0.065, red), ((0.06, 1.0, -0.01), 0.004, 0.004, red)],
        8,
    )
    for s, h, z in ((-1, 0.62, 0.05), (1, 0.50, -0.05)):
        flame.loft([((s * 0.05, 0.02, z), 0.06, 0.06, HOT), ((s * 0.15, 0.16, z), 0.09, 0.08, EMBER), ((s * 0.20, h * 0.62, z), 0.055, 0.05, red), ((s * 0.17, h, z), 0.004, 0.004, red)], 6)


# ---------------------------------------------------------------- Respawnkanister: ein Helfer in Form des Buchstabens R
def letter_r():
    """Aufgeblasenes R mit einem Auge in der Punze. Es schaut nach +z; wer davor steht, hat -x rechts von sich.

    Der Umriss ist deshalb in Bildkoordinaten (rechts, oben) aus Sicht des Betrachters angegeben, flip rechnet sie um.
    Hoehe 1, Mitte im Ursprung. Ansatz der Arme: StarShoulder in Fernlicht.StarRendering.cs.
    """
    yellow, warm, purple = (1.0, 0.81, 0.03), (1.0, 0.62, 0.02), (0.56, 0.16, 0.86)
    lilac = mix(purple, DARK, 0.35)
    flip = lambda right, up, z=0.0: Vector((-right, up, z))
    body = Model("starBody", 0.03)

    def stroke(model, points, seg=14, tone=yellow):
        """Strich eines Buchstabens: (rechts, oben, halbe Breite, halbe Tiefe) je Punkt, abgeflacht wie ein Ballon."""
        loops, centres = [], []
        for i, (px, py, half, deep) in enumerate(points):
            q, p = points[min(i + 1, len(points) - 1)], points[max(i - 1, 0)]
            way = Vector((q[0] - p[0], q[1] - p[1])).normalized()
            loop = []
            for k in range(seg):
                a = 2 * PI * (k + 0.5) / seg
                co, si = math.cos(a), math.sin(a)
                co, si = math.copysign(abs(co) ** 0.72, co), math.copysign(abs(si) ** 0.72, si)
                loop.append((flip(px - way.y * half * co, py + way.x * half * co, deep * si), abs(co)))
            loops.append(loop)
            centres.append(flip(px, py))
        for i in range(len(loops) - 1):
            for k in range(seg):
                n = (k + 1) % seg
                edge = (loops[i][k][1] + loops[i][n][1]) / 2
                model.face([loops[i][k][0], loops[i][n][0], loops[i + 1][n][0], loops[i + 1][k][0]], mix(tone, warm, max(0, edge - 0.55) * 1.7))
        for loop, mid in ((loops[0], centres[0]), (loops[-1], centres[-1])):
            for k in range(seg):
                model.face([loop[k][0], loop[(k + 1) % seg][0], mid], warm)

    # Stamm, Bogen und Bein. Die Enden sind rund, der Bogen laesst die Punze fuer das Auge frei.
    stroke(body, [(-0.225, y, w, d) for y, w, d in ((-0.5, 0.055, 0.05), (-0.485, 0.088, 0.09), (-0.44, 0.112, 0.125), (-0.25, 0.112, 0.14), (0.0, 0.112, 0.145), (0.25, 0.112, 0.14), (0.43, 0.112, 0.125), (0.480, 0.092, 0.09), (0.5, 0.055, 0.05))])
    cx, cy, rx, ry = 0.030, 0.205, 0.235, 0.215  # Mitte und Halbachsen der Bogenlinie
    bow = [(-0.20, cy + ry, 0.080, 0.120), (-0.08, cy + ry, 0.080, 0.128)]
    for k in range(13):
        a = PI / 2 - PI * k / 12
        bow.append((cx + rx * math.copysign(abs(math.cos(a)) ** 0.85, math.cos(a)), cy + ry * math.sin(a), 0.080 + 0.010 * math.cos(a), 0.130))
    bow += [(-0.08, cy - ry, 0.080, 0.128), (-0.20, cy - ry, 0.080, 0.120)]
    stroke(body, bow, 12)
    stroke(body, [(-0.015, 0.03, 0.085, 0.10), (0.03, -0.04, 0.108, 0.135), (0.12, -0.19, 0.108, 0.142), (0.215, -0.35, 0.108, 0.135), (0.262, -0.43, 0.104, 0.120), (0.288, -0.475, 0.082, 0.085), (0.300, -0.495, 0.045, 0.045)])

    # Genau ein Auge: Der Augapfel fuellt die Punze, ein dunkler Rand setzt sie ab. Hinten schliesst ihn eine Kappe.
    ex, ey = 0.018, cy
    centre = flip(ex, ey, 0.020)
    body.ball(centre, (0.158, 0.118, 0.146), lambda d: WHITE if d.y > -0.25 else lilac, 14, 9, Matrix.Rotation(PI / 2, 3, "X"))
    body.box(flip(-0.045, ey, 0), (0.21, 0.29, 0.11), lilac)  # schliesst die Ecken neben dem runden Auge
    body.torus(flip(ex, ey, 0.092), (0, 0, 1), 0.140, 0.022, lilac, 20, 6, 0.93)
    body.torus(flip(ex, ey, -0.092), (0, 0, 1), 0.140, 0.022, lilac, 20, 6, 0.93)
    body.ball(flip(ex, ey - 0.004, 0.120), (0.094, 0.094, 0.048), (0.16, 0.52, 0.98), 14, 6)
    body.ball(flip(ex, ey - 0.004, 0.152), (0.052, 0.056, 0.030), DARK, 12, 5)
    body.ball(flip(ex + 0.030, ey + 0.036, 0.172), (0.022, 0.022, 0.014), WHITE, 8, 4)
    body.ball(flip(ex - 0.030, ey - 0.034, 0.172), (0.011, 0.011, 0.010), WHITE, 6, 4)

    # Laecheln und Wangen auf der Taille unter dem Auge
    smile = [(-0.092, -0.010), (-0.060, -0.040), (-0.008, -0.054), (0.044, -0.040), (0.076, -0.010)]
    body.tube([flip(a, b, 0.140 + 0.010 * (1 - abs(a + 0.008) / 0.09)) for a, b in smile], [0.008, 0.013, 0.015, 0.013, 0.008], (0.30, 0.06, 0.28), 6)
    for px in (-0.165, 0.140):
        body.ball(flip(px, 0.000, 0.138), (0.030, 0.021, 0.012), (1.0, 0.42, 0.40), 8, 4)

    def dot(model, place, normal, r):
        turn = Vector((0, 0, 1)).rotation_difference(Vector(normal).normalized()).to_matrix()
        model.ball(place, (r, r, 0.012), purple, 8, 4, turn)

    # Lila Punkte: vorne, hinten und auf den Kanten
    for px, py, r, z in ((-0.235, 0.40, 0.032, 0.128), (-0.275, 0.29, 0.019, 0.128), (-0.215, 0.205, 0.024, 0.140), (-0.270, 0.10, 0.028, 0.136), (-0.195, -0.135, 0.022, 0.140), (-0.260, -0.21, 0.031, 0.138), (-0.185, -0.31, 0.020, 0.138), (-0.245, -0.41, 0.030, 0.128), (0.02, 0.435, 0.020, 0.130), (0.175, 0.375, 0.028, 0.128), (0.272, 0.235, 0.022, 0.130), (0.225, 0.075, 0.024, 0.128), (0.090, -0.150, 0.024, 0.141), (0.190, -0.262, 0.033, 0.139), (0.175, -0.375, 0.019, 0.128), (0.262, -0.415, 0.026, 0.120)):
        dot(body, flip(px, py, z), (0, 0, 1), r)
        dot(body, flip(px, py, -z), (0, 0, -1), r)
    for py, r in ((0.33, 0.030), (0.10, 0.024), (-0.17, 0.034), (-0.36, 0.024)):
        dot(body, flip(-0.337, py, 0.01), (1, 0, 0), r)
    dot(body, flip(0.352, 0.21, 0), (-1, 0.03, 0), 0.032)
    dot(body, flip(0.305, 0.365, 0.02), (-0.72, 0.7, 0), 0.024)

    # Mast fuer die beiden Propeller
    body.torus((0, 0.502, 0), (0, 1, 0), 0.050, 0.016, BRASS, 10, 4)
    body.tube([(0, 0.49, 0), (0, 0.52, 0), (0, 0.735, 0)], [0.030, 0.015, 0.013], STEEL, 7)
    body.torus((0, 0.738, 0), (0, 1, 0), 0.020, 0.008, BRASS, 8, 4)  # Fassung der LED
    # LED an der Spitze: dunkles Glas, darueber beim Blinken die leuchtende Haube. Ursprung = StarMastTip im Code
    Model("starLedGlass", 0.02).ball((0, 0, 0), (0.026, 0.028, 0.026), (0.62, 0.44, 0.06), 8, 6)
    Model("starLed", 0).ball((0, 0, 0), (0.027, 0.029, 0.027), HOT, 8, 6)

    # Kurze, schlanke Arme in warmem Gelb, damit der Buchstabe erkennbar bleibt. Haende mit lila Baendchen.
    for s, name in ((-1, "starArmL"), (1, "starArmR")):
        arm = Model(name, 0.03)
        d = Vector((s * 0.93, -0.37, 0)).normalized()
        line = ((-0.05, 0.050, 0.055, yellow), (0.02, 0.056, 0.060, yellow), (0.10, 0.050, 0.054, yellow), (0.185, 0.043, 0.046, purple), (0.215, 0.043, 0.046, warm), (0.255, 0.058, 0.055, warm), (0.300, 0.052, 0.050, warm), (0.328, 0.026, 0.026, warm))
        arm.loft([(d * t, rx_, ry_, tone) for t, rx_, ry_, tone in line], 10)
        up = Vector((-d.y * s, d.x * s, 0))
        arm.ball(d * 0.245 + up * 0.052, (0.026, 0.026, 0.024), warm, 7, 5)  # Daumen
        for side in SIDES:
            dot(arm, d * 0.075 + up * 0.012 + Vector((0, 0, side * 0.055)), (0, 0, side), 0.020)
            dot(arm, d * 0.140 - up * 0.014 + Vector((0, 0, side * 0.049)), (0, 0, side), 0.015)

    prop = Model("starProp", 0.03)
    prop.ball((0, 0, 0), (0.034, 0.026, 0.034), BRASS, 8, 5)
    for k in range(3):
        a = 2 * PI * k / 3
        out, side = Vector((math.cos(a), 0, math.sin(a))), Vector((-math.sin(a), 0, math.cos(a)))
        tilt = Vector((0, 0.022, 0))

        def at(r, w):
            return out * r + side * w + tilt * (w / 0.04)

        blade = [at(0.022, -0.012), at(0.09, -0.036), at(0.165, -0.040), at(0.165, 0.040), at(0.09, 0.034), at(0.022, 0.012)]
        prop.sheet(blade, purple, 0.006, 1)
        prop.sheet([at(0.165, -0.040), at(0.205, -0.022), at(0.212, 0.012), at(0.165, 0.040)], WHITE, 0.006, 1)


# ---------------------------------------------------------------- Duesenwespe
def wasp():
    lemon, black, red = (1.0, 0.80, 0.06), (0.13, 0.11, 0.17), (0.90, 0.17, 0.12)
    hull = (0.70, 0.75, 0.83)
    body = Model("waspBody")  # Brust
    body.loft(
        [
            ((0, 0.02, -0.36), 0.045, 0.045, black),
            ((0, 0.03, -0.29), 0.13, 0.13, black),
            ((0, 0.05, -0.16), 0.22, 0.225, black),
            ((0, 0.06, 0.02), 0.245, 0.255, black),
            ((0, 0.06, 0.18), 0.21, 0.22, lemon),
            ((0, 0.06, 0.29), 0.11, 0.12, black),
        ],
        11,
        pattern=lambda i, k, h, c: lemon if i == 2 and h > 0.55 else c,
    )
    # Rueckenplatte mit Treibstoffleitung zu den Duesen
    body.box((0, 0.300, -0.03), (0.20, 0.07, 0.30), red, (0.05, 0, 0), 0.7)
    body.port((0, 0.338, -0.02), (0, 1, 0), 0.045, HOT)
    for s in SIDES:
        body.tube([(s * 0.07, 0.31, -0.12), (s * 0.17, 0.27, -0.17), (s * 0.235, 0.14, -0.15)], 0.018, BRASS, 5)
        body.torus((s * 0.175, 0.235, -0.01), (s * 0.7, 0.7, 0), 0.050, 0.014, STEEL, 9, 4)  # Fluegelwurzel
        body.torus((s * 0.232, 0.09, -0.13), (s, 0.1, 0), 0.052, 0.016, STEEL, 9, 4)  # Duesenhalter
        for k in range(3):
            body.spike((s * 0.10, 0.20 - 0.05 * k, 0.24), (s * 0.19, 0.27 - 0.08 * k, 0.15), 0.035, lemon if k % 2 else WHITE, None, 4, 0.5)

    head = Model("waspHead")  # Drehpunkt am Hals
    head.ball((0, 0.0, 0.13), (0.185, 0.165, 0.125), black, 10, 7)
    head.loft([((0, 0.03, 0.20), 0.115, 0.10, lemon), ((0, -0.03, 0.265), 0.085, 0.085, lemon), ((0, -0.10, 0.27), 0.05, 0.045, lemon)], 8)
    # Stirnschild, Wangen und Punktaugen, damit sich das Gesicht wölbt
    head.pair((0.052, -0.045, 0.300), (0.042, 0.046, 0.034), mix(lemon, WHITE, 0.18))
    head.tube([(-0.055, -0.092, 0.300), (0, -0.108, 0.322), (0.055, -0.092, 0.300)], [0.005, 0.008, 0.005], black, 5)
    head.loft([((0, 0.120, 0.215), 0.050, 0.026, black), ((0, 0.050, 0.285), 0.030, 0.022, lemon), ((0, -0.020, 0.325), 0.022, 0.016, lemon)], 7)
    for x, y in ((-0.030, 0.140), (0.030, 0.140), (0, 0.165)):
        head.ball((x, y, 0.222), 0.014, (0.96, 0.24, 0.10), 6, 4)
    for s in SIDES:
        head.torus((s * 0.128, 0.045, 0.172), (s * 0.55, 0.1, 1), 0.098, 0.014, black, 14, 4)
    for s in SIDES:
        head.ball((s * 0.135, 0.045, 0.165), (0.085, 0.120, 0.100), lambda d: (0.96, 0.24, 0.10) if d.y > 0.15 else (0.55, 0.07, 0.08), 9, 7)
        head.ball((s * 0.150, 0.085, 0.262), 0.018, WHITE, 5, 4)
        # Zornige Brauen, Fuehler mit Antennenlampe, Zangen
        head.box((s * 0.100, 0.135, 0.225), (0.15, 0.030, 0.07), black, (0.25, 0, s * 0.45))
        head.tube([(s * 0.05, 0.14, 0.19), (s * 0.10, 0.30, 0.24), (s * 0.19, 0.36, 0.40)], [0.016, 0.012, 0.009], black, 5)
        head.ball((s * 0.195, 0.362, 0.415), 0.028, HOT, 6, 4)
        head.spike((s * 0.060, -0.115, 0.265), (s * 0.018, -0.205, 0.33), 0.030, BRASS, STEEL, 5)

    # Hinterleib: Drehpunkt an der Taille
    belly = Model("waspBelly")
    size = (0.040, 0.050, 0.150, 0.225, 0.245, 0.225, 0.175, 0.105, 0.040)
    where = (0.03, -0.07, -0.16, -0.28, -0.42, -0.56, -0.70, -0.82, -0.91)
    rings = [((0, -0.10 * z * z, z), r, r * 0.96, lemon if i in (2, 4, 6) else black) for i, (z, r) in enumerate(zip(where, size))]

    def stripes(i, k, height, color):
        # gelbe Baender mit schwarzer Zacke auf dem Ruecken
        return black if color == lemon and height > 0.82 else color

    belly.loft(rings, 12, pattern=stripes)
    for i in (3, 5):
        belly.torus(rings[i][0], (0, 0.1, 1), size[i], 0.016, STEEL, 14, 4)
    for s in SIDES:
        for i in (3, 5):
            (x, y, z), r = rings[i][0], (size[i] + size[i + 1]) / 2
            belly.box((s * r * 0.98, y, z - 0.07), (0.03, 0.07, 0.06), HOT)
    belly.loft([((0, -0.080, -0.88), 0.050, 0.050, STEEL), ((0, -0.100, -0.95), 0.034, 0.034, STEEL), ((0, -0.165, -1.14), 0.003, 0.003, WHITE)], 7)

    wing = Model("waspWing")  # nach rechts, Hinterkante bei -z
    glass, edge = (1.0, 0.78, 0.46), (0.42, 0.20, 0.10)
    wing.sheet([(0, 0, 0.04), (0.40, 0.02, 0.05), (0.85, 0.04, -0.03), (1.08, 0.04, -0.20), (1.00, 0.04, -0.30), (0.62, 0.02, -0.26), (0.25, 0.01, -0.14), (0, 0, -0.05)], glass, 0.010, 1, mix(glass, WHITE, 0.4))
    wing.sheet([(0.02, -0.01, -0.05), (0.32, -0.01, -0.19), (0.62, -0.01, -0.34), (0.60, -0.01, -0.46), (0.36, -0.01, -0.46), (0.12, -0.01, -0.26)], mix(glass, edge, 0.25), 0.008, 1, glass)
    wing.tube([(0, 0.004, 0.04), (0.40, 0.024, 0.05), (0.85, 0.044, -0.03), (1.08, 0.044, -0.20)], [0.024, 0.018, 0.012, 0.006], edge, 5)
    wing.tube([(0.02, 0.004, 0.0), (0.45, 0.028, -0.08), (0.96, 0.046, -0.25)], [0.014, 0.010, 0.005], edge, 4)
    wing.tube([(0.03, 0.0, -0.08), (0.35, 0.002, -0.30), (0.56, 0.0, -0.44)], [0.012, 0.008, 0.004], edge, 4)

    leg = Model("waspLeg")  # rechtes Bein, haengt im Flug nach hinten
    leg.tube([(0, 0.03, 0), (0.08, -0.05, 0.02), (0.17, -0.10, 0.03)], [0.030, 0.034, 0.026], black, 6)
    leg.tube([(0.17, -0.10, 0.03), (0.155, -0.24, -0.04), (0.14, -0.33, -0.10)], [0.026, 0.020, 0.014], lemon, 5)
    leg.tube([(0.14, -0.33, -0.10), (0.145, -0.40, -0.12), (0.15, -0.43, -0.07)], [0.014, 0.012, 0.006], black, 5)

    # Triebwerk rechts: Ursprung am Halter der Brust, Gondel aussen, Austritt nach hinten
    jet = Model("waspJet", 0.03)
    jet.tube([(-0.02, 0, 0), (0.10, 0.015, 0)], [0.045, 0.035], STEEL, 6)
    cx = 0.150
    jet.loft([((cx, 0.02, 0.17), 0.070, 0.070, hull), ((cx, 0.02, 0.13), 0.092, 0.092, red), ((cx, 0.02, 0.05), 0.102, 0.102, hull), ((cx, 0.02, -0.10), 0.096, 0.096, hull), ((cx, 0.02, -0.19), 0.074, 0.074, red)], 11, caps=False)
    jet.torus((cx, 0.02, 0.165), (0, 0, 1), 0.074, 0.015, BRASS, 11, 4)
    jet.spike((cx, 0.02, 0.10), (cx, 0.02, 0.20), 0.040, DARK, STEEL, 7)
    for k in range(6):  # Verdichterschaufeln
        a = 2 * PI * k / 6
        u, w = Vector((math.cos(a), math.sin(a), 0)), Vector((-math.sin(a), math.cos(a), 0))
        c = Vector((cx, 0.02, 0.125))
        jet.face([c + u * 0.03, c + u * 0.078 + w * 0.026, c + u * 0.078 - w * 0.026 - Vector((0, 0, 0.03))], STEEL)
    jet.loft([((cx, 0.02, -0.18), 0.060, 0.060, DARK), ((cx, 0.02, -0.25), 0.064, 0.064, COPPER), ((cx, 0.02, -0.29), 0.078, 0.078, COPPER)], 11, caps=False)
    jet.ball((cx, 0.02, -0.215), (0.052, 0.052, 0.02), HOT, 9, 4)
    jet.spike((cx, 0.10, -0.06), (cx + 0.015, 0.215, -0.17), 0.055, red, WHITE, 4, 0.25)
    jet.torus((cx, 0.02, -0.03), (0, 0, 1), 0.099, 0.010, GLOW, 11, 3)

    # Startrohr rechts: Ursprung am Halter, Muendung vorne
    tube = Model("waspTube", 0.03)
    tube.box((0.015, -0.015, 0), (0.05, 0.05, 0.10), STEEL)
    mid = (0.055, -0.055)
    tube.loft([((*mid, -0.16), 0.040, 0.040, DARK), ((*mid, -0.15), 0.060, 0.060, hull), ((*mid, 0.16), 0.060, 0.060, hull), ((*mid, 0.20), 0.066, 0.066, red)], 9, caps=False)
    tube.ball((*mid, -0.13), (0.052, 0.052, 0.012), DARK, 9, 4)
    tube.ball((*mid, 0.10), (0.052, 0.052, 0.012), DARK, 9, 4)
    tube.torus((*mid, 0.195), (0, 0, 1), 0.062, 0.010, BRASS, 10, 4)
    tube.torus((*mid, -0.02), (0, 0, 1), 0.061, 0.010, HOT, 10, 3)

    # Strahl: Ursprung an der Duese, zeigt nach hinten, Laenge 1
    flame = Model("jetFlame", 0.02)
    flame.loft([((0, 0, 0), 0.11, 0.11, HOT), ((0, 0, -0.14), 0.165, 0.165, HOT), ((0, 0, -0.42), 0.115, 0.115, EMBER), ((0, 0, -0.72), 0.055, 0.055, (1.0, 0.28, 0.07)), ((0, 0, -1.0), 0.003, 0.003, (1.0, 0.28, 0.07))], 8)

    rocket = Model("waspRocket", 0.03)  # Mitte im Ursprung, Spitze nach +z
    rocket.loft([((0, 0, -0.09), 0.020, 0.020, DARK), ((0, 0, -0.075), 0.030, 0.030, WHITE), ((0, 0, 0.035), 0.030, 0.030, WHITE), ((0, 0, 0.075), 0.021, 0.021, red), ((0, 0, 0.110), 0.002, 0.002, red)], 8)
    rocket.torus((0, 0, 0.0), (0, 0, 1), 0.030, 0.006, HOT, 8, 3)
    for k in range(4):
        a = PI / 4 + PI / 2 * k
        u = Vector((math.cos(a), math.sin(a), 0))
        z = Vector((0, 0, 1))
        rocket.sheet([u * 0.025 - z * 0.03, u * 0.062 - z * 0.09, u * 0.060 - z * 0.110, u * 0.022 - z * 0.085], red, 0.004, 0 if abs(u.x) < 0.5 else 1)
    rocket.ball((0, 0, -0.092), (0.018, 0.018, 0.012), HOT, 6, 4)


brown_bear()
bear_chrome()
letter_r()
wasp()

# Aufgenaehte Polster im Stil der Spielfigur: Seite, Hoehe und Laenge als Anteil, Breite, Hoehe, Farbe
RUST, TEAL, MUSTARD, PLUM, MOSS, DENIM = (0.78, 0.34, 0.17), (0.15, 0.47, 0.50), (0.86, 0.60, 0.22), (0.44, 0.23, 0.42), (0.36, 0.45, 0.22), (0.27, 0.36, 0.56)
QUILTS = {
    "huskyBody": [(1, 0.52, 0.30, 0.15, 0.11, RUST), (-1, 0.50, 0.34, 0.12, 0.13, MUSTARD)],
    "rescueBody": [(1, 0.50, 0.30, 0.13, 0.12, TEAL), (-1, 0.52, 0.32, 0.15, 0.11, DENIM)],
    "bearBody": [(1, 0.40, 0.26, 0.26, 0.22, TEAL), (-1, 0.42, 0.24, 0.30, 0.20, RUST)],
    "brownBody": [(1, 0.42, 0.26, 0.28, 0.20, MUSTARD), (-1, 0.40, 0.24, 0.24, 0.24, TEAL)],
    "lizardBody": [(1, 0.40, 0.50, 0.11, 0.07, RUST), (-1, 0.40, 0.42, 0.09, 0.08, MUSTARD)],
    "monkeyBody": [(1, 0.50, 0.55, 0.08, 0.10, TEAL), (-1, 0.42, 0.55, 0.08, 0.08, MUSTARD)],
    "sharkBody": [(1, 0.26, 0.22, 0.17, 0.15, MUSTARD), (-1, 0.26, 0.25, 0.20, 0.14, RUST)],
    "scorpBody": [(1, 0.55, 0.34, 0.10, 0.06, MUSTARD), (-1, 0.55, 0.50, 0.10, 0.06, TEAL)],
    "dinoBody": [(1, 0.38, 0.34, 0.20, 0.15, MUSTARD), (-1, 0.36, 0.30, 0.18, 0.17, PLUM)],
    "fox": [(1, 0.55, 0.42, 0.12, 0.09, TEAL), (-1, 0.55, 0.36, 0.10, 0.10, MUSTARD)],
    "wolf": [(1, 0.52, 0.34, 0.14, 0.12, RUST), (-1, 0.52, 0.38, 0.16, 0.11, PLUM)],
    "squirrel": [(1, 0.45, 0.50, 0.08, 0.09, TEAL), (-1, 0.42, 0.50, 0.09, 0.08, MUSTARD)],
    "silverback": [(1, 0.40, 0.45, 0.17, 0.18, RUST), (-1, 0.38, 0.45, 0.17, 0.17, MUSTARD)],
}
for item in models:
    for quilt in QUILTS.get(item.name, ()):
        item.quilt(*quilt)

args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
target = args[0] if args else os.path.join(HERE, "..", "Unity", "Assets", "Resources", "CreatureModels.bytes")
lumen.save(target, [m.build() for m in models])
