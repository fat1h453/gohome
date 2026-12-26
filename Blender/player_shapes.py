"""Grundformen fuer die Bauskripte der Spielfigur. Masse in Spielkoordinaten (x rechts, y oben, z vorne, Meter)."""
import math

import bpy

BRASS_DARK = (158, 104, 38)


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

    def hoop(self, path, normal, radius, color, sides=8):
        """Geschlossener Ring entlang eines ebenen Pfads (ohne doppelten Endpunkt), ohne Naht und ohne Verdrehung."""
        n, normal = len(path), frame(normal)[0]
        points = []
        for i, p in enumerate(path):
            a, b = path[i - 1], path[(i + 1) % n]
            along = [b[k] - a[k] for k in range(3)]
            out = [along[(k + 1) % 3] * normal[(k + 2) % 3] - along[(k + 2) % 3] * normal[(k + 1) % 3] for k in range(3)]
            size = math.sqrt(sum(c * c for c in out)) or 1
            for j in range(sides):
                q = math.tau * j / sides
                points.append(
                    tuple(p[k] + radius * (out[k] / size * math.cos(q) + normal[k] * math.sin(q)) for k in range(3))
                )
        faces = [
            (i * sides + j, i * sides + (j + 1) % sides, (i + 1) % n * sides + (j + 1) % sides, (i + 1) % n * sides + j)
            for i in range(n)
            for j in range(sides)
        ]
        self.add(points, faces, color)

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
