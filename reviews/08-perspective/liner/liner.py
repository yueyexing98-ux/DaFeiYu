from pathlib import Path
import sys
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parent.parent))
from suites import *

# Quiet art-deco suite. The three areas share the horizon and the same boards.
fawn=paint('Pale panelling','D6BAB2');merlot=paint('Velour','866077')
back=surround(3,13.02,wood,fawn,plum,walnut,ink,gold)
window(back,-9.165,3.225,6.27,2.272,plum,rim,.996)
sofa(-9.464,6.618,plum,milk,satin,rose)
for x in [-4.796,4.782]:
    box('Column',(x,4.339,2.436),(.662,.806,4.845),plum,.094)
    for side in [-1,1]:
        box('Fluted inlay',(x+side*.221,3.94,2.48),(.056,.09,4.438),gold,.022)
    for z in [.211,4.565]:
        box('Capital',(x,4.26,z),(.944,.93,.367),ink,.066)
        box('Gilt fileting',(x,4.205,z),(.959,.956,.063),rim,.012)
    # A quiet rounded wall light faces the passage between the bays.
    fixtures=set(s.objects)
    sconce(x,3.37,gold)
    for o in set(s.objects)-fixtures:o.location.y-=.813
# A compact upright with a separate keyboard, music rest and leather bench.
x=-.96
box('Soundboard',(x,3.861,1.593),(5.323,1.196,3.12),ink,.104)
block('Fallboard',x,3.221,2.415,5.071,1.119,.139,.158,navy)
rimmed('Piano inlay',x,3.133,2.406,4.918,.976,.125,.045,gold)
box('Top',(x,3.718,3.144),(5.456,1.63,.154),navy,.067)
box('Gilding',(x,2.909,3.12),(5.361,.066,.054),gold,.019)
box('Keybed',(x,2.729,1.403),(5.344,1.205,.239),ink,.06)
box('Front rail',(x,2.138,1.428),(5.278,.071,.085),gold,.013)
for side in [-1,1]:
    xx=x+side*2.495
    box('Key block',(xx,2.613,1.611),(.297,1.091,.329),navy,.054)
    cyl('Column leg',(xx,2.481,.768),.108,1.292,ink)
    cyl('Foot',(xx,2.481,.144),.164,.194,gold)
    box('Leg rail',(xx,3.128,.117),(.342,1.759,.186),ink,.033)
for j in range(28):
    xx=x+(j-13.5)*.166
    box('Ivory',(xx,2.653,1.641),(.164,1.037,.206),white,.016)
    if j%7 not in [2,6]:
        box('Ebony',(xx+.083,2.811,1.802),(.092,.622,.139),ink,.014)
for j in [-1,0,1]:
    box('Pedal',(x+j*.293,2.978,.212),(.169,.697,.085),gold,.034)
box('Music stand',(x,2.988,2.033),(1.926,.301,.08),plum,.032)
for j in [-1,1]:
    xx=x+j*.375
    ob=box('Music book',(xx,2.98,2.44),(.761,.113,.772),page,.026)
    ob.rotation_euler[2]=j*.111
    for z in [2.275,2.398,2.527,2.645]:
        ln=box('Stave',(xx,2.911,z),(.524,.021,.029),deep,.008)
        ln.rotation_euler.z=j*.111
for j in [-1,1]:
    for k in [-1,1]:box('Bench leg',(x+j*.837,1.181+k*.242,.363),(.126,.145,.681),plum,.039)
box('Piano stool',(x,1.175,.651),(1.998,.83,.166),plum,.035)
box('Velvet seat',(x,1.175,.822),(2.072,.879,.303),rose,.144)
locker(3.035,1.796,plum,walnut,gold)
rimmed('Marquetry',3.035,2.534,2.479,1.375,3.562,.206,.038,gold)
# Separate sleeping area with a fitted head wall and brass bedside lights.
bx=9.035
block('Bed canopy',bx,4.62,3.085,6.58,3.195,.174,1.13,plum)
block('Padded head wall',bx,4.486,3.085,6.29,2.936,.124,1.04,merlot)
rimmed('Gilt arc',bx,4.409,3.085,6.09,2.808,.944,.048,rim)
for i in range(-2,3):
    o=box('Sunray',(bx+i*.294,4.372,3.498),(.063,.08,.992-.152*abs(i)),gold,.025)
    o.rotation_euler.y=i*.291
ball('Medallion',(bx,4.315,3.035),(.294,.079,.294),rim)
bed,pad=berth(bx,6.238,3.86,plum,walnut,satin,navy,rim,True)
for x in [6.442,11.649]:
    sconce(x,3.446,gold)
runner(-8.136,-.747,3.199,1.264,plum,rim,rose)
runner(.011,-.747,2.875,1.264,ink,gold,satin)
runner(8.201,-.782,3.148,1.258,ink,rim,rose)
sun('Evening',(-1.95,-4.56,7.54),2.973,True)
sun('Soft bounce',(6.0,-5.663,3.33),1.159,False)
standards(3,30.)
measure('liner',3,bed,pad,13.02,4.419)
render('liner')
