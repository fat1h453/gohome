"""Pflanzen, Steine und Kleinteile aller Biome der Insel. Drehpunkte, Stammradien, Standflaechen und Umrisse folgen
den Hindernissen in World/Fernlicht.Collision.cs, World/Fernlicht.Decor.cs und Creatures/Fernlicht.TreeLife.cs."""
import world_forms as wf
from world_forms import *


def far():
    return wf.FAR


# ---------------------------------------------------------------- Baeume
def canopy(index):
    m = W("canopy%d" % index, 170 + index)
    lo, hi = (((62, 46, 56), (104, 74, 74)), ((92, 54, 42), (140, 90, 62)), ((48, 56, 66), (88, 100, 100)))[index]
    bark = shade(lo, hi, -.4, 3.4, .7, 2.2)
    top = Vector(((.18, 4.4, .1), (.05, 4.5, -.05), (-.1, 4.3, .12))[index])
    path = smooth([(0, -.4, 0), (0, .5, 0), (.05, 1.7, -.04), (.02, 3.0, .05), top], 2)
    m.trunk(path, [.86, .70, .57, .50, .455, .43, .41, .38, .32], bark, 16, (5, 4, 6)[index], .09)
    for i in range(6):  # Wurzeln wie weiche Pfoten
        w, reach = i * tau / 6 + m.r.uniform(-.2, .2), m.r.uniform(1.45, 1.8)
        m.limb([polar(w, .34, .95), polar(w + .06, .72, .42), polar(w + .14, reach * .8, .03), polar(w + .2, reach, -.3)], .27, .10, bark, 10)
    crowns, extra = [], []
    if index == 0:  # flache, pralle Blattpolster in drei Etagen
        tones = [((18, 72, 58), (42, 124, 76), (112, 176, 84)), ((16, 66, 66), (32, 116, 92), (84, 168, 104)), ((30, 82, 52), (66, 136, 70), (140, 184, 86))]
        crowns = [(.4 + i * tau / 6, 3.0, 5.2 + .35 * (i % 2), (1.85, .82, 1.8)) for i in range(6)]
        crowns += [(.9 + i * tau / 3, 1.9, 6.95 + .2 * (i % 2), (2.05, .9, 2.0)) for i in range(3)] + [(0, 0, 6.1, (2.2, .95, 2.2)), (1.9, .5, 8.45, (2.05, .95, 2.0))]
        args = (62, 1.05, .92, BROAD, -.55)
    elif index == 1:  # runde Pompons
        tones = [((128, 46, 34), (206, 84, 38), (244, 146, 62)), ((138, 66, 32), (214, 118, 40), (246, 172, 76)), ((112, 36, 40), (184, 62, 44), (232, 108, 58))]
        crowns = [(.2 + i * tau / 5, 3.25, 5.9 + .55 * (i % 2), (1.7, 1.5, 1.65)) for i in range(5)] + [(0, 0, 6.3, (2.0, 1.7, 2.0))]
        crowns += [(.8 + i * tau / 3, 1.65, 7.75, (1.7, 1.42, 1.7)) for i in range(3)]
        args = (50, .98, .92, OAK, -.8)
    else:  # Schirm mit Haengestraengen
        tones = [((16, 58, 74), (34, 104, 112), (84, 158, 142)), ((14, 52, 70), (28, 92, 108), (62, 140, 138))]
        crowns = [(.2 + i * tau / 7, 2.95, 5.95 + .25 * (i % 2), (1.6, 1.0, 1.55)) for i in range(7)]
        crowns += [(.7 + i * tau / 4, 1.75, 7.35, (1.8, 1.05, 1.75)) for i in range(4)] + [(0, 0, 8.35, (1.75, .85, 1.75)), (0, 0, 6.4, (2, 1, 2))]
        args = (50, 1.2, .58, SLIM, -.45)
    for i, (w, r, y, size) in enumerate(crowns):
        c = polar(w, r, y) + Vector((.22, 0, .18))
        if r > 2.5:
            m.limb([path[-1 - i % 3] - Vector((0, .3, 0)), polar(w, r * .5, 4.75), c - Vector((0, size[1] * .4, 0))], .2, .09, bark, 8)
        m.cushion(c, size, tones[i % len(tones)], *args)
    m.limb([top - Vector((0, .2, 0)), (.2, 5.9, .15), (.3, 7.4, .2)], .31, .16, bark, 9)
    if index == 0:
        m.band(path[3], .55, .22, COPPER, GLOW, .9)
        for i in range(6):
            m.strand(polar(.5 + i * 1.05, 4.0, 4.95), 1.1 + .28 * (i * 5 % 4), (40, 86, 52), (74, 148, 78), 4, GLOW if i % 2 == 0 else None, i)
    elif index == 1:
        m.band(path[3], .55, .18, BRASS)
        hook = path[3] + polar(.9, .92, .12)
        m.tube(smooth([path[3] + polar(.9, .45), path[3] + polar(.9, .72, .14), hook], 3), .04, BRASS, 8)
        m.lantern(hook, .17, HOT)
        if not far():  # Vogelhaus mit rundem Einflugloch
            c, d = path[4] + polar(3.4, .56, .35), polar(3.4, 1)
            m.lathe(c, (0, 1, 0), [(-.2, .02), (-.18, .16), (.12, .17), (.13, .23), (.36, .02)], shade(CREAM, RED, c.y + .02, c.y + .2, 0), 16)
            m.port(c + d * .16, d, .06, DARK, BRASS, .02)
        for i in range(2): m.strand(polar(2.2 + i * 2.2, 3.3, 4.8), .5, (108, 62, 44), (206, 96, 40), 2, HOT, i)
    else:
        m.band(path[4], .50, .15, COPPER, GLOW, 2.2)
        for i in range(14):
            m.strand(polar(i * tau / 14 + .1, 3.95 + .35 * sin(i * 2.3)) + Vector((.2, 5.3, .18)), 1.3 + .2 * (i * 7 % 5), (34, 88, 92), (62, 146, 132), 4, GLOW if i % 5 == 0 else None, i)
    return m


