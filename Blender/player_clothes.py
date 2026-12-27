"""Kleidung der Spielfigur: zerrissener Raumanzug (suit 0) und Winterkleidung (suit 1): weiss-blaue Steppjacke mit
Pelzkapuze, blaue Steppdaunenhose, braune Winterstiefel. Anzeige am Arm und LEDs am Guertel sind bei beiden gleich.

Wird von build_player_gear.py aufgerufen. Der Koerper selbst (Hals, Rumpf, Arme, Knie) stammt unveraendert aus
Lumen.bytes, der neue Stoff liegt ueber diesen Formen (siehe cloth.py). Damit bleiben Koerperbau, Gelenke und die
Unterschiede zwischen den Geschlechtern erhalten.

Namen: Modell + Geschlecht (0 Mann, 1 Frau) + Anzug. Ein angehaengtes L ist die Fassung fuer die linke Seite, sonst
gilt ein Modell fuer die rechte Seite. Links = x negativ.
Besondere Alphawerte: 41 = Hautton, 100 bis 107 = LEDs am Guertel. Ihre Helligkeit setzt Player/Fernlicht.Outfit.cs.
"""
import math
import random

from mathutils import Vector

from player_cloth import (
    PI,
    SKIN,
    Wrap,
    add_piece,
    band,
    cloth,
    fringe,
    hem,
    loop,
    moved,
    original,
    patch,
    patch_outline,
    plate,
    ribbon,
    stitches,
    tear,
    thread,
)
from player_shapes import Shape, arc

FLESH = (248, 248, 248, SKIN)
LENS = (9, 219, 250)  # diese Farbe ersetzt der Shader durch die CO2-Anzeige

# Startanzug: ausgeblichenes Orange mit Streifen der Siebziger
RUST = (196, 82, 34)
RUST_DARK = (120, 48, 26)
CREAM = (222, 202, 162)
MUSTARD = (214, 150, 46)
BROWN = (92, 48, 34)
TEAL = (34, 112, 116)
PANTS = (150, 66, 36)
FRAY = (236, 196, 150)
LEATHER = (98, 56, 38)
BRASS = (226, 164, 66)
BRASS_DARK = (150, 100, 40)
STEEL = (138, 146, 152)
IRON = (40, 42, 54)
SOOT = (20, 21, 28)

# Winterkleidung
PUFF = (44, 96, 190)  # Daunenhose
PUFF_DARK = (26, 60, 134)
FUR = (236, 222, 200)
FUR_TIP = (252, 246, 236)
FUR_DARK = (196, 170, 138)
HIDE = (126, 78, 44)  # Stiefelleder
HIDE_DARK = (82, 48, 30)
WHITE = (222, 229, 238)
FROST = (186, 203, 222)
BLUE = (30, 92, 196)
NAVY = (20, 40, 96)
SKY = (104, 164, 226)
SILVER = (176, 188, 202)
SOLE = (28, 36, 60)

# Weltraumstiefel der Startkleidung
MAGENTA = (204, 26, 126)
MAGENTA_DARK = (118, 12, 78)
MAGENTA_FRAY = (244, 150, 204)

ANKLE = 0.36


def skin_only(name):
    return [p for p in original(name) if p[2][0][3] == SKIN]


def drop(points, amount):
    return [(x, y - amount, z) for x, y, z in points]


def led(shape, wrap, angle, y, off, number, color, broken=False):
    """Leuchte in einer eckigen Fassung. broken: Kuppel fehlt, Draehte haengen heraus."""
    spot = wrap.at(angle, y, off)
    out = Vector((math.sin(angle), 0, math.cos(angle)))
    across = Vector((math.cos(angle), 0, -math.sin(angle)))
    top, right, up, _ = plate(shape, spot - out * 0.006, across, (0, 1, 0), (0.030, 0.034), 0.017, IRON, 0.003, corner=0.3)
    shape.lathe(tuple(top), tuple(out), [(-0.002, 0.0115), (0.003, 0.0115), (0.003, 0.0085)], BRASS_DARK, 8)
    if broken:
        shape.lathe(tuple(top), tuple(out), [(0.0005, 0.0085), (0.001, 0.001)], SOOT, 8)
        for k, tone in ((-1, MUSTARD), (1, TEAL)):
            tip = top + out * 0.014 + across * 0.009 * k + Vector((0, -0.030 - 0.008 * k, 0))
            shape.tube(arc(tuple(top), tuple(top + out * 0.022 + across * 0.006 * k), tuple(tip), 4), 0.0018, tone, 4)
        for k in range(3):  # Glasreste am Rand
            t = 2.1 * k + 0.4
            foot = top + right * 0.0085 * math.cos(t) + up * 0.0085 * math.sin(t)
            shape.add([tuple(foot - right * 0.003), tuple(foot + right * 0.003), tuple(foot + out * 0.009)], [(0, 1, 2)], (*color, 100 + number))
    else:
        shape.lathe(tuple(top), tuple(out), [(0.001, 0.0095), (0.006, 0.0085), (0.010, 0.005), (0.011, 0.001)], (*color, 100 + number), 8)
    return top


LED_RED, LED_AMBER, LED_GREEN = (214, 44, 30), (226, 140, 40), (70, 176, 84)


def belt(shape, wrap, tone, dark, off):
    """Guertel mit acht LEDs. Welche tot sind und welche flackern, steht in Fernlicht.Outfit.cs."""
    y = 0.040
    cloth(shape, wrap, band(y - 0.030, y + 0.030), tone, off=off, thick=0.008, lining=dark, step=0.05)
    for edge in (-0.027, 0.027):
        loop(shape, wrap, y + edge, off, 0.0035, dark, 22, 5)
    # Eckiges Schloss mit zwei Leuchten, die Platte ist verbogen und angebrochen
    front = wrap.at(0, y, off)
    top, right, up, out = plate(shape, front - Vector((0, 0, 0.012)), (1, 0.04, 0), (-0.04, 1, 0), (0.122, 0.078), 0.030, STEEL, 0.006, corner=0.28)
    plate(shape, top + right * 0.001, right, up, (0.098, 0.054), 0.004, IRON, 0.002, corner=0.2)
    for x, number, color in ((-0.030, 0, LED_RED), (0.030, 1, LED_AMBER)):
        spot = top + right * x + out * 0.004
        shape.lathe(tuple(spot), tuple(out), [(-0.001, 0.014), (0.004, 0.014), (0.004, 0.0105)], BRASS_DARK, 8)
        shape.lathe(tuple(spot), tuple(out), [(0.001, 0.0115), (0.007, 0.0100), (0.0115, 0.006), (0.0125, 0.001)], (*color, 100 + number), 8)
    for k in range(3):  # Riss im Schloss
        a = top + right * (-0.004 + 0.006 * (k % 2)) + up * (0.024 - 0.016 * k) + out * 0.0046
        b = top + right * (-0.004 + 0.006 * ((k + 1) % 2)) + up * (0.024 - 0.016 * (k + 1)) + out * 0.0046
        shape.tube([tuple(a), tuple(b)], 0.0014, CREAM, 4)
    for angle, number, color, broken in (
        (-0.62, 2, LED_GREEN, False),
        (0.62, 3, LED_RED, True),
        (-1.05, 4, LED_AMBER, True),
        (1.05, 5, LED_GREEN, False),
        (-1.95, 6, LED_RED, False),
        (1.95, 7, LED_AMBER, False),
    ):
        led(shape, wrap, angle, y, off, number, color, broken)
    # Abgerissenes Kabel zwischen zwei Fassungen
    a, b = wrap.at(-0.70, y - 0.018, off + 0.008), wrap.at(-0.98, y - 0.020, off + 0.008)
    shape.tube(arc(tuple(a), tuple((a + b) / 2 + Vector((-0.01, -0.055, 0.02))), tuple(b), 7), 0.0035, SOOT, 5)
    a = wrap.at(0.80, y - 0.020, off + 0.006)
    end = a + Vector((0.012, -0.075, 0.020))
    shape.tube(arc(tuple(a), tuple(a + Vector((0.014, -0.03, 0.028))), tuple(end), 6), 0.0035, SOOT, 5)
    for k in (-1, 0, 1):
        shape.tube([tuple(end), tuple(end + Vector((0.007 * k, -0.016, 0.004 * abs(k))))], 0.0012, BRASS, 3)


