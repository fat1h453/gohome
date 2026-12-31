"""Baut Stationen und Luxus der befahrbaren Stadt und die Kleinteile fuer den tristen Schrottplatz: CityModels.bytes.

blender --background --factory-startup --python-exit-code 3 --python Blender/build_city.py
Optional hinter "--": anderer Zielpfad.

Formen und Farben kommen aus build_highway.py (Plain = schlicht und billig, Car = weich schattiert). Die Stadt selbst
(cityCore) steht dort. Ursprung am Boden in der Mitte, wenn nichts anderes dabeisteht. x = rechts, y = oben, z = vorne, Meter.
Fernmodelle mit "~": washArch, boutique und parkTower werden groeber gebaut, luxLimo wird reduziert.
yardPuddle und yardWeed heissen nicht puddle und tumbleweed, denn diese Namen gehoeren schon Modellen der Insel.
"""
import os

HOME = os.path.dirname(os.path.abspath(__file__))
with open(os.path.join(HOME, "build_highway.py"), encoding="utf-8") as road:
    exec(compile(road.read().split("\n\ncar_hood()\n")[0], "build_highway.py", "exec"))

FUEL, FUELLIGHT = (0.98, 0.62, 0.12), (1.0, 0.80, 0.34)
PEARL, BLUSH, LILAC, CARPET = rgb(244, 236, 222), rgb(242, 178, 176), rgb(186, 160, 206), rgb(188, 24, 44)
IRON = rgb(104, 92, 86)
# Masse, die auch das Spiel kennt
ARM, JOINT = 7.6, 1.1  # Schranke: Laenge, Hoehe des Gelenks
WASH_HALF, WASH_HIGH, WASH_DEEP = 3.0, 4.5, 4.0
FLOORS, ROOF, SHAFT, DECK = (3.9, 7.1, 10.3), 13.5, 3.0, 6.2  # Parkturm: Etagen, Dach, Radius von Schacht und Etage
LIMO_EYE = (0.60, 0.64, 3.28)
LAMP_AT, HUB_AT = (0.98, 3.02, 0.06), (0.0, 6.55, 0.75)


# ---------------------------------------------------------------- Stadttor

def barrier():
    """Schrankenarm nach +x, das Gelenk liegt im Ursprung und dreht um z."""
    arm = Plain("cityBarrier", 0.02)
    high = lambda x: 0.105 - 0.045 * x / ARM
    cuts = [0.12 + (ARM - 0.12) * k / 12 for k in range(13)]
    for k, (a, b) in enumerate(zip(cuts, cuts[1:])):
        p, q, d = high(a), high(b), 0.045
        tone = CARPET if k % 2 else PEARL
        ring = lambda x, h: [(x, -h, -d), (x, h, -d), (x, h, d), (x, -h, d)]
        r, s = ring(a, p), ring(b, q)
        for i in range(4):
            arm.face([r[i], r[(i + 1) % 4], s[(i + 1) % 4], s[i]], GOLD if i == 1 else tone)
        if k == 11:
            arm.face(s, GOLD)
        if k % 2:  # kleine Lichter an der Unterkante
            x = (a + b) / 2
            arm.ball((x, -(p + q) / 2 - 0.02, 0), (0.05, 0.035, 0.05), HOT, 6, 4)
    arm.lathe((0, 0, -0.13), (0, 0, 1), [(0, 0, GOLD), (0, 0.17, GOLD), (0.03, 0.20, GOLD), (0.23, 0.20, DEEPGOLD), (0.26, 0.17, GOLD), (0.26, 0, GOLD)], 16)
    arm.block((-0.34, 0, 0), (0.50, 0.13, 0.08), GOLD, floor=True)
    arm.block((-0.62, 0, 0), (0.26, 0.34, 0.20), WINE, GOLD, floor=True)


def barrier_post():
    """Gabel fuer das Gelenk in 1.1 m Hoehe. Der Schlitz zwischen den Wangen laesst das Gegengewicht durch."""
    post = Plain("barrierPost", 0.02)
    post.block((0, 0.09, 0), (0.95, 0.18, 0.80), MARBLE)
    post.block((0, 0.22, 0), (0.80, 0.08, 0.66), GOLD)
    for s in SIDES:
        low, top = rect(0, s * 0.235, 0.30, 0.085), rect(0, s * 0.235, 0.20, 0.075)
        post.prism(low, top, 0.26, 1.26, mix(WINE, INK, 0.25), WINE, GOLD)
        post.lathe((0, JOINT, s * 0.31), (0, 0, s), [(0, 0.15, GOLD), (0.03, 0.14, GOLD), (0.05, 0.07, HOT), (0.07, 0, HOT)], 14)
        post.turned((0, 1.26, s * 0.235), [(0, 0.05, GOLD), (0.05, 0.05, GOLD), (0.07, 0.10, HOT), (0.17, 0.10, HOT), (0.25, 0, GOLD)], 8)


def red_carpet():
    """1 m lang, wird im Spiel in z gestreckt. Deshalb ohne Muster entlang z."""
    rug = Plain("redCarpet", 0.0)
    cuts = [-3.0, -2.96, -2.82, -2.74, -2.62, 2.62, 2.74, 2.82, 2.96, 3.0]
    tones = [DEEPGOLD, GOLD, CARPET, GOLD, CARPET, GOLD, CARPET, GOLD, DEEPGOLD]
    at = lambda x: 0.0 if abs(x) == 3 else 0.02
    for a, b, tone in zip(cuts, cuts[1:], tones):
        rug.face([(a, at(a), 0), (b, at(b), 0), (b, at(b), 1), (a, at(a), 1)], tone)
        for z in (0, 1):
            rug.face([(a, 0, z), (b, 0, z), (b, at(b), z), (a, at(a), z)], mix(tone, INK, 0.3))


def drone():
    """Konfettidrohne, Unterkante der Kanone bei y = 0, Blick nach +z."""
    bot = Plain("drone", 0.02)
    bot.ball((0, 0.24, 0), (0.15, 0.10, 0.19), lambda d: GOLD if abs(d.y) < 0.18 else PEARL, 12, 8)
    bot.ball((0, 0.25, 0.13), (0.09, 0.05, 0.075), GLOW, 9, 6)
    for sx in SIDES:
        for sz in SIDES:
            c = (sx * 0.255, 0.32, sz * 0.255)
            bot.tube([(sx * 0.09, 0.26, sz * 0.10), (c[0], 0.29, c[2])], [0.025, 0.018], DEEPGOLD, 5)
            bot.torus(c, (0, 1, 0), 0.135, 0.012, GOLD, 14, 4)
            bot.lathe((c[0], 0.27, c[2]), (0, 1, 0), [(0, 0, WINE), (0, 0.028, WINE), (0.07, 0.024, WINE), (0.08, 0, WINE)], 7)
            for k in range(3):
                a = TAU * k / 3 + sx * sz * 0.5
                e, w = Vector((math.cos(a), 0, math.sin(a))), Vector((-math.sin(a), 0.25, math.cos(a))) * 0.018
                p = Vector((c[0], 0.335, c[2]))
                bot.face([p - w, p + e * 0.12 - w, p + e * 0.12 + w, p + w], PEARL)
    # Trichter fuer das Konfetti
    bot.lathe((0, 0.16, 0), (0, -1, 0), [(0, 0.05, WINE), (0.04, 0.05, WINE), (0.05, 0.06, GOLD), (0.16, 0.10, PINK), (0.16, 0.085, WINE), (0.06, 0, WINE)], 10)


def confetti():
    leaf = Plain("confetti", 0.0)  # Ursprung in der Mitte, damit es taumeln kann
    for k, tone in enumerate((PINK, HOT, (0.24, 0.72, 0.86), (0.98, 0.52, 0.24))):
        x0, x1 = -0.05 + 0.025 * k, -0.025 + 0.025 * k
        lift = lambda x: 5.0 * x * x - 0.006
        leaf.face([(x0, lift(x0), -0.03), (x1, lift(x1), -0.03), (x1, lift(x1), 0.03), (x0, lift(x0), 0.03)], tone)


# ---------------------------------------------------------------- Waschpalast

