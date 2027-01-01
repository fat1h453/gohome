"""Baut Getraenke, Rich Girl, weite Augen des Motorrads und das Partydeck: Unity/Assets/Resources/PartyModels.bytes.

blender --factory-startup -noaudio --python-exit-code 3 --python Blender/build_party.py
Optional hinter "--": anderer Zielpfad. Mit --background laeuft es ohne Fenster.

Masse und Ids: mds/PARTY.md, Abschnitt 5. Formen und Farben kommen aus build_city_fun.py (und damit aus build_planet.py).
x = rechts, y = oben, z = vorne, Meter. Ursprung am Boden in der Mitte, wenn nichts anderes dabeisteht.
Fernmodelle ("~") baut dieselbe Funktion mit FAR groeber. Zu viele Dreiecke brechen den Bau ab (LIMITS).
Muster liegen nebeneinander in einer Ebene (paint), nichts flimmert. Keine Schrift.
"""
import os

HOME = os.path.dirname(os.path.abspath(__file__))
import sys

sys.dont_write_bytecode = True
sys.path.append(HOME)
with open(os.path.join(HOME, "build_city_fun.py"), encoding="utf-8") as fun:
    exec(compile(fun.read().split("\nSOLID = ")[0], "build_city_fun.py", "exec"))

del models[:]
FAR = False

# Farben
VELVET, VELVET_LOW = rgb(128, 20, 48), rgb(38, 14, 26)  # Lack der edlen Kanister, oben und unten
BLOND, BLOND_LIGHT, BLOND_DARK = rgb(232, 182, 98), rgb(244, 206, 136), rgb(178, 118, 54)
HOTPINK, HOTPINK_LIGHT, HOTPINK_DEEP = rgb(232, 30, 122), rgb(250, 84, 160), rgb(150, 12, 80)
ROSE_LIGHT, GLOSS = rgb(246, 194, 176), rgb(255, 150, 194)
CRYSTAL, ICE_ = rgb(206, 226, 232), rgb(198, 226, 238)
NIGHTMARBLE, NIGHTMARBLE2 = rgb(44, 42, 62), rgb(54, 50, 74)
CAN_RED, CAN_RED_LOW = rgb(214, 34, 40), rgb(150, 18, 32)
NEON, CYAN = (1.0, 0.36, 0.72), rgb(90, 220, 240)
beast_forms.SHINE += (AMBER, NEON, CYAN)  # Lichter bekommen in bake() keinen Schatten

HIGH_BULB = 2.4  # Masten der Lichterkette
WIPER = (0.28, 1.07, 1.02)  # Gelenkpunkt der Wischer, im Spiel gespiegelt
HAIR_AT = Vector((0, 1.48, -0.45))  # Ansatz von girlHair im Wagen
BUCKET_SPOT = (1.15, 1.0, 2.9)  # Platz fuer champBucket auf der Theke
EYES["richGirl"] = ((.54, .78, 1.62), 1.0)

LIMITS = {"champCan": (1400, 220), "champCork": (220, 0), "champFoam": (300, 0), "champBlob": (60, 0), "champBucket": (900, 150), "canGlass": (260, 0), "canFlute": (220, 0), "canMini": (180, 0),
          "canTray": (1300, 200), "richGirl": (11000, 1800), "girlHair": (2200, 350), "girlWheel": (500, 90), "girlLid": (1400, 160), "girlRod": (40, 0), "girlJoint": (60, 0), "girlBlade": (180, 0),
          "bikeEyeWide": (900, 0), "bikeIrisWide": (600, 0), "partyDeck": (5000, 800), "partyBar": (5500, 900), "partyFloor": (900, 200), "partyTilesA": (40, 0), "partyTilesB": (40, 0),
          "partyBall": (700, 120), "partyDesk": (2600, 420), "djPhones": (300, 0), "tuxBow": (160, 0), "tuxHat": (220, 0)}


# ================================================================ Werkzeuge

class Fine(Plain):
    """Wie Plain, Teilung genau wie angegeben, aber mit weichen Schatten und ohne verdeckte Flaechen (bake)."""

    def __init__(self, name, grain=0.05):
        super().__init__(name, 0.0)
        self.always, self.grain = [], grain

    def build(self):
        self.pelt = "metal"
        return Model.build(self)


def turn_y(degrees):
    return Matrix.Rotation(math.radians(degrees), 3, "Y")


def place(m, first, c, turn=None, s=1.0):
    """Setzt alles ab Flaeche first an c."""
    turn, c = turn or Matrix.Identity(3), Vector(c)
    for i in range(first, len(m.faces)):
        points, color = m.faces[i]
        m.faces[i] = ([turn @ (p * s) + c for p in points], color)


def pipe(m, line, r, tone, seg=6, caps=True, flat=1.0, side=None):
    """Schlauch ohne Verdrehen. r und tone einzeln oder je Punkt. side = Richtung der breiten Seite, flat = Dicke zu Breite."""
    line = [Vector(p) for p in line]
    n = len(line)
    r = r if isinstance(r, (list, tuple)) else [r] * n
    tone = tone if isinstance(tone[0], (list, tuple)) else [tone] * n
    way = [(line[min(i + 1, n - 1)] - line[max(i - 1, 0)]).normalized() for i in range(n)]
    u = Vector(side) if side else way[0].cross(Vector((0, 1, 0)) if abs(way[0].y) < 0.9 else Vector((1, 0, 0)))
    rows = []
    for i in range(n):
        u = (u - way[i] * u.dot(way[i])).normalized()
        w = way[i].cross(u)
        rows.append([line[i] + (u * math.cos(TAU * (k + .5) / seg) + w * flat * math.sin(TAU * (k + .5) / seg)) * r[i] for k in range(seg)])
    for i in range(n - 1):
        for k in range(seg):
            j = (k + 1) % seg
            quad = [rows[i][k], rows[i][j], rows[i + 1][j], rows[i + 1][k]]
            if r[i + 1] < 1e-5:
                m.face(quad[:3], [tone[i], tone[i], tone[i + 1]])
            elif r[i] < 1e-5:
                m.face(quad[1:], [tone[i], tone[i + 1], tone[i + 1]])
            else:
                m.face(quad, [tone[i], tone[i], tone[i + 1], tone[i + 1]])
    for row, q, c in ((rows[0], r[0], tone[0]), (rows[-1], r[-1], tone[-1])):
        if caps and q > 1e-5:
            m.face(row, c)


def gem(m, c, n, r, tone, sides=4, high=.6):
    """Strassstein: kleine Pyramide auf der Flaeche mit Normale n."""
    c, n = Vector(c), Vector(n).normalized()
    u = n.cross(Vector((0, 1, 0)) if abs(n.y) < .9 else Vector((1, 0, 0))).normalized()
    w = n.cross(u)
    ring = [c + (u * math.cos(TAU * k / sides) + w * math.sin(TAU * k / sides)) * r for k in range(sides)]
    for k in range(sides):
        m.faces.append(([ring[k], ring[(k + 1) % sides], c + n * r * high], mix(tone, WHITE, .45 * (k % 2))))


def inset(outline, by):
    """Konvexen Umriss nach innen versetzen."""
    c = Vector((sum(p[0] for p in outline), sum(p[1] for p in outline))) / len(outline)
    lines = []
    for k, p in enumerate(outline):
        a, b = Vector(p), Vector(outline[(k + 1) % len(outline)])
        n = Vector((a.y - b.y, b.x - a.x)).normalized()
        n = n if n.dot(c - a) > 0 else -n
        lines.append((a + n * by, (b - a).normalized()))
    out = []
    for k in range(len(lines)):
        (p, d), (q, e) = lines[k - 1], lines[k]
        bottom = d.x * e.y - d.y * e.x
        t = ((q.x - p.x) * e.y - (q.y - p.y) * e.x) / bottom
        out.append((p.x + d.x * t, p.y + d.y * t))
    return out


def slab_(m, outline, d, bevel, tone, edge, band=None):
    """Kanisterkoerper: Umriss (x, y) zwischen z = -d und d, Kanten abgeschraegt. tone(x, y) oder Farbe."""
    color = tone if callable(tone) else lambda x, y: tone
    inner, n = inset(outline, bevel), len(outline)
    for s in SIDES:
        m.face([(x, y, s * d) for x, y in inner], [color(x, y) for x, y in inner])
        for k in range(n):
            a, b, p, q = outline[k], outline[(k + 1) % n], inner[k], inner[(k + 1) % n]
            m.face([(*a, s * (d - bevel)), (*b, s * (d - bevel)), (*q, s * d), (*p, s * d)], edge)
    for k in range(n):
        a, b = outline[k], outline[(k + 1) % n]
        c = [color(*a), color(*b)] * 2 if not band else None
        m.face([(*a, d - bevel), (*b, d - bevel), (*b, bevel - d), (*a, bevel - d)], band or [c[0], c[1], c[1], c[0]])


def cross(m, c, hx, hy, w, z, s, tone, lift=.006, start=0.0):
    """Erhabenes X auf der Seite s, Mitte c = (x, y), Halbmasse hx, hy. Mit start beginnen die Arme erst ausserhalb der Mitte."""
    at = lambda p, h: (c[0] + p.x, c[1] + p.y, s * (z + h))
    for sx, sy in ((1, 1), (1, -1), (-1, 1), (-1, -1)) if start else ((1, 1), (1, -1)):
        b = Vector((sx * hx, sy * hy))
        a = b.normalized() * start if start else -b
        u = Vector((a.y - b.y, b.x - a.x)).normalized() * w
        m.face([at(a - u, 0), at(b - u, 0), at(b, lift), at(a, lift)], tone)
        m.face([at(a + u, 0), at(b + u, 0), at(b, lift), at(a, lift)], mix(tone, WHITE, .25))
        if start:
            m.face([at(b - u, 0), at(b + u, 0), at(b, lift)], tone)


def pump_badge(m, c, r, z, s, gold=GOLD, dark=VELVET_LOW):
    """Emblem: goldene Zapfsaeule mit Krone auf dunklem Grund, r = halbe Hoehe."""
    at = lambda x, y, h: (c[0] + s * x * r, c[1] + y * r, s * (z + h * r))
    def relief(points, h, tone):
        m.face([at(x, y, h) for x, y in points], tone)
        for k in range(len(points)):
            a, b = points[k], points[(k + 1) % len(points)]
            m.face([at(*a, 0), at(*b, 0), at(*b, h), at(*a, h)], mix(tone, INK, .25))
    relief([(-.40, -.72), (.24, -.72), (.24, -.58), (-.40, -.58)], .12, gold)
    relief([(-.32, -.58), (.16, -.58), (.16, .28), (-.32, .28)], .09, gold)
    m.face([at(x, y, .10) for x, y in ((-.22, -.02), (.06, -.02), (.06, .20), (-.22, .20))], dark)
    pipe(m, [at(.16, -.30, .05), at(.34, -.34, .05), at(.42, -.08, .05), at(.38, .24, .05), at(.24, .30, .05)], .05 * r, gold, 4, False)
    relief([(-.36, .36), (.20, .36), (.20, .46), (-.36, .46)], .10, gold)
    for x in (-.28, -.08, .12):
        m.face([at(x - .11, .46, .06), at(x + .11, .46, .06), at(x + (x + .08) * .35, .84 if abs(x + .08) < .1 else .74, .06)], HOT if abs(x + .08) < .1 else gold)


