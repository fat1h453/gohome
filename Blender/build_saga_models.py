"""Baut Roboterarm mit Speicherknopf, Hubpropeller der Eule, Ketten der Schnecke, Eisbanane und Eisarme, die neue Antenne
sowie Elfen, Feuerstelle und Feuerelefant: Unity/Assets/Resources/SagaModels.bytes.

blender --background --factory-startup --python-exit-code 3 --python Blender/build_saga_models.py
Optional hinter "--": anderer Zielpfad.

Modellklasse und Farben kommen aus dem Kopf von build_creatures.py: x = rechts, y = oben, z = vorne, 1 Einheit = 1 Meter,
der Ursprung jedes Modells ist sein Drehpunkt. Zusammengesetzt werden die Teile hier:
  arm*            Rendering/Fernlicht.RobotArm.cs. Der Arm liegt entlang x, die Schulter bei -x, die Hand bei +x.
  owl*, snail*    Creatures/Fernlicht.NightCreatureRendering.cs
  ice*, kitMast*  Creatures/Fernlicht.IceBanana.cs und Player/Fernlicht.Antenna.cs
  elf*, ember*    Creatures/Fernlicht.Elves.cs
"""
import os

with open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "build_creatures.py"), encoding="utf-8") as toolbox:
    exec(compile(toolbox.read().split("# ---------------------------------------------------------------- Hunde")[0], "build_creatures.py", "exec"))

TAU = 2 * PI
SIDES = (-1, 1)
RUBBER = (0.17, 0.18, 0.24)
ICE, FROST, DEEPICE = (0.66, 0.90, 1.0), (0.93, 0.98, 1.0), (0.30, 0.62, 0.92)


def lathe(model, c, axis, profile, seg=14):
    """Drehkoerper: profile = [(entlang der Achse, Radius, Farbe), ...]"""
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