def palm():
    m = W("palm", 181)
    path = smooth([(0, -.18, 0), (.03, 1.0, 0), (.2, 2.5, .02), (.5, 3.8, 0), (.8, 4.85, 0)], 1 if far() else 4)
    n = len(path)
    if far():
        m.tube(path, lambda t: .30 - .08 * t, (126, 86, 58), 10)
    else:  # Wulstringe
        rings, cols = [], []
        for k in range(n - 1):
            for t, g in ((0, .88), (.45, 1.08), (.9, 1.0)):
                rings.append((path[k].lerp(path[k + 1], t), (.31 - .10 * k / n) * g, (104, 66, 48) if t == 0 else ((164, 114, 72) if k % 2 else (140, 94, 62))))
        m.loft([[tuple(p + polar(tau * i / 11, r)) for i in range(11)] for p, r, _ in rings], lambda j, i, p: rings[j][2], (0, 1))
        for k in (4, 10): m.band(path[k].lerp(path[k + 1], .4), .315 - .10 * k / n, .13, COPPER, GLOW if k == 10 else None, .8, 5)
    head = path[-1]
    tones = [(58, 118, 66), (44, 102, 68), (84, 136, 66)]
    for i in range(14):
        up = i >= 9
        w = i * tau / 9 + .2 if not up else (i - 9) * tau / 5 + .5
        frond(m, head + polar(w, .12, .1), w, .62 if not up else 1.25, (3.5 + .25 * (i % 3)) if not up else 2.9, .62, tones[i % 3], .92 if not up else 1.0)
    m.ell(head, (.3, .34, .3), (128, 92, 56), 14, 10)
    for i in range(5):
        at = head + polar(i * tau / 5 + .4, .38, -.22 - .06 * (i % 2))
        if i == 2: m.lantern(at + Vector((0, .1, 0)), .16, HOT, COPPER)
        else: m.ell(at, (.18, .2, .18), shade((84, 52, 38), (150, 100, 62), at.y - .2, at.y + .2, .2), 13, 10)
    return m


def frond(m, root, w, rise, length, width, col, fall):
    """Palmwedel aus breiten, abgerundeten Fiedern."""
    out, side, cuts = polar(w, 1), Vector((cos(w), 0, -sin(w))), 4 if far() else 8
    at = lambda t: root + out * (length * t * (1 - .13 * t)) + Vector((0, length * (rise * t - fall * t * t), 0))
    if not far(): m.tube([at(k / 5) for k in range(6)], lambda t: .055 - .042 * t, mix(col, BRASS, .5), 5)
    for k in range(cuts):
        t = (k + .5) / cuts
        p, d = at(t * .97), (at(min(1.05, t + .12)) - at(t)).normalized()
        reach = width * (.75 + .95 * t) * math.sqrt(max(.05, 1 - t ** 3)) + .08
        for q in (1, -1):
            u = (side * q + d * .75 - Vector((0, .38, 0))).normalized()
            m.leaf(p, u, d, reach * 1.35, length / cuts * (1.25 if far() else 1.05), mix(dim(col, .78), dim(col, 1.32), t * .8 + .1 * (k % 2)), BROAD, .1, .12)
    m.leaf(at(.93), (at(1) - at(.9)), side, .5, .34, dim(col, 1.3))


def pine():
    m = W("pine", 182)
    m.trunk([(0, -.22, 0), (0, .25, 0), (0, 1.6, 0), (0, 3.0, 0)], [.42, .36, .33, .28], shade((62, 44, 50), (108, 78, 72), 0, 2, .6, 3), 12, 5, .08)
    levels = 7
    for k in range(levels):  # pralle Etagen: Zweigsaum aus runden Lappen, darauf ein Schneekissen
        t = k / (levels - 1)
        y, R, h = 1.5 + 5.95 * t ** .95, 2.55 * (1 - t) ** .9 + .42, 1.5 - .45 * t
        n = max(6, round(13 - 6 * t))
        rows, step = [], 2 if far() else 4
        for f, up in ((.45, -.02), (.94, -.13), (1, .02), (.80, .26), (.5, .60), (.16, 1.0)) if not far() else ((.6, -.02), (1, 0), (.55, .5), (.12, 1.0)):
            rows.append([tuple(polar(tau * i / (n * step) + k * .4, R * f * (1 + (.12 if .3 < f else 0) * (abs(cos(pi * i / step)) * 1.6 - .8) * f), y + h * up - .10 * f * abs(sin(pi * i / step)))) for i in range(n * step)])
        green = (22, 66, 80), (44, 110, 116)
        m.loft(rows, lambda j, i, p, y=y, h=h: mix(green[0], green[1], (p[1] - y) / h + .3 + .4 * noise.noise(V(p) * 2)), (1, 1))
        snow = []
        for f, up in ((.90, .10), (.93, .17), (.76, .40), (.48, .70), (.12, 1.07)) if not far() else ((.88, .12), (.6, .56), (.1, 1.05)):
            snow.append([tuple(polar(tau * i / (n * 2) + k * .4 + .2, R * f * (1 + (.16 * f if i % 2 else -.10 * f) + .05 * noise.noise(Vector((i, k, f)))), y + h * up)) for i in range(n * 2)])
        m.loft(snow, lambda j, i, p: mix(SNOW2, SNOW, .25 * j + .35 + .4 * noise.noise(V(p) * 1.4)), (0, 1))
    m.lathe((0, 8.5, 0), (0, 1, 0), [(-.5, .26), (-.1, .17), (.3, .09), (.62, .01)], SNOW, 12)
    if not far():
        m.band((0, .62, 0), .355, .16, BRASS, HOT, .5)
        for i in range(7):
            t = .06 + i * .12
            m.lantern(polar(i * 2.4 + .4, (2.55 * (1 - t) ** .9 + .42) * .88, 1.5 + 5.95 * t - .02), .085, HOT)
    return m