def wash_arch():
    """Durchfahrt entlang z. Frei bleibt |x| < 3, y < 4.5 auf der ganzen Laenge."""
    hall = Plain("washArch", 0.02)
    w, h, d = WASH_HALF, WASH_HIGH, WASH_DEEP
    TILE, WATER = rgb(214, 238, 236), rgb(70, 178, 190)
    inner = [(w, 0), (w, h), (w * 0.80, h + 0.55), (w * 0.42, h + 0.85), (0, h + 0.95)]
    outer = [(4.6, 0), (4.6, 5.0), (3.9, 6.3), (2.0, 7.0), (0, 7.2)]
    if not FAR:  # runder Bogen: zwischen den Eckpunkten weich nachgeteilt, die lichte Weite bleibt
        def smooth_(line, first):
            out = line[:first]
            for i in range(first, len(line) - 1):
                p0, p1, p2 = line[max(i - 1, 0)], line[i], line[i + 1]
                p3 = line[i + 2] if i + 2 < len(line) else (-line[i][0], line[i][1])
                for q in range(3):
                    t = q / 3
                    out.append(tuple(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - e) * t * t + (3 * b - a - 3 * c + e) * t ** 3) for a, b, c, e in zip(p0, p1, p2, p3)))
            return out + [line[-1]]
        inner, outer = smooth_(inner, 1), smooth_(outer, 1)
    inner += [(-x, y) for x, y in reversed(inner[:-1])]
    outer += [(-x, y) for x, y in reversed(outer[:-1])]
    parts = LOW_POLY(8, 1)
    for (a, b), (p, q) in zip(zip(inner, inner[1:]), zip(outer, outer[1:])):
        for z in (-d, d):
            hall.face([(*a, z), (*b, z), (*q, z), (*p, z)], MARBLE)
        for k in range(parts):  # gestreifte Kacheln innen
            z0, z1 = -d + 2 * d * k / parts, -d + 2 * d * (k + 1) / parts
            hall.face([(*a, z0), (*b, z0), (*b, z1), (*a, z1)], WATER if k % 2 else TILE)
        hall.face([(*p, -d), (*q, -d), (*q, d), (*p, d)], mix(WATER, MARBLE, 0.25) if p[1] > 4.9 or q[1] > 4.9 else MARBLE)
    off = lambda p, r: (p[0] + (r if p[0] > 0.01 else -r if p[0] < -0.01 else 0) * (1 if p[1] <= h else 0.75), p[1] + (0 if p[1] < h else r * 0.75))
    for s in SIDES:
        for r0, r1, e, tone in ((0.0, 0.34, 0.05, GOLD), (0.34, 0.52, 0.08, GLOW)):
            for a, b in zip(inner, inner[1:]):
                hall.face([(*off(a, r0), s * (d + e)), (*off(b, r0), s * (d + e)), (*off(b, r1), s * (d + e)), (*off(a, r1), s * (d + e))], tone)
        # Goldener Tropfen ueber der Einfahrt
        drop = [(0, 7.05), (0.42, 6.35), (0.40, 6.05), (0, 5.80), (-0.40, 6.05), (-0.42, 6.35)]
        hall.face([(x, y, s * (d + 0.10)) for x, y in drop], GOLD)
        hall.face([(x * 0.62, 6.32 + (y - 6.32) * 0.62, s * (d + 0.13)) for x, y in drop], GLOW)
        # Bullaugen und Fussleiste aussen
        for z in (0,) if FAR else (-2.4, 0, 2.4):
            hall.lathe((s * 4.6, 2.7, z), (s, 0, 0), [(0, 0.85, GOLD), (0.10, 0.80, GOLD), (0.08, 0.62, SHINE_GLASS), (0.14, 0, GLOW)], LOW_POLY(14, 8))
        hall.block((s * 4.66, 0.2, 0), (0.14, 0.4, 2 * d + 0.1), GOLD)
        if FAR:
            continue
        for z in (-2.5, 0.5, 3.5):  # Duesenrohre mit Lichtpunkten, flach an der Wand
            hall.block((s * (w + 0.01), h / 2, z), (0.04, h, 0.14), GOLD)
            for y in (1.0, 2.2, 3.4):
                hall.block((s * w, y, z), (0.04, 0.16, 0.16), GLOW)
    for z in (0,) if FAR else (-2.7, 0, 2.7):  # Lichtleisten an der Decke
        hall.face([(-1.0, h + 0.80, z - 0.25), (1.0, h + 0.80, z - 0.25), (1.0, h + 0.80, z + 0.25), (-1.0, h + 0.80, z + 0.25)], HOT)
    if not FAR:  # Eckpfeiler, Gesims, Laternen und Tropfenbilder an den Flanken
        for s in SIDES:
            for z in (-1.2, 1.2):
                hall.block((s * 4.66, 2.6, z), (0.16, 4.7, 0.30), MARBLE)
                hall.block((s * 4.70, 4.86, z), (0.22, 0.24, 0.46), GOLD, floor=True)
                hall.block((s * 4.70, 0.58, z), (0.22, 0.36, 0.42), GOLD)
            hall.block((s * 4.64, 5.06, 0), (0.24, 0.18, 2 * d + 0.12), GOLD, floor=True)
            hall.block((s * 4.68, 4.90, 0), (0.08, 0.06, 2 * d), GLOW, floor=True)
            for z in (-2.4, 0, 2.4):
                city_emblem(hall, (s * 4.77, 2.7, z), (0, 0, 1), (0, 1, 0), 0.40, 3, WHITE)
            for e in SIDES:
                x, z = s * 4.05, e * (d + 0.10)
                hall.tube([(x, 3.55, z), (x, 3.40, z + e * 0.32), (x, 3.62, z + e * 0.44)], 0.04, GOLD, 5)
                hall.turned((x, 3.62, z + e * 0.44), [(0, 0.07, GOLD), (0.04, 0.15, HOT), (0.42, 0.21, HOT), (0.45, 0.27, GOLD), (0.62, 0.10, DEEPGOLD), (0.80, 0, GOLD)], 7)
    # Schaumkrone auf dem Dach
    rng = random.Random(9)
    for k in range(LOW_POLY(15, 6)):
        a, r = 2.4 * k, 0.45 + 0.55 * rng.random()
        x, z = 3.0 * math.sin(a) * math.sqrt(rng.random()), 3.3 * math.cos(a) * math.sqrt(rng.random())
        hall.ball((x, 7.05 - 0.05 * x * x + r * 0.35, z), r, (WHITE, rgb(214, 240, 244), BLUSH)[k % 3], LOW_POLY(13, 6), LOW_POLY(9, 4))
    dome(hall, 0, 7.1, 0, 1.5, 1.7, 14)
    spire(hall, 0, 8.7, 0, 1.6, 0.18)


