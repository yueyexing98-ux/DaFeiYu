"""Build the fish as orthographic reliefs with curved skins, articulated fins,
raised markings and an illustrated silhouette. No image input. Run in Blender.
"""
import bpy as b, math, sys, random
from math import sin,cos,pi,sqrt,atan2,exp
from mathutils import Vector,geometry
from pathlib import Path
from functools import lru_cache
sys.dont_write_bytecode=True
sys.path.insert(0,str(Path(__file__).parent))
from species import species

INK="24324C"; DARK="182843"; MILK="FFF4D4";GOLD="F5BC59";WHITE="FFFEEF"
@lru_cache(None)
def color(c):
    if isinstance(c,tuple):return c
    return tuple(int(c[i:i+2],16) for i in (0,2,4))
def mix(a,b,t):
    a=color(a);b=color(b);return tuple(round(x+(y-x)*t) for x,y in zip(a,b))
@lru_cache(None)
def linear(a):
    return tuple(((min(255,max(0,x))/255+.055)/1.055)**2.4 for x in color(a))+(1.,)
def interp(a,b,t):
    return tuple(x+(y-x)*t for x,y in zip(a,b))
def clamp(x):return max(0,min(x,1))
def ramp(a,b,t):
    u=clamp((t-a)/(b-a));return u*u*(3-2*u)
def bezier(points,n=12):
    out=[]
    for i in range(n+1):
        a=points
        while len(a)>1:a=[interp(p,q,i/n) for p,q in zip(a,a[1:])]
        out.append(a[0])
    return out
def curve(path):
    out=[path[0]]
    for p in path[1:]:
        if len(p)==2:out.append(p);continue
        line=[out[-1]]+list(zip(p[::2],p[1::2]))
        out.extend(bezier(line)[1:])
    return out
def ellipse(x,z,w,h,n=32,angle=0):
    a=math.radians(angle)
    return [(x+w*cos(t)*cos(a)-h*sin(t)*sin(a),z+h*sin(t)*cos(a)+w*cos(t)*sin(a)) for t in (2*pi*i/n for i in range(n))]
