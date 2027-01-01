"""blender -b -P Blender/build_thrust.py. Achse +Z zeigt aus der Düse."""
import sys
from pathlib import Path
from math import sin, cos, tau
import bmesh
base = Path(__file__).resolve().parent
sys.path.insert(0,str(base))
from hero_forms import Mo
import lumen

navy, brass, enamel = (29,48,62),(232,168,62),(235,226,194)
teal, hot, ice, blue = (34,118,122),(244,255,224,200),(76,249,242,200),(31,134,208,200)
axis = (0,0,1)
origin = (0,0,0)

def finish(m):
    obj=m.build()
    mesh=bmesh.new()
    mesh.from_mesh(obj.data)
    bmesh.ops.recalc_face_normals(mesh, faces=mesh.faces)
    bmesh.ops.reverse_faces(mesh,faces=mesh.faces)
    mesh.to_mesh(obj.data)
    mesh.free()
    return obj

def collar():
    m=Mo("fluxCollar")
    profile=[(-.25,.84),(-.19,1),(-.12,1),(-.09,.94),(-.045,.94),
             (0,1),(.09,1),(.145,.94),(.15,.83),(.09,.74),(.035,.73),(.02,.015)]
    colors=[navy,teal,brass,navy,ice,teal,brass,enamel,brass,navy,ice,hot]
    m.lathe(origin,axis,profile,lambda j,i,p:colors[j],40)
    for i in range(12):
        a=tau*i/12
        m.tube([(r*cos(a),r*sin(a),z) for r,z in [(.94,-.22),(1.01,-.14),(1.01,.07),(.93,.13)]],
               .043,brass if i%3==0 else navy,6)
    return finish(m)

def stream():
    m=Mo("fluxStream")
    # Drei Druckzellen und sechs gebogene Lichtfäden
    profile=[(0,.63),(.06,.68),(.18,.36),(.26,.46),(.37,.23),(.46,.29),
             (.60,.14),(.68,.16),(.86,.06),(1,.006)]
    colors=[hot,hot,ice,hot,ice,ice,blue,ice,blue,blue]
    m.lathe(origin,axis,profile,lambda j,i,p:colors[j],24)
    for k in range(6):
        path=[]
        for j in range(13):
            t=j/12
            a=k*tau/6+t*1.35
            r=.76*(1-t)**.82+.055
            path.append((r*cos(a),r*sin(a),.024+t*.79))
        m.tube(path,lambda t:.032-.027*t,ice if k%2 else blue,6)
    for z,r in [(.105,.755),(.275,.565),(.46,.39)]:
        m.torus((0,0,z),axis,r,.022,ice,28,5,sq=.46)
    return finish(m)

lumen.save(base.parent/'Unity/Assets/Resources/FluxDrive.bytes',[collar(),stream()])
