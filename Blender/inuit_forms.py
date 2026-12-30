"""Der Inuit: ein Pinguin auf zwei Beinen, Funker und Mechaniker am Iglu, gebaut mit dem Formenbaukasten der Spielfigur
(hero_forms.py).

Aufruf ueber build_structures.py, die Modelle liegen in StructureModels.bytes. Kleidung wie immer: blauer Parka mit
Pelzkragen und Webborte, Kamik-Schaefte, Schneebrille mit Sehschlitz auf der Kapuze, beheizter Rucksack. Darin steckt ein
runder Pinguin mit Schnabel, Flossen und orangen Schwimmfuessen.
Drehpunkte und Masse passen zu DrawInuit (Fernlicht.PersonRendering.cs), Fernlicht.PenguinWalk.cs und DrawCaptive
(Fernlicht.InuitCell.cs): Oberarm .297, Unterarm .285 bis zur Flossenmitte, Oberschenkel .413, Sohle bei -.45.
belly2 ist der untere Bauch samt Saum, Ursprung bei y = -.16 des Koerpers: Im Sitzen staucht ihn Unity zusammen.
beak2 ist der Unterschnabel, Ursprung im Kiefergelenk JAW des Kopfs: Er klappt beim Reden und Schreien auf.
panicMask liegt vor dem Gesicht, deshalb darf es an den Augen nicht weiter vorstehen.
Farben 0 bis 255 ohne Alphawert: 41 und 82 wuerden Haut- und Haarfarbe der Spielfigur annehmen.
"""
from hero_forms import *

PARKA,PARKAD,PARKAL=(33,69,120),(23,48,92),(48,94,145)
FUR,FURD,FURL=(214,201,178),(168,148,125),(236,226,206)
SKIN,WARM,HAIR=(173,115,84),(194,107,84),(31,26,33)
OCHRE,RED,CREAM=(204,128,51),(184,76,48),(224,214,189)
LEA,LEAD=(107,64,43),(76,44,31)
MITT,MITTD=(148,92,56),(118,70,42)
PANT,PANTD=(61,69,92),(48,56,76)
BOOT,BOOTD=(194,168,133),(166,138,104)
TEAL,COPPER,COPPERD,BRASS=(41,107,128),(189,110,61),(115,64,46),(199,143,64)
DARK,HOT,AMBER,CYAN=(26,31,43),(255,237,92),(255,227,135),(107,255,240)
INK,INKD,INKL=(38,42,58),(24,27,40),(66,74,96)  # dunkles Gefieder
DOWN,DOWND=(240,240,234),(204,212,220)  # helles Gefieder
GOLD,BEAK,BEAKD,BEAKL=(248,186,62),(240,138,38),(186,88,26),(255,176,84)
JAW=(0,-.066,.118)  # Kiefergelenk, siehe BeakJoint in Fernlicht.PenguinWalk.cs
BONE,BONED=(230,214,178),(189,168,135)
SMOOTH=lambda c:(*c,255)  # vier Werte schalten in Body.wrap die Knitterfalten ab


def finish(m,seed,amount=.05):
    """Leichte Farbunterschiede im Stoff, leuchtende Teile bleiben unberuehrt"""
    glow=(HOT,CYAN)
    for i,(p,c) in enumerate(zip(m.v,m.c)):
        if c[:3] in glow:continue
        n=noise.noise(V(p)*11+V((seed*3.1,seed,1)))+.5*noise.noise(V(p)*37+V((1,seed,5)))
        m.c[i]=tuple(max(0,min(255,x*(1+amount*n))) for x in c[:3])
    return m
def ring_of(B,y,off,n):return [B.at(tau*i/n,y,off) for i in range(n)]
def fur(m,path,r,seed=3,lay=(0,0,0),core=.82,rows=2):
    """Pelzkranz: weicher Kern und viele kurze Bueschel. lay = Strichrichtung"""
    rng=random.Random(seed);N=len(path);C=sum((V(p) for p in path),V((0,0,0)))/N
    m.tube(path,r*core,FURD,10,closed=True)
    for i,p in enumerate(path):
        d=(V(path[(i+1)%N])-V(path[i-1])).normalized();o=V(p)-C;o=(o-d*o.dot(d)).normalized();b=d.cross(o)
        for k in range(rows):
            a=(k-(rows-1)/2)*1.35+rng.uniform(-.35,.35);w=(o*cos(a)+b*sin(a)+d*rng.uniform(-.55,.55)+V(lay)).normalized()
            q=V(p)+(o*cos(a)+b*sin(a))*r*.42;l=r*rng.uniform(.80,1.05);tone=rng.choice((FUR,FUR,FURL,mx(FUR,FURD,.45)))
            m.tube([q,q+w*l*.5,q+w*l],lambda t:r*.62*(1-.68*t*t),tone,6)
def braid(m,B,y0,y1,count,ground,teeth,off,n):
    """Webborte: glattes Band mit aufgesetzten Zacken"""
    B.wrap(m,y0,y1,SMOOTH(ground),.0015,off,n,4)
    h=y1-y0
    for i in range(count):
        a,w=tau*i/count,tau/count*.47;g=off+.0045
        P=[(a-w,y0+.05*h),(a,y0+.05*h),(a+w,y0+.05*h),(a+w*.5,y0+.47*h),(a,y0+.92*h),(a-w*.5,y0+.47*h)]
        b=len(m.v);m.v+=[B.at(x,y,g) for x,y in P];m.c+=[teeth]*6
        m.f+=[(b,b+1,b+5),(b+1,b+3,b+5),(b+1,b+2,b+3),(b+5,b+3,b+4)]