def arm_panel(shape, wrap, tone, trim, off, leather=LEATHER):
    """Totes Bedienfeld am linken Unterarm: Display gesprungen und zerkratzt, Tasten fehlen."""
    angle, y = -0.95, -0.105
    out = Vector((math.sin(angle), 0, math.cos(angle)))
    across = Vector((math.cos(angle), 0, -math.sin(angle)))
    for level in (y - 0.044, y + 0.044):
        loop(shape, wrap, level, off - 0.002, 0.0075, leather, 16, 5)
    spot = wrap.at(angle, y, 0)
    centre = Vector((0, y, 0)) + out * (Vector((spot.x, 0, spot.z)).length + off - 0.016)
    up = (Vector((0, 1, 0)) + across * 0.03).normalized()
    top, right, up, out = plate(shape, centre, across, up, (0.100, 0.148), 0.034, tone, 0.007, corner=0.26)
    plate(shape, top + up * 0.018 - out * 0.001, right, up, (0.084, 0.092), 0.005, trim, 0.002, corner=0.16)
    glass = top + up * 0.018 + out * 0.0045
    w, h = 0.036, 0.040
    # Der Einschlag sitzt links oben, von dort laufen die Spruenge. Eine Scherbe unten rechts ist herausgebrochen.
    hit = (-0.010, 0.012)
    rim = [(-w, -h), (0.004, -h), (0.016, -h * 0.45), (w, -h * 0.30), (w, h * 0.35), (w * 0.5, h), (-w * 0.35, h), (-w, h * 0.5), (-w, -h * 0.2)]
    tones = [(20, 40, 46), (26, 50, 56), (16, 34, 40), (24, 46, 50), (18, 36, 44), (28, 54, 58), (18, 38, 42), (22, 44, 50), (16, 32, 38)]

    def on(p, lift=0.0):
        return tuple(glass + right * p[0] + up * p[1] + out * lift)

    shape.add([on((-w, -h)), on((w, -h)), on((w, h)), on((-w, h))], [(0, 1, 2, 3)], SOOT)
    for i, corner in enumerate(rim):
        after = rim[(i + 1) % len(rim)]
        tilt = 0.0012 + 0.0011 * (i % 3)
        shape.add([on(hit, 0.0022), on(corner, tilt), on(after, tilt + 0.0006)], [(0, 1, 2)], tones[i])
    crack = (206, 226, 226)

    def line(path, width, color):
        for a, b in zip(path, path[1:]):
            dx, dy = b[0] - a[0], b[1] - a[1]
            size = math.hypot(dx, dy)
            nx, ny = -dy / size * width / 2, dx / size * width / 2
            shape.add([on((a[0] - nx, a[1] - ny), 0.0036), on((b[0] - nx, b[1] - ny), 0.0036), on((b[0] + nx, b[1] + ny), 0.0036), on((a[0] + nx, a[1] + ny), 0.0036)], [(0, 1, 2, 3)], color)

    rng = random.Random(5)
    for i, corner in enumerate(rim):
        path = [hit]
        for t in (0.35, 0.7, 1.0):
            sway = rng.uniform(-0.0035, 0.0035) if t < 1 else 0
            path.append((hit[0] + (corner[0] - hit[0]) * t + sway, hit[1] + (corner[1] - hit[1]) * t + sway))
        line(path, 0.0019 if i % 2 else 0.0013, crack)
    for r in (0.010, 0.019):  # Spinnennetz um den Einschlag
        web = [(hit[0] + r * math.cos(t * 0.9) * rng.uniform(0.85, 1.15), hit[1] + r * math.sin(t * 0.9) * rng.uniform(0.85, 1.15)) for t in range(6)]
        line(web, 0.0012, crack)
    for a, b in (((-0.030, -0.030), (-0.006, -0.012)), ((-0.026, -0.034), (0.000, -0.018)), ((0.010, 0.030), (0.030, 0.006)), ((-0.031, 0.008), (-0.018, -0.022))):
        line([a, b], 0.0009, (120, 146, 150))  # Kratzer
    # Tasten: eine fehlt, eine ist eingedrueckt
    for k, (x, tone_key) in enumerate(((-0.030, MUSTARD), (-0.010, None), (0.010, (176, 56, 36)), (0.030, CREAM))):
        key = top - up * 0.049 + right * x
        if tone_key is None:
            plate(shape, key, right, up, (0.014, 0.014), 0.0015, SOOT, 0.0005)
            shape.tube([tuple(key), tuple(key + out * 0.010 + right * 0.003)], 0.0013, BRASS, 4)
        else:
            plate(shape, key, right, up, (0.014, 0.015), 0.008 if k < 3 else 0.003, tone_key, 0.002)
    for x in (-0.042, 0.042):
        for z in (-0.066, 0.066):
            if (x, z) != (0.042, 0.066):  # eine Schraube fehlt
                shape.lathe(tuple(top + right * x + up * z), tuple(out), [(-0.001, 0.0042), (0.002, 0.0042), (0.003, 0.002)], BRASS_DARK, 6)
    shape.tube(arc(tuple(top + up * 0.070 - out * 0.012 + right * 0.02), tuple(top + up * 0.105 + out * 0.006), tuple(top + up * 0.094 + right * 0.035 - out * 0.008), 5), 0.003, SOOT, 4)


