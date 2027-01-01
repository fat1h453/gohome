"""Blender --background --python Blender/build_running_gear.py.
Separiert die Radaufrufe der bestehenden Generatoren ohne die Originale zu verändern.
Die Räder behalten die jeweiligen lokalen Modellkoordinaten.
"""
import sys,os,struct
from pathlib import Path
sys.dont_write_bytecode=True
root=Path(__file__).resolve().parent
res=root.parent/'Unity/Assets/Resources'
def source(file,end):
    p=root/file
    scope={'__file__':str(p)}
    exec(compile(p.read_text(encoding='utf8').split(end)[0],str(p),'exec'),scope)
    return scope
pieces=[]
axes={}
def separate(s):
    car=s['Car']
    def intercepted(fn,tuple_pos=False):
        def draw(body,*args,**kwargs):
            key=body.name
            axle=axes.setdefault(key,[])
            pos=args[0] if tuple_pos else args[:3]
            wheel=car('w'+str(len(axle))+'_'+key)
            fn(wheel,*args,**kwargs)
            axle.append((*pos,args[1 if tuple_pos else 3]))
        return draw
    car.wheel=intercepted(car.wheel)
    if 'disc_wheel' in s:s['disc_wheel']=intercepted(s['disc_wheel'])
    if 'rim_wheel' in s:s['rim_wheel']=intercepted(s['rim_wheel'],True)
def export(s):
    for m in s['models']:
        if m.name not in axes and not m.name.startswith('w') or m.name=='waiterMirror':continue
        obj=m.build()
        if m.name in axes:obj.name='r_'+m.name
        pieces.append(obj)
s=source('build_vehicles.py','\n\njunk_car()\n')
separate(s)
for car,tone,trim,wing in [('sportCar',(226,48,62),'CREAM',True),('superCar',(250,186,40),'COAL',True),('luxCar',(48,176,184),'CREAM',False)]:
    s['racer'](car,s['rgb'](*tone),s[trim],wing)
for f in ['little_car','tow_car','big_rig','junk_car','junk_van','motor_bike','ride_toy','junk_plane','jet_plane','crane']:
    s[f]()
export(s)
s=source('build_planet.py','\nfinished = motorcycle()')
separate(s)
for f in ['lux_limo','waiter_car','police_car','police_van','airliner']:s[f]()
export(s)
# Gemeinsame Lacke und Anbauteile für fahrende und parkende Bewohner.
thin=s['thinned']
v=source('build_vehicles.py','\n\njunk_car()\n')
palette=[(38,90,204),(147,57,195),(234,75,140),(68,189,111),(238,121,40),(232,226,196),
         (40,48,68),(125,213,225),(149,32,55),(45,104,97),(198,220,72),(176,150,221)]
wheel=v["Car"].wheel
for j in range(24):
    i=j%12
    tone=palette[i]
    name='trim'+str(i)
    paint=v['rgb'](*tone)
    trim=[v['CHROME'],v['CREAM'],v['COAL'],v['MUSTARD']][i%4]
    v['Car'].wheel=wheel if j<12 else (lambda *a,**kw: None)
    v['racer'](name,paint,trim,i%3!=0)
    car=v['models'][-1]
    for side in (-1,1):
        if i%4 in (0,2):
            car.tube([(side*.91,.22,-.83),(side*.965,.185,0),(side*.91,.22,.87)],.047,trim,12)
        if i%4 in (1,2):
            car.lathe((side*.55,.315,-2.05),(0,0,-1),[(0,.072,trim),(.17,.085,trim),(.18,.059,v['INK']),(.06,0,v['INK'])],16)
        if i%4==3:
            car.tube([(side*.43,1.08,-1.02),(side*.42,1.27,-.78),(side*.42,1.29,-.16),(side*.42,1.13,.14)],.026,trim,10)
    obj=car.build()
    if j>=12:
        obj.name='r_'+name
        pieces.append(obj)
        continue
    far=thin(obj,.10)
    far.name=name+'~'
    pieces.extend([obj,far])
s['lumen'].save(str(res/'RunningGear.bytes'),pieces)
lines=['using UnityEngine;','','// Automatisch aus den Radpositionen der Blender-Modelle erzeugt.','public sealed partial class Fernlicht','{','    static readonly System.Collections.Generic.Dictionary<string, Vector4[]> AxleMap = new System.Collections.Generic.Dictionary<string, Vector4[]>','    {']
for name,axles in axes.items():
    lines.append('        ["'+name+'"] = new Vector4[] { '+', '.join('new Vector4('+', '.join('%gf'%v for v in axle)+')' for axle in axles)+' },')
lines+=['    };','}']
(res.parent/'Scripts/World/Fernlicht.AxleMap.cs').write_text('\n'.join(lines)+'\n',encoding='utf8')