def porthole(m,c,n,r,bolts=0):
    """Bullauge mit gewoelbtem, warm leuchtendem Glas"""
    ax=V(n).normalized();c=V(c)
    m.lathe(c,n,[(-.012,r*1.16),(r*.10,r*1.18),(r*.20,r*1.08),(r*.18,r*.93),(r*.04,r*.90)],BRASS,30)
    m.lathe(c,n,[(r*.06,r*.92),(r*.17,r*.80),(r*.25,r*.52),(r*.28,.0005)],lambda j,i,p:AMBER if j==0 else HOT,24)
    u=ax.cross(V((0,1,0))).normalized();w=ax.cross(u)
    for i in range(bolts):
        t=tau*(i+.5)/bolts;m.ell(c+ax*r*.19+(u*cos(t)+w*sin(t))*r*1.06,(r*.075,)*3,mx(BRASS,CREAM,.45),9,6)
def ribbon(m,path,w,col,up,thick=.22):m.tube(path,w,col,14,thick,up)


def strip(m,B,w,y0,y1,lift,col,k=16):
    """Senkrechte Blende der Breite w, folgt der Huelle auf ganzer Laenge"""
    R=[]
    for j in range(k+1):
        y=y0+(y1-y0)*j/k;x=cr(B.k,y)[0];h=lift*(.55 if j in(0,k) else 1);R.append([B.at(a*w/2/x,y,o) for a,o in((-1,-.004),(-1,h*.6),(-.90,h),(-.45,h+.002),(0,h+.002),(.45,h+.002),(.90,h),(1,h*.6),(1,-.004))])
    m.loft(R,col)


def coat():
    # Tropfenform: unten breit, oben ohne Hals in den Kopf
    B=Body([(-.62,.215,.205,.190,0,0),(-.54,.278,.272,.250,0,0),(-.44,.322,.318,.282,0,0),(-.32,.345,.340,.294,0,0),(-.16,.345,.338,.285,0,0),(0,.328,.312,.266,0,0),(.14,.305,.272,.244,0,0),
            (.27,.288,.234,.226,0,0),(.39,.270,.202,.206,0,0),(.48,.246,.180,.190,0,-.004),(.55,.202,.152,.168,0,-.008),(.62,.135,.117,.135,0,-.010)],.94)
    B.puff,B.crease=.8,.0045
    return B
def body():
    m=Mo("body2");B=coat()
    # Leib, helle Schulterpasse. Schoss und Saum stehen in belly()
    B.wrap(m,-.17,-.035,lambda j,i,p:mx(PARKAD,PARKA,.55),.009,0,84,7,(1,0),sharp=.45)
    B.wrap(m,-.035,.105,lambda j,i,p:mx(PARKAD,PARKA,min(1,(p[1]+.10)/.16)),.009,0,84,8,sharp=.45)
    for a,b in((.125,.235),(.235,.348),(.348,.462)):B.wrap(m,a,b,lambda j,i,p:mx(PARKA,PARKAD,.22 if j in(0,7) else 0),.010,0,84,7,sharp=.45)
    B.wrap(m,.462,.622,lambda j,i,p:PARKAL,.012,.001,84,9,(0,1),sharp=.45)
    B.ring(m,.462,.0055,OCHRE,.003,84)
    # Blende mit Knebelverschluessen
    strip(m,B,.078,-.165,.462,.0185,PARKAL)
    for s in(-1,1):B.line(m,[(s*.115,-.155),(s*.115,.205),(s*.120,.45)],.0020,mx(PARKAL,CREAM,.35),.0200,6,5)
    for y in(-.110,.005,.205,.300,.395):
        c=V(B.at(0,y,.026))
        for s in(-1,1):m.tube([c+V((s*.050,0,-.010)),c+V((s*.030,.007,.001)),c+V((s*.008,0,.003)),c+V((s*.030,-.007,.001)),c+V((s*.050,0,-.010))],.0032,LEAD,6)
        m.tube([c+V((-.032,0,.002)),c+V((0,0,.004)),c+V((.032,0,.002))],lambda t:.0060+.0050*sin(pi*t),CREAM,9)
    # Bullauge auf der Brust, neben dem Schultergurt
    c=V(B.at(.415,.372,.010));porthole(m,c,(.35,.1,1),.042,6)
    # Taschen mit ockerfarbener Klappe
    for s in(-1,1):
        B.patch(m,s*.76,.036,.122,.112,mx(PARKAD,PARKA,.25),.018,.30,off=.006,n=30)
        B.patch(m,s*.76,.080,.132,.036,OCHRE,.024,.35,off=.006,n=30);m.ell(B.at(s*.76,.072,.031),(.0085,.0085,.006),BRASS,12,7)
    # Guertel mit Messingschnalle und Oesen
    B.wrap(m,.092,.138,SMOOTH(LEA),.004,.009,84,5,sharp=.3)
    for y in(.095,.135):B.ring(m,y,.0030,LEAD,.012,84,6)
    for k in range(10):
        a=.52+k*(tau-1.04)/9;m.ell(B.at(a,.115,.013),(.0050,.0050,.0050),BRASS,8,5)
    B.patch(m,0,.115,.080,.064,BRASS,.009,.30,off=.014);B.patch(m,0,.115,.054,.038,LEAD,.003,.3,off=.022)
    m.tube([B.at(-.02,.115,.027),B.at(.12,.115,.026)],.0045,BRASS,8)
    # Pelzkragen, darauf sitzt der Kopf. Vorn liegt er tiefer, sonst stechen Bueschel durch den Kinnbart
    fur(m,[(.166*sin(tau*i/32),.578-.020*cos(tau*i/32)-.030*max(0,cos(tau*i/32))**3,.166*cos(tau*i/32)) for i in range(32)],.056,seed=12,lay=(0,-.15,0),rows=3)
    return finish(m,1)


