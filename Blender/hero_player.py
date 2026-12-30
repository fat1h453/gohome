"""Spielfigur: Raumanzug, Winteranzug, Gesichter, Frisuren und Rueckengeraet. Aufruf ueber build_heroes.py.

Gelenke und Masse passen zu Player/Fernlicht.BodyMotion.cs und Fernlicht.Footwork.cs. Namen: Modell + Geschlecht
(0 Mann, 1 Frau) + Anzug, angehaengtes L = linke Seite (x negativ). Alphawerte: 41 Haut, 82 Haar, 120 Lack des
Rueckengeraets, 100 bis 107 LEDs am Guertel (Player/Fernlicht.Outfit.cs). LENS ersetzt der Shader durch die HP-Anzeige.
"""
from hero_forms import *

SK=(248,248,248,41);HA=(246,246,246,82);HB=(206,206,206,82);PK=(232,232,232,120);PKD=(150,150,156,120)
RUST=(204,88,38);RUSTD=(158,62,32);CREAM=(236,218,180);MUST=(226,162,54);BROWN=(98,54,38);TEAL=(38,122,124);TEALD=(24,80,86)
PANT=(164,74,40);PANTD=(124,54,32);LEA=(112,66,44);LEAD=(74,42,32);BRASS=(232,172,74);BRASSD=(156,106,46);STEEL=(150,158,164);IRON=(44,46,58);SOOT=(24,25,32);LENS=(9,219,250)
PINK=(222,42,138);PINKD=(164,24,100);SOLE=(214,208,196);WHT=(252,248,238);COP=(208,110,58);COPD=(140,68,40);BAND=(240,232,214)
def fr(a,s,n,amp,seed=0):
    return amp*(sin(a*n+seed)+.6*sin(a*(n*2+1)+seed*2.3))
def shape_torso(g):
    """Mann: breite Schultern, Brustkorb, gerade Huefte. Frau: schmale Schultern, Taille, Huefte und Bueste."""
    if g:
        B=Body([(-.150,.06,.05,.05,0,0),(-.135,.112,.082,.088,0,0),(-.09,.172,.112,.128,0,0),(-.03,.206,.134,.156,0,0),(.03,.196,.134,.150,0,0),(.09,.166,.126,.130,0,0),(.13,.154,.122,.122,0,0),(.18,.162,.126,.126,0,0),
            (.26,.186,.138,.140,0,0),(.34,.200,.146,.146,0,0),(.40,.204,.138,.144,0,0),(.445,.184,.118,.130,0,0),(.488,.134,.094,.106,0,-.004),(.53,.090,.080,.090,0,-.006),(.60,.08,.07,.08,0,-.006)],.92)
        B.bump=lambda a,y:.046*exp(-((abs(a)-.50)/.33)**2-((y-.335)/(.050 if y<.335 else .072))**2)
        return B,1.06
    B=Body([(-.150,.06,.05,.05,0,0),(-.135,.105,.082,.085,0,0),(-.09,.152,.114,.120,0,0),(-.02,.182,.138,.146,0,0),(.06,.180,.142,.146,0,0),(.13,.186,.146,.146,0,0),
            (.22,.214,.156,.156,0,0),(.30,.240,.166,.166,0,0),(.37,.256,.168,.170,0,0),(.412,.254,.156,.164,0,0),(.452,.226,.134,.148,0,0),(.490,.172,.112,.126,0,-.004),(.53,.112,.096,.106,0,-.006),(.60,.10,.09,.095,0,-.006)],.80)
    B.bump=lambda a,y:.013*exp(-((abs(a)-.52)/.42)**4-((y-.375)/.055)**4)
    return B,1
def led(m,B,a,y,off,num,c,broken=False):
    m.ell(B.at(a,y,off),(.0125,.0125,.010),SOOT if broken else (*c,100+num),12,8)
    if broken:
        for k,t in((-1,MUST),(1,TEAL)):m.tube([B.at(a,y,off),B.at(a+.03*k,y-.010,off+.016),B.at(a+.05*k,y-.034-.006*k,off+.006)],.0022,t,6)
# --- Zustand: NEW = fabrikneu fuer den Figureneditor (Namen mit n_), sonst nach der Bruchlandung
NEW=False
DIRT=(104,74,46);INKY=(38,32,34)
def Mn(name):return Mo(("n_" if NEW else "")+name)
def grime(m,amt=.5,seed=0,low=None,tone=DIRT):
    """Schmutz in Flecken, nach unten dichter. low = (Hoehe ohne, Hoehe mit vollem Saum)"""
    if NEW:return m
    for i,(p,c) in enumerate(zip(m.v,m.c)):
        if len(c)>3 and c[3]!=255 or c[:3]==LENS:continue
        n=noise.noise(V(p)*13+V((seed*7.3,seed,3)))+.5*noise.noise(V(p)*31+V((seed,5,1)));k=max(0,n-.02)*1.5
        if low:k+=max(0,min(1,(p[1]-low[0])/(low[1]-low[0])))**2*.55*(1+n)
        m.c[i]=mx(c,tone,min(.72,k*amt))
    return m
def gash(m,B,off,a,y,w,h,seed,tl,edge,fill,down=(244,214,140)):
    """Loch im Stoff: dunkler Spalt, aufgebogene Zacken, auf Wunsch hervorquellende Daunen"""
    rng=random.Random(seed);n=11;P=[]
    for i in range(n):
        t=tau*i/n;r=(1 if i%2 else .62)*rng.uniform(.85,1.1);x,z=cos(t)*w/2*r,sin(t)*h/2*r;P.append((x*cos(tl)-z*sin(tl),x*sin(tl)+z*cos(tl)))
    rx=cr(B.k,y)[0];at=lambda p,q,o:B.at(a+p[0]*q/rx,y+p[1]*q,off+o)
    m.loft([[at(p,q,o) for p in P] for q,o in((1.05,-.004),(1,.004),(.5,.004),(.02,.004))],fill)
    for i in range(n):
        p,q=P[i],P[(i+1)%n];c=((p[0]+q[0])/2,(p[1]+q[1])/2);b=len(m.v);m.v+=[at(p,1,.004),at(q,1,.004),at(c,1.34 if i%2 else .62,rng.uniform(.010,.020))];m.c+=[edge[i%len(edge)]]*3;m.f.append((b,b+1,b+2))
    if down:
        for i in range(5):
            t,d=rng.uniform(0,tau),rng.uniform(0,.30);r=rng.uniform(.009,.014);m.ell(at((cos(t)*w*d,sin(t)*h*d),1,.007),(r,r*.85,r),down,9,6)
def rags(m,B,y,off,n,l,cols,seed,a0=0,a1=tau):
    """Fetzen und Faeden, die von einem Saum haengen"""
    rng=random.Random(seed)
    for i in range(n):
        a=a0+(a1-a0)*(i+rng.uniform(-.3,.3))/n;w=(a1-a0)/n*rng.uniform(.35,.85);L=l*rng.uniform(.35,1.25);b=len(m.v)
        m.v+=[B.at(a-w,y+.006,off),B.at(a+w,y+.006,off),B.at(a+w*rng.uniform(.1,.7),y-L*.6,off+rng.uniform(.002,.012)),B.at(a+w*rng.uniform(-.6,.3),y-L,off+rng.uniform(.0,.012))];m.c+=[cols[i%len(cols)]]*4;m.f.append((b,b+1,b+2,b+3))
        if i%3==0:m.tube([B.at(a+w,y,off+.002),B.at(a+w*1.2,y-L*.8,off+.008),B.at(a+w*.7,y-L*1.5,off+.004)],.0013,FURC,5)
def tape(m,B,a,y,w,off,turn=.2):
    B.patch(m,a,y,w,.024,(150,154,158),.004,.25,turn,off=off,n=18);B.patch(m,a,y,w*.30,.025,(176,180,182),.005,.25,turn,off=off,n=12)
def decal(m,T_,at,n,pts,col,lift):
    """Flacher Umriss, senkrecht auf die Oberflaeche geworfen. pts = (rechts, hoch) in Metern"""
    n=V(n).normalized();up=V((0,1,0));up=(up-n*up.dot(n)).normalized();r=up.cross(n);out=[];deep=[]
    for x,y in pts:
        h=T_.ray_cast(V(at)+n*.2+r*x+up*y,-n)
        if not h[0]:return
        out.append(tuple(h[0]+n*lift));deep.append(h[3])
    if max(deep)-min(deep)>max(.022,.60*max(hypot(x,y) for x,y in pts)):return  # reicht ueber eine Kante hinaus
    b=len(m.v);m.v+=out;m.c+=[col]*len(out);m.f.append(tuple(range(b,b+len(out))))
def scrape(m,T_,at,n,l,w,tl,col,lift=.0016):
    c,d=cos(tl),sin(tl);decal(m,T_,at,n,[(a*l*c-b*w*d,a*l*d+b*w*c) for a,b in((-.5,0),(-.15,-.5),(.2,-.32),(.5,0),(.1,.42),(-.2,.5))],col,lift)
def splat(m,T_,at,n,r,seed,col,lift=.0014,rim=None,sq=1.2,k=11):
    rng=random.Random(seed);P=[(r*sq*q*cos(tau*i/k),r*q*sin(tau*i/k)) for i,q in((i,rng.uniform(.55,1.1)) for i in range(k))]
    if rim:decal(m,T_,at,n,P,rim,lift);P=[(x*.72,y*.72) for x,y in P];lift+=.0007
    decal(m,T_,at,n,P,col,lift)
RED,AMB,GRN=(214,44,30),(226,140,40),(70,176,84)
def belt(m,B,tone,dark,off,y=.065):
    B.wrap(m,y-.029,y+.029,lambda j,i,p:tone if 0<j<6 else dark,.010,off,72,6,sharp=.25)
    B.patch(m,0,y,.112,.066,STEEL,.013,.35,off=off+.008);B.patch(m,0,y,.092,.048,SOOT,.004,.4,off=off+.020)
    for s,n,c in((-1,0,RED),(1,1,AMB)):led(m,B,s*.16,y,off+.026,n,c)
    if NEW:B.patch(m,0,y,.022,.022,TEAL,.004,.5,off=off+.024,n=14)
    else:m.tube([B.at(0,y+.015,off+.026),B.at(.025,y+.004,off+.026),B.at(-.025,y-.004,off+.026),B.at(0,y-.015,off+.026)],.0022,WHT,6)
    for a,n,c,b in((-.62,2,GRN,0),(.62,3,RED,1),(-1.05,4,AMB,1),(1.05,5,GRN,0),(-1.95,6,RED,0),(1.95,7,AMB,0)):
        B.patch(m,a,y,.036,.036,BRASSD,.006,1,off=off+.009,n=16);led(m,B,a,y,off+.016,n,c,b and not NEW)
    for s in(-1,1):
        B.patch(m,s*1.45,y-.015,.058,.074,tone,.024,.4,off=off+.004);B.patch(m,s*1.45,y+.009,.062,.030,dark,.027,.4,off=off+.004);m.ell(B.at(s*1.45,y-.001,off+.034),(.006,.006,.005),BRASS,10,6)
def neck(m,g):
    c=1 if g else 1.36;m.lathe((0,.490,-.012),(0,1,0),[(0,.092*c),(.03,.070*c),(.06,.0600*c),(.10,.0580*c),(.17,.062*c),(.20,.062*c)],SK,30)
    if not g:m.ell((0,.585,.064),(.014,.016,.012),SK,10,7)
def torso(g):
    m=Mn("jacket%d0"%g);B,_=shape_torso(g)
    # Hose oben, Bund
    B.wrap(m,-.150,.050,lambda j,i,p:mx(PANT,PANTD,max(0,-p[1]*3)),.006,0,72,12,(1,0),sharp=.4)
    B.line(m,[(0,.03),(0,-.06),(0,-.115)],.004,PANTD,.007)
    # Bauch: weiche Querwuelste wie ein Druckanzug
    ys=[.092,.128,.164,.200]
    for a,b in zip(ys,ys[1:]):B.wrap(m,a,b,mx(RUST,RUSTD,.25),.012,0,72,6)
    B.wrap(m,.200,.232,BROWN,.010,.001,72,5);B.wrap(m,.232,.262,CREAM,.012,.002,72,5);B.wrap(m,.262,.292,MUST,.012,.002,72,5)
    B.wrap(m,.292,.415,lambda j,i,p:mx(RUST,RUSTD,.12*(1-j/12)),.011,.001,72,12,sharp=.35)
    # helle Schulterpasse, gesteppt
    B.wrap(m,.415,.530,lambda j,i,p:CREAM,.016,.002,72,14,sharp=.45,fold=lambda a,t:-.0035*abs(cos(a*6))**14)
    B.ring(m,.415,.0045,BROWN,.004,72)
    # Reissverschluss
    B.line(m,[(0,.10),(0,.28)],.0075,LEAD,.013,8,3,flat=.6)
    for k in range(10):B.patch(m,0,.106+k*.018,.017,.007,BRASS,.004,.5,off=.016,n=10)
    B.patch(m,0,.285,.022,.03,BRASS,.008,.5,off=.016,n=12)
    # Halsring des Raumhelms, darin weicher Kragen
    c=.86 if g else 1;m.lathe((0,.506,-.004),(0,1,0),[(0,.158*c),(.016,.150*c),(.024,.138*c),(.036,.134*c),(.040,.122*c),(.034,.108*c),(.0,.100*c)],CREAM,44)
    m.torus((0,.528,-.004),(0,1,0),.137*c,.0085,TEAL,56,8);m.torus((0,.541,-.004),(0,1,0),.128*c,.0050,BRASS,56,6)
    for k in range(8):
        a=tau*(k+.5)/8;m.ell((.145*c*sin(a),.528,-.004+.145*c*cos(a)),(.0055,.0055,.0055),BRASSD,8,5)
    neck(m,g)
    # Guertel mit Schloss, Lampen und Kabel
    belt(m,B,LEA,LEAD,.008)
    # Flicken und ein sauber gesetzter Riss
    if not NEW:
        B.patch(m,.62,.165,.066,.060,TEAL,.013,.35,.15,stitch=CREAM,off=.006)
        for a,y,w,h,sd,tl in((-.80,.180,.060,.085,21,.3),(2.3,.250,.080,.095,22,-.4),(-2.2,.140,.065,.060,23,.5)):gash(m,B,.006,a,y,w,h,sd,tl,(CREAM,RUST),(222,196,186,41),None)
        rags(m,B,.098,.010,16,.022,(RUST,RUSTD,CREAM),31,.5,2.6);rags(m,B,.098,.010,9,.020,(RUST,RUSTD),32,-2.4,-1.0)
    star=lambda t:.72+.34*cos(5*t)
    B.patch(m,-.66,.352,.062,.058,mx(MUST,WHT,.1),.007,1,.25,40,shape=star,off=.010)
    # Brusttasche mit Stift
    B.patch(m,.74,.352,.072,.064,mx(RUST,RUSTD,.45),.012,.35,off=.008);B.patch(m,.74,.374,.076,.022,CREAM,.016,.45,off=.008)
    m.tube([B.at(.68,.372,.022),B.at(.68,.402,.020)],.005,TEAL,8);m.ell(B.at(.68,.404,.020),(.006,.005,.006),BRASS,10,6)
    # Luftanschluss
    m.lathe(B.at(-.98,.31,.006),(-.75,0,.6),[(0,.024),(.010,.024),(.014,.018),(.022,.018),(.026,.012)],STEEL,20)
    return grime(m,.42,g+1,(.12,-.12))
