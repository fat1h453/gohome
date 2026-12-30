"""Baut Rostmotorrad, Motorhaube, offenen Motorraum, Highway und Grossstadt: Unity/Assets/Resources/HighwayModels.bytes.

blender --background --factory-startup --python-exit-code 3 --python Blender/build_highway.py
Optional hinter "--": anderer Zielpfad.

bikeRust gleicht motorBike aus build_vehicles.py in Ausmassen und Augenplatz (BodyOf in World/Fernlicht.CarPlanet.cs).
hwRoad reicht von z = 0 bis 12 und laesst sich nahtlos aneinanderreihen, die Fahrbahn liegt genau auf y = 0.
cityCore hat seinen Ursprung am Boden mitten im Prachttor. Dahinter ist die Stadt befahrbar: Hinter dem Tor (z > 4.8)
bis z = 170 liegt zwischen x = -32 und 32 nur ebener Boden auf y = 0 (CORRIDOR, LANE_END). Alles andere steht aussen.
build_city.py benutzt die Formen aus dieser Datei fuer die Stationen der Stadt.
Fernmodelle tragen "~" am Namen. Strasse und Stadt werden dafuer groeber gebaut, das Motorrad wird reduziert.
x = rechts, y = oben, z = vorne, Meter.
"""
import os

HOME = os.path.dirname(os.path.abspath(__file__))
with open(os.path.join(HOME, "build_scrapyard.py"), encoding="utf-8") as yard:
    exec(compile(yard.read().split("def dead_wheel")[0], "build_scrapyard.py", "exec"))

# Sitzplaetze auf bikeRust: Hoehe der Sitzflaeche, z von Fahrer und Mitfahrer
SEAT_Y, SEATS = 0.955, (-0.22, -0.70)


def over_rust(car, tones, seed):
    """Ersetzt reine Farben durch Restlack mit Rostflecken. tones: alte Farbe -> neue Lackfarbe."""
    for i, (points, color) in enumerate(car.faces):
        if isinstance(color[0], (list, tuple)):  # weiche Schlaeuche tragen eine Farbe je Ecke
            color = color[0]
        for old, new in tones:
            if all(abs(a - b) < 0.004 for a, b in zip(old, color)):
                car.faces[i] = (points, [corroded(new, seed)(p.x * 2.2, p.y * 0.55 - 0.1, p.z * 2.2) for p in points])
                break


# ---------------------------------------------------------------- Rostmotorrad

def bike_rust():
    car = Car("bikeRust")
    car.grain = 0.085
    dull = rgb(150, 152, 146)
    for z in (0.80, -0.80):
        car.wheel(0, 0.345, z, 0.345, 0.095, RUST, DUST, flat=0.07 if z > 0 else 0.03)
    car.fender(0.0001, 0.345, 0.80, 0.40, 0.10, RED, 0.62, PI - 0.3, 0.03, dull)
    car.fender(0.0001, 0.345, -0.80, 0.40, 0.10, RED, 0.35, PI - 0.7, 0.03, RUST)
    for s in SIDES:
        car.tube([(s * 0.13, 0.35, 0.80), (s * 0.13, 0.72, 0.68), (s * 0.13, 1.22, 0.48)], 0.036, dull, 8)
        car.tube([(s * 0.13, 0.35, -0.80), (s * 0.15, 0.40, -0.30), (s * 0.13, 0.46, 0.24)], 0.040, DARK_RUST, 7)
        car.tube([(s * 0.14, 0.38, -0.74), (s * 0.15, 0.62, -0.60), (s * 0.14, 0.86, -0.50)], 0.034, dull, 7)
        car.tube([(s * 0.13, 0.46, 0.24), (s * 0.12, 0.80, 0.02), (s * 0.12, 0.83, -0.92)], 0.026, DARK_RUST, 7)  # Rahmen unter der Bank
        for k in range(4):
            car.torus((s * 0.145, 0.50 + 0.075 * k, -0.665 + 0.037 * k), (0, 0.9, 0.4), 0.050, 0.013, RUST, 10, 5)
        # Muede haengende Lenkerenden
        drop = 0.03 if s > 0 else 0.0
        car.tube([(s * 0.10, 1.21, 0.50), (s * 0.26, 1.225, 0.46), (s * 0.40, 1.15 - drop, 0.34)], 0.026, dull, 8)
        car.tube([(s * 0.29, 1.21, 0.44), (s * 0.41, 1.145 - drop, 0.33)], 0.040, RUBBER, 8)
        car.ball((s * 0.12, 0.56, 0.02), (0.13, 0.17, 0.15), STEEL, 10, 8)
        for k in range(4):
            car.torus((s * 0.12, 0.48 + 0.055 * k, 0.02), (0, 1, 0), 0.145, 0.012, RUST if k % 2 else dull, 14, 5)
        car.tube([(s * 0.20, 0.50, 0.12), (s * 0.24, 0.32, 0.02), (s * 0.24, 0.31, -0.5), (s * 0.24, 0.42 if s > 0 else 0.30, -0.98)], [0.036, 0.04, 0.05, 0.062], RUST, 9)
    # Kurzer Tank mit Beule und Deckel
    car.loft([((0, 0.93, -0.03), 0.10, 0.09, MUSTARD), ((0, 0.96, 0.08), 0.19, 0.15, MUSTARD), ((0, 0.98, 0.24), 0.21, 0.18, MUSTARD), ((0, 1.02, 0.42), 0.13, 0.13, MUSTARD), ((0, 1.03, 0.50), 0.06, 0.06, MUSTARD)], 16)
    car.lathe((0, 1.13, 0.20), (0, 1, 0), [(0, 0.05, dull), (0.035, 0.05, dull), (0.04, 0.0, dull)], 12)
    # Lange Sitzbank fuer zwei: abgewetztes Leder, an den Raendern quillt Polster heraus
    def saddle(z, h, side, y):
        worn = soft(side * 2.0, y * 3, z * 5.5, 21)
        if h > 0.6 and worn > 0.52:
            return rgb(206, 188, 142)
        return mix(LEATHER, COAL, 0.45) if h < 0.35 else mix(LEATHER, DUST, 0.25) if worn > 0.2 else LEATHER
    car.hull([(-1.00, 0.90, SEAT_Y + 0.025, 0.11, 0.10), (-0.92, 0.85, SEAT_Y + 0.02, 0.165, 0.155), (-0.70, 0.845, SEAT_Y, 0.18, 0.165), (-0.46, 0.845, SEAT_Y + 0.012, 0.18, 0.165), (-0.22, 0.845, SEAT_Y, 0.17, 0.155), (-0.02, 0.86, SEAT_Y + 0.01, 0.13, 0.115)], saddle, 26, 0.5, 0.06)
    car.stitches([(-0.15, SEAT_Y + 0.017, -0.46), (0, SEAT_Y + 0.017, -0.46), (0.15, SEAT_Y + 0.017, -0.46)], CREAM, 0.005, 0.04)
    car.tube([(-0.14, 0.87, -0.90), (-0.12, 1.02, -1.03), (0.12, 1.00, -1.03), (0.14, 0.87, -0.90)], 0.018, dull, 6)  # Haltebuegel
    # Traurige Lampe mit Rostring, die Augen setzt das Spiel davor
    car.lamp((0, 1.02, 0.66), 0.17, RED, DARK_RUST, deep=0.11)
    car.box((0.02, 0.72, -0.92), (0.22, 0.05, 0.10), DARK_RUST, (0, 0, 0.16))
    car.ball((0.02, 0.76, -1.0), (0.06, 0.05, 0.04), rgb(126, 52, 38), 8, 5)
    # Lose Kabel, Staender und angenietetes Flickblech
    car.tube([(0.10, 1.06, 0.50), (0.24, 0.86, 0.52), (0.20, 0.66, 0.30), (0.10, 0.62, 0.12)], 0.011, TEAL, 5)
    car.tube([(-0.10, 1.10, 0.52), (-0.22, 0.92, 0.48), (-0.20, 0.72, 0.62)], 0.010, MUSTARD, 5)
    car.tube([(-0.14, 0.40, -0.10), (-0.26, 0.20, -0.16), (-0.34, 0.03, -0.20)], 0.018, STEEL, 6)
    car.sheet_metal(1, 0.98, 0.22, 0.17, 0.12, 0, True)
    over_rust(car, ((RED, rgb(168, 78, 62)), (MUSTARD, rgb(196, 146, 74)), (dull, rgb(150, 152, 146))), 6)


