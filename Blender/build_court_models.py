"""Baut drei Bewohner der Holzburg: Unity/Assets/Resources/CourtModels.bytes.

blender --background --factory-startup --python-exit-code 3 --python Blender/build_court_models.py
Optional hinter "--": anderer Zielpfad.

Werkzeuge und Farben kommen aus dem Kopf von build_realm_models.py, ebenso Glieder und Rumpf der Zweibeiner.
x = rechts, y = oben, z = vorne, 1 Einheit = 1 Meter, der Ursprung jedes Modells ist sein Drehpunkt.
  fro*     Frosch-Barde. Skelett wie alle Ritter: Hals (0, .62, 0), Schultern (+-.27, .50, 0), Hueften (+-.13, -.04, 0),
           Oberarm .28, Unterarm .27, Oberschenkel .42, Unterschenkel .42 bis zur Sohle.
           froThroat sitzt am Kopf bei THROAT, froLute: Ursprung Mitte der Decke, Hals nach +x, Decke nach +z.
  bad*     Dachs-Schmied, gleiches Skelett. badTail am Rumpf bei (0, -.02, -.17). Werkstatt mit Ursprung auf dem Boden.
  burg*    Burgschnecke. burgFoot hat den Ursprung in der Mitte auf dem Boden, burgTail setzt bei z = -CUT an,
           burgNeck bei z = +CUT. Nicht "snail*": so heisst schon die Cyborg-Schnecke aus build_night_creatures.py.
"""
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
source = open(os.path.join(HERE, "build_realm_models.py"), encoding="utf-8").read()
exec(compile(source.split("# ---------------------------------------------------------------- Erddrache")[0], os.path.join(HERE, "build_realm_models.py"), "exec"))

import beast_forms

# Oberflaeche und Kantenlaenge der neuen Tiere. Groeber als bei den Rittern, damit jede Figur unter 6000 Dreiecken bleibt
beast_forms.PELT.update({
    "fro": ("skin", 0.075), "froHead": ("skin", 0.060), "bad": ("fur", 0.085), "badHead": ("fur", 0.064),
    "badTail": ("fur", 0.050), "burg": ("skin", 0.075),
})
beast_forms.PLAIN += ("froLute", "froThroat", "badHammer", "badTongs", "badAnvil", "badBlade", "badForge", "burgShell", "burgFlag")

INK = (0.10, 0.08, 0.10)
THROAT = (0, 0.030, 0.125)  # Schallblase am Froschkopf
CUT, LAP = 0.35, 0.09  # Trennstellen der Schnecke und Ueberlappung
SEAT = (0, 0.40, -0.05)  # Auflagepunkt des Hauses auf dem Ruecken, im System von burgFoot


def borrow(script, name):
    """Holt eine Modellfunktion aus einem anderen Skript, ohne dessen uebrige Modelle zu bauen."""
    text = open(os.path.join(HERE, script), encoding="utf-8").read()
    body = re.search(r"^def %s\(.*?(?=^\S)" % name, text, re.S | re.M).group(0)
    exec(compile(body, os.path.join(HERE, script), "exec"), globals())
    return globals()[name]


limbs, torso = borrow("build_realm_models.py", "limbs"), borrow("build_realm_models.py", "torso")


# ---------------------------------------------------------------- Hilfen
def drop(*names):
    models[:] = [m for m in models if m.name not in names]


def patch(model, points, color):
    """Flaeche ohne doppelte Ecken."""
    points = [Vector(p) for p in points]
    points = [p for k, p in enumerate(points) if (p - points[k - 1]).length > 1e-5]
    if len(points) > 2:
        model.face(points, color)


def leaf(model, points, toward, color):
    """Einzelne Lage eines duennen Blatts, Vorderseite in Richtung toward."""
    points = [Vector(p) for p in points]
    n = sum((points[k].cross(points[(k + 1) % len(points)]) for k in range(len(points))), Vector())
    points = points if n.dot(Vector(toward)) > 0 else points[:1] + points[:0:-1]
    # Vierecke teilen, damit beide Lagen dieselbe Diagonale haben und sich nicht durchdringen
    for part in ([points[:3], [points[0], points[2], points[3]]] if len(points) == 4 else [points]):
        model.__dict__.setdefault("thin", set()).add(len(model.faces))
        patch(model, part, color)


def pane(model, points, color):
    """Flaeche als Faecher um ihre Mitte. So gilt sie beim Backen nicht als verdeckt, wenn nur ihr Rand im Rahmen steckt."""
    middle = sum((Vector(p) for p in points), Vector()) / len(points)
    weave(model, [points, [middle] * len(points)], color)


def weave(model, rows, tone, closed=True):
    """Flaeche durch Punktreihen gleicher Laenge. tone ist eine Farbe oder eine Funktion (Reihe, Spalte)."""
    count = len(rows[0])
    for i in range(len(rows) - 1):
        for k in range(count if closed else count - 1):
            n = (k + 1) % count
            patch(model, [rows[i][k], rows[i][n], rows[i + 1][n], rows[i + 1][k]], tone(i, k) if callable(tone) else tone)


def frame(look):
    f = Vector(look).normalized()
    u = (UP - f * UP.dot(f)).normalized()
    return f, u, u.cross(f)


def gem_eye(model, c, r, look, iris, back, pupil):
    """Grosses Auge ohne Weiss: Iris in Ringen, Pupille mit den Halbachsen pupil (quer, hoch) in Augenradien, Lichtpunkt."""
    c = Vector(c)
    f, u, w = frame(look)
    at = lambda a, b, s=1.0: c + (f * math.cos(a) + (u * math.sin(b) + w * math.cos(b)) * math.sin(a)) * r * s
    bands = [(0.0, None), (0.62, mix(iris, WHITE, 0.28)), (0.92, iris), (1.08, mix(iris, DARK, 0.62)), (1.75, back)]
    for (a0, _), (a1, tone) in zip(bands, bands[1:]):
        for k in range(12):
            b0, b1 = TAU * k / 12, TAU * (k + 1) / 12
            patch(model, [at(a0, b0), at(a1, b0), at(a1, b1), at(a0, b1)], tone)
    rim = [c + (f * 1.0 + w * pupil[0] * math.cos(TAU * k / 12) + u * pupil[1] * math.sin(TAU * k / 12)).normalized() * r * 1.04 for k in range(12)]
    for k in range(12):
        patch(model, [rim[k], rim[(k + 1) % 12], c + f * r * 1.10], INK)
    model.ball(c + (f * 0.92 + u * 0.42 - w * 0.30).normalized() * r * 1.06, r * 0.15, WHITE, 5, 4)


def lid(model, c, r, look, tone, start, end, cols=9, rows=3):
    """Lid als Schale von der Kante start bis end (Grad ueber der Blickrichtung), zu den Winkeln hin geschlossen."""
    c = Vector(c)
    f, u, w = frame(look)

    def at(e, a, s):
        e, a = math.radians(e), math.radians(a)
        return c + ((f * math.cos(e) + u * math.sin(e)) * math.cos(a) + w * math.sin(a)) * r * s

    grid = []
    for j in range(rows + 1):
        row = []
        for i in range(cols + 1):
            a = -82 + 164 * i / cols
            edge = start * (1 - 0.40 * (abs(a) / 82) ** 2)
            row.append(at(edge + (end - edge) * j / rows, a, 1.17))
        grid.append(row)
    weave(model, grid, lambda j, k: mix(tone, INK, 0.24 if j == 0 else 0.06), False)
    inner = [at(start * (1 - 0.40 * (abs(-82 + 164 * i / cols) / 82) ** 2), -82 + 164 * i / cols, 0.98) for i in range(cols + 1)]
    weave(model, [inner, grid[0]], mix(tone, INK, 0.5), False)
    weave(model, [grid[-1], [c + (p - c) * 0.80 for p in grid[-1]]], mix(tone, INK, 0.2), False)


def stud(model, p, out, radius):
    """Niete: flache Kuppe auf einer Flaeche mit der Richtung out."""
    p, (f, u, w) = Vector(p), frame(out)
    ring = lambda r, h: [p + (u * math.cos(TAU * k / 6) + w * math.sin(TAU * k / 6)) * r + f * h for k in range(6)]
    weave(model, [ring(radius, -0.004), ring(radius * 0.8, radius * 0.55), [p + f * radius * 0.8] * 6], BRASS)


def decal(model, at, color, count=9):
    """Flacher Fleck auf einer gewoelbten Haut. at(x, y) liefert den Punkt der Haut fuer die Einheitsscheibe."""
    for k in range(count):
        a, b = TAU * k / count, TAU * (k + 1) / count
        patch(model, [at(math.cos(a), math.sin(a), 1.006), at(math.cos(b), math.sin(b), 1.006), at(0, 0, 1.022)], color)


