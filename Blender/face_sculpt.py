"""Plastische Gesichter für alle Tiere: Augenhöhlen, Lider, Brauenwülste, Lefzen, Schnurrhaarkissen, Nasenlöcher und
Schattierung. Model in build_creatures.py erbt davon, damit nutzen es auch die anderen Bauskripte.

Jedes Auge aus Model.eye bekommt Höhle und Lider beim Bauen von selbst, in der Farbe des Fells darüber. Für Augen aus
einfachen Kugeln gibt es lids. Drehpunkte und Außenmaße der Köpfe bleiben gleich, es kommen nur kleine Formen dazu.
"""
import math

from mathutils import Vector

UP = Vector((0, 1, 0))
INK = (0.10, 0.09, 0.13)
PAPER = (0.97, 0.98, 1.0)
TECH = ((0.86, 0.45, 0.22), (0.95, 0.70, 0.28), (0.50, 0.58, 0.68), (0.12, 0.13, 0.19), (0.16, 1.0, 0.96), (1.0, 0.95, 0.20))
LIDLESS = ("fish", "shark", "whale")


def blend(a, b, t):
    return tuple(p + (q - p) * t for p, q in zip(a, b))


def dim(c, f):
    return tuple(max(0, min(1, v * f)) for v in c)


def soft(c, f):
    """Wie dim, auf hellem Fell nur halb so stark: Dort wirken dunkle Lider sonst wie eine Brille."""
    return dim(c, 1 - (1 - f) * (0.45 if min(c) > 0.62 else 1))


def same(a, b):
    """Gleiche Farbe bis auf die zufällige Helligkeit einer Fläche."""
    k = sum(a) / max(0.01, sum(b))
    return all(abs(p - q * k) < 0.03 for p, q in zip(a, b))


def plain(color):
    """Flächen aus beast_forms.py tragen eine Farbe je Ecke. Für Vergleiche zählt ihr Mittel."""
    if isinstance(color[0], (list, tuple)):
        return tuple(sum(c[k] for c in color) / len(color) for k in range(3))
    return tuple(color[:3])


