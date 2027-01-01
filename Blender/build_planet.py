"""Baut Motorrad, Bewohner, Attraktionen, Schilder und Aufzug fuer den Car Planet: Unity/Assets/Resources/PlanetModels.bytes.

blender --background --factory-startup --python-exit-code 3 --python Blender/build_planet.py
Optional hinter "--": anderer Zielpfad.

Formen und Farben kommen aus build_highway.py und build_city.py (Plain = schlicht und billig, Car = weich schattiert).
x = rechts, y = oben, z = vorne, Meter. Ursprung am Boden in der Mitte, wenn nichts anderes dabeisteht.

Motorrad: Alle bike-Teile ausser bikeWheel, bikeRingWheel, bikeDirtWheel (Radmitte) und Augenteilen (Augmitte) haben den
Ursprung am Boden mitten unter dem Motorrad. Die Lenkergruppe (bikeSteer, bikeRingSteer, bikeDirtSteer) dreht um die Gerade
STEER_LOW - STEER_TOP. Die Dreiecke der Schmutzschichten liegen in zufaelliger Reihenfolge der Fladen, das Spiel zeichnet nur
den vorderen Anteil. Ringkratzer und Schmutz werden mit Strahlen auf die fertige Oberflaeche gelegt.
richTowerA, B und C ersetzen die gleichnamigen Haeuser aus VoyageModels.bytes, diese Datei muss danach geladen werden.
"""
import os

HOME = os.path.dirname(os.path.abspath(__file__))
with open(os.path.join(HOME, "build_city.py"), encoding="utf-8") as town:
    exec(compile(town.read().split("\n\nfor make in (barrier,")[0], "build_city.py", "exec"))

# Masse, die auch das Spiel kennt
WHEEL_R, AXLE = 0.345, 0.80
EYE = 0.2  # Radius des Augapfels wie in build_vehicles.py
STEER_LOW, STEER_TOP = Vector((0, 0.345, 0.80)), Vector((0, 1.22, 0.48))
BIKE_EYE = Vector((0, 1.02, 0.72))
PETROL, NIGHTBLUE, SUIT = rgb(62, 124, 124), rgb(34, 52, 104), rgb(38, 36, 46)
SIGNRED, SIGNBLUE, LILA = rgb(214, 34, 40), rgb(28, 92, 190), rgb(150, 84, 226)
noise3 = beast_forms.noise.noise


# ---------------------------------------------------------------- Auflagen: Kratzer, Ring und Schmutz

class Skin:
    """Oberflaeche eines fertigen Modells, auf die sich Auflagen projizieren lassen."""

    def __init__(self, *objects):
        verts, polys = [], []
        for obj in objects:
            base = len(verts)
            verts += [Vector((v.co.x, v.co.z, v.co.y)) for v in obj.data.vertices]
            polys += [tuple(base + i for i in p.vertices) for p in obj.data.polygons]
        self.tree = beast_forms.BVHTree.FromPolygons(verts, polys)

    def hit(self, start, aim):
        spot = self.tree.ray_cast(start, aim, 9)
        if spot[0] is None:
            return None
        return spot[0], spot[1] if spot[1].dot(aim) < 0 else -spot[1]

    def strip(self, model, line, aim, tone, lift=0.005, jump=0.07):
        """Band entlang line = [(Startpunkt, halbe Breite als Vektor)], projiziert entlang aim."""
        aim, rows = Vector(aim).normalized(), []
        for c, side in line:
            row = []
            for q in (-1, 0, 1):
                spot = self.hit(c + side * q, aim)
                row.append(None if spot is None else spot[0] + (spot[1] - aim).normalized() * lift)
            rows.append(row)
        for a, b in zip(rows, rows[1:]):
            for i in (0, 1):
                quad = [a[i], b[i], b[i + 1], a[i + 1]]
                if any(p is None for p in quad):
                    continue
                deep = [p.dot(aim) for p in quad]
                if max(deep) - min(deep) < jump:
                    model.faces.append((quad, tone))


def ring_line(centre, u, w, r, wide, seed, n=56, gap=()):
    """Kreis in der Ebene u, w mit unruhigem Rand, wie von einem Schluessel gezogen."""
    line = []
    for k in range(n + 1):
        a = TAU * k / n
        out = u * math.cos(a) + w * math.sin(a)
        rough = 1 + 0.30 * math.sin(9 * a + seed) * math.sin(4 * a + 1) + 0.25 * (noise_at(k % n, seed) - 0.5)
        line.append((centre + out * (r + 0.008 * math.sin(3 * a + seed)), out * wide * rough))
    return line


def scratch(skin, model, a, b, aim, wide, tone, lift=0.003, n=7):
    a, b, aim = Vector(a), Vector(b), Vector(aim)
    side = (b - a).cross(aim).normalized()
    skin.strip(model, [(a.lerp(b, k / n) + side * 0.006 * math.sin(k * 1.9), side * wide * (0.35 + 0.65 * math.sin(PI * (k + 0.4) / (n + 0.8)))) for k in range(n + 1)], aim, tone, lift)


MUD = (rgb(92, 70, 48), rgb(116, 90, 60), rgb(74, 58, 44), rgb(138, 114, 80), rgb(60, 50, 42))


def dirt_layer(name, skin, count, seed, throw, big=1.0, skip=None):
    """Viele getrennte Fladen knapp auf der Oberflaeche. throw(rng) liefert Startpunkt und Richtung."""
    layer, rng, blobs = Plain(name, 0.0), random.Random(seed), []
    tries = 0
    while len(blobs) < count and tries < count * 40:
        tries += 1
        start, aim = throw(rng)
        aim = aim.normalized()
        spot = skin.hit(start, aim)
        if spot is None or skip and skip(spot[0]):
            continue
        r = rng.uniform(0.018, 0.060) * big * (1.35 if spot[0].y < 0.45 else 1.0)
        u = aim.cross(Vector((0, 1, 0)) if abs(aim.y) < 0.9 else Vector((0, 0, 1))).normalized()
        w = aim.cross(u)
        run = rng.uniform(1.0, 1.7) if abs(aim.y) < 0.5 else 1.0  # Spritzer laufen nach unten
        tone, rim, turn = MUD[rng.randrange(5)], [], rng.uniform(0, TAU)
        for k in range(8):
            a, q = turn + TAU * k / 8, rng.uniform(0.65, 1.15)
            p = skin.hit(start + u * math.cos(a) * r * q + w * math.sin(a) * r * q * run, aim)
            if p is None or abs((p[0] - spot[0]).dot(aim)) > 0.05:
                break
            rim.append(p[0] + (p[1] - aim).normalized() * 0.008)
        if len(rim) < 8:
            continue
        middle = spot[0] + (spot[1] - aim).normalized() * rng.uniform(0.010, 0.014)
        blobs.append([([middle, rim[k], rim[(k + 1) % 8]], [mix(tone, DUST, 0.25), tone, tone]) for k in range(8)])
    rng.shuffle(blobs)
    for blob in blobs:
        layer.faces += blob
    return layer


def weather(car, tones, seed, first=0, wear=0.0):
    """Restlack, Grundierung und Rost: tones = alte Farbe -> neuer Lack. Nach unten rostet es staerker."""
    for i in range(first, len(car.faces)):
        points, color = car.faces[i]
        base = color[0] if isinstance(color[0], (list, tuple)) else color
        for old, new in tones:
            if all(abs(a - b) < 0.004 for a, b in zip(old, base)):
                def tone(p):
                    v = noise3(p * 5.5 + Vector((seed, 0, 0))) + 0.5 * noise3(p * 15 + Vector((0, seed, 0))) - 0.30 * (p.y - 0.6) + wear
                    ramp = ((0.06, mix(new, DUST, 0.18)), (0.15, rgb(176, 108, 66)), (0.26, RUST), (0.58, DARK_RUST))
                    for (a, low), (b, high) in zip(ramp, ramp[1:]):
                        if v < b:
                            return mix(low, high, max(0.0, (v - a) / (b - a)))
                    return DARK_RUST
                car.faces[i] = (points, [tone(p) for p in points])
                break


# ---------------------------------------------------------------- Motorrad

def bike_body():
    """Runder Kaeferrumpf mit Hoecker, Boxermotor und Bobber-Heck, halb schrottreif."""
    car = Car("bikeBody")
    car.grain = 0.080
    car.hull([(-0.72, 0.745, 0.85, 0.08, 0.10), (-0.60, 0.685, 0.86, 0.11, 0.13), (-0.50, 0.59, 0.865, 0.13, 0.145), (-0.41, 0.40, 0.87, 0.15, 0.155), (-0.25, 0.31, 0.88, 0.17, 0.160),
              (0.0, 0.28, 0.93, 0.175, 0.165), (0.20, 0.30, 0.98, 0.165, 0.160), (0.33, 0.39, 0.98, 0.13, 0.125), (0.41, 0.50, 0.96, 0.075, 0.075)],
             lambda z, h, s, y: COAL if h < 0.10 else TEAL, 34, 0.62, 0.065)
    # Hoecker mit cremefarbener Flanke und Mittelsteg
    car.loft([((0, 0.94, -0.04), 0.09, 0.05, TEAL), ((0, 0.97, 0.05), 0.17, 0.12, TEAL), ((0, 0.98, 0.18), 0.195, 0.16, TEAL), ((0, 0.985, 0.30), 0.155, 0.125, TEAL), ((0, 0.98, 0.385), 0.06, 0.06, TEAL)], 20)
    car.tube([(0, 1.01, -0.01), (0, 1.098, 0.07), (0, 1.142, 0.18), (0, 1.108, 0.30), (0, 1.02, 0.39)], 0.014, CREAM, 6)
    car.lathe((0.055, 1.125, 0.13), (0.25, 1, 0), [(0, 0.045, CHROME), (0.022, 0.048, CHROME), (0.034, 0.030, CHROME), (0.036, 0, CHROME)], 14)
    # Steuerkopf um die Lenkachse, Unterzuege und Schwinge
    axis = (STEER_TOP - STEER_LOW).normalized()
    at = lambda y: STEER_LOW + axis * ((y - STEER_LOW.y) / axis.y)
    car.tube([at(0.84), at(1.10)], 0.046, DARK_RUST, 12)
    for y in (0.85, 1.09):
        car.torus(at(y), axis, 0.046, 0.013, STEEL, 14, 6)
    car.tube([at(1.06) + Vector((0, 0, -0.03)), (0, 0.97, 0.36)], 0.045, DARK_RUST, 9)
    car.tube([at(0.87) + Vector((0, 0, -0.03)), (0, 0.70, 0.445), (0, 0.55, 0.395), (0, 0.42, 0.28)], 0.030, DARK_RUST, 8)
    for s in SIDES:
        car.tube([(s * 0.145, WHEEL_R, -AXLE), (s * 0.150, 0.37, -0.52), (s * 0.140, 0.42, -0.34)], 0.030, DARK_RUST, 8)
        car.lathe((s * 0.125, WHEEL_R, -AXLE), (s, 0, 0), [(0, 0.045, STEEL), (0.045, 0.045, STEEL), (0.052, 0.025, RUST), (0.075, 0.022, RUST), (0.078, 0, RUST)], 10)
        # Federbeine, das linke ist ein fremdes Ersatzteil
        car.tube([(s * 0.165, 0.38, -0.79), (s * 0.160, 0.80, -0.66)], 0.016, STEEL, 7)
        for k in range(6):
            q = 0.18 + 0.11 * k
            car.torus((s * 0.1645, 0.38 + 0.42 * q, -0.79 + 0.13 * q), (0, 0.95, 0.3), 0.036, 0.011, MUSTARD if s < 0 else RUST, 10, 5)
        # Boxerzylinder mit Kuehlrippen, rechts mit altem Topfdeckel geflickt
        c = Vector((0, 0.475, 0.285))
        car.lathe(c, (s, 0, 0), [(0.08, 0.070, STEEL), (0.235, 0.066, STEEL)], 14)
        for k in range(5):
            x = 0.150 + 0.022 * k
            car.lathe(c, (s, 0, 0), [(x, 0.066, STEEL), (x, 0.092, ZINC if k % 2 else RUST), (x + 0.008, 0.092, ZINC if k % 2 else RUST), (x + 0.008, 0.066, STEEL)], 14)
        car.lathe(c, (s, 0, 0), [(0.255, 0.086, BRASS if s > 0 else COAL), (0.275, 0.082, BRASS if s > 0 else COAL), (0.292, 0.045, BRASS if s > 0 else COAL), (0.295, 0, STEEL)], 14)
        car.tube([(s * 0.27, 0.53, 0.29), (s * 0.24, 0.62, 0.32), (s * 0.12, 0.70, 0.36)], 0.010, (MUSTARD, RED)[s > 0], 5)
        # Runder Motordeckel mit Schrauben
        car.lathe((0, 0.47, -0.05), (s, 0, 0), [(0.155, 0.135, STEEL), (0.185, 0.130, STEEL), (0.196, 0.108, ZINC), (0.190, 0.080, DARK_RUST), (0.200, 0.045, ZINC), (0.203, 0, ZINC)], 20)
        for k in range(5):
            a = TAU * k / 5 + 0.4
            if (s, k) != (1, 2):  # eine Schraube fehlt
                car.ball((s * 0.194, 0.47 + 0.108 * math.sin(a), -0.05 + 0.108 * math.cos(a)), 0.011, CHROME, 5, 4)
        # Fussrasten fuer Fahrer und Beifahrer
        for y, z, x in ((0.36, 0.12, 0.40), (0.42, -0.42, 0.36)):
            car.tube([(s * 0.13, y - 0.02, z), (s * (x - 0.13), y - 0.005, z)], 0.015, STEEL, 6)
            car.tube([(s * (x - 0.13), y, z), (s * x, y, z)], 0.021, RUBBER, 8)
        # Seitentasche des Rahmens unter der Bank
        for k in range(3):
            car.box((s * 0.158, 0.70 + 0.040 * k, -0.40), (0.012, 0.014, 0.13), COAL)
    # Auspuff: rechts Trompete mit ausgefranstem Rand, links kurz und mit Verband
    car.tube([(0.22, 0.41, 0.31), (0.245, 0.31, 0.25), (0.225, 0.275, 0.08), (0.215, 0.275, -0.45), (0.225, 0.30, -0.70)], [0.030, 0.032, 0.036, 0.042, 0.046], RUST, 10)
    trumpet, turn = Vector((0.225, 0.30, -0.68)), Vector((0.05, 0.30, -1)).normalized()
    car.lathe(trumpet, turn, [(0, 0.045, RUST), (0.16, 0.056, RUST), (0.33, 0.082, RUST), (0.36, 0.090, DARK_RUST), (0.33, 0.070, COAL), (0.12, 0, COAL)], 16)
    car.tube([(-0.22, 0.41, 0.31), (-0.245, 0.31, 0.25), (-0.225, 0.28, 0.08), (-0.215, 0.29, -0.36), (-0.235, 0.25, -0.62)], [0.030, 0.032, 0.036, 0.042, 0.040], RUST, 10)
    car.lathe((-0.235, 0.25, -0.61), (-0.10, -0.15, -1), [(0, 0.040, DARK_RUST), (0.05, 0.034, DARK_RUST), (0.02, 0.026, COAL), (-0.02, 0, COAL)], 10)
    for k in range(4):
        car.torus((-0.217, 0.286, -0.16 - 0.038 * k), (0.1, 0, 1), 0.043, 0.011, CREAM, 12, 5)
    car.tube([(-0.222, 0.29, -0.50), (-0.19, 0.40, -0.48), (-0.14, 0.44, -0.46)], 0.007, CHROME, 5)  # Draht haelt das Rohr
    # Sitzbank fuer zwei mit Klebeband-Kreuz, an den Raendern quillt Polster heraus
    def saddle(z, h, side, y):
        worn = soft(side * 2.0, y * 3, z * 5.5, 21)
        if h > 0.6 and worn > 0.55:
            return rgb(206, 188, 142)
        if abs(abs(z + 0.36) - (side + 0.1) * 0.10) < 0.018 and h > 0.5 and abs(side) < 0.75:
            return ZINC
        return mix(LEATHER, COAL, 0.55) if h < 0.35 else mix(LEATHER, COAL, 0.25) if worn < 0.2 else LEATHER
    car.hull([(-1.00, 0.90, SEAT_Y + 0.045, 0.10, 0.09), (-0.93, 0.85, SEAT_Y + 0.030, 0.155, 0.145), (-0.70, 0.845, SEAT_Y, 0.175, 0.165), (-0.46, 0.845, SEAT_Y + 0.014, 0.175, 0.165), (-0.22, 0.845, SEAT_Y, 0.17, 0.155), (-0.02, 0.86, SEAT_Y + 0.012, 0.13, 0.115)], saddle, 26, 0.5, 0.06)
    car.tube([(-0.14, 0.87, -0.90), (-0.13, 1.03, -1.05), (0.13, 1.00, -1.06), (0.14, 0.87, -0.90)], 0.017, STEEL, 7)  # Haltebuegel, leicht schief
    # Bobber-Heck mit zwei kleinen Flossen und gesprungenem Ruecklicht
    car.fender(0.0001, WHEEL_R, -AXLE, 0.395, 0.150, TEAL, 0.62, PI + 0.02, 0.028, STEEL)
    for s in SIDES:
        car.sheet([(s * 0.120, 0.66, -0.97), (s * 0.130, 0.765, -1.01), (s * 0.155, 0.85 if s > 0 else 0.80, -1.19), (s * 0.135, 0.60, -1.12)], mix(PETROL, RUST, 0.25), 0.014, 0)
    car.lathe((0, 0.62, -1.205), (0, 0.15, -1), [(-0.02, 0.060, STEEL), (0.025, 0.062, STEEL), (0.030, 0.050, rgb(126, 32, 34)), (0.055, 0.030, rgb(150, 40, 40)), (0.062, 0, rgb(150, 40, 40))], 14)
    car.box((0.015, 0.44, -1.225), (0.20, 0.10, 0.012), ZINC, (0.15, 0, 0.14))  # verbogenes leeres Blech
    # Kette, Seitenstaender, lose Kabel
    for y in (0.40, 0.30):
        car.tube([(-0.150, y, -0.80), (-0.165, 0.47 + (y - 0.35), -0.30)], 0.009, COAL, 4)
    car.lathe((-0.140, WHEEL_R, -AXLE), (-1, 0, 0), [(0, 0.062, RUST), (0.012, 0.062, RUST), (0.013, 0, RUST)], 14)
    car.tube([(-0.15, 0.33, -0.16), (-0.27, 0.17, -0.20), (-0.35, 0.025, -0.24)], 0.017, STEEL, 6)
    car.box((-0.36, 0.015, -0.245), (0.09, 0.02, 0.06), STEEL)
    car.tube([(0.03, 1.00, 0.50), (0.13, 0.86, 0.44), (0.17, 0.74, 0.34), (0.12, 0.62, 0.38)], 0.009, RED, 5)
    weather(car, ((TEAL, PETROL),), 3.7)
    weather(car, ((CREAM, rgb(226, 210, 176)),), 9.1, wear=-0.05)
    car.sheet_metal(1, 0.80, 0.27, 0.13, 0.10, 0, True)
    car.sheet_metal(-1, 0.74, 0.12, 0.17, 0.12, 0, True)
    return car


