"""Opfer des Roboters und Biomplanet fuer das Intro. Aufruf ueber build_spaceport.py, Ziel: SpaceportModels.bytes.

Masse in Spielkoordinaten (x rechts, y oben, z vorne, Meter), Farben 0 bis 255.

armForeBurnt, botUpperBurnt   aus botfore() und botupper() in hero_robot.py, also immer deckungsgleich, aber aufgerissen und verkohlt
armHandBurnt                  wie armHand, Finger und Daumen fest in verkrampfter Haltung (linke Hand, rechts spiegelt das Spiel z)
armCracksFore, armCracksUpper leuchtende Risse knapp ueber armFore und botUpper, gleicher Ursprung
botCannon                     an Stelle von armHand, Rohr entlang +x, Muendung bei CANNON_MOUTH
botBeam, botSpark             Laenge 1 entlang +z ab Ursprung; botBeam Radius 1. botBeamHead: Stern mit Radius 1
botEyeOff                     Kreuz in den Massen von botEye
alienMotherScar               auf dem Maul von alienMother, gleicher Ursprung
bioPlanet, bioClouds          wie earth und earthClouds aus build_sky.py: Radius 1 und 1.015, Achse y, Alpha der Wolken = Deckkraft
"""
import os

import hero_forms
import hero_robot
from hero_forms import *
from hero_robot import AR,ARDD,TE,TED,JO,JOD,CR,GO,RD,CH,COP,NE

HOT,WHITE,FIRE,EMBER=(255,242,51),(255,250,158),(255,160,44),(255,92,24)
CHAR,ASH,INNER=(25,23,27),(74,68,70),(13,11,14)
BLUE,LEAF=(64,124,196),(76,156,84)
CANNON_MOUTH=.72
# Umrisse aus botfore() und botupper()
FORE=[(-.20,.14),(-.10,.21),(.05,.265),(.25,.300),(.50,.305),(.75,.285),(.98,.235),(1.10,.195),(1.18,.17)]
UPPER=[(-1.32,.01),(-1.30,.12),(-1.24,.24),(-1.12,.325),(-.98,.345),(-.80,.325),(-.60,.295),(-.36,.255),(-.20,.215)]
nz=lambda p,s,o=0:noise.noise(V(p)*s+V((o,o*1.7,-o)))
clamp=lambda x:max(0,min(1,x))


def poly(m,pts,col):
    """Flaeche mit eigenen Punkten, col = Farbe oder Farbe je Punkt"""
    b=len(m.v);m.v+=[tuple(p) for p in pts];m.c+=list(col) if isinstance(col[0],tuple) else [col]*len(pts);m.f.append(tuple(range(b,b+len(pts))))
def merge(m,part,M):
    b=len(m.v);m.v+=[tuple(M@V(p)) for p in part.v];m.c+=part.c;m.f+=[tuple(b+i for i in f) for f in part.f]
def tidy(m):
    """Legt gleiche Punkte gleicher Farbe zusammen und wirft unbenutzte weg"""
    at,v,c,F={},[],[],[]
    for f in m.f:
        row=[]
        for i in f:
            key=(*(round(x,5) for x in m.v[i]),*(round(x) for x in m.c[i]))
            if key not in at:at[key]=len(v);v.append(m.v[i]);c.append(m.c[i])
            if at[key] not in row:row.append(at[key])
        if len(row)>2:F.append(tuple(row))
    m.v,m.c,m.f=v,c,F;return m
def on(x,a,r):return V((x,r*cos(a),r*sin(a)))
def turned(a):return (a+pi)%tau-pi


# ---------------------------------------------------------------- verbrannter Arm

class Hole:
    """Aufgeplatzte Stelle: Mitte (x, Winkel um den Arm, 0 = +y), halbe Breiten in Metern"""
    def __init__(s,x,a,rx,ra,seed):s.x,s.a,s.rx,s.ra,s.seed=x,a,rx,ra,seed
    def far(s,x,a,R):
        """Abstand von der Mitte, 1 = gezackter Rand"""
        u,w=(x-s.x)/s.rx,turned(a-s.a)*R/s.ra;return hypot(u,w)/s.rim(atan2(w,u))
    def rim(s,t):return 1+.20*sin(5*t+s.seed)+.14*sin(9*t+2.3*s.seed)
    def edge(s,t,R,k=1):
        q=k*s.rim(t);return s.x+s.rx*q*cos(t),s.a+s.ra*q*sin(t)/R


def char(c,p,seed,more=0):
    """Russ mit Resten der alten Farbe"""
    n=nz(p,4.2,seed)+.5*nz(p,11,seed);k=clamp(.86+.75*n+more)
    return mx(mx(c,ASH,.35),CHAR if n<.25 else mx(CHAR,ASH,.5),max(.52,k))


