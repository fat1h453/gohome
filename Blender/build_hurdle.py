"""Baut die feste, gepolsterte Rennbande vor der Arena und schreibt Unity/Assets/Resources/RaceHurdle.bytes.

blender --factory-startup -noaudio --python-exit-code 3 --python Blender/build_hurdle.py

Ein Modell, "raceHurdle": Ursprung mittig am Boden, DEEP (x) mal HIGH (y) mal LONG (z). Das Motorrad springt entlang x
darueber, das Spiel skaliert HIGH auf cfg.hurdleHigh (World/Fernlicht.Arena.cs). Farben wie die Banden aus
Tools/build_arena.js. Beide Seiten sind gleich, damit Hin- und Rueckweg gleich aussehen.
"""
import os
import sys
from math import cos, exp, pi, sin, tau

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.append(HERE)
sys.dont_write_bytecode = True
import lumen  # noqa: E402
from hero_forms import Mo, cr, mx  # noqa: E402

LONG, HIGH, DEEP = 10.0, 1.0, 0.6
PADS, POST = 5, 0.17  # Polster, Halbmesser der Endpfosten
INK, GOLD, CREAM = (32, 48, 74), (255, 187, 57), (255, 243, 207)
RUBBER, STEEL = (24, 30, 46), (150, 170, 182)
GLOW, LAMP = (112, 255, 240), (255, 238, 92)  # leuchten nachts, siehe shine in Island.shader
SPAN = (LONG - 4 * POST + 0.06) / PADS  # Laenge eines Polsters samt Fuge
LIGHT = 0.30  # Hoehe der Leuchtkante
SIDES = (-1, 1)

# Halbes Profil von unten nach oben: Hoehe, halbe Tiefe. Kehlen bei .165 (Gummisockel) und LIGHT
FLANK = [(.050, .225), (.062, .256), (.090, .268), (.140, .268), (.165, .250), (.186, .264), (.230, .272),
         (.270, .267), (LIGHT, .246), (.332, .262), (.385, .264), (.47, .2545), (.54, .2445), (.60, .2345), (.66, .224), (.73, .210),
         (.79, .194), (.835, .174), (.868, .146), (.888, .105), (.895, .05)]


def flank(y):
    return cr(FLANK, y)[0]


def pad(m, mid, tone, other):
    """Ein prall gefuelltes Polster mit Knopfmulden, Leuchtkante bleibt in der Kehle frei."""
    half, puff = SPAN / 2 - 0.006, 0.085
    stops = [(half - puff + puff * sin(pi / 2 * k / 5), puff * (1 - cos(pi / 2 * k / 5))) for k in range(6)]
    inner = half - puff
    line = [(-z, d) for z, d in reversed(stops)] + [(inner * q, 0) for q in (-.86, -.75, -.64, -.5, -.18, .18, .5, .64, .75, .86)] + stops
    button = inner * .75
    rings = []
    for z, d in line:
        swell = .010 * cos(pi / 2 * z / half)
        ring = []
        for s in SIDES:
            row = []
            for y, x in FLANK:
                dent = .030 * exp(-((abs(z) - button) ** 2 + (y - .60) ** 2) / .007)
                body = swell * max(0, min(1, (y - .33) / .15)) * max(0, min(1, (.86 - y) / .12))
                yy = y + d * .45 * (1 if y < .4 else -1) * abs(y - .45) / .45
                row.append((s * max(.02, x - d * .8 + body - dent), yy, mid + z))
            ring += row if s > 0 else row[::-1]
        rings.append(ring)
    count = len(FLANK)

    def paint(j, i, p):
        y = FLANK[count - 1 - i if i < count else i - count][0]
        base = RUBBER if y < .17 else mx(tone, INK, .32) if abs(y - LIGHT) < .005 else tone
        fold = line[j][1] / puff  # Fugen und Mulden weich abgedunkelt
        dip = exp(-((abs(line[j][0]) - button) ** 2 + (y - .60) ** 2) / .005)
        up = max(0, min(1, (y - .17) / .6))
        return mx(mx(base, CREAM, .07 * up), (14, 20, 36), min(.5, .42 * fold + .22 * dip + .12 * (1 - up)))

    m.loft(rings, paint)
    # Nackenrolle obenauf, in der Gegenfarbe
    r, strap = .066, .070
    roll = [half - .01 - r + r * sin(pi / 2 * k / 4) for k in range(5)]
    path = [-z for z in reversed(roll)] + [half * q for q in (-.6, -.2, .2, .6)] + roll
    fat = [r * max(.12, (1 - min(1, max(0, (abs(z) - roll[0]) / r)) ** 2) ** .5) for z in path]
    n = 16
    m.loft([[(1.45 * f * sin(tau * i / n), HIGH - strap + f * cos(tau * i / n), mid + z) for i in range(n)] for z, f in zip(path, fat)],
           lambda j, i, p: mx(other, (14, 20, 36), .30 * (1 - fat[j] / r) + .16 * (1 - cos(tau * i / n)) / 2))
    for q in (-.62, .62):  # Gurte um die Rolle
        m.loft([[(1.45 * f * sin(tau * i / n), HIGH - strap + f * cos(tau * i / n), mid + q * half + z) for i in range(n)] for z, f in ((-.034, r - .002), (-.025, strap), (.025, strap), (.034, r - .002))], CREAM, (0, 0))
    for s in SIDES:
        on = lambda z, y, lift=0.0: (s * (flank(y) + .010 * cos(pi / 2 * z / half) + lift), y, mid + z)
        for top in (.755, .625):  # zwei weiche Winkel zeigen nach oben: hier wird gesprungen
            path = [on(z, top - .55 * (z * z + .006) ** .5 + .043, .002) for z in (-.36, -.354, -.335, -.22, -.11, -.045, 0, .045, .11, .22, .335, .354, .36)]
            thick = (.006, .019, .030) + (.030,) * 7 + (.030, .019, .006)
            m.tube(path, lambda t: thick[round(t * 12)], other, 14)
        for z in (-button, button):  # Knoepfe in den Mulden
            m.lathe(on(z, .60, -.034), (s, 0, 0), [(0, .046), (.010, .046), (.018, .040), (.024, .024), (.026, .001)], lambda j, i, p: mx(STEEL, other, .75) if j < 3 else CREAM, 20)
        for k in range(6):  # Nieten am Gummisockel
            z = half * (-.80 + .32 * k)
            m.lathe((s * .266, .112, mid + z), (s, 0, 0), [(0, .020), (.008, .017), (.013, .001)], STEEL, 14)


