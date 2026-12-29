"""Baut den umzaeunten Schrottplatz auf dem Autoplaneten: Unity/Assets/Resources/ScrapyardModels.bytes.

blender --background --factory-startup --python-exit-code 3 --python Blender/build_scrapyard.py
Optional hinter "--": anderer Zielpfad.

Autoleichen haben leere Lampentoepfe statt Augen, denn sie leben nicht mehr. Formen und Farben kommen aus
build_vehicles.py. Aufgestellt wird alles in World/Fernlicht.ScrapYard.cs. Boden bei y = 0, z = vorne.
Zu Autoleichen, Stapeln, Haufen und Zaun gibt es Fernmodelle mit "~" am Namen.
"""
import os

HOME = os.path.dirname(os.path.abspath(__file__))
with open(os.path.join(HOME, "build_vehicles.py"), encoding="utf-8") as cars:
    exec(compile(cars.read().split("# ---------------------------------------------------------------- Arme Autos")[0], "build_vehicles.py", "exec"))

DARK_RUST, DUST = rgb(96, 54, 42), rgb(150, 128, 100)
STEEL, ZINC = rgb(126, 134, 136), rgb(150, 160, 160)


def soft(x, y, z, seed):
    """Weiches Rauschen von -1 bis 1 aus drei Wellen."""
    return (math.sin(x * 3.1 + seed * 1.7 + 1.3 * math.sin(z * 2.3 + seed)) + math.sin(y * 4.3 - seed + 1.1 * math.sin(x * 2.9)) + math.sin(z * 3.7 + seed * 2.3 + 1.2 * math.sin(y * 3.3 + seed))) / 3


def dent(car, amount, seed, low=0.12, first=0):
    """Verbeult alle Flaechen. Die Verschiebung haengt nur vom Ort ab, deshalb bleiben die Naehte dicht."""
    for points, _ in car.faces[first:]:
        for p in points:
            f = amount * min(1, max(0, (p.y - low) * 2))
            x, y, z = p
            p.x += f * soft(x, y, z, seed)
            p.y -= f * abs(soft(z, x, y, seed + 3))
            p.z += f * soft(y, z, x, seed + 7)


def corroded(tone, seed):
    """Restlack mit Rostflecken, die nach unten zunehmen."""
    def paint(x, y, z):
        r = soft(x * 1.7, y * 1.6, z * 1.7, seed) + 0.55 - 0.75 * y
        return DARK_RUST if r > 0.75 else RUST if r > 0.22 else mix(tone, DUST, 0.30)
    return paint


def dead_wheel(car, x, y, z, r, tyre):
    s = 1 if x > 0 else -1
    if tyre:
        car.wheel(x, y, z, r, 0.13, RUST, DUST, flat=0.30)
        return
    car.lathe((x, y, z), (1, 0, 0), [(-s * 0.02, 0, COAL), (-s * 0.02, r * 0.62, COAL), (s * 0.04, r * 0.62, RUST), (s * 0.04, r * 0.40, DARK_RUST), (s * 0.10, r * 0.16, RUST), (s * 0.12, 0.0, RUST)], 16)


def wreck_car(name, tone, seed, tyres, bonnet):
    car = Car(name)
    paint = corroded(tone, seed)
    car.hull([(-1.86, 0.30, 0.72, 0.70, 0.62), (-1.6, 0.20, 0.84, 0.80, 0.72), (-0.8, 0.18, 0.87, 0.84, 0.78), (0.4, 0.18, 0.86, 0.84, 0.78), (1.2, 0.20, 0.82, 0.80, 0.68), (1.62, 0.24, 0.73, 0.72, 0.56), (1.74, 0.28, 0.65, 0.62, 0.48)],
             lambda z, h, s, y: COAL if h < 0.10 else paint(s, y, z))
    def shell(z, h, s, y):
        # Scheiben fehlen, dahinter ist es dunkel
        glassless = 0.12 < h < 0.78 and (abs(s) < 0.82 if z > 0.16 or z < -0.80 else not (-0.30 < z < -0.18 or z > 0.06 or z < -0.70))
        return rgb(30, 28, 36) if glassless else paint(s, y, z)
    car.hull([(-1.12, 0.74, 0.90, 0.66, 0.60), (-0.86, 0.76, 1.22, 0.70, 0.56), (-0.4, 0.76, 1.30, 0.72, 0.56), (0.1, 0.76, 1.28, 0.72, 0.56), (0.42, 0.76, 1.08, 0.70, 0.58), (0.62, 0.74, 0.88, 0.66, 0.60)], shell, 36, 0.40, 0.08)
    dent(car, 0.085, seed)
    for i, (x, z) in enumerate([(-0.80, 1.15), (0.80, 1.15), (-0.80, -1.15), (0.80, -1.15)]):
        car.fender(x * 0.95, 0.24, z, 0.38, 0.16, DARK_RUST if (i + seed) % 3 == 0 else RUST if i % 2 else mix(tone, RUST, 0.4), lip=DARK_RUST)
        dead_wheel(car, x, 0.24, z, 0.30, i in tyres)
    car.lamp((0.55, 0.64, 1.70), 0.19, mix(tone, RUST, 0.5), DARK_RUST)
    car.bumper(1.84, 0.34, 0.84, RUST, tilt=0.10)
    # Leerer Motorraum, die Haube steht offen oder fehlt
    car.box((0, 0.80, 1.05), (0.86, 0.05, 0.72), COAL)
    for x, z, high in ((-0.18, 1.0, 0.10), (0.16, 1.12, 0.14), (0.02, 0.86, 0.07)):
        car.lathe((x, 0.80, z), (0, 1, 0), [(0, 0.10, STEEL), (high, 0.10, STEEL), (high, 0.05, DARK_RUST), (high + 0.03, 0.0, DARK_RUST)], 12)
    if bonnet:
        car.sheet([(-0.60, 0.82, 0.62), (0.60, 0.82, 0.62), (0.54, 1.52, 1.02), (-0.50, 1.46, 1.05)], mix(tone, RUST, 0.45), 0.03, 0)
        car.bar((0.40, 0.80, 1.20), (0.36, 1.30, 0.92), 0.012, STEEL, 6)
    # Tuer haengt in der Angel, Kabel hangen heraus
    s = -1 if seed % 2 else 1
    car.sheet([(s * 0.84, 0.26, 0.30), (s * 1.28, 0.20, -0.18), (s * 1.24, 0.80, -0.20), (s * 0.82, 0.86, 0.30)], mix(tone, DARK_RUST, 0.5), 0.05, 0)
    for k in range(3):
        car.tube([(0.1 * k - 0.1, 0.62, 1.72), (0.12 * k - 0.16, 0.42, 1.92 + 0.04 * k), (0.15 * k - 0.1, 0.20 + 0.06 * k, 1.90)], 0.012, (RED, TEAL, MUSTARD)[k], 5)


