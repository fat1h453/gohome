"""Skyline: Karosserie, Schmuck, Klub und botanische Bar. Blender --background --python Blender/build_skyclub.py"""
from pathlib import Path
import sys
sys.dont_write_bytecode=True
home=Path(__file__).resolve().parent
exec(compile((home/'build_highway.py').read_text(encoding='utf8').split('\n\ncar_hood()\n')[0],'build_highway.py','exec'))
from math import sin,cos,pi
out=home.parent/'Unity/Assets/Resources/SkyClub.bytes'
pink,berry,pearl=rgb(229,53,129),rgb(143,24,80),rgb(252,232,198)
brass,bronze,teal=rgb(232,172,74),rgb(157,84,38),rgb(38,122,124)
copper,navy,sea=rgb(210,101,46),rgb(32,34,56),rgb(21,77,87)
champ,honey,chestnut=rgb(255,215,146),rgb(207,122,54),rgb(123,54,39)
lilac,ice,leaf=rgb(159,104,197),rgb(156,228,252),rgb(82,159,86)
def arc(c,x,y,z,r,lo,hi,tone,radius=.022,n=14):
    c.tube([(x+r*cos(lo+(hi-lo)*i/n),y+r*sin(lo+(hi-lo)*i/n),z) for i in range(n+1)],radius,tone,8)
def blossom(c,x,y,z,r,tone):
    for i in range(6):
        a=i*pi/3
        c.ball((x+.61*r*cos(a),y+.61*r*sin(a),z),(.44*r,.44*r,.25*r),tone,8,5)
    c.ball((x,y,z+.2*r),r*.4,brass,9,6)

