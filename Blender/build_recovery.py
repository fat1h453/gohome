"""Blender -b --factory-startup --python Blender/build_recovery.py"""
import sys
from pathlib import Path
sys.dont_write_bytecode=True
home=Path(__file__).resolve().parent
exec(compile((home/'build_highway.py').read_text(encoding='utf8').split('\n\ncar_hood()\n')[0],'build_highway.py','exec'))
blue,steel,brown=rgb(33,53,107),rgb(113,131,150),rgb(155,113,72)
m=Plain("towDeck")
m.block((0,.63,0),(2.65,.32,5.55),blue,steel,floor=True)
for k in range(13):
    m.block(((k-6)*.19,.8,0),(.17,.032,5.4),CHROME if k%4==0 else steel)
for side in (-1,1):
    m.tube([(side*1.1,.56,2.4),(0,.55,3.8)],.095,steel,10)
    m.block((side*1.24,.88,0),(.15,.16,5.58),GOLD)
    m.block((side*.94,.62,-2.8),(.46,.19,.09),EMBER)
    for k in range(16):
        m.box((side*1.335,.63,-2.57+k*.34),(.028,.29,.15),GOLD if k%2 else WHITE,(.32,0,0))
    for z in (-1.71,-.79,1.42):
        m.block((0,.357,z),(2.42,.12,.15),COAL)
m=Plain('liftDisc')
m.turned((0,0,0),[(0,0,COAL),(0,.67,COAL),(.09,.71,GLOW),(.17,.71,blue),(.31,.67,blue),(.35,.68,GOLD),(.42,.64,GOLD),(.43,.36,steel),(.56,.26,steel),(.56,0,INK)],42)
m.torus((0,.62,0),(0,0,1),.16,.045,steel,18,8)
for i in range(12):
    a=TAU*i/12
    m.tube([(.36*math.sin(a),.44,.36*math.cos(a)),(.63*math.sin(a),.44,.63*math.cos(a))],.02,blue,6)
m=Plain('fuelPlea')
m.block((0,-.52,0),(.078,.82,.078),brown)
m.block((0,0,0),(1.43,.76,.072),brown,floor=True)
for side in (-1,1):
    z=side*.052
    def mark(x,y,w,h,tone,d=0):
        m.block((x*side,y,z+side*d),(w,h,.015),tone)
    mark(0,0,1.34,.69,rgb(218,192,147))
    for r,col,d in [(.236,COAL,.024),(.201,GOLD,.045),(.156,MUSTARD,.066)]:
        m.lathe((-.4*side,0,z+side*d),(0,0,side),[(0,0,col),(0,r,col),(.018,r,col),(.018,0,col)],28)
    mark(-.4,0,.043,.245,COAL,.097)
    mark(-.43,.093,.076,.044,COAL,.097)
    mark(.017,0,.21,.046,COAL,.028)
    for k in (-1,1):
        m.tube([(.02*side,k*.093,z+.038*side),(.12*side,0,z+.038*side)],.027,COAL,8)
    mark(.36,0,.249,.46,COAL,.024)
    mark(.36,-.23,.343,.066,COAL,.024)
    mark(.36,.108,.174,.135,WHITE,.046)
    m.tube([(x*side,y,z+.03*side) for x,y in [(.45,-.04),(.51,-.16),(.57,-.16),(.58,.095),(.523,.167)]],.027,COAL,9)
out=home.parent/'Unity/Assets/Resources/Recovery.bytes'
lumen.save(str(out),[m.build() for m in models])
# Das gleiche beschädigte Fahrzeug mit ausgebleichten, grau getönten Pigmenten.
import struct
extra=[]
for file in ('RunningGear','Lumen','VoyageModels','VehicleModels'):
    source=out.with_name(file+'.bytes')
    if not source.exists():continue
    data=source.read_bytes()
    pos=4
    for _ in range(struct.unpack_from('<i',data)[0]):
        name,n,f=struct.unpack_from('<16sii',data,pos)
        key=name.strip(b'\0').decode()
        end=pos+24+n*16+f*4
        if key in ['r_junkCar','r_junkVan','r_littleCar']:
            raw=bytearray(data[pos:end])
            raw[:16]=struct.pack('16s',('ash'+key[2:]).encode())
            for i in range(36,36+16*n,16):
                r,g,b=raw[i:i+3]
                tone=int((r*.30+g*.59+b*.11)*.77)+17
                raw[i:i+3]=bytes((tone,tone+2,tone+4))
            extra.append(raw)
        pos=end
    if len(extra)==3:break
assert len(extra)==3
data=out.read_bytes()
out.write_bytes(struct.pack('<i',struct.unpack_from('<i',data)[0]+3)+data[4:]+b''.join(extra))
