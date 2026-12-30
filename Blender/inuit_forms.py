"""Der Inuit: Funker und Mechaniker am Iglu, gebaut mit dem Formenbaukasten der Spielfigur (hero_forms.py).

Aufruf ueber build_structures.py, die Modelle liegen in StructureModels.bytes. Erscheinung wie bisher: blauer Parka
mit Pelzkragen und Webborte, Kamik-Stiefel, Schneebrille mit Sehschlitz auf der Kapuze, beheizter Rucksack.
Drehpunkte und Masse passen zu DrawInuit (Fernlicht.PersonRendering.cs), DrawInuitLegs (Fernlicht.IglooRoom.cs) und
DrawCaptive (Fernlicht.InuitCell.cs): Oberarm .297, Unterarm .285 bis zur Faust, Oberschenkel .413, Sohle bei -.45.
panicMask und panicMouth liegen vor dem Gesicht, deshalb darf es an Augen und Mund nicht weiter vorstehen.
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
    B=Body([(-.262,.283,.223,.223,0,0),(-.18,.280,.222,.222,0,0),(-.08,.270,.214,.214,0,0),(.06,.260,.204,.204,0,0),(.20,.264,.203,.203,0,0),
            (.34,.270,.198,.198,0,0),(.46,.254,.180,.186,0,-.004),(.55,.202,.150,.166,0,-.008),(.62,.135,.117,.135,0,-.010)],.90)
    B.puff,B.crease=.8,.0045
    return B
def body():
    m=Mo("body2");B=coat()
    # Schoss, Webborte zwischen zwei ockerfarbenen Litzen, Leib, helle Schulterpasse
    B.wrap(m,-.262,-.180,PARKAD,.005,0,84,5,(1,0))
    braid(m,B,-.178,-.094,18,RED,CREAM,.004,96)
    for y in(-.180,-.092):B.ring(m,y,.0095,OCHRE,.005,84,7)
    B.wrap(m,-.092,.105,lambda j,i,p:mx(PARKAD,PARKA,min(1,(p[1]+.10)/.16)),.008,0,84,9)
    for a,b in((.125,.235),(.235,.348),(.348,.462)):B.wrap(m,a,b,lambda j,i,p:mx(PARKA,PARKAD,.22 if j in(0,7) else 0),.010,0,84,7,sharp=.45)
    B.wrap(m,.462,.622,lambda j,i,p:PARKAL,.012,.001,84,9,(0,1),sharp=.45)
    B.ring(m,.462,.0055,OCHRE,.003,84)
    fur(m,ring_of(B,-.246,.014,34),.034,seed=11,lay=(0,-.35,0))
    # Blende mit Knebelverschluessen
    strip(m,B,.078,-.045,.462,.0185,PARKAL)
    for s in(-1,1):B.line(m,[(s*.115,-.035),(s*.115,.205),(s*.120,.45)],.0020,mx(PARKAL,CREAM,.35),.0200,6,5)
    for y in(.015,.205,.300,.395):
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
    # Gesicht
    n=52;R=[1,.985,.955,.91,.85,.77,.68,.59,.50,.41,.32,.23,.14,.06,.004]
    def tint(j,i,p):
        x,y,z=p;b=exp(-((abs(x)-.116)**2/.0014+(y+.062)**2/.0009));c=mx(SKIN,WARM,.30*max(0,min(1,(-.07-y)/.10)))
        c=mx(c,(212,104,86),(.45 if sad else .95)*b);c=mx(c,(140,86,64),.45*exp(-((abs(x)-.078)**2/.0016+(y-.022)**2/.0016)))
        if hungry:  # fahl, Schatten in den hohlen Wangen und unter den Augen
            g=lambda cx,cy,sx,sy:exp(-((abs(x)-cx)/sx)**2-((y-cy)/sy)**2)
            c=mx(mx(SKIN,(186,146,112),.45),(104,60,48),min(.85,.80*g(.124,-.094,.030,.044)+.55*g(.078,-.022,.040,.016)+.35*g(.078,.026,.044,.034)))
        return mx(c,(120,74,56),.55*max(0,min(1,(hypot(x/FX,(y-FC)/FY)-.80)/.2)))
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
    ex,ey,rx=.079,.021,.0350;U,D=(.0270,.0270) if sad else (.0060,.0250) if hungry else (.0385,.0290);FOLD=(122,76,58)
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
        stroke(N_(hi,.0050),lambda t:(.0078 if sad else .0056)*(.55+.45*sin(pi*t)),mx(SKIN,WARM,.35),.0058,.75)
        stroke(N_(hi,.0135 if sad else .0110),lambda t:.0018*sin(pi*t)+.0004,FOLD,.0020)
        stroke(N_(hi,0),lambda t:.0024+.0022*sin(pi*t**.8),HAIR,.0092)
        stroke(N_(lo,-.0014),lambda t:.0008+.0012*sin(pi*t),mx(SKIN,HAIR,.35),.0055)
        if hungry:
            # schweres Oberlid bis ueber die halbe Iris, Lidfalte darueber, Traenensack
            top=lambda x:ey+.0360*bow(x)-tip*out(x)
            grid(X,lambda x:hi(x)-.0004,top,lambda u,v:.0010+.0135*sqrt(max(0,1-u*u))*sqrt(max(0,1-max(0,v*.5+.5)**2.4)),lambda j,i,p:mx((168,118,90),(128,80,62),j/6),6)
            stroke(N_(hi,-.0006),lambda t:.0030+.0026*sin(pi*t**.8),HAIR,.0135)
            stroke(N_(top,.0010),lambda t:.0026*sin(pi*t)+.0005,FOLD,.0022)
            for k in(0,1):stroke([(s*(ex-.030),ey-.032-.012*k),(s*(ex-.002),ey-.044-.013*k),(s*(ex+.030),ey-.036-.012*k)],lambda t:.0026*sin(pi*t)+.0003,(104,62,50),.0012)
            # Falte von der Nase am Mund vorbei, Kante des Jochbeins
            stroke([(s*.036,-.036),(s*.062,-.066),(s*.076,-.102),(s*.074,-.134)],lambda t:.0036*sin(pi*t)+.0006,(104,62,50),.0012)
            stroke([(s*.150,-.040),(s*.126,-.056),(s*.104,-.086)],lambda t:.0034*sin(pi*t)+.0004,(104,62,50),.0008)
        elif sad:
            # Falten unter den Augen, Traenen auf den Wangen
            for k in(0,1):stroke([(s*(ex-.028),ey-.036-.010*k),(s*ex,ey-.046-.011*k),(s*(ex+.026),ey-.044-.010*k)],lambda t:.0018*sin(pi*t)+.0003,FOLD,.0012)
            stroke([(s*.084,-.012),(s*.092,-.050),(s*.091,-.090),(s*.086,-.124)],lambda t:.0030+.0016*t,(158,205,226),.0010,.5)
            for x,y,r in((.084,-.030,.0085),(.093,-.075,.0110),(.086,-.128,.0100)):
                p=on(s*x,y,.003);m.ell(p,(r,r*1.25,r*.7),(166,226,250),14,9);m.ell(p+V((0,r*1.25,0)),(r*.55,r*.9,r*.45),(166,226,250),10,7)
        else:
            stroke([(s*(ex-.026),ey-.034),(s*ex,ey-.040),(s*(ex+.027),ey-.032)],lambda t:.0015*sin(pi*t)+.0003,FOLD,.0010)
            for dy,l in((.010,.017),(-.004,.016)):stroke([(s*(ex+rx+.006),ey+dy*.7),(s*(ex+rx+.006+l),ey+dy*1.7)],lambda t:.0018*(1-.8*t),FOLD,.0008,sm=3)
        # Brauen, etwas ergraut, aus einzelnen Haarstrichen
        P=smooth([(x,y,0) for x,y in (((.026,.118),(.062,.104),(.096,.082),(.126,.052)) if sad else ((.017,.120),(.044,.112),(.082,.082),(.128,.066)) if hungry else ((.036,.082),(.064,.099),(.096,.101),(.126,.080)))],4);L=len(P)-1
        m.tube([on(s*p.x,p.y,.004) for p in P],lambda t:.0122*(1-.62*t**2),(62,55,60),10,.55,up=(0,0,1))
        for k in range(1,L,1):
            p,q=P[k],P[min(L,k+2)];h=(-1)**k*.0035;m.tube([on(s*p.x,p.y+h-.002,.0085),on(s*(q.x+.003),q.y+h*1.5+.003,.0070)],lambda t:.0026*(1-.7*t),(104,96,99) if k%3==0 else (78,71,76),6)
        # Schlaefenhaar unter der Kapuze
        for k in range(3):m.tube(smooth([on(s*(.142+.014*k),.140-.012*k,.004),on(s*(.172+.007*k),.070-.006*k,.004),on(s*(.186+.003*k),.005-.012*k,.004)],3),lambda t:.0165*(1-.75*t),mx(HAIR,(70,62,72),.18*k),8)
    # Nase: Ruecken, runde Spitze, Fluegel (Hoehe, halbe Breite, Tiefe)
    NO=[(.034,.0100,.001),(.018,.0125,.006),(.004,.0180,.015),(-.008,.0240,.025),(-.020,.0275,.031),(-.031,.0275,.029),(-.041,.0220,.018),(-.047,.0120,.002)]
    m.loft([[tuple(on(w*(i/6-1),y,-.002)+V((0,0,h*(1-abs(i/6-1)**1.7)))) for i in range(13)] for y,w,h in NO[::-1]],lambda j,i,p:mx(SKIN,WARM,.60 if j<5 else .20),(0,0),closed=False)
    for s in(-1,1):m.ell(on(s*.0115,-.0405,0)+V((0,0,.0125)),(.0055,.0032,.0055),(92,48,40),8,5)
    # Mund
    LINE,LIP=(92,36,32),(166,88,72)
    if sad:  # weit offen, Mundwinkel nach unten
        dome(0,-.096,.047,.034,.0020,.0062,LIP,28);dome(0,-.097,.039,.0265,.0068,.0076,(66,20,22),26);dome(0,-.110,.024,.0105,.0080,.0100,(196,88,84),18)
        grid([.027*(i/5-1) for i in range(11)],lambda x:-.0835-.0025*abs(x)/.027,lambda x:-.0755-.0100*(x/.027)**2,lambda u,v:.0088,(236,228,210),2)
        for s in(-1,1):stroke([(s*.040,-.082),(s*.055,-.100),(s*.062,-.122)],lambda t:.0030*sin(pi*t)+.0008,FOLD,.0020)
        for y,w in((.128,.040),(.146,.030)):stroke([(-w,y-.007),(-w*.4,y+.002),(0,y-.004),(w*.4,y+.002),(w,y-.007)],lambda t:.0020*sin(pi*t)+.0004,FOLD,.0010)
        for s in(-1,1):stroke([(s*.010,.100),(s*.007,.084),(s*.011,.070)],lambda t:.0020*sin(pi*t)+.0004,FOLD,.0010)
    elif hungry:  # leicht offen, Mundwinkel haengen, Zungenspitze liegt auf der Unterlippe
        MW=.050;X=[MW*(i/9-1) for i in range(19)];q=lambda x:min(1,abs(x)/MW)
        up_=lambda x:-.0790-.0310*q(x)**1.9;lo_=lambda x:-.1090-.0010*q(x)**2;lo_=lambda x,l=lo_:min(up_(x),l(x))
        grid(X,lo_,up_,lambda u,v:.0040,(58,18,20),4)
        grid([.030*(i/5-1) for i in range(11)],lambda x:up_(x)-.0060,lambda x:up_(x)+.0005,lambda u,v:.0056,(226,216,196),2)
        stroke([(x,up_(x)+.0020) for x in X[::2]],lambda t:.0026+.0036*sin(pi*t),mx(SKIN,LIP,.75),.0042,sm=2)
        stroke([(x,lo_(x)-.0020) for x in X[::2]],lambda t:.0024+.0050*sin(pi*t),LIP,.0042,sm=2)
        dome(.007,-.1090,.0190,.0155,.0085,.0150,(214,92,92),22);stroke([(.007,-.099),(.007,-.108),(.0072,-.116)],lambda t:.0016*(1-.6*t),(160,54,60),.0150,sm=3)
        for s in(-1,1):stroke([(s*.049,-.106),(s*.058,-.118),(s*.061,-.134)],lambda t:.0034*sin(pi*t)+.0008,(104,62,50),.0020)
        # Stirn: Querfalten steigen zur Mitte, zwei tiefe Falten zwischen den Brauen
        for y,w in((.136,.050),(.154,.036)):stroke([(-w,y-.012),(-w*.4,y),(0,y+.003),(w*.4,y),(w,y-.012)],lambda t:.0026*sin(pi*t)+.0004,(104,62,50),.0010)
        for s in(-1,1):stroke([(s*.006,.112),(s*.004,.092),(s*.010,.070)],lambda t:.0030*sin(pi*t)+.0004,(104,62,50),.0010)
    else:
        MW=.058;mid=lambda x:-.103+.021*(abs(x)/MW)**1.7;X=[MW*(i/9-1) for i in range(19)]
        grid(X,mid,lambda x:mid(x)+.0070*(1-abs(x/MW)**1.5)*(1-.25*exp(-(x/.009)**2)),lambda u,v:.0006+.0034*(1-u*u)*(1-(v*.5+.1)**2),mx(SKIN,LIP,.75),3)
        grid(X,lambda x:mid(x)-.0105*(1-(x/MW)**2)**.8,mid,lambda u,v:.0006+.0048*(1-u*u)*(1-v*v*.8),LIP,4)
        stroke([(x,mid(x)) for x in X[::2]],lambda t:.0016+.0020*sin(pi*t),LINE,.0036,sm=2)
        for s in(-1,1):stroke([(s*.059,-.075),(s*.064,-.082),(s*.063,-.090)],lambda t:.0020*sin(pi*t)+.0004,FOLD,.0010,sm=3)
    # Kinnbart in Grau
    dome(0,-.166,.045,.034,.004,.017,(76,69,71),24)
    for row,(y,w,c) in enumerate(((-.146,.044,(76,69,71)),(-.158,.038,(112,105,105)),(-.170,.026,(94,87,88)))):
        for k in range(7-row):
            u=2*k/(6-row)-1;x=u*w;p=on(x,y-.004*(1-u*u),.007+.004*row);l=.034+.008*(1-u*u)
            m.tube([p,p+V((-x*.10,-l*.5,.008)),p+V((-x*.35,-l,.001))],lambda t:.0095*(1-.80*t**1.6),mx(c,(140,133,132),.25*((k+row)%2)),8)
    # Haaransatz
    for i in range(9):
        x=-.128+i*.030;d=.012 if i%2 else 0
        m.tube(smooth([on(x,.192-abs(x)*.25,.004),on(x+.010,.158-d-abs(x)*.12,.013),on(x+.028,.126-d*.6-abs(x)*.10,.003)],3),lambda t:.0205*(1-.85*t**1.4),mx(HAIR,(74,66,78),.30*(i%3==1)),8)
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
def head_sad():return head("head2Sad",True)
def head_hungry():return head("head2Hungry",hungry=True)


# --- Glieder ---
def upper():
    m=Mo("upper2");B=Body([(-.34,.080,.082,.082,0,0),(-.27,.095,.097,.097,0,0),(-.16,.104,.106,.106,0,0),(-.05,.103,.107,.107,0,0),(.02,.092,.096,.096,0,0),(.06,.070,.074,.074,0,0),(.088,.036,.040,.040,0,0)])
    B.puff,B.crease=.85,.006
    B.wrap(m,-.34,-.245,mx(PARKA,PARKAD,.4),.006,0,54,6,(1,0));B.wrap(m,-.245,-.146,PARKA,.007,0,54,6)
    braid(m,B,-.144,-.076,10,RED,CREAM,.002,60)
    for y in(-.146,-.074):B.ring(m,y,.0080,OCHRE,.004,54)
    B.wrap(m,-.074,.088,lambda j,i,p:PARKAL,.009,0,54,10,(0,1),sharp=.4)
    return finish(m,5)
def fore():
    m=Mo("fore2");B=Body([(-.215,.078,.078,.078,0,0),(-.14,.087,.089,.089,0,0),(-.05,.087,.089,.089,0,0),(.03,.080,.082,.082,0,0),(.062,.058,.060,.060,0,0),(.078,.034,.034,.034,0,0)])
    B.puff,B.crease=.85,.006
    B.wrap(m,-.215,-.125,mx(PARKA,PARKAD,.4),.006,0,52,6,(1,0));B.wrap(m,-.125,-.035,PARKA,.007,0,52,6);B.wrap(m,-.035,.078,mx(PARKA,PARKAD,.4),.006,0,52,6,(0,1),sharp=.4)
    # Faeustling aus Leder: locker geschlossen, Daumen vorn, Naht rundum, Kupferspange am Bund
    G=Body([(-.366,.020,.026,.022,0,.016),(-.358,.040,.052,.042,0,.015),(-.338,.055,.070,.058,0,.013),(-.300,.063,.078,.068,0,.011),(-.262,.062,.072,.066,0,.008),(-.225,.056,.062,.060,0,.004),(-.200,.056,.060,.060,0,.002)],.92)
    G.crease=.004;G.wrap(m,-.366,-.200,lambda j,i,p:mx(MITT,MITTD,.45*max(0,min(1,(-.325-p[1])*22))),.002,0,56,12,(1,0))
    for a in(pi/2,-pi/2):G.line(m,[(a,-.245),(a,-.300),(a,-.350)],.0024,MITTD,.003,6)
    for k in range(3):
        a=-.55-.42*k;G.line(m,[(a-.75,-.318),(a-.75,-.352)],.0022,MITTD,.002,6)
    T_=smooth([(0,-.236,.044),(0,-.262,.074),(0,-.290,.090),(0,-.318,.094)],4)
    m.tube(T_,lambda t:.0255*(1-.18*t),MITT,13);m.ell(T_[-1],(.0208,.0208,.0208),MITT,14,9);m.tube([p+V((0,.004+.008*i/12,.0240*(1-.18*i/12))) for i,p in enumerate(T_)],.0020,MITTD,5)
    G.ring(m,-.234,.0085,COPPER,.004,52,8,1.3);G.patch(m,.0,-.234,.026,.026,BRASS,.008,.4,off=.010,n=16)
    fur(m,ring_of(B,-.200,.004,18),.026,seed=31,lay=(0,-.3,0))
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
    # Fuss: weiches Oberleder mit gekraeuselter Spitze
    K=[(-.108,.030,.020,-.398),(-.098,.062,.040,-.388),(-.07,.086,.056,-.376),(-.02,.099,.066,-.368),(.05,.105,.070,-.366),(.11,.106,.064,-.374),(.17,.097,.050,-.388),(.215,.072,.034,-.400),(.236,.036,.016,-.410)]
    P=lambda v:math.copysign(abs(v)**.88,v);Z=[-.108,-.103,-.092,-.07,-.04,0,.04,.08,.12,.155,.185,.207,.222,.232,.236]
    def vamp(a,z,o=0):
        w,h,y=cr(K,z);return (P(sin(a))*(w+o),max(-.432,y+P(cos(a))*(h+o)),z+o*.4*(z-.06)/.17)
    m.loft([[vamp(tau*i/26,z) for i in range(26)] for z in Z],lambda j,i,p:mx(BOOTD,BOOT,max(0,min(1,(p[1]+.42)*11))))
    toe=smooth([vamp(a,z,.001) for a,z in((-1.18,.035),(-1.02,.105),(-.70,.160),(0,.186),(.70,.160),(1.02,.105),(1.18,.035))],4);m.tube(toe,.0042,BOOTD,7)
    for i in range(3,len(toe)-3,2):
        p=toe[i];d=V((p.x*.9,0,p.z-.075)).normalized();m.tube([p+V((0,.001,0)),p+d*.011+V((0,-.0035,0)),p+d*.021+V((0,-.013,0))],lambda t:.0040*(1-.5*t),mx(BOOT,BOOTD,.45),6)
    # Sohle mit Rillen
    S=[(-.120,.030),(-.108,.064),(-.05,.100),(.08,.114),(.17,.106),(.222,.080),(.248,.034)];side=[-.120,-.114,-.10,-.075,-.045,0,.05,.10,.15,.19,.22,.238,.248]
    line=[(cr(S,z)[0],z) for z in side]+[(-cr(S,z)[0],z) for z in side[::-1]]
    m.loft([[(x*q,y,.064+(z-.064)*q) for x,z in line] for y,q in((-.450,.965),(-.444,.995),(-.436,1),(-.433,.985),(-.430,1),(-.420,1),(-.415,.97))],lambda j,i,p:LEAD if j in(0,3) else LEA)
    # Riemen mit Kupferschnalle
    B.ring(m,-.318,.0095,LEA,.006,54,8,1.7);B.patch(m,0,-.318,.044,.042,COPPER,.009,.35,off=.012,n=18);B.patch(m,0,-.318,.024,.022,LEAD,.003,.4,off=.020,n=14)
    m.tube([B.at(-.10,-.318,.0245),B.at(.12,-.318,.0245)],.0028,BRASS,6)
    for s in(-1,1):ribbon(m,smooth([B.at(s*1.25,-.318,.008),vamp(s*1.05,.018,.004),vamp(s*1.45,.052,.004)],4),.0095,LEA,(s,.5,0),.35)
    return finish(m,8)
def pack():
    """Rucksack: Heizkessel mit Bullauge, gerollte Decke, Funkantenne, Schultergurte"""
    m=Mo("harness2");z=-.225;B=coat()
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
