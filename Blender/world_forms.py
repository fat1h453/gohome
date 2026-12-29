"""Formenbaukasten der Karte, benutzt von build_world.py. Baut auf hero_forms.py auf, damit Welt, Figur und Roboter
dieselbe Formensprache haben: gepolsterte Rundungen, Kupfer, Messing, Emaille und warme Bullaugen.

Masse in Spielkoordinaten (x rechts, y oben, z vorne, Meter), Farben 0-255. FAR baut die Fernmodelle ("~"): gleiche
Umrisse mit grober Teilung und ohne Kleinteile. Farben mit R und G ueber 185 bei wenig Blau oder helles Tuerkis
leuchten nachts (shine in Island.shader), alles andere bleibt darunter.
"""
import math
import random
from math import cos, pi, sin, tau

import hero_forms as hf
from hero_forms import Mo, V, smooth, noise
from mathutils import Matrix, Vector

NAVY, NAVY2 = (32, 54, 86), (50, 88, 118)
TEAL, TEAL2 = (42, 106, 124), (78, 156, 160)
COPPER, COPPER2 = (188, 108, 62), (120, 66, 46)
BRASS, CREAM = (206, 152, 70), (226, 214, 188)
RED, DARK = (190, 78, 52), (30, 33, 44)
GLOW, AMBER, HOT = (112, 255, 240), (255, 226, 132), (255, 238, 92)
BARK, BARK2 = (74, 50, 52), (118, 82, 70)
SNOW, SNOW2 = (232, 241, 252), (164, 196, 230)
STEEL, STEEL2 = (150, 170, 182), (86, 102, 120)

BROAD = [(.28, .42), (.72, .40)]
OAK = [(.18, .20), (.30, .50), (.46, .24), (.66, .44), (.78, .18)]
SLIM = [(.30, .20), (.68, .17)]
FAR = False


def mix(a, b, t):
    t = max(0, min(1, t))
    return tuple(x + (y - x) * t for x, y in zip(a, b))


def dim(c, k):
    return tuple(max(0, min(255, x * k)) for x in c)


def polar(w, r, y=0.0):
    return Vector((r * sin(w), y, r * cos(w)))


def shade(lo, hi, y0, y1, grain=.35, f=1.6, seed=0):
    """Farbverlauf nach Hoehe mit fleckigem Rauschen, als Farbfunktion fuer Mo."""

    def paint(*a):
        p = V(a[-1])
        return mix(lo, hi, (p.y - y0) / (y1 - y0) + grain * noise.noise(p * f + V((seed * 7.1, seed * 3.3, 0))))

    return paint


