"""Generate two deterministic RGB24 game resources. Python 3, numpy, scipy.
Earth outline coordinates come from build_sky.py. Rows run from south to north.
"""
import ast
from pathlib import Path
import numpy as np
from scipy import ndimage as nd

HERE=Path(__file__).resolve().parent
RES=HERE.parent/'Unity/Assets/Resources'
W,H=4096,2048
y,x=np.indices((H,W),dtype='f')
lon=(x+.5)*(360/W)-180
lat=(y+.5)*(180/H)-90
sat=lambda v: np.clip(v,0,1)

def noise(seed,scale):
    rng=np.random.default_rng(seed)
    field=rng.standard_normal((H//scale,W//scale),dtype=np.float32)
    return nd.map_coordinates(field,(y/scale,x/scale),order=1,mode='grid-wrap')

def fbm(seed,scales):
    a=0
    for i,step in enumerate(scales):
        a=a+noise(seed+i,step)*(.64**i)
    return a

def peak(a,b,r,s):
    return np.exp(-((lon-a)/r)**2-((lat-b)/s)**2)

def outlines():
    defs={}
    for node in ast.parse((HERE/'build_sky.py').read_text(encoding='utf8')).body:
        if isinstance(node,ast.Assign) and getattr(node.targets[0],'id',None) in ('LAND','LAKES'):
            defs[node.targets[0].id]=ast.literal_eval(node.value)
    land=lat<(-69+4*np.sin(np.radians(3*lon)))
    for key in ('LAND','LAKES'):
        for poly in defs[key]:
            for j in range(max(0,int((min(t[1] for t in poly)+90)*W/360)),min(H,1+int((max(t[1] for t in poly)+90)*W/360))):
                b=lat[j,0]
                cross=sorted(a+(b-c)*(d-a)/(e-c) for (a,c),(d,e) in zip(poly,poly[1:]+poly[:1]) if (c>b)!=(e>b))
                for left,right in zip(cross[::2],cross[1::2]):
                    land[j,np.arange(round((left+180)*W/360),round((right+180)*W/360))%W]=key=='LAND'
    return land

def paint(home):
    seed=710 if home else 892
    large=fbm(seed,[128,64,32,16,8])
    little=fbm(seed+10,[8,4,2,1])
    grain=noise(seed+24,1)
    if home:
        land=outlines()
        offset=fbm(seed+30,[16,8,4,2,1])
        land=nd.map_coordinates(land,(y+offset*2.7,x+little*3.1),order=0,mode='grid-wrap')
    else:
        # Zentrale Landmasse mit Buchten und Inselbogen im Westen.
        a=lon+large*2.3+little*.55
        b=lat+fbm(900,[64,32,16,8,4])*2.4
        field=np.maximum.reduce([1-((a-7)/37)**2-(b/42)**2,
            1-((a-32)/19)**2-((b-8)/18)**2,
            1-((a+19)/17)**2-((b-23)/13)**2,
            1-((a+27)/14)**2-((b+23)/12)**2,
            1-((a+94)/28)**2-((b-8)/47)**2,
            1-((a-135)/36)**2-((b+16)/36)**2])
        field-=1.1*peak(-26,0,15,12)+.68*peak(23,30,11,7)
        land=(field+.16*large+.034*little>0)|(np.abs(lat)+large*3>70)
    # Periodische Küstenabstände und Schelf.
    pad=np.pad(land,((0,0),(180,180)),mode='wrap')
    shore=(nd.distance_transform_edt(pad)-nd.distance_transform_edt(~pad))[:,180:-180].astype('f')
    relief=fbm(seed+41,[32,16,8,4,2,1])
    mountains=sat(.6+.2*large-.33*np.abs(relief))
    if home:
        mountains*=sat(peak(86,32,27,9)+peak(-72,-18,6,36)+peak(-116,46,9,24)+peak(10,46,11,4)+peak(39,7,9,24)+.1)
    else:
        mountains*=sat(.4+peak(-7,-23,34,8)+peak(14,15,9,38))
    z=mountains*12+little*.44+grain*.16
    dy,dx=np.gradient(z)
    shade=np.clip(1+.15*dy-.12*dx,.48,1.38)
    depth=sat(-shore/95)
    def mix(c1,c2,t):
        t=sat(t)[...,None]
        return np.asarray(c1,'f')*(1-t)+np.asarray(c2,'f')*t
    sea=mix((35,180,185) if home else (40,222,210),(10,60,126) if home else (13,62,132),np.sqrt(depth))
    sea*=np.clip(1-.24*depth+.052*large+.02*little,.57,1.25)[...,None]
    sea=mix(sea,(177,248,241),sat(1+shore/3)*.65)
    if home:
        terrain=mix((19,87,62),(136,161,80),.16+np.abs(lat)/78+.113*large)
        desert=sat(1.65*peak(16,23,29,10)+1.55*peak(48,22,18,10)+1.58*peak(134,-25,19,10)+peak(85,41,40,9)+.6*peak(-111,34,14,9)+.065*large)
        terrain=mix(terrain,(223,178,107),desert)
        ice=sat((np.abs(lat)-65+large*2.3)/10+peak(-43,72,16,17)+mountains*.9)
    else:
        # Stabile Biomfarben auf der dem Anflug zugewandten Halbkugel.
        terrain=mix((9,79,56),(84,183,67),.53+.2*large+.09*little)
        desert=sat((a-12+.28*b+little)/6)
        fall=sat((b-10-.55*np.maximum(a,0)+little)/6)
        terrain=mix(terrain,mix((189,89,29),(255,169,41),.54+.22*little+.12*large),fall)
        dunes=np.sin(a*4+b*1.6+relief)
        terrain=mix(terrain,mix((214,137,65),(255,216,135),.49+.15*dunes+.13*large),desert)
        ice=sat((-b-10-.52*np.abs(a)+little)/6+sat((np.abs(lat)-56)/8))
    terrain=mix(terrain,(122,117,112),sat((mountains-.23)*2))
    terrain=mix(terrain,(245,217,154),sat(1-shore/4)*.85)
    terrain=mix(terrain,(216,236,250),sat(ice+sat((mountains-.52)*7)))
    terrain*=(shade*(1+.045*little+.035*large+.02*grain))[...,None]
    atlas=np.where(land[...,None],terrain,sea)
    atlas=mix(atlas,(224,242,252),sat((np.abs(lat)-82)/6))
    # Übergang auf dem Datumsmeridian.
    for i in range(7):
        avg=.5*(atlas[:,i]+atlas[:,-1-i])
        for j in (i,-1-i): atlas[:,j]=avg+(atlas[:,j]-avg)*(i/7)
    out=RES/('EarthAtlas.bytes' if home else 'LandingAtlas.bytes')
    np.clip(atlas,0,255).astype('uint8').tofile(out)
    print(out.name,out.stat().st_size,flush=True)

if __name__=='__main__':
    paint(True)
    paint(False)
