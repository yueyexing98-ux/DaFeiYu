"""Window trim for the two new berth openings and the liner observation lounge."""
import bpy as b, math as m
from mathutils import Matrix,Vector

def refit(name,s):
    mats=b.data.materials
    def obj(n):return s.objects.get(n)
    def material(n):return mats[n]
    def hide(*names):
        for o in list(s.objects):
            if o.name.split('.')[0] in names:o.hide_render=True
    def cut(ob,tool):
        md=ob.modifiers.new('New glass opening','BOOLEAN')
        md.operation='DIFFERENCE';md.object=tool
        b.context.view_layer.objects.active=ob
        b.ops.object.modifier_apply(modifier=md.name)
        b.data.objects.remove(tool,do_unlink=True)
    def panel(label,x,y,z,w,h,d,r,mat):
        vs=[]
        for side in (-1,1):
            for sx,sz,a0 in ((1,1,0),(-1,1,90),(-1,-1,180),(1,-1,270)):
                for i in range(13):
                    a=m.radians(a0+i*7.5)
                    vs.append((x+sx*(w*.5-r)+r*m.cos(a),y+side*d*.5,z+sz*(h*.5-r)+r*m.sin(a)))
        n=len(vs)//2
        qs=[list(range(n)),list(reversed(range(n,2*n)))]
        for i in range(n):
            k=(i+1)%n
            qs.append((i,n+i,n+k,k))
        me=b.data.meshes.new(label);me.from_pydata(vs,[],qs);me.update()
        o=b.data.objects.new(label,me);s.collection.objects.link(o);me.materials.append(mat)
        return o
    ink=material('Midnight lacquer')
    gold=mats.get('Brass edge')
    def aperture(label,x,z,w,h,r,trim,bead,full=False):
        def hole():return panel('Glass cut',x,4.78,z,w,h,1.45,r,ink)
        cut(obj('Panelled wall'),hole())
        if full:
            for n in ('Dado','Chair rail','Toe'):cut(obj(n),hole())
        def ring(tag,y,lip,extra,d,mat):
            frame=panel(label+' '+tag,x,y,z,w+2*extra,h+2*extra,d,r+extra,mat)
            j=extra-lip
            cut(frame,panel('Rebate',x,y,z,w+2*j,h+2*j,d+.24,max(.015,r+j),ink))
        ring('joinery',4.64,.19,.135,.23,trim)
        ring('fillet',4.49,.054,.035,.08,bead)
        ring('rubber',4.426,.084,.012,.059,ink)
    if name=='yacht':
        hide('Blind frame','Shade','Louvre')
        aperture('Cabin glass',5.257,3.176,4.86,2.16,.319,material('Woven spruce'),material('Shell white'))
    if name=='liner':
        trim=material('Walnut')
        hide('Window reveal','Window fillet','Window gasket')
        # Centre the original sofa under the glass and expose the floor at both ends.
        cohort=('Settee base','Shadow line','Bench top','Upholstered back','Armrest','Armrest cap','Down pillow')
        for o in list(s.objects):
            if o.name.split('.')[0] not in cohort or o.location.x>-5:continue
            print('SOFA',o.name,tuple(o.location))
            x=o.location.x
            if 'Armrest' in o.name or 'pillow' in o.name:
                o.location.x=-9.11+(x+9.464)*.785
            else:
                o.location.x=-9.11+(x+9.464)*.802
                o.scale.x*=.802
            if 'Upholstered' in o.name:
                o.location.z-=.095
                o.scale.z*=.888
        aperture('Salon glass',-8.971,2.405,7.65,4.56,.235,trim,gold,True)
        # Two thin vertical glazing bars. The large middle pane stays clear.
        for x in (-11.428,-6.501):
            panel('Glazing bar',x,4.432,2.405,.083,4.529,.092,.018,ink)
            panel('Brass glint',x-.011,4.382,2.405,.019,4.469,.013,.006,gold)
        hide('Bed canopy','Padded head wall','Gilt arc','Sunray','Medallion')
        aperture('Owners glass',9.035,3.431,6.047,2.233,.735,trim,gold)
        # Keep a dark upholstered rail between the windowsill and bed.
        panel('Upholstered rail',9.035,4.595,2.011,6.461,.607,.154,.157,material('Velour'))
    b.context.view_layer.update()
