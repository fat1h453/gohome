"""Baut die Kleinteile und Bauten der Etappe Alltag: Unity/Assets/Resources/ErrandModels.bytes.

blender --background --factory-startup --python-exit-code 3 --python Blender/build_errands.py
Optional hinter "--": anderer Zielpfad.

Butter und Messer, Kochtopf mit Luke, Feuersteine und Feuer, Tiefgarage, Fahrzeugaufzug, Villa, Trinkplatz, Pflegegeraete,
Lid der Luxusfahrzeuge, Reifenplanet. Formen und Farben kommen aus build_planet.py (Plain, Car) und world_forms.py (W).
x = rechts, y = oben, z = vorne, Meter. Ursprung = Drehpunkt, er steht bei jedem Modell dabei.

erCityLand entsteht aus motorLand (VoyageModels.bytes): Wer Voyage neu baut, baut danach auch diese Datei neu. Das Loch
GARAGE_HOLE kommt aus build_highway.py, dort fehlt der Stadtboden an derselben Stelle.
"""
import os

HOME = os.path.dirname(os.path.abspath(__file__))
import sys

sys.dont_write_bytecode = True
sys.path.append(HOME)
with open(os.path.join(HOME, "build_planet.py"), encoding="utf-8") as planet:
    exec(compile(planet.read().split("import struct\n\nHERE")[0], "build_planet.py", "exec"))
import struct

import hero_forms as hf
import world_forms as wf
from world_forms import W

del models[:]
FAR = wf.FAR = False
ready = []  # fertige Mo-Modelle
S3, C3 = math.sin, math.cos


def wood(m):
    ready.append(m)
    return m


# ================================================================ 05 Butter

BUTTER_LONG, BUTTER_HIGH, BUTTER_WIDE = 0.110, 0.046, 0.062
PLATE_TOP = 0.009  # Hoehe des Tellerspiegels


def butter_plate():
    """Teller, Ursprung Mitte unten, Spiegel bei y = PLATE_TOP, Halbmesser .105."""
    m = wood(W("erPlate", 1))
    cream, teal, gold = (246, 240, 224), (44, 122, 128), (232, 168, 62)
    prof = [(0.000, 0.0004), (0.000, 0.052), (0.004, 0.056), (0.006, 0.070), (0.014, 0.101), (0.017, 0.105), (0.019, 0.103), (0.0165, 0.096), (0.0125, 0.084), (0.0105, 0.075), (PLATE_TOP, 0.066), (PLATE_TOP, 0.0004)]
    m.lathe((0, 0, 0), (0, 1, 0), prof, lambda j, i, p: gold if j in (5, 6) else teal if j in (7, 8) else cream, 84)


def butter(name, soft_):
    """Butterstueck auf y = 0, Laenge entlang x. erButter und erButterSoft haben dieselben Punkte in derselben Reihenfolge:
    Das Spiel blendet Punkt fuer Punkt ueber und laesst die Butter genau unter der Klinge nachgeben."""
    m = wood(W(name, 2))
    fresh, light, deep = (250, 220, 120), (255, 238, 168), (232, 190, 84)
    n, half, side = 64, BUTTER_LONG / 2, 18
    rings = []
    for k in range(n + 1):
        u = -1 + 2 * k / n
        x = half * u
        end = max(0.0, (abs(u) - 0.90) / 0.10)
        ring = []
        # Umriss: Boden, rechte Flanke, Oberseite in side * 2 Feldern, linke Flanke
        r = 0.005
        w, h = BUTTER_WIDE / 2 - 0.0035 * end ** 2, BUTTER_HIGH - 0.0035 * end ** 2
        line = [(w - 0.002, 0.0), (w, 0.004), (w, h * 0.35), (w, h * 0.7), (w, h - r), (w - 0.0015, h - 0.0015)]
        line += [((w - r) * (1 - i / side), h) for i in range(2 * side + 1)]
        line += [(-a, b) for a, b in reversed(line[:6])]
        for z, y in line:
            if soft_:
                # Gestrichen: Mulde ueber die ganze Breite, feine Streifen, vorne aufgeschobener Wulst, Flanken weichen aus
                part = max(0.0, min(1.0, (y - h * 0.2) / (h * 0.8)))
                ramp = max(0.0, min(1.0, (u + 1.16) / 0.30))
                dip = 0.0165 * ramp * ramp * (3 - 2 * ramp)
                pile = math.exp(-((u - 0.84) / 0.12) ** 2)
                streak = 0.0009 * math.sin(z * 900) + 0.0005 * math.sin(z * 2300 + 1)
                y += part ** 1.5 * (-dip * (1 - 1.1 * pile) + streak * ramp * (1 - pile)) + part * 0.003 * pile
                z *= 1 + 0.10 * math.sin(math.pi * min(1, y / h)) * ramp
                x2 = x + 0.010 * pile * part
            else:
                x2 = x
            ring.append((x2, y, z))
        rings.append(ring)

    def tone(j, i, p):
        top = 6 <= i <= 6 + 2 * side
        if soft_ and top:
            return (255, 250, 208) if i % 7 == 2 else light if i % 2 else hf.mx(light, fresh, 0.55)
        return hf.mx(fresh, light, 0.35) if top else hf.mx(deep, fresh, min(1, p[1] / BUTTER_HIGH * 1.3))

    m.loft(rings, tone)


def butter_curl():
    """Buttersroellchen auf der Klinge, Ursprung an der Schneide unten, Achse z, waechst mit der Skalierung."""
    m = wood(W("erButterCurl", 3))
    n, rows = 64, []
    for z in (-0.021, -0.019, -0.010, 0, 0.010, 0.019, 0.021):
        thin = 0.6 if abs(z) > 0.02 else 1
        ring_out, ring_in = [], []
        for k in range(n + 1):
            a, r = 4.2 * math.pi * k / n, 0.0025 + 0.0088 * k / n
            c = (r * S3(a), 0.0113 - r * C3(a) + 0.0007 * S3(z * 320 + a))
            t = 0.0013 * thin
            ring_out.append((c[0] + t * S3(a), c[1] - t * C3(a), z))
            ring_in.append((c[0] - t * S3(a), c[1] + t * C3(a), z))
        rows.append(ring_out + ring_in[::-1])
    m.loft(rows, lambda j, i, p: (255, 238, 168) if i <= n else (246, 214, 112))


def butter_knife():
    """Buttermesser: Ursprung Mitte des Griffs, Laengsachse z, Klinge nach +z, Schneide nach -y, flache Seiten nach +-x.
    Griff z -.052 bis .048 (Halbmesser .0088), Klinge bis z = .172, Schneide bei y = -.0125."""
    m = wood(W("erKnife", 4))
    horn, brass, steel, shine, dark = (168, 74, 52), (232, 168, 62), (188, 202, 212), (238, 246, 250), (120, 134, 150)
    rows = []
    for z, r in ((-0.0545, 0.0004), (-0.053, 0.0060), (-0.048, 0.0092), (-0.036, 0.0094), (-0.015, 0.0084), (0.010, 0.0090), (0.030, 0.0086), (0.042, 0.0074)):
        rows.append([(r * 0.82 * S3(TAU * i / 18), r * 1.05 * C3(TAU * i / 18), z) for i in range(18)])
    m.loft(rows, lambda j, i, p: brass if j < 2 else horn)
    for z in (-0.022, 0.018):
        for s in SIDES:
            m.lathe((s * 0.0066, 0, z), (s, 0, 0), [(0, 0.0026), (0.0010, 0.0022), (0.0012, 0.0003)], brass, 14)
    m.lathe((0, 0, 0.040), (0, 0, 1), [(0, 0.0082), (0.002, 0.0092), (0.006, 0.0088), (0.0085, 0.0050)], brass, 26)
    # Klinge: Querschnitt mit Ruecken oben und duenner Schneide unten, Spitze gerundet
    cuts = [(0.046, 0.0045, -0.0045), (0.054, 0.0050, -0.0060), (0.062, 0.0068, -0.0112), (0.075, 0.0078, -0.0125), (0.110, 0.0085, -0.0125), (0.140, 0.0085, -0.0125), (0.156, 0.0070, -0.0122), (0.165, 0.0040, -0.0108), (0.170, -0.0004, -0.0084), (0.172, -0.0030, -0.0056)]
    rows = []
    for z, top, low in cuts:
        t = 0.0016 if z < 0.165 else 0.0010
        ring = []
        for q, w in ((0, 0.55), (0.15, 1), (0.55, 0.95), (0.85, 0.50), (1, 0.12)):
            ring.append((t * w, top + (low - top) * q, z))
        rows.append(ring + [(-x, y, zz) for x, y, zz in reversed(ring)])
    # Polierter Ruecken, Schliff und schmaler Lichtreflex quer ueber die Klinge
    def polish(j, i, p):
        if j == 0:
            return dark
        if i in (3, 4, 5, 6):
            return (255, 255, 247)
        if i in (0, 9) or j == 5:
            return shine
        return hf.mx(steel, dark, 0.32 if i in (1, 8) else 0.06)

    m.loft(rows, polish)


# ================================================================ 06 Kochtopf, Feuersteine, Feuer

POT_TILT = 0.35  # Neigung der Luke um x
HATCH = Vector((0.305, 0.0850, 0.0))  # Scharnier im Gehaeuse
HOUSING = hf.T(0, 0.605, 0.10) @ hf.RX(POT_TILT)
POT = dict(COPPER=(188, 104, 62), COPPER2=(142, 74, 48), TEAL=(44, 122, 128), TEAL2=(30, 88, 98), BRASS=(232, 168, 62), CREAM=(246, 236, 208), DARK=(30, 32, 44), STEEL=(168, 182, 192), NAVY=(34, 48, 78), HOT=(255, 226, 130), SOUP=(238, 138, 46))
for _name in ("COPPER", "COPPER2", "TEAL", "TEAL2", "BRASS", "CREAM", "STEEL", "NAVY", "HOT"):
    if hasattr(wf, _name):
        POT[_name] = tuple(getattr(wf, _name))[:3]