def velvet(x, y, low=0.0, high=.54):
    return mix(VELVET_LOW, VELVET, min(1, max(0, (y - low) / (high - low))) ** 1.4)


# ================================================================ A Getraenke

def champ_can():
    """Champagnerkanister: Koerper x +-.21, y 0 bis .54, z +-.10, Hals bis .84, Muendung (0, .84, 0) offen, innen Radius .027 bis y .74."""
    m = Fine("champCan", .03)
    right = [(.190, 0), (.210, .020), (.210, .395), (.198, .425), (.095, .515), (.050, .540)] if not FAR else [(.21, 0), (.21, .40), (.06, .54)]
    outline = right + [(-x, y) for x, y in reversed(right)]
    slab_(m, outline, .10, LOW_POLY(.016, .012), velvet, GOLD)
    if FAR:
        for s in SIDES:
            cross(m, (0, .23), .15, .16, .020, .1, s, GOLD, .004)
            m.face([(.075 * math.cos(TAU * k / 6), .23 + .075 * math.sin(TAU * k / 6), s * .108) for k in range(6)], HOT)
        m.turned((0, 0, 0), [(.53, .055, VELVET), (.62, .046, GOLD), (.84, .038, GOLD), (.84, 0, VELVET_LOW)], 6)
        for s in SIDES:
            pipe(m, [(s * .05, .60, 0), (s * .19, .64, 0), (s * .235, .52, 0), (s * .205, .41, 0)], .014, GOLD, 3, False)
        return
    for s in SIDES:
        cross(m, (0, .225), .155, .165, .021, .1, s, GOLD, .010, .070)
        # Medaillon
        m.lathe((0, .225, s * .094), (0, 0, s), [(0, .098, GOLD), (.016, .096, GOLD), (.018, .084, HOT), (.012, .080, VELVET_LOW), (.012, 0, VELVET_LOW)], 22)
        pump_badge(m, (0, .222), .070, .106, s)
        # Griffe: geschwungen wie bei einem Pokal, am Hals und an der Flanke angesetzt
        pipe(m, [(s * .040, .585, 0), (s * .085, .632, 0), (s * .145, .655, 0), (s * .200, .632, 0), (s * .232, .578, 0), (s * .236, .510, 0), (s * .222, .450, 0), (s * .200, .405, 0)], [.010, .013, .015, .016, .016, .015, .013, .010], GOLD, 7)
        m.ball((s * .145, .674, 0), .014, HOT, 6, 4)
    n = 16
    wine, gold2 = VELVET, mix(GOLD, WHITE, .35)
    m.turned((0, 0, 0), [(.530, .062, GOLD), (.548, .060, GOLD), (.556, .050, wine), (.600, .0475, wine)], n)
    # Folie mit gezacktem Saum und Falten
    at = lambda k, y, r: (r * math.cos(TAU * k / n), y, r * math.sin(TAU * k / n))
    hem = lambda k: .598 + (.020 if k % 2 else 0)
    for k in range(n):
        m.face([at(k, hem(k), .0495), at(k + 1, hem(k + 1), .0495), at(k + 1, .680, .0450), at(k, .680, .0450)], GOLD if k % 2 else gold2)
        fold = lambda i: .0420 - (.0025 if i % 2 else 0)
        m.face([at(k, .680, .0450), at(k + 1, .680, .0450), at(k + 1, .775, fold(k + 1)), at(k, .775, fold(k))], gold2 if k % 2 else GOLD)
    m.turned((0, 0, 0), [(.775, .0420, GOLD), (.785, .0440, WINE), (.797, .0440, GOLD), (.806, .0370, GOLD), (.820, .0350, GOLD), (.830, .0375, HOT), (.840, .0350, GOLD), (.840, .0270, GOLD), (.740, .0270, INK), (.740, 0, INK)], n)


def champ_cork():
    """Verschluss, Ursprung Unterseite. Die unteren .03 stecken im Hals, im geschlossenen Kanister sitzt er also auf (0, .81, 0)."""
    m, n = Fine("champCork", .02), 12
    cork, dark = rgb(222, 178, 120), rgb(186, 134, 82)
    m.turned((0, 0, 0), [(0, 0, dark), (0, .0235, cork), (.031, .0250, cork), (.036, .0390, cork), (.056, .0430, dark), (.064, .0430, GOLD)], n)
    rib = lambda k: .050 if k % 2 else .0445
    at = lambda k, y, r: (r * math.cos(TAU * k / n), y, r * math.sin(TAU * k / n))
    for k in range(n):  # geriffelter Tankdeckel
        m.face([at(k, .062, rib(k)), at(k + 1, .062, rib(k + 1)), at(k + 1, .088, rib(k + 1)), at(k, .088, rib(k))], GOLD if k % 2 else mix(GOLD, WHITE, .3))
    m.turned((0, 0, 0), [(.088, .047, GOLD), (.094, .030, HOT), (.100, .022, VELVET), (.100, 0, VELVET)], n)
    for k in range(4):  # Drahtkorb
        a = TAU * (k + .5) / 4
        e, u = Vector((math.cos(a), 0, math.sin(a))), Vector((-math.sin(a), 0, math.cos(a))) * .0025
        line = [e * .027 + Vector((0, .030, 0)), e * .042 + Vector((0, .034, 0)), e * .0465 + Vector((0, .060, 0))]
        for p, q in zip(line, line[1:]):
            m.face([p - u, p + u, q + u, q - u], CHROME)


def champ_foam():
    """Schaumfontaene, Ursprung Muendung, y genau 0 bis 1, Radius .04 unten, .26 oben."""
    m, n = Plain("champFoam", 0.0), 10
    rows = [(0, .040, 0), (.12, .068, .55), (.20, .058, .1), (.32, .105, .65), (.40, .090, .2), (.52, .160, .75), (.60, .145, .35), (.72, .235, .85), (.82, .245, .6), (.91, .190, 1), (.97, .110, .9), (1.0, 0, 1)]
    raw = {}
    for j, (y, r, _) in enumerate(rows):
        for k in range(n):
            a = TAU * (k + .5 * (j % 2)) / n
            q = r * (1 if j == 0 else .80 + .34 * noise_at(k + 11 * j, 5))
            raw[j, k] = Vector((q * math.cos(a), y + (.035 * (noise_at(k + 7 * j, 9) - .5) if 0 < j < len(rows) - 2 else 0), q * math.sin(a)))
    grow_ = .26 / max(math.hypot(p.x, p.z) for p in raw.values())
    at = lambda j, k: Vector((raw[j, k % n].x * (grow_ if j else 1), raw[j, k % n].y, raw[j, k % n].z * (grow_ if j else 1)))
    def tone(j, k):
        v = rows[j][2] + .9 * (noise_at(k % n + 11 * j, 5) - .5)
        return mix(rgb(238, 150, 46), rgb(255, 242, 210), min(1, max(0, v)))
    for j in range(len(rows) - 1):
        for k in range(n):
            a, b, c, d = (j, k), (j, k + 1), (j + 1, k + 1), (j + 1, k)
            for tri in ([a, b, c], [a, c, d]) if j % 2 else ([a, b, d], [b, c, d]):
                if j == len(rows) - 2 and sum(q[0] == j + 1 for q in tri) > 1:
                    continue
                m.face([at(*q) for q in tri], [tone(*q) for q in tri])
    for y, a, r, far in ((.36, .6, .036, .13), (.55, 3.3, .044, .20)):  # Flocken, die seitlich abgehen
        m.ball((far * math.cos(a), y, far * math.sin(a)), r, lambda d: mix(rgb(250, 196, 96), rgb(255, 244, 214), .5 + .5 * d.y), 5, 4)


def champ_blob():
    m, rng = Plain("champBlob", 0.0), random.Random(3)
    m.ball((0, 0, 0), .12, (1, 1, 1), 6, 5)
    push, r = {}, .12 / .98
    for i, (points, _) in enumerate(m.faces):
        new = []
        for p in points:
            key = tuple(round(v, 4) for v in p)
            push.setdefault(key, rng.choice((1.0, .98, .90, .82)))
            new.append(p * push[key] * (r / .12))
        m.faces[i] = (new, [mix(rgb(250, 190, 84), rgb(255, 246, 220), min(1, max(0, .5 + p.y * 5))) for p in new])


def champ_bucket():
    """Kuehler aus einer goldenen Felge: Radius .32, Hoehe .40. Loch x +-.23, z +-.12, Boden y .10 fuer champCan."""
    m, n = Fine("champBucket", .05), LOW_POLY(22, 8)
    if FAR:
        m.turned((0, 0, 0), [(0, .25, DEEPGOLD), (.05, .30, GOLD), (.09, .275, GOLD), (.34, .295, GOLD), (.40, .32, GOLD), (.38, .285, DEEPGOLD), (.28, .280, DEEPGOLD)], n)
    else:
        m.turned((0, 0, 0), [(0, 0, DEEPGOLD), (0, .250, GOLD), (.015, .295, GOLD), (.055, .302, GOLD), (.072, .278, DEEPGOLD), (.300, .287, GOLD), (.322, .290, DEEPGOLD), (.342, .318, GOLD), (.385, .320, HOT), (.400, .312, GOLD), (.395, .292, GOLD), (.270, .281, DEEPGOLD)], n)
        for k in range(10):  # Speichen als Rippen, dazwischen Fenster in Weinrot
            a, b = TAU * k / 10, TAU * (k + .5) / 10
            e, u = Vector((math.cos(a), 0, math.sin(a))), Vector((-math.sin(a), 0, math.cos(a)))
            lo, hi, h = e * .276 + Vector((0, .075, 0)), e * .286 + Vector((0, .318, 0)), e * .020
            m.face([lo - u * .020 + h, lo + u * .020 + h, hi + u * .034 + h, hi - u * .034 + h], GOLD)
            for s in SIDES:
                m.face([lo + u * s * .020 + h, hi + u * s * .034 + h, hi + u * s * .042, lo + u * s * .028], DEEPGOLD)
            f, v = Vector((math.cos(b), 0, math.sin(b))), Vector((-math.sin(b), 0, math.cos(b)))
            m.face([f * .2825 + v * .030 + Vector((0, .100, 0)), f * .2825 - v * .030 + Vector((0, .100, 0)), f * .2905 - v * .038 + Vector((0, .285, 0)), f * .2905 + v * .038 + Vector((0, .285, 0))], VELVET)
            m.ball(f * .311 + Vector((0, .365, 0)), .012, HOT, 4, 3)  # Radmuttern
    # Eis mit Loch fuer den Kanister
    y, far = .28, .2805
    hang(m, [p for p in paint([box2(-.3, -.3, .3, .3, None), dot(0, 0, far, ICE_, n), box2(-.23, -.12, .23, .12, None)], (-.3, -.3, .3, .3)) if p[1] is not None], lambda u, v: (u, y, v))
    hole = [(-.23, -.12), (.23, -.12), (.23, .12), (-.23, .12)]
    for k in range(4):
        a, b = hole[k], hole[(k + 1) % 4]
        m.face([(a[0], .10, a[1]), (b[0], .10, b[1]), (b[0], y, b[1]), (a[0], y, a[1])], [mix(ICE_, NIGHT, .5)] * 2 + [ICE_] * 2)
    m.face([(a, .10, b) for a, b in hole], DEEPGOLD)
    spots = ((-.145, .178, .3), (-.050, .205, .9), (.050, .195, .2), (.140, .180, 1.1), (-.145, -.178, .7), (-.045, -.20, .1), (.060, -.205, .8), (.145, -.176, .4)) if not FAR else ((-.10, .19, .3), (.12, -.19, .8))
    for i, (x, z, a) in enumerate(spots):
        first, h = len(m.faces), .036 if i % 2 else .041
        m.box((0, 0, 0), (2 * h, 2 * h, 2 * h), ICE_)
        for j in range(first, len(m.faces)):
            m.faces[j] = (m.faces[j][0], mix(ICE_, WHITE, (.1, .9, .35, .7, .2, .6)[j % 6]))
        place(m, first, (x, y + .030 + .012 * (i % 3), z), Matrix.Rotation(a, 3, "Y") @ Matrix.Rotation(.5 - .25 * (i % 4), 3, "X"))


