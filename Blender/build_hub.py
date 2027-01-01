"""Baut Hub, Strassen, Schilder, Schrift, Flughafenzaun und verbeulte Wagen der Stadt: Unity/Assets/Resources/HubModels.bytes.

blender --background --factory-startup --python-exit-code 3 --python Blender/build_hub.py
Optional hinter "--": anderer Zielpfad.

Lageplan und Masse: mds/STADTPLAN.md. Formen und Farben kommen aus build_city_life.py (und damit aus build_planet.py und
build_highway.py), die Wagen aus build_vehicles.py in eigenem Namensraum.
x = rechts, y = oben, z = vorne, Meter. Ursprung am Boden in der Mitte, wenn nichts anderes dabeisteht. Schauseite +z, dort liegt
fuer den Betrachter +x links. Fahrbahnen liegen mit der Oberkante auf y = TOP und sind ueberfahrbar.
Bodenbilder und Schilder entstehen mit paint: Alle Flaechen liegen nebeneinander, nichts kann flimmern.
"""
import os

HOME = os.path.dirname(os.path.abspath(__file__))
import sys

sys.dont_write_bytecode = True
sys.path.append(HOME)
with open(os.path.join(HOME, "build_city_life.py"), encoding="utf-8") as life:
    exec(compile(life.read().split("# ================================================================ Bau und Export")[0], "build_city_life.py", "exec"))

del models[:]
FAR = False

TOP = 0.03  # Oberkante der Fahrbahnen
POLISH = mix(ASPHALT, WINE, 0.22)  # Belag der Allee
# Hub: halbe Laenge in x und z, Kreuzung, Parkbuchten (Mitte und Groesse), Seitenstrassen
HUB_X, HUB_Z, CROSS_X, CROSS_Z = 27.0, 22.0, 8.3, 4.5
BAY_X, BAY_LONG, BAY_WIDE = 13.75, 5.5, 3.2
BAYS = (-19.4, -16.2, -13.0, -9.8, -6.6, 7.1, 10.3, 13.5, 16.7, 19.9)  # Mitten in z
FREE_BAYS = (-13.0, 13.5)  # bleiben frei fuer ankommende Wagen, Goldrand
SIDE_0, SIDE_1 = 17.5, 26.5
# Gelenk der herabhaengenden Stossstange (beatBumper) an jedem Wagen
BUMPER_AT = {"beatCar": (0.76, 0.48, 1.82), "beatVan": (0.80, 0.50, 1.99), "beatLittle": (0.80, 0.49, 1.92)}


# ================================================================ Boden

def lay(m, shapes, box, y=TOP):
    """Legt ein Bild aus paint flach auf den Boden, u = x, v = z."""
    hang(m, paint(shapes, box), lambda u, v: (u, y, v))


def arrow2(u, v, turn, long, wide, tone):
    """Gerader Pfeil ab (u, v). turn 0 zeigt nach +v, PI / 2 nach +u."""
    e, w = (math.sin(turn), math.cos(turn)), (math.cos(turn), -math.sin(turn))
    at = lambda a, b: (u + e[0] * a + w[0] * b, v + e[1] * a + w[1] * b)
    head = wide * 3.2
    return [([at(0, -wide / 2), at(long - head, -wide / 2), at(long - head, wide / 2), at(0, wide / 2)], tone),
            ([at(long - head, -head * 0.62), at(long, 0), at(long - head, head * 0.62)], tone)]


def bend2(u, v, way, side, tone, w=0.17):
    """Abbiegepfeil: laeuft nach way * v und biegt nach side * u ab."""
    at = lambda a, b: (u + side * a, v + way * b)
    return [([at(-w / 2, 0), at(w / 2, 0), at(w / 2, 1.5), at(-w / 2, 1.5 + w)], tone), ([at(-w / 2, 1.5 + w), at(w / 2, 1.5), at(0.42, 1.95 - w / 2), at(0.34, 1.95 + w / 2)], tone),
            ([at(0.34, 1.60), at(0.95, 1.95), at(0.34, 2.30)], tone)]


