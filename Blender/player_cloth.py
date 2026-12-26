"""Hilfen zum Schneidern: legt Stoff, Riemen und Beschlaege auf vorhandene Koerperformen.

Ein Stoffstueck wird flach in den Koordinaten (Winkel um den Koerper, Hoehe) zugeschnitten und dann auf die Form
gelegt. Winkel 0 = vorne, +pi/2 = rechts aus Sicht der Figur, -pi/2 = links, die Naht liegt hinten. Loecher, Risse
und Farbflaechen sind Vielecke in denselben Koordinaten. Alle Masse in Metern, Achsen wie im Spiel (x, y oben, z vorne).
Weil der Stoff der Koerperform folgt, bleibt der Koerperbau gleich und nichts schwebt oder schneidet ein.
"""
import collections
import math
import os
import random

from mathutils import Vector, geometry
from mathutils.bvhtree import BVHTree

import split_boots

RESOURCES = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Unity", "Assets", "Resources")
SKIN = 41  # Alphawert, den der Shader durch den Hautton ersetzt
_originals = {}


def original(name):
    """Einzelteile eines Modells aus Lumen.bytes als Liste (Punkte, Dreiecke, Farben RGBA)."""
    if not _originals:
        for found, vertices, triangles in split_boots.read(os.path.join(RESOURCES, "Lumen.bytes")):
            _originals[found] = (vertices, triangles)
    vertices, triangles = _originals[name]
    shell = split_boots.shells(vertices, triangles)
    groups = collections.OrderedDict()
    for i, s in enumerate(shell):
        groups.setdefault(s, []).append(i)
    result = []
    for members in groups.values():
        index = {i: k for k, i in enumerate(members)}
        faces = [
            tuple(index[t] for t in triangles[i : i + 3])
            for i in range(0, len(triangles), 3)
            if triangles[i] in index
        ]
        result.append(
            ([tuple(vertices[i][:3]) for i in members], faces, [tuple(vertices[i][3:7]) for i in members])
        )
    return result


def bounds(points):
    return [(min(p[k] for p in points), max(p[k] for p in points)) for k in range(3)]


def moved(piece, lift=0.0, scale=(1, 1, 1)):
    points, faces, colors = piece
    return [(x * scale[0], y * scale[1] + lift, z * scale[2]) for x, y, z in points], faces, colors