def plan8(a, d, c):
    return [(a - c, -d), (a, c - d), (a, d - c), (a - c, d), (c - a, d), (-a, d - c), (-a, c - d), (c - a, -d)]


def vessel(m, rows, c=.018):
    """Kristallgefaess aus Achteck-Umrissen: rows = (y, a, d, Farbe)."""
    rings = [[(x, y, z) for x, z in plan8(a, d, min(c, d * .5))] for y, a, d, _ in rows]
    for p, q, low in zip(rings, rings[1:], rows):
        for k in range(len(p)):
            j = (k + 1) % len(p)
            tone = low[3]
            m.face([p[k], p[j], q[j], q[k]], mix(tone, WHITE, .22 * (k % 2)))
    return rings


def glass_(m):
    """Krug: kleiner Kristallkanister, .20 hoch."""
    rings = vessel(m, [(0, .070, .036, CRYSTAL), (.010, .080, .045, CRYSTAL), (.026, .080, .045, amber(.35)), (.140, .080, .045, mix(CRYSTAL, WHITE, .5)), (.158, .080, .045, CRYSTAL), (.182, .062, .037, WHITE), (.200, .062, .037, WHITE), (.200, .053, .029, CRYSTAL), (.156, .062, .032, AMBER)])
    m.face(rings[0], CRYSTAL)
    m.face(rings[-1], AMBER)
    for s in SIDES:
        cross(m, (0, .083), .055, .046, .009, .045, s, CRYSTAL, .004)
    pipe(m, [(.076, .145, 0), (.118, .142, 0), (.124, .080, 0), (.108, .034, 0), (.077, .034, 0)], .010, CRYSTAL, 5, False)


def flute_(m, less=False):
    """Sektglas: Miniaturkanister auf Stiel und Fuss, .30 hoch."""
    n = 7 if less else 10
    m.turned((0, 0, 0), [(0, .055, CRYSTAL), (.007, .052, WHITE), (.016, .012, CRYSTAL), (.100, .007, CRYSTAL)], n)
    rings = vessel(m, [(.100, .012, .010, GOLD), (.116, .045, .030, amber(.25)), (.240, .045, .030, mix(CRYSTAL, WHITE, .5)), (.256, .045, .030, CRYSTAL), (.274, .034, .024, WHITE), (.300, .034, .024, WHITE), (.300, .028, .018, CRYSTAL), (.254, .034, .020, AMBER)], .012)
    m.face(rings[-1], AMBER)
    for s in SIDES:
        cross(m, (0, .178), .030, .046, .006, .030, s, CRYSTAL, .003)
    if not less:
        m.face([(.055 * math.cos(TAU * k / n), 0, .055 * math.sin(TAU * k / n)) for k in range(n)], CRYSTAL)


def mini_(m, coat=None, less=False):
    """Trinkkanister .16 breit, .22 hoch samt Griff, .07 tief, Trinkhalm bis .28."""
    high, low = coat or (CAN_RED, CAN_RED_LOW)
    outline = [(-.080, 0), (.080, 0), (.080, .120), (.040, .165), (-.080, .165)]
    slab_(m, outline, .035, .008, lambda x, y: mix(low, high, y / .165), GOLD)
    for s in SIDES:
        cross(m, (-.006, .074), .050, .050, .009, .035, s, GOLD, .005)
    pipe(m, [(-.064, .160, 0), (-.056, .210, 0), (.006, .210, 0), (.014, .160, 0)], .0095, GOLD, 4, False)
    if less:
        return
    d = Vector((.045, .040, 0)).normalized()
    e = Vector((.061, .1425, 0))
    pipe(m, [e - d * .01, e + d * .024], .015, GOLD, 6)
    pipe(m, [e, e + d * .03 + Vector((0, .01, 0)), (.070, .255, 0), (.040, .276, 0)], .0055, [WHITE, CARPET, WHITE, CARPET], 4)


def can_glass():
    glass_(Fine("canGlass", .03))


def can_flute():
    flute_(Fine("canFlute", .03))


def can_mini():
    mini_(Fine("canMini", .03))


def can_tray():
    """Goldtablett Radius .38, Ursprung Unterseite, Standflaeche y .012."""
    m, n = Fine("canTray", .05), LOW_POLY(20, 10)
    if FAR:
        m.turned((0, 0, 0), [(0, .33, DEEPGOLD), (.035, .38, GOLD), (.012, .34, GOLD), (.012, 0, GOLD)], n)
    else:
        m.turned((0, 0, 0), [(0, 0, DEEPGOLD), (0, .33, GOLD), (.032, .38, HOT), (.036, .372, GOLD), (.012, .335, GOLD)], n)
        m.face([(.335 * math.cos(TAU * k / n), .012, .335 * math.sin(TAU * k / n)) for k in range(n)], mix(GOLD, WINE, .25))
    gold = (rgb(244, 190, 84), rgb(188, 118, 40))
    for k, (kind, x, z, turn) in enumerate((("glass", -.17, .15, 20), ("flute", .02, .21, 0), ("mini", .19, .13, -30), ("glass", .18, -.13, 200), ("flute", 0, -.06, 40), ("mini", -.17, -.14, 150))):
        first = len(m.faces)
        if FAR:
            tone = {"glass": amber(.5), "flute": amber(.7), "mini": CAN_RED if k < 3 else gold[0]}[kind]
            a, d, y0, y1 = {"glass": (.08, .045, 0, .2), "flute": (.045, .03, .1, .3), "mini": (.08, .035, 0, .17)}[kind]
            ring = [(-a, -d), (a, -d), (a, d), (-a, d)]
            m.prism(ring, [(x_ * .8, z_ * .8) for x_, z_ in ring], y0, y1, tone, mix(tone, WHITE, .3), WHITE if kind != "mini" else GOLD)
            if kind == "flute":
                m.turned((0, 0, 0), [(0, .05, CRYSTAL), (.1, .01, CRYSTAL)], 3)
            else:
                pipe(m, [(a, y1 * .8, 0), (a + .04, y1 * .5, 0), (a, y1 * .2, 0)] if kind == "glass" else [(-.06, .17, 0), (0, .22, 0), (.02, .17, 0)], .010, GOLD, 3, False)
        elif kind == "glass":
            glass_(m)
        elif kind == "flute":
            flute_(m, True)
        else:
            mini_(m, None if k < 3 else gold)
        place(m, first, (x, .012, z), turn_y(turn))


# ================================================================ B Rich Girl