# ---------------------------------------------------------------- Motorhaube

def car_hood():
    """Flache Platte fuer die Rampe: x -0.9 bis 0.9, z -0.8 bis 0.8, Unterkante y = 0, Mitte hoechstens 0.08."""
    car = Car("carHood")
    paint = corroded(rgb(72, 128, 128), 8)
    wide, deep = 14, 12
    def top(u, v):
        rib = 0.006 * math.exp(-((abs(u) - 0.52) / 0.07) ** 2) * min(1, 3 * (1 - abs(v)))
        dentu = 0.010 * soft(u * 2, 0, v * 2, 4)
        return min(0.078, 0.018 + 0.034 * (1 - u * u) * (1 - 0.35 * v * v) + rib + min(0, dentu))
    def spot(i, j, low):
        u, v = -1 + 2 * i / wide, -1 + 2 * j / deep
        trim = 1 - 0.05 * max(0, v) ** 4 * abs(u) ** 6  # vorne leicht gerundete Ecken
        y = top(u, v) - (0.018 if low else 0)
        return Vector((0.9 * u * trim, max(0, y), 0.8 * v))
    for low in (False, True):
        for i in range(wide):
            for j in range(deep):
                quad = [spot(i, j, low), spot(i + 1, j, low), spot(i + 1, j + 1, low), spot(i, j + 1, low)]
                car.raw(quad, [mix(paint(p.x * 1.5, 0.42, p.z * 1.5), DARK_RUST, 0.75 if low else 0) for p in quad])
    rim = [(i, 0) for i in range(wide)] + [(wide, j) for j in range(deep)] + [(i, deep) for i in range(wide, 0, -1)] + [(0, j) for j in range(deep, 0, -1)]
    for a, b in zip(rim, rim[1:] + rim[:1]):
        car.raw([spot(*a, False), spot(*b, False), spot(*b, True), spot(*a, True)], DARK_RUST)
    for s in SIDES:
        # Scharnierblech hinten mit zwei Bolzen, abgerissene Lasche
        car.box((s * 0.55, 0.040, -0.715), (0.22, 0.022, 0.15), STEEL)
        car.box((s * 0.55, 0.026, -0.775), (0.10, 0.040, 0.05), DARK_RUST)
        for x in (-0.06, 0.06):
            car.lathe((s * 0.55 + x, 0.048, -0.70), (0, 1, 0), [(0, 0.018, CHROME), (0.010, 0.018, CHROME), (0.012, 0, CHROME)], 8)
        for k in range(3):  # Luftschlitze
            car.box((s * 0.24, 0.050, -0.34 + 0.09 * k), (0.24, 0.012, 0.028), COAL)
    car.box((0, 0.030, 0.765), (0.20, 0.030, 0.05), STEEL)  # Haubenschloss
    car.sheet_metal(0, -0.60, 0.30, 0.34, 0.26, 0, True)


# ---------------------------------------------------------------- Offener Motorraum

def car_hood_open():
    """Aufsatz fuer einen Spenderwagen: Motorraum mit hochgestellter Haube, gelenkig an der Hinterkante.

    Ursprung: Mitte des Motorraums auf dem Blech, bei junkCar also (0, 0.95, 1.1), wie hoodFrom in Story/Fernlicht.Motorbike.cs.
    Rahmen x -0.62 bis 0.62, z -0.43 bis 0.43. Der Raum liegt flach auf dem geschlossenen Blech, der Motor ragt heraus."""
    car = Car("carHoodOpen")
    tone = corroded(rgb(72, 128, 128), 8)
    paint = lambda p: tone(p.x * 1.5, 0.42, p.z * 1.5)
    car.box((0, -0.03, 0), (1.16, 0.11, 0.80), COAL)
    for i in range(12):  # Boden in kleinen Feldern, eine einzelne grosse Flaeche wuerde bake() als verdeckt verwerfen
        for j in range(8):
            x, z = -0.57 + 0.095 * i, -0.38 + 0.095 * j
            car.raw([Vector((x, 0.045, z)), Vector((x, 0.045, z + 0.095)), Vector((x + 0.095, 0.045, z + 0.095)), Vector((x + 0.095, 0.045, z))], COAL)
    for s in SIDES:
        car.box((s * 0.59, -0.01, 0), (0.06, 0.17, 0.86), RUST)
        car.box((0, -0.01, s * 0.40), (1.16, 0.17, 0.06), DARK_RUST)
    # Motorblock laengs, Zylinderkopf mit Kerzen, Kruemmer und Luftfilter
    car.box((0, 0.10, -0.02), (0.34, 0.18, 0.54), STEEL)
    car.box((0, 0.215, -0.02), (0.25, 0.07, 0.50), rgb(176, 62, 48))
    for k in range(4):
        z = -0.20 + 0.12 * k
        car.lathe((-0.07, 0.24, z), (0, 1, 0), [(0, 0.020, CREAM), (0.035, 0.018, CREAM), (0.045, 0.0, CHROME)], 8)
        car.tube([(-0.07, 0.285, z), (-0.18, 0.27, z), (-0.27, 0.15, z * 0.7)], 0.010, COAL, 5)
        car.tube([(0.16, 0.16, z), (0.25, 0.15, z), (0.27, 0.06, z * 0.8)], 0.026, RUST, 7)
    car.lathe((0.05, 0.24, -0.06), (0, 1, 0), [(0, 0.05, COAL), (0.03, 0.05, COAL), (0.03, 0.115, MUSTARD), (0.085, 0.115, MUSTARD), (0.095, 0.03, CHROME), (0.11, 0.0, CHROME)], 18)
    car.lathe((0, 0.12, 0.25), (0, 0, 1), [(0, 0.09, COAL), (0.02, 0.09, ZINC), (0.03, 0.07, COAL), (0.045, 0.09, ZINC), (0.05, 0.0, STEEL)], 16)
    # Kuehler vorne, Batterie, Wasserbehaelter und Schlaeuche
    car.box((0, 0.10, 0.345), (0.66, 0.18, 0.05), DARK_RUST)
    for k in range(9):
        car.box((-0.28 + 0.07 * k, 0.10, 0.318), (0.014, 0.15, 0.012), ZINC)
    car.lathe((0.18, 0.185, 0.345), (0, 1, 0), [(0, 0.035, CHROME), (0.025, 0.035, CHROME), (0.03, 0.0, CHROME)], 10)
    car.box((-0.42, 0.09, 0.16), (0.20, 0.15, 0.24), COAL)
    for z, c in ((0.08, RED), (0.24, TEAL)):
        car.lathe((-0.42, 0.163, z), (0, 1, 0), [(0, 0.022, c), (0.03, 0.022, c), (0.034, 0.0, c)], 8)
    car.tube([(-0.42, 0.19, 0.08), (-0.40, 0.25, -0.06), (-0.30, 0.17, -0.22)], 0.012, RED, 6)
    car.ball((0.43, 0.09, 0.14), (0.10, 0.085, 0.13), rgb(206, 214, 204), 12, 8)
    car.lathe((0.43, 0.165, 0.14), (0, 1, 0), [(0, 0.035, TEAL), (0.03, 0.035, TEAL), (0.034, 0.0, TEAL)], 10)
    car.tube([(-0.22, 0.15, 0.32), (-0.24, 0.20, 0.20), (-0.14, 0.18, 0.12)], 0.030, RUBBER, 8)
    # Haube, 58 Grad offen. t laeuft von der Achse nach vorne oben, die Lackseite zeigt nach hinten oben
    turn, wide, deep = math.radians(58), 10, 8
    along, out = Vector((0, math.sin(turn), math.cos(turn))), Vector((0, math.cos(turn), -math.sin(turn)))
    hinge = Vector((0, 0.080, -0.41))
    def spot(i, j, low):
        u, t = -1 + 2 * i / wide, j / deep
        trim = 1 - 0.06 * t ** 4 * abs(u) ** 6
        bulge = 0.030 * (1 - u * u) + 0.006 * soft(u * 2, 0, t * 4, 4)
        return hinge + Vector((0.61 * u * trim, 0, 0)) + along * (0.85 * t) + out * (bulge + (0 if low else 0.018))
    for low in (False, True):
        for i in range(wide):
            for j in range(deep):
                quad = [spot(i, j, low), spot(i + 1, j, low), spot(i + 1, j + 1, low), spot(i, j + 1, low)]
                car.raw(quad, [mix(paint(p), DARK_RUST, 0.75 if low else 0) for p in quad])
    rim = [(i, 0) for i in range(wide)] + [(wide, j) for j in range(deep)] + [(i, deep) for i in range(wide, 0, -1)] + [(0, j) for j in range(deep, 0, -1)]
    for a, b in zip(rim, rim[1:] + rim[:1]):
        car.raw([spot(*a, False), spot(*b, False), spot(*b, True), spot(*a, True)], DARK_RUST)
    under = lambda x, t: hinge + Vector((x, 0, 0)) + along * t + out * 0.004
    for s in SIDES:
        car.bar(under(s * 0.50, 0.08), under(s * 0.12, 0.78), 0.018, RUST, 6)  # Verstrebung innen
        car.bar(Vector((s * 0.46 - 0.07, 0.075, -0.41)), Vector((s * 0.46 + 0.07, 0.075, -0.41)), 0.024, STEEL, 8)  # Scharnier
    car.bar((0.55, 0.05, 0.20), under(0.52, 0.55), 0.012, CHROME, 6)  # Haltestange


