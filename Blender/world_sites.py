"""Bauten, Weltitems und Questorte der Insel sowie Burg, Riff und Gorillaplanet.

Freie Durchgaenge, Standflaechen und Andockpunkte folgen World/Fernlicht.Collision.cs, World/Fernlicht.RodRoute.cs,
World/Fernlicht.KnightRealm.cs, Rendering/Fernlicht.CrashSite.cs und Story/Fernlicht.ApePlanet.cs.
"""
import hero_forms as hf
import world_forms as wf
from world_forms import *

WOOD, WOOD2 = (150, 96, 60), (104, 64, 46)
LOG, LOG2 = (142, 92, 58), (92, 58, 42)
STONE, STONE2 = (152, 142, 124), (112, 106, 98)
MOSS = (104, 146, 78)


def far():
    return wf.FAR


def plank(m, a, b, w, t, col, up=(0, 1, 0)):
    """Brett mit runden Kanten von a nach b, w breit, t dick."""
    a, b = V(a), V(b)
    d = (b - a).normalized()
    s = d.cross(V(up)).normalized()
    u = s.cross(d)
    e = min(w, t) * .3
    prof = [(w / 2, t / 2 - e), (w / 2 - e, t / 2), (-w / 2 + e, t / 2), (-w / 2, t / 2 - e), (-w / 2, -t / 2 + e), (-w / 2 + e, -t / 2), (w / 2 - e, -t / 2), (w / 2, -t / 2 + e)]
    if far(): prof = [(w / 2, t / 2), (-w / 2, t / 2), (-w / 2, -t / 2), (w / 2, -t / 2)]
    m.loft([[tuple(p + s * x + u * y) for x, y in prof] for p in (a, b)], lambda *q: dim(col, 1 + .18 * noise.noise(V(q[-1]) * 2.3)))


def log(m, a, b, r, col=LOG, point=0, n=10):
    """Rundholz, auf Wunsch oben angespitzt."""
    a, b = V(a), V(b)
    d = (b - a).normalized()
    path = [a, a.lerp(b, .5), b] + ([b + d * point] if point else [])
    prof = [r * 1.04, r * .97, r] + ([r * .08] if point else [])
    N = 6 if far() else n
    u = d.cross(Vector((0, 0, 1)) if abs(d.z) < .9 else Vector((1, 0, 0))).normalized()
    v = d.cross(u)
    k0 = m.r.uniform(.86, 1.12)
    m.loft([[tuple(p + (u * cos(tau * i / N) + v * sin(tau * i / N)) * q) for i in range(N)] for p, q in zip(path, prof)], lambda j, i, p: dim(mix(col, (206, 162, 108), .55 if j == 3 else 0), k0 * (1 + .16 * noise.noise(V(p) * 3))))


# ---------------------------------------------------------------- Weltitems
def lamp():
    m = W("lamp", 1)
    m.lathe((0, 0, 0), (0, 1, 0), [(0, .29), (.06, .30), (.11, .26), (.17, .16), (.24, .115), (.30, .10)], lambda j, i, p: COPPER2 if j < 2 else COPPER, 20)
    m.trunk([(0, .28, 0), (0, .8, 0), (0, 1.32, 0)], [.085, .068, .058], shade(NAVY, NAVY2, .3, 1.4, .1), 16, 8, .12, 0)
    for y in (.42, .86, 1.3): m.torus((0, y, 0), (0, 1, 0), .078, .022, BRASS, 18, 7)
    m.lathe((0, 1.32, 0), (0, 1, 0), [(0, .06), (.05, .15), (.08, .16), (.10, .12)], COPPER, 18)
    m.ell((0, 1.59, 0), (.185, .19, .185), AMBER, 18, 13)
    for i in range(4): m.tube([polar(i * tau / 4 + .4, r, y) for r, y in ((.13, 1.40), (.20, 1.52), (.205, 1.65), (.15, 1.78))], .013, BRASS, 6)
    m.lathe((0, 1.74, 0), (0, 1, 0), [(0, .29), (.03, .30), (.07, .24), (.13, .15), (.17, .06), (.20, .04), (.26, .005)], lambda j, i, p: COPPER if j < 4 else BRASS, 20)
    return m


def crate():
    m = W("crate", 2)
    m.rbox((0, .52, 0), (1.30, 1.10, 1.18), .06, WOOD2, 4)
    for f in (-1, 1):
        for i in range(4):
            y = .14 + i * .255
            plank(m, (-.60, y, f * .60), (.60, y, f * .60), .225, .06, WOOD, (0, 0, 1))
            plank(m, (f * .66, y, -.54), (f * .66, y, .54), .225, .06, WOOD, (1, 0, 0))
    for i in range(5): plank(m, (-.50 + i * .25, 1.06, -.60), (-.50 + i * .25, 1.06, .60), .235, .07, dim(WOOD, 1.08))
    for x in (-1, 1):
        for z in (-1, 1):
            m.rbox((x * .66, .52, z * .60), (.15, 1.12, .15), .05, TEAL)
            for y in (-.0, 1.05): m.rbox((x * .66, y, z * .60), (.18, .15, .18), .06, COPPER)
    m.torus((0, .56, .63), (0, 0, 1), .19, .035, BRASS, 24, 8)
    m.lathe((0, .56, .62), (0, 0, 1), [(0, .19), (.02, .185), (.03, .01)], TEAL, 20)
    m.leaf((-.10, .47, .66), (.7, .7, 0), (.7, -.7, 0), .27, .19, CREAM)
    for x in (-.35, .35): m.tube(smooth([(x - .12, 1.09, 0), (x - .08, 1.12, 0), (x + .08, 1.12, 0), (x + .12, 1.09, 0)], 3), .02, BRASS, 6)
    return m


def jug():
    m = W("jug", 3)
    yellow, pale = (248, 212, 62), (250, 234, 136)
    m.lathe((0, 0, 0), (0, 1, 0), [(.03, .30), (.04, .345), (.10, .36), (.15, .34), (.17, .32)], NAVY, 28)
    m.lathe((0, 0, 0), (0, 1, 0), [(.15, .305), (.19, .33), (.30, .342), (.45, .342), (.55, .325), (.62, .27), (.665, .18), (.685, .11)], lambda j, i, p: pale if j in (4, 5) else yellow, 30)
    for y, r in ((.225, .340), (.535, .330)): m.torus((0, y, 0), (0, 1, 0), r, .024, COPPER, 34, 9)
    m.lathe((0, 0, 0), (0, 1, 0), [(.68, .13), (.72, .125), (.73, .085), (.80, .08), (.82, .05), (.88, .035)], lambda j, i, p: COPPER if j < 2 else BRASS, 18)
    m.torus((0, .845, 0), (0, 1, 0), .13, .026, RED, 26, 9)
    for i in range(3): m.tube([polar(i * pi / 3, .13, .845), polar(i * pi / 3 + pi, .13, .845)], .013, COPPER2, 6)
    for f in (-1, 1):
        m.port((0, .40, f * .335), (0, .12, f), .105, CREAM, BRASS, .03)
        m.tube([(0, .40, f * .372), (.045, .45, f * .368)], .009, RED, 6)
    for w in (1.15, -1.15, 2.0, -2.0): m.ell(polar(w, .338, .39), (.045, .045, .045), TEAL2, 11, 8, 1)
    m.tube(smooth([(.07, .76, 0), (.22, .77, .04), (.35, .65, .07), (.395, .48, .05), (.38, .27, .02)], 7), lambda t: .031 + .005 * cos(t * 90), DARK, 10)
    m.lathe((.38, .30, .02), (0, -1, 0), [(0, .035), (.05, .045), (.09, .055), (.10, .03)], COPPER, 14)
    m.rbox((-.365, .38, 0), (.04, .34, .13), .018, (112, 68, 48))
    m.rbox((-.385, .38, 0), (.03, .10, .17), .012, BRASS)
    return m


def chest():
    m = W("chest", 4)
    m.rbox((0, .33, 0), (1.70, .60, 1.0), .09, TEAL, 5)
    ring = lambda x, g: [(x, .62 + (.44 + g) * sin(a), (.50 + g) * cos(a)) for a in (pi * i / 14 for i in range(15))]
    m.loft([ring(x, g) for x, g in ((-.84, -.05), (-.86, 0), (-.5, .012), (0, .016), (.5, .012), (.86, 0), (.84, -.05))], shade((198, 184, 156), CREAM, .6, 1.05, .1))
    m.rbox((0, .625, 0), (1.76, .07, 1.06), .03, BRASS)
    for x in (-.56, .56):
        m.loft([[tuple(V(p) + Vector((s, 0, 0))) for p in ring(x, g)] for s, g in ((-.085, .0), (-.08, .035), (.08, .035), (.085, 0))], COPPER, (0, 0), False)
        for f in (-1, 1):
            m.rbox((x, .33, f * .505), (.16, .58, .05), .02, COPPER)
            for y in (.14, .5): m.ell((x, y, f * .535), (.026, .026, .02), BRASS, 9, 7)
    for x in (-1, 1):
        for z in (-1, 1): m.ell((x * .80, .08, z * .46), (.11, .09, .11), BRASS, 14, 10, .7)
        m.torus((x * .87, .40, 0), (1, 0, .0), .12, .022, BRASS, 20, 7)
    m.port((0, .60, .52), (0, 0, 1), .125, GLOW)
    for i in range(3): m.rbox((-.14 + .14 * i, .30, .505), (.07, .07, .03), .012, (HOT, RED, CREAM)[i])
    return m


# ---------------------------------------------------------------- Bauten
def dock():
    m = W("dock", 7)
    for i in range(3):
        w = i * tau / 3 + .55
        m.tube(smooth([polar(w, .57, -.14), polar(w, .40, .36), polar(w, .15, 1.02)], 4), lambda t: .10 - .02 * t, NAVY2, 12)
        m.ell(polar(w, .56, -.12), (.14, .09, .14), COPPER, 14, 9)
        m.torus(polar(w, .42, .30), polar(w, -.6, 1), .10, .028, BRASS, 18, 7)
        v = w + tau / 6
        m.tube(smooth([polar(v, .14, 1.34), polar(v, .46, 1.20), polar(v, .70, 1.46), polar(v, .70, 1.94)], 5), lambda t: .088 - .03 * t, BRASS, 12)
        m.ell(polar(v, .47, 1.23), (.115, .115, .115), COPPER, 14, 10)
        m.torus(polar(v, .70, 1.92), (0, 1, 0), .065, .026, COPPER, 16, 7)
        m.tube(smooth([polar(v, .70, 1.93), polar(v, .72, 2.16), polar(v, .60, 2.38)], 4), lambda t: .056 * (1 - t) + .008, GLOW, 10)
    m.lathe((0, 0, 0), (0, 1, 0), [(-.18, .30), (-.05, .31), (.03, .24), (.10, .21), (.62, .205), (.74, .25), (.92, .275), (1.08, .25), (1.18, .19), (1.45, .20), (1.55, .15), (1.84, .12)],
            lambda j, i, p: COPPER if j < 2 else NAVY if j < 5 else TEAL if j < 9 else NAVY2, 26)
    for y, r in ((.12, .225), (.72, .245), (1.12, .235), (1.56, .16)): m.torus((0, y, 0), (0, 1, 0), r, .03, BRASS, 26, 8)
    for f in (-1, 1): m.port((0, .915, f * .262), (0, 0, f), .115, GLOW)
    m.lathe((0, 1.80, 0), (0, 1, 0), [(0, .10), (.06, .13), (.13, .06)], COPPER, 16)
    m.torus((0, 2.185, 0), (0, 0, 1), .255, .066, BRASS, 34, 11)
    for i in range(6): m.torus((.255 * sin(i * tau / 6), 2.185 + .255 * cos(i * tau / 6), 0), (cos(i * tau / 6), -sin(i * tau / 6), 0), .068, .016, COPPER, 14, 6)
    return m


def ruin():
    m = W("ruin", 9)
    lo, hi = (102, 90, 96), (170, 150, 134)
    for s in (-1, 1):
        x = s * 2.26
        m.stone((x, -.28, 0), (.50, .42, .50), lo, hi, s + 2, .06, 18, 9, .6, -.6)
        m.trunk([(x, .08, 0), (x, .9, 0), (x, 1.8, 0), (x, 2.55, 0)], [.35, .34, .33, .32], shade((34, 86, 104), (66, 138, 146), 0, 2.6, .5, 2), 26, 10, .07, 0)
        for y, r in ((.16, .345), (1.30, .335), (2.44, .325)): m.torus((x, y, 0), (0, 1, 0), r, .042, COPPER, 28, 9)
        m.lathe((x, 2.48, 0), (0, 1, 0), [(0, .33), (.10, .39), (.24, .41), (.34, .37)], BRASS, 24)
        for f in (-1, 1):
            m.port((x, 1.86, f * .335), (0, 0, f), .16, (66, 182, 200))
            m.rbox((x, .74, f * .365), (.17, .66, .09), .04, COPPER)
            m.rbox((x, .74, f * .405), (.075, .50, .04), .02, GLOW)
    rib = lambda t, g: Vector(((2.26 + g) * cos(pi * (1 - t)), 2.8 + (2.12 + g) * sin(pi * (1 - t)), 0))
    n = 11
    for i in range(n):  # pralle Keilsteine
        t = (i + .5) / n
        c, d = rib(t, .02), (rib(t + .01, 0) - rib(t - .01, 0)).normalized()
        key = i == n // 2
        R = Matrix((d, d.cross(Vector((0, 0, -1))), Vector((0, 0, 1)))).transposed()
        if R.determinant() < 0: R.col[2] = -R.col[2]
        L = pi * 2.3 / n
        m.rbox(c + d.cross(Vector((0, 0, -1))) * (.03 if key else 0), (L * 1.02, .62 if key else .56 - .05 * (i % 2), .92 if key else .70 - .06 * (i % 2)), .12, mix(lo, hi, (.35, .8, .55, .95)[i % 4]), 4, R)
    for f in (-1, 1): m.port((0, 4.94, f * .46), (0, 0, f), .21, GLOW)
    for i in range(16):  # Efeu
        p = rib(.04 + .3 * i / 16, .3)
        m.leaf(p + Vector((0, 0, .1 * (i % 5 - 2))), polar(i * 2.4, .7, -.3), polar(i * 2.4 + 1.57, 1), .34, .30, mix((56, 112, 72), (120, 166, 88), (i % 4) / 3))
    for x, y in ((-.92, 3.70), (.92, 3.62)):
        m.tube([(x, 4.6, 0), (x, y, 0)], .02, COPPER2, 6)
        m.ell((x, y - .10, 0), (.09, .12, .09), GLOW, 13, 10)
        m.lathe((x, y, 0), (0, -1, 0), [(-.05, .02), (0, .05), (.05, .115), (.06, .09)], BRASS, 16)
    return m