def gauge():
    """Mitte der Linse = Ursprung, halbe Kante .040, siehe Island.shader"""
    m=Mo("chestCO2");m.m=T(0,0,-.022)
    m.rbox((0,0,-.016),(.122,.122,.030),.012,BRASS);m.rbox((0,0,-.004),(.102,.102,.020),.009,IRON)
    n=28;P=lambda v:math.copysign(abs(v)**.35,v)
    m.loft([[(.041*q*P(cos(tau*i/n)),.041*q*P(sin(tau*i/n)),z) for i in range(n)] for q,z in((1,.004),(.97,.008),(.7,.012),(.35,.0135),(.02,.014))],LENS)
    for x in(-1,1):
        for y in(-1,1):m.ell((x*.052,y*.052,.000),(.0045,.0045,.003),BRASSD,10,6)
    return m
def hand(m,s,col,cuff=None):
    """Hand unter dem Unterarm, Mitte bei y=-.31. s=1 rechts. Daumen vorn, Finger locker zur Hosennaht gebeugt."""
    C=lambda r,i,p:mx(col,(222,196,186,41) if col==SK else mx(col,SOOT,.3),max(0,min(1,(-.33-p[1])*9))*.35)
    k_=1.04 if WOMAN[0] else 1.17;m.m=T(0,-.262,0)@SC(k_)@T(0,.262,0);m.ell((0,-.300,.002),(.034,.052,.047),col,28,16,.88)
    for k in range(4):
        z=.036-.0235*k;L=(.92,1.05,1,.82)[k]
        P=[(.004*s,-.325,z*.94),(.006*s,-.350,z),(.002*s,-.350-.024*L,z),(-.013*s,-.352-.040*L,z*.98),(-.030*s,-.348-.044*L,z*.96)]
        m.tube(smooth(P,5),lambda t:.0142*(1-.10*t)*(1 if t<.93 else .72),C,12)
        m.ell(P[-1],(.0125,.0125,.0125),col,12,8)
    P=[(-.006*s,-.285,.034),(-.012*s,-.305,.056),(-.018*s,-.332,.062),(-.022*s,-.350,.058)]
    m.tube(smooth(P,5),lambda t:.0165*(1-.12*t),col,12);m.ell(P[-1],(.0145,.0145,.0145),col,12,8);m.m=Matrix.Identity(4)
WOMAN=[0]
def armb(g,k=1):
    WOMAN[0]=g
    q=.86 if g else 1.12
    return q
def upper_body(s,q):
    e=-.022*s if q<1 else 0;return Body([(-.33,.062*q,.062*q,.062*q,0,0),(-.29,.068*q,.068*q,.068*q,0,0),(-.20,.077*q,.080*q,.078*q,e*.2,0),(-.12,.081*q,.090*q,.084*q,e*.5,0),(-.02,.091*q,.098*q,.098*q,e,0),(.04,.080*q,.088*q,.088*q,e-.010*s,0),(.080,.045*q,.052*q,.052*q,e-.022*s,0),(.092,.008,.010,.010,e-.024*s,0)],.94)
def upper(s,g):
    m=Mn("newupper%d0%s"%(g,"L" if s<0 else ""));q=armb(g)
    B=upper_body(s,q)
    B.wrap(m,-.055,.098,CREAM,.010,.003,44,14,(0,1),sharp=.4,fold=lambda a,t:-.004*abs(cos(a*4))**14*(1-t))
    B.ring(m,-.055,.005,BROWN,.005,44)
    if s<0 or NEW:
        B.wrap(m,-.115,-.055,RUST,.012,.001,44,7);B.wrap(m,-.140,-.115,MUST,.011,.002,44,5);B.wrap(m,-.165,-.140,CREAM,.011,.002,44,5);B.wrap(m,-.190,-.165,BROWN,.010,.001,44,5)
        B.wrap(m,-.245,-.190,RUST,.011,.001,44,6);B.wrap(m,-.300,-.245,mx(RUST,RUSTD,.3),.012,.001,44,6);B.wrap(m,-.33,-.300,mx(RUST,RUSTD,.5),.004,0,44,4,(1,0))
        B.patch(m,1.5*s,-.02,.062,.062,TEAL,.008,1,off=.011);B.patch(m,1.5*s,-.02,.034,.034,MUST,.006,1,.3,30,shape=lambda t:.72+.34*cos(5*t),off=.018)
    else:
        B.wrap(m,-.33,-.09,SK,0,0,44,14,(1,0))
        jag=lambda a:.013*sin(a*3+.6)+.009*sin(a*7)
        B.wrap(m,-.135,-.055,RUST,.012,.003,60,8,edge0=jag)
        n=60;B2=[B.at(tau*i/n,-.135+jag(tau*i/n),.004) for i in range(n)];m.tube(B2,.0055,mx(CREAM,RUST,.25),8,closed=True)
        for y,c in((-.205,BAND),(-.222,BAND),(-.239,mx(BAND,LEA,.12))):B.ring(m,y,.0095,c,.001,44,8,1.05)
        B.patch(m,1.3,-.222,.030,.026,(214,70,60),.004,1,off=.009,shape=lambda t:max(.42,abs(cos(2*t))**.4),n=32)
    return grime(m,.40,3+s)
def broken_panel(m,A,c,shell,trim):
    r,o,u=A@V((1,0,0)),A@V((0,0,1)),V((0,1,0));rng=random.Random(5);w,h=.037,.036
    m.rbox(c,(.096,.136,.030),.008,shell,M=A);m.rbox(c+o*.004+u*.018,(.084,.082,.026),.004,trim,M=A);g=c+o*.0185+u*.018
    on=lambda p,l=0:tuple(g+r*p[0]+u*p[1]+o*l)
    def quad(P,col,l=0):b=len(m.v);m.v+=[on(p,l+(p[2] if len(p)>2 else 0)) for p in P];m.c+=[col]*len(P);m.f.append(tuple(range(b,b+len(P))))
    quad([(-w,-h),(w,-h),(w,h),(-w,h)],SOOT)
    # Der Einschlag sitzt oben, unten rechts fehlt eine Scherbe, dort haengen Kabel heraus
    hit=(-.009,.010);rim=[(-w,-h),(.002,-h),(.014,-h*.45),(w,-h*.25),(w,h*.35),(w*.5,h),(-w*.35,h),(-w,h*.5),(-w,-h*.2)]
    tones=[(26,66,66),(34,84,80),(20,52,54),(30,76,72),(24,58,60),(38,92,86),(24,62,62),(30,74,72),(20,50,52)]
    for i,p in enumerate(rim):
        q=rim[(i+1)%len(rim)]
        if i!=2:quad([(*hit,.0030),(*p,.0010+.0012*(i%3)),(*q,.0016+.0012*(i%3))],tones[i])
    def line(P,wd,col):
        for a,b in zip(P,P[1:]):
            dx,dy=b[0]-a[0],b[1]-a[1];k=hypot(dx,dy) or 1;nx,ny=-dy/k*wd/2,dx/k*wd/2;quad([(a[0]-nx,a[1]-ny),(b[0]-nx,b[1]-ny),(b[0]+nx,b[1]+ny),(a[0]+nx,a[1]+ny)],col,.0052)
    ice=(206,230,226)
    for i,p in enumerate(rim):line([hit]+[(hit[0]+(p[0]-hit[0])*k+rng.uniform(-.004,.004)*(k<1),hit[1]+(p[1]-hit[1])*k+rng.uniform(-.004,.004)*(k<1)) for k in(.35,.7,1)],.0022 if i%2 else .0015,ice)
    for q in(.009,.018):line([(hit[0]+q*cos(k*.9)*rng.uniform(.85,1.15),hit[1]+q*sin(k*.9)*rng.uniform(.85,1.15)) for k in range(7)],.0014,ice)
    line([(-.030,-.020),(-.022,-.020),(-.022,-.026),(-.012,-.026)],.0022,(110,240,150))
    # Gehaeuse: Bruchkante, Schrammen, Klebeband, Tasten und loses Kabel
    for a,b,l,k in((-.030,-.052,.030,.7),(.034,.056,.022,-.5),(.020,-.060,.026,.2)):
        q=c+o*.0156+r*a+u*b;d=r*cos(k)+u*sin(k);e=u*cos(k)-r*sin(k);i=len(m.v);m.v+=[tuple(q-d*l/2),tuple(q-e*.002),tuple(q+d*l/2),tuple(q+e*.002)];m.c+=[SOOT]*4;m.f.append((i,i+1,i+2,i+3))
    m.rbox(c+o*.016+r*-.034+u*-.040,(.040,.013,.004),.0015,(150,154,158),M=A@rot(.5,'Z'))
    for x,cc in((-.012,(226,74,52)),(.008,None),(.028,MUST)):
        q=c+o*.016+r*x+u*-.050
        if cc:m.rbox(q,(.014,.014,.010),.003,cc,M=A)
        else:m.rbox(q,(.014,.014,.002),.0008,SOOT,M=A);m.tube([q,q+o*.012+r*.004,q+o*.016-u*.010],.0014,BRASS,5)
    for k,cc in enumerate((RUST,MUST,(80,150,220))):q=V(on((.020+.004*k,-.022,0)));m.tube(smooth([q,q+o*.016+r*.006*k,q+o*.020-u*(.020+.007*k)+r*.004,q+o*.012-u*(.034+.008*k)],3),.0016,cc,5)
    q=c+r*.024+u*.064;m.tube(smooth([q,q+u*.026+o*.004,q+u*.030+r*.018+o*.012,q+u*.014+r*.026+o*.014],3),.0026,SOOT,6)
def armpanel(m,B,off,shell,trim=TEAL):
    """Terminal am linken Unterarm: neu mit gruener Schrift, nach dem Absturz gesprungen und zerrissen"""
    A=rot(-pi/2-.05,'Y');c=V(B.at(-pi/2-.05,-.112,off))
    if not NEW:return broken_panel(m,A,c,shell,trim)
    m.rbox(c,(.088,.124,.030),.008,shell,M=A);m.rbox(c+(A@V((0,0,1)))*.004+V((0,.016,0)),(.072,.068,.026),.004,trim,M=A)
    o=A@V((0,0,1));m.rbox(c+o*.008+V((0,.016,0)),(.056,.052,.024),.008,IRON,M=A);m.rbox(c+o*.0125+V((0,.016,0)),(.045,.041,.018),.006,(18,74,66),M=A)
    r=A@V((1,0,0))
    for k in range(4):m.tube([c+o*.022+r*(-.017+.034*0)+V((0,.028-.008*k,0)),c+o*.022+r*(-.017+(.030,.018,.026,.012)[k])+V((0,.028-.008*k,0))],.0017,(110,240,150),5)
    for k,cc in enumerate(((226,74,52),MUST,TEAL)):m.ell(c+o*.016+r*(-.02+.02*k)+V((0,-.034,0)),(.0072,.0072,.0072),cc,12,8)
    m.tube([c+r*.028+V((0,.05,0)),c+r*.030+V((0,.082,0))],.003,STEEL,6);m.ell(c+r*.030+V((0,.085,0)),(.006,.006,.006),(226,74,52),10,6)
def fore_body(q):
    return Body([(-.27,.040*q,.043*q,.043*q,0,0),(-.235,.046*q,.050*q,.050*q,0,0),(-.15,.060*q,.062*q,.062*q,0,0),(-.07,.068*q,.070*q,.070*q,0,0),(0,.066*q,.068*q,.068*q,0,0),(.045,.044*q,.048*q,.048*q,0,0),(.062,.006,.006,.006,0,0)],1)
def fore(s,g):
    m=Mn("newfore%d0%s"%(g,"L" if s<0 else ""));q=armb(g)
    B=fore_body(q)
    if s<0 or NEW:
        B.wrap(m,-.05,.062,mx(RUST,RUSTD,.3),.008,.002,44,10,(0,1),sharp=.4)
        B.wrap(m,-.105,-.05,RUST,.012,.001,44,6);B.wrap(m,-.165,-.105,RUST,.012,.001,44,6)
        if not NEW:B.patch(m,pi,-.0,.07,.085,LEA,.010,.6,off=.008,stitch=CREAM)
        B.wrap(m,-.245,-.160,lambda j,i,p:LEA,.008,.010,44,7,sharp=.3);B.ring(m,-.160,.008,CREAM,.012,44);B.ring(m,-.243,.006,LEAD,.012,44)
        hand(m,s,LEA)
        if s<0:armpanel(m,B,.022,CREAM)
        for y in(-.078,-.150)*(s<0):B.ring(m,y,.007,LEAD,.012,44,8,1.4)
    else:
        B.wrap(m,-.27,.062,SK,0,0,44,18,(1,1))
        B.wrap(m,-.250,-.195,LEA,.006,.006,44,6,sharp=.3);B.ring(m,-.195,.007,TEAL,.009,44);B.ring(m,-.250,.006,LEAD,.008,44)
        m.rbox(B.at(1.2,-.222,.014),(.030,.034,.014),.005,BRASS,M=rot(1.2,'Y'))
        hand(m,s,SK)
    return grime(m,.40,5+s)
