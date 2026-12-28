"""Ergänzende Modelle im Binärformat von Fernlicht.LoadMeshes. Python 3, ohne externe Pakete."""
from pathlib import Path
from math import sin, cos, tau, sqrt
from struct import pack

models = {}
def model(name):
    global vertices, faces
    vertices, faces = [], []
    models[name] = (vertices, faces)

def face(points, color):
    start = len(vertices)
    vertices.extend((*p, *color, 255) for p in points)
    for i in range(1,len(points)-1):
        faces.extend((start,start+i,start+i+1,start,start+i+1,start+i))

def mix(c,k):
    return tuple(min(255,round(x*k)) for x in c)

def tube(a,b,r,c,steps=12):
    d=[y-x for x,y in zip(a,b)]
    def unit(v):
        length=sqrt(sum(t*t for t in v))
        return [t/length for t in v]
    def cross(v,w):
        return [v[i-2]*w[i-1]-v[i-1]*w[i-2] for i in range(3)]
    axis=unit(d)
    u=unit(cross(axis,(0,1,0) if abs(axis[1])<.95 else (1,0,0)))
    v=cross(axis,u)
    def ring(p):
        return [tuple(x+r*(s*cos(tau*i/steps)+t*sin(tau*i/steps)) for x,s,t in zip(p,u,v)) for i in range(steps)]
    lo,hi=ring(a),ring(b)
    face(lo,c)
    face(hi,c)
    for i in range(steps):
        face([lo[i-1],lo[i],hi[i],hi[i-1]],mix(c,.87+.13*cos(tau*i/steps)))

