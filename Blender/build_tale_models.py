"""Baut die Modelle der Diamantsuche ab dem Troll: Unity/Assets/Resources/TaleModels.bytes.

blender --background --factory-startup --python-exit-code 3 --python Blender/build_tale_models.py
Optional hinter "--": anderer Zielpfad.

Werkzeuge und Farben kommen aus den Köpfen der anderen Skripte. Verwendet werden die Teile hier:
  invent*, brain*, part*, flask*    Creatures/Fernlicht.Inventor.cs
  apeFlower                         Story/Fernlicht.ApeJungle.cs
  mag*, rav*, apo*, bufHolster      Creatures/Fernlicht.KnightRendering.cs und Creatures/Fernlicht.Apothecary.cs
  ufoLid*                           Story/Fernlicht.GorillaUfo.cs
  troll*, slimeDrop                 Creatures/Fernlicht.Troll.cs
  turt*, magHorse, magCoil          Player/Fernlicht.TurtleShield.cs
  part*, flask*, inventScreen, taleDiamond    Story/Fernlicht.DiamondCraft.cs
  boatRotor, shipGun                Player/Fernlicht.JumpBoots.cs und Story/Fernlicht.Gunners.cs
"""
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
source = open(os.path.join(HERE, "build_story_models.py"), encoding="utf-8").read()
exec(compile(source.split("# ---------------------------------------------------------------- Himmel und Drachen")[0], os.path.join(HERE, "build_story_models.py"), "exec"))


def borrow(script, name):
    """Holt eine Modellfunktion aus einem anderen Skript, ohne dessen übrige Modelle zu bauen."""
    text = open(os.path.join(HERE, script), encoding="utf-8").read()
    body = re.search(r"^def %s\(.*?(?=^\S)" % name, text, re.S | re.M).group(0)
    exec(compile(body, os.path.join(HERE, script), "exec"), globals())
    return globals()[name]


def reshape(model, change):
    """Verformt ein fertiges Modell Punkt für Punkt."""
    model.faces = [([Vector(change(p)) for p in points], color) for points, color in model.faces]


# ---------------------------------------------------------------- Erfinder-Affe
def inventor():
    """Der Affe mit dem Seil: dick, schwarzes Fell, offener Schädel mit Glasbehälter."""
    make = borrow("build_creatures.py", "monkey")
    black, coal, skin = (0.10, 0.10, 0.13), (0.055, 0.055, 0.075), (0.80, 0.58, 0.46)
    first = len(models)
    make("invent", black, coal, skin, False)
    for model in models[first:]:
        part = model.name[len("invent"):]
        if part == "Body":  # dicker Bauch, oben schmaler
            reshape(model, lambda p: (p.x * (1.34 + 0.95 * math.exp(-((p.y + 0.05) / 0.15) ** 2)), p.y - 0.035 * math.exp(-((p.y + 0.12) / 0.1) ** 2), p.z * (1.25 + 1.15 * math.exp(-((p.y + 0.05) / 0.15) ** 2) * (p.z > 0))))
        elif part in ("Arm", "Hand", "Leg", "Foot"):
            reshape(model, lambda p: (p.x * 1.5, p.y, p.z * 1.45))
        elif part == "Head":
            reshape(model, lambda p: (p.x * 1.08, p.y, p.z * 1.04))
            rim = (0, 0.262, -0.01)
            model.torus(rim, (0, 1, 0), 0.158, 0.026, BRASS, 20, 6)
            model.torus((0, 0.236, -0.01), (0, 1, 0), 0.168, 0.018, COPPER, 20, 5)
            for k in range(8):
                a = TAU * k / 8
                model.ball((0.176 * math.cos(a), 0.262, -0.01 + 0.176 * math.sin(a)), 0.012, STEEL, 5, 4)
            for s in SIDES:  # Schläuche vom Schädel in den Behälter
                model.tube([(s * 0.185, 0.13, -0.10), (s * 0.245, 0.24, -0.11), (s * 0.225, 0.36, -0.08), (s * 0.165, 0.37, -0.04)], 0.017, COPPER, 6)
                model.ball((s * 0.185, 0.13, -0.10), 0.028, BRASS, 7, 5)
    # Glasglocke: Ursprung wie der Kopf. Die Helligkeit kommt über die UVs, siehe GlassMesh
    glass = Model("brainGlass", 0)
    ring = lambda k, j: Vector((GLASS[j][0] * math.sin(TAU * k / 20), GLASS[j][1], -0.01 + GLASS[j][0] * math.cos(TAU * k / 20)))
    GLASS = [(0.150, 0.265), (0.200, 0.310), (0.228, 0.385), (0.226, 0.460), (0.196, 0.540), (0.142, 0.595), (0.072, 0.625), (0.0, 0.632)]
    for j in range(len(GLASS) - 1):
        for k in range(20):
            quad = [ring(k, j), ring(k + 1, j), ring(k + 1, j + 1), ring(k, j + 1)]
            glass.face(quad if GLASS[j + 1][0] > 0 else quad[:3], WHITE)
    cap = Model("brainCap")  # Deckel, Antenne und Bodensatz
    cap.torus((0, 0.622, -0.01), (0, 1, 0), 0.050, 0.014, BRASS, 14, 5)
    cap.tube([(0, 0.62, -0.01), (0, 0.72, -0.01)], 0.008, STEEL, 5)
    cap.ball((0, 0.735, -0.01), 0.022, HOT, 8, 6)
    lathe(cap, (0, 0.262, -0.01), (0, 1, 0), [(0, 0.150, (0.16, 0.34, 0.36)), (0.012, 0.150, (0.16, 0.34, 0.36)), (0.018, 0.0, (0.16, 0.34, 0.36))], 18)
    # Gehirn, Mitte im Ursprung: zwei Hälften mit Windungen, Kleinhirn und Stamm
    brain = Model("brainMass", 0.05)
    pink, groove = (0.98, 0.58, 0.66), (0.80, 0.34, 0.46)
    for s in SIDES:
        brain.ball((s * 0.066, 0.012, 0.0), (0.078, 0.088, 0.142), pink, 12, 9)
        for k in range(7):
            z = -0.115 + 0.038 * k
            r = math.sqrt(max(0.05, 1 - (z / 0.150) ** 2))
            wave = [(s * (0.010 + 0.132 * r * math.sin(0.25 + 0.42 * j)), 0.014 + 0.092 * r * math.cos(0.25 + 0.42 * j), z + 0.014 * math.sin(j * 2.3 + k * 1.7)) for j in range(6)]
            brain.tube(wave, 0.0175, pink if k % 2 else mix(pink, WHITE, 0.18), 6)
            brain.tube([(p[0] * 0.985, p[1] * 0.985, p[2] + 0.019) for p in wave], 0.008, groove, 4)
    brain.tube([(0, 0.088, 0.10), (0, 0.098, 0), (0, 0.080, -0.11)], 0.010, groove, 5)
    brain.ball((0, -0.052, -0.095), (0.070, 0.040, 0.046), mix(pink, groove, 0.4), 9, 6)
    brain.tube([(0, -0.05, -0.05), (0, -0.115, -0.045), (0.01, -0.150, -0.03)], [0.030, 0.022, 0.010], groove, 7)


# ---------------------------------------------------------------- Gorillaplanet
def ape_flower():
    flower = Model("apeFlower")  # Hibiskus am Ohr der Gorilladamen, Durchmesser etwa .4
    for k in range(5):
        a = TAU * k / 5
        d, n = Vector((math.cos(a), math.sin(a), 0)), Vector((-math.sin(a), math.cos(a), 0))
        double(flower, [(0, 0, 0.02), d * 0.10 + n * 0.09 + Vector((0, 0, 0.05)), d * 0.23 + n * 0.05 + Vector((0, 0, 0.02)), d * 0.23 - n * 0.05 + Vector((0, 0, 0.02)), d * 0.10 - n * 0.09 + Vector((0, 0, 0.05))], (1.0, 0.86, 0.22) if k % 2 else (1.0, 0.76, 0.14))
    flower.tube([(0, 0, 0.02), (0.02, 0.05, 0.13)], 0.014, (1.0, 0.40, 0.20), 5)
    flower.ball((0.02, 0.05, 0.14), 0.026, (1.0, 0.62, 0.20), 6, 5)
    for s in SIDES:
        double(flower, [(0, 0, 0), (s * 0.20, -0.12, -0.02), (s * 0.30, -0.02, 0.0), (s * 0.18, 0.06, 0.01)], (0.28, 0.66, 0.26))


# ---------------------------------------------------------------- Holzburg: Elster, Rabe, Apotheke, Holster, Kuppel
PLATE, CREAM = (0.72, 0.78, 0.86), (0.97, 0.93, 0.84)
SHELL, RUBBER, ORANGE = (0.88, 0.72, 0.08), (0.13, 0.10, 0.03), (0.98, 0.47, 0.06)  # Farben der Atmungskanister
RIM = lambda k, n: Vector((math.sin(TAU * k / n), 0, math.cos(TAU * k / n)))