def chest_gauge():
    """Eckige CO2-Anzeige als Brustschnalle. Mitte der Linse = Ursprung, halbe Kante .040, siehe Island.shader."""
    s = Shape("chestCO2")
    right, up = (1, 0, 0), (0, 1, 0)
    plate(s, (0, 0, -0.036), right, up, (0.128, 0.116), 0.026, (30, 104, 112), 0.006, corner=0.22)
    plate(s, (0, 0, -0.012), right, up, (0.112, 0.102), 0.006, (205, 104, 52), 0.003, corner=0.18)
    # Rahmen aus vier Leisten, die Linse liegt etwas tiefer
    for x, y, w, h in ((0, 0.0445, 0.103, 0.0115), (0, -0.0445, 0.103, 0.0115), (-0.0455, 0, 0.0115, 0.080), (0.0455, 0, 0.0115, 0.080)):
        plate(s, (x, y, -0.007), right, up, (w, h), 0.013, BRASS, 0.0035, corner=0.25)
    size, bulge = 0.0405, 0.0045
    grid = [(-1, -1), (0, -1), (1, -1), (-1, 0), (0, 0), (1, 0), (-1, 1), (0, 1), (1, 1)]
    s.add([(x * size, y * size, -0.004 + bulge * (1 - max(abs(x), abs(y)))) for x, y in grid], [(0, 1, 4, 3), (1, 2, 5, 4), (3, 4, 7, 6), (4, 5, 8, 7)], LENS)
    for x in (-0.0455, 0.0455):
        for y in (-0.0445, 0.0445):
            s.lathe((x, y, 0.005), (0, 0, 1), [(0, 0.0042), (0.002, 0.0040), (0.003, 0.002)], BRASS_DARK, 6)
    return s


GAUGE_Y = 0.345  # Hoehe der Brustanzeige, siehe ChestGaugeAt in Fernlicht.Outfit.cs


# ---------------------------------------------------------------- Startanzug


def start_jacket(g):
    pieces = original("jacket%d0" % g)
    neck, torso, hips = pieces[0], pieces[1], pieces[2]
    s = Shape("jacket%d0" % g)
    add_piece(s, neck)
    add_piece(s, torso)
    add_piece(s, hips, PANTS)
    body, waist = Wrap([torso]), Wrap([torso, hips])
    r = body.radius

    outline = hem(0.092, 0.507, 0.085, 17, 3 + g, upper=0.0)
    outline = [(x, y - 0.035 * math.exp(-(((x + 1.4) / 0.5) ** 2))) for x, y in outline]
    collar = [(-0.30, 0.52), (-0.22, 0.462), (-0.08, 0.418), (0.02, 0.434), (0.12, 0.405), (0.20, 0.455), (0.33, 0.52)]
    belly = tear(0.98, 0.205, 0.120, 0.150, 4, r, 13, 0.3)
    flank = tear(-1.75, 0.330, 0.100, 0.120, 8, r, 11, -0.4)
    chest = tear(-0.66, 0.225, 0.060, 0.085, 21, r, 9, 0.5)
    back = tear(2.35, 0.120, 0.110, 0.070, 13, r, 11)
    holes = [collar, belly, flank, chest, back]
    regions = [
        (band(0.424, 0.52), CREAM),
        (band(0.268, 0.290), MUSTARD),
        (band(0.246, 0.268), CREAM),
        (band(0.224, 0.246), BROWN),
    ]

    def folds(angle, y):
        return 0.013 + 0.0035 * math.sin(angle * 5 + y * 30) * (1 if y < 0.42 else 0.3) + 0.010 * max(0, 0.16 - y) / 0.1

    cloth(s, body, outline, RUST, holes, regions, folds, 0.006, RUST_DARK, FRAY)
    for number, polygon in enumerate((belly, flank, chest, back)):
        fringe(s, body, polygon, FRAY, 2, 0.032, 40 + number)
    fringe(s, body, outline[: 17 * 2], FRAY, 3, 0.045, 50, 0.018)
    # Naht und offener Reissverschluss
    zipper = [(0.02, 0.42), (0.02, 0.15)]
    ribbon(s, body, zipper, 0.018, BROWN, 0.019, 0.006)
    stitches(s, body, zipper, BRASS, 0.0205, 0.010, 0.017, 0.0020, False)
    patch(s, body, 0.52, 0.150, 0.075, 0.062, TEAL, CREAM, 0.022, 0.2)
    patch(s, body, -2.45, 0.175, 0.085, 0.080, MUSTARD, SOOT, 0.022, -0.25)
    patch(s, body, 1.62, 0.375, 0.060, 0.055, BROWN, CREAM, 0.021, 0.35)

    # Halsring des verlorenen Helms: verbogen, ein Stueck fehlt
    ring = []
    for i in range(23):
        t = -1.15 + (2 * PI - 0.95) * i / 22
        bend = 0.018 * max(0, 1 - i / 4) + 0.012 * max(0, (i - 19) / 3)
        ring.append((0.142 * math.sin(t), 0.522 + 0.014 * math.cos(t) * -1 + bend, 0.004 + (0.128 + bend) * math.cos(t)))
    s.tube(ring, 0.0125, STEEL, 7)
    s.tube([(x * 1.02, y + 0.011, z * 1.02) for x, y, z in ring[2:-3]], 0.0055, TEAL, 5)
    for i in (4, 9, 14, 18):
        x, y, z = ring[i]
        s.lathe((x, y, z), (x, 0.2 * 0.14, z), [(0.008, 0.007), (0.016, 0.007), (0.018, 0.004)], BRASS_DARK, 6)
    # Abgerissener Schlauch links an der Brust
    spot = body.front(-0.170, 0.395, 0.012)
    s.lathe(tuple(spot), (-0.3, 0, 1), [(-0.004, 0.022), (0.010, 0.022), (0.013, 0.016), (0.022, 0.016)], STEEL, 10)
    start = spot + Vector((-0.006, 0, 0.020))
    path = arc(tuple(start), tuple(start + Vector((-0.016, -0.030, 0.050))), tuple(start + Vector((-0.012, -0.120, 0.012))), 9)
    s.tube(path, 0.0105, BROWN, 7)
    for p in path[1:-1:2]:
        s.torus(p, (0.1, -1, 0.1), 0.0105, 0.003, MUSTARD, 7, 4)
    for k in (-1, 1):
        s.tube([path[-1], tuple(Vector(path[-1]) + Vector((0.006 * k, -0.022, 0.003)))], 0.0016, BRASS, 3)

    belt(s, waist, LEATHER, BROWN, 0.010)
    # Schmutziger Aufnaeher auf der Hose
    patch(s, Wrap([hips]), 2.5, -0.045, 0.070, 0.060, RUST, CREAM, 0.006, 0.2)
    return s


def rocket_badge(shape, wrap, angle, y, off, ground, ring, figure):
    """Rundes Abzeichen mit Ringplanet."""
    r = wrap.radius
    circle = lambda size, squash=1.0, tilt=0.0: [
        (
            angle + (size * math.cos(t) * math.cos(tilt) - size * squash * math.sin(t) * math.sin(tilt)) / r,
            y + size * math.cos(t) * math.sin(tilt) + size * squash * math.sin(t) * math.cos(tilt),
        )
        for t in (2 * PI * i / 12 for i in range(12))
    ]
    cloth(shape, wrap, circle(0.040), ring, off=off, thick=0.005, step=0.02)
    cloth(shape, wrap, circle(0.034), ground, off=off + 0.002, thick=0.002, step=0.02)
    cloth(shape, wrap, circle(0.017), figure, off=off + 0.004, thick=0.002, step=0.02)
    cloth(shape, wrap, circle(0.029, 0.28, 0.45), ring, off=off + 0.0055, thick=0.0015, step=0.02)


