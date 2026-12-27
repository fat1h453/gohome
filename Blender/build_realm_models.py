"""Baut den Erddrachen und das Ritter-Universum mit seiner Holzburg: Unity/Assets/Resources/RealmModels.bytes.

blender --background --factory-startup --python-exit-code 3 --python Blender/build_realm_models.py
Optional hinter "--": anderer Zielpfad.

Modellklasse und Farben kommen aus dem Kopf von build_creatures.py: x = rechts, y = oben, z = vorne, 1 Einheit = 1 Meter,
der Ursprung jedes Modells ist sein Drehpunkt.
  drake*      Creatures/Fernlicht.Dragon.cs
  liz*, buf*, nob*, king*, queen*    Creatures/Fernlicht.Knights.cs. Alle gehen auf zwei Beinen und teilen ein Skelett:
              Becken im Ursprung des Rumpfs, Hals bei (0, .62, 0), Schultern bei (+-.27, .50, 0), Hueften bei
              (+-.13, -.04, 0), Oberarm .28, Unterarm .27, Oberschenkel .42, Unterschenkel .42 bis zur Sohle.
  wood*, realm*    World/Fernlicht.KnightRealm.cs. Ursprung auf dem Boden.
"""
import os

with open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "build_creatures.py"), encoding="utf-8") as toolbox:
    exec(compile(toolbox.read().split("# ---------------------------------------------------------------- Hunde")[0], "build_creatures.py", "exec"))

TAU = 2 * PI
SIDES = (-1, 1)
PLATE, GOLD, CREAM = (0.72, 0.78, 0.86), (0.98, 0.76, 0.26), (0.97, 0.93, 0.84)
UP = Vector((0, 1, 0))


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


