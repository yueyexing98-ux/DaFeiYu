"""Rebuild the widget's fittings with the actual cabin shader and ink.
Run through render.ps1. Coordinates in each square use +Y up, origin centre.
"""
from pathlib import Path
import sys
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'08-perspective'))
from common import *
from mathutils import Matrix,Euler
from math import sin,cos,pi,radians
mode=args[2]
atlas={'fittings':(4,4,64,6),'tokens':(11,2,32,7),'ships':(2,2,100,5)}
nx,ny,unit,px=atlas[mode]
s.render.resolution_x=nx*unit*px
s.render.resolution_y=ny*unit*px
s.render.resolution_percentage=int(args[1])
s.eevee.taa_render_samples=48
s.eevee.shadow_ray_count=3
s.eevee.shadow_step_count=12
s.render.image_settings.color_mode='RGBA'
s.render.image_settings.color_depth='8'
s.render.image_settings.compression=40
s.render.dither_intensity=0
s.render.use_stamp=False
s.render.use_stamp_filename=False
s.render.filter_size=1.17
ls.linestyle.thickness=(1.02 if mode=='fittings' else .83 if mode=='ships' else 1.04)*px*s.render.resolution_percentage/100
ls.linestyle.alpha=.94
ls.linestyle.color=(.027,.039,.080)
cam.location=(0,0,45);cam.rotation_euler=(0,0,0);cam.data.clip_end=90
cam.data.ortho_scale=nx*unit/12
sun('Light from the port window',(-3.1,3.9,7.2),3.15,True)
sun('Sky bounce',(4,4.3,1.5),.94,False)
# Shared warm and cool accents alongside the original timber and bedding.
paper=paint('Logbook stock','FFF2DC')
page=paint('Unprinted page','FFFAEC')
mint=paint('Frosted mint','DDF1E8')
pearl=paint('Shell button','F4DDBB')
lagoon=paint('Glazed green','3C7774')
pinetree=paint('Marine enamel','315E61')
jade=paint('Turquoise gloss','79AFA1')
blue=paint('Dusk','577897')
cloud=paint('Shore mist','D3E2E1')
coral=paint('Pennant red','CE6962')
rose=paint('Tea rose','E39B9F')
lavender=paint('Dried lavender','9384A6')
tangerine=paint('Orange copper','D58B4B')
yellow=paint('Honey','F1C16B')
charcoal=paint('Blueprint ink','263856')
milk=paint('Light reflection','FFF8E6',True)

def cell(i,name,rot=(0,0,0)):
    global base,tag
    x=i%nx;y=i//nx
    assert x<nx and y<ny
    tag=name
    base=b.data.objects.new(str(i).zfill(2)+' '+tag,None)
    s.collection.objects.link(base)
    base.location=((x-(nx-1)*.5)*unit/12,((ny-1)*.5-y)*unit/12,0)
    base.scale=(1/12,)*3
    base.rotation_euler=tuple(map(radians,rot))
def parent(o):
    o.parent=base
    return o
def roundrect(w,h,r,n=7):
    r=min(w/2-.001,h/2-.001,r)
    pts=[]
    for k,(x,y) in enumerate([(1,1),(-1,1),(-1,-1),(1,-1)]):
        for j in range(n+1):
            a=(k+j/n)*pi*.5
            pts.append((x*(w*.5-r)+r*cos(a),y*(h*.5-r)+r*sin(a)))
    return pts
def prism(path,depth,mat,z,x=0,y=0,edge=.26,roll=0):
    n=len(path)
    area=sum(path[i-1][0]*p[1]-path[i-1][1]*p[0] for i,p in enumerate(path))
    if area<0:path=path[::-1]
    vec=[(u,v,d) for d in (-.5*depth,.5*depth) for u,v in path]
    faces=[tuple(reversed(range(n))),tuple(range(n,n*2))]
    for i in range(n):
        j=(i+1)%n
        faces.append((i,j,n+j,n+i))
    me=b.data.meshes.new(tag);me.from_pydata(vec,[],faces);me.update()
    o=b.data.objects.new(tag,me);s.collection.objects.link(o)
    o.location=(x,y,z);o.rotation_euler.z=radians(roll)
    return parent(finish(o,tag,mat,min(edge,depth*.485)))