def rich_girl():
    """Karosserie ohne Raeder (girlWheel auf (+-.775, .33, 1.02 und -1.04)). Blickt hochnaesig: linke Braue hoch, Mund einseitig."""
    car = auto("richGirl", .09)
    wells = [(1.02, .375), (-1.04, .375)]
    def body(z, h, side, y):
        if h < .11 and z > 1.25:
            return HOTPINK_DEEP  # dunkel saehe es wie ein grinsender Mund aus
        if h < .11 or abs(side) > .72 and any(math.hypot(y - .33, z - c) < r or y < .36 and abs(z - c) < .34 for c, r in wells):
            return COAL
        return HOTPINK_LIGHT if h > .84 else HOTPINK
    shell(car, [(-1.66, .40, .76, .40, .30), (-1.38, .30, .97, .64, .52), (-.70, .26, 1.05, .79, .70), (0, .26, 1.07, .81, .73), (.70, .27, 1.05, .79, .68), (1.22, .32, 1.00, .70, .54), (1.58, .42, .84, .50, .36)], body, 42, .54, .115)
    shell(car, [(-1.28, .94, 1.08, .54, .40), (-.98, .96, 1.36, .65, .46), (-.42, .96, 1.53, .70, .50), (.18, .96, 1.53, .70, .50), (.64, .96, 1.33, .67, .50), (.94, .94, 1.08, .58, .45)],
          house_paint(HOTPINK_LIGHT, .80, ((-1.3, -.84), (-.20, -.10), (.36, .46)), .44, -.90), 36, .50, .09)
    for s in SIDES:
        # Lampenhauben: glatte Stirn ueber jedem Auge, darauf sitzen die Brauen
        shell(car, [(1.08, .82, 1.00, .14, .10), (1.24, .80, 1.12, .23, .18), (1.38, .80, 1.160, .250, .205), (1.49, .82, 1.145, .248, .200)], lambda z, h, side, y: HOTPINK_LIGHT if h > .90 else HOTPINK, 24, .62, .08, lambda z: s * .545)
        for z in (1.02, -1.04):
            if FAR:
                guard(car, s * .775, .33, z, .385, .155, HOTPINK, ROSEGOLD, 4)
            else:  # vorne bis unter die Achse gezogen, damit beim Anheben nichts offen steht
                low = .55 if z > 0 else .25
                arch(car, s * .775, .33, z, .385, .155, HOTPINK_LIGHT, ROSEGOLD, -low, PI + low, steps=17)
        car.ball((s * .46, .70, -1.66), (.085, .11, .05), EMBER, LOW_POLY(9, 5), LOW_POLY(6, 4))
        # Haarstraehnen neben der Scheibe, die Sicht nach vorne bleibt frei
        for (path, r) in ((((.26, 1.550, .16), (.46, 1.535, .30), (.620, 1.420, .42), (.720, 1.270, .52), (.830, 1.130, .55), (.880, .990, .50), (.845, .880, .54), (.875, .790, .60), (.840, .765, .66)), .074),
                          (((.30, 1.555, .02), (.52, 1.525, .14), (.690, 1.380, .24), (.790, 1.220, .30), (.865, 1.060, .28), (.870, .930, .20), (.850, .840, .24), (.870, .770, .32)), .070),
                          (((.30, 1.555, -.14), (.52, 1.510, -.06), (.680, 1.350, .02), (.760, 1.190, .06), (.830, 1.050, .02), (.865, .920, -.05), (.850, .835, .02)), .060)):
            line = [(s * x, y, z) for x, y, z in path]
            tones = [mix(BLOND_DARK, BLOND, min(1, .3 + .25 * k)) if k < 3 else mix(BLOND, BLOND_LIGHT, (k % 3) / 2) for k in range(len(line))]
            if FAR:
                pipe(car, line[1:7:2] + line[-1:], [r * .9, r * 1.1, r, .01], BLOND, 4, False, .7, (0, 0, 1))
            else:
                pipe(car, smooth_line(line, 2), [r * q for q in swell(2 * len(line) - 1)], spread(tones), 9, True, .72, (0, 0, 1))
        # Spiegel mit Perlenohrring
        rod(car, [(s * .60, 1.02, .80), (s * .70, 1.085, .84), (s * .80, 1.10, .86)], .014, ROSEGOLD, 5)
        car.ball((s * .85, 1.115, .86), (.068, .066, .040), HOTPINK_LIGHT if FAR else ROSEGOLD, LOW_POLY(12, 5), LOW_POLY(8, 3))
        car.ball((s * .87, .965, .86), .048, PEARL, LOW_POLY(12, 5), LOW_POLY(8, 3))
        if FAR:
            continue
        car.tube([(s * .865, 1.06, .86), (s * .87, 1.00, .86)], .007, GOLD, 5)
        car.raw([(s * .85 - .050, 1.085, .903), (s * .85 + .050, 1.085, .903), (s * .85 + .050, 1.145, .903), (s * .85 - .050, 1.145, .903)], SHINE_GLASS)
        car.lathe((s * .46, .70, -1.63), (0, 0, -1), [(-.02, .125, ROSEGOLD), (.02, .125, ROSEGOLD), (.02, .09, ROSEGOLD)], 14)
        car.handle(s * .80, .93, -.14, ROSEGOLD)
        # Sockel der Wischer, das Gelenk (girlJoint) setzt das Spiel genau auf WIPER
        x, y, z = WIPER
        car.lathe((s * x, y, z), (0, 1, 0), [(-.090, .058, GOLD), (-.052, .054, GOLD), (-.046, .036, HOT), (-.026, .030, GOLD), (-.018, .018, GOLD), (-.018, 0, GOLD)], 12)
    pot(car, "richGirl", HOTPINK_LIGHT, GOLD, 22)
    for way, z in ((1, 1.72), (-1, -1.69)):
        rod(car, [(-.62, .335, z - way * .17), (-.35, .345, z - way * .02), (0, .350, z + way * .02), (.35, .345, z - way * .02), (.62, .335, z - way * .17)], .036, ROSEGOLD, 8)
    # Scheitel auf dem Dach: daran setzen Straehnen und girlHair an
    def crown_hair(z, h, side, y):
        return mix(BLOND_DARK, BLOND, .25) if abs(side) < .06 else (BLOND, BLOND_LIGHT, mix(BLOND, BLOND_DARK, .35))[int(abs(side) * 9) % 3]
    shell(car, [(-.86, 1.24, 1.415, .60, .36), (-.55, 1.33, 1.560, .625, .410), (-.20, 1.36, 1.582, .630, .430), (.12, 1.38, 1.580, .625, .420), (.33, 1.42, 1.540, .560, .380)], crown_hair, 26, .55, .10)
    mouth(car)
    tiara(car)
    skin_ = Stuck(car)
    # Brauen: schmal, die linke (-x) deutlich hoeher und geschwungen, die rechte fast gerade und abschaetzig tief
    for s, shape in ((1, ((.37, 1.036), (.44, 1.056), (.54, 1.070), (.64, 1.074), (.72, 1.062))), (-1, ((.36, 1.068), (.42, 1.104), (.51, 1.131), (.62, 1.126), (.725, 1.074)))):
        line = [skin_.on((s * x, y, 4), (0, 0, -1), .004 if not FAR else .02) for x, y in shape]
        if FAR:
            for a, b in zip(line[::2], line[2::2]):
                car.always.append(([a - Vector((0, .014, 0)), b - Vector((0, .014, 0)), b + Vector((0, .014, 0)), a + Vector((0, .014, 0))], rgb(104, 58, 40)))
        else:
            pipe(car, smooth_line(line, 2), [.012, .018, .021, .021, .019, .017, .014, .010, .005], rgb(92, 48, 36), 6, True, .6)
        skin_.spot((s * .315, .575, 4), (0, 0, -1), .062, rgb(255, 132, 176), 12, .006, .72)  # Rouge
    if FAR:
        return car
    skin_.spot((-.215, .520, 4), (0, 0, -1), .014, INK, 7, .008)  # Schoenheitsfleck
    # Strassleiste, Haubenkante, Herz aus Steinen
    for s in SIDES:
        for k in range(17):
            z = -.90 + 1.62 * k / 16
            if abs(z + 1.04) > .44 and abs(z - 1.02) > .44:
                p = skin_.on((s * 4, .70, z), (-s, 0, 0), .004)
                gem(car, p, (s, .1, 0), .019, WHITE if k % 2 else ROSE_LIGHT)
        line = [skin_.on((s * 4, .655, -.56 + 1.10 * k / 8), (-s, 0, 0), .006) for k in range(9)]
        pipe(car, line, .011, ROSEGOLD, 5)
    tailpipe(car, "richGirl", (-.36, .29, -1.74), .040, ROSEGOLD)
    return car


def smooth_line(line, parts):
    """Catmull-Rom durch die Punkte."""
    line, out = [Vector(p) for p in line], []
    for i in range(len(line) - 1):
        a, b, c, d = line[max(i - 1, 0)], line[i], line[i + 1], line[min(i + 2, len(line) - 1)]
        for j in range(parts):
            t = j / parts
            out.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return out + [line[-1]]


def swell(n):
    """Dicke einer Locke: rasch voll, leichte Wellen, am Ende spitz."""
    return [min(1, .55 + 2.2 * k / (n - 1)) * (1 + .12 * math.sin(2.1 * k)) * (1 - .82 * max(0, (k / (n - 1) - .72) / .28) ** 1.4) for k in range(n)]


def spread(tones):
    out = []
    for a, b in zip(tones, tones[1:]):
        out += [a, mix(a, b, .5)]
    return out + [tones[-1]]


def mouth(car):
    """Geschlossen, schmal, links flach, rechts (+x) ein knapp hochgezogener Winkel."""
    w, y0, z0 = .150, .548, 1.668
    lift = lambda q: -.016 * max(0, -q) ** 2 + .060 * max(0, q) ** 2
    at = lambda q, v, out=0.0: Vector((q * w + .012, y0 + lift(q) + v, z0 - .075 * (q * w / .18) ** 2 + out))
    if FAR:
        car.always += [([at(-1, 0, .03), at(-.4, .030, .03), at(0, .022, .03), at(.4, .030, .03), at(1, 0, .03)], GLOSS), ([at(-1, 0, .03), at(1, 0, .03), at(.4, -.034, .03), at(-.4, -.034, .03)], mix(GLOSS, WHITE, .2))]
        return
    qs = (-1, -.75, -.5, -.25, 0, .25, .5, .75, 1)
    pipe(car, [at(q, v) for q, v in zip(qs, (.002, .012, .019, .024, .016, .024, .019, .012, .002))], [.005, .013, .018, .021, .017, .021, .018, .013, .005], GLOSS, 8)
    pipe(car, [at(q, v, .002) for q, v in zip(qs, (-.002, -.014, -.022, -.027, -.029, -.027, -.022, -.014, -.002))], [.005, .015, .022, .026, .027, .026, .022, .015, .005], mix(GLOSS, WHITE, .12), 8)
    pipe(car, [at(q, -.003, .017 - .012 * abs(q) ** 3) for q in qs], [.003, .005, .006, .006, .006, .006, .006, .006, .006], rgb(122, 10, 62), 5)  # Mundspalt
    pipe(car, [at(1.0, .002, .002), at(1.10, .012, 0), at(1.14, .030, -.004)], [.006, .006, .002], rgb(122, 10, 62), 5)  # Grube am rechten Winkel
    for q0, q1, v in ((-.42, .10, -.018), (-.34, -.14, .034)):  # Glanz
        a, b = at(q0, v, .024), at(q1, v, .026)
        car.always.append(([a, b, b + Vector((-.006, .007, -.001)), a + Vector((.008, .006, -.001))], WHITE))


def tiara(car):
    """Kleines Diadem an der Dachkante, hoechster Punkt y 1.65."""
    at = lambda q, h: Vector((.300 * q, 1.532 - .030 * q * q + h, .330 - .140 * q * q))
    n = LOW_POLY(12, 4)
    if FAR:
        for k in range(3):
            q = -.66 + .66 * k
            car.always.append(([at(q - .30, 0), at(q + .30, 0), at(q, .115 if k == 1 else .08)], GOLD))
        return
    pipe(car, [at(-1 + 2 * k / n, 0) for k in range(n + 1)], .013, GOLD, 6)
    for k, high in enumerate((.045, .066, .088, .108, .088, .066, .045)):
        q = (k - 3) * .285
        tip = at(q, high - .004)
        for e in SIDES:
            pipe(car, [at(q + e * .135, .005), tip], [.007, .005], GOLD, 5)
        car.ball(tip, .010 if k != 3 else .0135, PEARL, 7, 5)
        gem(car, at(q, high * .42) + Vector((0, 0, .004)), (0, .2, 1), .013 if k != 3 else .021, NEON if k == 3 else WHITE, 6)
        gem(car, at(q, high * .42) - Vector((0, 0, .002)), (0, .2, -1), .013 if k != 3 else .021, NEON if k == 3 else WHITE, 6)


def girl_hair():
    """Lockenmaehne, Ursprung am Dachansatz (HAIR_AT im Wagen). Der Ansatz ist eine Kugel um den Ursprung: Beim Schwingen bleibt er dicht."""
    m = Fine("girlHair", .06)
    seg, parts = LOW_POLY(7, 4), LOW_POLY(2, 1)
    # Ansatz
    m.ball((0, -.035, 0), (.330, .140, .210), lambda d: BLOND if d.y > .2 else BLOND_DARK, LOW_POLY(14, 7), LOW_POLY(8, 3))
    # Rueckenlinie: z, y. Liegt ueber Dachkante und Heck
    spine = [(-.10, .035), (-.36, -.015), (-.62, -.145), (-.86, -.330), (-1.08, -.480), (-1.26, -.610), (-1.39, -.730), (-1.44, -.800)]
    wide = [.20, .30, .38, .44, .49, .52, .53, .50]
    # Unterlage: schliesst die Fugen zwischen den Locken
    if not FAR:
        at = lambda i, j: Vector((wide[i] * .92 * (-1 + j / 3), spine[i][1] - .030 - .05 * abs(-1 + j / 3) ** 2, spine[i][0]))
        for i in range(6):
            for j in range(6):
                m.face([at(i, j), at(i, j + 1), at(i + 1, j + 1), at(i + 1, j)], mix(BLOND_DARK, BLOND, .25 + .05 * i))
    locks_ = ((-1.0, -.055, .9, 0), (-.68, -.02, 1.05, 1), (-.34, .012, 1.0, 2), (0, .022, 1.1, 3), (.34, .012, 1.0, 4), (.68, -.02, 1.05, 5), (1.0, -.055, .9, 6)) if not FAR else ((-.85, -.03, 1.5, 0), (-.30, .01, 1.5, 2), (.30, .01, 1.5, 4), (.85, -.03, 1.5, 6))
    for u, up, fat, seed in locks_:
        count = len(spine) - (1 if seed % 3 == 1 else 0)
        line, tones = [], []
        for i in range(count):
            z, y = spine[i]
            sway = .035 * (i / 7 + .3) * math.sin(1.9 * i + 1.7 * seed)
            line.append((u * wide[i] * (.94 if abs(u) > .9 else 1) + sway, y + up + .020 * math.cos(1.9 * i + 1.7 * seed) - .03 * (u * u) * i / 7, z))
            tones.append(mix(mix(BLOND_DARK, BLOND, min(1, .35 + .2 * i)), BLOND_LIGHT, .5 + .5 * math.sin(1.9 * i + seed)) if i else BLOND_DARK)
        # Ringellocke am Ende
        c = Vector(line[-1])
        way = 1 if u >= 0 else -1
        for k in range(1, LOW_POLY(4, 2)):
            a = .9 * k if not FAR else 1.6 * k
            line.append(tuple(c + Vector((way * .055 * math.sin(a), -.026 * k if seed % 3 != 1 else -.022 * k, -.030 * (1 - math.cos(a)) - .004 * k))))
            tones.append(mix(BLOND, BLOND_LIGHT, k % 2))
        pts = smooth_line(line, parts) if not FAR else [Vector(p) for p in line[::2] + line[-1:]]
        r = [.088 * fat * q for q in swell(len(pts))]
        pipe(m, pts, r, spread(tones) if not FAR else tones[::2] + tones[-1:], seg, False, .62, (1, 0, 0))
    # Goldspange quer ueber dem Ansatz
    arc = [(.27 * q, .118 - .050 * q * q, -.115) for q in (-1, -.6, -.2, .2, .6, 1)]
    if FAR:
        for a, b in ((arc[0], arc[2]), (arc[2], arc[3]), (arc[3], arc[5])):
            m.face([a, b, (b[0], b[1] - .03, b[2] - .05), (a[0], a[1] - .03, a[2] - .05)], GOLD)
        return
    for dz, dy in ((0, 0), (-.060, -.016)):
        pipe(m, [(x, y + dy, z + dz) for x, y, z in arc], .012, GOLD, 5)
    for a, b in zip(arc, arc[1:]):
        m.face([a, b, (b[0], b[1] - .016, b[2] - .06), (a[0], a[1] - .016, a[2] - .06)], HOTPINK)
    for k in range(5):
        q = -.8 + .4 * k
        gem(m, (.27 * q, .125 - .050 * q * q, -.147), (0, 1, -.2), .020 if k != 2 else .028, WHITE, 6)


