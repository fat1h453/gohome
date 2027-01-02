"""Baut Podest, Feuerwehrwagen und Autogrammkarte (KI-Plan 07) und schreibt Unity/Assets/Resources/Ceremony.bytes.

blender --factory-startup -noaudio --python-exit-code 3 --python Blender/build_ceremony.py [-- vorschau.png]

Mit Bildpfad rendert das Skript zusaetzlich eine Vorschau. Ein sichtbares Blender zeigt die Modelle kurz und schliesst sich.
Achsen wie im Spiel: x rechts, y oben, z vorne. Ursprung mittig am Boden, bei der Karte in der Kartenmitte.
"""
import os
import sys
from math import cos, dist, pi, sin, tau

import bpy
from mathutils import Euler, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
sys.dont_write_bytecode = True
import lumen  # noqa: E402
from build_arena_show import CREAM, DEEPGOLD, GLOW, GOLD, INK, LAMP, NIGHT, RED, RUBBER, STEEL, WHITE, WINE, Sh, dim, grin, guard, lerp, mx, plan, star, wheel  # noqa: E402

VELVET, CHROME, SILVER = (126, 24, 44), (206, 218, 226), (184, 198, 208)
GLASS, SHINE, WATER = (54, 88, 124), (146, 206, 226), (70, 170, 226)
MUZZLE = (0, 3.0, 1.6)  # Muendung der Wasserkanone


# ---------------------------------------------------------------- Podest
def podium():
    m = Sh("vipPodium", fade=(-.1, .5, .22))
    n, top = 60, .65
    # Breite Stufe, goldene Stufenkante, zurueckgesetzter Samtkorpus, Goldrand
    m.spin((0, 0, 0), (0, 1, 0), [(2.12, 0), (2.20, .04), (2.20, .20), (2.175, .25), (2.11, .275), (1.99, .28), (1.94, .31), (1.93, .53), (1.985, .57), (1.985, .615), (1.95, top), (1.82, top)], n,
           [DEEPGOLD, lambda k: VELVET if k % 6 else GOLD, GOLD, GOLD, DEEPGOLD, GOLD, lambda k: VELVET if k % 6 else DEEPGOLD, GOLD, GOLD, GOLD, GOLD])
    # Deckflaeche genau auf .65: Samt, Goldring und Stern liegen nebeneinander in einer Ebene
    pts = star(1.15, .5)
    half, a, b = pi / 5, pts[0], pts[1]

    def edge(t):
        """Halbmesser des Sternumrisses beim Winkel t."""
        u = t % (2 * half)
        u = min(u, 2 * half - u)
        d = (sin(u), cos(u))
        ex, ez = b[0] - a[0], b[1] - a[1]
        return (a[0] * ez - a[1] * ex) / (d[0] * ez - d[1] * ex)

    rows = [[(r * sin(t), top, r * cos(t)) for t in (tau * k / n for k in range(n)) for r in (f(t),)] for f in (lambda t: 1.82, lambda t: 1.52, lambda t: 1.44, edge, lambda t: edge(t) * .80)]
    m.web(rows, lambda j, k: (VELVET, GOLD, mx(VELVET, RED, .35), DEEPGOLD)[j], True)
    m.face(rows[-1], GOLD)
    for k in range(20):  # kleine Leuchten in Goldfassung rund um den Korpus
        t = tau * (k + .5) / 20
        d = (sin(t), 0, cos(t))
        m.spin((d[0] * 1.925, .42, d[2] * 1.925), d, [(.066, 0), (.060, .020), (.046, .024), (.030, .046), (0, .054)], 8, [GOLD, GOLD, LAMP, LAMP])
    return m