def wreck_van():
    car = Car("wreckVan")
    paint = corroded(rgb(104, 124, 132), 5)
    def side_(z, h, side, y):
        if 1.0 < z < 1.60 and h > 0.62 and abs(side) < 0.84 and y > 1.0:
            return rgb(30, 28, 36)
        if abs(side) > 0.85 and 0.96 < y < 1.36 and (0.36 < z < 0.92 or -1.28 < z < -0.62):
            return rgb(30, 28, 36)
        return COAL if h < 0.06 else paint(side, y * 0.7, z)
    car.hull([(-1.88, 0.28, 1.42, 0.80, 0.72), (-1.7, 0.20, 1.58, 0.88, 0.78), (-0.6, 0.18, 1.62, 0.90, 0.78), (0.7, 0.18, 1.60, 0.90, 0.78), (1.2, 0.19, 1.46, 0.88, 0.72), (1.62, 0.20, 1.12, 0.86, 0.72), (1.90, 0.24, 0.92, 0.80, 0.70), (1.97, 0.28, 0.86, 0.74, 0.66)], side_, 32)
    dent(car, 0.11, 5)
    for i, (x, z) in enumerate([(-0.80, 1.25), (0.80, 1.25), (-0.80, -1.2), (0.80, -1.2)]):
        car.fender(x * 0.97, 0.26, z, 0.41, 0.16, RUST if i % 2 else DARK_RUST, lip=DARK_RUST)
        dead_wheel(car, x, 0.26, z, 0.34, i == 3)
    car.lamp((0.60, 0.82, 1.95), 0.20, RUST, DARK_RUST)
    car.bumper(2.0, 0.30, 0.86, RUST, tilt=-0.12)
    # Hintertuer steht offen, darin liegt Gerümpel
    car.sheet([(0.80, 0.30, -1.90), (1.30, 0.26, -2.40), (1.24, 1.36, -2.38), (0.76, 1.40, -1.88)], mix(rgb(104, 124, 132), RUST, 0.6), 0.05, 0)
    car.box((-0.2, 1.72, -0.7), (0.9, 0.16, 0.7), DARK_RUST, (0, 0.3, 0.06))
    car.wheel(0.25, 1.74, 0.2, 0.3, 0.12, RUST, DUST)


def wreck_flipped():
    """Auf dem Dach liegender Wagen: ein aufrechter Wagen, zum Schluss umgedreht."""
    car = Car("wreckRoof")
    paint = corroded(MUSTARD, 9)
    car.hull([(-1.86, 0.44, 0.84, 0.70, 0.62), (-1.6, 0.36, 0.95, 0.80, 0.72), (0.4, 0.34, 0.97, 0.84, 0.78), (1.2, 0.36, 0.93, 0.80, 0.68), (1.74, 0.44, 0.76, 0.62, 0.48)], lambda z, h, s, y: COAL if h < 0.14 else paint(s, 0.9 - y, z))
    car.hull([(-1.12, 0.86, 1.00, 0.66, 0.60), (-0.86, 0.88, 1.24, 0.70, 0.58), (0.1, 0.88, 1.28, 0.72, 0.58), (0.42, 0.88, 1.12, 0.70, 0.60), (0.62, 0.86, 0.98, 0.66, 0.60)], lambda z, h, s, y: rgb(30, 28, 36) if 0.2 < h < 0.8 else paint(s, 0.4, z), 36, 0.40, 0.08)
    dent(car, 0.07, 9, 0.3)
    car.tube([(0, 0.34, 1.3), (0.05, 0.30, 0.2), (0.0, 0.32, -1.3)], 0.05, STEEL, 8)
    car.tube([(0.42, 0.34, 0.6), (0.44, 0.28, -0.8), (0.42, 0.28, -1.95)], 0.045, RUST, 8)
    for z in (1.15, -1.15):
        car.bar((-0.8, 0.33, z), (0.8, 0.33, z), 0.05, DARK_RUST)
    for i, (x, z) in enumerate([(-0.80, 1.15), (0.80, 1.15), (-0.80, -1.15), (0.80, -1.15)]):
        dead_wheel(car, x, 0.31, z, 0.31, i != 2)
    car.lamp((0.55, 0.76, 1.70), 0.19, RUST, DARK_RUST)
    top = max(p.y for points, _ in car.faces for p in points)
    turned = []
    for points, color in car.faces:
        turned.append(([Vector((-p.x, top - p.y, p.z)) for p in points], color))
    car.faces[:] = turned