def slab(x,y,z,w,h,depth,r,mat,edge=.23,roll=0):
    return prism(roundrect(w,h,r),depth,mat,z,x,y,edge,roll)
def disc(x,y,z,r,d,mat,edge=.22,axis='z',top=None):
    return parent(cyl(tag,(x,y,z),r,d,mat,axis,min(edge,d*.47),top))
def bead(x,y,z,w,h,d,mat,roll=0):
    o=parent(ball(tag,(x,y,z),(w,h,d),mat))
    o.rotation_euler.z=radians(roll)
    return o
def loop(x,y,z,r,t,mat,axis='z'):
    return parent(ring(tag,(x,y,z),r,t,mat,axis))
def wire(path,r,mat,z=0):
    return parent(tube(tag,[(p[0],p[1],p[2] if len(p)==3 else z) for p in path],r,mat))
def beam(x,y,X,Y,z,rad,mat):
    dx=X-x;dy=Y-y
    return slab((x+X)*.5,(y+Y)*.5,z,m.hypot(dx,dy)+rad*1.9,rad*2,rad*1.25,rad,mat,rad*.45,m.degrees(m.atan2(dy,dx)))
def star(x,y,z,r,mat,n=5,k=.51):
    return prism([(cos(pi*.5+pi*i/n)*r*(k if i%2 else 1),sin(pi*.5+pi*i/n)*r*(k if i%2 else 1)) for i in range(2*n)],1.5,mat,z,x,y,.27)
def pin(x,y,z=2.45):
    disc(x,y,z,.98,.66,gold,.21)
def trim_disk(mat,under=gold):
    disc(0,-.84,.0,29.38,2.42,ink,.68)
    disc(0,.28,1.43,28.52,1.9,under,.81)
    disc(0,.67,2.38,24.6,1.8,mat,.93)

def fittings():
    for i,(mat,edge,seat) in enumerate([(paper,light,dark),(page,wall,wood),(mint,sea,teal),(cream2,wood,deep)]):
        cell(i,'Joinery '+str(i))
        slab(0,-1,0,60.7,59.3,1.9,14,seat,.84)
        slab(0,.1,1.43,60.5,58.9,2.35,13.8,edge,1.11)
        slab(0,.60,2.89,53.35,51.9,1.6,10.4,mat,.68)
        # Embedded brass screw heads, sitting on the timber, not on text.
        if i==0:
            for x in (-25.15,25.15):
                for y in (-24.39,24.39):pin(x,y+.28,2.57)
    for i,(mat,baseMat) in enumerate([(lagoon,pinetree),(teal,ink),(sea,teal),(white,wood),
                                       (page,cushion),(mint,teal),(pearl,wood),(cloud,teal)]):
        cell(i+4,'Raised key '+str(i))
        slab(0,-1.43,0,59.6,57.65,2.9,15,baseMat,1.04)
        slab(0,1.13,2.13,59.7,56.8,3.6,15,mat,1.74)
    for i,(mat,baseMat) in enumerate([(white,gold),(lagoon,light),(paper,sea),(navy,light)]):
        cell(i+12,'Brass bezel '+str(i))
        trim_disk(mat,baseMat)

cream2=paint('Birch lid','FFE3B9')
if mode=='fittings':fittings()
else:exec(compile(Path(__file__).with_name(mode+'.py').read_text(encoding='utf-8'),mode+'.py','exec'))
b.context.preferences.filepaths.save_version=0
s.render.filepath=str(out/(mode+'.png'))
s.render.use_file_extension=True
b.ops.render.render(write_still=True)
print('RENDER OK',mode,len(s.objects))
