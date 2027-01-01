"""Baut die Erde und die fliegenden Himmelsobjekte und schreibt Unity/Assets/Resources/SkyModels.bytes.

blender --background --factory-startup --python-exit-code 3 --python Blender/build_sky.py
python Blender/build_sky.py --earth-only  (nur die beiden Kugelschalen in vorhandener Datei ersetzen)

Masse in Spielkoordinaten (x rechts, y oben, z vorne), Ursprung in der Mitte, Nase und Flugrichtung +z.
earth         Kugel Radius 1, Achse y. Laenge 0 (Greenwich) liegt bei -z, Osten von dort aus bei +x
earthClouds   Wolkenfetzen auf Radius 1.015, gleiche Achse
skyShip, skyPlane, skyUfo, skyProbe, skyCapsule, skyTurbine, skyFragment, skyMeteor   groesste Ausdehnung 1
skyTrail      Schweif von z = 0 bis z = -1, groesste Breite 1 in x und y
Farbalpha: 255 = normal, GLOW (200) = Leuchtflaeche. Bei earthClouds und skyTrail ist Alpha die Deckkraft. Die im
Inselshader belegten Werte 41, 82, 100 bis 107 und 120 kommen nicht vor.
"""
import os
import random
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.append(HERE)
sys.dont_write_bytecode = True
from math import asin, atan2, cos, degrees, exp, hypot, pi, radians, sin, sqrt, tau
from pathlib import Path

SKY = Path(HERE).parent / "Unity" / "Assets" / "Resources" / "SkyModels.bytes"
EARTH_ONLY = "--earth-only" in sys.argv or "--orbit" in sys.argv
if not EARTH_ONLY:
    import bmesh
    import hero_forms
    import lumen
    from hero_forms import RX, RY, RZ, T, Matrix, Mo, V, noise

    hero_forms.Q = 1  # Teilungen stehen hier direkt in den Aufrufen

GLOW = 200
CREAM, TEAL, BRASS, RUST = (236, 224, 196), (34, 118, 122), (232, 168, 62), (206, 88, 46)
STEEL, GREY, DARK, SOOT = (176, 186, 194), (112, 122, 132), (44, 50, 64), (26, 26, 32)
CYAN, YELLOW, FIRE = (70, 250, 245, GLOW), (255, 240, 90, GLOW), (255, 150, 50, GLOW)
SAFE = {41: 44, 82: 85, 120: 123, **{i: 109 for i in range(100, 108)}}


def opacity(x):
    a = max(0, min(255, round(x)))
    return SAFE.get(a, a)


# --- Kugelnetz -------------------------------------------------------------------------------------------------------
def mx(a, b, t):
    return tuple(x + (y - x) * t for x, y in zip(a, b))


def unit(p):
    r = hypot(*p)
    return tuple(x / r for x in p)


def icosphere(k, globe_mesh=False):
    """Ikosaeder, jede Kante in k Teile geteilt: 20 k k gleichmaessige Dreiecke, aussen herum richtig fuer Unity"""
    g = (1 + sqrt(5)) / 2
    normalize = unit if globe_mesh else lambda p: V(p).normalized()
    base = [normalize(p) for p in ((-1, g, 0), (1, g, 0), (-1, -g, 0), (1, -g, 0), (0, -1, g), (0, 1, g), (0, -1, -g), (0, 1, -g), (g, 0, -1), (g, 0, 1), (-g, 0, -1), (-g, 0, 1))]
    faces = [(0, 11, 5), (0, 5, 1), (0, 1, 7), (0, 7, 10), (0, 10, 11), (1, 5, 9), (5, 11, 4), (11, 10, 2), (10, 7, 6), (7, 1, 8), (3, 9, 4), (3, 4, 2), (3, 2, 6), (3, 6, 8), (3, 8, 9), (4, 9, 5), (2, 4, 11), (6, 2, 10), (8, 6, 7), (9, 8, 1)]
    points, index, out = [], {}, []

    def at(a, b, c, i, j):
        if globe_mesh:
            p = unit(tuple(x * (k - i - j) + y * i + z * j for x, y, z in zip(a, b, c)))
        else:
            p = (a * (k - i - j) + b * i + c * j).normalized()
        key = tuple(round(x, 5) + 0.0 for x in p)
        if key not in index:
            index[key] = len(points)
            points.append(p)
        return index[key]

    for f in faces:
        a, b, c = (base[i] for i in f)
        for i in range(k):
            for j in range(k - i):
                out.append((at(a, b, c, i, j), at(a, b, c, i + 1, j), at(a, b, c, i, j + 1)))
                if i + j < k - 1:
                    out.append((at(a, b, c, i + 1, j), at(a, b, c, i + 1, j + 1), at(a, b, c, i, j + 1)))
    return points, out


def cut(points, faces, field):
    """Teilt das Kugelnetz entlang field = 0. Liefert Dreiecke mit field < 0 und field > 0, Randpunkte gemeinsam"""
    points, field, cache = list(points), list(field), {}

    def edge(a, b):
        key = (min(a, b), max(a, b))
        if key not in cache:
            t = field[a] / (field[a] - field[b])
            cache[key] = len(points)
            points.append(unit(mx(points[a], points[b], max(0.04, min(0.96, t)))))
            field.append(0.0)
        return cache[key]

    inside, outside = [], []
    for f in faces:
        neg = [field[i] < 0 for i in f]
        if all(neg) or not any(neg):
            (inside if neg[0] else outside).append(f)
            continue
        lone = next(i for i in range(3) if neg.count(neg[i]) == 1)
        a, b, c = f[lone], f[(lone + 1) % 3], f[(lone + 2) % 3]
        ab, ac = edge(a, b), edge(a, c)
        one, two = (inside, outside) if neg[lone] else (outside, inside)
        one.append((a, ab, ac))
        two += [(ab, b, c), (ab, c, ac)]
    return points, field, inside, outside