# ---------------------------------------------------------------- Schlichte Formen mit wenigen Dreiecken

FAR = False
AMBER, PINK, GOLD = (1.0, 0.92, 0.55), (0.98, 0.30, 0.60), (0.95, 0.70, 0.28)
DEEPGOLD, MARBLE, PLAZA = (0.78, 0.52, 0.20), rgb(240, 230, 210), rgb(206, 184, 160)
ASPHALT, SHOULDER, PAINT, LANE = rgb(66, 66, 80), rgb(136, 130, 128), rgb(238, 232, 214), rgb(240, 172, 58)
LOW_POLY = lambda n, less: less if FAR else n


class Plain(Car):
    """Ohne Rundung und Falten: jede Flaeche bleibt, wie sie angegeben ist. Im Fernmodell steht "~" am Namen."""

    def __init__(self, name, jitter=0.03):
        Model.__init__(self, name + ("~" if FAR else ""), jitter)
        self.pelt = None

    def face(self, points, color):
        shade = 1 + self.rng.uniform(-self.jitter, self.jitter)
        tint = lambda c: c if c in (GLOW, HOT, AMBER) else tuple(min(1, v * shade) for v in c)
        self.faces.append(([Vector(p) for p in points], [tint(c) for c in color] if isinstance(color[0], tuple) else tint(color)))

    def build(self):
        """Gleiche Punkte gleicher Farbe werden zusammengelegt."""
        shared, verts, colors, faces = {}, [], [], []
        for points, color in self.faces:
            row = []
            for k, p in enumerate(points):
                c = color[k] if isinstance(color[0], tuple) else color
                key = (round(p.x, 4), round(p.y, 4), round(p.z, 4), tuple(round(v * 255) for v in c))
                if key not in shared:
                    shared[key] = len(verts)
                    verts.append((p.x, p.z, p.y))
                    colors.append((*c, 1.0))
                if shared[key] not in row:
                    row.append(shared[key])
            if len(row) > 2:
                faces.append(row)
        mesh = bpy.data.meshes.new(self.name)
        mesh.from_pydata(verts, [], faces)
        layer = mesh.color_attributes.new("Pigment", "FLOAT_COLOR", "POINT")
        for item, color in zip(layer.data, colors):
            item.color = color
        obj = bpy.data.objects.new(self.name, mesh)
        bpy.context.scene.collection.objects.link(obj)
        return obj

    def block(self, c, size, color, top=None, floor=False):
        x, y, z = c
        a, b, d = (v / 2 for v in size)
        ring = [(x - a, z - d), (x + a, z - d), (x + a, z + d), (x - a, z + d)]
        self.prism(ring, ring, y - b, y + b, color, color, top or color)
        if floor:
            self.face([(p, y - b, q) for p, q in ring], color)
        return self

    def prism(self, low, high, y0, y1, dark, light, top=None):
        """Koerper zwischen zwei Umrissen aus (x, z), unten dunkler als oben."""
        for k in range(len(low)):
            m = (k + 1) % len(low)
            quad = [(low[k][0], y0, low[k][1]), (low[m][0], y0, low[m][1]), (high[m][0], y1, high[m][1]), (high[k][0], y1, high[k][1])]
            self.face(quad, [dark, dark, light, light])
        if top:
            self.face([(x, y1, z) for x, z in high], top)
        return self

    def turned(self, c, profile, seg, cap=False):
        """Drehkoerper um die Hochachse: profile = (Hoehe, Radius, Farbe)."""
        at = lambda k, h, r: (c[0] + r * math.cos(TAU * k / seg), c[1] + h, c[2] + r * math.sin(TAU * k / seg))
        for (h0, r0, tone), (h1, r1, _) in zip(profile, profile[1:]):
            for k in range(seg):
                self.face([at(k, h0, r0), at(k + 1, h0, r0), at(k + 1, h1, r1), at(k, h1, r1)], tone(k) if callable(tone) else tone)
        return self


def oval(x, z, rx, rz, n, turn=0.0):
    return [(x + rx * math.cos(TAU * (k + 0.5) / n + turn), z + rz * math.sin(TAU * (k + 0.5) / n + turn)) for k in range(n)]