def crushed_stack():
    """Drei zu Paketen gepresste Autos."""
    car = Car("crushStack")
    for i, (tone, turn, shift) in enumerate(((RED, 0.06, 0.0), (TEAL, -0.16, 0.10), (CREAM, 0.22, -0.08))):
        first = len(car.faces)
        paint = corroded(tone, 11 + i)
        low = 0.72 * i
        car.hull([(-1.32, low + 0.05, low + 0.62, 0.86, 0.84), (-1.1, low, low + 0.70, 0.96, 0.94), (0.0, low + 0.01, low + 0.72, 0.98, 0.95), (1.1, low, low + 0.70, 0.96, 0.92), (1.32, low + 0.05, low + 0.62, 0.86, 0.84)],
                 lambda z, h, s, y: COAL if math.sin(y * 37 + 3 * math.sin(z * 4 + i)) > 0.86 else paint(s, 0.4, z * 1.6), 32, 0.30, 0.12)
        for points, _ in car.faces[first:]:
            for p in points:
                x, y, z = p
                p.x += 0.10 * soft(x * 2, y * 3, z * 2.4, i + 2)
                p.z += 0.09 * soft(y * 3, z * 2, x * 2, i + 6)
                p.y += 0.035 * soft(z * 2, x * 2, y, i + 9)
        for k in range(4):  # was beim Pressen herausquillt
            z = -0.9 + 0.6 * k
            s = 1 if (k + i) % 2 else -1
            car.tube([(s * 0.86, low + 0.3, z), (s * 1.08, low + 0.36, z + 0.05), (s * 1.12, low + 0.2, z + 0.16)], 0.025, STEEL if k % 2 else RUST, 6)
        car.lamp((0.5, low + 0.36, 1.30), 0.13, RUST, STEEL, deep=0.08)
        c, n = math.cos(turn), math.sin(turn)
        for points, _ in car.faces[first:]:
            for p in points:
                p.x, p.z = p.x * c + p.z * n + shift, p.z * c - p.x * n


def scrap_bits():
    """Flacher Haufen aus Blech, Rohren, Reifen und Zahnraedern."""
    car = Car("scrapBits")
    rng = random.Random(41)
    car.ball((0, -0.18, 0), (1.5, 0.62, 1.4), lambda d: DARK_RUST if soft(d[0] * 5, d[1] * 4, d[2] * 5, 1) > 0 else COAL, 18, 10)
    for i in range(26):
        a, far = i * 2.4, 0.25 + 1.15 * math.sqrt((i + 0.5) / 26)
        x, z, y = far * math.cos(a), far * math.sin(a), 0.50 * (1 - (far / 1.6) ** 2) + 0.03
        tone = rng.choice((RUST, DARK_RUST, STEEL, ZINC, TEAL, RED, MUSTARD))
        turn = (rng.uniform(-0.6, 0.6), rng.uniform(0, PI), rng.uniform(-0.6, 0.6))
        if i % 4 == 0:
            car.box((x, y, z), (rng.uniform(0.4, 0.8), 0.03, rng.uniform(0.3, 0.6)), tone, turn)
        elif i % 4 == 1:
            d = Vector((rng.uniform(-1, 1), rng.uniform(0.1, 0.9), rng.uniform(-1, 1))).normalized() * rng.uniform(0.3, 0.55)
            car.bar((x - d.x, max(0.05, y - d.y * 0.5), z - d.z), (x + d.x, y + d.y, z + d.z), rng.uniform(0.025, 0.055), tone, 9)
        elif i % 4 == 2:
            n = Vector((rng.uniform(-0.6, 0.6), 1, rng.uniform(-0.6, 0.6))).normalized()
            car.torus((x, y + 0.05, z), tuple(n), 0.22, 0.075, RUBBER, 18, 9)
        else:  # Zahnrad
            n = Vector((rng.uniform(-0.8, 0.8), 1, rng.uniform(-0.8, 0.8))).normalized()
            u = n.cross(Vector((1, 0, 0))).normalized()
            w = n.cross(u)
            c = Vector((x, y + 0.06, z))
            car.lathe(tuple(c), tuple(n), [(-0.03, 0.0, tone), (-0.03, 0.17, tone), (0.03, 0.17, tone), (0.03, 0.06, COAL), (0.05, 0.0, COAL)], 16)
            for k in range(8):
                e = u * math.cos(TAU * k / 8) + w * math.sin(TAU * k / 8)
                car.bar(tuple(c + e * 0.15), tuple(c + e * 0.23), 0.03, tone, 4)


def drum():
    car = Car("oilDrum")
    paint = lambda y: RUST if soft(y * 5, y, 1, 2) > 0.3 else rgb(56, 104, 120)
    car.lathe((0, 0, 0), (0, 1, 0), [(0.0, 0, COAL), (0.0, 0.29, DARK_RUST), (0.03, 0.31, DARK_RUST), (0.06, 0.29, RUST), (0.28, 0.29, rgb(56, 104, 120)), (0.31, 0.31, STEEL), (0.34, 0.29, RUST), (0.56, 0.29, rgb(56, 104, 120)), (0.59, 0.31, STEEL), (0.62, 0.29, DARK_RUST), (0.86, 0.29, RUST), (0.89, 0.31, STEEL), (0.90, 0.28, STEEL), (0.86, 0.27, COAL), (0.84, 0.0, rgb(38, 34, 44))], 22)
    car.box((0.0, 0.46, 0.285), (0.24, 0.20, 0.03), MUSTARD)
    car.ball((0.0, 0.46, 0.305), (0.05, 0.06, 0.012), INK, 8, 6)


def steam_pipe():
    """Rohrstutzen mit Ventilrad, aus dem Dampf kommt."""
    car = Car("steamPipe")
    car.lathe((0, 0, 0), (0, 1, 0), [(0.0, 0.34, DARK_RUST), (0.05, 0.34, DARK_RUST), (0.06, 0.20, RUST), (0.62, 0.18, STEEL), (0.64, 0.24, STEEL), (0.72, 0.24, STEEL), (0.73, 0.18, RUST), (0.95, 0.18, RUST), (0.97, 0.22, STEEL), (1.05, 0.22, STEEL), (1.05, 0.15, COAL), (0.80, 0.14, COAL), (0.80, 0.0, COAL)], 20)
    for k in range(6):
        a = TAU * k / 6
        car.ball((0.21 * math.cos(a), 0.735, 0.21 * math.sin(a)), 0.022, STEEL, 6, 4)
    car.bar((0, 0.40, 0.10), (0, 0.40, 0.36), 0.035, STEEL)
    car.torus((0, 0.40, 0.36), (0, 0, 1), 0.14, 0.022, RED, 20, 8)
    for k in range(3):
        a = PI * k / 3
        car.bar((0.13 * math.cos(a), 0.40 + 0.13 * math.sin(a), 0.36), (-0.13 * math.cos(a), 0.40 - 0.13 * math.sin(a), 0.36), 0.012, RED, 6)
    car.tube([(0.16, 0.22, 0), (0.55, 0.20, 0.05), (0.85, 0.02, 0.1)], 0.07, RUST, 10)


