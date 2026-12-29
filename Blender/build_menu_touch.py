"""Baut Zeigehand, flache Hand, Monitor und Drehregler fuer das Hologramm-Menue und schreibt Unity/Assets/Resources/TouchModels.bytes.

blender --background --factory-startup --python-exit-code 3 --python Blender/build_menu_touch.py

Der Unterarm ist der der Spielfigur aus hero_player.py, nur die Hand ist neu. Je Geschlecht g und Anzug w:
touchfore<g><w>   rechter Unterarm mit gebeugten Fingern, ohne Zeigefinger und Daumen (Drehpunkt Ellbogen)
touchindex<g><w>  gestreckter Zeigefinger (Drehpunkt Grundgelenk)
touchthumb<g><w>  Daumen (Drehpunkt Grundgelenk)
pinchseg<g><w>    ein Fingerglied der Zweifinger-Geste, .040 lang nach -y (Drehpunkt hinteres Gelenk)
pinchtip<g><w>    Endglied dazu, gleich lang, runde Kuppe, Nagel auf der Seite +x. Beide ohne Vergroesserung der Hand
touchflat<g><w>   Unterarm mit flacher Hand zum Schlagen
menuMonitor       Bildschirm mit Fuss, 1 breit, Scheibe .92 x .52 bei z = -.036, Mitte der Scheibe im Ursprung
dialKnob          Drehregler, Vorderseite +z, Zeiger in Nullstellung nach +y (Drehpunkt Mitte der Achse)
dialArm           Griff, Stange und Saugnapf (Drehpunkt Mitte des Griffs in der Hand). Der Napf saugt nach -z, seine Lippe
                  liegt bei z = -.014. Der Drehpunkt von dialKnob sitzt im Arm bei DIAL_SEAT
Verwendung: Unity/Assets/Scripts/UI/Fernlicht.MenuTouch.cs und Fernlicht.Monitors.cs.
"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.append(HERE)
sys.dont_write_bytecode = True
import hero_player as hero  # noqa: E402
import lumen  # noqa: E402
from hero_forms import SC, T, Matrix, Mo, V, cos, pi, sin, smooth, tau  # noqa: E402

INDEX = (0.004, -0.325, 0.034)  # Grundgelenke vor der Vergroesserung der Hand
THUMB = (-0.006, -0.285, 0.034)
REACH = [(0, 0, 0), (0.001, -0.030, 0.001), (0.000, -0.058, 0.001), (-0.004, -0.084, 0.000)]
THUMB_LINE = [(0, 0, 0), (-0.005, -0.020, 0.020), (-0.010, -0.044, 0.028), (-0.012, -0.066, 0.027)]


LINK, THICK = 0.040, 0.0150  # Fingerglied der Zweifinger-Geste


def grown(g):
    return 1.04 if g else 1.17


def finger(m, points, radius, colour):
    m.tube(smooth(points, 5), lambda t: radius * (1 - 0.12 * t), colour, 12)
    m.ell(points[-1], (radius * 0.9,) * 3, colour, 12, 8)


def make_hand(kind, g):
    def hand(m, s, colour, cuff=None):
        k = grown(g)
        m.m = T(0, -0.262, 0) @ SC(k) @ T(0, 0.262, 0)
        m.ell((0, -0.300, 0.002), (0.034, 0.052, 0.047), colour, 28, 16, 0.88)
        for i in range(1 if kind == "touchfore" else 0, 4):
            z = 0.036 - 0.0235 * i
            long = (0.96, 1.05, 1, 0.82)[i]
            if kind == "touchfore":  # locker zur Faust gebeugt
                line = [(0.004, -0.325, z * 0.94), (0.010, -0.350, z), (-0.006, -0.368, z), (-0.028, -0.362, z * 0.98), (-0.036, -0.342, z * 0.96)]
            else:
                line = [(0.002, -0.325, z * 0.96), (0.003, -0.355, z), (0.002, -0.355 - 0.030 * long, z), (-0.002, -0.355 - 0.056 * long, z * 0.98)]
            finger(m, line, 0.0142, colour)
        if kind == "touchflat":
            finger(m, [tuple(V(THUMB) + V(p)) for p in [(0, 0, 0), (0, -0.016, 0.022), (0, -0.036, 0.036), (0, -0.056, 0.042)]], 0.0165, colour)
        m.m = Matrix.Identity(4)

    return hand


def pinch(name, colour, tip, nail):
    """Fingerglied fuer die inverse Kinematik: Gelenkkugel im Ursprung, dahinter das Glied nach -y."""
    m = Mo(name)
    m.ell((0, 0, 0), (THICK,) * 3, colour, 20, 14)
    if tip:
        dome = 0.0128  # Hoehe der Kuppe
        rings = [(0, THICK), (-0.012, 0.0144), (-0.020, 0.0143)]
        rings += [(-LINK + dome * (1 - sin(q * pi / 12)), 0.0138 * cos(q * pi / 12)) for q in range(6)] + [(-LINK, 0.0004)]
    else:
        rings = [(0, THICK), (-0.010, 0.0143), (-0.026, 0.0136), (-LINK, 0.0140)]
    m.lathe((0, 0, 0), (0, 1, 0), rings, colour, 20)
    if tip:
        m.ell((0.0112, -0.0268, 0), (0.0036, 0.0088, 0.0088), nail, 18, 12, 0.8, Matrix.Rotation(-0.10, 3, "Z"))
    return m


def build():
    made = []
    for g in (0, 1):
        for warm in (0, 1):
            for kind in ("touchfore", "touchflat"):
                hero.hand = make_hand(kind, g)
                m = hero.warm_arm(1, g, "fore") if warm else hero.fore(1, g)
                m.name = "%s%d%d" % (kind, g, warm)
                made.append(m)
            colour = hero.HID if warm else hero.SK
            for kind, line, radius in (("touchindex", REACH, 0.0142), ("touchthumb", THUMB_LINE, 0.0165)):
                m = Mo("%s%d%d" % (kind, g, warm))
                m.m = SC(grown(g))
                finger(m, line, radius, colour)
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


DIAL_SEAT = (0.066, 0, 0.014)  # Platz des Reglers im Arm. Von vorne gesehen zeigt +x nach links, zur Tafel
DIAL_TEETH = 32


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


def dial_arm():
    m = Mo("dialArm")
    grip, steel, brass, rubber, dark = (44, 50, 64), (176, 186, 194), (232, 168, 62), (216, 72, 50), (150, 46, 36)
    x = DIAL_SEAT[0]
    # Quergriff in der Faust
    m.lathe((0, 0, 0), (0, 1, 0), [(-0.0200, 0.0004), (-0.0200, 0.0060), (-0.0185, 0.0078), (-0.0090, 0.0070), (0, 0.0078), (0.0090, 0.0070), (0.0185, 0.0078), (0.0200, 0.0060), (0.0200, 0.0004)], grip, 24)
    m.lathe((0, 0, 0), (1, 0, 0), [(0.0050, 0.0058), (0.0120, 0.0058), (0.0135, 0.0044)], brass, 20)
    m.tube([(0.0060, 0, 0), (x - 0.0080, 0, 0)], 0.0038, steel, 16)
    # Nabe, davor sitzt der Regler, dahinter der Napf
    m.lathe((x, 0, 0), (0, 0, 1), [(-0.0050, 0.0095), (-0.0040, 0.0120), (0.0030, 0.0120), (0.0040, 0.0105)], brass, 32)
    cup = [(-0.0040, 0.0085), (-0.0060, 0.0082), (-0.0070, 0.0110), (-0.0090, 0.0150), (-0.0120, 0.0182), (-0.0140, 0.0195)]
    inside = [(-0.0140, 0.0180), (-0.0115, 0.0150), (-0.0085, 0.0080), (-0.0080, 0.0004)]
    m.lathe((x, 0, 0), (0, 0, 1), cup + inside, lambda ring, i, p: rubber if ring < len(cup) else dark, 40)  # hohl
    return m


models = build() + [monitor(), dial_knob(), dial_arm()]
lumen.save(os.path.join(HERE, "..", "Unity", "Assets", "Resources", "TouchModels.bytes"), [m.build() for m in models])