# --- Erde ------------------------------------------------------------------------------------------------------------
# Umrisse als (Laenge, Breite) in Grad, vereinfacht
LAND = [
    # Afrika
    [(-17, 15), (-16, 20), (-13, 27), (-9, 32), (-6, 35.5), (0, 36), (10, 37), (11, 34), (15, 32), (20, 31), (25, 32), (32, 31), (34, 28), (37, 21), (40, 15), (43, 11.5), (51, 12), (48, 5), (42, -2), (39, -7), (40.5, -14), (36, -19), (35, -24), (32, -28), (27, -33.5), (20, -35), (18, -32), (15, -26), (12, -17), (13, -9), (9, -1), (9.5, 4), (5, 5.5), (-3, 5), (-8, 4.5), (-13, 8.5)],
    # Europa und Asien
    [(-9, 37), (-9, 43), (-1.5, 43.5), (-1.5, 46.5), (-4.5, 48.5), (2, 51), (8, 54), (8.5, 57), (10.5, 57.5), (10.5, 54.5), (14, 54), (20, 55), (22, 58), (24, 59.3), (30, 60), (22, 60.5), (21.5, 63), (25, 65.5), (22, 65.8), (17.5, 62), (18.5, 60), (16, 56.5), (12.8, 55.8), (11, 59), (7, 58), (5, 61), (11, 64.5), (15, 68.5), (25, 71), (40, 67.5), (36, 64), (44, 67), (53, 68.5), (60, 69.5), (68, 68.5), (70, 73), (80, 73.5), (100, 77.5), (112, 74), (130, 71.5), (150, 71), (170, 69.5), (180, 68.8), (190, 66), (180, 63), (170, 60), (163, 59.5), (162, 56), (157, 51.5), (155.5, 57), (163, 62), (155, 59.5), (142, 59), (136, 54.5), (141, 52.5), (140, 48), (135, 43.5), (130, 42.3), (127.5, 39.5), (129.5, 36), (126.5, 34.5), (125, 39.5), (121, 39), (118, 39), (120, 37), (122, 37), (119.5, 34.5), (122, 31), (120, 26), (114, 22.2), (108.5, 21.5), (106, 18.5), (109, 13), (106.5, 10), (105, 9), (103, 11), (100.5, 13.2), (99.5, 10), (103.5, 2), (101, 3), (98.5, 8), (97.5, 16.5), (94.5, 16.5), (92, 21.5), (88, 21.7), (85, 19.5), (80.3, 15.5), (80, 11), (77.5, 8), (74.5, 14), (72.8, 20), (69.5, 21.5), (67, 25), (61, 25.2), (57, 27), (51, 28.5), (48, 30.3), (50.5, 26), (52, 24), (56, 25.8), (59.5, 22.5), (55, 17.5), (45, 12.8), (42.8, 15), (39, 21), (35, 28), (34.5, 31.5), (36, 36.5), (30.5, 36.5), (27, 37.5), (26.5, 40), (31, 41.3), (36, 41.6), (41.5, 41.5), (38, 44.5), (35, 45.5), (31, 46.5), (28.5, 44), (28, 41.5), (24, 40.8), (23.5, 38), (22, 36.8), (19.5, 41), (13.5, 45.3), (13, 43.8), (18, 40.3), (16, 38.2), (12, 42), (8.5, 44.3), (3.5, 43.2), (0, 39.5), (-2, 37), (-5.5, 36)],
    # Nordamerika
    [(-168, 66), (-162, 70), (-156, 71.3), (-140, 69.7), (-125, 70), (-115, 68), (-100, 68), (-94, 71.5), (-85, 69), (-82, 67), (-93, 61), (-94.5, 58.5), (-88, 56.5), (-82, 55), (-80, 51.5), (-78.5, 55), (-77.5, 60), (-78, 62.5), (-70, 61), (-65, 59), (-61, 56), (-56, 52), (-66, 50), (-65, 48), (-61, 46), (-66, 44), (-70, 43), (-74, 40.5), (-76, 36), (-81, 31.5), (-80, 26), (-82, 27), (-84, 30), (-90, 29.5), (-97, 27.5), (-97.5, 22), (-94.5, 18.3), (-91, 18.8), (-90, 21.2), (-87, 21), (-88.5, 16), (-83.5, 15), (-83.5, 11), (-80, 9.2), (-77.5, 8.5), (-80, 7.5), (-85.5, 10), (-92, 14.5), (-97, 15.8), (-105, 20), (-109, 25.5), (-113, 31), (-114.5, 31), (-110, 23.2), (-115, 29), (-117.5, 33), (-121, 35), (-124, 40), (-124, 47), (-130, 54), (-137, 58.5), (-147, 60.8), (-153, 58.5), (-164, 54.7), (-158, 58.5), (-165, 61.5), (-161, 64.5)],
    # Suedamerika
    [(-77.5, 8.8), (-72, 12), (-62, 10.5), (-51, 4), (-50, 0), (-44, -2.5), (-35, -6), (-39, -14), (-41, -22), (-48, -26), (-53, -33), (-58, -35), (-57, -38), (-62, -39), (-65, -43), (-68, -50), (-66, -55), (-72, -54), (-75, -48), (-73.5, -40), (-71, -30), (-70, -18), (-76, -14), (-81, -5), (-80, 0), (-77.5, 4)],
    # Australien, Tasmanien, Neuguinea, Neuseeland
    [(114, -22), (122, -18), (126, -14), (130, -12), (136, -12), (136, -15), (140, -17.5), (142, -11), (146, -19), (153, -26), (150, -37), (145, -38.5), (138, -35), (131, -31.5), (124, -33.5), (115, -34.5)],
    [(144.5, -40.8), (148.3, -40.8), (147, -43.6)],
    [(131, -1), (138, -1.8), (145, -4.5), (150.5, -10.5), (143, -9), (138, -8), (133, -4)],
    [(172.5, -34.5), (178.5, -37.8), (175, -41.6), (174, -39)],
    [(172.7, -40.6), (174, -42), (170, -46.6), (166.5, -45.8)],
    # Gronland, Island, Britische Inseln
    [(-55, 82), (-35, 83.5), (-18, 80), (-22, 72), (-32, 68), (-43, 60), (-51, 64), (-54, 70), (-68, 76.5)],
    [(-24, 65.5), (-15, 66.4), (-14, 64.6), (-20, 63.4)],
    [(-5, 50), (1.3, 51.2), (0.5, 54), (-2, 57.8), (-5.2, 58.6), (-5.2, 55), (-3, 53.8), (-4.8, 52)],
    [(-10, 51.6), (-6, 52.2), (-6, 55), (-9.8, 54)],
    # Nordkanada, Neufundland, Karibik
    [(-90, 73.5), (-80, 73.5), (-68, 69), (-62, 66), (-66, 62.5), (-74, 64.5), (-74, 68), (-88, 70.5)],
    [(-118, 72.5), (-105, 73), (-102, 69), (-115, 69.5)],
    [(-92, 81), (-70, 83), (-62, 82), (-78, 76.5), (-90, 77)],
    [(-59, 47.6), (-55.5, 51.4), (-53, 47)],
    [(-84.5, 22), (-80, 23.2), (-74.2, 20.2), (-78, 20.4)],
    [(-74, 18.4), (-73, 20), (-68.5, 18.6)],
    # Asiatische Inseln, Madagaskar, Sri Lanka
    [(130, 31.4), (130.2, 33.8), (136, 35.8), (139.5, 38.5), (140.5, 41.3), (142, 39.5), (140.8, 35.7), (135.8, 33.6)],
    [(140, 42), (142, 45.4), (145.4, 43.3), (142.5, 42)],
    [(142, 46.2), (142.5, 54), (144.2, 49)],
    [(95.2, 5.6), (99, 3), (106, -3.2), (105.5, -6), (101, -2.6)],
    [(105.5, -6), (111, -6.4), (115, -8.2), (110, -8.2)],
    [(109, 1.5), (113, 3.2), (116.8, 7), (119, 5), (117, 0), (115.8, -4), (110.5, -3)],
    [(119.5, 0.8), (125, 1.6), (121.8, -1), (122.8, -5), (119.6, -5.4)],
    [(120.2, 16), (121, 18.7), (122.4, 18), (124.8, 12), (126.6, 7), (124, 6.4), (122.2, 11), (120.4, 14)],
    [(49.2, -12), (50.4, -15.8), (47.2, -25), (44, -25), (44, -18)],
    [(79.8, 9.6), (81.9, 7.5), (80.4, 5.9)],
    # Nowaja Semlja, Spitzbergen
    [(52, 71), (56, 74.5), (68, 77), (57.5, 71)],
    [(11, 79.5), (26, 80.3), (17, 76.7)],
    # Mittelmeer, Taiwan und die Inselkette am Banda-Meer
    [(8.1, 41.3), (9.7, 41.2), (9.5, 39), (8.4, 39.2)],
    [(12.3, 38), (15.6, 38.3), (15.1, 36.6)],
    [(120, 23), (121.5, 25.4), (122, 24.7), (121, 21.8)],
    [(119, -8.3), (123, -8), (122, -9.2), (119, -9.5)],
    [(123, -10.4), (127.4, -8.3), (126.5, -9.7)],
    # Inseln im kanadischen Polarmeer
    [(-126, 71), (-123, 74.6), (-116, 74), (-121, 71)],
    [(-115, 75), (-108, 76.8), (-99, 75.5), (-105, 74)],
    [(-99, 73), (-94, 74), (-92, 71), (-98, 71)],
]
LAKES = [
    [(47, 45), (52, 47), (53.5, 44.5), (53, 41), (54, 37), (50.3, 37.3), (49.5, 40.5), (47.5, 43)],  # Kaspisches Meer
    [(-92, 46.8), (-85, 48.6), (-82, 45.6), (-79.5, 43.4), (-83, 42), (-87.5, 41.8)],  # Grosse Seen
    [(31.8, 0.4), (34.2, 0.3), (33.4, -2.6), (31.8, -2.3)],  # Viktoriasee
    [(104, 51.5), (109, 55.9), (110, 54.8), (107, 51.5)],  # Baikalsee
    [(-118, 65), (-122, 67), (-118, 67.5), (-115, 66)],
    [(-117, 61), (-110, 62.7), (-114, 60.6)],
]


