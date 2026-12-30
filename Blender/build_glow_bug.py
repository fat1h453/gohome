"""Baut das Gluehwuermchen (fliegender Leuchtkaefer) fuer das Terminal des Entwickler-Affen: Unity/Assets/Resources/BugModels.bytes.

blender --background --factory-startup --python-exit-code 3 --python Blender/build_glow_bug.py
Optional hinter "--": anderer Zielpfad.

Modellklasse aus dem Kopf von build_creatures.py: x = rechts, y = oben, z = vorne. Der Koerper ist genau 1 Einheit lang
(Augen bis Hinterleibsspitze, z = .5 bis -.5), das Spiel skaliert auf rund 0.1. Ursprung in der Koerpermitte.
  glowBug      Koerper im Flug: Halsschild, Kopf, Fuehler, offene Deckfluegel, Hinterleib, Beine
  glowBugLamp  Leuchtsegmente unten und seitlich, weiss, gleicher Ursprung. Naht aus denselben Punkten wie glowBug
  glowBugWing  rechter Hautfluegel, Ursprung am Gelenk WING, zeigt nach +x. Links mit Skala -1 in x zeichnen. Eine einzige
               Lage: Der Shader blendet keine Rueckseiten aus und schattiert beide Seiten gleich.
"""
import os

with open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "build_creatures.py"), encoding="utf-8") as toolbox:
    exec(compile(toolbox.read().split("# ---------------------------------------------------------------- Hunde")[0], "build_creatures.py", "exec"))

WING = Vector((0.085, 0.078, 0.085))  # Fluegelgelenk rechts im Raum von glowBug

BROWN, DEEP, SOOT = (0.27, 0.165, 0.10), (0.17, 0.10, 0.07), (0.085, 0.065, 0.065)
SHELL, RIB, HEM = (0.23, 0.135, 0.085), (0.47, 0.30, 0.175), (0.90, 0.76, 0.48)
PALE, ROSE, SPOT = (0.96, 0.84, 0.56), (0.93, 0.52, 0.42), (0.15, 0.075, 0.06)
LEG = (0.36, 0.215, 0.12)


class Bug(Model):
    """Wie Model, aber eine Flaeche darf je Ecke eine eigene Farbe haben, und die Normalen zeigen sicher nach aussen."""

    def face(self, points, color):
        many = isinstance(color[0], (tuple, list))
        shade = 1 + self.rng.uniform(-self.jitter, self.jitter)
        tones = [tuple(min(1, v * shade) for v in c) for c in (color if many else [color] * len(points))]
        points = [Vector(p) for p in points]
        keep = [i for i in range(len(points)) if (points[i] - points[i - 1]).length > 1e-6]  # zusammenfallende Ecken
        if len(keep) > 2:
            self.faces.append(([points[i] for i in keep], [tones[i] for i in keep]))

    def outward(self, first, inside):
        """Dreht alle Flaechen ab first so, dass sie von inside(Mitte) weg zeigen."""
        for i in range(first, len(self.faces)):
            points, tones = self.faces[i]
            mid = sum(points, Vector()) / len(points)
            n = (points[1] - points[0]).cross(points[2] - points[0])
            if n.dot(mid - inside(mid)) < 0:
                self.faces[i] = (points[::-1], tones[::-1])

    def build(self):
        verts, faces, colors = [], [], []
        for points, tones in self.faces:
            faces.append(tuple(range(len(verts), len(verts) + len(points))))
            verts += [(p.x, p.z, p.y) for p in points]
            colors += [(*c, 1.0) for c in tones]
        mesh = bpy.data.meshes.new(self.name)
        mesh.from_pydata(verts, [], faces)
        layer = mesh.color_attributes.new("Pigment", "FLOAT_COLOR", "POINT")
        for item, color in zip(layer.data, colors):
            item.color = color
        obj = bpy.data.objects.new(self.name, mesh)
        bpy.context.scene.collection.objects.link(obj)
        return obj


# ---------------------------------------------------------------- Hinterleib: Koerper und Laterne aus denselben Ringen
# (z, Radius x, Radius y) am vorderen Rand jedes Segments; die letzten drei Segmente leuchten
RINGS = [(0.06, 0.130, 0.088), (-0.04, 0.152, 0.092), (-0.135, 0.160, 0.093), (-0.225, 0.159, 0.092), (-0.325, 0.146, 0.086), (-0.415, 0.114, 0.071), (-0.5, 0.050, 0.040)]
LIT = 3
# Winkel um den Querschnitt: erst vier Felder Ruecken, dann acht Felder Bauch
ANGLES = [46 + 22 * k for k in range(5)] + [134 + 34 * k for k in range(1, 8)]
BACK = 4


