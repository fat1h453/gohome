"""Blender -b --factory-startup --python Blender/build_juniors.py (after build_running_gear)."""
from pathlib import Path
import sys,struct
sys.dont_write_bytecode=True
home=Path(__file__).resolve().parent
exec(compile((home/'build_highway.py').read_text(encoding='utf8').split('\n\ncar_hood()\n')[0],'build_highway.py','exec'))
res=home.parent/'Unity/Assets/Resources'
mint,grass,red,blue,rust=rgb(115,167,136),rgb(96,151,121),rgb(224,63,52),rgb(41,104,181),rgb(149,79,49)
m=Plain("juniorPitch")
for j in range(12):
    m.block((0,.027,-6.6+j*1.2),(11,.048,1.2),grass if j%2 else mint)
for s in SIDES:
    m.block((s*5,.059,0),(.07,.012,13.2),CREAM)
    m.block((0,.059,s*6.6),(10,.012,.07),CREAM)
    m.block((0,.059,s*4.85),(5,.012,.07),CREAM)
    m.block((s*2.5,.059,5.72),(.07,.012,1.76),CREAM)
    m.block((s*2.5,.059,-5.72),(.07,.012,1.76),CREAM)
m.block((0,.06,0),(10,.012,.07),CREAM)
m.torus((0,.061,0),(0,1,0),1.52,.04,CREAM,48,6)
m=Plain('juniorGoal')
for s in SIDES:
    m.tube([(s*1.64,0,0),(s*1.64,1.69,0),(s*1.64,1.69,.55),(s*1.64,.06,1.07),(s*1.64,.06,0)],.071,CREAM,10)
    for k in range(1,8):
        y=k*.21
        m.tube([(s*1.64,y,0),(s*1.64,y,1.07-y*.31)],.014,WHITE,5)
m.tube([(-1.64,1.69,0),(1.64,1.69,0)],.071,CREAM,10)
for k in range(17):
    x=-1.64+.205*k
    m.tube([(x,1.69,0),(x,1.69,.55),(x,.06,1.07)],.014,CREAM,5)
for k in range(9):m.tube([(-1.64,k*.21,1.07-.065*k),(1.64,k*.21,1.07-.065*k)],.012,CREAM,5)
m=Plain('streetBall')
m.ball((0,0,0),.34,CREAM,32,20)
for j in range(12):
    a=j*TAU/5+(PI/5 if j>=5 else 0)
    y=.447 if j<5 else -.447
    v=Vector((.895*math.sin(a),y,.895*math.cos(a))).normalized() if j<10 else Vector((0,1 if j==10 else -1,0))
    u=v.orthogonal().normalized()
    w=v.cross(u)
    ring=[(v+.39*(u*math.sin(k*TAU/5)+w*math.cos(k*TAU/5))).normalized()*.351 for k in range(5)]
    for k in range(5):m.face([v*.353,ring[k-1],ring[k]],INK)
for name,tone in [('redTeam',red),('blueTeam',blue)]:
    m=Plain(name)
    m.ball((0,.443,-.13),(.209,.128,.202),tone,22,10)
    m.ball((0,.461,.058),(.22,.017,.155),tone,20,7)
    m.ball((0,.57,-.13),.029,CREAM,10,7)
    m.torus((0,.43,-.13),(0,1,0),.203,.015,CREAM,20,6)
m=Plain('salvageToy')
# Vorderteil des Originalwracks. Schnittfläche mit rauer Blechplatte, Kabeln und Zugöse schließen.
data=(res/'RunningGear.bytes').read_bytes()
pos=4
for i in range(struct.unpack_from('<i',data)[0]):
    key,n,l=struct.unpack_from('<16sii',data,pos)
    pos+=24
    if key.rstrip(b'\0')==b'r_junkCar':
        verts=list(struct.iter_unpack('<3f4B',data[pos:pos+n*16]))
        for tri in struct.iter_unpack('<3i',data[pos+n*16:pos+n*16+l*4]):
            pts=[verts[j] for j in tri]
            if min(p[2] for p in pts)<.71:continue
            m.face([(x,y,z-1.23) for x,y,z,*_ in pts],[tuple(c/255 for c in p[3:6]) for p in pts])
        break
    pos+=n*16+l*4
m.block((0,.42,-.45),(1.48,.46,.115),rust)
for j in range(7):
    x=-.6+.2*j
    m.ball((x,.51,-.523),.041,STEEL,9,6)
    m.tube([(x,.35,-.47),(x+.07,.23,-.76),(x+.045,.18,-.89-.05*(j%3))],.02,COAL if j%2 else rust,7)
m.torus((0,.38,.76),(1,0,0),.086,.024,CHROME,16,6)
lumen.save(str(res/'Juniors.bytes'),[m.build() for m in models])
