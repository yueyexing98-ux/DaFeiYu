"""Shared materials, cloth shapes, optics and scale checks for all three interiors."""
import bpy as b
import math as m
import sys
from pathlib import Path
from mathutils import Vector

args=sys.argv[sys.argv.index('--')+1:]
out=Path(args[0]);out.mkdir(parents=True,exist_ok=True)
b.ops.wm.read_factory_settings(use_empty=True)
s=b.context.scene
s.render.engine='BLENDER_EEVEE'
# Keep the local .blend path out of the PNG metadata.
s.render.use_stamp_filename=False
s.render.resolution_x=1304
s.render.resolution_y=1224
s.render.resolution_percentage=int(args[1]) if len(args)>1 else 100
s.eevee.taa_render_samples=96
s.eevee.shadow_ray_count=4
s.eevee.shadow_step_count=12
s.render.image_settings.file_format='PNG'
s.render.film_transparent=True
s.view_settings.view_transform='Standard'
s.render.use_freestyle=True
fs=s.view_layers[0].freestyle_settings
for unused in list(fs.linesets):fs.linesets.remove(unused)
ls=fs.linesets.new("Illustrated silhouette")
ls.select_crease=False
ls.select_border=True
ls.select_material_boundary=False
ls.select_silhouette=True
ls.select_external_contour=True
ls.linestyle.color=(.029,.042,.087)
ls.linestyle.alpha=.93
ls.linestyle.thickness=3.75*s.render.resolution_percentage/100
s.world=b.data.worlds.new('Skylight')
s.world.color=(.12,.15,.185)
tilt=m.radians(21)
b.ops.object.camera_add(location=(0,-17*m.cos(tilt),2.27+17*m.sin(tilt)),rotation=(m.pi/2-tilt,0,0))
cam=b.context.object
s.camera=cam;cam.data.type='ORTHO';cam.data.ortho_scale=8.15

def colour(h):
    return tuple(((int(h[i:i+2],16)/255+.055)/1.055)**2.4 for i in (0,2,4))+(1.,)
def paint(label,h,emissive=False):
    mat=b.data.materials.new(label)
    mat.diffuse_color=colour(h)
    nt=mat.node_tree
    nt.nodes.clear()
    def node(kind,x):
        t=nt.nodes.new('ShaderNode'+kind);t.location=(x,0);return t
    emit=node('Emission',330)
    nt.links.new(emit.outputs[0],node('OutputMaterial',540).inputs[0])
    if emissive:
        emit.inputs[0].default_value=colour(h)
        return mat
    diffuse=node('BsdfDiffuse',-620)
    diffuse.inputs['Color'].default_value=(1,1,1,1)
    rgb=node('ShaderToRGB',-390)
    nt.links.new(diffuse.outputs[0],rgb.inputs[0])
    stops=node('ValToRGB',-145)
    nt.links.new(rgb.outputs[0],stops.inputs[0])
    ramp=stops.color_ramp
    ramp.interpolation='CONSTANT'
    ramp.elements.remove(ramp.elements[1])
    base=colour(h)
    for k,(strength,factors) in enumerate([(0,(.39,.44,.57)),(.24,(.68,.70,.78)),(.45,(.84,.88,.94)),(.79,(1.03,1.,.995)),(.985,(1.13,1.08,1.04))]):
        stop=ramp.elements[0] if k==0 else ramp.elements.new(strength)
        stop.color=tuple(min(1.,base[i]*factors[i]+(.014 if i==2 else .004)) for i in range(3))+(1.,)
    nt.links.new(stops.outputs[0],emit.inputs[0])
    return mat

ink=paint('Midnight lacquer','304262'); navy=paint('Prussian blue','41577A')
wood=paint('Oak','D1A883'); light=paint('Pale ash','DDB98E'); dark=paint('Chestnut','A17259')
deep=paint('Warm umber','795547'); wall=paint('Sunwashed cedar','E4C7A4')
gold=paint('Brushed brass','D7AB68'); rim=paint('Brass edge','F0D09A')
white=paint('Milk enamel','FFF6E4'); sea=paint('Celadon','80ADA5'); teal=paint('Quilt shadow','517C83')
lilac=paint('Linen','DDE2E4'); cushion=paint('Pearl','F7EAD3')
lamp=paint('Lamp lens','FFE7B7',True); sky=paint('Morning sky','B3D0DE',True)
mist=paint('Cloud','E3EBE7',True); water=paint('Harbour','82A6B4',True)
dock=paint('Dock','867464',True); gull=paint('Seabird','FFFAEA',True)
wing=paint('Wing','97B1C7',True); sunlit=paint('Apricot','F4C789',True)

