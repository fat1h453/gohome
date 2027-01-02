"""Baut die Riesenarena und schreibt Unity/Assets/Resources/ArenaWorld.bytes.

blender --factory-startup -noaudio --python-exit-code 3 --python Blender/build_arena_world.py [-- ausgabe.bytes]

Mit Fenster zeigt das Skript die fertige Arena kurz an und schliesst Blender wieder, mit --background laeuft es still.

Alle Lagen kommen aus Unity/Assets/Resources/ArenaTrack.txt (Tools/arena_track.py), derselben Datei, aus der das Spiel Banden,
Besucher und Masten ableitet. Hier stehen nur Querschnitte. Achsen wie im Spiel: x rechts, y oben, z vorne, Ursprung aller
grossen Teile ist die Mitte der Barriere am Boden, die Arena liegt ganz bei x < 0. Fernmodelle tragen ein "~" am Namen.
"""
import math
import os
import random
import struct
import sys
from math import cos, exp, pi, sin, tau

import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.geometry import delaunay_2d_cdt

HERE = os.path.dirname(os.path.abspath(__file__))
RESOURCES = os.path.join(HERE, "..", "Unity", "Assets", "Resources")
sys.path[:0] = [HERE, os.path.join(HERE, "..", "Tools")]
sys.dont_write_bytecode = True
import hero_forms  # noqa: E402
import lumen  # noqa: E402
from arena_track import Course  # noqa: E402
from hero_forms import Mo, cr, mx  # noqa: E402

hero_forms.Q = 1  # Teilungen gelten hier genau wie angegeben

# ---------------------------------------------------------------- Streckenplan
PLAN = {}
with open(os.path.join(RESOURCES, "ArenaTrack.txt")) as plan:
    for line in plan:
        part = line.split()
        if part and part[0] != "#":
            PLAN.setdefault(part[0], []).append([float(v) for v in part[1:]])
C = Course([tuple(p) for p in PLAN["point"]])
HALF, FRONT = PLAN["half"][0][0], PLAN["front"][0][0]
LANE_END, LANE = PLAN["lane"][0]
DEEP, FIRST, RISE = PLAN["rows"][0]
STANDS = [(a, b, int(s), int(n)) for a, b, s, n in PLAN["stand"]]
SECTORS = PLAN["sector"]
POINTS = np.array(C.at)

# ---------------------------------------------------------------- Farben
INK, GOLD, CREAM = (32, 48, 74), (255, 187, 57), (255, 243, 207)
RUBBER, STEEL, MARBLE = (24, 30, 46), (150, 170, 182), (240, 230, 210)
GLOW, LAMP = (112, 255, 240), (255, 238, 92)  # leuchten nachts, siehe shine in Island.shader
NIGHT, WINE, RED = (38, 58, 104), (150, 40, 72), (222, 66, 82)
DEEPGOLD, AMBER, MINT = (199, 133, 51), (255, 226, 120), (70, 245, 200)
TAR, SOOT, LINE = (70, 76, 102), (34, 38, 56), (236, 232, 222)
LAWN, LAWN2, EARTH = (74, 142, 92), (92, 162, 100), (150, 132, 106)
LEAF, LEAF2, CYPRESS, BARK = (58, 132, 84), (112, 172, 84), (34, 98, 78), (112, 78, 62)
WATER, DEEPWATER = (86, 176, 200), (34, 104, 146)
SHADE = (14, 20, 36)
GROUND, FLOOR = .02, .03  # Wiese, Belag


def dim(c, k):
    return mx(c, SHADE, k)


def smooth(t):
    t = max(0.0, min(1.0, t))
    return t * t * (3 - 2 * t)


def lerp(a, b, t):
    return a + (b - a) * t


class Ar(Mo):
    """Mo mit Flaechen aus Punktreihen. bands gibt jedem Streifen eine eigene, harte Farbe."""

    def sheet(s, rows, col):
        s.loft(rows, col, (0, 0), False)

    def bands(s, rows, tones):
        for i, tone in enumerate(tones):
            if tone is not None:
                s.sheet([[r[i], r[i + 1]] for r in rows], tone)

    def poly(s, pts, col):
        s.add(pts, [tuple(range(len(pts)))], (lambda i, p: col[i]) if isinstance(col, list) else col)

    def turn(s, c, prof, n, tones, squash=1.0):
        """Drehkoerper um die Hochachse, prof = [(Radius, Hoehe)], je Streifen eine Farbe oder f(k) fuer Karos."""
        ring = lambda r, y: [(c[0] + r * cos(tau * i / n), c[1] + y, c[2] + r * squash * sin(tau * i / n)) for i in range(n + 1)]
        for (r0, y0), (r1, y1), tone in zip(prof, prof[1:], tones):
            if tone is None:
                continue
            a, b = ring(r0, y0), ring(r1, y1)
            if callable(tone):
                for i in range(n):
                    s.poly([a[i], a[i + 1], b[i + 1], b[i]], tone(i))
            elif r1 < 1e-4:
                s.add(a[:-1] + [b[0]], [(i, (i + 1) % n, n) for i in range(n)], tone)
            elif r0 < 1e-4:
                s.add(b[:-1] + [a[0]], [(i, (i + 1) % n, n) for i in range(n)], tone)
            else:
                s.add(a[:-1] + b[:-1], [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)], tone)

    def count(s):
        return sum(len(f) - 2 for f in s.f)


def spot(way, off, y=0.0):
    x, z = C.spot(way, off)
    return (x, y, z)


def solve(f, a, b):
    """Nullstelle von f zwischen a und b."""
    for _ in range(60):
        m = (a + b) / 2
        a, b = (m, b) if f(a) * f(m) > 0 else (a, m)
    return (a + b) / 2


def field(x, z, seed=0.0):
    """Weiches Rauschen von -1 bis 1 fuer Farbverlaeufe."""
    return (sin(x * .071 + 1.7 * sin(z * .043 + seed)) + sin(z * .089 - 1.3 * sin(x * .037 - seed))) / 2


def racing_line():
    """Ideallinie: Querablage, bei der die Fahrt am wenigsten gekruemmt ist. Dort liegt der Gummiabrieb."""
    n = C.n
    d = np.roll(POINTS, -1, 0) - np.roll(POINTS, 1, 0)
    d /= np.linalg.norm(d, axis=1)[:, None]
    right = np.stack([d[:, 1], -d[:, 0]], 1)
    off = np.zeros(n)
    for gap in (12, 6, 3):
        for _ in range(900):
            p = POINTS + right * off[:, None]
            mid = (np.roll(p, gap, 0) + np.roll(p, -gap, 0)) / 2
            off = np.clip(off + .35 * np.sum((mid - p) * right, 1), -4.7, 4.7)
    return off


IDEAL = racing_line()


def ideal(way):
    u = way / C.step % C.n
    i = int(u) % C.n
    return lerp(IDEAL[i], IDEAL[(i + 1) % C.n], u % 1)


def tar(way, off):
    """Belag: dunkler Gummi auf der Ideallinie, zwei hellere Fahrspuren, leichtes Wolkenspiel."""
    d = off - ideal(way)
    rub = exp(-(d / 1.55) ** 2) * (.75 + .25 * sin(way * .9 + off))
    c = mx(TAR, SOOT, .55 * rub)
    return mx(c, (112, 112, 134), .10 + .08 * sin(way * .31 + off * 1.9) + .10 * smooth((abs(off) - 4.2) / 2))


def meadow(x, z, y=0.0):
    return mx(mx(LAWN, LAWN2, .5 + .45 * field(x, z)), (176, 196, 110), .12 + .10 * field(z * 1.7, x * 1.3, 2))


# ---------------------------------------------------------------- Bande
# Querschnitt ab der Innenkante: Abstand, Hoehe. Oben Nackenrolle, in der Kehle die Leuchtkante
RAIL = [(.05, .03), (.00, .29), (.07, .34), (.07, .43), (.00, .50), (.00, .74), (.10, .84), (.03, .92), (.18, 1.06), (.52, 1.10), (1.00, .90), (1.05, .02)]
RAIL_FAR = [(.00, .03), (.02, .42), (.00, .84), (.50, 1.10), (1.05, .02)]
WIDE = RAIL[-1][0]


def rail(m, rows, pads, far=False):
    """rows: Punktreihen nach RAIL. pads: je Reihe (Nummer des Polsters, Abstand von der Naht 0..1)."""
    # Die Farbe wechselt an der Naht hart: jedes Polster bekommt seine eigenen Punkte
    start = 0
    for j in range(1, len(rows)):
        if j < len(rows) - 1 and pads[j][1] > .01:
            continue
        piece, own = rows[start:j + 1], pads[start:j + 1]
        k = next((q[0] for q in own if q[1] > .01), own[0][0])
        a, b = (GOLD, INK) if k % 2 else (INK, GOLD)
        fold = [.34 * (1 - q[1]) for q in own]
        tone = lambda c, lo, hi: (lambda jj, kk, p: dim(c, min(.6, (hi if kk else lo) + fold[jj])))
        if far:
            m.bands(piece, [tone(RUBBER, 0, 0), tone(mx(a, GLOW, .25), 0, 0), tone(b, .1, 0), tone(b, .15, .6)])
        else:
            m.bands(piece, [tone(RUBBER, .2, 0), tone(STEEL, .5, .2), GLOW, tone(a, .30, .10), tone(a, .05, .0), tone(a, .05, .45),
                            tone(b, .45, .05), tone(b, .02, 0), tone(mx(b, CREAM, .12), 0, .05), tone(b, .1, .3), tone(INK, .1, .45)])
        start = j


def swell(k):
    """Naht eines Polsters liegt ein wenig tiefer als seine Mitte."""
    return .045 * (1 - k)


def post(m, x, z, r, far=False):
    """Gepolsterter Eckpfosten mit Leuchtkuppel, gerundete Ecke zwischen Bande und Einfahrt."""
    if far:
        m.turn((x, 0, z), [(r, .02), (r, 1.10), (r * .6, 1.28), (0, 1.34)], 8, [GOLD, LAMP, LAMP])
        return
    prof = [(.95, .02), (1, .29), (.90, .34), (.90, .43), (1, .50), (1, .76), (.90, .84), (1, .93), (.72, 1.12), (.56, 1.30), (0, 1.39)]
    m.turn((x, 0, z), [(r * q, y) for q, y in prof], 14, [RUBBER, STEEL, GLOW, INK, INK, dim(INK, .3), dim(GOLD, .2), GOLD, LAMP, LAMP])


# ---------------------------------------------------------------- Strecke
# Die Einfahrt schneidet die linke Bande. Pfosten so, dass sie Bande und Gasse (z = +-LANE) gerade beruehren
NOSE = .55
CUT = [solve(lambda w: C.spot(w, -(HALF + NOSE))[1] - s * (LANE + NOSE), a, b) for s, a, b in ((1, 1080, 1100), (-1, 1100, 1126))]
# Ab hier (x) gehoeren die Seitenwaende der Gasse zur Strecke: aussen noch innerhalb FRONT
EDGE = [C.spot(solve(lambda w: C.spot(w, -FRONT)[1] - z, a, b), -FRONT)[0] for z, a, b in ((LANE, 1080, 1096), (-LANE - WIDE, 1094, 1112))]
IN_LANE = lambda p: p[0] > LANE_END - 1


def clip(pts, cols, low, high):
    """Vieleck auf low <= z <= high zuschneiden, Farben laufen mit."""
    for edge, side in ((low, 1), (high, -1)):
        if edge is None or not pts:
            continue
        out, tone = [], []
        for i in range(len(pts)):
            p, q, c, d = pts[i - 1], pts[i], cols[i - 1], cols[i]
            a, b = (p[2] - edge) * side, (q[2] - edge) * side
            if (a < 0) != (b < 0):
                t = a / (a - b)
                out.append((lerp(p[0], q[0], t), lerp(p[1], q[1], t), edge))
                tone.append(mx(c, d, t))
            if b >= 0:
                out.append(q)
                tone.append(d)
        pts, cols = out, tone
    return (pts, cols) if len(pts) > 2 else ([], [])


def plate(m, pts, cols, entry):
    """Bodenflaeche links der Strecke. In der Einfahrt wird daraus Belag."""
    if not entry or all(abs(p[2]) > LANE for p in pts) and len({p[2] > 0 for p in pts}) == 1:
        m.poly(pts, cols)
        return
    for low, high in ((LANE, None), (None, -LANE)):
        a, c = clip(pts, cols, low, high)
        if a:
            m.poly(a, c)
    flat = [(x, FLOOR, z) for x, _, z in pts]
    a, c = clip(flat, [mx(TAR, SOOT, .12 + .08 * sin(p[0] * .8 + p[2])) for p in pts], -LANE, LANE)
    if a:
        m.poly(a, c)


