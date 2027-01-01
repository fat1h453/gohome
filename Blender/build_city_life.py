"""Baut Effekte, Autoradio, Strassenmobiliar und Luftverkehr der Stadt: Unity/Assets/Resources/CityLifeModels.bytes.

blender --background --factory-startup --python-exit-code 3 --python Blender/build_city_life.py
Optional hinter "--": anderer Zielpfad.

Formen und Farben kommen aus build_planet.py (Plain = schlicht und billig, Car = weich schattiert).
x = rechts, y = oben, z = vorne, Meter. Ursprung = Drehpunkt, er steht bei jedem Modell dabei.

cityDetail0L bis 2R haben denselben Ursprung wie cityCore (Boden mitten im Prachttor) und stehen nur auf den Gehwegen
(|x| 44.4 bis 47.6), nie auf der befahrbaren Flaeche. L = x < 0, R = x > 0, damit sie mit ihrer Haeuserzeile wandern koennen.
Zwischen z = 88 und 104 (GAP) bleibt alles frei. Mehr Detaildichte = mehr Lagen zeichnen.
Haupt- und Heckrotor: heliRotor aus PlanetModels.bytes sitzt bei beiden Hubschraubern auf HUB, heliTail auf TAIL.
Der Shader kennt keine Deckkraft: Qualm und Spuren verschwinden durch Schrumpfen oder ueber die Stufen brakeMark0 bis 3.
"""
import os

HOME = os.path.dirname(os.path.abspath(__file__))
import sys

sys.dont_write_bytecode = True
sys.path.append(HOME)
with open(os.path.join(HOME, "build_planet.py"), encoding="utf-8") as planet:
    exec(compile(planet.read().split("import struct\n\nHERE")[0], "build_planet.py", "exec"))

del models[:]
FAR = False

# Masse, die auch das Spiel kennt
KNOB_AT, NEEDLE_AT, NEEDLE_WAY = Vector((0.150, 0.062, 0.080)), Vector((0.075, 0.128, 0.0795)), 0.085  # Radio: Regler, Mitte der Skala, Weg nach beiden Seiten
HUB, TAIL = Vector((0, 2.72, -0.10)), Vector((0.16, 1.98, -4.10))
SPOT_AT, NEWS_AT = Vector((0, 0.50, 1.30)), Vector((0, 0.50, 1.42))  # Gelenke von policeLight und newsCamera
POLICE_EYE, NEWS_EYE, ZEP_EYE = Vector((0.42, 1.06, 1.62)), Vector((0.46, 1.02, 1.78)), Vector((1.25, 0.35, 8.05))
ZEP_PROP, ZEP_LONG, ZEP_FAT = Vector((2.55, -2.55, -1.62)), 9.6, 2.9
FLOOR_Y = 0.262  # Gehweg der Stadt


# ================================================================ 25 Auspuff

def exhaust_flames():
    """Stichflamme aus dem Rohr. Ursprung in der Rohrmuendung, sie schlaegt nach -z aus, 1 m lang. Zwei Fassungen zum Flackern."""
    blue, white, orange, red = rgb(120, 190, 255), rgb(255, 250, 214), rgb(255, 150, 34), rgb(222, 58, 30)
    for name, seed in (("exhaustFlameA", 3), ("exhaustFlameB", 8)):
        m, rng = Plain(name, 0.0), random.Random(seed)
        rows = [(0, 0.055, blue), (0.08, 0.085, white), (0.26, 0.150, HOT), (0.50, 0.135, orange), (0.74, 0.075, orange), (1.0, 0.0, red)]
        n = 10
        wave = [[rng.uniform(-1, 1) for _ in range(n)] for _ in rows]
        def at(j, k):
            t, r, _ = rows[j]
            a = TAU * k / n + 1.1 * t
            q = r * (1 + (0.34 if k % 2 else -0.22) * min(1, 3 * t) + 0.14 * wave[j][k % n])
            sway = 0.035 * math.sin(6 * t + seed) * t
            return Vector((q * math.cos(a) + sway, q * math.sin(a) + 0.05 * t * t, -t - (0.07 * wave[j][k % n] if 0 < j < 5 else 0)))
        for j in range(len(rows) - 1):
            for k in range(n):
                c0, c1 = rows[j][2], rows[j + 1][2]
                m.face([at(j, k), at(j, k + 1), at(j + 1, k + 1), at(j + 1, k)], [c0, c0, c1, c1])
        for k in range(5):  # Zungen, die seitlich abreissen
            a, t = TAU * k / 5 + seed, 0.45 + 0.1 * (k % 3)
            e = Vector((math.cos(a), math.sin(a), 0))
            u = Vector((-e.y, e.x, 0)) * 0.035
            p, q = e * 0.11 + Vector((0, 0, -t)), e * 0.21 + Vector((0, 0, -t - 0.30))
            m.face([p - u, p + u, q], [HOT, orange, red])
            m.face([p + e * 0.05, p - e * 0.03, q], [HOT, orange, red])
        for k in range(7):  # Funken
            p = Vector((rng.uniform(-0.2, 0.2), rng.uniform(-0.12, 0.2), -rng.uniform(0.6, 1.15)))
            m.ball(p, 0.012 + 0.010 * rng.random(), HOT if k % 2 else EMBER, 4, 3)


def cloud(name, lumps, tones, seg, rings, seed):
    """Wolke aus ueberlappenden, unruhigen Kugeln: unten dunkel, oben hell. Ursprung in der Mitte."""
    m = Plain(name, 0.012)
    dark, light = tones
    for i, (c, r) in enumerate(lumps):
        c = Vector(c)
        def at(k, j):
            t, f = PI * j / rings, TAU * (k % seg + 0.5 * (j % 2)) / seg
            q = r * (0.90 + 0.22 * noise_at(k % seg + 13 * j, seed + i) if 0 < j < rings else 0.95)
            return c + Vector((q * math.sin(t) * math.cos(f), -q * math.cos(t), q * math.sin(t) * math.sin(f)))
        def tone(p):
            return mix(dark, light, min(1, max(0, 0.5 + 0.9 * (p.y - c.y) / r * 0.5 + 0.35 * p.y)))
        for j in range(rings):
            for k in range(seg):
                a, b, d, e = at(k, j), at(k + 1, j), at(k + 1, j + 1), at(k, j + 1)
                quad = [a, d, e] if j == 0 else [a, b, d] if j == rings - 1 else [a, b, d, e]
                if all(any((p - Vector(o)).length < s * 0.86 for q, (o, s) in enumerate(lumps) if q != i) for p in quad):
                    continue  # steckt ganz in einer anderen Kugel
                m.face(quad, [tone(p) for p in quad])


def smoke():
    """exhaustPuff rund 0.5 m, tyreSmokeA bis C rund 1.1 m breit."""
    cloud("exhaustPuff", [((0, 0, 0), 0.17), ((0.14, 0.05, 0.04), 0.12), ((-0.12, 0.07, -0.05), 0.13), ((0.02, 0.14, 0.08), 0.10), ((-0.02, -0.04, -0.14), 0.11)], (rgb(84, 80, 96), rgb(196, 190, 200)), 9, 6, 2)
    tones = rgb(150, 152, 168), rgb(244, 242, 246)
    cloud("tyreSmokeA", [((0, 0, 0), 0.34), ((0.30, -0.02, 0.08), 0.24), ((-0.28, 0.04, -0.10), 0.27), ((0.06, 0.24, 0.06), 0.23), ((-0.08, 0.06, 0.30), 0.21), ((0.10, 0.02, -0.30), 0.22)], tones, 11, 7, 4)
    cloud("tyreSmokeB", [((0.05, 0.02, 0), 0.30), ((-0.30, -0.04, 0.05), 0.22), ((0.34, 0.08, -0.08), 0.21), ((-0.10, 0.25, -0.06), 0.24), ((0.18, 0.28, 0.12), 0.17), ((0.02, -0.02, 0.28), 0.22)], tones, 11, 7, 9)
    cloud("tyreSmokeC", [((0, 0, 0), 0.22), ((0.22, 0.10, 0.02), 0.16), ((-0.20, 0.08, 0.06), 0.18), ((0.02, 0.22, -0.08), 0.15)], tones, 10, 6, 14)


# ================================================================ 27 Bremsspur und Gummi

def brake_marks():
    """Bremsspur, 1 m lang (z -0.5 bis 0.5), 0.22 breit, plan auf y = 0.014, laesst sich aneinanderreihen.

    Stufe 0 ist frisch. Jede weitere Stufe laesst Stuecke der vorigen weg und wird matter, so verblasst sie ohne Deckkraft."""
    lanes = [(-0.110, -0.082, 0.5), (-0.074, -0.030, 0.9), (-0.022, 0.022, 0.75), (0.030, 0.074, 0.9), (0.082, 0.110, 0.5)]
    parts = 14
    for stage, (least, tone) in enumerate(((0.0, rgb(24, 22, 26)), (0.30, rgb(32, 30, 35)), (0.58, rgb(42, 39, 46)), (0.80, rgb(52, 49, 58)))):
        m = Plain("brakeMark%d" % stage, 0.05)
        for i, (x0, x1, strong) in enumerate(lanes):
            for k in range(parts):
                luck = noise_at(k * 5 + i, 6) * 0.7 + 0.3 * strong
                if luck < least or not stage and strong < 0.6 and noise_at(k, i + 40) < 0.25:
                    continue
                z0, z1 = -0.5 + k / parts, -0.5 + (k + 1) / parts
                slim = 0.10 * stage * (x1 - x0)
                gap = 0.012 * stage
                j = lambda q: 0.004 * (noise_at(q % parts, i + 9) - 0.5) * (1 + stage)
                m.face([(x0 + slim + j(k), 0.014, z0 + gap), (x1 - slim + j(k), 0.014, z0 + gap), (x1 - slim + j(k + 1), 0.014, z1 - gap), (x0 + slim + j(k + 1), 0.014, z1 - gap)], mix(tone, INK, 0.25 * (1 - strong)))


def rubber_crumbs():
    """Gummiabrieb: rubberCrumbA ist eine Rolle (6 cm), rubberCrumbB ein Broeckchen (4 cm). Ursprung in der Mitte."""
    curl = Plain("rubberCrumbA", 0.05)
    path = [Vector((0.022 * math.cos(1.9 * t) * (1 - 0.12 * t), 0.022 * math.sin(1.9 * t) * (1 - 0.12 * t), -0.03 + 0.012 * t)) for t in (0.42 * k for k in range(14))]
    curl.tube(path, [0.002 + 0.007 * math.sin(PI * k / 13) for k in range(14)], rgb(44, 42, 48), 5)
    lump, rng = Plain("rubberCrumbB", 0.08), random.Random(4)
    ring = [(rng.uniform(0.8, 1.15), rng.uniform(0.75, 1.1)) for _ in range(6)]
    at = lambda k, h, q: (0.020 * ring[k % 6][q] * math.cos(TAU * k / 6), h, 0.015 * ring[k % 6][q] * math.sin(TAU * k / 6))
    for k in range(6):
        lump.face([at(k, -0.008, 0), at(k + 1, -0.008, 0), at(k + 1, 0.008, 1), at(k, 0.008, 1)], rgb(48, 46, 54))
        lump.face([at(k, 0.008, 1), at(k + 1, 0.008, 1), (0.002, 0.013, 0)], rgb(66, 63, 72))
        lump.face([at(k, -0.008, 0), at(k + 1, -0.008, 0), (0, -0.012, 0.002)], rgb(36, 34, 40))