def droop(z):
    """Mittellinie: Der Hinterleib haengt im Flug leicht nach unten."""
    return -0.005 - 0.17 * max(0, 0.05 - z) ** 1.7


def hoop(z, rx, ry, belly=1.0):
    out = []
    for a in ANGLES:
        a = math.radians(a)
        y = math.sin(a) * ry
        out.append(Vector((math.cos(a) * rx, droop(z) + (y * belly if y < 0 else y), z)))
    return out


def abdomen(body, lamp):
    dark, count, starts = mix(BROWN, DEEP, 0.75), len(ANGLES), (len(body.faces), len(lamp.faces))
    lit = lambda k, f: tuple(f * c * (0.90 if k in (4, 0) else 1) for c in (1.0, 1.0, 1.0))
    for i in range(len(RINGS) - 1):
        (z0, x0, y0), (z1, x1, y1) = RINGS[i], RINGS[i + 1]
        glow, last = i >= LIT, i == len(RINGS) - 2
        step = z0 - z1
        # Jeder Ring ist ein eigener Panzer: vorne Kerbe, dann Woelbung, hinten steht die Kante leicht ueber
        cut = 0.92
        mid = lambda t, f: (z0 - step * t, (x0 + (x1 - x0) * t) * f, (y0 + (y1 - y0) * t) * f)
        rows = [(mid(0, cut), 0), (mid(0.20, 1.02), 1), (mid(0.86, 1.045), 2), (mid(1, 0.92), 0)]
        if not glow:
            rows = [rows[0], rows[1], (mid(0.92, 1.05), 2), rows[3]]
        # Der Bauch der Laterne woelbt sich etwas weiter vor als der braune Leib
        loops = [hoop(*r, belly=1.10 if glow and n in (1, 2) or glow and n == 3 and not last or i > LIT and n == 0 else 1.0) for n, (r, _) in enumerate(rows)]
        for a in range(len(rows) - 1):
            ta, tb = rows[a][1], rows[a + 1][1]
            for k in range(count):
                n = (k + 1) % count
                quad = [loops[a][k], loops[a][n], loops[a + 1][n], loops[a + 1][k]]
                if glow and k >= BACK:
                    white = (0.70, 1.0, 0.95)
                    lamp.face(quad, [lit(k, white[ta]), lit(n, white[ta]), lit(n, white[tb]), lit(k, white[tb])])
                else:
                    tone = (dark, BROWN, mix(BROWN, HEM, 0.16))
                    body.face(quad, [tone[ta], tone[ta], tone[tb], tone[tb]])
        if last:  # Spitze: rund geschlossen, oben braun, unten Laterne
            tip = Vector((0, droop(-0.5) - 0.004, -0.5))
            for k in range(count):
                n = (k + 1) % count
                (lamp if k >= BACK else body).face([loops[-1][k], loops[-1][n], tip], (0.92, 0.92, 0.92) if k >= BACK else dark)
    for part, start in zip((body, lamp), starts):
        part.outward(start, lambda m: Vector((0, droop(m.z), min(0.0, max(-0.45, m.z)))))


# ---------------------------------------------------------------- Halsschild: breites, vorne rundes Dach
def shield(body):
    around, c = 16, Vector((0, 0.026, 0.300))

    def rim(k):
        a = 2 * PI * k / around
        x, z = math.cos(a), math.sin(a)
        if z >= 0:
            return Vector((x * 0.200, 0, z * 0.180))
        # hinten fast gerade, Ecken leicht nach hinten gezogen
        return Vector((math.copysign(abs(x) ** 0.55, x) * 0.200, 0, -abs(z) ** 0.5 * 0.075 - (0.018 if 0.3 < abs(x) < 0.95 else 0)))

    levels = [(0.0, 0.092, SPOT), (0.38, 0.086, SPOT), (0.56, 0.074, ROSE), (0.86, 0.020, PALE), (1.0, 0.010, PALE)]
    at = lambda n, k: c + rim(k % around) * levels[n][0] + Vector((0, levels[n][1], 0))
    first = len(body.faces)
    for k in range(around):
        body.face([at(0, k), at(1, k), at(1, k + 1)], SPOT)
        for n in range(1, len(levels) - 1):
            a, b = levels[n][2], levels[n + 1][2]
            body.face([at(n, k), at(n, k + 1), at(n + 1, k + 1), at(n + 1, k)], [a, a, b, b])
    body.outward(first, lambda m: m - Vector((0, 1, 0)))
    first = len(body.faces)
    under = mix(PALE, BROWN, 0.45)
    for k in range(around):
        inner = lambda j: c + rim(j % around) * 0.6 + Vector((0, -0.012, 0))
        body.face([at(4, k), at(4, k + 1), inner(k + 1), inner(k)], under)
        body.face([inner(k), inner(k + 1), c + Vector((0, -0.02, 0))], BROWN)
    body.outward(first, lambda m: m + Vector((0, 1, 0)))


