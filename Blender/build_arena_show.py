"""Baut die Inszenierung der Arena (KI-Plan 06) und schreibt Unity/Assets/Resources/ArenaShow.bytes.

blender --factory-startup -noaudio --python-exit-code 3 --python Blender/build_arena_show.py [-- ausgabe.bytes]

Mit Fenster zeigt das Skript alle Modelle kurz nebeneinander und schliesst Blender wieder, mit --background laeuft es still.

Jubelnde Besucher, Fahnen, Schilder, Snack-Wagen, Kameradrohne, Grossbildschirm, Kanzel, Moderator, Konfetti. Gezeichnet in
Unity/Assets/Scripts/World/Fernlicht.ArenaShow.cs und Fernlicht.ShowScreen.cs, die Lagen von Augen, Propellern, Linse und
Bildflaeche stehen dort und muessen zu den Zahlen hier passen. Achsen wie im Spiel: x rechts, y oben, z vorne.
Fernmodelle ("~") baut dieselbe Funktion mit grober Teilung. Helfer und Farben kommen aus build_arena_world.py.
"""
import math
import os
import random
import sys
from math import cos, pi, sin, tau

import bpy
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
sys.dont_write_bytecode = True
import lumen  # noqa: E402
from build_arena_world import AMBER, CREAM, DEEPGOLD, GLOW, GOLD, INK, LAMP, MARBLE, MINT, NIGHT, RED, RUBBER, STEEL, WINE, Ar, cr, dim, lerp, mx, smooth  # noqa: E402

PINK, VIOLET, PEARL, WHITE = (255, 128, 172), (150, 104, 224), (246, 238, 230), (252, 250, 246)
SEA, SKYBLUE, IRIS, MOUTH = (78, 206, 172), (96, 140, 196), (48, 104, 168), (96, 20, 44)
TONGUE, CHEEK, FOAM = (240, 104, 124), (255, 146, 150), (255, 250, 236)
WAFFLE, DOUGH, CORN = (226, 158, 84), (224, 160, 92), (255, 224, 128)
SHINY = (LAMP, GLOW, AMBER, WHITE, CORN)


