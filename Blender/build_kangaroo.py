"""Baut das Känguru mit dem Springseil und schreibt Unity/Assets/Resources/KangarooModels.bytes.

blender --background --factory-startup --python-exit-code 3 --python Blender/build_kangaroo.py

Masse in Spielkoordinaten (x rechts, y oben, z vorne, Meter). Ursprung jedes Modells ist sein Drehpunkt, die Glieder
haengen im Ruhezustand nach unten. Zusammengesetzt und bewegt wird es in Creatures/Fernlicht.Kangaroo.cs. Die Masse
THIGH, SHIN, ARM und HAND stehen dort ebenfalls und muessen zusammenpassen.

Die Fuesse sind Pogo-Sticks aus drei Teilen untereinander: kangFoot (Knoechel bis -HOUSING), kangSpring (Laenge 1, der
Code staucht y auf die Federlaenge) und kangPad (Sohle bei -PAD).
"""
import os

HERE = os.path.dirname(os.path.abspath(__file__))
source = open(os.path.join(HERE, "build_creatures.py"), encoding="utf-8").read()
exec(compile(source.split("# ---------------------------------------------------------------- Hunde")[0], os.path.join(HERE, "build_creatures.py"), "exec"))

FUR, DEEP, CREAM = (0.80, 0.50, 0.29), (0.55, 0.31, 0.19), (0.98, 0.86, 0.68)
RED, ROPE, ROPE2 = (0.90, 0.20, 0.17), (0.93, 0.74, 0.40), (0.70, 0.46, 0.22)
THIGH, SHIN, ARM, HAND = 0.34, 0.37, 0.18, 0.19
HOUSING, PAD = 0.14, 0.05
RUBBER = (0.20, 0.20, 0.26)


def body():
    trunk = Model("kangBody")  # Ursprung im Becken, der Ruecken laeuft nach oben
    trunk.loft(
        [
            ((0, -0.15, -0.03), 0.10, 0.10, FUR),
            ((0, -0.08, -0.02), 0.185, 0.185, FUR),
            ((0, 0.04, 0.0), 0.205, 0.205, FUR),
            ((0, 0.18, 0.01), 0.180, 0.175, FUR),
            ((0, 0.32, 0.0), 0.145, 0.135, FUR),
            ((0, 0.45, 0.0), 0.140, 0.120, FUR),
            ((0, 0.55, 0.02), 0.085, 0.085, FUR),
            ((0, 0.66, 0.04), 0.062, 0.066, FUR),
        ],
        12,
    )
    # Heller Bauch, darauf der Beutel mit dickem Saum
    trunk.ball((0, 0.10, 0.085), (0.145, 0.20, 0.125), CREAM, 11, 8)
    trunk.ball((0, 0.36, 0.055), (0.095, 0.16, 0.085), CREAM, 9, 7)
    trunk.ball((0, 0.00, 0.115), (0.135, 0.115, 0.115), mix(CREAM, FUR, 0.28), 11, 7)
    trunk.tube([(-0.125, 0.085, 0.120), (-0.075, 0.070, 0.190), (0, 0.062, 0.222), (0.075, 0.070, 0.190), (0.125, 0.085, 0.120)], [0.012, 0.018, 0.020, 0.018, 0.012], DEEP, 7)
    # Rueckenstreif und Schulterblaetter
    trunk.tube([(0, 0.00, -0.200), (0, 0.18, -0.165), (0, 0.33, -0.135), (0, 0.46, -0.118), (0, 0.58, -0.070)], [0.018, 0.034, 0.034, 0.028, 0.012], DEEP, 7)
    for s in SIDES:
        trunk.ball((s * 0.125, 0.43, 0.01), (0.062, 0.085, 0.078), FUR, 8, 6)
        trunk.ball((s * 0.150, -0.02, -0.01), (0.105, 0.145, 0.150), FUR, 10, 7)
    # Sporttrikot-Band mit Nummernschild am Ruecken
    trunk.torus((0, 0.255, 0.005), (0, 1, 0), 0.158, 0.019, RED, 18, 5, 0.98)
    trunk.box((0, 0.262, -0.168), (0.115, 0.095, 0.024), WHITE, taper=0.95)
    trunk.box((0.0, 0.262, -0.183), (0.018, 0.062, 0.006), DARK)


