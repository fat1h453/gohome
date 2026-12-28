"""Baut die Modelle der großen Reise hinter der Holzburg: Unity/Assets/Resources/StoryModels.bytes.

blender --background --factory-startup --python-exit-code 3 --python Blender/build_story_models.py
Optional hinter "--": anderer Zielpfad.

Modellklasse und Farben kommen aus dem Kopf von build_creatures.py: x = rechts, y = oben, z = vorne, 1 Einheit = 1 Meter,
der Ursprung jedes Modells ist sein Drehpunkt. Zusammengesetzt werden die Teile in Unity/Assets/Scripts/Story:
  story*, ice*    SkyDuel und DrakeStyles
  sea*, puffer*   WaterPlanet, Reef und PufferFish
  ship*, koala*, captain*          PirateShip und KoalaCrew
  ufo*, harpoon*, pirateHat        GorillaUfo
  ape*, xPole, portrait, banana*   ApePlanet und ApePlanetRendering
"""
import os

with open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "build_creatures.py"), encoding="utf-8") as toolbox:
    exec(compile(toolbox.read().split("# ---------------------------------------------------------------- Hunde")[0], "build_creatures.py", "exec"))

TAU = 2 * PI
SIDES = (-1, 1)
GOLD = (0.98, 0.76, 0.26)


def lathe(model, c, axis, profile, seg=14):
    c, axis = Vector(c), Vector(axis).normalized()
    ref = Vector((0, 1, 0)) if abs(axis.y) < 0.9 else Vector((0, 0, 1))
    u = ref.cross(axis).normalized()
    w = axis.cross(u)
    at = lambda along, r, k: c + axis * along + (u * math.cos(TAU * k / seg) + w * math.sin(TAU * k / seg)) * r
    for (a0, r0, tone), (a1, r1, _) in zip(profile, profile[1:]):
        for k in range(seg):
            quad = [at(a0, r0, k), at(a0, r0, k + 1), at(a1, r1, k + 1), at(a1, r1, k)]
            if r0 < 1e-4:
                quad = quad[1:]
            elif r1 < 1e-4:
                quad = quad[:3]
            model.face(quad, tone)


def double(model, points, color):
    """Duenne Flaeche, von beiden Seiten zu sehen."""
    points = [Vector(p) for p in points]
    n = (points[1] - points[0]).cross(points[2] - points[0]).normalized() * 0.006
    model.face([p + n for p in points], color)
    model.face([p - n for p in reversed(points)], color)


# ---------------------------------------------------------------- Himmel und Drachen
def sky():
    petal = Model("storyPetal")  # Blütenblatt, .3 lang
    petal.sheet([(0, 0, 0), (0.10, 0.12, 0), (0.07, 0.27, 0), (0, 0.24, 0), (-0.07, 0.27, 0), (-0.10, 0.12, 0)], (1.0, 0.62, 0.76), 0.02, 2, (1.0, 0.86, 0.9))
    leaf = Model("storyLeaf")
    leaf.sheet([(0, 0, 0), (0.08, 0.10, 0), (0.05, 0.26, 0), (0, 0.36, 0), (-0.05, 0.26, 0), (-0.08, 0.10, 0)], (0.42, 0.72, 0.24), 0.02, 2, (0.7, 0.9, 0.35))
    shard = Model("iceShard", 0.08)  # Eiskristall entlang y, 1 lang
    shard.loft([((0, -0.5, 0), 0.01, 0.01, (0.93, 0.98, 1)), ((0, -0.15, 0), 0.13, 0.11, (0.55, 0.85, 1)), ((0.01, 0.15, 0), 0.11, 0.13, (0.75, 0.94, 1)), ((0, 0.5, 0), 0.01, 0.01, (1, 1, 1))], 6)
    saddle = Model("iceSaddle")  # Sattel aus Fell mit Kupferbügel, Ursprung auf dem Rücken
    saddle.loft([((0, 0.02, -0.55), 0.34, 0.10, (0.88, 0.80, 0.66)), ((0, 0.0, 0.0), 0.44, 0.14, (0.95, 0.89, 0.76)), ((0, 0.04, 0.5), 0.32, 0.12, (0.88, 0.80, 0.66))], 10)
    saddle.tube([(-0.26, 0.05, 0.46), (-0.15, 0.36, 0.50), (0.15, 0.36, 0.50), (0.26, 0.05, 0.46)], 0.035, COPPER, 7)
    for s in SIDES:
        saddle.box((s * 0.52, -0.35, 0.05), (0.06, 0.6, 0.22), (0.45, 0.28, 0.18), (0, 0, s * 0.25))
        saddle.torus((s * 0.66, -0.75, 0.05), (1, 0, 0), 0.13, 0.03, BRASS, 10, 4)


# ---------------------------------------------------------------- Wasserplanet
def sea_outside():
    rng = random.Random(7)
    globe = Model("seaGlobe", 0)  # Kugel mit Radius 1, das Wasser rechnet der Shader
    globe.ball((0, 0, 0), (1, 1, 1), (0.1, 0.6, 0.75), 40, 26)
    isles = Model("seaIsles")  # Riffe und Schaum auf derselben Kugel
    tones = [(0.95, 0.45, 0.55), (0.98, 0.72, 0.35), (0.55, 0.45, 0.85), (0.40, 0.80, 0.55)]
    for k in range(34):
        a, b = TAU * rng.random(), math.acos(rng.uniform(-0.9, 0.72))
        d = Vector((math.sin(b) * math.cos(a), math.cos(b), math.sin(b) * math.sin(a)))
        size = rng.uniform(0.04, 0.10)
        isles.ball(d * 0.985, (size * 1.5, size * 1.5, size * 1.5), (0.92, 0.86, 0.62), 9, 6)
        for _ in range(6):
            off = Vector([rng.uniform(-1, 1) for _ in range(3)]) * size
            isles.spike((d * 0.99 + off * 0.8), (d * (1.05 + size) + off * 1.2), size * 0.3, tones[k % 4], WHITE, 5)
    for k in range(9):  # aufsteigende Tropfen und Ringe
        a = TAU * k / 9
        isles.ball((1.22 * math.cos(a), 0.35 * math.sin(2 * a), 1.22 * math.sin(a)), 0.03 + 0.012 * (k % 3), (0.7, 0.95, 1), 8, 6)
    drop = Model("seaBubble", 0)  # Luftblase mit Glanzpunkt, Radius 1
    drop.ball((0, 0, 0), (1, 1, 1), lambda d: (1, 1, 1) if d.y > 0.55 and d.x < 0 else ((0.62, 0.92, 1) if d.y > -0.3 else (0.40, 0.76, 0.95)), 9, 7)
    rng = random.Random(4)
    rock = Model("spaceRock")  # Asteroid, Radius 1
    rock.ball((0, 0, 0), (1, 0.8, 0.9), (0.42, 0.36, 0.44), 9, 6)
    for k in range(7):
        d = Vector([rng.uniform(-1, 1) for _ in range(3)]).normalized()
        rock.ball(d * 0.62, 0.42 + 0.12 * rng.random(), mix((0.42, 0.36, 0.44), (0.6, 0.5, 0.5), rng.random()), 7, 5)
    planet = Model("spacePlanet", 0.02)  # gestreifter Planet mit Ring, Radius 1
    planet.ball((0, 0, 0), (1, 1, 1), lambda d: mix((0.95, 0.45, 0.35), (0.45, 0.25, 0.75), 0.5 + 0.5 * math.sin(9 * d.y + math.sin(3 * d.x))), 26, 18)
    planet.torus((0, 0, 0), (0.3, 1, 0.1), 1.65, 0.22, (0.95, 0.85, 0.6), 40, 4)
    roof = Model("seaRoof", 0)  # Wasserspiegel, 180 x 340
    for i in range(18):
        for j in range(34):
            x, z = -90 + 10 * i, -170 + 10 * j
            roof.face([(x, 0, z), (x + 10, 0, z), (x + 10, 0, z + 10), (x, 0, z + 10)], (0.2, 0.7, 0.8))