def honeycomb():
    m = W("honeycomb", 6)
    wax, wax2, honey, deep = (206, 156, 44), (160, 108, 34), (244, 176, 40), (96, 46, 20)
    size, cells = .348, []
    for col, top in zip(range(-2, 3), (3, 4, 5, 4, 3)):
        for row in range(top): cells.append((col * 1.5 * size, .34 + (row + (.5 if col % 2 else 0)) * math.sqrt(3) * size * .985, col, row))
    hexa = lambda x, y, r, z: [(x + r * cos(i * tau / 6), y + r * sin(i * tau / 6) * .985, z) for i in range(6)] if far() else [(x + r * cos(i * tau / 12) / max(.92, cos((i % 2) * pi / 6 * .9)), y + r * sin(i * tau / 12) * .985 / max(.92, cos((i % 2) * pi / 6 * .9)), z) for i in range(12)]
    for x, y, col, row in cells:
        d, kind = .31 + .03 * ((col * 3 + row * 2) % 3 - 1) - .015 * row, (col * 5 + row * 3) % 7
        m.loft([hexa(x, y, size * .97, -d), hexa(x, y, size * .99, 0), hexa(x, y, size * .97, d)], wax2, (0, 0))
        for f in (-1, 1):
            if kind in (1, 5): rings = [(.97, d), (.90, d + .045), (.70, d + .05), (.45, d + .085), (.05, d + .10)]
            else: rings = [(.97, d), (.90, d + .045), (.78, d + .04), (.70, d - .02), (.66, d - .15), (.04, d - (.14 if kind in (0, 3) else .17))]
            tone = HOT if kind == 0 else honey if kind == 3 else deep
            if far(): rings = [rings[1], rings[3], rings[-1]]
            m.loft([hexa(x, y, size * r, f * z) for r, z in rings], lambda j, i, p: ((wax, wax2, tone if kind not in (1, 5) else (226, 188, 92))[j]) if far() else dim(wax, 1.12) if j == 1 else wax if j < 3 else ((226, 188, 92) if kind in (1, 5) else wax2 if j == 3 else tone), (0, 1))
    for x, y, f, L in ((-.52, 1.95, 1, .42), (0, 1.24, 1, .34), (.52, 1.35, 1, .46), (1.04, .97, 1, .3), (-1.04, .97, -1, .4), (0, 1.85, -1, .38), (.52, .75, -1, .3)):
        m.tube([(x, y - .14, f * .34), (x, y - .14 - L * .5, f * .37), (x, y - .14 - L, f * .36)], lambda t: .055 - .03 * sin(pi * t), honey, 9)
        m.ell((x, y - .16 - L, f * .36), (.06, .085, .06), HOT, 11, 9)
    for f in (-1, 1): m.tube([(-1.46, .11, f * .35), (1.46, .11, f * .35)], .055, COPPER, 10)
    for s in (-1, 1): m.rbox((s * 1.44, .25, 0), (.14, .52, .78), .05, COPPER2); m.rbox((s * 1.44, .52, 0), (.17, .07, .80), .03, BRASS)
    return m


def igloo():
    """Freier Eingang nach +z: halbe Breite .92, Hoehe 2.08. Waende zwischen Radius 3.45 und 4.4."""
    m = W("igloo", 4)
    prof = [(-.28, 4.36), (.42, 4.36), (1.0, 4.26), (1.55, 4.08), (2.12, 3.78), (2.62, 3.40), (3.08, 2.90), (3.48, 2.28), (3.80, 1.52), (3.98, .80)]
    at = lambda w, r, y: Vector((r * sin(w), y, r * cos(w)))
    for k in range(len(prof) - 1):  # Schneekissen statt Kanten
        (y0, r0), (y1, r1) = prof[k], prof[k + 1]
        count = (18, 18, 17, 17, 16, 14, 11, 9, 6)[k]
        for i in range(count):
            a, b = (i + .5 * (k % 2)) * tau / count, (i + 1 + .5 * (k % 2)) * tau / count
            if (a + b) / 2 > pi: a, b = a - tau, b - tau
            if y1 < 2.2:
                if b <= -.29 or a >= .29: pass
                elif a < -.29: b = -.29
                elif b > .29: a = .29
                else: continue
            u, v = a + .012, b - .012
            nrm = at((a + b) / 2, 1, .35 + .25 * k / 3).normalized()
            q = [at(u, r0, y0 + .015), at(v, r0, y0 + .015), at(v, r1, y1 - .015), at(u, r1, y1 - .015)]
            c = sum(q, Vector()) / 4
            tone = mix((150, 176, 206), (208, 224, 238), m.r.random())
            rings = [[tuple(p - nrm * .12) for p in q], [tuple(p + (c - p) * .03 + nrm * .005) for p in q], [tuple(p + (c - p) * .16 + nrm * .06) for p in q], [tuple(p + (c - p) * .45 + nrm * .085) for p in q]]
            m.loft(rings, lambda j, i, p: dim(tone, (.80, .93, 1.0, 1.05)[j]), (0, 1))
    lining, n = shade((132, 108, 100), (150, 146, 158), 0, 3, .2), 30
    for k in range(len(prof) - 1):
        (y0, r0), (y1, r1) = prof[k], prof[k + 1]
        for i in range(n):
            a, b = i * tau / n, (i + 1) * tau / n
            if y1 < 2.2 and i in (0, 1, n - 2, n - 1) and not (i in (1, n - 2) and False): 
                if i in (0, n - 1): continue
                a, b = (.29, b) if i == 1 else (a, tau - .29)
            for off, col in ((.10, (92, 116, 148)), (.48, lining)):
                m.face([at(a, r0 - off, y0 * (.96 if off > .2 else 1)), at(b, r0 - off, y0 * (.96 if off > .2 else 1)), at(b, max(.02, r1 - off), y1 * (.96 if off > .2 else 1)), at(a, max(.02, r1 - off), y1 * (.96 if off > .2 else 1))], col)
    m.lathe((0, 0, 0), (0, 1, 0), [(3.80, .42), (3.83, .01)], (150, 146, 158), 20)
    m.lathe((0, 0, 0), (0, 1, 0), [(3.90, 1.0), (4.0, .92), (4.05, .6), (4.05, .36)], SNOW, 26)
    m.lathe((0, 0, 0), (0, 1, 0), [(4.0, .36), (4.09, .37), (4.10, .30), (4.04, .28), (4.13, .20), (4.14, .01)], lambda j, i, p: COPPER if j < 3 else BRASS, 24)
    for w in (.95, -.95, 2.1, -2.1):
        m.port(at(w, 4.19, 1.42), at(w, 1, .22), .40, HOT, COPPER, .10)
        m.port(at(w, 3.42, 1.42), -at(w, 1, 0), .36, HOT, BRASS, .05)
    seg = [.33 + i * (tau - .66) / 40 for i in range(41)]
    m.loft([[at(w, r, y) for r, y in ((4.30, -.02), (4.45, .02), (4.475, .08), (4.44, .11), (4.44, .24), (4.47, .27), (4.44, .33), (4.30, .36))] for w in seg], lambda j, i, p: COPPER if i in (0, 1, 2, 5, 6, 7) else TEAL, (1, 1), False)
    # Eingang aus drei Schneewuelsten mit Kupferportal
    arch = lambda w, h, z: [Vector((-w, y, z)) for y in (-.28, .4)] + [Vector((-w * cos(q * pi / 12), 1.05 + (h - 1.05) * sin(q * pi / 12), z)) for q in range(13)] + [Vector((w, y, z)) for y in (.4, -.28)]
    for i in range(4):
        z0, z1 = 3.45 + i * .53, 3.45 + (i + 1) * .53
        m.loft([arch(.93, 2.08, z0), arch(1.34, 2.36, z0 + .01), arch(1.42, 2.44, z0 + .10), arch(1.42, 2.44, z1 - .10), arch(1.34, 2.36, z1 - .01), arch(.93, 2.08, z1), arch(.93, 2.08, z0)],
               lambda j, i, p: (150, 122, 108) if j in (0, 5, 6) else mix(SNOW2, SNOW, .55 + .5 * noise.noise(V(p) * 1.3)), (0, 0), False)
    m.loft([arch(.94, 2.09, 5.52), arch(1.40, 2.42, 5.54), arch(1.46, 2.48, 5.60), arch(1.44, 2.46, 5.68), arch(1.32, 2.36, 5.74), arch(1.02, 2.15, 5.74), arch(.94, 2.09, 5.70), arch(.94, 2.09, 5.52)], lambda j, i, p: BRASS if j in (4, 5) else COPPER, (0, 0), False)
    for s in (-1, 1):
        m.tube(smooth([(s * 1.20, 1.55, 5.72), (s * 1.20, 1.72, 5.80), (s * 1.20, 1.70, 5.84)], 3), .025, BRASS, 7)
        m.lantern((s * 1.20, 1.68, 5.80), .11, HOT, COPPER)
    m.rbox((0, 2.27, 5.76), (.58, .24, .07), .03, TEAL)
    m.port((0, 2.27, 5.79), (0, 0, 1), .07, GLOW)
    # Einrichtung an der Wand, der begehbare Kreis bleibt frei
    m.lathe((0, 0, -.2), (0, 1, 0), [(.03, 2.32), (.055, 2.28), (.06, 1.95), (.062, 1.93), (.064, 1.6), (.066, 1.58), (.068, .9), (.07, .88), (.072, .01)], lambda j, i, p: ((112, 60, 48), (112, 60, 48), (112, 60, 48), (204, 168, 112), (204, 168, 112), (46, 88, 104), (46, 88, 104), (188, 92, 62), (188, 92, 62))[j], 40)
    m.rbox((0, .40, -3.1), (2.5, .50, .76), .10, COPPER2)
    m.rbox((0, .71, -3.1), (2.42, .16, .74), .075, (206, 186, 158))
    m.rbox((.35, .77, -3.08), (1.55, .11, .78), .05, (186, 84, 62))
    m.rbox((-.90, .84, -3.12), (.50, .17, .44), .08, CREAM)
    M = Matrix.Rotation(-1.0, 3, 'Y')
    m.rbox((2.75, .60, -1.75), (.9, 1.14, .47), .08, TEAL, 4, M)
    m.port((2.55, .86, -1.63), (-.84, 0, .54), .15, GLOW)
    for y in (.32, .55): m.rbox((2.555, y, -1.63), (.62, .06, .06), .025, BRASS, 3, M)
    m.lathe((-2.72, 0, -1.6), (0, 1, 0), [(.02, .32), (.08, .38), (.40, .42), (.74, .38), (.90, .24), (.95, .23), (.96, .10), (1.2, .09), (2.35, .09)], lambda j, i, p: COPPER if j < 5 else COPPER2, 26)
    m.port((-2.45, .46, -1.32), (.7, 0, .7), .16, HOT, BRASS)
    m.tube([(0, 3.72, 0), (0, 3.05, 0)], .018, DARK, 6)
    m.lantern((0, 3.08, 0), .19, HOT)
    return m


def igloo_door():
    m = W("iglooDoor", 5)
    arch = lambda w, h, z, low: [(w, low, z), (w, .4, z)] + [(w * cos(q * pi / 14), 1.05 + (h - 1.05) * sin(q * pi / 14), z) for q in range(15)] + [(-w, .4, z), (-w, low, z)]
    m.loft([arch(.86, 2.01, -.08, -.24), arch(.91, 2.06, -.04, -.25), arch(.91, 2.06, .05, -.25), arch(.86, 2.0, .11, -.20), arch(.78, 1.92, .11, -.12), arch(.75, 1.89, .06, -.09), arch(.5, 1.5, .09, .2), arch(.1, 1.1, .10, .8)],
           lambda j, i, p: SNOW2 if j < 2 else COPPER if j < 5 else mix(TEAL, TEAL2, .3 * (j - 5)))
    m.port((0, 1.42, .09), (0, 0, 1), .22, HOT, BRASS)
    m.rbox((0, .72, .14), (1.62, .16, .10), .045, BRASS)
    for s in (-1, 1): m.rbox((s * .70, .72, .165), (.15, .29, .11), .045, COPPER)
    m.torus((0, .72, .21), (0, 0, 1), .10, .022, RED, 22, 8)
    return m


def lattice(m, half, levels, skip=()):
    corners = [(-1, -1), (1, -1), (1, 1), (-1, 1)]
    for k, (a, b) in enumerate(zip(levels, levels[1:])):
        if k in skip: continue
        ha, hb = half(a), half(b)
        for i, (x, z) in enumerate(corners):
            u, v = corners[(i + 1) % 4]
            m.tube([(x * ha, a, z * ha), (x * hb, b, z * hb)], .062, (206, 200, 184) if k % 2 == 0 else (192, 90, 54), 9)
            m.tube([(x * ha, a, z * ha), (u * hb, b, v * hb)], .022, STEEL2, 6)
            m.tube([(u * ha, a, v * ha), (x * hb, b, z * hb)], .022, STEEL2, 6)
            m.tube([(x * hb, b, z * hb), (u * hb, b, v * hb)], .034, BRASS, 7)
            m.ell((x * hb, b, z * hb), (.085, .085, .085), COPPER, 10, 8)