# ================================================================ 26 Autoradio

def rounded(m, w, h, r, z0, z1, tone, c=(0, 0), cap=None, n=6):
    """Rechteck mit runden Ecken als Koerper von z0 bis z1, Vorderseite cap."""
    line = []
    for qx, qy, start in ((1, 1, 0), (-1, 1, PI / 2), (-1, -1, PI), (1, -1, 3 * PI / 2)):
        for k in range(n + 1):
            a = start + PI / 2 * k / n
            line.append((c[0] + qx * (w / 2 - r) + r * math.cos(a), c[1] + qy * (h / 2 - r) + r * math.sin(a)))
    for (xa, ya), (xb, yb) in zip(line, line[1:] + line[:1]):
        m.face([(xa, ya, z0), (xb, yb, z0), (xb, yb, z1), (xa, ya, z1)], tone)
    if cap:
        m.face([(x, y, z1) for x, y in line], cap)
    return line


def radio():
    """Retro-futuristisches Autoradio, 0.44 x 0.21 x 0.16. Ursprung unten in der Mitte, Front +z.

    radioKnob dreht um z und sitzt auf KNOB_AT, radioNeedle wandert in x um NEEDLE_AT, hoechstens NEEDLE_WAY nach beiden Seiten."""
    m = Plain("radioBody", 0.0)
    shell, dark, face_ = TEAL, mix(TEAL, INK, 0.45), rgb(244, 232, 204)
    # Gehaeuse in weichen Stufen
    for w, h, z0, z1, tone in ((0.36, 0.15, -0.080, -0.072, dark), (0.40, 0.18, -0.072, -0.050, dark), (0.42, 0.195, -0.050, 0.046, shell), (0.43, 0.205, 0.046, 0.058, CHROME), (0.42, 0.195, 0.058, 0.066, CHROME)):
        rounded(m, w, h, 0.032 if w < 0.4 else 0.045, z0, z1, tone, (0, 0.105), tone, 8)
    rounded(m, 0.36, 0.15, 0.032, -0.080, -0.0801, dark, (0, 0.105), dark)
    rounded(m, 0.396, 0.172, 0.036, 0.066, 0.070, face_, (0, 0.105), face_, 8)
    for y in (0.080, 0.105, 0.130):  # Zierrippen an den Seiten
        for s in SIDES:
            m.block((s * 0.2125, y, -0.002), (0.006, 0.007, 0.080), CHROME, floor=True)
    # Lautsprecher links: Chromring, Stoffkegel, geschwungene Stege
    c = (-0.116, 0.105, 0.070)
    m.lathe(c, (0, 0, 1), [(0, 0.076, GOLD), (0.010, 0.074, GOLD), (0.013, 0.068, CHROME), (0.008, 0.063, CHROME), (0.002, 0.060, rgb(112, 46, 74)), (0.0005, 0.030, rgb(70, 30, 52)), (0.006, 0.016, GOLD), (0.010, 0, GOLD)], 30)
    for k in range(-3, 4):
        y, half = 0.0165 * k, math.sqrt(max(0, 0.063 ** 2 - (0.0165 * k) ** 2))
        m.tube([(c[0] - half, c[1] + y, 0.078), (c[0], c[1] + y * 1.06, 0.084), (c[0] + half, c[1] + y, 0.078)], 0.0028, CHROME, 6)
    # Skala: dunkles Fenster mit leuchtenden Strichen, darueber laeuft die Nadel
    x0, y0 = NEEDLE_AT.x, NEEDLE_AT.y
    rounded(m, 0.206, 0.070, 0.014, 0.070, 0.0755, GOLD, (x0, y0), GOLD)
    rounded(m, 0.194, 0.058, 0.010, 0.0755, 0.0760, INK, (x0, y0), mix(NIGHT, INK, 0.55))
    for k in range(29):
        x, big = x0 - NEEDLE_WAY + 2 * NEEDLE_WAY * k / 28, k % 4 == 0
        h = 0.016 if big else 0.009
        m.face([(x - (0.0011 if big else 0.0006), y0 + 0.021 - h, 0.0764), (x + (0.0011 if big else 0.0006), y0 + 0.021 - h, 0.0764), (x + (0.0011 if big else 0.0006), y0 + 0.021, 0.0764), (x - (0.0011 if big else 0.0006), y0 + 0.021, 0.0764)], HOT if big else AMBER)
    for k in range(8):  # Bildzeichen der Sender statt Zahlen
        city_emblem(m, (x0 - NEEDLE_WAY + 2 * NEEDLE_WAY * k / 7, y0 - 0.013, 0.0764), (1, 0, 0), (0, 1, 0), 0.0068, k % 6, (GLOW, PINK, AMBER)[k % 3])
    # Regler: Fassung rechts (radioKnob), links davon der feste Lautstaerkeknopf, dazwischen Stationstasten
    for x, r in ((KNOB_AT.x, 0.034), (-0.008, 0.024)):
        m.lathe((x, KNOB_AT.y, 0.070), (0, 0, 1), [(0, r, GOLD), (0.004, r * 0.97, GOLD), (0.005, r * 0.80, dark), (0.004, 0, dark)], 26)
        for k in range(11):
            a = PI * (1.25 - 1.5 * k / 10)
            e = Vector((math.cos(a), math.sin(a), 0))
            p, u = Vector((x, KNOB_AT.y, 0.0712)) + e * (r + 0.003), Vector((-e.y, e.x, 0)) * 0.0009
            m.face([p - u, p + u, p + u + e * 0.005, p - u + e * 0.005], CARPET if k > 8 else INK)
    knob(m, Vector((-0.008, KNOB_AT.y, 0.074)), 0.0175, 16, 0.6)
    for k in range(4):
        x = 0.034 + 0.0225 * k
        rounded(m, 0.0185, 0.026, 0.004, 0.070, 0.079 if k != 1 else 0.074, CREAM, (x, KNOB_AT.y), PEARL if k != 1 else HOT, 3)
    m.lathe((0.182, 0.190, 0.066), (0, 0, 1), [(0, 0.007, GOLD), (0.006, 0.007, GOLD), (0.008, 0.005, GLOW), (0.011, 0, GLOW)], 12)
    # Fuesse, Haltebuegel und Antenne
    for s in SIDES:
        m.turned((s * 0.15, 0.0, 0.0), [(0, 0.016, COAL), (0.006, 0.018, COAL), (0.012, 0.014, CHROME)], 10)
        m.tube([(s * 0.216, 0.105, -0.010), (s * 0.232, 0.125, -0.010), (s * 0.226, 0.215, -0.010), (s * 0.190, 0.236, -0.010)], 0.0055, CHROME, 7)
        m.ball((s * 0.216, 0.105, -0.010), 0.011, GOLD, 9, 6)
    m.tube([(-0.190, 0.236, -0.010), (0, 0.240, -0.010), (0.190, 0.236, -0.010)], 0.0060, WINE, 8)
    m.tube([(0.165, 0.190, -0.055), (0.195, 0.300, -0.062), (0.245, 0.470, -0.074)], [0.0042, 0.0030, 0.0018], CHROME, 6)
    m.ball((0.246, 0.474, -0.0745), 0.0065, HOT, 8, 6)

    k_ = Plain("radioKnob", 0.0)
    knob(k_, Vector((0, 0, -0.006)), 0.0265, 24, 1.0)
    needle = Plain("radioNeedle", 0.0)
    needle.block((0, 0, 0), (0.0030, 0.052, 0.0018), CARPET, floor=True)
    needle.face([(-0.0055, 0.031, 0.0012), (0.0055, 0.031, 0.0012), (0, 0.022, 0.0012)], EMBER)
    needle.ball((0, -0.026, 0), (0.0030, 0.0030, 0.0016), GOLD, 7, 5)


def knob(m, c, r, teeth, mark):
    """Geriffelter Drehknopf nach +z, heller Strich zeigt nach oben. Ursprung an der Rueckseite auf der Achse."""
    n = teeth * 2
    at = lambda k, q, z: c + Vector((r * q * (1.0 if k % 2 else 0.93) * math.cos(TAU * k / n), r * q * (1.0 if k % 2 else 0.93) * math.sin(TAU * k / n), z))
    flat_ = lambda k, q, z: c + Vector((r * q * math.cos(TAU * k / n), r * q * math.sin(TAU * k / n), z))
    high = r * 0.75
    for k in range(n):
        m.face([at(k, 1, 0), at(k + 1, 1, 0), at(k + 1, 0.95, high), at(k, 0.95, high)], (rgb(58, 52, 62), COAL)[k % 2])
        m.face([at(k, 0.95, high), at(k + 1, 0.95, high), flat_(k + 1, 0.80, high * 1.12), flat_(k, 0.80, high * 1.12)], CHROME)
        m.face([flat_(k, 0.80, high * 1.12), flat_(k + 1, 0.80, high * 1.12), flat_(k + 1, 0.74, high * 1.02), flat_(k, 0.74, high * 1.02)], GOLD)
        m.face([flat_(k, 0.74, high * 1.02), flat_(k + 1, 0.74, high * 1.02), c + Vector((0, 0, high * 1.10))], [mix(TEAL, WHITE, 0.25), mix(TEAL, WHITE, 0.25), TEAL])
    m.face([c + Vector((x * r, y * r, high * 1.16)) for x, y in ((-0.07, 0.18), (0.07, 0.18), (0.07, 0.72), (-0.07, 0.72))], HOT if mark > 0.8 else PEARL)


# ================================================================ 28 Strassenmobiliar in drei Lagen

def disc_xy(m, c, r, tone, n=16):
    m.face([(c[0] + r * math.cos(TAU * k / n), c[1] + r * math.sin(TAU * k / n), c[2]) for k in range(n)], tone)


def frame_xy(m, x, y, w, h, z, rim, tone, edge=0.06):
    m.face([(x - w / 2, y - h / 2, z), (x + w / 2, y - h / 2, z), (x + w / 2, y + h / 2, z), (x - w / 2, y + h / 2, z)], rim)
    w, h, z = w - 2 * edge, h - 2 * edge, z + 0.03  # unter 3 cm flimmert es aus der Ferne
    m.face([(x - w / 2, y - h / 2, z), (x + w / 2, y - h / 2, z), (x + w / 2, y + h / 2, z), (x - w / 2, y + h / 2, z)], tone)


def planter(m, seed):
    """Marmortrog mit Bluetenpolstern in Rot, Gold und Rosa."""
    low, top = rect(0, 0, 0.95, 0.34), rect(0, 0, 1.06, 0.42)
    m.prism(rect(0, 0, 0.90, 0.30), rect(0, 0, 0.90, 0.30), 0, 0.08, GOLD, GOLD)
    m.prism(low, top, 0.08, 0.52, mix(MARBLE, PLUM, 0.16), MARBLE)
    m.prism(grow(top, 0.05), grow(top, 0.05), 0.52, 0.60, GOLD, GOLD, LEATHER)
    for k in range(5):
        x = -0.78 + 0.39 * k
        city_bush(m, (x, 0.70, 0.05 * (-1) ** k), 0.27 + 0.05 * (k % 2), 8, 5, seed + k)
        for q in range(5):
            a, tone = TAU * q / 5 + k, (CARPET, HOT, PINK, WHITE)[(k + seed) % 4]
            m.ball((x + 0.19 * math.cos(a), 0.90 + 0.05 * (q % 2), 0.05 * (-1) ** k + 0.19 * math.sin(a)), 0.055, tone, 5, 3)
    city_emblem(m, (0, 0.31, 0.412), (1, 0, 0), (0, 1, 0.182), 0.13, seed % 6, GOLD)  # liegt auf der schraegen Wand, sonst steckt es halb darin


