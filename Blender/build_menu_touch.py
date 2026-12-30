"""Baut Zeigehand, flache Hand, Monitor und Drehregler fuer das Hologramm-Menue und schreibt Unity/Assets/Resources/TouchModels.bytes.

blender --background --factory-startup --python-exit-code 3 --python Blender/build_menu_touch.py

Der Unterarm ist der der Spielfigur aus hero_player.py, nur die Hand ist neu. Je Geschlecht g und Anzug w:
touchfore<g><w>   rechter Unterarm mit Handteller, Daumenballen und drei gebeugten Fingern, ohne Zeigefinger und Daumen
                  (Drehpunkt Ellbogen)
grippalm<g><w>    derselbe Unterarm mit offenem Handteller ohne jeden Finger. Alle fuenf Finger kommen aus pinchseg und
                  pinchtip, Grundgelenke siehe KNUCKLES, Laengen siehe BONES. Damit greift die Hand Regler, Napf und Messer
touchindex<g><w>  gestreckter Zeigefinger (Drehpunkt Grundgelenk)
touchthumb<g><w>  Daumen (Drehpunkt Grundgelenk)
pinchseg<g><w>    ein Fingerglied, .040 lang nach -y (Drehpunkt hinteres Gelenk)
pinchtip<g><w>    Endglied dazu, gleich lang, runde Kuppe, Nagel auf der Seite +x. Beide ohne Vergroesserung der Hand
touchflat<g><w>   Unterarm mit flacher Hand zum Schlagen
Hand: Finger nach -y, Daumen bei +z, Handflaeche zeigt nach -x, Handruecken nach +x. Finger beugen sich um z, von -y nach -x.
Der Handteller ist ein Stueck: Ballen, Knoechel und Fingeransaetze werden verschmolzen und geglaettet (melt).
menuMonitor       Bildschirm mit Fuss, 1 breit, Scheibe .92 x .52 bei z = -.036, Mitte der Scheibe im Ursprung
dialKnob          Drehregler, Vorderseite +z, Zeiger in Nullstellung nach +y (Drehpunkt Mitte der Achse)
dialSuction       Saugnapf im Profil, Drehachse x. Die offene Gummiseite (heller, breiter Rand, 48 mm) liegt in der Ebene
                  x = 0 und saugt in Richtung -x (Drehpunkt Mitte des Rands). Tuerkise Glocke, Messing und Stiel nach +x
dialHandle        geriffeltes Drehrad am Stielende, Drehachse x, gleicher Drehpunkt wie dialSuction. Mitte des Rads bei
                  x = WHEEL_AT, Halbmesser WHEEL_R. Fingerspitze und Daumen fassen oben und unten am Rad
Verwendung: Unity/Assets/Scripts/UI/Fernlicht.MenuTouch.cs und Fernlicht.Monitors.cs.
"""
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.append(HERE)
sys.dont_write_bytecode = True
import bpy  # noqa: E402
import hero_player as hero  # noqa: E402
import lumen  # noqa: E402
from hero_forms import SC, T, Matrix, Mo, V, cos, pi, sin, smooth, tau  # noqa: E402

INDEX = (0.004, -0.325, 0.034)  # Grundgelenke vor der Vergroesserung der Hand
THUMB = (-0.006, -0.285, 0.034)
REACH = [(0, 0, 0), (0.001, -0.030, 0.001), (0.000, -0.058, 0.001), (-0.004, -0.084, 0.000)]
THUMB_LINE = [(0, 0, 0), (-0.005, -0.020, 0.020), (-0.010, -0.044, 0.028), (-0.012, -0.066, 0.027)]


LINK, THICK = 0.040, 0.0128  # Fingerglied der Zweifinger-Geste


def grown(g):
    return 1.04 if g else 1.17


# Grundgelenke vor der Vergroesserung: Zeige-, Mittel-, Ring-, kleiner Finger, Daumen. Glieder: Laengen von innen nach aussen
KNUCKLES = (INDEX, (0.005, -0.329, 0.0115), (0.004, -0.326, -0.0115), (0.001, -0.318, -0.0335), THUMB)
BONES = ((0.040, 0.027, 0.025), (0.043, 0.030, 0.026), (0.040, 0.027, 0.025), (0.033, 0.021, 0.022), (0.040, 0.036))
FINGER = 0.0122  # Halbmesser der Finger am Handteller


