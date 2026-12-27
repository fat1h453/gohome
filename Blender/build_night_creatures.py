"""Baut die Nachttiere und die Tuer des Iglus: Unity/Assets/Resources/NightModels.bytes.

blender --background --factory-startup --python-exit-code 3 --python Blender/build_night_creatures.py
Optional hinter "--": anderer Zielpfad.

Eule mit Gummifuessen, Riesenschnecke auf vier Reifen, Jeti auf dem Schwebebrett, Koenigstintenfisch mit Monitor.
Zusammengesetzt und bewegt werden die Teile in Creatures/Fernlicht.NightCreatureRendering.cs, dort stehen auch die
Ansatzpunkte. Die Modellklasse und die gemeinsamen Farben kommen aus dem Kopf von build_creatures.py: x = rechts,
y = oben, z = vorne, 1 Einheit = 1 Meter, der Ursprung jedes Modells ist sein Drehpunkt.
"""
import os

# build_creatures.py baut beim Einlesen sofort alle Modelle. Hier wird nur sein Werkzeugteil vor dem ersten Tier gebraucht.
with open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "build_creatures.py"), encoding="utf-8") as toolbox:
    exec(compile(toolbox.read().split("# ---------------------------------------------------------------- Hunde")[0], "build_creatures.py", "exec"))

TAU = 2 * PI
RUBBER = (0.17, 0.18, 0.24)


def ring_points(centre, u, w, r, count, start=0.0):
    return [Vector(centre) + (u * math.cos(start + TAU * k / count) + w * math.sin(start + TAU * k / count)) * r for k in range(count)]


# ---------------------------------------------------------------- Eule: Gummibeine, Stiefelkrallen, glaesernes Gesicht
def owl():
    back, breast, light, dark = (0.50, 0.30, 0.20), (0.98, 0.62, 0.28), (1.0, 0.90, 0.72), (0.27, 0.16, 0.16)
    orange = (1.0, 0.42, 0.12)

    body = Model("owlBody")  # Ursprung in der Koerpermitte

    def coat(d):
        if d.z > 0.35 and abs(d.x) < 0.75:
            return light if (int((d.y + 1) * 7) + int((d.x + 1) * 6)) % 3 == 0 else breast
        return dark if (int((d.y + 1) * 6)) % 3 == 0 else back

    body.ball((0, 0, 0), (0.44, 0.52, 0.41), coat, 14, 11)
    # Brustfedern in Reihen, jede mit heller Spitze
    for row in range(4):
        y = 0.22 - row * 0.17
        for k in range(6 - row % 2):
            a = (k - (5 - row % 2) / 2) * 0.27
            r = math.sqrt(max(0.05, 1 - (y / 0.55) ** 2))
            p = Vector((math.sin(a) * 0.43 * r, y, math.cos(a) * 0.405 * r))
            out = Vector((math.sin(a), 0.0, math.cos(a)))
            body.spike(p, p + out * 0.06 + Vector((0, -0.17, 0)), 0.075, breast if row % 2 else back, light, 4, 0.45)
    # Rueckenfedern
    for row in range(4):
        y = 0.27 - row * 0.17
        for k in range(7):
            a = PI + (k - 3) * 0.33
            r = math.sqrt(max(0.05, 1 - (y / 0.55) ** 2))
            p = Vector((math.sin(a) * 0.43 * r, y, math.cos(a) * 0.40 * r))
            out = Vector((math.sin(a), 0, math.cos(a)))
            body.spike(p, p + out * 0.07 + Vector((0, -0.21, 0)), 0.085, dark if (row + k) % 2 else back, mix(back, orange, 0.35), 4, 0.45)
    for k in range(5):  # Stoss
        x = (k - 2) * 0.085
        body.spike((x * 0.7, -0.24, -0.30), (x * 1.9, -0.44 + 0.03 * abs(k - 2), -0.80), 0.085, dark if k % 2 else back, light, 4, 0.3)
    # Huefte: Kupferguertel mit zwei Gummimanschetten, darin sitzen die dehnbaren Beine
    body.torus((0, -0.30, 0.0), (0, 1, 0), 0.355, 0.032, COPPER, 16, 5)
    for s in SIDES:
        body.torus((s * 0.19, -0.42, 0.03), (0, 1, 0), 0.125, 0.045, RUBBER, 10, 5)
        body.torus((s * 0.19, -0.475, 0.03), (0, 1, 0), 0.105, 0.035, orange, 10, 5)
    body.port((0, -0.29, 0.385), (0, 0, 1), 0.055, HOT)

    head = Model("owlHead")  # Ursprung am Hals

    def crown(d):
        if d.z > 0.30:
            return light if abs(d.x) > 0.16 or d.y < 0.1 else back
        return dark if d.y > 0.72 else back

    head.ball((0, 0.21, 0.02), (0.40, 0.32, 0.345), crown, 14, 9)
    for s in SIDES:
        # Gesichtsscheiben aus Federn, darin grosse Leuchtaugen unter tief gezogenen Brauen
        c = Vector((s * 0.165, 0.215, 0.29))
        for k in range(13):
            a = TAU * k / 13
            d = Vector((math.cos(a) * 1.0, math.sin(a), -0.16))
            head.spike(c + d * 0.11, c + d * 0.215 + Vector((0, 0, -0.05)), 0.042, light if k % 2 else breast, orange, 4, 0.4)
        head.torus(c + Vector((0, 0, 0.035)), (s * 0.25, 0, 1), 0.118, 0.024, COPPER, 14, 5)
        head.ball(c + Vector((0, 0, 0.03)), (0.108, 0.108, 0.075), HOT, 11, 7)
        head.ball(c + Vector((-s * 0.012, -0.006, 0.095)), (0.030, 0.058, 0.022), DARK, 7, 5)
        head.lids(c + Vector((0, 0, 0.030)), 0.092, (s * 0.12, 0, 1), dark, False, open_=34, socket=False)
        head.ball(c + Vector((s * 0.02, -0.165, 0.065)), (0.085, 0.060, 0.060), light, 9, 6)
        # Braue: schraeg nach innen gezogen
        head.loft(
            [
                ((s * 0.02, 0.205, 0.405), 0.028, 0.045, dark),
                ((s * 0.15, 0.300, 0.405), 0.045, 0.050, dark),
                ((s * 0.30, 0.395, 0.300), 0.040, 0.045, dark),
                ((s * 0.42, 0.560, 0.150), 0.012, 0.012, orange),
            ],
            6,
        )
        head.spike((s * 0.26, 0.42, 0.10), (s * 0.40, 0.80, -0.03), 0.095, back, dark, 5, 0.5)
        head.spike((s * 0.25, 0.44, 0.13), (s * 0.36, 0.69, 0.03), 0.055, breast, light, 4, 0.5)
    # Hakenschnabel, offen
    head.loft([((0, 0.175, 0.33), 0.055, 0.050, BRASS), ((0, 0.140, 0.435), 0.042, 0.045, BRASS), ((0, 0.060, 0.475), 0.022, 0.024, BRASS), ((0, -0.015, 0.445), 0.004, 0.004, DARK)], 7)
    head.pair((0.026, 0.162, 0.400), (0.024, 0.022, 0.034), mix(BRASS, WHITE, 0.25))
    head.pair((0.030, 0.165, 0.424), (0.009, 0.008, 0.012), DARK, 5, 4)
    head.loft([((0, 0.085, 0.335), 0.038, 0.020, orange), ((0, 0.045, 0.405), 0.020, 0.012, orange)], 6)

    wing = Model("owlWing")  # rechter Fluegel, zeigt nach +x, Vorderkante +z
    wing.loft([((0, 0, 0.05), 0.075, 0.075, back), ((0.32, 0.04, 0.10), 0.060, 0.055, back), ((0.66, 0.02, 0.06), 0.045, 0.040, dark), ((0.80, 0.0, 0.02), 0.012, 0.012, dark)], 7)
    for k in range(9):
        x = 0.05 + k * 0.088
        long = 0.44 + 0.13 * math.sin(k * 0.45)
        lean = 0.02 + 0.034 * k + (0.22 if k > 6 else 0)
        wing.spike((x, 0.0, 0.06), (x + lean, -0.03, 0.03 - long), 0.080, dark if k % 2 else back, light if k > 5 else breast, 4, 0.18)
        if k < 8:
            wing.spike((x + 0.03, 0.025, 0.08), (x + 0.05 + lean * 0.5, 0.015, -0.17), 0.060, breast if k % 2 else back, light, 4, 0.2)
    wing.tube([(0.02, 0.075, 0.07), (0.32, 0.100, 0.12), (0.64, 0.065, 0.08)], 0.014, COPPER, 5)

    # Ein Stueck Gummibein: Laenge 1 nach -y, wird im Spiel gestreckt. Helle Ringe machen es nachts sichtbar.
    leg = Model("owlLeg", 0.03)
    leg.loft([((0, 0.02, 0), 0.052, 0.052, orange), ((0, -0.5, 0), 0.046, 0.046, orange), ((0, -1.02, 0), 0.052, 0.052, orange)], 8)
    for y in (-0.16, -0.5, -0.84):
        leg.loft([((0, y + 0.07, 0), 0.050, 0.050, HOT), ((0, y, 0), 0.066, 0.066, HOT), ((0, y - 0.07, 0), 0.050, 0.050, HOT)], 8)

    foot = Model("owlFoot", 0.03)  # Ursprung am Knoechel, Sohle bei y = -.16
    foot.ball((0, -0.045, 0.01), (0.105, 0.105, 0.125), orange, 9, 6)
    for a, long in ((-0.52, 0.30), (0.0, 0.36), (0.52, 0.30), (PI, 0.20)):
        d = Vector((math.sin(a), 0, math.cos(a)))
        foot.loft(
            [((d * 0.05) + Vector((0, -0.075, 0)), 0.060, 0.055, orange), (d * long * 0.62 + Vector((0, -0.095, 0)), 0.066, 0.060, orange), (d * long + Vector((0, -0.100, 0)), 0.082, 0.062, orange), (d * (long + 0.07) + Vector((0, -0.110, 0)), 0.035, 0.030, orange)],
            8,
        )
        foot.spike(d * (long + 0.03) + Vector((0, -0.085, 0)), d * (long + 0.19) + Vector((0, -0.145, 0)), 0.034, DARK, STEEL, 5)
        foot.ball(d * long * 0.85 + Vector((0, -0.145, 0)), (0.070, 0.020, 0.070), RUBBER, 8, 4)
    foot.torus((0, 0.035, 0), (0, 1, 0), 0.062, 0.026, HOT, 9, 5)