def bird_shin(name, tone, cloth):
    """Vogelbein statt Stiefel: duenn, geschuppt, drei Zehen nach vorne, eine nach hinten. Sohle bei -.42."""
    shin = Model(name + "Shin")
    shin.loft([((0, 0.03, 0), 0.062, 0.064, cloth), ((0, -0.07, 0), 0.058, 0.060, cloth), ((0, -0.10, 0), 0.030, 0.030, tone), ((0, -0.36, 0), 0.022, 0.022, tone), ((0, -0.40, 0), 0.030, 0.030, tone)], 8)
    for k in range(4):
        shin.torus((0, -0.15 - 0.055 * k, 0), (0, 1, 0), 0.024, 0.007, mix(tone, WHITE, 0.18), 8, 4)
    for a in (-0.55, 0, 0.55, PI):
        d = Vector((math.sin(a), 0, math.cos(a)))
        far = 0.15 if a != PI else 0.09
        shin.tube([(0, -0.395, 0), d * far * 0.6 + Vector((0, -0.390, 0)), d * far + Vector((0, -0.408, 0))], [0.020, 0.017, 0.012], tone, 6)
        shin.spike(d * far + Vector((0, -0.405, 0)), d * (far + 0.055) + Vector((0, -0.418, 0)), 0.012, DARK, DARK, 5)


def magpie():
    """Elster am Hof: schwarz-weiss-blaues Gefieder, dunkles Gewand, die Kapuze verdeckt die Augen."""
    limbs, torso = borrow("build_realm_models.py", "limbs"), borrow("build_realm_models.py", "torso")
    black, white, blue, green = (0.06, 0.07, 0.10), (0.96, 0.97, 1.0), (0.14, 0.36, 0.86), (0.10, 0.52, 0.56)
    robe, lining = (0.13, 0.12, 0.19), (0.24, 0.20, 0.36)
    first = len(models)
    limbs("mag", black, robe, lining, black, None, 0.84, blue)
    models[:] = [m for m in models if not (models.index(m) >= first and m.name in ("magShin", "magFore"))]
    bird_shin("mag", (0.20, 0.20, 0.24), black)
    fore = Model("magFore")  # weiter Aermel, darunter Federfinger in Weiss und Blau
    fore.loft([((0, 0.02, 0), 0.056, 0.058, robe), ((0, -0.12, -0.01), 0.074, 0.084, robe), ((0, -0.20, -0.025), 0.095, 0.115, robe), ((0, -0.215, -0.025), 0.090, 0.110, lining), ((0, -0.19, -0.01), 0.045, 0.050, black)], 10)
    for k in range(5):
        x = (k - 2) * 0.026
        fore.spike((x * 0.7, -0.19, 0.0), (x * 1.5, -0.345 + 0.012 * abs(k - 2), 0.012), 0.024, white if k in (1, 3) else blue, blue if k in (1, 3) else green, 5, 0.45)
    body = torso("magBody", robe, lining, 0.90)
    body.ball((0, 0.30, 0.075), (0.135, 0.20, 0.10), lambda d: white if d.y < 0.55 else black, 12, 9)  # weisse Brust zwischen den Gewandseiten
    for s in SIDES:
        body.loft([((s * 0.085, 0.56, 0.095), 0.040, 0.020, lining), ((s * 0.140, 0.34, 0.150), 0.040, 0.020, lining), ((s * 0.105, 0.06, 0.150), 0.036, 0.018, lining)], 7)
        body.ball((s * 0.205, 0.40, 0.02), (0.050, 0.120, 0.105), lambda d: white if abs(d.y) < 0.5 else blue, 9, 7)  # Fluegelbug
    body.torus((0, 0.03, 0.0), (0, 1, 0), 0.170, 0.024, (0.40, 0.30, 0.16), 16, 5, 0.85)
    body.box((0, 0.03, 0.155), (0.07, 0.055, 0.02), CHROME)
    skirt = Model("magRobe")  # Gewand ab dem Guertel, vorne offen, damit man Beine und Dolche sieht
    row = lambda y, r, k: Vector((r * math.sin(0.62 + (TAU - 1.24) * k / 14), y, r * 0.92 * math.cos(0.62 + (TAU - 1.24) * k / 14))) * 1.0
    rows = [(0.05, 0.168), (-0.16, 0.225), (-0.40, 0.275), (-0.60, 0.315), (-0.68, 0.325)]
    for i, ((y0, r0), (y1, r1)) in enumerate(zip(rows, rows[1:])):
        for k in range(14):
            fold = lambda j, r: r * (1 + 0.05 * (-1) ** j)
            a, b, c, d = row(y0, fold(k, r0), k), row(y0, fold(k + 1, r0), k + 1), row(y1, fold(k + 1, r1), k + 1), row(y1, fold(k, r1), k)
            for v in (a, b, c, d):
                v.y -= 0.0
            double(skirt, [a, b, c, d], lining if i == 3 else (robe if k % 2 else mix(robe, lining, 0.35)))
    head = Model("magHead")
    head.loft([((0, -0.05, 0), 0.070, 0.070, black), ((0, 0.05, 0.0), 0.075, 0.080, black)], 10)
    head.ball((0, 0.135, 0.015), (0.112, 0.115, 0.125), black, 13, 9)
    # Schnabel: lang, leicht gebogen, Ober- und Unterteil
    beak = (0.17, 0.17, 0.21)
    head.loft([((0, 0.120, 0.105), 0.050, 0.036, beak), ((0, 0.118, 0.210), 0.036, 0.028, beak), ((0, 0.100, 0.305), 0.018, 0.016, mix(beak, WHITE, 0.15)), ((0, 0.075, 0.355), 0.004, 0.004, DARK)], 10)
    head.loft([((0, 0.082, 0.105), 0.040, 0.020, mix(beak, WHITE, 0.10)), ((0, 0.078, 0.200), 0.026, 0.015, mix(beak, WHITE, 0.10)), ((0, 0.070, 0.300), 0.006, 0.005, beak)], 8)
    for s in SIDES:
        head.tube([(s * 0.050, 0.098, 0.115), (s * 0.034, 0.096, 0.21), (s * 0.010, 0.082, 0.318)], [0.004, 0.004, 0.002], DARK, 4)
        head.ball((s * 0.022, 0.138, 0.175), (0.006, 0.005, 0.014), DARK, 5, 4)
    # Kapuze: vorne tief ins Gesicht gezogen, hinten eine Spitze. Ihr Rand liegt vor und unter den Augen
    shape = [(-0.215, 0.120, 0.022, 0.030), (-0.150, 0.150, 0.100, 0.115), (-0.050, 0.155, 0.142, 0.150), (0.050, 0.170, 0.150, 0.140), (0.130, 0.205, 0.138, 0.098), (0.172, 0.215, 0.118, 0.066)]
    head.loft([((0, y, z), rx, ry, robe) for z, y, rx, ry in shape], 14, None, 0, False, lambda i, k, h, c: mix(robe, lining, 0.35) if k % 2 else robe)
    head.loft([((0, 0.215, 0.172), 0.118, 0.066, lining), ((0, 0.205, 0.182), 0.106, 0.052, lining), ((0, 0.200, 0.120), 0.095, 0.045, black)], 14, None, 0, False)
    head.spike((0, 0.115, -0.20), (0, 0.02, -0.315), 0.055, robe, lining, 6)
    head.loft([((0, 0.075, -0.03), 0.150, 0.140, robe), ((0, 0.005, -0.015), 0.150, 0.145, robe), ((0, -0.055, -0.005), 0.215, 0.165, robe), ((0, -0.075, -0.005), 0.215, 0.165, lining)], 14, None, 0, False)
    tail = Model("magTail")  # langer Stufenschwanz nach -z, schillert blau und gruen
    for k in range(7):
        x, long = (k - 3) * 0.030, 0.78 - 0.13 * abs(k - 3)
        tone = (blue, green, (0.30, 0.22, 0.62))[k % 3]
        double(tail, [(x * 0.5 - 0.020, -0.004 * abs(k - 3), -0.02), (x * 0.5 + 0.020, -0.004 * abs(k - 3), -0.02), (x * 1.7 + 0.032, -0.01 * abs(k - 3), -long * 0.8), (x * 1.8, -0.01 * abs(k - 3), -long), (x * 1.7 - 0.032, -0.01 * abs(k - 3), -long * 0.8)], tone)
        tail.tube([(x * 0.5, 0.004, -0.02), (x * 1.75, 0.0, -long * 0.94)], 0.006, black, 4)
    dagger = Model("magDagger")  # kleiner Dolch in der Scheide, aussen am Schenkel: Ursprung Huefte, +x aussen
    dagger.torus((0, -0.17, 0), (0, 1, 0), 0.094, 0.011, (0.40, 0.26, 0.15), 12, 4)
    dagger.loft([((0.100, -0.110, 0.01), 0.013, 0.026, (0.30, 0.18, 0.12)), ((0.104, -0.24, 0.01), 0.012, 0.022, (0.30, 0.18, 0.12)), ((0.104, -0.31, 0.01), 0.004, 0.006, CHROME)], 7)
    dagger.box((0.100, -0.100, 0.01), (0.022, 0.016, 0.080), GOLD)
    dagger.tube([(0.099, -0.095, 0.01), (0.096, -0.020, 0.01)], 0.012, DARK, 6)
    dagger.ball((0.095, -0.008, 0.01), 0.017, blue, 7, 5)