def cook_pot():
    """Der Topf cookPot aus world_sites.py mit echter Oeffnung statt aufgemalter Tuer. Gleicher Ursprung (Mitte unten), gleicher
    Platz fuer potDisplay. Oeffnung .40 x .33, unten kocht die Suppe bei y = .33."""
    P, m = POT, wood(W("erPot", 41))
    cu, cu2, teal, teal2, brass, cream, dark, steel = (P[k] for k in ("COPPER", "COPPER2", "TEAL", "TEAL2", "BRASS", "CREAM", "DARK", "STEEL"))
    prof = [(0, .01), (0, .30), (.03, .38), (.10, .455), (.22, .495), (.36, .49), (.46, .465), (.48, .50), (.52, .505), (.55, .47), (.58, .40)]
    m.loft([[(r * S3(TAU * i / 40), y, r * C3(TAU * i / 40)) for i in range(40)] for y, r in prof], lambda j, i, p: dark if j < 3 else hf.mx(cu2, cu, .4) if j == 3 else teal if j < 7 else brass if j < 9 else teal2, (1, 0))
    # Deckel: vom Topfrand auf den Umriss des Schachts zu
    x0, x1, z0, z1 = -.135, .285, -.175, .175
    n = 40
    outer, inner = [], []
    for k in range(n):
        a = TAU * k / n
        d = Vector((S3(a), 0, C3(a)))
        mid = Vector(((x0 + x1) / 2, 0, 0))
        reach = min((x1 - x0) / 2 / max(1e-6, abs(d.x)), (z1 - z0) / 2 / max(1e-6, abs(d.z)))
        inner.append(tuple(HOUSING @ (mid + d * reach + Vector((0, -.10, 0)))))
        outer.append((.40 * d.x, .58, .40 * d.z))
    m.loft([outer, inner], teal2, (0, 0))
    m.torus((0, .13, 0), (0, 1, 0), .468, .022, cu, 56, 9)
    for i in range(12):
        m.ell((.503 * S3((i + .5) * TAU / 12), .50, .503 * C3((i + .5) * TAU / 12)), (.018, .018, .018), brass, 10, 7)
    for s in (-1, 1):
        for z in (-.11, .11):
            m.ell((s * .485, .36, z), (.045, .05, .045), cu, 14, 10)
        m.tube(hf.smooth([(s * .49, .36, -.11), (s * .60, .37, -.09), (s * .625, .375, 0), (s * .60, .37, .09), (s * .49, .36, .11)], 5), .024, brass, 12)
    m.lathe((0, .29, .470), (0, 0, 1), [(0, .11), (.03, .112), (.045, .095), (.035, .085)], brass, 30)
    m.ell((0, .29, .490), (.088, .088, .035), P["HOT"], 22, 12)
    m.lathe((0, .56, -.29), (0, 1, 0), [(0, .13), (.05, .12), (.09, .085), (.14, .08), (.14, .01)], lambda j, i, p: cu if j < 2 else brass, 30)
    # Gehaeuse als Rahmen um den Schacht
    m.m = HOUSING
    m.rbox((-.2325, -.025, 0), (.195, .21, .46), .030, cream, 4)
    m.rbox((.3075, -.025, 0), (.045, .21, .46), .020, cream, 4)
    for s in SIDES:
        m.rbox((.075, -.025, s * .2025), (.46, .21, .055), .020, cream, 4)
    # Schacht: nach unten dunkel, innen gluehend, dann die brodelnde Suppe
    depth = [(.062, steel), (.050, dark), (-.16, (92, 44, 30)), (-.245, (176, 76, 34))]
    rows = []
    for y, tone in depth:
        rows.append([(x, y, z) for x, z in ((x0, z0), ((x0 + x1) / 2, z0), (x1, z0), (x1, 0), (x1, z1), ((x0 + x1) / 2, z1), (x0, z1), (x0, 0))])
    m.loft(rows, lambda j, i, p: depth[j][1], (0, 0))
    m.loft([[(x, -.240, z) for x, _, z in rows[0]], [((x0 + x1) / 2 + (x - (x0 + x1) / 2) * .5, -.232, z * .5) for x, _, z in rows[0]]], lambda j, i, p: P["SOUP"] if j else (206, 98, 34), (0, 1))
    for k, (x, z, r) in enumerate(((-.05, -.09, .030), (.10, .06, .038), (.19, -.07, .026), (.02, .10, .022), (.21, .11, .020), (.08, -.11, .018))):
        m.ell((x, -.232, z), (r, r * .6, r), (255, 196, 96) if k % 2 else (250, 164, 66), 12, 7)
    # Tastenfeld wie gehabt
    m.rbox((-.240, .078, 0), (.125, .022, .39), .008, P["NAVY"], 3)
    m.rbox((-.240, .090, -.145), (.095, .012, .055), .005, (120, 240, 220), 3)
    for a in (-1, 0, 1):
        for b in range(3):
            m.rbox((-.240 + a * .032, .092, -.075 + b * .036), (.022, .014, .024), .004, cream, 2)
    m.lathe((-.240, .085, .11), (0, 1, 0), [(0, .046), (.022, .042), (.028, .034), (.029, .01)], cu, 26)
    m.rbox((-.240, .117, .092), (.010, .008, .034), .003, cream, 2)
    for z in (-.13, .13):  # Lager des Scharniers, das Rohr dazwischen gehoert zur Luke
        for d in (-.052, .052):
            m.rbox((HATCH.x, HATCH.y - .008, z + d), (.034, .034, .016), .006, cu, 3)
    m.m = hf.T(0, 0, 0)


def pot_hatch():
    """Luke des Topfs. Ursprung Mitte der Scharnierachse (Achse z), geschlossen liegt sie nach -x bis -.47 und z +-.205.
    Auf geht sie mit negativem Winkel um z."""
    P, m = POT, wood(W("erPotHatch", 42))
    m.m = hf.T(-HATCH.x, -HATCH.y, -HATCH.z)
    m.rbox((.075, .078, 0), (.445, .024, .41), .010, P["STEEL"], 4)
    m.rbox((.080, .092, 0), (.37, .018, .32), .008, P["DARK"], 4)
    m.rbox((.080, .099, 0), (.33, .012, .28), .005, (116, 62, 34), 3)
    for a in range(9):
        for b in range(7):
            c = (.080 + (a - 4) * .035, (b - 3) * .036)
            m.add([(c[0] + .010 * S3(TAU * i / 6), .1062, c[1] + .010 * C3(TAU * i / 6)) for i in range(6)], [tuple(range(6))], P["HOT"])
    m.rbox((.080, .062, 0), (.355, .016, .29), .006, (70, 44, 38), 3)  # Dichtung, passt in den Schacht
    m.tube(hf.smooth([(-.128, .09, -.15), (-.128, .135, -.13), (-.128, .14, 0), (-.128, .135, .13), (-.128, .09, .15)], 4), .014, P["BRASS"], 11)
    for z in (-.13, .13):
        m.tube([(HATCH.x, HATCH.y, z - .040), (HATCH.x, HATCH.y, z + .040)], .014, P["BRASS"], 14)
        m.rbox((.290, .084, z), (.040, .016, .070), .005, P["COPPER"], 3)
    m.m = hf.T(0, 0, 0)


def flint(name, way, seed):
    """Feuerstein mit flacher Reibeflaeche genau in der Ebene x = 0, der Stein liegt auf der Seite way * x. Ursprung Mitte der
    Reibeflaeche. A und B bekommen denselben Ort und gleiten nur gegeneinander in z oder y: So bleiben sie immer in Kontakt."""
    m = wood(W(name, seed))
    rng = random.Random(seed)
    n = 11
    rim = [(rng.uniform(.88, 1.10), rng.uniform(-.10, .10)) for _ in range(n)]
    long, high = (.088, .052) if way < 0 else (.076, .060)
    rows, tones = [], []
    dark, mid, pale, rind = (50, 58, 76), (92, 106, 128), (176, 190, 200), (232, 222, 196)
    for j, (x, k) in enumerate(((0, .86), (.007, .97), (.026, 1.08), (.048, .96), (.066, .70), (.078, .34))):
        ring = []
        for i in range(n):
            a = TAU * (i + rim[i][1]) / n
            r = k * rim[i][0] * (1 if j < 2 else rng.uniform(.90, 1.08))
            ring.append((way * x, high * r * S3(a), long * r * C3(a)))
        rows.append(ring)
    m.loft(rows, lambda j, i, p: pale if j == 0 else hf.mx(dark, mid, ((i * 3 + j * 5) % 7) / 6) if j < 4 else hf.mx(rind, mid, .25 if j == 5 else .5), (1, 1))
    for k in range(7):  # Schleifspuren auf der Reibeflaeche, in Reiberichtung z
        y, l = -.030 + .010 * k, long * (.62 - .10 * abs(k - 3) * .5)
        m.rbox((way * .0004, y, rng.uniform(-.008, .008)), (.0012, .0022, 2 * l), .0005, (226, 234, 238) if k % 2 else (128, 142, 158), 2)


def flint_dust():
    """Abrieb: Splitter um den Ursprung, Halbmesser .04. Dunkle Koerner und ein paar gluehende."""
    m = wood(W("erFlintDust", 7))
    rng = random.Random(7)
    for k in range(16):
        c = Vector((rng.gauss(0, .012), rng.gauss(0, .012), rng.gauss(0, .016)))
        r = rng.uniform(.0018, .0046)
        tone = (255, 206, 96) if k % 4 == 0 else (255, 142, 48) if k % 4 == 1 else (150, 162, 176) if k % 4 == 2 else (74, 82, 100)
        q = [c + Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-1, 1))).normalized() * r * rng.uniform(.8, 1.5) for _ in range(4)]
        m.add([tuple(p) for p in q], [(0, 1, 2), (0, 2, 3), (0, 3, 1), (1, 3, 2)], tone)