# ---------------------------------------------------------------- Riesenschnecke: Rennschlitten mit vier Reifen
def snail():
    skin, belly, spots = (0.60, 0.34, 0.62), (0.94, 0.66, 0.60), (0.80, 0.90, 0.30)
    shell, stripe, deep = (0.16, 0.50, 0.52), (0.98, 0.52, 0.20), (0.10, 0.27, 0.36)

    body = Model("snailBody")  # Ursprung in der Mitte der Achsen, Boden bei y = -.5

    def hide(i, k, height, color):
        return spots if height > 0.2 and (i * 5 + k * 3) % 11 == 0 else color

    body.loft(
        [
            ((0, -0.10, -1.85), 0.03, 0.02, skin),
            ((0, -0.06, -1.50), 0.20, 0.10, skin),
            ((0, 0.02, -1.05), 0.36, 0.20, skin),
            ((0, 0.08, -0.55), 0.46, 0.29, skin),
            ((0, 0.10, 0.00), 0.50, 0.32, skin),
            ((0, 0.10, 0.55), 0.46, 0.31, skin),
            ((0, 0.16, 0.98), 0.38, 0.31, skin),
            ((0, 0.34, 1.28), 0.30, 0.31, skin),
        ],
        12,
        belly=belly,
        level=-0.45,
        pattern=hide,
    )
    # Mantelsaum: gewellter Rand
    for s in SIDES:
        for k in range(11):
            z = -1.15 + k * 0.215
            r = 0.47 - 0.05 * abs(k - 6) * 0.45
            body.spike((s * r, -0.02, z), (s * (r + 0.17), -0.15, z - 0.05), 0.105, belly, spots, 5, 0.55)
    # Fahrwerk: Kupferrahmen, Achsen, Federbeine, Auspuffrohre
    for s in SIDES:
        body.box((s * 0.36, -0.20, 0.0), (0.11, 0.11, 2.0), COPPER)
        body.tube([(s * 0.30, 0.02, -0.55), (s * 0.55, 0.12, -0.95), (s * 0.60, 0.20, -1.35)], [0.075, 0.075, 0.095], STEEL, 8)
        body.torus((s * 0.60, 0.203, -1.37), (0, 0.15, -1), 0.090, 0.022, HOT, 10, 4)
        body.box((s * 0.43, -0.03, 0.70), (0.07, 0.30, 0.09), BRASS, (0, 0, s * 0.5))
        body.box((s * 0.43, -0.03, -0.70), (0.07, 0.30, 0.09), BRASS, (0, 0, s * 0.5))
    for z in (0.72, -0.72):
        body.tube([(-0.62, -0.02, z), (0.62, -0.02, z)], 0.055, STEEL, 7)
    # Stossstange mit Schneide
    body.tube([(-0.55, -0.18, 1.02), (-0.28, -0.20, 1.36), (0.28, -0.20, 1.36), (0.55, -0.18, 1.02)], 0.065, STEEL, 7)
    for x in (-0.38, -0.19, 0.0, 0.19, 0.38):
        body.spike((x, -0.20, 1.34 - abs(x) * 0.35), (x * 1.15, -0.27, 1.62 - abs(x) * 0.45), 0.062, BRASS, WHITE, 5)

    # Gehaeuse: Roehre, die sich in einer Ebene einrollt, mit leuchtender Naht
    house = Model("snailShell")  # Ursprung am Mantel, sitzt bei (0, .32, -.25) auf dem Koerper
    turns, steps = 2.35, 40
    rings, seam = [], []
    for i in range(steps + 1):
        t = i / steps
        a = -0.35 + t * turns * TAU
        r = 0.86 * (1 - t) ** 1.15 + 0.02
        thick = 0.42 * (1 - t) ** 0.95 + 0.05
        c = Vector((0, 0.80 - math.cos(a) * r, math.sin(a) * r * 1.02 - 0.05))
        tone = stripe if i % 5 == 0 else (deep if i % 5 == 3 else shell)
        rings.append((c, thick * (1.02 + 0.5 * t), thick, tone))
        out = Vector((0, -math.cos(a), math.sin(a)))
        seam.append(c + out * (thick + 0.005))
    house.loft(rings, 11, caps=True)
    house.tube(seam[: int(steps * 0.52)], 0.030, GLOW, 5)
    for i in range(1, int(steps * 0.44), 4):  # Stacheln auf dem Ruecken
        a = -0.35 + i / steps * turns * TAU
        if math.cos(a) > 0.45:
            continue
        out = Vector((0, -math.cos(a), math.sin(a)))
        house.spike(seam[i] - out * 0.05, seam[i] + out * 0.27, 0.095, BRASS, WHITE, 5)
    for s in SIDES:
        house.port((s * 0.47, 0.80, -0.05), (s, 0.05, 0), 0.17, HOT, COPPER, 14, 5)
        for k in range(6):
            a = TAU * k / 6
            house.ball((s * 0.50, 0.80 + math.sin(a) * 0.235, -0.05 + math.cos(a) * 0.235), 0.028, BRASS, 6, 4)

    head = Model("snailHead")  # Ursprung am Hals
    head.ball((0, 0.10, 0.20), (0.34, 0.31, 0.36), lambda d: belly if d.y < -0.35 else (spots if d.y > 0.78 else skin), 12, 8)
    # Maul: dunkler Schlund mit Raspelzaehnen
    head.ball((0, -0.03, 0.44), (0.25, 0.15, 0.13), DARK, 11, 6)
    # Wulstige Lippen, Backen und Stirnfalten
    head.tube([(0.265 * math.cos(TAU * k / 18), -0.03 + 0.165 * math.sin(TAU * k / 18), 0.505 - 0.42 * (0.265 * math.cos(TAU * k / 18)) ** 2 * 4) for k in range(19)], 0.034, mix(skin, spots, 0.35), 7)
    head.pair((0.255, 0.065, 0.375), (0.085, 0.075, 0.075), mix(skin, WHITE, 0.10))
    head.pair((0.060, 0.120, 0.548), (0.020, 0.014, 0.014), DARK, 6, 4)
    for k in range(2):
        head.tube([(-0.16, 0.295 + 0.045 * k, 0.410 - 0.055 * k), (0, 0.325 + 0.045 * k, 0.428 - 0.055 * k), (0.16, 0.295 + 0.045 * k, 0.410 - 0.055 * k)], [0.008, 0.018, 0.008], deep, 6)
    for k in range(7):
        x = (k - 3) * 0.070
        head.spike((x, 0.095 - abs(x) * 0.18, 0.505 - abs(x) * 0.25), (x * 0.95, -0.015, 0.575 - abs(x) * 0.25), 0.036, WHITE, WHITE, 4)
        if k < 6:
            head.spike((x + 0.035, -0.150 + abs(x) * 0.12, 0.495 - abs(x) * 0.25), (x + 0.035, -0.055, 0.565 - abs(x) * 0.25), 0.032, WHITE, WHITE, 4)
    for s in SIDES:
        head.loft([((s * 0.03, 0.165, 0.500), 0.030, 0.040, deep), ((s * 0.17, 0.235, 0.455), 0.045, 0.050, deep), ((s * 0.31, 0.330, 0.330), 0.030, 0.035, deep)], 6)
        head.tube([(s * 0.17, -0.06, 0.45), (s * 0.27, -0.13, 0.62), (s * 0.31, -0.10, 0.74)], [0.050, 0.035, 0.028], skin, 6)
        head.ball((s * 0.31, -0.10, 0.75), 0.045, spots, 6, 5)

    stalk = Model("snailEye")  # Ursprung am Kopf, Stiel nach +y
    stalk.loft([((0, 0, 0), 0.075, 0.075, skin), ((0, 0.20, 0.03), 0.050, 0.050, skin), ((0, 0.42, 0.04), 0.045, 0.045, skin), ((0, 0.56, 0.05), 0.085, 0.085, skin)], 8)
    stalk.ball((0, 0.66, 0.06), (0.135, 0.135, 0.13), HOT, 11, 8)
    stalk.ball((0, 0.655, 0.165), (0.032, 0.080, 0.035), DARK, 7, 6)
    stalk.loft([((-0.14, 0.735, 0.10), 0.030, 0.055, deep), ((0, 0.765, 0.125), 0.040, 0.085, deep), ((0.14, 0.785, 0.10), 0.030, 0.055, deep)], 7)

    wheel = Model("snailWheel")  # Achse x, Radius .5
    profile = [(-0.17, 0.30), (-0.20, 0.42), (-0.15, 0.475), (0.15, 0.475), (0.20, 0.42), (0.17, 0.30)]
    count = 18
    for k in range(count):
        a, b = TAU * k / count, TAU * (k + 1) / count
        for (x0, r0), (x1, r1) in zip(profile, profile[1:]):
            wheel.face([(x0, r0 * math.cos(a), r0 * math.sin(a)), (x1, r1 * math.cos(a), r1 * math.sin(a)), (x1, r1 * math.cos(b), r1 * math.sin(b)), (x0, r0 * math.cos(b), r0 * math.sin(b))], RUBBER)
        m = (a + b) / 2
        for s in SIDES:  # grobes Pfeilprofil
            wheel.box((s * 0.085, 0.482 * math.cos(m + s * 0.05), 0.482 * math.sin(m + s * 0.05)), (0.17, 0.055, 0.075), mix(RUBBER, STEEL, 0.25), (m, 0, 0))
    for s in SIDES:
        wheel.torus((s * 0.185, 0, 0), (1, 0, 0), 0.355, 0.020, GLOW, 18, 4)
        wheel.torus((s * 0.150, 0, 0), (1, 0, 0), 0.285, 0.035, COPPER, 16, 5)
        wheel.ball((s * 0.145, 0, 0), (0.075, 0.095, 0.095), BRASS, 9, 6)
        for k in range(5):
            a = TAU * k / 5
            wheel.tube([(s * 0.15, 0, 0), (s * 0.15, 0.28 * math.cos(a), 0.28 * math.sin(a))], [0.050, 0.035], COPPER, 5)