# ---------------------------------------------------------------- Leben im Wasser
def reef():
    # Vier Korallen in hellen Grundtoenen, Unity faerbt sie um. Wurzel im Ursprung, rund 2 m hoch
    pale, tip = (0.72, 0.72, 0.72), (1, 1, 1)
    fan = Model("seaCoralA")
    rng = random.Random(3)

    def branch(at, way, long, thick, depth):
        end = at + way * long
        fan.tube([at, at.lerp(end, 0.5) + Vector((0, 0.03, 0)), end], thick, pale if depth > 1 else tip, 6)
        if depth == 0:
            fan.ball(end, thick * 1.7, tip, 6, 4)
            return
        for s in SIDES:
            turn = Matrix.Rotation(s * rng.uniform(0.32, 0.6), 3, "Z") @ Matrix.Rotation(rng.uniform(-0.5, 0.5), 3, "X")
            branch(end, (turn @ way).normalized(), long * 0.76, thick * 0.72, depth - 1)

    branch(Vector((0, -0.2, 0)), Vector((0, 1, 0)), 0.72, 0.12, 4)
    tubes = Model("seaCoralB")
    for k in range(9):
        a, r = 2.4 * k, 0.12 * math.sqrt(k) * 1.5
        x, z, h = r * math.cos(a), r * math.sin(a), 1.9 - 0.16 * k
        lathe(tubes, (x, -0.2, z), (x * 0.35, 1, z * 0.35), [(0, 0.10, pale), (h * 0.7, 0.15, pale), (h, 0.21, tip), (h + 0.02, 0.15, (0.3, 0.3, 0.3)), (h - 0.3, 0.0, tip)], 9)
    brain = Model("seaCoralC")
    brain.ball((0, 0.35, 0), (0.95, 0.75, 0.95), lambda d: tip if math.sin(9 * d.x + 4 * math.sin(6 * d.z)) > 0.2 else pale, 22, 13)
    for k in range(22):
        a, b = 2.4 * k, 0.25 + 1.0 * k / 22
        d = Vector((math.sin(b) * math.cos(a), math.cos(b), math.sin(b) * math.sin(a)))
        brain.tube([Vector((0, 0.35, 0)) + d * 0.7, Vector((0, 0.45, 0)) + d * 1.15], 0.035, pale, 5)
        brain.ball(Vector((0, 0.45, 0)) + d * 1.18, 0.075, tip, 6, 4)
    table = Model("seaCoralD")
    for h, r, x in ((0.5, 0.75, 0.1), (1.05, 1.05, -0.15), (1.6, 0.7, 0.12)):
        lathe(table, (x, h - 0.2, 0), (0.12 * x, 1, 0.1), [(-0.25, 0.10, pale), (0.0, r * 0.5, pale), (0.10, r, tip), (0.16, r * 0.96, tip), (0.12, 0.0, pale)], 13)
    table.tube([(0, -0.2, 0), (0.06, 0.6, 0), (-0.08, 1.2, 0), (0.05, 1.7, 0)], 0.11, pale, 7)
    weed = Model("seaWeed")  # langes Blatt, 2.4 hoch
    for k in range(3):
        x = 0.16 * (k - 1)
        for j in range(8):
            w0, w1 = 0.09 * math.sin(PI * (j + 0.6) / 9), 0.09 * math.sin(PI * (j + 1.6) / 9)
            off = lambda t: 0.16 * math.sin(t * 0.9 + k * 2)
            weed.face([(x - w0, j * 0.3 - 0.1, off(j)), (x + w0, j * 0.3 - 0.1, off(j)), (x + w1, j * 0.3 + 0.2, off(j + 1)), (x - w1, j * 0.3 + 0.2, off(j + 1))], mix((0.12, 0.45, 0.35), (0.5, 0.95, 0.45), j / 7))


def fishes():
    fish = Model("seaFish")  # 0.7 lang, helle Grundtoene
    stripe = lambda i, k, h, c: (0.62, 0.62, 0.62) if i % 2 else c
    fish.loft([((0, 0, 0.36), 0.03, 0.05, WHITE), ((0, 0.0, 0.22), 0.08, 0.16, WHITE), ((0, 0.01, 0.02), 0.10, 0.22, WHITE), ((0, 0.01, -0.18), 0.07, 0.14, WHITE), ((0, 0, -0.32), 0.025, 0.05, WHITE)], 9, None, -0.35, True, stripe)
    fish.sheet([(0, 0.18, 0.12), (0, 0.38, -0.08), (0, 0.32, -0.2), (0, 0.12, -0.18)], (0.8, 0.8, 0.8), 0.012, 0, WHITE)
    fish.sheet([(0, -0.18, 0.06), (0, -0.33, -0.12), (0, -0.12, -0.18)], (0.8, 0.8, 0.8), 0.012, 0, WHITE)
    for s in SIDES:
        fish.eye((s * 0.07, 0.05, 0.22), 0.045, (0.1, 0.2, 0.3), (1, 0, 0.4), True)
        fish.sheet([(s * 0.09, -0.04, 0.08), (s * 0.24, -0.12, -0.08), (s * 0.12, -0.08, -0.06)], WHITE, 0.01, 1)
    tail = Model("seaFishTail")
    tail.sheet([(0, 0.02, 0), (0, 0.2, -0.22), (0, 0.06, -0.15), (0, -0.06, -0.15), (0, -0.2, -0.22), (0, -0.02, 0)], WHITE, 0.012, 0, (0.75, 0.75, 0.75))

    skin, spot, low = (0.18, 0.42, 0.40), (0.95, 0.85, 0.25), (0.75, 0.88, 0.55)
    head = Model("seaEelHead")  # Drehpunkt am Hals
    head.loft([((0, 0, 0), 0.17, 0.19, skin), ((0, 0.02, 0.22), 0.19, 0.20, skin), ((0, 0.03, 0.46), 0.14, 0.12, skin), ((0, 0.02, 0.62), 0.06, 0.05, skin)], 10, low, -0.4)
    for s in SIDES:
        head.eye((s * 0.13, 0.12, 0.34), 0.055, (1, 0.8, 0.2), (1, 0.2, 0.6), True)
    jaw = Model("seaEelJaw")
    jaw.loft([((0, -0.02, 0), 0.12, 0.06, low), ((0, -0.03, 0.24), 0.11, 0.05, low), ((0, -0.02, 0.40), 0.05, 0.03, low)], 8)
    for s in SIDES:
        for z in (0.12, 0.2, 0.28, 0.36):
            jaw.spike((s * 0.07, 0.0, z), (s * 0.07, 0.07, z), 0.014, WHITE, None, 4)
    body = Model("seaEelBody")  # Glied, 0.42 lang entlang -z
    body.loft([((0, 0, 0.03), 0.17, 0.19, skin), ((0, 0, -0.2), 0.175, 0.2, skin), ((0, 0, -0.45), 0.165, 0.185, skin)], 10, low, -0.4, False)
    body.sheet([(0, 0.17, 0.02), (0, 0.32, -0.12), (0, 0.32, -0.34), (0, 0.17, -0.45)], (0.35, 0.75, 0.6), 0.012)
    for s in SIDES:
        body.ball((s * 0.165, 0.06, -0.2), (0.03, 0.05, 0.07), spot, 6, 4)


def screens():
    box = Model("seaScreen")  # alter Bildschirm, Mitte des Glases im Ursprung, Blick nach +z
    shell, dark = (0.90, 0.62, 0.24), (0.05, 0.12, 0.16)
    box.box((0, 0, -0.35), (2.0, 1.55, 0.6), shell, (0, 0, 0), 0.94)
    box.box((0, 0, -0.85), (1.3, 1.0, 0.5), (0.72, 0.44, 0.18))
    box.box((0, 0.02, -0.03), (1.72, 1.24, 0.06), dark)
    for x, y, w, h in ((0, 0.70, 2.0, 0.14), (0, -0.68, 2.0, 0.18), (-0.93, 0, 0.14, 1.3), (0.93, 0, 0.14, 1.3)):
        box.box((x, y, 0.02), (w, h, 0.12), mix(shell, WHITE, 0.2))
    for k in range(4):
        box.ball((0.45 + 0.13 * k, -0.68, 0.09), 0.04, (GLOW, HOT, COPPER, BRASS)[k], 7, 5)
    for s in SIDES:
        box.tube([(s * 0.25, 0.76, -0.35), (s * 0.7, 1.45, -0.45)], 0.025, STEEL, 6)
        box.ball((s * 0.7, 1.47, -0.45), 0.06, HOT, 7, 5)
    box.tube([(0, -0.7, -0.4), (0.08, -1.6, -0.5), (-0.05, -2.6, -0.45), (0.02, -3.6, -0.5)], 0.13, (0.45, 0.38, 0.34), 8)
    for k in range(7):
        box.ball((0.16 * math.sin(k * 2), -1.0 - 0.36 * k, -0.45 + 0.14 * math.cos(k * 2)), 0.07, ((0.95, 0.5, 0.6), (0.98, 0.8, 0.4))[k % 2], 7, 5)
    arrow = Model("seaArrow", 0)  # leuchtender Pfeil nach +x
    arrow.face([(-0.55, -0.12, 0), (0.1, -0.12, 0), (0.1, 0.12, 0), (-0.55, 0.12, 0)], (0.4, 1, 0.7))
    arrow.face([(0.1, -0.36, 0), (0.62, 0, 0), (0.1, 0.36, 0)], (0.4, 1, 0.7))
    cross = Model("seaCross", 0)
    for s in SIDES:
        cross.box((0, 0, 0), (1.1, 0.2, 0.01), (1, 0.3, 0.25), (0, 0, s * 0.78))


