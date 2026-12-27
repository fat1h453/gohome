"""Gesichter der Spielfigur: je Geschlecht vier Ausdruecke, die im Spiel an HP-Schwellen wechseln.

Wird von build_player_gear.py aufgerufen. Namen: face + Geschlecht (0 Mann, 1 Frau) + Stufe
(0 gesund, 1 angeschlagen, 2 verletzt, 3 kritisch, 4 schlafend), Auswahl in Player/Fernlicht.Expression.cs.
Kopfform, Ohren und Nase stammen unveraendert aus Lumen.bytes, damit Frisuren, Kappe und Haube weiter passen.
Augen, Brauen, Mund und Wunden sind aufgelegte Koerper, die der Kopfform folgen. Alle Masse in Metern, Ursprung =
Kopfmitte. Links = x negativ. Alpha 41 = Hautton, 82 = Haarfarbe, dadurch passen Prellungen und Brauen zu jeder Wahl.
"""
import math
import random

from mathutils import Vector

from player_cloth import SKIN, Wrap, add_piece, inside, original
from player_shapes import Shape

HAIR = 82
BASE = (246, 246, 246, SKIN)
WHITE = (252, 248, 238)
IRIS = ((52, 110, 116), (74, 112, 64))  # Mann petrol, Frau gruen
PUPIL = (14, 18, 26)
LASH = (34, 24, 28)
BROW = (128, 128, 128, HAIR)
LINE = (112, 52, 46)
MAW = (74, 22, 30)
TEETH = (244, 238, 224)
TONGUE = (206, 92, 92)
CUT = (166, 40, 36)
PLASTER = (232, 176, 122)
SWEAT = (176, 222, 246)

EYE_X, EYE_Y = 0.082, 0.004
SLEEPING = 4  # fuenftes Gesicht, siehe UI/Fernlicht.Farewell.cs


class Head:
    def __init__(self, shape, wrap):
        self.shape, self.wrap = shape, wrap

    def on(self, x, y, off):
        return tuple(self.wrap.front(x, y, off))

    def dome(self, outline, low, high, color, rim=None, foot=True):
        """Flacher Knopf auf der Haut. low/high = Abstand am Rand und in der Mitte, rim = andere Farbe am Rand."""
        cx = sum(p[0] for p in outline) / len(outline)
        cy = sum(p[1] for p in outline) / len(outline)
        rings = [(1.0, -0.004)] if foot else []
        rings += [(1.0, low), (0.72, low + (high - low) * 0.6), (0.36, low + (high - low) * 0.92)]
        points, colors, faces, n = [], [], [], len(outline)
        for k, (size, off) in enumerate(rings):
            points += [self.on(cx + (x - cx) * size, cy + (y - cy) * size, off) for x, y in outline]
            edge = rim is not None and k <= (1 if foot else 0)
            colors += [rim if edge else color] * n
        for r in range(len(rings) - 1):
            faces += [(r * n + i, r * n + (i + 1) % n, (r + 1) * n + (i + 1) % n, (r + 1) * n + i) for i in range(n)]
        last = (len(rings) - 1) * n
        points.append(self.on(cx, cy, high))
        colors.append(color)
        faces += [(last + i, last + (i + 1) % n, len(points) - 1) for i in range(n)]
        base = len(self.shape.points)
        self.shape.points += points
        self.shape.colors += colors
        self.shape.faces += [tuple(base + i for i in f) for f in faces]

    def stroke(self, path, widths, high, color, low=0.0):
        """Wulst entlang eines Pfads, an den Enden spitz oder stumpf je nach widths."""
        rows = []
        for i, (x, y) in enumerate(path):
            a, b = path[max(0, i - 1)], path[min(len(path) - 1, i + 1)]
            dx, dy = b[0] - a[0], b[1] - a[1]
            size = math.hypot(dx, dy) or 1
            w = widths[i] / 2
            nx, ny = -dy / size * w, dx / size * w
            rows.append(
                [
                    self.on(x + nx, y + ny, low - 0.003),
                    self.on(x + nx * 0.8, y + ny * 0.8, low + (high - low) * 0.6),
                    self.on(x, y, high),
                    self.on(x - nx * 0.8, y - ny * 0.8, low + (high - low) * 0.6),
                    self.on(x - nx, y - ny, low - 0.003),
                ]
            )
        self.shape.rings(rows, color)

    def curve(self, a, b, c, w0, w1, w2, high, color, steps=8, low=0.0):
        path, widths = [], []
        for i in range(steps + 1):
            t = i / steps
            path.append(tuple((1 - t) ** 2 * a[k] + 2 * t * (1 - t) * b[k] + t * t * c[k] for k in (0, 1)))
            widths.append((1 - t) ** 2 * w0 + 2 * t * (1 - t) * w1 + t * t * w2)
        self.stroke(path, widths, high, color, low)