def relay():
    m = W("relay", 14)
    keys = [(0, .68), (5.9, .44), (11.2, .26), (13, .2)]
    half = lambda y: hf.cr(keys, y)[0]
    lattice(m, half, [0, 1.55, 3.0, 4.35, 5.6, 7.35, 8.5, 9.55, 10.5, 11.3], (4,))
    for x in (-1, 1):
        for z in (-1, 1): m.ell((x * .67, .05, z * .67), (.19, .12, .19), COPPER2, 14, 9, .7)
    m.lathe((0, 0, 0), (0, 1, 0), [(5.45, .34), (5.62, .58), (5.85, .74), (6.4, .80), (6.95, .74), (7.15, .60), (7.32, .40), (7.42, .28)], lambda j, i, p: COPPER if j < 2 else TEAL if j < 5 else CREAM, 32)
    for y, r in ((5.82, .75), (6.98, .74)): m.torus((0, y, 0), (0, 1, 0), r, .055, COPPER, 36, 9)
    for i in range(6): m.port(polar(tau / 12 + i * tau / 6, .78, 6.40), polar(tau / 12 + i * tau / 6, 1), .20, HOT if i % 3 else GLOW)
    m.torus((0, 7.78, 0), (0, 1, 0), .78, .028, BRASS, 36, 7)
    for i in range(8): m.tube([polar(i * tau / 8, .60, 7.14), polar(i * tau / 8, .78, 7.40), polar(i * tau / 8, .78, 7.78)], .02, BRASS, 6)
    c, d = Vector((0, 4.95, .74)), Vector((0, .25, 1)).normalized()  # Schuessel nach vorne
    m.lathe(c, d, [(-.10, .10), (-.05, .32), (.08, .66), (.30, .98), (.33, 1.0), (.30, .94), (.12, .62), (0, .30), (-.03, .02)], lambda j, i, p: COPPER if j in (3, 4, 5) else CREAM, 36)
    tip = c + d * .72
    for i in range(3): m.tube([c + d * .30 + Vector((cos(i * tau / 3 + .5) * .92, sin(i * tau / 3 + .5) * .92, 0)), tip], .017, STEEL2, 6)
    m.ell(tip, (.10, .10, .13), GLOW, 13, 10)
    m.tube([(0, 4.9, .2), c], .11, COPPER2, 12)
    for h, t in ((8.5, 0), (9.75, pi / 2)):
        for s in (-1, 1):
            e = Vector((s * cos(t), 0, s * sin(t)))
            m.tube([e * .25 + Vector((0, h, 0)), e * .70 + Vector((0, h, 0))], .032, STEEL2, 7)
            m.lathe(e * .64 + Vector((0, h, 0)), e, [(0, .10), (.03, .25), (.18, .27), (.22, .24), (.24, .02)], lambda j, i, p: CREAM if j < 3 else TEAL, 22)
    for k in range(3): m.torus((0, 11.60 + k * .13, 0), (0, 1, 0), .13, .07, CREAM if k % 2 else TEAL, 22, 9)
    m.lathe((0, 0, 0), (0, 1, 0), [(11.2, .36), (11.32, .38), (11.42, .2), (11.5, .13), (11.96, .12), (12.0, .31), (12.06, .33), (12.08, .1)], COPPER, 24)
    for i in range(6): m.tube(smooth([polar(i * tau / 6, r, h) for r, h in ((.30, 12.04), (.42, 12.32), (.37, 12.62), (.10, 12.86))], 3), .022, BRASS, 7)
    m.ell((0, 12.41, 0), (.22, .24, .22), (238, 98, 58), 16, 12)
    m.ell((0, 12.88, 0), (.12, .06, .12), COPPER, 12, 8)
    return m


def relay_foot():
    m = W("relayFoot", 15)
    lattice(m, lambda y: .74 - .06 * y / 6, [6 * k / 5 for k in range(6)])
    for x in (-1, 1):
        for z in (-1, 1): m.ell((x * .74, .04, z * .74), (.18, .11, .18), COPPER2, 14, 9, .7)
    for i in range(14): m.tube([(-.16, .35 + i * .41, .74), (.16, .35 + i * .41, .74)], .02, BRASS, 6)
    for s in (-1, 1): m.tube([(s * .16, .05, .76), (s * .16, 5.95, .70)], .022, BRASS, 6)
    return m


# ---------------------------------------------------------------- Wrack
def wing_profile(x):
    st = [(1.0, -.36, .1, 1.34, .17), (2.4, -.36, .05, 1.26, .16), (3.9, -.34, -.05, 1.05, .13), (5.2, -.28, -.18, .82, .10), (6.3, -.20, -.32, .60, .07), (6.95, -.16, -.42, .30, .03)]
    return hf.cr(st, x)


def hull_profile(z):
    keys = [(-5.35, .42, .60, .62), (-4.9, .40, .82, .84), (-3.6, .25, 1.10, 1.13), (-2, .10, 1.27, 1.33), (0, .05, 1.33, 1.42), (1.5, .05, 1.31, 1.40), (2.9, -.04, 1.18, 1.22), (4.2, -.18, .86, .87), (5.0, -.28, .56, .56), (5.55, -.35, .33, .31), (5.95, -.42, .10, .09)]
    return hf.cr(keys, z)


def plane(whole=False, fine=False):
    """Rumpf entlang z, Nase vorne. Brandstellen wie WreckFires, Umriss wie BuildHulls.

    whole: planeWhole fuer den Start im Intro (build_spaceport.py), gleicher Ursprung und Umriss, rechts wie links, ohne Schaeden."""
    m = W("planeWhole" if whole else "plane", 31)
    burns = [((1.15, .75, -1.0), 1.7), ((5.55, -.1, 0), 1.1), ((3.23, .4, -1.3), 1.0), ((-.35, 1.0, -4.5), 1.1)]
    soot = (34, 30, 32)

    def sooty(col, p):
        if whole: return mix(soot, col, 1 + .10 * noise.noise(V(p) * 2.4))
        clean = min(1, max(.08, min((math.dist(p, a) - r * .4) / r for a, r in burns)))
        return mix(soot, col, min(clean, max(.35, (6.3 - p[2]) / 1.6)) + .10 * noise.noise(V(p) * 2.4))

    steps = 96 if fine else 40
    zs = [-5.35 + 11.3 * i / steps for i in range(steps + 1)]
    n = 64 if fine else 30
    leak = lambda p: max(1 - math.dist(p, (1.22, .62, -1.0)) / (.82 + .16 * sin(p[2] * 9 + p[1] * 7)), 1 - math.dist(p, (-.35, 1.08, -4.5)) / (.42 + .10 * sin(p[2] * 13)))
    rings = []
    for z in zs:
        y, rx, ry = hull_profile(z)
        ring = []
        for i in range(n):
            a = tau * i / n
            p = Vector((rx * cos(a), y + ry * sin(a), z))
            if not whole and leak(p) > 0: p = Vector((0, y, z)) + (p - Vector((0, y, z))) * .80  # eingedrueckte, offene Huelle
            ring.append(tuple(p))
        rings.append(ring)

    def paint(j, i, p):
        a, z = tau * i / n, p[2]
        up = sin(a)
        if not whole and leak((p[0] * 1.2, p[1] * 1.2, z)) > .0: return dim(soot, .7 + .3 * (j % 2))
        col = NAVY if up < -.30 else COPPER if up < -.10 else TEAL if up > .94 else RED if 3.4 < z < 4.3 else CREAM
        return sooty(dim(col, .95 if j % 5 == 0 else 1), p)

    m.loft(rings, paint)
    for z in (-4.3, -2.6, .55, 2.1, 4.7):
        y, rx, ry = hull_profile(z)
        m.tube([(rx * 1.012 * cos(tau * i / 34), y + ry * 1.012 * sin(tau * i / 34), z) for i in range(34)], .036, COPPER, 7, closed=True)
    for z in () if whole else (-1.8, -1.35, -.9, -.45): m.tube([(1.20 * cos(a), .06 + 1.28 * sin(a), z) for a in (.05 + .18 * k for k in range(7))], .05, STEEL2, 7)
    for y, x, col in () if whole else ((.42, 1.12, (240, 96, 34)), (.74, 1.02, (255, 190, 60)), (1.0, .80, GLOW)): m.tube(smooth([(x - .03, y, -1.9), (x + .10, y + .05, -1.3), (x, y - .06, -.8), (x + .08, y, -.25)], 4), .036, col, 8)
    for q, r in () if whole else (((1.42, .1, -1.75), .9), ((1.0, 1.28, -.35), 2.2), ((1.42, .30, -.15), 1.2), ((.55, 1.52, -1.35), 2.8)):  # aufgebogene Bleche
        m.leaf(q, (cos(r) * .8 + .5, .5 + sin(r) * .3, .3), (0, .3, 1), .62, .5, sooty(CREAM, q), BROAD, .3, -.3)
    for s in (-1, 1):
        for z in (1.35, .15, -1.75, -2.75) if s < 0 or whole else (1.35, -2.9, -3.7):
            y, rx, ry = hull_profile(z)
            m.port((s * rx * .955, y + ry * .30, z), (s, .3, 0), .19, HOT if z == 1.35 else (76, 146, 166), COPPER)
    # Glaskanzel
    can = [(1.1, .52, .92, .30), (1.5, .74, .86, .72), (2.3, .86, .72, 1.02), (3.1, .80, .56, .98), (3.8, .62, .36, .70), (4.4, .34, .14, .34)]
    rows = [[(w * cos(pi * i / 16) * 1.04, y + h * sin(pi * i / 16) ** .8, z) for i in range(17)] for z, w, y, h in ((z,) + hf.cr(can, z) for z in (1.1 + 3.3 * k / 11 for k in range(12)))]
    m.loft(rows, lambda j, i, p: (30, 30, 40) if (not whole and j in (6, 7) and i in (4, 5, 6)) else mix((26, 60, 88), (92, 158, 180), .5 + .5 * sin(i * .6 + j * .25)), (1, 1), False)
    for k in (0, 4, 8, 11): m.tube(rows[k], .042, COPPER if k in (0, 11) else NAVY, 7)
    for i in (0, 5, 11, 16): m.tube([r[i] for r in rows], .034, COPPER if i in (0, 16) else NAVY, 7)
    m.torus((0, -.30, 5.15), (0, 0, 1), .50, .065, COPPER, 28, 8)
    m.tube(smooth([(.05, -.42, 5.85), (.05, -.42, 6.15), (.05, -.42, 6.42)] if whole else [(.05, -.42, 5.85), (.12, -.36, 6.15), (.30, -.20, 6.38)], 3), lambda t: .036 - .02 * t, BRASS, 8)
    # Tragflaechen mit runden Kanten, die rechte ist geknickt
    for s in (-1, 1):
        ok = whole or s < 0
        st = [(1.0, -.36, .1, 1.34, .17), (2.4, -.36, .05, 1.26, .16), (3.9, -.34, -.05, 1.05, .13), (5.2, -.28 if ok else -.16, -.18, .82, .10), (6.3, -.20 if ok else -.42, -.32, .60, .07), (6.95, -.16 if ok else -.62, -.42, .30, .03)]
        rows = []
        slices = 30 if fine else 15
        for q in range(slices + 1):
            x = 1.0 + 5.95 * q / slices
            y, z, c, t = hf.cr([(a, b, c, d, e) for a, b, c, d, e in st], x)
            if not ok and 5.0 < x < 6.1: c *= .72 + .2 * sin(q * 5)
            rows.append([(s * x, y + t * sin(tau * i / 14), z + c * cos(tau * i / 14)) for i in range(14)])
        m.loft(rows, lambda j, i, p: sooty(RED if 11 <= j * 15 / slices < 13 else BRASS if i in (0, 13, 1) else CREAM if p[1] > -.36 + .02 * j * 15 / slices else NAVY, p))
        m.ell(rows[-1][0], (.10, .10, .10), GLOW if s < 0 else RED, 11, 9)
        # Triebwerke als bauchige Faesser
        c = Vector((s * 3.23, -.22, 0))
        m.lathe(c, (0, 0, -1), [(-1.75, .02), (-1.72, .30), (-1.45, .58), (-.9, .76), (0, .80), (.7, .74), (1.15, .60), (1.25, .62), (1.75, .80), (1.85, .80), (1.80, .72), (1.30, .50), (1.05, .02)],
                lambda j, i, p: sooty(COPPER if j in (1, 2, 8, 9) else TEAL if j in (3,) else CREAM if j < 6 else NAVY2, p) if j < 10 else ((236, 92, 36) if not ok and j > 10 else (58, 48, 52)), 30)
        for z in (-.95, .55): m.torus(c - Vector((0, 0, z)), (0, 0, 1), .775, .045, BRASS, 34, 8)
        m.limb([c + Vector((-s * .7, .1, .1)), (s * 1.9, -.2, .1), (s * 1.2, -.2, .1)], .22, .24, NAVY)
        # schraege Leitflossen
        rows = [[(s * (.45 + (1.95 + .1) * t) + .06 * sin(tau * i / 12) * s, .75 + 1.45 * t + .05 * sin(tau * i / 12), -4.75 - .55 * t + (.78 - .36 * t) * cos(tau * i / 12)) for i in range(12)] for t in (0, .35, .7, .93, 1.0)]
        m.loft(rows, lambda j, i, p: sooty(RED if j > 2 else TEAL if i in (0, 1, 11) else CREAM, p))
    m.lathe((0, .42, -5.2), (0, 0, -1), [(0, .62), (.12, .70), (.65, .86), (.95, .90), (1.03, .88), (.98, .80), (.5, .58), (.2, .02)], lambda j, i, p: COPPER if j in (0, 3, 4, 5) else NAVY2 if j < 3 else ((255, 150, 50) if j == 7 else (214, 74, 34)), 32)
    for i in range(0 if whole else 9):  # Truemmer rund um den Rumpf
        w = i * .72 + .2
        m.leaf(polar(w, 2.3 + .35 * (i % 4), -1.45), polar(w * 3, 1, .2), polar(w * 3 + 1.57, 1), .5, .45, sooty((CREAM, NAVY2, COPPER)[i % 3], (9, 9, 0)), BROAD, .3)
    return m