def corrugated(car, x0, x1, y0, y1, tone, seed, z=0.0, lean=0.0):
    """Wellblechtafel, Vorderseite und Rueckseite. Die Wellen laufen senkrecht."""
    parts = max(6, round((x1 - x0) / 0.055))
    rows = 7
    paint = corroded(tone, seed)
    def at(i, j, back):
        x, q = x0 + (x1 - x0) * i / parts, j / rows
        y = y0 + (y1 - y0) * q
        return Vector((x + lean * q, y + 0.03 * soft(x * 2, 1, 1, seed) * (j == rows), z + 0.028 * math.sin(i * PI / 2) + 0.03 * soft(x, y, 0, seed) - back * 0.012))
    for i in range(parts):
        for j in range(rows):
            c = (at(i, j, 0) + at(i + 1, j + 1, 0)) / 2
            tone_ = paint(c.x * 0.8, 0.55 * (c.y - y0) / (y1 - y0), c.x * 0.3 + c.y)
            for back in (0, 1):
                car.raw([at(i, j, back), at(i + 1, j, back), at(i + 1, j + 1, back), at(i, j + 1, back)], tone_)
        car.raw([at(i, rows, 0), at(i + 1, rows, 0), at(i + 1, rows, 1), at(i, rows, 1)], DARK_RUST)


def barbed(car, x0, x1, y, z):
    """Stacheldraht: zwei verdrillte Draehte mit Spitzen."""
    for phase in (0, PI):
        car.tube([(x0 + (x1 - x0) * k / 24, y + 0.018 * math.sin(k * 1.6 + phase) - 0.05 * math.sin(PI * k / 24), z + 0.018 * math.cos(k * 1.6 + phase)) for k in range(25)], 0.008, STEEL, 4)
    for k in range(14):
        x = x0 + (x1 - x0) * (k + 0.5) / 14
        dip = y - 0.05 * math.sin(PI * (k + 0.5) / 14)
        for a in (0.7, 2.3):
            d = Vector((0.03, math.sin(a), math.cos(a))) * 0.07
            car.bar((x - d.x, dip - d.y, z - d.z), (x + d.x, dip + d.y, z + d.z), 0.006, ZINC, 4)


def post(car, x, high=3.0):
    car.box((x, high / 2, -0.09), (0.12, high, 0.12), DARK_RUST)
    car.bar((x, high - 0.05, -0.09), (x, high + 0.42, 0.24), 0.03, STEEL, 7)


def fence():
    """Zaunfeld, 6 m entlang x, Schauseite nach +z. Der rechte Pfosten gehoert zum naechsten Feld."""
    car = Car("scrapFence")
    for k, (tone, high) in enumerate(((ZINC, 2.72), (rgb(92, 126, 132), 2.86), (rgb(168, 122, 74), 2.64), (ZINC, 2.80), (rgb(136, 74, 58), 2.70))):
        corrugated(car, -3 + 1.2 * k - 0.03, -3 + 1.2 * (k + 1) + 0.03, 0.04, high, tone, 20 + k, 0.022 * (k % 2), 0.02 * (k % 3 - 1))
    for x in (-3, 0):
        post(car, x)
    for y in (0.7, 2.2):
        car.box((0, y, -0.06), (6.0, 0.09, 0.07), DARK_RUST)
    for i, (y, z) in enumerate(((3.02, -0.02), (3.16, 0.08), (3.30, 0.18))):
        barbed(car, -3, 3, y, z)
    # Radkappen und ein aufgenageltes Blech
    car.lathe((-1.7, 1.55, 0.05), (0, 0, 1), [(0, 0.26, CHROME), (0.05, 0.24, CHROME), (0.03, 0.16, STEEL), (0.08, 0.08, CHROME), (0.09, 0.0, CHROME)], 20)
    car.box((1.25, 1.2, 0.05), (0.8, 0.62, 0.03), RUST, (0, 0, 0.12))
    for x, y in ((0.92, 1.42), (1.56, 1.50), (0.96, 0.92), (1.60, 0.98)):
        car.ball((x, y, 0.07), 0.025, STEEL, 6, 4)