def outline(lon, lat, poly):
    """Abstand zum Umriss in Grad, innen negativ"""
    near, inside = 1e9, False
    k = cos(radians(lat))
    for (x0, y0), (x1, y1) in zip(poly, poly[1:] + poly[:1]):
        if (y0 > lat) != (y1 > lat) and lon < x0 + (lat - y0) * (x1 - x0) / (y1 - y0):
            inside = not inside
        ax, ay, bx, by = (x0 - lon) * k, y0 - lat, (x1 - x0) * k, y1 - y0
        t = max(0, min(1, -(ax * bx + ay * by) / (bx * bx + by * by)))
        near = min(near, hypot(ax + bx * t, ay + by * t))
    return -near if inside else near


def globe(p):
    """Laenge und Breite eines Punktes der Einheitskugel"""
    return degrees(atan2(p[0], -p[2])), degrees(asin(max(-1, min(1, p[1]))))


def ripple(p, scale):
    """Nahtlose Farbflecken und Kuestenbuchten, auch am Datumswechsel."""
    x, y, z = (v * scale for v in p)
    return (sin(1.7*x + z) * cos(1.3*y - x) + sin(1.8*z - y) * cos(x + y) + sin(y + z + x)) / 3


def bounds(poly):
    x, y = zip(*poly)
    return min(x), max(x), min(y), max(y), poly


COASTS = [bounds(poly) for poly in LAND]


def shore(p):
    """Abstand zur Kueste in Grad, an Land negativ"""
    lon, lat = globe(p)
    rough = 0.55 * ripple(p, 32) + 0.38 * ripple(p, 71)
    ice = lat + 69 + 3.5 * sin(radians(lon - 60)) + 2.5 * sin(radians(2 * lon + 40))  # Antarktis, zum Weddell- und Rossmeer eingebuchtet
    ice += 6 * exp(-(((lon + 45) / 18) ** 2)) + 7 * exp(-(((abs(lon) - 178) / 16) ** 2)) - 6 * exp(-(((lon + 62) / 6) ** 2))
    # Fuer die Schelffarbe reicht ein Saum von sechs Grad.
    best = min(6, ice)
    k = cos(radians(lat))
    for west, east, south, north, poly in COASTS:
        x = lon + 360 * round(((west + east) / 2 - lon) / 360)
        if south - 6 <= lat <= north + 6 and max(west - x, x - east) * k <= 6:
            best = min(best, outline(x, lat, poly))
    for poly in LAKES:
        best = max(best, -outline(lon, lat, poly))
    return best + rough * 0.8