# ---------------------------------------------------------------- Angelroute, Iglu innen, Kleinteile
def cut_trunk(index):
    m = W("kitTrunk%d" % index, 31 + index)
    tall = (2.6, 5.2, 7.8)[index]
    bark = shade((82, 52, 44), (140, 92, 66), -tall, 0, .8, 2.4, index)
    ys = [0, -.06, -.14] + [-.14 - (tall - .9) * k / (3 + 2 * index) for k in range(1, 4 + 2 * index)] + [-tall + .3, -tall, -tall - 1.5]
    rs = [.90, .95, .97] + [.93 + .02 * (k % 2) for k in range(3 + 2 * index)] + [1.06, 1.42, 1.75]
    n, rings = 26, []
    for y, r in zip(ys, rs):
        foot = max(0, (r - 1) / .75)
        rings.append([tuple(polar(tau * i / n, r * (1 + .035 * cos(9 * tau * i / n) + .16 * foot * cos(5 * tau * i / n + index) + .02 * noise.noise(Vector((i, y, 0)))), y)) for i in range(n)])
    m.loft(rings, lambda j, i, p: (176, 128, 86) if j == 0 else bark(p), (0, 1))
    m.lathe((0, 0, 0), (0, 1, 0), [(0, .91), (.002, .82), (.004, .80), (.005, .60), (.006, .575), (.007, .36), (.008, .335), (.009, .12), (.01, .01)], lambda j, i, p: (156, 106, 68) if j in (0, 2, 4, 6) else (212, 166, 112), 26)
    for i in range(5):
        w = i * 1.3 + index
        m.ell(polar(w, .93, -.06), (.22, .065, .17), mix((86, 130, 70), (142, 170, 86), i / 4), 13, 7)
    for i in range(3 + 2 * index):
        w, y = i * 2.4 + 1, -.6 - (tall - 1.2) * (i + .5) / (3 + 2 * index)
        m.lathe(polar(w, .95, y), (0, 1, 0), [(-.06, .04), (-.01, .22), (.03, .23), (.09, .12), (.11, .01)], (222, 112, 58), 16)
    w = 2.2 + index
    m.limb([polar(w, .8, -tall * .42), polar(w, 1.15, -tall * .42 + .12), polar(w, 1.42, -tall * .42 + .34)], .20, .13, bark, 11)
    m.band((0, -.42, 0), .985, .13, BRASS, None, 0, 9)
    return m


def perch():
    m = W("kitPerch", 5)
    lo, hi, n = (84, 72, 82), (172, 146, 126), 24
    prof = [(0, 1.44), (-.03, 1.60), (-.12, 1.72), (-.42, 1.76), (-.62, 1.48)]
    y = -.62
    while y > -10.4:
        t = min(1, -y / 10.4)
        shelf = 1.40 + .72 * t ** 1.6
        prof += [(y - .28, shelf * 1.06), (y - .85, shelf * 1.12), (y - 1.12, shelf * .97)]
        y -= 1.2
    prof += [(-12.0, 2.75)]
    m.loft([[tuple(polar(tau * i / n + .04 * k, r * (1 + (.0 if k < 2 else .11) * noise.noise(Vector((sin(tau * i / n) * 1.5, yy * .7, cos(tau * i / n) * 1.5)))), yy)) for i in range(n)] for k, (yy, r) in enumerate(prof)], shade(lo, hi, -9, 0, 1.0, 1.1), (0, 1))
    m.lathe((0, 0, 0), (0, 1, 0), [(0, 1.46), (.004, 1.1), (.006, .6), (.008, .01)], shade((112, 118, 66), (170, 158, 82), -.5, .5, 1.4, 2), 24)
    for i in range(8): m.ell(polar(i * .8, 1.52, -.07), (.30, .085, .24), mix((112, 128, 66), (196, 140, 62), i % 3 / 2), 13, 7)
    for i in range(5): m.stone(polar(i * tau / 5, .18, .06), (.14, .12, .14), lo, hi, i, .1, 10, 7)
    for k in range(4): m.port(polar(.6 + k * 1.7, 1.52 + .10 * k, -2.0 - 1.9 * k), polar(.6 + k * 1.7, 1), .13, GLOW, COPPER)
    return m


def chair():
    m = W("kitChair", 6)
    m.lathe((0, 0, 0), (0, 1, 0), [(.355, .15), (.375, .245), (.41, .262), (.425, .24)], TEAL, 26)
    m.lathe((0, 0, 0), (0, 1, 0), [(.415, .235), (.44, .256), (.465, .24), (.475, .15), (.47, .01)], (206, 82, 58), 26)
    m.torus((0, .435, 0), (0, 1, 0), .252, .012, BRASS, 30, 6)
    for i in range(6):
        w = tau * i / 6 + tau / 12
        m.tube(smooth([polar(w, .15, .38), polar(w, .235, .24), polar(w, .27, .10), polar(w, .34, .035)], 3), lambda t: .026 - .008 * t, BRASS if i % 2 else COPPER, 9)
        m.ell(polar(w, .345, .03), (.034, .03, .034), BRASS, 10, 8)
    m.torus((0, .20, 0), (0, 1, 0), .245, .012, BRASS, 28, 6)
    for s in (-1, 1): m.tube(smooth([(.13 * s, .38, -.19), (.16 * s, .58, -.275), (.15 * s, .80, -.31)], 3), .018, BRASS, 8)
    m.ell((0, .755, -.325), (.245, .19, .042), TEAL, 26, 14, .8)
    m.ell((0, .755, -.298), (.20, .15, .040), (226, 118, 80), 24, 12, .8)
    return m


def table():
    m = W("kitTable", 7)
    m.lathe((0, 0, 0), (0, 1, 0), [(0, .22), (.03, .24), (.055, .17), (.10, .065), (.28, .055), (.48, .05), (.54, .13)], lambda j, i, p: TEAL if j < 3 else COPPER, 24)
    m.lathe((0, .55, 0), (0, 1, 0), [(0, .30), (.012, .36), (.035, .372), (.048, .355), (.05, .01)], lambda j, i, p: BRASS if j < 2 else (186, 124, 78), 36)
    for s in (-1, 1):
        x = .19 * s
        m.lathe((x, .60, .02), (0, 1, 0), [(0, .05), (.015, .058), (.05, .098), (.066, .106), (.064, .094), (.054, .088), (.055, .01)], lambda j, i, p: CREAM if j in (3, 4) else TEAL2 if j < 3 else (232, 146, 70), 24)
        m.ell((x + .02, .657, .04), (.03, .012, .018), (246, 214, 150), 10, 6)
        m.ell((x - .035, .657, 0), (.022, .011, .02), (112, 168, 84), 10, 6)
        m.tube([(x + .10 * s, .606, .13), (x + .02 * s, .606, .16)], .008, BRASS, 6)
        m.ell((x, .607, .165), (.026, .008, .018), BRASS, 10, 6)
    return m


def igloo_room():
    m = W("kitIglooRoom", 8)
    m.lathe((-2.52, .92, -1.42), (0, 1, 0), [(0, .15), (.03, .20), (.12, .222), (.20, .205), (.222, .222), (.215, .19), (.18, .185), (.182, .01)], lambda j, i, p: COPPER if j < 4 else BRASS if j < 6 else (232, 146, 70), 26)
    m.tube([(-2.44, 1.06, -1.38), (-2.36, 1.36, -1.30)], .014, WOOD, 7)
    tones = [(206, 82, 58), (70, 150, 150), (222, 180, 92), (128, 90, 160), (96, 160, 92)]
    for k, y in enumerate((.55, 1.0, 1.45)):
        for a, b in ((1.38, 1.68), (1.68, 1.98)): plank(m, polar(-a, 3.17, y + .02), polar(-b, 3.17, y + .02), .30, .045, WOOD)
        for i in range(5):
            h = m.r.uniform(.13, .24)
            m.lathe(polar(-(1.44 + .48 * i / 4), 3.17, y + .04), (0, 1, 0), [(0, .05), (.02, .062), (h, .062), (h + .02, .04), (h + .03, .048), (h + .05, .046), (h + .055, .01)], lambda j, q, p: BRASS if j > 3 else tones[(i + 2 * k) % 5], 16)
    line = [Vector((-1.55 + 3.1 * i / 10, 2.05 - .16 * sin(pi * i / 10), -2.72)) for i in range(11)]
    m.tube(line, .009, CREAM, 6)
    for i in (1, 3, 5, 7, 9):
        c = (222, 130, 92) if i % 4 == 1 else (150, 176, 190)
        m.ell(line[i] - Vector((0, .17, 0)), (.05, .13, .026), c, 12, 9)
        m.leaf(line[i] - Vector((0, .27, 0)), (0, -1, 0), (1, 0, 0), .11, .13, dim(c, .85))
    m.lathe((2.62, 1.18, -1.62), (0, 1, 0), [(0, .19), (.02, .21), (.14, .20), (.18, .16), (.185, .01)], lambda j, i, p: BRASS if j == 0 else TEAL, 24)
    m.lathe((2.58, 1.42, -1.55), (-.75, .25, .5), [(0, .03), (.10, .045), (.20, .11), (.26, .18), (.25, .16), (.12, .02)], lambda j, i, p: COPPER if j < 3 else BRASS, 24)
    for s in (-1, 1): m.lathe((1.2 * s, 0, .2), (0, 1, 0), [(.055, .54), (.075, .53), (.095, .47), (.098, .01)], (232, 226, 216), 22)
    return m


def boulder():
    m = W("kitBoulder", 9)
    lo, hi, n, k = (96, 84, 82), (176, 156, 134), 26, 17
    rings = []
    for j in range(k + 1):
        a = -pi / 2 * .97 + pi * .97 * j / k
        rings.append([tuple(Vector((cos(a) * sin(tau * i / n), sin(a), cos(a) * cos(tau * i / n))) * (1 - .05 * abs(noise.noise(Vector((cos(a) * sin(tau * i / n), sin(a), cos(a) * cos(tau * i / n))) * 2.2)) * 2)) for i in range(n)])
    m.loft(rings, shade(lo, hi, -1, 1, .7, 2.4))
    for i in range(14):
        w, r = i * 2.4, .12 + .055 * i
        m.ell(polar(w, r, math.sqrt(1 - r * r) - .03), (.20, .06, .17), mix((112, 122, 64), (206, 148, 62), i % 4 / 3), 12, 7)
    m.torus((0, 0, 0), (.3, 1, .15), .985, .035, COPPER, 44, 7)
    return m


def clod(name, lo, hi, extra):
    m = W(name, len(name))
    m.stone((0, 0, 0), (.80, .64, .76), lo, hi, len(name), .16, 14, 9, .9)
    m.stone((.55, .18, .42), (.36, .34, .36), lo, hi, 2, .14, 10, 7)
    m.stone((-.45, -.2, .5), (.30, .26, .28), lo, hi, 5, .14, 10, 7)
    for i in range(5): m.leaf(polar(i * 1.4, .45, .5), polar(i * 1.4, 1, .5), polar(i * 1.4 + 1.57, 1), .34, .24, extra)
    return m


def branch():
    m = W("kitBranch", 10)
    bark = shade((62, 46, 56), (104, 74, 74), -.4, .4, .8, 3)
    m.limb([(0, -.36, -.24), (0, -.12, .35), (.03, .0, 1.2), (-.04, .06, 2.3)], .20, .05, bark, 12)
    m.limb([(.02, -.04, .9), (.24, .14, 1.35), (.42, .30, 1.6)], .07, .03, bark, 8)
    m.limb([(0, 0, 1.4), (-.22, .16, 1.75), (-.42, .32, 1.95)], .06, .03, bark, 8)
    for c in ((.44, .34, 1.62), (-.44, .36, 1.97), (-.04, .12, 2.32)):
        for i in range(6): m.leaf(c, polar(i * tau / 6, 1, .35), polar(i * tau / 6 + 1.57, 1), .28, .24, mix((42, 124, 76), (112, 176, 84), (i % 3) / 2))
    return m


# ---------------------------------------------------------------- Schwebender Kochtopf neben dem Iglu
def cook_pot():
    """Kochtopf, Ursprung Mitte Unterseite, vorne +z. Oben eine schraege Mikrowellentuer (+20 Grad nach vorne), dahinter
    bei (0, .70, -.29) der Sockel fuer potDisplay. Radius ohne Griffe .50, Hoehe .79. Gezeichnet in
    World/Fernlicht.IglooPot.cs."""
    m = W("cookPot", 41)
    prof = [(0, .01), (0, .30), (.03, .38), (.10, .455), (.22, .495), (.36, .49), (.46, .465), (.48, .50), (.52, .505), (.55, .47), (.58, .40), (.60, .01)]
    m.lathe((0, 0, 0), (0, 1, 0), prof, lambda j, i, p: DARK if j < 3 else mix(COPPER2, COPPER, .4) if j == 3 else TEAL if j < 7 else BRASS if j < 9 else TEAL2, 60)
    m.torus((0, .13, 0), (0, 1, 0), .468, .022, COPPER, 60, 9)
    for i in range(12): m.ell(polar((i + .5) * tau / 12, .503, .50), (.018, .018, .018), dim(BRASS, 1.1), 10, 7)
    for s in (-1, 1):
        for z in (-.11, .11): m.ell((s * .485, .36, z), (.045, .05, .045), COPPER, 14, 10)
        m.tube(smooth([(s * .49, .36, -.11), (s * .60, .37, -.09), (s * .625, .375, 0), (s * .60, .37, .09), (s * .49, .36, .11)], 5), .024, BRASS, 12)
    m.port((0, .29, .487), (0, 0, 1), .085, HOT, BRASS, .035)
    m.lathe((0, .56, -.29), (0, 1, 0), [(0, .13), (.05, .12), (.09, .085), (.14, .08), (.14, .01)], lambda j, i, p: COPPER if j < 2 else BRASS, 30)
    # Mikrowelle: Gehaeuse mit Tuer, Lochblech im Fenster, vom Betrachter vor dem Topf aus rechts (-x) Griff und Tasten
    m.m = hf.T(0, .605, .10) @ hf.RX(.35)
    m.rbox((0, -.025, 0), (.66, .21, .46), .035, CREAM, 5)
    m.rbox((.075, .078, 0), (.47, .035, .41), .015, STEEL, 4)
    m.rbox((.095, .093, 0), (.37, .022, .32), .010, DARK, 4)
    m.rbox((.095, .101, 0), (.33, .014, .28), .006, (116, 62, 34), 3)
    for a in range(9):
        for b in range(7): m.ell((.095 + (a - 4) * .035, .108, (b - 3) * .036), (.010, .003, .010), HOT, 8, 5)
    m.tube(smooth([(-.128, .09, -.15), (-.128, .135, -.13), (-.128, .14, 0), (-.128, .135, .13), (-.128, .09, .15)], 4), .014, BRASS, 11)
    for z in (-.13, .13): m.tube([(.317, .083, z - .04), (.317, .083, z + .04)], .016, COPPER, 11)
    m.rbox((-.240, .078, 0), (.125, .022, .39), .008, NAVY, 3)
    m.rbox((-.240, .090, -.145), (.095, .012, .055), .005, GLOW, 3)
    for a in (-1, 0, 1):
        for b in range(3): m.rbox((-.240 + a * .032, .092, -.075 + b * .036), (.022, .014, .024), .004, CREAM, 2)
    m.lathe((-.240, .085, .11), (0, 1, 0), [(0, .046), (.022, .042), (.028, .034), (.029, .01)], lambda j, i, p: COPPER, 26)
    m.rbox((-.240, .117, .092), (.010, .008, .034), .003, CREAM, 2)
    m.m = hf.T(0, 0, 0)
    return m