def rect(x, z, a, b, turn=0.0):
    c, s = math.cos(turn), math.sin(turn)
    return [(x + p * c - q * s, z + p * s + q * c) for p, q in ((-a, -b), (a, -b), (a, b), (-a, b))]


def grow(ring, by):
    x, z = sum(p[0] for p in ring) / len(ring), sum(p[1] for p in ring) / len(ring)
    out = []
    for p, q in ring:
        far = math.hypot(p - x, q - z)
        out.append((p + (p - x) / far * by, q + (q - z) / far * by))
    return out


def between(a, b, t):
    return [(p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t) for p, q in zip(a, b)]


# ---------------------------------------------------------------- Highway

def hw_road():
    road = Plain("hwRoad", 0.018)
    # Streifen und Asphalt teilen sich eine Ebene, deshalb flackert nichts
    cuts = [-6, -5.72, -5.56, -3.07, -2.93, -0.22, -0.08, 0.08, 0.22, 2.93, 3.07, 5.56, 5.72, 6]
    rows = [0, 1.5, 4.5, 7.5, 10.5, 12]
    for i, (a, b) in enumerate(zip(cuts, cuts[1:])):
        dashed, solid, middle = i in (3, 9), i in (1, 11), i in (5, 7)
        for j, (c, d) in enumerate(zip(rows, rows[1:]) if dashed else [(0, 12)]):
            tone = PAINT if solid or dashed and j % 2 else LANE if middle else ASPHALT
            road.face([(a, 0, c), (b, 0, c), (b, 0, d), (a, 0, d)], tone)
    for s in SIDES:
        # Randbeton, Boeschung und Unterbau
        line = [(6, 0), (7.05, 0), (7.5, -0.35), (7.0, -0.6), (0, -0.6)]
        for (x0, y0), (x1, y1), tone in zip(line, line[1:], (SHOULDER, mix(SHOULDER, COAL, 0.25), COAL, COAL)):
            road.face([(s * x0, y0, 0), (s * x1, y1, 0), (s * x1, y1, 12), (s * x0, y0, 12)], tone)
        for z in (0, 12):
            road.face([(s * x, y, z) for x, y in [(0, 0)] + line], mix(SHOULDER, COAL, 0.5))
        # Leitplanke mit Doppelwelle, Pfosten und Rueckstrahler
        wave = [(6.36, 0.46), (6.28, 0.52), (6.28, 0.58), (6.36, 0.64), (6.28, 0.70), (6.28, 0.76), (6.36, 0.82)]
        if FAR:
            wave = [(6.30, 0.46), (6.30, 0.82)]
        for k, ((x0, y0), (x1, y1)) in enumerate(zip(wave, wave[1:])):
            road.face([(s * x0, y0, 0), (s * x1, y1, 0), (s * x1, y1, 12), (s * x0, y0, 12)], mix(CHROME, STEEL, 0.5 if k % 3 == 1 else 0.15))
        for z in (3, 9) if FAR else (1, 3, 5, 7, 9, 11):
            road.block((s * 6.42, 0.40, z), (0.10, 0.80, 0.14), STEEL)
        for z in (3, 9):
            road.face([(s * 6.27, 0.60, z - 0.10), (s * 6.27, 0.60, z + 0.10), (s * 6.27, 0.68, z + 0.10), (s * 6.27, 0.68, z - 0.10)], HOT)


def hw_lamp():
    """Laterne, Fusspunkt im Ursprung, Arm nach -x."""
    lamp = Plain("hwLamp", 0.02)
    lamp.turned((0, 0, 0), [(0, 0.24, COAL), (0.10, 0.24, COAL), (0.16, 0.15, BRASS), (0.55, 0.11, BRASS), (0.60, 0.085, TEAL), (2.6, 0.075, BRASS), (2.70, 0.075, TEAL), (4.30, 0.055, TEAL)], 10)
    points = [Vector((0, 4.28, 0)), Vector((-0.06, 4.62, 0)), Vector((-0.28, 4.88, 0)), Vector((-0.65, 4.98, 0)), Vector((-1.05, 4.96, 0))]
    lamp.tube(points, [0.055, 0.052, 0.050, 0.046, 0.044], TEAL, 8)
    lamp.tube([(-0.02, 3.95, 0), (-0.30, 4.35, 0), (-0.60, 4.95, 0)], 0.022, BRASS, 6)
    # Schirm wie eine kleine Untertasse, darunter die Leuchtkuppel
    lamp.turned((-1.40, 4.72, 0), [(0.0, 0.40, BRASS), (0.05, 0.42, TEAL), (0.16, 0.30, TEAL), (0.26, 0.12, BRASS), (0.34, 0.03, BRASS), (0.36, 0, BRASS)], 14)
    lamp.turned((-1.40, 4.72, 0), [(0.0, 0.40, GLOW), (-0.09, 0.32, GLOW), (-0.15, 0.17, GLOW), (-0.17, 0, GLOW)], 14)
    lamp.turned((0, 4.25, 0), [(0, 0.075, BRASS), (0.05, 0.10, BRASS), (0.10, 0.075, BRASS), (0.10, 0, BRASS)], 10)


# ---------------------------------------------------------------- Grossstadt

NIGHT, OCEAN, PLUM, JADE, WINE = rgb(38, 58, 104), rgb(26, 92, 116), rgb(84, 56, 112), rgb(30, 104, 98), rgb(112, 46, 74)
HONEY, ROSE, IVORY = rgb(206, 150, 96), rgb(186, 108, 98), rgb(222, 200, 168)
CORRIDOR, LANE_END, CITY_END = 32.0, 170.0, 200.0  # frei befahrbar: |x| < CORRIDOR, z bis LANE_END
REAR = False  # Fenster auch auf der Rueckseite: nur in der vorderen Reihe, die sieht man beim Blick zurueck


def windows(city, quad, centre, cell, floor, rng, lit=0.72):
    """Leuchtende Scheiben auf einem Fassadenfeld (unten links, unten rechts, oben rechts, oben links)."""
    a, b, c, d = (Vector(p) for p in quad)
    n = (b - a).cross(d - a).normalized()
    if n.dot((a + c) / 2 - Vector((centre[0], (a.y + c.y) / 2, centre[1]))) < 0:
        n = -n
    if n.z > 0.35 and (FAR or not REAR) or n.x * centre[0] > 0.35 * abs(centre[0]):  # Rueckseite und Aussenseite sieht niemand
        return
    if n.z > 0.35:
        cell, floor = cell * 1.4, floor * 1.5
    if FAR:
        cell, floor = cell * 2.3, floor * 3.1
    cols, rows = max(1, round((b - a).length / cell)), max(1, round((d - a).length / floor))
    at = lambda u, v: a.lerp(b, u).lerp(d.lerp(c, u), v) + n * 0.08
    for i in range(cols):
        for j in range(rows):
            if rng.random() > lit + (0.12 if FAR else 0):
                continue
            pick = rng.random()
            tone = AMBER if pick < 0.56 else HOT if pick < 0.68 else GLOW if pick < 0.80 else (0.66, 0.86, 0.94)
            u0, u1, v0, v1 = (i + 0.20) / cols, (i + 0.80) / cols, (j + 0.26) / rows, (j + 0.78) / rows
            city.face([at(u0, v0), at(u1, v0), at(u1, v1), at(u0, v1)], tone)