# Einfluss (Laenge, Breite, Halbachsen, Farbe, Staerke)
FOREST, JUNGLE, SAND, TAN, STEPPE, ROCK = (87, 148, 72), (24, 103, 64), (244, 199, 117), (213, 146, 80), (181, 170, 86), (156, 129, 104)
ZONES = [
    (5, 23, 26, 9, SAND, 1.5), (28, 23, 16, 9, SAND, 1.5), (47, 23, 11, 9, SAND, 1.4), (60, 32, 12, 7, TAN, 1.1),
    (62, 42, 16, 6, STEPPE, 1.0), (90, 41, 18, 6, SAND, 1.1), (72, 27, 5, 4, SAND, 0.9), (0, 13, 30, 4, STEPPE, 1.0),
    (45, 6, 7, 7, TAN, 1.0), (36, -3, 7, 8, STEPPE, 0.8), (20, -23, 9, 7, TAN, 1.2), (26, -13, 14, 6, STEPPE, 0.7),
    (132, -25, 15, 8, (204, 124, 70), 1.6), (122, -23, 9, 6, (204, 124, 70), 1.0), (-111, 34, 9, 7, TAN, 1.2), (-103, 41, 8, 10, STEPPE, 0.9),
    (-103, 25, 5, 5, TAN, 0.8), (-69, -24, 4, 9, SAND, 1.0), (-68, -44, 5, 8, STEPPE, 1.1), (-42, -10, 6, 7, STEPPE, 0.7),
    (-62, -5, 14, 10, JUNGLE, 1.6), (20, 0, 12, 6, JUNGLE, 1.5), (-8, 7, 8, 3, JUNGLE, 0.9), (110, 5, 22, 13, JUNGLE, 1.4),
    (142, -5, 9, 5, JUNGLE, 1.4), (-86, 14, 7, 5, JUNGLE, 1.0), (88, 33, 13, 4, ROCK, 1.3), (-71, -12, 3, 14, ROCK, 0.8),
    (-114, 47, 5, 10, ROCK, 0.6), (105, 60, 60, 8, (46, 88, 56), 0.9), (-95, 56, 40, 6, (46, 88, 56), 0.9), (25, 62, 18, 6, (46, 88, 56), 0.8),
]
ICE, TUNDRA = (240, 246, 250), (138, 138, 112)


RIDGES = [
    [(-73, 8), (-78, -6), (-68, -19), (-70, -35), (-73, -51)],  # Anden
    [(-147, 62), (-124, 55), (-112, 44), (-106, 34)],  # Kordilleren
    [(72, 36), (79, 31), (87, 28), (95, 30)],  # Himalaya
    [(6, 45), (10, 47), (16, 47)], [(37, 44), (48, 41)],
]


def ground(p, inland):
    lon, lat = globe(p)
    colour, weight = [x * 0.45 for x in FOREST], 0.45
    for x, y, rx, ry, c, power in ZONES:
        w = power * exp(-(((lon - x) / rx) ** 2) - ((lat - y) / ry) ** 2)
        colour, weight = [a + b * w for a, b in zip(colour, c)], weight + w
    c = tuple(a / weight for a in colour)
    grain = ripple(p, 12) + 0.6 * ripple(p, 33)
    c = tuple(max(0, min(255, x * (1 + 0.13 * grain))) for x in c)
    for ridge in RIDGES:
        for a, b in zip(ridge, ridge[1:]):
            distance = abs(outline(lon, lat, [a, b]))
            height = max(0, 1 - distance / 2.8 + grain * 0.25)
            c = mx(c, ROCK, min(1, height))
            c = mx(c, ICE, min(1, max(0, (height - 0.66) * 2.5)))
    c = mx(c, (239, 209, 139), 0.38 * exp(-inland / 0.55))
    edge = lat + 3 * grain
    c = mx(c, TUNDRA, max(0, min(1, (edge - 63) / 6)))
    c = mx(c, ICE, max(0, min(1, (edge - 73) / 4)))
    if lat < -58 or (lat > 59 and outline(lon, lat, LAND[9]) < 0.6):
        c = mx((151, 211, 232), ICE, min(1, max(0, 0.36 + inland / 3 + grain * 0.23)))
    return tuple(c)


def water(p, off):
    lon, lat = globe(p)
    c = mx((17, 49, 116), (24, 93, 166), max(0, min(1, 0.5 + ripple(p, 5))))
    c = mx(c, (21, 115, 172), max(0, 1 - abs(lat) / 32) * 0.55)
    c = mx(c, (31, 143, 179), exp(-off / 2.5))
    c = mx(c, (91, 207, 198), exp(-off / 0.68))
    pack = max(lat - 78, -lat - 68) + 4 * ripple(p, 13) + 2 * ripple(p, 39)
    pack = (pack + 1) / 4
    return tuple(mx(c, ICE, max(0, min(1, pack))))


def surface(mesh, points, faces, colour, radius=1):
    """Uebernimmt nur die benutzten Punkte, damit Land und Meer an der Kueste eigene Farben haben"""
    used = sorted({i for f in faces for i in f})
    vertices, triangles = mesh
    place = {i: len(vertices) + j for j, i in enumerate(used)}
    vertices.extend((tuple(x * radius for x in points[i]), colour(i)) for i in used)
    triangles.extend(tuple(place[i] for i in f) for f in faces)


def earth():
    points, faces = icosphere(56, globe_mesh=True)
    points, field, land, sea = cut(points, faces, [shore(p) for p in points])
    m = [], []
    surface(m, points, sea, lambda i: water(points[i], max(0, field[i])))
    surface(m, points, land, lambda i: ground(points[i], -field[i]))
    return m


def cloud(p):
    """Dichte der Wolken: Guertel am Aequator, Wirbelbaender der mittleren Breiten, klare Wuestenzonen"""
    lon, lat = globe(p)
    x, y, z = p
    q = (x + 0.11 * ripple(p, 5), y * 3.6 + 0.38 * ripple(p, 4), z)
    n = ripple(q, 6) + 0.44 * ripple(q, 13) + 0.23 * ripple(p, 41)
    belt = 0.24 * exp(-(((lat - 5) / 9) ** 2)) + 0.26 * exp(-(((abs(lat) - 52) / 13) ** 2)) - 0.22 * exp(-(((abs(lat) - 24) / 9) ** 2))
    return n + belt - 0.40 - max(0, abs(lat) - 68) * 0.06


def clouds():
    points, faces = icosphere(42, globe_mesh=True)
    points, field, _, thick = cut(points, faces, [cloud(p) for p in points])
    m = [], []

    def colour(i):
        d = min(1, max(0, field[i]) / 0.52)
        return mx((211, 233, 250), (255, 255, 255), d) + (opacity(8 + 148 * d),)

    surface(m, points, thick, colour, 1.015)
    return m


