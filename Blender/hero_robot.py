"""Kapselroboter, abgerissener Arm, Speicherknopf und Speicherterminal. Aufruf ueber build_heroes.py.

Der Kopf des Roboters ist das Speicherterminal: botHead heil, termFrame nach dem Absturz. botHead blickt nach +z,
termFrame nach -z, der Ursprung liegt in beiden in der Bildschirmmitte. Gelenke, Tuerweg, Fingerabstaende und Knopfplatz
Drehregler, Werkzeug und Schlagknopf passen zu Rendering/Fernlicht.CapsuleBot.cs, Fernlicht.RobotArm.cs und World/Fernlicht.SaveButton.cs.
"""
from hero_forms import *

COP=(208,110,58);COPD=(140,68,40);SOOT=(24,25,32)
AR=(226,160,56);ARD=(188,122,44);ARDD=(132,72,38);TE=(34,118,122);TED=(22,78,86);JO=(66,74,92);JOD=(44,50,64);CR=(236,224,196);GO=(232,176,82);RD=(216,72,50);CH=(176,186,194)
LI=(52,72,92);LIP=(78,100,122);GLOW=(255,226,150);NE=(110,255,128);GL=(16,44,40)
DEEP=.92;GATE=.80
hk=[(-.36,.60),(-.24,.90),(-.10,1.06),(.06,1.16),(.30,1.245),(.60,1.295),(.92,1.312),(1.24,1.29),(1.54,1.215),(1.78,1.105),(1.98,.965),(2.12,.82),(2.22,.63),(2.28,.46)]
BELLY=.24  # so viel hoeher ist der Bauch als im ersten Entwurf, damit ueber den Haaren der Figur Luft bleibt
def U(y):
    """Hoehe im gestreckten Rumpf: Boden und Zahnrad bleiben, das Band .26 bis 1.60 waechst, Schultern und Hals steigen"""
    return y+BELLY*max(0,min(1,(y-.26)/1.34))
hk=[(U(y),r) for y,r in hk]
hr=lambda y:cr(hk,y)[0]
def ba(a,y,r):return (r*sin(a),y,r*cos(a)*DEEP)
def strip(m,y0,y1,a0,a1,col,puff=0,off=0,n=40,k=8,sharp=.4,inn=0,rfun=None):
    """Blech zwischen zwei Hoehen und Winkeln, leicht gewoelbt, mit Rueckseite inn"""
    R=rfun or hr;f=[];n=max(8,int(n*.66))
    for j in range(k+1):
        t=j/k;y=y0+(y1-y0)*t;f.append([ba(a0+(a1-a0)*i/n,y,R(y)+off+puff*max(0,sin(pi*t))**sharp) for i in range(n+1)])
    full=abs(a1-a0-tau)<1e-6
    m.loft(f,col,(0,0),closed=False)
    if inn:m.loft([[ba(a0+(a1-a0)*i/n,y,R(y)+off-inn) for i in range(n+1)] for y in(y0+(y1-y0)*j/k for j in range(k+1))],col,(0,0),closed=False)
def arcb(m,y,a0,a1,r,col,off=0,n=44,k=10,rfun=None):
    n=max(10,int(n*.66));m.tube([ba(a0+(a1-a0)*i/n,y,(rfun or hr)(y)+off) for i in range(n+1)],r,col,k,closed=False)
def vert(m,a,y0,y1,r,col,off=0,n=16,k=10):m.tube([ba(a,y0+(y1-y0)*i/n,hr(y0+(y1-y0)*i/n)+off) for i in range(n+1)],r,col,k,up=(0,0,1))
def onh(a,y,o=0):return V(ba(a,y,hr(y)+o))
def heart(t):
    x=16*sin(t)**3;y=13*cos(t)-5*cos(2*t)-2*cos(3*t)-cos(4*t);return x/17,y/17
def decal(m,a,y,s,col,fn,o=.004,n=40,off=.004):
    r=hr(y);m.loft([[tuple(onh(a+fn(tau*i/n)[0]*s*q/r,y+fn(tau*i/n)[1]*s*q,off+h)) for i in range(n)] for q,h in((1,-.006),(1,o),(.6,o+.003),(.02,o+.003))],col)
def shell():
    m=Mo("botShell");g0,g1=GATE,tau-GATE
    def P(y0,y1,c,p=.018,n=64,k=8):strip(m,y0,y1,g0,g1,(lambda j,i,q:mx(c,ARDD,.10*(j in(0,k)))),p,0,n,k)
    P(-.02,.26,ARD,.014);P(.26,U(.72),AR,.018,64,10);P(U(.72),U(1.12),TE,.022);P(U(1.12),U(1.60),AR,.018,64,10);P(U(1.60),U(1.98),AR,.014)
    for y in(.26,U(1.60)):arcb(m,y,g0+.03,g1-.03,.013,ARDD,.004,56,8)
    for y in(U(.72),U(1.12)):arcb(m,y,g0+.03,g1-.03,.024,CR,.006,56,10)
    # Boden und Schulterkuppel umlaufend
    strip(m,-.36,-.02,0,tau,lambda j,i,q:JO if j<3 else ARD,.0,0,72,8);m.loft([[ba(tau*i/40,-.36,.60*q) for i in range(40)] for q in(1,.02)],JO)
    strip(m,U(1.98),U(2.22),0,tau,AR,.012,0,72,8);strip(m,U(2.22),U(2.28),0,tau,JO,.0,0,72,3);m.loft([[ba(tau*i/40,U(2.28),.46*q) for i in range(40)] for q in(1,.02)],JO)
    m.tube([ba(tau*i/60,U(1.98),hr(U(1.98))+.012) for i in range(60)],.036,CR,12,closed=True);m.tube([ba(tau*i/60,-.02,hr(-.02)+.006) for i in range(60)],.034,CR,12,closed=True)
    m.tube([ba(tau*i/48,U(2.235),.60) for i in range(48)],.030,GO,10,closed=True)
    # Kabine: geknoepfte Polsterung
    na,ny=70,40;Rr=[]
    a0,a1=GATE-.02,tau-GATE+.02;NU,W=14,8
    btn=[]
    for j in range(ny+1):
        t=j/ny;y=U(1.97)*t;r=[]
        for i in range(na+1):
            u=i/na;a=a0+(a1-a0)*u;p,q=u*NU,t*W;d1=abs(((p+q)*.5)%1-.5)*2;d2=abs(((p-q)*.5)%1-.5)*2
            puff=(1-d1**3)*(1-d2**3);r.append(ba(a,y,min(hr(y)-.05,hr(y)-.095)-.045*puff**.6*min(1,8*t,8*(1-t))))
        Rr.append(r)
    m.loft(Rr,lambda j,i,p:mx(LI,LIP,.55+.45*sin(p[1]*2)),(0,0),closed=False)
    for j in range(1,W):
        for i in range(1,NU):
            if (i+j)%2==0:
                a=a0+(a1-a0)*i/NU;y=U(1.97)*j/W;m.ell(ba(a,y,hr(y)-.110),(.022,.022,.022),GO,12,8)
    m.loft([[ba(tau*i/56,0,1.05*q) for i in range(56)] for q in(1,.02)],(64,70,84))
    # runder Teppich mit Ringen und Decke mit Lampe
    prev=.0
    for r0,r1,c in((.0,.26,RD),(.26,.40,CR),(.40,.56,TE),(.56,.68,GO),(.68,.78,ARDD)):
        m.loft([[ba(tau*i/52,h,max(r,.004)) for i in range(52)] for r,h in((r0,.002),(r0+.004,.022),((r0+r1)/2,.030),(r1-.004,.022),(r1,.002))],c,(0,0))
    m.loft([[ba(tau*i/56,U(1.98),.95*q) for i in range(56)] for q in(1,.02)],LI)
    m.lathe((0,U(1.975),0),(0,-1,0),[(0,.30),(.03,.30),(.05,.26)],GO,40)
    for s in(-1,1):
        m.tube([ba(s*1.02,y,hr(y)-.165) for y in(U(.25+.1*k) for k in range(14))],.024,GLOW,10)
        for y in(.25,U(1.55)):m.ell(ba(s*1.02,y,hr(y)-.16),(.04,.045,.04),GO,14,10)
        m.tube(smooth([ba(s*1.42,U(y),hr(U(y))-d) for y,d in((.80,.10),(.82,.24),(1.0,.26),(1.18,.24),(1.20,.10))],5),.028,RD,12)
    # Rahmen der Oeffnung mit Warnstreifen
    for s in(-1,1):
        N=13
        for k in range(N):
            y0,y1=U(1.96)*k/N,U(1.96)*(k+1)/N;m.tube([ba(s*GATE,y0+(y1-y0)*q/3,hr(y0+(y1-y0)*q/3)-.030) for q in range(4)],.066,JOD if k%2 else GO,16,up=(0,0,1))
    arcb(m,U(1.950),-GATE,GATE,.056,JO,-.050,28,12);arcb(m,-.005,-GATE,GATE,.060,JO,-.02,28,12)
    for k in range(13):
        a=GATE+.22+(tau-2*GATE-.44)*k/12
        for y in(.14,U(1.74)):m.ell(onh(a,y,.016),(.027,.027,.027),CH,12,8)
    # Schultern, Kuehlrippen, Tornister, Sticker
    for s in(-1,1):
        m.lathe((s*1.00,U(1.66),0),(s,0,0),[(0,.30),(.10,.30),(.12,.27),(.20,.24),(.42,.24)],JO,36)
        m.torus((s*1.20,U(1.66),0),(1,0,0),.275,.042,GO,44,12)
        for k in range(2):m.torus((s*(1.30+.07*k),U(1.66),0),(1,0,0),.225,.030,JOD,36,10)
        x=s*.42;m.lathe((x,.34,-1.36),(0,1,0),[(0,.17),(.03,.23),(.08,.25),(1.00+BELLY,.25),(1.09+BELLY,.225),(1.16+BELLY,.16),(1.19+BELLY,.07),(1.20+BELLY,.004)],TE,40)
        for y in(.52,1.28+BELLY):m.torus((x,y,-1.36),(0,1,0),.250,.026,GO,40,10)
        m.lathe((x,.34,-1.36),(0,-1,0),[(0,.15),(.08,.13),(.12,.16),(.24,.23),(.25,.215),(.14,.12)],JOD,32);m.torus((x,.10,-1.36),(0,1,0),.225,.018,GO,36,8)
        m.rbox((x,U(.90),-1.605),(.16,.34,.03),.012,CR)
    m.rbox((0,U(.92),-1.30),(.46,.60,.22),.06,ARD,6)
    for k in range(4):m.rbox((0,U(.92)-.16+.10*k,-1.41),(.30,.045,.04),.018,JOD)
    decal(m,-1.30,U(1.36),.10,RD,heart);
    st=lambda t:((.70+.30*cos(5*t))*sin(t),(.70+.30*cos(5*t))*cos(t))
    decal(m,1.28,U(1.36),.115,CR,st);decal(m,1.28,U(1.36),.075,GO,st,.008)
    for s in(-1,1):
        for k in range(3):m.ell(onh(s*(1.12+.14*k),U(.92),.030),(.040,.040,.040),(GO,RD,NE)[k],16,10)
    # Ausleger fuer den Drehregler auf seiner rechten Seite
    x,y,z=DIAL
    m.tube(smooth([(.86,-.20,.60),(1.12,-.24,.80),(1.40,-.12,.90),(x,.10,z-.16),(x,y-.02,z-.16)],5),.060,JO,14);m.ell((.86,-.20,.60),(.15,.12,.15),JOD,18,12);m.torus((1.12,-.24,.80),(1,-.1,.6),.066,.020,GO,24,8)
    m.lathe((x,y,z-.22),(0,0,1),[(0,.10),(.03,.15),(.09,.15),(.12,.09),(.20,.07)],TED,28)
    # Hals
    for k in range(3):m.torus((0,U(2.29)+.075*k,0),(0,1,0),.36-.02*k,.048,JOD if k%2==0 else JO,44,12)
    m.lathe((0,U(2.45),0),(0,1,0),[(0,.30),(.03,.34),(.07,.34),(.09,.30)],GO,40)
    return m
DIAL=(1.60,.42,1.02)  # Mitte des Drehreglers, steht auch in Fernlicht.CapsuleBot.cs
def gearwheel(m,teeth,R,depth,th,col,M,edge):
    """Zahnrad um die z-Achse, Teilkreis R. Ein Zahn zeigt nach +y"""
    old=m.m;m.m=old@M;P=[]
    for i in range(teeth):
        for a,r in((-.50,R-depth),(-.30,R-depth),(-.17,R+depth*.85),(.17,R+depth*.85),(.30,R-depth)):P.append((tau*(i+a)/teeth,r))
    ring=lambda q,z:[((r-q)*sin(a),(r-q)*cos(a),z) for a,r in P]
    m.loft([ring(.012,-th/2),ring(0,-th/2+.012),ring(0,th/2-.012),ring(.012,th/2)],lambda j,i,p:edge if j in(1,2) else col,(1,1));m.m=old
def dial():
    """Drehregler: grosses Zahnrad mit Zeiger, dreht sich mit der Figur"""
    m=Mo("botDial");gearwheel(m,28,.34,.030,.10,GO,Matrix.Identity(4),ARDD)
    m.lathe((0,0,.045),(0,0,1),[(0,.285),(.018,.285),(.024,.270),(.010,.250),(.010,.02)],ARD,48)
    for k in range(5):a=tau*(k+.5)/5;m.lathe((.178*sin(a),.178*cos(a),.052),(0,0,1),[(0,.058),(.012,.058),(.014,.046),(.004,.044),(.004,.003)],lambda j,i,p:CR if j<2 else SOOT,20)
    m.lathe((0,0,.05),(0,0,1),[(0,.095),(.05,.095),(.066,.078),(.070,.003)],TE,32);m.torus((0,0,.10),(0,0,1),.090,.013,CR,32,8)
    m.rbox((0,.190,.070),(.040,.170,.030),.010,RD);m.ell((0,.262,.082),(.034,.034,.018),RD,16,8)
    return m
def tool():
    """Werkzeug statt der Finger: Handwurzel im Ursprung, x zeigt nach vorne, y ist die Achse des Ritzels"""
    m=Mo("botTool");m.lathe((.36,0,0),(1,0,0),[(0,.17),(.05,.17),(.07,.145),(.10,.145),(.12,.10)],JO,30);m.torus((.42,0,0),(1,0,0),.165,.020,GO,34,8)
    m.lathe((.46,0,0),(1,0,0),[(0,.075),(.17,.075),(.18,.060)],CH,20)
    for k in range(3):m.torus((.50+.045*k,0,0),(1,0,0),.075,.014,JOD,22,6)
    for s in(-1,1):m.rbox((.735,s*.098,0),(.24,.030,.11),.013,TE);m.lathe((.80,s*.110,0),(0,s,0),[(0,.045),(.014,.045),(.022,.030),(.024,.003)],GO,18)
    m.rbox((.635,0,0),(.05,.22,.12),.016,TE);m.tube([(.80,-.10,0),(.80,.10,0)],.026,CH,10)
    return m