def head():
    skull = Model("kangHead")
    skull.ball((0, 0.065, 0.02), (0.092, 0.098, 0.112), FUR, 11, 8)
    skull.loft([((0, 0.055, 0.06), 0.080, 0.078, FUR), ((0, 0.040, 0.15), 0.060, 0.058, FUR), ((0, 0.022, 0.235), 0.047, 0.043, mix(FUR, CREAM, 0.45)), ((0, 0.014, 0.285), 0.036, 0.033, CREAM)], 10)
    skull.ball((0, 0.012, 0.225), (0.050, 0.030, 0.072), CREAM, 9, 6)
    skull.ball((0, 0.034, 0.300), (0.030, 0.023, 0.021), DARK, 8, 5)
    skull.tube([(-0.036, -0.008, 0.265), (0, -0.016, 0.300), (0.036, -0.008, 0.265)], [0.003, 0.005, 0.003], DARK, 5)
    skull.pair((0.058, 0.022, 0.120), (0.034, 0.038, 0.050), mix(FUR, CREAM, 0.5))
    for s in SIDES:
        skull.eye((s * 0.066, 0.083, 0.098), 0.031, (0.50, 0.26, 0.10), (0.75, 0.05, 1))
        # Wache Brauen
        skull.tube([(s * 0.036, 0.120, 0.120), (s * 0.068, 0.132, 0.100), (s * 0.094, 0.118, 0.062)], [0.007, 0.011, 0.006], DEEP, 5)
        for k in range(3):
            skull.tube([(s * 0.034, 0.012 - 0.010 * k, 0.262), (s * 0.105, 0.018 - 0.022 * k, 0.262)], [0.0022, 0.0008], DARK, 4)
    # Rotes Stirnband mit Knoten
    skull.torus((0, 0.118, 0.010), (0, 1, 0.42), 0.094, 0.017, RED, 18, 5)
    skull.ball((0, 0.082, -0.100), (0.026, 0.022, 0.022), RED, 7, 5)
    for s in SIDES:
        skull.tube([(s * 0.008, 0.080, -0.110), (s * 0.034, 0.045, -0.150), (s * 0.030, 0.000, -0.170)], [0.014, 0.018, 0.010], RED, 5)

    ear = Model("kangEar")  # rechtes Ohr, die Muschel zeigt nach vorne
    ear.loft([((0, -0.01, 0), 0.022, 0.020, FUR), ((0.012, 0.06, -0.004), 0.044, 0.022, FUR), ((0.022, 0.135, -0.010), 0.046, 0.020, FUR), ((0.028, 0.205, -0.014), 0.026, 0.014, FUR), ((0.030, 0.245, -0.016), 0.004, 0.004, DEEP)], 9)
    ear.loft([((0.004, 0.02, 0.014), 0.010, 0.008, (0.96, 0.66, 0.58)), ((0.014, 0.07, 0.014), 0.028, 0.010, (0.96, 0.66, 0.58)), ((0.022, 0.135, 0.006), 0.028, 0.008, (0.96, 0.66, 0.58)), ((0.028, 0.195, -0.004), 0.008, 0.005, (0.96, 0.66, 0.58))], 7)