# ---------------------------------------------------------------- Feuerwehrwagen
def truck():
    m = Sh("fireTruck", fade=(.35, 1.2, .30))
    n = 40
    mid = lambda k: min((k + 1) % n, (n - k - 1) % n)  # Abstand des Feldes von der Mitte vorne
    # Rahmen
    m.pod(1.0, -2.85, 2.8, .36, .62, [(0, .92, .98), (.4, 1, 1), (1, 1, 1)], 24, .35, INK)
    m.face([(x * .92, .36, -.025 + 2.825 * .98 * z) for x, z in plan(24, .35)], INK)
    # Aufbau mit weissem Band
    box = [(0, .94, .985), (.05, .985, .997), (.12, 1, 1), (.63, 1, 1), (.645, 1.015, 1.006), (.72, 1.015, 1.006), (.735, 1, 1), (.90, .985, .996), (.96, .95, .985), (1, .87, .96)]
    rows = m.pod(1.14, -2.93, 1.02, .50, 2.16, box, n, .21, lambda j, k: CREAM if 3 <= j <= 5 else RED)
    m.face(rows[-1], dim(RED, .12))
    # Fuehrerhaus: grosse Scheibe als Gesicht, Seitenfenster zwischen den Pfosten
    cab = [(0, .93, .97), (.05, .98, .992), (.12, 1, 1), (.30, 1, 1), (.44, .99, .995), (.455, 1.0, 1.0), (.495, 1.0, 1.0), (.51, .975, .98), (.64, .965, .965), (.76, .95, .945), (.87, .93, .92), (.94, .89, .88), (.98, .80, .78), (1, .62, .58)]

    def tone(j, k):
        q = mid(k)
        if 4 <= j <= 6:
            return CREAM
        if 7 <= j <= 9 and (q <= 4 or 7 <= q <= 11):
            return mx(GLASS, SHINE, (.12, .42, .78)[j - 7])
        return RED

    rows = m.pod(1.14, 1.06, 2.88, .50, 2.42, cab, n, .36, tone)
    m.face(rows[-1], RED)
    m.skin()
    grin(m, (0, 1.10), .40, .30, WINE)
    for s in (-1, 1):
        # Scheinwerfer, Blinker, Tuergriff, Spiegel
        m.spin((s * .76, 1.0, 2.72), (0, 0, 1), [(.20, 0), (.205, .15), (.175, .185), (.150, .17), (.10, .205), (0, .22)], 12, [CHROME, CHROME, CHROME, LAMP, LAMP])
        m.orb((s * .80, .71, 2.81), (.10, .045, .05), (255, 166, 64), 8, 4)
        m.pipe([(s * 1.14, 1.12, 1.48), (s * 1.19, 1.12, 1.52), (s * 1.19, 1.12, 1.70), (s * 1.14, 1.12, 1.74)], .022, CHROME, 6)
        m.pipe([(s * 1.08, 1.50, 2.48), (s * 1.24, 1.56, 2.60), (s * 1.31, 1.64, 2.62)], .025, CHROME, 6)
        m.orb((s * 1.33, 1.78, 2.62), (.075, .17, .05), RED, 10, 6)
        # Raeder und weiche Kotfluegel
        for z in (1.94, -1.72):
            wheel(m, s * 1.07, .50, z, .50, .17, False, GOLD, CREAM, 16)
            guard(m, s * 1.09, .50, z, .53, .18, dim(RED, .10), False, CREAM)
        # Rolllaeden mit Chromrahmen
        for z0, z1, low in ((-1.02, -.16, .72), (-.06, .80, .72), (-2.56, -1.12, 1.16)):
            # Ebene Platte: Sehne zwischen den Enden, um die Woelbung des Aufbaus nach aussen geschoben
            hull = [abs(m.on((s * 9, 1.25, lerp(z0, z1, i / 12)), (-s, 0, 0))[0]) for i in range(13)]
            bulge = max(x - lerp(hull[0], hull[-1], i / 12) for i, x in enumerate(hull))
            on = lambda y, z, d: (s * (lerp(hull[0], hull[-1], (z - z0) / (z1 - z0)) + bulge + d), y, z)
            high, slats = 1.48, 6 if low < 1 else 3
            rim = [[on(y, z, d) for y, z in ((low + e, z0 + e), (low + e, z1 - e), (high - e, z1 - e), (high - e, z0 + e))] for e, d in ((0, -.08), (.012, .03), (.045, .03), (.055, .01))]
            m.web(rim, CHROME, True)
            lo, hi = low + .05, high - .05
            lines = [(lerp(lo, hi, (i + f) / slats), d) for i in range(slats) for f, d in ((0, .010), (.5, .030))] + [(hi, .010)]
            m.web([[on(y, z, d) for z in (z0 + .05, z1 - .05)] for y, d in lines], lambda j, k: SILVER if j % 2 else dim(SILVER, .16))
        # Wassertropfen ueber dem Band
        drop = [(.13 * sin(t) * sin(t / 2) ** 1.4, -.15 * cos(t) * -1) for t in (tau * k / 14 for k in range(14))]
        m.relief(drop, lambda x, y, d: (s * (1.135 + d), 1.86 + y, -.95 + x), .035, 0, WATER, mx(WATER, WHITE, .45), .02)
        # Blaulichter
        m.spin((s * .62, 2.34, 2.0), (0, 1, 0), [(.155, 0), (.155, .07), (.125, .08), (.120, .17), (.085, .235), (0, .26)], 10, [CHROME, CHROME, GLOW, GLOW, GLOW])
        # Leiter auf dem Aufbau
        m.pipe([(s * .30 - .55, 2.30, -2.80), (s * .30 - .55, 2.38, -.15)], .040, CHROME, 8)
        m.orb((s * .88, .80, -2.90), (.085, .12, .06), (255, 90, 84), 8, 4)
        m.pipe([(s * 1.02, 2.20, -2.65), (s * 1.02, 2.27, -2.55), (s * 1.02, 2.27, .55), (s * 1.02, 2.20, .65)], .028, GOLD, 6)
    for k in range(8):
        z = -2.62 + .33 * k
        m.pipe([(-.85, 2.305 + .03 * (z + 2.8), z), (-.25, 2.305 + .03 * (z + 2.8), z)], .026, SILVER, 6)
    for z in (-2.45, -.45):
        m.pod(.38, -.06, .06, 2.10, 2.30, [(0, 1, 1), (1, 1, 1)], 8, .5, INK, (-.55, z))
    # Schlauchrolle neben der Leiter und am Heck
    m.spin((.28, 2.36, -1.55), (1, 0, 0), [(0, 0), (.34, 0), (.36, .03), (.34, .06), (.27, .07), (.30, .15), (.27, .23), (.30, .31), (.27, .39), (.34, .40), (.36, .43), (.34, .46), (0, .46)], 14,
           [GOLD, GOLD, GOLD, GOLD, CREAM, dim(CREAM, .2), CREAM, dim(CREAM, .2), GOLD, GOLD, GOLD, GOLD])
    m.spin((0, 1.22, -2.90), (0, 0, -1), [(.42, 0), (.42, .05), (.36, .08), (.28, .04), (.22, .08), (.14, .04), (.10, .09), (0, .10)], 16, [GOLD, CREAM, dim(CREAM, .25), CREAM, dim(CREAM, .25), GOLD, GOLD])
    # Stossstangen: genau bis z = 3 und z = -3
    for s, x0 in ((1, 2.90), (-1, 2.90)):
        m.pipe([(-1.16, .58, s * (x0 - .32)), (-1.08, .58, s * (x0 - .09)), (-.80, .58, s * x0), (0, .58, s * x0), (.80, .58, s * x0), (1.08, .58, s * (x0 - .09)), (1.16, .58, s * (x0 - .32))], .10, CHROME, 8)
    # Wasserkanone: Drehkranz, Gabel, Rohr bis MUZZLE
    foot, aim = Vector((0, 2.66, .52)), Vector(MUZZLE)
    way = aim - foot
    m.spin((0, 2.10, .52), (0, 1, 0), [(.42, 0), (.42, .10), (.37, .14), (.24, .17), (.19, .34), (.21, .42), (0, .46)], 18, [GOLD, GOLD, DEEPGOLD, RED, GOLD, GOLD])
    for s in (-1, 1):
        m.pipe([(s * .14, 2.46, .52), (s * .25, 2.54, .52), (s * .25, 2.68, .52)], .05, GOLD, 8)
        m.spin((s * .19, 2.66, .52), (s, 0, 0), [(.10, 0), (.10, .10), (.06, .13), (0, .13)], 10, [CHROME, CHROME, GOLD])
    long = way.length
    m.spin(foot, way, [(0, -.34), (.13, -.31), (.19, -.20), (.20, .0), (.18, .14), (.145, .22), (.135, long - .36), (.175, long - .32), (.175, long - .25), (.14, long - .21), (.20, long - .03), (.20, long), (.155, long), (.11, long - .22), (0, long - .22)], 14,
           [CHROME, RED, RED, RED, GOLD, RED, GOLD, GOLD, GOLD, CHROME, GOLD, GOLD, INK, WATER])
    return m


