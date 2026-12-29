"""Feiner Formenbaukasten fuer Tiere im Stil der neuen Spielfigur, benutzt von Model in build_creatures.py.

Die Bauskripte beschreiben jedes Tier weiter mit denselben Grundformen. Fuer alle Modelle in PELT entstehen daraus aber
dichte, weich gefuehrte Oberflaechen: Fell mit Straehnen, Schuppen, Chitin mit Glanzkante, Haut, Gefieder, dazu
gerundete Panzerplatten mit Nieten, vernaehte Riemen und Augen mit Irisring. Drehpunkte, Ansatzpunkte und Aussenmasse
bleiben gleich, denn alle Formen gehen durch dieselben Stuetzpunkte.

bake() entfernt am Ende verdeckte Flaechen, legt Schatten in Falten und Fugen und fasst gleiche Punkte zusammen.
GRAIN ist die angestrebte Kantenlaenge in Metern und bestimmt damit die Zahl der Dreiecke.
"""
import math

from mathutils import Matrix, Vector, noise
from mathutils.bvhtree import BVHTree

PI, TAU = math.pi, 2 * math.pi
INK = (0.12, 0.13, 0.19)
PALE = (0.97, 0.98, 1.0)
TECH = ((0.86, 0.45, 0.22), (0.95, 0.70, 0.28), (0.50, 0.58, 0.68), (0.12, 0.13, 0.19), (0.17, 0.18, 0.24))
SHINE = ((0.16, 1.0, 0.96), (1.0, 0.95, 0.20))

# Tierart (Anfang des Modellnamens) -> Oberflaeche und Kantenlaenge
PELT = {
    "husky": ("fur", 0.026), "rescue": ("fur", 0.026), "bear": ("fur", 0.043), "brown": ("fur", 0.043),
    "fox": ("fur", 0.022), "wolf": ("fur", 0.030), "hound": ("fur", 0.022), "haunch": ("fur", 0.026),
    "squirrel": ("fur", 0.015), "paw": ("fur", 0.015), "monkey": ("fur", 0.021), "invent": ("fur", 0.021),
    "silverback": ("fur", 0.040), "ape": ("fur", 0.034), "yeti": ("fur", 0.040), "nob": ("fur", 0.028),
    "king": ("fur", 0.028), "buf": ("fur", 0.036), "mag": ("feather", 0.026), "rav": ("feather", 0.026),
    "queen": ("feather", 0.028), "owl": ("feather", 0.032), "parrot": ("feather", 0.018), "bird": ("feather", 0.014),
    "lizard": ("scale", 0.019), "liz": ("scale", 0.028), "snake": ("scale", 0.019), "dino": ("scale", 0.034),
    "drake": ("scale", 0.110), "turt": ("scale", 0.022), "troll": ("skin", 0.050), "elf": ("skin", 0.012),
    "shark": ("skin", 0.046), "fish": ("scale", 0.022), "fin": ("skin", 0.022), "squid": ("skin", 0.042),
    "snail": ("skin", 0.044), "ember": ("skin", 0.030), "scorp": ("shell", 0.026), "beetle": ("shell", 0.036),
    "bug": ("shell", 0.026), "crab": ("shell", 0.032), "pincer": ("shell", 0.028), "bee": ("fur", 0.018),
    "wasp": ("shell", 0.028), "koala": ("fur", 0.028), "captain": ("fur", 0.040), "seaFish": ("scale", 0.040),
    "seaEel": ("skin", 0.045), "puffer": ("skin", 0.050), "kang": ("fur", 0.021),
}
# Diese Teile sind Geraet, Zeichen oder Einrichtung und bleiben, wie sie sind
PLAIN = ("kangRope", "apeIsle", "apeTemple", "apeRelic", "apeTorch", "apeCape", "magShackle", "inventScreen", "inventProp", "captainCannon", "koalaBlade", "koalaPeg", "apeFlower", "beeHive", "kingRod", "magDagger", "lizHilt", "lizBlade", "bufGun", "bufHolster", "squidFace", "squidBubble", "elfHearth", "emberFlame", "trollFire", "trollRoast", "trollClub", "waspRocket", "waspJet", "fireTree", "bearShoe", "bearKnuckle", "owlFrame", "owlBlade", "snailLink", "snailRig", "snailGear", "snailWheel", "yetiBoard", "yetiSpin")


def pelt_of(name):
    """(Oberflaeche, Kantenlaenge) oder None fuer Modelle, die nicht zu einem Tier gehoeren."""
    if any(name.startswith(p) for p in PLAIN):
        return None
    best = max((p for p in PELT if name.startswith(p)), key=len, default=None)
    if best is None or len(name) > len(best) and not (name[len(best)].isupper() or name[len(best)].isdigit()):
        if best not in ("silverback",):
            return None
    kind, grain = PELT[best]
    if name.endswith(("Head", "Face", "Jaw")):
        grain *= 0.86  # Gesichter sieht man aus der Naehe
    return kind, grain