class Wrap:
    """Koerperform, auf die Stoff gelegt wird. pieces: Teile aus original()."""

    def __init__(self, pieces, axis=(0.0, 0.0)):
        self.axis, self.trees = axis, []
        every = []
        for points, faces, *_ in pieces:
            weld, place = {}, []
            for p in points:
                place.append(weld.setdefault(tuple(round(c, 4) for c in p), len(weld)))
            spots = [Vector(p) for p in weld]
            tris = [tuple(place[i] for i in f) for f in faces]
            tris = [t for t in tris if len(set(t)) == 3]
            centre = sum(spots, Vector()) / len(spots)
            normals = [Vector() for _ in spots]
            for a, b, c in tris:
                n = (spots[b] - spots[a]).cross(spots[c] - spots[a])
                if n.dot((spots[a] + spots[b] + spots[c]) / 3 - centre) < 0:
                    n = -n
                for i in (a, b, c):
                    normals[i] += n
            self.trees.append((BVHTree.FromPolygons(spots, tris), spots, tris, [n.normalized() for n in normals]))
            every += points
        self.box = bounds(every)
        self.radius = sum(b - a for a, b in (self.box[0], self.box[2])) / 4

    def _cast(self, origin, direction):
        best = None
        for tree, spots, tris, normals in self.trees:
            hit, _, face, distance = tree.ray_cast(origin, direction)
            if hit is None or best and best[2] <= distance:
                continue
            a, b, c = tris[face]
            weights = _barycentric(hit, spots[a], spots[b], spots[c])
            normal = normals[a] * weights[0] + normals[b] * weights[1] + normals[c] * weights[2]
            best = (hit, normal.normalized(), distance)
        return best

    def at(self, angle, y, off=0.0):
        """Punkt auf der Form in Hoehe y, um off nach aussen versetzt."""
        out = Vector((math.sin(angle), 0, math.cos(angle)))
        low, high = self.box[1]
        level = min(max(y, low + 0.0015), high - 0.0015)
        centre = Vector((self.axis[0], level, self.axis[1]))
        found = self._cast(centre + out, -out)
        if found is None:
            return centre
        spot = found[0] + found[1] * off
        spot.y += y - level
        return spot

    def front(self, x, y, off=0.0, side=1):
        """Punkt auf der Vorderseite (side 1) oder Rueckseite (-1) bei x, y."""
        found = self._cast(Vector((x, y, side)), Vector((0, 0, -side)))
        if found is None:
            return Vector((x, y, 0))
        return found[0] + found[1] * off

    def over(self, x, angle, off=0.0, height=0.3):
        """Punkt in der Laengsebene x. Winkel 0 = vorne, pi/2 = oben, pi = hinten."""
        out = Vector((0, math.sin(angle), math.cos(angle)))
        found = self._cast(Vector((x, height, 0)) + out, -out)
        if found is None:
            return Vector((x, height, 0))
        return found[0] + found[1] * off

    def rows(self, low, high, step):
        """Hoehen mit etwa gleichem Abstand entlang der Oberflaeche."""
        count, spots = 60, []
        for i in range(count + 1):
            y = low + (high - low) * i / count
            spots.append((y, sum((self.at(a, y) - Vector((0, y, 0))).length for a in (0, 1.57, 3.14, -1.57)) / 4))
        total, along = 0, [0]
        for (y0, r0), (y1, r1) in zip(spots, spots[1:]):
            total += math.hypot(y1 - y0, r1 - r0)
            along.append(total)
        steps = max(1, round(total / step))
        result = []
        for k in range(steps + 1):
            want = total * k / steps
            i = next((i for i in range(count) if along[i + 1] >= want - 1e-9), count - 1)
            part = (want - along[i]) / max(1e-9, along[i + 1] - along[i])
            result.append(spots[i][0] + (spots[i + 1][0] - spots[i][0]) * part)
        return result


def _barycentric(p, a, b, c):
    v0, v1, v2 = b - a, c - a, p - a
    d00, d01, d11, d20, d21 = v0.dot(v0), v0.dot(v1), v1.dot(v1), v2.dot(v0), v2.dot(v1)
    base = d00 * d11 - d01 * d01
    if abs(base) < 1e-14:
        return 1 / 3, 1 / 3, 1 / 3
    v, w = (d11 * d20 - d01 * d21) / base, (d00 * d21 - d01 * d20) / base
    return 1 - v - w, v, w


def inside(p, polygon):
    x, y, odd = p[0], p[1], False
    for (x0, y0), (x1, y1) in zip(polygon, polygon[1:] + polygon[:1]):
        if (y0 > y) != (y1 > y) and x < (x1 - x0) * (y - y0) / (y1 - y0) + x0:
            odd = not odd
    return odd


PI = math.pi


def band(low, high, a=-PI, b=PI):
    """Rechteck zwischen zwei Hoehen."""
    return [(a, low), (b, low), (b, high), (a, high)]


def hem(low, high, depth, teeth, seed, a=-PI, b=PI, upper=0.0):
    """Schnittmuster mit ausgerissenem unteren (und mit upper auch oberem) Rand."""
    rng = random.Random(seed)

    def rip(y, size, sign):
        points = []
        for i in range(teeth * 2 + 1):
            t = a + (b - a) * (i + (rng.uniform(-0.3, 0.3) if 0 < i < teeth * 2 else 0)) / (teeth * 2)
            points.append((t, y + sign * size * (rng.uniform(0.45, 1.0) if i % 2 else rng.uniform(-0.1, 0.12))))
        points[-1] = (b, points[0][1])
        return points

    bottom = rip(low, depth, 1)
    top = rip(high, upper, -1) if upper else [(a, high), (b, high)]
    return bottom + top[::-1]