def limbs():
    thigh = Model("kangThigh")
    thigh.loft([((0, 0.08, 0), 0.07, 0.09, FUR), ((0, 0.0, 0.01), 0.108, 0.150, FUR), ((0, -0.14, 0.01), 0.092, 0.120, FUR), ((0, -0.27, 0.0), 0.060, 0.068, FUR), ((0, -THIGH, 0), 0.048, 0.050, FUR)], 10)
    shin = Model("kangShin")
    shin.loft([((0, 0.04, 0), 0.044, 0.048, FUR), ((0, -0.05, -0.012), 0.054, 0.062, FUR), ((0, -0.18, -0.008), 0.038, 0.040, FUR), ((0, -SHIN + 0.04, 0), 0.029, 0.031, DEEP), ((0, -SHIN, 0), 0.032, 0.034, DEEP)], 9)
    shin.torus((0, -0.255, -0.002), (0, 1, 0), 0.037, 0.013, RED, 12, 5)
    arm = Model("kangArm")
    arm.loft([((0, 0.04, 0), 0.040, 0.044, FUR), ((0, -0.03, 0), 0.048, 0.050, FUR), ((0, -ARM, 0), 0.030, 0.032, FUR)], 8)
    hand = Model("kangHand")
    hand.loft([((0, 0.02, 0), 0.031, 0.033, FUR), ((0, -0.09, 0), 0.028, 0.029, FUR), ((0, -0.145, 0), 0.024, 0.026, DEEP)], 8)
    hand.torus((0, -0.115, 0), (0, 1, 0), 0.032, 0.015, WHITE, 12, 5)
    hand.ball((0, -HAND, 0.006), (0.036, 0.040, 0.036), DEEP, 8, 6)
    for x in (-0.024, -0.008, 0.008, 0.024):
        hand.tube([(x, -HAND - 0.020, 0.022), (x, -HAND - 0.038, 0.020), (x, -HAND - 0.030, -0.006)], [0.010, 0.010, 0.006], mix(DEEP, DARK, 0.3), 5)

    tail = Model("kangTail")  # Wurzel, zeigt nach hinten
    tail.loft([((0, 0.02, 0.09), 0.10, 0.10, FUR), ((0, 0.0, 0.0), 0.115, 0.110, FUR), ((0, 0.0, -0.16), 0.086, 0.082, FUR), ((0, 0.0, -0.36), 0.062, 0.060, FUR)], 10)
    tip = Model("kangTip")
    tip.loft([((0, 0, 0.03), 0.060, 0.058, FUR), ((0, 0, -0.10), 0.053, 0.050, FUR), ((0, 0.006, -0.28), 0.038, 0.036, DEEP), ((0, 0.022, -0.44), 0.018, 0.018, DEEP), ((0, 0.030, -0.48), 0.003, 0.003, DEEP)], 9)


def metal(name):
    """Bauteil ohne Fell: kang steht in PELT, Metall und Gummi brauchen die glatten Grundformen."""
    part = Model(name, 0.03)
    part.pelt = None
    return part


