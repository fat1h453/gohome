"""Baut Motorhaube, offenen Motorraum, Highway und Grossstadt: Unity/Assets/Resources/HighwayModels.bytes.

blender --background --factory-startup --python-exit-code 3 --python Blender/build_highway.py
Optional hinter "--": anderer Zielpfad.

Das Motorrad steht in build_planet.py.
hwRoad reicht von z = 0 bis 12 und laesst sich nahtlos aneinanderreihen, die Fahrbahn liegt genau auf y = 0.
cityCore hat seinen Ursprung am Boden mitten im Prachttor. Dahinter ist die Stadt befahrbar: Hinter dem Tor (z > 4.8)
bis z = 170 liegt zwischen x = -32 und 32 nur ebener Boden auf y = 0 (CORRIDOR, LANE_END). Von z = 170 bis 200 (CITY_END)
steht dort nur der Palast mit |x| <= 16.5, daneben und dahinter ist der Boden frei befahrbar.
Menschen gibt es hier nicht: Gewohnt wird in Tuermen aus offenen Stellplatz-Etagen (rack, helix, tree) und in Villa-Garagen.
build_city.py und build_planet.py benutzen die Formen aus dieser Datei.
Fernmodelle tragen "~" am Namen, Strasse und Stadt werden dafuer groeber gebaut.
x = rechts, y = oben, z = vorne, Meter.
"""
import os

HOME = os.path.dirname(os.path.abspath(__file__))
with open(os.path.join(HOME, "build_scrapyard.py"), encoding="utf-8") as yard:
    exec(compile(yard.read().split("def dead_wheel")[0], "build_scrapyard.py", "exec"))

# Sitzplaetze auf dem Motorrad (build_planet.py): Hoehe der Sitzflaeche, z von Fahrer und Mitfahrer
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
GARAGE_HOLE = (-30.6, -10.6, 49.8, 68.0)  # x von, bis, z von, bis: Hier fehlt nah der Boden, das Dach von erGarage schliesst ihn
GUEST = (8, 1, 1)  # freier Stellplatz fuer den Fahrzeugaufzug: Turm k = 8 rechts der Allee (Mitte x 41, z 124.6), Etage 1
REAR = False  # Fenster auch auf der Rueckseite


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


# Lacke der Bewohner, FLOOR = Hoehe einer Stellplatz-Etage, TALL in der hinteren Reihe
COATS = (rgb(214, 66, 50), rgb(44, 122, 128), rgb(240, 172, 58), rgb(236, 226, 206), rgb(120, 74, 160), rgb(242, 132, 160), rgb(70, 110, 190), rgb(96, 160, 110))
FLOOR, TALL = 3.3, 4.0


def small_car(city, x, y, z, turn, tone, less=0, kind=0):
    """Geparkter Bewohner, 3.4 lang, Front nach +z (bei turn 0). less: 0 = ganz, 1 = ohne Heck, 2 = nur Gesicht."""
    c, s = math.cos(turn), math.sin(turn)
    at = lambda u, h, v: (x + u * c + v * s, y + h, z - u * s + v * c)
    a, nose, deck, roof = 0.78, (0.72, 0.86, 0.60)[kind], (0.84, 0.95, 0.74)[kind], (1.38, 1.80, 1.12)[kind]
    dark = mix(tone, INK, 0.35)
    city.face([at(-a, 0.2, 1.7), at(a, 0.2, 1.7), at(a, nose, 1.7), at(-a, nose, 1.7)], tone)
    if less == 2:
        city.face([at(-0.6, 0.45, 1.75), at(0.6, 0.45, 1.75), at(0.6, 0.66, 1.75), at(-0.6, 0.66, 1.75)], HOT)
        if not FAR:
            city.face([at(-a * 0.92, deck - 0.2, 1.2), at(a * 0.92, deck - 0.2, 1.2), at(a * 0.7, roof, 0.6), at(-a * 0.7, roof, 0.6)], SHINE_GLASS)
        return
    front, back = (0.95, 1.35, 0.7)[kind], -1.5 if kind == 1 else -1.0
    for q in SIDES:
        city.face([at(q * a, 0.2, -1.7), at(q * a, 0.2, 1.7), at(q * a, nose, 1.7), at(q * a, deck, -1.7)], [dark, dark, tone, tone])
        city.face([at(q * a * 0.92, deck, back - 0.3), at(q * a * 0.92, deck - 0.05, front), at(q * a * 0.72, roof, front - 0.55), at(q * a * 0.72, roof, back)], GLASS)
        if not less:
            city.face([at(q * 0.52 - 0.17, 0.42, 1.74), at(q * 0.52 + 0.17, 0.42, 1.74), at(q * 0.52 + 0.17, 0.66, 1.74), at(q * 0.52 - 0.17, 0.66, 1.74)], HOT)
            for v in (-1.05, 1.05):
                city.face([at(q * (a + 0.03), 0, v - 0.34), at(q * (a + 0.03), 0, v + 0.34), at(q * (a + 0.03), 0.46, v + 0.24), at(q * (a + 0.03), 0.46, v - 0.24)], COAL)
    if less:
        city.face([at(-0.6, 0.45, 1.75), at(0.6, 0.45, 1.75), at(0.6, 0.66, 1.75), at(-0.6, 0.66, 1.75)], HOT)
    city.face([at(-a, nose, 1.7), at(a, nose, 1.7), at(a, deck, -1.7), at(-a, deck, -1.7)], tone)
    city.face([at(-a * 0.92, deck - 0.05, front), at(a * 0.92, deck - 0.05, front), at(a * 0.72, roof, front - 0.55), at(-a * 0.72, roof, front - 0.55)], SHINE_GLASS)
    city.face([at(-a * 0.72, roof, front - 0.55), at(a * 0.72, roof, front - 0.55), at(a * 0.72, roof, back), at(-a * 0.72, roof, back)], tone)
    if not less:
        city.face([at(-a, 0.2, -1.7), at(a, 0.2, -1.7), at(a, deck, -1.7), at(-a, deck, -1.7)], dark)