def gate():
    """Verschlossenes Tor mit zwei Fluegeln, Kette, Schloss und Verbotsschild ohne Schrift."""
    car = Car("scrapGate")
    for s in SIDES:
        car.box((s * 2.92, 1.75, 0), (0.26, 3.5, 0.26), DARK_RUST)
        car.ball((s * 2.92, 3.56, 0), (0.17, 0.15, 0.17), EMBER, 12, 8)
        corrugated(car, min(s * 0.06, s * 2.74), max(s * 0.06, s * 2.74), 0.22, 2.86, rgb(92, 126, 132) if s > 0 else ZINC, 31 + s)
        for a, b in (((0.08, 0.2), (0.08, 2.9)), ((2.72, 0.2), (2.72, 2.9)), ((0.08, 0.2), (2.72, 0.2)), ((0.08, 2.9), (2.72, 2.9)), ((0.08, 0.2), (2.72, 2.9))):
            car.bar((s * a[0], a[1], 0.08), (s * b[0], b[1], 0.08), 0.045, STEEL, 8)
        for y in (0.6, 2.4):
            car.bar((s * 2.72, y, 0.05), (s * 2.9, y, 0.05), 0.06, COAL, 8)
    # Kette um beide Fluegel, davor das Schloss
    for k in range(17):
        a = TAU * k / 17
        car.torus((0.30 * math.cos(a), 1.36 + 0.10 * math.sin(a) - 0.05 * math.cos(2 * a), 0.16 + 0.03 * math.sin(3 * a)), (0, math.cos(k * PI / 2), math.sin(k * PI / 2)), 0.050, 0.016, CHROME, 10, 6)
    car.box((0, 1.12, 0.20), (0.24, 0.22, 0.09), MUSTARD)
    car.tube([(-0.075, 1.22, 0.20), (-0.075, 1.34, 0.20), (0, 1.39, 0.20), (0.075, 1.34, 0.20), (0.075, 1.22, 0.20)], 0.020, CHROME, 8)
    car.ball((0, 1.12, 0.25), (0.022, 0.034, 0.010), INK, 8, 6)
    # Schild: roter Ring mit Balken ueber einem Auto
    car.lathe((1.45, 1.75, 0.10), (0, 0, 1), [(0, 0.46, RED), (0.03, 0.46, RED), (0.03, 0.36, WHITE), (0.032, 0.0, WHITE)], 30)
    car.box((1.45, 1.70, 0.14), (0.44, 0.12, 0.012), INK)
    car.box((1.43, 1.79, 0.14), (0.24, 0.10, 0.012), INK)
    for s in SIDES:
        car.ball((1.45 + s * 0.13, 1.63, 0.14), (0.055, 0.055, 0.010), INK, 10, 6)
    car.box((1.45, 1.75, 0.155), (0.74, 0.085, 0.012), RED, (0, 0, 0.785))
    barbed(car, -2.8, 2.8, 3.14, 0.0)


def move(car, first, shift=(0, 0, 0), turn=(0, 0, 0)):
    """Dreht alles ab Flaeche first um x, dann z, dann y und verschiebt es."""
    m = Matrix.Rotation(turn[1], 3, "Y") @ Matrix.Rotation(turn[2], 3, "Z") @ Matrix.Rotation(turn[0], 3, "X")
    for i in range(first, len(car.faces)):
        points, color = car.faces[i]
        car.faces[i] = ([m @ p + Vector(shift) for p in points], color)


def ground(car, first=0):
    """Wirft weg, was ganz im Boden steckt, und hebt den Rest auf den Boden."""
    car.faces[first:] = [(points, color) for points, color in car.faces[first:] if max(p.y for p in points) > 0.0]
    for points, _ in car.faces[first:]:
        for p in points:
            p.y = max(p.y, 0.0)


def husk(car, tone, seed, crush, tyres=(), beat=0.10):
    """Ausgeschlachtete Karosserie fuer Stapel, groeber geteilt als wreck_car. crush: Resthoehe des Dachs, 1 = heil."""
    first = len(car.faces)
    paint = corroded(tone, seed)
    hollow = rgb(30, 28, 36)
    car.hull([(-1.84, 0.30, 0.72, 0.70, 0.62), (-1.6, 0.20, 0.84, 0.80, 0.72), (-0.6, 0.18, 0.87, 0.84, 0.78), (0.5, 0.18, 0.86, 0.84, 0.78), (1.3, 0.21, 0.80, 0.79, 0.66), (1.72, 0.28, 0.65, 0.65, 0.48)],
             lambda z, h, s, y: COAL if h < 0.10 or (h > 0.93 and 0.80 < z < 1.45 and abs(s) < 0.62) else paint(s, y, z), 28, 0.42, 0.24)
    roof = lambda y: 0.76 + (y - 0.76) * crush
    def shell(z, h, s, y):
        gap = 0.16 < h < 0.76 and (abs(s) < 0.80 if z > 0.16 or z < -0.80 else not (-0.34 < z < -0.16))
        return hollow if gap else paint(s, y + 0.2, z)
    car.hull([(-1.12, 0.74, roof(0.92), 0.66, 0.60), (-0.86, 0.76, roof(1.22), 0.70, 0.56), (-0.3, 0.76, roof(1.30), 0.72, 0.56), (0.15, 0.76, roof(1.27), 0.72, 0.56), (0.62, 0.74, roof(0.90), 0.66, 0.60)], shell, 28, 0.40, 0.13)
    dent(car, beat, seed, 0.12, first)
    for i, (x, z) in enumerate([(-0.76, 1.15), (0.76, 1.15), (-0.76, -1.15), (0.76, -1.15)]):
        car.fender(x, 0.26, z, 0.36, 0.14, DARK_RUST if (i + seed) % 3 == 0 else mix(tone, RUST, 0.5), lip=RUST)
        dead_wheel(car, x, 0.26, z, 0.29, i in tyres)
    car.lamp((0.52, 0.62, 1.68), 0.17, mix(tone, RUST, 0.5), DARK_RUST)
    car.bumper(1.80, 0.36, 0.78, RUST, tilt=0.12 if seed % 2 else -0.10)
    car.bumper(-1.88, 0.40, 0.76, STEEL, tilt=-0.08)


def tyre(car, c, axis, r=0.34, wide=0.11, rim=None):
    """Loser Reifen mit Profilkante. rim: Farbe der Felge, sonst ist die Mitte offen."""
    side = [(wide * 0.75, r * 0.62), (wide, r * 0.80), (wide * 0.82, r * 0.95), (wide * 0.30, r), (-wide * 0.30, r), (-wide * 0.82, r * 0.95), (-wide, r * 0.80), (-wide * 0.75, r * 0.62)]
    car.lathe(c, axis, [(a, q, RUBBER if 0 < i < 6 else COAL) for i, (a, q) in enumerate(side)] + [(wide * 0.75, r * 0.62, COAL)], 20)
    if rim:
        hub(car, c, axis, r * 0.63, rim, wide)


