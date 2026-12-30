"""Baut die Bewohner des Autoplaneten und die verbogene Eiszelle: Unity/Assets/Resources/VehicleModels.bytes.

blender --background --factory-startup --python-exit-code 3 --python Blender/build_vehicles.py
Optional hinter "--": anderer Zielpfad.

Alle Namen, Aussenmasse und Augenplaetze gleichen den frueheren Modellen aus Tools/build_voyage.py, die beim Laden
ueberschrieben werden. Neu sind craneCab, craneYoke, craneArm, towCar, towWinch, towHook und die Teile der Zelle (bentShell, bentFrame, bentDoor,
doorShell) sowie roadGlobe,
der Autoplanet als Reifen. Zusammengesetzt wird alles in World/Fernlicht.CarPlanet.cs, die Augen stehen dort in BodyOf.
junkCarNoHood und littleCarNoHood sind die Spenderautos ohne Motorhaube. build_nohood.py tauscht nur diese beiden aus.
Formen und Schatten kommen aus beast_forms.py: x = rechts, y = oben, z = vorne, Boden bei y = 0.
"""
import os

with open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "build_creatures.py"), encoding="utf-8") as toolbox:
    exec(compile(toolbox.read().split("# ---------------------------------------------------------------- Hunde")[0], "build_creatures.py", "exec"))

import beast_forms

TAU = 2 * PI
rgb = lambda *c: tuple(v / 255 for v in c)
RUBBER, CREAM, CHROME, COAL = (0.17, 0.18, 0.24), rgb(246, 236, 208), rgb(196, 214, 212), rgb(46, 42, 52)
GLASS, SHINE_GLASS, RUST, LEATHER = rgb(58, 104, 126), rgb(140, 196, 204), rgb(142, 78, 50), rgb(132, 78, 48)
RED, TEAL, MUSTARD, SAGE, SAND = rgb(214, 66, 50), rgb(44, 122, 128), rgb(240, 172, 58), rgb(126, 150, 128), rgb(178, 158, 120)
ICE, FROST, DEEP = (0.62, 0.90, 1.0), (0.90, 0.98, 1.0), (0.30, 0.62, 0.90)
NAMES = "junkCar junkVan junkPlane planeProp littleCar bigRig motorBike rideToy sportCar superCar luxCar jetPlane carEye carLid digBase digArm craneBase craneCab craneBoom craneClaw towCar towWinch towHook craneYoke craneArm coinCup bentFrame bentDoor".split()
for name in NAMES:
    beast_forms.PELT[name] = ("metal", 0.07)
for name in ("carEye", "carLid", "rideToy", "coinCup", "planeProp", "towHook"):
    beast_forms.PELT[name] = ("metal", 0.035)


class Car(Model):
    def __init__(self, name):
        super().__init__(name, 0)
        if self.pelt is None:
            self.pelt, self.grain = "metal", 0.07
        self.always = []  # Flaechen, die bake() nie als verdeckt verwerfen darf

    def bake(self):
        verts, faces, colors = super().bake()
        for points, color in self.always:
            faces.append(list(range(len(verts), len(verts) + len(points))))
            verts += points
            colors += [color] * len(points)
        return verts, faces, colors

    # -------------------------------------------------------- Karosserie

    def hull(self, rings, paint, around=36, square=0.42, long=0.13):
        """Blechkoerper aus gerundeten Rechtecken. ring = (z, unten, oben, halbe Breite unten, halbe Breite oben).
        paint(z, hoch, seite, y) liefert die Farbe je Feld, hoch von 0 bis 1, seite von -1 bis 1, y ueber dem Boden."""
        sections = []
        last = len(rings) - 1
        for i in range(last):
            span = abs(rings[i + 1][0] - rings[i][0])
            parts = max(1, min(8, round(span / long)))
            for j in range(parts):
                t = j / parts
                value = []
                for k in range(5):
                    p, q = rings[i][k], rings[i + 1][k]
                    before = rings[i - 1][k] if i else p
                    after = rings[i + 2][k] if i + 2 <= last else q
                    a = beast_forms.slope(before, p, q, 1, 1) if i else q - p
                    b = beast_forms.slope(p, q, after, 1, 1) if i + 2 <= last else q - p
                    value.append((2 * t ** 3 - 3 * t * t + 1) * p + (t ** 3 - 2 * t * t + t) * a + (3 * t * t - 2 * t ** 3) * q + (t ** 3 - t * t) * b)
                sections.append(value)
        sections.append(list(rings[last]))
        # Umriss gleichmaessig teilen, damit Streifen und Fenster ueberall gleich fein werden
        power = lambda v: math.copysign(abs(v) ** square, v)
        dense = [(power(math.cos(TAU * k / 1440)), power(math.sin(TAU * k / 1440))) for k in range(-360, 361)]
        way = [0.0]
        for p, q in zip(dense, dense[1:]):
            way.append(way[-1] + math.dist(p, q))
        half, right, j = around // 2, [], 0
        for k in range(half):
            goal = way[-1] * (k + 0.5) / half
            while way[j] < goal:
                j += 1
            right.append(dense[j])
        outline = right + [(-x, h) for x, h in reversed(right)]

        def ring(z, y0, y1, w0, w1, shrink=1.0):
            return [Vector((x * shrink * (w0 + (w1 - w0) * (h * shrink + 1) / 2), (y0 + y1) / 2 + h * shrink * (y1 - y0) / 2, z)) for x, h in outline]

        rows = [ring(*s) for s in sections]
        for (s, r), (t, q) in zip(zip(sections, rows), zip(sections[1:], rows[1:])):
            for k in range(around):
                m = (k + 1) % around
                quad = [r[k], r[m], q[m], q[k]]
                c = sum(quad, Vector()) / 4
                y0, y1 = (s[1] + t[1]) / 2, (s[2] + t[2]) / 2
                self.raw(quad, paint(c.z, (c.y - y0) / max(1e-5, y1 - y0), c.x / max(1e-5, max(abs(p.x) for p in quad), (s[3] + s[4]) / 2 * 0.98), c.y))
        for s, r, way in ((sections[0], rows[0], -1 if rings[0][0] < rings[-1][0] else 1), (sections[-1], rows[-1], 1 if rings[0][0] < rings[-1][0] else -1)):
            soft = min(0.05, (s[2] - s[1]) * 0.16)
            tone = lambda c: paint(s[0], (c.y - s[1]) / max(1e-5, s[2] - s[1]), c.x / max(1e-5, (s[3] + s[4]) / 2), c.y)
            new = ring(s[0] + way * soft, *s[1:5], 1 - soft * 1.6 / max(0.1, min(s[2] - s[1], s[3] + s[4])))
            for k in range(around):
                m = (k + 1) % around
                quad = [r[k], r[m], new[m], new[k]]
                self.raw(quad, tone(sum(quad, Vector()) / 4))
            for k in range(half - 1):  # waagerechte Streifen von Seite zu Seite
                a, b, c, d = new[k], new[k + 1], new[around - 2 - k], new[around - 1 - k]
                for i in range(10):
                    q0, q1 = i / 10, (i + 1) / 10
                    quad = [a.lerp(d, q0), b.lerp(c, q0), b.lerp(c, q1), a.lerp(d, q1)]
                    self.raw(quad, tone(sum(quad, Vector()) / 4))
        return self

    def lathe(self, centre, axis, profile, seg=22):
        """Drehkoerper: profile = (entlang der Achse, Radius, Farbe)."""
        c, n = Vector(centre), Vector(axis).normalized()
        u = n.cross(Vector((0, 1, 0)) if abs(n.y) < 0.9 else Vector((0, 0, 1))).normalized()
        w = n.cross(u)
        at = lambda k, h, r: c + n * h + (u * math.cos(TAU * k / seg) + w * math.sin(TAU * k / seg)) * r
        for (h0, r0, tone), (h1, r1, _) in zip(profile, profile[1:]):
            for k in range(seg):
                self.raw([at(k, h0, r0), at(k + 1, h0, r0), at(k + 1, h1, r1), at(k, h1, r1)], tone)
        return self

    def wheel(self, x, y, z, r, w, hub=CHROME, band=CREAM, flat=0.0, spokes=0):
        """Dicker Reifen mit Profil, heller Flanke und Radkappe. flat drueckt ihn unten platt."""
        s = 1 if x >= 0 else -1
        first = len(self.faces)
        for t in (-1, 1) if x == 0 else (s,):
            o = lambda v: v * t
            self.lathe((x, y, z), (1, 0, 0), [
                (0, r * 0.93, RUBBER), (o(w * 0.62), r * 0.99, RUBBER), (o(w * 0.9), r * 0.94, RUBBER), (o(w * 1.04), r * 0.82, RUBBER),
                (o(w * 1.05), r * 0.74, band), (o(w * 1.03), r * 0.60, COAL), (o(w * 0.86), r * 0.55, hub), (o(w * 0.92), r * 0.46, hub),
                (o(w * 0.72), r * 0.40, hub), (o(w * 0.80), r * 0.22, hub), (o(w * 1.06), r * 0.17, MUSTARD if hub == CHROME else hub), (o(w * 1.14), 0.0, hub)], 24)
        if x:
            self.lathe((x, y, z), (1, 0, 0), [(0, r * 0.93, RUBBER), (-s * w * 0.7, r * 0.97, RUBBER), (-s * w, r * 0.85, RUBBER), (-s * w, 0.0, COAL)], 24)
        for k in range(24):  # Profilbloecke
            a = TAU * (k + 0.25 * (k % 2)) / 24
            out = Vector((0, math.sin(a), math.cos(a)))
            side = Vector((0, math.cos(a), -math.sin(a))) * r * 0.082
            p = Vector((x, y, z)) + out * r * 0.93
            for e in (-1, 1):
                c, d = Vector((e * w * 0.10, 0, 0)), Vector((e * w * 0.78, 0, 0))
                top = out * r * 0.07
                q = [p + c - side + top, p + d - side + top * 0.8, p + d + side + top * 0.8, p + c + side + top]
                self.raw(q, RUBBER)
                for i in range(4):
                    a0, a1 = q[i], q[(i + 1) % 4]
                    self.raw([a0, a1, a1 - top * 0.9, a0 - top * 0.9], RUBBER)
        for k in range(spokes):
            a = TAU * k / spokes
            out = Vector((0, math.sin(a), math.cos(a)))
            self.tube([Vector((x + s * w * 0.95, y, z)) + out * r * 0.12, Vector((x + s * w * 0.98, y, z)) + out * r * 0.56], [r * 0.07, r * 0.05], CHROME, 6)
        if not spokes:
            for k in range(5):
                a = TAU * k / 5
                self.ball((x + s * w * 0.88, y + r * 0.33 * math.sin(a), z + r * 0.33 * math.cos(a)), r * 0.045, COAL, 5, 4)
        if flat:
            for i in range(first, len(self.faces)):
                points, color = self.faces[i]
                for p in points:
                    if p.y < y - r * (1 - flat):
                        p.x += (p.x - x) * 0.35
                        p.y = y - r * (1 - flat) + (p.y - y + r * (1 - flat)) * 0.12
                self.faces[i] = (points, color)
        return self

    def fender(self, x, y, z, r, wide, color, start=-0.05, end=PI + 0.05, thick=0.05, lip=None):
        """Gewoelbter Kotfluegel ueber einem Rad, innen dunkel, mit Zierrand. x ist die Mitte des Rads."""
        s = 1 if x >= 0 else -1
        steps, across = 16, 5
        def at(a, q, grow):
            bulge = math.sin(PI * min(1, max(0, (q + 1) / 2))) * 0.10 * r
            return Vector((x + q * wide, y + math.sin(a) * (r + bulge + grow), z + math.cos(a) * (r + bulge + grow)))
        for i in range(steps):
            a, b = start + (end - start) * i / steps, start + (end - start) * (i + 1) / steps
            for j in range(across):
                p, q = -1 + 2 * j / across, -1 + 2 * (j + 1) / across
                self.raw([at(a, p, thick), at(b, p, thick), at(b, q, thick), at(a, q, thick)], color)
                self.raw([at(a, p, 0), at(b, p, 0), at(b, q, 0), at(a, q, 0)], COAL)
            for q in (-1, 1):
                self.raw([at(a, q, thick), at(b, q, thick), at(b, q, 0), at(a, q, 0)], color)
        line = [at(start + (end - start) * i / steps, s, thick * 0.6) for i in range(steps + 1)]
        self.tube(line, r * 0.045, lip or color, 7)
        return self

    # -------------------------------------------------------- Kleinteile

    def bar(self, a, b, r, color, seg=8):
        return self.tube([a, b], r, color, seg)

    def lamp(self, eye, r, color, ring_=CHROME, deep=0.16):
        """Lampentopf mit Chromring. Im Spiel sitzt darin ein Auge."""
        for s in ((1, -1) if eye[0] else (1,)):
            x, y, z = eye[0] * s, eye[1], eye[2]
            self.lathe((x, y, z), (0, 0, 1), [(-deep * 2.4, r * 0.35, color), (-deep * 1.5, r * 0.86, color), (-deep * 0.5, r * 1.12, color), (-0.02, r * 1.16, color), (-0.03, r * 0.98, COAL), (-0.07, 0.0, COAL)], 20)
            self.torus((x, y, z - 0.02), (0, 0, 1), r * 1.10, r * 0.14, ring_, 20, 8)
        return self

    def bumper(self, z, y, wide, color=CHROME, bend=0.12, r=0.06, tilt=0.0):
        way = 1 if z > 0 else -1
        pts = [(wide * q, y + tilt * q, z - way * bend * abs(q) ** 3) for q in (-1, -0.8, -0.4, 0, 0.4, 0.8, 1)]
        self.tube(pts, r, color, 9)
        for s in SIDES:
            self.ball((s * wide * 0.5, y + tilt * s * 0.5, z + way * 0.03), (r * 0.85, r * 1.7, r * 0.8), color, 9, 7)
        return self

    def smile(self, y, z, w, mood, color, bend=0.05, r=0.032):
        self.tube([(q * w, y + mood * q * q, z - bend * q * q) for q in (-1, -0.66, -0.33, 0, 0.33, 0.66, 1)], r, color, 8)
        for s in SIDES:
            self.ball((s * w, y + mood, z - bend), r * 1.35, color, 7, 5)
        return self

    def handle(self, x, y, z, color=CHROME):
        s = 1 if x > 0 else -1
        self.tube([(x, y, z - 0.09), (x + s * 0.035, y, z - 0.06), (x + s * 0.035, y, z + 0.06), (x, y, z + 0.09)], 0.014, color, 6)
        return self

    def patches(self, spots, colors=(RUST, rgb(104, 58, 44), rgb(164, 98, 58))):
        """Rostflecken und aufgenietete Bleche: (Seite, y, z, Breite, Hoehe, genietet)."""
        for i, (side, y, z, wide, high, plate) in enumerate(spots):
            self.sheet_metal(side, y, z, wide, high, colors[i % len(colors)], plate)
        return self

    def sheet_metal(self, side, y, z, wide, high, color, plate):
        """Legt einen Fleck oder ein genietetes Blech auf die fertige Oberflaeche."""
        color = rgb(134, 142, 140) if plate else color
        verts, polys = [], []
        for points, _ in self.faces:
            polys.append(tuple(range(len(verts), len(verts) + len(points))))
            verts += points
        tree = beast_forms.BVHTree.FromPolygons(verts, polys)
        aim = Vector((-side, 0, 0)) if side else Vector((0, -1, 0))
        across = Vector((0, 1, 0)) if side else Vector((1, 0, 0))
        base = Vector((0, y, z)) - aim * 6 if side else Vector((y, 6, z))
        count = 10 if plate else 14
        lift = 0.012 if plate else 0.004

        def lay(u, v):
            hit = tree.ray_cast(base + Vector((0, 0, 1)) * u + across * v, aim, 20)
            if hit[0] is None:
                return None
            n = hit[1] if hit[1].dot(aim) < 0 else -hit[1]
            return hit[0] + n * lift
        ring_ = []
        for k in range(count):
            a = TAU * k / count
            if plate:
                f = 1 / max(abs(math.cos(a)), abs(math.sin(a))) * 0.92
            else:
                f = 0.78 + 0.30 * noise_at(k, wide * 91 + z * 7)
            ring_.append((math.cos(a) * f * wide / 2, math.sin(a) * f * high / 2))
        inner = [lay(u * 0.55, v * 0.55) for u, v in ring_]
        outer = [lay(u, v) for u, v in ring_]
        middle = lay(0, 0)
        if middle is None or any(p is None for p in inner + outer):
            raise ValueError("Fleck an %s liegt neben dem Blech" % self.name)
        for k in range(count):
            m = (k + 1) % count
            self.raw([middle, inner[k], inner[m]], color)
            self.raw([inner[k], outer[k], outer[m], inner[m]], mix(color, INK, 0.0 if plate else 0.10))
        if plate:
            for u, v in ((1, 1), (1, -1), (-1, 1), (-1, -1)):
                p = lay(u * wide * 0.36, v * high * 0.36)
                self.ball(p, 0.020, CHROME, 6, 4)


