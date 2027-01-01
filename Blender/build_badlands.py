"""Blender -b --factory-startup --python Blender/build_badlands.py"""
from pathlib import Path
import sys, random
sys.dont_write_bytecode=True
home=Path(__file__).resolve().parent
exec(compile((home/'build_highway.py').read_text(encoding='utf8').split('\n\ncar_hood()\n')[0],'build_highway.py','exec'))
tan,clay,straw,rust,grey,sage,old=map(lambda x:rgb(*x),[(213,193,155),(180,158,129),(197,175,115),(132,89,61),(107,102,100),(142,141,107),(105,96,79)])
rng=random.Random(801)
for i in range(4):
    m=Plain("dust"+str(i),.022)
    def height(x,z):
        return .011+max(0,x-23)*(.037+.034*math.sin(x*.45+math.cos(z*math.pi/6)*1.5)) if x<70 else 2
    xs=[6.98,7.6,9,11,14,17,20,23,26,30,34,40,47,56,70,100,170]
    for x,y in zip(xs,xs[1:]):
        for k in range(8):
            z=k*1.5
            m.face([(a,height(a,b),b) for a,b in [(x,z),(y,z),(y,z+1.5),(x,z+1.5)]],mix(tan,clay,rng.uniform(.08,.38)))
    for k in range(75):
        x,z=rng.uniform(7.5,22),rng.uniform(.5,11.5)
        r=rng.uniform(.03,.24)
        m.face([(x+r*math.cos(j*TAU/6),.024,z+r*math.sin(j*TAU/6)*.7) for j in range(6)],mix(tan,old,rng.uniform(.12,.48)))
    for k in range(7):
        x,z=rng.uniform(7.5,20),rng.uniform(1,11)
        for j in range(4):
            dx=rng.uniform(-.45,.45)
            m.tube([(x,.026,z),(x+dx,.026,z+.24),(x+dx-.09,.026,z+.39)],.011,clay,4)
for i in range(3):
    m=Plain('wilt'+str(i))
    h=2.2+i*.55
    m.tube([(0,0,0),(.04,.9,0),(-.07,1.56,0),(.19,h-.23,.06),(.32,h,.1)],[.24,.19,.175,.136,.092],sage,13)
    for side in (-1,1):
        m.tube([(0,.8+.48*(side>0),0),(.48*side,1.21,.06),(.72*side,1.5,.04),(.73*side,1.96,.07),(.93*side,1.89,.1)],[.145,.147,.13,.087,.047],mix(sage,straw,.3),11)
    for k in range(34):
        a=k*2.4
        m.tube([(.17*math.sin(a),.21+k*.038,.17*math.cos(a)),(.28*math.sin(a),.3+k*.038,.28*math.cos(a))],.012,straw,5)
    for k in range(18):
        x,z=rng.uniform(-.75,.75),rng.uniform(-.75,.75)
        m.tube([(0,0,0),(x*.6,.22,z*.6),(x,.15,z)],[.03,.026,.004],straw,5)
m=Plain("binHeap")
m.turned((0,0,0),[(0,.39,COAL),(.08,.4,grey),(.13,.36,grey),(.88,.426,grey),(.93,.45,STEEL),(.98,.44,grey),(.98,.397,COAL),(.56,.36,INK),(.56,0,INK)],24)
for i in range(14):
    a=TAU*i/14
    m.tube([(r*math.cos(a),y,r*math.sin(a)) for r,y in [(.37,.14),(.425,.86)]],.018,old,6)
m.ball((.49,.34,.44),(.38,.42,.41),COAL,14,10)
m.ball((.46,.75,.41),(.088,.098,.095),grey,9,6)
for i in range(18):
    x,z=rng.uniform(-1.3,1.3),rng.uniform(-1,1)
    if i%3==0:
        m.lathe((x,.105,z),(.8,0,.4),[(0,0,COAL),(0,.1,CHROME),(.05,.088,rust),(.25,.088,rust),(.29,.094,CHROME),(.29,0,grey)],12)
    else:m.box((x,.055,z),(.23,.044,.16),CREAM if i%2 else clay,(.21,i,.09))
m=Plain("dustRat")
m.ball((0,.157,0),(.148,.147,.286),grey,18,11)
m.ball((0,.154,.222),(.126,.106,.161),old,16,10)
m.ball((0,.135,.373),(.043,.029,.036),rust,10,7)
for side in (-1,1):
    m.ball((.107*side,.252,.18),(.067,.08,.037),rust,12,8)
    m.ball((.085*side,.202,.298),.025,INK,9,7)
    for z in (-.12,.14):m.ball((side*.107,.047,z),(.047,.048,.083),rust,10,6)
m.tube([(0,.12,-.17),(.105,.04,-.35),(.11,.04,-.51),(-.08,.055,-.73)],[.026,.018,.012,.007],rust,7)
lumen.save(str(home.parent/'Unity/Assets/Resources/Badlands.bytes'),[m.build() for m in models])