# ---------------------------------------------------------------- Roboterarm am Terminal
def robot_arm():
    paint, worn, rust, joint = (0.86, 0.62, 0.20), (0.70, 0.50, 0.20), (0.50, 0.24, 0.13), (0.26, 0.29, 0.36)
    wires = ((0.92, 0.24, 0.18), (0.20, 0.55, 0.95), (0.96, 0.80, 0.22), (0.30, 0.78, 0.36))
    rng = random.Random(16)

    def scarred(model, spots):
        """Dellen und Loecher in der Panzerung: dunkle Flecken mit aufgebogenem Blech."""
        for (x, y, z), out, size in spots:
            c, n = Vector((x, y, z)), Vector(out).normalized()
            ref = Vector((1, 0, 0))
            u, w = ref, n.cross(ref).normalized()
            rim = [c + (u * math.cos(TAU * k / 7) + w * math.sin(TAU * k / 7)) * size * rng.uniform(0.7, 1.15) for k in range(7)]
            for k in range(7):
                a, b = rim[k], rim[(k + 1) % 7]
                model.face([a + n * 0.004, b + n * 0.004, c + n * 0.004], DARK)
                model.face([a, b, (a + b) / 2 + (a + b - 2 * c).normalized() * 0.03 + n * rng.uniform(0.03, 0.07)], worn if k % 2 else rust)

    upper = Model("armUpper")  # Schulterstumpf (-1.05) bis Ellbogen (0)
    upper.loft([((-0.98, 0, 0), 0.20, 0.22, joint), ((-0.90, 0, 0), 0.27, 0.27, paint), ((-0.62, 0, 0), 0.29, 0.28, paint), ((-0.34, 0, 0), 0.25, 0.25, worn), ((-0.18, 0, 0), 0.20, 0.21, joint)], 10)
    for x, tone in ((-0.72, rust), (-0.44, DARK)):
        upper.torus((x, 0, 0), (1, 0, 0), 0.285, 0.022, tone, 14, 4)
    # Abgerissene Schulter: zackiges Blech, gebrochener Knochen aus Stahl, heraushaengende Kabel
    for k in range(13):
        a = TAU * k / 13
        d = Vector((0, math.cos(a), math.sin(a)))
        upper.spike(Vector((-0.90, 0, 0)) + d * 0.25, Vector((-1.02 - rng.uniform(0, 0.16), 0, 0)) + d * rng.uniform(0.24, 0.34), 0.075, worn if k % 3 else rust, DARK, 4, 0.3)
    upper.tube([(-0.85, 0.02, 0), (-1.10, 0.04, 0.02)], [0.075, 0.060], STEEL, 7)
    upper.spike((-1.10, 0.04, 0.02), (-1.22, 0.10, 0.03), 0.055, STEEL, WHITE, 5)
    for k in range(9):
        a = TAU * k / 9 + 0.2
        y, z = 0.13 * math.cos(a), 0.15 * math.sin(a)
        long = rng.uniform(0.18, 0.46)
        end = Vector((-1.02 - long, max(-0.24, y - long * 0.75), z * 1.9))
        upper.tube([(-0.92, y, z), (-1.02 - long * 0.45, y + 0.05, z * 1.4), end], 0.017, wires[k % 4], 5)
        upper.spike(end, end + Vector((-0.045, -0.02, 0)), 0.012, COPPER, HOT, 4)
    scarred(upper, [((-0.55, 0.275, 0.05), (0, 1, 0.1), 0.085)])

    fore = Model("armFore")  # Ellbogen (0) bis Handgelenk (1.25), Oberseite flach bei y = .30
    fore.loft([((0.14, 0, 0), 0.24, 0.20, joint), ((0.22, 0.01, 0), 0.40, 0.28, paint), ((0.55, 0.01, 0), 0.46, 0.30, paint), ((0.92, 0.0, 0), 0.40, 0.27, paint), ((1.12, 0, 0), 0.28, 0.22, worn), ((1.25, 0, 0), 0.17, 0.17, joint)], 12)
    fore.ball((0, 0, 0), (0.23, 0.25, 0.27), joint, 12, 7)  # Ellbogen
    for s in SIDES:
        lathe(fore, (0, 0, s * 0.20), (0, 0, s), [(0, 0.19, STEEL), (0.06, 0.19, STEEL), (0.085, 0.13, BRASS), (0.10, 0.0, BRASS)], 12)
        fore.tube([(0.10, 0.10, s * 0.24), (0.55, 0.16, s * 0.47), (1.10, 0.10, s * 0.26)], 0.030, STEEL, 6)
        fore.tube([(0.45, -0.05, s * 0.45), (0.62, 0.02, s * 0.56), (0.80, -0.16, s * 0.50), (0.84, -0.26, s * 0.62)], 0.016, wires[0 if s > 0 else 1], 5)
        fore.spike((0.84, -0.26, s * 0.62), (0.86, -0.29, s * 0.66), 0.012, COPPER, HOT, 4)
    # Sockel, ueber dem der Knopf schwebt: Ring mit leuchtender Fassung
    lathe(fore, (0.55, 0.27, 0), (0, 1, 0), [(0, 0.40, joint), (0.05, 0.40, STEEL), (0.07, 0.34, STEEL), (0.045, 0.28, DARK), (0.045, 0.0, GLOW)], 18)
    for k in range(8):
        a = TAU * k / 8
        fore.ball((0.55 + 0.37 * math.cos(a), 0.335, 0.37 * math.sin(a)), 0.020, HOT if k % 3 else DARK, 6, 4)
    for x in (0.30, 0.86):
        fore.torus((x, 0, 0), (1, 0, 0), 0.40 if x < 0.5 else 0.415, 0.018, DARK, 16, 4, 0.72)
    scarred(fore, [((0.98, 0.20, 0.20), (0.2, 1, 0.6), 0.075), ((0.36, 0.14, -0.41), (0, 0.4, -1), 0.085), ((0.72, 0.0, 0.47), (0, 0.2, 1), 0.07)])

    rod = Model("armRod")  # Hydraulikstange im Handgelenk, Laenge 1 nach -y, das Spiel streckt sie
    rod.tube([(0, 0, 0), (0, -1, 0)], 0.024, joint, 9)
    for s, tone in zip(SIDES, (DARK, rust)):  # zwei Kabel, die sich leicht um die Stange winden
        rod.tube([(0.033 * math.cos(1.2 * q + s * PI / 2), -q, 0.033 * math.sin(1.2 * q + s * PI / 2)) for q in (0, 0.2, 0.4, 0.6, 0.8, 1)], 0.009, tone, 5)
    hand = Model("armHand")  # Ursprung am Handgelenk, Finger nach +x, Daumenseite nach +y
    lathe(hand, (0, 0, 0), (1, 0, 0), [(-0.05, 0.0, joint), (-0.05, 0.15, joint), (0.05, 0.16, STEEL), (0.10, 0.13, joint)], 12)
    hand.box((0.24, 0.0, 0.0), (0.32, 0.42, 0.20), paint, taper=0.92)
    hand.box((0.24, 0.0, 0.105), (0.22, 0.28, 0.03), worn)
    hand.box((0.24, 0.0, -0.105), (0.24, 0.32, 0.03), joint)
    for k in range(4):
        hand.ball((0.41, 0.155 - 0.103 * k, 0), (0.052, 0.050, 0.062), STEEL, 8, 5)
    hand.ball((0.165, 0.200, -0.015), (0.120, 0.065, 0.100), STEEL, 10, 5)  # Daumengelenk
    finger = Model("armFinger")  # ein Glied, Laenge .15 nach +x
    finger.loft([((0.0, 0, 0), 0.044, 0.044, joint), ((0.03, 0, 0), 0.050, 0.048, paint), ((0.12, 0, 0), 0.044, 0.043, paint), ((0.15, 0, 0), 0.036, 0.036, joint)], 8)
    finger.ball((0.15, 0, 0), 0.040, STEEL, 7, 5)
    thumb = Model("armThumb")  # Daumen, zeigt nach +y
    # Grundglied mit Ballen, Scharnier, breites Endglied, das nach hinten (-x) lehnt. Im Spiel gilt armThumb aus hero_robot.py
    thumb.loft([((-0.012, -0.035, 0), 0.060, 0.064, joint), ((-0.010, -0.012, 0), 0.088, 0.090, paint), ((-0.004, 0.030, 0), 0.095, 0.097, paint), ((0.006, 0.085, 0), 0.090, 0.093, paint), ((0.020, 0.158, 0), 0.070, 0.078, joint)], 12)
    thumb.loft([((0.019, 0.176, 0), 0.066, 0.076, joint), ((0.014, 0.195, 0), 0.077, 0.088, paint), ((0.001, 0.235, 0), 0.079, 0.094, paint), ((-0.017, 0.285, 0), 0.075, 0.095, paint), ((-0.033, 0.325, 0), 0.066, 0.090, paint), ((-0.046, 0.355, 0), 0.050, 0.076, paint), ((-0.057, 0.380, 0), 0.016, 0.026, paint)], 12)
    lathe(thumb, (0.020, 0.167, -0.090), (0, 0, 1), [(0, 0.0, STEEL), (0, 0.044, joint), (0.18, 0.044, STEEL), (0.18, 0.0, STEEL)], 10)
    thumb.ball((-0.088, 0.300, 0), (0.014, 0.055, 0.060), worn, 9, 5, Matrix.Rotation(0.32, 3, "Z"))  # Nagelplatte

    key = Model("armKey")  # Knopf: Trichter mit weichem Kissen, Oberseite bei y = 0, Halbmesser .5
    green, light, dark = (0.10, 0.78, 0.22), (0.45, 1.0, 0.40), (0.05, 0.36, 0.16)
    lathe(key, (0, 0, 0), (0, 1, 0), [(-0.46, 0.0, joint), (-0.46, 0.10, joint), (-0.40, 0.14, STEEL), (-0.34, 0.12, dark), (-0.24, 0.17, dark), (-0.15, 0.31, green), (-0.09, 0.45, green), (-0.04, 0.50, light), (0.015, 0.49, light), (0.05, 0.43, green), (0.045, 0.33, green), (0.0, 0.16, green), (-0.015, 0.0, light)], 24)
    for k in range(8):  # Steppnaehte wie bei einem Polster
        a = TAU * k / 8
        d = Vector((math.cos(a), 0, math.sin(a)))
        key.tube([d * 0.05 + Vector((0, -0.004, 0)), d * 0.30 + Vector((0, 0.040, 0)), d * 0.44 + Vector((0, 0.052, 0)), d * 0.505 + Vector((0, -0.02, 0)), d * 0.32 + Vector((0, -0.15, 0))], 0.008, dark, 4)
    key.ball((0, 0.0, 0), (0.05, 0.022, 0.05), HOT, 9, 4)


