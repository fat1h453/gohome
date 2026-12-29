"""Baut Zeigehand, flache Hand und Monitor fuer das Hologramm-Menue und schreibt Unity/Assets/Resources/TouchModels.bytes.

blender --background --factory-startup --python-exit-code 3 --python Blender/build_menu_touch.py

Der Unterarm ist der der Spielfigur aus hero_player.py, nur die Hand ist neu. Je Geschlecht g und Anzug w:
touchfore<g><w>   rechter Unterarm mit gebeugten Fingern, ohne Zeigefinger und Daumen (Drehpunkt Ellbogen)
touchindex<g><w>  gestreckter Zeigefinger (Drehpunkt Grundgelenk)
touchthumb<g><w>  Daumen (Drehpunkt Grundgelenk)
touchflat<g><w>   Unterarm mit flacher Hand zum Schlagen
menuMonitor       Bildschirm mit Fuss, 1 breit, Scheibe .92 x .52 bei z = -.036, Mitte der Scheibe im Ursprung
Verwendung: Unity/Assets/Scripts/UI/Fernlicht.MenuTouch.cs und Fernlicht.Monitors.cs.
"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.append(HERE)
sys.dont_write_bytecode = True
import hero_player as hero  # noqa: E402
import lumen  # noqa: E402
from hero_forms import SC, T, Matrix, Mo, V, smooth  # noqa: E402

INDEX = (0.004, -0.325, 0.034)  # Grundgelenke vor der Vergroesserung der Hand
THUMB = (-0.006, -0.285, 0.034)
REACH = [(0, 0, 0), (0.001, -0.030, 0.001), (0.000, -0.058, 0.001), (-0.004, -0.084, 0.000)]
THUMB_LINE = [(0, 0, 0), (-0.005, -0.020, 0.020), (-0.010, -0.044, 0.028), (-0.012, -0.066, 0.027)]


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


models = build() + [monitor()]
lumen.save(os.path.join(HERE, "..", "Unity", "Assets", "Resources", "TouchModels.bytes"), [m.build() for m in models])