PAN_FIRE = 0.095  # Hoehe des Zunders in der Pfanne


def fire_pan():
    """Feuerpfanne mit Zunder unter dem Topf, Ursprung Mitte unten, Halbmesser .27. Der Abrieb faellt hinein, Glut und Flammen
    stehen auf y = PAN_FIRE."""
    P, m = POT, wood(W("erFirePan", 8))
    prof = [(.012, .0004), (.010, .10), (.022, .18), (.060, .245), (.098, .268), (.108, .272), (.110, .262), (.100, .252), (.066, .230), (.050, .17), (.046, .0004)]
    m.lathe((0, 0, 0), (0, 1, 0), prof, lambda j, i, p: P["COPPER2"] if j < 3 else P["COPPER"] if j < 5 else P["BRASS"] if j < 7 else (58, 42, 40), 44)
    rng = random.Random(8)
    for k in range(9):  # Holzscheite sternfoermig
        a, tone = TAU * k / 9 + rng.uniform(-.2, .2), ((132, 84, 52), (104, 64, 44), (156, 108, 66))[k % 3]
        m.tube([(.20 * S3(a), .062, .20 * C3(a)), (.03 * S3(a), .088 + .004 * (k % 3), .03 * C3(a))], .0125, tone, 8)
    for k in range(34):  # trockenes Gras und Spaene in der Mitte
        a, r, b = rng.uniform(0, TAU), rng.uniform(.0, .085), rng.uniform(0, TAU)
        c = Vector((r * S3(a), PAN_FIRE - .3 * r, r * C3(a)))
        d = Vector((S3(b), rng.uniform(-.2, .5), C3(b))) * .040
        m.tube([c - d, c + Vector((0, .008, 0)), c + d], .0019, ((222, 186, 108), (198, 156, 84), (240, 210, 140))[k % 3], 5)


def tongue(m, x, z, r, h, lean, tones, turn, sides=9):
    path = [(.42, 0), (.92, .12), (1.0, .27), (.80, .46), (.50, .66), (.22, .85), (.02, 1.0)]
    rows = []
    for q, t in path:
        sway = .16 * r * S3(5 * t + turn)
        rows.append([(x + lean[0] * t * t + sway + r * q * S3(TAU * i / sides + turn + 1.3 * t), h * t, z + lean[1] * t * t + r * q * C3(TAU * i / sides + turn + 1.3 * t)) for i in range(sides)])
    m.loft(rows, lambda j, i, p: tones[min(j, len(tones) - 1)])


FIRE_RED, FIRE_ORANGE, FIRE_GOLD, FIRE_CORE = (232, 74, 24), (255, 126, 34), (255, 190, 62), (255, 240, 168)


