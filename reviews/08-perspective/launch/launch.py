from pathlib import Path
import sys
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parent.parent))
from common import *
# Bevel catches the key on the built-in joinery. All shapes are full meshes.
for n in range(13):
    box('Wide floorboard',(0,4.49-1.07*n,-.065),(9.45,1.068,.13),wood if n%4 else light,.014)
# A low-pile woven runner anchors the feet and echoes the bedding.
for h,rx,ry,mat in [(.032,2.40,1.49,teal),(.047,2.3,1.39,light),(.057,2.24,1.33,sea)]:
    run=cyl('Oval runner',(0,-.66,h),1,.014,mat,'z',0)
    run.scale=(rx,ry,1)
shell=set(s.objects)
back=box('Bulkhead',(0,3.92,2.6),(9.6,.26,5.35),wall,0)
xw=-2.29;zw=3.158
cut=cyl('Window cut',(xw,3.91,zw),1.05,1.65,ink,'y',0)
mod=back.modifiers.new('True porthole','BOOLEAN');mod.object=cut;mod.operation='DIFFERENCE'
b.context.view_layer.objects.active=back
b.ops.object.modifier_apply(modifier=mod.name)
b.data.objects.remove(cut,do_unlink=True)
for j in [-1,1]:
    box('Cabin side',(4.25*j,0,2.5),(.5,11,7),dark,.06)
    box('Knee',(3.89*j,3.57,2.53),(.27,.46,5.18),dark,.1)
    tube('Curved rib',[(3.92*j,3.5,3.32),(3.83*j,3.5,4.08),(3.37*j,3.5,4.56),(2.45*j,3.5,4.75)],.128,deep)
box('Lining',(0,3.91,5.87),(9.3,.26,1.41),wood,.04)
box('Roof beam',(0,3.51,5.31),(8.3,.46,.42),deep,.045)
box('Crown beam',(0,3.58,4.77),(8.35,.41,.35),dark,.075)
box('Cornice',(0,3.35,4.62),(8.23,.16,.08),wood,.035)
box('Toe board',(0,3.62,.15),(8.2,.25,.3),dark,.038)
box('Lower wainscot',(0,3.72,.62),(8.1,.13,1.13),sea,.02)
box('Chair rail',(0,3.6,1.2),(8.12,.23,.12),deep,.035)
for x in [-.84,.84]:
    box('Stile',(x,3.745,2.9),(.09,.142,3.41),wood,.02)
# The window is left open for the runtime sea and sky.
for rad,thick,y,mat in [(1.127,.145,3.70,deep),(1.11,.112,3.58,gold),(1.006,.052,3.52,ink),(1.20,.022,3.51,rim)]:
    ring('Port frame',(xw,y,zw),rad,thick,mat,'y')
for k in range(8):
    a=2*m.pi*k/8
    cyl('Brass rivet',(xw+1.115*m.cos(a),3.46,zw+1.115*m.sin(a)),.049,.046,rim,'y',.014)
for o in set(s.objects)-shell:
    if not o.name.startswith("Cabin side"):o.location.y+=.92
# Two drawers, a floating lip and an enamel kettle with a curved handle.
box('Tea chest',(-3.05,2.54,.73),(1.79,1.54,1.40),dark,.075)
box('Thick maple top',(-3.025,2.5,1.47),(1.91,1.79,.155),light,.06)
box('Apron',(-3.05,1.691,1.35),(1.79,.13,.128),deep)
for z in [.45,1.01]:
    box('Drawer',(-3.05,1.694,z),(1.64,.15,.516),wood,.06)
    box('Drawer pull',(-3.05,1.566,z+.05),(.57,.112,.102),gold,.04)
tray=set(s.objects)
cx=-3.395;cy=2.07
ball('Enamel belly',(cx,cy,1.936),(.46,.456,.37),white)
cyl('Foot',(cx,cy,1.594),.317,.082,ink)
ring('Blue trim',(cx,cy,2.154),.361,.033,navy)
ball('Lid',(cx,cy,2.19),(.341,.341,.105),sea)
ball('Porcelain knob',(cx,cy,2.318),(.091,.091,.07),ink)
tube('Handle',[(cx-.374,cy,2.065),(cx-.42,cy,2.364),(cx-.3,cy,2.61),(cx,cy,2.68),(cx+.3,cy,2.61),(cx+.42,cy,2.364),(cx+.374,cy,2.065)],.049,ink)
for j in [-1,1]:
    ball('Bail pivot',(cx+.39*j,cy,2.061),(.088,.075,.083),gold)
tube('Spout',[(cx+.31,cy,1.82),(cx+.50,cy,1.92),(cx+.645,cy,2.147),(cx+.747,cy,2.221)],.099,white)
spout=ring('Spout tip',(cx+.75,cy,2.225),.092,.019,ink)
spout.rotation_euler[1]=.833
cyl('Cup',(-2.235,1.999,1.73),.162,.36,sea,'z',.026,.207)
ring('Cup lip',(-2.235,1.999,1.909),.19,.021,white)
cyl('Tea',(-2.235,1.999,1.91),.167,.009,deep,'z',0)
ring('Cup ear',(-2.048,1.999,1.744),.104,.029,sea,'y')
pivot=Vector((-3.95,1.94,1.548))
for o in set(s.objects)-tray:
    o.location=pivot+(o.location-pivot)*.875
    o.scale*=.875
# The bunk and its slide-out storage stop before both the side rib and the
# cabinet front. The cupboard can open without hitting the foot board.
box('Berth base',(.94,2.41,.406),(5.59,3.655,.76),dark,.082)
for x in [-.44,2.32]:
    box('Storage',(x,.574,.419),(2.64,.119,.505),wood,.061)
    box('Drawer tab',(x,.461,.47),(.53,.11,.106),gold,.041)
box('Berth rail',(.94,2.411,.793),(5.75,3.825,.162),deep,.068)
box('Head board',(3.826,2.186,.896),(.153,3.56,1.675),dark,.07)
bed=box('Mattress',(.94,2.41,1.066),(5.60,3.68,.442),cushion,.17)
pad=pillow((2.53,2.41,1.606),(.078,-.172,-.042),(.995,1.252))
make_throw(-1.835,1.59,.57,4.25,1.287)
# A few books on a shallow wall shelf.
box('Shelf',(3.071,4.28,2.555),(1.22,.535,.109),dark,.032)
for i,(height,mat) in enumerate([(.51,navy),(.59,wood),(.466,sea)]):
    x=2.87+i*.205
    box('Cloth-bound volume',(x,4.295,2.609+height*.5),(.197,.351,height),mat,.022)
    box('Gilt band',(x,4.113,2.735),(.175,.022,.022),rim,.008)
# Cabin light with a domed enamel shade and separate diffuser.
cyl('Lamp cord',(1.997,3.242,4.808),.034,2.828,ink)
cyl('Socket',(1.997,3.242,3.508),.12,.287,gold)
cyl('Shade',(1.997,3.242,3.224),.469,.39,teal,'z',.056,.211)
ring('Rim',(1.997,3.242,3.044),.447,.034,gold)
ball('Glass',(1.997,3.242,3.015),(.274,.274,.272),lamp)
sun('Port key',(-3.1,-3.9,7.2),3.15,True)
sun('Sky bounce',(4,-4.3,1.5),.94,False)
b.ops.object.light_add(type='POINT',location=(1.997,3.23,2.71))
b.context.object.data.energy=5
b.context.object.data.use_shadow=False
b.context.object.data.color=(1,.84,.68)

standards(1,13.)
measure('launch',1,bed,pad,4,4.405)
render('launch')