def start_upper(g, left):
    s = Shape("newupper%d0%s" % (g, "L" if left else ""))
    pieces = skin_only("newupper%d0" % g)
    for p in pieces:
        add_piece(s, p)
    arm = Wrap(pieces)
    r = arm.radius
    if left:
        outline = hem(-0.300, 0.0925, 0.050, 9, 5 + g)
        rip = tear(-1.5, -0.205, 0.080, 0.100, 17, r, 11, 0.4)
        small = tear(0.4, -0.060, 0.045, 0.070, 27, r, 9, -0.3)
        holes = [rip, small]
        regions = [(band(0.030, 0.1), CREAM), (band(-0.128, -0.108), MUSTARD), (band(-0.148, -0.128), CREAM), (band(-0.168, -0.148), BROWN)]
        cloth(s, arm, outline, RUST, holes, regions, lambda a, y: 0.012 + 0.003 * math.sin(a * 3 + y * 45), 0.005, RUST_DARK, FRAY, 0.04)
        for k, polygon in enumerate(holes):
            fringe(s, arm, polygon, FRAY, 2, 0.026, 60 + k)
        fringe(s, arm, outline[:18], FRAY, 2, 0.035, 63, 0.014)
        rocket_badge(s, arm, -PI / 2, -0.030, 0.019, TEAL, CREAM, MUSTARD)
    else:
        # Rechts ist der Aermel abgerissen
        outline = hem(-0.115, 0.0925, 0.075, 8, 9 + g)
        rip = tear(1.9, 0.010, 0.055, 0.070, 31, r, 9, 0.5)
        cloth(s, arm, outline, RUST, [rip], [(band(0.030, 0.1), CREAM)], lambda a, y: 0.013 + 0.010 * max(0, -y) / 0.1, 0.005, RUST_DARK, FRAY, 0.04)
        fringe(s, arm, outline[:16], FRAY, 1, 0.050, 70, 0.018)
        fringe(s, arm, rip, FRAY, 2, 0.024, 71)
        # Notverband am Oberarm
        for k in range(3):
            loop(s, arm, -0.205 - 0.017 * k, 0.004, 0.0095, (214, 206, 190), 14, 5, tilt=0.012 * (-1) ** k)
        thread(s, arm, 0.8, -0.236, 0.055, (214, 206, 190), random.Random(3), 0.010, 0.009)
    # Schulternaht
    loop(s, arm, 0.030, 0.014, 0.0045, BROWN, 16, 5)
    return s


def start_fore(g, left):
    s = Shape("newfore%d0%s" % (g, "L" if left else ""))
    pieces = skin_only("newfore%d0" % g)
    for p in pieces:
        add_piece(s, p)
    arm = Wrap(pieces[:2])
    if left:
        outline = hem(-0.235, 0.020, 0.040, 8, 15 + g, upper=0.035)
        cloth(s, arm, outline, RUST, [tear(1.7, -0.10, 0.055, 0.090, 37, arm.radius, 9, 0.3)], (), lambda a, y: 0.011 + 0.003 * math.sin(a * 3 + y * 60), 0.005, RUST_DARK, FRAY, 0.035)
        fringe(s, arm, outline[:16], FRAY, 2, 0.035, 80, 0.012)
        arm_panel(s, arm, CREAM, TEAL, 0.020)
    else:
        # Rest des Handschuhs: Metallmanschette, aus der Stoff haengt
        outline = hem(-0.262, -0.150, 0.040, 8, 19 + g, upper=0.012)
        cloth(s, arm, outline, BROWN, (), (), 0.010, 0.005, SOOT, FRAY, 0.035)
        fringe(s, arm, outline[:16], FRAY, 3, 0.028, 81, 0.010)
        loop(s, arm, -0.168, 0.012, 0.010, STEEL, 16, 6)
        loop(s, arm, -0.150, 0.010, 0.006, TEAL, 16, 5, -2.2, 2.6)
        thread(s, arm, 1.2, -0.02, 0.06, FRAY, random.Random(8), 0.004, 0.003)
    return s


def start_thigh(g, left):
    s = Shape("newthigh%d0%s" % (g, "L" if left else ""))
    pieces = skin_only("newthigh%d0" % g)
    for p in pieces:
        add_piece(s, p)
    leg = Wrap(pieces)
    r = leg.radius
    outward = -PI / 2 if left else PI / 2
    stripe = [(outward + x / r, y) for x, y in ((-0.022, -0.6), (0.022, -0.6), (0.022, 0.2), (-0.022, 0.2))]
    core = [(outward + x / r, y) for x, y in ((-0.008, -0.6), (0.008, -0.6), (0.008, 0.2), (-0.008, 0.2))]
    regions = [(stripe, MUSTARD), (core, CREAM)]
    if left:
        outline = hem(-0.430, 0.096, 0.055, 10, 25 + g)
        holes = [tear(0.35, -0.330, 0.100, 0.130, 43, r, 13, 0.2), tear(2.6, -0.200, 0.070, 0.100, 44, r, 11, 0.4)]
    else:
        outline = hem(-0.330, 0.096, 0.105, 9, 28 + g)
        holes = [tear(-0.55, -0.170, 0.075, 0.100, 45, r, 11, -0.4)]
    cloth(s, leg, outline, PANTS, holes, regions, lambda a, y: 0.014 + 0.003 * math.sin(a * 4 + y * 26) + 0.012 * max(0, -0.2 - y), 0.006, (74, 34, 24), FRAY)
    for k, polygon in enumerate(holes):
        fringe(s, leg, polygon, FRAY, 2, 0.032, 90 + k + 5 * left)
    fringe(s, leg, outline[:18], FRAY, 2, 0.045, 95 + left, 0.018)
    if left:
        patch(s, leg, -0.55, -0.130, 0.090, 0.078, CREAM, BROWN, 0.022, 0.18)
    else:
        # Beintasche, die Klappe haengt nur noch an einer Seite
        cloth(s, leg, patch_outline(0.75, -0.110, 0.100, 0.105, r), RUST, off=0.030, thick=0.014, lining=RUST_DARK, step=0.035)
        cloth(s, leg, patch_outline(0.75, -0.062, 0.106, 0.034, r, -0.28), CREAM, off=0.037, thick=0.006, step=0.035)
        ribbon(s, leg, [(-PI, -0.245), (PI, -0.245)], 0.024, LEATHER, 0.024, 0.006)
        spot = leg.at(0.1, -0.245, 0.022)
        plate(s, spot, (1, 0, 0), (0, 1, 0), (0.036, 0.034), 0.010, STEEL, 0.003)
    return s