# ---------------------------------------------------------------- Autogrammkarte
def card():
    m = Sh("autoCard", fade=(-9, -8, 0))
    wide, high, r = .25, .175, .035

    def frame(d, q=4):
        """Rechteck mit runden Ecken, um d nach innen versetzt."""
        out = []
        for sx, sy, a0 in ((1, 1, 0), (-1, 1, pi / 2), (-1, -1, pi), (1, -1, 1.5 * pi)):
            for k in range(q + 1):
                a = a0 + pi / 2 * k / q
                out.append((sx * (wide - r) + (r - d) * cos(a), sy * (high - r) + (r - d) * sin(a)))
        return out

    edge = frame(0)
    m.web([[(x, y, z) for x, y in edge] for z in (-.011, .011)], GOLD, True)
    for s in (-1, 1):
        m.face([(x, y, s * .011) for x, y in edge], CREAM)
    m.face([(x, y, .013) for x, y in frame(.020, 2)], NIGHT)
    # Sternbild: kleiner Wagen aus sieben Sternen
    sky = [(-.185, .085), (-.118, .100), (-.058, .060), (.005, .030), (.045, -.070), (.155, -.050), (.140, .050)]
    for a, b in ((0, 1), (1, 2), (2, 3), (3, 4), (4, 5), (5, 6), (6, 3)):
        p, q = sky[a], sky[b]
        d = dist(p, q)
        u, w = ((q[0] - p[0]) / d, (q[1] - p[1]) / d), .0028
        m.face([(c[0] - f * u[1] * w, c[1] + f * u[0] * w, .0142) for c, f in ((p, 1), (q, 1), (q, -1), (p, -1))], GLOW)
    for k, (x, y) in enumerate(sky):
        m.face([(x + u, y + v, .015) for u, v in star(.034 if k in (0, 6) else .025, .42, 4)], LAMP)
    m.face([(.10 * u, .10 * v, -.015) for u, v in star(1, .5)], GOLD)
    return m