# ---------------------------------------------------------------- Erddrache in Ritterruestung
def dragon():
    hide, moss, belly, stone = (0.26, 0.56, 0.26), (0.44, 0.72, 0.26), (0.80, 0.74, 0.46), (0.46, 0.42, 0.36)
    horn = (0.90, 0.84, 0.68)
    scales = lambda i, k, h, c: moss if (i * 3 + k * 5) % 7 == 0 and h > 0 else c

    body = Model("drakeBody")  # Ursprung in der Brustmitte, 4.6 m lang
    body.loft([((0, 0.0, 1.75), 0.50, 0.55, hide), ((0, 0.0, 1.25), 0.82, 0.86, hide), ((0, 0.0, 0.5), 1.02, 1.02, hide), ((0, -0.02, -0.4), 0.95, 0.94, hide), ((0, 0.02, -1.3), 0.74, 0.72, hide), ((0, 0.06, -2.1), 0.46, 0.46, hide)], 14, belly, -0.45, True, scales)
    # Panzer: Brustplatte, Ruecken aus vier Schienen, goldene Saeume, Wappen
    for z, r, long in ((1.05, 0.97, 0.55), (0.42, 1.11, 0.55), (-0.22, 1.08, 0.55), (-0.86, 0.95, 0.55)):
        for k in range(9):
            a0, a1 = -1.45 + 2.9 * k / 9, -1.45 + 2.9 * (k + 1) / 9
            p = lambda a, zz, rr: Vector((math.sin(a) * rr, math.cos(a) * rr, zz))
            body.face([p(a0, z + long / 2, r * 0.97), p(a1, z + long / 2, r * 0.97), p(a1, z - long / 2, r * 1.05), p(a0, z - long / 2, r * 1.05)], PLATE)
            body.face([p(a0, z - long / 2, r * 1.055), p(a1, z - long / 2, r * 1.055), p(a1, z - long / 2 - 0.06, r * 1.03), p(a0, z - long / 2 - 0.06, r * 1.03)], GOLD)
    body.ball((0, -0.18, 1.55), (0.62, 0.62, 0.38), lambda d: GOLD if abs(d.x) < 0.10 else PLATE, 14, 9)
    body.ball((0, -0.12, 1.93), (0.17, 0.17, 0.06), GLOW, 10, 6)
    for k in range(7):  # Felszacken und Moos auf dem Ruecken
        z = 1.1 - 0.5 * k
        body.spike((0, 0.92 - max(0, k - 3) * 0.13, z), (0, 1.60 - max(0, k - 3) * 0.17, z - 0.32), 0.21, stone, moss, 5, 0.55)
    for s in SIDES:
        lathe(body, (s * 0.86, 0.42, 0.75), (s, 0.5, 0.1), [(-0.05, 0.42, PLATE), (0.10, 0.40, PLATE), (0.20, 0.27, GOLD), (0.25, 0.0, GOLD)], 12)

    neck = Model("drakeNeck")  # ein Glied nach +z, .62 lang
    neck.loft([((0, 0, 0), 0.44, 0.46, hide), ((0, 0, 0.32), 0.43, 0.45, hide), ((0, 0, 0.66), 0.40, 0.42, hide)], 11, belly, -0.4, True, scales)
    for k in range(6):
        a0, a1 = -1.25 + 2.5 * k / 6, -1.25 + 2.5 * (k + 1) / 6
        neck.face([Vector((math.sin(a) * r, math.cos(a) * r, z)) for a, r, z in ((a0, 0.46, 0.52), (a1, 0.46, 0.52), (a1, 0.53, 0.06), (a0, 0.53, 0.06))], PLATE)
        neck.face([Vector((math.sin(a) * r, math.cos(a) * r, z)) for a, r, z in ((a0, 0.535, 0.065), (a1, 0.535, 0.065), (a1, 0.52, 0.015), (a0, 0.52, 0.015))], GOLD)
    neck.spike((0, 0.42, 0.3), (0, 0.78, 0.10), 0.13, stone, moss, 5, 0.5)

    head = Model("drakeHead")  # Ursprung am Nacken, Schnauze nach +z
    head.loft([((0, 0.02, -0.10), 0.36, 0.36, hide), ((0, 0.10, 0.25), 0.50, 0.42, hide), ((0, 0.08, 0.65), 0.44, 0.34, hide), ((0, 0.04, 1.10), 0.32, 0.22, hide), ((0, 0.04, 1.45), 0.27, 0.19, hide), ((0, 0.02, 1.62), 0.16, 0.12, moss)], 12, None, 0, True, scales)
    # Helm mit Stirnplatte, Federbusch und Goldrand
    head.loft([((0, 0.20, -0.05), 0.45, 0.32, PLATE), ((0, 0.27, 0.25), 0.55, 0.35, PLATE), ((0, 0.25, 0.60), 0.46, 0.27, PLATE), ((0, 0.22, 1.02), 0.20, 0.12, PLATE), ((0, 0.18, 1.25), 0.05, 0.04, GOLD)], 12)
    head.tube([(0, 0.55, -0.10), (0, 0.64, 0.25), (0, 0.55, 0.62), (0, 0.36, 1.05)], 0.035, GOLD, 6)
    for k in range(9):
        z = 0.42 - 0.10 * k
        head.spike((0, 0.60 - 0.01 * k, z), (0.03 * (-1) ** k, 1.12 + 0.10 * math.sin(k * 0.45), z - 0.42), 0.085, (0.86, 0.16, 0.20), (1.0, 0.44, 0.24), 5, 0.5)
    for s in SIDES:
        head.loft([((s * 0.34, 0.36, 0.0), 0.12, 0.12, horn), ((s * 0.52, 0.56, -0.35), 0.095, 0.095, horn), ((s * 0.56, 0.86, -0.62), 0.055, 0.055, horn), ((s * 0.50, 1.10, -0.70), 0.008, 0.008, horn)], 8)
        head.torus((s * 0.41, 0.44, -0.14), (s * 0.4, 0.45, -0.8), 0.115, 0.026, GOLD, 10, 4)
        head.ball((s * 0.37, 0.18, 0.66), (0.085, 0.085, 0.10), HOT, 10, 7)
        head.ball((s * 0.415, 0.18, 0.70), (0.028, 0.065, 0.045), DARK, 6, 5)
        head.lids((s * 0.37, 0.18, 0.66), 0.088, (s * 0.75, 0.05, 0.66), hide, False)
        head.loft([((s * 0.20, 0.24, 1.10), 0.05, 0.04, hide), ((s * 0.14, 0.235, 1.35), 0.055, 0.045, hide), ((s * 0.10, 0.200, 1.52), 0.060, 0.045, moss)], 7)  # Nüstern
        head.tube([(s * 0.43, -0.10, 0.55), (s * 0.33, -0.085, 0.98), (s * 0.275, -0.06, 1.35), (s * 0.12, -0.02, 1.60)], [0.030, 0.042, 0.040, 0.026], moss, 7)  # Lefzen
        head.ball((s * 0.40, -0.02, 0.40), (0.12, 0.17, 0.22), hide, 9, 7)
        head.loft([((s * 0.30, 0.31, 0.82), 0.045, 0.045, PLATE), ((s * 0.42, 0.30, 0.66), 0.055, 0.050, GOLD), ((s * 0.46, 0.33, 0.42), 0.035, 0.035, PLATE)], 6)
        head.ball((s * 0.11, 0.17, 1.55), (0.045, 0.035, 0.05), DARK, 7, 5)
        for k in range(5):
            head.spike((s * (0.28 - 0.025 * k), -0.05, 0.75 + 0.17 * k), (s * (0.28 - 0.025 * k), -0.22, 0.78 + 0.17 * k), 0.045, CREAM, WHITE, 5)
        head.spike((s * 0.36, -0.05, 0.05), (s * 0.70, -0.12, -0.38), 0.14, moss, hide, 5, 0.35)
    jaw = Model("drakeJaw")  # Ursprung am Kiefergelenk (0, -.10, .35)
    jaw.loft([((0, 0.0, -0.05), 0.33, 0.14, hide), ((0, -0.05, 0.35), 0.31, 0.13, hide), ((0, -0.05, 0.80), 0.23, 0.10, hide), ((0, -0.02, 1.16), 0.12, 0.06, moss)], 10, belly, -0.2)
    jaw.ball((0, 0.06, 0.55), (0.15, 0.04, 0.42), (0.90, 0.34, 0.36), 8, 5)
    for s in SIDES:
        for k in range(4):
            jaw.spike((s * (0.25 - 0.03 * k), 0.03, 0.35 + 0.20 * k), (s * (0.25 - 0.03 * k), 0.17, 0.37 + 0.20 * k), 0.038, CREAM, WHITE, 5)

    skin_in, skin_out = (0.62, 0.78, 0.34), (0.36, 0.62, 0.28)
    wing = Model("drakeWing")  # innerer Fluegel nach +x, 3 m, Vorderkante +z
    wing.loft([((0, 0, 0), 0.24, 0.24, hide), ((1.4, 0.10, 0.22), 0.17, 0.17, hide), ((3.0, 0.0, 0.25), 0.14, 0.14, moss)], 9)
    lathe(wing, (0.55, 0.05, 0.08), (1, 0.07, 0.15), [(-0.30, 0.25, GOLD), (-0.26, 0.28, PLATE), (0.30, 0.23, PLATE), (0.36, 0.20, GOLD)], 10)
    rear = [(-0.1, -0.05, -1.75), (0.9, -0.05, -2.15), (1.9, -0.05, -2.35), (3.0, 0, -2.6)]
    front = [(0, 0, 0), (1.0, 0.05, 0.15), (2.0, 0.07, 0.24), (3.0, 0, 0.25)]
    for k in range(3):
        for j in range(3):
            q = lambda i, t: Vector(front[i]).lerp(Vector(rear[i]), t) - UP * (0.16 * math.sin(PI * t))
            double(wing, [q(k, j / 3), q(k + 1, j / 3), q(k + 1, (j + 1) / 3), q(k, (j + 1) / 3)], skin_in if (k + j) % 2 else skin_out)
    outer = Model("drakeWingOut")  # aeusserer Fluegel, setzt bei (3, 0, .25) an, 4 m
    tips = [(4.2, 0.0, -0.9), (3.6, 0, -2.3), (2.2, 0, -3.1), (0.8, 0, -3.1), (0.0, 0, -2.85)]
    for k, tip in enumerate(tips[:-1]):
        outer.loft([((0, 0, 0), 0.12, 0.12, moss), (Vector(tip) * 0.5 + Vector((0.3 - 0.12 * k, 0.12, 0.35 - 0.08 * k)), 0.075, 0.075, hide), (tip, 0.015, 0.015, horn)], 6)
    for k in range(4):
        a, b = Vector(tips[k]), Vector(tips[k + 1])
        bend = (a + b) / 2 * 0.90
        half_a, half_b = a * 0.5 + Vector((0.3 - 0.12 * k, 0.06, 0.35 - 0.08 * k)), b * 0.5 + Vector((0.18 - 0.12 * k if k < 3 else 0, 0.06 if k < 3 else 0, 0.27 - 0.08 * k if k < 3 else 0))
        double(outer, [(0, 0, 0), half_a, half_b], skin_in if k % 2 else skin_out)
        double(outer, [half_a, a, bend], skin_out)
        double(outer, [half_a, bend, half_b], skin_out if k % 2 else skin_in)
        double(outer, [half_b, bend, b], skin_out)
    outer.spike((0, 0.08, 0.05), (0.10, 0.12, 0.55), 0.08, horn, WHITE, 6)
    tail = Model("drakeTail")  # ein Glied nach -z, .75 lang
    tail.loft([((0, 0, 0.05), 0.40, 0.40, hide), ((0, 0, -0.40), 0.36, 0.36, hide), ((0, 0, -0.80), 0.31, 0.31, hide)], 10, belly, -0.45, True, scales)
    tail.spike((0, 0.34, -0.32), (0, 0.72, -0.62), 0.14, stone, moss, 5, 0.5)
    tip = Model("drakeTailTip")  # Keule aus Stein mit Goldring
    tip.loft([((0, 0, 0.05), 0.40, 0.40, hide), ((0, 0, -0.8), 0.18, 0.18, hide), ((0, 0, -1.2), 0.16, 0.16, hide)], 9)
    tip.ball((0, 0, -1.45), (0.36, 0.34, 0.42), stone, 9, 6)
    for k in range(8):
        a = TAU * k / 8
        d = Vector((math.cos(a), math.sin(a), 0))
        tip.spike(d * 0.28 + Vector((0, 0, -1.45)), d * 0.66 + Vector((0, 0, -1.55)), 0.12, stone, moss if k % 2 else PLATE, 5)
    tip.torus((0, 0, -1.10), (0, 0, 1), 0.20, 0.05, GOLD, 12, 5)
    leg = Model("drakeLeg")  # Oberschenkel nach -y, .95 lang
    leg.loft([((0, 0.15, 0), 0.34, 0.44, hide), ((0, -0.25, 0.02), 0.33, 0.40, hide), ((0, -0.70, 0), 0.22, 0.25, hide), ((0, -0.98, 0), 0.20, 0.21, hide)], 10, None, 0, True, scales)
    lathe(leg, (0, -0.95, 0.10), (0, 0, 1), [(0, 0.24, PLATE), (0.12, 0.20, PLATE), (0.18, 0.0, GOLD)], 10)
    shin = Model("drakeShin")  # Unterschenkel nach -y, .80 bis zum Fussgelenk
    shin.loft([((0, 0.05, 0), 0.21, 0.21, hide), ((0, -0.45, -0.02), 0.17, 0.17, hide), ((0, -0.82, 0), 0.15, 0.15, hide)], 9)
    shin.loft([((0, -0.04, 0.02), 0.25, 0.25, GOLD), ((0, -0.10, 0.02), 0.25, 0.25, PLATE), ((0, -0.62, 0.02), 0.20, 0.20, PLATE), ((0, -0.67, 0.02), 0.21, 0.21, GOLD)], 9, caps=False)
    toe = Model("drakeToe")  # eine Kralle, zwei Glieder nach +z, .62 lang. Vier davon greifen die Figur
    toe.loft([((0, 0.02, -0.05), 0.11, 0.10, hide), ((0, 0.05, 0.16), 0.095, 0.095, hide), ((0, 0.0, 0.34), 0.085, 0.08, moss)], 8)
    toe.loft([((0, 0.0, 0.32), 0.075, 0.075, horn), ((0, -0.05, 0.50), 0.055, 0.055, horn), ((0, -0.16, 0.64), 0.006, 0.006, WHITE)], 7)