def hub_plaza():
    """Kreuzung mit Parkbuchten, Ursprung in der Hubmitte. x -27 bis 27, z -22 bis 22, Rand auf 0 abgeschraegt (an den Anschluessen senkrecht)."""
    m, rim = Plain("hubPlaza", 0.02), 0.25
    x1, z1 = HUB_X - rim, HUB_Z - rim
    m.face([(-x1, 0.012, -z1), (x1, 0.012, -z1), (x1, 0.012, z1), (-x1, 0.012, z1)], POLISH)  # Traeger, damit an Naehten nichts durchblitzt
    # Allee und Kreuzung
    heart = mix(ASPHALT, WINE, 0.42)
    shapes = [box2(-9, -23, 9, 23, POLISH), box2(-9, -CROSS_Z, 9, CROSS_Z, heart)]
    for g in SIDES:
        for z0, z2 in ((-23, -CROSS_Z), (CROSS_Z, 23)):
            shapes.append(box2(min(g * 0.08, g * 0.22), z0, max(g * 0.08, g * 0.22), z2, GOLD))
            shapes.append(box2(min(g * 5.56, g * 5.72), z0, max(g * 5.56, g * 5.72), z2, PAINT))
        for z0, z2 in ((-21, -16), (-11, -6.2), (9, 14), (19, 23)):  # Takt der Allee
            shapes.append(box2(min(g * 2.93, g * 3.07), z0, max(g * 2.93, g * 3.07), z2, PAINT))
    for z in (-CROSS_Z, CROSS_Z):  # Goldrahmen der Kreuzung
        shapes.append(box2(-9, z - 0.07, 9, z + 0.07, GOLD))
    shapes += [box2(0.34, -5.35, 5.44, -4.95, PAINT), box2(-5.44, 4.95, -0.34, 5.35, PAINT)]  # Haltelinien, Rechtsverkehr
    for g in SIDES:  # rechts x > 0 nach +z, links x < 0 nach -z
        for u in (1.5, 4.3):
            shapes += arrow2(g * u, -g * 14.6, 0 if g > 0 else PI, 2.7, 0.17, PAINT)
        shapes += bend2(g * 6.75, -g * 9.2, g, g, PAINT)  # Abbiegen nur nach rechts
        shapes += bend2(g * 6.75, -g * 16.2, g, g, PAINT)
    n = 24  # Rosette
    ring = lambda k, r: (r * math.sin(TAU * k / n), r * math.cos(TAU * k / n))
    for r0, r1, tones in ((3.35, 3.05, (GOLD, GOLD)), (2.90, 1.35, (WINE, mix(ROSE, PLAZA, 0.35))), (1.35, 1.15, (GOLD, GOLD))):
        for k in range(n):
            shapes.append(([ring(k, r0), ring(k + 1, r0), ring(k + 1, r1), ring(k, r1)], tones[k % 2]))
    shapes.append(dot(0, 0, 1.15, NIGHT, n))
    shapes += star2(0, 0, 0.95, GOLD)
    lay(m, shapes, (-CROSS_X, -z1, CROSS_X, z1))
    for s in SIDES:
        box_ = lambda x0, x2: (min(s * x0, s * x2), max(s * x0, s * x2))
        # Arm der Kreuzung bis zum Anschluss der Armstrasse
        a, b = box_(CROSS_X, HUB_X)
        shapes = [box2(-30, -5, 30, 5, POLISH)]
        for k in range(5):
            u, w = box_(11.9 + 3.2 * k, 13.6 + 3.2 * k)
            shapes.append(box2(u, -0.07, w, 0.07, GOLD))
        u, w = box_(11.0, 11.4)
        shapes.append(box2(u, *((0.25, w, 4.2) if s > 0 else (-4.2, w, -0.25)), PAINT))  # Querverkehr wartet bei x = 11
        shapes += arrow2(s * 15.6, s * 2.2, -s * PI / 2, 2.4, 0.17, PAINT) + arrow2(s * 12.6, -s * 2.2, s * PI / 2, 2.4, 0.17, PAINT)
        lay(m, shapes, (a, -CROSS_Z, b, CROSS_Z))
        for g in SIDES:
            z0, z2 = min(g * CROSS_Z, g * z1), max(g * CROSS_Z, g * z1)
            # Marmorstreifen zwischen Allee und Buchten
            a, b = box_(CROSS_X, 11.0)
            shapes, rows = [box2(-30, -30, 30, 30, GOLD)], 8
            for q in range(rows):
                for c in range(2):
                    u0, u1 = a + 0.14 + (b - a - 0.28) * c / 2, a + 0.14 + (b - a - 0.28) * (c + 1) / 2
                    v0, v1 = z0 + 0.14 + (z2 - z0 - 0.28) * q / rows, z0 + 0.14 + (z2 - z0 - 0.28) * (q + 1) / rows
                    tone = mix(PLAZA, MARBLE, 0.72 if (q + c) % 2 else 0.30)
                    shapes.append(box2(u0, v0, u1, v1, fade(tone, mix(tone, WHITE, 0.28), v0, v1)))
            lay(m, shapes, (a, z0, b, z2))
            # Buchten: dunkler Belag, weisse Linien, mittlere mit Goldrand und Krone
            a, b = box_(11.0, SIDE_0)
            slots = [z for z in BAYS if z * g > 0]
            lot, x0, x2 = mix(POLISH, PLUM, 0.30), *box_(11.0, BAY_X + BAY_LONG / 2)
            shapes = [box2(-30, -30, 30, 30, POLISH), box2(x0, min(slots) - BAY_WIDE / 2, x2, max(slots) + BAY_WIDE / 2, lot)]
            for z in [min(slots) - BAY_WIDE / 2] + [z + BAY_WIDE / 2 for z in slots]:
                shapes.append(box2(x0, z - 0.07, x2, z + 0.07, PAINT))
            u, w = box_(11.0, 11.14)
            shapes.append(box2(u, min(slots) - BAY_WIDE / 2 - 0.07, w, max(slots) + BAY_WIDE / 2 + 0.07, PAINT))
            for z in slots:
                if z in FREE_BAYS:
                    lo, hi = z - BAY_WIDE / 2, z + BAY_WIDE / 2
                    shapes += [box2(x0, lo - 0.10, x2, hi + 0.10, GOLD), box2(x0 + 0.20, lo + 0.10, x2 - 0.20, hi - 0.10, mix(lot, WINE, 0.45))]
                    u = s * BAY_X
                    for part, tone in crown2(0, 0, 0.62, GOLD, HOT):  # steht fuer einfahrende Wagen aufrecht
                        shapes.append(([(u - s * (q - 0.25), z + s * p) for p, q in part], tone))
                else:
                    u, w = box_(11.55, 11.75)
                    shapes.append(box2(u, z - 0.85, w, z + 0.85, DEEPGOLD))  # Anschlag vor der Nase, nur gemalt
            u, w = box_(SIDE_0 - 0.14, SIDE_0)
            shapes.append(box2(u, -30, w, 30, PAINT))
            for z in slots:  # Einfahrten unterbrechen die Randlinie
                shapes.append(box2(u, z - 1.25, w, z + 1.25, POLISH))
            lay(m, shapes, (a, z0, b, z2))
            # Seitenstrasse, rechts faehrt man
            a, b = box_(SIDE_0, SIDE_1)
            shapes = [box2(-30, -30, 30, 30, POLISH)]
            for k in range(4):
                v = g * (6.9 + 3.9 * k)
                shapes.append(box2(s * 22 - 0.07, min(v, v + g * 2.2), s * 22 + 0.07, max(v, v + g * 2.2), GOLD))
            for x, way in ((24.2, 1), (19.8, -1)) if s > 0 else ((-19.8, 1), (-24.2, -1)):
                shapes += arrow2(x, g * 13.5 - way * 1.2, 0 if way > 0 else PI, 2.4, 0.17, PAINT)
                if way * g < 0:  # laeuft auf die Kreuzung zu: Wartezaehne
                    for k in range(6):
                        u = x + (-1.75 + 0.7 * k)
                        shapes.append(([(u - 0.24, g * 5.5), (u + 0.24, g * 5.5), (u, g * 4.9)], PAINT))
            lay(m, shapes, (a, z0, b, z2))
            # Bordband aussen mit Lichtpunkten
            a, b = box_(SIDE_1, x1)
            shapes = [box2(-30, -30, 30, 30, MARBLE)] + [box2(a + 0.06, g * (6.6 + 3.4 * k) - 0.3, b - 0.06, g * (6.6 + 3.4 * k) + 0.3, HOT) for k in range(5)]
            lay(m, shapes, (a, z0, b, z2))
    # Schraeger Rand. Wo Strassen anschliessen, bleibt die Oberkante bis aussen auf TOP
    def edge(p, q, r, t, open_):
        """p, q aussen, r, t innen (jeweils x, z)."""
        h = TOP if open_ else 0
        m.face([(p[0], h, p[1]), (q[0], h, q[1]), (t[0], TOP, t[1]), (r[0], TOP, r[1])], POLISH if open_ else MARBLE)
        if open_:
            m.face([(p[0], 0, p[1]), (q[0], 0, q[1]), (q[0], TOP, q[1]), (p[0], TOP, p[1])], POLISH)
    for g in SIDES:
        for a, b in zip((-x1, -SIDE_1, -SIDE_0, SIDE_0, SIDE_1), (-SIDE_1, -SIDE_0, SIDE_0, SIDE_1, x1)):
            edge((a if abs(a) < x1 else math.copysign(HUB_X, a), g * HUB_Z), (b if abs(b) < x1 else math.copysign(HUB_X, b), g * HUB_Z), (a, g * z1), (b, g * z1), g > 0 and SIDE_0 <= abs(a) <= SIDE_1 and SIDE_0 <= abs(b) <= SIDE_1 and a * b > 0)
        for s in SIDES:
            edge((s * HUB_X, g * CROSS_Z), (s * HUB_X, g * HUB_Z), (s * x1, g * CROSS_Z), (s * x1, g * z1), False)
            m.face([(s * HUB_X, 0, g * CROSS_Z), (s * x1, TOP, g * CROSS_Z), (s * HUB_X, TOP, g * CROSS_Z)], MARBLE)
    for s in SIDES:
        m.face([(s * HUB_X, 0, -CROSS_Z), (s * HUB_X, 0, CROSS_Z), (s * HUB_X, TOP, CROSS_Z), (s * HUB_X, TOP, -CROSS_Z)], POLISH)


def roadway(m, long, dashes):
    """Fahrbahn x -4.5 bis 4.5 ab z = 0: Gold in der Mitte, Randlinien, flaches Marmorband mit Lichtpunkten."""
    flat_ = lambda x0, x1, z0, z1, tone, y=TOP: m.face([(x0, y, z0), (x1, y, z0), (x1, y, z1), (x0, y, z1)], tone)
    cuts = [-4.25, -3.98, -3.86, -0.07, 0.07, 3.86, 3.98, 4.25]
    for i, (a, b) in enumerate(zip(cuts, cuts[1:])):
        if i == 3:
            at = [0] + [v for pair in dashes for v in pair] + [long]
            for k, (c, d) in enumerate(zip(at, at[1:])):
                flat_(a, b, c, d, GOLD if k % 2 else POLISH)
        else:
            flat_(a, b, 0, long, PAINT if i in (1, 5) else POLISH)
    lights = [v for k in range(round(long / 3)) for v in (long / round(long / 3) * (k + 0.5) - 0.22, long / round(long / 3) * (k + 0.5) + 0.22)]
    for s in SIDES:
        m.face([(s * 4.25, TOP, 0), (s * 4.25, TOP, long), (s * 4.25, 0.045, long), (s * 4.25, 0.045, 0)], DEEPGOLD)
        at = [0] + lights + [long]
        for k, (c, d) in enumerate(zip(at, at[1:])):
            flat_(*sorted((s * 4.25, s * 4.42)), c, d, HOT if k % 2 else MARBLE, 0.045)


def city_road():
    """Strassenstueck, z 0 bis 12, aneinanderreihbar."""
    m = Plain("cityRoad", 0.012)
    roadway(m, 12.0, ((1.5, 4.5), (7.5, 10.5)))
    for s in SIDES:  # ueberfahrbare Kante
        m.face([(s * 4.42, 0.045, 0), (s * 4.42, 0.045, 12), (s * 4.5, 0, 12), (s * 4.5, 0, 0)], mix(MARBLE, PLUM, 0.15))
    for z in (0, 12):
        m.face([(-4.42, 0, z), (4.42, 0, z), (4.42, TOP, z), (-4.42, TOP, z)], POLISH)  # in der Farbe des Belags, sonst blitzt die Naht