class FaceSculpt:
    def note_eye(self, c, r, look, first, small):
        self.__dict__.setdefault("eyes", []).append((Vector(c), r, Vector(look).normalized(), first, len(self.faces), small))

    def fur_near(self, spot, skip):
        """Farbe der nächsten Fläche, die weder Auge noch Technik ist."""
        near = []
        for i, (points, color) in enumerate(self.faces):
            color = plain(color)
            if any(a <= i < b for a, b in skip) or any(same(color[:3], t) for t in TECH):
                continue
            near.append(((sum(points, Vector()) / len(points) - spot).length, i, color[:3]))
        near.sort()
        # Die häufigste Farbe der nächsten Flächen, damit ein einzelner Fleck nicht das ganze Lid färbt
        votes = []
        for _, _, color in near[:12]:
            for vote in votes:
                if same(vote[0], color):
                    vote[1] += 1
                    break
            else:
                votes.append([color, 1])
        return max(votes, key=lambda v: v[1])[0] if votes else (0.5, 0.5, 0.5)

    def lids(self, c, r, look, tone, brow=True, small=False, open_=27, socket=True, wide=1.0):
        """Höhle, Ober- und Unterlid und Brauenwulst um eine Augenkugel. look = Blickrichtung, open_ = Lidhöhe in Grad."""
        c, f = Vector(c), Vector(look).normalized()
        u = (UP - f * UP.dot(f)).normalized()
        w = u.cross(f)
        reach = r * 1.24
        cols, rows = (6, 3) if small else (8, 4)
        if getattr(self, "pelt", None) and not small:
            cols, rows = 14, 6

        def at(e, a, size):
            e, a = math.radians(e), math.radians(a)
            return c + ((f * math.cos(e) + u * math.sin(e)) * math.cos(a) + w * math.sin(a) * wide) * size

        if socket:
            self.torus(c - f * r * 0.30, f, r * 1.28 * wide, r * 0.22, soft(tone, 0.72), 10 if small else 13, 4)
        for start, end, shade in ((open_, 138, 0.90), (-128, -40, 0.78)):
            edge = start if start > 0 else end
            for i in range(cols):
                a, b = -78 + 156 * i / cols, -78 + 156 * (i + 1) / cols
                # Zu den Augenwinkeln hin schließen sich die Lider
                close = lambda x: edge * (1 - 0.45 * (abs(x) / 78) ** 2)
                back = end if start > 0 else start
                for j in range(rows):
                    lo_a, hi_a = close(a) + (back - close(a)) * j / rows, close(a) + (back - close(a)) * (j + 1) / rows
                    lo_b, hi_b = close(b) + (back - close(b)) * j / rows, close(b) + (back - close(b)) * (j + 1) / rows
                    quad = [at(lo_a, a, reach), at(lo_b, b, reach), at(hi_b, b, reach), at(hi_a, a, reach)]
                    if start < 0:
                        quad.reverse()
                    self.face(quad, soft(tone, shade if j else shade * 0.72))
                # Lidkante mit Dicke
                rim = [at(close(a), a, reach), at(close(a), a, r * 0.98), at(close(b), b, r * 0.98), at(close(b), b, reach)]
                if start < 0:
                    rim.reverse()
                self.face(rim, soft(tone, 0.42))
        if brow:
            arc = [(-1.45, 1.10, 0.62, 0.20), (-0.60, 1.62, 0.82, 0.40), (0.45, 1.66, 0.62, 0.40), (1.45, 1.05, 0.10, 0.16)]
            self.loft([(c + w * r * x + u * r * y + f * r * z, r * s, r * s * 0.8, soft(tone, 0.84)) for x, y, z, s in arc], 6)

    def snout(self, rings, skin, nose=None, lip=None, cheeks=None, whiskers=False, low=0.42, line=1.0):
        """Maul an einer Schnauze. rings = (y, z, rx, ry) wie beim Loft von hinten nach vorne, nose = (Mitte, Radius)."""
        lip = lip or blend(skin, PAPER, 0.16)
        thick = 0.075 * rings[-1][3] + 0.006
        path = []
        for y, z, rx, ry in rings:
            path.append(Vector((rx * math.sqrt(1 - low * low) * 1.01, y - ry * low, z)))
        y, z, rx, ry = rings[-1]
        front = [Vector((rx * 0.62, y - ry * low * 1.05, z + rx * 0.16)), Vector((0, y - ry * low * 0.75, z + rx * 0.24))]
        # Mundwinkel ziehen leicht nach oben
        corner = path[0] + Vector((0.004, rings[0][3] * 0.30, -0.02 - rings[0][2] * 0.15))
        whole = [corner] + path + front
        for s in (-1, 1):
            side = [Vector((p.x * s, p.y, p.z)) for p in whole]
            self.tube(side, [thick * 0.35 * line] + [thick * 0.62 * line] * (len(side) - 1), INK, 5)
            upper = [p + Vector((s * thick * 0.25, thick * 1.35, 0)) for p in side[1:]]
            self.tube(upper, [thick * 0.6] + [thick * 1.15] * (len(upper) - 2) + [thick * 0.8], lip, 6)
            under = [p + Vector((-s * thick * 0.35, -thick * 1.25, -thick * 0.4)) for p in side[1:]]
            self.tube(under, [thick * 0.5] + [thick * 0.95] * (len(under) - 2) + [thick * 0.7], dim(skin, 0.80), 6)
            # Schnurrhaarkissen
            pad = Vector((s * rx * 0.50, y - ry * 0.12, z - rx * 0.10))
            self.ball(pad, (rx * 0.56, ry * 0.52, rx * 0.62), lip, 8, 6)
            if whiskers:
                for k in range(3):
                    self.ball(pad + Vector((s * rx * (0.36 + 0.05 * k), ry * (0.16 - 0.17 * k), rx * (0.34 - 0.16 * k))), 0.10 * rx, INK, 4, 3)
            if cheeks:
                (cx, cy, cz), size, tone = cheeks
                self.ball((s * cx, cy, cz), size, tone, 9, 6)
        # Rinne unter der Nase, Kinn
        self.tube([(0, y + ry * 0.35, z + rx * 0.30), (0, y - ry * low * 0.7, z + rx * 0.30)], thick * 0.42, INK, 4)
        self.ball((0, y - ry * 0.86, z - rx * 0.12), (rx * 0.52, ry * 0.30, rx * 0.48), dim(skin, 0.86), 8, 5)
        if nose:
            self.nostrils(*nose)

    def nostrils(self, c, r, apart=0.50, tone=(0.02, 0.02, 0.03)):
        """Nasenlöcher und Glanz auf einem Nasenspiegel."""
        c = Vector(c)
        r = r if isinstance(r, (list, tuple)) else (r, r, r)
        for s in (-1, 1):
            self.ball(c + Vector((s * r[0] * apart, -r[1] * 0.12, r[2] * 0.80)), (r[0] * 0.24, r[1] * 0.34, r[2] * 0.28), tone, 6, 4)
            self.ball(c + Vector((s * r[0] * 0.82, -r[1] * 0.10, r[2] * 0.34)), (r[0] * 0.34, r[1] * 0.52, r[2] * 0.50), (0.17, 0.17, 0.23), 6, 4)
        self.ball(c + Vector((0, r[1] * 0.72, r[2] * 0.42)), (r[0] * 0.42, r[1] * 0.26, r[2] * 0.34), (0.42, 0.45, 0.54), 6, 4)

    def pair(self, c, r, color, seg=8, rows=6):
        """Zwei gespiegelte Wölbungen, zum Beispiel Wangenknochen."""
        for s in (-1, 1):
            self.ball((s * c[0], c[1], c[2]), r, color, seg, rows)

    def crease(self, points, radius, color):
        """Zwei gespiegelte Falten."""
        for s in (-1, 1):
            self.tube([(s * x, y, z) for x, y, z in points], radius, color, 5)

    def finish(self):
        """Vor dem Bauen: Lider für alle Augen, dann bekommen die Flächen eines Kopfs Licht und Schatten ins Pigment."""
        eyes = self.__dict__.get("eyes", [])
        if any(word in self.name.lower() for word in LIDLESS):
            return
        base = len(self.faces)
        skip = [(a, b) for _, _, _, a, b, _ in eyes]
        plans = []
        for c, r, look, _, _, small in eyes:
            u = (UP - look * UP.dot(look)).normalized()
            plans.append((c, r, look, self.fur_near(c + u * r * 1.7, skip), small))
        for c, r, look, tone, small in plans:
            boxed = any(
                (sum(p, Vector()) / len(p) - c - UP * r * 1.7).length < r * 1.1 and len(p) == 4 for p, _ in self.faces[:base]
            ) and self.name in ("bearHead", "brownHead", "snakeHead", "dinoHead", "foxHead", "wolfHead", "squirrelHead", "apeFace")
            self.lids(c, r, look, tone, not boxed, small)
        if not (self.name.endswith("Head") or self.name.endswith("Face") or self.name.endswith("Jaw")):
            return
        spots = [(c, r) for c, r, _, _, _, _ in eyes] + self.__dict__.get("hollows", [])
        shaded = []
        heart = sum((sum(p, Vector()) / len(p) for p, _ in self.faces[:base]), Vector()) / max(1, base)
        for i, (points, color) in enumerate(self.faces):
            own, tint = any(a <= i < b for a, b in skip), plain(color)
            if own or any(same(tint, t) and max(tint) > 0.3 for t in TECH):
                shaded.append((points, color))
                continue
            n = (points[1] - points[0]).cross(points[2] - points[0])
            n = n.normalized() if n.length > 1e-9 else UP
            middle = sum(points, Vector()) / len(points)
            if n.dot(middle - heart) < 0:  # Umlaufsinn ist nicht überall gleich
                n = -n
            f = 1 + 0.10 * n.y + 0.03 * n.z - (0.14 if n.y < -0.45 else 0)
            for c, r in spots:
                far = (middle - c).length / r
                if far < 3:
                    f *= 1 - (0.10 if min(tint) > 0.62 else 0.22) * (1 - far / 3)
            if isinstance(color[0], (list, tuple)):
                shaded.append((points, [dim(c[:3], f) + tuple(c[3:]) for c in color]))
            else:
                shaded.append((points, dim(color[:3], f) + tuple(color[3:])))
        self.faces = shaded