def diva():
    c=Car('galaCoupe')
    def paint(z,h,x,y):
        if h<.12:return berry
        if .24<h<.3:return brass
        if h>.84 and .28<abs(x)<.36:return pearl
        return mix(pink,berry,.17*(1-h))
    c.hull([(-1.83,.38,.84,.64,.65),(-1.72,.23,1,.87,.8),(-1.1,.19,1.08,.94,.86),(-.23,.19,1.01,.92,.82),(.85,.2,1.02,.92,.82),(1.4,.22,.93,.91,.77),(1.72,.31,.8,.82,.67),(1.84,.41,.69,.49,.42)],paint,48,.59,.085)
    cabin(c,[(-1.46,.92,1.13,.77,.71),(-1.16,.94,1.56,.82,.69),(-.78,.96,1.77,.84,.68),(-.08,.94,1.81,.85,.67),(.39,.95,1.69,.84,.63),(.88,.96,1.14,.77,.59),(.96,.95,1.01,.72,.56)],.87,((-.74,-.62),(.22,.31)),pearl,.36,-1.06)
    c.bumper(1.86,.365,.81,brass,.2,.04)
    c.bumper(-1.84,.37,.79,brass,.21,.045)
    c.smile(.53,1.86,.33,.10,navy,.055,.036)
    c.smile(.49,1.855,.24,.055,berry,.04,.021)
    for s in (-1,1):
        for z in (-1.12,1.12):
            c.wheel(s*.879,.365,z,.365,.147,brass,pearl,spokes=8)
            c.fender(s*.875,.365,z,.438,.181,pink,.02,pi-.02,.055,pearl)
            c.torus((s*1.028,.365,z),(s,0,0),.192,.016,brass,24,7)
            c.ball((s*1.054,.365,z),(.028,.08,.08),teal,12,8)
        c.handle(.945*s,.795,-.27,brass)
        c.bar((s*.78,1.1,.58),(s*1.05,1.23,.65),.027,brass)
        c.ball((s*1.095,1.24,.65),(.146,.09,.08),pink,16,9)
        c.ball((s*1.098,1.25,.592),(.115,.073,.035),ice,14,9)
        c.ball((s*.66,.74,-1.78),(.13,.135,.062),EMBER,16,8)
        for i in range(4):
            c.bar((s*(.95+.012*i),.43,i*.104-.25),(s*.953,.58,i*.104-.18),.018,bronze)
        # Goldene Lampenfassung, Eyeliner und geschwungene Wimpern
        cx=s*.535
        c.ball((cx,.919,1.515),(.35,.34,.30),berry,24,14)
        c.torus((cx,.935,1.716),(0,0,1),.264,.038,brass,36,9)
        c.ball((cx,.935,1.728),(.254,.248,.197),pearl,24,15)
        arc(c,cx,.936,1.781,.255,.03,pi-.03,navy,.032,20)
        arc(c,cx,.962,1.752,.28,.5,2.64,lilac,.04,18)
        for j in range(4):
            a=.21+j*.235
            x,y=cx+s*.248*cos(a),.94+.248*sin(a)
            c.tube([(x,y,1.799),(x+.07*s,y+.025,1.818),(x+s*(.135-j*.012),y+.105+j*.012,1.814)],[.024,.018,.004],navy,7)
        c.tube([(cx-s*.18,1.32,1.525),(cx,1.397,1.54),(cx+s*.22,1.357,1.422)],[.015,.043,.005],chestnut,9)
        for j in range(3):c.ball((s*(.53+.047*j),.601+.014*j,1.784-.02*j),.016,pearl,7,5)
        # Goldbraune Wellen hinter den Spiegeln, helle Strähnen entlang der Locken.
        for j in range(6):
            def strand(t):
                return (s*(.24+j*.083+.41*math.sin(1.8*t)+.07*sin(10*t+j*.53)),1.883-.041*j+.161*sin(4*t)-1.12*t*t,-.04-.091*j-1.64*t+.15*sin(t*6+j*.4))
            pts=[strand(i/20) for i in range(21)]
            radii=[.016+.142*(1-(i/21)**5) for i in range(21)]
            c.tube(pts,radii,[honey,champ,chestnut,honey,champ,honey][j],10)
            c.tube([(x+s*r*.81,y+r*.48,z+.03) for (x,y,z),r in zip(pts,radii)],.014,champ,6)
        c.tube([(s*.14,1.91,.16),(s*.67,1.91,.33),(s*.92,1.63,.19),(s*.94,1.33,-.18),(s*1.04,1.02,-.11),(s*1.08,.9,.025),(s*1.09,1,.14)],[.13,.155,.14,.118,.098,.064,.012],honey,12)
        c.torus((s*.965,1.405,.248),(1,0,0),.127,.019,brass,22,6)
        c.ball((s*.964,1.266,.248),(.047,.085,.046),GLOW,10,7)
    c.ball((0,1.77,-.32),(.875,.245,.82),honey,28,12)
    for j in range(9):
        x=(j-4)*.154
        c.tube([(x-.22,1.79,-.67),(x-.11,2.04-.32*x*x,-.23),(x,1.985-.33*x*x,.3),(x+.09,1.77+.14*x,.514),(x+.19,1.808+.145*x,.461)],[.063,.119,.099,.063,.008],[honey,champ,honey,chestnut][j%4],11)
    blossom(c,-.68,1.856,.46,.227,pearl)
    blossom(c,-.87,1.728,.36,.13,pink)
    c.torus((0,.855,1.677),(0,.3,1),.096,.015,brass,20,6)
    c.ball((0,.858,1.692),.073,teal,14,9)
    eye=Car('galaIris')
    eye.ball((0,0,0),(.127,.151,.059),navy,22,12)
    eye.ball((0,-.008,.025),(.111,.129,.051),teal,20,12)
    eye.ball((0,.016,.047),(.078,.098,.04),INK,18,11)
    eye.ball((-.038,.066,.081),.03,WHITE,12,8)
    eye.ball((.053,-.035,.079),.013,ice,8,6)
    lid=Car('galaLid')
    lid.ball((0,0,0),(.26,.253,.055),pink,22,12)
    lid.bar((-.24,0,.052),(.24,0,.052),.016,navy)