def arena_road():
    """Damm zur Arena, z 0 bis 14, Unterkante -1.2, Gelaender 1.1 hoch bei x = +-5.25."""
    m, long, low = Plain("arenaRoad", 0.02), 14.0, -1.2
    roadway(m, long, ((1.5, 4.5), (9.5, 12.5)))
    side, deep = mix(MARBLE, PLUM, 0.25), mix(MARBLE, PLUM, 0.55)
    for s in SIDES:
        line = [(4.42, 0.045, MARBLE), (5.5, 0.045, GOLD), (5.5, -0.10, side), (5.38, -0.16, side), (5.38, -1.02, GOLD), (5.5, -1.08, GOLD), (5.5, low, deep), (0, low, deep)]
        for (xa, ya, tone), (xb, yb, _) in zip(line, line[1:]):
            m.face([(s * xa, ya, 0), (s * xa, ya, long), (s * xb, yb, long), (s * xb, yb, 0)], tone)
        for z in (0, long):
            m.face([(0, TOP, z), (s * 4.25, TOP, z)] + [(s * x, y, z) for x, y, _ in line], POLISH)
        for k in range(4):  # Lichtfelder in der Flanke
            z = 1.75 + 3.5 * k
            m.face([(s * 5.41, -0.86, z - 1.2), (s * 5.41, -0.86, z + 1.2), (s * 5.41, -0.32, z + 1.2), (s * 5.41, -0.32, z - 1.2)], GOLD)
            m.face([(s * 5.45, -0.78, z - 1.1), (s * 5.45, -0.78, z + 1.1), (s * 5.45, -0.40, z + 1.1), (s * 5.45, -0.40, z - 1.1)], HOT)
        for y, h, w, tone in ((1.055, 0.09, 0.14, GOLD), (0.56, 0.05, 0.06, DEEPGOLD), (0.20, 0.05, 0.06, DEEPGOLD)):
            m.block((s * 5.25, y, long / 2), (w, h, long), tone, floor=True)
        for k in range(7):
            z = 1.0 + 2.0 * k
            m.prism(rect(s * 5.25, z, 0.13, 0.13), rect(s * 5.25, z, 0.10, 0.10), 0.045, 1.02, MARBLE, MARBLE)
            m.ball((s * 5.25, 1.17, z), 0.11, HOT if k % 2 else GOLD, 6, 4)
            for q in (-0.66, -0.33, 0.33, 0.66):
                m.face([(s * 5.25, 0.045, z + q - 0.03), (s * 5.25, 0.045, z + q + 0.03), (s * 5.25, 1.02, z + q + 0.03), (s * 5.25, 1.02, z + q - 0.03)], GOLD)


def lift_court():
    """Vorplatz des Aufzugs, x -5.5 bis 5.5, z -3.5 bis 3.5. Leuchtpfeile nach +z, das Goldfeld z -0.5 bis 3.2 gehoert dem Tuersteher."""
    m = Plain("liftCourt", 0.0)
    x1, z1, dark = 5.3, 3.3, mix(NIGHT, INK, 0.45)
    shapes = [box2(-9, -9, 9, 9, GOLD)]
    for i in range(6):
        for j in range(4):
            u0, u1, v0, v1 = -x1 + 0.10 + (2 * x1 - 0.2) * i / 6, -x1 + 0.10 + (2 * x1 - 0.2) * (i + 1) / 6, -z1 + 0.10 + (2 * z1 - 0.2) * j / 4, -z1 + 0.10 + (2 * z1 - 0.2) * (j + 1) / 4
            tone = mix(dark, PLUM, 0.35) if (i + j) % 2 else dark
            shapes.append(box2(u0, v0, u1, v1, fade(tone, mix(tone, OCEAN, 0.4), v0, v1)))
    shapes += [box2(-1.55, -0.5, 1.55, 3.2, GOLD), box2(-1.47, -0.42, 1.47, 3.12, mix(WINE, INK, 0.35))]
    for u, count in ((0, 2), (-3.5, 4), (3.5, 4)):
        for k in range(count):
            v = -2.9 + 1.05 * k if u == 0 else -2.7 + 1.5 * k
            for q in SIDES:  # Winkelpfeil aus zwei Schenkeln
                shapes.append(([(u, v + 0.62), (u, v + 0.34), (u + q * 0.55, v - 0.05), (u + q * 0.55, v + 0.23)], GLOW if u else HOT))
    hang(m, paint(shapes, (-x1, -z1, x1, z1)), lambda u, v: (u, TOP, v))
    inner, outer = [(-x1, -z1), (x1, -z1), (x1, z1), (-x1, z1)], [(-5.5, -3.5), (5.5, -3.5), (5.5, 3.5), (-5.5, 3.5)]
    for k in range(4):
        a, b, c, d = outer[k], outer[(k + 1) % 4], inner[(k + 1) % 4], inner[k]
        m.face([(a[0], 0, a[1]), (b[0], 0, b[1]), (c[0], TOP, c[1]), (d[0], TOP, d[1])], MARBLE)


# ================================================================ Laterne, Schilderbruecke, Wegweiser

def city_lamp_post():
    """Strassenlaterne, 5 m hoch, Arm nach +x, Lichtpunkt genau (1.4, 4.7, 0)."""
    m = Plain("cityLamp", 0.02)
    m.turned((0, 0, 0), [(0, 0.24, MARBLE), (0.34, 0.20, GOLD), (0.44, 0.10, GOLD), (0.50, 0.075, NIGHT), (2.50, 0.065, GOLD), (2.60, 0.065, NIGHT), (4.20, 0.050, GOLD), (4.28, 0.050, GOLD)], 8)
    line = [(0, 4.24, 0), (0.05, 4.62, 0), (0.30, 4.90, 0), (0.75, 4.97, 0), (1.18, 4.93, 0)]
    m.tube(line, [0.048, 0.046, 0.043, 0.040, 0.040], GOLD, 6)
    m.tube([(0.02, 3.70, 0), (0.40, 4.20, 0), (0.62, 4.93, 0)], 0.018, GOLD, 4)
    m.ball((0, 4.36, 0), 0.085, HOT, 6, 4)
    # Flacher Kopf: Goldschale, darunter die Leuchtflaeche um den Lichtpunkt
    at = lambda k, r, y, f=0.62: (1.40 + r * math.cos(TAU * k / 12), y, r * f * math.sin(TAU * k / 12))
    for (r0, y0, t), (r1, y1, _) in zip([(0.40, 4.74, GOLD), (0.43, 4.80, NIGHT), (0.34, 4.92, NIGHT), (0.10, 5.00, GOLD), (0.0, 5.0, GOLD)], [(0.43, 4.80, 0), (0.34, 4.92, 0), (0.10, 5.00, 0), (0.0, 5.0, 0)]):
        for k in range(12):
            m.face([at(k, r0, y0), at(k + 1, r0, y0), at(k + 1, r1, y1), at(k, r1, y1)], t)
    for (r0, y0), (r1, y1) in (((0.40, 4.74), (0.24, 4.70)), ((0.24, 4.70), (0.0, 4.69))):
        for k in range(12):
            m.face([at(k, r0, y0), at(k + 1, r0, y0), at(k + 1, r1, y1), at(k, r1, y1)], HOT)


def panel(m, x0, x1, y0, y1, z, back=None, glow=HOT, edge=0.07):
    """Leere Tafel: Nachtblau auf z (und auf back), Goldrahmen, Lichtkante oben und unten."""
    far = -z if back is None else back
    tone = mix(NIGHT, INK, 0.45)
    for f, way in ((z, 1), (far, -1)):
        shapes = [box2(x0, y0, x1, y1, GOLD), box2(x0 + edge, y0 + edge, x1 - edge, y1 - edge, fade(tone, NIGHT, y0, y1))]
        hang(m, paint(shapes, (x0, y0, x1, y1)), lambda u, v: (u, v, f))
    for y, h in ((y0, -1), (y1, 1)):
        m.face([(x0, y, far), (x1, y, far), (x1, y, z), (x0, y, z)], glow)
        m.block(((x0 + x1) / 2, y + h * 0.025, (z + far) / 2), (x1 - x0, 0.05, abs(z - far) * 0.6), glow, floor=True)
    for x in (x0, x1):
        m.face([(x, y0, far), (x, y0, z), (x, y1, z), (x, y1, far)], GOLD)