def near(a, b, limit=0.02):
    return all(abs(p - q) < limit for p, q in zip(a, b))


def blend(a, b, t):
    return tuple(p + (q - p) * t for p, q in zip(a[:3], b[:3])) + tuple(a[3:])


def dim(c, f):
    return tuple(max(0.0, min(1.0, v * f)) for v in c[:3]) + tuple(c[3:])


def ease(t):
    t = max(0.0, min(1.0, t))
    return t * t * (3 - 2 * t)


def slope(p, q, r, a, b):
    """Steigung ohne Ueberschwingen, damit Absaetze Absaetze bleiben."""
    s, t = (q - p) / a, (r - q) / b
    return 0.0 if s * t <= 0 else 2 * s * t / (s + t)


class Beast:
    """Verfeinerte Grundformen. self.pelt = Oberflaeche, self.grain = Kantenlaenge."""

    # ------------------------------------------------------------ Material

    def hard(self, color):
        """Metall, Gummi, Leuchtflaechen und Augenweiss bekommen kein Fell."""
        return any(near(color, t, 0.012) for t in TECH + SHINE) or min(color[:3]) > 0.955

    def raw(self, points, color):
        """Flaeche mit einer Farbe oder mit einer Farbe je Ecke. Zusammenfallende Ecken werden zu einer."""
        points = [Vector(p) for p in points]
        many = isinstance(color[0], (list, tuple))
        keep = [k for k in range(len(points)) if (points[k] - points[k - 1]).length > 2e-6]
        if len(keep) < 3:
            return
        self.faces.append(([points[k] for k in keep], [tuple(color[k]) for k in keep] if many else tuple(color)))

    def coat(self, p, color, along=0.0):
        """Farbverlauf der Oberflaeche an einem Punkt: Straehnen, Schuppen oder Glanz."""
        if any(near(color, t, 0.004) for t in SHINE):
            return color
        g = self.grain
        if self.hard(color):
            return dim(color, 1 + 0.05 * noise.noise(p * (0.5 / g)))
        n = noise.noise(p * (0.16 / g) + Vector((self.salt, 0, 0)))
        if self.pelt == "fur" or self.pelt == "feather":
            streak = noise.noise(Vector((p.x * 0.55 / g, p.y * 0.55 / g, p.z * 0.14 / g + self.salt)))
            return dim(color, 1 + 0.10 * streak + 0.07 * n)
        if self.pelt == "scale":
            cell = noise.cell(p * (0.42 / g))
            return dim(color, 1 + 0.10 * (cell - 0.5) + 0.06 * n)
        return dim(color, 1 + 0.07 * n)

    def relief(self, p, color, r):
        """Hoehe der Oberflaeche in Metern."""
        if self.hard(color) or r < self.grain * 1.1:
            return 0.0
        g = self.grain
        most = min(0.055 * r, 0.30 * g)
        if self.pelt in ("fur", "feather"):
            lock = 1 - 2.2 * abs(noise.noise(Vector((p.x * 0.42 / g, p.y * 0.42 / g, p.z * 0.11 / g + self.salt))))
            return most * lock
        if self.pelt == "scale":
            return most * 0.55 * (noise.cell(p * (0.42 / g)) - 0.5)
        return most * 0.35 * noise.noise(p * (0.12 / g))

    # ------------------------------------------------------------ Grundformen

    def fine_loft(self, rings, seg, belly, level, caps, pattern):
        g = self.grain
        centres = [Vector(r[0]) for r in rings]
        last = len(rings) - 1
        steps = [max(1e-5, (centres[i + 1] - centres[i]).length + abs(rings[i + 1][1] - rings[i][1])) for i in range(last)]
        big = max(max(r[1], r[2]) for r in rings)
        around = max(seg, min(36, int(math.ceil(TAU * big / g))))
        times = max(1, round(around / seg)) if pattern else 1
        around = seg * times if pattern else max(6, around if around > seg else seg + (seg % 2))
        # Vielkantige Bauteile behalten ihre Kanten
        if self.hard(rings[len(rings) // 2][3]) and seg <= 5:
            around = 8

        def tangent(i, c):
            values = [r[1:3][c - 3] if c > 2 else r[0][c] for r in rings]
            if i == 0 or i == last:
                return (values[1] - values[0]) / steps[0] if i == 0 else (values[last] - values[last - 1]) / steps[last - 1]
            if c > 2:
                return slope(values[i - 1], values[i], values[i + 1], steps[i - 1], steps[i])
            return (values[i + 1] - values[i - 1]) / (steps[i - 1] + steps[i])

        # Gesichter bleiben naeher an der alten Form, sonst verschluckt die Rundung Augen und Brauen
        face = self.name.endswith(("Head", "Face", "Jaw"))
        curve, fit = (0.45, 0.5 + 0.5 * math.cos(PI / seg)) if face else (1.0, 1.0)
        sections = []  # (Mitte, rx, ry, Farbe, Ring, Anteil)
        for i in range(last):
            parts = 1 if last == 1 and steps[0] < 4 * g else max(1, min(7, int(round(steps[i] / (g * 1.25)))))
            if last > 1:
                parts = max(parts, 2 if steps[i] > g * 0.8 else 1)
            for j in range(parts):
                t = j / parts
                a, b = 2 * t ** 3 - 3 * t * t + 1, t ** 3 - 2 * t * t + t
                c, d = 3 * t * t - 2 * t ** 3, t ** 3 - t * t
                value = [
                    a * (rings[i][0][k] if k < 3 else rings[i][k - 2])
                    + b * steps[i] * tangent(i, k)
                    + c * (rings[i + 1][0][k] if k < 3 else rings[i + 1][k - 2])
                    + d * steps[i] * tangent(i + 1, k)
                    for k in range(5)
                ]
                for k in range(5):
                    p, q = (rings[n][0][k] if k < 3 else rings[n][k - 2] for n in (i, i + 1))
                    value[k] = p + (q - p) * t + (value[k] - p - (q - p) * t) * curve
                sections.append((Vector(value[:3]), max(0.0004, value[3] * fit), max(0.0004, value[4] * fit), i, t))
        sections.append((centres[last], rings[last][1] * fit, rings[last][2] * fit, last - 1, 1.0))

        def shade(i, t, angle, p):
            height = math.sin(angle)
            tone = rings[i][3]
            low = belly and height < level + 0.25
            if belly:
                # Der Bauch laeuft in ausgefransten Zacken ins Fell
                wave = 0.16 * noise.noise(p * (0.22 / g) + Vector((self.salt, 0, 0)))
                if pattern:
                    tone = belly if height < level else tone
                else:
                    tone = blend(belly, tone, ease((height - level - wave) / 0.34 + 0.5))
            if pattern:
                k = int(angle_index(angle))
                mid = math.sin(TAU * (k + 0.5) / seg + PI / 2)
                return pattern(i, k, mid, tone) or tone
            if t > 0.7 and i + 1 < last and not near(tone, rings[i + 1][3]) and not low:
                if not self.hard(tone) and not self.hard(rings[i + 1][3]):
                    tone = blend(tone, rings[i + 1][3], 0.5 * ease((t - 0.78) * 4 + 0.6 * noise.noise(p * (0.5 / g))))
            elif t < 0.3 and i > 0 and not near(tone, rings[i - 1][3]) and not low:
                if not self.hard(tone) and not self.hard(rings[i - 1][3]):
                    tone = blend(tone, rings[i - 1][3], 0.5 * ease((0.22 - t) * 4 + 0.6 * noise.noise(p * (0.5 / g))))
            return tone

        def angle_index(angle):
            return math.floor(((angle - PI / 2) / TAU * seg) % seg + 1e-6) % seg

        soft = not pattern and not any(self.hard(r[3]) for r in rings)
        loops, tones = [], []
        for n, (c, rx, ry, i, t) in enumerate(sections):
            ahead = (sections[min(n + 1, len(sections) - 1)][0] - sections[max(n - 1, 0)][0]).normalized()
            if ahead.length < 0.5:
                ahead = (centres[last] - centres[0]).normalized() if (centres[last] - centres[0]).length > 1e-6 else Vector((0, 0, 1))
            ref = Vector((0, 1, 0)) if abs(ahead.y) < 0.93 else Vector((0, 0, -1 if ahead.y > 0 else 1))
            right = ref.cross(ahead).normalized()
            if n and not belly and not pattern and abs(rx - ry) < 0.12 * max(rx, ry):
                # Runde Schlaeuche ohne Bauch folgen der Biegung, sonst verdreht sich die Haut an steilen Knicken
                carried = before - ahead * before.dot(ahead)
                right = carried.normalized() if carried.length > 1e-4 else right
            before = right
            up = ahead.cross(right)
            loop, row = [], []
            tones.append(row)
            for k in range(around):
                angle = TAU * k / around + PI / 2
                out = right * math.cos(angle) + up * math.sin(angle)
                p = c + right * rx * math.cos(angle) + up * ry * math.sin(angle)
                tone = shade(i, t, angle + 1e-4, p)
                edge = 0 if n in (0, len(sections) - 1) else 1
                p = p + out * self.relief(p, tone, min(rx, ry)) * edge
                loop.append(p)
                row.append(tone)
            loops.append(loop)
        for n in range(len(sections) - 1):
            i = sections[n][3]
            t = (sections[n][4] + (sections[n + 1][4] if sections[n + 1][3] == i and sections[n + 1][4] > 0 else 1.0)) / 2
            for k in range(around):
                m = (k + 1) % around
                quad = [loops[n][k], loops[n][m], loops[n + 1][m], loops[n + 1][k]]
                middle = (quad[0] + quad[2]) / 2
                if soft:
                    self.raw(quad, [tones[n][k], tones[n][m], tones[n + 1][m], tones[n + 1][k]])
                    continue
                self.raw(quad, shade(i, t, TAU * (k + 0.5) / around + PI / 2, middle))
        if not caps:
            return self
        for loop, ring, way in ((loops[0], rings[0], centres[0] - centres[1]), (loops[-1], rings[-1], centres[-1] - centres[-2])):
            # Enden woelben sich leicht, statt flach abgeschnitten zu sein
            way = way.normalized() if way.length > 1e-6 else Vector((0, 0, 1))
            r = min(ring[1], ring[2])
            middle = Vector(ring[0])
            tone = belly if belly and level > 0.9 else ring[3]
            rows = [(0.0, 1.0), (0.13, 0.72), (0.18, 0.0)] if r > g * 0.8 else [(0.0, 1.0), (0.12, 0.0)]
            for (h0, s0), (h1, s1) in zip(rows, rows[1:]):
                for k in range(around):
                    a, b = loop[k], loop[(k + 1) % around]
                    low = [middle + (a - middle) * s0 + way * r * h0, middle + (b - middle) * s0 + way * r * h0]
                    if s1 == 0:
                        self.raw([low[0], low[1], middle + way * r * h1], tone)
                    else:
                        self.raw([low[0], low[1], middle + (b - middle) * s1 + way * r * h1, middle + (a - middle) * s1 + way * r * h1], tone)
        return self

    def fine_ball(self, c, r, color, seg, rows, turn):
        c, r = Vector(c), r if isinstance(r, (list, tuple)) else (r, r, r)
        turn = turn or Matrix.Identity(3)
        g = self.grain
        big = sorted(r)[1]
        around = max(5, min(30, max(min(seg, 7), int(round(TAU * big / g)))))
        across = max(4, min(18, max(min(rows, 5), int(round(PI * big / g)))))
        plain = None if callable(color) else color

        def spot(i, k):
            a, b = PI * i / across - PI / 2, TAU * (k + 0.5 * (i % 2)) / around
            return Vector((math.cos(a) * math.cos(b), math.sin(a), math.cos(a) * math.sin(b)))

        def place(d):
            p = c + turn @ Vector((d.x * r[0], d.y * r[1], d.z * r[2]))
            tone = plain or color(d)
            return p + (turn @ d) * self.relief(p, tone, min(r))

        def add(*dirs):
            middle = (sum(dirs, Vector()) / 3).normalized()
            self.raw([place(d) for d in dirs], plain or color(middle))

        for i in range(across):
            for k in range(around):
                a, b, d, e = spot(i, k), spot(i, k + 1), spot(i + 1, k), spot(i + 1, k + 1)
                if i == 0:
                    add(a, d, e)
                elif i == across - 1:
                    add(a, b, d)
                elif i % 2 == 0:
                    add(a, b, d)
                    add(b, e, d)
                else:
                    add(a, b, e)
                    add(a, e, d)
        return self

    def fine_spike(self, base, tip, r, color, tip_color, seg, flat):
        """Zahn, Kralle, Horn oder Buescheel: rund, mit Mittelgrat und weicher Spitze."""
        base, tip = Vector(base), Vector(tip)
        way = tip - base
        t = way.normalized()
        ref = Vector((1, 0, 0)) if abs(t.x) < 0.9 else Vector((0, 1, 0))
        u = t.cross(ref).normalized()
        w = t.cross(u)
        tuft = flat < 0.75 and not self.hard(color)
        around = 6 if tuft or r < self.grain * 0.7 else max(6, min(12, int(TAU * r / self.grain)))
        # Buescheel haengen etwas durch, Zaehne und Hoerner bleiben gerade
        ear = tuft and seg == 5 and self.name.endswith("Head")  # Ohrmuschel: vorne flach, damit die Innenseite frei liegt
        droop = Vector((0, -0.07, 0)) * way.length if tuft and not ear else Vector()
        if tuft:  # schlank wie die alte Raute, damit aufgesetzte Ohrinnenseiten und Spitzen frei bleiben
            around, shape = 8, [(0.0, 1.0), (0.34, 0.74), (0.68, 0.40)]
        elif way.length > self.grain * 2:
            shape = [(0.0, 1.0), (0.30, 0.86), (0.62, 0.52), (0.86, 0.22)]
        else:
            shape = [(0.0, 1.0), (0.55, 0.55)]
        loops = []
        for h, s in shape:
            middle = base.lerp(tip, h) - droop * math.sin(PI * h) * 0.8
            ring = []
            for k in range(around):
                a = TAU * k / around
                ridge = 0.78 if tuft and k % 2 else 1.0
                deep = flat * (0.30 if ear and w.z * math.sin(a) > 0 else 1.0)
                ring.append(middle + (u * math.cos(a) + w * deep * math.sin(a)) * r * s * ridge)
            loops.append(ring)
        end = tip_color or color
        for n in range(len(loops) - 1):
            a, b = (blend(color, end, ease((shape[q][0] - 0.25) / 0.7)) for q in (n, n + 1))
            for k in range(around):
                m = (k + 1) % around
                self.raw([loops[n][k], loops[n][m], loops[n + 1][m], loops[n + 1][k]], [a, a, b, b])
        for k in range(around):
            self.raw([loops[-1][k], loops[-1][(k + 1) % around], tip], end)
        return self

    def fine_box(self, c, size, color, turn, taper):
        """Gehaeuse mit runden Kanten. Groessere Metallteile bekommen Nieten."""
        m = Matrix.Rotation(turn[1], 3, "Y") @ Matrix.Rotation(turn[0], 3, "X") @ Matrix.Rotation(turn[2], 3, "Z")
        c, h = Vector(c), [v / 2 for v in size]
        rad = min(h) * (0.55 if min(size) < 0.05 else 0.38)
        quarter = 2 if min(size) > self.grain * 0.9 else 1
        rings = []
        for sy in (-1, 1):
            for j in range(quarter + 1):
                p = (-PI / 2 + PI / 2 * j / quarter) if sy < 0 else PI / 2 * j / quarter
                y = sy * (h[1] - rad) + rad * math.sin(p)
                s = 1 + (taper - 1) * (y + h[1]) / max(1e-6, size[1])
                ring = []
                for sx, sz, a0 in ((1, 1, 0), (1, -1, PI / 2), (-1, -1, PI), (-1, 1, 3 * PI / 2)):
                    for q in range(quarter + 1):
                        a = a0 + PI / 2 * q / quarter
                        ring.append(c + m @ Vector(((sx * (h[0] - rad) + rad * math.cos(p) * math.sin(a)) * s, y, (sz * (h[2] - rad) + rad * math.cos(p) * math.cos(a)) * s)))
                rings.append(ring)
        around = len(rings[0])
        glows = any(near(color, t, 0.004) for t in SHINE)
        for n in range(len(rings) - 1):
            worn = color if glows or n == quarter else blend(color, PALE, 0.16)  # abgegriffene Kante
            for k in range(around):
                j = (k + 1) % around
                self.raw([rings[n][k], rings[n][j], rings[n + 1][j], rings[n + 1][k]], worn)
        self.raw(rings[0][::-1], color)
        self.raw(rings[-1], color)
        flat = sorted(size)
        if self.hard(color) and not glows and flat[1] > 0.085 and flat[0] > 0.035:
            axis = size.index(flat[0]) if isinstance(size, (list, tuple)) else 1
            others = [k for k in range(3) if k != axis]
            for a in (-1, 1):
                for b in (-1, 1):
                    for s in (-1, 1):
                        p = Vector()
                        p[axis] = s * h[axis]
                        p[others[0]], p[others[1]] = a * h[others[0]] * 0.74, b * h[others[1]] * 0.74
                        shrink = 1 + (taper - 1) * (p.y + h[1]) / max(1e-6, size[1])
                        p.x, p.z = p.x * shrink, p.z * shrink
                        self.fine_ball(c + m @ p, min(0.011, flat[1] * 0.07), blend(color, PALE, 0.32), 5, 4, None)
        return self

    def fine_torus(self, c, normal, big, small, color, seg, ring, oval):
        n = Vector(normal).normalized()
        ref = Vector((0, 1, 0)) if abs(n.y) < 0.9 else Vector((0, 0, 1))
        u = ref.cross(n).normalized()
        w = n.cross(u)
        seg = max(seg, min(40, int(TAU * big / self.grain)))
        ring = max(ring, 6 if small < self.grain * 0.45 else 8)
        c = Vector(c)
        # Riemen aus Stoff oder Leder bekommen eine helle Naht in der Mitte
        strap = not self.hard(color) and small > 0.010 and big > 0.10 and max(color[:3]) - min(color[:3]) > 0.35

        def at(i, k, grow=0.0):
            a, b = TAU * i / seg, TAU * k / ring
            out = u * math.cos(a) + w * math.sin(a) * oval
            return c + out * (big + (small + grow) * math.cos(b)) + n * small * math.sin(b)

        for i in range(seg):
            for k in range(ring):
                self.raw([at(i, k), at(i + 1, k), at(i + 1, k + 1), at(i, k + 1)], color)
            if strap and i % 2 == 0:
                a, b = TAU * (i + 0.2) / seg, TAU * (i + 1.1) / seg
                pts = []
                for q in (a, b):
                    out = u * math.cos(q) + w * math.sin(q) * oval
                    pts += [c + out * (big + small * 1.07) + n * small * 0.13, c + out * (big + small * 1.07) - n * small * 0.13]
                self.raw([pts[0], pts[1], pts[3], pts[2]], blend(color, PALE, 0.62))
        return self

    def fine_port(self, c, normal, r, glow, frame, seg, ring):
        """Bullauge: verschraubter Metallring, darin eine gewoelbte Leuchtkuppel."""
        n, c = Vector(normal).normalized(), Vector(c)
        self.fine_torus(c, n, r, r * 0.27, frame, max(seg, 12), ring, 1.0)
        ref = Vector((0, 1, 0)) if abs(n.y) < 0.9 else Vector((0, 0, 1))
        u = ref.cross(n).normalized()
        w = n.cross(u)
        k_all = 12
        rows = [(1.0, 0.0), (0.72, 0.26), (0.38, 0.39), (0.0, 0.42)]
        for (s0, h0), (s1, h1) in zip(rows, rows[1:]):
            for k in range(k_all):
                a, b = TAU * k / k_all, TAU * (k + 1) / k_all
                d0, d1 = u * math.cos(a) + w * math.sin(a), u * math.cos(b) + w * math.sin(b)
                quad = [c + d0 * r * s0 + n * r * h0, c + d1 * r * s0 + n * r * h0, c + d1 * r * s1 + n * r * h1, c + d0 * r * s1 + n * r * h1]
                self.raw(quad if s1 else quad[:3], glow)
        if r > 0.04:
            for k in range(6):
                a = TAU * (k + 0.5) / 6
                self.fine_ball(c + (u * math.cos(a) + w * math.sin(a)) * r * 1.06 + n * r * 0.25, r * 0.095, blend(frame, INK, 0.45), 5, 4, None)
        return self

    def fine_sheet(self, outline, color, thick, axis, edge):
        """Flosse, Kamm oder Platte: weicher Umriss, Strahlen aus der Mitte, dicke Wurzel."""
        base = [Vector(p) for p in outline]
        count = len(base)
        pts = []
        cut = 3 if count < 8 else 2
        for k in range(count):
            a, b, c, d = base[k - 1], base[k], base[(k + 1) % count], base[(k + 2) % count]
            for j in range(cut):
                t = j / cut
                soft = 0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)
                pts.append((b.lerp(c, t) * 0.55 + soft * 0.45, k))
        mid = sum(base, Vector()) / count
        off = Vector((0, 0, 0))
        off[axis] = thick
        for q in range(len(pts)):
            (a, k), (b, _) = pts[q], pts[(q + 1) % len(pts)]
            tone = edge if edge and k % 2 else color
            for s in (-1, 1):
                ia, ib = a.lerp(mid, 0.45) + off * s * 0.62, b.lerp(mid, 0.45) + off * s * 0.62
                self.raw([a, b, ib, ia], blend(tone, edge or INK, 0.28 if q % 2 else 0.08))
                self.raw([ia, ib, mid + off * s], tone)
        return self

    def fine_eye(self, c, r, iris, look, small):
        """Glasiges Auge mit dunklem Irisring, heller Innenseite, Pupille und zwei Lichtpunkten."""
        c = Vector(c)
        s = 1 if c[0] >= 0 else -1
        d = Vector((look[0] * s, look[1], look[2])).normalized()
        first = len(self.faces)
        u = (Vector((0, 1, 0)) - d * d.y)
        u = u.normalized() if u.length > 1e-3 else Vector((0, 0, 1))
        w = u.cross(d)
        cut = small or r < 0.022
        around = 10 if cut else 16
        # Scheiben vom Pol der Pupille nach hinten: Winkel, Farbe bis dorthin
        bands = [(17, INK), (24, INK), (31, blend(iris, PALE, 0.30)), (39, iris), (45, dim(iris, 0.45)), (62, PALE), (92, PALE), (125, dim(PALE, 0.80))]
        if cut:
            bands = [(24, INK), (38, iris), (45, dim(iris, 0.45)), (75, PALE), (120, dim(PALE, 0.80))]
        before = 0.0
        for angle, tone in bands:
            a0, a1 = math.radians(before), math.radians(angle)
            bulge = lambda a: r * (1.07 if a < 0.75 else 1.0)  # Hornhaut
            for k in range(around):
                b0, b1 = TAU * k / around, TAU * (k + 1) / around
                at = lambda a, b: c + (d * math.cos(a) + (u * math.cos(b) + w * math.sin(b)) * math.sin(a)) * bulge(a)
                quad = [at(a0, b0), at(a0, b1), at(a1, b1), at(a1, b0)]
                self.raw(quad if before else [quad[0], quad[2], quad[3]], tone)
            before = angle
        self.fine_ball(c + d * r * 0.94 + u * r * 0.40 - w * r * 0.26 * s, r * 0.17, PALE, 6, 4, None)
        if not cut:
            self.fine_ball(c + d * r * 1.0 - u * r * 0.26 + w * r * 0.22 * s, r * 0.08, PALE, 5, 4, None)
        self.note_eye(c, r, d, first, small)
        return self

    # ------------------------------------------------------------ Naehte und Flicken fuer Ausruestung

    def stitches(self, points, color, size=0.004, gap=0.022, lift=0.0):
        """Kurze Fadenstiche entlang einer Linie."""
        pts = [Vector(p) for p in points]
        for a, b in zip(pts, pts[1:]):
            count = max(1, int((b - a).length / gap))
            for k in range(count):
                p, q = a.lerp(b, (k + 0.18) / count), a.lerp(b, (k + 0.74) / count)
                way = (q - p).normalized()
                ref = Vector((0, 1, 0)) if abs(way.y) < 0.9 else Vector((1, 0, 0))
                u = way.cross(ref).normalized() * size
                w = way.cross(u).normalized() * size
                ends = [p + u, p + w, p - u, p - w], [q + u, q + w, q - u, q - w]
                for j in range(4):
                    m = (j + 1) % 4
                    self.raw([ends[0][j], ends[0][m], ends[1][m], ends[1][j]], color)
        return self

    def quilt(self, side, y, z, wide, high, color, thread=(0.95, 0.88, 0.70)):
        """Aufgenaehtes Polster wie an der Kleidung der Spielfigur. side = -1, 1 oder 0 fuer den Ruecken,
        y und z sind Anteile der Koerpermasse, wide laeuft entlang des Koerpers. Liegt auf der fertigen Oberflaeche."""
        spots = [p for points, _ in self.faces for p in points]
        low = Vector([min(p[k] for p in spots) for k in range(3)])
        high_ = Vector([max(p[k] for p in spots) for k in range(3)])
        verts, polys = [], []
        for points, _ in self.faces:
            polys.append(tuple(range(len(verts), len(verts) + len(points))))
            verts += points
        tree = BVHTree.FromPolygons(verts, polys)
        size = high_ - low
        aim = Vector((-side, 0, 0)) if side else Vector((0, -1, 0))
        across = Vector((0, 1, 0)) if side else Vector((1, 0, 0))
        centre = Vector(((low.x + high_.x) / 2, low.y + size.y * y, low.z + size.z * z)) - aim * size.length
        columns, rows = 8, 6

        def lay(u, v, lift):
            """Punkt auf der Koerperoberflaeche, u und v von -1 bis 1, Ecken gerundet."""
            k = 1 - 0.16 * u * u * v * v
            start = centre + Vector((0, 0, 1)) * u * k * wide / 2 + across * v * k * high / 2
            hit = tree.ray_cast(start, aim, size.length * 2)
            if hit[0] is None:
                return None
            n = hit[1] if hit[1].dot(aim) < 0 else -hit[1]
            return hit[0] + (n - aim).normalized() * lift

        puff = min(wide, high) * 0.10
        grid = []
        for i in range(columns + 1):
            u = 2 * i / columns - 1
            row = []
            for j in range(rows + 1):
                v = 2 * j / rows - 1
                rim = max(abs(u), abs(v))
                height = -0.2 * puff if rim > 0.99 else puff * (0.55 + 0.45 * math.cos(u * PI * 1.0) * math.cos(v * PI * 1.0) * (1 - rim) + 0.35 * (1 - rim))
                row.append(lay(u, v, height))
            grid.append(row)
        if any(p is None for row in grid for p in row):
            raise ValueError("Polster an %s liegt nicht ganz auf dem Koerper" % self.name)
        for i in range(columns):
            for j in range(rows):
                self.raw([grid[i][j], grid[i + 1][j], grid[i + 1][j + 1], grid[i][j + 1]], color)
        edge = [(-0.8 + 1.6 * k / 8, -0.76) for k in range(9)] + [(0.8, -0.76 + 1.52 * k / 6) for k in range(1, 7)]
        edge += [(0.8 - 1.6 * k / 8, 0.76) for k in range(1, 9)] + [(-0.8, 0.76 - 1.52 * k / 6) for k in range(1, 7)]
        line = [lay(u, v, puff * 0.80) for u, v in edge]
        self.stitches(line, thread, max(0.0022, min(wide, high) * 0.016), min(wide, high) * 0.17)
        return self

    # ------------------------------------------------------------ Abschluss

    def bake(self):
        """Verdeckte Flaechen weg, Schatten in die Fugen, Oberflaeche einfaerben. Liefert Punkte, Flaechen, Farben."""
        polys = [(p, c) for p, c in self.faces if len(p) >= 3]
        corners, index, tris = {}, [], []
        spots = []
        for points, _ in polys:
            row = []
            for p in points:
                key = (round(p.x, 5), round(p.y, 5), round(p.z, 5))
                if key not in corners:
                    corners[key] = len(spots)
                    spots.append(Vector(p))
                row.append(corners[key])
            index.append(row)
        for row in index:
            for k in range(1, len(row) - 1):
                tris.append((row[0], row[k], row[k + 1]))
        tree = BVHTree.FromPolygons(spots, tris, epsilon=0.0)
        low = Vector([min(p[k] for p in spots) for k in range(3)])
        high = Vector([max(p[k] for p in spots) for k in range(3)])
        size = (high - low).length
        rays = []
        for k in range(18):  # gleichmaessig verteilte Richtungen
            y = 1 - 2 * (k + 0.5) / 18
            a = 2.399963 * k
            r = math.sqrt(1 - y * y)
            rays.append(Vector((r * math.cos(a), y, r * math.sin(a))))
        touching = [[] for _ in spots]
        normals = []
        for row in index:
            a, b, c = spots[row[0]], spots[row[1]], spots[row[2]]
            n = (b - a).cross(c - a)
            n = n.normalized() if n.length > 1e-12 else Vector((0, 1, 0))
            normals.append(n)
            for k in row:
                touching[k].append(n)
        reach, off = size * 0.22, max(2e-4, size * 0.0012)
        light, seen = [0.0] * len(spots), [False] * len(spots)
        for k, p in enumerate(spots):
            # Der Umlaufsinn der alten Formen ist nicht einheitlich: beide Seiten pruefen, die offene zaehlt
            n = touching[k][0] if touching[k] else Vector((0, 1, 0))
            total = Vector()
            for q in touching[k]:
                total += q if q.dot(n) >= 0 else -q
            n = total.normalized() if total.length > 1e-6 else n
            best = 0.0
            for side in (n, -n):
                start = p + side * off
                free = weight = 0.0
                for d in rays:
                    f = d.dot(side)
                    if f <= 0.08:
                        continue
                    weight += f
                    hit = tree.ray_cast(start, d, size)
                    if hit[0] is None:
                        free += f
                        seen[k] = True
                    elif hit[3] < reach:
                        free += f * 0.75 * hit[3] / reach
                    else:
                        free += f * 0.8
                best = max(best, free / max(1e-6, weight))
            light[k] = best
        verts, colors, faces, shared = [], [], [], {}
        for row, (points, color), n in zip(index, polys, normals):
            if not any(seen[k] for k in row):
                middle = sum((spots[k] for k in row), Vector()) / len(row)
                if not any(tree.ray_cast(middle + s * n * off, d, size)[0] is None for s in (1, -1) for d in rays if d.dot(n) * s > 0.05):
                    continue  # liegt ganz im Inneren
            many = isinstance(color[0], (list, tuple))
            new = []
            for q, k in enumerate(row):
                tone = given = color[q] if many else color
                if not any(near(given, t, 0.004) for t in SHINE):
                    f = 0.68 + 0.37 * min(1.0, light[k] * 1.12)
                    tone = dim(self.coat(spots[k], given), f)
                key = (k, tuple(int(v * 60) for v in tone[:3]), tuple(tone[3:]))
                if key not in shared:
                    shared[key] = len(verts)
                    verts.append(spots[k])
                    colors.append(tone)
                new.append(shared[key])
            if len(set(new)) == len(new):
                faces.append(new)
        return verts, faces, colors