INK = (0.12, 0.13, 0.19)


def noise_at(k, seed):
    v = math.sin(k * 12.9898 + seed * 78.233) * 43758.5453
    return v - math.floor(v)


def pane(h):
    """Glas, nach oben heller."""
    return mix(GLASS, SHINE_GLASS, 0.62 * h * h)


def cabin(car, rings, roof, pillars, frame, front, rear):
    """Kabine: Seitenfenster zwischen den Pfosten, vor front und hinter rear liegen die schraegen Scheiben."""
    def paint(z, h, side, y):
        if z > front or z < rear:
            return pane(0.75 if z > front else 0.4) if abs(side) < 0.84 and h > 0.3 else frame
        if h > roof or h < 0.08 or any(a <= z <= b for a, b in pillars):
            return frame
        return pane(h)
    car.hull(rings, paint, 36, 0.40, 0.08)


def cockpit(tone, front, side):
    """Fuehrerhaus: Frontscheibe und je ein Seitenfenster zwischen side[0] und side[1]."""
    def paint(z, h, x, y):
        if h > 0.86 or h < 0.20 or (abs(x) > 0.80 if z > front else not side[0] < z < side[1]):
            return tone
        return pane(h)
    return paint


# ---------------------------------------------------------------- Arme Autos

def junk_body(car, pale, second):
    def paint(z, h, side, y):
        if h < 0.16:
            return COAL
        if 0.42 < h < 0.56:
            return CREAM if abs(side) > 0.8 else pale
        return pale if h > 0.5 else second
    car.hull([(-1.86, 0.44, 0.84, 0.70, 0.62), (-1.6, 0.36, 0.95, 0.80, 0.72), (-0.8, 0.34, 0.98, 0.84, 0.78), (0.4, 0.34, 0.97, 0.84, 0.78), (1.2, 0.36, 0.93, 0.80, 0.68), (1.62, 0.40, 0.84, 0.72, 0.56), (1.74, 0.44, 0.76, 0.62, 0.48)], paint)
    cabin(car, [(-1.12, 0.86, 1.02, 0.66, 0.60), (-0.86, 0.88, 1.38, 0.70, 0.56), (-0.4, 0.88, 1.47, 0.72, 0.56), (0.1, 0.88, 1.45, 0.72, 0.56), (0.42, 0.88, 1.22, 0.70, 0.58), (0.62, 0.86, 1.0, 0.66, 0.60)], 0.84, ((-1.2, -0.72), (-0.30, -0.20), (0.10, 0.18)), pale, 0.16, -0.80)


def split_face(points, axis, limit):
    """Teilt eine Flaeche an der Ebene axis = limit: (Teil darunter, Teil darueber)."""
    low, high = [], []
    for a, b in zip(points, points[1:] + points[:1]):
        p, q = a[axis] - limit, b[axis] - limit
        if p <= 0:
            low.append(a)
        if p >= 0:
            high.append(a)
        if p * q < 0:
            cut = a.lerp(b, p / (p - q))
            cut[axis] = limit
            low.append(cut)
            high.append(cut.copy())
    return low, high


def engine_bay(car, wide, back, front, floor=0.47):
    """Schneidet die Haube aus der Karosserie und baut den verrosteten Motorraum hinein.

    Oeffnung x -wide bis wide, z back bis front, Boden auf floor. Nur direkt nach Karosserie und Kabine aufrufen,
    denn geschnitten wird alles, was in der Oeffnung oberhalb von y = 0.8 liegt."""
    iron, dark, sooty = rgb(118, 104, 96), rgb(96, 54, 42), rgb(38, 32, 36)
    planes = ((0, -wide, 1), (0, wide, 0), (2, back, 1), (2, front, 0))  # Achse, Lage, welcher Teil weiter innen liegt
    shell, edges = [], []
    for points, color in car.faces:
        rest = points
        if sum(p.y for p in points) / len(points) > 0.8:
            for axis, limit, inside in planes:
                parts = split_face(rest, axis, limit)
                if len(parts[1 - inside]) > 2:
                    shell.append((parts[1 - inside], color))
                rest = parts[inside]
                if len(rest) < 3:
                    break
            else:
                for a, b in zip(rest, rest[1:] + rest[:1]):
                    if (a - b).length > 1e-5 and any(abs(a[k] - v) < 1e-5 and abs(b[k] - v) < 1e-5 for k, v, _ in planes):
                        edges.append((a, b))
                continue
            if len(rest) > 2:
                shell.append((rest, color))
            continue
        shell.append((points, color))
    car.faces = shell

    # Waende laufen genau von der Schnittkante bis zum Boden, oben ein schmaler blanker Falz
    rows = [0.0, 0.10, 0.4, 0.7, 1.0]
    for a, b in edges:
        at = lambda p, t: Vector((p.x, p.y + (floor - p.y) * t, p.z))
        for i, (t0, t1) in enumerate(zip(rows, rows[1:])):
            car.raw([at(a, t0), at(b, t0), at(b, t1), at(a, t1)], RUST if i == 0 else mix(dark, sooty, 0.25 * i))
    nx, nz = 12, 9
    car.always.append(([Vector((x, floor - 0.004, z)) for x, z in ((-wide, back), (-wide, front), (wide, front), (wide, back))], mix(sooty, INK, 0.3)))  # schliesst Luecken im Boden
    for i in range(nx):  # Boden in kleinen Feldern, bake() verwirft verdeckte
        for j in range(nz):
            x0, x1 = (-wide + 2 * wide * k / nx for k in (i, i + 1))
            z0, z1 = (back + (front - back) * k / nz for k in (j, j + 1))
            car.raw([Vector((x0, floor, z0)), Vector((x0, floor, z1)), Vector((x1, floor, z1)), Vector((x1, floor, z0))], mix(sooty, dark, 0.6 * noise_at(i, j)))

    mid, y = (back + front) / 2, floor
    for s in SIDES:  # Laengstraeger und Federdome
        car.box((s * (wide - 0.06), y + 0.07, mid), (0.09, 0.12, front - back - 0.04), dark)
        car.lathe((s * (wide - 0.10), y, mid + 0.02), (0, 1, 0), [(0, 0.095, RUST), (0.27, 0.085, RUST), (0.30, 0.055, dark), (0.33, 0.045, iron), (0.34, 0.0, iron)], 14)
        car.bar((s * (wide - 0.10) - 0.07, y + 0.425, back + 0.035), (s * (wide - 0.10) + 0.07, y + 0.425, back + 0.035), 0.018, iron, 7)  # leeres Scharnier
    # Motorblock laengs mit Zylinderkopf, Ventildeckel, Zuendkerzen und Kruemmer
    car.box((0, y + 0.13, mid - 0.05), (0.32, 0.24, 0.48), iron)
    car.box((0, y + 0.27, mid - 0.05), (0.27, 0.07, 0.46), RUST)
    car.box((0.03, y + 0.325, mid - 0.05), (0.15, 0.07, 0.42), rgb(140, 58, 44))
    for k in range(4):
        z = mid - 0.20 + 0.10 * k
        car.lathe((-0.09, y + 0.30, z), (0, 1, 0), [(0, 0.017, CREAM), (0.035, 0.015, CREAM), (0.045, 0.0, iron)], 8)
        car.tube([(-0.09, y + 0.34, z), (-0.17, y + 0.34, z - 0.01), (-0.22, y + 0.20, mid - 0.10 + 0.03 * k)], 0.009, RUBBER, 5)
        car.tube([(0.13, y + 0.25, z), (0.21, y + 0.24, z), (0.23, y + 0.10, z - 0.02)], 0.024, RUST if k % 2 else dark, 7)
    car.lathe((-0.23, y + 0.10, mid - 0.055), (0, 1, 0), [(0, 0.05, sooty), (0.09, 0.05, RUST), (0.10, 0.035, RUST), (0.12, 0.0, iron)], 12)  # Verteiler
    car.lathe((0.04, y + 0.355, mid - 0.12), (0, 1, 0), [(0, 0.045, sooty), (0.02, 0.10, RUST), (0.065, 0.10, RUST), (0.075, 0.03, iron), (0.09, 0.0, iron)], 18)  # Luftfilter
    # Luefter und Kuehler vorne
    car.lathe((0, y + 0.17, mid + 0.19), (0, 0, 1), [(0, 0.075, sooty), (0.02, 0.075, iron), (0.03, 0.055, sooty), (0.045, 0.03, iron), (0.05, 0.0, iron)], 14)
    for k in range(4):
        a = TAU * k / 4 + 0.4
        car.box((0.075 * math.cos(a), y + 0.17 + 0.075 * math.sin(a), mid + 0.235), (0.12, 0.045, 0.012), dark, (0, 0, a))
    car.box((0, y + 0.18, front - 0.07), (0.60, 0.32, 0.055), dark)
    for k in range(9):
        car.box((-0.24 + 0.06 * k, y + 0.17, front - 0.102), (0.013, 0.25, 0.012), iron)
    car.lathe((0.16, y + 0.335, front - 0.07), (0, 1, 0), [(0, 0.032, iron), (0.025, 0.032, iron), (0.03, 0.0, iron)], 10)
    # Batterie, Wasserbehaelter und Schlaeuche
    car.box((-wide + 0.16, y + 0.13, back + 0.13), (0.17, 0.18, 0.18), COAL)
    for z, tone in ((0.08, RED), (0.18, TEAL)):
        car.lathe((-wide + 0.16, y + 0.215, back + z), (0, 1, 0), [(0, 0.018, tone), (0.025, 0.018, tone), (0.03, 0.0, tone)], 8)
    car.tube([(-wide + 0.16, y + 0.24, back + 0.08), (-wide + 0.24, y + 0.31, back + 0.10), (-0.17, y + 0.28, back + 0.16)], 0.011, mix(RED, dark, 0.35), 6)
    car.ball((wide - 0.15, y + 0.17, back + 0.12), (0.075, 0.09, 0.085), rgb(176, 168, 142), 12, 8)
    car.lathe((wide - 0.15, y + 0.25, back + 0.12), (0, 1, 0), [(0, 0.03, TEAL), (0.03, 0.03, TEAL), (0.034, 0.0, TEAL)], 10)
    car.tube([(-0.20, y + 0.28, front - 0.09), (-0.22, y + 0.33, front - 0.19), (-0.12, y + 0.30, mid + 0.16)], 0.028, RUBBER, 8)
    car.tube([(0.22, y + 0.10, front - 0.10), (0.26, y + 0.12, front - 0.21), (0.14, y + 0.12, mid + 0.14)], 0.026, RUBBER, 8)
    car.tube([(wide - 0.15, y + 0.12, back + 0.20), (0.27, y + 0.30, mid - 0.06), (0.24, y + 0.29, mid + 0.12), (0.12, y + 0.27, mid + 0.17)], 0.013, RUBBER, 6)