# ---------------------------------------------------------------- Eule: vier Hubpropeller, Schnecke: Kettenlaufwerk
def carrier():
    back, orange = (0.50, 0.30, 0.20), (1.0, 0.42, 0.12)
    frame = Model("owlFrame")  # Ursprung Koerpermitte, die Gondeln sitzen bei (+-.78, .20, +-.52)
    for s in SIDES:
        for end in SIDES:
            hub = Vector((s * 0.78, 0.20, end * 0.52))
            frame.loft([((s * 0.30, 0.10, end * 0.14), 0.060, 0.085, back), ((s * 0.50, 0.17, end * 0.30), 0.045, 0.060, STEEL), (hub + Vector((-s * 0.30, 0, -end * 0.17)), 0.035, 0.045, STEEL)], 7)
            lathe(frame, hub, (0, 1, 0), [(-0.11, 0.335, DARK), (-0.12, 0.385, STEEL), (0.0, 0.415, COPPER), (0.10, 0.385, STEEL), (0.12, 0.345, BRASS), (0.06, 0.325, DARK), (-0.11, 0.335, DARK)], 18)
            for k in range(3):
                a = TAU * k / 3 + 0.4
                frame.tube([hub + Vector((0, -0.05, 0)), hub + Vector((0.335 * math.cos(a), -0.05, 0.335 * math.sin(a)))], 0.016, STEEL, 5)
            frame.ball(hub + Vector((0, -0.05, 0)), (0.07, 0.08, 0.07), BRASS, 8, 5)
            frame.ball(hub + Vector((s * 0.41, 0.0, 0)), 0.035, HOT if end > 0 else GLOW, 7, 5)
        frame.tube([(s * 0.78, 0.18, -0.18), (s * 0.80, 0.14, 0.0), (s * 0.78, 0.18, 0.18)], 0.030, orange, 6)
    blade = Model("owlBlade")  # drei verwundene Blaetter, dreht sich um y
    for k in range(4):
        a = TAU * k / 4
        d, q = Vector((math.cos(a), 0, math.sin(a))), Vector((-math.sin(a), 0, math.cos(a)))
        up = Vector((0, 1, 0))
        blade.face([d * 0.04 - q * 0.030 + up * 0.03, d * 0.04 + q * 0.030 - up * 0.03, d * 0.30 + q * 0.065 - up * 0.022, d * 0.31 - q * 0.035 + up * 0.022], DARK if k % 2 else STEEL)
        blade.face([d * 0.27 - q * 0.036 + up * 0.026, d * 0.27 + q * 0.062 - up * 0.020, d * 0.305 + q * 0.066 - up * 0.018, d * 0.315 - q * 0.035 + up * 0.026], HOT)
    blade.ball((0, 0.02, 0), (0.055, 0.075, 0.055), orange, 8, 5)

    link = Model("snailLink", 0.03)  # ein Kettenglied: laeuft entlang z, breit in x, Aussenseite +y
    link.box((0, 0, 0), (0.42, 0.055, 0.215), RUBBER)
    link.box((0, 0.045, 0.0), (0.40, 0.055, 0.075), mix(RUBBER, STEEL, 0.45), taper=0.8)
    for s in SIDES:
        link.box((s * 0.17, 0.0, 0.11), (0.05, 0.05, 0.06), STEEL)
    link.box((0, -0.045, 0), (0.07, 0.05, 0.08), BRASS)
    rig = Model("snailRig")  # Laufwerk einer Seite, Ursprung in der Mitte der Kette, Raeder bei z = +-.86
    rig.box((-0.04, 0.0, 0.0), (0.22, 0.17, 1.66), COPPER)
    rig.box((0.10, 0.12, 0.0), (0.05, 0.12, 1.30), BRASS)
    for z in (-0.50, -0.17, 0.17, 0.50):  # Laufrollen
        lathe(rig, (-0.13, -0.19, z), (1, 0, 0), [(0, 0.0, STEEL), (0, 0.145, STEEL), (0.05, 0.155, RUBBER), (0.22, 0.155, RUBBER), (0.26, 0.10, COPPER), (0.28, 0.0, BRASS)], 12)
        rig.tube([(0.04, 0.0, z), (0.07, -0.19, z)], 0.030, STEEL, 5)
    for z in (-0.3, 0.3):
        lathe(rig, (-0.09, 0.24, z), (1, 0, 0), [(0, 0.0, STEEL), (0, 0.075, STEEL), (0.18, 0.075, STEEL), (0.20, 0.0, BRASS)], 10)
    gear = Model("snailGear")  # Antriebsrad, Achse x, Halbmesser .34
    lathe(gear, (-0.15, 0, 0), (1, 0, 0), [(0, 0.0, STEEL), (0, 0.27, STEEL), (0.10, 0.31, COPPER), (0.20, 0.31, COPPER), (0.30, 0.27, STEEL), (0.31, 0.10, BRASS), (0.35, 0.0, BRASS)], 16)
    for k in range(12):
        a = TAU * k / 12
        gear.box((0, 0.325 * math.cos(a), 0.325 * math.sin(a)), (0.09, 0.075, 0.065), BRASS, (a, 0, 0), 0.6)
    for s in SIDES:
        gear.torus((s * 0.155, 0, 0), (1, 0, 0), 0.215, 0.016, GLOW, 16, 4)