def belly():
    """Unterer Bauch: Schoss des Parkas, Webborte, Pelzsaum, darunter Bauchfedern und hinten die Schwanzfedern"""
    m=Mo("belly2");B=coat()
    B.wrap(m,-.36,-.150,lambda j,i,p:mx(PARKAD,PARKA,.45),.010,.001,84,9,(0,1),sharp=.45)
    B.wrap(m,-.500,-.450,PARKAD,.005,0,84,4)
    braid(m,B,-.448,-.364,20,RED,CREAM,.004,96)
    for y in(-.450,-.362):B.ring(m,y,.0095,OCHRE,.005,84,7)
    fur(m,ring_of(B,-.496,.012,38),.036,seed=11,lay=(0,-.35,0))
    # Bauchfedern schauen unter dem Saum hervor, vorne hell, hinten dunkel
    side=lambda p:max(0,min(1,.5+p[2]*7))
    B.wrap(m,-.612,-.480,lambda j,i,p:mx(INK,DOWN,side(p)),.012,-.012,60,8,(1,0),sharp=.5)
    rng=random.Random(4)
    for r,(y,n) in enumerate(((-.520,26),(-.558,22),(-.590,16))):
        for i in range(n):
            a=tau*(i+.5*(r%2))/n;p=V(B.at(a,y,-.004));o=V((sin(a),0,cos(a)));l=rng.uniform(.040,.058)
            c=mx(mx(INK,INKL,.3*(i%3==0)),mx(DOWN,DOWND,.6*(i%2)),side(p))
            m.tube([p,p+o*.012+V((0,-l*.5,0)),p+o*.004+V((0,-l,0))],lambda t:.017*(1-.80*t*t),c,7,.5,up=tuple(o))
    # Schwanz
    for k in range(5):
        x=(k-2)*.052;p=V((x,-.470+.012*abs(k-2),-.262));m.tube(smooth([p,p+V((x*.35,-.050,-.075)),p+V((x*.7,-.075+.014*abs(k-2),-.150+.022*abs(k-2)))],3),lambda t:.034*(1-.72*t**1.6),mx(INK,INKL,.25*(k%2)),9,.42,up=(0,1,0))
    m.v=[(x,y+.16,z) for x,y,z in m.v]
    return finish(m,2)


# --- Kopf ---
FX,FY,FC=.225,.243,-.012  # Halbmasse und Mitte des Gesichts
def skin_z(x,y):
    """Hoehe des Gesichts: die flache, weiche Kugel von frueher mit Brauen, Augenhoehlen, Wangen und Kinn"""
    r=min(1,hypot(x/FX,(y-FC)/FY));z=cr([(0,.168),(.38,.165),(.69,.148),(.89,.113),(.97,.066),(1,0)],r)[0]
    A=abs(x);g=lambda cx,cy,sx,sy:exp(-((A-cx)/sx)**2-((y-cy)/sy)**2)
    return z-.010*g(.078,.022,.036,.030)+.005*g(.070,.092,.050,.018)+.008*g(.112,-.058,.042,.034)+.006*g(0,-.100,.052,.030)+.009*g(0,-.165,.045,.028)-.004*g(0,-.140,.035,.010)