# ---------------------------------------------------------------- Ritter und Hofstaat auf zwei Beinen
def limbs(name, skin, cloth, trim, boot, plate=None, wide=1.0, paw=None):
    """Arme und Beine eines Zweibeiners, gleich lang fuer alle, damit ein Skelett genuegt."""
    paw = paw or skin
    arm = Model(name + "Arm")  # Oberarm, .28
    arm.loft([((0, 0.05, 0), 0.075 * wide, 0.080 * wide, cloth), ((0, -0.10, 0), 0.085 * wide, 0.088 * wide, cloth), ((0, -0.29, 0), 0.060 * wide, 0.062 * wide, cloth)], 9)
    if plate:
        arm.ball((0.015, 0.02, 0), (0.125 * wide, 0.105 * wide, 0.125 * wide), lambda d: trim if d.y < -0.55 else plate, 11, 7)
    fore = Model(name + "Fore")  # Unterarm, .27, dann die Hand
    fore.loft([((0, 0.02, 0), 0.058 * wide, 0.060 * wide, plate or cloth), ((0, -0.14, 0), 0.066 * wide, 0.068 * wide, plate or cloth), ((0, -0.20, 0), 0.078 * wide, 0.080 * wide, trim), ((0, -0.23, 0), 0.050 * wide, 0.050 * wide, trim)], 9)
    fore.ball((0, -0.28, 0.01), (0.050 * wide, 0.062 * wide, 0.055 * wide), paw, 9, 6)
    for k in range(3):
        fore.ball(((k - 1) * 0.030 * wide, -0.335, 0.025), (0.018 * wide, 0.030, 0.022), paw, 6, 4)
    thigh = Model(name + "Thigh")  # .42
    thigh.loft([((0, 0.06, 0), 0.105 * wide, 0.115 * wide, cloth), ((0, -0.14, 0), 0.100 * wide, 0.108 * wide, cloth), ((0, -0.42, 0), 0.070 * wide, 0.074 * wide, cloth)], 10)
    if plate:
        thigh.ball((0, -0.42, 0.045), (0.082 * wide, 0.085, 0.060), plate, 9, 6)
        thigh.loft([((0, -0.06, 0.012), 0.112 * wide, 0.118 * wide, trim), ((0, -0.09, 0.012), 0.112 * wide, 0.118 * wide, plate), ((0, -0.32, 0.010), 0.088 * wide, 0.092 * wide, plate)], 10, caps=False)
    shin = Model(name + "Shin")  # .42 bis zur Sohle
    shin.loft([((0, 0.03, 0), 0.068 * wide, 0.070 * wide, plate or cloth), ((0, -0.10, 0), 0.074 * wide, 0.078 * wide, plate or cloth), ((0, -0.13, 0), 0.090 * wide, 0.094 * wide, trim), ((0, -0.17, 0), 0.076 * wide, 0.078 * wide, boot), ((0, -0.35, 0), 0.066 * wide, 0.072 * wide, boot)], 10)
    shin.loft([((0, -0.375, -0.075), 0.055 * wide, 0.045, boot), ((0, -0.365, 0.02), 0.074 * wide, 0.055, boot), ((0, -0.380, 0.13), 0.068 * wide, 0.040, boot), ((0, -0.390, 0.20), 0.035 * wide, 0.024, trim)], 9)


def torso(name, cloth, trim, wide=1.0, belly=1.0):
    body = Model(name)
    body.loft([((0, -0.12, 0), 0.185 * wide, 0.150 * wide * belly, cloth), ((0, 0.04, 0.005), 0.180 * wide, 0.140 * wide * belly, cloth), ((0, 0.26, 0.015), 0.215 * wide, 0.155 * wide * belly, cloth), ((0, 0.45, 0.005), 0.245 * wide, 0.150 * wide, cloth), ((0, 0.56, -0.005), 0.150 * wide, 0.110 * wide, cloth), ((0, 0.62, 0), 0.085 * wide, 0.085 * wide, trim)], 13)
    return body


def lizard_knight():
    green, light, dark = (0.24, 0.66, 0.36), (0.80, 0.90, 0.50), (0.12, 0.40, 0.28)
    limbs("liz", green, dark, GOLD, (0.40, 0.46, 0.56), PLATE, 0.92)
    body = torso("lizBody", PLATE, GOLD, 0.95)
    body.torus((0, 0.02, 0), (0, 1, 0), 0.180, 0.026, (0.44, 0.24, 0.14), 16, 5)
    for k in range(10):  # Kettenschurz
        a = TAU * k / 10
        d = Vector((math.sin(a), 0, math.cos(a)))
        body.spike(d * 0.17 + UP * 0.0, d * 0.235 - UP * 0.30, 0.080, (0.20, 0.44, 0.82) if k % 2 else GOLD, None, 4, 0.35)
    body.face([(-0.075, 0.42, 0.172), (0.075, 0.42, 0.172), (0.065, 0.26, 0.180), (0, 0.19, 0.176), (-0.065, 0.26, 0.180)], (0.20, 0.44, 0.82))
    body.ball((0, 0.32, 0.178), (0.034, 0.045, 0.012), GOLD, 8, 5)
    head = Model("lizHead")
    head.loft([((0, 0.0, -0.01), 0.080, 0.080, green), ((0, 0.13, -0.02), 0.105, 0.110, green), ((0, 0.205, 0.05), 0.120, 0.100, green), ((0, 0.185, 0.18), 0.090, 0.065, green), ((0, 0.170, 0.29), 0.055, 0.040, green), ((0, 0.165, 0.33), 0.025, 0.020, dark)], 11, light, -0.4)
    # Schaller mit Kamm, die Schnauze bleibt frei
    head.ball((0, 0.225, -0.01), (0.138, 0.120, 0.150), lambda d: GOLD if d.y < -0.25 else PLATE, 13, 8)
    for k in range(7):
        a = 0.2 + k * 0.36
        c = Vector((0, 0.225 + 0.115 * math.sin(a), -0.01 + 0.145 * math.cos(a)))
        head.spike(c, c + Vector((0, 0.15 * math.sin(a) + 0.07, 0.10 * math.cos(a) - 0.09)), 0.042, (0.92, 0.22, 0.30), (1.0, 0.62, 0.24), 5, 0.4)
    for s in SIDES:
        head.ball((s * 0.092, 0.205, 0.115), (0.030, 0.034, 0.030), HOT, 9, 6)
        head.ball((s * 0.110, 0.205, 0.128), (0.010, 0.026, 0.014), DARK, 6, 4)
        head.lids((s * 0.092, 0.205, 0.115), 0.030, (s * 0.8, 0.0, 0.6), green, False)
        head.tube([(s * 0.092, 0.150, 0.14), (s * 0.070, 0.142, 0.23), (s * 0.034, 0.145, 0.325)], [0.004, 0.006, 0.004], DARK, 5)
        head.tube([(s * 0.094, 0.165, 0.14), (s * 0.072, 0.157, 0.23), (s * 0.034, 0.160, 0.325)], [0.008, 0.011, 0.007], mix(green, light, 0.5), 6)
        head.ball((s * 0.020, 0.192, 0.315), (0.012, 0.010, 0.014), green, 6, 4)
        head.ball((s * 0.022, 0.194, 0.326), (0.005, 0.005, 0.005), DARK, 5, 4)
        head.tube([(s * 0.060, 0.245, 0.16), (s * 0.042, 0.226, 0.24), (s * 0.022, 0.200, 0.30)], [0.012, 0.011, 0.007], mix(green, light, 0.25), 6)
        for k in range(3):
            head.spike((s * 0.085, 0.10 - 0.015 * k, -0.03 - 0.02 * k), (s * (0.24 - 0.03 * k), 0.12 - 0.07 * k, -0.12), 0.040, light, (0.96, 0.50, 0.30), 4, 0.35)
    tail = Model("lizTail")  # ein Glied nach -z, .2 lang
    tail.loft([((0, 0, 0.02), 0.085, 0.085, green), ((0, 0, -0.10), 0.078, 0.078, dark), ((0, 0, -0.215), 0.068, 0.068, green)], 9, light, -0.4)
    hilt = Model("lizHilt")  # Schwertgriff, Ursprung in der Hand, Klinge nach +y
    hilt.tube([(0, -0.10, 0), (0, 0.06, 0)], 0.017, (0.44, 0.24, 0.14), 7)
    hilt.ball((0, -0.12, 0), 0.028, GOLD, 8, 5)
    hilt.loft([((-0.125, 0.085, 0), 0.012, 0.016, GOLD), ((0, 0.065, 0), 0.024, 0.026, GOLD), ((0.125, 0.085, 0), 0.012, 0.016, GOLD)], 6)
    blade = Model("lizBlade", 0.0)  # weisse Klinge, die Farbe legt das Spiel darueber
    edge = [(0.032, 0.07), (0.036, 0.40), (0.026, 0.72), (0.0, 0.88)]
    for (x0, y0), (x1, y1) in zip(edge, edge[1:]):
        for s in SIDES:
            for f in SIDES:
                blade.face([(0, y0, f * 0.011), (s * x0, y0, 0), (s * x1, y1, 0), (0, y1, f * 0.011 if y1 < 0.8 else 0)], WHITE)


