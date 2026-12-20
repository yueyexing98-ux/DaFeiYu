"""Connected rooms. Set and furnishings share one continuous floor and back wall."""
from common import *

milk=paint('Shell white','F4ECDA'); blue=paint('Atlantic slate','607790')
foam=paint('Wave wash','DEECE9',True);pine=paint('Woven spruce','648D8B')
fir=paint('Piping','46666E'); shell=paint('Bleached maple','DFC8A5')
cool=paint('Haze','C9D4DB',True);brushed=paint('Nickel','9AA9AF')
page=paint('Ivory paper','F9EDD8');rose=paint('Soft plum','9C7A80')
plum=paint('Walnut','694F50');walnut=paint('Rosewood','835F56')
satin=paint('Brushed velvet','727B99');milkblue=paint('Upholstery','9FB2B7')

def block(name,x,y,z,w,h,thick,r,mat):
    """Rounded rectangle with a flat constant-depth section."""
    pts=[];faces=[]
    for j in [-1,1]:
        for xx,zz,a0 in [(1,1,0),(-1,1,90),(-1,-1,180),(1,-1,270)]:
            for i in range(11):
                a=m.radians(a0+i*9)
                pts.append((x+(w/2-r)*xx+r*m.cos(a),y+j*thick*.5,z+(h/2-r)*zz+r*m.sin(a)))
    n=len(pts)//2
    faces=[list(range(n)),list(reversed(range(n,2*n)))]
    for i in range(n):
        j=(i+1)%n
        faces.append((i,n+i,n+j,j))
    me=b.data.meshes.new(name);me.from_pydata(pts,[],faces);me.update()
    o=b.data.objects.new(name,me);s.collection.objects.link(o)
    return finish(o,name,mat,0)
def rimmed(name,x,y,z,w,h,r,lip,mat,depth=.08):
    o=block(name,x,y,z,w,h,depth,r,mat)
    cut=block(name+' centre',x,y,z,w-2*lip,h-2*lip,depth+.35,max(.03,r-lip),ink)
    punch(o,cut)
    return o
def punch(o,cut):
    mod=o.modifiers.new('Opening','BOOLEAN');mod.object=cut;mod.operation='DIFFERENCE'
    b.context.view_layer.objects.active=o
    b.ops.object.modifier_apply(modifier=mod.name)
    b.data.objects.remove(cut,do_unlink=True)
def plane(name,points,mat):
    mesh=b.data.meshes.new(name);mesh.from_pydata(points,[],[list(range(len(points)))]);mesh.update()
    ob=b.data.objects.new(name,mesh);s.collection.objects.link(ob)
    return finish(ob,name,mat)
def runner(x,y,w,h,base,band,field):
    for k,(j,mat) in enumerate([(0,base),(.095,band),(.14,field)]):
        ob=cyl('Soft pile',(x,y,.027+.014*k),1,.014,mat,'z',0)
        ob.scale=(w-j,h-j,1)
def surround(bays,width,floor,wallMat,trim,waist,beam,detail):
    for n in range(13):
        box('Floor strake',(0,4.49-1.04*n,-.064),(width*2+.2,1.038,.128),floor,.009)
    back=box('Panelled wall',(0,4.93,2.94),(width*2+.2,.22,6.1),wallMat,0)
    for j in [-1,1]:
        box('Hull lining',(j*(width+.25),-.3,3),(.50,11,6.4),trim,.04)
        box('Upright',(j*(width-.15),4.625,2.51),(.31,.33,5.27),beam,.078)
        tube('Cabin rib',[(j*(width-.17),4.617,3.47),(j*(width-.26),4.617,4.15),
             (j*(width-.72),4.617,4.67),(j*(width-1.44),4.617,4.82)],.125,beam)
    box('Cornice',(0,4.59,5.43),(2*width,.55,1.03),beam,.10)
    box('Cap',(0,4.545,4.85),(2*width,.42,.2),trim,.06)
    box('Fillet',(0,4.35,4.803),(2*width,.065,.076),detail,.023)
    box('Dado',(0,4.69,.76),(2*width,.18,1.52),waist,.035)
    box('Chair rail',(0,4.545,1.53),(2*width,.24,.115),beam,.023)
    box('Toe',(0,4.55,.105),(2*width,.215,.21),beam,.023)
    return back