def head(name="head2",sad=False,hungry=False):
    """sad: das leidvolle Gesicht in der Eiszelle, mit hochgezogenen Brauen, offenem Mund und Traenen.
    hungry: Bauchschmerzen, mit hohlen Wangen, schweren Lidern, verkniffenen Brauen, haengendem Mund und Zungenspitze"""
    m=Mo(name);skin_z=globals()["skin_z"]
    if hungry:
        flat=skin_z
        def skin_z(x,y):
            g=lambda cx,cy,sx,sy:exp(-((abs(x)-cx)/sx)**2-((y-cy)/sy)**2)
            return flat(x,y)-.034*g(.122,-.092,.036,.046)+.010*g(.120,-.026,.038,.018)-.004*g(.078,-.022,.034,.014)
    # Kapuze: hinten rund, vorne offen, gepolsterte Bahnen zwischen den Naehten
    KEY=[(-.330,.085,.115),(-.312,.140,.165),(-.28,.190,.220),(-.18,.250,.285),(-.05,.272,.310),(.07,.262,.295)];SEAM=(-.33,-.255,-.150,-.045,.07)
    def hood(a,z,off=0):
        rx,ry=cr(KEY,z);return ((rx+off)*sin(a),.02+(ry+off)*cos(a),z)
    N=48
    for k,(a,b) in enumerate(zip(SEAM,SEAM[1:])):
        tone=PARKA if k%2 else mx(PARKA,PARKAD,.35);rings=[]
        for j in range(7):
            t=j/6;z=a+(b-a)*t;puff=.009*max(0,sin(pi*t))**.5
            rings.append([hood(tau*(i+.5)/N,z,puff+.0035*(1-3*abs(noise.noise(V((sin(tau*i/N)*2.2,cos(tau*i/N)*2.2,z*14)))))) for i in range(N)])
        m.loft(rings,lambda j,i,p,c=tone:PARKAL if i in(0,N-1,1,N-2) else c,(k==0,0))
        if k:m.tube([hood(tau*i/N,a,.002) for i in range(N)],.0030,PARKAD,6,closed=True)
    for q in(-1,1):m.tube([hood(q*.205,z,.008) for z in(-.31,-.28,-.23,-.17,-.10,-.03,.05)],.0024,mx(PARKAL,CREAM,.3),6)
    m.tube([hood(0,.045-.372*i/20,.007) for i in range(21)]+[(0,.105,-.341),(0,.075,-.343)],.0105,OCHRE,9)
    # Gesicht: dunkle Haube mit Spitze zwischen den Augen, helle Wangen, goldene Schlaefenflecken
    n=64;R=[1,.985,.955,.91,.86,.80,.73,.66,.59,.52,.45,.38,.31,.24,.17,.10,.004]
    def tint(j,i,p):
        x,y,z=p;A=abs(x);edge=.010*noise.noise(V((x*42,y*42,2)))
        cap=.100-.62*max(0,.052-A)-5.2*max(0,A-.118)**1.30*2.2+edge  # untere Kante der dunklen Haube
        k=max(0,min(1,(y-cap)/.012+.5));c=mx(mx(DOWN,DOWND,.35*max(0,min(1,(-.09-y)/.12))),INK,k)
        g=exp(-((A-.166)/.026)**2-((y+.030)/.062)**2);c=mx(c,GOLD,min(1,1.5*g)*(1-.25*k))
        c=mx(c,(246,170,150),(.25 if sad else .60)*exp(-((A-.118)**2/.0011+(y+.074)**2/.0006))*(1-k))
        if hungry:  # fahl, Schatten in den hohlen Wangen und unter den Augen
            g=lambda cx,cy,sx,sy:exp(-((A-cx)/sx)**2-((y-cy)/sy)**2)
            c=mx(c,(150,156,170),min(.75,.75*g(.124,-.094,.030,.044)+.60*g(.078,-.026,.040,.016))*(1-k))
        return mx(c,INKD,.55*max(0,min(1,(hypot(x/FX,(y-FC)/FY)-.84)/.16)))
    m.loft([[(FX*r*sin(tau*i/n),FC+FY*r*cos(tau*i/n),skin_z(FX*r*sin(tau*i/n),FC+FY*r*cos(tau*i/n))) for i in range(n)] for r in R],tint,(0,1))
    def on(x,y,o=0):
        e=.004;g=V((skin_z(x-e,y)-skin_z(x+e,y),skin_z(x,y-e)-skin_z(x,y+e),2*e)).normalized();return V((x,y,skin_z(x,y)))+(g*.5+V((0,0,.5)))*o
    def grid(xs,lo,hi,off,col,k=4):
        M=len(xs)-1;m.loft([[tuple(on(x,lo(x)+(hi(x)-lo(x))*j/k,off(2*i/M-1,2*j/k-1))) for i,x in enumerate(xs)] for j in range(k+1)],col,(0,0),closed=False)
    def dome(cx,cy,rx,ry,lo,hi,col,n=20,clip=None):
        rr=[]
        for q,o in((1,-.004),(1,lo),(.88,lo+(hi-lo)*.4),(.6,lo+(hi-lo)*.8),(.02,hi)):
            r=[]
            for i in range(n):
                x,y=cx+rx*cos(tau*i/n)*q,cy+ry*sin(tau*i/n)*q;r.append(tuple(on(x,clip(x,y) if clip else y,o)))
            rr.append(r)
        m.loft(rr,col)
    def stroke(pts,r,c,o=.002,flat=.7,n=9,sm=4):m.tube([on(p.x,p.y,o) for p in smooth([(a,b,0) for a,b in pts],sm)],r,c,n,flat,up=(0,0,1))
    ex,ey,rx=.082,.021,.0375;U,D=(.0270,.0270) if sad else (.0060,.0250) if hungry else (.0410,.0330);FOLD=(120,130,146)
    for s in(-1,1):
        # Augen: dunkel und freundlich, mit Lidstrich, Glanzpunkt und Lachfalten
        bow=lambda x:max(0,1-min(1,abs(x-s*ex)/rx)**2.2)**.65;out=lambda x:(x*s-ex)/rx
        tip=.0120 if sad else .0080 if hungry else .0010;hi=lambda x:ey+U*bow(x)-tip*out(x);lo=lambda x:ey-D*bow(x)-tip*out(x)
        X=[s*ex+rx*(i/7-1) for i in range(15)]
        grid(X,lo,hi,lambda u,v:.0020+.0075*sqrt(max(0,1-u*u)),(238,234,225))
        clip=lambda x,y:max(lo(x)+.0005,min(hi(x)-.0005,y));cx,cy=s*(ex-.003),ey+(-.001 if sad else -.007 if hungry else .002)
        for r,o,c,dy in((.0262,.0100,(34,20,19),0),(.0232,.0108,(70,39,29),0),(.0160,.0114,(108,62,40),-.009),(.0150,.0121,(20,13,15),.001)):dome(cx,cy+dy,r,r*1.16,o-.001,o+.0006,c,22,clip)
        dome(cx+.0085,cy+(.0040 if hungry else .0100),.0066,.0070,.0130,.0142,(255,255,255),12,clip);dome(cx-.0080,cy-.0110,.0032,.0032,.0130,.0138,(214,196,184),9,clip)
        N_=lambda F,dy,a=-1,b=1,k=8:[(s*ex+rx*s*(a+(b-a)*i/k),F(s*ex+rx*s*(a+(b-a)*i/k)*.999)+dy) for i in range(k+1)]
        stroke(N_(hi,.0050),lambda t:(.0078 if sad else .0056)*(.55+.45*sin(pi*t)),mx(INK,INKL,.35),.0058,.75)
        stroke(N_(hi,.0135 if sad else .0110),lambda t:.0018*sin(pi*t)+.0004,FOLD,.0020)
        stroke(N_(hi,0),lambda t:.0024+.0022*sin(pi*t**.8),HAIR,.0092)
        stroke(N_(lo,-.0014),lambda t:.0008+.0012*sin(pi*t),mx(DOWND,INK,.55),.0055)
        if hungry:
            # schweres Oberlid bis ueber die halbe Iris, Lidfalte darueber, Traenensack
            top=lambda x:ey+.0360*bow(x)-tip*out(x)
            grid(X,lambda x:hi(x)-.0004,top,lambda u,v:.0010+.0135*sqrt(max(0,1-u*u))*sqrt(max(0,1-max(0,v*.5+.5)**2.4)),lambda j,i,p:mx((104,112,132),(58,64,82),j/6),6)
            stroke(N_(hi,-.0006),lambda t:.0030+.0026*sin(pi*t**.8),HAIR,.0135)
            stroke(N_(top,.0010),lambda t:.0026*sin(pi*t)+.0005,FOLD,.0022)
            for k in(0,1):stroke([(s*(ex-.030),ey-.032-.012*k),(s*(ex-.002),ey-.044-.013*k),(s*(ex+.030),ey-.036-.012*k)],lambda t:.0026*sin(pi*t)+.0003,(128,136,152),.0012)
            stroke([(s*.150,-.040),(s*.126,-.056),(s*.104,-.086)],lambda t:.0034*sin(pi*t)+.0004,(128,136,152),.0008)
        elif sad:
            # Falten unter den Augen, Traenen auf den Wangen
            for k in(0,1):stroke([(s*(ex-.028),ey-.036-.010*k),(s*ex,ey-.046-.011*k),(s*(ex+.026),ey-.044-.010*k)],lambda t:.0018*sin(pi*t)+.0003,FOLD,.0012)
            stroke([(s*.084,-.012),(s*.092,-.050),(s*.091,-.090),(s*.086,-.124)],lambda t:.0030+.0016*t,(158,205,226),.0010,.5)
            for x,y,r in((.084,-.030,.0085),(.093,-.075,.0110),(.086,-.128,.0100)):
                p=on(s*x,y,.003);m.ell(p,(r,r*1.25,r*.7),(166,226,250),14,9);m.ell(p+V((0,r*1.25,0)),(r*.55,r*.9,r*.45),(166,226,250),10,7)
        else:
            stroke([(s*(ex-.026),ey-.034),(s*ex,ey-.040),(s*(ex+.027),ey-.032)],lambda t:.0015*sin(pi*t)+.0003,FOLD,.0010)
        # Brauen aus hellen Federchen auf der dunklen Haube, sie tragen die Miene
        P=smooth([(x,y,0) for x,y in (((.026,.118),(.062,.104),(.096,.082),(.126,.052)) if sad else ((.017,.120),(.044,.112),(.082,.082),(.128,.066)) if hungry else ((.036,.082),(.064,.099),(.096,.101),(.126,.080)))],4);L=len(P)-1
        m.tube([on(s*p.x,p.y,.004) for p in P],lambda t:.0100*(1-.62*t**2),(222,214,196),10,.55,up=(0,0,1))
        for k in range(1,L,1):
            p,q=P[k],P[min(L,k+2)];h=(-1)**k*.0035;m.tube([on(s*p.x,p.y+h-.002,.0085),on(s*(q.x+.003),q.y+h*1.5+.003,.0070)],lambda t:.0026*(1-.7*t),(240,232,214) if k%3==0 else (204,196,180),6)
    # Schnabel: kraeftiger Oberschnabel mit Hakenspitze. Der Unterschnabel ist beak2
    top=[(.120,.050,-.022,.030),(.150,.049,-.024,.031),(.180,.045,-.030,.029),(.210,.038,-.038,.025),(.238,.029,-.048,.020),(.260,.018,-.059,.014),(.273,.008,-.070,.008),(.277,.0008,-.076,.002)]
    rows=[]
    for z,w,y,h in top:
        rows.append([(w*cos(t),y+(h*sin(t)**.85 if sin(t)>0 else -.0135*(w/.05)*(-sin(t))**.6),z) for t in(tau*(i+.5)/22 for i in range(22))])
    m.loft(rows,lambda j,i,p:mx(BEAKD,BEAK,.35+.5*j/3) if j<3 else BEAK if j<6 else (120,60,30),(0,1))
    m.tube([(0,-.0215+.0305,.150),(0,-.030+.0290,.180),(0,-.038+.0250,.210),(0,-.048+.0200,.238)],lambda t:.0062*(1-.5*t),BEAKL,8)
    for q in(-1,1):m.ell((q*.0300,-.0140,.168),(.0040,.0050,.0085),(112,56,28),10,7)
    # Kranz kurzer Federn am Schnabelansatz
    for i in range(13):
        t=-.25+(pi+.5)*i/12;c,z=V((.058*cos(t),-.034+.042*sin(t),0)),0;q=on(c.x,c.y,.001);d=V((cos(t),sin(t),.30)).normalized()
        m.tube([q-d*.010,q+d*.005,q+d*.012+V((0,0,-.005))],lambda u:.0120*(1-.6*u),mx(DOWN,DOWND,.4*(i%2)) if c.y<.0 else mx(INK,INKL,.3*(i%2)),7,.6)
    if sad:
        for y,w in((.128,.040),(.146,.030)):stroke([(-w,y-.007),(-w*.4,y+.002),(0,y-.004),(w*.4,y+.002),(w,y-.007)],lambda t:.0020*sin(pi*t)+.0004,INKL,.0010)
    # Federschopf unter der Kapuze
    for i in range(9):
        x=-.128+i*.030;d=.012 if i%2 else 0
        m.tube(smooth([on(x,.192-abs(x)*.25,.004),on(x+.010,.158-d-abs(x)*.12,.013),on(x+.028,.126-d*.6-abs(x)*.10,.003)],3),lambda t:.0205*(1-.85*t**1.4),mx(INK,INKL,.40*(i%3==1)),8)
    # Pelzrand
    fur(m,[(.228*sin(tau*i/44),.012+.248*cos(tau*i/44),.098-.012*cos(tau*i/44)) for i in range(44)],.049,seed=21,lay=(0,0,.25),rows=3)
    # Schneebrille aus Knochen mit Sehschlitz, auf die Kapuze geschoben
    arc=lambda w,y,o:V(((.152+o)*sin(w),.270+y+.010*cos(w*2),(.176+o)*cos(w)+.006-y*.18));rings=[]
    for i in range(25):
        w=-1.17+2.34*i/24;h=.036*(1-.28*exp(-(w/.13)**2))*(1-.45*abs(w/1.17)**6);r=[]
        for j in range(12):
            t=tau*j/12;P=lambda v:math.copysign(abs(v)**.6,v);r.append(tuple(arc(w,h*P(sin(t)),.011*P(cos(t)))))
        rings.append(r)
    m.loft(rings,lambda j,i,p:BONED if 3<i<9 else BONE)
    for y in(-.024,.024):m.tube([arc(-1.02+2.04*i/18,y*(1-.25*exp(-((-1.02+2.04*i/18)/.13)**2)),.0115) for i in range(19)],.0018,(142,112,82),5)
    for s in(-1,1):
        c=arc(s*.43,0,.010);m.torus(c,(s*.42,.1,1),.036,.0058,BRASS,30,9)
        m.tube([arc(s*(.20+.46*i/8),0,.0125) for i in range(9)],lambda t:.0052+.0022*sin(pi*t),DARK,8)
        m.ell(arc(s*1.05,0,.012),(.0075,.0075,.0075),BRASS,10,6)
        ribbon(m,[arc(s*1.10,0,.004)]+[hood(s*(.62+2.52*t),.045-.285*sin(t*pi/2),.0125) for t in(i/28 for i in range(29))],.0125,LEA,(s*.8,.6,0),.35)
    return finish(m,3+sad,.035)