# --- Himmelsobjekte --------------------------------------------------------------------------------------------------
def plate(m, shape, thick, colour, place=None, axis=0):
    """Flaches Bauteil. shape = Umriss, axis = Achse der Dicke: 0 (y, z), 1 (x, z), 2 (x, y)"""
    rings = []
    for side in (-thick / 2, thick / 2):
        rings.append([(side, a, b) if axis == 0 else (a, side, b) if axis == 1 else (a, b, side) for a, b in shape])
    old = m.m
    m.m = old @ place if place else old
    m.loft(rings, colour)
    m.m = old


def box(m, c, size, colour, turn=None):
    """Quader mit zwoelf Dreiecken"""
    x, y, z = (a / 2 for a in size)
    ring = [(-x, -y), (x, -y), (x, y), (-x, y)]
    m.loft([[tuple(V(c) + ((turn @ V((a, b, d))) if turn else V((a, b, d)))) for a, b in ring] for d in (-z, z)], colour)


def ball(m, c, r, colour):
    """Kleine Kugel als Oktaeder"""
    axes = [V(p) * r for p in ((1, 0, 0), (0, 0, 1), (-1, 0, 0), (0, 0, -1), (0, 1, 0), (0, -1, 0))]
    m.add([tuple(V(c) + a) for a in axes], [(i, (i + 1) % 4, k) for i in range(4) for k in (4, 5)], colour)


def by_ring(colours):
    return lambda ring, i, p: colours[min(ring, len(colours) - 1)]


def ship():
    """Bauchige Rakete mit drei Flossen und Bullaugen"""
    m = Mo("skyShip")
    prof = [(-0.36, 0.055), (-0.30, 0.092), (-0.12, 0.128), (0.04, 0.130), (0.05, 0.133), (0.10, 0.128), (0.11, 0.122), (0.24, 0.092), (0.25, 0.088), (0.36, 0.045), (0.44, 0.012), (0.50, 0.004)]
    m.lathe((0, 0, 0), (0, 0, 1), prof, by_ring([DARK, CREAM, CREAM, CREAM, TEAL, TEAL, CREAM, CREAM, RUST, RUST, BRASS, BRASS]), 12)
    m.lathe((0, 0, 0), (0, 0, 1), [(-0.42, 0.070), (-0.355, 0.040), (-0.355, 0.001)], GREY, 12)
    m.lathe((0, 0, 0), (0, 0, 1), [(-0.47, 0.004), (-0.42, 0.052), (-0.41, 0.052)], CYAN, 10)
    for i in range(3):
        a = RZ(tau * i / 3)
        plate(m, [(0.085, -0.30), (0.115, -0.08), (0.20, -0.20), (0.255, -0.36), (0.262, -0.50), (0.225, -0.47), (0.16, -0.38)], 0.020, RUST, a)
        m.tube([a @ V((0, 0.262, z)) for z in (-0.50, -0.40, -0.30)], lambda t: 0.020 - 0.017 * t * t, BRASS, 5)
    for side in (-1, 1):
        for z in (-0.02, 0.17):
            r = 0.129 if z < 0.1 else 0.108
            m.lathe((side * r * 0.90, r * 0.42, z), (side, 0.45, 0), [(-0.012, 0.030), (0.008, 0.028)], BRASS, 8)
            m.lathe((side * r * 0.90, r * 0.42, z), (side, 0.45, 0), [(0.006, 0.020), (0.012, 0.018)], YELLOW, 8)
    return m


def plane():
    """Verkehrsflugzeug mit gepfeilten Fluegeln und vier Triebwerken"""
    m = Mo("skyPlane")
    prof = [(-0.50, 0.010), (-0.42, 0.024), (-0.26, 0.046), (0.30, 0.048), (0.40, 0.042), (0.47, 0.024), (0.50, 0.004)]
    m.lathe((0, 0, 0), (0, 0, 1), prof, by_ring([RUST, RUST, CREAM, CREAM, CREAM, STEEL, STEEL]), 12)
    for s in (-1, 1):
        plate(m, [(s * 0.02, 0.16), (s * 0.46, -0.14), (s * 0.47, -0.20), (s * 0.20, -0.09), (s * 0.02, -0.08)], 0.014, STEEL, T(0, -0.018, 0) @ RZ(s * 0.07), 1)
        plate(m, [(s * 0.01, -0.34), (s * 0.17, -0.45), (s * 0.17, -0.49), (s * 0.01, -0.45)], 0.010, STEEL, T(0, 0.018, 0), 1)
        plate(m, [(s * 0.40, -0.095), (s * 0.47, -0.145), (s * 0.475, -0.205), (s * 0.40, -0.175)], 0.018, RUST, T(0, -0.018, 0) @ RZ(s * 0.07), 1)
        for x, z in ((0.155, 0.055), (0.295, -0.040)):
            m.lathe((s * x, -0.040, z), (0, 0, 1), [(-0.075, 0.012), (-0.02, 0.026), (0.055, 0.026), (0.060, 0.020), (0.045, 0.001)], by_ring([DARK, TEAL, TEAL, BRASS, SOOT]), 8)
        for z in range(6):
            box(m, (s * 0.0455, 0.012, 0.27 - z * 0.085), (0.008, 0.016, 0.036), YELLOW) if z % 2 == 0 else None
        plate(m, [(0.012, 0.30), (0.012, -0.24), (-0.004, -0.24), (-0.004, 0.30)], 0.003, TEAL, T(s * 0.0475, 0, 0))
    plate(m, [(0.02, -0.30), (0.17, -0.45), (0.175, -0.50), (0.02, -0.46)], 0.014, RUST)
    box(m, (0, 0.032, 0.415), (0.050, 0.018, 0.040), SOOT)
    return m