def tear(angle, y, width, height, seed, radius=0.17, points=11, tilt=0.0):
    """Gezackter Riss als Vieleck, Breite und Hoehe in Metern."""
    rng, result = random.Random(seed), []
    for i in range(points):
        t = 2 * PI * (i + rng.uniform(-0.25, 0.25)) / points
        r = rng.uniform(0.82, 1.15) if i % 2 else rng.uniform(0.48, 0.66)
        dx, dy = width / 2 * r * math.cos(t), height / 2 * r * math.sin(t)
        dx, dy = dx * math.cos(tilt) - dy * math.sin(tilt), dx * math.sin(tilt) + dy * math.cos(tilt)
        result.append((angle + dx / radius, y + dy))
    return result


def patch_outline(angle, y, width, height, radius=0.17, tilt=0.0, corner=0.25):
    result = []
    for sx, sy in ((1, -1), (1, 1), (-1, 1), (-1, -1)):
        for ex, ey in (((1, 1 - corner), (1 - corner, 1)) if sx * sy > 0 else ((1 - corner, 1), (1, 1 - corner))):
            dx, dy = sx * ex * width / 2, sy * ey * height / 2
            dx, dy = dx * math.cos(tilt) - dy * math.sin(tilt), dx * math.sin(tilt) + dy * math.cos(tilt)
            result.append((angle + dx / radius, y + dy))
    return result


def cloth(shape, wrap, outline, color, holes=(), regions=(), off=0.012, thick=0.006, lining=None, edge=None, step=0.045):
    """Naeht ein Stoffstueck. off darf eine Funktion (Winkel, y) sein, regions sind Paare (Vieleck, Farbe)."""
    lift = off if callable(off) else lambda angle, y: off
    lining = lining or tuple(int(c * 0.55) for c in color[:3])
    edge = edge or lining
    r = wrap.radius
    points, edges = [], []

    def ring(polygon):
        first = len(points)
        for (x0, y0), (x1, y1) in zip(polygon, polygon[1:] + polygon[:1]):
            pieces = max(1, math.ceil(math.hypot((x1 - x0) * r, y1 - y0) / step))
            for i in range(pieces):
                points.append(Vector(((x0 + (x1 - x0) * i / pieces) * r, y0 + (y1 - y0) * i / pieces)))
        count = len(points) - first
        edges.extend((first + i, first + (i + 1) % count) for i in range(count))

    ring(outline)
    for polygon in list(holes) + [p for p, _ in regions]:
        # Was ueber die Naht hinten ragt, wird dort abgeschnitten
        ring([(min(max(x, -PI), PI), y) for x, y in polygon])
    ys = [p[1] for p in outline]
    xs = [p[0] for p in outline]
    columns = max(3, round((max(xs) - min(xs)) * r / step))
    for row, y in enumerate(wrap.rows(min(ys), max(ys), step)):
        for i in range(columns + 1):
            x = min(xs) + (max(xs) - min(xs)) * i / columns
            if inside((x, y), outline):
                points.append(Vector((x * r, y)))
    flat, _, triangles, *_ = geometry.delaunay_2d_cdt(points, edges, [], 0, 0.0006)

    outer, inner, index, count = [], [], {}, collections.Counter()
    for p in flat:
        angle = p.x / r
        raised = lift(angle, p.y)
        outer.append(tuple(wrap.at(angle, p.y, raised)))
        inner.append(tuple(wrap.at(angle, p.y, raised - thick)))
    faces = collections.defaultdict(list)
    kept = []
    for t in triangles:
        centre = (flat[t[0]] + flat[t[1]] + flat[t[2]]) / 3
        spot = (centre.x / r, centre.y)
        if not inside(spot, outline) or any(inside(spot, h) for h in holes):
            continue
        tone = color
        for polygon, other in regions:
            if inside(spot, polygon):
                tone = other
        faces[tone].append(t)
        kept.append(t)
        for a, b in ((t[0], t[1]), (t[1], t[2]), (t[2], t[0])):
            count[min(a, b), max(a, b)] += 1

    def emit(tris, source, tone):
        used = sorted({i for t in tris for i in t})
        index = {i: k for k, i in enumerate(used)}
        shape.add([source[i] for i in used], [tuple(index[i] for i in t) for t in tris], tone)

    for tone, tris in faces.items():
        emit(tris, outer, tone)
    if thick <= 0:
        return
    emit(kept, inner, lining)
    limit = PI * r - 1e-4
    for (a, b), n in count.items():
        if n == 1 and not (abs(flat[a].x) > limit and abs(flat[b].x) > limit):
            shape.add([outer[a], outer[b], inner[b], inner[a]], [(0, 1, 2, 3)], edge)