def girl_wheel():
    """Rad, Ursprung Nabe, Achse x, Aussenseite +x, Radius .33, Breite +-.125. Links um 180 Grad um y gedreht zeichnen."""
    m, r, w = Fine("girlWheel", .05), .33, .125
    if FAR:
        m.lathe((0, 0, 0), (1, 0, 0), [(-w, r * .9, RUBBER), (w * .5, r, RUBBER), (w, r * .86, WHITE), (w, r * .52, ROSEGOLD), (w, 0, HOT)], 9)
        m.face([(-w, r * .9 * math.cos(TAU * k / 9), r * .9 * math.sin(TAU * k / 9)) for k in range(9)], COAL)
        return
    n = 20
    m.lathe((0, 0, 0), (1, 0, 0), [(-.125, .285, RUBBER), (-.080, r, RUBBER), (.080, r, RUBBER), (.120, .295, WHITE), (.125, .215, WHITE), (.120, .190, ROSEGOLD), (.085, .172, DEEPGOLD), (.090, .060, ROSEGOLD)], n)
    m.lathe((0, 0, 0), (1, 0, 0), [(.088, .060, GOLD), (.120, .046, GOLD), (.125, 0, HOT)], 12)
    m.face([(-.125, .285 * math.cos(TAU * k / n), .285 * math.sin(TAU * k / n)) for k in range(n)], COAL)
    for k in range(6):  # Speichen als Strassblueten
        a = TAU * k / 6
        e, u = Vector((0, math.sin(a), math.cos(a))), Vector((0, math.cos(a), -math.sin(a)))
        mid = Vector((.112, 0, 0)) + e * .115
        ring = [mid - e * .060 - Vector((.018, 0, 0)), mid + u * .030 - Vector((.018, 0, 0)), mid + e * .062 - Vector((.018, 0, 0)), mid - u * .030 - Vector((.018, 0, 0))]
        for i in range(4):
            m.face([ring[i], ring[(i + 1) % 4], mid], (WHITE, ROSE_LIGHT, WHITE, GLOSS)[i])
    for k in range(12):
        a = TAU * (k + .5) / 12
        gem(m, (.1215, .203 * math.sin(a), .203 * math.cos(a)), (1, 0, 0), .011, WHITE, 4)


def girl_lid():
    """Oberlid nach lux_lid: Radien .208 / .217, Ursprung Augmitte, 0 Grad = halb gesenkt, +70 = zu. Lidschatten, Lidstrich, lange Wimpern."""
    m = Fine("girlLid", .035)
    ball = lambda r, t, p: Vector((r * math.cos(t), r * math.sin(t) * math.sin(p), r * math.sin(t) * math.cos(p)))
    shade, glitter, dark = rgb(214, 40, 128), rgb(255, 176, 206), rgb(36, 20, 38)
    if FAR:
        wide, cuts = 8, (0, 26, 60, 100, 150)
    else:
        wide, cuts = 20, (0, 9, 18, 28, 39, 52, 68, 88, 112, 150)
    tone = lambda j: mix(mix(shade, HOTPINK_DEEP, .35), glitter, min(1, j / 3.2)) if j < 4 else mix(glitter, HOTPINK_LIGHT, min(1, (j - 3) / 2))
    if FAR:
        tone = lambda j: (shade, glitter, HOTPINK_LIGHT, HOTPINK_LIGHT)[j]
    for r, steps in ((.217, cuts), (.208, (0, 40, 90, 150))) if not FAR else ((.217, cuts),):
        for i in range(wide):
            t0, t1 = PI * i / wide, PI * (i + 1) / wide
            for j, (p0, p1) in enumerate(zip(steps, steps[1:])):
                p0, p1 = math.radians(p0), math.radians(p1)
                quad = [ball(r, t0, p0), ball(r, t1, p0), ball(r, t1, p1), ball(r, t0, p1)]
                m.face(quad[1:] if i == 0 else quad[:3] if i == wide - 1 else quad, tone(j) if r > .21 else HOTPINK_DEEP)
    if not FAR:
        for p in (0, math.radians(150)):
            for i in range(wide):
                t0, t1 = PI * i / wide, PI * (i + 1) / wide
                m.face([ball(.208, t0, p), ball(.208, t1, p), ball(.217, t1, p), ball(.217, t0, p)][1 if i == 0 else 0:3 if i == wide - 1 else 4], dark)
        pipe(m, [ball(.220, PI * k / 14, .035) for k in range(1, 14)], [.006, .010, .012, .013, .0135, .014, .014, .014, .0135, .013, .012, .010, .006], dark, 6)
        pipe(m, [ball(.218, PI * k / 12, .62) for k in range(2, 11)], .0040, HOTPINK_DEEP, 4)  # Lidfalte
    else:
        for i in range(wide):
            a, b = (ball(.2185, PI * (i + k) / wide, 0) for k in (0, 1))
            m.face([a, b, b * 1.03 + Vector((0, .018, 0)), a * 1.03 + Vector((0, .018, 0))][1 if i == 0 else 0:3 if i == wide - 1 else 4], dark)
    # Wimpern: lang, nach aussen gefaechert, an beiden Enden gleich, damit ein Modell fuer beide Augen reicht
    count = LOW_POLY(11, 5)
    for k in range(count):
        q = -1 + 2 * k / (count - 1)
        t = PI / 2 - 1.08 * q
        root, long = ball(.219, t, .02), (.118 + .040 * abs(q) ** 1.5)
        out = Vector((.75 * q, 0, 1 - .35 * abs(q))).normalized()
        line = [root, root + out * long * .45 + Vector((0, .010, 0)), root + out * long * .85 + Vector((0, .048, 0)), root + out * long + Vector((0, .104, 0))]
        u = Vector((0, 1, 0)).cross(out).normalized()
        size = (.0135, .0115, .0075, 0)
        if FAR:
            m.face([line[0] - u * .018, line[0] + u * .018, line[2] + u * .008, line[2] - u * .008], dark)
            m.face([line[2] + u * .008, line[2] - u * .008, line[3]], dark)
            continue
        rows = [[p - u * s, p + Vector((0, .6, -.3)) * s, p + u * s, p - Vector((0, .6, -.3)) * s] for p, s in zip(line, size)]
        for a, b, s in zip(rows, rows[1:], size[1:]):
            for i in range(4):
                j = (i + 1) % 4
                m.face([a[i], a[j], b[j], b[i]] if s else [a[i], a[j], b[0]], dark)


def girl_wiper():
    """girlRod z 0 bis 1 (das Spiel streckt z), girlJoint, girlBlade entlang z, Ursprung Halter oben."""
    m, n = Plain("girlRod", 0.0), 6
    at = lambda k, r, z: (r * math.cos(TAU * k / n), r * math.sin(TAU * k / n), z)
    for (z0, r0), (z1, r1) in (((0, .020), (.55, .020)), ((.55, .020), (.56, .016)), ((.56, .016), (1, .016))):
        for k in range(n):
            m.face([at(k, r0, z0), at(k + 1, r0, z0), at(k + 1, r1, z1), at(k, r1, z1)], GOLD if r0 != r1 else mix(CHROME, WHITE, .5 * (k % 2)))
    m = Plain("girlJoint", 0.0)
    m.ball((0, 0, 0), .032, lambda d: mix(GOLD, WHITE, .35) if d.y > .3 else GOLD, 7, 5)
    m = Fine("girlBlade", .03)
    pipe(m, [(0, -.040, -.235), (0, -.018, -.12), (0, -.004, 0), (0, -.018, .12), (0, -.040, .235)], [.006, .009, .011, .009, .006], GOLD, 5)
    for s in SIDES:
        m.box((0, -.042, s * .235), (.026, .012, .060), GOLD)
    m.box((0, -.048, 0), (.016, .008, .620), ROSEGOLD)
    # Lippe: weich gerundet, am Rand schmal
    rows, n = [(-.050, .0075), (-.058, .0045), (-.064, .0055), (-.070, .0015)], 4
    for (y0, a), (y1, b) in zip(rows, rows[1:]):
        for s in SIDES:
            m.face([(s * a, y0, -.31), (s * a, y0, .31), (s * b, y1, .31), (s * b, y1, -.31)], GLOSS if y0 > -.06 else NEON)
    m.face([(-.0015, -.070, -.31), (.0015, -.070, -.31), (.0015, -.070, .31), (-.0015, -.070, .31)], NEON)
    for s in SIDES:
        m.face([(x, y, s * .31) for y, x in rows] + [(-x, y, s * .31) for y, x in reversed(rows)], GLOSS)


# ================================================================ C Augen des Motorrads

def wide_eyes():
    """Aufgerissen: bikeEyeWide und bikeIrisWide, Radien, Teilung und Ursprung wie bike_eye in build_planet.py."""
    on = lambda a, j, seg, r: Vector((r * math.sin(math.radians(a)) * math.cos(TAU * j / seg), r * math.sin(math.radians(a)) * math.sin(TAU * j / seg), r * math.cos(math.radians(a))))
    ball = Car("bikeEyeWide")
    rows = [(0, INK), (18, INK), (36, INK)] + [(a, WHITE) for a in (52, 68, 84, 102, 122, 146, 180)]
    for (a0, _), (a1, tone) in zip(rows, rows[1:]):
        for k in range(26):
            quad = [on(a0, k, 26, EYE), on(a0, k + 1, 26, EYE), on(a1, k + 1, 26, EYE), on(a1, k, 26, EYE)]
            ball.raw(quad[1:] if a0 == 0 else quad[:3] if a1 == 180 else quad, tone)
    for x, y, wide in ((-.052, .066, 12), (.048, -.048, 7)):
        n = Vector((x, y, math.sqrt(EYE * EYE - x * x - y * y))).normalized()
        u = n.cross(Vector((0, 1, 0))).normalized()
        w = n.cross(u)
        edge = [(n * math.cos(math.radians(wide)) + (u * math.cos(TAU * k / 12) + w * math.sin(TAU * k / 12)) * math.sin(math.radians(wide))) * .2055 for k in range(12)]
        for k in range(12):
            ball.raw([n * .2062, edge[k], edge[(k + 1) % 12]], WHITE)
    iris = Plain("bikeIrisWide", 0.0)
    rows = [(0, 0), (5.5, INK), (11, INK), (18, 1.0), (27, .86), (34, .70), (38, .42)]
    for (a0, _), (a1, tone) in zip(rows, rows[1:]):
        for k in range(26):
            quad = [on(a0, k, 26, .2025), on(a0, k + 1, 26, .2025), on(a1, k + 1, 26, .2025), on(a1, k, 26, .2025)]
            v = tone if isinstance(tone, tuple) else (tone * (.90 if k % 2 and a1 in (27, 34) else 1.0),) * 3
            iris.faces.append((quad[1:] if a0 == 0 else quad, v))