# ---------------------------------------------------------------- Jeti: zotteliger Riese auf dem Schwebebrett
def yeti():
    fur, shade, skin = (0.93, 0.96, 1.0), (0.62, 0.74, 0.92), (0.30, 0.36, 0.52)
    ice = (0.70, 0.92, 1.0)

    def shag(model, centre, r, count, long, z=0.0, lean=0.35, phase=0.0, width=0.10):
        """Kranz aus haengenden Fellzotteln um einen Koerperteil."""
        for k in range(count):
            a = TAU * (k + phase) / count
            d = Vector((math.cos(a), 0, math.sin(a)))
            p = Vector(centre) + Vector((d.x * r[0], 0, d.z * r[1]))
            tone = fur if (k * 7) % 3 else shade
            model.spike(p, p + d * long * lean + Vector((0, -long, z)), width, tone, shade if tone == fur else fur, 4, 0.5)

    board = Model("yetiBoard")  # Oberseite bei y = 0, Laenge 2.2 entlang z
    wide, deck, under = 0.33, (0.16, 0.42, 0.62), (0.08, 0.16, 0.30)
    outline = [(-1.12, 0.21, 0.10), (-0.98, 0.10, 0.24), (-0.74, 0.015, 0.32), (-0.35, 0.0, wide), (0.35, 0.0, wide), (0.74, 0.015, 0.32), (0.98, 0.10, 0.24), (1.12, 0.21, 0.10)]
    for (z0, y0, w0), (z1, y1, w1) in zip(outline, outline[1:]):
        board.face([(-w0, y0, z0), (w0, y0, z0), (w1, y1, z1), (-w1, y1, z1)], deck)
        board.face([(-w0, y0 - 0.075, z0), (w0, y0 - 0.075, z0), (w1, y1 - 0.075, z1), (-w1, y1 - 0.075, z1)], under)
        for s in SIDES:
            board.face([(s * w0, y0, z0), (s * w1, y1, z1), (s * w1, y1 - 0.075, z1), (s * w0, y0 - 0.075, z0)], HOT)
    for z0, w0, z1, w1 in ((-1.12, 0.10, -1.12, 0.10), (1.12, 0.10, 1.12, 0.10)):
        board.face([(-w0, 0.21, z0), (w0, 0.21, z0), (w0, 0.135, z0), (-w0, 0.135, z0)], HOT)
    for k in range(5):  # Blitzmuster auf dem Deck
        z = -0.60 + k * 0.26
        board.face([(-0.20, 0.006, z), (0.05, 0.006, z + 0.10), (0.20, 0.006, z + 0.20), (-0.04, 0.006, z + 0.11)], ice)
    for z in (-0.62, 0.62):  # Schwebetriebwerke statt Rollen
        board.box((0, -0.12, z), (0.20, 0.10, 0.20), STEEL)
        for s in SIDES:
            board.loft([((s * 0.24, -0.10, z), 0.13, 0.13, COPPER), ((s * 0.24, -0.20, z), 0.16, 0.16, COPPER), ((s * 0.24, -0.24, z), 0.13, 0.13, DARK)], 10)
            board.ball((s * 0.24, -0.245, z), (0.115, 0.045, 0.115), GLOW, 10, 5)
            board.torus((s * 0.24, -0.215, z), (0, 1, 0), 0.155, 0.022, BRASS, 12, 4)

    body = Model("yetiBody")  # Ursprung am Becken
    body.loft(
        [
            ((0, -0.20, -0.02), 0.30, 0.27, shade),
            ((0, 0.00, 0.00), 0.40, 0.34, fur),
            ((0, 0.28, 0.02), 0.45, 0.39, fur),
            ((0, 0.58, 0.02), 0.56, 0.43, fur),
            ((0, 0.86, -0.02), 0.62, 0.42, fur),
            ((0, 1.08, -0.05), 0.46, 0.34, fur),
            ((0, 1.22, -0.02), 0.26, 0.24, fur),
        ],
        13,
    )
    for y, r, count, long, phase in (
        (1.12, (0.44, 0.33), 15, 0.36, 0.0), (0.90, (0.60, 0.42), 18, 0.36, 0.5), (0.66, (0.57, 0.43), 18, 0.36, 0.0),
        (0.42, (0.49, 0.41), 16, 0.36, 0.5), (0.18, (0.43, 0.37), 15, 0.38, 0.0), (-0.04, (0.37, 0.32), 14, 0.38, 0.5),
    ):  # fmt: skip
        shag(body, (0, y, 0), r, count, long, lean=0.22, phase=phase, width=0.115)
    # Brustplatte aus blauer Haut, Gurt mit Kaeltebatterie
    body.ball((0, 0.70, 0.30), (0.34, 0.25, 0.17), lambda d: mix(skin, ice, 0.22 if d.y > 0.2 else 0.0), 11, 7)
    body.tube([(-0.50, 1.00, 0.24), (-0.10, 0.66, 0.49), (0.30, 0.30, 0.43), (0.46, 0.08, 0.16)], 0.045, (0.55, 0.28, 0.16), 6)
    body.port((-0.06, 0.62, 0.50), (0, 0.1, 1), 0.085, GLOW, BRASS, 12, 5)

    head = Model("yetiHead")  # Ursprung am Hals
    head.ball((0, 0.20, 0.02), (0.36, 0.36, 0.34), lambda d: shade if d.y < -0.4 else fur, 13, 9)
    head.ball((0, 0.15, 0.20), (0.27, 0.23, 0.20), lambda d: mix(skin, DARK, 0.25) if d.y < -0.3 else skin, 12, 8)
    head.loft([((-0.25, 0.32, 0.27), 0.045, 0.045, shade), ((-0.13, 0.275, 0.375), 0.060, 0.060, shade), ((0, 0.225, 0.415), 0.052, 0.052, shade), ((0.13, 0.275, 0.375), 0.060, 0.060, shade), ((0.25, 0.32, 0.27), 0.045, 0.045, shade)], 7)
    head.ball((0, 0.145, 0.40), (0.075, 0.055, 0.05), mix(skin, DARK, 0.5), 8, 5)
    for s in SIDES:
        head.ball((s * 0.125, 0.190, 0.365), (0.062, 0.045, 0.040), HOT, 9, 6)
        head.ball((s * 0.112, 0.186, 0.400), (0.017, 0.030, 0.015), DARK, 6, 4)
        head.lids((s * 0.125, 0.190, 0.362), 0.047, (s * 0.25, 0, 1), mix(skin, WHITE, 0.10), False, wide=1.25)
        # Wangenknochen, Nasenflügel und Falten bis zum Maul
        head.ball((s * 0.165, 0.095, 0.335), (0.075, 0.048, 0.055), mix(skin, WHITE, 0.14), 9, 6)
        head.ball((s * 0.046, 0.130, 0.425), (0.034, 0.030, 0.030), mix(skin, DARK, 0.32), 7, 5)
        head.ball((s * 0.036, 0.122, 0.452), (0.013, 0.012, 0.010), (0.02, 0.02, 0.03), 5, 4)
        head.tube([(s * 0.070, 0.115, 0.415), (s * 0.120, 0.050, 0.392), (s * 0.128, -0.010, 0.362)], [0.007, 0.013, 0.006], mix(skin, DARK, 0.5), 5)
        # Hoerner mit Kupferringen
        head.loft([((s * 0.27, 0.36, 0.0), 0.085, 0.085, skin), ((s * 0.46, 0.45, 0.02), 0.070, 0.070, skin), ((s * 0.57, 0.62, 0.07), 0.045, 0.045, ice), ((s * 0.54, 0.80, 0.13), 0.006, 0.006, ice)], 8)
        head.torus((s * 0.36, 0.405, 0.01), (s * 0.9, 0.45, 0), 0.082, 0.020, COPPER, 10, 4)
        head.spike((s * 0.105, -0.005, 0.375), (s * 0.120, -0.110, 0.430), 0.028, WHITE, WHITE, 5)
    for k in range(5):
        x = (k - 2) * 0.052
        head.spike((x, 0.005, 0.395 - abs(x) * 0.3), (x, -0.045, 0.405 - abs(x) * 0.3), 0.022, WHITE, WHITE, 4)
    for k in range(17):  # Maehne
        a = TAU * k / 17
        d = Vector((math.cos(a), math.sin(a), 0))
        if d.y < -0.55:
            continue
        p = Vector((0, 0.20, 0.07)) + d * 0.30
        head.spike(p, p + d * 0.20 + Vector((0, -0.05, -0.12)), 0.095, fur if k % 3 else shade, shade, 4, 0.5)
    for k in range(4):
        head.spike(((k - 1.5) * 0.09, 0.50, 0.10), ((k - 1.5) * 0.15, 0.74 - abs(k - 1.5) * 0.05, -0.03), 0.085, fur, shade, 4, 0.5)

    jaw = Model("yetiJaw")  # Ursprung am Kiefergelenk, zeigt nach vorne
    jaw.loft([((0, 0, 0), 0.19, 0.060, skin), ((0, -0.015, 0.13), 0.18, 0.062, skin), ((0, -0.005, 0.24), 0.115, 0.050, skin)], 9)
    jaw.ball((0, 0.045, 0.10), (0.125, 0.022, 0.11), (0.86, 0.30, 0.40), 8, 4)
    for s in SIDES:
        jaw.spike((s * 0.125, 0.030, 0.185), (s * 0.150, 0.190, 0.215), 0.036, WHITE, WHITE, 5)
        jaw.spike((s * 0.050, 0.030, 0.230), (s * 0.052, 0.090, 0.245), 0.022, WHITE, WHITE, 4)
    for k in range(7):  # Bart
        x = (k - 3) * 0.060
        jaw.spike((x, -0.035, 0.20 - abs(x) * 0.5), (x * 1.2, -0.27 + abs(x) * 0.5, 0.22 - abs(x) * 0.4), 0.052, fur if k % 2 else shade, shade, 4, 0.5)

    def limb(name, length, r0, r1, long, rows, count):
        part = Model(name)  # von 0 nach -y
        part.loft([((0, 0.06, 0), r0 * 0.7, r0 * 0.7, fur), ((0, -length * 0.15, 0), r0, r0, fur), ((0, -length * 0.7, 0), r1 * 1.05, r1 * 1.05, fur), ((0, -length, 0), r1, r1, shade)], 9)
        for row in range(rows):
            t = row / rows
            r = r0 + (r1 - r0) * t
            shag(part, (0, -0.02 - length * t * 0.92, 0), (r * 0.92, r * 0.92), count, long, lean=0.28, phase=0.5 * (row % 2), width=0.075)
        return part

    limb("yetiArm", 0.62, 0.20, 0.15, 0.25, 3, 9)
    limb("yetiFore", 0.58, 0.17, 0.12, 0.24, 3, 9).torus((0, -0.56, 0), (0, 1, 0), 0.125, 0.032, COPPER, 12, 5)
    limb("yetiThigh", 0.46, 0.22, 0.17, 0.24, 3, 10)
    shin = limb("yetiShin", 0.44, 0.17, 0.14, 0.22, 2, 9)
    shin.ball((0, -0.44, 0.09), (0.15, 0.085, 0.25), lambda d: skin if d.z > 0.2 else fur, 10, 6)
    for x in (-0.09, 0.0, 0.09):
        shin.spike((x, -0.44, 0.30), (x * 1.15, -0.49, 0.41), 0.036, ice, WHITE, 5)

    # Pranke: Handteller in der Mitte, Finger ringsum. Die Achse y ist die Drehachse, die Krallen zeigen in Drehrichtung.
    hand = Model("yetiHand")
    hand.ball((0, 0, 0), (0.150, 0.085, 0.150), skin, 11, 6)
    hand.torus((0, 0.045, 0), (0, 1, 0), 0.095, 0.024, COPPER, 12, 5)
    hand.ball((0, 0.075, 0), (0.060, 0.035, 0.060), GLOW, 9, 5)
    for k in range(8):
        a = TAU * k / 8
        d, t = Vector((math.cos(a), 0, math.sin(a))), Vector((-math.sin(a), 0, math.cos(a)))
        hand.loft([(d * 0.11, 0.050, 0.045, skin), (d * 0.215 + t * 0.015, 0.046, 0.042, skin), (d * 0.285 + t * 0.045, 0.040, 0.034, skin)], 6)
        # Kralle als Saegezahn
        base, tip = d * 0.27 + t * 0.035, d * 0.42 + t * 0.175
        for s in SIDES:
            hand.face([base - t * 0.055, base + d * 0.075 + t * 0.02, tip, base + Vector((0, s * 0.030, 0))], CHROME)
            hand.face([base + d * 0.075 + t * 0.02, tip, base + Vector((0, s * 0.030, 0)) + d * 0.02], ice)

    # Schein des drehenden Blattes: gezackter Ring, liegt halb offen ueber der Pranke
    blur = Model("yetiSpin", 0.02)
    teeth = 24
    for k in range(teeth):
        a, b, m = (TAU * (k + q) / teeth for q in (0, 0.62, 0.95))
        at = lambda r, w, y=0.0: (r * math.cos(w), y, r * math.sin(w))
        blur.face([at(0.36, a), at(0.36, b), at(0.44, b)], ice)
        blur.face([at(0.36, a), at(0.44, b), at(0.52, m)], GLOW if k % 3 == 0 else WHITE)