def raven():
    """Apotheker: zweibeiniger Rabe mit Monokel und weissem Kittel."""
    limbs, torso = borrow("build_realm_models.py", "limbs"), borrow("build_realm_models.py", "torso")
    black, gloss, coat, fold = (0.07, 0.07, 0.09), (0.17, 0.16, 0.27), (0.93, 0.94, 0.92), (0.78, 0.82, 0.82)
    first = len(models)
    limbs("rav", black, coat, fold, black, None, 0.92, gloss)
    models[:] = [m for m in models if not (models.index(m) >= first and m.name == "ravShin")]
    bird_shin("rav", (0.24, 0.23, 0.25), black)
    body = torso("ravBody", coat, fold, 0.98, 1.12)
    body.ball((0, 0.33, 0.085), (0.105, 0.21, 0.100), (0.24, 0.42, 0.34), 11, 8)  # Weste
    for s in SIDES:  # Revers, Taschen, Kittelschoesse
        body.face([(s * 0.03, 0.58, 0.115), (s * 0.125, 0.55, 0.120), (s * 0.145, 0.36, 0.182), (s * 0.075, 0.30, 0.190)], fold)
        body.box((s * 0.125, 0.10, 0.150), (0.085, 0.075, 0.018), fold)
    for k in range(4):
        body.ball((0, 0.16 + 0.085 * k, 0.186 - 0.012 * k), 0.012, BRASS, 6, 4)
    body.tube([(0.115, 0.13, 0.165), (0.118, 0.21, 0.170)], 0.010, (0.30, 0.86, 0.60), 6)  # Reagenzglas in der Tasche
    body.tube([(0.145, 0.13, 0.160), (0.148, 0.20, 0.165)], 0.010, (0.96, 0.44, 0.60), 6)
    row = lambda y, r, k: Vector((r * math.sin(0.40 + (TAU - 0.80) * k / 14), y, r * 0.9 * math.cos(0.40 + (TAU - 0.80) * k / 14)))
    for (y0, r0), (y1, r1) in zip([(0.02, 0.182), (-0.20, 0.215), (-0.46, 0.250)], [(-0.20, 0.215), (-0.46, 0.250), (-0.50, 0.252)]):
        for k in range(14):
            double(body, [row(y0, r0, k), row(y0, r0, k + 1), row(y1, r1, k + 1), row(y1, r1, k)], coat if k % 2 and y1 > -0.48 else fold)
    head = Model("ravHead")
    head.loft([((0, -0.06, 0), 0.080, 0.078, black), ((0, 0.04, 0.0), 0.088, 0.092, black)], 10)
    head.ball((0, 0.140, 0.010), (0.122, 0.122, 0.135), lambda d: gloss if d.y > 0.55 else black, 13, 9)
    for k in range(9):  # struppige Kehle
        a = -1.2 + 2.4 * k / 8
        head.spike((0.085 * math.sin(a), 0.055, 0.075 * math.cos(a)), (0.125 * math.sin(a), -0.075, 0.135 * math.cos(a)), 0.030, black if k % 2 else gloss, gloss, 4, 0.5)
    for k in range(4):  # Schopf
        head.spike((0, 0.245, 0.03 - 0.05 * k), (0.012 * (-1) ** k, 0.305 - 0.02 * k, -0.045 - 0.055 * k), 0.028, black, gloss, 4, 0.5)
    horn = (0.22, 0.21, 0.23)
    head.loft([((0, 0.140, 0.105), 0.058, 0.052, black), ((0, 0.138, 0.195), 0.046, 0.044, horn), ((0, 0.120, 0.285), 0.028, 0.030, horn), ((0, 0.082, 0.345), 0.006, 0.008, DARK)], 10)
    head.loft([((0, 0.085, 0.105), 0.046, 0.024, horn), ((0, 0.080, 0.200), 0.034, 0.019, horn), ((0, 0.076, 0.290), 0.008, 0.007, DARK)], 8)
    for s in SIDES:
        head.eye((s * 0.078, 0.172, 0.098), 0.030, (0.95, 0.72, 0.20), (0.4, 0.0, 1), True)
        head.tube([(s * 0.050, 0.204, 0.128), (s * 0.090, 0.212, 0.108), (s * 0.116, 0.196, 0.066)], [0.008, 0.011, 0.005], gloss, 5)
    # Monokel am rechten Auge mit Kette zum Kittel
    head.torus((0.086, 0.170, 0.126), (0.42, 0.0, 1), 0.044, 0.0075, GOLD, 16, 5)
    head.tube([(0.128, 0.160, 0.112), (0.160, 0.05, 0.10), (0.150, -0.06, 0.12)], 0.0035, GOLD, 4)
    head.ball((0.074, 0.186, 0.142), (0.010, 0.012, 0.003), WHITE, 5, 4)
    tail = Model("ravTail")
    for k in range(5):
        x = (k - 2) * 0.045
        double(tail, [(x * 0.4 - 0.022, 0, 0), (x * 0.4 + 0.022, 0, 0), (x + 0.036, -0.01, -0.28), (x, -0.012, -0.36 + 0.02 * abs(k - 2)), (x - 0.036, -0.01, -0.28)], black if k % 2 else gloss)


def flask(model, c, kind, liquid, size=1.0):
    """Glasgefaess mit farbiger Fluessigkeit. kind: 0 Erlenmeyer, 1 Rundkolben, 2 Reagenzglas, 3 Tropfen, 4 Wuerfel."""
    glass, foam = (0.80, 0.94, 0.96), mix(liquid, WHITE, 0.45)
    profile = [
        [(0, 0, liquid), (0.004, 0.085, liquid), (0.10, 0.048, liquid), (0.105, 0.046, foam), (0.115, 0.043, glass), (0.17, 0.022, glass), (0.23, 0.022, glass), (0.235, 0.032, WHITE), (0.245, 0.030, WHITE), (0.245, 0, DARK)],
        [(0, 0, liquid), (0.012, 0.045, liquid), (0.050, 0.080, liquid), (0.085, 0.082, foam), (0.095, 0.080, glass), (0.135, 0.050, glass), (0.155, 0.022, glass), (0.23, 0.022, glass), (0.235, 0.031, WHITE), (0.245, 0, DARK)],
        [(0, 0, liquid), (0.010, 0.020, liquid), (0.03, 0.028, liquid), (0.15, 0.028, foam), (0.16, 0.028, glass), (0.255, 0.028, glass), (0.26, 0.036, WHITE), (0.27, 0.034, WHITE), (0.27, 0, DARK)],
        [(0, 0, liquid), (0.004, 0.030, BRASS), (0.020, 0.018, BRASS), (0.045, 0.050, liquid), (0.095, 0.062, liquid), (0.13, 0.050, foam), (0.14, 0.046, glass), (0.21, 0.015, glass), (0.26, 0.014, glass), (0.265, 0.022, WHITE), (0.275, 0, DARK)],
    ]
    if kind == 4:
        model.box(Vector(c) + Vector((0, 0.05 * size, 0)), (0.12 * size, 0.10 * size, 0.12 * size), liquid)
        model.box(Vector(c) + Vector((0, 0.115 * size, 0)), (0.12 * size, 0.03 * size, 0.12 * size), glass, taper=0.8)
        lathe(model, Vector(c) + Vector((0, 0.13 * size, 0)), (0, 1, 0), [(0, 0.026 * size, glass), (0.06 * size, 0.026 * size, glass), (0.065 * size, 0.034 * size, WHITE), (0.075 * size, 0, DARK)], 9)
        return
    lathe(model, c, (0, 1, 0), [(y * size, r * size, tone) for y, r, tone in profile[kind]], 12)
    model.ball(Vector(c) + Vector((-0.035 * size, 0.07 * size, 0.045 * size)), (0.006 * size, 0.022 * size, 0.004 * size), WHITE, 5, 4)


LIQUIDS = [(1.0, 0.24, 0.56), (0.30, 0.96, 0.36), (1.0, 0.56, 0.12), (0.24, 0.62, 1.0), (0.76, 0.36, 1.0), (1.0, 0.90, 0.22)]


