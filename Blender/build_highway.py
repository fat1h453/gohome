"""Baut Motorhaube, offenen Motorraum, Highway und Grossstadt: Unity/Assets/Resources/HighwayModels.bytes.

blender --background --factory-startup --python-exit-code 3 --python Blender/build_highway.py
Optional hinter "--": anderer Zielpfad.

Das Motorrad steht in build_planet.py.
hwRoad reicht von z = 0 bis 12 und laesst sich nahtlos aneinanderreihen, die Fahrbahn liegt genau auf y = 0.
Die Stadt besteht aus Teilen mit demselben Ursprung, am Boden mitten im Prachttor:
cityCore          Boden und Tor. Hinter dem Tor (z > 4.8) bis z = 244 (CITY_END) liegt zwischen x = -44 und 44 (CORRIDOR) nur ebener
                  Boden auf y = 0. Die Allee endet bei z = 170 (LANE_END), danach folgt der Hof mit |x| <= 16.5 (COURT).
cityRowLA bis RB  Haeuserzeilen samt Sockel (x 44 bis 82), L = x < 0, R = x > 0, A = z < 96, B = z > 96 (HALF). Zwischen z = 88 und 104
                  (GAP) sind sie offen: links bis zur Aussenkante fuer die Strasse zur Arena, rechts als Nische bis x = 59 (NICHE).
cityTrain         Schwebebahn.
cityPalace        Kuppelpalast, Ursprung am Boden in seiner Mitte, Schauseite -z. Ohne Fernmodell.
cityVerge         Plazastreifen x 0 bis 1, wird im Spiel breitgezogen, wenn die Zeilen weiter aussen stehen. Ohne Fernmodell.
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
        bays=[]
        for points, color in self.faces:
            if color is None:
                p,f=points
                bays.append("%.4f %.4f %.4f %.4f" % (p.x,p.y,p.z,math.degrees(math.atan2(f.x-p.x,f.z-p.z))))
                continue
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
        if bays:
            with open(os.path.join(HOME,"..","Unity","Assets","Resources","Bays_"+self.name+".txt"),"w") as file:
                file.write("\n".join(bays))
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
CORRIDOR, LANE_END, CITY_END = 44.0, 170.0, 244.0  # frei befahrbar: |x| < CORRIDOR, die Allee reicht bis LANE_END
OUTER, COURT, HALF, GAP, NICHE = 82.0, 16.5, 96.0, (88.0, 104.0), 59.0  # Aussenkante, Hof, Teilung der Zeilen, Luecke (z), Tiefe der Nische (x)
GARAGE_HOLE = (-30.6, -10.6, 49.8, 68.0)  # x von, bis, z von, bis: Hier fehlt nah der Boden, das Dach von erGarage schliesst ihn
GUEST = (8, 1, 1)  # freier Stellplatz fuer den Fahrzeugaufzug: Turm k = 8 rechts der Allee (Mitte x 53, z 124.6), Etage 1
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


def dome(city, x, y, z, r, high, seg=16, tones=(GOLD, DEEPGOLD), rows=7):
    """Goldkuppel mit Rippen."""
    seg, rows = LOW_POLY(seg, 8), LOW_POLY(rows, 3)
    ribs = lambda k: tones[k % 2]
    city.turned((x, y, z), [(high * math.sin(PI / 2 * j / rows), r * math.cos(PI / 2 * j / rows), ribs) for j in range(rows + 1)], seg)


# Lacke der Bewohner, FLOOR = Hoehe einer Stellplatz-Etage, TALL in der hinteren Reihe
COATS = (rgb(214, 66, 50), rgb(44, 122, 128), rgb(240, 172, 58), rgb(236, 226, 206), rgb(120, 74, 160), rgb(242, 132, 160), rgb(70, 110, 190), rgb(96, 160, 110))
FLOOR, TALL = 3.3, 4.0


def small_car(city, x, y, z, turn, tone, less=0, kind=0):
    if city.name.rstrip("~") not in ("cityRowLA","cityRowLB","cityRowRA","cityRowRB","richTowerA","richTowerB","richTowerC","villaGarage"):
        return souvenir(city,x,y,z,turn,tone,less,kind)
    # Die zwei Punkte werden mit der Etage gedreht. Keine eingebrannten Autos.
    if not city.name.endswith("~"):
        city.faces.append(([Vector((x,y,z)), Vector((x+math.sin(turn),y,z+math.cos(turn)))],None))


def souvenir(city, x, y, z, turn, tone, less=0, kind=0):
    """Geparkter Bewohner, 3.4 lang, Front nach +z (bei turn 0). less: 0 = ganz, 1 = ohne Heck, 2 = nur Gesicht.

    Kind 0 = Limousine, 1 = Van, 2 = Sportwagen. Gerundete Flanken, Kabine mit Pfosten, Raeder mit Felgen, runde Lampen."""
    c, s = math.cos(turn), math.sin(turn)
    at = lambda u, h, v: (x + u * c + v * s, y + h, z - u * s + v * c)
    a, nose, deck, roof = 0.80, (0.72, 0.86, 0.60)[kind], (0.84, 0.95, 0.74)[kind], (1.38, 1.80, 1.12)[kind]
    dark, light = mix(tone, INK, 0.35), mix(tone, WHITE, 0.22)
    front, back = (0.95, 1.35, 0.7)[kind], -1.5 if kind == 1 else -1.0
    if less == 2:
        city.face([at(-a * 0.86, 0.2, 1.7), at(a * 0.86, 0.2, 1.7), at(a * 0.80, nose, 1.7), at(-a * 0.80, nose, 1.7)], [dark, dark, tone, tone])
        if FAR:
            city.face([at(-0.6, 0.45, 1.75), at(0.6, 0.45, 1.75), at(0.6, 0.66, 1.75), at(-0.6, 0.66, 1.75)], HOT)
            return
        for q in SIDES:
            city.face([at(q * 0.26, 0.42, 1.73), at(q * 0.60, 0.42, 1.73), at(q * 0.60, 0.64, 1.73), at(q * 0.26, 0.64, 1.73)], HOT)
        city.face([at(-a * 0.80, nose, 1.7), at(a * 0.80, nose, 1.7), at(a * 0.88, deck - 0.05, front), at(-a * 0.88, deck - 0.05, front)], light)
        city.face([at(-a * 0.88, deck - 0.05, front), at(a * 0.88, deck - 0.05, front), at(a * 0.70, roof, front - 0.55), at(-a * 0.70, roof, front - 0.55)], SHINE_GLASS)
        return
    # Rumpf: je Schnitt unten eingezogen, in der Mitte am breitesten, oben mit Fase
    cuts = [(-1.70, 0.34, deck - 0.06, 0.86), (-1.36, 0.22, deck, 1.0), (1.22, 0.20, nose + 0.06, 1.0), (1.70, 0.30, nose - 0.04, 0.80)][1 if less else 0:]
    def half(cut, q):
        v, low, top, k = cut
        return [at(q * a * k * 0.90, low, v), at(q * a * k, low + 0.42 * (top - low), v), at(q * a * k * 0.96, top - 0.09, v), at(q * a * k * 0.82, top, v)]
    for p, r in zip(cuts, cuts[1:]):
        for q in SIDES:
            f, g = half(p, q), half(r, q)
            for i, (t0, t1) in enumerate(((dark, tone), (tone, tone), (light, light))):
                city.face([f[i], g[i], g[i + 1], f[i + 1]], [t0, t0, t1, t1])
        f, g, h, j = half(p, -1)[3], half(p, 1)[3], half(r, 1)[3], half(r, -1)[3]
        city.face([f, g, h, j], light)
    ends = [(cuts[-1], 1)] if less else [(cuts[-1], 1), (cuts[0], -1)]
    for cut, _ in ends:
        city.face(half(cut, 1) + half(cut, -1)[::-1], tone)
    # Kabine: Blech mit Pfosten, Scheiben liegen knapp davor
    w0, w1, h0, v0, v1, v2, v3 = a * 0.86, a * 0.66, deck - 0.06, back - 0.34, back, front - 0.60, front
    for q in SIDES:
        city.face([at(q * w0, h0, v0), at(q * w0, h0, v3), at(q * w1, roof, v2), at(q * w1, roof, v1)], tone)
        side = lambda m, t: tuple(p + (n - p) * t for p, n in zip(at(q * (w0 + 0.012), h0, v0 + (v3 - v0) * m), at(q * (w1 + 0.012), roof, v1 + (v2 - v1) * m)))
        for m0, m1 in ((0.10, 0.90),) if less else ((0.10, 0.47), (0.53, 0.90)):
            city.face([side(m0, 0.22), side(m1, 0.22), side(m1, 0.86), side(m0, 0.86)], [GLASS, GLASS, SHINE_GLASS, SHINE_GLASS])
    for u, v, way in ((v3, v2, 1),) if less else ((v3, v2, 1), (v0, v1, -1)):
        city.face([at(-w0, h0, u), at(w0, h0, u), at(w1, roof, v), at(-w1, roof, v)], tone)
        pane_ = lambda k, t: at(k * (w0 + (w1 - w0) * t) * 0.88, h0 + (roof - h0) * t + 0.01, u + (v - u) * t + 0.012 * way)
        city.face([pane_(-1, 0.16), pane_(1, 0.16), pane_(1, 0.90), pane_(-1, 0.90)], [GLASS, GLASS, SHINE_GLASS, SHINE_GLASS])
    city.face([at(-w1, roof, v2), at(w1, roof, v2), at(w1, roof, v1), at(-w1, roof, v1)], light)
    # Gesicht: Chromgrill, runde Lampen, Stossstange
    disc_ = lambda u, h, v, r, n, tone_: city.face([at(u + r * math.cos(TAU * k / n + 0.5), h + r * math.sin(TAU * k / n + 0.5), v) for k in range(n)], tone_)
    for q in SIDES:
        if not less:
            disc_(q * 0.44, nose - 0.20, 1.712, 0.165, 8, CHROME)
        disc_(q * 0.44, nose - 0.20, 1.725, 0.125, 4 if less else 8, HOT)
    city.face([at(-0.22, nose - 0.30, 1.712), at(0.22, nose - 0.30, 1.712), at(0.20, nose - 0.12, 1.712), at(-0.20, nose - 0.12, 1.712)], COAL)
    city.face([at(-a * 0.78, 0.27, 1.77), at(a * 0.78, 0.27, 1.77), at(a * 0.78, 0.37, 1.77), at(-a * 0.78, 0.37, 1.77)], CHROME)
    if less:
        for q in SIDES:
            city.face([at(q * a * 0.86, 0, 1.30), at(q * a * 0.60, 0, 1.30), at(q * a * 0.60, 0.34, 1.30), at(q * a * 0.86, 0.34, 1.30)], COAL)
        return
    for q in SIDES:
        city.face([at(q * 0.38, deck - 0.26, -1.712), at(q * 0.62, deck - 0.26, -1.712), at(q * 0.62, deck - 0.14, -1.712), at(q * 0.38, deck - 0.14, -1.712)], EMBER)
        for v in (-1.02, 1.04):
            for r, n, off, tone_ in ((0.335, 10, 0.022, COAL), (0.205, 7, 0.032, CHROME)):
                city.face([at(q * (a + off), 0.335 + r * math.sin(TAU * k / n), v + r * math.cos(TAU * k / n)) for k in range(n)], tone_)
            u0, u1 = q * (a + 0.022), q * (a - 0.16)
            for sg in SIDES:  # Lauf, vorne und hinten sichtbar
                city.face([at(u0, 0.04, v + sg * 0.16), at(u1, 0.04, v + sg * 0.16), at(u1, 0.335, v + sg * 0.335), at(u0, 0.335, v + sg * 0.335)], COAL)
    if kind == 2:  # Heckfluegel
        city.face([at(-0.66, deck + 0.20, -1.62), at(0.66, deck + 0.20, -1.62), at(0.66, deck + 0.24, -1.36), at(-0.66, deck + 0.24, -1.36)], light)
        for q in SIDES:
            city.face([at(q * 0.5, deck - 0.02, -1.55), at(q * 0.5, deck - 0.02, -1.42), at(q * 0.5, deck + 0.21, -1.42), at(q * 0.5, deck + 0.21, -1.55)], COAL)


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


def city_emblem(city, c, u, v, r, kind, tone=GOLD, dark=None):
    """Bildzeichen in der Ebene aus u und v um c: 0 Rad, 1 Stern, 2 Krone, 3 Tropfen, 4 Blitz, 5 Edelstein. Ganz ohne Schrift."""
    c, u, v = Vector(c), Vector(u), Vector(v)
    at = lambda p: c + u * p[0] * r + v * p[1] * r
    if kind == 0:
        n = LOW_POLY(12, 7)
        ring = lambda q, e: (e * math.cos(TAU * q / n), e * math.sin(TAU * q / n))
        for k in range(n):
            city.face([at(ring(k, 1)), at(ring(k + 1, 1)), at(ring(k + 1, 0.70)), at(ring(k, 0.70))], tone)
        for k in range(3):
            e, w = Vector((math.cos(PI * k / 3 + 0.5), math.sin(PI * k / 3 + 0.5))) * 0.72, Vector((-math.sin(PI * k / 3 + 0.5), math.cos(PI * k / 3 + 0.5))) * 0.09
            city.face([at(-e - w), at(e - w), at(e + w), at(w - e)], tone)
    elif kind == 1:
        tip = lambda k, e: (e * math.sin(PI * k / 5), e * math.cos(PI * k / 5))
        for k in range(0, 10, 2):
            city.face([at((0, 0)), at(tip(k - 1, 0.42)), at(tip(k, 1)), at(tip(k + 1, 0.42))], tone)
    elif kind == 2:
        for x in (-0.62, 0, 0.62):
            city.face([at((x - 0.36, -0.30)), at((x + 0.36, -0.30)), at((x * 1.35, 0.72 if x else 0.92))], tone)
        city.face([at((-0.98, -0.72)), at((0.98, -0.72)), at((0.98, -0.38)), at((-0.98, -0.38))], tone)
    elif kind == 3:
        city.face([at((0, 1)), at((0.40, 0.24)), at((0.60, -0.26)), at((0.40, -0.74)), at((0, -0.92)), at((-0.40, -0.74)), at((-0.60, -0.26)), at((-0.40, 0.24))], tone)
    elif kind == 4:
        city.face([at((0.28, 1)), at((-0.56, -0.12)), at((0.10, -0.12))], tone)
        city.face([at((-0.28, -1)), at((0.56, 0.12)), at((-0.10, 0.12))], tone)
    else:
        for quad, k in (([(-0.9, 0.25), (-0.5, 0.75), (-0.3, 0.25)], 0.0), ([(-0.3, 0.25), (-0.5, 0.75), (0.5, 0.75), (0.3, 0.25)], 0.35), ([(0.3, 0.25), (0.5, 0.75), (0.9, 0.25)], 0.0),
                        ([(-0.9, 0.25), (-0.3, 0.25), (0, -0.85)], 0.2), ([(-0.3, 0.25), (0.3, 0.25), (0, -0.85)], 0.0), ([(0.3, 0.25), (0.9, 0.25), (0, -0.85)], 0.35)):
            city.face([at(p) for p in quad], mix(tone, dark or INK, k) if k else tone)


def city_rail(city, a, b, y, step=1.6):
    """Goldgelaender von a nach b (x, z): Handlauf, Knieholm und Pfosten aus schmalen Flaechen."""
    long = math.dist(a, b)
    ux, uz = (b[0] - a[0]) / long, (b[1] - a[1]) / long
    for h0, h1, tone in ((0.62, 0.72, GOLD), (0.30, 0.35, DEEPGOLD)):
        city.face([(a[0], y + h0, a[1]), (b[0], y + h0, b[1]), (b[0], y + h1, b[1]), (a[0], y + h1, a[1])], tone)
    n = max(1, round(long / step))
    for k in range(n + 1):
        x, z = a[0] + (b[0] - a[0]) * k / n, a[1] + (b[1] - a[1]) * k / n
        city.face([(x - ux * 0.035, y, z - uz * 0.035), (x + ux * 0.035, y, z + uz * 0.035), (x + ux * 0.035, y + 0.62, z + uz * 0.035), (x - ux * 0.035, y + 0.62, z - uz * 0.035)], GOLD)


def blade_sign(city, x, z, y0, y1, neon, seed):
    """Leuchtschild quer zur Fassade, liest sich aus der Fahrt: Goldrahmen, Neonkante, Bildzeichen uebereinander."""
    deep, long = 0.16, 0.95
    ring = rect(x, z + long / 2, deep / 2, long / 2)
    city.prism(ring, ring, y0, y1, DEEPGOLD, GOLD, GOLD)
    city.face([(p, y0, q) for p, q in ring], DEEPGOLD)
    n = int((y1 - y0 - 0.15) / 0.95)
    for s in SIDES:
        f, g = x + s * (deep / 2 + 0.030), x + s * (deep / 2 + 0.060)  # Abstaende ab 3 cm, sonst flimmert es aus der Ferne
        city.face([(f, y0 + 0.07, z + 0.07), (f, y0 + 0.07, z + long - 0.07), (f, y1 - 0.07, z + long - 0.07), (f, y1 - 0.07, z + 0.07)], neon)
        city.face([(g, y0 + 0.14, z + 0.14), (g, y0 + 0.14, z + long - 0.14), (g, y1 - 0.14, z + long - 0.14), (g, y1 - 0.14, z + 0.14)], mix(NIGHT, INK, 0.5))
        for k in range(n):
            y = y0 + (y1 - y0) * (k + 0.5) / n
            city_emblem(city, (x + s * (deep / 2 + 0.090), y, z + long / 2), (0, 0, 1), (0, 1, 0), 0.29, (seed + k * 2) % 6, (HOT, PINK, GLOW, AMBER)[(seed + k) % 4])


def city_awning(city, w, z, y, tone, long=1.05, fall=0.42):
    """Gestreifte Markise ueber der Erdgeschossfront, x von -w bis w, mit Volant."""
    n = max(4, round(2 * w / 0.62))
    for k in range(n):
        a, b = -w + 2 * w * k / n, -w + 2 * w * (k + 1) / n
        c = MARBLE if k % 2 else tone
        city.face([(a, y, z), (b, y, z), (b, y - fall, z + long), (a, y - fall, z + long)], c)
        city.face([(a, y - fall, z + long), (b, y - fall, z + long), (b, y - fall - 0.16, z + long), ((a + b) / 2, y - fall - 0.27, z + long), (a, y - fall - 0.16, z + long)], GOLD if k % 2 else c)
    for x in (-w, w):
        city.face([(x, y, z), (x, y - fall, z + long), (x, y - fall, z)], tone)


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
            if not FAR:
                spots = max(2, int(2 * hw / 2.6)) if less == 0 and y < 20 else 1
                for q in range(spots):  # Lichtfelder in der Decke darunter
                    x, r = -hw + 2 * hw * (q + 0.5) / spots, 0.62 if spots > 1 else hw * 0.72
                    city.face([(p, y - 0.37, z) for p, z in turn_ring(rect(x, hd - 1.0, r, 0.13 if spots > 1 else 0.17), a)], HOT)
                if less == 0 and y < 17 and i < floors:
                    kw, kd = w * size(i) - 0.10, d * size(i) - 0.10
                    corner = turn_ring([(-kw, -kd), (-kw, kd), (kw, kd), (kw, -kd)], a)
                    for e, on in enumerate((sides[1] and ramp != -1 or step, sides[0] and not (guest and i == guest), sides[2] and ramp != 1 or step)):
                        if on:
                            city_rail(city, corner[e], corner[e + 1], y + 0.18)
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
        if not FAR and less == 0 and y < 17:
            for q in range(cells):  # leuchtende Wandbilder hinter den Stellplaetzen
                x, z = -cx + 2 * cx * (q + 0.5) / cells, cz + 0.03
                for r, h0, h1, e, c in ((0.40, 1.42, 2.62, 0.0, GOLD), (0.33, 1.49, 2.55, 0.02, (OCEAN, WINE, NIGHT)[(q + i + seed) % 3])):
                    p, m = turn_ring([(x - r, z + e), (x + r, z + e)], a)
                    city.face([(p[0], y + h0, p[1]), (m[0], y + h0, m[1]), (m[0], y + h1, m[1]), (p[0], y + h1, p[1])], c)
                u, m = turn_ring([(1, 0), (x, z + 0.04)], a)
                city_emblem(city, (m[0], y + 2.02, m[1]), (u[0], 0, u[1]), (0, 1, 0), 0.24, (q + i * 2 + seed) % 5 + 1, (HOT, GLOW, AMBER)[(q + i) % 3])
            for q in range(1, cells if not (guest and i == guest) else 1):  # schlanke Saeulen zwischen den Plaetzen
                foot = turn_ring(rect(-hw + 2 * hw * q / cells, hd - 0.32, 0.09, 0.09), a)
                city.prism(foot, foot, y, y + storey_ - 0.35, GOLD, MARBLE)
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
    if not FAR and less == 0 and not guest and sides[3] == 0:
        if not twist_:
            city_awning(city, w - 0.25, d - 0.05, 3.14, (WINE, OCEAN, PLUM, JADE)[seed % 4])
        blade_sign(city, (ramp or 1) * (w - 0.30), d + (0.12 if not twist_ else 0.55), 4.3, 9.2, neon, seed)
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
    rng, n = random.Random(seed), LOW_POLY(16 if less else 20, 8)
    floors = max(3, int((high - 4.0) / storey_))
    ring, core = oval(0, 0, r, r, n, PI / n), oval(0, 0, max(0.9, r - 3.85), max(0.9, r - 3.85), LOW_POLY(12, 5))
    for i in range(floors + 1):
        y = 0.25 + storey_ * i
        hidden = y + storey_ < sight
        if i and not hidden:
            slab(city, ring, y, tone, neon, i == floors)
            for q in range(0 if FAR or less and y > 40 else 5 if less else 9):  # Strahler in der Decke
                a = PI * (q + 0.5) / (5 if less else 9) - PI / 2
                e, u = Vector((math.sin(a), 0, math.cos(a))), Vector((math.cos(a), 0, -math.sin(a)))
                m = e * (r - 0.75) + Vector((0, y - 0.37, 0))
                city.face([m - e * 0.12 - u * 0.36, m - e * 0.12 + u * 0.36, m + e * 0.12 + u * 0.40, m + e * 0.12 - u * 0.40], HOT)
        if i == floors:
            break
        if hidden:
            city.prism(ring, ring, y, y + storey_, mix(tone, INK, 0.5), mix(tone, INK, 0.4))
            continue
        light = (AMBER, mix(AMBER, GLOW, 0.35), mix(AMBER, ROSE, 0.45))[(i + seed) % 3]
        city.prism(core, core, y, y + storey_ - 0.35, mix(light, tone, 0.55), light)
        cells = int(TAU * r / 3.0)
        if not FAR and less == 0:  # Saeulenkranz
            for q in range(cells):
                a = TAU * (q + 0.5) / cells + 0.25 * i
                if all_round or math.cos(a) > -0.2:
                    foot = oval((r - 0.35) * math.sin(a), (r - 0.35) * math.cos(a), 0.10, 0.10, 4, a)
                    city.prism(foot, foot, y, y + storey_ - 0.35, GOLD, MARBLE)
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
    rng, n = random.Random(seed), LOW_POLY(22, 8)
    stem = oval(0, 0, 1.25, 1.25, LOW_POLY(12, 5))
    city.prism(oval(0, 0, 2.4, 2.4, len(stem)), stem, 0.25, 3.0, DEEPGOLD, GOLD)
    city.prism(stem, stem, 3.0, high - 5, OCEAN, SHINE_GLASS)
    levels = 5
    for i in range(levels):
        y, e = 6.0 + (high - 13.0) * i / (levels - 1), r * (1.0, 0.86, 1.0, 0.80, 0.66)[i]
        neon = (GLOW, PINK, HOT)[(i + seed) % 3]
        city.turned((0, y, 0), [(-1.6, 1.2, DEEPGOLD), (-0.5, e * 0.9, mix(AMBER, ROSE, 0.3)), (-0.15, e, neon), (0.12, e, GOLD), (0.12, 1.2, mix(PLUM, INK, 0.2))], n)
        if not FAR:
            for q in range(n):  # Rippen unter dem Teller, Gelaender obenauf
                a, b = TAU * q / n, TAU * (q + 1) / n
                p, u = Vector((math.cos(a), 0, math.sin(a))), Vector((-math.sin(a), 0, math.cos(a))) * 0.07
                lo, hi = p * 1.25 + Vector((0, y - 1.66, 0)), p * e * 0.9 + Vector((0, y - 0.56, 0))
                city.face([lo - u, lo + u, hi + u, hi - u], GOLD)
                if y < 24:
                    city.face([((e - 0.1) * math.cos(t), y + 0.12 + h, (e - 0.1) * math.sin(t)) for t, h in ((a, 0.62), (b, 0.62), (b, 0.72), (a, 0.72))], GOLD)
                    m = p * (e - 0.1) + Vector((0, y + 0.12, 0))
                    city.face([m - u * 0.5, m + u * 0.5, m + u * 0.5 + Vector((0, 0.62, 0)), m - u * 0.5 + Vector((0, 0.62, 0))], GOLD)
        cells = int(TAU * e / 2.9)
        for q in range(cells):
            a = TAU * q / cells + 0.4 * i
            if not all_round and math.cos(a) < (0 if FAR else -0.45):
                continue
            if e > 3.2:
                resident(city, (e - 1.8) * math.sin(a), y + 0.12, (e - 1.8) * math.cos(a), a, rng, 2 if y > 14 else 1)
    city.turned((0, high - 5, 0), [(0, 1.25, GOLD), (0.6, 2.2, HOT), (1.0, 2.2, GOLD), (1.8, 0.8, GOLD), (2.2, 0, GOLD)], n)
    spire(city, 0, high - 3.2, 0, 3.2, 0.3)


def city_bush(city, c, r, seg, rings, seed):
    """Geschnittene Kugel aus Laub: leicht gebuckelt, jedes Feld in eigenem Gruen, oben von der Sonne aufgehellt."""
    c = Vector(c)
    def at(k, j):
        t, f = PI * j / rings, TAU * (k % seg + 0.5 * (j % 2)) / seg
        q = r * (0.93 + 0.12 * noise_at(k % seg + 17 * j, seed) if 0 < j < rings else 0.98)
        return c + Vector((q * math.sin(t) * math.cos(f), -q * math.cos(t), q * math.sin(t) * math.sin(f)))
    for j in range(rings):
        for k in range(seg):
            high = (j + 0.5) / rings
            tone = mix(rgb(28, 92, 74), rgb(112, 186, 96), min(1, 0.12 + 0.62 * high + 0.26 * noise_at(k + 31 * j, seed + 3)))
            a, b, d, e = at(k, j), at(k + 1, j), at(k + 1, j + 1), at(k, j + 1)
            city.face([a, d, e] if j == 0 else [a, b, d] if j == rings - 1 else [a, b, d, e], tone)


def city_palm(city, x, y, z, seed, less=False):
    """Palme im Marmorkuebel, 5.6 m hoch, geschwungener Ringstamm mit Goldmanschette und gefaltete Wedel. less: gleicher Umriss, weniger Flaechen."""
    city.turned((x, y, z), [(0, 0.50, GOLD), (0.08, 0.50, MARBLE), (0.52, 0.66, MARBLE), (0.56, 0.70, GOLD), (0.64, 0.70, GOLD), (0.58, 0.56, LEATHER), (0.62, 0.0, LEATHER)], 7 if less else 10)
    lean, way = 0.42, TAU * noise_at(seed, 5)
    spot = lambda t: Vector((x + lean * t * t * math.cos(way) * 0.5, y + 0.55 + 3.5 * t, z + lean * t * t * math.sin(way)))
    n, around = (4, 4) if less else (7, 6)
    for k in range(n):
        p, q = spot(k / n), spot((k + 1) / n)
        r0, r1 = 0.125 - 0.045 * k / n, 0.165 - 0.05 * k / n
        for i in range(around):
            e = lambda j, r: Vector((r * math.cos(TAU * j / around), 0, r * math.sin(TAU * j / around)))
            city.face([p + e(i, r0), p + e(i + 1, r0), q + e(i + 1, r1), q + e(i, r1)], [rgb(122, 86, 62), rgb(122, 86, 62), rgb(178, 134, 92), rgb(178, 134, 92)])
    top = spot(1)
    city.turned(tuple(top - Vector((0, 0.10, 0))), [(-0.10, 0.10, GOLD), (0, 0.19, GOLD), (0.12, 0.15, GOLD), (0.22, 0, GOLD)], 7)
    count, cuts = (9, 3) if less else (11, 5)
    for k in range(count):
        a = TAU * k / count + 0.4 * noise_at(k, seed)
        e, w = Vector((math.cos(a), 0, math.sin(a))), Vector((-math.sin(a), 0, math.cos(a)))
        long, rise = 1.75 + 0.35 * noise_at(k, seed + 2), (0.55, 0.95, 0.20)[k % 3]
        line = [top + e * long * t + Vector((0, rise * math.sin(PI * 0.62 * t) * 1.2 - 1.15 * t ** 2.3, 0)) for t in (i / cuts for i in range(cuts + 1))]
        wide = (0.05, 0.30, 0.22, 0.0) if less else (0.05, 0.24, 0.30, 0.25, 0.15, 0.0)
        for i in range(cuts):
            p, q = line[i], line[i + 1]
            c0, c1 = mix(rgb(30, 104, 78), rgb(136, 196, 96), i / cuts), mix(rgb(30, 104, 78), rgb(136, 196, 96), (i + 1) / cuts)
            for g in SIDES:
                drop = lambda j: w * g * wide[j] - Vector((0, wide[j] * 0.55, 0))
                city.face([p, q, q + drop(i + 1), p + drop(i)] if i + 1 < cuts else [p, q, p + drop(i)], [c0, c1, c1, c0] if i + 1 < cuts else [c0, c1, c0])
    for k in range(0 if less else 4):  # goldene Kokosnuesse
        a = TAU * k / 4 + 0.3
        city.ball(tuple(top + Vector((0.17 * math.cos(a), -0.06, 0.17 * math.sin(a)))), 0.095, (GOLD, HOT)[k % 2], 6, 4)


def city_topiary(city, x, y, z, seed, less=False):
    """Buchs in drei Kugeln auf goldenem Stab, 3 m hoch."""
    city.turned((x, y, z), [(0, 0.46, GOLD), (0.08, 0.48, WINE), (0.46, 0.62, WINE), (0.50, 0.66, GOLD), (0.58, 0.66, GOLD), (0.52, 0.52, LEATHER), (0.56, 0, LEATHER)], 10)
    city.turned((x, y + 0.5, z), [(0, 0.06, GOLD), (2.3, 0.05, GOLD)], 5)
    for h, r, n, m in ((1.22, 0.72, 8, 5), (2.18, 0.52, 7, 5), (2.88, 0.33, 6, 4)) if less else ((1.22, 0.72, 11, 7), (2.18, 0.52, 10, 6), (2.88, 0.33, 8, 5)):
        city_bush(city, (x, y + h, z), r, n, m, seed + int(h * 7))
    city.turned((x, y + 3.18, z), [(0, 0.05, GOLD), (0.06, 0.10, HOT), (0.14, 0.10, HOT), (0.30, 0, GOLD)], 6)


def city_lamp(city, x, y, z, side, flag, less=False):
    """Laterne: gestufter Marmorfuss, Ringe am Mast, zwei geschwungene Arme laengs der Allee, drei gefasste Leuchten."""
    city.turned((x, y, z), [(0, 0.36, MARBLE), (0.20, 0.34, MARBLE), (0.26, 0.26, GOLD), (0.34, 0.24, GOLD), (0.46, 0.13, DEEPGOLD), (0.92, 0.10, GOLD), (0.96, 0.15, GOLD), (1.04, 0.15, GOLD), (1.08, 0.085, BRASS),
                          (3.55, 0.060, BRASS), (3.58, 0.12, GOLD), (3.70, 0.12, GOLD), (3.74, 0.06, GOLD), (4.42, 0.05, GOLD)], 6 if less else 8)
    def lantern(cx, cy, cz, k):
        city.turned((cx, cy, cz), [(-0.08, 0, GOLD), (0, 0.13 * k, GOLD), (0.05, 0.17 * k, HOT), (0.42 * k + 0.05, 0.25 * k, HOT), (0.44 * k + 0.05, 0.31 * k, GOLD), (0.62 * k + 0.05, 0.12 * k, DEEPGOLD), (0.86 * k + 0.05, 0, GOLD)], 6)
        for q in range(0 if less else 6):  # Stege vor dem Glas
            a = TAU * q / 6
            e, u = Vector((math.cos(a), 0, math.sin(a))), Vector((-math.sin(a), 0, math.cos(a))) * 0.018
            p, r = Vector((cx, cy + 0.04, cz)) + e * 0.18 * k, Vector((cx, cy + 0.42 * k + 0.05, cz)) + e * 0.262 * k
            city.face([p - u, p + u, r + u, r - u], DEEPGOLD)
    lantern(x, y + 4.42, z, 1.0)
    for g in SIDES:
        line = [Vector((x, y + 3.62, z)), Vector((x, y + 3.42, z + g * 0.28)), Vector((x, y + 3.50, z + g * 0.58)), Vector((x, y + 3.78, z + g * 0.74))]
        city.tube(line, [0.045, 0.040, 0.036, 0.032], GOLD, 4 if less else 5)
        lantern(x, y + 3.82, z + g * 0.74, 0.80)
    if flag is None:
        return
    # Banner nach aussen, ohne Schrift
    tone = (WINE, NIGHT, JADE)[flag % 3]
    x0, x1 = x + side * 0.10, x + side * 0.82
    city.tube([(x, y + 3.28, z), (x + side * 0.88, y + 3.28, z)], 0.025, GOLD, 4)
    for g in SIDES:
        f = z + g * 0.012  # Kante und Zeichen 3 cm davor, sonst flimmert es aus der Ferne
        city.face([(x0, y + 3.25, f), (x1, y + 3.25, f), (x1, y + 1.95, f), ((x0 + x1) / 2, y + 1.66, f), (x0, y + 1.95, f)], tone)
        city.face([(x0, y + 3.25, f + g * 0.030), (x1, y + 3.25, f + g * 0.030), (x1, y + 3.14, f + g * 0.030), (x0, y + 3.14, f + g * 0.030)], GOLD)
        city_emblem(city, ((x0 + x1) / 2, y + 2.62, f + g * 0.030), (1, 0, 0), (0, 1, 0), 0.25, flag % 6, GOLD)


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
        if not FAR:
            for z0, z1, y0, y1 in ((-2.32, -2.2, 3.68, 5.07), (0.8, 0.92, 3.68, 5.07), (-0.76, -0.64, 3.8, 4.95), (-2.2, 0.8, 3.68, 3.8), (-2.2, 0.8, 4.95, 5.07)):
                city.face([(x + s * 0.03, y0, z0), (x + s * 0.03, y0, z1), (x + s * 0.03, y1, z1), (x + s * 0.03, y1, z0)], trim)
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
    # Schmuck: Wandpfeiler mit Kapitell, Laternen am Tor, Attika mit Kugeln, Buchs in Goldkuebeln
    for x in (-4.55, -0.95, 2.65):
        city.block((x, 1.55, 3.16), (0.34, 2.62, 0.14), MARBLE)
        city.block((x, 2.78, 3.18), (0.48, 0.18, 0.20), trim)
        city.block((x, 0.36, 3.18), (0.46, 0.24, 0.20), trim)
        city.turned((x, 1.96, 3.36), [(0, 0.03, trim), (0.05, 0.10, HOT), (0.24, 0.13, HOT), (0.27, 0.16, trim), (0.36, 0, trim)], 7)
    city_awning(city, 1.55, 2.62, 3.0, mix(tone, INK, 0.15), 0.75, 0.26)
    for k in range(9):  # Zahnschnitt unter dem Dach
        city.block((-4.1 + 0.62 * k, 5.38, 3.02 if k > 1 else 2.6), (0.24, 0.14, 0.10), trim, floor=True)
    for x, z in ((-4.75, -2.9), (1.45, -2.9), (1.45, 2.9)):
        city.ball((x, 5.98, z), 0.20, trim, 8, 6)
    for x, z in ((-4.62, 4.25), (0.85, 4.25)):
        city.turned((x, 0.0, z), [(0, 0.24, trim), (0.10, 0.26, trim), (0.42, 0.34, MARBLE), (0.46, 0.34, trim), (0.44, 0.10, LEATHER)], 9)
        city_bush(city, (x, 0.86, z), 0.44, 9, 6, seed)
        city_bush(city, (x, 1.42, z), 0.28, 8, 5, seed + 1)
    # Dachgarten: Whirlpool aus Glanzlack und Liegedeck
    city.turned((-1.5, 5.75, -0.6), [(0, 1.15, MARBLE), (0.34, 1.15, trim), (0.38, 1.0, trim), (0.28, 0.96, GLOW), (0.28, 0, (0.56, 0.90, 0.96))], 14)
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
        rim = [(16.2 + 3.0 * k, 7.0 - 1.4 * k) for k in range(5)] + [(60.0, 1.4)]
        for (x0, h0), (x1, h1) in zip(rim, rim[1:]):
            for z in (1.4, 2.0):
                city.face([(s * x0, 0, z), (s * x1, 0, z), (s * x1, h1 + 0.2, z), (s * x0, h0 + 0.2, z)], MARBLE)
                e = z - 0.1 if z < 2 else z + 0.1
                city.face([(s * x0, h0, e), (s * x1, h1, e), (s * x1, h1 + 0.4, e), (s * x0, h0 + 0.4, e)], GOLD)
            city.face([(s * x0, h0 + 0.4, 1.3), (s * x1, h1 + 0.4, 1.3), (s * x1, h1 + 0.4, 2.1), (s * x0, h0 + 0.4, 2.1)], GOLD)
        city.face([(s * 60, 0, 1.3), (s * 60, 0, 2.1), (s * 60, 1.8, 2.1), (s * 60, 1.8, 1.3)], GOLD)  # Stirnseite
    # Relief: Baender, Schlussstein mit Krone, Lichtfugen im Bogen, Laternen neben der Durchfahrt
    for z, g in ((z0, -1), (z1, 1)):
        for y0, y1, e, tone in ((top - 0.75, top, 0.30, GOLD), (top - 1.05, top - 0.93, 0.14, HOT)):
            city.block((0, (y0 + y1) / 2, z + g * e / 2), (2 * half - 0.05, y1 - y0, e), tone, floor=True)
        for x in (-5.4, -3.2, 3.2, 5.4):
            city_emblem(city, (x, 14.0 if abs(x) < 4 else 13.6, z + g * 0.05), (1, 0, 0), (0, 1, 0), 0.62, 1 if abs(x) < 4 else 5, GOLD)
        city.lathe((0, 13.75, z), (0, 0, g), [(0, 1.45, GOLD), (0.34, 1.40, GOLD), (0.38, 1.22, WINE), (0.38, 0, WINE)], 24)
        city_emblem(city, (0, 13.75, z + g * 0.42), (1, 0, 0), (0, 1, 0), 0.86, 2, HOT)
        for s in SIDES:
            for x, w in ((10.605, 2.6), (14.6, 1.6)):
                f = (0.6 if g < 0 else 4.4) if w > 2 else (0.9 if g < 0 else 4.1)
                city.block((s * x, 0.5, f + g * 0.12), (w * 2 + 0.3, 1.0, 0.24), MARBLE, GOLD)
                city.block((s * x, 1.2, f + g * 0.07), (w * 2 + 0.16, 0.14, 0.14), GOLD, floor=True)
            city.tube([(s * 9.35, 5.2, z + g * 0.05), (s * 9.35, 5.0, z + g * 0.62), (s * 9.35, 5.35, z + g * 0.80)], 0.06, GOLD, 6)
            city.turned((s * 9.35, 5.35, z + g * 0.80), [(0, 0.10, GOLD), (0.06, 0.22, HOT), (0.72, 0.32, HOT), (0.76, 0.40, GOLD), (1.0, 0.16, DEEPGOLD), (1.32, 0, GOLD)], 8)
    for s in SIDES:
        for x, w, high in ((10.605, 2.6, 18.0), (14.6, 1.6, 13.0)):  # Eckperlen auf den Gesimsen
            for q in (-1, 1):
                for z in (0.6, 4.4):
                    city.ball((s * x + q * (w + 0.15), high + 0.84, z), 0.26, GOLD, 8, 6)
    # Sonnenfaecher ueber dem Scheitel
    rays = LOW_POLY(13, 7)
    for k in range(rays):
        a, b = PI * k / rays, PI * (k + 1) / rays
        r = 5.6 if k % 2 == 0 else 4.6
        at = lambda ang, q: (q * math.cos(ang), top + 0.02 + q * math.sin(ang), 2.0)
        city.face([at(a, 1.7), at(b, 1.7), at(b, r), at(a, r)], GOLD if k % 2 == 0 else HOT)
    city.turned((0, top, 2.0), [(0, 1.75, DEEPGOLD), (0.5, 1.7, GOLD), (1.2, 1.25, GOLD), (1.75, 0, GOLD)], LOW_POLY(12, 6))


CARPET_ = rgb(188, 24, 44)


def palace(city):
    """Kuppelpalast, Blickpunkt durch das Tor. Gebaut um den Ursprung, dann vergroessert: |x| <= 16.5, z -12 bis 10.5."""
    global REAR
    first, x, z, rng = len(city.faces), 0, 0, random.Random(77)
    for k in range(LOW_POLY(3, 1)):
        city.block((x, 0.3 + 0.5 * k, z - 0.5), (22 - 1.4 * k, 0.6, 15 - 1.4 * k), MARBLE)
    ring = rect(x, z + 0.5, 9, 5.6)
    city.prism(ring, ring, 1.5, 12, mix(MARBLE, PLUM, 0.35), MARBLE, MARBLE)
    windows(city, [(-8.4, 2.4, z - 5.1), (8.4, 2.4, z - 5.1), (8.4, 11, z - 5.1), (-8.4, 11, z - 5.1)], (x, z), 1.9, 2.8, rng, 0.95)
    band(city, ring, 11.6, 0.9, 0.6, GOLD)
    for k in range(8):  # Saeulen mit Basis und Kapitell, die Mitte bleibt frei fuer das Portal
        px = -8.4 + 16.8 * k / 7
        city.turned((px, 1.5, z - 6.0), [(0, 0.62, GOLD), (0.22, 0.60, GOLD), (0.34, 0.44, MARBLE), (9.3, 0.35, MARBLE), (9.36, 0.48, GOLD), (9.55, 0.44, GOLD), (9.95, 0.66, GOLD), (10.15, 0.66, GOLD)], 12)
    for k in range(6):  # Simse unter den Fensterreihen
        px = -7.0 + 2.8 * k
        for y in (4.95, 7.85):
            city.block((px, y, z - 5.18), (2.1, 0.14, 0.22), GOLD, floor=True)
    # Portal: Goldtor im Bogen mit Vordach, Giebel mit Rad, Fahnen
    arch = [(1.15, 1.5)] + [(1.15 * math.cos(PI * k / 10), 4.6 + 1.15 * math.sin(PI * k / 10)) for k in range(11)] + [(-1.15, 1.5)]
    for grow_, e, tone in ((1.22, 5.20, GOLD), (1.0, 5.24, HOT), (0.86, 5.28, WINE)):
        city.face([(px * grow_, 1.5 + (y - 1.5) * grow_, z - e) for px, y in arch], tone)
    city.face([(-0.05, 1.5, z - 5.32), (0.05, 1.5, z - 5.32), (0.05, 5.4, z - 5.32), (-0.05, 5.4, z - 5.32)], GOLD)
    for s in SIDES:
        city.block((s * 0.42, 3.1, z - 5.36), (0.10, 1.0, 0.10), HOT)
        for y in (2.2, 4.2):
            city.lathe((s * 0.55, y, z - 5.30), (0, 0, -1), [(0, 0.24, GOLD), (0.06, 0.20, GOLD), (0.06, 0, DEEPGOLD)], 8)
    city.prism(rect(x, z - 5.9, 5.2, 0.9), rect(x, z - 5.9, 5.2, 0.9), 12.5, 12.9, GOLD, GOLD)
    for zz, tone in ((z - 6.75, MARBLE), (z - 5.05, MARBLE)):
        city.face([(-5.0, 12.9, zz), (5.0, 12.9, zz), (0, 15.6, zz)], tone)
    for s in SIDES:
        city.face([(s * 5.2, 12.85, z - 6.9), (0, 15.85, z - 6.9), (0, 15.85, z - 4.9), (s * 5.2, 12.85, z - 4.9)], GOLD)
        city.face([(s * 5.2, 12.85, z - 6.9), (0, 15.85, z - 6.9), (0, 15.5, z - 6.9), (s * 4.6, 12.85, z - 6.9)], GOLD)
    city_emblem(city, (0, 13.95, z - 6.82), (1, 0, 0), (0, 1, 0), 0.82, 0, GOLD)
    for s in SIDES:  # Balustrade und Fahnen auf den Ecken
        for k in range(7):
            city.turned((s * (5.9 + 0.55 * k), 12.45, z - 5.55), [(0, 0.10, MARBLE), (0.25, 0.16, MARBLE), (0.55, 0.08, MARBLE)], 6)
        city.block((s * 7.5, 13.08, z - 5.55), (3.9, 0.14, 0.34), GOLD, floor=True)
        city.tube([(s * 9.2, 12.4, z - 5.6), (s * 9.2, 16.2, z - 5.6)], 0.05, GOLD, 5)
        for q in range(4):
            f = lambda j: (s * (9.2 + 0.45 * j), 0.13 * math.sin(1.7 * j), z - 5.6 + 0.16 * math.sin(1.5 * j))
            (xa, ya, za), (xb, yb, zb) = f(q), f(q + 1)
            city.face([(xa, 14.9 + ya, za), (xb, 14.9 + yb, zb), (xb, 16.1 + yb, zb), (xa, 16.1 + ya, za)], (CARPET_, GOLD, CARPET_, GOLD)[q])
    drum_ = oval(x, z, 6.2, 5.4, LOW_POLY(16, 8))
    storey(city, drum_, drum_, 12.4, 19, WINE, rng, 1.7, 3.0, top=False)
    band(city, drum_, 18.6, 0.8, 0.5, GOLD)
    city.turned((x, 19.4, z), [(0, 5.6, MARBLE), (0.6, 6.1, GLOW), (1.0, 6.1, GOLD)], LOW_POLY(18, 8))
    for k in range(16):  # Pilaster am Tambour
        a = TAU * (k + 0.5) / 16
        city.turned((x + 6.45 * math.cos(a), 12.4, z + 5.65 * math.sin(a)), [(0, 0.34, GOLD), (0.4, 0.30, MARBLE), (5.6, 0.26, MARBLE), (6.0, 0.42, GOLD), (6.2, 0.42, GOLD)], 6)
    dome(city, x, 20.4, z, 5.9, 8.2, 32, rows=10)
    for k in range(8):  # Gauben in der Kuppel
        a = TAU * (k + 0.5) / 8
        e = Vector((math.cos(a), 0, math.sin(a)))
        city.lathe(Vector((x, 22.6, z)) + e * 5.1, e + Vector((0, 0.25, 0)), [(0, 0.75, GOLD), (0.75, 0.72, GOLD), (0.80, 0.56, MARBLE), (0.72, 0.50, HOT), (0.72, 0, HOT)], 10)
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
            p.x, p.y, p.z = p.x * 1.5, p.y * 1.5, p.z * 1.5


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


def checker(city, s, a, b, z0, z1, cols, rows, trim):
    """Schachbrett aus polierten Platten zwischen x = a und b, jede mit eigenem Glanzverlauf. trim faerbt den Rand."""
    for m in range(cols):
        for q in range(rows):
            c, d, e, f = z0 + (z1 - z0) * q / rows, z0 + (z1 - z0) * (q + 1) / rows, a + (b - a) * m / cols, a + (b - a) * (m + 1) / cols
            tone = mix(PLAZA, trim, 0.34) if m in (0, cols - 1) or q in (0, rows - 1) else mix(PLAZA, MARBLE, 0.54 if (m + q) % 2 else 0.24)
            light = mix(tone, WHITE, 0.30)
            city.face([(s * e, 0, c), (s * f, 0, c), (s * f, 0, d), (s * e, 0, d)], [light, tone, light, mix(tone, PLUM, 0.12)])


def ground(city):
    """Allee, polierte Plaza und Hofgelaende auf y = 0 im Anschluss an hwRoad."""
    edge, tile, gold = CORRIDOR, LANE_END / 10, 0.3
    # Traegerplatte knapp darunter, damit an den Naehten der Felder nichts durchblitzt
    city.face([(-edge, -0.03, 0), (edge, -0.03, 0), (edge, -0.03, CITY_END), (-edge, -0.03, CITY_END)], PLAZA)
    city.face([(-edge, -1.2, 0), (edge, -1.2, 0), (edge, 0, 0), (-edge, 0, 0)], mix(MARBLE, PLUM, 0.4))
    city.face([(-edge, -1.2, CITY_END), (edge, -1.2, CITY_END), (edge, 0, CITY_END), (-edge, 0, CITY_END)], mix(MARBLE, PLUM, 0.4))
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
        rows = [6, edge] if FAR else [6, 6.3, 14.6, 14.75, 23.05, 23.2, 31.4, 32, 43.4, edge]
        for i, (a, b) in enumerate(zip(rows, rows[1:])):
            if not FAR and i % 2 == 0:
                city.face([(s * a, 0, 0), (s * b, 0, 0), (s * b, 0, LANE_END), (s * a, 0, LANE_END)], GOLD if i == 0 else DEEPGOLD)
                continue
            for j in range(10):
                z0, z1 = tile * j, tile * (j + 1) - gold
                if FAR:
                    tone = mix(PLAZA, (MARBLE, ROSE, HONEY)[j % 3], 0.40 if j % 3 == 0 else 0.22)
                    light = mix(tone, MARBLE, 0.55)
                    city.face([(s * a, 0, z0), (s * b, 0, z0), (s * b, 0, z1), (s * a, 0, z1)], [light, tone, light, mix(tone, PLUM, 0.10)])
                else:
                    checker(city, s, a, b, z0, z1, 4 if i < 7 else 6, 8, (MARBLE, ROSE, HONEY)[(i // 2 + j) % 3])
                city.face([(s * a, 0, z1), (s * b, 0, z1), (s * b, 0, z1 + gold), (s * a, 0, z1 + gold)], DEEPGOLD)
        # Neben dem Hof bis CITY_END im gleichen Muster
        rows, tile_ = [COURT, edge] if FAR else [COURT, 24.35, 24.5, 31.4, 32, 43.4, edge], (CITY_END - LANE_END) / 5
        for i, (a, b) in enumerate(zip(rows, rows[1:])):
            if i % 2:
                city.face([(s * a, 0, LANE_END), (s * b, 0, LANE_END), (s * b, 0, CITY_END), (s * a, 0, CITY_END)], DEEPGOLD)
                continue
            for j in range(5):
                z0, z1, trim = LANE_END + tile_ * j, LANE_END + tile_ * (j + 1) - gold, (MARBLE, ROSE, HONEY)[(i // 2 + j) % 3]
                if FAR:
                    tone = mix(PLAZA, trim, 0.35)
                    city.face([(s * a, 0, z0), (s * b, 0, z0), (s * b, 0, z1), (s * a, 0, z1)], [mix(tone, MARBLE, 0.4), tone, mix(tone, MARBLE, 0.4), tone])
                else:
                    checker(city, s, a, b, z0, z1, 4 if i < 4 else 6, 7, trim)
                city.face([(s * a, 0, z1), (s * b, 0, z1), (s * b, 0, z1 + gold), (s * a, 0, z1 + gold)], DEEPGOLD)
    # Hofgelaende: schlichte Marmorplatten, darauf entsteht spaeter der Praesidentenhof
    wide, deep = (1, 2) if FAR else (6, 12)
    for m in range(wide):
        for q in range(deep):
            x0, x1 = -COURT + 2 * COURT * m / wide, -COURT + 2 * COURT * (m + 1) / wide
            z0, z1 = LANE_END + (CITY_END - LANE_END) * q / deep, LANE_END + (CITY_END - LANE_END) * (q + 1) / deep
            tone = mix(MARBLE, PLAZA, 0.18 if (m + q) % 2 else 0.42)
            city.face([(x0, 0, z0), (x1, 0, z0), (x1, 0, z1), (x0, 0, z1)], [mix(tone, WHITE, 0.25), tone, mix(tone, WHITE, 0.25), tone])
    if not FAR:
        street_marks(city)


def row_base(city, s, part):
    """Sockel einer Haeuserzeile: erhoehter Boden mit Goldkante, Lichtbaendern, Gehweg, Gasse, Laternen und Baeumen.

    Zwischen GAP liegt der Boden auf y = 0, links bis zur Aussenkante, rechts nur bis NICHE."""
    edge, first, shade, wall = CORRIDOR, part == "A", mix(PLAZA, PLUM, 0.25), mix(MARBLE, PLUM, 0.4)
    polish = mix(ASPHALT, WINE, 0.22)
    lo, hi = (0.0, GAP[0]) if first else (GAP[1], CITY_END)  # erhoeht
    low, top = (0.0, HALF) if first else (HALF, CITY_END)  # ganzer Abschnitt
    end, back = (0.0, GAP[0]) if first else (CITY_END, GAP[1])  # Stirnseite der Stadt, Kante zur Luecke
    deep = OUTER if s < 0 else NICHE  # so weit reicht die Luecke
    flat_ = lambda x0, x1, y, z0, z1, tone: city.face([(s * x0, y, z0), (s * x1, y, z0), (s * x1, y, z1), (s * x0, y, z1)], tone)
    def wall_(xa, za, xb, zb, y0, y1, tone):
        city.face([(s * xa, y0, za), (s * xb, y0, zb), (s * xb, y1, zb), (s * xa, y1, za)], tone)
    flat_(edge, deep, 0.25, lo, hi, shade)
    if s > 0:
        flat_(deep, OUTER, 0.25, low, top, shade)
    wall_(edge, lo, edge, hi, 0, 0.25, GOLD)
    wall_(edge, end, OUTER, end, -1.2, 0.25, wall)
    if s > 0:
        wall_(OUTER, low, OUTER, top, -1.2, 0.25, wall)
    else:
        wall_(OUTER, lo, OUTER, hi, -1.2, 0.25, wall)
        wall_(OUTER, GAP[0] if first else HALF, OUTER, HALF if first else GAP[1], -1.2, 0, wall)
    # Lichtbaender an der Stadtkante und entlang der Allee
    flat_(edge, OUTER, 0.28, *((0.15, 0.6) if first else (CITY_END - 0.6, CITY_END - 0.15)), GLOW)
    flat_(edge + 0.12, edge + 0.34, 0.28, max(6.0, lo + 0.34), hi - (0.34 if first else 0.6), HOT)
    # Luecke: Plazaboden auf y = 0, ringsum Goldkante und Lichtband
    g, q0, q1 = -1 if first else 1, *((GAP[0], HALF) if first else (HALF, GAP[1]))
    flat_(edge, deep, -0.03, q0, q1, PLAZA)
    if FAR:
        flat_(edge, deep, 0, q0, q1, mix(PLAZA, MARBLE, 0.35))
    else:
        inner = (q0 + 0.3, q1) if first else (q0, q1 - 0.3)
        flat_(edge, deep, 0, *((q0, inner[0]) if first else (inner[1], q1)), DEEPGOLD)
        cols = round((deep - edge) / 1.9)
        for m in range(cols):
            x0, x1 = edge + (deep - edge) * m / cols, edge + (deep - edge) * (m + 1) / cols
            for q in range(4):
                z0, z1 = inner[0] + (inner[1] - inner[0]) * q / 4, inner[0] + (inner[1] - inner[0]) * (q + 1) / 4
                tone = mix(PLAZA, MARBLE, 0.54 if (m + q) % 2 else 0.24)
                city.face([(s * x0, 0, z0), (s * x1, 0, z0), (s * x1, 0, z1), (s * x0, 0, z1)], [mix(tone, WHITE, 0.30), tone, mix(tone, WHITE, 0.30), mix(tone, PLUM, 0.12)])
    wall_(edge, back, deep, back, 0, 0.25, GOLD)
    flat_(edge + 0.12, deep, 0.28, *sorted((back + g * 0.12, back + g * 0.34)), HOT)
    if s > 0:
        wall_(deep, q0, deep, q1, 0, 0.25, GOLD)
        flat_(deep + 0.12, deep + 0.34, 0.28, q0, q1, HOT)
    # Laternen bei 9 + 10 k, Baeume dazwischen, beide nicht in der Luecke
    stands = lambda z: low <= z < top and not GAP[0] <= z <= GAP[1]
    for k in range(24):
        z, x = 9 + 10 * k, s * (edge + 0.9)
        if stands(z):
            if FAR:  # wenige Flaechen, damit sie beim Naeherkommen nicht aus dem Nichts erscheinen
                city.turned((x, 0.25, z), [(0, 0.16, BRASS), (4.3, 0.08, BRASS)], 3)
                city.turned((x, 4.45, z), [(0, 0.12, HOT), (0.45, 0.26, HOT), (0.9, 0, GOLD)], 4)
                for g in SIDES:
                    city.turned((x, 3.85, z + g * 0.74), [(0, 0.1, HOT), (0.35, 0.20, HOT), (0.7, 0, GOLD)], 3)
            else:
                city_lamp(city, x, 0.25, z, s, k // 2 + (s > 0) * 2 if k % 2 == 0 else None, z > LANE_END)
        z, x = z + 5, s * (edge + 1.3)
        if not stands(z) or s > 0 and abs(z - 124.6) < 2.6:  # dort steht der Fahrzeugaufzug vor dem Turm (GUEST)
            continue
        if not FAR:
            (city_topiary if k % 2 else city_palm)(city, x, 0.25, z, k + 40 * (s > 0), z > LANE_END)  # neben dem Hof einfacher gebaut
            continue
        city.turned((x, 0.25, z), [(0, 0.5, MARBLE), (0.6, 0.66, GOLD)], 4)
        if k % 2:
            city.turned((x, 0.9, z), [(0, 0.4, rgb(40, 118, 88)), (0.7, 0.72, rgb(60, 148, 94)), (1.4, 0.45, rgb(60, 148, 94)), (2.4, 0.2, rgb(84, 172, 104)), (2.7, 0, GOLD)], 5)
        else:
            city.turned((x, 0.8, z), [(0, 0.12, LEATHER), (3.5, 0.10, LEATHER)], 3)
            for q in range(5):
                a = TAU * q / 5
                e, w = Vector((math.cos(a), 0, math.sin(a))), Vector((-math.sin(a), 0, math.cos(a))) * 0.3
                t = Vector((x, 4.3, z))
                city.face([t, t + e * 1.0 + w + Vector((0, 0.3, 0)), t + e * 1.9 - Vector((0, 0.5, 0)), t + e * 1.0 - w + Vector((0, 0.3, 0))], rgb(70, 150, 92))
    if FAR:
        return
    # Gehweg: zwei Reihen Platten, Bordkante, dahinter eine Gasse zwischen den Hausreihen
    for k in range(116):
        z0, z1 = max(lo + (0.34 if not first else 0), 0.7 + 2.1 * k), min(hi - (0.34 if first else 0.6), 0.7 + 2.1 * (k + 1))
        if z1 - z0 < 0.05:
            continue
        for m in range(2):
            tone = mix(PLAZA, MARBLE if (k + m) % 2 else PLUM, 0.42 if (k + m) % 2 else 0.14)
            x0, x1 = edge + 0.36 + 1.72 * m, edge + 0.36 + 1.72 * (m + 1)
            city.face([(s * x0, 0.262, z0), (s * x1, 0.262, z0), (s * x1, 0.262, z1), (s * x0, 0.262, z1)], [mix(tone, WHITE, 0.2), tone, mix(tone, WHITE, 0.2), tone])
    z0, z1 = (max(2.4, lo), hi) if s < 0 else (max(2.4, low), top)  # rechts laeuft die Gasse hinter der Nische durch
    flat_(edge + 15.4, edge + 19.4, 0.262, z0, z1 - (0 if first else 0.6), polish)
    for k in range(40):
        c, d = max(z0, 3 + 6 * k), min(z1 - 0.7, 6 + 6 * k)
        if d - c > 0.3:
            flat_(edge + 17.2, edge + 17.4, 0.270, c, d, PAINT)


def street_marks(city):
    """Markierungen und Einlagen knapp ueber dem Belag (6 mm): Zebrastreifen, Haltelinien, Pfeile, Schachtdeckel, Goldrosetten.

    skidMark und brakeMark liegen darueber (12 mm und mehr)."""
    y = 0.006
    flat_ = lambda x0, x1, z0, z1, tone: city.face([(x0, y, z0), (x1, y, z0), (x1, y, z1), (x0, y, z1)], tone)
    for z in (23.5, 70, 116, 160):
        for k in range(11):
            x = -5 + k
            flat_(x - 0.27, x + 0.27, z - 1.5, z + 1.5, PAINT)
        for g in SIDES:  # Haltelinie vor dem Streifen, Goldknoepfe an den Raendern
            flat_(*sorted((g * 0.35, g * 5.5)), z - g * 2.35, z - g * 2.05, PAINT)
            for k in range(6):
                flat_(*sorted((g * 5.78, g * 5.94)), z - 1.45 + 0.52 * k, z - 1.25 + 0.52 * k, HOT)
    for z in (33, 88, 142):  # Pfeile, rechts hinein und links hinaus
        for x, way in ((1.5, 1), (4.3, 1), (-1.5, -1), (-4.3, -1)):
            flat_(x - 0.08, x + 0.08, *sorted((z - way * 1.4, z + way * 0.2)), PAINT)
            city.face([(x - 0.34, y, z + way * 0.2), (x + 0.34, y, z + way * 0.2), (x, y, z + way * 1.3)], PAINT)
    for x, z in ((2.2, 14), (-3.6, 47), (4.4, 63), (-1.6, 104), (3.4, 129), (-4.2, 153)):  # Schachtdeckel mit Rad
        n = 14
        ring = lambda r: [(x + r * math.cos(TAU * k / n), y, z + r * math.sin(TAU * k / n)) for k in range(n)]
        city.face(ring(0.44), mix(STEEL, COAL, 0.35))
        y += 0.001
        for k in range(n):
            a, b = ring(0.44), ring(0.36)
            city.face([a[k], a[(k + 1) % n], b[(k + 1) % n], b[k]], BRASS)
        city_emblem(city, (x, y, z), (1, 0, 0), (0, 0, 1), 0.26, 0, BRASS)
        y -= 0.001
    for g in SIDES:
        for k in range(16):  # Gullys an der Bordkante
            z = 7 + 10 * k
            flat_(*sorted((g * 5.76, g * 5.96)), z - 0.35, z + 0.35, COAL)
        for z in (24.5, 58 if g > 0 else 112, 138 if g > 0 else 93.5):  # Rosetten in der Plaza
            x, n = g * 10.4, 16
            for k in range(n):
                p = lambda j, r: (x + r * math.cos(TAU * j / n), y, z + r * math.sin(TAU * j / n))
                city.face([p(k, 1.7), p(k + 1, 1.7), p(k + 1, 1.5), p(k, 1.5)], GOLD)
                city.face([p(k, 1.42), p(k + 1, 1.42), (x, y, z)], WINE if k % 2 else mix(ROSE, PLAZA, 0.35))
            y += 0.003
            city.face([(x + 0.62 * math.cos(TAU * k / 14), y, z + 0.62 * math.sin(TAU * k / 14)) for k in range(14)], NIGHT)
            y += 0.002
            city_emblem(city, (x, y, z), (g, 0, 0), (0, 0, g), 0.44, 2, GOLD)
            y -= 0.005


def skytrain(city):
    """Glasroehre der Schwebebahn: an beiden Flanken entlang, hinter dem Tor quer ueber die Allee. Ueber der Luecke (GAP) ohne Pfeiler."""
    side, start, stop, low, over = CORRIDOR + 2, 24.0, 168.0, 11.0, 16.5
    path, turns, runs = [], LOW_POLY(8, 3), LOW_POLY(48, 3)
    for k in range(runs):
        path.append(Vector((-side, low, stop + (start - stop) * k / runs)))
    for k in range(turns):  # Bogen, dabei steigt die Roehre ueber die Durchfahrt
        a = PI / 2 * k / turns
        path.append(Vector((-side + 11 * (1 - math.cos(a)), low + (over - low) * (k / turns) ** 2 * 0.6, start - 11 * math.sin(a))))
    for k in range(turns + 1):
        x = -side + 11 + (side - 11) * k / turns
        path.append(Vector((x, low + (over - low) * (0.6 + 0.4 * math.sin(PI / 2 * k / turns)), start - 11)))
    path += [Vector((-p.x, p.y, p.z)) for p in reversed(path[:-1])]
    sides, rings = LOW_POLY(8, 4), []
    for i, p in enumerate(path):
        t = (path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)]).normalized()
        u = Vector((0, 1, 0)).cross(t).normalized()
        w = t.cross(u)
        rings.append([p + u * math.cos(TAU * (k + 0.5) / sides) + w * math.sin(TAU * (k + 0.5) / sides) for k in range(sides)])
    for r, q in zip(rings, rings[1:]):
        for k in range(sides):
            m = (k + 1) % sides
            high = math.sin(TAU * (k + 1) / sides)
            if FAR:
                tone = GOLD if high < -0.5 else SHINE_GLASS if high > 0.5 else GLOW
            else:  # unten Goldschale, ringsum Glas, darunter ein schmales Lichtband
                tone = (SHINE_GLASS, mix(SHINE_GLASS, WHITE, 0.35), mix(SHINE_GLASS, WHITE, 0.35), SHINE_GLASS, GLOW, DEEPGOLD, GOLD, DEEPGOLD)[k] if k not in (3, 7) else GLASS
                tone = GLOW if k in (4, 7) else tone
            city.face([r[k], q[k], q[m], r[m]], tone)
    if not FAR:  # Spanten und Laufschiene
        for i, (p, r) in enumerate(zip(path, rings)):
            t = (path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)]).normalized() * 0.09
            for k in range(sides):
                m, o = (k + 1) % sides, lambda j: p + (r[j] - p) * 1.07
                city.face([o(k) - t, o(k) + t, o(m) + t, o(m) - t], GOLD)
    for r in (rings[0], rings[-1]):
        city.face(r, GOLD)
    for s in SIDES:
        for k in range(LOW_POLY(9, 5)):
            z = start + 2 + (stop - start - 4) * k / (LOW_POLY(9, 5) - 1)
            if GAP[0] < z < GAP[1]:
                continue
            if FAR:
                city.block((s * side, low / 2 - 0.4, z), (0.7, low - 1.0, 0.7), MARBLE)
                city.block((s * side, low - 1.0, z), (1.5, 0.35, 1.0), GOLD)
                continue
            # Pfeiler: Sockel, geriefter Schaft, Lichtfugen, Kelch unter der Schale
            city.turned((s * side, 0.25, z), [(0, 0.56, GOLD), (0.14, 0.56, MARBLE), (0.62, 0.50, MARBLE), (0.68, 0.46, GOLD), (0.84, 0.36, GOLD), (0.9, 0.34, MARBLE), (low - 2.9, 0.26, MARBLE), (low - 2.8, 0.34, GOLD), (low - 2.6, 0.34, GOLD),
                                                (low - 2.4, 0.26, DEEPGOLD), (low - 1.55, 0.62, GOLD), (low - 1.2, 0.86, GOLD), (low - 1.12, 0.80, GOLD)], 12)
            for k in range(4):
                e, u = Vector((math.cos(PI / 2 * k), 0, math.sin(PI / 2 * k))), Vector((-math.sin(PI / 2 * k), 0, math.cos(PI / 2 * k))) * 0.045
                p, q = Vector((s * side, 1.5, z)) + e * 0.35, Vector((s * side, low - 2.9, z)) + e * 0.29
                city.face([p - u, p + u, q + u, q - u], HOT)


def city_core():
    """Boden und Tor."""
    global FAR
    city = Plain("cityCore", 0.035)
    ground(city)
    if not FAR:
        punch(city, GARAGE_HOLE)
    far, FAR = FAR, False  # das Tor gleicht sich nah und fern, sonst springt die Form beim Heranfahren
    gate(city)
    FAR = far


def city_rows():
    """Haeuserzeilen in vier Teilen. Ausgelassene Haeuser werden uebersprungen, k zaehlt weiter: So behaelt jedes Haus sein Aussehen."""
    warm, deep = (HONEY, IVORY, ROSE), (OCEAN, WINE, PLUM, JADE, NIGHT)
    kinds = "rack helix villa step rack tree villa twist helix rack villa step helix".split()
    for s in SIDES:
        g, turn = 0 if s < 0 else 5, -s * PI / 2  # Schauseite zur Allee
        for part in "AB":
            city = Plain("cityRow%s%s" % ("L" if s < 0 else "R", part), 0.035)
            row_base(city, s, part)
            # Vordere Reihe an der Allee: innere Kante bei CORRIDOR + 4, lokal ist x die Laengsrichtung der Allee
            for k in range(16):
                kind, z, seed, first = kinds[(k + g) % 13], 11 + 14.2 * k, 11 + k + 20 * (s > 0), len(city.faces)
                if k == 6 or (z < HALF) != (part == "A"):  # k = 6 stuende in der Luecke
                    continue
                tone, neon = warm[(k + g) % 3] if k % 2 == 0 else deep[(k + g) % 5], (GLOW, PINK, HOT)[seed % 3]
                high, less = 19 + 7 * noise_at(k, seed) + 4 * (k % 3), int(z > LANE_END)  # neben dem Hof mit weniger Flaechen
                if kind == "rack":
                    rack(city, 4.6, 4.8, high, tone, neon, seed, lift=s, ramp=-s, roof=("wheel", "pad")[k % 2], guest=GUEST[2] if (k, s) == GUEST[:2] else 0, less=less)
                elif kind == "step":
                    rack(city, 5.6, 5.0, high + 4, tone, neon, seed, step=3, roof="spire", less=less)
                elif kind == "twist":
                    rack(city, 4.3, 4.3, high + 6, tone, neon, seed, twist_=0.11, roof="spire", less=less)
                elif kind == "helix":
                    helix(city, 4.9, high, tone, neon, seed, less=less)
                elif kind == "tree":
                    tree(city, 5.2, 38, seed)
                else:
                    villa(city, tone, neon, seed)
                put(city, first, s * (CORRIDOR + 4 + {"helix": 6.0, "villa": 3.6, "tree": 5.4, "twist": 5.6}.get(kind, 5.0)), z, turn)
            # Hintere Reihe: hohe Tuerme. Unten verdeckt sie die vordere Reihe, ausser hinter den Villen und an der Luecke
            for k in range(11):
                z, seed, high, first = 14 + 20.5 * k, 51 + k + 20 * (s > 0), 40 + 20 * noise_at(k, 3 + g) + 5 * (k % 2), len(city.faces)
                if s < 0 and k == 4 or (z < HALF) != (part == "A"):
                    continue
                tone, neon = deep[(k + g) % 5] if k % 3 else warm[(k + g) % 3], (PINK, GLOW, HOT)[seed % 3]
                open_ = any(kinds[(j + g) % 13] == "villa" and abs(11 + 14.2 * j - z) < 15 for j in range(16))
                beside = k in (3, 4, 5)  # die Seite zur Luecke ist zu sehen
                less = 1 if s < 0 and beside else 2  # von der Arenastrasse aus sieht man diese beiden auch von hinten
                sight, near_side = 4 if k == 0 or beside else 7 if open_ else 16, (1, 1, int(k == 3), 0) if s > 0 else (1, int(k == 3), 1, 0)
                [lambda: rack(city, 6.0, 5.6, high, tone, neon, seed, sight, near_side, lift=0, ramp=0, less=less, roof="pad", storey_=TALL),
                 lambda: helix(city, 5.8, high, tone, neon, seed, sight, less=less, storey_=TALL),
                 lambda: rack(city, 6.4, 6.0, high, tone, neon, seed, sight, near_side, step=4, less=less, roof="dome", storey_=TALL),
                 lambda: rack(city, 5.2, 5.2, high, tone, neon, seed, sight, near_side, twist_=0.09, less=less, roof="wheel", storey_=TALL)][(k + g) % 4]()
                put(city, first, s * (CORRIDOR + 26), z, turn)


def city_verge():
    """Plazastreifen x 0 bis 1, z 0 bis CITY_END, Oberkante y = 0. Nur Baender quer zur Allee, damit er sich strecken laesst."""
    city = Plain("cityVerge", 0.02)
    tile, tile_ = LANE_END / 10, (CITY_END - LANE_END) / 5
    for j in range(15):
        z0, z1 = (tile * j, tile * (j + 1)) if j < 10 else (LANE_END + tile_ * (j - 10), LANE_END + tile_ * (j - 9))
        for q in range(8):
            c, d = z0 + (z1 - 0.3 - z0) * q / 8, z0 + (z1 - 0.3 - z0) * (q + 1) / 8
            tone = mix(PLAZA, MARBLE, 0.54 if q % 2 else 0.24)
            city.face([(0, 0, c), (1, 0, c), (1, 0, d), (0, 0, d)], [mix(tone, WHITE, 0.30), tone, mix(tone, WHITE, 0.30), tone])
        city.face([(0, 0, z1 - 0.3), (1, 0, z1 - 0.3), (1, 0, z1), (0, 0, z1)], DEEPGOLD)
    for z in (0, CITY_END):
        city.face([(0, -1.2, z), (1, -1.2, z), (1, 0, z), (0, 0, z)], mix(MARBLE, PLUM, 0.4))


car_hood()
car_hood_open()
hw_road()
hw_lamp()
city_core()
city_rows()
skytrain(Plain("cityTrain", 0.035))
palace(Plain("cityPalace", 0.035))
city_verge()
FAR = True
hw_road()
city_core()
city_rows()
skytrain(Plain("cityTrain", 0.035))

args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
target = args[0] if args else os.path.join(HOME, "..", "Unity", "Assets", "Resources", "HighwayModels.bytes")
lumen.save(target, [m.build() for m in models])