def resident(city, x, y, z, turn, rng, less):
    """Stellplatz: meistens belegt. Der Zufall laeuft in nah und fern gleich, damit beide Fassungen zusammenpassen."""
    here, tone, kind = rng.random() < 0.80, COATS[rng.randrange(len(COATS))], (0, 0, 1, 2)[rng.randrange(4)]
    if here:
        small_car(city, x, y, z, turn, tone, 2 if FAR else less, kind)


def slab(city, ring, y, tone, neon, top=False):
    """Etagendecke mit Bordstein und Neonkante, Oberkante bei y. Von unten leuchtet sie warm."""
    edge = mix(tone, MARBLE, 0.35)
    city.prism(ring, ring, y - 0.35, y + 0.18, neon if FAR else edge, edge)
    if not FAR:
        out = grow(ring, 0.07)
        for k in range(len(ring)):
            if y < 20 or out[k][1] + out[(k + 1) % len(ring)][1] > -0.1:  # hoch oben nur zur Schauseite
                m = (k + 1) % len(ring)
                city.face([(out[k][0], y - 0.20, out[k][1]), (out[m][0], y - 0.20, out[m][1]), (out[m][0], y - 0.06, out[m][1]), (out[k][0], y - 0.06, out[k][1])], neon)
        if y < 9 or top:
            city.face([(x, y, z) for x, z in ring], mix(tone, INK, 0.45))
    city.face([(x, y - 0.35, z) for x, z in ring], mix(AMBER, tone, 0.35))


def turn_ring(ring, a):
    c, s = math.cos(a), math.sin(a)
    return [(x * c + z * s, z * c - x * s) for x, z in ring]


def rotor_sign(city, x, y, z, r):
    """Landeplatz auf dem Dach: Ring mit Rotorkreuz."""
    n = LOW_POLY(14, 8)
    city.turned((x, y, z), [(0, r, MARBLE), (0.25, r * 1.06, GOLD), (0.27, r * 0.86, HOT), (0.27, r * 0.78, NIGHT), (0.27, 0, NIGHT)], n)
    for a in (0.6, 0.6 + PI / 2):
        city.face([(p, y + 0.30, q) for p, q in rect(x, z, r * 0.62, r * 0.09, a)], MARBLE)


def open_curb(city, first, front, y):
    """Teilt die vordere Kante der Etage: Zwischen x = -1.5 und 1.5 endet sie auf Bodenhoehe."""
    for k in range(first, len(city.faces)):
        points, color = city.faces[k]
        if any(abs(p.z - front) > 1e-3 for p in points) or max(p.y for p in points) < y + 0.1:
            continue
        low, wide, tone = min(p.y for p in points), max(p.x for p in points), color[-1] if isinstance(color[0], tuple) else color
        flat_ = lambda a, b, top: ([Vector((a, low, front)), Vector((b, low, front)), Vector((b, top, front)), Vector((a, top, front))], tone)
        city.faces[k] = flat_(-wide, -1.5, y + 0.18)
        city.faces += [flat_(1.5, wide, y + 0.18), flat_(-1.5, 1.5, y)]
        return