# ---------------------------------------------------------------- Werkzeuge
def plan(n, e, known={}):
    """Gerundetes Rechteck (x, z) von -1 bis 1, gleichmaessig geteilt, links wie rechts gleich. Beginnt vorne."""
    if (n, e) not in known:
        power = lambda v: math.copysign(abs(v) ** e, v)
        dense = [(power(sin(pi * k / 720)), power(cos(pi * k / 720))) for k in range(721)]
        way = [0.0]
        for p, q in zip(dense, dense[1:]):
            way.append(way[-1] + math.dist(p, q))
        right, j = [], 0
        for k in range(n // 2):
            while way[j] < way[-1] * (k + .5) / (n // 2):
                j += 1
            right.append(dense[j])
        known[n, e] = right + [(-x, z) for x, z in reversed(right)]
    return known[n, e]


def inset(pts, d):
    """Umriss um d nach innen versetzt."""
    area = sum(p[0] * q[1] - q[0] * p[1] for p, q in zip(pts, pts[1:] + pts[:1]))
    s, out = math.copysign(1, area), []
    for i, p in enumerate(pts):
        a, b = pts[i - 1], pts[(i + 1) % len(pts)]
        u, v = Vector((p[0] - a[0], p[1] - a[1])).normalized(), Vector((b[0] - p[0], b[1] - p[1])).normalized()
        w = Vector((-u.y - v.y, u.x + v.x)) * s
        w = w.normalized() * (d / max(.55, w.length / 2)) if w.length > 1e-6 else w
        out.append((p[0] + w.x, p[1] + w.y))
    return out


def soft(pts, r, q=2):
    """Ecken eines Umrisses abrunden. r: Anteil der Kante, je Ecke oder fuer alle."""
    out = []
    for i, p in enumerate(pts):
        a, b = pts[i - 1], pts[(i + 1) % len(pts)]
        f = r[i] if isinstance(r, (list, tuple)) else r
        if not f:
            out.append(p)
            continue
        u, v = (lerp(p[0], a[0], f), lerp(p[1], a[1], f)), (lerp(p[0], b[0], f), lerp(p[1], b[1], f))
        for k in range(q + 1):
            t = k / q
            out.append(tuple((1 - t) ** 2 * u[c] + 2 * t * (1 - t) * p[c] + t * t * v[c] for c in (0, 1)))
    return out


class Sh(Ar):
    """Ar mit harten Farbflaechen, die nach unten weich dunkler werden (fade = unten, oben, Staerke)."""

    def __init__(s, name, far=False, fade=(0, 1, .30)):
        super().__init__(name + ("~" if far else ""))
        s.far, s.fade = far, fade

    def glaze(s, c, p):
        if c in SHINY:
            return c
        low, high, k = s.fade
        return dim(c, k * (1 - smooth((p[1] - low) / max(.01, high - low))))

    def face(s, pts, c):
        """Flaeche ohne doppelte Punkte. c: Farbe oder f(Punkt)."""
        keep = [p for i, p in enumerate(pts) if math.dist(p, pts[i - 1]) > 1e-5]
        if len(keep) > 2:
            s.poly(keep, [s.glaze(c(p) if callable(c) else c, p) for p in keep])

    def web(s, rows, tone, closed=False):
        """Netz aus Punktreihen. tone: Farbe oder f(Reihe, Spalte) -> Farbe, None laesst das Feld offen."""
        n = len(rows[0])
        for j in range(len(rows) - 1):
            for k in range(n if closed else n - 1):
                c = tone(j, k) if callable(tone) else tone
                if c is not None:
                    i = (k + 1) % n
                    s.face([rows[j][k], rows[j][i], rows[j + 1][i], rows[j + 1][k]], c)

    def pod(s, wide, rear, front, base, top, levels, n, e, tone, mid=(0, 0), turn=None):
        """Karosserie: waagerechte Umrisse uebereinander. levels = (Hoehe 0..1, Breite, Laenge), top, wide: Zahl oder f(z)."""
        zc, half = (rear + front) / 2, (front - rear) / 2
        get = lambda v, z: v(z) if callable(v) else v
        rows = []
        for v, sx, sz in levels:
            row = []
            for x, z in plan(n, e):
                zz = zc + half * z * sz
                p = (mid[0] + get(wide, zz) * x * sx, get(base, zz) + (get(top, zz) - get(base, zz)) * v, mid[1] + zz)
                row.append(turn(p) if turn else p)
            rows.append(row)
        s.web(rows, tone, True)
        return rows

    def lid(s, row, c):
        s.face(row, c)

    def spin(s, c, axis, prof, n, tones, a0=0.0, a1=tau, up=(0, 1, 0)):
        """Drehkoerper um eine beliebige Achse, prof = [(Radius, Weg auf der Achse)], je Streifen eine Farbe oder f(k)."""
        ax = Vector(axis).normalized()
        u = Vector(up) - ax * ax.dot(Vector(up))
        u = u.normalized() if u.length > .1 else ax.orthogonal().normalized()
        w, c = ax.cross(u), Vector(c)
        full = a1 - a0 > 6.2
        at = lambda r, d, k: tuple(c + ax * d + (u * cos(lerp(a0, a1, k / n)) + w * sin(lerp(a0, a1, k / n))) * r)
        for (r0, d0), (r1, d1), tone in zip(prof, prof[1:], tones):
            if tone is None:
                continue
            for k in range(n):
                i = (k + 1) % n if full else k + 1
                s.face([at(r0, d0, k), at(r0, d0, i), at(r1, d1, i), at(r1, d1, k)], tone(k) if callable(tone) else tone)

    def orb(s, c, r, tone, n=8, k=5):
        r = r if isinstance(r, tuple) else (r, r, r)
        rows = [[(c[0] + r[0] * cos(a) * sin(tau * i / n), c[1] + r[1] * sin(a), c[2] + r[2] * cos(a) * cos(tau * i / n)) for i in range(n)] for a in (-pi / 2 + pi * j / k for j in range(k + 1))]
        s.web(rows, tone, True)

    def pipe(s, path, r, tone, n=6, caps=True, flat=1.0):
        """Rohr durch die Punkte. r: Zahl oder f(0..1), tone: Farbe oder f(Stueck, Seite)."""
        path, u, rows = [Vector(p) for p in path], None, []
        for i, p in enumerate(path):
            d = (path[min(len(path) - 1, i + 1)] - path[max(0, i - 1)]).normalized()
            u = (d.orthogonal() if u is None else u - d * u.dot(d)).normalized()
            w, q = d.cross(u), r(i / (len(path) - 1)) if callable(r) else r
            rows.append([tuple(p + u * (q * cos(tau * k / n)) + w * (q * flat * sin(tau * k / n))) for k in range(n)])
        s.web(rows, tone, True)
        if caps:
            for row, j in ((rows[0], 0), (rows[-1], len(rows) - 2)):
                s.face(row, tone(j, 0) if callable(tone) else tone)

    def relief(s, pts, place, high, edge, side, top, bevel=.04):
        """Erhabenes Zeichen: Flanke side, Deckflaeche top. place(x, y, d) -> Punkt."""
        low, up = [place(x, y, 0) for x, y in pts], [place(x, y, high) for x, y in inset(pts, bevel)]
        s.web([low, up], side, True)
        s.face(up, top)

    def skin(s):
        """Alle bisherigen Flaechen als Haut, auf die drape Dinge legt."""
        s.hide = s.tree()

    def on(s, start, aim, lift=0.0):
        aim = Vector(aim).normalized()
        hit, normal, *_ = s.hide.ray_cast(Vector(start), aim, 20)
        if hit is None:
            return None
        n = normal if normal.dot(aim) < 0 else -normal
        return tuple(hit + (n * .5 - aim * .5) * lift)

    def drape(s, x, y, lift, reach=.6):
        """Punkt der Vorderseite bei (x, y)."""
        p = s.on((x, y, 9), (0, 0, -1), lift)
        if p is None:
            raise ValueError("%s: neben der Haut bei %.2f %.2f" % (s.name, x, y))
        return p


# ---------------------------------------------------------------- Gesichter und Haende
def star(r, inner=.52, n=5, turn=0.0):
    return [((r if k % 2 == 0 else r * inner) * sin(turn + pi * k / n), (r if k % 2 == 0 else r * inner) * cos(turn + pi * k / n)) for k in range(2 * n)]


def heart(r, n=16):
    """Herz mit Mitte bei (0, 0) und halber Breite r."""
    return [(r * sin(t) ** 3, r / 16 * (13 * cos(t) - 5 * cos(2 * t) - 2 * cos(3 * t) - cos(4 * t) + 2)) for t in (tau * (k + .0) / n for k in range(n))]


def grin(m, c, w, h, tone, far=False, teeth=True):
    """Weit offener, lachender Mund auf der Haut: wulstige Lippen, Zahnreihe oben, Zunge unten. c = (x, y) der oberen Mitte."""
    x0, y0 = c
    top = lambda q: y0 + .16 * h * q * q
    low = lambda q: y0 + .16 * h - 1.16 * h * (1 - abs(q) ** 2.4) ** .62 if abs(q) < 1 else y0 + .16 * h
    if far:
        qs = (-1, -.6, 0, .6, 1)
        z = max(m.drape(x0 + w * q * .8, y0 - v * h, .03)[2] for q in qs for v in (0, .3, .6, .9))
        at = lambda q, y, d: (x0 + w * q, y, z + d - .05 * q * q)
        m.face([at(q, top(q), 0) for q in qs] + [at(q, low(q), 0) for q in (.72, 0, -.72)], MOUTH)
        m.face([at(.84 * q, top(q) - .015 * (1 - q * q), .03) for q in (-1, 0, 1)] + [at(.66 * q, top(q) - .30 * h, .03) for q in (1, -1)], WHITE)
        return
    n = 8
    up = [(x0 + w * q, top(q)) for q in (-1 + 2 * k / n for k in range(n + 1))]
    dn = [(x0 + w * q, low(q)) for q in (sin(pi / 2 * t) for t in (1 - 2 * k / n for k in range(1, n)))]
    line = up + dn
    m.face([m.drape(x, y, .030) for x, y in line], MOUTH)
    m.face([m.drape(x0 + .60 * w * cos(a), y0 - .92 * h + .46 * h * sin(a) * (1 - .18 * (abs(cos(a)) < .2)), .042) for a in (pi * k / 8 for k in range(9))], TONGUE)
    if teeth:
        m.web([[m.drape(x0 + w * .90 * q, top(q) - .01, .046) for q in (-1, -.5, 0, .5, 1)], [m.drape(x0 + w * (.78 * q), top(q) - .27 * h * (1 - .35 * q * q), .052) for q in (-1, -.5, 0, .5, 1)]], WHITE)
    thick = .085 * h + .012
    rows = []
    out, inn = inset(line, -thick * 1.25), inset(line, thick * .55)
    for a, b, c_ in zip(out, line, inn):
        rows.append([m.drape(*a, .004), m.drape(lerp(a[0], b[0], .5), lerp(a[1], b[1], .5), .055), m.drape(*c_, .052), m.drape(*c_, .028)])
    m.web(rows + rows[:1], lambda j, k: (tone, mx(tone, WHITE, .28), dim(tone, .25))[k])


def eye(m, c, r, lid, far=False, lashes=False, look=(0, 0), slant=0.0):
    """Grosses eingebautes Auge nach +z mit Glanzpunkt und frohem Oberlid."""
    x, y, z = c
    if far:
        ring = lambda q, n, d, ox=0, oy=0: [(x + ox + q * cos(tau * (k + .5) / n), y + oy + q * sin(tau * (k + .5) / n), z + d) for k in range(n)]
        m.face(ring(r, 7, .05), WHITE)
        m.face(ring(r * .54, 5, .09, look[0] * r, look[1] * r), IRIS)
        m.face([(x + r * u, y + r * v, z + .10) for u, v in ((-.98, .56), (-.74, .88), (0, 1.14), (.74, .88), (.98, .56))], lid)
        m.face([(x - r * .9, y + r * .75, z + .09), (x + r * .9, y + r * .75, z + .09), (x + r * .4, y + r * .3, z - .45), (x - r * .4, y + r * .3, z - .45)], lid)
        return
    n = 12
    m.spin((x, y, z), (0, 0, 1), [(r * .5, -1.5 * r), (r * 1.08, -.55 * r), (r * 1.18, .05 * r), (r * 1.0, .10 * r)], n, [lid, lid, GOLD])
    ball = lambda q: (r * sin(q), r * .72 * cos(q))  # flacher Augapfel
    ax = Vector((look[0], look[1], 1)).normalized()
    m.spin((x, y, z), ax, [ball(q) for q in (1.52, 1.12, .60)], n, [WHITE, WHITE])
    m.spin((x, y, z), ax, [(ball(q)[0], ball(q)[1] + .006) for q in (.62, .34)], n, [IRIS])
    m.spin((x, y, z), ax, [(ball(.36)[0], ball(.36)[1] + .010), (0, r * .75)], n, [INK])
    m.spin((x - r * .17, y + r * .24, z + r * .70), ax, [(r * .13, 0), (0, .02)], 6, [WHITE])
    # Oberlid: Kugelschale, nur oben
    shell = lambda a, b: (x + r * 1.07 * cos(a) * cos(b), y + r * 1.07 * sin(b) + slant * cos(a) * r, z + r * .82 * sin(a) * cos(b))
    m.web([[shell(pi * k / 6, b) for k in range(7)] for b in (.52, .95, 1.5)], lid)
    if lashes:
        for k in (-1, 0, 1):
            s = 1 if x > 0 else -1
            a = Vector(shell(pi / 2 - s * (.55 + .42 * k), .54))
            d = Vector((s * (.55 + .30 * k), .62 - .12 * k, .45)).normalized() * r * .55
            m.face([tuple(a + Vector((-.022, 0, 0))), tuple(a + Vector((.022, 0, 0))), tuple(a + d)], INK)


# Fan-Schaumhand: dicker Zeigefinger buendig an der Daumenseite, daneben deutlich tiefer drei Knoechel
HAND = [(-.22, 0), (-.34, .10), (-.60, .22), (-.64, .36), (-.52, .44), (-.34, .38), (-.34, 1.00), (-.26, 1.11), (-.10, 1.11), (-.02, 1.00), (-.02, .55), (.08, .61), (.15, .53), (.23, .57), (.30, .48), (.38, .42), (.38, .14), (.24, 0)]
HAND_FAR = [(-.34, .06), (-.62, .32), (-.34, .42), (-.32, 1.10), (-.04, 1.10), (-.02, .56), (.36, .50), (.26, 0)]


def foam(m, c, size, tone, s=1, lean=0.0, far=False, face=CREAM):
    """Schaumhand mit erhobenem Zeigefinger, Ursprung am Handgelenk, Flaeche nach +z. s = -1 spiegelt."""
    thick = .15 * size
    at = lambda x, y, d: (c[0] + size * (s * x * cos(lean) + y * sin(lean)), c[1] + size * (y * cos(lean) - s * x * sin(lean)), c[2] + d)
    if far:
        ring = [[at(x, y, d) for x, y in HAND_FAR] for d in (thick * .7, -thick * .7)]
        m.web(ring, tone, True)
        for row in ring:
            m.face(row, mx(tone, WHITE, .16))
        return
    for d in (1, -1):
        m.relief(HAND, lambda x, y, h: at(x, y, d * h), thick, 0, tone, mx(tone, WHITE, .16), .075)
    # helle Manschette
    m.pipe([at(0, -.10, 0), at(0, .05, 0)], .31 * size, face, 7, False, .55)


def arm(m, path, r, tone, far=False, n=6):
    """Biegsamer Arm, leicht geringelt."""
    if far:
        for (a, b) in zip(path[::2], path[2::2]):
            m.face([(a[0] - r, a[1], a[2]), (a[0] + r, a[1], a[2]), (b[0] + r, b[1], b[2]), (b[0] - r, b[1], b[2])], tone)
        return
    steps = 7
    keys = [(k / (len(path) - 1), *p) for k, p in enumerate(path)]
    m.pipe([cr(keys, k / steps) for k in range(steps + 1)], r, lambda j, k: tone if j % 2 else mx(tone, WHITE, .5), n, False)


# ---------------------------------------------------------------- Jubelnde Besucher
def wheel(m, x, y, z, r, w, far, hub=GOLD, band=CREAM, n=12):
    s = 1 if x > 0 else -1
    if far:
        ring = lambda q, d, n_: [(x + s * (w + d), y + q * sin(tau * k / n_), z + q * cos(tau * k / n_)) for k in range(n_)]
        m.face(ring(r, 0, 7), RUBBER)
        m.face(ring(r * .6, .02, 5), band)
        return
    m.spin((x, y, z), (s, 0, 0), [(r * .86, -w), (r, .1 * w), (r * .86, w), (r * .62, w * 1.02), (r * .56, w * .72), (0, w * 1.15)], n, [RUBBER, RUBBER, band, hub, lambda k: hub if k % 2 else dim(hub, .5)])


def guard(m, x, y, z, r, w, tone, far, trim=GOLD):
    """Weicher Kotfluegel ueber dem Rad."""
    s, n = 1 if x > 0 else -1, 3 if far else 6
    form = [(-w, .05), (w * .55, .09), (w, .02)] if not far else [(-w, .05), (w, .05)]
    rows = [[(x + s * q, y + (r + g) * sin(a), z + (r + g) * cos(a)) for q, g in form] for a in (pi * (k / n * 1.04 - .02) for k in range(n + 1))]
    m.web(rows, lambda j, k: tone if k == 0 or far else trim)


LOOKS = [  # Lack, Zweitfarbe, Schal
    ((246, 176, 52), NIGHT, (NIGHT, CREAM)),
    (SEA, CREAM, (WINE, CREAM)),
    (PINK, CREAM, (NIGHT, AMBER)),
    (VIOLET, CREAM, (PINK, CREAM)),
]


def fan(i, far):
    """Jubelnder Wagen: 0 Sportwagen, 1 Limousine, 2 Cabrio, 3 runder Damenwagen."""
    m = Sh("fanJoy%d" % i, far, (.1, .9, .38))
    paint, second, scarf = LOOKS[i]
    rear, front, wide, hood, tail, belt, sq = [(-2.25, 2.15, .90, .74, .86, .80, .50), (-2.26, 2.13, .88, .86, .88, .92, .40), (-2.15, 2.1, .88, .80, .84, .86, .48), (-1.75, 1.7, .88, .92, .90, 1.0, .66)][i]
    keys = [(rear, tail * .86), (rear + .5, tail), (lerp(rear, front, .55), belt), (front - .7, hood), (front, hood * .84)]
    top = lambda z: cr(keys, z)[0]
    side = lambda z: wide * (1 - .07 * smooth((z - front + 1.0) / 1.0) - .05 * smooth((rear + .9 - z) / .9) - (.05 if i != 1 else 0) * math.exp(-(z / .7) ** 2))
    levels = [(0, .84, .93), (.12, .97, .99), (.20, 1, 1), (.50, 1, 1), (.58, .995, .995), (.84, .95, .975), (.95, .82, .93), (1.02, .50, .78), (1.05, 0, .45)]
    tones = [INK, INK if i != 3 else GOLD, paint, GOLD if i in (1, 3) else paint, paint, mx(paint, WHITE, .10), mx(paint, WHITE, .18), mx(paint, WHITE, .24)]
    if far:
        levels, tones = [(0, .9, .96), (.18, 1, 1), (.62, 1, 1), (.95, .84, .94), (1.04, 0, .5)], [INK, paint, mx(paint, WHITE, .1), mx(paint, WHITE, .2)]
    n = 12 if far else 22
    ring = plan(n, sq)
    stripe = lambda k: abs(ring[k][0] + ring[(k + 1) % n][0]) < .34  # Rennstreifen ueber die Mitte
    m.pod(side, rear, front, .17, top, levels, n, sq, lambda j, k: second if i == 0 and j >= len(tones) - 3 and stripe(k) else tones[j])
    # Kabine
    glass = lambda j: mx(NIGHT, (150, 214, 232), .30 + .22 * j)
    cab = [(-1.10, .72, .66, 1.16), (-1.42, .70, .70, 1.42), None, (-1.02, .62, .68, 1.50)][i]
    if cab:
        z0, z1, w, roof = cab
        nn = 8 if far else 18
        own = plan(nn, .62)

        def post(k):
            x, z = [(own[k][c] + own[(k + 1) % nn][c]) / 2 for c in (0, 1)]
            return abs(x) > .62 and abs(z) > .55 or abs(x) > .8 and abs(z + .05) < .16
        lev = [(0, 1.12, 1.06), (.16, 1.08, 1.0), (.50, 1, .90), (.82, .90, .74), (.94, .76, .62), (1, 0, .30)] if not far else [(0, 1.1, 1.05), (.14, 1.06, 1), (.84, .9, .72), (1, 0, .3)]
        c1 = mx(paint, WHITE, .12) if i != 1 else CREAM
        pick = (lambda j, k: c1 if j in (0, 3, 4) or post(k) else glass(j - 1)) if not far else (lambda j, k: glass(1) if j == 1 else c1)
        m.pod(w, z0, z1, lambda z: top(z) - .10, roof, lev, nn, .62, pick)
    else:  # Cabrio: dunkler Innenraum, Goldsaum, zwei Polstersitze, Rahmen der Scheibe
        nn = 8 if far else 16
        rows = [[(.62 * f * x, top(-.45 + .86 * f * z) * y + d, -.45 + .86 * f * z) for x, z in plan(nn, .6)] for f, y, d in ((1.14, 1, -.02), (1.10, 1, .085), (1.0, 1, .085), (.96, 1, .035), (0, 1, .030))]
        m.web(rows[::4] if far else rows, (lambda j, k: (CREAM, GOLD, WINE, dim(WINE, .55))[j]) if not far else dim(WINE, .3), True)
        for s in (-1, 1):
            if far:
                m.face([(s * .06, .9, -.75), (s * .48, .9, -.75), (s * .42, 1.28, -.82), (s * .12, 1.28, -.82)], CREAM)
                continue
            m.pod(.20, -.10, .10, .86, 1.30, [(0, 1, 1), (.6, 1, .95), (.9, .8, .8), (1, 0, .3)], 8, .6, lambda j, k: CREAM if j else RED, (s * .27, -.80))
        arch = [(-.66, .84, .42), (-.56, 1.20, .22), (0, 1.27, .17), (.56, 1.20, .22), (.66, .84, .42)]
        m.web([[p for p in arch], [(x * .92, lerp(y, .86, .96) if y > 1 else y, z + (.18 if y > 1 else 0)) for x, y, z in arch]], lambda j, k: glass(1 + k % 2))
        if not far:
            m.pipe(arch, .030, GOLD, 5)
    # Raeder
    r, axle = (.34, (1.38, -1.36)) if i < 3 else (.33, (1.02, -1.04))
    for s in (-1, 1):
        for z in axle:
            x = s * (side(z) - .07)
            wheel(m, x, r, z, r, .125, far, GOLD if i != 1 else STEEL, CREAM if i else GOLD, 12 if i == 3 else 11)
            guard(m, x, r, z, r, .155, paint if i != 1 else mx(paint, WHITE, .1), far, GOLD if i in (1, 3) else paint)
    m.skin()
    # Gesicht
    ey, ex, er = (.86, .54, .250) if i == 0 else (.97, .53, .245) if i == 1 else (.92, .54, .250) if i == 2 else (1.00, .45, .275)
    ez = front - (.24 if i != 3 else .30)
    for s in (-1, 1):
        eye(m, (s * ex, ey, ez), er, mx(paint, WHITE, .06), far, i in (2, 3), (-.10 * s, .10), .0)
        if far:
            continue
        px, py = s * (.68 if i != 3 else .60), .52 if i != 3 else .60
        mid = m.drape(px, py, .035)
        disc = [m.drape(px + .085 * cos(tau * k / 8), py + .065 * sin(tau * k / 8), .022) for k in range(8)]
        for k in range(8):
            m.face([disc[k], disc[(k + 1) % 8], mid], CHEEK if i != 2 else (236, 62, 110))
    grin(m, (0, (.58, .62, .58, .66)[i]), (.50, .48, .50, .42)[i], (.30, .32, .30, .34)[i], (WINE, (196, 58, 74), RED, (232, 64, 128))[i], far)
    # Schal quer ueber die Haube
    z = front - (.98 if i != 3 else .86)
    steps = 4 if far else 11
    rows = []
    for k in range(steps + 1):
        a = lerp(-.12, pi + .12, k / steps)
        d = Vector((cos(a), sin(a) * .9 + .04, 0))
        spots = [m.on(Vector((0, .42, zz)) + d * 3, -d, lift) for zz, lift in (((z - .13, .03), (z + .13, .03)) if far else ((z - .15, .01), (z - .11, .07), (z + .11, .07), (z + .15, .01)))]
        rows.append(spots)
    if all(all(q) for q in rows):
        m.web(rows, lambda j, k: scarf[j % 2])
    if not far:  # ein Ende flattert an der Seite
        x0 = side(z) + .055
        tip = [[(x0 + .035 * sin(j * 1.4) + .012 * j, .56 - .095 * j, z + zz - .05 * j) for zz in (-.10, .10)] for j in range(4)]
        m.web(tip, lambda j, k: scarf[(j + 1) % 2])
    # Arme mit Schaumhaenden
    for s in (-1, 1):
        zz = -.15 if i != 2 else -.30
        start = (s * (.70 if i != 2 else .46), (.95, 1.12, .95, 1.10)[i], zz)
        wrist = (s * .92, 1.74, zz + .10)
        arm(m, [start, (s * .90, start[1] + .10, zz + .02), (s * .98, 1.42, zz + .06), wrist, wrist][: 5 if far else 4], .060 if not far else .07, mx(paint, WHITE, .2), far, 5)
        foam(m, (wrist[0], wrist[1] + .03, wrist[2]), .72, (LOOKS[i][0] if i else (255, 206, 84)), s, s * .10, far, second)
    # Heck und Schmuck
    for s in (-1, 1):
        y = .60
        if far:
            m.face([(s * .40, y - .07, rear - .02), (s * .72, y - .07, rear + .03), (s * .72, y + .07, rear + .03), (s * .40, y + .07, rear - .02)], RED)
        else:
            m.spin((s * .55, y, rear + .06), (0, 0, -1), [(.13, 0), (.13, .07), (.10, .09), (0, .12)], 7, [GOLD, GOLD, RED])
    if i == 0:  # geschwungener Heckfluegel
        span = (-1, 0, 1) if far else (-1, -.9, -.45, 0, .45, .9, 1)
        wing = [[(q * .86, 1.16 + .05 * (1 - q * q) + (.08 if abs(q) == 1 else 0), zz) for zz in (-2.18, -1.86)] for q in span]
        m.web(wing, second)
        if not far:
            m.web([[(p[0], p[1] + .045, p[2]) for p in row] for row in wing], GOLD)
            m.web([[row[0], (row[0][0], row[0][1] + .045, row[0][2])] for row in wing], DEEPGOLD)
        for s in (-1, 1):
            m.face([(s * .50, .78, -1.95), (s * .50, .78, -1.72), (s * .50, 1.20, -1.92), (s * .50, 1.20, -2.12)], INK)
    if i == 3:  # Schleife auf dem Dach
        for s in (-1, 1):
            c = (0, 1.545, .05)
            loop = [(0, 0), (.16, .13), (.34, .15), (.38, 0), (.34, -.10), (.16, -.08)]
            if far:
                m.face([(c[0] + s * x, c[1] + y, c[2]) for x, y in (loop[0], loop[2], loop[4])], CREAM)
            else:
                m.relief(loop, lambda x, y, h: (c[0] + s * x, c[1] + y, c[2] + h), .07, 0, CREAM, mx(CREAM, PINK, .35), .03)
                m.relief(loop, lambda x, y, h: (c[0] + s * x, c[1] + y, c[2] - h), .07, 0, CREAM, mx(CREAM, PINK, .35), .03)
        if not far:
            m.orb((0, 1.545, .05), (.07, .075, .09), GOLD, 7, 4)
    if i == 1 and not far:  # Kuehlerfigur
        m.spin((0, top(front - .35) + .0, front - .35), (0, 1, 0), [(.05, 0), (.02, .06), (.055, .12), (0, .18)], 6, [GOLD, GOLD, GOLD])
    return m


# ---------------------------------------------------------------- Fahnen, Schilder, Schaumhaende
def flag(i):
    m = Sh("fanFlag%d" % i, fade=(0, .1, 0))
    m.spin((0, 0, 0), (0, 1, 0), [(.045, 0), (.028, .05), (.022, 1.46)], 5, [GOLD, GOLD if i != 1 else CREAM])
    m.orb((0, 1.47, 0), .035, LAMP, 5, 3)
    nx, ny = (8, 5) if i == 0 else (8, 6) if i == 1 else (9, 2)
    wave = lambda x: .075 * sin(x * 7.2) * min(1, x * 3)
    at = lambda u, v, d=0.0: (.02 + 1.1 * u, 1.45 - .70 * v - .05 * sin(1.1 * u * 3.4) * u, wave(1.1 * u) + d)
    tone = [lambda j, k: CREAM if (j + k) % 2 else INK, lambda j, k: NIGHT if j % 2 else GOLD, lambda j, k: SEA if 0 < k < nx - 1 else mx(SEA, WHITE, .5)][i]
    m.web([[at(k / nx, j / ny) for k in range(nx + 1)] for j in range(ny + 1)], tone)
    if i == 2:  # Stern auf beiden Seiten, folgt der Welle
        for d in (.014, -.014):
            pts = [at(.5 + x / 1.1, .5 - y / .7, d) for x, y in star(.25)]
            mid = at(.5, .5, d * 1.6)
            for k in range(10):
                m.face([pts[k], pts[(k + 1) % 10], mid], GOLD if k % 2 else AMBER)
    return m


def crown(r):
    return [(-r * .78, -r * .62), (-r * .95, r * .50), (-r * .44, r * .02), (0, r * .78), (r * .44, r * .02), (r * .95, r * .50), (r * .78, -r * .62)]


def bolt(r):
    return [(-r * .10, r), (-r * .72, -r * .16), (-r * .12, -r * .12), (-r * .42, -r), (r * .76, r * .24), (r * .16, r * .22), (r * .62, r)]


def sign(i):
    m = Sh("fanSign%d" % i, fade=(0, .1, 0))
    m.spin((0, 0, 0), (0, 1, 0), [(.04, 0), (.03, .05), (.026, .55)], 5, [GOLD, CREAM])
    back, mark, flank = [(NIGHT, AMBER, GOLD), (CREAM, (240, 70, 112), (206, 40, 84)), (WINE, GOLD, DEEPGOLD), ((92, 62, 168), AMBER, GOLD)][i]
    edge = [(.45 * x, .85 + .35 * y) for x, y in plan(18, .62)]
    place = lambda s: lambda x, y, h: (x, y, s * h)
    m.web([[(x, y, .030) for x, y in edge], [(x, y, -.030) for x, y in edge]], GLOW, True)
    form = [soft(star(.27), [.30, 0] * 5, 1), heart(.24, 14), soft(crown(.28), [.2, .3, 0, .3, 0, .3, .2], 1), soft(bolt(.25), [.18, .2, 0, .2, .2, 0, .18], 1)][i]
    for s in (1, -1):
        inner = inset(edge, .05)
        m.web([[(x, y, s * .030) for x, y in edge], [(x, y, s * .050) for x, y in inner]], GLOW if s > 0 else GLOW, True)
        m.face([(x, y, s * .050) for x, y in inner], back)
        m.relief([(x, .85 + y) for x, y in form], lambda x, y, h: (x, y, s * (.051 + h)), .045, 0, flank, mark, .035)
    return m


def hands():
    m = Sh("fanHands", fade=(0, .5, .2))
    for s in (-1, 1):
        keys = [(0, s * .10, -.02, 0), (.3, s * .36, .10, .02), (.6, s * .60, .28, .03), (1, s * .55, .50, .02)]
        m.pipe([cr(keys, k / 5) for k in range(6)], .042, lambda j, k: CREAM if j % 2 else GOLD, 4, False)
        c, lean = (s * .55, .50, .02), s * .08
        size = .72
        at = lambda x, y, d: (c[0] + size * (s * x * cos(lean) + y * sin(lean)), c[1] + size * (y * cos(lean) - s * x * sin(lean)), c[2] + d)
        for d in (1, -1):
            m.relief(HAND, lambda x, y, h: at(x, y, d * h), .10, 0, (255, 198, 70) if s > 0 else SEA, AMBER if s > 0 else mx(SEA, WHITE, .3), .075)
    return m


# ---------------------------------------------------------------- Snack-Wagen
def socket(m, x, y, z, r, tone, n=12):
    """Flache Fassung fuer ein Auge des Spiels: Goldring, innen dunkel."""
    for s in (-1, 1):
        m.spin((s * x, y, z), (0, 0, 1), [(r * 1.5, -.10), (r * 1.34, -.03), (r * 1.26, .0), (r * 1.10, .01), (r * .96, -.03), (0, -.06)], n, [tone, GOLD, GOLD, DEEPGOLD, INK])


def popcorn(m, c, r, seed, n=5):
    rng = random.Random(seed)
    tone = mx(CORN, CREAM, rng.random() * .8) if seed % 4 else (255, 206, 92)
    a = rng.random() * tau
    rows = [[(c[0] + r * cos(p) * cos(a + tau * (k + j * .5) / n) * rng.uniform(.8, 1.2), c[1] + r * sin(p), c[2] + r * cos(p) * sin(a + tau * (k + j * .5) / n) * rng.uniform(.8, 1.2)) for k in range(n)] for j, p in enumerate((-.7, .45))]
    m.web(rows, tone, True)
    m.face(rows[1], mx(tone, WHITE, .4))


def cart(i):
    m = Sh("snackCart%d" % i, fade=(-.75, .35, .42))
    main, second, trim = [((214, 52, 66), CREAM, WINE), (SEA, CREAM, (40, 142, 124)), (PINK, (255, 226, 214), (206, 70, 124))][i]
    n, zc, half = 24, .535, .415
    low, high = -.75, .60
    v = lambda y: (y - low) / (high - low)
    # Gondel: Stossring, Lichtlinie, gestreifter Rock, Goldband, glattes Gesicht, Theke
    levels = [(0, .0, .0), (v(-.735), .62, .55), (v(-.66), .86, .84), (v(-.56), .95, .95), (v(-.49), .93, .93), (v(-.44), .93, .93), (v(-.13), .935, .96), (v(-.085), .955, .985), (v(-.05), .935, .965),
              (v(.12), .955, .99), (v(.42), .94, .985), (v(.50), .91, .96), (v(.515), .96, .99), (v(.545), 1, 1.02), (v(.585), 1, 1.02), (v(.60), .96, .99), (v(.60), 0, 0)]
    tones = [INK, INK, INK, GOLD, GLOW, 0, GOLD, GOLD, main, main, main, DEEPGOLD, GOLD, GOLD, GOLD, MARBLE]
    m.pod(.95, zc - half, zc + half, low, high, levels, n, .52, lambda j, k: ((main if (k + 1) // 2 % 2 else second) if tones[j] == 0 else tones[j]))
    m.skin()
    socket(m, .24, .35, .965, .11, main)
    grin(m, (0, .135), .25, .17, trim if i else RED)
    for s in (-1, 1):  # Wangen
        disc = [m.drape(s * .47 + .075 * cos(tau * k / 9), .16 + .055 * sin(tau * k / 9), .012) for k in range(9)]
        m.face(disc, CHEEK if i != 2 else (236, 84, 130))
        # Gepolsterter Rollenarm ueber die Kante: hoechstens y .45, hinten z -.3
        x = s * .62
        m.pipe([(x, .02, .17), (x, .22, .10), (x, .36, .07), (x, .402, -.02), (x, .402, -.16), (x, .400, -.24)], lambda t: .046, lambda j, k: main if j % 2 else second, 7)
        m.spin((x - .075, .398, -.248), (1, 0, 0), [(0, 0), (.05, .0), (.05, .15), (0, .15)], 10, [GOLD, lambda k: RUBBER, GOLD])
        m.spin((x, .05, .13), (0, 0, -1), [(.12, -.03), (.12, .0), (.09, .03), (0, .03)], 8, [GOLD, GOLD, INK])
        # Seitenlaternen
        m.orb((s * .895, .28, .53), (.05, .08, .08), LAMP, 6, 4)
    if i == 0:
        # Berg aus Popcorn zwischen Goldsaeulen, darueber ein gestreiftes Dach mit Bogensaum
        rng = random.Random(3)
        m.pod(.74, .22, .90, .60, .90, [(0, 1, 1), (.45, .92, .9), (.8, .66, .62), (1, 0, .0)], 14, .7, CORN)
        for k in range(17):
            a, q = tau * k * .381966, .9 * ((k + .5) / 17) ** .5
            popcorn(m, (.72 * q * cos(a), .63 + .29 * (1 - q * q) ** .5, .56 + .31 * q * sin(a)), .078 + .02 * rng.random(), k)
        for s in (-1, 1):
            for z in (.20, .88):
                m.spin((s * .76, .60, z), (0, 1, 0), [(.035, 0), (.024, .05), (.024, .36), (.035, .42)], 6, [GOLD, GOLD, GOLD])
        nn = 24
        roof = [[(.93 * f * x, y, .60 + .475 * f * z) for x, z in plan(nn, .66)] for f, y in ((1, 1.0), (.97, 1.045), (.74, 1.14), (.40, 1.20), (.16, 1.22))]
        m.web(roof, lambda j, k: main if (k + 1) // 2 % 2 else CREAM, True)
        m.lid(roof[-1], GOLD)
        edge = roof[0]
        for k in range(nn):
            p, q = edge[k], edge[(k + 1) % nn]
            half_ = tuple((a + b) / 2 for a, b in zip(p, q))
            c = main if (k + 1) // 2 % 2 else CREAM
            m.face([p, q, (lerp(q[0], half_[0], .3), .945, lerp(q[2], half_[2], .3)), (half_[0], .925, half_[2]), (lerp(p[0], half_[0], .3), .945, lerp(p[2], half_[2], .3))], c)
        m.pod(.13, .47, .73, 1.21, 1.35, [(0, .78, .78), (1, 1, 1)], 10, .7, lambda j, k: main if k % 2 else CREAM)
        for k in range(6):
            popcorn(m, (.075 * cos(tau * k / 5) * (k < 5), 1.36 + .035 * (k == 5), .60 + .075 * sin(tau * k / 5) * (k < 5)), .050, k + 30)
    elif i == 1:
        # Riesige Eistuete in goldener Fassung, daneben zwei Becher
        m.spin((0, .60, .55), (0, 1, 0), [(.30, 0), (.27, .05), (.21, .09)], 11, [GOLD, GOLD])
        m.spin((0, .62, .55), (0, 1, 0), [(.15, 0), (.20, .12), (.245, .24), (.275, .26), (.275, .32), (.24, .33)], 10, [lambda k: WAFFLE if k % 2 else dim(WAFFLE, .25), lambda k: dim(WAFFLE, .25) if k % 2 else WAFFLE, GOLD, WAFFLE, WAFFLE])
        scoop(m, (0, 1.05, .55), (.33, .20, .33), (255, 150, 178), 14, 6)
        scoop(m, (0, 1.24, .55), (.235, .17, .235), FOAM, 12, 5)
        m.orb((0, 1.405, .55), .042, RED, 8, 5)
        for k in range(10):  # bunte Streusel
            a, h = tau * k * .382, .12 + .5 * ((k * 7) % 5) / 5
            d = Vector((cos(a) * cos(h), sin(h), sin(a) * cos(h)))
            c = Vector((0, 1.05, .55)) + Vector((d.x * .335, d.y * .205, d.z * .335))
            t = Vector((-d.z, .4, d.x)).normalized() * .030
            b = d.cross(t).normalized() * .010
            m.face([tuple(c - t - b), tuple(c + t - b), tuple(c + t + b), tuple(c - t + b)], (GOLD, MINT, CREAM, VIOLET)[k % 4])
        for s in (-1, 1):
            cup = (s * .58, .60, .55)
            m.spin(cup, (0, 1, 0), [(.10, 0), (.12, .03), (.145, .17), (.165, .19), (.145, .20)], 8, [GOLD, lambda k: SEA if k % 2 else CREAM, GOLD, GOLD])
            scoop(m, (cup[0], .84, .55), (.15, .12, .15), (FOAM, (255, 150, 178))[0] if s > 0 else FOAM, 9, 4)
            m.pipe([(cup[0] + s * .05, .88, .55), (cup[0] + s * .13, 1.10, .55)], .022, WAFFLE, 5)
            m.orb((cup[0], .965, .55), .032, RED, 7, 4)
        awning(m, main, second)
    else:
        # Stehender Riesendonut mit Zuckerguss, daneben Becher mit Strohhalm
        m.spin((0, .60, .55), (0, 1, 0), [(.30, 0), (.26, .05), (.16, .09)], 14, [GOLD, GOLD])
        donut(m, (0, 1.015, .55), .275, .145, 20, 9)
        for s in (-1, 1):
            cup = (s * .60, .60, .55)
            m.spin(cup, (0, 1, 0), [(.095, 0), (.105, .03), (.135, .30), (.155, .31), (.155, .34), (.10, .385), (0, .395)], 12, [GOLD, lambda k: (206, 70, 124) if k % 2 else CREAM, GOLD, GOLD, GLOW, GLOW])
            m.pipe([(cup[0] + s * .02, .98, .55), (cup[0] + s * .035, 1.14, .55), (cup[0] + s * .10, 1.20, .55)], .018, lambda j, k: RED if j % 2 else CREAM, 5)
        awning(m, main, second)
    return m


def awning(m, main, second):
    """Bogensaum unter der Theke, vorn bleibt Platz fuer die Augen."""
    ring = [(.945 * x, .535 + .43 * z) for x, z in plan(28, .52)]
    for k in range(28):
        p, q = ring[k], ring[(k + 1) % 28]
        if abs(p[0] + q[0]) / 2 < .50 and p[1] > .5:
            continue
        c = (p[0] + q[0]) / 2, (p[1] + q[1]) / 2
        m.face([(p[0], .535, p[1]), (q[0], .535, q[1]), (lerp(q[0], c[0], .2), .44, lerp(q[1], c[1], .2)), (c[0], .405, c[1]), (lerp(p[0], c[0], .2), .44, lerp(p[1], c[1], .2))], second if k % 2 else dim(main, .15))


def scoop(m, c, r, tone, n, k):
    """Eiskugel mit gewelltem Rand, oben heller."""
    rows = []
    for j in range(k + 1):
        a = lerp(-.55, pi / 2, j / k)
        f = 1 + (.10 if j == 0 else 0)
        rows.append([(c[0] + r[0] * f * cos(a) * (1 + (.05 * (i % 2) if j < 2 else 0)) * cos(tau * i / n), c[1] + r[1] * sin(a) - (.03 * (i % 2) if j == 0 else 0), c[2] + r[2] * f * cos(a) * (1 + (.05 * (i % 2) if j < 2 else 0)) * sin(tau * i / n)) for i in range(n)])
    m.web(rows, lambda j, i: mx(tone, WHITE, .35 * j / k), True)


def donut(m, c, R, r, n, k, dots=18):
    """Aufrechter Donut, Zuckerguss vorn und bis ueber die Kante, hinten Teig."""
    ring = lambda a, b: (c[0] + (R + r * cos(b)) * cos(a), c[1] + (R + r * cos(b)) * sin(a), c[2] + r * .82 * sin(b))
    icing = (255, 112, 160)
    rows = [[ring(tau * i / n, tau * (j - .5) / k + pi / 2) for j in range(k + 1)] for i in range(n + 1)]
    m.web(rows, lambda i, j: mx(icing, WHITE, .18 * (j in (0, k - 1))) if min(j, k - j) < k * .30 else DOUGH)
    for q in range(dots):  # Streusel auf dem Guss
        a, b = tau * q / dots, pi / 2 + .62 * sin(q * 2.4)
        p, d = Vector(ring(a, b)), Vector((cos(b) * cos(a), cos(b) * sin(a), sin(b)))
        t = Vector((cos(q * 1.7), sin(q * 1.7), 0))
        t = (t - d * t.dot(d)).normalized()
        u, o = d.cross(t) * r * .09, d * r * .08
        m.face([tuple(p + o + t * r * .24 + u), tuple(p + o + t * r * .24 - u), tuple(p + o - t * r * .24 - u), tuple(p + o - t * r * .24 + u)], (AMBER, CREAM, MINT, VIOLET)[q % 4])


def item(i):
    m = Sh("snackItem%d" % i, fade=(-.2, .1, .25))
    if i == 0:  # Popcorntuete
        m.pod(.13, -.13, .13, -.20, .07, [(0, 0, 0), (0, .72, .72), (1, 1, 1), (.97, .85, .85)], 12, .7, lambda j, k: (INK, 0, CORN)[j] or (RED if k % 2 else CREAM))
        for k in range(8):
            popcorn(m, (.082 * cos(tau * k / 7) * (k < 7), .085 + .055 * (k == 7), .082 * sin(tau * k / 7) * (k < 7)), .062, k + 50)
    elif i == 1:  # Eis in der Waffel
        m.spin((0, -.20, 0), (0, 1, 0), [(0, 0), (.05, .09), (.095, .18), (.105, .22)], 10, [WAFFLE, lambda k: dim(WAFFLE, .25) if k % 2 else WAFFLE, GOLD])
        scoop(m, (0, .05, 0), (.125, .10, .125), (255, 150, 178), 12, 5)
        scoop(m, (0, .135, 0), (.085, .055, .085), (150, 240, 214), 8, 3)
    else:
        donut(m, (0, 0, 0), .125, .072, 14, 7, 9)
    return m


# ---------------------------------------------------------------- Kameradrohne
def drone():
    m = Sh("camDrone", fade=(-.15, .08, .35))
    # flacher Tropfen, oben weiss mit Goldnaht, unten nachtblau
    lev = [(0, .30, .30), (.10, .62, .62), (.34, .93, .93), (.46, 1, 1), (.54, 1, 1), (.60, .96, .96), (.80, .76, .76), (.95, .42, .42), (1, 0, 0)]
    m.pod(lambda z: .25 - .05 * smooth((z + .1) / .5), -.38, .40, -.115, .155, lev, 18, .85, lambda j, k: (GOLD, PEARL, PEARL, GOLD, GLOW, GOLD, PEARL, WHITE)[j])
    m.face([(-.05, -.114, .02), (.05, -.114, .02), (.05, -.114, .18), (-.05, -.114, .18)], GOLD)
    for s in (-1, 1):  # Buegel fuer den Kamerakopf
        m.pipe([(s * .10, -.09, .10), (s * .185, -.13, .10), (s * .185, -.22, .10)], .016, GOLD, 5)
    for sx in (-1, 1):
        for sz in (-1, 1):
            x, z = sx * .52, sz * .52
            m.pipe([(sx * .12, .03, sz * .16), (sx * .30, .055, sz * .33), (sx * .46, .04, sz * .47), (x, .03, z)], lambda t: lerp(.050, .034, t), lambda j, k: GOLD if j == 2 else PEARL, 6, False)
            m.spin((x, 0, z), (0, 1, 0), [(0, -.10), (.045, -.09), (.062, -.02), (.062, .09), (.045, .135), (0, .15)], 8, [GOLD, PEARL, PEARL, GOLD, GOLD])
            ring = [(.244, .07), (.268, .10), (.244, .135)]
            m.spin((x, 0, z), (0, 1, 0), ring + ring[:1], 15, [GOLD, WHITE, GLOW])
            m.pipe([(x, -.08, z), (x + sx * .02, -.19, z + sz * .02)], .014, GOLD, 4)
            m.orb((x + sx * .02, -.19, z + sz * .02), .024, INK, 5, 3)
    # Aufnahmelicht vorn
    m.spin((0, .05, .36), (0, 0, 1), [(.052, 0), (.052, .05), (.036, .065), (.034, .075), (0, .09)], 10, [PEARL, GOLD, GOLD, (255, 70, 60)])
    return m


def camera():
    m = Sh("camEye", fade=(-.15, .1, .3))
    m.spin((0, 0, 0), (0, 0, 1), [(0, -.145), (.075, -.125), (.118, -.06), (.125, .0), (.118, .03), (.122, .045), (.112, .06), (.104, .135), (.116, .145), (.116, .160), (.094, .160), (.086, .115), (.045, .125), (0, .135)], 14,
           [PEARL, PEARL, WHITE, GLOW, GOLD, GOLD, INK, GOLD, GOLD, DEEPGOLD, INK, (52, 84, 150), (120, 190, 226)])
    m.face([(-.055, .035, .139), (-.025, .060, .136), (.0, .050, .140), (-.040, .020, .142)], WHITE)
    for s in (-1, 1):
        m.spin((s * .118, 0, 0), (s, 0, 0), [(.040, 0), (.036, .034), (0, .036)], 7, [GOLD, GOLD])
    return m


def rotor():
    m = Sh("camRotor", fade=(-1, -.9, 0))
    m.spin((0, 0, 0), (0, 1, 0), [(.034, -.01), (.030, .014), (0, .026)], 7, [GOLD, GOLD])
    for q in range(3):
        a = tau * q / 3
        at = lambda r, w, y: (r * cos(a) - w * sin(a), y, r * sin(a) + w * cos(a))
        line = [(.02, .016, .002), (.09, .034, .010), (.17, .036, .006), (.222, .022, .0), (.23, .004, .0)]
        m.web([[at(r, -w, y + w * .25), at(r, 0, y + .006), at(r, w, y - w * .25)] for r, w, y in line], lambda j, k: GLOW if j == 3 else mx(NIGHT, WHITE, .12 + .1 * k))
    return m


# ---------------------------------------------------------------- Riesenbildschirm
MID, HX, HY = 46.0, 24.0, 13.5  # Bildmitte, halbe Breite und Hoehe wie ScreenWide, ScreenTall


def screen(far):
    m = Sh("arenaScreen", far, (0, 30, .35))
    q = 1 if far else 2

    def loop(o, z):
        """Umriss der Bildflaeche, um o nach aussen versetzt, aussen runde Ecken."""
        out = []
        for a0, sx, sy in ((0, 1, 1), (1, -1, 1), (2, -1, -1), (3, 1, -1)):
            for k in range(q + 1):
                a = pi / 2 * (a0 + k / q)
                out.append((sx * HX + o * cos(a), MID + sy * HY + o * sin(a), z))
        return out

    for s in (1, -1):
        m.face([(x * (HX + .2), MID + y * (HY + .2), s * .8) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))], INK)
        prof = [(.0, .78), (.0, 1.08), (.16, 1.34), (.34, 1.30), (.40, 1.16), (.80, 1.16), (.88, 1.34), (1.06, 1.28), (1.2, .62), (1.14, .0)] if not far else [(0, .78), (.15, 1.3), (1.05, 1.3), (1.2, .0)]
        tones = [INK, DEEPGOLD, GOLD, DEEPGOLD, WINE, DEEPGOLD, GOLD, GOLD, GLOW] if not far else [DEEPGOLD, GOLD, GOLD]
        m.web([loop(o, s * z) for o, z in prof], lambda j, k: tones[j], True)
        # Lampenkette
        step = 7.4 if far else 3.1
        way = []
        for ax, ay, bx, by in ((-HX, 1, HX, 1), (-HX, -1, HX, -1)):
            k = max(1, round(2 * HX / step))
            way += [(lerp(ax, bx, t / k), MID + ay * (HY + .59)) for t in range(k + 1)]
        for sx in (-1, 1):
            k = max(1, round(2 * HY / step))
            way += [(sx * (HX + .59), MID + lerp(-HY, HY, t / k)) for t in range(k + 1)]
        for k, (x, y) in enumerate(way):
            tone = LAMP if k % 2 or far else AMBER
            if far:
                m.face([(x, y - .42, s * 1.36), (x + .42, y, s * 1.36), (x, y + .42, s * 1.36), (x - .42, y, s * 1.36)], tone)
            else:
                m.spin((x, y, s * 1.16), (0, 0, s), [(.32, 0), (0, .24)], 5, [tone])
    top, low = MID + HY + 1.2, MID - HY - 1.2
    # Masten: Lyra aus zwei geschwungenen Rohren, Lichtlinie aussen, Querringe
    n = 4 if far else 12
    sway = lambda t: 3.04 - 1.45 * sin(pi * min(1, t * 1.04)) ** 1.3
    for s in (-1, 1):
        path = [(s * sway(k / n), lerp(1.2, low + .1, k / n), 0) for k in range(n + 1)]
        thick = lambda t: .92 - .24 * sin(pi * t)
        m.pipe(path, thick, lambda j, k: (GOLD if j in (0, n - 1) else PEARL if (j // 2) % 2 else MARBLE), 4 if far else 9, False)
        if not far:
            for z in (-1, 1):
                m.web([[(p[0] - .09, p[1], z * (thick(k / n) + .03)), (p[0] + .09, p[1], z * (thick(k / n) + .03))] for k, p in enumerate(path)], GLOW)
            m.spin(path[-1], (0, 1, 0), [(.5, -1.1), (.78, -.85), (.78, -.6), (.58, -.35), (.95, -.05)], 10, [GOLD, GOLD, GOLD, GOLD])
    for k in range(1, 3 if far else 6):
        t = k / (3 if far else 6)
        y, x = lerp(1.2, low + .1, t), sway(t)
        m.pipe([(-x, y, 0), (0, y + .35, 0), (x, y, 0)], .20, GOLD, 3 if far else 6, False)
        if not far:
            m.orb((0, y + .35, 0), (.5, .5, .5), LAMP if k % 2 else GLOW, 7, 4)
    foot = [(5, 0), (5, .55), (4.75, .75), (4.75, .95), (4.3, 1.2), (4.0, 1.9), (0, 2.1)] if not far else [(5, 0), (4.9, .9), (4, 1.9), (0, 2.1)]
    nn, squash = 10 if far else 24, .39
    rows = [[(r * sin(tau * k / nn), y, r * squash * cos(tau * k / nn)) for k in range(nn)] for r, y in foot]
    m.web(rows, lambda j, k: ([INK, GOLD, GLOW, GOLD, NIGHT, NIGHT] if not far else [INK, GOLD, NIGHT])[j], True)
    # Traeger unter dem Rahmen, daran zwei Lautsprechertrauben
    for x0 in (-13, 13):
        for d in (-1, 1):
            m.pipe([(x0 + d * 1.5, low + .25, 0), (x0 + d * 1.4, low - .5, 0)], .14, GOLD, 3 if far else 6, False)
        m.pod(2.6, -.95, .95, low - 2.05, low - .30, [(0, .55, .5), (.10, .86, .84), (.25, .97, .97), (.5, 1, 1), (.56, 1, 1), (.85, .93, .9), (1, .5, .5), (1, 0, 0)] if not far else [(0, 0, 0), (.2, 1, 1), (.8, 1, 1), (1, 0, 0)], 8 if far else 16, .55,
              (lambda j, k: (NIGHT, INK, INK, GLOW, INK, GOLD, GOLD)[j]) if not far else INK, (x0, 0))
        for s in (-1, 1):
            for k in (-1, 0, 1):
                c = (x0 + 1.62 * k, low - 1.18, s * (.88 if k == 0 else .80))
                if far:
                    m.face([(c[0] + .62 * cos(tau * e / 6), c[1] + .62 * sin(tau * e / 6), s * 1.0) for e in range(6)], GOLD)
                else:
                    m.spin(c, (0, 0, s), [(.68, -.05), (.62, .15), (.50, .05), (.20, -.02), (0, .12)], 9, [GOLD, DEEPGOLD, (52, 62, 92), AMBER])
    # Krone: geschwungener Goldbogen mit Scheinwerfern nach beiden Seiten
    rise = lambda x: top + .1 + 2.3 * math.exp(-(x / 7.5) ** 2) + 1.2 * smooth((abs(x) - 15) / 5) * (1 - smooth((abs(x) - 20) / 3))
    k_ = 10 if far else 28
    xs = [lerp(-22.5, 22.5, k / k_) for k in range(k_ + 1)]
    for s in (-1, 1):
        m.web([[(x, top - .05, s * .55), (x, rise(x), s * .32)] for x in xs], lambda j, k: NIGHT)
    m.web([[(x, rise(x) - .1, .45), (x, rise(x) + .28, 0), (x, rise(x) - .1, -.45)] for x in xs], GOLD)
    for k in range(-3, 4):
        x = k * 5.6
        for s in (1, -1):
            c, d = (x + (.0 if abs(k) < 4 else 0), rise(x) + .95, s * .45), (0, -.42, s)
            if far:
                if (k + (s > 0)) % 2:
                    m.spin(c, d, [(.45, -.6), (.85, .5), (0, .5)], 5, [GOLD, LAMP])
                continue
            m.spin(c, d, [(.30, -.72), (.60, -.15), (.66, .42), (.84, .58), (.64, .64), (0, .56)], 8, [NIGHT, NIGHT, GOLD, GOLD, LAMP])
        if not far:
            m.pipe([(x, rise(x), 0), (x, rise(x) + .9, 0)], .13, GOLD, 5, False)
    c = (0, rise(0) + 3.1, 0)  # leuchtender Stern als Spitze
    form = star(1.5) if far else soft(star(1.6), [.3, .2] * 5, 2)
    for s in (1, -1):
        m.relief(form, lambda x, y, h: (c[0] + x, c[1] + y, s * h), .42, 0, GOLD, LAMP, .42)
    m.pipe([(0, rise(0), 0), (0, c[1] - 1.1, 0)], .2, GOLD, 4 if far else 7, False)
    return m


# ---------------------------------------------------------------- Kanzel
def pulpit(far):
    m = Sh("hostPulpit", far, (0, 3.2, .34))
    n = 10 if far else 24
    oval = lambda fx, fz, y, e=.7, k=n: [(fx * x, y, fz * z) for x, z in plan(k, e)]
    both = lambda f, y: oval(1.9 * f, 1.55 * f, y, .88)
    # Fuss und Kelch: Sockel, schlanker Turm, weit ausladende Unterseite
    gores = lambda a, b: lambda k: a if (k + 1) // 2 % 2 else b
    form = [(1, 0), (1, .16), (.965, .22), (.965, .30), (.90, .38), (.62, .52), (.50, .80), (.445, 1.5), (.47, 1.95), (.60, 2.38), (.82, 2.72), (.95, 2.86)]
    tone = [INK, GOLD, GLOW, GOLD, NIGHT, NIGHT, 0, 0, 0, 0, 0]
    if far:
        form, tone = [(1, 0), (.96, .3), (.55, .55), (.45, 1.5), (.60, 2.38), (.95, 2.86)], [INK, NIGHT, 0, 0, 0]
    rows = [both(f, y) for f, y in form]
    m.web(rows, lambda j, k: tone[j] or gores(WINE, MARBLE)(k), True)
    # Rand der Plattform, Boden genau y 3,1
    lip = [oval(1.82, 1.48, 2.84), oval(1.90, 1.55, 2.90), oval(1.90, 1.55, 3.02), oval(1.87, 1.52, 3.10)]
    m.web(lip if not far else [lip[0], lip[3]], lambda j, k: (DEEPGOLD, GLOW, GOLD)[j] if not far else GOLD, True)
    floor = [oval(1.87, 1.52, 3.10), oval(1.50, 1.20, 3.10), oval(.62, .50, 3.10), oval(0, 0, 3.10)]
    m.web(floor if not far else [floor[0], floor[3]], lambda j, k: (NIGHT, gores(CREAM, WINE)(k), GOLD)[j], True)
    # Bruestung: weiche Polster, Goldlauf bis y 3,75
    rail = [(1.865, 1.47, 3.10), (1.895, 1.50, 3.28), (1.895, 1.50, 3.48), (1.865, 1.47, 3.60), (1.865, 1.47, 3.645), (1.90, 1.505, 3.69), (1.865, 1.47, 3.75), (1.81, 1.415, 3.69), (1.82, 1.425, 3.10)]
    tones = [0, 1, 0, GLOW, GOLD, mx(GOLD, CREAM, .3), DEEPGOLD, dim(NIGHT, .2)]
    if far:
        rail, tones = [rail[0], rail[3], rail[6], rail[8]], [1, GOLD, NIGHT]
    pad = gores(WINE, NIGHT)
    m.web([oval(*r) for r in rail], lambda j, k: dim(pad(k), .25) if tones[j] == 0 else pad(k) if tones[j] == 1 else tones[j], True)
    # Wendeltreppe um den Turm, innerhalb der Grundflaeche
    steps = 5 if far else 12
    for k in range(steps):
        a0, a1 = (lerp(-2.5, 1.2, (k + q) / steps) for q in (0, 1))
        y = lerp(.48, 2.12, (k + 1) / steps)
        at = lambda f, a, yy: (1.9 * f * sin(a), yy, 1.55 * f * cos(a))
        out = .86
        m.face([at(.44, a0, y), at(out, a0, y), at(out, a1, y), at(.44, a1, y)], CREAM)
        m.face([at(.44, a0, y), at(out, a0, y), at(out, a0, y - 1.64 / steps), at(.44, a0, y - 1.64 / steps)], GOLD)
        if not far:
            m.face([at(out, a0, y), at(out, a1, y), at(out, a1, y - .14), at(out, a0, y - .14)], GOLD)
            m.face([at(.44, a0, y - .14), at(out, a0, y - .14), at(out, a1, y - .14), at(.44, a1, y - .14)], DEEPGOLD)
            if k % 2 == 0:
                m.pipe([at(out - .02, a0 + .05, y), at(out - .02, a0 + .05, y + .42)], .014, GOLD, 4, False)
    if not far:
        line = [(1.9 * .84 * sin(a), lerp(.48, 2.12, k / 14) + .14 + .42, 1.55 * .84 * cos(a)) for k, a in ((k, lerp(-2.45, 1.05, k / 14)) for k in range(15))]
        m.pipe(line, .026, GOLD, 5)
    # Goldwappen vorn: Stern im Ring, ohne Schrift
    if not far:
        m.skin()
        ring = lambda r, q=18: [m.drape(r * cos(tau * k / q), 3.37 + r * sin(tau * k / q), .012) for k in range(q)]
        m.face(ring(.24), NIGHT)
        pts = [m.drape(x, 3.37 + y, .024) for x, y in star(.19)]
        mid = m.drape(0, 3.37, .05)
        for k in range(10):
            m.face([pts[k], pts[(k + 1) % 10], mid], AMBER if k % 2 else GOLD)
        edge = [(.24 * cos(tau * k / 18), 3.37 + .24 * sin(tau * k / 18)) for k in range(18)]
        m.pipe([m.drape(x, y, .012) for x, y in edge + edge[:1]], .022, GOLD, 5, False)
    # Mikrofon am Schwanenhals, Kopf bei (0, 4,2, 1,25)
    neck = [(0, 3.72, 1.45), (0, 3.92, 1.48), (0, 4.08, 1.46), (0, 4.16, 1.36), (0, 4.19, 1.28)]
    if far:
        m.pipe(neck[::2], .03, GOLD, 3, False)
        m.orb((0, 4.2, 1.25), .10, INK, 5, 3)
    else:
        m.spin((0, 3.72, 1.45), (0, 1, 0), [(.055, 0), (.05, .05), (.02, .07)], 8, [GOLD, GOLD])
        m.pipe(neck, .018, lambda j, k: STEEL if j % 2 else GOLD, 6, False)
        m.spin((0, 4.2, 1.25), (0, .22, -1), [(0, -.10), (.060, -.08), (.066, -.035), (.072, -.02), (.072, .0), (.088, .03), (.082, .075), (.045, .11), (0, .12)], 9, [INK, INK, GOLD, GOLD, STEEL, lambda k: STEEL if k % 2 else (196, 208, 216), STEEL, (210, 220, 226)])
    # Lautsprecher bei (+-1,65, 5,0, 0,8) auf geschwungenen Haltern
    for s in (-1, 1):
        bend = [(s * 1.80, 3.70, .74), (s * 1.84, 4.10, .70), (s * 1.80, 4.50, .62), (s * 1.68, 4.82, .62), (s * 1.65, 4.96, .68)]
        m.pipe(bend[::2] if far else bend, .038, GOLD, 3 if far else 6, False)
        c = (s * 1.65, 5.0, .8)
        if far:
            m.spin(c, (0, 0, 1), [(.10, -.24), (.24, .04), (0, .06)], 6, [NIGHT, GOLD])
        else:
            m.spin(c, (0, -.10, 1), [(0, -.26), (.12, -.22), (.20, -.10), (.215, .02), (.24, .05), (.24, .10), (.20, .115), (.17, .07), (.07, .03), (.06, .07), (0, .09)], 12, [NIGHT, NIGHT, NIGHT, GOLD, GOLD, GOLD, DEEPGOLD, (52, 62, 92), GLOW, GLOW])
    # Muschel-Dach: waechst hinten aus der Bruestung, Faecher aus Rippen, Stirn mit Lampen
    spine = [(0, 3.60, -1.47, .50), (.16, 4.45, -1.47, .66), (.32, 5.20, -1.42, .98), (.46, 5.72, -1.06, 1.36), (.62, 5.97, -.42, 1.66), (.80, 6.10, .40, 1.82), (1, 6.12, 1.17, 1.70)]
    along, ribs = (4, 6) if far else (10, 18)

    def shell(t, q, d):
        y, z, w = cr(spine, t)
        y1, z1, _ = cr(spine, min(1, t + .02))
        y0, z0, _ = cr(spine, max(0, t - .02))
        ny, nz = Vector((z1 - z0, -(y1 - y0))).normalized()  # nach aussen: oben und hinten
        ny, nz = ny, nz
        arch = smooth((t - .25) / .3)
        rib = .045 * (1 if round((q + 1) / 2 * ribs) % 2 else -1) * (0 if far else 1) * (.4 + .6 * t)
        droop = -.24 * q * q * arch
        curl = .05 * q * q * (1 - arch)  # unten legen sich die Seiten nach vorn
        front = .20 * smooth((t - .82) / .18) * ((1 - q * q) ** .5 if abs(q) < 1 else 0)
        return (w * sin(q * 1.32) / sin(1.32), y + droop + ny * (rib + d), z + curl + front + nz * (rib + d))

    grid = lambda d: [[shell(j / along, -1 + 2 * k / ribs, d) for k in range(ribs + 1)] for j in range(along + 1)]
    under, over = grid(-.03), grid(.05)
    keep = m.fade
    m.fade = (3.6, 6, .28)
    m.web(over, lambda j, k: (WINE if (k // (1 if far else 2)) % 2 else CREAM))
    if not far:
        m.web(under, lambda j, k: mx(NIGHT, AMBER, .10 + .75 * (j / along) ** 1.4) if k % 2 else mx(NIGHT, CREAM, .15 + .6 * (j / along)))
    loop = [row[0] for row in over] + over[-1][1:-1] + [row[-1] for row in reversed(over)]
    low = [row[0] for row in under] + under[-1][1:-1] + [row[-1] for row in reversed(under)]
    m.web([loop, low], GOLD)
    if not far:
        for k in range(1, ribs, 2):
            p, q = over[-1][k], under[-1][k]
            m.orb(((p[0] + q[0]) / 2, (p[1] + q[1]) / 2 - .02, min(1.49, (p[2] + q[2]) / 2 + .03)), .055, LAMP, 5, 3)
        m.orb((0, 3.84, -1.42), (.16, .16, .10), PEARL, 10, 6)
    m.fade = keep
    return m


# ---------------------------------------------------------------- Moderator
def host():
    """Frack, Hemd, Fliege, Zylinder. Augen setzt das Spiel bei (+-.27, 1.12, .9), Groesse .62."""
    m = Sh("raceHost", fade=(.1, 1.0, .34))
    coat, skin = (40, 46, 82), PEARL
    keys = [(-1.05, 1.00), (-.6, 1.20), (0, 1.30), (.5, 1.34), (.86, 1.26)]
    top = lambda z: cr(keys, z)[0]
    side = lambda z: .56 - .10 * smooth((-.35 - z) / .6) - .04 * smooth((z - .4) / .5)
    levels = [(0, .84, .93), (.07, .96, .985), (.13, 1, 1), (.30, 1, 1), (.335, 1.01, 1.005), (.37, 1, 1), (.62, 1, .995), (.82, .95, .975), (.93, .82, .90), (1.0, .50, .70), (1.02, 0, .4)]
    tones = [INK, INK, coat, GOLD, GOLD, skin, skin, skin, WHITE, WHITE]
    n = 24
    own = plan(n, .50)
    face = lambda k: own[k][1] + own[(k + 1) % n][1] > 1.5  # helles Gesicht, sonst Frack
    m.pod(side, -1.05, .86, .20, top, levels, n, .50, lambda j, k: tones[j] if j < 5 or face(k) else mx(coat, WHITE, .05 * (j - 5)))
    # Kabine mit kleinen Fenstern
    own = plan(16, .62)
    post = lambda k: abs(own[k][0] + own[(k + 1) % 16][0]) > 1.2 and abs(own[k][1] + own[(k + 1) % 16][1]) > 1.0
    m.pod(.42, -.62, .48, lambda z: top(z) - .08, 1.64, [(0, 1.08, 1.05), (.16, 1.03, 1), (.74, .90, .82), (.92, .74, .66), (1, 0, .3)], 16, .62, lambda j, k: coat if j != 1 or post(k) else mx(NIGHT, (150, 214, 232), .5))
    for s in (-1, 1):
        for z in (.50, -.56):
            wheel(m, s * .52, .25, z, .25, .095, False, GOLD, WHITE, 12)
            guard(m, s * .52, .25, z, .25, .125, coat, False, GOLD)
    m.skin()
    # Hemdbrust, Revers, Knoepfe
    bib = [(-.25, .535), (.25, .535), (.15, .36), (.07, .285), (-.07, .285), (-.15, .36)]
    m.face([m.drape(x, y, .012) for x, y in bib], WHITE)
    for s in (-1, 1):
        m.web([[m.drape(s * x0, y, .010), m.drape(s * (x0 + .05), y, .050), m.drape(s * x1, y, .010)] for x0, x1, y in ((.24, .40, .535), (.20, .36, .46), (.13, .25, .37), (.05, .12, .285))], lambda j, k: INK if k else GOLD)
        # Fliege
        tie = [(.02, .03), (.17, .085), (.19, 0), (.17, -.085), (.02, -.03)]
        m.relief(tie, lambda x, y, h: (s * x, .515 + y, m.drape(0, .515, .03)[2] + h), .055, 0, WINE, RED, .022)
    z = m.drape(0, .515, .03)[2]
    m.orb((0, .515, z + .04), (.036, .042, .036), GOLD, 7, 4)
    for y in (.42, .34):
        m.orb(m.drape(0, y, .015), .018, GOLD, 5, 3)
    # Gesicht: Fassungen, grosser Mund, Wangen
    r = .2 * .62
    for s in (-1, 1):
        m.spin((s * .27, 1.12, .83), (0, 0, 1), [(r * .5, -.22), (r * 1.04, -.10), (r * 1.18, -.02), (r * 1.25, .0), (r * 1.14, .02), (r * .99, -.02), (0, -.06)], 14, [skin, skin, GOLD, GOLD, GOLD, INK])
        disc = [m.drape(s * .375 + .060 * cos(tau * k / 9), .83 + .048 * sin(tau * k / 9), .012) for k in range(9)]
        m.face(disc, CHEEK)
    grin(m, (0, .86), .27, .22, (206, 44, 66))
    # Gezwirbelter Schnurrbart
    for s in (-1, 1):
        line = [(.015, .935), (.085, .950), (.165, .935), (.235, .955), (.262, 1.0)]
        m.pipe([m.drape(s * x, y, .035) for x, y in line], lambda t: lerp(.026, .006, t ** 1.5), (74, 46, 44), 6)
    # Arme mit weissen Handschuhen, eine Hand lockt nach oben, eine zur Seite
    for s in (-1, 1):
        high = s > 0
        path = [(s * .50, .98, .16), (s * .66, .92, .20), (s * .76, 1.06, .30), (s * .75, 1.25, .36)] if high else [(s * .50, .98, .16), (s * .66, .84, .22), (s * .74, .84, .38), (s * .73, .92, .52)]
        m.pipe([cr([(k / 3, *p) for k, p in enumerate(path)], k / 6) for k in range(7)], .056, coat, 7, False)
        tip, d = Vector(path[-1]), (Vector(path[-1]) - Vector(path[-2])).normalized()
        m.spin(tip - d * .02, d, [(.060, 0), (.072, .01), (.072, .045), (.05, .05)], 9, [GOLD, WHITE, WHITE])
        palm = tip + d * .105
        m.orb(tuple(palm), (.068, .075, .058), WHITE, 9, 6)
        u = Vector((s * .6, 0, -.3)).normalized()
        for k, a in enumerate((-.45, 0, .45)):
            f = (d * cos(a) + u * sin(a)).normalized()
            m.pipe([tuple(palm + f * .04), tuple(palm + f * .135)], lambda t: lerp(.026, .020, t), WHITE, 6)
        f = (d * .35 - u).normalized()
        m.pipe([tuple(palm + f * .03), tuple(palm + f * .115)], .023, WHITE, 6)
    # Frackschoesse am Heck
    for s in (-1, 1):
        rows = [[(s * (.05 + .01 * k), y, zz), (s * (.20 + .015 * k), y - .01, zz - .045), (s * (.35 - .02 * k), y, zz + .015)] for k, (y, zz) in enumerate(((.94, -1.055), (.70, -1.10), (.46, -1.135), (.27, -1.15)))]
        rows.append([(s * .16, .19, -1.145)] * 3)
        m.web(rows, lambda j, k: coat if k else INK)
        m.web([[row[0], (row[0][0] + s * .02, row[0][1], row[0][2] - .012)] for row in rows[:-1]], GOLD)
        m.orb((s * .17, .84, -1.125), .028, GOLD, 6, 4)
        m.spin((s * .36, .62, -1.02), (0, 0, -1), [(.055, 0), (.055, .03), (0, .05)], 8, [GOLD, RED])
    # Zylinder, ein wenig schraeg, bis y 2,1
    tilt = Matrix.Rotation(-.13, 3, "Z") @ Matrix.Rotation(-.06, 3, "X")
    c, ax = Vector((.03, 1.60, -.04)), tilt @ Vector((0, 1, 0))
    prof = [(.15, .0), (.275, -.005), (.315, .030), (.300, .045), (.195, .035), (.185, .06), (.187, .125), (.180, .135), (.195, .30), (.215, .415), (.205, .440), (.17, .450), (0, .440)]
    m.spin(c, ax, prof, 16, [INK, INK, GOLD, INK, INK, WINE, GOLD, INK, NIGHT, GOLD, INK, NIGHT])
    return m


def bit(i):
    m = Sh("showBit%d" % i, fade=(-1, -.9, 0))
    tone = (GOLD, SEA, PINK, CREAM)[i]
    wave = lambda x: .028 * sin(x / .13 * 2.2)
    xs = [-.13 + .065 * k for k in range(5)]
    m.web([[(x, wave(x), -.08) for x in xs], [(x + .01, wave(x) + .006, .08) for x in xs]], lambda j, k: mx(tone, WHITE, .30 * (k % 2)))
    return m


# ---------------------------------------------------------------- Pruefen und Schreiben
LIMITS = {"fanJoy": (2200, 320), "fanFlag": (180,), "fanSign": (260,), "fanHands": (320,), "snackCart": (2400,), "snackItem": (260,), "camDrone": (1300,), "camEye": (380,), "camRotor": (90,),
          "arenaScreen": (5000, 900), "hostPulpit": (3500, 700), "raceHost": (3000,), "showBit": (8,)}
# Erlaubter Raum: x, y, z
ROOM = {"fanJoy": ((-1.25, 1.25), (0, 2.6), (-2.35, 2.35)), "snackCart": ((-.95, .95), (-.75, 1.45), (-.3, 1.1)), "fanSign": ((-.46, .46), (0, 1.21), (-.11, .11)), "fanFlag": ((-.06, 1.15), (0, 1.52), (-.12, .12)),
        "snackItem": ((-.21, .21), (-.21, .21), (-.21, .21)), "camDrone": ((-.79, .79), (-.22, .2), (-.79, .79)), "camEye": ((-.161, .161),) * 3, "camRotor": ((-.235, .235), (-.05, .05), (-.235, .235)), "fanHands": ((-1, 1), (-.1, 1.4), (-.3, .3)),
        "hostPulpit": ((-1.9, 1.9), (0, 6.3), (-1.55, 1.55)), "raceHost": ((-.9, .9), (0, 2.1), (-1.2, 1.2)), "arenaScreen": ((-25.21, 25.21), (0, 70), (-2, 2)), "showBit": ((-.15, .15), (-.05, .05), (-.09, .09))}


def check(m):
    """Masse, Ursprung und Dreiecke. Fehler brechen den Bau ab."""
    kind = m.name.rstrip("~").rstrip("0123")
    low, high = ([f(p[k] for p in m.v) for k in range(3)] for f in (min, max))
    most, n = LIMITS[kind][m.name.endswith("~")], m.count()
    print("%-15s %5d/%5d  x %6.2f..%6.2f  y %6.2f..%6.2f  z %6.2f..%6.2f" % (m.name, n, most, low[0], high[0], low[1], high[1], low[2], high[2]))
    bad = ["zu viele Dreiecke"] if n > most else []
    if len(m.name) > 15:
        bad.append("Name zu lang")
    for k, (a, b) in enumerate(ROOM[kind]):
        if low[k] < a - .004 or high[k] > b + .004:
            bad.append("ragt in %s hinaus" % "xyz"[k])
    if kind == "snackCart":
        if any(p[2] < .095 and (p[1] > .451 or abs(p[0]) > .8) for p in m.v) or any(p[1] > 1.0 and p[2] < .1 for p in m.v):
            bad.append("Arm oder Koerper hinter der Kante")
        keys = {tuple(round(abs(q) if k == 0 else q, 3) for k, q in enumerate(p)) for p in m.v}
        bad += ["nicht spiegelgleich"] * (abs(low[0] + high[0]) > .004 or not keys)
    if kind == "arenaScreen":
        if any(abs(p[2]) > .801 and abs(p[0]) < HX - .001 and abs(p[1] - MID) < HY - .001 for p in m.v):
            bad.append("steht vor dem Bild")
        if any(p[1] < 28.9 and abs(p[0]) > (5.01 if p[1] < 2.2 else 4) for p in m.v):
            bad.append("Mast zu breit")
    if kind == "hostPulpit":
        if any(abs(p[0]) < .95 and abs(p[2]) < (1.3 if p[1] < 5.1 else 1.2) and 3.101 < p[1] < 5.5 and not (abs(p[0]) < .1 and p[2] > 1.1) for p in m.v):
            bad.append("Standplatz nicht frei: %s" % [tuple(round(q, 2) for q in p) for p in m.v if abs(p[0]) < .95 and abs(p[2]) < (1.3 if p[1] < 5.1 else 1.2) and 3.101 < p[1] < 5.5 and not (abs(p[0]) < .1 and p[2] > 1.1)][:3])
    return [m.name + ": " + b for b in bad]


def build():
    made = [make(i, far) if many else make(far) for far in (False, True) for make, many in ((fan, 4), (screen, 0), (pulpit, 0)) for i in range(many or 1)]
    made += [make(i) for make, many in ((flag, 3), (sign, 4), (cart, 3), (item, 3), (bit, 4)) for i in range(many)]
    return made + [hands(), drone(), camera(), rotor(), host()]


def show():
    """Nur mit Fenster: alle Modelle kurz nebeneinander zeigen, dann Blender beenden."""
    x = 0
    for o in bpy.data.objects:
        small = o.name.rstrip("~") != "arenaScreen"
        o.hide_set(o.name.endswith("~") or not small)
        if small and not o.name.endswith("~"):
            o.location = ((x % 9) * 3.4 - 13, (x // 9) * 6.5 - 8, 0)
            x += 1
    for area in bpy.context.screen.areas:
        if area.type == "VIEW_3D":
            space = area.spaces.active
            space.shading.color_type = "VERTEX"
            from mathutils import Euler
            space.region_3d.view_location, space.region_3d.view_distance = (0, 0, 0), 34
            space.region_3d.view_rotation = Euler((1.0, 0, pi - .3)).to_quaternion()
    bpy.app.timers.register(lambda: bpy.ops.wm.quit_blender() and None, first_interval=4)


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
    lumen.save(args[0] if args else os.path.join(HERE, "..", "Unity", "Assets", "Resources", "ArenaShow.bytes"), [m.build() for m in models])
    if not bpy.app.background:
        show()