def oval(cx, cy, rx, ry, sides=16, tilt=0.0, low=None):
    points = []
    for i in range(sides):
        t = math.tau * i / sides
        dx, dy = rx * math.cos(t), (ry if math.sin(t) > 0 or low is None else low) * math.sin(t)
        points.append((cx + dx * math.cos(tilt) - dy * math.sin(tilt), cy + dx * math.sin(tilt) + dy * math.cos(tilt)))
    return points


def clipped(outline, limit):
    """Zieht Punkte, die ausserhalb von limit liegen, zur Mitte der gemeinsamen Flaeche."""
    common = [p for p in outline if inside(p, limit)] or [
        (sum(p[0] for p in limit) / len(limit), sum(p[1] for p in limit) / len(limit))
    ]
    cx = sum(p[0] for p in common) / len(common)
    cy = sum(p[1] for p in common) / len(common)
    result = []
    for x, y in outline:
        t = 1.0
        while t > 0 and not inside((cx + (x - cx) * t, cy + (y - cy) * t), limit):
            t -= 0.02
        result.append((cx + (x - cx) * t, cy + (y - cy) * t))
    return result


def socket(head, cx, cy, side, width):
    """Schatten der Augenhoehle, innen zur Nase hin am tiefsten."""
    glow(head, cx - side * 0.006, cy + 0.006, width * 1.38, 0.050, (196, 168, 172))
    glow(head, cx - side * width * 0.92, cy + 0.012, 0.017, 0.030, (164, 132, 140))


def relief(head, g, mouth_low):
    """Wangenknochen, Nasolabialfalte, Philtrum und Kinn geben dem Gesicht Tiefe, in jedem Ausdruck gleich."""
    for side in (-1, 1):
        head.dome(oval(side * 0.121, -0.047, 0.043, 0.025, 18, side * 0.42), 0.0, 0.0125 if g else 0.0145, (250, 242, 238, SKIN))
        glow(head, side * 0.128, -0.088, 0.034, 0.022, (206, 184, 186), side * 0.5)
        head.curve((side * 0.040, -0.052), (side * 0.068, -0.066), (side * 0.076, -0.098), 0.003, 0.0085, 0.002, 0.0060, (212, 178, 172, SKIN), 7)
        head.stroke([(side * 0.0075, -0.066), (side * 0.0085, -0.082)], [0.006, 0.004], 0.0052, (250, 242, 238, SKIN))
    chin = min(mouth_low - 0.022, -0.136)
    head.dome(oval(0, chin, 0.036 if g else 0.045, 0.017, 18), 0.0, 0.0100 if g else 0.0125, (250, 242, 238, SKIN))
    glow(head, 0, mouth_low - 0.004, 0.030, 0.007, (206, 180, 178))