def start_shin(g, left):
    s = Shape("newshin%d0%s" % (g, "L" if left else ""))
    pieces = [p for p in original("newshin%d0" % g) if max(q[2] for q in p[0]) < 0.15]
    knee = pieces[0]
    add_piece(s, knee)
    leg = Wrap(pieces[:3])
    r = leg.radius
    # Schienbein: Haut unter dem Stoff, damit in den Rissen keine Luecke klafft
    shaft = moved(pieces[2], 0.0)
    add_piece(s, moved(pieces[1], 0.0, (0.93, 1, 0.93)), FLESH)
    outward = -PI / 2 if left else PI / 2
    if left:
        outline = hem(-0.188, -0.030, 0.034, 10, 35 + g, upper=0.050)
        holes = [tear(-0.6, -0.115, 0.055, 0.060, 53, r, 9, 0.3)]
    else:
        outline = hem(-0.190, -0.060, 0.034, 9, 38 + g, upper=0.050)
        holes = [tear(0.9, -0.140, 0.045, 0.036, 54, r, 9)]
    stripe = [(outward + x / r, y) for x, y in ((-0.020, -0.6), (0.020, -0.6), (0.020, 0.2), (-0.020, 0.2))]
    cloth(s, leg, outline, PANTS, holes, [(stripe, MUSTARD)], 0.010, 0.006, (74, 34, 24), FRAY, 0.04)
    for k, polygon in enumerate(holes):
        fringe(s, leg, polygon, FRAY, 2, 0.026, 100 + k + 5 * left)
    # Stiefelschaft: helle Schale mit Ringen, rechts eingerissen
    boot = Wrap([shaft])
    split = tear(0.2, -0.215, 0.050, 0.100, 57, r, 9) if not left else tear(2.4, -0.225, 0.045, 0.080, 58, r, 9)
    gash = tear(2.7, -0.300, 0.046, 0.060, 67, r, 9) if not left else tear(-0.5, -0.310, 0.050, 0.055, 68, r, 9)
    # Ausgefranster Schaft mit Polsterwuelsten, hellem Streifen und Dichtring
    top = hem(-0.380, -0.150, 0.0, 9, 71 + left, upper=0.035)
    cloth(s, boot, top, MAGENTA, [split, gash], [(band(-0.246, -0.222), CREAM), (band(-0.190, -0.10), MAGENTA_DARK)], lambda a, y: 0.016 + 0.009 * abs(math.sin(PI * (y + 0.340) / 0.050)) ** 0.7, 0.008, SOOT, MAGENTA_FRAY, 0.025)
    for k, polygon in enumerate((split, gash)):
        fringe(s, boot, polygon, MAGENTA_FRAY, 3, 0.022, 120 + k + 5 * left)
    loop(s, boot, -0.190, 0.017, 0.0090, STEEL, 18, 6)
    loop(s, boot, -0.340, 0.014, 0.0105, STEEL, 18, 6)
    if left:
        # Knieschuetzer, gesprungen
        cloth(s, Wrap([knee]), patch_outline(0, -0.030, 0.120, 0.095, 0.1, 0.12), TEAL, [tear(0.45, 0.010, 0.050, 0.060, 59, 0.1, 9)], (), 0.012, 0.010, SOOT, CREAM, 0.03)
        loop(s, Wrap([knee]), -0.030, 0.006, 0.006, LEATHER, 16, 5)
    return s


def start_foot(g, left):
    s = Shape("newfoot%d0%s" % (g, "L" if left else ""))
    pieces = [moved(p, ANKLE) for p in original("newshin%d0" % g) if max(q[2] for q in p[0]) >= 0.15]
    upper, sole = pieces[0], pieces[1]
    # Fuss darunter, sichtbar in den Loechern
    centre = 0.054
    points = [(x * 0.90, y * 0.88 - 0.002, centre + (z - centre) * 0.925) for x, y, z in upper[0]]
    add_piece(s, (points, upper[1], upper[2]), FLESH if not left else (70, 60, 56))
    add_piece(s, sole, lambda p: SOOT if p[1] < -0.055 else (150, 146, 150))
    boot = Wrap([upper], (0.0, 0.05))
    toe = tear(-0.25, 0.012, 0.075, 0.046, 61, 0.15, 11) if not left else tear(0.75, 0.018, 0.045, 0.030, 62, 0.15, 9)
    side = tear(1.9 if not left else -2.0, 0.020, 0.050, 0.036, 63, 0.13, 9)
    heel = tear(2.95 if left else -2.85, 0.022, 0.052, 0.040, 64, 0.13, 9)
    regions = [(band(-0.07, -0.022), MAGENTA_DARK), (band(-0.022, -0.010), CREAM)]
    cloth(s, boot, band(-0.050, 0.088), MAGENTA, [toe, side, heel], regions, 0.005, 0.008, SOOT, MAGENTA_FRAY, 0.032)
    for k, polygon in enumerate((toe, side, heel)):
        fringe(s, boot, polygon, MAGENTA_FRAY, 3, 0.018, 140 + k + 5 * left)
    # Zwei Schnallenriemen ueber dem Spann, einer ist gerissen
    for k, (z, low) in enumerate(((0.075, 0.0), (0.125, 0.0))):
        reach = 1.35 if k == 0 or left else 0.35
        row = []
        for i in range(13):
            t = -1.35 + (1.35 + reach) * i / 12
            hit = _across(boot, z, t)
            row.append(hit)
        rows = [[tuple(p + Vector((0, 0, d))) for d in (-0.011, 0.011)] + [tuple(p * 0.98 + Vector((0, 0, d))) for d in (0.011, -0.011)] for p in row]
        s.rings(rows, (222, 214, 206))
        spot = row[3] if left else row[9 if k == 0 else 3]
        s.lathe(tuple(spot), tuple(spot - Vector((0, 0, z))), [(-0.002, 0.013), (0.005, 0.013), (0.007, 0.009)], BRASS_DARK, 6)
    return s


def _across(wrap, z, angle):
    """Punkt auf dem Spann: Schnitt quer zum Fuss bei z. Winkel 0 = oben."""
    out = Vector((math.sin(angle), math.cos(angle), 0))
    centre = Vector((0, -0.02, z))
    found = wrap._cast(centre + out * 0.5, -out)
    return centre + out * 0.05 if found is None else found[0] + found[1] * 0.011


# ---------------------------------------------------------------- Winteranzug


def puff(base, height, amount, start=0.0):
    """Waagerechte Steppwuelste."""
    return lambda angle, y: base + amount * abs(math.sin(PI * (y - start) / height)) ** 0.7


def bellows(shape, wrap, low, high, count, off, tones):
    """Weiche Falten an einem Gelenk."""
    size = (high - low) / count
    for i in range(count):
        loop(shape, wrap, low + (i + 0.5) * size, off, size * 0.62, tones[i % len(tones)], 18, 6)


def tufts(shape, spots, length, width, seed, sides=4):
    """Pelz aus kleinen Buescheln. spots = [(Punkt, Richtung nach aussen), ...]"""
    rng = random.Random(seed)
    for spot, out in spots:
        spot, out = Vector(spot), Vector(out).normalized()
        way = (out + Vector([rng.uniform(-0.45, 0.45) for _ in range(3)])).normalized()
        long = length * rng.uniform(0.75, 1.25)
        tone = rng.choice((FUR, FUR, FUR_TIP, FUR_DARK))
        shape.lathe(tuple(spot), tuple(way), [(-0.004, width), (long * 0.45, width * 0.72), (long, 0.0012)], tone, sides, caps=False)


