"""blender -b -noaudio -t 2 -P Blender/build_flight_fit.py
Flugzeug mit feineren Blechen und Schuhtriebwerk. Die Dachmulde formt
FitFlightDeck beim Zeichnen nach den aktuellen Maßen des Roboters.
"""
import sys
from pathlib import Path
base = Path(__file__).resolve().parent
sys.path.insert(0, str(base))
import lumen
from hero_robot import leg
from world_sites import plane, wing_profile, hull_profile
from world_forms import W, COPPER, BRASS, NAVY, STEEL, TEAL, GLOW, CREAM, RED
from math import sin, cos, tau


def airframe():
    m = plane(True, fine=True)
    m.name = "flightHull"
    for s in (-1, 1):
        # Landeklappen, Rippen, Positionslampen und Nieten
        for frac in (-.68, .54):
            seam = []
            for j in range(25):
                x = 4.05 + j * .11
                y, z, chord, thick = wing_profile(x)
                p = (s*x, y + thick*(1-frac**2)**.5, z+chord*frac)
                seam.append(p)
                if j % 3 == 0:
                    m.ell(p, (.031,.025,.031), BRASS, 8, 5)
            m.tube(seam, .015, NAVY, 6)
        for x in (4.1, 5.1, 6.1):
            y, z, chord, h = wing_profile(x)
            m.tube([(s*x, y+h*sin(i*tau/32), z+chord*cos(i*tau/32))
                    for i in range(32)], .018, COPPER, 6, closed=True)
        for k in range(12):
            a = tau*k/12
            m.tube([(s*3.23+r*cos(a), -.22+r*sin(a), -z)
                    for r,z in ((.78,1.81),(.67,1.6),(.56,1.4))], .022, BRASS, 6)
        for h in (.38, .68, .89):
            m.tube([(s*(.45+2.05*h+.06*sin(a)), .75+1.45*h+.05*sin(a),
                     -4.75-.55*h+(.78-.36*h)*cos(a))
                    for a in (i*tau/24 for i in range(24))], .022, NAVY, 6, closed=True)
        m.ell((s*2.50,2.2,-5.30),(.085,.085,.16), RED if s>0 else GLOW,14,9)
        for z in (1.35,.15,-1.75,-2.75):
            y,rx,ry = hull_profile(z)
            for i in range(8):
                a = tau*i/8
                m.ell((s*(rx*.955+.025-.061*cos(a)), y+ry*.3+.202*cos(a),
                       z+.21*sin(a)), (.024,.024,.024), CREAM, 8, 5)
    return m


def nozzle():
    m = W("bootJet")
    axis = (0,-1,0)
    m.lathe((0,0,0), axis, [(0,.18),(.05,.25),(.17,.24),(.22,.205),
            (.40,.30),(.46,.31),(.46,.255),(.25,.15),(.24,.01)],
            lambda j,i,p: [STEEL,TEAL,BRASS,NAVY,COPPER,BRASS,NAVY,GLOW,GLOW][j], 40)
    for y,r in ((.06,.25),(.18,.24),(.38,.29)):
        m.torus((0,-y,0),axis,r,.018,BRASS,40,8)
    for i in range(12):
        a = i*tau/12
        m.tube([(r*cos(a),-y,r*sin(a)) for y,r in ((.21,.21),(.41,.30))],.012,STEEL,6)
    return m


if __name__ == "__main__":
    low = plane(True)
    low.name = "flightSimple"
    shin, boot = leg(split=True)
    lumen.save(base.parent / "Unity/Assets/Resources/FlightFit.bytes",
               [airframe().build(), nozzle().build(), low.build(), shin.build(), boot.build()])