def pogo():
    foot = metal("kangFoot")  # Ursprung im Knoechel, haengt senkrecht nach unten
    # Gepolsterte Manschette um das Schienbein
    foot.loft([((0, 0.050, 0), 0.044, 0.046, DEEP), ((0, 0.040, 0), 0.054, 0.056, DEEP), ((0, -0.022, 0), 0.054, 0.056, DEEP), ((0, -0.034, 0), 0.044, 0.046, DEEP)], 12)
    foot.torus((0, 0.010, 0), (0, 1, 0), 0.054, 0.010, RED, 14, 5)
    foot.box((0, 0.010, 0.066), (0.030, 0.030, 0.014), BRASS)
    # Federgehaeuse, der untere Kragen schliesst genau bei -HOUSING ab
    foot.loft([((0, -0.030, 0), 0.036, 0.036, STEEL), ((0, -0.046, 0), 0.047, 0.047, RED), ((0, -0.118, 0), 0.047, 0.047, RED), ((0, -0.122, 0), 0.055, 0.055, BRASS), ((0, -HOUSING, 0), 0.055, 0.055, BRASS)], 12)
    foot.torus((0, -0.060, 0), (0, 1, 0), 0.047, 0.006, BRASS, 14, 4)
    foot.ball((0, -0.092, 0.046), (0.013, 0.013, 0.009), GLOW, 7, 4)
    for s in SIDES:  # Trittbuegel mit Gummiauflage, hoechstens 0.105 breit, damit sich beide Fuesse nicht beruehren
        for z in (-0.026, 0.026):
            foot.tube([(s * 0.036, -0.104, z), (s * 0.070, -0.100, z), (s * 0.098, -0.086, z)], 0.0075, STEEL, 6)
        foot.box((s * 0.077, -0.082, 0), (0.054, 0.016, 0.092), RUBBER, taper=0.92)
        foot.box((s * 0.101, -0.076, 0), (0.008, 0.032, 0.092), BRASS)

    spring = metal("kangSpring")  # Ursprung an der Federbasis, reicht von 0 bis -1
    turns, steps, big, wire, tall = 5, 12, 0.037, 0.008, 0.050  # tall gleicht die Stauchung auf rund ein Zehntel aus
    rings = []
    for k in range(turns * steps + 1):
        a, y = 2 * PI * k / steps, -tall - (1 - 2 * tall) * k / (turns * steps)
        out = Vector((math.cos(a), 0, math.sin(a)))
        rings.append([out * (big + wire * u) + Vector((0, y + tall * v, 0)) for u, v in ((1, 0), (0, 1), (-1, 0), (0, -1))])
    for k in range(turns * steps):
        for i in range(4):
            j = (i + 1) % 4
            spring.face([rings[k][i], rings[k][j], rings[k + 1][j], rings[k + 1][i]], CHROME)
    spring.face(rings[0][::-1], CHROME)
    spring.face(rings[-1], CHROME)
    spring.loft([((0, 0, 0), 0.016, 0.016, COPPER), ((0, -1, 0), 0.016, 0.016, COPPER)], 8)

    pad = metal("kangPad")  # Ursprung oben an der Feder
    pad.loft([((0, 0, 0), 0.048, 0.048, BRASS), ((0, -0.012, 0), 0.048, 0.048, BRASS), ((0, -0.014, 0), 0.052, 0.052, RUBBER), ((0, -0.030, 0), 0.060, 0.060, RUBBER), ((0, -0.044, 0), 0.060, 0.060, RUBBER), ((0, -PAD, 0), 0.054, 0.054, RUBBER)], 12)


def rope():
    """Springseil als Bogen von Hand zu Hand. Ursprung zwischen den Griffen, der Bogen haengt nach unten."""
    cord = Model("kangRope", 0)
    half, deep, steps = 0.36, 1.0, 34
    at = lambda t: Vector((-half * math.cos(PI * t) * (1 + 0.42 * math.sin(PI * t)), -deep * math.sin(PI * t) ** 0.82, 0))
    line = [at(k / steps) for k in range(steps + 1)]
    for k in range(steps):  # zwei Farben im Wechsel wie ein gedrehtes Seil
        cord.tube([line[k], line[k + 1]], 0.0145, ROPE if k % 2 else ROPE2, 6)
        cord.torus(line[k], line[min(k + 1, steps)] - line[max(k - 1, 0)], 0.0125, 0.0065, ROPE2 if k % 2 else ROPE, 7, 4)
    for s in SIDES:  # Holzgriffe
        cord.loft([((s * (half - 0.07), 0, 0), 0.014, 0.014, RED), ((s * (half - 0.05), 0, 0), 0.021, 0.021, RED), ((s * (half + 0.03), 0, 0), 0.017, 0.017, COPPER), ((s * (half + 0.05), 0, 0), 0.021, 0.021, BRASS)], 9)


body()
head()
limbs()
pogo()
rope()
lumen.save(os.path.join(HERE, "..", "Unity", "Assets", "Resources", "KangarooModels.bytes"), [m.build() for m in models])