def bike_steer():
    """Gabel, Lenker, Vorderfender und Lampenhelm. Das Auge setzt das Spiel an BIKE_EYE davor."""
    car = Car("bikeSteer")
    car.grain = 0.070
    axis = (STEER_TOP - STEER_LOW).normalized()
    slope_ = Vector((0, axis.y, axis.z))
    leg = lambda s, t, x=0.152: Vector((s * x, WHEEL_R, AXLE)) + slope_ * t
    for s in SIDES:
        car.tube([leg(s, -0.03), leg(s, 0.30)], [0.034, 0.036], STEEL, 10)
        car.tube([leg(s, 0.28), leg(s, 0.88)], 0.024, ZINC, 9)
        for k in range(5):  # Faltenbalg, links zerrissen
            if s > 0 or k != 3:
                car.torus(leg(s, 0.31 + 0.036 * k), axis, 0.030, 0.012, RUBBER, 12, 5)
        car.lathe((s * 0.125, WHEEL_R, AXLE), (s, 0, 0), [(0, 0.045, STEEL), (0.06, 0.045, STEEL), (0.066, 0.024, RUST), (0.085, 0.022, RUST), (0.088, 0, RUST)], 10)
    for t, wide in ((0.52, 0.36), (0.80, 0.36)):  # Gabelbruecken
        car.box(tuple(STEER_LOW + axis * t), (wide, 0.034, 0.075), STEEL, (math.atan2(axis.z, axis.y), 0, 0))
    # Vorderfender und schiefes Grinsen
    car.fender(0.0001, WHEEL_R, AXLE, 0.372, 0.128, TEAL, 0.30, 1.92, 0.022, STEEL)
    grin = [(-0.105, 0.700, 1.035), (-0.060, 0.662, 1.075), (0.0, 0.650, 1.090), (0.062, 0.668, 1.072), (0.112, 0.722, 1.018)]
    car.tube(grin, 0.017, CHROME, 8)
    for a, b in zip(grin, grin[1:]):
        m = (Vector(a) + Vector(b)) / 2
        if a[0] != 0.0:  # ein Zahn fehlt
            car.box((m.x, m.y + 0.020, m.z + 0.006), (0.026, 0.034, 0.012), CREAM)
    # Lampenhelm mit Schirm. Hinten leuchten lila Schlitze, damit man das Auge auch von hinten ahnt
    x, y, z = BIKE_EYE
    car.lathe((0, y, 0), (0, 0, 1), [(0.415, 0, TEAL), (0.420, 0.055, TEAL), (0.455, 0.115, TEAL), (0.515, 0.165, TEAL), (0.580, 0.202, TEAL), (0.640, 0.220, TEAL), (0.665, 0.226, STEEL), (0.682, 0.216, STEEL), (0.672, 0.203, STEEL), (0.625, 0.196, COAL), (0.555, 0.150, COAL), (0.535, 0, COAL)], 26)
    car.torus((0, y, 0.668), (0, 0, 1), 0.217, 0.016, CHROME, 26, 6)
    for k in range(7):
        a = PI * (0.12 + 0.76 * k / 6)
        e = Vector((math.cos(a), math.sin(a), 0))
        car.bar(Vector((0, y, 0.448)) + e * 0.118, Vector((0, y, 0.505)) + e * 0.168, 0.011, LILA, 6)
    for i in range(10):  # Schirm als Braue, links haengt er tiefer
        def brow(k, deep):
            a = PI * (0.12 + 0.76 * k / 10)
            r = 0.238 + 0.004 * deep - 0.012 * (k / 10) * deep
            return Vector((math.cos(a) * r, y + math.sin(a) * r - 0.018 * deep * (k / 10), 0.655 + 0.150 * deep * math.sin(PI * (0.12 + 0.76 * k / 10)) ** 0.7))
        up = Vector((0, 0.012, 0))
        for lift in (Vector(), up):
            car.raw([brow(i, 0) + lift, brow(i + 1, 0) + lift, brow(i + 1, 1) + lift, brow(i, 1) + lift], TEAL)
        car.raw([brow(i, 1), brow(i + 1, 1), brow(i + 1, 1) + up, brow(i, 1) + up], STEEL)
    car.box((0, 0.862, 0.565), (0.075, 0.085, 0.060), STEEL, (math.atan2(axis.z, axis.y), 0, 0))
    # Lenker mit Griffen, ein Hebel ist abgebrochen, nur links haengt noch ein Spiegel
    for s in SIDES:
        car.tube([(s * 0.05, 1.105, 0.522), (s * 0.055, 1.205, 0.488)], 0.020, STEEL, 7)
        car.tube([(0, 1.215, 0.488), (s * 0.12, 1.232, 0.492), (s * 0.23, 1.215, 0.455), (s * 0.34, 1.170, 0.400), (s * 0.425, 1.135, 0.355)], 0.020, ZINC, 8)
        car.tube([(s * 0.265, 1.200, 0.438), (s * 0.34, 1.170, 0.400), (s * 0.435, 1.131, 0.350)], 0.033, RUBBER, 9)
        car.torus((s * 0.262, 1.202, 0.440), (s * 0.85, -0.3, -0.42), 0.036, 0.009, STEEL, 12, 5)
        end = 0.41 if s < 0 else 0.30
        car.tube([(s * 0.245, 1.215, 0.470), (s * 0.27, 1.205, 0.500), (s * end, 1.165 if s < 0 else 1.19, 0.440 if s < 0 else 0.485)], 0.010, CHROME, 6)
    car.tube([(-0.20, 1.225, 0.465), (-0.245, 1.330, 0.480), (-0.285, 1.385, 0.470)], 0.009, STEEL, 6)
    car.lathe((-0.305, 1.415, 0.478), (0.10, -0.12, -1), [(-0.022, 0, RUST), (-0.018, 0.040, RUST), (0, 0.066, RUST), (0.010, 0.066, STEEL), (0.008, 0.056, SHINE_GLASS), (0.008, 0, SHINE_GLASS)], 16)
    car.tube([(0.20, 1.225, 0.465), (0.222, 1.280, 0.470)], 0.009, STEEL, 6)
    car.tube([(-0.24, 1.205, 0.47), (-0.21, 1.02, 0.585), (-0.165, 0.80, 0.665), (-0.175, 0.52, 0.76)], 0.008, COAL, 5)
    car.tube([(0.24, 1.205, 0.47), (0.24, 1.06, 0.50), (0.205, 0.98, 0.52)], 0.008, MUSTARD, 5)
    weather(car, ((TEAL, PETROL),), 5.3, wear=0.04)
    return car


def bike_wheel():
    """Ein Rad, Achse x, Ursprung in der Mitte. Eine Speiche ist ein Holzstueck, eine fehlt, ein Flicken klebt auf dem Reifen."""
    car, r, w = Car("bikeWheel"), WHEEL_R, 0.098
    car.grain = 0.075
    car.lathe((0, 0, 0), (1, 0, 0), [(-0.70 * w, 0.66 * r, RUBBER), (-1.0 * w, 0.76 * r, CREAM), (-1.0 * w, 0.84 * r, RUBBER), (-0.80 * w, 0.95 * r, RUBBER), (-0.35 * w, 0.985 * r, RUBBER), (0.35 * w, 0.985 * r, RUBBER), (0.80 * w, 0.95 * r, RUBBER), (1.0 * w, 0.84 * r, RUBBER), (1.0 * w, 0.76 * r, CREAM), (0.70 * w, 0.66 * r, RUST), (0.45 * w, 0.62 * r, DARK_RUST), (-0.45 * w, 0.62 * r, DARK_RUST), (-0.70 * w, 0.66 * r, RUST)], 28)
    for k in range(22):  # Stollen, zwei sind abgefahren
        if k in (5, 6):
            continue
        a = TAU * k / 22
        e, u = Vector((0, math.sin(a), math.cos(a))), Vector((0, math.cos(a), -math.sin(a))) * r * 0.075
        for s in SIDES:
            c = e * (r * 1.0) + Vector((s * w * (0.42 if k % 2 else 0.20), 0, 0))
            d = Vector((w * 0.30, 0, 0))
            quad = [c - d - u, c + d - u, c + d + u, c - d + u]
            car.raw(quad, RUBBER)
            for i in range(4):
                p, q = quad[i], quad[(i + 1) % 4]
                car.raw([p, q, q - e * r * 0.045, p - e * r * 0.045], RUBBER)
    car.lathe((0, 0, 0), (1, 0, 0), [(-0.115, 0, STEEL), (-0.115, 0.034, STEEL), (-0.085, 0.052, RUST), (-0.02, 0.045, STEEL), (0.02, 0.045, STEEL), (0.085, 0.052, RUST), (0.115, 0.034, STEEL), (0.115, 0, STEEL)], 14)
    for k in range(9):
        a = TAU * k / 9 + 0.2
        if k == 4:
            continue
        e = Vector((0, math.sin(a), math.cos(a)))
        s = 1 if k % 2 else -1
        if k == 7:
            car.tube([e * 0.045, e * r * 0.63], 0.019, rgb(176, 128, 76), 6)
            for q in (0.35, 0.42):
                car.torus(e * r * q, e, 0.022, 0.006, CREAM, 8, 4)
        else:
            car.tube([e * 0.045 + Vector((s * 0.055, 0, 0)), e * r * 0.63 + Vector((s * 0.018, 0, 0))], 0.011, ZINC if k % 3 else RUST, 6)
    car.torus((0.030, 0, 0), (1, 0, 0), 0.095, 0.010, DARK_RUST, 18, 5)  # Bremsscheibe
    for s in SIDES:
        a = 1.9
        e, u = Vector((0, math.sin(a), math.cos(a))), Vector((0, math.cos(a), -math.sin(a)))
        c = e * r * 0.80 + Vector((s * (w + 0.006), 0, 0))
        car.raw([c - u * 0.045 - e * 0.030, c + u * 0.045 - e * 0.034, c + u * 0.040 + e * 0.032, c - u * 0.045 + e * 0.028], MUSTARD)
    weather(car, ((CREAM, rgb(214, 200, 170)),), 2.2, wear=0.02)
    return car


def bike_eye():
    """Ein einziges Auge, Masse und Drehsinn wie carEye und carLid. bikeIris ist grau, das Spiel faerbt sie lila."""
    on = lambda a, j, seg, r: Vector((r * math.sin(math.radians(a)) * math.cos(TAU * j / seg), r * math.sin(math.radians(a)) * math.sin(TAU * j / seg), r * math.cos(math.radians(a))))
    def bands(model, rows, r, seg=26):
        for (a0, _), (a1, tone) in zip(rows, rows[1:]):
            for k in range(seg):
                quad = [on(a0, k, seg, r), on(a0, k + 1, seg, r), on(a1, k + 1, seg, r), on(a1, k, seg, r)]
                model.raw(quad[1:] if a0 == 0 else quad[:3] if a1 == 180 else quad, tone)
    ball = Car("bikeEyeball")
    bands(ball, [(0, INK), (30, INK), (54, INK)] + [(a, WHITE) for a in (66, 78, 90, 106, 124, 146, 180)], EYE)
    for x, y, wide in ((-0.062, 0.076, 10), (0.052, -0.054, 5)):  # Glanzlichter vor der Iris
        n = Vector((x, y, math.sqrt(EYE * EYE - x * x - y * y))).normalized()
        u = n.cross(Vector((0, 1, 0))).normalized()
        w = n.cross(u)
        edge = [(n * math.cos(math.radians(wide)) + (u * math.cos(TAU * k / 12) + w * math.sin(TAU * k / 12)) * math.sin(math.radians(wide))) * 0.2055 for k in range(12)]
        for k in range(12):
            ball.raw([n * 0.2062, edge[k], edge[(k + 1) % 12]], WHITE)
    iris = Plain("bikeIris", 0.0)
    grey = lambda v: (v, v, v)
    for (a0, _), (a1, tone) in zip([(0, 0), (12, INK), (23, INK), (32, 1.0), (43, 0.86), (51, 0.70), (57, 0.42)], [(0, 0), (12, INK), (23, INK), (32, 1.0), (43, 0.86), (51, 0.70), (57, 0.42)][1:]):
        for k in range(26):
            quad = [on(a0, k, 26, 0.2025), on(a0, k + 1, 26, 0.2025), on(a1, k + 1, 26, 0.2025), on(a1, k, 26, 0.2025)]
            c = tone if isinstance(tone, tuple) else grey(tone * (0.90 if k % 2 and a1 in (43, 51) else 1.0))
            iris.faces.append((quad[1:] if a0 == 0 else quad, c))
    lid = Car("bikeLid")
    shell = lambda r, t, p: Vector((r * math.cos(t), r * math.sin(t) * math.sin(p), r * math.sin(t) * math.cos(p)))
    inner, outer, wide, deep = 0.209, 0.218, 20, 14
    for i in range(wide):
        t0, t1 = PI * i / wide, PI * (i + 1) / wide
        for j in range(deep):
            p0, p1 = math.radians(150 * j / deep), math.radians(150 * (j + 1) / deep)
            for r in (inner, outer):
                quad = [shell(r, t0, p0), shell(r, t1, p0), shell(r, t1, p1), shell(r, t0, p1)]
                lid.raw(quad[1:] if i == 0 else quad[:3] if i == wide - 1 else quad, TEAL)
        for p in (0, math.radians(150)):
            lid.raw([shell(inner, t0, p), shell(inner, t1, p), shell(outer, t1, p), shell(outer, t0, p)], DARK_RUST)
    lid.tube([shell(outer, PI * k / 12, 0.03) for k in range(1, 12)], 0.008, DARK_RUST, 7)
    weather(lid, ((TEAL, PETROL),), 7.7, wear=-0.12)
    return ball, iris, lid