def pinion():
    m=Mo("botPinion");gearwheel(m,8,.1313,.034,.13,CH,RX(-pi/2),JOD);m.torus((0,.066,0),(0,1,0),.060,.012,RD,20,6);return m
def button():
    """Roter Schlagknopf rechts am Kopf, Mitte der Fassung im Ursprung, Schlagflaeche zeigt nach +x"""
    m=Mo("botButton");m.lathe((0,0,0),(1,0,0),[(.0,.172),(.06,.172),(.13,.168),(.165,.140),(.178,.095),(.180,.003)],RD,36);m.torus((.075,0,0),(1,0,0),.172,.010,(150,40,32),36,6);return m
DIE=.15         # halbe Kantenlaenge des Wuerfels
DIE_AT=(.205,0,0)  # Wuerfelmitte vom Ursprung der Fassung (SOCKET_BUTTON) aus, so dreht er sich um jede Achse frei
def die():
    """Spielwuerfel mit runden Kanten, Ursprung in der Mitte. +y 6, -y 1, +z 5, -z 2, +x 4, -x 3"""
    m=Mo("botDie");m.rbox((0,0,0),(2*DIE,)*3,.034,(246,236,212),6);k=.072
    P={1:[(0,0)],2:[(-k,-k),(k,k)],3:[(-k,-k),(0,0),(k,k)],4:[(-k,-k),(-k,k),(k,-k),(k,k)],5:[(-k,-k),(-k,k),(k,-k),(k,k),(0,0)],6:[(s*k,q) for s in(-1,1) for q in(-k,0,k)]}
    for n,ax in((6,(0,1,0)),(1,(0,-1,0)),(5,(0,0,1)),(2,(0,0,-1)),(4,(1,0,0)),(3,(-1,0,0))):
        a=V(ax);u=V((a.y,a.z,a.x));w=a.cross(u);r=.042 if n==1 else .027
        for p,q in P[n]:m.lathe(a*DIE+u*p+w*q,ax,[(-.004,r),(.0012,r),(.0040,r*.80),(.0050,r*.45),(.0052,.0005)],lambda j,i,p:(158,44,34) if j<2 else RD,26)
    return m
def diepin():
    """Lagerzapfen des Wuerfels in der Fassung, Ursprung wie botButton. Er endet in der Wuerfelmitte und steckt so bei jeder Drehung richtig"""
    m=Mo("botDiePin");X=(1,0,0);o=(0,0,0)
    m.lathe(o,X,[(-.036,.120),(-.022,.120),(-.014,.108),(-.012,.050)],GO,36);m.lathe(o,X,[(-.014,.056),(.004,.052),(.010,.040)],JO,28)
    m.lathe(o,X,[(.0,.030),(DIE_AT[0]-.02,.030),(DIE_AT[0],.020)],CH,24);m.torus((.024,0,0),X,.030,.010,GO,26,8)
    return m
def door():
    m=Mo("botDoor");o=.052;g=GATE+.05
    for y0,y1,c in((.03,.26,ARD),(.26,U(.72),AR),(U(.72),U(1.12),TE),(U(1.12),U(1.60),AR),(U(1.60),U(1.94),AR)):strip(m,y0,y1,.02,g,c,.014,o,16,8,inn=.05)
    for y in(U(.72),U(1.12)):arcb(m,y,.02,g,.022,CR,o+.004,16,10)
    for y in(.03,U(1.94)):arcb(m,y,.0,g,.034,CR,o,16,10)
    for k in range(12):
        y0,y1=.03+(U(1.94)-.03)*k/12,.03+(U(1.94)-.03)*(k+1)/12;m.tube([ba(.028,y0+(y1-y0)*q/3,hr(y0+(y1-y0)*q/3)+o-.002) for q in range(4)],.036,GO if k%2 else JOD,12,up=(0,0,1))
    vert(m,g,.03,U(1.94),.030,CR,o)
    w=U(1.40);e=lambda t,q:tuple(V(ba(.03+q*sin(t)/1.2,w+q*cos(t),hr(w+q*cos(t))+o+.022)))
    m.loft([[tuple(V(e(pi*i/20,.25*q))+V((0,0,.03*(1-q*q)))) for i in range(21)] for q in(1,.8,.5,.02)],(96,190,200),(0,0),closed=False)
    m.tube([e(pi*i/24,.27) for i in range(25)],.042,GO,14)
    for k in range(5):m.ell(V(e(pi*(k+.5)/5,.27))+V((0,0,.04)),(.017,.017,.012),ARDD,10,6)
    for y in(U(.45),U(.92)):m.rbox(onh(.17,y,o+.035),(.20,.13,.06),.024,JO);m.rbox(onh(.17,y,o+.066),(.13,.055,.04),.018,RD)
    return m
def pelvis():
    m=Mo("botPelvis");m.lathe((0,-.30,0),(0,-1,0),[(0,.62),(.05,.61),(.12,.56),(.17,.46),(.18,.02)],JO,48);m.torus((0,-.36,0),(0,1,0),.585,.028,GO,52,10)
    for s in(-1,1):m.ell((s*.48,-.44,0),(.27,.22,.27),JO,32,18)
    return m
def leg():
    m=Mo("botLeg")
    m.lathe((0,0,0),(0,-1,0),[(0,.17),(.14,.17)],JO,28)
    m.lathe((0,-.10,0),(0,-1,0),[(0,.17),(.012,.235),(.05,.270),(.10,.278),(.24,.282),(.29,.272),(.31,.24)],lambda j,i,p:AR,40)
    m.torus((0,-.215,0),(0,1,0),.279,.024,TE,44,10,1.3);m.torus((0,-.395,0),(0,1,0),.262,.034,CR,44,12)
    n=48;P=lambda v,e:math.copysign(abs(v)**e,v)
    ring=lambda y,w,l,dz:[(w*P(sin(tau*i/n),.72),y,dz+l*P(cos(tau*i/n),.72)) for i in range(n)]
    m.loft([ring(-.61,.265,.345,.07),ring(-.605,.285,.365,.07),ring(-.56,.290,.37,.07),ring(-.545,.280,.36,.07)],JOD)
    m.loft([ring(-.55,.268,.345,.07),ring(-.50,.272,.348,.07),ring(-.46,.262,.325,.055),ring(-.42,.236,.275,.025),ring(-.39,.20,.215,.0)],lambda j,i,p:ARD if i<9 or i>39 else AR)
    for x in(-.13,0,.13):m.ell((x,-.505,.405-.02*abs(x)*4),(.022,.022,.016),CR,12,8)
    return m
def limb(m,rows,n=36,sy=1,sz=1):
    """Drehkoerper entlang x: (x, Radius, Farbe ab hier)"""
    for (x0,r0,c),(x1,r1,_) in zip(rows,rows[1:]):
        k=4;m.loft([[(x0+(x1-x0)*j/k,(r0+(r1-r0)*j/k)*cos(tau*i/n)*sy,(r0+(r1-r0)*j/k)*sin(tau*i/n)*sz) for i in range(n)] for j in range(k+1)],c,(0,0))
def soft(keys,a,b,k=10):return [(a+(b-a)*i/k,cr(keys,a+(b-a)*i/k)[0]) for i in range(k+1)]
def lim(m,keys,a,b,col,k=10,n=36,puff=0):
    R=soft(keys,a,b,k);m.loft([[(x,(r+puff*sin(pi*j/k)**.4 if 0<j<k else r)*cos(tau*i/n),(r+(puff*sin(pi*j/k)**.4 if 0<j<k else 0))*sin(tau*i/n)) for i in range(n)] for j,(x,r) in enumerate(R)],col)
def botupper():
    m=Mo("botUpper");K=[(-1.32,.01),(-1.30,.12),(-1.24,.24),(-1.12,.325),(-.98,.345),(-.80,.325),(-.60,.295),(-.36,.255),(-.20,.215)]
    lim(m,K,-1.32,-.82,AR,14);lim(m,K,-.82,-.62,TE,6,puff=.012);lim(m,K,-.62,-.24,AR,8,puff=.012)
    for x in(-.82,-.62):m.torus((x,0,0),(1,0,0),cr(K,x)[0],.024,CR,40,10)
    for k in range(3):m.torus((-.19+.055*k,0,0),(1,0,0),.185,.036,JOD,32,10)
    m.ell((0,0,0),(.205,.205,.205),JO,32,18)
    for s in(-1,1):m.lathe((0,0,s*.15),(0,0,s),[(0,.13),(.055,.13),(.07,.10),(.06,.05),(.075,.003)],GO,28)
    return m
def botfore():
    m=Mo("armFore");K=[(-.20,.14),(-.10,.21),(.05,.265),(.25,.300),(.50,.305),(.75,.285),(.98,.235),(1.10,.195),(1.18,.17)]
    m.ell((0,0,0),(.20,.20,.20),JO,28,16)
    for k in range(3):m.torus((-.10+.055*k,0,0),(1,0,0),.17+.018*k,.036,JOD,32,10)
    lim(m,K,.05,.28,AR,8,puff=.012);lim(m,K,.28,.82,AR,12,puff=.010);lim(m,K,.82,1.04,TE,8,puff=.012);lim(m,K,1.04,1.16,JO,5)
    for x in(.05,.28,.82,1.04):m.torus((x,0,0),(1,0,0),cr(K,x)[0]+.004,.022,CR if x!=.28 else ARDD,44,10)
    m.torus((1.15,0,0),(1,0,0),.165,.035,GO,36,10)
    # Fassung des Speicherknopfs
    m.lathe((.55,.26,0),(0,1,0),[(0,.24),(.03,.24),(.055,.215),(.075,.17)],JO,40);m.torus((.55,.310,0),(0,1,0),.195,.024,GO,44,10);m.lathe((.55,.30,0),(0,1,0),[(0,.10),(.035,.10),(.035,.05)],JOD,28)
    for s in(-1,1):
        m.tube(smooth([(.10,.10,s*.262),(.30,.10,s*.318),(.70,.09,s*.300),(.96,.07,s*.248)],5),.020,CH,10)
        m.lathe((.44,-.05,s*.285),(0,0,s),[(0,.12),(.035,.12),(.05,.095),(.04,.085),(.045,.003)],lambda j,i,p:CR if j<3 else GL,30)
        m.tube([(.44,-.05,s*.335),(.44+.05,-.05+.045,s*.335)],.008,RD,6)
    return m
def bothand():
    m=Mo("armHand");m.rbox((.215,0,0),(.40,.40,.21),.085,AR,8);m.rbox((.20,0,.085),(.24,.24,.07),.03,CR,6);m.torus((-.01,0,0),(1,0,0),.13,.036,JOD,32,10)
    for i in range(4):m.ell((.405,.155-.103*i,0),(.052,.050,.060),JO,18,12)
    m.ell((.165,.205,-.015),(.120,.065,.105),JO,20,12);m.ell((.20,0,.122),(.03,.03,.012),RD,16,8)
    return m
GRIP_CAN=1.6/.74  # Dose (1.6) gemessen im Massstab der Hand (BotArm .74), beide Werte stehen in Rendering
GRIP_AT=(.31,-.11,-.245)  # Griffmitte der Dose (Dose lokal y=.16) in Handkoordinaten; Dosenachse +y, Duese nach -z
GRIP_INDEX=(.400,.155,-.030)  # Grundgelenk des Zeigefingers in Handkoordinaten, Ursprung von armGripIndex
HEAD_DOWN=.012  # so weit senkt sich der Spruehkopf beim Druecken (Dosenmass)
def bothandgrip(index=False):
    """Linke Hand als Faust um die Spruehdose. Ursprung und Massstab wie armHand, Handflaeche nach -z.
    Drei Finger umschliessen den Korpus, der Daumen kommt von der Gegenseite. index=True baut nur den Zeigefinger
    (armGripIndex, Ursprung GRIP_INDEX): Er liegt gedrueckt auf dem Spruehkopf, eine positive Drehung um x hebt ihn an."""
    m=Mo("armGripIndex" if index else "armHandGrip");gx,gy,gz=GRIP_AT;rc=.065*GRIP_CAN;PW=lambda v,e:math.copysign(abs(v)**e,v)
    def solid(a,b,prof,col,n,flat=1,e=1,up=(0,1,0),turn=.5):
        """Glied von a nach b: prof = (Weg laengs, Radius), flat streckt den Querschnitt entlang up"""
        a,b=V(a),V(b);d=(b-a).normalized();u=(V(up)-d*V(up).dot(d)).normalized();w=d.cross(u)
        m.loft([[tuple(a+d*q+u*(r*flat*PW(cos(tau*(i+turn)/n),e))+w*(r*PW(sin(tau*(i+turn)/n),e))) for i in range(n)] for q,r in prof],col)
    def block(x0,x1,hy,hz,cut,edge,z,col):
        """Quader entlang x mit gebrochenen Kanten"""
        def ring(x,g):
            y,q=hy-g,hz-g;c=cut;return [(x,sy*p,z+sz*o) for sy,sz,p,o in((1,1,y-c,q),(1,1,y,q-c),(1,-1,y,q-c),(1,-1,y-c,q),(-1,-1,y-c,q),(-1,-1,y,q-c),(-1,1,y,q-c),(-1,1,y-c,q))]
        m.loft([r[::-1] for r in(ring(x0,edge),ring(x0+edge,0),ring(x1-edge,0),ring(x1,edge))],col)
    def finger(P,up):
        for a,b in zip(P,P[1:]):
            l=(V(b)-V(a)).length;solid(a,b,[(.010,.040),(.026,.050),(l-.030,.049),(l-.008,.037)],AR,7,up=up)
        m.tube([V(P[0])]+P[1:-1]+[V(P[-1])+(V(P[-1])-V(P[-2])).normalized()*.012],.033,JO,4,up=up)
    def tangent(p,R,l,s):
        """Naechstes Gelenk: Das Glied beruehrt den Kreis um die Dosenachse"""
        x,z=gx-p[0],gz-p[2];d=hypot(x,z);a=atan2(z,x)+s*math.asin(min(1,R/d));return (p[0]+l*cos(a),p[1],p[2]+l*sin(a))
    if index:
        m.m=T(-GRIP_INDEX[0],-GRIP_INDEX[1],-GRIP_INDEX[2])
        top=gy+(.393-HEAD_DOWN-.16)*GRIP_CAN  # Oberkante des gedrueckten Spruehkopfs
        # Bogen ueber die Dose, die Kuppe kommt von hinten oben auf den Kopf und laesst die Duese frei
        P=[GRIP_INDEX,(.425,.325,.015),(.392,top+.112,-.070),(gx+.004,top+.052,gz-.030)]
        finger(P,(1,0,0));m.ell(P[0],(.050,.050,.050),JO,14,10)
        for q in P[1:3]:m.ell(q,(.044,.044,.044),JO,12,8)
        d=(V(P[3])-V(P[2])).normalized();m.ell(V(P[3])-d*.012,(.047,.043,.047),AR,14,10)
        m.lathe((gx,top-.001,gz-.012),(0,1,0),[(0,.034),(.012,.042),(.030,.040)],JOD,16)  # Gummikuppe auf dem Spruehkopf
        return m
    m.ell(GRIP_INDEX,(.058,.056,.058),JOD,16,10)  # Gelenkpfanne des Zeigefingers
    block(.015,.415,.20,.105,.055,.045,0,AR);block(.08,.32,.12,.030,.022,.018,.092,CR)
    solid((-.046,0,0),(1,0,0),[(0,.135),(.018,.166),(.054,.166),(.075,.135)],JOD,10)
    solid((.20,0,.110),(.20,0,1),[(0,.034),(.020,.024)],RD,6)
    for i in(1,2,3):
        P=[(.41,.155-.103*i,-.07)]
        for k in range(3):P.append(tangent(P[-1],rc+.048,.15,1))
        finger(P,(0,1,0))
    # Daumen: Ballen, zwei Glieder, dunkles Scharnier
    A=(.135,.165,-.075);B=tangent(A,rc+.064,.185,-1);B=(B[0],.135,B[2]);C=tangent(B,rc+.058,.165,-1);C=(C[0],.115,C[2])
    solid((.235,.185,.0),A,[(-.02,.045),(.03,.078),(.105,.082),(.150,.050)],JO,8)
    solid(A,B,[(0,.050),(.03,.066),(.150,.064),(.176,.050)],AR,8,1.12,.85)
    solid(B,C,[(.008,.048),(.03,.060),(.125,.058),(.172,.030)],AR,8,1.15,.85)
    solid((B[0],B[1]-.062,B[2]),(B[0],1,B[2]),[(0,.040),(.124,.040)],JO,6,up=(1,0,0))
    return m