def burnt(name,part,K,holes,seed,span,keep=lambda p:False):
    """Verkohlt ein Modell entlang x, schneidet die Loecher heraus und fuellt sie mit Blechfahnen, Kabeln und Glut"""
    m=Mo(name);R=lambda x:cr(K,x)[0]
    near=lambda p:min((h.far(p[0],atan2(p[2],p[1]),R(p[0])) for h in holes),default=9)
    for f in part.f:
        P=[V(part.v[i]) for i in f];C=[part.c[i] for i in f];c=sum(P,V((0,0,0)))/len(P);r=hypot(c.y,c.z)
        if len(P)==4 and r>.72*R(c.x) and near(c)<1.5:
            q=max(2,min(6,int(max((P[1]-P[0]).length,(P[2]-P[1]).length)/.027)+1))
            at=lambda i,j,S:(S[0]*(1-i/q)+S[1]*(i/q))*(1-j/q)+(S[3]*(1-i/q)+S[2]*(i/q))*(j/q)
            D=[V(x[:3]) for x in C]
            for i in range(q):
                for j in range(q):
                    quad=[at(*e,P) for e in((i,j),(i+1,j),(i+1,j+1),(i,j+1))]
                    if near(sum(quad,V((0,0,0)))/4)>1:poly(m,quad,[tuple(at(*e,D)) for e in((i,j),(i+1,j),(i+1,j+1),(i,j+1))])
        else:poly(m,P,C)
    for i,p in enumerate(m.v):
        n=near(p);p=V(p);m.c[i]=char(m.c[i],p,seed,.5*clamp(1.7-n))
        if n<1.16 and nz(p,23,seed)>-.05:m.c[i]=mx(EMBER,CHAR,clamp((n-1)*4))
        if not keep(p):  # Beulen nur nach innen, der Umriss bleibt
            d=1-.07*clamp(1.6*nz(p,3.1,seed+5))-.02*clamp(nz(p,9,seed));m.v[i]=(p.x,p.y*d,p.z*d)
    # dunkles Innenrohr, in den Loechern glimmt es
    x0,x1=span;n=28;k=22
    def inside(j,i,p):
        g=clamp(1.15-near(p))*clamp(.55+1.6*nz(p,13,seed));return mx(INNER,(214,66,20),g*.9)
    m.loft([[tuple(on(x,tau*i/n,.74*R(x))) for i in range(n)] for x in(x0+(x1-x0)*j/k for j in range(k+1))],inside)
    rng=random.Random(seed)
    for h in holes:
        r=R(h.x);count=9
        for k in range(count):  # aufgebogene Blechfahnen
            t0,t1=tau*(k+.06)/count,tau*(k+.94)/count;tm=(t0+t1)/2+rng.uniform(-.12,.12);up=rng.uniform(.035,.085);long=rng.uniform(1.22,1.62)
            def q(t,far,lift):x,a=h.edge(t,r,far);return on(x,a,R(x)+lift)
            a,b=q(t0,1.02,-.004),q(t1,1.02,-.004);c,d=q(t0+.10,1.13,up*.75),q(t1-.10,1.13,up*.75);e=q(tm,long,up*1.25)
            hue=mx(AR if k%3 else CH,CHAR,rng.uniform(.25,.75))
            poly(m,[a,b,d,c],[CHAR,CHAR,hue,hue]);poly(m,[c,d,e],[hue,hue,mx(hue,CHAR,.6)])
            lift=V((0,0,0));m.tube([a,b],.007,EMBER if k%2 else CHAR,5)
        tones=(RD,BLUE,LEAF,GO,RD,CR)
        for k in range(6):  # Kabel: die einen gespannt, die anderen abgerissen
            s=-.75+1.5*k/5;torn=k%2;w=h.a+.72*h.ra*s/r;side=1 if k%4<2 else -1
            far=h.rx*(1.05-.35*s*s);P=[on(h.x-side*far,w,.72*r),on(h.x-side*far*.55,w+rng.uniform(-.06,.06),r*.92)]
            if torn:P+=[on(h.x-side*far*.1,w+rng.uniform(-.2,.2),r+.055+.05*rng.random()),on(h.x+side*far*rng.uniform(.1,.5),w+rng.uniform(-.35,.35),r+.10+.05*rng.random())]
            else:P+=[on(h.x,w+rng.uniform(-.1,.1),r*1.02+.018*rng.random()),on(h.x+side*far*.55,w+rng.uniform(-.06,.06),r*.92),on(h.x+side*far,w,.72*r)]
            P=smooth(P,4);m.tube(P,.0145,mx(tones[k],CHAR,.22),7)
            if torn:
                d=(P[-1]-P[-2]).normalized()
                for z in(-1,0,1):m.tube([P[-1],P[-1]+d*.045+V((.004,.012,.010))*z],lambda t:.005*(1-.6*t),COP,5)
                m.ell(P[-1]+d*.05,(.010,.010,.010),HOT,8,6)
        for k in range(5):  # Glutnester
            x,a=h.edge(rng.uniform(0,tau),r,rng.uniform(.1,.7));m.ell(on(x,a,.755*r),(.030,.018,.024),EMBER if k%2 else FIRE,8,6)
    return tidy(m)