def rooftop():
    # 48 × 40 m, offene Einfahrt am Schacht, emaillierte Sternkarte als Tanzfläche.
    # Seitenflügel führen um den zentralen Aufzug herum.
    m=Plain("galaWing",.015)
    m.block((0,-.52,0),(20,1,6),sea,navy,True)
    m.prism(rect(0,0,9,2),rect(0,0,10,3),-1.6,-1.02,navy,brass)
    for i in range(-5,5):
        for j in range(-1,2):
            m.block((2*i+1,-.015,2*j),(1.975,.03,1.975),bronze,[rgb(55,46,74),rgb(60,52,79)][(i+j)%2])
    for h in (.28,1.08):
        m.bar((-9.8,h,-2.8),(9.8,h,-2.8),.07,brass)
        for side in (-1,1):
            m.bar((side*9.8,h,-2.8),(side*9.8,h,3.2),.07,brass)
    for j in range(6):
        x=-9.8+j*3.92
        m.bar((x,0,-2.8),(x,1.2,-2.8),.075,bronze)
        m.ball((x,1.25,-2.8),.12,HOT,12,8)
    m=Plain("galaDeck",.015)
    m.block((0,-.52,0),(48,1,40),sea,navy,True)
    m.prism(rect(0,0,22,18),rect(0,0,24,20),-1.6,-1.02,navy,brass)
    for i in range(-12,12):
        for j in range(-10,10):
            x,z=2*i+1,2*j+1
            color=[sea,teal,navy][(i+j)%3] if x*x+z*z<88 else [rgb(55,46,74),rgb(60,52,79)][(i+j)%2]
            m.block((x,-.015,z),(1.975,.03,1.975),bronze,color)
    for r in (3.4,8.6,9,9.3):
        m.torus((0,.014,0),(0,1,0),r,.034,brass if r!=9 else GLOW,112,6)
    for i in range(16):
        a=i*pi/8
        def point(d,w):return (d*sin(a)+w*cos(a),.024,d*cos(a)-w*sin(a))
        for s in (-1,1):
            m.face([point(.32,0),point(2.4,s*.53),point(8.43 if i%2==0 else 5.37,0)],brass if s==1 else copper)
    for s in (-1,1):
        for h in (.28,1.08):
            m.bar((s*23.8,h,-19.8),(s*23.8,h,19.8),.07,brass)
            m.bar((s*2.6,h,-19.8),(s*4.2,h,-19.8),.07,brass)
            m.bar((0,h,19.8),(s*23.8,h,19.8),.07,brass)
        for k in range(11):
            a=s*23.8
            z=3.96*k-19.8
            m.bar((a,0,z),(a,1.2,z),.075,bronze)
            m.ball((a,1.25,z),.12,HOT,8,6)
            if k%2==0:
                x=s*(2.6+2.12*k)
                m.bar((x,0,19.8),(x,1.2,19.8),.07,bronze)
    # Hängende Laternen in den fünf Farben der Biome
    for j,z in enumerate((-16,-5,6,17)):
        for s in (-1,1):
            m.turned((s*23,0,z),[(0,.41,bronze),(.5,.3,brass),(.7,.14,teal),(7.7,.14,brass),(8,.37,brass),(8.2,.11,HOT)],14)
        def cord(i):return (i*2.3,6.45+.016*i*i,z)
        m.tube([cord(i) for i in range(-10,11)],.042,brass,6)
        for i in range(-9,10):
            x,y,w=cord(i)
            m.turned((x,y,w),[(0,.05,brass),(-.14,.11,brass),(-.2,.23,[leaf,copper,champ,ice,GLOW][(i+j)%5]),(-.51,.19,brass),(-.55,.09,brass)],10)
    # Portal mit fünf Blütenbögen hinter dem DJ.
    for i in range(-2,3):
        x=i*7.8
        tone=[leaf,copper,brass,ice,teal][i+2]
        for j in range(4):
            r=3.68-j*.21
            arc(m,x,3.8,19.35,r,0,pi,tone if j%2 else brass,.078,32)
            for s in (-1,1):m.bar((x+s*r,0,19.35),(x+s*r,3.8,19.35),.084,brass)
        blossom(m,x,4.6,19.3,1.2,tone)
        m.bar((x,5.6,19.3),(x,7.36,19.3),.054,brass)
    m=Plain('galaPalm')
    m.turned((0,0,0),[(0,.66,brass),(.18,.73,teal),(.84,.9,brass),(.97,.93,navy),(1,.1,navy)],22)
    m.tube([(0,.8,0),(.07,2.4,0),(-.19,3.5,0),(0,4.1,0)],[.25,.17,.13,.15],copper,12)
    for i in range(11):
        a=i*2.4
        def leafpt(k,u):
            t=k/10
            d=2.2*t
            return (d*sin(a)+u*cos(a),4.1+sin(t*pi)*(1+i%3*.23)-t*(i%3*.52)+abs(u)*.42,d*cos(a)-u*sin(a))
        for k in range(10):
            for side in (-1,1):
                m.face([leafpt(k,0),leafpt(k,.37*side*sin(pi*k/10)),leafpt(k+1,.31*side*sin(pi*(k+1)/10)),leafpt(k+1,0)],leaf if side==1 else teal)
        m.ball((.34*cos(a),4+.13*cos(a*3),.34*sin(a)),.144,copper,8,5)
    m=Plain("galaSpeaker")
    m.block((0,1.85,0),(2.2,3.7,1.5),navy)
    for y,r in [(1.13,.91),(2.86,.59)]:
        m.torus((0,y,-.78),(0,0,1),r,.057,brass,36,7)
        m.torus((0,y,-.83),(0,0,1),r*.76,.107,sea,36,8)
        m.ball((0,y,-.8),(r*.5,r*.5,.23),teal,18,8)
        m.torus((0,y,-1),(0,0,1),r*.3,.027,GLOW,24,6)