def window(back,x,z,w,h,trim,lip,rounding=.86):
    # The aperture is real, with thicker framing on the interior face.
    punch(back,block('Glazing recess',x,4.87,z,w,h,1.24,rounding,ink))
    rimmed('Window reveal',x,4.64,z,w+.42,h+.42,rounding+.19,.26,trim,.244)
    rimmed('Window fillet',x,4.491,z,w+.20,h+.20,rounding+.08,.085,lip,.084)
    rimmed('Window gasket',x,4.439,z,w+.052,h+.052,rounding+.021,.096,ink,.067)
def sofa(x,w,frame,seat,fabric,accent):
    y=2.88
    box('Settee base',(x,y,.412),(w-.15,2.36,.774),frame,.147)
    box('Shadow line',(x,y-.034,.254),(w-.05,2.37,.11),ink,.042)
    box('Bench top',(x,y,.907),(w-.38,2.31,.428),seat,.184)
    o=box('Upholstered back',(x,3.99,1.527),(w-.41,.68,1.71),fabric,.294)
    o.rotation_euler[0]=-.112
    for side in [-1,1]:
        xx=x+side*(w/2-.235)
        box('Armrest',(xx,2.857,.989),(.5,2.62,1.36),fabric,.227)
        box('Armrest cap',(xx,2.857,1.641),(.5,2.56,.15),seat,.070)
        pillow((xx-side*.816,2.835,1.576),(1.02,side*.22,side*.17),(.619,.642),accent if side>0 else seat)
def locker(x,w,outer,inner,pull):
    box('Tall cabinet',(x,3.616,2.352),(w,1.935,4.62),outer,.081)
    block('Panel',x,2.61,2.47,w-.237,3.95,.10,.17,inner)
    box('Cabinet plinth',(x,3.55,.13),(w+.09,1.988,.235),outer,.05)
    box('Latch plate',(x+.27,2.53,2.27),(.135,.088,.458),pull,.054)
    box('Top shadow',(x,3.57,4.664),(w+.098,2.13,.15),outer,.05)
def berth(x,w,depth,frame,inside,cover,edge,trim,luxury=False):
    front=.495
    y=front+.5*depth
    box('Bed platform',(x,y,.395),(w-.04,depth-.018,.764),frame,.095)
    for side in [-1,1]:
        xx=x+side*w*.244
        box('Locker drawer',(xx,front-.056,.394),(w*.466,.136,.52),inside,.053)
        box('Pull',(xx,front-.156,.466),(.62,.092,.103),trim,.028)
    box('Bed edge',(x,y,.814),(w+.117,depth+.108,.133),frame,.048)
    bed=box('Mattress',(x,y,1.092),(w,depth,.46),cushion,.20)
    px=x+w*.5-1.37
    if luxury:
        block('Bolster panel',x,4.366,1.996,w+.32,1.78,.279,.37,frame)
        block('Padded strip',x,4.196,2.04,w+.12,1.457,.156,.32,cover)
        for i in range(-3,4):
            ball('Covered button',(x+i*.738,4.102,2.259),(.069,.048,.069),trim)
        pillow((px+.21,y+.74,1.724),(.39,-.25,-.02),(.81,.86),lilac)
        pad=pillow((px-.024,y-.36,1.726),(.183,-.17,-.035),(.974,1.094))
    else:
        box('Bedhead',(x+w*.5+.104,y+.14,1.127),(.197,depth-.102,1.968),frame,.08)
        pad=pillow((px,y,1.677),(.152,-.22,-.045),(.999,1.153))
    make_throw(x-w*.5+.018,px-.86,front,front+depth,1.322,cover,edge,trim)
    return bed,pad
def cup(x,y,z,mat):
    cyl('Cup',(x,y,z+.19),.167,.372,mat,'z',.023,.207)
    ring('Cup rim',(x,y,z+.373),.188,.018,white)
    cyl('Coffee',(x,y,z+.375),.164,.008,deep,'z',0)
    ring('Handle',(x+.201,y,z+.201),.113,.032,mat,'y')
def point(x,y,z):
    b.ops.object.light_add(type='POINT',location=(x,y,z))
    l=b.context.object.data;l.energy=6;l.use_shadow=False;l.color=(1,.84,.68)
def sconce(x,z,material):
    block('Bracket',x,4.58,z-.22,.28,.673,.24,.116,material)
    tube('Stem',[(x,4.566,z-.48),(x,4.088,z-.41),(x,4.053,z-.14)],.048,material)
    cyl('Shaded lamp',(x,4.048,z+.131),.344,.551,lamp,'z',.036,.245)
    ring('Lower lip',(x,4.048,z-.132),.327,.019,material)
    ring('Upper lip',(x,4.048,z+.389),.234,.015,material)
    point(x,3.97,z-.2)