def plantain():
    m = W("plantain", 183)
    path = smooth([(0, -.05, 0), (.06, 1.3, 0), (.22, 3.0, 0), (.42, 4.6, .02)], 1 if far() else 4)
    m.tube(path, lambda t: .38 - .14 * t, shade((112, 90, 52), (132, 152, 78), 0, 4.6, .8, 3), 16)
    if not far():
        for k in range(1, len(path) - 1):
            for i in range(3):
                w = i * tau / 3 + k * 1.2
                m.leaf(path[k] + polar(w, .34 - .01 * k), polar(w, .35, 1), polar(w + 1.57, 1), .5, .34, mix((120, 94, 52), (150, 160, 84), k / 12))
    m.band(path[len(path) // 4], .375, .15, COPPER, GLOW, .5, 5)
    head = path[-1]
    for i in range(10):
        up = i >= 6
        w = i * tau / 6 + .3 if not up else (i - 6) * tau / 4 + .8
        length, rise = (3.3 + .2 * (i % 2), .95) if not up else (3.0, 1.75)
        m.spray(head + polar(w, .12, .1), w, rise * .8, length * 1.15, .52, (56, 126, 64) if i % 2 else (74, 142, 66), 6, .62 if not up else .16, (138, 178, 84))
    for side in (0, 1, 2):  # volle Fruchtstaende
        w = .4 + side * tau / 3
        hang = head + polar(w, .62, -.35)
        m.limb([head, head + polar(w, .5, .12), hang, hang - Vector((0, 1.5, 0))], .07, .04, (92, 104, 58), 7)
        for tier in range(2 if far() else 4):
            for i in range(4 if far() else 7):
                a = i * tau / (4 if far() else 7) + tier * .45
                p = hang + Vector((0, -.12 - tier * (.6 if far() else .30), 0))
                r = .27 - .02 * tier
                m.tube([p + polar(a, .05), p + polar(a, r, .02), p + polar(a, r + .07, .18), p + polar(a, r + .02, .33)], lambda t: .062 * (1 - .7 * abs(2 * t - .9) ** 3), (206, 168, 62) if (i + tier) % 5 else (150, 160, 74), 7)
        m.ell(hang - Vector((0, 1.62, 0)), (.12, .2, .12), (122, 48, 84), 11, 9)
    return m


# ---------------------------------------------------------------- Bodenpflanzen
def fern(i):
    m = W("fern%d" % i, 40 + i)
    dark, tip = (((36, 104, 70), (112, 172, 84)), ((140, 68, 38), (220, 128, 56)), ((28, 88, 98), (92, 160, 140)))[i]
    n = 7 if far() else 17
    for k in range(n):
        up = k % 3 == 2
        m.spray((0, -.06, 0), k * 2.39996, 1.05 if up else .72, (1.05 if up else 1.18) * m.r.uniform(.85, 1.08), .17 if i != 2 else .13, dark, 4, .62, tip)
    for k in range(3):
        w, h = k * 2.1 + .5, (.78, .9, .98)[k]
        top = polar(w, .24, h)
        if i == 0:
            m.tube(smooth([(0, 0, 0), polar(w, .1, h * .6), top], 3), .018, (70, 120, 64), 6)
            for q in range(1 if far() else 5): m.leaf(top - Vector((0, q * .09, 0)), polar(q * 2.4, .8, .5), polar(q * 2.4 + 1.57, 1), .17, .15, (222, 96, 70) if q % 2 else (240, 142, 92))
        elif i == 1:
            m.tube(smooth([(0, 0, 0), polar(w, .1, h * .7), top], 3), .02, (112, 62, 40), 6)
            m.lantern(top + Vector((0, .04, 0)), .105, (250, 158, 62), COPPER)
        else:  # Glockentuerme
            m.lathe(polar(w, .16), (0, 1, 0), [(0, .035), (h * .5, .03), (h * .52, .13), (h * .68, .06), (h * .7, .11), (h * .86, .05), (h * .88, .085), (h + .16, .01)], shade((110, 78, 132), (206, 146, 196), h * .4, h * 1.1, .1), 14)
    return m


def grass(i):
    """Je Biom eine Fassung: Dschungel, Herbst, Wueste, Schnee, Wasser."""
    m = W("grass%d" % i, 60 + i)
    lo, hi = (((58, 116, 58), (150, 184, 84)), ((140, 74, 40), (224, 158, 70)), ((132, 86, 50), (204, 158, 86)), ((88, 128, 172), (206, 224, 240)), ((38, 98, 88), (112, 172, 128)))[i]
    for k in range(17):
        w, r = k * 2.39996 + i, .15 + 1.9 * math.sqrt((k + .3) / 17)
        m.grass(polar(w, r, -.12), 6, .30, .56, lo, hi, .032)
    for k in range(3):  # kleine Blueten, je Fassung verschieden
        p = polar(k * 2.2 + i * .9, .7 + .45 * k, .3)
        m.tube([p - Vector((0, .4, 0)), p], .010, lo, 5)
        col = ((228, 218, 206), (206, 78, 58), (226, 132, 104), (168, 200, 236), (196, 150, 214))[i]
        for q in range(5): m.leaf(p, polar(q * tau / 5, 1, .25), polar(q * tau / 5 + 1.57, 1), .085, .08, col)
    return m


def bloom():
    m = W("bloom", 71)
    for w, r, h, s_ in ((.4, .12, 1.55, .21), (2.6, .34, 1.15, .17), (4.6, .36, .82, .14)):
        top = polar(w, r, h)
        m.tube(smooth([(0, -.15, 0), polar(w, r * .4, h * .35), top], 3), lambda t: .05 - .02 * t, (34, 92, 102), 8)
        m.ell(top + Vector((0, s_ * .75, 0)), (s_ * .5, s_ * .8, s_ * .5), lambda j, i, p, y=top.y, h=s_: mix((58, 176, 196), GLOW, (p[1] - y) / h / 1.1), 14, 11)
        for i in range(6): m.spray(top - Vector((0, .02, 0)), w + i * tau / 6, 1.35, s_ * 1.75, s_ * .46, (36, 138, 160), 3, .28, (84, 176, 196) if i % 2 else (58, 154, 180))
        m.torus(top, (0, 1, 0), s_ * .36, .025, BRASS, 16, 7)
    for i in range(5): m.spray((0, -.1, 0), i * tau / 5, .9, .5, .11, (30, 88, 92), 3, .7, (70, 146, 136))
    return m


def lily():
    m = W("lily", 72)
    n = 10 if far() else 26
    pad = lambda r, y: [tuple(polar(.22 + (tau - .44) * i / (n - 1), r * (1 + .03 * sin(i * 1.9)), y)) for i in range(n)]
    m.loft([[(0, .005, 0)] * n, pad(.2, .0), pad(.40, .01), pad(.45, .055), pad(.44, .03), pad(.3, -.02)], lambda j, i, p: ((62, 140, 104), (52, 128, 98), (44, 112, 92), (92, 164, 122), (40, 90, 84), (40, 90, 84))[j], (0, 0), False)
    for tier, (count, rise, L) in enumerate(((8, .35, .2), (7, .8, .17), (5, 1.2, .13))):
        for i in range(count): m.spray((.05, .03, .02), i * tau / count + tier * .3, rise, L, .042, (196, 112, 160), 3, .1, (238, 190, 214))
    m.ell((.05, .075, .02), (.032, .03, .032), HOT, 10, 7)
    return m


def fern_glow():
    m = W("fernGlow", 5)
    for i in range(10): m.spray((0, 0, 0), i * 2.39996, .85 if i % 3 else 1.15, .98, .17, (24, 92, 74), 4, .7, (84, 158, 108))
    for i, h in enumerate((1.5, 1.18, 1.3, .95)):
        w = i * 1.7 + .3
        a = smooth([(0, 0, 0), polar(w, .1, h * .7), polar(w, .26, h), polar(w, .46, h - .1)], 3)
        m.tube(a, lambda t: .03 - .015 * t, (36, 110, 86), 7)
        m.lathe(a[-1], (0, -1, 0), [(-.02, .02), (.02, .10), (.12, .125), (.19, .15), (.17, .11)], (64, 158, 136), 14)
        m.ell(a[-1] - Vector((0, .14, 0)), (.075, .1, .075), GLOW, 10, 8)
    return m


def fern_reed():
    m = W("fernReed", 6)
    for i in range(20): m.spray(polar(i * 2.4, .22 * (i % 4) / 3, -.1), i * 2.39996, 1.32 + .05 * (i % 4), 1.35 + .3 * (i % 3), .045, (36, 96, 74), 4, .34, (126, 174, 98))
    for i in range(6):
        w, h = i * 1.9, 1.55 + .1 * (i * 3 % 5)
        top = polar(w, .28 + .06 * i, h)
        m.tube(smooth([polar(w, .1, -.1), polar(w, .2, h * .6), top], 3), .016, (92, 134, 80), 6)
        m.ell(top + Vector((0, .15, 0)), (.052, .2, .052), (128, 78, 50), 11, 9, .7)
        m.tube([top + Vector((0, .33, 0)), top + Vector((0, .46, 0))], .01, BRASS, 5)
    return m


def fern_vine():
    m = W("fernVine", 7)
    bark = shade((68, 52, 50), (112, 90, 70), -.2, 2.6, .8, 3)
    arch = [(-1.75, -.2, .05), (-1.62, .8, -.05), (-1.05, 1.95, .08), (0, 2.45, 0), (1.05, 2.0, -.08), (1.55, .9, .06), (1.62, -.2, 0)]
    for q in range(2):  # zwei umeinander gedrehte Straenge
        P = smooth(arch, 5)
        m.tube([p + polar(i * .42 + q * pi, .1) + Vector((0, .07 * sin(i * .5 + q * pi), 0)) for i, p in enumerate(P)], lambda t: .17 - .05 * sin(pi * t), bark, 11)
    P = smooth(arch, 6)
    for i in range(3, len(P) - 2):
        if i % 2: m.leaf(P[i] + Vector((0, .1, 0)), polar(i * 2.4, .8, .45), polar(i * 2.4 + 1.57, 1), .52, .44, mix((38, 108, 68), (122, 176, 88), (i * 7 % 10) / 10))
    for i, x in enumerate((-1.1, -.55, 0, .5, 1.05)):
        m.strand((x, 2.3 - .42 * x * x, 0), .55 + .2 * (i * 3 % 4), (48, 98, 58), (90, 156, 82), 3, GLOW, i)
    m.band((-1.66, .55, 0), .3, .14, COPPER)
    m.band((1.57, .7, 0), .3, .14, COPPER)
    for x in (-1.75, 1.62):
        for i in range(5): m.spray((x, -.05, 0), i * tau / 5, .8, .55, .1, (36, 96, 64), 3, .7, (104, 160, 84))
    return m


def fern_maple():
    m = W("fernMaple", 8)
    bark = shade((84, 52, 42), (138, 90, 64), 0, 2.4, .5, 4)
    path = smooth([(0, -.1, 0), (.03, .7, .02), (-.05, 1.5, 0), (.04, 2.3, .05)], 3)
    m.tube(path, lambda t: .12 - .06 * t, bark, 11)
    tones = [((134, 42, 36), (212, 74, 40), (244, 132, 62)), ((146, 60, 32), (222, 106, 40), (246, 162, 74))]
    for i, (w, r, y, s_) in enumerate(((.5, .62, 1.72, .5), (2.6, .7, 2.0, .52), (4.5, .62, 1.78, .46), (1.4, .1, 2.55, .52))):
        c = polar(w, r, y)
        m.limb([path[4 + i % 3], polar(w, r * .5, y - .2), c], .05, .025, bark, 6)
        m.cushion(c, (s_, s_ * .7, s_), tones[i % 2], 46, .36, .36, OAK, -.8, .8)
    m.band((.02, .55, .015), .118, .1, BRASS, None, 0, 4)
    for i in range(7): m.leaf(polar(i * 2.4, .35 + .1 * i, .0), polar(i * 1.7, 1, .06), polar(i * 1.7 + 1.57, 1), .28, .26, tones[i % 2][1 + i % 2], OAK)
    return m


# ---------------------------------------------------------------- Steine, Eis, Holz
def rock():
    m = W("rock", 11)
    lo, hi = (62, 72, 98), (124, 140, 160)
    m.stone((-.14, .16, -.04), (.74, .80, .62), lo, hi, 1, .08, 18, 11, .82, -.55, .82)
    m.stone((.50, -.10, .16), (.46, .52, .50), dim(lo, 1.1), dim(hi, 1.1), 2, .08, 14, 9, .88, -.55)
    m.stone((-.58, -.22, .36), (.38, .40, .36), dim(lo, .9), dim(hi, .94), 3, .08, 12, 8, .9, -.55)
    if not far():
        m.stone((.18, -.3, .62), (.2, .18, .16), lo, hi, 4, .1, 9, 6)
        for i in range(4): m.ell(polar(1.0 + i * .5, .5, .80), (.16 - .02 * i, .03, .13), (98, 128, 122), 10, 6)
    return m


def crystal(m, base, d, r, h, deep, tip, seed=0):
    """Geschliffener Kristall mit breiten Fasen."""
    base, d = V(base), V(d).normalized()
    u = d.cross(Vector((0, .1, 1))).normalized()
    v = d.cross(u)
    n = 6 if far() else 12
    rings = []
    for f, q in ((0, .78), (.12, .96), (.18, 1.0), (.70, .90), (.76, .82), (.95, .20), (1, .03)):
        rings.append([tuple(base + d * (h * f) + (u * cos(a) + v * sin(a)) * (r * q)) for a in ((seed + (i // 2) * tau / 6 + (i % 2) * tau / 6 * .74 - .39) if n == 12 else seed + i * tau / 6 for i in range(n))])
    m.loft(rings, lambda j, i, p: dim(mix(deep, tip, (0, .1, .2, .72, .95, 1, 1)[j]), 1.1 if (i // 2 if n == 12 else i) % 2 else .92))


def ice():
    m = W("ice", 5)
    deep, tip = (46, 112, 172), (168, 226, 246)
    for x, z, r, h, lx, lz in ((.02, 0, .42, 3.2, .01, -.02), (-.60, .08, .33, 2.0, -.12, .04), (.64, -.05, .32, 1.72, .13, -.03), (.34, .36, .2, 1.08, .16, .12), (-.3, -.34, .19, .9, -.2, -.1), (-.2, .4, .14, .62, -.1, .3)):
        crystal(m, (x, -.12, z), (lx, 1, lz), r, h, deep, tip, x)
    m.stone((0, -.02, 0), (1.0, .22, .56), SNOW2, SNOW, 2, .2, 16, 6, .9, -.12)
    return m


def spire():
    m = W("spire", 21)
    tones = [(112, 72, 70), (196, 122, 78), (150, 92, 72), (214, 150, 96), (132, 80, 70)]
    prof = [(0, 3.75), (.5, 3.55), (1.5, 3.3), (2.3, 3.02), (2.6, 3.3), (3.3, 3.36), (4.2, 3.05), (4.7, 2.72), (5.0, 2.95), (5.9, 3.0), (6.9, 2.7), (7.3, 2.42), (7.6, 2.62), (8.6, 2.66), (9.4, 2.3), (9.7, 2.12), (10.0, 2.34), (11.2, 2.3), (12.0, 2.0), (12.38, 1.5), (12.43, .5)]
    if far(): prof = prof[::2] + [prof[-1]]
    n = 9 if far() else 20
    m.loft([[tuple(polar(tau * i / n, r * (1 + .11 * noise.noise(Vector((sin(tau * i / n) * 1.6, y * .22, cos(tau * i / n) * 1.6))) + .05 * noise.noise(Vector((i * .9, y * .8, 3)))), y)) for i in range(n)] for y, r in prof], lambda j, i, p: dim(tones[int(p[1] * 1.15 + .5 * noise.noise(V(p) * .4)) % 5], 1 + .16 * noise.noise(V(p) * .9)))
    m.torus((0, 8.3, 0), (0, 1, 0), 2.80, .14, COPPER, 40, 10)
    for i in range(4):
        w = .5 + i * tau / 4
        c = polar(w, 2.92, 8.3)
        m.rbox(c, (.56, .7, .42), .12, NAVY2, 4, Matrix.Rotation(w, 3, 'Y'))
        m.port(c + polar(w, .21), polar(w, 1), .16, GLOW)
    if not far():
        for i in range(7): m.stone(polar(i * .9, 3.5 + .2 * (i % 2), .12), (.5, .36, .45), tones[0], tones[3], i, .2, 9, 6, .8, -.1)
        m.tube([(.3, 12.3, 0), (.3, 13.0, 0)], .035, BRASS, 7)
        m.ell((.3, 13.05, 0), (.09, .09, .09), HOT, 10, 8)
    return m


def cactus():
    m = W("cactus", 9)
    ribs = 7 if far() else 9

    def arm(path, r):
        P = smooth(path, 2 if far() else 4)
        N = len(P)
        up = Vector((0, 0, 1))
        rings = []
        for k in range(N + 3):  # runde Kappe
            i = min(k, N - 1)
            d = (P[min(N - 1, i + 1)] - P[max(0, i - 1)]).normalized()
            u = (up - d * up.dot(d)).normalized()
            v = d.cross(u)
            over = max(0, k - N + 1) / 3
            p, q = P[i] + d * (r * .95 * sin(over * pi / 2)), r * (cos(over * pi / 2 * .96)) * (1 + .05 * sin(k * 1.3))
            m_ = ribs * (1 if far() else 2)
            rings.append([tuple(p + (u * cos(tau * j / m_) + v * sin(tau * j / m_)) * (q * (1 if far() or j % 2 else .80))) for j in range(m_)])
        m.loft(rings, lambda j, i, p: dim((62, 130, 86) if far() or i % 2 else (30, 84, 70), 1 + .12 * noise.noise(V(p) * 3)))
        if not far():
            for k in range(1, len(rings) - 3, 2):
                for j in range(1, ribs * 2, 4):
                    p = V(rings[k][j])
                    o = (p - P[min(k, N - 1)]).normalized()
                    m.tube([p, p + o * .09], lambda t: .010 * (1 - t) + .002, CREAM, 5)
        return V(P[-1]) + d * r * .9

    tops = [arm([(0, -.05, 0), (.02, 1.3, 0), (0, 2.75, 0)], .30), arm([(.1, 1.15, 0), (.55, 1.12, 0), (.78, 1.4, 0), (.80, 2.15, 0)], .19), arm([(-.1, .85, 0), (-.5, .82, .02), (-.72, 1.1, .02), (-.73, 1.72, 0)], .185)]
    for k, t in enumerate(tops):
        for i in range(8): m.spray(t - Vector((0, .05, 0)), i * tau / 8, .8 if i % 2 else 1.2, .26 - .03 * k, .055, (226, 92, 88), 3, .2, (246, 168, 122))
        m.ell(t, (.05, .05, .05), HOT, 9, 7)
    for i in range(6): m.stone(polar(i * 1.05, .34, -.02), (.14, .1, .13), (150, 104, 74), (206, 158, 106), i, .15, 9, 6)
    return m


def branch_pile():
    m = W("branchPile", 12)
    bark = shade((66, 48, 50), (116, 86, 70), 0, .6, .9, 3)
    log = smooth([(-1.62, .12, -.12), (-.6, .24, .05), (.45, .22, .02), (1.4, .42, .12)], 4)
    m.tube(log, lambda t: .23 - .07 * t, bark, 15)
    for x, d in ((log[0], -1), (log[-1], 1)): m.lathe(x, (d, 0, 0), [(-.02, .2 if d < 0 else .14), (.02, .17 if d < 0 else .12), (.022, .1), (.024, .001)], lambda j, i, p: ((104, 74, 58), (196, 152, 100), (168, 122, 80), (196, 152, 100))[j], 16)
    m.limb([(.35, .3, 0), (.5, .65, .1), (.72, .9, .12)], .08, .03, bark, 8)
    m.limb([(-.5, .1, -.3), (.3, .08, -.55), (1.1, .12, -.62)], .08, .035, bark, 8)
    for i in range(11):
        p = log[1 + i % (len(log) - 2)]
        m.ell(p + Vector((.1 * (i % 3), .17, .1 * (i % 3 - 1))), (.2, .07, .15), (70, 132, 74) if i % 2 else (104, 162, 86), 11, 7)
    for i in range(3): m.lathe((-.9 + .35 * i, .22, .2), (0, .5, 1), [(0, .03), (.02, .13 - .02 * i), (.05, .12 - .02 * i), (.08, .02)], (214, 128, 78), 13)
    for i in range(4): m.spray((.1 + .3 * i, .3, -.05), i * 1.9, 1.1, .5, .08, (44, 112, 70), 3, .6, (120, 176, 92))
    return m


def leaf_pile():
    m = W("leafPile", 13)
    tones = [(196, 82, 38), (222, 120, 44), (172, 58, 42), (232, 156, 70)]
    m.stone((0, .06, 0), (1.12, .42, .88), (128, 58, 34), (206, 104, 44), 3, .16, 18, 9, .95, -.05)
    for i in range(24 if far() else 95):
        w, r = i * 2.39996, math.sqrt((i + .5) / 95) * 1.18
        r = min(1.25, r)
        y = .47 * math.sqrt(max(0, 1 - (r / 1.2) ** 2)) + .02
        m.leaf(polar(w, r * .95, y), polar(w + i, 1, .12 + .5 * (i % 3) / 3), polar(w + i + 1.57, 1), .32, .3, tones[i % 4], OAK if i % 3 else BROAD)
    m.ell((.35, .42, .2), (.1, .09, .1), (120, 70, 44), 12, 9)
    m.ell((.35, .5, .2), (.11, .05, .11), (158, 108, 66), 12, 7)
    return m


def log_stack():
    m = W("logStack", 14)
    r, k = .185, 0
    for row, count in enumerate((4, 3, 2)):
        for i in range(count):
            x, y, k = (i - (count - 1) / 2) * .385, .17 + row * .325, k + 1
            L = .78 - .03 * (k * 5 % 3)
            m.lathe((x, y, 0), (0, 0, 1), [(-L, .02), (-L - .005, r * .5), (-L, r * .86), (-L + .03, r * .97), (-L + .12, r), (0, r * (.97 + .02 * (k % 3))), (L - .12, r), (L - .03, r * .97), (L, r * .86), (L + .005, r * .5), (L, .02)],
                    lambda j, i, p, k=k: (204, 160, 106) if j in (0, 2, 8, 10) else (174, 128, 82) if j in (1, 9) else dim((116, 72, 56) if k % 2 else (98, 62, 54), 1 + .2 * noise.noise(V(p) * 5)), 18)
    for z in (-.45, .45):
        m.tube(smooth([(-.80, .0, z), (-.76, .34, z), (-.42, .86, z), (0, 1.0, z), (.42, .86, z), (.76, .34, z), (.80, 0, z)], 4), .03, BRASS, 8)
        for s_ in (-1, 1): m.rbox((s_ * .78, .24, z), (.09, .5, .16), .035, TEAL)
    m.port((0, .98, .45), (0, 1, .2), .06, COPPER, BRASS, .02)
    for i in range(4): m.leaf((-.4 + .3 * i, .86 + .1 * (i % 2), .1 - .2 * (i % 2)), polar(i * 2, 1, .1), polar(i * 2 + 1.57, 1), .26, .24, (222, 116, 44), OAK)
    return m


def mushrooms():
    m = W("mushrooms", 15)
    for i, (x, z, h, r) in enumerate(((0, 0, .5, .3), (.36, .1, .34, .19), (-.32, .12, .3, .17), (.12, .3, .2, .12), (-.14, -.28, .26, .15), (.36, -.26, .16, .10))):
        c, cap = (206, 66, 48) if i % 2 == 0 else (224, 124, 60), []
        m.tube(smooth([(x, -.04, z), (x + .02, h * .5, z), (x, h, z)], 3), lambda t, r=r: r * (.36 - .12 * t), (222, 206, 178), 12)
        for y, q in ((-.02, .3), (-.04, .8), (0, 1.0), (.10, .97), (.26, .78), (.40, .45), (.46, .02)): cap.append((y * r / .3 * .8, q * r))
        m.lathe((x, h, z), (0, 1, 0), cap, lambda j, k, p, c=c: (238, 214, 176) if j < 2 else dim(c, .86 + .06 * j), 20)
        for k in range(2 if far() else 7):
            w, q = k * 2.4 + i, .35 + .5 * (k % 3) / 3
            m.ell((x + r * q * sin(w), h + r * .97 * math.sqrt(1 - q * q) * .98 + .0, z + r * q * cos(w)), (r * .13, r * .07, r * .13), (244, 232, 206), 9, 6)
        if r > .16 and not far(): m.torus((x, h - .05, z), (0, 1, 0), r * .62, .012, AMBER, 20, 6)
    for i in range(6): m.leaf(polar(i, .32, -.02), polar(i, 1, .2), polar(i + 1.57, 1), .26, .2, (196, 96, 44), OAK)
    return m


def snow_drift():
    m = W("snowDrift", 16)
    n, k = (12, 4) if far() else (26, 8)
    m.loft([[tuple(Vector((1.95 * f * sin(tau * i / n), .74 * (1 - f * f) ** 1.15 * (1 + .35 * noise.noise(Vector((sin(tau * i / n) * f * 1.6, 1, cos(tau * i / n) * f * 1.6)))) - .08 * f, 1.02 * f * cos(tau * i / n) + .18 * (1 - f)))) for i in range(n)] for f in (1 - j / k * .98 for j in range(k + 1))], shade(SNOW2, SNOW, -.05, .5, .5, 1.5))
    for x, z, s_ in ((-1.2, .5, .26), (1.15, .45, .2), (.6, -.62, .22)): m.stone((x, .06, z), (s_ * 1.3, s_, s_), SNOW2, SNOW, s_ * 9, .12, 11, 7)
    crystal(m, (.9, 0, .1), (.3, 1, .1), .08, .55, (90, 158, 210), (196, 236, 250))
    crystal(m, (1.03, 0, .16), (.6, 1, .3), .055, .36, (90, 158, 210), (196, 236, 250))
    return m


def icicles():
    m = W("icicles", 17)
    lo, hi = (52, 66, 98), (112, 132, 162)
    for s_ in (-1, 1): m.stone((s_ * .98, .62, 0), (.36, .86, .40), lo, hi, s_ + 3, .12, 14, 10, .75, -.12)
    m.stone((0, 1.6, 0), (1.32, .30, .50), lo, hi, 7, .12, 20, 8, .7)
    m.stone((0, 1.84, 0), (1.26, .17, .47), SNOW2, SNOW, 8, .16, 20, 7, .8)
    for i in range(11):
        x = -.62 + i * .125
        L = .32 + .42 * abs(sin(i * 2.1))
        m.lathe((x, 1.42, .16 * cos(i * 2.6)), (0, -1, 0), [(0, .06), (L * .3, .05), (L * .7, .022), (L, .002)], shade((178, 230, 248), (96, 168, 216), 1.5 - L, 1.45, .1), 11)
    m.port((0, 1.62, .47), (0, .1, 1), .13, GLOW, BRASS)
    return m


def tumbleweed():
    m = W("tumbleweed", 18)
    for i in range(13):
        q = Matrix.Rotation(i * 2.4, 3, 'X') @ Matrix.Rotation(i * 1.7, 3, 'Z')
        r, n = .40 + .03 * (i % 4), 16
        m.tube([q @ Vector((r * cos(tau * k / n) * (1 + .08 * sin(k * 2.0 + i)), .10 * sin(k * 1.1 + i), r * sin(tau * k / n))) for k in range(n)], .017, mix((134, 92, 54), (190, 144, 84), (i % 5) / 4), 6, closed=True)
    for i in range(26):
        y = 1 - 2 * (i + .5) / 26
        p = Vector((math.sqrt(1 - y * y) * sin(i * 2.4), y, math.sqrt(1 - y * y) * cos(i * 2.4)))
        m.leaf(p * .40, p + polar(i, .5), p.cross(Vector((.3, 1, .2))), .15, .06, (196, 154, 88), SLIM)
    m.ell((0, 0, 0), (.16, .16, .16), (112, 74, 48), 12, 9)
    return m


def bones():
    m = W("bones", 19)
    lo, hi = (164, 138, 108), (232, 216, 180)
    tone = shade(lo, hi, 0, .9, .3, 3)
    spine = smooth([(0, .30, -1.6), (.05, .62, -.9), (0, .82, -.1), (-.05, .74, .7), (0, .5, 1.3)], 4)
    m.tube(spine, .05, tone, 9)
    for i, p in enumerate(spine[1:-1]):
        m.ell(p, (.10, .10, .085), tone, 11, 8)
        if 2 <= i <= 12 and i % 2 == 0:
            h = p.y
            for s_ in (-1, 1): m.tube(smooth([p, p + Vector((s_ * .45, .02, .03)), p + Vector((s_ * .78, -h * .45, .06)), Vector((p.x + s_ * .52, -.08, p.z + .1))], 3), lambda t: .058 - .025 * t, tone, 8)
    c = Vector((0, .36, 1.85))  # runder Schaedel mit Hoernern
    m.ell(c, (.36, .32, .40), tone, 20, 14, .9)
    m.ell(c + Vector((0, -.13, .42)), (.23, .17, .26), tone, 16, 11, .85)
    for s_ in (-1, 1):
        m.ell(c + Vector((s_ * .17, .06, .32)), (.10, .11, .08), (58, 42, 44), 12, 9)
        m.ell(c + Vector((s_ * .07, -.08, .66)), (.03, .04, .03), (58, 42, 44), 9, 7)
        m.tube(smooth([c + Vector((s_ * .28, .15, -.05)), c + Vector((s_ * .62, .28, -.12)), c + Vector((s_ * .78, .56, .02))], 4), lambda t: .085 * (1 - t) + .012, (196, 160, 112), 10)
    m.torus((.52, .02, .75), (.2, 1, .1), .13, .025, COPPER, 20, 7)
    return m


def solar_wreck():
    m = W("solarWreck", 20)
    m.lathe((-1.05, -.4, .1), (0, 1, 0), [(0, .52), (.12, .60), (.35, .62), (.55, .60), (.95, .54), (1.25, .38), (1.42, .14), (1.45, .02)], lambda j, i, p: (NAVY, NAVY, COPPER, CREAM, CREAM, CREAM, COPPER, BRASS)[j], 26)
    m.port((-1.05 + .34, .22, .58), (.55, .1, .84), .17, (96, 168, 176), BRASS)
    m.tube(smooth([(-1.0, 1.0, .1), (-.85, 1.4, .05), (-.55, 1.62, .1)], 3), .03, BRASS, 8)
    m.ell((-.53, 1.66, .1), (.09, .09, .09), RED, 12, 9)
    M = Matrix.Rotation(-.22, 3, 'Z') @ Matrix.Rotation(.62, 3, 'X')
    c = Vector((1.35, .55, .1))
    m.rbox(c, (2.7, .09, 1.45), .04, COPPER, 4, M)
    for i in range(5):
        for j in range(3):
            if (i, j) == (3, 1): continue
            m.rbox(c + M @ Vector((-1.04 + .52 * i, .045, -.44 + .44 * j)), (.46, .05, .38), .02, mix((36, 58, 118), (74, 112, 176), (i * 3 + j * 5) % 4 / 4), 2, M)
    m.tube([(-.5, .1, .1), (.1, .28, .1)], .09, NAVY2, 12)
    m.limb([(1.9, -.45, .1), (1.75, .1, .1), (1.6, .45, .1)], .08, .06, NAVY2)
    m.stone((2.55, -.12, .75), (.75, .32, .6), (176, 118, 66), (222, 166, 98), 5, .15, 16, 7, .95, -.45)
    return m


def signal_mast():
    m = W("signalMast", 22)
    m.lathe((0, -.15, 0), (0, 1, 0), [(0, .52), (.18, .5), (.3, .36), (.42, .2), (.44, .16)], shade(SNOW2, SNOW, -.1, .3, .2), 22)
    m.lathe((0, .2, 0), (0, 1, 0), [(0, .15), (.12, .16), (.16, .11), (1.6, .095), (3.75, .075), (3.8, .12), (3.88, .12), (3.92, .07), (3.95, .07)], lambda j, i, p: COPPER if j in (0, 1, 5, 6) else (NAVY2 if p[1] < 2 else RED), 14)
    for y in (1.3, 2.5): m.band((0, y, 0), .10, .09, BRASS, None, 0, 4)
    m.lathe((0, 4.27, 0), (0, 1, 0), [(-.17, .1), (-.12, .15), (.12, .15), (.17, .17), (.31, .01)], lambda j, i, p: BRASS if j != 1 and j != 2 else (214, 92, 58), 16)
    for y, L, s_ in ((3.45, 1.15, 1), (2.75, .95, 1)):  # gerundete Signalarme
        m.rbox((s_ * (.12 + L / 2), y, 0), (L, .26, .06), .028, CREAM)
        for k in range(2): m.rbox((s_ * (.45 + .36 * k), y, 0), (.15, .265, .068), .02, RED)
        m.port((s_ * .14, y, .05), (0, 0, 1), .10, HOT if y > 3 else GLOW)
        for k in range(5): m.lathe((.3 + k * .17, y - .12, 0), (0, -1, 0), [(0, .024), (.1 + .08 * (k % 2), .002)], (176, 222, 246), 8)
    m.rbox((-.02, 1.75, .12), (.36, .44, .2), .06, TEAL)
    m.port((-.02, 1.82, .22), (0, 0, 1), .09, HOT)
    m.tube(smooth([(-.1, 3.6, 0), (-.5, 1.9, 0), (-.78, -.05, 0)], 4), .014, STEEL2, 6)
    return m


def puddle():
    m = W("puddle", 23)
    n = 24
    m.face([polar(tau * i / n, .98 + .12 * sin(2 * tau * i / n + .6) + .05 * sin(5 * tau * i / n)) for i in range(n)], (70, 150, 170))
    return m


def puddle_rim():
    m = W("puddleRim", 24)
    n = 24
    R = lambda i: .98 + .12 * sin(2 * tau * i / n + .6) + .05 * sin(5 * tau * i / n)
    m.loft([[tuple(polar(tau * i / n, R(i) * q, y)) for i in range(n)] for q, y in ((1.28, -.09), (1.14, .035), (1.0, .04), (.9, -.03))], shade((48, 108, 96), (92, 152, 116), -.05, .05, .6, 3), (0, 0))
    for i in range(9):
        w = i * .72
        m.stone(polar(w, R(int(w / tau * n)) * 1.1, .03), (.10 + .03 * (i % 3), .055, .09), (76, 100, 112), (150, 172, 172), i, .1, 9, 6)
    for i in range(3): m.grass(polar(1 + i * 2, 1.18), 5, .08, .34, (40, 104, 84), (112, 172, 116))
    return m


def pipe_fall():
    m = W("pipeFall", 25)
    lo, hi = (44, 74, 88), (104, 142, 136)
    m.stone((0, .55, -.65), (1.32, 1.12, .85), lo, hi, 4, .14, 20, 13, .75, -.2)
    m.stone((-1.0, .1, .1), (.62, .5, .55), lo, hi, 6, .14, 14, 9, .8, -.2)
    m.stone((1.05, .05, -.05), (.52, .42, .5), lo, hi, 7, .14, 14, 8, .8, -.2)
    for i in range(12): m.ell(polar(i * 2.4, .3 + .07 * i, 0) + Vector((0, 1.6 - .06 * i, -.65)), (.26, .07, .22), (62, 128, 92) if i % 2 else (96, 164, 112), 11, 7)
    P = smooth([(.1, 1.2, -1.15), (.05, 2.0, -1.0), (0, 2.38, -.5), (0, 2.30, .1), (0, 2.10, .42)], 4)
    m.tube(P, .30, NAVY2, 20)
    m.tube(P[-2:] + [P[-1] + (P[-1] - P[-2]) * .2], .25, DARK, 16)
    for i in (2, 6, 10, 14): m.torus(P[i], P[i + 1] - P[i - 1], .31, .055, COPPER, 26, 9)
    m.torus(P[-1], P[-1] - P[-2], .30, .06, BRASS, 26, 9)
    m.port((.31, 2.38, -.42), (1, .15, 0), .11, GLOW)
    n = 24
    m.loft([[tuple(Vector((.95 * q * sin(tau * i / n), y, 1.2 + .78 * q * cos(tau * i / n)))) for i in range(n)] for q, y in ((1.12, -.15), (1.06, .10), (.92, .13), (.84, -.02))], shade(lo, hi, -.1, .15, .7, 4), (0, 0))
    return m


def fall_stream():
    m = W("fallStream", 26)
    path = [(2.06 - 2.0 * t ** 1.9, .45 + .84 * math.sqrt(t)) for t in (k / 8 for k in range(9))]
    m.loft([[(x * (.23 + .07 * j / 8), y, z + .07 * cos(x * 1.6)) for x in (-1, -.6, -.2, .2, .6, 1)] for j, (y, z) in enumerate(path)], lambda j, i, p: (176, 228, 238) if i % 2 else (112, 186, 212), (0, 0), False)
    return m


def leaf():
    m = W("leaf", 27)
    m.leaf((-.55, 0, 0), (1, .06, 0), (0, 0, 1), 1.4, 1.1, (226, 116, 44), OAK, .16)
    m.tube([(-.85, -.02, 0), (-.5, 0, 0), (.5, .03, 0)], lambda t: .03 - .02 * t, (150, 70, 36), 6)
    return m


def peak():
    """Fernberg mit weichen Graten, Schneekappe und einer kleinen Sternwarte auf halber Hoehe."""
    m = W("peak", 28)
    n, k = 28, 15
    rings = []
    for j in range(k + 1):
        t = j / k
        ring = []
        for i in range(n):
            w = tau * i / n
            ridge = abs(noise.noise(Vector((sin(w) * 1.7, t * .9, cos(w) * 1.7)))) * 2 - .35
            r = 9.0 * (1 - t) ** (1.25 - .3 * t) * (1 + .30 * ridge * (1 - t * .5)) + .16
            ring.append(tuple(polar(w + .15 * t, min(9.4, r), 24.1 * t ** .96 + (.9 * noise.noise(Vector((i * .7, j * .6, 1))) if 0 < j < k else 0))))
        rings.append(ring)
    m.loft(rings, lambda j, i, p: mix(mix((52, 76, 108), (92, 122, 150), .5 + noise.noise(V(p) * .45)), (206, 222, 238), (p[1] - 14 + 5 * noise.noise(V(p) * .45)) / 1.2))
    for w, r, h, s_ in ((.7, 6.4, 7.5, 2.8), (3.1, 6.6, 6.2, 2.6), (5.0, 6.2, 9.2, 2.9)):
        m.lathe(polar(w, r), (0, 1, 0), [(0, s_), (h * .3, s_ * .82), (h * .65, s_ * .46), (h * .9, s_ * .2), (h, .02)], shade((50, 72, 102), (118, 146, 172), 0, h, .6, .5), 16)
    return m


def cloud():
    m = W("cloud", 29)
    for i, (x, y, z, s_) in enumerate(((0, 0, 0, 3.1), (2.9, -.55, .5, 2.3), (-3.1, -.6, -.2, 2.35), (1.0, 1.65, -.3, 2.4), (-1.4, 1.2, .8, 2.1), (4.9, -1.15, -.4, 1.6), (-4.4, -1.2, .8, 1.35), (.4, -.85, 2.6, 1.9), (.8, -.7, -2.7, 1.9))):
        m.stone((x, y, z), (s_, s_ * .8, s_ * .92), (150, 162, 192), (232, 230, 226), i, .07, 14, 9, 1, -2.35)
    return m


NATURE = [rock, ice, spire, cactus, branch_pile, leaf_pile, log_stack, mushrooms, snow_drift, icicles, tumbleweed, bones, solar_wreck, signal_mast, puddle, puddle_rim, pipe_fall, fall_stream, leaf, peak, cloud,
          lily, bloom, fern_glow, fern_reed, fern_vine, fern_maple, palm, pine, plantain] + [lambda i=i: canopy(i) for i in range(3)] + [lambda i=i: fern(i) for i in range(3)] + [lambda i=i: grass(i) for i in range(5)]  # fmt: skip
NATURE_FAR = [rock, ice, spire, cactus, fern_vine, fern_maple, fern_glow, fern_reed, log_stack, mushrooms, icicles, signal_mast, pipe_fall, bones, solar_wreck, branch_pile, lily, bloom, palm, pine, plantain] + [lambda i=i: canopy(i) for i in range(3)] + [lambda i=i: fern(i) for i in range(3)]