def fore_burnt():
    holes=[Hole(.70,2.45,.165,.150,1.0),Hole(.27,-2.45,.135,.125,2.6),Hole(.90,-.45,.105,.120,4.1),Hole(.20,.72,.090,.095,5.7)]
    m=burnt("armForeBurnt",hero_robot.botfore(),FORE,holes,7,(.02,1.10),lambda p:p.y>.22 and abs(p.x-.55)<.27)
    for a in(.5,2.0,3.4,5.2):  # Russfahnen vom Handgelenk her
        m.tube([on(1.155-.05*k,a+.05*sin(k),cr(FORE,1.155-.05*k)[0]+.012) for k in range(4)],lambda t:.026*(1-t)+.002,CHAR,6,.5)
    return m
def upper_burnt():
    holes=[Hole(-.46,.9,.140,.135,1.9),Hole(-.95,-2.3,.150,.150,3.3),Hole(-.50,-2.0,.110,.110,5.0),Hole(-1.00,1.7,.110,.120,6.2)]
    return burnt("botUpperBurnt",hero_robot.botupper(),UPPER,holes,11,(-1.16,-.22))


def hand_burnt(split=False):
    """Kralle: Finger ungleich nach -z verkrampft, der Zeigefinger hat seine Kuppe verloren"""
    m=Mo("armHandBurnt");merge(m,hero_robot.bothand(),Matrix.Identity(4))
    curls=((14,62,0),(34,66,58),(26,78,70),(48,58,74));fan=(9,2,-4,-12);stub=None
    for i,bend in enumerate(curls):
        M=T(.41,.155-.103*i,0)@RZ(math.radians(fan[i]))
        for k,c in enumerate(bend):
            M=M@RY(math.radians(c))
            if i==0 and k==2:stub=M;break
            merge(m,hero_robot.botfinger(),M);M=M@T(.15,0,0)
    thumb_first=len(m.f)
    merge(m,hero_robot.botthumb(),T(.215,.235,-.10)@RY(math.radians(18))@RZ(math.radians(-74)))
    for i,p in enumerate(m.v):
        g=nz(p,9,3);m.c[i]=char(m.c[i],p,3,.12)
        if g>.42:m.c[i]=mx(m.c[i],EMBER,clamp((g-.42)*3.5))
    if split:
        thumb=Mo('ashThumb')
        thumb.v=[tuple(V(p)-V((.215,.235,-.10))) for p in m.v]
        thumb.c=m.c.copy()
        thumb.f=m.f[thumb_first:]
        m.f=m.f[:thumb_first]
        m.name='ashPalm'
    tones=(RD,GO,BLUE)
    for k,c in enumerate(tones):  # Kabel am Stumpf
        a=tau*k/3;P=smooth([stub@V((-.02,.018*cos(a),.018*sin(a))),stub@V((.05,.030*cos(a),.030*sin(a))),stub@V((.095+.02*k,.055*cos(a),.05*sin(a)-.02))],4)
        m.tube(P,.009,c,6);m.ell(P[-1],(.011,.011,.011),HOT,8,6)
    # aufgeplatzter Handruecken (+z) und Riss in der Flaeche
    m.ell((.205,-.03,.104),(.105,.085,.022),INNER,20,8);m.ell((.21,-.03,.121),(.055,.040,.010),(190,58,20),14,8)
    for k in range(9):
        t=tau*k/9;e=V((cos(t),sin(t)*.85,0));w=V((-sin(t),cos(t),0))*.032;c=V((.205,-.03,.118));o=.030+.022*((k*5)%3)
        hue=mx(AR if k%2 else CR,CHAR,.55);poly(m,[c+e*.095-w,c+e*.095+w,c+e*.135+w*.6+V((0,0,o)),c+e*.135-w*.6+V((0,0,o))],[CHAR,CHAR,hue,hue])
    for k,c in enumerate((RD,LEAF,GO)):
        y=-.075+.045*k;m.tube(smooth([(.115,y,.105),(.17,y+.01,.145+.012*k),(.25,y-.008,.148),(.30,y,.105)],4),.011,mx(c,CHAR,.2),6)
    for s in(-1,1):m.tube(smooth([(.03,s*.10,-.103),(.14,s*.06,-.112),(.24,s*.09,-.110),(.36,s*.05,-.110)],3),lambda t:.010*(1-.7*t),EMBER,5)
    for i in range(6):  # geschwaerzte Manschette
        a=tau*i/6+.3;m.tube([on(-.03,a,.145),on(.05,a+.12,.165)],lambda t:.022*(1-.8*t),CHAR,6)
    if split:return tidy(m),tidy(thumb)
    return tidy(m)


# ---------------------------------------------------------------- Risse