# ---------------------------------------------------------------- Deckfluegel: gewoelbte Schale, offen fuer den Flug
def shell(body, s):
    yaw, lift, roll = math.radians(56), math.radians(40), math.radians(24)
    along = Vector((math.sin(yaw) * math.cos(lift), math.sin(lift), -math.cos(yaw) * math.cos(lift)))
    across = Vector((math.cos(yaw), 0, math.sin(yaw)))  # zur Vorderkante, im geschlossenen Zustand aussen
    across = Matrix.Rotation(-roll, 3, along) @ across
    up = across.cross(along)
    if up.y < 0:
        up = -up
    root = Vector((0.060, 0.080, 0.205))
    length = 0.60
    rows = [(0.0, 0.060, 0.045), (0.10, 0.082, 0.078), (0.36, 0.108, 0.100), (0.68, 0.106, 0.098), (0.90, 0.074, 0.074), (1.0, 0.026, 0.028)]
    # Querlage, Hoehe auf der Woelbung, Farbe: heller Saum, dann dunkle Felder mit feinen Rippen
    cols = [(-1.0, 0.0, HEM), (-0.84, 0.36, HEM), (-0.78, 0.42, SHELL), (-0.42, 0.80, SHELL), (-0.34, 0.92, RIB), (-0.26, 0.86, SHELL), (0.14, 0.96, SHELL), (0.22, 1.03, RIB), (0.30, 0.90, SHELL), (0.72, 0.50, SHELL), (0.80, 0.42, HEM), (1.0, 0.0, HEM)]

    def at(row, v, h):
        t, inner, outer = row
        p = root + along * length * t + across * (v * (outer if v > 0 else inner)) + up * (0.048 * h * (1 - t ** 4) - 0.05 * t * t)
        return Vector((p.x * s, p.y, p.z))

    face_up = Vector((up.x * s, up.y, up.z))
    first = len(body.faces)
    for a, b in zip(rows, rows[1:]):
        for (v0, h0, c0), (v1, h1, c1) in zip(cols, cols[1:]):
            tone = c0 if c0 == c1 else RIB if RIB in (c0, c1) else HEM if h0 + h1 < 0.5 else SHELL
            body.face([at(a, v0, h0), at(a, v1, h1), at(b, v1, h1), at(b, v0, h0)], tone)
    body.outward(first, lambda m: m - face_up)
    first = len(body.faces)
    inside = mix(BROWN, HEM, 0.22)
    for a, b in zip(rows, rows[1:]):
        for v0, v1 in ((-1, 0), (0, 1)):
            h = lambda v: 0.0 if v else 0.55
            body.face([at(a, v0, h(v0)), at(a, v1, h(v1)), at(b, v1, h(v1)), at(b, v0, h(v0))], inside)
    for (v0, h0, _), (v1, h1, _) in zip(cols, cols[1:]):  # Schmalseite am Gelenk, an der Spitze laufen beide Lagen zusammen
        body.face([at(rows[0], v0, h0), at(rows[0], v1, h1), at(rows[0], 0, 0.55)], SHELL)
    body.outward(first, lambda m: m + face_up)