def eye(head, g, side, top, bottom, look=(0, 0), droop=0.0, shut=1.0):
    """Auge. top/bottom = Oeffnung nach oben und unten, droop senkt den aeusseren Winkel, shut kappt oben (Lid)."""
    cx, cy, width = side * EYE_X, EYE_Y, 0.044
    outline = []
    for i in range(20):
        t = math.tau * i / 20
        x, y = width * math.cos(t), math.sin(t) * (top if math.sin(t) > 0 else bottom)
        y = min(y, top * shut)
        y -= droop * (x * side + width) / (2 * width)
        outline.append((cx + x, cy + y))
    # Augenhoehle und gewoelbter Augapfel: Lider, Iris und Pupille liegen darauf und werfen eigene Schatten
    socket(head, cx, cy, side, width)
    head.dome(outline, 0.004, 0.0125, WHITE)
    ix, iy = cx + look[0], cy + look[1]
    head.dome(clipped(oval(ix, iy, 0.0235, 0.0265), outline), 0.0122, 0.0146, IRIS[g], foot=False)
    head.dome(clipped(oval(ix, iy - 0.004, 0.0170, 0.0165, 14), outline), 0.0143, 0.0152, tuple(min(255, round(c * 1.45)) for c in IRIS[g]), foot=False)
    head.dome(clipped(oval(ix, iy, 0.0125, 0.0150, 12), outline), 0.0154, 0.0160, PUPIL, foot=False)
    head.dome(clipped(oval(ix - 0.008, iy + 0.010, 0.0056, 0.0062, 8), outline), 0.0168, 0.0174, (255, 255, 255), foot=False)
    # Oberlid mit Wimpernkante, dazu eine Hautfalte darueber
    upper = sorted((p for p in outline[0:11]), key=lambda p: p[0])
    n = len(upper)
    head.stroke(upper, [0.004 + 0.008 * math.sin(math.pi * (i + 0.5) / n) + (0.003 if g else 0) for i in range(n)], 0.0205, LASH, 0.004)
    lid = [(x + (x - cx) * 0.05, y + 0.011 + 0.004 * math.sin(math.pi * i / (n - 1))) for i, (x, y) in enumerate(upper)]
    head.stroke(lid, [0.005 + 0.017 * math.sin(math.pi * (i + 0.3) / n) for i in range(n)], 0.0190, (232, 218, 214, SKIN))
    under = sorted((outline[i % 20] for i in range(11, 20)), key=lambda p: p[0])
    m = len(under)
    head.stroke(under, [0.003 + 0.0050 * math.sin(math.pi * i / (m - 1)) for i in range(m)], 0.0150, (196, 156, 148, SKIN), 0.003)
    bag = [(x + (x - cx) * 0.04, y - 0.0095) for x, y in under]
    head.stroke(bag, [0.002 + 0.010 * math.sin(math.pi * i / (m - 1)) for i in range(m)], 0.0080, (226, 206, 202, SKIN))
    if g:  # Geschwungener Wimpernbogen am aeusseren Winkel
        outer = upper[-1] if side > 0 else upper[0]
        for lift, length in ((0.0, 0.020), (0.008, 0.015)):
            start = (outer[0] - side * lift * 0.9, outer[1] + lift * 0.5)
            head.curve(start, (start[0] + side * length * 0.6, start[1] + 0.001), (start[0] + side * length, start[1] + 0.013), 0.0075, 0.0060, 0.0012, 0.0185, LASH, 5)
    return outline


def closed_eye(head, g, side):
    """Geschlossenes Auge: gewoelbtes Lid in Hautfarbe, darunter die Wimpernkante als weicher Bogen."""
    cx, cy, width = side * EYE_X, EYE_Y, 0.046
    socket(head, cx, cy, side, width)
    head.dome(oval(cx, cy + 0.002, width, 0.026, 18), 0.004, 0.0165, (236, 222, 218, SKIN))
    steps = 9
    path = [(cx - width + 2 * width * i / (steps - 1), cy - 0.004 - 0.018 * math.sin(math.pi * i / (steps - 1))) for i in range(steps)]
    head.stroke(path, [0.004 + (0.009 if g else 0.007) * math.sin(math.pi * (i + 0.3) / steps) for i in range(steps)], 0.0170, LASH)
    if g:
        for k in (0, 1, 2):  # Wimpern am aeusseren Rand
            x = cx + side * width * (0.55 + 0.22 * k)
            y = cy - 0.016 + 0.006 * k
            head.stroke([(x, y), (x + side * 0.010, y - 0.011)], [0.0042, 0.0020], 0.0160, LASH)


def brow(head, g, side, inner, middle, outer):
    """Braue aus drei Hoehen: innen, Mitte, aussen. Darunter liegt ein Wulst aus Haut."""
    thick = 0.013 if g else 0.021
    ridge = 0.026 if g else 0.034
    head.curve(
        (side * 0.022, inner - 0.006), (side * 0.088, middle * 2 - (inner + outer) / 2 - 0.004), (side * 0.146, outer - 0.006),
        ridge * 0.6, ridge * 1.3, ridge * 0.35, 0.0115 if g else 0.0140, (242, 234, 232, SKIN), 10,
    )
    head.curve(
        (side * 0.034, inner), (side * 0.088, middle * 2 - (inner + outer) / 2), (side * 0.138, outer),
        thick * 0.8, thick * 1.5, thick * 0.3, 0.0205, BROW, 9,
    )