def apothecary():
    wood, dark, leaf = (0.56, 0.37, 0.22), (0.38, 0.24, 0.15), (0.34, 0.58, 0.30)
    stall = Model("apoStall")  # 2.8 breit, 1.5 tief, Tresen vorne (+z), Regal hinten
    stall.box((0, 0.48, 0.42), (2.6, 0.94, 0.46), wood)
    stall.box((0, 0.98, 0.42), (2.8, 0.08, 0.62), dark)
    for k in range(7):
        stall.box((-1.14 + 0.38 * k, 0.48, 0.66), (0.33, 0.78, 0.03), mix(wood, dark, 0.35 * (k % 2)))
    for s in SIDES:
        for z in (0.62, -0.66):
            stall.tube([(s * 1.34, 0, z), (s * 1.34, 2.55 if z < 0 else 2.25, z)], 0.055, dark, 7)
        stall.box((s * 1.34, 1.3, -0.02), (0.05, 0.07, 1.3), wood)
        # Kraeuterbuendel
        for j in range(3):
            c = Vector((s * (0.55 + 0.28 * j), 2.10 - 0.02 * j, 0.56))
            for q in range(6):
                stall.spike(c, c + Vector((0.09 * math.sin(q * 1.05), -0.30, 0.09 * math.cos(q * 1.05))), 0.030, (leaf, (0.62, 0.44, 0.74), (0.86, 0.74, 0.34))[j], leaf, 4, 0.4)
            stall.torus(c + Vector((0, -0.04, 0)), (0, 1, 0), 0.030, 0.010, CREAM, 8, 4)
    # Regal mit Kolben
    stall.box((0, 1.15, -0.68), (2.6, 2.3, 0.05), mix(wood, dark, 0.5))
    for i, y in enumerate((0.95, 1.38, 1.81)):
        stall.box((0, y, -0.55), (2.6, 0.05, 0.28), dark)
        for k in range(8):
            flask(stall, (-1.12 + 0.32 * k + 0.03 * (i % 2), y + 0.025, -0.54), (k * 3 + i) % 5, LIQUIDS[(k + 2 * i) % 6], 1.12)
    # Markise, gruen und creme gestreift, mit Bogenrand
    for k in range(10):
        x0, x1 = -1.55 + 0.31 * k, -1.24 + 0.31 * k
        tone = CREAM if k % 2 else (0.20, 0.52, 0.42)
        double(stall, [(x0, 2.62, -0.78), (x1, 2.62, -0.78), (x1, 2.22, 0.92), (x0, 2.22, 0.92)], tone)
        double(stall, [(x0, 2.22, 0.92), (x1, 2.22, 0.92), (x1 - 0.03, 2.07, 0.93), ((x0 + x1) / 2, 2.00, 0.93), (x0 + 0.03, 2.07, 0.93)], tone)
    # Auf dem Tresen: Moerser, Waage, Kolben, Buch
    lathe(stall, (-0.95, 1.02, 0.44), (0, 1, 0), [(0, 0.09, BRASS), (0.02, 0.06, BRASS), (0.05, 0.07, BRASS), (0.17, 0.12, BRASS), (0.17, 0.10, DARK), (0.09, 0, DARK)], 12)
    stall.tube([(-0.95, 1.11, 0.44), (-0.82, 1.32, 0.40)], [0.030, 0.018], CREAM, 7)
    stall.tube([(0.95, 1.02, 0.40), (0.95, 1.40, 0.40)], 0.014, BRASS, 6)
    stall.tube([(0.75, 1.36, 0.40), (1.15, 1.40, 0.40)], 0.011, BRASS, 6)
    for x, y in ((0.75, 1.20), (1.15, 1.24)):
        stall.tube([(x, y + 0.16, 0.40), (x, y, 0.40)], 0.004, BRASS, 4)
        lathe(stall, (x, y - 0.02, 0.40), (0, 1, 0), [(0, 0.02, BRASS), (0.03, 0.085, GOLD), (0.03, 0, BRASS)], 10)
    for k, x in enumerate((-0.48, -0.26, 0.42)):
        flask(stall, (x, 1.02, 0.50 - 0.06 * k), (1, 0, 3)[k], LIQUIDS[(k * 2 + 1) % 6], 1.25)
    stall.box((0.08, 1.045, 0.46), (0.34, 0.04, 0.24), (0.62, 0.18, 0.20), (0, 0.3, 0))
    stall.box((0.08, 1.070, 0.46), (0.31, 0.02, 0.21), CREAM, (0, 0.3, 0))
    # Schild: gruenes Kreuz an einem Arm
    stall.tube([(1.34, 2.36, 0.62), (1.34, 2.44, 1.05)], 0.024, DARK, 6)
    stall.box((1.34, 2.18, 1.00), (0.06, 0.42, 0.14), (0.24, 0.94, 0.56))
    stall.box((1.34, 2.18, 1.00), (0.06, 0.14, 0.42), (0.24, 0.94, 0.56))

    core = Model("apoReactor")  # Atmungskanister als Kernreaktor, 1.75 hoch, Dampfrohre bei (+-.62, 1.52, 0) und (0, 1.30, -.62)
    lathe(core, (0, 0, 0), (0, 1, 0), [(0, 0, RUBBER), (0, 0.66, RUBBER), (0.10, 0.66, RUBBER), (0.13, 0.60, ORANGE), (0.20, 0.60, ORANGE), (0.22, 0.52, SHELL)], 22)
    tower = [(0.22 + 1.36 * k / 9, 0.52 - 0.21 * math.sin(PI * min(1, k / 8.0) * 0.62) + (0.05 if k == 9 else 0)) for k in range(10)]
    lathe(core, (0, 0, 0), (0, 1, 0), [(y, r, SHELL if k % 3 else (0.98, 0.87, 0.31)) for k, (y, r) in enumerate(tower)] + [(1.60, 0.40, ORANGE), (1.68, 0.40, ORANGE), (1.68, 0.29, RUBBER), (1.45, 0.25, HOT), (1.45, 0, HOT)], 22)
    for y, r in ((0.52, 0.465), (0.98, 0.345), (1.36, 0.335)):
        core.torus((0, y, 0), (0, 1, 0), r, 0.030, RUBBER, 22, 6)
        for k in range(10):
            core.ball(RIM(k, 10) * (r + 0.024) + Vector((0, y, 0)), 0.017, (0.98, 0.87, 0.31), 5, 4)
    for k in range(8):  # Brennstaebe im Sichtfenster ringsum
        d = RIM(k + 0.5, 8)
        core.tube([d * 0.43 + Vector((0, 0.60, 0)), d * 0.385 + Vector((0, 0.90, 0))], 0.045, GLOW if k % 2 else HOT, 7)
        core.torus(d * 0.44 + Vector((0, 0.60, 0)), (0, 1, 0), 0.050, 0.014, ORANGE, 9, 4)
    # Warnzeichen: drei Fluegel um einen Punkt
    core.ball((0, 1.17, 0.335), (0.115, 0.115, 0.022), (0.99, 0.86, 0.12), 14, 6)
    core.ball((0, 1.17, 0.352), (0.022, 0.022, 0.012), RUBBER, 8, 5)
    for k in range(3):
        a = PI / 2 + TAU * k / 3
        p = lambda r, w: (r * math.cos(a + w), 1.17 + r * math.sin(a + w), 0.364)
        core.face([p(0.035, -0.45), p(0.092, -0.50), p(0.096, 0), p(0.092, 0.50), p(0.035, 0.45)], RUBBER)
    for s in SIDES:  # Dampfrohre mit Ventilraedern
        core.tube([(s * 0.42, 0.36, 0), (s * 0.66, 0.42, 0), (s * 0.70, 0.75, 0), (s * 0.62, 1.10, 0), (s * 0.62, 1.44, 0)], 0.062, (0.93, 0.87, 0.61), 9)
        lathe(core, (s * 0.62, 1.42, 0), (0, 1, 0), [(0, 0.062, ORANGE), (0.02, 0.086, ORANGE), (0.10, 0.092, ORANGE), (0.10, 0.058, RUBBER), (0.02, 0, RUBBER)], 11)
        core.torus((s * 0.745, 0.72, 0.06), (0.3 * s, 0, 1), 0.085, 0.014, (0.96, 0.25, 0.07), 12, 5)
        for k in range(4):
            a = TAU * k / 4
            core.tube([(s * 0.745, 0.72, 0.06), (s * 0.745 + 0.08 * math.cos(a), 0.72 + 0.08 * math.sin(a), 0.06)], 0.008, (0.96, 0.25, 0.07), 4)
    core.tube([(0, 0.34, -0.42), (0, 0.44, -0.66), (0, 0.95, -0.62), (0, 1.24, -0.62)], 0.062, (0.93, 0.87, 0.61), 9)
    lathe(core, (0, 1.20, -0.62), (0, 1, 0), [(0, 0.062, ORANGE), (0.02, 0.086, ORANGE), (0.10, 0.092, ORANGE), (0.10, 0.058, RUBBER), (0.02, 0, RUBBER)], 11)
    # Druckanzeige vorne
    core.port((0.0, 0.40, 0.52), (0, 0.2, 1), 0.085, (0.93, 0.87, 0.61), BRASS, 14, 5)
    core.tube([(0, 0.40, 0.565), (0.045, 0.445, 0.560)], 0.007, (0.96, 0.25, 0.07), 4)


def holster():
    leather, dark = (0.55, 0.31, 0.16), (0.30, 0.17, 0.10)
    pouch = Model("bufHolster")  # am Oberschenkel, Ursprung Huefte, aussen +x, der Revolver steckt bei (.200, -.06, .02)
    pouch.torus((0, -0.045, 0), (0.10, 1, 0), 0.172, 0.026, dark, 16, 5)
    pouch.torus((0, -0.255, 0), (0, 1, 0), 0.146, 0.016, dark, 14, 4)
    pouch.box((0.155, -0.250, 0.06), (0.02, 0.05, 0.05), GOLD, (0, 1.2, 0))
    lathe(pouch, (0.200, -0.05, 0.015), (0.02, -1, -0.05), [(-0.01, 0.030, dark), (0.0, 0.066, mix(leather, WHITE, 0.15)), (0.03, 0.062, leather), (0.20, 0.046, leather), (0.27, 0.030, leather), (0.285, 0.034, GOLD), (0.30, 0, GOLD)], 11)
    pouch.box((0.185, -0.025, 0.015), (0.03, 0.13, 0.075), leather)
    for k in range(4):
        pouch.ball((0.262 - 0.004 * k, -0.075 - 0.045 * k, 0.015), 0.010, GOLD, 6, 4)
    for k in range(6):  # Patronen im Guertel
        a = 0.35 + 0.42 * k
        pouch.tube([(0.196 * math.cos(a) * 0.98, -0.075, 0.196 * math.sin(a)), (0.196 * math.cos(a) * 0.98, -0.018, 0.196 * math.sin(a))], 0.011, BRASS, 5)