def orient(model):
    """Dreht alle Flaechen eines zusammenhaengenden Teils nach aussen (Vorderseite in Unity). Duenne Blaetter bleiben."""
    faces, spots = model.faces, {}
    ids = [[spots.setdefault((round(p.x, 5), round(p.y, 5), round(p.z, 5)), len(spots)) for p in points] for points, _ in faces]
    edges = {}
    for i, row in enumerate(ids):
        for k in range(len(row)):
            a, b = row[k], row[(k + 1) % len(row)]
            if a != b:
                edges.setdefault((min(a, b), max(a, b)), []).append((i, a < b))
    links, thin = [[] for _ in faces], model.__dict__.get("thin", set())
    for users in edges.values():
        users = [q for q in users if q[0] not in thin]
        if len(users) == 2:
            (i, x), (j, y) = users
            links[i].append((j, x == y))
            links[j].append((i, x == y))
    flip = [None] * len(faces)
    for seed in range(len(faces)):
        if flip[seed] is not None:
            continue
        flip[seed], group, stack = False, [seed], [seed]
        while stack:
            i = stack.pop()
            for j, other in links[i]:
                if flip[j] is None:
                    flip[j] = flip[i] != other
                    group.append(j)
                    stack.append(j)
        if len(group) < 3:
            for i in group:
                flip[i] = False
            continue
        heart = sum((sum(faces[i][0], Vector()) / len(faces[i][0]) for i in group), Vector()) / len(group)
        volume = 0.0
        for i in group:
            p = [q - heart for q in faces[i][0]]
            volume += sum(p[0].dot(p[k].cross(p[k + 1])) for k in range(1, len(p) - 1)) * (-1 if flip[i] else 1)
        if volume < 0:
            for i in group:
                flip[i] = not flip[i]
    for i, (points, color) in enumerate(faces):
        if flip[i]:
            many = isinstance(color[0], (list, tuple))
            faces[i] = (list(points)[::-1], list(color)[::-1] if many else color)


def finish(model):
    """Umlaufsinn richten, dazu weiche Schatten in den Fugen auch fuer Geraete und Mauerwerk."""
    if not model.pelt and model.jitter and not hasattr(model, "bare"):
        model.pelt, model.grain = "skin", 0.05
    raw_finish = model.finish

    def both():
        raw_finish()
        orient(model)

    model.finish = both


# ---------------------------------------------------------------- Frosch-Barde
def frog():
    green, deep, light = (0.34, 0.70, 0.20), (0.18, 0.48, 0.16), (0.56, 0.84, 0.30)
    belly, plum, wine = (0.87, 0.88, 0.66), (0.48, 0.17, 0.46), (0.32, 0.10, 0.33)
    gold, hose = (0.93, 0.68, 0.24), (0.88, 0.80, 0.64)
    slashed = lambda n: lambda d: gold if int((math.atan2(d.x, d.z) / TAU + 0.5) * n) % 2 else plum

    limbs("fro", green, plum, gold, hose, None, 0.84, green)
    drop("froShin", "froThigh")
    part = {m.name: m for m in models}
    part["froArm"].ball((0, -0.035, 0), (0.112, 0.108, 0.112), slashed(12), 12, 7)  # Puffaermel
    part["froArm"].torus((0, -0.135, 0), (0, 1, 0), 0.070, 0.014, gold, 10, 5)
    for k in (-1, 0, 1):  # lange Finger mit Haftscheiben
        part["froFore"].tube([(k * 0.024, -0.31, 0.015), (k * 0.044, -0.372, 0.032)], 0.011, green, 6)
        part["froFore"].ball((k * 0.046, -0.380, 0.034), (0.019, 0.013, 0.017), light, 6, 4)
    thigh = Model("froThigh")
    thigh.loft([((0, 0.06, 0), 0.085, 0.092, plum), ((0, -0.20, 0), 0.078, 0.082, hose), ((0, -0.42, 0), 0.060, 0.063, hose)], 9)
    thigh.ball((0, -0.085, 0), (0.128, 0.150, 0.134), slashed(12), 12, 7)  # Pluderhose
    thigh.torus((0, -0.225, 0), (0, 1, 0), 0.080, 0.015, gold, 10, 5)

    shin = Model("froShin")  # Strumpf, blosse Knoechel, breite Schwimmfuesse. Sohle bei -.42
    shin.loft([((0, 0.03, 0), 0.058, 0.060, hose), ((0, -0.10, -0.006), 0.064, 0.068, hose), ((0, -0.235, 0), 0.046, 0.048, hose), ((0, -0.25, 0), 0.056, 0.058, gold), ((0, -0.275, 0), 0.054, 0.056, gold), ((0, -0.285, 0), 0.036, 0.038, green), ((0, -0.385, 0.005), 0.038, 0.044, green)], 9)
    shin.ball((0, -0.385, 0.035), (0.050, 0.034, 0.075), green, 9, 5)
    toes = [Vector((math.sin(a), 0, math.cos(a))) for a in (-0.62, -0.21, 0.21, 0.62)]
    root = Vector((0, -0.390, 0.030))
    for d in toes:
        shin.tube([root, root + d * 0.200 - UP * 0.016], [0.021, 0.012], green, 6)
        shin.ball(root + d * 0.205 - UP * 0.014, (0.023, 0.014, 0.023), light, 7, 4)
    for a, b in zip(toes, toes[1:]):
        mid = (a + b).normalized()
        for lift, tone in ((-0.004, light), (-0.020, belly)):
            leaf(shin, [root + UP * lift, root + a * 0.185 + UP * lift, root + mid * 0.150 + UP * lift, root + b * 0.185 + UP * lift], UP if tone == light else -UP, tone)

    body = torso("froBody", plum, gold, 0.93, 1.16)
    slit = [(0.575, 0.056, 0.112), (0.50, 0.082, 0.152), (0.44, 0.094, 0.168), (0.34, 0.086, 0.180), (0.22, 0.066, 0.186), (0.10, 0.042, 0.184), (0.03, 0.028, 0.180)]
    weave(body, [[Vector((x * w, y, z - 0.016 * x * x)) for x in (-1, -0.4, 0.4, 1)] for y, w, z in slit], belly, False)  # Hemd im Ausschnitt
    for s in SIDES:
        body.tube([(s * w, y, z - 0.012) for y, w, z in slit[:-1:1]], 0.014, gold, 6)
    for k in range(4):  # Schnuerung
        y, w, z = 0.16 + 0.080 * k, 0.052 + 0.011 * k, 0.203 - 0.0036 * k * k * 0.8
        for a in SIDES:
            body.tube([(-w * a, y, z - 0.008), (w * a, y + 0.045, z - 0.008 - 0.003 * k)], 0.0055, wine, 5)
    waist = lambda a, r, y: Vector((r * 1.06 * math.sin(a), y, r * math.cos(a)))
    weave(body, [[waist(TAU * k / 18, r, y) for k in range(18)] for y, r in ((-0.005, 0.165), (-0.005, 0.192), (0.045, 0.192), (0.045, 0.160))], wine)
    body.box((0, 0.02, 0.192), (0.072, 0.066, 0.022), gold)
    for k in range(9):  # Schoesse, abwechselnd Pflaume und Gold
        a, b = TAU * (k - 0.52) / 9, TAU * (k + 0.52) / 9
        m, tone = (a + b) / 2, gold if k % 2 else plum
        for out, shade in ((0.0, tone), (-0.012, mix(tone, INK, 0.4))):
            leaf(body, [waist(a, 0.180 + out, 0.0), waist(b, 0.180 + out, 0.0), waist(b, 0.232 + out, -0.15), waist(m, 0.240 + out, -0.195), waist(a, 0.232 + out, -0.15)], waist(m, 1 if out == 0 else -1, 0), shade)
    ruff = lambda r, lift, wave: [Vector((r * math.sin(TAU * k / 24), 0.585 + lift + wave * (-1) ** k, r * math.cos(TAU * k / 24))) for k in range(24)]
    weave(body, [ruff(0.060, 0.030, 0), ruff(0.105, 0.030, 0.010), ruff(0.168, 0.002, 0.020), ruff(0.162, -0.016, 0.020), ruff(0.080, -0.010, 0)], lambda i, k: CREAM if (k + i) % 2 else WHITE)
    body.tube([(-0.205, 0.50, 0.060), (-0.10, 0.40, 0.175), (0.09, 0.17, 0.205), (0.20, 0.03, 0.085)], 0.014, (0.42, 0.25, 0.14), 6)  # Lautenband
    body.tube([(-0.205, 0.50, 0.060), (-0.17, 0.46, -0.115), (0.05, 0.22, -0.180), (0.20, 0.03, -0.060)], 0.014, (0.42, 0.25, 0.14), 6)

    head = Model("froHead")
    c, size = Vector((0, 0.105, 0.030)), (0.188, 0.112, 0.168)
    on = lambda a, e, s=1.0: c + Vector((size[0] * math.cos(e) * math.sin(a), size[1] * math.sin(e), size[2] * math.cos(e) * math.cos(a))) * s
    mouth = lambda a: -0.22 + 0.42 * (abs(a) / 1.70) ** 2.2  # breites Laecheln rund um den Kopf

    def hide(d):
        a, e = math.atan2(d.x, d.z), math.asin(max(-1, min(1, d.y)))
        return belly if e < (mouth(a) if abs(a) < 1.75 else -0.25) else green

    head.loft([((0, -0.070, -0.005), 0.078, 0.076, belly), ((0, 0.060, 0.0), 0.086, 0.090, belly)], 10)
    head.ball(c, size, hide, 22, 12)
    arc = [-1.70 + 3.40 * k / 8 for k in range(9)]
    head.tube([on(a, mouth(a), 1.004) for a in arc], [0.003] + [0.0068] * 7 + [0.003], INK, 6)
    head.tube([on(a, mouth(a) + 0.105, 0.994) for a in arc], [0.005] + [0.0130] * 7 + [0.005], mix(green, light, 0.55), 6)
    head.tube([on(a, mouth(a) - 0.110, 0.990) for a in arc], [0.004] + [0.0120] * 7 + [0.004], belly, 6)
    for s in SIDES:
        head.ball((s * 0.166, 0.118, 0.018), (0.026, 0.024, 0.034), mix(green, light, 0.35), 7, 5)  # Mundwinkel
        spot = Vector((s * 0.098, 0.222, 0.074))
        look = (s * 0.42, 0.10, 0.90)
        head.ball(spot + Vector((-s * 0.004, -0.020, -0.022)), (0.066, 0.064, 0.066), green, 10, 7)
        gem_eye(head, spot, 0.056, look, (0.96, 0.70, 0.16), deep, (0.56, 0.23))
        lid(head, spot, 0.056, look, mix(green, light, 0.30), 37, 150)
        lid(head, spot, 0.056, look, mix(green, light, 0.15), -44, -130)
        head.ball(on(s * 0.17, 0.42, 1.0), (0.010, 0.007, 0.008), mix(green, light, 0.4), 6, 4)
        head.ball(on(s * 0.17, 0.42, 1.025), (0.0045, 0.0045, 0.005), INK, 5, 4)
        for a, e, r in ((1.32, 0.50, 0.17), (1.72, 0.62, 0.12), (1.78, 0.30, 0.13), (2.25, 0.55, 0.18), (0.50, 0.36, 0.055), (0.66, 0.20, 0.040), (0.36, 0.17, 0.034)):
            decal(head, lambda x, y, k: on(s * (a + r * x / max(0.4, math.cos(e))), e + r * y, k), deep)
        decal(head, lambda x, y, k: on(s * 1.12 + 0.17 * x, mouth(1.12) + 0.34 + 0.15 * y, k), (0.80, 0.68, 0.30))  # Wangen
    # Barett hinter den Augen, nach links gekippt, mit Feder
    tilt = Vector((-0.20, 1, -0.34))
    lathe(head, (0, 0.184, -0.068), tilt, [(-0.020, 0.0, gold), (-0.018, 0.092, gold), (0.016, 0.096, gold), (0.020, 0.104, plum), (0.045, 0.146, plum), (0.066, 0.142, plum), (0.088, 0.096, plum), (0.096, 0.030, wine), (0.098, 0.0, wine)], 16)
    head.ball(Vector((0, 0.184, -0.068)) + tilt.normalized() * 0.102, 0.014, gold, 6, 4)
    quill = [Vector(p) for p in ((0.080, 0.215, -0.020), (0.122, 0.280, -0.050), (0.158, 0.345, -0.095), (0.180, 0.402, -0.155), (0.184, 0.440, -0.225), (0.168, 0.452, -0.300), (0.135, 0.436, -0.372))]
    head.tube(quill[::2], [0.007, 0.006, 0.004, 0.002], CREAM, 6)
    fan = [(quill[min(k + 1, 6)] - quill[max(k - 1, 0)]).normalized().cross(Vector((0.62, 0.0, 0.78))).normalized() for k in range(7)]
    tones = ((0.95, 0.86, 0.70), (0.95, 0.86, 0.70), (0.96, 0.74, 0.50), (0.96, 0.60, 0.34), (0.95, 0.44, 0.22), (0.90, 0.32, 0.18))
    for side, wide in ((1, (0.006, 0.030, 0.044, 0.050, 0.046, 0.034, 0.002)), (-1, (0.005, 0.022, 0.032, 0.036, 0.034, 0.024, 0.002))):
        for z in SIDES:
            shift = Vector((0.003 * z, 0, 0.003 * z))
            rim = [p + d * side * w - UP * 0.10 * w for p, d, w in zip(quill, fan, wide)]
            for k in range(6):
                leaf(head, [p + shift for p in (quill[k], quill[k + 1], rim[k + 1], rim[k])], shift, tones[k])
    head.ball((0.080, 0.212, -0.018), (0.018, 0.018, 0.014), (0.30, 0.78, 0.70), 8, 5)  # Brosche haelt die Feder

    throat = Model("froThroat", 0.02)  # Schallblase, Radius .1, vom Spiel skaliert
    throat.ball((0, 0, 0), 0.1, lambda d: mix(belly, WHITE, 0.45) if d.y > 0.35 and d.z > 0 else mix(belly, (0.95, 0.80, 0.52), 0.35), 14, 9)
    lute(gold)


