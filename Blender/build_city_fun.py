"""Baut Damen, Kinder, Tankwart, Tankstelle, Fotostand, Aussicht, Bar, Boutique, Karussell, Fussballplatz, Schleuse und
Benzinbrunnen der Stadt: Unity/Assets/Resources/CityFunModels.bytes.

blender --factory-startup -noaudio --python-exit-code 3 --python Blender/build_city_fun.py
Optional hinter "--": anderer Zielpfad. Mit --background laeuft es ohne Fenster.

Masse und Lage: mds/STADTPLAN.md, Abschnitt 6. Formen und Farben kommen aus build_city_life.py (und damit aus build_planet.py,
build_city.py, build_highway.py), die Wracks aus build_scrapyard.py in eigenem Namensraum.
x = rechts, y = oben, z = vorne, Meter. Ursprung am Boden in der Mitte, wenn nichts anderes dabeisteht. Bauten stehen fertig
gedreht (x = a, z = c der Stadt), Boeden mit Oberkante TOP.
Lack von lady... und kid... ist reines Gruen (BASE, LIGHT): Genau diese Flaechen faerbt das Spiel um, sonst ist dort nichts gruen.
Fernmodelle ("~"): Nur die Wracks werden reduziert (thinned). Wagen und Bauten baut dieselbe Funktion mit FAR groeber, denn sie
bestehen aus vielen einzelnen Teilen und wuerden beim Reduzieren zerreissen.
"""
import os

HOME = os.path.dirname(os.path.abspath(__file__))
import sys

sys.dont_write_bytecode = True
sys.path.append(HOME)
with open(os.path.join(HOME, "build_city_life.py"), encoding="utf-8") as life:
    exec(compile(life.read().split("# ================================================================ Bau und Export")[0], "build_city_life.py", "exec"))

del models[:]
FAR = False

TOP = 0.03  # Oberkante der Boeden
BASE, LIGHT = (0.30, 0.80, 0.30), (0.45, 0.95, 0.45)  # Lack, den das Spiel umfaerbt
LIPS, LIVERY, LIVERY_DARK = rgb(206, 26, 52), rgb(122, 32, 54), rgb(84, 24, 44)
SIGN, SIGN_LOW = mix(NIGHT, INK, 0.45), NIGHT
ROSEGOLD, BLUSHWALL = rgb(226, 158, 140), rgb(240, 200, 192)
# Augen: Platz und Groesse, dieselben Zahlen stehen in BodyOf
EYES = {"ladyBelle": ((.58, .66, 2.05), .90), "ladyMini": ((.54, .78, 1.62), 1.0), "kidBug": ((.29, .52, .93), .74), "kidVan": ((.30, .62, .98), .74),
        "kidRace": ((.30, .44, .98), .70), "hostCar": ((.27, 1.12, .90), .62)}
PIPES = {}  # Auspuffstelle je Wagen


# ================================================================ Werkzeuge fuer Wagen