# ---------------------------------------------------------------- Eisbanane, Eisarme und neue Antenne
def treasures():
    banana = Model("iceBanana", 0.07)  # Ursprung am Stiel, haengt nach -y, .52 m lang
    path = [((0, 0.0, 0), 0.022, DEEPICE), ((0, -0.045, 0.0), 0.030, DEEPICE), ((0, -0.10, -0.015), 0.062, ICE), ((0, -0.20, -0.055), 0.084, FROST), ((0, -0.31, -0.065), 0.086, ICE), ((0, -0.41, -0.035), 0.066, FROST), ((0, -0.48, 0.015), 0.034, ICE), ((0, -0.51, 0.04), 0.016, DEEPICE)]
    banana.loft([(p, r, r * 0.92, c) for p, r, c in path], 6)
    for k in range(11):  # Reif und kleine Zapfen
        a, y = k * 2.4, -0.12 - 0.032 * k
        out = Vector((math.cos(a), 0, math.sin(a)))
        c = Vector((0, y, -0.05)) + out * 0.074
        banana.spike(c, c + out * 0.045 + Vector((0, -0.05, 0)), 0.020, FROST, WHITE, 4)
    banana.torus((0, -0.05, 0), (0, 1, 0), 0.036, 0.010, GLOW, 9, 4)
    peel = Model("icePeel", 0.06)  # leere Schale, liegt am Boden
    for k in range(4):
        a = TAU * k / 4 + 0.3
        d, q = Vector((math.cos(a), 0, math.sin(a))), Vector((-math.sin(a), 0, math.cos(a)))
        strip = [(0.02, 0.10, 0.030), (0.10, 0.12, 0.045), (0.20, 0.05, 0.045), (0.31, 0.012, 0.014)]
        for (r0, y0, w0), (r1, y1, w1) in zip(strip, strip[1:]):
            up = Vector((0, 1, 0))
            peel.face([d * r0 - q * w0 + up * y0, d * r0 + q * w0 + up * y0, d * r1 + q * w1 + up * y1, d * r1 - q * w1 + up * y1], ICE if k % 2 else FROST)
    peel.spike((0, 0.09, 0), (0.02, 0.18, 0.01), 0.028, DEEPICE, ICE, 5)

    # Zusaetzliche Arme des Gorillas. Gleiche Laengen wie apeArm (.656) und apeWrist (.8), beide nach -y
    arm = Model("iceArm", 0.08)
    arm.loft([((0, 0.10, 0), 0.10, 0.10, DEEPICE), ((0, 0.0, 0), 0.235, 0.215, ICE), ((0, -0.16, 0.02), 0.265, 0.245, FROST), ((0, -0.36, 0.0), 0.205, 0.195, ICE), ((0, -0.56, 0), 0.150, 0.150, DEEPICE), ((0, -0.68, 0), 0.165, 0.165, ICE)], 7)
    wrist = Model("iceWrist", 0.08)
    wrist.loft([((0, 0.05, 0), 0.13, 0.13, DEEPICE), ((0, -0.10, 0.01), 0.205, 0.195, ICE), ((0, -0.30, 0.02), 0.225, 0.205, FROST), ((0, -0.50, 0), 0.165, 0.155, ICE), ((0, -0.60, 0), 0.150, 0.145, DEEPICE)], 7)
    wrist.ball((0, -0.71, 0.02), (0.205, 0.150, 0.215), lambda d: FROST if d.y > 0.2 else ICE, 8, 6)
    for k in range(4):
        wrist.ball(((k - 1.5) * 0.095, -0.79, 0.14), (0.058, 0.070, 0.085), ICE if k % 2 else FROST, 6, 4)
    for model, spots in ((arm, 6), (wrist, 8)):
        for k in range(spots):
            a, y = k * 2.4 + 0.5, -0.05 - 0.075 * k
            out = Vector((math.cos(a), 0.35, math.sin(a) - 0.5)).normalized()
            c = Vector((0, y, 0)) + Vector((out.x, 0, out.z)) * 0.17
            model.spike(c, c + out * (0.17 if k % 2 else 0.24), 0.055, ICE, WHITE, 4)

    mast = Model("kitMastNew", 0.03)  # neue Antenne, Fuss wie newGearMast, .52 m hoch
    copper, red = (0.90, 0.52, 0.26), (0.86, 0.24, 0.18)
    lathe(mast, (0, 0, 0), (0, 1, 0), [(0, 0.014, BRASS), (0.05, 0.014, BRASS), (0.055, 0.010, CHROME), (0.40, 0.0065, CHROME), (0.47, 0.005, CHROME)], 9)
    for y, big in ((0.13, 0.050), (0.21, 0.041), (0.29, 0.032), (0.36, 0.023)):
        mast.torus((0, y, 0), (0, 1, 0), big, 0.0055, copper, 16, 5)
        for a in (0.4, 0.4 + PI / 2):
            mast.tube([(-big * math.cos(a), y, -big * math.sin(a)), (big * math.cos(a), y, big * math.sin(a))], 0.0032, BRASS, 4)
    lathe(mast, (0, 0.075, -0.012), (0, 0.45, -1), [(0.0, 0.010, BRASS), (0.012, 0.045, WHITE), (0.030, 0.066, WHITE), (0.034, 0.066, red), (0.020, 0.040, WHITE), (0.012, 0.0, STEEL)], 14)
    lathe(mast, (0, 0.455, 0), (0, 1, 0), [(0, 0.006, BRASS), (0.010, 0.017, BRASS), (0.018, 0.014, BRASS)], 9)
    led = Model("kitGlowBeacon", 0.0)  # LED auf der Spitze (y = .487), Halbmesser 1
    led.ball((0, 0, 0), (1, 1, 1), lambda d: WHITE if d.y > 0.4 else (1.0, 0.32, 0.22), 10, 7)
    wave = Model("kitGlowWave", 0.0)  # Funkwelle: duenner Ring, Halbmesser 1, liegt flach
    wave.torus((0, 0, 0), (0, 1, 0), 1.0, 0.012, (0.55, 0.92, 1.0), 40, 4)

    liane = Model("kitVineLink", 0.08)  # ein Glied der Liane, y = 0 bis -1, Halbmesser 1 (das Spiel streckt es)
    green, leaf = (0.23, 0.41, 0.24), (0.32, 0.76, 0.38)
    liane.loft([((0, 0.02, 0), 1.0, 1.0, green), ((0.22, -0.35, 0.1), 0.92, 0.92, green), ((-0.12, -0.7, 0.15), 1.0, 1.0, mix(green, leaf, 0.2)), ((0, -1.02, 0), 0.95, 0.95, green)], 6)
    for k, y in enumerate((-0.18, -0.52, -0.82)):
        a = k * 2.3
        d = Vector((math.cos(a), 0, math.sin(a)))
        q = Vector((-d.z, 0, d.x))
        liane.face([d * 0.8 + Vector((0, y, 0)), d * 2.6 + q * 1.1 + Vector((0, y - 0.06, 0)), d * 4.4 + Vector((0, y - 0.13, 0)), d * 2.6 - q * 1.1 + Vector((0, y - 0.06, 0))], leaf if k % 2 else mix(leaf, green, 0.4))