def lute(gold):
    """Ursprung Mitte der Decke, Hals nach +x, Decke nach +z, Wirbelkasten nach hinten geknickt."""
    top, rib, rib2, dark = (0.90, 0.72, 0.44), (0.62, 0.34, 0.16), (0.80, 0.52, 0.26), (0.24, 0.14, 0.10)
    model = Model("froLute", 0.03)
    model.bare = True  # ohne Schattierung, sonst verschwindet die Decke unter Rosette und Saiten
    shape = [(-0.200, 0.0), (-0.192, 0.052), (-0.165, 0.098), (-0.115, 0.134), (-0.050, 0.145), (0.020, 0.130), (0.085, 0.092), (0.140, 0.050), (0.180, 0.026)]
    ribs = 9
    rows = [[Vector((x, w * math.cos(PI * k / ribs), -w * 0.98 * math.sin(PI * k / ribs))) for k in range(ribs + 1)] for x, w in shape]
    weave(model, rows, lambda i, k: rib if k % 2 else rib2, False)
    for (x0, w0), (x1, w1) in zip(shape, shape[1:]):
        patch(model, [(x0, -w0, 0), (x1, -w1, 0), (x1, w1, 0), (x0, w0, 0)], top)
    for s in SIDES:  # Zierrand
        model.tube([(x, s * w, 0.001) for x, w in shape], 0.0045, dark, 4)
    patch(model, [rows[-1][k] for k in range(ribs + 1)], rib)
    # Rosette
    hole = Vector((0.030, 0, 0.002))
    ring = lambda r, z, n=18: [hole + Vector((r * math.cos(TAU * k / n), r * math.sin(TAU * k / n), z)) for k in range(n)]
    weave(model, [ring(0.054, 0.0), ring(0.050, 0.004), ring(0.043, 0.004), ring(0.040, 0.001)], lambda i, k: gold if i != 1 or k % 2 else dark)
    weave(model, [ring(0.040, 0.0012), [hole + Vector((0, 0, 0.0012))] * 18], dark)
    for k in range(6):
        a = TAU * k / 6
        model.torus(hole + Vector((0.019 * math.cos(a), 0.019 * math.sin(a), 0.003)), (0, 0, 1), 0.0165, 0.0022, gold, 8, 3)
    # Steg, Hals mit Griffbrett, Buende
    model.box((-0.120, 0, 0.007), (0.016, 0.110, 0.014), dark)
    model.loft([((0.150, 0, -0.018), 0.027, 0.024, rib), ((0.330, 0, -0.012), 0.022, 0.017, rib), ((0.485, 0, -0.010), 0.020, 0.015, rib)], 8)
    model.box((0.300, 0, 0.005), (0.370, 0.046, 0.010), dark)
    for k in range(7):
        model.box((0.455 - 0.052 * k + 0.0022 * k * k, 0, 0.0115), (0.004, 0.047, 0.004), gold)
    model.box((0.483, 0, 0.011), (0.007, 0.046, 0.012), CREAM)
    # Wirbelkasten
    a, b = Vector((0.485, 0, -0.004)), Vector((0.540, 0, -0.135))
    way = (b - a).normalized()
    model.loft([(a, 0.021, 0.016, rib), (a.lerp(b, 0.5), 0.018, 0.014, rib2), (b, 0.013, 0.010, rib), (b + way * 0.012, 0.004, 0.004, gold)], 8)
    for k in range(3):
        p = a.lerp(b, 0.22 + 0.27 * k)
        for s in SIDES:
            model.tube([p, p + Vector((0, s * 0.040, 0))], 0.0042, dark, 5)
            model.ball(p + Vector((0, s * 0.047, 0)), (0.0095, 0.011, 0.005), CREAM, 6, 4)
    for k in range(5):
        y = (k - 2)
        double_thin(model, (-0.120, y * 0.0200, 0.0165), (0.483, y * 0.0085, 0.0185), 0.0011, (0.95, 0.92, 0.84))


def double_thin(model, a, b, w, color):
    """Saite: schmales Prisma mit drei Seiten."""
    a, b = Vector(a), Vector(b)
    corner = [Vector((0, w, 0)), Vector((0, -w, 0)), Vector((0, 0, w * 1.6))]
    for k in range(3):
        p, q = corner[k], corner[(k + 1) % 3]
        patch(model, [a + p, a + q, b + q, b + p], color)