def bike_ring(names, body, steer, wheel, lift=0.005, n=56):
    """Weisser Ringkratzer. Von jeder Seite sieht man einen Kreis: Rumpf links und rechts, Tank von oben, Lampe vorne, Heck hinten."""
    X, Y, Z = Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1))
    on = Plain(names[0], 0.0)
    for s in SIDES:
        body.strip(on, ring_line(Vector((s * 2, 0.625, -0.055)), Z, Y, 0.288, 0.030, 1 + s, n), -X * s, WHITE, lift, 0.12)
        # Verbindung vom Seitenkreis ueber den Tank
        line = [(Vector((s * 0.02 + s * 0.17 * k / 6, 3, 0.075 - 0.012 * k)), Z * (0.026 + 0.006 * math.sin(k * 2.3))) for k in range(7)]
        body.strip(on, line, -Y, WHITE, lift, 0.10)
    body.strip(on, ring_line(Vector((0, 3, 0.185)), X, Z, 0.105, 0.021, 4, n // 2), -Y, WHITE, lift, 0.08)
    body.strip(on, ring_line(Vector((0, 0.625, -3)), X, Y, 0.106, 0.024, 6, n // 2), Z, WHITE, lift, 0.12)
    # Schweif ueber das Heck bis zur Bank
    body.strip(on, [(Vector((0.02 * math.sin(k), 3, -1.02 - 0.03 * k)), X * (0.022 + 0.006 * math.sin(k * 1.7))) for k in range(6)], -Y, WHITE, lift, 0.10)
    front = Plain(names[1], 0.0) if names[1] != names[0] else on
    steer.strip(front, ring_line(Vector((0, BIKE_EYE.y, 3)), X, Y, 0.221, 0.017, 2, n), -Z, WHITE, lift, 0.10)
    for s in SIDES:  # Kreis auf dem Helm, von der Seite und von hinten
        steer.strip(front, ring_line(Vector((s * 2, BIKE_EYE.y, 0.585)), Z, Y, 0.075, 0.017, 3 + s, n // 2), -X * s, WHITE, lift, 0.08)
    steer.strip(front, ring_line(Vector((0, BIKE_EYE.y, -3)), X, Y, 0.150, 0.018, 5, n // 2), Z, WHITE, lift, 0.10)
    steer.strip(front, [(Vector((-0.12 + 0.024 * k, 0.60 + 0.013 * k, 3)), Y * (0.016 + 0.005 * math.sin(k * 2.1))) for k in range(11)], -Z, WHITE, lift, 0.10)
    tyre = Plain(names[2], 0.0) if names[2] != names[0] else on
    for s in SIDES:
        line = ring_line(Vector((s * 2, 0, 0)), Z, Y, 0.279, 0.018, 7 + s, n)
        for a, b in ((0, 0.40), (0.46, 0.80), (0.86, 1.0)):  # Luecken, damit man die Drehung sieht
            wheel.strip(tyre, line[int(a * n):int(b * n) + 1], -X * s, WHITE, lift, 0.05)
    return on, front, tyre


def bike_dirt(body, steer, wheel):
    aims = (Vector((1, 0, 0)), Vector((-1, 0, 0)), Vector((0, -1, 0)), Vector((0, 0, 1)), Vector((0, 0, -1)))
    def throw(low, high):
        def pick(rng):
            aim = aims[(0, 0, 0, 1, 1, 1, 2, 2, 3, 4)[rng.randrange(10)]] + Vector((rng.uniform(-0.25, 0.25), rng.uniform(-0.25, 0.25), rng.uniform(-0.25, 0.25)))
            p = Vector([rng.uniform(a, b) for a, b in zip(low, high)])
            p.y = low[1] + (high[1] - low[1]) * rng.random() ** 1.35
            return p - aim.normalized() * 2.5, aim
        return pick
    # Auch ganz verdreckt bleibt der Ringkratzer zu ahnen: auf ihm haelt nur ein Teil der Fladen
    on_ring = lambda p: abs(math.hypot(p.y - 0.625, p.z + 0.055) - 0.288) < 0.050 and noise_at(int(p.x * 9000), p.z) > 0.30
    dirt_layer("bikeDirt", body, 190, 31, throw((-0.16, 0.28, -1.12), (0.16, 1.05, 0.38)), 1.0, on_ring)
    near_eye = lambda p: (p - BIKE_EYE).length < 0.235 and p.z > 0.60
    dirt_layer("bikeDirtSteer", steer, 56, 32, throw((-0.17, 0.36, 0.45), (0.17, 1.22, 1.10)), 0.80, near_eye)
    def around(rng):
        a, r = rng.uniform(0, TAU), rng.uniform(0.20, 0.33)
        if rng.random() < 0.7:
            s = rng.choice(SIDES)
            return Vector((s * 2, r * math.sin(a), r * math.cos(a))), Vector((-s, 0, 0))
        e = Vector((0, math.sin(a), math.cos(a)))
        return e * 2 + Vector((rng.uniform(-0.06, 0.06), 0, 0)), -e
    dirt_layer("bikeDirtWheel", wheel, 40, 33, around, 0.75)


def bike_scratches(car, seed, skin, box):
    """Blanke Schrammen auf dem Blech, gehoeren fest zum Modell."""
    rng = random.Random(seed)
    (y0, y1), (z0, z1) = box
    for k in range(22):
        s = SIDES[k % 2]
        a = Vector((s * 2, rng.uniform(y0, y1), rng.uniform(z0, z1)))
        b = a + Vector((0, rng.uniform(-0.10, 0.05), rng.uniform(0.08, 0.20) * rng.choice(SIDES)))
        scratch(skin, car, a, b, (-s, 0, 0), rng.uniform(0.003, 0.007), (ZINC, rgb(190, 180, 160), DARK_RUST)[k % 3])


# ---------------------------------------------------------------- Leichte Teile fuer die Bewohner

def disc_wheel(car, x, y, z, r, w, hub=CHROME, band_=CREAM, seg=18):
    s = 1 if x >= 0 else -1
    car.lathe((x, y, z), (s, 0, 0), [(-w, 0, COAL), (-w, 0.84 * r, RUBBER), (-0.6 * w, r, RUBBER), (0.6 * w, r, RUBBER), (w, 0.86 * r, RUBBER), (1.03 * w, 0.74 * r, band_), (w, 0.60 * r, COAL), (0.8 * w, 0.54 * r, hub), (0.96 * w, 0.20 * r, hub), (1.10 * w, 0, hub)], seg)


def arch(car, x, y, z, r, wide, color, lip=CHROME, start=0.0, end=PI, thick=0.05, steps=12):
    """Kotfluegel mit wenigen Flaechen, aussen gewoelbt."""
    s = 1 if x >= 0 else -1
    rows = [(-wide, 0.0), (-wide * 0.6, thick), (wide * 0.45, thick * 1.15), (wide, thick * 0.4), (wide, -0.02)]
    at = lambda a, q, g: Vector((x + s * q, y + math.sin(a) * (r + g), z + math.cos(a) * (r + g)))
    for i in range(steps):
        a, b = start + (end - start) * i / steps, start + (end - start) * (i + 1) / steps
        for k, ((p, g), (q, h)) in enumerate(zip(rows, rows[1:])):
            car.raw([at(a, p, g), at(b, p, g), at(b, q, h), at(a, q, h)], lip if k == 3 else color)
        car.raw([at(a, -wide, 0), at(b, -wide, 0), at(b, wide, -0.02), at(a, wide, -0.02)], COAL)
    for a in (start, end):
        car.raw([at(a, p, g) for p, g in rows], color)


def light_bar(car, y, z, wide=1.1):
    """Balken ohne Leuchten: dunkle blaue und rote Hauben, das Licht setzt das Spiel."""
    car.box((0, y + 0.03, z), (wide * 0.55, 0.06, 0.20), COAL)
    car.box((0, y + 0.075, z), (wide, 0.045, 0.22), CHROME)
    for s in SIDES:
        car.loft([((s * 0.10, y + 0.15, z), 0.085, 0.065, rgb(26, 46, 120) if s < 0 else rgb(120, 24, 34)), ((s * wide * 0.46, y + 0.15, z), 0.085, 0.065, rgb(26, 46, 120) if s < 0 else rgb(120, 24, 34))], 10)
    car.box((0, y + 0.13, z), (0.10, 0.10, 0.18), CHROME)


def star(model, c, axis, r, tone, points=5):
    c, n = Vector(c), Vector(axis).normalized()
    u = Vector((0, 1, 0)) if abs(n.y) < 0.9 else Vector((0, 0, 1))
    w = n.cross(u).normalized()
    ring = [c + (u * math.cos(PI * k / points) + w * math.sin(PI * k / points)) * r * (0.42 if k % 2 else 1) for k in range(points * 2)]
    for k in range(points * 2):
        model.raw([c + n * r * 0.18, ring[k], ring[(k + 1) % (points * 2)]], mix(tone, INK, 0.12 * (k % 2)))


# ---------------------------------------------------------------- 07 Kellner-Auto, Mauer, Pokal

WAITER_EYE, MIRROR_AT = Vector((0.54, 0.80, 1.86)), Vector((1.32, 1.30, 2.42))


def waiter_car():
    """Kellner im Smoking: schwarzer Lack, weisse Hemdbrust auf Haube und Grill, Fliege, Tuch ueber dem linken Arm."""
    car = Car("waiterCar")
    car.grain = 0.10
    WHITE_, satin = rgb(244, 240, 232), rgb(66, 62, 78)
    def tux(z, h, side, y):
        if h < 0.12:
            return COAL
        wedge = 0.18 + 0.36 * max(0, min(1, (h - 0.25) / 0.6))
        if z > 0.95 and h > 0.22 and abs(side) < wedge:
            return WHITE_
        if z > 0.95 and h > 0.22 and abs(side) < wedge + 0.16:
            return satin
        return SUIT
    car.hull([(-1.92, 0.40, 0.84, 0.66, 0.56), (-1.60, 0.32, 0.98, 0.80, 0.70), (-0.6, 0.30, 1.03, 0.84, 0.76), (0.6, 0.30, 1.03, 0.84, 0.76), (1.35, 0.32, 0.99, 0.78, 0.66), (1.80, 0.38, 0.88, 0.66, 0.54)], tux, 34, 0.46, 0.14)
    cabin(car, [(-1.25, 0.94, 1.10, 0.66, 0.60), (-0.95, 0.95, 1.46, 0.72, 0.58), (-0.3, 0.95, 1.60, 0.74, 0.58), (0.3, 0.95, 1.55, 0.74, 0.58), (0.68, 0.94, 1.26, 0.72, 0.60), (0.90, 0.92, 1.07, 0.68, 0.62)], 0.80, ((-1.2, -0.82), (-0.24, -0.14), (0.28, 0.38)), SUIT, 0.36, -0.90)
    for x in (-0.80, 0.80):
        for z in (1.18, -1.18):
            arch(car, x * 0.98, 0.38, z, 0.43, 0.19, SUIT)
            disc_wheel(car, x, 0.37, z, 0.37, 0.15, CHROME, WHITE_)
    car.lamp(tuple(WAITER_EYE - Vector((0, 0, 0.07))), 0.19, SUIT)
    # Fliege unter dem Grill, Perlenknoepfe auf der Hemdbrust
    for s in SIDES:
        car.loft([((s * 0.03, 0.62, 1.93), 0.035, 0.045, CARPET), ((s * 0.15, 0.62, 1.94), 0.045, 0.105, CARPET), ((s * 0.24, 0.62, 1.92), 0.040, 0.125, CARPET)], 9)
    car.ball((0, 0.62, 1.95), (0.055, 0.06, 0.05), mix(CARPET, INK, 0.25), 8, 6)
    for y, z in ((0.955, 1.62), (1.005, 1.40), (1.035, 1.16)):
        car.ball((0, y - 0.02, z), 0.030, GOLD, 7, 5)
    car.smile(0.47, 1.90, 0.22, 0.05, INK)
    car.bumper(1.97, 0.36, 0.80, CHROME, r=0.045)
    car.bumper(-1.98, 0.44, 0.80, CHROME, r=0.045)
    # Zylinder auf dem Dach, leicht schief
    car.lathe((0.12, 1.58, -0.30), (0.14, 1, 0), [(0, 0, SUIT), (0, 0.30, SUIT), (0.03, 0.30, satin), (0.035, 0.19, SUIT), (0.10, 0.19, CARPET), (0.105, 0.185, SUIT), (0.34, 0.20, SUIT), (0.35, 0, satin)], 18)
    # Rechter Arm mit weissem Handschuh haelt den Griff des Spiegels
    hand = MIRROR_AT + Vector((0, -0.86, 0))
    car.ball((0.80, 0.72, 1.45), 0.11, satin, 10, 7)
    car.tube([(0.80, 0.72, 1.45), (1.24, 0.56, 1.76), (1.38, 0.45, 2.14), hand + Vector((0.02, 0, -0.10))], [0.075, 0.080, 0.070, 0.058], SUIT, 10)
    car.lathe(hand + Vector((0.03, 0, -0.14)), (-0.1, 0, -1), [(0, 0.075, WHITE_), (0.05, 0.080, WHITE_), (0.055, 0.0, WHITE_)], 12)
    car.ball(hand + Vector((0, 0, -0.03)), (0.075, 0.085, 0.085), WHITE_, 10, 7)
    for k in range(4):
        y = hand.y - 0.055 + 0.036 * k
        car.tube([(hand.x + 0.05, y, hand.z - 0.05), (hand.x + 0.055, y, hand.z + 0.035), (hand.x - 0.015, y, hand.z + 0.062), (hand.x - 0.055, y, hand.z + 0.02)], 0.019, WHITE_, 6)
    # Linker Arm angewinkelt mit Serviertuch
    car.ball((-0.80, 0.72, 1.45), 0.11, satin, 10, 7)
    car.tube([(-0.80, 0.72, 1.45), (-1.10, 0.54, 1.66), (-1.00, 0.49, 2.02), (-0.66, 0.49, 2.16)], [0.075, 0.078, 0.065, 0.055], SUIT, 10)
    car.ball((-0.60, 0.49, 2.18), (0.085, 0.07, 0.07), WHITE_, 10, 7)
    drape = lambda q, t: Vector((-1.04 + 0.30 * q, 0.57 - 0.05 * abs(t) - 0.30 * max(0, abs(t) - 0.25), 1.98 + 0.09 * q + 0.10 * t + 0.03 * math.sin(7 * q) * abs(t)))
    for i in range(5):
        for j in range(8):
            t0, t1 = -1 + j / 4, -1 + (j + 1) / 4
            car.raw([drape(i / 5, t0), drape((i + 1) / 5, t0), drape((i + 1) / 5, t1), drape(i / 5, t1)], WHITE_ if j not in (0, 7) else BLUSH)
    for s in SIDES:
        car.handle(s * 0.83, 0.90, -0.16, GOLD)
        car.ball((s * 0.50, 0.72, -1.93), (0.11, 0.07, 0.04), EMBER, 9, 6)


def waiter_mirror():
    """Grosser Handspiegel, Ursprung in der Mitte des Glases, Flaeche nach +z, Griff nach unten bis -1.0."""
    glass = Plain("waiterMirror", 0.0)
    n, a, b = 64, 0.52, 0.68
    def at(k, q, z):
        x, y = math.cos(TAU * k / n), math.sin(TAU * k / n)
        radial = q / (x**6 + y**6)**(1/6)  # gleiche Rundung wie ClubPrint.shader
        return a * x * radial, b * y * radial, z
    deep, light = rgb(150, 190, 204), rgb(226, 242, 246)
    for k in range(n):
        for q0, q1 in ((0, 0.5), (0.5, 0.94)):
            tone = lambda i, q: mix(deep, light, 0.5 + 0.5 * q * math.sin(TAU * i / n + 0.6))
            quad = [(at(k, q0, 0), tone(k, q0)), (at(k, q1, 0), tone(k, q1)), (at(k + 1, q1, 0), tone(k + 1, q1)), (at(k + 1, q0, 0), tone(k + 1, q0))]
            quad = quad if q0 else quad[1:]
            glass.face([p for p, _ in quad], [c for _, c in quad])
        for (q0, z0), (q1, z1), tone in (((0.94, 0.0), (0.97, 0.045), DEEPGOLD), ((0.97, 0.045), (1.08, 0.035), GOLD), ((1.08, 0.035), (1.12, -0.02), GOLD), ((1.12, -0.02), (0.9, -0.05), DEEPGOLD), ((0.9, -0.05), (0, -0.05), WINE)):
            glass.face([at(k, q0, z0), at(k + 1, q0, z0), at(k + 1, q1, z1), at(k, q1, z1)] if q1 else [at(k, q0, z0), at(k + 1, q0, z0), (0, 0, z1)], tone)
        if k % 8 == 0:  # Perlen im Rahmen
            glass.ball(at(k, 1.03, 0.045), 0.030, HOT, 6, 4)
    for x0, y0, x1, y1, w in ((-0.30, -0.18, 0.12, 0.42, 0.030), (-0.18, -0.24, 0.24, 0.36, 0.014)):  # Glanz
        glass.face([(x0 - w, y0, 0.006), (x0 + w, y0, 0.006), (x1 + w, y1, 0.006), (x1 - w, y1, 0.006)], WHITE)
    glass.turned((0, -1.02, 0), [(0, 0, GOLD), (0.02, 0.045, GOLD), (0.08, 0.030, WINE), (0.24, 0.036, WINE), (0.26, 0.060, GOLD), (0.32, 0.034, GOLD)], 10)


def jump_wall():
    """Mauer 4 x 0.8 x 0.4 mit leuchtenden Pfeilen nach oben und Sprungbogen, von beiden Seiten gleich."""
    wall = Plain("jumpWall", 0.02)
    wall.block((0, 0.36, 0), (4.0, 0.72, 0.36), rgb(236, 176, 40), rgb(236, 176, 40))
    wall.block((0, 0.05, 0), (4.0, 0.10, 0.40), COAL)
    wall.block((0, 0.76, 0), (4.0, 0.08, 0.40), HOT, HOT, floor=True)
    for s in SIDES:
        z = s * 0.186
        for k in range(8):  # Winkel nach oben, abwechselnd dunkel und leuchtend
            x = -1.75 + 0.5 * k
            for y, tone in ((0.14, COAL), (0.36, GLOW if k % 2 else COAL)):
                wall.face([(x - 0.21, y, z), (x, y + 0.17, z), (x, y + 0.31, z), (x - 0.21, y + 0.14, z)], tone)
                wall.face([(x + 0.21, y, z), (x, y + 0.17, z), (x, y + 0.31, z), (x + 0.21, y + 0.14, z)], tone)


def trophy():
    """Pokal-Denkmal: goldener Pokal auf Marmor, darauf ein gefluegeltes Rad."""
    cup = Plain("trophy", 0.02)
    for y0, y1, r, tone in ((0, 0.22, 1.05, MARBLE), (0.22, 0.30, 0.95, GOLD), (0.30, 0.78, 0.72, WINE), (0.78, 0.88, 0.80, GOLD)):
        ring = oval(0, 0, r, r, 8)
        cup.prism(ring, ring, y0, y1, mix(tone, INK, 0.15), tone, tone)
    star(cup, (0, 0.54, 0.68), (0, 0, 1), 0.17, HOT)
    star(cup, (0, 0.54, -0.68), (0, 0, -1), 0.17, HOT)
    cup.turned((0, 0.88, 0), [(0, 0.34, GOLD), (0.08, 0.32, DEEPGOLD), (0.22, 0.10, GOLD), (0.34, 0.15, GOLD), (0.44, 0.11, DEEPGOLD), (0.58, 0.36, GOLD), (0.86, 0.60, GOLD), (1.16, 0.68, HOT), (1.22, 0.68, GOLD), (1.18, 0.60, DEEPGOLD), (0.90, 0.40, DEEPGOLD), (0.86, 0, DEEPGOLD)], 20)
    for s in SIDES:
        cup.tube([(s * 0.62, 1.98, 0), (s * 0.98, 2.02, 0), (s * 1.02, 1.72, 0), (s * 0.74, 1.50, 0), (s * 0.44, 1.52, 0)], 0.055, GOLD, 7)
    cup.turned((0, 1.74, 0), [(0, 0.10, GOLD), (0.55, 0.07, GOLD)], 8)
    c = (0, 2.62, 0)
    cup.lathe(c, (0, 0, 1), [(-0.09, 0.22, COAL), (-0.09, 0.36, COAL), (0, 0.40, COAL), (0.09, 0.36, COAL), (0.09, 0.22, COAL), (0, 0.20, GOLD), (-0.09, 0.22, GOLD)], 18)
    for k in range(5):
        a = TAU * k / 5 + PI / 2
        cup.tube([c, (c[0] + 0.24 * math.cos(a), c[1] + 0.24 * math.sin(a), 0)], [0.05, 0.03], HOT, 5)
    for s in SIDES:
        for k in range(3):
            y = 2.52 + 0.14 * k
            cup.face([(s * 0.38, y, 0.02), (s * 0.40, y + 0.13, 0.02), (s * (0.80 + 0.16 * k), y + 0.26 + 0.06 * k, -0.02), (s * (0.62 + 0.12 * k), y + 0.08, -0.02)], (MARBLE, PEARL, WHITE)[k])


# ---------------------------------------------------------------- 08 Schranke

def barrier_shard():
    """Bruchstueck des Schrankenarms, Laenge 0.9 entlang x, Enden gesplittert."""
    shard, rng = Plain("barrierShard", 0.03), random.Random(4)
    cuts, d = [-0.36, -0.12, 0.13, 0.37], 0.045
    for k, (a, b) in enumerate(zip(cuts, cuts[1:])):
        tone = PEARL if k % 2 else CARPET
        ring = lambda x: [(x, -0.085, -d), (x, 0.085, -d), (x, 0.085, d), (x, -0.085, d)]
        r, s = ring(a), ring(b)
        for i in range(4):
            shard.face([r[i], r[(i + 1) % 4], s[(i + 1) % 4], s[i]], GOLD if i == 1 else tone)
    wood = rgb(216, 178, 122)
    for s, x in ((-1, -0.36), (1, 0.37)):
        edge = [(-0.085, -d), (0, -d), (0.085, -d), (0.085, d), (0, d), (-0.085, d)]
        tips = [rng.uniform(0.01, 0.09) for _ in edge]
        rim = [Vector((x + s * t, y, z)) for t, (y, z) in zip(tips, edge)]
        for i in range(6):
            j = (i + 1) % 6
            shard.face([(x, *edge[i]), (x, *edge[j]), rim[j], rim[i]], CARPET)
            shard.face([rim[i], rim[j], (x - s * 0.03, 0, 0)], wood)
    shard.tube([(0.30, -0.02, 0), (0.43, -0.06, 0.03), (0.45, -0.14, 0.02)], 0.008, COAL, 4)


def alarm_lamp():
    """Rote Drehleuchte 0.5 m hoch, Leuchtpunkt bei y = 0.32."""
    lamp = Plain("alarmLamp", 0.02)
    lamp.turned((0, 0, 0), [(0, 0.20, COAL), (0.05, 0.20, COAL), (0.08, 0.16, CHROME), (0.15, 0.155, CHROME), (0.16, 0.14, COAL)], 14)
    red = rgb(236, 26, 30)
    lamp.turned((0, 0.16, 0), [(0, 0.135, red), (0.18, 0.135, mix(red, WHITE, 0.12)), (0.27, 0.105, mix(red, WHITE, 0.25)), (0.32, 0.045, mix(red, WHITE, 0.45)), (0.33, 0, WHITE)], 14)
    for k in range(4):  # Schutzkorb
        a = TAU * k / 4 + PI / 4
        e = Vector((math.cos(a), 0, math.sin(a)))
        lamp.tube([e * 0.165 + Vector((0, 0.12, 0)), e * 0.165 + Vector((0, 0.34, 0)), e * 0.12 + Vector((0, 0.47, 0)), Vector((0, 0.505, 0))], 0.010, CHROME, 4)


# ---------------------------------------------------------------- 09 Polizei

POLICE_EYE, VAN_EYE = Vector((0.56, 0.76, 1.98)), Vector((0.66, 1.02, 2.28))


def police_car():
    """Streifenwagen, weiss und nachtblau, Rammbuegel, Stern auf der Tuer. Dachhoehe 1.50."""
    car = Car("policeCar")
    car.grain = 0.10
    snow = rgb(240, 240, 236)
    paint = lambda z, h, side, y: COAL if h < 0.13 else snow if -0.85 < z < 0.62 and abs(side) > 0.55 else MUSTARD if 0.50 < h < 0.57 and abs(side) > 0.7 else NIGHTBLUE
    car.hull([(-2.05, 0.40, 0.84, 0.70, 0.60), (-1.75, 0.32, 0.95, 0.84, 0.74), (-0.6, 0.30, 0.98, 0.88, 0.80), (0.7, 0.30, 0.98, 0.88, 0.80), (1.5, 0.32, 0.92, 0.82, 0.68), (1.94, 0.38, 0.80, 0.70, 0.56)], paint, 34, 0.42, 0.14)
    cabin(car, [(-1.35, 0.90, 1.04, 0.70, 0.64), (-1.0, 0.90, 1.38, 0.76, 0.62), (-0.35, 0.90, 1.50, 0.78, 0.62), (0.35, 0.90, 1.46, 0.78, 0.62), (0.80, 0.90, 1.18, 0.76, 0.64), (1.02, 0.88, 1.00, 0.72, 0.66)], 0.82, ((-1.3, -0.92), (-0.24, -0.14), (0.38, 0.48)), snow, 0.46, -0.98)
    for x in (-0.84, 0.84):
        for z in (1.26, -1.26):
            arch(car, x * 0.98, 0.38, z, 0.43, 0.18, NIGHTBLUE)
            disc_wheel(car, x, 0.37, z, 0.37, 0.15, CHROME, COAL)
        s = 1 if x > 0 else -1
        star(car, (s * 0.885, 0.70, 0.24), (s, 0, 0), 0.15, GOLD)
        car.handle(s * 0.86, 0.88, -0.22)
        car.ball((s * 0.54, 0.70, -2.06), (0.12, 0.07, 0.04), EMBER, 9, 6)
        car.tube([(s * 0.26, 0.34, 2.02), (s * 0.26, 0.40, 2.14), (s * 0.26, 0.80, 2.12)], 0.030, COAL, 7)  # Rammbuegel
    car.tube([(-0.40, 0.62, 2.13), (0.40, 0.62, 2.13)], 0.028, COAL, 7)
    car.tube([(-0.40, 0.42, 2.14), (0.40, 0.42, 2.14)], 0.028, COAL, 7)
    car.lamp(tuple(POLICE_EYE - Vector((0, 0, 0.07))), 0.18, NIGHTBLUE)
    car.bumper(2.04, 0.36, 0.88, CHROME, r=0.045)
    car.bumper(-2.10, 0.42, 0.86, CHROME, r=0.045)
    light_bar(car, 1.49, -0.30)
    car.tube([(-0.55, 0.95, -1.62), (-0.56, 1.75, -1.75)], [0.010, 0.005], COAL, 5)
    # Schnurrbart unter dem Grill
    for s in SIDES:
        car.tube([(0, 0.53, 2.02), (s * 0.12, 0.50, 2.03), (s * 0.24, 0.54, 1.98)], [0.030, 0.034, 0.012], INK, 7)


def police_van():
    """Einsatzwagen, 4.7 lang, Dachhoehe 2.35. Vergitterte Fenster, Scheinwerfer auf dem Dach."""
    car = Car("policeVan")
    car.grain = 0.11
    snow = rgb(240, 240, 236)
    def paint(z, h, side, y):
        if h < 0.09:
            return COAL
        if 1.02 < y < 1.12 and abs(side) > 0.75 and z < 1.0:
            return MUSTARD
        if 1.42 < y < 2.0 and abs(side) > 0.85 and (0.55 < z < 1.32 or -1.75 < z < 0.1):
            return pane((y - 1.42) / 0.58)
        return snow if 0.62 < y < 1.02 and z < 1.0 else NIGHTBLUE
    car.hull([(-2.30, 0.46, 2.14, 0.90, 0.80), (-2.12, 0.38, 2.30, 0.98, 0.86), (-0.6, 0.36, 2.35, 1.0, 0.88), (1.0, 0.36, 2.33, 1.0, 0.88), (1.35, 0.36, 2.10, 0.99, 0.84), (1.75, 0.38, 1.46, 0.96, 0.80), (2.05, 0.42, 1.28, 0.90, 0.76), (2.24, 0.48, 1.16, 0.82, 0.68)],
             lambda z, h, side, y: pane(0.7) if 1.34 < z < 1.72 and y > 1.44 and abs(side) < 0.86 else paint(z, h, side, y), 36, 0.34, 0.15)
    for x in (-0.94, 0.94):
        s = 1 if x > 0 else -1
        for z in (1.42, -1.42):
            arch(car, x * 0.99, 0.42, z, 0.48, 0.20, NIGHTBLUE)
            disc_wheel(car, x, 0.42, z, 0.42, 0.17, CHROME, COAL)
        for z in (-1.60, -1.25, -0.90, -0.55, -0.20):  # Gitter
            car.bar((s * 0.945, 1.42, z), (s * 0.915, 2.0, z), 0.014, COAL, 5)
        star(car, (s * 1.005, 0.82, 0.92), (s, 0, 0), 0.16, GOLD)
        car.handle(s * 0.985, 1.20, 0.52)
        car.box((s * 1.09, 1.52, 1.30), (0.05, 0.28, 0.16), COAL)
        car.tube([(s * 0.94, 1.45, 1.30), (s * 1.09, 1.45, 1.30)], 0.015, COAL, 5)
        car.ball((s * 0.66, 0.80, -2.33), (0.08, 0.14, 0.04), EMBER, 9, 6)
    car.lamp(tuple(VAN_EYE - Vector((0, 0, 0.07))), 0.21, NIGHTBLUE)
    for k in range(-3, 4):
        car.bar((k * 0.09, 0.72, 2.31), (k * 0.09, 1.06, 2.28), 0.018, CHROME, 5)
    car.bumper(2.34, 0.50, 1.00, COAL, r=0.075)
    car.bumper(-2.36, 0.50, 0.94, COAL, r=0.060)
    light_bar(car, 2.33, 0.55, 1.3)
    car.box((0, 2.42, -1.20), (1.0, 0.16, 1.0), ZINC)  # Lautsprecherkasten
    car.lathe((0, 2.50, -0.70), (0, 0.1, 1), [(-0.05, 0.05, COAL), (0.05, 0.07, COAL), (0.18, 0.17, MUSTARD), (0.15, 0.12, COAL), (0.04, 0, COAL)], 14)


def barricade():
    """Klappbock 3 m breit, 1.1 hoch, blau-weisse Schraegstreifen und zwei gelbe Warnlampen."""
    block = Plain("barricade", 0.02)
    for y, h in ((0.86, 0.26), (0.46, 0.18)):
        block.block((0, y, 0), (3.0, h, 0.06), PEARL, PEARL, floor=True)
        n, lean = 8, h * 0.8
        for s in SIDES:
            z = s * 0.034
            for k in range(n):
                x = -1.5 + 3.0 * k / n
                block.face([(max(-1.5, x), y - h / 2, z), (x + 0.19, y - h / 2, z), (min(1.5, x + 0.19 + lean), y + h / 2, z), (min(1.5, x + lean), y + h / 2, z)], SIGNBLUE)
    for x in (-1.25, 1.25):
        for s in SIDES:
            block.tube([(x, 1.02, 0), (x, 0.03, s * 0.34)], 0.030, STEEL, 5)
        block.block((x, 0.03, 0), (0.10, 0.06, 0.80), COAL)
        block.turned((x, 0.99, 0), [(0, 0.07, COAL), (0.03, 0.09, COAL), (0.04, 0.085, MUSTARD), (0.12, 0.07, FUELLIGHT), (0.15, 0, FUELLIGHT)], 10)


def police_tape():
    """1 m entlang x ab dem Ursprung, Mitte auf y = 0. Von beiden Seiten sichtbar."""
    tape = Plain("policeTape", 0.0)
    sag = lambda x: -0.05 * 4 * x * (1 - x)
    n, h = 10, 0.06
    for k in range(n):
        a, b = k / n, (k + 1) / n
        m = (a + b) / 2
        tone = lambda c: (MUSTARD, INK)[c % 2]
        quad = lambda x0, x1, x2, x3, t: tape.face([(x0, sag(x0) - h, 0), (x1, sag(x1) - h, 0), (x2, sag(x2) + h, 0), (x3, sag(x3) + h, 0)], t)
        quad(a, m, b, m, INK)  # Schraegstreifen
        tape.face([(a, sag(a) - h, 0), (m, sag(m) + h, 0), (a, sag(a) + h, 0)], MUSTARD)
        tape.face([(m, sag(m) - h, 0), (b, sag(b) - h, 0), (b, sag(b) + h, 0)], MUSTARD)


# ---------------------------------------------------------------- 16 Tuersteher, Seil

BOUNCER_EYE = Vector((0.46, 1.02, 2.10))


def bouncer_car():
    """Tuersteher: breite Schultern, kleiner Kopf, schwarzer Anzug, verschraenkte Stossstangen-Arme, Knopf im Ohr."""
    car = Car("bouncerCar")
    car.grain = 0.11
    WHITE_ = rgb(244, 240, 232)
    def suit(z, h, side, y):
        if h < 0.10:
            return COAL
        if z > 1.3 and h > 0.30 and abs(side) < 0.10 + 0.22 * h:
            return CARPET if abs(side) < 0.055 else WHITE_
        return mix(SUIT, NIGHTBLUE, 0.25) if 0.60 < h < 0.66 else SUIT
    car.hull([(-2.05, 0.46, 1.10, 0.95, 0.85), (-1.75, 0.36, 1.24, 1.10, 1.00), (-0.5, 0.34, 1.28, 1.16, 1.08), (0.8, 0.34, 1.32, 1.20, 1.12), (1.55, 0.36, 1.28, 1.16, 1.02), (2.00, 0.44, 1.14, 1.00, 0.84)], suit, 36, 0.40, 0.15)
    cabin(car, [(-1.10, 1.20, 1.32, 0.66, 0.60), (-0.85, 1.20, 1.66, 0.70, 0.58), (-0.2, 1.20, 1.78, 0.72, 0.58), (0.35, 1.20, 1.72, 0.72, 0.58), (0.72, 1.20, 1.44, 0.70, 0.60), (0.90, 1.18, 1.30, 0.66, 0.60)], 0.76, ((-1.05, -0.74), (-0.20, -0.08), (0.34, 0.46)), SUIT, 0.42, -0.80)
    for x in (-1.10, 1.10):
        s = 1 if x > 0 else -1
        for z in (1.28, -1.28):
            arch(car, x, 0.44, z, 0.52, 0.26, SUIT, SUIT, thick=0.12)
        car.ball((s * 1.02, 1.14, 1.22), (0.30, 0.22, 0.46), SUIT, 14, 9)  # Schultern
        # Verschraenkte Arme als Stossstange
        car.tube([(s * 1.16, 0.80, 1.72), (s * 1.10, 0.62, 2.20), (s * 0.30, 0.60 + s * 0.07, 2.36), (-s * 0.40, 0.64 + s * 0.07, 2.36 + s * 0.05)], [0.115, 0.125, 0.105, 0.085], mix(SUIT, NIGHTBLUE, 0.2), 10)
        car.ball((-s * 0.50, 0.66 + s * 0.07, 2.36 + s * 0.05), (0.11, 0.09, 0.09), WHITE_, 10, 7)
        car.handle(s * 1.17, 1.02, -0.2, CHROME)
        car.ball((s * 0.70, 0.86, -2.07), (0.14, 0.06, 0.04), EMBER, 9, 6)
    car.lamp(tuple(BOUNCER_EYE - Vector((0, 0, 0.06))), 0.155, SUIT)
    for s in SIDES:  # schwere Brauen
        car.box((s * 0.46, BOUNCER_EYE.y + 0.215, BOUNCER_EYE.z - 0.03), (0.44, 0.07, 0.16), COAL, (0, 0, s * 0.16))
    car.smile(0.84, 2.13, 0.16, -0.035, INK, 0.02, 0.022)
    car.bumper(-2.12, 0.50, 1.02, CHROME, r=0.06)
    for k in range(7):  # Ohrhoererkabel
        car.torus((-0.74, 1.60 - 0.045 * k, -0.16 + 0.02 * math.sin(k)), (0, 1, 0), 0.026, 0.008, PEARL, 9, 4)
    car.ball((-0.72, 1.64, -0.14), 0.045, COAL, 8, 6)


def monocle():
    """Einglas: Goldring mit Lichtkante und Kette, Ursprung in der Mitte, Schauseite +z. Die Mitte bleibt offen fuer das Auge."""
    ring = Car("monocle")
    ring.grain = 0.05
    ring.torus((0, 0, 0), (0, 0, 1), 0.205, 0.020, GOLD, 26, 7)
    ring.torus((0, 0, 0.012), (0, 0, 1), 0.186, 0.006, SHINE_GLASS, 26, 5)
    for a0, a1 in ((1.9, 2.7), (2.85, 3.05)):  # Glanzbogen am Glasrand
        for k in range(5):
            a, b = a0 + (a1 - a0) * k / 5, a0 + (a1 - a0) * (k + 1) / 5
            at = lambda t, r: Vector((r * math.cos(t), r * math.sin(t), 0.016))
            ring.raw([at(a, 0.166), at(b, 0.166), at(b, 0.182), at(a, 0.182)], WHITE)
    ring.ball((0.215, 0, 0), 0.028, GOLD, 8, 6)
    chain = [Vector((0.225, -0.02, 0)), Vector((0.29, -0.16, -0.03)), Vector((0.36, -0.25, -0.10)), Vector((0.44, -0.24, -0.22)), Vector((0.50, -0.14, -0.36))]
    ring.tube(chain, 0.008, GOLD, 5)


def rope_post():
    post = Plain("ropePost", 0.02)
    post.turned((0, 0, 0), [(0, 0.22, GOLD), (0.03, 0.22, GOLD), (0.06, 0.16, DEEPGOLD), (0.09, 0.05, GOLD), (0.86, 0.038, GOLD), (0.88, 0.065, DEEPGOLD), (0.96, 0.065, GOLD), (0.98, 0.04, GOLD), (1.02, 0.075, HOT), (1.07, 0.055, GOLD), (1.10, 0, GOLD)], 14)


def red_rope():
    """1 m entlang x ab dem Ursprung, haengt in der Mitte 0.14 durch."""
    rope = Plain("redRope", 0.02)
    path = [Vector((k / 10, -0.14 * 4 * (k / 10) * (1 - k / 10), 0)) for k in range(11)]
    for k, (a, b) in enumerate(zip(path, path[1:])):
        rope.tube([a, b], 0.034, (CARPET, mix(CARPET, INK, 0.16))[k % 2], 7)
    for x, w in ((0, 1), (1, -1)):
        rope.lathe((x, 0, 0), (w, -0.45, 0), [(0, 0.02, GOLD), (0.005, 0.045, GOLD), (0.055, 0.045, GOLD), (0.06, 0.034, GOLD)], 8)


# ---------------------------------------------------------------- Flache Bilder ohne uebereinanderliegende Flaechen

def half(points, a, b, side):
    """Schneidet ein konvexes Vieleck an der Geraden a-b ab und behaelt die linke (1) oder rechte (-1) Seite."""
    away = lambda p: side * ((b[0] - a[0]) * (p[1] - a[1]) - (b[1] - a[1]) * (p[0] - a[0]))
    out = []
    for k, p in enumerate(points):
        q = points[(k + 1) % len(points)]
        d, e = away(p), away(q)
        if d >= 0:
            out.append(p)
        if d * e < 0:
            t = d / (d - e)
            out.append((p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t))
    return out


def area(points):
    return sum(p[0] * q[1] - q[0] * p[1] for p, q in zip(points, points[1:] + points[:1])) / 2


def paint(shapes, box, rim=None):
    """Malt konvexe Vielecke (Punkte, Farbe oder Farbe(u, v)) der Reihe nach in box = (u0, v0, u1, v1) und gibt Teile zurueck,
    die sich nirgends ueberdecken. So kann ein Bild auch auf grosse Entfernung nicht flimmern. rim = (Breite, Farbe) ist ein Passepartout."""
    plate = lambda u0, v0, u1, v1: [(u0, v0), (u1, v0), (u1, v1), (u0, v1)]
    parts, window = [], plate(*box)
    if rim:
        parts, window = [(window, rim[1])], plate(box[0] + rim[0], box[1] + rim[0], box[2] - rim[0], box[3] - rim[0])
    for points, tone in shapes:
        new = list(points) if area(points) > 0 else list(reversed(points))
        for k in range(4):
            new = half(new, window[k], window[(k + 1) % 4], 1)
        if len(new) < 3 or area(new) < 1e-6:
            continue
        kept = []
        for old, c in parts:
            rest, cut = old, []
            for k in range(len(new)):
                a, b = new[k], new[(k + 1) % len(new)]
                if math.dist(a, b) < 1e-7:
                    continue
                outside, rest = half(rest, a, b, -1), half(rest, a, b, 1)
                if len(outside) > 2 and area(outside) > 1e-7:
                    cut.append((outside, c))
                if len(rest) < 3 or area(rest) < 1e-7:
                    rest = []
                    break
            kept += cut if rest else [(old, c)]
        parts = kept + [(new, tone)]
    return parts


def hang(m, parts, at):
    """Setzt ein Bild aus paint in das Modell, at(u, v) gibt den Punkt. Ohne Farbrauschen, sonst saehe man die Schnitte."""
    for points, tone in parts:
        m.faces.append(([Vector(at(u, v)) for u, v in points], [tuple(tone(u, v)) for u, v in points] if callable(tone) else tuple(tone)))


def dot(u, v, r, tone, n=16, high=1.0):
    return [(u + r * math.cos(TAU * (k + 0.5) / n), v + r * high * math.sin(TAU * (k + 0.5) / n)) for k in range(n)], tone


def box2(u0, v0, u1, v1, tone):
    return [(u0, v0), (u1, v0), (u1, v1), (u0, v1)], tone


def fade(low, high, v0, v1):
    return lambda u, v: mix(low, high, min(1, max(0, (v - v0) / (v1 - v0))))


# ---------------------------------------------------------------- 10 Verbotsschilder

def disc(m, c, r, z, tone, n=24, inner=0.0):
    """Flache Scheibe oder flacher Ring mit Schauseite +z."""
    at = lambda k, q: (c[0] + q * math.cos(TAU * k / n), c[1] + q * math.sin(TAU * k / n), z)
    if not inner:
        m.face([at(k, r) for k in range(n)], tone)
        return
    for k in range(n):
        m.face([at(k, r), at(k + 1, r), at(k + 1, inner), at(k, inner)], tone)


def flat(m, points, z, tone, c=(0, 0), s=1.0):
    m.face([(c[0] + x * s, c[1] + y * s, z) for x, y in points], tone)


def beam(m, a, b, w, z, tone):
    a, b = Vector((*a, 0)), Vector((*b, 0))
    u = Vector((a.y - b.y, b.x - a.x, 0)).normalized() * w / 2
    m.face([(p.x, p.y, z) for p in (a - u, b - u, b + u, a + u)], tone)


def icon_car(m, c, s, z, body, glass, wheel=INK, flat_tyre=False, hub_=None):
    """Seitenansicht eines Wagens, Front nach +x (von vorne gesehen links), 2 s breit, Raeder auf c.y."""
    flat(m, [(-1.0, 0.20), (1.0, 0.20), (1.0, 0.46), (0.60, 0.56), (0.34, 0.92), (-0.46, 0.92), (-0.74, 0.56), (-1.0, 0.52)], z, body, c, s)
    flat(m, [(-0.62, 0.56), (-0.40, 0.82), (-0.08, 0.82), (-0.08, 0.56)], z + 0.008, glass, c, s)
    flat(m, [(0.02, 0.56), (0.02, 0.82), (0.29, 0.82), (0.47, 0.56)], z + 0.008, glass, c, s)
    for k, x in enumerate((-0.56, 0.56)):
        low = flat_tyre and k == 1
        disc(m, (c[0] + x * s, c[1] + (0.12 if low else 0.20) * s), 0.22 * s, z + 0.012, wheel, 14)
        disc(m, (c[0] + x * s, c[1] + (0.12 if low else 0.20) * s), 0.10 * s, z + 0.020, hub_ or glass, 10)


def sign_board(name, ground_, rim, prohibit):
    """Pfosten und runde Tafel, Mitte auf 1.80 m, Radius 0.78, Schauseite +z."""
    m = Plain(name, 0.0)
    m.turned((0, 0, -0.08), [(0, 0.22, COAL), (0.06, 0.20, COAL), (0.07, 0.05, CHROME), (2.45, 0.05, CHROME), (2.47, 0, CHROME)], 8)
    n = 28
    m.lathe((0, 1.80, 0), (0, 0, 1), [(-0.05, 0, ZINC), (-0.05, 0.76, ZINC), (-0.02, 0.80, COAL), (0.0, 0.79, COAL), (0.0, 0.77, COAL)], n)
    disc(m, (0, 1.80), 0.775, 0.0, rim, n)
    disc(m, (0, 1.80), 0.60 if prohibit else 0.725, 0.012, ground_, n)
    return m


SPOT = (0, 1.80)
RUSTY, PALE_ = rgb(150, 78, 40), rgb(250, 248, 240)


def ban(m):
    """Roter Balken, fuer den Betrachter vor +z von links oben nach rechts unten (dort liegt +x links)."""
    beam(m, (0.47, 2.27), (-0.47, 1.33), 0.125, 0.062, SIGNRED)


def sign_no_wreck():
    """Schrottkisten verboten: qualmende Rostlaube mit Platten und Sprung."""
    m = sign_board("signNoWreck", PALE_, SIGNRED, True)
    icon_car(m, (0.0, 1.50), 0.50, 0.024, RUSTY, rgb(196, 214, 220), INK, True)
    flat(m, [(-0.30, 0.34), (-0.16, 0.44), (-0.12, 0.30), (-0.26, 0.24)], 0.034, rgb(96, 48, 30), (0, 1.50), 1.0)
    flat(m, [(0.20, 0.10), (0.34, 0.22), (0.44, 0.12), (0.30, 0.10)], 0.034, rgb(222, 140, 76), (0, 1.50), 1.0)
    for a, b in (((-0.02, 0.42), (0.05, 0.34)), ((0.05, 0.34), (0.01, 0.30))):  # Sprung in der Scheibe
        beam(m, (a[0] + 0.08, a[1] + 1.50), (b[0] + 0.08, b[1] + 1.50), 0.018, 0.040, INK)
    for x, y, r in ((0.36, 1.86, 0.065), (0.42, 1.97, 0.085), (0.33, 2.08, 0.10)):
        disc(m, (x, y), r, 0.024, rgb(110, 108, 116), 12)
    ban(m)


def sign_no_yard():
    """Schrottplatz verboten: Haufen aus Wrack, Reifen und Zahnrad unter einem Kranhaken."""
    m = sign_board("signNoYard", PALE_, SIGNRED, True)
    flat(m, [(-0.46, 1.42), (0.46, 1.42), (0.30, 1.62), (0.12, 1.70), (-0.10, 1.74), (-0.32, 1.60)], 0.024, rgb(96, 60, 42))
    icon_car(m, (-0.06, 1.62), 0.27, 0.034, RUSTY, PALE_, INK)
    for x, y, r in ((-0.30, 1.50, 0.125), (0.30, 1.51, 0.115)):
        disc(m, (x, y), r, 0.044, INK, 16)
        disc(m, (x, y), r * 0.45, 0.054, PALE_, 12)
    gear = [(0.02 + (0.125 if k % 4 < 2 else 0.090) * math.cos(TAU * k / 28), 1.50 + (0.125 if k % 4 < 2 else 0.090) * math.sin(TAU * k / 28)) for k in range(28)]
    flat(m, gear, 0.044, rgb(120, 128, 134))
    disc(m, (0.02, 1.50), 0.04, 0.054, PALE_, 10)
    beam(m, (0.20, 2.36), (0.20, 2.14), 0.035, 0.024, INK)  # Kranhaken
    hook = [(0.20 + 0.085 * math.cos(a), 2.06 + 0.085 * math.sin(a)) for a in (PI / 2, 0.5, -0.5, -PI / 2, -2.3, -3.0)]
    for a, b in zip(hook, hook[1:]):
        beam(m, a, b, 0.040, 0.026, INK)
    ban(m)


def sparkle(m, x, y, r, z, tone=WHITE):
    flat(m, [(r * (0.22 if k % 2 else 1.0) * math.cos(PI * k / 4), r * (0.22 if k % 2 else 1.0) * math.sin(PI * k / 4)) for k in range(8)], z, tone, (x, y))


def sign_clean_only():
    """Nur saubere Fahrzeuge: blaues Gebotsschild, glaenzender Wagen unter der Dusche, Schaumblasen."""
    m = sign_board("signCleanOnly", SIGNBLUE, PALE_, False)
    icon_car(m, (0.0, 1.38), 0.50, 0.024, PALE_, rgb(120, 200, 240), INK, False, PALE_)
    m.face([(-0.24, 2.36, 0.024), (0.24, 2.36, 0.024), (0.18, 2.27, 0.024), (-0.18, 2.27, 0.024)], PALE_)  # Brausekopf
    beam(m, (0, 2.36), (0, 2.46), 0.07, 0.024, PALE_)
    for k, (x, y) in enumerate(((-0.24, 2.15), (0, 2.17), (0.24, 2.15), (-0.32, 2.00), (-0.10, 2.02), (0.12, 2.02), (0.34, 2.00))):
        flat(m, [(0, 0.075), (0.036, -0.005), (0.026, -0.040), (0, -0.052), (-0.026, -0.040), (-0.036, -0.005)], 0.024, rgb(150, 220, 250), (x, y))
    sparkle(m, 0.42, 1.90, 0.13, 0.044, HOT)
    sparkle(m, -0.47, 1.82, 0.10, 0.044, HOT)
    for x, y, r in ((-0.52, 1.44, 0.060), (-0.44, 1.34, 0.045), (0.53, 1.44, 0.055), (0.45, 1.34, 0.040)):
        disc(m, (x, y), r, 0.034, PALE_, 12)


def sign_luxury_only():
    """Nur Luxusfahrzeuge: violettes Gebotsschild, goldene Stretchlimousine unter einer Krone, Diamanten."""
    m = sign_board("signLuxuryOnly", rgb(74, 34, 118), GOLD, False)
    c, s, z = (0.0, 1.42), 0.62, 0.024
    flat(m, [(-1.0, 0.18), (1.0, 0.18), (1.0, 0.38), (0.66, 0.46), (0.50, 0.72), (-0.66, 0.72), (-0.82, 0.46), (-1.0, 0.44)], z, GOLD, c, s)
    for a, b in ((-0.70, -0.44), (-0.38, -0.12), (-0.06, 0.20), (0.26, 0.50)):
        flat(m, [(a, 0.46), (a + (0.10 if a < -0.6 else 0), 0.65), (b - (0.08 if b > 0.4 else 0), 0.65), (b, 0.46)], z + 0.010, rgb(40, 20, 66), c, s)
    for x in (-0.64, 0.66):
        disc(m, (x * s, c[1] + 0.18 * s), 0.17 * s, z + 0.014, INK, 14)
        disc(m, (x * s, c[1] + 0.18 * s), 0.08 * s, z + 0.024, PALE_, 10)
    flat(m, [(-0.27, 2.02), (0.27, 2.02), (0.33, 2.30), (0.15, 2.17), (0, 2.38), (-0.15, 2.17), (-0.33, 2.30)], z, HOT)
    m.face([(-0.27, 1.965, z), (0.27, 1.965, z), (0.27, 2.02, z), (-0.27, 2.02, z)], GOLD)
    for x, y in ((-0.33, 2.31), (0, 2.39), (0.33, 2.31)):
        disc(m, (x, y), 0.038, z + 0.010, PINK, 10)
    for x in (-0.46, 0.46):  # Diamanten
        flat(m, [(-0.09, 0.03), (-0.05, 0.08), (0.05, 0.08), (0.09, 0.03), (0, -0.09)], z, rgb(170, 232, 255), (x, 1.98))
        flat(m, [(-0.04, 0.03), (0.04, 0.03), (0, -0.09)], z + 0.010, WHITE, (x, 1.98))


# ---------------------------------------------------------------- 04 Wohnen, Landen, Fliegen

def rich_towers():
    """Appartement-Tuerme fuer die reiche Seite, Grundflaeche und Hoehe wie die frueheren Glastuerme (rund 9 x 9, 26 hoch)."""
    first = Plain("richTowerA", 0.02)
    rack(first, 4.15, 4.15, 24.5, OCEAN, HOT, 3, sides=(1, 1, 1, 1), lift=0, ramp=0, roof="wheel")
    second = Plain("richTowerB", 0.02)
    helix(second, 3.95, 25.0, IVORY, GLOW, 8, all_round=True)
    third = Plain("richTowerC", 0.02)
    rack(third, 4.2, 4.2, 25.5, PLUM, PINK, 5, sides=(1, 1, 1, 1), step=2, lift=0, ramp=0, roof="dome")
    for tower in (first, second, third):  # Sockel
        tower.turned((0, 0, 0), [(0, 4.75, GOLD), (0.25, 4.7, GOLD), (0.25, 0, MARBLE)], 16)


def runway_strip():
    """Landebahn-Stueck: z 0 bis 12, x -5 bis 5, Oberkante y = 0.04, laesst sich aneinanderreihen."""
    strip_ = Plain("runwayStrip", 0.0)
    tar = mix(ASPHALT, NIGHT, 0.25)
    xs = [-4.7, -4.35, -4.10, -0.18, 0.18, 4.10, 4.35, 4.7]
    for i, (a, b) in enumerate(zip(xs, xs[1:])):
        cuts = [0, 3, 9, 12] if i == 3 else [0, 12]
        for j, (c, d) in enumerate(zip(cuts, cuts[1:])):
            strip_.face([(a, 0.04, c), (b, 0.04, c), (b, 0.04, d), (a, 0.04, d)], PAINT if i in (1, 5) or i == 3 and j == 1 else tar)
    for s in SIDES:
        strip_.face([(s * 4.7, 0.04, 0), (s * 4.7, 0.04, 12), (s * 5, 0.0, 12), (s * 5, 0.0, 0)], SHOULDER)
        for k in range(2):  # Winkel zeigen die Startrichtung +z
            z = 4.2 + 2.0 * k
            strip_.face([(s * 1.9, 0.05, z), (s * 1.9, 0.05, z + 0.45), (s * 2.6, 0.05, z - 0.25), (s * 2.6, 0.05, z - 0.70)], LANE)
            strip_.face([(s * 1.9, 0.05, z), (s * 1.9, 0.05, z + 0.45), (s * 1.2, 0.05, z - 0.25), (s * 1.2, 0.05, z - 0.70)], LANE)
        for z in (1.5, 4.5, 7.5, 10.5):  # Randfeuer
            strip_.turned((s * 4.84, 0.02, z), [(0, 0.11, COAL), (0.08, 0.09, COAL), (0.10, 0.075, GLOW), (0.17, 0.05, GLOW), (0.19, 0, GLOW)], 7)


def helipad():
    """Landeplatz, Radius 4, Oberkante y = 0.16, in der Mitte ein Rotorkreuz."""
    pad = Plain("helipad", 0.0)
    n = 28
    pad.turned((0, 0, 0), [(0, 4.0, DEEPGOLD), (0.10, 4.0, GOLD), (0.16, 3.88, HOT), (0.16, 3.62, NIGHT), (0.16, 3.1, PAINT), (0.16, 2.8, NIGHT)], n)
    pad.face([(2.8 * math.cos(TAU * k / n), 0.16, 2.8 * math.sin(TAU * k / n)) for k in range(n)], NIGHT)
    for a in (PI / 4, 3 * PI / 4):
        pad.face([(x, 0.172, z) for x, z in rect(0, 0, 2.3, 0.26, a)], PAINT)
    pad.face([(0.55 * math.cos(TAU * k / 14), 0.18, 0.55 * math.sin(TAU * k / 14)) for k in range(14)], LANE)
    for k in range(8):
        a = TAU * (k + 0.5) / 8
        pad.turned((3.75 * math.cos(a), 0.16, 3.75 * math.sin(a)), [(0, 0.09, COAL), (0.03, 0.08, GLOW), (0.10, 0.05, GLOW), (0.12, 0, GLOW)], 6)


PLANE_EYE, HELI_EYE, HUB_Y = Vector((0.40, 1.28, 3.14)), Vector((0.42, 1.06, 1.62)), 2.72


def airliner():
    """Dickes kleines Reiseflugzeug, Spannweite 9, Blick +z. Kleine Wagen schauen aus den Bullaugen."""
    car = Car("airliner")
    car.grain = 0.14
    body, belly, wing = rgb(242, 236, 220), rgb(232, 96, 70), rgb(44, 122, 128)
    def paint(z, h, side, y):
        if z > 2.0 and 0.62 < h < 0.90 and abs(side) < 0.95:
            return pane(0.9)
        return belly if h < 0.34 else MUSTARD if h < 0.40 else body
    car.hull([(-3.75, 1.86, 2.05, 0.05, 0.05), (-2.9, 1.36, 2.16, 0.32, 0.28), (-1.7, 0.86, 2.24, 0.64, 0.58), (0, 0.66, 2.26, 0.76, 0.70), (1.6, 0.68, 2.22, 0.75, 0.68), (2.55, 0.80, 1.98, 0.62, 0.54), (3.10, 1.00, 1.66, 0.42, 0.36)], paint, 30, 0.80, 0.30)
    for s in SIDES:
        car.loft([((s * 0.45, 0.98, 0.30), 0.95, 0.12, wing), ((s * 2.0, 1.10, 0.10), 0.72, 0.095, wing), ((s * 3.6, 1.24, -0.18), 0.46, 0.060, wing), ((s * 4.35, 1.31, -0.34), 0.28, 0.040, MUSTARD), ((s * 4.5, 1.33, -0.38), 0.16, 0.025, MUSTARD)], 14)
        car.lathe((s * 1.95, 0.86, 0.10), (0, 0, 1), [(-0.80, 0.10, COAL), (-0.75, 0.16, CHROME), (-0.30, 0.27, body), (0.45, 0.31, body), (0.62, 0.29, CHROME), (0.66, 0.24, CHROME), (0.50, 0.20, COAL), (0.45, 0, COAL)], 18)
        car.lathe((s * 1.95, 0.86, 0.52), (0, 0, 1), [(0, 0.06, MUSTARD), (0.12, 0.0, MUSTARD)], 10)
        car.loft([((s * 0.05, 2.02, -3.20), 0.42, 0.05, wing), ((s * 1.0, 2.08, -3.40), 0.30, 0.040, wing), ((s * 1.5, 2.11, -3.52), 0.16, 0.025, MUSTARD)], 10)
        for k in range(5):
            z = 1.35 - 0.62 * k
            car.lathe((s * (0.735 - 0.012 * abs(k - 1)), 1.62, z), (s, 0.12, 0), [(0, 0.165, CHROME), (0.03, 0.155, CHROME), (0.02, 0.125, AMBER), (0.02, 0, AMBER)], 12)
            car.ball((s * 0.75, 1.58, z), (0.03, 0.05, 0.09), COATS[(k * 3 + (s > 0)) % 8], 7, 5)
        car.tube([(s * 0.55, 0.86, -0.20), (s * 0.78, 0.30, -0.22)], 0.045, CHROME, 7)
        disc_wheel(car, s * 0.86, 0.27, -0.22, 0.27, 0.09, CHROME, COAL, 14)
        disc_wheel(car, s * 0.07, 0.22, 2.25, 0.22, 0.055, CHROME, COAL, 14)
    car.tube([(0, 0.92, 2.15), (0, 0.24, 2.25)], 0.045, CHROME, 7)
    car.sheet([(0, 2.02, -2.70), (0, 2.90, -3.35), (0, 3.25, -3.62), (0, 3.25, -3.98), (0, 2.70, -3.96), (0, 1.98, -3.72)], belly, 0.06, 0)
    car.lamp(tuple(PLANE_EYE - Vector((0, 0, 0.08))), 0.21, belly)
    car.smile(1.02, 3.13, 0.20, 0.05, INK)
    # Schal wie ein alter Flieger
    car.torus((0, 1.385, 2.56), (0, -0.05, 1), 0.60, 0.060, CARPET, 24, 6, 1.0)


def helicopter():
    """Kugeliger Helikopter, Blick +z, Kufen auf y = 0, Mast endet unter HUB_Y. Der Rotor ist heliRotor."""
    car = Car("helicopter")
    car.grain = 0.12
    body = rgb(120, 74, 160)
    def paint(z, h, side, y):
        if z > 0.25 and h > 0.50 and not (abs(side) < 0.05 and h < 0.9):
            return pane(h)
        if -0.75 < z < 0.05 and 0.55 < h < 0.86 and abs(side) > 0.75:
            return pane(h)
        return MUSTARD if 0.36 < h < 0.43 else body
    car.hull([(-1.70, 1.25, 1.60, 0.18, 0.16), (-1.15, 0.78, 2.02, 0.56, 0.48), (-0.2, 0.56, 2.24, 0.84, 0.72), (0.7, 0.56, 2.14, 0.80, 0.66), (1.25, 0.68, 1.82, 0.64, 0.52), (1.60, 0.84, 1.48, 0.44, 0.38)], paint, 30, 0.72, 0.20)
    car.tube([(0, 1.45, -1.50), (0, 1.60, -2.6), (0, 1.80, -3.75)], [0.20, 0.13, 0.09], body, 10)
    car.torus((0, 1.90, -4.05), (1, 0, 0), 0.42, 0.065, MUSTARD, 22, 7)
    for k in range(4):
        a = TAU * k / 4 + 0.4
        car.tube([(0, 1.90, -4.05), (0, 1.90 + 0.38 * math.sin(a), -4.05 + 0.38 * math.cos(a))], 0.022, CHROME, 5)
    for s in SIDES:
        car.loft([((s * 0.05, 1.78, -3.35), 0.18, 0.030, MUSTARD), ((s * 0.62, 1.80, -3.45), 0.11, 0.020, MUSTARD)], 8)
        car.tube([(s * 0.88, 0.05, -1.35), (s * 0.88, 0.05, 1.20), (s * 0.88, 0.12, 1.55), (s * 0.88, 0.30, 1.75)], 0.050, CHROME, 8)
        for z in (-0.65, 0.65):
            car.tube([(s * 0.50, 0.66, z), (s * 0.86, 0.10, z)], 0.040, CHROME, 7)
        car.handle(s * 0.83, 1.30, -0.35)
    car.tube([(0, 2.18, -0.10), (0, 2.66, -0.10)], [0.13, 0.055], CHROME, 10)
    car.loft([((0, 2.16, 0.45), 0.22, 0.10, body), ((0, 2.24, -0.10), 0.34, 0.17, body), ((0, 2.12, -0.90), 0.16, 0.10, body)], 12)
    car.lamp(tuple(HELI_EYE - Vector((0, 0, 0.07))), 0.19, body)
    car.smile(0.80, 1.63, 0.20, 0.06, INK)


def heli_rotor():
    """Vier Blaetter, Spannweite 6.4, Ursprung in der Nabe, dreht um y."""
    rotor = Plain("heliRotor", 0.02)
    rotor.turned((0, -0.07, 0), [(0, 0, CHROME), (0, 0.16, CHROME), (0.09, 0.17, CHROME), (0.13, 0.09, MUSTARD), (0.19, 0, MUSTARD)], 12)
    for k in range(4):
        a = TAU * k / 4
        e, u = Vector((math.sin(a), 0, math.cos(a))), Vector((math.cos(a), 0, -math.sin(a)))
        at = lambda r, w, y: e * r + u * w + Vector((0, y, 0))
        rotor.tube([at(0.10, 0, 0), at(0.55, 0, 0.01)], 0.035, CHROME, 5)
        for r0, r1, tone in ((0.5, 2.75, COAL), (2.75, 3.2, MUSTARD)):
            y0, y1 = 0.02 - 0.03 * r0, 0.02 - 0.03 * r1
            rotor.face([at(r0, -0.13, y0), at(r0, 0.13, y0 + 0.03), at(r1, 0.13, y1 + 0.03), at(r1, -0.13, y1)], tone)
            rotor.face([at(r0, 0.13, y0 + 0.03), at(r1, 0.13, y1 + 0.03), at(r1, 0.13, y1), at(r0, 0.13, y0)], tone)


# ---------------------------------------------------------------- 05 Attraktionen

STEAM_AT, SCISSOR_AT = Vector((-2.6, 7.0, -0.8)), Vector((0, 3.0, 0.6))


def charge_cafe():
    """Ladesaeulen-Cafe, x -5 bis 5, z -4 bis 4, Schauseite +z: Theke unter grosser Tasse, drei Ladeplaetze davor."""
    cafe = Plain("chargeCafe", 0.02)
    cafe.block((0, 0.06, 0), (10, 0.12, 8), mix(ROSE, MARBLE, 0.6))
    for i in range(10):  # Schachbrett vor der Theke
        for j in range(4):
            if (i + j) % 2:
                x, z = -5 + i, j
                cafe.face([(x, 0.125, z), (x + 1, 0.125, z), (x + 1, 0.125, z + 1), (x, 0.125, z + 1)], mix(WINE, INK, 0.1))
    # Haus mit runder Theke
    house = [(-4.6, -3.7), (4.6, -3.7), (4.6, -1.6)] + [(4.6 * math.cos(PI / 2 * k / 5), -1.6 + 1.2 * math.sin(PI / 2 * k / 5)) for k in range(1, 6)]
    house += [(-x, z) for x, z in reversed(house[2:-1])]
    cafe.prism(house, house, 0.12, 1.15, mix(TEAL, INK, 0.2), TEAL, PEARL)
    band(cafe, house, 1.10, 0.12, 0.12, CHROME)
    inner = [(x * 0.90, -3.0 + (z + 3.0) * 0.80) for x, z in house]
    cafe.prism(inner, inner, 1.15, 3.0, AMBER, HONEY)
    for k in (0, 1, 2, 6, 12):
        if k < len(house):
            x, z = house[k]
            cafe.block((x * 0.97, 2.05, z * 0.97), (0.12, 1.8, 0.12), CHROME)
    roof = grow(house, 0.55)
    cafe.prism(roof, roof, 3.0, 3.35, PINK, PINK, PEARL)
    cafe.prism(grow(house, 0.58), grow(house, 0.58), 3.12, 3.22, HOT, HOT)
    cafe.face([(x, 3.0, z) for x, z in roof], AMBER)
    # Grosse Tasse auf dem Dach, daraus steigt der Dampf (STEAM_AT)
    x, _, z = STEAM_AT
    n = 18
    cafe.turned((x, 3.35, z), [(0, 1.0, PEARL), (0.10, 1.75, PEARL), (0.22, 1.85, GOLD), (0.24, 1.70, PEARL), (0.24, 0.9, PEARL), (0.45, 0.95, PEARL), (1.2, 1.42, lambda k: PEARL if k % 3 else TEAL), (2.6, 1.58, GOLD), (2.72, 1.58, GOLD), (2.72, 1.44, PEARL), (2.45, 1.40, rgb(96, 52, 34)), (2.45, 0, rgb(140, 84, 50))], n)
    cafe.tube([(x + 1.40, 5.55, z), (x + 2.15, 5.60, z), (x + 2.25, 4.95, z), (x + 1.30, 4.50, z)], 0.16, PEARL, 7)
    for s in SIDES:  # Blitz auf der Tasse und als Dachzeichen
        flat(cafe, [(-0.10, 0.55), (0.30, 0.55), (0.10, 0.12), (0.34, 0.12), (-0.18, -0.55), (-0.04, -0.06), (-0.28, -0.06)], z + s * 1.62, HOT, (x, 4.95), 1.0)
    flat(cafe, [(-0.10, 0.55), (0.30, 0.55), (0.10, 0.12), (0.34, 0.12), (-0.18, -0.55), (-0.04, -0.06), (-0.28, -0.06)], -0.78, HOT, (2.4, 4.75), 2.2)
    cafe.lathe((2.4, 4.75, -0.98), (0, 0, 1), [(0, 0, WINE), (0, 1.35, WINE), (0.12, 1.42, GOLD), (0.16, 1.30, GOLD), (0.16, 0, TEAL)], 20)
    cafe.block((2.4, 3.45, -1.0), (0.5, 0.4, 0.3), GOLD)
    # Ladesaeulen wie Kaffeekannen mit Kabel und Strohhalm
    for k, x in enumerate((-3.2, 0, 3.2)):
        tone = (PINK, MUSTARD, TEAL)[k]
        cafe.turned((x, 0.12, 0.8), [(0, 0.42, COAL), (0.08, 0.40, tone), (1.05, 0.30, tone), (1.10, 0.34, CHROME), (1.18, 0.34, CHROME), (1.34, 0.10, CHROME), (1.42, 0.10, HOT), (1.50, 0, HOT)], 10)
        cafe.face([(x - 0.17, 0.60, 1.20), (x + 0.17, 0.60, 1.20), (x + 0.16, 0.98, 1.155), (x - 0.16, 0.98, 1.155)], GLOW)
        cafe.tube([(x + 0.32, 0.95, 0.8), (x + 0.75, 0.60, 0.95), (x + 0.70, 0.22, 1.35), (x + 0.42, 0.40, 1.75), (x + 0.42, 0.72, 1.85)], 0.045, INK, 5)
        cafe.block((x + 0.42, 0.80, 1.88), (0.14, 0.20, 0.14), CHROME)
        cafe.face([(x - 1.2, 0.135, 3.0), (x + 1.2, 0.135, 3.0), (x + 1.2, 0.135, 3.12), (x - 1.2, 0.135, 3.12)], GLOW)
    # Hocker aus Reifen und Tassen auf der Theke
    for x in (-3.4, -1.7, 0, 1.7, 3.4):
        cafe.turned((x, 0.12, 0.05 - 0.05 * abs(x)), [(0, 0.26, COAL), (0.14, 0.30, COAL), (0.28, 0.26, COAL), (0.30, 0.18, CHROME), (0.30, 0, CHROME)], 9)
        cafe.turned((x * 0.8, 1.22, -0.62 - 0.05 * abs(x)), [(0, 0.09, PEARL), (0.18, 0.13, PEARL), (0.16, 0, rgb(96, 52, 34))], 7)


def cafe_steam():
    puff = Plain("cafeSteam", 0.0)
    for c, r, tone in (((0, 0, 0), 0.42, rgb(248, 246, 244)), ((0.30, 0.10, 0.06), 0.28, rgb(236, 232, 238)), ((-0.30, 0.14, -0.05), 0.30, WHITE), ((0.04, 0.34, -0.02), 0.30, WHITE), ((-0.12, -0.26, 0.10), 0.22, rgb(232, 224, 230))):
        puff.ball(c, r, tone, 9, 6)


def tyre_salon():
    """Reifen-Friseur, x -5 bis 5, z -4 bis 4, vorne (+z) offen. Schere haengt an SCISSOR_AT ueber dem mittleren Stuhl."""
    salon = Plain("tyreSalon", 0.02)
    wall = mix(LILAC, MARBLE, 0.35)
    salon.block((0, 0.06, 0), (10, 0.12, 8), MARBLE)
    for i in range(10):
        for j in range(8):
            if (i + j) % 2:
                salon.face([(-5 + i, 0.125, -4 + j), (-4 + i, 0.125, -4 + j), (-4 + i, 0.125, -3 + j), (-5 + i, 0.125, -3 + j)], mix(LILAC, INK, 0.45))
    salon.block((0, 2.1, -3.8), (10, 3.96, 0.3), wall)
    for s in SIDES:
        salon.block((s * 4.85, 2.1, -1.2), (0.3, 3.96, 5.2), wall)
        # Aussenwand: Goldpfeiler, Leuchtfelder mit Rad und Krone
        for z in (-3.7, -1.2, 1.25):
            salon.block((s * 5.03, 2.1, z), (0.12, 3.9, 0.26), PEARL)
            salon.block((s * 5.05, 3.86, z), (0.18, 0.20, 0.40), GOLD, floor=True)
            salon.block((s * 5.05, 0.34, z), (0.18, 0.40, 0.38), GOLD)
        for z, kind, tone in ((-2.45, 0, GOLD), (0.02, 2, HOT)):
            for r, e, c in ((0.90, 0.02, GOLD), (0.80, 0.04, SUIT), (0.72, 0.05, mix(PLUM, PINK, 0.25))):
                salon.face([(s * (5.0 + e), 2.15 + 1.35 * y * r, z + q * r) for q, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))], c)
            city_emblem(salon, (s * 5.07, 2.15, z), (0, 0, 1), (0, 1, 0), 0.50, kind, tone)
        # Friseurstange mit Schraegstreifen
        n = 12
        for j in range(9):
            for k in range(n):
                at = lambda q, y: (s * 4.75 + 0.24 * math.cos(TAU * q / n), y, 2.4 + 0.24 * math.sin(TAU * q / n))
                salon.face([at(k, 0.5 + 0.35 * j), at(k + 1, 0.5 + 0.35 * j), at(k + 1, 0.85 + 0.35 * j), at(k, 0.85 + 0.35 * j)], (CARPET, WHITE, SIGNBLUE, WHITE)[((k + 2 * j) // 3) % 4])
        salon.turned((s * 4.75, 0.12, 2.4), [(0, 0.40, GOLD), (0.30, 0.34, GOLD), (0.38, 0.28, GOLD)], 12)
        salon.turned((s * 4.75, 3.65, 2.4), [(0, 0.28, GOLD), (0.10, 0.36, GOLD), (0.45, 0.36, GOLD)], 12)
    salon.block((0, 4.2, -0.5), (10.6, 0.30, 7.2), PINK, PEARL, floor=True)
    salon.block((0, 4.2, 3.12), (10.64, 0.12, 0.06), HOT)
    for k in range(13):  # Lichterkette unter der Dachkante
        salon.ball((-5.0 + 10 * k / 12, 4.00, 2.98), 0.09, (HOT, GLOW)[k % 2], 6, 4)
    for s in SIDES:
        salon.block((s * 5.34, 4.2, -0.5), (0.06, 0.12, 7.2), HOT)
    for k in range(3):  # Spiegel mit Lampen, davor je ein Reifen auf dem Friseurstuhl
        x = -3.1 + 3.1 * k
        salon.face([(x - 0.95, 1.2, -3.62), (x + 0.95, 1.2, -3.62), (x + 0.95, 3.3, -3.62), (x - 0.95, 3.3, -3.62)], GOLD)
        salon.face([(x - 0.82, 1.33, -3.59), (x + 0.82, 1.33, -3.59), (x + 0.82, 3.17, -3.59), (x - 0.82, 3.17, -3.59)], [rgb(150, 190, 204), rgb(196, 224, 232), rgb(236, 246, 248), rgb(186, 216, 226)])
        for q in range(5):
            salon.ball((x - 0.80 + 0.40 * q, 3.36, -3.52), 0.085, HOT, 6, 4)
        salon.block((x, 1.05, -3.35), (2.2, 0.12, 0.6), GOLD, MARBLE)
        for q, tone in enumerate((PINK, TEAL, MUSTARD)):
            salon.turned((x - 0.6 + 0.35 * q, 1.11, -3.35), [(0, 0.08, tone), (0.24, 0.08, tone), (0.30, 0.03, GOLD), (0.36, 0, GOLD)], 6)
        # Stuhl
        z = -1.4 if k != 1 else 0.6
        salon.turned((x, 0.12, z), [(0, 0.55, CHROME), (0.08, 0.50, CHROME), (0.12, 0.13, CHROME), (0.50, 0.13, CHROME), (0.55, 0.60, CARPET), (0.72, 0.64, CARPET), (0.76, 0.5, CARPET), (0.76, 0, CARPET)], 12)
        # Kunde: Reifen mit Gesicht und Frisur aus Gummiborsten
        c = Vector((x, 1.62, z))
        salon.lathe(c, (0, 0, 1), [(-0.28, 0.45, COAL), (-0.30, 0.66, RUBBER), (-0.18, 0.76, RUBBER), (0.18, 0.76, RUBBER), (0.30, 0.66, RUBBER), (0.28, 0.45, COAL), (0.20, 0.40, CHROME), (0.16, 0, CHROME)], 18)
        for s in SIDES:
            salon.ball(c + Vector((s * 0.17, 0.10, 0.20)), (0.12, 0.14, 0.07), WHITE, 8, 6)
            salon.ball(c + Vector((s * 0.17, 0.08, 0.265)), (0.05, 0.06, 0.03), INK, 6, 4)
        salon.tube([c + Vector((-0.16, -0.16, 0.20)), c + Vector((0, -0.22, 0.20)), c + Vector((0.16, -0.16, 0.20))], 0.030, CARPET, 5)
        hair = (rgb(232, 120, 60), rgb(96, 160, 110), rgb(120, 74, 160))[k]
        for q in range(9):  # Locken, Irokese oder Topfschnitt
            a = PI * (0.14 + 0.72 * q / 8)
            e = Vector((math.cos(a), math.sin(a), 0))
            if k == 0:
                salon.ball(c + e * 0.84, 0.17, hair, 6, 4)
            elif k == 1:
                salon.spike(c + e * 0.72, c + e * (0.98 + 0.42 * math.sin(a) ** 3), 0.13, hair, HOT, 4)
            else:
                salon.tube([c + e * 0.76 + Vector((0, 0, -0.28)), c + e * 0.84, c + e * 0.76 + Vector((0, 0, 0.30))], 0.11, hair, 5)
    # Dachzeichen: grosser Reifen mit Schnurrbart
    c = Vector((0, 5.55, 1.6))
    salon.lathe(c, (0, 0, 1), [(-0.35, 0, COAL), (-0.35, 0.95, COAL), (-0.20, 1.22, RUBBER), (0.20, 1.22, RUBBER), (0.35, 0.95, RUBBER), (0.30, 0.72, PEARL), (0.24, 0.66, GOLD), (0.24, 0, GOLD)], 22)
    for s in SIDES:
        salon.loft([(c + Vector((0, -0.12, 0.40)), 0.10, 0.10, INK), (c + Vector((s * 0.34, -0.20, 0.42)), 0.13, 0.16, INK), (c + Vector((s * 0.72, -0.06, 0.40)), 0.08, 0.10, INK), (c + Vector((s * 0.88, 0.16, 0.38)), 0.02, 0.03, INK)], 7)
        salon.ball(c + Vector((s * 0.26, 0.26, 0.28)), (0.16, 0.19, 0.08), WHITE, 8, 6)
        salon.ball(c + Vector((s * 0.26, 0.24, 0.36)), (0.07, 0.08, 0.04), INK, 6, 4)
    salon.block((0, 4.42, 1.6), (0.9, 0.2, 0.5), GOLD)
    # Aufhaengung der Schere
    x, y, z = SCISSOR_AT
    salon.turned((x, y + 0.04, z), [(0, 0.07, CHROME), (4.06 - y, 0.07, CHROME)], 8)


def salon_scissor():
    """Eine Haelfte der grossen Schere, Ursprung im Gelenk, Klinge nach +z, Griffring nach -z, flach in y = 0.

    Zweimal zeichnen: einmal mit Winkel +a um y, einmal gespiegelt (scale x = -1, 0.03 hoeher) mit -a."""
    half = Car("salonScissor")
    half.grain = 0.09
    edge = [(-0.02, 1.45), (0.10, 1.10), (0.13, 0.45), (0.10, 0.0), (-0.04, -0.10), (-0.05, 0.4), (-0.045, 1.0)]
    for y, tone in ((-0.012, STEEL), (0.012, CHROME)):
        half.raw([(x, y, z) for x, z in edge], tone)
    for (x0, z0), (x1, z1) in zip(edge, edge[1:] + edge[:1]):
        half.raw([(x0, -0.012, z0), (x1, -0.012, z1), (x1, 0.012, z1), (x0, 0.012, z0)], WHITE)
    half.tube([(0.02, 0, 0), (-0.06, 0, -0.25), (-0.16, 0, -0.48)], [0.05, 0.045, 0.045], GOLD, 8)
    half.torus((-0.27, 0, -0.72), (0, 1, 0), 0.21, 0.050, PINK, 20, 7, 1.15)
    half.lathe((0, -0.03, 0), (0, 1, 0), [(0, 0, GOLD), (0, 0.055, GOLD), (0.06, 0.055, GOLD), (0.07, 0, GOLD)], 12)


def film_scene():
    """Filmkulisse: Abendhimmel mit Sonne, Stadt, Viadukt fuer den hinteren Wagen (Raeder y 5.4), Strasse fuer den vorderen (y 3.4)."""
    sky = lambda u, v: mix(rgb(255, 196, 120), mix(rgb(226, 110, 140), rgb(84, 70, 150), min(1, max(0, (v - 6.9) / 1.4))), min(1, max(0, (v - 5.3) / 1.6)))
    shapes = [box2(-7, 2, 7, 5.3, sky), box2(-7, 5.3, 7, 6.1, sky), box2(-7, 6.1, 7, 6.9, sky), box2(-7, 6.9, 7, 8.4, sky)]
    for r, tone in ((1.55, rgb(255, 206, 128)), (1.15, rgb(255, 232, 168))):
        shapes.append(dot(1.7, 6.5, r, tone, 24))
    for u, v in ((-5.4, 7.7), (-4.2, 8.0), (-2.9, 7.5), (-0.9, 7.95), (4.3, 7.9), (5.6, 7.5)):  # Sterne
        shapes.append(([(u, v - 0.13), (u + 0.05, v), (u, v + 0.13), (u - 0.05, v)], rgb(255, 244, 206)))
    for k, (u, w, top) in enumerate(((-5.9, 0.9, 6.9), (-4.9, 0.7, 7.3), (-4.1, 0.8, 6.5), (-3.2, 0.6, 7.0), (-2.5, 0.7, 6.2), (3.6, 0.7, 6.4), (4.4, 0.6, 7.1), (5.1, 0.8, 6.6), (5.9, 0.7, 7.2))):
        shapes.append(box2(u - w / 2, 4, u + w / 2, top, rgb(104, 62, 118)))
        shapes.append(([(u - w / 4, top), (u + w / 4, top), (u, top + 0.45)], rgb(104, 62, 118)))
        for q in range(2):
            shapes.append(box2(u - 0.20 + 0.25 * (q + k) % 0.3, 5.75 + 0.42 * q, u + 0.02 + 0.25 * (q + k) % 0.3, 5.95 + 0.42 * q, rgb(255, 214, 120)))
    shapes.append(box2(-7, 2, 7, 4.7, fade(rgb(120, 76, 130), rgb(200, 110, 140), 3.6, 4.7)))  # Dunst im Tal
    for u, r in ((-5.2, 2.3), (0.2, 2.9), (5.0, 2.2)):  # Huegel
        shapes.append(dot(u, 3.2, r, rgb(78, 84, 120), 24, 0.52))
    for k in range(8):  # Pfeiler
        u = -6.0 + 1.72 * k
        shapes.append(([(u - 0.20, 3.4), (u + 0.20, 3.4), (u + 0.15, 5.1), (u - 0.15, 5.1)], rgb(232, 196, 160)))
    shapes += [box2(-7, 4.95, 7, 5.42, rgb(92, 82, 104)), box2(-7, 4.83, 7, 4.97, rgb(240, 172, 58)), box2(-7, 2, 7, 3.75, rgb(66, 112, 96)), box2(-7, 2.75, 7, 3.55, rgb(70, 66, 86)), box2(-7, 3.52, 7, 3.60, rgb(240, 172, 58))]
    for k in range(8):
        shapes.append(box2(-6.2 + 1.7 * k, 3.08, -5.4 + 1.7 * k, 3.18, rgb(244, 232, 200)))
    return paint(shapes, (-6.32, 2.08, 6.32, 8.32))


def drive_in():
    """Autokino: Leinwandflaeche x -6.3 bis 6.3, y 2.1 bis 8.3, vorne bei z = 0.20, mit Filmkulisse. Die Filmwagen zeichnet das Spiel davor."""
    screen = Plain("driveIn", 0.02)
    hang(screen, film_scene(), lambda u, v: (-u, v, 0.20))
    screen.block((0, 5.2, -0.05), (13.0, 6.8, 0.44), WINE, WINE, floor=True)
    for y in (1.85, 8.55):
        screen.block((0, y, 0.10), (14.0, 0.5, 0.62), GOLD, floor=True)
    for s in SIDES:
        screen.block((s * 6.65, 5.2, 0.10), (0.70, 6.2, 0.62), WINE, floor=True)
        screen.block((s * 6.65, 5.2, 0.42), (0.22, 6.2, 0.04), HOT)
        for y in (2.6, 3.9, 5.2, 6.5, 7.8):
            screen.turned((s * 6.65, y - 0.1, 0.44), [(0, 0.13, GOLD), (0.10, 0.18, GLOW), (0.20, 0, GLOW)], 6)
        # Stuetzen nach hinten
        screen.tube([(s * 4.6, 1.8, -0.1), (s * 4.6, 0, 0.1)], 0.20, STEEL, 6)
        screen.tube([(s * 4.6, 6.8, -0.2), (s * 4.6, 0, -2.3)], 0.14, STEEL, 6)
        screen.tube([(s * 4.6, 2.2, -0.2), (s * 4.6, 2.2, -1.6)], 0.09, STEEL, 5)
        # Lautsprecher in Radform
        screen.lathe((s * 2.6, 0.95, 0.10), (0, 0, 1), [(-0.3, 0, COAL), (-0.3, 0.62, COAL), (0.05, 0.75, RUBBER), (0.20, 0.62, GOLD), (0.05, 0.34, COAL), (0.14, 0, GOLD)], 14)
        screen.block((s * 2.6, 0.16, 0.0), (0.9, 0.32, 0.7), WINE, GOLD)
    for k in range(15):  # Lampenreihen
        for y in (1.85, 8.55):
            screen.ball((-6.3 + 0.9 * k, y, 0.44), 0.11, HOT if k % 2 else PINK, 6, 4)
    star(screen, (0, 9.0 - 0.42, 0.44), (0, 0, 1), 0.42, HOT)


def film_cars():
    """Flache Filmfiguren vor der Leinwand, Schauseite +z, Ursprung unten in der Mitte, beide blicken nach +x."""
    hero = Plain("filmCarA", 0.0)
    icon_car(hero, (0, 0), 1.0, 0.0, rgb(214, 66, 50), rgb(250, 244, 220), INK, False, GOLD)
    flat(hero, [(0.02, 0.52), (0.52, 0.52), (0.40, 0.70), (0.02, 0.70)], 0.014, INK)  # Heldenmaske
    disc(hero, (0.30, 0.62), 0.085, 0.022, WHITE, 12)
    disc(hero, (0.33, 0.62), 0.040, 0.030, INK, 10)
    flat(hero, [(-0.44, 0.88), (-1.05, 0.98), (-1.35, 0.72), (-1.02, 0.70), (-1.20, 0.44), (-0.70, 0.56)], -0.010, rgb(240, 172, 58))  # Umhang
    beam(hero, (0.70, 0.36), (0.94, 0.42), 0.045, 0.014, INK)
    lady = Plain("filmCarB", 0.0)
    icon_car(lady, (0, 0), 1.0, 0.0, rgb(236, 120, 168), rgb(222, 240, 250), INK, False, WHITE)
    disc(lady, (0.24, 0.66), 0.11, 0.022, WHITE, 14)
    disc(lady, (0.28, 0.65), 0.055, 0.030, rgb(70, 110, 190), 12)
    for a in (0.5, 0.95, 1.4):  # Wimpern
        beam(lady, (0.24 + 0.10 * math.cos(a), 0.66 + 0.10 * math.sin(a)), (0.24 + 0.20 * math.cos(a), 0.66 + 0.20 * math.sin(a)), 0.026, 0.026, INK)
    for s in SIDES:  # Schleife auf dem Dach
        flat(lady, [(0, 0.98), (s * 0.24, 1.14), (s * 0.24, 0.86)], 0.008, rgb(188, 24, 44), (-0.20, 0))
    disc(lady, (-0.20, 0.99), 0.055, 0.016, rgb(240, 172, 58), 10)
    beam(lady, (0.72, 0.34), (0.94, 0.40), 0.055, 0.014, rgb(188, 24, 44))
    disc(lady, (0.62, 0.42), 0.06, 0.014, rgb(250, 170, 190), 10)


# ---------------------------------------------------------------- 16 Aufzug und Aussichtsebene

def lift_shaft():
    """Offener Aufzugschacht 5 x 5 x 16. Vorne (-z) auf ganzer Hoehe frei, hinten (+z) nur unten eine 1.1 m hohe Bruestung."""
    shaft = Plain("liftShaft", 0.02)
    shaft.block((0, 0.02, 0), (5.0, 0.04, 5.0), DEEPGOLD, mix(WINE, INK, 0.2))
    for sx in SIDES:
        for sz in SIDES:
            c = (sx * 2.36, sz * 2.36)
            shaft.prism(rect(*c, 0.14, 0.14), rect(*c, 0.14, 0.14), 0.04, 15.6, MARBLE, MARBLE)
            shaft.block((c[0], 0.35, c[1]), (0.42, 0.62, 0.42), GOLD)
            x = c[0] - sx * 0.145
            shaft.face([(x, 0.8, c[1] - 0.05), (x, 0.8, c[1] + 0.05), (x, 15.4, c[1] + 0.05), (x, 15.4, c[1] - 0.05)], HOT)
        x = sx * 2.36
        for k in range(4):  # Glasfelder und Goldringe an den Seiten
            y0, y1 = 0.7 + 3.72 * k, 0.7 + 3.72 * (k + 1)
            shaft.block((x, y1, 0), (0.18, 0.14, 4.6), GOLD, floor=True)
            for a, b in ((-2.2, 2.2), (2.2, -2.2)):
                shaft.tube([(x, y0 + 0.1, a), (x, y1 - 0.1, b)], 0.035, CHROME, 4)
            shaft.lathe((x, (y0 + y1) / 2, 0), (sx, 0, 0), [(-0.06, 0.52, GOLD), (0.06, 0.52, GOLD), (0.06, 0.36, GLOW), (-0.06, 0.36, GLOW), (-0.06, 0.52, GOLD)], 14)
        shaft.block((x, 0.62, 0), (0.18, 0.14, 4.6), GOLD, floor=True)
        shaft.block((sx * 2.18, 7.9, 0), (0.08, 15.2, 0.16), STEEL)  # Fuehrungsschiene
    shaft.block((0, 0.6, 2.36), (4.5, 1.1, 0.12), WINE, GOLD)
    for k in range(3):  # Pfeile nach oben auf der Bruestung
        for s in SIDES:
            shaft.face([(0, 0.62 + 0.18 * k, 2.29), (0, 0.74 + 0.18 * k, 2.29), (s * 0.42, 0.42 + 0.18 * k, 2.29), (s * 0.42, 0.30 + 0.18 * k, 2.29)], HOT)
    # Kopf mit Seilrad
    shaft.block((0, 15.68, 0), (5.0, 0.20, 5.0), GOLD, GOLD, floor=True)
    shaft.lathe((0, 15.40, 0), (1, 0, 0), [(-0.22, 0, GOLD), (-0.22, 0.60, GOLD), (-0.08, 0.60, COAL), (0, 0.52, COAL), (0.08, 0.60, COAL), (0.22, 0.60, GOLD), (0.22, 0, GOLD)], 18)
    shaft.turned((0, 15.78, 0), [(0, 1.1, MARBLE), (0.10, 1.1, HOT), (0.22, 0, GOLD)], 12)


def lift_cabin():
    """Plattform 4 x 4, Oberkante y = 0, Unterseite -0.3. Seiten mit Gelaender, vorne und hinten offen."""
    cab = Plain("liftCabin", 0.02)
    xs = [-2, -1.85, -1.1, 1.1, 1.85, 2]
    for i, (a, b) in enumerate(zip(xs, xs[1:])):
        cab.face([(a, 0, -2), (b, 0, -2), (b, 0, 2), (a, 0, 2)], (GOLD, WINE, CARPET, WINE, GOLD)[i])
    edge = rect(0, 0, 2, 2)
    cab.prism(rect(0, 0, 1.7, 1.7), edge, -0.30, -0.14, DEEPGOLD, GOLD)
    cab.prism(edge, edge, -0.14, 0, HOT, HOT)
    cab.face([(x, -0.30, z) for x, z in rect(0, 0, 1.7, 1.7)], DEEPGOLD)
    for z in (-1.9, 1.9):
        cab.face([(-1.8, 0.006, z - 0.08), (1.8, 0.006, z - 0.08), (1.8, 0.006, z + 0.08), (-1.8, 0.006, z + 0.08)], GLOW)
    for s in SIDES:
        for z in (-1.9, -0.63, 0.63, 1.9):
            cab.block((s * 1.92, 0.5, z), (0.08, 1.0, 0.08), GOLD)
        cab.block((s * 1.92, 1.02, 0), (0.14, 0.08, 4.0), GOLD, floor=True)
        cab.block((s * 1.92, 0.52, 0), (0.04, 0.60, 3.72), PEARL, floor=True)
        cab.turned((s * 1.92, 1.06, -1.9), [(0, 0.06, GOLD), (0.05, 0.11, HOT), (0.17, 0.09, HOT), (0.22, 0, HOT)], 8)


PADS = ((5.0, 3.6), (-4.8, 0.6))  # Helikopter, Flugzeug (x, z)


def sky_deck():
    """Aussichtsplattform 20 x 20, Oberkante y = 0, Luecke im Gelaender bei -z zwischen x = -2.5 und 2.5."""
    deck = Plain("skyDeck", 0.0)
    for i in range(10):
        for j in range(10):
            x, z = -10 + 2 * i, -10 + 2 * j
            deck.face([(x, 0, z), (x + 2, 0, z), (x + 2, 0, z + 2), (x, 0, z + 2)], mix(PLAZA, (MARBLE, ROSE)[(i + j) % 2], 0.35))
    edge = rect(0, 0, 10, 10)
    deck.prism(edge, edge, -0.20, 0, GLOW, GLOW)
    deck.prism(rect(0, 0, 9.4, 9.4), edge, -0.55, -0.20, DEEPGOLD, GOLD)
    deck.prism(rect(0, 0, 4.5, 4.5), rect(0, 0, 9.4, 9.4), -2.2, -0.55, PLUM, mix(PLUM, MARBLE, 0.3))
    deck.face([(x, -2.2, z) for x, z in rect(0, 0, 4.5, 4.5)], HOT)
    # Helikopterplatz
    (hx, hz), n = PADS[0], 28
    ring = lambda r, y: [(hx + r * math.cos(TAU * k / n), y, hz + r * math.sin(TAU * k / n)) for k in range(n)]
    for r, y, tone in ((4.0, 0.012, HOT), (3.75, 0.024, NIGHT), (3.1, 0.036, PAINT), (2.8, 0.048, NIGHT)):
        deck.face(ring(r, y), tone)
    for a in (PI / 4, 3 * PI / 4):
        deck.face([(x, 0.060, z) for x, z in rect(hx, hz, 2.3, 0.26, a)], PAINT)
    # Flugzeugplatz: Feld mit gelbem Rand und Flugzeugumriss
    px, pz = PADS[1]
    deck.face([(px - 4.7, 0.012, pz - 5.2), (px + 4.7, 0.012, pz - 5.2), (px + 4.7, 0.012, pz + 5.2), (px - 4.7, 0.012, pz + 5.2)], LANE)
    deck.face([(px - 4.45, 0.024, pz - 4.95), (px + 4.45, 0.024, pz - 4.95), (px + 4.45, 0.024, pz + 4.95), (px - 4.45, 0.024, pz + 4.95)], mix(ASPHALT, NIGHT, 0.25))
    half = [(0, 3.4), (0.35, 2.9), (0.38, 1.2), (3.4, -0.4), (3.4, -1.1), (0.38, -0.5), (0.28, -2.2), (1.2, -2.9), (1.2, -3.4), (0, -3.1)]
    deck.face([(px + x, 0.036, pz + z) for x, z in half + [(-x, z) for x, z in reversed(half[1:-1])]], PAINT)
    # Gelaender mit Glas und Lichtkugeln
    def rail(a, b):
        a, b = Vector((a[0], 0, a[1])), Vector((b[0], 0, b[1]))
        way = (b - a).normalized()
        u, parts = Vector((-way.z, 0, way.x)) * 0.05, max(1, round((b - a).length / 2.5))
        up = lambda p, y: p + Vector((0, y, 0))
        for y0, y1, tone in ((0.98, 1.08, GOLD), (0.42, 0.48, HOT)):
            for s in SIDES:
                deck.face([up(a + u * s, y0), up(b + u * s, y0), up(b + u * s, y1), up(a + u * s, y1)], tone)
            deck.face([up(a - u, y1), up(b - u, y1), up(b + u, y1), up(a + u, y1)], tone)
        deck.face([up(a, 0.08), up(b, 0.08), up(b, 0.42), up(a, 0.42)], mix(TEAL, SHINE_GLASS, 0.6))
        for k in range(parts + 1):
            p = a.lerp(b, k / parts)
            deck.block((p.x, 0.52, p.z), (0.14, 1.04, 0.14), GOLD)
            if k % 2 == 0:
                deck.turned((p.x, 1.08, p.z), [(0, 0.05, GOLD), (0.06, 0.13, HOT), (0.20, 0.11, HOT), (0.27, 0, HOT)], 7)
    e = 9.86
    rail((-2.5, -e), (-e, -e))
    rail((-e, -e), (-e, e))
    rail((-e, e), (e, e))
    rail((e, e), (e, -e))
    rail((e, -e), (2.5, -e))


# ---------------------------------------------------------------- Bau und Export

def swap(p):
    return Vector((p.x, p.z, p.y))


def joined(name, parts):
    """Setzt fertige Objekte mit Versatz zu einem Modell zusammen (Punkte in Blender-Achsen)."""
    graph = bpy.context.evaluated_depsgraph_get()
    verts, faces, colors = [], [], []
    for obj, shift in parts:
        near_ = obj.evaluated_get(graph)
        mesh = near_.to_mesh()
        base = len(verts)
        verts += [v.co + swap(Vector(shift)) for v in mesh.vertices]
        faces += [tuple(base + i for i in p.vertices) for p in mesh.polygons]
        colors += [tuple(d.color) for d in mesh.color_attributes["Pigment"].data]
        near_.to_mesh_clear()
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    layer = mesh.color_attributes.new("Pigment", "FLOAT_COLOR", "POINT")
    for item, color in zip(layer.data, colors):
        item.color = color
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    return obj


# ---------------------------------------------------------------- Stadtroutine: Schild, Rad, Spiegel, Parkplatz, Drohne

def sign_lift_clean():
    """Aufzugschild ohne Text: links (fuer den Betrachter, also +x) sauberes Auto mit Haken, rechts Dreckkarre mit X."""
    m = Plain("signLiftClean", 0.0)
    for s in SIDES:
        m.turned((s * 1.05, 0, -0.09), [(0, 0.16, COAL), (0.06, 0.14, COAL), (0.07, 0.05, CHROME), (1.35, 0.05, CHROME), (1.37, 0, CHROME)], 8)
    m.block((0, 1.90, -0.035), (2.80, 1.40, 0.05), ZINC, floor=True)
    quad = lambda x0, x1, y0, y1, z, tone: m.face([(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)], tone)
    quad(-1.40, 1.40, 1.20, 2.60, -0.006, COAL)
    quad(-1.35, 1.35, 1.25, 2.55, 0.0, PALE_)
    quad(-0.02, 0.02, 1.31, 2.49, 0.008, COAL)
    green, x0, x1 = rgb(36, 168, 72), 0.70, -0.70
    # Sauber: glaenzender Wagen, Funkeln, Haken (u = nach rechts fuer den Betrachter)
    icon_car(m, (x0, 1.36), 0.52, 0.024, rgb(48, 156, 236), rgb(196, 238, 255), INK, False, CHROME)
    for a, b in (((0.09, 1.51), (-0.03, 1.62)), ((-0.04, 1.50), (-0.11, 1.565))):  # Glanzstreifen auf dem Lack
        beam(m, (x0 + a[0], a[1]), (x0 + b[0], b[1]), 0.022, 0.046, WHITE)
    for x, y, r in ((0.50, 1.90, 0.11), (-0.50, 1.84, 0.09), (-0.54, 2.34, 0.07), (0.48, 2.40, 0.06)):
        sparkle(m, x0 + x, y, r, 0.046, HOT)
    check = [(x0 - u, v) for u, v in ((-0.30, 2.18), (-0.07, 1.98), (0.33, 2.42))]
    beam(m, check[0], check[1], 0.13, 0.034, green)
    beam(m, check[1], check[2], 0.13, 0.036, green)
    for x, y in check:
        disc(m, (x, y), 0.065, 0.040, green, 12)
    # Dreckig: matter Wagen voller brauner Kleckse, rotes X
    icon_car(m, (x1, 1.36), 0.52, 0.024, rgb(150, 156, 160), rgb(176, 170, 150), INK, False, ZINC)
    rng = random.Random(41)
    for k, (x, y, r) in enumerate(((-0.38, 1.54, 0.085), (-0.12, 1.50, 0.065), (0.17, 1.57, 0.095), (0.40, 1.52, 0.075), (-0.05, 1.71, 0.070), (0.14, 1.80, 0.055), (-0.22, 1.64, 0.050), (0.30, 1.41, 0.060), (-0.33, 1.40, 0.055))):
        ring = [(r * rng.uniform(0.6, 1.35) * math.cos(TAU * i / 11), r * rng.uniform(0.6, 1.35) * math.sin(TAU * i / 11)) for i in range(11)]
        flat(m, ring, 0.046 + 0.001 * k, MUD[k % 5], (x1 + x, y))
    for x, y, r in ((-0.52, 1.70, 0.030), (0.50, 1.76, 0.024), (0.05, 1.33, 0.028), (-0.45, 1.28, 0.022)):
        disc(m, (x1 + x, y), r, 0.050, MUD[0], 8)
    for k, q in enumerate((1, -1)):
        a, b = (x1 - 0.23, 2.21 - q * 0.23), (x1 + 0.23, 2.21 + q * 0.23)
        beam(m, a, b, 0.13, 0.034 + 0.002 * k, SIGNRED)
        for x, y in (a, b):
            disc(m, (x, y), 0.065, 0.040, SIGNRED, 12)


def bouncer_wheel():
    """Rad des Tuerstehers, Ursprung in der Radmitte, Achse x, Schauseite +x."""
    car = Car("bouncerWheel")
    car.grain = 0.11
    disc_wheel(car, 0, 0, 0, 0.44, 0.21, STEEL, COAL)


def city_mirror():
    """Goldener Standspiegel: Glas 2.8 x (0.3 bis 2.5) in z = 0, Schauseite +z, Fuss bei y = 0."""
    m = Plain("cityMirror", 0.0)
    glass, shine = rgb(184, 206, 222), rgb(236, 246, 252)
    quad = lambda x0, x1, y0, y1, z, tone: m.face([(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)], tone)
    quad(-1.40, 1.40, 0.30, 2.50, 0.0, glass)
    m.block((0, 1.40, -0.045), (3.00, 2.42, 0.05), DEEPGOLD, floor=True)  # Rueckwand
    for x, w, long_ in ((-1.30, 0.09, 0.70), (-1.13, 0.035, 0.52), (1.02, 0.05, 0.42)):  # Glanz nur am Rand
        y = 1.62 if x < 0 else 0.45
        m.face([(x, y, 0.004), (x + w, y, 0.004), (x + w + 0.20, y + long_, 0.004), (x + 0.20, y + long_, 0.004)], shine)
    for s in SIDES:
        m.tube([(s * 1.50, 0.19, 0.04), (s * 1.50, 2.61, 0.04)], 0.095, GOLD, 10)
        m.tube([(s * 1.57, 0.24, 0.07), (s * 1.57, 2.56, 0.07)], 0.028, DEEPGOLD, 6)
        for y in (0.19, 2.61):
            m.torus((s * 1.52, y, 0.11), (0, 0, 1), 0.11, 0.032, GOLD, 16, 6)
            m.ball((s * 1.52, y, 0.11), 0.038, CARPET, 8, 6)
        for k in range(1, 6):
            m.ball((s * 1.57, 0.2 + 0.4 * k, 0.09), 0.045, GOLD, 8, 6)
        # Geschwungene Fuesse
        m.tube([(s * 1.48, 0.20, 0.0), (s * 1.64, 0.12, 0.02), (s * 1.76, 0.06, 0.06)], [0.085, 0.065, 0.055], DEEPGOLD, 8)
        m.ball((s * 1.76, 0.065, 0.07), 0.065, GOLD, 10, 7)
        m.tube([(s * 1.50, 0.18, -0.02), (s * 1.56, 0.08, -0.22), (s * 1.60, 0.05, -0.36)], [0.070, 0.055, 0.045], DEEPGOLD, 8)
        m.ball((s * 1.60, 0.05, -0.36), 0.050, GOLD, 8, 6)
        # Ranken oben zum Scheitel
        m.tube([(s * 1.45, 2.64, 0.05), (s * 1.00, 2.70, 0.06), (s * 0.55, 2.66, 0.06), (s * 0.30, 2.82, 0.06), (s * 0.10, 2.78, 0.06)], [0.050, 0.045, 0.040, 0.045, 0.030], GOLD, 8)
        m.torus((s * 0.55, 2.77, 0.06), (0, 0, 1), 0.085, 0.024, DEEPGOLD, 14, 5)
    for y in (0.19, 2.61):
        m.tube([(-1.50, y, 0.04), (1.50, y, 0.04)], 0.095, GOLD, 10)
    m.ball((0, 2.78, 0.06), (0.20, 0.17, 0.08), GOLD, 16, 10)
    m.ball((0, 2.78, 0.125), (0.08, 0.10, 0.025), CARPET, 12, 8)
    for x, h in ((-0.15, 3.03), (0, 3.12), (0.15, 3.03)):  # Krone
        m.tube([(x * 0.7, 2.90, 0.06), (x, h, 0.06)], [0.045, 0.012], GOLD, 7)
        m.ball((x, h, 0.06), 0.032, HOT, 8, 6)


def vip_bay():
    """Exklusiver Parkplatz, flach am Boden (y 0.02 bis 0.04), Pfosten mit Kronenschild daneben."""
    m = Plain("vipBay", 0.0)
    violet = rgb(108, 58, 168)
    lay = lambda points, y, tone: m.face([(x, y, z) for x, z in points], tone)
    box = lambda x0, x1, z0, z1, y, tone: lay([(x0, z0), (x1, z0), (x1, z1), (x0, z1)], y, tone)
    box(-1.30, 1.30, -2.10, 2.10, 0.020, violet)
    for s in SIDES:
        box(min(s * 1.18, s * 1.30), max(s * 1.18, s * 1.30), -2.10, 2.10, 0.030, GOLD)
        box(-1.18, 1.18, min(s * 1.98, s * 2.10), max(s * 1.98, s * 2.10), 0.030, GOLD)
    # Krone in der Mitte, Zacken nach +z
    box(-0.55, 0.55, -0.42, -0.26, 0.032, DEEPGOLD)
    box(-0.55, 0.55, -0.20, 0.02, 0.032, GOLD)
    for a, b, tip in ((-0.55, -0.15, (-0.66, 0.46)), (-0.22, 0.22, (0.0, 0.62)), (0.15, 0.55, (0.66, 0.46))):
        lay([(a, 0.02), (b, 0.02), tip], 0.034, GOLD)
        lay([(tip[0] + 0.085 * math.cos(TAU * k / 12), tip[1] + 0.085 * math.sin(TAU * k / 12)) for k in range(12)], 0.040, DEEPGOLD)
    for x in (-0.30, 0.0, 0.30):
        lay([(x, -0.15), (x + 0.06, -0.09), (x, -0.03), (x - 0.06, -0.09)], 0.040, CARPET)
    px, pz = -1.55, -2.0
    m.turned((px, 0, pz), [(0, 0.11, GOLD), (0.04, 0.10, DEEPGOLD), (0.08, 0.035, GOLD), (1.00, 0.030, GOLD), (1.02, 0.045, DEEPGOLD), (1.05, 0, GOLD)], 10)
    m.block((px, 1.21, pz), (0.36, 0.34, 0.04), GOLD, floor=True)
    for d in SIDES:  # beide Seiten, gespiegelt, damit die Flaechen nach aussen zeigen
        sign_ = lambda points, lift, tone: m.face([(px + d * u, v, pz + d * lift) for u, v in points], tone)
        sign_([(-0.15, 1.07), (0.15, 1.07), (0.15, 1.35), (-0.15, 1.35)], 0.022, violet)
        sign_([(-0.10, 1.13), (0.10, 1.13), (0.10, 1.19), (-0.10, 1.19)], 0.027, GOLD)
        for a, b, tip in ((-0.10, -0.02, (-0.12, 1.28)), (-0.045, 0.045, (0.0, 1.31)), (0.02, 0.10, (0.12, 1.28))):
            sign_([(a, 1.19), (b, 1.19), tip], 0.028, GOLD)
    m.ball((px, 1.42, pz), 0.045, HOT, 8, 6)


DRONE_HUBS = [(sx * 0.55, 0.18, sz * 0.55) for sz in (1, -1) for sx in (-1, 1)]


def gold_drone():
    """Aufsichtsdrohne: Ursprung Koerpermitte, Blick +z, Magnetunterkante y = -0.9. Rotoren setzt das Spiel an DRONE_HUBS."""
    car = Car("goldDrone")
    car.grain = 0.05
    navy, white_ = rgb(36, 46, 92), rgb(246, 242, 232)
    car.ball((0, 0, 0), (0.36, 0.26, 0.36), GOLD, 22, 14)
    car.torus((0, -0.05, 0), (0, 1, 0), 0.355, 0.028, DEEPGOLD, 28, 6)
    for x, y, z in DRONE_HUBS:
        car.tube([(x * 0.40, 0.02, z * 0.40), (x, 0.06, z)], [0.055, 0.035], DEEPGOLD, 8)
        car.lathe((x, 0.0, z), (0, 1, 0), [(0, 0, DEEPGOLD), (0, 0.06, DEEPGOLD), (0.11, 0.055, GOLD), (0.15, 0.028, CHROME), (0.17, 0, CHROME)], 12)
        car.torus((x, 0.17, z), (0, 1, 0), 0.45, 0.022, GOLD, 32, 6)
        for k in range(3):  # Speichen unter den Blaettern
            a = TAU * k / 3 + math.atan2(z, x)
            car.tube([(x, 0.08, z), (x + 0.45 * math.cos(a), 0.165, z + 0.45 * math.sin(a))], 0.010, DEEPGOLD, 5)
    # Grosses strenges Auge
    car.torus((0, 0.0, 0.335), (0, 0, 1), 0.175, 0.035, DEEPGOLD, 26, 7)
    car.ball((0, 0.0, 0.31), (0.165, 0.165, 0.09), white_, 20, 12)
    car.ball((0, -0.015, 0.395), (0.075, 0.075, 0.022), rgb(196, 62, 34), 16, 8)
    car.ball((0, -0.015, 0.415), (0.035, 0.035, 0.012), INK, 12, 8)
    car.ball((-0.025, 0.012, 0.427), 0.011, WHITE, 6, 4)
    for s in SIDES:  # Lider als finstere Brauen, zur Mitte tiefer
        car.tube([(s * 0.21, 0.135, 0.37), (s * 0.10, 0.095, 0.43), (s * 0.005, 0.050, 0.435)], [0.030, 0.038, 0.032], DEEPGOLD, 8)
    # Dienstmuetze
    car.lathe((0, 0.20, 0.02), (0, 1, 0), [(0, 0, navy), (0, 0.215, navy), (0.035, 0.22, COAL), (0.09, 0.22, COAL), (0.095, 0.215, navy), (0.16, 0.285, navy), (0.19, 0.27, navy), (0.215, 0.15, navy), (0.22, 0, navy)], 24)
    car.torus((0, 0.245, 0.02), (0, 1, 0), 0.222, 0.010, GOLD, 26, 5)
    visor = lambda a, r, y: Vector((r * math.cos(a), y, 0.02 + r * math.sin(a)))
    for k in range(10):
        a, b = PI * (0.18 + 0.064 * k), PI * (0.18 + 0.064 * (k + 1))
        ring = [visor(a, 0.215, 0.24), visor(b, 0.215, 0.24), visor(b, 0.34, 0.205), visor(a, 0.34, 0.205)]
        car.raw(ring, COAL)
        car.raw([p - Vector((0, 0.014, 0)) for p in reversed(ring)], INK)
    star(car, (0, 0.315, 0.285), (0, 0.25, 1), 0.06, HOT)
    # Stange und Hufeisenmagnet, Unterkante genau y = -0.9
    car.tube([(0, -0.22, 0), (0, -0.46, 0)], 0.030, CHROME, 8)
    for y in (-0.31, -0.38):
        car.torus((0, y, 0), (0, 1, 0), 0.045, 0.012, DEEPGOLD, 12, 5)
    car.ball((0, -0.45, 0), 0.065, GOLD, 10, 7)
    car.tube([(0.18 * math.cos(PI * k / 12), -0.66 + 0.18 * math.sin(PI * k / 12), 0) for k in range(13)], 0.075, CARPET, 12)
    for s in SIDES:
        car.lathe((s * 0.18, -0.90, 0), (0, 1, 0), [(0, 0, CHROME), (0, 0.075, CHROME), (0.10, 0.075, CHROME), (0.10, 0.076, CARPET), (0.245, 0.076, CARPET)], 12)


def drone_rotor():
    """Ein Blattpaar, Ursprung Nabe, dreht um y, Radius 0.42."""
    car = Car("droneRotor")
    car.grain = 0.03
    for s in SIDES:
        car.box((s * 0.22, 0, 0), (0.40, 0.008, 0.065), CREAM, (s * 0.20, 0, 0))
    car.lathe((0, -0.018, 0), (0, 1, 0), [(0, 0, DEEPGOLD), (0, 0.040, DEEPGOLD), (0.028, 0.038, GOLD), (0.048, 0, GOLD)], 12)


def ask_mark():
    """Goldenes Fragezeichen, 0.55 m, Ursprung Mitte, Schauseite +z (fuer den Betrachter liegt rechts bei -x)."""
    car = Car("askMark")
    car.grain = 0.04
    path = [(-0.125, 0.115), (-0.115, 0.185), (-0.065, 0.222), (0, 0.232), (0.070, 0.218), (0.118, 0.175), (0.128, 0.115), (0.100, 0.060), (0.040, 0.015), (0.005, -0.030), (0, -0.095)]
    car.tube([(-u, v, 0) for u, v in path], 0.043, GOLD, 12)
    for u, v in (path[0], path[-1]):
        car.ball((-u, v, 0), 0.043, GOLD, 12, 8)
    car.ball((0, -0.222, 0), 0.053, GOLD, 14, 10)


def thinned(obj, keep):
    """Reduzierte Fassung eines Objekts, Punkte vorher zusammengelegt (simplify aus build_far_models.py)."""
    mesh = obj.data
    mesh.calc_loop_triangles()
    points = [(v.co.x, v.co.z, v.co.y, *(max(0, min(255, round(c * 255))) for c in d.color)) for v, d in zip(mesh.vertices, mesh.color_attributes["Pigment"].data)]
    return simplify(obj.name + "Far", points, [i for t in mesh.loop_triangles for i in t.vertices], keep)


def motorcycle():
    """Reihenfolge zaehlt: Schrammen liegen auf dem fertigen Rumpf, Ring und Schmutz darueber."""
    first = len(models)
    car, steer, wheel = bike_body(), bike_steer(), bike_wheel()
    draft = [m.build() for m in (car, steer, wheel)]
    skins = [Skin(obj) for obj in draft]
    for obj in draft:
        bpy.data.objects.remove(obj)
    bike_scratches(car, 5, skins[0], ((0.40, 0.98), (-0.45, 0.32)))
    bike_scratches(steer, 6, skins[1], ((0.92, 1.12), (0.46, 0.62)))
    done = {id(m): m.build() for m in (car, steer, wheel)}
    parts = [done[id(m)] for m in (car, steer, wheel)]
    bike_eye()
    ring = bike_ring(("bikeRing", "bikeRingSteer", "bikeRingWheel"), *skins)
    bike_dirt(*skins)
    ready = parts + [m.build() for m in models[first:] if id(m) not in done]
    # Fernmodell: Teile einzeln reduziert, Ringkratzer unreduziert und etwas weiter aussen
    count = len(models)
    bike_ring(("farRing", "farRingSteer", "farRingWheel"), *skins, lift=0.016, n=28)
    rings = [m.build() for m in models[count:]]
    del models[first:]
    axles = ((0, WHEEL_R, AXLE), (0, WHEEL_R, -AXLE))
    thin = [thinned(parts[0], 0.13), thinned(parts[1], 0.12), thinned(parts[2], 0.12)]
    ready.append(joined("bikeBody~", [(thin[0], (0, 0, 0)), (thin[1], (0, 0, 0)), (rings[0], (0, 0, 0)), (rings[1], (0, 0, 0))] + [(obj, axle) for obj in (thin[2], rings[2]) for axle in axles]))
    return ready


import struct

HERE = HOME
with open(os.path.join(HOME, "build_far_models.py"), encoding="utf-8") as far:
    exec(compile(far.read().split("models = read(")[0], "build_far_models.py", "exec"))

finished = motorcycle()
for make in (rich_towers, runway_strip, airliner, helipad, helicopter, heli_rotor, charge_cafe, cafe_steam, tyre_salon, salon_scissor, drive_in, film_cars,
             waiter_car, waiter_mirror, jump_wall, trophy, barrier_shard, alarm_lamp, police_car, police_van, barricade, police_tape,
             sign_no_wreck, sign_no_yard, sign_clean_only, sign_luxury_only, bouncer_car, bouncer_wheel, sign_lift_clean, city_mirror, vip_bay, gold_drone, drone_rotor, ask_mark, monocle, rope_post, red_rope, lift_shaft, lift_cabin, sky_deck):
    make()
villa(Plain("villaGarage", 0.02), ROSE, GLOW, 2)
FAR = True
villa(Plain("villaGarage", 0.02), ROSE, GLOW, 2)

args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
target = args[0] if args else os.path.join(HOME, "..", "Unity", "Assets", "Resources", "PlanetModels.bytes")
lumen.save(target, finished + [m.build() for m in models])