def ufo():
    """Flache Untertasse mit Glaskuppel, Lichterkranz und leuchtendem Bauch"""
    m = Mo("skyUfo")
    prof = [(-0.115, 0.12), (-0.085, 0.22), (-0.030, 0.42), (-0.012, 0.495), (0.012, 0.50), (0.030, 0.44), (0.075, 0.24), (0.095, 0.18)]
    m.lathe((0, 0, 0), (0, 1, 0), prof, by_ring([GREY, GREY, STEEL, BRASS, BRASS, STEEL, STEEL, TEAL]), 24)
    m.lathe((0, 0, 0), (0, 1, 0), [(-0.140, 0.05), (-0.112, 0.115)], CYAN, 12)
    m.lathe((0, 0, 0), (0, 1, 0), [(0.090, 0.165), (0.150, 0.150), (0.200, 0.105), (0.225, 0.050), (0.230, 0.001)], (120, 206, 214), 14)
    m.tube([(0, 0.225, 0), (0, 0.300, 0)], 0.007, BRASS, 5)
    ball(m, (0, 0.310, 0), 0.026, FIRE)
    for i in range(8):
        a = tau * (i + 0.5) / 8
        lamp = [[(0.345 * sin(a) + r * sin(tau * k / 6), y, 0.345 * cos(a) + r * cos(tau * k / 6)) for k in range(6)] for y, r in ((0.040, 0.032), (0.074, 0.020))]
        m.loft(lamp, YELLOW if i % 2 else CYAN)
    return m


def probe():
    """Raumsonde: Schuessel nach vorn, goldener Kasten, zwei Sonnensegel und Messausleger"""
    m = Mo("skyProbe")
    box(m, (0, 0, -0.02), (0.15, 0.15, 0.17), BRASS)
    box(m, (0, 0, -0.115), (0.10, 0.10, 0.03), DARK)
    m.lathe((0, 0, 0), (0, 0, 1), [(0.085, 0.02), (0.110, 0.09), (0.165, 0.165), (0.172, 0.165), (0.122, 0.085), (0.110, 0.035), (0.106, 0.001)], by_ring([GREY, STEEL, CREAM, CREAM, CREAM, STEEL, RUST]), 16)
    for i in range(3):
        a = tau * i / 3
        m.tube([(0.135 * sin(a), 0.135 * cos(a), 0.150), (0, 0, 0.275)], 0.004, GREY, 3)
    ball(m, (0, 0, 0.275), 0.024, CYAN)
    blue, line = (36, 66, 140), (120, 160, 214)
    for s in (-1, 1):
        m.tube([(s * 0.07, 0, -0.03), (s * 0.17, 0, -0.03)], 0.008, STEEL, 5)
        for k in range(3):
            x = 0.165 + k * 0.113
            box(m, (s * (x + 0.0525), 0, -0.03), (0.105, 0.012, 0.21), blue)
            plate(m, [(s * (x + 0.01), 0.004), (s * (x + 0.095), 0.004), (s * (x + 0.095), -0.004), (s * (x + 0.01), -0.004)], 0.018, line, T(0, 0, -0.03), 1)
    m.tube([(0, 0.06, -0.08), (0.02, 0.30, -0.20)], 0.006, STEEL, 4)
    box(m, (0.02, 0.31, -0.205), (0.04, 0.05, 0.04), CREAM)
    m.tube([(0, -0.07, -0.05), (0, -0.27, -0.13)], 0.005, STEEL, 4)
    ball(m, (0, -0.28, -0.134), 0.028, RUST)
    return m


def capsule():
    """Landekapsel: stumpfer Kegel mit Hitzeschild, Fenstern und Andockring"""
    m = Mo("skyCapsule")
    prof = [(-0.42, 0.10), (-0.375, 0.34), (-0.33, 0.45), (-0.29, 0.47), (-0.25, 0.45), (-0.24, 0.445), (-0.14, 0.385), (-0.12, 0.372), (0.20, 0.180), (0.24, 0.165), (0.25, 0.130), (0.36, 0.125), (0.37, 0.150), (0.42, 0.150), (0.43, 0.10), (0.38, 0.001)]
    m.lathe((0, 0, 0), (0, 0, 1), prof, by_ring([(255, 120, 40, GLOW), (190, 70, 34), SOOT, SOOT, SOOT, CREAM, CREAM, RUST, CREAM, TEAL, GREY, GREY, BRASS, BRASS, DARK, DARK]), 16)
    slope = atan2(0.372 - 0.180, 0.32)
    for i in range(4):
        a = tau * (i + 0.5) / 4
        z = 0.02
        r = 0.372 - (z + 0.12) * 0.6
        n = V((sin(a) * cos(slope), cos(a) * cos(slope), sin(slope)))
        c = V((r * sin(a), r * cos(a), z))
        m.lathe(c, n, [(-0.02, 0.070), (0.014, 0.064)], BRASS, 8)
        m.lathe(c, n, [(0.010, 0.048), (0.020, 0.044)], CYAN, 8)
    for i in range(4):
        a = tau * i / 4
        box(m, (0.425 * sin(a), 0.425 * cos(a), -0.185), (0.075, 0.075, 0.09), STEEL, Matrix.Rotation(-a, 3, "Z"))
    return m


def turbine():
    """Abgerissenes Triebwerk: offene Gondel mit Schaufelrad, Heckkonus und geknicktem Halter"""
    m = Mo("skyTurbine")
    # Gerollte Einlauflippe, Mantel, Innenkanal und versetzte Fanschaufeln.
    axis = (0,0,1)
    def spin(profile, colours, segments=48):
        m.lathe((0,0,0),axis,profile,by_ring(colours),segments)
    porcelain = (242,245,249)
    spin([(-.35,.192),(-.32,.21),(-.29,.223),(-.26,.235),(-.22,.25),
          (-.13,.278),(-.02,.296),(.1,.304),(.21,.306),(.23,.306),
          (.32,.301),(.36,.295),(.381,.286),(.39,.267),(.385,.253),
          (.365,.242),(.31,.237),(.18,.234),(.15,.228),(.14,.004)],
         [DARK,STEEL,DARK,TEAL,TEAL,porcelain,porcelain,porcelain,porcelain,
          RUST,RUST,STEEL,porcelain,STEEL,GREY,DARK,GREY,DARK,SOOT,SOOT])
    spin([(-.49,.008),(-.45,.055),(-.39,.097),(-.35,.121),(-.348,.18),
          (-.37,.19),(-.34,.197)], [STEEL,GREY,DARK,SOOT,FIRE,BRASS,STEEL])
    spin([(.155,.077),(.214,.073),(.26,.061),(.302,.034),(.312,.009)],
         [DARK,TEAL,BRASS,STEEL,CREAM],32)
    for z,r in [(-.185,.264),(.09,.305)]:
        m.torus((0,0,z),axis,r,.0065,STEEL,48,6)
    for i in range(18):
        rings=[]
        for j in range(6):
            u=j/5
            a=tau*i/18+.38*u*u
            r=.055+.179*u
            w=.012+.025*u
            rings.append([((r+y)*cos(a)-x*sin(a),(r+y)*sin(a)+x*cos(a),.215+x*(1.1-.55*u))
                          for x,y in [(-w,0),(0,.007),(w,0),(0,-.004)]])
        m.loft(rings,lambda j,k,p: [STEEL,GREY,DARK,SOOT][k])
    for i in range(10):
        a=tau*i/10
        m.tube([(r*cos(a),r*sin(a),z) for z,r in [(-.18,.265),(-.12,.283),(-.02,.297),(.09,.305)]],.003,DARK,5)
    plate(m, [(0.27, 0.16), (0.42, 0.06), (0.40, 0.00), (0.47, -0.05), (0.41, -0.10), (0.43, -0.17), (0.25, -0.16)], 0.045, TEAL)
    m.tube([(0.01, 0.40, -0.02), (0.03, 0.47, -0.04), (0.10, 0.50, -0.09)], 0.010, BRASS, 5)
    m.tube([(-0.01, 0.40, -0.12), (-0.05, 0.46, -0.16), (-0.05, 0.52, -0.23)], 0.008, RUST, 5)
    return m