def beak():
    """Unterschnabel mit Zunge, Ursprung im Kiefergelenk. Geschlossen liegt er unter dem Oberschnabel"""
    m=Mo("beak2")
    low=[(.004,.042,.020),(.030,.041,.022),(.060,.036,.020),(.090,.028,.016),(.114,.017,.011),(.128,.006,.005),(.131,.0008,.001)]
    m.loft([[(w*cos(t),(.004 if sin(t)>0 else 0)-(h*(-sin(t))**.8 if sin(t)<0 else 0)-.10*z*z*3,z) for t in(tau*(i+.5)/20 for i in range(20))] for z,w,h in low],lambda j,i,p:(150,48,48) if p[1]>-.0005-.30*p[2]**2 and j<5 else mx(BEAKD,BEAK,.55),(1,1))
    m.loft([[(w*cos(t),.004+h*max(0,sin(t))-.30*z*z,z) for t in(pi*i/9 for i in range(10))] for z,w,h in((.012,.018,.004),(.045,.022,.009),(.078,.018,.009),(.094,.009,.005),(.098,.001,.001))],(226,104,104),(0,0),closed=False)
    return finish(m,12,.03)
def head_sad():return head("head2Sad",True)
def head_hungry():return head("head2Hungry",hungry=True)


# --- Glieder ---
def upper():
    """Oberer Aermel: flach wie eine Flosse, seitlich schmal"""
    m=Mo("upper2");B=Body([(-.34,.056,.098,.098,0,0),(-.27,.064,.112,.112,0,0),(-.16,.071,.118,.118,0,0),(-.05,.076,.115,.115,0,0),(.02,.072,.100,.100,0,0),(.06,.058,.076,.076,0,0),(.088,.030,.040,.040,0,0)],.92)
    B.puff,B.crease=.85,.006
    B.wrap(m,-.34,-.245,mx(PARKA,PARKAD,.4),.006,0,54,6,(1,0));B.wrap(m,-.245,-.146,PARKA,.007,0,54,6)
    braid(m,B,-.144,-.076,10,RED,CREAM,.002,60)
    for y in(-.146,-.074):B.ring(m,y,.0080,OCHRE,.004,54)
    B.wrap(m,-.074,.088,lambda j,i,p:PARKAL,.009,0,54,10,(0,1),sharp=.4)
    return finish(m,5)