def ufo_lid():
    """Klappe der UFO-Kuppel, rechte Haelfte. Ursprung im Scharnier bei (1.17, 1.95, 0) der Kuppel."""
    dome = lambda a, b: Vector((2.1 * math.cos(b) * math.cos(a) - 1.17, 2.35 * math.sin(b) - 1.95, 2.1 * math.cos(b) * math.sin(a)))
    glass, frame = Model("ufoLidGlass", 0), Model("ufoLidFrame")
    low, top = 0.98, PI / 2
    for i in range(12):
        for j in range(5):
            a, b = -PI / 2 + PI * i / 12, -PI / 2 + PI * (i + 1) / 12
            c, d = low + (top - low) * j / 5, low + (top - low) * (j + 1) / 5
            quad = [dome(a, c), dome(b, c), dome(b, d), dome(a, d)]
            glass.face(quad if j < 4 else quad[:3], WHITE)
    rim = lambda a: dome(a, low) + Vector((0, 0.05, 0))
    frame.tube([rim(-PI / 2 + PI * k / 12) for k in range(13)], 0.050, GOLD, 6)
    frame.tube([dome(-PI / 2, low + (top - low) * k / 5) for k in range(6)] + [dome(PI / 2, top - (top - low) * k / 5) for k in range(6)], 0.040, GOLD, 6)
    for a in (-0.7, 0.7):
        frame.tube([dome(a, low + (top - low) * k / 5) for k in range(6)], 0.032, BRASS, 5)
    frame.tube([(0.06, 0, -0.24), (0.06, 0, 0.24)], 0.085, STEEL, 9)
    frame.box((-1.12, 0.42, 0.0), (0.10, 0.06, 0.20), GLOW)


# ---------------------------------------------------------------- Troll am Lagerfeuer
def troll():
    limbs = borrow("build_realm_models.py", "limbs")
    skin, moss, belly = (0.13, 0.30, 0.15), (0.22, 0.42, 0.16), (0.30, 0.44, 0.24)
    plate, rust = (0.44, 0.44, 0.46), (0.56, 0.32, 0.18)
    first = len(models)
    limbs("troll", skin, skin, moss, skin, None, 1.62, moss)
    models[:] = [m for m in models if not (models.index(m) >= first and m.name == "trollShin")]
    shin = Model("trollShin")  # nackter, breiter Fuss mit dicken Zehen
    shin.loft([((0, 0.04, 0), 0.112, 0.118, skin), ((0, -0.14, -0.01), 0.128, 0.140, skin), ((0, -0.30, 0), 0.098, 0.104, skin)], 11)
    shin.ball((0, -0.355, 0.045), (0.128, 0.065, 0.175), skin, 11, 7)
    for k in range(4):
        shin.ball(((k - 1.5) * 0.062, -0.375, 0.205 - 0.012 * abs(k - 1.5)), (0.036, 0.040, 0.052), moss, 7, 5)
        shin.ball(((k - 1.5) * 0.062, -0.362, 0.246 - 0.012 * abs(k - 1.5)), (0.020, 0.016, 0.018), (0.72, 0.66, 0.42), 5, 4)
    # Rumpf: dicker Bauch, unten breiter als oben
    rings = [(-0.16, 0.26, 0.26, 0.02), (-0.02, 0.345, 0.36, 0.05), (0.12, 0.375, 0.40, 0.065), (0.28, 0.365, 0.34, 0.045), (0.42, 0.355, 0.25, 0.01), (0.54, 0.300, 0.19, -0.02), (0.64, 0.150, 0.14, -0.01)]
    body = Model("trollBody")

    def at(y, a, lift):
        y = max(-0.16, min(0.64, y))
        for (y0, x0, z0, c0), (y1, x1, z1, c1) in zip(rings, rings[1:]):
            if y0 - 1e-6 <= y <= y1 + 1e-6:
                t = (y - y0) / (y1 - y0)
                rx, rz, c = x0 + (x1 - x0) * t, z0 + (z1 - z0) * t, c0 + (c1 - c0) * t
                bulge = 0.055 * max(0, math.cos(a)) * math.exp(-((y - 0.10) / 0.17) ** 2)  # der Bauch steht vor
                return Vector(((rx + lift) * math.sin(a), y, c + (rz + lift + bulge) * math.cos(a)))

    for k in range(24):
        a0, a1 = TAU * k / 24, TAU * (k + 1) / 24
        for j in range(12):
            y0, y1 = -0.16 + 0.80 * j / 12, -0.16 + 0.80 * (j + 1) / 12
            front = math.cos(a0) > 0.55 and y0 < 0.30
            body.face([at(y0, a0, 0), at(y0, a1, 0), at(y1, a1, 0), at(y1, a0, 0)], belly if front else (moss if (j * 7 + k * 3) % 13 == 0 else skin))
    body.ball(at(0.10, 0.12, 0), (0.020, 0.024, 0.010), DARK, 7, 5)  # Nabel
    # Halbe Ruestung: schraeg von der rechten Schulter zur linken Huefte, alles darunter bleibt frei
    seg, bands = 30, 13
    edge = lambda a: 0.27 - 0.30 * math.sin(a) * (1 if math.cos(a) > -0.2 else 0.75)  # Unterkante je Winkel
    for k in range(seg):
        a0, a1 = TAU * k / seg, TAU * (k + 1) / seg
        for j in range(bands):
            f = lambda a, q: min(0.60, edge(a) + (0.60 - edge(a)) * q / bands)
            tone = rust if (k * 5 + j * 3) % 17 == 0 else mix(plate, WHITE, 0.10 * (j % 3))
            body.face([at(f(a0, j), a0, 0.028), at(f(a1, j), a1, 0.028), at(f(a1, j + 1), a1, 0.028), at(f(a0, j + 1), a0, 0.028)], tone)
        body.tube([at(edge(a0), a0, 0.030), at(edge(a1), a1, 0.030)], 0.020, rust, 5)
        if k % 2 == 0:
            body.ball(at(min(0.58, edge(a0) + 0.055), a0, 0.034), 0.015, BRASS, 5, 4)
    body.ball((0.335, 0.545, 0), (0.155, 0.120, 0.165), lambda d: rust if d.y < -0.2 else plate, 12, 8)
    for k in range(3):
        body.spike((0.36 + 0.04 * k, 0.63 - 0.035 * k, 0), (0.45 + 0.09 * k, 0.80 - 0.09 * k, 0), 0.040, (0.86, 0.82, 0.66), WHITE, 6)
    # Rock aus Blaettern in drei Lagen
    greens = ((0.36, 0.60, 0.18), (0.26, 0.48, 0.16), (0.58, 0.62, 0.20))
    for row, (y, r, long) in enumerate(((-0.02, 0.35, 0.40), (-0.05, 0.33, 0.33), (0.00, 0.355, 0.24))):
        for k in range(17):
            d = RIM(k + 0.5 * row, 17)
            out = Vector((d.x * (r + 0.02), y, 0.045 + d.z * (r + 0.05)))
            side = Vector((d.z, 0, -d.x)) * 0.075
            down = Vector((d.x * 0.07, -long, d.z * 0.09))
            double(body, [out - side * 0.4, out + side * 0.4, out + side + down * 0.5, out + down, out - side + down * 0.5], greens[(k + row) % 3])
            body.tube([out + d * 0.008, out + down * 0.95 + d * 0.012], 0.006, (0.24, 0.36, 0.12), 4)
    body.torus((0, 0.0, 0.05), (0, 1, 0), 0.352, 0.030, (0.42, 0.28, 0.14), 20, 5, 1.08)
    # Kopf: breit, kleine Augen, Warzen, Moos statt Haar
    head = Model("trollHead")
    head.loft([((0, -0.06, -0.01), 0.150, 0.140, skin), ((0, 0.05, -0.01), 0.165, 0.150, skin)], 12)
    head.ball((0, 0.150, 0.0), (0.205, 0.165, 0.185), lambda d: moss if d.y > 0.72 else skin, 16, 10)
    head.ball((0, 0.075, 0.125), (0.170, 0.075, 0.105), belly, 13, 8)  # Oberlippe
    head.ball((0, 0.150, 0.215), (0.066, 0.052, 0.062), moss, 10, 7)  # Knollennase
    for s in SIDES:
        head.ball((s * 0.030, 0.128, 0.262), (0.014, 0.011, 0.010), DARK, 6, 4)
        head.eye((s * 0.092, 0.205, 0.150), 0.031, (0.96, 0.80, 0.16), (0.2, -0.25, 1), True)
        head.loft([((s * 0.030, 0.232, 0.178), 0.020, 0.018, skin), ((s * 0.100, 0.250, 0.165), 0.026, 0.022, moss), ((s * 0.160, 0.225, 0.110), 0.016, 0.014, skin)], 6)
        head.loft([((s * 0.185, 0.165, 0.0), 0.050, 0.026, skin), ((s * 0.285, 0.205, -0.045), 0.066, 0.022, skin), ((s * 0.385, 0.255, -0.075), 0.006, 0.005, moss)], 7)
        head.torus((s * 0.300, 0.180, -0.045), (1, 0, 0.3), 0.024, 0.006, GOLD, 9, 4)
        # Zwei Saebelzaehne nach unten
        head.loft([((s * 0.112, 0.062, 0.190), 0.026, 0.026, CREAM), ((s * 0.122, -0.030, 0.218), 0.021, 0.021, CREAM), ((s * 0.116, -0.125, 0.205), 0.004, 0.004, WHITE)], 7)
        for p in ((0.12, 0.10, 0.16), (0.055, 0.265, 0.150), (0.165, 0.06, 0.05)):
            head.ball((s * p[0] * (1 if s > 0 else 0.85), p[1], p[2]), 0.013, mix(moss, (0.8, 0.7, 0.3), 0.4), 5, 4)
    for k in range(11):
        a = TAU * k / 11
        head.spike((0.09 * math.cos(a), 0.290, 0.08 * math.sin(a)), (0.15 * math.cos(a + 0.4), 0.385 + 0.03 * (k % 3), 0.13 * math.sin(a + 0.4)), 0.034, (0.20, 0.36, 0.14), (0.44, 0.56, 0.20), 4, 0.5)
    jaw = Model("trollJaw")  # Kiefergelenk im Ursprung, sitzt bei (0, .06, .03) am Kopf
    jaw.loft([((0, -0.010, 0.0), 0.165, 0.055, skin), ((0, -0.035, 0.09), 0.175, 0.060, belly), ((0, -0.030, 0.165), 0.125, 0.048, belly), ((0, -0.022, 0.200), 0.050, 0.025, skin)], 12)
    jaw.ball((0, 0.022, 0.080), (0.115, 0.014, 0.090), (0.56, 0.14, 0.18), 9, 5)
    jaw.ball((0.01, 0.036, 0.110), (0.060, 0.016, 0.080), (0.90, 0.42, 0.46), 8, 5)
    for s in SIDES:  # zwei Saebelzaehne nach oben
        jaw.loft([((s * 0.072, 0.010, 0.170), 0.024, 0.024, CREAM), ((s * 0.082, 0.085, 0.200), 0.019, 0.019, CREAM), ((s * 0.076, 0.165, 0.190), 0.004, 0.004, WHITE)], 7)
    club = Model("trollClub")  # Griff im Ursprung, Keule nach +y, .82 lang
    bark = (0.44, 0.29, 0.16)
    club.loft([((0, -0.13, 0), 0.036, 0.036, bark), ((0, 0.10, 0), 0.036, 0.036, bark), ((0.010, 0.32, 0), 0.066, 0.066, bark), ((0.016, 0.54, 0), 0.118, 0.112, bark), ((0.010, 0.70, 0), 0.122, 0.118, bark), ((0, 0.79, 0), 0.075, 0.070, mix(bark, WHITE, 0.25))], 10, pattern=lambda i, k, h, c: mix(c, DARK, 0.25) if k % 3 == 0 else c)
    club.torus((0, -0.05, 0), (0, 1, 0), 0.040, 0.011, (0.72, 0.60, 0.40), 10, 4)
    club.torus((0, 0.05, 0), (0, 1, 0), 0.040, 0.011, (0.72, 0.60, 0.40), 10, 4)
    club.torus((0.014, 0.46, 0), (0, 1, 0), 0.100, 0.014, STEEL, 12, 4)
    for k in range(9):
        d = RIM(k * 1.0, 4.5)
        y = 0.52 + 0.085 * (k % 3)
        club.spike(d * 0.105 + Vector((0.014, y, 0)), d * 0.195 + Vector((0.014, y + 0.02, 0)), 0.024, STEEL, WHITE, 5)