def fires():
    """Drei Stufen, Ursprung unten in der Mitte, y nach oben: erFireGlow (.05 hoch), erFireSmall (.20), erFireCook (.42)."""
    m = wood(W("erFireGlow", 9))
    rng = random.Random(9)
    for k in range(17):
        a, r = 2.4 * k, .085 * math.sqrt(k / 17)
        s = rng.uniform(.010, .019)
        m.ell((r * S3(a), .006 + .004 * (k % 3), r * C3(a)), (s, s * .7, s), (FIRE_CORE, FIRE_GOLD, FIRE_ORANGE, FIRE_RED)[min(3, k // 4 if k % 3 else 1 + k // 6)], 9, 6)
    for k in range(4):
        a = 1.7 * k + .4
        tongue(m, .035 * S3(a), .035 * C3(a), .009, .034 + .008 * (k % 2), (.004, .002), (FIRE_RED, FIRE_ORANGE, FIRE_GOLD), a, 6)
    m = wood(W("erFireSmall", 10))
    tongue(m, 0, 0, .046, .200, (.012, .004), (FIRE_RED, FIRE_ORANGE, FIRE_ORANGE, FIRE_GOLD, FIRE_GOLD, FIRE_GOLD, FIRE_CORE), 0)
    tongue(m, .008, .024, .022, .105, (.004, .006), (FIRE_GOLD, FIRE_CORE), 1, 7)
    for k in range(4):
        a = TAU * k / 4 + .5
        tongue(m, .050 * S3(a), .050 * C3(a), .026, .098 + .022 * (k % 2), (-.012 * S3(a), -.012 * C3(a)), (FIRE_RED, FIRE_RED, FIRE_ORANGE, FIRE_ORANGE, FIRE_GOLD), a, 7)
    m = wood(W("erFireCook", 11))
    tongue(m, 0, 0, .078, .420, (.018, -.010), (FIRE_ORANGE, FIRE_GOLD, FIRE_GOLD, FIRE_CORE, FIRE_CORE, FIRE_GOLD, FIRE_ORANGE), .4, 10)
    for ring, count, r, wide, high in ((0, 6, .095, .050, .30), (1, 9, .165, .040, .20)):
        for k in range(count):
            a = TAU * (k + .5 * ring) / count + .2
            tongue(m, r * S3(a), r * C3(a), wide, high * (1 + .18 * S3(k * 2.4)), (-.035 * S3(a), -.035 * C3(a)), (FIRE_RED, FIRE_RED, FIRE_ORANGE, FIRE_ORANGE, FIRE_GOLD, FIRE_GOLD), a * 2, 7)


# ================================================================ 13 Tiefgarage

GARAGE_X0, GARAGE_X1, GARAGE_DEEP = -9.6, 8.6, 20.0  # Umriss: x, z von 0 bis GARAGE_DEEP
GARAGE_FLOOR = -3.2
RAMP_X0, RAMP_X1, RAMP_LONG = 2.6, 8.5, 13.0
LIGHT = (-8.2, 1.2, 4.8, 12.2)  # Oberlicht: x von, x bis, z von, z bis
GARAGE_AT = (-10.6, 59.4)  # Stadtmeter des Ursprungs, im Spiel um -90 Grad gedreht: lokal +z zeigt dann nach -x
if max(abs(a - b) for a, b in zip(GARAGE_HOLE, (GARAGE_AT[0] - GARAGE_DEEP, GARAGE_AT[0], GARAGE_AT[1] + GARAGE_X0, GARAGE_AT[1] + GARAGE_X1))) > 0.001:
    raise RuntimeError("Umriss der Garage und Loch in build_highway.py passen nicht zusammen")
CONCRETE, CONCRETE2 = rgb(176, 168, 172), rgb(112, 106, 122)


def ramp_high(z):
    """Hoehe der Rampe, weich an beiden Enden. Dieselbe Formel nimmt das Spiel fuer die Wagen."""
    t = max(0.0, min(1.0, z / RAMP_LONG))
    return GARAGE_FLOOR * t * t * (3 - 2 * t)


def tiled(m, x0, x1, y, z0, z1, a, b, size=2.0):
    nx, nz = max(1, round((x1 - x0) / size)), max(1, round((z1 - z0) / size))
    for i in range(nx):
        for j in range(nz):
            p, q, r, s = x0 + (x1 - x0) * i / nx, x0 + (x1 - x0) * (i + 1) / nx, z0 + (z1 - z0) * j / nz, z0 + (z1 - z0) * (j + 1) / nz
            m.face([(p, y, r), (q, y, r), (q, y, s), (p, y, s)], b if (i + j) % 2 else a)


def wall(m, a, b, y0, y1, low, high):
    m.face([(a[0], y0, a[1]), (b[0], y0, b[1]), (b[0], y1, b[1]), (a[0], y1, a[1])], [low, low, high, high])


def rail(m, a, b, high=0.95):
    """Goldenes Gelaender mit Glas auf y = 0."""
    a, b = Vector((a[0], 0, a[1])), Vector((b[0], 0, b[1]))
    way = (b - a).normalized()
    u, n = Vector((-way.z, 0, way.x)) * 0.045, max(1, round((b - a).length / 2.4))
    up = lambda p, y: p + Vector((0, y, 0))
    for y0, y1, tone in ((high - 0.09, high, GOLD), (0.10, 0.16, HOT)):
        for s in SIDES:
            m.face([up(a + u * s, y0), up(b + u * s, y0), up(b + u * s, y1), up(a + u * s, y1)], tone)
        m.face([up(a - u, y1), up(b - u, y1), up(b + u, y1), up(a + u, y1)], tone)
    m.face([up(a, 0.16), up(b, 0.16), up(b, 0.55), up(a, 0.55)], mix(TEAL, SHINE_GLASS, 0.6))
    for k in range(n + 1):
        p = a.lerp(b, k / n)
        m.block((p.x, high / 2, p.z), (0.13, high, 0.13), GOLD)


def garage():
    """Tiefgarage. Ursprung am Boden mitten in der Vorderkante, hinein geht es nach +z. Rampe x 2.6 bis 8.5, z 0 bis 13 auf -3.2,
    offen bis zum Himmel. Unten Fahrgasse z 13 bis 20, davor drei Plaetze (x -6.8, -3.5, -.2, z 8.6) unter dem Oberlicht.
    Das Dach auf y = 0 ist befahrbar, Gelaender stehen um Rampe und Oberlicht."""
    m = Plain("erGarage", 0.015)
    x0, x1, end, low = GARAGE_X0, GARAGE_X1, GARAGE_DEEP, GARAGE_FLOOR
    a0, a1, b0, b1 = LIGHT
    warm, cool, belt = mix(AMBER, ROSE, 0.30), mix(CONCRETE, PLUM, 0.25), mix(PETROL, INK, 0.1)
    # Rampe mit Rillen, Randstreifen und Pfeilen
    n = 18
    for k in range(n):
        z, w = RAMP_LONG * k / n, RAMP_LONG * (k + 1) / n
        y, v = ramp_high(z), ramp_high(w)
        tone = mix(CONCRETE, ASPHALT, 0.45 if k % 2 else 0.60)
        cuts = [(RAMP_X0, RAMP_X0 + .30, LANE), (RAMP_X0 + .30, 5.47, tone), (5.47, 5.63, PAINT if k % 2 else tone), (5.63, RAMP_X1 - .30, tone), (RAMP_X1 - .30, RAMP_X1, LANE)]
        for p, q, c in cuts:
            m.face([(p, y, z), (q, y, z), (q, v, w), (p, v, w)], c)
        for x, out in ((RAMP_X0, 0), (RAMP_X1, 1)):  # Seitenwaende mit Lichtband auf Augenhoehe
            high = min(0.0, max(y, v) + 1.05)
            m.face([(x, y, z), (x, v, w), (x, min(0, v + 1.0), w), (x, min(0, y + 1.0), z)], [CONCRETE2, CONCRETE2, cool, cool])
            if y + 1.0 < 0 or v + 1.0 < 0:
                m.face([(x, min(0, y + 1.0), z), (x, min(0, v + 1.0), w), (x, min(0, v + 1.18), w), (x, min(0, y + 1.18), z)], GLOW)
                m.face([(x, min(0, y + 1.18), z), (x, min(0, v + 1.18), w), (x, 0, w), (x, 0, z)], mix(CONCRETE, MARBLE, 0.4))
    for z in (2.6, 5.8, 9.0):  # Pfeile hinunter (rechts) und hinauf (links)
        for c, way in ((4.05, 1), (7.05, -1)):
            pts = [(-0.10, -0.75), (0.10, -0.75), (0.10, 0.10), (0.42, 0.10), (0, 0.80), (-0.42, 0.10), (-0.10, 0.10)]
            m.face([(c + p, ramp_high(z + q * way) + 0.022, z + q * way) for p, q in pts], PAINT)
    # Halle
    tiled(m, x0, x1, low, RAMP_LONG, end, mix(ASPHALT, WINE, 0.15), mix(ASPHALT, PLUM, 0.35))
    tiled(m, x0, RAMP_X0, low, 4.4, RAMP_LONG, mix(CONCRETE, PLUM, 0.35), mix(CONCRETE, PLUM, 0.45))
    for s, (p, q) in enumerate((((x0, 4.4), (RAMP_X0, 4.4)), ((x0, end), (x1, end)), ((x0, 4.4), (x0, end)), ((x1, RAMP_LONG), (x1, end)), ((RAMP_X0 - .18, 4.4), (RAMP_X0 - .18, RAMP_LONG)))):
        wall(m, p, q, low, low + 0.5, belt, belt)
        wall(m, p, q, low + 0.5, low + 0.62, GOLD, GOLD)
        wall(m, p, q, low + 0.62, 0, warm, mix(warm, MARBLE, 0.4))
    m.face([(RAMP_X1, low, RAMP_LONG), (x1, low, RAMP_LONG), (x1, 0, RAMP_LONG), (RAMP_X1, 0, RAMP_LONG)], cool)
    # Getrennte Wandinnenseiten mit geschlossenem Kopf an der Fahrgasse.
    wall(m,(RAMP_X0-.18,RAMP_LONG),(RAMP_X0,RAMP_LONG),low,0,cool,cool)
    # Drei Plaetze mit leuchtender Markierung, Raedersymbol an der Rueckwand
    for k, x in enumerate((-6.8, -3.5, -0.2)):
        for s in SIDES:
            m.face([(x + s * 1.50 - .05, low + .012, 5.6), (x + s * 1.50 + .05, low + .012, 5.6), (x + s * 1.50 + .05, low + .012, 11.6), (x + s * 1.50 - .05, low + .012, 11.6)], GLOW)
        m.face([(x - 1.5, low + .014, 5.5), (x + 1.5, low + .014, 5.5), (x + 1.5, low + .014, 5.62), (x - 1.5, low + .014, 5.62)], GLOW)
        m.block((x, low + .09, 5.35), (2.2, .18, .26), GOLD)
        tone = (PINK, TEAL, MUSTARD)[k]
        m.lathe((x, low + 1.75, 4.42), (0, 0, 1), [(0, .62, COAL), (.10, .60, RUBBER), (.12, .44, CHROME), (.08, .38, tone), (.10, 0, tone)], 18)
    # Pfeiler an der Fahrgasse
    for x in (-8.45, -5.15, -1.85, 1.75):
        m.block((x, (low - .45) / 2, 12.75), (.36, -low - .45, .36), mix(CONCRETE, MARBLE, 0.5))
        m.block((x, low + .55, 12.75), (.40, .30, .40), HOT)
    # Decke mit Lichtleisten, Unterseite -.45
    under = mix(CONCRETE, PLUM, 0.30)
    for p, q, r, s in ((x0, a0, 4.4, end), (a1, RAMP_X0, 4.4, end), (a0, a1, b1, end), (a0, a1, 4.4, b0), (RAMP_X0, x1, RAMP_LONG, end)):
        m.face([(p, -.45, r), (q, -.45, r), (q, -.45, s), (p, -.45, s)], under)
    for x in (-6.8, -3.5, -.2, 4.0, 7.0):
        m.block((x, -.50, 16.4), (.30, .08, 4.6), HOT, floor=True)
    # Kanten der Oeffnungen: Decke 45 cm dick mit Neonband
    for p, q in (((a0, b0), (a1, b0)), ((a0, b1), (a1, b1)), ((a0, b0), (a0, b1)), ((a1, b0), (a1, b1)), ((RAMP_X0, RAMP_LONG), (RAMP_X1, RAMP_LONG))):
        wall(m, p, q, -.45, -.30, GOLD, GOLD)
        wall(m, p, q, -.30, -.16, PINK, PINK)
        wall(m, p, q, -.16, 0, MARBLE, MARBLE)
    # Dach: Platten auf Strassenhoehe
    for p, q, r, s in ((x0, RAMP_X0, 0, b0), (x0, a0, b0, b1), (a1, RAMP_X0, b0, b1), (x0, RAMP_X0, b1, end), (RAMP_X0, x1, RAMP_LONG, end), (RAMP_X1, x1, 0, RAMP_LONG)):
        tiled(m, p, q, 0, r, s, mix(PLAZA, MARBLE, 0.45), mix(PLAZA, ROSE, 0.20), 2.4)
    rail(m, (RAMP_X0 - .10, .35), (RAMP_X0 - .10, RAMP_LONG + .10))
    rail(m, (RAMP_X0 - .10, RAMP_LONG + .10), (x1 - .06, RAMP_LONG + .10))
    rail(m, (x1 - .06, RAMP_LONG + .10), (x1 - .06, .35))
    for p, q in (((a0 - .1, b0 - .1), (a1 + .1, b0 - .1)), ((a1 + .1, b0 - .1), (a1 + .1, b1 + .1)), ((a1 + .1, b1 + .1), (a0 - .1, b1 + .1)), ((a0 - .1, b1 + .1), (a0 - .1, b0 - .1))):
        rail(m, p, q)
    # Einfahrtstor: Pylone, Balken, Rad mit P. Durchfahrt 5.2 breit, 2.75 hoch
    for x in (RAMP_X0 - .10, RAMP_X1 + .06):
        m.block((x, 1.55, .20), (.36, 3.1, .42), MARBLE, GOLD)
        m.block((x, 1.55, -.02), (.16, 2.6, .04), HOT)
        m.turned((x, 3.10, .20), [(0, .20, GOLD), (.10, .24, GOLD), (.16, .20, HOT), (.40, 0, HOT)], 10)
    mid = (RAMP_X0 + RAMP_X1) / 2
    m.block((mid, 2.95, .20), (RAMP_X1 - RAMP_X0 + .3, .38, .30), WINE, GOLD, floor=True)
    m.block((mid, 2.74, .20), (RAMP_X1 - RAMP_X0 - .2, .05, .16), HOT, floor=True)
    m.lathe((mid, 4.02, .05), (0, 0, 1), [(0, 0, COAL), (0, .92, COAL), (.05, .98, RUBBER), (.27, .98, RUBBER), (.32, .92, COAL), (.32, 0, COAL)], 26)
    for z, s in ((.045, -1), (.375, 1)):
        disc(m, (mid, 4.02), .74, z, SIGNBLUE, 22) if s > 0 else m.face([(mid + .74 * C3(TAU * k / 22), 4.02 + .74 * S3(TAU * k / 22), z) for k in range(22)], SIGNBLUE)
        t = z + s * .015
        for u0, u1, v0, v1 in ((-.26, -.06, -.46, .46), (-.06, .22, .28, .46), (-.06, .22, -.08, .10), (.14, .32, -.02, .40)):
            u0, u1 = (u0, u1) if s < 0 else (-u1, -u0)
            m.face([(mid + u0 * (1 if s < 0 else 1), 4.02 + v0, t), (mid + u1, 4.02 + v0, t), (mid + u1, 4.02 + v1, t), (mid + u0, 4.02 + v1, t)], WHITE)


def read_models(path):
    data, at, found = open(path, "rb").read(), 4, {}
    for _ in range(struct.unpack_from("<i", data)[0]):
        name = data[at : at + 16].split(b"\0")[0].decode().strip()
        n, t = struct.unpack_from("<ii", data, at + 16)
        found[name] = ([struct.unpack_from("<3f4B", data, at + 24 + 16 * i) for i in range(n)], struct.unpack_from("<%di" % t, data, at + 24 + 16 * n))
        at += 24 + 16 * n + 4 * t
    return found


def city_land():
    """Boden unter der Stadt mit Loch fuer die Garage. Ersetzt die drei motorLand aus DrawCity, Ursprung im Stadttor, y -.7 steckt
    schon drin."""
    points, faces = read_models(os.path.join(HOME, "..", "Unity", "Assets", "Resources", "VoyageModels.bytes"))["motorLand"]
    m = Plain("erCityLand", 0.0)
    x0, x1, z0, z1 = GARAGE_HOLE
    for shift in (25, 175):
        for k in range(0, len(faces), 3):
            tri = [points[i] for i in faces[k : k + 3]]
            poly = [[p[0], p[1] - .7, p[2] + shift, *(c / 255 for c in p[3:6])] for p in tri]
            xs, zs = [p[0] for p in poly], [p[2] for p in poly]
            parts = [poly]
            if max(xs) > x0 and min(xs) < x1 and max(zs) > z0 and min(zs) < z1:
                parts, rest = [], poly
                for axis, limit, keep_low in ((0, x0, True), (0, x1, False), (2, z0, True), (2, z1, False)):
                    low, high = [], []
                    for a, b in zip(rest, rest[1:] + rest[:1]):
                        p, q = a[axis] - limit, b[axis] - limit
                        if p <= 0:
                            low.append(a)
                        if p >= 0:
                            high.append(a)
                        if p * q < 0:
                            t = p / (p - q)
                            cut = [u + (v - u) * t for u, v in zip(a, b)]
                            low.append(cut)
                            high.append(cut)
                    out, rest = (low, high) if keep_low else (high, low)
                    if len(out) > 2:
                        parts.append(out)
                    if len(rest) < 3:
                        break
            for part in parts:
                m.faces.append(([Vector(p[:3]) for p in part], [tuple(p[3:6]) for p in part]))


# ================================================================ 13 Fahrzeugaufzug

LIFT_LOW, LIFT_STEP = 0.32, 3.3  # Oberkante der Plattform unten, Etagenhoehe wie FLOOR in build_highway.py


def vehicle_lift():
    """Baukasten, Einfahrt bei +z, Ausfahrt oben bei -z. Alle Teile haben dieselbe Hochachse.
    erLiftFoot  Grundplatte mit Grube und Auffahrt, Ursprung am Boden
    erLiftSeg   ein Stockwerk Schacht, 3.3 hoch, stapelbar
    erLiftHead  Kopf mit Seilrad, Ursprung an der Unterkante
    erLiftPlate Plattform 3.1 x 5.6, Ursprung Mitte der Oberkante, unten auf y = LIFT_LOW"""
    foot = Plain("erLiftFoot", 0.015)
    foot.face([(x, .05, z) for x, z in rect(0, 0, 1.62, 2.86)], COAL)
    for s in SIDES:
        foot.block((s * 1.79, .15, 0), (.34, .30, 6.2), MARBLE, GOLD)
        foot.block((0, .15, s * 2.98), (3.24, .30, .24), MARBLE, GOLD)
        wall(foot, (s * 1.62, -2.86), (s * 1.62, 2.86), .05, .30, COAL, HOT)
        wall(foot, (-1.62, s * 2.86), (1.62, s * 2.86), .05, .30, COAL, HOT)
    foot.face([(-1.6, .01, 4.45), (1.6, .01, 4.45), (1.6, .30, 3.10), (-1.6, .30, 3.10)], mix(ASPHALT, WINE, .2))
    for s in SIDES:
        foot.face([(s * 1.6, 0, 4.45), (s * 1.6, .30, 3.10), (s * 1.6, 0, 3.10)], GOLD)
        for k in range(2):
            z = 3.35 + .45 * k
            y = lambda q: .30 - .29 * (q - 3.10) / 1.35 + .012
            foot.face([(0, y(z), z), (0, y(z + .16), z + .16), (s * .8, y(z + .40), z + .40), (s * .8, y(z + .24), z + .24)], LANE)
    seg = Plain("erLiftSeg", 0.015)
    for sx in SIDES:
        for sz in SIDES:
            seg.block((sx * 1.79, LIFT_STEP / 2, sz * 2.95), (.20, LIFT_STEP, .20), MARBLE, floor=True)
            x = sx * 1.79 - sx * .105
            seg.face([(x, .15, sz * 2.95 - .04), (x, .15, sz * 2.95 + .04), (x, 3.15, sz * 2.95 + .04), (x, 3.15, sz * 2.95 - .04)], HOT)
        x = sx * 1.79
        seg.block((x, 3.20, 0), (.16, .16, 5.7), GOLD, floor=True)
        for a, b in ((-2.8, 2.8), (2.8, -2.8)):
            seg.tube([(x, .10, a), (x, 3.10, b)], .032, CHROME, 5)
        seg.lathe((x, 1.6, 0), (sx, 0, 0), [(-.05, .46, GOLD), (.05, .46, GOLD), (.05, .33, GLOW), (-.05, .33, GLOW), (-.05, .46, GOLD)], 16)
        seg.block((sx * 1.64, LIFT_STEP / 2, 0), (.07, LIFT_STEP, .16), STEEL, floor=True)
    for sz in SIDES:
        seg.block((0, 3.22, sz * 2.95), (3.4, .12, .14), GOLD, floor=True)
    head = Plain("erLiftHead", 0.015)
    head.block((0, .09, 0), (3.9, .18, 6.2), GOLD, GOLD, floor=True)
    head.block((0, .24, 0), (3.5, .14, 5.8), HOT)
    head.block((0, .38, 0), (3.7, .14, 6.0), WINE, mix(WINE, MARBLE, .3))
    head.lathe((0, .95, 0), (1, 0, 0), [(-.24, 0, GOLD), (-.24, .62, GOLD), (-.10, .62, COAL), (0, .52, COAL), (.10, .62, COAL), (.24, .62, GOLD), (.24, 0, GOLD)], 22)
    for s in SIDES:
        head.block((s * .36, .70, 0), (.12, .60, .50), MARBLE, GOLD)
        for sz in SIDES:
            head.turned((s * 1.6, .45, sz * 2.7), [(0, .10, GOLD), (.08, .16, HOT), (.24, .13, HOT), (.32, 0, HOT)], 9)
    plate = Plain("erLiftPlate", 0.015)
    xs = [-1.55, -1.45, -1.05, 1.05, 1.45, 1.55]
    for i, (a, b) in enumerate(zip(xs, xs[1:])):
        plate.face([(a, 0, -2.8), (b, 0, -2.8), (b, 0, 2.8), (a, 0, 2.8)], (GOLD, mix(WINE, INK, .1), CARPET, mix(WINE, INK, .1), GOLD)[i])
    edge = rect(0, 0, 1.55, 2.8)
    plate.prism(edge, edge, -.10, 0, HOT, HOT)
    plate.prism(rect(0, 0, 1.40, 2.6), edge, -.22, -.10, DEEPGOLD, GOLD)
    plate.face([(x, -.22, z) for x, z in rect(0, 0, 1.40, 2.6)], DEEPGOLD)
    for s in SIDES:
        plate.block((s * 1.50, .10, 0), (.08, .20, 5.4), CHROME)
        plate.face([(-1.4, .008, s * 2.70 - .06), (1.4, .008, s * 2.70 - .06), (1.4, .008, s * 2.70 + .06), (-1.4, .008, s * 2.70 + .06)], GLOW)


# ================================================================ 13 Villa

UPPER = 3.55  # Hoehe des Salons, gleich der ersten Etage der Appartement-Tuerme
VILLA_LIFT_Z = 3.2  # Hochachse des Aufzugs im Raum der Villa


def grand_villa():
    """Villa mit Aufzugoeffnung. Schauseite +z, x -7.2 bis 7.2, z -6.6 bis 6.3, 8 m hoch. In der Mitte ist x -1.95 bis 1.95,
    z .1 bis 6.3 auf ganzer Hoehe frei fuer erLift*, Hochachse bei (0, VILLA_LIFT_Z). Dahinter liegt auf UPPER der offene Salon
    (z -6.2 bis .1), rechts davon die Terrasse (x 2 bis 7): zwei Plaetze bei (0, -3.1) und (4.7, -2.6)."""
    m = Plain("erVilla", 0.018)
    wall_, dark, trim = mix(LILAC, MARBLE, .62), mix(PLUM, INK, .25), GOLD
    glow = mix(AMBER, HONEY, .20)
    # Sockel, mit Aussparung fuer den Aufzug
    for x, z, w, d in ((-4.65, -.15, 5.4, 12.9), (4.65, -.15, 5.4, 12.9), (0, -3.25, 3.9, 6.7)):
        m.block((x, .09, z), (w, .18, d), MARBLE, mix(MARBLE, ROSE, .25))
    # Linker Fluegel, zwei Geschosse, vorne gerundet
    n = 6
    def wing(inset, front=5.2):
        x0, x1, back = -7.0 + inset, -2.05 - inset * .0, -6.4 + inset
        return [(x1, back), (x1, front - inset)] + [(x0 + 1.6 - 1.6 * S3(PI / 2 * k / n), front - inset - 1.6 + 1.6 * C3(PI / 2 * k / n)) for k in range(n + 1)] + [(x0, back)]
    base = wing(0)
    m.prism(base, base, .18, 3.20, mix(wall_, dark, .30), wall_)
    m.prism(grow(base, .10), grow(base, .10), 3.20, 3.55, trim, trim, MARBLE)
    m.prism(base, base, 3.55, 6.70, mix(wall_, ROSE, .20), mix(wall_, MARBLE, .5))
    lid = grow(base, .38)
    m.prism(lid, lid, 6.70, 7.00, trim, trim, mix(LILAC, INK, .25))
    m.face([(x, 6.70, z) for x, z in lid], glow)
    m.prism(grow(base, .41), grow(base, .41), 6.79, 6.90, PINK, PINK)
    for y0, y1 in ((.70, 2.80), (4.10, 6.20)):  # Fensterbaender vorne, Rundung und linke Seite
        for a, b in ((-5.15, -3.95), (-3.75, -2.40)):
            m.face([(a, y0, 5.24), (b, y0, 5.24), (b, y1, 5.24), (a, y1, 5.24)], [glow, glow, HOT, HOT])
            m.block(((a + b) / 2, y0 - .06, 5.28), (b - a + .16, .10, .14), trim)
        for z in (-4.9, -2.7, -.5, 1.7):
            m.face([(-7.04, y0, z - .85), (-7.04, y0, z + .85), (-7.04, y1, z + .85), (-7.04, y1, z - .85)], [glow, glow, HOT, HOT])
            m.block((-7.08, y0 - .06, z), (.14, .10, 1.86), trim)
    def grid(x, z, s, wide, y0, y1):
        """Goldsprossen vor einem Fenster: s = 0 vorne, sonst Seite (-1, 1)."""
        e = .03
        for u0, u1, h0, h1 in ((-.035, .035, y0, y1), (-wide, wide, y0 + (y1 - y0) * .68, y0 + (y1 - y0) * .68 + .06), (-wide - .06, -wide, y0, y1 + .06), (wide, wide + .06, y0, y1 + .06), (-wide, wide, y1, y1 + .06)):
            m.face([(x + s * e, h, z + u) if s else (x + u, h, z + e) for u, h in ((u0, h0), (u1, h0), (u1, h1), (u0, h1))], trim)
    for y0, y1 in ((.70, 2.80), (4.10, 6.20)):
        grid(-4.55, 5.24, 0, .60, y0, y1)
        grid(-3.075, 5.24, 0, .675, y0, y1)
        for z in (-4.9, -2.7, -.5, 1.7):
            grid(-7.04, z, -1, .85, y0, y1)
    grid(3.075, 5.24, 0, .675, .70, 2.80)
    grid(4.55, 5.24, 0, .60, .70, 2.80)
    for z in (-4.9, -2.7, -.5, 1.7):
        grid(7.04, z, 1, .85, .70, 2.80)
    for z in (-6.0, -3.8, -1.6, .6, 2.8):  # Wandpfeiler links, Zahnschnitt vorne
        m.block((-7.05, 1.70, z), (.14, 3.0, .22), MARBLE)
        m.block((-7.05, 5.12, z), (.14, 3.1, .22), MARBLE)
        m.block((7.05, 1.70, z), (.14, 3.0, .22), MARBLE)
    for k in range(6):
        m.block((-5.2 + .58 * k, 6.62, 5.28), (.24, .16, .16), trim, floor=True)
        m.block((5.2 - .58 * k, 3.12, 5.28), (.24, .16, .16), trim, floor=True)
    # Dachkuppel mit Rad als Wahrzeichen
    dome(m, -4.6, 7.0, -1.2, 1.7, 1.25, 16)
    m.lathe((-4.6, 9.15, -1.45), (0, 0, 1), [(0, 0, trim), (0, .55, COAL), (.06, .95, RUBBER), (.44, .95, RUBBER), (.50, .62, CHROME), (.44, .55, trim), (.50, 0, trim)], 22)
    # Rechter Fluegel, ein Geschoss mit Terrasse
    right = [(-x, z) for x, z in reversed(base)]
    m.prism(right, right, .18, 3.20, mix(wall_, dark, .30), wall_)
    m.prism(grow(right, .10), grow(right, .10), 3.20, UPPER, trim, trim, mix(MARBLE, ROSE, .20))
    for a, b in ((2.40, 3.75), (3.95, 5.15)):
        m.face([(a, .70, 5.24), (b, .70, 5.24), (b, 2.80, 5.24), (a, 2.80, 5.24)], [glow, glow, HOT, HOT])
        m.block(((a + b) / 2, .64, 5.28), (b - a + .16, .10, .14), trim)
    for z in (-4.9, -2.7, -.5, 1.7):
        m.face([(7.04, .70, z - .85), (7.04, .70, z + .85), (7.04, 2.80, z + .85), (7.04, 2.80, z - .85)], [glow, glow, HOT, HOT])
    # Salon hinter dem Aufzug: Untergeschoss, Boden, Rueckwand mit Bild, Dach
    m.block((0, 1.68, -3.25), (4.1, 3.00, 6.3), mix(wall_, dark, .45), floor=True)
    m.face([(-1.6, .5, -.085), (1.6, .5, -.085), (1.6, 2.7, -.085), (-1.6, 2.7, -.085)], [mix(WINE, INK, .3), mix(WINE, INK, .3), WINE, WINE])
    tiled(m, -2.05, 2.05, UPPER, -6.4, .08, CARPET, mix(CARPET, WINE, .5), 1.0)
    m.face([(-2.05, UPPER - .37, .08), (2.05, UPPER - .37, .08), (2.05, UPPER, .08), (-2.05, UPPER, .08)], HOT)
    m.block((2.4, 5.12, -6.32), (9.3, 3.14, .20), mix(glow, ROSE, .25), floor=True)
    m.face([(-1.5, 4.25, -6.20), (1.5, 4.25, -6.20), (1.5, 6.10, -6.20), (-1.5, 6.10, -6.20)], GOLD)
    m.face([(-1.36, 4.38, -6.17), (1.36, 4.38, -6.17), (1.36, 5.97, -6.17), (-1.36, 5.97, -6.17)], [NIGHTBLUE, NIGHTBLUE, PINK, PINK])
    icon_car(m, (0, 4.72), .95, -6.15, GOLD, SHINE_GLASS)
    roof = [(-2.05, -6.6), (7.2, -6.6), (7.2, -.3), (2.35, -.3), (2.35, .05), (-2.05, .05)]
    m.prism(roof, roof, 6.70, 7.00, trim, trim, mix(LILAC, INK, .25))
    m.face([(x, 6.70, z) for x, z in roof], glow)
    m.prism([(x, z + (.04 if z > -1 else -.04)) for x, z in roof], [(x, z + (.04 if z > -1 else -.04)) for x, z in roof], 6.80, 6.90, PINK, PINK)
    m.block((6.75, 5.12, -.65), (.24, 3.14, .24), MARBLE)
    m.block((2.30, 5.12, -.15), (.24, 3.14, .24), MARBLE)
    for x in (0, 4.7):
        m.turned((x, 6.35, -3.2), [(0, 0, HOT), (.05, .34, HOT), (.16, .40, trim), (.35, .06, trim)], 12)
    # Bar mit Oelkannen am Rand des Salons, Oelbecken und Sonnenschirm auf der Terrasse
    m.block((6.35, UPPER + .45, -4.2), (.60, .90, 2.6), WINE, MARBLE)
    for k, tone in enumerate((TEAL, MUSTARD, PINK, CHROME)):
        m.turned((6.35, UPPER + .90, -5.2 + .65 * k), [(0, .10, tone), (.22, .10, tone), (.30, .035, trim), (.40, .03, trim), (.41, 0, trim)], 8)
    pool = oval(4.8, 2.5, 1.55, 1.75, 18)
    m.prism(grow(pool, .20), grow(pool, .20), UPPER, UPPER + .30, trim, trim, MARBLE)
    m.face([(x, UPPER + .305, z) for x, z in pool], [FUEL if k % 3 else FUELLIGHT for k in range(18)])
    m.turned((6.30, UPPER, .45), [(0, .22, COAL), (.08, .20, trim), (.10, .05, trim), (2.3, .05, trim)], 7)
    m.turned((6.30, UPPER + 2.05, .45), [(0, 1.15, lambda k: (PINK, MARBLE)[k % 2]), (.50, 0, lambda k: PINK)], 12)
    # Gelaender der Terrasse
    def balustrade(a, b):
        a, b = Vector((a[0], UPPER, a[1])), Vector((b[0], UPPER, b[1]))
        parts = max(1, round((b - a).length / 1.2))
        for y in (.45, .92):
            m.tube([a + Vector((0, y, 0)), b + Vector((0, y, 0))], .045, GOLD if y > .5 else HOT, 5)
        for k in range(parts + 1):
            p = a.lerp(b, k / parts)
            m.block((p.x, UPPER + .46, p.z), (.09, .92, .09), GOLD)
    balustrade((2.15, .25), (2.15, 5.1))
    balustrade((2.15, 5.1), (5.4, 5.1))
    balustrade((5.4, 5.1), (6.9, 3.6))
    balustrade((6.9, 3.6), (6.9, -6.2))
    # Portal um die Einfahrt: zwei Saeulen mit Kugellampen, davor Buchskugeln
    for s in SIDES:
        m.turned((s * 2.30, .18, 5.75), [(0, .26, trim), (.12, .26, trim), (.16, .17, MARBLE), (2.70, .15, MARBLE), (2.76, .24, trim), (2.92, .24, trim), (2.96, .10, trim), (3.02, .26, HOT), (3.40, .26, HOT), (3.60, 0, HOT)], 12)
        for x in (3.6, 6.2):
            m.turned((s * x, 0, 6.45), [(0, .26, WINE), (.36, .34, WINE), (.40, .37, trim), (.46, .37, trim), (.43, .08, LEATHER), (.60, .08, LEATHER)], 12)
            city_bush(m, (s * x, .96, 6.45), .46, 12, 8, int(9 * x + s))
            city_bush(m, (s * x, 1.55, 6.45), .28, 10, 6, int(5 * x + s))


# ================================================================ 13 Trinkplatz und Pflege

CUP_AT, TAP_JOINT = (0.0, 0.10, 0.30), (0.0, 1.265, 0.15)


def drink_bar():
    """Trinkplatz am Benzincafe. Ursprung am Boden, der Wagen steht auf der Seite +z mit der Front nach -z.
    erFuelBar: Podest und Zapfsaeule, Hahn endet bei (0, .86, .30). erTapLever: Hebel, Ursprung im Gelenk TAP_JOINT, dreht um x.
    erFuelCup: Becher, Ursprung Mitte unten, .46 hoch, steht auf CUP_AT. erFuelFill: Benzin im Becher, 1 hoch, in y auf den
    Fuellstand (hoechstens .40) skalieren. erStraw: Strohhalm, Ursprung unten im Becher, Mundstueck bei (0, .37, .62)."""
    m = Plain("erFuelBar", 0.018)
    top = oval(0, .10, .78, .56, 20)
    m.prism(grow(top, .06), grow(top, .06), 0, .05, GOLD, GOLD, GOLD)
    m.prism(top, top, .05, .10, MARBLE, MARBLE, mix(MARBLE, ROSE, .35))
    m.turned((CUP_AT[0], .10, CUP_AT[2]), [(0, .20, GOLD), (.004, .20, GOLD), (.004, .16, WINE), (.004, 0, WINE)], 18)
    m.turned((0, .10, -.12), [(0, .27, COAL), (.06, .25, TEAL), (.78, .20, TEAL), (.82, .24, GOLD), (.92, .24, GOLD), (.96, .19, PEARL), (1.24, .17, PEARL), (1.30, .22, GOLD), (1.38, .19, GOLD), (1.44, 0, GOLD)], 16)
    m.lathe((0, .52, .095), (0, .06, 1), [(0, .15, GOLD), (.04, .15, GOLD), (.05, .12, HOT), (.055, 0, HOT)], 16)
    drop = [(0, .10), (.055, .0), (.045, -.05), (0, -.075), (-.045, -.05), (-.055, .0)]
    m.face([(x, .52 + y, .155) for x, y in drop], CARPET)
    # Zapfhahn im Bogen nach vorne
    m.lathe((0, 1.18, .02), (0, 0, 1), [(0, .085, GOLD), (.07, .085, GOLD), (.08, .05, GOLD)], 14)
    m.tube([(0, 1.18, .06), (0, 1.20, .18), (0, 1.15, .28), (0, 1.02, .30), (0, .92, .30)], .042, CHROME, 10)
    m.lathe((0, .95, .30), (0, -1, 0), [(0, .043, GOLD), (.02, .060, GOLD), (.06, .056, GOLD), (.09, .036, CHROME), (.07, .026, FUEL), (.05, 0, FUEL)], 14)
    for s in SIDES:  # Gabel fuer den Hebel
        m.block((s * .050, 1.24, .15), (.022, .10, .07), GOLD)
    lever = Plain("erTapLever", 0.015)
    lever.lathe((-.072, 0, 0), (1, 0, 0), [(0, 0, CHROME), (0, .020, CHROME), (.144, .020, CHROME), (.144, 0, CHROME)], 10)
    lever.tube([(0, 0, 0), (0, .10, .012), (0, .20, .0)], [.016, .014, .013], CHROME, 8)
    lever.turned((0, .18, 0), [(0, .016, CARPET), (.03, .040, CARPET), (.12, .046, CARPET), (.17, .030, CARPET), (.185, 0, CARPET)], 12)
    cup = Plain("erFuelCup", 0.015)
    r = lambda y: .118 + .10 * y
    cup.turned((0, 0, 0), [(0, 0, PEARL), (0, .118, PEARL), (.06, r(.06), PEARL), (.06, r(.06) - .012, PEARL), (.012, .10, PEARL), (.012, 0, PEARL)], 20)
    n = 20
    for k in range(n):  # senkrechte Streben, dazwischen sieht man den Fuellstand
        if k % 2:
            continue
        a, b = TAU * k / n, TAU * (k + 1) / n
        at = lambda q, y, d: ((r(y) - d) * C3(q), y, (r(y) - d) * S3(q))
        for d in (0, .010):
            cup.face([at(a, .055, d), at(b, .055, d), at(b, .40, d), at(a, .40, d)], PINK if k % 4 else PEARL)
        for q in (a, b):
            cup.face([at(q, .055, 0), at(q, .055, .010), at(q, .40, .010), at(q, .40, 0)], PEARL)
    cup.turned((0, 0, 0), [(.39, r(.39) - .012, PEARL), (.39, r(.39) + .002, GOLD), (.44, r(.44) + .010, GOLD), (.46, r(.46) + .004, GOLD), (.46, r(.46) - .010, GOLD), (.41, r(.41) - .012, PEARL)], 24)
    fill = Plain("erFuelFill", 0.0)
    fill.turned((0, .02, 0), [(0, .098, FUEL), (.98, .122, FUEL), (.98, .06, FUELLIGHT), (.98, 0, FUELLIGHT)], 20)
    straw = Plain("erStraw", 0.0)
    line = hf.smooth([(0, .015, -.03), (0, .25, .02), (0, .50, .07), (0, .56, .11), (0, .545, .20), (0, .47, .38), (0, .37, .62)], 4)
    for k, (a, b) in enumerate(zip(line, line[1:])):  # rot-weiss gestreift
        straw.tube([a, b], .021, CARPET if k // 2 % 2 else WHITE, 9)
    straw.torus(line[-1], (0, -.35, 1), .021, .006, CARPET, 10, 5)


def care_tools():
    """Pflegegeraete fuer den Boxenstopp. erBuffer und erDryer haengen wie spaHand am Arm: Ursprung im oberen Gelenk, nach -y.
    erBuffer   Poliermaschine, Aufnahme der Scheibe bei (0, -.62, .20)
    erBuffPad  Polierscheibe, Ursprung in der Aufnahme, Arbeitsflaeche bei z = .11, dreht um z, Halbmesser .27
    erSponge   Schwamm mit Schaum, Ursprung Mitte der Rueckseite, weiche Seite nach +z, .44 x .30 x .19
    erDryer    Foehn, Duese nach +z, Austritt bei (0, -.58, .47)"""
    def joint(car, tone):
        car.lathe((0, .03, 0), (0, -1, 0), [(0, 0, GOLD), (0, .09, GOLD), (.05, .12, GOLD), (.11, .09, GOLD), (.13, .06, tone)], 14)
        car.tube([(0, -.08, 0), (0, -.30, 0)], .055, tone, 10)
        for y in (-.16, -.23):
            car.torus((0, y, 0), (0, 1, 0), .058, .012, LILAC, 12, 5)
    m = Plain("erBuffer", 0.015)
    joint(m, PEARL)
    m.ball((0, -.44, 0), (.15, .17, .16), TEAL, 14, 9)
    m.lathe((0, -.62, -.14), (0, 0, 1), [(0, 0, GOLD), (.0, .09, GOLD), (.04, .13, TEAL), (.22, .13, TEAL), (.25, .10, GOLD), (.30, .07, CHROME), (.34, .05, CHROME), (.34, 0, CHROME)], 16)
    m.block((0, -.55, 0), (.18, .16, .18), TEAL)
    for s in SIDES:  # Buegelgriffe
        m.tube([(s * .11, -.50, -.02), (s * .28, -.50, -.05), (s * .30, -.62, -.05), (s * .11, -.66, -.02)], .025, COAL, 7)
    m.lathe((.0, -.42, .150), (0, 0, 1), [(0, .055, GOLD), (.015, .050, GOLD), (.018, .036, HOT), (.02, 0, HOT)], 12)
    pad = Plain("erBuffPad", 0.03)
    pad.lathe((0, 0, 0), (0, 0, 1), [(0, 0, GOLD), (0, .10, GOLD), (.02, .20, GOLD), (.03, .24, TEAL), (.05, .25, TEAL)], 22)
    n = 22
    for k in range(n):  # zottiger Pelz aus Keilen
        a, b, c = TAU * k / n, TAU * (k + .5) / n, TAU * (k + 1) / n
        at = lambda q, r, z: (r * C3(q), r * S3(q), z)
        tone = PEARL if k % 2 else mix(PEARL, MUSTARD, .30)
        pad.face([at(a, .25, .045), at(b, .285, .050), at(b, .27, .095), at(a, .235, .10)], tone)
        pad.face([at(b, .285, .050), at(c, .25, .045), at(c, .235, .10), at(b, .27, .095)], tone)
        pad.face([at(a, .235, .10), at(b, .27, .095), at(c, .235, .10), at(b, .10, .110)], tone)
        pad.face([at(b, .10, .110), at(c + .0, .235, .10), at(b + TAU / n, .10, .110)], tone)
        pad.face([at(b, .10, .110), at(b + TAU / n, .10, .110), (0, 0, .112)], BLUSH)
    sponge = wood(W("erSponge", 12))
    sponge.rbox((0, 0, .018), (.40, .26, .036), .014, (44, 122, 128), 4)
    sponge.rbox((0, 0, .100), (.44, .30, .140), .045, (255, 206, 92), 6)
    rng = random.Random(12)
    for k in range(30):  # Poren
        x, y = rng.uniform(-.17, .17), rng.uniform(-.10, .10)
        sponge.ell((x, y, .1705), (rng.uniform(.008, .017), rng.uniform(.007, .014), .003), (222, 158, 52), 9, 5)
    for k in range(14):
        x, y, r = rng.uniform(-.20, .20), rng.uniform(-.13, .13), rng.uniform(.018, .040)
        sponge.ell((x, y, .172), (r, r, r * .7), ((250, 252, 255), (214, 240, 250))[k % 2], 12, 7)
    m = Plain("erDryer", 0.015)
    joint(m, PEARL)
    m.lathe((0, -.58, -.24), (0, 0, 1), [(0, 0, COAL), (0, .10, COAL), (.02, .16, GOLD), (.06, .20, PINK), (.22, .22, PINK), (.38, .185, PINK), (.44, .15, GOLD), (.48, .15, GOLD), (.50, .125, CHROME), (.70, .145, CHROME), (.71, .125, COAL), (.55, .09, FUEL), (.52, 0, HOT)], 22)
    m.block((0, -.36, 0), (.12, .14, .14), PINK)
    for k in range(5):  # Lueftungsgitter hinten
        m.block((0, -.66 + .04 * k, -.243), (.15, .012, .012), GOLD)
    for s in SIDES:
        m.lathe((s * .205, -.58, -.10), (s, 0, 0), [(0, .09, GOLD), (.025, .08, GOLD), (.03, .055, HOT), (.032, 0, HOT)], 14)


# ================================================================ 14 Lid der Luxusfahrzeuge

def lux_lid():
    """Halb gesenktes Oberlid, Ersatz fuer carLid in DrawLiveCar: Ursprung Augmitte, Drehung um x, gleiche Radien (.208 / .217).
    Bei Winkel 0 liegt die Kante auf Hoehe der Pupille, +70 ist geschlossen. Champagnerfarben mit Lidstrich, Wimpern und Braue."""
    lid = Car("erLuxLid")
    lid.grain = 0.035
    tone, dark, gold = rgb(222, 196, 164), rgb(52, 40, 58), rgb(236, 178, 84)
    shell = lambda r, t, p: Vector((r * C3(t), r * S3(t) * S3(p), r * S3(t) * C3(p)))
    inner, outer, wide, deep = .208, .217, 18, 11
    for i in range(wide):
        t0, t1 = PI * i / wide, PI * (i + 1) / wide
        for j in range(deep):
            p0, p1 = math.radians(150 * j / deep), math.radians(150 * (j + 1) / deep)
            shade = mix(rgb(150, 104, 138), tone, min(1, j / 4))  # Lidschatten an der Kante
            for r in (inner, outer):
                quad = [shell(r, t0, p0), shell(r, t1, p0), shell(r, t1, p1), shell(r, t0, p1)]
                lid.raw(quad[1:] if i == 0 else quad[:3] if i == wide - 1 else quad, shade)
        for p in (0, math.radians(150)):
            lid.raw([shell(inner, t0, p), shell(inner, t1, p), shell(outer, t1, p), shell(outer, t0, p)], dark)
    lid.tube([shell(outer + .002, PI * k / 12, .03) for k in range(1, 12)], .0105, dark, 7)  # Lidstrich
    lid.tube([shell(outer + .002, PI * k / 12, .30) for k in range(2, 11)], .0045, mix(tone, dark, .45), 5)  # Lidfalte
    # Schwere, gerade Braue: innen dick, aussen auslaufend, in beide Richtungen gleich
    lid.tube([shell(outer + .010, t, .62 + .05 * S3(t)) for t in [PI * k / 12 for k in range(2, 11)]], [.012, .019, .024, .026, .026, .026, .024, .019, .012], gold, 8)
    for s in SIDES:  # aeussere Wimpern, das Spiel spiegelt nichts, deshalb an beiden Enden
        for k in range(2):
            t = PI / 2 - s * (1.02 + .20 * k)
            a = shell(outer + .002, t, .05)
            lid.spike(a, a + Vector((s * (.040 + .012 * k), -.004 + .012 * k, .020)), .0075, dark, dark, 5)


# ================================================================ 17 Reifenplanet

def chrome(v):
    """Gemalte Spiegelung: v von 0 bis 1 laeuft vom dunklen Horizont ueber Blau nach Weiss und zurueck."""
    ramp = ((0, (58, 68, 88)), (.18, (112, 128, 150)), (.34, (238, 246, 252)), (.50, (255, 255, 255)), (.62, (176, 202, 224)), (.80, (92, 110, 134)), (1, (58, 68, 88)))
    v = v - math.floor(v)
    for (a, low), (b, high) in zip(ramp, ramp[1:]):
        if v <= b:
            return hf.mx(low, high, (v - a) / (b - a))
    return ramp[-1][1]


def tyre_planet():
    """Der Autoplanet als Sportwagenreifen: Aussenradius 1 und Lage wie roadGlobe (Mitte im Ursprung, Achse z, beide Seiten
    gleich), gezeichnet mit Faktor 74. Flacher Querschnitt, V-Profil, breite polierte Chromfelgen mit fuenf Doppelspeichen."""
    tyre = wood(hf.Mo("erTyrePlanet"))
    dark, side, block_, lug, red, gold = (30, 32, 44), (52, 56, 74), (78, 84, 108), (70, 76, 98), (226, 52, 46), (244, 178, 62)
    at = lambda a, r, z: (r * S3(a), r * C3(a), z)

    def turn(rows, color, n=100):
        tyre.loft([[at(TAU * i / n, r, z) for i in range(n)] for r, z in rows], color, (0, 0))

    turn([(.900, -.340), (.945, -.285), (.956, -.15), (.958, 0), (.956, .15), (.945, .285), (.900, .340)], dark)
    pitch, step = 36, TAU / 36
    for s in SIDES:
        turn([(.900, s * .340), (.862, s * .356), (.838, s * .359)], side)
        turn([(.838, s * .359), (.835, s * .365), (.822, s * .365), (.819, s * .358)], red)
        turn([(.819, s * .358), (.795, s * .350), (.775, s * .330), (.765, s * .300)], side)
        for k in range(pitch):  # V-Profil: Mittelblock schraeg, Schulterblock greift um die Kante
            a = step * k
            half = step * .37
            rows = []
            for q, r in ((1, .948), (1, .988), (.90, 1.0)):
                ring = []
                for u, w in ((-1, 0), (1, 0), (1, 1), (-1, 1)):
                    z = .022 + .140 * (.5 + (w - .5) * q)
                    ring.append(at(a + u * half * q + 1.05 * z, r, s * z))
                rows.append(ring)
            tyre.loft(rows, block_, (0, 1))
            rows = []
            for j, (z, low, high) in enumerate(((.186, .938, .996), (.265, .932, .985), (.325, .892, .953), (.356, .866, .900))):
                w, b = half * (1 - .10 * j), a + 1.05 * min(z, .30)
                inner = z - (0 if j < 2 else .035)
                rows.append([at(b - w, low, s * inner), at(b - w * .9, high, s * z), at(b + w * .9, high, s * z), at(b + w, low, s * inner)])
            tyre.loft(rows, lug)
        # Felge: poliertes Horn, tiefes Bett. Die Spiegelung laeuft in Baendern um den Kranz
        n = 100
        def lip(j, i, p):
            return chrome(.20 * j + .16 * S3(2 * TAU * i / n + .6) + .10 * S3(5 * TAU * i / n) + .12)
        turn([(.778, s * .306), (.782, s * .336), (.768, s * .352), (.748, s * .350), (.736, s * .334), (.728, s * .300)], lip, n)
        turn([(.728, s * .300), (.716, s * .240), (.700, s * .130), (.692, s * .015)], lambda j, i, p: hf.mx(chrome(.5 + .22 * j + .20 * S3(3 * TAU * i / n)), (40, 46, 62), .16 * j), n)
        # Zehn Stege, paarweise zusammenlaufend
        for k in range(5):
            for d in SIDES:
                a0, a1 = TAU * k / 5 + d * .105, TAU * k / 5 + d * .205
                rows = []
                path = ((.10, .046, .262, a0 * 1, .10), (.24, .043, .292, a0, .09), (.44, .044, .300, (a0 + a1) / 2, .075), (.62, .052, .304, a1, .07), (.735, .074, .312, a1, .07))
                for r, w, z, a, deep in path:
                    c = Vector(at(a, r, 0))
                    u = Vector((C3(a), -S3(a), 0))
                    rows.append([tuple(c + u * w * q + Vector((0, 0, s * h))) for q, h in ((-1, z - deep), (-.96, z - .022), (-.62, z + .002), (0, z + .012), (.62, z + .002), (.96, z - .022), (1, z - deep))])
                bands = ((58, 68, 88), (120, 138, 160), (214, 230, 242), (255, 255, 255), (188, 210, 230), (96, 112, 136), (58, 68, 88))
                tyre.loft(rows, lambda j, i, p: hf.mx(bands[i], chrome(.17 * j + .1 * k + .30), .30))
        # Nabe, Schrauben, Zentralverschluss
        tyre.lathe((0, 0, s * .15), (0, 0, s), [(0, .215), (.125, .210), (.150, .190), (.156, .13), (.150, .10)], lambda j, i, p: chrome(.22 * j + .20 * S3(TAU * i / 28)), 50)
        for k in range(5):
            b = TAU * (k + .5) / 5
            tyre.lathe((.155 * S3(b), .155 * C3(b), s * .296), (0, 0, s), [(0, .024), (.022, .022), (.028, .003)], gold, 14)
        tyre.lathe((0, 0, s * .285), (0, 0, s), [(0, .100), (.040, .100), (.062, .078), (.070, .050)], lambda j, i, p: chrome(.12 + .25 * j), 40)
        tyre.lathe((0, 0, s * .345), (0, 0, s), [(0, .056), (.012, .052), (.018, .003)], red, 32)
        # Bremsscheibe hinter den Stegen
        turn([(.20, s * .055), (.52, s * .055), (.53, s * .040), (.53, 0)], lambda j, i, p: (134, 144, 158) if i % 4 else (92, 100, 116), 72)
    turn([(.52, 0), (.695, 0)], (26, 28, 40), 72)


def glint():
    """Glanzlicht-Stern in der Ebene x, y, Halbmesser 1, Ursprung Mitte, von beiden Seiten sichtbar. Vier lange, vier kurze Strahlen."""
    m = Plain("erGlint", 0.0)
    core, edge = (1.0, 1.0, 1.0), rgb(255, 238, 190)
    n = 8
    for s in SIDES:
        for k in range(n):
            long = 1.0 if k % 2 == 0 else .42
            a, b = TAU * k / n, TAU / n / 2
            for q in SIDES:
                m.face([(0, 0, s * .05), (.115 * C3(a + q * b), .115 * S3(a + q * b), 0), (long * C3(a), long * S3(a), 0)], [core, core, edge])


# ================================================================ Bau und Export

for make in (butter_plate, lambda: butter("erButter", False), lambda: butter("erButterSoft", True), butter_curl, butter_knife,
             cook_pot, pot_hatch, lambda: flint("erFlintA", -1, 21), lambda: flint("erFlintB", 1, 22), flint_dust, fire_pan, fires,
             garage, city_land, vehicle_lift, grand_villa, drink_bar, care_tools, lux_lid, tyre_planet, glint):
    make()

if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
    target = args[0] if args else os.path.join(HOME, "..", "Unity", "Assets", "Resources", "ErrandModels.bytes")
    lumen.save(target, [m.build() for m in ready + models])
