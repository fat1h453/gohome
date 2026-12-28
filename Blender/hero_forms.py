"""Formenbaukasten fuer Spielfigur und Kapselroboter, benutzt von build_heroes.py.

Masse in Spielkoordinaten (x rechts, y oben, z vorne, Meter). Mo sammelt ein Modell aus Rohren, Drehkoerpern und
Schalen, Body ist ein Koerperteil mit wechselndem Querschnitt, auf dem gepolsterte Bahnen, Naehte und Flicken liegen.
Q senkt die Teilung aller runden Formen gemeinsam und bestimmt damit die Zahl der Dreiecke.
"""
import math
import random
from math import atan2,cos,exp,hypot,pi,sin,sqrt,tau

import bpy
from mathutils import Matrix,Vector,noise
from mathutils.bvhtree import BVHTree

def T(x,y,z):return Matrix.Translation((x,y,z))
def RX(a):return Matrix.Rotation(a,4,'X')
def RY(a):return Matrix.Rotation(a,4,'Y')
def RZ(a):return Matrix.Rotation(a,4,'Z')
def SC(x,y=None,z=None):return Matrix.Diagonal((x,x if y is None else y,x if z is None else z,1))
Q=.56
WR=.52  # Teilung rund um Koerperteile
qn=lambda n,lo=6:max(lo,int(round(n*Q)))
def coarse(make,q,*a):
    """baut ein Modell mit eigener Teilung q"""
    global Q
    old,Q=Q,q
    try:return make(*a)
    finally:Q=old
def cr(keys,x):
    """Weiche Interpolation (monoton genug) ueber Stuetzstellen [(x,a,b,..)]"""
    if x<=keys[0][0]:return keys[0][1:]
    if x>=keys[-1][0]:return keys[-1][1:]
    for i in range(len(keys)-1):
        if x<=keys[i+1][0]:break
    k0,k1=keys[i],keys[i+1];h=k1[0]-k0[0];t=(x-k0[0])/h
    def sl(j,c):
        if j==0 or j==len(keys)-1:
            a,b=(keys[0],keys[1]) if j==0 else (keys[-2],keys[-1]);return (b[c]-a[c])/(b[0]-a[0])
        a,b,d=keys[j-1],keys[j],keys[j+1];s0=(b[c]-a[c])/(b[0]-a[0]);s1=(d[c]-b[c])/(d[0]-b[0])
        return 0 if s0*s1<=0 else 2*s0*s1/(s0+s1)
    r=[]
    for c in range(1,len(k0)):
        m0,m1=sl(i,c)*h,sl(i+1,c)*h
        r.append((2*t**3-3*t*t+1)*k0[c]+(t**3-2*t*t+t)*m0+(3*t*t-2*t**3)*k1[c]+(t**3-t*t)*m1)
    return tuple(r)
def mx(a,b,t):return tuple(x+(y-x)*t for x,y in zip(a[:3],b[:3]))+tuple(a[3:])
def V(p):return Vector(p)
def smooth(path,n=6,closed=False):
    P=[V(p) for p in path];N=len(P);out=[]
    for i in range(N if closed else N-1):
        g=(lambda k:P[k%N]) if closed else (lambda k:P[max(0,min(N-1,k))])
        a,b,c,d=g(i-1),g(i),g(i+1),g(i+2)
        for s in range(n):
            t=s/n;out.append(.5*((2*b)+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3))
    if not closed:out.append(P[-1])
    return out