def buffalo_knight():
    fur, dark, horn = (0.42, 0.26, 0.17), (0.24, 0.15, 0.12), (0.93, 0.88, 0.74)
    leather = (0.52, 0.30, 0.16)
    limbs("buf", dark, (0.30, 0.34, 0.44), GOLD, leather, PLATE, 1.45)
    body = torso("bufBody", (0.66, 0.20, 0.18), GOLD, 1.42, 1.1)
    body.ball((0, 0.50, -0.06), (0.37, 0.21, 0.24), fur, 13, 8)  # Nackenbuckel
    for k in range(13):
        a = TAU * k / 13
        d = Vector((math.sin(a), 0, math.cos(a)))
        body.spike(Vector((0, 0.44, -0.03)) + Vector((d.x * 0.33, 0, d.z * 0.20)), Vector((0, 0.24, -0.03)) + Vector((d.x * 0.40, 0, d.z * 0.27)), 0.090, fur if k % 2 else dark, None, 4, 0.5)
    body.ball((0, 0.22, 0.13), (0.235, 0.215, 0.125), PLATE, 12, 8)
    body.spike((0, 0.22, 0.24), (0, 0.22, 0.31), 0.06, GOLD, GOLD, 5)
    for tilt, y in ((0.10, 0.0), (-0.10, -0.03)):  # zwei gekreuzte Revolvergurte mit Patronen
        body.torus((0, y, 0), (tilt * 1.6, 1, 0), 0.272, 0.030, leather, 18, 5, 0.82)
    for k in range(9):
        a = -1.1 + 2.2 * k / 8
        body.spike((0.275 * math.sin(a), 0.02, 0.232 * math.cos(a)), (0.275 * math.sin(a), 0.075, 0.232 * math.cos(a)), 0.013, BRASS, BRASS, 5)
    body.box((0, -0.01, 0.245), (0.11, 0.08, 0.03), GOLD)
    for s in SIDES:  # Holster am Oberschenkel
        body.loft([((s * 0.285, -0.05, 0.02), 0.045, 0.075, leather), ((s * 0.300, -0.20, 0.0), 0.040, 0.065, leather), ((s * 0.305, -0.32, -0.01), 0.026, 0.035, dark)], 8)
    head = Model("bufHead")
    head.ball((0, 0.13, 0.03), (0.175, 0.185, 0.175), fur, 13, 9)
    head.loft([((0, 0.10, 0.12), 0.140, 0.130, fur), ((0, 0.06, 0.23), 0.110, 0.095, dark), ((0, 0.04, 0.295), 0.090, 0.070, dark)], 11)
    head.torus((0, 0.0, 0.31), (0, 0.4, 1), 0.040, 0.009, GOLD, 12, 5)
    for s in SIDES:
        head.loft([((s * 0.13, 0.20, 0.0), 0.062, 0.062, horn), ((s * 0.29, 0.20, 0.0), 0.052, 0.052, horn), ((s * 0.37, 0.31, 0.03), 0.034, 0.034, horn), ((s * 0.33, 0.43, 0.06), 0.005, 0.005, DARK)], 9)
        head.torus((s * 0.20, 0.20, 0.0), (1, 0, 0), 0.062, 0.013, GOLD, 10, 4)
        head.ball((s * 0.098, 0.145, 0.170), (0.026, 0.026, 0.020), HOT, 8, 6)
        head.ball((s * 0.100, 0.145, 0.186), (0.010, 0.016, 0.008), DARK, 6, 4)
        head.lids((s * 0.098, 0.145, 0.168), 0.024, (s * 0.35, 0.0, 1), fur, True)
        head.torus((s * 0.040, 0.055, 0.300), (s * 0.3, 0, 1), 0.019, 0.009, mix(dark, WHITE, 0.12), 9, 4)
        head.ball((s * 0.100, 0.075, 0.160), (0.052, 0.048, 0.060), fur, 9, 6)
        head.tube([(s * 0.088, 0.012, 0.23), (s * 0.055, -0.002, 0.312), (0, 0.004, 0.330)], [0.004, 0.006, 0.006], (0.05, 0.04, 0.05), 5)
        head.tube([(s * 0.086, -0.004, 0.23), (s * 0.052, -0.020, 0.305), (0, -0.018, 0.322)], [0.008, 0.013, 0.013], mix(dark, WHITE, 0.10), 6)
        head.ball((s * 0.040, 0.055, 0.300), (0.016, 0.013, 0.012), DARK, 6, 4)
        head.spike((s * 0.15, 0.10, -0.02), (s * 0.27, 0.05, -0.06), 0.045, dark, fur, 5, 0.45)
    for k in range(7):  # Bart
        x = (k - 3) * 0.032
        head.spike((x, -0.02, 0.18), (x * 1.2, -0.20 + abs(x), 0.21), 0.036, dark, fur, 4, 0.6)
    # Eisenhut mit breiter Krempe: halb Ritter, halb Cowboy
    lathe(head, (0, 0.235, 0.01), (0, 1, -0.06), [(-0.010, 0.0, PLATE), (-0.010, 0.275, PLATE), (0.012, 0.285, GOLD), (0.022, 0.265, PLATE), (0.022, 0.165, PLATE), (0.05, 0.168, (0.70, 0.18, 0.18)), (0.09, 0.160, PLATE), (0.17, 0.120, PLATE), (0.195, 0.0, PLATE)], 18)
    gun = Model("bufGun")  # Revolver, Ursprung am Griff, Lauf nach +z
    gun.loft([((0, -0.095, -0.030), 0.022, 0.030, (0.50, 0.28, 0.15)), ((0, -0.02, 0.0), 0.017, 0.024, (0.50, 0.28, 0.15))], 7)
    gun.box((0, 0.022, 0.045), (0.034, 0.055, 0.13), STEEL)
    lathe(gun, (0, 0.028, 0.035), (0, 0, 1), [(0, 0.0, STEEL), (0, 0.031, STEEL), (0.065, 0.031, BRASS), (0.065, 0.0, BRASS)], 8)
    gun.tube([(0, 0.040, 0.10), (0, 0.040, 0.30)], 0.0125, STEEL, 8)
    gun.torus((0, 0.040, 0.30), (0, 0, 1), 0.012, 0.005, GOLD, 8, 4)
    gun.torus((0, -0.012, 0.045), (1, 0, 0), 0.022, 0.005, GOLD, 9, 4)
    gun.spike((0, 0.045, -0.015), (0, 0.085, -0.040), 0.010, STEEL, GOLD, 5)