def scratch(head, x, y, length, tilt, marks=2, gap=0.013):
    for k in range(marks):
        ox, oy = -math.sin(tilt) * gap * k, math.cos(tilt) * gap * k
        size = length * (1 - 0.22 * k)
        a = (x + ox - math.cos(tilt) * size / 2, y + oy - math.sin(tilt) * size / 2)
        b = (x + ox + math.cos(tilt) * size / 2, y + oy + math.sin(tilt) * size / 2)
        middle = ((a[0] + b[0]) / 2 + 0.004, (a[1] + b[1]) / 2 + 0.003)
        head.curve(a, middle, b, 0.0025, 0.0095, 0.0020, 0.0060, CUT, 5)


def glow(head, x, y, rx, ry, color, tilt=0.0):
    """Weicher Fleck im Hautton, zum Beispiel Wangenrot oder Prellung."""
    outline = oval(x, y, rx, ry, 18, tilt)
    points, colors, faces, n = [], [], [], len(outline)
    for size, part in ((1.0, 0.0), (0.72, 0.45), (0.40, 0.9)):
        points += [head.on(x + (px - x) * size, y + (py - y) * size, 0.0022) for px, py in outline]
        colors += [tuple(round(BASE[k] + (color[k] - BASE[k]) * part) for k in range(3)) + (SKIN,)] * n
    points.append(head.on(x, y, 0.0024))
    colors.append((*color, SKIN))
    for r in range(2):
        faces += [(r * n + i, r * n + (i + 1) % n, (r + 1) * n + (i + 1) % n, (r + 1) * n + i) for i in range(n)]
    faces += [(2 * n + i, 2 * n + (i + 1) % n, 3 * n) for i in range(n)]
    base = len(head.shape.points)
    head.shape.points += points
    head.shape.colors += colors
    head.shape.faces += [tuple(base + i for i in f) for f in faces]


def plaster(head, x, y, tilt, size=1.0):
    def box(w, h):
        points = []
        for sx, sy in ((1, 1), (-1, 1), (-1, -1), (1, -1)):
            for ex, ey in (((1, 0.4), (0.8, 1)) if sx * sy > 0 else ((0.8, 1), (1, 0.4))):
                dx, dy = sx * ex * w / 2, sy * ey * h / 2
                points.append((x + dx * math.cos(tilt) - dy * math.sin(tilt), y + dx * math.sin(tilt) + dy * math.cos(tilt)))
        return points

    head.dome(box(0.070 * size, 0.026 * size), 0.005, 0.0070, PLASTER)
    head.dome(box(0.026 * size, 0.024 * size), 0.0076, 0.0086, (246, 226, 196), foot=False)


def drop(head, x, y, size):
    """Schweisstropfen: oben spitz, unten rund."""
    outline = [(x, y + size * 1.7), (x + size * 0.55, y + size * 0.6), (x + size * 0.8, y - size * 0.1), (x + size * 0.5, y - size * 0.75),
               (x, y - size), (x - size * 0.5, y - size * 0.75), (x - size * 0.8, y - size * 0.1), (x - size * 0.55, y + size * 0.6)]
    head.dome(outline, 0.004, 0.012, SWEAT)
    head.dome(oval(x - size * 0.25, y - size * 0.05, size * 0.22, size * 0.3, 6), 0.0125, 0.0135, (255, 255, 255), foot=False)


def stubble(head, mouth_low):
    rng = random.Random(7)
    for i in range(34):
        x = rng.uniform(-0.112, 0.112)
        y = -0.146 + 0.30 * abs(x) ** 1.4 + rng.uniform(-0.010, 0.022)
        if y > mouth_low - 0.012 and abs(x) < 0.062:
            y = mouth_low - 0.014 - rng.uniform(0, 0.006)
        y = max(y, -0.156)
        head.dome(oval(x, y, 0.0028, 0.0050, 5, rng.uniform(-0.5, 0.5)), 0.001, 0.0038, (96, 96, 96, HAIR))


