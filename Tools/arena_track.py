"""Streckenplan der Arena: schreibt Unity/Assets/Resources/ArenaTrack.txt, die einzige Quelle fuer Physik und Optik.

py -3 Tools/arena_track.py [vorschau.png]

Das Spiel (World/Fernlicht.ArenaPlan.cs) und Blender/build_arena_world.py lesen nur die Textdatei. Wer die Strecke aendert,
aendert sie hier, startet das Skript und baut danach die Arenamodelle neu.

Masse in Metern bei Arenamassstab 1. Ursprung: Mitte der Barriere am Eingang. x nach rechts, z in die Stadt hinein, die
Arena liegt ganz bei x < 0. Weg (way) ab der Ziellinie in Fahrtrichtung, Querablage nach rechts positiv.
"""
import math
import os
import struct
import sys
import zlib

HALF = 8.0  # Mitte bis Bande
FRONT = 16.0  # Mitte bis Vorderkante der Tribuenen und des Innenfelds
LANE = 5.0  # halbe Breite der Einfahrt
ROWS, DEEP, FIRST, RISE = 5, 5.6, 2.0, 2.9  # Reihen, Tiefe, Hoehe der ersten, Stufe
SEAT = 2.9  # Abstand der Besucher in einer Reihe
BACK = FRONT + ROWS * DEEP + 2  # Rueckwand
EAST = -51.0  # oestlichster Punkt der Mittellinie, dahinter Tribuene bis knapp vor x = 0
EASE = 14.0  # so lang geht die Kruemmung in eine Kurve ueber
STEP = .25
FINISH = 62.0  # Ziellinie so weit hinter dem Anfang der Geraden


def arc(radius, turn):
    return radius * math.radians(abs(turn)), turn


# (Laenge, Drehung): rechts positiv, Beginn am Anfang der Zielgeraden nach Westen. Zwei Laengen schliessen die Runde.
SHAPE = [
    (209, 0),
    arc(65, 78), (23, 0), arc(54, -48), (9, 0), arc(43, 74), (9, 0), arc(42, -46), (11, 0), arc(33, 122),
    (170, 0),
    arc(43, 112),
    (55, 0),
    arc(36, -92), (45, 0), arc(43, 160), (18, 0),
]
LOOSE = 10, 12


def trace(shape):
    bend = []
    for length, turn in shape:
        n = max(1, round(length / STEP))
        bend += [math.radians(turn) / (n * STEP)] * n
    n, w = len(bend), round(EASE / STEP)
    x = z = 0.0
    yaw = math.radians(270)
    path = []
    for i in range(n):
        v = sum(bend[(i + j) % n] for j in range(-(w // 2), w - w // 2)) / w
        path.append((x, z, yaw, v))
        mid = yaw + v * STEP / 2
        x, z, yaw = x + math.sin(mid) * STEP, z + math.cos(mid) * STEP, yaw + v * STEP
    return path, (x, z)


def closed(shape):
    shape = list(shape)
    way = [270 + sum(t for _, t in shape[:i]) for i in range(len(shape))]
    a, b = ((math.sin(math.radians(way[i])), math.cos(math.radians(way[i]))) for i in LOOSE)
    for _ in range(4):
        _, (ex, ez) = trace(shape)
        d = a[0] * b[1] - a[1] * b[0]
        u, v = -(ex * b[1] - ez * b[0]) / d, -(a[0] * ez - a[1] * ex) / d
        for i, more in zip(LOOSE, (u, v)):
            shape[i] = (shape[i][0] + more, 0)
    path, (ex, ez) = trace(shape)
    n = len(path)  # Restfehler gleichmaessig verteilen
    return [(x - ex * i / n, z - ez * i / n, yaw, v) for i, (x, z, yaw, v) in enumerate(path)]


def plan():
    path = closed(SHAPE)
    first = round(FINISH / STEP)
    path = path[first:] + path[:first]
    shift = EAST - max(p[0] for p in path)
    length = len(path) * STEP
    count = round(length / 2)
    points = []
    for i in range(count):
        u = i * len(path) / count
        k = int(u)
        (x0, z0, *_), (x1, z1, *_) = path[k], path[(k + 1) % len(path)]
        points.append((x0 + (x1 - x0) * (u - k) + shift, z0 + (z1 - z0) * (u - k)))
    return points


class Course:
    def __init__(self, points):
        self.at = points
        self.n = n = len(points)
        gaps = [math.dist(points[i], points[(i + 1) % n]) for i in range(n)]
        self.length = sum(gaps)
        self.step = self.length / n

    def frame(self, way):
        u = way / self.step % self.n
        i, t = int(u) % self.n, u % 1
        p = lambda k: self.at[k % self.n]
        x, z = (p(i)[k] + (p(i + 1)[k] - p(i)[k]) * t for k in (0, 1))
        a, b = ((p(k + 1)[0] - p(k - 1)[0], p(k + 1)[1] - p(k - 1)[1]) for k in (i, i + 1))
        dx, dz = a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t
        s = math.hypot(dx, dz)
        return x, z, dx / s, dz / s

    def spot(self, way, off):
        x, z, dx, dz = self.frame(way)
        return x + dz * off, z - dx * off

    def near(self, x, z):
        return min(math.dist(p, (x, z)) for p in self.at)


def png(path, w, h, px):
    raw = b"".join(b"\0" + bytes(px[y * w * 3:(y + 1) * w * 3]) for y in range(h))
    part = lambda tag, data: struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data))
    with open(path, "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n" + part(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0)) + part(b"IDAT", zlib.compress(raw)) + part(b"IEND", b""))