def hub(car, c, axis, r, tone, wide=0.10):
    """Felge mit Schuessel und Loechern."""
    n = Vector(axis).normalized()
    u = n.cross(Vector((0, 1, 0)) if abs(n.y) < 0.9 else Vector((0, 0, 1))).normalized()
    w = n.cross(u)
    car.lathe(c, axis, [(-wide * 0.8, 0.0, COAL), (-wide * 0.8, r * 0.95, tone), (-wide * 0.6, r * 0.82, tone), (wide * 0.6, r * 0.82, tone), (wide * 0.8, r, tone), (wide * 0.65, r * 0.86, tone), (wide * 0.15, r * 0.74, tone), (wide * 0.35, r * 0.36, tone), (wide * 0.55, r * 0.28, STEEL), (wide * 0.55, 0.0, STEEL)], 18)
    for k in range(5):
        e = u * math.cos(TAU * k / 5) + w * math.sin(TAU * k / 5)
        car.ball(tuple(Vector(c) + e * r * 0.55 + n * wide * 0.24), r * 0.12, COAL, 6, 4)


def girder(car, path, high, tone, turn=0.0):
    """Doppel-T-Traeger entlang path, gebogen und um turn verdreht."""
    path = [Vector(p) for p in path]
    b, h, t = high * 0.36, high / 2, high * 0.07
    shape = [(-b, -h), (b, -h), (b, -h + t * 1.6), (t, -h + t * 2), (t, h - t * 2), (b, h - t * 1.6), (b, h), (-b, h), (-b, h - t * 1.6), (-t, h - t * 2), (-t, -h + t * 2), (-b, -h + t * 1.6)]
    rings = []
    for i, p in enumerate(path):
        d = (path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)]).normalized()
        u = d.cross(Vector((0, 1, 0)) if abs(d.y) < 0.95 else Vector((0, 0, 1))).normalized()
        w = u.cross(d)
        a = turn * (0.4 + i / max(1, len(path) - 1))
        u, w = u * math.cos(a) + w * math.sin(a), w * math.cos(a) - u * math.sin(a)
        rings.append([p + u * x + w * y for x, y in shape])
    for i, (r, q) in enumerate(zip(rings, rings[1:])):
        for k in range(12):
            m = (k + 1) % 12
            c = (r[k] + q[m]) / 2
            car.raw([r[k], r[m], q[m], q[k]], DARK_RUST if soft(c.x * 3, c.y * 3, c.z * 3, k // 4) > 0.30 else tone)
    for r in (rings[0], rings[-1]):  # Schnittflaechen: zwei Flansche und Steg
        for quad in ((0, 1, 2, 11), (5, 6, 7, 8), (3, 4, 9, 10)):
            car.raw([r[k] for k in quad], STEEL)


def pipe(car, path, r, tone):
    """Offenes Rohr mit dunklem Inneren."""
    car.tube(path, r, tone, 12)
    for a, b in ((path[0], path[1]), (path[-1], path[-2])):
        n = (Vector(a) - Vector(b)).normalized()
        car.lathe(a, tuple(n), [(-0.02, r * 1.02, tone), (0.02, r * 1.10, STEEL), (0.025, r * 0.80, COAL), (0.004, 0.0, COAL)], 12)


def spring(car, a, b, r, tone, turns=6, thick=0.022):
    a, b = Vector(a), Vector(b)
    n = (b - a).normalized()
    u = n.cross(Vector((0, 1, 0)) if abs(n.y) < 0.9 else Vector((1, 0, 0))).normalized()
    w = n.cross(u)
    count = turns * 9
    car.tube([a + (b - a) * k / count + (u * math.cos(TAU * k / 9) + w * math.sin(TAU * k / 9)) * r for k in range(count + 1)], thick, tone, 5)


def engine(car, shift, turn):
    """Motorblock mit Zylinderkopf, Kruemmer, Riemenscheibe und Luftfilter."""
    first = len(car.faces)
    car.box((0, 0.22, 0), (0.44, 0.40, 0.66), STEEL)
    car.box((0, 0.47, 0), (0.34, 0.12, 0.62), rgb(176, 62, 48))
    car.box((0, 0.02, 0), (0.32, 0.14, 0.50), COAL)
    for k in range(4):
        z = -0.24 + 0.16 * k
        car.ball((0, 0.54, z), (0.045, 0.035, 0.045), ZINC, 7, 5)
        car.tube([(0.20, 0.36, z), (0.33, 0.34, z), (0.36, 0.20, z * 0.6)], 0.035, RUST, 7)
    car.tube([(0.36, 0.20, -0.18), (0.36, 0.18, 0.18), (0.36, 0.02, 0.36)], 0.05, DARK_RUST, 8)
    car.lathe((0, 0.18, 0.33), (0, 0, 1), [(0, 0.15, COAL), (0.03, 0.15, ZINC), (0.045, 0.12, COAL), (0.06, 0.15, ZINC), (0.08, 0.15, ZINC), (0.08, 0.05, COAL), (0.10, 0.0, STEEL)], 18)
    car.lathe((-0.06, 0.54, -0.10), (0, 1, 0), [(0, 0.07, COAL), (0.06, 0.07, COAL), (0.06, 0.17, MUSTARD), (0.14, 0.17, MUSTARD), (0.15, 0.03, CHROME), (0.18, 0.0, CHROME)], 18)
    move(car, first, shift, turn)


def car_tower():
    """Schiefer Stapel: unten ein Presspaket, darauf drei plattgedrueckte Autos."""
    car = Car("carTower")
    paint = corroded(TEAL, 14)
    car.hull([(-1.62, 0.04, 0.62, 0.86, 0.84), (-1.4, 0.0, 0.70, 0.95, 0.92), (0.0, 0.0, 0.72, 0.96, 0.94), (1.4, 0.0, 0.70, 0.95, 0.92), (1.62, 0.04, 0.62, 0.86, 0.84)],
             lambda z, h, s, y: COAL if math.sin(y * 37 + 3 * math.sin(z * 4)) > 0.84 else paint(s, 0.4, z * 1.6), 28, 0.30, 0.16)
    for points, _ in car.faces:
        for p in points:
            x, y, z = p
            p.x += 0.08 * soft(x * 2, y * 3, z * 2.4, 4)
            p.z += 0.08 * soft(y * 3, z * 2, x * 2, 8)
    ground(car)
    for tone, seed, crush, tyres, shift, turn in (
            (MUSTARD, 6, 0.50, (1,), (0.06, 0.52, 0.05), (0.02, -0.09, 0.03)),
            (rgb(176, 62, 48), 3, 0.45, (2,), (-0.10, 1.38, -0.08), (-0.05, 0.11, -0.05)),
            (SAGE, 8, 0.85, (0, 3), (0.07, 2.18, 0.04), (0.07, PI - 0.07, 0.07))):
        first = len(car.faces)
        husk(car, tone, seed, crush, tyres)
        move(car, first, shift, turn)
    # Was zwischen den Autos klemmt und herunterhaengt
    tyre(car, (0.42, 1.52, 1.22), (0.2, 1, 0.1), 0.30, 0.10)
    tyre(car, (-0.40, 2.34, -1.25), (-0.15, 1, 0.1), 0.30, 0.10, RUST)
    car.sheet([(0.80, 1.62, -0.55), (1.00, 1.58, 0.15), (1.10, 0.86, 0.10), (1.00, 0.92, -0.50)], mix(MUSTARD, RUST, 0.5), 0.03, 0)
    car.sheet([(-0.82, 2.46, 0.20), (-0.84, 2.44, 0.85), (-1.08, 1.86, 0.80), (-1.06, 1.90, 0.28)], ZINC, 0.03, 0)
    for k in range(5):
        x, z = -0.5 + 0.24 * k, 1.66 - 0.05 * (k % 2)
        car.tube([(x, 2.62, z), (x + 0.03, 2.35, z + 0.17), (x - 0.04, 2.05 - 0.09 * k, z + 0.14)], 0.013, (RED, TEAL, MUSTARD, COAL, CREAM)[k], 5)


def heap(car, rng, wide, deep, high, count, seed):
    """Haufen aus dunklem Kern und losem Schrott."""
    first = len(car.faces)
    car.ball((0, 0, 0), (wide * 0.86, high * 0.80, deep * 0.86), lambda d: DARK_RUST if soft(d[0] * 5, d[1] * 4, d[2] * 5, seed) > 0 else COAL, 20, 12)
    for points, _ in car.faces[first:]:  # zerklueftet statt glatter Kuppel
        for p in points:
            x, y, z = p
            f = 1 + 0.13 * soft(x * 4, y * 4, z * 4, seed) + 0.07 * math.sin(x * 17 + seed) * math.sin(z * 15)
            p.x, p.y, p.z = x * f, y * f, z * f
    ground(car, first)
    for i in range(count):
        a, q = i * 2.4 + seed, math.sqrt((i + 0.5) / count) * 0.88
        x, z = wide * q * math.cos(a), deep * q * math.sin(a)
        y = high * 0.80 * math.sqrt(max(0, 1 - (q / 0.90) ** 2)) + 0.04
        tone = rng.choice((RUST, DARK_RUST, STEEL, ZINC, TEAL, RED, MUSTARD, RUST))
        near_edge = min(wide * 0.98 - abs(x), deep * 0.98 - abs(z))
        size = max(0.14, min(0.36, near_edge))
        if i % 3 == 0:
            car.box((x, y, z), (size * rng.uniform(1.2, 1.8), 0.03, size * rng.uniform(1.0, 1.5)), tone, (rng.uniform(-0.6, 0.6), rng.uniform(0, PI), rng.uniform(-0.6, 0.6)))
        elif i % 3 == 1:
            d = Vector((rng.uniform(-1, 1), rng.uniform(0.1, 0.8), rng.uniform(-1, 1))).normalized() * size
            car.bar((x - d.x, max(0.05, y - d.y * 0.5), z - d.z), (x + d.x, y + d.y, z + d.z), rng.uniform(0.022, 0.05), tone, 8)
        else:
            n = Vector((rng.uniform(-0.8, 0.8), 1, rng.uniform(-0.8, 0.8))).normalized()
            hub(car, (x, y + 0.04, z), tuple(n), min(0.20, size * 0.8), tone, 0.07)


def wreck_nose():
    """Autoleiche, die mit der Front im Schrott steckt. Das Heck ragt nach -z in die Hoehe."""
    car = Car("wreckNose")
    husk(car, rgb(92, 126, 132), 12, 0.90, (2,), 0.08)
    # Unterseite ist zu sehen: Auspuff, Achse, Kardanwelle und Tank
    car.tube([(0.36, 0.16, 0.6), (0.40, 0.13, -0.7), (0.38, 0.15, -1.98)], 0.045, RUST, 8)
    car.ball((0.39, 0.12, -1.35), (0.12, 0.08, 0.28), STEEL, 10, 7)
    car.bar((-0.74, 0.24, -1.15), (0.74, 0.24, -1.15), 0.05, STEEL)
    car.bar((0, 0.17, 0.8), (0, 0.22, -1.15), 0.04, DARK_RUST)
    car.ball((0, 0.23, -1.15), 0.13, STEEL, 10, 7)
    # Kofferklappe steht offen
    car.sheet([(-0.54, 0.86, -1.18), (0.54, 0.86, -1.18), (0.50, 1.34, -1.62), (-0.52, 1.30, -1.66)], mix(rgb(92, 126, 132), RUST, 0.4), 0.03, 1)
    car.box((0, 0.84, -1.45), (0.86, 0.05, 0.44), COAL)
    move(car, 0, (0.05, 0.28, -0.08), (0.77, 0.0, 0.10))
    ground(car)
    first = len(car.faces)
    heap(car, random.Random(17), 1.20, 0.84, 0.74, 34, 5)
    move(car, first, (0, 0, 0.60))
    tyre(car, (-0.72, 0.52, 0.96), (-0.4, 1, 0.5), 0.33, 0.11)
    girder(car, [(0.98, 0.04, 1.05), (0.86, 0.52, 0.55), (0.92, 1.04, 0.10)], 0.15, RUST, 0.5)


def girder_pile():
    """Haufen aus verbogenen Traegern, Rohren, Blechen, Federn und einem Motorblock."""
    car = Car("girderPile")
    rng = random.Random(23)
    heap(car, rng, 1.60, 1.60, 0.92, 48, 2)
    for path, high, tone, turn in (
            ([(-1.62, 0.12, -0.45), (-0.70, 0.62, -0.20), (0.30, 1.00, 0.05), (1.02, 1.22, 0.42)], 0.22, RUST, 0.3),
            ([(1.40, 0.10, -0.95), (0.62, 0.66, -0.42), (-0.18, 0.94, 0.12), (-0.92, 0.86, 0.72), (-1.22, 0.52, 1.10)], 0.20, rgb(168, 92, 52), -0.5),
            ([(0.42, 0.10, 1.64), (0.30, 0.60, 0.86), (0.05, 0.98, 0.0), (-0.22, 1.22, -0.72)], 0.18, STEEL, 0.6),
            ([(-0.62, 0.10, -1.56), (-0.36, 0.56, -0.92), (0.12, 0.76, -0.30), (0.66, 0.60, 0.40), (1.10, 0.20, 0.96)], 0.16, rgb(120, 60, 48), -0.2),
            ([(1.66, 0.09, 0.30), (0.98, 0.42, 0.38), (0.30, 0.86, 0.62)], 0.18, MUSTARD, 0.2)):
        girder(car, [Vector(a).lerp(Vector(b), t / 3) for a, b in zip(path, path[1:]) for t in range(3)] + [path[-1]], high, tone, turn)
    pipe(car, [(-1.50, 0.16, 0.62), (-0.76, 0.66, 0.46), (0.04, 1.02, 0.34)], 0.095, ZINC)
    pipe(car, [(0.86, 0.14, -1.46), (0.56, 0.62, -0.86), (0.30, 1.16, -0.34)], 0.075, TEAL)
    pipe(car, [(-1.16, 0.10, -1.16), (-0.86, 0.50, -0.60), (-0.44, 0.76, -0.42), (0.16, 0.80, -0.62)], 0.06, RUST)
    for x0, x1, y1, tone, shift, turn in ((-0.42, 0.42, 1.0, ZINC, (1.12, 0.10, 0.62), (-0.95, 1.0, 0.1)), (-0.36, 0.36, 0.9, rgb(92, 126, 132), (-0.98, 0.16, 0.98), (-0.85, -0.75, -0.1))):
        first = len(car.faces)
        corrugated(car, x0, x1, 0, y1, tone, 27)
        move(car, first, shift, turn)
    engine(car, (-0.62, 0.50, -0.62), (-0.25, 0.7, 0.30))
    spring(car, (0.60, 0.72, 0.52), (0.82, 1.06, 0.80), 0.085, RED)
    spring(car, (-0.50, 0.80, 0.70), (-0.24, 1.12, 0.92), 0.075, STEEL, 5)
    spring(car, (1.18, 0.34, -0.36), (1.44, 0.12, -0.60), 0.085, MUSTARD, 5)
    tyre(car, (0.92, 0.50, -0.10), (0.7, 1, -0.2), 0.32, 0.10, RUST)


def tyre_stack():
    """Drei Reifenstapel mit einzelnen Felgen."""
    car = Car("tyreStack")
    rng = random.Random(31)
    for (cx, cz), count in (((-0.36, -0.30), 6), ((0.42, -0.22), 4), ((-0.06, 0.44), 3)):
        y = 0.0
        for k in range(count):
            wide, r = rng.uniform(0.095, 0.112), rng.uniform(0.32, 0.36)
            lean = 0.05 * k / count
            tyre(car, (cx + rng.uniform(-0.035, 0.035), y + wide, cz + rng.uniform(-0.035, 0.035)), (rng.uniform(-lean, lean), 1, rng.uniform(-lean, lean)), r, wide, (RUST, None, STEEL)[(k + count) % 3])
            y += wide * 2
    hub(car, (0.42, 0.91, -0.22), (0.15, 1, 0.1), 0.24, CHROME)
    hub(car, (-0.05, 0.72, 0.44), (-0.2, 1, 0.15), 0.22, RUST)
    tyre(car, (0.62, 0.31, 0.40), (0.70, 0.30, 0.62), 0.32, 0.10, ZINC)  # angelehnt
    hub(car, (-0.68, 0.17, 0.36), (-0.7, 0.45, 0.6), 0.19, MUSTARD)
    ground(car)


wreck_car("wreckCar", SAGE, 1, (0,), True)
wreck_car("wreckRed", rgb(176, 62, 48), 4, (1, 2), False)
wreck_van()
wreck_flipped()
crushed_stack()
scrap_bits()
drum()
steam_pipe()
fence()
gate()
car_tower()
wreck_nose()
girder_pile()
tyre_stack()

args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
target = args[0] if args else os.path.join(HOME, "..", "Unity", "Assets", "Resources", "ScrapyardModels.bytes")
lumen.save(target, [m.build() for m in models])

import struct

HERE = HOME
with open(os.path.join(HOME, "build_far_models.py"), encoding="utf-8") as far:
    exec(compile(far.read().split("models = read(")[0], "build_far_models.py", "exec"))
FAR = "wreckCar wreckRed wreckVan wreckRoof crushStack scrapFence carTower wreckNose girderPile tyreStack".split()
near = read(target)
rest = target + ".far"
lumen.save(rest, [simplify(name, *near[name], 0.17) for name in FAR])
data, more = bytearray(open(target, "rb").read()), open(rest, "rb").read()
os.remove(rest)
data[:4] = struct.pack("<i", struct.unpack_from("<i", data)[0] + len(FAR))
open(target, "wb").write(data + more[4:])