def hub_gantry():
    """Schilderbruecke: Pfeiler x +-9.6, vier leere Tafeln 4.4 x 1.5 mit Mitten x -6.9, -2.3, 2.3, 6.9 auf y 6.6, Front z 0.16. Darunter 5.6 m frei."""
    m = Plain("hubGantry", 0.02)
    for s in SIDES:
        m.turned((s * 9.6, 0, 0), [(0, 0.25, GOLD), (0.10, 0.25, MARBLE), (0.95, 0.25, GOLD), (1.05, 0.20, NIGHT), (5.50, 0.18, GOLD), (5.65, 0.24, GOLD), (7.45, 0.20, GOLD), (7.60, 0.25, HOT), (7.90, 0.18, GOLD), (8.15, 0, GOLD)], 12)
        m.tube([(s * 9.55, 4.7, -0.10), (s * 9.2, 5.45, -0.10), (s * 8.4, 5.72, -0.10)], 0.07, GOLD, 6)
    for y in (5.70, 7.50):  # Traeger hinter den Tafeln
        m.block((0, y, -0.14), (19.2, 0.18, 0.18), GOLD, floor=True)
    for k in range(5):
        x = -9.2 + 4.6 * k
        m.block((x, 6.6, -0.14), (0.12, 1.66, 0.12), DEEPGOLD)
    for x in (-6.9, -2.3, 2.3, 6.9):
        panel(m, x - 2.2, x + 2.2, 5.85, 7.35, 0.16, -0.04)
    m.block((0, 7.67, -0.14), (18.7, 0.06, 0.10), GLOW, floor=True)
    city_emblem(m, (0, 7.92, -0.14), (1, 0, 0), (0, 1, 0), 0.34, 2, GOLD)


def hub_sign():
    """Wegweiser: Mast 3.4 hoch, leere Tafel 2.8 x 0.8 auf y 2.7, beidseitig, Fronten z +-0.10."""
    m = Plain("hubSign", 0.02)
    m.turned((0, 0, 0), [(0, 0.20, GOLD), (0.06, 0.20, MARBLE), (0.24, 0.15, GOLD), (0.32, 0.065, NIGHT), (2.20, 0.060, GOLD), (3.18, 0.060, GOLD), (3.20, 0.11, HOT), (3.32, 0.09, GOLD), (3.40, 0, GOLD)], 8)
    panel(m, -1.4, 1.4, 2.3, 3.1, 0.10)


def lift_sign():
    """Kragarmschild am Aufzug: Mast im Ursprung (4.8 hoch), Tafel x -2.8 bis -0.2, y 3.0 bis 4.6, z +-0.09, auf beiden Seiten gleich.

    Oben sauberes Auto mit Funkeln (y 3.9 bis 4.5), unten ist y 3.1 bis 3.8 leer fuer den Text."""
    m = Plain("liftSign", 0.0)
    m.turned((0, 0, 0), [(0, 0.24, COAL), (0.05, 0.22, GOLD), (0.10, 0.12, NIGHT), (2.90, 0.12, GOLD), (2.98, 0.12, NIGHT), (4.62, 0.12, GOLD), (4.70, 0.12, HOT), (4.80, 0, HOT)], 8)
    for y in (3.25, 4.35):
        m.block((-0.14, y, 0), (0.18, 0.12, 0.10), GOLD, floor=True)
    x0, x1, y0, y1, z, mid = -2.8, -0.2, 3.0, 4.6, 0.09, -1.5
    glass = mix(NIGHT, INK, 0.62)
    shapes = [box2(-2, 2, 2, 5, HOT), box2(-1.25, y0 + 0.05, 1.25, y1 - 0.05, fade(glass, mix(NIGHT, OCEAN, 0.35), 3.2, 4.6))]
    shapes += [box2(-1.15, 3.845, 1.15, 3.86, GLOW)]
    shapes += [(points[::2] if len(points) > 9 else points, tone) for points, tone in side_car(0, 3.90, 0.56, rgb(58, 170, 240))[1:]]  # halb so viele Ecken an den Raedern
    for u, v, r in ((-0.92, 4.28, 0.18), (0.92, 4.30, 0.16)):
        shapes += spark(u, v, r, WHITE)
    for way in (1, -1):
        hang(m, paint(shapes, (-1.3, y0, 1.3, y1)), lambda u, v: (mid - way * u, v, way * z))
    for a, b in (((x0, y0), (x1, y0)), ((x1, y0), (x1, y1)), ((x1, y1), (x0, y1)), ((x0, y1), (x0, y0))):  # umlaufende Lichtkante
        m.face([(*a, -z), (*b, -z), (*b, z), (*a, z)], HOT)


# ================================================================ Schrift

BOLD, SLIM = 0.20, 0.18  # Strichstaerke senkrecht und waagerecht


def arc2(u, v, ru, rv, a0, a1, n):
    """Bogen in Grad, aussen ru und rv, 0 = rechts, 90 = oben."""
    at = lambda k, du, dv: (u + (ru - du) * math.cos(math.radians(a0 + (a1 - a0) * k / n)), v + (rv - dv) * math.sin(math.radians(a0 + (a1 - a0) * k / n)))
    return [[at(k, 0, 0), at(k + 1, 0, 0), at(k + 1, BOLD, SLIM), at(k, BOLD, SLIM)] for k in range(n)]