def melt(m, colour, faces, *parts):
    """Verschmilzt Ellipsoide (Mitte, Radien) und Schlaeuche (Punkte, Radius) zu einer glatten Haut mit rund faces Dreiecken."""
    raw = Mo("melt")
    for where, size in parts:
        if isinstance(where, list):
            raw.tube(smooth(where, 5), size, colour, 24)
            for p, q in ((where[0], 0), (where[-1], 1)):
                raw.ell(p, (size(q) if callable(size) else size,) * 3, colour, 24, 14)
        else:
            raw.ell(where, size, colour, 40, 24)
    raw.m = Matrix.Identity(4)
    obj = raw.build()
    for kind, set_ in (("REMESH", {"mode": "VOXEL", "voxel_size": 0.0020}), ("SMOOTH", {"factor": 0.5, "iterations": 9})):
        mod = obj.modifiers.new(kind, kind)
        for key, value in set_.items():
            setattr(mod, key, value)
    graph = bpy.context.evaluated_depsgraph_get()
    count = sum(len(p.vertices) - 2 for p in obj.evaluated_get(graph).data.polygons)
    obj.modifiers.new("DECIMATE", "DECIMATE").ratio = min(1, faces / count)
    done = obj.evaluated_get(bpy.context.evaluated_depsgraph_get())
    mesh = done.to_mesh()
    m.add([(v.co.x, v.co.z, v.co.y) for v in mesh.vertices], [tuple(reversed(p.vertices)) for p in mesh.polygons], colour)
    done.to_mesh_clear()
    bpy.data.objects.remove(obj)


def palm_parts():
    """Handteller: Mittelhandknochen, Handkante, Daumenballen, Fingeransaetze."""
    parts = [((0.000, -0.264, 0.000), (0.0375, 0.026, 0.0375)), ((-0.001, -0.296, 0.000), (0.0225, 0.042, 0.043)), ((0.003, -0.290, 0.000), (0.0185, 0.036, 0.039))]
    for k, (x, y, z) in enumerate(KNUCKLES[:4]):
        parts.append(([(0.002, -0.268, z * 0.55), (x + 0.004, y + 0.028, z * 0.92), (x, y, z)], lambda t: 0.0150 - 0.0015 * t))
        parts.append(((x + 0.0025, y + 0.003, z), (0.0138, 0.0135, 0.0126)))  # Knoechel
    parts.append(((-0.011, -0.279, 0.021), (0.0205, 0.030, 0.0185)))  # Daumenballen
    parts.append(([(-0.009, -0.266, 0.010), (-0.009, -0.276, 0.026), THUMB], lambda t: 0.0190 - 0.0025 * t))
    parts.append(((-0.010, -0.290, -0.024), (0.0165, 0.033, 0.0145)))  # Handkante
    parts.append(([(-0.004, -0.300, 0.030), (0.000, -0.312, 0.034)], 0.0125))  # Haut zwischen Daumen und Zeigefinger
    return parts


def digit(m, points, radius, colour, nail=None):
    """Gestreckter Finger mit leichten Gelenken und Nagel auf der Seite +x."""
    line = smooth(points, 6)
    m.ell(points[0], (radius * 1.02,) * 3, colour, 24, 14)
    m.tube(line, lambda t: radius * (1.02 - 0.16 * t + 0.045 * math.exp(-((t - 0.36) / 0.07) ** 2) + 0.035 * math.exp(-((t - 0.70) / 0.06) ** 2)), colour, 22)
    m.ell(points[-1], (radius * 0.86,) * 3, colour, 22, 14)
    if nail:
        way = (V(points[-1]) - V(points[-2])).normalized()
        out = (V((1, 0, 0)) - way * way.x).normalized()
        turn = Matrix((out, -way, out.cross(-way))).transposed()
        m.ell(tuple(V(points[-1]) + out * radius * 0.62 - way * radius * 0.15), (radius * 0.30, radius * 0.72, radius * 0.60), nail, 16, 10, 0.8, turn)


