"""An original set of six orthographic miniature sets, viewed from the cabins.
The islands and transiting craft share the cabin's stepped diffuse material.
Three 12 x 8 camera tiles per row, with a waterline at y=7/8 of the cell.
"""
from pathlib import Path
import sys,math,random
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'08-perspective'))
from common import *
from mathutils import Matrix,Vector,Euler
s.render.resolution_x=2160;s.render.resolution_y=960
s.render.film_transparent=True;s.render.image_settings.color_mode='RGBA'
s.render.dither_intensity=0;s.render.image_settings.compression=48
s.eevee.taa_render_samples=48
cam.location=(0,-48,0);cam.rotation_euler=(m.pi*.5,0,0)
cam.data.type='ORTHO';cam.data.ortho_scale=36
s.render.filter_size=1.1
ls.linestyle.thickness=5.4
ls.linestyle.color=(.055,.084,.143)
ls.linestyle.alpha=.81
sun('Early sun',(-4.5,-4,8.1),3.26,True)
sun('Ocean bounce',(2.5,-3,2.3),.9,False)
spruce=paint('Pine shadow','426F76')
moss=paint('Pine needle','688D77')
pinegold=paint('Young tips','9DA76D')
sand=paint('Foreshore','DDB68A')
slate=paint('Slate','78899B')
fir=paint('Deep blue spruce','4F7B82')
surf=paint('Limestone','9AB6B4')
forest=paint('Juniper','558780')
far=paint('Turquoise cay','77A79A')
azure=paint('Islet','76959E')
lav=paint('Violet basalt','807790')
roof=paint('Warm tiles','BC7560')
lroof=paint('Evening roof','874E55')
painted=paint('Plaster','F1CD9F')
shell=paint('Pale wall','FCE6B9')
haze=paint('Dark orchard','585E74')
bungundy=paint('Claret','A65956')
coral=paint('Vermilion','C86A50')
cedar=paint('Ochre','D9A358')
portlight=paint('Cabin glass','638593')
seafoam=paint('Painted teal','4D8687')
opal=paint('Light grey','BBD1D2')
def begin():
    return set(s.objects)
def close(before,col,row,angle=0,pitch=0):
    t=Matrix.Translation((12*(col-1),0,1-row*8))@Matrix.Rotation(m.radians(pitch),4,'X')@Matrix.Rotation(m.radians(angle),4,'Z')
    b.context.view_layer.update()
    for o in set(s.objects)-before:
        o.matrix_world=t@o.matrix_world
    b.context.view_layer.update()
def rock(x,y,z,w,d,h,mat,rot=0):
    b.ops.mesh.primitive_ico_sphere_add(subdivisions=2,radius=1,location=(x,y,z))
    o=b.context.object;o.rotation_euler=(.14,.11*math.sin(x),rot)
    for v in o.data.vertices:
        f=1+.063*m.sin(6.28*v.co.x+x)*m.cos(3*v.co.y+y)
        v.co=Vector((v.co.x*w*f,v.co.y*d*f,v.co.z*h*f))
    return finish(o,'Worn coast',mat,0,False)
def conifer(x,z,h,tint=moss,y=-.28):
    cyl('Cedar trunk',(x,y,z+.17*h),.04*h,.4*h,deep,'z',.008)
    for i in range(3):
        cyl('Pine',(x+.013*i*h,y,z+(.37+i*.204)*h),(.252-.046*i)*h,.46*h,tint if i<2 else moss,'z',.028,.022*h)
def roofed(x,y,z,w,h,tint,top,tilt):
    old=begin()
    box('Coastal plaster',(0,0,h*.5),(w,.88*w,h),tint,.039)
    for j in (-1,1):
        o=box('Terracotta',(0,j*.272*w,h+.126*w),(1.146*w,.681*w,.085*w),top,.032)
        o.rotation_euler.x=-j*.48
    if w>.92:
        box('Chimney',(-w*.31,.104*w,h+.285*w),(.132*w,.16*w,.406*w),tint,.023)
        for k in (-1,1):
            box('Windows',(.221*w*k,-.445*w,h*.588),(.147*w,.032,.267*h),lamp,.018)
    else:box('Window',(0,-.445*w,h*.58),(.17*w,.036,.24*h),lamp,.018)
    b.context.view_layer.update()
    for o in set(s.objects)-old:
        o.matrix_world=Matrix.Translation((x,y,z))@Matrix.Rotation(tilt,4,'Z')@o.matrix_world
def hull(x,y,z,w,d,h,tint):
    # Rounded transom, deep keel, rising gunwale and a raked bow.
    rings=[(-.488,.34,.86,.2),(-.345,.467,.91,.022),(-.195,.499,.912,0),(.09,.494,.93,0),(.286,.379,.979,.06),(.429,.166,1.1,.357),(.492,.008,1.19,1.04)]
    pts=[];faces=[]
    for i,(a,r,top,low) in enumerate(rings):
        for v,t in [(-1,top),(-.907,top*.63+low*.37),(-.61,low),(.61,low),(.907,top*.63+low*.37),(1,top)]:
            pts.append((x+w*a,y+d*r*v,z+h*t))
        if i:
            for k in range(6):
                j=i*6+k;l=i*6+(k+1)%6;faces.append((j-6,l-6,l,j))
    faces.append(tuple(range(5,-1,-1)));faces.append(tuple(range(36,42)))
    me=b.data.meshes.new('Clinker');me.from_pydata(pts,[],faces);me.update()
    o=b.data.objects.new('Clinker',me);s.collection.objects.link(o);finish(o,'Clinker',tint,.035,True)
    tube('Gunwale',[(x+w*a,y-d*r,z+h*top) for a,r,top,low in rings],.065,white)
