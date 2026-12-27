"""Baut die Modelle der großen Reise hinter der Holzburg: Unity/Assets/Resources/StoryModels.bytes.

blender --background --factory-startup --python-exit-code 3 --python Blender/build_story_models.py
Optional hinter "--": anderer Zielpfad.

Modellklasse und Farben kommen aus dem Kopf von build_creatures.py: x = rechts, y = oben, z = vorne, 1 Einheit = 1 Meter,
der Ursprung jedes Modells ist sein Drehpunkt. Zusammengesetzt werden die Teile in Unity/Assets/Scripts/Story:
  story*, ice*    SkyDuel und DrakeStyles
  sea*            WaterPlanet
"""
import os

with open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "build_creatures.py"), encoding="utf-8") as toolbox:
    exec(compile(toolbox.read().split("# ---------------------------------------------------------------- Hunde")[0], "build_creatures.py", "exec"))

TAU = 2 * PI
SIDES = (-1, 1)
GOLD = (0.98, 0.76, 0.26)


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
    roof = Model("seaRoof", 0)  # Wasserspiegel, 180 x 340
    for i in range(18):
        for j in range(34):
            x, z = -90 + 10 * i, -170 + 10 * j
            roof.face([(x, 0, z), (x + 10, 0, z), (x + 10, 0, z + 10), (x, 0, z + 10)], (0.2, 0.7, 0.8))


sky()
sea_outside()
args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
target = args[0] if args else os.path.join(HERE, "..", "Unity", "Assets", "Resources", "StoryModels.bytes")
lumen.save(target, [m.build() for m in models])