# ---------------------------------------------------------------- Dachs-Schmied
def badger():
    grey, black, white = (0.47, 0.46, 0.49), (0.11, 0.11, 0.14), (0.93, 0.92, 0.88)
    shirt, fold = (0.72, 0.62, 0.48), (0.56, 0.46, 0.34)
    leather, dark, boot = (0.48, 0.27, 0.14), (0.28, 0.16, 0.10), (0.26, 0.17, 0.13)
    trousers = (0.27, 0.31, 0.40)
    limbs("bad", black, trousers, dark, boot, None, 1.18, black)
    drop("badArm", "badFore")

    arm = Model("badArm")
    arm.loft([((0, 0.06, 0), 0.070, 0.074, shirt), ((0, 0.0, 0), 0.112, 0.114, shirt), ((0, -0.12, 0), 0.106, 0.110, shirt), ((0, -0.29, 0), 0.080, 0.082, shirt)], 9)
    fore = Model("badFore")  # Aermel ueber dem Ellbogen aufgekrempelt, darunter Fell
    fore.ball((0, 0, 0), (0.080, 0.080, 0.082), shirt, 8, 5)
    fore.torus((0, -0.030, 0), (0.05, 1, 0), 0.076, 0.024, fold, 8, 5)
    fore.torus((0, -0.062, 0), (-0.06, 1, 0.04), 0.072, 0.021, shirt, 8, 5)
    fore.loft([((0, -0.05, 0), 0.070, 0.072, grey), ((0, -0.13, 0), 0.080, 0.084, grey), ((0, -0.225, 0), 0.056, 0.060, black)], 9)
    fore.ball((0, -0.275, 0.010), (0.064, 0.070, 0.066), black, 9, 6)
    for k in (-1, 0, 1):
        fore.ball((k * 0.036, -0.332, 0.026), (0.022, 0.032, 0.026), black, 6, 4)
        fore.spike((k * 0.037, -0.350, 0.036), (k * 0.038, -0.378, 0.050), 0.009, white, white, 5)
    fore.ball((0, -0.285, 0.070), (0.024, 0.036, 0.024), black, 6, 4)

    body = torso("badBody", shirt, fold, 1.20, 1.14)
    body.ball((0, 0.09, 0.050), (0.232, 0.220, 0.200), shirt, 11, 7)  # Bauch
    # Lederschuerze: Latz, Bauch, Schoss bis ueber die Knie
    rows = [(0.475, 0.315, 0.205, 0.46), (0.36, 0.310, 0.235, 0.58), (0.23, 0.280, 0.268, 0.88), (0.08, 0.262, 0.274, 1.10), (-0.08, 0.256, 0.268, 1.14), (-0.24, 0.274, 0.274, 1.02), (-0.42, 0.292, 0.284, 0.92)]
    spot = lambda row, t, out=0.0: Vector(((row[1] + out) * math.sin(row[3] * t), row[0], (row[2] + out) * math.cos(row[3] * t)))
    cols = [-1 + 2 * k / 10 for k in range(11)]
    outer, inner = [[spot(r, t) for t in cols] for r in rows], [[spot(r, t, -0.018) for t in cols] for r in rows]
    weave(body, outer, lambda i, k: mix(leather, dark, 0.45) if k in (0, 9) or i == 5 and k % 3 == 1 else leather, False)
    weave(body, inner, dark, False)
    weave(body, [outer[0], inner[0]], dark, False)
    weave(body, [outer[-1], inner[-1]], dark, False)
    for t in (0, -1):
        weave(body, [[r[t] for r in outer], [r[t] for r in inner]], dark, False)
    for i, row in enumerate(rows):  # Nieten am Saum
        for t in (-0.90, 0.90):
            stud(body, spot(row, t), (math.sin(row[3] * t), 0, math.cos(row[3] * t)), 0.0125)
    for t in (-0.45, 0.0, 0.45):
        stud(body, spot(rows[0], t, 0.003) - UP * 0.018, (0, 0, 1), 0.0125)
    for s in SIDES:  # Traeger ueber die Schultern, gekreuzt zum Rueckenbund
        body.tube([(s * 0.120, 0.465, 0.190), (s * 0.140, 0.585, 0.080), (s * 0.135, 0.565, -0.085), (s * 0.030, 0.35, -0.190), (-s * 0.120, 0.06, -0.185)], 0.017, dark, 6)
        body.ball((s * 0.120, 0.460, 0.206), 0.020, BRASS, 7, 5)
    ring = lambda y, r: [Vector((r * 1.06 * math.sin(TAU * k / 18), y, 0.028 + r * 0.98 * math.cos(TAU * k / 18))) for k in range(18)]
    weave(body, [ring(-0.045, 0.235), ring(-0.045, 0.262), ring(0.010, 0.262), ring(0.010, 0.235)], dark)
    body.box((0, -0.018, 0.276), (0.095, 0.078, 0.026), BRASS)
    body.box((0, -0.018, 0.288), (0.055, 0.040, 0.012), dark)
    body.box((0.10, 0.205, 0.255), (0.125, 0.095, 0.022), mix(leather, dark, 0.35), (0, 0.38, 0))  # Tasche mit Feile
    body.tube([(0.082, 0.20, 0.268), (0.078, 0.310, 0.268)], 0.010, STEEL, 6)
    body.tube([(0.118, 0.20, 0.256), (0.124, 0.290, 0.256)], 0.012, (0.62, 0.38, 0.20), 6)
    scarf = (0.58, 0.24, 0.21)  # Halstuch mit Knoten
    body.torus((0, 0.592, 0.004), (0, 1, -0.16), 0.142, 0.030, scarf, 14, 6, 0.92)
    body.ball((0.030, 0.560, 0.142), (0.030, 0.026, 0.022), scarf, 7, 5)
    for x, y in ((-0.030, 0.485), (0.075, 0.478)):
        body.spike((0.030, 0.555, 0.150), (x, y, 0.196), 0.026, scarf, scarf, 5, 0.5)

    head = Model("badHead")
    head.loft([((0, -0.06, -0.005), 0.108, 0.104, grey), ((0, 0.07, -0.01), 0.118, 0.115, grey)], 10)

    def stripes(i, k, height, color):  # 24 Laengsstreifen, k = 0 und 23 liegen am Scheitel
        k = min(k, 23 - k)
        if i == 0:
            return grey
        if k < 1:
            return white if i < 6 else black
        if k < 4:
            return black if i < 5 or k < 2 else white
        if k < 8:
            return white
        return black if i < 4 else white

    head.loft([((0, 0.105, -0.150), 0.050, 0.050, grey), ((0, 0.122, -0.105), 0.128, 0.112, grey), ((0, 0.132, -0.015), 0.158, 0.132, grey), ((0, 0.122, 0.070), 0.134, 0.112, grey), ((0, 0.100, 0.150), 0.086, 0.074, grey), ((0, 0.084, 0.225), 0.060, 0.049, grey), ((0, 0.080, 0.275), 0.036, 0.032, grey)], 24, None, 0, True, stripes)
    head.ball((0, 0.094, 0.280), (0.032, 0.025, 0.024), DARK, 8, 5)
    head.nostrils((0, 0.094, 0.280), (0.032, 0.025, 0.024))
    for s in SIDES:
        head.tube([(s * 0.094, 0.076, 0.135), (s * 0.068, 0.054, 0.190), (s * 0.040, 0.056, 0.250), (0, 0.064, 0.284)], [0.003, 0.006, 0.006, 0.005], INK, 6)
        head.tube([(s * 0.088, 0.050, 0.140), (s * 0.060, 0.036, 0.190), (s * 0.030, 0.038, 0.240), (0, 0.042, 0.258)], [0.010, 0.016, 0.016, 0.014], white, 6)
        spot, look = Vector((s * 0.080, 0.176, 0.110)), (s * 0.42, 0.10, 1)
        head.eye(spot, 0.027, (0.88, 0.55, 0.18), (0.42, 0.10, 1), True)
        head.eyes.clear()  # eigene Lider, die von selbst gebauten wuerden weiss
        lid(head, spot, 0.027, look, (0.24, 0.24, 0.29), 34, 165, 7, 3)
        lid(head, spot, 0.027, look, (0.20, 0.20, 0.25), -40, -140, 7, 2)
        # kleine runde Ohren mit weissem Rand
        ear = Vector((s * 0.128, 0.232, -0.040))
        turn = Vector((s * 0.45, 0.12, 0.90)).normalized()
        head.ball(ear, (0.044, 0.046, 0.026), black, 8, 6)
        head.torus(ear + Vector((0, 0.004, 0.008)), turn, 0.040, 0.0125, white, 11, 5)
        for k in range(2):  # Backenbart
            head.spike((s * 0.122, 0.118 - 0.030 * k, 0.020 - 0.012 * k), (s * (0.200 - 0.016 * k), 0.058 - 0.036 * k, -0.035), 0.036, white if k < 2 else grey, white, 4, 0.5)
        # Schweisserbrille auf der Stirn
        glass, view = Vector((s * 0.050, 0.262, 0.036)), Vector((s * 0.16, 0.66, 0.74)).normalized()
        lathe(head, glass, view, [(-0.030, 0.034, BRASS), (0.010, 0.040, BRASS), (0.018, 0.044, BRASS), (0.024, 0.040, BRASS), (0.022, 0.031, BRASS), (0.012, 0.030, (0.20, 0.46, 0.44)), (0.020, 0.0, (0.34, 0.66, 0.60))], 10)
        head.tube([(s * 0.088, 0.250, 0.030), (s * 0.142, 0.206, 0.005), (s * 0.160, 0.158, -0.050), (s * 0.128, 0.136, -0.120), (s * 0.070, 0.124, -0.158), (0, 0.118, -0.170)], [0.014] * 6, leather, 6)
    head.tube([(-0.020, 0.272, 0.050), (0.020, 0.272, 0.050)], 0.010, BRASS, 6)

    tail = Model("badTail")  # kurz und buschig nach -z
    tail.loft([((0, 0, 0.03), 0.040, 0.040, grey), ((0, -0.012, -0.05), 0.072, 0.070, grey), ((0, -0.010, -0.15), 0.092, 0.086, grey), ((0, 0.018, -0.24), 0.062, 0.058, white), ((0, 0.050, -0.31), 0.006, 0.006, white)], 9)
    for k in range(7):
        a = TAU * k / 7 + 0.3
        d = Vector((math.cos(a), math.sin(a), 0))
        tail.spike(Vector((0, 0, -0.10)) + d * 0.068, Vector((0, 0.020, -0.300)) + d * 0.082, 0.046, grey, white, 4, 0.5)