def junk_car(hood=True):
    car = Car("junkCar" if hood else "junkCarNoHood")
    junk_body(car, SAGE, mix(SAGE, COAL, 0.22))
    if not hood:
        car.salt = sum(map(ord, "junkCar")) % 97  # gleiche Lackmaserung wie das Original
        engine_bay(car, 0.51, 0.71, 1.47)
    hubs = [(-0.80, 1.15), (0.80, 1.15), (-0.80, -1.15), (0.80, -1.15)]
    for i, (x, z) in enumerate(hubs):
        car.fender(x * 0.96, 0.33, z, 0.40, 0.17, RUST if i == 1 else mix(SAGE, COAL, 0.12), lip=CHROME if i % 2 == 0 else RUST)
        if i == 3:  # Hier fehlt ein Rad, ein Holzklotz stuetzt den Wagen
            car.box((x, 0.17, z), (0.40, 0.32, 0.40), rgb(168, 118, 70))
            car.box((x, 0.36, z), (0.30, 0.08, 0.26), rgb(146, 98, 58), (0, 0.4, 0))
        else:
            car.wheel(x, 0.31, z, 0.31, 0.13, RUST, rgb(178, 166, 140), flat=0.16 if i == 0 else 0.05)
    car.lamp((0.55, 0.76, 1.70), 0.19, SAGE, RUST)
    car.bumper(1.84, 0.46, 0.84, CHROME, tilt=0.05)
    car.bumper(-1.92, 0.50, 0.80, RUST, tilt=-0.03)
    car.smile(0.63, 1.80, 0.30, -0.10, INK)
    # Kuehlergrill mit fehlenden Staeben, Haube mit Klebeband und Fluegelmutter
    for k in (-3, -2, 0, 3):
        car.bar((k * 0.07, 0.70, 1.765), (k * 0.07, 0.80, 1.72), 0.012, CHROME, 6)
    if hood:
        car.sheet_metal(0, 0.10, 1.05, 0.62, 0.50, 0, True)
    car.patches([(1, 0.70, -0.05, 0.34, 0.20, False), (-1, 0.66, 0.35, 0.30, 0.22, False), (1, 0.62, 0.45, 0.30, 0.22, True), (-1, 0.72, -0.45, 0.36, 0.20, True)])
    if hood:
        car.sheet_metal(0, -0.30, 0.86, 0.34, 0.30, rgb(104, 58, 44), False)
    car.sheet_metal(0, 0.32, -1.40, 0.36, 0.40, rgb(164, 98, 58), False)
    for s in SIDES:
        car.handle(s * 0.80, 0.86, -0.18)
    car.tube([(-0.42, 0.34, -1.6), (-0.42, 0.28, -1.95), (-0.42, 0.24, -2.0)], 0.05, RUST, 8)
    car.tube([(0.62, 1.0, 0.55), (0.70, 1.28, 0.50), (0.64, 1.42, 0.46)], 0.010, CHROME, 5)  # verbogene Antenne
    # Flickendecke auf dem Dach, mit Riemen festgezurrt
    car.hull([(-0.62, 1.44, 1.53, 0.42, 0.40), (0.02, 1.44, 1.53, 0.42, 0.40)], lambda z, h, x, y: LEATHER if x < -0.33 else MUSTARD if x < 0.33 else TEAL, 24)
    car.stitches([(-0.13, 1.545, -0.6), (-0.13, 1.545, 0.0)], CREAM, 0.007, 0.07)
    car.stitches([(0.13, 1.545, -0.6), (0.13, 1.545, 0.0)], CREAM, 0.007, 0.07)
    # Riss in der Scheibe
    for k in range(5):
        a = 0.7 + 1.25 * k
        car.bar((-0.2, 1.16, 0.53), (-0.2 + 0.2 * math.cos(a), 1.16 + 0.11 * math.sin(a), 0.53 - 0.09 * math.sin(a)), 0.006, WHITE, 4)


def tow_car():
    """Beschaedigter Abschleppwagen: Auf der Haube sitzt die Winde (towWinch), hinten ein kleiner Kranbalken."""
    car = Car("towCar")
    junk_body(car, rgb(206, 118, 66), rgb(150, 82, 52))
    for i, (x, z) in enumerate([(-0.80, 1.15), (0.80, 1.15), (-0.80, -1.15), (0.80, -1.15)]):
        car.fender(x * 0.96, 0.33, z, 0.40, 0.17, rgb(96, 116, 118) if i == 0 else rgb(170, 94, 56), lip=CHROME if i != 2 else RUST)
        car.wheel(x, 0.31, z, 0.31, 0.13, RUST if i % 3 else CHROME, CREAM, flat=0.14 if i == 1 else 0.04)
    car.lamp((0.55, 0.76, 1.70), 0.19, rgb(206, 118, 66), RUST)
    car.bumper(1.86, 0.44, 0.88, CHROME, r=0.07, tilt=-0.06)
    car.smile(0.62, 1.80, 0.28, -0.05, INK)
    car.patches([(1, 0.68, 0.1, 0.40, 0.24, True), (-1, 0.70, -0.1, 0.36, 0.24, False), (-1, 0.62, 0.42, 0.26, 0.22, True), (1, 0.72, -0.5, 0.30, 0.18, False), (0, -0.36, -1.45, 0.30, 0.36, False)])
    # Eingedrueckte Seite: Pflaster aus Blech, Warnstreifen und Rundumleuchte
    car.hull([(-0.34, 1.46, 1.53, 0.52, 0.50), (-0.18, 1.46, 1.53, 0.52, 0.50)], lambda z, h, x, y: MUSTARD if math.floor(x * 5) % 2 else COAL, 20)
    car.ball((0.0, 1.58, -0.26), (0.12, 0.11, 0.12), EMBER, 12, 8)
    car.torus((0, 1.52, -0.26), (0, 1, 0), 0.12, 0.022, CHROME, 14, 6)
    for s in SIDES:
        car.handle(s * 0.80, 0.86, -0.18)
        car.bar((s * 0.46, 0.92, -1.62), (s * 0.10, 1.62, -1.95), 0.045, MUSTARD, 8)
        car.bar((s * 0.40, 0.92, -1.0), (s * 0.10, 1.60, -1.93), 0.035, COAL, 8)
    car.ball((0, 1.62, -1.95), 0.10, COAL, 10, 7)
    car.tube([(0, 1.60, -1.99), (0, 1.25, -2.02), (0, 1.12, -2.0), (0.06, 1.05, -1.99), (0.02, 0.99, -1.98), (-0.05, 1.05, -1.98)], 0.018, CHROME, 6)
    # Sockel der Winde
    car.box((0, 0.955, 1.10), (0.52, 0.10, 0.42), COAL)


def tow_winch():
    """Abschusswinde, Drehpunkt in der Mitte der Trommel, Rohr nach vorne."""
    gun = Car("towWinch")
    gun.lathe((0, 0, 0), (1, 0, 0), [(-0.22, 0.0, COAL), (-0.22, 0.20, COAL), (-0.17, 0.20, COAL), (-0.16, 0.13, CHROME), (0.16, 0.13, CHROME), (0.17, 0.20, COAL), (0.22, 0.20, COAL), (0.22, 0.0, COAL)], 20)
    for k in range(6):
        gun.torus((-0.125 + 0.05 * k, 0, 0), (1, 0, 0), 0.135, 0.024, rgb(170, 160, 140), 18, 6)
    for s in SIDES:
        gun.box((s * 0.24, -0.05, 0.02), (0.05, 0.30, 0.26), MUSTARD)
        gun.ball((s * 0.275, 0, 0), 0.05, CHROME, 9, 6)
    gun.lathe((0, 0.02, 0.10), (0, 0, 1), [(0, 0.0, COAL), (0, 0.10, COAL), (0.10, 0.115, MUSTARD), (0.42, 0.10, MUSTARD), (0.44, 0.135, COAL), (0.54, 0.135, COAL), (0.55, 0.085, COAL), (0.40, 0.07, INK), (0.38, 0.0, INK)], 18)
    gun.torus((0, 0.02, 0.32), (0, 0, 1), 0.108, 0.014, CHROME, 16, 6)
    gun.port((0, 0.145, 0.24), (0, 1, 0), 0.035, HOT)


def tow_hook():
    """Haken am Seil, Oese im Ursprung, Spitze nach vorne."""
    hook = Car("towHook")
    hook.torus((0, 0, 0.0), (1, 0, 0), 0.07, 0.026, CHROME, 16, 8)
    hook.lathe((0, 0, 0.06), (0, 0, 1), [(0, 0.03, CHROME), (0.02, 0.06, RED), (0.16, 0.06, RED), (0.18, 0.04, CHROME)], 14)
    hook.tube([(0, 0, 0.22), (0, 0.02, 0.34), (0, -0.05, 0.48), (0, -0.17, 0.50), (0, -0.25, 0.41), (0, -0.23, 0.31), (0, -0.18, 0.28)], [0.046, 0.050, 0.054, 0.052, 0.044, 0.032, 0.008], CHROME, 10)
    hook.tube([(0, 0, 0.30), (0, -0.10, 0.31), (0, -0.19, 0.30)], 0.012, COAL, 6)