def box(x,y,z,w,h,d,c):
    pts=[(x+(i%2-.5)*w,y+((i>>1)%2-.5)*h,z+(i//4-.5)*d) for i in range(8)]
    for j,ids in enumerate(((0,1,3,2),(4,5,7,6),(0,1,5,4),(2,3,7,6),(0,2,6,4),(1,3,7,5))):
        face([pts[i] for i in ids],mix(c,[.84,1,.7,1.08,.86,.92][j]))

ink=(28,38,53)
teal=(38,108,116)
gold=(242,165,55)
ivory=(240,235,207)
aqua=(102,244,235)
import random, uuid, wave
from math import pi, exp
rng=random.Random(2741)
coal=(32,26,34)
rust=(116,61,44)
fire=(255,96,12)
blue=(45,114,152)
white=(248,238,200)
rubber=(18,23,37)
metal=(94,119,128)
chrome=(191,214,209)
red=(205,55,48)

def oval(p,r,c,n=12,m=7):
    def at(i,j):
        a,b=i*tau/n,j*pi/m
        return (p[0]+r[0]*sin(b)*cos(a),p[1]+r[1]*cos(b),p[2]+r[2]*sin(b)*sin(a))
    for j in range(m):
        for i in range(n):
            pts=[at(i,j),at(i+1,j),at(i+1,j+1),at(i,j+1)]
            if j==0: pts.pop(0)
            if j==m-1: pts.pop()
            face(pts,mix(c,.92+.15*cos(j*pi/m)+.04*sin(i*3)))

def ring(p,r,thick,c,flat=False,n=18):
    def loc(i):
        a=tau*i/n
        return (p[0]+cos(a)*r,p[1]+(0 if flat else sin(a)*r),p[2]+(sin(a)*r if flat else 0))
    for i in range(n): tube(loc(i),loc(i+1),thick,c,6)

model('fieldLens')
tube((0,-.04,0),(0,.12,0),.017,ink)
ring((0,.2,0),.092,.014,gold)
tube((.052,.24,0),(.025,.27,0),.007,aqua)
model('fieldPad')
box(.13,0,0,.33,.022,.23,teal)
box(.13,.016,0,.31,.015,.21,ivory)
for j in range(5):
    box(.14,.025,j*.03-.07,.19-j*.008,.003,.006,metal)
for j in range(6):box(.021,.017,.03*j-.08,.015,.028,.009,ink)
model('fieldPen')
tube((0,-.06,0),(.03,.13,.024),.011,gold)
tube((0,-.065,0),(0,-.05,0),.006,ink)
model('benchPost')
tube((0,0,0),(0,.12,0),.51,teal)
tube((0,.12,0),(0,.94,0),.096,metal)
for y in (.16,.35,.74,.85):tube((0,y,0),(0,y+.04,0),.128,gold)
for s in [-1,1]:
    tube((0,.25,0),(.45*s,.1,0),.063,coal)
    tube((0,.62,0),(.25*s,.91,0),.039,teal)
model('panicMask')
# Aufgerissene Augen, kleine Pupillen, hochgezogene Brauen. Der Mund liegt in panicMouth und bewegt sich eigen.
for s in [-1,1]:
    oval((s*.088,.012,.178),(.068,.068,.026),(92,60,52),14,8)
    oval((s*.088,.012,.186),(.061,.062,.027),white,14,8)
    oval((s*.084,.01,.211),(.021,.024,.006),(66,112,140),10,6)
    oval((s*.084,.01,.2145),(.011,.0125,.005),ink,10,6)
    oval((s*.084-.007,.018,.218),(.005,.006,.003),(255,255,255),6,4)
    for j in range(4):
        a,b=j/4,(j+1)/4
        arch=lambda q:(s*(.034+.112*q),.106+.034*sin(q*2.3)-.012*q,.196-.03*q*q)
        tube(arch(a),arch(b),.0095-.001*j,(58,36,30),6)
    tube((s*.05,-.055,.2),(s*.075,-.062,.194),.004,(150,92,78),5)
model('panicMouth')
oval((0,0,0),(.058,.074,.02),(128,62,58),14,8)
oval((0,-.002,.006),(.049,.066,.02),(58,18,26),14,8)
oval((0,-.038,.0165),(.033,.025,.012),(222,96,98),12,6)
box(0,.044,.019,.056,.017,.012,(250,246,232))
box(0,-.054,.017,.036,.01,.01,(236,230,214))
for name,c in [('ashRail',coal),('ionRay',(158,231,255)),('rainLine',(142,193,248)),('mechArm',gold)]:
    model(name)
    tube((0,0,-.5),(0,0,.5),.5,c,7)
model('dropAqua')
oval((0,0,0),(.74,1.3,.74),(73,198,252),6,4)
model('walkDeck')
box(0,0,0,1,1,1,(70,58,50))
for s in [-1,1]:box(s*.473,.5,0,.033,.014,1,gold)
for i in range(6):box(0,.5,i/6-.42,.93,.018,.009,metal)
model('magmaBed')
box(0,0,0,1,1,1,(191,42,10))
for i in range(13):
    px=rng.uniform(-.45,.45)
    pz=rng.uniform(-.43,.43)
    oval((px,.51,pz),(.025+rng.random()*.06,.07,.07+rng.random()*.15),rng.choice([gold,fire,(255,197,47),rust]),6,4)
model('shellSign')
box(0,.95,0,.11,2,.11,rust)
box(0,1.7,0,1.55,1.18,.13,teal)
for s in [-1,1]:
    oval((0,1.7,.09*s),(.48,.28,.052),ivory)
    oval((.52,1.78,.09*s),(.135,.12,.064),ivory)
    for k in [-1,1]:box(.28*k,1.41,.09*s,.16,.17,.062,ivory)
model('burntBase')
for i in range(2):
    s=1 if i else -1
    box(s*8.33,.77,0,.45,1.56,18,coal)
    box(7*s,.37,0,1.65,.78,15.2,rust)
    box(7*s,.75,0,1.75,.08,15.2,coal)
    for j in range(6):
        x,z=8.2*s,j*3-7.5
        h=rng.uniform(1.7,5)
        box(x,h/2,z,.33,h,.31,metal)
        tube((x,h,z),(x-s*rng.uniform(.3,1.4),h+.35,z+.4),.088,rust)
box(0,.34,7,14,.86,1.3,rust)
for k in range(24):
    h=rng.uniform(1,3.8)
    box(k*.7-8,h/2,9.45,.68,h,.45,rng.choice([coal,rust,ink]))
for i in range(70):
    box(rng.choice([-1,1])*rng.uniform(5.3,7.3),.06,rng.uniform(-7,7),.26,.13,.25,rng.choice([coal,metal,rust]))

for kind,id in enumerate(['ruinRadio','ruinTape','ruinCD','ruinTube']):
    model(id)
    box(0,.32,0,.95,.62,.58,coal)
    box(0,.32,.298,.89,.53,.027,rust)
    if kind==0:
        tube((-.23,.59,0),(-.54,1.25,0),.016,metal)
        for i in range(7):box(-.17,.145+.052*i,.32,.44,.03,.02,ink)
        box(.23,.41,.327,.31,.165,.02,ivory)
        tube((.22,.21,.3),(.22,.21,.38),.083,coal)
    if kind==1:
        box(0,.34,.33,.67,.34,.06,ink)
        for s in [-1,1]:
            tube((s*.17,.33,.34),(s*.17,.33,.39),.104,chrome)
            tube((s*.17,.33,.39),(s*.17,.33,.41),.047,coal)
        for k in range(6):box(k*.116-.287,.102,.36,.078,.05,.06,ivory if k else red)
    if kind==2:
        box(0,.33,.32,.76,.14,.08,ink)
        box(0,.28,.56,.63,.064,.56,metal)
        tube((0,.32,.59),(0,.34,.59),.236,aqua,20)
        tube((0,.344,.59),(0,.35,.59),.066,coal)
    if kind==3:
        oval((-.076,.32,.33),(.34,.26,.12),metal)
        for i in range(7):tube((.02,.37,.467),(.25*cos(i*2),.34+.236*sin(i*2),.414),.009,coal,5)
        for i in range(2):tube((.347,.21+.22*i,.31),(.347,.21+.22*i,.39),.06,ivory,8)
        for s in [-1,1]:tube((0,.61,0),(.36*s,.97,0),.013,chrome)
model('ruinMast')
for s in [-1,1]:
    tube((s*.39,0,0),(s*.15,4,0),.064,coal)
    tube((s*.15,4,0),(.9+s*.15,4.55,.3),.059,rust)
    for i in range(6):tube((s*(.39-i*.04),i*.64,0),(-s*(.35-i*.04),i*.64+.64,0),.024,metal)
tube((.24,4.1,.08),(1.83,3.91,.37),.055,coal)
model('charScale')
oval((0,0,0),(.48,.43,.45),(54,41,43))
for i in range(8):
    a=pi*i/8
    oval((.37*cos(a),.33*sin(a),.08),(.092,.122,.29),rust if i%3==0 else coal,7,4)
model('charHead')
oval((0,.14,.1),(.48,.26,.58),coal)
oval((0,.13,.47),(.39,.17,.33),rust)
for s in [-1,1]:
    oval((s*.29,.293,.3),(.109,.065,.114),gold)
    oval((s*.29,.307,.385),(.019,.065,.035),ink)
    tube((s*.2,.04,.62),(s*.199,-.16,.65),.027,ivory)
    oval((.14*s,.24,.673),(.049,.035,.056),ink,6,4)
model('charJaw')
oval((0,-.105,.28),(.42,.12,.51),coal)
oval((0,-.035,.33),(.34,.063,.425),(118,36,51))
model('radioBump')
oval((0,0,0),(1,.81,1),coal)
box(0,.58,0,.75,.66,.63,rust)
tube((.24,.81,0),(.55,1.09,0),.045,coal)
box(0,.93,0,.31,.058,.17,aqua)
model('rescueRadio')
box(0,0,0,.34,.53,.2,teal)
tube((-.1,.21,0),(-.1,.79,0),.016,chrome)
oval((-.1,.8,0),(.036,.04,.036),fire)
for s in [-1,1]:
    box(0,.113,.11*s,.27,.12,.027,aqua)
    for i in range(4):box(0,-.05-i*.042,.11*s,.24,.022,.024,ink)
model('mechFly')
oval((0,0,0),(.87,.64,1.2),teal,20,10)
oval((0,.09,1.08),(.75,.56,.57),gold,18,9)
for i in range(8):
    r=.48-.039*i
    oval((0,.06*i,-1-i*.47),(r,r,.41),gold if i%2 else blue)
for s in [-1,1]:
    oval((.46*s,.21,1.39),(.35,.34,.31),aqua,10,7)
    oval((.48*s,.23,1.61),(.18,.2,.11),ink)
    oval((.48*s,.265,1.703),(.111,.11,.044),aqua)
    tube((s*.24,.44,1.41),(s*.44,.8,1.72),.032,coal)
    for j in range(2):
        pts=[(s*.42,.32,.58-j*.87),(s*2.7,.28,1.22-j*1.94),(s*3.13,.37,1-j*2.21),(s*2.67,.24,.58-j*2.42),(s*.42,.28,.26-j*.89)]
        face(pts,(142,203,222))
        for a,b in zip(pts,pts[1:]): tube(a,b,.037,metal,6)
        for p in pts[1:4]:tube(pts[0],p,.014,teal,5)
tube((0,.41,0),(0,1.18,0),.112,metal)
tube((0,.59,0),(0,.88,0),.36,ink)
tube((0,.74,0),(0,.8,0),.37,gold)
model('mainRotor')
for s in [-1,1]:
    for j in range(2):
        box(0 if j else s*.51,0,s*.51 if j else 0,.103 if j else .98,.043,.98 if j else .103,ink)
        box(0 if j else s*.936,.001,s*.936 if j else 0,.107 if j else .09,.046,.09 if j else .107,gold)
oval((0,.061,0),(.15,.168,.15),gold)
model('flyClaw')
oval((0,0,0),(.116,.115,.115),ink)
for s in [-1,1]:tube((0,0,0),(0,-.15,.133*s),.041,gold)
model('iceHoop')
ring((0,0,0),1,.041,aqua,True)
model('motorLand')
tube((0,-2,0),(0,0,0),138,(72,74,87),64)
for lane in range(-5,6):
    x=lane*8
    for z in range(-8,9):
        box(x,.008,z*6,.21,.012,3.8,(235,178,90))
model('spaceDome')
oval((0,0,0),(1,1,1),(13,15,34),32,18)
for i in range(580):
    a,b=rng.uniform(-pi,pi),rng.uniform(-1.45,1.45)
    p=(cos(a)*cos(b)*.92,sin(b)*.92,sin(a)*cos(b)*.92)
    box(*p,.001,.001,.001,rng.choice([aqua,white,gold]))
for name,c in [('knightOrb',(40,129,130)),('passingOrb',(184,85,54)),('roadGlobe',(58,65,84))]:
    model(name)
    oval((0,0,0),(1,1,1),c,26,15)
    for i in range(-2,3):
        h=i*.18
        ring((0,h,0),sqrt(1-h*h),.021,gold if name=='roadGlobe' else mix(c,1.6),True,32)
    if name=='knightOrb':
        for s in [-1,1]:
            box(.12*s,1.04,0,.13,.27,.11,ivory)
            box(.12*s,1.24,0,.14,.12,.13,red)
        box(0,.99,0,.23,.17,.1,rust)

def wheels(width,length,r,w,bike=False):
    for k in [-1,1]:
        for s in ([0] if bike else [-1,1]):
            x=width*s
            z=length*k
            for scale,depth,c in [(1,w,rubber),(.65,w*1.04,chrome),(.4,w*1.09,ink),(.24,w*1.12,gold)]:
                tube((x-depth,r,z),(x+depth,r,z),r*scale,c,14)
model('littleCar')
wheels(.825,1.16,.386,.158)
box(0,.56,0,1.74,.47,3.78,red)
box(0,.87,-.04,1.73,.26,3.5,(241,85,32))
box(0,1.13,-.17,1.49,.62,1.96,ink)
box(0,1.19,.824,1.36,.41,.05,blue)
box(0,1.46,-.17,1.64,.12,2.14,white)
for s in [-1,1]:
    box(.76*s,1.18,.34,.035,.43,.84,blue)
    box(.76*s,1.18,-.64,.035,.43,.84,blue)
    tube((.55*s,.72,1.85),(.55*s,.72,1.944),.153,ivory)
    box(.51*s,.65,-1.91,.37,.14,.08,fire)
box(0,.485,1.926,1.86,.13,.13,chrome)
box(0,.715,1.912,.64,.17,.08,ink)
model('bigRig')
wheels(1.02,1.99,.53,.2)
box(0,.69,0,2.08,.46,5.86,ink)
box(0,1.86,-1,2.26,2.3,4.07,metal)
for i in range(11):box(0,1.96,i*.36-2.8,2.33,1.97,.057,chrome)
box(0,1.65,2.03,2.25,2.12,1.875,teal)
box(0,2.11,2.07,2.27,.83,1.85,ink)
box(0,2.77,2.04,2.37,.19,1.94,gold)
for s in [-1,1]:
    box(.81*s,1.16,2.989,.5,.18,.057,white)
    box(.51*s,2.104,3.004,.96,.688,.046,blue)
    tube((s*1.171,.98,1.25),(s*1.171,3.24,1.25),.082,chrome)
for j in range(6):box(0,.911+j*.109,3.003,.94,.065,.09,chrome)
model('motorBike')
wheels(0,.8,.345,.098,True)
for s in [-1,1]:
    tube((s*.128,.35,.8),(s*.128,1.24,.47),.038,chrome)
    tube((s*.128,.35,-.8),(s*.128,.46,.23),.048,metal)
    tube((s*.14,.38,-.72),(s*.14,.91,-.36),.04,red)
    tube((s*.15,.38,-.28),(s*.15,1.03,.47),.043,red)
tube((-.42,1.2,.51),(.42,1.2,.51),.045,rubber)
oval((0,.93,.14),(.21,.22,.38),gold)
box(0,.856,-.38,.39,.148,.648,rubber)
box(0,.56,0,.415,.46,.45,metal)
tube((0,1,.56),(0,1,.7),.136,white)
tube((.243,.312,-.11),(.243,.443,-.98),.079,chrome)
model('rideToy')
wheels(.196,.295,.118,.053)
oval((0,.182,0),(.244,.135,.48),red)
box(0,.252,-.08,.327,.055,.325,ink)
oval((0,.254,.258),(.198,.139,.205),red)
tube((0,.266,.231),(0,.48,.195),.034,white)
ring((0,.487,.195),.134,.024,white,True)
for s in [-1,1]:oval((s*.109,.264,.415),(.048,.04,.034),white,7,5)


# ---------------------------------------------------------------- KI-PLAN: Sitz, Schmetterlinge, Trümmer, Schrottplatz

def star(p,r,c,k=.42,n=5,d=.3):
    rim=[(p[0]+r*(1 if i%2==0 else k)*sin(pi*i/n),p[1]+r*(1 if i%2==0 else k)*cos(pi*i/n),p[2]) for i in range(2*n)]
    for i in range(2*n):
        q=rim[(i+1)%(2*n)]
        for z in (-1,1):face([(p[0],p[1],p[2]+z*d*r),rim[i],q],mix(c,.86+.2*(i%2)))

def rock(p,r,c,n=9,m=6,rough=.28):
    grid=[[1+rng.uniform(-rough,rough) for i in range(n)] for j in range(m+1)]
    def at(i,j):
        a,b=i*tau/n,j*pi/m
        k=grid[0 if j==0 else m if j==m else j][0 if j in (0,m) else i%n]
        return (p[0]+r[0]*k*sin(b)*cos(a),p[1]+r[1]*k*cos(b),p[2]+r[2]*k*sin(b)*sin(a))
    for j in range(m):
        for i in range(n):
            pts=[at(i,j),at(i+1,j),at(i+1,j+1),at(i,j+1)]
            if j==0: pts.pop(0)
            if j==m-1: pts.pop()
            face(pts,mix(c,rng.uniform(.8,1.18)))

def slab(points,z0,z1,c):
    """Umriss in y und z, ausgezogen über x."""
    lo=[(z0,*p) for p in points]; hi=[(z1,*p) for p in points]
    face(lo,mix(c,.85)); face(hi,mix(c,.85))
    for i in range(len(points)):
        k=i-1
        flat=abs(points[i][0]-points[k][0])<abs(points[i][1]-points[k][1])
        face([lo[k],lo[i],hi[i],hi[k]],mix(c,1.08 if flat else .94))

# Eine Hälfte des Pilotensitzes, +x-Seite. Ursprung in der Klappe, der Sitz hängt darunter, die Beine zeigen nach oben.
model('ufoSeatHalf')
leather,seam=(150,42,62),(206,78,84)
box(.25,-.6,0,.48,.13,.86,leather)
box(.25,-.69,0,.42,.07,.78,seam)
box(.25,-1.1,-.42,.48,.92,.13,leather)
for i in range(3):box(.25,-.86-.26*i,-.345,.41,.2,.05,seam)
box(.22,-1.66,-.4,.34,.22,.14,seam)
box(.55,-.86,.02,.1,.09,.74,gold)
tube((.55,-.55,-.28),(.55,-.86,-.28),.035,chrome,8)
oval((.55,-.94,.33),(.055,.06,.055),aqua,8,6)
for z in (-.3,.3):
    tube((.4,-.54,z),(.62,-.04,z*1.5),.04,chrome,8)
    oval((.62,-.03,z*1.5),(.085,.045,.085),ink,8,5)
tube((.4,-.3,-.3),(.4,-.3,.3),.026,gold,6)
box(.012,-.6,0,.02,.12,.8,gold)

for name,c,d in [('flutterWingA',(255,146,38),(60,26,40)),('flutterWingB',(72,186,255),(24,34,82)),('flutterWingC',(244,92,176),(74,22,74))]:
    model(name)
    # Ein Flügelpaar einer Seite, Gelenk am Ursprung, +x außen
    up=[(0,0,.02),(.1,0,.17),(.24,0,.23),(.3,0,.15),(.24,0,.03),(.06,0,-.02)]
    low=[(0,0,-.01),(.2,0,-.02),(.23,0,-.11),(.14,0,-.2),(.04,0,-.11)]
    for shape in (up,low):
        face(shape,d)
        mid=[sum(q[i] for q in shape)/len(shape) for i in range(3)]
        for h in (.004,-.004):face([(mid[0]+(q[0]-mid[0])*.74,h,mid[2]+(q[2]-mid[2])*.74) for q in shape],c)
        for h in (.007,-.007):face([(mid[0]+(q[0]-mid[0])*.3+.03,h,mid[2]+(q[2]-mid[2])*.3) for q in shape],white)
model('flutterBody')
oval((0,0,0),(.02,.022,.1),ink,8,6)
oval((0,.008,.105),(.026,.026,.026),(70,48,58),8,6)
for s in (-1,1):
    tube((s*.01,.02,.12),(s*.045,.075,.19),.004,ink,5)
    oval((s*.045,.078,.192),(.009,.009,.009),gold,6,4)

model('skyRock')
rock((0,0,0),(1,.86,.94),(116,96,98))
for i in range(6):
    a,b=rng.uniform(0,tau),rng.uniform(-.8,.8)
    q=(cos(a)*cos(b),sin(b),sin(a)*cos(b))
    rock(tuple(t*.92 for t in q),(.22,.2,.22),(74,60,70),6,4)
model('skyStar')
star((0,0,0),1,(255,214,82))
star((0,0,0),.72,(255,246,190),.42,5,.46)
for s in (-1,1):
    for z in (-1,1):oval((s*.13,.05,z*.37),(.04,.085,.03),ink,7,5)
model('skyShip')
oval((0,0,0),(1.1,.42,2.6),(206,214,226),16,8)
oval((0,.3,.75),(.55,.36,.8),(72,190,226),12,7)
for s in (-1,1):
    face([(s*.8,0,.7),(s*2.7,-.12,-1.2),(s*2.7,-.12,-1.9),(s*.8,0,-1.4)],(226,74,60))
    tube((s*2.68,-.12,-2.2),(s*2.68,-.12,-.6),.2,metal,10)
    oval((s*2.68,-.12,-2.25),(.16,.16,.1),(120,236,255),8,5)
    tube((s*.55,.05,-2.1),(s*.55,.05,-2.75),.3,ink,12)
    oval((s*.55,.05,-2.76),(.23,.23,.1),fire,10,5)
box(0,.62,-1.5,.12,.9,.9,(226,74,60))
ring((0,-.1,0),1.18,.07,gold,True,20)

# Lebendige Fahrzeuge. Vorne ist +z, die Lampen fehlen: Dort sitzen die Augen carEye.
model('carEye')
oval((0,0,0),(.2,.2,.13),(250,248,236),14,8)
oval((0,0,.095),(.105,.115,.05),(58,150,196),12,7)
oval((0,0,.128),(.058,.066,.026),ink,10,6)
oval((-.032,.04,.146),(.02,.022,.012),(255,255,255),7,4)
model('carLid')
# Oberlid mit Braue, Drehpunkt in der Augenmitte
for j in range(5):
    a,b=pi*j/5,pi*(j+1)/5
    face([(.225*cos(a),.225*sin(a),-.02),(.225*cos(b),.225*sin(b),-.02),(.16*cos(b),.225*sin(b)*.55,.15),(.16*cos(a),.225*sin(a)*.55,.15)],(116,112,120))
tube((-.2,.13,.12),(.2,.13,.12),.035,coal,6)

def grin(y,z,w,mood,c=ink):
    for j in range(8):
        a,b=j/4-1,(j+1)/4-1
        tube((a*w,y+mood*a*a,z-.05*a*a),(b*w,y+mood*b*b,z-.05*b*b),.035,c,6)

def rusty(x,y,z,w,h,d,c,n=5):
    box(x,y,z,w,h,d,c)
    for i in range(n):
        s=rng.choice([-1,1])
        box(x+s*w*.5,y+rng.uniform(-.3,.3)*h,z+rng.uniform(-.4,.4)*d,.03,rng.uniform(.2,.45)*h,rng.uniform(.08,.2)*d,rng.choice([rust,(88,48,38),(150,86,50)]))

model('junkCar')
pale=(118,138,122)
for i,(px,pz) in enumerate([(-.8,1.15),(.8,1.15),(-.8,-1.15),(.8,-1.15)]):
    if i==3:
        box(px,.17,pz,.42,.34,.42,(150,104,62)) # vierter Reifen fehlt, dort liegt ein Holzklotz
        continue
    tube((px-.12,.31,pz),(px+.12,.31,pz),.31,rubber,11)
    tube((px-.13,.31,pz),(px+.13,.31,pz),.15,rust,9)
rusty(0,.6,0,1.68,.42,3.5,pale,9)
rusty(0,.86,1.1,1.56,.14,1.24,(134,92,66),3)
rusty(0,.86,-1.25,1.56,.14,.96,pale,3)
slab([(.9,.62),(1.42,.2),(1.44,-.68),(.9,-.98)],-.7,.7,(84,98,98))
for s in (-1,1):box(.705*s,1.14,-.2,.03,.36,.84,(42,50,60))
for i in range(5):tube((-.2,1.2,.41),(-.2+.3*cos(i*1.3),1.2+.17*sin(i*1.3),.41-.06*sin(i*1.3)),.008,white,4)
box(-.32,.92,1.12,.5,.02,.44,(172,166,150))
box(.05,.47,1.8,1.8,.12,.1,metal)
tube((-.86,.4,1.86),(.2,.5,1.86),.05,rust,6)
grin(.62,1.79,.42,-.12)
for s in (-1,1):tube((.55*s,.74,1.68),(.55*s,.74,1.78),.2,(76,66,68),12)
tube((-.4,.3,-1.7),(-.4,.22,-2),.055,rust,7)
box(.5,.93,-1.3,.3,.02,.24,(196,184,150))
model('junkVan')
for s in (-1,1):
    for z in (-1.2,1.25):
        tube((.8*s-.13,.35,z),(.8*s+.13,.35,z),.35,rubber,11)
        tube((.8*s-.14,.35,z),(.8*s+.14,.35,z),.16,rust,9)
rusty(0,1.05,-.35,1.8,1.35,3.1,(140,128,104),10)
rusty(0,.8,1.55,1.74,.8,.9,(98,116,126),4)
slab([(1.2,1.6),(1.72,1.15),(1.72,.9),(1.2,.9)],-.8,.8,(46,56,66))
box(0,1.78,-.4,1.6,.12,2.6,(168,150,118))
for i,c in enumerate([(120,82,52),(92,102,84),(160,120,70)]):box(-.4+.42*i,1.98,-.5+.3*i,.46,.34,.5,c)
box(0,.46,2.02,1.86,.13,.1,rust)
grin(.68,2.02,.4,-.13)
for s in (-1,1):tube((.6*s,.95,1.96),(.6*s,.95,2.03),.21,(70,62,62),12)
box(.5,1.15,-1.92,.6,.8,.04,(94,82,72))
model('junkPlane')
oval((0,.95,-.3),(.52,.5,2.1),(170,140,86),14,9)
box(0,1.0,.55,4.6,.09,.86,(148,72,54))
box(-1.45,1.05,.55,.7,.03,.5,(184,176,152))
box(0,1.72,.55,3.7,.08,.8,(120,60,50))
for s in (-1,1):
    for z in (.3,.8):tube((s*1.3,1,z),(s*1.3,1.72,z),.03,metal,6)
    tube((s*.35,.6,.75),(s*.62,.24,.8),.04,metal,6)
    tube((s*.6,.24,.8),(s*.72,.24,.8),.24,rubber,10)
    box(s*.55,1.0,-2.15,.95,.06,.46,(148,72,54))
box(0,1.4,-2.2,.07,.75,.5,(148,72,54))
box(0,1.38,-.5,.46,.2,.5,(52,62,70))
tube((0,.95,1.62),(0,.95,1.86),.44,metal,14)
grin(.68,1.8,.24,-.09)
model('planeProp')
tube((0,0,-.05),(0,0,.08),.07,chrome,8)
for s in (-1,1):box(s*.42,0,0,.78,.13,.03,(112,70,42))
model('coinCup')
# Pappbecher mit Münzen
for i in range(12):
    a,b=i*tau/12,(i+1)*tau/12
    for lo,hi,rl,rh,c in [(0,.1,.075,.088,(214,208,190)),(.1,.16,.088,.097,(202,66,58)),(.16,.25,.097,.11,(214,208,190))]:
        face([(rl*cos(a),lo,rl*sin(a)),(rl*cos(b),lo,rl*sin(b)),(rh*cos(b),hi,rh*sin(b)),(rh*cos(a),hi,rh*sin(a))],c)
tube((0,.18,0),(0,.2,0),.095,(70,54,50),12)
for i in range(6):
    a=i*2.1
    tube((.05*cos(a),.2+.011*i,.05*sin(a)),(.05*cos(a),.212+.011*i,.05*sin(a)),.034,gold if i%3 else chrome,10)
model('begBoard')
tube((0,0,0),(0,.75,0),.025,(120,82,50),6)
box(0,.86,.02,.78,.44,.03,(190,150,98))
# Reine Bildsprache: Münze, Pfeil, Zapfsäule
tube((-.25,.87,.03),(-.25,.87,.05),.09,gold,12)
box(-.05,.87,.042,.16,.035,.01,ink)
face([(.03,.93,.045),(.03,.81,.045),(.11,.87,.045)],ink)
box(.24,.85,.042,.13,.23,.01,red)
box(.24,.9,.05,.08,.06,.01,ivory)

def racer(body,stripe,wing):
    for s in (-1,1):
        for z in (1.3,-1.25):
            tube((.86*s-.17,.36,z),(.86*s+.17,.36,z),.36,rubber,16)
            for r,c in ((.27,chrome),(.21,ink),(.08,gold)):tube((.86*s-.175-.004*(r<.2),.36,z),(.86*s+.175+.004*(r<.2),.36,z),r,c,14)
            for k in range(5):
                a=k*tau/5
                tube((.86*s+.18*s,.36,z),(.86*s+.18*s,.36+.25*sin(a),z+.25*cos(a)),.022,chrome,5)
    slab([(.22,2.15),(.42,2.24),(.6,1.95),(.78,.75),(.82,-1.3),(.86,-2.1),(.3,-2.12)],-.9,.9,body)
    slab([(.76,.85),(1.16,.05),(1.18,-.62),(.86,-1.65)],-.66,.66,(24,34,52))
    slab([(1.165,.06),(1.21,.02),(1.21,-.62),(1.17,-.64)],-.6,.6,body)
    for s in (-1,1):
        box(.22*s,.815,1.15,.13,.02,.9,stripe)
        box(.22*s,1.215,-.3,.13,.02,.6,stripe)
        box(.92*s,.42,0,.05,.17,1.7,stripe)
        box(.62*s,.66,-2.13,.42,.08,.04,(255,60,50))
        tube((.3*s,.34,-2.08),(.3*s,.34,-2.24),.07,chrome,10)
        box(.95*s,.94,.42,.17,.1,.1,body)
    if wing:
        box(0,1.24,-1.95,1.84,.05,.42,ink)
        for s in (-1,1):box(.6*s,1.03,-1.95,.06,.4,.2,ink)
    box(0,.2,2.2,1.86,.05,.3,ink)
    grin(.38,2.24,.4,.12,ivory)
model('sportCar')
racer((232,38,62),white,True)
model('superCar')
racer((255,190,20),ink,True)
model('luxCar')
racer((34,196,206),(255,255,255),False)
model('jetPlane')
oval((0,1,-.2),(.5,.48,2.5),(240,244,250),16,9)
oval((0,1.33,.35),(.33,.26,.75),(40,120,170),12,7)
for s in (-1,1):
    face([(s*.3,.95,.9),(s*2.6,1.0,-.4),(s*2.6,1.0,-.9),(s*.3,.95,-.5)],(255,190,20))
    face([(s*.2,1.1,-1.9),(s*1.05,1.12,-2.5),(s*1.05,1.12,-2.8),(s*.2,1.1,-2.5)],(255,190,20))
    tube((s*.4,.6,.5),(s*.62,.22,.5),.035,chrome,6)
    tube((s*.58,.2,.5),(s*.7,.2,.5),.2,rubber,12)
slab([(1.3,-1.8),(2.2,-2.5),(2.2,-2.85),(1.2,-2.5)],-.04,.04,(232,38,62))
tube((0,1,2.05),(0,1,2.34),.3,gold,14)
grin(.76,2.16,.2,.07)

# Schrottplatz
model('scrapField')
box(0,-.05,0,62,.1,74,(92,78,66))
for i in range(120):
    px,pz=rng.uniform(-30,30),rng.uniform(-36,36)
    box(px,.012,pz,rng.uniform(.4,3.4),.02,rng.uniform(.4,3),rng.choice([(78,66,58),(108,90,72),(66,56,52),(122,92,66)]))
for i in range(60):
    px,pz=rng.uniform(-30,30),rng.uniform(-36,36)
    if abs(px)<7 and abs(pz)<8:continue
    c=rng.choice([rust,metal,coal,(150,86,50)])
    if i%3:box(px,.08,pz,rng.uniform(.2,.6),.16,rng.uniform(.2,.7),c)
    else:tube((px,.06,pz),(px,.2,pz),.3,rubber,9)
model('richField')
box(0,-.05,0,62,.1,74,(64,176,96))
box(0,.02,0,13,.05,74,(38,40,58))
for s in (-1,1):
    box(6.4*s,.05,0,.3,.05,74,gold)
    box(9*s,.045,0,4.6,.06,74,(232,226,212))
for i in range(18):box(0,.05,4*i-34,.24,.02,2.1,white)
for i in range(9):
    for s in (-1,1):
        pz=8*i-32
        tube((10.6*s,0,pz),(10.6*s,2.8,pz),.12,(136,90,58),7)
        for j in range(7):
            a=j*tau/7
            face([(10.6*s,2.8,pz),(10.6*s+.7*cos(a+.3),3.2,pz+.7*sin(a+.3)),(10.6*s+1.7*cos(a),2.5,pz+1.7*sin(a)),(10.6*s+.7*cos(a-.3),3.1,pz+.7*sin(a-.3))],(52,190,92))
model('crashCrater')
# Geschwärzte Mulde mit aufgeworfenem Rand
n=28
def rim(i,r,h):
    k=1+.09*sin(i*5.1)+.07*sin(i*2.3+1)
    a=i%n*tau/n
    return (r*k*cos(a),h*(1+.3*sin(i%n*3.7)),r*k*sin(a))
bands=[(0,.03),(.45,.05),(.78,.34),(.95,.62),(1.12,.36),(1.42,.012)]
tones=[(34,26,30),(48,34,34),(86,56,44),(118,88,66),(96,76,62)]
for j in range(5):
    for i in range(n):
        q=[rim(i,*bands[j]),rim(i+1,*bands[j]),rim(i+1,*bands[j+1]),rim(i,*bands[j+1])]
        face(q[1:] if j==0 else q,mix(tones[j],rng.uniform(.85,1.12)))
for i in range(22):
    a=rng.uniform(0,tau); r=rng.uniform(.9,1.7)
    rock((r*cos(a),.1,r*sin(a)),(rng.uniform(.03,.11),)*3,rng.choice([rust,(92,70,58),metal]),6,4)
model('scrapHeap')
rock((0,.4,0),(3.1,1.5,2.7),(86,66,56),12,6,.2)
for i in range(110):
    a=rng.uniform(0,tau); q=rng.random()
    r=3*q**.6; h=1.9*(1-q**1.4)+.1
    px,pz=r*cos(a),r*sin(a)*.86
    kind=rng.random()
    c=rng.choice([rust,metal,(150,86,50),(98,116,126),(186,64,52),(214,162,66),(118,138,122)])
    if kind<.55:box(px,h,pz,rng.uniform(.25,1),rng.uniform(.1,.4),rng.uniform(.25,.9),c)
    elif kind<.75:
        t=rng.uniform(-.2,.2)
        tube((px,h,pz),(px+.18,h+.1+t,pz+.1),.32,rubber,10)
        tube((px-.005,h,pz),(px+.185,h+.1+t,pz+.1),.15,chrome,8)
    else:tube((px,h,pz),(px+rng.uniform(-.9,.9),h+rng.uniform(.2,.9),pz+rng.uniform(-.9,.9)),.05,c,6)
for s in (-1,1):
    rusty(s*.9,1.75+.4*s,.2*s,1.4,.4,2.3,(98,116,126) if s>0 else (170,72,54),5)
    box(s*.9,2.1+.4*s,.1*s,1.1,.36,1.1,(50,58,66))
model('digBase')
for s in (-1,1):
    slab([(.1,1.7),(.5,1.95),(.86,1.6),(.86,-1.6),(.5,-1.95),(.1,-1.7)],s*1.05-.28,s*1.05+.28,ink)
    for i in range(9):box(s*1.05,.88,i*.42-1.7,.6,.05,.17,metal)
    for i in range(4):tube((s*1.34,.45,i*.8-1.2),(s*1.36,.45,i*.8-1.2),.24,metal,9)
tube((0,.8,0),(0,1.1,0),.8,coal,16)
box(0,1.6,-.4,2.3,1,2.7,(244,170,34))
box(0,1.9,-1.55,2.2,.9,.6,coal)
box(-.62,2.3,.35,.95,1.6,1.3,(244,170,34))
box(-.62,2.45,.36,.99,.95,1.1,(48,86,108))
box(-.62,2.5,1.01,.8,.95,.03,(60,110,134))
model('digArm')
# Ursprung am Gelenk des Auslegers
yell=(244,170,34)
for a,b,r in [((0,0,0),(0,2.4,2),.2),((0,2.4,2),(0,1.5,4.1),.16)]:tube(a,b,r,yell,6)
tube((0,.4,.8),(0,1.8,1.9),.08,chrome,8)
tube((0,2.7,2.2),(0,1.9,3.7),.06,chrome,8)
oval((0,2.4,2),(.27,.27,.27),coal,8,6)
slab([(1.65,3.9),(1.5,4.5),(.8,4.75),(.45,4.35),(.6,3.8)],-.5,.5,coal)
for i in range(4):box(i*.28-.42,.43,4.3,.1,.2,.14,chrome)
model('craneBase')
for s in (-1,1):
    for z in (-2.4,-1.3,1.4,2.5):
        tube((s*1.05-.2,.5,z),(s*1.05+.2,.5,z),.5,rubber,12)
        tube((s*1.05-.21,.5,z),(s*1.05+.21,.5,z),.22,yell,9)
    for z in (-2,2):
        box(s*1.9,.7,z,1.5,.16,.2,coal)
        tube((s*2.5,0,z),(s*2.5,.75,z),.09,chrome,8)
        tube((s*2.5,0,z),(s*2.5,.08,z),.3,ink,10)
box(0,.95,0,2.3,.5,6.6,(226,74,48))
box(0,1.6,2.75,2.2,1.1,1.1,(226,74,48))
box(0,1.8,3.31,1.9,.6,.04,(52,92,116))
tube((0,1.2,-.6),(0,1.55,-.6),.95,ink,16)
box(.65,2.1,-.3,.85,1.1,1.3,(226,74,48))
box(.65,2.2,-.28,.89,.6,1.1,(52,92,116))
box(0,1.95,-2,1.7,.8,1,coal)
model('craneBoom')
# Gittermast ab Gelenk nach +z
for sx in (-1,1):
    for sy in (-1,1):tube((.34*sx,.34*sy,0),(.16*sx,.16*sy,11),.055,yell,6)
for i in range(11):
    k=1-.5*i/11; q=1-.5*(i+1)/11
    for a,b in [((-1,-1),(1,-1)),((1,-1),(1,1)),((1,1),(-1,1)),((-1,1),(-1,-1))]:
        tube((.34*k*a[0],.34*k*a[1],i),(.34*q*b[0],.34*q*b[1],i+1),.026,(226,74,48),5)
box(0,0,11.1,.5,.5,.4,coal)
model('craneClaw')
tube((0,0,0),(0,-.35,0),.32,metal,10)
for i in range(5):
    a=i*tau/5
    tube((.2*cos(a),-.25,.2*sin(a)),(.75*cos(a),-.7,.75*sin(a)),.07,coal,6)
    tube((.75*cos(a),-.7,.75*sin(a)),(.42*cos(a),-1.35,.42*sin(a)),.06,coal,6)
model('borderWall')
box(0,1.3,0,.5,2.6,6,(150,146,140))
for i in range(3):box(.262,1.3,i*2-2,.02,2.3,1.7,(176,170,160))
for i in range(3):box(-.262,1.3,i*2-2,.02,2.3,1.7,(212,206,190))
box(0,2.7,0,.7,.22,6,(116,110,108))
for s in (-1,1):
    tube((0,2.8,s*2.9),(-.3,3.6,s*2.9),.04,ink,6)
for j in range(2):
    for i in range(24):
        f=lambda q:(-.12-.17*j+.13*sin(q*1.6),3.1+.3*j+.13*cos(q*1.6),q*.25-3)
        tube(f(i),f(i+1),.014,chrome,4)
model('borderGate')
for s in (-1,1):
    box(0,2.1,3.1*s,.95,4.2,.8,(116,110,108))
    box(0,4.4,3.1*s,1.2,.4,1.1,gold)
    oval((0,4.8,3.1*s),(.28,.28,.28),(255,64,46),10,7)
    for i in range(4):box(-.49,.7+.9*i,3.1*s,.03,.45,.8,red if i%2 else white)
# Schild: durchgestrichene Rostlaube
for t in (-1,1):
    tube((t*.0-.5*1,4.05,0),(-.56,4.05,0),.62,white,18)
tube((-.56,4.05,0),(-.58,4.05,0),.62,red,18)
tube((-.58,4.05,0),(-.6,4.05,0),.49,white,18)
box(-.61,4,0,.03,.17,.62,rust)
box(-.61,4.14,.02,.03,.16,.32,rust)
for s in (-1,1):tube((-.6,3.9,s*.2),(-.635,3.9,s*.2),.08,ink,9)
tube((-.64,3.68,-.4),(-.64,4.42,.4),.055,red,6)
box(0,4.05,0,.3,.3,6.2,(116,110,108))
model('gateBar')
for i in range(10):box(0,0,.26+i*.52,.12,.18,.52,red if i%2 else white)
box(0,0,-.35,.3,.5,.7,ink)
for k,(name,c,glow) in enumerate([('richTowerA',(66,96,164),(255,226,130)),('richTowerB',(196,204,222),(120,240,255)),('richTowerC',(124,62,150),(255,140,214))]):
    model(name)
    levels=[(0,10,5),(10,17,3.9),(17,22,2.7)]
    for lo,hi,w in levels:
        box(0,(lo+hi)/2,0,w,hi-lo,w,c)
        for y in range(int(lo)+1,int(hi)):
            for s in (-1,1):
                for i in range(4):
                    if rng.random()<.2:continue
                    q=(i-1.5)*w*.23
                    box(q,y,s*w*.503,w*.15,.55,.03,glow)
                    box(s*w*.503,y,q,.03,.55,w*.15,glow)
        box(0,hi,0,w+.35,.25,w+.35,gold)
    tube((0,22,0),(0,26,0),.1,chrome,6)
    oval((0,26,0),(.3,.3,.3),glow,8,6)
    ring((0,12,0),4.1+.3*k,.1,glow,True,20)
model('fuelPalace')
box(0,3.4,0,7,.35,5,white)
box(0,3.65,0,7.3,.2,5.3,gold)
for s in (-1,1):
    for z in (-1,1):tube((3*s,0,2*z),(3*s,3.3,2*z),.17,gold,10)
    box(1.2*s,.95,0,.7,1.8,.5,(232,38,62))
    box(1.2*s,1.4,.26,.5,.45,.03,aqua)
    tube((1.6*s,1.3,0),(1.75*s,.5,.3),.04,ink,6)
star((0,4.6,0),.8,gold)

# Kapselroboter (Player/Fernlicht.CapsuleBot.cs): y = 0 ist der Boden der Kabine, z zeigt nach vorne. Die Unterarme und
# Hände sind die des Speicherarms aus SagaModels.bytes, deshalb gelten hier dieselben Farben.
armor,armor_dim,armor_dark,joint=(219,158,51),(178,128,51),(128,61,33),(66,74,92)
lining,lining_pad,glow_strip=(44,58,78),(72,90,112),(255,226,150)
BOT_DEEP=.92   # der Rumpf ist etwas breiter als tief
BOT_GATE=.80   # halber Winkel der Bauchöffnung
def bot_at(a,y,r):return (r*sin(a),y,r*cos(a)*BOT_DEEP)
def bot_wrap(profile,a0,a1,steps,tone):
    """Mantelfläche zwischen zwei Winkeln, a = 0 liegt vorne. profile = [(Höhe, Halbmesser), ...]"""
    for j in range(len(profile)-1):
        (y0,r0),(y1,r1)=profile[j:j+2]
        for i in range(steps):
            a,b=a0+(a1-a0)*i/steps,a0+(a1-a0)*(i+1)/steps
            face([bot_at(a,y0,r0),bot_at(b,y0,r0),bot_at(b,y1,r1),bot_at(a,y1,r1)],tone(i,j,(a+b)/2))
def bot_path(points,r,c,steps=6):
    for a,b in zip(points,points[1:]):tube(a,b,r,c,steps)
def bot_arc(y,r,a0,a1,n,thick,c):
    bot_path([bot_at(a0+(a1-a0)*i/n,y,r) for i in range(n+1)],thick,c)
hull=[(-.02,1.10),(.14,1.19),(.42,1.27),(.80,1.31),(1.18,1.30),(1.52,1.23),(1.78,1.12),(1.98,.98)]
def hull_r(y):
    for (y0,r0),(y1,r1) in zip(hull,hull[1:]):
        if y<=y1:return r0+(r1-r0)*max(0,(y-y0)/(y1-y0))
    return hull[-1][1]
def shell_tone(i,j,a):
    c=armor if (i+j)%5 else mix(armor,.94)
    if j==3:c=teal
    if j in (0,6):c=armor_dim
    return mix(c,.93+.07*cos(a))
model('botShell')
bot_wrap(hull,BOT_GATE,tau-BOT_GATE,34,shell_tone)
bot_wrap([(-.36,.62),(-.24,.92),(-.02,1.10)],0,tau,34,lambda i,j,a:joint if j==0 else (armor_dim if i%2 else mix(armor_dim,.92)))
bot_wrap([(1.98,.98),(2.14,.80),(2.24,.58),(2.28,.44)],0,tau,34,lambda i,j,a:[armor,armor,joint][j])
face([bot_at(tau*i/24,-.36,.62) for i in range(24)],joint)
# Kabine: gepolsterte Rückwand, Boden, Lichtleisten und Haltegriffe
inner=[(y,r-.11) for y,r in hull]
bot_wrap(inner,BOT_GATE,tau-BOT_GATE,26,lambda i,j,a:lining_pad if (i//2+j)%2 else lining)
face([bot_at(tau*i/28,.0,1.02) for i in range(28)],(58,66,80))
face([bot_at(tau*i/28,1.98,.94) for i in range(28)],lining)
for r,c in ((.98,gold),(.52,aqua)):bot_arc(.012,r,0,tau,28,.016,c)
for s in (-1,1):
    for a in (1.12,1.75,2.5):
        bot_path([bot_at(s*a,y,hull_r(y)-.125) for y in (.18,.5,.85,1.2,1.5,1.75)],.022,glow_strip if a!=1.75 else gold)
    bot_path([bot_at(s*1.32,y,hull_r(y)-(.135 if y in (.72,1.24) else .26)) for y in (.72,.82,1.14,1.24)],.026,red)
for k in range(4):box(-.36+.24*k,1.52+.05*(k%2),-1.02,.16,.1,.05,(aqua,gold,red,aqua)[k])
# Rahmen der Öffnung mit Warnstreifen, dazu Bolzen und Nähte
for s in (-1,1):
    for k in range(9):
        y0,y1=1.98*k/9,1.98*(k+1)/9
        tube(bot_at(s*BOT_GATE,y0,hull_r(y0)-.045),bot_at(s*BOT_GATE,y1,hull_r(y1)-.045),.062,ink if k%2 else gold,8)
bot_arc(1.98,.955,-BOT_GATE,BOT_GATE,14,.06,joint)
bot_arc(-.01,1.07,-BOT_GATE,BOT_GATE,14,.055,joint)
for y in (.14,1.52,1.98):bot_arc(y,hull_r(y)+.004,BOT_GATE+.06,tau-BOT_GATE-.06,30,.022,joint)
for k in range(15):
    a=BOT_GATE+.16+(tau-2*BOT_GATE-.32)*k/14
    for y in (.28,1.64):oval(bot_at(a,y,hull_r(y)+.005),(.032,.032,.032),chrome,7,4)
# Schultern und Rückentornister mit zwei Düsen
for s in (-1,1):
    tube((s*1.02,1.66,0),(s*1.40,1.66,0),.25,joint,14)
    tube((s*1.18,1.66,0),(s*1.27,1.66,0),.29,gold,14)
    tube((s*.42,.36,-1.33),(s*.42,1.42,-1.33),.24,teal,12)
    oval((s*.42,1.42,-1.33),(.24,.16,.24),gold,12,6)
    tube((s*.42,.36,-1.33),(s*.42,.24,-1.33),.15,joint,12)
    tube((s*.42,.24,-1.33),(s*.42,.10,-1.33),.21,ink,12)
box(0,.92,-1.27,.5,.5,.2,armor_dim)
for y in (.6,1.2):box(0,y,-1.34,1.2,.09,.32,joint)
model('botDoor')
# Eine Türhälfte von der Mitte bis zum Rahmen, sie schiebt sich außen um den Rumpf
leaf=[(y,r+.035) for y,r in [(.02,1.12)]+hull[1:-1]+[(1.95,1.0)]]
def leaf_tone(i,j,a):
    if j==3:return teal
    return armor if i else armor_dim
bot_wrap(leaf,0,BOT_GATE+.05,9,leaf_tone)
bot_wrap([(y,r-.05) for y,r in leaf],0,BOT_GATE+.05,9,lambda i,j,a:lining)
for k in range(10):
    y0,y1=.02+1.93*k/10,.02+1.93*(k+1)/10
    tube(bot_at(.026,y0,hull_r(y0)+.02),bot_at(.026,y1,hull_r(y1)+.02),.034,gold if k%2 else ink,6)
    tube(bot_at(BOT_GATE+.05,y0,hull_r(y0)+.02),bot_at(BOT_GATE+.05,y1,hull_r(y1)+.02),.026,joint,6)
for y in (.03,1.94):bot_arc(y,hull_r(y)+.02,0,BOT_GATE+.05,9,.03,joint)
# Halbes Bullauge auf Gesichtshöhe
def eye_at(t,q):
    dy=q*cos(t); a=.03+q*sin(t)/1.2
    return bot_at(a,1.4+dy,hull_r(1.4+dy)+.05)
for k in range(10):
    t0,t1=tau/2*k/10,tau/2*(k+1)/10
    face([eye_at(0,0),eye_at(t0,.24),eye_at(t1,.24)],mix((70,170,186),.8+.05*k))
    tube(eye_at(t0,.26),eye_at(t1,.26),.036,chrome,7)
# Riegel
for y in (.45,1.0):
    box(*bot_at(.17,y,hull_r(y)+.07),.2,.12,.06,joint)
    box(*bot_at(.17,y,hull_r(y)+.105),.13,.05,.03,red)
model('botHead')
# Flacher, kurzer Kopf, Ursprung am Hals
tube((0,-.04,0),(0,.1,0),.36,joint,16)
def dome(y,w,d,c0):
    return [(w*sin(tau*i/22),y,d*cos(tau*i/22)) for i in range(22)],c0
rows=[dome(.08,.44,.38,armor_dim),dome(.14,.60,.50,armor),dome(.36,.64,.53,armor),dome(.50,.56,.47,armor_dim),dome(.60,.36,.31,armor),dome(.64,.10,.09,armor)]
for (lo,c0),(hi,c1) in zip(rows,rows[1:]):
    for i in range(22):face([lo[i],lo[(i+1)%22],hi[(i+1)%22],hi[i]],mix(c0,.96+.04*(i%2)))
face(rows[0][0],joint); face(rows[-1][0],armor)
oval((0,.30,.40),(.50,.155,.19),ink,18,8)
for s in (-1,1):
    tube((s*.56,.30,0),(s*.74,.30,0),.15,joint,12)
    tube((s*.68,.30,0),(s*.76,.30,0),.11,red,12)
    bot_path([(s*.42,.47,.40),(s*.20,.505,.50),(s*.06,.49,.53)],.035,armor_dim)
tube((.3,.52,-.1),(.36,.98,-.14),.022,joint,7)
oval((.36,1.0,-.14),(.05,.05,.05),red,9,6)
tube((-.3,.52,-.1),(-.33,.78,-.12),.022,joint,7)
ring((-.33,.86,-.12),.085,.02,gold)
for k in range(5):box(-.12+.06*k,.155,.475,.03,.05,.03,joint)
model('botEye')
oval((0,0,0),(.105,.105,.04),(255,214,96),16,8)
oval((0,0,.02),(.058,.058,.03),(255,250,214),12,6)
model('botPelvis')
tube((0,-.34,0),(0,-.46,0),.56,joint,18)
for s in (-1,1):oval((s*.48,-.44,0),(.27,.21,.27),joint,12,7)
model('botLeg')
# Kurzes Bein, Ursprung in der Hüfte
tube((0,0,0),(0,-.24,0),.17,joint,12)
tube((0,-.14,0),(0,-.42,0),.265,armor,14)
tube((0,-.18,0),(0,-.23,0),.285,teal,14)
tube((0,-.38,0),(0,-.44,0),.29,gold,14)
box(0,-.52,.07,.50,.16,.66,joint)
box(0,-.50,.10,.44,.16,.52,armor_dim)
box(0,-.58,.07,.54,.05,.70,ink)
model('botUpper')
# Heiler Oberarm: Ellbogen im Ursprung, Schulter bei x = -1.05, Maße wie armUpper
def cuff(rows,steps=12):
    for (x0,r0,c),(x1,r1,_) in zip(rows,rows[1:]):
        for i in range(steps):
            f=lambda x,r,k:(x,r*cos(tau*k/steps),r*sin(tau*k/steps))
            face([f(x0,r0,i),f(x0,r0,i+1),f(x1,r1,i+1),f(x1,r1,i)],mix(c,.93+.07*cos(tau*i/steps)))
cuff([(-1.3,.06,armor),(-1.24,.24,armor),(-1.05,.34,armor),(-.86,.31,armor),(-.62,.29,armor),(-.34,.25,armor_dim),(-.18,.21,joint),(.05,.2,joint),(.05,0,joint)])
for x,c in ((-.72,teal),(-.44,ink)):tube((x-.03,0,0),(x+.03,0,0),.30,c,14)
for s in (-1,1):tube((-.95,.08,s*.24),(-.1,.06,s*.22),.028,chrome,6)
folder=Path(__file__).resolve().parents[1]/'Unity/Assets/Resources'
out=folder/'VoyageModels.bytes'
with out.open('wb') as f:
    f.write(pack('<I',len(models)))
    for name,(verts,indices) in models.items():
        assert len(name)<=16 and max(indices)<len(verts)
        f.write(pack('<16sII',name.encode(),len(verts),len(indices)))
        for v in verts:f.write(pack('<3f4B',*v))
        f.write(pack('<%dI'%len(indices),*indices))
def meta(filename,template):
    import re
    content=Path(str(folder/template)+'.meta').read_text()
    Path(str(folder/filename)+'.meta').write_text(re.sub('guid: [a-f0-9]+','guid: '+uuid.uuid5(uuid.NAMESPACE_URL,'gohome/'+filename).hex,content))
meta(out.name,'WorkshopModels.bytes')

# Klänge. Alle entstehen hier aus Sinus, Rauschen und Hüllkurven, 24 kHz mono.
rate=24000
def save(name,data,peak=.8):
    top=max(1e-9,max(abs(v) for v in data))
    with wave.open(str(folder/(name+'.wav')),'wb') as f:
        f.setparams((1,2,rate,0,'NONE','not compressed'))
        f.writeframes(pack('<%dh'%len(data),*[int(32767*peak*v/top) for v in data]))
    meta(name+'.wav','pain1.wav')

def low(data,hz):
    k=1-exp(-tau*hz/rate); v=0; res=[]
    for d in data:
        v+=k*(d-v); res.append(v)
    return res
def noise(n):return [rng.uniform(-1,1) for _ in range(n)]
def loop(data,fade):
    """Überblendet das Ende in den Anfang, damit die Schleife nahtlos läuft."""
    n=len(data)-fade
    return [data[i]*(i/fade)**.5+data[n+i]*(1-i/fade)**.5 if i<fade else data[i] for i in range(n)]

def ahhh(name,length,base,rise,fall,shiver):
    """Geschlechtsneutraler Schrei auf "Ahhh": Grundton um 200 Hz, Formanten zwischen den üblichen Stimmlagen."""
    n=int(length*rate); phase=0; res=[]; breath=low(noise(n),3400); jit=low(noise(n),18)
    for i in range(n):
        t=i/rate; q=t/length
        glide=1+rise*sin(min(1,q/.34)*pi/2)-fall*max(0,(q-.34)/.66)**1.5
        f0=base*glide*(1+shiver*sin(tau*6.2*t)*min(1,t*3)+.12*jit[i])
        phase+=tau*f0/rate
        open_=min(1,t/.11)
        v=0
        for j in range(1,20):
            hz=j*f0
            if hz>5200:break
            gain=.05/j+sum(w*exp(-((hz-f)/bw)**2) for f,bw,w in [(560+250*open_,170,1),(1290,190,.62),(2650,300,.27),(3650,380,.13)])
            v+=gain*sin(j*phase+.4*j*j)/j**.35
        v=v/(1+.35*abs(v))
        env=min(1,t/.05)*min(1,(length-t)/(.34*length))**1.3
        res.append(env*(v*(1+.1*sin(tau*31*t))+.24*breath[i]))
    save(name,res)
ahhh('voyagerCry',1.35,196,.62,.5,.024)
ahhh('ahhCryB',1.7,182,.78,.62,.03)
ahhh('ahhCryC',.95,210,.5,.3,.018)
ahhh('ahhCryD',2.1,188,.9,.75,.036)

# Feuer am Wrack: tiefes Fauchen und unregelmäßiges Knistern, nahtlose Schleife
n=int(6.5*rate)
wind=low(noise(n),240); hiss=low(noise(n),2600); slow=low(noise(n),2.2)
top=max(abs(v) for v in slow)
data=[2.6*wind[i]*(1+.6*slow[i]/top)+.16*(hiss[i]-wind[i])*(1+.8*slow[i]/top) for i in range(n)]
for k in range(120):
    at=rng.randrange(0,n-2200); power=rng.uniform(.25,1.2)**2; ln=rng.randrange(120,1500)
    hz=rng.uniform(900,4200)
    for i in range(ln):data[at+i]+=power*exp(-i/(ln*.18))*(.7*rng.uniform(-1,1)+.3*sin(tau*hz*i/rate))
save('wreckFire',loop(data,rate//2),.72)

# Flügelschlag der Schmetterlinge, leise Schleife
n=int(1.5*rate); air=low(noise(n),1500)
save('flutterLoop',[air[i]*max(0,sin(tau*12*i/rate))**2*(.75+.25*sin(tau*2*i/rate)) for i in range(int(1.5*rate))],.4)
# Aufprall im All: dumpfer Schlag mit Eisklirren
n=int(.9*rate); rough=low(noise(n),900)
save('spaceHit',[1.4*sin(tau*(48+90*exp(-i/900))*i/rate)*exp(-i/4200)+rough[i]*3*exp(-i/1500)
    +sum(.16*sin(tau*hz*i/rate)*exp(-i/(2600-hz*.3)) for hz in (1870,2630,3410,4720)) for i in range(n)],.88)
# Überschallflug: Brausen mit steigendem Pfeifen, Schleife
n=int(3.4*rate); roar=low(noise(n),420); high=low(noise(n),3000)
save('hyperRoar',loop([3*roar[i]*(1+.25*sin(tau*9*i/rate))+.35*high[i]+.12*sin(tau*430*i/rate+3*sin(tau*2*i/rate)) for i in range(n)],int(.4*rate)),.8)
# Altersschwacher Motor, der sich verschluckt, Schleife
n=int(2.4*rate); grit=low(noise(n),700); phase=0; data=[]
for i in range(n):
    t=i/rate; gap=.35 if (t%.8)>.66 else 1
    phase+=tau*(23+5*sin(tau*t/1.2))/rate
    pulse=max(0,sin(phase))**6
    data.append(gap*(pulse*(1+2.4*grit[i])+.3*sin(phase*2)*pulse+.9*grit[i]*pulse))
save('scrapMotor',low(loop(data,int(.2*rate)),1800),.7)
# Müde Hupe
n=int(.62*rate)
save('carHorn',low([(sum(sin(tau*hz*j*(1-.05*(i/n)**2)*i/rate)/j for hz in (311,392) for j in (1,2,3,4)))*min(1,i/500)*min(1,(n-i)/3000) for i in range(n)],2600),.6)
# Aufheulender Sportmotor
n=int(1.9*rate); phase=0; data=[]; grit=low(noise(n),1400)
for i in range(n):
    q=i/n; phase+=tau*(70+210*sin(min(1,q/.6)*pi/2)-90*max(0,q-.6)/.4)/rate
    data.append((sum(sin(phase*j+.3*j)/j for j in (1,1.5,2,3,4,6))+.8*grit[i])*min(1,i/900)*min(1,(1-q)/.3))
save('sportMotor',low(data,3200),.62)
# Kapselroboter: Bauchklappe mit Hydraulik und Riegel, Servo, Tastenton und Funkruf
n=int(1.5*rate); hiss=low(noise(n),2400); base=low(noise(n),200); phase=0; data=[]
for i in range(n):
    t=i/rate; move=min(1,t/.12)*max(0,min(1,(1.12-t)/.1)); clunk=max(0,t-1.12)
    phase+=tau*(58+26*t)/rate
    data.append(move*(.5*sin(phase)+.24*sin(2*phase)+1.5*base[i])+.3*hiss[i]*exp(-t*5)
        +(0 if t<1.12 else 1.5*exp(-clunk*22)*(sin(tau*74*clunk)+.35*sin(tau*612*clunk)+.25*sin(tau*1130*clunk))))
save('botDoor',data,.8)
n=int(.55*rate); phase=0; data=[]
for i in range(n):
    q=i/n; phase+=tau*(170+230*sin(q*pi))/rate
    data.append((sin(phase)+.4*sin(3*phase)+.2*sin(5.02*phase))*min(1,q/.08)*min(1,(1-q)/.12))
save('botServo',low(data,2300),.42)
n=int(.2*rate)
save('botKey',[(sin(tau*880*i/rate)+.5*sin(tau*1320*i/rate))*exp(-i/900)*min(1,i/60) for i in range(n)],.5)
n=int(1.5*rate); data=[0]*n
for k,hz in enumerate((523,659,784,1047,784,1047)):
    for echo,part in ((0,1),(.21,.35),(.42,.14)):
        at=int((.02+.13*k+echo)*rate)
        for i in range(min(int(.2*rate),n-at)):data[at+i]+=part*sin(tau*hz*i/rate+.8*sin(tau*2*hz*i/rate))*exp(-i/1500)*min(1,i/80)
save('botCall',data,.6)
# Zahnrad: Die Sperrklinke faellt in den naechsten Zahn, schlaegt nach und das Getriebe laeuft kurz mit
for name,tone,seed in (('botCreakA',1,1),('botCreakB',.93,2),('botCreakC',1.06,3)):
    n=int(.2*rate); data=[0]*n; grain=random.Random(seed)
    for at,power in ((.002,1),(.021+.004*seed,.42),(.047+.003*seed,.16)):
        at=int(at*rate); dull=0
        for i in range(n-at):
            t=i/rate; dull+=.45*(grain.uniform(-1,1)-dull)
            data[at+i]+=power*min(1,i/6)*(1.5*dull*exp(-t*420)  # Anschlag
                +sum(q*sin(tau*hz*tone*t+hz)*exp(-t*d) for hz,q,d in ((1040,.7,48),(1420,.6,62),(2310,.7,75),(3675,.5,110),(5230,.3,170)))  # Stahl
                +.55*sin(tau*(210+90*exp(-t*90))*tone*t)*exp(-t*60))  # Gehaeuse
    # Zahnflanken greifen gleichmaessig ineinander
    for k in range(9):
        at=int((.012+.0145*k)*rate)
        for i in range(min(260,n-at)):data[at+i]+=.34*(1-k/10)*exp(-i/45)*(sin(tau*980*tone*i/rate)+.5*grain.uniform(-1,1))
    save(name,[v*min(1,(n-i)/900) for i,v in enumerate(data)],.7)
# Faustschlag auf den Terminalknopf: duennes Blech. Dichte, leicht verstimmte Teiltoene, wenig Tiefe, danach scheppert es nach
n=int(.85*rate); grain=random.Random(5); data=[0]*n
plate=[(318,.5,9),(327,.4,9),(541,.7,8),(556,.55,8.5),(873,.9,8),(894,.7,9),(1287,1,9),(1319,.8,10),(1764,.9,11),(2215,.8,12),(2263,.6,13),(2871,.7,15),(3540,.55,18),(4390,.45,22),(5480,.35,28),(6900,.22,36)]
for at,power in ((0,1),(.052,.34),(.091,.24),(.121,.17),(.145,.11),(.164,.07)):
    at=int(at*rate); shift=1 if at==0 else grain.uniform(.97,1.04)
    for i in range(n-at):
        t=i/rate; bend=1+.035*exp(-t*30)  # das Blech gibt nach und federt zurueck
        data[at+i]+=power*(sum(q*sin(tau*hz*shift*bend*t+hz)*exp(-t*d) for hz,q,d in plate)
            +2.6*grain.uniform(-1,1)*exp(-t*190)+1.2*sin(tau*(120+60*exp(-t*40))*t)*exp(-t*30))
save('botSmash',[max(-1,min(1,v/5.5))*min(1,(n-i)/2600) for i,v in enumerate(data)],.9)
# Salut: Hacken, kleine Trommel und drei Fanfarentoene
n=int(1.6*rate); grain=random.Random(6); data=[0]*n
def drum(at,power):
    at=int(at*rate)
    for i in range(min(2600,n-at)):data[at+i]+=power*(grain.uniform(-1,1)*exp(-i/620)+.8*sin(tau*196*i/rate)*exp(-i/480))
for i in range(1500):data[int(.02*rate)+i]+=1.3*exp(-i/170)*(grain.uniform(-1,1)+sin(tau*310*i/rate))
for k in range(12):drum(.14+.032*k,.18+.045*k)
for at,p in ((.56,.95),(.74,.55),(.83,.55),(.92,.95),(1.10,.9)):drum(at,p)
for at,ln,hz in ((.56,.15,392),(.74,.15,523.25),(.92,.52,659.25)):
    first=int(at*rate); m=int(ln*rate)
    for i in range(min(m,n-first)):
        t=i/rate; env=min(1,t/.018)*min(1,(ln-t)/.07); bright=.55+.45*min(1,t/.05)
        data[first+i]+=.62*env*sum(sin(tau*hz*j*t+.02*j*sin(tau*5.4*t))*bright**j/j**.72 for j in range(1,9))
save('botSalute',low(data,5200),.72)
# Verwandlung der Hand: kurzer Servo mit Einrasten
n=int(.34*rate); phase=0; data=[]
for i in range(n):
    t=i/rate; phase+=tau*(210+900*t)/rate
    data.append(.6*(sin(phase)+.4*sin(3*phase))*min(1,t/.03)*max(0,min(1,(.24-t)/.03))+(0 if t<.24 else 1.5*exp(-(t-.24)*60)*(sin(tau*1240*t)+.6*sin(tau*2270*t))))
save('botMorph',low(data,3600),.5)
print(len(models),'Modelle',sum(len(m[0]) for m in models.values()),'Vertices')
