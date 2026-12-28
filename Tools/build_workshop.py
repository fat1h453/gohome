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
model('shellHandle')
tube((0,-.107,0),(0,.107,0),.023,(94,51,29))
for i in range(-4,5):
    tube((0,i*.018,0),(0,i*.018+.005,0),.024,(169,101,46))
for s in (-1,1):
    tube((0,.104*s,0),(0,.132*s,.14),.018,gold)
    tube((0,.104*s,0),(0,.08*s,0),.029,teal)

# Kittel mit offener Front, aufgeschlagenem Kragen, Brusttasche und Zahnsaum
model('labCoat')
linen=(226,233,218)
seam=(135,175,177)
def panel(j,y,w,d):
    a=.42+(tau-.84)*j/32
    return (w*sin(a),y,d*cos(a))
rows=[(-.18,.335,.326),(-.08,.36,.38),(.012,.327,.352),(.117,.246,.269),(.17,.224,.186),(.214,.142,.144)]
for i in range(32):
    for low,high in zip(rows,rows[1:]):
        if i in (6,7,24,25) and low==rows[1]:continue
        face([panel(i,*low),panel(i+1,*low),panel(i+1,*high),panel(i,*high)],mix(linen,1-.045*(i%3)))
for s in (-1,1):
    face([(s*.045,.23,.139),(s*.191,.184,.146),(s*.144,.132,.239),(s*.188,.087,.231),(s*.131,-.065,.36)],seam)
    face([(s*.045,.23,.15),(s*.186,.187,.158),(s*.114,.117,.259),(s*.145,-.028,.354)],ivory)
    tube((s*.19,.15,0),(s*.277,.065,.016),.096,linen)
    tube((s*.268,.074,.016),(s*.285,.058,.018),.098,seam)
for i in range(3):
    tube((-.163,-.04-.052*i,.29),(-.163,-.04-.052*i,.349),.013,gold)
face([(.154,.018,.325),(.275,.008,.221),(.285,-.091,.235),(.174,-.11,.344)],seam)
tube((.199,-.028,.327),(.178,.067,.298),.009,(218,76,45))
face([(.153,.007,.33),(.271,0,.235),(.277,-.084,.247),(.177,-.096,.349)],ivory)
model('labHem')
for i in range(32):
    def torn(j):
        return panel(j,-.13-.038*sin(j*2.7)+(.09 if j%5==1 else 0),.35,.312)
    top=panel(i,0,.335,.326)
    face([top,panel(i+1,0,.335,.326),torn(i+1),torn(i)],mix(linen,.86+.04*(i%3)))
    if i%4==0:
        a=torn(i)
        tube(a,(a[0],a[1]-.041,a[2]+.01),.0035,seam,5)

# Messingmikroskop mit Objektträger, Fokusrad, Revolver, Okular und Leuchtlinse
model('labScope')
box(0,-.255,0,.47,.074,.42,teal)
box(0,-.218,0,.43,.018,.38,gold)
box(0,-.13,0,.39,.027,.31,ink)
tube((0,-.225,0),(0,-.128,0),.078,ivory)
tube((0,-.129,0),(0,-.11,0),.055,aqua)
arm=[(-.18,-.226,0),(-.31,-.06,0),(-.306,.173,0),(-.196,.29,0),(0,.29,0)]
for a,b in zip(arm,arm[1:]): tube(a,b,.055,teal)
tube((-.295,.113,-.103),(-.295,.113,.103),.068,gold)
tube((-.295,.113,-.113),(-.295,.113,.113),.041,ink)
tube((0,.163,0),(0,.39,0),.068,ivory)
tube((0,.19,0),(0,.23,0),.091,teal)
tube((0,.129,0),(0,.183,0),.038,gold)
tube((0,.117,0),(0,.13,0),.035,aqua)
for s in [-1,1]:
    tube((s*.046,.194,0),(s*.111,.13,0),.024,ink)
tube((0,.354,0),(-.15,.539,0),.05,gold)
tube((-.115,.495,0),(-.175,.565,0),.065,ink)
tube((-.17,.56,0),(-.183,.576,0),.04,aqua)

# Frontaler Eulenkopf mit Augenringen und nach unten gebogenem Hakenschnabel
model('owlBadge')
def poly(z,points,c):
    face([(x,y,z) for x,y in points],c)
def disk(x,y,z,r,c):
    tube((x,y,z-.003),(x,y,z),r,c,20)
for s in [-1,1]:
    disk(s*.041,.031,.01,.055,ivory)
    disk(s*.044,.034,.02,.039,ink)
    disk(s*.044,.034,.03,.029,gold)
    disk(s*.044,.034,.04,.016,ink)
    disk(s*.04,.042,.05,.006,ivory)
    poly(.055,[(0,.044),(s*.092,.118),(s*.076,.066)],(183,125,70))
poly(.06,[(-.054,.01),(0,.043),(.055,.007),(.034,-.062),(-.009,-.131),(-.042,-.067)],ink)
poly(.07,[(-.044,.004),(0,.032),(.043,.002),(.024,-.061),(-.009,-.111),(-.032,-.059)],(255,176,35))
poly(.08,[(-.044,.004),(0,.032),(.004,-.043),(-.009,-.111),(-.032,-.059)],(255,224,87))
poly(.09,[(.004,-.043),(.024,-.061),(-.009,-.111)],(169,67,22))
for s in [-1,1]:disk(s*.019,-.008,.1,.0055,ink)

out=Path(__file__).resolve().parents[1]/'Unity/Assets/Resources/WorkshopModels.bytes'
with out.open('wb') as f:
    f.write(pack('<I',len(models)))
    for name,(verts,indices) in models.items():
        f.write(pack('<16sII',name.encode(),len(verts),len(indices)))
        for v in verts:f.write(pack('<3f4B',*v))
        f.write(pack('<%dI'%len(indices),*indices))
out.with_suffix('.bytes.meta').write_text('fileFormatVersion: 2\nguid: 5ad92665913f4a8f81b6115c42481ef6\nTextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