def alley(m, s, xs, far=False):
    """Seitenwand der Gasse: gleiche Bande, Innenkante genau z = s * LANE. Naehte alle 4 m, auf beiden Modellen gleich."""
    shape = RAIL_FAR if far else RAIL
    rows, pads = [], []
    for x in xs:
        u = (-x / 4) % 1
        soft = min(1.0, 4 * min(u, 1 - u)) if min(u, 1 - u) > 1e-4 else 0
        rows.append([(x, y, s * (LANE + o + (swell(soft) if 0 < k < len(shape) - 2 else 0))) for k, (o, y) in enumerate(shape)])
        pads.append((int(-x // 4 + (1e-6 if u > 1e-4 else 0)), soft))
    rail(m, rows, pads, far)


def cuts(a, b, step):
    """Stellen von a nach b samt allen Vielfachen von step dazwischen."""
    low, high = min(a, b), max(a, b)
    inner = [k * step for k in range(math.ceil((low + .3) / step), math.floor((high - .3) / step) + 1)]
    line = [low] + inner + [high]
    return line if a < b else line[::-1]


def track(i, far):
    m = Ar("arenaTrack%d%s" % (i, "~" if far else ""))
    a, b = SECTORS[i]
    n = 50
    ways = [a + (b - a) * j / n for j in range(n + 1)]
    grid = lambda ww, cols, y=FLOOR: [[spot(w, o, y) for o in cols] for w in ww]
    paint = lambda ww, cols: lambda j, k, p: tar(ww[j], cols[k])
    inner = [.1, 1.3, 2.5, 3.7, 4.9, 6.25] if i < 10 else [.1, 2.0, 4.0, 6.25]
    # Belag
    road = ways[::2] if far else ways
    if i == 0:  # Zielstreifen, 1,6 m lang, drei Reihen Karos
        goal, cells = 1.6, 6 if far else 13
        lines = [goal * k / 3 for k in range(4)]
        for r in range(3):
            for k in range(cells):
                o0, o1 = (-6.7 + 13.4 * (k + q) / cells for q in (0, 1))
                m.poly([spot(lines[r], o0, FLOOR), spot(lines[r], o1, FLOOR), spot(lines[r + 1], o1, FLOOR), spot(lines[r + 1], o0, FLOOR)], LINE if (r + k) % 2 else SOOT)
        road = [goal] + road[1:]
    if far:
        cols = [-6.7, -2.2, 2.2, 6.7]
        m.sheet(grid(road, cols), paint(road, cols))
    else:
        for s in (-1, 1):
            cols = [s * o for o in inner]
            m.sheet(grid(road, cols), paint(road, cols))
            m.sheet(grid(road, [s * 6.25, s * 6.45]), LINE)
            m.sheet(grid(road, [s * 6.45, s * 6.7]), lambda j, k, p: dim(TAR, .15))
        for j in range(n):  # Mittelstrich
            w = road[j:j + 2]
            m.sheet(grid(w, [-.1, .1]), LINE if (j % 5) in (1, 2) else paint(w, [-.1, .1]))
    for s in (-1, 1):
        entry = s < 0 and i in (10, 11)
        # Randstein, alle 2 m die Farbe gewechselt
        shape = [(6.7, FLOOR), (8.05, .045)] if far else [(6.7, FLOOR), (6.9, FLOOR), (7.15, .048), (7.6, .06), (8.05, .045)]
        for j in range(n):
            tone = RED if j % 2 else CREAM
            tones = [tone, tone] if far else [dim(TAR, .25), dim(tone, .25), tone, tone, dim(tone, .22)]
            pair = [[spot(w, s * o, y) for o, y in shape] for w in ways[j:j + 2]]
            for k in range(len(shape) - 1):
                inner_, outer_ = (tones[k], tones[k + 1]) if k or far else (dim(TAR, .15), dim(TAR, .3))
                if k == 1:
                    inner_ = tone
                plate(m, [pair[0][k], pair[1][k], pair[1][k + 1], pair[0][k + 1]], [inner_, inner_, outer_, outer_], entry)
        # Bande
        per = 2
        base = i * n
        for run in ([w for w in ways if w < CUT[0] - .4] + ([CUT[0]] if a < CUT[0] < b else []), ([CUT[1]] if a < CUT[1] < b else []) + [w for w in ways if w > CUT[1] + .4]) if entry else (ways,):
            if len(run) < 2:
                continue
            index = [base + (w - a) / (b - a) * n for w in run]
            if far:
                keep = [0] + [k for k in range(1, len(run) - 1) if round(index[k]) % 2 == 0 and abs(index[k] - round(index[k])) < 1e-6] + [len(run) - 1]
                run, index = [run[k] for k in keep], [index[k] for k in keep]
            # Polster 4 m lang: gerade Stationen sind Naehte
            soft = []
            for u in index:
                whole = abs(u - round(u)) < 1e-6
                seam = whole and round(u) % per == 0
                soft.append((int(round(u) if whole else math.floor(u)) // per, 0.0 if seam else 1.0))
            form = RAIL_FAR if far else RAIL
            rows = [[spot(w, s * (HALF + o + (swell(q[1]) if 0 < k < len(form) - 2 else 0)), y) for k, (o, y) in enumerate(form)] for w, q in zip(run, soft)]
            rail(m, rows, soft, far)
        # Streifen bis zur Tribuene
        near = HALF + (.05 if entry else WIDE)  # in der Einfahrt reicht der Belag bis an den Randstein
        outs = [near, FRONT] if far else [near, 12.2, FRONT]
        for j in range(0, n, 2 if far else 1):
            w0, w1 = ways[j], ways[j + (2 if far else 1)]
            for k in range(len(outs) - 1):
                pts = [spot(w0, s * outs[k], GROUND), spot(w1, s * outs[k], GROUND), spot(w1, s * outs[k + 1], GROUND), spot(w0, s * outs[k + 1], GROUND)]
                if far and k == len(outs) - 2:  # aussen dieselben Stellen wie das nahe arenaLand
                    pts.insert(3, spot(ways[j + 1], s * outs[k + 1], GROUND))
                cols = [mx(meadow(p[0], p[2]), EARTH, .55) if k == 0 and q < 2 else meadow(p[0], p[2]) for q, p in enumerate(pts)]
                plate(m, pts, cols, entry)
        if entry:  # beide Seitenwaende der Gasse, Ecken als Pfosten
            # Unterlage im selben Belag, um eine halbe Station versetzt: Bei anderer Streckenbreite verschiebt das Spiel die
            # Punkte einzeln, sonst blitzt dort an den Stationen der Hintergrund durch
            halfway = [(p + q) / 2 for p, q in zip(ways, ways[1:])]
            halfway = [w for w in ([a] + halfway + [b]) if 1086 < w < 1118]
            for w0, w1 in zip(halfway, halfway[1:]):
                for o0, o1 in ((6.5, 8.05), (8.05, 9.7)):
                    pts, _c = clip([spot(w0, -o0, .024), spot(w1, -o0, .024), spot(w1, -o1, .024), spot(w0, -o1, .024)], [TAR] * 4, -LANE, LANE)
                    if pts:
                        m.poly(pts, [mx(TAR, SOOT, .12 + .08 * sin(p[0] * .8 + p[2])) for p in pts])
            g = 0 if i == 10 else 1
            if a < CUT[g] < b:
                x, _, z = spot(CUT[g], -(HALF + NOSE))
                post(m, x, z, NOSE, far)
                alley(m, 1 - 2 * g, cuts(EDGE[g], x, 4 if far else 2), far)
    return m


# ---------------------------------------------------------------- Tribuenen
def joined(way, side):
    return sum(way in s[:2] and s[2] == side for s in STANDS) > 1


def stand(i, far):
    a, b, side, rows = STANDS[i]
    m = Ar("arenaStand%d%s" % (i, "~" if far else ""))
    P = lambda w, q, y: spot(w, side * q, y)
    back, top = FRONT + rows * DEEP, FIRST + (rows - 1) * RISE
    tall = top + 6.1  # Oberkante Rueckwand
    bays = max(6, round((b - a) / (7.6 if rows < 4 else 5.8 if b - a < 62 else 6.3 if b - a < 80 else 6.8)))
    if bays % 2 != 0 and (joined(a, side) or joined(b, side)):
        bays += 1  # Farben wechseln je Feld und laufen ueber die Fuge weiter
    sub = 1 if far else 2
    ways = [a + (b - a) * k / (bays * sub) for k in range(bays * sub + 1)]
    bay = lambda k: a + (b - a) * k / bays
    on_wall = lambda w, q, y: chord(P, ways, w, q, y)  # auf den Sehnen der Waende, sonst stecken Fenster im Bogen darin
    sweep = lambda prof, tones, ww=None: m.bands([[P(w, q, y) for q, y in prof] for w in (ww or ways)], tones)
    shade = lambda c, lo, hi: (lambda j, k, p: dim(c, hi if k else lo))

    def rib(w, prof, wide, deep, tone, cap=False):
        """Halbrunder Pfeiler, der aus der Wand zur Strecke (deep < 0) oder nach hinten (deep > 0) tritt."""
        x, z, dx, dz = C.frame(w)
        line = [(-wide, 0), (-wide * .6, .8 * deep), (wide * .6, .8 * deep), (wide, 0)]
        if not far:
            line = [(-wide, 0), (-wide * .6, deep), (wide * .6, deep), (wide, 0)]
        ring = [[(P(w, q + d, 0)[0] + dx * t, y, P(w, q + d, 0)[2] + dz * t) for t, d in line] for q, y in prof]
        m.sheet(ring, lambda j, k, p: dim(tone, .22 if k in (0, len(line) - 1) else 0))

    # Bruestung vor Reihe 0, hoechstens .35 ueber der Stellflaeche
    velvet = [WINE, NIGHT]
    if far:
        sweep([(16.0, 0), (16.0, 1.62), (16.0, 1.84), (16.1, FIRST + .32), (16.28, FIRST + .3), (16.28, FIRST), (16 + DEEP, FIRST)],
              [INK, GLOW, GOLD, GOLD, GOLD, shade((84, 92, 128), 0, .35)])
    else:
        sweep([(16.04, 0), (16.0, .34)], [RUBBER])
        for k in range(bays):  # Polsterfelder
            own = ways[k * sub:(k + 1) * sub + 1]
            tone = NIGHT if k % 2 else INK
            m.sheet([[P(w, q + (.05 if j != 1 else 0), y) for q, y in ((16.0, .34), (16.0, .95), (16.0, 1.66))] for j, w in enumerate(own)],
                    lambda j, kk, p: dim(tone, (.25, 0, .18)[kk] + (.22 if j != 1 else 0)))
        sweep([(16.05, 1.66), (16.05, 1.80), (16.0, 1.86), (16.0, 2.18), (16.14, 2.32), (16.28, 2.18), (16.28, FIRST), (16 + DEEP, FIRST)],
              [GLOW, dim(GOLD, .3), GOLD, mx(GOLD, CREAM, .25), GOLD, dim(GOLD, .3), shade((84, 92, 128), 0, .40)])
    # Reihen: Stufe mit Samt, Girlande, Lichtband und Goldkante, dahinter die freie Stellflaeche
    for r in range(1, rows):
        q, low, high = FRONT + r * DEEP, FIRST + (r - 1) * RISE, FIRST + r * RISE
        tone = velvet[(r + 1) % 2]
        deck = shade((84, 92, 128), 0, .40)
        if far:
            sweep([(q, low), (q, high - .42), (q - .02, high - .2), (q, high), (q + DEEP, high)], [shade(mx(tone, CREAM, .10), .2, 0), AMBER, GOLD, deck])
            continue
        sweep([(q + .04, low), (q + .02, high - .44), (q - .02, high - .30), (q - .12, high - .24), (q - .12, high - .07), (q, high), (q + DEEP, high)],
              [shade(tone, .42, .0), AMBER, dim(GOLD, .35), GOLD, mx(GOLD, CREAM, .35), deck])
        for k in range(bays + 1):
            if 0 < k < bays or not joined(bay(k), side):
                rib(min(b - .16, max(a + .16, bay(k))), [(q + .02, low), (q + .02, high - .44)], .15, -.12, MARBLE)
        for k in range(bays):  # Girlande: weiches Tuch mit Goldsaum
            w0, w1, steps = bay(k) + .14, bay(k + 1) - .14, 4 if rows > 3 else 3
            hang = [[P(lerp(w0, w1, t), q - .03 - .05 * sin(pi * t), high - .46),
                     P(lerp(w0, w1, t), q - .05 - .05 * sin(pi * t), high - .62 - .55 * sin(pi * t)),
                     P(lerp(w0, w1, t), q - .03 - .05 * sin(pi * t), high - .70 - .62 * sin(pi * t))] for t in (e / steps for e in range(steps + 1))]
            m.bands(hang, [shade(CREAM if (k + r) % 2 else (232, 120, 128), .22, 0), GOLD])
    # Rueckwand innen mit Logenfenstern
    roof_low = top + 5.25
    if far:
        sweep([(back, top), (back, top + 1.5), (back, top + 3.5), (back, roof_low)], [dim(NIGHT, .2), mx(NIGHT, AMBER, .55), dim(NIGHT, .1)])
    else:
        sweep([(back, top), (back + .04, top + .4), (back + .04, roof_low)], [INK, shade(NIGHT, .30, .0)])
        for k in range(bays):
            mid, half = (bay(k) + bay(k + 1)) / 2, .30 * (b - a) / bays
            arch = lambda e, q: [on_wall(mid + u * (half + e), q, v) for u, v in [(-1, top + .95 - e)] + [(-cos(pi * g / 5), top + 2.9 + (1.15 + e) * sin(pi * g / 5)) for g in range(6)] + [(1, top + .95 - e)]]
            pane(m, on_wall, mid, half, back - .01, top + .95, top + 2.9, 1.15, mx(AMBER, (255, 190, 120), .4) if k % 3 else mx(GLOW, NIGHT, .25), rows > 3)
            m.sheet([arch(0, back - .02), arch(.20, back - .01)], GOLD)
    # Dach: nach vorn aufschwingende Schale, zwischen den Rippen leicht gewoelbt
    lead = FRONT + (4.5 if rows > 3 else 2.5)
    lift = 4.5 if rows > 3 else 3.0
    steps = 3 if far else 5
    under = [(lerp(back + .3, lead, t), roof_low + lift * t ** 1.55) for t in (k / steps for k in range(steps + 1))]
    over = [(q - (.0 if k else -.9), y + lerp(.95, .34, k / steps)) for k, (q, y) in enumerate(under)]
    arch = lambda j: 0 if far or j % 2 == 0 else .34
    for k in range(bays):
        own = list(range(k * sub, (k + 1) * sub + 1))
        light, strong = (CREAM, MARBLE) if k % 2 else ((244, 206, 176), WINE)
        rise = lambda q: smooth((back - q) / 9)
        m.sheet([[P(ways[j], q, y + arch(j) * rise(q)) for q, y in under] for j in own], lambda j, kk, p: dim(light, .42 * (1 - kk / steps) ** 1.5 + .04))
        m.sheet([[P(ways[j], q, y + arch(j) * rise(q)) for q, y in over] for j in own], lambda j, kk, p: dim(strong, .20 * (1 - kk / steps)))
        # Dachkante: Goldwulst, Lichtband, Zierbogen
        (q0, y0), (q1, y1) = under[-1], over[-1]
        lip = [(q0, y0), (q0 - .08, y0 + .03), (q0 - .10, y0 + .17), (q0 - .20, y0 + .24), (q1, y1 + .05)]
        if far:
            lip = [(q0, y0), (q0 - .1, y0 + .17), (q1, y1)]
        m.bands([[P(ways[j], q, y + arch(j)) for q, y in lip] for j in own], [LAMP, GOLD] if far else [DEEPGOLD, LAMP, DEEPGOLD, GOLD])
        if not far:
            for h in range(2):
                fringe = []
                for e in range(4):
                    t = (h + e / 3) / 2
                    w, ab = lerp(bay(k), bay(k + 1), t), .34 * (1 - abs(2 * t - 1))
                    fringe.append([P(w, q0 - .02, y0 + .04 + ab), P(w, q0 + .04, y0 - .28 - .42 * sin(pi * e / 3) + ab)])
                m.sheet(fringe, lambda j, kk, p: dim(WINE if (k + h) % 2 else CREAM, .0 if kk else .2))
    beams = [k for k in range(bays + 1) if 0 < k < bays or not joined(bay(k), side)] if not far else []
    for k in beams:  # Kragarme und Stuetzen hinten
        w = min(b - .2, max(a + .2, bay(k)))
        x, z, dx, dz = C.frame(w)
        line = []
        for j, (q, y) in enumerate(under[:-1] + [(lead + .2, under[-1][1])]):
            drop = lerp(1.15, .14, (j / steps) ** .7)
            p = P(w, q, y)
            line.append([(p[0] - dx * .15, y + .04, p[2] - dz * .15), (p[0] - dx * .09, y - drop, p[2] - dz * .09), (p[0] + dx * .09, y - drop, p[2] + dz * .09), (p[0] + dx * .15, y + .04, p[2] + dz * .15)])
        m.sheet(line, lambda j, kk, p: GOLD if kk in (1, 2) else DEEPGOLD)
        rib(w, [(back + .02, top), (back + .02, roof_low - .7)], .24, -.30, MARBLE)
        rib(w, [(back + .02, roof_low - .75), (back + .1, roof_low + .1)], .36, -.46, GOLD)
    if not far:
        for k in range(0, bays, 1 if rows > 3 else 2):  # Lampen unter dem Dach
            w = (bay(k) + bay(k + 1)) / 2
            q = lerp(back, lead, .55)
            y = roof_low + lift * .55 ** 1.55 + .30
            m.turn(P(w, q, 0), [(.50, y), (.44, y - .18), (0, y - .28)], 7, [GOLD, LAMP])
    # Rueckseite zur Stadt: Sockel, Arkaden, Karofries, Gesims
    f1, f2, f3 = .40 * tall, .44 * tall, .52 * tall
    w1 = back + 1.45
    if far:
        sweep([(back + 1.8, 0), (back + 1.8, 1.0), (w1, 1.2), (w1, f1), (back + 1.9, f2), (w1 + .2, f2), (w1 + .2, f3), (w1, f3), (w1, tall - .5), (back + 1.2, tall + .1)],
              [INK, GLOW, MARBLE, GOLD, GOLD, (150, 150, 160), GOLD, shade(NIGHT, .1, 0), GOLD])
    else:
        sweep([(back + 1.85, 0), (back + 1.85, .95), (back + 1.80, 1.12), (w1, 1.3), (w1, f1), (back + 1.95, f2 - .14), (w1 + .2, f2)],
              [shade(INK, .25, 0), GLOW, DEEPGOLD, shade(MARBLE, .20, 0), GOLD, GOLD])
        sweep([(w1 + .2, f3), (back + 1.95, f3 + .12), (w1, f3 + .4), (w1, tall - .55), (back + 1.9, tall - .25), (back + 1.9, tall - .05), (back + 1.2, tall + .1)],
              [GOLD, DEEPGOLD, shade(NIGHT, .25, 0), GOLD, LAMP, GOLD])
        checks = bays * 4
        for r in range(2):
            y0, y1 = lerp(f2, f3, r / 2), lerp(f2, f3, (r + 1) / 2)
            for e in range(checks):
                w0_, w1_ = (a + (b - a) * (e + d) / checks for d in (0, 1))
                # Ecken liegen auf den Sehnen der Stationen, damit Gesims und Karos buendig sind
                on = lambda w, y: chord(P, ways, w, back + 1.65, y)
                m.poly([on(w0_, y0), on(w1_, y0), on(w1_, y1), on(w0_, y1)], LINE if (r + e) % 2 else INK)
        for k in range(bays + 1):
            if 0 < k < bays or not joined(bay(k), side):
                w = min(b - .26, max(a + .26, bay(k)))
                rib(w, [(w1, 1.2), (w1, f1 + .05)], .25, .38, mx(MARBLE, CREAM, .5))
                rib(w, [(w1, f3 + .3), (w1, tall - .5)], .22, .30, GOLD)
    towers = {round((bays - 1) * (k + .5) / max(1, round((b - a) / 40))) for k in range(max(1, round((b - a) / 40)))} if rows > 3 else set()
    for k in range(bays):
        mid, half = (bay(k) + bay(k + 1)) / 2, .29 * (b - a) / bays
        if k in towers:  # glaeserner Autoaufzug, halbrund vor der Wand, Licht steigt mit
            x, z, dx, dz = C.frame(mid)
            n, wide, out = (4, 2.1, .52) if far else (6, 2.1, .52)
            lv = [0, 1.1, tall - .2, tall + .9] if far else [0, .9, 1.1] + [lerp(1.1, tall - .4, q / 5) for q in range(1, 6)] + [tall, tall + .3]
            ring = lambda y, g=0.0: [(lambda p: (p[0] + dx * (wide + g) * -cos(pi * e / n), y, p[2] + dz * (wide + g) * -cos(pi * e / n)))(P(mid, w1 + (out + g * .1) * sin(pi * e / n), 0)) for e in range(n + 1)]
            if far:
                m.bands([list(c) for c in zip(*[ring(y) for y in lv])], [GOLD, mx(NIGHT, GLOW, .35), GOLD])
                continue
            for q in range(len(lv) - 1):
                solid = q in (0, 1, len(lv) - 2)
                y0, y1 = lv[q], lv[q + 1]
                if solid:
                    m.sheet([ring(y0, .05), ring(y1, .05)], GOLD if q else INK)
                else:
                    m.sheet([ring(y0), ring(y1 - .22)], lambda j, kk, p: mx(NIGHT, GLOW, (.16, .42)[j] + .10 * sin(pi * kk / n)))
                    m.sheet([ring(y1 - .22), ring(y1)], GLOW if q % 2 else LAMP)
            cap = [ring(tall + .3, .05)] + [[lerpp(p, P(mid, w1, 0), 1 - cos(pi / 2 * h / 2), tall + .3 + 1.1 * sin(pi / 2 * h / 2)) for p in ring(0, .05)] for h in (1, 2)]
            m.sheet(cap, lambda j, kk, p: dim(GOLD, .3 * (1 - j / 2)))
            continue
        arch = lambda e, q, y0, y1, h=half: [on_wall(mid + u * (h + e), q, v) for u, v in [(-1, y0 - e)] + [(-cos(pi * g / 5), y1 + (h * .9 + e) * sin(pi * g / 5)) for g in range(6)] + [(1, y0 - e)]]
        if far:
            square = lambda y0, y1, h: [P(mid - h, w1 + .06, y0), P(mid - h, w1 + .06, y1), P(mid, w1 + .06, y1 + h * .8), P(mid + h, w1 + .06, y1), P(mid + h, w1 + .06, y0)]
            m.poly(square(1.8, f1 - 2.2, half), AMBER if k % 2 else mx(NIGHT, GLOW, .3))
            m.poly(square(f3 + 1.0, tall - 2.4, half * .7), AMBER if (k + 1) % 3 else GLOW)
            continue
        pane(m, on_wall, mid, half, w1 + .04, 1.9, f1 - 2.1, half * .9, mx(AMBER, (255, 190, 120), .35) if k % 2 else mx(NIGHT, GLOW, .30), rows > 3)
        m.sheet([arch(0, w1 + .03, 1.9, f1 - 2.1), arch(.28, w1 + .08, 1.9, f1 - 2.1)], GOLD)
        pane(m, on_wall, mid, half * .7, w1 + .04, f3 + 1.0, tall - 2.3, half * .63, AMBER if (k + 1) % 3 else GLOW, rows > 3)
        m.sheet([arch(0, w1 + .03, f3 + 1.0, tall - 2.3, half * .7), arch(.22, w1 + .10, f3 + 1.0, tall - 2.3, half * .7)], GOLD)
    for w, s in ((a, -1), (b, 1)):
        if not joined(w, side):
            fin(m, w, s, side, rows, under, over, back, top, tall, .28 if i == 0 and s < 0 else .5, far)
    return m


def lerpp(p, q, t, y):
    return (lerp(p[0], q[0], t), y, lerp(p[2], q[2], t))


def pane(m, P, mid, half, q, low, spring, rise, tone, bent=True):
    """Bogenfenster aus senkrechten Streifen, damit es der Kruemmung der Wand folgt."""
    m.sheet([[P(mid + u * half, q, low), P(mid + u * half, q, spring + rise * ((1 - u * u) ** .5 if u else .951))] for u in ((-1, -.809, -.309, 0, .309, .809, 1) if bent else (-1, -.809, -.309, .309, .809, 1))], tone)


def chord(P, ways, w, q, y):
    n = len(ways) - 1
    u = (w - ways[0]) / (ways[-1] - ways[0]) * n
    j = min(n - 1, int(u + 1e-9))
    p, r = P(ways[j], q, y), P(ways[j + 1], q, y)
    return tuple(lerp(c, d, u - j) for c, d in zip(p, r))


def fin(m, way, s, side, rows, under, over, back, top, tall, thick, far):
    """Gestaltete Seitenwand am freien Ende: geschwungene Wange, Goldrand, Lichtlinie, Karorad."""
    _, _, dx, dz = C.frame(way)
    dx, dz = dx * s, dz * s

    def at(q, y, t):
        p = spot(way, side * q, y)
        return (p[0] + dx * t, y, p[2] + dz * t)

    qs = [16.0, 16.4, 17.4, 19.5] + [lerp(22, back - 3.2, k / (2 if far else 5)) for k in range((2 if far else 5) + 1)] + [back - 1.9, back - .9, back, back + .8, back + 1.45]
    if far:
        qs = qs[::2] + ([qs[-1]] if len(qs) % 2 == 0 else [])

    def high(q):
        base = FIRST + .32 + RISE / DEEP * (q - FRONT) + 1.15 * smooth((q - 16) / 4)
        return lerp(base, tall - .1, smooth((q - (back - 3.4)) / 3.6))

    tone = lambda q, y: dim(mx(WINE, NIGHT, smooth((q - 16) / (back - 20))), .30 * (1 - y / tall))
    lev = (0, .42, 1) if not far else (0, 1)
    m.sheet([[at(q, high(q) * v, thick) for v in lev] for q in qs], lambda j, k, p: tone(qs[j], p[1]))
    m.sheet([[at(q, FIRST, 0), at(q, high(q), 0)] for q in qs], lambda j, k, p: dim(WINE, .15))
    # vorn und hinten schliessen
    for q in (qs[0], qs[-1]):
        m.poly([at(q, 0, 0), at(q, 0, thick), at(q, high(q), thick), at(q, high(q), 0)], GOLD)
    if far:
        m.sheet([[at(q, high(q), -.05), at(q, high(q) + .16, thick / 2), at(q, high(q), thick + .05)] for q in qs], GOLD)
    else:
        r = thick / 2 + .07
        m.sheet([[at(q - .06 * sin(pi * e / 5), high(q) + r * .9 * sin(pi * e / 5), thick / 2 - r * cos(pi * e / 5)) for e in range(6)] for q in qs], lambda j, k, p: mx(GOLD, CREAM, .25) if k in (2, 3) else GOLD)
        m.bands([[at(q, high(q) - .34, thick + .03), at(q, high(q) - .46, thick + .03)] for q in qs], [GLOW])
        # Karorad mit Goldring
        cq, cy, R, n = back - 5.2, .40 * high(back - 5.2), .30 * high(back - 5.2), 16
        disc = lambda rr, t: [at(cq + rr * cos(tau * e / n), cy + rr * sin(tau * e / n), thick + t) for e in range(n + 1)]
        for k, (r0, r1) in enumerate(((.12, .48), (.48, .84))):
            p0, p1 = disc(R * r0, .05), disc(R * r1, .05)
            for e in range(n):
                m.poly([p0[e], p0[e + 1], p1[e + 1], p1[e]], LINE if (e + k) % 2 else INK)
        m.sheet([disc(R * .84, .05), disc(R * .90, .16), disc(R * 1.0, .16), disc(R * 1.04, .0)], GOLD)
        m.poly(disc(R * .14, .08)[:-1], LAMP)
        for k in range(9):  # Gluehbirnen entlang des Rands
            q = lerp(17.6, back - 3.4, k / 8)
            m.poly([at(q + .15 * cos(tau * e / 6), high(q) - .95 + .15 * sin(tau * e / 6), thick + .05) for e in range(6)], LAMP)
    # Stirnseite des Dachs und offene Flanke unter dem Dach hinten
    m.sheet([[at(q0, y0, 0), at(q1, y1, 0)] for (q0, y0), (q1, y1) in zip(under, over)], GOLD)


# ---------------------------------------------------------------- Pflanzen und Zierrat
def blob(m, c, r, col, n=7, k=4, flat=.85, seed=0):
    """Weiche Laubkugel, oben heller."""
    rng = random.Random(seed)
    turn = rng.random() * tau
    rings = []
    for j in range(1, k):
        p = -pi / 2 + pi * j / k
        rings.append([(c[0] + r * cos(p) * cos(turn + tau * (i + j * .5) / n) * (1 + .10 * rng.uniform(-1, 1)), c[1] + r * flat * sin(p), c[2] + r * cos(p) * sin(turn + tau * (i + j * .5) / n) * (1 + .10 * rng.uniform(-1, 1))) for i in range(n)])
    vs = [p for ring in rings for p in ring] + [(c[0], c[1] - r * flat, c[2]), (c[0], c[1] + r * flat, c[2])]
    e = len(vs) - 2
    fs = [(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for j in range(k - 2) for i in range(n)]
    fs += [(i, (i + 1) % n, e) for i in range(n)] + [((k - 2) * n + i, (k - 2) * n + (i + 1) % n, e + 1) for i in range(n)]
    m.add(vs, fs, lambda i, p: mx(dim(col, .42), mx(col, (236, 226, 120), .22), (p[1] - c[1]) / (2 * r * flat) + .5))


def tree(m, x, y, z, size, seed, far=False):
    rng = random.Random(seed)
    col = mx(LEAF, LEAF2, rng.random())
    if seed % 7 == 3:
        col = (232, 140, 160)  # Kirschbluete
    h = 1.5 * size
    if far:
        blob(m, (x, y + h + .75 * size, z), 1.5 * size, col, 4, 3, .9, seed)
        return
    m.sheet([[(x + r * size * cos(tau * i / 4), y + yy, z + r * size * sin(tau * i / 4)) for i in range(5)] for r, yy in ((.24, -.3), (.13, h + .2))], BARK)
    blob(m, (x, y + h + .9 * size, z), 1.4 * size, col, 7, 5, .88, seed)
    if seed % 3:
        return
    a = rng.random() * tau
    blob(m, (x + .95 * size * cos(a), y + h + .45 * size, z + .95 * size * sin(a)), .85 * size, mx(col, LEAF, .4), 6, 4, .85, seed + 1)


def cypress(m, x, y, z, size, seed, far=False):
    prof = [(.10, .0), (.60, .55), (.72, 1.3), (.46, 2.8), (0, 4.3)] if not far else [(.5, .2), (.68, 1.4), (0, 4.3)]
    n = 6 if not far else 4
    rows = [[(x + r * size * cos(tau * i / n + seed), y + h * size, z + r * size * sin(tau * i / n + seed)) for i in range(n + 1)] for r, h in prof]
    m.sheet(rows, lambda j, k, p: mx(dim(CYPRESS, .35), mx(CYPRESS, LEAF2, .45), j / (len(prof) - 1)))


def banner(m, x, y, z, high, face, tone, far=False, seed=0):
    """Hohe Fahne ohne Schrift, weich im Wind."""
    c, s = cos(face), sin(face)
    w = .10 if not far else .14
    m.sheet([[(x + w * cos(tau * i / 4), y + h, z + w * sin(tau * i / 4)) for i in range(5)] for h in (-.5, high)], GOLD)
    steps = 2 if far else 3
    cloth = []
    for k in range(steps + 1):
        t = k / steps
        bend = .30 * sin(t * 4 + seed)
        px, pz = x + c * 1.5 * t - s * bend, z + s * 1.5 * t + c * bend
        cloth.append([(px, y + high - .15, pz), (px, y + high * .62, pz), (px, y + high * .30 - .5 * sin(pi * t), pz)])
    m.bands(cloth, [tone, mx(tone, CREAM, .75)])
    if not far:
        m.turn((x, y + high, z), [(.0, -.05), (.2, .12), (0, .32)], 6, [LAMP, LAMP])


# ---------------------------------------------------------------- Gelaende
GATE_WIDE = 10.6  # so weit neben z = 0 beginnt die Aussenmauer am Tor
SCREEN = (-250, 130, 22, 14.5)  # freie Flaeche fuer den Riesenbildschirm, halbe Breite und Tiefe


def nearest(xz):
    """Abstand zur Mittellinie und naechster Weg fuer viele Punkte."""
    xz = np.asarray(xz, float)
    best, way = np.empty(len(xz)), np.empty(len(xz))
    for k in range(0, len(xz), 2000):
        d = np.linalg.norm(xz[k:k + 2000, None] - POINTS[None], axis=2)
        i = d.argmin(1)
        best[k:k + 2000], way[k:k + 2000] = d.min(1), i * C.step
    return best, way


def inside(loop, xz):
    """Liegt der Punkt im Vieleck?"""
    loop, xz = np.asarray(loop), np.asarray(xz)
    hit = np.zeros(len(xz), bool)
    x, z = xz[:, 0], xz[:, 1]
    for p, q in zip(loop, np.roll(loop, -1, 0)):
        if p[1] == q[1]:
            continue
        span = (p[1] > z) != (q[1] > z)
        hit ^= span & (x < (q[0] - p[0]) * (z - p[1]) / (q[1] - p[1]) + p[0])
    return hit


def outline(count=130):
    """Verlauf der Aussenmauer: gespannter Faden um alle Tribuenen, das Tor und die Strecke."""
    pts = [C.spot(w, -47.9) for w in np.arange(0, C.length, 1.5)]
    d, _ = nearest(pts)
    pts = sorted([(min(-3.0, x), z) for (x, z), dd in zip(pts, d) if dd > 47] + [(-2.6, GATE_WIDE + .6), (-2.6, -GATE_WIDE - .6)])
    hull = []
    for run in (pts, pts[::-1]):
        part = []
        for p in run:
            while len(part) > 1 and (part[-1][0] - part[-2][0]) * (p[1] - part[-2][1]) - (part[-1][1] - part[-2][1]) * (p[0] - part[-2][0]) <= 0:
                part.pop()
            part.append(p)
        hull += part[:-1]
    hull = np.array(hull)
    gap = np.linalg.norm(np.roll(hull, -1, 0) - hull, axis=1)
    run = np.concatenate([[0], np.cumsum(gap)])
    at = np.arange(count) * run[-1] / count
    return np.stack([np.interp(at, run, np.append(hull[:, k], hull[0, k])) for k in (0, 1)], 1)


WALL = outline()
NORMAL = (lambda d: np.stack([d[:, 1], -d[:, 0]], 1) / np.linalg.norm(d, axis=1)[:, None])(np.roll(WALL, -1, 0) - np.roll(WALL, 1, 0))  # nach aussen
DROP = WALL + 15 * NORMAL
DROP[:, 0] = np.minimum(-.02, DROP[:, 0])
INFIELD = np.array([C.spot(C.length * k / 300, FRONT) for k in range(300)])
# Gruene Waelle fuellen die Luecken der Aussenseite, kleine Gaerten die Zwickel am Tor
GAPS = [(236, 312, 5.2), (366, 420, 5.0), (866, 988, 5.4)]


def to_wall(x, z):
    a, b = WALL, np.roll(WALL, -1, 0)
    p = np.array([x, z])
    t = np.clip(np.sum((p - a) * (b - a), 1) / np.sum((b - a) ** 2, 1), 0, 1)
    return float(np.linalg.norm(a + (b - a) * t[:, None] - p, axis=1).min())


def height(x, z, d, way, within, field_=False):
    """Hoehe des Bodens. d: Abstand zur Mittellinie, way: naechster Weg."""
    if not within:  # hinter der Mauer faellt der Boden weich ab, zur Stadt hin bleibt er eben
        return lerp(GROUND, -3, smooth(to_wall(x, z) / 15) * smooth((-x - 3) / 25))
    if field_:
        return GROUND
    for a, b, top in GAPS:
        if a < way < b and d > FRONT + .9:
            edge = smooth(min(way - a, b - way) / 7)
            hill = smooth((d - FRONT - .9) / 9) * (.72 + .28 * smooth((d - 27) / 8))
            return GROUND + top * edge * hill * (1 + .10 * sin(way * .21)) * (.55 + .45 * smooth(to_wall(x, z) / 9))
    if 1072 < way < 1101 and d > FRONT + 1 and abs(z) > LANE + 2 or x > -44 and z < -LANE - 3 and way < 1104 and way > 1072:
        return GROUND + 1.5 * smooth((d - FRONT - 1) / 8) * smooth((abs(z) - LANE - 2.2) / 5) * smooth(to_wall(x, z) / 6)
    return GROUND


POND = (-178, 168, 27, 17, .35)  # Mitte, Halbachsen, Drehung
PLAZA = (-196, 96, 9.5)


def pond_ring(k, n):
    x, z, a, b, turn = POND
    out = []
    for i in range(n):
        t = tau * i / n
        f = k * (1 + .13 * sin(2 * t + .6) + .07 * sin(3 * t))
        u, v = a * f * cos(t), b * f * sin(t)
        out.append((x + u * cos(turn) - v * sin(turn), z + u * sin(turn) + v * cos(turn)))
    return out


def land(far):
    m = Ar("arenaLand" + ("~" if far else ""))
    rng = random.Random(5)
    verts, edges = [], []

    def loop(pts, closed=True):
        base = len(verts)
        verts.extend(Vector((float(x), float(z))) for x, z in pts)
        n = len(pts)
        edges.extend((base + i, base + (i + 1) % n) for i in range(n if closed else n - 1))

    border = {}
    # Unter den Tribuenen verdeckt deren Front die Kante, dort genuegen wenige Punkte
    hidden = lambda w: any(a + 3 < q < b - 3 for a, b, side, _ in STANDS if side < 0 for q in (w, w - C.length))
    for s in (-1, 1):
        ring = []
        for a, b in SECTORS:
            ring += [C.spot(a + (b - a) * j / 50, s * FRONT) for j in range(0, 50) if j % 5 == 0 or not far and not (s < 0 and hidden(a + (b - a) * j / 50))]
        border[s] = ring
        loop(ring)
    # Einfahrt: der Boden zwischen z = -LANE und LANE gehoert arenaGate
    lane = [max(p[0] for p in border[-1] if abs(p[1] - s * LANE) < 4 and p[0] > -75) for s in (1, -1)]
    for s, x in zip((1, -1), lane):
        loop([(x + (-3 if s > 0 else -3), s * LANE), (-.02, s * LANE)], False)
    wall = WALL[::2] if far else WALL
    loop(wall)
    drop = DROP[::2] if far else DROP
    loop(drop)
    pond = [pond_ring(1.0, 14 if far else 34), pond_ring(1.10, 14 if far else 34)]
    for ring in pond:
        loop(ring)
    plaza = [(PLAZA[0] + PLAZA[2] * cos(tau * i / 24), PLAZA[1] + PLAZA[2] * sin(tau * i / 24)) for i in range(0, 24, 2 if far else 1)]
    loop(plaza)
    # Maehstreifen des Innenfelds
    width = 18.0
    infield = np.array(border[1])
    for k in range(-2, 22):
        u = [(x, k * width + .25 * (x + 250)) for x in np.arange(-460, -60, 2.0)]
        ok = inside(infield, u) & ~inside(pond[1], u) & ~inside(plaza, u)
        d, _ = nearest(u)
        ok &= d > FRONT + .8
        run = []
        for p, good in list(zip(u, ok)) + [((0, 0), False)]:
            if good:
                run.append(p)
            else:
                if len(run) > 2:
                    keep = run[::(20 if far else 7)]
                    loop(keep + ([run[-1]] if keep[-1] != run[-1] else []), False)
                run = []
    # Stuetzpunkte fuer Waelle, Gaerten und den Hang hinter der Mauer
    grid = [(x + rng.uniform(-1, 1), z + rng.uniform(-1, 1)) for x in np.arange(-520, -1, 17.0 if far else 6.4) for z in np.arange(-70, 330, 17.0 if far else 6.4)]
    d, way = nearest(grid)
    within = inside(WALL, grid)
    for p, dd, w, ins in zip(grid, d, way, within):
        mound = any(a - 1 < w < b + 1 for a, b, _ in GAPS) or 1070 < w < 1103
        if ins and mound and dd > FRONT + 1.0 and abs(p[1]) > LANE + .8:
            verts.append(Vector(p))
    for k in (.3, .65):
        ring = WALL + (DROP - WALL) * k
        for p in ring[::4 if far else 2]:
            if p[0] < -3 and abs(p[1]) > LANE + 1:
                verts.append(Vector((float(p[0]), float(p[1]))))
    pts, _, tris, *_ = delaunay_2d_cdt(verts, edges, [], 0, 1e-4)
    pts = [(p.x, p.y) for p in pts]
    d, way = nearest(pts)
    within = inside(WALL, pts) | (np.array([to_wall(*p) for p in pts]) < .01)
    # Boden unter den Tribuenen bleibt flach
    tall = [height(x, z, dd, w, ins, f) for (x, z), dd, w, ins, f in zip(pts, d, way, within, inside(INFIELD, pts))]
    mid = np.array([[sum(pts[i][k] for i in t) / 3 for k in (0, 1)] for t in tris])
    hole = [inside(border[1], mid), inside(border[-1], mid), inside(DROP, mid), inside(pond[0], mid), inside(pond[1], mid), inside(plaza, mid), inside(WALL, mid)]
    groups = {}
    for t, c, field_, track_, all_, water, shore, court, ins in zip(tris, mid, *hole):
        if track_ and not field_ or not all_ or court or abs(c[1]) < LANE and c[0] > lane[0 if c[1] > 0 else 1] - 14 and not track_:
            continue
        kind = ("water" if water else "shore" if shore else "stripe%d" % (int(math.floor((c[1] - .25 * (c[0] + 250)) / width)) % 2)) if field_ else "lawn" if ins else "slope"
        groups.setdefault(kind, []).append(t)
    for kind, list_ in groups.items():
        used = {}
        for t in list_:
            for i in t:
                used.setdefault(i, len(used))

        def tone(x, z, y):
            if kind == "water":
                r = math.hypot((x - POND[0]) / POND[2], (z - POND[1]) / POND[3])
                return mx(DEEPWATER, WATER, smooth(r))
            if kind == "shore":
                return mx(EARTH, CREAM, .55)
            base = meadow(x, z)
            if kind.startswith("stripe"):
                return mx(base, (140, 196, 112), .30) if kind[-1] == "1" else dim(base, .10)
            if kind == "slope":
                return dim(base, .10 + .05 * -y)
            return mx(base, (150, 200, 104), min(.45, y * .09))

        m.add([(pts[i][0], tall[i], pts[i][1]) for i in used], [tuple(used[i] for i in t) for t in list_], lambda i, p: tone(p[0], p[2], p[1]))
    ground = m.count()
    m.ground = len(m.v)
    top = lambda x, z: (lambda q: height(x, z, float(q[0][0]), float(q[1][0]), True))(nearest([(x, z)]))
    # Aussenmauer: Sockel, Lichtlinie, Goldkrone, Laternen
    n = len(wall)
    normal = NORMAL[::2] if far else NORMAL
    rows = []
    for (x, z), v in zip(wall, normal):
        form = [(-.35, -.1), (-.45, 3.4), (0, 3.8), (.48, 3.45), (.35, 3.2), (.35, 1.1), (.35, .92), (.42, -1.0)] if not far else [(-.35, -.1), (-.45, 3.4), (.1, 3.8), (.4, -1.0)]
        rows.append([(min(-.03, x + v[0] * o), y, z + v[1] * o) for o, y in form])
    skip = lambda p: p[0] > -8 and abs(p[2]) < GATE_WIDE - .3
    shade = lambda c, k: (lambda j, kk, p: dim(c, k if kk == 0 else 0))
    tones = [shade(MARBLE, .3), GOLD, GOLD, DEEPGOLD, shade(MARBLE, 0), GLOW, INK] if not far else [MARBLE, GOLD, MARBLE]
    for j in range(n):
        pair = [rows[j], rows[(j + 1) % n]]
        if skip(pair[0][2]) and skip(pair[1][2]):
            continue
        if skip(pair[0][2]) != skip(pair[1][2]):  # genau am Torturm enden
            k = 0 if skip(pair[0][2]) else 1
            p, q = pair[k][2], pair[1 - k][2]
            aim = math.copysign(GATE_WIDE - .3, q[2])
            t = (aim - p[2]) / (q[2] - p[2])
            pair[k] = [tuple(lerp(u, v, t) for u, v in zip(e, f)) for e, f in zip(pair[k], pair[1 - k])]
        m.bands(pair, tones)
        if j % 8 == 0 and not far:
            x, y, z = pair[0][2]
            m.turn((x, y - .3, z), [(.5, 0), (.32, .5), (.38, .95), (0, 1.25)], 6, [GOLD, LAMP, LAMP])
    walled = m.count()
    # Platz mit Brunnen: Karoring, goldenes Rad als Brunnenfigur
    x, z, r = PLAZA
    k24 = 12 if far else 24
    m.turn((x, FLOOR, z), [(r, 0), (r * .86, 0), (r * .55, 0), (r * .26, 0)], k24, [GOLD, lambda i: CREAM if i % 2 else (206, 184, 160), lambda i: (206, 184, 160) if i % 2 else CREAM])
    basin = [(r * .26, 0), (r * .27, .55), (r * .24, .62), (r * .22, .45), (.5, .45)]
    m.turn((x, FLOOR, z), basin, 8 if far else 16, [MARBLE, GOLD, MARBLE, WATER])
    m.turn((x, FLOOR, z), [(.5, .45), (.28, 1.2), (1.05, 1.5), (1.0, 1.58), (.25, 1.45), (.2, 2.1), (0, 2.5)], 6 if far else 10, [MARBLE, MARBLE, GOLD, WATER, GOLD, GOLD])
    if not far:
        m.torus((x, 3.2, z), (0, 0, 1), .85, .17, GOLD, 16, 6)
        for k in range(5):
            a = tau * k / 5
            m.tube([(x, 3.2, z), (x + .8 * cos(a), 3.2 + .8 * sin(a), z)], .07, CREAM, 5, caps=(0, 0))
        for k in range(6):  # Baenke und Kugelbaeume am Rand
            a = tau * (k + .5) / 6
            px, pz = x + (r + 1.3) * cos(a), z + (r + 1.3) * sin(a)
            m.turn((px, GROUND, pz), [(.55, 0), (.65, .6), (.5, .62)], 8, [MARBLE, GOLD])
            blob(m, (px, 1.45, pz), .95, LEAF, 7, 4, 1, k)
    # Teich: Seerosen und Findlinge
    if not far:
        for k in range(9):
            a, q = rng.random() * tau, rng.uniform(.25, .8)
            px, pz = POND[0] + POND[2] * .7 * q * cos(a), POND[1] + POND[3] * .7 * q * sin(a)
            s = rng.uniform(.7, 1.2)
            m.turn((px, GROUND, pz), [(s, .03), (0, .06)], 7, [mx(LEAF2, MINT, .2)])
            if k % 2:
                m.turn((px, GROUND + .05, pz), [(.34, .28), (0, 0)], 6, [(246, 150, 180)])
        for k, (px, pz) in enumerate(pond_ring(1.07, 15)):
            if k % 3 != 1:
                blob(m, (px, .15, pz), rng.uniform(.5, 1.1), (168, 170, 178), 6, 3, .6, k)
    court = m.count()
    # Baeume: Gruppen im Innenfeld, dichter Wald auf den Waellen
    lamps = [C.spot(w, o) for w, o in PLAN["light"]]

    def free(x, z, gap=3.0):
        if abs(x - SCREEN[0]) < SCREEN[2] + 4 and abs(z - SCREEN[1]) < SCREEN[3] + 4:
            return False
        if math.hypot(x - PLAZA[0], z - PLAZA[1]) < PLAZA[2] + 4.5 or inside(pond_ring(1.25, 30), [(x, z)])[0]:
            return False
        dd, ww = nearest([(x, z)])
        for a, b, s, rows_ in STANDS:
            if s > 0 and a - 4 < ww[0] - (C.length if ww[0] > b + 200 else 0) < b + 4 and dd[0] < FRONT + rows_ * DEEP + 5:
                return False
        return dd[0] > FRONT + gap and min(math.dist(p, (x, z)) for p in lamps) > 3.5

    groups = [(-214, 200, 4), (-148, 196, 4), (-300, 205, 4), (-350, 185, 3), (-400, 215, 3), (-380, 150, 3), (-310, 75, 3), (-245, 72, 3), (-168, 80, 2), (-110, 50, 3), (-420, 190, 2)]
    seed = 0
    for gx, gz, count in groups:
        for k in range(count):
            a, q = tau * k / count + gx, 0 if k == 0 else rng.uniform(4.5, 8)
            px, pz = gx + q * cos(a), gz + q * sin(a)
            seed += 1
            if inside(infield, [(px, pz)])[0] and free(px, pz):
                if far and k % 2:
                    continue
                tree(m, px, GROUND, pz, 1.5 + .8 * ((seed * 37 % 11) / 10), seed, far)
    for a, b, _ in GAPS:
        w = a + 6
        while w < b - 5:
            for k, off in enumerate((27 + 3 * sin(w), 37 + 2 * cos(w * 1.3))):
                px, pz = C.spot(w + 3 * k, -off)
                seed += 1
                if inside(WALL, [(px, pz)])[0] and nearest([(px, pz)])[0][0] > 22 and to_wall(px, pz) > 2.5 and not (far and seed % 3 == 0):
                    if (seed // 2) % 3 == 0:
                        cypress(m, px, top(px, pz) - .2, pz, 2.1, seed, far)
                    else:
                        tree(m, px, top(px, pz), pz, 1.7 + .07 * (seed % 9), seed, far)
            w += 11.5
        for k in range(int((b - a) / 11)):
            w = a + 7 + k * 11
            x, z, dx, dz = C.frame(w)
            px, pz = C.spot(w, -19.4)
            if nearest([(px, pz)])[0][0] > 19 and not (far and k % 2):
                banner(m, px, top(px, pz), pz, 6.4, math.atan2(dz, dx), (WINE, GOLD, NIGHT)[k % 3], far, k)
    for k, (px, pz) in enumerate([(-8, 9.6 + 2), (-14, 11.0), (-20, 11.5), (-27, 12.2), (-34, 13.0), (-9, -10.5), (-15, -11), (-21, -12), (-27, -13), (-34, -14), (-41, -15), (-14, -19), (-24, -21), (-34, -24)]):
        if inside(WALL, [(px, pz)])[0] and to_wall(px, pz) > 1.6 and not (far and k % 2):
            cypress(m, px, top(px, pz) - .1, pz, 1.5 + .25 * (k % 3), k, far)
    print("  Boden %d, Mauer %d, Platz und Teich %d, Baeume %d Dreiecke" % (ground, walled - ground, court - walled, m.count() - court))
    return m


# ---------------------------------------------------------------- Eingang
SPRING, CROWN, TUNNEL = 7.6, 9.5, -38.0


def bow(e, n):
    """Torbogen in (z, y): senkrecht bis SPRING, darueber ein flacher Bogen. e: Abstand nach aussen ab LANE."""
    wide, top = LANE + e, CROWN + e - SPRING
    return [(-wide, 0)] + [(-wide * cos(pi * k / n), SPRING + top * sin(pi * k / n)) for k in range(n + 1)] + [(wide, 0)]


def moulding(m, prof, tones, n, mirror=1):
    """Zierrahmen um den Bogen: prof = [(nach aussen, x)], tones f(k) fuer Karos."""
    rows = [[(x, y, z) for z, y in bow(e, n)] for e, x in prof]
    for r0, r1, tone in zip(rows, rows[1:], tones):
        if callable(tone):
            for k in range(len(r0) - 1):
                cells = 6 if k in (0, len(r0) - 2) else 1
                for c in range(cells):
                    on = lambda r, t: tuple(lerp(u, v, t) for u, v in zip(r[k], r[k + 1]))
                    m.poly([on(r0, c / cells), on(r0, (c + 1) / cells), on(r1, (c + 1) / cells), on(r1, c / cells)], tone(k + c))
        else:
            m.sheet([r0, r1], tone)


def gate(far):
    m = Ar("arenaGate" + ("~" if far else ""))
    n = 8 if far else 14
    # Boden der Einfahrt: bis an die Kante der Strecke (quer -FRONT), Stellen wie dort
    rim = [C.spot(a + (b - a) * j / 50, -FRONT) for a, b in SECTORS[10:] for j in range(50)]
    rim = [p for p in rim if p[0] > -75]
    line = []
    for p, q in zip(rim, rim[1:]):
        for z in (LANE, LANE - .3, LANE - .5, .1, -.1, -LANE + .5, -LANE + .3, -LANE):
            if (p[1] - z) * (q[1] - z) <= 0 and p[1] != q[1]:
                line.append((lerp(p[0], q[0], (z - p[1]) / (q[1] - p[1])), z))
        if abs(q[1]) < LANE:
            line.append(q)
    line = sorted({(round(x, 4), round(z, 4)) for x, z in line}, key=lambda p: -p[1])
    xs = [0] + [-4 * k for k in range(1, 12)]
    for (x0, z0), (x1, z1) in zip(line, line[1:]):
        edge = LANE - .5 < (z0 + z1) / 2 < LANE - .3 or -LANE + .3 < (z0 + z1) / 2 < -LANE + .5
        mid = abs(z0 + z1) < .05 and abs(z0) < .11
        for k in range(len(xs)):
            a0, a1 = xs[k], xs[k]
            b0, b1 = (xs[k + 1], xs[k + 1]) if k + 1 < len(xs) else (x0, x1)
            pts = [(a0, FLOOR, z0), (a1, FLOOR, z1), (b1, FLOOR, z1), (b0, FLOOR, z0)]
            tone = LINE if edge or mid and k % 2 else [mx(TAR, SOOT, .12 + .08 * sin(p[0] * .8 + p[2]) + .15 * exp(-(abs(p[2]) - 1.6) ** 2)) for p in pts]
            m.poly(pts, tone)
    # Gepolsterte Seitenwaende vom Tor bis zur Strecke
    for g, s in enumerate((1, -1)):
        alley(m, s, cuts(-.6, EDGE[g], 4 if far else 2), far)
    # Tunnel: innen Samt, Lichtlinie, Nachtgewoelbe, Goldbogen
    bays = 8
    stops = [lerp(-1.0, TUNNEL, k / bays) for k in range(bays + 1)]
    arc = lambda e, x: [(x, y, z) for z, y in bow(e, n)][1:-1]
    for s in (-1, 1):
        m.bands([[(x, y, s * (LANE + .25)) for y in (.9, 3.1, 3.28, 5.4, SPRING)] for x in ((stops[0], stops[-1]) if far else stops)],
                [lambda j, k, p: dim(WINE, .35 - .3 * k), LAMP, lambda j, k, p: dim(NIGHT, .1 - .1 * k), lambda j, k, p: mx(NIGHT, (70, 84, 140), .5 * k)])
        if not far:  # Bullaugen mit Radnaben zwischen den Boegen
            for k in range(bays):
                x = (stops[k] + stops[k + 1]) / 2
                face = lambda r, d: [(x + r * cos(tau * e / 14), 5.1 + r * sin(tau * e / 14), s * (LANE + .25 - d)) for e in range(15)]
                m.sheet([face(1.05, 0), face(.98, .16), face(.80, .16), face(.74, .04)], GOLD)
                m.sheet([face(.74, .04), face(.30, .04)], lambda j, kk, p: mx(NIGHT, GLOW if k % 2 else AMBER, .95 if j == 0 else .45))
                m.poly(face(.30, .08)[:-1], GOLD)
    vault = lambda x: [(x, y, z) for z, y in bow(.25, n)][1:-1]
    m.sheet([vault(x) for x in ((stops[0], stops[-1]) if far else stops)], lambda j, k, p: mx((70, 84, 140), CREAM, .55 * sin(pi * k / n)))
    for k, x in enumerate(stops[1:-1] if not far else []):
        moulding(m, [(.25, x - .34), (.03, x - .26), (.03, x - .09), (.03, x + .09), (.03, x + .26), (.25, x + .34)], [DEEPGOLD, GOLD, LAMP if k % 2 else GLOW, GOLD, DEEPGOLD], n)
    # Aussenhaut: gestreifte Tonne wie die Tribuenendaecher
    shell = lambda x, e=1.5: [(x, y, z) for z, y in bow(e, n)]
    span = [lerp(-1.6, TUNNEL, k / bays) for k in range(bays + 1)]
    for k in range(bays):
        m.sheet([shell(span[k]), shell(span[k + 1])], lambda j, kk, p: dim(WINE if k % 2 else MARBLE, .35 * (1 - min(1, p[1] / 9))))
    if not far:
        for x in span[1:-1]:
            moulding(m, [(1.5, x - .2), (1.66, x - .1), (1.66, x + .1), (1.5, x + .2)], [DEEPGOLD, GOLD, DEEPGOLD], n)
    # Muendung zur Strecke
    x = TUNNEL
    if far:
        moulding(m, [(.05, x + .3), (.05, x - .3), (1.7, x - .3), (1.7, x + .3)], [GOLD, LAMP, GOLD], n)
    else:
        moulding(m, [(.25, x + .4), (.03, x + .25), (.03, x - .2), (.25, x - .34), (.42, x - .34), (.55, x - .2), (1.25, x - .2), (1.38, x - .36), (1.75, x - .36), (1.85, x - .1), (1.5, x + .3)],
                 [DEEPGOLD, GOLD, GOLD, LAMP, DEEPGOLD, lambda k: LINE if k % 2 else INK, DEEPGOLD, GOLD, GOLD, DEEPGOLD], n)
    # Portal zur Stadt
    k = n if far else 20
    if far:
        moulding(m, [(.03, -1.2), (.03, -.3), (.5, -.2), (1.0, -.1), (1.7, -.1), (1.8, -.6)], [GOLD, LAMP, MARBLE, lambda q: LINE if q % 2 else INK, GOLD], k)
    else:
        moulding(m, [(.25, -1.2), (.03, -1.0), (.03, -.62), (.16, -.52), (.30, -.52), (.38, -.40), (.44, -.12), (.62, -.03), (.90, -.03), (.98, -.14), (1.27, -.14), (1.56, -.14), (1.62, -.04), (1.80, -.04), (1.90, -.30)],
                 [DEEPGOLD, GOLD, DEEPGOLD, LAMP, DEEPGOLD, dim(MARBLE, .15), MARBLE, mx(MARBLE, CREAM, .5), DEEPGOLD, lambda q: LINE if q % 2 else INK, lambda q: INK if q % 2 else LINE, GOLD, GOLD, DEEPGOLD], k)
    # Giebel ueber dem Bogen: geschwungene Krone
    count = 8 if far else 24
    zs = [lerp(-7.3, 7.3, q / count) for q in range(count + 1)]
    crest = lambda z: 12.9 + 2.5 * exp(-(z / 2.9) ** 2) + .55 * smooth((abs(z) - 5.6) / 1.6)
    foot = lambda z: SPRING + (CROWN + 1.7 - SPRING) * max(0, 1 - (z / (LANE + 1.7)) ** 2) ** .5 if abs(z) < LANE + 1.7 else SPRING
    front, rear = -.32, -1.5
    m.sheet([[(front, lerp(foot(z), crest(z), v), z) for v in (0, .5, 1)] for z in zs], lambda j, kk, p: mx(WINE, dim(WINE, .35), 1 - kk / 2))
    m.sheet([[(rear, foot(z), z), (rear, crest(z), z)] for z in zs], NIGHT)
    if far:
        m.sheet([[(front + .1, crest(z) - .2, z), (-.9, crest(z) + .3, z), (rear - .1, crest(z) - .2, z)] for z in zs], GOLD)
    else:
        m.bands([[(front, crest(z) - .55, z), (front + .05, crest(z) - .5, z), (front + .05, crest(z) - .36, z), (front + .16, crest(z) - .28, z), (front + .2, crest(z) - .02, z), (-.9, crest(z) + .26, z), (rear - .15, crest(z) - .05, z), (rear, crest(z) - .3, z)] for z in zs],
                [DEEPGOLD, GLOW, DEEPGOLD, GOLD, mx(GOLD, CREAM, .3), GOLD, DEEPGOLD])
        for q in range(1, count, 2):  # Gluehbirnen auf der Krone
            z = zs[q]
            blob(m, (-.75, crest(z) + .38, z), .17, LAMP, 6, 3, 1, 0)
    # Gefluegeltes Rad
    cy = 13.25
    ring = lambda r, x, c=28: [(x, cy + r * sin(tau * e / c), r * cos(tau * e / c)) for e in range(c + 1)]
    if far:
        m.sheet([ring(1.35, -.2, 10), ring(.95, -.12, 10), ring(.3, -.2, 10)], lambda j, kk, p: GOLD if j < 2 else LAMP)
    else:
        m.sheet([ring(1.42, -.32), ring(1.38, -.14), ring(1.22, -.06), ring(1.04, -.12), ring(.98, -.28)], lambda j, kk, p: GOLD if j in (1, 2, 3) else DEEPGOLD)
        m.poly(ring(.99, -.27)[:-1], NIGHT)
        for q in range(5):
            a = pi / 2 + tau * q / 5
            on = lambda r, d, x: (x, cy + r * sin(a) + d * cos(a), r * cos(a) - d * sin(a))
            m.sheet([[on(r, -w, -.24), on(r, -w * .5, -.12), on(r, w * .5, -.12), on(r, w, -.24)] for r, w in ((.2, .11), (1.0, .20))], CREAM)
        m.sheet([ring(.36, -.24, 12), ring(.30, -.08, 12), ring(.12, -.04, 12)], GOLD)
        m.poly(ring(.16, -.045, 12)[:-1], LAMP)
    for s in (-1, 1):  # drei Federn je Seite
        for q in range(3):
            pts, cells = [], 3 if far else 7
            for e in range(cells + 1):
                t = e / cells
                z = s * (1.45 + (3.3 - .75 * q) * t)
                y = cy + .55 - .52 * q + .62 * sin(t * 1.9) * (1 - .25 * q) - .25 * t
                w = .24 * (1 - t ** 3) * (1 + .6 * t) + .02
                pts.append([(front - .01, y - w, z), (-.10, y - w * .2, z), (front - .01, y + w, z)])
            m.sheet(pts, lambda j, kk, p: mx(GOLD, CREAM, .35 * (kk == 1) + .25 * q * .5) if kk else DEEPGOLD)
    # Zwei Tuerme mit Kuppeln, Karoband und Fahnen
    for s in (-1, 1):
        r, cx, cz = 1.86, -1.92, s * 8.55
        k = 8 if far else 20
        check = lambda p: (lambda q: LINE if (q + p) % 2 else INK)
        if far:
            m.turn((cx, 0, cz), [(r, 0), (r, 1.0), (r * .92, 1.2), (r * .92, 11.6), (r, 11.8), (r, 13.0), (r, 13.2), (r * .86, 14.6), (r * .5, 15.8), (0, 16.5)], k, [INK, GOLD, MARBLE, GOLD, check(0), LAMP, NIGHT, NIGHT, NIGHT])
            m.turn((cx, 0, cz), [(.07, 16.3), (.07, 19.2)], 4, [GOLD])
            m.poly([(cx, 19.1, cz), (cx, 17.9, cz), (cx, 18.0, cz + s * 2.0), (cx, 18.9, cz + s * 2.0)], LINE)
            continue
        prof = [(r, 0), (r, .8), (r * .97, .95), (r * .97, 1.07), (r * .99, 1.2), (r * .90, 1.45), (r * .88, 5.9), (r * .96, 6.05), (r * .96, 6.3), (r * .88, 6.45), (r * .86, 11.3), (r * .97, 11.55), (r * .99, 11.8), (r * .93, 11.9),
                (r * .93, 12.5), (r * .93, 13.1), (r * .99, 13.2), (r, 13.45), (r * .9, 13.55), (r * .9, 13.72), (r * .96, 13.85), (r * .93, 14.5), (r * .78, 15.3), (r * .52, 15.95), (r * .22, 16.35), (.14, 16.5), (.10, 16.9)]
        m.turn((cx, 0, cz), prof, k, [INK, DEEPGOLD, GLOW, GOLD, dim(MARBLE, .2), MARBLE, GOLD, GOLD, GOLD, MARBLE, GOLD, GOLD, DEEPGOLD, check(0), check(1), GOLD, GOLD, DEEPGOLD, LAMP, DEEPGOLD] + [lambda q: GOLD if q % 5 == 0 else NIGHT] * 4 + [GOLD, GOLD])
        for level, (y0, y1) in enumerate(((2.3, 4.7), (7.4, 9.9))):  # leuchtende Bogenfenster
            for q in range(5):
                a = (q - 2) * .62 + (.0 if s > 0 else 0)
                on = lambda u, y, d=0.0: (cx + (r * .90 + d) * cos(a + u), y, cz + (r * .90 + d) * sin(a + u))
                arch = lambda g, d: [on(-.17 - g, y0 - g, d)] + [on(-(.17 + g) * cos(pi * e / 6), y1 + (.32 + g) * sin(pi * e / 6), d) for e in range(7)] + [on(.17 + g, y0 - g, d)]
                m.poly(arch(0, .02), AMBER if (q + level) % 2 else mx(NIGHT, GLOW, .55))
                m.sheet([arch(0, .02), arch(.06, .07), arch(.11, -.03)], GOLD)
        m.turn((cx, 0, cz), [(.07, 16.8), (.06, 20.2)], 6, [GOLD])
        blob(m, (cx, 20.35, cz), .22, LAMP, 7, 4, 1, 1)
        cloth = [[(cx + .28 * sin(e * .9) * e / 7, 20.05 - 1.35 * v / 3 - .05 * e, cz + s * (.06 + .36 * e)) for v in range(4)] for e in range(8)]
        for e in range(7):  # wehende Zielflagge
            for v in range(3):
                m.poly([cloth[e][v], cloth[e + 1][v], cloth[e + 1][v + 1], cloth[e][v + 1]], LINE if (e + v) % 2 else INK)
    return m


# ---------------------------------------------------------------- Kleinteile
def gantry():
    m = Ar("arenaGantry")
    for s in (-1, 1):  # Saeulen zwischen 8,2 und 9,6
        r, x = .62, s * 8.9
        prof = [(.70, 0), (.70, .35), (.64, .45), (.64, .55), (.56, .65), (.52, 2.2), (.60, 2.3), (.60, 2.5), (.50, 2.6), (.48, 5.6), (.62, 5.85), (.68, 6.2), (.68, 6.45)]
        m.turn((x, 0, 0), prof, 16, [INK, GOLD, GLOW, GOLD, lambda q: LINE if (q // 2) % 2 else INK, GOLD, GOLD, GOLD, dim(WINE, .05), GOLD, GOLD, GOLD])
        m.turn((x, 0, 0), [(.68, 6.45), (.66, 7.1), (.40, 7.62), (0, 7.8)], 16, [GOLD, NIGHT, NIGHT])
    # Balken: weicher Querschnitt, Karoband vorn und hinten, Lichtband oben und unten
    n = 16
    ring = [(6.4, -.30), (6.42, -.42), (6.56, -.50), (6.66, -.46), (6.74, -.46), (7.05, -.46), (7.36, -.46), (7.44, -.50), (7.62, -.46), (7.72, -.28)]
    swellz = lambda x: 1 + .15 * (1 - (x / 8.4) ** 2)
    arch = lambda x, y: y + (.26 * (1 - (x / 8.4) ** 2) if y > 7.4 else 0)
    xs = [lerp(-8.35, 8.35, k / n) for k in range(n + 1)]
    for s in (1, -1):
        rows = [[(x, arch(x, y), s * z * swellz(x)) for y, z in ring] for x in xs]
        m.bands(rows, [DEEPGOLD, GOLD, DEEPGOLD, GLOW if s > 0 else LAMP, None, None, DEEPGOLD, GOLD, mx(GOLD, CREAM, .3)])
        for k in range(n):
            for v in (4, 5):
                m.poly([rows[k][v], rows[k + 1][v], rows[k + 1][v + 1], rows[k][v + 1]], LINE if (k + v) % 2 else INK)
    m.sheet([[(x, 6.4, .30 * swellz(x)), (x, 6.4, -.30 * swellz(x))] for x in xs], INK)
    m.sheet([[(x, arch(x, 7.72), .28 * swellz(x)), (x, arch(x, 7.72), -.28 * swellz(x))] for x in xs], MARBLE)
    # Ampelgehaeuse mit drei leeren Fassungen nach -z: Oeffnung 1,2 x 1,2, Mitte y 5,6

    def square(cx, half, z, rad, q=3):
        out = []
        for a0, sx, sy in ((0, 1, 1), (1, -1, 1), (2, -1, -1), (3, 1, -1)):
            for e in range(q + 1):
                a = pi / 2 * (a0 + e / q)
                out.append((cx + sx * (half - rad) + rad * cos(a), 5.6 + sy * (half - rad) + rad * sin(a), z))
        return out + out[:1]

    for k in (-1, 0, 1):
        x = 1.5 * k
        m.sheet([square(x, .66, .34, .3), square(x, .745, .24, .28), square(x, .745, -.52, .24), square(x, .72, -.72, .2), square(x, .64, -.74, .17), square(x, .60, -.62, .15), square(x, .60, -.02, .15)],
                lambda j, kk, p: (dim(INK, .2), INK, GOLD, GOLD, GOLD, RUBBER, RUBBER)[j])
        m.poly(square(x, .60, -.02, .15)[:-1], dim(INK, .4))
        m.poly(square(x, .66, .34, .3)[:-1], dim(INK, .1))
    for x in (-1.5, 0, 1.5):
        m.turn((x, 0, 0), [(.11, 6.2), (.11, 6.5)], 6, [GOLD])
    return m


def light(far):
    m = Ar("arenaLight" + ("~" if far else ""))
    n = 5 if far else 12
    if far:
        m.turn((0, 0, 0), [(.42, 0), (.20, 1.2), (.13, 13.9), (0, 14.3)], n, [INK, INK, GOLD])
    else:
        m.turn((0, 0, 0), [(.62, 0), (.62, .22), (.50, .32), (.50, .42), (.34, .6), (.26, 1.6), (.22, 6.0), (.30, 6.1), (.30, 6.3), (.20, 6.4), (.13, 13.3), (.22, 13.4), (.22, 13.6), (0, 14.0)], n,
               [INK, GOLD, GLOW, GOLD, NIGHT, NIGHT, GOLD, GOLD, GOLD, NIGHT, GOLD, GOLD, GOLD])
        m.sheet([[(x + w * .0, y + .07 * cos(tau * e / 6), .07 * sin(tau * e / 6)) for e in range(7)] for x, y, w in ((0, 13.5, 0), (-.35, 14.15, 0), (-.85, 14.3, 0))], GOLD)
    # Lampenfeld: gewoelbte Schale, zur Strecke (-x) und nach unten gerichtet
    a = .55  # Neigung
    at = lambda u, v, d: (-1.2 - cos(a) * d + sin(a) * u, 14.2 - sin(a) * d + cos(a) * u * -1 + 0, v)

    def frame(hu, hv, rad, d, q):
        out = []
        for a0, su, sv in ((0, 1, 1), (1, -1, 1), (2, -1, -1), (3, 1, -1)):
            for e in range(q + 1):
                t = pi / 2 * (a0 + e / q)
                out.append(at(su * (hu - rad) + rad * cos(t), sv * (hv - rad) + rad * sin(t), d))
        return out + out[:1]

    q = 1 if far else 3
    shape = [(.45, 1.2, .3, -.34), (.72, 1.65, .3, -.12), (.74, 1.68, .3, .12), (.62, 1.55, .24, .10)] if not far else [(.5, 1.3, .3, -.3), (.74, 1.68, .3, .1)]
    rows = [frame(hu, hv, rad, d, q) for hu, hv, rad, d in shape]
    m.sheet(rows, lambda j, k, p: NIGHT if j < 2 else GOLD)
    m.poly(rows[0][:-1], NIGHT)
    m.poly(rows[-1][:-1], LAMP if far else INK)
    if not far:
        for u in (-1, 1):
            for v in range(4):
                c = (u * .29, (v - 1.5) * .74)
                ring = lambda r, d: [at(c[0] + r * cos(tau * e / 10), c[1] + r * 1.2 * sin(tau * e / 10), d) for e in range(11)]
                m.sheet([ring(.27, .10), ring(.25, .2)], GOLD)
                m.poly(ring(.25, .17)[:-1], LAMP if (u + v) % 2 else CREAM)
    return m


def box():
    """Startbox: leuchtende Buegel vorn und an den Seiten, hinten offen, Pfeile in Fahrtrichtung."""
    m = Ar("raceBox")
    wide, long_, rad = 1.60, 2.50, .62
    path = [(-wide, -long_)] + [(-wide, lerp(-long_, long_ - rad, t)) for t in (.33, .66)]
    path += [(-wide + rad - rad * cos(pi / 2 * k / 6), long_ - rad + rad * sin(pi / 2 * k / 6)) for k in range(7)]
    path = path + [(-x, z) for x, z in reversed(path)]

    def strip(pts, form, tones):
        rows = []
        for i, p in enumerate(pts):
            a, b = pts[max(0, i - 1)], pts[min(len(pts) - 1, i + 1)]
            d = math.hypot(b[0] - a[0], b[1] - a[1])
            nx, nz = (b[1] - a[1]) / d, -(b[0] - a[0]) / d
            rows.append([(p[0] + nx * o, y, p[1] + nz * o) for o, y in form])
        m.bands(rows, tones)

    strip(path, [(-.10, .010), (-.07, .040), (.05, .045), (.085, .030), (.14, .030), (.17, .010)], [MINT, MINT, GOLD, GLOW, GOLD])
    for s in (-1, 1):  # Einfahrt: runde Enden
        m.turn((s * wide, 0, -long_), [(.10, .01), (.08, .045), (0, .05)], 10, [GOLD, GOLD])
    for k in range(3):
        z, size = -1.15 + 1.05 * k, .78 + .10 * k
        tip = [(-size, z - .30), (-size * .5, z + .08), (-size * .12, z + .36), (size * .12, z + .36), (size * .5, z + .08), (size, z - .30)]
        strip(tip, [(-.17, .010), (-.13, .034), (.13, .034), (.17, .010)], [MINT, (GLOW if k == 2 else MINT), MINT])
    return m


# ---------------------------------------------------------------- Besucher aus der Ferne
def read(path):
    data = open(path, "rb").read()
    count, = struct.unpack_from("<i", data, 0)
    offset, result = 4, {}
    for _ in range(count):
        name = data[offset:offset + 16].rstrip(b"\0").decode("ascii")
        n, k = struct.unpack_from("<ii", data, offset + 16)
        offset += 24
        points = [struct.unpack_from("<3f4B", data, offset + 16 * i) for i in range(n)]
        offset += 16 * n
        result[name] = (points, struct.unpack_from("<%di" % k, data, offset))
        offset += 4 * k
    return result


def pieces(points, tris):
    """Zusammenhaengende Teile eines Modells."""
    key = {}
    weld = [key.setdefault((round(p[0], 3), round(p[1], 3), round(p[2], 3)), len(key)) for p in points]
    root = list(range(len(key)))

    def find(i):
        while root[i] != i:
            root[i] = root[root[i]]
            i = root[i]
        return i

    for t in tris:
        a = find(weld[t[0]])
        for k in t[1:]:
            root[find(weld[k])] = a
    out = {}
    for t in tris:
        out.setdefault(find(weld[t[0]]), []).append(t)
    return list(out.values())


EYES = {"ladyBelle": (.58, .66, 2.05, .9), "ladyMini": (.54, .78, 1.62, 1.0)}  # wie BodyOf in World/Fernlicht.CarPlanet.cs
CAR_EYE = (.6, .6, 2.1, .86)


def fan(name, source):
    """Wagen als Huelle: Hoehe und Farbe werden vom Fernmodell abgetastet, Augen und Raeder neu gesetzt."""
    m = Ar("fan_" + name)
    points, flat = source
    tris = [flat[i:i + 3] for i in range(0, len(flat), 3)]
    body, extra = [], []
    for part in pieces(points, tris):
        ys = [points[k][1] for t in part for k in t]
        xs = [points[k][0] for t in part for k in t]
        zs = [points[k][2] for t in part for k in t]
        if min(ys) > .92 and max(zs) - min(zs) < .8:
            extra.append((max(xs) - min(xs), part, (min(xs), max(xs), min(ys), max(ys), min(zs), max(zs))))
        elif max(ys) < .30 and max(xs) - min(xs) > 1 or max(abs(v) for v in xs) > 1.02 and max(xs) - min(xs) < .5 and max(ys) - min(ys) < .3:
            continue  # Lippen und Spiegel
        else:
            body += part
    tone = lambda t: tuple(sum(points[k][c] for k in t) / 3 for c in (3, 4, 5))
    tree_ = BVHTree.FromPolygons([Vector(p[:3]) for p in points], body)

    def ray(o, d):
        hit, _, i, _ = tree_.ray_cast(Vector(o), Vector(d))
        return (None, None) if hit is None else (hit, tone(body[i]))

    zs = [points[k][2] for t in body for k in t]
    z0, z1 = min(zs) + .05, max(zs) - .10
    cuts_ = [z0, lerp(z0, z1, .10), lerp(z0, z1, .22), lerp(z0, z1, .36), lerp(z0, z1, .50), lerp(z0, z1, .62), lerp(z0, z1, .74), lerp(z0, z1, .88), z1]
    xs = [0, .36, .66, .90]
    wide = lambda z: max([abs(ray((s * 2, y, z), (-s, 0, 0))[0][0]) for y in (.42, .55, .68) for s in (1,) if ray((s * 2, y, z), (-s, 0, 0))[0]] or [.8])
    hull = []
    for z in cuts_:
        w = min(1.02, wide(z))
        row = []
        for f in xs:
            hit, _ = ray((f * w, 3, z), (0, -1, 0))
            row.append((f * w, hit[1] if hit else .45))
        row.append((w, min(.58, row[-1][1])))
        row.append((w * .94, .22))
        hull.append(row)
    for s in (1, -1):
        for j in range(len(cuts_) - 1):
            zm = (cuts_[j] + cuts_[j + 1]) / 2
            for k in range(5):
                if k == 3:
                    continue
                quad = [(s * hull[a][b][0], hull[a][b][1], cuts_[a]) for a, b in ((j, k), (j, k + 1 if k < 2 else 4 if k == 2 else 5), (j + 1, k + 1 if k < 2 else 4 if k == 2 else 5), (j + 1, k))]
                if k < 4:
                    u = [(hull[j][k][0] + hull[j][min(k + 1, 3)][0]) / 2, (hull[j + 1][k][0] + hull[j + 1][min(k + 1, 3)][0]) / 2]
                    _, c = ray((s * sum(u) / 2, 3, zm), (0, -1, 0))
                else:
                    wheel = any(abs(zm - q) < .30 for q in (1.35, -1.35))
                    _, c = ray((s * 2, .50, zm), (-s, 0, 0)) if not wheel else ray((s * 2, .74, zm), (-s, 0, 0))
                m.poly(quad, c or (60, 64, 84))
        for j, d in ((0, 1), (-1, -1)):  # Heck und Bug
            _, c = ray((s * .3, .5, 4 * -d), (0, 0, d))
            z = cuts_[j]
            m.poly([(0, hull[j][0][1], z), (s * hull[j][2][0], hull[j][2][1], z), (s * hull[j][4][0], hull[j][4][1], z), (s * hull[j][5][0], .22, z), (0, .2, z)], c or (60, 64, 84))
        for z in (1.35, -1.35) if name != "ladyMini" else (1.02, -1.02):
            r, x = .36, s * 1.0 * min(1, wide(z) + .02)
            ring = [(x, .36 + r * sin(tau * e / 7), z + r * cos(tau * e / 7)) for e in range(7)]
            m.poly(ring, (26, 30, 44))
            m.poly([(x + s * .02, .36 + .2 * sin(tau * e / 5), z + .2 * cos(tau * e / 5)) for e in range(5)], (196, 204, 212))
    for w, part, (x0, x1, y0, y1, z0, z1) in sorted(extra, key=lambda e: -e[0])[:1]:
        if w > 1.2:  # Heckfluegel
            c = tone(max(part, key=lambda t: max(points[k][1] for k in t)))
            zm = (z0 + z1) / 2
            m.poly([(x0, y1 - .04, zm - .16), (x1, y1 - .04, zm - .16), (x1, y1 - .10, zm + .16), (x0, y1 - .10, zm + .16)], c)
            m.poly([(x0, y1 + .04, zm - .17), (x1, y1 + .04, zm - .17), (x1, y1 - .12, zm - .17), (x0, y1 - .12, zm - .17)], c)
            for s in (-1, 1):
                m.poly([(s * .46, y1, zm), (s * .54, y1, zm), (s * .54, .8, zm + .1), (s * .46, .8, zm + .1)], (40, 44, 62))
        elif name.startswith("lady"):  # Schleife
            m.poly([(x0, y1, z0), (x1, y0, z1), (x1, y1, z1), (x0, y0, z0)], tone(part[0]))
    ex, ey, ez, size = EYES.get(name, CAR_EYE)
    r = .25 * size
    for s in (-1, 1):
        ball = lambda q, f, d, a0=0.0, a1=tau, off=(0, 0): [(s * ex + off[0] + q * cos(lerp(a0, a1, e / f)), ey + off[1] + q * sin(lerp(a0, a1, e / f)), ez + d) for e in range(f + (a1 - a0 < 6))]
        m.poly(ball(r, 7, .10), (250, 250, 246))
        m.poly(ball(r * .50, 5, .13, off=(-s * .03, -.03)), (40, 92, 150))
        m.poly(ball(r * 1.1, 4, .15, .12, pi - .12), (236, 190, 150))
    return m


# ---------------------------------------------------------------- Pruefen und Schreiben
LIMITS = {"arenaLand": 14000, "arenaLand~": 2800, "arenaGate": 12000, "arenaGate~": 2400, "arenaGantry": 3000, "arenaLight": 900, "arenaLight~": 120, "raceBox": 600}


def budget(name):
    if name in LIMITS:
        return LIMITS[name]
    if name.startswith("fan_"):
        return 250
    far = .2 if name.endswith("~") else 1
    if name.startswith("arenaTrack"):
        return 5000 * far
    return (7000 if STANDS[int(name.rstrip("~")[10:])][3] == 5 else 4500) * far


def measure(xz):
    """Querablage vieler Punkte, wie Project im Spiel."""
    best, _ = nearest(xz)
    off = []
    for (x, z) in xz:
        d = np.linalg.norm(POINTS - (x, z), axis=1)
        w = int(d.argmin()) * C.step
        for _ in range(4):
            px, pz, dx, dz = C.frame(w)
            w += (x - px) * dx + (z - pz) * dz
        px, pz, dx, dz = C.frame(w)
        off.append((x - px) * dz - (z - pz) * dx)
    return np.array(off)


def check(m):
    """Masse, Ursprung und Dreiecke. Fehler brechen den Bau ab."""
    low, high = ([f(p[k] for p in m.v) for k in range(3)] for f in (min, max))
    n = m.count()
    print("%-15s %6d/%5d  x %8.2f..%8.2f  y %6.3f..%6.3f  z %8.2f..%8.2f" % (m.name, n, budget(m.name), low[0], high[0], low[1], high[1], low[2], high[2]))
    bad = []
    if n > budget(m.name):
        bad.append("zu viele Dreiecke")
    if len(m.name) > 15:
        bad.append("Name zu lang")
    big = m.name.startswith("arena") and m.name.rstrip("~") not in ("arenaGantry", "arenaLight")
    if big and high[0] > 1e-4:
        bad.append("ragt in die Stadt")
    if m.name.startswith("arenaTrack"):
        off = measure([(p[0], p[2]) for p in m.v])
        if abs(off).max() > FRONT + .02:
            bad.append("quer %.3f" % abs(off).max())
        for p, o in zip(m.v, off):
            if abs(o) < 7.9 and p[1] > .0605:
                bad.append("hoch auf der Strecke: %s quer %.2f" % (p, o))
                break
            if o < -6.8 and abs(p[2]) < LANE - .01 and p[0] > LANE_END and p[1] > .0605:
                bad.append("hoch in der Einfahrt: %s" % (p,))
                break
    if m.name.startswith("arenaGate"):
        for p in m.v:
            if abs(p[2]) < LANE - .001 and FLOOR + .001 < p[1] < 7.5 and p[0] > EDGE[0]:
                bad.append("in der Durchfahrt: %s" % (p,))
                break
    if m.name.startswith("arenaLand"):
        inner = [p for p in m.v[:m.ground] if p[1] < .012 and inside(WALL, [(p[0], p[2])])[0] and to_wall(p[0], p[2]) > 1]
        if inner:
            bad.append("Boden zu tief: %s" % (inner[0],))
    return [m.name + ": " + b for b in bad]


def build():
    made = []
    for far in (False, True):
        made += [track(i, far) for i in range(len(SECTORS))] + [stand(i, far) for i in range(len(STANDS))]
        made += [land(far), gate(far), light(far)]
    made += [gantry(), box()]
    cars = {}
    for file in ("RunningGear", "VehicleModels", "CityFunModels"):
        cars.update(read(os.path.join(RESOURCES, file + ".bytes")))
    for name in ["trim%d" % k for k in range(12)] + ["sportCar", "superCar", "luxCar", "ladyBelle", "ladyMini"]:
        made.append(fan(name, cars[name + "~"]))
    return made


def show():
    """Nur mit Fenster: die fertige Arena kurz zeigen, dann Blender beenden."""
    for o in bpy.data.objects:
        o.hide_set(o.name.endswith("~") or not o.name.startswith("arena") or o.name in ("arenaGantry", "arenaLight"))
    for area in bpy.context.screen.areas:
        if area.type == "VIEW_3D":
            space = area.spaces.active
            space.clip_end = 3000
            space.shading.color_type = "VERTEX"
            view = space.region_3d
            view.view_location, view.view_distance = (-230, 110, 0), 420
            from mathutils import Euler
            view.view_rotation = Euler((.95, 0, .5)).to_quaternion()
    bpy.app.timers.register(lambda: bpy.ops.wm.quit_blender() and None, first_interval=3)


if __name__ == "__main__":
    for old in list(bpy.data.objects):
        bpy.data.objects.remove(old)
    models = build()
    faults = [f for m in models for f in check(m)]
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    for f in faults:
        print("FEHLER", f)
    if faults and not args:
        raise RuntimeError("%d Fehler, siehe oben" % len(faults))
    lumen.save(args[0] if args else os.path.join(RESOURCES, "ArenaWorld.bytes"), [m.build() for m in models])
    if not bpy.app.background:
        show()