def junk_van():
    car = Car("junkVan")
    top, low = SAND, rgb(104, 124, 132)
    def paint(z, h, side, y):
        if h < 0.08:
            return COAL
        if 0.80 < y < 0.90 and abs(side) > 0.7:
            return CREAM
        if 1.04 < z < 1.60 and h > 0.7 and abs(side) < 0.84 and y > 1.14:
            return pane(0.75)
        if abs(side) > 0.85 and 1.10 < y < 1.50 and (0.36 < z < 0.92 or -0.44 < z < 0.20 or -1.28 < z < -0.62):
            return pane((y - 1.1) / 0.4)
        return top if y > 0.86 and z < 1.72 else low
    car.hull([(-1.88, 0.44, 1.58, 0.80, 0.72), (-1.7, 0.36, 1.74, 0.88, 0.78), (-0.6, 0.34, 1.80, 0.90, 0.78), (0.7, 0.34, 1.78, 0.90, 0.78), (1.2, 0.35, 1.62, 0.88, 0.72), (1.62, 0.36, 1.28, 0.86, 0.72), (1.90, 0.40, 1.08, 0.80, 0.70), (1.97, 0.44, 1.02, 0.74, 0.66)], paint, 32)
    for i, (x, z) in enumerate([(-0.80, 1.25), (0.80, 1.25), (-0.80, -1.2), (0.80, -1.2)]):
        car.fender(x * 0.98, 0.35, z, 0.43, 0.16, low if i != 1 else RUST, lip=CHROME if i % 3 else RUST)
        car.wheel(x, 0.35, z, 0.35, 0.13, RUST, rgb(178, 166, 140), flat=0.12 if i == 1 else 0.04)
    car.lamp((0.60, 0.97, 1.95), 0.20, low, RUST)
    car.bumper(2.0, 0.46, 0.88, RUST, r=0.06, tilt=0.03)
    car.bumper(-1.96, 0.48, 0.84, CHROME)
    car.smile(0.70, 2.02, 0.32, -0.10, INK)
    car.patches([(1, 0.62, 0.0, 0.50, 0.24, False), (-1, 0.66, 0.2, 0.44, 0.28, True), (1, 0.72, -1.55, 0.26, 0.30, True), (-1, 0.62, -0.5, 0.36, 0.22, False)])
    for s in SIDES:
        car.handle(s * 0.92, 0.92, 0.30)
        car.tube([(s * 0.86, 1.18, 1.18), (s * 0.99, 1.22, 1.22), (s * 0.99, 1.34, 1.22)], 0.014, CHROME, 6)
        car.ball((s * 0.99, 1.38, 1.21), (0.035, 0.09, 0.07), CHROME, 9, 6)
    # Gepaecktraeger mit Koffern, Decke und Seil
    for s in SIDES:
        car.bar((s * 0.62, 1.86, -1.5), (s * 0.62, 1.86, 0.6), 0.024, CHROME)
        for z in (-1.3, -0.4, 0.4):
            car.bar((s * 0.62, 1.74, z), (s * 0.62, 1.86, z), 0.018, CHROME, 6)
    for x, y, z, size, tone, turn in ((-0.26, 1.98, -0.9, (0.62, 0.26, 0.78), LEATHER, 0.1), (0.34, 1.96, -0.86, (0.42, 0.22, 0.56), TEAL, -0.12), (0.02, 1.98, 0.06, (0.86, 0.26, 0.50), rgb(186, 92, 58), 0.05)):
        car.box((x, y, z), size, tone, (0, turn, 0))
        for s in SIDES:
            car.box((x + s * size[0] * 0.28, y, z), (0.045, size[1] * 1.05, size[2] * 1.03), mix(tone, INK, 0.45), (0, turn, 0))
        car.box((x, y + 0.02, z + size[2] * 0.52), (0.10, 0.05, 0.03), MUSTARD, (0, turn, 0))
    car.tube([(-0.62, 1.86, -0.4), (-0.3, 2.13, -0.36), (0.3, 2.13, -0.30), (0.62, 1.86, -0.3)], 0.014, CREAM, 6)
    car.tube([(0.5, 0.34, -1.75), (0.5, 0.28, -2.0)], 0.05, RUST, 8)


def little_car(hood=True):
    car = Car("littleCar" if hood else "littleCarNoHood")
    def paint(z, h, side, y):
        if h < 0.14:
            return COAL
        if 0.46 < h < 0.55 and abs(side) > 0.7:
            return CREAM
        return RED if h < 0.5 else rgb(236, 96, 54)
    car.hull([(-1.84, 0.42, 0.86, 0.70, 0.60), (-1.55, 0.34, 0.98, 0.82, 0.72), (-0.6, 0.32, 1.02, 0.86, 0.78), (0.6, 0.32, 1.02, 0.86, 0.78), (1.4, 0.34, 0.96, 0.80, 0.66), (1.78, 0.40, 0.84, 0.68, 0.54)], paint)
    cabin(car, [(-1.18, 0.92, 1.08, 0.68, 0.62), (-0.92, 0.94, 1.42, 0.74, 0.60), (-0.3, 0.94, 1.52, 0.76, 0.60), (0.3, 0.94, 1.48, 0.76, 0.60), (0.66, 0.94, 1.24, 0.74, 0.62), (0.88, 0.92, 1.06, 0.70, 0.64)], 0.82, ((-1.2, -0.80), (-0.22, -0.12), (0.28, 0.38)), CREAM, 0.36, -0.88)
    if not hood:
        car.salt = sum(map(ord, "littleCar")) % 97
        engine_bay(car, 0.51, 0.97, 1.57, 0.49)
    for x in (-0.82, 0.82):
        for z in (1.16, -1.16):
            car.fender(x * 0.97, 0.38, z, 0.46, 0.17, RED, lip=CHROME)
            car.wheel(x, 0.386, z, 0.386, 0.15)
    car.lamp((0.55, 0.74, 1.84), 0.19, RED)
    car.bumper(1.94, 0.47, 0.90)
    car.bumper(-1.90, 0.47, 0.88)
    car.smile(0.62, 1.86, 0.28, -0.05, INK)
    for s in SIDES:
        car.handle(s * 0.84, 0.90, -0.16)
        car.ball((s * 0.52, 0.72, -1.86), (0.11, 0.09, 0.05), EMBER, 10, 7)
        car.torus((s * 0.52, 0.72, -1.87), (0, 0, 1), 0.10, 0.016, CHROME, 14, 6)
        car.tube([(s * 0.40, 1.50, -0.7), (s * 0.40, 1.56, -0.68), (s * 0.40, 1.56, 0.12), (s * 0.40, 1.50, 0.15)], 0.016, CHROME, 6)
    car.box((-0.1, 1.60, -0.42), (0.50, 0.14, 0.40), LEATHER)
    car.box((-0.1, 1.60, -0.42), (0.06, 0.15, 0.42), MUSTARD)
    car.patches([(1, 0.66, 0.2, 0.26, 0.18, True), (-1, 0.64, -0.2, 0.28, 0.16, False)])


def big_rig():
    car = Car("bigRig")
    car.hull([(-2.92, 0.52, 0.94, 0.92, 0.92), (2.7, 0.52, 0.94, 0.92, 0.92)], lambda z, h, s, y: COAL, 24, 0.35, 0.4)
    def crate(z, h, side, y):
        if 1.80 < y < 2.16 and abs(side) > 0.8:
            return CREAM if y > 1.90 else rgb(224, 152, 60)
        return rgb(112, 136, 142) if math.floor((z + 4) * 4.5) % 2 else rgb(96, 120, 128)
    car.hull([(-3.0, 0.92, 2.90, 1.08, 1.02), (-2.86, 0.84, 3.0, 1.14, 1.08), (0.86, 0.84, 3.0, 1.14, 1.08), (0.98, 0.92, 2.90, 1.08, 1.02)], crate, 32, 0.30, 0.22)
    def cab(z, h, side, y):
        if h < 0.12:
            return COAL
        if 1.66 < y < 1.76 and (z < 2.5 or abs(side) > 0.8):
            return CREAM
        if 1.80 < y < 2.42 and (z > 2.6 and abs(side) < 0.86 or abs(side) > 0.85 and 1.45 < z < 2.36):
            return pane((y - 1.8) / 0.62)
        return MUSTARD if y > 2.50 else TEAL
    car.hull([(1.12, 0.70, 2.66, 1.04, 0.96), (1.24, 0.62, 2.80, 1.10, 1.0), (2.3, 0.60, 2.82, 1.12, 0.98), (2.72, 0.60, 2.66, 1.10, 0.94), (2.90, 0.64, 2.44, 1.06, 0.92), (2.95, 0.70, 2.30, 1.0, 0.88)], cab, 32, 0.34)
    for x in (-1.0, 1.0):
        for z in (2.0, -1.45, -2.45):
            car.fender(x * 1.0, 0.54, z, 0.60, 0.22, TEAL if z > 0 else COAL, 0.15, PI - 0.15, lip=CHROME)
            car.wheel(x, 0.53, z, 0.53, 0.19)
        s = 1 if x > 0 else -1
        car.tube([(s * 1.10, 0.9, 1.16), (s * 1.16, 1.3, 1.16), (s * 1.16, 3.1, 1.16), (s * 1.16, 3.22, 1.08)], 0.075, CHROME, 12)
        car.tube([(s * 1.05, 2.0, 2.66), (s * 1.24, 2.05, 2.70), (s * 1.24, 1.75, 2.70)], 0.02, CHROME, 6)
        car.box((s * 1.24, 1.90, 2.71), (0.05, 0.40, 0.20), CHROME)
        car.handle(s * 1.10, 1.42, 1.62)
    car.lamp((0.76, 1.24, 2.90), 0.25, TEAL)
    for k in range(-4, 5):
        tall = 0.36 * math.sqrt(1 - (k / 5.2) ** 2)
        car.bar((k * 0.075, 1.36 - tall, 3.0), (k * 0.075, 1.36 + tall, 3.0), 0.020, CHROME, 7)
    car.torus((0, 1.36, 3.0), (0, 0, 1), 0.38, 0.035, CHROME, 22, 8)
    car.bumper(3.0, 0.70, 1.12, r=0.09)
    car.smile(0.90, 3.03, 0.34, -0.06, INK)
    for k in range(5):  # Dachlampen
        car.ball((0.36 * (k - 2), 2.86, 2.36), (0.07, 0.06, 0.07), HOT, 9, 6)
    car.sheet_metal(1, 1.5, -1.0, 0.70, 0.60, 0, True)
    car.sheet_metal(-1, 2.3, -1.8, 0.70, 0.56, 0, True)


def motor_bike():
    car = Car("motorBike")
    for z in (0.80, -0.80):
        car.wheel(0, 0.345, z, 0.345, 0.095, CHROME, CREAM)
        car.fender(0.0001, 0.345, z, 0.40, 0.10, RED, 0.5 if z > 0 else -0.1, PI - 0.3 if z > 0 else PI - 0.7, 0.03, CHROME)
    for s in SIDES:
        car.tube([(s * 0.13, 0.35, 0.80), (s * 0.13, 0.72, 0.68), (s * 0.13, 1.22, 0.48)], 0.036, CHROME, 9)
        car.tube([(s * 0.13, 0.35, -0.80), (s * 0.15, 0.40, -0.30), (s * 0.13, 0.46, 0.24)], 0.040, COAL, 8)
        car.tube([(s * 0.14, 0.38, -0.74), (s * 0.15, 0.62, -0.52), (s * 0.14, 0.88, -0.38)], 0.036, CHROME, 8)
        for k in range(4):
            car.torus((s * 0.145, 0.50 + 0.08 * k, -0.62 + 0.055 * k), (0, 0.85, 0.5), 0.050, 0.013, RED, 12, 6)
        car.tube([(s * 0.10, 1.21, 0.50), (s * 0.26, 1.24, 0.46), (s * 0.40, 1.19, 0.34)], 0.026, CHROME, 8)
        car.tube([(s * 0.29, 1.23, 0.44), (s * 0.41, 1.185, 0.33)], 0.040, RUBBER, 9)
        car.ball((s * 0.12, 0.56, 0.02), (0.13, 0.17, 0.15), rgb(120, 136, 142), 12, 9)
        for k in range(4):
            car.torus((s * 0.12, 0.48 + 0.055 * k, 0.02), (0, 1, 0), 0.145, 0.012, CHROME, 16, 6)
        car.tube([(s * 0.20, 0.50, 0.12), (s * 0.24, 0.32, 0.02), (s * 0.24, 0.31, -0.5), (s * 0.24, 0.42, -0.98)], [0.036, 0.04, 0.05, 0.062], CHROME, 10)
    car.loft([((0, 0.92, -0.20), 0.08, 0.08, MUSTARD), ((0, 0.95, 0.0), 0.19, 0.16, MUSTARD), ((0, 0.98, 0.22), 0.21, 0.19, MUSTARD), ((0, 1.02, 0.42), 0.13, 0.13, MUSTARD), ((0, 1.03, 0.50), 0.06, 0.06, MUSTARD)], 16)
    car.lathe((0, 1.14, 0.18), (0, 1, 0), [(0, 0.05, CHROME), (0.035, 0.05, CHROME), (0.04, 0.0, CHROME)], 14)
    car.loft([((0, 0.86, -0.76), 0.10, 0.045, LEATHER), ((0, 0.88, -0.62), 0.19, 0.075, LEATHER), ((0, 0.86, -0.34), 0.18, 0.075, LEATHER), ((0, 0.89, -0.12), 0.10, 0.06, LEATHER)], 16)
    car.stitches([(-0.12, 0.952, -0.62), (0, 0.968, -0.62), (0.12, 0.952, -0.62)], CREAM, 0.005, 0.04)
    car.stitches([(-0.12, 0.932, -0.36), (0, 0.944, -0.36), (0.12, 0.932, -0.36)], CREAM, 0.005, 0.04)
    car.lamp((0, 1.02, 0.66), 0.17, RED, deep=0.11)
    car.box((0.0, 0.72, -0.92), (0.22, 0.05, 0.10), COAL)
    car.ball((0, 0.76, -1.0), (0.06, 0.05, 0.04), EMBER, 9, 6)
    car.sheet_metal(1, 0.98, 0.18, 0.16, 0.12, 0, True)