def fore():
    """Kurzer Aermel mit Pelzbund, darunter die Flosse: dunkel, an der Kante heller, zur Spitze hin schmal"""
    m=Mo("fore2");B=Body([(-.150,.056,.098,.098,0,0),(-.09,.062,.104,.104,0,0),(-.02,.063,.104,.104,0,0),(.03,.058,.096,.096,0,0),(.062,.044,.070,.070,0,0),(.078,.026,.038,.038,0,0)],.92)
    B.puff,B.crease=.85,.006
    B.wrap(m,-.150,-.065,PARKA,.007,0,52,6,(1,0));B.wrap(m,-.065,.078,mx(PARKA,PARKAD,.4),.006,0,52,7,(0,1),sharp=.4)
    F=Body([(-.420,.006,.012,.010,0,.030),(-.408,.013,.036,.028,0,.026),(-.380,.021,.060,.046,0,.019),(-.330,.027,.078,.060,0,.012),(-.260,.032,.088,.070,0,.005),(-.190,.036,.088,.078,0,0),(-.120,.038,.084,.080,0,0)],.96)
    F.crease=0;F.wrap(m,-.420,-.120,lambda j,i,p:mx(INK,INKL,min(1,max(0,(abs(p[2]-.012)-.052)*30))),.002,0,60,16,(1,0))
    for r,(y,n) in enumerate(((-.205,6),(-.250,6),(-.298,5),(-.342,4))):  # Federschuppen auf beiden Seiten
        for s in(-1,1):
            for i in range(n):
                a=s*pi/2+(i-(n-1)/2)*.20;p=V(F.at(a,y,.001));m.tube([p,p+V((s*.004,-.020,0)),p+V((s*.001,-.040,0))],lambda t:.0105*(1-.70*t*t),mx(INK,INKL,.25+.35*((i+r)%2)),7,.35,up=(s,0,0))
    B.ring(m,-.128,.0085,OCHRE,.004,52,8)
    fur(m,ring_of(B,-.150,.002,20),.026,seed=31,lay=(0,-.3,0))
    return finish(m,6)