def fox_folk():
    orange, white, dark = (0.94, 0.48, 0.18), (0.99, 0.95, 0.90), (0.22, 0.14, 0.16)
    snow, ice = (0.95, 0.96, 1.0), (0.74, 0.82, 0.95)

    def fox_head(name, fur, cheek, tip, iris):
        head = Model(name)
        head.ball((0, 0.125, 0.0), (0.135, 0.125, 0.125), lambda d: cheek if d.y < -0.1 and d.z > 0.1 else fur, 13, 9)
        head.loft([((0, 0.095, 0.08), 0.080, 0.065, cheek), ((0, 0.080, 0.19), 0.045, 0.038, cheek), ((0, 0.080, 0.255), 0.020, 0.018, DARK)], 9)
        head.loft([((0, 0.125, 0.07), 0.060, 0.045, fur), ((0, 0.105, 0.20), 0.028, 0.022, fur)], 8)
        head.snout([(0.095, 0.095, 0.078, 0.063), (0.080, 0.19, 0.045, 0.038), (0.080, 0.238, 0.026, 0.023)], cheek, ((0, 0.084, 0.255), (0.020, 0.018, 0.016)))
        for s in SIDES:
            head.spike((s * 0.080, 0.205, -0.01), (s * 0.135, 0.390, -0.03), 0.062, fur, tip, 5, 0.5)
            head.spike((s * 0.082, 0.215, 0.012), (s * 0.128, 0.340, -0.005), 0.036, cheek, cheek, 4, 0.4)
            head.spike((s * 0.090, 0.085, 0.03), (s * 0.215, 0.030, -0.03), 0.060, cheek, cheek, 5, 0.5)
            head.ball((s * 0.060, 0.150, 0.108), (0.024, 0.024, 0.014), WHITE, 8, 6)
            head.ball((s * 0.060, 0.150, 0.118), (0.013, 0.019, 0.009), iris, 7, 5)
            head.ball((s * 0.060, 0.150, 0.125), (0.006, 0.013, 0.005), DARK, 6, 4)
            head.lids((s * 0.060, 0.150, 0.104), 0.0215, (s * 0.35, 0, 1), fur, False)
            head.ball((s * 0.078, 0.095, 0.075), (0.042, 0.036, 0.042), cheek, 9, 6)
            head.loft([((s * 0.030, 0.172, 0.118), 0.008, 0.010, fur), ((s * 0.062, 0.182, 0.112), 0.010, 0.012, fur), ((s * 0.092, 0.170, 0.092), 0.007, 0.009, fur)], 5)
        return head

    head = fox_head("nobHead", orange, white, dark, (0.32, 0.72, 0.40))
    # Barett mit langer Feder
    lathe(head, (0, 0.232, -0.01), (0.12, 1, -0.05), [(0, 0.0, GOLD), (0, 0.120, GOLD), (0.022, 0.125, (0.34, 0.16, 0.44)), (0.05, 0.170, (0.34, 0.16, 0.44)), (0.085, 0.130, (0.34, 0.16, 0.44)), (0.10, 0.0, (0.34, 0.16, 0.44))], 14)
    head.loft([((0.11, 0.30, 0.03), 0.012, 0.012, CREAM), ((0.19, 0.42, -0.06), 0.040, 0.012, CREAM), ((0.22, 0.45, -0.22), 0.036, 0.010, WHITE), ((0.20, 0.38, -0.34), 0.006, 0.004, WHITE)], 6)
    limbs("nob", orange, (0.90, 0.86, 0.78), GOLD, (0.30, 0.18, 0.16), None, 0.86, dark)
    for k, (cloth, sash) in enumerate((((0.46, 0.18, 0.52), GOLD), ((0.10, 0.46, 0.50), (0.96, 0.60, 0.24)), ((0.66, 0.14, 0.24), CREAM))):
        body = torso("nobBody%d" % k, cloth, CREAM, 0.90)
        for j in range(12):  # Halskrause
            a = TAU * j / 12
            d = Vector((math.sin(a), 0, math.cos(a)))
            body.spike(UP * 0.585 + d * 0.05, UP * 0.565 + d * 0.165, 0.040, CREAM if j % 2 else WHITE, WHITE, 5, 0.7)
        for j in range(9):  # Schoesse
            a = TAU * j / 9
            d = Vector((math.sin(a), 0, math.cos(a)))
            body.spike(d * 0.14 - UP * 0.02, d * 0.225 - UP * 0.24, 0.088, cloth if j % 2 else sash, None, 4, 0.4)
        body.tube([(-0.20, 0.50, 0.08), (-0.02, 0.28, 0.155), (0.17, 0.02, 0.10)], 0.026, sash, 6)
        for y in (0.12, 0.22, 0.32, 0.42):
            body.ball((0, y, 0.150 + 0.02 * math.sin(y * 7)), 0.014, GOLD, 7, 5)
    for name, a, b in (("nobTail", orange, white), ("kingTail", snow, ice)):  # buschiger Schweif nach -z
        brush = Model(name)
        brush.loft([((0, 0, 0), 0.040, 0.040, a), ((0, -0.05, -0.14), 0.085, 0.085, a), ((0, -0.03, -0.32), 0.120, 0.120, a), ((0, 0.06, -0.48), 0.095, 0.095, b), ((0, 0.17, -0.60), 0.008, 0.008, b)], 10)

    king = fox_head("kingHead", snow, WHITE, ice, (0.24, 0.56, 0.96))
    lathe(king, (0, 0.225, -0.01), (0, 1, -0.06), [(0, 0.112, GOLD), (0, 0.122, GOLD), (0.045, 0.126, GOLD), (0.045, 0.112, GOLD), (0, 0.112, GOLD)], 16)
    for k in range(8):
        a = TAU * k / 8
        d = Vector((math.sin(a), 0, math.cos(a)))
        king.spike(UP * 0.262 + d * 0.119 - Vector((0, 0, 0.012)), UP * 0.372 + d * 0.137 - Vector((0, 0, 0.018)), 0.036, GOLD, GOLD, 4, 0.5)
        king.ball(UP * 0.378 + d * 0.138 - Vector((0, 0, 0.018)), 0.014, (0.92, 0.16, 0.24) if k % 2 else (0.24, 0.56, 0.96), 7, 5)
    king.ball((0, 0.262, 0.112), (0.020, 0.024, 0.012), (0.92, 0.16, 0.24), 8, 5)
    limbs("king", snow, (0.90, 0.92, 0.98), GOLD, (0.60, 0.14, 0.18), None, 0.96)
    body = torso("kingBody", (0.18, 0.30, 0.68), GOLD, 1.0)
    for j in range(14):  # Hermelinkragen
        a = TAU * j / 14
        d = Vector((math.sin(a), 0, math.cos(a)))
        body.spike(UP * 0.60 + d * 0.06, UP * 0.44 + Vector((d.x * 0.30, 0, d.z * 0.20)), 0.080, WHITE, WHITE, 5, 0.6)
        body.ball(UP * 0.50 + Vector((d.x * 0.235, 0, d.z * 0.165)), 0.012, DARK, 5, 4)
    body.torus((0, 0.02, 0), (0, 1, 0), 0.188, 0.028, GOLD, 16, 5)
    for j in range(10):
        a = TAU * j / 10
        d = Vector((math.sin(a), 0, math.cos(a)))
        body.spike(d * 0.16, d * 0.25 - UP * 0.36, 0.095, (0.18, 0.30, 0.68) if j % 2 else GOLD, None, 4, 0.4)
    body.torus((0, 0.33, 0.165), (0, 0.2, 1), 0.050, 0.010, GOLD, 12, 4)
    body.ball((0, 0.33, 0.170), (0.030, 0.030, 0.014), (0.92, 0.16, 0.24), 8, 5)
    cape = Model("kingCape")  # Umhang ab den Schultern, 1.15 lang nach -y, eine von vier Bahnen
    for j in range(5):
        y0, y1 = -0.23 * j, -0.23 * (j + 1)
        w0, w1 = 0.055 + 0.014 * j, 0.069 + 0.014 * j
        double(cape, [(-w0, y0, 0), (w0, y0, 0), (w1, y1, 0), (-w1, y1, 0)], (0.80, 0.10, 0.18) if j < 4 else WHITE)
    rod = Model("kingRod")  # Zepter, Ursprung in der Hand
    rod.tube([(0, -0.42, 0), (0, 0.42, 0)], 0.016, GOLD, 8)
    rod.ball((0, 0.47, 0), 0.055, (0.24, 0.56, 0.96), 10, 7)
    rod.torus((0, 0.47, 0), (0, 0, 1), 0.062, 0.010, GOLD, 12, 4)
    for k in range(5):
        a = TAU * k / 5
        rod.spike((0.045 * math.cos(a), 0.40, 0.045 * math.sin(a)), (0.075 * math.cos(a), 0.47, 0.075 * math.sin(a)), 0.012, GOLD, GOLD, 4)