def ribbon(m,P,N,W,core=WHITE,rim=(238,62,12),high=.35):
    """Flaches Band mit hellem Grat: Punkte, Normalen, halbe Breiten"""
    L=[]
    for i,p in enumerate(P):
        d=(P[min(len(P)-1,i+1)]-P[max(0,i-1)]).normalized();w=d.cross(N[i]).normalized()*W[i];L.append((p-w,p+N[i]*W[i]*high,p+w))
    for a,b in zip(L,L[1:]):
        poly(m,[a[0],b[0],b[1],a[1]],[rim,rim,core,core]);poly(m,[a[1],b[1],b[2],a[2]],[core,core,rim,rim])


def veins(name,part,starts,way,x_end,seed,wide=.026):
    """Blitzartig verzweigte Adern auf der Oberflaeche. Sie wandern von den Startpunkten (x, Winkel) in Richtung way"""
    m=Mo(name);tree=part.tree();rng=random.Random(seed)
    def hit(x,a):
        o=on(x,a,.7);p,n,_,_=tree.ray_cast(o,on(x,a,0)-o,.69)
        if p is None:return None
        if n.dot(o-p)<0:n=-n
        return p+n*.0075,n
    def run(x,a,w,steps,drift,level):
        P,N,W=[],[],[]
        def flush():
            if len(P)>1:ribbon(m,P,N,W)
            P.clear();N.clear();W.clear()
        for k in range(steps):
            s=hit(x,a)
            if s is None or (P and (s[0]-P[-1]).length>.125):flush()
            if s:P.append(s[0]);N.append(s[1]);W.append(w*(1-.82*k/steps)*rng.uniform(.75,1.2))
            if level<2 and k>1 and rng.random()<(.17 if level==0 else .08):run(x,a,w*.62,int(steps*rng.uniform(.25,.5))+2,rng.choice((-1,1))*rng.uniform(.5,1.1),level+1)
            zig=rng.uniform(.07,.17)*(1 if k%2 else -1)
            x+=way*rng.uniform(.028,.060);a+=zig+drift*.11
            if (x-x_end)*way>0:break
        flush()
    for x,a in starts:run(x,a,wide*rng.uniform(.8,1.15),34,rng.uniform(-.45,.45),0)
    return m
def cracks_fore():
    return veins("armCracksFore",hero_robot.botfore(),[(1.13,tau*k/5+.2) for k in range(5)]+[(.66,.9)],-1,.07,5)
def cracks_upper():
    return veins("armCracksUpper",hero_robot.botupper(),[(-.24,tau*k/5+.5) for k in range(5)],-1,-1.24,9)


# ---------------------------------------------------------------- Kanone und Strahl

def cannon():
    """Die Hand ist auseinandergeklappt: Rohr in der Mitte, vier Finger und Daumen als Fokusring"""
    m=Mo("botCannon");hot=(206,96,44)
    m.torus((-.01,0,0),(1,0,0),.13,.036,JOD,32,10)
    m.lathe((0,0,0),(1,0,0),[(-.02,.02),(-.02,.150),(.04,.185)],JO,32);m.lathe((0,0,0),(1,0,0),[(.04,.185),(.07,.215),(.20,.225),(.23,.205)],AR,36)
    m.lathe((0,0,0),(1,0,0),[(.23,.205),(.25,.190),(.33,.185),(.35,.170)],TE,36);m.torus((.23,0,0),(1,0,0),.205,.018,CR,40,8)
    m.lathe((0,0,0),(1,0,0),[(.35,.160),(.36,.145),(.56,.135),(.58,.150)],lambda j,i,p:mx(JO,hot,clamp((p[0]-.40)*4)),32)
    for k in range(3):m.torus((.40+.055*k,0,0),(1,0,0),.152,.017,FIRE if k%2 else HOT,36,8)
    # Muendung: aussen Wulst, innen glattes Rohr bis zur gluehenden Linse
    m.lathe((0,0,0),(1,0,0),[(.58,.150),(.60,.178),(.66,.186),(.70,.170),(.71,.150),(.70,.132),(.62,.118),(.55,.112)],lambda j,i,p:CR if j in(2,3) else mx(hot,CHAR,.35) if j>4 else GO,36)
    m.lathe((0,0,0),(1,0,0),[(.55,.112),(.575,.088),(.60,.050),(.61,.003)],lambda j,i,p:FIRE if j==0 else HOT if j==1 else WHITE,28)
    # Fokusring aus fuenf ausgeklappten Fingern
    m.torus((.615,0,0),(1,0,0),.410,.022,GO,48,8);m.torus((.637,0,0),(1,0,0),.408,.012,HOT,48,8)
    for k in range(5):
        F=RX(tau*k/5);thick=1.25 if k==0 else 1  # k = 0 ist der Daumen
        M=F@T(.205,.215,0)
        m.ell(M@V((0,0,0)),(.052,.052,.052),JO,16,10)
        for bend in(50,-26,-18):
            M=M@RZ(math.radians(bend));merge(m,hero_robot.botfinger(),M@SC(1,thick,thick));M=M@T(.15,0,0)
        tip=M@V((.022,0,0));aim=V((CANNON_MOUTH,0,0));d=(aim-tip).normalized()
        m.lathe(tip,d,[(-.02,.030),(.012,.030),(.030,.018),(.045,.003)],lambda j,i,p:JOD if j<2 else HOT,14)
        a=tau*(k+.5)/5  # Speisekabel dazwischen
        m.tube(smooth([on(.10,a,.20),on(.24,a,.265),on(.42,a,.275),on(.60,a,.20)],4),.014,RD if k%2 else CH,8)
    return m