def storey(city, low, high, y0, y1, tone, rng, cell=1.9, floor=2.7, top=True, sight=0.0):
    """Glaskoerper mit Fenstern. Unterhalb von sight verdecken ihn andere Haeuser, dort bleibt er leer."""
    dark, light = mix(tone, INK, 0.45), mix(tone, SHINE_GLASS, 0.30)
    city.prism(low, high, y0, y1, dark, light, mix(tone, INK, 0.25) if top else None)
    start = max(0.0, (sight - y0) / (y1 - y0))
    if start > 0.85:
        return
    ring = between(low, high, start)
    y0 += (y1 - y0) * start
    centre = (sum(p[0] for p in low) / len(low), sum(p[1] for p in low) / len(low))
    for k in range(len(ring)):
        m = (k + 1) % len(ring)
        windows(city, [(ring[k][0], y0, ring[k][1]), (ring[m][0], y0, ring[m][1]), (high[m][0], y1, high[m][1]), (high[k][0], y1, high[k][1])], centre, cell, floor, rng)


def band(city, ring, y, high, by, tone):
    """Umlaufendes Gesims oder Neonband."""
    out = grow(ring, by)
    city.prism(out, out, y, y + high, tone, tone, None if FAR and by < 0.4 else tone)
    if not FAR and by > 0.2:
        city.face([(x, y, z) for x, z in out], tone)


def spire(city, x, y, z, high, r, tone=GOLD):
    city.turned((x, y, z), [(0, r, tone), (high * 0.35, r * 0.45, tone), (high, 0, tone)], LOW_POLY(6, 4))
    if not FAR:
        city.turned((x, y + high * 0.35, z), [(-r * 0.7, 0, HOT), (0, r * 1.1, HOT), (r * 0.7, 0, HOT)], 6)


def dome(city, x, y, z, r, high, seg=16, tones=(GOLD, DEEPGOLD)):
    """Goldkuppel mit Rippen."""
    seg, rows = LOW_POLY(seg, 8), LOW_POLY(5, 3)
    ribs = lambda k: tones[k % 2]
    city.turned((x, y, z), [(high * math.sin(PI / 2 * j / rows), r * math.cos(PI / 2 * j / rows), ribs) for j in range(rows + 1)], seg)


def deco(city, x, z, w, d, high, tone, seed, sight=0.0):
    """Abgetreppter Art-deco-Turm mit goldenen Gesimsen, Ecklisenen und Spitze."""
    rng, y = random.Random(seed), 0.25
    neon = (GLOW, PINK, HOT)[seed % 3]
    body = high * 0.86
    for i, (part, k) in enumerate(((0.52, 1.0), (0.27, 0.76), (0.21, 0.52))):
        ring, up = rect(x, z, w * k, d * k), body * part
        storey(city, ring, ring, y, y + up, tone, rng, sight=sight)
        if not FAR and y + up > sight:
            for p, q in [e for k, e in enumerate(ring) if (k < 2 or REAR) and (k < 2 or abs(e[0]) < abs(x))]:  # goldene Kanten vorne und zur Allee
                city.block((p, y + up / 2, q), (0.36, up, 0.36), GOLD)
        y += up
        band(city, ring, y - 0.5, 0.5, 0.45, GOLD)
        if i < 2:
            inner = rect(x, z, w * (0.76, 0.52)[i], d * (0.76, 0.52)[i])
            band(city, inner, y + 0.4, 0.35, 0.25, neon)
    spire(city, x, y, z, high - y, w * 0.34)


def drum(city, x, z, r, high, tone, seed, sight=0.0):
    """Runder Glasturm mit Neonringen und goldener Kuppel."""
    rng, n = random.Random(seed), LOW_POLY(12, 8)
    cap = r * 0.95
    top = high - cap - r * 0.7
    ring = oval(x, z, r, r, n)
    neon = (PINK, GLOW, HOT)[seed % 3]
    storey(city, ring, ring, 0.25, top, tone, rng, cell=1.9, top=False, sight=sight)
    for k in range(1, 4):
        y = top * k / 3 - (0.6 if k == 3 else 0)
        if y > sight:
            band(city, ring, y, 0.45, 0.35, GOLD if k == 3 else neon)
    dome(city, x, top, z, r * 0.94, cap, 12)
    spire(city, x, top + cap * 0.97, z, r * 0.7, 0.35)


def twist(city, x, z, w, high, tone, seed, sight=0.0):
    """Verdrehter Glasturm, die Kanten laufen als Neonlinien nach oben."""
    rng, parts = random.Random(seed), LOW_POLY(7, 4)
    neon = (GLOW, HOT, PINK)[seed % 3]
    rings = [rect(x, z, w * (1 - 0.30 * k / parts), w * (1 - 0.30 * k / parts), 0.10 + 1.1 * k / parts) for k in range(parts + 1)]
    ys = [0.25 + (high - 3.25) * k / parts for k in range(parts + 1)]
    for k in range(parts):
        storey(city, rings[k], rings[k + 1], ys[k], ys[k + 1], tone, rng, top=k == parts - 1, sight=sight)
        for c in range(4):
            p, q = grow(rings[k], 0.10)[c], grow(rings[k + 1], 0.10)[c]
            if not FAR and min(p[1], q[1]) < z + w * 0.8 and ys[k + 1] > sight:
                way = 0.16
                for e in ((way, 0), (0, way)):
                    city.face([(p[0] - e[0], ys[k], p[1] - e[1]), (p[0] + e[0], ys[k], p[1] + e[1]), (q[0] + e[0], ys[k + 1], q[1] + e[1]), (q[0] - e[0], ys[k + 1], q[1] - e[1])], neon)
    band(city, rings[-1], ys[-1] - 0.3, 0.6, 0.4, GOLD)
    spire(city, x, ys[-1] + 0.3, z, high - ys[-1] - 0.3, w * 0.22)


def sail(city, x, z, w, d, high, tone, seed, sight=0.0):
    """Segelfoermiger Turm: Das Dach faellt schraeg ab, eine goldene Kante laeuft darueber."""
    rng, s = random.Random(seed), 1 if x < 0 else -1
    knee = high * 0.68
    ring = rect(x, z, w, d)
    storey(city, ring, ring, 0.25, knee, tone, rng, top=False, sight=sight)
    a, b = x - s * w, x + s * w  # aussen niedrig, zur Mitte hin hoch
    steps = LOW_POLY(5, 2)
    curve = [(a + (b - a) * k / steps, knee + (high - knee) * (k / steps) ** 1.7) for k in range(steps + 1)]
    for f in (-d, d):
        for (x0, y0), (x1, y1) in zip(curve, curve[1:]):
            city.face([(x0, knee, z + f), (x1, knee, z + f), (x1, y1, z + f), (x0, y0, z + f)], mix(tone, SHINE_GLASS, 0.30))
    city.face([(b, knee, z - d), (b, high, z - d), (b, high, z + d), (b, knee, z + d)], mix(tone, SHINE_GLASS, 0.15))
    windows(city, [(b, knee, z - d), (b, knee, z + d), (b, high - 0.8, z + d), (b, high - 0.8, z - d)], (x, z), 1.9, 2.7, rng)
    for (x0, y0), (x1, y1) in zip(curve, curve[1:]):
        city.face([(x0, y0, z - d), (x1, y1, z - d), (x1, y1, z + d), (x0, y0, z + d)], GOLD)
        city.face([(x0, y0 - 0.5, z - d - 0.12), (x1, y1 - 0.5, z - d - 0.12), (x1, y1, z - d - 0.12), (x0, y0, z - d - 0.12)], GOLD)
    # Bullaugenreihe unter dem Schwung
    for k in range(1, steps):
        px, py = curve[k]
        for y in range(int(knee) + 1, int(py) - 1, LOW_POLY(3, 5)):
            city.face([(px - 0.5, y, z - d - 0.08), (px + 0.5, y, z - d - 0.08), (px + 0.5, y + 1.4, z - d - 0.08), (px - 0.5, y + 1.4, z - d - 0.08)], AMBER)
    band(city, ring, knee - 0.3, 0.35, 0.2, GLOW if seed % 2 else PINK)