class W(Mo):
    def __init__(s, name, seed=1):
        super().__init__(name + ("~" if FAR else ""))
        s.r = random.Random(seed)

    # Fernmodelle: dieselben Aufrufe mit wenigen Flaechen, Kleinteile entfallen
    def ell(s, c, r, col, n=24, k=14, e=1, rot=None):
        if not FAR: return super().ell(c, r, col, n, k, e, rot)
        if max(r) < .06: return
        c, n = V(c), 6
        s.loft([[tuple(c + Vector((r[0] * q * sin(tau * i / n), r[1] * h, r[2] * q * cos(tau * i / n)))) for i in range(n)] for q, h in ((.35, -.96), (.95, -.35), (.95, .35), (.35, .96))], col)

    def tube(s, path, r, col, n=10, flat=1, up=(0, 1, 0), caps=(1, 1), closed=False):
        if not FAR: return super().tube(path, r, col, n, flat, up, caps, closed)
        path = list(path)
        thick = max(r(0), r(.5)) if callable(r) else r
        if thick < .012: return
        keep = 9 if closed else 4
        if len(path) > keep: path = [path[round(i * (len(path) - (0 if closed else 1)) / (keep if closed else keep - 1))] for i in range(keep)]
        at, sides, N = (lambda t: r(t)) if callable(r) else (lambda t: r), 5 if thick > .15 else 3, len(path)
        P, rings = [V(p) for p in path], []
        for i, p in enumerate(P):
            d = ((P[(i + 1) % N] - P[i - 1]) if closed else P[min(N - 1, i + 1)] - P[max(0, i - 1)]).normalized()
            u = d.cross(Vector((0, 1, 0)) if abs(d.y) < .9 else Vector((1, 0, 0))).normalized()
            rings.append([tuple(p + (u * cos(tau * k / sides) + d.cross(u) * sin(tau * k / sides)) * at(i / max(1, N - 1))) for k in range(sides)])
        s.loft(rings + (rings[:1] if closed else []), col, (0, 0) if closed else (1, 1))

    def lathe(s, c, axis, prof, col, n=32, round_=0):
        if not FAR: return super().lathe(c, axis, prof, col, n, round_)
        if max(r for _, r in prof) < .035: return
        pick = sorted({0, len(prof) - 1, max(range(len(prof)), key=lambda i: prof[i][1])} | {round(i * (len(prof) - 1) / 4) for i in range(5)})
        n = 10 if max(r for _, r in prof) > .5 else 7
        ax = V(axis).normalized()
        u = ax.cross(Vector((0, 1, 0)) if abs(ax.y) < .8 else Vector((1, 0, 0))).normalized()
        w, c = ax.cross(u), V(c)
        s.loft([[tuple(c + ax * prof[j][0] + (u * cos(tau * i / n) + w * sin(tau * i / n)) * max(prof[j][1], .0004)) for i in range(n)] for j in pick], (lambda j, i, p: col(pick[j], i, p)) if callable(col) else col)

    def torus(s, c, axis, R, r, col, n=40, k=10, sq=1):
        if not FAR: return super().torus(c, axis, R, r, col, n, k, sq)
        if r < .03: return
        ax = V(axis).normalized()
        u = ax.cross(Vector((0, 1, 0)) if abs(ax.y) < .8 else Vector((1, 0, 0))).normalized()
        w, c = ax.cross(u), V(c)
        s.loft([[tuple(c + (u * cos(tau * i / 10) + w * sin(tau * i / 10)) * (R + a) + ax * b) for a, b in ((-r * .4, r), (r, 0), (-r * .4, -r))] for i in range(11)], col, (0, 0))

    def rbox(s, c, size, rad, col, q=4, M=None):
        if not FAR: return super().rbox(c, size, rad, col, q, M)
        h = [(x - rad * .4) / 2 for x in size]
        s.loft([[tuple(V(c) + ((M @ Vector((x * h[0], y * h[1], z * h[2]))) if M else Vector((x * h[0], y * h[1], z * h[2])))) for x, z in ((1, 1), (1, -1), (-1, -1), (-1, 1))] for y in (-1, 1)], col)

    def face(s, points, col):
        s.add([tuple(p) for p in points], [tuple(range(len(points)))], col)

    def leaf(s, root, d, side, length, width, col, shape=BROAD, fold=.16, bend=0.0):
        """Gefaltetes Blatt mit rundem Umriss, zwei Haelften in leicht verschiedenen Toenen."""
        root, d, side = V(root), V(d).normalized(), V(side).normalized()
        n = d.cross(side)
        n = n if n.y >= 0 else -n
        at = lambda u, v: root + d * (length * u) + side * (width * v) + n * (abs(v) * width * fold) - Vector((0, bend * u * u * length, 0))
        for q, k in ((1, 1.05), (-1, .88)):
            s.face([at(0, 0)] + [at(u, v * q) for u, v in shape] + [at(1, 0)], dim(col, k))

    def spray(s, root, w, rise, length, width, col, parts=3, droop=.6, tip=None):
        """Langes gebogenes Blatt aus mehreren Stuecken, zur Spitze hin schmal."""
        parts = max(2, parts - 1) if FAR else parts
        root, out, side = V(root), polar(w, 1), Vector((cos(w), 0, -sin(w)))
        spine = [root + out * (length * t * cos(rise * (1 - .4 * t))) + Vector((0, length * (sin(rise) * t - droop * t * t), 0)) for t in (k / parts for k in range(parts + 1))]
        e = [width * sin(pi * min(1, .16 + .84 * k / parts)) ** .8 for k in range(parts)] + [0]
        for q, dark in ((1, 1.06), (-1, .84)):
            vs, fs = [], []
            for p, x in zip(spine, e):
                vs += [tuple(p), tuple(p + side * (x * q) + Vector((0, .3 * x, 0)))]
            for k in range(parts):
                fs.append((2 * k, 2 * k + 2, 2 * k + 3, 2 * k + 1) if k < parts - 1 else (2 * k, 2 * k + 2, 2 * k + 1))
            s.add(vs, fs, lambda i, p: dim(mix(col, tip or col, i // 2 / parts), dark))

    def cushion(s, c, size, tones, leaves=60, length=.9, width=.75, shape=BROAD, low=-.5, core=.93, bend=.12):
        """Praller Laubballen: runder Kern, darauf Blaetter wie Schindeln. tones: (tief, mittel, hell)."""
        c, size, seed = V(c), V(size), s.r.random() * 50
        lumpy = lambda p: 1 + .10 * noise.noise(p * 1.9 + Vector((seed, 0, 0)))
        n, k = (6, 4) if FAR else (10, 6)
        rings = []
        for j in range(k + 1):
            a = -pi / 2 * .97 + pi * .97 * j / k
            rings.append([tuple(c + Vector([v * z for v, z in zip(q, size)]) * (core if not FAR else 1.06) * lumpy(q)) for q in (Vector((cos(a) * sin(tau * i / n + j * .3), sin(a), cos(a) * cos(tau * i / n + j * .3))) for i in range(n))])
        dark, mid, light = tones
        s.loft(rings, lambda j, i, p: mix(dark, mix(mid, light, .35) if FAR else mid, (p[1] - c.y) / size.y * .55 + .45 + .3 * noise.noise(V(p) * 1.7)))
        for i in range(0 if FAR and leaves < 40 else leaves):
            y = .97 + (low - .97) * (i + .5) / leaves
            w, r = i * 2.39996 + seed, math.sqrt(1 - y * y)
            p = Vector((r * sin(w), y, r * cos(w)))
            tone, turn, scale = s.r.random(), s.r.uniform(-.35, .35), s.r.uniform(.85, 1.2)
            if FAR and i % 5:
                continue
            nrm = Vector([a / b for a, b in zip(p, size)]).normalized()
            away = polar(w + turn, 1)
            away = (away - nrm * away.dot(nrm)).normalized()
            d = (away + nrm * .34 - Vector((0, .15, 0))).normalized()
            light_ = .52 + .5 * y + (tone - .5) * .55
            col = mix(dark, mid, light_ * 2) if light_ < .5 else mix(mid, light, light_ * 2 - 1)
            root = c + Vector([a * b for a, b in zip(p, size)]) * .93 * lumpy(p) - d * (length * .3)
            s.leaf(root, d, nrm.cross(d), length * scale * (1.7 if FAR else 1), width * scale * (1.7 if FAR else 1), col, BROAD if FAR else shape, .2, bend)

    def stone(s, c, size, lo, hi, seed=0, rough=.16, n=14, k=9, square=.8, floor=None, top=None, spin=0):
        """Rund geschliffener Stein. top: Hoehe, auf der die Oberseite abflacht."""
        c = V(c)
        n, k = max(6, n // 2) if FAR else n, max(4, k // 2) if FAR else k
        P = lambda v: math.copysign(abs(v) ** square, v)
        rings = []
        for j in range(k + 1):
            a = -pi / 2 * .96 + pi * .96 * j / k
            ring = []
            for i in range(n):
                w = tau * (i + .5 * (j % 2)) / n
                q = Vector((P(cos(a)) * P(sin(w)), P(sin(a)), P(cos(a)) * P(cos(w))))
                q *= 1 + rough * noise.noise(q * 1.3 + Vector((seed * 5.7, seed, 0))) * 1.6
                p = c + Matrix.Rotation(spin, 3, 'Y') @ Vector((q.x * size[0], q.y * size[1], q.z * size[2]))
                if floor is not None: p.y = max(floor, p.y)
                if top is not None and p.y > top: p.y = top + (p.y - top) * .12
                ring.append(tuple(p))
            rings.append(ring)
        s.loft(rings, shade(lo, hi, c.y - size[1], c.y + size[1], .5, 1.8, seed))

    def trunk(s, path, radii, col, sides=14, ribs=5, depth=.08, grain=1.0, caps=(0, 0)):
        """Stamm mit weichen Laengsrippen, nach oben auslaufend."""
        sides = 6 if FAR else sides
        path = [V(p) for p in path]
        rings = []
        for k, (p, r) in enumerate(zip(path, radii)):
            fade = 1 - k / len(path)
            rings.append([tuple(p + polar(tau * i / sides + k * .09, r * (1 + depth * fade * cos(ribs * tau * i / sides) + .03 * grain * noise.noise(Vector((i * 2.1, k * 1.3, r)))))) for i in range(sides)])
        s.loft(rings, col, caps)

    def limb(s, points, r0, r1, col, n=9):
        path = smooth(points, 2 if FAR else 3)
        s.tube(path, lambda t: r0 + (r1 - r0) * t, col, n if not FAR else 5)

    def band(s, c, r, h, col=COPPER, lens=None, turn=0.0, bolts=6):
        """Metallmanschette mit Wulstkanten, auf Wunsch mit Bullauge."""
        c = V(c)
        s.lathe(c, (0, 1, 0), [(-h / 2, r * .97), (-h / 2, r * 1.06), (-h * .3, r * 1.08), (-h * .22, r * 1.01), (h * .22, r * 1.01), (h * .3, r * 1.08), (h / 2, r * 1.06), (h / 2, r * .97)], col, 20)
        if FAR: return
        for i in range(bolts):
            s.ell(c + polar(turn + (i + .5) * tau / bolts, r * 1.02), (.035, .035, .035), dim(BRASS, 1.1), 9, 7)
        if lens: s.port(c + polar(turn, r * 1.0), polar(turn, 1), .16, lens)

    def port(s, c, n, r, glass=HOT, rim=BRASS, deep=.06):
        """Bullauge: Wulstring, gewoelbtes Glas."""
        c, n = V(c), V(n).normalized()
        s.torus(c + n * deep * .5, n, r, r * .2, rim, 22, 8)
        s.lathe(c, n, [(-.02, r * 1.02), (deep * .55, r * .95), (deep * .9, r * .6), (deep, .001)], glass, 18)

    def lantern(s, c, r, glass=AMBER, metal=BRASS):
        """Runde Laterne mit Haube, Boden und Streben, haengt an c."""
        c = V(c)
        s.ell(c - Vector((0, r * 1.25, 0)), (r * .82, r * .95, r * .82), glass, 14, 10)
        s.lathe(c, (0, -1, 0), [(0, r * .15), (r * .2, r * .3), (r * .42, r * .95), (r * .55, r * .9)], metal, 14)
        if FAR: return
        s.lathe(c, (0, -1, 0), [(r * 1.95, r * .72), (r * 2.12, r * .66), (r * 2.32, r * .2)], metal, 14)
        for i in range(4):
            s.tube([c + polar(i * tau / 4, r * q, -r * y) for q, y in ((.86, .5), (.98, 1.2), (.68, 2.0))], r * .07, metal, 6)

    def strand(s, top, drop, col, leafcol, count=4, bead=None, seed=0):
        """Haengeranke mit runden Blaettchen und Leuchtperle."""
        top = V(top)
        end = top + polar(seed * 2.1, .1, -drop)
        path = [top, (top + end) / 2 + polar(seed * 2.1, -.08), end]
        if FAR:
            s.tube(path, .035, leafcol, 5)
        else:
            s.tube(smooth(path, 3), .02, col, 6)
            for i in range(count):
                p = top.lerp(end, (i + .7) / (count + .3))
                s.leaf(p, polar(i * 2.4 + seed, .7, -.7), polar(i * 2.4 + seed + 1.57, 1), .26, .24, mix(col, leafcol, .4 + .2 * (i % 4)))
        if bead: s.ell(end, (.085, .12, .085), bead, 9, 8)

    def grass(s, c, count, reach, h, lo, hi, width=.035):
        c = V(c)
        for i in range(count):
            w, r = s.r.uniform(0, tau), reach * math.sqrt(s.r.random())
            p, tall, t = c + polar(w, r), h * s.r.uniform(.6, 1.1), s.r.uniform(0, tau)
            side, lean = polar(t + 1.57, width), polar(t, tall * s.r.uniform(.15, .5))
            mid, tip = p + lean * .35 + Vector((0, tall * .6, 0)), p + lean + Vector((0, tall, 0))
            s.add([tuple(p - side), tuple(p + side), tuple(mid + side * .75), tuple(tip), tuple(mid - side * .75)], [(0, 1, 2, 4), (4, 2, 3)], lambda i, q: mix(lo, hi, (0, 0, .55, 1, .55)[i]))