def camp():
    stone, bark, ash = (0.46, 0.45, 0.46), (0.42, 0.27, 0.16), (0.20, 0.18, 0.18)
    fire = Model("trollFire")  # Steinkreis, Scheite und zwei Astgabeln; der Spiess liegt bei y = 1.02 entlang x
    for k in range(11):
        d = RIM(k, 11)
        fire.ball(d * (0.60 + 0.03 * (k % 2)) + Vector((0, 0.07, 0)), (0.15, 0.11 + 0.02 * (k % 3), 0.13), mix(stone, ash, 0.25 * (k % 3)), 8, 5)
    lathe(fire, (0, 0.0, 0), (0, 1, 0), [(0.02, 0.56, ash), (0.06, 0.30, ash), (0.07, 0, EMBER)], 14)
    for k in range(5):
        d = RIM(k, 5)
        fire.tube([d * 0.46 + Vector((0, 0.07, 0)), d * -0.05 + Vector((0, 0.34, 0))], [0.060, 0.048], bark, 7)
        fire.ball(d * 0.03 + Vector((0, 0.33, 0)), 0.055, EMBER, 6, 4)
    for s in SIDES:
        fire.tube([(s * 0.86, 0, 0), (s * 0.84, 0.92, 0)], [0.050, 0.040], bark, 7)
        for z in SIDES:
            fire.tube([(s * 0.84, 0.90, 0), (s * 0.84, 1.10, z * 0.10)], [0.034, 0.020], bark, 6)
    # Knochen, Topf und ein umgekippter Baumstamm
    fire.tube([(-1.1, 0.16, -1.35), (1.15, 0.20, -1.55)], [0.22, 0.20], bark, 10)
    fire.ball((1.15, 0.20, -1.56), (0.02, 0.19, 0.19), (0.80, 0.66, 0.44), 10, 6)
    for k, (x, z, a) in enumerate(((1.35, 0.45, 0.5), (1.55, 0.15, 1.8), (-1.45, 0.65, 2.6))):
        d = Vector((math.cos(a), 0, math.sin(a))) * 0.19
        fire.tube([Vector((x, 0.045, z)) - d, Vector((x, 0.045, z)) + d], 0.026, CREAM, 6)
        for q in (-1, 1):
            for side in SIDES:
                fire.ball(Vector((x, 0.045, z)) + d * q + Vector((-d.z, 0, d.x)) * 0.17 * side, 0.036, CREAM, 6, 4)
    roast = Model("trollRoast", 0.07)  # schleimiger Klumpen, Achse x durch den Ursprung
    slime, sick, vein = (0.56, 0.62, 0.16), (0.42, 0.32, 0.40), (0.66, 0.20, 0.34)
    roast.tube([(-1.05, 0, 0), (1.05, 0, 0)], 0.022, STEEL, 7)
    roast.tube([(1.02, 0, 0), (1.04, 0.16, 0), (1.16, 0.16, 0)], 0.018, STEEL, 6)  # Kurbel
    roast.ball((0, 0, 0), (0.34, 0.235, 0.225), lambda d: sick if math.sin(d.x * 9) * math.sin(d.y * 7 + 1) > 0.25 else slime, 14, 10)
    for k in range(12):
        a, x = k * 2.4, -0.25 + 0.045 * k
        r = 0.215 * math.sqrt(max(0.1, 1 - (x / 0.36) ** 2))
        p = Vector((x, r * math.cos(a), r * math.sin(a)))
        roast.ball(p, 0.050 + 0.016 * (k % 3), (slime, sick, (0.72, 0.76, 0.24))[k % 3], 8, 5)
        if k % 3 == 0:
            roast.tube([p * 0.9, p * 1.12 + Vector((0.05, 0, 0)), p * 1.02 + Vector((0.12, 0, 0))], 0.014, vein, 5)
    roast.eye((-0.10, 0.19, 0.13), 0.048, (0.95, 0.75, 0.2), (0.0, 0.8, 0.6))  # ein Auge schaut noch zu
    roast.tube([(0.16, -0.12, 0.14), (0.25, -0.25, 0.26)], 0.018, CREAM, 6)
    roast.ball((0.26, -0.26, 0.27), 0.032, CREAM, 6, 4)
    leaf = Model("leafBit", 0)  # Blatt und Erdkrume fuer Partikel, 2 gross wie die anderen Funken
    double(leaf, [(0, -1, 0), (0.55, -0.1, 0.2), (0, 1, 0), (-0.55, -0.1, -0.2)], (0.40, 0.62, 0.20))
    double(leaf, [(-0.9, 0, 0.3), (0, 0.4, 0.9), (0.5, -0.2, 0.1)], (0.52, 0.40, 0.20))
    slimy = Model("slimeDrop", 0)  # Tropfen, haengt am Ursprung nach -y, 1 lang
    lathe(slimy, (0, 0, 0), (0, -1, 0), [(0, 0, (0.72, 0.84, 0.30)), (0.1, 0.10, (0.72, 0.84, 0.30)), (0.6, 0.09, (0.80, 0.92, 0.40)), (0.8, 0.20, (0.80, 0.92, 0.40)), (0.95, 0.15, (0.72, 0.84, 0.30)), (1.0, 0, (0.72, 0.84, 0.30))], 9)