def puffer():
    back, belly, spot = (0.93, 0.66, 0.18), (0.99, 0.95, 0.82), (0.45, 0.25, 0.12)
    paint = lambda d: belly if d.y < -0.25 else (spot if math.sin(7 * d.x + 2) * math.sin(8 * d.z) * math.sin(6 * d.y + 1) > 0.32 else back)
    body = Model("pufferBody")  # Radius 1, vorne offen fuer das Maul
    rings, seg = 22, 34
    open_at = 0.98  # Kosinus, bis zu dem die Kugel vorne reicht (Radius .52)
    def at(i, k):
        b = PI - (PI - math.asin(0.52)) * i / rings
        a = TAU * k / seg
        return Vector((math.sin(b) * math.cos(a), math.sin(b) * math.sin(a), math.cos(b)))
    for i in range(rings):
        for k in range(seg):
            quad = [at(i, k), at(i, k + 1), at(i + 1, k + 1), at(i + 1, k)]
            body.face(quad if i else quad[1:], paint(sum(quad, Vector()) / 4))
    maw = Model("pufferMaw")  # geschlossener Schlund; bei der Kamerafahrt tritt pufferGullet aus build_act_models.py an seine Stelle
    lathe(maw, (0, 0, 0.854), (0, 0, 1), [(0, 0.52, (0.95, 0.5, 0.5)), (-0.25, 0.46, (0.8, 0.3, 0.38)), (-0.7, 0.36, (0.45, 0.12, 0.25)), (-1.2, 0.0, (0.1, 0.02, 0.08))], 22)
    for k in range(90):
        b, a = math.acos(1 - 1.72 * (k + 0.5) / 90 - 0.27), 2.39996 * k
        d = Vector((math.sin(b) * math.cos(a), math.sin(b) * math.sin(a), math.cos(b)))
        if d.z < 0.78:
            body.spike(d * 0.98, d * 1.13 + Vector((0, 0, -0.03)), 0.026, mix(paint(d), WHITE, 0.4), WHITE, 5)
    for s in SIDES:
        body.ball((s * 0.60, 0.42, 0.64), 0.17, mix(back, spot, 0.3), 14, 9)
        body.eye((s * 0.66, 0.44, 0.71), 0.135, (0.2, 0.75, 0.85), (0.45, 0, 1))
    lip = Model("pufferLip")  # obere Lippe, Scharnier im Ursprung am oberen Rand; schliesst das Maul zur Haelfte
    for i in range(12):
        for j in range(6):
            def dome(p, q):
                a, r = PI * p / 12, 0.54 * q / 6
                return Vector((r * math.cos(a), r * math.sin(a) - 0.54, 0.16 * math.sqrt(max(0, 1 - (r / 0.56) ** 2))))
            lip.face([dome(i, j), dome(i + 1, j), dome(i + 1, j + 1), dome(i, j + 1)], (0.95, 0.52, 0.45) if j < 2 else back)
    lip.tube([(-0.52, -0.54, 0.05), (-0.26, -0.55, 0.15), (0, -0.55, 0.19), (0.26, -0.55, 0.15), (0.52, -0.54, 0.05)], 0.05, (0.98, 0.45, 0.42), 8)
    for s in SIDES:
        lip.box((s * 0.12, -0.60, 0.12), (0.2, 0.16, 0.05), WHITE)
    fin = Model("pufferFin")  # Flosse nach +x
    for k in range(6):
        a, b = -0.5 + 0.2 * k, -0.3 + 0.2 * k
        double(fin, [(0, 0.12 * a, 0), (0.55 * math.cos(a), 0.55 * math.sin(a), -0.12), (0.55 * math.cos(b), 0.55 * math.sin(b), -0.12), (0, 0.12 * b, 0)], ((0.98, 0.8, 0.35), (0.95, 0.6, 0.2))[k % 2])