def beam():
    """Kern mit Radius 0.5, zerrissene Huelle aus Nadeln, drei Spiralen bis Radius 1. Alles offen, damit der Kern sichtbar bleibt"""
    m=Mo("botBeam");rng=random.Random(6);n=14;k=60
    ring=lambda z,r:[(r*cos(tau*i/n),r*sin(tau*i/n),z) for i in range(n)]
    rows=[(0,.20),(.004,.40)]+[(.012+.988*j/k,.47+.055*sin(j*1.3)+.03*sin(j*2.9)) for j in range(k+1)]
    m.loft([ring(z,r) for z,r in rows],lambda j,i,p:WHITE if (j+i)%5 else HOT)
    for s in range(2):
        N=128;turns=7;P=[]
        for j in range(N+1):
            t=j/N;a=tau*(turns*t+s/2);r=(.30+.60*min(1,t*30))*(1+.045*sin(23*t*tau+s));P.append((r*cos(a),r*sin(a),t))
        m.loft([[((hypot(x,y)+q*.070)*cos(atan2(y,x)+w),(hypot(x,y)+q*.070)*sin(atan2(y,x)+w),clamp(z+e)) for q,w,e in((1,0,0),(0,.13,.0042),(-1,0,0),(0,-.13,-.0042))] for x,y,z in P],[HOT,FIRE][s])
    for j in range(150):  # Nadeln der Huelle
        a,z,l,r,w=rng.uniform(0,tau),rng.uniform(0,.96),rng.uniform(.02,.07),rng.uniform(.56,.74),rng.uniform(.05,.11);tone=(FIRE,EMBER,HOT)[j%3];z1=min(1,z+l)
        at=lambda q,h,d:((r+d)*cos(q),(r+d)*sin(q),h)
        poly(m,[at(a,z,0),at(a+w,(z+z1)/2,.02),at(a,z1,0),at(a-w,(z+z1)/2,.02)],[HOT,tone,tone,tone])
    return m


def beam_head():
    """Einschlagstern: Der Strahl kommt aus -z, die Zacken spritzen zur Seite und zurueck"""
    m=Mo("botBeamHead");rng=random.Random(8)
    m.ell((0,0,0),(.40,.40,.34),lambda j,i,p:WHITE if nz(p,7,2)>-.15 else HOT,18,12)
    count=44
    for k in range(count):
        z=1-2*(k+.5)/count;a=k*2.399963;e=V((sqrt(1-z*z)*cos(a),sqrt(1-z*z)*sin(a),z));side=1-abs(z+.25)
        far=clamp(.52+.50*side*rng.uniform(.5,1.1)-.10*max(0,z));u=e.cross(V((0,0,1)) if abs(e.z)<.9 else V((1,0,0))).normalized();w=e.cross(u);r=rng.uniform(.07,.13);b=e*.26;q=[b+(u*cos(tau*i/5)+w*sin(tau*i/5))*r for i in range(5)]
        root,tip=(WHITE,FIRE) if k%3 else (HOT,EMBER)
        for i in range(5):poly(m,[q[i],q[(i+1)%5],e*far],[root,root,tip])
    n=40;edge=lambda i,r,d:V((r*cos(tau*i/n),r*sin(tau*i/n),d))  # zerrissene Druckwelle
    for i in range(n):
        o=.80+.16*rng.random();poly(m,[edge(i,.60,-.02),edge(i+1,.60,-.02),edge(i+.75,o,.05),edge(i+.25,o-.03,.05)],[HOT,HOT,EMBER,EMBER])
    for k in range(16):  # Tropfen am Rand
        a=rng.uniform(0,tau);r=rng.uniform(.72,.93);m.ell((r*cos(a),r*sin(a),rng.uniform(-.28,.12)),(.030,.030,.030),FIRE if k%2 else HOT,7,5)
    big=max(V(p).length for p in m.v);m.v=[tuple(V(p)/big) for p in m.v];return m


def spark():
    """Splitter: hinten spitz und rot, vorne hell"""
    m=Mo("botSpark");rows=[(0,.002,EMBER),(.45,.030,FIRE),(.80,.058,HOT),(.92,.045,WHITE),(1,.002,WHITE)];n=6
    m.loft([[(r*cos(tau*i/n+z),r*sin(tau*i/n+z),z) for i in range(n)] for z,r,_ in rows],lambda j,i,p:rows[j][2]);return m