def saucer(city, x, z, r, high, seed):
    """Aussichtsturm: schlanker Schaft, oben eine Untertasse mit Restaurant."""
    n = LOW_POLY(14, 8)
    at = high * 0.76
    city.turned((x, 0.25, z), [(0, r * 0.62, MARBLE), (at * 0.35, r * 0.26, MARBLE), (at * 0.75, r * 0.22, MARBLE), (at, r * 0.40, MARBLE)], LOW_POLY(8, 5))
    city.turned((x, at, z), [(0, r * 0.35, DEEPGOLD), (1.0, r * 1.15, GOLD), (1.5, r * 1.22, GLOW), (1.9, r * 1.18, lambda k: AMBER if k % 3 else OCEAN), (3.2, r * 1.02, GOLD), (3.6, r * 1.05, MARBLE), (4.8, r * 0.45, GOLD), (5.4, r * 0.2, GOLD), (5.5, 0, GOLD)], n)
    spire(city, x, at + 5.2, z, high - at - 5.2, 0.45)


def gate(city):
    """Prachttor: Durchfahrt 16 m breit, bis 7.5 m Hoehe senkrecht, Scheitel auf 12 m."""
    z0, z1, half, spring, crown, top = 0.6, 4.4, 8.0, 7.5, 12.0, 16.0
    n = LOW_POLY(18, 10)
    arch = [(half * math.cos(PI * k / n), spring + (crown - spring) * math.sin(PI * k / n)) for k in range(n + 1)]
    for (xa, ya), (xb, yb) in zip(arch, arch[1:]):
        for z in (z0, z1):
            city.face([(xa, ya, z), (xb, yb, z), (xb, top, z), (xa, top, z)], MARBLE)
        city.face([(xa, ya, z0), (xb, yb, z0), (xb, yb, z1), (xa, ya, z1)], DEEPGOLD)
    outline = [(half, 0)] + arch + [(-half, 0)]
    middle = Vector((0, spring - 1.5, 0))
    def ribbon(r0, r1, z, tone):  # Rahmen um die Durchfahrt
        off = lambda p, r: (p[0] + (r if p[1] <= spring and p[0] > 0 else -r if p[1] <= spring else r * p[0] / half), p[1] + (0 if p[1] <= spring else r * (p[1] - spring) / (crown - spring)), z)
        for p, q in zip(outline, outline[1:]):
            city.face([off(p, r0), off(q, r0), off(q, r1), off(p, r1)], tone)
    for front, neon in ((0.46, 0.42),) if FAR else ((0.46, 0.42), (4.54, 4.58)):
        ribbon(0.0, 0.9, front, GOLD)
        ribbon(0.9, 1.25, neon, GLOW)
    city.face([(-half, top, z0), (half, top, z0), (half, top, z1), (-half, top, z1)], GOLD)
    for s in SIDES:
        city.face([(s * half, 0, z0), (s * half, 0, z1), (s * half, spring, z1), (s * half, spring, z0)], DEEPGOLD)
        # Pylone in drei Stufen mit Kuppel
        for x, w, high in ((10.605, 2.6, 18.0), (14.6, 1.6, 13.0)):
            c = s * x
            city.block((c, high / 2, 2.5), (w * 2, high, 3.8 if w > 2 else 3.2), MARBLE)
            city.block((c, high + 0.3, 2.5), (w * 2 + 0.8, 0.6, 4.6 if w > 2 else 4.0), GOLD)
            front = 0.6 if w > 2 else 0.9
            for k in range(LOW_POLY(3, 1)):
                px = c + (k - (LOW_POLY(3, 1) - 1) / 2) * w * 0.6
                for pz in (front - 0.1,) if FAR else (front - 0.1, 5.1 - front):
                    city.face([(px - w * 0.14, 2.0, pz), (px + w * 0.14, 2.0, pz), (px + w * 0.14, high - 1.6, pz), (px - w * 0.14, high - 1.6, pz)], (HOT, AMBER, HOT)[k])
            dome(city, c, high + 0.6, 2.5, w * 0.82, w * 0.9, 12)
            spire(city, c, high + 0.6 + w * 0.88, 2.5, w * 0.9, 0.22)
        # Geschwungene Fluegelmauer nach aussen, sie schliesst die Stadt bis zu den Haeusern ab
        rim = [(16.2 + 3.0 * k, 7.0 - 1.4 * k) for k in range(5)] + [(35.6, 1.4)]
        for (x0, h0), (x1, h1) in zip(rim, rim[1:]):
            for z in (1.4, 2.0):
                city.face([(s * x0, 0, z), (s * x1, 0, z), (s * x1, h1 + 0.2, z), (s * x0, h0 + 0.2, z)], MARBLE)
                e = z - 0.1 if z < 2 else z + 0.1
                city.face([(s * x0, h0, e), (s * x1, h1, e), (s * x1, h1 + 0.4, e), (s * x0, h0 + 0.4, e)], GOLD)
            city.face([(s * x0, h0 + 0.4, 1.3), (s * x1, h1 + 0.4, 1.3), (s * x1, h1 + 0.4, 2.1), (s * x0, h0 + 0.4, 2.1)], GOLD)
    # Sonnenfaecher ueber dem Scheitel
    rays = LOW_POLY(13, 7)
    for k in range(rays):
        a, b = PI * k / rays, PI * (k + 1) / rays
        r = 5.6 if k % 2 == 0 else 4.6
        at = lambda ang, q: (q * math.cos(ang), top + 0.02 + q * math.sin(ang), 2.0)
        city.face([at(a, 1.7), at(b, 1.7), at(b, r), at(a, r)], GOLD if k % 2 == 0 else HOT)
    city.turned((0, top, 2.0), [(0, 1.75, DEEPGOLD), (0.5, 1.7, GOLD), (1.2, 1.25, GOLD), (1.75, 0, GOLD)], LOW_POLY(12, 6))