def thigh():
    m=Mo("thigh2");B=Body([(-.46,.074,.081,.081,0,0),(-.38,.091,.101,.101,0,0),(-.22,.106,.116,.116,0,0),(-.06,.113,.123,.123,0,0),(.04,.106,.117,.117,0,0),(.085,.080,.090,.090,0,0),(.108,.045,.052,.052,0,0)])
    B.puff,B.crease=.85,.006
    for a,b,c,e in((-.46,-.35,PANTD,(1,0)),(-.35,-.235,PANT,(0,0)),(-.235,-.12,PANTD,(0,0)),(-.12,.0,PANT,(0,0)),(.0,.108,PANTD,(0,1))):B.wrap(m,a,b,c,.008,0,56,7,e,sharp=.45)
    # Knieflicken mit Naht, Seitennaht
    B.patch(m,0,-.385,.106,.122,LEA,.011,.38,n=30,off=.004,stitch=CREAM)
    for s in(-1,1):B.line(m,[(s*pi/2,.03),(s*pi/2,-.12),(s*pi/2,-.27),(s*pi/2,-.43)],.0045,OCHRE,.009,7,5)
    return finish(m,7)
def shin():
    m=Mo("shin2");B=Body([(-.40,.090,.098,.094,0,0),(-.30,.093,.097,.097,0,0),(-.18,.104,.106,.106,0,0),(-.08,.107,.109,.109,0,0),(.0,.084,.090,.090,0,0),(.055,.060,.066,.066,0,0),(.078,.036,.040,.040,0,0)])
    B.puff,B.crease=.85,.005
    B.wrap(m,-.085,-.005,PANT,.007,0,52,6);B.wrap(m,-.005,.078,PANTD,.006,0,52,6,(0,1),sharp=.4)
    # Kamik: Schaft aus Fell, Webborte zwischen Litzen, Pelzrand
    B.wrap(m,-.146,-.078,BOOT,.004,0,54,5);B.wrap(m,-.40,-.216,lambda j,i,p:mx(BOOT,BOOTD,max(0,min(1,(-.30-p[1])*8))),.006,0,54,10,(1,0),sharp=.4)
    braid(m,B,-.216,-.146,12,RED,(77,46,36),.002,60)
    for y in(-.218,-.144):B.ring(m,y,.0075,OCHRE,.004,54)
    fur(m,ring_of(B,-.078,.004,24),.025,seed=41,lay=(0,-.35,0))
    # Schwimmfuss: drei Zehen mit Haut dazwischen, dunkle Krallen
    OR,ORD,ORL=(240,140,44),(190,96,30),(255,178,92);toes=((-.62,.215,.040),(0,.250,.044),(.62,.215,.040))
    m.loft([[(x*q+.0*y,y,z*q-.02) for x,z in((.078*sin(tau*i/24),.088*cos(tau*i/24)) for i in range(24))] for y,q in((-.450,.80),(-.446,.98),(-.436,1.05),(-.410,1.0),(-.375,.82),(-.340,.72))],lambda j,i,p:ORD if j<2 else OR,(1,1))
    tip=[V((l*sin(a),0,l*cos(a))) for a,l,_ in toes];rim=[]
    for k in range(3):
        if k:rim+=[(tip[k-1].lerp(tip[k],t))*(1-.09*sin(pi*t)) for t in(.25,.5,.75)]
        rim.append(tip[k])
    edge=[V((-.070,0,.020))]+rim+[V((.070,0,.020))]
    for y0,y1,c in((-.449,-.449,ORD),(-.372,-.424,OR)):
        m.loft([[(p.x*q,y0+(y1-y0)*q,p.z*q) for p in edge] for q in(.12,.5,.8,1)],lambda j,i,p,c=c:mx(c,ORL,.35*j/3) if c==OR else c,(0,0),closed=False)
    m.loft([[(p.x,y,p.z) for p in edge] for y in(-.449,-.424)],ORD,(0,0),closed=False)
    for a,l,r in toes:
        d=V((sin(a),0,cos(a)));m.tube(smooth([d*.02+V((0,-.390,0)),d*l*.45+V((0,-.398,0)),d*l*.80+V((0,-.420,0)),d*l+V((0,-.432,0))],3),lambda t,r=r:r*(.92-.42*t),lambda j,i,p:mx(OR,ORL,max(0,min(1,(p[1]+.42)*14))),14,.8)
        m.tube([d*(l-.004)+V((0,-.428,0)),d*(l+.022)+V((0,-.430,0)),d*(l+.040)+V((0,-.444,0))],lambda t:.0125*(1-.8*t),(70,52,48),9)
    # Riemen mit Kupferschnalle
    B.ring(m,-.318,.0095,LEA,.006,54,8,1.7);B.patch(m,0,-.318,.044,.042,COPPER,.009,.35,off=.012,n=18);B.patch(m,0,-.318,.024,.022,LEAD,.003,.4,off=.020,n=14)
    m.tube([B.at(-.10,-.318,.0245),B.at(.12,-.318,.0245)],.0028,BRASS,6)
    fur(m,ring_of(B,-.392,-.004,22),.022,seed=42,lay=(0,-.35,0))
    return finish(m,8)