# ================================================================ D Deck

def strip(line, w, tone):
    """Ader: schmale Vierecke entlang line, in der Mitte am breitesten."""
    out, n = [], len(line) - 1
    for i in range(n):
        a, b = Vector(line[i]), Vector(line[i + 1])
        u = Vector((a.y - b.y, b.x - a.x)).normalized()
        p, q = w * (.15 + .85 * math.sin(PI * i / n)), w * (.15 + .85 * math.sin(PI * (i + 1) / n))
        out.append(([tuple(a - u * p), tuple(b - u * q), tuple(b + u * q), tuple(a + u * p)], tone))
    return out


def party_deck():
    """Partydeck 20 x 20 statt skyDeck: Oberkante y 0, Unterbau bis -2.2, Gelaender mit Luecke x +-2.5 bei z -9.86. Alle Muster in einer Ebene."""
    deck, rng = Plain("partyDeck", 0.0), random.Random(12)
    n = LOW_POLY(8, 1)
    shapes = tiles(-10, 10, -10, 10, n, n, NIGHTMARBLE, NIGHTMARBLE2)
    vein, pale = mix(GOLD, NIGHTMARBLE, .38), mix(MARBLE, NIGHTMARBLE, .74)
    def crack(p, a, steps, w, tone):  # Ader, die sich verzweigt und auslaeuft
        line = [tuple(p)]
        for i in range(steps):
            a += rng.uniform(-.55, .55)
            p = p + Vector((math.cos(a), math.sin(a))) * rng.uniform(.35, .85)
            line.append(tuple(p))
            if i in (2, 5) and steps > 6:
                crack(p, a + rng.choice((-.8, .8)), 3, w * .6, tone)
        shapes.extend(strip(line, w, tone))
    for k in range(LOW_POLY(9, 0)):
        a = .8 if k % 3 else 2.4
        crack(Vector((-8.8 + 15 * ((k * .618) % 1), -8.8 + 15 * ((k * .381 + .13) % 1))), a, 9, .045 if k % 2 else .032, vein if k % 2 else pale)
    # Randstreifen, Laeufer mit Goldkante, Rosette mit Pfeil zum Auge
    e = 9.55
    shapes += [box2(-10, -10, -e, 10, GOLD), box2(e, -10, 10, 10, GOLD), box2(-10, -10, 10, -e, GOLD), box2(-10, e, 10, 10, GOLD)]
    shapes += [box2(-1.2, -10, 1.2, -.6, GOLD), box2(-1.08, -10, 1.08, -.72, VELVET)]
    if not FAR:
        shapes += [box2(s * .93 - .025, -10, s * .93 + .025, -.72, GOLD) for s in SIDES]
    q = LOW_POLY(28, 10)
    shapes += [dot(0, 1, 1.3, GOLD, q), dot(0, 1, 1.18, NIGHT, q)]
    if not FAR:
        for k in range(12):  # Strahlen
            a = TAU * k / 12
            c, u = Vector((math.cos(a), math.sin(a))), Vector((-math.sin(a), math.cos(a)))
            shapes.append(([tuple(Vector((0, 1)) + p) for p in (c * .30 - u * .10, c * 1.12, c * .30 + u * .10)], GOLD if k % 3 == 0 else mix(GOLD, NIGHT, .45)))
        shapes += [dot(0, 1, .74, GOLD, 20), dot(0, 1, .68, VELVET, 20)]
    shapes += arrow_up(0, .48, 1.06, HOT, .20)
    lay(deck, shapes, (-10, -10, 10, 10), 0)
    edge = rect(0, 0, 10, 10)
    deck.prism(edge, edge, -.20, 0, GLOW, GLOW)
    deck.prism(rect(0, 0, 9.4, 9.4), edge, -.55, -.20, DEEPGOLD, GOLD)
    deck.prism(rect(0, 0, 4.5, 4.5), rect(0, 0, 9.4, 9.4), -2.2, -.55, PLUM, mix(PLUM, MARBLE, .3))
    deck.face([(x, -2.2, z) for x, z in rect(0, 0, 4.5, 4.5)], HOT)
    # Gelaender: gleiche Lage, Hoehe und Luecke wie skyDeck
    def rail(a, b):
        a, b = Vector((a[0], 0, a[1])), Vector((b[0], 0, b[1]))
        way = (b - a).normalized()
        u, parts = Vector((-way.z, 0, way.x)) * .05, max(1, round((b - a).length / LOW_POLY(2.5, 10)))
        up = lambda p, y: p + Vector((0, y, 0))
        if FAR:
            deck.face([up(a, .98), up(b, .98), up(b, 1.08), up(a, 1.08)], GOLD)
            deck.face([up(a, .08), up(b, .08), up(b, .46), up(a, .46)], mix(WINE, SHINE_GLASS, .45))
        else:
            for y0, y1, tone in ((.98, 1.08, GOLD), (.42, .48, AMBER)):
                for s in SIDES:
                    deck.face([up(a + u * s, y0), up(b + u * s, y0), up(b + u * s, y1), up(a + u * s, y1)], tone)
                deck.face([up(a - u, y1), up(b - u, y1), up(b + u, y1), up(a + u, y1)], tone)
            deck.face([up(a, .08), up(b, .08), up(b, .42), up(a, .42)], mix(WINE, SHINE_GLASS, .45))
        for k in range(parts + 1):
            p = a.lerp(b, k / parts)
            deck.block((p.x, .52, p.z), (.14, 1.04, .14), GOLD)
    e = 9.86
    for a, b in (((-2.5, -e), (-e, -e)), ((-e, -e), (-e, e)), ((-e, e), (e, e)), ((e, e), (e, -e)), ((e, -e), (2.5, -e))):
        rail(a, b)
    # Lichterkette auf Masten, vorne und hinten zwischen x -3 und 3 frei
    spans = []
    for s in SIDES:
        side = [(s * e, -e + 2 * e * k / 4) for k in range(5)]
        spans += list(zip(side, side[1:]))
        for w in SIDES:
            front = [(s * (3 + (e - 3) * k / 2), w * e) for k in range(3)]
            spans += list(zip(front, front[1:]))
    masts = {p for span in spans for p in span}
    for x, z in sorted(masts):
        if FAR:
            deck.face([(x - .05, 1.0, z), (x + .05, 1.0, z), (x + .05, HIGH_BULB, z), (x - .05, HIGH_BULB, z)], GOLD)
            deck.face([(x, 1.0, z - .05), (x, 1.0, z + .05), (x, HIGH_BULB, z + .05), (x, HIGH_BULB, z - .05)], GOLD)
            continue
        deck.turned((x, 0, z), [(1.04, .06, GOLD), (1.12, .035, GOLD), (HIGH_BULB - .10, .028, GOLD)], 5)
        deck.turned((x, HIGH_BULB - .10, z), [(0, .03, GOLD), (.04, .075, HOT), (.08, .06, HOT), (.10, 0, HOT)], 6)
    bulbs = LOW_POLY(8, 3)
    for i, (a, b) in enumerate(spans):
        a, b = Vector((a[0], 0, a[1])), Vector((b[0], 0, b[1]))
        sag = .50 * (b - a).length / 4.93
        at = lambda t: a.lerp(b, t) + Vector((0, HIGH_BULB - .09 - sag * 4 * t * (1 - t), 0))
        if not FAR:
            for k in range(bulbs):
                p, r = at(k / bulbs), at((k + 1) / bulbs)
                deck.face([p - Vector((0, .008, 0)), r - Vector((0, .008, 0)), r + Vector((0, .008, 0)), p + Vector((0, .008, 0))], BRASS)
        for k in range(bulbs):
            c, tone, r = at((k + .5) / bulbs) - Vector((0, .07, 0)), (HOT, AMBER, NEON)[(k + i) % 3], LOW_POLY(.062, .10)
            if FAR:
                deck.face([c + d for d in ((b - a).normalized() * r, Vector((0, r, 0)), (a - b).normalized() * r, Vector((0, -r, 0)))], tone)
                continue
            ring = [c + Vector((r * math.cos(TAU * j / 4), 0, r * math.sin(TAU * j / 4))) for j in range(4)]
            for j in range(4):
                deck.face([ring[j], ring[(j + 1) % 4], c + Vector((0, r * 1.1, 0))], tone)
                deck.face([ring[j], ring[(j + 1) % 4], c - Vector((0, r * 1.5, 0))], tone)


def shelf_can(m, c, a, h, d, tone, kind):
    """Vereinfachter Edelkanister fuers Regal, Schauseite +x."""
    first = len(m.faces)
    y1 = h * (.62 if kind else .70)
    outline = [(-a, 0), (a, 0), (a, y1 * .82), (a * .36, y1), (-a * .36, y1), (-a, y1 * .82)]
    if FAR:
        m.face([(x, y, d) for x, y in outline], tone)
        m.face([(-a * .2, y1, d), (a * .2, y1, d), (a * .2, h, d), (-a * .2, h, d)], GOLD)
        cross(m, (0, y1 * .42), a * .7, y1 * .30, .020, d, 1, GOLD, .006)
    else:
        m.face([(x, y, d) for x, y in outline], [mix(tone, INK, .5 * (1 - y / y1)) for _, y in outline])
        for k in range(1, 6):
            (x0, y0), (x1, y2) = outline[k], outline[(k + 1) % 6]
            m.face([(x0, y0, d), (x1, y2, d), (x1, y2, -d), (x0, y0, -d)], GOLD if k in (2, 4) else tone)
        cross(m, (0, y1 * .42), a * .70, y1 * .30, .014, d, 1, GOLD, .008)
        m.turned((0, 0, 0), [(y1, a * .32, GOLD), (y1 + .02, a * .22, GOLD if kind else tone), (h - .03, a * .16, GOLD), (h - .03, a * .26, HOT), (h, a * .24, GOLD), (h, 0, GOLD)], 6)
        if kind:
            for s in SIDES:
                pipe(m, [(s * a * .2, y1 + .03, 0), (s * a * .8, y1 + .02, 0), (s * a * .95, y1 * .75, 0)], .010, GOLD, 3, False)
    place(m, first, c, turn_y(90))


