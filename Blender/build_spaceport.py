"""Baut Weltraumbahnhof, Ausserirdische, Geschosse, Wolken und Truemmer fuer das Intro: Unity/Assets/Resources/SpaceportModels.bytes.

blender --background --factory-startup --python-exit-code 3 --python Blender/build_spaceport.py
Optional hinter "--": anderer Zielpfad.

Formen und Farben kommen aus build_city_life.py (Plain = schlicht und billig). x = rechts, y = oben, z = vorne, Meter.
Ursprung = Drehpunkt, er steht bei jedem Modell dabei.

Der Roboter schwebt im Figureneditor um den Weltursprung. portPad liegt unter ihm, das Flugfeld GROUND tiefer.
PLACES nennt den empfohlenen Platz jedes Teils, portField (Bahn, Rollwege, Vorfelder) ist auf diese Plaetze gemalt.
Der Shader kennt keine Deckkraft. Es leuchten nur GLOW (tuerkis), HOT (gelb) und ACID (gelbgruen, Ausserirdische).
plane, earth, earthClouds, skyStar, skyRock und skyMeteor gibt es schon, planeBurn0 und 1 liegen auf plane aus WorldModels.bytes.
Arm des Roboters beim Opfer, Brandloch des Mutterschiffs und Biomplanet kommen aus intro_forms.py.
planeWhole ist plane ohne Schaeden, aus demselben Code (plane in world_sites.py), gleicher Ursprung.
"""
import os

HOME = os.path.dirname(os.path.abspath(__file__))
with open(os.path.join(HOME, "build_city_life.py"), encoding="utf-8") as life:
    exec(compile(life.read().split("# ================================================================ Bau und Export")[0], "build_city_life.py", "exec"))

del models[:]
FAR = False

# Masse, die auch das Spiel kennt
GROUND = -6.0
RUNWAY_X, RUNWAY_FROM, RUNWAY_TO, RUNWAY_HALF = 22.0, -140.0, 250.0, 11.0
LAMP_STEP = 15.0
# Name, x, z, Drehung um y in Grad (Unity-Vorzeichen), Hoehe ueber dem Flugfeld
PLACES = [
    ("portTower", 58, 134, 0, 0), ("portHangar", 74, 158, -90, 0), ("portHangar", 74, 190, -90, 0), ("portHangar", 74, 222, -90, 0),
    ("portGantry", -40, 140, 0, 0), ("portRocket", -40, 140, 0, 2.4), ("portGantry", -100, 60, 0, 0),
    ("portDishBase", 62, 90, 0, 0), ("portDishBase", -72, 200, 0, 0), ("portTanks", -66, 104, 0, 0), ("portTanks", 78, 84, 90, 0),
]
DISH_AT = Vector((0, 9.0, 0))
ACID, HULL, HULL2, FLESH, CLAW = (0.94, 1.0, 0.10), rgb(74, 44, 104), rgb(44, 30, 70), rgb(196, 54, 120), rgb(226, 206, 188)
CONCRETE, TAR = rgb(168, 160, 156), rgb(70, 70, 84)
noise3 = beast_forms.noise.noise


def ring_flat(m, x, z, r0, r1, y, tone, n=32, a0=0.0, a1=TAU):
    """Flacher Kreisring, r0 = 0 ergibt eine Scheibe."""
    at = lambda k, r: (x + r * math.cos(a0 + (a1 - a0) * k / n), y, z + r * math.sin(a0 + (a1 - a0) * k / n))
    for k in range(n):
        m.face([at(k, r0), at(k + 1, r0), at(k + 1, r1), at(k, r1)] if r0 else [(x, y, z), at(k, r1), at(k + 1, r1)], tone)