def fur_band(shape, wrap, y, off, thick, seed, count=26, length=0.030):
    """Pelzbesatz rund um eine Form: Wulst mit zwei Reihen Bueschel."""
    loop(shape, wrap, y, off, thick, FUR_DARK, 18, 6)
    spots = []
    for row, lift in enumerate((-0.55, 0.45)):
        for i in range(count):
            a = 2 * PI * (i + 0.5 * row) / count
            spots.append((wrap.at(a, y + thick * lift, off + thick * 0.35), (math.sin(a), 0.55 * lift, math.cos(a))))
    tufts(shape, spots, length, thick * 0.62, seed)


def winter_body(g):
    pieces = original("jacket%d1" % g)
    return pieces, Wrap([pieces[i] for i in (1, 2, 3)])


WINTER_PUFF = puff(0.004, 0.105, 0.017, 0.085)


def winter_jacket(g):
    pieces, body = winter_body(g)
    s = Shape("jacket%d1" % g)
    add_piece(s, pieces[0])
    add_piece(s, pieces[1], PUFF)  # Hose am Becken
    r = body.radius
    side = lambda sign: [(sign * PI / 2 + x / r, y) for x, y in ((-0.040, 0.05), (0.040, 0.05), (0.058, 0.60), (-0.058, 0.60))]
    yoke = [(-PI, 0.400), (PI, 0.400), (PI, 0.60), (-PI, 0.60)]
    # Untere Haelfte weiss, Schulterpasse und Seiten blau
    regions = [(yoke, BLUE), (side(-1), BLUE), (side(1), BLUE)]
    cloth(s, body, band(0.070, 0.548), WHITE, (), regions, WINTER_PUFF, 0.008, FROST, FROST, 0.038)
    for y in (0.190, 0.295):  # Steppnaehte
        loop(s, body, y, 0.006, 0.0045, SKY, 24, 5)
    # Blende mit Knebelknoepfen ueber dem Reissverschluss
    ribbon(s, body, [(0, 0.470), (0, 0.085)], 0.052, WHITE, 0.024, 0.012)
    stitches(s, body, [(-0.020 / r, 0.465), (-0.020 / r, 0.090)], SKY, 0.037, 0.010, 0.020, 0.0024, False)
    for y in (0.125, 0.215):
        spot = body.front(0.0, y, 0.044)
        s.tube([tuple(spot + Vector((-0.024, 0, 0))), tuple(spot + Vector((0.024, 0, 0)))], 0.0080, HIDE, 7)
        s.tube([tuple(spot + Vector((-0.040, 0, -0.006))), tuple(spot + Vector((0.040, 0, -0.006)))], 0.0034, HIDE_DARK, 5)
    for sign in (-1, 1):  # schraege Taschen mit Pelzkante
        cloth(s, body, patch_outline(sign * 0.62, 0.150, 0.085, 0.095, r, sign * 0.12), FROST, off=0.026, thick=0.010, lining=SILVER, step=0.035)
        a, b = body.at(sign * 0.62 - 0.036 / r, 0.196, 0.036), body.at(sign * 0.62 + 0.036 / r, 0.196, 0.036)
        tufts(s, [(a.lerp(b, i / 7), (math.sin(sign * 0.62), 0.7, math.cos(sign * 0.62))) for i in range(8)], 0.020, 0.010, 40 + sign)

    # Hochgeschlagener, gepolsterter Kragen, auf dem die Pelzkapuze liegt
    for y, radius, thick, tone in ((0.548, 0.192, 0.026, BLUE), (0.580, 0.182, 0.021, WHITE)):
        ring = [(radius * 1.05 * math.sin(t), y, 0.004 + radius * 0.92 * math.cos(t)) for t in (2 * PI * i / 24 for i in range(24))]
        s.hoop(ring, (0, 1, 0), thick, tone, 8)
    # Pelz am Jackensaum
    fur_band(s, body, 0.066, 0.016, 0.017, 50 + g, 30)
    belt(s, body, WHITE, BLUE, 0.016)
    return s


def winter_upper(g, left):
    s = Shape("newupper%d1%s" % (g, "L" if left else ""))
    pieces = original("newupper%d1" % g)
    arm = Wrap(pieces[:1])
    add_piece(s, pieces[0], FROST)
    regions = [(band(-0.020, 0.1), BLUE)]
    cloth(s, arm, band(-0.255, 0.088), WHITE, (), regions, lambda a, y: 0.006 + 0.012 * abs(math.sin(PI * (y - 0.01) / 0.088)) ** 0.7, 0.006, FROST, FROST, 0.036)
    bellows(s, arm, -0.340, -0.245, 3, 0.004, (WHITE, FROST))
    if left:  # aufgenaehter Stern statt eines Raketenabzeichens
        spot, out = arm.at(-PI / 2, -0.090, 0.018), Vector((-1, 0, 0))
        for k in range(3):
            t = PI * k / 3
            d = Vector((0, math.cos(t), math.sin(t))) * 0.030
            s.tube([tuple(spot - d + out * 0.004), tuple(spot + d + out * 0.004)], 0.0036, SKY, 5)
    return s


def winter_fore(g, left):
    s = Shape("newfore%d1%s" % (g, "L" if left else ""))
    sleeve, _, hand, thumb = original("newfore%d1" % g)
    add_piece(s, sleeve, FROST)
    add_piece(s, hand, HIDE)
    add_piece(s, thumb, HIDE)
    arm, glove = Wrap([sleeve]), Wrap([hand])
    cloth(s, arm, band(-0.225, -0.015), WHITE, (), (), lambda a, y: 0.006 + 0.012 * abs(math.sin(PI * (y + 0.015) / 0.088)) ** 0.7, 0.006, FROST, FROST, 0.036)
    bellows(s, arm, -0.012, 0.050, 2, 0.003, (WHITE, FROST))
    # Pelzbuendchen, darunter Lederhandschuhe mit Naht
    fur_band(s, arm, -0.240, 0.006, 0.015, 60 + g + 2 * left, 20, 0.024)
    outward = -PI / 2 if left else PI / 2
    stitches(s, glove, patch_outline(outward, -0.312, 0.070, 0.055, glove.radius), FUR, 0.004, 0.008, 0.014, 0.0020)
    if left:
        arm_panel(s, arm, WHITE, BLUE, 0.024, NAVY)
    return s


def winter_thigh(g, left):
    s = Shape("newthigh%d1%s" % (g, "L" if left else ""))
    pieces = original("newthigh%d1" % g)
    leg = Wrap(pieces[:1])
    r = leg.radius
    add_piece(s, pieces[0], PUFF_DARK)
    # Dicke Daunenkammern
    cloth(s, leg, band(-0.345, 0.112), PUFF, (), (), lambda a, y: 0.006 + 0.017 * abs(math.sin(PI * (y + 0.345) / 0.0914)) ** 0.6, 0.006, PUFF_DARK, PUFF_DARK, 0.034)
    for k in range(1, 5):
        loop(s, leg, -0.345 + 0.0914 * k, 0.007, 0.0035, PUFF_DARK, 20, 5)
    bellows(s, leg, -0.440, -0.345, 2, 0.006, (PUFF, PUFF))
    front = -0.75 if left else 0.75
    cloth(s, leg, patch_outline(front, -0.120, 0.085, 0.090, r), PUFF_DARK, off=0.026, thick=0.008, lining=NAVY, step=0.035)
    return s