# ---------------------------------------------------------------- Schildkrötenschild, Magnet und die Teile des Diamanten
def turtle():
    """Schild aus einer lebenden Schildkroete: der Panzer zeigt nach +z, der Bauch mit den Riemen zum Arm."""
    hide, light, rim = (0.42, 0.62, 0.28), (0.86, 0.82, 0.48), (0.30, 0.40, 0.18)
    shell = Model("turtShell")
    tones = ((0.54, 0.38, 0.16), (0.66, 0.50, 0.20), (0.44, 0.44, 0.18))
    wide, high, deep = 0.37, 0.44, 0.235
    dome = lambda r, a: Vector((wide * r * math.sin(a), high * r * math.cos(a), deep * math.sqrt(max(0, 1 - r * r))))
    steps = [0, 0.16, 0.34, 0.52, 0.70, 0.86, 1.0]
    for i, (r0, r1) in enumerate(zip(steps, steps[1:])):
        for k in range(24):
            a0, a1 = TAU * k / 24, TAU * (k + 1) / 24
            plate = 0 if i < 2 else 1 + (k + 2) // 4 % 6
            quad = [dome(r0, a0), dome(r0, a1), dome(r1, a1), dome(r1, a0)]
            shell.face(quad if r0 else quad[1:], tones[plate % 3])
    for k in range(6):  # Fugen zwischen den Hornplatten
        a = TAU * (k * 4 - 2) / 24
        shell.tube([dome(r, a) * 1.008 for r in (0.34, 0.55, 0.76, 0.97)], 0.013, rim, 5)
        ring = [dome(0.35, a + TAU / 6 * q / 4) * 1.010 for q in range(5)]
        shell.tube(ring, 0.013, rim, 5)
        shell.ball(dome(0.66, a + TAU / 12) * 1.0, (0.050, 0.050, 0.022), mix(tones[1], WHITE, 0.25), 7, 5)
    shell.ball((0, 0, deep), (0.075, 0.085, 0.030), mix(tones[1], WHITE, 0.25), 9, 5)
    for k in range(20):  # Rand
        a = TAU * k / 20
        shell.ball((wide * 1.02 * math.sin(a), high * 1.02 * math.cos(a), 0.0), (0.062, 0.062, 0.030), tones[(k + 1) % 2 * 2], 7, 4)
    shell.ball((0, 0, 0.0), (wide * 0.92, high * 0.92, 0.052), lambda d: light if d.z < 0 else hide, 16, 6)  # Bauchpanzer nach hinten
    for y in (-0.22, 0, 0.22):
        shell.tube([(-0.24, y, -0.048), (0.24, y, -0.048)], 0.008, rim, 4)
    shell.tube([(0, -0.34, -0.050), (0, 0.34, -0.050)], 0.008, rim, 4)
    for y in (-0.13, 0.13):  # Riemen fuer den Arm
        shell.tube([(-0.12, y, -0.04), (-0.08, y, -0.13), (0.08, y, -0.13), (0.12, y, -0.04)], 0.020, (0.45, 0.26, 0.14), 6)
    head = Model("turtHead")  # Hals im Ursprung, Kopf nach +y
    head.loft([((0, -0.05, 0), 0.060, 0.055, hide), ((0, 0.06, 0.005), 0.055, 0.050, hide), ((0, 0.13, 0.01), 0.058, 0.055, hide)], 10, pattern=lambda i, k, h, c: light if (i + k) % 4 == 0 else c)
    head.ball((0, 0.185, 0.020), (0.076, 0.090, 0.072), hide, 12, 8)
    head.ball((0, 0.225, 0.000), (0.056, 0.052, 0.050), light, 9, 6)
    head.spike((0, 0.255, 0.012), (0, 0.292, 0.002), 0.030, (0.70, 0.62, 0.30), None, 6)
    for s in SIDES:
        head.eye((s * 0.056, 0.205, 0.048), 0.022, (0.30, 0.20, 0.10), (0.6, 0.3, 0.8), True)
        head.tube([(s * 0.012, 0.268, -0.012), (s * 0.045, 0.238, -0.018), (s * 0.060, 0.200, -0.010)], 0.005, DARK, 4)
        head.ball((s * 0.012, 0.272, 0.020), 0.005, DARK, 4, 3)
    leg = Model("turtLeg")  # Schulter im Ursprung, Bein nach +x, .24 lang
    leg.loft([((-0.03, 0, 0), 0.055, 0.045, hide), ((0.08, 0.012, 0), 0.058, 0.042, hide), ((0.18, 0.0, 0), 0.062, 0.036, hide), ((0.225, -0.008, 0), 0.045, 0.026, mix(hide, light, 0.4))], 9, pattern=lambda i, k, h, c: light if (i * 2 + k) % 5 == 0 else c)
    for k in range(4):
        leg.spike((0.215, -0.040 + 0.024 * k, 0), (0.268, -0.052 + 0.030 * k, 0.004), 0.013, CREAM, WHITE, 5)
    tail = Model("turtTail")
    tail.spike((0, 0.03, 0), (0, -0.13, 0.01), 0.034, hide, light, 6)


def magnet():
    silver, red = (0.84, 0.87, 0.92), (0.94, 0.13, 0.14)
    horse = Model("magHorse")  # Hufeisen, Schenkel nach +y, .34 breit, .42 hoch
    arc = [Vector((0.125 * math.cos(PI + PI * k / 12), 0.125 * math.sin(PI + PI * k / 12) - 0.03, 0)) for k in range(13)]
    path = [Vector((-0.125, 0.09, 0))] + arc + [Vector((0.125, 0.09, 0))]
    horse.loft([(p, 0.043, 0.036, silver) for p in path], 9)
    for s in SIDES:
        horse.loft([((s * 0.125, 0.088, 0), 0.046, 0.039, red), ((s * 0.125, 0.205, 0), 0.046, 0.039, red), ((s * 0.125, 0.212, 0), 0.038, 0.032, WHITE)], 9)
        horse.torus((s * 0.125, 0.088, 0), (0, 1, 0), 0.044, 0.009, STEEL, 11, 4)
    coil = Model("magCoil")  # Umbau des Erfinders: Kupferspule, Zeiger und Leuchtdiode am Bogen
    for k in range(7):
        a = PI + PI * (k + 2.5) / 12
        c = Vector((0.125 * math.cos(a), 0.125 * math.sin(a) - 0.03, 0))
        coil.torus(c, (-math.sin(a), math.cos(a), 0), 0.047, 0.010, COPPER, 11, 4, 0.9)
    coil.box((0, -0.155, 0.055), (0.13, 0.075, 0.035), BRASS)
    coil.ball((-0.034, -0.150, 0.077), 0.018, GLOW, 7, 5)
    coil.ball((0.034, -0.150, 0.077), 0.018, HOT, 7, 5)
    coil.tube([(0, -0.19, 0.05), (0.02, -0.27, 0.05)], 0.007, STEEL, 5)
    coil.ball((0.02, -0.28, 0.05), 0.018, red, 6, 4)