# ---------------------------------------------------------------- Koenigstintenfisch
def squid():
    skin, light, deep = (0.88, 0.34, 0.50), (1.0, 0.72, 0.72), (0.52, 0.16, 0.42)
    gold, robe, ermine = (1.0, 0.76, 0.20), (0.40, 0.16, 0.62), (0.98, 0.96, 0.92)

    body = Model("squidBody")  # Ursprung am Boden der Glocke, Kopf sitzt bei y = .92
    body.loft(
        [
            ((0, -0.04, 0), 0.40, 0.40, deep),
            ((0, 0.10, 0), 0.47, 0.47, skin),
            ((0, 0.32, 0), 0.42, 0.42, skin),
            ((0, 0.58, 0), 0.31, 0.31, skin),
            ((0, 0.80, 0), 0.22, 0.22, skin),
            ((0, 0.96, 0), 0.19, 0.19, deep),
        ],
        14,
        pattern=lambda i, k, h, c: light if (i * 3 + k * 5) % 9 == 0 else c,
    )
    # Umhang mit Hermelinkragen, vorne offen
    for k in range(13):
        a, b = PI / 2 + 0.55 + (TAU - 1.1) * k / 13, PI / 2 + 0.55 + (TAU - 1.1) * (k + 1) / 13
        rows = [(0.82, 0.25), (0.55, 0.40), (0.25, 0.54), (-0.05, 0.64 + 0.04 * (k % 2))]
        for (y0, r0), (y1, r1) in zip(rows, rows[1:]):
            body.face([(r0 * math.cos(a), y0, r0 * math.sin(a)), (r0 * math.cos(b), y0, r0 * math.sin(b)), (r1 * math.cos(b), y1, r1 * math.sin(b)), (r1 * math.cos(a), y1, r1 * math.sin(a))], robe if k % 2 else mix(robe, DARK, 0.18))
        r, y = 0.65, -0.05
        body.face([(r * math.cos(a), y + 0.05, r * math.sin(a)), (r * math.cos(b), y + 0.05, r * math.sin(b)), (r * 1.03 * math.cos(b), y - 0.05, r * 1.03 * math.sin(b)), (r * 1.03 * math.cos(a), y - 0.05, r * 1.03 * math.sin(a))], gold)
    body.torus((0, 0.83, 0), (0, 1, 0), 0.265, 0.082, ermine, 16, 6)
    for k in range(9):
        a = TAU * k / 9
        body.spike((0.30 * math.cos(a), 0.87, 0.30 * math.sin(a)), (0.37 * math.cos(a), 0.79, 0.37 * math.sin(a)), 0.022, DARK, DARK, 4)
    body.port((0, 0.72, 0.345), (0, 0.15, 1), 0.070, GLOW, gold, 12, 5)

    # Fangarm aus zwei Teilen, jeweils nach +z, Saugnaepfe unten
    root = Model("squidArm")  # Laenge .42
    root.loft([((0, 0, -0.03), 0.105, 0.095, skin), ((0, 0, 0.16), 0.095, 0.085, skin), ((0, 0, 0.42), 0.070, 0.062, skin)], 8, belly=light, level=-0.4)
    tip = Model("squidTip")  # Laenge .5, Spitze eingerollt
    tip.loft([((0, 0, -0.02), 0.070, 0.062, skin), ((0, 0.01, 0.20), 0.052, 0.046, skin), ((0, 0.05, 0.38), 0.034, 0.030, deep), ((0, 0.13, 0.46), 0.022, 0.020, deep), ((0, 0.19, 0.41), 0.010, 0.010, deep)], 8, belly=light, level=-0.4)
    for part, rows, r in ((root, (0.06, 0.18, 0.30), 0.030), (tip, (0.05, 0.16, 0.27), 0.022)):
        for z in rows:
            for s in SIDES:
                part.torus((s * 0.040, -0.070 + 0.03 * z, z), (0, -1, 0), r * 0.75, r * 0.35, ermine, 7, 4)

    # Monitor: bauchige Bildroehre in Kupfer und Emaille, Krone obenauf, Antennen
    case = Model("squidMonitor")  # Ursprung am Hals
    teal = (0.14, 0.38, 0.46)
    front, back_ = [(-0.58, 0.06), (0.58, 0.06), (0.62, 0.47), (0.58, 0.88), (-0.58, 0.88), (-0.62, 0.47)], [(-0.34, 0.20), (0.34, 0.20), (0.37, 0.47), (0.34, 0.74), (-0.34, 0.74), (-0.37, 0.47)]
    layers = [(0.36, front, 1.0), (0.05, front, 1.0), (-0.30, back_, 1.08), (-0.42, back_, 0.8)]
    for (z0, p0, s0), (z1, p1, s1) in zip(layers, layers[1:]):
        for k in range(6):
            n = (k + 1) % 6
            q = lambda p, s, z: (p[0] * s, 0.47 + (p[1] - 0.47) * s, z)
            case.face([q(p0[k], s0, z0), q(p0[n], s0, z0), q(p1[n], s1, z1), q(p1[k], s1, z1)], teal if z0 > 0 else mix(teal, DARK, 0.35))
    case.face([(p[0] * 0.8, 0.47 + (p[1] - 0.47) * 0.8, -0.42) for p in back_], DARK)
    # Rahmen um die Bildflaeche (innen 1.0 x .66 um (0, .47))
    inner = [(-0.50, 0.14), (0.50, 0.14), (0.525, 0.47), (0.50, 0.80), (-0.50, 0.80), (-0.525, 0.47)]
    for k in range(6):
        n = (k + 1) % 6
        case.face([(*front[k], 0.36), (*front[n], 0.36), (front[n][0] * 0.965, 0.47 + (front[n][1] - 0.47) * 0.965, 0.42), (front[k][0] * 0.965, 0.47 + (front[k][1] - 0.47) * 0.965, 0.42)], COPPER)
        case.face([(front[k][0] * 0.965, 0.47 + (front[k][1] - 0.47) * 0.965, 0.42), (front[n][0] * 0.965, 0.47 + (front[n][1] - 0.47) * 0.965, 0.42), (*inner[n], 0.40), (*inner[k], 0.40)], BRASS)
        case.face([(*inner[k], 0.40), (*inner[n], 0.40), (*inner[n], 0.33), (*inner[k], 0.33)], DARK)
    case.torus((0, 0.05, 0), (0, 1, 0), 0.215, 0.055, COPPER, 14, 5)
    for s in SIDES:
        for k in range(3):
            case.ball((s * 0.605, 0.34 + k * 0.13, 0.20), (0.035, 0.035, 0.035), (HOT, GLOW, BRASS)[k], 7, 5)
        case.tube([(s * 0.42, 0.86, -0.08), (s * 0.62, 1.10, -0.14), (s * 0.70, 1.30, -0.10)], [0.022, 0.015, 0.012], STEEL, 5)
        case.ball((s * 0.70, 1.33, -0.10), 0.048, HOT, 8, 6)
    # Krone
    crown = [(0, 0.90, 0.02)]
    case.loft([((0, 0.86, 0.02), 0.34, 0.27, gold), ((0, 1.00, 0.02), 0.36, 0.29, gold)], 14, caps=False)
    case.torus((0, 0.885, 0.02), (0, 1, 0), 0.315, 0.045, ermine, 16, 5)
    for k in range(7):
        a = TAU * k / 7 + PI / 2
        d = Vector((math.cos(a), 0, math.sin(a) * 0.82))
        case.spike(Vector((0, 0.96, 0.02)) + d * 0.35, Vector((0, 1.27, 0.02)) + d * 0.41, 0.115, gold, HOT, 4, 0.4)
        case.ball(Vector((0, 1.29, 0.02)) + d * 0.41, 0.040, (GLOW, (1.0, 0.30, 0.42))[k % 2], 7, 5)

    # Bilder der Bildroehre: ein Tintenfischkopf aus grossen Bildpunkten, 24 x 16, je Stimmung und Bewegungsphase
    def screen(name, mood, phase):
        art = Model(name, 0)
        w, h = 24, 16
        ground, line = (0.03, 0.07, 0.15), (0.05, 0.12, 0.22)
        if mood in ("angry", "cast"):
            ground, line = (0.16, 0.03, 0.10), (0.24, 0.05, 0.13)
        main = {"calm": GLOW, "blink": GLOW, "angry": (1.0, 0.25, 0.45), "cast": (1.0, 0.25, 0.45), "hurt": WHITE, "laugh": GLOW}[mood]
        soft = mix(main, ground, 0.45)
        grid = [[None] * w for _ in range(h)]

        def dot(x, y, color):
            if 0 <= x < w and 0 <= y < h:
                grid[y][x] = color

        bob = int(round(math.sin(phase * TAU / 4) * 0.8)) if mood != "hurt" else 0
        # Mantel mit Flossen, Zeile 0 ist oben
        for row, half in enumerate((1, 2, 3, 4, 5, 5, 6, 6, 6, 5)):
            for x in range(-half, half):
                dot(12 + x, 1 + row + bob, soft if x in (-half, half - 1) else main)
        for row, reach in ((3, 1), (4, 2), (5, 3), (6, 2)):
            flap = (phase % 2) if mood != "calm" else (phase // 2)
            for k in range(reach):
                for s in (0, 1):
                    x = 12 - (5 + k) - 1 if s == 0 else 12 + (5 + k)
                    dot(x, row - flap + bob, soft)
        # Fangarme: jede Spalte schwingt versetzt
        for arm in range(6):
            x = 7 + arm * 2
            long = 4 + (1 if arm in (1, 4) else 0)
            for k in range(long):
                sway = int(round(math.sin(phase * TAU / 4 + arm * 1.3 + k * 0.9) * (0.4 + 0.3 * k)))
                dot(x + sway, 11 + k + bob, main if k % 2 == 0 else soft)
        # Augen
        for s in SIDES:
            left = 7 if s < 0 else 14
            y = 5 + bob
            if mood == "blink":
                for k in range(3):
                    dot(left + k, y + 1, DARK)
            elif mood == "laugh":
                for k, up in enumerate((1, 0, 1)):
                    dot(left + k, y + up, DARK)
            elif mood == "hurt":
                for k in range(3):
                    dot(left + k, y + k, (1.0, 0.2, 0.3))
                    dot(left + 2 - k, y + k, (1.0, 0.2, 0.3))
            else:
                angry = mood in ("angry", "cast")
                for a in range(3):
                    for b in range(3):
                        dot(left + a, y + b, HOT if angry else WHITE)
                look = 1 if angry else (0, 1, 2, 1)[phase % 4]
                dot(left + look, y + 1, DARK)
                dot(left + look, y + 2, DARK)
                if angry:  # zornige Brauen fallen nach innen ab
                    for a in range(4):
                        x = left - 1 + a if s < 0 else left + 3 - a
                        dot(x, y - 2 + (a + 1) // 2, DARK)
        if mood in ("cast", "laugh"):
            for x in range(10, 14):
                for y in range(8, 10 + phase % 2):
                    dot(x, y + bob, DARK)
            dot(10, 8 + bob, WHITE)
            dot(13, 8 + bob, WHITE)
        elif mood == "angry":
            for x in range(9, 15):
                dot(x, 9 + bob, DARK if (x + phase) % 2 else WHITE)
        if mood in ("calm", "cast"):  # aufsteigende Blaeschen
            for k, x in enumerate((2, 21, 4, 19)):
                dot(x, (13 - phase * 3 - k * 5) % 16, WHITE if mood == "calm" else HOT)
        px, py = 1.0 / w, 0.66 / h

        def cell(x0, x1, y, color, z):
            top = 0.80 - y * py
            slide = 0.05 * ((y * 7) % 5 - 2) if mood == "hurt" and y % 3 == 0 else 0
            a, b = max(-0.5, -0.5 + x0 * px + slide), min(0.5, -0.5 + x1 * px + slide)
            inset = 0.10 * px if color not in (ground, line) else 0
            art.face([(a + inset, top - inset, z), (b - inset, top - inset, z), (b - inset, top - py + inset, z), (a + inset, top - py + inset, z)], color)

        for y in range(h):
            cell(0, w, y, line if y % 2 else ground, 0.345)
            x = 0
            while x < w:
                if grid[y][x] is None:
                    x += 1
                    continue
                end = x
                while end < w and grid[y][end] == grid[y][x]:
                    end += 1
                cell(x, end, y, grid[y][x], 0.352)
                x = end

    for phase in range(4):
        screen("squidFace%d" % phase, "calm", phase)
    screen("squidFace4", "blink", 0)
    for phase in range(4):
        screen("squidFace%d" % (5 + phase), "angry", phase)
    screen("squidFace9", "cast", 0)
    screen("squidFace10", "cast", 1)
    screen("squidFace11", "hurt", 0)

    # Zepter: Ursprung am Griff, oben ein Blasring, in dem die Blaeschen entstehen
    staff = Model("squidScepter")
    staff.tube([(0, -0.62, 0), (0, -0.05, 0), (0, 0.72, 0)], [0.030, 0.036, 0.032], gold, 8)
    for y in (-0.60, -0.16, 0.16, 0.66):
        staff.torus((0, y, 0), (0, 1, 0), 0.040, 0.020, BRASS if y != 0.66 else (1.0, 0.30, 0.42), 10, 5)
    staff.ball((0, -0.66, 0), 0.055, (1.0, 0.30, 0.42), 8, 6)
    staff.torus((0, 0.94, 0), (0, 0, 1), 0.20, 0.032, gold, 18, 6)
    staff.torus((0, 0.94, 0), (0, 0, 1), 0.155, 0.014, GLOW, 18, 4)
    for k in range(5):
        a = PI * k / 4
        d = Vector((math.cos(a), math.sin(a), 0))
        staff.spike(Vector((0, 0.94, 0)) + d * 0.21, Vector((0, 0.94, 0)) + d * 0.34, 0.040, gold, HOT, 4)

    # Blubberblase: liegt in der Ebene z = 0 und wird immer zur Kamera gedreht. Radius 1, in der Mitte offen.
    bubble = Model("squidBubble", 0)
    pink, violet = (1.0, 0.45, 0.75), (0.55, 0.45, 1.0)
    seg = 20
    at = lambda r, k: (r * math.cos(TAU * k / seg), r * math.sin(TAU * k / seg), 0)
    for k in range(seg):
        thick = 0.13 + 0.07 * math.sin(TAU * k / seg + 0.9)
        bubble.face([at(1, k), at(1, k + 1), at(1 - thick * 0.55, k + 1), at(1 - thick * 0.55, k)], GLOW)
        bubble.face([at(1 - thick * 0.55, k), at(1 - thick * 0.55, k + 1), at(1 - thick, k + 1), at(1 - thick, k)], pink if k % 10 < 5 else violet)
    for k in range(3):
        bubble.face([at(0.70, 6.2 + k), at(0.70, 7.2 + k), at(0.50, 7.0 + k), at(0.50, 6.4 + k)], WHITE)
    bubble.face([at(0.62, 16.2), at(0.62, 17.2), at(0.50, 16.7)], WHITE)


# ---------------------------------------------------------------- Iglu-Tuer
def igloo_door():
    """Schiebetuer im Eingangstunnel (lichte Weite 1.86 x 2.08). Ursprung unten in der Mitte, Aussenseite +z."""
    teal, frost = (0.16, 0.42, 0.50), (0.62, 0.71, 0.80)
    door = Model("iglooDoor")

    def arch(w, h, low=-0.25):
        side = [(w, low), (w, 0.55), (w, 1.05)]
        bow = [(w * math.cos(q * PI / 10), 1.05 + (h - 1.05) * math.sin(q * PI / 10)) for q in range(1, 10)]
        return side + bow + [(-x, y) for x, y in reversed(side)]

    outer, frame, panel = arch(0.91, 2.06), arch(0.80, 1.94, -0.14), arch(0.74, 1.88, -0.08)
    middle = (0.0, 0.95)
    for k in range(len(outer)):  # letzte Kante: Schwelle unten
        n = (k + 1) % len(outer)
        door.face([(*outer[k], 0.05), (*outer[n], 0.05), (*frame[n], 0.10), (*frame[k], 0.10)], COPPER)
        door.face([(*frame[k], 0.10), (*frame[n], 0.10), (*panel[n], 0.04), (*panel[k], 0.04)], BRASS)
        door.face([(*panel[k], 0.04), (*panel[n], 0.04), (*middle, 0.055)], teal if k % 2 else mix(teal, DARK, 0.12))
        door.face([(*outer[k], 0.05), (*outer[n], 0.05), (*outer[n], -0.08), (*outer[k], -0.08)], frost)
        door.face([(*outer[k], -0.08), (*outer[n], -0.08), (*middle, -0.08)], frost)
    # Querriegel mit Schloss: sichtbar verschlossen
    door.box((0, 0.72, 0.12), (1.62, 0.15, 0.09), BRASS)
    for s in SIDES:
        door.box((s * 0.70, 0.72, 0.15), (0.13, 0.27, 0.10), COPPER)
        door.ball((s * 0.70, 0.80, 0.205), 0.026, (1.0, 0.95, 0.8), 6, 4)
        door.ball((s * 0.70, 0.64, 0.205), 0.026, (1.0, 0.95, 0.8), 6, 4)
    door.box((0, 0.70, 0.19), (0.26, 0.24, 0.08), COPPER)
    door.torus((0, 0.83, 0.19), (0, 0, 1), 0.085, 0.024, STEEL, 12, 5)
    door.ball((0, 0.71, 0.235), (0.030, 0.045, 0.012), DARK, 7, 5)
    # Bullauge mit Mondsichel: Nachtruhe
    door.torus((0, 1.36, 0.085), (0, 0, 1), 0.30, 0.050, COPPER, 18, 5)
    glass = Vector((0, 1.36, 0.075))
    for k in range(18):
        a, b = TAU * k / 18, TAU * (k + 1) / 18
        door.face([glass, glass + Vector((math.cos(a), math.sin(a), 0)) * 0.29, glass + Vector((math.cos(b), math.sin(b), 0)) * 0.29], (0.10, 0.14, 0.32))
    moon = [Vector((math.cos(a), math.sin(a), 0)) * 0.19 for a in [0.9 + (TAU - 1.8) * k / 14 for k in range(15)]]
    cut = [Vector((0.085, 0, 0)) + Vector((math.cos(a), math.sin(a), 0)) * 0.150 for a in [1.32 + (TAU - 2.64) * k / 14 for k in range(15)]]
    for k in range(14):
        door.face([glass + p + Vector((-0.02, 0, 0.012)) for p in (moon[k], moon[k + 1], cut[k + 1], cut[k])], HOT)
    for x, y, r in ((0.13, 0.13, 0.026), (0.17, -0.02, 0.020), (0.09, -0.12, 0.022)):
        door.face([glass + Vector((x + r * dx, y + r * dy, 0.012)) for dx, dy in ((0, 1.6), (1, 0), (0, -1.6), (-1, 0))], WHITE)
    # Lueftungsschlitze: Hier zieht die gefilterte Luft der Station nach draussen
    for k in range(4):
        door.box((0, 0.16 + k * 0.085, 0.065), (0.78 - k * 0.05, 0.035, 0.03), GLOW if k == 1 else STEEL)


owl()
snail()
yeti()
squid()
igloo_door()

args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
target = args[0] if args else os.path.join(HERE, "..", "Unity", "Assets", "Resources", "NightModels.bytes")
lumen.save(target, [m.build() for m in models])