def palace(city):
    """Kuppelpalast am Ende der Allee, Blickpunkt durch das Tor. Gebaut um den Ursprung, dann vergroessert und verschoben."""
    first, x, z, rng = len(city.faces), 0, 0, random.Random(77)
    for k in range(LOW_POLY(3, 1)):
        city.block((x, 0.3 + 0.5 * k, z - 0.5), (22 - 1.4 * k, 0.6, 15 - 1.4 * k), MARBLE)
    ring = rect(x, z + 0.5, 9, 5.6)
    city.prism(ring, ring, 1.5, 12, mix(MARBLE, PLUM, 0.35), MARBLE, MARBLE)
    windows(city, [(-8.4, 2.4, z - 5.1), (8.4, 2.4, z - 5.1), (8.4, 11, z - 5.1), (-8.4, 11, z - 5.1)], (x, z), 1.9, 2.8, rng, 0.95)
    band(city, ring, 11.6, 0.9, 0.6, GOLD)
    for k in range(LOW_POLY(8, 4)):
        px = -8.4 + 16.8 * k / (LOW_POLY(8, 4) - 1)
        city.turned((px, 1.5, z - 6.0), [(0, 0.42, MARBLE), (10.2, 0.34, MARBLE)], LOW_POLY(6, 4))
    drum_ = oval(x, z, 6.2, 5.4, LOW_POLY(16, 8))
    storey(city, drum_, drum_, 12.4, 19, WINE, rng, 1.7, 3.0, top=False)
    band(city, drum_, 18.6, 0.8, 0.5, GOLD)
    city.turned((x, 19.4, z), [(0, 5.6, MARBLE), (0.6, 6.1, GLOW), (1.0, 6.1, GOLD)], LOW_POLY(18, 8))
    dome(city, x, 20.4, z, 5.9, 8.2, 20)
    city.turned((x, 28.3, z), [(0, 1.3, MARBLE), (0.4, 1.1, AMBER), (2.6, 1.1, GOLD), (2.9, 1.4, GOLD), (4.4, 0.4, GOLD)], LOW_POLY(10, 6))
    spire(city, x, 32.6, z, 7.4, 0.45)
    for s in SIDES:
        dome(city, s * 7.4, 12.4, z - 2.6, 1.9, 2.4, 12)
        spire(city, s * 7.4, 14.7, z - 2.6, 2.4, 0.22)
    for points, _ in city.faces[first:]:
        for p in points:
            p.x, p.y, p.z = p.x * 1.5, p.y * 1.5, p.z * 1.5 + 184
    # Seitenfluegel mit Bogenfenstern auf der Terrasse daneben
    for s in SIDES:
        ring = rect(s * 25.2, 187, 7.6, 6)
        city.prism(ring, ring, 0.25, 13, mix(MARBLE, PLUM, 0.30), MARBLE, MARBLE)
        windows(city, [(s * 25.2 - 7, 2, 181), (s * 25.2 + 7, 2, 181), (s * 25.2 + 7, 11.6, 181), (s * 25.2 - 7, 11.6, 181)], (0, 187), 2.3, 4.6, rng, 1.0)
        band(city, ring, 12.6, 0.9, 0.5, GOLD)
        dome(city, s * 25.2, 13.4, 187, 4.2, 4.6, 14)
        spire(city, s * 25.2, 17.8, 187, 4.4, 0.35)


