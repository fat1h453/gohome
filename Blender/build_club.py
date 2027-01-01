"""python Blender/build_club.py oder Blender --background --python Blender/build_club.py.
Facettierte Dekoration in Spielkoordinaten, Vorderseite +Z. Keine externen Module."""
from math import sin, cos, pi
from pathlib import Path
from struct import pack

models = {}
gold=(242,178,65)
cream=(255,238,206)
dark=(27,22,51)
rose=(251,43,122)
mint=(74,241,222)
blue=(32,113,168)
plum=(89,39,100)
hair=(255,188,89)

def start(key):
    global verts, inds
    verts, inds = models[key] = [], []

def face(points,c):
    i=len(verts)
    verts.extend((v,c) for v in points)
    for k in range(1,len(points)-1):
        inds.extend((i,i+k,i+k+1))

def box(x,y,z,w,h,d,c):
    p=[(x+i*w/2,y+j*h/2,z+k*d/2) for i in (-1,1) for j in (-1,1) for k in (-1,1)]
    for f in [(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)]:
        face([p[i] for i in f],c)

def roundel(x,y,z,w,h,d,c,n=10):
    def ring(a,b):
        return (x+w*cos(a)*sin(b)/2,y+h*cos(b)/2,z+d*sin(a)*sin(b)/2)
    for i in range(n):
        for j in range(6):
            a,b=i*2*pi/n,j*pi/6
            q=[ring(a,b),ring(a+2*pi/n,b),ring(a+2*pi/n,b+pi/6),ring(a,b+pi/6)]
            face(q[1:] if j==0 else q[:3] if j==5 else q,c)

start('clubCam')
roundel(0,0,0,.8,.54,.5,gold)
roundel(0,0,.22,.38,.38,.18,dark)
roundel(0,0,.3,.21,.21,.1,mint)
box(0,.28,0,.3,.12,.17,cream)
for s in [-1,1]:
    box(.43*s,0,0,.32,.08,.08,dark)
    roundel(.62*s,.03,0,.36,.15,.4,rose)
    box(.62*s,.12,0,.48,.025,.08,mint)
start('clubFrame')
box(0,0,.055,1.08,1.12,.08,dark)
for s in [-1,1]:
    box(.52*s,0,0,.035,1.1,.05,gold)
    box(0,.54*s,0,1.07,.04,.05,gold)
start('clubPlinth')
box(0,.12,0,1,.24,1,plum)
box(0,.26,0,1.04,.06,1.05,gold)
box(0,.7,0,.09,.85,.23,dark)
start('clubHall')
for s in [-1,1]:
    for j in range(5):
        box(9.7*s,2.4,-8+4*j,.25,4.8,.25,gold)
        box(9.7*s,4.8,-7+4*j,.33,.2,4,rose if j%2 else mint)
    box(0,4.8,9*s,19.5,.19,.3,gold)
box(0,2,9.7,19.6,4,.2,dark)
for i in range(23):
    box(i*.8-8.8,1.9,9.5,.45,2+1.6*sin(i*2),.2,mint if i%2 else rose)
for i in range(8):
    for j in range(8):
        box(i-3.5,.017,j-3.5,.97,.025,.97,[plum,dark,blue][(i+j)%3])
start('clubBar')
box(0,.55,0,2,1.1,5,plum)
for y in [.17,.86,1.13]:box(0,y,0,2.15,.09,5.15,gold)
def glass(x,y,z):
    box(x,y+.13,z,.045,.26,.045,gold)
    roundel(x,y+.27,z,.27,.25,.27,cream)
    roundel(x,y+.33,z,.28,.14,.28,rose)
for i in range(5):glass(.6,1.18,i-.5 if i<2 else -i+.9)
start('clubGlass')
glass(0,0,0)
start('clubBooth')
box(0,.48,0,4,.95,1.35,dark)
for s in [-1,1]:
    roundel(s,1,0,1.08,.12,1.08,plum)
    roundel(s,1.07,0,.35,.08,.35,gold)