def ride_toy():
    car = Car("rideToy")
    for x in (-0.196, 0.196):
        for z in (0.295, -0.295):
            car.wheel(x, 0.118, z, 0.118, 0.05, CREAM, MUSTARD)
    car.hull([(-0.46, 0.12, 0.27, 0.14, 0.12), (-0.36, 0.08, 0.31, 0.20, 0.18), (0, 0.08, 0.27, 0.20, 0.18), (0.30, 0.08, 0.35, 0.20, 0.17), (0.40, 0.11, 0.33, 0.16, 0.13)], lambda z, h, s, y: CREAM if 0.42 < h < 0.56 else RED, 24, 0.55, 0.05)
    car.box((0, 0.285, -0.12), (0.24, 0.05, 0.26), LEATHER)
    car.box((0, 0.36, -0.27), (0.24, 0.16, 0.05), LEATHER, (0.2, 0, 0))
    car.bar((0, 0.30, 0.20), (0, 0.47, 0.13), 0.016, CHROME)
    car.torus((0, 0.475, 0.125), (0, 0.9, -0.4), 0.085, 0.017, CREAM, 18, 7)
    car.lamp((0.109, 0.27, 0.395), 0.052, RED, deep=0.05)
    car.smile(0.17, 0.425, 0.08, -0.02, INK, 0.015, 0.010)
    car.tube([(0, 0.18, -0.46), (0, 0.26, -0.52), (0, 0.30, -0.47)], 0.012, CHROME, 6)


def junk_plane():
    car = Car("junkPlane")
    skin, wing = rgb(196, 158, 92), rgb(170, 82, 58)
    def paint(z, h, side, y):
        if -0.9 < z < -0.75 or 1.2 < z < 1.34:
            return CREAM
        return skin if h > 0.32 else mix(skin, COAL, 0.25)
    car.hull([(-2.36, 0.92, 1.04, 0.05, 0.05), (-2.0, 0.80, 1.14, 0.17, 0.15), (-1.0, 0.56, 1.32, 0.40, 0.36), (0.2, 0.46, 1.42, 0.50, 0.45), (1.2, 0.48, 1.40, 0.48, 0.44), (1.62, 0.54, 1.34, 0.42, 0.40)], paint, 28, 0.72, 0.16)
    car.lathe((0, 0.95, 1.60), (0, 0, 1), [(0, 0.44, CHROME), (0.06, 0.46, CHROME), (0.14, 0.44, CHROME), (0.16, 0.36, COAL), (0.12, 0.0, COAL)], 24)
    for k in range(9):
        a = TAU * k / 9
        car.ball((0.30 * math.cos(a), 0.95 + 0.30 * math.sin(a), 1.73), (0.05, 0.05, 0.06), rgb(120, 136, 142), 8, 5)
    for y, wide, tone in ((1.02, 2.28, wing), (1.74, 1.86, rgb(140, 66, 52))):
        rib = 8
        for s in SIDES:
            points = []
            for i in range(rib + 1):
                q = i / rib
                points.append(((s * (0.05 + (wide - 0.05) * q), y + 0.05 * q, 0.55), 0.43 * (1 - 0.32 * q ** 4), 0.05, tone if (i + (s > 0)) % 4 else CREAM))
            # Fluegel entlang x: rx ist hier die Tiefe
            car.loft(points, 14)
        for s in SIDES:
            for i in range(1, 6):
                x = s * wide * i / 6
                car.stitches([(x, y + 0.055 + 0.05 * i / 6, 0.24), (x, y + 0.055 + 0.05 * i / 6, 0.84)], CREAM, 0.007, 0.09)
    for s in SIDES:
        for z in (0.32, 0.80):
            car.tube([(s * 1.3, 1.04, z), (s * 1.3, 1.76, z)], 0.028, CHROME, 8)
            car.tube([(s * 0.34, 1.32, z), (s * 0.44, 1.74, z)], 0.024, CHROME, 7)
        car.bar((s * 1.3, 1.06, 0.32), (s * 1.3, 1.74, 0.80), 0.008, COAL, 5)
        car.tube([(s * 0.30, 0.60, 0.75), (s * 0.60, 0.26, 0.82)], 0.036, CHROME, 8)
        car.wheel(s * 0.64, 0.24, 0.82, 0.24, 0.08, RUST, CREAM)
        car.loft([((s * 0.05, 1.0, -2.12), 0.24, 0.035, wing), ((s * 0.6, 1.02, -2.16), 0.22, 0.032, wing), ((s * 1.0, 1.03, -2.20), 0.13, 0.022, wing)], 12)
    car.sheet([(0, 0.98, -1.95), (0, 1.40, -2.12), (0, 1.70, -2.30), (0, 1.74, -2.42), (0, 1.40, -2.45), (0, 0.98, -2.42)], wing, 0.035, 0)
    car.torus((0, 1.38, -0.45), (0, 1, 0), 0.26, 0.05, LEATHER, 20, 8)
    car.ball((0, 1.36, -0.45), (0.23, 0.04, 0.23), COAL, 12, 6)
    car.tube([(-0.2, 1.40, -0.18), (-0.12, 1.60, -0.14), (0.12, 1.60, -0.14), (0.2, 1.40, -0.18)], 0.016, CHROME, 7)
    car.smile(0.70, 1.80, 0.18, -0.06, INK)
    car.patches([(1, 0.95, -0.3, 0.36, 0.26, True), (-1, 0.92, 0.0, 0.40, 0.28, True), (1, 0.90, 0.5, 0.30, 0.20, False)])


def plane_prop():
    prop = Car("planeProp")
    # Die Nabe ist ein Ring um das Auge (Lid 0,35 m), so schneidet kein Blatt hinein
    prop.lathe((0, 0, 0), (0, 0, 1), [(-0.05, 0.375, CHROME), (-0.05, 0.43, CHROME), (0.0, 0.445, CHROME), (0.05, 0.43, CHROME), (0.05, 0.375, CHROME), (-0.05, 0.375, CHROME)], 32)
    wood = rgb(150, 96, 56)
    for s in SIDES:
        prop.loft([((s * 0.42, 0, 0), 0.035, 0.035, wood), ((s * 0.56, 0.01 * s, 0), 0.018, 0.065, wood), ((s * 0.82, 0, 0), 0.014, 0.070, wood), ((s * 0.94, 0, 0), 0.012, 0.058, CREAM), ((s * 1.02, 0, 0), 0.006, 0.02, CREAM)], 10)


# ---------------------------------------------------------------- Reiche Autos

def racer(name, body, stripe, wing):
    car = Car(name)
    def paint(z, h, side, y):
        if h < 0.12:
            return COAL
        if h > 0.86 and 0.16 < abs(side) < 0.36:
            return stripe
        if 0.40 < h < 0.50 and abs(side) > 0.85 and -0.8 < z < 0.8:
            return stripe
        return body
    car.hull([(-2.08, 0.30, 0.78, 0.80, 0.70), (-1.9, 0.24, 0.86, 0.90, 0.80), (-1.2, 0.20, 0.86, 0.92, 0.82), (0, 0.20, 0.80, 0.90, 0.82), (0.9, 0.20, 0.78, 0.92, 0.80), (1.6, 0.21, 0.64, 0.90, 0.74), (2.05, 0.24, 0.50, 0.82, 0.62), (2.18, 0.28, 0.42, 0.70, 0.54)], paint, 32, 0.46)
    cabin(car, [(-1.62, 0.76, 0.86, 0.58, 0.50), (-1.1, 0.78, 1.10, 0.66, 0.50), (-0.55, 0.78, 1.21, 0.68, 0.50), (0.0, 0.78, 1.19, 0.68, 0.50), (0.5, 0.78, 0.98, 0.66, 0.54), (0.88, 0.76, 0.84, 0.62, 0.56)], 0.86, ((-1.7, -0.62), (-0.34, -0.26)), body, 0.04, -0.66)
    for x in (-0.84, 0.84):
        for z in (1.30, -1.25):
            car.fender(x * 1.0, 0.36, z, 0.42, 0.19, body, 0.12, PI - 0.12, 0.045, CHROME)
            car.wheel(x, 0.36, z, 0.36, 0.17, CHROME, COAL, spokes=6)
        s = 1 if x > 0 else -1
        car.ball((s * 0.60, 0.66, -2.10), (0.20, 0.05, 0.04), EMBER, 12, 7)
        car.lathe((s * 0.34, 0.33, -2.06), (0, 0, -1), [(0, 0.07, CHROME), (0.14, 0.08, CHROME), (0.15, 0.055, INK), (0.05, 0.0, INK)], 14)
        car.tube([(s * 0.66, 0.86, 0.55), (s * 0.84, 0.92, 0.48)], 0.02, body, 7)
        car.ball((s * 0.92, 0.94, 0.45), (0.10, 0.06, 0.07), body, 12, 8)
        car.box((s * 0.93, 0.52, -0.62), (0.03, 0.14, 0.30), COAL)
        for k in range(3):
            car.box((s * 0.945, 0.48 + 0.045 * k, -0.62), (0.02, 0.016, 0.28), CHROME)
    car.lamp((0.60, 0.60, 2.03), 0.165, body, deep=0.18)
    if wing:
        car.loft([((-0.92, 1.22, -1.93), 0.18, 0.02, COAL), ((0, 1.25, -1.95), 0.21, 0.028, body), ((0.92, 1.22, -1.93), 0.18, 0.02, COAL)], 14)
        for s in SIDES:
            car.tube([(s * 0.52, 0.80, -1.80), (s * 0.54, 1.06, -1.92), (s * 0.54, 1.22, -1.94)], 0.03, CHROME, 8)
            car.box((s * 0.93, 1.22, -1.94), (0.03, 0.18, 0.42), stripe)
    else:  # Kuehlerfigur und Zierleiste des Luxuswagens
        car.lathe((0, 0.66, 1.62), (0, 1, 0), [(0, 0.05, MUSTARD), (0.03, 0.02, MUSTARD), (0.09, 0.02, MUSTARD)], 12)
        car.sheet([(0, 0.74, 1.64), (0, 0.84, 1.56), (0, 0.80, 1.46), (0, 0.74, 1.54)], MUSTARD, 0.014, 0)
        for s in SIDES:
            car.tube([(s * 0.935, 0.60, 0.85), (s * 0.935, 0.62, 0), (s * 0.93, 0.62, -0.8)], 0.014, MUSTARD, 7)
    car.loft([((-0.9, 0.22, 2.12), 0.10, 0.022, COAL), ((0, 0.20, 2.24), 0.12, 0.026, COAL), ((0.9, 0.22, 2.12), 0.10, 0.022, COAL)], 10)
    car.smile(0.36, 2.23, 0.36, 0.09, CREAM, 0.06, 0.028)


