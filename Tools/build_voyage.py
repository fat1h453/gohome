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
for s in [-1,1]:
    oval((s*.082,.005,.184),(.048,.045,.02),white)
    oval((s*.082,.005,.204),(.016,.022,.005),ink)
    oval((s*.077,.015,.209),(.006,.006,.003),white,6,4)
    tube((s*.039,.085,.189),(s*.127,.055,.174),.009,coal)
oval((0,-.104,.175),(.049,.047,.022),coal)
oval((0,-.125,.194),(.032,.015,.005),red)
box(0,-.079,.194,.06,.012,.008,ivory)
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

# Eigenständiger, nichtsprachlicher Angstlaut der Spielfigur, Formanten und unregelmäßiger Atem.
rate=24000
phase=0
samples=[]
for i in range(int(.87*rate)):
    t=i/rate
    fundamental=247+92*sin(t*4.4)+14*sin(47*t)+rng.uniform(-3,3)
    phase+=tau*fundamental/rate
    v=0
    for j in range(1,13):
        hz=j*fundamental
        gain=.4/j+sum(w*exp(-((hz-f)/bw)**2) for f,bw,w in [(780,150,.36),(1290,260,.21),(2580,350,.105)])
        v+=gain*sin(j*phase)
    env=min(1,t/.052,(.87-t)/.17)*(.78+.14*sin(67*t)+.06*sin(77*t))
    samples.append(int(17300*env*(v+rng.uniform(-.064,.064))))
with wave.open(str(folder/'voyagerCry.wav'),'wb') as f:
    f.setparams((1,2,rate,0,'NONE','not compressed'))
    f.writeframes(pack('<%dh'%len(samples),*samples))
meta('voyagerCry.wav','pain1.wav')
print(len(models),'Modelle',sum(len(m[0]) for m in models.values()),'Vertices')