def smithy():
    iron, bright, wood, dark = (0.24, 0.25, 0.30), (0.62, 0.66, 0.74), (0.60, 0.40, 0.23), (0.36, 0.22, 0.13)
    hammer = Model("badHammer")  # Ursprung in der Hand, Stiel nach +y, Schlagflaeche nach +z
    hammer.loft([((0, -0.110, 0), 0.020, 0.024, dark), ((0, -0.095, 0), 0.022, 0.026, wood), ((0, 0.05, 0), 0.016, 0.020, wood), ((0, 0.340, 0), 0.015, 0.019, wood), ((0, 0.392, 0), 0.016, 0.020, mix(wood, WHITE, 0.2))], 8)
    for y in (-0.055, -0.020, 0.015):
        hammer.torus((0, y, 0), (0, 1, 0), 0.021, 0.005, dark, 8, 4)
    hammer.loft([((0, 0.330, -0.105), 0.040, 0.010, iron), ((0, 0.330, -0.050), 0.038, 0.034, iron), ((0, 0.330, 0.0), 0.034, 0.036, iron), ((0, 0.330, 0.050), 0.038, 0.040, iron), ((0, 0.330, 0.062), 0.046, 0.048, bright), ((0, 0.330, 0.104), 0.046, 0.048, bright), ((0, 0.330, 0.112), 0.040, 0.042, bright)], 8)
    hammer.torus((0, 0.372, 0), (0, 1, 0), 0.021, 0.006, BRASS, 8, 4)

    tongs = Model("badTongs")  # Zange, Ursprung in der Hand, Maul bei y = .36, greift entlang z
    for s in SIDES:
        tongs.tube([(s * 0.026, -0.150, 0), (s * 0.022, -0.02, 0), (s * 0.020, 0.100, 0), (-s * 0.006, 0.190, 0), (-s * 0.034, 0.250, 0), (-s * 0.030, 0.305, 0), (-s * 0.008, 0.345, 0), (-s * 0.008, 0.395, 0)], [0.008, 0.009, 0.010, 0.013, 0.012, 0.012, 0.012, 0.009], iron if s > 0 else mix(iron, bright, 0.3), 6)
        tongs.ball((s * 0.026, -0.155, 0), 0.013, iron, 6, 4)
    lathe(tongs, (0, 0.180, -0.020), (0, 0, 1), [(0, 0, BRASS), (0.002, 0.018, BRASS), (0.038, 0.018, BRASS), (0.042, 0, BRASS)], 9)

    anvil = Model("badAnvil")  # Bahn bei y = .80, Horn nach +x
    bark = [mix(dark, wood, 0.25 + 0.35 * (k % 3 == 0) + 0.15 * (k % 2)) for k in range(12)]
    trunk = lambda y, r: [Vector((r * (1 + 0.035 * math.sin(3.1 * k)) * math.cos(TAU * k / 12), y, r * (1 + 0.035 * math.sin(3.1 * k)) * math.sin(TAU * k / 12))) for k in range(12)]
    weave(anvil, [trunk(0.0, 0.285), trunk(0.10, 0.262), trunk(0.44, 0.250)], lambda i, k: bark[k])
    rings = [trunk(0.44, 0.250), trunk(0.448, 0.200), trunk(0.448, 0.140), trunk(0.448, 0.070), [Vector((0, 0.448, 0))] * 12]
    weave(anvil, rings, lambda i, k: mix(wood, WHITE, 0.10 if i % 2 else 0.28))
    weave(anvil, [trunk(0.0, 0.285), [Vector((0, 0, 0))] * 12], dark)
    for y, r in ((0.13, 0.262), (0.37, 0.256)):
        weave(anvil, [trunk(y - 0.022, r - 0.01), trunk(y - 0.022, r + 0.008), trunk(y + 0.022, r + 0.008), trunk(y + 0.022, r - 0.01)], iron)
        for k in range(6):
            anvil.ball((math.cos(TAU * k / 6 + 0.26) * (r + 0.010), y, math.sin(TAU * k / 6 + 0.26) * (r + 0.010)), 0.013, bright, 5, 4)
    slab = lambda y, x0, x1, z: [Vector(p) for p in ((x0, y, -z), (x1, y, -z), (x1, y, z), (x0, y, z))]
    weave(anvil, [slab(0.445, -0.185, 0.185, 0.118), slab(0.490, -0.180, 0.180, 0.114), slab(0.525, -0.120, 0.120, 0.074), slab(0.600, -0.090, 0.092, 0.056), slab(0.655, -0.150, 0.130, 0.072), slab(0.690, -0.265, 0.165, 0.082), slab(0.785, -0.290, 0.170, 0.084)], iron)
    weave(anvil, [slab(0.785, -0.290, 0.170, 0.084), slab(0.800, -0.284, 0.164, 0.078)], bright)
    patch(anvil, slab(0.800, -0.284, 0.164, 0.078), bright)
    anvil.loft([((0.140, 0.735, 0), 0.068, 0.048, iron), ((0.200, 0.738, 0), 0.066, 0.047, iron), ((0.300, 0.750, 0), 0.048, 0.037, iron), ((0.390, 0.766, 0), 0.026, 0.022, mix(iron, bright, 0.4)), ((0.445, 0.780, 0), 0.006, 0.006, bright)], 10)
    patch(anvil, [(-0.225, 0.8008, -0.018), (-0.189, 0.8008, -0.018), (-0.189, 0.8008, 0.018), (-0.225, 0.8008, 0.018)], INK)
    for s in SIDES:  # Krampen halten den Fuss
        anvil.tube([(s * 0.150, 0.445, 0.135), (s * 0.150, 0.505, 0.105), (s * 0.150, 0.505, -0.105), (s * 0.150, 0.445, -0.135)], 0.010, bright, 5)

    blade = Model("badBlade", 0.0)  # weisser Rohling entlang +x, die Glut legt das Spiel darueber
    edge = [(-0.300, 0.011, 0.009), (-0.190, 0.013, 0.010), (-0.180, 0.034, 0.010), (0.170, 0.030, 0.009), (0.255, 0.019, 0.007), (0.300, 0.001, 0.002)]
    loop = lambda x, w, t: [Vector((x, 0, w)), Vector((x, t, w * 0.35)), Vector((x, t, -w * 0.35)), Vector((x, 0, -w)), Vector((x, -t, -w * 0.35)), Vector((x, -t, w * 0.35))]
    weave(blade, [loop(*e) for e in edge], WHITE)
    patch(blade, loop(*edge[0]), WHITE)
    patch(blade, loop(*edge[-1])[::-1], WHITE)

    forge = Model("badForge")  # Grundflaeche 1.1 x .9, Glutmulde vorne bei (0, .75, .10), Kamin hinten
    rng = random.Random(5)
    stones = ((0.52, 0.51, 0.53), (0.60, 0.57, 0.54), (0.44, 0.45, 0.50), (0.56, 0.50, 0.44))
    mortar, soot = (0.34, 0.32, 0.32), (0.13, 0.11, 0.12)

    def rock(p, size, face):
        """Feldstein, flach zur Wand face (Winkel um y)."""
        turn = Matrix.Rotation(face, 3, "Y") @ Matrix.Rotation(rng.uniform(-0.12, 0.12), 3, "Z")
        forge.ball(p, (size[0] / 2, size[1] / 2, size[2] / 2), mix(rng.choice(stones), rng.choice(stones), 0.4), 6, 4, turn)

    def wall(y, high, x, z, back=False):
        """Eine Steinlage um ein Rechteck mit den Halbmassen x, z, Mitte bei z = -.0."""
        for side, long in ((0, x), (PI, x), (PI / 2, z), (-PI / 2, z)):
            count = max(2, round(2 * long / 0.215))
            for k in range(count):
                t = -long + 2 * long * (k + 0.5) / count + (0.045 if int(y * 100) % 2 else -0.030) * (1 if 0 < k < count - 1 else 0)
                d, n = Vector((math.cos(side), 0, -math.sin(side))), Vector((math.sin(side), 0, math.cos(side)))
                far = z if side in (0, PI) else x
                rock(d * t + n * (far - 0.040) + UP * y, (2 * long / count * 1.13, high * 1.18, 0.150), side)

    forge.box((0, 0.35, 0), (1.00, 0.70, 0.80), mortar)
    for i, y in enumerate((0.085, 0.245, 0.405, 0.560)):
        wall(y + 0.001 * (i % 2) * 10, 0.165, 0.535 - 0.006 * i, 0.435 - 0.006 * i)
    # Luftloch fuer den Blasebalg
    lathe(forge, (0, 0.30, 0.425), (0, 0, 1), [(0, 0.095, iron), (0.045, 0.090, iron), (0.045, 0.062, iron), (0.0, 0.055, INK), (0.0, 0.0, INK)], 10)
    # Rand der Mulde
    for s in SIDES:
        for k in range(3):
            rock((s * 0.440, 0.720, 0.310 - 0.225 * k), (0.205, 0.150, 0.250), 0)
    for k in range(4):
        rock((-0.330 + 0.220 * k, 0.705, 0.375), (0.245, 0.125, 0.155), 0)
    forge.box((0, 0.690, 0.02), (0.80, 0.06, 0.66), soot)
    for k in range(34):  # Glut: innen hell, aussen Kohle
        a, r = 2.399963 * k, 0.050 * math.sqrt(k)
        p = Vector((r * 1.12 * math.cos(a), 0.742 - 0.10 * r + rng.uniform(-0.008, 0.012), 0.085 + r * 0.82 * math.sin(a)))
        q = 0.040 + 0.012 * rng.random()
        hot = r + rng.uniform(-0.05, 0.05)
        tone = HOT if hot < 0.10 else EMBER if hot < 0.18 else (0.80, 0.20, 0.07) if hot < 0.23 else soot
        forge.ball(p, (q, q * 0.8, q), tone, 5, 4)
    # Rauchfang: zwei Pfeiler, Sturz, Haube, Kamin
    for s in SIDES:
        forge.box((s * 0.420, 0.92, -0.300), (0.18, 0.50, 0.24), mortar)
        for i in range(3):
            rock((s * 0.425, 0.790 + 0.155 * i, -0.285), (0.215, 0.168, 0.300), 0)
    forge.box((0, 0.92, -0.395), (0.80, 0.50, 0.06), soot)
    for k in range(7):  # Bogen
        a = PI * (k + 0.5) / 7
        p = Vector((0.385 * math.cos(a), 1.110 + 0.105 * math.sin(a), -0.200))
        forge.ball(p, (0.078, 0.062, 0.085), GOLD if k == 3 else mix(rng.choice(stones), (0.66, 0.36, 0.26), 0.45), 6, 4, Matrix.Rotation(a - PI / 2, 3, "Z"))
    square = lambda y, x, z, c: [Vector((sx * x, y, c + sz * z)) for sx, sz in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    hood = [square(1.150, 0.510, 0.165, -0.280), square(1.235, 0.500, 0.165, -0.280), square(1.420, 0.240, 0.135, -0.290), square(1.470, 0.185, 0.130, -0.290)]
    weave(forge, hood, mortar)
    patch(forge, hood[0], soot)
    for i, (y, x, z) in enumerate(((1.215, 0.470, 0.150), (1.300, 0.360, 0.140), (1.385, 0.255, 0.130))):  # Steine auf der Haube
        count = (5, 4, 3)[i]
        for k in range(count):
            t = -x + 2 * x * (k + 0.5) / count
            rock((t, y, -0.285 + z), (2 * x / count * 1.12, 0.105, 0.080), 0)
            rock((t, y, -0.285 - z), (2 * x / count * 1.12, 0.105, 0.070), 0)
        for s in SIDES:
            rock((s * x * 1.02, y, -0.285), (0.090, 0.105, 0.230), 0)
    for i in range(3):
        for k in range(8):
            a = TAU * (k + 0.5 * (i % 2)) / 8
            rock((0.155 * math.cos(a), 1.480 + 0.090 * i, -0.290 + 0.125 * math.sin(a)), (0.125, 0.105, 0.070), -a + PI / 2)
    weave(forge, [[Vector((r * 1.18 * math.cos(TAU * k / 12), y, -0.290 + r * math.sin(TAU * k / 12))) for k in range(12)] for y, r in ((1.700, 0.170), (1.745, 0.178), (1.750, 0.105), (1.560, 0.098), (1.560, 0.0))], lambda i, k: soot if i > 1 else (0.62, 0.36, 0.27))
    weave(forge, [[Vector((r * 1.18 * math.cos(TAU * k / 12), y, -0.290 + r * math.sin(TAU * k / 12))) for k in range(12)] for y, r in ((1.700, 0.170), (1.690, 0.100), (1.420, 0.100))], mortar)
    # Schuerhaken lehnt an der Seite
    forge.tube([(0.565, 0.02, 0.33), (0.535, 0.86, 0.23), (0.525, 0.92, 0.22), (0.490, 0.945, 0.215)], 0.011, iron, 6)


# ---------------------------------------------------------------- Burgschnecke
SAND, GLOSS, SHADE, SOLE = (0.76, 0.55, 0.35), (0.91, 0.76, 0.58), (0.60, 0.40, 0.25), (0.88, 0.72, 0.54)
WIDE = [(-0.95, 0.012), (-0.90, 0.052), (-0.78, 0.100), (-0.62, 0.142), (-0.35, 0.205), (-0.05, 0.240), (0.20, 0.238), (0.40, 0.222), (0.54, 0.204), (0.66, 0.176), (0.725, 0.132), (0.755, 0.070)]
TALL = [(-0.95, 0.022), (-0.90, 0.055), (-0.78, 0.095), (-0.62, 0.150), (-0.35, 0.285), (-0.05, 0.410), (0.20, 0.430), (0.40, 0.405), (0.54, 0.330), (0.66, 0.190), (0.725, 0.095), (0.755, 0.040)]


def along(table, z):
    for (z0, v0), (z1, v1) in zip(table, table[1:]):
        if z <= z1:
            t = beast_forms.ease((z - z0) / (z1 - z0)) * 0.35 + 0.65 * (z - z0) / (z1 - z0)
            return v0 + (v1 - v0) * t
    return table[-1][1]


def slug(model, stations, origin, lap):
    """Koerperstueck quer zu z: breite Sohle mit gewelltem Saum, darueber der Ruecken. lap = Stationen in der Ueberlappung."""
    rows = []
    for z in stations:
        w, h = along(WIDE, z), along(TALL, z)
        shrink = 0.94 if z in lap else 1.0
        wave = 1 + 0.045 * math.sin(z * 26) if abs(z) < 0.72 else 1
        half = [(w * 0.92, 0.0), (w * 1.10 * wave, 0.012), (w * 1.12 * wave, min(0.034, h * 0.5)), (w * 0.94, min(0.062, h * 0.62)), (w * 0.90, h * 0.36), (w * 0.80, h * 0.62), (w * 0.58, h * 0.85), (w * 0.30, h * 0.97), (0, h)]
        pts = half + [(-x, y) for x, y in half[-2::-1]]
        rows.append([Vector((x * shrink, y * (1.0 if y < 0.07 else shrink), z - origin)) for x, y in pts])
    count = len(rows[0])

    def tone(i, k):
        k = min(k, count - 2 - k) if k < count - 1 else -1
        if k < 0:
            return SHADE
        if k in (0, 1):
            return SOLE
        if k == 2:
            return mix(SOLE, SAND, 0.5)
        if k == 3:
            return mix(SAND, SHADE, 0.55 if i % 2 else 0.2)
        return mix(SAND, GLOSS, (0.0, 0.12, 0.62, 0.95)[k - 4] * (1.0 if i % 2 else 0.75))

    weave(model, rows, tone)
    for row in (rows[0], rows[-1]):
        middle = sum(row, Vector()) / count
        for k in range(count):
            patch(model, [row[k], row[(k + 1) % count], middle], SAND)


def bumps(model, spots, size=0.022):
    for x, y, z in spots:
        for s in SIDES:
            model.ball((s * x, y, z), (size * 0.6, size * 0.85, size * 1.3), mix(SAND, GLOSS, 0.55), 7, 4)


def castle_snail():
    tail = Model("burgTail")  # hinteres Drittel, Ursprung an der Trennstelle z = -.35, nach -z
    slug(tail, [-0.95, -0.90, -0.82, -0.72, -0.60, -0.48, -CUT, -CUT + LAP], -CUT, (-CUT + LAP,))
    bumps(tail, [(0.168, 0.165, -0.08), (0.122, 0.112, -0.24)])
    foot = Model("burgFoot")  # Mitte, Ursprung auf dem Boden, Trennstellen bei z = -.35 und .35
    slug(foot, [-CUT - LAP, -CUT, -0.24, -0.12, 0.0, 0.12, 0.24, CUT, CUT + LAP], 0, (-CUT - LAP, CUT + LAP))
    bumps(foot, [(0.190, 0.185, -0.20), (0.214, 0.170, 0.02), (0.206, 0.205, 0.22), (0.176, 0.285, 0.10)])
    neck = Model("burgNeck")  # vorderes Stueck mit dem Hals, Ursprung an der Trennstelle z = .35, nach +z
    slug(neck, [CUT - LAP, CUT, 0.44, 0.53, 0.61, 0.68, 0.725, 0.755], CUT, (CUT - LAP,))
    neck.loft([((0, 0.180, 0.030), 0.110, 0.110, SAND), ((0, 0.280, 0.115), 0.156, 0.150, SAND), ((0, 0.390, 0.215), 0.144, 0.136, SAND), ((0, 0.500, 0.300), 0.128, 0.120, SAND), ((0, 0.560, 0.350), 0.110, 0.100, SAND)], 12, SOLE, -0.55)
    for k in range(3):  # helle Falten am Hals
        y, z, r = 0.305 + 0.070 * k, 0.262 + 0.050 * k, 0.118 - 0.006 * k
        neck.tube([(-r, y + 0.045, z - 0.050), (-r * 0.55, y, z + 0.020), (0, y - 0.012, z + 0.045), (r * 0.55, y, z + 0.020), (r, y + 0.045, z - 0.050)], [0.006, 0.012, 0.014, 0.012, 0.006], mix(SOLE, SAND, 0.4), 6)
    bumps(neck, [(0.146, 0.345, 0.14), (0.136, 0.440, 0.23)])

    head = Model("burgHead")  # Ursprung am Halsansatz, Blick nach +z
    head.loft([((0, -0.010, -0.050), 0.105, 0.100, SAND), ((0, 0.030, 0.020), 0.142, 0.132, SAND), ((0, 0.062, 0.110), 0.160, 0.140, SAND), ((0, 0.056, 0.200), 0.142, 0.118, SAND), ((0, 0.040, 0.262), 0.088, 0.075, SOLE)], 14, SOLE, -0.45)
    smile = [(-0.151, 0.082, 0.180), (-0.137, 0.046, 0.216), (-0.090, 0.018, 0.252), (-0.045, 0.004, 0.274), (0, 0.000, 0.281), (0.045, 0.004, 0.274), (0.090, 0.018, 0.252), (0.137, 0.046, 0.216), (0.151, 0.082, 0.180)]
    head.tube(smile, [0.004, 0.006, 0.0075, 0.008, 0.008, 0.008, 0.0075, 0.006, 0.004], INK, 6)
    head.tube([(x * 0.98, y - 0.021, z - 0.004) for x, y, z in smile[1:-1]], [0.008, 0.013, 0.016, 0.017, 0.016, 0.013, 0.008], SOLE, 6)
    for s in SIDES:
        head.ball((s * 0.131, 0.114, 0.160), (0.016, 0.027, 0.034), (0.90, 0.62, 0.48), 9, 6)  # rosige Wangen
        head.ball((s * 0.022, 0.078, 0.272), (0.007, 0.005, 0.005), INK, 5, 4)
        head.tube([(s * 0.078, -0.020, 0.215), (s * 0.108, -0.066, 0.272), (s * 0.120, -0.078, 0.322)], [0.024, 0.017, 0.013], SAND, 7)  # untere Fuehler
        head.ball((s * 0.121, -0.079, 0.328), 0.021, GLOSS, 7, 5)
        head.ball((s * 0.075, 0.176, 0.105), (0.042, 0.026, 0.042), SAND, 8, 5)  # Sockel der Augenstiele

    eye = Model("burgEye")  # Augenstiel nach +y, Auge oben, wird zweimal gezeichnet
    eye.loft([((0, -0.020, 0), 0.036, 0.036, SAND), ((0, 0.040, 0.004), 0.028, 0.028, SAND), ((0, 0.140, 0.008), 0.022, 0.022, mix(SAND, GLOSS, 0.4)), ((0, 0.235, 0.004), 0.026, 0.026, GLOSS)], 9)
    c, look = (0, 0.275, 0.004), (0, -0.02, 1)
    eye.ball(c, 0.056, lambda d: WHITE if d.z > -0.1 else SAND, 7, 7)
    f = Vector(look).normalized()
    disc = lambda r, push: [Vector(c) + (f + Vector((math.cos(TAU * k / 12), math.sin(TAU * k / 12), 0)) * r).normalized() * 0.056 * push for k in range(12)]
    weave(eye, [disc(0.62, 0.99), disc(0.58, 1.035), disc(0.34, 1.05)], (0.42, 0.26, 0.15))
    weave(eye, [disc(0.34, 1.05), [Vector(c) + f * 0.056 * 1.07] * 12], INK)
    eye.ball(Vector(c) + (f + Vector((0.24, 0.34, 0))).normalized() * 0.060, 0.010, WHITE, 5, 4)
    lid(eye, c, 0.056, look, mix(SAND, GLOSS, 0.35), 50, 200, 9, 3)
    lid(eye, c, 0.056, look, mix(SAND, GLOSS, 0.5), -44, -110, 9, 2)
    shell_castle()


def shell_castle():
    cream, clay, rust = (0.93, 0.86, 0.72), (0.80, 0.44, 0.28), (0.62, 0.28, 0.19)
    stone, joint, wood, dark = (0.88, 0.80, 0.67), (0.70, 0.60, 0.48), (0.52, 0.32, 0.18), (0.24, 0.15, 0.11)
    gold, moss, moss2 = (0.94, 0.70, 0.26), (0.34, 0.52, 0.18), (0.50, 0.66, 0.24)
    shell = Model("burgShell", 0.04)
    rng = random.Random(11)
    # Spirale in der Ebene x = 0: Oeffnung vorne unten auf dem Koerper, dann vorne hoch, oben herum und nach innen
    heart, turns, steps, seg = Vector((0, 0.255, -0.075)), 2.15, 15, 12

    def whorl(t):  # t in Umdrehungen ab der Oeffnung
        s = 0.44 ** t
        a = math.radians(-35) + TAU * t
        out = Vector((0, math.sin(a), math.cos(a)))
        return heart + out * 0.270 * s, out, 0.245 * s, 0.290 * s ** 0.42

    def loop(t, grow=1.0):
        c, out, r, w = whorl(t)
        return [c + out * r * grow * math.cos(TAU * k / seg) + Vector((w * grow * math.sin(TAU * k / seg), 0, 0)) for k in range(seg)]

    total = int(turns * steps)

    def paint(i, k):
        k = min(k, seg - 1 - k)  # 0 = Aussenkante der Windung
        if k == 0:
            return clay if i % 3 else rust
        if k == 1:
            return cream if i % 3 else clay
        if k == 2:
            return clay if (i // 2) % 2 else cream
        return mix(cream, clay, 0.25 if i % 2 else 0.05)

    weave(shell, [loop(i / steps) for i in range(total + 1)], paint)
    lip = [loop(0.0, 1.0), loop(-0.012, 1.085), loop(-0.045, 1.070), loop(-0.050, 0.90), loop(0.02, 0.80)]
    weave(shell, lip, lambda i, k: gold if i < 3 else rust)
    # Mantel: Haut quillt aus der Oeffnung auf den Ruecken
    c, out, _, _ = whorl(0.0)
    down = Vector((0, -out.z, out.y))
    skin = [loop(0.02, 0.84)] + [[c + (p - c) * q + down * push for p in loop(0.0, 1.0)] for q, push in ((0.86, 0.045), (0.72, 0.100), (0.42, 0.135))]
    weave(shell, skin + [[c + down * 0.145] * seg], lambda i, k: mix(SAND, GLOSS, 0.25 if k % 2 else 0.05))
    weave(shell, [loop(total / steps), [whorl(total / steps)[0]] * seg], gold)
    for s in SIDES:  # goldene Naht entlang der Spirale und Knopf in der Mitte
        seam = []
        for i in range(0, 25):
            c, out, r, w = whorl(0.98 + 1.02 * i / 24)
            seam.append(c + out * r * 0.90 + Vector((s * w * 0.62, 0, 0)))
        shell.tube(seam, [0.013 - 0.006 * i / 24 for i in range(25)], gold, 5)
        c, out, r, w = whorl(turns)
        shell.ball(c + Vector((s * w * 0.80, 0, 0)), (0.035, 0.050, 0.050), gold, 9, 6)

    # Aus dem Haus waechst die Burg: Sockel, der aus Schalenfarbe in Mauerwerk uebergeht
    axis = Vector((0, 0, -0.075))
    ring = lambda y, r, n=20, twist=0.0, oval=1.0: [axis + Vector((r * oval * math.sin(TAU * (k + twist) / n), y, r * math.cos(TAU * (k + twist) / n))) for k in range(n)]
    base = [(0.440, 0.325, 0.80), (0.530, 0.318, 0.84), (0.610, 0.290, 0.93), (0.680, 0.262, 1.0), (0.750, 0.248, 1.0), (0.820, 0.246, 1.0)]
    course = lambda i, k: mix(cream if i < 2 else stone, clay if i < 3 else joint, (0.04, 0.16, 0.09, 0.28)[(k * 7 + i * 5 + k * k * i) % 4])
    weave(shell, [ring(y, r, 20, 0.0, o) for y, r, o in base], course)
    for i in range(12):  # einzelne Mauersteine in der Uebergangszone
        a, y = 2.399963 * i, 0.560 + 0.240 * i / 12
        r = 0.318 - 0.30 * (y - 0.53) if y < 0.75 else 0.250
        d = Vector((math.sin(a), 0, math.cos(a)))
        if d.z > 0.80:
            continue
        shell.box(axis + d * (r - 0.004) + UP * y, (0.075, 0.042, 0.030), mix(stone, clay, 0.25 + 0.3 * (i % 2)), (0, a, 0), 0.9)
    # Kragsteine, Wehrgang, Zinnenkranz
    weave(shell, [ring(0.805, 0.246), ring(0.835, 0.288), ring(0.890, 0.292), ring(0.890, 0.252), ring(0.862, 0.250), ring(0.862, 0.130)], lambda i, k: (joint, stone, stone, joint, wood)[i])
    weave(shell, [ring(0.838, 0.293), ring(0.846, 0.301), ring(0.854, 0.293)], gold)
    for k in range(10):
        a = TAU * (k + 0.5) / 10
        shell.box(axis + Vector((math.sin(a) * 0.272, 0.928, math.cos(a) * 0.272)), (0.098, 0.085, 0.044), stone if k % 2 else mix(stone, clay, 0.22), (0, a, 0), 0.94)
        shell.box(axis + Vector((math.sin(a) * 0.272, 0.975, math.cos(a) * 0.272)), (0.106, 0.016, 0.052), clay, (0, a, 0))
    # Zinnen laufen auf dem Kamm des Hauses von hinten zum Turm hinauf
    for k in range(6):
        t = 0.425 + 0.046 * k
        c, out, r, _ = whorl(t)
        a = math.atan2(out.y, out.z)
        shell.box(c + out * (r + 0.022), (0.110, 0.070, 0.072), stone if k % 2 else mix(stone, clay, 0.35), (PI / 2 - a, 0, 0), 0.90)
    # Rundturm mit spitzem Dach
    tower = [(0.850, 0.172), (0.930, 0.160), (1.020, 0.156), (1.110, 0.156), (1.150, 0.182), (1.185, 0.184)]
    weave(shell, [ring(y, r, 16) for y, r in tower], lambda i, k: joint if i == 3 else mix(stone, joint, (0.06, 0.34, 0.18, 0.46)[(k * 5 + i * 3 + k * k * i) % 4]))
    roof = [(1.165, 0.226), (1.178, 0.232), (1.250, 0.168), (1.330, 0.104), (1.405, 0.050), (1.452, 0.012)]
    weave(shell, [ring(y, r, 16, 0.5 * (i % 2)) for i, (y, r) in enumerate(roof)], lambda i, k: gold if i == 0 else mix(clay, rust, 0.15 + 0.6 * ((k + i) % 2)))
    weave(shell, [ring(1.165, 0.226, 16), ring(1.185, 0.150, 16)], dark)
    shell.tube([axis + UP * 1.430, axis + UP * 1.580], 0.008, gold, 6)
    shell.ball(axis + UP * 1.588, 0.017, gold, 7, 5)
    shell.torus(axis + UP * 1.452, (0, 1, 0), 0.014, 0.007, gold, 8, 4)
    # Erker mit eigenem Daechlein auf beiden Seiten
    for s in SIDES:
        c = Vector((s * 0.262, 0, -0.110))
        lathe(shell, c, (0, 1, 0), [(0.690, 0.0, joint), (0.745, 0.058, joint), (0.760, 0.066, stone), (0.915, 0.062, stone), (0.915, 0.088, gold), (0.924, 0.090, clay), (1.000, 0.044, rust), (1.075, 0.0, rust)], 10)
        shell.ball(c + UP * 1.080, 0.012, gold, 6, 4)
        window(shell, c + Vector((s * 0.063, 0.835, 0)), (s, 0, 0), 0.026, 0.060, joint)
        window(shell, c + Vector((s * 0.018, 0.835, 0.060)), (s * 0.3, 0, 1), 0.022, 0.054, joint)
    for a in (0.0, 0.42 * PI, PI, -0.42 * PI):
        d = Vector((math.sin(a), 0, math.cos(a)))
        window(shell, axis + d * 0.158 + UP * 1.060, d, 0.034, 0.080, joint)
    # Holztor vorne am Sockel, davor ein Trittbrett und zwei Laternen
    gate, face = Vector((0, 0.680, 0.203)), Vector((0, 0.18, 1)).normalized()
    side, up = Vector((1, 0, 0)), Vector((0, 1, -0.18)).normalized()
    arch = lambda w, h, push: [gate + side * x + up * y + face * push for x, y in [(-w, -0.085), (w, -0.085), (w, h)] + [(w * math.cos(PI * k / 6), h + w * math.sin(PI * k / 6)) for k in range(1, 6)] + [(-w, h)]]
    weave(shell, [arch(0.074, 0.015, -0.05), arch(0.074, 0.015, 0.024), arch(0.054, 0.012, 0.024), arch(0.054, 0.012, 0.010)], lambda i, k: joint if k % 2 else stone)
    door = lambda x, y: gate + side * x + up * y + face * 0.010  # Bretter zwischen den Baendern einzeln, sonst gelten sie als verdeckt
    for x0, x1 in ((-0.054, -0.018), (-0.018, 0.018), (0.018, 0.054)):
        for y0, y1 in ((-0.085, -0.055), (-0.055, 0.010)):
            patch(shell, [door(x0, y0), door(x1, y0), door(x1, y1), door(x0, y1)], wood)
        crown = [door(x, 0.012 + math.sqrt(max(0, 0.054 ** 2 - x * x))) for x in (x1, (x0 + x1) / 2, x0)]
        patch(shell, [door(x0, 0.010), door(x1, 0.010)] + crown, wood)
    for x in (-0.018, 0.018):
        shell.box(gate + side * x + face * 0.011 + up * -0.012, (0.004, 0.140, 0.004), dark, (-0.18, 0, 0))
    for y in (-0.055, 0.010):
        shell.box(gate + up * y + face * 0.013, (0.104, 0.011, 0.006), gold, (-0.18, 0, 0))
    shell.ball(gate + side * 0.030 + up * -0.038 + face * 0.018, 0.0080, gold, 6, 4)
    shell.box(gate + up * -0.098 + face * 0.045, (0.170, 0.020, 0.090), wood)
    for s in SIDES:
        p = gate + side * s * 0.100 + up * 0.030 + face * 0.026
        shell.tube([p - face * 0.03, p + face * 0.012], 0.005, dark, 4)
        shell.ball(p + face * 0.014 - UP * 0.018, (0.012, 0.017, 0.012), HOT, 6, 4)
    # Moos: Polster auf den Schultern des Hauses, Zotteln am Wehrgang
    for t, x, q in ((0.10, 0.13, 0.055), (0.15, -0.16, 0.065), (0.20, 0.17, 0.045), (0.45, 0.13, 0.060), (0.50, -0.14, 0.055), (0.57, 0.12, 0.045), (0.64, -0.11, 0.045)):
        c, out, r, w = whorl(t)
        p = c + out * r * math.sqrt(max(0.05, 1 - (x / w) ** 2)) * 0.98 + Vector((x, 0, 0))
        n = Vector((x / w, out.y, out.z)).normalized()
        turn = UP.rotation_difference(n).to_matrix()
        shell.ball(p, (q, q * 0.34, q * 0.85), lambda d: moss2 if d.y > 0.5 else moss, 8, 5, turn)
        if q > 0.05:
            shell.ball(p + turn @ Vector((q * 0.75, 0.0, q * 0.35)), (q * 0.5, q * 0.24, q * 0.45), moss, 6, 4, turn)
    for k in range(9):
        a = 1.0 + 4.4 * k / 8
        d = Vector((math.sin(a), 0, math.cos(a)))
        long = 0.060 + 0.050 * rng.random()
        shell.spike(axis + d * 0.292 + UP * 0.872, axis + d * 0.302 + UP * (0.872 - long), 0.026, moss2 if k % 2 else moss, moss, 5, 0.45)

    shell.faces = [([p * 0.935 for p in points], color) for points, color in shell.faces]  # mit Koerper 1.9 m hoch

    flag = Model("burgFlag", 0.02)  # Wimpel nach +x, Ursprung an der Stange
    for f in SIDES:
        wave = lambda x, y: Vector((x, y, 0.004 * f + 0.014 * math.sin(x * 26)))
        xs = [0.0, 0.055, 0.110, 0.165, 0.215]
        top = [wave(x, 0.060 - 0.075 * x) for x in xs] + [wave(0.270, 0.052)]
        mid = [wave(x, 0.0) for x in xs] + [wave(0.215, 0.0)]
        low = [wave(x, -0.060 + 0.075 * x) for x in xs] + [wave(0.270, -0.052)]
        for k in range(5):
            tone = (rust, clay)[k % 2]
            for quad in ([mid[k], mid[k + 1], top[k + 1], top[k]], [low[k], low[k + 1], mid[k + 1], mid[k]]):
                leaf(flag, quad, (0, 0, f), tone)
        star = [Vector((0.090 + 0.034 * math.cos(TAU * k / 8), 0.034 * math.sin(TAU * k / 8), f * 0.007 + 0.014 * math.sin(0.090 * 26))) for k in range(8)]
        leaf(flag, star, (0, 0, f), gold)
    flag.tube([(0, -0.068, 0), (0, 0.068, 0)], 0.013, gold, 6)


def window(model, p, look, w, h, frame_tone):
    """Leuchtendes Fensterchen mit Rahmen und Kreuz."""
    p, f = Vector(p), Vector(look).normalized()
    side = UP.cross(f).normalized()
    shape = lambda s, push: [p + side * x * s + UP * y * s + f * push for x, y in ((-w / 2, -h / 2), (w / 2, -h / 2), (w / 2, h * 0.22), (0, h / 2), (-w / 2, h * 0.22))]
    weave(model, [shape(1.45, -0.012), shape(1.45, 0.010), shape(1.0, 0.010), shape(1.0, 0.003)], frame_tone)
    pane(model, shape(1.0, 0.004), HOT)
    a = math.atan2(f.x, f.z)
    model.box(p + f * 0.006, (0.005, h * 0.9, 0.004), DARK, (0, a, 0))
    model.box(p + f * 0.006 - UP * h * 0.05, (w * 0.95, 0.005, 0.004), DARK, (0, a, 0))


frog()
badger()
smithy()
castle_snail()
for m in models:
    finish(m)
args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
target = args[0] if args else os.path.join(HERE, "..", "Unity", "Assets", "Resources", "CourtModels.bytes")
lumen.save(target, [m.build() for m in models])
