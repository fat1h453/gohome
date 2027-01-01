"""Blender -b --factory-startup --python Blender/build_clown.py"""
from pathlib import Path
import sys
sys.dont_write_bytecode=True
home=Path(__file__).resolve().parent
exec(compile((home/'build_highway.py').read_text(encoding='utf8').split('\n\ncar_hood()\n')[0],'build_highway.py','exec'))
red,cloth,linen=rgb(198,46,46),rgb(76,123,136),rgb(211,194,163)
m=Car('pierrot')
m.ball((0,.857,1.839),(.18,.161,.16),red,24,16)
m.ball((-.053,.917,1.978),(.036,.024,.016),CREAM,12,8)
m.ball((0,1.547,-.17),(.57,.118,.415),linen,28,12)
m.tube([(0,1.55,-.17),(.07,1.92,-.22),(.26,2.185,-.28),(.42,2.139,-.29)],[.398,.249,.114,.044],cloth,26)
m.ball((.441,2.135,-.29),(.121,.122,.119),red,18,10)
m.box((.082,1.814,.071),(.174,.18,.04),linen)
for i in range(4):m.box((.018+i*.042,1.89,.098),(.013,.05,.01),COAL)
for s in SIDES:
    for i in range(8):
        m.ball((s*(.595+.05*(i%2)),1.408+.052*(i%3),-.47+.113*i),(.125,.147,.117),red if i%2 else rgb(145,46,46),14,9)
    m.ball((s*.19,.407,1.95),(.19,.109,.081),cloth,16,10)
m.ball((0,.41,2.015),(.101,.09,.061),linen,14,9)
m=Car('pierrotBall')
m.ball((0,0,0),(.127,.127,.127),red,20,12)
m.tube([(0,-.021,0),(0,.021,0)],.132,linen,24)
lumen.save(str(home.parent/'Unity/Assets/Resources/Pierrot.bytes'),[m.build() for m in models])