def winter_calf(s, g):
    """Hosenbein vom Knie bis zum Stiefelrand."""
    pieces = [p for p in original("newshin%d1" % g) if max(q[2] for q in p[0]) < 0.15]
    leg = Wrap(pieces[:1])
    add_piece(s, pieces[0], PUFF_DARK)
    bellows(s, leg, -0.035, 0.050, 2, 0.006, (PUFF, PUFF))
    cloth(s, leg, band(-0.225, -0.030), PUFF, (), (), lambda a, y: 0.006 + 0.016 * abs(math.sin(PI * (y + 0.030) / 0.0975)) ** 0.6, 0.006, PUFF_DARK, PUFF_DARK, 0.034)
    loop(s, leg, -0.1275, 0.007, 0.0035, PUFF_DARK, 20, 5)
    return leg


def winter_shin(g, left):
    s = Shape("newshin%d1%s" % (g, "L" if left else ""))
    leg = winter_calf(s, g)
    # Brauner Stiefelschaft mit Pelzrand und Schnuerung
    cloth(s, leg, band(-0.375, -0.215), HIDE, (), [(band(-0.375, -0.345), HIDE_DARK)], 0.016, 0.010, HIDE_DARK, HIDE_DARK, 0.04)
    fur_band(s, leg, -0.215, 0.018, 0.019, 70 + g + 2 * left, 24, 0.030)
    for k in range(3):
        y = -0.262 - 0.032 * k
        for sign in (-1, 1):
            a, b = leg.at(sign * 0.30, y, 0.028), leg.at(-sign * 0.30, y - 0.026, 0.028)
            m = leg.at(0, y - 0.013, 0.031)
            s.tube([tuple(a), tuple(m), tuple(b)], 0.0040, FUR, 5)
            s.lathe(tuple(a), (math.sin(sign * 0.30), 0, math.cos(sign * 0.30)), [(-0.004, 0.007), (0.003, 0.007), (0.004, 0.003)], BRASS, 7)
    return s


def winter_foot(g, left):
    s = Shape("newfoot%d1%s" % (g, "L" if left else ""))
    pieces = [moved(p, ANKLE) for p in original("newshin%d1" % g) if max(q[2] for q in p[0]) >= 0.15]
    upper, sole = pieces[0], pieces[1]
    add_piece(s, upper, HIDE)
    add_piece(s, sole, lambda p: HIDE_DARK if p[1] < -0.045 else (214, 184, 140))
    boot = Wrap([upper], (0.0, 0.04))
    # Dunkle Zehenkappe mit Naht, Schnuerung ueber dem Spann
    cap = [(-0.95, -0.05), (0.95, -0.05), (0.76, 0.012), (0.33, 0.036), (-0.33, 0.036), (-0.76, 0.012)]
    cloth(s, boot, cap, HIDE_DARK, off=0.005, thick=0.006, lining=HIDE_DARK, edge=HIDE_DARK, step=0.03)
    stitches(s, boot, cap[2:], FUR, 0.012, 0.008, 0.014, 0.0020, False)
    for z in (0.060, 0.090, 0.120):
        for sign in (-1, 1):
            row = [_across(boot, z + (0.022 * i / 6 if sign > 0 else 0.022 - 0.022 * i / 6), -0.55 + 1.1 * i / 6) for i in range(7)]
            s.tube([tuple(p + Vector((0, 0.003, 0))) for p in row], 0.0040, FUR, 5)
    return s


def bare_shin(g, suit, left):
    """Unterschenkel ohne Stiefelschaft: Darueber sitzen die Sprungstiefel, siehe Player/Fernlicht.JumpBoots.cs."""
    s = Shape("bareshin%d%d%s" % (g, suit, "L" if left else ""))
    if suit:
        leg = winter_calf(s, g)
        cloth(s, leg, band(-0.345, -0.225), PUFF_DARK, off=0.004, thick=0.004, step=0.045)
        return s
    pieces = [p for p in original("newshin%d0" % g) if max(q[2] for q in p[0]) < 0.15]
    add_piece(s, pieces[0])
    leg = Wrap(pieces[:3])
    r = leg.radius
    add_piece(s, moved(pieces[1], 0.0, (0.93, 1, 0.93)), FLESH)
    outward = -PI / 2 if left else PI / 2
    outline = hem(-0.200, -0.030 if left else -0.060, 0.034, 10, 35 + g + 3 * left, upper=0.050)
    stripe = [(outward + x / r, y) for x, y in ((-0.020, -0.6), (0.020, -0.6), (0.020, 0.2), (-0.020, 0.2))]
    cloth(s, leg, outline, PANTS, (), [(stripe, MUSTARD)], 0.010, 0.006, (74, 34, 24), FRAY, 0.04)
    # Dicke Socke bis in den Stiefel
    cloth(s, leg, band(-0.345, -0.165), CREAM, (), [(band(-0.205, -0.190), TEAL)], 0.004, 0.005, FRAY, FRAY, 0.045)
    return s


# Kapuze: Form als Funktion von Winkel um die Blickachse (0 = oben) und Tiefe (0 = Oeffnung, 1 = Hinterkopf)
HOOD_Y, HOOD_FRONT, HOOD_DEPTH, HOOD_WIDE, HOOD_TALL = 0.030, 0.128, 0.520, 0.318, 0.366


def hood_reach(t):
    bend = t * PI / 2
    return (0.93 + 0.07 * math.sin(min(1, t * 2.2) * PI / 2)) * (math.cos(bend) ** 0.62 if t < 1 else 0)


def hood_shell(a, t, off=0.0):
    bend = t * PI / 2
    radius, low = hood_reach(t), 1.0 if math.cos(a) > 0 else 0.90
    z = HOOD_FRONT - HOOD_DEPTH * (math.sin(bend) ** 1.15)
    return Vector(((HOOD_WIDE + off) * radius * math.sin(a), HOOD_Y + (HOOD_TALL + off) * low * radius * math.cos(a), z - off * math.sin(bend)))