def flint_stone():
    """Feuerstein, Ursprung in der Mitte, Schlagflaeche auf x = +.07. Das Spiel zeichnet ihn zweimal, einmal gewendet."""
    m = W("flintStone", 42)
    rows = [(-.085, .022), (-.070, .052), (-.030, .070), (.018, .066), (.052, .046), (.070, .026)]
    rings = []
    for j, (x, r) in enumerate(rows):
        turn = .45 * (j % 2)
        rings.append([(x, r * m.r.uniform(.86, 1.14) * sin(tau * i / 7 + turn), 1.12 * r * m.r.uniform(.86, 1.14) * cos(tau * i / 7 + turn)) for i in range(7)])
    # Kreiderinde hinten, dunkler Feuerstein, helle Bruchkante an der Schlagflaeche
    m.loft(rings, lambda j, i, p: CREAM if j == 0 else mix(CREAM, STEEL2, .45) if j == 1 else (142, 156, 170) if j == 5 else mix((54, 62, 80), (98, 112, 132), (i * 3 + j) % 4 / 3))
    return m


POT_FACE = hf.T(0, .34, -.29) @ hf.RX(-.20)  # Anzeige: Mitte ueber dem Drehpunkt, 11 Grad nach oben geneigt


def pot_display():
    """Rundes Display, schaut nach +z. Ursprung auf der Topfachse in Hoehe .70, der Hals steht hinten bei z = -.29."""
    m = W("potDisplay", 44)
    m.m = hf.T(0, 0, -.29)
    m.tube(smooth([(0, -.02, 0), (0, .06, -.005), (0, .17, -.095), (0, .26, -.125), (0, .32, -.06)], 4), .042, COPPER, 18)
    m.torus((0, .045, 0), (0, 1, 0), .05, .016, BRASS, 26, 8)
    m.m = POT_FACE
    m.lathe((0, 0, 0), (0, 0, 1), [(-.075, .01), (-.075, .13), (-.05, .22), (-.015, .272), (.02, .278), (.02, .24), (.012, .238), (.012, .01)], lambda j, i, p: TEAL if j < 3 else BRASS if j < 5 else (14, 26, 42), 64)
    m.torus((0, 0, .018), (0, 0, 1), .258, .020, BRASS, 64, 10)
    for i in range(8): m.ell((.258 * sin(tau * i / 8), .258 * cos(tau * i / 8), .037), (.010, .010, .006), COPPER2, 10, 6)
    m.torus((0, 0, .014), (0, 0, 1), .226, .004, GLOW, 64, 6)
    m.m = hf.T(0, 0, 0)
    return m


def pot_fish():
    """Fischsymbol mit Fragezeichen auf potDisplay, gleicher Ursprung. Punkte (u, v): u nach rechts, v nach oben aus
    Sicht des Betrachters, h aus der Scheibe heraus."""
    m = W("potFish", 45)
    m.m = POT_FACE

    def flat(points, h, col):  # Flaeche mit Rand
        m.loft([[(-u, v, h - .006) for u, v in points], [(-u, v, h) for u, v in points]], col, (0, 1))

    # Fisch nach den Massen des Modells fish: laengs f (vorne +), quer v, Farben wie dort, Tuerkis leuchtet
    K, U = .225, -.030
    at = lambda f, v: (U + K * f, K * v - .004)
    teal, deep, cream, coral = (30, 226, 232), (18, 104, 176), (255, 240, 189), (255, 115, 51)
    keys = [(-.46, .06), (-.36, .095), (-.18, .185), (.04, .235), (.24, .205), (.40, .125), (.485, .05)]
    half = lambda f: hf.cr(keys, f)[0]
    F = [-.46 + .945 * i / 22 for i in range(23)]
    band = lambda lo, hi, a, b: [at(f, lo * half(f)) for f in F if a <= f <= b] + [at(f, hi * half(f)) for f in reversed(F) if a <= f <= b]
    lobe = [(.034, 0), (-.08, .10), (-.30, .252), (-.23, .10), (-.17, 0), (-.23, -.10), (-.328, -.252), (-.08, -.10)]
    for q in (1, -1): flat([at(-.44 + f, q * abs(v)) for f, v in (lobe[:5] if q > 0 else [lobe[0], *lobe[:3:-1]])], .021, coral)
    flat([at(f, v) for f, v in ((.16, .17), (.06, .33), (-.06, .355), (-.16, .29), (-.27, .24), (-.24, .10))], .021, coral)
    flat([at(f, v) for f, v in ((-.06, -.16), (-.20, -.30), (-.26, -.11))], .021, coral)
    flat(band(-1, 1, -.46, .485), .024, teal)
    flat(band(.62, 1, -.40, .42), .027, deep)
    flat(band(-1, -.45, -.40, .42), .027, cream)
    flat(band(-1, 1, -.29, -.20), .029, coral)
    flat([at(f, v) for f, v in ((.20, .13), (.12, .02), (.19, -.11), (.235, .0))], .030, coral)
    flat([at(f, v) for f, v in ((.10, -.05), (-.10, -.15), (-.02, -.02))], .030, coral)
    disc = lambda f, v, r: [(at(f, v)[0] + r * sin(tau * i / 16), at(f, v)[1] + r * cos(tau * i / 16)) for i in range(16)]
    flat(disc(.335, .06, .0155), .031, BRASS)
    flat(disc(.335, .06, .0125), .033, HOT)
    flat(disc(.345, .06, .0060), .035, DARK)
    # Fragezeichen rechts neben dem Fisch
    curve = [(.106, .052), (.112, .088), (.142, .108), (.172, .088), (.174, .054), (.153, .024), (.142, -.004), (.142, -.030)]
    m.tube([(-u, v, .022) for u, v in smooth(curve, 5)], .0135, HOT, 12)
    m.ell((-.142, -.075, .022), (.018, .018, .0135), HOT, 16, 10)
    m.m = hf.T(0, 0, 0)
    return m


# ---------------------------------------------------------------- Holzburg
def wood_wall():
    m = W("woodWall", 11)
    for i in range(12): log(m, (-2.75 + .5 * i, -.6, .06), (-2.75 + .5 * i, 4.25 + .12 * (i * 5 % 3), .06), .262, mix(LOG, LOG2, (i * 7 % 5) / 6), .52, 11)
    for y in (1.0, 3.4): log(m, (-3, y, -.24), (3, y, -.24), .12, LOG2)
    for y in (1.0, 3.4): m.tube([(-3, y, .325), (3, y, .325)], .045, STEEL2, 7) if not far() else None
    for i in range(5): plank(m, (-3, 3.0, -.42 - .28 * i), (3, 3.0, -.42 - .28 * i), .26, .10, WOOD)
    for x in (-2.4, 0, 2.4):
        log(m, (x, -.6, -1.45), (x, 3.95, -1.45), .10, LOG2)
        log(m, (x, 1.7, -.2), (x, 2.92, -1.35), .08, LOG2)
    log(m, (-3, 3.92, -1.45), (3, 3.92, -1.45), .075, LOG)
    m.port((0, 2.3, .33), (0, 0, 1), .20, CREAM, BRASS, .04)
    return m


def wood_tower():
    m = W("woodTower", 12)
    n = 26
    for i in range(n):
        w = tau * i / n
        log(m, polar(w, 2.72, -.6), polar(w, 2.62, 11.2), .345, mix(LOG, LOG2, (i * 7 % 5) / 6), 0, 9)
    for y, r in ((1.0, 3.07), (5.2, 3.03), (9.6, 2.99)): m.torus((0, y, 0), (0, 1, 0), r, .10, STEEL2 if y != 5.2 else COPPER, 46, 8)
    m.lathe((0, 0, 0), (0, 1, 0), [(10.3, 2.8), (10.9, 3.45), (11.1, 3.5), (11.25, 3.45), (11.25, .02)], shade(LOG2, WOOD, 10.4, 11.3, .4), 34)
    for i in range(16): log(m, polar(tau * i / 16, 3.3, 11.2), polar(tau * i / 16, 3.3, 12.25 if i % 2 else 11.9), .20, LOG, .18, 8)
    for i in range(6): log(m, polar(tau * i / 6 + .2, 2.5, 11.2), polar(tau * i / 6 + .2, 2.5, 13.4), .13, LOG2)
    rows = [(13.0, 3.55), (13.12, 3.75), (13.3, 3.62), (13.9, 2.75), (14.6, 1.75), (15.3, .85), (15.75, .32), (15.9, .12)]  # geschwungenes Hutdach
    m.loft([[tuple(polar(tau * i / 32, r * (1 + (.025 if i % 2 else 0)), y)) for i in range(32)] for y, r in rows], lambda j, i, p: dim((178, 66, 52), (.82 if i % 2 else 1.0) * (1.0 if j % 2 else .9)), (1, 1))
    m.torus((0, 13.12, 0), (0, 1, 0), 3.68, .09, BRASS, 44, 8)
    m.lathe((0, 15.8, 0), (0, 1, 0), [(0, .16), (.12, .22), (.24, .10), (.8, .04)], BRASS, 14)
    for i in range(4):
        w = i * tau / 4 + .5
        for y in (3.4, 7.4): m.port(polar(w, 3.02, y), polar(w, 1), .30, HOT, BRASS, .07)
    return m


def wood_gate():
    m = W("woodGate", 13)
    for s in (-1, 1):
        for x in (2.62, 3.1, 3.42 - .24):
            for z in (-1.2, -.42, .42, 1.2): log(m, (s * x, -.6, z), (s * x, 5.5, z), .27, mix(LOG, LOG2, abs(z) * .5), 0, 9)
        m.rbox((s * 3.05, .25, 0), (1.05, .9, 3.1), .14, STONE2)
        m.port((s * 2.95, 3.2, 1.52), (0, 0, 1), .30, HOT, BRASS)
        for y in (1.6, 4.6): m.rbox((s * 3.0, y, 0), (1.12, .16, 3.0), .05, STEEL2)
        # offene Fluegel
        for i in range(4): plank(m, (s * 2.17, .05, 1.6 + .46 * i), (s * 2.17, 4.5 + .28 * sin(pi * (i + .5) / 4), 1.6 + .46 * i), .45, .16, mix(WOOD, WOOD2, i % 2 * .5), (1, 0, 0))
        for y in (.9, 3.6): m.rbox((s * 2.17, y, 2.3), (.24, .17, 1.8), .05, STEEL2)
        m.torus((s * 2.04, 2.3, 2.9), (1, 0, 0), .17, .035, BRASS, 22, 7)
    for i in range(3): log(m, (-3.4, 5.55 + .5 * i, -.9 + .02 * i), (3.4, 5.55 + .5 * i, -.9), .27, LOG); log(m, (-3.4, 5.55 + .5 * i, .9), (3.4, 5.55 + .5 * i, .9), .27, LOG)
    for i in range(7): plank(m, (-3.3, 6.88, -1.2 + .4 * i), (3.3, 6.88, -1.2 + .4 * i), .38, .12, WOOD)
    for i in range(9):
        for z in (-1.3, 1.3): log(m, (-3.2 + .8 * i, 6.3, z), (-3.2 + .8 * i, 6.95, z), .16, LOG2, .26, 8)
    m.lathe((0, 6.05, 1.12), (0, 0, 1), [(0, .62), (.10, .66), (.16, .60), (.18, .5), (.24, .3), (.26, .01)], lambda j, i, p: BRASS if j < 3 else (178, 66, 52), 32)
    m.ell((0, 6.05, 1.36), (.18, .22, .10), BRASS, 14, 10)
    return m