def ribbon(shape, wrap, path, width, color, off=0.012, thick=0.006, step=0.03):
    """Riemen auf der Form. path in (Winkel, y), liegt mit seiner Breite auf dem Koerper."""
    spots = []
    for (x0, y0), (x1, y1) in zip(path, path[1:]):
        pieces = max(1, math.ceil(math.hypot((x1 - x0) * wrap.radius, y1 - y0) / step))
        spots += [(x0 + (x1 - x0) * i / pieces, y0 + (y1 - y0) * i / pieces) for i in range(pieces)]
    spots.append(path[-1])
    rows = []
    for i, (x, y) in enumerate(spots):
        x0, y0 = spots[max(0, i - 1)]
        x1, y1 = spots[min(len(spots) - 1, i + 1)]
        dx, dy = (x1 - x0) * wrap.radius, y1 - y0
        length = math.hypot(dx, dy) or 1
        sx, sy = -dy / length * width / 2 / wrap.radius, dx / length * width / 2
        rows.append([wrap.at(x + sx * s, y + sy * s, off) for s in (-1, 0, 1)] + [wrap.at(x + sx * s, y + sy * s, off - thick) for s in (1, -1)])
    shape.rings([[tuple(p) for p in row] for row in rows], color)


def fringe(shape, wrap, polygon, color, every, length, seed, off=0.010, lower=True, width=0.0035):
    """Fransen und lose Faeden an einem Rand. lower: nur an Kanten, an denen Stoff darueber liegt."""
    rng = random.Random(seed)
    for i in range(0, len(polygon), every):
        (x0, y0), (x1, y1) = polygon[i], polygon[(i + 1) % len(polygon)]
        t = rng.random()
        x, y = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t
        if abs(x) > PI * 0.99:
            continue
        thread(shape, wrap, x, y, length * rng.uniform(0.5, 1.2), color, rng, off, width)


def thread(shape, wrap, x, y, length, color, rng, off=0.010, width=0.0035):
    drift, rows = rng.uniform(-0.5, 0.5), []
    for k in range(4):
        t = k / 3
        spot = wrap.at(x + drift * length * t / wrap.radius, y - length * t, off + 0.012 * math.sin(t * 2.4) * rng.uniform(0.4, 1))
        size = width * (1 - 0.75 * t)
        across = Vector((math.cos(x), 0, -math.sin(x)))
        out = Vector((math.sin(x), 0, math.cos(x)))
        rows.append([tuple(spot + across * size), tuple(spot + out * size), tuple(spot - across * size)])
    shape.rings(rows, color)