def outline(around, square, known={}):
    """Gerundetes Rechteck von -1 bis 1, gleichmaessig geteilt und links wie rechts gleich."""
    if (around, square) not in known:
        power = lambda v: math.copysign(abs(v) ** square, v)
        dense = [(power(math.cos(TAU * k / 720)), power(math.sin(TAU * k / 720))) for k in range(-180, 181)]
        way = [0.0]
        for p, q in zip(dense, dense[1:]):
            way.append(way[-1] + math.dist(p, q))
        right, j = [], 0
        for k in range(around // 2):
            while way[j] < way[-1] * (k + 0.5) / (around // 2):
                j += 1
            right.append(dense[j])
        known[around, square] = right + [(-x, h) for x, h in reversed(right)]
    return known[around, square]


def shell(car, rings, tone, around=24, square=0.42, long=0.2, shift=None, ends=1):
    """Wie Car.hull, aber mit frei waehlbarer Teilung, sparsamen Enden und seitlichem Versatz shift(z).
    ring = (z, unten, oben, halbe Breite unten, halbe Breite oben), tone(z, hoch, seite, y)."""
    if FAR:
        around, long = max(8, 2 * round(around * .23)), long * 2.6
    sections, last, shape = [], len(rings) - 1, outline(around, square)
    for i in range(last):
        parts = max(1, round((rings[i + 1][0] - rings[i][0]) / long))
        for j in range(parts):
            t, value = j / parts, []
            for k in range(5):
                p, q = rings[i][k], rings[i + 1][k]
                a = beast_forms.slope(rings[i - 1][k], p, q, 1, 1) if i else q - p
                b = beast_forms.slope(p, q, rings[i + 2][k], 1, 1) if i + 2 <= last else q - p
                value.append((2 * t ** 3 - 3 * t * t + 1) * p + (t ** 3 - 2 * t * t + t) * a + (3 * t * t - 2 * t ** 3) * q + (t ** 3 - t * t) * b)
            sections.append(value)
    sections.append(list(rings[last]))

    def ring(s, f=1.0, push=0.0):
        z, y0, y1, w0, w1 = s
        return [Vector((x * f * (w0 + (w1 - w0) * (h * f + 1) / 2), (y0 + y1) / 2 + h * f * (y1 - y0) / 2, z + push)) for x, h in shape]

    def put(quad, s):
        c = sum(quad, Vector()) / len(quad)
        color = tone(c.z, (c.y - s[1]) / max(1e-5, s[2] - s[1]), c.x / max(1e-5, (s[3] + s[4]) / 2), c.y)
        car.raw([p + Vector((shift(p.z) if shift else 0, 0, 0)) for p in quad], color)
    rows = [ring(s) for s in sections]
    for s, t, r, q in zip(sections, sections[1:], rows, rows[1:]):
        mid = [(a + b) / 2 for a, b in zip(s, t)]
        for k in range(around):
            m = (k + 1) % around
            put([r[k], r[m], q[m], q[k]], mid)
    for s, r, way in ((sections[0], rows[0], -1), (sections[-1], rows[-1], 1)):
        if FAR:
            put(r, s)
            continue
        soft_ = min(0.05, (s[2] - s[1]) * 0.16)
        new = ring(s, 1 - soft_ * 1.6 / max(0.1, min(s[2] - s[1], s[3] + s[4])), way * soft_)
        for k in range(around):
            m = (k + 1) % around
            put([r[k], r[m], new[m], new[k]], s)
        for k in range(around // 2 - 1):
            a, b, c, d = new[k], new[k + 1], new[around - 2 - k], new[around - 1 - k]
            for i in range(ends):
                put([a.lerp(d, i / ends), b.lerp(c, i / ends), b.lerp(c, (i + 1) / ends), a.lerp(d, (i + 1) / ends)], s)


def house_paint(frame, roof, pillars, front, rear, low=0.10):
    """Fenster einer Kabine: Scheiben vorne und hinten, Seitenfenster zwischen den Pfosten."""
    def tone(z, h, side, y):
        if z > front or z < rear:
            return pane(0.8 if z > front else 0.4) if abs(side) < 0.84 and h > low + 0.14 else frame
        if h > roof or h < low or any(a <= z <= b for a, b in pillars):
            return frame
        return pane(h)
    return tone


def auto(name, grain):
    """Neuer Wagen, im Fernmodell mit "~" am Namen und grober Teilung."""
    car = Car(name + ("~" if FAR else ""))
    car.grain = .40 if FAR else grain
    return car


def rod(car, line, r, tone, seg=6):
    """Rohr, in der Ferne ein flaches Band aus hoechstens zwei Stuecken."""
    if not FAR:
        car.tube(line, r, tone, seg)
        return
    w = max(r) if isinstance(r, list) else r
    line = [Vector(line[0]), Vector(line[len(line) // 2]), Vector(line[-1])]
    for a, b in zip(line, line[1:]):
        car.always.append(([a - Vector((0, w, 0)), b - Vector((0, w, 0)), b + Vector((0, w, 0)), a + Vector((0, w, 0))], tone))


def rim(car, x, y, z, r, w, hub_, band_, seg):
    """Fernrad: Lauf, heller Ring, Kappe."""
    s = 1 if x > 0 else -1
    car.lathe((x, y, z), (s, 0, 0), [(-w, r, RUBBER), (w, r, RUBBER), (w, r * .80, band_), (w, r * .52, hub_), (w * 1.1, 0, hub_)] if seg > 6 else [(-w, r, RUBBER), (w, r, RUBBER), (w, r * .66, hub_), (w, 0, hub_)], seg)


def guard(car, x, y, z, r, wide, color, lip, steps, thick=.05):
    """Kotfluegel wie arch, in der Ferne nur Dach und Flanke."""
    if not FAR:
        arch(car, x, y, z, r, wide, color, lip, steps=steps, thick=thick)
        return
    s = 1 if x > 0 else -1
    at = lambda a, q, g: Vector((x + s * q, y + math.sin(a) * (r + g), z + math.cos(a) * (r + g)))
    for i in range(4):
        a, b = PI * i / 4, PI * (i + 1) / 4
        car.raw([at(a, -wide, thick), at(b, -wide, thick), at(b, wide, thick), at(a, wide, thick)], color)
        car.raw([at(a, wide, thick), at(b, wide, thick), at(b, wide, -.03), at(a, wide, -.03)], color)


def pot(car, name, tone, ring_=CHROME, seg=16):
    """Lampentoepfe wie bei waiter_car: vorne offen, das Auge sitzt 0.07 vor der Oeffnung."""
    (ex, ey, ez), size = EYES[name]
    r, z = 0.2 * size, ez - 0.07
    for s in SIDES:
        if FAR:
            car.lathe((s * ex, ey, z), (0, 0, 1), [(-0.36 * size, r * 0.45, tone), (-.02, r * 1.2, ring_), (-.03, r * 0.95, COAL), (-.06, 0, COAL)], 6 if seg < 16 else 9)
            continue
        car.lathe((s * ex, ey, z), (0, 0, 1), [(-0.36 * size, r * 0.45, tone), (-0.16 * size, r * 1.02, tone), (-0.02, r * 1.16, tone)], seg)
        car.lathe((s * ex, ey, z), (0, 0, 1), [(-0.04, r * 1.14, ring_), (0.0, r * 1.25, ring_), (0.02, r * 1.14, ring_), (-0.02, r * 0.99, COAL), (-0.06, 0, COAL)], seg)


def lips(car, y, z, w, tone=LIPS, full=1.0, bend=0.05):
    """Geschminkter Mund mit Amorbogen, gewoelbt um die Nase."""
    at = lambda q, v: (q * w, y + v * full * w, z - bend * q * q)
    if FAR:
        car.always += [([Vector(at(*p)) + Vector((0, 0, .03)) for p in ((-1, .16), (-.35, .40), (0, .26), (.35, .40), (1, .16))], tone), ([Vector(at(*p)) + Vector((0, 0, .03)) for p in ((-1, .16), (0, .26), (1, .16), (.4, -.26), (-.4, -.26))], mix(tone, PINK, .2))]
        return
    car.tube([at(-1, 0.16), at(-0.55, 0.22), at(-0.22, 0.30), at(0, 0.18), at(0.22, 0.30), at(0.55, 0.22), at(1, 0.16)], [0.006, 0.024 * full, 0.034 * full, 0.026 * full, 0.034 * full, 0.024 * full, 0.006], tone, 6)
    car.tube([at(-1, 0.16), at(-0.55, -0.02), at(0, -0.12), at(0.55, -0.02), at(1, 0.16)], [0.006, 0.036 * full, 0.046 * full, 0.036 * full, 0.006], mix(tone, PINK, 0.25), 6)


def bow(car, c, w, tone, knot, turn=None, tails=0.0, seg=8):
    """Schleife, w = halbe Breite. turn dreht sie um c, tails ist die Laenge der Enden."""
    first, c = len(car.faces), Vector(c)
    for s in SIDES if FAR else ():
        a, b = [Vector((s * w * .06, h * w * .12, d * w * .08)) for h, d in ((-1, -1), (1, -1), (1, 1), (-1, 1))], [Vector((s * w * .95, h * w * .42 + .05 * w, d * w * .18)) for h, d in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        for k in range(4):
            car.raw([a[k], a[(k + 1) % 4], b[(k + 1) % 4], b[k]], tone)
        car.raw(b, tone)
    for s in () if FAR else SIDES:
        car.loft([((s * w * 0.06, 0, 0), w * 0.10, w * 0.11, tone), ((s * w * 0.42, 0.02 * w, 0), w * 0.20, w * 0.34, tone), ((s * w * 0.78, 0.05 * w, 0), w * 0.24, w * 0.42, mix(tone, WHITE, 0.35)), ((s * w * 0.97, 0.05 * w, 0), w * 0.14, w * 0.33, tone)], seg)
        car.raw([(s * w * 0.20, 0, w * 0.20), (s * w * 0.88, 0.22 * w, w * 0.27), (s * w * 0.88, 0.12 * w, w * 0.27)], mix(tone, LEATHER, 0.45))  # Falte
        if tails:
            a, b = s * w * 0.10, s * w * 0.46
            for z in (-0.02, 0.02):
                car.raw([(a, 0, z), (a + s * w * 0.20, 0, z), (b + s * w * 0.24, -tails, z - 0.03), (b - s * w * 0.08, -tails * 0.92, z - 0.03)], tone)
    car.ball((0, 0, 0), (w * 0.15, w * 0.17, w * 0.21), knot, LOW_POLY(seg, 5), LOW_POLY(6, 4))
    m = turn or Matrix.Identity(3)
    for i in range(first, len(car.faces)):
        points, color = car.faces[i]
        car.faces[i] = ([m @ p + c for p in points], color)


class Stuck:
    """Legt Punkte und Schoenheitsflecken auf das fertige Blech."""

    def __init__(self, car):
        self.car, verts, polys = car, [], []
        for points, _ in car.faces:
            polys.append(tuple(range(len(verts), len(verts) + len(points))))
            verts += points
        self.tree = beast_forms.BVHTree.FromPolygons(verts, polys)

    def on(self, start, aim, lift=0.0):
        aim = Vector(aim).normalized()
        hit = self.tree.ray_cast(Vector(start), aim, 20)
        if hit[0] is None:
            raise ValueError("%s: neben dem Blech bei %s" % (self.car.name, tuple(start)))
        n = hit[1] if hit[1].dot(aim) < 0 else -hit[1]
        return hit[0] + (n * 0.6 - aim * 0.4) * lift

    def spot(self, start, aim, r, tone, n=8, lift=0.007, high=1.0):
        aim, n = Vector(aim).normalized(), LOW_POLY(n, 5)
        u = aim.cross(Vector((0, 1, 0)) if abs(aim.y) < 0.8 else Vector((0, 0, 1))).normalized()
        w = aim.cross(u)
        lift *= LOW_POLY(1, 3)
        ring = [self.on(Vector(start) + u * r * math.cos(TAU * k / n) + w * r * high * math.sin(TAU * k / n), aim, lift) for k in range(n)]
        mid = self.on(start, aim, lift * 1.4)
        if FAR:
            self.car.always.append((ring, tone))
            return
        for k in range(n):
            self.car.always.append(([mid, ring[k], ring[(k + 1) % n]], tone))


def tailpipe(car, name, c, r=0.045, tone=CHROME):
    """Auspuffrohr nach hinten, die Stelle merkt sich PIPES."""
    if FAR:
        return
    c = Vector(c)
    car.lathe(c + Vector((0, 0, 0.16)), (0, 0, -1), [(0, r, tone), (0.16, r * 1.12, tone), (0.16, r * 0.78, COAL), (0.10, 0, INK)], 10)
    PIPES[name] = tuple(round(v, 2) for v in c)


# ================================================================ Damen

def lady_belle():
    """Rundes Coupe der Fuenfziger: geschwungene Kotfluegel, schmale Taille, rote Lippen, Schoenheitsfleck, Schleife an der Dachkante."""
    car = auto("ladyBelle", 0.11)
    def body(z, h, side, y):
        if h < 0.13:
            return COAL
        return LIGHT if h > 0.80 else BASE
    shell(car, [(-2.05, .42, .78, .46, .36), (-1.80, .34, .92, .66, .54), (-1.15, .30, .98, .74, .64), (-.35, .30, .95, .68, .60), (.50, .30, .96, .70, .62), (1.30, .32, .95, .68, .54), (1.85, .36, .86, .56, .40), (2.10, .42, .72, .40, .28)], body, 36, 0.46, 0.14)
    shell(car, [(-1.38, .88, 1.00, .52, .42), (-1.02, .90, 1.20, .60, .46), (-.45, .90, 1.33, .63, .48), (.05, .90, 1.32, .63, .48), (.45, .90, 1.15, .60, .50), (.74, .88, .97, .54, .46)],
          house_paint(LIGHT, 0.82, ((-1.4, -.86), (-.32, -.22), (.16, .30)), .26, -.92), 32, 0.44, 0.10)
    for s in SIDES:
        # Die Kotfluegel sind eigene Koerper und werden ueber den Raedern hochgezogen
        front = lambda z: s * (0.74 if z < 1.25 else 0.74 - 0.13 * min(1, (z - 1.25) / 0.7))
        sweep = lambda z, h, side, y: COAL if h < 0.05 else CREAM if side * s > 0.55 and 0.28 < h < 0.62 and -1.75 < z < 0.75 else LIGHT if h > 0.72 else BASE
        shell(car, [(-.45, .42, .74, .05, .04), (.10, .34, .84, .17, .13), (.68, .34, .92, .25, .19), (1.28, .58, .96, .27, .21), (1.72, .42, .90, .24, .18), (1.97, .47, .84, .18, .14)], sweep, 20, 0.55, 0.15, front)
        shell(car, [(-2.10, .46, .76, .12, .09), (-1.82, .38, .92, .23, .17), (-1.30, .58, 1.00, .26, .20), (-.72, .34, .92, .24, .18), (-.15, .34, .80, .13, .10), (.18, .40, .70, .04, .03)], sweep, 20, 0.55, 0.15, lambda z: s * 0.745)
        for z in (1.28, -1.30):
            if FAR:
                rim(car, s * .84, .345, z, .345, .13, CHROME, CREAM, 9)
            else:
                disc_wheel(car, s * .84, .345, z, .345, .13, CHROME, CREAM, 20)
        car.ball((s * .74, .66, -2.11), (.085, .10, .05), EMBER, LOW_POLY(9, 5), LOW_POLY(6, 4))
        if FAR:
            continue
        car.lathe((s * .74, .66, -2.10), (0, 0, -1), [(-.02, .12, GOLD), (.03, .12, GOLD), (.03, .09, GOLD)], 12)
        # Spiegel mit Perlenohrring
        car.tube([(s * .60, .95, .52), (s * .76, 1.00, .55)], 0.014, GOLD, 5)
        car.ball((s * .80, 1.02, .55), (.055, .065, .035), GOLD, 8, 6)
        car.ball((s * .80, .905, .55), .042, PEARL, 8, 6)
        car.handle(s * .70, .86, -.10, GOLD)
    pot(car, "ladyBelle", LIGHT, GOLD)
    rod(car, [(-.80, .33, 1.93), (-.45, .31, 2.13), (0, .30, 2.19), (.45, .31, 2.13), (.80, .33, 1.93)], .040, CHROME, 7)
    rod(car, [(-.80, .40, -2.02), (-.45, .38, -2.10), (0, .38, -2.11), (.45, .38, -2.10), (.80, .40, -2.02)], .040, CHROME, 7)
    lips(car, .475, 2.17, .21, LIPS, 1.0, .07)
    if not FAR:  # Kuehlerfigur: goldenes Herz
        heart = [(0, -.060), (.045, -.010), (.058, .030), (.040, .058), (.014, .052), (0, .034)]
        heart = [(u, v) for u, v in heart] + [(-u, v) for u, v in reversed(heart[1:-1])]
        for k in range(len(heart)):
            (u0, v0), (u1, v1) = heart[k], heart[(k + 1) % len(heart)]
            for d in SIDES:
                car.raw([(u0, .985 + v0, 1.70), (u1, .985 + v1, 1.70), (0, .99, 1.70 + d * .030)], GOLD)
    bow(car, (0, 1.265, -.98), .40, CREAM, GOLD, Matrix.Rotation(-0.35, 3, "X"), .26)
    skin_ = Stuck(car)
    skin_.spot((.285, .60, 4), (0, 0, -1), .020, INK, 7, .010)
    tailpipe(car, "ladyBelle", (-.42, .30, -2.15))
    return car


def lady_mini():
    """Kugeliger Kleinwagen mit cremefarbenen Punkten, Weisswandreifen und Schleife an der Dachseite (+x)."""
    car = auto("ladyMini", 0.11)
    body = lambda z, h, side, y: COAL if h < 0.11 else LIGHT if h > 0.84 else BASE
    shell(car, [(-1.66, .40, .76, .40, .30), (-1.38, .30, .97, .64, .52), (-.70, .26, 1.05, .79, .70), (0, .26, 1.07, .81, .73), (.70, .27, 1.05, .79, .68), (1.22, .32, 1.00, .70, .54), (1.58, .42, .84, .50, .36)], body, 36, 0.54, 0.13)
    shell(car, [(-1.28, .94, 1.08, .54, .40), (-.98, .96, 1.36, .65, .46), (-.42, .96, 1.53, .70, .50), (.18, .96, 1.53, .70, .50), (.64, .96, 1.33, .67, .50), (.94, .94, 1.08, .58, .45)],
          house_paint(LIGHT, 0.80, ((-1.3, -.84), (-.20, -.10), (.36, .46)), .44, -.90), 32, 0.50, 0.10)
    for s in SIDES:
        for z in (1.02, -1.04):
            guard(car, s * .775, .33, z, .385, .155, LIGHT, GOLD, 12)
            if FAR:
                rim(car, s * .775, .33, z, .33, .125, CHROME, WHITE, 9)
                continue
            car.lathe((s * .775, .33, z), (s, 0, 0), [(-.12, 0, COAL), (-.12, .28, RUBBER), (-.07, .33, RUBBER), (.08, .33, RUBBER), (.125, .285, WHITE), (.13, .165, COAL), (.10, .15, CHROME), (.145, .06, GOLD), (.155, 0, GOLD)], 18)  # Weisswand
        car.ball((s * .46, .70, -1.66), (.085, .11, .05), EMBER, LOW_POLY(9, 5), LOW_POLY(6, 4))
        if FAR:
            continue
        car.lathe((s * .46, .70, -1.63), (0, 0, -1), [(-.02, .125, GOLD), (.02, .125, GOLD), (.02, .09, GOLD)], 12)
        car.handle(s * .80, .93, -.14, GOLD)
    pot(car, "ladyMini", LIGHT, GOLD)
    for way, z in ((1, 1.70), (-1, -1.71)):
        rod(car, [(-.62, .37, z - way * .16), (-.35, .35, z - way * .02), (0, .345, z + way * .02), (.35, .35, z - way * .02), (.62, .37, z - way * .16)], .036, CHROME, 7)
    lips(car, .555, 1.665, .18, LIPS, 1.05, .07)
    bow(car, (.46, 1.395, -.12), .295, CREAM, GOLD, Matrix.Rotation(0.5, 3, "Y") @ Matrix.Rotation(-0.62, 3, "Z"))
    skin_, down = Stuck(car), (0, -1, 0)
    for x, z, r in ((0, 1.16, .105), (.36, 1.20, .080), (-.36, 1.20, .080), (-.12, -.42, .11), (-.36, -.10, .09), (.12, .10, .08), (.02, -.75, .08), (.30, -1.30, .075), (-.22, -1.34, .085)):
        skin_.spot((x, 5, z), down, r, CREAM, 8)
    for s in SIDES:
        for y, z, r in ((.72, .36, .085), (.52, .05, .075), (.77, -.18, .075), (.56, -.44, .085)):
            skin_.spot((s * 4, y, z), (-s, 0, 0), r, CREAM, 8)
        skin_.spot((s * .28, .555, 4), (0, 0, -1), .048, mix(PINK, CREAM, .25), 8, .006)
    tailpipe(car, "ladyMini", (-.36, .29, -1.74), .040)
    return car


# ================================================================ Kinder

def toy_wheel(car, x, y, z, r, w, hub_=MUSTARD, band_=WHITE, seg=12):
    """Kinderrad: dick, mit Farbkappe."""
    if FAR:
        rim(car, x, y, z, r, w, hub_, band_, 6)
        return
    s = 1 if x > 0 else -1
    car.lathe((x, y, z), (s, 0, 0), [(-w, 0, COAL), (-w, .86 * r, RUBBER), (-.4 * w, r, RUBBER), (.5 * w, r, RUBBER), (w, .84 * r, band_), (w, .60 * r, hub_), (1.15 * w, 0, hub_)], seg)


def grin(car, y, z, w, mood, bend, r):
    """Laecheln, in der Ferne ein flacher Streifen."""
    if not FAR:
        car.smile(y, z, w, mood, INK, bend, r)
        return
    at = lambda q, d: Vector((q * w, y + mood * q * q + d, z + .02 - bend * q * q))
    for a, b in ((-1, 0), (0, 1)):
        car.always.append(([at(a, -r), at(b, -r), at(b, r), at(a, r)], INK))


def kid_bug():
    """Pausbaeckiger Kaefer mit Propellermuetze."""
    car = auto("kidBug", 0.10)
    shell(car, [(-.97, .26, .48, .20, .16), (-.74, .19, .66, .36, .30), (-.20, .17, .74, .42, .36), (.38, .17, .72, .42, .36), (.74, .20, .64, .36, .28), (.91, .28, .52, .24, .18)], lambda z, h, side, y: COAL if h < .10 else LIGHT if h > .82 else BASE, 20, 0.56, 0.21)
    shell(car, [(-.72, .60, .69, .29, .22), (-.46, .62, .86, .35, .26), (-.05, .62, .935, .37, .27), (.26, .62, .84, .35, .27), (.47, .60, .68, .31, .25)], house_paint(LIGHT, .80, ((-.8, -.46), (-.14, -.06), (.14, .22)), .18, -.50), 18, 0.50, 0.14)
    for s in SIDES:
        for z in (.55, -.57):
            car.ball((s * .425, .335, z), (.172, .175, .30), lambda d: COAL if d.y < -.55 else LIGHT if d.y > .25 else BASE, LOW_POLY(12, 5), LOW_POLY(7, 4))
            toy_wheel(car, s * .505, .19, z, .19, .070)
        if not FAR:
            car.ball((s * .24, .46, -.95), (.042, .050, .03), EMBER, 7, 5)
    pot(car, "kidBug", LIGHT, CREAM, 14)
    grin(car, .335, .945, .15, .055, .05, .016)
    # Muetze: bunte Keile, Krempe, goldener Propeller
    n, rows, c = LOW_POLY(12, 6), ((.205, 0), (.175, .065), (.09, .115), (0, .13)) if not FAR else ((.205, 0), (0, .13)), Vector((0, .905, -.08))
    at = lambda k, r, y: c + Vector((r * math.cos(TAU * k / n), y, r * math.sin(TAU * k / n)))
    for (r0, y0), (r1, y1) in zip(rows, rows[1:]):
        for k in range(n):
            car.raw([at(k, r0, y0), at(k + 1, r0, y0), at(k + 1, r1, y1), at(k, r1, y1)], (CARPET, MUSTARD, OCEAN)[k // LOW_POLY(2, 1) % 3])
    if FAR:
        return car
    car.sheet([c + Vector((-.17, .01, .11)), c + Vector((.17, .01, .11)), c + Vector((.12, -.01, .29)), c + Vector((-.12, -.01, .29))], CARPET, .012, 1)
    car.lathe(c + Vector((0, .12, 0)), (0, 1, 0), [(0, .022, GOLD), (.05, .018, GOLD), (.065, 0, GOLD)], 7)
    for s in SIDES:
        car.raw([c + Vector((s * .01, .155, -.02)), c + Vector((s * .15, .175, -.045)), c + Vector((s * .17, .165, .02)), c + Vector((s * .01, .155, .02))], GOLD)
    skin_ = Stuck(car)
    for s in SIDES:
        skin_.spot((s * .205, .355, 3), (0, 0, -1), .034, PINK, 7, .006)
    tailpipe(car, "kidBug", (-.18, .22, -1.03), .028)
    return car


def kid_van():
    """Minibus mit Zahnluecke und Ranzen am Heck."""
    car = auto("kidVan", 0.10)
    def paint_(z, h, side, y):
        if h < .07:
            return COAL
        front = z > .68
        if h > .90:
            return CREAM
        if .60 < h < .88:
            if front and abs(side) < .88:
                return GLASS if abs(side) < .07 else pane(h)
            if not front and z > -.80 and not any(a < z < b for a, b in ((.18, .30), (-.30, -.20), (.60, .70))):
                return pane(h)
            return LIGHT
        return LIGHT if h > .52 else BASE
    shell(car, [(-.88, .22, 1.10, .42, .38), (-.72, .16, 1.23, .50, .45), (.40, .16, 1.24, .51, .45), (.74, .16, 1.18, .50, .43), (.90, .24, 1.04, .42, .34)], paint_, 24, 0.36, 0.14)
    for s in SIDES:
        for z in (.56, -.54):
            guard(car, s * .485, .20, z, .225, .105, LIGHT, CREAM, 7, .035)
            toy_wheel(car, s * .50, .19, z, .19, .075, CARPET)
        if not FAR:
            car.ball((s * .33, .46, -.91), (.045, .07, .03), EMBER, 7, 5)
    pot(car, "kidVan", LIGHT, CREAM, 14)
    # Lachender Mund mit zwei Zaehnen und Luecke
    z, n = .972, LOW_POLY(8, 4)
    smile = [(-.17 + .34 * k / n, .375 - .085 * math.sin(PI * k / n)) for k in range(n + 1)]
    car.always.append(([Vector((x, y, z)) for x, y in [(.17, .395), (-.17, .395)] + smile[:1] + smile[1:-1] + smile[-1:]], rgb(110, 22, 38)))
    for s in SIDES:
        x = s * .065
        car.always.append(([Vector((x - .032, .395, z + .008)), Vector((x + .032, .395, z + .008)), Vector((x + .028, .345, z + .008)), Vector((x - .028, .345, z + .008))], WHITE))
    if FAR:
        car.always.append(([Vector(p) for p in ((-.33, .84, .955), (.33, .84, .955), (.30, 1.00, .925), (-.30, 1.00, .925))], pane(.7)))
        car.raw([(-.22, .36, -1.03), (.22, .36, -1.03), (.22, .76, -1.03), (-.22, .76, -1.03)], WINE)
        for s in SIDES:
            car.raw([(s * .22, .36, -1.03), (s * .22, .76, -1.03), (s * .22, .76, -.88), (s * .22, .36, -.88)], CARPET)
        return car
    car.tube([(-.20, .405, .955), (-.19, .385, .965), (0, .285, .975), (.19, .385, .965), (.20, .405, .955)], .012, INK, 5)
    car.tube([(-.36, .245, .90), (0, .235, .965), (.36, .245, .90)], .022, CHROME, 6)
    # Ranzen
    car.box((0, .56, -.965), (.44, .40, .13), WINE)
    car.box((0, .665, -1.015), (.45, .20, .050), CARPET)
    for s in SIDES:
        car.box((s * .12, .555, -1.032), (.045, .09, .024), GOLD)
        car.tube([(s * .15, .74, -.95), (s * .15, .84, -.93), (s * .15, .90, -.90)], .018, LEATHER, 5)
    skin_ = Stuck(car)
    for s in SIDES:
        skin_.spot((s * .26, .415, 3), (0, 0, -1), .032, PINK, 7, .006)
    tailpipe(car, "kidVan", (-.28, .20, -.99), .028)
    return car


def kid_race():
    """Seifenkiste mit leerem Startnummernfeld und Fahrradwimpel (bis 1.5)."""
    car = auto("kidRace", 0.10)
    def paint_(z, h, side, y):
        if h < .08:
            return COAL
        if h > .80 and abs(side) < .66 and -.42 < z < .06:
            return INK
        if abs(side) < .20 and h > .5:
            return CREAM
        return LIGHT if h > .72 else BASE
    shell(car, [(-1.04, .32, .50, .16, .12), (-.80, .20, .62, .33, .28), (-.20, .16, .61, .37, .32), (.35, .16, .58, .36, .30), (.74, .18, .55, .38, .30), (.92, .26, .50, .34, .26)], paint_, 22, 0.52, 0.16)
    shell(car, [(-1.02, .48, .56, .05, .04), (-.78, .50, .80, .12, .09), (-.54, .50, .93, .16, .12), (-.42, .50, .88, .14, .11)], lambda z, h, side, y: LEATHER if z > -.45 else CREAM if abs(side) < .35 and h > .6 else LIGHT, 14, 0.6, 0.15)  # Kopfstuetze
    car.raw([(-.19, .565, .10), (.19, .565, .10), (.15, .74, .02), (-.15, .74, .02)], SHINE_GLASS)
    for s in SIDES if FAR else ():
        for z in (.56, -.66):
            rim(car, s * .535, .225, z, .225, .062, CARPET, WHITE, 7)
    if FAR:
        pot(car, "kidRace", LIGHT, CHROME, 14)
        grin(car, .315, .965, .14, .050, .05, .015)
        car.raw([(-.26, .50, -.95), (-.24, .50, -.95), (-.25, 1.49, -1.0)], WHITE)
        car.raw([(-.25, 1.49, -1.0), (-.25, 1.25, -.985), (-.24, 1.33, -.62)], CARPET)
        skin_ = Stuck(car)
        skin_.spot((0, 3, .46), (0, -1, 0), .150, WHITE, 12, .018)
        for s in SIDES:
            skin_.spot((s * 3, .385, -.05), (-s, 0, 0), .110, WHITE, 10, .016)
        return car
    car.tube([(-.19, .565, .10), (-.15, .745, .02), (.15, .745, .02), (.19, .565, .10)], .012, CHROME, 5)
    car.torus((0, .655, -.07), (0, .5, 1), .085, .014, COAL, 12, 5)
    for z, x in ((.56, .535), (-.66, .535)):
        car.bar((-x, .225, z), (x, .225, z), .022, CHROME, 6)
        for s in SIDES:
            toy_wheel(car, s * x, .225, z, .225, .062, CARPET, WHITE, 14)
            for k in range(3):  # Speichen
                e = Vector((0, math.sin(TAU * k / 6), math.cos(TAU * k / 6))) * .115
                car.always.append(([Vector((s * .608, .225, z)) + e + Vector((0, -e.z, e.y)) * .14, Vector((s * .608, .225, z)) + e - Vector((0, -e.z, e.y)) * .14, Vector((s * .608, .225, z)) - e - Vector((0, -e.z, e.y)) * .14, Vector((s * .608, .225, z)) - e + Vector((0, -e.z, e.y)) * .14], GOLD))
    pot(car, "kidRace", LIGHT, CHROME, 14)
    car.smile(.315, .965, .14, .050, INK, .05, .015)
    car.tube([(-.24, .50, -.93), (-.245, 1.0, -.98), (-.25, 1.49, -1.0)], .009, WHITE, 5)
    for z0 in (0, .006):
        car.always.append(([Vector((-.25 + z0, 1.49, -1.0)), Vector((-.25 + z0, 1.25, -.985)), Vector((-.24 + z0, 1.33, -.62))], CARPET if z0 == 0 else MUSTARD))
    skin_ = Stuck(car)
    skin_.spot((0, 3, .46), (0, -1, 0), .165, INK, 12, .006)
    skin_.spot((0, 3, .46), (0, -1, 0), .140, WHITE, 12, .018)
    for s in SIDES:
        skin_.spot((s * 3, .385, -.05), (-s, 0, 0), .125, INK, 10, .006)
        skin_.spot((s * 3, .385, -.05), (-s, 0, 0), .104, WHITE, 10, .016)
    tailpipe(car, "kidRace", (.16, .30, -1.08), .032)
    return car


# ================================================================ Tankwart

def host_car():
    """Tankwart: schmal und aufrecht, weinrote Livree, Goldknoepfe, Schirmmuetze, Fliege, Schnurrbart. Arme (hostArm) an (+-.56, .95, .25)."""
    car = auto("hostCar", 0.09)
    def suit(z, h, side, y):
        if y < .29:
            return COAL
        if .40 < y < .455:
            return GOLD
        if not FAR and z > .66 and .455 < y < .90 and abs(side) < .10 + .42 * (y - .455):
            return CREAM if abs(side) < .04 + .36 * (y - .455) else GOLD
        return LIVERY_DARK if y < .40 else LIVERY
    shell(car, [(-.90, .30, .80, .26, .20), (-.72, .22, 1.04, .39, .32), (-.20, .20, 1.16, .46, .40), (.35, .20, 1.27, .46, .40), (.68, .21, 1.28, .43, .36), (.84, .27, 1.19, .36, .29)], suit, 28, 0.42, 0.105, ends=8)
    shell(car, [(-.56, 1.04, 1.15, .28, .23), (-.34, 1.08, 1.45, .33, .25), (.06, 1.10, 1.55, .35, .26), (.38, 1.12, 1.45, .34, .27), (.60, 1.14, 1.26, .31, .26)], house_paint(LIVERY, .80, ((-.6, -.30), (-.02, .06), (.24, .32)), .30, -.34), 20, 0.46, 0.12)
    for s in SIDES:
        for z in (.52, -.52):
            guard(car, s * .455, .25, z, .285, .115, LIVERY_DARK, GOLD, 9, .04)
            if FAR:
                rim(car, s * .48, .24, z, .24, .085, GOLD, WHITE, 8)
            else:
                disc_wheel(car, s * .48, .24, z, .24, .085, GOLD, WHITE, 16)
        if FAR:
            car.raw([(s * .012, .955, .97), (s * .012, .905, .97), (s * .165, .870, .955), (s * .235, .965, .92), (s * .12, .935, .965)], rgb(62, 40, 34))
            car.raw([(s * .0, .775, .95), (s * .135, .710, .95), (s * .135, .840, .95)], INK)
            continue
        car.ball((s * .515, .95, .25), (.085, .095, .095), LIVERY, 12, 8)  # Schulter
        car.ball((s * .505, 1.030, .25), (.085, .026, .090), GOLD, 10, 5)  # Epaulette
        car.ball((s * .24, .62, -.915), (.05, .05, .03), EMBER, 7, 5)
        # Schnurrbart mit aufgedrehten Spitzen
        car.tube([(s * .012, .935, .925), (s * .085, .915, .935), (s * .165, .895, .915), (s * .225, .925, .885), (s * .215, .965, .880)], [.018, .030, .022, .013, .004], rgb(62, 40, 34), 7)
        # Fliege
        car.loft([((s * .018, .755, .905), .020, .025, INK), ((s * .095, .755, .905), .028, .062, INK), ((s * .135, .755, .895), .022, .066, INK)], 7)
    pot(car, "hostCar", LIVERY, GOLD, 16)
    if not FAR:
        car.ball((0, .755, .915), .026, GOLD, 7, 5)
        car.smile(.858, .905, .05, .012, INK, .012, .009)
        skin_ = Stuck(car)
    else:
        car.always.append(([Vector(p) for p in ((-.11, .47, .925), (.11, .47, .925), (.23, .89, .925), (-.23, .89, .925))], CREAM))
    for y in (.66, .58, .50) if not FAR else ():
        for s in SIDES:
            car.ball(skin_.on((s * .115 * (y + .32), y, 3), (0, 0, -1), .004), .020, GOLD, 6, 4)
    rod(car, [(-.42, .27, .78), (0, .26, .93), (.42, .27, .78)], .026, GOLD, 7)
    rod(car, [(-.38, .30, -.86), (0, .29, -.92), (.38, .30, -.86)], .026, GOLD, 7)
    # Schirmmuetze: Goldband, weicher Teller, lackierter Schirm nach vorne
    c, n = Vector((0, 1.535, .06)), LOW_POLY(22, 9)
    at = lambda k, r, y, lean=0.0: c + Vector((r * .92 * math.cos(TAU * k / n), y + lean * r * math.sin(TAU * k / n), r * 1.10 * math.sin(TAU * k / n)))
    rows = ((.275, 0, 0, GOLD), (.275, .045, 0, LIVERY), (.285, .100, .02, LIVERY), (.370, .175, .12, GOLD), (.372, .190, .12, LIVERY), (.300, .215, .12, LIVERY), (0, .225, .12, LIVERY))
    if FAR:
        rows = (rows[0], rows[2], rows[3], rows[5], rows[6])
    for (r0, y0, l0, tone), (r1, y1, l1, _) in zip(rows, rows[1:]):
        for k in range(n):
            car.raw([at(k, r0, y0, l0), at(k + 1, r0, y0, l0), at(k + 1, r1, y1, l1), at(k, r1, y1, l1)], tone)
    for j in range(LOW_POLY(8, 3)):  # Schirm
        a, b = PI * (.14 + .72 * j / LOW_POLY(8, 3)), PI * (.14 + .72 * (j + 1) / LOW_POLY(8, 3))
        p = lambda t, r, y: c + Vector((r * .92 * math.cos(t), y, r * 1.10 * math.sin(t)))
        far = lambda t: .275 + .155 * max(0, math.sin((t / PI - .14) / .72 * PI)) ** .6
        for d in (0, .014) if not FAR else (0,):
            car.raw([p(a, .272, .02 + d), p(b, .272, .02 + d), p(b, far(b), -.035 + d), p(a, far(a), -.035 + d)], INK)
        if FAR:
            continue
        car.raw([p(a, far(a), -.035), p(b, far(b), -.035), p(b, far(b), -.018), p(a, far(a), -.018)], GOLD)
    if FAR:
        return car
    star(car, c + Vector((0, .088, .315)), (0, .1, 1), .050, HOT)
    tailpipe(car, "hostCar", (-.20, .24, -.93), .030, GOLD)
    return car


def host_arm():
    """Arm in Livree, Ursprung Schulter, gestreckt nach +z, Handflaeche bei z = .95. Links und rechts gleich."""
    car = Car("hostArm")
    car.grain = 0.12
    car.ball((0, 0, 0), .078, LIVERY, 8, 6)
    car.tube([(0, 0, 0), (0, -.012, .34), (0, 0, .70)], [.070, .066, .056], LIVERY, 9)
    car.lathe((0, 0, .66), (0, 0, 1), [(0, .060, GOLD), (.02, .068, GOLD), (.05, .068, GOLD), (.06, .058, WHITE), (.10, .050, WHITE)], 10)
    car.ball((0, 0, .825), (.052, .042, .072), WHITE, 8, 6)
    for k in range(3):  # Finger, Daumen oben
        car.tube([(-.030 + .030 * k, -.012, .86), (-.031 + .031 * k, -.014, .945)], [.016, .012], WHITE, 5)
    car.tube([(0, .030, .80), (0, .058, .87)], [.017, .012], WHITE, 5)
    return car


def host_cloth():
    """Poliertuch .35 x .30, Ursprung am Griffpunkt (Mitte oben), haengt nach unten."""
    m = Plain("hostCloth", 0.0)
    nx, ny = 6, 4
    at = lambda i, j: (.35 * (i / nx - .5) * (.55 + .45 * min(1, j / ny * 1.6)), .02 - .30 * j / ny + .02 * math.sin(1.3 * i) * (j / ny), .026 * math.sin(1.45 * i + .5 * j) * (.6 + j / ny))
    for i in range(nx):
        for j in range(ny):
            m.face([at(i, j), at(i + 1, j), at(i + 1, j + 1), at(i, j + 1)], GOLD if j == ny - 1 else WHITE if i % 2 else PEARL)


# ================================================================ Zubehoer der Wagen

def car_lash():
    """Fuenf geschwungene Wimpernkeile auf der Lidkante von erLuxLid, Ursprung Augenmitte. Dreht mit dem Lid mit."""
    m = Plain("carLash", 0.0)
    dark, blue = rgb(38, 30, 46), rgb(70, 52, 92)
    for k in range(5):
        q = (k - 2) / 2
        x0 = .120 * q
        z0, long = math.sqrt(.219 ** 2 - x0 * x0) - .012, 1 - .14 * abs(q)
        line = [(x0, .004, z0), (x0 + .018 * q, .022 * long, z0 + .085 * long), (x0 + .045 * q, .070 * long, z0 + .165 * long), (x0 + .072 * q, .138 * long, z0 + .205 * long)]
        wide = (.031, .029, .019, .0)
        for (a, wa), (b, wb) in zip(zip(line, wide), zip(line[1:], wide[1:])):
            a, b = Vector(a), Vector(b)
            up = Vector((0, .55, -.45))
            ra = [a + Vector((-wa, 0, 0)), a + up * wa, a + Vector((wa, 0, 0)), a - up * wa]
            rb = [b + Vector((-wb, 0, 0)), b + up * wb, b + Vector((wb, 0, 0)), b - up * wb]
            for i in range(4):
                j = (i + 1) % 4
                m.face([ra[i], ra[j], rb[j], rb[i]] if wb else [ra[i], ra[j], b], blue if i == 1 else dark)


def far_eyes():
    """Sparsame Fassungen von carEye, carLid und erLuxLid: gleiche Radien, Ursprung und Farben."""
    glow = lambda c: tuple(min(1, v * 1.04) for v in c)
    eye, n = Plain("carEye~", 0.0), 10
    on = lambda a, k, r=.2: Vector((math.sin(math.radians(a)) * math.cos(TAU * k / n), math.sin(math.radians(a)) * math.sin(TAU * k / n), math.cos(math.radians(a)))) * r
    for (a0, a1, tone) in ((0, 30, INK), (30, 44, rgb(88, 176, 210)), (44, 56, rgb(26, 66, 92)), (56, 96, WHITE), (96, 140, WHITE), (140, 180, WHITE)):
        for k in range(n):
            eye.face([on(a0, k), on(a0, k + 1), on(a1, k + 1), on(a1, k)][1 if a0 == 0 else 0:3 if a1 == 180 else 4], glow(tone))
    d = Vector((-.050, .062, math.sqrt(.04 - .0025 - .003844))).normalized()
    u = d.cross(Vector((0, 1, 0))).normalized()
    eye.face([d * .2045 + (u * math.cos(TAU * k / 6) + d.cross(u) * math.sin(TAU * k / 6)) * .034 for k in range(6)], WHITE)
    shell_ = lambda r, t, p: Vector((r * math.cos(t), r * math.sin(t) * math.sin(p), r * math.sin(t) * math.cos(p)))
    for name, tone, edge, brow, bp in (("carLid~", rgb(126, 120, 126), rgb(126, 120, 126), COAL, .50), ("erLuxLid~", rgb(222, 196, 164), rgb(150, 104, 138), rgb(236, 178, 84), .66)):
        lid, wide, cuts = Plain(name, 0.0), 8, (0, 22, 54, 86, 118, 150)
        for i in range(wide):
            t0, t1 = PI * i / wide, PI * (i + 1) / wide
            for j, (p0, p1) in enumerate(zip(cuts, cuts[1:])):
                p0, p1 = math.radians(p0), math.radians(p1)
                lid.face([shell_(.217, t0, p0), shell_(.217, t1, p0), shell_(.217, t1, p1), shell_(.217, t0, p1)][1 if i == 0 else 0:3 if i == wide - 1 else 4], glow(edge if j == 0 else tone))
            if 0 < i < wide - 1 or name[0] == "e":  # Lidstrich als schmales Band auf der Kante
                a, b = (shell_(.2185, t, .0) for t in (t0, t1))
                lid.face([a, b, b * 1.025 + Vector((0, .014, 0)), a * 1.025 + Vector((0, .014, 0))][1 if i == 0 else 0:3 if i == wide - 1 else 4], mix(tone, INK, .6))
        line, r = [(.234, PI * k / 6, bp) for k in range(1, 6)], (.010, .024, .027, .024, .010)
        for (a, ra), (b, rb) in zip(zip(line, r), zip(line[1:], r[1:])):  # Braue als Dreikant
            ring = lambda c, w: [shell_(c[0], c[1], c[2]) + shell_(w, c[1], c[2] + q) for q in (0, 2.1, 4.2)]
            p, q = ring(a, ra), ring(b, rb)
            for i in range(3):
                lid.face([p[i], p[(i + 1) % 3], q[(i + 1) % 3], q[i]], glow(brow))


def hats():
    """hatSun und hatBow, Ursprung Auflage Mitte."""
    m, n = Plain("hatSun", 0.0), 20
    wave = lambda k, r: .030 * math.sin(3 * TAU * k / n + .5) * max(0, r - .28) / .37 - .05 * max(0, r - .28) / .37
    at = lambda k, r, y: (r * math.cos(TAU * k / n), y + wave(k, r), r * math.sin(TAU * k / n))
    straw = (rgb(246, 226, 176), rgb(234, 206, 148))
    for (r0, y0), (r1, y1), tone in (((.65, .060), (.46, .055), 0), ((.46, .055), (.28, .060), 1), ((.28, .060), (.275, .140), CARPET), ((.275, .140), (.250, .290), 0), ((.250, .290), (.150, .385), 1), ((.150, .385), (0, .400), 0)):
        for k in range(n):
            c = tone if isinstance(tone, tuple) else straw[(k + tone) % 2]
            m.face([at(k, r0, y0), at(k + 1, r0, y0), at(k + 1, r1, y1), at(k, r1, y1)], c)
    first = len(m.faces)
    bow(m, (0, 0, 0), .17, CARPET, GOLD, None, .14)
    for points, _ in m.faces[first:]:
        for p in points:
            p.x, p.y, p.z = p.x, p.y + .125, p.z + .305
    m = Plain("hatBow", 0.0)
    m.lathe((0, 0, 0), (.10, 1, 0), [(0, 0, WINE), (0, .24, WINE), (.03, .255, GOLD), (.045, .24, WINE), (.085, .10, WINE), (.09, 0, WINE)], 14)
    first = len(m.faces)
    bow(m, (0, 0, 0), .25, rgb(232, 108, 150), GOLD, None, 0, 6)
    for points, _ in m.faces[first:]:
        for p in points:
            p.x, p.y, p.z = p.x - .04, p.y * .9 + .165, p.z + .02
    # Geschwungene Feder: Kiel mit schraegen Fahnen
    quill = lambda t: Vector((.11 + .16 * math.sin(2.1 * t) - .34 * t * t, .09 + .54 * math.sin(1.45 * t), -.07 - .03 * t))
    for k in range(9):
        a, b, c = quill(k / 9), quill((k + 1) / 9), quill(min(1.06, (k + 2.2) / 9))
        side, w = (b - a).cross(Vector((0, 0, 1))).normalized(), .085 * math.sin(PI * min(1, .18 + .80 * k / 9)) + .012
        for s in SIDES:
            m.face([a, b, c + side * s * w + Vector((0, 0, .02))], CREAM if (k + (s > 0)) % 2 else WHITE)
    net = lambda k, r, y: (r * math.cos(PI * k / 6), y, r * math.sin(PI * k / 6))
    for k in range(6):  # Schleier nach vorne
        m.face([net(k, .24, .03), net(k + .18, .24, .03), net(k + 1, .345, -.10), net(k + .82, .345, -.10)], INK)
        m.face([net(k + 1, .24, .03), net(k + .82, .24, .03), net(k, .345, -.10), net(k + .18, .345, -.10)], INK)


def pump_parts():
    """pumpNozzle: Ursprung im Griff, Muendung (0, -.05, .45), Schlauch setzt bei (0, -.10, -.07) an. pumpHose: z 0 bis 1."""
    m = Plain("pumpNozzle", 0.0)
    m.tube([(0, -.105, -.075), (0, -.02, -.01), (0, .05, .07)], [.030, .034, .038], WINE, 8)
    m.tube([(0, .045, .04), (0, .055, .17)], [.046, .040], GOLD, 8)
    m.tube([(0, .055, .16), (0, .050, .28), (0, .010, .38), (0, -.050, .45)], [.024, .022, .021, .020], GOLD, 8)
    m.lathe((0, .052, .17), (0, 0, 1), [(0, .040, HOT), (.02, .046, HOT), (.03, .024, GOLD)], 10)
    m.tube([(0, .005, .13), (0, -.070, .105), (0, -.110, .01), (0, -.085, -.055)], .010, GOLD, 5)  # Buegel
    m.tube([(0, .03, .10), (0, -.055, .045)], .009, CHROME, 5)
    hose = Plain("pumpHose", 0.0)
    ring = lambda z: [(.035 * math.cos(TAU * k / 8), .035 * math.sin(TAU * k / 8), z) for k in range(8)]
    a, b = ring(0), ring(1)
    for k in range(8):
        hose.face([a[k], a[(k + 1) % 8], b[(k + 1) % 8], b[k]], WINE if k % 4 == 1 else INK)


# ================================================================ Werkzeuge fuer Bauten

def lay(m, shapes, box, y=TOP):
    """Legt ein Bild aus paint flach auf den Boden, u = x, v = z. Flaechen mit Farbe None bleiben offen."""
    hang(m, [p for p in paint(shapes, box) if p[1] is not None], lambda u, v: (u, y, v))


def on_x(m, shapes, box, x):
    """Bild auf einer Wand x = fest, u = z, v = y."""
    hang(m, [p for p in paint(shapes, box) if p[1] is not None], lambda u, v: (x, v, u))


def on_z(m, shapes, box, z):
    """Bild auf einer Wand z = fest, u = x, v = y."""
    hang(m, [p for p in paint(shapes, box) if p[1] is not None], lambda u, v: (u, v, z))


def tiles(x0, x1, z0, z1, nx, nz, a, b):
    """Plattenmuster ohne Fugen, deckt die Flaeche ganz."""
    at = lambda i, j: (x0 + (x1 - x0) * i / nx, z0 + (z1 - z0) * j / nz)
    return [box2(*at(i, j), *at(i + 1, j + 1), b if (i + j) % 2 else a) for i in range(nx) for j in range(nz)]


def floor_(m, x0, x1, z0, z1, shapes, rim=0.25, edge=GOLD):
    """Boden mit Oberkante TOP, aussen auf 0 abgeschraegt. shapes malen die Flaeche innerhalb des Rands."""
    a, b, c, d = x0 + rim, x1 - rim, z0 + rim, z1 - rim
    lay(m, shapes, (a, c, b, d))
    out, inn = [(x0, z0), (x1, z0), (x1, z1), (x0, z1)], [(a, c), (b, c), (b, d), (a, d)]
    for k in range(4):
        p, q, r, s = out[k], out[(k + 1) % 4], inn[(k + 1) % 4], inn[k]
        m.face([(p[0], 0, p[1]), (q[0], 0, q[1]), (r[0], TOP, r[1]), (s[0], TOP, s[1])], edge)


def arrow_up(u, v, long, tone, w=0.26):
    """Pfeil nach +v ab (u, v)."""
    h = w * 2.6
    return [box2(u - w / 2, v, u + w / 2, v + long - h, tone), ([(u - w * 1.5, v + long - h), (u + w * 1.5, v + long - h), (u, v + long)], tone)]


def sign_x(m, x, way, y, z, hy, hz, deep=0.08, edge=0.07):
    """Leeres Textfeld auf der Ebene x, Schauseite nach way * x, dahinter deep tief bis zur Wand."""
    on_x(m, [box2(-99, -99, 99, 99, GOLD), box2(z - hz + edge, y - hy + edge, z + hz - edge, y + hy - edge, fade(SIGN, SIGN_LOW, y - hy, y + hy))], (z - hz, y - hy, z + hz, y + hy), x)
    ring = [(y - hy, z - hz), (y - hy, z + hz), (y + hy, z + hz), (y + hy, z - hz)]
    for k in range(4):
        (ya, za), (yb, zb) = ring[k], ring[(k + 1) % 4]
        m.face([(x, ya, za), (x, yb, zb), (x - way * deep, yb, zb), (x - way * deep, ya, za)], HOT if k in (0, 2) else GOLD)


def flowers(m, c, r, seed):
    """Blumenschale: Marmor, gruene Kissen, Blueten."""
    m.turned(c, [(0, r * .45, GOLD), (.06, r * .40, MARBLE), (.34, r, MARBLE), (.40, r * 1.06, GOLD), (.44, r * .96, GOLD)] if not FAR else [(0, r * .4, MARBLE), (.36, r, GOLD), (.44, r, GOLD)], LOW_POLY(11, 5))
    m.ball((c[0], c[1] + .46, c[2]), (r * .95, r * .55, r * .95), rgb(70, 128, 84), LOW_POLY(9, 5), LOW_POLY(5, 3))
    for k in range(LOW_POLY(8, 0)):
        a, q = 2.4 * k + seed, r * (.25 + .60 * ((k * .618) % 1))
        m.ball((c[0] + q * math.cos(a), c[1] + .46 + r * .52 * math.sqrt(max(0, 1 - (q / r) ** 2)), c[2] + q * math.sin(a)), .065, (CARPET, HOT, PINK, WHITE)[k % 4], 5, 3)


# ================================================================ Tankstelle

def lux_station():
    """Ursprung Mitte zwischen den Spuren. Insel x -.9 bis .3, Saeulen (-.3, +-1.1), Dach ab 4.6, Shop x 5.6 bis 8."""
    m = Plain("luxStation", 0.0)
    white, pale = mix(MARBLE, WHITE, .35), mix(PLAZA, MARBLE, .45)
    shapes = tiles(-6.3, 5.5, -8, 8, LOW_POLY(6, 1), LOW_POLY(8, 1), white, pale)
    for x in (-3.4, 2.8):
        shapes += [box2(x - 1.42, -8, x - 1.32, 8, GOLD), box2(x + 1.32, -8, x + 1.42, 8, GOLD)]
        for v in (-6.9, 4.4):
            shapes += arrow_up(x, v, 2.3, GOLD)
        shapes += [box2(x - 1.32, -1.6, x + 1.32, 1.6, mix(pale, ROSE, .35))]  # Halt vor der Saeule
    floor_(m, -6.3, 5.5, -8, 8, shapes, .3)
    # Insel
    isle = rect(-.3, 0, .6, 2.7)
    m.prism(isle, isle, 0, .15, GOLD, GOLD)
    m.face([(x, .15, z) for x, z in isle], WINE)
    for z in (-1.1, 1.1):
        low, top = rect(-.3, z, .26, .40), rect(-.3, z, .21, .33)
        m.prism(rect(-.3, z, .31, .45), rect(-.3, z, .31, .45), .15, .24, GOLD, GOLD, GOLD)
        m.prism(low, top, .24, 1.52, mix(MARBLE, PLUM, .10), WHITE, GOLD)
        m.lathe((-.47, 1.66, z), (1, 0, 0), [(0, 0, NIGHT), (0, .27, GOLD), (-.02, .34, GOLD), (.36, .34, GOLD), (.34, .27, NIGHT), (.34, 0, NIGHT)], LOW_POLY(16, 8))
        for s in SIDES:
            x = -.3 + s * .245
            m.face([(x + s * .005, 1.18, z - .24), (x + s * .005, 1.18, z + .24), (x - s * .012, 1.44, z + .24), (x - s * .012, 1.44, z - .24)], INK)
            if FAR:
                continue
            f = lambda q, h, e=.022: (-.3 + s * (.285 + e - .035 * (h - .24) / 1.28 * 1.3), h, z + q)
            m.face([f(-.19, 1.24), f(.19, 1.24), f(.19, 1.30), f(-.19, 1.30)], HOT)  # Anzeige
            m.face([f(-.19, 1.34), f(.06, 1.34), f(.06, 1.39), f(-.19, 1.39)], AMBER)
            m.face([f(-.28, .36), f(.28, .36), f(.28, .42), f(-.28, .42)], GOLD)
            city_emblem(m, (-.3 + s * .296, .72, z), (0, 0, 1), (-s * .03, 1, 0), .17, 3, GOLD)
            m.block((-.3 + s * .345, 1.06, z), (.17, .05, .17), GOLD, floor=True)  # Halter fuer pumpNozzle
            for q in SIDES:
                m.block((-.3 + s * .36, 1.13, z + q * .075), (.14, .12, .022), GOLD)
            city_emblem(m, (-.3 + s * .195, 1.66, z), (0, 0, 1), (0, 1, 0), .20, 2, HOT)
        m.turned((-.3, 1.98, z), [(0, .07, GOLD), (.03, .07, GOLD), (.06, 0, GOLD)], 6)
    # Pfeiler
    for z in (-2.3, 2.3):
        m.turned((-.3, .15, z), [(0, .20, GOLD), (.12, .20, GOLD), (.16, .14, MARBLE), (3.5, .12, GOLD), (3.62, .13, GOLD), (4.1, .20, GOLD), (4.45, .20, GOLD)], LOW_POLY(12, 6))
    # Dach: gerundete Linse mit Goldkante und Lichtfeldern darunter
    n = LOW_POLY(28, 12)
    power = lambda v: math.copysign(abs(v) ** .52, v)
    plan = lambda f, by=0.0: [(.3 + (5.6 * f - by) * power(math.cos(TAU * (k + .5) / n)), (5.2 * f - by) * power(math.sin(TAU * (k + .5) / n))) for k in range(n)]
    rows = [(4.6, 0, .45), (4.74, 0, .10), (4.82, 0, 0), (4.96, 0, 0), (5.04, 0, .16), (5.10, 0, .9), (5.28, 0, 2.6)]
    tones = (MARBLE, GOLD, HOT, GOLD, MARBLE, WHITE)
    for (y0, _, b0), (y1, _, b1), tone in zip(rows, rows[1:], tones):
        p, q = plan(1, b0), plan(1, b1)
        for k in range(n):
            j = (k + 1) % n
            m.face([(p[k][0], y0, p[k][1]), (p[j][0], y0, p[j][1]), (q[j][0], y1, q[j][1]), (q[k][0], y1, q[k][1])], tone)
    m.face([(x, 5.28, z) for x, z in plan(1, 2.6)], WHITE)
    m.turned((.3, 5.28, 0), [(0, .9, GOLD), (.10, .9, GOLD), (.28, .55, HOT), (.40, 0, HOT)], LOW_POLY(14, 7))
    under = [(plan(1, .45), mix(MARBLE, WHITE, .3))]
    for x in (-3.4, 2.8):
        for z in (-2.6, 0, 2.6):
            under += [box2(x - 1.15, z - .85, x + 1.15, z + .85, GOLD), box2(x - 1.05, z - .75, x + 1.05, z + .75, HOT)]
    under.append(box2(-.55, -4.2, -.05, 4.2, GOLD))
    hang(m, clip(paint(under, (-6, -6, 7, 6)), under[0][0]), lambda u, v: (u, 4.6, v))
    sign_x(m, -5.35, -1, 4.85, 0, .29, 2.25, .35)
    for x in (-4.95, -4.85):  # goldene Krone ueber dem Schild
        city_emblem(m, (x, 5.74, 0), (0, 0, 1), (0, 1, 0), .62, 2, GOLD if x < -4.9 else DEEPGOLD)
    # Shop
    x0, x1, zz, hi = 5.6, 8.0, 4.6, 4.4
    m.block((5.50, .06, 0), (.22, .12, 9.2), MARBLE, GOLD)  # Stufe schliesst den Boden an
    wall_ = mix(MARBLE, ROSE, .18)
    for s in SIDES:
        on_z(m, [box2(-99, 0, 99, 99, wall_), box2(0, 0, 99, .30, GOLD), box2(x0 + .55, .9, x1 - .55, 3.2, GOLD), box2(x0 + .65, 1.0, x1 - .65, 3.1, fade(OCEAN, mix(OCEAN, GLOW, .35), 1, 3.1)), box2(0, 3.55, 99, 3.67, GOLD)], (x0, 0, x1, hi), s * zz)
    m.face([(x1, 0, -zz), (x1, 0, zz), (x1, hi, zz), (x1, hi, -zz)], wall_)
    m.face([(x0, hi, -zz), (x1, hi, -zz), (x1, hi, zz), (x0, hi, zz)], MARBLE)
    bays = [(-4.3, -2.75), (-2.60, -1.05), (1.05, 2.60), (2.75, 4.3)]
    front = [box2(-99, 0, 99, 99, wall_), box2(-99, 0, 99, .30, GOLD), box2(-99, 3.55, 99, 3.67, GOLD), box2(-99, 4.18, 99, 4.4, GOLD), box2(-4.45, .42, 4.45, 3.38, GOLD), box2(-.92, 0, .92, 3.38, GOLD)]
    front += [box2(a, .55, b, 3.25, None) for a, b in bays]
    front += [box2(-.80, 0, -.04, 3.0, fade(mix(OCEAN, INK, .3), SHINE_GLASS, 0, 3)), box2(.04, 0, .80, 3.0, fade(mix(OCEAN, INK, .3), SHINE_GLASS, 0, 3)), box2(-.18, 1.0, -.10, 1.9, HOT), box2(.10, 1.0, .18, 1.9, HOT)]
    on_x(m, front, (-zz, 0, zz, hi), x0)
    back = x0 + .62
    for lo, hi_ in ((-4.3, -1.05), (1.05, 4.3)):
        m.face([(back, .55, lo), (back, .55, hi_), (back, 3.25, hi_), (back, 3.25, lo)], [AMBER, AMBER, HOT, HOT])
        for y, t in ((.55, MARBLE), (3.25, HOT)):
            m.face([(x0, y, lo), (x0, y, hi_), (back, y, hi_), (back, y, lo)], t)
        for z in (lo, hi_):
            m.face([(x0, .55, z), (back, .55, z), (back, 3.25, z), (x0, 3.25, z)], ROSEGOLD)
        for j, y in enumerate((1.30, 2.05, 2.75)):
            m.block((back - .165, y, (lo + hi_) / 2), (.32, .05, hi_ - lo - .02), GOLD, floor=True)
            if FAR:
                continue
            for k in range(7):  # Oelkannen, Flakons, Pokale
                z, kind = lo + .25 + (hi_ - lo - .5) * k / 6, (k + j * 2) % 3
                tone = (CARPET, OCEAN, LILAC, PINK, TEAL)[(k * 2 + j) % 5]
                if kind == 0:
                    m.prism(rect(back - .18, z, .08, .11), rect(back - .18, z, .08, .11), y + .025, y + .30, tone, tone, GOLD)
                elif kind == 1:
                    m.turned((back - .18, y + .025, z), [(0, .09, tone), (.20, .09, tone), (.26, .03, GOLD), (.33, .03, GOLD), (.34, 0, GOLD)], 7)
                else:
                    m.turned((back - .18, y + .025, z), [(0, .07, GOLD), (.03, .02, GOLD), (.12, .03, GOLD), (.28, .11, GOLD), (.26, 0, DEEPGOLD)], 7)
    for z in (-3.1, 3.1):  # Lichtkugeln an der Dachkante des Shops
        m.ball((x0 - .12, 3.86, z), .14, HOT, LOW_POLY(8, 5), LOW_POLY(5, 3))
    if not FAR:
        city_emblem(m, (x0 - .035, 3.90, 0), (0, 0, 1), (0, 1, 0), .24, 2, GOLD)
        for z in (-4.15, 4.15):  # Topfkugeln vor dem Shop
            m.turned((5.05, TOP, z), [(0, .22, GOLD), (.05, .22, MARBLE), (.42, .28, GOLD), (.48, .28, GOLD)], 9)
            m.ball((5.05, .78, z), .30, rgb(70, 128, 84), 9, 6)


def clip(parts, ring):
    """Schneidet jedes Teil eines Bilds am konvexen Umriss ring ab."""
    ring = ring if area(ring) > 0 else list(reversed(ring))
    out = []
    for points, tone in parts:
        for k in range(len(ring)):
            points = half(points, ring[k], ring[(k + 1) % len(ring)], 1)
            if len(points) < 3:
                break
        if len(points) > 2 and abs(area(points)) > 1e-5:
            out.append((points, tone))
    return out


# ================================================================ Fotostand

def photo_stand():
    """Wand mit Skyline, Lichtboegen und Krone bei z -4.9, Drehscheibe (0, -1), Schiene z 5.5. Frei: x 3.5 bis 5.3 und -5.3 bis -3.7."""
    m = Plain("photoStand", 0.0)
    a, b = mix(MARBLE, PLUM, .18), mix(MARBLE, WHITE, .25)
    shapes = tiles(-5.3, 5.3, -4.9, 5.8, LOW_POLY(6, 1), LOW_POLY(6, 1), a, b)
    n = LOW_POLY(28, 14)
    ring = lambda k, r: (r * math.sin(TAU * k / n), -1 + r * math.cos(TAU * k / n))
    shapes += [dot(0, -1, 2.5, GOLD, n), dot(0, -1, 2.38, mix(WINE, INK, .15), n)]
    for k in range(0, n, 2):
        shapes.append(([ring(k, 2.24), ring(k + 1, 2.24), ring(k + 1, 2.10), ring(k, 2.10)], HOT))
    if not FAR:
        shapes += [dot(0, -1, 1.1, GOLD, 20), dot(0, -1, 1.02, WINE, 20)] + star2(0, -1, .92, GOLD)
    floor_(m, -5.3, 5.3, -4.9, 5.8, shapes, .2)
    for z in (5.38, 5.62):  # Schiene der Kamera
        m.block((0, .055, z), (4.0, .05, .05), GOLD)
    for s in SIDES:
        m.block((s * 2.0, .09, 5.5), (.10, .14, .42), WINE, GOLD)
        # Schirmleuchte, blickt auf die Drehscheibe
        c, aim = Vector((s * 3.0, 2.12, 4.6)), Vector((-s * .45, -.20, -.87)).normalized()
        for k in range(LOW_POLY(3, 0)):
            e = Vector((math.cos(TAU * k / 3 + .5), 0, math.sin(TAU * k / 3 + .5)))
            m.tube([Vector((s * 3.0, .62, 4.6)), Vector((s * 3.0, TOP, 4.6)) + e * .42], .018, GOLD, 4)
        m.tube([(s * 3.0, .55, 4.6), (s * 3.0, 2.15, 4.6)], .024, GOLD, 5)
        u = aim.cross(Vector((0, 1, 0))).normalized()
        w, q = u.cross(aim), LOW_POLY(8, 6)
        at = lambda k, r, d: c + aim * d + (u * math.cos(TAU * k / q) + w * math.sin(TAU * k / q)) * r
        for k in range(q):
            m.face([at(k, .47, .16), at(k + 1, .47, .16), at(k + 1, .30, -.06), at(k, .30, -.06)], WHITE)
            m.face([at(k, .30, -.06), at(k + 1, .30, -.06), c - aim * .14], HOT)
            if not FAR:
                m.face([at(k, .485, .15), at(k + 1, .485, .15), at(k + 1, .31, -.09), at(k, .31, -.09)], INK)
        if not FAR:
            m.ball(c + aim * .10, .075, HOT, 6, 4)
    # Wand
    x, z0, z1, hi = 4.3, -5.5, -4.9, 4.4
    sky = fade(rgb(250, 168, 120), rgb(96, 62, 138), .4, 3.6)
    shapes = [box2(-9, -9, 9, 9, GOLD), box2(-4.18, .12, 4.18, 4.28, sky)]
    sun = dot(0, 1.15, 1.50, fade(rgb(255, 150, 110), rgb(255, 232, 190), .2, 2.6), LOW_POLY(20, 10))
    shapes.append(sun)
    for k, (u, w, h) in enumerate(((-3.95, .62, 1.9), (-3.30, .50, 2.6), (-2.75, .70, 1.7), (-2.0, .46, 2.3), (-1.5, .60, 1.35), (1.0, .58, 1.45), (1.62, .46, 2.45), (2.12, .70, 1.8), (2.88, .50, 2.75), (3.42, .62, 2.0))):
        tone = mix(NIGHT, PLUM, .5 * (k % 2))
        shapes.append(box2(u, .12, u + w, .12 + h, tone))
        if k % 3 != 1:
            shapes.append(([(u, .12 + h), (u + w, .12 + h), (u + w / 2, .42 + h + .2 * (k % 2))], tone))
        if not FAR:
            for j in range(int(h / .36)):
                shapes.append(box2(u + .10, .34 + .36 * j, u + w - .10, .44 + .36 * j, (HOT, PINK, GLOW)[(j + k) % 3] if (j * 7 + k) % 4 else mix(tone, AMBER, .4)))
    if not FAR:
        for part, tone in crown2(0, 2.02, .62, mix(GOLD, WINE, .22), HOT):
            shapes.append((part, tone))
    else:
        shapes += [([(-.55, 1.75), (.55, 1.75), (.60, 2.35), (-.60, 2.35)], mix(GOLD, WINE, .22))]
    shapes += [box2(-1.62, 3.38, 1.62, 4.02, GOLD), box2(-1.55, 3.45, 1.55, 3.95, fade(SIGN, SIGN_LOW, 3.45, 3.95))]
    on_z(m, shapes, (-x, 0, x, hi), z1)
    for s in SIDES:
        m.face([(s * x, 0, z0), (s * x, 0, z1), (s * x, hi, z1), (s * x, hi, z0)], GOLD)
    m.face([(-x, 0, z0), (x, 0, z0), (x, hi, z0), (-x, hi, z0)], [WINE, WINE, PLUM, PLUM])
    m.face([(-x, hi, z0), (x, hi, z0), (x, hi, z1), (-x, hi, z1)], HOT)
    if FAR:
        return
    for s in SIDES:  # Rueckseite ist vom Platz aus zu sehen
        city_emblem(m, (s * 2.4, 2.2, z0 - .035), (1, 0, 0), (0, 1, 0), .8, 2 if s < 0 else 1, GOLD)
    for ru, rv, c, count in ((4.0, 3.22, .95, 27), (3.0, 2.1, .95, 21)):  # Lichtboegen aus Gluehlampen
        for k in range(count):
            a = PI * (.02 + .96 * k / (count - 1))
            p = (ru * math.cos(a), c + rv * math.sin(a), z1 + .03)
            r, tone = .075, (HOT, AMBER)[k % 2]
            e = [Vector(p) + Vector((r * math.cos(TAU * q / 5), r * math.sin(TAU * q / 5), 0)) for q in range(5)]
            for q in range(5):
                m.face([e[q], e[(q + 1) % 5], Vector(p) + Vector((0, 0, .06))], tone)


def photo_cam():
    """Kamera auf Rollfuss, 1.7 hoch, Objektiv nach -z, Blitz obenauf."""
    m = Plain("photoCam", 0.0)
    m.prism(rect(0, 0, .30, .22), rect(0, 0, .26, .18), .09, .20, GOLD, GOLD, GOLD)
    for x in SIDES:
        for z in SIDES:
            m.lathe((x * .24 - .03, .075, z * .15), (1, 0, 0), [(0, 0, COAL), (0, .075, RUBBER), (.06, .075, RUBBER), (.06, 0, GOLD)], 8)
    m.turned((0, .20, 0), [(0, .09, GOLD), (.05, .045, CHROME), (.45, .040, GOLD), (.50, .060, GOLD), (.66, .050, GOLD)], 8)
    m.block((0, 1.10, .04), (.50, .42, .34), COAL, mix(COAL, WINE, .4), floor=True)
    m.block((0, 1.10, .04), (.52, .05, .36), GOLD)
    m.lathe((0, 1.09, -.13), (0, 0, -1), [(0, .17, GOLD), (.03, .175, INK), (.14, .165, INK), (.15, .19, GOLD), (.19, .19, GOLD), (.19, .165, INK), (.32, .215, INK), (.34, .22, GOLD), (.34, .185, INK), (.25, .11, OCEAN), (.24, 0, SHINE_GLASS)], 14)
    m.block((.10, 1.36, .05), (.20, .10, .22), COAL, GOLD)
    m.block((0, 1.42, .03), (.05, .10, .05), GOLD)
    m.prism(rect(0, .04, .17, .05), rect(0, .04, .22, .08), 1.45, 1.70, GOLD, COAL, GOLD)
    m.face([(-.18, 1.47, -.018), (.18, 1.47, -.018), (.21, 1.68, -.046), (-.21, 1.68, -.046)], HOT)
    m.ball((.20, 1.27, .24), .030, CARPET, 6, 4)
    m.block((-.13, 1.14, .225), (.16, .12, .04), GLOW, COAL, floor=True)
    m.tube([(.24, 1.02, .16), (.36, .92, .30), (.37, .88, .44)], .018, GOLD, 5)


# ================================================================ Aussicht

def view_deck():
    """Rampe z 0 bis 7 auf y 1.5, Plattform x -3 bis 3, z 7 bis 18.5. Keine Flaechen unter der Plattform."""
    m = Plain("viewDeck", 0.0)
    high, xr, xp, z1, z2 = 1.5, 2.2, 3.0, 7.0, 18.5
    a, b, side = mix(MARBLE, WHITE, .3), mix(PLAZA, ROSE, .30), mix(MARBLE, PLUM, .22)
    slope_ = lambda u, v: (u, TOP + (high - TOP) * v / z1, v)
    shapes = tiles(-xr, xr, 0, z1, LOW_POLY(3, 1), LOW_POLY(5, 1), a, b)
    shapes += arrow_up(0, 1.4, 3.6, GOLD, .34) + [box2(-xr, 0, -xr + .14, z1, GOLD), box2(xr - .14, 0, xr, z1, GOLD), box2(-xr, 0, xr, .10, HOT), box2(-xr, 6.9, xr, 7.0, HOT)]
    hang(m, paint(shapes, (-xr, 0, xr, z1)), slope_)
    m.face([(-xr, 0, -.12), (xr, 0, -.12), (xr, TOP, 0), (-xr, TOP, 0)], GOLD)
    shapes = tiles(-xp, xp, z1, z2, LOW_POLY(4, 1), LOW_POLY(8, 1), a, b)
    shapes += [box2(-1.45, 9.7, 1.45, 15.3, GOLD), box2(-1.35, 9.8, 1.35, 15.2, mix(WINE, PLUM, .3))]
    if not FAR:
        shapes += arrow_up(0, 10.4, 1.5, GOLD, .26) + [dot(0, 13.3, .85, GOLD, 18), dot(0, 13.3, .77, NIGHT, 18)] + star2(0, 13.3, .68, HOT)
    hang(m, paint(shapes, (-xp, z1, xp, z2)), lambda u, v: (u, high, v))
    for s in SIDES:
        m.face([(s * xr, 0, 0), (s * xr, 0, z1), (s * xr, high, z1), (s * xr, TOP, 0)], side)
        on = [box2(0, 0, 99, 99, side), box2(0, 1.30, 99, 1.5, GOLD), box2(0, 0, 99, .14, GOLD)]
        for k in range(LOW_POLY(4, 2)):
            u = z1 + .55 + LOW_POLY(2.75, 5.5) * k
            on += [box2(u, .36, u + 2.15, 1.12, GOLD), box2(u + .09, .45, u + 2.06, 1.03, fade(WINE, ROSE, .4, 1.1))]
        on_x(m, on, (z1, 0, z2, high), s * xp)
        m.face([(s * xr, 0, z1), (s * xp, 0, z1), (s * xp, high, z1), (s * xr, high, z1)], side)
    on_z(m, [box2(-9, 0, 9, 9, side), box2(-9, 1.30, 9, 1.5, GOLD), box2(-9, 0, 9, .14, GOLD), box2(-2.5, .36, 2.5, 1.12, GOLD), box2(-2.41, .45, 2.41, 1.03, fade(WINE, ROSE, .4, 1.1))], (-xp, 0, xp, high), z2)

    def rail_(p, q, parts, posts=True):
        """Goldgelaender 1.0 hoch mit hellem Glas, p und q auf Bodenhoehe."""
        p, q = Vector(p), Vector(q)
        way = (q - p).normalized()
        flat_ = Vector((way.x, 0, way.z)).normalized()
        u, up = Vector((-flat_.z, 0, flat_.x)) * .045, lambda v, h: v + Vector((0, h, 0))
        line = [up(p - u, .94), up(p + u, .94), up(p + u, 1.0), up(p - u, 1.0)]
        end = [v + (q - p) for v in line]
        for k in range(4):
            m.face([line[k], line[(k + 1) % 4], end[(k + 1) % 4], end[k]], GOLD)
        for k in range(parts + 1):
            c = p.lerp(q, k / parts)
            if posts or 0 < k < parts:
                m.prism(rect(c.x, c.z, .05, .05), rect(c.x, c.z, .05, .05), c.y, c.y + 1.04, DEEPGOLD, GOLD, HOT)
            if k < parts:
                d = p.lerp(q, (k + 1) / parts)
                gap = (d - c) * (.10 / (d - c).length)
                m.face([up(c + gap, .14), up(d - gap, .14), up(d - gap, .84), up(c + gap, .84)], [mix(OCEAN, SHINE_GLASS, .55)] * 2 + [mix(SHINE_GLASS, WHITE, .55)] * 2)
    for s in SIDES:
        rail_((s * 2.14, TOP, .1), (s * 2.14, high, z1), LOW_POLY(3, 1))
        rail_((s * 2.14, high, z1 + .05), (s * 2.94, high, z1 + .05), 1, False)
        rail_((s * 2.94, high, z1 + .05), (s * 2.94, high, z2 - .06), LOW_POLY(5, 1))
        flowers(m, (s * 2.45, high, 18.0), .36, s + 2)
    rail_((-2.94, high, z2 - .06), (2.94, high, z2 - .06), LOW_POLY(3, 1), False)


def view_scope():
    """Muenzfernrohr 1.4 hoch, Ursprung Fuss, Blick +z, Okular bei (0, 1.22, -.34)."""
    m = Plain("viewScope", 0.0)
    m.turned((0, 0, 0), [(0, .22, GOLD), (.05, .22, GOLD), (.09, .10, WINE), (.72, .065, GOLD), (.78, .11, GOLD), (.84, .11, GOLD), (.94, .06, GOLD)], 10)
    for s in SIDES:
        m.block((s * .15, 1.08, 0), (.035, .30, .10), GOLD)
    m.lathe((0, 1.215, -.22), (0, .05, 1), [(0, .10, GOLD), (.03, .145, WINE), (.36, .155, GOLD), (.40, .18, GOLD), (.50, .185, GOLD), (.50, .15, INK), (.46, 0, SHINE_GLASS)], 12)
    m.lathe((0, 1.205, -.22), (0, -.05, -1), [(0, .075, INK), (.10, .065, GOLD), (.12, .080, INK), (.12, 0, OCEAN)], 10)
    m.block((0, 1.385, -.02), (.06, .03, .24), GOLD)
    m.face([(-.03, .60, .078), (.03, .60, .078), (.03, .68, .076), (-.03, .68, .076)], HOT)  # Muenzschlitz


# ================================================================ Espressobar

def esp_bar():
    """Pavillon als goldene Siebtraegermaschine, Schauseite +x. Ausgabe z +-.9, y 1.0 bis 2.1. Vordach bis x 6.2 ab y 2.8 ohne Stuetzen."""
    m = Plain("espBar", 0.0)
    a, b, zz = mix(MARBLE, WHITE, .2), mix(rgb(128, 84, 62), MARBLE, .45), 4.2
    shapes = tiles(-5, 6.2, -4.4, 4.4, LOW_POLY(7, 1), LOW_POLY(6, 1), a, b)
    floor_(m, -5, 6.2, -4.4, 4.4, shapes, .2)
    brown, cream = rgb(74, 42, 30), rgb(244, 224, 190)
    # Haus hinter der Maschine
    x0, xw, hi = -5.0, 2.4, 4.1
    wall_ = mix(WINE, brown, .45)
    for s in SIDES:
        shapes = [box2(-9, 0, 9, 9, wall_), box2(-9, 0, 9, .35, GOLD), box2(-9, 3.72, 9, 3.86, GOLD)]
        for k in range(2):
            u = -4.4 + 3.3 * k
            shapes += [box2(u, .9, u + 2.7, 3.3, GOLD), box2(u + .10, 1.0, u + 2.6, 3.2, fade(AMBER, mix(AMBER, EMBER, .35), 1, 3.2)), box2(u + 1.30, 1.0, u + 1.40, 3.2, GOLD)][:LOW_POLY(3, 2)]
        on_z(m, shapes, (x0, 0, xw, hi), s * zz)
    m.face([(x0, 0, -zz), (x0, 0, zz), (x0, hi, zz), (x0, hi, -zz)], wall_)
    roof = [(x0, -zz), (xw, -zz), (xw, zz), (x0, zz)]
    m.prism(roof, roof, hi, hi + .22, GOLD, GOLD, MARBLE)
    # Maschine: Querschnitt (x, y) laeuft ueber die ganze Breite
    body = [(xw, .0), (3.6, .0), (3.6, .88), (3.72, .92), (3.72, 1.0), (3.05, 1.0)]
    tone_b = (None, None, GOLD, GOLD, MARBLE)
    for (xa, ya), (xb, yb), tone in zip(body, body[1:], tone_b):
        if tone:
            m.face([(xa, ya, -zz), (xa, ya, zz), (xb, yb, zz), (xb, yb, -zz)], tone)
    hood = [(3.05, 2.62), (3.35, 2.62), (3.58, 2.78), (3.64, 3.0), (3.64, 3.10), (3.62, 4.05), (3.60, 4.98), (3.45, 5.12), (2.95, 5.20), (2.4, 5.16)]
    tone_h = (DEEPGOLD, GOLD, GOLD, HOT, GOLD, GOLD, HOT, GOLD, GOLD)
    for (xa, ya), (xb, yb), tone in zip(hood, hood[1:], tone_h):
        m.face([(xa, ya, -zz), (xa, ya, zz), (xb, yb, zz), (xb, yb, -zz)], tone)
    on_x(m, [box2(-9, 0, 9, 9, mix(brown, INK, .3)), box2(-9, 0, 9, 1.25, CHROME), box2(-1.0, 0, 1.0, 2.3, GOLD), box2(-.9, 0, .9, 2.1, None)], (-zz, 1.0, zz, 2.62), 3.05)
    on = [box2(-9, 0, 9, 9, mix(MARBLE, PLUM, .10)), box2(-9, 0, 9, .16, GOLD)]
    for k in range(LOW_POLY(6, 0)):
        u = -4.05 + 1.37 * k
        on += [box2(u, .24, u + 1.25, .80, GOLD), box2(u + .05, .29, u + 1.20, .75, mix(WINE, brown, .5))]
    on_x(m, on, (-zz, 0, zz, .88), 3.6)
    m.face([(x, hi + .25, z) for x, z in rect(-1.4, 0, 2.9, 3.5)], mix(WINE, brown, .5))
    city_emblem(m, (-1.4, hi + .29, 0), (0, 0, 1), (1, 0, 0), 2.0, 2, GOLD)
    for s in SIDES:  # Wangen der Maschine
        on_z(m, [([(xw, 0), (3.6, 0), (3.6, 1.0), (3.05, 1.0), (xw, 1.0)], MARBLE), ([(xw, 1.0), (3.05, 1.0), (3.05, 2.62), (xw, 2.62)], GOLD), ([(xw, 2.62), (3.35, 2.62), (3.64, 3.0), (3.60, 4.98), (3.45, 5.12), (2.95, 5.2), (xw, 5.16)], GOLD)], (-9, -9, 9, 9), s * zz)
        if not FAR:
            disc_ = [(2.98 + .42 * math.cos(TAU * k / 14), 3.95 + .42 * math.sin(TAU * k / 14), s * (zz + .03)) for k in range(14)]
            m.face(disc_, WINE)
            city_emblem(m, (2.98, 3.95, s * (zz + .06)), (1, 0, 0), (0, 1, 0), .30, 2, HOT)
    m.face([(xw, hi + .22, -zz), (xw, hi + .22, zz), (xw, 5.16, zz), (xw, 5.16, -zz)], DEEPGOLD)
    # Ausgabe: heller Raum mit Theke
    for p, tone in (([(3.05, 1.0, -.9), (2.45, 1.0, -.9), (2.45, 1.0, .9), (3.05, 1.0, .9)], MARBLE), ([(2.45, 1.0, -.9), (2.45, 1.0, .9), (2.45, 2.1, .9), (2.45, 2.1, -.9)], AMBER), ([(3.05, 2.1, -.9), (2.45, 2.1, -.9), (2.45, 2.1, .9), (3.05, 2.1, .9)], HOT)):
        m.face(p, tone)
    for s in SIDES:
        m.face([(3.05, 1.0, s * .9), (2.45, 1.0, s * .9), (2.45, 2.1, s * .9), (3.05, 2.1, s * .9)], HONEY)
    if not FAR:
        for k in range(4):
            m.turned((2.66, 1.0, -.6 + .4 * k), [(0, .05, PEARL), (.10, .085, PEARL), (.11, 0, brown)], 7)
    # Bruehgruppen mit Siebtraeger, Espresso laeuft in grosse Tassen
    for s in SIDES:
        for z in (s * 1.75, s * 3.15):
            if FAR:
                m.turned((3.38, 2.0, z), [(0, .10, CHROME), (.18, .36, GOLD), (.40, .33, CHROME), (.70, .33, CHROME)], 5)
                m.turned((3.38, 1.0, z), [(0, .18, PEARL), (.44, .30, PEARL), (.40, 0, brown)], 5)
                continue
            q = 12
            m.turned((3.38, 2.14, z), [(0, .22, GOLD), (.04, .34, CHROME), (.20, .36, GOLD), (.30, .30, CHROME), (.56, .33, CHROME)], q)
            m.turned((3.38, 2.0, z), [(0, .06, CHROME), (.10, .10, CHROME), (.14, .22, CHROME)], LOW_POLY(8, 4))
            m.tube([(3.66, 2.26, z), (3.95, 2.24, z), (4.42, 2.16, z)], [.06, .075, .10], mix(brown, INK, .3), LOW_POLY(8, 4))
            m.ball((4.44, 2.155, z), .10, GOLD, LOW_POLY(8, 4), LOW_POLY(5, 3))
            for e in SIDES:
                m.tube([(3.38, 2.02, z + e * .05), (3.38, 1.38, z + e * .05)], .022, brown, LOW_POLY(5, 3))
            m.turned((3.38, 1.0, z), [(0, .26, GOLD), (.03, .34, GOLD), (.05, .16, PEARL), (.10, .17, PEARL), (.30, .28, PEARL), (.42, .30, GOLD), (.44, .27, brown), (.40, 0, mix(brown, HONEY, .5))], q)
            if not FAR:
                m.torus((3.38, 1.24, z + .32), (1, 0, 0), .085, .024, PEARL, 7, 3)
        # Dampfrohr und Manometer
        if FAR:
            m.face([(3.70, 3.95 + .48 * math.sin(TAU * k / 8), s * 3.1 + .48 * math.cos(TAU * k / 8)) for k in range(8)], WHITE)
            continue
        m.tube([(3.45, 2.66, s * 4.0), (3.55, 2.3, s * 4.02), (3.50, 1.55, s * 3.98)], .035, CHROME, LOW_POLY(6, 3))
        z, q = s * 3.1, LOW_POLY(18, 9)
        m.lathe((3.60, 3.95, z), (1, 0, 0), [(0, .52, GOLD), (.10, .52, GOLD), (.10, .44, WHITE), (.07, 0, WHITE)], q)
        if not FAR:
            for k in range(9):
                t = PI * (1.25 - 1.5 * k / 8)
                e, w = Vector((0, math.sin(t), s * math.cos(t))), Vector((0, math.cos(t), -s * math.sin(t))) * .018
                c = Vector((3.715, 3.95, z))
                m.face([c + e * .33 - w, c + e * .33 + w, c + e * .41 + w, c + e * .41 - w], CARPET if k > 6 else INK)
            e = Vector((0, math.sin(.9), s * math.cos(.9)))
            w = Vector((0, e.z, -e.y)) * .03
            c = Vector((3.735, 3.95, z))
            m.face([c - w, c + w, c + e * .36], CARPET)
            m.ball(c, .05, GOLD, 6, 4)
    sign_x(m, 3.70, 1, 4.60, 0, .34, 1.95, .10)
    city_emblem(m, (3.665, 3.66, 0), (0, 0, 1), (0, 1, 0), .30, 3, mix(brown, INK, .2))
    # Tassen auf der Maschine, Kuppel mit Bohne
    for k in range(LOW_POLY(7, 0)):
        z = -3.3 + 6.6 * k / 6
        if abs(z) > 1.2:
            m.turned((3.0, 5.18, z), [(0, .14, PEARL), (.05, .16, PEARL), (.24, .25, PEARL), (.27, .25, GOLD), (.25, 0, brown)], LOW_POLY(10, 5))
    m.turned((3.0, 5.17, 0), [(0, .62, GOLD), (.08, .62, HOT), (.14, .52, GOLD), (.25, .36, GOLD), (.33, 0, GOLD)] if not FAR else [(0, .62, HOT), (.10, .60, GOLD), (.33, 0, GOLD)], LOW_POLY(16, 6))
    # Gestreiftes Vordach, freitragend, leicht gewoelbt
    n, zw = LOW_POLY(8, 2), 1.32
    line = [(3.62, 3.12), (4.5, 3.16), (5.4, 3.08), (6.2, 2.86)] if not FAR else [(3.62, 3.12), (6.2, 2.86)]
    for k in range(n):
        za, zb, tone = -zw + 2 * zw * k / n, -zw + 2 * zw * (k + 1) / n, cream if k % 2 else WINE
        for (xa, ya), (xb, yb) in zip(line, line[1:]):
            m.face([(xa, ya, za), (xa, ya, zb), (xb, yb, zb), (xb, yb, za)], tone)
            m.face([(xa, ya - .06, za), (xa, ya - .06, zb), (xb, yb - .06, zb), (xb, yb - .06, za)], mix(tone, AMBER, .5))
    m.block((6.17, 2.84, 0), (.06, .08, 2 * zw + .06), GOLD, floor=True)
    for s in SIDES:
        if not FAR:
            m.tube([(3.64, 3.9, s * 1.28), (5.6, 3.05, s * 1.28)], .025, GOLD, 4)
        for (xa, ya), (xb, yb) in zip(line, line[1:]):
            m.face([(xa, ya - .07, s * zw), (xb, yb - .07, s * zw), (xb, yb + .01, s * zw), (xa, ya + .01, s * zw)], GOLD)
        flowers(m, (5.2, TOP, s * 3.7), .36, 3 + s)


def esp_tray():
    """Serviertablett am Scherenarm, Ursprung an der Wand, Tablett .5 x .5, Mitte x 1.65, Oberkante y .05."""
    m = Plain("espTray", 0.0)
    m.block((.02, 0, 0), (.04, .26, .26), GOLD)
    n, x0, x1 = 4, .05, 1.42
    for k in range(n):
        a, b = x0 + (x1 - x0) * k / n, x0 + (x1 - x0) * (k + 1) / n
        for s, y in ((1, 0), (-1, -.022)):
            d = Vector((b - a, 0, s * .20)).normalized()
            w = Vector((-d.z, 0, d.x)) * .018
            p, q = Vector((a, y, -s * .10)), Vector((b, y, s * .10))
            m.prism([(v.x, v.z) for v in (p - w, q - w, q + w, p + w)], [(v.x, v.z) for v in (p - w, q - w, q + w, p + w)], y - .009, y + .009, CHROME, CHROME, GOLD)
        m.turned(((a + b) / 2, -.04, 0), [(0, .020, GOLD), (.065, .020, GOLD), (.065, 0, GOLD)], 5)
    m.prism(rect(1.65, 0, .23, .23), rect(1.65, 0, .25, .25), .005, .05, GOLD, GOLD)
    m.face([(x, .005, z) for x, z in rect(1.65, 0, .23, .23)], DEEPGOLD)
    m.face([(x, .030, z) for x, z in rect(1.65, 0, .235, .235)], WHITE)


# ================================================================ Hut-Boutique

def shop_hat(m, c, kind, s=1.0, tone=CREAM, ribbon=CARPET, n=12):
    """Hut in der Auslage: 0 Sonnenhut, 1 Zylinder, 2 Glocke. Ursprung Auflage Mitte."""
    c, rows = Vector(c), (((.62, .02), (.30, .07), (.29, .16), (.25, .36), (.13, .44), (0, .45)), ((.42, .05), (.25, .02), (.24, .16), (.29, .60), (0, .60)), ((.46, 0), (.33, .10), (.33, .18), (.29, .36), (.14, .47), (0, .48)))[kind]
    if FAR:
        rows, n = (rows[0], rows[1], rows[3], rows[-1]), 6
    at = lambda k, r, y: c + Vector((r * math.cos(TAU * k / n), y, r * math.sin(TAU * k / n))) * s
    for j, ((r0, y0), (r1, y1)) in enumerate(zip(rows, rows[1:])):
        for k in range(n):
            m.face([at(k, r0, y0), at(k + 1, r0, y0), at(k + 1, r1, y1), at(k, r1, y1)], ribbon if j == 1 else tone if j else mix(tone, WHITE, .2 * (k % 2)))


def hat_shop():
    """Rosa Boutique, Schauseite +x, zwei Schaufenster mit je drei Hueten, Markise bis x 4.6, Riesenhut auf dem Dach bis y 7.5."""
    m = Plain("hatShop", 0.0)
    a, b, zz, x0, x1, hi = mix(MARBLE, WHITE, .2), mix(ROSEGOLD, MARBLE, .45), 4.6, -5.0, 3.8, 5.0
    floor_(m, -5, 4.6, -4.8, 4.8, tiles(-5, 4.6, -4.8, 4.8, LOW_POLY(6, 1), LOW_POLY(6, 1), a, b), .18)
    wall_, panel_ = BLUSHWALL, mix(ROSEGOLD, MARBLE, .25)
    for s in SIDES:
        shapes = [box2(-9, 0, 9, 9, wall_), box2(-9, 0, 9, .35, GOLD), box2(-9, 4.62, 9, 5, GOLD)]
        for k in range(3):
            u = -4.55 + 2.8 * k
            shapes += [box2(u, .8, u + 2.3, 4.1, GOLD), box2(u + .08, .88, u + 2.22, 4.02, panel_)]
            if not FAR:
                shapes += [dot(u + 1.15, 2.45, .78, GOLD, 16), dot(u + 1.15, 2.45, .70, mix(WINE, ROSE, .3), 16)]
        on_z(m, shapes, (x0, 0, x1, hi), s * zz)
        if not FAR:
            for k in range(3):
                city_emblem(m, (-3.4 + 2.8 * k, 2.45, s * (zz + .035)), (1, 0, 0), (0, 1, 0), .44, (5, 2, 1)[k], GOLD)
    m.face([(x0, 0, -zz), (x0, 0, zz), (x0, hi - .10, zz), (x0, hi - .10, -zz)], wall_)
    ring = [(x0, -zz), (x1, -zz), (x1, zz), (x0, zz)]
    edge_ = [(max(x0, x), z) for x, z in grow(ring, .10)]  # hinten buendig
    m.prism(edge_, edge_, hi - .10, hi + .06, GOLD, GOLD, mix(ROSEGOLD, MARBLE, .6))
    front = [box2(-9, 0, 9, 9, wall_), box2(-9, 0, 9, .35, GOLD), box2(-4.35, .55, -1.05, 3.45, GOLD), box2(1.05, .55, 4.35, 3.45, GOLD), box2(-4.22, .68, -1.18, 3.32, None), box2(1.18, .68, 4.22, 3.32, None),
             box2(-.85, 0, .85, 3.1, GOLD), dot(0, 3.1, .85, GOLD, 16), box2(-.72, .12, -.05, 2.85, fade(mix(WINE, INK, .2), ROSE, 0, 3)), box2(.05, .12, .72, 2.85, fade(mix(WINE, INK, .2), ROSE, 0, 3)), box2(-.20, 1.1, -.12, 1.8, HOT), box2(.12, 1.1, .20, 1.8, HOT)]
    on_x(m, front, (-zz, 0, zz, hi), x1)
    for s in SIDES:
        lo, hi_, back = *sorted((s * 1.18, s * 4.22)), 2.55
        m.face([(back, .68, lo), (back, .68, hi_), (back, 3.32, hi_), (back, 3.32, lo)], [AMBER, AMBER, WHITE, WHITE])
        m.face([(x1, .68, lo), (x1, .68, hi_), (back, .68, hi_), (back, .68, lo)], WINE)
        m.face([(x1, 3.32, lo), (x1, 3.32, hi_), (back, 3.32, hi_), (back, 3.32, lo)], HOT)
        for z in (lo, hi_):
            m.face([(x1, .68, z), (back, .68, z), (back, 3.32, z), (x1, 3.32, z)], ROSEGOLD)
        for k in range(3):
            z, y = s * (1.72 + .98 * k), (1.35, 1.85, 1.35)[k]
            m.turned((3.15, .68, z), [(0, .20, GOLD), (.05, .18, GOLD), (.08, .035, GOLD), (y - .80, .035, GOLD), (y - .70, .16, GOLD), (y - .66, .10, GOLD)] if not FAR else [(0, .04, GOLD), (y - .66, .04, GOLD)], LOW_POLY(8, 3))
            kind = (k + (s > 0)) % 3
            shop_hat(m, (3.15, y, z), kind, (.72, .85, .90)[kind], ((CREAM, CARPET), (NIGHT, GOLD), (PINK, WHITE), (HONEY, TEAL), (WINE, GOLD), (WHITE, PINK))[k + 3 * (s > 0)][0], ((CREAM, CARPET), (NIGHT, GOLD), (PINK, WHITE), (HONEY, TEAL), (WINE, GOLD), (WHITE, PINK))[k + 3 * (s > 0)][1], LOW_POLY(14, 7))
        # Markise
        n = LOW_POLY(8, 2)
        for k in range(n):
            za, zb, tone = s * (.98 + 3.44 * k / n), s * (.98 + 3.44 * (k + 1) / n), WHITE if k % 2 else ROSEGOLD
            m.face([(x1 + .02, 3.86, za), (x1 + .02, 3.86, zb), (4.58, 3.46, zb), (4.58, 3.46, za)], tone)
            m.face([(4.58, 3.46, za), (4.58, 3.46, zb), (4.58, 3.24, (za + zb) / 2)], GOLD)
        m.ball((4.0, 2.45, s * .98), .13, HOT, LOW_POLY(8, 5), LOW_POLY(6, 3))
        if not FAR:
            m.tube([(3.8, 2.25, s * .98), (4.0, 2.22, s * .98), (4.0, 2.34, s * .98)], .025, GOLD, 4)
    sign_x(m, 3.90, 1, 4.30, 0, .32, 1.95, .10)
    # Riesenhut auf dem Dach
    c, n = Vector((-.5, 5.06, 0)), LOW_POLY(26, 11)
    wave = lambda k, r: .12 * math.sin(3 * TAU * k / n + .6) * max(0, r - 1.6) / 1.6
    at = lambda k, r, y: c + Vector((r * math.cos(TAU * k / n), y + wave(k, r), r * math.sin(TAU * k / n)))
    rows = ((3.15, .30, CREAM), (2.4, .18, CREAM), (1.62, .22, CARPET), (1.58, .78, CREAM), (1.50, 1.45, CREAM), (1.15, 2.05, CREAM), (.55, 2.34, CREAM), (0, 2.40, CREAM))
    for (r0, y0, tone), (r1, y1, _) in zip(rows, rows[1:]):
        for k in range(n):
            m.face([at(k, r0, y0), at(k + 1, r0, y0), at(k + 1, r1, y1), at(k, r1, y1)], mix(tone, rgb(226, 190, 130), .35 * (k % 2)) if tone is CREAM else tone)
    m.turned((c.x, hi, c.z), [(0, 1.3, GOLD), (.24, 1.3, GOLD)], LOW_POLY(12, 6))
    first = len(m.faces)
    bow(m, (0, 0, 0), 1.0, CARPET, GOLD, Matrix.Rotation(PI / 2, 3, "Y"), .55)
    for points, _ in m.faces[first:]:
        for p in points:
            p.x, p.y, p.z = p.x + c.x + 1.72, p.y + c.y + .78, p.z


# ================================================================ Karussell

def kid_ride():
    """Karussellsockel Radius 4.7, y 0 bis .3, Mittelsaeule bis 3.4."""
    m, n = Plain("kidRide", 0.0), LOW_POLY(30, 14)
    m.turned((0, 0, 0), [(0, 4.7, GOLD), (.06, 4.62, lambda k: CARPET if k % 2 else CREAM), (.24, 4.62, GOLD), (.30, 4.55, MARBLE), (.30, .5, MARBLE)], n)
    q = LOW_POLY(12, 7)
    m.turned((0, .30, 0), [(0, .62, GOLD), (.14, .56, GOLD), (.20, .44, lambda k: PINK if k % 2 else CREAM), (1.35, .38, GOLD), (1.50, .46, GOLD), (1.56, .38, lambda k: OCEAN if k % 2 else CREAM), (2.65, .36, GOLD), (2.85, .52, GOLD), (3.10, .52, GOLD)], q)
    for k in range(LOW_POLY(12, 0)):
        a = TAU * k / 12
        m.ball((.50 * math.cos(a), 1.74, .50 * math.sin(a)), .05, HOT, 5, 4)
    for k in range(LOW_POLY(15, 0)):  # Lichter im Sockel
        a = TAU * (k + .5) / 15
        e, u = Vector((math.cos(a), 0, math.sin(a))), Vector((-math.sin(a), 0, math.cos(a))) * .11
        c = e * 4.645 + Vector((0, .15, 0))
        m.face([c - u - Vector((0, .05, 0)), c + u - Vector((0, .05, 0)), c + u + Vector((0, .05, 0)), c - u + Vector((0, .05, 0))], HOT)


def kid_ride_top():
    """Drehteil: Platte Radius 4.4 auf y .35, Dach wie eine Radkappe (y 3.4 bis 4.8), 5 Goldstangen. Plaetze Radius 3.2, alle 72 Grad ab +z, bleiben leer."""
    m, n = Plain("kidRideTop", 0.0), LOW_POLY(30, 15)
    ring = lambda k, r: (r * math.sin(TAU * k / n), r * math.cos(TAU * k / n))
    tones = (rgb(250, 214, 222), rgb(206, 226, 244), rgb(252, 236, 196), rgb(226, 212, 244), rgb(250, 222, 200))
    shapes = []
    for k in range(n):
        shapes.append(([ring(k, 4.4), ring(k + 1, 4.4), ring(k + 1, .6), ring(k, .6)], tones[int(((k + .5) / n * 5 + .5) % 5)]))
    for k in range(5):
        u, v = 3.2 * math.sin(TAU * k / 5), 3.2 * math.cos(TAU * k / 5)
        shapes += ([] if FAR else [dot(u, v, .98, GOLD, 16)]) + [dot(u, v, .88, (CARPET, OCEAN, MUSTARD, PLUM, TEAL)[k], LOW_POLY(16, 6))]
        if not FAR:
            shapes += star2(u, v, .70, CREAM)
    lay(m, shapes, (-5, -5, 5, 5), .35)
    if not FAR:
        m.turned((0, 0, 0), [(.315, 4.4, GOLD), (.35, 4.4, GOLD)], n)
    for k in range(5):
        a = TAU * (k + .5) / 5
        x, z = 4.05 * math.sin(a), 4.05 * math.cos(a)
        m.turned((x, .35, z), [(0, .13, GOLD), (.06, .055, GOLD), (1.35, .055, HOT), (1.45, .055, GOLD), (3.12, .055, GOLD)] if not FAR else [(0, .06, GOLD), (3.12, .06, GOLD)], LOW_POLY(6, 3))
    # Radkappe: Rand, Speichenfelder, Nabe. Unterseite hell
    fan = lambda a, b: lambda k: a if k // (n // 15) % 3 else b
    cap = [(3.45, .5, CREAM), (3.42, 4.45, GOLD), (3.40, 4.62, GOLD), (3.58, 4.70, CARPET), (3.66, 4.66, GOLD), (3.74, 4.45, CHROME), (3.86, 4.10, fan(mix(CHROME, WHITE, .3), WINE)), (4.28, 1.75, GOLD), (4.36, 1.55, CHROME), (4.44, 1.10, GOLD), (4.66, .55, HOT), (4.80, 0, HOT)]
    if FAR:
        cap = [(3.45, .5, CREAM), (3.42, 4.68, CARPET), (3.66, 4.66, fan(mix(CHROME, WHITE, .3), WINE)), (4.28, 1.75, GOLD), (4.80, 0, HOT)]
    m.turned((0, 0, 0), cap, n)
    for k in range(LOW_POLY(10, 0)):
        a = TAU * (k + .5) / 10
        m.ball((4.66 * math.sin(a), 3.49, 4.66 * math.cos(a)), .075, (HOT, AMBER)[k % 2], 5, 3)


# ================================================================ Fussball

def ball_field():
    """Kunstrasen in zwei Blautoenen, x +-5.3, z +-14.4, Bande aussen +-5.5 / +-14.6, .5 hoch. Torlinien bei z +-13.6."""
    m = Plain("ballField", 0.0)
    a, b, n = rgb(52, 104, 176), rgb(70, 130, 200), 12
    shapes = [box2(-9, -20, 9, 20, a)] + [box2(-9, -13.6 + 27.2 * k / n, 9, -13.6 + 27.2 * (k + 1) / n, b) for k in range(0, n, 2)]
    w = .05
    line = lambda u0, v0, u1, v1: box2(u0, v0, u1, v1, PAINT)
    shapes += [line(-5.1, -13.6 - w, 5.1, -13.6 + w), line(-5.1, 13.6 - w, 5.1, 13.6 + w), line(-5.1 - w, -13.65, -5.1 + w, 13.65), line(5.1 - w, -13.65, 5.1 + w, 13.65), line(-5.1, -w, 5.1, w)]
    for g in SIDES:
        shapes += [line(-2.9, g * 10.6 - w, 2.9, g * 10.6 + w), line(-2.9 - w, min(g * 10.6, g * 13.6), -2.9 + w, max(g * 10.6, g * 13.6)), line(2.9 - w, min(g * 10.6, g * 13.6), 2.9 + w, max(g * 10.6, g * 13.6)),
                   box2(-1.8, min(g * 13.65, g * 14.4), 1.8, max(g * 13.65, g * 14.4), mix(NIGHT, a, .4)), dot(0, g * 11.6, .12, PAINT, 8)]
    q = LOW_POLY(24, 7)
    for k in range(q):
        p = lambda i, r: (r * math.cos(TAU * i / q), r * math.sin(TAU * i / q))
        shapes.append(([p(k, 1.75), p(k + 1, 1.75), p(k + 1, 1.65), p(k, 1.65)], PAINT))
    shapes.append(dot(0, 0, .16, PAINT, 8))
    if FAR:
        shapes = [x for x in shapes if len(x[0]) < 8]
    lay(m, shapes, (-5.3, -14.4, 5.3, 14.4))
    wall_, t = mix(MARBLE, WHITE, .2), .2
    for (x0, z0), (x1, z1) in (((-5.5, -14.6), (5.5, -14.4)), ((-5.5, 14.4), (5.5, 14.6)), ((-5.5, -14.4), (-5.3, 14.4)), ((5.3, -14.4), (5.5, 14.4))):
        ring = [(x0, z0), (x1, z0), (x1, z1), (x0, z1)]
        m.prism(ring, ring, 0, .43, mix(wall_, PLUM, .15), wall_)
        m.prism(ring, ring, .43, .50, GOLD, GOLD, GOLD)
    if FAR:
        return
    for s in SIDES:  # bunte Felder innen und aussen auf der Bande
        for k in range(8):
            z = -12.6 + 3.6 * k
            for x in (5.27, 5.53):
                m.face([(s * x, .10, z - 1.2), (s * x, .10, z + 1.2), (s * x, .36, z + 1.2), (s * x, .36, z - 1.2)], (CARPET, MUSTARD, PLUM, PINK)[k % 4])
        for z in (-14.5, 14.5):
            m.ball((s * 5.4, .60, z), .12, HOT, 7, 5)


def ball_goal():
    """Tor 3.6 breit, 1.7 hoch, .9 tief, Ursprung Mitte der Torlinie, offen nach +z."""
    m = Plain("ballGoal", 0.0)
    w, h, d, r = 1.755, 1.655, .86, .045
    for s in SIDES:
        m.tube([(s * w, 0, 0), (s * w, h, 0)], r, WHITE, 6)
        m.tube([(s * w, h, 0), (s * w, h * .97, -.30), (s * w, .03, -d)], .026, GOLD, 5)
        m.tube([(s * w, .03, 0), (s * w, .03, -d)], .026, GOLD, 5)
    m.tube([(-w - r, h, 0), (w + r, h, 0)], r, WHITE, 6)
    m.tube([(-w, .03, -d), (w, .03, -d)], .026, GOLD, 4)
    flat_ = lambda a, b, u: m.face([Vector(a) - Vector(u), Vector(a) + Vector(u), Vector(b) + Vector(u), Vector(b) - Vector(u)], PEARL)
    back = lambda t: (h * .97 * (1 - t) + .03 * t, -.30 - (d - .30) * t)
    for k in range(1, 10):
        x = -w + 2 * w * k / 10
        flat_((x, h, 0), (x, h * .97, -.30), (.008, 0, 0))
        flat_((x, h * .97, -.30), (x, .03, -d), (.008, 0, 0))
    for t in (0, .22, .44, .66, .84):
        y, z = back(t)
        flat_((-w, y, z), (w, y, z), (0, .008, 0))
        for s in SIDES:
            flat_((s * w, y, 0), (s * w, y, z), (0, .008, 0))


def play_ball():
    """Ball Radius .32, Ursprung Mitte: 12 weinrote Fuenfecke, 20 weisse Sechsecke."""
    m, g = Plain("playBall", 0.0), (1 + math.sqrt(5)) / 2
    tips = [Vector(p).normalized() for a in SIDES for b in SIDES for p in ((0, a, b * g), (a, b * g, 0), (b * g, 0, a))]
    near_ = lambda p: [q for q in tips if 0 < (p - q).length < 1.2]
    cut = lambda p, q: p.lerp(q, 1 / 3).normalized() * .32
    for p in tips:
        u = p.cross(Vector((.3, 1, .2))).normalized()
        w = p.cross(u)
        ring = [cut(p, q) for q in sorted(near_(p), key=lambda q: math.atan2(q.dot(w), q.dot(u)))]
        for k in range(5):
            m.face([p * .32, ring[k], ring[(k + 1) % 5]], LIVERY)
    for i, p in enumerate(tips):
        for j in range(i + 1, 12):
            for k in range(j + 1, 12):
                q, r = tips[j], tips[k]
                if max((p - q).length, (q - r).length, (p - r).length) < 1.2:
                    ring = [cut(p, q), cut(q, p), cut(q, r), cut(r, q), cut(r, p), cut(p, r)]
                    c = (p + q + r).normalized() * .32
                    for e in range(6):
                        m.face([c, ring[e], ring[(e + 1) % 6]], WHITE)


def ball_board():
    """Anzeigetafel, Tafel 2.2 x 1.0 (z x y), Mitte y 2.9, Front +x bei x .12, leer."""
    m = Plain("ballBoard", 0.0)
    m.turned((0, 0, 0), [(0, .24, GOLD), (.06, .24, MARBLE), (.24, .16, GOLD), (.30, .075, NIGHT), (2.3, .065, GOLD), (2.42, .065, GOLD)], 8)
    sign_x(m, .12, 1, 2.9, 0, .5, 1.1, .20)
    m.face([(-.08, 2.4, -1.1), (-.08, 2.4, 1.1), (-.08, 3.4, 1.1), (-.08, 3.4, -1.1)], WINE)
    m.ball((0, 3.56, 0), .17, WHITE, 8, 6)
    m.turned((0, 3.38, 0), [(0, .16, GOLD), (.06, .10, GOLD)], 8)


# ================================================================ Schleuse

def lock_house():
    """Schleusengebaeude hinter dem Band. Fassade x 2.0 nach -x, Kammer z 3.1 bis 6.1, y 1.0 bis 3.3, x bis 5.0."""
    m = Plain("lockHouse", 0.0)
    xf, xb, zz, hi = 2.0, 7.2, 7.4, 7.5
    wall_, rib, soot = mix(MARBLE, PLUM, .10), mix(MARBLE, WHITE, .3), rgb(30, 24, 32)
    milk = lambda v0, v1: fade(rgb(226, 62, 48), rgb(244, 206, 196), v0, v1)
    shapes = [box2(-9, 0, 9, 9, wall_), box2(-9, 0, 9, .45, mix(WINE, INK, .25)), box2(-9, .45, 9, .55, GOLD), box2(-9, 5.05, 9, 5.15, GOLD), box2(-9, 6.72, 9, 6.84, GOLD)]
    for z in (-7.15, -4.6, -2.35, -.55, 1.55, 2.72, 6.48, 7.15):  # Pilaster
        shapes += [box2(z - .22, .55, z + .22, 6.72, rib), box2(z - .22, 4.75, z + .22, 5.05, GOLD)]
    for z0, z1, y0, y1 in ((-4.2, -2.75, 1.2, 4.5), (-1.95, -.95, 1.2, 4.5), (-6.75, -5.0, 3.55, 4.5), (3.1, 6.1, 3.85, 4.6)):
        shapes += [box2(z0, y0, z1, y1, GOLD), box2(z0 + .10, y0 + .10, z1 - .10, y1 - .10, milk(y0, y1))]
        if not FAR:
            shapes += [box2((z0 + z1) / 2 - .03, y0, (z0 + z1) / 2 + .03, y1, GOLD)] + [box2(z0, y, z1, y + .06, GOLD) for y in (2.2, 3.3) if y0 < y < y1]
    for k in range(LOW_POLY(9, 0)):  # Lichtschlitze unter dem Dach
        z = -6.4 + 1.6 * k
        shapes.append(box2(z - .5, 6.95, z + .5, 7.22, milk(6.95, 7.22)))
    shapes += [box2(2.94, .85, 6.26, 3.46, GOLD), box2(3.1, 1.0, 6.1, 3.3, None)]
    on_x(m, shapes, (-zz, 0, zz, hi), xf)
    # Kammer, innen dunkel, mit Schacht im Boden
    a, b, c = 3.1, 6.1, 5.0
    glow_ = rgb(150, 34, 30)
    m.face([(c, 0.05, a), (c, 0.05, b), (c, 3.3, b), (c, 3.3, a)], [soot, soot, glow_, glow_])
    for z in (a, b):
        m.face([(xf, 0.05, z), (c, 0.05, z), (c, 3.3, z), (xf, 3.3, z)], [soot, soot, INK, INK])
    m.face([(xf, 3.3, a), (c, 3.3, a), (c, 3.3, b), (xf, 3.3, b)], soot)
    m.face([(xf, .05, a), (c, .05, a), (c, .05, b), (xf, .05, b)], INK)
    m.face([(xf + .04, .05, a), (xf + .04, .05, b), (xf + .04, 1.0, b), (xf + .04, 1.0, a)], soot)
    if not FAR:
        m.block((4.94, 3.05, 4.6), (.08, .10, 2.4), EMBER)
        for z in (a + .06, b - .06):  # Fuehrungsschienen der Hebebuehne
            m.block((3.5, 1.68, z), (.16, 3.2, .06), GOLD)
    # Seiten, Rueckwand, Dach
    for s in SIDES:
        shapes = [box2(0, 0, 9, 9, wall_), box2(0, 0, 9, .45, mix(WINE, INK, .25)), box2(0, .45, 9, .55, GOLD), box2(0, 5.05, 9, 5.15, GOLD), box2(0, 6.72, 9, 6.84, GOLD)]
        for x in (2.9, 4.7):
            shapes += [box2(x, 1.2, x + 1.5, 4.5, GOLD), box2(x + .1, 1.3, x + 1.4, 4.4, milk(1.2, 4.5))]
        on_z(m, shapes, (xf, 0, xb, hi), s * zz)
    m.face([(xb, 0, -zz), (xb, 0, zz), (xb, hi - .14, zz), (xb, hi - .14, -zz)], wall_)
    m.face([(xf, hi, -zz), (xb, hi, -zz), (xb, hi, zz), (xf, hi, zz)], mix(MARBLE, PLUM, .3))
    ring = [(xf - .14, -zz - .08), (xb, -zz - .08), (xb, zz + .08), (xf - .14, zz + .08)]
    m.prism(ring, ring, hi - .14, hi + .10, GOLD, GOLD, None)
    m.face([(x, hi - .14, z) for x, z in ring], DEEPGOLD)
    for z in (-3.9, 3.9):
        q = LOW_POLY(14, 6)
        m.turned((5.6, hi, z), [(0, .72, GOLD), (.16, .66, MARBLE), (.24, .46, rib), (1.10, .42, CARPET), (1.34, .42, rib), (1.62, .40, GOLD), (1.72, .52, GOLD), (1.90, .50, soot), (1.84, .36, EMBER), (1.60, 0, EMBER)] if not FAR else [(0, .60, GOLD), (.24, .46, rib), (1.10, .42, CARPET), (1.34, .42, rib), (1.90, .50, EMBER), (1.80, 0, EMBER)], q)
    if not FAR:
        crest = [(z, hi + .10 + .62 * math.sqrt(max(0, 1 - (z / 2.4) ** 2))) for z in [-2.4 + .6 * k for k in range(9)]]
        for x in (xf - .04, xf + .22):
            m.face([(x, y, z) for z, y in crest], GOLD)
        for (z0, y0), (z1, y1) in zip(crest, crest[1:]):
            m.face([(xf - .04, y0, z0), (xf + .22, y0, z0), (xf + .22, y1, z1), (xf - .04, y1, z1)], DEEPGOLD)
        city_emblem(m, (xf - .08, hi + .40, 0), (0, 0, 1), (0, 1, 0), .24, 0, WINE)
    sign_x(m, 1.95, -1, 5.90, 0, .48, 3.15, .06, .08)
    # Rollentisch zwischen Kammer und Band
    for z in (a + .07, b - .07):
        m.prism(rect(.81, z, 1.14, .07), rect(.81, z, 1.14, .07), 0, .96, mix(COAL, WINE, .4), COAL, GOLD)
        if not FAR:
            m.face([(-.34, .60, z + math.copysign(.10, z - 4.6)), (1.98, .60, z + math.copysign(.10, z - 4.6)), (1.98, .68, z + math.copysign(.10, z - 4.6)), (-.34, .68, z + math.copysign(.10, z - 4.6))], HOT)
    m.face([(-.31, 0, a), (-.31, 0, b), (-.31, .82, b), (-.31, .82, a)], COAL)
    m.face([(-.35, .80, a), (2, .80, a), (2, .80, b), (-.35, .80, b)], INK)
    for k in range(LOW_POLY(8, 4)):
        x, r, q = -.20 + 2.05 * k / (LOW_POLY(8, 4) - 1), .09, LOW_POLY(8, 5)
        at = lambda i, z: (x + r * math.sin(TAU * i / q), .91 + r * math.cos(TAU * i / q), z)
        for i in range(q):
            m.face([at(i, a + .14), at(i + 1, a + .14), at(i + 1, b - .14), at(i, b - .14)], CHROME if i % 2 else STEEL)
    # Kolben hinter Glasstaeben, Rohr zur Kammer
    px, pz, r, n = 1.7, .5, .5, LOW_POLY(12, 8)
    m.turned((px, 0, pz), [(0, .62, GOLD), (.10, .58, WINE), (1.0, .56, GOLD), (1.20, .56, GOLD), (1.20, 0, INK)], n)
    m.turned((px, 4.5, pz), [(0, 0, INK), (0, .56, GOLD), (.16, .56, GOLD), (.24, .40, GOLD), (.42, .24, GOLD), (.50, 0, GOLD)], n)
    for k in range(0, 12, 2):  # Lamellen statt Glas, dazwischen sieht man den Kolben
        e = lambda t, f=1.0: (px + r * f * math.cos(t), pz + r * f * math.sin(t))
        t = TAU * (k + .5) / 12 + PI / 12
        (xa, za), (xc, zc) = e(t - .085), e(t + .085)
        m.face([(xa, 1.2, za), (xc, 1.2, zc), (xc, 4.5, zc), (xa, 4.5, za)], [mix(SHINE_GLASS, WHITE, .5)] * 2 + [WHITE] * 2)
    for y in (2.3, 3.4) if not FAR else ():
        m.turned((px, y, pz), [(0, .49, GOLD), (0, .54, GOLD), (.07, .54, GOLD), (.07, .49, GOLD)], n)
    m.tube([(px, 4.86, pz + .1), (px - .05, 4.95, pz + .9), (px - .05, 4.80, 2.4), (px + .05, 4.55, 2.62), (px + .05, .9, 2.62), (px + .05, .45, 2.8)], .15, mix(GOLD, WINE, .15), LOW_POLY(8, 4))
    if not FAR:
        m.lathe((px - .12, 3.0, 2.62), (-1, 0, 0), [(0, .10, GOLD), (.08, .26, GOLD), (.12, .26, WHITE), (.12, 0, WHITE)], 12)
        m.face([(px - .26, 2.98, 2.60), (px - .26, 3.02, 2.60), (px - .26, 3.18, 2.76)], CARPET)
    # Bandgestell mit Umlenkrollen
    x0, x1, z0, z1 = -2.65, -.35, -7.2, 6.4
    ring = [(x0, z0), (x1, z0), (x1, z1), (x0, z1)]
    m.prism(ring, ring, .62, .97, mix(WINE, INK, .25), WINE, COAL)
    m.face([(x, .62, z) for x, z in ring], INK)
    inner = [(x0 + .25, z0), (x1 - .25, z0), (x1 - .25, z1 - .2), (x0 + .25, z1 - .2)]
    m.prism(inner, inner, 0, .62, INK, COAL)
    for z in [-4.2 + 2.05 * k for k in range(LOW_POLY(6, 3))]:
        m.block((x0 + .06, .40, z), (.16, .80, .20), GOLD)
    m.face([(x0 - .03, .76, z0), (x0 - .03, .76, z1), (x0 - .03, .84, z1), (x0 - .03, .84, z0)], HOT)
    m.face([(x0, .76, z1 + .03), (x1, .76, z1 + .03), (x1, .84, z1 + .03), (x0, .84, z1 + .03)], HOT)
    # Portal mit Gummivorhang am Ende des Bands
    x0, x1, z0, z1, h = -3.0, 0.0, -7.4, -4.6, 3.3
    on_z(m, [box2(-9, 0, 9, 9, MARBLE), box2(-9, 2.98, 9, 9, GOLD), box2(-2.87, 0, -.13, 3.02, GOLD), box2(-2.75, 1.0, -.25, 2.9, None), box2(-2.75, 0, -.25, 1.0, INK)], (x0, 0, x1, h), z1)
    m.face([(x0, 0, z0), (x0, 0, z1), (x0, h, z1), (x0, h, z0)], [wall_, wall_, MARBLE, MARBLE])
    m.face([(x1, 0, z0), (x1, 0, z1), (x1, h, z1), (x1, h, z0)], wall_)
    m.face([(x0, 0, z0), (x1, 0, z0), (x1, h, z0), (x0, h, z0)], wall_)
    m.face([(x0, h, z0), (x1, h, z0), (x1, h, z1), (x0, h, z1)], GOLD)
    on_x(m, [box2(-7.0, 1.0, -5.0, 2.6, GOLD), box2(-6.9, 1.1, -5.1, 2.5, milk(1.1, 2.5))], (-9, 0, 0, 9), x0 - .03)
    for quad, tone in (([(x1, h, z0), (x1, h, z1), (xf, h, z1), (xf, h, z0)], GOLD), ([(x1, 0, z1), (xf, 0, z1), (xf, h, z1), (x1, h, z1)], wall_), ([(x1, 2.98, z1 + .02), (xf, 2.98, z1 + .02), (xf, h, z1 + .02), (x1, h, z1 + .02)], GOLD)):  # Uebergang zum Gebaeude
        m.face(quad, tone)
    for x in (-2.75, -.25):
        m.face([(x, 1.0, z1), (x, 1.0, z0 + .1), (x, 2.9, z0 + .1), (x, 2.9, z1)], INK)
    m.face([(-2.75, 1.0, z0 + .1), (-.25, 1.0, z0 + .1), (-.25, 2.9, z0 + .1), (-2.75, 2.9, z0 + .1)], INK)
    m.face([(-2.75, 2.9, z1), (-.25, 2.9, z1), (-.25, 2.9, z0 + .1), (-2.75, 2.9, z0 + .1)], INK)
    for k in range(LOW_POLY(9, 5)):
        n = LOW_POLY(9, 5)
        xa, xc = -2.75 + 2.5 * k / n + .015, -2.75 + 2.5 * (k + 1) / n - .015
        z, y = z1 - .10 - .08 * (k % 2), 1.55 + .10 * ((k * 5) % 3)
        m.face([(xa, 2.9, z), (xc, 2.9, z), (xc, y, z - .05), (xa, y, z - .05)], [rgb(66, 60, 70)] * 2 + [rgb(40, 36, 46)] * 2)
    if not FAR:
        for s in SIDES:
            m.ball((-1.5 + s * 1.2, 3.46, z1 - .2), .14, EMBER, 7, 5)
            m.turned((-1.5 + s * 1.2, 3.3, z1 - .2), [(0, .16, GOLD), (.06, .14, GOLD)], 7)
    # Gelaender fuer Zuschauer
    for y, w in ((.87, .035), (.48, .022)):
        m.prism(rect(-3.2, 0, w, 7.4), rect(-3.2, 0, w, 7.4), y - w, y + w * .85, GOLD, GOLD, GOLD)
    for k in range(LOW_POLY(9, 5)):
        z = -7.3 + 14.6 * k / (LOW_POLY(9, 5) - 1)
        m.turned((-3.2, 0, z), [(0, .12, GOLD), (.04, .04, GOLD), (.86, .035, GOLD)], LOW_POLY(6, 4))


def lock_belt():
    """Ein Meter Gurt, x +-1.05, z 0 bis 1, y 0, mit Mitnehmer bei z .5 (bis y .035)."""
    m = Plain("lockBelt", 0.0)
    rubber, dark = rgb(52, 48, 60), rgb(40, 36, 48)
    for x0, x1, tone in ((-1.05, -.97, GOLD), (-.97, .97, rubber), (.97, 1.05, GOLD)):
        for z0, z1 in ((0, .5), (.5, 1)) if tone is rubber else ((0, 1),):
            m.face([(x0, 0, z0), (x1, 0, z0), (x1, 0, z1), (x0, 0, z1)], dark if z0 else tone)
    for za, zb, ya, yb in ((.44, .47, 0, .035), (.47, .53, .035, .035), (.53, .56, .035, 0)):
        m.face([(-.97, ya, za), (.97, ya, za), (.97, yb, zb), (-.97, yb, zb)], MUSTARD if ya == yb else dark)


def lock_leaf():
    """Tuerblatt z 0 bis 1.5, y 0 bis 2.3, x +-.06, Schauseite -x mit Warnstreifen und Bullauge."""
    m = Plain("lockLeaf", 0.0)
    metal = mix(STEEL, WINE, .25)
    for s in SIDES:
        shapes = [box2(0, 0, 9, 9, GOLD), box2(.06, .06, 1.44, 2.24, fade(metal, mix(metal, WHITE, .35), 0, 2.3))]
        if s < 0:
            for k in range(4):
                u = .06 + .46 * k
                shapes.append(([(u, .18), (min(1.44, u + .23), .18), (min(1.44, u + .36), .56), (min(1.44, u + .13), .56)], CARPET))
            shapes += [dot(.75, 1.55, .34, GOLD, 12), dot(.75, 1.55, .26, rgb(226, 82, 62), 12)]
        on_x(m, shapes, (0, 0, 1.5, 2.3), s * .06)
    for z in (0, 1.5):
        m.face([(-.06, 0, z), (.06, 0, z), (.06, 2.3, z), (-.06, 2.3, z)], INK if z == 0 else GOLD)
    m.face([(-.06, 2.3, 0), (.06, 2.3, 0), (.06, 2.3, 1.5), (-.06, 2.3, 1.5)], GOLD)


def lock_piston():
    """Kolben Radius .46, y 0 bis .5, Stange bis 2.7."""
    m = Plain("lockPiston", 0.0)
    m.turned((0, 0, 0), [(0, 0, INK), (0, .46, CARPET), (.20, .46, GOLD), (.30, .46, CARPET), (.50, .46, GOLD), (.50, .10, CHROME)], 10)
    m.turned((0, .5, 0), [(0, .10, CHROME), (2.2, .10, CHROME)], 8)


def lock_crate():
    """Schrottcontainer x +-1.1, z +-1.25, y 0 bis 1.5, oben offen. Zur Seite -x nur vier Gitterstaebe."""
    m = Plain("lockCrate", 0.0)
    hx, hz, hi = 1.1, 1.25, 1.5
    steel, rust = mix(TEAL, DUST_, .45), rgb(146, 80, 48)
    tone = lambda k: (steel, mix(steel, rust, .55), rust)[int(noise_at(k, 5) * 3)]
    m.prism(rect(0, 0, hx, hz), rect(0, 0, hx, hz), 0, .07, INK, RUST, None)
    m.face([(x, .07, z) for x, z in rect(0, 0, hx, hz)], rgb(70, 50, 44))
    # Trapezblech auf drei Seiten
    def sheet_(p, q, n, seed):
        p, q = Vector(p), Vector(q)
        out = Vector(((q - p).z, 0, -(q - p).x)).normalized() * .05
        if out.dot(p + q) > 0:
            out = -out  # Rippen nach innen, aussen bleibt das Mass
        line = []
        for k in range(n):
            for t, d in ((.0, 0), (.38, 0), (.5, 1), (.88, 1)):
                line.append(p.lerp(q, (k + t) / n) + out * d)
        line.append(q)
        if FAR:
            line = [p, p.lerp(q, .5), q]
        for k, (a, b) in enumerate(zip(line, line[1:])):
            low = tone(k // 4 + seed)
            for y0, y1, c in ((.07, .55, mix(low, rust, .6)), (.55, 1.40, low)) if not FAR else ((.07, 1.50, mix(low, rust, .3)),):
                m.face([a + Vector((0, y0, 0)), b + Vector((0, y0, 0)), b + Vector((0, y1, 0)), a + Vector((0, y1, 0))], c)
    sheet_((-1.04, 0, hz - .02), (hx - .02, 0, hz - .02), 5, 1)
    sheet_((-1.04, 0, -hz + .02), (hx - .02, 0, -hz + .02), 5, 7)
    sheet_((hx - .02, 0, -hz + .02), (hx - .02, 0, hz - .02), 5, 13)
    for x in (-hx + .06, hx - .06):
        for z in (-hz + .06, hz - .06):
            if x < 0 or not FAR:
                m.prism(rect(x, z, .06, .06), rect(x, z, .06, .06), .07, 1.40, DARK_RUST_, rust)
    for c, size in (((0, 1.45, hz - .05), (2.2, .10, .10)), ((0, 1.45, -hz + .05), (2.2, .10, .10)), ((-hx + .05, 1.45, 0), (.10, .10, 2.3)), ((hx - .05, 1.45, 0), (.10, .10, 2.3))):
        if FAR:
            x, y, z = c
            m.face([(x - size[0] / 2, 1.5, z - size[2] / 2), (x + size[0] / 2, 1.5, z - size[2] / 2), (x + size[0] / 2, 1.5, z + size[2] / 2), (x - size[0] / 2, 1.5, z + size[2] / 2)], rust)
        else:
            m.block(c, size, rust, mix(rust, MUSTARD, .3))
    for k in range(4):
        z = -.87 + .58 * k
        if FAR:
            m.face([(-hx + .05, .07, z - .03), (-hx + .05, .07, z + .03), (-hx + .05, 1.42, z + .03), (-hx + .05, 1.42, z - .03)], DARK_RUST_)
        else:
            m.prism(rect(-hx + .05, z, .028, .028), rect(-hx + .05, z, .028, .028), .07, 1.42, DARK_RUST_, rust)


DUST_, DARK_RUST_ = rgb(150, 128, 100), rgb(96, 54, 42)
WRECK_EYES = {"lockWreckA": [(-.98, .72, -.75), (-.98, .72, -.25), (-.70, 1.28, .35), (-.70, 1.28, .80)], "lockWreckB": [(-.98, .60, .30), (-.98, 1.05, .30), (-.90, 1.20, -.65)]}


def scrap_tools():
    """husk, dent und hub aus build_scrapyard.py im eigenen Namensraum. Lampen entfallen, die Augen sitzen woanders."""
    tools = {"__name__": "build_scrapyard", "__file__": os.path.join(HOME, "build_scrapyard.py")}
    with open(tools["__file__"], encoding="utf-8") as yard:
        exec(compile(yard.read().split('\nwreck_car("wreckCar"')[0], "build_scrapyard.py", "exec"), tools)
    del tools["models"][:]
    tools["Car"].lamp = lambda self, *rest, **more: self
    return tools


def lock_wrecks():
    """Gequetschte Autos als Fuellung fuer lockCrate, Blick -x. Augen (wreckEye) an WRECK_EYES."""
    tools = scrap_tools()
    husk, hub, soft_ = tools["husk"], tools["hub"], tools["soft"]
    HX, LO, HI, HZ = .98, .08, 1.5, 1.12

    def press(car, first, at, nose=None):
        """Bildet ab: at(x, y, z des Wagens) -> Ort im Container, danach wird an den Waenden plattgedrueckt."""
        new = []
        for points, color in car.faces[first:]:
            if nose is not None and max(p.z for p in points) < nose:
                continue
            quad = []
            for p in points:
                q = Vector(at(p))
                q += Vector((soft_(q.y * 2, q.z * 3, q.x * 3, 2), soft_(q.x * 3, q.z * 2, q.y * 2, 5), soft_(q.y * 3, q.x * 2, q.z * 3, 9))) * .035
                quad.append(Vector((max(-HX, min(HX, q.x)), max(LO, min(HI, q.y)), max(-HZ, min(HZ, q.z)))))
            new.append((quad, color))
        car.faces[first:] = new

    def socket(car, c, tone):
        """Lampentopf um ein Auge, oeffnet nach -x. wreckEye (Radius .15) sitzt darin."""
        x, y, z = c
        car.lathe((x, y, z), (-1, 0, 0), [(-.22, .09, tone), (-.06, .165, tone), (.0, .185, RUST), (.02, .165, RUST), (-.05, .140, COAL), (-.10, 0, COAL)], 12)

    def mouth(car, x, y, z, w, tone=INK):
        car.tube([(x, y - .050, z - w), (x - .03, y + .010, z - w * .4), (x - .03, y + .010, z + w * .4), (x, y - .050, z + w)], .020, tone, 6)
    done = []
    for name in ("lockWreckA", "lockWreckB"):
        car = tools["Car"](name)
        car.grain = .12
        # Pressblock als Unterbau
        paint_ = tools["corroded"](STEEL, 6)
        low, top = (.10, .78) if name[-1] == "A" else (.10, .62)
        shell(car, [(-1.08, low + .03, top - .06, .70, .66), (-.95, low, top, .86, .82), (.0, low, top, .88, .84), (.95, low, top, .86, .82), (1.08, low + .03, top - .06, .70, .66)],
              lambda z, h, s, y: COAL if math.sin(y * 41 + 3 * math.sin(z * 4)) > .80 else paint_(s, y * .5, z * 1.6), 20, .32, .22, lambda z: .10)
        if name[-1] == "A":
            # Zwei Gesichter: unten rot, darueber gelb, Nase nach -x. Lampenabstand im Wagen 1.04 auf .50 und .45 gestaucht
            first = len(car.faces)
            husk(car, rgb(186, 58, 46), 3, .55, (), .10)
            press(car, first, lambda p: (-.93 - (p.z - 1.70) * .60, .70 + (p.y - .62) * .82, -.50 + p.x * .60), .2)
            first = len(car.faces)
            husk(car, MUSTARD, 8, .55, (), .12)
            press(car, first, lambda p: (-.66 - (p.z - 1.70) * .55, 1.24 + (p.y - .62) * .62, .575 + p.x * .56), .2)
            first = len(car.faces)
            tones = (rgb(186, 58, 46), rgb(186, 58, 46), MUSTARD, MUSTARD)
            mouth(car, -.97, .44, -.50, .15)
            mouth(car, -.72, 1.05, .575, .13)
            hub(car, (-.86, .36, .62), (-1, .15, .1), .20, CHROME)
            hub(car, (-.60, 1.34, -.55), (-.6, .8, .1), .17, RUST)
            car.sheet([(-.90, .98, -1.02), (-.52, 1.20, -1.05), (-.40, 1.22, -.20), (-.82, 1.00, -.16)], mix(TEAL, RUST, .4), .02, 1)
            car.tube([(-.94, .18, .16), (-.97, .42, .28), (-.90, .78, .22), (-.60, .98, .05)], .030, STEEL, 6)
        else:
            # Kleinwagen auf der Seite: Dach zeigt nach +z, die Augen stehen uebereinander
            first = len(car.faces)
            husk(car, rgb(64, 150, 158), 5, .75, (1,), .10)
            press(car, first, lambda p: (-.93 - (p.z - 1.70) * .60, .825 + p.x * .74, .30 + (p.y - .62) * .78), .0)
            first = len(car.faces)
            husk(car, rgb(206, 196, 176), 9, .45, (), .14)
            press(car, first, lambda p: (-.84 - (p.z - 1.70) * .55, 1.16 + (p.y - .62) * .60, -.65 + p.x * .50), .4)
            tones = (rgb(64, 150, 158), rgb(64, 150, 158), rgb(206, 196, 176))
            car.tube([(-.965, .68, .06), (-.995, .76, .015), (-.995, .90, .015), (-.965, .98, .06)], .020, INK, 6)
            mouth(car, -.90, .96, -.65, .13)
            hub(car, (-.90, .42, -.55), (-1, .1, -.15), .22, rgb(150, 160, 160))
            car.torus((-.90, .42, -.55), (-1, .1, -.15), .27, .055, RUBBER, 14, 6)
            car.tube([(-.94, .20, .95), (-.90, .60, 1.04), (-.84, 1.10, 1.02), (-.50, 1.40, .96)], .030, CHROME, 6)
        for c, tone in zip(WRECK_EYES[name], tones):
            socket(car, c, mix(tone, RUST, .35))
        for points, _ in car.faces:
            for p in points:
                p.x, p.y, p.z = max(-1.04, min(HX, p.x)), max(LO, min(HI, p.y)), max(-HZ, min(HZ, p.z))
        done.append(car)
    return done


def wreck_eyes():
    """wreckEye: trueber Augapfel Radius .15, Iris nach +z. wreckLid: Oberlid als Kugelschale, dreht wie carLid um x."""
    m, n, r = Plain("wreckEye", 0.0), 10, .15
    on = lambda a, k: Vector((math.sin(math.radians(a)) * math.cos(TAU * k / n), math.sin(math.radians(a)) * math.sin(TAU * k / n), math.cos(math.radians(a)))) * r
    milk, vein = rgb(226, 220, 196), rgb(206, 168, 148)
    for a0, a1, tone in ((0, 24, rgb(52, 54, 66)), (24, 42, rgb(132, 150, 158)), (42, 52, rgb(84, 92, 104)), (52, 92, milk), (92, 138, vein), (138, 180, vein)):
        for k in range(n):
            quad = [on(a0, k), on(a0, k + 1), on(a1, k + 1), on(a1, k)]
            m.face(quad[1:] if a0 == 0 else quad[:3] if a1 == 180 else quad, mix(tone, vein, .6) if tone == milk and k % 3 == 1 else tone)
    d = Vector((-.040, .048, math.sqrt(r * r - .0016 - .002304))).normalized()
    u = d.cross(Vector((0, 1, 0))).normalized()
    m.face([d * (r + .003) + (u * math.cos(TAU * k / 5) + d.cross(u) * math.sin(TAU * k / 5)) * .022 for k in range(5)], WHITE)
    lid, wide = Plain("wreckLid", 0.0), 8
    shell_ = lambda q, t, p: Vector((q * math.cos(t), q * math.sin(t) * math.sin(p), q * math.sin(t) * math.cos(p)))
    for i in range(wide):
        t0, t1 = PI * i / wide, PI * (i + 1) / wide
        for j, (p0, p1) in enumerate(((0, 24), (24, 62), (62, 102), (102, 145))):
            p0, p1 = math.radians(p0), math.radians(p1)
            quad = [shell_(.164, t0, p0), shell_(.164, t1, p0), shell_(.164, t1, p1), shell_(.164, t0, p1)]
            lid.face(quad[1:] if i == 0 else quad[:3] if i == wide - 1 else quad, (rgb(92, 68, 62), rgb(134, 108, 92), rgb(146, 92, 62), rgb(134, 108, 92))[j])
        a, b = shell_(.166, t0, 0), shell_(.166, t1, 0)
        quad = [a, b, b * 1.06 + Vector((0, .014, 0)), a * 1.06 + Vector((0, .014, 0))]
        lid.face(quad[1:] if i == 0 else quad[:3] if i == wide - 1 else quad, INK)


# ================================================================ Benzinbrunnen

CANS, CAN_MOUTH, GUN_MOUTH = (62, 118, 242, 298), (2.05, 2.0), (1.7, 2.3)  # Winkel ab +x Richtung +z, (Radius, Hoehe)


def fuel_well():
    """Zapfsaeulen-Brunnen ohne Benzin (fuelPool): Becken wie fuel_fountain, Sockel Radius 1.5 bis y .9, Saeule bis 4.1, Kugellampe bis 4.9.
    Muendungen: vier Kanister bei CANS auf CAN_MOUTH, zwei Zapfpistolen bei 90 und 270 Grad auf GUN_MOUTH."""
    m, n = Plain("fuelWell", 0.0), LOW_POLY(32, 15)
    m.turned((0, 0, 0), [(0, 5.0, MARBLE), (.10, 5.0, GOLD), (.14, 4.94, MARBLE), (.30, 4.94, GOLD), (.40, 4.98, GOLD), (.40, 4.62, DEEPGOLD), (.20, 4.56, rgb(150, 84, 30))] if not FAR else [(0, 5.0, MARBLE), (.34, 4.96, GOLD), (.40, 4.62, DEEPGOLD), (.20, 4.56, DEEPGOLD)], n)
    m.turned((0, .20, 0), [(0, 4.56, rgb(150, 84, 30)), (0, 1.2, rgb(150, 84, 30))], n)
    for k in range(LOW_POLY(16, 0)):
        a = TAU * (k + .5) / 16
        e, u, h = Vector((math.cos(a), 0, math.sin(a))), Vector((-math.sin(a), 0, math.cos(a))) * .22, Vector((0, .05, 0))
        c = e * 4.975 + Vector((0, .22, 0))
        m.face([c - u - h, c + u - h, c + u + h, c - u + h], HOT)
    q = LOW_POLY(20, 9)
    m.turned((0, .20, 0), [(0, 1.5, GOLD), (.14, 1.5, WINE), (.50, 1.38, GOLD), (.58, 1.46, MARBLE), (.66, 1.46, GOLD), (.70, 1.36, MARBLE), (.70, 0, MARBLE)] if not FAR else [(0, 1.5, WINE), (.55, 1.42, GOLD), (.70, 1.42, MARBLE), (.70, 0, MARBLE)], q)
    # Saeule 1.5 x 1.0 mit abgeschraegten Ecken, Taille und Uhrenkopf
    plan = lambda a, b, c=.16: [(-a + c, -b), (a - c, -b), (a, -b + c), (a, b - c), (a - c, b), (-a + c, b), (-a, b - c), (-a, -b + c)]
    levels = [(.90, .75, .50, GOLD), (1.04, .75, .50, CARPET), (1.10, .66, .43, CARPET), (2.45, .58, .38, GOLD), (2.56, .66, .44, GOLD), (2.64, .66, .44, CREAM), (3.68, .66, .44, GOLD), (3.80, .74, .50, GOLD), (3.90, .74, .50, GOLD), (4.00, .44, .34, GOLD), (4.10, .22, .22, GOLD)]
    if FAR:
        levels = [levels[i] for i in (1, 3, 5, 6, 8, 10)]
    for (y0, a0, b0, tone), (y1, a1, b1, _) in zip(levels, levels[1:]):
        p, r = plan(a0, b0), plan(a1, b1)
        for k in range(8):
            j = (k + 1) % 8
            m.face([(p[k][0], y0, p[k][1]), (p[j][0], y0, p[j][1]), (r[j][0], y1, r[j][1]), (r[k][0], y1, r[k][1])], mix(tone, INK, .10) if k % 2 and tone in (CARPET, CREAM) else tone)
    m.face([(x, 4.10, z) for x, z in plan(.22, .22, .06)], GOLD)
    # Zifferblaetter vorne und hinten, schmale Schilder seitlich
    for s in SIDES:
        if FAR:
            m.face([(.45 * math.cos(TAU * k / 8), 3.16 + .45 * math.sin(TAU * k / 8), s * .50) for k in range(8)], WHITE)
            continue
        m.lathe((0, 3.16, s * .44), (0, 0, s), [(0, .47, GOLD), (.07, .47, GOLD), (.07, .39, WHITE), (.05, 0, WHITE)], 20)
        for k in range(12):
            t = TAU * k / 12
            e, w = Vector((math.sin(t), math.cos(t), 0)), Vector((math.cos(t), -math.sin(t), 0)) * (.018 if k % 3 else .030)
            c = Vector((0, 3.16, s * .535))
            m.face([c + e * .29 - w, c + e * .29 + w, c + e * .36 + w, c + e * .36 - w], INK)
        c, e = Vector((0, 3.16, s * .550)), Vector((math.sin(.9), math.cos(.9), 0))
        w = Vector((e.y, -e.x, 0)) * .035
        m.face([c - w, c + w, c + e * .32], CARPET)
        m.ball(c, .055, GOLD, 7, 4)
        city_emblem(m, (0, 1.72, s * .435), (1, 0, 0), (0, 1, -s * .03), .28, 3, HOT)
        m.face([(-.30, 2.70, s * .472), (.30, 2.70, s * .472), (.30, 2.58, s * .472), (-.30, 2.58, s * .472)], HOT)
        for y in (2.92, 3.40):  # Ladeneinsatz an der Seite
            m.face([(s * .692, y - .16, -.24), (s * .692, y - .16, .24), (s * .692, y + .16, .24), (s * .692, y + .16, -.24)], NIGHT)
            for k in range(3):
                m.face([(s * .722, y - .10, -.19 + .135 * k), (s * .722, y - .10, -.09 + .135 * k), (s * .722, y + .10, -.09 + .135 * k), (s * .722, y + .10, -.19 + .135 * k)], AMBER)
    # Kugellampe, unten Goldkragen, aussen ein Tropfen
    if not FAR:
        m.turned((0, 4.10, 0), [(0, .24, GOLD), (.06, .15, GOLD), (.10, .22, GOLD)], 12)
    m.ball((0, 4.545, 0), .355, lambda d: HOT if abs(d.y) > .2 else AMBER, LOW_POLY(14, 7), LOW_POLY(9, 4))
    # Kanister: nach aussen gekippt, die Muendung genau auf CAN_MOUTH
    red, deep = rgb(214, 30, 34), rgb(160, 20, 30)
    for turn in CANS:
        a = math.radians(turn)
        out, side = Vector((math.cos(a), 0, math.sin(a))), Vector((-math.sin(a), 0, math.cos(a)))
        mouth = out * CAN_MOUTH[0] + Vector((0, CAN_MOUTH[1], 0))
        d = (out * .80 + Vector((0, -.60, 0))).normalized()  # Ausgussrichtung
        up = side.cross(d).normalized()
        up = up if up.y > 0 else -up
        at = lambda p, q, s: mouth + d * p + up * q + side * s  # p laengs, q hoch, s quer
        # Koerper: Kante zum Ausguss abgeschraegt
        face = [(-.20, -.06), (-.20, .16), (-.34, .44), (-1.02, .44), (-1.02, -.24), (-.34, -.24)]
        for s in SIDES:
            m.face([at(p, v, s * .18) for p, v in face], red)
            if not FAR:
                m.face([at(p, v, s * .21) for p, v in ((-.42, -.14), (-.48, -.14), (-.94, .30), (-.94, .36), (-.88, .36), (-.42, -.08))], deep)
                m.face([at(p, v, s * .21) for p, v in ((-.94, -.14), (-.88, -.14), (-.42, .30), (-.42, .36), (-.48, .36), (-.94, -.08))], deep)
        for k in range(6):
            (p, v), (p1, v1) = face[k], face[(k + 1) % 6]
            m.face([at(p, v, -.18), at(p, v, .18), at(p1, v1, .18), at(p1, v1, -.18)], deep if k % 2 else red)
        if FAR:
            m.tube([at(-.24, 0, 0), mouth], .08, GOLD, 3)
            continue
        m.lathe(at(-.22, 0, 0), d, [(0, .10, GOLD), (.06, .10, GOLD), (.08, .075, GOLD), (.22, .070, GOLD), (.22, .055, INK), (.15, 0, FUEL)], 9)
        m.tube([at(-.44, .43, 0), at(-.48, .55, 0), at(-.88, .55, 0), at(-.92, .43, 0)], .028, GOLD, 5)
        # Goldarm zur Saeule
        foot = Vector((math.copysign(.52, out.x), 2.22, math.copysign(.36, out.z)))
        m.tube([foot, at(-.80, -.22, 0)], .050, GOLD, LOW_POLY(6, 3))
    # Zapfpistolen, schraeg nach oben, Schlauch aus der Saeule
    for s in SIDES:
        tip = Vector((0, GUN_MOUTH[1], s * GUN_MOUTH[0]))
        d = Vector((0, .88, s * .475))  # steil, wie fuelSpurt startet
        q, foot = 9, tip - d * .80
        if FAR:
            m.tube([foot, tip - d * .42, tip], [.11, .08, .05], GOLD, 4)
            m.tube([foot, Vector((0, 1.9, s * .36))], .06, CARPET, 3)
            continue
        m.tube([foot, tip - d * .44], [.115, .100], GOLD, q)
        m.lathe(tip - d * .46, d, [(0, .10, HOT), (.02, .125, HOT), (.07, .125, GOLD), (.08, .06, GOLD)], q)
        m.tube([tip - d * .42, tip - d * .20, tip], [.062, .056, .050], GOLD, q)
        m.tube([tip - d * .72, foot + Vector((0, -.02, -s * .26))], [.080, .066], CARPET, q)
        m.tube([tip - d * .52 + Vector((0, 0, -s * .06)), foot + Vector((0, .20, -s * .30)), foot + Vector((0, .02, -s * .24))], .022, GOLD, 5)  # Buegel
        m.tube([foot + Vector((0, 0, -s * .22)), Vector((s * .06, 1.16, s * .98)), Vector((s * .22, .99, s * .84)), Vector((s * .34, 1.10, s * .62)), Vector((s * .34, 1.42, s * .38))], .060, INK, LOW_POLY(8, 4))
        m.tube([Vector((0, 2.20, s * .36)), tip - d * .56], .050, GOLD, LOW_POLY(6, 3))


def amber(t, seed=0.0):
    """Benzin: bernsteinfarben, t von dunkel nach hell."""
    return mix(rgb(206, 104, 14), rgb(255, 196, 72), min(1, max(0, t)))


def fuel_pool():
    """Spiegel Radius 4.56 auf y .26 (Wellen +-.012), innen frei bis zum Sockel."""
    m, n = Plain("fuelPool", 0.0), 30
    rows = [(4.56, 0, .30), (3.75, .012, .95), (3.0, -.012, .25), (2.3, .012, .90), (1.37, -.006, .35)]
    at = lambda k, r, y: (r * math.cos(TAU * k / n), .26 + y, r * math.sin(TAU * k / n))
    for (r0, y0, a), (r1, y1, b) in zip(rows, rows[1:]):
        for k in range(n):
            w = lambda i, v: amber(v + .18 * math.sin(TAU * 5 * i / n + r0))
            m.face([at(k, r0, y0), at(k + 1, r0, y0), at(k + 1, r1, y1), at(k, r1, y1)], [w(k, a), w(k + 1, a), w(k + 1, b), w(k, b)])


def stream(name, path, radius, steps, seg):
    """Zaeher Strahl entlang path(t) -> (y, z), mit Wuelsten und hellen Adern."""
    m = Plain(name, 0.0)
    spots = [Vector((0, *path(k / steps))) for k in range(steps + 1)]
    rows = []
    for k, c in enumerate(spots):
        t = (spots[min(k + 1, steps)] - spots[max(k - 1, 0)]).normalized()
        u, w = Vector((1, 0, 0)), t.cross(Vector((1, 0, 0))).normalized()
        r = radius(k / steps)
        rows.append([c + (u * math.cos(TAU * i / seg) + w * math.sin(TAU * i / seg)) * r * (1 + .10 * math.sin(2 * TAU * i / seg + k * 1.3)) for i in range(seg)])
    tone = lambda k, i: amber(.55 + .45 * math.sin(k * 1.25 + 1.6 * math.sin(TAU * i / seg)))
    for k in range(steps):
        for i in range(seg):
            j = (i + 1) % seg
            m.face([rows[k][i], rows[k][j], rows[k + 1][j], rows[k + 1][i]], [tone(k, i), tone(k, j), tone(k + 1, j), tone(k + 1, i)])


def fuel_streams():
    """fuelArc: Ursprung Kanistermuendung, Ende (0, -1.74, 1.0). fuelSpurt: Scheitel .5 ueber dem Ursprung, Ende (0, -2.1, 1.5)."""
    bulge = lambda t, a, b, w: (a + (b - a) * t) * (1 + .16 * math.sin(w * t + .4))
    # Kanister: Start schraeg nach unten wie der Ausguss (Steigung -.75), z = t, y = -.75 t - .99 t^2
    stream("fuelArc", lambda t: (-.75 * t - .99 * t * t, t), lambda t: bulge(t, .07, .115, 17), 13, 8)
    # Pistole: y = .5 - 2.6 (q - q0)^2 mit Scheitel bei z = .4575
    top = 1.5 * math.sqrt(.5) / (math.sqrt(.5) + math.sqrt(2.6))
    stream("fuelSpurt", lambda t: (.5 * (1 - ((1.5 * t - top) / top) ** 2), 1.5 * t), lambda t: bulge(t, .045, .11, 19), 16, 8)


def fuel_drops():
    m = Plain("fuelDrop", 0.0)  # Tropfen .12 hoch, Ursprung Mitte
    rows = [(-.050, 0, .5), (-.038, .030, .3), (-.008, .040, .8), (.030, .020, 1), (.070, 0, 1)]
    for (y0, r0, a), (y1, r1, _) in zip(rows, rows[1:]):
        for k in range(6):
            at = lambda i, y, r: (r * math.cos(TAU * i / 6), y, r * math.sin(TAU * i / 6))
            m.face([at(k, y0, r0), at(k + 1, y0, r0), at(k + 1, y1, r1), at(k, y1, r1)], amber(a + .2 * (k % 2)))
    m = Plain("fuelRing", 0.0)  # Wellenring Radius 1
    for (r0, y0, a), (r1, y1, b) in zip(((1.0, 0, .5), (.93, .018, 1)), ((.93, .018, 1), (.84, 0, .45))):
        for k in range(16):
            at = lambda i, r, y: (r * math.cos(TAU * i / 16), y, r * math.sin(TAU * i / 16))
            m.face([at(k, r0, y0), at(k + 1, r0, y0), at(k + 1, r1, y1), at(k, r1, y1)], [amber(a), amber(a), amber(b), amber(b)])
    m, n = Plain("fuelPuddle", 0.0), 15  # Pfuetze 1.6 x 1.1, schillernder Rand, Oberkante y .012
    edge = lambda k: 1 + .07 * math.sin(3 * TAU * k / n + .8) + .05 * math.sin(5 * TAU * k / n)
    wide = [max(abs(edge(k) * f(TAU * k / n)) for k in range(n)) for f in (math.cos, math.sin)]
    at = lambda k, r, y: (.80 / wide[0] * r * edge(k) * math.cos(TAU * k / n), y, .55 / wide[1] * r * edge(k) * math.sin(TAU * k / n))
    bands = [(1.0, 0, (rgb(112, 92, 226), rgb(84, 150, 240))), (.88, .008, (rgb(240, 84, 150), rgb(90, 214, 170))), (.72, .012, (rgb(255, 232, 110), rgb(255, 206, 90))), (0, .012, (amber(.45), amber(.45)))]
    for (r0, y0, a), (r1, y1, b) in zip(bands, bands[1:]):
        for k in range(n):
            w = lambda c, i: mix(c[0], c[1], .5 + .5 * math.sin(3 * TAU * i / n))
            m.face([at(k, r0, y0), at(k + 1, r0, y0), at(k + 1, r1, y1), at(k, r1, y1)], [w(a, k), w(a, k + 1), w(b, k + 1), w(b, k)])


# ================================================================ Bau und Export

SOLID = (host_cloth, car_lash, far_eyes, hats, pump_parts, photo_cam, view_scope, esp_tray, ball_goal, play_ball, ball_board, lock_belt, lock_leaf, lock_piston, wreck_eyes, fuel_pool, fuel_streams, fuel_drops)
HOUSES = (lux_station, photo_stand, view_deck, esp_bar, hat_shop, kid_ride, kid_ride_top, ball_field, lock_house, lock_crate, fuel_well)
# Hoechstzahl Dreiecke der Wagen und Wracks, nah und fern
LIMITS = {"ladyBelle": (9000, 1500), "ladyMini": (8000, 1300), "kidBug": (3000, 480), "kidVan": (3000, 480), "kidRace": (3000, 480), "hostCar": (5500, 900), "lockWreckA": (2600, 420), "lockWreckB": (2600, 420), "hostArm": (500, 0)}


def triangles(obj):
    obj.data.calc_loop_triangles()
    return len(obj.data.loop_triangles)


def reduced(obj, most, name):
    """Kopie mit hoechstens most Dreiecken unter neuem Namen."""
    thin = thinned(obj, min(1, most * .985 / triangles(obj)))
    thin.name = name
    return thin


def clamped(obj):
    """Wendet das Reduzieren an und holt ausgerissene Ecken in den Container zurueck."""
    mesh = bpy.data.meshes.new_from_object(obj.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    obj.modifiers.clear()
    obj.data = mesh
    for v in mesh.vertices:
        v.co.x, v.co.y, v.co.z = max(-1.03, min(.98, v.co.x)), max(-1.12, min(1.12, v.co.y)), max(.08, min(1.5, v.co.z))
    return obj


def checked(obj):
    """Grenze einhalten: Was zu fein ist, wird leicht reduziert."""
    most = LIMITS[obj.name.rstrip("~")][obj.name[-1] == "~"]
    if triangles(obj) <= most:
        return obj
    name = obj.name
    obj.name = name + "Raw"
    print("%s: %d Dreiecke, auf %d reduziert" % (name, triangles(obj), most))
    thin = reduced(obj, most, name)
    bpy.data.objects.remove(obj)
    return thin


if __name__ == "__main__":
    import struct

    HERE = HOME
    with open(os.path.join(HOME, "build_far_models.py"), encoding="utf-8") as far:
        exec(compile(far.read().split("models = read(")[0], "build_far_models.py", "exec"))
    built = [checked(host_arm().build())]
    for make in (lady_belle, lady_mini, kid_bug, kid_van, kid_race, host_car):
        for FAR in (False, True):
            built.append(checked(make().build()))
    FAR = False
    for car in lock_wrecks():
        obj = checked(car.build())
        built += [obj, clamped(reduced(obj, LIMITS[obj.name][1], obj.name + "~"))]
    del models[:]
    for make in SOLID + HOUSES:
        make()
    FAR = True
    for make in HOUSES:
        make()
    built += [m.build() for m in models]
    args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    target = args[0] if args else os.path.join(HOME, "..", "Unity", "Assets", "Resources", "CityFunModels.bytes")
    lumen.save(target, built)
    print("Auspuff:", PIPES)