def wood_keep():
    """Halle 16.6 x 13.4, innen hohl: Seiten bei x +-8, Rueckwand z -6.6, Fassade z 6.7 mit Tor |x| < 4.7."""
    m = W("woodKeep", 14)
    for s in (-1, 1):
        for i in range(22): log(m, (s * 8, -.6, -6.3 + .62 * i), (s * 8, 6.95, -6.3 + .62 * i), .33, mix(LOG, LOG2, (i * 7 % 5) / 6), 0, 9)
        for i in range(6): log(m, (s * (4.95 + .62 * i), -.6, 6.7), (s * (4.95 + .62 * i), 6.95 + max(0, 7.35 - .93 * (4.95 + .62 * i)), 6.7), .33, mix(LOG, LOG2, (i * 5 % 4) / 5), 0, 9)
        for z in (6.2, 2, -2.2):
            m.trunk([(s * 4.6, 0, z), (s * 4.6, 3.8, z), (s * 4.6, 7.9, z)], [.40, .35, .37], shade(WOOD2, WOOD, 0, 8, .6), 18, 6, .06, 0)
            for y in (.5, 6.9): m.torus((s * 4.6, y, z), (0, 1, 0), .39, .06, BRASS, 26, 8)
            m.limb([(s * 4.6, 6.3, z), (s * 3.9, 7.4, z), (s * 2.6, 8.4, z)], .16, .12, LOG2, 8)
        log(m, (s * 4.6, 7.9, -6.6), (s * 4.6, 7.9, 6.9), .22, LOG2)
        for z in (-4.3, -.1, 4.1): m.port((s * 8.32, 4.4, z), (s, 0, 0), .55, HOT, BRASS, .08); m.port((s * 7.68, 4.4, z), (-s, 0, 0), .52, HOT, BRASS, .05)
        # geschwungenes Schindeldach
        prof = [(9.0, 6.75), (8.2, 7.25), (6.4, 8.75), (4.3, 10.6), (2.2, 12.6), (.0, 14.55)]
        P = [hf.cr([(-x, y) for x, y in prof], -9.0 + 9.0 * k / 12)[0] for k in range(13)]
        rows = []
        for k in range(13):
            x, y = 9.0 - 9.0 * k / 12, P[k]
            rows.append([(s * x, y + (.10 if i % 2 else 0) + .25 * (abs(i - 13) / 13) ** 3, -7.7 + 15.6 * i / 26) for i in range(27)])
            if k < 12: rows.append([(s * (x - .72), y + (P[k + 1] - y) * .96 + (.10 if i % 2 else 0) + .25 * (abs(i - 13) / 13) ** 3 + .10, -7.7 + 15.6 * i / 26) for i in range(27)])
        m.loft(rows, lambda j, i, p: dim((174, 62, 50), (.80 if j % 2 == 0 else 1.0) * (1 + .22 * noise.noise(V(p) * 1.4))), (0, 0), False)
        m.loft([[(s * x, y - .16, -7.6), (s * x, y - .16, 7.8)] for x, y in ((9.0, P[0]), (6.75, P[3]), (4.5, P[6]), (2.25, P[9]), (0, P[12]))], WOOD2, (0, 0), False)
        for z in (-7.75, 7.92): m.tube([(s * (9.0 - 9.0 * k / 12), P[k] + .22, z) for k in range(13)], .14, BRASS, 8)
    for i in range(27):
        x = -8.0 + 16.0 * i / 26
        log(m, (x, -.6, -6.6), (x, 6.95 + max(0, 7.35 - .93 * abs(x)), -6.6), .33, mix(LOG, LOG2, (i * 7 % 5) / 6), 0, 9)
    for i in range(15):  # Giebel ueber dem Tor
        x = -4.55 + .65 * i
        log(m, (x, 6.7, 6.7), (x, 6.95 + max(0, 7.35 - .93 * abs(x)), 6.7), .33, mix(LOG, LOG2, (i * 5 % 4) / 5), 0, 9)
    log(m, (-4.9, 6.6, 6.75), (4.9, 6.6, 6.75), .36, LOG2)
    m.port((0, 9.4, 7.05), (0, 0, 1), .95, HOT, BRASS, .14)
    m.tube([(0, 14.62, -7.8), (0, 14.62, 7.95)], .20, BRASS, 10)
    for z in (-7.7, 7.85): m.lathe((0, 14.6, z), (0, 1, 0), [(0, .2), (.06, .26), (.18, .1), (.2, .02)], BRASS, 14)
    for i in range(16): plank(m, (-7.7 + .97 * i + .06, .13, -6.3), (-7.7 + .97 * i + .06, .13, 6.6), .95, .14, mix(WOOD, WOOD2, (i % 3) * .3))
    # Thronpodest, Oberkante .84 ab z = -3.9
    m.rbox((0, .52, -5.1), (6.0, .62, 2.5), .06, STONE2)
    for k in range(3): m.rbox((0, .30 + .15 * k, -2.95 - .32 * k), (6.0, .16 + .02 * k, .50), .05, STONE)
    m.rbox((0, .835, -5.0), (3.4, .02, 2.2), .008, (150, 48, 52))
    plank(m, (0, .215, -2.6), (0, .215, 6.5), 1.7, .03, (150, 48, 52))
    for s in (-1, 1): plank(m, (s * .92, .22, -2.6), (s * .92, .22, 6.5), .12, .03, BRASS)
    return m


def wood_throne():
    m = W("woodThrone", 15)
    m.rbox((0, .24, 0), (1.18, .48, .98), .10, WOOD2)
    m.rbox((0, .52, .05), (.92, .14, .80), .065, (168, 48, 56))
    m.loft([[(x * w, y, -.42 + d) for x in (-1, -.6, 0, .6, 1) for d in (0,)] + [(x * w, y, -.28) for x in (1, .6, 0, -.6, -1)] for y, w in ((.3, .52), (1.2, .54), (1.8, .56), (2.1, .46), (2.28, .22), (2.32, .03))], shade(WOOD2, WOOD, .3, 2.3, .3))
    m.ell((0, 1.28, -.27), (.38, .62, .08), (168, 48, 56), 22, 14, .8)
    for s in (-1, 1):
        m.rbox((s * .52, .80, .06), (.17, .12, .84), .055, WOOD)
        m.ell((s * .52, .82, .47), (.11, .11, .11), BRASS, 14, 10)
        m.limb([(s * .52, .42, .40), (s * .52, .8, .42)], .06, .05, WOOD2)
        m.lathe((s * .52, 1.9, -.35), (0, 1, 0), [(0, .07), (.12, .11), (.30, .05), (.62, .01)], BRASS, 14)
    m.ell((0, 2.46, -.35), (.17, .17, .10), BRASS, 16, 12)
    m.port((0, 2.46, -.26), (0, 0, 1), .07, GLOW)
    return m


def wood_torch():
    m = W("woodTorch", 16)
    log(m, (0, 0, 0), (0, 1.5, 0), .062, LOG2)
    m.lathe((0, 0, 0), (0, 1, 0), [(0, .19), (.05, .18), (.10, .08)], STEEL2, 16)
    m.lathe((0, 1.42, 0), (0, 1, 0), [(0, .07), (.08, .12), (.22, .19), (.33, .19), (.30, .15), (.16, .08), (.15, .01)], lambda j, i, p: COPPER if j < 4 else DARK, 18)
    m.torus((0, 1.3, 0), (0, 1, 0), .075, .02, BRASS, 16, 6)
    return m


def wood_target():
    m = W("woodTarget", 17)
    c, d = Vector((0, 1.42, 0)), Vector((0, .12, 1)).normalized()
    m.lathe(c, d, [(-.12, .60), (-.08, .71), (.04, .72), (.09, .66), (.10, .50), (.105, .48), (.11, .31), (.115, .29), (.12, .12), (.13, .10), (.135, .01)], lambda j, i, p: ((150, 104, 62), (188, 146, 88), (188, 146, 88), CREAM, CREAM, (66, 130, 146), (66, 130, 146), CREAM, (190, 62, 52), (190, 62, 52), (190, 62, 52))[j], 36)
    for s in (-1, 1): log(m, (s * .62, 0, .08), (s * .16, 2.1, -.10), .055, LOG2)
    log(m, (0, 0, -.76), (0, 1.95, -.12), .055, LOG2)
    return m