def bar():
    m=Plain("galaBar")
    # Bedienseite +x, gerundete Theke, gestreiftes Sonnendach und beleuchtetes Flaschenregal
    for h,r,tone in [(0,1.7,bronze),(.18,1.59,sea),(1.18,1.79,brass),(1.29,1.8,pearl)]:
        p=oval(0,0,r,4.6,48)
        m.prism(p,p,h,h+(.12 if h!=.18 else 1),tone,tone,tone)
    for i in range(24):
        a=(i+.5)*pi/24
        x,z=1.6*sin(a),4.6*cos(a)
        m.bar((x,.2,z),(x,1.2,z),.041,brass)
    for s in (-1,1):
        m.bar((-1.15,0,s*3.2),(-1.15,4.64,s*3.2),.12,brass,12)
    for j in range(3):
        y=1.46+j*.85
        m.block((-1.14,y,0),(.66,.09,6.6),bronze,brass)
        for i in range(11):
            z=(i-5)*.54
            tone=[teal,berry,leaf,copper,ice][(j+i)%5]
            m.turned((-1.14,y+.05,z),[(0,.129,tone),(.17,.14,pearl),(.31,.14,tone),(.4,.13,tone),(.47,.055,tone),(.59,.055,brass),(.64,.066,brass),(.65,0,brass)],10)
    for k in range(32):
        def canopy(j,h,r):return (2.37*r*sin(j*pi/16),h,5.08*r*cos(j*pi/16))
        m.face([canopy(k,4.34,1),canopy(k+1,4.34,1),canopy(k+1,5.73,.14),canopy(k,5.73,.14)],pearl if k%2 else berry)
        m.bar(canopy(k,4.34,1),canopy(k+1,4.34,1),.059,brass)
    m.ball((0,5.74,0),(.39,.17,.76),brass,18,9)
    for i in (-3,-2,-1,1,2,3):
        m.turned((.76,1.415,i),[(0,.143,brass),(.032,.032,brass),(.24,.032,pearl),(.44,.19,berry),(.46,.19,berry),(.465,0,berry)],14)
        m.ball((.76,1.87,i+.17),.064,copper,8,6)