def eye_off():
    """Kreuz statt Auge, Umriss .27 x .37 und Tiefe wie botEye"""
    m=Mo("botEyeOff")
    for s,z in((1,0),(-1,.004)):
        a,b=V((-.108*s,-.155,0)),V((.108*s,.155,0));d=(b-a).normalized();w=V((-d.y,d.x,0));r=.030
        line=[a+(w*cos(t)+d*-sin(t))*r for t in(pi*k/8 for k in range(9))]+[b+(-w*cos(t)+d*sin(t))*r for t in(pi*k/8 for k in range(9))]
        mid=(a+b)/2
        def ring(q,h):
            out=[]
            for p in line:
                along=(p-mid).dot(d);over=(p-mid).dot(w);end=max(-1,min(1,along/(b-mid).length))
                out.append((mid.x+d.x*(along-end*r*(1-q))+w.x*over*q,mid.y+d.y*(along-end*r*(1-q))+w.y*over*q,h))
            return out
        m.loft([ring(1,-.014),ring(1,.012+z),ring(.72,.020+z)],NE)
    return m


# ---------------------------------------------------------------- Brandloch im Mutterschiff

def mother_scar(faces):
    """faces: Flaechen von alienMother. Russ und Risse liegen auf ihrer Haut, das Loch verschliesst das Maul, die Zaehne sind verkohlt"""
    m=Mo("alienMotherScar");rng=random.Random(12);c=V((0,.8,0));hull,hull2,flesh=(74,44,104),(44,30,70),(196,54,120);claw=(226,206,188)
    def plain(points,color):
        tone=color[0] if isinstance(color[0],tuple) else color
        shell,maw=all(hypot(p.x/25,p.y/9.4)<1 for p in points),all(hypot(p.x,p.y-.8)<10 and p.z>17.8 for p in points)
        return max(p.z for p in points)<22 and min(p.z for p in points)>8 and(shell or maw)and not(tone[0]>.8 and tone[1]>.7 and tone[2]>.6)
    V_,F=[],[]
    for points,color in faces:
        if plain(points,color):F.append(tuple(range(len(V_),len(V_)+len(points))));V_+=points
    tree=BVHTree.FromPolygons(V_,F)
    def skin(x,y,lift):
        p,n,_,_=tree.ray_cast(V((x,y,30)),V((0,0,-1)),25)
        if p is None:return None
        n=n if n.z>0 else -n;return p+(n+V((0,0,1))).normalized()*lift,n
    spot=lambda a,r:(c.x+r*cos(a),c.y+r*sin(a))
    # Russ ringsum, aussen ausgefranst
    n=84;J=12;far=lambda k:(11.6+2.6*abs(cos(tau*k/n)))*(1+.22*nz((cos(tau*k/n),sin(tau*k/n),0),2.6,4)+.10*sin(k*2.1))
    grid=[[skin(*spot(tau*k/n,6.3+(far(k)-6.3)*j/J),.30) for k in range(n)] for j in range(J+1)]
    for j in range(J):
        for k in range(n):
            q=[grid[j][k],grid[j][(k+1)%n],grid[j+1][(k+1)%n],grid[j+1][k]]
            if None in q or max(p[0].z for p in q)-min(p[0].z for p in q)>1.3:continue
            if j>J-4 and rng.random()<(j-J+4)*.24:continue
            t=j/J;tone=mx((20,15,24),(50,36,60),t*t);tone=mx(tone,EMBER,.55) if j<2 and rng.random()<.35 else tone
            poly(m,[p[0] for p in q],tone)
    # gluehende Risse
    for k in range(13):
        a=tau*(k+rng.uniform(-.3,.3))/13;r=6.5;P,N,W=[],[],[];end=rng.uniform(10,13)+3.0*abs(cos(a));w=rng.uniform(.26,.44)
        while r<end:
            s=skin(*spot(a,r),.55)
            if s is None or(P and abs(s[0].z-P[-1].z)>1.3):break
            P.append(s[0]);N.append(s[1]);W.append(w*(1.05-(r-6.5)/(end-6.5)))
            a+=rng.uniform(.04,.12)*(1 if len(P)%2 else -1);r+=rng.uniform(.55,.95)
        if len(P)>1:ribbon(m,P,N,W,HOT,EMBER)
    # Loch: gluehender Rand, innen schwarz. Liegt ueberall vor den Flaechen des Mauls
    n=60;edge=lambda k:1+.055*sin(5*tau*k/n+1)+.045*sin(11*tau*k/n)+.03*sin(17*tau*k/n)
    rows=[(7.0,21.50,(30,20,30)),(6.45,22.1,EMBER),(6.05,21.9,HOT),(5.65,21.4,FIRE),(5.2,20.9,(190,48,20)),(4.5,20.5,(84,22,22)),(3.2,20.2,(28,10,20)),(.001,20.0,(9,5,13))]
    rings=[[(*spot(tau*k/n,r*(edge(k) if r>4 else 1)),z) for k in range(n)] for r,z,_ in rows]
    for j in range(len(rows)-1):
        for k in range(n):poly(m,[rings[j][k],rings[j][(k+1)%n],rings[j+1][(k+1)%n],rings[j+1][k]],[rows[j][2],rows[j][2],rows[j+1][2],rows[j+1][2]])
    for k in range(7):  # geborstene Spanten und Glut im Loch
        a=tau*k/7+.4;e=V((cos(a),sin(a),0));b=c+V((0,0,20.9))+e*5.5;t=b-e*rng.uniform(1.6,3.2)+V((-e.y,e.x,0))*rng.uniform(-1,1)+V((0,0,rng.uniform(-.1,.9)))
        m.tube([b,b.lerp(t,.55)+V((0,0,.35)),t],lambda q:.34*(1-.55*q),mx(hull,(20,15,24),.45),7);m.ell(t,(.36,.30,.22),FIRE if k%2 else EMBER,8,6)
    for k in range(9):
        a,r=rng.uniform(0,tau),rng.uniform(.4,3.6);g=rng.uniform(.25,.75);m.ell((*spot(a,r),20.22),(g,g*rng.uniform(.4,.9),.16),(206,58,18) if k%3 else FIRE,9,5)
    # Zaehne: verkohlte Huellen um die alten, mit Glut an der Spitze
    for k in range(10):
        a=tau*(k+.5)/10;e=V((cos(a),sin(a),0));b,t=c+e*7.3+V((0,0,20.2)),c+e*3.6+V((0,0,23.5));d=(t-b).normalized();long=(t-b).length+.35
        m.lathe(b,d,[(0,1.60),(long*.45,1.20),(long*.80,.74),(long,.24)] if k%2 else [(0,1.60),(long*.45,1.24),(long*.84,.92),(long*1.02,.70),(long*1.02,.01)],lambda j,i,p:(18,14,20) if j<2 else (70,30,28) if j==2 else EMBER,10)
    # aufgerissene Platten, nach vorne und aussen gebogen
    for k in range(11):
        a=tau*(k+rng.uniform(-.18,.18))/11;half=rng.uniform(.17,.25);long=rng.uniform(.75,1.2);skew=rng.uniform(-.12,.12);tone=(hull,hull2,flesh)[k%3]
        path=[(7.0,21.0,1),(7.7,22.4*1.0,1.0),(8.8,23.2+.9*long,.80),(10.4,23.9+1.5*long,.52),(11.7+1.2*long,23.6+1.7*long,.10)];L=[]
        for i,(r,z,w) in enumerate(path):
            b=half*w*(1+.25*sin(3.1*i+k));L.append([V((*spot(a+skew*i*.35+s*b,r),z+(.0 if s else .38))) for s in(-1,0,1)])
        hue=[EMBER,mx((26,18,28),EMBER,.15),mx(tone,(22,16,24),.55),mx(tone,(22,16,24),.25),mx(tone,claw,.25)]
        for i in range(len(L)-1):
            for s in(0,1):poly(m,[L[i][s],L[i][s+1],L[i+1][s+1],L[i+1][s]],[hue[i],hue[i],hue[i+1],hue[i+1]])
        for s in(0,2):m.tube([L[i][s] for i in range(1,5)],lambda t:.13*(1-.7*t),mx((26,18,28),claw,.25),5)
    return m