def finish(o,name,mat,r=0,smooth=False):
    o.name=name;o.data.materials.append(mat)
    if r:
        md=o.modifiers.new('Rolled edge','BEVEL');md.width=r;md.segments=5;md.harden_normals=True
        n=o.modifiers.new('Plane normals','WEIGHTED_NORMAL');n.keep_sharp=True
    if smooth:
        for p in o.data.polygons:p.use_smooth=True
    return o
def box(name,loc,dims,mat,r=.03):
    b.ops.mesh.primitive_cube_add(size=1,location=loc)
    o=b.context.object
    for v in o.data.vertices:v.co=Vector([v.co[i]*dims[i] for i in range(3)])
    return finish(o,name,mat,r)
def cyl(name,loc,rad,h,mat,axis='z',r=.015,top=None):
    rot={'x':(0,m.pi/2,0),'y':(m.pi/2,0,0),'z':(0,0,0)}[axis]
    b.ops.mesh.primitive_cone_add(vertices=72,radius1=rad,radius2=rad if top is None else top,depth=h,location=loc,rotation=rot)
    return finish(b.context.object,name,mat,r,True)
def ring(name,loc,major,minor,mat,axis='z'):
    rot={'x':(0,m.pi/2,0),'y':(m.pi/2,0,0),'z':(0,0,0)}[axis]
    b.ops.mesh.primitive_torus_add(major_radius=major,minor_radius=minor,major_segments=80,minor_segments=12,location=loc,rotation=rot)
    return finish(b.context.object,name,mat,0,True)
def ball(name,loc,dims,mat):
    b.ops.mesh.primitive_uv_sphere_add(segments=40,ring_count=24,location=loc)
    o=b.context.object;o.scale=dims
    return finish(o,name,mat,0,True)
def tube(name,pts,rad,mat):
    c=b.data.curves.new(name,'CURVE');c.dimensions='3D';c.bevel_depth=rad;c.bevel_resolution=4;c.use_fill_caps=True
    fit=c.splines.new('BEZIER');fit.bezier_points.add(len(pts)-1)
    for k,v in enumerate(fit.bezier_points):
        v.co=pts[k];v.handle_left_type=v.handle_right_type='AUTO'
    o=b.data.objects.new(name,c);s.collection.objects.link(o);o.data.materials.append(mat)
    return o

def fabric(name,pts,faces,material):
    me=b.data.meshes.new(name);me.from_pydata(pts,[],faces);me.update()
    o=b.data.objects.new(name,me);s.collection.objects.link(o)
    finish(o,name,material,0,True)
    sub=o.modifiers.new('Soft folds','SUBSURF');sub.levels=2;sub.render_levels=2
    return o
def pillow(loc,angle,span=(.905,1.04),tint=white):
    pts=[];faces=[];n=14
    for k in [-1,1]:
        for i in range(n+1):
            u=2*i/n-1
            for j in range(n+1):
                v=2*j/n-1
                z=(.018+.275*((1-u*u)*(1-v*v))**.55)*k
                z+=.046*u*v+.036*m.cos(u*7)*v**6+.028*m.sin(v*6)*u**4
                pts.append((u*span[0]*(.95+.095*v*v),v*span[1]*(.965+.035*u*u),z))
    N=(n+1)**2
    for i in range(n):
        for j in range(n):
            p=i*(n+1)+j;f=(p,p+n+1,p+n+2,p+1)
            faces.extend([tuple(reversed(f)),tuple(p+N for p in f)])
    ring=list(range(n+1))+[i*(n+1)+n for i in range(1,n+1)]+list(range(N-2,N-n-2,-1))+[i*(n+1) for i in range(n-1,0,-1)]
    for a,c in zip(ring,ring[1:]+ring[:1]):faces.append((a,a+N,c+N,c))
    o=fabric('Down pillow',pts,faces,tint);o.location=loc;o.rotation_euler=angle
    return o

def sun(name,loc,power,shadow):
    b.ops.object.light_add(type='SUN',location=loc)
    o=b.context.object;o.name=name;o.rotation_euler=(-Vector(loc)).to_track_quat('-Z','Y').to_euler()
    o.data.energy=power;o.data.angle=.035;o.data.use_shadow=shadow