def thigh_body(q):
    return Body([(-.46,.074,.078,.076,0,0),(-.40,.080,.086,.080,0,0),(-.28,.092*q,.098,.096,0,0),(-.14,.106*q,.112,.114,0,0),(-.03,.114*q,.130,.136,0,0),(.05,.100*q,.122,.130,0,0),(.09,.05,.06,.07,0,0),(.10,.006,.006,.006,0,0)],1)
def thigh(s,g):
    m=Mn("newthigh%d0%s"%(g,"L" if s<0 else ""));q=1.08 if g else 1.07
    B=thigh_body(q)
    fold=lambda a,t:.0035*sin(a*2+t*9)*sin(pi*t)
    if s<0 or NEW:
        B.wrap(m,-.445,.10,lambda j,i,p:mx(PANT,PANTD,max(0,-p[1]-.2)*1.3),.006,0,52,30,(1,1),sharp=.3,fold=fold)
        if NEW and s>0:B.patch(m,.95,-.135,.096,.110,mx(PANT,RUST,.55),.024,.35,off=.004);B.patch(m,.95,-.095,.102,.036,CREAM,.030,.45,off=.004)
        if not NEW:B.patch(m,-.35,-.19,.074,.074,CREAM,.008,.35,.12,off=.006,stitch=BROWN)
        if not NEW:gash(m,B,.008,.9,-.300,.055,.070,41,.3,(CREAM,PANT),(222,196,186,41),None);B.patch(m,-.1,-.41,.125,.105,TEAL,.017,.5,off=.004,stitch=CREAM)
        for y in(-.39,-.415,-.44)*(not NEW):B.line(m,[(-.55,y),(-.1,y-.004),(.35,y)],.0035,TEALD,.021)
        B.line(m,[(1.62*s,.04),(1.62*s,-.2),(1.62*s,-.44)],.007,MUST,.006,flat=.5)
    else:
        jag=lambda a:.014*sin(a*3+1.1)+.009*sin(a*8)
        B.wrap(m,-.46,-.30,SK,0,0,52,10,(1,0))
        B.wrap(m,-.345,.10,lambda j,i,p:mx(PANT,PANTD,max(0,-p[1]-.2)*1.3),.006,.002,60,26,(0,1),sharp=.3,fold=fold,edge0=jag)
        rags(m,B,-.350,.006,15,.030,(PANT,PANTD,CREAM),44+g)
        n=60;m.tube([B.at(tau*i/n,-.345+jag(tau*i/n),.003) for i in range(n)],.0055,mx(CREAM,PANT,.3),8,closed=True)
        B.patch(m,.95,-.135,.096,.110,mx(PANT,RUST,.55),.024,.35,off=.004);B.patch(m,.95,-.095,.102,.036,CREAM,.030,.45,off=.004);m.ell(B.at(.95,-.108,.036),(.007,.007,.005),BRASS,12,8)
        B.wrap(m,-.272,-.242,LEA,.006,.008,52,5,sharp=.3);B.patch(m,.1,-.257,.036,.038,STEEL,.008,.4,off=.012);B.patch(m,.1,-.257,.020,.022,IRON,.003,.4,off=.019)
        B.line(m,[(1.62,.04),(1.62,-.1),(1.62,-.235)],.007,MUST,.006,flat=.5)
        # Schramme mit Pflaster am Knie
        for t in(.5,-.5):B.patch(m,.12,-.408,.058,.019,(236,186,138),.004,.5,t)
    return grime(m,.45,7+s,(-.05,-.50))
def shin_body(g=0):
    q=.98 if g else 1.16;return Body([(-.37,.058,.062,.064,0,0),(-.30,.060*q,.064*q,.068*q,0,0),(-.20,.069*q,.068*q,.086*q,0,-.004),(-.10,.075*q,.073*q,.092*q,0,-.004),(0,.075*q,.080*q,.078*q,0,0),(.045,.052*q,.056*q,.054*q,0,0),(.065,.006,.006,.006,0,0)],.96)
def shin(s,g,bare=False):
    m=Mn(("bareshin%d0%s" if bare else "newshin%d0%s")%(g,"L" if s<0 else ""))
    B=shin_body(g)
    if s<0 or NEW:
        B.wrap(m,-.03,.065,PANTD,.004,.002,48,8,(0,1),sharp=.3)
        B.wrap(m,-.235,-.03,lambda j,i,p:mx(PANT,PANTD,.25),.004 if bare else .016,.003,48,12,sharp=.4,fold=lambda a,t:.004*sin(a*2+t*11)*sin(pi*t))
        B.wrap(m,-.275,-.225,CREAM,.003 if bare else .012,.003 if bare else .012,48,8,fold=lambda a,t:.0022*cos(a*24))
        B.line(m,[(1.62*s,-.04),(1.62*s,-.13),(1.62*s,-.225)],.007,MUST,.017,flat=.5)
    else:
        B.wrap(m,-.37,.065,SK,0,0,48,20,(1,1))
        for k in range(4):B.ring(m,-.118-.018*k,.0100,BAND if k%2==0 else mx(BAND,LEA,.1),.001,48,8,1.05)
        B.wrap(m,-.275,-.215,lambda j,i,p:MUST if j in(2,3) else CREAM,.003 if bare else .012,.004,48,8,fold=lambda a,t:.0022*cos(a*24))
    if s<0 and not NEW:gash(m,B,.010 if bare else .016,.5,-.140,.050,.060,42,-.4,(CREAM,PANT),(222,196,186,41),None);rags(m,B,-.222,.012,12,.024,(PANT,PANTD),45)
    B.wrap(m,-.37,-.262,CREAM,.004,.002,48,5,(1,0))
    return grime(m,.55,9+s,(-.10,-.42))
def foot(s,g,winter=False):
    m=Mn("newfoot%d%d%s"%(g,winter,"L" if s<0 else ""));up,dark,cap,lace=(HID,HIDD,HIDD,FURC) if winter else (PINK,PINKD,CREAM,WHT)
    # Umriss der Sohle: Laenge z -.12...23
    def out(a,gr=0):
        c,S=cos(a),sin(a);z=.055+(.172+gr)*c;w=.082+.013*c+gr
        x=w*math.copysign(abs(S)**.82,S)+.008*s*c
        return x,z
    n=40
    def ring(y,gr,zs=1,xs=1,dz=0,toe=0):
        r=[]
        for i in range(n):
            x,z=out(tau*i/n,gr);f=max(0,(z-.10)/.12);r.append((x*xs,y+toe*f,.055+(z-.055)*zs+dz))
        return r
    m.loft([ring(-.086,-.012),ring(-.084,.000),ring(-.072,.006),ring(-.056,.006),ring(-.050,.002)],(222,196,154) if winter else SOLE)
    m.loft([ring(-.058,.0075),ring(-.063,.0105),ring(-.068,.0075)],HIDD if winter else MUST,(0,0))
    # Oberteil: geht vom Fussumriss in den Schaft ueber
    rings=[];K=13
    for j in range(K+1):
        t=j/K;y=-.052+.135*t;f=t*t*(3-2*t);r=[]
        for i in range(n):
            a=tau*i/n;x,z=out(a,-.001+.007*sin(pi*min(1,t*2.2)))
            sx,sz=.070*sin(a),.074*cos(a)-.004
            h=min(1,(t*1.55)**1.15) if cos(a)>0 else min(1,t**1.2*1.2)
            zz=z+(sz-z)*h;xx=x+(sx-x)*min(1,t**1.6*1.1)
            r.append((xx,y,zz))
        rings.append(r)
    def col(j,i,p):
        q=min(i,n-i)/n;return cap if q<=.135 and j<=4 else (dark if q>=.38 and j<=6 else up)
    m.loft(rings,col,(0,1))
    T=m.tree()
    def top(x,z,o=.004):
        h=T.ray_cast(V((x,.3,z)),V((0,-1,0)));return tuple(h[0]+V((0,o,.002))) if h[0] else (x,.05,z)
    # Zunge, Schnuersenkel und Schleife
    m.tube([top(0,z,.002) for z in(.070,.085,.10,.115,.13,.142)],.021,dark,10,.35)
    for k in range(4):
        z=.080+.018*k;w=.030-.001*k
        m.tube(smooth([top(-w,z),top(0,z+.004,.010),top(w,z)],4),.0048,lace,8)
    c=V(top(0,.074,.012))
    for q in(-1,1):
        m.tube(smooth([c,c+V((q*.026,.012,.006)),c+V((q*.042,.001,.012)),c+V((q*.024,-.006,.012)),c],4),.0042,lace,8);m.tube(smooth([c,c+V((q*.014,-.006,.018)),c+V((q*.022,-.022,.034))],4),.0038,lace,8)
    m.ell(c,(.007,.007,.007),lace,10,6)
    # weicher Schaftrand
    m.tube([(.071*sin(tau*i/32),.084,.075*cos(tau*i/32)-.004) for i in range(32)],.0145,HIDD if winter else CREAM,12,closed=True)
    for q in(-1,1):m.ell((q*.078,-.002,.012),(.006,.017,.017),BRASS if winter else TEAL,14,8)
    return grime(m,.75 if winter else .5,11+s,(.04,-.12))
# --- Kopf
TOP,LOW,MID=.287,(-.186,-.176),.035
CROWN=[(.055,.186,.176,.196),(.10,.188,.172,.203),(.15,.181,.158,.200),(.20,.160,.130,.182),(.235,.134,.104,.156),(.262,.098,.074,.116),(.280,.052,.038,.062),(.287,.003,.003,.003)]
JAW=([(-.186,.004,.105,-.095),(-.184,.048,.142,-.055),(-.178,.076,.158,-.02),(-.165,.098,.166,.03),(-.140,.128,.167,.085),(-.110,.154,.165,.125),(-.075,.169,.164,.150),(-.035,.180,.166,.172),(.010,.185,.168,.188)],
     [(-.176,.004,.100,-.09),(-.174,.026,.134,-.06),(-.167,.045,.149,-.02),(-.150,.076,.155,.035),(-.125,.107,.156,.085),(-.095,.135,.157,.120),(-.060,.155,.160,.150),(-.025,.174,.163,.170),(.010,.183,.167,.188)])
def headp(g):
    """Schaedel aus Querschnitten (Hoehe, halbe Breite, vorn, hinten). Oberkopf gleich, Kiefer und Brauen je Geschlecht.
    Liefert zu einer Richtung vom Kopfmittelpunkt den Punkt auf der Haut."""
    K=JAW[g]+CROWN;G=lambda v,c,s:exp(-((v-c)/s)**2)
    def f(d):
        s=max(-1,min(1,d[1]));y=MID+((TOP-MID) if s>0 else (MID-LOW[g]))*s
        w,zf,zb=cr(K,y);r=max(1e-6,hypot(d[0],d[2]));e=.90-(0 if g else .10)*max(0,min(1,(.05-y)/.11))
        P=lambda v:math.copysign(abs(v)**e,v);x=w*P(d[0]/r);z=(zf-zb)/2+(zf+zb)/2*P(d[2]/r);q=max(0,d[2]/r)**.5;a=abs(x)
        z-=(.015 if g else .019)*G(a,.070,.036)*G(y,.022,.026)*q                       # Augenhoehlen
        z+=(.003 if g else .012)*G(y,.070,.017)*G(a,.045,.085)*q                       # Brauenbein
        k=(.012 if g else .008)*G(a,.118,.034)*G(y,-.026,.024)*q;z+=k;x+=math.copysign(k*.7,x)  # Wangenknochen
        k=(.008 if g else .010)*G(a,.108,.030)*G(y,-.090,.026)*q;z-=k;x-=math.copysign(k*.5,x)  # Wangen darunter
        z+=.007*G(x,0,.052)*G(y,-.098,.030)*q                                         # Mundpartie
        z+=((.012*G(x,0,.030)*G(y,-.150,.022)) if g else (.015*G(a,.020,.036)*G(y,-.152,.024)))*q
        return V((x,y,z))
    return f
