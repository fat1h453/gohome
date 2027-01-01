"""Blender -b --factory-startup --python Blender/build_stunts.py"""
from pathlib import Path
import sys
sys.dont_write_bytecode=True
home=Path(__file__).resolve().parent
exec(compile((home/'build_highway.py').read_text(encoding='utf8').split('\n\ncar_hood()\n')[0],'build_highway.py','exec'))
from math import sin,cos,tau
mint=rgb(77,255,225)
m=Car('velvetLoop')
def ring(x,r):
    return [(x,5.25-r*cos(tau*i/128),r*sin(tau*i/128)) for i in range(129)]
for s in SIDES:
    for r,c,w in [(5.18,GOLD,.093),(5.5,PLUM,.16),(5.34,mint,.052)]:
        m.tube(ring(1.48*s,r),w,c,10)
    m.tube([(1.48*s,.07,-4),(1.48*s,2.4,-4.65)],.12,GOLD,10)
    m.tube([(1.48*s,.07,4),(1.48*s,2.4,4.65)],.12,GOLD,10)
    m.box((s*1.48,.065,0),(.38,.13,9.7),PLUM)
l,r=ring(-1.48,5.2),ring(1.48,5.2)
for i in range(128):
    pts=[l[i],l[i+1],r[i+1],r[i]]
    for face in (pts,pts[::-1]):m.face(face,PLUM if i%16 else GOLD)
    if i%4==0:m.tube([l[i],r[i]],.033,mint,8)
for k,c in enumerate([rgb(226,24,76),rgb(83,51,221),mint]):
    m=Car('racerSilk'+str(k))
    m.ball((0,.93,.12),(.335,.234,.445),c,28,16)
    m.ball((0,1.14,.122),(.076,.03,.095),GOLD,20,10)
    for s in SIDES:
        m.ball((s*.214,.63,.24),(.161,.313,.342),c,24,14)
        m.tube([(s*.34,.57,.45),(s*.356,.73,.234),(s*.271,.937,-.17),(s*.162,1.042,-.78)],[.024,.034,.027,.014],GOLD,10)
        for j in range(3):m.tube([(s*.343,.48+j*.067,.18),(s*.376,.554+j*.067,.29)],.019,COAL,8)
        m.tube([(s*.211,.44,-.16),(s*.263,.56,-.56),(s*.279,.655,-.935)],[.046,.091,.073],STEEL,14)
        m.tube([(s*.279,.655,-.935),(s*.279,.662,-.953)],.055,COAL,14)
        m.ball((s*.171,1.02,-.709),(.143,.062,.27),c,22,10)
        m.ball((s*.19,1.055,-.88),(.102,.027,.08),GOLD,16,8)
lumen.save(str(home.parent/'Unity/Assets/Resources/Stunts.bytes'),[m.build() for m in models])