def jet_plane():
    car = Car("jetPlane")
    white, gold = rgb(240, 240, 236), rgb(246, 180, 52)
    def paint(z, h, side, y):
        if 0.36 < h < 0.44:
            return gold
        return white if h > 0.4 else rgb(204, 214, 222)
    car.hull([(-2.62, 0.96, 1.18, 0.08, 0.07), (-2.1, 0.78, 1.34, 0.30, 0.28), (-1.0, 0.58, 1.46, 0.46, 0.42), (0.6, 0.55, 1.47, 0.49, 0.44), (1.6, 0.62, 1.40, 0.42, 0.38), (2.10, 0.74, 1.30, 0.30, 0.28)], paint, 28, 0.80, 0.18)
    cabin(car, [(-0.36, 1.38, 1.46, 0.22, 0.18), (-0.1, 1.34, 1.60, 0.30, 0.20), (0.5, 1.30, 1.62, 0.32, 0.20), (0.95, 1.28, 1.46, 0.28, 0.20), (1.15, 1.28, 1.36, 0.20, 0.16)], 0.97, ((0.28, 0.36),), white, 0.50, -0.2)
    for s in SIDES:
        car.loft([((s * 0.30, 0.94, 0.12), 0.72, 0.06, gold), ((s * 1.2, 0.97, -0.24), 0.48, 0.05, gold), ((s * 2.3, 1.0, -0.62), 0.27, 0.035, gold), ((s * 2.58, 1.01, -0.70), 0.16, 0.02, RED)], 16)
        car.loft([((s * 0.12, 1.12, -2.2), 0.32, 0.04, gold), ((s * 1.02, 1.14, -2.62), 0.16, 0.022, gold)], 12)
        car.lathe((s * 0.58, 1.12, -1.65), (0, 0, 1), [(-0.42, 0.13, COAL), (-0.42, 0.17, CHROME), (0.0, 0.22, white), (0.36, 0.22, gold), (0.42, 0.20, CHROME), (0.40, 0.15, COAL), (0.2, 0.0, COAL)], 20)
        car.tube([(s * 0.36, 0.62, 0.5), (s * 0.60, 0.24, 0.5)], 0.032, CHROME, 8)
        car.wheel(s * 0.62, 0.2, 0.5, 0.2, 0.06, CHROME, CREAM)
        for k in range(4):
            car.ball((s * 0.475, 1.14, 0.2 - 0.34 * k), (0.02, 0.075, 0.06), GLASS, 10, 7)
            car.torus((s * 0.47, 1.14, 0.2 - 0.34 * k), (1, 0, 0), 0.075, 0.012, CHROME, 14, 6)
    car.sheet([(0, 1.30, -1.8), (0, 1.76, -2.22), (0, 2.18, -2.60), (0, 2.18, -2.84), (0, 1.5, -2.62), (0, 1.24, -2.5)], RED, 0.045, 0)
    car.lathe((0, 1.0, 2.04), (0, 0, 1), [(0, 0.30, gold), (0.10, 0.32, gold), (0.22, 0.29, gold), (0.27, 0.24, CHROME), (0.24, 0.0, COAL)], 22)
    car.bar((0, 0.60, 1.5), (0, 0.24, 1.55), 0.03, CHROME)
    car.wheel(0, 0.17, 1.55, 0.17, 0.05, CHROME, CREAM)
    car.smile(0.70, 2.12, 0.16, 0.06, INK)


# ---------------------------------------------------------------- Augen

EYE = 0.2  # Radius des Augapfels. Er ist eine echte Kugel: Beim Drehen aendert sich sein Umriss nicht, also stoesst er nirgends an


def eyes():
    ball = Car("carEye")
    on = lambda a, j, seg, r=EYE: Vector((r * math.sin(math.radians(a)) * math.cos(TAU * j / seg), r * math.sin(math.radians(a)) * math.sin(TAU * j / seg), r * math.cos(math.radians(a))))
    first = [(0, INK), (20, INK), (27, INK), (33, rgb(120, 200, 224)), (43, rgb(58, 150, 196)), (50, rgb(26, 66, 92))] + [(a, WHITE) for a in (62, 76, 90, 106, 124, 146, 180)]
    for (a0, _), (a1, tone) in zip(first, first[1:]):
        for k in range(24):
            quad = [on(a0, k, 24), on(a0, k + 1, 24), on(a1, k + 1, 24), on(a1, k, 24)]
            ball.raw(quad[1:] if a0 == 0 else quad[:3] if a1 == 180 else quad, tone)
    # Glanzlichter liegen als Kappen auf der Kugel, unter der Innenseite des Lids
    for x, y, wide in ((-0.050, 0.062, 9), (0.044, -0.044, 4.5)):
        n = Vector((x, y, math.sqrt(EYE * EYE - x * x - y * y))).normalized()
        u = n.cross(Vector((0, 1, 0))).normalized()
        w = n.cross(u)
        edge = [(n * math.cos(math.radians(wide)) + (u * math.cos(TAU * k / 12) + w * math.sin(TAU * k / 12)) * math.sin(math.radians(wide))) * 0.2035 for k in range(12)]
        for k in range(12):
            ball.raw([n * 0.2045, edge[k], edge[(k + 1) % 12]], WHITE)
    # Oberlid: Kugelschale um denselben Mittelpunkt. Das Spiel dreht sie um die x-Achse, bei Winkel 0 liegt die Kante auf
    # Hoehe der Pupille, geschlossen reicht die Schale weit genug nach hinten.
    lid = Car("carLid")
    tone = rgb(126, 120, 126)
    shell = lambda r, t, p: Vector((r * math.cos(t), r * math.sin(t) * math.sin(p), r * math.sin(t) * math.cos(p)))
    inner, outer, wide, deep = 0.208, 0.217, 20, 14
    for i in range(wide):
        t0, t1 = PI * i / wide, PI * (i + 1) / wide
        for j in range(deep):
            p0, p1 = math.radians(150 * j / deep), math.radians(150 * (j + 1) / deep)
            for r in (inner, outer):
                quad = [shell(r, t0, p0), shell(r, t1, p0), shell(r, t1, p1), shell(r, t0, p1)]
                lid.raw(quad[1:] if i == 0 else quad[:3] if i == wide - 1 else quad, tone)
        for p in (0, math.radians(150)):
            lid.raw([shell(inner, t0, p), shell(inner, t1, p), shell(outer, t1, p), shell(outer, t0, p)], mix(tone, INK, 0.4))
    line = [PI * k / 12 for k in range(1, 12)]
    lid.tube([shell(outer, t, 0.03) for t in line], 0.008, mix(tone, INK, 0.4), 7)
    lid.tube([shell(outer + 0.006, t, 0.42 + 0.10 * math.sin(t)) for t in line[1:-1]], [0.012, 0.018, 0.024, 0.027, 0.027, 0.027, 0.024, 0.018, 0.012], COAL, 9)


# ---------------------------------------------------------------- Bagger und Autokran

YELLOW, CRANE = rgb(244, 174, 48), rgb(226, 88, 56)


def digger():
    base = Car("digBase")
    for s in SIDES:
        base.hull([(-1.92, 0.34, 0.66, 0.26, 0.26), (-1.72, 0.14, 0.84, 0.28, 0.28), (1.72, 0.14, 0.84, 0.28, 0.28), (1.92, 0.34, 0.66, 0.26, 0.26)], lambda z, h, x, y: RUBBER, 24, 0.45, 0.2)
        for i in range(first_new(base), len(base.faces)):
            for p in base.faces[i][0]:
                p.x += s * 1.06
        for k in range(13):
            base.box((s * 1.06, 0.86, k * 0.27 - 1.62), (0.60, 0.05, 0.13), rgb(120, 136, 142))
        for k in range(5):
            base.lathe((s * 1.33, 0.46, k * 0.66 - 1.32), (s, 0, 0), [(0, 0.24, CHROME), (0.03, 0.22, CHROME), (0.03, 0.10, YELLOW), (0.05, 0.0, YELLOW)], 16)
    base.lathe((0, 0.8, 0), (0, 1, 0), [(0, 0.86, COAL), (0.14, 0.88, COAL), (0.16, 0.76, CHROME), (0.32, 0.76, COAL)], 26)
    base.hull([(-1.80, 1.16, 2.0, 0.94, 0.86), (-1.5, 1.10, 2.16, 1.10, 1.0), (0.6, 1.10, 2.10, 1.14, 1.06), (0.94, 1.16, 1.96, 1.04, 0.96)], lambda z, h, s, y: COAL if h < 0.12 or z < -1.45 else CREAM if 0.40 < h < 0.48 else YELLOW, 32, 0.40)
    start = len(base.faces)
    base.hull([(-0.30, 1.9, 2.96, 0.46, 0.42), (-0.18, 1.86, 3.06, 0.50, 0.46), (0.80, 1.86, 3.06, 0.50, 0.44), (0.98, 1.9, 2.92, 0.46, 0.40)], cockpit(YELLOW, 0.86, (-0.10, 0.74)), 32, 0.36, 0.1)
    for i in range(start, len(base.faces)):
        for p in base.faces[i][0]:
            p.x -= 0.62
    for k in range(4):
        base.box((0.5, 2.13, -1.1 + 0.16 * k), (0.7, 0.03, 0.06), COAL)
    base.tube([(0.85, 2.05, -0.7), (0.85, 2.55, -0.7), (0.85, 2.64, -0.78)], 0.06, CHROME, 10)
    base.sheet_metal(1, 1.55, -0.3, 0.6, 0.36, 0, True)
    base.lamp((0.80, 1.66, 1.03), 0.18, YELLOW)
    arm = Car("digArm")
    arm.tube([(0, 0, 0), (0, 1.1, 0.55), (0, 2.1, 1.45), (0, 2.45, 2.0)], [0.20, 0.23, 0.21, 0.18], YELLOW, 14)
    arm.tube([(0, 2.45, 2.0), (0, 2.05, 3.0), (0, 1.5, 4.1)], [0.17, 0.16, 0.12], YELLOW, 12)
    for a, b in (((0, 0.42, 0.85), (0, 1.75, 1.85)), ((0, 2.74, 2.1), (0, 1.95, 3.7))):
        half = tuple((p + q) / 2 for p, q in zip(a, b))
        arm.bar(a, half, 0.085, COAL, 10)
        arm.bar(half, b, 0.05, CHROME, 10)
    for c, r in (((0, 0, 0), 0.24), ((0, 2.45, 2.0), 0.26), ((0, 1.5, 4.1), 0.17)):
        arm.lathe((-0.24, c[1], c[2]), (1, 0, 0), [(0, 0.0, CHROME), (0, r * 0.7, COAL), (0.04, r, COAL), (0.44, r, COAL), (0.48, r * 0.7, COAL), (0.48, 0.0, CHROME)], 18)
    bucket = [(1.62, 3.95), (1.46, 4.45), (0.95, 4.72), (0.55, 4.5), (0.50, 4.2)]
    for k in range(4):
        (y0, z0), (y1, z1) = bucket[k], bucket[k + 1]
        arm.raw([(-0.5, y0, z0), (0.5, y0, z0), (0.5, y1, z1), (-0.5, y1, z1)], COAL)
        arm.raw([(-0.46, y0 - 0.04, z0 - 0.05), (0.46, y0 - 0.04, z0 - 0.05), (0.46, y1, z1 - 0.06), (-0.46, y1, z1 - 0.06)], rgb(84, 78, 84))
    for s in SIDES:
        arm.raw([(s * 0.5, y, z) for y, z in bucket] + [(s * 0.5, 1.3, 3.8)], COAL)
    for k in range(5):
        arm.spike((k * 0.22 - 0.44, 0.55, 4.28), (k * 0.22 - 0.44, 0.36, 4.12), 0.07, CHROME, None, 6)


def first_new(car):
    """Erste Flaeche der zuletzt gebauten Raupe: alles, was noch mittig liegt."""
    for i in range(len(car.faces)):
        if all(abs(p.x) < 0.4 for p in car.faces[i][0]):
            return i
    return len(car.faces)