def wood_barrel():
    m = W("woodBarrel", 18)
    n = 24
    m.loft([[tuple(polar(tau * i / n, r * (1 if i % 2 else .975), y)) for i in range(n)] for y, r in ((0, .32), (.03, .345), (.22, .395), (.45, .415), (.68, .395), (.87, .345), (.90, .32), (.86, .30), (.85, .02))], lambda j, i, p: dim(WOOD, .88 + .24 * ((i // 2) * 7 % 5) / 5))
    for y, r in ((.14, .378), (.45, .418), (.76, .378)): m.torus((0, y, 0), (0, 1, 0), r, .022, COPPER if y == .45 else STEEL2, 30, 7)
    m.tube([(.15, .85, .05), (.15, .93, .05)], .035, BRASS, 9)
    return m


def realm_tree():
    m = W("realmTree", 19)
    bark = shade((104, 68, 50), (156, 108, 74), -.3, 2.2, .5, 3)
    m.trunk([(0, -.3, 0), (0, .15, 0), (.04, 1.1, 0), (0, 2.3, 0)], [.36, .27, .21, .17], bark, 14, 4, .10)
    tones = [((40, 108, 62), (78, 152, 72), (148, 192, 90)), ((46, 116, 56), (92, 160, 70), (160, 196, 92))]
    for i, (w, r, y, s) in enumerate(((.4, .75, 2.75, 1.0), (2.5, .78, 2.95, 1.02), (4.6, .72, 2.7, .98), (0, 0, 3.6, 1.18), (1.5, .3, 4.45, .78))):
        m.cushion(polar(w, r, y), (s, s * .86, s * .98), tones[i % 2], 34, .58, .54, BROAD, -.7)
    for i in range(9): m.ell(polar(i * 2.4, 1.25 + .2 * (i % 2), 2.6 + .17 * i), (.10, .10, .10), (214, 78, 56), 10, 8)
    return m


def realm_bridge():
    m = W("realmBridge", 20)
    bow = lambda z: .06 * (1 - (z / 4.24) ** 2)
    for i in range(17):
        z = -4.0 + .5 * i
        plank(m, (-2.2, bow(z) - .02, z), (2.2, bow(z) - .02, z), .47, .12, mix(WOOD, WOOD2, (i * 5 % 4) / 6))
    for s in (-1, 1):
        for x in (1.4, 2.1): m.tube(smooth([(s * x, -.22, -4.2), (s * x, -.12, 0), (s * x, -.22, 4.2)], 4), .14, LOG2, 9)
        for z in (-3.9, -1.3, 1.3, 3.9):
            log(m, (s * 2.22, -1.6, z), (s * 2.22, 1.05, z), .115, LOG)
            m.ell((s * 2.22, 1.13, z), (.14, .12, .14), BRASS, 14, 10)
        for a, b in ((-3.9, -1.3), (-1.3, 1.3), (1.3, 3.9)): m.tube(smooth([(s * 2.22, .92, a), (s * 2.22, .68, (a + b) / 2), (s * 2.22, .92, b)], 5), .05, (196, 160, 108), 8)
    return m


def realm_land():
    """Wieseninsel nach RealmGround, hier noch eben: Die Huegel der Aussenwiese (RealmRelief) hebt das Spiel beim Laden
    an, siehe ShapeRealm in World/Fernlicht.KnightRealm.cs. Graben zwischen 29.5 und 35.5, ab 64 m abfallend."""
    m = W("realmLand", 21)
    n = 144
    N = lambda x, y, z: noise.noise(Vector((x, y, z)))

    def ground(r):
        if 29.5 < r < 35.5: return -1.15 * min(1, r - 29.5, 35.5 - r)
        return 0 if r < 64 else -.4 * min(1, (r - 64) / 8) - max(0, r - 72) * .65

    def hill(p):  # nur fuer die Farbe, dieselbe Welle wie RealmRelief
        r = math.hypot(p[0], p[2])
        wave = .5 + .30 * sin(p[0] * .121 + 1.3) * cos(p[2] * .104 - .6) + .20 * sin(p[0] * .067 - p[2] * .083 + 2.1)
        return wave * min(1, max(0, (r - 37) / 9))

    def track(p):
        """Ausgetretene Wege: Hof, Tor zur Halle, Bruecke, Landeplatz, Lager des Trolls und ein Rundweg."""
        x, z = p[0], p[2]
        r, edge = math.hypot(x, z), .5 * N(x * .35, 3, z * .35)
        t = 0
        if r < 24.5: t = max(t, min(1, (24.5 - r) * .6) * (.62 + .55 * N(x * .25, 0, z * .25)))
        if -2 < z < 30: t = max(t, 2.4 + edge - abs(x))
        if z >= 28: t = max(t, 2.5 + edge - abs(x - 1.2 * sin((z - 36) * .22) * min(1, max(0, (z - 36) / 6))))
        t = max(t, 4.6 + 2 * edge - math.hypot(x, z - 56))  # Landeplatz
        t = max(t, 3.0 + 2 * edge - math.hypot(x - 13, z - 47))  # Platz des Drachen
        t = max(t, 3.6 + 2 * edge - math.hypot(x + 20.5, z - 49))  # Lager des Trolls
        k = min(1, max(0, -x / 20.5))
        if x < 1 and x > -22: t = max(t, 1.2 + edge - abs(z - (44 + 5 * k + 1.6 * sin(k * 5))))  # Pfad zum Lager
        w = math.atan2(x, z)
        if z < 44: t = max(t, (.85 + edge - abs(r - 44.5 - 2.2 * sin(w * 3) - 1.1 * sin(w * 5 + 1))) * .8)  # Rundweg
        return max(0, min(1, t))

    def paint(j, i, p):
        x, z = p[0], p[2]
        r = math.hypot(x, z)
        c = mix((72, 130, 64), (140, 184, 86), .46 + .8 * N(x * .07, 0, z * .07) + .45 * N(x * .3, 2, z * .3) + .22 * (hill(p) - .5))
        dry = N(x * .055 + 9, 5, z * .055)
        if r > 37: c = mix(c, (186, 186, 100), max(0, dry - .12) * 1.5)  # trockene Kuppen
        c = mix(c, (52, 112, 66), max(0, -dry - .2) * 1.4)  # saftige Senken
        way = track(p)
        c = mix(c, mix((176, 142, 98), (202, 170, 124), .5 + N(x * .8, 1, z * .8)), way)
        if 28.6 < r < 36.4:
            c = mix(c, mix((126, 104, 78), (92, 82, 74), min(1, max(0, -p[1])) + .3 * N(x, 4, z)), .92 if 29.3 < r < 35.7 else .5)
        return mix(c, mix((150, 126, 88), (118, 104, 92), .5 + N(x * .4, 8, z * .4)), (r - 68) / 6)

    radii = [.01, 2, 4, 6, 8, 10, 12, 14, 16, 18, 20, 22, 24, 26, 27.6, 28.8, 29.5, 30, 30.5, 32.5, 34.5, 35, 35.5, 36.3, 37.5]
    radii += [37.5 + 1.75 * k for k in range(1, 16)] + [66, 68, 70, 72, 74.5, 77, 78.5]
    m.loft([[tuple(polar(tau * i / n, r * (1 if r < 70 else 1 + .045 * N(sin(tau * i / n) * 3, r * .2, cos(tau * i / n) * 3)), ground(r))) for i in range(n)] for r in radii], paint, (0, 0))
    # Wasser mit hellen Ringen und Seerosen
    m.loft([[tuple(polar(tau * i / 120, r, -.42 + .012 * sin(i * 1.3 + r * 4))) for i in range(120)] for r in (29.7, 30.6, 31.6, 32.5, 33.4, 34.4, 35.3)], lambda j, i, p: mix((64, 132, 170), (118, 190, 206), .35 + .8 * N(p[0] * .5, 6, p[2] * .5) + (.35 if j in (0, 5) else 0)), (0, 0))
    under = [(78.5, -4.7), (80, -6.4), (78, -8.2), (73, -10.5), (66, -14), (56, -19), (43, -25.5), (30, -32), (18, -38), (8, -43), (1, -45)]
    def cliff(j, i, p):
        band = .5 + .5 * sin(p[1] * 1.5 + 2.4 * N(p[0] * .06, 0, p[2] * .06))  # Gesteinsschichten
        return mix(mix((150, 116, 86), (118, 92, 80), band), (88, 76, 90), j / 9 + .4 * noise.noise(V(p) * .12))
    m.loft([[tuple(polar(tau * i / 72, r * (1 + .13 * N(sin(tau * i / 72) * 2.4, y * .09, cos(tau * i / 72) * 2.4) + .03 * N(i * .9, y * .5, 0)), y + .9 * N(i * .5, y, 0))) for i in range(72)] for r, y in under], cliff)
    # Felszapfen und haengende Wurzeln unter der Insel
    for i in range(16):
        w, r = i * 2.39996 + .4, 16 + 3.4 * i
        top = polar(w, r, -40 + .44 * r)
        m.lathe(top, polar(w, .22, -1), [(-1.5, 2.4 + .05 * r), (1.4, 1.9 + .04 * r), (4.2, 1.1), (7 + (i % 4), .03)], lambda j, k, p: mix((126, 100, 86), (82, 72, 88), j / 3), 9)
    for i in range(26):
        p = polar(i * 2.39996, 77.2, -4.4)
        m.tube(smooth([p, p + Vector((.3 * sin(i), -1.6, .3 * cos(i))), p + Vector((-.2 * sin(i * 2), -3.2 - (i % 3), .4))], 3), lambda t: .09 * (1 - .8 * t), (104, 82, 62), 5)

    free = lambda p, room: track(p) < .1 and not (abs(p.x) < 3.4 + room and p.z > 0)
    # Uferkante: Steine, Schilf und Seerosen, die Bruecke bleibt frei
    for i in range(76):
        w = i * tau / 76 + .02 * sin(i * 5)
        for r, big in ((29.1, .30), (35.95, .34)):
            p = polar(w, r + .18 * sin(i * 3.1 + r))
            if p.z > 0 and abs(p.x) < 3.1 or (i * 7 + int(r)) % 5 == 0: continue
            q = big * (.75 + .6 * ((i * 13 + int(r)) % 7) / 7)
            m.stone(p + Vector((0, -.05, 0)), (q * 1.25, q * .75, q), (110, 110, 110), (178, 174, 158), i + r, .14, 7, 4, .85, -.2, None, w)
    for i in range(34):
        w = i * 2.39996
        p = polar(w, (30.15, 34.85)[i % 2] + .15 * sin(i), -.5)
        if p.z > 0 and abs(p.x) < 4: continue
        for k in range(5):
            q = p + polar(k * 1.26 + i, .10 + .05 * k)
            m.spray(q, k * 1.9 + i, 1.35, .95 + .12 * (k % 3), .05, (62, 116, 66), 3, .25, (142, 178, 92))
        if i % 3 == 0:
            m.tube([p, p + Vector((.03, 1.02, 0))], .014, (104, 132, 70), 5)
            m.ell(p + Vector((.03, 1.06, 0)), (.045, .13, .045), (112, 72, 48), 8, 6)
    for i in range(20):
        p = polar(i * 2.39996 + 1, 31.4 + 2.2 * ((i * 5) % 7) / 7, -.395)
        if p.z > 0 and abs(p.x) < 3: continue
        q = .26 + .10 * (i % 3)
        m.loft([[tuple(p + polar(tau * k / 11 + i, q * t, .012 * t)) for k in range(12)] for t in (.05, 1)], lambda j, k, c: mix((58, 128, 78), (112, 170, 88), j), (0, 0), False)
        if i % 3 == 0:
            for k in range(6): m.leaf(p + Vector((0, .03, 0)), polar(k * tau / 6, .7, .6), polar(k * tau / 6 + 1.57, 1), .16, .13, (234, 196, 208))
    # Wiese: Bueschel, Blumenflecken, Farne, Findlinge. Auf Wegen und Plaetzen bleibt es frei
    for i in range(250):
        r = 37.4 + 24.5 * math.sqrt((i + .5) / 250)
        p = polar(i * 2.39996, r)
        if not free(p, .4): continue
        patch = N(p.x * .09, 11, p.z * .09)
        if i % 9 == 0:
            q = .28 + .5 * ((i * 7) % 10) / 10
            m.stone(p, (q, q * .62, q * .8), (112, 114, 112), (184, 182, 166), i, .15, 10, 6, .85, -.12, None, i)
            if q > .5: m.stone(p + polar(i, q * 1.05), (q * .45, q * .3, q * .4), (112, 114, 112), (176, 174, 158), i + 3, .15, 8, 5, .85, -.1)
        elif patch > .10 and i % 2:
            tone = ((236, 226, 206), (228, 128, 112), (178, 140, 212), (232, 176, 86))[int((p.x + 70) // 23 + (p.z + 70) // 31) % 4]
            for k in range(4):
                q = p + polar(k * 1.7 + i, .16 + .16 * k)
                top = q + Vector((.03 * sin(k), .30 + .07 * (k % 3), .03))
                m.tube([q, top], .009, (74, 128, 62), 3)
                m.lathe(top, (0, 1, 0), [(-.03, .02), (.02, .075), (.035, .03), (.055, .004)], lambda j, q, c, t=tone: t if j < 1 else (214, 158, 70), 6)
            m.grass(p, 6, .5, .34, (62, 122, 62), (146, 184, 88), .035)
        elif i % 7 == 1:
            for k in range(6): m.spray(p, k * tau / 6 + i, 1.05, .62, .09, (56, 114, 62), 3, .5, (138, 182, 84))
        else: m.grass(p, 8, .45, .46, (62, 122, 62), (150, 188, 90), .04)
    # Rand der Insel: Findlinge und Buesche zeigen, wo es nicht weitergeht
    for i in range(46):
        w = i * tau / 46 + .05 * sin(i * 4)
        r = 62.4 + 1.3 * sin(i * 2.7)
        p = polar(w, r)
        if p.z > 0 and abs(p.x) < 6: continue
        if i % 3:
            q = .55 + .55 * ((i * 5) % 7) / 7
            m.stone(p, (q * 1.1, q * .85, q), (110, 108, 108), (186, 182, 166), i, .16, 11, 7, .85, -.25, None, w)
            if i % 2: m.stone(p + polar(w + 1.2, q * 1.2), (q * .5, q * .42, q * .5), (110, 108, 108), (176, 172, 156), i + 9, .16, 8, 5, .85, -.15)
        else: m.cushion(p + Vector((0, .42, 0)), (.95, .68, .85), ((44, 104, 60), (84, 146, 70), (150, 188, 90)), 16, .50, .44, BROAD, -.5)
    # Platten auf dem Weg vom Tor zur Halle
    for i in range(22):
        z = -.6 + 1.35 * (i // 2)
        p = Vector((-.62 + 1.24 * (i % 2) + .16 * sin(i * 3.3), .0, z + .3 * (i % 2) + .1 * sin(i)))
        if p.z < 28: m.stone(p, (.52 + .1 * sin(i * 1.7), .05, .48 + .08 * cos(i * 2.3)), (140, 128, 112), (190, 176, 150), i, .10, 11, 5, .8, -.02, .022, i)
    return m


# ---------------------------------------------------------------- Riff (weiss, das Spiel faerbt) und Gorillaplanet
def coral(kind):
    m = W("seaCoral" + kind, ord(kind))
    pale = lambda *a: dim((236, 236, 236), .62 + .38 * min(1, max(0, V(a[-1]).y / 1.6 + .2 * noise.noise(V(a[-1]) * 4))))
    if kind == "A":  # verzweigt wie ein Baeumchen
        def grow(p, d, L, r, depth):
            q = p + d * L
            m.tube([p, p.lerp(q, .5) + Vector((0, .03, 0)), q], lambda t: r * (1 - .3 * t), pale, 11)
            if depth == 0: m.ell(q, (r * 1.5, r * 1.5, r * 1.5), (246, 246, 246), 11, 8); return
            for s in (-1, 1): grow(q, (d + Vector((s * .62, .18, .22 * s * (depth % 2 * 2 - 1)))).normalized(), L * .74, r * .74, depth - 1)
        grow(Vector((0, -.2, 0)), Vector((0, 1, 0)), .66, .13, 4 if not far() else 2)
    elif kind == "B":  # Roehren
        for i in range(7):
            p, h, r = polar(i * 2.4, .16 + .08 * i, -.2), 1.75 - .19 * i, .17 - .008 * i
            m.lathe(p, polar(i * 2.4, .14, 1), [(0, r * .7), (h * .5, r * .9), (h * .9, r * 1.15), (h, r * 1.3), (h * 1.01, r * 1.05), (h * .86, r * .75), (h * .8, .01)], lambda j, q, p: (110, 110, 110) if j > 5 else pale(p) if j < 3 else (246, 246, 246), 18)
    elif kind == "C":  # Hirnkoralle mit Tentakeln
        n, k = 26, 15
        S = lambda a, w: Vector((cos(a) * sin(w), sin(a), cos(a) * cos(w)))
        m.loft([[tuple(Vector((0, .42, 0)) + S(-pi / 2 * .96 + pi * .96 * j / k, tau * i / n) * (.82 + .075 * sin(6 * tau * i / n + 4 * sin(j * .8)))) for i in range(n)] for j in range(k + 1)], lambda j, i, p: dim((230, 230, 230), .75 + .25 * sin(6 * tau * i / n + 4 * sin(j * .8))))
        for i in range(24):
            y = 1 - (i + .5) / 24 * .95
            d = Vector((math.sqrt(1 - y * y) * sin(i * 2.4), y, math.sqrt(1 - y * y) * cos(i * 2.4)))
            m.tube([Vector((0, .42, 0)) + d * .8, Vector((0, .42, 0)) + d * 1.12], .026, pale, 6)
            m.ell(Vector((0, .42, 0)) + d * 1.16, (.055, .055, .055), (248, 248, 248), 9, 7)
    else:  # Faecher
        for q in range(3):
            w, R = q * 1.1 - 1.1, 1.5 - .2 * q
            side, out = polar(w + 1.57, 1), polar(w, 1)
            rows = []
            for j in range(7):
                rows.append([tuple(out * (.12 * q + .10 * sin(i * 1.5) * j / 6) + side * (R * .72 * j / 6 * sin(-1.15 + 2.3 * i / 14)) + Vector((0, -.2 + R * 1.22 * j / 6 * cos(-1.15 + 2.3 * i / 14) * (1 + .06 * (i % 2)), 0))) for i in range(15)])
            m.loft(rows, lambda j, i, p: dim((238, 238, 238), .62 + .05 * j + (.08 if i % 2 else 0)), (0, 0), False)
    return m


def sea_weed():
    m = W("seaWeed", 5)
    for i in range(4):
        w = i * 1.6
        path = smooth([polar(w, .03, -.1), polar(w, .10, .6), polar(w + .7, .09, 1.3), polar(w + 1.2, .14, 2.3 - .3 * i)], 3)
        s = polar(w + 1.57, 1)
        m.loft([[tuple(p - s * .075 * sin(pi * min(1, .15 + .85 * (1 - k / len(path))))), tuple(p + polar(w, .02)), tuple(p + s * .075 * sin(pi * min(1, .15 + .85 * (1 - k / len(path)))))] for k, p in enumerate(path)], lambda j, i, p: mix((34, 104, 74), (132, 184, 92), j / len(path)), (0, 0), False)
    return m


def temple_block(m, a, b, col, r=.10):
    a, b = V(a), V(b)
    m.rbox((a + b) / 2, tuple(abs(x) for x in b - a), min(r, min(abs(x) for x in b - a) * .4), col)


def ape_isle():
    """Mitte (0, 0, 8), Radius 41.5, Landegrube bei (0, 0, -20) mit Radius 6.35."""
    m = W("apeIsle", 22)
    mid, pit, n = Vector((0, 0, 8)), Vector((0, 0, -20)), 72
    grid, step = [], 1.7
    size = int(43 / step)

    def paint(i, p):
        p = V(p)
        c = mix((84, 138, 62), (144, 184, 84), .5 + .9 * noise.noise(Vector((p.x * .11, 1, p.z * .11))) + .4 * noise.noise(Vector((p.x * .5, 4, p.z * .5))))
        path = max(min(1, 4.4 + .6 * noise.noise(p * .5) - abs(p.x)) if -14 < p.z < 11 else 0, min(1, (9.3 + noise.noise(p * .4) - (p - Vector((0, 0, -3))).length)), min(1, 9 - (p - pit).length))
        return mix(c, mix((150, 138, 116), (188, 174, 142), .5 + noise.noise(p * 1.7)), path)

    index, vs, fs = {}, [], []
    for i in range(-size - 1, size + 2):
        for j in range(-size - 1, size + 2):
            p = mid + Vector((i * step + .3 * noise.noise(Vector((i, j, 0)) * .9), 0, j * step + .3 * noise.noise(Vector((i, j, 7)) * .9)))
            index[i, j] = len(vs)
            vs.append(tuple(p))
    for i in range(-size - 1, size + 1):
        for j in range(-size - 1, size + 1):
            q = [index[i, j], index[i, j + 1], index[i + 1, j + 1], index[i + 1, j]]
            c = sum((V(vs[k]) for k in q), Vector()) / 4
            if (c - mid).length < 41.2 and (c - pit).length > 7.7: fs.append(tuple(q))
    m.add(vs, fs, paint)
    # Ringe ohne Deckel, sonst waere die Landegrube verschlossen
    m.loft([[tuple(mid + polar(tau * i / 130, rad, high)) for i in range(130)] for rad, high in ((39.6, -.04), (41.6, -.02))], (112, 158, 72), (0, 0))
    m.loft([[tuple(pit + polar(tau * i / 60, rad, high)) for i in range(60)] for high, rad in ((.0, 9.6), (.03, 8.9), (.06, 6.9), (.10, 6.6), (.06, 6.35), (-1.4, 6.35), (-3.3, 6.25), (-3.4, .02))], lambda j, i, p: STONE if j < 2 else BRASS if j < 5 else STONE2 if j < 6 else DARK, (0, 1))
    under = [(41.6, 0), (41.9, -1.2), (40, -2.6), (33, -7.5), (23, -14.5), (11.5, -23), (2, -31)]
    m.loft([[tuple(mid + polar(tau * i / n, r * (1 if y > -2 else 1 + .13 * noise.noise(Vector((sin(tau * i / n) * 2.4, y * .14, cos(tau * i / n) * 2.4)))), y)) for i in range(n)] for r, y in under], lambda j, i, p: mix((132, 104, 76), (78, 70, 84), j / 6 + .4 * noise.noise(V(p) * .2)), (0, 1))
    for i in range(18):
        w, r = i * 2.4, 9 + 1.5 * i
        base = mid + polar(w, r, -27 + .66 * r)
        m.lathe(base, polar(w, .3, -1), [(0, .75), (1.0, .85), (2.8, .5), (4.0, .02)], lambda j, i, p: mix((38, 128, 104), GLOW, j / 3), 9)
    for k in range(22):  # Bananenstauden
        w = -.82 + 4.8 * k / 21 + pi / 2 + .3 * sin(k * 5) + pi / 2
        p = mid + polar(w, 28 + 9 * ((k * 7) % 5) / 5)
        if abs(p.x) < 19 and p.z > 6 or (p - pit).length < 11: continue
        h = 3.3 + .4 * (k * 3 % 5)
        m.tube([p, p + Vector((.2, h * .5, .1)), p + Vector((.1, h, 0))], lambda t: .28 - .08 * t, shade((116, 96, 56), (146, 152, 80), 0, h, .4), 10)
        top = p + Vector((.1, h, 0))
        for j in range(7): m.spray(top, tau * j / 7 + k, 1.0, 2.9, .44, (66, 140, 64), 4, .62, (142, 188, 86))
        for j in range(6): m.tube([top + polar(j * tau / 6, q, y) for q, y in ((.05, -.4), (.30, -.42), (.38, -.2))], .06, (214, 176, 66), 7)
    for k in range(24):
        p = mid + polar(k * 2.4, 37.5 + 1.8 * sin(k * 3), .1)
        if (p - pit).length > 11: m.stone(p, (.6 + .4 * (k % 3), .7 + .2 * (k % 2), .8), STONE2, STONE, k, .13, 12, 8, .85, -.2)
    for k in range(120):
        p = mid + polar(k * 2.39996, math.sqrt((k + .5) / 120) * 39)
        if abs(p.x) < 17 and p.z > 8 or abs(p.x) < 5.5 and p.z < 11 or (p - pit).length < 10: continue
        if k % 3: m.grass(p, 8, .4, .55, (70, 128, 58), (152, 188, 86), .045)
        else:
            for q in range(6): m.spray(p, q * tau / 6 + k, .8, .75, .11, (54, 122, 64), 3, .6, (134, 182, 84))
    return m


def ape_temple():
    """Stufenpyramide, Vorderkante z = 0. Tor |x| < 2.5, Halle 16 breit von z 7 bis 24.4, 8 hoch."""
    m = W("apeTemple", 23)
    rise, inset, wide, deep = 2.1, 2.2, 15.5, 32
    tone = lambda: mix(mix(STONE2, STONE, m.r.random()), MOSS, .5 if m.r.random() < .14 else 0)

    def course(a, b, y, h, out, count):
        """Reihe praller Quader von a nach b, out zeigt nach aussen."""
        a, b, o = V(a), V(b), V(out)
        for i in range(count):
            p, q = a.lerp(b, (i + .012) / count), a.lerp(b, (i + .988) / count)
            e, lift = .10, .10
            low, high = Vector((0, y + .02, 0)), Vector((0, y + h - .02, 0))
            d = (q - p).normalized()
            m.loft([[p + low - o * .05, q + low - o * .05, q + high - o * .05, p + high - o * .05], [p + low + o * lift * .6 + d * .03, q + low + o * lift * .6 - d * .03, q + high + o * lift * .6 - d * .03, p + high + o * lift * .6 + d * .03],
                    [p + low + o * lift + d * e + Vector((0, e, 0)), q + low + o * lift - d * e + Vector((0, e, 0)), q + high + o * lift - d * e - Vector((0, e, 0)), p + high + o * lift + d * e - Vector((0, e, 0))]], tone(), (0, 1))

    for k in range(6):
        w, z0, z1, y = wide - inset * k, inset * k, deep - inset * k, rise * k
        n, back = max(3, int(w * .55)), 2 * max(3, int(w * .5))
        for row in range(2):
            yy, h = y + row * rise * .46, rise * .46
            if y < 6.2:
                for s in (-1, 1): course((s * 4.4, 0, z0), (s * w, 0, z0), yy, h, (0, 0, -1), n)
            else: course((-w, 0, z0), (w, 0, z0), yy, h, (0, 0, -1), 2 * n)
            course((-w, 0, z1), (w, 0, z1), yy, h, (0, 0, 1), back)
            for s in (-1, 1): course((s * w, 0, z0), (s * w, 0, z1), yy, h, (s, 0, 0), n + 5)
        lip, top = y + rise - .09, y + rise
        for s in (-1, 1): temple_block(m, (s * (w - .25), lip - .11, z0 - .2), (s * (w + .24), lip + .10, z1 + .2), dim(STONE, 1.1))
        temple_block(m, (-w, lip - .11, z1 - .25), (w, lip + .10, z1 + .24), dim(STONE, 1.1))
        if y < 6.2:
            for s in (-1, 1): temple_block(m, (s * 4.4, lip - .11, z0 - .24), (s * w, lip + .10, z0 + .25), dim(STONE, 1.1))
        else: temple_block(m, (-w, lip - .11, z0 - .24), (w, lip + .10, z0 + .25), dim(STONE, 1.1))
        w2, za, zb, col = w - inset, z0 + inset, z1 - inset, MOSS if k % 2 else STONE2  # Absaetze, vorne unten bleibt das Tor frei
        for s in (-1, 1): m.face([(s * w, top, z0), (s * w, top, z1), (s * w2, top, zb), (s * w2, top, za)], col)
        m.face([(-w, top, z1), (w, top, z1), (w2, top, zb), (-w2, top, zb)], col)
        if top < 5.2:
            for s in (-1, 1): m.face([(s * 4.4, top, z0), (s * w, top, z0), (s * w2, top, za), (s * 4.4, top, za)], col)
        else: m.face([(-w, top, z0), (w, top, z0), (w2, top, za), (-w2, top, za)], col)
        for i in range(10):  # Ranken ueber der Kante
            s = 1 if i % 2 else -1
            x = s * (5.2 + (w - 5.4) * (i / 10)) if w > 6 else s * w * .6
            m.leaf((x, top - .05, z0 - .25), (.2 * s, -1, -.2), (1, 0, 0), .9 + .3 * (i % 3), .6, mix((66, 122, 62), (136, 172, 82), i % 3 / 2), BROAD, .2)
        if k < 5:
            for s in (-1, 1): m.port((s * (w - .75), y + rise * .5, z0 - .12), (0, 0, -1), .42, (52, 150, 118), BRASS, .10)
    y, w, zc = rise * 6, wide - inset * 6, deep / 2
    m.face([(-w, y, inset * 6), (w, y, inset * 6), (w, y, deep - inset * 6), (-w, y, deep - inset * 6)], STONE2)
    m.rbox((0, y + 1.6, zc), (4.2, 3.2, 3.8), .30, STONE)
    m.rbox((0, y + 3.5, zc), (5.2, .7, 4.8), .28, dim(STONE, 1.08))

    def mask(c, s):  # Gorillagesicht nach -z
        c = V(c)
        m.ell(c, (1.05 * s, .95 * s, .42 * s), STONE2, 26, 16, .85)
        m.ell(c + Vector((0, -.32 * s, -.30 * s)), (.62 * s, .46 * s, .34 * s), STONE, 22, 14, .9)
        m.rbox(c + Vector((0, .32 * s, -.34 * s)), (1.5 * s, .28 * s, .36 * s), .12 * s, STONE)
        for q in (-1, 1):
            m.port(c + Vector((q * .38 * s, .06 * s, -.38 * s)), (0, 0, -1), .15 * s, HOT, BRASS)
            m.ell(c + Vector((q * .16 * s, -.18 * s, -.62 * s)), (.08 * s, .07 * s, .05 * s), DARK, 10, 7)
            m.ell(c + Vector((q * 1.05 * s, .1 * s, 0)), (.24 * s, .30 * s, .16 * s), STONE, 14, 10)
        m.tube([c + Vector((x * s, -.50 * s - .10 * s * (1 - (x / .4) ** 2), -.60 * s)) for x in (-.4, -.2, 0, .2, .4)], .045 * s, DARK, 7)

    mask((0, y + 1.8, zc - 2.0), 1.15)
    m.tube(smooth([(-1.3, y + 5.0, zc), (-.7, y + 4.35, zc), (.3, y + 4.25, zc), (1.2, y + 5.1, zc)], 6), lambda t: .10 + .36 * sin(pi * t), (232, 188, 66), 16)
    for s in (-1, 1):
        for k in range(18):
            h = rise * 3 * (k + 1) / 18
            m.rbox((s * 6.6, h / 2, -2.6 + inset * 3 * k / 18 + 1.3), (2.6, h, 2.9), .05, mix(STONE2, STONE, (k % 3) / 2), 2)
        m.rbox((s * 3.45, 3.1, 2.4), (1.9, 6.2, 8.8), .16, STONE2)
        m.rbox((s * 3.45, 2.6, -2.05), (1.5, .5, .25), .10, BRASS)
        m.rbox((s * 3.45, .35, -2.1), (1.88, .7, .5), .14, STONE)
        for k in range(3): m.port((s * 3.45, 1.35 + 1.55 * k + (.3 if k else 0), -2.02), (0, 0, -1), .34, (52, 150, 118) if k % 2 else HOT, BRASS, .08)
    m.rbox((0, 6.1, 2.4), (8.8, 1.7, 8.8), .2, STONE)
    m.rbox((0, 5.1, -2.1), (5.0, .35, .5), .12, BRASS)
    mask((0, 7.9, -1.6), 1.7)
    dark = lambda red=.45: mix(tone(), (107, 61, 51), red)

    def inner(a, b, o, y0, y1, nu, nv, red=.45):
        a, b, o = V(a), V(b), V(o)
        for i in range(nu):
            for j in range(nv):
                p, q, lo, hi = a.lerp(b, i / nu), a.lerp(b, (i + 1) / nu), y0 + (y1 - y0) * j / nv, y0 + (y1 - y0) * (j + 1) / nv
                Q = [p + Vector((0, lo, 0)), q + Vector((0, lo, 0)), q + Vector((0, hi, 0)), p + Vector((0, hi, 0))]
                c = sum(Q, Vector()) / 4
                m.loft([Q, [v + (c - v) * .05 + o * .05 for v in Q]], dark(red), (0, 1))

    for s in (-1, 1):
        inner((s * 8, 0, 7), (s * 8, 0, 24.4), (-s, 0, 0), 0, 8, 12, 6)
        inner((s * 2.5, 0, 7), (s * 8, 0, 7), (0, 0, 1), 0, 8, 4, 6)
    inner((-8, 0, 24.4), (8, 0, 24.4), (0, 0, -1), 0, 8, 12, 6, .72)
    inner((-2.5, 0, 7), (2.5, 0, 7), (0, 0, 1), 5.2, 8, 4, 2)
    for i in range(8):
        for j in range(8): m.face([(-8 + 2 * i, 8, 7 + 2.175 * j), (-6 + 2 * i, 8, 7 + 2.175 * j), (-6 + 2 * i, 8, 9.175 + 2.175 * j), (-8 + 2 * i, 8, 9.175 + 2.175 * j)], dark())
    for j in range(16): m.face([(-8, .015, 7 + 1.0875 * j), (8, .015, 7 + 1.0875 * j), (8, .015, 8.0875 + 1.0875 * j), (-8, .015, 8.0875 + 1.0875 * j)], dark(.3))
    return m


CLODS = (("kitClod", (74, 54, 44), (122, 90, 66), (98, 150, 76)), ("kitClodLeaf", (92, 54, 38), (156, 94, 54), (222, 116, 44)), ("kitClodSand", (164, 108, 64), (222, 170, 102), (196, 154, 88)), ("kitClodSnow", (150, 184, 222), (234, 242, 252), (150, 206, 236)), ("kitClodMud", (52, 72, 72), (98, 116, 104), (86, 150, 116)))  # fmt: skip
SITES = [lamp, crate, jug, chest, dock, ruin, honeycomb, igloo, igloo_door, relay, relay_foot, plane, perch, chair, table, igloo_room, boulder, branch, wood_wall, wood_tower, wood_gate, wood_keep, wood_throne, wood_torch, wood_target, wood_barrel, realm_tree, realm_bridge, realm_land, sea_weed, ape_isle, ape_temple]  # fmt: skip
SITES += [lambda i=i: cut_trunk(i) for i in range(3)] + [lambda k=k: coral(k) for k in "ABCD"] + [lambda c=c: clod(*c) for c in CLODS]
SITES += [cook_pot, flint_stone, pot_display, pot_fish]
SITES_FAR = [lamp, crate, ruin, honeycomb, jug]