def bollards(m, seed):
    """Vier Goldpoller mit Leuchtring, dazwischen rote Kordeln."""
    for k in range(4):
        x = -1.2 + 0.8 * k
        m.turned((x, 0, 0), [(0, 0.17, MARBLE), (0.06, 0.17, GOLD), (0.10, 0.10, GOLD), (0.62, 0.075, GOLD), (0.64, 0.105, GOLD), (0.70, 0.105, HOT), (0.80, 0.105, HOT), (0.82, 0.115, GOLD), (0.90, 0.075, DEEPGOLD), (0.96, 0, GOLD)], 9)
        if k < 3:
            m.tube([(x + 0.09 + 0.62 * q / 5, 0.58 - 0.16 * math.sin(PI * q / 5), 0) for q in range(6)], 0.028, CARPET, 5)


def charge_post(m, seed):
    """Ladesaeule mit Leuchtanzeige, Blitz und Kabel."""
    m.prism(rect(0, 0, 0.34, 0.26), rect(0, 0, 0.34, 0.26), 0, 0.10, GOLD, GOLD, GOLD)
    m.prism(rect(0, 0, 0.26, 0.18), rect(0, 0, 0.22, 0.13), 0.10, 1.62, PEARL, WHITE)
    m.prism(rect(0, 0, 0.26, 0.17), rect(0, 0, 0.14, 0.08), 1.62, 1.80, TEAL, TEAL, GOLD)
    m.prism(rect(0, 0, 0.255, 0.165), rect(0, 0, 0.255, 0.165), 1.55, 1.62, GLOW, GLOW)
    frame_xy(m, 0, 1.26, 0.36, 0.34, 0.170, GOLD, NIGHT, 0.03)
    for k in range(4):  # Ladebalken
        m.face([(-0.11 + 0.06 * k, 1.15, 0.225), (-0.07 + 0.06 * k, 1.15, 0.225), (-0.07 + 0.06 * k, 1.21 + 0.04 * k, 0.225), (-0.11 + 0.06 * k, 1.21 + 0.04 * k, 0.225)], GLOW if k < 3 else AMBER)
    city_emblem(m, (0, 0.72, 0.186), (1, 0, 0), (0, 1, 0), 0.20, 4, HOT)
    m.ball((0.27, 1.02, 0), (0.05, 0.10, 0.07), GOLD, 7, 5)
    m.tube([(0.27, 1.00, 0.02), (0.36, 0.62, 0.10), (0.40, 0.22, 0.16), (0.30, 0.13, 0.26), (0.12, 0.30, 0.27), (0.02, 0.42, 0.24)], 0.026, COAL, 6)
    m.ball((0.02, 0.44, 0.23), (0.05, 0.08, 0.05), CHROME, 7, 5)


def bin_(m, seed):
    """Polierter Abfallbehaelter, zwei Fassungen nebeneinander."""
    for x, tone in ((-0.32, WINE), (0.32, TEAL)):
        m.turned((x, 0, 0), [(0, 0.20, GOLD), (0.06, 0.24, tone), (0.40, 0.27, tone), (0.44, 0.285, GOLD), (0.50, 0.285, GOLD), (0.54, 0.27, tone), (0.80, 0.26, tone), (0.84, 0.28, GOLD), (0.94, 0.20, GOLD), (1.02, 0.07, GOLD), (1.08, 0, HOT)], 12)
        frame_xy(m, x, 0.68, 0.26, 0.14, 0.29, GOLD, INK, 0.02)