def make_throw(x0,x1,y0,y1,top,base=sea,border=teal,piping=cushion):
    path=[(y1-.08,.05),(y1-.27,.114),(y1-.75,.15),(y0+1.75,.118),
        (y0+1.28,.16),(y0+.65,.124),(y0+.32,.145),(y0+.12,.128),
        (y0-.044,.078),(y0-.093,-.11),(y0-.125,-.30),
        (y0-.18,-.416),(y0-.177,-.51),(y0-.17,-.58)]
    pts=[];faces=[];n=32
    for j,(y,z) in enumerate(path):
        for i in range(n+1):
            q=i/n
            und=.046*m.cos(5*m.pi*q)+.022*m.sin(3*m.pi*q+j*.48)
            pts.append((x0+(x1-x0)*q+.026*m.sin(j*.63),
                y+und*(j>6),top+z+und+.064*q*q))
            if j*i:
                p=j*(n+1)+i
                faces.append((p-n-2,p-1,p,p-n-1))
    throw=fabric('Turned quilt',pts,faces,base)
    throw.data.materials.append(border);throw.data.materials.append(piping)
    for p in throw.data.polygons:
        j,i=divmod(p.index,n)
        if i>=29 or j>=12:p.material_index=1
        if i==27 or j==11:p.material_index=2
    solid=throw.modifiers.new('Binding','SOLIDIFY');solid.thickness=.055
    return throw

def standards(bays,d):
    s.render.resolution_x=1304*bays
    cam.data.type='PERSP'
    cam.data.lens=cam.data.sensor_width*d/(8.15*bays)
    cam.location=(0,-d*m.cos(tilt),2.27+d*m.sin(tilt))
    cam.data.shift_y=-.016/bays
    b.context.view_layer.update()

def measure(name,bays,bed,pad,sides,wall,ground=.064):
    import json
    from bpy_extras.object_utils import world_to_camera_view
    def view(x,y,z):
        uv=world_to_camera_view(s,cam,Vector((x,y,z)))
        return [round(uv.x*326*bays,6),round((1-uv.y)*306,6)]
    cx,cy,cz=bed.location
    lx,ly,lz=bed.dimensions
    z=cz+lz*.5
    x0=cx-.5*lx;x1=cx+.5*lx;y0=cy-.5*ly;y1=cy+.5*ly
    corners=[[x0,y0],[x1,y0],[x1,y1],[x0,y1]]
    box=[view(x,y,z) for x,y in corners]
    deck=[view(x,y,0) for x,y in corners]
    def invert(lo,hi,fun,target):
        for _ in range(42):
            mid=(lo+hi)*.5
            if fun(mid)>target:lo=mid
            else:hi=mid
        return (lo+hi)*.5
    foot=invert(-3,2,lambda y:view(0,y,ground)[1],238)
    # A standing line at the foot depth gives a true world height. Report
    # horizontal scale separately, so the size test can use the larger axis.
    top=invert(0,7,lambda z:view(0,foot,z)[1],238-173.484058082104)
    pitch=view(1,foot,ground)[0]-view(0,foot,ground)[0]
    px,py,pz=pad.location
    data=dict(name=name,bays=bays,dimensions=[lx,ly],bounds=[x0,x1,y0,y1],height=z,
        room=[-sides,sides,wall],cornerDips=box,floorDips=deck,pillowDips=view(px,py,pz),
        pillow=[px-x0,py-y0],footY=foot,floorDipsPerUnit=pitch,
        uprightDipsPerUnit=173.484058082104/(top-ground),worldHeight=top-ground)
    print('SCALE',json.dumps(data))
    (out/'geometry.json').write_text(json.dumps(data,indent=2),encoding='utf-8')
    assert x0>-sides and x1<sides and y1<wall and y0>foot+.65
    assert min(x for x,y in box)>(bays-1)*326 and max(x for x,y in box)<326*bays
    assert max(y for x,y in deck)<228
    assert lx>top-ground+.65 and ly>126.545/pitch+.2

def render(name):
    b.context.preferences.filepaths.save_version=0
    s.render.filepath='//'+name+'.png'
    s.render.use_file_extension=True
    b.ops.wm.save_as_mainfile(filepath=str(out/(name+'.blend')))
    if 'model-only' not in args:
        b.ops.render.render(write_still=True)
