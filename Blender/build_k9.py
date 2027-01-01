"""Blender -b --factory-startup --python Blender/build_k9.py"""
from pathlib import Path
import sys
sys.dont_write_bytecode=True
home=Path(__file__).resolve().parent
exec(compile((home/'build_highway.py').read_text(encoding='utf8').split('\n\ncar_hood()\n')[0],'build_highway.py','exec'))
tan,black,fur,pink,navy=rgb(200,132,68),rgb(38,31,34),rgb(136,76,41),rgb(218,105,110),rgb(30,55,104)
m=Car('k9Coat')
for s in SIDES:
    m.ball((.555*s,.946,1.859),(.214,.073,.135),tan,16,8)
    m.ball((.45*s,.68,1.84),(.145,.25,.19),black,14,9)
    m.tube([(.88*s,.53,-.7),(.935*s,.515,-.35),(.931*s,.52,.73)],[.049,.057,.032],tan,9)
    m.ball((.894*s,.729,-.27),(.051,.185,.187),navy,14,9)
    m.ball((.942*s,.695,-.27),(.027,.073,.078),GOLD,12,8)
    for j in range(3):m.ball((.94*s,.78+.021*(j==1),-.27+.065*(j-1)),(.022,.035,.026),GOLD,10,7)
    for j in range(3):
        m.tube([(s*.73,.76,.91+.11*j),(s*.85,.552,.96+.11*j)],.025,tan,7)
m.tube([(-.33,.81,1.91),(0,.96,1.78),(.33,.81,1.91)],.07,black,12)
m=Car('k9Ear')
m.tube([(0,0,0),(.042,.23,.015),(.116,.51,.054),(.17,.736,.04),(.16,.794,.03)],[.182,.203,.146,.055,.013],black,18)
m.tube([(.031,.14,.123),(.062,.29,.145),(.134,.507,.163),(.173,.705,.092)],[.124,.126,.069,.009],tan,16)
m=Car('k9Nose')
for side in SIDES:
    m.ball((side*.15,0,.13),(.206,.146,.243),tan,20,12)
    m.ball((side*.058,.127,.361),(.107,.075,.106),black,18,11)
    m.ball((side*.077,.119,.45),(.037,.022,.021),INK,12,8)
    for i in range(3):
        m.ball((side*(.14+i*.051),.015+.025*(i%2),.363-.018*i),.014,black,8,6)
m.ball((0,.176,.387),(.047,.017,.024),STEEL,10,7)
m=Car("k9Jaw")
m.ball((0,0,.14),(.235,.08,.23),fur,18,10)
m.ball((0,.044,.177),(.211,.055,.196),black,16,9)
m.ball((0,.066,.291),(.102,.039,.159),pink,18,9)
for side in SIDES:
    m.tube([(side*.151,.044,.248),(side*.154,.133,.234)],[.034,.006],CREAM,10)
m=Car('k9Tail')
m.tube([(0,0,0),(0,.11,-.26),(0,.43,-.58),(0,.66,-.67),(0,.78,-.63)],[.087,.122,.128,.09,.033],fur,14)
m.tube([(0,.607,-.659),(0,.746,-.66),(0,.917,-.55)],[.108,.086,.013],black,14)
lumen.save(str(home.parent/'Unity/Assets/Resources/K9Models.bytes'),[m.build() for m in models])