def botfinger():
    m=Mo("armFinger");m.lathe((0,0,0),(1,0,0),[(-.004,.02),(.004,.040),(.02,.049),(.09,.050),(.125,.046),(.142,.034),(.147,.003)],AR,20);m.torus((.035,0,0),(1,0,0),.047,.010,CR,20,8);m.ell((.15,0,0),(.036,.036,.036),JO,14,10);return m
# Daumen: (x, y, halbe Tiefe in x, halbe Breite in z). Das Grundglied lehnt leicht vor, das Endglied deutlich nach hinten (-x)
THUMB_LOW=[(-.012,-.035,.060,.064),(-.010,-.012,.088,.090),(-.004,.030,.095,.097),(.006,.085,.090,.093),(.016,.135,.081,.088),(.020,.158,.070,.078)]
THUMB_TOP=[(.019,.176,.066,.076),(.014,.195,.077,.088),(.001,.235,.079,.094),(-.017,.285,.075,.095),(-.033,.325,.066,.090),(-.046,.355,.050,.076),(-.055,.376,.029,.050),(-.059,.385,.006,.012)]
def botthumb():
    m=Mo("armThumb");n=20;P=lambda v:math.copysign(abs(v)**.78,v)  # etwas kantig wie ein Gehaeuse
    def part(keys):
        K=[(y,x,a,b) for x,y,a,b in keys];rings=[]
        for i in range(len(K)*2-1):
            y=K[i//2][0] if i%2==0 else (K[i//2][0]+K[i//2+1][0])/2;x,a,b=cr(K,y)
            rings.append([(x+a*P(cos(tau*k/n)),y,b*P(sin(tau*k/n))) for k in range(n)])
        m.loft(rings,AR)
    part(THUMB_LOW);part(THUMB_TOP)
    # Knick: Scharnier quer zum Daumen, aussen mit Schraubenkappen
    m.lathe((.020,.167,0),(0,0,1),[(-.088,.003),(-.088,.040),(-.082,.046),(.082,.046),(.088,.040),(.088,.003)],JO,20)
    for s in(-1,1):m.lathe((.020,.167,s*.086),(0,0,s),[(0,.030),(.010,.028),(.012,.003)],CR,14)
    # Nagelplatte auf dem Ruecken des Endglieds, mit dunklem Bett
    K=[(y,x,a,b) for x,y,a,b in THUMB_TOP]
    for grow,lift,col in((1,.003,JOD),(.80,.011,CR)):
        rows=[]
        for j in range(9):
            q=-1+2*j/8;y=.300+.062*grow*q;x,a,b=cr(K,y);w=1.15*grow*max(.02,1-abs(q)**4)**.5
            rows.append([(x-(a+lift)*P(cos(w*p)),y,(b+lift)*P(sin(w*p))) for p in(-1,-.6,-.2,.2,.6,1)])
        m.loft(rows,col,(0,0),closed=False)
    return m
def botkey():
    m=Mo("armKey");m.m=T(0,-.045,0)
    m.lathe((0,0,0),(0,1,0),[(-.415,.10),(-.30,.10),(-.29,.13),(-.18,.15),(-.10,.27),(-.05,.42),(-.03,.47)],lambda j,i,p:JO if j<3 else (24,120,44),48)
    m.lathe((0,-.03,0),(0,1,0),[(0,.47),(.02,.50),(.05,.50),(.075,.47),(.09,.40),(.105,.20),(.108,.003)],(60,222,70),56);m.torus((0,-.015,0),(0,1,0),.485,.026,GO,56,10)
    # Diskettensymbol
    m.rbox((0,.082,0),(.36,.02,.36),.009,(24,110,44));m.rbox((0,.092,-.10),(.20,.02,.12),.008,(200,255,200));m.rbox((0,.092,.09),(.24,.02,.15),.008,(200,255,200))
    return m
def spray():
    """Spruehdose fuer die Greifhand: Drehpunkt Mitte der Griffflaeche, Achse y, Duese spritzt nach +z. Radius .13 passt in
    die geschlossenen armFinger. Alpha 120 (Etikett, Deckelring, Duese) nimmt die gewaehlte Farbe ueber _PackTint an."""
    m=Mo("sprayCan");up=(0,1,0);o=(0,0,0);TINT=(236,236,236,120);TINTD=(176,176,176,120)
    m.lathe(o,up,[(-.312,.108),(-.320,.116),(-.316,.130),(-.300,.134),(-.288,.127)],CH,44)      # Bodenfalz
    m.lathe(o,up,[(-.290,.126),(-.222,.126)],CH,44)
    m.lathe(o,up,[(-.224,.128),(-.220,.1305),(.176,.1305),(.180,.128)],TINT,44)                  # Etikett
    m.torus((0,-.200,0),up,.1300,.0050,TINTD,44,8);m.torus((0,.156,0),up,.1300,.0050,TINTD,44,8)
    m.lathe(o,up,[(.178,.126),(.226,.126)],CH,44)
    m.lathe(o,up,[(.222,.127),(.232,.134),(.246,.132),(.254,.120)],TINT,44)                      # Deckelring
    m.lathe(o,up,[(.248,.120),(.274,.104),(.296,.074),(.306,.052)],CH,44)                        # Schulter
    m.lathe(o,up,[(.300,.050),(.306,.056),(.318,.056),(.324,.048),(.320,.030)],JOD,32)           # Ventilteller
    m.lathe(o,up,[(.316,.017),(.352,.017)],CH,20)
    m.lathe(o,up,[(.346,.034),(.350,.040),(.392,.038),(.404,.032),(.400,.012)],TINT,32)          # Spruehkopf
    m.lathe((0,.374,.030),(0,0,1),[(0,.018),(.020,.017),(.026,.012)],JOD,18);m.lathe((0,.374,.054),(0,0,1),[(0,.0060),(.0045,.0050)],CR,12)
    # Zeichen auf dem Etikett: Tropfen vorne
    ring=[(sin(a)*.040*(1-.55*max(0,cos(a))**2),.045*-cos(a)+(.030*max(0,-cos(a))**3)) for a in(tau*i/28 for i in range(28))]
    lay=lambda x,y,r:(r*sin(x/.1305),y-.030,r*cos(x/.1305))
    m.loft([[lay(x*k,y*k,r) for x,y in ring] for k,r in((1,.1290),(1,.1335),(.90,.1350),(.05,.1355))],CR)
    return m
def spraybody():
    """Korpus der Spruehdose zum Einfaerben: Ursprung Mitte des Bodens, Achse y, Durchmesser .13. Eine einzige geschlossene
    Huelle in einer Farbe; Alpha 120 nimmt _PackTint an, _CharacterTint wirkt ohnehin auf das ganze Modell."""
    m=Mo("sprayCanBody")
    m.lathe((0,0,0),(0,1,0),[(0,.055),(.004,.0622),(.010,.0650),(.017,.0646),(.022,.0622),(.027,.0635),(.288,.0635),(.293,.0622),(.298,.0650),(.305,.0650),(.311,.0622),(.320,.0550),(.329,.0430),(.336,.0290)],(236,236,236,120),44)
    return m
def spraycap():
    """Ventilteller und Schaft, gleicher Ursprung wie der Korpus. Der Schaft reicht in den Spruehkopf hinein."""
    m=Mo("sprayCanCap")
    m.lathe((0,0,0),(0,1,0),[(.326,.026),(.330,.0305),(.336,.0305),(.340,.0250),(.341,.0110),(.366,.0110)],JOD,40)
    return m
def sprayhead():
    """Spruehkopf mit Duese, gleicher Ursprung. Beim Druecken senkt ihn C# um HEAD_DOWN. Die Duese spritzt nach +z und
    endet bei (0,.374,.060), dort setzt der Strahl in Rendering/Fernlicht.BotPaint.cs an."""
    m=Mo("sprayCanHead")
    m.lathe((0,0,0),(0,1,0),[(.355,.0210),(.359,.0230),(.383,.0215),(.390,.0170),(.393,.0090)],(38,41,50),40)
    m.lathe((0,.374,.010),(0,0,1),[(0,.0100),(.036,.0090),(.045,.0085),(.0485,.0060)],JOD,20)
    m.lathe((0,.374,.052),(0,0,1),[(0,.0036),(.008,.0030)],CR,14)  # Duesenoeffnung
    return m
# --- Farbeimer und Pinsel, im Massstab der Spruehdose (CanScale). DYE nimmt die gewaehlte Farbe an wie sprayCanBody:
# reinweiss, Alpha 120 fuer _PackTint, _CharacterTint faerbt ohnehin das ganze Modell
DYE=(255,255,255,120)
PAIL_H,PAIL_R=.260,.140  # Hoehe und Aussenradius des Eimers am oberen Rand
def paintbucket():
    """Weisser Farbeimer, offen, mit Henkel. Ursprung unten Mitte"""
    m=Mo("paintBucket");o=(0,0,0);up=(0,1,0);W=(250,250,248);WD=(206,210,214);h,R=PAIL_H,PAIL_R;r0=.112
    at=lambda y:r0+(R-.006-r0)*y/h
    m.lathe(o,up,[(.008,.002),(.008,r0-.012),(0,r0-.008),(0,r0),(.008,r0+.004),(.014,at(.014)),(.078,at(.078)),(.082,at(.082)+.004),(.090,at(.090)+.004),(.094,at(.094)),(h-.052,at(h-.052)),(h-.048,at(h-.048)+.005),(h-.038,at(h-.038)+.005),(h-.034,at(h-.034)),(h-.012,R-.006),(h-.008,R),(h,R),(h+.002,R-.005),(h-.004,R-.012),(.020,r0-.008),(.018,.002)],lambda j,i,p:WD if j<4 or j>18 else W,60)
    for s in(-1,1):  # Henkelaugen
        x=at(h-.070);m.lathe((s*(x-.004),h-.070,0),(s,0,0),[(0,.024),(.010,.024),(.016,.018),(.018,.010),(.026,.010),(.028,.002)],lambda j,i,p:WD if j<3 else CH,20)
    x=at(h-.070)+.016;P=[(x*cos(pi*i/24),h-.070+.215*sin(pi*i/24)**.85,0) for i in range(25)]
    m.tube(P,.0055,CH,10,up=(0,0,1))
    m.tube([(.050*(i/4-1),h+.146-.010*(i/4-1)**2,0) for i in range(9)],lambda t:.0135-.004*abs(2*t-1)**4,W,16,up=(0,0,1))  # Griffrolle
    return m
def paintover():
    """Ueberquellende Farbe: Spiegel, Wulst ueber den Rand und vier Laufnasen als eine Haut. Ursprung wie paintBucket"""
    m=Mo("paintOver");h,R=PAIL_H,PAIL_R;n=112;DR=[(.20,.135,.17),(1.05,.070,.15),(-1.05,.105,.16),(2.95,.090,.17)]  # Winkel ab +z, Laenge, halbe Breite
    wall=lambda y:.112+(R-.006-.112)*y/h
    def ring(i):
        a=tau*i/n;l=.030+.006*sin(a*3+.5)+.004*sin(a*7);nose=0
        for c,L,w in DR:
            q=abs((a-c+pi)%tau-pi)/w
            if q<2.2:k=1/(1+(q/.78)**6);l+=(L-.030)*k;nose=max(nose,k)
        e=lambda r,y:(r*sin(a),y,r*cos(a));y1=h+.014-l;t=.010+.008*nose;out=[e(.002,h+.010),e(.050,h+.010+.002*sin(a*2)),e(.095,h+.012+.003*sin(a*3+1)),e(.122,h+.016)]
        out+=[e(R-.004,h+.018),e(R+.006,h+.013),e(R+.011,h+.003)]
        for q in(.12,.30,.50,.70,.84):y=h+.003-(l-.018)*q;out.append(e(max(wall(y),0)+.006+.006*(1-q)+t*(.55+.45*q*nose),y))
        b=wall(y1);out+=[e(b+.004+t*.95,y1+.012),e(b+.004+t*.62,y1+.003),e(b+.002,y1),e(b-.004,y1+.010),e(R-.018,h-.030),e(.002,h-.030)]
        return out
    cols=[ring(i) for i in range(n)];m.loft([[c[k] for c in cols][::-1] for k in range(len(cols[0]))],DYE)
    return m
TUFT_AT,TUFT_STEP=.222,.060  # Borstenansatz ueber der Griffmitte und Abstand der Bueschel
def paintbrush():
    """Breiter Pinsel ohne Borsten. Ursprung Griffmitte, Stiel entlang y, breit in x, Borsten (paintTuft) bei y=TUFT_AT"""
    m=Mo("paintBrush");n=30;WOOD,WD=(208,138,66),(150,90,42)
    P=lambda v,e:math.copysign(abs(v)**e,v)
    sec=lambda y,rx,rz,e:[(rx*P(sin(tau*i/n),e),y,rz*P(cos(tau*i/n),e)) for i in range(n)]
    K=[(-.190,.006,.006,1),(-.186,.026,.024,1),(-.172,.040,.036,1),(-.145,.044,.040,1),(-.095,.047,.044,1),(-.040,.056,.054,1),(.030,.058,.056,1),(.075,.050,.046,1),(.105,.050,.036,.9),(.130,.074,.032,.7),(.148,.086,.030,.6)]
    ys=[-.190,-.186,-.178,-.172,-.1601,-.160,-.1451,-.145,-.120,-.095,-.068,-.040,-.005,.030,.054,.075,.090,.105,.118,.130,.148]
    m.loft([sec(y,*cr(K,y)) for y in ys],lambda j,i,p:RD if j<5 else (CR if j<7 else WOOD))
    for s in(-1,1):m.lathe((0,-.158,s*.030),(0,0,s),[(0,.014),(.011,.013),(.012,.002)],JOD,14)
    # Zwinge: Blech mit zwei Sicken, oben offen mit dunklem Grund
    F=[(.138,.088,.031),(.140,.092,.035),(.158,.092,.035),(.162,.096,.039),(.170,.096,.039),(.174,.092,.035),(.196,.092,.035),(.200,.096,.039),(.208,.096,.039),(.212,.092,.035),(.224,.092,.035),(.224,.088,.031),(.214,.087,.030)]
    m.loft([sec(y,a,b,.45) for y,a,b in F],lambda j,i,p:SOOT if j>11 else (GO if j in(3,4,7,8) else CH))
    for s in(-1,1):
        for x in(-.055,0,.055):m.lathe((x,.185,s*.034),(0,0,s),[(0,.007),(.004,.006),(.005,.001)],GO,12)
    return m
def painttuft():
    """Ein Borstenbueschel, Ursprung am Rand der Zwinge, waechst nach +y. C# setzt ein bis drei im Abstand TUFT_STEP in x"""
    m=Mo("paintTuft");n=40;rows=[]
    for y,rx,rz in((-.012,.027,.025),(.002,.0285,.027),(.030,.033,.032),(.060,.035,.032),(.085,.033,.026),(.102,.028,.018)):
        t=max(0,y)/.102;rows.append([(rx*(1+.07*(i%4==0)-.05*(i%4==2))*math.copysign(abs(sin(tau*i/n))**.75,sin(tau*i/n)),y+(.010*(i%4==0)-.008*(i%4==2)+.004*sin(i*2.1))*t**3,rz*(1+.07*(i%4==0)-.05*(i%4==2))*math.copysign(abs(cos(tau*i/n))**.75,cos(tau*i/n))) for i in range(n)])
    rows.append([(x*.55,.112+.004*sin(i*2.1),z*.45) for i,(x,y,z) in enumerate(rows[-1])]);rows.append([(x*.05,.116,z*.05) for x,y,z in rows[-1]])
    m.loft(rows,DYE);return m
# --- Starthebel auf der Schulter. Ursprung shLeverBase = Schultergelenk (BotShoulder), shLeverArm = Drehachse bei SH_AXIS
SH_AXIS,SH_LEN=.420,.560  # Hoehe der Drehachse ueber dem Gelenk, Achse bis Knaufmitte
def shleverbase():
    """Sockel: Manschette auf der Schulterkugel, liegende Trommel mit Schlitz und Warnstreifen, Lampe nach vorne (+z)"""
    m=Mo("shLeverBase");A=SH_AXIS;R=.170;X=.165;SL=.052;up=(0,1,0)
    m.lathe((0,0,0),up,[(.120,.225),(.128,.246),(.170,.250),(.190,.238),(.215,.205),(.290,.180)],lambda j,i,p:JOD if j<1 else (TE if j<3 else TED),48)
    m.torus((0,.176,0),up,.246,.020,GO,44,10)
    for k in range(6):a=tau*(k+.5)/6;m.ell((.226*sin(a),.205,.226*cos(a)),(.017,.013,.017),CH,12,8)
    m.rbox((0,.300,0),(X*2-.02,.17,.29),.030,TE,5)
    # Trommel: je Seite Streifenfeld neben dem dunklen Schlitz
    n=40;circ=lambda x,r:[(x,A+r*cos(tau*i/n),r*sin(tau*i/n)) for i in range(n)]
    m.loft([circ(-SL,R-.040),circ(SL,R-.040)],SOOT,(0,0))
    for s in(-1,1):
        ring=[circ(s*x,r) for x,r in((SL,R-.045),(SL,R-.004),(SL+.006,R),(X-.018,R),(X-.018,.02))];m.loft(ring if s>0 else ring[::-1],JO,(1,1))
        N=22
        for k in range(N):  # Warnstreifen, jede Farbe ein eigener Streifen, damit die Kanten scharf sind
            b=[]
            for x in(SL+.008,X-.020):
                sk=.16*(x-SL)/(X-SL);b.append([(s*x,A+(R+.004)*cos(tau*(k+q/3+sk*N/tau)/N),(R+.004)*sin(tau*(k+q/3+sk*N/tau)/N)) for q in range(4)])
            m.loft(b if s>0 else b[::-1],YEL if k%2 else SOOT,(0,0),closed=False)
        m.lathe((s*(X-.022),A,0),(s,0,0),[(0,R+.012),(.016,R+.018),(.034,R+.012),(.036,R-.020),(.030,R-.030),(.030,.075),(.052,.070),(.060,.052),(.062,.002)],lambda j,i,p:GO if j<4 else (TE if j<5 else CH),44)
        for k in range(6):a=tau*k/6;m.ell((s*(X+.010),A+.105*cos(a),.105*sin(a)),(.010,.014,.014),CR,10,7)
    # Lampe vorne
    c=(0,.300,.140);m.lathe(c,(0,0,1),[(0,.072),(.022,.072),(.034,.062),(.036,.050)],GO,32);m.ell((0,.300,.172),(.050,.050,.044),(255,92,58),22,14)
    m.ell((-.016,.318,.207),(.012,.010,.007),(255,226,196),10,6)
    return m
def shleverarm():
    """Gelber Starthebel mit rotem Knauf. Ruht nach +y, Unity dreht ihn um x"""
    m=Mo("shLeverArm");L=SH_LEN
    m.lathe((-.044,0,0),(1,0,0),[(0,.080),(.008,.092),(.080,.092),(.088,.080)],YELD,32)
    n=22;P=lambda v,e:math.copysign(abs(v)**e,v);K=[(.05,.040,.062),(.20,.038,.052),(.36,.034,.040),(L-.10,.034,.036)]
    m.loft([[(rx*P(sin(tau*i/n),.7),y,rz*P(cos(tau*i/n),.7)) for i in range(n)] for y,(rx,rz) in((y,cr(K,y)) for y in(.05,.10,.15,.20,.26,.31,.36,.41,L-.10))],YEL)
    m.lathe((0,0,0),(0,1,0),[(.190,.050),(.196,.060),(.214,.060),(.220,.050)],SOOT,26)
    m.lathe((0,L,0),(0,1,0),[(-.125,.044),(-.118,.056),(-.095,.056),(-.088,.046)],SOOT,26)
    m.lathe((0,L,0),(0,1,0),[(-.092,.040),(-.080,.062),(-.056,.088),(-.020,.104),(.018,.104),(.052,.090),(.078,.062),(.092,.030),(.096,.002)],(222,44,34),36)
    for y,r in((-.030,.103),(.004,.107),(.038,.098)):m.torus((0,L+y,0),(0,1,0),r,.0085,(150,24,22),36,8)
    return m
# --- Friseurwerkzeuge. Sie ersetzen die Hand: Ursprung Handgelenk, x nach vorne, Handflaeche nach -z, Daumen +y
BLADE=(226,234,238);WHITE=(250,250,246)
SHEAR=(.60,0,0)  # Drehpunkt der Scherenblaetter in Handkoordinaten
def plate(m,P,a,b,g,col,axis='z'):
    """Vieleck P (gegen den Uhrzeigersinn) von a bis b ausgezogen, Kanten um g gebrochen. axis z: P=(x,y), axis y: P=(x,z)"""
    n=len(P)
    def inset(g):
        r=[]
        for i in range(n):
            p,q,o=(V((*P[k%n],0)) for k in(i,i-1,i+1));d,e=(p-q).normalized(),(o-p).normalized()
            u,w=V((-d.y,d.x,0)),V((-e.y,e.x,0));k=(u+w)/max(.35,1+u.dot(w));r.append(p+k*g)
        return r
    A,B=inset(g),inset(0);put=(lambda p,h:(p.x,p.y,h)) if axis=='z' else (lambda p,h:(p.x,h,p.y))
    m.loft([[put(p,h) for p in R] for R,h in((A,a),(B,a+g),(B,b-g),(A,b))],col)
def cuff(m,x=.17):
    """Manschette wie die Handwurzel, vorne ein dunkler Flansch bis x"""
    m.torus((-.01,0,0),(1,0,0),.13,.036,JOD,32,10)
    m.lathe((.0,0,0),(1,0,0),[(0,.130),(.015,.168),(.085,.172),(.100,.160)],AR,32);m.torus((.098,0,0),(1,0,0),.158,.018,CR,34,8)
    m.lathe((.10,0,0),(1,0,0),[(0,.150),(.03,.146),(x-.115,.105),(x-.10,.085)],JO,30)
    for s in(-1,1):m.lathe((.050,0,s*.160),(0,0,s),[(0,.034),(.020,.030),(.022,.003)],RD,14)
def shearbase():
    """Manschette und Gelenkbock. Der Arm laeuft hinter den Blaettern (z>.045), damit die Griffaugen frei schwingen"""
    m=Mo("barberShearBase");cuff(m);x,y,z=SHEAR
    plate(m,[(.12,-.075),(.30,-.050),(x,-.062),(x+.045,-.045),(x+.062,0),(x+.045,.045),(x,.062),(.30,.050),(.12,.075)],.048,.092,.010,JO)
    m.lathe((x,y,.090),(0,0,1),[(0,.052),(.014,.052),(.022,.040),(.024,.003)],GO,22)
    m.lathe((x,y,-.050),(0,0,1),[(0,.003),(.002,.036),(.010,.046),(.018,.046)],GO,22);m.tube([(x,y,-.035),(x,y,.09)],.018,CH,10)
    return m
def shearblade(s,name):
    """Scherenblatt, Drehpunkt im Ursprung, Schneide auf der x-Achse. s=1 (A) oeffnet mit +z, s=-1 (B) mit -z"""
    m=Mo(name);P=[(.56,-.004),(.545,.016),(.44,.052),(.25,.080),(.06,.080),(-.04,.058),(-.11,.010),(-.205,-.055),(-.225,-.105),(-.12,-.062),(-.04,-.055),(.05,-.040),(.10,-.008)]
    P=P if s>0 else [(x,-y) for x,y in P][::-1];z=-.016*s
    plate(m,P,z-.014,z+.014,.006,BLADE)
    E=[(.54,-.003),(.44,.018),(.12,.022),(.10,-.007)];E=E if s>0 else [(x,-y) for x,y in E][::-1]
    plate(m,E,z-.0155,z+.0155,.001,CH)  # Schliff
    m.torus((-.300,-s*.150,0),(0,0,1),.088,.026,RD,34,10)
    if s<0:m.tube(smooth([(-.375,.205,0),(-.425,.235,0),(-.450,.285,0)],3),lambda t:.022*(1-.35*t),RD,10)  # Fingerhaken
    return m
def comb():
    """Kamm: Ruecken entlang x, Zinken nach -z, hinten grob, vorne fein"""
    m=Mo("barberComb");cuff(m);m.lathe((.14,0,.015),(1,0,0),[(0,.085),(.05,.070),(.13,.055)],JOD,20)
    z0,z1=-.255,.0
    plate(m,[(.22,.0),(1.10,.0),(1.12,.03),(1.10,.075),(.95,.105),(.40,.115),(.24,.090),(.20,.045)],-.038,.038,.012,TE,'y')
    for s in(-1,1):m.rbox((.66,s*.038,.058),(.62,.010,.026),.004,GO)
    def tooth(x,w,tip,h=.024):plate(m,[(x-w*.28,tip+.008),(x,tip),(x+w*.28,tip+.008),(x+w/2,z1+.01),(x-w/2,z1+.01)],-h,h,.004,TE,'y')
    tooth(.245,.044,z0,.030);tooth(1.085,.044,z0,.030)
    for k in range(7):tooth(.305+.054*k,.030,z0)
    for k in range(12):tooth(.678+.0325*k,.018,z0,.020)
    return m
def trimmer():
    """Haarschneidemaschine: Schneidkopf mit Kammaufsatz nach +x, glatte Seite nach -z"""
    m=Mo("barberTrimmer");cuff(m);P=lambda v:math.copysign(abs(v)**.62,v);n=26
    K=[(.12,.095,.085),(.17,.130,.110),(.34,.128,.112),(.52,.108,.096),(.66,.122,.090),(.735,.142,.074)]
    def body(a,b,col,g=0,k=6):
        r=[]
        for j in range(k+1):
            x=a+(b-a)*j/k;h,d=cr(K,x);r.append([(x,(h+g)*P(cos(tau*i/n)),(d+g)*P(sin(tau*i/n))) for i in range(n)])
        m.loft(r,col)
    body(.12,.36,TE);body(.36,.40,CR,.006,2);body(.40,.735,TE);body(.665,.70,GO,.006,2)
    m.rbox((.47,0,.105),(.15,.075,.035),.014,JOD);m.rbox((.50,0,.128),(.055,.060,.030),.010,RD);m.ell((.31,0,.112),(.020,.020,.012),NE,12,8)
    # Scherkopf: zwei Zahnplatten
    for x1,z,h,col,c in((.850,.022,.150,CH,9),(.835,-.004,.138,BLADE,8)):
        m.rbox((.765,0,z),(.12,h*2,.022),.006,col)
        for k in range(c):
            y=-h+2*h*(k+.5)/c;w=h/c*.62;plate(m,[(.815,y-w),(x1+.03,y-w*.35),(x1+.03,y+w*.35),(.815,y+w)],z-.010,z+.010,.002,col)
    # Kammaufsatz
    m.rbox((.735,0,-.060),(.100,.290,.050),.014,CR)
    for s in(-1,1):m.rbox((.735,s*.148,-.020),(.075,.022,.100),.009,CR)
    for k in range(7):
        y=-.129+.043*k;plate(m,[(.740,-.082),(.880,-.074),(.985,-.036),(1.010,.004),(.985,.004),(.900,-.030),(.740,-.040)],y-.0085,y+.0085,.003,CR,'y')
    return m
def razor():
    """Aufgeklapptes Rasiermesser: Klinge entlang x, Schneide nach -z, Griffschalen nach +z"""
    m=Mo("barberRazor");cuff(m);m.lathe((.14,0,.02),(1,0,0),[(0,.085),(.04,.062),(.10,.050)],JOD,20)
    m.tube([(.20,0,.035),(.30,0,.045),(.37,0,.050)],.030,CH,12,1,up=(0,1,0))
    rows=[]
    for x,zt,zb in((.345,.075,.020),(.365,.080,-.050),(.390,.082,-.095),(.430,.082,-.125),(.62,.082,-.130),(.88,.082,-.130),(.935,.076,-.118),(.965,.060,-.080),(.980,.035,-.030)):
        h=zt-zb;rows.append([(x,y,zt-h*q) for y,q in((.0,.0),(.024,.05),(.024,.16),(.010,.45),(.007,.80),(.0015,1),(-.0015,1),(-.007,.80),(-.010,.45),(-.024,.16),(-.024,.05))])
    m.loft(rows,lambda j,i,p:WHITE if i in(5,6) else (BLADE if i in(4,7) else CH))
    # Griffschalen, Niete am Drehpunkt und am Ende
    C=smooth([(.235,0,-.005),(.215,0,.10),(.225,0,.27),(.280,0,.44),(.365,0,.58)],5)
    for s in(-1,1):m.tube([p+V((0,s*.040,0)) for p in C],lambda t:.040+.014*sin(pi*t)-.010*t,RD,12,.42,up=(0,1,0))
    m.tube([p for p in C[-5:]],.028,GO,10)
    for p in(C[2],C[-3]):m.lathe((p.x,-.064,p.z),(0,1,0),[(0,.003),(.002,.018),(.126,.018),(.128,.003)],GO,14)
    return m
FOAM=(.665,.365,0)  # Muendung des Schaumspenders in Handkoordinaten, Strahl nach +x
def foam():
    """Rasierschaum: aufrechte Dose mit Barbierstreifen, Ausleger nach +x"""
    m=Mo("barberFoam");cuff(m);cx,R=.37,.155;up=(0,1,0);o=(cx,0,0)
    m.lathe((.14,-.02,0),(1,0,0),[(0,.085),(.10,.075)],JOD,18);m.torus((cx,-.02,0),up,R+.004,.026,JO,36,10)
    m.lathe(o,up,[(-.335,.130),(-.345,.145),(-.335,.162),(-.315,.162),(-.305,.150)],CH,36)
    n=6;y0,y1=-.310,.215
    for k in range(n):  # sechs Wendelstreifen, damit die Farbkanten scharf bleiben
        a=tau*k/n;m.loft([[(cx+R*sin(a+tau/n*i/4+1.5*j/8),y0+(y1-y0)*j/8,R*cos(a+tau/n*i/4+1.5*j/8)) for i in range(5)] for j in range(9)],(RD,WHITE,TE,WHITE,RD,WHITE)[k],(0,0),closed=False)
    m.lathe(o,up,[(.205,.150),(.215,.163),(.235,.163),(.250,.150),(.285,.105),(.300,.070)],CH,36)
    m.lathe(o,up,[(.295,.075),(.300,.082),(.385,.078),(.405,.066),(.410,.050)],GO,28)
    m.tube([(cx+.03,.365,0),(cx+.17,.365,0),(FOAM[0]-.045,.365,0)],lambda t:.046-.012*t,GO,14)
    m.lathe((FOAM[0]-.050,.365,0),(1,0,0),[(0,.040),(.020,.040),(.024,.028)],JOD,18)
    for x,y,z,r in((-.018,0,0,.030),(-.006,.018,.010,.020),(-.004,-.012,-.014,.020)):m.ell((FOAM[0]+x,.365+y,z),(r,r,r),WHITE,12,8)
    return m
def puff():
    m=Mo("barberPuff");m.ell((0,0,0),(.043,.040,.043),WHITE,14,10);rng=random.Random(9)
    for k in range(9):
        y=1-2*(k+.5)/9;a=2.4*k;q=sqrt(1-y*y);r=rng.uniform(.019,.026);d=.060-r;m.ell((d*q*sin(a),d*y,d*q*cos(a)),(r,r,r),WHITE if k%3 else (232,240,246),11,8)
    return m
W_,H_,C_,B_=1.25,.80,.30,.17  # halbe Breite, halbe Hoehe, Schraege, Rahmenbreite
BREAK=(-.98,.62)  # hier reisst beim Absturz die Ecke ab. Vom Betrachter aus oben rechts, sobald das Terminal steht
def octo(q,ins,z,n=4):
    """Abgerundetes Achteck, je Ecke n+4 Punkte"""
    W,H,C=W_-ins,H_-ins,C_-ins*.35;P=[(W,-H+C),(W,H-C),(W-C,H),(-W+C,H),(-W,H-C),(-W,-H+C),(-W+C,-H),(W-C,-H)];r=[]
    for i,p in enumerate(P):
        a,d=P[i-1],P[(i+1)%8];p=V((*p,0));u=(V((*a,0))-p).normalized()*.075;v=(V((*d,0))-p).normalized()*.075;e=V((*d,0))
        for k in range(n+1):t=k/n;x=p+u*(1-t)**2+v*t*t;r.append((x.x*q,x.y*q,z))
        for k in range(1,6):x=(p+v).lerp(e+(p-e).normalized()*.075,k/6);r.append((x.x*q,x.y*q,z))
    return r
def glasz(x,y):
    q=min(1,max(abs(x)/1.05,abs(y)/.60));return .042+.075*(1-q*q)+.010
def terminal(broken=False):
    m=Mo("termFrame" if broken else "botHead");w,h,c,b=W_,H_,C_,B_;rng=random.Random(71)
    if broken:m.m=RY(pi)  # steht im Spiel mit der Vorderseite nach -z
    far=lambda p:hypot(p[0]-BREAK[0],p[1]-BREAK[1])
    def soot(col):
        """Russ um die Bruchstelle"""
        if not broken:return col
        return lambda *p:(lambda c_,q:mx(SOOT,c_,min(1,max(.12,(far(q)-.20)/.55))))(col(*p) if callable(col) else col,p[-1])
    def sheet(rings,col,gone,caps=(0,0)):
        """wie loft, laesst aber Flaechen in der Bruchstelle weg"""
        n=len(rings[0]);k0=len(m.f);m.loft(rings,col,caps)
        if broken:
            base=len(m.v)-n*len(rings);inv=m.m.inverted()
            m.f[k0:]=[f for f in m.f[k0:] if len(f)>4 or not gone(sum((inv@V(m.v[i]) for i in f),V((0,0,0)))/len(f))]
    prof=[(0,-.10),(-.004,.06),(.012,.105),(.045,.130),(.085,.138),(.125,.130),(.158,.105),(.170,.06),(.176,.0)]
    cor=[abs(p[0])>w-c-.045 and abs(p[1])>h-c-.045 for p in octo(1,0,0)]
    corner=lambda p:p.x<-.60 and p.y>.10 and (p.x+.60)*-1+(p.y-.10)>.36
    sheet([octo(1,i,z) for i,z in prof],soot(lambda j,i,p:COP if cor[i] else CR),corner)
    sheet([octo(1,.166,.075),octo(1,.185,.045),octo(1,.200,.040)],soot(JOD),corner)
    # Bildroehre, gebrochen mit gezacktem Rand
    def shard(p):
        a=atan2(p.y-.62,p.x+.98);return far(p)<.52+.13*sin(a*9)+.07*sin(a*17+1)
    qs=(1,.94,.86,.76,.65,.52,.38,.22,.02)
    sheet([octo(1,.195,.042)]+[octo(q,.195,.042+.075*(1-q*q)) for q in qs],soot(lambda j,i,p:mx(GL,(34,92,76),min(1,max(0,1-(p[0]**2/1.3+p[1]**2/.5)))*(.35 if broken else .8))),shard,(0,1))
    gone=lambda x,y:broken and corner(V((x,y,0)))
    for x in(-.62,.62):
        for s in(-1,1):
            if not(broken and x<0 and s>0):m.rbox((x,s*(h-b/2),.075),(.07,b+.05,.16),.022,soot(GO),4)
    for s in(-1,1):
        for y in(-.34,.34):
            if not gone(s*w,y):m.rbox((s*(w-b/2),y,.075),(b+.05,.07,.16),.022,soot(GO),4)
        for x in(-.32,0,.32):m.ell((x,s*(h-b/2),.140),(.022,.022,.016),COPD,12,7)
        for q in(-1,1):
            if gone(s*1.075,q*.625):continue
            dead=broken and s>0 and q>0
            m.lathe((s*1.075,q*.625,.105),(0,0,1),[(0,.066),(.035,.066),(.045,.050)],GO,28);m.ell((s*1.075,q*.625,.150),(.042,.042,.022),(40,62,50) if dead else (120,255,140),18,9)
    for y,cc in((.10,(255,196,90)),(-.10,RD)):
        if gone(-w,y) :continue
        m.lathe((-w+b/2,y,.125),(0,0,1),[(0,.058),(.022,.058),(.030,.045)],GO,26);m.ell((-w+b/2,y,.150),(.040,.040,.022),(66,44,40) if broken and y>0 else cc,16,9)
    m.lathe((w-b/2,0,.125),(0,0,1),[(0,.066),(.05,.060),(.06,.045),(.062,.003)],TE,28);m.rbox((w-b/2,.02,.190),(.014,.05,.012),.004,CR)
    # Gehaeuse hinten
    S=[(.0,-.06,1.0),(.015,-.16,1),(.05,-.26,.985),(.12,-.36,.95),(.12,-.46,.84),(.12,-.55,.66),(.12,-.60,.46),(.12,-.62,.30)]
    sheet([octo(q,i,z) for i,z,q in S],soot(lambda j,i,p:TE if j<4 else TED),lambda p:corner(p) and p.z>-.30,(0,1))
    sheet([octo(1,-.016,-.10),octo(1,-.022,-.125),octo(1,-.016,-.15),octo(1,.02,-.15)],soot(GO),corner)
    m.torus((0,0,-.60),(0,0,1),.24,.034,COP,44,10)
    for k in range(5):m.rbox((-.20+.10*k,0,-.625),(.045,.28-.06*abs(k-2),.05),.018,JOD)
    for s in(-1,1):
        m.lathe((s*(w-.04),0,-.20),(s,0,0),[(0,.21),(.07,.21),(.09,.185)]+([(.13,.17),(.16,.13),(.165,.003)] if broken or s<0 else [(.05,.180),(.05,.003)]),soot(lambda j,i,p:JO if j<2 else RD),32);m.torus((s*(w+.045),0,-.20),(1,0,0),.20,.024,soot(GO),40,10)
        m.lathe((s*.66,-h+.03,-.12),(0,-1,0),[(0,.16),(.06,.16),(.09,.12),(.13,.11),(.19,.145),(.20,.13),(.15,.08)],lambda j,i,p:COP if j<3 else GO,30)
        m.ell((s*.66,-h-.135,-.12),(.085,.03,.085),SOOT if broken and s<0 else (120,240,255),18,8)
    x=-.86
    if not broken:
        m.lathe((x,h-.02,-.14),(0,1,0),[(0,.062),(.05,.055),(.08,.034),(.14,.026)],GO,24);m.tube([(x,h+.08,-.14),(x-.04,h+.44,-.16)],.014,CH,8);m.ell((x-.043,h+.47,-.16),(.055,.055,.055),RD,22,14)
        for k in range(2):m.torus((x-.012-.013*k,h+.20+.10*k,-.147),(-.1,1,-.05),.055-.012*k,.009,GO,24,8)
    x=.80;top=V((x+.043,h+.335,-.15));m.lathe((x,h-.02,-.14),(0,1,0),[(0,.062),(.05,.055),(.08,.034),(.10,.03)],GO,24)
    if broken:
        # Antenne beim Aufprall geknickt
        top=V((x+.24,h+.20,-.13));m.tube(smooth([(x,h+.06,-.14),(x+.01,h+.17,-.15),(x+.06,h+.22,-.15),(x+.15,h+.21,-.14)],4),.014,CH,8)
    else:m.tube([(x,h+.06,-.14),(x+.03,h+.24,-.15)],.014,CH,8)
    m.torus(top,(0,0,1),.095,.019,GO,36,10);m.torus(top,(1,0,0),.095,.012,COP,36,8)
    if not broken:return m
    # Innenleben: Platine, Roehren, verbogene Streben, gezacktes Blech
    m.rbox((-.80,.36,-.10),(.62,.56,.03),.012,(34,84,62),3)
    for x,y,r,cc in((-.62,.42,.040,(255,190,90)),(-.76,.52,.032,(150,190,180)),(-.90,.26,.042,(150,190,180))):
        m.lathe((x,y,-.09),(0,0,1),[(0,r*1.2),(.03,r*1.2),(.032,r),(.11,r),(.14,r*.6),(.15,.003)],lambda j,i,p,c_=cc:GO if j<2 else c_,16)
    for x,y in((-.66,.26),(-.80,.24),(-.98,.44),(-.72,.36),(-1.0,.30)):m.rbox((x,y,-.07),(.08,.04,.04),.010,COP,3)
    for k,cc in enumerate((RD,GO,(80,150,220))):m.tube(smooth([(-.60-.05*k,.30,-.08),(-.80,.40+.05*k,.06+.03*k),(-1.02,.50+.04*k,.05),(-1.10-.04*k,.40-.05*k,.14)],5),.013,cc,7)
    m.tube(smooth([(-.56,.71,.0),(-.80,.75,.02),(-.95,.68,.09),(-1.0,.55,.15)],5),lambda t:.030*(1-.6*t),COPD,8)
    m.tube(smooth([(-1.17,.06,.0),(-1.20,.26,.02),(-1.12,.38,-.04)],5),lambda t:.028*(1-.6*t),JO,8)
    for (x0,y0),(dx,dy) in(((-.58,.715),(-1,0)),((-1.165,.10),(0,1))):
        for z in(.10,-.02):
            for k in range(5):
                o=(k-2)*.034;l=rng.uniform(.07,.19);a=V((x0+(o if dy else 0),y0+(o if dx else 0),z));u=V((.019 if dy else 0,.019 if dx else 0,0));t=a+V((dx*l,dy*l,rng.uniform(-.03,.05)));q=len(m.v)
                for p in(a-u,a+u,t):m.v.append(tuple(m.m@V(p)));m.c.append(mx(SOOT,JO,rng.uniform(.2,.8)))
                m.f.append((q,q+1,q+2))
    # Risse im Glas
    for ang,l in((-.16,1.15),(-.48,.80),(-.80,1.30),(-1.12,.75),(-1.38,.85)):
        x,y=-.98+.50*cos(ang),.62+.50*sin(ang);P=[(x,y)]
        for k in range(6):
            ang+=rng.uniform(-.28,.28);x+=cos(ang)*l/6;y+=sin(ang)*l/6
            if abs(x)>1.02 or y<-.58:break
            P.append((x,y))
            if k in(1,3):
                q=ang+(.8 if (k+len(P))%4 else -.8);m.tube([(x,y,glasz(x,y)-.004),(x+.13*cos(q),y+.13*sin(q),glasz(x+.13*cos(q),y+.13*sin(q))-.004)],lambda t:.005*(1-.8*t),(120,176,158),5)
        if len(P)>1:m.tube([(a,d,glasz(a,d)-.004) for a,d in P],lambda t:.008*(1-.85*t),(120,176,158),5)
    return m
EYE=(.36,.10,.106)  # Lage eines Auges auf der Bildroehre, steht auch in Fernlicht.CapsuleBot.cs
def eye():
    m=Mo("botEye");P=lambda v:math.copysign(abs(v)**.62,v)
    m.loft([[(.135*q*P(sin(tau*i/32)),.185*q*P(cos(tau*i/32)),z) for i in range(32)] for q,z in((1,-.014),(1,.012),(.94,.018),(.02,.020))],NE)
    for dx,dy,r in((.045,.085,.045),(-.045,-.075,.022)):m.loft([[(dx+r*q*sin(tau*i/16),dy+r*q*cos(tau*i/16),z) for i in range(16)] for q,z in((1,.016),(1,.026),(.02,.026))],(236,255,236))
    return m
def smile():
    m=Mo("botSmile");Q_=smooth([(-.17,-.20,0),(-.09,-.265,0),(0,-.285,0),(.09,-.265,0),(.17,-.20,0)],5)
    m.tube([(p.x,p.y,glasz(p.x,p.y)) for p in Q_],.024,NE,10,.5,up=(0,0,1))
    for e in(Q_[0],Q_[-1]):m.ell((e.x,e.y,glasz(e.x,e.y)),(.024,.024,.012),NE,12,8)
    for s in(-1,1):
        for k in range(3):x=s*(.60+.055*k);m.tube([(x-.02,-.155,glasz(x,-.1)),(x+.015,-.085,glasz(x,-.1))],.011,(255,150,130),8,.6,up=(0,0,1))
    return m
def torn_upper():
    """Oberarm nach dem Absturz: an der Schulter abgerissen, Kabel haengen heraus. Ellbogen im Ursprung"""
    m=Mo("armUpper");K=[(-1.12,.325),(-.98,.345),(-.80,.325),(-.60,.295),(-.36,.255),(-.20,.215)];rng=random.Random(4);n=24
    jag=[-1.02+(.13 if i%2 else -.10)*rng.uniform(.5,1.1) for i in range(n)];rows=[]
    for j in range(8):
        t=j/7;r=[]
        for i in range(n):x=jag[i]+(-.82-jag[i])*t;q=cr(K,x)[0];r.append((x,q*cos(tau*i/n),q*sin(tau*i/n)))
        rows.append(r)
    m.loft(rows,lambda j,i,p:mx(SOOT,AR,min(1,.15+j*.22)),(0,0));m.loft([[(x,y*.86,z*.86) for x,y,z in rows[0]],[(-.86,.26*cos(tau*i/n),.26*sin(tau*i/n)) for i in range(n)],[(-.86,.003*cos(tau*i/n),.003*sin(tau*i/n)) for i in range(n)]],SOOT,(0,0))
    m.loft([[(x,y*q,z*q) for x,y,z in rows[0]] for q in(1,.86)],JOD,(0,0))
    lim(m,K,-.82,-.62,TE,6,puff=.012);lim(m,K,-.62,-.24,AR,8,puff=.012)
    for x in(-.82,-.62):m.torus((x,0,0),(1,0,0),cr(K,x)[0],.024,CR,40,10)
    for k in range(3):m.torus((-.19+.055*k,0,0),(1,0,0),.185,.036,JOD,32,10)
    m.ell((0,0,0),(.205,.205,.205),JO,28,16)
    for s in(-1,1):m.lathe((0,0,s*.15),(0,0,s),[(0,.13),(.055,.13),(.07,.10),(.06,.05),(.075,.003)],GO,28)
    for k,c_ in enumerate((RD,(80,150,220),(90,190,90),GO,RD)):
        a=tau*k/5;y,z=.13*cos(a),.13*sin(a);l=rng.uniform(.25,.42);P=smooth([(-.88,y,z),(-1.08,y*1.2,z*1.2),(-1.10-l*.6,y*1.4-.05,z*1.5),(-1.12-l,y*1.3-.16,z*1.8)],4)
        m.tube(P,.019,c_,7);m.tube([P[-1],P[-1]+V((-.05,-.02,.01))],lambda t:.010*(1-.7*t),COP,6)
    return m
# --- Abbruchknopf "Cancel expedition" im Figureneditor. Ursprung beider Teile: Mitte der Fassung in Hoehe ihrer Front (z=0)
CANCEL=(1.32,.50)          # halbe Aussenmasse der Fassung
CANCEL_CAP=(1.07,.345)     # halbe Aussenmasse der Taste
CANCEL_FLAT=(.995,.278)    # halbe Masse der ruhigen Flaeche fuer die Schrift
CANCEL_PUSH=.07            # so weit laesst sich die Taste entlang -z eindruecken
def rrect(w,h,r,z,n=7):
    """Rechteck mit runden Ecken, gegen den Uhrzeigersinn von vorne gesehen, je Ecke n+1 Punkte"""
    return [(sx*(w-r)+r*cos(a0+pi/2*k/n),sy*(h-r)+r*sin(a0+pi/2*k/n),z) for sx,sy,a0 in((1,1,0),(-1,1,pi/2),(-1,-1,pi),(1,-1,3*pi/2)) for k in range(n+1)]
def cancelbase():
    """Fassung: tuerkises Gehaeuse mit Goldwulst, cremefarbener Rahmen, Kupferlippe, dunkler Schacht bis z=-.225"""
    m=Mo("cancelBase");W,H=CANCEL;w,h=CANCEL_CAP;R=.17
    f=lambda d,z:rrect(W-d,H-d,R-d*.6,z)
    m.loft([f(.050,-.245),f(.022,-.220),f(.016,-.100)],lambda j,i,p:TED if j==0 else TE)
    m.loft([f(.016,-.104),f(.004,-.096),f(0,-.080),f(.004,-.064),f(.016,-.056)],GO,(0,0))
    m.loft([f(.014,-.060),f(.016,-.034),f(.028,-.012),f(.046,0),rrect(w+.044,h+.044,.128,0)],lambda j,i,p:mx(CR,ARDD,.18) if j==0 else CR,(0,0))
    g=lambda d,z:rrect(w+d,h+d,.095+d*.8,z)
    m.loft([g(.050,-.004),g(.047,.014),g(.036,.022),g(.025,.016),g(.020,.0),g(.020,-.030)],lambda j,i,p:COPD if j in(0,5) else COP,(0,0))
    m.loft([g(.020,-.026),g(.018,-.225)],lambda j,i,p:JOD if j==0 else SOOT,(0,1))
    # Warnstreifen an beiden Enden: dunkles Schild, darauf schraege gelbe Balken
    x0,x1,y1,b=1.140,1.262,.262,.052
    for s in(-1,1):
        m.rbox((s*(x0+x1)/2,0,.001),(x1-x0,y1*2,.014),.005,SOOT,4)
        u0,u1=x0+.010,x1-.010;l=y1-.012;N=5;step=2*l/N;sl=.60*(u1-u0)
        for k in range(N):
            c=-l+step*(k+.5);P=[(u0,c-b/2-sl/2),(u1,c-b/2+sl/2),(u1,c+b/2+sl/2),(u0,c+b/2-sl/2)]
            P=[(x,max(-l,min(l,y))) for x,y in P]
            if s<0:P=[(-x,y) for x,y in P][::-1]
            plate(m,P,.004,.014,.004,(246,186,62))
    # vier Eckschrauben mit Schlitz, kleine Nieten auf den langen Seiten
    for sx in(-1,1):
        for sy in(-1,1):
            c=V((sx*1.196,sy*.376,0));m.lathe(c,(0,0,1),[(-.004,.054),(.004,.054),(.007,.047)],ARDD,40)
            m.lathe(c,(0,0,1),[(.002,.042),(.014,.042),(.022,.034),(.025,.018),(.0255,.002)],CH,40)
            m.rbox(c+V((0,0,.0235)),(.060,.012,.008),.003,SOOT,3,RZ(.6*sx*sy+.3*sx))
        for x in(.36,.80):
            for sy in(-1,1):m.lathe((sx*x,sy*.424,0),(0,0,1),[(-.004,.018),(.005,.017),(.010,.010),(.011,.001)],GO,24)
    return m
def cancelcap():
    """Dunkelrote Taste: runde Schulter, vorne eine fast ebene Flaeche (Woelbung 5 mm) fuer die Schrift"""
    m=Mo("cancelCap");w,h=CANCEL_CAP;fw,fh=CANCEL_FLAT;z0,z1=.026,.088;rows=[(rrect(w,h,.095,-.135),0),(rrect(w,h,.095,z0),0)]
    for k in range(1,7):
        a=pi/2*k/6;d=1-cos(a);rows.append((rrect(w-(w-fw)*d,h-(h-fh)*d,.095-.030*d,z0+(z1-z0)*sin(a)),k))
    for q,z in((.72,.0910),(.40,.0925),(.01,.0930)):rows.append((rrect(fw*q,fh*q,.065*q,z),6))
    SIDE,EDGE,FACE=(92,20,20),(176,44,36),(138,28,26)
    # Die Schulter ist zur Kante hin heller, die Schriftflaeche einfarbig
    m.loft([r for r,_ in rows],lambda j,i,p:mx(SIDE,EDGE,rows[j][1]/3) if rows[j][1]<=3 else mx(EDGE,FACE,(rows[j][1]-3)/3))
    return m
# --- Starthebel im Figureneditor. leverBase: Mitte der Konsole in Hoehe ihrer Front (z=0). leverArm: Ursprung = Drehachse,
# die Arme zeigen nach +y. Unity dreht ihn um x von oben nach unten (Rendering/Fernlicht.LeverModel.cs)
LEVER=(.92,.56)      # halbe Aussenmasse der Konsole
LEVER_AT=(0,0,-.10)  # Drehachse
YEL,YELD,YELH=(250,196,34),(206,132,20),(255,226,96)
def rocketmark(m,c,h,tilt=0.0):
    """Kleine Rakete als Relief, Hoehe h, zeigt nach oben"""
    c=V(c);R=Matrix.Rotation(tilt,3,'Z');P=lambda x,y,z:tuple(c+R@V((x*h,y*h,z*h)))
    prof=[(-.34,.11),(-.30,.145),(-.10,.175),(.10,.165),(.28,.115),(.42,.045),(.47,.004)]
    m.loft([[P(r*sin(tau*i/18),y,.02+.55*r*cos(tau*i/18)) for i in range(18)] for y,r in prof],lambda j,i,p:RD if j>3 else CR)
    m.lathe(P(0,.10,.105),(0,0,1),[(-.01,.075*h),(.010,.070*h),(.016,.050*h),(.018,.002)],TE,18)
    for s in(-1,1):m.loft([[P(s*x,y,z) for x,y in((.13,-.06),(.30,-.30),(.30,-.42),(.12,-.30))] for z in(-.01,.05)],RD)
    m.loft([[P(r*sin(tau*i/12),y,.02+.4*r*cos(tau*i/12)) for i in range(12)] for y,r in((-.36,.085),(-.46,.10),(-.62,.004))],lambda j,i,p:(255,226,96) if j<1 else (255,150,40))
def leverbase():
    """Konsole: tuerkises Gehaeuse, Goldwulst, cremefarbene Platte, zwei Schlitze fuer die Hebelarme, Rakete dazwischen"""
    m=Mo("leverBase");W,H=LEVER;R=.17
    f=lambda d,z:rrect(W-d,H-d,R-d*.6,z)
    m.loft([f(.050,-.30),f(.022,-.27),f(.016,-.10)],lambda j,i,p:TED if j==0 else TE)
    m.loft([f(.016,-.104),f(.004,-.096),f(0,-.080),f(.004,-.064),f(.016,-.056)],GO,(0,0))
    m.loft([f(.014,-.060),f(.016,-.034),f(.028,-.012),f(.046,0),f(.10,.002)],lambda j,i,p:mx(CR,ARDD,.18) if j==0 else CR,(0,0))
    m.loft([f(.10,.002),f(.112,-.012),f(.13,-.018)],lambda j,i,p:COPD if j==0 else JOD,(0,1))
    for s in(-1,1):  # Schlitze mit Kupferlippe, darueber und darunter Warnstreifen
        c=s*.47;h=.40;w=.070
        ring=lambda d,z:[(x+c,y,zz) for x,y,zz in rrect(w+d,h+d,w+d-.002,z)]
        m.loft([ring(.040,-.018),ring(.036,.004),ring(.020,.012),ring(.004,.004),ring(0,-.02)],lambda j,i,p:COPD if j in(0,4) else COP,(0,0))
        m.loft([ring(.001,-.016),ring(0,-.018)],SOOT,(0,1))
        for k in range(6):
            y=-.36+.144*k;x0,x1=s*.60,s*.70;x0,x1=min(x0,x1),max(x0,x1)
            plate(m,[(x0,y-.045),(x1,y-.005),(x1,y+.045),(x0,y+.005)],-.018,-.006,.004,YEL if k%2==0 else SOOT)
    # Mittelfeld mit Rakete: tuerkise Scheibe im Messingring
    m.torus((0,.02,-.012),(0,0,1),.265,.026,GO,44,10,.7)
    m.lathe((0,.02,-.018),(0,0,1),[(0,.262),(.006,.250),(.008,.12),(.008,.001)],lambda j,i,p:TED if j<1 else TE,40)
    rocketmark(m,(0,.045,0),.36,-.42)
    for sx in(-1,1):
        for sy in(-1,1):
            c=V((sx*(W-.088),sy*(H-.088),.002));m.lathe(c,(0,0,1),[(-.004,.046),(.010,.044),(.018,.034),(.021,.002)],CH,28)
            m.rbox(c+V((0,0,.020)),(.052,.011,.008),.003,SOOT,3,RZ(.6*sx*sy+.3*sx))
    return m
def leverarm():
    """Gelber Hebel: zwei Arme, dicker Querriegel mit schwarzen Griffringen und runden Enden"""
    m=Mo("leverArm");L=.44
    for s in(-1,1):
        x=s*.47
        m.tube(smooth([(x,-.02,0),(x,.18,.012),(x,L-.05,0)],4),lambda t:.052-.008*t,lambda j,i,p:YELD if j<2 else YEL,18,.8)
        m.lathe((x-.055*s,0,0),(s,0,0),[(0,.085),(.03,.092),(.08,.092),(.11,.080),(.112,.002)],CH,26)
        m.torus((x,L-.10,.004),(0,1,0),.054,.016,SOOT,26,8)
    K=[(-.70,.004),(-.695,.050),(-.67,.084),(-.62,.100),(-.565,.092),(-.55,.078),(-.40,.080),(-.385,.098),(-.30,.104),(0,.106),(.30,.104),(.385,.098),(.40,.080),(.55,.078),(.565,.092),(.62,.100),(.67,.084),(.695,.050),(.70,.004)]
    m.lathe((0,L,0),(1,0,0),K,lambda j,i,p:SOOT if j in(5,12) else (YELH if j in(8,9,10) and p[1]>L+.05 else YEL),34)
    for k in range(5):m.torus(((k-2)*.10,L,0),(1,0,0),.104,.011,YELD,30,7)
    return m
# --- Kleine Symbole fuer die Knoepfe des Figureneditors, alle in einem Quadrat von 1 m um den Ursprung, Vorderseite +z
def iconportrait():
    """Brustbild im Messingrahmen"""
    m=Mo("iconPortrait");f=lambda d,z:rrect(.40-d,.44-d,.10-d*.5,z)
    m.loft([f(0,-.05),f(0,.03),f(.018,.055),f(.055,.055),f(.075,.03),f(.075,-.03)],lambda j,i,p:GO if j<4 else ARD,(0,0))
    m.loft([f(.07,-.03),f(.075,-.03)],TE,(1,1))
    m.ell((0,.085,.02),(.135,.155,.13),(244,206,170),26,16)
    m.loft([[(x*sin(tau*i/26),y,.0+z*cos(tau*i/26)) for i in range(26)] for y,x,z in((-.355,.29,.13),(-.27,.285,.14),(-.17,.20,.12),(-.11,.085,.075),(-.02,.075,.07))],lambda j,i,p:COP if j<3 else (232,190,150))
    m.ell((0,.165,-.005),(.150,.115,.135),(120,72,48),24,12)
    return m
def iconbody():
    """Ganze Figur auf einer Plattform"""
    m=Mo("iconBody")
    m.ell((0,.335,0),(.095,.105,.09),(244,206,170),24,14);m.ell((0,.375,-.012),(.105,.080,.096),(120,72,48),22,10)
    m.rbox((0,.085,0),(.25,.30,.15),.070,COP);m.rbox((0,-.055,.004),(.24,.050,.155),.020,SOOT);m.rbox((0,-.055,.080),(.055,.045,.014),.006,GO)
    for s in(-1,1):
        m.tube(smooth([(s*.125,.185,0),(s*.200,.06,.01),(s*.205,-.075,.03)],3),lambda t:.048-.008*t,COP,14);m.ell((s*.206,-.105,.035),(.045,.050,.045),(244,206,170),16,10)
        m.tube([(s*.068,-.07,0),(s*.078,-.33,0)],lambda t:.062-.010*t,LIP,14);m.rbox((s*.082,-.375,.025),(.105,.075,.165),.034,(150,48,110))
    m.lathe((0,-.47,0),(0,1,0),[(0,.30),(.015,.33),(.040,.33),(.055,.30),(.057,.001)],lambda j,i,p:GO if j<3 else TE,36)
    return m
def icondice():
    """Zufall: ein Wuerfel, schraeg von oben"""
    m=Mo("iconDice");M=Matrix.Rotation(.50,3,'X')@Matrix.Rotation(.62,3,'Y');h=.29
    m.ell((0,0,0),(h,h,h),CR,64,40,.22,M)
    def pip(n,u,v,a,b):
        n,u,v=V(n),V(u),V(v);m.lathe(M@(n*(h-.004)+u*a+v*b),M@n,[(0,.052),(.007,.048),(.011,.030),(.012,.001)],RD if n.y>.5 else TED,18)
    q=.145
    for a,b in((0,0),):pip((0,1,0),(1,0,0),(0,0,1),a,b)
    for a,b in((-q,-q),(0,0),(q,q)):pip((0,0,1),(1,0,0),(0,1,0),a,b)
    for a,b in((-q,-q),(q,q),(-q,q),(q,-q),(0,0)):pip((-1,0,0),(0,0,1),(0,1,0),a,b)
    for a,b in((-q,-q),(q,q)):pip((1,0,0),(0,0,1),(0,1,0),a,b)
    return m
def iconsnow():
    """Winteransicht: Schneestern"""
    m=Mo("iconSnow");W1,W2=(236,248,255),(136,204,236)
    for k in range(6):
        a=tau*k/6;d=V((sin(a),cos(a),0));e=V((cos(a),-sin(a),0))
        m.tube([d*.05,d*.42],.034,lambda j,i,p:W1,12);m.ell(d*.425,(.046,.046,.046),W2,14,9)
        for t,l in((.20,.10),(.31,.085)):
            for s in(-1,1):m.tube([d*t,d*(t+l*.62)+e*(s*l)],.024,W2,9)
    m.lathe((0,0,-.03),(0,0,1),[(0,.075),(.05,.085),(.075,.060),(.082,.001)],W1,6*4)
    return m
def iconnone():
    """Ohne: durchgestrichener Kreis"""
    m=Mo("iconNone");m.torus((0,0,0),(0,0,1),.325,.055,CR,48,12);m.tube([(-.225,.225,.01),(.225,-.225,.01)],.050,RD,14);return m
def iconexit():
    """Abbrechen: Tuer mit Pfeil hinaus"""
    m=Mo("iconExit");W1=(255,240,212)
    m.tube([(.02,.40,0),(-.38,.40,0),(-.38,-.40,0),(.02,-.40,0)],.050,W1,12)
    m.tube([(-.16,0,.02),(.24,0,.02)],.055,W1,12)
    m.loft([[(x,y,z) for x,y in((.18,.20),(.46,0),(.18,-.20))] for z in(-.03,.07)],W1)
    return m
def iconask():
    """Wirklich? Fragezeichen"""
    m=Mo("iconAsk");W1=(255,240,212)
    m.tube(smooth([(-.17,.20,0),(-.13,.34,0),(.02,.40,0),(.17,.32,0),(.17,.17,0),(.05,.04,0),(.0,-.06,0),(0,-.15,0)],4),.062,W1,14);m.ell((0,-.34,0),(.080,.080,.075),W1,18,12)
    return m
# --- Figureneditor als Touchscreen: Terminalkopf im Hochformat am ausgefahrenen Hydraulikhals. Ursprung botPanel =
# Bildschirmmitte, Vorderseite +z. Die Bildflaeche ist eben und liegt genau bei z=0, davor steht nur der Rahmen
PANEL=(.49,.70)       # halbe Masse der Bildflaeche, muss zum Editorfeld in Unity passen
PANEL_RIM=.08         # Breite des Rahmens
def botpanel():
    """Terminalkopf im Hochformat: ebenes Gruenglas, cremefarbener Rahmen, Kupferecken, tuerkises Gehaeuse"""
    m=Mo("botPanel");w,h=PANEL;B=PANEL_RIM;W,H=w+B,h+B;R=.085
    f=lambda d,z:rrect(W-d,H-d,max(.0002,R-d),z,6)
    m.add([(-w,-h,0),(w,-h,0),(w,h,0),(-w,h,0)],[(0,1,2,3)],GL)
    m.loft([f(B,-.012),f(B,.012),f(B-.006,.020),f(B-.016,.020)],JOD,(0,0))
    m.loft([f(B-.016,.020),f(B-.022,.032),f(B-.034,.039),f(.030,.039),f(.012,.030),f(.002,.010),f(0,-.015),f(0,-.060)],CR,(0,0))
    m.loft([f(0,-.060),f(-.008,-.066),f(-.008,-.084),f(0,-.090)],GO,(0,0))
    m.loft([f(0,-.090),f(.006,-.140),f(.022,-.172)],TE,(0,0));m.loft([f(.022,-.172),f(.060,-.194),f(.120,-.200)],TED,(0,1))
    # Kupferecken: Schalen von 5 mm auf dem Rahmen, seitlich bis kurz hinter die Kante
    L=.17
    for sx,sy in((1,1),(-1,1),(-1,-1),(1,-1)):
        def path(d,z):
            r=max(.002,R-d);x,y=W-d-r,H-d-r
            return [(W-d,H-L,z)]+[(x+r*cos(pi/2*k/6),y+r*sin(pi/2*k/6),z) for k in range(7)]+[(W-L,H-d,z)]
        sec=[path(d,z) for d,z in((B-.014,.022),(B-.018,.034),(B-.032,.045),(.030,.045),(.008,.034),(-.005,.010),(-.005,-.050),(.004,-.050),(.030,.020))]
        rows=[[(sx*s[k][0],sy*s[k][1],s[k][2]) for s in sec] for k in range(9)]
        m.loft(rows if sx*sy>0 else [r[::-1] for r in rows],COP)
        m.lathe((sx*(W-.043),sy*(H-.043),.043),(0,0,1),[(0,.017),(.004,.016),(.006,.010),(.0065,.001)],GO,20)
    # Schrauben und Klammern auf der Vorderseite, die Seitenkanten bleiben glatt
    for s in(-1,1):
        for y in(-.40,0,.40):m.lathe((s*(W-.040),y,.038),(0,0,1),[(0,.013),(.004,.012),(.007,.007),(.0075,.001)],COPD,16)
        for x in(-.24,.24):m.rbox((x,s*(H-.034),.004),(.045,.086,.086),.010,GO,4)
    for x,c in((-.045,(120,255,140)),(.045,(255,196,90))):
        m.lathe((x,-H+.040,.038),(0,0,1),[(0,.018),(.004,.018),(.006,.013)],GO,20);m.ell((x,-H+.040,.043),(.011,.011,.006),c,14,8)
    # Antennen wie am Kopf
    x=-.36;m.lathe((x,H-.012,-.10),(0,1,0),[(0,.044),(.035,.038),(.055,.024),(.095,.018)],GO,24)
    m.tube([(x,H+.06,-.10),(x-.025,H+.25,-.11)],.010,CH,8);m.ell((x-.027,H+.272,-.111),(.036,.036,.036),RD,20,12)
    for k in range(2):m.torus((x-.009-.008*k,H+.130+.060*k,-.104),(-.1,1,-.05),.036-.008*k,.006,GO,24,8)
    x=.36;m.lathe((x,H-.012,-.10),(0,1,0),[(0,.044),(.035,.038),(.055,.024),(.070,.020)],GO,24);m.tube([(x,H+.04,-.10),(x+.018,H+.15,-.105)],.010,CH,8)
    c=(x+.026,H+.205,-.107);m.torus(c,(0,0,1),.060,.012,GO,32,10);m.torus(c,(1,0,0),.060,.008,COP,32,8)
    # Rueckseite: Flansch fuer den Hals, Kuehlrippen
    m.lathe((0,0,-.196),(0,0,-1),[(0,.190),(.018,.190),(.026,.170),(.030,.140),(.050,.135),(.054,.110)],JO,40);m.torus((0,0,-.214),(0,0,1),.186,.014,COP,40,8)
    for s in(-1,1):
        for k in range(4):m.rbox((0,s*(.32+.065*k),-.200),(.42,.028,.022),.009,JOD,3)
    return m
def necksleeve():
    """Hydraulikhuelse von x=0 bis 1, wird in Unity laengs gestreckt: nur flache Baender"""
    m=Mo("botNeckSleeve");X=(1,0,0);o=(0,0,0)
    m.lathe(o,X,[(0,.070),(0,.104),(.045,.104)],GO,40);m.lathe(o,X,[(.045,.104),(.045,.098),(.930,.098),(.930,.106)],TE,40)
    m.lathe(o,X,[(.930,.106),(.985,.106),(1,.098),(1,.066)],GO,40);m.lathe(o,X,[(.99,.090),(1.0,.066),(.985,.055)],SOOT,32);return m
def neckpiston():
    m=Mo("botNeckPiston");m.lathe((0,0,0),(1,0,0),[(0,.004),(0,.060),(1,.060),(1,.004)],(206,216,224),36);return m
def neckjoint():
    """Kugelgelenk mit Messingband und zwei Deckeln in +-z"""
    m=Mo("botNeckJoint");m.ell((0,0,0),(.128,.128,.128),JO,40,24);m.torus((0,0,0),(0,1,0),.124,.014,GO,44,10)
    for s in(-1,1):m.lathe((0,0,s*.106),(0,0,s),[(0,.062),(.020,.062),(.028,.050),(.024,.040),(.030,.022),(.031,.002)],lambda j,i,p:COP if j<3 else CR,28)
    return m
SOCKET_BUTTON=(.25,.245,0)  # Ursprung von botButton auf der Halsbuchse, Schlagflaeche nach +x
SOCKET_JOINT=.56            # Hoehe der Gelenkmitte ueber der Halsoberkante, damit der Hals ueber dem Knopf vorbeigeht
def necksocket():
    """Kragen auf der Halsoberkante, seitlich Fassung fuer den Schlagknopf, in der Mitte die Saeule mit Pfanne"""
    m=Mo("botNeckSocket");up=(0,1,0);o=(0,0,0)
    m.lathe(o,up,[(-.03,.250),(.055,.250),(.075,.240)],CR,48);m.lathe(o,up,[(.075,.240),(.090,.215),(.098,.130)],JO,48);m.torus((0,.052,0),up,.250,.016,GO,48,10)
    for k in range(8):a=tau*(k+.5)/8;m.ell((.178*sin(a),.094,.178*cos(a)),(.013,.010,.013),CH,12,7)
    m.lathe(o,up,[(.08,.112),(.13,.096),(.40,.088),(.43,.100),(.47,.124),(.500,.126),(.500,.108),(.455,.04)],lambda j,i,p:JO if j<3 else JOD,36)
    for y in(.18,.25,.32):m.torus((0,y,0),up,.092,.013,JOD,34,8)
    m.torus((0,.492,0),up,.120,.013,GO,36,8)
    # Fassung des Knopfs: liegender Topf auf einem Fuss
    x,y,z=SOCKET_BUTTON
    m.lathe((x-.17,y,z),(1,0,0),[(0,.110),(.02,.150),(.06,.186),(.13,.190)],TE,40);m.lathe((x-.04,y,z),(1,0,0),[(0,.190),(.004,.198),(.040,.198),(.048,.188),(.040,.174),(.0,.174)],GO,40)
    m.lathe((x-.045,y,z),(1,0,0),[(.0,.176),(.012,.002)],SOOT,32);m.rbox((x-.085,.085,z),(.12,.09,.24),.025,TED,4)
    return m
def tabx():
    """Klappe mit X-Taste. Scharnier entlang y im Ursprung, zeigt nach +x. Um z gedreht (180 Grad) passt sie an die Kante -x"""
    m=Mo("botTabX");h=.085;x=.093
    m.tube([(0,-h,0),(0,h,0)],.013,JOD,14)
    for y in(-.056,0,.056):m.lathe((0,y-.017,0),(0,1,0),[(0,.013),(.003,.0165),(.031,.0165),(.034,.013)],GO,16)
    m.rbox((.088,0,-.002),(.164,h*2,.022),.010,COP,5)
    m.lathe((x,0,.007),(0,0,1),[(0,.074),(.007,.074),(.010,.070)],GO,40);m.lathe((x,0,.010),(0,0,1),[(0,.066),(.012,.066),(.018,.061),(.020,.050),(.020,.001)],CR,40)
    for s in(-1,1):m.rbox((x,0,.032),(.098,.024,.018),.006,RD,4,RZ(s*pi/4))
    return m
# --- Starthebel auf der oberen Brust, Seite +x. Der Sockel ist hinten an die Schulterkuppel angepasst, deshalb gilt seine
# Form nur fuer diesen Platz: Lage und Drehung wie Euler(-CHEST_PITCH, CHEST_YAW, 0) in Unity
CHEST_A,CHEST_Y,CHEST_PITCH=.50,2.35,38
CHEST_SEAT=ba(CHEST_A,CHEST_Y,hr(CHEST_Y))
CHEST_YAW=math.degrees(atan2(sin(CHEST_A),cos(CHEST_A)/DEEP))
CHEST_M=T(*CHEST_SEAT)@RY(math.radians(CHEST_YAW))@RX(-math.radians(CHEST_PITCH))
CHEST_AXIS=(0,0,.120)  # Drehachse von chestLeverArm in Sockelkoordinaten
CHEST_ARM=.225         # Abstand der beiden Arme von der Mitte
def chestz(x,y):
    """Hoehe der Rumpfhaut in Sockelkoordinaten"""
    z=.20
    while z>-.35:
        p=CHEST_M@V((x,y,z))
        if hypot(p.x,p.z/DEEP)<hr(p.y):return z
        z-=.002
    return z
def chestleverbase():
    """Breiter flacher Sockel: Gehaeuse, Goldwulst, Platte mit Warnstreifen und zwei Gabeln fuer die Hebelarme"""
    m=Mo("chestLeverBase");W,H=.35,.10;F=.062
    f=lambda d,z:rrect(W-d,H-d,max(.01,.045-d),z,5)
    skin=[(x,y,chestz(x,y)-.025) for x,y,_ in f(0,0)]
    m.loft([skin,f(0,F-.034)],TE,(0,0));m.loft([f(0,F-.034),f(-.007,F-.028),f(-.007,F-.016),f(0,F-.010)],GO,(0,0))
    m.loft([f(0,F-.010),f(.006,F),f(.014,F)],CR,(0,0));m.loft([f(.014,F),f(.017,F-.006)],SOOT,(0,1))
    # Warnstreifen: schraege Balken zwischen den Gabeln
    y1=H-.020;sl=.07
    for k in range(5):
        c=.052*(k-2);b=.013;plate(m,[(c-b-sl/2,-y1),(c+b-sl/2,-y1),(c+b+sl/2,y1),(c-b+sl/2,y1)],F-.008,F+.002,.002,YEL)
    az=CHEST_AXIS[2]
    for s in(-1,1):
        for d in(-.046,.046):  # Gabelwangen
            x=s*CHEST_ARM+d;P=[(-.052,F-.010),(.052,F-.010)]+[(.040*cos(t),az+.040*sin(t)) for t in(pi*k/8 for k in range(9))]
            m.loft([[(xx,y,z) for y,z in P] for xx in(x-.011,x+.011)],TE)
            o=1 if d>0 else -1;m.lathe((x+o*.010,0,az),(o,0,0),[(0,.022),(.008,.022),(.012,.014),(.013,.001)],GO,20)
        m.tube([(s*CHEST_ARM-.05,0,az),(s*CHEST_ARM+.05,0,az)],.014,CH,12)
        for y in(-.066,.066):m.lathe((s*(W-.036),y*.8,F-.007),(0,0,1),[(0,.014),(.006,.013),(.010,.008),(.011,.001)],CH,16)
    return m
CHEST_GRIP=.30  # Drehachse bis Griffmitte
def chestleverarm():
    """Breiter Hebel: zwei kurze Arme, Quergriff und Plakette mit Flugzeug (Nase nach +y). Ruht nach +y, Unity dreht um x"""
    m=Mo("chestLeverArm");L=CHEST_GRIP
    for s in(-1,1):
        x=s*CHEST_ARM;m.lathe((x-.030,0,0),(1,0,0),[(0,.030),(.006,.036),(.054,.036),(.060,.030)],YELD,26)
        m.tube([(x,.02,0),(x,L*.5,0),(x,L,0)],lambda t:.027-.003*t,YEL,18);m.torus((x,L-.062,0),(0,1,0),.028,.008,SOOT,24,8)
    m.lathe((0,L,0),(1,0,0),[(-.300,.002),(-.298,.024),(-.288,.040),(-.270,.046)],RD,30);m.lathe((0,L,0),(1,0,0),[(.270,.046),(.288,.040),(.298,.024),(.300,.002)],RD,30)
    m.lathe((0,L,0),(1,0,0),[(-.270,.046),(-.262,.040),(.262,.040),(.270,.046)],YEL,30)
    for s in(-1,1):
        for k in range(4):m.torus((s*(.160+.030*k),L,0),(1,0,0),.040,.0065,SOOT,28,7)
    # Plakette
    c=(0,L,.030);m.lathe(c,(0,0,1),[(-.012,.100),(-.006,.126),(.012,.126)],GO,48);m.lathe(c,(0,0,1),[(.012,.126),(.024,.122),(.026,.112),(.018,.108)],GO,48)
    m.lathe(c,(0,0,1),[(.0195,.109),(.0195,.001)],(20,58,84),48)
    z=c[2]+.016;S=.104;W1=(255,252,240)
    P=lambda pts:[(x*S,L+y*S) for x,y in pts]
    for s in(-1,1):
        o=lambda pts:P(pts) if s>0 else P([(-x,y) for x,y in pts])[::-1]
        plate(m,o([(.04,.22),(.04,-.20),(.94,-.36),(.94,-.18)]),z,z+.018,.004,W1)       # Tragflaeche
        plate(m,o([(.04,-.60),(.04,-.84),(.40,-.92),(.40,-.76)]),z,z+.016,.0035,W1)     # Leitwerk
        m.ell((s*.42*S,L+.06*S,z+.018),(.075*S,.17*S,.012),RD,14,10)                      # Triebwerk
    K=[(-.94,.02),(-.86,.075),(-.60,.12),(-.20,.155),(.35,.155),(.62,.135),(.80,.090),(.90,.035),(.92,.004)]
    m.loft([[(r*S*sin(tau*i/16),L+y*S,z+.010+.9*r*S*cos(tau*i/16)) for i in range(16)][::-1] for y,r in K],W1)
    m.ell((0,L+.60*S,z+.022),(.075*S,.10*S,.007),(40,120,170),12,8)                       # Cockpit
    return m
# --- Handteleskop in drei Teilen. Achse z: +z Okular (zur Kamera), -z Objektiv. Unity schiebt mit dem Auszug e (0 bis 1)
# botScopeMid nach z=.25+.35*e und botScopeInner nach z=.25+.70*e, beide haben den Ursprung am vorderen Ende
SCOPE_LIP=.25
def scopeouter():
    """Grundrohr mit Griffmanschette und Objektiv. Ursprung Griffmitte, vorne offen und innen dunkel"""
    m=Mo("botScopeOuter");Z=(0,0,1);o=(0,0,0);n=80
    m.lathe(o,Z,[(-.352,.002),(-.350,.040),(-.345,.080),(-.335,.120)],lambda j,i,p:((176,226,246),(118,190,228),(70,142,196),(44,96,150))[j],n)
    m.lathe(o,Z,[(-.335,.120),(-.362,.124),(-.364,.136),(-.352,.142),(-.326,.142),(-.320,.136)],GO,n)
    m.lathe(o,Z,[(-.320,.134),(-.262,.132),(-.222,.112)],TE,n);m.lathe(o,Z,[(-.226,.111),(-.222,.118),(-.204,.118),(-.200,.111)],GO,n)
    m.lathe(o,Z,[(-.202,.110),(.204,.110)],CR,n)
    m.lathe(o,Z,[(-.128,.110),(-.122,.119),(.122,.119),(.128,.110)],RD,n)
    for s in(-1,1):m.lathe((0,0,s*.121),Z,[(-.011,.112),(-.008,.124),(.008,.124),(.011,.112)],GO,n)
    for k in range(5):m.torus((0,0,.038*(k-2)),Z,.118,.0065,(158,44,32),n,8)
    m.lathe(o,Z,[(.200,.110),(.205,.119),(.243,.119),(SCOPE_LIP,.113),(SCOPE_LIP,.0995),(.246,.0990),(.150,.0985)],lambda j,i,p:GO if j<5 else SOOT,n)
    return m
def scopemid():
    """Mittelrohr, z -.45 bis 0, Goldring vorne, innen hohl fuer botScopeInner"""
    m=Mo("botScopeMid");Z=(0,0,1);o=(0,0,0);n=76
    m.lathe(o,Z,[(-.45,.084),(-.444,.090),(-.034,.090)],TE,n)
    m.lathe(o,Z,[(-.036,.089),(-.032,.0965),(-.006,.0965),(0,.092),(0,.0790),(-.004,.0785),(-.080,.0780)],lambda j,i,p:GO if j<5 else SOOT,n)
    return m
def scopeinner():
    """Okularrohr, z -.45 bis 0, davor die Muschel mit dunkler Linse bis z=.07"""
    m=Mo("botScopeInner");Z=(0,0,1);o=(0,0,0);n=72
    m.lathe(o,Z,[(-.45,.066),(-.444,.072),(.004,.072)],COP,n)
    m.lathe(o,Z,[(.002,.071),(.005,.086),(.016,.095),(.054,.095),(.066,.091),(.070,.083),(.064,.074),(.044,.068)],JOD,n)
    m.torus((0,0,.030),Z,.091,.008,GO,n,10)
    m.lathe(o,Z,[(.045,.068),(.051,.046),(.054,.022),(.055,.002)],lambda j,i,p:((14,22,34),(22,38,58),(40,72,104),(74,120,156))[j],n)
    return m
# --- Halterung des Teleskops, Seite -x, gespiegelt zu chestLeverBase: Lage und Drehung Euler(-CHEST_PITCH, -CHEST_YAW, 0).
# Das Teleskop liegt waagrecht: Ursprung von botScopeOuter bei SCOPE_REST, gedreht um Euler(0, 90, 0), sein +z entlang +x
SCOPE_REST=(0,0,.215)
SCOPE_CLAMP=.165       # Abstand der Klemmgabeln von der Mitte
def scopemount():
    """Sockel wie beim Starthebel mit zwei nach vorne offenen Klemmgabeln"""
    m=Mo("botScopeMount");W,H=.35,.10;F=.062;A=SCOPE_REST[2]
    f=lambda d,z:rrect(W-d,H-d,max(.01,.045-d),z,5)
    skin=[(x,y,chestz(-x,y)-.025) for x,y,_ in f(0,0)]
    m.loft([skin,f(0,F-.034)],TE,(0,0));m.loft([f(0,F-.034),f(-.007,F-.028),f(-.007,F-.016),f(0,F-.010)],GO,(0,0))
    m.loft([f(0,F-.010),f(.006,F),f(.014,F)],CR,(0,0));m.loft([f(.014,F),f(.017,F-.006)],SOOT,(0,1))
    r0,r1,g=.1135,.136,math.radians(12);arc=lambda r,a,b,k:[(r*cos(a+(b-a)*i/k),A+r*sin(a+(b-a)*i/k)) for i in range(k+1)]
    for s in(-1,1):
        x=s*SCOPE_CLAMP;P=arc(r1,-pi-g,g,26)+arc(r0,g,-pi-g,26)
        m.loft([[(xx,y,z) for y,z in P] for xx in(x-.019,x+.019)],GO)
        Q4=[(-.070,F-.010),(.070,F-.010),(.046,A-.118),(-.046,A-.118)]
        m.loft([[(xx,y,z) for y,z in Q4] for xx in(x-.026,x+.026)],TED)
        for t in(-1,1):
            m.ell((x,t*(r0+r1)/2*cos(g),A+(r0+r1)/2*sin(g)+.006),(.022,.0135,.016),RD,16,10)      # Gummikappen
            m.lathe((x,t*(r1-.002),A-.012),(0,t,0),[(0,.017),(.008,.017),(.012,.011),(.013,.001)],CR,20)
        for y in(-.066,.066):m.lathe((s*(W-.036),y*.8,F-.007),(0,0,1),[(0,.014),(.006,.013),(.010,.008),(.011,.001)],CH,16)
    return m
# --- Abdeckklappe ueber botTabX. Scharnierachse x, in botTabX-Koordinaten bei TAB_HINGE. +y zeigt im Bild nach unten,
# positive Drehung um +x klappt sie nach vorne und oben auf, hoechstens 110 Grad
TAB_HINGE=(0,-.102,.030)
def tablid():
    """Deckel mit Blech, seitlicher und unterer Schuerze, Scharnierrohr und Griffnase"""
    m=Mo("botTabLid");X=(1,0,0);x0,x1,y1=.008,.183,.201
    m.tube([(x0,0,0),(x1,0,0)],.0125,JOD,16)
    for x in(.030,.0955,.161):m.lathe((x-.015,0,0),X,[(0,.0125),(.003,.0150),(.027,.0150),(.030,.0125)],GO,18)
    # Blech, links eine Zunge ueber die Kante des Terminalrahmens
    plate(m,[(x0,-.012),(x1,-.012),(x1,y1),(-.012,y1),(-.012,.018),(x0,.018)],.0165,.0275,.002,TE)
    m.rbox((x1-.004,.100,.000),(.008,.196,.040),.002,TED,3)
    m.rbox(((x0+x1)/2,y1-.004,.000),(x1-x0,.008,.040),.002,TED,3)
    # glattes Metallblech mit vier Nieten, bewusst ohne Zeichen
    c=(.0955,.102);b=lambda d,z:[(c[0]+x,c[1]+y,z) for x,y,_ in rrect(.074-d,.080-d,.014,0,5)]
    m.loft([b(0,.026),b(0,.0290),b(.003,.0310)],CH,(0,1))
    for sx in(-1,1):
        for sy in(-1,1):m.lathe((c[0]+sx*.060,c[1]+sy*.066,.0305),(0,0,1),[(0,.0075),(.003,.0068),(.0055,.0040),(.0065,.0006)],GO,16)
    m.rbox((c[0],y1+.004,.018),(.056,.020,.014),.005,GO,4)
    return m
def build():
    return [cancelbase(),cancelcap(),leverbase(),leverarm(),iconportrait(),iconbody(),icondice(),iconsnow(),iconnone(),iconexit(),iconask(),coarse(shell,.42),coarse(door,.45),pelvis(),leg(),botupper(),torn_upper(),botfore(),bothand(),botfinger(),botthumb(),botkey(),coarse(terminal,.48),coarse(terminal,.48,True),eye(),smile(),dial(),tool(),pinion(),button(),die(),diepin(),spray(),spraybody(),spraycap(),sprayhead(),paintbucket(),paintover(),paintbrush(),painttuft(),shleverbase(),shleverarm(),bothandgrip(),bothandgrip(True),shearbase(),shearblade(1,"barberBladeA"),shearblade(-1,"barberBladeB"),comb(),trimmer(),razor(),foam(),puff(),botpanel(),necksleeve(),neckpiston(),neckjoint(),necksocket(),tabx(),chestleverbase(),chestleverarm(),scopeouter(),scopemid(),scopeinner(),scopemount(),tablid()]