def lips(head, g, a, b, c, thick):
    """Geschlossener Mund, bei der Frau mit farbigen Lippen."""
    if g:
        head.curve((a[0] * 0.86, a[1] + 0.001), (b[0], b[1] + 0.004), (c[0] * 0.86, c[1] + 0.001), 0.006, 0.026, 0.006, 0.0070, (226, 126, 122, SKIN), 9)
    # Unterlippe woelbt sich unter der Mundlinie vor
    under = 0.011 + thick * 0.4
    head.curve((a[0] * 0.70, a[1] - 0.010), (b[0], b[1] - 0.012), (c[0] * 0.70, c[1] - 0.010), 0.004, under * 1.7, 0.004, 0.0120, (232, 150, 144, SKIN) if g else (232, 196, 188, SKIN), 9)
    head.curve(a, b, c, 0.004, thick, 0.004, 0.0125, LINE, 10)


def face(g, stage):
    s = Shape("face%d%d" % (g, stage))
    pieces = original("face%d" % g)
    pieces.sort(key=lambda p: -len(p[0]))
    skull = pieces[0]
    add_piece(s, skull)
    for piece in pieces[1:]:
        xs = [p[0] for p in piece[0]]
        middle = (min(xs) + max(xs)) / 2
        ear = max(abs(x) for x in xs) > 0.24
        nose = abs(middle) < 0.004 and max(p[2] for p in piece[0]) > 0.21
        if ear or nose:
            add_piece(s, piece)
    head = Head(s, Wrap([skull]))
    tall = 0.004 if g else 0.0
    if stage == 0:
        for side in (-1, 1):
            glow(head, side * 0.118, -0.050, 0.040, 0.026, (255, 176, 164) if g else (250, 194, 178))
            eye(head, g, side, 0.036 + tall, 0.024, (side * -0.003, 0.001))
            brow(head, g, side, 0.066, 0.084, 0.064)
        # Laecheln mit Gruebchen
        lips(head, g, (-0.056, -0.088), (0.0, -0.126), (0.056, -0.088), 0.013)
        for side in (-1, 1):
            head.curve((side * 0.060, -0.080), (side * 0.066, -0.088), (side * 0.060, -0.097), 0.002, 0.005, 0.002, 0.0055, (196, 140, 132, SKIN), 4)
        low = -0.112
    elif stage == 1:
        for side in (-1, 1):
            glow(head, side * 0.116, -0.052, 0.034, 0.022, (244, 206, 196))
            eye(head, g, side, 0.033 + tall, 0.021, (side * -0.002, -0.002), 0.002, 0.70)
        brow(head, g, -1, 0.072, 0.072, 0.052)
        brow(head, g, 1, 0.062, 0.066, 0.052)
        # Schiefer, zusammengepresster Mund
        lips(head, g, (-0.046, -0.108), (0.004, -0.096), (0.050, -0.101), 0.012)
        head.curve((-0.052, -0.101), (-0.058, -0.110), (-0.053, -0.119), 0.002, 0.005, 0.002, 0.0055, (186, 128, 122, SKIN), 4)
        scratch(head, 0.124, -0.052, 0.050, 0.45)
        glow(head, -0.095, -0.075, 0.030, 0.016, (150, 134, 120), 0.4)  # Schmutz
        low = -0.106
    elif stage == 2:
        # Schmerz: Brauen innen hoch, ein Auge zugeschwollen, Zaehne zusammengebissen
        glow(head, -0.086, -0.020, 0.056, 0.046, (170, 112, 156))
        eye(head, g, -1, 0.020, 0.012, (0.004, -0.002), 0.005, 0.55)
        eye(head, g, 1, 0.032 + tall, 0.018, (-0.003, -0.003), 0.004, 0.62)
        brow(head, g, -1, 0.066, 0.050, 0.030)
        brow(head, g, 1, 0.080, 0.070, 0.044)
        for side in (-1, 1):  # Zornfalten
            head.curve((side * 0.012, 0.052), (side * 0.009, 0.062), (side * 0.011, 0.076), 0.002, 0.005, 0.002, 0.0055, (178, 124, 118, SKIN), 4)
        teeth_mouth(head, g)
        scratch(head, 0.122, -0.056, 0.058, 0.5, 3)
        scratch(head, -0.050, -0.148 + 0.02, 0.028, -0.7, 1)
        plaster(head, 0.080, 0.112, -0.22)
        drop(head, -0.150, 0.050, 0.0105)
        low = -0.128
    elif stage == SLEEPING:
        # Schlafend beim Beenden des Spiels: Lider zu, entspannte Brauen, kleines Laecheln
        for side in (-1, 1):
            glow(head, side * 0.118, -0.054, 0.042, 0.028, (255, 176, 164) if g else (248, 188, 172))
            closed_eye(head, g, side)
            brow(head, g, side, 0.060, 0.072, 0.052)
        lips(head, g, (-0.034, -0.100), (0.0, -0.116), (0.034, -0.100), 0.011)
        low = -0.112
    else:
        # Am Ende: Lider halb zu, tiefe Schatten, der Mund ringt nach Luft
        for side in (-1, 1):
            glow(head, side * 0.084, -0.022, 0.054, 0.038, (150, 128, 172))
            glow(head, side * 0.126, -0.076, 0.034, 0.026, (196, 202, 232))
            eye(head, g, side, 0.030, 0.013, (side * -0.002, -0.006), 0.006, 0.22 if side > 0 else 0.10)
            brow(head, g, side, 0.092, 0.066, 0.034)
        gasp(head, g)
        scratch(head, 0.126, -0.052, 0.058, 0.5, 3)
        scratch(head, -0.128, -0.056, 0.046, -0.6, 2)
        plaster(head, 0.074, 0.118, -0.22)
        plaster(head, -0.108, -0.098, 0.75, 0.75)
        for x, y, size in ((-0.152, 0.058, 0.0125), (0.158, 0.020, 0.0110), (-0.030, 0.118, 0.0100), (0.142, -0.105 + 0.02, 0.0085)):
            drop(head, x, y, size)
        low = -0.146
    relief(head, g, low)
    if g == 0:
        stubble(head, low)
    return s