def glyph_shapes():
    """Zeichen als konvexe Flaechen in (u, v): u laeuft beim Lesen nach rechts und beginnt bei 0, Versalhoehe 1."""
    R = lambda u0, v0, u1, v1: [(u0, v0), (u1, v0), (u1, v1), (u0, v1)]
    flip = lambda parts, w: parts + [[(w - u, v) for u, v in p] for p in parts]
    stem, top, mid, low = R(0, 0, .2, 1), lambda w: R(0, .82, w, 1), lambda w: R(0, .41, w, .59), lambda w: R(0, 0, w, .18)
    nine = lambda parts: [[(.7 - u, 1 - v) for u, v in p] for p in parts]
    six = arc2(.35, .31, .35, .31, 0, 360, 12) + arc2(.42, .42, .42, .58, 62, 180, 6)
    arrow = [R(.34, .41, 1, .59), [(0, .5), (.42, .12), (.42, .88)]]
    bowl = [R(.2, .82, .38, 1), R(.2, .41, .38, .59)] + arc2(.38, .705, .28, .295, -90, 90, 6)
    return {
        "A": flip([[(0, 0), (.22, 0), (.49, 1), (.29, 1)]], .78) + [[(.274, .2), (.506, .2), (.457, .38), (.323, .38)]],
        "B": [stem] + bowl + [R(.2, 0, .40, .18)] + arc2(.40, .295, .31, .295, -90, 90, 6),
        "C": arc2(.40, .5, .40, .5, 48, 312, 12),
        "D": [stem, R(.2, .82, .34, 1), R(.2, 0, .34, .18)] + arc2(.34, .5, .40, .5, -90, 90, 9),
        "E": [stem, top(.62), mid(.56), low(.62)],
        "F": [stem, top(.62), mid(.56)],
        "G": arc2(.40, .5, .40, .5, 48, 318, 12) + [R(.42, .38, .76, .55), R(.56, .14, .76, .40)],
        "H": flip([stem], .74) + [R(.2, .41, .54, .59)],
        "I": [stem],
        "J": [R(.36, .30, .56, 1)] + arc2(.28, .30, .28, .30, 180, 360, 8),
        "K": [stem, [(.2, .36), (.74, 1), (.49, 1), (.2, .66)], [(.27, .44), (.42, .62), (.78, 0), (.53, 0)]],
        "L": [stem, low(.60)],
        "M": flip([stem, [(.2, 1), (.2, .64), (.46, .16), (.46, .52)]], .92),
        "N": flip([stem], .76) + [[(.2, 1), (.2, .64), (.56, 0), (.56, .36)]],
        "O": arc2(.41, .5, .41, .5, 0, 360, 16),
        "P": [stem, R(.2, .82, .38, 1), R(.2, .38, .38, .56)] + arc2(.38, .69, .29, .31, -90, 90, 7),
        "Q": arc2(.41, .5, .41, .5, 0, 360, 16) + [[(.46, .28), (.60, .38), (.88, 0), (.64, 0)]],
        "R": [stem, R(.2, .82, .38, 1), R(.2, .38, .38, .56)] + arc2(.38, .69, .29, .31, -90, 90, 7) + [[(.27, .38), (.49, .40), (.74, 0), (.50, 0)]],
        "S": arc2(.35, .705, .34, .295, 32, 270, 9) + arc2(.35, .295, .35, .295, -148, 90, 9),
        "T": [top(.72), R(.26, 0, .46, .82)],
        "U": flip([R(0, .36, .2, 1)], .74) + arc2(.37, .36, .37, .36, 180, 360, 10),
        "V": flip([[(0, 1), (.22, 1), (.48, 0), (.28, 0)]], .76),
        "W": flip([[(0, 1), (.21, 1), (.39, 0), (.20, 0)], [(.20, 0), (.39, 0), (.63, .82), (.45, .82)]], 1.08),
        "X": [[(0, 0), (.24, 0), (.76, 1), (.52, 1)], [(0, 1), (.24, 1), (.76, 0), (.52, 0)]],
        "Y": flip([[(0, 1), (.23, 1), (.47, .42), (.27, .42)]], .74) + [R(.27, 0, .47, .42)],
        "Z": [top(.68), low(.68), [(0, .18), (.25, .18), (.68, .82), (.43, .82)]],
        "0": arc2(.36, .5, .36, .5, 0, 360, 16),
        "1": [R(.20, 0, .40, 1), [(0, .66), (.20, .80), (.20, 1), (0, .86)]],
        "2": arc2(.34, .68, .34, .32, 168, -40, 9) + [[(0, .18), (.27, .18), (.60, .474), (.447, .59)], low(.68)],
        "3": arc2(.33, .705, .33, .295, 148, -90, 8) + arc2(.33, .295, .35, .295, 90, -148, 8),
        "4": [R(.42, 0, .62, 1), R(0, .20, .74, .38), [(0, .38), (.22, .38), (.42, .70), (.42, 1)]],
        "5": [R(.06, .82, .64, 1), R(.06, .44, .25, .82)] + arc2(.32, .31, .36, .31, 115, -148, 10),
        "6": six,
        "7": [top(.68), [(.13, 0), (.36, 0), (.68, .82), (.45, .82)]],
        "8": arc2(.35, .705, .32, .295, 0, 360, 12) + arc2(.35, .295, .35, .295, 0, 360, 12),
        "9": nine(six),
        "Left": arrow,
        "Right": [[(1 - u, v) for u, v in p] for p in arrow],
        "Up": [[(.88 - v, 1 - u) for u, v in p] for p in arrow],
        "Dash": [R(0, .41, .42, .59)],
        "Dot": [R(0, 0, .22, .22)],
        "Bang": [R(0, 0, .22, .22), [(.03, .32), (.19, .32), (.22, 1), (0, 1)]],
    }


def glyphs():
    """Druckbuchstaben aus Flaechen bei z = 0.01, Grundlinie y 0. Beim Lesen von +z laeuft die Breite nach -x und beginnt bei x = 0."""
    for name, parts in glyph_shapes().items():
        m, left = Plain("glyph" + name, 0.0), min(u for p in parts for u, _ in p)
        for p in parts:
            m.face([(-(u - left), v, 0.01) for u, v in p], WHITE)
        print("glyph%-6s Breite %.3f" % (name, max(u for p in parts for u, _ in p) - left))


# ================================================================ Flughafen

def fence_field(m, x0):
    """Zaunfeld ab Pfosten x0, 4 m lang, 3 m hoch."""
    m.face([(x0, 0, -0.14), (x0 + 4, 0, -0.14), (x0 + 4, 0.4, -0.14), (x0, 0.4, -0.14)], [COAL, COAL, NIGHT, NIGHT])
    m.face([(x0, 0, 0.14), (x0 + 4, 0, 0.14), (x0 + 4, 0.4, 0.14), (x0, 0.4, 0.14)], [COAL, COAL, NIGHT, NIGHT])
    m.face([(x0, 0.4, -0.14), (x0 + 4, 0.4, -0.14), (x0 + 4, 0.4, 0.14), (x0, 0.4, 0.14)], GOLD)
    for y0, y1, w, tone in ((2.62, 2.70, 0.035, GOLD), (2.94, 3.0, 0.05, GLOW)):
        m.prism([(x0, -w), (x0 + 4, -w), (x0 + 4, w), (x0, w)], [(x0, -w), (x0 + 4, -w), (x0 + 4, w), (x0, w)], y0, y1, tone, tone, tone)
    m.prism(rect(x0, 0, 0.11, 0.11), rect(x0, 0, 0.09, 0.09), 0.4, 2.94, NIGHT, NIGHT)
    for z in (-0.165, 0.165):  # Pfostenfuss und Goldkappe
        m.face([(x0 - 0.16, 0, z), (x0 + 0.16, 0, z), (x0 + 0.13, 0.52, z), (x0 - 0.13, 0.52, z)], GOLD)
        m.face([(x0 - 0.11, 2.50, z * 0.7), (x0 + 0.11, 2.50, z * 0.7), (x0 + 0.11, 2.58, z * 0.7), (x0 - 0.11, 2.58, z * 0.7)], GOLD)
    for k in range(13):  # schmale Stabwinkel, von allen Seiten sichtbar
        x = x0 + 4 * (k + 1) / 14
        m.face([(x - 0.028, 0.4, 0.02), (x, 0.4, -0.02), (x, 2.94, -0.02), (x - 0.028, 2.94, 0.02)], GOLD)
        m.face([(x, 0.4, -0.02), (x + 0.028, 0.4, 0.02), (x + 0.028, 2.94, 0.02), (x, 2.94, -0.02)], DEEPGOLD)


def air_fence():
    fence_field(Plain("airFence", 0.02), -2.0)
    run = Plain("airFenceRun", 0.02)
    for k in range(6):
        fence_field(run, -12.0 + 4 * k)


def air_gate():
    """Zwei Pfeiler (Mitte x +-5.0, 0.8 x 0.8 x 2.4) mit Ampelkugel (Mitte y 2.70, Radius 0.24), Haltelinien bei z +-1.4 knapp ueber der Strasse."""
    m = Plain("airGate", 0.02)
    for s in SIDES:
        x = s * 5.0
        m.prism(rect(x, 0, 0.40, 0.40), rect(x, 0, 0.40, 0.40), 0, 0.22, GOLD, GOLD, GOLD)
        m.prism(rect(x, 0, 0.36, 0.36), rect(x, 0, 0.32, 0.32), 0.22, 2.18, mix(MARBLE, PLUM, 0.2), MARBLE)
        m.prism(rect(x, 0, 0.40, 0.40), rect(x, 0, 0.40, 0.40), 2.18, 2.40, GOLD, GOLD, GOLD)
        m.face([(p, 2.18, q) for p, q in rect(x, 0, 0.40, 0.40)], DEEPGOLD)
        m.turned((x, 2.40, 0), [(0, 0.16, NIGHT), (0.10, 0.12, NIGHT)], 8)
        m.ball((x, 2.70, 0), 0.24, AMBER, 10, 8)
        for z, g in ((-0.37, -1), (0.37, 1)):
            for k in range(4):  # Warnstreifen
                y = 0.52 + 0.36 * k
                m.face([(x - 0.30, y, z), (x + 0.30, y + 0.16, z), (x + 0.30, y + 0.32, z), (x - 0.30, y + 0.16, z)], CARPET if k % 2 else GOLD)
        m.lathe((s * 4.64, 1.05, 0), (-s, 0, 0), [(0, 0.17, GOLD), (0.03, 0.15, GOLD), (0.04, 0, DEEPGOLD)], 10)  # Lager fuer airBoom
    for z in (-1.4, 1.4):
        m.face([(-4.3, 0.04, z - 0.2), (4.3, 0.04, z - 0.2), (4.3, 0.04, z + 0.2), (-4.3, 0.04, z + 0.2)], PAINT)