def make_hand(kind, g):
    def hand(m, s, colour, cuff=None):
        k = grown(g)
        m.m = T(0, -0.262, 0) @ SC(k) @ T(0, 0.262, 0)
        parts, nails = palm_parts(), []
        taper = lambda t: FINGER * (1 - 0.13 * t)
        for i in range(4):
            x, y, z = KNUCKLES[i]
            long = sum(BONES[i])
            if kind == "touchfore" and i:  # locker zur Faust gebeugt
                q = long / 0.099
                parts.append(([(x, y, z), (x + 0.006, y - 0.022 * q, z), (x - 0.008, y - 0.040 * q, z), (x - 0.031, y - 0.034 * q, z * 0.97), (x - 0.039, y - 0.014 * q, z * 0.95)], taper))
            elif kind == "touchflat":
                parts.append(([(x, y, z), (x + 0.001, y - 0.35 * long, z * 1.03), (x, y - 0.70 * long, z * 1.05), (x - 0.003, y - long, z * 1.05)], taper))
                nails.append((x - 0.003 + 0.0068, y - long + 0.001, z * 1.05))
        if kind == "touchflat":
            line = [tuple(V(THUMB) + V(p)) for p in [(0, 0, 0), (0, -0.018, 0.020), (0, -0.040, 0.031), (0, -0.062, 0.034)]]
            parts.append((line, lambda t: 0.0150 * (1 - 0.13 * t)))
        melt(m, colour, {"grippalm": 1300, "touchfore": 2000, "touchflat": 2600}[kind], *parts)
        for p in nails:
            m.ell(p, (0.0032, 0.0082, 0.0068), hero.HIDD if colour != hero.SK else (255, 222, 214, 41), 14, 9, 0.8)
        m.m = Matrix.Identity(4)

    return hand


def pinch(name, colour, tip, nail):
    """Fingerglied fuer die inverse Kinematik: Gelenkkugel im Ursprung, dahinter das Glied nach -y."""
    m = Mo(name)
    m.ell((0, 0, 0), (THICK,) * 3, colour, 26, 18)
    if tip:
        dome = 0.0118  # Hoehe der Kuppe
        rings = [(0, THICK * 0.995), (-0.010, 0.0124), (-0.020, 0.0125)]
        rings += [(-LINK + dome * (1 - sin(q * pi / 14)), 0.0121 * cos(q * pi / 14)) for q in range(7)] + [(-LINK, 0.0004)]
    else:
        rings = [(0, THICK * 0.995), (-0.010, 0.0123), (-0.024, 0.0119), (-0.034, 0.0122), (-LINK, 0.0122)]
    m.lathe((0, 0, 0), (0, 1, 0), rings, colour, 26)
    if tip:
        m.ell((0.0098, -0.0275, 0), (0.0032, 0.0084, 0.0078), nail, 18, 12, 0.8, Matrix.Rotation(-0.10, 3, "Z"))
    return m


def build():
    made = []
    for g in (0, 1):
        for warm in (0, 1):
            for kind in ("touchfore", "touchflat", "grippalm"):
                hero.hand = make_hand(kind, g)
                m = hero.warm_arm(1, g, "fore") if warm else hero.fore(1, g)
                m.name = "%s%d%d" % (kind, g, warm)
                made.append(m)
            colour = hero.HID if warm else hero.SK
            for kind, line, radius in (("touchindex", REACH, 0.0128), ("touchthumb", THUMB_LINE, 0.0150)):
                m = Mo("%s%d%d" % (kind, g, warm))
                m.m = SC(grown(g))
                digit(m, line, radius, colour, hero.HIDD if warm else (255, 222, 214, 41))
                m.m = Matrix.Identity(4)
                made.append(m)
            # Nagel heller, am Handschuh eine abgesetzte Kappe
            made += [pinch("%s%d%d" % (kind, g, warm), colour, kind == "pinchtip", hero.HIDD if warm else (255, 222, 214, 41)) for kind in ("pinchseg", "pinchtip")]
    return made


def monitor():
    m = Mo("menuMonitor")
    case, dark, glass = (26, 92, 104), (14, 48, 58), (10, 26, 30)
    cyan, brass = (60, 226, 250), (232, 168, 62)
    m.rbox((0, 0, 0.012), (1.0, 0.60, 0.060), 0.022, case)
    m.rbox((0, 0, 0.052), (0.62, 0.36, 0.050), 0.018, dark)
    m.rbox((0, 0, -0.022), (0.955, 0.555, 0.020), 0.006, cyan)
    m.rbox((0, 0, -0.026), (0.935, 0.535, 0.020), 0.004, glass)
    m.rbox((0.42, -0.284, -0.022), (0.040, 0.012, 0.010), 0.003, brass)
    m.rbox((0, -0.36, 0.030), (0.12, 0.17, 0.034), 0.012, dark)
    m.rbox((0, -0.375, 0.008), (0.030, 0.13, 0.016), 0.006, cyan)
    m.rbox((0, -0.452, 0.0), (0.44, 0.030, 0.17), 0.012, case)
    m.rbox((0, -0.450, -0.086), (0.40, 0.012, 0.010), 0.004, brass)
    return m