for i in range(16):box(i*.24-1.8,.47,-.69,.13,.47+.3*sin(i),.05,mint if i%2 else rose)
start('clubPool')
box(0,.27,0,4,.54,6,blue)
for s in [-1,1]:
    box(2*s,.55,0,.18,.35,6.2,cream)
    box(0,.55,3*s,4,.35,.18,cream)
start('clubWater')
box(0,0,0,3.8,.05,5.8,mint)
for i in range(8):box(.32*sin(i*5),.04,i*.66-2.37,2+.9*cos(i),.02,.08,cream)
start('clubBall')
roundel(0,0,0,1.4,1.4,1.4,cream,16)
for i in range(16):
    for j in [-1,0,1]:
        r=.69-.08*abs(j)
        roundel(r*sin(i*pi/8),.3*j,r*cos(i*pi/8),.22,.22,.22,[gold,rose,mint][(i+j)%3],5)
start('clubBucket')
roundel(0,.22,0,.66,.5,.66,blue)
roundel(0,.38,0,.72,.16,.72,gold)
for i in range(9):box(.25*cos(i*2.8),.45+.04*sin(i),.25*sin(i*2.8),.14,.15,.14,cream)
roundel(0,.64,0,.32,.79,.32,(34,93,64))
box(0,.94,0,.12,.43,.12,gold)
roundel(0,.66,0,.34,.23,.34,rose)
start('clubCork')
box(0,0,0,.145,.16,.145,gold)
start('clubStroke')
box(0,0,.5,.035,.035,1,dark)
box(0,0,1,.35,.04,.07,cream)
start('clubGirl')
roundel(0,.61,0,2.1,1.05,3.2,rose,16)
roundel(0,1.1,-.15,1.82,1.46,2,dark,16)
roundel(0,1.7,-.32,2.05,.51,2.35,hair)
for s in [-1,1]:
    for z in [-.91,.91]:
        roundel(s*.91,.38,z,.36,.76,.76,dark)
        roundel(s*1.08,.38,z,.11,.44,.44,gold)
    for i in range(6):
        roundel(s*(.87+.09*sin(i)),1.18-.08*i,.13-.27*i,.38,1.47,.56,hair if i%2 else gold)
    roundel(.46*s,1.06,1.05,.65,.52,.45,cream)
    roundel(.46*s,1.25,1.09,.73,.23,.44,plum)
    for j in range(3):box(s*(.68+j*.08),1.35+j*.055,1.16,.11,.06,.09,dark)
    roundel(.71*s,.74,1.13,.37,.14,.26,(255,122,142))
roundel(0,.58,1.58,.44,.13,.09,plum)
start('clubEyes')
for s in [-1,1]:
    roundel(.46*s,1.05,1.26,.24,.31,.14,blue)
    roundel(.46*s,1.05,1.3,.14,.24,.12,dark)
    roundel(.46*s+.04,1.12,1.36,.06,.06,.06,cream)
for key in ['clubSuit','clubDance','clubServe','clubDJ']:
    start(key)
    if key=='clubServe':
        box(0,1.45,0,2,.09,1,gold)
        for i in [-.6,0,.6]:glass(i,1.5,0)
    elif key=='clubDJ':
        box(0,1.7,0,2.3,.13,.2,dark)
        for s in [-1,1]:roundel(1.11*s,1.32,0,.38,.93,.91,mint)
    elif key=='clubSuit':
        box(0,.8,2.1,1.6,.65,.2,dark)
        box(0,.8,2.22,.53,.62,.08,cream)
        for s in [-1,1]:roundel(.19*s,.97,2.31,.43,.28,.12,rose)
    else:
        for i in range(9):roundel((i-4)*.21,1.48+.44*cos(i*.8),0,.23,.72,.28,rose if i%2 else gold)
        box(0,1.37,0,1.99,.1,.3,gold)

with (Path(__file__).resolve().parents[1]/'Unity/Assets/Resources/ClubModels.bytes').open('wb') as out:
    out.write(pack('<i',len(models)))
    for key,(verts,inds) in models.items():
        assert len(key)<16 and max(inds)<len(verts)
        out.write(pack('<16sii',key.encode(),len(verts),len(inds)))
        for v,c in verts:out.write(pack('<3f4B',*v,*c,255))
        out.write(pack('<%di'%len(inds),*inds))
