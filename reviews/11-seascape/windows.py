"""Compile transparent cabin apertures and actual direct-light buffers from the original meshes.
Run with Blender in background, see render.ps1. No source .blend or original plate is modified.
"""
import bpy as b
from mathutils import Vector
from bpy_extras.object_utils import world_to_camera_view
from pathlib import Path
import sys, math
args=sys.argv[sys.argv.index('--')+1:]
folder=Path(args[0]);folder.mkdir(parents=True,exist_ok=True)
name=args[1]
s=b.context.scene
def where(vec):
    p=world_to_camera_view(s,s.camera,vec)
    return tuple(round(k,3) for k in (p.x*s.render.resolution_x/4,(1-p.y)*306))
def bounds(o):
    ps=[where(o.matrix_world@Vector(c)) for c in o.bound_box]
    return tuple((min(v),max(v)) for v in zip(*ps))
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).resolve().parent))
from joinery import refit
refit(name,s)
for o in s.objects:
    if 'glass rubber' in o.name:print("APERTURE",o.name,bounds(o))
s.render.film_transparent=True
s.render.use_stamp_filename=False
s.render.image_settings.file_format='PNG'
s.render.image_settings.color_mode='RGBA'
s.render.image_settings.compression=46
s.render.dither_intensity=0.0
s.render.resolution_percentage=100
s.render.filepath=str(folder/(name+'.png'))
if 'light' not in args:
    b.ops.render.render(write_still=True)
# A second physical lighting pass. Keep every piece of furniture, the wall and
# the window seal as shadow casters so the direct rays stop on the upholstery.
s.render.use_freestyle=False
s.world.use_nodes=False
s.world.color=(0,0,0)
for o in s.objects:
    if o.type=='LIGHT':o.hide_render=True
light={'launch':(-3.84,7.2,4.84),'yacht':(-2.08,7.36,5.21),'liner':(-3.55,8.5,4.69)}[name]
b.ops.object.light_add(type='SUN',location=light)
o=b.context.object;o.name="Light through the window"
o.rotation_euler=(-Vector(light)).to_track_quat('-Z','Y').to_euler()
o.data.energy=3.5
o.data.angle=math.radians(1.75)
o.data.use_shadow=True
s.eevee.taa_render_samples=64
s.eevee.shadow_ray_count=6
s.eevee.shadow_step_count=16
mat=b.data.materials.new('Receiver')
nt=mat.node_tree
nt.nodes.clear()
diff=nt.nodes.new('ShaderNodeBsdfDiffuse')
diff.inputs['Color'].default_value=(1,1,1,1)
out=nt.nodes.new('ShaderNodeOutputMaterial')
nt.links.new(diff.outputs[0],out.inputs[0])
for ob in s.objects:
    if ob.type in ('CURVE','MESH','SURFACE','FONT'):
        for slot in ob.material_slots:
            slot.material=mat
s.render.image_settings.color_mode='BW'
s.render.use_border=False
s.render.use_crop_to_border=True
s.render.border_min_x=0
s.render.border_max_x=1304/s.render.resolution_x
s.render.border_min_y=0
s.render.border_max_y=1
s.render.film_transparent=False
s.render.filepath=str(folder/(name+'-sun.png'))
b.ops.render.render(write_still=True)
