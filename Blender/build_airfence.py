"""Blender -b --factory-startup --python Blender/build_airfence.py"""
from pathlib import Path
import sys
sys.dont_write_bytecode=True
home=Path(__file__).resolve().parent
exec(compile((home/'build_highway.py').read_text(encoding='utf8').split('\n\ncar_hood()\n')[0],'build_highway.py','exec'))
from math import ceil
red=rgb(243,39,53)
for name,length in [('airportFence',112),('padFence',36)]:
    m=Car(name)
    def wall(x,z,dx,dz,length):
        def p(t,y):return (x+t*dx,y,z+t*dz)
        n=ceil(length/3.1)
        for k in range(n+1):
            t=length*k/n
            m.box(p(t,1.14),(.145,2.28,.145),PLUM)
            m.box(p(t,2.25),(.17,.13,.17),GOLD)
            if k%4==0:m.ball(p(t,2.38),(.085,.11,.085),red,10,6)
            if k==n:continue
            u=length*(k+1)/n
            for y,v in [(.21,2.08),(2.08,.21)]:m.tube([p(t,y),p(u,v)],.024,STEEL,5)
            for i in range(1,4):
                a=t+(u-t)*i/4
                m.box(p(a,1.145),(.036,1.91,.036),STEEL)
        for y,w,c in [(.13,.25,PLUM),(.88,.057,GOLD),(2.09,.102,GOLD)]:
            m.box(p(length*.5,y),(.11+abs(dx)*length,w,.11+abs(dz)*length),c)
    for s in SIDES:
        wall(7*s,0,0,1,length)
        wall(7*s,0,-s,0,4)
        m.box((3*s,.79,0),(.49,1.58,.57),PLUM)
        m.box((3*s,1.5,0),(.51,.095,.59),GOLD)
        m.ball((3*s,1.72,0),(.13,.18,.13),red,16,8)
    wall(-7,length,1,0,14)
    m.box((0,1.04,0),(6,.26,.17),CREAM)
    for i in range(10):m.box((-2.7+.6*i,1.04,0),(.31,.268,.181),red)
    m.tube([(0,1.05,-.09),(0,1.05,-.22)],.5,red,32)
    m.box((0,1.05,-.23),(.72,.15,.035),CREAM)
lumen.save(str(home.parent/'Unity/Assets/Resources/AirFence.bytes'),[m.build() for m in models])