# ---------------------------------------------------------------- Elfen, Feuerstelle und Feuerelefant
def elves():
    skin, tunic, trim, red = (0.98, 0.80, 0.66), (0.16, 0.56, 0.32), (0.97, 0.95, 0.90), (0.86, 0.18, 0.20)
    gold, brown = (0.98, 0.78, 0.28), (0.42, 0.25, 0.16)
    body = Model("elfBody")  # Ursprung am Becken (y = .34 im Stand), Schultern bei (+-.115, .26)
    body.loft([((0, -0.10, 0), 0.175, 0.150, tunic), ((0, 0.0, 0), 0.145, 0.125, tunic), ((0, 0.13, 0), 0.130, 0.110, tunic), ((0, 0.25, 0), 0.115, 0.095, tunic), ((0, 0.31, 0), 0.060, 0.055, skin)], 10)
    for k in range(9):  # Zackensaum
        a = TAU * k / 9
        d = Vector((math.sin(a), 0, math.cos(a)))
        body.spike(d * 0.15 + Vector((0, -0.08, 0)), d * 0.19 + Vector((0, -0.17, 0)), 0.055, red if k % 2 else tunic, None, 4, 0.4)
        body.spike(Vector((0, 0.27, 0)) + d * 0.06, Vector((0, 0.21, 0)) + d * 0.16, 0.048, red if k % 2 else trim, None, 4, 0.4)
    body.torus((0, 0.03, 0), (0, 1, 0), 0.140, 0.020, brown, 14, 5)
    body.box((0, 0.03, 0.145), (0.055, 0.050, 0.02), gold)
    head = Model("elfHead")  # Ursprung am Hals
    head.ball((0, 0.115, 0.0), (0.125, 0.125, 0.118), skin, 12, 9)
    head.ball((0, 0.10, 0.118), (0.022, 0.020, 0.024), mix(skin, red, 0.35), 7, 5)
    head.tube([(-0.045, 0.062, 0.100), (0, 0.048, 0.112), (0.045, 0.062, 0.100)], 0.008, (0.62, 0.20, 0.20), 4)
    for s in SIDES:
        head.spike((s * 0.110, 0.115, 0.0), (s * 0.255, 0.185, -0.03), 0.042, skin, mix(skin, red, 0.3), 5, 0.45)
        head.ball((s * 0.047, 0.135, 0.106), (0.022, 0.028, 0.012), WHITE, 7, 5)
        head.ball((s * 0.045, 0.133, 0.116), (0.011, 0.017, 0.008), DARK, 6, 4)
        head.ball((s * 0.072, 0.088, 0.096), (0.022, 0.014, 0.010), mix(skin, red, 0.4), 6, 4)
    head.torus((0, 0.185, -0.005), (0, 1, 0.12), 0.118, 0.030, trim, 14, 6)
    head.loft([((0, 0.19, -0.005), 0.120, 0.115, red), ((0, 0.29, -0.02), 0.085, 0.080, red), ((0.02, 0.38, -0.06), 0.050, 0.048, red), ((0.05, 0.42, -0.14), 0.024, 0.024, red), ((0.06, 0.39, -0.20), 0.010, 0.010, red)], 10)
    head.ball((0.062, 0.375, -0.215), 0.034, trim, 8, 6)
    arm = Model("elfArm")  # .26 lang nach -y, Hand am Ende
    arm.loft([((0, 0.02, 0), 0.040, 0.040, tunic), ((0, -0.10, 0), 0.036, 0.036, tunic), ((0, -0.19, 0), 0.044, 0.044, tunic), ((0, -0.20, 0), 0.046, 0.046, trim), ((0, -0.225, 0), 0.040, 0.040, trim)], 8)
    arm.ball((0, -0.25, 0), (0.034, 0.040, 0.034), red, 8, 5)
    leg = Model("elfLeg")  # Huefte bis Sohle, .34 lang
    leg.loft([((0, 0.02, 0), 0.050, 0.050, trim), ((0, -0.08, 0), 0.044, 0.044, red), ((0, -0.16, 0), 0.042, 0.042, trim), ((0, -0.24, 0), 0.040, 0.040, red), ((0, -0.29, 0), 0.050, 0.050, brown)], 8)
    leg.loft([((0, -0.305, -0.05), 0.040, 0.034, brown), ((0, -0.300, 0.04), 0.046, 0.038, brown), ((0, -0.305, 0.12), 0.030, 0.026, brown), ((0, -0.265, 0.165), 0.016, 0.016, brown), ((0, -0.225, 0.145), 0.008, 0.008, brown)], 8)
    leg.ball((0, -0.215, 0.140), 0.017, gold, 6, 5)

    # Rechter Feenfluegel, Ansatz im Ursprung, zeigt nach +x. Das Spiel spiegelt ihn und laesst ihn schlagen
    wing = Model("elfWing", 0.05)
    pearl, rim, vein = (0.38, 0.78, 0.96), (0.96, 0.42, 0.80), (0.98, 0.90, 0.55)
    wing.sheet([(0, 0.02, 0), (0.10, 0.17, -0.01), (0.23, 0.34, -0.025), (0.37, 0.41, -0.035), (0.44, 0.33, -0.035), (0.40, 0.19, -0.025), (0.24, 0.05, -0.010), (0.07, -0.005, 0)], pearl, 0.008, 2, rim)
    wing.sheet([(0, 0.0, -0.006), (0.09, 0.0, -0.012), (0.23, -0.02, -0.024), (0.31, -0.12, -0.034), (0.27, -0.23, -0.034), (0.16, -0.22, -0.024), (0.06, -0.10, -0.012)], pearl, 0.008, 2, rim)
    for tip in ((0.36, 0.36), (0.38, 0.24), (0.27, 0.34)):
        wing.tube([(0.01, 0.01, 0.004), (tip[0] * 0.5, tip[1] * 0.55, -0.004), (tip[0], tip[1], -0.022)], 0.006, vein, 4)
    for tip in ((0.27, -0.12), (0.20, -0.19)):
        wing.tube([(0.01, 0.0, 0.002), (tip[0] * 0.5, tip[1] * 0.4, -0.006), (tip[0], tip[1], -0.022)], 0.005, vein, 4)

    brick, dark, iron = (0.68, 0.32, 0.24), (0.44, 0.20, 0.17), (0.22, 0.24, 0.30)
    hearth = Model("elfHearth")  # Boden bei y = 0, nach vorne und hinten offen, Tragestangen entlang z
    hearth.box((0, 0.05, 0), (0.86, 0.10, 0.62), iron)
    for row in range(5):
        for s in SIDES:
            for k in range(3):
                z = -0.20 + 0.20 * k + (0.05 if row % 2 else -0.03)
                hearth.box((s * 0.355, 0.155 + 0.105 * row, max(-0.215, min(0.215, z))), (0.15, 0.095, 0.185), brick if (row + k) % 3 else dark)
    for k in range(7):  # Bogen
        a = PI * k / 6
        for z in (-0.21, 0.0, 0.21):
            hearth.box((-0.31 * math.cos(a), 0.60 + 0.17 * math.sin(a), z), (0.155, 0.10, 0.20), brick if k % 2 else dark, (0, 0, a - PI / 2))
    hearth.box((0, 0.845, 0), (0.92, 0.06, 0.66), (0.50, 0.32, 0.20))
    hearth.box((0, 0.97, 0), (0.30, 0.20, 0.30), brick, taper=0.86)
    hearth.box((0, 1.085, 0), (0.33, 0.045, 0.33), iron)
    for s in SIDES:
        hearth.tube([(s * 0.47, 0.36, -1.02), (s * 0.47, 0.36, 1.02)], 0.026, (0.60, 0.40, 0.24), 7)
        for z in (-0.24, 0.24):
            hearth.torus((s * 0.465, 0.36, z), (0, 0, 1), 0.040, 0.013, BRASS, 10, 4)
        for z in (-1.02, 1.02):
            hearth.ball((s * 0.47, 0.36, z), 0.036, BRASS, 8, 5)
    for k in range(4):  # Holzscheite
        hearth.tube([(-0.16 + 0.02 * k, 0.125 + 0.03 * (k % 2), -0.17 + 0.11 * k), (0.17 - 0.03 * k, 0.135, -0.10 + 0.07 * k)], 0.030, brown, 6)

    coal, flame, hot = (0.96, 0.30, 0.08), (1.0, 0.55, 0.10), HOT
    phant = Model("emberPhant", 0.08)  # Feuerelefant im Sitzen, Ursprung zwischen den Fuessen, .42 hoch
    glow = lambda d: hot if d.y > 0.55 else (flame if d.y > -0.1 else coal)
    phant.ball((0, 0.145, -0.03), (0.115, 0.130, 0.130), glow, 11, 8)
    phant.ball((0, 0.285, 0.055), (0.090, 0.090, 0.088), glow, 11, 8)
    for s in SIDES:
        phant.loft([((s * 0.065, 0.10, 0.06), 0.045, 0.045, coal), ((s * 0.075, 0.05, 0.13), 0.042, 0.042, flame), ((s * 0.078, 0.045, 0.19), 0.046, 0.046, coal)], 8)
        phant.loft([((s * 0.075, 0.20, 0.04), 0.036, 0.036, coal), ((s * 0.095, 0.12, 0.09), 0.032, 0.032, flame), ((s * 0.092, 0.08, 0.11), 0.038, 0.038, coal)], 8)
        phant.ball((s * 0.040, 0.310, 0.130), (0.017, 0.021, 0.012), DARK, 7, 5)
        phant.ball((s * 0.036, 0.317, 0.140), (0.006, 0.007, 0.005), WHITE, 5, 4)
        phant.spike((s * 0.040, 0.250, 0.125), (s * 0.062, 0.215, 0.205), 0.016, WHITE, WHITE, 5)
    for k in range(7):  # Flammenkamm
        z = 0.10 - 0.045 * k
        phant.spike((0, 0.345 - max(0, k - 2) * 0.038, z), (0.02 * (-1) ** k, 0.455 - max(0, k - 2) * 0.034, z - 0.05), 0.034, flame, hot, 4, 0.5)
    phant.spike((0, 0.13, -0.15), (0, 0.24, -0.25), 0.020, coal, hot, 4)
    ear = Model("emberEar", 0.06)  # rechtes Ohr, Ansatz im Ursprung, zeigt nach +x
    ear.sheet([(0, 0.05, 0), (0.07, 0.085, -0.01), (0.135, 0.05, -0.02), (0.14, -0.025, -0.02), (0.085, -0.085, -0.01), (0.015, -0.055, 0)], flame, 0.010, 2, hot)
    trunk = Model("emberTrunk", 0.06)  # ein Glied des Ruessels nach +z, .055 lang
    trunk.loft([((0, 0, 0), 0.030, 0.030, flame), ((0, 0, 0.03), 0.027, 0.027, coal), ((0, 0, 0.058), 0.024, 0.024, flame)], 8)
    fire = Model("emberFlame", 0.05)  # Flammenzunge, Hoehe 1, Fuss im Ursprung
    fire.loft([((0, 0, 0), 0.16, 0.16, coal), ((0.02, 0.25, 0), 0.24, 0.22, coal), ((-0.03, 0.55, 0.02), 0.15, 0.14, flame), ((0.03, 0.80, 0), 0.07, 0.07, hot), ((0, 1.0, 0), 0.008, 0.008, hot)], 7)


robot_arm()
carrier()
treasures()
elves()
args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
target = args[0] if args else os.path.join(HERE, "..", "Unity", "Assets", "Resources", "SagaModels.bytes")
lumen.save(target, [m.build() for m in models])