def stitch(inner, outer):
    """Dreiecke zwischen zwei Ringen mit verschieden vielen Punkten: Liste aus (Winkel, Punkt), aufsteigend."""
    i, j, a, b, out = 0, 0, len(inner), len(outer), []
    get = lambda ring, k: ring[k % len(ring)][0] + TAU * (k // len(ring))
    while i < a or j < b:
        if j < b and (i == a or get(outer, j + 1) <= get(inner, i + 1)):
            out.append((inner[i % a][1], outer[j % b][1], outer[(j + 1) % b][1]))
            j += 1
        else:
            out.append((inner[i % a][1], outer[j % b][1], inner[(i + 1) % a][1]))
            i += 1
    return out


def strut(m, a, b, r, tone, seg=4):
    m.tube([a, b], r, tone, seg)


# ================================================================ Startplattform

def pad():
    """Ursprung = Weltursprung. Deck y -0.06, Radius 4.6, frei bis Radius 3.9. Randlampen hoechstens 0.22 hoch."""
    m, n = Plain("portPad", 0.02), 40
    top = -0.06
    # Deckringe liegen nebeneinander in einer Ebene
    rows = [(0, 0.55, lambda k: TEAL), (0.55, 0.72, lambda k: BRASS), (0.72, 1.9, lambda k: IVORY if (k // 5) % 2 else PEARL), (1.9, 2.05, lambda k: BRASS),
            (2.05, 3.35, lambda k: TEAL if k % 5 else BRASS), (3.35, 3.5, lambda k: GLOW), (3.5, 4.12, lambda k: MUSTARD if (k // 2) % 2 else COAL), (4.12, 4.6, lambda k: CREAM)]
    at = lambda k, r, y: (r * math.cos(TAU * k / n), y, r * math.sin(TAU * k / n))
    for r0, r1, tone in rows:
        for k in range(n):
            m.face([at(k, r0, top), at(k + 1, r0, top), at(k + 1, r1, top), at(k, r1, top)], tone(k))
    m.turned((0, 0, 0), [(top, 4.6, CREAM), (-0.12, 4.70, BRASS), (-0.24, 4.70, BRASS), (-0.30, 4.6, RED), (-0.62, 4.5, RED), (-0.70, 4.3, BRASS), (-0.74, 4.3, COAL), (-1.15, 3.3, COAL), (-1.9, 1.7, TEAL), (-2.3, 1.35, BRASS), (-2.5, 1.35, CREAM),
                         (GROUND + 1.1, 1.5, BRASS), (GROUND + 0.8, 1.9, TEAL), (GROUND, 2.6, COAL)], n)
    for k in range(20):  # Randlampen
        a = TAU * (k + 0.5) / 20
        c = Vector((4.38 * math.cos(a), top, 4.38 * math.sin(a)))
        m.turned(c, [(0, 0.12, COAL), (0.06, 0.12, BRASS), (0.07, 0.085, HOT if k % 2 else GLOW), (0.15, 0.075, HOT if k % 2 else GLOW), (0.20, 0, HOT if k % 2 else GLOW)], 8)
    for k in range(8):  # Bullaugen im Ring, Streben, Tankkugeln
        a = TAU * (k + 0.5) / 8
        e = Vector((math.cos(a), 0, math.sin(a)))
        m.lathe(e * 4.52 + Vector((0, -0.46, 0)), e, [(0, 0.13, BRASS), (0.07, 0.13, BRASS), (0.07, 0.085, HOT), (0.09, 0, HOT)], 10)
        strut(m, e * 1.4 + Vector((0, GROUND + 1.6, 0)), e * 3.9 + Vector((0, -0.85, 0)), 0.13, CREAM, 6)
        if k % 2:
            m.ball(e * 2.35 + Vector((0, GROUND + 0.75, 0)), 0.75, lambda d: BRASS if abs(d.y) < 0.2 else SAGE, 10, 7)
    # Steg nach hinten links zum Treppenturm
    for s in SIDES:
        m.tube([(-4.4, -0.05 - 0.2, s * 0.8), (-12, -0.25, s * 0.8)], 0.07, BRASS, 5)
        for k in range(5):
            x = -4.9 - 1.7 * k
            strut(m, (x, -0.2, s * 0.8), (x, 0.55, s * 0.8), 0.03, BRASS)
        m.tube([(-4.9, 0.55, s * 0.8), (-12, 0.55, s * 0.8)], 0.035, CREAM, 5)
    m.block((-8.3, -0.22, 0), (7.6, 0.14, 1.6), STEEL, SHOULDER, floor=True)
    m.block((-13.4, GROUND / 2 - 0.1, 0), (2.8, -GROUND + 0.4, 2.8), CREAM, TEAL)
    for k in range(3):
        m.block((-13.4, GROUND + 1.5 + 1.8 * k, 0), (2.9, 0.18, 2.9), RED, RED, floor=True)
        m.block((-13.4, GROUND + 2.4 + 1.8 * k, -1.42), (1.5, 0.6, 0.06), HOT)


# ================================================================ Boden

def ground_high(x, z):
    r = math.hypot(x, z)
    coast = 330 + 34 * math.sin(x / 95) + 20 * math.sin(x / 41 + 1) + 0.0011 * x * x * (0.35 if x > 0 else 0.7)
    sea = z - coast
    if sea > 0:
        return -min(3.0, 0.4 + sea * 0.05), sea
    rise = min(1, max(0, (r - 270) / 330)) * min(1, max(0, -sea / 160))
    hills = 0.5 + 0.5 * noise3(Vector((x / 150, z / 150, 3))) + 0.35 * noise3(Vector((x / 60, z / 60, 9)))
    return 105 * rise * max(0, hills) ** 1.6, sea


def land():
    """Landschaft bis Radius 2600, y = 0 ist das Flugfeld (Platz: y = GROUND). Bis Radius 270 voellig eben, vorn (+z ab rund 330) liegt Meer."""
    m, n = Plain("portLand", 0.025), 72
    radii = [0, 30, 60, 90, 120, 150, 180, 212, 245, 280, 315, 350, 385, 425, 470, 525, 590, 680, 800, 1000, 1400, 2600]
    grass, moss, sand, beach, rock, snow = rgb(104, 142, 92), rgb(72, 116, 88), rgb(190, 164, 112), rgb(232, 208, 152), rgb(132, 104, 104), rgb(232, 230, 236)
    shallow, sea_, deep = rgb(76, 176, 176), rgb(34, 118, 142), rgb(24, 78, 118)
    crops = (rgb(196, 176, 92), rgb(126, 152, 78), rgb(158, 120, 74), rgb(92, 134, 82))
    def circle(j):
        count = min(n, max(6, round(TAU * radii[j] / 32)))
        out = []
        for k in range(count):
            r, a = radii[j], TAU * (k + 0.5 * (j % 2)) / count
            if j < len(radii) - 1:
                r += (radii[j + 1] - radii[j]) * 0.28 * (noise_at(k + 100 * j, 5) - 0.5)
            x, z = r * math.cos(a), r * math.sin(a)
            out.append((a, Vector((x, ground_high(x, z)[0], z))))
        return out
    def tone(tri):
        c = sum(tri, Vector()) / 3
        sea = ground_high(c.x, c.z)[1]
        if max(p.y for p in tri) < 0 and sea > 0:
            return mix(shallow, sea_, min(1, sea / 60)) if sea < 60 else mix(sea_, deep, min(1, (sea - 60) / 500))
        if sea > -22:
            return beach
        dry = noise3(Vector((c.x / 120, c.z / 120, 21)))
        base = mix(moss, grass, min(1, max(0, 0.5 + 1.6 * noise3(Vector((c.x / 55, c.z / 55, 2))))))
        base = mix(base, sand, min(1, max(0, 1.8 * dry)))
        if c.y < 14 and math.hypot(c.x, c.z) > 250:
            cell = int(c.x // 70) * 7 + int(c.z // 60) * 13
            if noise_at(cell, 3) > 0.45:
                base = mix(base, crops[cell % 4], 0.75)
        if c.y > 30:
            base = mix(base, rock, min(1, (c.y - 30) / 30))
        return mix(base, snow, min(1, (c.y - 85) / 12)) if c.y > 85 else base
    rings_ = [circle(j) for j in range(1, len(radii))]
    middle = [p for _, p in rings_[0]]
    for k in range(len(middle)):
        tri = [Vector((0, 0, 0)), middle[k], middle[(k + 1) % len(middle)]]
        m.face(tri, tone(tri))
    for one, two in zip(rings_, rings_[1:]):
        for tri in stitch(one, two):
            m.face(tri, tone(tri))


def field():
    """Bahn, Rollwege, Vorfelder und Strassen, gleicher Platz wie portLand. Lagen 0.12 bis 0.42 ueber dem Boden, nichts ueberlappt in einer Hoehe."""
    m = Plain("portField", 0.02)
    def strip(x0, x1, z0, z1, y, tone, parts=1):
        for k in range(parts):
            a, b = z0 + (z1 - z0) * k / parts, z0 + (z1 - z0) * (k + 1) / parts
            m.face([(x0, y, a), (x1, y, a), (x1, y, b), (x0, y, b)], tone if parts == 1 else mix(tone, INK, 0.10 * (k % 2)))
    c, w = RUNWAY_X, RUNWAY_HALF
    # Lage 1: Strassen und Vorfelder
    strip(52, 90, 104, 240, 0.12, CONCRETE, 6)
    strip(-20, 7, -4, 4, 0.12, TAR)
    strip(-26, -20, -60, 146, 0.12, TAR, 6)
    strip(-52, -26, 136, 144, 0.12, TAR)
    strip(-100, -26, 56, 64, 0.12, TAR)
    strip(-72, -26, 98, 106, 0.12, TAR)
    strip(46, 66, 86, 94, 0.12, TAR)
    strip(-66, -26, -60, -52, 0.12, TAR)
    # Lage 2: Rollweg mit Verbindungen, runde Startplaetze
    strip(38, 46, -128, 238, 0.22, CONCRETE, 12)
    for z in (-124, -20, 90, 172, 234):
        strip(c + w, 38, z - 5, z + 5, 0.22, CONCRETE)
    for x, z, r in ((-40, 140, 17), (-100, 60, 17), (0, 0, 13)):
        ring_flat(m, x, z, 0, r, 0.22, CONCRETE, 28)
        ring_flat(m, x, z, r - 2.4, r - 1.6, 0.32, MUSTARD, 28)
        ring_flat(m, x, z, r - 1.6, r - 0.8, 0.32, COAL, 28)
        ring_flat(m, x, z, 0, 6.0, 0.32, mix(CONCRETE, INK, 0.5), 20)
    # Bahn
    strip(c - w, c + w, RUNWAY_FROM, RUNWAY_TO, 0.32, TAR, 26)
    for s in SIDES:
        strip(c + s * (w - 0.9) - 0.3, c + s * (w - 0.9) + 0.3, RUNWAY_FROM, RUNWAY_TO, 0.42, PAINT)
        for end, way in ((RUNWAY_FROM, 1), (RUNWAY_TO, -1)):
            for k in range(4):
                x = c + s * (1.6 + 2.1 * k)
                strip(x - 0.6, x + 0.6, *sorted((end + way * 4, end + way * 18)), 0.42, PAINT)
            strip(c + s * 4.4 - 1.2, c + s * 4.4 + 1.2, *sorted((end + way * 46, end + way * 62)), 0.42, PAINT)
        for z0, z1 in ((RUNWAY_FROM + 24, RUNWAY_FROM + 88), (30, 96)):  # Gummiabrieb
            strip(c + s * 2.6 - 0.5, c + s * 2.6 + 0.5, z0, z1, 0.42, rgb(46, 44, 54))
    z = RUNWAY_FROM + 30
    while z < RUNWAY_TO - 30:
        strip(c - 0.35, c + 0.35, z, z + 8, 0.42, PAINT)
        z += 16
    for z0 in range(-120, 236, 12):  # gelbe Rollweglinie
        strip(41.8, 42.2, z0, z0 + 8, 0.32, MUSTARD)
    for z in (158, 190, 222):
        strip(52, 64, z - 0.25, z + 0.25, 0.22, MUSTARD)
    for k in range(5):  # Stellplaetze vor dem Tower
        strip(54 + 4 * k, 54.3 + 4 * k, 108, 118, 0.22, PAINT)


def lamps():
    """portLampsA und portLampsB: Randfeuer der ganzen Bahn, Platz wie portLand. Im Wechsel gezeichnet oder angeglueht laeuft ein Lauflicht.

    portLamp ist eine einzelne Lampe (Ursprung am Fuss), portApproach ein Querbalken des Anflugfeuers (Ursprung am Boden, 9 m breit)."""
    def lamp(m, x, y, z, tone, k=1.0):
        m.turned((x, y, z), [(0, 0.30 * k, COAL), (0.16 * k, 0.26 * k, BRASS), (0.34 * k, 0.20 * k, BRASS)], 6)
        m.turned((x, y, z), [(0.34 * k, 0.24 * k, tone), (0.62 * k, 0.20 * k, tone), (0.78 * k, 0, tone)], 6)
    count = int((RUNWAY_TO - RUNWAY_FROM) / LAMP_STEP) + 1
    for q, name in enumerate(("portLampsA", "portLampsB")):
        m = Plain(name, 0.0)
        for k in range(q, count, 2):
            for s in SIDES:
                lamp(m, RUNWAY_X + s * (RUNWAY_HALF + 0.9), 0.1, RUNWAY_FROM + LAMP_STEP * k, GLOW if q else HOT, 1.2)
    lamp(Plain("portLamp", 0.0), 0, 0, 0, HOT, 1.0)
    m = Plain("portApproach", 0.0)
    m.block((0, 1.5, 0), (9, 0.16, 0.16), BRASS, floor=True)
    for x in (-3.4, 0, 3.4):
        strut(m, (x, 0, 0), (x, 1.5, 0), 0.07, STEEL)
    for k in range(7):
        m.lathe((-4.2 + 1.4 * k, 1.78, 0), (0, 0, -1), [(-0.22, 0.10, RED), (0.0, 0.26, RED), (0.08, 0.26, BRASS), (0.08, 0.20, HOT), (0.14, 0, HOT)], 8)


# ================================================================ Gebaeude

def tower():
    """Kontrollturm, 37 m hoch, Fuss im Ursprung, Eingang nach -z."""
    m = Plain("portTower", 0.02)
    m.turned((0, 0, 0), [(0, 9.0, COAL), (0.5, 9.0, CREAM), (3.6, 8.4, CREAM), (3.7, 8.8, RED), (4.2, 8.8, RED), (4.6, 7.6, TEAL), (5.6, 3.2, TEAL), (6.0, 2.6, BRASS), (6.4, 2.35, CREAM), (12, 1.95, RED), (15, 1.80, CREAM), (21, 1.80, BRASS), (21.5, 2.1, CREAM),
                         (22.6, 3.6, TEAL), (24.0, 5.6, BRASS), (24.4, 5.9, BRASS), (24.5, 5.7, CREAM), (25.4, 5.8, RED), (25.8, 6.2, RED)], 20)
    glass = lambda k: AMBER if k % 5 == 1 else SHINE_GLASS if k % 2 else GLASS
    m.turned((0, 0, 0), [(25.8, 5.6, glass), (28.6, 6.5, BRASS), (28.8, 7.2, BRASS), (29.2, 7.2, CREAM), (30.2, 5.2, TEAL), (31.2, 2.6, BRASS), (31.6, 1.2, BRASS), (32.4, 0.8, BRASS), (32.4, 0, BRASS)], 20)
    for k in range(20):
        a = TAU * k / 20
        e = Vector((math.cos(a), 0, math.sin(a)))
        strut(m, e * 5.68 + Vector((0, 25.8, 0)), e * 6.58 + Vector((0, 28.6, 0)), 0.09, BRASS)
        if k % 2:
            m.lathe(e * 8.62 + Vector((0, 2.2, 0)), e, [(-0.2, 0.55, BRASS), (0.12, 0.55, BRASS), (0.12, 0.40, HOT), (0.16, 0, HOT)], 8)
    m.block((0, 1.4, -8.9), (2.8, 2.8, 1.0), BRASS, RED)
    m.block((0, 1.25, -9.42), (2.0, 2.3, 0.08), HOT)
    # Saturnring und Antenne
    m.torus((0, 20.0, 0), (0.12, 1, 0.05), 3.5, 0.24, BRASS, 28, 6)
    for k in range(4):
        a = TAU * k / 4
        strut(m, (1.7 * math.cos(a), 20, 1.7 * math.sin(a)), (3.5 * math.cos(a), 20, 3.5 * math.sin(a)), 0.10, BRASS)
    m.turned((0, 32.4, 0), [(0, 0.28, RED), (1.5, 0.16, CREAM), (3.0, 0.10, RED), (4.0, 0.06, RED)], 6)
    for y, r in ((33.8, 0.95), (34.8, 0.65)):
        m.torus((0, y, 0), (0, 1, 0), r, 0.07, BRASS, 14, 4)
    m.ball((0, 36.7, 0), 0.42, HOT, 8, 6)


def hangar():
    """Tonnenhangar 26 breit, 24 tief, 14 hoch. Ursprung am Boden in der Mitte, Tor nach +z (halb offen, innen warm)."""
    m, n = Plain("portHangar", 0.02), 14
    arc = [Vector((13 * math.cos(PI * k / n), 1.6 + 11.6 * math.sin(PI * k / n) ** 0.9, 0)) for k in range(n + 1)]
    line = [Vector((13, 0, 0))] + arc + [Vector((-13, 0, 0))]
    cuts = [-12 + 4 * k for k in range(7)]
    for j, (a, b) in enumerate(zip(cuts, cuts[1:])):
        for k, (p, q) in enumerate(zip(line, line[1:])):
            tone = RED if k in (6, 7, 8, 9) and j % 2 else TEAL if j % 2 else CREAM
            m.face([p + Vector((0, 0, a)), q + Vector((0, 0, a)), q + Vector((0, 0, b)), p + Vector((0, 0, b))], tone)
    for z in cuts:
        for p, q in zip(line, line[1:]):
            m.face([p * 1.0 + Vector((0, 0, z - 0.25)), q + Vector((0, 0, z - 0.25)), q * 1.03 + Vector((0, 0, z)), p * 1.03 + Vector((0, 0, z))], BRASS)
            m.face([p * 1.03 + Vector((0, 0, z)), q * 1.03 + Vector((0, 0, z)), q + Vector((0, 0, z + 0.25)), p + Vector((0, 0, z + 0.25))], BRASS)
    m.face([p + Vector((0, 0, -12)) for p in line], CREAM)
    m.face([p * 0.985 + Vector((0, 0.05, -4)) for p in line], mix(COAL, HOT, 0.10))  # dunkle Rueckwand im Innern
    # Giebel mit Tor
    door, high = 8.6, 8.2
    for s in SIDES:
        side = [p for p in line if p.x * s >= door - 0.2]
        side = side if s > 0 else side[::-1]
        y = 1.6 + 11.6 * math.sqrt(1 - (door / 13) ** 2) ** 0.9
        m.face([Vector((p.x, p.y, 11.7)) for p in side] + [Vector((s * door, y, 11.7)), Vector((s * door, 0, 11.7))], CREAM)
        for k in range(3):  # aufgeschobene Torfluegel
            x = s * (door - 0.9 - 1.5 * k)
            m.block((x, high / 2, 11.4 - 0.25 * k), (1.8, high, 0.18), MUSTARD if k % 2 else TEAL)
    top = [p for p in arc if abs(p.x) < door]
    y = 1.6 + 11.6 * math.sqrt(1 - (door / 13) ** 2) ** 0.9
    m.face([Vector((door, high, 11.7)), Vector((door, y, 11.7))] + [Vector((p.x, p.y, 11.7)) for p in top] + [Vector((-door, y, 11.7)), Vector((-door, high, 11.7))], RED)
    m.block((0, high, 11.95), (2 * door + 1.0, 0.5, 0.6), BRASS, floor=True)
    city_emblem(m, (0, 10.6, 11.85), (0, 0, 1), (0, 1, 0), 1.6, 1, GOLD)
    for k in range(6):
        m.ball((-6.5 + 2.6 * k, high - 0.05, 12.35), 0.26, HOT, 6, 4)
    for x in (-6, 0, 6):  # Licht im Innern
        m.block((x, 9.3, 3), (0.5, 0.25, 11), HOT, floor=True)
    for s in SIDES:
        m.turned((s * 7.5, 11.0, -6), [(0, 0.9, BRASS), (1.4, 0.9, BRASS), (1.8, 1.4, TEAL), (2.6, 0.2, TEAL)], 8)


def gantry():
    """Startturm 39 m hoch mit Startsockel. Ursprung am Boden in der Mitte des Sockels, der Turm steht bei x -10. Rakete steht auf y 2.4."""
    m = Plain("portGantry", 0.02)
    m.turned((0, 0, 0), [(0, 7.2, COAL), (0.6, 7.0, CREAM), (1.8, 6.2, MUSTARD), (2.0, 6.2, MUSTARD), (2.0, 3.0, COAL), (0.7, 2.2, COAL), (0.7, 0, COAL)], 20)
    for k in range(4):
        a = PI / 4 + PI / 2 * k
        m.block((3.3 * math.cos(a), 2.1, 3.3 * math.sin(a)), (0.9, 0.8, 0.9), RED)
    cx, half, levels = -10.0, 2.2, 7
    step = 5.0
    corner = [(-half, -half), (half, -half), (half, half), (-half, half)]
    for x, z in corner:
        m.block((cx + x, 0.5, z), (1.2, 1.0, 1.2), COAL)
        m.tube([(cx + x, 0.5, z), (cx + x, levels * step, z)], 0.20, RED, 4)
    for j in range(levels):
        y0, y1 = j * step + 0.4, (j + 1) * step
        for k in range(4):
            (xa, za), (xb, zb) = corner[k], corner[(k + 1) % 4]
            strut(m, (cx + xa, y1, za), (cx + xb, y1, zb), 0.15, CREAM)
            a, b = ((xa, za), (xb, zb)) if (j + k) % 2 else ((xb, zb), (xa, za))
            strut(m, (cx + a[0], y0, a[1]), (cx + b[0], y1, b[1]), 0.11, RED)
        m.block((cx, y1, 0), (2 * half, 0.14, 2 * half), STEEL, floor=True)
        m.ball((cx + half + 0.1, y1 + 0.35, -half), 0.24, HOT, 6, 4)
    m.block((cx, levels * step / 2, 0), (1.6, levels * step, 1.6), TEAL)  # Aufzugschacht
    for y, tone in ((13.0, TEAL), (21.0, CREAM), (28.0, RED)):  # Arme zur Rakete
        m.block((-5.1, y, 0), (5.6, 1.5, 1.5), tone, floor=True)
        m.block((-5.1, y + 0.1, -0.78), (4.6, 0.6, 0.06), HOT)
        m.block((-2.35, y, 0), (0.5, 2.0, 2.2), BRASS, floor=True)
    for s in SIDES:  # Schlaeuche
        m.tube([(-7.6, 17.5, s * 1.2), (-5.2, 15.6, s * 1.4), (-3.2, 15.4, s * 1.2), (-1.9, 16.4, s * 0.7)], 0.16, COAL, 5)
    top = levels * step
    m.block((cx + 2.4, top + 1.6, 0), (9.0, 0.7, 0.9), MUSTARD, floor=True)
    strut(m, (cx, top, 0), (cx, top + 3.4, 0), 0.25, RED)
    strut(m, (cx, top + 3.4, 0), (cx + 6.4, top + 1.9, 0), 0.08, BRASS)
    strut(m, (cx + 6.0, top + 1.3, 0), (cx + 6.0, top - 1.2, 0), 0.06, COAL)
    m.ball((cx, top + 3.7, 0), 0.4, HOT, 7, 5)


def rocket():
    """Wartende Rakete, 28.6 m hoch, Radius 2.0, Spitze nach +y, Ursprung unten in der Mitte."""
    m = Plain("portRocket", 0.02)
    m.turned((0, 0, 0), [(0.2, 0, COAL), (0, 1.15, BRASS), (1.2, 0.7, COAL), (1.3, 1.45, BRASS), (1.8, 1.65, RED), (5.0, 2.0, CREAM), (9.0, 2.05, BRASS), (9.4, 2.05, CREAM), (15.0, 1.98, TEAL), (17.0, 1.85, BRASS), (17.3, 1.80, CREAM), (20.5, 1.45, RED), (23.5, 0.85, RED), (25.4, 0.35, BRASS), (26.0, 0.18, BRASS), (28.2, 0.05, GOLD), (28.6, 0, GOLD)], 18)
    for k in range(4):
        a = PI / 4 + PI / 2 * k
        e, w = Vector((math.cos(a), 0, math.sin(a))), Vector((-math.sin(a), 0, math.cos(a))) * 0.14
        fin = [(1.8, 6.8), (3.4, 3.2), (3.9, 0.1), (3.3, 0.0), (1.6, 2.2)]
        for s in SIDES:
            m.face([e * r + w * s + Vector((0, y, 0)) for r, y in fin], RED)
        for (r0, y0), (r1, y1) in zip(fin, fin[1:]):
            m.face([e * r0 - w + Vector((0, y0, 0)), e * r0 + w + Vector((0, y0, 0)), e * r1 + w + Vector((0, y1, 0)), e * r1 - w + Vector((0, y1, 0))], BRASS)
    for y in (12.0, 14.0, 18.6):
        for a in (-PI / 2, 0, PI / 2):
            e = Vector((math.cos(a), 0, math.sin(a)))
            r = 1.62 if y > 18 else 1.98
            m.lathe(e * r + Vector((0, y, 0)), e, [(-0.1, 0.42, BRASS), (0.12, 0.42, BRASS), (0.12, 0.28, HOT), (0.15, 0, HOT)], 10)


def dish():
    """portDishBase: Ursprung am Boden, 8.6 m hoch. portDish: Ursprung = Gelenk DISH_AT (0, 9, 0) im Sockel, dreht um y, Schuessel Radius 5.5 schaut nach +z, 35 Grad nach oben."""
    b = Plain("portDishBase", 0.02)
    b.turned((0, 0, 0), [(0, 3.4, COAL), (0.4, 3.4, CREAM), (3.0, 2.9, RED), (3.5, 3.0, RED), (3.7, 1.7, CREAM), (7.6, 1.1, BRASS), (7.8, 1.6, TEAL), (8.6, 1.6, TEAL), (8.6, 0, TEAL)], 14)
    b.block((0, 1.2, -3.1), (1.4, 2.2, 0.5), BRASS, RED)
    b.block((0, 1.2, -3.38), (0.9, 1.6, 0.06), HOT)
    m = Plain("portDish", 0.02)
    axis = Vector((0, math.sin(math.radians(35)), math.cos(math.radians(35))))
    for s in SIDES:
        m.block((s * 1.15, 0.8, 0), (0.45, 2.4, 1.3), TEAL)
        m.lathe((s * 1.15, 1.9, 0), (s, 0, 0), [(-0.3, 0.75, BRASS), (0.4, 0.75, BRASS), (0.5, 0.4, RED), (0.55, 0, RED)], 10)
    m.turned((0, -0.4, 0), [(0, 1.5, BRASS), (0.3, 1.5, BRASS), (0.3, 0, BRASS)], 12)
    c = Vector((0, 1.9, 0))
    m.lathe(c, axis, [(-1.6, 0, COAL), (-1.6, 0.8, TEAL), (0.3, 0.9, BRASS), (0.6, 1.6, CREAM)], 12)
    back = [(0.6, 0.0), (0.72, 1.6), (1.15, 3.0), (1.95, 4.4), (2.9, 5.5)]
    m.lathe(c, axis, [(h, r, CREAM if k % 2 else SAGE) for k, (h, r) in enumerate(back)] , 24)
    m.lathe(c, axis, [(h + 0.16, r * 0.985, PEARL if k % 2 else IVORY) for k, (h, r) in enumerate(back)], 24)
    m.lathe(c, axis, [(2.86, 5.4, RED), (2.95, 5.68, RED), (3.1, 5.4, RED)], 24)
    u, w = Vector((1, 0, 0)), axis.cross(Vector((1, 0, 0)))
    focus = c + axis * 5.6
    for k in range(3):
        a = TAU * k / 3 + PI / 2
        strut(m, c + axis * 2.2 + (u * math.cos(a) + w * math.sin(a)) * 4.4, focus, 0.09, BRASS)
    m.lathe(focus, axis, [(-0.5, 0.2, RED), (-0.3, 0.6, RED), (0.3, 0.5, BRASS), (0.6, 0, BRASS)], 10)
    m.ball(focus - axis * 0.6, 0.3, GLOW, 8, 6)


def tanks():
    """Tanklager 24 x 14 m, 9 m hoch, Ursprung am Boden in der Mitte: zwei Kugeln, drei Zylinder, Rohre."""
    m = Plain("portTanks", 0.02)
    m.block((0, 0.15, 0), (25, 0.3, 15), CONCRETE)
    for x, tone in ((-7.5, RED), (0.5, TEAL)):
        m.ball((x, 5.2, 2.0), 3.3, lambda d, t=tone: BRASS if abs(d.y) < 0.13 else t if d.y > 0.55 else CREAM, 16, 10)
        for k in range(6):
            a = TAU * k / 6
            strut(m, (x + 3.1 * math.cos(a), 0.3, 2 + 3.1 * math.sin(a)), (x + 2.9 * math.cos(a), 5.0, 2 + 2.9 * math.sin(a)), 0.18, STEEL, 5)
        m.turned((x, 8.4, 2), [(0, 0.5, BRASS), (0.4, 0.5, BRASS), (0.5, 0.2, RED), (0.9, 0, HOT)], 8)
    for z, tone in ((-4.6, MUSTARD), (-0.2, CREAM), (4.2, SAGE)):
        m.turned((8.6, 0.3, z), [(0, 1.9, COAL), (0.3, 1.9, tone), (2.6, 1.9, BRASS), (2.9, 1.9, tone), (5.4, 1.9, BRASS), (5.7, 1.8, RED), (6.5, 1.1, RED), (6.8, 0, RED)], 14)
    for z in (-3.0, -4.2, -5.4):
        m.tube([(-11, 0.9, z), (6.5, 0.9, z)], 0.22, BRASS if z == -4.2 else RED, 6)
    for x in (-7.5, 0.5):
        m.tube([(x, 2.0, 2), (x, 1.1, 0.4), (x, 0.9, -3.0)], 0.20, BRASS, 6)
        m.torus((x, 1.7, -4.2), (0, 1, 0), 0.55, 0.09, RED, 12, 4)
        strut(m, (x, 0.9, -4.2), (x, 1.7, -4.2), 0.07, STEEL)
    for x in (-11.5, 11.5):
        for z in (-6.6, 6.6):
            strut(m, (x, 0.3, z), (x, 3.4, z), 0.08, STEEL)
            m.ball((x, 3.6, z), 0.28, HOT, 6, 4)


# ================================================================ Ausserirdische

def curve(points, n):
    """Weiche Linie durch Punkte."""
    p = [Vector(q) for q in points]
    out = []
    for i in range(len(p) - 1):
        a, b, c, d = p[max(0, i - 1)], p[i], p[i + 1], p[min(len(p) - 1, i + 2)]
        for k in range(n):
            t = k / n
            out.append(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return out + [p[-1]]


GUN_AT, FIGHTER_JET = Vector((2.05, -0.10, 3.75)), Vector((0.62, 0.05, -1.95))
MAW_AT = Vector((0, 0.8, 20.0))


def alien_fighter():
    """Jaeger in Zangenform, Spannweite 7.9, Ursprung im Schwerpunkt, Maul nach +z."""
    m = Plain("alienFighter", 0.03)
    # Rumpf: Kaefer mit einem grossen Auge
    m.ball((0, 0.05, -0.2), (1.05, 0.80, 1.75), lambda d: FLESH if d.y > 0.72 else HULL if d.y > -0.1 else HULL2, 14, 10)
    m.lathe((0, 0.18, 1.15), (0, 0.22, 1), [(-0.35, 0.86, HULL2), (0.05, 0.80, FLESH), (0.20, 0.66, HULL2), (0.18, 0.54, ACID), (0.42, 0.42, ACID), (0.56, 0.20, HULL2), (0.60, 0, HULL2)], 14)
    # Rueckenstacheln und Schwanzdorn
    for k in range(3):
        z = 0.35 - 0.75 * k
        m.spike((0, 0.62 - 0.06 * k, z), (0, 1.55 - 0.22 * k, z - 0.85), 0.24, FLESH, CLAW, 5, 0.5)
    m.tube(curve([(0, 0.1, -1.7), (0, 0.15, -2.6), (0, 0.55, -3.5), (0, 1.25, -4.1)], 3), [0.42, 0.38, 0.33, 0.28, 0.23, 0.19, 0.14, 0.09, 0.02], HULL, 7)
    # Sichelfluegel: hinten schmal, nach vorn gebogen
    for s in SIDES:
        mid = curve([(s * 0.6, 0.05, -0.55), (s * 2.0, 0.30, -1.25), (s * 3.15, 0.18, -0.35), (s * 3.05, -0.02, 1.35), (s * 2.05, -0.10, 3.10)], 3)
        n = len(mid) - 1
        rows = []
        for i, c in enumerate(mid):
            t = i / n
            way = (mid[min(n, i + 1)] - mid[max(0, i - 1)]).normalized()
            out = way.cross(Vector((0, 1, 0))).normalized() * s
            wide, thick = 0.90 * (1 - t) ** 0.8 + 0.27, 0.26 * (1 - t) + 0.08
            rows.append([c + out * wide * 0.72, c + Vector((0, thick, 0)), c - out * wide, c - Vector((0, thick, 0))])
        for i, (a, b) in enumerate(zip(rows, rows[1:])):
            for k in range(4):
                tone = (HULL if i % 3 else FLESH) if k < 2 else HULL2
                m.face([a[k], a[(k + 1) % 4], b[(k + 1) % 4], b[k]], tone)
        m.face(rows[-1], HULL2)
        edge = [r[1].lerp(r[0], 0.55) + Vector((0, 0.05, 0)) for r in rows]  # leuchtende Ader
        for a, b, c, d in zip(edge, edge[1:], rows, rows[1:]):
            w = (c[0] - c[1]).normalized() * 0.075
            m.face([a - w, a + w, b + w, b - w], ACID)
        # Muendung an der Zangenspitze
        g = Vector((s * GUN_AT.x, GUN_AT.y, GUN_AT.z))
        m.lathe(g, (0, 0, 1), [(-1.0, 0.16, HULL2), (-0.75, 0.30, CLAW), (-0.15, 0.24, CLAW), (0, 0.17, CLAW), (-0.04, 0.12, ACID), (-0.10, 0, ACID)], 8)
        m.spike(g + Vector((s * 0.12, 0.12, -0.7)), g + Vector((-s * 0.25, 0.45, 0.45)), 0.13, CLAW, CLAW, 4)
        # Triebwerk
        j = Vector((s * FIGHTER_JET.x, FIGHTER_JET.y, FIGHTER_JET.z))
        m.lathe(j, (0, 0, -1), [(-1.0, 0.20, HULL2), (-0.6, 0.42, FLESH), (-0.1, 0.40, CLAW), (0, 0.34, CLAW), (-0.08, 0.28, ACID), (-0.16, 0, ACID)], 10)
        m.ball((s * 3.32, 0.18, 0.15), 0.17, ACID, 6, 4)


def alien_mother():
    """alienMother: Mutterschiff, 65 m breit, 41 hoch, 56 lang, Ursprung in der Mitte des Panzers, Maul nach +z. alienRing: Drehring, gleicher Ursprung, dreht um z."""
    m = Plain("alienMother", 0.03)
    n = 28
    # Panzer: breite Muschel, oben gerippt
    rows = [(-1.0, 0.0), (-0.93, 0.36), (-0.75, 0.66), (-0.45, 0.89), (-0.1, 1.0), (0.25, 0.97), (0.55, 0.82), (0.78, 0.58), (0.86, 0.42)]
    def at(j, k):
        t, r = rows[j]
        a = TAU * k / n
        up = math.sin(a)
        rib = 1.07 if k % 4 == 0 else 1.0
        return Vector((23 * r * math.cos(a) * rib, (8.5 if up > 0 else 5.0) * r * up * rib, 22 * t))
    for j in range(len(rows) - 1):
        for k in range(n):
            up = math.sin(TAU * (k + 0.5) / n)
            tone = HULL2 if up < -0.15 else FLESH if k % 4 == 0 and j % 2 else HULL if (j + k // 4) % 2 else mix(HULL, HULL2, 0.5)
            m.face([at(j, k), at(j, k + 1), at(j + 1, k + 1), at(j + 1, k)], tone)
            if up > 0.1 and k % 4 == 2 and 1 < j < 7:  # Reihen von Lichtern
                c = (at(j, k) + at(j, k + 1) + at(j + 1, k + 1) + at(j + 1, k)) / 4
                m.ball(c, (0.55, 0.45, 0.8), ACID, 6, 4)
    # Maul mit Zaehnen
    c = Vector((0, 0.8, 18.9))
    m.lathe(c, (0, 0, 1), [(-0.6, 9.8, HULL2), (1.2, 8.6, FLESH), (2.2, 6.9, HULL2), (0.8, 5.6, HULL2), (-1.0, 4.0, ACID), (-0.2, 2.4, ACID), (0.2, 0, HOT)], 20)
    for k in range(10):
        a = TAU * (k + 0.5) / 10
        e = Vector((math.cos(a), math.sin(a), 0))
        m.spike(c + e * 7.3 + Vector((0, 0, 1.6)), c + e * 3.6 + Vector((0, 0, 4.6)), 1.0, CLAW, CLAW, 5)
    # sechs Fangarme, nach vorn gebogen, mit Muendung
    for k in range(6):
        a = PI / 6 + PI / 3 * k
        e = Vector((math.cos(a), 0.46 * math.sin(a), 0))
        line = curve([e * 18 + Vector((0, 0, -6)), e * 28 + Vector((0, 0, 0)), e * 31 + Vector((0, 0, 13)), e * 25 + Vector((0, 0, 25)), e * 17 + Vector((0, 0, 33))], 3)
        count = len(line) - 1
        for i in range(count):
            m.tube(line[i:i + 2], [2.6 * (1 - i / count) + 0.5, 2.6 * (1 - (i + 1) / count) + 0.4], FLESH if i % 4 == 1 else HULL if i % 2 else HULL2, 7)
        m.ball(line[-1], 1.0, ACID, 8, 6)
        m.ball(line[5] + e.normalized() * 1.9, 0.9, ACID, 6, 4)
        m.spike(line[4], line[4] + e.normalized() * 7 + Vector((0, 0, -5)), 1.3, CLAW, CLAW, 5)
    # Kommandoturm mit Augen
    m.tube([(0, 6.5, -6), (0, 10.5, -7.5), (0, 13.5, -10), (0, 15.5, -14)], [4.6, 3.2, 2.2, 0.3], HULL, 10)
    for s in SIDES:
        m.ball((s * 1.5, 10.8, -4.9), (0.9, 1.2, 0.8), ACID, 8, 6)
        m.lathe((s * 9, 0.5, -17.0), (0, 0, -1), [(-3, 1.8, HULL2), (0, 3.6, FLESH), (3.0, 3.2, CLAW), (3.4, 2.6, CLAW), (2.6, 2.2, ACID), (2.0, 0, ACID)], 12)
    for k in range(5):  # Tentakel am Bauch
        x = -10 + 5 * k
        m.tube(curve([(x, -3.8, -3), (x * 1.1, -8, -5), (x * 1.0, -11, -10 - (k % 2) * 2)], 2), [1.0, 0.8, 0.6, 0.4, 0.1], HULL2 if k % 2 else FLESH, 6)
    r = Plain("alienRing", 0.03)
    n = 36
    for k in range(n):
        a, b = TAU * k / n, TAU * (k + 1) / n
        p = lambda q, x, z: Vector((x * math.cos(q), x * math.sin(q), z))
        line = [(26.6, -3.6), (29.0, -4.2), (29.6, -2.6), (27.2, -1.8)]
        for i in range(4):
            (r0, z0), (r1, z1) = line[i], line[(i + 1) % 4]
            r.face([p(a, r0, z0), p(b, r0, z0), p(b, r1, z1), p(a, r1, z1)], ACID if i in (1, 2) and k % 3 == 0 else FLESH if k % 6 == 0 else HULL if i < 2 else HULL2)
        if k % 6 == 0:
            r.spike(p(a, 28.4, -3), p(a + 0.12, 33.5, -5.5), 1.2, CLAW, CLAW, 5)


# ================================================================ Geschosse und Treffer

def shots():
    """botRocket 1.1 m lang, botPulse 1.3 m, alienBolt 2.4 m. Ursprung in der Mitte, Flug nach +z."""
    m = Plain("botRocket", 0.02)
    m.lathe((0, 0, 0), (0, 0, 1), [(-0.42, 0, COAL), (-0.46, 0.09, BRASS), (-0.36, 0.08, COAL), (-0.35, 0.13, RED), (-0.10, 0.145, BRASS), (-0.06, 0.145, CREAM), (0.22, 0.14, BRASS), (0.25, 0.135, RED), (0.45, 0.075, RED), (0.54, 0.02, HOT), (0.60, 0, HOT)], 12)
    m.lathe((0, 0, -0.44), (0, 0, -1), [(0, 0.07, HOT), (0.06, 0.085, HOT), (0.26, 0, HOT)], 8)
    for k in range(4):
        a = PI / 4 + PI / 2 * k
        e, w = Vector((math.cos(a), math.sin(a), 0)), Vector((-math.sin(a), math.cos(a), 0)) * 0.012
        fin = [(0.12, -0.10), (0.27, -0.34), (0.28, -0.48), (0.12, -0.36)]
        for s in SIDES:
            m.face([e * r + w * s + Vector((0, 0, z)) for r, z in fin], TEAL)
        m.face([e * 0.12 - w + Vector((0, 0, -0.10)), e * 0.12 + w + Vector((0, 0, -0.10)), e * 0.27 + w + Vector((0, 0, -0.34)), e * 0.27 - w + Vector((0, 0, -0.34))], BRASS)
    m = Plain("botPulse", 0.0)
    m.lathe((0, 0, 0), (0, 0, 1), [(-0.75, 0, GLOW), (-0.30, 0.09, GLOW), (0.15, 0.17, GLOW), (0.38, 0.12, FROST), (0.50, 0, FROST)], 8)
    for z, r in ((-0.05, 0.27), (-0.32, 0.19)):
        m.torus((0, 0, z), (0, 0, 1), r, 0.025, GLOW, 14, 4)
    m = Plain("alienBolt", 0.0)
    m.lathe((0, 0, 0), (0, 0, 1), [(-1.3, 0, FLESH), (-0.5, 0.12, ACID), (0.45, 0.20, ACID), (0.85, 0.12, HOT), (1.10, 0, HOT)], 7)
    for q in range(3):  # drei gewundene Schlieren
        line = [Vector(((0.10 + 0.20 * t) * math.cos(5 * t + TAU * q / 3), (0.10 + 0.20 * t) * math.sin(5 * t + TAU * q / 3), 0.65 - 1.7 * t)) for t in (k / 7 for k in range(8))]
        m.tube(line, [0.05, 0.07, 0.07, 0.06, 0.05, 0.04, 0.03, 0.005], FLESH, 4)


def blast():
    """spaceBoom: Explosionsstern, Radius rund 1.6, Ursprung in der Mitte. Schnell aufblaehen und drehen, dann schrumpfen."""
    m, rng = Plain("spaceBoom", 0.03), random.Random(5)
    orange, red = rgb(255, 150, 34), rgb(222, 58, 30)
    m.ball((0, 0, 0), 0.62, lambda d: HOT if noise3(d * 3) > -0.1 else orange, 12, 8)
    for k in range(26):  # gleichmaessig verteilte Zacken
        y = 1 - 2 * (k + 0.5) / 26
        a = k * 2.399963
        e = Vector((math.sqrt(1 - y * y) * math.cos(a), y, math.sqrt(1 - y * y) * math.sin(a)))
        m.spike(e * 0.35, e * rng.uniform(1.0, 1.65), rng.uniform(0.20, 0.34), HOT if k % 3 else orange, red if k % 2 else orange, 5)


# ================================================================ Ueberschall, Wolken

def shock():
    """shockCone: Machkegel, vorn offen, Radius 2.6 bei z 1.2 bis 10.5 hinten bei z -6.5, Ursprung = Flugzeugmitte. Duenne, zerrissene
    Nadeln mit Luecken statt Deckkraft. shockRing: flacher Ring um z, Aussenradius 1, zum Aufblaehen. Beide passen um das Flugzeug."""
    white, blue = rgb(244, 246, 250), rgb(186, 214, 232)
    m, n = Plain("shockCone", 0.0), 72
    at = lambda k, t: Vector(((2.6 + 7.9 * t) * math.cos(TAU * k / n), (2.6 + 7.9 * t) * math.sin(TAU * k / n), 1.2 - 7.7 * t - 0.35 * math.sin(PI * t)))
    for k in range(n):  # geschlossener schmaler Saum vorn
        m.face([at(k, 0), at(k + 1, 0), at(k + 1, 0.035), at(k, 0.035)], white)
    for j, (start, count, long, wide) in enumerate(((0.05, 60, 0.30, 0.42), (0.20, 84, 0.34, 0.34), (0.42, 110, 0.36, 0.26), (0.64, 130, 0.36, 0.20))):
        for k in range(count):  # duenne Nadeln, vorn und hinten spitz
            q, t0 = (k + 0.8 * noise_at(k, j)) * n / count, start + 0.13 * noise_at(k, j + 9)
            t1 = min(1.0, t0 + long * (0.35 + 0.65 * noise_at(k, j + 20)))
            w, tm = wide * (0.5 + 0.5 * noise_at(k, j + 30)), t0 + 0.35 * (t1 - t0)
            tone = mix(white, blue, tm)
            m.face([at(q, t0), at(q + w, tm), at(q, t1), at(q - w, tm)], tone)
    m, n = Plain("shockRing", 0.0), 64
    for k in range(n):
        a, b = TAU * k / n, TAU * (k + 1) / n
        p = lambda q, r, z: Vector((r * math.cos(q), r * math.sin(q), z))
        r0, r1 = 0.90 - 0.05 * noise_at(k, 4), 0.90 - 0.05 * noise_at((k + 1) % n, 4)
        for z in (0.02, -0.02):
            m.face([p(a, r0, 0), p(b, r1, 0), p(b, 0.96, z), p(a, 0.96, z)], [blue, blue, white, white])
            m.face([p(a, 0.96, z), p(b, 0.96, z), p(b, 1, 0), p(a, 1, 0)], white)


def clouds():
    """skyPuffA bis D: Wolkenballen 9 bis 17 m breit, Ursprung in der Mitte. cloudDeck: geschlossene Wolkendecke, Radius 110, y -7 bis 7.

    Wer in cloudDeck steckt, sieht ringsum nur weisse Innenflaechen (Shader zeichnet beidseitig): So verdeckt sie das Bild vollstaendig."""
    tones = rgb(176, 188, 214), rgb(246, 243, 240)
    def puff(name, lumps, seg, rings, seed):  # cloud() faerbt nach Metern, deshalb erst klein bauen
        k = 7.0
        cloud(name, [(tuple(v / k for v in c), r / k) for c, r in lumps], tones, seg, rings, seed)
        m = models[-1]
        m.faces = [([p * k for p in points], color) for points, color in m.faces]
    puff("skyPuffA", [((0, 0, 0), 3.4), ((4.2, -0.6, 0.6), 2.6), ((-4.0, -0.5, -0.4), 2.8), ((1.6, 1.9, -0.5), 2.5), ((-1.8, 1.6, 0.8), 2.3), ((6.6, -1.1, 0), 1.7), ((-6.5, -1.1, 0.4), 1.6), ((0.8, -0.8, 2.6), 2.1)], 12, 8, 3)
    puff("skyPuffB", [((0, 0, 0), 2.9), ((3.0, 0.5, -0.6), 2.4), ((-2.9, -0.2, 0.6), 2.2), ((0.6, 2.2, 0.2), 2.1), ((-0.4, -0.4, -2.4), 1.9), ((5.0, -0.5, 0.2), 1.5)], 12, 8, 7)
    puff("skyPuffC", [((0, 0, 0), 2.2), ((2.2, 0.3, 0.5), 1.8), ((-2.3, 0.1, -0.3), 1.9), ((0.1, 1.4, -0.2), 1.6)], 11, 7, 12)
    puff("skyPuffD", [((0, 0, 0), 1.9), ((2.9, 0.1, 0.3), 1.7), ((-2.9, 0.1, -0.2), 1.7), ((5.6, -0.1, 0), 1.3), ((-5.6, -0.1, 0.2), 1.3), ((7.6, -0.2, 0), 0.8), ((1.3, 0.9, -0.3), 1.4), ((-7.4, -0.2, 0), 0.8)], 10, 6, 19)
    m, last = Plain("cloudDeck", 0.008), 14
    def circle(j, side):
        out, count = [], 6 * j
        for k in range(count):
            r, a = 110 * j / last, TAU * (k + 0.5 * (j % 2)) / count
            if j < last:
                r, a = r + 3.4 * (noise_at(k + 90 * j, 2) - 0.5), a + 0.35 * (noise_at(k + 90 * j, 6) - 0.5) * TAU / count
            x, z = r * math.cos(a), r * math.sin(a)
            lump = 1.1 * noise3(Vector((x / 21, z / 21, 4 * side))) + 1.6 * (noise_at(k + 90 * j, 11 + side) - 0.5)
            out.append((a, Vector((x, 0 if j == last else side * (4.2 + 2.8 * max(-1, min(1, lump))) * (1 - (r / 110) ** 6), z))))
        return out
    for side in SIDES:
        tone = lambda p: mix(tones[0], tones[1], min(1, max(0, (p.y - 0.5) / 5 if side > 0 else 0.55 + p.y / 14)))
        rings_ = [circle(j, side) for j in range(1, last + 1)]
        middle = [p for _, p in rings_[0]]
        tris = [(Vector((0, side * 5, 0)), middle[k], middle[(k + 1) % 6]) for k in range(6)]
        for one, two in zip(rings_, rings_[1:]):
            tris += stitch(one, two)
        for tri in tris:
            m.face(tri, [tone(p) for p in tri])


# ================================================================ Schaeden am Flugzeug

def shards():
    """Truemmer in den Farben des Flugzeugs, Ursprung in der Mitte: A Fluegelspitze 3.4 m, B Rumpfblech 2.0 m, C Triebwerksring 1.6 m, D Strebe 1.3 m, E Leitflosse 2.0 m."""
    soot, ember = (34 / 255, 30 / 255, 32 / 255), rgb(255, 120, 40)
    navy = rgb(40, 62, 96)
    a = Plain("planeShardA", 0.05)
    n = 9
    top = lambda k: (-1.7 + 3.4 * k / n, 0.95 - 0.35 * k / n)
    for k in range(n):
        (x0, w0), (x1, w1) = top(k), top(k + 1)
        rag = lambda q: 0.30 * noise_at(q, 2) if q < 2 else 0
        tone = soot if k < 1 else mix(soot, CREAM, 0.45) if k < 3 else RED if k > 6 else CREAM
        t0, t1 = 0.15 - 0.012 * k, 0.15 - 0.012 * (k + 1)
        for s in SIDES:
            m0 = [(x0 + rag(k), 0, w0), (x1, 0, w1), (x1, s * t1, w1 * 0.3), (x0 + rag(k), s * t0, w0 * 0.3)]
            m1 = [(x0 + rag(k), s * t0, w0 * 0.3), (x1, s * t1, w1 * 0.3), (x1, 0, -w1), (x0 + rag(k), 0, -w0)]
            for quad in (m0, m1):
                a.face(quad, tone if s > 0 else mix(tone, navy, 0.7))
    a.face([(1.7, 0, 0.6), (2.0, 0, 0), (1.7, 0, -0.6), (1.7, 0.05, 0)], RED)
    for z in (-0.5, 0.1, 0.55):
        strut(a, (-1.6, 0, z), (-2.1 - 0.2 * z, 0.10 * z, z * 1.1), 0.035, STEEL)
        a.ball((-1.62, 0.02, z), 0.07, ember, 5, 4)
    b = Plain("planeShardB", 0.05)
    cols, rows = 7, 5
    def plate(i, j, lift=0.0):
        rim = i in (0, cols) or j in (0, rows)
        x, w = -1.0 + 2.0 * i / cols, 0.95 * (j / rows - 0.5) * 2 * 0.62
        k = noise_at(i * 9 + j, 6)
        x, w = x + (0.22 * (k - 0.5) if rim else 0), w + (0.20 * (k - 0.5) if rim else 0)
        return Vector((x, 1.15 * math.cos(w) - 1.0 + 0.16 * math.sin(2.5 * x) + lift, 1.15 * math.sin(w)))
    for i in range(cols):
        for j in range(rows):
            tone = CREAM if j > 1 else TEAL
            if i in (0, cols - 1) or j in (0, rows - 1):
                tone = mix(tone, soot, 0.55)
            b.face([plate(i, j), plate(i + 1, j), plate(i + 1, j + 1), plate(i, j + 1)], tone)
            b.face([plate(i, j, -0.05), plate(i + 1, j, -0.05), plate(i + 1, j + 1, -0.05), plate(i, j + 1, -0.05)], mix(STEEL, soot, 0.5))
    for i in (2, 5):
        b.tube([plate(i, j, -0.09) for j in range(rows + 1)], 0.05, BRASS, 5)
    c = Plain("planeShardC", 0.05)
    c.lathe((0, 0, 0), (0, 0, 1), [(-0.45, 0.70, BRASS), (-0.38, 0.80, BRASS), (-0.28, 0.80, CREAM), (0.10, 0.78, mix(CREAM, soot, 0.5)), (0.34, 0.74, soot)], 16)
    c.lathe((0, 0, 0), (0, 0, 1), [(-0.45, 0.70, COAL), (0.34, 0.66, soot)], 16)
    for k in range(16):
        q, w = TAU * k / 16, TAU * (k + 1) / 16
        r = 0.18 + 0.34 * noise_at(k, 3)
        c.face([(0.74 * math.cos(q), 0.74 * math.sin(q), 0.34), (0.74 * math.cos(w), 0.74 * math.sin(w), 0.34), (0.80 * math.cos(q), 0.80 * math.sin(q), 0.34 + r)], soot if k % 3 else ember)
    for k in range(3):
        q = TAU * k / 3
        strut(c, (0, 0, -0.1), (0.72 * math.cos(q), 0.72 * math.sin(q), -0.1), 0.05, STEEL)
    c.ball((0, 0, -0.1), 0.17, BRASS, 8, 6)
    d = Plain("planeShardD", 0.05)
    d.tube([(-0.65, 0.05, 0), (-0.1, -0.03, 0.05), (0.25, 0.05, 0), (0.62, 0.24, -0.10)], [0.075, 0.07, 0.065, 0.05], STEEL, 6)
    d.torus((-0.65, 0.05, 0), (0, 0, 1), 0.13, 0.05, BRASS, 10, 5)
    d.tube([(0.0, 0.0, 0.03), (0.10, -0.22, 0.10), (0.05, -0.45, 0.22)], 0.025, RED, 5)
    d.ball((0.64, 0.25, -0.10), 0.06, ember, 5, 4)
    e = Plain("planeShardE", 0.05)
    fin = [(-0.95, -0.62), (0.15, -0.80), (0.95, 0.10), (0.98, 0.52), (0.35, 0.62), (-0.55, 0.30), (-0.80, 0.02)]
    for s in SIDES:
        e.face([(x, s * 0.06, z) for x, z in fin[2:5]] + [(0.35, s * 0.06, -0.55)], RED)
        e.face([(0.35, s * 0.06, -0.55), (0.35, s * 0.06, 0.62)] + [(x, s * 0.06, z) for x, z in fin[5:]] + [(-0.95, s * 0.06, -0.62), (0.15, s * 0.06, -0.80)], CREAM)
    for k in range(len(fin)):
        (x0, z0), (x1, z1) = fin[k], fin[(k + 1) % len(fin)]
        e.face([(x0, -0.06, z0), (x1, -0.06, z1), (x1, 0.06, z1), (x0, 0.06, z0)], soot if k > 4 else BRASS)


def burning():
    """burnSmokeA bis C: dunkle Rauchballen 1.6 bis 2.4 m mit Glut, burnFlame: Flammenschweif 3 m nach -z ab Ursprung."""
    tones = rgb(38, 34, 42), rgb(112, 104, 112)
    sets = {"burnSmokeA": [((0, 0, 0), 0.75), ((0.65, 0.1, 0.2), 0.52), ((-0.6, 0.05, -0.2), 0.56), ((0.1, 0.55, 0.1), 0.5), ((0, -0.05, -0.65), 0.45)],
            "burnSmokeB": [((0, 0, 0), 0.62), ((0.5, 0.25, -0.2), 0.5), ((-0.5, 0.1, 0.25), 0.48), ((-0.1, -0.35, 0.3), 0.4)],
            "burnSmokeC": [((0, 0, 0), 0.55), ((0.40, 0.18, 0.1), 0.38), ((-0.38, -0.05, -0.1), 0.42)]}
    for q, (name, lumps) in enumerate(sets.items()):
        cloud(name, lumps, tones, 10, 7, 21 + q)
        m = models[-1]
        for i, (points, color) in enumerate(m.faces):  # Glutflecken von unten
            c = sum(points, Vector()) / len(points)
            if c.y < 0.12 and noise_at(i, 31 + q) > 0.74:
                m.faces[i] = (points, rgb(255, 128, 36) if noise_at(i, 5) > 0.25 else HOT)
    m = Plain("burnFlame", 0.0)
    rows = [(0, 0.30, HOT), (0.35, 0.46, HOT), (0.9, 0.42, rgb(255, 150, 34)), (1.6, 0.30, rgb(255, 118, 30)), (2.3, 0.16, rgb(222, 58, 30)), (3.0, 0.0, rgb(150, 40, 36))]
    n = 10
    def at(j, k):
        t, r, _ = rows[j]
        a = TAU * k / n + 0.5 * t
        q = r * (1 + (0.35 if k % 2 else -0.2) * min(1, t) + 0.2 * noise_at(k % n + 11 * j, 4))
        return Vector((q * math.cos(a) + 0.10 * math.sin(2.6 * t), q * math.sin(a) + 0.05 * t * t, -t - (0.22 * noise_at(k % n + 7 * j, 9) if 0 < j < 5 else 0)))
    for j in range(len(rows) - 1):
        for k in range(n):
            c0, c1 = rows[j][2], rows[j + 1][2]
            m.face([at(j, k), at(j, k + 1), at(j + 1, k + 1), at(j + 1, k)], [c0, c0, c1, c1])


def burns():
    """planeBurn0 und planeBurn1: Russ und glimmende Risse auf der Haut von plane, gleicher Ursprung wie plane. 0 = erste Treffer, 1 = zusaetzlich spaeter."""
    import struct as pack_

    data = open(os.path.join(HOME, "..", "Unity", "Assets", "Resources", "WorldModels.bytes"), "rb").read()
    count, spot = pack_.unpack_from("<i", data, 0)[0], 4
    for _ in range(count):
        name = data[spot:spot + 16].rstrip(b"\0").decode("ascii")
        n, k = pack_.unpack_from("<ii", data, spot + 16)
        if name == "plane":
            points = [Vector(pack_.unpack_from("<3f", data, spot + 24 + 16 * i)) for i in range(n)]
            flat = pack_.unpack_from("<%di" % k, data, spot + 24 + 16 * n)
            break
        spot += 24 + 16 * n + 4 * k
    tree = beast_forms.BVHTree.FromPolygons(points, [flat[i:i + 3] for i in range(0, k, 3)])
    up, down = Vector((0, -1, 0)), Vector((0, 1, 0))
    soot, dark = rgb(26, 23, 27), rgb(62, 54, 56)
    hits = (("planeBurn0", [((-4.4, 4, 0.1), up, 0.75), ((-2.9, 4, -0.4), up, 0.70), ((0.55, 4, -2.9), up, 0.62), ((4, 0.35, 2.4), Vector((-1, 0, 0)), 0.55), ((-4, 0.2, -3.4), Vector((1, 0, 0)), 0.60)]),
            ("planeBurn1", [((5.0, 4, -0.1), up, 0.75), ((3.2, 4, 0.5), up, 0.68), ((-0.4, 4, 0.1), up, 0.66), ((-4, 0.4, 1.2), Vector((1, 0, 0)), 0.60), ((-5.6, 4, -0.2), up, 0.50), ((3.3, -4, -0.2), down, 0.7), ((-0.2, -4, 1.4), down, 0.8), ((0.3, 4, 4.6), up, 0.42), ((-1.4, 4, -5.3), up, 0.45)]))
    for name, marks in hits:
        m = Plain(name, 0.0)
        for q, (start, aim, r) in enumerate(marks):
            start, aim = Vector(start), Vector(aim)
            u = aim.cross(Vector((0, 0, 1))).normalized()
            w = aim.cross(u)
            rays, rings_ = 14, 4
            grid = []
            for j in range(rings_ + 1):
                row = []
                for k in range(rays):
                    a = TAU * k / rays
                    rim = r * j / rings_ * (1 + 0.5 * (noise_at(k + 31 * q, 5) - 0.4) * j / rings_)
                    p = tree.ray_cast(start + u * math.cos(a) * rim + w * math.sin(a) * rim * 1.35, aim, 9)
                    if p[0] is None:
                        row.append(None)
                        continue
                    normal = p[1] if p[1].dot(aim) < 0 else -p[1]
                    row.append(p[0] + (normal - aim).normalized() * 0.022)
                grid.append(row)
            deep = lambda p: p.dot(aim)
            for j in range(rings_):
                for k in range(rays):
                    quad = [grid[j][k], grid[j][(k + 1) % rays], grid[j + 1][(k + 1) % rays], grid[j + 1][k]]
                    if any(p is None for p in quad) or max(map(deep, quad)) - min(map(deep, quad)) > 0.45:
                        continue
                    if j == rings_ - 1 and noise_at(k + 17 * q, 12) < 0.35:
                        continue
                    glow = j < 3 and noise_at(k + 14 * j + 60 * q, 8) > (0.55, 0.80, 0.90)[j]
                    m.face(quad[1:] if j == 0 else quad, rgb(255, 128, 36) if glow else mix(soot, dark, j / rings_))


def whole_plane():
    """planeWhole: das heile Flugzeug fuer Start und Flug, deckungsgleich mit plane bis auf die Schaeden."""
    import world_sites

    models.append(world_sites.plane(True))


def sacrifice():
    """Opfer des Roboters (verbrannter Arm, Risse, Kanone, Strahl, Brandloch im Mutterschiff) und Biomplanet, siehe intro_forms.py."""
    import intro_forms

    models.extend(intro_forms.build(next(m.faces for m in models if m.name == "alienMother")))


# ================================================================ Bau und Export

for make in (pad, land, field, lamps, tower, hangar, gantry, rocket, dish, tanks, alien_fighter, alien_mother, shots, blast, shock, clouds, shards, burning, burns, whole_plane, sacrifice):
    make()

if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    target = args[0] if args else os.path.join(HOME, "..", "Unity", "Assets", "Resources", "SpaceportModels.bytes")
    built = [m.build() for m in models]
    lumen.save(target, built)