def ad_column(m, seed):
    """Litfasssaeule mit hinterleuchteten Bildern und Goldkuppel."""
    n = 18
    m.turned((0, 0, 0), [(0, 0.66, MARBLE), (0.22, 0.64, GOLD), (0.30, 0.54, GOLD)], n)
    posters = [(WINE, 2, GOLD), (OCEAN, 0, HOT), (PINK, 5, WHITE), (NIGHT, 1, HOT), (JADE, 3, AMBER), (PLUM, 4, GLOW)]
    for k in range(n):
        a, b = TAU * k / n, TAU * (k + 1) / n
        tone = posters[(k // 6 + seed) % 6][0]
        p = lambda t, y: (0.52 * math.cos(t), y, 0.52 * math.sin(t))
        m.face([p(a, 0.30), p(b, 0.30), p(b, 2.62), p(a, 2.62)], [mix(tone, INK, 0.25), mix(tone, INK, 0.25), mix(tone, WHITE, 0.15), mix(tone, WHITE, 0.15)])
    for k in range(3):
        a = TAU * (k + 0.5) / 3
        e, u = Vector((math.cos(a), 0, math.sin(a))), Vector((math.sin(a), 0, -math.cos(a)))
        _, kind, tone = posters[(k + seed) % 6]
        city_emblem(m, e * 0.56 + Vector((0, 1.62, 0)), u, (0, 1, 0), 0.40, kind, tone)
        for y in (0.92, 2.24):
            c = e * 0.545 + Vector((0, y, 0))
            m.face([c - u * 0.26, c + u * 0.26, c + u * 0.26 + Vector((0, 0.05, 0)), c - u * 0.26 + Vector((0, 0.05, 0))], tone)
        b = TAU * k / 3
        f = Vector((math.cos(b), 0, math.sin(b))) * 0.53
        m.block((f.x, 1.46, f.z), (0.09, 2.34, 0.09), GOLD)
    m.turned((0, 2.62, 0), [(0, 0.60, GOLD), (0.10, 0.66, HOT), (0.20, 0.66, GOLD), (0.28, 0.56, DEEPGOLD), (0.52, 0.42, GOLD), (0.72, 0.16, DEEPGOLD), (0.80, 0.08, GOLD), (1.10, 0, GOLD)], n)


def map_board(m, seed):
    """Stadtplan fuer Touristen: Allee, Stationen als Punkte, dicke Nadel."""
    for s in SIDES:
        m.turned((s * 0.82, 0, 0), [(0, 0.12, GOLD), (0.08, 0.07, GOLD), (2.30, 0.05, GOLD), (2.34, 0.10, HOT), (2.46, 0.08, HOT), (2.54, 0, GOLD)], 8)
    m.block((0, 1.42, 0), (1.58, 1.36, 0.10), DEEPGOLD, GOLD, floor=True)
    for z, way in ((0.055, 1), (-0.055, -1)):
        at = lambda x, y, e: (x * way, y, z + way * e)
        box_ = lambda x0, x1, y0, y1, e, tone: m.face([at(x0, y0, e), at(x1, y0, e), at(x1, y1, e), at(x0, y1, e)], tone)
        box_(-0.72, 0.72, 0.82, 2.02, 0.025, rgb(232, 222, 196))  # jede Schicht rund 3 cm vor der vorigen, sonst flimmert es aus der Ferne
        box_(-0.10, 0.10, 0.82, 1.78, 0.055, ASPHALT)
        for k in range(6):
            box_(-0.012, 0.012, 0.88 + 0.15 * k, 0.95 + 0.15 * k, 0.085, PAINT)
        for g in SIDES:
            for k in range(5):
                box_(*sorted((g * 0.50, g * 0.66)), 0.88 + 0.21 * k, 1.02 + 0.21 * k, 0.055, (HONEY, ROSE, OCEAN, PLUM, JADE)[(k + (g > 0) * 2) % 5])
        for x, y, tone in ((-0.30, 1.05, TEAL), (0.30, 1.05, FUEL), (-0.30, 1.30, PINK), (0.30, 1.30, LILAC), (-0.30, 1.58, GOLD)):
            m.face([at(x + 0.055 * math.cos(TAU * k / 8), y + 0.055 * math.sin(TAU * k / 8), 0.055) for k in range(8)], tone)
        city_emblem(m, at(0, 1.89, 0.055), (way, 0, 0), (0, 1, 0), 0.09, 2, GOLD)
        m.ball(at(0.02, 1.42, 0.115), (0.075, 0.075, 0.03), CARPET, 8, 5)
        m.face([at(-0.035, 1.37, 0.115), at(0.075, 1.37, 0.115), at(0.02, 1.24, 0.095)], CARPET)


def ticker(m, seed):
    """Boersentafel: steigende Balken und Pfeil nach oben, auf beiden Seiten."""
    m.prism(rect(0, 0, 0.50, 0.22), rect(0, 0, 0.36, 0.14), 0, 0.30, MARBLE, MARBLE, GOLD)
    m.block((0, 0.85, 0), (0.20, 1.12, 0.12), GOLD)
    m.block((0, 2.10, 0), (1.90, 1.40, 0.20), GOLD, HOT, floor=True)
    for way in (1, -1):
        at = lambda x, y, e: (-x * way, y, way * (0.10 + e))  # x laeuft fuer den Betrachter nach rechts, die Kurse steigen also
        m.face([at(-0.88, 1.48, 0.03), at(0.88, 1.48, 0.03), at(0.88, 2.72, 0.03), at(-0.88, 2.72, 0.03)], mix(NIGHT, INK, 0.6))
        heights = (0.16, 0.24, 0.20, 0.36, 0.32, 0.50, 0.62)
        for k, h in enumerate(heights):
            x = -0.76 + 0.20 * k
            m.face([at(x, 1.56, 0.06), at(x + 0.13, 1.56, 0.06), at(x + 0.13, 1.56 + h, 0.06), at(x, 1.56 + h, 0.06)], GLOW if k != 2 and k != 4 else PINK)
        dots = [(-0.70 + 0.20 * k, 1.74 + h * 1.05) for k, h in enumerate(heights)]
        for (xa, ya), (xb, yb) in zip(dots, dots[1:]):
            m.face([at(xa, ya - 0.02, 0.09), at(xb, yb - 0.02, 0.09), at(xb, yb + 0.02, 0.09), at(xa, ya + 0.02, 0.09)], HOT)
        m.face([at(0.60, 2.36, 0.09), at(0.82, 2.36, 0.09), at(0.71, 2.60, 0.09)], HOT)
        m.face([at(0.66, 1.70, 0.09), at(0.76, 1.70, 0.09), at(0.76, 2.36, 0.09), at(0.66, 2.36, 0.09)], HOT)


def guard_booth(m, seed):
    """Waechterhaus mit Kamera: hier passt jemand auf."""
    ring = oval(0, 0, 0.72, 0.72, 8, 0)
    m.prism(grow(ring, 0.12), grow(ring, 0.12), 0, 0.14, GOLD, GOLD, MARBLE)
    m.prism(ring, ring, 0.14, 1.02, NIGHT, mix(NIGHT, OCEAN, 0.4))
    m.prism(grow(ring, 0.03), grow(ring, 0.03), 1.02, 1.12, GOLD, GOLD)
    for k in range(8):
        (xa, za), (xb, zb) = ring[k], ring[(k + 1) % 8]
        m.face([(xa, 1.12, za), (xb, 1.12, zb), (xb, 2.10, zb), (xa, 2.10, za)], [GLASS, GLASS, SHINE_GLASS, SHINE_GLASS])
        m.block((xa * 1.01, 1.62, za * 1.01), (0.07, 1.0, 0.07), GOLD)
    m.prism(grow(ring, 0.18), grow(ring, 0.18), 2.10, 2.24, GOLD, GOLD, GOLD)
    m.turned((0, 2.24, 0), [(0, 0.80, NIGHT), (0.26, 0.56, NIGHT), (0.42, 0.18, GOLD), (0.50, 0.12, rgb(40, 110, 255)), (0.70, 0.12, rgb(40, 110, 255)), (0.78, 0, GOLD)], 12)
    city_emblem(m, (0, 0.60, 0.69), (1, 0, 0), (0, 1, 0), 0.26, 1, GOLD)
    m.tube([(0.62, 2.20, 0.30), (0.80, 2.50, 0.42), (0.84, 2.56, 0.52)], 0.028, CHROME, 5)
    m.lathe((0.84, 2.56, 0.44), (0.15, -0.25, 1), [(0, 0, PEARL), (0, 0.075, PEARL), (0.26, 0.075, PEARL), (0.30, 0.085, COAL), (0.28, 0.05, INK), (0.27, 0, GLOW)], 10)


def flags(m, seed):
    """Drei Fahnen am Goldmast, 5.4 bis 6 m hoch."""
    m.prism(rect(0, 0, 1.15, 0.26), rect(0, 0, 1.05, 0.20), 0, 0.26, MARBLE, MARBLE, GOLD)
    for k in range(3):
        x, high, tone = -0.85 + 0.85 * k, 5.6 + 0.5 * (k == 1), (CARPET, GOLD, OCEAN)[(k + seed) % 3]
        m.turned((x, 0.2, 0), [(0, 0.055, GOLD), (high - 0.2, 0.030, GOLD), (high - 0.12, 0.09, HOT), (high, 0, GOLD)], 6)
        f = lambda j: (x + 0.06 * math.sin(1.4 * j + k), -0.035 * j, 0.03 + 0.24 * j)
        for q in range(5):
            (xa, ya, za), (xb, yb, zb) = f(q), f(q + 1)
            m.face([(xa, high - 1.0 + ya, za), (xb, high - 1.0 + yb, zb), (xb, high - 0.15 + yb, zb), (xa, high - 0.15 + ya, za)], [mix(tone, INK, 0.22 * (q % 2)), mix(tone, INK, 0.22 * ((q + 1) % 2)), tone, tone])


def kiosk(m, seed):
    """Souvenirstand: achteckig, gestreiftes Dach, Spielzeugautos in der Auslage."""
    ring = oval(0, 0, 1.02, 0.92, 8, 0)
    m.prism(grow(ring, 0.10), grow(ring, 0.10), 0, 0.10, MARBLE, MARBLE, MARBLE)
    m.prism(ring, ring, 0.10, 1.05, mix(WINE, INK, 0.25), WINE)
    m.prism(grow(ring, 0.14), grow(ring, 0.14), 1.05, 1.14, GOLD, GOLD, MARBLE)
    core = oval(0, -0.05, 0.42, 0.36, 8, 0)
    m.prism(core, core, 1.14, 2.36, mix(AMBER, HONEY, 0.3), AMBER)
    for k in range(8):
        x, z = ring[k]
        m.block((x * 0.98, 1.75, z * 0.98), (0.07, 1.24, 0.07), GOLD)
        city_emblem(m, (0.98 * math.cos(TAU * (k + 1) / 8), 0.58, 0.89 * math.sin(TAU * (k + 1) / 8)), (math.sin(TAU * (k + 1) / 8), 0, -math.cos(TAU * (k + 1) / 8)), (0, 1, 0), 0.20, (k + seed) % 6, GOLD)
    for k in range(5):  # Auslage: kleine Wagen auf der Theke
        a, first = PI * (0.12 + 0.19 * k), len(m.faces)
        small_car(m, 0, 0, 0, PI / 2 - a, COATS[(k + seed) % 8], 1, k % 3)
        for points, _ in m.faces[first:]:
            for p in points:
                p.x, p.y, p.z = p.x * 0.11 + 0.88 * math.cos(a), p.y * 0.11 + 1.145, p.z * 0.11 + 0.80 * math.sin(a)
    n = 16
    for k in range(n):
        p = lambda t, r, y: (r * math.cos(TAU * t / n), y, r * 0.92 * math.sin(TAU * t / n))
        tone = CARPET if k % 2 else WHITE
        m.face([p(k, 1.40, 2.34), p(k + 1, 1.40, 2.34), p(k + 1, 0.62, 2.80), p(k, 0.62, 2.80)], tone)
        m.face([p(k, 0.62, 2.80), p(k + 1, 0.62, 2.80), (0, 3.12, 0)], tone)
        m.face([p(k, 1.40, 2.34), p(k + 1, 1.40, 2.34), p(k + 0.5, 1.41, 2.12)], GOLD if k % 2 else CARPET)
    m.turned((0, 3.05, 0), [(0, 0.14, GOLD), (0.10, 0.20, HOT), (0.32, 0.20, HOT), (0.42, 0, GOLD)], 10)


def statue(m, seed):
    """Goldener Wagen auf Marmorsockel."""
    m.prism(rect(0, 0, 1.30, 0.78), rect(0, 0, 1.30, 0.78), 0, 0.12, GOLD, GOLD, GOLD)
    m.prism(rect(0, 0, 1.18, 0.66), rect(0, 0, 1.08, 0.58), 0.12, 1.10, mix(MARBLE, PLUM, 0.2), MARBLE)
    m.prism(rect(0, 0, 1.24, 0.72), rect(0, 0, 1.24, 0.72), 1.10, 1.24, GOLD, GOLD, MARBLE)
    first = len(m.faces)
    small_car(m, 0, 0, 0, PI / 2, GOLD, 0, 2 if seed % 2 else 0)
    for i in range(first, len(m.faces)):
        points, color = m.faces[i]
        for p in points:
            p.x, p.y, p.z = p.x * 0.62, p.y * 0.62 + 1.24, p.z * 0.62
    city_emblem(m, (0, 0.62, 0.645), (1, 0, 0), (0, 1, 0), 0.28, 2, GOLD)
    for s in SIDES:
        m.turned((s * 1.05, 0.12, 0.95), [(0, 0.10, COAL), (0.10, 0.12, GOLD), (0.16, 0.10, HOT), (0.20, 0, HOT)], 8)


PHOTO_Z, PHOTO_BOX = -0.45, (-1.20, 0.45, 1.20, 2.35)  # Mitte des Rahmens, Bildflaeche (sichtbar x -1.17 bis 1.17, y 0.48 bis 2.32)
STILL_AT, SHOT_AT = 0.050, 0.095  # Abstand des eingebauten Standbilds und der Wechselfotos von der Rahmenmitte, vorne und hinten


def face_car(u, v, s, body, look=0.0, blush=None):
    """Wagen von vorne mit Augen und Laecheln: 2 s breit, Reifen stehen auf v."""
    at = lambda points: [(u + x * s, v + y * s) for x, y in points]
    ring = lambda x, y, r, tone, n=16: dot(u + x * s, v + y * s, r * s, tone, n)
    dark, light = mix(body, INK, 0.28), mix(body, WHITE, 0.30)
    shapes = [dot(u, v + 0.02 * s, 1.12 * s, mix(body, INK, 0.72), 18, 0.10)]
    for g in SIDES:
        shapes.append((at([(g * 0.58, 0), (g * 0.90, 0), (g * 0.94, 0.05), (g * 0.94, 0.40), (g * 0.54, 0.40), (g * 0.54, 0.05)]), INK))
        shapes.append((at([(g * 0.70, 0.90), (g * 0.98, 0.94), (g * 0.98, 1.06), (g * 0.74, 1.04)]), dark))  # Spiegel
    shapes += [(at([(-0.74, 0.84), (0.74, 0.84), (0.54, 1.32), (0.42, 1.38), (-0.42, 1.38), (-0.54, 1.32)]), dark),
               (at([(-0.62, 0.88), (0.62, 0.88), (0.45, 1.28), (-0.45, 1.28)]), rgb(150, 206, 226)),
               (at([(-0.30, 0.88), (-0.08, 0.88), (0.10, 1.28), (-0.06, 1.28)]), rgb(226, 246, 252)),
               (at([(-0.96, 0.22), (0.96, 0.22), (1.03, 0.34), (1.03, 0.66), (0.88, 0.86), (0.62, 0.92), (-0.62, 0.92), (-0.88, 0.86), (-1.03, 0.66), (-1.03, 0.34)]), body),
               (at([(-0.44, 0.91), (0.44, 0.91), (0.30, 0.70), (-0.30, 0.70)]), light),
               (at([(-1.0, 0.20), (1.0, 0.20), (1.04, 0.25), (1.0, 0.31), (-1.0, 0.31), (-1.04, 0.25)]), CHROME)]
    smile = [(0.34 * q, 0.43 + 0.13 * q * q) for q in (-1, -0.6, -0.2, 0.2, 0.6, 1)]
    for (xa, ya), (xb, yb) in zip(smile, smile[1:]):
        shapes.append((at([(xa, ya - 0.032), (xb, yb - 0.032), (xb, yb + 0.032), (xa, ya + 0.032)]), INK))
    for g in SIDES:
        shapes += [ring(g * 0.64, 0.62, 0.25, GOLD), ring(g * 0.64, 0.62, 0.205, WHITE), ring(g * 0.64 + look, 0.60, 0.115, INK, 12), ring(g * 0.64 + look - 0.04, 0.65, 0.040, WHITE, 8)]
        if blush:
            shapes.append(ring(g * 0.42, 0.40, 0.055, blush, 8))
    return shapes


def side_car(u, v, s, body):
    """Langer Sportwagen von der Seite, Front nach rechts, 2.3 s lang, Reifen stehen auf v."""
    at = lambda points: [(u + x * s, v + y * s) for x, y in points]
    ring = lambda x, y, r, tone, n=16: dot(u + x * s, v + y * s, r * s, tone, n)
    light, dark = mix(body, WHITE, 0.45), mix(body, INK, 0.30)
    shapes = [dot(u, v + 0.02 * s, 1.20 * s, mix(body, INK, 0.72), 18, 0.07),
              (at([(-0.80, 0.52), (0.44, 0.52), (0.10, 0.90), (-0.06, 0.94), (-0.40, 0.94), (-0.56, 0.88)]), dark),
              (at([(-0.62, 0.55), (-0.20, 0.55), (-0.20, 0.87), (-0.40, 0.87), (-0.50, 0.83)]), rgb(206, 238, 250)),
              (at([(-0.14, 0.55), (0.32, 0.55), (0.06, 0.84), (-0.05, 0.87), (-0.14, 0.87)]), rgb(206, 238, 250)),
              (at([(-1.12, 0.20), (1.12, 0.20), (1.16, 0.30), (1.10, 0.44), (0.72, 0.56), (-1.06, 0.60), (-1.16, 0.46)]), body),
              (at([(-1.04, 0.50), (0.74, 0.47), (0.66, 0.52), (-1.02, 0.56)]), light),
              (at([(-1.16, 0.18), (1.16, 0.18), (1.16, 0.245), (-1.16, 0.245)]), CHROME),
              (at([(-1.24, 0.62), (-0.86, 0.62), (-0.90, 0.68), (-1.24, 0.72)]), dark),
              ring(0.96, 0.43, 0.115, WHITE, 12), ring(1.00, 0.43, 0.055, INK, 10),
              (at([(0.80, 0.27), (1.08, 0.31), (1.06, 0.35), (0.80, 0.31)]), INK)]
    for x in (-0.66, 0.60):
        shapes += [ring(x, 0.22, 0.235, INK), ring(x, 0.22, 0.140, CHROME, 12), ring(x, 0.22, 0.050, GOLD, 8)]
    return shapes


def spark(u, v, r, tone, slim=0.24):
    """Funkelstern mit vier Zacken."""
    k = r * slim
    return [([(u, v - r), (u + k, v), (u, v + r), (u - k, v)], tone), ([(u - r, v), (u, v - k), (u + r, v), (u, v + k)], tone)]


def star2(u, v, r, tone):
    tip = lambda k, e: (u + r * e * math.sin(PI * k / 5), v + r * e * math.cos(PI * k / 5))
    return [([(u, v), tip(k - 1, 0.42), tip(k, 1), tip(k + 1, 0.42)], tone) for k in range(0, 10, 2)]


def heart2(u, v, r, tone):
    return [dot(u - 0.46 * r, v + 0.30 * r, 0.54 * r, tone, 16), dot(u + 0.46 * r, v + 0.30 * r, 0.54 * r, tone, 16), ([(u - 0.90 * r, v), (u, v - 0.95 * r), (u + 0.90 * r, v), (u, v + 0.42 * r)], tone)]


def crown2(u, v, r, tone, gem):
    shapes = [([(u + (x - 0.34) * r, v), (u + (x + 0.34) * r, v), (u + x * 1.35 * r, v + h * r)], tone) for x, h in ((-0.62, 0.95), (0, 1.15), (0.62, 0.95))]
    shapes.append(box2(u - 0.98 * r, v - 0.24 * r, u + 0.98 * r, v + 0.12 * r, tone))
    for x, h in ((-0.84, 0.97), (0, 1.17), (0.84, 0.97)):
        shapes.append(dot(u + x * r, v + h * r, 0.12 * r, gem, 8))
    return shapes + [dot(u + x * r, v - 0.06 * r, 0.085 * r, gem, 8) for x in (-0.55, 0, 0.55)]


def rays2(u, v, count, tone, turn=0.0):
    return [([(u, v), (u + 4 * math.cos(a), v + 4 * math.sin(a)), (u + 4 * math.cos(a + PI / count), v + 4 * math.sin(a + PI / count))], tone) for a in (turn + TAU * k / count for k in range(count))]


def photo_still():
    """Standbild: Filmstar im Abendlicht, rote Bahn, Strahlen."""
    shapes = [box2(-2, 0, 2, 1.0, rgb(128, 60, 104)), box2(-2, 0.9, 2, 2.6, fade(rgb(255, 186, 96), rgb(236, 98, 116), 0.9, 2.3))]
    shapes += rays2(0, 1.25, 11, rgb(255, 214, 140), 0.14) + [dot(0, 1.25, 0.62, rgb(255, 236, 176), 24)]
    shapes += [box2(-2, 0, 2, 0.86, rgb(112, 58, 110)), ([(-0.95, 0.4), (0.95, 0.4), (0.62, 0.86), (-0.62, 0.86)], CARPET)]
    shapes += face_car(0, 0.66, 0.74, rgb(36, 150, 156), 0.03)
    for u, v, r in ((-0.86, 2.00, 0.15), (0.88, 1.94, 0.12), (-0.94, 1.48, 0.08), (0.62, 2.14, 0.07)):
        shapes += spark(u, v, r, WHITE)
    return shapes


def photo_crown():
    """Foto A: stolzer Goldwagen mit Krone und Sternen vor violettem Vorhang."""
    shapes = [box2(-2, 0, 2, 2.6, fade(rgb(70, 36, 104), rgb(128, 66, 168), 0.5, 2.2))]
    for k in range(7):  # Falten
        u = -1.12 + 0.34 * k
        shapes.append(([(u, 0.4), (u + 0.13, 0.4), (u + 0.17, 2.4), (u + 0.04, 2.4)], fade(rgb(56, 28, 88), rgb(104, 50, 144), 0.5, 2.2)))
    shapes += [dot(0, 1.25, 0.95, rgb(168, 104, 206), 24), box2(-2, 0, 2, 0.80, rgb(150, 24, 48)), box2(-2, 0.78, 2, 0.83, GOLD)]
    shapes += face_car(0, 0.62, 0.70, rgb(246, 186, 58), 0.0) + crown2(0, 1.68, 0.30, rgb(255, 226, 92), CARPET)
    for u, v, r in ((-0.80, 1.86, 0.19), (0.80, 1.86, 0.19), (-0.92, 1.38, 0.11), (0.92, 1.38, 0.11), (-0.46, 2.10, 0.09), (0.46, 2.10, 0.09)):
        shapes += star2(u, v, r, rgb(255, 240, 150))
    return shapes


def photo_clean():
    """Foto B: blitzsauberer Wagen vor der Stadt, Schaumblasen."""
    shapes = [box2(-2, 0, 2, 2.6, fade(rgb(206, 240, 248), rgb(70, 160, 220), 0.9, 2.3)), dot(0.74, 1.94, 0.17, rgb(255, 240, 150), 16)]
    for u, v, r in ((-0.72, 2.04, 0.11), (-0.58, 2.08, 0.14), (-0.42, 2.03, 0.10)):
        shapes.append(dot(u, v, r, WHITE, 12))
    for k, (u, w, top) in enumerate(((-1.00, 0.26, 1.66), (-0.72, 0.22, 1.92), (-0.45, 0.24, 1.55), (-0.16, 0.20, 1.80), (0.14, 0.28, 2.02), (0.46, 0.22, 1.62), (0.74, 0.26, 1.58), (1.02, 0.22, 1.74))):
        tone = (rgb(96, 128, 176), rgb(128, 110, 176), rgb(84, 148, 170))[k % 3]
        shapes += [box2(u - w / 2, 0.8, u + w / 2, top, tone), ([(u - w / 4, top), (u + w / 4, top), (u, top + 0.13)], GOLD)]
        for q in range(3):
            shapes.append(box2(u - 0.07, 1.20 + 0.14 * q, u + 0.07, 1.26 + 0.14 * q, rgb(255, 236, 150)))
    shapes += [box2(-2, 0, 2, 0.98, rgb(206, 190, 176)), box2(-2, 0, 2, 0.86, rgb(74, 72, 92))]
    shapes += [box2(-1.0 + 0.55 * k, 0.60, -0.70 + 0.55 * k, 0.635, rgb(244, 236, 214)) for k in range(4)]
    shapes += side_car(0, 0.70, 0.80, rgb(226, 42, 54))
    for u, v, r in ((-0.52, 1.56, 0.15), (0.66, 1.30, 0.13), (0.98, 1.10, 0.09), (-0.94, 1.36, 0.10)):
        shapes += spark(u, v, r, WHITE)
    for u, v, r in ((-0.98, 0.74, 0.085), (-0.86, 0.66, 0.06), (0.94, 0.70, 0.08), (1.04, 0.80, 0.05)):
        shapes += [dot(u, v, r, rgb(178, 230, 246), 12), dot(u - 0.25 * r, v + 0.25 * r, 0.45 * r, WHITE, 8)]
    return shapes


def photo_heart():
    """Foto C: zwei verliebte Wagen unter einem grossen Herz."""
    shapes = [box2(-2, 0, 2, 2.6, fade(rgb(255, 206, 196), rgb(244, 120, 164), 0.6, 2.3))]
    shapes += heart2(0, 1.72, 0.50, rgb(255, 226, 226)) + heart2(0, 1.73, 0.40, rgb(224, 34, 66))
    shapes += [box2(-2, 0, 2, 0.84, rgb(178, 74, 128))]
    shapes += face_car(-0.54, 0.64, 0.50, rgb(64, 168, 150), 0.06, rgb(250, 150, 160)) + face_car(0.54, 0.64, 0.50, rgb(250, 236, 214), -0.06, rgb(250, 150, 160))
    for u, v, r in ((-0.86, 1.86, 0.13), (0.86, 1.86, 0.13), (-0.72, 1.52, 0.08), (0.74, 1.54, 0.08)):
        shapes += heart2(u, v, r, rgb(224, 34, 66))
    return shapes


def photo_hang(m, shapes, off):
    """Haengt ein Foto mit weissem Rand vorne und hinten in den Rahmen, auf beiden Seiten richtig herum."""
    parts = paint(shapes, PHOTO_BOX, (0.10, PEARL))
    for way in (1, -1):
        hang(m, parts, lambda u, v: (-way * u, v, PHOTO_Z + way * off))


def photo_shots():
    """Wechselfotos photoShotA bis C, Ursprung wie photo_spot (Boden unter dem Rahmen), decken das Standbild auf beiden Seiten ganz ab."""
    for name, shapes in (("photoShotA", photo_crown()), ("photoShotB", photo_clean()), ("photoShotC", photo_heart())):
        photo_hang(Plain(name, 0.0), shapes, SHOT_AT)


def photo_spot(m, seed):
    """Goldener Bilderrahmen mit Standbild auf beiden Seiten, davor eine Kamera auf dem Stativ. Front +z."""
    for a, b, c, d in ((-1.35, 1.35, 0.30, 0.48), (-1.35, 1.35, 2.32, 2.50), (-1.35, -1.17, 0.48, 2.32), (1.17, 1.35, 0.48, 2.32)):
        m.block(((a + b) / 2, (c + d) / 2, PHOTO_Z), (b - a, d - c, 0.25), GOLD, HOT if c > 2 else GOLD, floor=True)
    m.block((0, 1.40, PHOTO_Z), (2.40, 1.90, 0.03), DEEPGOLD, floor=True)
    photo_hang(m, photo_still(), STILL_AT)
    for x, y in ((-1.26, 0.39), (1.26, 0.39), (-1.26, 2.41), (1.26, 2.41)):
        m.ball((x, y, PHOTO_Z), (0.17, 0.17, 0.17), DEEPGOLD, 8, 6)
    city_emblem(m, (0, 2.74, -0.42), (1, 0, 0), (0, 1, 0), 0.24, 2, GOLD)
    for s in SIDES:
        m.block((s * 0.95, 0.15, -0.45), (0.20, 0.30, 0.44), MARBLE)
    for k in range(3):
        a = TAU * k / 3 + 0.5
        m.tube([(1.5, 1.20, 0.55), (1.5 + 0.30 * math.cos(a), 0, 0.55 + 0.26 * math.sin(a))], 0.022, CHROME, 5)
    m.block((1.5, 1.34, 0.55), (0.34, 0.24, 0.20), COAL, WINE)  # steht neben dem Bild, sonst verdeckt sie es von der Allee aus
    m.lathe((1.46, 1.34, 0.45), (-0.45, 0, -1), [(0, 0.09, CHROME), (0.10, 0.09, GOLD), (0.14, 0.08, INK), (0.10, 0, GLOW)], 12)
    m.block((1.62, 1.50, 0.52), (0.10, 0.08, 0.08), HOT)


def mirror(m, seed):
    """Drehspiegel fuer eitle Wagen: Goldring, Glas mit Glanzstreifen, Lampenkranz."""
    m.turned((0, 0, 0), [(0, 0.46, MARBLE), (0.12, 0.44, GOLD), (0.20, 0.16, GOLD), (0.60, 0.07, GOLD), (0.66, 0.12, GOLD)], 12)
    c, n = Vector((0, 1.58, 0)), 22
    for way in SIDES:
        ring = lambda k, r, e: c + Vector((way * r * 0.82 * math.cos(TAU * k / n), r * math.sin(TAU * k / n), way * e))
        for k in range(n):
            m.face([ring(k, 0.94, 0), ring(k + 1, 0.94, 0), ring(k + 1, 0.80, 0.07), ring(k, 0.80, 0.07)], GOLD)
            y = lambda q: 0.5 + 0.5 * math.sin(TAU * q / n + 0.7)
            glass = lambda q: mix(rgb(112, 160, 186), rgb(232, 246, 250), y(q))
            m.face([ring(k, 0.80, 0.045), ring(k + 1, 0.80, 0.045), c + Vector((0, 0, way * 0.045))], [glass(k), glass(k + 1), rgb(176, 210, 222)])
            if k % 2 == 0 and way > 0:
                m.ball(ring(k, 0.93, 0.03), 0.050, HOT, 6, 4)
    city_emblem(m, (0, 2.70, 0.02), (1, 0, 0), (0, 1, 0), 0.20, 2, GOLD)


def vending(m, seed):
    """Automat fuer Edeloel: beleuchtete Reihen bunter Kannen."""
    m.prism(rect(0, 0, 0.62, 0.42), rect(0, 0, 0.62, 0.42), 0, 0.12, GOLD, GOLD)
    m.prism(rect(0, 0, 0.56, 0.38), rect(0, 0, 0.56, 0.38), 0.12, 2.02, (WINE, OCEAN)[seed % 2], mix((WINE, OCEAN)[seed % 2], WHITE, 0.18), GOLD)
    m.prism(rect(0, 0, 0.60, 0.42), rect(0, 0, 0.50, 0.32), 2.02, 2.20, GOLD, HOT, GOLD)
    frame_xy(m, -0.12, 1.24, 0.80, 1.36, 0.41, GOLD, AMBER, 0.05)
    for i in range(3):
        m.block((-0.12, 0.70 + 0.42 * i, 0.465), (0.70, 0.03, 0.06), CHROME, floor=True)
        for k in range(4):
            tone = (TEAL, MUSTARD, PINK, CARPET, JADE)[(i * 2 + k + seed) % 5]
            m.turned((-0.38 + 0.175 * k, 0.715 + 0.42 * i, 0.475), [(0, 0.055, tone), (0.19, 0.055, tone), (0.24, 0.022, GOLD), (0.29, 0.022, GOLD), (0.29, 0, GOLD)], 6)
    frame_xy(m, 0.42, 1.44, 0.16, 0.26, 0.41, GOLD, GLOW, 0.02)
    for k in range(4):
        disc_xy(m, (0.42, 1.18 - 0.09 * k, 0.415), 0.030, (HOT, PINK, GLOW, PEARL)[k], 8)
    frame_xy(m, -0.12, 0.32, 0.70, 0.24, 0.41, CHROME, INK, 0.04)


LAYERS = ((planter, bollards, charge_post, bin_), (ad_column, map_board, ticker, guard_booth, flags), (kiosk, statue, photo_spot, vending, mirror))


def street_life():
    """Verteilt das Mobiliar auf die Luecken zwischen Laternen (9 + 10 k) und Baeumen (14 + 10 k), frei von Pfeilern und Aufzug."""
    lots = [[], [], []]
    turn_count = [0, 0, 0]
    for s in SIDES:
        n = 0 if s < 0 else 2
        for k in range(31):
            z = 11.5 + 5 * k
            if min(abs(z - 26 - 17.5 * j) for j in range(9)) < 1.75 or s > 0 and abs(z - 124.6) < 6:
                continue
            lots[n % 3].append((s, z))
            n += 1
    for layer, spots in enumerate(lots):
        sides = {s: Plain("cityDetail%d%s" % (layer, "L" if s < 0 else "R"), 0.03) for s in SIDES}
        for s, z in spots:
            kinds, m = LAYERS[layer], sides[s]
            make, seed, first = kinds[turn_count[layer] % len(kinds)], turn_count[layer] + 3 * layer, len(m.faces)
            turn_count[layer] += 1
            if GAP[0] < z < GAP[1]:  # erst nach dem Verteilen, damit alle uebrigen Plaetze und die Fotostaende bleiben
                continue
            make(m, seed)
            x = s * (CORRIDOR + (1.0 if make in (planter, bollards, charge_post, bin_) else 1.6))
            put(m, first, x, z, -s * PI / 2)
            for points, _ in m.faces[first:]:
                for p in points:
                    p.y += FLOOR_Y
            print("%s %-12s x %6.2f z %6.1f" % (m.name, make.__name__, x, z))


# ================================================================ 29 Luftverkehr

def skids(car, x, z0, z1, tone):
    for s in SIDES:
        car.tube([(s * x, 0.05, z0), (s * x, 0.05, z1 - 0.35), (s * x, 0.12, z1), (s * x, 0.30, z1 + 0.20)], 0.050, tone, 8)
        for z in (-0.65, 0.65):
            car.tube([(s * 0.48, 0.66, z), (s * (x - 0.02), 0.10, z)], 0.040, tone, 7)


def police_heli():
    """Polizeihubschrauber, Blick +z, Kufen auf y = 0, 6.3 m lang. Augen POLICE_EYE, Rotor HUB, Heck TAIL, Scheinwerfer SPOT_AT."""
    car = Car("policeHeli")
    car.grain = 0.12
    navy, white, blue = rgb(34, 50, 104), rgb(240, 242, 246), rgb(40, 110, 255)
    def paint(z, h, side, y):
        if z > 0.25 and h > 0.52 and not (abs(side) < 0.05 and h < 0.9):
            return pane(h)
        if -0.95 < z < 0.08 and 0.56 < h < 0.86 and abs(side) > 0.75 and not -0.48 < z < -0.40:
            return pane(h)
        return GOLD if 0.40 < h < 0.46 else white if h >= 0.46 else navy
    car.hull([(-1.80, 1.22, 1.62, 0.18, 0.16), (-1.20, 0.78, 2.02, 0.56, 0.48), (-0.2, 0.56, 2.22, 0.82, 0.70), (0.7, 0.56, 2.12, 0.79, 0.64), (1.25, 0.68, 1.80, 0.64, 0.50), (1.60, 0.84, 1.46, 0.44, 0.38)], paint, 30, 0.70, 0.20)
    # Heck: schlanker Ausleger, Seitenleitwerk, Fassung des Heckrotors
    car.tube([(0, 1.45, -1.60), (0, 1.60, -2.6), (0, 1.86, -4.00)], [0.22, 0.14, 0.09], navy, 10)
    car.tube([(0, 1.53, -2.2), (0, 1.565, -2.40)], [0.175, 0.168], GOLD, 12)
    car.sheet([(0, 1.80, -3.62), (0, 2.62, -4.22), (0, 2.66, -4.52), (0, 1.92, -4.30), (0, 1.34, -4.42), (0, 1.36, -4.18)], white, 0.06, 0)
    car.bar(tuple(TAIL - Vector((0.16, 0, 0))), tuple(TAIL), 0.045, CHROME, 8)
    for s in SIDES:
        car.loft([((s * 0.05, 1.70, -3.10), 0.20, 0.030, navy), ((s * 0.74, 1.72, -3.22), 0.12, 0.020, GOLD)], 8)
        car.handle(s * 0.83, 1.18, -0.44)
        # Stern auf der Tuer, Signalleuchten auf dem Dach
        for k, (r, tone) in enumerate(((0.225, GOLD), (0.185, navy))):
            car.lathe((s * (0.815 + 0.012 * k), 0.92, -0.42), (s, 0.06, 0), [(0, r, tone), (0.012, r * 0.96, tone), (0.012, 0, tone)], 18)
        city_emblem(car, (s * 0.850, 0.92, -0.42), (0, 0, -s), (0.04 * s, 1, 0), 0.155, 1, GOLD)
        car.lathe((s * 0.34, 2.10, 0.28), (s * 0.12, 1, 0.10), [(0, 0.12, CHROME), (0.03, 0.12, blue), (0.12, 0.10, blue), (0.17, 0, rgb(130, 180, 255))], 12)
        car.lathe((s * 0.33, 1.02, -1.10), (s * 0.25, -0.12, -1), [(-0.25, 0.10, CHROME), (0.42, 0.09, CHROME), (0.43, 0.07, COAL), (0.30, 0, COAL)], 12)
    car.torus((0, 2.12, 0.30), (0, 1, 0.15), 0.12, 0.03, GOLD, 14, 6)
    skids(car, 0.86, -1.35, 1.55, COAL)
    # Triebwerksbuckel und Mast
    car.loft([((0, 2.12, 0.42), 0.22, 0.10, white), ((0, 2.26, -0.10), 0.36, 0.20, navy), ((0, 2.20, -0.80), 0.28, 0.17, navy), ((0, 2.02, -1.35), 0.12, 0.08, navy)], 14)
    for s in SIDES:
        car.lathe((s * 0.25, 2.25, -0.78), (s * 0.35, 0.10, -1), [(0, 0.10, CHROME), (0.20, 0.10, CHROME), (0.21, 0.075, COAL), (0.08, 0, COAL)], 12)
    car.tube([(0, 2.30, -0.10), (0, 2.66, -0.10)], [0.12, 0.055], CHROME, 10)
    # Halterung des Scheinwerfers unter dem Bug
    car.tube([tuple(SPOT_AT + Vector((0, 0.24, -0.20))), tuple(SPOT_AT + Vector((0, 0.05, 0)))], [0.09, 0.07], CHROME, 9)
    car.lamp(tuple(POLICE_EYE - Vector((0, 0, 0.07))), 0.19, navy)
    car.smile(0.80, 1.63, 0.18, -0.01, INK)


def police_light():
    """Suchscheinwerfer, Ursprung im Gelenk (SPOT_AT), strahlt nach +z. Glas bei z = 0.27, dort beginnt der Lichtkegel."""
    car = Car("policeLight")
    car.grain = 0.035
    car.ball((0, 0, 0), 0.075, CHROME, 12, 8)
    for s in SIDES:
        car.tube([(0, 0, 0), (s * 0.20, -0.02, 0.0), (s * 0.215, -0.10, 0.06)], 0.022, CHROME, 7)
    car.lathe((0, -0.11, 0.05), (0, 0, 1), [(-0.17, 0, COAL), (-0.16, 0.08, COAL), (-0.08, 0.145, COAL), (0.10, 0.185, rgb(60, 58, 70)), (0.17, 0.205, GOLD), (0.22, 0.205, GOLD), (0.215, 0.175, HOT), (0.20, 0.09, WHITE), (0.195, 0, HOT)], 24)
    for k in range(5):
        car.torus((0, -0.11, -0.03 + 0.025 * k), (0, 0, 1), 0.155 + 0.006 * k, 0.007, STEEL, 20, 5)


def heli_tail():
    """Heckrotor fuer beide Hubschrauber, Radius 0.52, Ursprung in der Nabe (TAIL), dreht um x."""
    rotor = Plain("heliTail", 0.02)
    rotor.lathe((-0.03, 0, 0), (1, 0, 0), [(0, 0, CHROME), (0, 0.055, CHROME), (0.06, 0.055, CHROME), (0.09, 0.03, GOLD), (0.10, 0, GOLD)], 10)
    for k in range(3):
        a = TAU * k / 3
        e, u = Vector((0, math.cos(a), math.sin(a))), Vector((0, -math.sin(a), math.cos(a)))
        for r0, r1, tone in ((0.05, 0.42, COAL), (0.42, 0.52, GOLD)):
            for x in (0.0, 0.014):
                rotor.face([e * r0 - u * 0.045 + Vector((x, 0, 0)), e * r0 + u * 0.045 + Vector((x + 0.02, 0, 0)), e * r1 + u * 0.055 + Vector((x + 0.02, 0, 0)), e * r1 - u * 0.055 + Vector((x, 0, 0))], tone)


def news_heli():
    """Nachrichtenhubschrauber: eckiger, laenger, rot und weiss mit Sendeschuessel, Doppelleitwerk und Bildschirm an der Seite.

    Blick +z, Kufen auf y = 0. Augen NEWS_EYE, Rotor HUB, Heck TAIL, Kamera NEWS_AT."""
    car = Car("newsHeli")
    car.grain = 0.12
    red, white, dark = rgb(224, 48, 52), rgb(250, 246, 236), rgb(60, 28, 44)
    def paint(z, h, side, y):
        if z > 0.55 and h > 0.50 and not (abs(side) < 0.05 and h < 0.9):
            return pane(h)
        if z > 0.55:
            return red
        slash = h + 0.42 * (z + 0.6)
        return red if slash < 0.52 else MUSTARD if slash < 0.62 else white
    car.hull([(-1.95, 0.98, 1.72, 0.30, 0.26), (-1.45, 0.66, 2.10, 0.70, 0.60), (-0.4, 0.56, 2.22, 0.86, 0.78), (0.7, 0.56, 2.16, 0.86, 0.74), (1.35, 0.66, 1.84, 0.72, 0.58), (1.76, 0.82, 1.44, 0.50, 0.44)], paint, 30, 0.50, 0.20)
    car.tube([(0, 1.45, -1.80), (0, 1.62, -2.8), (0, 1.86, -4.00)], [0.26, 0.17, 0.10], red, 10)
    for z, tone in ((-2.35, white), (-2.95, white)):
        car.tube([(0, 1.545 + (-2.35 - z) * 0.17, z), (0, 1.58 + (-2.35 - z) * 0.17, z - 0.22)], [0.225 + (z + 2.35) * 0.09, 0.205 + (z + 2.35) * 0.09], tone, 12)
    car.sheet([(0, 1.82, -3.70), (0, 2.42, -4.18), (0, 2.42, -4.44), (0, 1.80, -4.28)], white, 0.06, 0)
    car.bar(tuple(TAIL - Vector((0.16, 0, 0))), tuple(TAIL), 0.045, CHROME, 8)
    car.loft([((-0.95, 1.74, -3.32), 0.17, 0.028, red), ((0, 1.72, -3.24), 0.22, 0.040, white), ((0.95, 1.74, -3.32), 0.17, 0.028, red)], 10)
    for s in SIDES:
        car.sheet([(s * 0.95, 1.38, -3.38), (s * 0.95, 2.20, -3.46), (s * 0.95, 2.16, -3.72), (s * 0.95, 1.46, -3.66)], red, 0.045, 0)
        # Bildschirm auf der Flanke: Rahmen, Bild mit Abspielzeichen
        x = s * 0.862
        box_ = lambda e, y0, y1, z0, z1, tone: car.sheet([(x + s * e, y0, z0), (x + s * e, y1, z0), (x + s * e, y1, z1), (x + s * e, y0, z1)], tone, 0.012, 0)
        box_(0.012, 0.98, 1.72, -1.16, 0.10, dark)
        box_(0.026, 1.04, 1.66, -1.10, 0.04, rgb(66, 160, 214))
        car.sheet([(x + s * 0.042, 1.14, -0.70), (x + s * 0.042, 1.56, -0.70), (x + s * 0.042, 1.35, -0.32)], WHITE, 0.010, 0)
        car.ball((x + s * 0.04, 1.56, -1.00), (0.02, 0.045, 0.045), CARPET, 8, 6)
        car.handle(s * 0.88, 1.10, 0.34)
    skids(car, 0.90, -1.45, 1.60, CHROME)
    car.loft([((0, 2.14, 0.40), 0.24, 0.10, white), ((0, 2.28, -0.10), 0.38, 0.20, red), ((0, 2.20, -0.75), 0.30, 0.17, red), ((0, 2.10, -1.10), 0.14, 0.08, red)], 14)
    car.tube([(0, 2.32, -0.10), (0, 2.66, -0.10)], [0.12, 0.055], CHROME, 10)
    # Sendeschuessel hinten auf dem Dach, Funkwellen als Boegen
    car.tube([(0, 2.02, -1.45), (0, 2.24, -1.50)], 0.05, CHROME, 8)
    car.lathe((0, 2.30, -1.55), (0, 0.75, -0.65), [(-0.06, 0.05, CHROME), (-0.02, 0.16, white), (0.06, 0.29, white), (0.11, 0.35, red), (0.105, 0.33, CHROME), (0.04, 0.20, CHROME), (0.01, 0.0, CHROME)], 20)
    aim = Vector((0, 0.75, -0.65)).normalized()
    car.tube([Vector((0, 2.30, -1.55)), Vector((0, 2.30, -1.55)) + aim * 0.24], 0.014, GOLD, 6)
    car.ball(Vector((0, 2.30, -1.55)) + aim * 0.26, 0.04, HOT, 8, 6)
    car.tube([tuple(NEWS_AT + Vector((0, 0.24, -0.24))), tuple(NEWS_AT + Vector((0, 0.05, 0)))], [0.10, 0.08], CHROME, 9)
    car.lamp(tuple(NEWS_EYE - Vector((0, 0, 0.07))), 0.19, red)
    car.smile(0.78, 1.79, 0.22, 0.07, INK)


def news_camera():
    """Kamerakugel, Ursprung im Gelenk (NEWS_AT), Objektiv nach +z. Rotes Aufnahmelicht bei (0.11, 0.06, 0.14)."""
    car = Car("newsCamera")
    car.grain = 0.035
    car.ball((0, 0, 0), 0.08, CHROME, 12, 8)
    for s in SIDES:
        car.tube([(0, 0, 0), (s * 0.20, -0.02, 0), (s * 0.235, -0.13, 0)], 0.026, CHROME, 7)
    car.ball((0, -0.14, 0), 0.205, rgb(240, 240, 244), 20, 14)
    car.torus((0, -0.14, 0), (1, 0, 0), 0.207, 0.014, CARPET, 24, 6)
    car.lathe((0, -0.14, 0.12), (0, 0, 1), [(0, 0.13, COAL), (0.10, 0.125, COAL), (0.12, 0.135, GOLD), (0.20, 0.135, COAL), (0.23, 0.125, COAL), (0.20, 0.100, INK), (0.16, 0.055, rgb(60, 110, 170)), (0.17, 0, GLOW)], 22)
    car.box((0.11, 0.045, 0.10), (0.06, 0.05, 0.08), COAL)
    car.ball((0.11, 0.055, 0.145), 0.022, rgb(255, 40, 40), 8, 6)


def zep_radius(t):
    """Radius der Huelle bei t = -1 (Heck) bis 1 (Bug)."""
    return ZEP_FAT * max(0.0, 1 - abs(t) ** (2.6 if t > 0 else 2.1)) ** (0.56 if t > 0 else 0.72)


def zeppelin():
    """Luftschiff, 19.2 m lang, Ursprung in der Mitte der Huelle, Blick +z. Augen ZEP_EYE (Groesse 2.6), Propeller zepProp auf ZEP_PROP
    (beide Seiten), Werbetafeln zepAdA bis C haben denselben Ursprung und werden immer genau eine davon zugleich gezeichnet."""
    ship, n = Plain("zeppelin", 0.012), 28
    rows = [-1, -0.985, -0.94, -0.87, -0.78, -0.66, -0.52, -0.36, -0.18, 0, 0.18, 0.36, 0.52, 0.66, 0.78, 0.87, 0.94, 0.985, 1]
    red, gold = rgb(150, 30, 58), GOLD
    at = lambda t, k, grow_=0.0: Vector(((zep_radius(t) + grow_) * math.sin(TAU * k / n), (zep_radius(t) + grow_) * math.cos(TAU * k / n), ZEP_LONG * t))
    for t0, t1 in zip(rows, rows[1:]):
        mid = (t0 + t1) / 2
        for k in range(n):
            low = math.cos(TAU * (k + 0.5) / n)
            tone = red if mid > 0.90 or mid < -0.90 else gold if mid > 0.85 or mid < -0.85 else red if low < -0.72 else gold if low < -0.60 else mix(PEARL, WHITE, 0.4) if k // 2 % 2 else PEARL
            quad = [at(t0, k), at(t0, k + 1), at(t1, k + 1), at(t1, k)]
            shade = lambda p: mix(tone, PLUM, 0.22 * max(0, -p.y / ZEP_FAT))
            ship.face(quad, [shade(p) for p in quad])
    for t in (-0.66, -0.36, 0.0, 0.36, 0.66):  # Spanten
        for k in range(n):
            quad = [at(t - 0.006, k, 0.035), at(t - 0.006, k + 1, 0.035), at(t + 0.006, k + 1, 0.035), at(t + 0.006, k, 0.035)]
            ship.face(quad, GOLD)
    ship.lathe((0, 0, ZEP_LONG - 0.15), (0, 0, 1), [(0, 0.42, GOLD), (0.22, 0.30, GOLD), (0.30, 0.12, HOT), (0.42, 0, HOT)], 14)
    # Leitwerk als Kreuz mit Goldkante
    for k in range(4):
        a = PI / 4 + PI / 2 * k
        e, w = Vector((math.cos(a), math.sin(a), 0)), Vector((-math.sin(a), math.cos(a), 0)) * 0.09
        r = lambda t: zep_radius(t) - 0.15
        line = [(r(-0.58), -0.58), (2.9, -0.80), (3.05, -0.93), (2.55, -1.02), (r(-0.93), -0.93)]
        for s in SIDES:
            ship.face([e * q + w * s * (1 if i in (0, 4) else 0.35) + Vector((0, 0, ZEP_LONG * t)) for i, (q, t) in enumerate(line)], red)
        for (qa, ta), (qb, tb) in zip(line, line[1:]):
            p, q = e * qa + Vector((0, 0, ZEP_LONG * ta)), e * qb + Vector((0, 0, ZEP_LONG * tb))
            ship.face([p + w * 0.6, p - w * 0.6, q - w * 0.6, q + w * 0.6], GOLD)
            ship.tube([p, q], 0.055, GOLD, 5)
        city_emblem(ship, e * 2.25 + Vector((0, 0, ZEP_LONG * -0.86)) + w * 1.1, (0, 0, 1), tuple(e), 0.42, 1, GOLD)
        city_emblem(ship, e * 2.25 + Vector((0, 0, ZEP_LONG * -0.86)) - w * 1.1, (0, 0, 1), tuple(e), 0.42, 1, GOLD)
        ship.ball(e * 3.02 + Vector((0, 0, ZEP_LONG * -0.93)), 0.10, HOT, 7, 5)
    # Gondel mit Fensterband, Laternen und Reling
    gondola = [(-3.0, 0.35), (-2.5, 0.72), (1.9, 0.78), (2.7, 0.55), (3.05, 0.12)]
    ring = [(w, z) for z, w in gondola] + [(-w, z) for z, w in reversed(gondola)]
    y0 = -4.05
    under = [(x * 0.62, z * 0.86) for x, z in ring]
    ship.prism(under, ring, y0, y0 + 0.42, DEEPGOLD, red)
    ship.face([(x, y0, z) for x, z in under], DEEPGOLD)
    ship.prism(grow(ring, 0.03), grow(ring, 0.03), y0 + 0.42, y0 + 0.50, GOLD, GOLD)
    ship.prism(ring, ring, y0 + 0.50, y0 + 1.05, AMBER, HOT)
    for k in range(len(ring)):
        (xa, za), (xb, zb) = ring[k], ring[(k + 1) % len(ring)]
        parts = max(1, round(math.dist(ring[k], ring[(k + 1) % len(ring)]) / 0.62))
        for q in range(parts):
            ship.block((xa + (xb - xa) * q / parts, y0 + 0.78, za + (zb - za) * q / parts), (0.07, 0.56, 0.07), GOLD)
    ship.prism(grow(ring, 0.08), grow(ring, 0.08), y0 + 1.05, y0 + 1.16, GOLD, GOLD)
    ship.prism(ring, [(x * 0.8, z * 1.05) for x, z in ring], y0 + 1.16, y0 + 1.75, red, red)
    # Motorgondeln an Auslegern, die Propeller sitzen hinten
    for s in SIDES:
        c = Vector((s * ZEP_PROP.x, ZEP_PROP.y, ZEP_PROP.z))
        ship.tube([(s * 1.55, -2.30, -0.7), (s * 2.55, -2.55, -0.8)], 0.10, GOLD, 6)
        ship.tube([(s * 1.45, -2.45, 0.1), (s * 2.55, -2.55, -0.3)], 0.07, GOLD, 6)
        ship.lathe(c, (0, 0, 1), [(0.02, 0.10, CHROME), (0.10, 0.22, GOLD), (0.45, 0.40, red), (1.15, 0.42, red), (1.45, 0.34, GOLD), (1.62, 0.26, CHROME), (1.52, 0.20, COAL), (1.45, 0, COAL)], 14)
        # Rahmen der Werbetafel mit Gluehlampen, Streben zur Huelle
        x = s * (ZEP_FAT + 0.22)
        for y in (-1.15, 1.15):
            ship.block((x, y + 0.15, 0.2), (0.14, 0.16, 7.6), GOLD, floor=True)
            for k in range(14):
                ship.ball((x + s * 0.08, y + 0.15, -3.45 + 7.3 * k / 13), 0.075, HOT, 5, 4)
        for z in (-3.55, 3.95):
            ship.block((x, 0.15, z), (0.14, 2.46, 0.16), GOLD)
        for z in (-3.0, 0.2, 3.4):
            for y in (-0.95, 1.25):
                r = zep_radius(z / ZEP_LONG)
                ship.tube([(x, y, z), (s * math.sqrt(max(0.1, r * r - y * y)) * 0.98, y, z)], 0.05, DEEPGOLD, 4)
    # Gesicht: grosse Lampentoepfe, Laecheln, Anker
    eye = ZEP_EYE - Vector((0, 0, 0.18))
    for s in SIDES:
        ship.lathe((s * eye.x, eye.y, eye.z), (0, 0, 1), [(-1.10, 0.30, red), (-0.55, 0.52, red), (-0.10, 0.60, red), (0.02, 0.62, GOLD), (0.06, 0.55, GOLD), (-0.06, 0.50, COAL), (-0.14, 0, COAL)], 20)
    mouth = [Vector((0.95 * q, -0.95 + 0.30 * q * q, 0)) for q in (-1, -0.66, -0.33, 0, 0.33, 0.66, 1)]
    for p in mouth:  # auf die Huelle legen
        lo, hi = 0.5, 1.0
        for _ in range(24):
            t = (lo + hi) / 2
            lo, hi = (t, hi) if zep_radius(t) > math.hypot(p.x, p.y) else (lo, t)
        p.z = ZEP_LONG * lo + 0.03
    ship.tube(mouth, 0.075, INK, 6)


def zep_ads():
    """Drei Werbebilder ohne Schrift, 7.4 x 2.3 m, beidseitig. Gleicher Ursprung wie zeppelin.

    Jedes Bild ist eine einzige Flaeche (paint): uebereinanderliegende Schichten flimmern auf Flughoehe, bis nur der Rahmen bleibt."""
    looks = (("zepAdA", NIGHT, 0, HOT, PINK), ("zepAdB", CARPET, 2, HOT, WHITE), ("zepAdC", rgb(18, 96, 104), 5, rgb(214, 246, 250), HOT))
    u, v, at = (1, 0, 0), (0, 1, 0), lambda q, y, e=0.0: (q, y, 0)
    for name, back, kind, tone, second in looks:
        m = Plain(name, 0.0)
        ground_ = lambda q, y: mix(mix(back, WHITE, 0.30 * math.exp(-(q / 1.9) ** 2)), INK, 0.25 * min(1, max(0, 0.5 - y / 2.24)))
        for k in range(10):
            m.face([at(-3.72 + 0.744 * q, y) for q, y in ((k, -1.12), (k + 1, -1.12), (k + 1, 1.12), (k, 1.12))], back)
        for k in range(12):  # Strahlenkranz
            a = TAU * (k + 0.5) / 12
            e, w = Vector((math.cos(a), math.sin(a))), Vector((-math.sin(a), math.cos(a))) * 0.05
            f = min(1.45, 1.06 / max(0.01, abs(e.y)))
            if f > 1.08:
                m.face([at(*(e * 1.02 - w)), at(*(e * 1.02 + w)), at(*(e * f))], second)
        city_emblem(m, at(0, 0), u, v, 0.92, kind, tone)
        for g in SIDES:
            if name == "zepAdA":  # Wagen links und rechts des Rads
                icon_side(m, at, g * 2.45, -0.10, 1.0, (CARPET, TEAL)[g > 0], g)
            elif name == "zepAdB":
                city_emblem(m, at(g * 1.85, 0), u, v, 0.42, 1, second)
                city_emblem(m, at(g * 2.95, 0), u, v, 0.58, 0, GOLD)
            else:
                city_emblem(m, at(g * 1.90, 0.10), u, v, 0.50, 3, HOT)
                city_emblem(m, at(g * 3.00, 0), u, v, 0.52, 4, PINK)
        shapes = [([(p.x, p.y) for p in points], ground_ if k < 10 else color) for k, (points, color) in enumerate(m.faces)]
        del m.faces[:]
        parts = paint(shapes, (-3.72, -1.12, 3.72, 1.12))
        for s in SIDES:
            hang(m, parts, lambda q, y: (s * (ZEP_FAT + 0.22), 0.15 + y, 0.2 - s * q))  # q laeuft im Bild nach rechts, Tiefe mitten im Rahmen


def icon_side(m, at, q, y, k, tone, way):
    """Sportwagen als flaches Bild, 1.7 breit."""
    p = lambda u, v, e: at(q + way * u * k, y + v * k, e)
    m.face([p(-0.85, -0.22, 0.03), p(0.85, -0.22, 0.03), p(0.88, 0.02, 0.03), p(0.40, 0.14, 0.03), p(-0.80, 0.20, 0.03)], tone)
    m.face([p(-0.55, 0.16, 0.035), p(0.42, 0.12, 0.035), p(0.12, 0.46, 0.035), p(-0.34, 0.46, 0.035)], tone)
    m.face([p(-0.42, 0.19, 0.045), p(0.27, 0.16, 0.045), p(0.08, 0.40, 0.045), p(-0.29, 0.40, 0.045)], SHINE_GLASS)
    for u in (-0.50, 0.52):
        for r, e, c in ((0.20, 0.05, INK), (0.11, 0.06, CHROME)):
            m.face([p(u + r * math.cos(TAU * j / 12), -0.24 + r * math.sin(TAU * j / 12), e) for j in range(12)], c)


def zep_prop():
    """Luftschraube, Radius 0.95, Ursprung in der Nabe (ZEP_PROP), dreht um z, Haube nach -z."""
    prop = Plain("zepProp", 0.02)
    prop.lathe((0, 0, 0), (0, 0, -1), [(-0.08, 0, CHROME), (-0.08, 0.14, CHROME), (0.04, 0.15, GOLD), (0.20, 0.09, GOLD), (0.28, 0, GOLD)], 12)
    for k in range(3):
        a = TAU * k / 3
        e, u = Vector((math.cos(a), math.sin(a), 0)), Vector((-math.sin(a), math.cos(a), 0))
        cuts = [(0.10, 0.05, 0.05), (0.40, 0.13, 0.045), (0.76, 0.12, 0.030), (0.95, 0.05, 0.015)]
        for i, ((r0, w0, t0), (r1, w1, t1)) in enumerate(zip(cuts, cuts[1:])):
            p = lambda r, w, t: e * r + u * w + Vector((0, 0, t))
            tone = CARPET if i == 2 else LEATHER
            prop.face([p(r0, -w0, -t0), p(r0, w0, t0), p(r1, w1, t1), p(r1, -w1, -t1)], tone)
            prop.face([p(r0, -w0, -t0 + 0.02), p(r0, w0, t0 + 0.02), p(r1, w1, t1 + 0.02), p(r1, -w1, -t1 + 0.02)], mix(tone, WHITE, 0.12))


# ================================================================ Bau und Export

for make in (exhaust_flames, smoke, brake_marks, rubber_crumbs, radio, street_life, photo_shots, police_heli, police_light, heli_tail, news_heli, news_camera, zeppelin, zep_ads, zep_prop):
    make()

if __name__ == "__main__":
    import struct

    HERE = HOME
    with open(os.path.join(HOME, "build_far_models.py"), encoding="utf-8") as far:
        exec(compile(far.read().split("models = read(")[0], "build_far_models.py", "exec"))
    built = [m.build() for m in models]
    # Fernmodelle fuer DrawLiveCar (Name mit "~"), beide Hubschrauber einzeln reduziert
    for obj in [o for o in built if o.name in ("policeHeli", "newsHeli")]:
        thin = thinned(obj, 0.22)
        name = obj.name
        thin.name = "tmp"
        thin.name = name + "~"
        built.append(thin)
    args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    target = args[0] if args else os.path.join(HOME, "..", "Unity", "Assets", "Resources", "CityLifeModels.bytes")
    lumen.save(target, built)