def outward(q):return V((q.x/.2,(q.y-.04)/.25,q.z/.2)).normalized()
HURT,WOUNDED,CRITICAL,SLEEPING=1,2,3,4
CUT=(186,58,50);BRUISE=(206,140,186)
def face(g,stage=0):
    """stage: 0 gesund, 1 angeschlagen, 2 verletzt, 3 kritisch, 4 schlafend, siehe Player/Fernlicht.Expression.cs"""
    m=Mo("face%d%d"%(g,stage));f=headp(g);n,k=64,46;rings=[]
    for j in range(k+1):
        p=-pi/2+pi*j/k
        if j in(0,k):p*=.99
        rings.append([tuple(f((cos(p)*sin(tau*i/n),sin(p),cos(p)*cos(tau*i/n)))) for i in range(n)])
    blush=((.10,.10,.08,.0,.12) if not g else (.20,.16,.12,.06,.22))[stage];step=lambda v,a,b:max(0,min(1,(v-a)/(b-a)))
    def col(j,i,p):
        x,y,z=p;c=SK
        if z>0:
            b=exp(-((abs(x)-.112)**2/.0011+(y+.040)**2/.0007));c=mx(c,(250,160,152),blush*b)
            if stage==2:c=mx(c,BRUISE,.75*exp(-((x+.086)**2/.0016+(y+.022)**2/.0013)))
            if stage==3:c=mx(c,(196,176,214),.7*exp(-((abs(x)-.076)**2/.0014+(y+.012)**2/.0006)))
        return c
    m.loft(rings,col)
    # Der Bart ist ein eigenes Modell, siehe beardkind()
    T_=m.tree()
    def on(x,y,o=0):
        h=T_.ray_cast(V((x,y,.5)),V((0,0,-1)));q=h[0];nn=h[1] if h[1].z>0 else -h[1]
        return q+(nn*.5+V((0,0,.5)))*o
    def grid(xs,lo,hi,off,col,k=4):
        """Flaeche zwischen zwei Kurven lo(x) und hi(x), off(u,v) hebt sie von der Haut ab"""
        N=len(xs)-1;m.loft([[tuple(on(x,lo(x)+(hi(x)-lo(x))*j/k,off(2*i/N-1,2*j/k-1))) for i,x in enumerate(xs)] for j in range(k+1)],col,(0,0),closed=False)
    def dome(cx,cy,rx,ry,lo,hi,col,e=1,n=24,clip=None):
        P=lambda v:math.copysign(abs(v)**e,v);rr=[]
        for q,o in((1,-.004),(1,lo),(.88,lo+(hi-lo)*.4),(.6,lo+(hi-lo)*.8),(.02,hi)):
            r=[]
            for i in range(n):
                x,y=cx+rx*P(cos(tau*i/n))*q,cy+ry*P(sin(tau*i/n))*q
                r.append(tuple(on(x,clip(x,y) if clip else y,o)))
            rr.append(r)
        m.loft(rr,col)
    def stroke(pts,r,c,o=.002,flat=.7,n=9,sm=4):m.tube([on(p.x,p.y,o) for p in smooth([(a,b,0) for a,b in pts],sm)],r,c,n,flat,up=(0,0,1))
    IR=(74,140,88) if g else (54,118,140);ex,ey,rx=.071,.020,.0375 if g else .0355;LASH=(38,26,30);tilt=.0060 if g else .0015
    U0,D0=(.0250,.0175) if g else (.0195,.0155)
    for s in(-1,1):
        u_,d_={0:(1,1),1:(.74,.95),2:((.22,.35) if s<0 else (.74,.85)),3:((.10,.55) if s<0 else (.34,.75)),4:(-.55,.75)}[stage];up,dn=U0*u_,D0*d_
        bow=lambda x:max(0,1-min(1,abs(x-s*ex)/rx)**2.3)**.72
        hi=lambda x:ey+up*bow(x)+tilt*(x*s-ex)/rx
        lo=lambda x:ey-dn*bow(x)+tilt*(x*s-ex)/rx
        X=[s*ex+rx*(i/14*2-1) for i in range(15)]
        if stage==4:
            hi=lambda x:ey+U0*bow(x)+tilt*(x*s-ex)/rx
            grid(X,lo,hi,lambda u,v:.001+.0075*sqrt(max(0,1-u*u))*(1-.4*v*v),mx(SK,(228,190,180),.35))
        else:
            grid(X,lo,hi,lambda u,v:.0015+.0065*sqrt(max(0,1-u*u)),(247,243,236))
            clip=lambda x,y:max(lo(x)+.0005,min(hi(x)-.0005,y))
            cx=s*(ex-.002);cy=ey+(.001 if stage<3 else -.004)
            for R,o,c,dy in((.0172,.0085,mx(IR,SOOT,.62),0),(.0150,.0094,IR,0),(.0105,.0101,mx(IR,(200,255,220),.30),-.004),(.0078,.0109,(16,18,24),0)):dome(cx,cy+dy,R,R,o-.001,o+.0006,c,n=22,clip=clip)
            if up+dn>.012:
                dome(cx+.0062,cy+.0066,.0042,.0040,.0118,.0130,(255,255,255),n=10,clip=clip)
        # Lidkante, Lidfalte und Unterlid. Beim Schlafen schliesst die Kante unten
        E=(lo if stage==4 else hi);N=lambda F,dy,a=-1,b=1,k=7:[(s*ex+rx*s*(a+(b-a)*i/k),F(s*ex+rx*s*(a+(b-a)*i/k)*.999)+dy) for i in range(k+1)]
        if stage<4:
            stroke(N(hi,.0040),lambda t:.0052*(.55+.45*sin(pi*t)),mx(SK,(232,196,186),.45) if stage!=2 or s>0 else (206,148,180),.0050,.75)
            stroke(N(hi,.0100 if g else .0082),lambda t:.0018*sin(pi*t)+.0006,mx(SK,(176,128,120),.55),.0024,.7)
        if g and stage<2:stroke(N(hi,.0070),lambda t:.0045*sin(pi*t)+.0004,(214,160,170,41),.0048,.6)
        stroke(N(E,0),(lambda t:.0019+.0024*t**.8) if g else (lambda t:.0013+.0010*sin(pi*t)),LASH,.0078)
        stroke(N(lo,-.0012),lambda t:.0006+.0010*sin(pi*t),mx(SK,(170,112,104),.6),.0050)
        if g:
            for a,l in((.72,.008),(.88,.011),(1.0,.013)):
                x=s*(ex+rx*a);y=E(x*.999);dy=-l*.7 if stage==4 else l*.75;stroke([(x,y),(x+s*l*.55,y+dy*.45),(x+s*l*.95,y+dy)],lambda t:.0022*(1-.75*t),LASH,.0070)
        elif stage!=4:stroke([(s*(ex-.028),ey-.026),(s*(ex-.004),ey-.0315),(s*(ex+.022),ey-.027)],lambda t:.0012*sin(pi*t)+.0003,mx(SK,(176,128,120),.5),.0010)
        # Brauen: innen, Mitte innen, Mitte aussen, aussen
        d={0:(0,0,0,0),1:(-.005 if s>0 else .004,-.004,-.004,-.006),2:(.010,.002,-.006,-.012),3:(.018,.008,-.004,-.014),4:(-.004,-.003,-.003,-.004)}[stage]
        B_=((.034,.060),(.060,.071),(.088,.074),(.116,.060)) if g else ((.029,.063),(.054,.066),(.086,.068),(.116,.056))
        stroke([(s*x,y+q) for (x,y),q in zip(B_,d)],(lambda t:.0046*(1-.75*t)+.0008) if g else (lambda t:.0092*(1-t**2.2*.70)),(140,140,140,82),.0025,.55)
        # Ohren
        R=rot(s*.30,'Y');z_=-.020;h=T_.ray_cast(V((s*.5,.004,z_)),V((-s,0,0)));X_=abs(h[0].x);q=.86 if g else 1.08
        m.ell((s*(X_+.004),-.006,z_),(.013*q,.040*q,.026*q),SK,20,12,rot=R)
        m.tube(smooth([(s*(X_+.010),-.006+.030*q,z_+.010),(s*(X_+.020),-.006+.036*q,z_-.012),(s*(X_+.021),-.006+.006*q,z_-.026),(s*(X_+.014),-.006-.026*q,z_-.016),(s*(X_+.008),-.006-.040*q,z_+.004)],3),.0060*q,SK,8)
        m.ell((s*(X_+.0145),-.004,z_-.002),(.0035,.018*q,.011*q),(206,150,142,41),12,7,rot=R)
        if g:m.ell((s*(X_+.013),-.047,z_+.004),(.0062,.0062,.0062),BRASS,10,7)
    # Nase: Ruecken, Spitze, Fluegel (Hoehe, halbe Breite, Tiefe)
    NO=[(.050,.009,.002),(.026,.0095,.009),(.002,.0105,.017),(-.020,.0140,.026),(-.034,.0190,.034),(-.043,.0205,.032),(-.050,.0170,.018),(-.054,.0110,.002)] if g else [(.058,.0130,.002),(.034,.0125,.016),(.004,.0145,.027),(-.022,.0190,.037),(-.040,.0265,.046),(-.051,.0290,.043),(-.059,.0240,.026),(-.064,.0150,.002)]
    m.loft([[tuple(on(w*(i/5-1),y,-.002)+V((0,0,h*(1-abs(i/5-1)**1.55)))) for i in range(11)] for y,w,h in NO[::-1]],lambda j,i,p:mx(SK,(226,168,154,41),.40 if j<2 else .10),(0,0),closed=False)
    y,w,h=NO[-2]
    for s in(-1,1):m.ell(on(s*w*.50,y+.0005,0)+V((0,0,h*.62)),(.0052,.0030,.0052),(122,72,64,41),8,5)
    # Mund
    my=-.098 if g else -.103;MW=.0350 if g else .0400;LINE=(120,46,50) if g else (104,54,50)
    if stage in(0,1,4):
        lift=(.0045,-.0040,.0005)[(0,1,4).index(stage)];mid=lambda x:my+lift*(abs(x)/MW)**1.8*(1.25 if x>0 else .85)-.0020*exp(-(x/.010)**2)*(stage!=1)
        UL,LL=((206,96,100),(220,118,118)) if g else ((206,150,138,41),(222,166,152,41));hu,hl=(.0085,.0125) if g else (.0045,.0085)
        X=[MW*(i/9-1) for i in range(19)]
        grid(X,mid,lambda x:mid(x)+hu*(1-abs(x/MW)**1.5)*(1-.26*exp(-(x/.007)**2)),lambda u,v:.0005+(.0045 if g else .0022)*(1-u*u)*(1-(v*.5+.1)**2),UL,3)
        grid(X,lambda x:mid(x)-hl*(1-(x/MW)**2)**.8,mid,lambda u,v:.0005+(.0065 if g else .0032)*(1-u*u)*(1-v*v*.8),LL,4)
        stroke([(x,mid(x)) for x in X[::2]],lambda t:.0010+.0010*sin(pi*t),LINE,.0040 if g else .0024,sm=2)
    elif stage==2:
        # Zusammengebissene Zaehne
        c=(196,88,92) if g else (188,128,118,41);dome(0,my-.002,.040,.0155,.0010,.0030,c,.70,n=28);dome(0,my-.002,.034,.0105,.0034,.0050,(244,238,226),.62,n=28)
        stroke([(-.031,my-.002),(0,my-.001),(.031,my-.002)],.0011,(150,110,104),.0050)
        for x in(-.021,-.007,.007,.021):stroke([(x,my+.007),(x,my-.011)],.0010,(150,110,104),.0050,sm=2)
    else:
        c=(196,88,92) if g else (188,128,118,41);dome(.002,my-.008,.025,.022,.0010,.0030,c,.9,n=28);dome(.002,my-.008,.0195,.0170,.0032,.0040,(70,22,28),.9,n=26);dome(.002,my-.017,.013,.0070,.0042,.0060,(196,92,92),n=18)
    if not g:
        for s in(-1,1):stroke([(s*.033,-.050),(s*.047,-.068),(s*.054,-.088)],lambda t:.0016*sin(pi*t)+.0003,mx(SK,(166,118,108),.55),.0006)
        for s in(-1,1):stroke([(s*.008,.066),(s*.0095,.056),(s*.008,.047)],lambda t:.0013*sin(pi*t)+.0002,mx(SK,(176,128,118),.5),.0010)
        stroke([(0,-.146),(0,-.160)],.0016,(120,98,92,41),.0002,sm=2)
    else:
        for x,y in((.092,-.022),(.104,-.031),(.119,-.022),(.080,-.030)):
            for s in(-1,1):dome(s*x,y,.0024,.0022,.0003,.0008,(206,150,128,41),n=6)
    def plaster(x,y,a,z=1):
        for w,r,c,o in((.020,.0095,(238,192,146),.0005),(.007,.0085,(250,222,184),.0016)):stroke([(x-cos(a)*w*z,y-sin(a)*w*z),(x,y),(x+cos(a)*w*z,y+sin(a)*w*z)],r*z,c,o,.35)
    def scratch(x,y,a,l,q=2):
        for k in range(q):
            ox,oy=-sin(a)*.012*k,cos(a)*.012*k;w=l*(.5-.09*k);stroke([(x+ox-cos(a)*w,y+oy-sin(a)*w),(x+ox,y+oy+.003),(x+ox+cos(a)*w,y+oy+sin(a)*w)],lambda t:.0008+.0026*sin(pi*t),CUT,.0008,.6)
    def drop(x,y,r):
        c=on(x,y,.004);m.ell(c,(r*.75,r,r*.6),(176,222,246),14,9);m.tube([c+V((0,r*.4,0)),c+V((0,r*1.9,-.001))],lambda t:r*.55*(1-.9*t),(176,222,246),8)
    if stage in(1,2,3):plaster(-.112,-.048,-.46,.9)
    if stage==1:scratch(.114,-.052,.45,.040)
    if stage in(2,3):scratch(.112,-.054,.5,.046,3);plaster(.066,.122,-.22,1.2);drop(-.142,.070,.0090)
    if stage==3:scratch(-.050,.118,-.5,.036);drop(.146,.040,.0095);drop(-.018,.132,.0080)
    return m
# --- Baerte: jeder Typ ist eine einzige Haarmasse. Hoehenfeld auf der Haut (hairfield), dazu haengende Teile, alles per
# Voxel-Remesh verschmolzen, geglaettet und in Straehnen gelegt (hairmass). Namen beardM/beardF (Vollbart), dazu 1..4
def smin(a,b,k):
    h=max(0,k-abs(a-b))/k;return min(a,b)-h*h*k/4
def headskin(g):
    f=headp(g);low=LOW[g]
    def skin(a,y):
        s=max(-1,min(1,(y-MID)/(MID-low)));c=sqrt(max(0,1-s*s));return f((c*sin(a),s,c*cos(a)))
    return skin