def fragment():
    """Gewoelbtes Stueck Bordwand mit gezacktem Rand, Spanten und abgerissenem Rohr"""
    m = Mo("skyFragment")
    rnd = random.Random(5)
    n = 48
    edge = [(0.95 - .16*rnd.random() - (.12 if i%7==0 else 0)) for i in range(n)]

    def at(x, z, lift):
        bend = 1.9 * x
        r = 0.42 + lift
        return (r * sin(bend), r * cos(bend) - 0.36 + 0.12 * z * z + 0.10 * x * z, z)

    for lift, outer in ((0.012, 1), (-0.012, 0)):
        rings = []
        for q in (1,.95,.90,.82,.74,.66,.58,.50,.42,.34,.26,.18,.10,.03):
            rings.append([at(0.36 * q * e * sin(tau * i / n), 0.52 * q * e * cos(tau * i / n), lift) for i, e in enumerate(edge)])
        paint = (lambda ring, i, p: SOOT if ring == 0 else RUST if -0.10 < p[2] < 0.06 else (237,241,247)) if outer else GREY
        m.loft(rings, paint, (0, 1))
    rim = [[at(0.36 * e * sin(tau * i / n), 0.52 * e * cos(tau * i / n), lift) for i, e in enumerate(edge)] for lift in (0.012, -0.012)]
    m.loft(rim, STEEL, (0, 0))
    for z in (-0.24, 0.0, 0.24):
        m.tube([at(x, z, -0.030) for x in (-0.27, -0.13, 0, 0.13, 0.25)], 0.020, BRASS if z else TEAL, 4)
    m.tube([at(-0.10, -0.30, -0.05), at(-0.10, 0.10, -0.05), at(-0.12, 0.34, -0.09), at(-0.20, 0.50, -0.16)], 0.018, TEAL, 6)
    m.tube([at(0.12, -0.36, -0.05), at(0.12, 0.16, -0.05), at(0.10, 0.28, -0.12)], 0.012, RUST, 5)
    ball(m, at(0.10, 0.28, -0.12), 0.028, FIRE)
    # Bullauge mit gewölbter Scheibe, Dichtung und versenkten Fassungen.
    window = [[at(.095+q*sin(tau*i/32),.157+q*cos(tau*i/32),h)
               for i in range(32)] for q,h in ((.108,.008),(.102,.025),(.094,.034),
               (.081,.034),(.076,.024),(.071,.027),(.046,.039),(.01,.044))]
    m.loft(window,by_ring([DARK,STEEL,BRASS,BRASS,SOOT,TEAL,(60,149,183),(160,224,239)]))
    for k in range(10):
        a=tau*k/10
        m.ell(at(.095+.089*sin(a),.157+.089*cos(a),.035),(.006,)*3,STEEL,8,5)
    for z in (-.194,-.155):
        m.tube([at(-.24+.02*i,z,.014) for i in range(25)],.005,STEEL,6)
    for i in range(7):
        x=-.203+i*.031
        m.tube([at(x,z,.015) for z in (.078,.12,.17,.21)],.009,DARK,6)
    return m


def meteor():
    """Kantiger Brocken mit Kratern, vorn gluehend"""
    m = Mo("skyMeteor")
    points, faces = icosphere(6)
    pits = [(V(d).normalized(), r) for d, r in (((1, 0.4, 0.1), 0.50), ((-0.8, 0.6, -0.3), 0.55), ((0.2, -1, -0.1), 0.48), ((-0.4, -0.5, -0.8), 0.45), ((0.3, 0.9, -0.6), 0.40))]
    out, heat = [], []
    for p in points:
        r = 1 + 0.30 * noise.noise(p * 1.4 + V((4, 1, 2))) + 0.16 * noise.noise(p * 3.6)
        dent = 0
        for d, w in pits:
            x = p.angle(d) / w
            dent = max(dent, 1 - x * x) if x < 1 else dent
        r -= 0.20 * dent
        out.append(V((p.x * 0.78, p.y * 0.72, p.z * (1.0 if p.z > 0 else 1.15))) * r)
        heat.append((p.z + 0.35 * noise.noise(p * 3), dent))

    def colour(i, p):
        h, dent = heat[i]
        if h > 0.80:
            return (255, 214, 110, GLOW)
        if h > 0.55:
            return FIRE
        if h > 0.35:
            return (196, 70, 34)
        return mx((116, 98, 88), (58, 50, 52), min(1, dent * 1.5))

    m.add(out, faces, colour)
    return m