def crane():
    """Autokran: Fahrgestell mit Fuehrerhaus und Augenlampen, drehbarer Oberwagen (craneCab), Gittermast und Greifer."""
    car = Car("craneBase")
    car.hull([(-3.20, 0.66, 1.10, 1.02, 1.0), (-3.0, 0.60, 1.18, 1.10, 1.08), (1.9, 0.60, 1.18, 1.12, 1.10), (2.2, 0.60, 1.14, 1.10, 1.08)], lambda z, h, s, y: COAL if h < 0.2 else CREAM if 0.5 < h < 0.66 else CRANE, 28, 0.36, 0.3)
    def cab(z, h, side, y):
        if h < 0.10:
            return COAL
        if 1.36 < y < 1.44 and abs(side) > 0.8:
            return CREAM
        if 1.52 < y < 2.02 and (z > 2.86 and abs(side) < 0.84 or abs(side) > 0.85 and 2.34 < z < 2.84):
            return pane((y - 1.52) / 0.5)
        return CRANE
    car.hull([(2.06, 0.66, 2.20, 1.04, 0.92), (2.2, 0.60, 2.32, 1.12, 0.98), (2.8, 0.60, 2.32, 1.12, 0.98), (3.12, 0.62, 2.08, 1.08, 0.94), (3.24, 0.70, 1.86, 1.0, 0.86)], cab, 32, 0.38, 0.1)
    for x in (-1.05, 1.05):
        s = 1 if x > 0 else -1
        for z in (-2.4, -1.3, 1.4, 2.5):
            car.fender(x, 0.5, z, 0.565, 0.21, COAL if z < 2 else CRANE, 0.25, PI - 0.25, 0.04, CHROME)
            car.wheel(x, 0.5, z, 0.5, 0.19, YELLOW, CREAM)
        for z in (-0.4, 0.55):  # Stuetzen
            car.box((s * 1.72, 0.78, z), (1.5, 0.20, 0.24), COAL)
            car.bar((s * 2.42, 0.10, z), (s * 2.42, 0.95, z), 0.085, CHROME, 12)
            car.lathe((s * 2.42, 0, z), (0, 1, 0), [(0, 0.30, COAL), (0.06, 0.30, COAL), (0.12, 0.12, COAL), (0.14, 0.09, COAL)], 18)
            for k in range(3):
                car.box((s * (1.30 + 0.36 * k), 0.885, z), (0.16, 0.012, 0.23), MUSTARD, (0, 0.5, 0))
        car.tube([(s * 1.02, 1.75, 3.0), (s * 1.24, 1.8, 3.06), (s * 1.24, 1.55, 3.06)], 0.02, CHROME, 7)
        car.box((s * 1.25, 1.68, 3.07), (0.05, 0.34, 0.18), CHROME)
        car.handle(s * 1.12, 1.22, 2.42)
    car.lamp((0.66, 1.18, 3.22), 0.25, CRANE)
    for k in range(-3, 4):
        car.bar((k * 0.075, 1.02, 3.29), (k * 0.075, 1.36, 3.27), 0.02, CHROME, 7)
    car.bumper(3.32, 0.70, 1.12, r=0.09)
    car.smile(0.90, 3.31, 0.30, 0.05, INK)
    car.lathe((0, 1.12, -0.6), (0, 1, 0), [(0, 0.98, COAL), (0.14, 1.0, COAL), (0.16, 0.88, CHROME), (0.40, 0.88, COAL)], 28)
    for x in (-0.4, 0.4):
        car.ball((x, 2.38, 2.6), (0.10, 0.09, 0.10), EMBER, 11, 7)
        car.torus((x, 2.32, 2.6), (0, 1, 0), 0.10, 0.02, CHROME, 14, 6)
    car.sheet_metal(-1, 0.98, -1.85, 0.5, 0.26, 0, True)
    top = Car("craneCab")  # Ursprung: Drehkranz, y = 0 liegt auf 1.52 ueber dem Boden
    top.hull([(-1.95, 0.10, 0.86, 0.84, 0.78), (-1.7, 0.04, 1.02, 0.92, 0.86), (-0.9, 0.0, 1.02, 0.92, 0.86), (-0.7, 0.0, 0.90, 0.90, 0.84)], lambda z, h, s, y: COAL if h < 0.55 else MUSTARD if math.floor(z * 5.5 + y * 2) % 2 else COAL, 28, 0.38)
    top.hull([(-0.76, 0.0, 0.62, 0.88, 0.84), (0.6, 0.0, 0.62, 0.90, 0.86), (0.86, 0.04, 0.54, 0.82, 0.78)], lambda z, h, s, y: CREAM if 0.42 < h < 0.56 else CRANE, 28, 0.40)
    start = len(top.faces)
    top.hull([(-0.36, 0.5, 1.50, 0.38, 0.34), (-0.26, 0.46, 1.58, 0.42, 0.37), (0.62, 0.46, 1.56, 0.42, 0.36), (0.80, 0.50, 1.42, 0.38, 0.32)], cockpit(CRANE, 0.70, (-0.16, 0.56)), 32, 0.38, 0.1)
    for i in range(start, len(top.faces)):
        for p in top.faces[i][0]:
            p.x += 0.58
    for s in SIDES:
        top.box((s * 0.30 - 0.10, 0.80, -0.1), (0.08, 0.60, 0.50), CRANE)
    top.lathe((-0.36, 0.88, -0.1), (1, 0, 0), [(0, 0.12, COAL), (0.02, 0.17, COAL), (0.52, 0.17, COAL), (0.54, 0.12, COAL)], 18)
    boom = Car("craneBoom")  # Gittermast ab Gelenk nach +z
    for sx in SIDES:
        for sy in SIDES:
            boom.tube([(0.34 * sx, 0.34 * sy, 0), (0.16 * sx, 0.16 * sy, 11)], [0.058, 0.045], YELLOW, 9)
    for i in range(11):
        k, q = 1 - 0.5 * i / 11, 1 - 0.5 * (i + 1) / 11
        for a, b in (((-1, -1), (1, -1)), ((1, -1), (1, 1)), ((1, 1), (-1, 1)), ((-1, 1), (-1, -1))):
            boom.bar((0.34 * k * a[0], 0.34 * k * a[1], i), (0.34 * q * b[0], 0.34 * q * b[1], i + 1), 0.026, CRANE, 6)
        for a in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
            boom.ball((0.34 * k * a[0], 0.34 * k * a[1], i), 0.075, MUSTARD, 7, 5)
    boom.box((0, 0, 11.1), (0.48, 0.48, 0.34), COAL)
    boom.lathe((-0.14, -0.10, 11.18), (1, 0, 0), [(0, 0.0, CHROME), (0, 0.24, CHROME), (0.08, 0.18, COAL), (0.20, 0.18, COAL), (0.28, 0.24, CHROME), (0.28, 0.0, CHROME)], 20)
    claw = Car("craneClaw")
    claw.lathe((0, 0, 0), (0, -1, 0), [(-0.02, 0.0, CHROME), (-0.02, 0.10, CHROME), (0.04, 0.12, CHROME), (0.06, 0.30, CRANE), (0.26, 0.34, CRANE), (0.30, 0.28, COAL), (0.40, 0.22, COAL), (0.42, 0.0, COAL)], 22)
    claw.torus((0, -0.16, 0), (0, 1, 0), 0.33, 0.026, CREAM, 22, 7)
    claw.torus((0, 0.06, 0), (1, 0, 0), 0.08, 0.026, CHROME, 14, 7)
    for i in range(5):
        a = i * TAU / 5
        out = Vector((math.cos(a), 0, math.sin(a)))
        claw.tube([out * 0.22 + Vector((0, -0.28, 0)), out * 0.52 + Vector((0, -0.42, 0)), out * 0.72 + Vector((0, -0.72, 0)), out * 0.66 + Vector((0, -1.05, 0)), out * 0.42 + Vector((0, -1.36, 0))], [0.075, 0.078, 0.07, 0.058, 0.018], COAL, 10)
        claw.ball(out * 0.72 + Vector((0, -0.70, 0)), 0.095, CHROME, 9, 6)


def yoke():
    """Gabel des Autokrans im Mass der Eiszelle: Ursprung in der Zellenmitte, die Arme greifen an der Achse x = 1.1."""
    beam = Car("craneYoke")
    beam.hull([(-0.13, 1.56, 1.76, 1.02, 0.98), (0.13, 1.56, 1.76, 1.02, 0.98)], lambda z, h, s, y: MUSTARD if math.floor((s * 5 + y * 6)) % 2 else COAL, 32, 0.35, 0.06)
    for s in SIDES:
        beam.lathe((s * 0.95, 1.62, -0.17), (0, 0, 1), [(0, 0.0, CHROME), (0, 0.07, CHROME), (0.03, 0.10, COAL), (0.31, 0.10, COAL), (0.34, 0.07, CHROME), (0.34, 0.0, CHROME)], 16)
        beam.tube([(s * 0.55, 1.74, 0), (s * 0.30, 1.92, 0), (0, 2.02, 0)], 0.026, CHROME, 8)
    beam.torus((0, 2.06, 0), (0, 0, 1), 0.075, 0.026, CHROME, 16, 8)
    arm = Car("craneArm")  # rechter Arm, Drehpunkt oben am Balken. Links wird er gespiegelt gedreht
    arm.tube([(0, 0, 0), (0.20, -0.28, 0), (0.36, -0.72, 0), (0.39, -1.22, 0), (0.31, -1.62, 0)], [0.085, 0.10, 0.10, 0.09, 0.085], CRANE, 14)
    arm.tube([(0.02, -0.02, 0.10), (0.24, -0.42, 0.10)], 0.030, CHROME, 8)
    arm.lathe((0.40, -1.62, 0), (-1, 0, 0), [(0, 0.0, CHROME), (0, 0.10, CHROME), (0.05, 0.15, COAL), (0.14, 0.15, COAL), (0.16, 0.13, RUBBER), (0.24, 0.12, RUBBER), (0.25, 0.0, RUBBER)], 20)
    for k in range(3):
        arm.torus((0.375 - 0.03 * abs(k - 1), -0.80 - 0.18 * k, 0), (0, 1, 0), 0.105, 0.014, CREAM, 14, 6)


def cup():
    car = Car("coinCup")
    paper = rgb(226, 218, 196)
    car.lathe((0, 0, 0), (0, 1, 0), [(0, 0.0, paper), (0, 0.074, paper), (0.10, 0.088, RED), (0.16, 0.097, paper), (0.24, 0.108, paper), (0.25, 0.114, paper), (0.258, 0.108, paper), (0.24, 0.100, paper), (0.19, 0.092, COAL), (0.185, 0.0, COAL)], 20)
    for i in range(7):
        a = i * 2.1
        c = Vector((0.045 * math.cos(a), 0.196 + 0.010 * i, 0.045 * math.sin(a)))
        n = Vector((0.4 * math.cos(a * 3), 1, 0.4 * math.sin(a * 2))).normalized()
        tone = MUSTARD if i % 3 else CHROME
        car.lathe(c, n, [(0, 0.0, tone), (0, 0.034, tone), (0.010, 0.034, tone), (0.010, 0.0, tone)], 12)


# ---------------------------------------------------------------- Verbogene Eiszelle

RINGS = [(1.32, 0.0), (0.86, 0.72), (0.0, 1.08), (-0.86, 0.72), (-1.32, 0.0)]  # wie in build_act_models.py
DOOR = (3, 4)  # Felder zur Kamera hin (-z)


def bend(p):
    """Der Einschlag hat die Zelle gestaucht, verdreht und unten rechts eingedrueckt."""
    p = Vector(p)
    a = 0.20 * p.y
    x, z = p.x * math.cos(a) - p.z * math.sin(a), p.x * math.sin(a) + p.z * math.cos(a)
    dent = math.exp(-((x - 0.8) ** 2 + (p.y + 0.55) ** 2 + (z - 0.35) ** 2) / 0.35)
    dent2 = math.exp(-((x + 0.65) ** 2 + (p.y - 0.75) ** 2 + (z - 0.1) ** 2) / 0.22)
    return Vector((x + 0.10 * p.y * p.y - 0.22 * dent + 0.13 * dent2, p.y * 0.965 - 0.07 * x + 0.10 * dent, z - 0.10 * dent))