def preview(path, c, stands, lights, scale=2):
    x0, x1, z0, z1 = -560, 20, -70, 330
    w, h = (x1 - x0) * scale, (z1 - z0) * scale
    px = bytearray((30, 60, 35)) * (w * h)

    def disc(x, z, r, color):
        cx, cy, r = (x - x0) * scale, (z1 - z) * scale, r * scale
        for y in range(max(0, int(cy - r)), min(h, int(cy + r) + 1)):
            d = r * r - (y - cy) ** 2
            if d < 0:
                continue
            a, b = max(0, int(cx - d ** .5)), min(w, int(cx + d ** .5) + 1)
            if b > a:
                px[(y * w + a) * 3:(y * w + b) * 3] = bytes(color) * (b - a)

    steps = range(0, int(c.length))
    for s in steps:
        disc(*c.spot(s, 0), FRONT, (60, 110, 60))
    for s in steps:
        disc(*c.spot(s, 0), HALF + 1.2, (200, 160, 40))
    for s in steps:
        disc(*c.spot(s, 0), HALF, (70, 75, 95))
    for k in range(0, 52):
        disc(-k * 1.8, 0, LANE, (95, 90, 110))
    for i, (a, b, side, rows) in enumerate(stands):
        for r in range(rows):
            s = a
            while s < b:
                disc(*c.spot(s, side * (FRONT + (r + .5) * DEEP)), 1.1, ((220, 90, 90), (90, 160, 230), (230, 200, 90))[i % 3])
                s += SEAT / 2
    for s in range(0, int(c.length), 50):
        disc(*c.spot(s, 0), 1.5, (255, 255, 255))
    for way, off in lights:
        disc(*c.spot(way, off), 2, (255, 255, 120))
    disc(*c.spot(0, 0), 5, (255, 40, 40))
    png(path, w, h, px)


# (von, bis, Seite, Reihen): links aussen, rechts im Innenfeld. Luecken: Einfahrt und die Linkskurven (dort Waelle)
STANDS = [
    (-105, -52, -1, 5), (-52, 24, -1, 5), (24, 100, -1, 5), (100, 168, -1, 5), (168, 236, -1, 5),
    (312, 366, -1, 5),
    (420, 495, -1, 5), (495, 580, -1, 5), (580, 665, -1, 5), (665, 750, -1, 5), (750, 810, -1, 5), (810, 866, -1, 5),
    (988, 1030, -1, 5), (1030, 1072, -1, 5),
    (-50, 24, 1, 3), (24, 98, 1, 3),
]
MUD = [(185, .55), (281, -.52), (341, .52), (456, .52), (797, .52), (1036, .52)]  # Weg, Querablage als Anteil von HALF
GRID = [(-6, -.41), (-6, .41), (-13, -.8), (-13, .8), (-20, .41)]
BOX, AWARD = (-5, 0), (30, 0)
LIGHTS = [(w, FRONT + 3) for w in (-64, 112, 168, 225, 285, 340, 400, 455, 515, 575, 635, 695, 755, 800, 850, 905, 955, 1010, 1060, 1105)]
SECTORS = 12