# ---------------------------------------------------------------- Koerper
def firefly():
    body, lamp = Bug("glowBug", 0.05), Bug("glowBugLamp", 0.0)
    abdomen(body, lamp)
    # Brust, geht in den ersten Ring des Hinterleibs ueber; vorne im Halsschild versteckt
    body.loft([((0, -0.005, 0.045), 0.118, 0.085, DEEP), ((0, 0.0, 0.11), 0.142, 0.106, BROWN), ((0, 0.002, 0.20), 0.138, 0.104, DEEP), ((0, 0.005, 0.27), 0.112, 0.080, DEEP), ((0, -0.006, 0.36), 0.070, 0.048, SOOT)], 11, caps=False)
    body.spike((0, 0.088, 0.235), (0, 0.112, 0.10), 0.045, SHELL, RIB, 4, 0.45)  # Schildchen zwischen den Deckfluegeln
    shield(body)

    # Kopf mit grossen Facettenaugen, zur Haelfte unter dem Halsschild
    first = len(body.faces)
    body.ball((0, -0.026, 0.415), (0.070, 0.056, 0.068), SOOT, 7, 5)
    body.outward(first, lambda m: Vector((0, -0.026, 0.415)))
    body.spike((0, -0.056, 0.452), (0, -0.082, 0.478), 0.024, mix(BROWN, HEM, 0.25), DEEP, 4, 0.7)  # Mundwerkzeuge
    glint = Vector((0.25, 0.62, 0.74)).normalized()

    for s in SIDES:
        eye = Vector((s * 0.073, -0.024, 0.4405))
        first = len(body.faces)

        def facet(d, s=s):
            shine = max(0.0, d.dot(Vector((glint.x * s, glint.y, glint.z))))
            if shine > 0.93:
                return (0.86, 0.90, 0.96)
            return mix((0.045, 0.04, 0.055), (0.30, 0.31, 0.40), shine ** 4)

        body.ball(eye, (0.053, 0.056, 0.0595), facet, 8, 7)
        body.outward(first, lambda m, eye=eye: eye)

        # Fuehler: sieben Glieder, jedes vorne dicker, im Bogen nach vorne aussen
        joints = [Vector((s * (0.026 + 0.235 * t ** 1.25), -0.006 + 0.115 * math.sin(t * 2.5), 0.474 + 0.30 * t - 0.09 * t * t)) for t in (k / 7 for k in range(8))]
        for k, (a, b) in enumerate(zip(joints, joints[1:])):
            r = 0.0165 - 0.0010 * k
            first = len(body.faces)
            tone = mix(DEEP, BROWN, 0.5 * (k % 2))
            body.loft([(a, r * 0.55, r * 0.55, tone), (a.lerp(b, 0.90), r, r, tone)], 4, caps=False)
            body.loft([(a.lerp(b, 0.90), r, r, tone), (b, *[r * 0.4 if k < 6 else 0] * 2, tone)], 4, caps=False)

        # Beine: Schenkel nach aussen, Schiene haengt herab, Fuss leicht nach hinten
        for (hx, hy, hz), knee, ankle, toe in (
            ((0.060, -0.062, 0.250), (0.150, -0.105, 0.330), (0.135, -0.225, 0.330), (0.150, -0.285, 0.365)),
            ((0.075, -0.075, 0.150), (0.205, -0.100, 0.150), (0.200, -0.250, 0.105), (0.225, -0.325, 0.115)),
            ((0.075, -0.075, 0.075), (0.190, -0.120, -0.020), (0.185, -0.270, -0.110), (0.205, -0.350, -0.125)),
        ):
            p = [Vector((v[0] * s, v[1], v[2])) for v in ((hx, hy, hz), knee, ankle, toe)]
            thigh = p[0].lerp(p[1], 0.55)
            body.loft([(q, w, w, LEG) for q, w in zip([p[0], thigh, *p[1:]], (0.014, 0.0185, 0.0125, 0.0095, 0))], 4, caps=False)
        shell(body, s)
    return body, lamp


# ---------------------------------------------------------------- Hautfluegel
def membrane():
    wing = Bug("glowBugWing", 0.02)
    veil, amber, vein = (0.80, 0.77, 0.69), (0.86, 0.70, 0.44), (0.42, 0.29, 0.17)
    # Laenge, Vorderkante z, Hinterkante z
    span = [(0.0, 0.018, -0.018), (0.10, 0.034, -0.085), (0.28, 0.046, -0.190), (0.45, 0.043, -0.256), (0.462, 0.0425, -0.259), (0.62, 0.026, -0.275), (0.632, 0.024, -0.2745), (0.78, -0.022, -0.236), (0.85, -0.095, -0.150)]
    bands = [(0.0, 0.065, True), (0.065, 0.235, False), (0.235, 0.275, True), (0.275, 0.50, False), (0.50, 0.535, True), (0.535, 0.77, False), (0.77, 0.80, True), (0.80, 1.0, False)]
    at = lambda p, v: Vector((p[0], 0, p[1] + (p[2] - p[1]) * v))
    first = len(wing.faces)
    for n, (a, b) in enumerate(zip(span, span[1:])):
        for m, (v0, v1, dark) in enumerate(bands):
            cross = n == 3 and m in (1, 5) or n == 5 and m == 3  # versetzte Queradern
            if dark or cross:
                tone = vein
            else:
                near, far = mix(amber, veil, min(1, a[0] * 1.9)), mix(amber, veil, min(1, b[0] * 1.9))
                tone = [near, near, far, far]
            wing.face([at(a, v0), at(a, v1), at(b, v1), at(b, v0)], tone)
    wing.outward(first, lambda m: m - Vector((0, 1, 0)))
    return wing


parts = [*firefly(), membrane()]
args = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
target = args[0] if args else os.path.join(HERE, "..", "Unity", "Assets", "Resources", "BugModels.bytes")
lumen.save(target, [m.build() for m in parts])