# ---------------------------------------------------------------- Biomplanet

def sky_tools():
    """Kugelnetz und Kuestenschnitt aus build_sky.py, ohne dessen Export"""
    home=os.path.dirname(os.path.abspath(__file__));box={"__file__":os.path.join(home,"build_sky.py"),"__name__":"build_sky"};q=hero_forms.Q
    with open(box["__file__"],encoding="utf-8") as f:exec(compile(f.read().split('\nshells = {"earth"')[0],"build_sky.py","exec"),box)
    hero_forms.Q=q;return box


def way(lon,lat):
    a,b=math.radians(lon),math.radians(lat);return V((sin(a)*cos(b),sin(b),-cos(a)*cos(b)))
def layers(p,s,o,n=5):
    v,k=0,1
    for _ in range(n):v+=k*nz(p,s,o);s*=2.07;k*=.52;o+=7.3
    return v
ATOLLS=[(way(-28,-14),.27,.030),(way(150,22),.20,.026),(way(70,-40),.15,.022),(way(-120,38),.17,.024)]  # Mitte, Radius, halbe Breite
DESERTS=[(way(18,16),.20),(way(118,-8),.17),(way(-95,-12),.15)]
def bio_shore(p):
    """negativ = Land. Runde, verschlungene Kontinente, Inselketten und Kraterringe"""
    q=p+V((layers(p,1.6,31,2),layers(p,1.6,47,2),layers(p,1.6,63,2)))*.28
    h=layers(q,1.28,5)+.03;ridge=1-2.4*abs(nz(q,2.3,19));h+=.13*max(0,ridge)-.02;f=.045-h+.040*layers(p,17,3,3)
    for c,r,w in ATOLLS:
        d=(p-c).length;t=abs(d-r*(1+.30*nz(p,4,2)))-w*(.70+2.1*nz(p,5,8)+.8*nz(p,13,5))
        if d<r*2:f=max(f,.10*clamp((r*1.9-d)/(r*.6)));f=min(f,t*1.6)
    return f