def check(c):
    """Nichts ragt zur Stadt, Tribuenen stehen weder ineinander noch auf der Strecke."""
    cells = []
    for i, (a, b, side, rows) in enumerate(STANDS):
        spots = []
        for k in range(int((b - a) / 2) + 1):
            for d in range(rows * 2 + 1):
                spots.append(c.spot(a + 2 * k, side * (FRONT + .2 + d * DEEP / 2)))
            spots.append(c.spot(a + 2 * k, side * (FRONT + rows * DEEP + 2)))
        cells.append(spots)
        assert max(x for x, _ in spots) < -1, (i, "zu weit im Osten", max(x for x, _ in spots))
        assert min(c.near(x, z) for x, z in spots) > FRONT - .6, (i, "auf der Strecke", min((c.near(x, z), x, z) for x, z in spots))
        assert not any(abs(z) < LANE + 1 and x > -96 for x, z in spots), (i, "in der Einfahrt")
    for i in range(len(cells)):
        for j in range(i + 1, len(cells)):
            if STANDS[i][1] == STANDS[j][0]:
                continue
            gap = min(math.dist(p, q) for p in cells[i][::3] for q in cells[j][::3])
            assert gap > 4, (i, j, "Tribuenen ueberschneiden sich", gap)


def seats(a, b, side, rows, c):
    total = 0
    for r in range(rows):
        off = side * (FRONT + (r + .5) * DEEP)
        run = sum(math.dist(c.spot(a + k, off), c.spot(a + k + 1, off)) for k in range(int(b - a)))
        total += int(run / SEAT)
    return total


def main():
    c = Course(plan())
    check(c)
    lane = max(x for x, z in c.at if abs(z) < .05 and x < EAST - 30)
    f = lambda *v: " ".join(("%.3f" % n).rstrip("0").rstrip(".") for n in v)
    out = ["# Streckenplan der Arena, erzeugt von Tools/arena_track.py. Nicht von Hand aendern.",
           "# Meter bei Arenamassstab 1, Ursprung Mitte der Barriere, x rechts, z in die Stadt. Weg ab Ziellinie, quer rechts positiv.",
           "# half: Mitte bis Bande | front: Mitte bis Tribuene | lane: Ende der Einfahrt (x), halbe Breite",
           "# rows: Tiefe, Hoehe der ersten Reihe, Stufe | seat: Abstand der Besucher | stand: von bis Seite Reihen",
           "# mud, grid, box, award: Weg, quer als Anteil von half | light: Weg, quer in Metern | sector: von bis | point: x z",
           "half " + f(HALF), "front " + f(FRONT), "lane " + f(lane, LANE), "rows " + f(DEEP, FIRST, RISE), "seat " + f(SEAT)]
    out += ["stand " + f(*s) for s in STANDS]
    out += ["mud " + f(*m) for m in MUD] + ["grid " + f(*g) for g in GRID]
    out += ["box " + f(*BOX), "award " + f(*AWARD)]
    out += ["light " + f(*p) for p in LIGHTS]
    out += ["sector " + f(i * c.length / SECTORS, (i + 1) * c.length / SECTORS) for i in range(SECTORS)]
    out += ["point %.3f %.3f" % p for p in c.at]
    home = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Unity", "Assets", "Resources", "ArenaTrack.txt")
    with open(home, "w", newline="\n") as file:
        file.write("\n".join(out) + "\n")
    print("Runde %.1f m, %d Punkte, Einfahrt bis x %.1f, %d Plaetze" % (c.length, c.n, lane, sum(seats(*s, c) for s in STANDS)))
    print("x %.1f bis %.1f, z %.1f bis %.1f" % (min(x for x, _ in c.at), max(x for x, _ in c.at), min(z for _, z in c.at), max(z for _, z in c.at)))
    if len(sys.argv) > 1:
        preview(sys.argv[1], c, STANDS, LIGHTS)


if __name__ == "__main__":
    main()