def hairfield(m,g,inside,thick,drop=lambda a,y:0,a1=1.98,na=132,ramp=.015):
    """Geschlossene Schale auf der Haut. inside(a,y) = Abstand zum Rand in Metern, innen positiv, thick(a,y) = Haardicke.
    Ausserhalb taucht die Schale unter die Haut, der sichtbare Rand ist die Schnittlinie mit dem Gesicht."""
    skin=headskin(g);low=LOW[g];H=.060;n=46
    Y=[H+(low+.011-H)*j/n for j in range(n+1)]+[low+.007,low+.004,low+.002,low+.0008]
    outer,inner=[],[]
    for y in Y:
        ro,ri=[],[]
        for i in range(na+1):
            a=a1*(2*i/na-1);p=skin(a,y);o=outward(p);d=inside(a,y);u=min(1,max(0,d/ramp))
            h=thick(a,y)*sqrt(1-(1-u)**2) if d>0 else max(-.012,d*1.2)
            ro.append(tuple(p+o*h+V((0,-drop(a,y)*u,0))));ri.append(tuple(p-o*.015))
        outer.append(ro);inner.append(ri)
    N=na+1;R=len(Y);vs=[p for r in outer+inner for p in r];fs=[];I=lambda k,j,i:k*R*N+j*N+i
    for j in range(R-1):
        for i in range(na):fs+=[(I(0,j,i),I(0,j,i+1),I(0,j+1,i+1),I(0,j+1,i)),(I(1,j,i),I(1,j+1,i),I(1,j+1,i+1),I(1,j,i+1))]
        for i in(0,na):fs.append((I(0,j,i),I(0,j+1,i),I(1,j+1,i),I(1,j,i)))
    for i in range(na):
        for j in(0,R-1):fs.append((I(0,j,i),I(1,j,i),I(1,j,i+1),I(0,j,i+1)))
    m.add(vs,fs,HA)