def peacock_queen():
    blue, teal, green = (0.10, 0.34, 0.86), (0.06, 0.62, 0.66), (0.20, 0.76, 0.42)
    gown, beak = (0.42, 0.16, 0.60), (0.98, 0.76, 0.30)
    limbs("queen", teal, blue, GOLD, (0.96, 0.62, 0.24), None, 0.80, green)
    body = torso("queenBody", blue, GOLD, 0.84)
    for row in range(3):  # Federkleid auf der Brust
        for k in range(7):
            a = (k - 3) * 0.36
            c = Vector((math.sin(a) * 0.185, 0.44 - 0.11 * row, math.cos(a) * 0.135))
            body.spike(c, c + Vector((math.sin(a) * 0.04, -0.13, math.cos(a) * 0.04)), 0.055, teal if (row + k) % 2 else green, blue, 4, 0.4)
    skirt = Model("queenSkirt")  # weiter Rock ab dem Becken, Saum knapp ueber dem Boden
    ring = lambda y, r, k, wave: Vector((r * (1 + wave * (-1) ** k) * math.sin(TAU * k / 20), y, r * (1 + wave * (-1) ** k) * math.cos(TAU * k / 20)))
    rows = [(0.05, 0.150, 0.0, GOLD), (0.0, 0.165, 0.0, gown), (-0.25, 0.265, 0.05, gown), (-0.52, 0.365, 0.07, teal), (-0.70, 0.430, 0.08, GOLD), (-0.76, 0.452, 0.08, GOLD)]
    for (y0, r0, w0, tone), (y1, r1, w1, _) in zip(rows, rows[1:]):
        for k in range(20):
            double(skirt, [ring(y0, r0, k, w0), ring(y0, r0, k + 1, w0), ring(y1, r1, k + 1, w1), ring(y1, r1, k, w1)], tone if k % 2 else mix(tone, WHITE, 0.14))
    head = Model("queenHead")
    head.loft([((0, -0.05, 0), 0.085, 0.080, blue), ((0, 0.10, -0.015), 0.060, 0.060, blue), ((0, 0.22, 0.0), 0.062, 0.066, teal)], 11)
    head.ball((0, 0.285, 0.02), (0.092, 0.092, 0.100), blue, 12, 8)
    head.loft([((0, 0.278, 0.10), 0.034, 0.030, beak), ((0, 0.262, 0.175), 0.018, 0.018, beak), ((0, 0.235, 0.205), 0.004, 0.004, beak)], 8)
    for s in SIDES:
        head.ball((s * 0.056, 0.300, 0.075), (0.034, 0.028, 0.024), WHITE, 9, 6)
        head.ball((s * 0.064, 0.300, 0.094), (0.015, 0.018, 0.010), DARK, 7, 5)
        head.lids((s * 0.056, 0.300, 0.072), 0.026, (s * 0.55, 0, 0.85), blue, True)
        head.ball((s * 0.016, 0.286, 0.128), (0.007, 0.005, 0.010), DARK, 5, 4)
        head.ball((s * 0.058, 0.262, 0.070), (0.030, 0.024, 0.030), mix(blue, WHITE, 0.35), 8, 6)
        head.tube([(s * 0.034, 0.268, 0.105), (s * 0.018, 0.255, 0.165), (0, 0.232, 0.203)], [0.003, 0.004, 0.002], DARK, 4)
        head.spike((s * 0.070, 0.320, 0.080), (s * 0.125, 0.355, 0.045), 0.012, DARK, DARK, 4)
    lathe(head, (0, 0.350, 0.0), (0, 1, -0.05), [(0, 0.066, GOLD), (0, 0.074, GOLD), (0.028, 0.077, GOLD), (0.028, 0.066, GOLD), (0, 0.066, GOLD)], 14)
    for k in range(5):  # Federkrone
        x = (k - 2) * 0.30
        tip = Vector((math.sin(x) * 0.17, 0.375 + math.cos(x) * 0.175, -0.02))
        head.tube([(math.sin(x) * 0.05, 0.37, 0), tip], 0.0055, GOLD, 5)
        head.ball(tip, (0.022, 0.030, 0.014), teal if k % 2 else green, 8, 6)
        head.ball(tip + Vector((0, 0, 0.012)), (0.010, 0.014, 0.006), HOT, 6, 4)
    plume = Model("queenPlume")  # eine Schmuckfeder des Rads, 1.55 lang nach +y, Vorderseite +z
    plume.tube([(0, 0, 0), (0, 0.8, 0.03), (0, 1.42, 0)], [0.014, 0.010, 0.006], beak, 5)
    for k in range(11):
        y = 0.28 + 0.10 * k
        for s in SIDES:
            c = Vector((0, y, 0.015))
            double(plume, [c, c + Vector((s * 0.105, 0.085, 0)), c + Vector((s * 0.03, 0.115, 0))], green if k % 2 else teal)
    for r, tone, z in ((0.170, green, 0.0), (0.135, beak, 0.012), (0.100, teal, 0.022), (0.064, (0.30, 0.10, 0.62), 0.032)):
        pts = [Vector((r * 0.80 * math.cos(TAU * k / 14), 1.40 + r * 1.08 * math.sin(TAU * k / 14), z)) for k in range(14)]
        for k in range(14):
            plume.face([pts[k], pts[(k + 1) % 14], (0, 1.40, z + 0.006)], tone)
            plume.face([pts[(k + 1) % 14], pts[k], (0, 1.40, -z - 0.006)], tone)
    plume.ball((0, 1.385, 0.036), (0.026, 0.030, 0.012), GLOW, 8, 5)