DIAL_TEETH = 32
WHEEL_AT, WHEEL_R, WHEEL_HALF = 0.0400, 0.0115, 0.0065  # Drehrad: Mitte auf der Achse, Halbmesser, halbe Breite
WHEEL_TEETH = 16  # bei 30 Grad je Schritt wandern die Rippen sichtbar in Drehrichtung


def dial_knob():
    """Knopf mit Raendelung, 48 mm breit. Dreht sich um z, Unity-Winkel nach + laufen von vorne gesehen im Uhrzeigersinn."""
    m = Mo("dialKnob")
    grip, cap, brass, cream = (44, 50, 64), (34, 118, 122), (232, 168, 62), (236, 224, 196)
    m.lathe((0, 0, 0), (0, 0, 1), [(-0.0100, 0.0195), (-0.0100, 0.0225), (-0.0075, 0.0235), (-0.0060, 0.0225)], brass, 48)

    def knurl(z, r, deep):
        n = DIAL_TEETH * 4  # je Zahn zwei Punkte aussen, zwei innen
        return [((r - deep * (i % 4 > 1)) * sin(tau * (i - 0.5) / n), (r - deep * (i % 4 > 1)) * cos(tau * (i - 0.5) / n), z) for i in range(n)]

    m.loft([knurl(-0.0065, 0.0225, 0), knurl(-0.0050, 0.0240, 0.0016), knurl(0.0050, 0.0232, 0.0016), knurl(0.0070, 0.0212, 0)], grip)
    m.lathe((0, 0, 0), (0, 0, 1), [(0.0065, 0.0200), (0.0082, 0.0194), (0.0090, 0.0178), (0.0084, 0.0160), (0.0084, 0.0004)], brass, 48)
    m.lathe((0, 0, 0), (0, 0, 1), [(0.0080, 0.0158), (0.0098, 0.0150), (0.0104, 0.0120), (0.0106, 0.0004)], cap, 48)
    # Zeiger: Keil von der Mitte bis ueber den Messingring
    shape = [(-0.0030, -0.0050), (0.0030, -0.0050), (0.0024, 0.0140), (0.0, 0.0205), (-0.0024, 0.0140)]
    m.loft([[(x * k, y * k, z) for x, y in shape] for z, k in ((0.0080, 1), (0.0126, 1), (0.0134, 0.9))], cream)
    m.lathe((0, 0, 0), (0, 0, 1), [(0.0100, 0.0052), (0.0138, 0.0050), (0.0146, 0.0038), (0.0148, 0.0004)], brass, 24)
    return m