def air_boom():
    """Schrankenbaum, Ursprung am Gelenk, 4.5 m nach +x, Gegengewicht bis x = -0.6, dreht um z."""
    m = Plain("airBoom", 0.02)
    n, long = 9, 4.5
    cut = lambda k: 0.10 + (long - 0.10) * k / n
    high = lambda x: 0.085 - 0.030 * x / long
    ring = lambda x: [(x, -high(x), -0.045), (x, high(x), -0.045), (x, high(x), 0.045), (x, -high(x), 0.045)]
    for k in range(n):
        r, s = ring(cut(k)), ring(cut(k + 1))
        for i in range(4):
            m.face([r[i], r[(i + 1) % 4], s[(i + 1) % 4], s[i]], CARPET if k % 2 else PEARL)
        if k % 2 == 0:
            x = (cut(k) + cut(k + 1)) / 2
            m.ball((x, high(x) + 0.02, 0), (0.05, 0.04, 0.05), EMBER, 6, 4)
    m.face(ring(long), GOLD)
    m.lathe((0, 0, -0.10), (0, 0, 1), [(0, 0, GOLD), (0, 0.15, GOLD), (0.20, 0.15, GOLD), (0.20, 0, DEEPGOLD)], 12)
    m.block((-0.24, 0, 0), (0.36, 0.11, 0.07), GOLD, floor=True)
    m.block((-0.48, 0, 0), (0.24, 0.30, 0.18), WINE, GOLD, floor=True)


def air_booth():
    """Waechterhaus 2 x 2 x 2.9, Fenster ringsum, Schalter und Blick nach +x (nach dem Vorbild von guard_booth)."""
    m = Plain("airBooth", 0.02)
    ring = lambda a, c: [(-a, -a + c), (-a + c, -a), (a - c, -a), (a, -a + c), (a, a - c), (a - c, a), (-a + c, a), (-a, a - c)]
    body, edge = ring(0.84, 0.26), lambda e: ring(0.84 + e, 0.26 + e * 0.4)
    m.prism(ring(1.0, 0.3), ring(1.0, 0.3), 0, 0.14, GOLD, GOLD, MARBLE)
    m.prism(body, body, 0.14, 1.02, NIGHT, mix(NIGHT, OCEAN, 0.4))
    m.prism(edge(0.05), edge(0.05), 1.02, 1.12, GOLD, GOLD, GOLD)
    for k in range(8):
        (xa, za), (xb, zb) = body[k], body[(k + 1) % 8]
        m.face([(xa, 1.12, za), (xb, 1.12, zb), (xb, 2.08, zb), (xa, 2.08, za)], [GLASS, GLASS, SHINE_GLASS, SHINE_GLASS])
        m.block((xa, 1.60, za), (0.08, 0.96, 0.08), GOLD)
    m.prism(edge(0.12), edge(0.16), 2.08, 2.24, GOLD, GOLD, GOLD)
    m.face([(x, 2.08, z) for x, z in edge(0.12)], DEEPGOLD)
    m.prism(edge(0.17), edge(0.17), 2.13, 2.18, GLOW, GLOW)
    m.turned((0, 2.24, 0), [(0, 0.90, NIGHT), (0.20, 0.62, NIGHT), (0.34, 0.20, GOLD), (0.40, 0.13, rgb(40, 110, 255)), (0.58, 0.13, rgb(40, 110, 255)), (0.66, 0, GOLD)], 12)
    # Schalter nach +x: Brett, Leuchte, Stern und Streifen
    m.block((0.93, 1.07, 0), (0.14, 0.06, 0.90), MARBLE, floor=True)
    m.ball((0.90, 1.20, 0.34), 0.07, CARPET, 7, 5)
    city_emblem(m, (0.875, 0.62, 0), (0, 0, -1), (0, 1, 0), 0.26, 1, GOLD)
    for s in SIDES:
        city_emblem(m, (0, 0.62, s * 0.875), (s, 0, 0), (0, 1, 0), 0.24, 2, GOLD)
        m.face([(0.875, 0.24, s * 0.20), (0.875, 0.24, s * 0.54), (0.875, 0.30, s * 0.54), (0.875, 0.30, s * 0.20)], HOT)
    # Tuer nach -x
    m.face([(-0.87, 0.16, -0.40), (-0.87, 0.16, 0.40), (-0.87, 2.0, 0.40), (-0.87, 2.0, -0.40)], GOLD)
    m.face([(-0.90, 0.20, -0.35), (-0.90, 0.20, 0.35), (-0.90, 1.05, 0.35), (-0.90, 1.05, -0.35)], WINE)
    m.face([(-0.90, 1.12, -0.35), (-0.90, 1.12, 0.35), (-0.90, 1.95, 0.35), (-0.90, 1.95, -0.35)], [GLASS, GLASS, SHINE_GLASS, SHINE_GLASS])
    m.ball((-0.93, 0.92, 0.24), 0.045, GOLD, 6, 4)
    # Kamera
    m.tube([(0.70, 2.20, 0.55), (0.80, 2.46, 0.62), (0.84, 2.50, 0.64)], 0.028, CHROME, 5)
    m.lathe((0.72, 2.50, 0.64), (1, -0.25, 0.1), [(0, 0, PEARL), (0, 0.07, PEARL), (0.22, 0.07, PEARL), (0.25, 0.08, COAL), (0.24, 0, GLOW)], 8)


# ================================================================ Hof

def court_edge():
    """Einfassung des Hofs, Ursprung in seiner Mitte: aussen x +-16.5, z +-34, Marmorbruestung 1.1 hoch, 0.3 stark, vorne (z = -34) ein Goldtor x +-4.

    Neben dem Palast (z 10.8 bis 33.6) ist sie geschlossen und steht 2 cm weiter aussen, sonst laege sie in der untersten Stufe."""
    m = Plain("courtEdge", 0.02)
    ax, az, t = COURT, 34.0, 0.15
    def wall(a, b, solid=False):
        """Bruestung von a nach b auf der Mittellinie (x, z)."""
        long = math.dist(a, b)
        ux, uz = (b[0] - a[0]) / long, (b[1] - a[1]) / long
        bar_ = lambda w, y0, y1, tone, c0=0.0, c1=None: m.prism(*[[(a[0] + ux * p - uz * q, a[1] + uz * p + ux * q) for p, q in ((c0, -w), (c1 or long, -w), (c1 or long, w), (c0, w))]] * 2, y0, y1, tone, tone, tone)
        if solid:
            bar_(t, 0, 0.98, MARBLE)
        else:
            bar_(t, 0, 0.24, mix(MARBLE, PLUM, 0.12))
            n = max(1, round(long / 0.75))
            for k in range(n):
                p = long * (k + 0.5) / n
                x, z = a[0] + ux * p, a[1] + uz * p
                m.prism(rect(x, z, 0.085, 0.085), rect(x, z, 0.055, 0.055), 0.24, 0.98, MARBLE, WHITE)
        bar_(t, 0.98, 1.10, GOLD)
        for k in range(max(1, round(long / 8.5)) + 1):  # Pfeiler mit Goldkugel
            p = long * k / max(1, round(long / 8.5))
            x, z = a[0] + ux * p, a[1] + uz * p
            m.prism(rect(x, z, t, t), rect(x, z, t, t), 0, 1.16, MARBLE, MARBLE, GOLD)
            m.ball((x, 1.28, z), 0.14, GOLD, 6, 4)
    x = ax - t
    for s in SIDES:
        wall((s * x, -az + t), (s * x, 10.8))
        wall((s * (x + 0.02), 10.8), (s * (x + 0.02), 33.6), True)
        wall((s * 4.45, -az + t), (s * x, -az + t))
    wall((-x, az - t), (x, az - t))
    # Goldtor, geschlossen
    z = -az + t
    for s in SIDES:
        m.prism(rect(s * 4.25, z, 0.25, 0.15), rect(s * 4.25, z, 0.25, 0.15), 0, 3.0, MARBLE, MARBLE, GOLD)
        m.ball((s * 4.25, 3.20, z), 0.22, HOT, 8, 6)
        for y, h in ((0.14, 0.12), (1.10, 0.08), (2.40, 0.08)):
            m.block((s * 2.0, y, z), (4.0, h, 0.07), GOLD, floor=True)
        for k in range(13):
            q = s * (0.06 + 3.90 * k / 12)
            m.block((q, 1.42, z), (0.05, 2.60, 0.05), GOLD)
            if k % 2:
                m.spike((q, 2.72, z), (q, 3.0, z), 0.06, GOLD, HOT, 4)
        m.lathe((s * 2.0, 1.76, z - 0.03), (0, 0, -1), [(0, 0.52, DEEPGOLD), (0.05, 0.50, GOLD), (0.05, 0.40, WINE), (0.05, 0, WINE)], 16)
        city_emblem(m, (s * 2.0, 1.76, z - 0.11), (1, 0, 0), (0, 1, 0), 0.30, 2, HOT)
        m.ball((s * 0.20, 1.18, z - 0.08), 0.07, HOT, 6, 4)