def parts():
    ice, deep = (0.80, 0.95, 1.0), (0.48, 0.80, 1.0)
    flake = Model("partFlake")  # Schneeflocke, Durchmesser .5, Blick nach +z
    for k in range(6):
        d, n = Vector((math.sin(TAU * k / 6), math.cos(TAU * k / 6), 0)), Vector((math.cos(TAU * k / 6), -math.sin(TAU * k / 6), 0))
        flake.tube([d * 0.02, d * 0.245], 0.016, ice, 6)
        flake.spike(d * 0.235, d * 0.285, 0.022, WHITE, WHITE, 6)
        for r, w in ((0.10, 0.065), (0.17, 0.055)):
            for s in SIDES:
                flake.tube([d * r, d * (r + w) + n * s * w], 0.011, deep, 5)
    flake.ball((0, 0, 0), (0.048, 0.048, 0.030), GLOW, 8, 6)
    screw = Model("partScrew")  # Kaeferschraube: Kopf aus Kaeferfluegeln, Gewinde nach -y, .5 lang
    wing, metal = (0.20, 0.62, 0.30), (0.70, 0.73, 0.78)
    screw.ball((0, 0.13, 0), (0.125, 0.075, 0.150), lambda d: DARK if abs(d.x) < 0.10 and d.y > 0 else (wing if d.y > -0.3 else metal), 14, 8)
    for s in SIDES:
        for z in (-0.06, 0.05):
            screw.ball((s * 0.060, 0.192, z), (0.022, 0.012, 0.024), (0.96, 0.76, 0.22), 7, 4)
        screw.tube([(s * 0.035, 0.15, 0.135), (s * 0.075, 0.185, 0.205), (s * 0.115, 0.180, 0.235)], 0.008, DARK, 5)
    screw.ball((0, 0.130, 0.140), (0.055, 0.045, 0.045), DARK, 8, 5)
    lathe(screw, (0, 0.08, 0), (0, -1, 0), [(0, 0.075, metal), (0.03, 0.050, metal), (0.27, 0.046, metal), (0.37, 0.004, STEEL)], 11)
    turns = 26
    screw.tube([(0.056 * (1 - 0.5 * max(0, k / turns - 0.75) * 4) * math.cos(k * 1.05), 0.03 - 0.265 * k / turns, 0.056 * (1 - 0.5 * max(0, k / turns - 0.75) * 4) * math.sin(k * 1.05)) for k in range(turns + 1)], 0.012, BRASS, 4)
    clam = Model("partClam")  # rauchende Muschel, .5 breit, offen nach +z, der Rauch steigt bei (0, .05, .08) auf
    outer, stripe, inner = (0.52, 0.34, 0.66), (0.92, 0.66, 0.78), (0.98, 0.90, 0.92)
    for lid in (0, 1):
        tilt = -0.18 if lid == 0 else 0.62
        spin = Matrix.Rotation(-tilt, 3, "X")
        def spot(r, a, lift):
            fan = Vector((0.25 * r * math.sin(a), 0.0, 0.29 * r * math.cos(a)))
            fan.y = (0.085 * math.sin(PI * min(1, r * 0.92 + 0.04)) + lift) * (1 if lid else -1)
            return spin @ (fan + Vector((0, 0, 0))) + Vector((0, 0, -0.16))
        for k in range(12):
            a0, a1 = -1.35 + 2.7 * k / 12, -1.35 + 2.7 * (k + 1) / 12
            for j in range(5):
                r0, r1 = 0.08 + 0.92 * j / 5, 0.08 + 0.92 * (j + 1) / 5
                rib = 0.012 if k % 2 else 0
                clam.face([spot(r0, a0, rib), spot(r0, a1, rib), spot(r1, a1, rib), spot(r1, a0, rib)], outer if (k + j // 2) % 2 else stripe)
                clam.face([spot(r0, a0, -0.014), spot(r0, a1, -0.014), spot(r1, a1, -0.014), spot(r1, a0, -0.014)], inner)
        clam.tube([spot(1.0, -1.35 + 2.7 * k / 12, 0) for k in range(13)], 0.012, stripe, 5)
    clam.ball((0, 0.012, 0.01), 0.050, EMBER, 9, 7)  # gluehende Perle
    clam.ball((0, 0.0, -0.165), (0.060, 0.030, 0.030), outer, 8, 5)
    beak = Model("partBeak")  # Schnabel der Nachteule, .4 lang, nach +z
    horn, gum = (1.0, 0.72, 0.16), (0.90, 0.40, 0.14)
    beak.loft([((0, 0.02, -0.17), 0.125, 0.105, gum), ((0, 0.035, -0.08), 0.112, 0.098, horn), ((0, 0.030, 0.05), 0.076, 0.070, horn), ((0, -0.015, 0.150), 0.040, 0.040, horn), ((0, -0.095, 0.200), 0.005, 0.006, DARK)], 12)
    beak.loft([((0, -0.070, -0.16), 0.100, 0.038, gum), ((0, -0.075, -0.02), 0.070, 0.030, mix(horn, gum, 0.5)), ((0, -0.085, 0.090), 0.010, 0.008, horn)], 9)
    for s in SIDES:
        beak.ball((s * 0.050, 0.095, -0.05), (0.018, 0.010, 0.026), DARK, 6, 4)
        beak.ball((s * 0.115, 0.03, -0.13), 0.022, STEEL, 7, 5)
        beak.tube([(s * 0.100, -0.035, -0.14), (s * 0.068, -0.040, 0.0), (s * 0.022, -0.062, 0.12)], 0.005, DARK, 4)
    beak.torus((0, 0.0, -0.17), (0, 0, 1), 0.112, 0.020, (0.16, 0.16, 0.20), 14, 5, 0.9)


def workshop():
    """Werkstatt des Erfinders: schwebender Monitor, Reagenzglaeser, Diamant."""
    screen = Model("inventScreen")  # Mitte des Glases im Ursprung, Blick nach +z, Glas .84 x .50
    case, panel = (0.72, 0.58, 0.34), (0.05, 0.20, 0.20)
    screen.box((0, 0, -0.17), (1.04, 0.72, 0.28), case, taper=0.96)
    screen.box((0, 0, -0.38), (0.70, 0.48, 0.20), mix(case, DARK, 0.3))
    screen.box((0, 0, -0.026), (0.90, 0.56, 0.02), DARK)
    screen.box((0, 0, -0.012), (0.84, 0.50, 0.01), panel)
    for s in SIDES:
        screen.tube([(s * 0.49, -0.33, 0.0), (s * 0.49, 0.33, 0.0)], 0.032, BRASS, 7)
        screen.tube([(-0.49, s * 0.33, 0.0), (0.49, s * 0.33, 0.0)], 0.032, BRASS, 7)
        for t in SIDES:
            screen.ball((s * 0.49, t * 0.33, 0.0), 0.045, COPPER, 8, 6)
        screen.tube([(s * 0.12, 0.36, -0.2), (s * 0.30, 0.66, -0.24)], 0.010, STEEL, 5)
        screen.ball((s * 0.30, 0.67, -0.24), 0.028, HOT if s > 0 else GLOW, 7, 5)
    for k in range(3):
        screen.ball((0.30 + 0.07 * k, -0.40, -0.05), 0.024, (HOT, GLOW, EMBER)[k], 7, 5)
    screen.box((0, -0.40, -0.12), (0.92, 0.07, 0.14), mix(case, DARK, 0.25))
    for s in SIDES:  # Halterungen der Propeller
        screen.tube([(s * 0.52, 0.16, -0.17), (s * 0.70, 0.30, -0.17)], 0.024, STEEL, 6)
        lathe(screen, (s * 0.70, 0.26, -0.17), (0, 1, 0), [(0, 0.045, COPPER), (0.09, 0.045, COPPER), (0.12, 0.014, STEEL), (0.15, 0, STEEL)], 9)
    prop = Model("inventProp")  # Propeller, Achse y
    for s in SIDES:
        double(prop, [(s * 0.02, 0.01, -0.02), (s * 0.24, 0.02, -0.05), (s * 0.27, 0.0, 0.01), (s * 0.02, -0.01, 0.02)], (0.94, 0.90, 0.80))
    prop.ball((0, 0.01, 0), 0.028, COPPER, 7, 5)
    for k, name in enumerate("ABCDE"):
        flask(Model("flask" + name), (0, 0, 0), k, LIQUIDS[k], 1.0)
    # Brillant mit 16 Facetten je Reihe, 1 breit, Spitze unten
    gem = Model("taleDiamond", 0)
    n = 16
    ring = lambda r, y, shift: [Vector((r * math.sin(TAU * (k + shift) / n), y, r * math.cos(TAU * (k + shift) / n))) for k in range(n)]
    table, star, girdle, low, tip = ring(0.28, 0.215, 0), ring(0.395, 0.135, 0.5), ring(0.50, 0.03, 0), ring(0.30, -0.20, 0.5), Vector((0, -0.52, 0))
    tones = [(0.72, 0.95, 1.0), (0.42, 0.78, 1.0), (0.96, 1.0, 1.0), (0.60, 0.90, 1.0), (0.86, 0.84, 1.0), (0.50, 0.96, 0.98), (1.0, 0.95, 1.0)]
    tone = lambda k: tones[(k * 5 + k // 3) % 7]
    for k in range(n):
        m = (k + 1) % n
        gem.face([Vector((0, 0.215, 0)), table[k], table[m]], tones[2] if k % 2 else (0.88, 0.98, 1.0))
        gem.face([table[k], star[k], table[m]], tone(k))
        gem.face([table[m], star[k], star[m]], tone(k + 3))
        gem.face([star[k], girdle[k], girdle[m]], tone(k + 1))
        gem.face([star[k], girdle[m], star[m]], tone(k + 5))
        gem.face([girdle[k], low[k], girdle[m]], tone(k + 2))
        gem.face([girdle[m], low[k], low[m]], tone(k + 4))
        gem.face([low[k], tip, low[m]], tone(k + 6))


# ---------------------------------------------------------------- Schiffe und Antrieb
def ships():
    bronze, hub = (0.93, 0.62, 0.24), (0.52, 0.34, 0.18)
    rotor = Model("boatRotor")  # Schiffsschraube unter der Feder, Achse y, Durchmesser .5
    lathe(rotor, (0, 0, 0), (0, 1, 0), [(-0.10, 0, hub), (-0.085, 0.030, hub), (-0.03, 0.055, bronze), (0.05, 0.055, bronze), (0.06, 0, hub)], 12)
    for k in range(4):
        spin = Matrix.Rotation(TAU * k / 4, 3, "Y")
        blade = [(0.045, 0.030, -0.028), (0.12, 0.055, -0.085), (0.21, 0.050, -0.095), (0.255, 0.015, -0.035), (0.235, -0.035, 0.045), (0.14, -0.050, 0.070), (0.045, -0.030, 0.030)]
        double(rotor, [spin @ Vector(p) for p in blade], bronze if k % 2 else mix(bronze, WHITE, 0.18))
        rotor.tube([spin @ Vector(p) for p in blade[:5]], 0.007, mix(bronze, WHITE, 0.4), 4)
    iron, wood = (0.17, 0.17, 0.21), (0.48, 0.30, 0.17)
    gun = Model("shipGun")  # Schiffskanone auf Lafette, Rohr nach +z, Muendung bei (0, .62, 1.12)
    for s in SIDES:
        gun.box((s * 0.21, 0.36, 0.05), (0.09, 0.30, 1.05), wood)
        for z in (-0.32, 0.40):
            gun.torus((s * 0.30, 0.17, z), (1, 0, 0), 0.13, 0.042, mix(wood, DARK, 0.35), 13, 5)
            gun.ball((s * 0.31, 0.17, z), 0.055, BRASS, 7, 5)
    gun.box((0, 0.27, 0.05), (0.40, 0.09, 0.95), mix(wood, WHITE, 0.10))
    lathe(gun, (0, 0.62, -0.50), (0, 0, 1), [(-0.13, 0, BRASS), (-0.10, 0.055, BRASS), (-0.04, 0.035, iron), (0, 0.17, iron), (0.12, 0.205, iron), (0.16, 0.215, BRASS), (0.22, 0.195, iron), (0.80, 0.150, iron), (0.84, 0.165, BRASS), (0.90, 0.148, iron), (1.46, 0.125, iron), (1.52, 0.170, BRASS), (1.62, 0.165, BRASS), (1.62, 0.090, DARK), (1.2, 0, DARK)], 15)
    for k in range(3):
        gun.ball((-0.12 + 0.12 * k, 0.40, -0.44), 0.075, iron, 7, 5)


inventor()
ape_flower()
magpie()
raven()
apothecary()
holster()
ufo_lid()
troll()
camp()
turtle()
magnet()
parts()
workshop()
ships()
args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
target = args[0] if args else os.path.join(HERE, "..", "Unity", "Assets", "Resources", "TaleModels.bytes")
lumen.save(target, [m.build() for m in models])