class Mo:
    def __init__(s,name):s.name=name;s.v=[];s.c=[];s.f=[];s.m=Matrix.Identity(4)
    def add(s,vs,fs,col):
        b=len(s.v)
        for i,p in enumerate(vs):
            s.v.append(tuple(s.m@V(p)));s.c.append(col(i,p) if callable(col) else col)
        s.f+=[tuple(b+i for i in f) for f in fs]
    def loft(s,rings,col,caps=(1,1),closed=True):
        n=len(rings[0]);vs=[p for r in rings for p in r];fs=[]
        for r in range(len(rings)-1):
            for i in range(n if closed else n-1):
                j=(i+1)%n;fs.append((r*n+i,r*n+j,(r+1)*n+j,(r+1)*n+i))
        if caps[0]:fs.append(tuple(range(n))[::-1])
        if caps[1]:fs.append(tuple(range((len(rings)-1)*n,len(rings)*n)))
        s.add(vs,fs,(lambda i,p:col(i//n,i%n,p)) if callable(col) else col)
    def ell(s,c,r,col,n=24,k=14,e=1,rot=None):
        rings=[];n=qn(n);k=qn(k,5)
        P=lambda x:math.copysign(abs(x)**e,x)
        for j in range(k+1):
            p=-pi/2+pi*j/k
            if j in(0,k):p*=.985
            ring=[V((r[0]*P(cos(p))*P(sin(tau*i/n)),r[1]*P(sin(p)),r[2]*P(cos(p))*P(cos(tau*i/n)))) for i in range(n)]
            rings.append([tuple((rot@q if rot else q)+V(c)) for q in ring])
        s.loft(rings,col)
    def tube(s,path,r,col,n=10,flat=1,up=(0,1,0),caps=(1,1),closed=False):
        path=[V(p) for p in path];n=qn(n,5);N=len(path);rings=[];u=None
        for i,p in enumerate(path):
            d=(path[(i+1)%N]-path[i-1]) if closed else path[min(N-1,i+1)]-path[max(0,i-1)]
            d.normalize()
            if u is None:
                u=V(up)-d*V(up).dot(d)
                if u.length<1e-3:u=V((1,0,.01))-d*d.x
            else:u=u-d*u.dot(d)
            u.normalize();w=d.cross(u);q=r(i/(N-1)) if callable(r) else r
            rings.append([tuple(p+u*(q*flat*cos(tau*k/n))+w*(q*sin(tau*k/n))) for k in range(n)])
        if closed:rings.append(rings[0]);caps=(0,0)
        s.loft(rings,col,caps)
    def lathe(s,c,axis,prof,col,n=32,round_=0):
        n=qn(n,8);ax=V(axis).normalized();u=ax.cross(V((0,1,0)) if abs(ax.y)<.8 else V((1,0,0))).normalized();w=ax.cross(u);c=V(c)
        s.loft([[tuple(c+ax*a+(u*cos(tau*i/n)+w*sin(tau*i/n))*max(r,.0004)) for i in range(n)] for a,r in prof],col)
    def torus(s,c,axis,R,r,col,n=40,k=10,sq=1):
        n=qn(n,12);k=qn(k);ax=V(axis).normalized();u=ax.cross(V((0,1,0)) if abs(ax.y)<.8 else V((1,0,0))).normalized();w=ax.cross(u);c=V(c)
        s.loft([[tuple(c+(u*cos(tau*i/n)+w*sin(tau*i/n))*(R+r*cos(tau*j/k))+ax*(r*sq*sin(tau*j/k))) for j in range(k)] for i in range(n+1)],col,(0,0))
    def rbox(s,c,size,rad,col,q=4,M=None):
        """Quader mit runden Kanten"""
        h=[max(x/2-rad,1e-4) for x in size];rings=[];nq=q=max(2,q-1)
        def sec(p):
            r=[]
            for (sx,sz,a0) in((1,1,0),(1,-1,pi/2),(-1,-1,pi),(-1,1,3*pi/2)):
                for k in range(nq+1):
                    a=a0+pi/2*k/nq;r.append((sx*h[0]+rad*cos(p)*sin(a),sz*h[2]+rad*cos(p)*cos(a)))
            return r
        for sy in(-1,1):
            for k in range(nq+1):
                p=(-pi/2+pi/2*k/nq) if sy<0 else pi/2*k/nq
                y=sy*h[1]+rad*sin(p)
                rings.append([(x,y,z) for x,z in sec(p)])
        rings=[[tuple(V(c)+((M@V(p)) if M else V(p))) for p in r] for r in rings]
        s.loft(rings,col)
    def build(s):
        """Blender-Objekt mit Punktattribut Pigment, wie lumen.py es erwartet"""
        me=bpy.data.meshes.new(s.name);me.from_pydata([(x,z,y) for x,y,z in s.v],[],s.f)
        b=me.color_attributes.new("Pigment","FLOAT_COLOR","POINT")
        for i,c in enumerate(s.c):b.data[i].color=tuple(x/255 for x in c[:3])+((c[3] if len(c)>3 else 255)/255,)
        o=bpy.data.objects.new(s.name,me);bpy.context.scene.collection.objects.link(o);return o
    def tree(s):return BVHTree.FromPolygons([V(p) for p in s.v],s.f)
def rot(a,ax):return Matrix.Rotation(a,3,ax)
# --- gepolsterte Huelle: Querschnitt aus keys (y,rx,rz_vorn,rz_hinten,cx,cz)
class Body:
    def __init__(s,keys,e=1.0,puff=.55,crease=.0035):s.k=keys;s.e=e;s.puff=puff;s.crease=crease;s.bump=None
    def at(s,a,y,off=0):
        rx,zf,zb,cx,cz=cr(s.k,y);S,C=sin(a),cos(a);P=lambda v:math.copysign(abs(v)**s.e,v)
        z=zf if C>0 else zb;n=V((S/rx,0,C/z)).normalized()
        if s.bump:off+=s.bump(atan2(S,C),y)
        return (cx+rx*P(S)+n.x*off,y,cz+z*P(C)+n.z*off)
    def cloth(s,a,y):
        """Knitterfalten: schraege Grate statt glatter Wuelste"""
        p=V((sin(a)*1.5,y*9+sin(a)*1.2,cos(a)*1.5+s.k[0][1]*40));return s.crease*(1-3.2*abs(noise.noise(p)))
    def wrap(s,mo,y0,y1,col,puff=0,base=0,n=56,k=8,caps=(0,0),edge0=None,edge1=None,fold=None,sharp=.5):
        cl=s.crease and (callable(col) or len(col)<4);rings=[];n=int(n*WR);k=k if callable(col) else max(4,int(k*.72))  # Farbfunktionen zaehlen die Reihen
        for j in range(k+1):
            t=j/k;b=base+puff*s.puff*max(0,sin(pi*t))**sharp;r=[]
            for i in range(n):
                a=tau*i/n;lo=y0+(edge0(a) if edge0 else 0);hi=y1+(edge1(a) if edge1 else 0);y=lo+(hi-lo)*t
                r.append(s.at(a,y,b+(fold(a,t) if fold else 0)+(s.cloth(a,y) if cl else 0)))
            rings.append(r)
        mo.loft(rings,col,caps)
    def line(s,mo,pts,r,col,off=0,n=8,sm=4,closed=False,flat=1):
        """pts = [(Winkel,Hoehe)]"""
        q=[V((a,y,0)) for a,y in pts];q=smooth(q,sm) if sm>1 else q
        mo.tube([s.at(p.x,p.y,off) for p in q],r,col,n,flat)
    def ring(s,mo,y,r,col,off=0,n=56,k=8,sq=1,a0=0,a1=tau):
        rings=[];n=int(n*WR);k=qn(k,5)
        for i in range(n+1):
            a=a0+(a1-a0)*i/n
            rings.append([s.at(a,y+r*sq*sin(tau*j/k),off+r*cos(tau*j/k)) for j in range(k)])
        full=abs(a1-a0-tau)<1e-4
        mo.loft(rings,col,(0,0) if full else (1,1))
    def patch(s,mo,a,y,w,h,col,lift=.008,e=.35,turn=0,n=28,k=5,stitch=None,shape=None,off=0):
        """Aufgesetztes Polster mit runden Ecken, w,h in Metern"""
        rx=cr(s.k,y)[0];rings=[];n=max(10,int(n*.72));P=lambda v:math.copysign(abs(v)**e,v)
        def pt(t,q,o):
            x,z=(P(cos(t))*w/2*q,P(sin(t))*h/2*q)
            if shape:f=shape(t);x,z=cos(t)*w/2*q*f,sin(t)*h/2*q*f
            x,z=x*cos(turn)-z*sin(turn),x*sin(turn)+z*cos(turn)
            return s.at(a+x/rx,y+z,o+off)
        for q,o in((1.0,-.006),(1.0,lift*.55),(.93,lift*.9),(.75,lift),(.02,lift)):
            rings.append([pt(tau*i/n,q,o) for i in range(n)])
        mo.loft(rings,col)
        if stitch:
            m=14
            for i in range(m):
                t=tau*(i+.5)/m;mo.tube([pt(t,.84,lift+.001),pt(t,1.12,lift*.4+.002)],.0022,stitch,5)