# ================================================================ Verbeulte Wagen am Aufzug

def garage():
    """Werkzeuge aus build_vehicles.py in eigenem Namensraum, mit Plattfuss, zittrigem Mund und ohne vordere Stossstange."""
    tools = {"__name__": "build_vehicles", "__file__": os.path.join(HOME, "build_vehicles.py")}
    with open(tools["__file__"], encoding="utf-8") as cars:
        exec(compile(cars.read().split("\njunk_car()\n")[0], "build_vehicles.py", "exec"), tools)
    del tools["models"][:]
    Base = tools["Car"]
    wheel, bumper = Base.wheel, Base.bumper

    def flat_wheel(self, x, y, z, r, w, *rest, **more):
        if x > 0 and z > 0:  # vorne rechts ist der Reifen ganz platt: Die Felge sackt ab, das Gummi quillt heraus
            more = dict(more, flat=0.36)
            y = r * 0.64 + 0.045
        return wheel(self, x, y, z, r, w, *rest, **more)

    def lost_bumper(self, z, *rest, **more):
        return self if z > 0 else bumper(self, z, *rest, **more)

    def sore_smile(self, y, z, w, mood, color, bend=0.05, r=0.032):
        line = [(q * w, y - 0.12 * q * q + 0.022 * math.sin(7.5 * q + 0.6), z - bend * q * q + 0.004) for q in (k / 7 - 1 for k in range(15))]
        self.tube(line, r, color, 8)
        return self
    Base.wheel, Base.bumper, Base.smile = flat_wheel, lost_bumper, sore_smile
    return tools


class Beating:
    """Schlaege, Scheiben und Verbaende auf einem fertigen Wagen. Auflagen werden mit Strahlen auf das Blech gelegt."""

    def __init__(self, car):
        self.car = car

    def blow(self, spot, r, depth, aim):
        """Beule: Die Verschiebung haengt nur vom Ort ab, deshalb bleiben die Naehte dicht. Am Rand wirft sich das Blech leicht auf."""
        spot, aim = Vector(spot), Vector(aim).normalized()
        for points, _ in self.car.faces:
            for p in points:
                d = (p - spot).length / r
                if d < 1.25:
                    f = (1 - d * d) ** 2 if d < 1 else 0.0
                    lip = -0.10 * math.exp(-((d - 1.0) / 0.14) ** 2)
                    p += aim * depth * (f * (1 + 0.22 * soft(p.x * 5, p.y * 5, p.z * 5, 3)) + lip)

    def skin(self):
        verts, polys = [], []
        for points, _ in self.car.faces:
            polys.append(tuple(range(len(verts), len(verts) + len(points))))
            verts += points
        self.tree = beast_forms.BVHTree.FromPolygons(verts, polys)

    def on(self, start, aim, lift):
        aim = Vector(aim).normalized()
        spot = self.tree.ray_cast(Vector(start), aim, 20)
        if spot[0] is None:
            return None
        n = spot[1] if spot[1].dot(aim) < 0 else -spot[1]
        return spot[0] + (n * 0.7 - aim * 0.3) * lift

    def ribbon(self, line, side, wide, aim, tone, lift):
        """Band entlang line (Startpunkte vor dem Blech), tone(t, q) mit q = -1 bis 1 quer."""
        rows = [[self.on(Vector(p) + Vector(side) * wide * q / 2, aim(p) if callable(aim) else aim, lift) for q in (-1, -0.45, 0.45, 1)] for p in line]
        for k, (a, b) in enumerate(zip(rows, rows[1:])):
            for i in range(3):
                quad = [a[i], b[i], b[i + 1], a[i + 1]]
                if all(p is not None for p in quad) and max((p - quad[0]).length for p in quad) < 0.35:
                    self.car.always.append((quad, tone((k + 0.5) / (len(rows) - 1), i - 1)))

    def plaster(self, spot, aim, u, long=0.42, wide=0.13):
        """Zwei Pflaster ueber Kreuz. spot liegt vor dem Blech, u ist die Laengsrichtung des ersten."""
        spot, aim = Vector(spot), Vector(aim).normalized()
        u = (Vector(u) - aim * Vector(u).dot(aim)).normalized()
        v = aim.cross(u)
        skin_, pad = rgb(238, 186, 140), rgb(250, 226, 196)
        for k, turn in enumerate((0.75, -0.75)):
            e, w = u * math.cos(turn) + v * math.sin(turn), v * math.cos(turn) - u * math.sin(turn)
            line = [spot + e * long * (q / 8 - 0.5) for q in range(9)]
            self.ribbon(line, w, wide, aim, lambda t, q: pad if 0.36 < t < 0.64 else mix(skin_, rgb(206, 140, 100), 0.35 * (q != 0)), 0.014 + 0.010 * k)

    def cracks(self, spot, aim, u, r, seed):
        """Sprung in der Scheibe: Strahlen und zwei Ringe um den Einschlag."""
        spot, aim = Vector(spot), Vector(aim).normalized()
        u = (Vector(u) - aim * Vector(u).dot(aim)).normalized()
        v = aim.cross(u)
        n, tone = 9, WHITE
        ray = lambda k, q: u * math.cos(TAU * (k + 0.5 * noise_at(k % n, seed)) / n) * q + v * math.sin(TAU * (k + 0.5 * noise_at(k % n, seed)) / n) * q * 0.7
        def line(a, b, w):
            side = (b - a).cross(aim).normalized() * w
            p, q = [self.on(spot + a + side * s, aim, 0.008) for s in SIDES], [self.on(spot + b + side * s * 0.4, aim, 0.008) for s in SIDES]
            if None not in p and None not in q and (p[0] - q[0]).length < 0.5:
                self.car.always.append(([p[0], p[1], q[1], q[0]], tone))
        for k in range(n):
            out = r * (0.65 + 0.6 * noise_at(k, seed + 5))
            line(ray(k, 0.02), ray(k, out * 0.55), 0.008)
            line(ray(k, out * 0.55), ray(k + 0.0, out) + u * 0.02 * (-1) ** k, 0.006)
            for q in (0.30, 0.58):
                if (k + int(q * 10)) % 4:
                    line(ray(k, r * q), ray(k + 1, r * q), 0.005)
        hole = [self.on(spot + u * 0.035 * math.cos(TAU * k / 7) + v * 0.028 * math.sin(TAU * k / 7), aim, 0.009) for k in range(7)]
        if None not in hole:
            self.car.always.append((hole, INK))

    def bandage(self, z, y, high, lean, blood):
        """Verband ums Dach: zwei Lagen quer ueber das Dach, seitlich bis y herunter, mit Fleck und losem Zipfel."""
        cream, edge_ = rgb(246, 240, 226), rgb(214, 204, 186)
        for k, (shift, tilt) in enumerate(((0.0, lean), (0.07, -lean * 0.8))):
            line, n = [], 30
            for i in range(n + 1):
                a = PI * i / n
                line.append(Vector((1.8 * math.cos(a), y + (high + 0.6 - y) * math.sin(a) ** 0.8, z + shift + tilt * math.cos(a))))
            stain = lambda t, q: (rgb(196, 40, 44) if abs(t - blood) < 0.035 and q == 0 else rgb(226, 120, 112) if abs(t - blood) < 0.075 else edge_ if q else cream)
            self.ribbon(line, (0, 0, 1), 0.21, lambda p: Vector((0, y + 0.10, p.z)) - Vector(p), stain, 0.020 + 0.012 * k)
        knot = self.on((1.8, y + 0.22, z), (-1, 0, 0), 0.03)
        if knot is not None:
            for dz, dy in ((-0.13, -0.20), (0.11, -0.26)):
                self.car.tube([knot, knot + Vector((0.05, dy * 0.4, dz * 0.6)), knot + Vector((0.035, dy, dz))], [0.030, 0.034, 0.022], cream, 6)
            self.car.ball(knot, 0.045, edge_, 7, 5)

    def antenna(self, foot):
        """Geknickte Antenne: Das obere Stueck haengt herab."""
        p = Vector(foot)
        self.car.tube([p, p + Vector((0.02, 0.30, -0.03))], 0.011, CHROME, 5)
        self.car.tube([p + Vector((0.02, 0.30, -0.03)), p + Vector((0.16, 0.26, -0.01)), p + Vector((0.27, 0.10, 0.02))], [0.010, 0.009, 0.007], CHROME, 5)
        self.car.ball(p + Vector((0.27, 0.09, 0.02)), 0.026, RED, 7, 5)
        self.car.ball(p, 0.030, COAL, 7, 5)