def stitches(shape, wrap, path, color, off, length=0.012, gap=0.016, width=0.0022, closed=True):
    """Grobe Stiche quer ueber eine Kante."""
    r = wrap.radius
    pairs = list(zip(path, path[1:] + path[:1])) if closed else list(zip(path, path[1:]))
    for (x0, y0), (x1, y1) in pairs:
        dx, dy = (x1 - x0) * r, y1 - y0
        size = math.hypot(dx, dy)
        for k in range(max(1, int(size / gap))):
            t = (k + 0.5) / max(1, int(size / gap))
            x, y = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t
            nx, ny = -dy / size * length / 2, dx / size * length / 2
            a = wrap.at(x - nx / r, y - ny, off)
            b = wrap.at(x + nx / r, y + ny, off)
            shape.tube([tuple(a), tuple(b)], width, color, 4)


def patch(shape, wrap, angle, y, width, height, color, thread_color, off=0.016, tilt=0.0, seam=True):
    """Aufgenaehter Flicken."""
    outline = patch_outline(angle, y, width, height, wrap.radius, tilt)
    cloth(shape, wrap, outline, color, off=off, thick=0.006, step=0.03)
    if seam:
        stitches(shape, wrap, outline, thread_color, off + 0.001)
    return outline


def plate(shape, centre, right, up, size, height, color, bevel=0.004, top=None, corner=0.2):
    """Eckiges Gehaeuse mit gebrochener Kante. right und up spannen die Vorderseite auf."""
    right, up = Vector(right).normalized(), Vector(up).normalized()
    out = right.cross(up).normalized()
    centre = Vector(centre)
    w, h = size[0] / 2, size[1] / 2

    def ring(inset, depth):
        c = corner * min(w, h)
        a, b = w - inset, h - inset
        outline = ((a, -b + c), (a, b - c), (a - c, b), (-a + c, b), (-a, b - c), (-a, -b + c), (-a + c, -b), (a - c, -b))
        return [tuple(centre + right * x + up * y + out * depth) for x, y in outline]

    shape.rings([ring(0, 0), ring(0, height - bevel), ring(bevel, height)], color)
    if top:
        face = ring(bevel, height + 0.0004)
        shape.add(face, [tuple(range(8))], top)
    return centre + out * height, right, up, out


def loop(shape, wrap, y, off, thick, color, sides=20, ring=6, a=-PI, b=PI, tilt=0.0):
    """Wulst oder Ring rund um die Form, mit a und b auch nur ein Stueck davon. tilt hebt ihn vorne an."""
    closed = b - a > 2 * PI - 1e-3
    count = sides if closed else sides + 1
    rows = []
    for i in range(count):
        angle = a + (b - a) * i / sides
        spot = wrap.at(angle, y + tilt * math.cos(angle), off)
        out = Vector((math.sin(angle), 0, math.cos(angle)))
        rows.append(
            [
                tuple(spot + out * (thick * math.cos(2 * PI * j / ring)) + Vector((0, thick * math.sin(2 * PI * j / ring), 0)))
                for j in range(ring)
            ]
        )
    if closed:
        rows.append(rows[0])
    shape.rings(rows, color, caps=not closed)


def strap(shape, wrap, x0, x1, a, b, width, color, off=0.02, thick=0.008, steps=22, height=0.3):
    """Schultergurt in der Laengsebene, von Winkel a (vorne) ueber die Schulter bis b (hinten)."""
    rows = []
    for i in range(steps + 1):
        t = i / steps
        x, angle = x0 + (x1 - x0) * t, a + (b - a) * t
        row = [wrap.over(x + width * s / 2, angle, off, height) for s in (-1, 0, 1)]
        row += [wrap.over(x + width * s / 2, angle, off - thick, height) for s in (1, -1)]
        rows.append([tuple(p) for p in row])
    shape.rings(rows, color)


def add_piece(shape, piece, color=None):
    """Uebernimmt ein Originalteil, wahlweise neu eingefaerbt. Farbe = Funktion (Punkt) oder RGBA."""
    points, faces, colors = piece
    base = len(shape.points)
    shape.points += points
    if color is None:
        shape.colors += colors
    elif callable(color):
        shape.colors += [color(p) for p in points]
    else:
        shape.colors += [color] * len(points)
    shape.faces += [tuple(base + i for i in f) for f in faces]