def ornaments():
    m=Plain('galaOrb')
    for j in range(14):
        for i in range(32):
            def at(x,y):
                a,b=(i+x)*pi/16,(j+y)*pi/14
                return (1.29*cos(a)*sin(b),1.29*cos(b),1.29*sin(a)*sin(b))
            m.face([at(.02,.02),at(.98,.02),at(.98,.98),at(.02,.98)],[ice,brass,pearl,GLOW,lilac,teal,champ][(i*11+j*5+i*j)%7])
    m.bar((0,1.29,0),(0,1.91,0),.044,brass)
    m=Plain('galaRing')
    m.torus((0,0,0),(0,1,0),.79,.188,pearl,44,12)
    for i in range(8):
        a=pi*i/4
        m.torus((.79*sin(a),0,.79*cos(a)),(cos(a),0,-sin(a)),.19,.038,copper,16,6)
    m=Plain('galaCrown')
    m.torus((0,1.26,-.32),(0,1,0),.58,.043,brass,34,8)
    for i in range(9):
        a=(i-4)*.343
        p=(.58*sin(a),1.26,.58*cos(a)-.32)
        q=(.82*sin(a),1.87+.34*cos(a*3),.82*cos(a)-.32)
        m.tube([p,q],[.087,.015],brass,9)
        m.ball(q,.09,ice if i%2 else pink,10,6)
    blossom(m,0,1.55,.41,.243,pink)
    m=Plain('galaBow')
    for s in (-1,1):
        m.ball((.202*s,.56,2.24),(.22,.128,.09),berry,18,10)
        m.bar((s*.062,.57,2.24),(s*.302,.631,2.323),.014,brass)
    m.ball((0,.561,2.322),.083,brass,14,9)
    m.turned((0,1.21,-.3),[(0,.46,navy),(.064,.46,navy),(.07,.304,berry),(.17,.304,brass),(.196,.304,navy),(.6,.335,navy),(.61,0,navy)],28)
    m=Plain("tipCoin")
    m.turned((0,0,0),[(0,0,champ),(.01,.12,honey),(.034,.12,brass),(.044,.1,champ),(.044,0,brass)],28)
    m=Plain("champCan")
    # Gerundeter Benzinkanister mit X-Prägung, Bügel und versiegeltem Hals.
    for h0,h1,r0,r1,col in [(0,.035,.15,.19,bronze),(.035,.075,.19,.2,brass),(.075,.46,.2,.2,teal),(.46,.51,.2,.17,brass),(.51,.55,.17,.13,sea)]:
        m.prism(oval(0,0,r0,r0*.71,32),oval(0,0,r1,r1*.71,32),h0,h1,col,col,col)
    for side in (-1,1):
        for j in (-1,1):m.bar((-.119,.14,.12*side),(.119,.4,.12*side),.016,champ,10) if j==1 else m.bar((-.119,.4,.12*side),(.119,.14,.12*side),.016,champ,10)
    m.tube([(-.15,.48,0),(-.15,.64,0),(-.12,.68,0),(-.04,.68,0),(-.02,.52,0)],.027,brass,12)
    m.turned((.092,.49,0),[(0,.077,sea),(.1,.065,brass),(.16,.047,berry),(.19,.064,brass),(.21,.064,navy),(.21,0,navy)],24)
    m=Plain("galaIce")
    m.turned((0,0,0),[(0,.264,bronze),(.04,.278,teal),(.3,.34,brass),(.34,.35,sea),(.46,.362,brass),(.49,.374,navy),(.489,0,navy)],32)
    for i in range(14):
        a=i*2.4
        m.box((.248*cos(a),.509+.035*sin(4*a),.248*sin(a)),(.132,.137,.134),ice if i%2 else pearl,(a,.3,a*.5))
    m.turned((0,.43,0),[(0,.155,sea),(.11,.157,pearl),(.29,.156,sea),(.39,.151,sea),(.46,.114,brass),(.55,.059,brass),(.712,.054,brass),(.75,.075,navy),(.751,0,navy)],28)
    m.ball((0,.633,.155),(.053,.067,.017),berry,10,8)
    for s in (-1,1):
        m.torus((s*.362,.34,0),(1,0,0),.085,.019,brass,16,6)