def pack():
    """Rucksack: Heizkessel mit Bullauge, gerollte Decke, Funkantenne, Schultergurte"""
    m=Mo("harness2");z=-.258;B=coat()
    m.rbox((0,.265,z-.100),(.335,.40,.17),.034,TEAL,5);m.rbox((0,.265,z-.028),(.38,.44,.05),.016,COPPERD,4)
    m.rbox((0,.055,z-.100),(.37,.052,.19),.016,COPPER,4);m.rbox((0,.473,z-.100),(.345,.044,.182),.015,COPPER,4)
    for y in(.150,.408):m.rbox((0,y,z-.100),(.345,.016,.180),.006,BRASS,3)
    for x in(-1,1):
        for y in(.150,.408):m.ell((x*.130,y,z-.191),(.0065,.0065,.0045),CREAM,9,5)
        for y in(.055,.473):m.ell((x*.150,y,z-.194),(.0070,.0070,.0050),BRASS,9,5)
    porthole(m,(0,.292,z-.186),(0,.05,-1),.083,8)
    m.rbox((0,.105,z-.186),(.212,.050,.012),.005,DARK,3)
    for k in range(3):m.tube([(-.100,.091+k*.014,z-.193),(.100,.091+k*.014,z-.193)],.0042,BRASS,7)
    for s in(-1,1):
        # Luftflaschen mit Ventil und Schlauch
        x,c=s*.215,z-.100
        m.lathe((x,0,c),(0,1,0),[(.100,.016),(.106,.034),(.122,.045),(.150,.046)],BRASS,22);m.lathe((x,0,c),(0,1,0),[(.150,.045),(.330,.045)],CREAM,22)
        m.lathe((x,0,c),(0,1,0),[(.322,.0465),(.345,.044),(.362,.030),(.370,.013),(.386,.012)],COPPER,22);m.ell((x,.392,c),(.016,.009,.016),BRASS,12,6)
        for y in(.185,.285):m.torus((x,y,c),(0,1,0),.0455,.0058,COPPERD,26,8,1.5)
        m.tube(smooth([(x,.392,c),(s*.206,.424,c),(s*.180,.440,c),(s*.155,.430,c)],4),.0065,DARK,8)
        # Schultergurt: ueber die Schulter, vorne am Guertel befestigt. Vorn folgt er dem Parka
        a_=lambda x,y:min((abs(B.at(a,y,.016)[0]-x),a) for a in(i*.01 for i in range(140)))[1]
        F=[B.at(s*a_(x,y),y,.017) for x,y in((.176,.480),(.178,.420),(.174,.350),(.170,.280),(.166,.210),(.166,.150))]
        path=smooth([(s*.150,.440,z-.012),(s*.158,.530,-.185),(s*.168,.574,-.090),(s*.176,.556,.040)]+F,3)
        ribbon(m,path,.0265,LEA,(0,.1,-1),.26)
        for q in(-1,1):m.tube([p+V((q*.0185,0,0))+((p-V((p.x,.25,-.02))).normalized()*.0062) for p in path],.0017,mx(LEA,CREAM,.45),5)
        c_=V(F[3]);m.rbox(c_+V((0,.004,.008)),(.068,.040,.014),.005,BRASS,3);m.rbox(c_+V((0,.004,.014)),(.044,.018,.010),.003,LEAD,3)
    # Decke obenauf, mit Webstreifen und zwei Riemen
    y,c=.545,z-.110;cols=(RED,CREAM,OCHRE,RED,CREAM,OCHRE)
    for k in range(6):
        a=-.21+k*.07;m.lathe((a,y,c),(1,0,0),[(0,.0595),(.006,.0625),(.035,.0635),(.064,.0625),(.070,.0595)],cols[k],30)
        if k:m.torus((a,y,c),(1,0,0),.0600,.0022,mx(cols[k],LEAD,.55),30,6)
    for s in(-1,1):
        m.lathe((s*.21,y,c),(s,0,0),[(0,.0595),(.004,.052),(.004,.0005)],mx(cols[0 if s<0 else 5],LEAD,.25),30)
        m.tube([(s*(.2155),y+(.008+.044*t)*cos(t*13),c+(.008+.044*t)*sin(t*13)) for t in(i/34 for i in range(35))],.0030,CREAM,5)
        m.torus((s*.110,y,c),(1,0,0),.0655,.0055,LEA,30,8,2.0);m.rbox((s*.110,y+.022,c-.069),(.028,.026,.010),.004,BRASS,3)
    # kurze Antenne mit Fuss
    m.lathe((.150,.490,z-.160),(0,1,0),[(0,.018),(.012,.018),(.018,.010),(.034,.009)],BRASS,14)
    m.tube([(.150,.51,z-.160),(.153,.60,z-.169),(.158,.70,z-.180)],lambda t:.0085-.0040*t,COPPER,8)
    for t in(.35,.65):m.ell((.150+.008*t,.51+.19*t,z-.160-.020*t),(.0105,.006,.0105),BRASS,10,5)
    m.ell((.158,.715,z-.180),(.018,.018,.018),CYAN,16,10)
    return finish(m,9,.04)