# The side camera looks from -Y. Depth increases toward the sightline.
class Sculpt:
    def __init__(self):
        self.vertices=[];self.colors=[];self.faces=[]
    def vertex(self,x,z,d,c):
        self.vertices.append((x,-d,z));self.colors.extend(linear(c))
        return len(self.vertices)-1
    def polygon(self,points,d,c):
        if len(points)<3:return
        vv=[Vector((x,z,0)) for x,z in points]
        faces=geometry.tessellate_polygon([vv])
        offset=len(self.vertices)
        for x,z in points:self.vertex(x,z,d,c)
        for f in faces:
            self.faces.append(tuple(offset+(v if type(v)==int else vv.index(v)) for v in f))
    def line(self,path,d,c,w=.91,ends=.63,closed=False):
        ps=curve(path)
        n=len(ps); off=len(self.vertices)
        for i,(x,z) in enumerate(ps):
            a=ps[(i-1)%n] if closed or i else ps[i]
            b=ps[(i+1)%n] if closed or i<n-1 else ps[i]
            theta=atan2(b[1]-a[1],b[0]-a[0])
            width=.5*w*(1 if closed else ends+(1-ends)*max(0,sin(pi*i/(n-1)))**.65)
            for j in (-1,1):self.vertex(x-sin(theta)*width*j,z+cos(theta)*width*j,d,c)
        for i in range(n if closed else n-1):
            j=(i+1)%n;self.faces.append(tuple(off+a for a in (2*i,2*i+1,2*j+1,2*j)))
    def patch(self,path,d,c,edge=None,w=1.15):
        ps=curve(path)
        self.polygon(ps,d,c)
        if edge:self.line(ps,d+.043,edge,w,1,True)
    def spot(self,x,z,w,h,d,c,angle=0,edge=None,lw=.56):
        ps=ellipse(x,z,w,h,28,angle);self.polygon(ps,d,c)
        if edge:self.line(ps,d+.06,edge,lw,1,True)
    def foil(self,path,d,c,width=1.13,lit=.26):
        # The fin has a raised, bevelled leading edge and separate webbing.
        p=curve(path)
        self.polygon(p,d,c)
        q=interp(p[0],p[-1],.5)
        high=[interp(q,pt,.73) for pt in p]
        self.polygon(high,d+.04,mix(c,MILK,lit))
        self.line(p,d+.085,INK,width,1,True)
        self.line(p[:max(2,len(p)//3)],d+.117,mix(c,WHITE,.47),width*.48,.33)
    def finish(self,group,i,j):
        vs=self.vertices
        x0,x1=min(x for x,y,z in vs),max(x for x,y,z in vs)
        z0,z1=min(z for x,y,z in vs),max(z for x,y,z in vs)
        scale=min(99.3/(x1-x0),57/(z1-z0))
        offsetX=(i-1.5)*108;offsetZ=(1-j)*64.8
        offset=len(group.vertices)
        for x,y,z in vs:group.vertices.append(((x-(x1+x0)/2)*scale+offsetX,y,(z-(z1+z0)/2)*scale+offsetZ))
        group.colors.extend(self.colors)
        for f in self.faces:group.faces.append(tuple(offset+k for k in f))
    def link(self,name,material):
        me=b.data.meshes.new(name);me.from_pydata(self.vertices,[],self.faces);me.update()
        pigment=me.color_attributes.new(name="Enamel",type='FLOAT_COLOR',domain='POINT')
        pigment.data.foreach_set('color',self.colors)
        me.materials.append(material)
        ob=b.data.objects.new(name,me);b.context.scene.collection.objects.link(ob)
        return ob

# Stations from snout to peduncle. A monotone cubic through them gives each
# species its own head angle, flank depth, tail stock and swim line.
stations=[0,.024,.085,.18,.33,.47,.64,.80,.94,1]
styles={
 'jack': ([.07,.231,.479,.724,.964,1,.821,.475,.211,.145],[.02,.01,0,.009,.02,.046,.08,.105,.149,.195]),
 'perch': ([.1,.26,.51,.8,1,.99,.83,.51,.27,.245],[.03,.015,.04,.01,0,.01,.01,0,.01,.04]),
 'trout': ([.12,.28,.49,.78,.96,.99,.85,.55,.31,.27],[.17,.13,.07,.035,0,0,.01,.012,.063,.13]),
 'snap': ([.08,.24,.52,.86,1,.98,.76,.43,.24,.215],[-.13,-.12,-.02,.03,.04,.02,0,.014,.014,.08]),
 'rock': ([.21,.41,.71,.89,1,.96,.77,.61,.36,.32],[.04,.025,.01,.03,.045,.014,0,.005,.005,.02]),
 'dorado': ([.19,.47,.82,.99,1,.89,.69,.4,.21,.145],[.14,.17,.21,.14,.09,.06,.04,.04,.125,.19]),
 'silver': ([.08,.26,.55,.75,.94,1,.83,.51,.26,.19],[.14,.10,.06,.015,0,.018,.03,.065,.11,.16]),
 'disk': ([.06,.26,.53,.8,.971,1,.898,.61,.225,.12],[-.11,-.09,-.04,-.02,0,.015,.018,.035,.041,.069]),
 'tuna': ([.065,.205,.45,.726,.973,1,.83,.47,.174,.132],[.05,.04,.01,0,0,.026,.053,.08,.094,.132]),
 'sword': ([.1,.19,.45,.71,.97,.985,.74,.4,.198,.145],[.13,.1,.07,.04,.03,.01,.04,.07,.12,.19]),
 'bill': ([.10,.24,.46,.74,.954,.993,.811,.51,.18,.163],[.14,.13,.09,.04,.02,0,.01,.055,.12,.2]),
 'hump': ([.085,.24,.47,.71,.94,1,.77,.44,.24,.195],[.16,.065,-.056,-.091,.046,.192,.13,.11,.12,.15]),
 'long': ([.059,.19,.44,.72,.95,1,.86,.51,.21,.18],[.035,.03,.01,0,.01,.03,.05,.089,.18,.29]),
 'file': ([.056,.16,.383,.64,.945,1,.72,.42,.205,.16],[-.06,-.05,.03,.07,.02,0,0,.03,.05,.074]),
 'tile': ([.15,.36,.682,.89,.98,1,.87,.63,.37,.33],[.03,.04,.08,.06,.02,0,.016,.016,.023,.076]),
 'monk': ([.24,.48,.73,.93,1,.89,.54,.29,.171,.128],[.05,.01,-.08,-.14,-.18,-.18,-.216,-.16,.021,.207]),
 'flat': ([.104,.29,.55,.76,.969,1,.829,.53,.26,.209],[.035,.02,0,.03,.04,.04,.02,.04,.089,.124]),
 'scute': ([.04,.096,.258,.536,.85,1,.826,.47,.268,.186],[.36,.3,.2,.091,0,-.06,-.045,.025,.211,.38]),
 'cod': ([.15,.305,.6,.819,.99,.96,.724,.47,.26,.24],[.09,.059,.04,.008,-.005,0,.01,.026,.055,.104]),
 'wolf': ([.22,.51,.846,.99,1,.875,.64,.424,.265,.23],[.01,.04,.096,.1,.044,.001,-.11,-.17,-.054,.06]),
 'eel': ([.216,.493,.811,.969,.974,.845,.595,.414,.217,.012],[.126,.1,.047,.08,.146,.141,-.183,-.35,.18,.607]),
 'shark': ([.049,.172,.386,.66,.95,1,.76,.42,.207,.17],[.15,.118,.073,.04,0,0,.018,.063,.177,.23]),
 'hammer': ([.15,.22,.34,.57,.87,1,.75,.44,.261,.21],[.18,.083,.03,0,-.01,0,0,.106,.25,.29]),
 'saw': ([.15,.29,.68,.84,.986,.94,.66,.44,.19,.133],[.05,.044,.021,.009,0,-.044,-.083,-.1,.01,.19]),
 'thresher': ([.074,.24,.56,.766,.985,.96,.711,.409,.215,.155],[.17,.15,.1,.058,0,-.05,-.08,-.01,.115,.2]),
 'whale': ([.07,.23,.492,.767,.983,.998,.773,.543,.218,.146],[.316,.285,.194,.082,.006,-.064,-.08,.019,.311,.572]),
 'orca': ([.09,.33,.655,.87,.999,.936,.783,.489,.235,.154],[.095,.118,.115,.052,.018,-.016,-.09,.03,.3,.56]),
 'melon': ([.122,.224,.641,.915,1,.96,.836,.555,.242,.19],[.086,.091,.24,.202,.036,-.078,-.193,-.125,.155,.477]),
 'sperm': ([.46,.753,.943,1,.988,.974,.766,.444,.216,.157],[.17,.143,.124,.038,.018,-.006,-.069,.02,.242,.557])
}
def sample(arr,t):
    i=1
    while i<9 and stations[i]<t:i+=1
    x0,x1=stations[i-1:i+1]
    w=clamp((t-x0)/(x1-x0));lo,hi=max(0,i-2),min(9,i+1)
    ma=(x1-x0)*(arr[i]-arr[lo])/(x1-stations[lo])
    mb=(x1-x0)*(arr[hi]-arr[i-1])/(stations[hi]-x0)
    return arr[i-1]+w*(ma+w*(3*(arr[i]-arr[i-1])-2*ma-mb+w*(2*(arr[i-1]-arr[i])+ma+mb)))

class Fish(Sculpt):
    def __init__(self,index):
        super().__init__()
        self.i=index
        name,k,h,back,flank,belly,fin,tail,p=species[index]
        self.kind=k;self.h=h;self.back=back;self.flank=flank;self.belly=belly
        self.fin=fin;self.tail=tail;self.pattern=p;self.whale=index>=60
        self.rng=random.Random(671+index)
        if k=='hammer':
            self.hammer();return
        if k in ('manta','skate'):
            self.ray(k=='manta');return
        self.start={'saw':31,'sword':32,'bill':24,'hammer':6}.get(k,0)
        if p=='narwhal':self.start=26
        self.end={'moon':85,'fluke':85,'shark':80,'whip':68,'broom':85,'eel':100}.get(tail,83)
        self.length=self.end-self.start
        self.body=styles[k]
        self.bend=sin(index*9.21)*(.101 if self.whale else .116)
        self.eyeX=0;self.eyeZ=0
        self.caudal()
        self.fins()
        self.shell()
        self.markings()
        self.features()
        self.flipper()
    def pos(self,t,q=0):
        t=clamp(t)
        z=(sample(self.body[1],t)+self.bend*sin(pi*t*1.06))*self.h
        r=sample(self.body[0],t)*self.h
        if self.pattern=='chinook':
            z-=1.6*sin(pi*t)**2;r+=.73*sin(pi*t)
        if self.pattern=='blunt':
            # Shorter rostrum and deeper bony head than the two coastal sturgeons.
            r+=1.02*(1-ramp(.03,.32,t))
        if self.pattern=='gulf':z+=.93*(1-ramp(.0,.31,t))
        if self.pattern=='marlin':z+=1.2*sin(pi*t*1.62)
        if self.pattern=='blue':
            z-=1.25*sin(pi*t);r*=.95
        if self.pattern=='beluga':
            z+=1.12*exp(-((t-.115)/.093)**2);r+=.6*exp(-((t-.095)/.063)**2)
        if self.pattern=='narwhal':
            z+=.9*sin(t*pi*1.6);r+=1.86*exp(-((t-.083)/.06)**2)
        if self.i==19:z-=.2*self.h*(1-t)**5
        return self.start+self.length*t,z+r*q
    def pigment(self,t,v):
        p=self.pattern
        boundary=.51+.085*cos(6*t)+.032*sin(12*t+.5)
        base=-.314+.17*sin(t*6.3+.82)
        if self.whale:
            base=-.3-.17*sin(6.2*t)
            if p=='orca':
                base=-.79+.74*exp(-((t-.598)/.095)**2)
                if .64<t<.906 and -.71+1.32*(t-.64)<v<-.43+.23*sin((t-.64)*9.75):return self.belly
            elif p=='beluga':base=-.245+.15*sin(6*t)
            elif p in ('sperm','gray'):base=-.785
            elif p=='humpback':base=-.7+.11*cos(14*t)+.051*sin(24*t)
            elif p=='narwhal':base=-.21
        if p in ('halibut','ocelli','jewels','grouper','coral','canary','ling','wolf','angler'):base=-.784
        if p in ('blacktip','white','mako','sandbar','whitetip'):base=-.26+.14*sin(t*12)+.04*cos(39*t)
        if p=='mahi':base=-.14+.282*t;boundary=.38
        if p=='pearls':base=-.71
        if p=='yellowtail' and v<.17*t+.069 and v>-.132+.226*t and t>.168:return 'F2C551'
        if p=='rainbow' and -.22<v<.074+.113*sin(7*t):return 'D98686' if v<.04 else 'EEA99A'
        if p=='cobia' and -.1<v<.242:return '493C39'
        if p=='haddock' and abs(v-.197+.13*t)<.053:return '32425D'
        if p in ('cod','blueline','silverline','lemon') and abs(v-.14+.125*t)<.067:return 'E9C873' if p=='lemon' else 'E9E3BF' if p!='blueline' else '90D8E2'
        if p=='chinook' and -.21<v<.07:return 'BE7C6C'
        if p=='pink' and v<.128+.247*cos(t*5.6):return mix('BA696E',self.flank,ramp(.16,.51,t+v*.047))
        if v>boundary+.258:return self.back
        if v>boundary-.032:
            return mix(self.flank,self.back,.63*ramp(boundary-.04,boundary+.04,v)+.37*ramp(boundary+.177,boundary+.264,v))
        if v<base-.158:return self.belly
        if v<base+.048:
            return mix(self.flank,self.belly,.56*ramp(base+.041,base-.041,v)+.44*ramp(base-.042,base-.143,v))
        return self.flank
    def shell(self):
        # Smooth elliptical sections. Bake three directional diffuse bands and
        # one reflected band from the actual 3-D tangent. Curves avoid a noisy
        # texture or uneven strokes at the small scale used by the basket.
        n=204;m=128
        offset=len(self.vertices)
        # Match the derivative of the cap to the first real section. A
        # sturgeon needs a longer, flatter snout than a blunt rockfish.
        r0=self.pos(0,1)[1]-self.pos(0)[1]
        dr0=(self.pos(.006,1)[1]-self.pos(.006)[1]-r0)/(.006*self.length)
        nose=self.nose=min(1.37,.94*r0,.478*r0/max(.16,dr0))
        if self.kind=='sperm':nose=self.nose=.882
        for i in range(n+1):
            u=i/n
            t=(1-cos(pi*u))*.5
            x,z=self.pos(t)
            radius=self.pos(t,1)[1]-z
            d=(.47 if self.kind in ('flat','disk') else .735)*radius
            near=self.pos(t+.004)
            low=self.pos(t-.004)
            slope=(near[1]-low[1])/(near[0]-low[0])
            dr=((self.pos(t+.004,1)[1]-near[1])-(self.pos(t-.004,1)[1]-low[1]))/(near[0]-low[0])
            for j in range(m+1):
                a=-pi*.5+pi*j/m;v=sin(a);y=cos(a)
                nx=-(dr+v*slope)
                sun=(-.27*nx+.51*y+.78*v)/sqrt(1+nx*nx)
                base=self.pigment(t,v)
                if sun>.787:c=mix(base,WHITE,.178*ramp(.787,.863,sun))
                elif sun>.493:c=base
                else:
                    c=mix(base,'364469',.142*ramp(.493,.397,sun)+.167*ramp(.102,.012,sun))
                    if v<-.88:c=mix(c,'B2E9EC',.28*ramp(-.885,-.973,v))
                # Roll the snout and the tail stock into their outlines. The
                # final cross-sections merge with the fins instead of leaving
                # a square termination between the two surfaces.
                u=x-nose*(1-ramp(0,.04,t))*(1-v**4 if self.kind=='sperm' else y*y)
                if self.tail!='eel':
                    u+=min(2.44,radius*.71)*ramp(.91,1,t)*y*y
                    c=mix(c,self.fin,ramp(.924,1,t)*(.62 if self.whale else .48))
                self.vertex(u,z+radius*v,d*y,c)
                if i>0 and j>0:
                    k=offset+i*(m+1)+j
                    self.faces.append((k,k-1,k-m-2,k-m-1))
        sx,sz=self.pos(0)
        cap=[]
        for j in range(21):
            v=.1*j-1
            cap.append((sx-nose*(1-v**4 if self.kind=='sperm' else 1-v*v),self.pos(0,v)[1]))
        contour=[self.pos(i/173,-1) for i in range(173,0,-1)]+cap+[self.pos(i/173,1) for i in range(1,174)]
        self.line(contour,17.6,INK,1.32,1)
        if not self.whale and self.tail not in ('eel','shark','whip'):
            x,z=self.pos(1)
            r=self.pos(1,1)[1]-z
            self.line([(x-.07,z+r),(x+min(r*1.19,3.32),z+.19,x-.07,z-r)],17.57,mix(INK,self.fin,.57),.63,.29)
        # Wet rim light and reflected colour below the eye.
        self.line([self.pos(.13+.38*i/24,.895) for i in range(25)],17.7,mix(self.back,WHITE,.59),.81,.03)
        self.line([self.pos(.536+.12*i/16,.908) for i in range(17)],17.7,mix(self.back,WHITE,.47),.67,.09)
        self.line([self.pos(.14+.31*i/24,-.819) for i in range(25)],17.7,mix(self.belly,WHITE,.55),.74,.13)
    def caudal(self):
        x,z=self.pos(1)
        k=self.kind;tail=self.tail;fin=self.fin
        if tail=='eel':return
        if tail=='fluke':
            # The two lobes are banked in a different plane from the spine.
            # Give each species its own root width, notch, tip sweep and roll.
            reach,far,up,down,notch,twist=[
                (21,15,9.1,9.9,7.1,.76), (18,15,10.5,10.9,8.6,.27),
                (16,13,8.3,9.3,6.4,.45), (20,14,10.8,12.7,8.8,1.62),
                (17,14,9.5,10.6,6.5,.89), (23,19,13.2,13.3,7.4,.28),
                (18,17,11,12.1,9.2,-.74), (22,17,8.9,10.5,7.3,1.7)][self.i-60]
            r=self.pos(1,1)[1]-z
            rim=[(-6,-2),(-2.28,r-.92),(1.5,r+.27,reach*.4,up+1.4,reach,up),
                (reach*.811,up*.831,notch+5.2,twist+2.4,notch,twist),
                (notch+3,twist-.52,far-.4,-down*.56,far,-down),
                (far*.56,-down+1.16,4,-r-.32,-4,-r-1.37),(-6,-2)]
            def at(points):
                return [(x+u,z+v) for u,v in curve(points)]
            pts=at(rim)
            self.polygon(pts,-3,fin)
            self.line(pts,-2.8,INK,1.26,1)
            lit=[(-1,r-.62),(4,up*.69,reach*.51,up-.43,reach-2.25,up-.62),
                  (reach*.73,up*.64,notch+2.23,twist+2.27,notch-.63,twist+.39),
                  (notch*.57,twist+1.33,2.01,twist+.71,-1,r-.62)]
            self.polygon(at(lit),-2.5,mix(fin,'D7EAF0',.22))
            self.line(at([(1.25,r+.21),(6,up*.83,reach*.64,up-.31,reach-2.6,up-.72)]),-2.3,mix(fin,WHITE,.68),.85,.05)
            self.polygon(at([(-1,-r+.25),(4.2,-r-.43,far*.55,-down+1.49,far-1.02,-down+1.19),
                             (far-.47,-down*.49,notch+1,twist-1.58,notch-1,twist-.81),(4,twist-.32,-1,-r+.25)]),
                         -2.49,mix(fin,INK,.31) if self.pattern!='humpback' else 'EADFC5')
            self.line(at([(1,0),(3,twist+.46,notch-2,twist-.37,notch+.33,twist)]),-2.29,mix(fin,INK,.56),.84,.11)
            return
        height=11+self.h*.29+1.27*sin(5.6*self.i)
        if tail in ('shark','whip'):
            high=37 if tail=='whip' else 20 if self.i in (41,54) else 16.5
            low=14.7 if self.i in (41,54) else 9.3
            far=x+35 if tail=='whip' else x+21
            self.foil([(x-5,z+.7),(x+3,z+3,far-10,z+high+1,far,z+high),(far-6,z+high-6,far-5,z+high-7,far-7,z+high-9),
                    (far-7.8,z+high-8.1),(x+12,z+3,x+7,z+1,x+4,z+.32),
                    (x+6,z-3,x+10,z-low+2,x+10,z-low),(x+1,z-low+1,x+.7,z-4,x-5,z-2)],-2,fin,1.19,.1)
            if self.pattern in ('blacktip','whitetip'):
                c=INK if self.pattern=='blacktip' else WHITE
                self.patch([(far-6,z+high-1.66),(far-1.63,z+high-.65),(far-4.8,z+high-5.1),(far-6.1,z+high-4.57)],-1,c)
            return
        if tail=='broom':reach=16;notch=17.1;height*=.68
        elif tail=='notch':reach=17;notch=12.1;height*=.83
        elif tail=='moon':reach=18;notch=5.8;height*=1.21
        elif tail=='crescent':reach=17;notch=8.7
        else:reach=17;notch=8.68
        root=self.pos(1,1)[1]-z
        self.foil([(x-6,z+root*.524),(x+1,z+root*.849,x+8,z+height-2,x+reach,z+height),
           (x+reach,z+height*.68,x+notch,z+2,x+notch,z),
           (x+notch,z-2,x+reach,z-height*.76,x+reach-.5,z-height),
           (x+9,z-height+1,x+1,z-root*.865,x-6,z-root*.458)],-2,fin,1.17,.245)
        for s in (-1,1):
            for j in (.27,.56,.84):
                r=notch+(reach-notch)*j
                self.line([(x+.02,z+s*.6),(x+r*.52,z+s*j*.3*height,x+r-1,z+s*j*height*.91)],-1.69,mix(fin,INK,.42),.62,.16)
    def dorsal(self,a,b,h,spikes=0,rake=.4,sign=1,c=None):
        start=self.pos(a,sign*.74);end=self.pos(b,sign*.68)
        x,z=self.pos(a+.28*(b-a),sign)
        dx=end[0]-start[0]
        peak=start[0]+rake*dx,z+sign*h
        edge=[start]
        if spikes:
            for j in range(spikes):
                f=(j+.48)/spikes
                y=self.pos(a+(b-a)*f,sign)[1]
                high=sign*h*(.39+.61*sin(f*pi)**.6)
                edge.append((start[0]+dx*f+.071*dx,y+high))
                edge.append((start[0]+dx*f+.105*dx,y+.66*high))
        else:edge.extend([(x-.2*dx,z+sign*h*.68,peak[0]-2,peak[1],peak[0]+.4,peak[1])])
        edge+=[(end[0]-.21*dx,end[1]+sign*h*.31,end[0]+dx*.06,end[1]+sign*.86),end]
        self.foil(edge,-4,c or self.fin,1.05,.18)
        if spikes:
            for j in range(spikes):
                top=edge[2*j+1]
                self.line([self.pos(a+(b-a)*j/spikes,sign*.97),top],-3.6,mix(c or self.fin,INK,.46),.48,.17)
    def fins(self):
        p=self.pattern;k=self.kind
        if self.whale:
            if p=='orca':self.dorsal(.372,.605,18,0,.876)
            elif p in ('humpback','minke','blue'):self.dorsal(.65,.785,4 if p!='blue' else 2.47,0,1.05)
            elif p in ('sperm','gray'):
                for i in range(5):
                    x,z=self.pos(.61+.057*i,.82)
                    r=(2.86-i*.387)*(1 if p=='gray' else .87)
                    self.spot(x,z,r*1.36,r+1.23,-2,self.back,0,INK,.84)
            return
        if self.tail in ('shark','whip'):
            if k=='scute':
                self.dorsal(.67,.868,7.6,0,.755)
            else:
                height=18 if p in ('hammer','sandbar') else 8.6 if p=='starback' else 13.2
                if p=='whitetip':
                    x,z=self.pos(.478,1)
                    self.foil([(x-6,z-2),(x+2,z+15,x+11,z+14,x+10,z+9),(x+9,z+4,x+8,z+2,x+14,z-3)],-4,self.fin)
                    self.patch([(x+.35,z+7.15),(x+4,z+11.71,x+10,z+12.13,x+9.45,z+9.36),(x+8.92,z+7.13),(x+5,z+8.6,x+2,z+6.53)],-3.7,MILK)
                else:self.dorsal(.403,.656,height,0,.73)
                self.dorsal(.762,.879,4.1,0,.82)
                if p=='blacktip':
                    x,z=self.pos(.473,1);x+=8.69
                    self.patch([(x-6,z+height-3.7),(x-3.1,z+height-.43,x+.37,z+height),(x-.8,z+height-5.23)],-3.1,INK)
            self.dorsal(.625,.807,4.6,0,.91,-1)
        elif k=='flat':
            for s in (-1,1):self.dorsal(.13,.911,4.4,15,.55,s)
        elif k=='cod':
            for j in range(3):self.dorsal(.278+j*.203,.465+j*.203,7.3-j*1.487,0,.644)
            for j in range(2):self.dorsal(.39+j*.235,.595+j*.235,4.6-j,0,.625,-1)
        elif k in ('bill','sword','tuna','long','jack'):
            if k=='bill':
                x,z=self.pos(.245,.83)
                a,h=self.pos(.411,1)
                tip=16.8 if p=='striped' else 11.5
                trail=self.pos(.74,.45)
                self.foil([(x,z),(x+2,h+tip*.4,a-3,h+tip,a+1,h+tip),
                    (a-1.4,h+tip*.45,a+5,h+1.92,a+10,h+1.09),
                    (a+16,h+.52,trail[0]-3,trail[1]+3,trail[0],trail[1]),self.pos(.57,.38)],-3.6,self.fin,1.21,.18)
                for j in range(4):
                    self.line([(x+3+j*1.05,z+.48),(a-.8+j*.37,h+tip-2.45-j*2.89)],-3,mix(INK,self.fin,.59),.51,.18)
            else:self.dorsal(.25,.521,11 if k!='long' else 6,0 if k!='long' else 6,.86)
            if k=='bill':self.dorsal(.774,.86,3.07,0,.86)
            else:self.dorsal(.534,.68,12 if p=='lemon' else 6,0,1.39)
            self.dorsal(.578,.731,9 if p=='lemon' else 4.29,0,1.35,-1)
            if k in ('tuna','long') and p not in ('sable','cobia'):
                for s in (-1,1):
                    for j in range(5):
                        a=.697+.05*j
                        x,z=self.pos(a,s*.85)
                        self.patch([(x,z),(x+1.74,z+3.1*s),(x+2.4,z+1*s),(x+3.5,z)],-1.4,GOLD if k=='tuna' else self.fin,INK,.45)
        elif k in ('dorado','tile','wolf','eel'):
            a=.13 if k=='dorado' else .25
            ps=[self.pos(a,.767)]
            for j in range(23):
                x,z=self.pos(a+(.931-a)*j/22,1)
                arch=(.26+.74*ramp(0,3,j))*(.61+.39*ramp(22,18,j))
                ps.append((x+1,z+(9.6 if k=='dorado' else 5.2)*(.31+.69*(1-j/22))*arch))
            # Return along the curved spine so the flexible fin cannot span an empty gap.
            border=ps+[self.pos(.976,.4)]+[self.pos(.925-(.925-a)*j/18,.71) for j in range(19)]
            self.patch(border,-2,self.fin,INK,1.03)
            for j in range(1,22,2):
                self.line([ps[j+1],self.pos(a+(.931-a)*j/22,.885)],-1.5,mix(self.fin,INK,.3),.42,.16)
            self.dorsal(.47,.83,4.4,6,.5,-1)
        elif k in ('silver','trout','hump'):
            self.dorsal(.4,.615,8.7 if k!='hump' else (6.23 if p=='pink' else 8.1),0,.714)
            if k!='silver':self.dorsal(.76,.848,3.3,0,.656)
            self.dorsal(.628,.769,5.4,0,.86,-1)
            self.dorsal(.436,.544,6.7,0,1.32,-1)
        elif k in ('disk','file'):
            self.dorsal(.23,.472,11.5,0,.69)
            self.dorsal(.515,.826,6.4,0,.74);self.dorsal(.51,.827,7.41,0,.7,-1)
        else:
            a,b,h,teeth,soft={
                'jewels':(.194,.572,9.93,8,6.3), 'grouper':(.212,.588,6.67,8,6.85),
                'canary':(.21,.645,10.16,9,8.24),'coral':(.209,.62,7.12,8,7.38),
                'yelloweye':(.185,.619,9.73,9,7.18),'perch':(.259,.54,9.47,6,7.45),
                'ling':(.296,.548,7.92,6,5.47), 'peach':(.279,.653,9.86,7,6.15),
                'comb':(.236,.637,8.12,9,6.41),'yellowtail':(.284,.59,6.65,7,5.4),
                'yellowband':(.264,.64,7.09,8,6.21)}.get(p,(.227,.548,8.88,7,6.41))
            self.dorsal(a,b,h,teeth,.82)
            self.dorsal(b-.07,.845,soft,4 if p in ('jewels','ling','perch','canary') else 0,.61)
            self.dorsal(.578,.792,5.18,0,.825,-1)
            self.dorsal(.29,.426,5.84,0,1.16,-1)

    def markings(self):
        p=self.pattern;k=self.kind;R=self.rng
        if p in ('pinstripe','skipjack','yellowband','peach','king','comb'):
            for i in range(6 if p in ('pinstripe','peach','comb') else 4):
                q=(-.228 if p=='pinstripe' else -.59 if p=='skipjack' else -.33)+i*.154
                col={'pinstripe':'344B67','skipjack':'394968','yellowband':'FFC467','peach':'F9AF86','king':'9EB9C5','comb':'D9AE63'}[p]
                self.line([self.pos(.284+.652*j/30,q+.07*cos(.14*j)) for j in range(31)],18,col,1.06 if p in ('pinstripe','skipjack') else .69,.51)
        if p in ('mackerel','striped','wahoo','wolf','darts','perch','ling','grouper','coral'):
            n=7 if p in ('wolf','darts','perch','ling','grouper','coral') else 13
            for i in range(n):
                t=.26+i*.68/n
                base=-.35 if p in ('wahoo','striped','marlin','darts') else R.uniform(-.47,.19)
                col='9ECCE3' if p in ('striped','marlin') else mix(self.back,INK,.31)
                if p=='coral':col='F2B287'
                w=1 if p in ('marlin','striped','mackerel') else 2 if n==13 else 3.9
                self.line([self.pos(t+.014*sin(6*j/12+i),base+(.939-base)*j/12) for j in range(13)],17.85,col,w,.087)
        if p=='marlin':
            self.line([self.pos(.29+.633*j/38,.16+.094*sin(j*.154)) for j in range(39)],17.91,'7FB2CD',.96,.14)
            for i in range(9):
                x,z=self.pos(.308+.064*i,.66)
                self.line([(x,z),(x-.48,z-2.1,x+.69,z-3.01,x+.502,z-4.5+i*.32)],17.92,'609ACA',1.26,.11)
        if p=='ocelli':
            for a,v,r in ((.275,.582,1.64),(.48,.621,2.16),(.489,-.5,2.03),(.679,.31,1.49),(.689,-.433,1.39),(.807,-.04,1.07)):
                self.spot(*self.pos(a,v),r,r,18.11,'674334',0,'FFDB84',.61)
            for a,v in ((.32,.05),(.38,-.24),(.396,.349),(.534,.22),(.615,-.14),(.737,.49),(.587,-.61)):
                self.spot(*self.pos(a,v),.53,.48,18.13,'F0CC91')
        if p in ('jewels','pearls','sardine','halibut','tile','mahi','rainbow','pink','freckle','chinook','ling','grouper','coral','starback','canary','blueline','cod','gray','narwhal','blue','angler','gulf','darts','sable'):
            count={'ocelli':11,'sardine':9,'rainbow':34,'freckle':17,'grouper':23,'gray':30,'narwhal':62,'jewels':39,'tile':22,'pearls':26,'blue':20,'starback':11,'mahi':23,'cod':27}.get(p,15)
            for i in range(count):
                a=R.uniform(.217,.92);v=R.uniform(-.45,.79)
                if p in ('freckle','pink','chinook','jewels','rainbow','blue','starback','darts','tile'):v=R.uniform(.14,.867)
                if p=='sardine':a=.29+.061*i;v=.182+sin(i*.42)*.07
                x,z=self.pos(a,v)
                r=R.uniform(.36,.77)*(.5+.5*sin(a*pi))
                col=mix(self.back,INK,.55)
                if p in ('jewels','pearls','starback'):col='A5D8E7' if p=='jewels' else MILK;r*=1.59
                if p in ('canary','coral','blueline','gulf','gray','blue','sable'):col=mix(self.flank,MILK,.484)
                if p in ('gray','grouper','halibut','cod','ling','angler','narwhal'):r*=1.75
                if p in ('tile','mahi','darts'):r*=1.47;col=GOLD if p=='tile' else '206593'
                if p=='sardine':r=1.21-.06*i
                self.spot(x,z,r*(1.42 if p in ('sable','gray','blue','cod','halibut') else 1),r*.86,18.11,col)
        if p in ('armour','green','blunt','gulf'):
            for j in range(11):
                x,z=self.pos(.221+.066*j,.185)
                size=1+.6*sin(j*.473)
                self.patch([(x-size*1.7,z),(x+.44,z+size),(x+1.51*size,z),(x+.3,z-.66*size)],18.2,'CFD89F' if p=='green' else 'F6D395' if p=='gulf' else 'CECED0',INK,.59)
                x,z=self.pos(.226+.068*j,.96)
                self.patch([(x-1.5,z-.21),(x+.57,z+1.75),(x+2,z-.6)],18.15,mix(self.flank,MILK,.45),INK,.49)
            x,z=self.pos(.139,-.96)
            for i in range(3):self.line([(x+i*1.41,z),(x+1+i*1.41,z-3.7,x-1+i*1.41,z-4.71)],19,'665048',.72)
        if p in ('cobia','amber','blueline','haddock'):
            self.line([self.pos(.034+.841*j/28,.203+.182*sin(.21*j)) for j in range(29)],18,'DDB375' if p=='amber' else 'F7DDAF' if p=='cobia' else '7BD6E5' if p=='blueline' else '353850',1.96 if p!='haddock' else .79)
        if p=='haddock':self.spot(*self.pos(.326,.12),3.2,2.3,18.22,INK)
        if p=='orca':
            self.spot(*self.pos(.258,.34),6.21,2.66,18.38,'FFF3D8',21)
            x,z=self.pos(.584,.84)
            self.patch([(x-6,z),(x,z+.39,x+3,z-1,x+7,z-2),(x+2,z-4,x+6,z-9,x+8,z-10),(x+1,z-7,x,z-1,x-6,z)],18.28,'8895A9')
        if p in ('blue','humpback','minke','gray'):
            for i in range(2 if p=='gray' else 4):
                self.line([self.pos(.039+.472*j/25,-.46-i*.119-.103*sin(pi*j/25)) for j in range(26)],18.35,mix(self.back,self.belly,.39),.55,.25)
            if p=='humpback':
                for i in range(6):
                    x,z=self.pos(.041+.038*i,.962)
                    self.spot(x,z,1.37,1.02,18.38,self.flank,0,INK,.63)
                    self.spot(x-.21,z+.47,.48,.28,18.47,'CFD7D2')
        if k in ('bill','sword'):
            x,z=self.pos(0,.17)
            self.patch([(x+3,z+1.7),(-.2,z+3.1),(x-2,z-1.46),(x+6,z-1.8)],17.85,self.flank,INK,.85)
            self.line([(.5,z+3.1),(x+1,z+.54)],18,MILK,.56,.2)
            self.line([(x+1,z-.8),(x+8,z-1.5)],18.7,self.flank,2.15)
        if p=='narwhal' or k=='saw':
            x,z=self.pos(0,.32)
            tip=z+(6 if p=='narwhal' else 1.99)
            self.patch([(x+1,z+1.1),(0,tip+.09),(0,tip-.27),(x+2,z-1.5)],18.02,'FFE3A2' if p=='narwhal' else 'D5CD9F',INK,.97)
            for j in range(9):
                a=.092+.1*j;xb=x*a;zb=tip+(z-tip)*a
                if k=='saw':
                    for s in (-1,1):self.patch([(xb-.82,zb),(xb+.72,zb+s*(1.8+a*1.73)),(xb+.54,zb)],18.12,'F5D5A0',INK,.48)
                else:self.line([(xb-.39,zb+.93*a),(xb+.72,zb-1.16*a)],18.12,'B58B64',.54,.37)
    def features(self):
        k=self.kind;p=self.pattern
        x,z=self.pos(0)
        isShark=k in ('shark','thresher','hammer','saw')
        alpha=.173 if k in ('scute','saw') else .15 if isShark else .129
        if k=='monk':alpha=.204
        if k=='sperm':alpha=.348
        if self.whale and k!='sperm':alpha=.171 if k in ('melon','orca') else .219
        v=.238 if not self.whale else -.153
        if k=='monk':v=.718
        if k=='flat':v=.35
        if k=='sperm':v=-.472
        ex,ez=self.pos(alpha,v)
        if k=='hammer':
            self.foil([(x+.84,z-2),(-1,z-1,0,z+4,4,z+5),(x+8,z+8,x+10,z+4,x+10,z-1),(x+6,z-5,3,z-9,-3,z-6),(-4,z-3,-1,z-1,x+.84,z-2)],18.32,self.flank,1.19,.09)
            ex=x-5;ez=z-3.2
        if k=='monk':
            self.line([self.pos(.23,.89),(x+19,z+25,x+4,z+25,x+.5,z+14)],19,INK,1.43)
            self.spot(x+.56,z+14,2.65,2.67,19.15,GOLD,0,INK,1)
            self.spot(x-.3,z+15,.75,.77,19.32,WHITE)
        if isShark:
            for i in range(5):
                gx,gz=self.pos(.246+.022*i,.149)
                self.line([(gx,gz),(gx-1.42,gz-2,gx-.92,gz-4.68)],19,INK,.685,.31)
        elif not self.whale:
            gx,gz=self.pos(.256,.396);_,gb=self.pos(.256,-.648)
            self.line([(gx,gz),(gx+3.42,gz-3.1,gx+2.81,gb+1.7,gx-3.88,gb)],18.85,mix(INK,self.back,.25),1.04,.13)
            self.line([(gx-1.19,gz-1.42),(gx+.99,gz-4,gx-.51,gb+1.9,gx-4.57,gb+.89)],18.73,mix(self.flank,MILK,.59),.69,.17)
        if self.whale:
            if k!='sperm':self.line([self.pos(.122,-.197),self.pos(.165,-.329),self.pos(.198,-.296)],18.77,mix(INK,self.flank,.53),.57,.31)
            sx,sz=self.pos(.247,.926)
            self.spot(sx,sz,1.44,.53,18.77,INK,-2)
        lip=-.65 if isShark else -.21 if k in ('scute','sperm') else -.095
        a,b=self.pos(.066 if isShark else .002,lip)
        c,d=self.pos(alpha*.92,-.53 if isShark else -.58 if self.whale else -.28)
        c=max(c,a+4.8)
        if p=='angler':c=x+20;d=z-5
        if p=='white':c=x+13.6;d=z-5.4
        if p=='wolf':c=x+12;d=z-4.5
        if p=='beluga':d+=1.48
        if not isShark:a-=self.nose*(1-lip*lip)
        if k=='sperm':b=z-6.2;a=x-.31
        if k!='hammer':
            self.line([(a,b),((a+c)*.50,(d+b)*.5-1.28,c,d)],18.9,INK,1.13,.66)
            self.line([(a+.67,b-.843),((a+c)*.50,(b+d)*.5-2,c-.63,d-.879)],18.85,mix(self.belly,WHITE,.6),.64,.27)
        if k in ('wolf','monk') or p=='white':
            for j in range(4):
                f=(j+1)/5;xx=a+(c-a)*f;zz=b+(d-b)*f-.58
                self.patch([(xx-.69,zz),(xx,zz-1.28),(xx+.73,zz)],19,MILK,INK,.31)
        if k=='cod':
            u,v=self.pos(.09,-.971)
            self.line([(u,v),(u+.92,v-2.2,u+1.47,v-4.03,u+4.34,v-4.38)],18.7,INK,.93,.48)
        r=min(3.13,max(2.1,self.h*.211))
        if self.whale:r=2.17
        if isShark:r=1.88
        if p in ('bigeye','yelloweye'):r=3.86
        if k=='flat':r=2.03
        if k=='scute':r=1.89
        if k=='saw':r=1.45
        if k=='hammer':r=1.64
        palette='6CB5CB' if p in ('beluga','gray','blue','narwhal','sperm','mahi','jewels','pink','marine') else 'F8C14D' if p=='yelloweye' else 'E9B876'
        def eye(x,z,r):
            self.spot(x,z,r*1.12,r*1.12,19.42,INK)
            self.spot(x,z,r*.91,r*.89,19.51,palette)
            self.spot(x-.082*r,z+.118*r,r*.721,r*.764,19.62,DARK)
            self.spot(x-.23*r,z+.39*r,r*.293,r*.293,19.71,WHITE)
            self.spot(x+.342*r,z-.28*r,r*.11,r*.12,19.76,'C3E6EF')
        eye(ex,ez,r)
        if k=='flat':eye(ex+4,ez+3.1,1.72)
        self.eyeX=ex;self.eyeZ=ez
        if not self.whale and not isShark:
            self.spot(ex+1.26*r,ez-1.13*r,.81*r,.26*r,19.16,mix(self.flank,'FFAD88',.55),11)
        self.line([(ex-.89*r,ez+1.29*r),(ex,ez+1.78*r,ex+1.02*r,ez+1.14*r)],19.3,mix(self.flank,WHITE,.57),.72,.096)
    def flipper(self):
        p=self.pattern;k=self.kind
        if k=='flat':return
        x,z=self.pos(.392 if k=='sperm' else .298,-.157)
        width=13.8 if k not in ('monk','disk') else 18.1
        height=-6.3 if k not in ('trout','cod','perch') else -3.6
        if self.tail in ('shark','whip'):width=18.9;height=-12.3
        if p=='whitetip':width=21.2;height=-14.7
        if self.whale:height=-13.81;width=14.04
        if p=='humpback':width=27.49;height=-17.5
        if p=='sperm':width=9.5;height=-7.98
        if p=='orca':width=12.03;height=-15.83
        if p=='angler':width=14;height=-12.6
        if p=='lemon' or p=='bigeye':width=23.39;height=1.02
        if p in ('striped','marlin'):width=22;height=-6.3 if p=='marlin' else -9.73
        if p=='perch':width=11.74;height=-8.5
        if p=='yelloweye':width=16.8;height=-9.7
        if p=='ling':width=18.1;height=-4.2
        wobble=2.05*sin(self.i*8.58);height+=wobble
        if k=='monk':x+=4;z-=3
        if self.whale or p=='whitetip':
            self.foil([(x,z),(x+5.62,z-1,x+width*.81,z+height*.62,x+width,z+height),(x+width*.81,z+height-3.8,x+2,z+height*.661,x-1.86,z-2.148)],20.09,self.fin,1.16,.147)
            if p in ('minke','humpback','whitetip'):
                self.line([(x+width*.17,z+height*.389),(x+width*.52,z+height*.722,x+width*.879,z+height*.966)],20.38,'E9E5CD',2.5,.11)
        else:
            self.foil([(x,z+1.6),(x+width*.41,z+1.6,x+width*.77,z+height+.99,x+width,z+height),(x+width*.59,z+height-3.18,x+.9,z-5.6,x-1.14,z-1.74)],20.32,self.fin,1.19,.29)
            for i in range(2):
                self.line([(x+.46,z-.56-i*1.1),(x+width*.41,z-1-i,x+width*(.79-i*.21),z+height*(.82-.07*i)-i*.96)],20.58,mix(self.fin,INK,.49),.53,.16)
    def hammer(self):
        # Dorsolateral view. The scalloped leading edge and wingtip eyes are
        # easier to read in this view than in a side-on silhouette.
        body=[(10,4),(31,12,50,11,70,4),(80,1.2,89,6,103,18),(98,7,93,2,84,.7),(88,-1,91,-7,92,-12),(88,-11,84,-9,79,-3),(69,-2,46,-13,25,-9),(13,-6,10,-4,10,4)]
        for sign in (-1,1):
            self.foil([(32,sign*4),(40,sign*9,49,sign*22,55,sign*22),(48,sign*11,52,sign*5,49,sign*4)],-2,self.fin)
            self.foil([(60,sign*4),(67,sign*8,72,sign*9,73,sign*9),(69,sign*3)],-3,self.back)
        self.patch(body,0,self.back,INK,1.3)
        self.patch([(12,3),(37,11,51,9,73,2),(85,-1,95,10,99,15),(94,5,87,2,80,0),(58,-1,42,-10,15,-3)],1,self.flank)
        self.patch([(12,1),(23,-4,38,-7,59,-3),(41,-11,28,-11,12,-4)],1.5,self.belly)
        self.foil([(39,4),(49,7,55,6,60,5),(49,4,49,1,45,.4)],3,self.fin,1,.26)
        head=[(5,0),(2,6,2,10,4,14),(5,18,4,20,6,23),(10,25,15,25,17,21),(14,18,12,15,13,13),(12,7,19,7,21,5),(24,2,24,-3,20,-6),(12,-10,10,-14,17,-21),(15,-25,8,-25,6,-23),(4,-20,5,-18,4,-14),(2,-10,2,-6,5,0)]
        self.patch(head,4,self.flank,INK,1.16)
        self.patch([(7,21),(11,15,5,7,9,6),(15,4,17,2,20,3),(17,12,9,10,16,21)],4.2,self.back)
        self.patch([(6,-15),(6,-10,13,-1,18,-6),(11,-11,9,-13,15,-21),(6,-21)],4.3,self.belly)
        self.patch([(14,1),(22,8,32,7,34,3),(23,-5,22,-7,14,-2)],4.42,self.flank)
        for sign in (-1,1):
            self.spot(9.55,sign*21.72,2.12,2.13,5,GOLD,0,INK,1.19)
            self.spot(9.3,sign*21.71,1.3,1.39,6,INK)
            self.spot(8.84,sign*21.71+.3,.44,.48,7,WHITE)
        for i in range(4):
            self.line([(25+i*1.95,-2),(24+i*1.95,-4,25+i*1.95,-6)],5,INK,.75,.38)
        self.line([(6,-2.1),(10,-1,11,-1,12,-2.24)],6,INK,.91,.45)
    def ray(self,manta):
        # Dorsal three-quarter aspect, mouth facing left, wings turning back.
        r=1 if manta else .79
        self.line([(46,0),(77,1.6,86,-9,102,4)],-1,INK,2,.4)
        self.line([(46,0),(77,1.6,86,-9,102,4)],-.8,self.flank,.97,.3)
        for s in (1,-1):
            p=[(12,1),(17,19,38,26,63,33),(43,17,45,11,62,3),(65,1),(31,-2)] if manta else [(3,0),(19,12,22,27,39,30),(52,24,56,9,66,3),(59,0),(35,-3)]
            path=[tuple(val*(s*r if j%2 else 1) for j,val in enumerate(pt)) for pt in p]
            self.foil(path,0,self.fin,1.16,.154)
            self.line([(17,4*s*r),(26,14*s*r,37,19*s*r,52 if manta else 37,26*s*r)],2.27,self.belly if manta else 'DCC29A',2.56,.12)
            if not manta:
                self.spot(31,s*12,3.27,3.13,3.21,'B8A376',0,INK,.83)
                self.spot(31,s*12,1.78,1.79,3.55,INK)
                for i in range(16):
                    x=self.rng.uniform(23,48)
                    self.spot(x,s*self.rng.uniform(6,14),.84,.53,3.79,'614B44')
        self.patch([(7 if manta else 2,0),(16,11,31,10,54,3),(68,0),(42,-4,34,-11,15,-6)],4,self.flank)
        for s in (-1,1):
            if manta:
                self.foil([(15,s*7),(11,s*11,5,s*10,0,s*5),(6,s*7,8,s*2,12,s*1)],5,self.back,1.07,.14)
            self.spot(14,s*5,1.94,2.11,7,GOLD,0,INK,1.08)
            self.spot(13.69,s*5,1.39,1.51,8,INK)
            self.spot(13.3,s*5+.58,.49,.52,9,WHITE)
            self.line([(23,s*5.5),(36,s*4,46,s*1.97,58,s*2.24)],7,self.back,1.18,.3)

def start():
    b.ops.wm.read_factory_settings(use_empty=True)
    s=b.context.scene
    s.render.engine='CYCLES';s.cycles.samples=26;s.cycles.use_denoising=False
    s.cycles.max_bounces=0;s.cycles.use_adaptive_sampling=False
    s.view_settings.view_transform='Standard';s.render.dither_intensity=0
    s.render.resolution_x=2400;s.render.resolution_y=1080
    s.render.resolution_percentage=100;s.render.film_transparent=True
    s.render.filter_size=1.29;s.render.image_settings.color_mode='RGBA'
    s.render.image_settings.file_format='PNG'
    s.render.use_stamp_filename=False
    b.ops.object.camera_add(location=(0,-262,0),rotation=(pi*.5,0,0))
    s.camera=cam=b.context.object;cam.data.type='ORTHO';cam.data.ortho_scale=432;cam.data.clip_end=540
    mat=b.data.materials.new('Salt-glazed enamel')
    nt=mat.node_tree;nt.nodes.clear()
    output=nt.nodes.new('ShaderNodeOutputMaterial')
    pigment=nt.nodes.new('ShaderNodeVertexColor');pigment.layer_name='Enamel'
    emit=nt.nodes.new('ShaderNodeEmission')
    nt.links.new(pigment.outputs[0],emit.inputs[0]);nt.links.new(emit.outputs[0],output.inputs[0])
    return s,mat
def render():
    assert not {v[1] for v in species}-set(styles)-{"manta","skate"}
    args=sys.argv[sys.argv.index('--')+1:]
    out=Path(args[0]);out.mkdir(parents=True,exist_ok=True)
    s,mat=start()
    for sheet in args[1:]:
        ids=[0,1,4,5,6,7,18,54,55,62,63,67] if sheet=='test' else list(range(int(sheet)*12,min(68,int(sheet)*12+12)))
        if sheet=='test':s.cycles.samples=12
        if sheet=='5':s.render.resolution_y=720;s.camera.location.z=32.4
        group=Sculpt()
        for k,index in enumerate(ids):
            item=Fish(index)
            item.finish(group,k%4,k//4)
            print('MODEL',index,species[index][0],len(item.faces),flush=True)
        ob=group.link('Marine plates '+sheet,mat)
        s.render.filepath=str(out/('sheet-'+sheet+'.png'))
        b.ops.render.render(write_still=True)
        data=ob.data;b.data.objects.remove(ob,do_unlink=True);b.data.meshes.remove(data)
        if sheet=='5':s.render.resolution_y=1080;s.camera.location.z=0
if __name__=='__main__':render()
