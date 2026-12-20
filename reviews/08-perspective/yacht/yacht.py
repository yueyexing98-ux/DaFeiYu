from pathlib import Path
import sys
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parent.parent))
from suites import *

# Daylight on the strait. One uninterrupted view ties the two rooms together.
back=surround(2,8.73,shell,milk,lilac,pine,white,brushed)
window(back,-4.77,3.246,5.76,2.229,brushed,milk,.843)
sofa(-5.19,5.635,fir,milk,pine,sea)
box('Cabinet',(-1.549,2.972,.733),(1.438,1.778,1.413),pine,.119)
box('Writing top',(-1.535,2.951,1.461),(1.563,1.88,.15),shell,.059)
block('Drawer',-1.549,2.049,.937,1.302,.811,.125,.087,white)
box('Latch',(-1.549,1.967,1.02),(.404,.112,.089),fir,.034)
for z,w,mat in [(1.574,.875,navy),(1.628,.838,page),(1.683,.875,navy)]:
    log=box('Logbook',(-1.714,2.696,z),(w,.748,.06),mat,.026);log.rotation_euler.z=-.123
cup(-1.23,3.29,1.539,white)
locker(.188,1.686,fir,milk,brushed)
# A row of padded, horizontal panels behind the berth. This side is private.
block('Blind frame',5.257,4.641,3.176,5.165,2.374,.215,.39,pine)
block('Shade',5.257,4.482,3.176,4.888,2.134,.119,.32,cushion)
for i in range(5):
    z=2.5+i*.338
    box('Louvre',(5.257,4.386,z),(4.637,.125,.128),shell,.052)
bed,pad=berth(4.425,5.941,3.839,fir,white,sea,pine,white)
sconce(1.773,3.48,brushed)
box('Side table',(8.028,2.966,.828),(.874,1.918,1.609),pine,.098)
box('Shelf',(8.028,2.957,1.668),(.962,2.015,.107),shell,.041)
runner(-4.05,-.689,2.895,1.306,blue,milk,milkblue)
runner(4.14,-.718,2.703,1.258,pine,white,sea)
sun('Sky softbox',(-1.63,-3.11,6.9),3.11,True)
sun('Sea bounce',(4,-4.3,1.5),1.12,False)
standards(2,21.)
measure('yacht',2,bed,pad,8.73,4.42)
render('yacht')