def winter_hood():
    """Weite Kapuze aus gestepptem Stoff mit dickem Pelzkranz. Sie sitzt hinter der Stirn, davor sieht man die Haare."""
    s = Shape("polarHood")
    around, ts = 36, [0, 0.07, 0.16, 0.27, 0.39, 0.51, 0.63, 0.75, 0.86, 0.95, 1.0]
    puffy = lambda a, t: 0.012 * abs(math.sin(PI * t * 4)) ** 0.7
    for i in range(around):
        a, b = 2 * PI * i / around, 2 * PI * (i + 1) / around
        for t0, t1 in zip(ts, ts[1:]):
            quad = [hood_shell(a, t0, puffy(a, t0)), hood_shell(b, t0, puffy(b, t0)), hood_shell(b, t1, puffy(b, t1)), hood_shell(a, t1, puffy(a, t1))]
            color = BLUE if t0 >= 0.39 else WHITE
            if t1 == 1.0:
                s.add([tuple(p) for p in quad[:3]], [(0, 1, 2)], color)
            else:
                s.add([tuple(p) for p in quad], [(0, 1, 2, 3)], color)
    angles = [2 * PI * i / around for i in range(around)]
    lining = [[tuple(hood_shell(a, min(t, 0.985)) * 0.965 + Vector((0, 0.0015, 0.004))) for a in angles] for t in ts]
    s.rings(lining, NAVY, caps=False)
    s.add(lining[-1], [tuple(range(around))], NAVY)
    # Pelzkranz: Wulst und drei Reihen Bueschel, die nach aussen und nach vorne stehen
    ring = lambda k, z: [(HOOD_WIDE * k * math.sin(t), HOOD_Y + HOOD_TALL * k * (math.cos(t) if math.cos(t) > 0 else 0.90 * math.cos(t)), z) for t in angles]
    s.hoop(ring(0.925, HOOD_FRONT + 0.006), (0, 0, 1), 0.030, FUR_DARK, 9)
    spots = []
    for row, (out, ahead, k) in enumerate(((1.0, 0.15, 0.965), (0.65, 0.85, 0.935), (-0.15, 1.0, 0.880))):
        for i in range(46):
            t = 2 * PI * (i + 0.33 * row) / 46
            c = math.cos(t) if math.cos(t) > 0 else 0.90 * math.cos(t)
            spots.append(((HOOD_WIDE * k * math.sin(t), HOOD_Y + HOOD_TALL * k * c, HOOD_FRONT + 0.008 + 0.016 * row), (out * math.sin(t), out * c, ahead)))
    tufts(s, spots, 0.062, 0.019, 80)
    # Kordeln mit Knebeln
    for side in (-1, 1):
        s.tube(arc((side * 0.190, -0.235, 0.175), (side * 0.165, -0.300, 0.205), (side * 0.115, -0.345, 0.200), 5), 0.0048, HIDE_DARK, 5)
        s.lathe((side * 0.115, -0.340, 0.200), (0, -1, 0), [(0, 0.007), (0.010, 0.011), (0.034, 0.011), (0.042, 0.005)], HIDE, 8)
    # Weicher Schal, der sich mit dem Kopf bewegt
    for y, rx, rz, z, thick, color in ((-0.196, 0.214, 0.178, 0.030, 0.034, FROST), (-0.246, 0.234, 0.192, 0.036, 0.036, BLUE), (-0.292, 0.224, 0.184, 0.032, 0.030, WHITE)):
        s.hoop([(rx * math.sin(t), y - 0.022 * max(0, math.cos(t)), z + rz * math.cos(t)) for t in (2 * PI * i / 26 for i in range(26))], (0, 1, 0), thick, color, 8)
    return s


def hood_hair(style):
    """Die gewaehlte Frisur unter der Kapuze: dasselbe Modell, nur so weit eingedrueckt, dass nichts durch den Stoff ragt."""
    s = Shape("locksHood%d" % style)
    for points, faces, colors in original("locks%d0" % style):
        fitted = []
        for x, y, z in points:
            deep = min(0.97, max(0.0, (HOOD_FRONT - z) / HOOD_DEPTH))
            t = math.asin(deep ** (1 / 1.15)) * 2 / PI
            room = hood_reach(t) * (0.93 if z < HOOD_FRONT - 0.03 else 0.86)
            low = 1.0 if y > HOOD_Y else 0.90
            size = math.hypot(x / HOOD_WIDE, (y - HOOD_Y) / (HOOD_TALL * low))
            if size > room:
                x, y = x * room / size, HOOD_Y + (y - HOOD_Y) * room / size
            fitted.append((x, y, max(z, HOOD_FRONT - HOOD_DEPTH * 0.965)))
        add_piece(s, (fitted, faces, colors))
    return s


def winter_rip(name, wrap, off, spots, dark=(16, 26, 54)):
    """Risse im Winteranzug: dunkler Spalt, aufgebogene Raender, hervorquellendes Futter."""
    s = Shape(name)
    lift = off if callable(off) else (lambda a, y: off)
    for k, (angle, y, width, height, seed, tilt) in enumerate(spots):
        rng = random.Random(seed)
        polygon = tear(angle, y, width, height, seed, wrap.radius, 13, tilt)
        cloth(s, wrap, polygon, dark, off=lambda a, h: lift(a, h) + 0.0035, thick=0, step=0.03)
        for i in range(len(polygon)):
            (x0, y0), (x1, y1) = polygon[i], polygon[(i + 1) % len(polygon)]
            mx, my = (x0 + x1) / 2, (y0 + y1) / 2
            ox, oy = angle + (mx - angle) * 1.32, y + (my - y) * 1.32
            a, b = wrap.at(x0, y0, lift(x0, y0) + 0.0035), wrap.at(x1, y1, lift(x1, y1) + 0.0035)
            c = wrap.at(ox, oy, lift(ox, oy) + rng.uniform(0.014, 0.026))
            s.add([tuple(a), tuple(b), tuple(c)], [(0, 1, 2)], WHITE if i % 3 else SKY)
        for i in range(5):  # Daunen
            t, d = rng.uniform(0, 2 * PI), rng.uniform(0, 0.28)
            x, h = angle + d * width * math.cos(t) / wrap.radius, y + d * height * math.sin(t)
            spot = wrap.at(x, h, lift(x, h) + 0.004)
            size = rng.uniform(0.008, 0.014)
            s.lathe(tuple(spot), (math.sin(x), 0.2, math.cos(x)), [(-0.004, size * 0.6), (0.004, size), (0.012, size * 0.5)], (240, 206, 120), 6)
        fringe(s, wrap, polygon, FROST, 3, 0.030, seed + 1, 0.022)
    return s


def build():
    shapes = [chest_gauge()]
    for g in (0, 1):
        shapes.append(start_jacket(g))
        shapes.append(winter_jacket(g))
        for left in (False, True):
            shapes += [f(g, left) for f in (start_upper, start_fore, start_thigh, start_shin, start_foot)]
            shapes += [f(g, left) for f in (winter_upper, winter_fore, winter_thigh, winter_shin, winter_foot)]
        arm = Wrap(original("newupper%d1" % g)[:1])
        shapes.append(winter_rip("sleeve%d" % g, arm, 0.012, [(2.3, -0.085, 0.075, 0.110, 5, 0.4), (0.7, -0.190, 0.055, 0.070, 6, -0.3)]))
        for left in (False, True):
            shapes += [bare_shin(g, suit, left) for suit in (0, 1)]
    shapes.append(winter_hood())
    shapes += [hood_hair(style) for style in (0, 1, 2, 4, 5)]  # 3 ist die Glatze
    _, body = winter_body(0)
    shapes.append(winter_rip("tear10", body, WINTER_PUFF, [(1.02, 0.235, 0.095, 0.120, 11, 0.5), (2.02, 0.150, 0.110, 0.080, 12, 0.2)]))
    shapes.append(winter_rip("tear11", body, WINTER_PUFF, [(-0.95, 0.260, 0.100, 0.130, 13, -0.4), (-2.05, 0.140, 0.120, 0.090, 14, -0.3)]))
    shapes.append(winter_rip("tear12", body, WINTER_PUFF, [(0.42, 0.140, 0.120, 0.080, 15, 0.1), (-2.10, 0.330, 0.110, 0.130, 16, 0.3), (2.12, 0.300, 0.100, 0.130, 17, -0.4)]))
    return shapes