def rack(city, w, d, high, tone, neon, seed, sight=0.0, sides=(1, 1, 1, 0), twist_=0.0, step=0, lift=1, ramp=-1, less=0, roof="spire", storey_=FLOOR, guest=0):
    """Appartement-Turm aus offenen Stellplatz-Etagen, Mitte im Ursprung, Schauseite +z.

    w, d: halbe Breite und Tiefe. sides: belegte Seiten (+z, -x, +x, -z). twist_: Drehung je Etage, step: Absatz alle step Etagen.
    guest: Auf dieser Etage bleibt vorne der mittlere Platz frei, 3 breit und 5 tief, der Bordstein ist dort unterbrochen.
    lift/ramp: Seite (-1, 1) mit glaesernem Lift oder Zickzack-Rampe, 0 = keine. Unter sight verdecken ihn andere Haeuser."""
    rng = random.Random(seed)
    floors = max(3, int((high - 3.0) / storey_))
    size = lambda i: 1.0 if not step else 1.0 - 0.16 * min(2, i // step)
    for i in range(floors + 1):
        y, k, a = 0.25 + storey_ * i, size(max(0, i - 1)), twist_ * i
        hw, hd = w * k, d * k
        hidden = y + storey_ < sight
        if i and not hidden:
            first = len(city.faces)
            slab(city, turn_ring(rect(0, 0, hw, hd), a), y, tone, neon, i == floors or step and i % step == 0)
            if guest and i == guest:
                open_curb(city, first, hd, y)
        if i == floors:
            break
        k = size(i)
        hw, hd = w * k, d * k
        # Kern mit warm beleuchteter Rueckwand der Stellplaetze
        back = -(hd - 3.9) if sides[3] else -(hd - 0.3)
        cx, cz = max(0.9, hw - 3.9), max(back + 0.6, hd - (5.1 if guest and i == guest else 3.9))
        core = turn_ring([(-cx, back), (cx, back), (cx, cz), (-cx, cz)], a)
        light = (AMBER, mix(AMBER, ROSE, 0.45), AMBER, mix(AMBER, GLOW, 0.35))[(i + seed) % 4]
        if hidden:
            city.prism(turn_ring(rect(0, 0, hw, hd), a), turn_ring(rect(0, 0, hw, hd), a), y, y + storey_, mix(tone, INK, 0.5), mix(tone, INK, 0.4))
            continue
        city.prism(core, core, y, y + storey_ - 0.35, mix(light, tone, 0.55), light)
        def park(x, z, turn, gone=False):
            p = turn_ring([(x, z)], a)[0]
            if gone:
                rng.random(), rng.randrange(8), rng.randrange(4)
            else:
                resident(city, p[0], y, p[1], turn + a, rng, max(less, 2 if y > 10 else 1 if y > 6 else 0))
        cells = max(2, int(2 * hw / 2.6))
        for on, z, way in ((sides[0], hd - 1.95, 0.0), (sides[3], 1.95 - hd, PI)):
            for q in range(cells if on else 0):
                park(-hw + 2 * hw * (q + 0.5) / cells, z, way, bool(guest) and i == guest and way == 0 and q == cells // 2)
        low, top = (3.9 - hd if sides[3] else 0.2 - hd), hd - 3.9
        side_cells = max(1, int((top - low) / 2.3))
        for on, s in ((sides[1], -1), (sides[2], 1)):
            for q in range(side_cells if on and not (FAR and less) else 0):
                park(s * (hw - 1.95), low + (top - low) * (q + 0.5) / side_cells, s * PI / 2)
        # Eckstuetzen, bei gedrehten Etagen als schraege Neonlinien
        for e, (p, q) in enumerate(zip(turn_ring(rect(0, 0, hw - 0.2, hd - 0.2), a), turn_ring(rect(0, 0, w * size(i) - 0.2, d * size(i) - 0.2), a + twist_))):
            if FAR or sides[3] == 0 and e < 2:
                continue
            o = 0.13
            for f in ((o, 0), (0, o)):
                city.face([(p[0] - f[0], y, p[1] - f[1]), (p[0] + f[0], y, p[1] + f[1]), (q[0] + f[0], y + storey_, q[1] + f[1]), (q[0] - f[0], y + storey_, q[1] - f[1])], neon if twist_ else GOLD)
        if ramp and not step:  # Zickzack-Rampe aussen
            x0, x1 = ramp * (hw + 0.05), ramp * (hw + 1.75)
            z0, z1 = (hd - 0.4, 0.6 - hd) if i % 2 else (0.6 - hd, hd - 0.4)
            city.face([(x0, y, z0), (x1, y, z0), (x1, y + storey_, z1), (x0, y + storey_, z1)], mix(tone, MARBLE, 0.5))
            city.face([(x1, y - 0.3, z0), (x1, y + 0.35, z0), (x1, y + storey_ + 0.35, z1), (x1, y + storey_ - 0.3, z1)], neon)
            if not FAR and i % 3 == seed % 3:
                t = 0.5
                small_car(city, (x0 + x1) / 2, y + storey_ * t - 0.1, 0, PI if z1 < z0 else 0, COATS[(seed + i) % 8], min(1, max(less, 1)), 0)
    y = 0.25 + storey_ * floors
    if lift and not twist_ and not step:  # glaeserner Lift mit Kabine
        x0, x1, z0, z1 = lift * (w + 0.1), lift * (w + 1.85), d - 4.2, d - 0.4
        for x in (x0, x1):
            for z in (z0, z1):
                city.prism(rect(x, z, 0.09, 0.09), rect(x, z, 0.09, 0.09), 0.25, y + 0.6, GOLD, GOLD)
        for i in range(1, floors + 1) if not FAR else (floors,):
            h = 0.25 + storey_ * i
            city.face([(x1, h - 0.16, z0), (x1, h - 0.16, z1), (x1, h + 0.05, z1), (x1, h + 0.05, z0)], GLOW)
            city.face([(x0, h - 0.16, z1), (x1, h - 0.16, z1), (x1, h + 0.05, z1), (x0, h + 0.05, z1)], GLOW)
        at = 0.25 + storey_ * (1 + seed % max(1, floors - 1))
        cab = [(x0, z0), (x1, z0), (x1, z1), (x0, z1)]
        city.prism(cab, cab, at - 0.2, at + 0.1, HOT, HOT, WINE)
        city.prism(cab, cab, at + 2.3, at + 2.5, HOT, HOT, GOLD)
        small_car(city, (x0 + x1) / 2, at + 0.1, d - 2.2, 0, COATS[seed % 8], 2 if FAR else 1, 0)
    # Dach
    k, a = size(floors - 1), twist_ * floors
    if roof == "pad":
        rotor_sign(city, 0, y + 0.18, 0, min(w, d) * k * 0.80)
    elif roof == "wheel":  # grosses Rad als Wahrzeichen
        r = min(w, d) * k * 0.62
        c = (0, y + r + 0.3, 0)
        n = LOW_POLY(16, 10)
        at = lambda q, e, z: (e * math.cos(TAU * q / n), c[1] + e * math.sin(TAU * q / n), z)
        for q in range(n):
            for z in (-0.35, 0.35):
                city.face([at(q, r, z), at(q + 1, r, z), at(q + 1, r * 0.70, z), at(q, r * 0.70, z)], COAL)
                city.face([at(q, r * 0.70, z), at(q + 1, r * 0.70, z), at(q + 1, r * 0.58, z), at(q, r * 0.58, z)], neon)
            city.face([at(q, r, -0.35), at(q + 1, r, -0.35), at(q + 1, r, 0.35), at(q, r, 0.35)], COAL)
        for q in range(3):
            e = Vector((math.cos(PI * q / 3 + 0.3), math.sin(PI * q / 3 + 0.3), 0)) * r * 0.62
            u = Vector((-e.y, e.x, 0)) * 0.10
            m = Vector(c)
            city.face([m - e - u, m + e - u, m + e + u, m - e + u], GOLD)
    elif roof == "dome":
        dome(city, 0, y + 0.18, 0, min(w, d) * k * 0.86, min(w, d) * k * 0.7, 12)
        spire(city, 0, y + min(w, d) * k * 0.7, 0, 3.0, 0.3)
    else:
        ring = turn_ring(rect(0, 0, w * k * 0.5, d * k * 0.5), a)
        city.prism(ring, ring, y + 0.18, y + 1.6, neon, neon, GOLD)
        spire(city, 0, y + 1.6, 0, max(2.0, high - y - 1.6), w * k * 0.26)


def helix(city, r, high, tone, neon, seed, sight=0.0, all_round=False, less=0, storey_=FLOOR):
    """Runder Turm: Eine Wendelrampe laeuft aussen um die Etagen, die Bewohner stehen im Kreis mit der Front nach aussen."""
    rng, n = random.Random(seed), LOW_POLY(12, 8)
    floors = max(3, int((high - 4.0) / storey_))
    ring, core = oval(0, 0, r, r, n, PI / n), oval(0, 0, max(0.9, r - 3.85), max(0.9, r - 3.85), LOW_POLY(8, 5))
    for i in range(floors + 1):
        y = 0.25 + storey_ * i
        hidden = y + storey_ < sight
        if i and not hidden:
            slab(city, ring, y, tone, neon, i == floors)
        if i == floors:
            break
        if hidden:
            city.prism(ring, ring, y, y + storey_, mix(tone, INK, 0.5), mix(tone, INK, 0.4))
            continue
        light = (AMBER, mix(AMBER, GLOW, 0.35), mix(AMBER, ROSE, 0.45))[(i + seed) % 3]
        city.prism(core, core, y, y + storey_ - 0.35, mix(light, tone, 0.55), light)
        cells = int(TAU * r / 3.0)
        for q in range(cells):
            a = TAU * q / cells + 0.25 * i
            if not all_round and math.cos(a) < (0.2 if FAR else -0.1 if less else -0.35):
                continue
            resident(city, (r - 1.9) * math.sin(a), y, (r - 1.9) * math.cos(a), a, rng, max(less, 2 if y > 10 else 1 if y > 6 else 0))
        # Wendel
        for q in range(n):
            a, b = TAU * q / n, TAU * (q + 1) / n
            if not all_round and math.cos((a + b) / 2) < (-0.1 if FAR or less else -0.5):
                continue
            p, h = lambda t, e: (e * math.sin(t), e * math.cos(t)), lambda t: y + storey_ * t / TAU
            (x0, z0), (x1, z1), (x2, z2), (x3, z3) = p(a, r), p(b, r), p(b, r + 1.0), p(a, r + 1.0)
            if not FAR and not less:
                city.face([(x0, h(a), z0), (x1, h(b), z1), (x2, h(b), z2), (x3, h(a), z3)], mix(tone, MARBLE, 0.45))
            city.face([(x3, h(a) - 0.12, z3), (x2, h(b) - 0.12, z2), (x2, h(b) + 0.30, z2), (x3, h(a) + 0.30, z3)], neon)
    y = 0.25 + storey_ * floors
    dome(city, 0, y + 0.18, 0, r * 0.80, r * 0.72, 12)
    spire(city, 0, y + r * 0.72, 0, max(2.5, high - y - r * 0.72), 0.35)


def tree(city, r, high, seed, all_round=False):
    """Parkbaum: glaeserner Liftstamm, daran offene Teller mit Bewohnern unter freiem Himmel."""
    rng, n = random.Random(seed), LOW_POLY(14, 8)
    stem = oval(0, 0, 1.25, 1.25, LOW_POLY(8, 5))
    city.prism(oval(0, 0, 2.4, 2.4, len(stem)), stem, 0.25, 3.0, DEEPGOLD, GOLD)
    city.prism(stem, stem, 3.0, high - 5, OCEAN, SHINE_GLASS)
    levels = 5
    for i in range(levels):
        y, e = 6.0 + (high - 13.0) * i / (levels - 1), r * (1.0, 0.86, 1.0, 0.80, 0.66)[i]
        neon = (GLOW, PINK, HOT)[(i + seed) % 3]
        city.turned((0, y, 0), [(-1.6, 1.2, DEEPGOLD), (-0.5, e * 0.9, mix(AMBER, ROSE, 0.3)), (-0.15, e, neon), (0.12, e, GOLD), (0.12, 1.2, mix(PLUM, INK, 0.2))], n)
        cells = int(TAU * e / 2.9)
        for q in range(cells):
            a = TAU * q / cells + 0.4 * i
            if not all_round and math.cos(a) < (0 if FAR else -0.45):
                continue
            if e > 3.2:
                resident(city, (e - 1.8) * math.sin(a), y + 0.12, (e - 1.8) * math.cos(a), a, rng, 2 if y > 14 else 1)
    city.turned((0, high - 5, 0), [(0, 1.25, GOLD), (0.6, 2.2, HOT), (1.0, 2.2, GOLD), (1.8, 0.8, GOLD), (2.2, 0, GOLD)], n)
    spire(city, 0, high - 3.2, 0, 3.2, 0.3)


def villa(city, tone, neon, seed):
    """Villa-Garage: x -5 bis 5, z -3.5 bis 3.5, 6 m hoch, Schauseite +z. Unten zwei Tore, oben Salon, daneben Sonnendeck mit Rampe."""
    wall, dark, trim = mix(tone, MARBLE, 0.55), mix(tone, INK, 0.45), GOLD
    city.block((0, 0.12, 0), (10, 0.24, 7), MARBLE, mix(MARBLE, PLUM, 0.12))
    # Erdgeschoss: Waende, dazwischen ein offenes und ein geschlossenes Tor
    for x, w in ((-4.55, 0.5), (-0.95, 0.5), (2.65, 0.5)):
        city.block((x, 1.6, 0.1), (w, 2.72, 6.0), wall)
    city.face([(-4.4, 0.24, -2.9), (2.6, 0.24, -2.9), (2.6, 2.96, -2.9), (-4.4, 2.96, -2.9)], AMBER)
    city.block((-0.95, 3.12, 0), (8.3, 0.34, 6.6), trim, MARBLE, floor=True)
    small_car(city, -2.75, 0.24, 0.7, 0, COATS[seed % 8], 2 if FAR else 0, 0)
    for k in range(LOW_POLY(5, 1)):
        n = LOW_POLY(5, 1)
        y0, y1 = 0.24 + 2.6 * k / n, 0.24 + 2.6 * (k + 1) / n
        city.face([(-0.7, y0, 2.6), (2.4, y0, 2.6), (2.4, y1 - 0.06, 2.6 + 0.05), (-0.7, y1 - 0.06, 2.6 + 0.05)], [mix(tone, INK, 0.15), mix(tone, INK, 0.15), tone, tone])
    # Bullauge im Tor
    city.lathe((0.85, 1.75, 2.66), (0, 0, 1), [(0, 0.52, trim), (0.08, 0.50, trim), (0.05, 0.38, HOT), (0.05, 0, HOT)], LOW_POLY(12, 6))
    # Obergeschoss mit gerundeter Front und Reifenfenster
    n = LOW_POLY(5, 2)
    front = [(-4.6, -3.1), (-4.6, 1.4)] + [(-3.1 - 1.5 * math.cos(PI / 2 * k / n), 1.4 + 1.5 * math.sin(PI / 2 * k / n)) for k in range(1, n + 1)] + [(1.3, 2.9), (1.3, -3.1)]
    city.prism(front, front, 3.29, 5.45, mix(wall, dark, 0.35), wall)
    lid = grow(front, 0.35)
    city.prism(lid, lid, 5.45, 5.75, trim, trim, mix(tone, INK, 0.25))
    city.prism(grow(front, 0.38), grow(front, 0.38), 5.53, 5.63, neon, neon)
    if not FAR:
        city.face([(x, 5.45, z) for x, z in lid], dark)
    city.lathe((-1.3, 4.38, 2.92), (0, 0, 1), [(0, 0.98, COAL), (0.16, 0.94, COAL), (0.16, 0.74, trim), (0.08, 0.68, AMBER), (0.08, 0, HOT)], LOW_POLY(16, 8))
    for a in () if FAR else (0.4, 0.4 + PI / 3, 0.4 + 2 * PI / 3):
        u, v = Vector((math.cos(a), math.sin(a), 0)) * 0.72, Vector((-math.sin(a), math.cos(a), 0)) * 0.045
        m = Vector((-1.3, 4.38, 3.05))
        city.face([m - u - v, m + u - v, m + u + v, m - u + v], trim)
    for s, x in ((-1, -4.63), (1, 1.33)):  # Seitenfenster
        city.face([(x, 3.8, -2.2), (x, 3.8, 0.8), (x, 4.95, 0.8), (x, 4.95, -2.2)], AMBER)
    # Auspuff als Kamin
    city.turned((-3.4, 5.75, -1.8), [(0, 0.24, CHROME), (0.16, 0.24, CHROME), (0.25, 0.30, COAL), (0.25, 0, COAL)], LOW_POLY(8, 5))
    # Sonnendeck auf der rechten Seite, dahinter die Rampe nach oben
    city.block((3.05, 3.22, -0.2), (3.5, 0.20, 5.6), MARBLE, mix(ROSE, MARBLE, 0.5), floor=True)
    city.block((4.72, 1.7, -0.2), (0.22, 2.9, 0.22), trim)
    city.block((4.72, 1.7, 2.3), (0.22, 2.9, 0.22), trim)
    city.face([(2.95, 0.24, 3.3), (4.55, 0.24, 3.3), (4.55, 3.32, -2.9), (2.95, 3.32, -2.9)], mix(dark, MARBLE, 0.35))
    city.face([(4.57, 0.02, 3.3), (4.57, 0.46, 3.3), (4.57, 3.54, -2.9), (4.57, 3.02, -2.9)], neon)
    if FAR:
        return
    small_car(city, 3.2, 3.32, 0.9, 0.5, COATS[(seed + 3) % 8], 1, 2)
    city.turned((4.3, 3.32, -0.6), [(0, 0.04, trim), (2.0, 0.04, trim)], 5)  # Sonnenschirm
    city.turned((4.3, 5.1, -0.6), [(0, 0.95, lambda k: (PINK, MARBLE)[k % 2]), (0.45, 0, lambda k: PINK)], 10)
    for x in (1.6, 4.7):  # Gelaender vorne
        city.block((x, 3.62, 2.5), (0.07, 0.6, 0.07), trim)
    city.block((3.15, 3.92, 2.5), (3.2, 0.07, 0.07), trim)


def put(city, first, x, z, turn):
    """Dreht alles ab Flaeche first um die Hochachse und stellt es an seinen Platz."""
    c, s = math.cos(turn), math.sin(turn)
    for points, _ in city.faces[first:]:
        for p in points:
            p.x, p.z = p.x * c + p.z * s + x, p.z * c - p.x * s + z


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
    global REAR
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
    REAR, dice = True, random.Random(78)  # Seiten und Rueckseite sieht man beim Umrunden
    windows(city, [(8.4, 2.4, z + 6.1), (-8.4, 2.4, z + 6.1), (-8.4, 11, z + 6.1), (8.4, 11, z + 6.1)], (x, z), 1.5, 1.9, dice, 0.95)
    for s in SIDES:
        windows(city, [(s * 9, 2.4, z - 4.5), (s * 9, 2.4, z + 5.5), (s * 9, 11, z + 5.5), (s * 9, 11, z - 4.5)], (0, z), 1.9, 2.8, dice, 0.95)
    REAR = False
    for points, _ in city.faces[first:]:
        for p in points:
            p.x, p.y, p.z = p.x * 1.5, p.y * 1.5, p.z * 1.5 + 184


def punch(city, hole):
    """Schneidet ein Rechteck (x von, bis, z von, bis) aus allen flachen Bodenfeldern. Ecken behalten ihre Farbverlaeufe."""
    x0, x1, z0, z1 = hole
    faces, city.faces = city.faces, []
    for points, color in faces:
        tones = [Vector(c) for c in color] if isinstance(color[0], tuple) else [Vector(color)] * len(points)
        rest = list(zip(points, tones))
        flat_ = all(-0.05 < p.y < 0.02 for p in points)
        if not flat_ or max(p.x for p in points) <= x0 or min(p.x for p in points) >= x1 or max(p.z for p in points) <= z0 or min(p.z for p in points) >= z1:
            city.faces.append((points, color))
            continue
        for axis, limit, way in ((0, x0, 1), (0, x1, -1), (2, z0, 1), (2, z1, -1)):
            out, keep = [], []
            for (a, c), (b, d) in zip(rest, rest[1:] + rest[:1]):
                p, q = (a[axis] - limit) * way, (b[axis] - limit) * way
                if p <= 0:
                    out.append((a, c))
                if p >= 0:
                    keep.append((a, c))
                if p * q < 0:
                    t = p / (p - q)
                    cut = (a.lerp(b, t), c.lerp(d, t))
                    out.append(cut)
                    keep.append(cut)
            if len({tuple(round(v, 4) for v in p) for p, _ in out}) > 2 and max((p[axis] - limit) * -way for p, _ in out) > 1e-4:
                city.faces.append(([p for p, _ in out], [tuple(c) for _, c in out]))
            rest = keep
            if len(rest) < 3:
                break


def ground(city):
    """Allee und polierte Plaza auf y = 0 im Anschluss an hwRoad, daneben die erhoehten Viertel."""
    edge, tile, gold = CORRIDOR, LANE_END / 10, 0.3
    # Traegerplatte knapp darunter, damit an den Naehten der Felder nichts durchblitzt
    city.face([(-edge, -0.03, 0), (edge, -0.03, 0), (edge, -0.03, CITY_END), (-edge, -0.03, CITY_END)], PLAZA)
    city.face([(-edge, -1.2, 0), (edge, -1.2, 0), (edge, 0, 0), (-edge, 0, 0)], mix(MARBLE, PLUM, 0.4))
    polish = mix(ASPHALT, WINE, 0.22)  # dunkler, glatter Belag
    cuts = [-6, -5.72, -5.56, -3.07, -2.93, -0.22, -0.08, 0.08, 0.22, 2.93, 3.07, 5.56, 5.72, 6]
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
    city.face([(-edge, -1.2, CITY_END), (edge, -1.2, CITY_END), (edge, 0, CITY_END), (-edge, 0, CITY_END)], mix(MARBLE, PLUM, 0.4))
    for s in SIDES:
        shade = mix(PLAZA, PLUM, 0.25)
        # Viertel neben der Allee. Neben dem Palast bleibt der Boden bis CITY_END auf y = 0 befahrbar
        city.face([(s * x, 0.25, z) for x, z in [(edge, 0), (outer, 0), (outer, CITY_END), (edge, CITY_END)]], shade)
        for i, (a, b) in enumerate(((17, 24.5), (24.5, edge))):
            for j in range(4):
                z0, z1 = LANE_END + 7.5 * j, LANE_END + 7.5 * (j + 1)
                tone = mix(PLAZA, (MARBLE, ROSE)[(i + j) % 2], 0.35)
                city.face([(s * a, 0, z0), (s * b, 0, z0), (s * b, 0, z1), (s * a, 0, z1)], [mix(tone, MARBLE, 0.4), tone, mix(tone, MARBLE, 0.4), tone])
        for (x0, za), (x1, zb) in (((edge, 0), (edge, CITY_END)),):
            city.face([(s * x0, 0, za), (s * x1, 0, zb), (s * x1, 0.25, zb), (s * x0, 0.25, za)], GOLD)
        for (x0, za), (x1, zb) in (((edge, 0), (outer, 0)), ((outer, 0), (outer, CITY_END)), ((outer, CITY_END), (edge, CITY_END))):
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
            if s > 0 and abs(z - 124.6) < 2.6:  # dort steht der Fahrzeugaufzug vor dem Turm (GUEST)
                continue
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


def city_core():
    global FAR
    city = Plain("cityCore", 0.035)
    ground(city)
    if not FAR:
        punch(city, GARAGE_HOLE)
    far, FAR = FAR, False  # Tor und Palast gleichen sich nah und fern, sonst springt die Form beim Heranfahren
    gate(city)
    palace(city)
    FAR = far
    skytrain(city)
    warm, deep = (HONEY, IVORY, ROSE), (OCEAN, WINE, PLUM, JADE, NIGHT)
    kinds = "rack helix villa step rack tree villa twist helix rack villa step helix".split()
    for s in SIDES:
        g, turn = 0 if s < 0 else 5, -s * PI / 2  # Schauseite zur Allee
        # Vordere Reihe an der Allee: innere Kante bei |x| = 36, lokal ist x die Laengsrichtung der Allee
        for k in range(13):
            kind, z, seed, first = kinds[(k + g) % 13], 11 + 14.2 * k, 11 + k + 20 * (s > 0), len(city.faces)
            tone, neon = warm[(k + g) % 3] if k % 2 == 0 else deep[(k + g) % 5], (GLOW, PINK, HOT)[seed % 3]
            high = 19 + 7 * noise_at(k, seed) + 4 * (k % 3)
            if kind == "rack":
                rack(city, 4.6, 4.8, high, tone, neon, seed, lift=s, ramp=-s, roof=("wheel", "pad")[k % 2], guest=GUEST[2] if (k, s) == GUEST[:2] else 0)
            elif kind == "step":
                rack(city, 5.6, 5.0, high + 4, tone, neon, seed, step=3, roof="spire")
            elif kind == "twist":
                rack(city, 4.3, 4.3, high + 6, tone, neon, seed, twist_=0.11, roof="spire")
            elif kind == "helix":
                helix(city, 4.9, high, tone, neon, seed)
            elif kind == "tree":
                tree(city, 5.2, 38, seed)
            else:
                villa(city, tone, neon, seed)
            put(city, first, s * (36.0 + {"helix": 6.0, "villa": 3.6, "tree": 5.4, "twist": 5.6}.get(kind, 5.0)), z, turn)
        # Hintere Reihe: hohe Tuerme. Unten verdeckt sie die vordere Reihe, ausser hinter den Villen
        for k in range(9):
            z, seed, high, first = 14 + 20.5 * k, 51 + k + 20 * (s > 0), 40 + 20 * noise_at(k, 3 + g) + 5 * (k % 2), len(city.faces)
            tone, neon = deep[(k + g) % 5] if k % 3 else warm[(k + g) % 3], (PINK, GLOW, HOT)[seed % 3]
            open_ = any(kinds[(j + g) % 13] == "villa" and abs(11 + 14.2 * j - z) < 15 for j in range(13))
            sight, near_side = 4 if k == 0 else 7 if open_ else 16, (1, 1, 0, 0) if s > 0 else (1, 0, 1, 0)
            [lambda: rack(city, 6.0, 5.6, high, tone, neon, seed, sight, near_side, lift=0, ramp=0, less=2, roof="pad", storey_=TALL),
             lambda: helix(city, 5.8, high, tone, neon, seed, sight, less=2, storey_=TALL),
             lambda: rack(city, 6.4, 6.0, high, tone, neon, seed, sight, near_side, step=4, less=2, roof="dome", storey_=TALL),
             lambda: rack(city, 5.2, 5.2, high, tone, neon, seed, sight, near_side, twist_=0.09, less=2, roof="wheel", storey_=TALL)][(k + g) % 4]()
            put(city, first, s * 58, z, turn)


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