def teeth_mouth(head, g):
    """Zusammengebissene Zaehne, Mundwinkel nach unten gezogen."""
    outline = [(-0.056, -0.112), (-0.050, -0.094), (-0.026, -0.086), (0.004, -0.085), (0.034, -0.088), (0.054, -0.097), (0.058, -0.114),
               (0.036, -0.117), (0.008, -0.114), (-0.026, -0.116)]
    big = [(x * 1.10, -0.101 + (y + 0.101) * 1.35) for x, y in outline]
    head.dome(big, 0.0045, 0.0062, (226, 126, 122, SKIN) if g else LINE)
    head.dome(outline, 0.0072, 0.0082, MAW, foot=False)
    inner = [(x * 0.90, -0.1005 + (y + 0.101) * 0.78) for x, y in outline]
    head.dome(inner, 0.0092, 0.0112, TEETH, foot=False)
    head.stroke([(-0.050, -0.105), (-0.02, -0.101), (0.015, -0.100), (0.050, -0.106)], [0.0032] * 4, 0.0128, MAW, 0.009)
    for x in (-0.032, -0.014, 0.004, 0.022, 0.038):
        head.stroke([(x, -0.0885), (x + 0.001, -0.101), (x, -0.1145)], [0.0022, 0.0026, 0.0022], 0.0126, MAW, 0.009)


def gasp(head, g):
    """Offener Mund, der nach Luft schnappt."""
    head.dome(oval(0.002, -0.112, 0.041, 0.025, 18, 0, 0.030), 0.0045, 0.0060, (206, 132, 150, SKIN) if g else LINE)
    mouth = oval(0.002, -0.112, 0.033, 0.018, 18, 0, 0.023)
    head.dome(mouth, 0.0072, 0.0078, MAW, foot=False)
    head.dome(clipped(oval(0.002, -0.130, 0.022, 0.012, 12), mouth), 0.0088, 0.0105, TONGUE, foot=False)
    head.dome(clipped(oval(0.002, -0.095, 0.022, 0.0065, 12), mouth), 0.0088, 0.0100, TEETH, foot=False)


def build():
    return [face(g, stage) for g in (0, 1) for stage in range(SLEEPING + 1)]