def beaten_cars():
    """beatCar, beatVan, beatLittle mit denselben Massen und Augenplaetzen wie junkCar, junkVan, littleCar. Die vordere Stossstange fehlt,
    dafuer haengt das Spiel beatBumper an BUMPER_AT. Gibt fertige Objekte zurueck."""
    tools, ready = garage(), []
    down, in_r, in_l = (0, -1, 0), (-1, 0, 0), (1, 0, 0)
    for make, name, blows, wrap in (
        (tools["junk_car"], "beatCar",
         [((0.20, 1.00, 1.02), 0.46, 0.19, (0.1, -1, -0.1)), ((0.30, 1.50, -0.42), 0.50, 0.24, (-0.2, -1, 0)), ((-0.88, 0.72, -0.15), 0.46, 0.22, in_l), ((0.88, 0.70, 0.20), 0.38, 0.16, in_r), ((-0.60, 0.92, -1.55), 0.36, 0.13, (0.5, -0.6, 0.4))],
         lambda b: (b.plaster((-0.36, 3, 1.18), down, (1, 0, 0.2)), b.plaster((3, 0.70, -0.40), in_r, (0, 0.3, 1)), b.cracks((-0.16, 1.16, 3), (0, 0, -1), (1, 0, 0), 0.34, 4), b.bandage(-0.02, 1.00, 1.5, 0.05, 0.40), b.antenna((-0.62, 0.98, 0.56)))),
        (tools["junk_van"], "beatVan",
         [((0.24, 1.24, 1.66), 0.42, 0.18, (0, -0.8, -0.6)), ((0.34, 1.76, 0.72), 0.54, 0.25, (-0.2, -1, 0)), ((-0.92, 0.74, 0.10), 0.52, 0.24, in_l), ((0.93, 0.76, -0.25), 0.48, 0.20, in_r), ((0.70, 1.60, -1.75), 0.44, 0.15, (-0.5, -0.5, 0.5))],
         lambda b: (b.plaster((-0.34, 3, 1.78), down, (1, 0, 0.2)), b.plaster((-3, 1.00, -0.28), in_l, (0, 0.3, 1)), b.cracks((-0.26, 1.44, 3), (0, 0, -1), (1, 0, 0), 0.34, 7), b.bandage(0.98, 1.05, 1.74, 0.04, 0.62), b.antenna((-0.68, 1.16, 1.62)))),
        (tools["little_car"], "beatLittle",
         [((-0.16, 1.02, 1.22), 0.46, 0.19, (0, -1, -0.1)), ((0.34, 1.54, -0.10), 0.48, 0.23, (-0.2, -1, 0)), ((0.90, 0.74, -0.05), 0.46, 0.22, in_r), ((-0.90, 0.72, 0.12), 0.38, 0.16, in_l), ((0.58, 0.98, -1.52), 0.34, 0.13, (-0.5, -0.6, 0.4))],
         lambda b: (b.plaster((0.34, 3, 1.30), down, (1, 0, 0.2)), b.plaster((-3, 0.72, -0.34), in_l, (0, 0.3, 1)), b.cracks((0.18, 1.24, 3), (0, 0, -1), (1, 0, 0), 0.34, 2), b.bandage(0.16, 1.02, 1.52, 0.05, 0.56), b.antenna((-0.64, 1.02, 0.80))))):
        make()
        car = tools["models"][-1]
        car.name = name
        beating = Beating(car)
        for blow in blows:
            beating.blow(*blow)
        beating.skin()
        wrap(beating)
        ready.append(car.build())
    return ready


def beat_shiner():
    """Blaues Auge: geschwollener Ring um den Augapfel, innen Radius 0.22, aussen 0.34, Ursprung Augenmitte, Front +z."""
    m = Plain("beatShiner", 0.0)
    n, rows = 16, [(0.222, 0.030), (0.245, 0.078), (0.290, 0.086), (0.340, -0.010), (0.255, -0.100)]  # hinten bis an den Lampentopf, sonst schwebt der Ring
    tones = (rgb(70, 44, 120), rgb(108, 52, 134), rgb(52, 66, 148), rgb(132, 60, 110), rgb(86, 84, 60))
    def at(k, j):
        r, z = rows[j]
        a = TAU * k / n
        swell = 1 + 0.35 * max(0, -math.sin(a)) if j in (1, 2) else 1  # unten am dicksten
        return Vector((r * math.cos(a), r * math.sin(a), z * swell))
    def tone(k, j):
        v = noise_at(k % n * 3 + j, 11)
        c = tones[int(v * 4)] if j < 3 else INK if j == 4 else mix(tones[int(v * 4)], tones[4], 0.55)
        return mix(c, INK, 0.25) if j == 0 else c
    for j in range(len(rows) - 1):
        for k in range(n):
            m.face([at(k, j), at(k + 1, j), at(k + 1, j + 1), at(k, j + 1)], [tone(k, j), tone(k + 1, j), tone(k + 1, j + 1), tone(k, j + 1)])


def beat_bumper():
    """Herabhaengende Stossstange, 1.5 lang, Ursprung am Gelenk, haengt nach -x und so weit nach unten (0.40), dass sie knapp ueber dem Boden endet."""
    m = Plain("beatBumper", 0.02)
    e = Vector((-math.cos(0.27), -math.sin(0.27), 0))
    line = [e * 1.5 * t + Vector((0, 0.05 * math.sin(PI * t) * (1 if t < 0.6 else -0.6), 0.10 * math.sin(PI * t))) for t in (0, 0.18, 0.40, 0.58, 0.70, 0.86, 1)]
    m.tube(line, [0.050, 0.058, 0.060, 0.050, 0.060, 0.058, 0.048], CHROME, 8)
    for t in (0.24, 0.80):
        p = e * 1.5 * t + Vector((0, 0, 0.11))
        m.ball(p, (0.045, 0.095, 0.045), RUST if t > 0.5 else CHROME, 6, 5)
    m.ball((0, 0, 0), 0.065, COAL, 6, 5)
    m.tube([(0.02, 0.06, -0.05), (0, 0, 0)], 0.018, COAL, 4)
    a = line[3]
    m.sheet([a + Vector((0.07, 0.085, 0.045)), a + Vector((-0.07, 0.065, 0.045)), a + Vector((-0.05, -0.075, 0.055)), a + Vector((0.08, -0.055, 0.055))], rgb(238, 186, 140), 0.01, 2)  # Pflaster am Knick


# ================================================================ Bau und Export

for make in (hub_plaza, city_road, arena_road, lift_court, city_lamp_post, hub_gantry, hub_sign, lift_sign, glyphs, air_fence, air_gate, air_boom, air_booth, court_edge, beat_shiner, beat_bumper):
    make()

if __name__ == "__main__":
    import struct

    HERE = HOME
    with open(os.path.join(HOME, "build_far_models.py"), encoding="utf-8") as far:
        exec(compile(far.read().split("models = read(")[0], "build_far_models.py", "exec"))
    built = [m.build() for m in models]
    for obj in beaten_cars():
        thin = thinned(obj, 0.16)
        thin.name = obj.name + "~"
        built += [obj, thin]
    args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    target = args[0] if args else os.path.join(HOME, "..", "Unity", "Assets", "Resources", "HubModels.bytes")
    lumen.save(target, built)
