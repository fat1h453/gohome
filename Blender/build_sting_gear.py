"""Baut Stachel, Greifhaken, Seil am Rucksack und die Haltungen der Biene und schreibt Unity/Assets/Resources/StingModels.bytes.

blender --background --factory-startup --python-exit-code 3 --python Blender/build_sting_gear.py

Masse in Spielkoordinaten (x rechts, y oben, z vorne, Meter).

beeHurt, beeFlee  Koerper der Biene beim Treffer und auf der Flucht, tauscht "bee" aus. Formen: bee_body in build_creatures.py
beeBellyBare      Hinterleib ohne Stachel mit Pflaster, tauscht "beeBelly" aus
stingDrop         frisch abgerissener Stachel, Ursprung im Schwerpunkt (zum Taumeln), Spitze bei y = -STING_TIP
grappleHook       Stachelhaken mit festgezogenem Knoten. Ursprung oben im Knoten, dort endet das Seil. Haken nach +x
grappleDone       fertiges Stueck: grappleHook und aufgeschossenes Seil, Ursprung Mitte. Besteht genau aus den drei Teilen
fuseHook, fuseCoil, fuseKnot0..7   Teile von grappleDone im selben Koordinatensystem. fuseKnot7 ist der fertige Knoten.
                  Alle acht haben gleich viele Punkte in gleicher Folge und lassen sich ineinander ueberblenden
packSling         Lederschlaufen um die Deckenrolle des Rueckengeraets, Bezug wie harness0/1
packRope          Seilrolle mit Riemen, Ursprung Drehachse in den Ringen von packSling (SLING im Bezug des Rueckengeraets)
packHook          Greifhaken in den Riemen der Seilrolle, Bezug wie packRope
"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.append(HERE)
sys.dont_write_bytecode = True
import bpy  # noqa: E402
import lumen  # noqa: E402
from hero_forms import Matrix, Mo, RZ, SC, T, V, coarse, cos, mx, pi, sin, smooth, tau  # noqa: E402

# Farben des Seils wie in BuildRopeMesh (Player/Fernlicht.Grapple.cs), des Stachels wie in build_structures.py
ROPE, ROPED, ROPEL = (208, 164, 96), (132, 92, 50), (228, 190, 124)
TWINE = (190, 56, 44)
BRASS, BRASSD, COPPER, STEEL = (242, 178, 71), (176, 118, 44), (219, 115, 56), (128, 148, 173)
LEATHER, LEATHERD, STITCH = (120, 72, 46), (84, 50, 34), (232, 208, 160)
HONEY, PALE, GLOW, AMBER = (230, 158, 41), (184, 204, 133), (41, 255, 245), (255, 122, 26)
BLACK, FUR = (44, 34, 56), (255, 188, 26)


def resample(path, step):
    """Punkte in gleichem Abstand entlang eines Wegs"""
    path = [V(p) for p in path]
    run = [0.0]
    for a, b in zip(path, path[1:]):
        run.append(run[-1] + (b - a).length)
    count = max(2, round(run[-1] / step))
    out, k = [], 0
    for i in range(count + 1):
        want = run[-1] * i / count
        while k < len(path) - 2 and run[k + 1] < want:
            k += 1
        out.append(path[k].lerp(path[k + 1], min(1, (want - run[k]) / max(1e-9, run[k + 1] - run[k]))))
    return out


def cord(m, path, r, step=0.016, count=None, taper=None, up=(0.31, 0.2, 0.93), start=0.0):
    """Gedrehtes Seil aus drei Straengen: neun Kanten, jede dritte liegt in der Rille und ist dunkel."""
    path = resample(path, step) if count is None else fixed(path, count)
    n, rings, tones, u = 9, [], [], None
    for i, p in enumerate(path):
        d = (path[min(len(path) - 1, i + 1)] - path[max(0, i - 1)]).normalized()
        u = V(up) if u is None else u
        u = u - d * u.dot(d)
        if u.length < 1e-4:
            u = V((1, 0, 0.01)) - d * d.x
        u.normalize()
        w = d.cross(u)
        q = r * (taper(i / (len(path) - 1)) if taper else 1)
        turn = start + i * 0.42
        rings.append([tuple(p + (u * cos(tau * k / n + turn) + w * sin(tau * k / n + turn)) * q * (0.80 if k % 3 == 0 else 1.04)) for k in range(n)])
    m.loft(rings, lambda j, k, p: ROPED if k % 3 == 0 else (ROPEL if k % 3 == 1 else ROPE))


def fixed(path, count):
    """Genau count + 1 Punkte in gleichem Abstand"""
    length = sum((V(b) - V(a)).length for a, b in zip(path, path[1:]))
    out = resample(path, length / count)
    assert len(out) == count + 1
    return out


def whip(m, at, axis, r, wide, tone=TWINE, turns=4):
    """Takling: Garn, das ein Seilende oder ein Buendel zusammenhaelt"""
    axis, at = V(axis).normalized(), V(at)
    for i in range(turns):
        m.torus(at + axis * wide * ((i + 0.5) / turns - 0.5), axis, r, wide / turns * 0.62, tone if i % 2 == 0 else mx(tone, (0, 0, 0), 0.18), 20, 6)


# ---------------------------------------------------------------- Stachel
def glow_curve(m, path, radii):
    """Leuchtender Stachel: Honig am Ansatz, dann blassgruen, die Spitze tuerkis (leuchtet nachts)"""
    line = smooth(path, 5)
    last = len(line) - 1

    def r(t):
        k = min(len(radii) - 2, int(t * (len(radii) - 1)))
        return radii[k] + (radii[k + 1] - radii[k]) * (t * (len(radii) - 1) - k)

    def tone(j, i, p):
        t = j / last
        if t < 0.40:
            return mx(HONEY, PALE, t / 0.40)
        return GLOW if t > 0.58 else mx(PALE, GLOW, (t - 0.40) / 0.18)

    m.tube(line, r, tone, 18, up=(0, 0, 1))


DROP = 0.145  # Hoehe des Schwerpunkts ueber der Spitze
STING_TIP = 0.195


def sting_drop():
    """Unterteil wie "sting", statt des Griffs der abgerissene Zipfel des Hinterleibs"""
    m = Mo("stingDrop")
    m.m = T(0, DROP, 0)
    m.lathe((0, 0, 0), (0, 1, 0), [(-0.055, 0.046), (-0.035, 0.066), (-0.010, 0.066), (0.005, 0.045)], lambda j, i, p: BRASS if j in (1, 2) else COPPER, 26)
    glow_curve(m, [(0, -0.04, 0), (0, -0.12, 0.004), (0, -0.20, 0.014), (0, -0.28, 0.030), (0, -0.34, 0.052)], [0.046, 0.043, 0.032, 0.017, 0.001])
    for s in (-1, 1):
        for y, z in ((-0.15, 0.007), (-0.21, 0.016)):
            m.tube([(s * 0.03, y, z), (s * 0.052, y + 0.03, z)], lambda t: 0.010 * (1 - 0.9 * t), AMBER, 8)
    # Zipfel: schwarz und gelb geringelt, oben ausgefranst, in der Mitte ein Honigkern
    n = 22
    ring = lambda y, r, torn=0: [(r * sin(tau * i / n), y + torn * (0.5 + 0.5 * sin(i * 2.7)) * (1 if i % 2 else 0.25), r * cos(tau * i / n)) for i in range(n)]
    m.loft([ring(0.0, 0.050), ring(0.018, 0.064), ring(0.040, 0.071)], BLACK, (0, 0))
    m.loft([ring(0.040, 0.073), ring(0.062, 0.076), ring(0.082, 0.074, 0.034), ring(0.076, 0.060, 0.020), ring(0.058, 0.050)], lambda j, i, p: FUR if j < 3 else BLACK, (0, 0))
    m.ell((0, 0.052, 0), (0.054, 0.022, 0.054), HONEY, 20, 10)
    for a, l in ((0.6, 0.034), (2.9, 0.022), (4.6, 0.028)):  # Honigtropfen am Rand
        x, z = 0.077 * sin(a), 0.077 * cos(a)
        m.ell((x, 0.050 - l * 0.3, z), (0.010, l * 0.62, 0.010), HONEY, 10, 8)
    return m


# ---------------------------------------------------------------- Greifhaken aus dem Stachel
R = 0.0165  # Seil am Haken
EYE_Y, EYE_R, EYE_T = -0.200, 0.040, 0.0115  # Oese: Mitte, Halbmesser, Staerke
BAR = R + EYE_T + 0.002  # Abstand der Seilmitte vom Oesenbuegel
WRAP = 2 * R + 0.0012  # Halbmesser der Windungen um das stehende Seil
KNOT_LOW, KNOT_TURNS = -0.112, 3.6  # unterste Windung, Zahl der Windungen
HOOK_LOW = -0.545
KNOTS = 8


def hook_parts(m):
    """Stachelhaken ohne Seil: Oese, Ledergriff und Fassung wie am Werkzeug "sting", der Stachel zum Haken gebogen"""
    m.torus((0, EYE_Y, 0), (0, 0, 1), EYE_R, EYE_T, BRASS, 44, 12)
    m.lathe((0, 0, 0), (0, 1, 0), [(-0.262, 0.034), (-0.256, 0.041), (-0.244, 0.041), (-0.238, 0.030), (-0.232, 0.016)], lambda j, i, p: COPPER if j == 0 else BRASS, 26)
    grip = [(-0.385 + 0.123 * j / 14, 0.0335 + 0.0035 * abs(sin(pi * j / 14 * 5))) for j in range(15)]
    m.lathe((0, 0, 0), (0, 1, 0), grip, lambda j, i, p: LEATHER if (j + i // 4) % 3 else LEATHERD, 26)
    for i in range(6):  # Naht vorne und hinten
        for f in (-1, 1):
            y = -0.279 - i * 0.017
            m.tube([(-0.007, y, f * 0.0372), (0.007, y - 0.006, f * 0.0372)], 0.0022, STITCH, 6)
    m.lathe((0, 0, 0), (0, 1, 0), [(-0.440, 0.044), (-0.422, 0.062), (-0.398, 0.062), (-0.384, 0.042)], lambda j, i, p: BRASS if j in (1, 2) else COPPER, 28)
    for i in range(6):
        a = tau * (i + 0.5) / 6
        m.ell((0.063 * sin(a), -0.410, 0.063 * cos(a)), (0.0065,) * 3, BRASSD, 8, 6)
    glow_curve(m, [(0, -0.425, 0), (0.002, -0.475, 0), (0.024, -0.528, 0), (0.074, -0.560, 0), (0.132, -0.546, 0), (0.168, -0.495, 0), (0.174, -0.430, 0), (0.158, -0.368, 0)],
               [0.045, 0.044, 0.042, 0.038, 0.032, 0.025, 0.015, 0.001])  # fmt: skip
    # Widerhaken: aussen am Bogen wie am Werkzeug, innen an der Spitze einer, der haelt
    for (x, y), (p, q), r in (((-0.012, -0.535), (-0.052, -0.522), 0.012), ((0.050, -0.588), (0.028, -0.625), 0.011), ((0.167, -0.440), (0.118, -0.456), 0.011)):
        m.tube([(x, y, 0), ((x + p) / 2, (y + q) / 2, 0), (p, q, 0)], lambda t: r * (1 - 0.92 * t), AMBER, 9)


def knot_path(step):
    """Clinchknoten. step 0..5: das Ende laeuft lose durch die Oese und um das stehende Seil, 6..7: festziehen."""
    slack = (1, 1, 1, 1, 1, 0.86, 0.36, 0)[step]
    drawn = (0.16, 0.34, 0.52, 0.70, 0.87, 1, 1, 1)[step]
    bar = V((0, EYE_Y + EYE_R, 0))
    wide = BAR + 0.040 * slack
    turn = WRAP + 0.024 * slack
    pitch = 2 * R + 0.0022
    low = KNOT_LOW + 0.004 * slack
    path = [V((0, y, 0)) for y in (0.012, -0.03, -0.06)] if slack < 0.5 else [V((0, 0.012, 0)), V((0.004 * slack, -0.03, 0.006)), V((0.006 * slack, -0.06, 0.012 * slack))]
    path += [V((0, KNOT_LOW + 0.012, 0.006 + 0.018 * slack)), V((0, bar.y + 0.014, wide * 0.98))]
    for k in range(1, 8):  # halber Kreis um den Buegel, unten durch die Oese
        a = pi * k / 8
        path.append(bar + V((0, -sin(a) * BAR * (1 + 0.10 * slack), cos(a) * wide)))
    path += [V((0, bar.y + 0.014, -wide * 0.98))]
    count = 44
    for k in range(count + 1):  # Windungen nach oben, Beginn hinten
        t = k / count
        a = pi + tau * KNOT_TURNS * t
        path.append(V((turn * sin(a), low + pitch * KNOT_TURNS * t, turn * cos(a))))
    a = pi + tau * KNOT_TURNS  # loses Ende steht schraeg nach aussen ab
    end, out, along = path[-1], V((sin(a), 0, cos(a))), V((cos(a), 0, -sin(a)))
    path += [end + along * 0.022 + out * 0.008 + V((0, 0.004, 0)), end + along * 0.044 + out * 0.026 + V((0, 0.004 - 0.006 * slack, 0)), end + along * 0.062 + out * (0.050 + 0.02 * slack) + V((0, -0.006 - 0.03 * slack, 0))]
    path = smooth(path, 3)
    if drawn < 1:
        path = fixed(path, 400)[: int(400 * drawn) + 1]
    return path


def knot(m, step=KNOTS - 1, count=92):
    path = knot_path(step)
    cord(m, path, R, count=count, up=(1, 0, 0))
    tip, way = path[-1], (path[-1] - path[-3]).normalized()
    whip(m, tip - way * 0.010, way, R * 0.98, 0.018)


def hook():
    m = Mo("grappleHook")
    hook_parts(m)
    knot(m)
    return m


# ---------------------------------------------------------------- Fertiges Stueck und Teile der Endphase
HOOK_AT = T(0.120, 0.285, -0.055)  # Knoten von grappleHook in grappleDone
COIL, COIL_R, COIL_CORD = (-0.120, -0.045, 0.035), 0.150, 0.0165


def coil_path():
    """Aufgeschossenes Seil: fuenf Schlaufen nebeneinander, das Ende laeuft im Bogen oben in den Knoten"""
    path, loops, per = [], 5, 30
    for k in range(loops * per + 1):
        t = k / per
        a = -0.5 * pi + tau * t
        side = (t - loops / 2) / loops
        q = COIL_R + 0.012 * sin(t * 2.4 + 1) + 0.016 * (1 - (2 * side) ** 2)
        path.append(V((COIL[0] + q * cos(a) * 0.93, COIL[1] + q * sin(a) * 1.08, COIL[2] - side * 5 * 0.0350)))
    return path


def coil(m):
    path = coil_path()
    cord(m, path[2:], COIL_CORD, 0.024)
    top = COIL[1] + COIL_R * 1.08 + 0.014
    # Bund oben: sechs Windungen um alle Schlaufen, daraus steigt das stehende Seil zum Knoten
    pitch = 2 * COIL_CORD + 0.0015
    wrap = [V((COIL[0] - 0.086 + pitch * k / 16, top + 0.047 * cos(tau * k / 16) - 0.0035 * abs(k / 16 - 2.5) ** 2, COIL[2] + 0.118 * sin(tau * k / 16))) for k in range(16 * 5 + 1)]
    knee = wrap[-1]
    lead = [knee + V((0.030, 0.006, 0.010)), knee + V((0.036, 0.060, 0.002)), V((-0.006, 0.300, -0.020)), V((0.022, 0.375, -0.040)), V((0.074, 0.397, -0.055)), V((0.113, 0.362, -0.055)), V((0.120, 0.320, -0.055)), V((0.120, 0.285, -0.055))]
    cord(m, wrap + smooth([wrap[-1]] + lead, 5)[1:], COIL_CORD, 0.020, up=(1, 0, 0))
    end, way = path[2], (path[2] - path[4]).normalized()
    whip(m, end - way * 0.012, way, COIL_CORD, 0.020)


def fuse_parts():
    models = [Mo("fuseHook"), Mo("fuseCoil")]
    models[0].m = HOOK_AT
    hook_parts(models[0])
    coil(models[1])
    for step in range(KNOTS):
        m = Mo("fuseKnot%d" % step)
        m.m = HOOK_AT
        knot(m, step)
        models.append(m)
    done = Mo("grappleDone")
    for part in (models[0], models[1], models[-1]):
        done.add(part.v, part.f, lambda i, p, c=part.c: c[i])
    return [done] + models


# ---------------------------------------------------------------- Seil unter dem Rueckengeraet
BLANKET = (0.128, -0.315)  # Mitte der Deckenrolle in hero_player.pack: y, z. Halbmesser .050, Riemen bis .057
STRAPS = (-0.075, 0.075)  # Riemen der Decke, darunter haengt das Seil
LOOP = 0.0605  # Halbmesser der Lederschlaufen um die Decke
SLING = (0, BLANKET[0] - LOOP - 0.018, BLANKET[1])  # Drehachse der Seilrolle im Bezug des Rueckengeraets
ROLL_CORD, ROLL_R, ROLL_TURNS = 0.0135, 0.0585, 8
BELT = ROLL_R + ROLL_CORD * 1.04 + 0.0035
ROLL_Y = -BELT
STOW = 0.62  # Groesse des verstauten Hakens


def strap(m, x, y, z, r, wide, thick=0.0036):
    """Flacher Lederriemen als Ring um eine Rolle entlang x, helle Naht an beiden Kanten"""
    m.torus((x, y, z), (1, 0, 0), r, thick, LEATHER, 44, 8, wide / thick / 2)
    for k in range(12):
        for s in (-1, 1):
            q = r + thick * 0.86
            a, b = [(x + s * wide * 0.28, y + q * cos(i), z + q * sin(i)) for i in (tau * (k + 0.2) / 12, tau * (k + 0.72) / 12)]
            m.add([(a[0] - 0.0013, a[1], a[2]), (a[0] + 0.0013, a[1], a[2]), (b[0] + 0.0013, b[1], b[2]), (b[0] - 0.0013, b[1], b[2])], [(0, 1, 2, 3)], STITCH)


def buckle(m, x, y, z):
    """Messingschnalle auf der Rueckseite (z zeigt nach hinten weg)"""
    m.rbox((x, y, z), (0.037, 0.027, 0.006), 0.0028, BRASS, 3)
    m.rbox((x, y, z - 0.0030), (0.021, 0.013, 0.005), 0.002, LEATHERD, 3)
    m.tube([(x, y + 0.010, z - 0.005), (x, y - 0.010, z - 0.006)], 0.0018, BRASSD, 6)


def sling():
    m = Mo("packSling")
    y, z = BLANKET
    for x in STRAPS:
        strap(m, x, y, z, LOOP, 0.028)
        buckle(m, x, y, z - LOOP - 0.004)
        # Ring aus Messing: oben im Leder vernaeht, um den unteren Steg laeuft der Riemen der Seilrolle
        top, low, half = y - LOOP, SLING[1], 0.019
        m.tube(smooth([(x - half, top, z), (x + half, top, z), (x + half, low, z), (x - half, low, z)], 6, True), 0.0030, BRASS, 9, closed=True)
    return m


def pack_rope():
    m = Mo("packRope")
    half = (2 * ROLL_CORD + 0.0008) * ROLL_TURNS / 2
    path = [V((half * (2 * k / (ROLL_TURNS * 20) - 1), ROLL_Y + ROLL_R * cos(2.2 + tau * k / 20), ROLL_R * sin(2.2 + tau * k / 20))) for k in range(ROLL_TURNS * 20 + 1)]
    # rechts loest sich das Ende und haengt mit Takling heraus
    end = path[-1]
    path += smooth([end, end + V((0.010, -0.012, -0.020)), end + V((0.024, -0.040, -0.026)), end + V((0.027, -0.066, -0.020))], 5)[1:]
    cord(m, path, ROLL_CORD, 0.0225, up=(1, 0, 0))
    way = (path[-1] - path[-3]).normalized()
    whip(m, path[-1] - way * 0.010, way, ROLL_CORD * 0.98, 0.016)
    # Innere Lagen, an den Stirnseiten zu sehen
    m.lathe((-half, ROLL_Y, 0), (1, 0, 0), [(0.004, 0.004), (0.004, 0.050), (2 * half - 0.004, 0.050), (2 * half - 0.004, 0.004)], ROPED, 20)
    for s in (-1, 1):
        for r, x in ((0.0335, half - 0.004), (0.0095, half - 0.006)):
            ring = [V((s * x, ROLL_Y + r * cos(tau * k / 20), r * sin(tau * k / 20))) for k in range(21)]
            cord(m, ring, ROLL_CORD * (1 if r > 0.02 else 0.9), 0.020 if r > 0.02 else 0.010, up=(1, 0, 0))
    for x in STRAPS:
        strap(m, x, ROLL_Y, 0, BELT, 0.028)
        buckle(m, x, ROLL_Y + 0.004, -BELT - 0.004)
    return m


def pack_hook():
    """Haken quer hinter der Rolle in einer Lederschlaufe, die Spitze nach oben. Vom Knoten laeuft das Seil links in die Rolle"""
    m = Mo("packHook")
    deep, y, belt = -(BELT + 0.0036 + 0.0635 * STOW), ROLL_Y - 0.012, 0.012
    m.m = T(0, y, deep) @ RZ(pi / 2) @ SC(STOW) @ T(0, 0.300, 0)
    hook_parts(m)
    knot(m, count=70)
    m.m = Matrix.Identity(4)
    strap(m, belt, ROLL_Y, 0, BELT, 0.024)
    m.torus((belt, y, deep), (1, 0, 0), 0.0275, 0.0034, LEATHER, 30, 8, 0.012 / 0.0034)
    m.rbox((belt, y, (deep + 0.0275 - BELT) / 2), (0.022, 0.020, -(deep + 0.0275 + BELT) + 0.006), 0.003, LEATHERD, 3)
    buckle(m, belt, y, deep - 0.0275 - 0.004)
    half = (2 * ROLL_CORD + 0.0008) * ROLL_TURNS / 2
    start = V((-0.300 * STOW + 0.004, y, deep))
    path = smooth([start, start + V((-0.022, 0.004, 0.012)), V((-half - 0.052, ROLL_Y + 0.004, -0.060)), V((-half - 0.030, ROLL_Y + 0.020, -0.020)), V((-half + 0.004, ROLL_Y + 0.022, 0.0))], 6)
    cord(m, path, ROLL_CORD * 0.92, 0.0195)
    return m


def build():
    source = open(os.path.join(HERE, "build_creatures.py"), encoding="utf-8").read()
    head, bee = source.split("# ---------------------------------------------------------------- Hunde")[0], source.split("# ---------------------------------------------------------------- Riesenbiene")[1]
    space = {"__file__": os.path.join(HERE, "build_creatures.py"), "__name__": "creatures"}
    fur = source[source.index("def ring_of_fur"):]
    fur = fur[: fur.index("\n\n\n")]
    exec(compile(head + "\n" + fur + "\n" + bee.split("\ngorilla()\n")[0], "build_creatures.py", "exec"), space)
    space["bee_body"]("beeHurt", "hurt")
    space["bee_body"]("beeFlee", "flee")
    space["bee_belly"]("beeBellyBare", True)
    return [m.build() for m in space["models"] + [sting_drop(), hook()] + fuse_parts() + [coarse(make, 0.40) for make in (sling, pack_rope, pack_hook)]]


def main():
    objects = build()
    for o in objects:
        low, high = ([f(v.co[c] for v in o.data.vertices) for c in (0, 2, 1)] for f in (min, max))
        print("  %-14s min (%.3f %.3f %.3f) max (%.3f %.3f %.3f)" % (o.name, *low, *high))
    lumen.save(os.path.join(HERE, "..", "Unity", "Assets", "Resources", "StingModels.bytes"), objects)
    return objects


if __name__ == "__main__":
    main()