def bio_ground(p,inland):
    grain=layers(p,9,12,3);c=mx((14,74,40),(52,132,50),clamp(.48+1.15*layers(p,3.2,21,3)));c=mx(c,(128,176,60),clamp(1.5*layers(p,2.5,52,3)-.14))
    c=mx(c,(8,52,38),clamp(1.3*nz(p,6.5,71)-.10))
    dry=max((clamp(1.25*(1-(p-o).length/(r*(1+.55*nz(p,5,9))))) for o,r in DESERTS),default=0);c=mx(c,(226,176,98),clamp(dry*1.9)) if inland>.012 else c
    high=clamp((1-6.6*abs(nz(p,2.9,37)))*clamp(inland*9)*1.1+.35*grain-.25);c=mx(c,(128,100,82),high);c=mx(c,(196,176,150),clamp(high*2.6-1.75))
    river=clamp(1.15-26*abs(nz(p,2.2,88)+.05*grain))*clamp(1-high*2)*clamp(inland*40)*clamp(1-dry*3);c=mx(c,(36,160,158),river*.85)
    c=mx(c,(240,218,156),exp(-inland/.010)*.85);return tuple(max(0,min(255,x*(1+.16*grain))) for x in c)
def bio_water(p,off):
    c=mx((6,78,112),(10,122,140),clamp(.5+layers(p,2.6,14,3)));c=mx(c,(22,158,164),exp(-off/.085));c=mx(c,(74,214,196),exp(-off/.026))
    reef=clamp(3.2*nz(p,11,6)-.9)*exp(-off/.16);return mx(c,(96,216,190),.7*reef)
CYCLONES=[(way(-62,24),.42,2.9),(way(52,-26),.36,-2.6),(way(172,-20),.40,-2.8),(way(104,34),.33,2.7)]  # Mitte, Radius, Drehung
def bio_cloud(p):
    q,extra=V(p),0
    for c,r,turn in CYCLONES:
        d=(p-c).length/r
        if d<1:
            q=Matrix.Rotation(turn*(1-d)**2,3,c)@q;e=c.cross(V((0,1,0))).normalized();w=c.cross(e);a=atan2((p-c).dot(w),(p-c).dot(e))
            extra+=(1-d)*(.30+.55*cos(2*a+(5.2 if turn>0 else -5.2)*math.log(d+.05)))-(1.2 if d<.07 else 0)
    lat=asin_(p.y);s=V((q.x,q.y*2.1,q.z));n=layers(s+V((1,1,1))*.10*nz(p,3,4),2.9,44,4)+.30*nz(p,15,3)
    return n+extra+.13*exp(-((lat-.05)/.16)**2)+.08*exp(-((abs(lat)-.95)/.25)**2)-.255
asin_=lambda y:math.asin(max(-1,min(1,y)))


def bio():
    tools=sky_tools();icosphere,cut,surface,opacity=(tools[k] for k in("icosphere","cut","surface","opacity"));out=[]
    points,faces=icosphere(56,globe_mesh=True);points,field,land,sea=cut(points,faces,[bio_shore(V(p)) for p in points]);mesh=[],[]
    surface(mesh,points,sea,lambda i:bio_water(V(points[i]),max(0,field[i])));surface(mesh,points,land,lambda i:bio_ground(V(points[i]),-field[i]))
    print("bioPlanet: Landanteil %.0f %%"%(100*len(land)/(len(land)+len(sea))))
    m=Mo("bioPlanet");m.add([p for p,_ in mesh[0]],mesh[1],lambda i,p:mesh[0][i][1]);out.append(m)
    points,faces=icosphere(56,globe_mesh=True);points,field,_,thick=cut(points,faces,[bio_cloud(V(p)) for p in points]);veil=[],[]
    def colour(i):
        # hoechstens 192: Alpha 200 liesse die Wolke selbst leuchten
        d=clamp(max(0,field[i])/.30);return mx((240,226,204),(255,249,234),d)+(opacity(12+180*d),)
    surface(veil,points,thick,colour,1.015);print("bioClouds: Bedeckung %.0f %%"%(100*len(thick)/len(faces)))
    m=Mo("bioClouds");m.add([p for p,_ in veil[0]],veil[1],lambda i,p:veil[0][i][1]);out.append(m);return out


def build(mother):
    """mother: Flaechenliste von alienMother"""
    q,hero_forms.Q=hero_forms.Q,.56
    try:return [fore_burnt(),upper_burnt(),hand_burnt(),cracks_fore(),cracks_upper(),cannon(),beam(),beam_head(),spark(),eye_off(),mother_scar(mother)]+bio()
    finally:hero_forms.Q=q