def dial_suction():
    """Saugnapf im Profil: weit ausladender heller Gummirand, tuerkise Glocke mit Rippen, Messingkragen, Wulst und Stiel.
    Hohl und zur Flaeche x = 0 hin offen. Innen dunkler Gummi mit Saugringen, damit die Gummiseite nie zu verwechseln ist."""
    m = Mo("dialSuction")
    lip, lipd, inner_, inner2, bell_, belld = (255, 150, 112), (236, 104, 78), (120, 34, 34), (158, 52, 46), (34, 128, 130), (22, 88, 96)
    brass, steel = (232, 168, 62), (176, 186, 194)
    o, ax = (0, 0, 0), (1, 0, 0)
    inner = [(0.0105, 0.0004), (0.0100, 0.0050), (0.0078, 0.0098), (0.0066, 0.0106), (0.0066, 0.0118), (0.0048, 0.0140), (0.0036, 0.0148), (0.0036, 0.0160), (0.0014, 0.0194), (0.0004, 0.0210)]
    rim = [(0.0000, 0.0218), (0.0000, 0.0234), (0.0005, 0.0240), (0.0014, 0.0240), (0.0022, 0.0232), (0.0030, 0.0214), (0.0044, 0.0190)]
    a, b = len(inner), len(inner) + len(rim)
    m.torus((0.0054, 0, 0), ax, 0.0168, 0.0013, lip, 60, 10)  # Wulst zwischen Rand und Glocke
    bell = [(0.0056, 0.0166), (0.0074, 0.0164), (0.0100, 0.0152), (0.0128, 0.0130), (0.0150, 0.0104), (0.0166, 0.0080), (0.0176, 0.0062), (0.0176, 0.0004)]
    # Ein einziger Umriss, sonst schloesse der Deckel der Glocke die offene Seite
    m.lathe(o, ax, inner + rim + bell, lambda ring, i, p: (inner2 if ring in (3, 4, 7) else inner_) if ring < a else lip if ring < b - 2 else lipd if ring < b else bell_, 72)
    for k in range(12):  # Laengsrippen der Glocke
        c, q = cos(tau * k / 12), sin(tau * k / 12)
        m.tube([(x, r * c, r * q) for x, r in ((0.0066, 0.0165), (0.0100, 0.0153), (0.0135, 0.0123), (0.0160, 0.0088))], 0.0010, belld, 8)
    m.lathe(o, ax, [(0.0166, 0.0062), (0.0170, 0.0078), (0.0186, 0.0080), (0.0192, 0.0064), (0.0194, 0.0048)], brass, 40)
    m.torus((0.0215, 0, 0), ax, 0.0050, 0.0021, lipd, 40, 12)
    m.lathe(o, ax, [(0.0180, 0.0050), (0.0285, 0.0042)], belld, 32)  # Stiel
    m.lathe(o, ax, [(0.0272, 0.0046), (0.0277, 0.0058), (0.0303, 0.0058), (0.0308, 0.0050)], brass, 32)  # Lager
    m.lathe(o, ax, [(0.0300, 0.0034), (WHEEL_AT, 0.0034)], steel, 24)  # Achse bis ins Rad
    return m


def dial_handle():
    """Drehrad mit groben Rippen. Eine helle Leiste (Nullstellung +y) und eine rote gegenueber zeigen die Drehung im Profil."""
    m = Mo("dialHandle")
    groove, ridge, cream, red, brass, teal = (30, 36, 48), (92, 104, 124), (250, 236, 200), (216, 58, 44), (232, 168, 62), (34, 118, 122)
    n = WHEEL_TEETH * 4  # je Rippe zwei Punkte aussen, zwei innen

    def ribs(x, r, deep):
        out = []
        for i in range(n):
            a, q = tau * (i - 0.5) / n, r - deep * (i % 4 > 1)
            out.append((x, q * cos(a), q * sin(a)))
        return out

    x, r, h = WHEEL_AT, WHEEL_R, WHEEL_HALF
    shape = [(-h, r - 0.0030, 0), (-h + 0.0004, r - 0.0014, 0.0006), (-h + 0.0016, r, 0.0019), (h - 0.0016, r, 0.0019), (h - 0.0004, r - 0.0014, 0.0006), (h, r - 0.0030, 0)]
    m.loft([ribs(x + d, q, deep) for d, q, deep in shape], lambda ring, i, p: groove if i % 4 > 1 else ridge)
    # Markierung: helle Leiste ueber die ganze Breite, nur wenig hoeher als die Rippen
    m.rbox((x, r - 0.0006, 0), (2 * h + 0.0006, 0.0022, 0.0034), 0.0008, cream)
    m.rbox((x, -r + 0.0006, 0), (2 * h + 0.0006, 0.0022, 0.0034), 0.0008, red)  # Gegenseite, damit immer eine zu sehen ist
    m.lathe((x, 0, 0), (1, 0, 0), [(-h - 0.0016, 0.0044), (-h - 0.0012, 0.0062), (-h + 0.0004, 0.0066)], brass, 32)
    m.lathe((x, 0, 0), (1, 0, 0), [(h - 0.0004, 0.0076), (h + 0.0010, 0.0072), (h + 0.0020, 0.0052), (h + 0.0024, 0.0004)], teal, 32)
    return m


if __name__ == "__main__":
    models = build() + [monitor(), dial_knob(), dial_suction(), dial_handle()]
    lumen.save(os.path.join(HERE, "..", "Unity", "Assets", "Resources", "TouchModels.bytes"), [m.build() for m in models])