def party_bar():
    """Theke x 1.10 bis 1.45 (bei z 2.9 Rundplatte fuer champBucket), Regal x -1.50 bis -1.20, Gang frei. Gaeste stehen bei +x."""
    m = Fine("partyBar", .30)
    wood_, top = mix(WINE, INK, .45), mix(MARBLE, WHITE, .2)
    # Theke
    xa, xb, zz = 1.10, 1.45, 4.0
    m.block((1.265, .48, 0), (.25, .92, 2 * zz - .08), wood_)
    m.block((1.275, .975, 0), (.35, .05, 2 * zz), GOLD, top, True)
    m.block((1.275, .04, 0), (.31, .08, 2 * zz - .04), DEEPGOLD)
    x = 1.392
    if FAR:
        for k in range(12):
            z = -3.96 + .66 * k
            m.face([(x, .10, z), (x, .10, z + .46), (x, .93, z + .46), (x, .93, z)], GOLD)
            m.face([(x, .10, z + .46), (x, .10, z + .66), (x, .93, z + .66), (x, .93, z + .46)], AMBER)
    else:
        count = 36
        for k in range(count):  # Lamellen dreikantig, dazwischen Licht
            z0, step = -3.96 + 7.92 * k / count, 7.92 / count
            z1, z2 = z0 + step * .66, z0 + step
            mid = (z0 + z1) / 2
            m.face([(x, .09, z0), (x + .045, .09, mid), (x + .045, .94, mid), (x, .94, z0)], GOLD)
            m.face([(x + .045, .09, mid), (x, .09, z1), (x, .94, z1), (x + .045, .94, mid)], DEEPGOLD)
            m.face([(x, .09, z1), (x, .09, z2), (x, .94, z2), (x, .94, z1)], [EMBER, EMBER, AMBER, AMBER])
        pipe(m, [(1.475, .16, -3.9), (1.475, .16, 3.9)], .020, GOLD, 6)
        for k in range(5):
            pipe(m, [(1.40, .16, -3.6 + 1.8 * k), (1.475, .16, -3.6 + 1.8 * k)], .014, GOLD, 4, False)
    # Rundplatte fuer den Kuehler
    bx, by, bz = BUCKET_SPOT
    m.turned((bx, 0, bz), [(.90, .12, GOLD), (.945, .34, GOLD), (by - .002, .35, GOLD), (by, .345, top), (by, 0, top)] if not FAR else [(.95, .35, GOLD), (by, .35, top), (by, 0, top)], LOW_POLY(20, 7))
    # Regal: Unterschrank, hinterleuchtete Rueckwand, Boeden, Goldpfosten
    m.block((-1.35, .45, 0), (.30, .90, 2 * zz), wood_, top)
    m.face([(-1.50, 0, -zz), (-1.50, 0, zz), (-1.50, 2.9, zz), (-1.50, 2.9, -zz)], wood_)
    fields = LOW_POLY(8, 2)
    for k in range(fields):
        z0, z1 = -zz + 2 * zz * k / fields, -zz + 2 * zz * (k + 1) / fields
        glow = [mix(AMBER, EMBER, .55), mix(AMBER, EMBER, .15)]
        for j, (y0, y1) in enumerate(((.90, 1.50), (1.50, 2.10), (2.10, 2.70))):
            m.always.append(([Vector((-1.46, y0, z0)), Vector((-1.46, y0, z1)), Vector((-1.46, y1, z1)), Vector((-1.46, y1, z0))], mix(AMBER, EMBER, (.42, .30, .18)[j] + .08 * (k % 2))))
        if not FAR:
            m.face([(-1.198, .10, z0 + .06), (-1.198, .10, z1 - .06), (-1.198, .80, z1 - .06), (-1.198, .80, z0 + .06)], mix(NIGHT, INK, .3))
            m.ball((-1.19, .48, z1 - .14), .022, GOLD, 5, 3)
    for y in (1.50, 2.10):
        m.block((-1.34, y, 0), (.26, .03, 2 * zz), GOLD, None, True)
    for k in range(LOW_POLY(5, 3)):
        m.block((-1.34, 1.80, -zz + .04 + (2 * zz - .08) * k / LOW_POLY(4, 2)), (.28, 1.80, .08), GOLD)
    # Dachkante
    m.block((-1.35, 2.80, 0), (.30, .20, 2 * zz + .1), GOLD, mix(WINE, INK, .3), True)
    if not FAR:
        for k in range(20):
            m.ball((-1.19, 2.80, -3.8 + .4 * k), .032, HOT if k % 2 else AMBER, 5, 3)
        # Aufsatz: Zapfsaeule mit Krone im Medaillon, unter der Dachkante in der Mitte
        first = len(m.faces)
        m.lathe((0, 0, -.06), (0, 0, 1), [(0, .44, GOLD), (.05, .43, GOLD), (.055, .37, HOT), (.045, .36, VELVET_LOW), (.045, 0, VELVET_LOW)], 24)
        pump_badge(m, (0, 0), .32, -.012, 1)
        place(m, first, (-1.215, 1.80, 0), turn_y(90))
    tones = (VELVET, NIGHT, rgb(214, 158, 62), rgb(232, 222, 200), rgb(30, 104, 98), VELVET, rgb(84, 56, 112))
    spots = (-3.50, -2.95, -2.40, -1.30, 1.30, 2.40, 2.95, 3.50)
    for j, y in enumerate((.90, 1.515, 2.115)):
        for k, z in enumerate(spots):
            if (j, k) in ((0, 3), (1, 1), (1, 6), (2, 4)):  # Luecken, sonst stuende es wie im Lager
                continue
            big = (j + k) % 3 == 0
            shelf_can(m, (-1.33, y, z), .19 if big else .145, .56 if big else .47, .075, tones[(3 * j + 2 * k) % 7], (j + k) % 2)
    # Pyramide aus zehn Trinkkanistern bei z -2.8
    gold = (rgb(244, 190, 84), rgb(188, 118, 40))
    for row in range(4):
        for k in range(4 - row):
            first, tone = len(m.faces), None if (row + k) % 2 else gold
            if FAR:
                m.prism(rect(0, 0, .08, .035), rect(0, 0, .07, .035), 0, .19, tone[0] if tone else CAN_RED, tone[0] if tone else CAN_RED, GOLD)
            else:
                mini_(m, tone, True)
            place(m, first, (1.27, 1.0 + .2205 * row, -2.8 + .18 * (k - (3 - row) / 2)), turn_y(-90))