def hairmass(name,m,g,comb,faces,pieces=1,voxel=.0026,rounds=3,depth=.0016):
    """Verschmilzt die Teilkoerper aus m zu einer Haut. comb(p) = (Phase der Straehnen, Gewicht)"""
    import bmesh
    me=bpy.data.meshes.new("hair");me.from_pydata(m.v,[],m.f);ob=bpy.data.objects.new("hair",me);bpy.context.scene.collection.objects.link(ob)
    def bake(kind,**k):
        d=ob.modifiers.new("x",kind)
        for a,b in k.items():setattr(d,a,b)
        new=bpy.data.meshes.new_from_object(ob.evaluated_get(bpy.context.evaluated_depsgraph_get()));ob.modifiers.clear();ob.data=new
    bake('REMESH',mode='VOXEL',voxel_size=voxel);bake('SMOOTH',factor=.5,iterations=rounds)
    # dichte Haut zum Messen der Tiefe
    f=headp(g);n,k=128,92;s=Mo("s");s.loft([[tuple(f((cos(p)*sin(tau*i/n),sin(p),cos(p)*cos(tau*i/n)))) for i in range(n)] for p in(-pi/2*.998+pi*.998*j/k for j in range(k+1))],SK);tree=s.tree()
    def height(p):
        q,nn,_,l=tree.find_nearest(p)
        o=outward(q);return l if (p-q).dot(o)>0 else -l
    b=bmesh.new();b.from_mesh(ob.data);b.normal_update()
    H=[height(v.co) for v in b.verts];b.verts.ensure_lookup_table()
    move=[]
    for v,h in zip(b.verts,H):
        ph,w=comb(v.co);w*=max(0,min(1,(h-.001)/.004));move.append(v.normal*(depth*w*(abs(sin(ph/2))*2-1.25)))
    for v,d in zip(b.verts,move):v.co+=d
    bmesh.ops.delete(b,geom=[q for q in b.faces if all(H[v.index]<-.0030 for v in q.verts)],context='FACES')
    # abgesprengte Kruemel entfernen, es bleiben die grossen zusammenhaengenden Teile
    b.verts.ensure_lookup_table();b.verts.index_update();seen=set();groups=[]
    for v in b.verts:
        if v.index in seen:continue
        seen.add(v.index);todo=[v];grp=[]
        while todo:
            q=todo.pop();grp.append(q)
            for e in q.link_edges:
                o=e.other_vert(q)
                if o.index not in seen:seen.add(o.index);todo.append(o)
        groups.append(grp)
    groups.sort(key=len,reverse=True);assert len(groups)>=pieces and (pieces<2 or len(groups[1])>len(groups[0])*.6),name
    bmesh.ops.delete(b,geom=[v for q in groups[pieces:] for v in q],context='VERTS')
    b.to_mesh(ob.data);b.free();ob.data.calc_loop_triangles();bake('DECIMATE',ratio=min(1,faces/len(ob.data.loop_triangles)))
    ob.data.calc_loop_triangles();r=Mo(name);r.v=[tuple(v.co) for v in ob.data.vertices]
    # Umlaufsinn wie bei loft: dort zeigen die Normalen in Spielkoordinaten nach innen oder aussen, eine Kugel verraet es
    t=Mo("t");t.ell((0,0,0),(1,1,1),SK);q=[V(t.v[i]) for i in t.f[len(t.f)//2]];keep=(q[1]-q[0]).cross(q[2]-q[0]).dot(q[0])>0
    r.f=[tuple(x.vertices) if keep else tuple(x.vertices)[::-1] for x in ob.data.loop_triangles]
    for p in r.v:
        p=V(p);ph,w=comb(p);c=214+w*(26*abs(sin(ph/2))-20)+12*noise.noise(p*55)
        r.c.append((c,c,c,82))
    bpy.data.objects.remove(ob);return r
def beardkind(g,kind):
    """0 Vollbart, 1 Schnauzer mit gezwirbelten Spitzen, 2 Kinnbart mit Schnurrbart, 3 langer Vollbart, 4 Koteletten.
    Drehpunkt und Massstab wie das Gesicht, der Mund bleibt in allen fuenf Gesichtern frei."""
    name="beard%s%s"%("F" if g else "M",kind or "");m=Mo("raw");low=LOW[g];d=.004 if g else 0;lip=.0075 if g else 0;skin=headskin(g)
    my=(-.098 if g else -.103)-.009;G=lambda v,s:exp(-(v/s)**2);st=lambda v,a,b:(lambda t:t*t*(3-2*t))(max(0,min(1,(v-a)/(b-a))))
    mouth=lambda a,y:(hypot(a*.165/.047,(y-my)/.0225)-1)*.0225
    notch=lambda a,y:1-.40*G(a,.045)*st(y,my,my+.02)   # Kerbe unter der Nase
    tuft=lambda a,y:.0016*sin(a*46+3*noise.noise(V((a*3,y*20,g))))  # Rand in Buescheln statt gerader Kante
    below=lambda y:1-st(y,my-.016,my+.010)              # 1 unterhalb des Munds
    EDGE=[(0,-.0690),(.12,-.0685),(.28,-.0760),(.42,-.0870),(.60,-.0880),(.95,-.0700),(1.25,-.0380),(1.45,.0080),(1.62,.0380),(1.80,.0340),(1.90,.0200)]
    upper=lambda a:cr(EDGE,abs(a))[0]+d+(lip-d)*(1-st(abs(a),.2,.45))
    if kind in(0,3):
        big=kind==3
        ins=lambda a,y:smin(smin(upper(a)+(.004 if big else 0)*st(abs(a),.4,.7)-y+tuft(a,y),(1.85-abs(a))*.17,.012),mouth(a,y),.006)
        thk=lambda a,y:((.0095 if big else .0075)+(.0120 if big else .0115)*G(a,.70)*below(y)+.0035*G(abs(a)-.20,.16)*(1-below(y)))*notch(a,y)*(1-.85*st(-y,-low-.030,-low-.004) if big else 1)
        hairfield(m,g,ins,thk,lambda a,y:(0 if big else .004+.010*G(a,.62))*below(y)*st(-y,-low-.050,-low))
        if big:
            # Haengt nicht senkrecht, sondern schwingt vor Halsring und Brust nach vorne: (Hoehe, halbe Breite, hinten z, vorne z).
            # Die hintere Grenze ist gegen jacket00/jacket10 bei .2 Nicken und .8 Kopfdrehung gemessen
            K=[(-.280,.004,.206,.214),(-.272,.018,.196,.224),(-.256,.032,.185,.229),(-.236,.046,.172,.227),(-.214,.059,.162,.220),(-.192,.069,.151,.209),(-.172,.079,.127,.197),(-.154,.085,.074,.182),(-.131,.092,.062,.156),(-.116,.092,.056,.128)] if g else [(-.288,.004,.238,.246),(-.280,.020,.230,.256),(-.264,.036,.218,.263),(-.244,.054,.205,.262),(-.222,.071,.189,.252),(-.200,.087,.177,.237),(-.180,.100,.149,.221),(-.164,.108,.092,.202),(-.141,.118,.082,.166),(-.126,.114,.057,.133)]
            K=[(y,rx,(f-b)/2,(f+b)/2) for y,rx,b,f in K]
            rows=[]
            for j in range(22):
                y=K[0][0]+(K[-1][0]-K[0][0])*j/21;rx,rz,cz=cr(K,y);e=.10*st(-y,-low-.01,-low+.05)
                rows.append([((rx*(1+e*sin(tau*i/48*7)))*sin(tau*i/48)+.004*sin(y*38),y,cz+rz*(1+e*sin(tau*i/48*7+1))*cos(tau*i/48)) for i in range(48)])
            m.loft(rows,HA)
    elif kind==1:
        W=.60
        def ins(a,y):
            A=abs(a)/W;return smin(smin(-.0665-.012*A-.014*A*A+lip-y,y-(-.0880-.010*A-.009*A*A+d*.6),.006),(W-abs(a))*.165,.010)
        hairfield(m,g,ins,lambda a,y:.0150*(1-.35*(abs(a)/W)**2)*notch(a,y),ramp=.010)
        for s in(-1,1):
            p=skin(s*.50,-.0905+lip*.5);o=outward(p)
            m.tube(smooth([p-o*.002-V((s*.014,0,0)),p+o*.007,p+o*.011+V((s*.020,-.006,-.003)),p+o*.012+V((s*.043,-.002,-.012)),p+o*.011+V((s*.056,.014,-.018)),p+o*.011+V((s*.052,.030,-.018)),p+o*.012+V((s*.040,.033,-.012))],4),lambda t:.0108-.0066*t,HA,18)
    elif kind==2:
        def ins(a,y):
            x=abs(a)*.165;w=cr([(low,.040 if g else .046),(low+.030,.050 if g else .054),(-.125,.058),(-.095,.062),(-.070,.050)],y)[0]
            return smin(smin(upper(min(abs(a),.42))-y,w-x+tuft(a,y)*.6,.012),mouth(a,y),.005)
        hairfield(m,g,ins,lambda a,y:(.0085+.0085*G(a,.32)*below(y))*notch(a,y),lambda a,y:.012*G(a,.34)*below(y)*st(-y,-low-.040,-low),ramp=.012)
        q=.88 if g else 1
        K=[(low-.050,.004,.004,.138),(low-.040,.012,.010,.140),(low-.018,.025*q,.022,.146),(low+.008,.037*q,.034,.150),(low+.026,.038*q,.034,.148),(low+.040,.030*q,.022,.142)]
        m.loft([[(rx*sin(tau*i/32),y,cz+rz*cos(tau*i/32)) for i in range(32)] for y,(rx,rz,cz) in((y,cr(K,y)) for y in(K[0][0]+(K[-1][0]-K[0][0])*j/14 for j in range(15)))],HA)
    else:
        T_=[(.44,-.0800),(.80,-.0560),(1.10,-.0260),(1.38,.0160),(1.60,.0440),(1.84,.0400)];B_=[(.44,-.1080),(.80,-.1360),(1.10,-.1300),(1.38,-.0980),(1.60,-.0540),(1.84,-.0200)]
        def ins(a,y):
            A=abs(a);return smin(smin(cr(T_,A)[0]+d-y+tuft(a,y),y-cr(B_,A)[0]+tuft(a+1,y),.014),min(1.84-A,A-.47)*.16,.024)
        hairfield(m,g,ins,lambda a,y:.0080+.0110*G(abs(a)-.98,.36))
    def comb(p):
        """Straehnen: am Bart laufen sie nach unten zum Kinn, am Schnurrbart zur Seite"""
        a=atan2(p.x,max(.02,p.z));A=abs(a);wob=1.6*noise.noise(V((p.x*22,p.y*13,p.z*22+g)))
        if kind==4:return (A*.8-(p.y+.05)*3.4)*72+wob*1.4,.85
        side=(p.y+.0085*A*8)*tau/.0085*.9+wob
        if kind==1:return side,.75*(1-st(A,.44,.52))
        k=(1-below(p.y))*(1-st(A,.36,.55))
        return (side,.65) if k>.5 else (a*62-(p.y+.12)*170*st(A,.5,1.1)*(1 if a>0 else -1)+wob*1.5,min(1,A/.02+.4) )
    return hairmass(name,m,g,comb,(5200,2400,3400,6600,4400)[kind],2 if kind==4 else 1,rounds=(3,3,7,9,3)[kind])
# --- Spuren der Bruchlandung im Gesicht: je drei Stufen, Unity zeichnet sie ueber jedes Gesicht (Player/Fernlicht.Expression.cs)
MUD,ASH=(112,78,52,41),(66,56,54,41)
SMEAR=[  # je Stufe: Mitte x,y, halbe Breite, halbe Hoehe, Schraege, Farbe
    [(.112,-.030,.056,.026,.45,MUD),(-.050,.128,.060,.024,-.25,ASH)],
    [(-.128,-.040,.042,.034,-.5,ASH),(.004,-.022,.026,.024,.2,MUD),(.030,-.140,.050,.022,.1,MUD)],
    [(.070,.112,.044,.030,.5,MUD),(-.160,.050,.040,.045,.2,MUD),(.158,.050,.034,.040,-.3,ASH),(-.052,-.070,.030,.018,.5,MUD)]]
def skintree(g):
    """Nur die Haut eines gesunden Gesichts, dazu je Flaeche ihre Farbe"""
    b=face(g,0);keep=[f for f in b.f if all(len(b.c[i])>3 and b.c[i][3]==41 for i in f)]
    return BVHTree.FromPolygons([V(p) for p in b.v],keep),[tuple(sum(b.c[i][k] for i in f)/len(f) for k in range(3))+(41,) for f in keep]
def smear(g,level):
    """Schmutz als hauchduenne zweite Haut. Am Rand hat er genau die Hautfarbe, darum ist keine Kante zu sehen"""
    m=Mo("grime%d%d"%(g,level));T_,tone=skintree(g);NA,NY=150,62;P={}
    for j in range(NY+1):
        y=-.172+.372*j/NY
        for i in range(NA+1):
            a=2.05*(2*i/NA-1);d=V((sin(a),0,cos(a)));h=T_.ray_cast(V((0,y,0))+d*.5,-d)
            if not h[0]:continue
            q=h[0];best=(0,MUD)
            for cx,cy,rx,ry,tl,c in SMEAR[level-1]:
                if q.z<-.06:continue
                u,v=q.x-cx,q.y-cy;u,v=(u*cos(tl)+v*sin(tl))/rx,(v*cos(tl)-u*sin(tl))/ry
                n=noise.noise(V((u*1.3+cx*90,v*3.6,level)))+.55*noise.noise(V((u*3.4,v*8+cy*70,level+4)))
                k=max(0,min(1,(1.12-u*u-v*v+.75*n)*1.25));best=max(best,(k,c),key=lambda t:t[0])
            eye=min(((abs(q.x)-.071)/.050)**2+((q.y-.020)/.036)**2,(q.x/.052)**2+((q.y+.100)/.026)**2)
            k=best[0]*max(0,min(1,(eye-1)*2.2));base=tone[h[2]]
            P[i,j]=(k,q+outward(q)*(.0006+.0016*exp(-(q.x/.024)**4-((q.y+.010)/.055)**4)),mx(base,best[1],.70*k))
    ids={}
    for j in range(NY):
        for i in range(NA):
            C=[(i,j),(i+1,j),(i+1,j+1),(i,j+1)]
            if not all(c in P for c in C) or max(P[c][0] for c in C)<=0:continue
            if max((P[a][1]-P[b][1]).length for a in C for b in C)>.045:continue  # Sprung an Ohr oder Nase
            for c in C:
                if c not in ids:ids[c]=len(m.v);m.v.append(tuple(P[c][1]));m.c.append(P[c][2])
            m.f.append(tuple(ids[c] for c in C))
    return m
def scar(g,level):
    """Narben: heller Wulst, dunkle Mitte, die grossen genaeht"""
    m=Mo("scar%d%d"%(g,level));T_,_=skintree(g);WELT,CORE,THREAD=(236,158,144,41),(150,62,56,41),(58,38,40)
    def on(x,y,o):
        h=T_.ray_cast(V((x,y,.5)),V((0,0,-1)));nn=h[1] if h[1].z>0 else -h[1];return h[0]+(nn*.5+V((0,0,.5)))*o
    def line(pts,r,c,o,flat=.4,sm=5):m.tube([on(p.x,p.y,o) for p in smooth([(a,b,0) for a,b in pts],sm)],r,c,8,flat,up=(0,0,1))
    def cut(pts,w=1,o=.0004,stitch=0):
        line(pts,lambda t:(.0010+.0040*sin(pi*t)**.6)*w,WELT,o);line(pts,lambda t:(.0004+.0017*sin(pi*t)**.7)*w,CORE,o+.0014*w)
        P=smooth([(a,b,0) for a,b in pts],8)
        for k in range(stitch):
            i=int((k+.7)/(stitch+.4)*(len(P)-1));p=P[i];d=(P[min(len(P)-1,i+1)]-P[i-1]).normalized();n=V((-d.y,d.x,0))*.0085*w
            line([(p.x-n.x,p.y-n.y),(p.x,p.y),(p.x+n.x,p.y+n.y)],.0011,THREAD,o+.0026*w,.8,2)
    if level==1:  # durch die Braue und ueber die Wange, das Auge bleibt frei
        cut([(.112,.108),(.101,.086),(.095,.058)],1.05,.0052);cut([(.090,-.020),(.083,-.040),(.069,-.066)],1.15,stitch=3)
    elif level==2:
        cut([(-.0165,.002),(-.002,.0085),(.0150,.0075)],.85);cut([(-.038,-.118),(-.030,-.134),(-.027,-.156)],.95,.0004 if g else .0042)
    else:
        cut([(.006,.158),(.017,.134),(.012,.108)],1.15,stitch=4)
        for k in range(3):cut([(-.146+.006*k,.020-.011*k),(-.128+.005*k,.006-.011*k),(-.112+.003*k,.001-.011*k)],.55)
    return m
def hair(style,hood=False):
    """style: 0 kurz, 1 Bob, 2 Locken, 4 Dutt, 5 Zopf. hood = dieselbe Frisur, passend unter die Kapuze."""
    m=Mo("locksHood%d"%style if hood else "locks%d0"%style);f=headp(0);rng=random.Random(5)
    def low(a):
        """untere Grenze (Richtungs-y) je Winkel um den Kopf, 0 = vorne"""
        return cr([(0,.62),(.55,.60),(.95,.44),(1.25,.10),(1.42,.02),(1.62,.18),(1.85,.05),(2.2,-.42),(pi,-.60)],abs(((a+pi)%tau)-pi))[0]
    n,k=60,15;rings=[]
    for j in range(k+1):
        t=j/k;r=[]
        for i in range(n):
            a=tau*i/n;p1=math.asin(low(a));p=pi/2*.99+(p1-pi/2*.99)*t
            q=f((cos(p)*sin(a),sin(p),cos(p)*cos(a)));o=.020*(1-max(0,t-.8)/.2*.95)
            nn=outward(q);o+=.0025*sin(a*17+3*sin(a*3))*min(1,t*2)*(t<.98)
            r.append(tuple(q+nn*o))
        rings.append(r)
    m.loft(rings,lambda j,i,p:HA if (i//4)%2 else mx(HA,HB,.45),(1,0))
    def pos(yaw,pit,o):
        a,p=math.radians(yaw),math.radians(pit);q=f((cos(p)*sin(a),sin(p),cos(p)*cos(a)));return q+outward(q)*o
    def lock(pts,w,fl=.5,tone=HA,tip=.05,free=(),sm=4):
        P=smooth([pos(*p) for p in pts]+[V(q) for q in free],sm);N=len(P);rr=[];S_=6
        for i,p in enumerate(P):
            t=i/(N-1);d=(P[min(N-1,i+1)]-P[max(0,i-1)]).normalized();u=V((p.x,p.y*.8,p.z));u=(u-d*u.dot(d)).normalized();s=d.cross(u)
            r=w*(min(1,.45+t*2.6)*(1 if t<.55 else 1-(1-tip)*((t-.55)/.45)**1.7))
            rr.append([tuple(p+s*(r*a)+u*(r*fl*b)) for a,b in((1,0),(.42,.62),(.12,1.05),(-.45,.58),(-1,0),(0,-.7))])
        m.loft(rr,lambda j,i,p:mx(tone,HB,.75) if i in(0,3,4,5) else tone)
    J=lambda a:rng.uniform(-a,a);D=mx(HA,HB,.2)
    def sideback(rows=6):
        for s in(-1,1):
            for k in range(rows):
                y=s*(56+k*21);lock([(y-8*s,68,.014),(y+J(3),42,.024),(y+4*s,18-(k>2)*8,.022),(y+7*s,(6,-1,2,-14,-24,-30)[k]+J(2),.010)],.034,.5,HA if k%2 else D)
        for k in range(5):
            y=150+k*15;lock([(y,60,.016),(y+J(4),28,.024),(y+J(4),-6,.020),(y+J(5),-34,.008)],.034,.5)
    def swept():
        for k,(a,w) in enumerate(((-34,.036),(-20,.040),(-4,.042),(12,.042),(28,.040),(44,.034))):
            lock([(a+30,82,.010),(a+16,66,.030),(a+4,50,.040-.002*k),(a-12,40+1.2*k,.030),(a-26,38+1.5*k,.016)],w,.55,HA if k%2 else D)
    def parted():
        for k,(a0,a1,w) in enumerate(((22,-14,.036),(18,-30,.040),(14,-46,.040),(8,-62,.036))):
            lock([(a0,80,.012),(a0*.6+a1*.25,64,.030),(a1*.7,48,.034),(a1-6,34-5*k,.026),(a1-14,20-9*k,.014)],w,.5,HA if k%2 else D)
        for k,(a1,w) in enumerate(((40,.034),(56,.036))):lock([(24,78,.012),(30+4*k,60,.028),(a1,42,.030),(a1+10,26-10*k,.018)],w,.5)
    def up_back(y,z):
        """Straehnen laufen zum Knoten bei (0,y,z)"""
        for s in(-1,1):
            for k in range(4):
                a=s*(78+k*20);lock([(a,52-4*k,.014),(a+10*s,34-6*k,.022),(a+(26-6*k)*s,16-3*k,.022)],.034,.5,HA if k%2 else D,.55,[(.03*s*(4-k)/2,y+.01*(2-k),z+.045)])
            lock([(s*62,40,.014),(s*70,14,.022),(s*74,-8,.016)],.018,.5,tip=.1)
    if style==0:swept();sideback()
    elif style==1:
        parted()
        for s in(-1,1):
            for k in range(3):
                y=s*(74+k*15);x=(.196+.004*k)*s
                lock([(y,56,.016),(y,26,.024),(y+3*s,-4,.024)],.037-.002*k,.55,HA if k%2 else D,.28,[(x*1.02,-.085,.070-.055*k),(x*.97,-.145,.078-.055*k),(x*.84,-.190,.084-.05*k)])
        for k in range(9):
            y=112+k*17;a=math.radians(y);lock([(y,62,.016),(y,28,.026),(y,-6,.026)],.040,.5,HA if k%2 else D,.5,[(.205*sin(a),-.110,.200*cos(a)),(.188*sin(a),-.165,.180*cos(a))])
    elif style==2:
        def curl(c,r,ax):
            """eine Locke: kurze Schnecke"""
            ax=V(ax).normalized();u=ax.cross(V((.3,1,.2))).normalized();w=ax.cross(u);c=V(c)
            m.tube([c+(u*cos(q)+w*sin(q))*r*(1-.09*q)+ax*(.0035*q-.012) for q in(.80*i for i in range(9))],lambda t:r*.66*(1-.45*t),HA if rng.random()<.55 else D,9)
        for ring,(pit,cnt,r) in enumerate(((82,3,.040),(58,8,.042),(36,12,.040),(14,11,.037),(-8,9,.034))):
            for i in range(cnt):
                yaw=360*(i+.5*(ring%2))/cnt;a=abs((yaw+180)%360-180)
                if pit<30 and a<62 or pit<0 and a<122:continue
                if pit<20 and 66<a<100:pit_=20
                else:pit_=pit
                q=pos(yaw,pit_+J(3),.026);curl(q,r*(.92+J(.08)),q)
        for a in(-46,-28,-10,10,28,46):q=pos(a,40+J(2),.030);curl(q,.032,(q.x,.02,q.z))
    elif style==4:
        swept();up_back(.150,-.215)
        c=V((0,.165,-.225));ax=V((0,.55,-1)).normalized();m.ell(c,(.070,.066,.062),HA,24,14)
        u=ax.cross(V((1,0,0))).normalized();w=ax.cross(u)
        for t in range(3):
            m.tube([c+(u*cos(q)+w*sin(q))*(.052-.014*t)+ax*(.022+.020*t) for q in(tau*i/18+t for i in range(18))],.021-.002*t,D if t%2 else HA,10,closed=True)
        m.torus(c-ax*.030,ax,.058,.012,MUST,26,8)
    else:
        parted();up_back(-.040,-.200)
        # Geflochtener Zopf ueber die linke Schulter nach hinten
        P=smooth([(0,-.055,-.215),(0,-.095,-.262),(.004,-.140,-.285),(.008,-.190,-.290),(.010,-.232,-.282)],4);N=len(P)
        for k in range(0,N-1,2):
            t=k/(N-1);r=.036*(1-.35*t)
            for s in(-1,1):m.ell(P[k]+V((s*r*.42,-.004*s,0)),(r*.78,r*.72,r*.80),HA if s>0 else D,14,9,rot=rot(s*.6,'Z'))
        m.torus((0,-.052,-.208),(0,-.5,-1),.030,.011,MUST,24,8);m.torus(P[-1],(0,-1,.1),.020,.009,TEAL,20,8)
        m.tube([P[-1],P[-1]+V((0,-.022,.002)),P[-1]+V((.003,-.046,.006))],lambda t:.020*(1-.8*t),HA,10)
    if hood:
        for i,(x,y,z) in enumerate(m.v):
            deep=min(.97,max(0,(HOOD_FRONT-z)/HOOD_DEPTH));t=math.asin(deep**(1/1.15))*2/pi
            room=hood_reach(t)*(.91 if z<HOOD_FRONT-.03 else .88);lo=HOOD_TALL if y>HOOD_Y else HOOD_Y-hood_low(z);size=hypot(x/HOOD_WIDE,(y-HOOD_Y)/lo)
            if size>room:x,y=x*room/size,HOOD_Y+(y-HOOD_Y)*room/size
            m.v[i]=(x,y,max(z,HOOD_FRONT-HOOD_DEPTH*.95))
    return m
def torn_tank(m,x,z):
    """Linker Atembehaelter: die obere Haelfte ist schraeg abgerissen, der Schlauch haengt lose"""
    n=26;rng=random.Random(9);cut=[.372+.105*cos(tau*i/n-2.5)+(.013 if i%2 else -.011)*rng.uniform(.5,1.3) for i in range(n)]
    R=[(-.034,.003),(-.032,.018),(-.022,.034),(-.004,.045),(.014,.049),(.06,.049)]
    ring=lambda y,r:[(x+r*sin(tau*i/n),.205+y,z+r*cos(tau*i/n)) for i in range(n)]
    lip=lambda k,r:[(x+r*sin(tau*i/n),.265+(cut[i]-.265)*k,z+r*cos(tau*i/n)) for i in range(n)]
    m.loft([ring(y,r) for y,r in R]+[lip(k,.049) for k in(.3,.6,.86)]+[lip(1,.053)],lambda j,i,p:mx(COP,SOOT,max(0,(j-6)*.20)),(1,0))
    m.loft([lip(1,.053),lip(.98,.044),lip(.5,.044),ring(.035,.044),ring(.035,.002)],lambda j,i,p:mx(SOOT,COPD,.35 if j<2 else 0),(0,0))
    m.torus((x,.236,z),(0,1,0),.049,.0068,BRASS,32,8)
    # verbogene Blechzungen, abgeknicktes Innenrohr, Druckreste
    for i,l in((3,.050),(9,.036),(15,.030),(21,.044)):
        a=tau*i/n;o=V((sin(a),0,cos(a)));q=V((x,cut[i]-.012,z))+o*.050;d=V((cos(a),0,-sin(a)))*.012;b=len(m.v);m.v+=[tuple(q-d),tuple(q+d),tuple(q+d*.6+o*l*.55+V((0,l*.55,0))),tuple(q+o*l+V((0,l*.25,0)))];m.c+=[COP,COP,COPD,SOOT];m.f.append((b,b+1,b+2,b+3))
    m.tube(smooth([(x,.25,z),(x+.004,.36,z),(x-.014,.415,z-.012),(x-.040,.420,z-.020)],4),.0085,STEEL,9)
    # Schlauch: nur noch oben am Geraet fest
    m.tube(smooth([(-.066,.520,-.458),(-.070,.545,-.458),(-.092,.585,-.425),(-.128,.592,-.380),(-.168,.560,-.372),(-.186,.505,-.384),(-.180,.455,-.392)],5),.0105,BRASS,12)
    for k,c in enumerate((SOOT,(214,70,60),STEEL)):m.tube([(-.180,.457,-.392),(-.180+.010*(k-1),.436,-.394+.008*(k-1)),(-.180+.017*(k-1),.418-.006*k,-.392)],.0026,c,5)
    m.tube(smooth([(x,.185,z),(x,.155,z-.01),(-.11,.140,-.33),(-.05,.152,-.35)],5),.009,COPD,10)
def wrecked(m,w,winter):
    """Kratzer, Schrammen, abgeplatzter Lack, Flecken, Russ und der Sprung im HP-Glas"""
    M=m.m;m.m=Matrix.Identity(4);T_=m.tree();back=(0,0,-1);STR=(222,214,196);BARE=(92,80,74);rng=random.Random(3)
    for x,y,l,k in((-.117,.40,.085,1.35),(.116,.49,.070,1.75),(-.060,.195,.080,.25),(.055,.188,.055,-.35),(.117,.31,.050,1.45),(-.112,.545,.045,.6)):scrape(m,T_,(x*w,y,-.43),back,l,.0062,k,STR)
    for x,y,r,s_ in((-.100,.200,.019,3),(.106,.548,.017,4),(.112,.225,.013,5),(-.116,.330,.012,6)):splat(m,T_,(x*w,y,-.43),back,r,s_,BARE,rim=STR)
    for x,y,l,wd,k in((-.080,.535,.066,.0060,.75),(-.070,.522,.044,.0040,.82),(.086,.330,.060,.0056,.95),(.094,.345,.036,.0036,.9),(.084,.535,.042,.0050,-.6),(-.092,.325,.050,.0046,-.95)):scrape(m,T_,(x*w,y,-.44),back,l,wd,k,(104,70,48))
    for x,y,r,s_,c in((.090,.318,.020,11,(150,112,72)),(-.094,.545,.022,12,(70,58,52)),(-.030,.305,.016,13,(128,92,60)),(.030,.560,.015,14,(60,52,50))):splat(m,T_,(x*w,y,-.44),back,r,s_,c,.0010)
    for sg in(-1,1):
        o=(sg,0,0)
        for z,y,l,k in((-.395,.46,.12,1.2),(-.385,.33,.09,1.9),(-.235,.45,.10,1.4),(-.240,.29,.07,1.0),(-.375,.24,.05,.3)):scrape(m,T_,(sg*.13*w,y+.02*sg,z),o,l,.0068,k*sg,STR)
        for z,y,r,s_ in((-.385,.53,.021,21),(-.245,.250,.018,22),(-.400,.285,.013,23)):splat(m,T_,(sg*.13*w,y,z),o,r,s_+sg,BARE,rim=STR)
    for k,(y,a,l,tl) in enumerate(((.300,2.6,.060,1.2),(.355,2.2,.085,1.75),(.420,2.9,.055,.9),(.330,1.5,.075,1.5),(.400,1.2,.050,1.9),(.270,1.9,.045,.4))):scrape(m,T_,(.160*w,y,-.30),(sin(a),0,cos(a)),l,.0065,tl,(248,190,142) if k%2 else (92,44,30))
    for y,a,r in((.440,2.3,.018),(.262,2.7,.015),(.345,1.6,.013)):splat(m,T_,(.160*w,y,-.30),(sin(a),0,cos(a)),r,int(y*999),(70,44,36),rim=(236,170,120))
    for y,a in((.250,-2.5),(.285,-1.7)):scrape(m,T_,(-.160*w,y,-.30),(sin(a),0,cos(a)),.055,.0065,1.3,(92,44,30))
    for x,z,l,k in((-.03,-.33,.09,.4),(.04,-.29,.06,-.7)):scrape(m,T_,(x*w,.62,z),(0,1,-.02),l,.0065,k,(112,78,52))
    # HP-Glas: Einschlag am Rand, wenige feine Spruenge. Die Farbe ist hell, damit der Shader sie nicht fuellt
    hit=V((.058,.488));ice=(232,240,236);dome=lambda x,y:-.4585-.040*sqrt(max(0,1-((x*x+(y-.432)**2)/.0985**2)))
    def crack(P,r0):m.tube([(x*w,y,dome(x,y)-.0012) for x,y in P],lambda t:r0*(1-.75*t),ice,5)
    for ang,l in((2.6,.105),(3.35,.120),(3.95,.080),(4.75,.060),(1.7,.030),(.2,.026)):
        x,y=hit;P=[(x,y)]
        for k in range(5):
            ang+=rng.uniform(-.30,.30);x+=cos(ang)*l/5;y+=sin(ang)*l/5
            if hypot(x,y-.432)>.094:break
            P.append((x,y))
            if k==2 and l>.07:crack([(x,y),(x+.020*cos(ang+.9),y+.020*sin(ang+.9))],.0011)
        if len(P)>1:crack(P,.0019)
    crack([(hit.x+.012*cos(q),hit.y+.012*sin(q)) for q in(2.2,2.9,3.6,4.3,5.0)],.0012)
    return grime(m,.60,51+winter,tone=(64,52,46))
def pack(winter):
    m=Mn("harness%d"%winter);w=1.07 if winter else 1;m.m=SC(w,1,1)
    m.rbox((0,.375,-.185),(.30,.45,.045),.020,IRON,5)
    for y in(.265,.485):m.torus((0,y,-.160),(0,0,1),.066,.007,BRASS,36,8);m.lathe((0,y,-.170),(0,0,1),[(0,.060),(.008,.056),(.004,.03),(.012,.012)],COPD,28)
    m.rbox((0,.385,-.315),(.258,.44,.225),.058,PK,8)
    for y in(.215,.560):m.rbox((0,y,-.315),(.268,.026,.235),.0125,COP,6)
    m.rbox((0,.425,-.424),(.224,.262,.030),.014,CREAM,5)
    m.lathe((0,.432,-.436),(0,0,-1),[(0,.124),(.014,.124),(.022,.117)],COPD,56);m.torus((0,.432,-.462),(0,0,1),.108,.0135,BRASS,64,12)
    m.lathe((0,.432,-.458),(0,0,-1),[(-.004,.1005)]+[(.040*sin(t),.0985*cos(t)) for t in(i/12*pi/2 for i in range(12))]+[(.0405,.003)],LENS,56)
    for i in range(8):
        t=tau*(i+.5)/8;m.ell((.108*cos(t),.432+.108*sin(t),-.475),(.0065,.0065,.0045),COPD,10,6)
    m.rbox((0,.247,-.424),(.176,.062,.022),.010,SOOT)
    for i in range(4):m.rbox((0,.2255+i*.0145,-.437),(.152,.0072,.010),.0034,COP,3)
    for s in(-1,1):
        x=s*.160;z=-.30
        if s<0 and not NEW:torn_tank(m,x,z)
        else:
            m.lathe((x,.205,z),(0,1,0),[(-.034,.003),(-.032,.018),(-.022,.034),(-.004,.045),(.014,.049),(.28,.049),(.298,.045),(.314,.034),(.324,.018),(.326,.003)],COP,32)
            for y in(.236,.476):m.torus((x,y,z),(0,1,0),.049,.0068,BRASS,32,8)
            m.rbox((x+s*.047,.356,z),(.010,.10,.030),.004,CREAM,3)
            m.tube(smooth([(x,.525,z),(x,.572,z-.012),(s*.125,.595,-.36),(s*.092,.585,-.425),(s*.070,.545,-.458),(s*.066,.520,-.458)],5),.0105,BRASS,12)
            m.tube(smooth([(x,.185,z),(x,.155,z-.01),(s*.11,.140,-.33),(s*.05,.152,-.35)],5),.009,COPD,10)
        m.lathe((s*.094,.288,-.436),(0,0,-1),[(0,.019),(.010,.019),(.013,.013)],BRASSD,18)
    m.lathe((0,.592,-.315),(0,1,0),[(0,.084),(.012,.084),(.024,.076),(.036,.058),(.044,.034),(.047,.003)],CREAM,40);m.torus((0,.600,-.315),(0,1,0),.084,.0085,BRASS,44,8)
    m.lathe((.092,.572,-.36),(0,1,0),[(0,.024),(.026,.024),(.034,.015),(.050,.013)],IRON,18);m.lathe((-.092,.572,-.36),(0,1,0),[(0,.022),(.050,.022),(.058,.029),(.066,.029),(.068,.02)],IRON,18)
    # zusammengerollte Decke unter dem Geraet
    for k in range(3):m.lathe((-.115+.0768*k,.128,-.315),(1,0,0),[(0,.043),(.004,.050),(.072,.050),(.0768,.043)],((NAVY,WHI,NAVY) if winter else (TEAL,CREAM,TEAL))[k],28)
    for s in(-1,1):m.torus((s*.075,.128,-.315),(1,0,0),.051,.006,LEA,28,8,1.6);m.lathe((s*.115,.128,-.315),(s,0,0),[(0,.043),(.006,.036),(.003,.026),(.007,.014),(.003,.002)],CREAM,28)
    return m if NEW else wrecked(m,w,winter)
# --- Winteranzug: weiss-blaue Steppjacke, blaue Daunenhose, Lederstiefel, Kapuze mit Pelz
WHI=(228,234,242);FRO=(194,209,226);BLU=(40,100,200);NAVY=(26,48,108);SKY=(112,170,230);PUF=(50,104,198);PUFD=(32,68,146)
FURC=(240,228,208);FURD=(212,192,164);HID=(138,88,52);HIDD=(88,52,34)
def fur(m,path,r,n=1.0,seed=3):
    """Pelzkranz aus weichen, unregelmaessigen Wuelsten. path = geschlossener Ring"""
    rng=random.Random(seed);N=len(path);C=sum((V(p) for p in path),V((0,0,0)))/N
    m.tube(path,r*.80,FURD,10,closed=True)
    for i,p in enumerate(path):
        if not NEW and (i*7+seed)%5==0:continue
        d=(V(path[(i+1)%N])-V(path[i-1])).normalized();o=(V(p)-C);o=(o-d*o.dot(d)).normalized();b=d.cross(o)
        for k in range(2):
            a=rng.uniform(-.5,.5)+(k*1.9-.6);w=(o*cos(a)+b*sin(a)+d*rng.uniform(-.5,.5)).normalized();q=V(p)+(o*cos(a)+b*sin(a))*r*.45;l=r*rng.uniform(.85,1.2)
            m.tube([q,q+w*l*.55,q+w*l+V((0,-.12*l,0))],lambda t:r*.66*(1-.62*t**2),FURC if rng.random()<.75 else (252,247,238),6)
def worn(B):
    """Daunen: neu prall, nach dem Absturz platt und verknittert"""
    B.puff,B.crease=(1.0,.003) if NEW else (.85,.013);return B
def bring(B,y,off,n):return [B.at(tau*i/n,y,off) for i in range(n)]
def quilt(B,m,y0,y1,rows,col,puff,base,n=56,k=6,**kw):
    for j in range(rows):B.wrap(m,y0+(y1-y0)*j/rows,y0+(y1-y0)*(j+1)/rows,col(j) if callable(col) else col,puff,base,n,k,sharp=.45,**kw)
def wtorso(g):
    m=Mn("jacket%d1"%g);B,_=shape_torso(g);worn(B)
    B.wrap(m,-.150,.050,PUF,.012,0,72,10,(1,0),sharp=.4);B.line(m,[(0,.03),(0,-.06),(0,-.115)],.004,PUFD,.012)
    quilt(B,m,.090,.415,4,WHI,.022,.014,72,7)
    for k in range(1,4):B.ring(m,.090+.08125*k,.0045,SKY,.015,72)
    B.wrap(m,.415,.530,BLU,.022,.014,72,8,sharp=.45);B.ring(m,.415,.006,SKY,.018,72)
    # Seitenteile, Blende mit Knebeln, Taschen
    for s in(-1,1):
        B.patch(m,s*pi/2,.25,.085,.30,BLU,.010,.4,off=.030)
        B.patch(m,s*.66,.165,.086,.090,FRO,.012,.35,s*.10,off=.030);B.patch(m,s*.66,.206,.092,.026,FURC,.018,.6,s*.10,off=.030)
    B.patch(m,0,.255,.052,.31,FRO,.012,.25,off=.032)
    for y in(.135,.215):
        c=V(B.at(0,y,.052));m.tube([c+V((-.040,0,-.006)),c+V((.040,0,-.006))],.0034,HIDD,6);m.tube([c+V((-.024,0,0)),c+V((.024,0,0))],lambda t:.0050+.0045*sin(pi*t),HID,8)
    for y,r,t,c in((.520,.180,.028,BLU),(.553,.168,.022,WHI)):c_=.90 if g else 1.04;r*=c_;m.tube([(r*1.03*sin(tau*i/30),y,.004+r*.92*cos(tau*i/30)) for i in range(30)],t,c,10,closed=True)
    neck(m,g)
    belt(m,B,WHI,BLU,.024);fur(m,bring(B,.026,.018,26),.020)
    if not NEW:
        for a,y,w,h,c,tl in((.98,.300,.090,.080,MUST,.2),(-.62,.345,.070,.064,TEAL,-.25),(2.55,.190,.110,.090,RUST,.1),(-1.9,.300,.085,.095,(120,104,84),.15)):B.patch(m,a,y,w,h,c,.010,.35,tl,stitch=HIDD,off=.032)
        for a,y,w,h,sd,tl in((-1.05,.180,.075,.075,51,.4),(1.75,.330,.090,.070,52,-.3),(-2.6,.360,.080,.090,53,.2)):gash(m,B,.032,a,y,w,h,sd,tl,(WHI,SKY),(18,28,58))
        tape(m,B,.60,.110,.110,.034,.25);tape(m,B,-1.3,.400,.120,.036,-.3);tape(m,B,2.9,.300,.140,.036,.6)
        rags(m,B,.030,.030,26,.042,(FRO,WHI,(150,140,122)),54);rags(m,B,-.010,.012,18,.030,(PUF,PUFD),55)
    return grime(m,.85,21+g,(.20,-.10))
def warm_arm(s,g,part):
    q=armb(g);L="L" if s<0 else ""
    if part=="upper":
        m=Mn("newupper%d1%s"%(g,L));B=worn(upper_body(s,q))
        B.wrap(m,-.030,.098,BLU,.014,.012,44,8,(0,1),sharp=.4);B.ring(m,-.030,.0055,SKY,.015,44);quilt(B,m,-.255,-.030,2,WHI,.018,.012,44,7);quilt(B,m,-.335,-.255,2,FRO,.010,.007,44,4)
        if s<0:
            for k in range(3):
                t=pi*k/3;c=V(B.at(-pi/2,-.090,.031));d=V((0,cos(t),sin(t)))*.026;m.tube([c-d,c+d],.0042,SKY,6)
        if not NEW:
            B.patch(m,1.2 if s>0 else -.7,-.190,.070,.075,MUST if s>0 else RUST,.010,.35,.2,stitch=HIDD,off=.022)
            gash(m,B,.026,-.3 if s>0 else -2.4,-.110,.055,.075,61+s,.4,(WHI,SKY),(18,28,58));tape(m,B,2.6 if s>0 else .5,-.255,.090,.024,.3)
            rags(m,B,-.030,.024,12,.022,(BLU,NAVY),63+s)
        return grime(m,.95,23+s)
    m=Mn("newfore%d1%s"%(g,L));B=worn(fore_body(q))
    B.wrap(m,-.045,.062,FRO,.008,.006,44,8,(0,1),sharp=.4);quilt(B,m,-.225,-.045,2,WHI,.017,.010,44,7);fur(m,bring(B,-.238,.012,16),.017,seed=5+s)
    hand(m,s,HID);
    if s<0:
        armpanel(m,B,.036,WHI,BLU)
        for y in(-.062,-.172):B.ring(m,y,.007,NAVY,.026,44,8,1.4)
    if not NEW:
        if s>0:B.patch(m,1.3,-.110,.066,.074,TEAL,.010,.35,-.2,stitch=HIDD,off=.026);gash(m,B,.026,-.4,-.150,.050,.060,66,.2,(WHI,SKY),(18,28,58))
        else:tape(m,B,.7,-.120,.090,.028,.5)
        rags(m,B,-.236,.022,12,.030,(FRO,WHI),67+s)
    return grime(m,1.05,25+s,(-.12,-.34))
def wthigh(s,g):
    m=Mn("newthigh%d1%s"%(g,"L" if s<0 else ""));B=worn(thigh_body(1.08 if g else 1.07))
    quilt(B,m,-.345,.030,4,PUF,.020,.007,52,7);B.wrap(m,.030,.10,PUF,.010,.007,52,6,(0,1));quilt(B,m,-.455,-.345,2,PUFD,.010,.006,52,5)
    for k in range(4):B.ring(m,-.345+.09375*k,.0042,PUFD,.010,52,6)
    B.patch(m,.75*s,-.115,.088,.092,PUFD,.014,.4,off=.022);B.patch(m,.75*s,-.078,.092,.026,NAVY,.019,.5,off=.022)
    if not NEW:
        B.patch(m,.05*s,-.385,.115,.110,(HID if s>0 else RUST),.014,.4,.12*s,stitch=FURC,off=.016)
        gash(m,B,.024,(1.35 if s<0 else -.35),-.235,.060,.085,71+s,.3,(PUF,SKY),(14,22,48));B.patch(m,2.6*s,-.200,.080,.080,(120,104,84),.010,.35,.3,stitch=FURC,off=.024)
        tape(m,B,-.2*s,-.300,.110,.026,-.35*s)
    return grime(m,.95,27+s,(-.12,-.50))
def wshin(s,g,bare=False):
    m=Mn(("bareshin%d1%s" if bare else "newshin%d1%s")%(g,"L" if s<0 else ""));B=worn(shin_body(g))
    quilt(B,m,-.035,.065,2,PUFD,.010,.006,48,5)
    if bare:quilt(B,m,-.225,-.035,2,PUF,.006,.006,48,7);B.ring(m,-.130,.0042,PUFD,.008,48,6)
    m.ell((0,.02,0),(.05,.05,.05),PUFD,16,8)
    if bare:B.wrap(m,-.345,-.225,PUFD,.002,.004,48,4);return grime(m,1,29+s,(-.02,-.36))
    # Das Hosenbein endet auf dem Schaftrand des normalen Schuhs (newfoot<g>0, Oberkante bei y=-.262), innen steckt ein Futter
    quilt(B,m,-.236,-.035,3,PUF,.018,.006,48,7)
    for y in(-.102,-.169):B.ring(m,y,.0042,PUFD,.008,48,6)
    B.wrap(m,-.263,-.232,PUFD,.010,.005,48,6,(1,0),sharp=.35);B.ring(m,-.236,.0045,SKY,.009,48,6)
    m.loft([[(rx*sin(tau*i/20),y,rz*cos(tau*i/20)-.004) for i in range(20)] for y,rx,rz in((-.335,.040,.042),(-.300,.048,.051),(-.250,.052,.056))],PUFD)
    if not NEW:gash(m,B,.024,.9*s,-.110,.055,.070,75+s,-.3,(PUF,SKY),(14,22,48));rags(m,B,-.262,.014,13,.013,(PUFD,PUF),77+s);tape(m,B,-.5*s,-.205,.080,.024,.3)
    return grime(m,1.15,29+s,(-.02,-.36))
def wfoot(s,g):return foot(s,g,True)
HOOD_Y,HOOD_FRONT,HOOD_DEPTH,HOOD_WIDE,HOOD_TALL=.045,.122,.440,.300,.372
def hood_reach(t):
    b=t*pi/2;return (.93+.07*sin(min(1,t*2.2)*pi/2))*(max(0,cos(b))**.62 if t<1 else 0)
def hood_low(z):
    """tiefster Punkt der Kapuze: vorn am Kragen, hinten ueber dem Rueckengeraet"""
    return cr([(-.36,-.060),(-.20,-.085),(-.12,-.130),(.0,-.240),(.13,-.285)],z)[0]
def hood_shell(a,t,off=0):
    b=t*pi/2;r=hood_reach(t);z=HOOD_FRONT-HOOD_DEPTH*sin(b)**1.15-off*sin(b);up=cos(a)>0;c=cos(a)
    y=HOOD_Y+((HOOD_TALL+off)*r*c if up else -(HOOD_Y-hood_low(z)+off)*min(1,r*1.15)*abs(c)**.8)
    return ((HOOD_WIDE+off)*r*sin(a),y,z)
def polar():
    """Weite Kapuze, sie sitzt hinter der Stirn, davor sieht man die Haare"""
    m=Mn("polarHood");A=44;ts=[i/24 for i in range(25)]
    def part(a,b,c):
        U=[a+(b-a)*i/10 for i in range(11)];m.loft([[hood_shell(tau*i/A,min(t,.995),.016*max(0,sin(pi*(t-a)/(b-a)))**.5) for i in range(A)] for t in U],c,(0,b>=1))
    part(0,.30,WHI);part(.30,.62,BLU);part(.62,1,BLU)
    for t in(.30,.62):m.tube([hood_shell(tau*i/A,t,.004) for i in range(A)],.0055,SKY,6,closed=True)
    m.loft([[tuple(V(hood_shell(tau*i/A,min(t,.985)))*.955+V((0,.0015,.004))) for i in range(A)] for t in ts[::2]],NAVY,(0,1))
    R=[tuple(V(hood_shell(tau*i/40,0))*.965+V((0,.002,.014))) for i in range(40)];fur(m,R,.046,seed=8)
    for s in(-1,1):
        m.tube(smooth([(s*.190,-.235,.175),(s*.165,-.300,.205),(s*.115,-.345,.200)],4),.0048,HIDD,6);m.lathe((s*.115,-.340,.200),(0,-1,0),[(0,.007),(.010,.012),(.034,.012),(.042,.005)],HID,12)
    for y,rx,rz,z,t,c in((-.222,.186,.150,.024,.026,FRO),(-.256,.200,.160,.026,.026,BLU)):m.tube([(rx*sin(tau*i/30),y-.022*max(0,cos(tau*i/30))+.060*max(0,-cos(tau*i/30)),z+rz*cos(tau*i/30)) for i in range(30)],t,c,10,closed=True)
    if not NEW:
        T_=m.tree()
        for at,n,w,h,c,k in(((.20,.24,-.10),(.7,.7,-.1),.10,.085,MUST,.3),((-.10,.20,-.32),(-.3,.4,-1),.105,.09,RUST,-.2),((-.26,.06,-.06),(-1,.1,0),.08,.10,TEAL,.2)):
            P=[(w/2*math.copysign(abs(cos(q))**.4,cos(q)),h/2*math.copysign(abs(sin(q))**.4,sin(q))) for q in(tau*i/14 for i in range(14))];P=[(x*cos(k)-y*sin(k),x*sin(k)+y*cos(k)) for x,y in P];decal(m,T_,at,n,P,c,.006)
            for i in range(14):x,y=P[i];e=1/hypot(x,y);decal(m,T_,at,n,[(x*.86-y*e*.002,y*.86+x*e*.002),(x*1.14-y*e*.002,y*1.14+x*e*.002),(x*1.14+y*e*.002,y*1.14-x*e*.002),(x*.86+y*e*.002,y*.86-x*e*.002)],HIDD,.0075)
        for at,n,l,k in(((.10,.33,-.18),(.2,1,-.4),.12,.5),((.18,.02,-.28),(.8,0,-1),.10,-.6),((-.18,.30,-.02),(-.5,1,0),.09,.2)):
            scrape(m,T_,at,n,l,.030,k,WHI,.004);scrape(m,T_,at,n,l*.8,.016,k,(18,28,58),.0055)
    return grime(m,.95,41,(-.05,-.35))
def rip(name,B,off,spots):
    """Risse im Winteranzug, sie kommen mit schweren Verletzungen dazu"""
    m=Mo(name)
    for a,y,w,h,seed,tl in spots:gash(m,B,off,a,y,w,h,seed,tl,(WHI,WHI,SKY),(18,28,58))
    return m
def suits(g):
    r=[torso(g),wtorso(g)]
    for s in(1,-1):r+=[upper(s,g),fore(s,g),thigh(s,g),shin(s,g),foot(s,g),warm_arm(s,g,"upper"),warm_arm(s,g,"fore"),wthigh(s,g),wshin(s,g),wfoot(s,g)]
    return r
def build():
    global NEW
    r=[gauge(),coarse(pack,.42,0),coarse(pack,.42,1),polar()]
    for g in(0,1):
        r+=suits(g)+[face(g,k) for k in range(5)]+[beardkind(g,k) for k in range(5)]+[mark(g,k) for mark in(smear,scar) for k in(1,2,3)]
        for s in(1,-1):r+=[shin(s,g,True),wshin(s,g,True)]
        r.append(rip("sleeve%d"%g,upper_body(1,armb(g)),.032,[(2.3,-.085,.075,.110,5,.4),(.7,-.190,.055,.070,6,-.3)]))
    NEW=True
    r+=[coarse(pack,.42,0),coarse(pack,.42,1),polar()]+suits(0)+suits(1);NEW=False
    for k in(0,1,2,4,5):r+=[hair(k),hair(k,True)]
    B,_=shape_torso(0);O=.036
    r.append(rip("tear10",B,O,[(1.02,.235,.095,.120,11,.5),(2.02,.170,.110,.080,12,.2)]));r.append(rip("tear11",B,O,[(-.95,.270,.100,.130,13,-.4),(-2.05,.170,.120,.090,14,-.3)]))
    r.append(rip("tear12",B,O,[(.42,.180,.120,.080,15,.1),(-2.10,.330,.110,.130,16,.3),(2.12,.310,.100,.130,17,-.4)]));return r