def sightseeing():
    m=Plain("eyeEnvelope",.008)
    m.ball((0,0,0),(11,11,11),pearl,96,60)
    # Radiale Iris mit dunklem Limbus, goldener Innenkante und zwei Lichtreflexen.
    for i in range(144):
        a,b=i*pi/72,(i+1)*pi/72
        for r,t,col in [(0,2.52,navy),(2.52,2.8,honey if i%3 else brass),(2.8,4.35,(sea,teal,ice,teal)[i*17%4]),(4.35,5.35,teal if i%3 else sea),(5.35,5.65,navy)]:
            m.face([(d*sin(k),d*cos(k),math.sqrt(121-d*d)+.13) for k,d in [(a,r),(a,t),(b,t),(b,r)]],col)
    for x,y,r in [(-1.85,2.52,1.08),(-.54,1.36,.41),(2,-2.61,.3)]:
        m.ball((x,y,math.sqrt(121-x*x-y*y)+.19),(r,r,.46),WHITE,24,14)
    for i in range(18):
        a=i*pi/9
        m.tube([(11.03*sin(a)*cos(t*.097),11.03*sin(t*.097),11.03*cos(a)*cos(t*.097)) for t in range(-14,15)],.036,brass,6) if min(i,18-i)>1 else None
    m=Plain('eyeGondola',.015)
    m.turned((0,-.96,0),[(0,4.38,navy),(.22,5.24,brass),(.7,5.75,bronze),(.96,5.85,chestnut),(.96,0,honey)],72)
    for k in range(8):
        m.torus((0,.082+k*.112,0),(0,1,0),5.78,.072,(brass,bronze,copper,honey)[k%4],80,7)
    m.torus((0,.97,0),(0,1,0),5.78,.14,navy,80,10)
    m.torus((0,8.35,0),(0,1,0),4.97,.145,brass,72,8)
    for i in range(64):
        a=i*pi/32
        def at(r,h):return (r*sin(a),h,r*cos(a))
        m.tube([at(5.83,-.2),at(5.83,1)],.057,chestnut,6)
        if i%8==4:
            m.tube([at(5.76,.7),at(4.97,8.35),at(6.7,10)],.07,bronze,8)
            m.ball(at(5.76,1.08),.21,brass,12,8)
            m.ball(at(5.87,-.15),(.32,.44,.32),HOT,12,8)
    m=Plain('tourCamera')
    m.turned((0,-.32,0),[(0,.27,navy),(.05,.28,brass),(.1,.1,navy),(.32,.1,navy)],24)
    m.box((0,.17,0),(.92,.56,.45),navy)
    for y in (-.08,.41):m.box((0,y,0),(.94,.065,.47),brass)
    m.box((-.29,.54,0),(.31,.18,.27),sea)
    m.box((-.29,.54,.144),(.27,.14,.025),WHITE)
    m.lathe((.06,.17,.22),(0,0,1),[(0,.246,teal),(.16,.233,brass),(.21,.236,navy),(.27,.229,navy),(.28,.183,brass),(.236,.15,sea),(.26,0,ice)],32)
sightseeing()

diva()
rooftop()
bar()
ornaments()
lumen.save(str(out),[m.build() for m in models])