def wash_brush():
    """Buerstenwalze, dreht um y, Ursprung unten in der Achse."""
    brush = Plain("washBrush", 0.02)
    seg, rows, tones = 24, 9, (PINK, PEARL, rgb(60, 176, 192), PEARL)
    at = lambda k, j: Vector(((0.60 if k % 2 else 0.46) * (0.90 if j in (0, rows) else 1) * math.cos(TAU * (k + 0.8 * j) / seg), 0.15 + 2.7 * j / rows, (0.60 if k % 2 else 0.46) * (0.90 if j in (0, rows) else 1) * math.sin(TAU * (k + 0.8 * j) / seg)))
    for j in range(rows):
        for k in range(seg):
            brush.face([at(k, j), at(k + 1, j), at(k + 1, j + 1), at(k, j + 1)], tones[k // 2 * 4 // 12 % 4])
    for j, y in ((0, 0.12), (rows, 2.88)):
        for k in range(seg):
            brush.face([at(k, j), at(k + 1, j), (0, y, 0)], DEEPGOLD)
    brush.turned((0, 0, 0), [(0, 0, GOLD), (0, 0.16, GOLD), (0.06, 0.16, GOLD), (0.10, 0.08, GOLD), (0.16, 0.08, GOLD)], 10)
    brush.turned((0, 2.84, 0), [(0, 0.08, GOLD), (0.06, 0.08, GOLD), (0.08, 0.14, GOLD), (0.16, 0.14, GOLD), (0.16, 0, GOLD)], 10)


def foam():
    puff = Plain("foam", 0.0)  # Ursprung in der Mitte, rund 0.35 m breit
    for c, r, tone in (((0, 0, 0), 0.13, WHITE), ((0.11, 0.03, 0.04), 0.085, rgb(222, 242, 248)), ((-0.09, 0.05, -0.05), 0.095, WHITE), ((-0.02, 0.10, 0.06), 0.075, rgb(238, 232, 248))):
        puff.ball(c, r, tone, 7, 4)


def polish_bot():
    """Politurroboter auf Raedern, die Scheibe zeigt nach +z und dreht um z."""
    bot = Car("polishBot")
    bot.grain = 0.075
    bot.lathe((0, 0, 0), (0, 1, 0), [(0.09, 0, COAL), (0.09, 0.24, COAL), (0.13, 0.29, GOLD), (0.19, 0.29, GOLD), (0.21, 0.27, PEARL), (0.46, 0.25, PEARL), (0.48, 0.255, TEAL), (0.56, 0.245, TEAL), (0.58, 0.22, PEARL), (0.70, 0.17, PEARL), (0.76, 0.09, GOLD), (0.78, 0, GOLD)], 20)
    for x in SIDES:
        for z in SIDES:
            bot.lathe((x * 0.20, 0.10, z * 0.17), (x, 0, 0), [(0, 0, COAL), (0, 0.10, RUBBER), (0.09, 0.10, RUBBER), (0.10, 0.06, GOLD), (0.115, 0, GOLD)], 12)
    bot.port((0, 0.62, 0.185), (0, 0.35, 1), 0.065)
    bot.tube([(0, 0.74, 0), (0, 0.94, -0.02)], 0.010, CHROME, 5)
    bot.ball((0, 0.97, -0.02), 0.035, HOT, 8, 6)
    # Arm mit weicher Scheibe
    bot.ball((0, 0.40, 0.25), 0.07, GOLD, 9, 6)
    bot.tube([(0, 0.40, 0.25), (0, 0.48, 0.40), (0, 0.42, 0.54)], 0.035, CHROME, 8)
    bot.lathe((0, 0.42, 0.52), (0, 0, 1), [(0, 0, GOLD), (0, 0.07, GOLD), (0.04, 0.09, GOLD), (0.05, 0.22, TEAL), (0.08, 0.25, PEARL), (0.13, 0.24, PEARL), (0.16, 0.17, PEARL), (0.165, 0, BLUSH)], 20)
    for s in SIDES:  # Tuch und Spruehflasche an den Seiten
        bot.box((s * 0.27, 0.36, -0.02), (0.05, 0.16, 0.14), BLUSH if s > 0 else FUELLIGHT)


# ---------------------------------------------------------------- Sprit-Brunnen

def fuel_fountain():
    """Becken Radius 5, Rand 0.4 hoch, Spiegel auf 0.26. Autos baden zwischen Radius 1.8 und 4.4, Schale darueber ab 1.6 m."""
    well = Plain("fuelFountain", 0.02)
    n = 32
    well.turned((0, 0, 0), [(0, 5.0, MARBLE), (0.10, 5.0, GOLD), (0.14, 4.94, MARBLE), (0.30, 4.94, GOLD), (0.40, 4.98, GOLD), (0.40, 4.62, DEEPGOLD), (0.26, 4.56, DEEPGOLD)], n)
    for r0, r1, a, b in ((4.56, 4.1, FUEL, FUELLIGHT), (4.1, 3.2, FUELLIGHT, FUEL), (3.2, 2.2, FUEL, FUELLIGHT), (2.2, 1.2, FUELLIGHT, FUEL), (1.2, 0.5, FUEL, FUELLIGHT)):
        for k in range(n):  # weiche Ringwellen
            at = lambda i, r: (r * math.cos(TAU * i / n), 0.26, r * math.sin(TAU * i / n))
            well.face([at(k, r0), at(k + 1, r0), at(k + 1, r1), at(k, r1)], [a, a, b, b])
    for k in range(16):  # Lichter in der Beckenwand
        a = TAU * (k + 0.5) / 16
        e, u = Vector((math.cos(a), 0, math.sin(a))), Vector((-math.sin(a), 0, math.cos(a)))
        c = e * 4.95 + Vector((0, 0.22, 0))
        well.face([c - u * 0.22 - Vector((0, 0.05, 0)), c + u * 0.22 - Vector((0, 0.05, 0)), c + u * 0.22 + Vector((0, 0.05, 0)), c - u * 0.22 + Vector((0, 0.05, 0))], HOT)
    well.turned((0, 0.26, 0), [(0, 0.62, GOLD), (0.16, 0.60, GOLD), (0.26, 0.36, DEEPGOLD), (1.0, 0.24, GOLD), (1.36, 0.34, GOLD), (1.62, 1.10, DEEPGOLD), (1.86, 1.50, GOLD), (1.94, 1.50, GOLD), (1.90, 1.36, FUELLIGHT), (1.86, 0.26, FUEL)], 20)
    well.turned((0, 2.1, 0), [(0, 0.24, GOLD), (0.55, 0.16, GOLD), (0.80, 0.24, GOLD), (0.98, 0.62, DEEPGOLD), (1.14, 0.84, GOLD), (1.20, 0.84, GOLD), (1.16, 0.74, FUELLIGHT), (1.14, 0.14, FUEL)], 16)
    well.turned((0, 3.2, 0), [(0, 0.14, GOLD), (0.24, 0.10, GOLD), (0.40, 0.24, GOLD), (0.62, 0.30, HOT), (0.86, 0.20, GOLD), (1.25, 0, GOLD)], 10)  # Tropfen


def fuel_jet():
    jet = Plain("fuelJet", 0.0)
    n, rows = 8, [(0, 0.07), (0.12, 0.055), (0.45, 0.05), (0.68, 0.075), (0.84, 0.10), (0.95, 0.07), (1.0, 0)]
    for (h0, r0), (h1, r1) in zip(rows, rows[1:]):
        for k in range(n):
            at = lambda i, h, r: (r * math.cos(TAU * i / n + h * 1.4), h, r * math.sin(TAU * i / n + h * 1.4))
            jet.face([at(k, h0, r0), at(k + 1, h0, r0), at(k + 1, h1, r1), at(k, h1, r1)], FUELLIGHT if k % 2 else FUEL)


# ---------------------------------------------------------------- Teile-Boutique

def low_rim(shop, c, r, tone):
    """Ausgestellte Felge mit Reifen, Schauseite nach +x."""
    if FAR:
        shop.lathe(c, (1, 0, 0), [(-0.1, r, COAL), (0.10, r, COAL), (0.12, r * 0.70, tone), (0.10, 0, CHROME)], 8)
        return
    shop.lathe(c, (1, 0, 0), [(-0.12, r * 0.7, COAL), (-0.12, r * 0.95, COAL), (0, r, RUBBER), (0.12, r * 0.95, RUBBER), (0.14, r * 0.74, PEARL), (0.13, r * 0.66, tone), (0.02, r * 0.60, COAL), (0.02, 0, COAL)], 16)
    for k in range(6):
        a = TAU * k / 6 + 0.3
        e = Vector((0, math.sin(a), math.cos(a)))
        shop.tube([Vector(c) + Vector((0.10, 0, 0)), Vector(c) + e * r * 0.68 + Vector((0.09, 0, 0))], [r * 0.10, r * 0.065], tone, 4)
    shop.lathe(c, (1, 0, 0), [(0.08, r * 0.17, GOLD), (0.15, r * 0.14, GOLD), (0.17, 0, GOLD)], 8)


def city_awning_side(shop, x, z, s):
    """Kleines Vordach ueber einem Feld der Seitenwand."""
    for k in range(5):
        a, b = x - 1.0 + 0.4 * k, x - 0.6 + 0.4 * k
        tone = PEARL if k % 2 else WINE
        shop.face([(a, 4.62, z), (b, 4.62, z), (b, 4.30, z + s * 0.62), (a, 4.30, z + s * 0.62)], tone)
        shop.face([(a, 4.30, z + s * 0.62), (b, 4.30, z + s * 0.62), ((a + b) / 2, 4.10, z + s * 0.62)], GOLD)


def boutique():
    """Schauseite nach +x, Grundflaeche x -4..4, z -7..7."""
    shop = Plain("boutique", 0.02)
    wall, dark = mix(ROSE, MARBLE, 0.35), mix(WINE, INK, 0.2)
    shop.block((0, 0.12, 0), (8, 0.24, 14), MARBLE, GOLD)
    shop.block((-0.95, 2.82, 0), (6.1, 5.16, 13.9), wall)
    for z, w in ((-6.65, 0.7), (-1.8, 0.8), (1.8, 0.8), (6.65, 0.7)):
        shop.block((3.05, 2.22, z), (1.9, 3.96, w), MARBLE)
        shop.block((3.05, 0.42, z), (1.98, 0.36, w + 0.08), GOLD)
        shop.block((3.05, 4.05, z), (1.98, 0.30, w + 0.08), GOLD)
    shop.block((3.03, 4.80, 0), (1.94, 1.2, 14), MARBLE, floor=True)
    for s in SIDES:
        # Schaufenster: helle Rueckwand, Podeste und Felgen auf goldenen Staendern
        shop.face([(2.13, 0.24, s * 2.2), (2.13, 0.24, s * 6.3), (2.13, 4.2, s * 6.3), (2.13, 4.2, s * 2.2)], AMBER)
        shop.block((3.0, 0.50, s * 4.25), (1.5, 0.52, 4.0), dark, WINE)
        shop.face([(2.4, 4.19, s * 2.3), (2.4, 4.19, s * 6.2), (3.7, 4.19, s * 6.2), (3.7, 4.19, s * 2.3)], HOT)
        for k, (z, y, r) in enumerate(((2.95, 1.75, 0.52), (4.25, 2.45, 0.72), (5.55, 1.75, 0.52))):
            shop.turned((3.0, 0.76, s * z), [(0, 0.30, GOLD), (0.05, 0.28, GOLD), (0.08, 0.05, GOLD), (y - 0.76 - r, 0.05, GOLD)], LOW_POLY(8, 4))
            low_rim(shop, (3.0, y, s * z), r, (CHROME, GOLD, PINK)[(k + (s > 0)) % 3])
        # Gestreifte Markise
        for k in range(LOW_POLY(8, 2)):
            n = LOW_POLY(8, 2)
            a, b = s * (2.1 + 4.4 * k / n), s * (2.1 + 4.4 * (k + 1) / n)
            shop.face([(4.02, 4.75, a), (4.02, 4.75, b), (4.75, 4.15, b), (4.75, 4.15, a)], PEARL if k % 2 else WINE)
            shop.face([(4.75, 4.15, a), (4.75, 4.15, b), (4.75, 3.95, (a + b) / 2)], GOLD)
        # Seitenwand: goldene Felder mit Licht
        for x in (-2.7, 0.2):
            z = s * 6.96
            shop.face([(x - 0.9, 1.0, z), (x + 0.9, 1.0, z), (x + 0.9, 4.2, z), (x - 0.9, 4.2, z)], GOLD)
            shop.face([(x - 0.75, 1.15, z + s * 0.03), (x + 0.75, 1.15, z + s * 0.03), (x + 0.75, 4.05, z + s * 0.03), (x - 0.75, 4.05, z + s * 0.03)], AMBER)
            if FAR:
                continue
            city_emblem(shop, (x, 2.75, z + s * 0.05), (1, 0, 0), (0, 1, 0), 0.52, 0 if x < 0 else 5, DEEPGOLD)
            for x0, x1, y0, y1 in ((-0.75, 0.75, 3.55, 3.62), (-0.75, 0.75, 1.80, 1.87), (-0.035, 0.035, 1.15, 1.80), (-0.035, 0.035, 3.62, 4.05)):
                shop.face([(x + x0, y0, z + s * 0.045), (x + x1, y0, z + s * 0.045), (x + x1, y1, z + s * 0.045), (x + x0, y1, z + s * 0.045)], GOLD)
            city_awning_side(shop, x, s * 6.98, s)
    # Eingang: Fluegeltuer im Bogen
    n = LOW_POLY(8, 4)
    arch = [(1.25, 0.24)] + [(1.25 * math.cos(PI * k / n), 2.7 + 1.05 * math.sin(PI * k / n)) for k in range(n + 1)] + [(-1.25, 0.24)]
    shop.face([(2.14, y, z) for z, y in arch], GOLD)
    shop.face([(2.17, 0.24 + (y - 0.24) * 0.93, z * 0.88) for z, y in arch], OCEAN)
    shop.face([(2.20, 0.24, -0.05), (2.20, 0.24, 0.05), (2.20, 3.5, 0.05), (2.20, 3.5, -0.05)], GOLD)
    for s in SIDES:
        shop.block((2.24, 1.5, s * 0.18), (0.08, 0.7, 0.07), HOT)
    # Dachkante, Giebel mit grosser Felge, Kuppel
    ring = [(-4, -7), (4, -7), (4, 7), (-4, 7)]
    band(shop, ring, 5.4, 0.35, 0.15, GOLD)
    band(shop, ring, 5.1, 0.12, 0.10, GLOW)
    crest = [(3.9, 5.7, 2.0 * math.cos(PI * k / 10), 2.3 * math.sin(PI * k / 10)) for k in range(11)]
    for x in (3.35, 3.9):
        shop.face([(x, y + h, z) for _, y, z, h in crest], MARBLE)
    for (_, y, z, h), (_, y1, z1, h1) in zip(crest, crest[1:]):
        shop.face([(3.35, y + h, z), (3.95, y + h, z), (3.95, y1 + h1, z1), (3.35, y1 + h1, z1)], GOLD)
    low_rim(shop, (3.98, 6.75, 0), 0.85, GOLD)
    shop.turned((-1.2, 5.7, 0), [(0, 2.7, MARBLE), (0.7, 2.7, GOLD), (0.8, 2.5, GOLD)], LOW_POLY(16, 8))
    dome(shop, -1.2, 6.5, 0, 2.5, 2.1, 16)
    spire(shop, -1.2, 8.5, 0, 1.7, 0.22)


def grip_arm():
    """Greifarm, Drehgelenk im Ursprung, haengt nach -y bis -2.5."""
    arm = Car("gripArm")
    arm.grain = 0.10
    arm.lathe((-0.17, 0, 0), (1, 0, 0), [(0, 0, GOLD), (0, 0.13, GOLD), (0.04, 0.17, GOLD), (0.30, 0.17, GOLD), (0.34, 0.13, GOLD), (0.34, 0, GOLD)], 16)
    arm.tube([(0, 0, 0), (0, -0.55, 0.10), (0, -1.10, 0)], [0.10, 0.115, 0.085], PEARL, 10)
    arm.tube([(0.10, -0.12, 0.05), (0.14, -0.60, 0.20), (0.09, -1.05, 0.06)], 0.022, TEAL, 6)
    arm.lathe((-0.13, -1.10, 0), (1, 0, 0), [(0, 0, GOLD), (0, 0.10, GOLD), (0.04, 0.13, GOLD), (0.22, 0.13, GOLD), (0.26, 0.10, GOLD), (0.26, 0, GOLD)], 14)
    arm.tube([(0, -1.10, 0), (0, -1.45, -0.05), (0, -1.86, 0)], [0.075, 0.085, 0.065], PEARL, 10)
    arm.lathe((0, -1.82, 0), (0, -1, 0), [(0, 0.07, GOLD), (0.03, 0.13, GOLD), (0.12, 0.14, GOLD), (0.15, 0.10, GLOW), (0.17, 0, GLOW)], 16)
    for k in range(3):
        a = TAU * k / 3 + 0.5
        e = Vector((math.cos(a), 0, math.sin(a)))
        arm.tube([e * 0.10 + Vector((0, -1.90, 0)), e * 0.27 + Vector((0, -2.06, 0)), e * 0.27 + Vector((0, -2.30, 0)), e * 0.13 + Vector((0, -2.48, 0))], [0.045, 0.05, 0.04, 0.03], CHROME, 8)
        arm.ball(e * 0.14 + Vector((0, -2.45, 0)), 0.05, BLUSH, 8, 6)  # weiche Fingerkuppen


def rim_wheel(car, c, r, w, sides=SIDES, seg=24, spokes=10, tone=CHROME):
    """Makelloses Rad, Achse x. w: halbe Breite, sides: Seiten mit Speichen."""
    walls = [(-0.70, 0.66), (-0.98, 0.76), (-0.92, 0.93), (-0.50, 1.0), (0.50, 1.0), (0.92, 0.93), (0.98, 0.76), (0.70, 0.66)]
    car.lathe(c, (1, 0, 0), [(a * w, q * r, RUBBER) for a, q in walls], seg)
    car.lathe(c, (1, 0, 0), [(-0.55 * w, 0.60 * r, tone), (0.55 * w, 0.60 * r, tone)], seg)
    car.lathe(c, (1, 0, 0), [(-0.03, 0, COAL), (-0.03, 0.46 * r, STEEL), (0.03, 0.46 * r, STEEL), (0.03, 0, COAL)], seg)
    for s in sides:
        car.lathe(c, (s, 0, 0), [(0.70 * w, 0.68 * r, GOLD), (0.95 * w, 0.655 * r, GOLD), (0.90 * w, 0.60 * r, tone), (0.55 * w, 0.58 * r, tone)], seg)
        for k in range(spokes):
            a = TAU * k / spokes
            e, u = Vector((0, math.sin(a), math.cos(a))), Vector((0, math.cos(a), -math.sin(a)))
            hub_, out = Vector(c) + Vector((s * w * 0.88, 0, 0)) + e * r * 0.12, Vector(c) + Vector((s * w * 0.78, 0, 0)) + e * r * 0.61
            back = Vector((-s * w * 0.28, 0, 0))
            p, q = [hub_ - u * r * 0.032, hub_ + u * r * 0.032], [out - u * r * 0.055, out + u * r * 0.055]
            car.raw([p[0], p[1], q[1], q[0]], tone)
            for i in (0, 1):
                car.raw([p[i], q[i], q[i] + back, p[i] + back], tone)
        car.lathe(c, (s, 0, 0), [(0.55 * w, 0.17 * r, tone), (0.96 * w, 0.16 * r, GOLD), (1.04 * w, 0.10 * r, GOLD), (1.06 * w, 0, CARPET)], 12)


def lux_rim():
    """Felge mit Reifen, Achse x, Ursprung in der Mitte."""
    car = Car("luxRim")
    car.grain = 0.05
    rim_wheel(car, (0, 0, 0), 0.40, 0.13, seg=26)


def gantry():
    """Tragportal fuer Greifarme und Massagehaende: Pfosten bei z = +-3, Traeger entlang z mit Unterkante y = 1.

    Das Spiel streckt es in y auf 3.4 bis 4.3. Alle Hoehen sind deshalb flach gehalten. Unter dem Traeger ist |z| < 2.75 frei."""
    frame = Plain("cityGantry", 0.02)
    for s in SIDES:
        frame.turned((0, 0, s * 3), [(0, 0.24, GOLD), (0.02, 0.24, GOLD), (0.03, 0.17, GOLD), (0.05, 0.10, GOLD), (0.05, 0.085, PEARL), (0.94, 0.07, PEARL), (0.95, 0.12, GOLD), (1.0, 0.15, GOLD)], 12)
        for y in (0.30, 0.62):
            frame.turned((0, y, s * 3), [(0, 0.08, GOLD), (0.004, 0.10, GOLD), (0.016, 0.10, GOLD), (0.020, 0.08, GOLD)], 12)
        frame.turned((0, 1.07, s * 3), [(0, 0.12, GOLD), (0.01, 0.13, HOT), (0.03, 0.09, HOT), (0.045, 0, GOLD)], 10)
    frame.block((0, 1.008, 0), (0.26, 0.016, 6.36), GOLD, floor=True)
    frame.block((0, 1.036, 0), (0.20, 0.040, 6.30), PEARL)
    frame.block((0, 1.063, 0), (0.26, 0.014, 6.36), GOLD, floor=True)
    for s in SIDES:  # Lichtlinie auf beiden Seiten
        frame.face([(s * 0.104, 1.028, -2.8), (s * 0.104, 1.028, 2.8), (s * 0.104, 1.044, 2.8), (s * 0.104, 1.044, -2.8)], HOT)


# ---------------------------------------------------------------- Werkstatt-Spa

def spa_lift():
    """Hebebuehne, Plattform 3 x 5 mit Oberkante bei y = 1.2."""
    lift = Plain("spaLift", 0.02)
    lift.block((0, 0.10, 0), (2.4, 0.20, 3.8), MARBLE, GOLD)
    for s in SIDES:
        for t in SIDES:  # Scherenarme
            a, b = Vector((s * 0.75, 0.24, -t * 1.45)), Vector((s * 0.75, 1.02, t * 1.45))
            x = Vector((s * 0.05 * t, 0, 0))
            lift.tube([a + x, b + x], 0.055, GOLD, 6)
        lift.ball((s * 0.75, 0.63, 0), (0.12, 0.09, 0.09), HOT, 7, 5)
    lift.tube([(0, 0.2, -0.9), (0, 0.62, 0.0), (0, 1.02, 0.7)], [0.12, 0.10, 0.07], PEARL, 8)
    edge = [(-1.5, -2.5), (1.5, -2.5), (1.5, 2.5), (-1.5, 2.5)]
    inner = [(-1.38, -2.38), (1.38, -2.38), (1.38, 2.38), (-1.38, 2.38)]
    lift.prism(inner, edge, 1.02, 1.10, DEEPGOLD, GOLD)
    lift.prism(edge, edge, 1.10, 1.20, GOLD, GOLD)
    lift.face([(x, 1.02, z) for x, z in inner], mix(LILAC, INK, 0.4))
    # Polster in Bahnen, die Raeder stehen auf den hellen Spuren
    cuts = [-1.5, -1.36, -1.10, -0.50, 0.50, 1.10, 1.36, 1.5]
    for a, b, tone in zip(cuts, cuts[1:], (GOLD, LILAC, PEARL, LILAC, PEARL, LILAC, GOLD)):
        for k in range(5):
            z0, z1 = -2.5 + k, -1.5 + k
            c = tone if tone == GOLD else mix(tone, BLUSH, 0.18 * (k % 2))
            lift.face([(a, 1.2, z0), (b, 1.2, z0), (b, 1.2, z1), (a, 1.2, z1)], [c, c, mix(c, WHITE, 0.3), mix(c, WHITE, 0.3)])


def spa_hand():
    """Massagehand, Ursprung oben am Arm, haengt nach -y bis -1.5. Die Handflaeche zeigt nach +z."""
    hand = Car("spaHand")
    hand.grain = 0.055
    hand.lathe((0, 0.03, 0), (0, -1, 0), [(0, 0, GOLD), (0, 0.10, GOLD), (0.05, 0.13, GOLD), (0.11, 0.10, GOLD), (0.13, 0.07, PEARL)], 16)
    hand.tube([(0, -0.08, 0), (0, -0.45, 0.02), (0, -0.84, 0)], [0.065, 0.075, 0.06], PEARL, 12)
    for y in (-0.30, -0.42, -0.54):
        hand.torus((0, y, 0.015), (0, 1, 0), 0.075, 0.014, LILAC, 14, 6)
    hand.lathe((0, -0.80, 0), (0, -1, 0), [(0, 0.06, GOLD), (0.02, 0.11, GOLD), (0.09, 0.115, GOLD), (0.11, 0.08, BLUSH)], 16)
    hand.ball((0, -1.06, 0.01), (0.165, 0.19, 0.075), BLUSH, 16, 12)
    for k, (x, tip) in enumerate(((-0.115, -1.40), (-0.040, -1.48), (0.040, -1.50), (0.112, -1.43))):
        hand.tube([(x, -1.14, 0.01), (x * 1.15, (tip - 1.14) / 2, 0.035), (x * 1.2, tip + 0.035, 0.055)], [0.044, 0.043, 0.036], BLUSH, 8)
    hand.tube([(0.12, -1.00, 0.02), (0.22, -1.12, 0.06), (0.24, -1.24, 0.09)], [0.05, 0.047, 0.037], BLUSH, 8)
    hand.ball((0, -1.07, 0.075), (0.09, 0.10, 0.020), mix(BLUSH, PINK, 0.4), 12, 6)  # Polster


# ---------------------------------------------------------------- Parkturm

def park_tower():
    """Offener Turm: Etagen als Ringe um den Schacht (Radius 3), unten Durchfahrt entlang z und x zwischen vier Saeulen."""
    tower = Plain("parkTower", 0.02)
    n = LOW_POLY(28, 12)
    tower.turned((0, 0, 0), [(0, 5.0, GOLD), (0.05, 4.92, GOLD), (0.05, 4.60, MARBLE), (0.05, SHAFT + 0.15, GOLD), (0.05, SHAFT, GOLD), (0, SHAFT, GOLD)], n)
    for sx in SIDES:
        for sz in SIDES:  # Saeulen auf Radius 4.2 unter 45 Grad
            c = (sx * 2.97, 0, sz * 2.97)
            tower.turned(c, [(0, 0.42, GOLD), (0.45, 0.40, GOLD), (0.55, 0.27, MARBLE), (ROOF - 0.5, 0.24, MARBLE), (ROOF, 0.45, GOLD)], LOW_POLY(8, 4))
            if not FAR:
                e = Vector((-sx, 0, -sz)).normalized() * 0.29
                u = Vector((-sz, 0, sx)).normalized() * 0.05
                for y0, y1 in zip((0.6,) + FLOORS, tuple(f - 0.4 for f in FLOORS) + (ROOF - 0.6,)):
                    p, q = Vector((c[0], y0 + 0.1, c[2])) + e, Vector((c[0], y1, c[2])) + e
                    tower.face([p - u, p + u, q + u, q - u], HOT)
    for i, y in enumerate(FLOORS):
        neon = (GLOW, PINK, HOT)[i]
        tower.turned((0, y, 0), [(0, SHAFT, GOLD), (0, SHAFT + 0.18, PEARL), (0, DECK - 0.25, GOLD), (0, DECK, GOLD), (-0.14, DECK + 0.04, neon), (-0.24, DECK + 0.02, GOLD), (-0.34, DECK - 0.4, mix(MARBLE, PLUM, 0.3)), (-0.34, SHAFT, GOLD), (0, SHAFT, GOLD)], n)
        if FAR:
            continue
        # Niedriges Gelaender
        for y0, y1, r in ((0.62, 0.70, DECK - 0.12),):
            tower.turned((0, y, 0), [(y0, r, GOLD), (y1, r, GOLD), (y1, r - 0.07, GOLD), (y0, r - 0.07, GOLD), (y0, r, GOLD)], n)
        for k in range(14):
            a = TAU * (k + 0.5) / 14
            tower.block(((DECK - 0.155) * math.cos(a), y + 0.31, (DECK - 0.155) * math.sin(a)), (0.05, 0.62, 0.05), GOLD)
        for k in range(8):  # Strahler unter der Etage
            a = TAU * (k + 0.5) / 8
            tower.block((4.7 * math.cos(a), y - 0.36, 4.7 * math.sin(a)), (0.5, 0.05, 0.5), HOT, floor=True)
    tower.turned((0, ROOF, 0), [(0, 0, MARBLE), (0, 6.1, GOLD), (0.12, 6.4, GOLD), (0.24, 6.42, GLOW), (0.36, 6.4, GOLD), (0.55, 5.4, MARBLE), (0.75, 3.1, GOLD)], n)
    dome(tower, 0, ROOF + 0.7, 0, 3.0, 1.7, 18)
    spire(tower, 0, ROOF + 2.3, 0, 1.6, 0.25)


def park_plate():
    """Liftplattform 3 x 5, Oberkante y = 0, Unterseite bei -0.3."""
    plate = Plain("parkPlate", 0.02)
    xs, zs = [-1.5, -1.38, -1.05, -0.45, 0.45, 1.05, 1.38, 1.5], [-2.5, -2.38, 0, 2.38, 2.5]
    for i, (a, b) in enumerate(zip(xs, xs[1:])):
        for j, (c, d) in enumerate(zip(zs, zs[1:])):
            tone = GOLD if i in (0, 6) or j in (0, 3) else PEARL if i in (2, 4) else WINE
            plate.face([(a, 0, c), (b, 0, c), (b, 0, d), (a, 0, d)], tone)
    edge, low = [(-1.5, -2.5), (1.5, -2.5), (1.5, 2.5), (-1.5, 2.5)], [(-1.3, -2.3), (1.3, -2.3), (1.3, 2.3), (-1.3, 2.3)]
    plate.prism(edge, edge, -0.05, 0, GOLD, GOLD)
    plate.prism(edge, edge, -0.11, -0.05, GLOW, GLOW)
    plate.prism(low, edge, -0.20, -0.11, DEEPGOLD, GOLD)
    plate.face([(x, -0.20, z) for x, z in low], DEEPGOLD)
    plate.turned((0, -0.30, 0), [(0, 0, GOLD), (0, 0.5, GOLD), (0.10, 0.7, GOLD)], 14)


# ---------------------------------------------------------------- Stretchlimousine

def lux_limo():
    """Front nach +z, Laenge 6.9, Breite 1.9, Hoehe 1.5. Die Augen setzt das Spiel vor die Lampentoepfe (LIMO_EYE)."""
    car = Car("luxLimo")
    car.grain = 0.10
    paint = lambda z, h, side, y: COAL if h < 0.12 else GOLD if 0.44 < h < 0.54 and abs(side) > 0.8 else WINE if h < 0.44 else PEARL
    car.hull([(-3.45, 0.42, 0.86, 0.72, 0.62), (-3.25, 0.32, 0.96, 0.86, 0.76), (-2.3, 0.26, 0.98, 0.93, 0.83), (0, 0.25, 0.96, 0.94, 0.84), (2.0, 0.25, 0.94, 0.93, 0.82), (2.9, 0.27, 0.84, 0.88, 0.74), (3.3, 0.30, 0.72, 0.80, 0.64), (3.42, 0.36, 0.62, 0.70, 0.54)], paint, 28, 0.44, 0.24)
    pillars = ((-2.4, -1.72), (-1.02, -0.92), (-0.22, -0.12), (0.52, 0.62))
    cab = lambda z, h, side, y: (pane(0.75) if abs(side) < 0.84 and h > 0.3 else PEARL) if z > 1.02 or z < -2.0 else PEARL if h > 0.86 or h < 0.10 or any(a <= z <= b for a, b in pillars) else pane(h)
    car.hull([(-2.36, 0.90, 1.0, 0.68, 0.60), (-1.95, 0.92, 1.36, 0.74, 0.58), (-1.3, 0.92, 1.47, 0.76, 0.58), (0.55, 0.92, 1.47, 0.76, 0.58), (1.05, 0.92, 1.28, 0.74, 0.60), (1.62, 0.90, 0.98, 0.70, 0.62)], cab, 28, 0.40, 0.12)
    for x in (-0.84, 0.84):
        s = 1 if x > 0 else -1
        for z in (2.32, -2.36):
            car.fender(x, 0.36, z, 0.43, 0.17, WINE, 0.10, PI - 0.10, 0.045, GOLD)
            rim_wheel(car, (x, 0.36, z), 0.36, 0.14, (s,), 20, 8)
        car.tube([(s * 0.955, 0.40, 1.7), (s * 0.965, 0.40, 0), (s * 0.955, 0.40, -1.75)], 0.022, GOLD, 6)
        for z in (0.36, -0.42, -1.22):
            car.handle(s * 0.885, 0.86, z, GOLD)
        car.ball((s * 0.56, 0.72, -3.47), (0.15, 0.06, 0.04), EMBER, 10, 6)
        car.tube([(s * 0.66, 0.98, 1.18), (s * 0.90, 1.04, 1.16)], 0.018, GOLD, 6)
        car.ball((s * 0.94, 1.07, 1.14), (0.08, 0.07, 0.05), GOLD, 9, 6)
        car.lathe((s * 0.36, 0.33, -3.38), (0, 0, -1), [(0, 0.06, GOLD), (0.14, 0.07, GOLD), (0.15, 0.05, INK), (0.05, 0, INK)], 12)  # Feuerwerksrohre
        car.bar((s * 0.40, 1.50, -1.35), (s * 0.40, 1.50, 0.45), 0.018, GOLD, 6)
        # Standarten auf den Kotfluegeln
        car.tube([(s * 0.76, 0.76, 2.62), (s * 0.78, 1.10, 2.60)], 0.010, GOLD, 5)
        car.sheet([(s * 0.78, 1.09, 2.59), (s * 0.78, 0.95, 2.60), (s * 0.80, 0.96, 2.34), (s * 0.80, 1.07, 2.33)], CARPET, 0.008, 0)
    car.lamp(LIMO_EYE, 0.18, PEARL, GOLD, deep=0.18)
    for k in range(-3, 4):  # hoher Kuehlergrill
        car.bar((k * 0.055, 0.44, 3.475), (k * 0.055, 0.70, 3.42), 0.014, CHROME, 5)
    car.tube([(-0.22, 0.42, 3.47), (-0.22, 0.72, 3.41), (0, 0.76, 3.40), (0.22, 0.72, 3.41), (0.22, 0.42, 3.47)], 0.026, GOLD, 7)
    car.tube([(0, 0.76, 3.36), (0, 0.85, 3.34)], 0.014, GOLD, 5)
    car.ball((0, 0.88, 3.34), (0.045, 0.05, 0.045), HOT, 8, 6)
    car.bumper(3.52, 0.34, 0.84, GOLD, r=0.045)
    car.bumper(-3.52, 0.42, 0.80, GOLD, r=0.045)
    car.smile(0.46, 3.52, 0.34, 0.08, CREAM, 0.06, 0.024)


def exhaust_star():
    """Funke: drei gekreuzte Sterne, Ursprung in der Mitte, Radius 0.16."""
    star = Plain("exhaustStar", 0.0)
    for u, w in (((1, 0, 0), (0, 1, 0)), ((0, 1, 0), (0, 0, 1)), ((0, 0, 1), (1, 0, 0))):
        u, w = Vector(u), Vector(w)
        ring = [(u * math.cos(TAU * k / 8) + w * math.sin(TAU * k / 8)) * (0.042 if k % 2 else 0.16) for k in range(8)]
        for k in range(1, 8, 2):
            star.face([ring[k], ring[(k + 1) % 8], ring[(k + 2) % 8], (0, 0, 0)], HOT if k % 4 == 1 else (1.0, 0.95, 0.20))


# ---------------------------------------------------------------- Trister Schrottplatz

def yard_puddle():
    """Flache Pfuetze, Radius 1, auf y = 0.01. Helle Schlieren taeuschen den Glanz vor."""
    pool = Plain("yardPuddle", 0.0)
    n, deep, sheen = 22, rgb(34, 38, 46), rgb(112, 124, 136)
    wide = lambda k: 0.86 + 0.09 * math.sin(3 * TAU * k / n + 0.6) + 0.05 * math.sin(5 * TAU * k / n + 2.0)
    def spot(k, q):
        r = wide(k % n) * q
        return Vector((r * math.cos(TAU * k / n), 0.01, r * math.sin(TAU * k / n)))
    def tone(p, q):
        if q == 1:
            return rgb(70, 62, 56)
        streak = max(0.0, math.sin(p.x * 3.2 + p.z * 4.6 + 0.9)) ** 3 * (1 - q * 0.6)
        return mix(deep, sheen, 0.8 * streak)
    rows = [0, 0.3, 0.6, 0.86, 1.0]
    for a, b in zip(rows, rows[1:]):
        for k in range(n):
            quad = [(spot(k, a), a), (spot(k, b), b), (spot(k + 1, b), b), (spot(k + 1, a), a)]
            quad = quad if a else quad[:3]
            pool.face([p for p, _ in quad], [tone(p, q) for p, q in quad])


def skid_mark():
    mark = Plain("skidMark", 0.0)
    for a, b, tone in ((-0.08, -0.05, rgb(44, 40, 42)), (-0.04, -0.005, rgb(30, 28, 32)), (0.005, 0.04, rgb(30, 28, 32)), (0.05, 0.08, rgb(44, 40, 42))):
        mark.face([(a, 0.012, -0.5), (b, 0.012, -0.5), (b, 0.012, 0.5), (a, 0.012, 0.5)], tone)


def yard_weed():
    """Steppenlaeufer, Radius 0.5, Ursprung in der Mitte."""
    weed, rng = Plain("yardWeed", 0.06), random.Random(5)
    tones = (rgb(150, 124, 86), rgb(126, 102, 72), rgb(172, 146, 104))
    for k in range(22):
        n = Vector((rng.gauss(0, 1), rng.gauss(0, 1), rng.gauss(0, 1))).normalized()
        u = n.cross(Vector((0.3, 1, 0.2))).normalized()
        w = n.cross(u)
        start, turn, big = rng.uniform(0, TAU), rng.uniform(2.6, 4.6), rng.uniform(0.34, 0.48)
        off = n * rng.uniform(-0.18, 0.18)
        path = [(off + (u * math.cos(start + turn * i / 7) + w * math.sin(start + turn * i / 7)) * big * (1 - 0.35 * i / 7)) for i in range(8)]
        path = [p * min(1, 0.49 / max(1e-6, p.length)) for p in path]
        weed.tube(path, [0.011 - 0.001 * i for i in range(8)], tones[k % 3], 3)
        if k % 2:  # abstehende Zweige
            p = path[3]
            weed.tube([p * 0.55, p.normalized() * 0.5], [0.008, 0.003], tones[(k + 1) % 3], 3)


def dry_tuft():
    tuft, rng = Plain("dryTuft", 0.05), random.Random(8)
    for k in range(18):
        a, high = 2.4 * k, rng.uniform(0.20, 0.46)
        e = Vector((math.cos(a), 0, math.sin(a)))
        u = Vector((-e.z, 0, e.x)) * rng.uniform(0.010, 0.017)
        root, lean = e * rng.uniform(0.01, 0.09), rng.uniform(0.06, 0.24)
        mid, tip = root + e * lean * 0.35 + Vector((0, high * 0.62, 0)), root + e * lean + Vector((0, high * (0.75 if k % 5 == 0 else 1), 0))
        low, light = rgb(116, 96, 66), (rgb(186, 162, 108), rgb(164, 136, 88), rgb(148, 132, 92))[k % 3]
        tuft.face([root - u, root + u, mid + u * 0.7, mid - u * 0.7], [low, low, light, light])
        tuft.face([mid - u * 0.7, mid + u * 0.7, tip], light)


def dead_lamp():
    """Schiefe Laterne mit losem Kabel. Die Birne sitzt bei LAMP_AT und leuchtet nicht von selbst."""
    lamp = Car("deadLamp")
    lamp.grain = 0.10
    paint = lambda y: RUST if soft(y * 4, y, 1, 3) > 0.05 else DARK_RUST if soft(y * 3, 1, y, 6) > 0.1 else rgb(88, 100, 98)
    lamp.ball((0, 0, 0), (0.42, 0.12, 0.38), rgb(120, 104, 84), 12, 6)  # aufgebrochener Sockel
    lamp.lathe((0, 0.02, 0), (0.10, 1, 0.03), [(0.05, 0.20, DARK_RUST), (0.12, 0.20, RUST), (0.15, 0.12, RUST), (0.50, 0.10, DARK_RUST), (0.54, 0.07, RUST)], 12)
    line = [Vector((0.03 + 0.10 * y + 0.012 * y * y, y, 0.02 * y)) for y in (0.4, 0.9, 1.4, 1.9, 2.4, 2.9, 3.25)]
    for a, b in zip(line, line[1:]):
        lamp.tube([a, b], [0.062 - 0.006 * a.y, 0.062 - 0.006 * b.y], paint(a.y), 9)
    bend_ = [line[-1], Vector((0.60, 3.45, 0.065)), Vector((0.80, 3.40, 0.065)), Vector((0.94, 3.24, 0.06))]
    lamp.tube(bend_, [0.042, 0.038, 0.036, 0.034], RUST, 8)
    top, way = Vector((0.945, 3.23, 0.06)), Vector((0.16, -1, 0)).normalized()
    lamp.lathe(top, way, [(-0.03, 0, DARK_RUST), (-0.02, 0.07, DARK_RUST), (0.05, 0.10, RUST), (0.14, 0.24, rgb(88, 100, 98)), (0.20, 0.27, RUST), (0.19, 0.25, COAL), (0.10, 0.11, COAL), (0.09, 0, COAL)], 16)
    lamp.ball(LAMP_AT, (0.075, 0.095, 0.075), rgb(214, 204, 168), 10, 8)
    lamp.box((0.13, 1.05, 0.10), (0.17, 0.26, 0.06), COAL)  # offener Kasten, die Klappe haengt
    lamp.box((0.27, 0.98, 0.15), (0.15, 0.25, 0.015), RUST, (0, -0.7, -0.22))
    lamp.tube([(0.94, 3.22, 0.10), (0.78, 3.00, 0.16), (0.70, 2.45, 0.20), (0.78, 1.95, 0.18), (0.72, 1.60, 0.24)], 0.013, COAL, 6)
    for k, tone in enumerate((RED, TEAL, MUSTARD)):
        lamp.tube([(0.72, 1.61, 0.24), (0.70 + 0.05 * (k - 1), 1.52, 0.25), (0.71 + 0.08 * (k - 1), 1.46, 0.27)], 0.007, tone, 5)
    lamp.tube([(0.13, 1.18, 0.12), (0.22, 1.50, 0.14), (0.16, 1.85, 0.09)], 0.011, COAL, 5)


def wind_pump():
    """Klappriges Gestell ohne Rotor. Nabe bei HUB_AT, Achse z nach vorne."""
    pump = Car("windPump")
    pump.grain = 0.16
    foot, neck, high = 1.05, 0.17, 6.2
    corner = lambda sx, sz, y: Vector((sx * (foot + (neck - foot) * y / high) + 0.10 * math.sin(y * 0.5) * 0.6, y, sz * (foot + (neck - foot) * y / high)))
    sides = [(-1, -1), (1, -1), (1, 1), (-1, 1)]
    for k, (sx, sz) in enumerate(sides):
        for y0, y1 in ((0, 2.1), (2.1, 4.2), (4.2, high)):
            pump.tube([corner(sx, sz, y0), corner(sx, sz, y1)], 0.040, (RUST, DARK_RUST, IRON)[(k + int(y0)) % 3], 6)
        pump.box(tuple(corner(sx, sz, 0.03)), (0.24, 0.07, 0.24), rgb(120, 104, 84))
    for i, y in enumerate((1.1, 2.4, 3.7, 4.9)):
        for k in range(4):
            if (i, k) == (1, 2):
                continue  # diese Strebe fehlt
            a, b = sides[k], sides[(k + 1) % 4]
            sag = -0.22 if (i, k) == (2, 0) else 0
            pump.tube([corner(*a, y), corner(*b, y + sag)], 0.024, (DARK_RUST, RUST)[(i + k) % 2], 5)
            if (i + k) % 2 == 0 and i < 3:
                pump.tube([corner(*a, y), corner(*b, (2.4, 3.7, 4.9)[i])], 0.014, IRON, 4)
    # Eine Strebe haengt nur noch an einem Ende
    pump.tube([corner(1, 1, 2.4), corner(1, 1, 2.4) + Vector((0.10, -0.95, 0.12))], 0.024, RUST, 5)
    pump.box((0.05, 5.75, 0), (0.70, 0.05, 0.62), DARK_RUST, (0.05, 0, 0.09))
    pump.tube([(0.05, 0.0, 0), (0.05, 3.0, 0), (0.03, 6.3, 0)], 0.028, IRON, 6)  # Pumpenstange
    pump.lathe((0.05, 0, 0), (0, 1, 0), [(0, 0.22, DARK_RUST), (0.06, 0.22, RUST), (0.08, 0.12, RUST), (0.75, 0.11, DARK_RUST), (0.80, 0.15, RUST), (0.86, 0.0, RUST)], 12)
    pump.tube([(0.05, 0.62, 0.08), (0.05, 0.64, 0.40), (0.05, 0.50, 0.48)], 0.045, RUST, 8)
    # Getriebekopf, Achse und verbeulte Fahne nach hinten
    x, y, z = HUB_AT
    pump.box((0.02, y - 0.02, 0.05), (0.30, 0.34, 0.46), RUST)
    pump.tube([(0.02, 6.2, 0), (0.02, 6.42, 0)], 0.10, DARK_RUST, 8)
    pump.bar((0, y, 0.20), (x, y, z - 0.02), 0.045, STEEL, 8)
    pump.tube([(0.02, y, -0.15), (0.06, y - 0.03, -0.95), (0.16, y - 0.10, -1.55)], 0.026, IRON, 6)
    blade = corroded(rgb(150, 84, 70), 7)
    for i in range(5):
        for j in range(4):
            def at(p, q):
                u, v = p / 5, q / 4
                return Vector((0.06 + 0.10 * u + 0.09 * math.sin(3 * u + 2 * v) * u, y - 0.05 * u + (v - 0.5) * (0.36 + 0.55 * u) - 0.06 * u, -0.80 - 0.95 * u))
            if (i, j) == (4, 3):
                continue  # abgerissene Ecke
            quad = [at(i, j), at(i + 1, j), at(i + 1, j + 1), at(i, j + 1)]
            pump.raw(quad, [blade(p.z * 2, 0.5, p.y * 2) for p in quad])


def wind_rotor():
    """Verbogener Rotor, Nabe im Ursprung, dreht um z. Vier von zwoelf Blaettern fehlen."""
    rotor = Car("windRotor")
    rotor.grain = 0.10
    rotor.lathe((0, 0, -0.10), (0, 0, 1), [(0, 0, DARK_RUST), (0, 0.10, DARK_RUST), (0.05, 0.13, RUST), (0.14, 0.13, RUST), (0.20, 0.08, IRON), (0.24, 0, IRON)], 14)
    wave = lambda a, r: 0.07 * r * math.sin(2 * a + 0.8) + 0.05 * r * r * math.sin(3 * a)
    at = lambda a, r, z=0.0: Vector((r * math.cos(a), r * math.sin(a), z + wave(a, r)))
    for k in range(12):
        a = TAU * k / 12
        if k in (3, 7, 10):  # nur noch ein Stumpf der Speiche
            rotor.tube([at(a, 0.10), at(a, 0.38), at(a + 0.12, 0.52, 0.06)], 0.013, DARK_RUST, 5)
            continue
        rotor.tube([at(a, 0.10), at(a, 0.62), at(a, 1.05 if k != 4 else 0.70)], 0.014, IRON, 5)
        if k == 4:
            continue
        bow, short = (0.22 if k in (1, 8) else 0.0), (0.82 if k == 6 else 1.0)
        paint, rows = corroded(rgb(176, 168, 150), k), 4
        for i in range(rows):
            quad = []
            for q, side in ((i, -1), (i + 1, -1), (i + 1, 1), (i, 1)):
                r = 0.46 + (1.34 - 0.46) * short * q / rows
                half = (0.075 + 0.10 * q / rows)
                p = at(a, r, 0.02 + bow * (q / rows) ** 2)
                u = Vector((-math.sin(a), math.cos(a), 0))
                quad.append(p + u * side * half + Vector((0, 0, side * half * 0.55)))
            rotor.raw(quad, [paint(p.x * 2, 0.45, p.y * 2) for p in quad])
    for a0, a1 in ((0.05, 1.50), (2.15, 3.55), (4.25, 5.15), (5.60, 6.2)):  # Reifenstuecke des Rings
        rotor.tube([at(a0 + (a1 - a0) * i / 6, 0.62, -0.02) for i in range(7)], 0.013, RUST, 5)


def loose_door():
    """Rostige Autotuer, Ursprung am oberen Scharnier. Sie liegt in der y-z-Ebene, reicht nach -z und haengt hinten durch."""
    door = Car("looseDoor")
    door.grain = 0.07
    paint = corroded(rgb(92, 126, 132), 13)
    wide, deep = 9, 7
    def spot(i, j, back):
        u, v = i / wide, j / deep
        low = -0.66 + 0.10 * max(0, u - 0.62) * 2.2
        z, y = -0.03 - 1.0 * u, 0.03 + (low - 0.03) * v
        belly = 0.055 * math.sin(PI * min(1, v * 1.1)) + 0.020 * soft(z * 3, y * 4, 0, 4)
        return Vector(((0.045 + belly) if not back else -0.005, y, z))
    for back in (False, True):
        for i in range(wide):
            for j in range(deep):
                quad = [spot(i, j, back), spot(i + 1, j, back), spot(i + 1, j + 1, back), spot(i, j + 1, back)]
                door.raw(quad, [mix(paint(p.z * 1.3, 0.55 + p.y * 0.6, p.y), DARK_RUST, 0.7 if back else 0) for p in quad])
    rim = [(i, 0) for i in range(wide)] + [(wide, j) for j in range(deep)] + [(i, deep) for i in range(wide, 0, -1)] + [(0, j) for j in range(deep, 0, -1)]
    for a, b in zip(rim, rim[1:] + rim[:1]):
        door.raw([spot(*a, False), spot(*b, False), spot(*b, True), spot(*a, True)], DARK_RUST)
    frame = [(0.015, 0.02, -0.05), (0.010, 0.24, -0.20), (0.0, 0.42, -0.38), (-0.005, 0.44, -0.62), (0.0, 0.40, -0.84), (0.015, 0.02, -1.00)]
    door.tube(frame, 0.022, RUST, 7)
    door.sheet([(0.012, 0.03, -0.62), (0.012, 0.03, -0.98), (0.004, 0.30, -0.88), (0.006, 0.16, -0.78)], SHINE_GLASS, 0.004, 0)  # Rest der Scheibe
    door.handle(0.105, -0.12, -0.82, CHROME)
    for z in (-0.35, -0.55):
        door.box((-0.012, -0.30, z), (0.015, 0.22, 0.14), COAL)
    door.tube([(-0.01, -0.42, -0.10), (-0.06, -0.60, -0.02), (-0.03, -0.78, 0.02)], 0.010, COAL, 5)
    move(door, 0, (0, 0, 0), (-0.20, 0, 0.05))
    # Scharnier: oben haelt es noch, unten steht nur ein verbogenes Blech
    door.bar((0.02, -0.06, 0.0), (0.02, 0.06, 0.0), 0.026, STEEL, 9)
    door.box((0.02, 0, -0.05), (0.03, 0.08, 0.10), STEEL)


def move(car, first, shift=(0, 0, 0), turn=(0, 0, 0)):
    """Wie in build_scrapyard.py: dreht alles ab Flaeche first um x, dann z, dann y und verschiebt es."""
    m = Matrix.Rotation(turn[1], 3, "Y") @ Matrix.Rotation(turn[2], 3, "Z") @ Matrix.Rotation(turn[0], 3, "X")
    for i in range(first, len(car.faces)):
        points, color = car.faces[i]
        car.faces[i] = ([m @ p + Vector(shift) for p in points], color)


for make in (barrier, barrier_post, red_carpet, drone, confetti, wash_arch, wash_brush, foam, polish_bot, fuel_fountain, fuel_jet,
             boutique, grip_arm, lux_rim, gantry, spa_lift, spa_hand, park_tower, park_plate, lux_limo, exhaust_star, yard_puddle, skid_mark,
             yard_weed, dry_tuft, dead_lamp, wind_pump, wind_rotor, loose_door):
    make()
FAR = True
for make in (wash_arch, boutique, park_tower):
    make()

args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
target = args[0] if args else os.path.join(HOME, "..", "Unity", "Assets", "Resources", "CityModels.bytes")
lumen.save(target, [m.build() for m in models])

# ---------------------------------------------------------------- Fernmodell der Limousine, wie in build_highway.py
import struct

HERE = HOME
with open(os.path.join(HOME, "build_far_models.py"), encoding="utf-8") as far:
    exec(compile(far.read().split("models = read(")[0], "build_far_models.py", "exec"))
near = read(target)
rest = target + ".far"
lumen.save(rest, [simplify("luxLimo", *near["luxLimo"], 0.18)])
data, more = bytearray(open(target, "rb").read()), open(rest, "rb").read()
os.remove(rest)
data[:4] = struct.pack("<i", struct.unpack_from("<i", data)[0] + 1)
open(target, "wb").write(data + more[4:])
