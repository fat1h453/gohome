"""Baut die Modelle der Diamantsuche und kleine Nachträge: Unity/Assets/Resources/ActModels.bytes.

blender --background --factory-startup --python-exit-code 3 --python Blender/build_act_models.py
Optional hinter "--": anderer Zielpfad.

Werkzeuge und Farben kommen aus dem Kopf von build_story_models.py. Verwendet werden die Teile hier:
  cell*, fireTree, actBanner, actDiamond, actFinger*   Story/Fernlicht.InuitCell.cs
  pufferGullet                                         Story/Fernlicht.PufferFish.cs
  relayFoot                                            Rendering/Fernlicht.Scene.cs
  actCord                                              Creatures/Fernlicht.Elves.cs
"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
source = open(os.path.join(HERE, "build_story_models.py"), encoding="utf-8").read()
exec(compile(source.split("# ---------------------------------------------------------------- Himmel und Drachen")[0], os.path.join(HERE, "build_story_models.py"), "exec"))

ICE, FROST, DEEP = (0.62, 0.87, 0.98), (0.93, 0.98, 1.0), (0.32, 0.62, 0.90)


def cord():
    line = Model("actCord")  # 1 lang nach -y, Dicke 1
    line.tube([(0, 0, 0), (0, -0.5, 0), (0, -1, 0)], 0.5, (0.98, 0.86, 0.45), 5)


def mast_foot():
    """Gitterfuss unter dem Funkmast, 6 m. Das Spiel streckt ihn auf die eingestellte Höhe."""
    foot = Model("relayFoot")
    white, orange, steel = (0.80, 0.79, 0.74), (0.74, 0.34, 0.18), (0.24, 0.27, 0.32)
    corners = [(-1, -1), (1, -1), (1, 1), (-1, 1)]
    half = lambda y: 0.74 - 0.06 * y / 6
    levels = [6 * k / 5 for k in range(6)]
    for k, (a, b) in enumerate(zip(levels, levels[1:])):
        ha, hb = half(a), half(b)
        for i, (x, z) in enumerate(corners):
            u, v = corners[(i + 1) % 4]
            foot.tube([(x * ha, a, z * ha), (x * hb, b, z * hb)], 0.064, orange if k % 2 == 0 else white, 6)
            foot.tube([(x * ha, a, z * ha), (u * hb, b, v * hb)], 0.024, steel, 4)
            foot.tube([(u * ha, a, v * ha), (x * hb, b, z * hb)], 0.024, steel, 4)
            foot.tube([(x * hb, b - 0.03, z * hb), (u * hb, b - 0.03, v * hb)], 0.036, BRASS, 5)
    for x, z in corners:
        foot.box((x * 0.74, 0.05, z * 0.74), (0.34, 0.16, 0.34), (0.42, 0.24, 0.16))
    # Leiter an der Rückseite
    for s in SIDES:
        foot.tube([(s * 0.16, 0.1, -0.80), (s * 0.16, 6, -0.74)], 0.018, BRASS, 4)
    for k in range(15):
        y = 0.3 + 0.4 * k
        foot.tube([(-0.16, y, -0.80 + 0.06 * y / 6), (0.16, y, -0.80 + 0.06 * y / 6)], 0.014, BRASS, 4)


RINGS = [(1.32, 0.0), (0.86, 0.72), (0.0, 1.08), (-0.86, 0.72), (-1.32, 0.0)]


def cell():
    shell = Model("cellShell", 0)  # Flächen des Hologramms
    seg = 8
    at = lambda r, k: Vector((RINGS[r][1] * math.sin(TAU * k / seg), RINGS[r][0], RINGS[r][1] * math.cos(TAU * k / seg)))
    for r in range(4):
        for k in range(seg):
            quad = [at(r + 1, k), at(r + 1, k + 1), at(r, k + 1), at(r, k)]
            if r == 0:
                quad = quad[:3]
            if r == 3:
                quad = quad[1:]
            shell.face(quad, ICE)
    frame = Model("cellFrame", 0.04)  # Kanten aus echtem Eis, Reifknoten, Eiszapfen und die Ringe des Projektors
    rng = random.Random(12)
    for r in range(4):
        for k in range(seg):
            if r in (1, 2) or k % 2 == 0:
                frame.tube([at(r, k), at(r, k).lerp(at(r + 1, k), 0.5) * 1.012, at(r + 1, k)], 0.022, ICE if k % 2 else FROST, 5)
        for k in range(seg):
            if 0 < r:
                frame.tube([at(r, k), at(r, k + 1)], 0.030 if r == 2 else 0.022, FROST, 5)
    for r in (1, 2, 3):
        for k in range(seg):
            frame.ball(at(r, k), 0.055, FROST, 7, 5)
    for k in range(seg * 2):  # Zapfen am unteren Ring
        a = TAU * k / (seg * 2)
        p = Vector((0.71 * math.sin(a), -0.86, 0.71 * math.cos(a)))
        frame.spike(p, p + Vector((0, -rng.uniform(0.14, 0.42), 0)), 0.045, FROST, ICE, 6)
    for k in range(18):  # Kristalle wachsen auf den Kanten
        a, y = TAU * rng.random(), rng.choice((0.86, 0.0, -0.86))
        r0 = 1.06 if y == 0 else 0.73
        p = Vector((r0 * math.sin(a), y, r0 * math.cos(a)))
        out = Vector((math.sin(a), rng.uniform(-0.6, 0.8), math.cos(a)))
        frame.spike(p, p + out * rng.uniform(0.09, 0.22), 0.035, DEEP, FROST, 5)
    for s in SIDES:
        frame.torus((0, 1.34 * s, 0), (0, 1, 0), 0.17, 0.035, BRASS, 14, 6)
        frame.ball((0, 1.36 * s, 0), (0.09, 0.06, 0.09), (0.35, 0.95, 1.0), 10, 6)


def fire_tree():
    """Kleiner Feuerbaum, 1.3 lang nach +y: Wurzelballen als Griff, verkohlter Stamm mit Glutrissen, Krone aus Flammenblättern."""
    tree = Model("fireTree", 0.03)
    bark, char, ember, flame, glow = (0.30, 0.16, 0.10), (0.18, 0.09, 0.07), (1.0, 0.38, 0.08), (1.0, 0.62, 0.12), (1.0, 0.90, 0.42)
    rng = random.Random(5)
    for k in range(6):
        a = TAU * k / 6
        tree.tube([(0, 0.05, 0), (0.05 * math.sin(a), -0.02, 0.05 * math.cos(a)), (0.13 * math.sin(a), -0.10, 0.13 * math.cos(a))], [0.035, 0.026, 0.008], bark, 5)
    tree.loft([((0, -0.02, 0), 0.075, 0.075, bark), ((0.01, 0.18, 0), 0.055, 0.055, bark), ((-0.01, 0.42, 0.01), 0.058, 0.052, char), ((0.01, 0.66, 0), 0.070, 0.066, char), ((0, 0.82, 0), 0.045, 0.045, ember)], 9)
    for k in range(9):  # Glutrisse
        a, y = 2.4 * k, 0.10 + 0.07 * k
        p = Vector((0.056 * math.sin(a), y, 0.056 * math.cos(a)))
        tree.tube([p, p + Vector((0.012, 0.05, 0.004)), p + Vector((-0.006, 0.10, 0.0))], 0.007, ember, 4)
    for k in range(7):  # Äste
        a = TAU * k / 7
        d = Vector((math.sin(a), 0, math.cos(a)))
        tree.tube([(0, 0.62 + 0.03 * (k % 3), 0), d * 0.13 + Vector((0, 0.78, 0)), d * 0.24 + Vector((0, 0.98, 0))], [0.026, 0.018, 0.009], char, 5)
        for j in range(5):
            q = d * (0.10 + 0.045 * j) + Vector((0.05 * rng.uniform(-1, 1), 0.74 + 0.085 * j, 0.05 * rng.uniform(-1, 1)))
            way = (d * rng.uniform(0.3, 1.0) + Vector((0, 1, 0))).normalized()
            tree.spike(q, q + way * rng.uniform(0.17, 0.30), 0.055, (ember, flame, glow)[j % 3], glow, 6)
    for k in range(9):
        a = 2.4 * k
        q = Vector((0.07 * math.sin(a), 0.86 + 0.02 * k, 0.07 * math.cos(a)))
        tree.spike(q, q + Vector((0.05 * math.sin(a), rng.uniform(0.2, 0.34), 0.05 * math.cos(a))), 0.06, flame, glow, 6)


def banner():
    """Tuch am Stab, Ursprung ist die Mitte des Stabs, Blick nach +z. Kopf und Diamant setzt das Spiel davor."""
    cloth = Model("actBanner", 0.02)
    royal, dark, light = (0.30, 0.10, 0.40), (0.22, 0.07, 0.30), (0.46, 0.18, 0.56)
    cloth.tube([(-1.42, 0, 0), (1.42, 0, 0)], 0.045, GOLD, 9)
    for s in SIDES:
        cloth.ball((s * 1.47, 0, 0), 0.10, GOLD, 10, 7)
        cloth.tube([(s * 1.05, 0.02, 0), (s * 0.5, 0.42, -0.06), (0, 0.55, -0.1)], 0.015, GOLD, 5)
        cloth.ball((s * 1.05, 0, 0), 0.07, GOLD, 8, 6)
    # Tuch in Falten, unten mit Spitzen
    cols, rows = 20, 9
    def at(i, j):
        x = -1.28 + 2.56 * i / cols
        t = j / rows
        low = 1.52 + 0.17 * (1 - abs(((i / cols * 4) % 1) * 2 - 1))
        return Vector((x, -low * t, 0.035 * math.sin(i * 1.15) * (0.3 + t) - 0.02))
    for i in range(cols):
        for j in range(rows):
            tone = GOLD if j == 0 or i in (0, cols - 1) or j == rows - 1 else (light if (i + j) % 7 == 0 else royal if i % 2 else dark)
            quad = [at(i, j + 1), at(i + 1, j + 1), at(i + 1, j), at(i, j)]
            cloth.face(quad, tone)
            cloth.face([p + Vector((0, 0, -0.02)) for p in reversed(quad)], dark)
    # Wer davorsteht, hat +x links: Inuitkopf links, Diamant rechts
    # Helle Felder hinter Kopf und Diamant, damit beides sofort zu lesen ist
    for x, tone in ((0.78, (0.55, 0.78, 0.92)), (-0.78, (0.16, 0.10, 0.30))):
        cloth.ball((x, -0.80, 0.03), (0.46, 0.52, 0.035), tone, 26, 8)
        cloth.torus((x, -0.80, 0.05), (0, 0, 1), 0.49, 0.03, GOLD, 26, 6)
    for y in (-0.70, -0.90):
        cloth.box((0, y, 0.07), (0.36, 0.095, 0.07), GOLD)
    for k in range(5):  # Quasten an den Spitzen
        x = -1.28 + 0.64 * k
        cloth.ball((x, -1.55, 0.0), 0.055, GOLD, 8, 6)
        cloth.spike((x, -1.58, 0), (x, -1.80, 0), 0.04, (0.95, 0.66, 0.2), GOLD, 6)
    gem = Model("actDiamond", 0)  # Brillant, .84 breit
    n = 8
    table, crown, girdle, tip = [], [], [], Vector((0, -0.46, 0))
    for k in range(n):
        a = TAU * k / n
        table.append(Vector((0.21 * math.sin(a), 0.24, 0.21 * math.cos(a))))
        girdle.append(Vector((0.42 * math.sin(a + TAU / 16), 0.06, 0.42 * math.cos(a + TAU / 16))))
    tones = [(0.72, 0.95, 1.0), (0.40, 0.80, 0.98), (0.90, 1.0, 1.0), (0.55, 0.88, 1.0)]
    gem.face(table, (0.93, 1.0, 1.0))
    for k in range(n):
        m = (k + 1) % n
        gem.face([girdle[k], table[m], table[k]], tones[k % 4])
        gem.face([girdle[k], girdle[m], table[m]], tones[(k + 2) % 4])
        gem.face([tip, girdle[m], girdle[k]], tones[(k * 3 + 1) % 4])


def fingers():
    for name, fur, ring in (("actFingerKing", (0.94, 0.95, 0.98), GOLD), ("actFingerQueen", (0.10, 0.30, 0.86), GOLD)):
        finger = Model(name)  # Zeigefinger nach +y, Ursprung in der Faust
        finger.tube([(0, 0.02, 0), (0, 0.08, 0.004), (0, 0.145, 0.0)], [0.026, 0.023, 0.015], fur, 7)
        finger.torus((0, 0.055, 0.0), (0, 1, 0), 0.026, 0.007, ring, 9, 4)


def stool():
    """Fußschemel vor dem Thron, Oberkante .34. Der König und die Königin stellen im Sitzen die Füße darauf."""
    rest = Model("royalStool", 0.04)
    rest.box((0, 0.27, 0), (0.62, 0.05, 0.30), (0.42, 0.27, 0.17))
    rest.box((0, 0.315, 0), (0.56, 0.05, 0.25), (0.74, 0.12, 0.18))
    for x in SIDES:
        for z in SIDES:
            rest.tube([(0.26 * x, 0.25, 0.11 * z), (0.29 * x, 0.02, 0.13 * z)], [0.030, 0.022], (0.42, 0.27, 0.17), 6)
            rest.ball((0.29 * x, 0.02, 0.13 * z), 0.03, GOLD, 7, 5)


def gullet(q):
    """Mittellinie des Schlunds, gleiche Formel wie Gullet in Fernlicht.PufferFish.cs."""
    b = max(0.0, min(1.0, (q - 0.15) / 0.7))
    b = b * b * (3 - 2 * b)
    return Vector((1.15 * b, 0.12 * math.sin(q * PI), 0.854 - 3 * q))


def throat():
    tunnel = Model("pufferGullet")  # Röhre vom Maul bis ins nächste Becken, von innen zu sehen
    steps, seg = 72, 22
    def radius(q):
        d = 3 * q
        wide = 0.52 - 0.24 * d if d < 0.25 else 0.46 - 0.222 * (d - 0.25) if d < 0.7 else 0.36
        return wide + 0.022 * math.sin(d * 21) * min(1, d * 2) + 0.10 * max(0, (q - 0.86) / 0.14) ** 2
    def at(i, k):
        q = i / steps
        along = (gullet(min(1, q + 0.01)) - gullet(max(0, q - 0.01))).normalized()
        u = Vector((0, 1, 0)).cross(along).normalized()
        w = along.cross(u)
        a = TAU * k / seg
        r = radius(q) * (1 + 0.035 * math.sin(5 * a + 9 * q))
        return gullet(q) + (u * math.cos(a) + w * math.sin(a)) * r
    for i in range(steps):
        q = (i + 0.5) / steps
        for k in range(seg):
            quad = [at(i, k), at(i, k + 1), at(i + 1, k + 1), at(i + 1, k)]
            middle = sum(quad, Vector()) / 4
            normal = (quad[1] - quad[0]).cross(quad[2] - quad[0])
            if normal.dot(gullet(q) - middle) < 0:
                quad.reverse()
            deep = min(1, q / 0.22)
            tone = mix((0.95, 0.50, 0.50), (0.72, 0.22, 0.32), deep)
            if (i // 2) % 3 == 0:
                tone = mix(tone, (0.98, 0.52, 0.52), 0.45)
            if q > 0.8:  # vor dem Ausgang fällt Meereslicht herein
                tone = mix(tone, (0.45, 0.80, 0.88), (q - 0.8) / 0.2 * 0.6)
            tunnel.face(quad, tone)


def valve():
    """Ein Lappen des Schließmuskels im Schlund, acht davon verschließen ihn. Angel im Ursprung, Spitze nach -y (Mitte)."""
    flap = Model("pufferFlap", 0.05)
    rows, half = 5, math.tan(TAU / 16) * 1.18
    rose, deep = (0.86, 0.34, 0.42), (0.62, 0.17, 0.28)
    def at(i, k):
        y = 0.40 * i / rows
        w = (0.40 - y) * half + 0.012
        return Vector((w * k, -y, -0.05 * math.sin(PI * i / rows) - 0.03 * (1 - k * k)))
    for i in range(rows):
        for k in (-1, 0):
            quad = [at(i + 1, k), at(i + 1, k + 1), at(i, k + 1), at(i, k)]
            tone = mix(rose, deep, i / rows)
            flap.face(quad, tone)
            flap.face([p + Vector((0, 0, 0.004)) for p in reversed(quad)], tone)


for build in (stool, valve, cord, mast_foot, cell, fire_tree, banner, fingers, throat):
    build()
args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
target = args[0] if args else os.path.join(HERE, "..", "Unity", "Assets", "Resources", "ActModels.bytes")
lumen.save(target, [m.build() for m in models])