def ground(city):
    """Allee und polierte Plaza auf y = 0 im Anschluss an hwRoad, daneben die erhoehten Viertel."""
    edge, tile, gold = CORRIDOR, LANE_END / 10, 0.3
    # Traegerplatte knapp darunter, damit an den Naehten der Felder nichts durchblitzt
    city.face([(-edge, -0.03, 0), (edge, -0.03, 0), (edge, -0.03, CITY_END), (-edge, -0.03, CITY_END)], PLAZA)
    city.face([(-edge, -1.2, 0), (edge, -1.2, 0), (edge, 0, 0), (-edge, 0, 0)], mix(MARBLE, PLUM, 0.4))
    polish = mix(ASPHALT, WINE, 0.22)  # dunkler, glatter Belag
    cuts = [-6, -5.72, -5.56, -3.07, -2.93, -0.22, -0.08, 0.08, 0.22, 2.93, 3.07, 5.56, 5.72, 6]
    if FAR:
        city.face([(-6, 0, 0), (6, 0, 0), (6, 0, LANE_END), (-6, 0, LANE_END)], polish)
    else:
        for i, (a, b) in enumerate(zip(cuts, cuts[1:])):
            if i in (3, 9):
                for j in range(34):
                    z0, z1 = LANE_END * j / 34, LANE_END * (j + 1) / 34
                    city.face([(a, 0, z0), (b, 0, z0), (b, 0, z1), (a, 0, z1)], PAINT if j % 2 else polish)
            else:
                city.face([(a, 0, 0), (b, 0, 0), (b, 0, LANE_END), (a, 0, LANE_END)], PAINT if i in (1, 11) else GOLD if i in (5, 7) else polish)
    # Plaza: helle Platten mit gemaltem Glanzverlauf, dazwischen goldene Einlagen
    for s in SIDES:
        rows = [6, edge] if FAR else [6, 6.3, 14.6, 14.75, 23.05, 23.2, 31.4, edge]
        for i, (a, b) in enumerate(zip(rows, rows[1:])):
            if not FAR and i % 2 == 0:
                city.face([(s * a, 0, 0), (s * b, 0, 0), (s * b, 0, LANE_END), (s * a, 0, LANE_END)], GOLD if i == 0 else DEEPGOLD)
                continue
            for j in range(10):
                z0, z1, z2 = tile * j, tile * (j + 0.5), tile * (j + 1) - gold
                for k, (c, d) in enumerate(((z0, z2),) if FAR else ((z0, z1), (z1, z2))):
                    tone = mix(PLAZA, (MARBLE, ROSE, HONEY)[(i // 2 + j + k) % 3], 0.40 if (i // 2 + j + k) % 3 == 0 else 0.22)
                    light = mix(tone, MARBLE, 0.55)
                    city.face([(s * a, 0, c), (s * b, 0, c), (s * b, 0, d), (s * a, 0, d)], [light, tone, light, mix(tone, PLUM, 0.10)])
                city.face([(s * a, 0, z2), (s * b, 0, z2), (s * b, 0, z2 + gold), (s * a, 0, z2 + gold)], DEEPGOLD)
    city.face([(-17, 0, LANE_END), (17, 0, LANE_END), (17, 0, CITY_END), (-17, 0, CITY_END)], PLAZA)
    outer = 70
    for s in SIDES:
        shade = mix(PLAZA, PLUM, 0.25)
        # Viertel neben der Allee und Terrasse neben dem Palast
        for ring in ([(edge, 0), (outer, 0), (outer, CITY_END), (edge, CITY_END)], [(17, LANE_END), (edge, LANE_END), (edge, CITY_END), (17, CITY_END)]):
            city.face([(s * x, 0.25, z) for x, z in ring], shade)
        for (x0, za), (x1, zb) in (((edge, 0), (edge, LANE_END)), ((edge, LANE_END), (17, LANE_END)), ((17, LANE_END), (17, CITY_END))):
            city.face([(s * x0, 0, za), (s * x1, 0, zb), (s * x1, 0.25, zb), (s * x0, 0.25, za)], GOLD)
        for (x0, za), (x1, zb) in (((edge, 0), (outer, 0)), ((outer, 0), (outer, CITY_END)), ((outer, CITY_END), (0, CITY_END))):
            city.face([(s * x0, -1.2, za), (s * x1, -1.2, zb), (s * x1, 0.25, zb), (s * x0, 0.25, za)], mix(MARBLE, PLUM, 0.4))
        # Lichtbaender an der Stadtkante und entlang der Allee
        city.face([(s * edge, 0.28, 0.15), (s * outer, 0.28, 0.15), (s * outer, 0.28, 0.6), (s * edge, 0.28, 0.6)], GLOW)
        city.face([(s * (edge + 0.12), 0.28, 6), (s * (edge + 0.34), 0.28, 6), (s * (edge + 0.34), 0.28, LANE_END), (s * (edge + 0.12), 0.28, LANE_END)], HOT)
        if FAR:
            continue
        for k in range(16):  # goldene Laternen und Kugelbaeume im Wechsel
            z = 9 + 10 * k
            city.turned((s * 32.9, 0.25, z), [(0, 0.20, BRASS), (4.2, 0.10, BRASS)], 5)
            city.turned((s * 32.9, 4.4, z), [(0, 0.1, HOT), (0.40, 0.50, HOT), (0.95, 0, HOT)], 6)
            z += 5
            city.turned((s * 33.3, 0.25, z), [(0, 0.55, MARBLE), (0.5, 0.65, GOLD), (0.5, 0.17, LEATHER), (2.0, 0.13, LEATHER)], 6)
            city.turned((s * 33.3, 2.0, z), [(0, 0.2, rgb(40, 118, 88)), (0.6, 1.05, rgb(52, 142, 96)), (1.6, 0.95, rgb(84, 172, 104)), (2.4, 0, rgb(84, 172, 104))], 7)


def skytrain(city):
    """Glasroehre der Schwebebahn: an beiden Flanken entlang, hinter dem Tor quer ueber die Allee."""
    side, start, stop, low, over = 34.0, 24.0, 168.0, 11.0, 16.5
    path, turns, runs = [], LOW_POLY(6, 3), LOW_POLY(12, 3)
    for k in range(runs):
        path.append(Vector((-side, low, stop + (start - stop) * k / runs)))
    for k in range(turns):  # Bogen, dabei steigt die Roehre ueber die Durchfahrt
        a = PI / 2 * k / turns
        path.append(Vector((-side + 11 * (1 - math.cos(a)), low + (over - low) * (k / turns) ** 2 * 0.6, start - 11 * math.sin(a))))
    for k in range(turns + 1):
        x = -side + 11 + (side - 11) * k / turns
        path.append(Vector((x, low + (over - low) * (0.6 + 0.4 * math.sin(PI / 2 * k / turns)), start - 11)))
    path += [Vector((-p.x, p.y, p.z)) for p in reversed(path[:-1])]
    sides, rings = LOW_POLY(6, 4), []
    for i, p in enumerate(path):
        t = (path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)]).normalized()
        u = Vector((0, 1, 0)).cross(t).normalized()
        w = t.cross(u)
        rings.append([p + u * math.cos(TAU * (k + 0.5) / sides) + w * math.sin(TAU * (k + 0.5) / sides) for k in range(sides)])
    for r, q in zip(rings, rings[1:]):
        for k in range(sides):
            m = (k + 1) % sides
            high = math.sin(TAU * (k + 1) / sides)
            city.face([r[k], q[k], q[m], r[m]], GOLD if high < -0.5 else SHINE_GLASS if high > 0.5 else GLOW)
    for r in (rings[0], rings[-1]):
        city.face(r, GOLD)
    for s in SIDES:
        for k in range(LOW_POLY(9, 5)):
            z = start + 2 + (stop - start - 4) * k / (LOW_POLY(9, 5) - 1)
            city.block((s * side, low / 2 - 0.4, z), (0.7, low - 1.0, 0.7), MARBLE)
            city.block((s * side, low - 1.0, z), (1.5, 0.35, 1.0), GOLD)


def shops(city, s, z, half, tone):
    """Schaufenster und Markise am Fuss eines Turms, zur Allee hin."""
    x = s * 36.0
    if FAR:
        return
    city.block((s * 36.6, 2.0, z), (1.6, 3.5, half * 2), MARBLE)
    city.face([(x - s * 0.24, 0.8, z - half + 0.5), (x - s * 0.24, 0.8, z + half - 0.5), (x - s * 0.24, 3.0, z + half - 0.5), (x - s * 0.24, 3.0, z - half + 0.5)], AMBER)
    for k in range(4):  # gestreifte Markise
        a, b = z - half + half * k / 2, z - half + half * (k + 1) / 2
        city.face([(x - s * 0.2, 3.7, a), (x - s * 0.2, 3.7, b), (x - s * 1.3, 3.1, b), (x - s * 1.3, 3.1, a)], tone if k % 2 else MARBLE)


def city_core():
    global REAR
    city = Plain("cityCore", 0.035)
    ground(city)
    gate(city)
    palace(city)
    skytrain(city)
    warm, deep = (HONEY, IVORY, ROSE), (OCEAN, WINE, PLUM, JADE, NIGHT)
    kinds = "deco drum sail deco twist drum saucer deco sail drum deco twist sail".split()
    for s in SIDES:
        g = 0 if s < 0 else 5
        # Vordere Reihe an der Allee: innere Kante bei |x| = 36
        REAR = True
        for k in range(13):
            kind, z, seed = kinds[(k + g) % 13], 11 + 14.2 * k, 11 + k + 20 * (s > 0)
            tone = warm[(k + g) % 3] if k % 2 == 0 else deep[(k + g) % 5]
            high = 19 + 7 * noise_at(k, seed) + 4 * (k % 3)
            if kind == "deco":
                deco(city, s * 41.2, z, 4.6, 5.0, high, tone, seed)
            elif kind == "drum":
                drum(city, s * 41.4, z, 4.8, high, tone, seed)
            elif kind == "sail":
                sail(city, s * 41.2, z, 4.8, 4.8, high, tone, seed)
            elif kind == "twist":
                twist(city, s * 41.6, z, 3.8, high + 8, tone, seed)
            else:
                saucer(city, s * 41.6, z, 4.4, 40, seed)
            if kind != "saucer":
                shops(city, s, z, 3.4, (WINE, JADE, PINK)[k % 3])
        # Hintere Reihe: hohe Tuerme, unten verdeckt
        REAR = False
        for k in range(9):
            z, seed, high = 14 + 20.5 * k, 51 + k + 20 * (s > 0), 40 + 20 * noise_at(k, 3 + g) + 5 * (k % 2)
            tone, sight = deep[(k + g) % 5] if k % 3 else warm[(k + g) % 3], 4 if k == 0 else 17
            [lambda: deco(city, s * 57, z, 6.2, 6.2, high, tone, seed, sight), lambda: twist(city, s * 58, z, 5.6, high, tone, seed, sight),
             lambda: drum(city, s * 57, z, 5.8, high, tone, seed, sight), lambda: sail(city, s * 57, z, 6.0, 6.0, high - 6, tone, seed, sight)][(k + g) % 4]()


bike_rust()
car_hood()
car_hood_open()
hw_road()
hw_lamp()
city_core()
FAR = True
hw_road()
city_core()

args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
target = args[0] if args else os.path.join(HOME, "..", "Unity", "Assets", "Resources", "HighwayModels.bytes")
lumen.save(target, [m.build() for m in models])

# ---------------------------------------------------------------- Fernmodell des Motorrads, wie in build_vehicles.py
import struct

HERE = HOME
with open(os.path.join(HOME, "build_far_models.py"), encoding="utf-8") as far:
    exec(compile(far.read().split("models = read(")[0], "build_far_models.py", "exec"))
near = read(target)
rest = target + ".far"
lumen.save(rest, [simplify("bikeRust", *near["bikeRust"], 0.16)])
data, more = bytearray(open(target, "rb").read()), open(rest, "rb").read()
os.remove(rest)
data[:4] = struct.pack("<i", struct.unpack_from("<i", data)[0] + 1)
open(target, "wb").write(data + more[4:])