# ---------------------------------------------------------------- Holzburg und ihr Land
def castle():
    wood, light, dark, roof = (0.58, 0.37, 0.21), (0.74, 0.51, 0.30), (0.36, 0.22, 0.14), (0.60, 0.20, 0.18)
    rng = random.Random(31)
    tone = lambda: mix(rng.choice((wood, wood, light, dark)), wood, 0.45)

    wall = Model("woodWall", 0.05)  # Palisade, 6 m breit entlang x, Aussenseite +z, Wehrgang innen bei y = 3.4
    for k in range(12):
        x, h = -2.75 + 0.5 * k, 4.8 + rng.uniform(-0.15, 0.15)
        wall.loft([((x, -0.6, 0), 0.26, 0.26, tone()), ((x, h - 0.55, 0), 0.25, 0.25, tone()), ((x, h, 0), 0.02, 0.02, light)], 7)
    for y in (1.0, 3.0):
        wall.box((0, y, -0.32), (6.0, 0.28, 0.16), dark)
        for k in range(4):
            wall.ball((-2.25 + 1.5 * k, y, 0.27), 0.07, STEEL, 6, 4)
    for k in range(12):
        wall.box((-2.75 + 0.5 * k, 3.4, -1.0), (0.47, 0.09, 1.35), tone())
    for x in (-2.4, 0.0, 2.4):
        wall.tube([(x, -0.2, -1.55), (x, 4.3, -1.55)], 0.11, dark, 6)
        wall.tube([(x, 2.3, -0.3), (x, 3.3, -1.45)], 0.08, dark, 5)
    wall.box((0, 4.25, -1.55), (6.0, 0.12, 0.14), light)

    tower = Model("woodTower", 0.05)  # achteckig, Halbmesser 2.6, Dachspitze bei 14 m
    for k in range(24):
        a = TAU * k / 24
        d = Vector((math.cos(a), 0, math.sin(a)))
        tower.loft([(d * 2.55 - UP * 0.6, 0.36, 0.36, tone()), (d * 2.5 + UP * 8.4, 0.34, 0.34, tone())], 6)
    for y in (2.2, 5.0, 7.8):
        tower.torus((0, y, 0), (0, 1, 0), 2.86, 0.13, dark, 24, 5)
    lathe(tower, (0, 8.2, 0), (0, 1, 0), [(0, 0.0, wood), (0, 3.3, dark), (0.25, 3.45, wood), (0.25, 0.0, light)], 16)
    for k in range(16):  # Zinnen aus Bohlen
        a = TAU * k / 16
        d = Vector((math.cos(a), 0, math.sin(a)))
        tower.box(d * 3.3 + UP * (9.1 if k % 2 else 8.85), (0.16, 1.3 if k % 2 else 0.8, 1.15), tone(), (0, -a, 0))
        if k % 4 == 0:
            tower.tube([d * 2.9 + UP * 8.4, d * 2.9 + UP * 11.0], 0.13, dark, 6)
    for row in range(6):  # Schindeldach
        y0, y1, r0, r1 = 10.8 + 0.55 * row, 10.8 + 0.55 * (row + 1), 3.75 * (1 - row / 6.2), 3.75 * (1 - (row + 1) / 6.2)
        for k in range(16):
            a0, a1 = TAU * (k + row * 0.5) / 16, TAU * (k + 1 + row * 0.5) / 16
            p = lambda a, r, y: Vector((math.cos(a) * r, y, math.sin(a) * r))
            shade = mix(roof, dark, 0.35 * rng.random())
            tower.face([p(a0, r0, y0 - 0.12), p(a1, r0, y0 - 0.12), p(a1, r1, y1), p(a0, r1, y1)], shade)
            tower.face([p(a1, r0, y0 - 0.12), p(a0, r0, y0 - 0.12), p(a0, r0 * 0.9, y0), p(a1, r0 * 0.9, y0)], dark)
    tower.tube([(0, 13.8, 0), (0, 16.4, 0)], 0.07, GOLD, 6)
    tower.ball((0, 16.45, 0), 0.15, GOLD, 8, 6)
    for k in range(4):
        a = TAU * k / 4 + 0.3
        d = Vector((math.cos(a), 0, math.sin(a)))
        tower.box(d * 2.88 + UP * 6.3, (0.10, 1.1, 0.34), HOT, (0, -a, 0))
        tower.box(d * 2.84 + UP * 6.3, (0.12, 1.4, 0.62), dark, (0, -a, 0))

    gate = Model("woodGate", 0.05)  # Torhaus, Durchgang 4 m breit und 5 m hoch entlang z
    for s in SIDES:
        for z in (-1.2, 1.2):
            gate.loft([((s * 2.6, -0.6, z), 0.42, 0.42, dark), ((s * 2.6, 7.2, z), 0.38, 0.38, wood)], 8)
        for k in range(5):
            gate.loft([((s * (3.2 + 0.0 * k), -0.6, -1.0 + 0.5 * k), 0.27, 0.27, tone()), ((s * 3.2, 6.6, -1.0 + 0.5 * k), 0.26, 0.26, tone())], 6)
        gate.tube([(s * 2.5, 3.6, 1.25), (s * 1.2, 5.1, 1.25)], 0.17, dark, 6)
        # Torfluegel, weit geoeffnet
        for k in range(4):
            gate.box((s * 2.15, 2.35, 1.6 + 0.48 * k), (0.14, 4.7, 0.46), tone())
        for y in (0.9, 3.8):
            gate.box((s * 2.06, y, 2.3), (0.06, 0.22, 1.9), STEEL)
    gate.box((0, 5.6, 0), (6.6, 0.5, 2.9), dark)
    for k in range(11):
        gate.box((-2.75 + 0.55 * k, 6.5, 1.35), (0.5, 1.5 if k % 2 else 1.1, 0.14), tone())
        gate.box((-2.75 + 0.55 * k, 6.5, -1.35), (0.5, 1.5 if k % 2 else 1.1, 0.14), tone())
    gate.face([(-0.95, 6.9, 1.46), (0.95, 6.9, 1.46), (0.85, 5.6, 1.46), (0, 4.95, 1.46), (-0.85, 5.6, 1.46)], (0.20, 0.36, 0.78))
    gate.face([(-0.70, 6.7, 1.48), (0.70, 6.7, 1.48), (0.62, 5.7, 1.48), (0, 5.25, 1.48), (-0.62, 5.7, 1.48)], GOLD)
    gate.ball((0, 6.1, 1.50), (0.28, 0.34, 0.06), (0.20, 0.36, 0.78), 9, 6)

    keep = Model("woodKeep", 0.05)  # Thronhalle 16 x 13 m, vorne (+z) offen, First bei 13 m
    for s in SIDES:
        for k in range(22):
            keep.loft([((s * 8, -0.6, -6.3 + 0.6 * k), 0.33, 0.33, tone()), ((s * 8, 7.2, -6.3 + 0.6 * k), 0.32, 0.32, tone())], 6)
        for z in (-3.5, 0.0, 3.5):
            keep.box((s * 7.62, 4.2, z), (0.10, 2.2, 0.9), HOT)
            keep.box((s * 7.66, 4.2, z), (0.10, 2.6, 1.25), dark)
        for z in (6.2, 2.0, -2.2):  # Saeulen in der Halle
            keep.loft([((s * 4.6, -0.3, z), 0.45, 0.45, dark), ((s * 4.6, 0.5, z), 0.34, 0.34, wood), ((s * 4.6, 7.6, z), 0.30, 0.30, wood)], 9)
            keep.torus((s * 4.6, 2.6, z), (0, 1, 0), 0.34, 0.07, GOLD, 12, 5)
            keep.tube([(s * 4.6, 6.2, z), (s * 2.4, 8.9, z)], 0.17, dark, 6)
        for k in range(4):  # Fassade seitlich vom Eingang
            keep.loft([((s * (5.2 + 0.75 * k), -0.6, 6.7), 0.38, 0.38, tone()), ((s * (5.2 + 0.75 * k), 7.4, 6.7), 0.36, 0.36, tone())], 7)
    for k in range(26):  # Rueckwand
        x = -7.6 + 0.61 * k
        keep.loft([((x, -0.6, -6.6), 0.33, 0.33, tone()), ((x, 7.4 + 5.0 * (1 - abs(x) / 8), -6.6), 0.32, 0.32, tone())], 6)
    for k in range(14):  # Giebel ueber dem Eingang
        x = -7.5 + 1.15 * k
        top = 7.4 + 5.2 * (1 - abs(x) / 8.2)
        if top > 7.7:
            keep.box((x, (7.2 + top) / 2, 6.7), (1.12, top - 7.2, 0.2), tone())
    keep.box((0, 7.15, 6.75), (16.2, 0.5, 0.5), dark)
    keep.torus((0, 9.4, 6.86), (0, 0, 1), 1.15, 0.14, GOLD, 20, 5)
    keep.ball((0, 9.4, 6.84), (1.05, 1.05, 0.06), GLOW, 16, 6)
    for s in SIDES:  # Dach aus Schindelreihen
        for row in range(7):
            a, b = row / 7, (row + 1) / 7
            p = lambda t, z, lift=0.0: Vector((s * (9.0 - 9.0 * t), 6.9 + 6.2 * t + lift, z))
            for k in range(12):
                z0, z1 = -7.4 + 1.25 * k, -7.4 + 1.25 * (k + 1)
                shade = mix(roof, dark, 0.35 * rng.random())
                keep.face([p(a, z0, 0.16), p(a, z1, 0.16), p(b, z1), p(b, z0)], shade)
                keep.face([p(b, z0, -0.14), p(b, z1, -0.14), p(a, z1, -0.02), p(a, z0, -0.02)], dark)
                keep.face([p(a, z1, 0.16), p(a, z0, 0.16), p(a, z0, -0.02), p(a, z1, -0.02)], dark)
    keep.tube([(0, 13.15, -7.5), (0, 13.15, 7.7)], 0.18, GOLD, 7)
    for z in (-7.5, 7.7):
        keep.spike((0, 13.1, z), (0, 14.8, z), 0.22, GOLD, GOLD, 6)
    keep.box((0, 0.12, 0.2), (15.6, 0.24, 13.2), light)
    for k in range(3):  # Podest mit drei Stufen
        keep.box((0, 0.24 + 0.2 * k + 0.1, -4.7 - 0.25 * k), (7.2 - 0.8 * k, 0.2, 3.4 - 0.5 * k), wood if k % 2 else light)
    keep.box((0, 0.255, 1.4), (2.3, 0.03, 10.6), (0.74, 0.12, 0.18))  # Teppich
    for s in SIDES:
        keep.box((s * 1.08, 0.262, 1.4), (0.12, 0.03, 10.6), GOLD)

    throne = Model("woodThrone", 0.04)  # Sitzflaeche bei y = .62, Lehne hinten (-z)
    throne.box((0, 0.31, 0), (1.05, 0.62, 0.90), wood)
    throne.box((0, 0.66, 0.02), (0.86, 0.10, 0.78), (0.74, 0.12, 0.18))
    throne.box((0, 1.40, -0.42), (1.05, 1.70, 0.16), wood, taper=0.9)
    throne.box((0, 1.35, -0.33), (0.76, 1.25, 0.05), (0.74, 0.12, 0.18))
    for s in SIDES:
        throne.box((s * 0.52, 0.92, 0.0), (0.16, 0.14, 0.86), light)
        throne.ball((s * 0.52, 1.00, 0.43), 0.11, GOLD, 9, 6)
        throne.spike((s * 0.46, 2.20, -0.42), (s * 0.50, 2.75, -0.42), 0.12, GOLD, GOLD, 5)
    throne.ball((0, 2.36, -0.42), (0.22, 0.26, 0.09), GOLD, 10, 7)
    throne.ball((0, 2.36, -0.34), (0.10, 0.12, 0.06), (0.92, 0.16, 0.24), 9, 6)

    flag = Model("woodFlag", 0.03)  # ein Streifen Fahnentuch nach +x, .4 breit, 1.1 hoch
    purple = (0.42, 0.14, 0.56)  # purpur mit goldenem Saum und Zinnenband
    double(flag, [(0, 0, 0), (0.4, 0, 0), (0.4, -0.10, 0), (0, -0.10, 0)], GOLD)
    double(flag, [(0, -0.10, 0), (0.4, -0.10, 0), (0.4, -1.0, 0), (0, -1.0, 0)], purple)
    double(flag, [(0, -1.0, 0), (0.4, -1.0, 0), (0.2, -1.22, 0)], GOLD)
    double(flag, [(0.2, -0.36, 0.004), (0.32, -0.55, 0.004), (0.2, -0.74, 0.004), (0.08, -0.55, 0.004)], CREAM)
    torch = Model("woodTorch", 0.04)
    torch.tube([(0, 0, 0), (0, 1.55, 0)], [0.07, 0.05], dark, 7)
    lathe(torch, (0, 1.5, 0), (0, 1, 0), [(0, 0.05, STEEL), (0.12, 0.17, STEEL), (0.26, 0.19, STEEL), (0.24, 0.0, EMBER)], 10)
    target = Model("woodTarget", 0.03)  # Zielscheibe der Bueffel, Mitte bei y = 1.45, Vorderseite +z
    for s in SIDES:
        target.tube([(s * 0.55, 0, 0.1), (0, 2.1, -0.05)], 0.06, dark, 6)
    target.tube([(0, 0, -0.75), (0, 1.9, -0.08)], 0.06, dark, 6)
    for r, c, z in ((0.72, light, 0.0), (0.56, WHITE, 0.03), (0.40, (0.86, 0.18, 0.20), 0.05), (0.24, WHITE, 0.07), (0.11, HOT, 0.09)):
        lathe(target, (0, 1.45, z), (0, 0, 1), [(-0.08, 0.0, c), (-0.08, r, c), (0.03, r, c), (0.03, 0.0, c)], 18)
    bottle = Model("woodBottle", 0.02)  # Ziel auf dem Zaun
    lathe(bottle, (0, 0, 0), (0, 1, 0), [(0, 0.0, (0.2, 0.7, 0.4)), (0, 0.055, (0.2, 0.7, 0.4)), (0.17, 0.055, (0.2, 0.7, 0.4)), (0.23, 0.020, (0.4, 0.9, 0.5)), (0.31, 0.020, BRASS), (0.31, 0.0, BRASS)], 9)
    barrel = Model("woodBarrel", 0.05)
    barrel.loft([((0, 0, 0), 0.34, 0.34, wood), ((0, 0.25, 0), 0.42, 0.42, light), ((0, 0.62, 0), 0.42, 0.42, wood), ((0, 0.90, 0), 0.34, 0.34, light)], 12)
    for y in (0.16, 0.74):
        barrel.torus((0, y, 0), (0, 1, 0), 0.395, 0.022, STEEL, 14, 4)

    # Land der Ritter: schwebende Insel mit Wiese, Burghof, Graben und Weg. Die Oberseite ist eben bei y = 0
    grass, meadow, earth, plank = (0.36, 0.66, 0.30), (0.50, 0.76, 0.34), (0.62, 0.48, 0.30), (0.66, 0.46, 0.28)
    land = Model("realmLand", 0.05)
    seg = 56
    # (Halbmesser, Hoehe). Der Graben liegt zwischen 30 und 35 m, der Weg fuehrt nach +z hinaus
    rows = [(0, 0), (8, 0), (16, 0), (24, 0), (29.5, 0), (30.5, -1.6), (34.5, -1.6), (35.5, 0), (44, 0), (54, 0), (64, 0), (72, -0.4), (76, -3.0), (70, -9.0), (52, -20), (26, -34), (4, -44)]
    for (r0, y0), (r1, y1) in zip(rows, rows[1:]):
        for k in range(seg):
            a0, a1 = TAU * (k - 0.5) / seg, TAU * (k + 0.5) / seg
            p = lambda a, r, y: Vector((math.sin(a) * r * (1 + (0.05 * math.sin(3 * a) + 0.03 * math.sin(7 * a) if r > 60 else 0)), y, math.cos(a) * r * (1 + (0.05 * math.sin(3 * a) + 0.03 * math.sin(7 * a) if r > 60 else 0))))
            middle = (a0 + a1) / 2
            path = abs(math.sin(middle)) * (r0 + r1) / 2 < 3.4 and math.cos(middle) > 0
            if y1 < -2.5:
                color = mix(earth, (0.40, 0.34, 0.34), min(1, -y1 / 30))
            elif r1 <= 29.5:
                color = mix(earth, plank, rng.random() * 0.5)
            elif 30 < r1 < 35:
                color = (0.24, 0.54, 0.76)
            elif path:
                color = earth
            else:
                color = mix(grass, meadow, rng.random())
            quad = [p(a0, r0, y0), p(a1, r0, y0), p(a1, r1, y1), p(a0, r1, y1)]
            land.face(quad[1:] if r0 == 0 else quad, color)
    bridge = Model("realmBridge", 0.05)  # ueber den Graben, entlang z von -4 bis 4
    for k in range(17):
        bridge.box((0, 0.02, -4 + 0.5 * k), (4.6, 0.14, 0.47), tone())
    for s in SIDES:
        bridge.tube([(s * 2.25, 0.95, -4), (s * 2.25, 0.95, 4)], 0.07, dark, 6)
        for z in (-4, -1.4, 1.4, 4):
            bridge.tube([(s * 2.25, -1.6, z), (s * 2.25, 1.05, z)], 0.11, wood, 6)
            bridge.ball((s * 2.25, 1.12, z), 0.12, GOLD, 7, 5)
    tree = Model("realmTree", 0.06)  # runder Baum mit goldenen Aepfeln
    tree.loft([((0, -0.3, 0), 0.34, 0.34, dark), ((0.05, 1.2, 0), 0.24, 0.24, wood), ((0, 2.6, 0), 0.16, 0.16, wood)], 8)
    for c, r in (((0, 3.4, 0), 1.45), ((0.9, 2.9, 0.4), 0.95), ((-0.85, 3.0, -0.3), 1.0), ((0.1, 4.4, -0.2), 0.95)):
        tree.ball(c, (r, r * 0.86, r), lambda d: meadow if d.y > 0.25 else grass, 9, 7)
        for k in range(4):
            a = TAU * k / 4 + r
            tree.ball(Vector(c) + Vector((math.cos(a) * r * 0.92, -0.25 * r, math.sin(a) * r * 0.92)), 0.11, GOLD, 6, 5)


dragon()
lizard_knight()
buffalo_knight()
fox_folk()
peacock_queen()
castle()
args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
target = args[0] if args else os.path.join(HERE, "..", "Unity", "Assets", "Resources", "RealmModels.bytes")
lumen.save(target, [m.build() for m in models])