def trail():
    """Schweif: schlanker Kern, dahinter fuenf auslaufende Straehnen. Alpha nimmt nach hinten ab"""
    m = Mo("skyTrail")
    rnd = random.Random(11)

    def fade(z):
        return opacity(235 * max(0, 1 + z) ** 0.8 + 6)

    def strand(line, sides, turn):
        rings = [[(x + r * cos(turn + tau * i / sides), y + r * sin(turn + tau * i / sides), z) for i in range(sides)] for x, y, z, r in line]
        m.loft(rings, lambda ring, i, p: (255, 255, 255, fade(p[2])))

    strand([(0, 0, 0, 0.10), (0, 0, -0.10, 0.24), (0, 0, -0.30, 0.34), (0.02, 0.01, -0.50, 0.30), (0.03, 0.0, -0.66, 0.15), (0.03, -0.01, -0.78, 0.004)], 8, 0)
    for i in range(5):
        a = tau * i / 5 + 0.3
        end = (-1, -0.86, -0.95, -0.80, -0.91)[i]
        out = 0.34 + 0.05 * rnd.random()
        line = [(0.12, -0.18, 0.05), (0.21, -0.36, 0.13), (0.28, -0.56, 0.13), (out, (end - 0.62) / 2, 0.08), (out + 0.07, end, 0.003)]
        strand([(d * cos(a + 0.25 * z), d * sin(a + 0.25 * z), z, r) for d, z, r in line], 5, a)
    return m


# --- Ausgabe ---------------------------------------------------------------------------------------------------------
def fit(m):
    """Mitte in den Ursprung, groesste Ausdehnung 1"""
    low, high = ([f(p[k] for p in m.v) for k in range(3)] for f in (min, max))
    size = max(b - a for a, b in zip(low, high))
    m.v = [tuple((p[k] - (low[k] + high[k]) / 2) / size for k in range(3)) for p in m.v]
    return m


def fit_trail(m):
    """Laenge genau 1 ab z = 0, Querschnitt mittig und je Achse genau 1 breit"""
    low, high = ([f(p[k] for p in m.v) for k in range(3)] for f in (min, max))
    m.v = [((p[0] - (low[0] + high[0]) / 2) / (high[0] - low[0]), (p[1] - (low[1] + high[1]) / 2) / (high[1] - low[1]), (p[2] - high[2]) / (high[2] - low[2])) for p in m.v]
    return m


def finish(m, shell=False):
    """Blender-Objekt mit Umlaufsinn fuer Unity: Der Achsentausch in lumen.py spiegelt, deshalb hier nach innen drehen"""
    o = m.build()
    if not shell:
        b = bmesh.new()
        b.from_mesh(o.data)
        bmesh.ops.recalc_face_normals(b, faces=b.faces)
        bmesh.ops.reverse_faces(b, faces=b.faces)
        b.to_mesh(o.data)
        b.free()
    return o


def replace_shells(shells):
    """Wie lumen.pack, direkt in Spielachsen. Alle weiteren Bloecke unveraendert lassen."""
    import struct

    data = SKY.read_bytes()
    count, = struct.unpack_from("<i", data)
    pos = 4
    out = bytearray(data[:pos])
    pending = dict(shells)
    for _ in range(count):
        name, nv, ni = struct.unpack_from("<16sii", data, pos)
        end = pos + 24 + 16 * nv + 4 * ni
        if nv <= 0 or ni <= 0 or ni % 3 or end > len(data):
            raise ValueError("Ungueltiger Modellblock")
        mesh = pending.pop(name.rstrip(b"\0").decode("ascii"), None)
        if mesh is None:
            out.extend(data[pos:end])
        else:
            vertices, faces = mesh
            out.extend(struct.pack("<16sii", name, len(vertices), 3 * len(faces)))
            for p, c in vertices:
                rgba = (*c, 255) if len(c) == 3 else c
                out.extend(struct.pack("<3f4B", *p, *map(round, rgba)))
            for face in faces:
                out.extend(struct.pack("<3i", *face))
        pos = end
    if pending or pos != len(data):
        raise ValueError("Unvollstaendige SkyModels.bytes")
    SKY.write_bytes(out)


def orbit():
    """Zusatzmodelle und RGB-Karte ohne Blender mit python Blender/build_sky.py --orbit."""
    import struct
    pack = struct.pack
    models = {}
    for kind in ("mars", "venus", "moon", "saturn", "comet"):
        points, faces = icosphere(7 if kind == "comet" else 14, True)
        vertices = []
        for p in points:
            x, y, z = p
            n = ripple(p, 5) + .32 * ripple(p, 19)
            u = max(0, min(1, .52 + n))
            if kind == "mars":
                c = mx((99, 34, 20), (244, 125, 62), u) if abs(y)<.94 else (245,223,191)
            elif kind == "venus":
                c = mx((185,107,39), (255,246,191), .5+.5*sin(25*y+4*n))
            elif kind == "saturn":
                c = mx((172,114,70), (255,237,182), .55+.3*sin(38*y+n)+.14*sin(82*y))
            else:
                c = mx((58,64,78), (223,230,232), u)
                if kind == "comet":
                    p = (x*(1+.18*n), y*.78, z*1.35)
            vertices.append((p,c))
        models[kind] = vertices, faces
    vertices, faces = [], []
    for r,w,c in [(1.26,.17,(180,147,98)),(1.44,.32,(244,212,159)),(1.84,.12,(209,191,164)),(2,.035,(230,212,183))]:
        for j in range(97):
            a = tau*j/96
            i = len(vertices)
            vertices.extend([((cos(a)*d,0,sin(a)*d),c) for d in (r,r+w)])
            if j:
                faces.extend([(i-2,i-1,i),(i,i-1,i+1),(i,i-1,i-2),(i+1,i-1,i)])
    models["saturnRings"] = vertices,faces
    with SKY.with_name("Orbit.bytes").open("wb") as out:
        out.write(pack("<i",len(models)))
        for key,(verts,faces) in models.items():
            out.write(pack("<16sii",key.encode(),len(verts),len(faces)*3))
            for p,c in verts:
                out.write(pack("<3f4B",*p,*map(round,c),255))
            for f in faces:
                out.write(pack("<3i",*f))
    from build_planet_atlases import paint
    paint(True)
    paint(False)


if "--orbit" in sys.argv:
    orbit()
    sys.exit(0)

shells = {"earth": earth(), "earthClouds": clouds()}
if EARTH_ONLY:
    replace_shells(shells)
else:
    objects = []
    for name, (vertices, faces) in shells.items():
        m = Mo(name)
        m.add([p for p, c in vertices], faces, lambda i, p: vertices[i][1])
        objects.append(finish(m, True))
    objects += [finish(fit(make())) for make in (ship, plane, ufo, probe, capsule, turbine, fragment, meteor)]
    objects.append(finish(fit_trail(trail())))
    lumen.save(str(SKY), objects)