# ---------------------------------------------------------------- Piratenschiff
def ship():
    planks = [(0.46, 0.28, 0.15), (0.54, 0.34, 0.19), (0.40, 0.24, 0.13)]
    hull = Model("shipHull")  # Deck auf y = 0, Bug bei z = 15
    def wide(z):
        t = (z + 14) / 29
        return 4.6 * (0.80 + 0.2 * math.sin(PI * min(1, t * 1.25))) * math.sqrt(max(0, 1 - max(0, (z - 6) / 9) ** 2.2))
    def deep(z):
        return 3.4 - 1.5 * max(0, (z - 7) / 8) ** 2 + 0.3 * max(0, (-z - 9) / 5)
    zs = [-14 + 29 * i / 24 for i in range(25)]
    def side(z, k, s):  # k von 0 (Reling) bis 6 (Kiel)
        a = PI / 2 * k / 6
        return Vector((s * wide(z) * (math.cos(a) ** 0.6 if k < 6 else 0) * 1.06, -deep(z) * math.sin(a), z))
    for i in range(24):
        a, b = zs[i], zs[i + 1]
        for s in SIDES:
            for k in range(6):
                quad = [side(a, k, s), side(b, k, s), side(b, k + 1, s), side(a, k + 1, s)]
                hull.face(quad, (0.72, 0.16, 0.14) if k == 1 else planks[(i // 3 + k) % 3])
            hull.box((s * (wide((a + b) / 2) * 1.03), 0.95, (a + b) / 2), (0.16, 0.12, (b - a) * 1.12), BRASS, (0, math.atan2(s * (wide(b) - wide(a)), b - a), 0))
            hull.box((s * wide(a) * 1.02, 0.45, a), (0.12, 0.95, 0.12), planks[2])
        for k in range(8):
            u, v = -1 + k / 4, -0.75 + k / 4
            hull.face([(u * wide(a), 0, a), (v * wide(a), 0, a), (v * wide(b), 0, b), (u * wide(b), 0, b)], mix(planks[(k + i // 4) % 3], (0.75, 0.55, 0.33), 0.35))
    w = wide(-14) * 1.05  # Heck mit Fenstern
    hull.box((0, 0.9, -14.1), (2 * w, 4.6, 0.3), planks[0])
    hull.box((0, 3.3, -14.1), (2 * w * 0.8, 0.5, 0.36), GOLD)
    for x in (-2, 0, 2):
        hull.box((x, 1.7, -13.92), (1.1, 1.1, 0.08), GOLD)
        hull.box((x, 1.7, -13.88), (0.86, 0.86, 0.08), GLOW)
    for s in SIDES:
        lathe(hull, (s * 2.3, -1.2, -14.2), (0, 0, -1), [(0, 0.6, STEEL), (0.7, 0.75, STEEL), (1.5, 1.0, COPPER), (1.5, 0.8, DARK), (0.6, 0.0, HOT)], 14)
        for z in (-6, 0.5, 6.5):  # Kanonen in den Stueckpforten
            lathe(hull, (s * wide(z) * 0.93, -0.75, z), (s, 0, 0), [(0, 0.34, BRASS), (0.45, 0.24, DARK), (0.9, 0.22, DARK), (1.0, 0.30, BRASS), (1.02, 0.16, (0.02, 0.02, 0.02)), (0.8, 0, (0.02, 0.02, 0.02))], 11)
    hull.tube([(0, 0.5, 14.4), (0, 1.6, 17), (0, 2.5, 19.5)], 0.2, planks[1], 8)
    # Galionsfigur: Koalakopf
    hull.ball((0, 0.0, 15.2), (0.7, 0.62, 0.6), (0.62, 0.65, 0.70), 12, 8)
    hull.ball((0, -0.04, 15.8), (0.2, 0.28, 0.12), DARK, 8, 6)
    for s in SIDES:
        hull.ball((s * 0.72, 0.42, 15.1), (0.36, 0.36, 0.16), (0.55, 0.58, 0.63), 10, 7)
        hull.ball((s * 0.3, 0.16, 15.68), 0.08, HOT, 7, 5)
    for x, z in ((-3.0, -8.6), (-3.1, 5.6), (2.9, 7.0)):  # Faesser und Kisten am Rand
        lathe(hull, (x, 0, z), (0, 1, 0), [(0, 0.36, planks[1]), (0.25, 0.46, planks[1]), (0.3, 0.48, STEEL), (0.38, 0.48, STEEL), (0.75, 0.46, planks[0]), (1.0, 0.36, planks[1]), (1.0, 0, planks[0])], 12)
    mast = Model("shipMast")  # Mast mit Krähennest, 13 m
    lathe(mast, (0, -0.5, 0), (0, 1, 0), [(0, 0.42, planks[0]), (6, 0.34, planks[1]), (13, 0.18, planks[1]), (13.4, 0, GOLD)], 11)
    for y, w in ((3.4, 4.6), (9.2, 3.4)):
        mast.tube([(-w, y, 0.35), (0, y + 0.1, 0.42), (w, y, 0.35)], 0.14, planks[2], 8)
    lathe(mast, (0, 10.4, 0), (0, 1, 0), [(0, 0.3, planks[0]), (0.05, 0.95, planks[1]), (0.9, 1.15, planks[0]), (0.95, 1.05, GOLD), (0.1, 0.9, planks[2])], 12)
    for s in SIDES:
        for k in range(3):
            mast.tube([(0, 10.2, 0), (s * 4.4, 0.95, -2.2 + 1.6 * k)], 0.025, (0.75, 0.66, 0.46), 4)
    sail = Model("shipSail")  # gewoelbtes Segel zwischen den Rahen, Koalaschaedel und Bambus
    bend = lambda u, v: Vector(((3.3 + 1.1 * (1 - v)) * u, 3.5 + 5.5 * v, 0.55 + 1.5 * math.sin(PI * v) * (1 - 0.55 * u * u)))
    for i in range(12):
        for j in range(8):
            u, v = -1 + i / 6, j / 8
            tone = (0.93, 0.88, 0.74) if (i // 2) % 2 else (0.78, 0.22, 0.20)
            sail.face([bend(u, v), bend(u + 1 / 6, v), bend(u + 1 / 6, v + 1 / 8), bend(u, v + 1 / 8)], tone)
    mark = Vector((0, 6.4, 2.13))
    sail.ball(mark, (0.95, 0.8, 0.12), WHITE, 14, 8)
    for s in SIDES:
        sail.ball(mark + Vector((s * 0.95, 0.62, 0)), (0.42, 0.42, 0.1), WHITE, 10, 6)
        sail.ball(mark + Vector((s * 0.38, 0.12, 0.09)), (0.2, 0.24, 0.07), DARK, 8, 6)
        sail.tube([mark + Vector((s * 1.5, -1.5, -0.05)), mark + Vector((-s * 1.5, 0.3, -0.06))], 0.1, (0.35, 0.62, 0.25), 7)
    sail.ball(mark + Vector((0, -0.22, 0.1)), (0.17, 0.26, 0.07), DARK, 8, 6)
    wheel = Model("shipWheel")  # Steuerrad, Nabe im Ursprung, Achse z
    wheel.torus((0, 0, 0), (0, 0, 1), 0.55, 0.06, planks[1], 16, 6)
    for k in range(8):
        a = TAU * k / 8
        wheel.tube([(0, 0, 0), (0.78 * math.cos(a), 0.78 * math.sin(a), 0)], 0.035, BRASS, 5)
    wheel.ball((0, 0, 0), 0.13, GOLD, 9, 6)


def koalas():
    fur, light, dark = (0.60, 0.63, 0.68), (0.90, 0.90, 0.90), (0.16, 0.16, 0.20)
    wood, vest = (0.58, 0.38, 0.20), (0.70, 0.14, 0.16)
    body = Model("koalaBody")  # Huefte im Ursprung, Schultern bei y = .5
    body.loft([((0, -0.12, 0), 0.24, 0.22, (0.22, 0.24, 0.38)), ((0, 0.05, 0.0), 0.33, 0.30, (0.22, 0.24, 0.38)), ((0, 0.24, 0.01), 0.34, 0.31, vest), ((0, 0.46, 0), 0.27, 0.24, vest), ((0, 0.60, 0), 0.15, 0.15, fur)], 14)
    body.ball((0, 0.28, 0.17), (0.17, 0.24, 0.17), light, 11, 8)
    body.torus((0, 0.10, 0), (0, 1, 0), 0.335, 0.035, dark, 16, 5)
    body.box((0, 0.10, 0.34), (0.13, 0.11, 0.04), GOLD)
    for s in SIDES:
        body.ball((s * 0.30, 0.44, 0), 0.12, fur, 9, 6)
        body.ball((s * 0.2, 0.36, 0.26), 0.025, GOLD, 6, 4)
    body.tube([(-0.26, 0.5, 0.14), (0, 0.28, 0.36), (0.27, 0.06, 0.2)], 0.03, wood, 6)
    head = Model("koalaHead")  # Hals im Ursprung
    head.ball((0, 0.26, 0.02), (0.34, 0.30, 0.30), lambda d: light if d.y < -0.35 and d.z > 0 else fur, 16, 11)
    head.ball((0, 0.22, 0.33), (0.085, 0.13, 0.07), dark, 9, 7)
    for s in SIDES:
        head.ball((s * 0.37, 0.44, -0.02), (0.20, 0.20, 0.10), fur, 11, 8)
        head.ball((s * 0.38, 0.43, 0.06), (0.13, 0.13, 0.05), (0.96, 0.80, 0.82), 9, 6)
        for k in range(5):
            a = 0.2 + 0.5 * k
            head.spike((s * (0.37 + 0.15 * math.cos(a)), 0.44 + 0.15 * math.sin(a), 0), (s * (0.37 + 0.29 * math.cos(a)), 0.44 + 0.29 * math.sin(a), 0), 0.05, light, WHITE, 4)
        head.eye((s * 0.145, 0.31, 0.26), 0.06, (0.95, 0.55, 0.15), (0.2, 0, 1), True)
        head.tube([(s * 0.06, 0.38, 0.33), (s * 0.22, 0.43, 0.27)], 0.02, dark, 5)
    head.tube([(-0.1, 0.07, 0.27), (0, 0.045, 0.30), (0.1, 0.07, 0.27)], 0.014, dark, 5)
    for tone, name in ((vest, "koalaScarfA"), ((0.16, 0.42, 0.62), "koalaScarfB")):
        scarf = Model(name)  # Kopftuch
        scarf.ball((0, 0.37, -0.01), (0.355, 0.24, 0.315), lambda d, c=tone: WHITE if (round(d.x * 5) + round(d.z * 5)) % 3 == 0 and d.y > 0.2 else c, 14, 8)
        for s in SIDES:
            scarf.spike((0, 0.33, -0.30), (s * 0.16, 0.12, -0.48), 0.06, tone, None, 4, 0.4)
    arm = Model("koalaBlade")  # Entersäbel als Arm, Schulter im Ursprung, Klinge entlang -y
    arm.ball((0, -0.03, 0), (0.09, 0.12, 0.09), fur, 9, 6)
    lathe(arm, (0, -0.10, 0), (0, -1, 0), [(0, 0.075, GOLD), (0.05, 0.085, GOLD), (0.07, 0.05, wood), (0.2, 0.045, wood)], 9)
    arm.torus((0, -0.25, 0.05), (1, 0, 0), 0.10, 0.018, GOLD, 12, 5)
    lathe(arm, (0, -0.30, 0), (0, -1, 0), [(0, 0.12, GOLD), (0.03, 0.02, GOLD)], 10)
    edge = [(-0.32, 0.0, 0.05), (-0.55, 0.03, 0.065), (-0.78, 0.09, 0.075), (-0.98, 0.19, 0.06), (-1.12, 0.31, 0.0)]
    for (y0, z0, w0), (y1, z1, w1) in zip(edge, edge[1:]):
        for s in SIDES:
            arm.face([(0, y0, z0 - w0), (s * 0.018, y0, z0), (s * 0.018, y1, z1), (0, y1, z1 - w1)], (0.70, 0.78, 0.88))
            arm.face([(s * 0.018, y0, z0), (0, y0, z0 + w0), (0, y1, z1 + w1), (s * 0.018, y1, z1)], (0.94, 0.97, 1))
    peg = Model("koalaPeg")  # Holzbein, Huefte im Ursprung, 0.52 lang
    lathe(peg, (0, 0, 0), (0, -1, 0), [(-0.04, 0.0, wood), (0, 0.10, wood), (0.10, 0.09, wood), (0.12, 0.10, STEEL), (0.16, 0.10, STEEL), (0.17, 0.065, wood), (0.46, 0.04, wood), (0.47, 0.055, STEEL), (0.52, 0.055, STEEL), (0.52, 0, STEEL)], 9)


def captain():
    bamboo, joint, leaf = (0.52, 0.74, 0.34), (0.32, 0.52, 0.22), (0.48, 0.70, 0.58)
    stick = Model("captainBody")  # Eukalyptus-Bambus-Stäbchen, 2.1 hoch, steht auf dem Ursprung
    steps = []
    for k in range(6):
        steps += [(0.35 * k, 0.17, joint), (0.35 * k + 0.03, 0.15, bamboo), (0.35 * k + 0.30, 0.145, bamboo)]
    lathe(stick, (0, 0, 0), (0, 1, 0), [(0, 0, joint)] + steps + [(2.1, 0.15, joint), (2.1, 0, joint)], 13)
    for k in range(9):  # Eukalyptusblaetter
        a, y = 2.4 * k, 0.5 + 0.17 * k
        d = Vector((math.cos(a), 0, -abs(math.sin(a))))
        base = Vector((0, y, 0)) + d * 0.13
        out = d + Vector((0, 0.45, 0))
        across = Vector((0, 1, 0)).cross(d).normalized() * 0.075
        double(stick, [base, base + out * 0.14 + across, base + out * 0.36, base + out * 0.14 - across], mix(leaf, WHITE, 0.12 * (k % 3)))
    stick.torus((0, 0.72, 0), (0, 1, 0), 0.165, 0.04, (0.45, 0.20, 0.14), 14, 5)
    stick.box((0, 0.72, 0.19), (0.13, 0.13, 0.05), GOLD)
    stick.eye((0.075, 1.62, 0.12), 0.075, (0.95, 0.7, 0.2), (0.1, 0, 1))
    stick.ball((-0.075, 1.62, 0.125), (0.075, 0.08, 0.05), DARK, 9, 6)  # Augenklappe
    stick.torus((0, 1.66, 0), (0.35, 1, 0), 0.165, 0.016, DARK, 14, 4)
    stick.tube([(-0.075, 1.36, 0.145), (0, 1.33, 0.155), (0.085, 1.39, 0.14)], 0.018, DARK, 5)
    stick.tube([(0.0, 1.73, 0.15), (0.15, 1.75, 0.10)], 0.02, joint, 5)
    stick.tube([(-0.14, 1.1, 0), (-0.32, 1.06, 0.02)], 0.05, bamboo, 7)  # die andere Hand fehlt
    stick.ball((-0.33, 1.06, 0.02), 0.058, WHITE, 8, 5)
    # Kapitaenshut
    lathe(stick, (0, 1.88, 0), (0, 1, 0), [(0, 0.24, DARK), (0.03, 0.26, (0.12, 0.12, 0.16)), (0.10, 0.19, (0.12, 0.12, 0.16)), (0.32, 0.13, (0.12, 0.12, 0.16)), (0.36, 0, DARK)], 13)
    for s in SIDES:
        stick.spike((s * 0.12, 1.92, 0), (s * 0.5, 2.10, 0), 0.17, (0.12, 0.12, 0.16), GOLD, 6, 0.4)
    stick.ball((0, 2.08, 0.16), 0.055, WHITE, 8, 5)
    stick.tube([(0.05, 2.15, -0.1), (0.25, 2.5, -0.25), (0.42, 2.55, -0.5)], 0.035, (0.95, 0.35, 0.3), 6)
    gun = Model("captainCannon")  # Kanonenhand, Schulter im Ursprung, Rohr entlang +z
    gun.tube([(0, 0, 0), (0.05, -0.05, 0.25)], 0.055, bamboo, 7)
    lathe(gun, (0.05, -0.05, 0.2), (0, 0, 1), [(0, 0.0, BRASS), (0.02, 0.13, BRASS), (0.1, 0.16, (0.20, 0.20, 0.25)), (0.35, 0.12, (0.20, 0.20, 0.25)), (0.6, 0.11, (0.20, 0.20, 0.25)), (0.62, 0.15, BRASS), (0.72, 0.15, BRASS), (0.72, 0.09, DARK), (0.4, 0, HOT)], 13)


# ---------------------------------------------------------------- UFO der Gorillas
def ufo():
    metal, deep = (0.62, 0.70, 0.78), (0.28, 0.33, 0.44)
    hull = Model("ufoHull")  # Mitte im Ursprung, Oberseite auf y = 0, Radius 6
    lathe(hull, (0, 0, 0), (0, 1, 0), [(-2.3, 0, HOT), (-2.3, 0.9, deep), (-2.0, 1.6, deep), (-1.25, 3.6, metal), (-0.75, 5.6, metal), (-0.62, 6.0, GOLD), (-0.42, 6.0, GOLD), (-0.35, 5.7, metal), (0, 3.6, deep), (0, 2.1, metal), (0.0, 0, (0.45, 0.52, 0.62))], 32)
    for k in range(16):
        a = TAU * k / 16
        d = Vector((math.cos(a), 0, math.sin(a)))
        hull.ball(d * 5.55 + Vector((0, -0.33, 0)), 0.2, ((1, 0.85, 0.3), GLOW)[k % 2], 8, 6)
        if k % 4 == 0:  # Bananen als Wappen
            n = Vector((-d.z, 0, d.x))
            hull.tube([d * 4.2 - n * 0.55 + Vector((0, -0.02, 0)), d * 4.6 + Vector((0, 0.0, 0)), d * 4.2 + n * 0.55 + Vector((0, -0.02, 0))], 0.13, (1, 0.86, 0.2), 7)
    for k in range(3):
        a = TAU * k / 3 + 0.5
        d = Vector((math.cos(a), 0, math.sin(a)))
        hull.tube([d * 2.4 + Vector((0, -1.6, 0)), d * 3.6 + Vector((0, -2.9, 0))], 0.12, STEEL, 7)
        hull.ball(d * 3.6 + Vector((0, -2.95, 0)), (0.42, 0.14, 0.42), deep, 10, 5)
    frame = Model("ufoFrame")  # Rippen der Glaskuppel, oben offen: Ring bei y = 1.9
    dome = lambda a, b: Vector((2.1 * math.cos(b) * math.cos(a), 2.35 * math.sin(b), 2.1 * math.cos(b) * math.sin(a)))
    for k in range(8):
        a = TAU * k / 8
        frame.tube([dome(a, 0.98 * j / 6) for j in range(7)], 0.045, GOLD, 5)
    frame.torus((0, 0.04, 0), (0, 1, 0), 2.1, 0.1, BRASS, 28, 6)
    frame.torus((0, 2.35 * math.sin(0.98), 0), (0, 1, 0), 2.1 * math.cos(0.98), 0.08, BRASS, 22, 6)
    frame.box((0, 0.45, 1.2), (1.2, 0.5, 0.35), deep, (-0.4, 0, 0))
    for k in range(5):
        frame.ball((-0.44 + 0.22 * k, 0.74, 1.12), 0.06, (HOT, GLOW, (1, 0.85, 0.3))[k % 3], 7, 5)
    glass = Model("ufoGlass", 0)
    for i in range(20):
        for j in range(7):
            a, b, c, d = TAU * i / 20, TAU * (i + 1) / 20, 0.98 * j / 7, 0.98 * (j + 1) / 7
            glass.face([dome(a, c), dome(b, c), dome(b, d), dome(a, d)], WHITE)
    hat = Model("pirateHat")  # schwarzer Dreispitz fuer den Gorilla, sitzt auf dem Ursprung
    black = (0.10, 0.10, 0.13)
    lathe(hat, (0, 0, 0), (0, 1, 0), [(0, 0.46, black), (0.04, 0.48, black), (0.08, 0.30, black), (0.30, 0.24, black), (0.36, 0, black)], 15)
    for a in (PI / 2, PI / 2 + TAU / 3, PI / 2 - TAU / 3):
        for s in SIDES:
            b = a + s * 0.95
            double(hat, [(0.30 * math.cos(a), 0.06, 0.30 * math.sin(a)), (0.60 * math.cos(b), 0.05, 0.60 * math.sin(b)), (0.52 * math.cos(b), 0.24, 0.52 * math.sin(b)), (0.32 * math.cos(a), 0.40, 0.32 * math.sin(a))], (0.14, 0.14, 0.18))
            hat.tube([(0.60 * math.cos(b), 0.05, 0.60 * math.sin(b)), (0.52 * math.cos(b), 0.24, 0.52 * math.sin(b)), (0.32 * math.cos(a), 0.41, 0.32 * math.sin(a))], 0.022, GOLD, 5)
    hat.ball((0, 0.25, 0.33), (0.13, 0.12, 0.06), WHITE, 9, 6)
    for s in SIDES:
        hat.ball((s * 0.04, 0.26, 0.375), 0.026, DARK, 6, 4)
        hat.tube([(s * 0.17, 0.10, 0.33), (0, 0.13, 0.36), (-s * 0.15, 0.17, 0.33)], 0.02, (1, 0.86, 0.2), 5)
    gun = Model("harpoonGun")  # Griff im Ursprung, Lauf entlang +z, 1.5 lang
    gun.box((0, -0.08, -0.35), (0.09, 0.2, 0.55), (0.48, 0.28, 0.15), (0.15, 0, 0))
    lathe(gun, (0, 0.05, -0.15), (0, 0, 1), [(0, 0.0, STEEL), (0.0, 0.08, BRASS), (0.2, 0.09, BRASS), (0.22, 0.06, STEEL), (1.15, 0.055, STEEL), (1.17, 0.09, BRASS), (1.25, 0.09, BRASS), (1.25, 0.04, DARK)], 10)
    gun.torus((0, -0.05, 0.25), (1, 0, 0), 0.13, 0.05, (0.80, 0.70, 0.48), 12, 5)
    gun.ball((0, 0.15, 0.0), 0.04, GLOW, 7, 5)
    bolt = Model("harpoonBolt")  # 1.1 lang entlang +z
    bolt.tube([(0, 0, -0.55), (0, 0, 0.35)], 0.028, STEEL, 6)
    bolt.spike((0, 0, 0.3), (0, 0, 0.62), 0.07, (0.8, 0.88, 0.95), WHITE, 4)
    for s in SIDES:
        bolt.spike((s * 0.03, 0, 0.36), (s * 0.13, 0, 0.18), 0.03, (0.8, 0.88, 0.95), None, 4)
    capture_net()


def capture_net():
    """Geschlossener Netzbeutel um die liegende Figur: flacher Boden, Bauch, oben zusammengerafft und verschnuert."""
    net = Model("harpoonNet")  # Boden bei y = 0, Knoten bei 1.22, siehe NetHigh im Code
    rope, worn, cord = (0.90, 0.77, 0.47), (0.74, 0.58, 0.33), (0.80, 0.27, 0.16)
    # Umriss von der Bodenmitte bis zum Knoten: Halbmesser und Hoehe
    outline = [(0.10, 0.014), (0.34, 0.014), (0.57, 0.016), (0.74, 0.07), (0.83, 0.22), (0.855, 0.40), (0.81, 0.58), (0.71, 0.76), (0.55, 0.92), (0.35, 1.05), (0.17, 1.14), (0.065, 1.22)]
    strands, last = 16, len(outline) - 1

    def at(k, i):  # die Seile laufen schraeg, je Stufe eine halbe Masche weiter
        a = TAU * (k + 0.5 * i) / strands
        r, y = outline[i]
        # zwischen den Knoten haengt das Netz leicht durch, darum schwankt der Bauch
        r *= 1 + 0.025 * math.sin(3 * a + 1) * (1 if 2 < i < last - 2 else 0)
        return Vector((r * math.cos(a), y, r * math.sin(a)))

    for k in range(strands):
        for s in SIDES:
            # Zwei gegenlaeufige Scharen treffen sich in jeder Stufe am selben Punkt
            path = [at(k if s > 0 else k - i, i) for i in range(len(outline))]
            net.tube(path, [0.013] + [0.0165] * (last - 1) + [0.012], rope if (k + (s > 0)) % 3 else worn, 4)
        for i in range(2, last - 1):
            net.ball(at(k, i), 0.028, worn, 5, 3)
        if k % 2 == 0:  # Bleigewichte am Saum
            r = at(k, 3)
            net.ball((r.x * 1.03, 0.055, r.z * 1.03), 0.05, STEEL, 7, 5)
    for j in range(3):  # Verschnuerung
        net.tube([(0.08 * math.cos(TAU * q / 10), 1.195 + 0.026 * j + 0.0026 * q, 0.08 * math.sin(TAU * q / 10)) for q in range(11)], 0.017, cord, 5)
    for k in range(9):  # Schopf ueber dem Knoten
        a = TAU * k / 9
        lean = 0.10 + 0.05 * math.sin(2.3 * k)
        net.tube([(0.035 * math.cos(a), 1.24, 0.035 * math.sin(a)), (0.6 * lean * math.cos(a), 1.33, 0.6 * lean * math.sin(a)), (1.5 * lean * math.cos(a), 1.37 - 0.03 * (k % 3), 1.5 * lean * math.sin(a))], [0.017, 0.015, 0.011], rope if k % 2 else worn, 4)
    net.tube([(0, 1.24, 0), (0.0, 1.36, 0.0), (0.055, 1.43, 0), (0, 1.49, 0), (-0.055, 1.43, 0), (0, 1.36, 0.012)], 0.016, STEEL, 5)  # Oese fuer die Seile


# ---------------------------------------------------------------- Gorillaplanet
STONE = [(0.66, 0.60, 0.46), (0.60, 0.55, 0.43), (0.71, 0.65, 0.50)]
MOSS, JADE, BANANA = (0.38, 0.55, 0.26), (0.25, 0.70, 0.55), (1.0, 0.84, 0.20)


def banana(model, c, turn, size, tone=GOLD, flat=False):
    """Banane in der Ebene z = c[2]; turn dreht sie, ihre Hohlseite zeigt danach entlang -y."""
    c = Vector(c)
    pts = []
    for k in range(6):
        a = -0.95 + 1.9 * k / 5
        p = Vector((math.sin(a), math.cos(a) - 0.8, 0)) * size
        pts.append(c + Matrix.Rotation(turn, 3, "Z") @ p)
    model.loft([(p, size * r, size * r, tone) for p, r in zip(pts, (0.05, 0.17, 0.22, 0.22, 0.17, 0.05))], 6 if flat else 8)


def ape_mask(model, c, size, stone=STONE[1]):
    """Gorillagesicht als Relief, Blick nach -z."""
    c = Vector(c)
    at = lambda x, y, z: c + Vector((x, y, z)) * size
    model.ball(c, (0.95 * size, 0.9 * size, 0.35 * size), stone, 14, 9)
    model.box(at(0, 0.32, -0.33), (1.35 * size, 0.24 * size, 0.24 * size), STONE[0])
    for s in SIDES:
        model.ball(at(s * 0.34, 0.12, -0.33), 0.13 * size, JADE, 8, 6)
        model.ball(at(s * 0.12, -0.18, -0.46), 0.08 * size, DARK, 7, 5)
        model.ball(at(s * 0.95, 0.1, 0), (0.2 * size, 0.3 * size, 0.16 * size), stone, 8, 6)
        model.spike(at(s * 0.3, -0.52, -0.4), at(s * 0.3, -0.75, -0.46), 0.07 * size, WHITE, None, 5)
    model.ball(at(0, -0.22, -0.32), (0.34 * size, 0.18 * size, 0.18 * size), STONE[2], 10, 6)
    model.box(at(0, -0.52, -0.34), (0.8 * size, 0.1 * size, 0.12 * size), DARK)


def ape_isle():
    rng = random.Random(11)
    isle = Model("apeIsle")  # Mitte (0, 0, 8), Radius 41, Landegrube bei (0, 0, -20)
    mid = Vector((0, 0, 8))
    pit, hole = Vector((0, 0, -20)), 6.35
    grass = [(0.42, 0.66, 0.28), (0.36, 0.60, 0.25), (0.50, 0.70, 0.30)]

    def paint(p):
        d = (p - Vector((0, 0, -3))).length
        if abs(p.x) < 4.2 and -13.5 < p.z < 11 or d < 9:
            return STONE[int(d * 1.7 + math.atan2(p.x, p.z + 3) * 3) % 3]
        if (p - pit).length < 8.6:
            return STONE[1]
        return rng.choice(grass)

    step = 1.6
    n = int(42 / step) + 1
    for i in range(-n, n):
        for j in range(-n, n):
            quad = [mid + Vector((x * step, 0, z * step)) for x, z in ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))]
            centre = sum(quad, Vector()) / 4
            if (centre - mid).length > 41.5 or (centre - pit).length < hole + 1.3:
                continue
            isle.face(quad, paint(centre))
    lathe(isle, pit, (0, 1, 0), [(0.02, hole + 2.4, STONE[1]), (0.06, hole + 0.5, GOLD), (0.06, hole, STONE[2]), (-1.4, hole, STONE[0]), (-3.4, hole - 0.4, DARK), (-3.4, 0, DARK)], 36)
    # Unterseite: Fels mit Kristallen
    ring = lambda k, r, y: mid + Vector((math.cos(TAU * k / 30) * r * (1 + 0.07 * math.sin(5 * k)), y, math.sin(TAU * k / 30) * r * (1 + 0.07 * math.cos(3 * k))))
    levels = [(41.3, 0.0, grass[1]), (40.6, -1.8, (0.45, 0.36, 0.26)), (34, -6.5, (0.50, 0.42, 0.33)), (24, -14, (0.42, 0.36, 0.32)), (12, -23, (0.36, 0.31, 0.32)), (3, -31, (0.30, 0.27, 0.32))]
    for (r0, y0, tone), (r1, y1, _) in zip(levels, levels[1:]):
        for k in range(30):
            isle.face([ring(k, r0, y0), ring(k + 1, r0, y0), ring(k + 1, r1, y1), ring(k, r1, y1)], tone)
    for k in range(26):
        a, r = 2.4 * k, 9 + 1.1 * k
        base = mid + Vector((math.cos(a) * r, -26 + 0.65 * r, math.sin(a) * r))
        isle.spike(base, base + Vector((rng.uniform(-1, 1), -rng.uniform(2, 4.5), rng.uniform(-1, 1))), 0.8, JADE, GLOW, 6)
    # Bananenstauden, Farn und Steine
    for k in range(26):
        a = 0.75 + 4.8 * k / 25 - PI / 2 + 0.3 * math.sin(k * 5)
        r = rng.uniform(27, 37)
        p = mid + Vector((math.cos(a) * r, 0, math.sin(a) * r))
        if abs(p.x) < 19 and p.z > 6 or (p - pit).length < 11:
            continue
        h = rng.uniform(3.2, 5.2)
        isle.tube([p, p + Vector((0.2, h * 0.5, 0.1)), p + Vector((0.1, h, 0))], 0.24, (0.55, 0.50, 0.26), 7)
        top = p + Vector((0.1, h, 0))
        for j in range(7):
            b = TAU * j / 7 + k
            d = Vector((math.cos(b), 0, math.sin(b)))
            w = Vector((-d.z, 0, d.x)) * 0.42
            m = top + d * 1.4 + Vector((0, 0.75, 0))
            double(isle, [top, m + w, top + d * 2.9 - Vector((0, 0.2, 0)), m - w], ((0.35, 0.70, 0.25), (0.45, 0.78, 0.30))[j % 2])
        for j in range(5):
            b = TAU * j / 5
            banana(isle, top + Vector((0.25 * math.cos(b), -0.45, 0.25 * math.sin(b))), b, 0.22, BANANA, True)
    for k in range(18):
        a = rng.uniform(0, TAU)
        p = mid + Vector((math.cos(a) * 38, 0.2, math.sin(a) * 38))
        isle.ball(p, (rng.uniform(0.6, 1.5), rng.uniform(0.5, 1.2), rng.uniform(0.6, 1.4)), rng.choice(STONE), 7, 5)


def ape_temple():
    rng = random.Random(5)
    temple = Model("apeTemple")  # Vorderkante bei z = 0, 32 tief, 31 breit; Tor bei x = 0
    rise, inset, wide, deep = 2.1, 2.2, 15.5, 32

    def wall(p, u, v, nu, nv, tones=STONE):
        """Mauer aus Quadern: Ecke p, Kanten u und v."""
        p, u, v = Vector(p), Vector(u), Vector(v)
        for i in range(nu):
            for j in range(nv):
                tone = rng.choice(tones)
                if rng.random() < 0.10:
                    tone = mix(tone, MOSS, 0.6)
                temple.face([p + u * (i / nu) + v * (j / nv), p + u * ((i + 1) / nu) + v * (j / nv), p + u * ((i + 1) / nu) + v * ((j + 1) / nv), p + u * (i / nu) + v * ((j + 1) / nv)], tone)

    for k in range(6):
        w, z0, z1, y = wide - inset * k, inset * k, deep - inset * k, rise * k
        n = max(3, int(w))
        if y < 6.2:  # vorne bleibt die Oeffnung fuer das Tor frei
            for s in SIDES:
                wall((s * 4.4, y, z0), (s * (w - 4.4), 0, 0), (0, rise, 0), max(2, int(n * 0.7)), 2)
        else:
            wall((-w, y, z0), (2 * w, 0, 0), (0, rise, 0), 2 * n, 2)
        wall((-w, y, z1), (2 * w, 0, 0), (0, rise, 0), 2 * n, 2)
        for s in SIDES:
            wall((s * w, y, z0), (0, 0, z1 - z0), (0, rise, 0), n + 6, 2)
            temple.box((s * (w + 0.1), y + rise - 0.15, (z0 + z1) / 2), (0.35, 0.34, z1 - z0 + 0.4), STONE[2])
        for z in (z0 - 0.1, z1 + 0.1):
            if z > 1 and y < 6.2 and z == z0 - 0.1 or k == 0 and z < 1:
                for s in SIDES:
                    temple.box((s * (w + 4.4) / 2, y + rise - 0.15, z), (w - 4.4, 0.34, 0.35), STONE[2])
            else:
                temple.box((0, y + rise - 0.15, z), (2 * w + 0.4, 0.34, 0.35), STONE[2])
        # Absatz: Rahmen aus vier Platten, das Innere bleibt fuer die Halle hohl
        w2, za, zb, top = w - inset, z0 + inset, z1 - inset, y + rise
        for s in SIDES:
            temple.face([(s * w, top, z0), (s * w, top, z1), (s * w2, top, zb), (s * w2, top, za)], MOSS if k % 2 else STONE[1])
        temple.face([(-w, top, z1), (w, top, z1), (w2, top, zb), (-w2, top, zb)], MOSS if k % 2 else STONE[1])
        if top < 5.2:  # auch die Absätze lassen das Tor frei, sonst schweben sie im Eingang
            for s in SIDES:
                temple.face([(s * 4.4, top, z0), (s * w, top, z0), (s * w2, top, za), (s * 4.4, top, za)], MOSS if k % 2 else STONE[1])
        else:
            temple.face([(-w, top, z0), (w, top, z0), (w2, top, za), (-w2, top, za)], MOSS if k % 2 else STONE[1])
        if k < 5:
            for s in SIDES:  # Bananenranken und Jade an den Ecken
                temple.box((s * (w - 0.6), y + rise * 0.5, z0 - 0.12), (0.8, 1.0, 0.2), JADE)
                banana(temple, (s * (w - 0.6), y + rise * 0.5, z0 - 0.3), 0.4 * s, 0.42)
    # Dach und Schrein
    y, w = rise * 6, wide - inset * 6
    zc = deep / 2
    temple.face([(-w, y, inset * 6), (w, y, inset * 6), (w, y, deep - inset * 6), (-w, y, deep - inset * 6)], STONE[0])
    temple.box((0, y + 1.6, zc), (4.4, 3.2, 4.0), STONE[1], (0, 0, 0), 0.86)
    temple.box((0, y + 3.5, zc), (5.2, 0.7, 4.8), STONE[2])
    ape_mask(temple, (0, y + 1.8, zc - 2.1), 1.15)
    banana(temple, (0, y + 5.2, zc), 0, 1.7, BANANA)
    # Treppen links und rechts des Tors
    for s in SIDES:
        for k in range(18):
            h = rise * 3 * (k + 1) / 18
            temple.box((s * 6.6, h / 2, -2.6 + inset * 3 * k / 18 + 1.3), (2.6, h, 2.9), STONE[k % 3])
    # Torhaus mit Gorillagesicht
    for s in SIDES:
        temple.box((s * 3.45, 3.1, 2.4), (1.9, 6.2, 8.8), STONE[1])
        temple.box((s * 3.45, 2.6, -2.15), (1.3, 0.5, 0.3), GOLD)
        for k in range(3):
            banana(temple, (s * 3.45, 1.0 + 1.4 * k, -2.2), 0.5 * s, 0.4)
    temple.box((0, 6.1, 2.4), (8.8, 1.7, 8.8), STONE[0])
    temple.box((0, 5.1, -2.15), (5.0, 0.35, 0.5), GOLD)
    ape_mask(temple, (0, 7.9, -1.6), 1.7)
    # Innen: Gang und Halle. Halle 16 breit, z von 7 bis 24, 8 hoch
    dark = [mix(c, (0.42, 0.24, 0.20), 0.45) for c in STONE]
    wall((-8, 0, 7), (0, 0, 17.4), (0, 8, 0), 12, 6, dark)
    wall((8, 0, 7), (0, 0, 17.4), (0, 8, 0), 12, 6, dark)
    wall((-8, 0, 24.4), (16, 0, 0), (0, 8, 0), 12, 6, [mix((0.45, 0.12, 0.14), c, 0.25) for c in STONE])
    wall((-8, 8, 7), (16, 0, 0), (0, 0, 17.4), 8, 8, dark)
    for s in SIDES:
        wall((s * 2.5, 0, 7), (s * 5.5, 0, 0), (0, 8, 0), 4, 6, dark)
    wall((-2.5, 5.2, 7), (5, 0, 0), (0, 2.8, 0), 4, 2, dark)
    for i in range(16):
        for j in range(26):
            x, z = -8 + i, -1.6 + j
            if z < 7 and abs(x + 0.5) > 2.6:
                continue
            red = abs(x + 0.5) < 1.6
            temple.face([(x, 0.015, z), (x + 1, 0.015, z), (x + 1, 0.015, z + 1), (x, 0.015, z + 1)], (0.62, 0.12, 0.16) if red else (GOLD if abs(x + 0.5) < 2.2 and z > 7 else dark[(i + j) % 3]))
    for s in SIDES:
        for z in (10.5, 17):
            lathe(temple, (s * 5.2, 0, z), (0, 1, 0), [(0, 0.75, GOLD), (0.35, 0.75, GOLD), (0.4, 0.5, STONE[2]), (3.8, 0.46, JADE), (4.1, 0.46, JADE), (4.2, 0.48, STONE[2]), (7.2, 0.55, GOLD), (7.5, 0.85, GOLD), (8, 0.9, GOLD)], 12)
            for k in range(5):
                a = TAU * k / 5
                banana(temple, (s * 5.2 + 0.62 * math.cos(a), 7.0, z + 0.62 * math.sin(a)), 0, 0.3)
        for k, z in enumerate((13.8, 20.6)):  # Vitrinen
            temple.box((s * 7.2, 0.55, z), (1.1, 1.1, 1.1), STONE[2])
            temple.box((s * 7.2, 1.14, z), (1.25, 0.1, 1.25), GOLD)
            if (k + (s > 0)) % 2:
                temple.ball((s * 7.2, 1.75, z), (0.5, 0.52, 0.5), (0.45, 0.42, 0.40), 9, 7)
                temple.torus((s * 7.2, 1.75, z), (0.3, 1, 0), 0.52, 0.05, GOLD, 14, 5)
            else:
                banana(temple, (s * 7.2, 1.7, z), 0, 0.55, BANANA)


def ape_things():
    relic = Model("apeRelic")  # schwebender Steinblock mit Jade, 1 breit
    relic.box((0, 0, 0), (1.2, 0.9, 1.0), STONE[1], (0.2, 0.3, 0.1), 0.8)
    relic.box((0.1, 0.55, 0), (0.8, 0.3, 0.8), MOSS, (0.2, 0.3, 0.1))
    relic.spike((0, -0.4, 0), (0, -1.2, 0), 0.3, JADE, GLOW, 5)
    torch = Model("apeTorch")
    lathe(torch, (0, 0, 0), (0, 1, 0), [(0, 0.34, STONE[1]), (0.25, 0.30, STONE[2]), (0.3, 0.16, STONE[0]), (1.7, 0.14, STONE[1]), (1.8, 0.34, GOLD), (2.2, 0.42, GOLD), (2.2, 0.3, DARK), (2.0, 0, DARK)], 10)
    stand = Model("poleStand")  # Pfosten hinter dem X, Nabe auf 2.4
    stand.box((0, 0.15, 0), (2.4, 0.3, 1.4), STONE[2])
    lathe(stand, (0, 0.3, 0.1), (0, 1, 0), [(0, 0.42, STONE[0]), (0.6, 0.28, STONE[1]), (2.1, 0.24, STONE[0]), (2.5, 0.3, GOLD), (2.6, 0, GOLD)], 10)
    lathe(stand, (0, 2.4, 0.1), (0, 0, -1), [(0, 0.34, BRASS), (0.25, 0.30, STEEL), (0.4, 0.18, STEEL)], 12)
    for k in range(10):
        a = TAU * k / 10
        stand.box((0.42 * math.cos(a), 2.4 + 0.42 * math.sin(a), 0.0), (0.12, 0.12, 0.16), BRASS, (0, 0, a))
    cross = Model("xPole")  # Nabe im Ursprung, Balken zu Haenden und Fuessen
    wood = (0.45, 0.28, 0.17)
    for s in SIDES:
        for tip in (Vector((s * 0.98, 1.18, 0)), Vector((s * 0.74, -1.40, 0))):
            cross.tube([(0, 0, 0), tip * 0.5, tip], 0.15, wood, 8)
            cross.ball(tip, 0.19, GOLD, 9, 6)
            for t in (0.42, 0.86):
                cross.torus(tip * t, tip, 0.16, 0.035, STEEL, 12, 5)
    lathe(cross, (0, 0, 0.2), (0, 0, -1), [(0, 0.36, BRASS), (0.3, 0.36, BRASS), (0.38, 0.2, GOLD), (0.4, 0, GLOW)], 14)
    clamp = Model("magShackle")  # Magnetfessel um Hand- oder Fussgelenk, Achse y
    clamp.torus((0, 0, 0), (0, 1, 0), 0.15, 0.05, STEEL, 14, 6)
    clamp.torus((0, 0.06, 0), (0, 1, 0), 0.15, 0.022, GLOW, 14, 4)
    clamp.torus((0, -0.06, 0), (0, 1, 0), 0.15, 0.022, GLOW, 14, 4)
    for s, tone in ((-1, (0.9, 0.2, 0.2)), (1, (0.25, 0.4, 0.95))):
        clamp.box((s * 0.2, 0, 0.03), (0.09, 0.17, 0.13), tone)
        clamp.box((s * 0.2, 0, 0.12), (0.09, 0.17, 0.06), WHITE)
    crown = Model("bananaCrown")  # Krone aus Bananen
    crown.torus((0, 0.06, 0), (0, 1, 0), 0.42, 0.06, GOLD, 20, 6)
    for k in range(9):
        a = TAU * k / 9
        d = Vector((math.cos(a), 0, math.sin(a)))
        pts = [d * 0.42 + Vector((0, 0.08, 0)), d * 0.50 + Vector((0, 0.24, 0)), d * 0.50 + Vector((0, 0.42, 0)), d * 0.40 + Vector((0, 0.58, 0))]
        crown.loft([(p, r, r, tone) for p, r, tone in zip(pts, (0.05, 0.085, 0.075, 0.02), (BANANA, BANANA, BANANA, (0.45, 0.30, 0.12)))], 7)
        crown.ball(d * 0.47 + Vector((0, 0.06, 0)), 0.045, ((0.9, 0.15, 0.25), JADE)[k % 2], 6, 4)
    cape = Model("apeCape")  # Umhang, oben im Ursprung
    for i in range(6):
        for j in range(5):
            at = lambda p, q: Vector(((-0.55 + 1.1 * p / 6) * (1 + 0.09 * q), -0.3 * q, -0.08 - 0.05 * q + 0.05 * math.sin(p * 2 + q)))
            double(cape, [at(i, j), at(i + 1, j), at(i + 1, j + 1), at(i, j + 1)], GOLD if j == 4 or i in (0, 5) else (0.66, 0.10, 0.18))
    cape.torus((0, 0.02, 0.06), (0, 0.4, 1), 0.5, 0.07, WHITE, 16, 5, 0.4)
    key = Model("ufoKey")  # Zugang: goldene Banane mit leuchtender Karte
    banana(key, (0, 0, 0), 0, 0.17, BANANA)
    key.box((0, -0.03, 0.05), (0.12, 0.08, 0.015), DARK)
    key.box((0, -0.03, 0.06), (0.08, 0.045, 0.01), GLOW)
    key.torus((0.17, -0.04, 0), (0, 0, 1), 0.04, 0.012, STEEL, 10, 4)


def frame_and_painting():
    half_w, half_h = 4.0, 3.24  # Bild 8 x 6.48
    frame = Model("bananaFrame")  # goldene Bananen, Blick nach +z
    frame.box((0, 0, -0.12), (2 * half_w + 0.5, 2 * half_h + 0.5, 0.16), (0.30, 0.18, 0.10))
    count_x, count_y = 13, 10
    for k in range(count_x):
        x = -half_w + 2 * half_w * k / (count_x - 1)
        for s in SIDES:
            banana(frame, (x, s * (half_h + 0.22), 0.05 + 0.05 * (k % 2)), (0 if s > 0 else PI) + 0.12 * (-1) ** k, 0.46, ((1.0, 0.62, 0.10), (1.0, 0.72, 0.16))[k % 2])
    for k in range(count_y):
        y = -half_h + 2 * half_h * k / (count_y - 1)
        for s in SIDES:
            banana(frame, (s * (half_w + 0.22), y, 0.05 + 0.05 * (k % 2)), -s * PI / 2 + 0.12 * (-1) ** k, 0.46, ((1.0, 0.62, 0.10), (1.0, 0.72, 0.16))[k % 2])
    for sx in SIDES:
        for sy in SIDES:
            for k in range(3):
                banana(frame, (sx * (half_w + 0.3), sy * (half_h + 0.3), 0.16), math.atan2(-sx, sy) + 0.55 * (k - 1), 0.62, (1.0, 0.70, 0.14))
            frame.ball((sx * (half_w + 0.3), sy * (half_h + 0.3), 0.3), 0.2, (0.85, 0.12, 0.25), 10, 7)
    paint_portrait(half_w, half_h)


def paint_portrait(half_w, half_h):
    """Oelgemaelde aus einzelnen Pinselstrichen. Vorlage: portrait.png, drei Bilder aus dem Spiel nebeneinander
    (normal, andere Haut, andere Haare). Striche auf Haut und Haar tragen die Kennung, mit der das Spiel sie in den
    Farben der eigenen Figur zeichnet."""
    import numpy as np

    image = bpy.data.images.load(os.path.join(HERE, "portrait.png"))
    w, h = image.size
    data = np.array(image.pixels[:], dtype=np.float32).reshape(h, w, 4)[:, :, :3]
    w //= 3
    plain, skin, hair = data[:, :w], data[:, w : 2 * w], data[:, 2 * w :]
    is_skin, is_hair = np.abs(plain - skin).sum(2) > 0.12, np.abs(plain - hair).sum(2) > 0.12

    def blur(a, r):
        for axis in (0, 1):
            a = sum(np.roll(a, k, axis) for k in range(-r, r + 1)) / (2 * r + 1)
        return a

    # Abendlicht: heller, waermer und farbiger als das Vorbild, oben links kommt die Sonne herein
    ys, xs = np.mgrid[0:h, 0:w].astype(np.float32)
    sun = np.exp(-(((xs / w - 0.42) / 0.5) ** 2 + ((ys / h - 0.52) / 0.42) ** 2))[:, :, None]
    marked = (is_skin | is_hair)[:, :, None]
    lifted = np.clip(plain, 0, 1) ** 0.72
    grey = lifted.mean(2, keepdims=True)
    warm = grey + (lifted - grey) * 1.45
    warm = warm * np.array([1.16, 1.04, 0.84]) + sun * np.array([0.26, 0.15, 0.02]) * (0.35 + grey)
    plain = np.where(marked, np.clip(lifted * 1.25, 0, 1), np.clip(warm, 0.03, 1)).astype(np.float32)
    # Fels, Gorilla und Figur werden feiner gemalt als der Wald
    fine = blur(marked[:, :, 0].astype(np.float32), 30) > 0.004
    fine |= ((xs / w - 0.70) / 0.24) ** 2 + ((ys / h - 0.42) / 0.44) ** 2 < 1
    light = blur(plain, 2).mean(2)
    gy, gx = np.gradient(blur(light, 3))
    rng = random.Random(8)
    canvas = Model("portrait", 0)
    painted = blur(plain, 14)
    # Grundierung, damit zwischen den Strichen nichts durchscheint
    for a in range(20):
        for b in range(16):
            c = painted[int((b + 0.5) / 16 * h), int((a + 0.5) / 20 * w)]
            x0, y0, dx, dy = -half_w + a * half_w / 10, -half_h + b * half_h / 8, half_w / 10, half_h / 8
            canvas.face([(x0, y0, 0), (x0 + dx, y0, 0), (x0 + dx, y0 + dy, 0), (x0, y0 + dy, 0)], tuple(float(v) for v in c))
    depth = 0.0
    for size, radius, limit, spread in ((0.34, 9, 0.0, 0.05), (0.18, 5, 0.08, 0.04), (0.10, 2, 0.10, 0.03), (0.058, 1, 0.11, 0.015)):
        soft = blur(plain, radius)
        error = np.abs(soft - painted).sum(2)
        step = size * 0.62
        spots = [(-half_w + step * (i + 0.5), -half_h + step * (j + 0.5)) for i in range(int(2 * half_w / step)) for j in range(int(2 * half_h / step))]
        rng.shuffle(spots)
        for px, py in spots:
            px, py = px + rng.uniform(-0.4, 0.4) * step, py + rng.uniform(-0.4, 0.4) * step
            i, j = int((px + half_w) / (2 * half_w) * (w - 1)), int((py + half_h) / (2 * half_h) * (h - 1))
            if not (0 <= i < w and 0 <= j < h) or error[j, i] < limit * (0.8 if fine[j, i] else 1.7):
                continue
            tag = 41 if is_skin[j, i] and size < 0.2 else 82 if is_hair[j, i] and size < 0.2 else 255
            turn = math.atan2(gx[j, i], -gy[j, i]) if abs(gx[j, i]) + abs(gy[j, i]) > 0.004 else 0.5 * math.sin(px * 1.1) + 0.7 * math.cos(py * 1.3 + px * 0.4)
            c = plain[j, i] if radius == 1 or tag != 255 else soft[j, i]
            shade = rng.uniform(-spread, spread)
            c = tuple(max(0.02, min(1, float(v) + shade)) for v in c)
            along = Vector((math.cos(turn), math.sin(turn), 0)) * size * rng.uniform(0.75, 1.15)
            across = Vector((-math.sin(turn), math.cos(turn), 0)) * size * rng.uniform(0.3, 0.42)
            o = Vector((px, py, 0.01 + depth))
            depth += 0.000005
            clip = lambda p: Vector((max(-half_w, min(half_w, p.x)), max(-half_h, min(half_h, p.y)), p.z))
            ring = [clip(o + along * a + across * b) for a, b in ((-1, 0), (-0.7, 0.9), (0.6, 1), (1, 0.1), (0.7, -0.9), (-0.6, -1))]
            canvas.faces.append((ring, c + (tag / 255,)))
        painted = np.where((error >= limit)[:, :, None], soft, painted)
    # Signatur unten rechts: eine kleine Banane
    banana(canvas, (half_w - 0.35, -half_h + 0.3, 0.06), 0.4, 0.14, BANANA, True)


for build in (sky, sea_outside, reef, fishes, screens, puffer, ship, koalas, captain, ufo, ape_isle, ape_temple, ape_things, frame_and_painting):
    build()
args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
target = args[0] if args else os.path.join(HERE, "..", "Unity", "Assets", "Resources", "StoryModels.bytes")
lumen.save(target, [m.build() for m in models])