def bent_cell():
    seg = 8
    at = lambda r, k: Vector((RINGS[r][1] * math.sin(TAU * k / seg), RINGS[r][0], RINGS[r][1] * math.cos(TAU * k / seg)))
    middle = bend((0, 0, -0.92))
    shell, pane = Model("bentShell", 0), Model("doorShell", 0)
    for r in range(4):
        for k in range(seg):
            door = r in (1, 2) and k in DOOR
            target, shift = (pane, middle) if door else (shell, Vector())
            quad = [at(r + 1, k), at(r + 1, k + 1), at(r, k + 1), at(r, k)]
            if r == 0:
                quad = quad[:3]
            if r == 3:
                quad = quad[1:]
            target.face([bend(p) - shift for p in quad], ICE)
    frame, door = Car("bentFrame"), Car("bentDoor")
    rng = random.Random(12)
    line = lambda a, b, out=1.0: [bend(a), bend(a.lerp(b, 0.33) * out), bend(a.lerp(b, 0.66) * out), bend(b)]
    for r in range(4):
        for k in range(seg):
            if (r in (1, 2) or k % 2 == 0) and not (r in (1, 2) and k == 4):
                frame.tube(line(at(r, k), at(r + 1, k), 1.01), 0.030 if k in (3, 5) else 0.024, ICE if k % 2 else FROST, 8)
            if r > 0 and not (r == 2 and k in DOOR):
                frame.tube(line(at(r, k), at(r, k + 1)), 0.032 if r == 2 else 0.026, FROST, 8)
    for r in (1, 2, 3):
        for k in range(seg):
            if not (r == 2 and k == 4):
                frame.ball(bend(at(r, k)), 0.058, FROST, 9, 6)
    for k in range(seg * 2):  # Die meisten Zapfen sind beim Aufprall abgebrochen
        a = TAU * k / (seg * 2)
        p = Vector((0.71 * math.sin(a), -0.86, 0.71 * math.cos(a)))
        frame.spike(bend(p), bend(p) + Vector((0, -rng.uniform(0.05, 0.30 if k % 3 == 0 else 0.10), 0)), 0.045, FROST, ICE, 7)
    for k in range(16):
        a, y = TAU * rng.random(), rng.choice((0.86, 0.0, -0.86))
        r0 = 1.06 if y == 0 else 0.73
        if y == 0 and abs(a - PI) < 0.9:
            continue
        p = Vector((r0 * math.sin(a), y, r0 * math.cos(a)))
        out = Vector((math.sin(a), rng.uniform(-0.6, 0.8), math.cos(a)))
        frame.spike(bend(p), bend(p) + out * rng.uniform(0.08, 0.18), 0.035, DEEP, FROST, 7)
    for s in SIDES:
        c = bend((0, 1.34 * s, 0))
        frame.torus(c, (0.25, 1, 0.1), 0.17, 0.036, BRASS, 20, 8)
        frame.ball(c, (0.09, 0.06, 0.09), (0.35, 0.95, 1.0), 10, 7)
    # Zwei Scharniere rechts am Rahmen, Tuer mit eigenem Rahmen und Ring fuer den Haken. Ursprung: Tuermitte
    for y in (-0.42, 0.42):
        p = bend(at(2, 5).lerp(at(1 if y > 0 else 3, 5), abs(y) / 0.86))
        frame.box(p, (0.13, 0.20, 0.13), BRASS)
    shift = lambda points: [Vector(p) - middle for p in points]
    outline = [at(1, 3), at(1, 4), at(1, 5), at(2, 5), at(3, 5), at(3, 4), at(3, 3), at(2, 3)]
    inner = [p * 0.965 for p in outline]
    for a, b in zip(inner, inner[1:] + inner[:1]):
        door.tube(shift(line(a, b)), 0.034, FROST, 8)
    door.tube(shift(line(at(1, 4), at(2, 4)) + line(at(2, 4), at(3, 4))[1:]), 0.026, ICE, 8)
    door.tube(shift(line(at(2, 3) * 0.97, at(2, 4)) + line(at(2, 4), at(2, 5) * 0.97)[1:]), 0.026, ICE, 8)
    grip = bend(at(2, 4)) - middle
    door.box(grip + Vector((0, 0, -0.03)), (0.24, 0.24, 0.08), BRASS)
    door.torus(grip + Vector((0, -0.03, -0.10)), (1, 0, 0.0), 0.11, 0.032, COPPER, 20, 9)
    for p in inner[::2]:
        door.ball(bend(p) - middle, 0.052, FROST, 9, 6)


junk_car()
tow_car()
tow_winch()
tow_hook()
junk_van()
little_car()
big_rig()
motor_bike()
ride_toy()
junk_plane()
plane_prop()
racer("sportCar", rgb(226, 48, 62), CREAM, True)
racer("superCar", rgb(250, 186, 40), COAL, True)
racer("luxCar", rgb(48, 176, 184), CREAM, False)
jet_plane()
eyes()
digger()
crane()
yoke()
cup()
bent_cell()
junk_car(hood=False)
little_car(hood=False)

args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
target = args[0] if args else os.path.join(HERE, "..", "Unity", "Assets", "Resources", "VehicleModels.bytes")


# ---------------------------------------------------------------- Autoplanet
def road_globe():
    """Der Autoplanet als riesiger Reifen: Aussenradius 1, Mitte im Ursprung, Achse z. Beide Seiten gleich.
    Ersetzt die Kugel roadGlobe aus Tools/build_voyage.py, gezeichnet mit Faktor 74 in Story/Fernlicht.CellTumble.cs."""
    sys.dont_write_bytecode = True
    import hero_forms

    sin, cos = math.sin, math.cos
    tyre = hero_forms.Mo("roadGlobe")
    dark, side, block, lug = (38, 40, 54), (68, 72, 92), (94, 100, 124), (84, 90, 113)
    cream, steel, shade, gold, red = (246, 236, 208), (196, 210, 216), (108, 122, 138), (240, 172, 58), (214, 66, 50)
    at = lambda a, r, z: (r * sin(a), r * cos(a), z)

    def turn(rows, color, n=96):
        """Drehkoerper um z aus (Radius, z), offen"""
        tyre.loft([[at(TAU * i / n, r, z) for i in range(n)] for r, z in rows], color, (0, 0))

    # Mantel: Profilgrund, Schultern, bauchige Flanken mit Weisswand
    turn([(0.90, -0.325), (0.94, -0.27), (0.952, -0.14), (0.955, 0), (0.952, 0.14), (0.94, 0.27), (0.90, 0.325)], dark)
    pitch = 30
    for s in (-1, 1):
        turn([(0.90, s * 0.325), (0.86, s * 0.345), (0.815, s * 0.352)], side)
        turn([(0.815, s * 0.352), (0.812, s * 0.360), (0.735, s * 0.358), (0.732, s * 0.350)], cream)
        turn([(0.732, s * 0.350), (0.68, s * 0.332), (0.635, s * 0.300), (0.615, s * 0.270)], side)
        # Felgenhorn und Bett
        turn([(0.632, s * 0.272), (0.640, s * 0.296), (0.622, s * 0.312), (0.598, s * 0.304), (0.585, s * 0.270)], steel)
        turn([(0.585, s * 0.270), (0.560, s * 0.200), (0.545, s * 0.0)], shade)
        # Stollen: Mittelreihe schraeg, Schulterstollen laufen ueber die Kante auf die Flanke
        for k in range(pitch):
            a = TAU * (k + (0.25 if s > 0 else -0.25)) / pitch
            half = TAU / pitch * 0.36
            rows = []
            for q, r in ((1.0, 0.945), (1.0, 0.990), (0.92, 1.0)):
                ring = []
                for u, w in ((-1, 0), (0, 0), (1, 0), (1, 1), (0, 1), (-1, 1)):
                    z = 0.018 + 0.132 * (0.5 + (w - 0.5) * q)
                    lean = 0.055 * (z / 0.15 - 0.5)
                    ring.append(at(a + u * half * q + lean, r, s * z))
                rows.append(ring)
            tyre.loft(rows, block, (0, 1))
            rows, b = [], a + TAU / pitch * 0.5
            path = [(0.178, 0.935, 0.996), (0.255, 0.930, 0.984), (0.318, 0.890, 0.950), (0.350, 0.860, 0.895), (0.362, 0.835, 0.842)]
            for j, (z, low, high) in enumerate(path):
                w = half * (1.0 - 0.09 * j)
                inner = z - (0.0 if j < 2 else 0.035)
                rows.append([at(b - w, low, s * inner), at(b - w * 0.9, high, s * z), at(b + w * 0.9, high, s * z), at(b + w, low, s * inner)])
            tyre.loft(rows, lug)
        # Fuenf breite Speichen, Nabe, Radkappe, Muttern
        for k in range(5):
            a = TAU * k / 5
            across = (cos(a), -sin(a))
            rows = []
            for r, w, z, deep in ((0.10, 0.085, 0.235, 0.10), (0.24, 0.070, 0.245, 0.09), (0.42, 0.075, 0.235, 0.08), (0.545, 0.115, 0.225, 0.08), (0.585, 0.140, 0.235, 0.08)):
                x, y = r * sin(a), r * cos(a)
                rows.append([(x + across[0] * w * u, y + across[1] * w * u, s * h) for u, h in ((-1, z - deep), (-0.9, z - 0.018), (-0.45, z + 0.012), (0.45, z + 0.012), (0.9, z - 0.018), (1, z - deep))])
            tyre.loft(rows, steel)
            b = a + TAU / 10
            tyre.lathe((0.165 * sin(b), 0.165 * cos(b), s * 0.250), (0, 0, s), [(0, 0.026), (0.030, 0.024), (0.036, 0.003)], gold, 12)
        tyre.lathe((0, 0, s * 0.12), (0, 0, s), [(0, 0.21), (0.125, 0.21), (0.142, 0.195), (0.145, 0.003)], steel, 56)
        tyre.lathe((0, 0, s * 0.262), (0, 0, s), [(0, 0.125), (0.030, 0.125), (0.060, 0.100), (0.078, 0.055), (0.082, 0.003)], red, 48)
        tyre.torus((0, 0, s * 0.272), (0, 0, 1), 0.126, 0.014, gold, 52, 10)
    # Bremsscheibe in der Mitte: zwischen den Speichen bleibt es dunkel statt durchsichtig
    turn([(0.003, -0.02), (0.40, -0.02), (0.40, 0.02), (0.003, 0.02)], shade, 64)
    turn([(0.40, 0.0), (0.546, 0.0)], dark, 64)
    return tyre


lumen.save(target, [m.build() for m in models] + [road_globe().build()])


# ---------------------------------------------------------------- Schrottfeld
# Reifen und Kisten aus VoyageModels liegen in der Gasse der Bergung. Dort steht jetzt das Abschleppauto, also raeumen wir sie weg.
import struct

FIELD = (-17, 20)  # Lage des Feldes im Spiel bei der Grenze auf 14 m
CLEAR = [(-28.5, -3.4, -4.2, 2.6), (-10, -2.4, 3, 12.5)]  # x von bis, z von bis: Gasse und Autokran


def clear_field(path):
    """Haengt scrapField ohne die losen Teile in CLEAR an die Datei an."""
    source = open(os.path.join(HERE, "..", "Unity", "Assets", "Resources", "VoyageModels.bytes"), "rb").read()
    at = 4
    for _ in range(struct.unpack_from("<i", source)[0]):
        name = source[at : at + 16].split(b"\0")[0].decode().strip()
        n, m = struct.unpack_from("<ii", source, at + 16)
        size = 24 + 16 * n + 4 * m
        if name == "scrapField":
            break
        at += size
    head, at = source[at : at + 16], at + 24
    raw = [source[at + 16 * i : at + 16 * i + 16] for i in range(n)]
    spots = [struct.unpack_from("<3f", r) for r in raw]
    faces = struct.unpack_from("<%di" % m, source, at + 16 * n)
    parent = list(range(n))

    def root(i):
        while parent[i] != i:
            parent[i] = parent[parent[i]]
            i = parent[i]
        return i

    seen = {}
    for i, p in enumerate(spots):
        parent[root(i)] = root(seen.setdefault(tuple(round(c, 3) for c in p), i))
    for k in range(0, m, 3):
        parent[root(faces[k])] = root(faces[k + 1])
        parent[root(faces[k + 1])] = root(faces[k + 2])
    parts = {}
    for i in range(n):
        parts.setdefault(root(i), []).append(i)
    gone = set()
    for part in parts.values():
        xs, ys, zs = ([spots[i][c] for i in part] for c in range(3))
        x, z = (min(xs) + max(xs)) / 2 + FIELD[0], (min(zs) + max(zs)) / 2 + FIELD[1]
        if max(ys) > 0.05 and max(xs) - min(xs) < 6 and any(a < x < b and c < z < d for a, b, c, d in CLEAR):
            gone.update(part)
    keep = [i for i in range(n) if i not in gone]
    new = {old: i for i, old in enumerate(keep)}
    left = [f for f in faces if f not in gone]
    data = bytearray(open(path, "rb").read())
    data[:4] = struct.pack("<i", struct.unpack_from("<i", data)[0] + 1)
    data += head + struct.pack("<ii", len(keep), len(left)) + b"".join(raw[i] for i in keep) + struct.pack("<%di" % len(left), *(new[f] for f in left))
    open(path, "wb").write(data)
    print("scrapField:", n - len(keep), "Eckpunkte aus der Gasse entfernt")


clear_field(target)


# ---------------------------------------------------------------- Fernmodelle
# Rund 40 Fahrzeuge stehen zugleich im Bild. Hinten reicht ein Sechstel der Dreiecke, DrawLiveCar waehlt nach Entfernung.
with open(os.path.join(HERE, "build_far_models.py"), encoding="utf-8") as far:
    exec(compile(far.read().split("models = read(")[0], "build_far_models.py", "exec"))

FAR = "junkCar junkVan junkPlane littleCar bigRig motorBike rideToy sportCar superCar luxCar jetPlane junkCarNoHood littleCarNoHood".split()
near = read(target)
rest = target + ".far"
lumen.save(rest, [simplify(name, *near[name], 0.16) for name in FAR])
data, more = bytearray(open(target, "rb").read()), open(rest, "rb").read()
os.remove(rest)
data[:4] = struct.pack("<i", struct.unpack_from("<i", data)[0] + len(FAR))
open(target, "wb").write(data + more[4:])
