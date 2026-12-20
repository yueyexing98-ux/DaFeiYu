"""Companion models for the four hulls in src/HullArt.cs.
The sheer, waterline, depth and deckhouse are independent physical meshes.
"""
rust=paint('Antifouling red','985F69')
painted=paint('Painted topsides','EDEADA')
deckglass=paint('Deck windows','53738E')
def plating(x,w):
    f=x/w if x<0 else x/(w+.32*(w-34))
    return w/3.26*(1-.30*f)*max(0,1-abs(f)**(2/.73))**.34
def hullshape(k,y1,y2,w1,w2,material):
    pts=[];faces=[]
    n=48
    for y,w in ((y1,w1),(y2,w2)):
        for i in range(n):
            a=i*2*pi/n
            x=m.copysign(abs(cos(a))**.73,cos(a))
            beam=m.copysign(abs(sin(a))**.68,sin(a))
            pts.append((x*w+(x>0)*x*(w-34)*.32,
              y+2.75*x**4+max(x,0)*1.8 if k<3 else y+4.46*max(0,x)**3,
              (w/3.26)*(1-.30*x)*beam))
    for i in range(n):
        j=(i+1)%n
        faces.append((i,i+n,j+n,j))
    faces.append(tuple(reversed(range(n,n*2))))
    faces.append(tuple(range(n)))
    mesh=b.data.meshes.new('Strake')
    mesh.from_pydata(pts,[],faces);mesh.update()
    o=b.data.objects.new(tag,mesh);s.collection.objects.link(o)
    parent(finish(o,tag,material,.25))
def flag(x,y,h,mat,broken=False):
    beam(x,y,x+1.25,y+h,-1,.91,dark)
    path=[(0,0),(12,-1.5),(8,-4),(12,-7),(0,-7)] if broken else [(0,0),(12,-3.6),(0,-6.51)]
    prism(path,1,mat,-.91,x+1.65,y+h-.7)
def windows(x,y,n,pitch,z,mat=deckglass):
    for j in range(n):
        slab(x+pitch*j,y,z,pitch*.76,4.44,1,1.48,mat,.36)
def lifering(x,y,z):
    loop(x,y,z,4.1,1.42,white)
    for j in range(4):
        a=(j+.5)*pi/2
        bead(x+4.1*cos(a),y+4.1*sin(a),z,1.65,1.36,1.63,coral,-45+90*j)
def seaedge(k):
    # Low wakes to echo the flat, cropped waterline under the real bow.
    for j,(x,y,l) in enumerate([(-4,-20.39,68),(5,-23.04,43)]):
        bead(x,y,2,l*.5,.94 if j==0 else .68,6.8,water if j==0 else sky)

cell(0,'Mended skiff',(13,-12,-2))
hullshape(1,-19,-12,28,34,deep)
hullshape(1,-12,-6.6,34,37,wood)
hullshape(1,-6.6,-2,37,39,dark)
hullshape(1,-2,.5,39,39.4,light)
for x in (-20,-3,16):slab(x,-9,plating(x,37.31)+.26,2,13.51,1.26,.55,navy,.12,10*x/25)
for x,a in ((-12,-16),(7,14)):
    slab(x,-10.29,plating(x,37.14)+.87,11.48,3.84,1.12,.48,light,.17,a)
    for j in (-1,1):disc(x+3.56*j,-10.33+.96*j*(a/15),plating(x,37.14)+1.57,.54,.59,deep)
flag(-18,1,22,coral,True)
slab(-14,3.01,2.9,12.11,6.02,4.49,1.12,wood,.81)
slab(6,2.54,-3,14.25,6,6.66,1.1,light,.76)
beam(-24,2,19,6,6.31,1.24,dark)
slab(21,6.21,6.32,12.36,4.29,2.26,1.48,wood,.74,5.32)
seaedge(1)

cell(1,'Cabin launch',(12,-15,0))
hullshape(2,-19,-13,29.3,34.55,navy)
hullshape(2,-13,-11.5,34.55,35.3,gold)
hullshape(2,-11.5,-2.1,35.3,39.84,paper)
hullshape(2,-2.1,1,39.84,40.14,dark)
slab(-6.8,7.5,0,36,17,18.11,2.22,light,.85)
slab(-6.8,15.9,0,40.82,3.72,21.5,1.86,teal,1)
for x in (-18,-8,2):
    slab(x,8,9.28,7.49,8.76,1.51,2.75,navy,.84)
    slab(x,8,10.01,5.89,6.87,1.05,1.84,sky,.37)
disc(-16,21,0,3.12,8.93,deep,.52,'y')
disc(-16,25.71,0,3.8,1.92,navy,.34,'y')
lifering(15,-5,12.31)
beam(24,4.2,31,4.8,4.3,1.16,teal)
beam(27,0,27,4,4.31,1,teal)
seaedge(2)

cell(2,'Sea green motor yacht',(11,-10,0))
hullshape(3,-18.8,-14,30,35.56,teal)
hullshape(3,-14,-8.9,35.56,39.38,painted)
hullshape(3,-8.9,-5,39.38,41.36,navy)
hullshape(3,-5,-1.7,41.36,42.52,white)
hullshape(3,-1.7,.38,42.52,42.8,sea)
prism([(-34,0),(-27,9),(-12,9),(-7,16),(10,16),(27,5),(32,0)],18,white,0,edge=1.54)
prism([(-27,2.86),(-24,7.44),(17,7.44),(23,2.86)],1.25,deckglass,9.3,edge=.36)
prism([(-9,9.68),(-5,14.6),(8,14.6),(15,9.68)],1.22,navy,9.2,edge=.41)
slab(-.5,16.7,0,25.66,2.6,19.52,1.26,sea,.89)
flag(-5,17,11.27,teal)
for x in (-21,-7,7,21):beam(x,-9,x+2,-5,plating(x,40.9)+.64,.83,white)
seaedge(3)

cell(3,'Twilight liner',(10,-10,0))
hullshape(4,-20.46,-16.62,34.2,38.81,rust)
hullshape(4,-16.62,-3.49,38.81,42.42,navy)
hullshape(4,-3.49,-1.43,42.42,42.93,white)
hullshape(4,-1.43,.19,42.93,43.21,rust)
for j,(x,w,n) in enumerate([(-3,63,9),(-6.44,50,7)]):
    y=3.75+j*7.2
    slab(x,y,0,w,8.12,20-j*2,2.53,white,1.24)
    slab(x,y+4.43,0,w+2.76,1.23,21-j*1.75,.6,wood,.49)
    windows(x-3.27*(n-1),y,n,6.54,10.22-j)
for x in (-19,-4):
    disc(x,19.38,0,4.41,10.43,rust,.72,'y')
    disc(x,24.18,0,4.44,3,navy,.45,'y')
    disc(x,21.46,0,4.52,1.55,gold,.42,'y')
flag(12,15.9,13.87,coral)
for x in (-30,-23,-16,-9,-2,5,12,19,26):
    disc(x,-9.1+max(0,x/42)**3*4.46,plating(x,41.05)+.39,1.35,1.35,lamp,.36)
star(33,-5.21,7.64,2.84,gold,4)
seaedge(4)