def foot(m, z, wide):
    """Runder Standfuss quer unter der Bande, reicht genau bis zur halben Tiefe."""
    n, half = 12, DEEP / 2
    line = [(-half + .05 * (1 - cos(pi / 2 * k / 4)), sin(pi / 2 * k / 4)) for k in range(5)]
    line = [(x, max(.25, f)) for x, f in line] + [(-x, max(.25, f)) for x, f in reversed(line)]
    dome = [(-1, 0), (-1, .35), (-.93, .66), (-.74, .88), (-.4, 1), (0, 1.03), (.4, 1), (.74, .88), (.93, .66), (1, .35), (1, 0)]
    m.loft([[(x, .082 * h * (.35 + .65 * f), z + wide * q * f) for q, h in dome] for x, f in line], lambda j, i, p: mx(RUBBER, STEEL, .30 * p[1] / .08))
    for s in SIDES:
        m.lathe((s * .270, .060, z), (s * .42, 1, 0), [(0, .024), (.010, .024), (.017, .016), (.019, .001)], STEEL, 16)


def post(m, s):
    """Gepolsterter Endpfosten mit Leuchtkuppel."""
    z, r = s * (LONG / 2 - POST), POST
    body = [(0, r * .90), (.012, r), (.060, r), (.075, r * .93), (.10, r * .90), (.13, r * .95), (.20, r * .985), (.262, r * .97), (.285, r * .90), (.315, r * .90), (.338, r * .97),
            (.42, r * .985), (.50, r * .97), (.535, r * .89), (.565, r * .97), (.66, r * .975), (.74, r * .95), (.79, r * .88), (.815, r * .74), (.825, r * .60)]
    tone = lambda y: RUBBER if y < .08 else INK if y < .30 or .535 < y else GOLD
    m.lathe((0, 0, z), (0, 1, 0), body, lambda j, i, p: mx(tone(p[1]), (14, 20, 36), .35 if body[j][0] in (.10, .285, .315, .535) else .10 * (1 - p[1])), 36)
    m.torus((0, LIGHT, z), (0, 1, 0), r * .90, .014, GLOW, 36, 10)
    m.lathe((0, .815, z), (0, 1, 0), [(0, .112), (.012, .122), (.030, .122), (.042, .110)], STEEL, 34)
    m.lathe((0, .850, z), (0, 1, 0), [(.150 * sin(pi / 2 * k / 6), .100 * cos(pi / 2 * k / 6)) for k in range(7)], LAMP, 32)


def hurdle():
    m = Mo("raceHurdle")
    reach = PADS * SPAN / 2
    for k in range(PADS):
        pad(m, (k - (PADS - 1) / 2) * SPAN, *((GOLD, INK) if k % 2 == 0 else (INK, GOLD)))
    # Dunkler Kern, damit man durch die Fugen nicht hindurchsieht
    n = 14
    m.loft([[(.17 * sin(tau * i / n), .47 + .36 * cos(tau * i / n), z) for i in range(n)] for z in (-reach, reach)], (20, 27, 44))
    for s in SIDES:  # durchgehende Leuchtkante
        m.tube([(s * .252, LIGHT, -reach + .03 + (2 * reach - .06) * k / 10) for k in range(11)], .0125, GLOW, 12)
        for k in range(1, PADS):  # Schellen ueber den Fugen halten sie
            m.ell((s * .246, LIGHT, -reach + k * SPAN), (.026, .030, .040), STEEL, 18, 10, .8)
        post(m, s)
    for k in range(PADS + 1):
        z = max(-reach + .10, min(reach - .10, -reach + k * SPAN))
        foot(m, z, .105)
    return m


def check(m):
    """Masse und Ursprung, sonst stimmt die Kollision im Spiel nicht."""
    for axis, low, high in ((0, -DEEP / 2, DEEP / 2), (1, 0, HIGH), (2, -LONG / 2, LONG / 2)):
        a, b = min(p[axis] for p in m.v), max(p[axis] for p in m.v)
        print("Achse %s: %.4f bis %.4f" % ("xyz"[axis], a, b))
        if abs(a - low) > .002 or abs(b - high) > .002:
            raise RuntimeError("raceHurdle: Masse falsch auf Achse " + "xyz"[axis])


model = hurdle()
check(model)
made = model.build()
lumen.save(os.path.join(HERE, "..", "Unity", "Assets", "Resources", "RaceHurdle.bytes"), [made])