def check(m, limit, low, high):
    bad = [] if m.count() <= limit else ["%d Dreiecke" % m.count()]
    for c in range(3):
        a, b = min(p[c] for p in m.v), max(p[c] for p in m.v)
        print("%s %s: %.3f bis %.3f" % (m.name, "xyz"[c], a, b))
        if any(want is not None and abs(is_ - want) > .012 for is_, want in ((a, low[c]), (b, high[c]))):
            bad.append("Mass " + "xyz"[c])
    if bad:
        raise RuntimeError(m.name + ": " + ", ".join(bad))


def preview(path, made):
    """Ein Bild: Podest, Wagen von vorne und hinten, Karte stark vergroessert."""
    scene = bpy.context.scene
    back = bpy.data.objects.new("hinten", made[1].data)
    face = bpy.data.objects.new("karte", made[2].data)
    for o in (back, face):
        scene.collection.objects.link(o)
    made[2].hide_render = True
    made[0].location, made[1].location, back.location, face.location = (-5.4, 1, 0), (-.8, 0, 0), (4.2, 0, 0), (-5.4, -2.2, 2.6)
    made[1].rotation_euler.z, back.rotation_euler.z = pi + .55, .62
    face.scale, face.rotation_euler.z = (6, 6, 6), pi
    cam = bpy.data.objects.new("Kamera", bpy.data.cameras.new("Kamera"))
    scene.collection.objects.link(cam)
    cam.data.type, cam.data.ortho_scale = "ORTHO", 15
    cam.rotation_euler = Euler((1.18, 0, 0))
    cam.location = cam.rotation_euler.to_matrix() @ Vector((0, 0, 40)) + Vector((-.6, 0, 1.4))
    scene.camera = cam
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light, scene.display.shading.color_type = "STUDIO", "VERTEX"
    scene.view_settings.view_transform = "Standard"
    scene.render.resolution_x, scene.render.resolution_y = 1800, 900
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    for old in list(bpy.data.objects):
        bpy.data.objects.remove(old)
    models = [podium(), truck(), card()]
    check(models[0], 3000, (-2.2, 0, -2.2), (2.2, .65, 2.2))
    check(models[1], 6000, (None, 0, -3), (None, None, 3))
    check(models[2], 200, (-.25, -.175, -.015), (.25, .175, .015))
    made = [m.build() for m in models]
    lumen.save(os.path.join(HERE, "..", "Unity", "Assets", "Resources", "Ceremony.bytes"), made)
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if args:
        preview(os.path.abspath(args[0]), made)
    if not bpy.app.background:
        bpy.app.timers.register(lambda: bpy.ops.wm.quit_blender() and None, first_interval=3)