def party_floor():
    """Rahmen der Tanzflaeche 6.4 x 6.4, Masten bei (-3, 3) und (3, -3), Bogen mit Haken genau (0, 4.0, 0)."""
    m = Fine("partyFloor", .25)
    out, mid, inn = rect(0, 0, 3.2, 3.2), rect(0, 0, 3.16, 3.16), rect(0, 0, 3.0, 3.0)
    for k in range(4):
        a, b, c, d, e, f = out[k], out[(k + 1) % 4], mid[(k + 1) % 4], mid[k], inn[(k + 1) % 4], inn[k]
        m.face([(a[0], 0, a[1]), (b[0], 0, b[1]), (c[0], .030, c[1]), (d[0], .030, d[1])], GOLD)
        m.face([(f[0], .008, f[1]), (e[0], .008, e[1]), (e[0], .030, e[1]), (f[0], .030, f[1])], GOLD)
        cuts = LOW_POLY(11, 1)
        at = lambda ring0, ring1, t: (ring0[0] + (ring1[0] - ring0[0]) * t, .030, ring0[1] + (ring1[1] - ring0[1]) * t)
        for i in range(cuts):
            t, u = i / cuts, (i + 1) / cuts
            m.face([at(d, c, t), at(d, c, u), at(f, e, u), at(f, e, t)], GOLD if FAR or i % 2 == 0 else (HOT, NEON, AMBER)[(i // 2 + k) % 3])
    # Bogen in der Ebene der Diagonale
    d = Vector((1, 0, -1)).normalized()
    half_, n = 3 * math.sqrt(2), LOW_POLY(12, 4)
    def spot(t, drop=0.0):  # t von -1 bis 1
        return d * half_ * t + Vector((0, 3.05 + 1.33 * (1 - abs(t) ** 2.4) - drop, 0))
    for s in SIDES:
        foot = d * half_ * s
        if FAR:
            pipe(m, [foot, foot + Vector((0, 3.05, 0))], .07, GOLD, 4, False)
            continue
        m.turned(foot, [(0, .20, GOLD), (.05, .20, DEEPGOLD), (.09, .09, GOLD), (.30, .07, WINE), (2.90, .055, WINE), (2.94, .085, GOLD), (3.05, .070, GOLD)], 8)
        for k in range(2):  # Goldringe und Strahler
            m.turned(foot + Vector((0, 1.0 + .95 * k, 0)), [(0, .060, GOLD), (.03, .078, GOLD), (.06, .060, GOLD)], 8)
        aim = (Vector((0, .6, 0)) - spot(s * .86)).normalized()
        m.lathe(spot(s * .86) - Vector((0, .16, 0)), aim, [(-.10, .05, INK), (-.02, .085, INK), (.12, .11, GOLD), (.10, .09, NEON if s > 0 else CYAN), (.10, 0, NEON if s > 0 else CYAN)], 8)
    ts = [-1 + 2 * k / n for k in range(n + 1)]
    pipe(m, [spot(t) for t in ts], .045, GOLD, LOW_POLY(6, 3), False)
    if not FAR:
        low = [spot(t, .20 * (1 - t ** 6)) for t in ts]
        pipe(m, low, .025, WINE, 4, False)
        for k in range(1, n):  # Streben
            a, b = spot(ts[k]), low[k + 1] if k % 2 and k + 1 < n else low[k]
            pipe(m, [a, b], .014, GOLD, 3, False)
    top = spot(0).y
    pipe(m, [(0, top, 0), (0, 4.0, 0)], .020, GOLD, LOW_POLY(5, 3))


def party_tiles():
    for name, odd in (("partyTilesA", 0), ("partyTilesB", 1)):
        m = Plain(name, 0.0)
        for i in range(6):
            for j in range(6):
                if (i + j) % 2 == odd:
                    x, z = i - 3, j - 3
                    m.face([(x, .01, z), (x + 1, .01, z), (x + 1, .01, z + 1), (x, .01, z + 1)], (.9, .9, .9))


def party_ball():
    """Discokugel Radius .45, Ursprung Mitte, Stiel bis y .7. Am Haken (0, 4, 0) sitzt ihre Mitte also auf y 3.3."""
    m, rng = Plain("partyBall", 0.0), random.Random(7)
    rows, seg = LOW_POLY(12, 5), LOW_POLY(24, 9)
    silver = (rgb(236, 240, 246), rgb(176, 186, 202), rgb(118, 128, 152))
    at = lambda j, k: (.45 * math.sin(PI * j / rows) * math.cos(TAU * k / seg), .45 * math.cos(PI * j / rows), .45 * math.sin(PI * j / rows) * math.sin(TAU * k / seg))
    last = 0
    for j in range(rows):
        for k in range(seg):
            last = (last + rng.choice((1, 1, 2))) % 3
            quad = [at(j, k), at(j, k + 1), at(j + 1, k + 1), at(j + 1, k)]
            m.face(quad[1:] if j == 0 else quad[:3] if j == rows - 1 else quad, silver[last])
    if FAR:
        pipe(m, [(0, .44, 0), (0, .70, 0)], .03, GOLD, 3, False)
        return
    m.turned((0, 0, 0), [(.425, .13, GOLD), (.470, .11, GOLD), (.480, .030, GOLD), (.66, .022, GOLD), (.70, .035, GOLD), (.70, 0, GOLD)], 10)


def tyre_cone(m, c, r, n):
    """Lautsprecher aus Reifen und Felge, Schauseite -z."""
    c = Vector(c)
    if FAR:
        m.lathe(c, (0, 0, -1), [(0, r, RUBBER), (.05, r * .78, GOLD), (.02, 0, INK)], n)
        return
    m.lathe(c, (0, 0, -1), [(0, r, RUBBER), (.050, r * .96, RUBBER), (.060, r * .80, RUBBER), (.040, r * .70, GOLD), (-.005, r * .36, rgb(70, 66, 84)), (.020, r * .30, GOLD), (.034, 0, HOT)], n)


def party_desk():
    """DJ-Pult x +-1.3, z +-.35, Hoehe 1.05, Schauseite -z. Plattenteller (+-.6, 1.05, 0). Boxentuerme x +-(1.35 bis 1.9), Hoehe 1.9."""
    m = Fine("partyDesk", .12)
    dark = mix(NIGHT, INK, .35)
    m.block((0, .52, 0), (2.50, .96, .60), dark)
    m.block((0, 1.02, 0), (2.60, .06, .70), GOLD, mix(WINE, INK, .35), True)
    m.block((0, .05, 0), (2.56, .10, .66), GOLD)
    # Lichtbalken wie ein Equalizer
    bars = LOW_POLY(13, 7)
    for k in range(bars):
        x = -1.14 + 2.28 * k / (bars - 1)
        high = .30 + .46 * abs(math.sin(k * 1.9 + .6))
        w = .062 if not FAR else .11
        cuts = LOW_POLY(5, 1)
        for i in range(cuts):
            y0, y1 = .16 + high * i / cuts, .16 + high * (i + 1) / cuts - LOW_POLY(.022, 0)
            m.always.append(([Vector((a, b, -.306)) for a, b in ((x - w, y0), (x + w, y0), (x + w, y1), (x - w, y1))], (NEON, NEON, EMBER, AMBER, HOT)[i] if not FAR else (NEON, AMBER)[k % 2]))
    # Plattenteller aus Reifen und Felge
    for s in SIDES:
        c = (s * .6, 1.05, 0)
        if FAR:
            m.turned(c, [(0, .29, RUBBER), (.05, .27, RUBBER), (.055, .16, GOLD), (.055, 0, GOLD)], 8)
            continue
        m.turned(c, [(0, .30, GOLD), (.020, .30, GOLD), (.022, .285, RUBBER), (.052, .275, RUBBER), (.058, .235, rgb(66, 64, 82)), (.056, .185, CREAM), (.056, .155, GOLD), (.044, .145, DEEPGOLD), (.046, .050, GOLD), (.075, .030, HOT), (.075, 0, HOT)], 20)
        for k in range(5):  # Speichen
            a = TAU * k / 5 + .3
            e, u = Vector((math.cos(a), 0, math.sin(a))), Vector((-math.sin(a), 0, math.cos(a)))
            b = Vector(c) + Vector((0, .060, 0))
            m.face([b + e * .04 - u * .016, b + e * .04 + u * .016, b + e * .15 + u * .028, b + e * .15 - u * .028], CHROME)
        x = s * .6 + .285  # Tonarm als Zapfpistole
        pipe(m, [(x - .01, 1.05, .26), (x - .01, 1.135, .26), (x - .035, 1.145, .15), (x - .125, 1.125, .03), (x - .145, 1.110, -.02)], [.022, .020, .014, .012, .016], CARPET, 5)
    # Mischpult mit zwei Zapfsaeulenuhren
    m.prism(rect(0, 0, .26, .30), rect(0, .03, .24, .25), 1.05, 1.13, INK, GOLD, dark)
    for s in SIDES:
        if FAR:
            m.face([(s * .125 + .09 * math.cos(TAU * k / 6), 1.27 + .09 * math.sin(TAU * k / 6), -.14) for k in range(6)], WHITE)
            continue
        c = Vector((s * .125, 1.255, -.17))
        for way in SIDES:  # Uhr nach vorne und zum DJ
            m.lathe(c, (0, 0, way), [(.0, .112, GOLD), (.030, .112, GOLD), (.034, .092, WHITE), (.028, 0, WHITE)], 14)
            for k in range(6):
                t = PI * (1.2 - 1.4 * k / 5)
                e, u = Vector((math.cos(t), math.sin(t), 0)), Vector((-math.sin(t), math.cos(t), 0)) * .006
                b = c + Vector((0, 0, way * .0345))
                m.face([b + e * .060 - u, b + e * .060 + u, b + e * .084 + u, b + e * .084 - u], INK)
            t = 1.9 - s * 1.0
            e, u = Vector((math.cos(t), math.sin(t), 0)), Vector((-math.sin(t), math.cos(t), 0)) * .009
            b = c + Vector((0, 0, way * .037))
            m.face([b - u, b + u, b + e * .072], CARPET)
        m.block((s * .125, 1.13, -.17), (.05, .06, .05), GOLD)
        for k in range(3):  # Regler
            x = s * (.05 + .07 * k)
            m.block((x, 1.138, .10 + .03 * ((k + s) % 3)), (.030, .022, .045), (HOT, CARPET, CYAN)[k])
            m.turned((x, 1.13, .225), [(0, .020, CHROME), (.024, .016, CHROME), (.024, 0, GOLD)], 5)
    # Boxentuerme
    for s in SIDES:
        x = s * 1.625
        m.block((x, .95, 0), (.55, 1.90, .64), mix(WINE, INK, .55), GOLD, False)
        z = -.325
        if FAR:
            for y, r in ((.48, .25), (1.06, .25), (1.60, .17)):
                tyre_cone(m, (x, y, z), r, 7)
            continue
        m.block((x, 1.875, 0), (.57, .05, .66), GOLD)
        m.block((x, .03, 0), (.57, .06, .66), GOLD)
        tyre_cone(m, (x, .40, z), .245, 18)
        tyre_cone(m, (x, .95, z), .245, 18)
        tyre_cone(m, (x, 1.42, z), .150, 12)
        for e in SIDES:
            m.face([(x + e * .245 - .018, .10, z - .003), (x + e * .245 + .018, .10, z - .003), (x + e * .245 + .018, 1.82, z - .003), (x + e * .245 - .018, 1.82, z - .003)], NEON)
        m.face([(x - .20, 1.66, z - .003), (x + .20, 1.66, z - .003), (x + .20, 1.76, z - .003), (x - .20, 1.76, z - .003)], HOT)


def dj_phones():
    """Kopfhoerer fuer hostCar (gleicher Ursprung): Muscheln (+-.38, 1.28, .06), Buegel ueber die Muetze bis y 1.83."""
    m = Fine("djPhones", .05)
    n = 12
    def spot(k, push=0.0):
        a = PI * k / n
        q = .5
        x, y = math.copysign(abs(math.cos(a)) ** q, math.cos(a)), math.sin(a) ** q
        return Vector(((.405 + push) * x, 1.28 + (.532 + push) * y, .06))
    wide = .038
    for k in range(n):
        a, b, c, d = spot(k), spot(k + 1), spot(k, .018), spot(k + 1, .018)
        z = Vector((0, 0, wide))
        m.face([c - z, d - z, d + z, c + z], INK if k not in (5, 6) else GOLD)
        m.face([a - z, b - z, b + z, a + z], CARPET)
        for s in SIDES:
            m.face([a + z * s, b + z * s, d + z * s, c + z * s], GOLD)
    for s in SIDES:
        m.lathe((s * .38, 1.28, .06), (s, 0, 0), [(-.035, .075, CARPET), (-.030, .105, CARPET), (.012, .110, INK), (.040, .100, GOLD), (.046, .055, HOT), (.046, 0, HOT)], 11)


def tux_parts():
    """tuxBow: .46 breit, Ursprung Rueckseite Mitte, Schauseite +z. tuxHat: Hoehe .42, Krempe .38, Ursprung Auflage Mitte."""
    m = Fine("tuxBow", .04)
    black, light = rgb(34, 30, 44), rgb(74, 68, 92)
    for s in SIDES:
        rows = [(.030, .034, .030), (.105, .060, .046), (.185, .100, .050), (.230, .098, .030)]  # x, halbe Hoehe, Dicke
        ring = lambda x, h, d: [(s * x, -h, .006), (s * x, -h * .55, d * 1.1), (s * x, h * .10, d * .55), (s * x, h * .62, d * 1.2), (s * x, h, .006)]
        rings = [ring(*row) for row in rows]
        for p, q in zip(rings, rings[1:]):
            for k in range(5):
                j = (k + 1) % 5
                m.face([p[k], p[j], q[j], q[k]], (black, light, mix(black, light, .5), black, INK)[k])
        m.face(rings[-1], GOLD)
    m.ball((0, 0, .034), (.040, .050, .034), lambda d: mix(GOLD, WHITE, .3) if d.y > .3 else GOLD, 7, 5)
    m, n = Fine("tuxHat", .06), 15
    curl = lambda k, r: .030 * max(0, (r - .25) / .13) * abs(math.cos(TAU * k / n)) ** 2
    at = lambda k, y, r: (r * math.cos(TAU * k / n), y + curl(k, r), r * math.sin(TAU * k / n))
    rows = [(0, .24, INK), (.004, .38, GOLD), (.018, .38, black), (.026, .245, CARPET), (.095, .240, black), (.395, .268, light), (.420, .250, black), (.420, 0, black)]
    for (y0, r0, tone), (y1, r1, _) in zip(rows, rows[1:]):
        for k in range(n):
            m.face([at(k, y0, r0), at(k + 1, y0, r0), at(k + 1, y1, r1), at(k, y1, r1)], tone)


# ================================================================ Bau und Export

ONCE = (champ_cork, champ_foam, champ_blob, can_glass, can_flute, can_mini, girl_wiper, wide_eyes, party_tiles, dj_phones, tux_parts)
TWICE = (champ_can, champ_bucket, can_tray, rich_girl, girl_hair, girl_wheel, girl_lid, party_deck, party_bar, party_floor, party_ball, party_desk)

if __name__ == "__main__":
    for make in ONCE:
        make()
    for make in TWICE:
        for FAR in (False, True):
            make()
    FAR = False
    built, total = [m.build() for m in models], [0, 0]
    for obj in built:
        obj.data.calc_loop_triangles()
        count, far = len(obj.data.loop_triangles), obj.name[-1] == "~"
        most = LIMITS[obj.name.rstrip("~")][far]
        total[far] += count
        low = [min(v.co[k] for v in obj.data.vertices) for k in (0, 2, 1)]
        high = [max(v.co[k] for v in obj.data.vertices) for k in (0, 2, 1)]
        print("MASS %-13s %5d / %5d  x %6.3f %6.3f  y %6.3f %6.3f  z %6.3f %6.3f%s" % (obj.name, count, most, low[0], high[0], low[1], high[1], low[2], high[2], "  ZU VIEL" if count > most else ""))
        if count > most and "--draft" not in sys.argv:
            raise RuntimeError("%s: %d Dreiecke, erlaubt sind %d" % (obj.name, count, most))
    print("Summe nah %d, fern %d" % tuple(total))
    args = [a for a in sys.argv[sys.argv.index("--") + 1 :] if a[0] != "-"] if "--" in sys.argv else []
    lumen.save(args[0] if args else os.path.join(HOME, "..", "Unity", "Assets", "Resources", "PartyModels.bytes"), built)
