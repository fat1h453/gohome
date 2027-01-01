"""Blender -b --factory-startup --python Blender/build_press.py"""
from pathlib import Path
import sys
sys.dont_write_bytecode=True
home=Path(__file__).resolve().parent
exec(compile((home/'build_highway.py').read_text(encoding='utf8').split('\n\ncar_hood()\n')[0],'build_highway.py','exec'))
ocher,iron,oxide,slate=rgb(227,139,38),rgb(60,75,90),rgb(146,69,46),rgb(82,103,114)
m=Plain('crusherLine')
m.block((0,.63,0),(3.75,.42,26),iron)
for s in SIDES:
    m.block((s*1.82,.82,0),(.18,.34,26),ocher)
    for k in range(13):
        z=-12+2*k
        m.block((s*1.58,.27,z),(.23,.54,.24),STEEL)
        m.block((s*1.94,.76,z),(.088,.13,.86),HOT)
for k in range(32):
    m.lathe((-1.76,.86,-12.59+k*.8125),(1,0,0),[(0,.163,iron),(.2,.16,STEEL),(3.3,.16,STEEL),(3.52,.163,iron)],12)
for side in SIDES:
    m.block((side*2,2.4,-12.2),(.46,4.8,1.56),iron)
    m.block((side*2.26,2.21,-12.2),(.09,3.54,.48),GOLD)
m.block((0,4.58,-12.2),(4.5,.57,1.56),slate)
m.block((0,2.17,-12.97),(3.73,4.32,.08),COAL)
m=Plain('beltCleat')
m.block((0,0,0),(3.41,.054,.11),iron)
for side in SIDES:
    m.block((side*1.58,.04,0),(.28,.04,.12),GOLD)
m=Plain('scrapCrate')
m.block((0,.082,0),(3.2,.164,5.25),oxide,floor=True)
for side in SIDES:
    m.block((0,.54,side*2.59),(3.2,.75,.115),oxide)
    m.block((side*1.55,.325,0),(.11,.42,5.21),oxide)
    for k in range(9):
        m.block((side*1.55,.63,-2.5+.625*k),(.14,.96,.095),iron)
    m.block((side*1.55,1.1,0),(.14,.14,5.26),ocher)
    for k in range(8):
        m.block((side*1.615,.33,-2.3+k*.64),(.036,.24,.34),GOLD,(.35,0,0))
m=Plain('pressYardArm')
for side in SIDES:
    m.block((-5.7,3.42,side*1.64),(.55,5.56,.54),iron)
    m.block((-2.84,6.17,side*1.64),(6.37,.66,.5),ocher)
    m.tube([(-5.66,3.03,side*1.64),(-3.59,6.12,side*1.64)],.175,slate,12)
    m.turned((0,5.37,side*1.43),[(0,.46,iron),(.17,.48,GOLD),(.82,.46,slate),(1.2,.5,iron),(1.26,0,iron)],24)
    m.ball((0,6.69,side*1.43),.17,EMBER,12,8)
    for k in range(10):
        m.box((-5.64+.57*k,6.18,side*1.905),(.24,.59,.041),COAL,(0,0,.41))
m=Plain("ramChrome")
m.turned((0,0,0),[(0,.28,iron),(.06,.32,STEEL),(.1,.26,CHROME),(.98,.26,CHROME),(1,.31,iron)],24)
m=Plain("ramHead")
m.block((0,.235,0),(2.87,.47,4.88),iron,STEEL,floor=True)
for s in SIDES:
    for k in range(9):
        m.box((s*1.441,.248,-2.19+.55*k),(.027,.42,.28),GOLD,(.44,0,0))
    m.block((0,.28,2.46*s),(2.6,.083,.05),HOT)
FUEL,FUELLIGHT=rgb(255,154,31),rgb(255,204,73)
m=Plain("reserve")
m.block((0,0,0),(1.05,.51,.077),COAL)
for side in SIDES:
    for k in range(5):
        m.block((side*(k-2)*.178,0,.045*side),(.129,.255,.026),EMBER if k==0 else iron)
    m.block((0,0,.068*side),(.99,.035,.02),EMBER)
    for s in SIDES:
        m.block((0,s*.21,.054*side),(.975,.034,.024),STEEL)
m=Plain("fuelSplash")
m.ball((0,0,0),(.106,.164,.106),FUELLIGHT,10,7)
m.ball((.047,.07,.07),.034,CREAM,7,5)
m=Plain("fuelFlute")
m.turned((0,0,0),[(0,0,GOLD),(0,.169,GOLD),(.047,.14,CHROME),(.074,.038,GOLD),(.192,.038,GOLD),(.232,.165,GOLD),(.245,.211,GOLD),(.277,.211,FUEL),(.51,.28,FUEL),(.54,.288,GOLD),(.555,.286,GOLD),(.565,.263,FUELLIGHT),(.56,0,FUELLIGHT)],28)
for k in range(10):
    a=TAU*k/10
    m.tube([(.215*math.sin(a),.25,.215*math.cos(a)),(.287*math.sin(a),.54,.287*math.cos(a))],.012,CHROME,6)

m=Plain("bale")
for k in range(7):
    m.box((.055*math.sin(3*k),.075+.126*k,.073*math.cos(3*k)),(2.16,.18,2.64),[iron,oxide,STEEL,ocher][k%4],(0,.067*math.sin(k),0))
for s in SIDES:
    for k in range(9):
        m.box((s*1.1,.42+.17*math.sin(k*7),-.99+k*.25),(.13,.41,.42),[oxide,iron,CHROME][k%3],(.7*k,.12,.17))
    m.block((s*.69,.925,0),(.13,.06,2.93),CHROME)
    for q in SIDES:
        m.block((s*.69,.47,1.44*q),(.13,.92,.07),CHROME)
    m.torus((1.16*s,.42,.28),(1,0,0),.288,.097,COAL,18,8)
m=Plain("courierClaw")
for s in SIDES:
    m.tube([(0,.41,0),(s*1.44,.35,0),(s*1.44,-.7,0),(s*1.14,-.73,0)],.09,ocher,10)
    m.block((s*1.35,-.34,0),(.18,.47,.42),iron)
lumen.save(str(home.parent/'Unity/Assets/Resources/PressLine.bytes'),[m.build() for m in models])