def motor(tint):
    hull(0,0,-.055,9.56,2.73,1.2,tint)
    box('Cabin shell',(-.27,0,1.77),(4.26,2.07,1.54),white,.22)
    for x in [-1.53,-.34,.85]:box('Cabin front',(x,-1.011,1.91),(.904,.17,.69),portlight,.12)
    box('Visor',(-.31,0,2.589),(4.785,2.4,.207),ink,.094)
    cyl('Exhaust',(-1.44,.18,3.02),.436,.98,cedar)
    cyl('Lip',(-1.44,.18,3.494),.446,.214,ink)
    cyl('Antenna',(.43,.35,3.417),.057,1.73,ink)
    box('Signal pennant',(.049,.346,3.926),(.85,.07,.408),coral,.032)
    ring('Ring',(-2.74,-1.207,1.075),.395,.11,coral,'y')
    for x in (2.42,3.16):cyl('Bow port',(x,-1.003,.89),.137,.18,ink,'y')
# A close, pine-topped granite outcrop.
old=begin()
rock(-1.86,.84,.3,3.51,1.27,2.31,slate)
rock(.74,.085,.106,2.927,1.49,1.193,sand,.13)
rock(-2.72,-.033,1.83,2.445,1.379,.76,moss)
rock(.214,.04,1.276,1.812,1.393,.64,forest)
rock(-3.039,-.621,.492,2.293,1.44,1.28,slate)
rock(3.731,-.43,.069,.84,1.21,.64,surf)
rock(5.037,-.19,-.05,.477,.54,.31,slate)
for x,z,h,t in [(-4.49,1.96,1.687,fir),(-3.272,2.255,3.48,spruce),(-2.196,2.269,2.074,moss),(-1.23,2.36,2.311,spruce),(.065,1.5,2.246,forest),(1.31,1.357,1.45,moss)]:
    conifer(x,z,h,t)
close(old,0,0)
# A sunny group of sea stacks, broken into several silhouettes.
old=begin()
for x,y,z,w,d,h,c in [
(-4.327,.29,.31,1.017,.715,.871,azure),(-2.947,.51,.21,1.127,.779,2.08,surf),
(-2.447,.29,1.748,1.068,1.222,.598,far),(-1.127,.034,.51,1.455,1.176,1.603,azure),
(-.543,.24,1.826,1.35,1.488,.736,forest),(1.057,.743,.17,1.842,1.684,3.499,surf),
(1.402,.022,3.03,1.416,1.151,.942,far),(2.113,-.48,2.793,1.415,.786,.678,forest),
(2.386,-.434,.63,1.491,.883,1.982,azure),(3.54,-.467,.302,1.023,1.311,.867,surf),
(4.87,-.34,.212,.574,.651,.434,azure)]:
    rock(x,y,z,w,d,h,c)
close(old,1,0)
# Houses amongst cypresses on a terraced southern coast.
old=begin()
rock(.65,1.16,.08,4.569,1.866,2.649,lav)
rock(-1.648,-.515,.02,3.346,1.367,.855,lav)
for i,(x,z,w,h) in enumerate([(-2.53,.487,1.17,1.091),(-1.258,.789,.851,1.389),(.232,1.16,1.651,1.417),(1.766,1.55,1.19,1.34),(3.537,1.132,1.315,1.098),(-.247,.332,1.23,.927),(1.24,.19,1.516,1.136),(2.997,.212,.87,1.182)]):
    roofed(x,-1.584+(1.046 if i<=4 else -.34),z,w,h,painted if i%3 else shell,roof if i%2 else lroof,.25*(-1)**i)
for i,(x,y,z,h) in enumerate([(-3.549,-.26,.75,1.694),(-.842,-.497,1.332,1.945),(2.548,.071,2.25,1.636),(2.967,.252,2.032,1.464),(4.471,-.514,.471,2.322)]):
    ball('Cypress',(x,y,z+.417*h),(.235,.275,h*.526),haze)
rock(3.108,-1.55,.082,2.365,1.39,.86,haze)
rock(-2.975,-2.686,.018,1.756,.738,.585,haze)
box('Quayside',(.137,-2.626,.103),(6.628,.747,.469),lav,.075)
close(old,2,0)
# Workboat, coastal ferry and pleasure launch. No permanently parked craft.
old=begin();motor(seafoam);close(old,0,1,7,5)
old=begin();hull(0,0,-.079,10.694,2.727,1.359,navy)
box('Passenger deck',(-.46,0,1.75),(7.177,2.173,1.243),white,.165)
box('Sun deck',(-.98,0,2.653),(4.687,1.978,.837),white,.175)
box('Upper glass',(-.47,-.93,2.726),(3.638,.14,.449),portlight,.047)
box('Upper roof',(-.791,0,3.069),(5.241,2,.167),coral,.051)
for j in range(6):
    box('Window',(-3.32+j*1.155,-1.062,1.837),(.717,.101,.551),seafoam,.112)
for x in (-2.496,-1.256):
    cyl('Funnel',(x,0,3.53),.396,1.024,coral)
    cyl('Band',(x,0,4.002),.405,.246,navy)
close(old,1,1,-8,5)
old=begin();hull(0,0,.024,9.727,2.982,1.358,coral)
box('Launch',(-.125,0,1.528),(5.347,2.166,.76),white,.129)
box('Covered glass',(-.393,.027,2.16),(3.611,1.693,.87),portlight,.222)
box('Round hardtop',(-.552,0,2.599),(4.661,2.098,.198),white,.068)
cyl('Aerial',(-.911,0,3.29),.046,1.307,navy)
box('Banner',(-1.282,0,3.726),(.827,.081,.341),seafoam,.041)
close(old,2,1,6,6)
s.render.filepath=str(out/'harbor.png')
b.ops.render.render(write_still=True)
