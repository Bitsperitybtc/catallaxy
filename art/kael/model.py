"""Kael, the broken oath. Blender rest geometry in metres, facing -Y."""
from math import pi, sin, cos, tau, sqrt
from mathutils import Vector as V, Matrix
from collections import defaultdict
from pathlib import Path
import bpy
import numpy as np

HERE = Path(__file__).resolve().parent
DATA = HERE.parent.parent / 'game' / 'kael.glb'
X, Y, Z = V((1,0,0)), V((0,1,0)), V((0,0,1))
INK, NAVY, STEEL, SILVER, GOLD, EDGE, CLARET, RED, LEATHER, TEAL, GLOW, BLACK, BLUE, WHITE, BRONZE, ROSE = range(16)
# Shadows, local colour, sun-facing planes. The same packed UV atlas is
# used in the .blend file and in the GLB to keep each skin a single surface.
ramps = [
    '100d1c 201d31 494258','171627 303151 61678b','342e48 76728b c6c6d9','59526a ccbdb0 fff6dc',
    '623110 d5913c fff19b','af621d ffd677 fff9d8','2b0d27 730e2b c92d41','590c29 c51e36 ff594a',
    '241423 633835 ab6641','052e4c 0ca7ba 5dffff','1ccddb 80ffff ffffff','070717 0d0915 191627',
    '1d243f 373d60 979acd','9795ab e7d7c1 fffdee','3d1b19 965225 e7a453','8a1023 e5363d ff8961'
]

def make_atlas():
    n=256
    img=bpy.data.images.new('Enamel, brocade and hammered metal',width=4*n,height=4*n,alpha=False)
    atlas=np.ones((4*n,4*n,4),dtype='float32')
    y,x=np.mgrid[0:1:complex(n),0:1:complex(n)]
    rng=np.random.default_rng(42)
    for i,swatch in enumerate(ramps):
        dark,mid,bright=(np.array(list(bytes.fromhex(c)))/255 for c in swatch.split())
        metal=i in (STEEL,SILVER,GOLD,EDGE,BRONZE,WHITE)
        brush=np.zeros_like(y)
        for k in (8,16,32,64):
            patch=rng.normal(size=(k,k))
            brush+=patch[(y*(k-1)).astype(int),((x+y*.3)*k).astype(int)%k]*.012
        # Wide broken brush strokes, darkening in the lower folds and top rim.
        value=.16+.62*y+.09*np.cos(14*x+y*2)+brush+.028*np.sin((x-y*.27)*52)
        if metal:
            value+=.22*np.exp(-((y-.82+.13*np.cos(8*x))/.07)**2)+.13*np.cos(37*x-4*y)
            for _ in range(34):
                dx,dy=rng.random(2)
                value+=np.where((abs(y-dy)<.003) & (abs(x-dx)<.019),.16,0.)
        else:
            value+=.035*np.cos(33*x+np.sin(5*y))
        t=np.clip(value,0,1)[...,None]*2
        tile=dark+(mid-dark)*np.minimum(1,t)+(bright-mid)*np.maximum(0,t-1)
        atlas[i//4*n:(i//4+1)*n,i%4*n:(i%4+1)*n,:3]=tile
    img.pixels.foreach_set(atlas.ravel())
    img.pack()
    mat=bpy.data.materials.new('Oathkeeper')
    mat.use_nodes=True
    nodes=mat.node_tree.nodes
    tex=nodes.new('ShaderNodeTexImage')
    tex.image=img
    tex.location=(-460,140)
    bsdf=nodes.get('Principled BSDF')
    bsdf.inputs['Roughness'].default_value=.63
    mat.node_tree.links.new(tex.outputs['Color'],bsdf.inputs['Base Color'])
    return mat

joints={}
def joint(name,point,parent=None):
    joints[name]=(V(point),parent)

class Surface:
    def __init__(self):
        self.pos=[]; self.faces=[]; self.uv=[]; self.smooth=[]; self.skin=defaultdict(list)
    def vert(self,p,w):
        i=len(self.pos)
        self.pos.append(tuple(p))
        if isinstance(w,str): w={w:1}
        for name,weight in w.items():
            if weight>0:self.skin[name].append((i,weight))
        return i
    def face(self,ids,c,uv=None,smooth=False):
        self.faces.append(ids)
        if uv is None:uv=[(.17,.14),(.86,.2),(.55,.93),(.18,.84)][:len(ids)]
        self.uv.extend([((c%4+.047+.906*u)/4,(c//4+.047+.906*v)/4) for u,v in uv])
        self.smooth.append(smooth)
    def build(self,name,rig,mat):
        mesh=bpy.data.meshes.new(name)
        mesh.from_pydata(self.pos,[],self.faces);mesh.update()
        uv=mesh.uv_layers.new(name='Atlas')
        for p,s in zip(mesh.polygons,self.smooth):p.use_smooth=s
        for loop,coord in zip(uv.data,self.uv):loop.uv=coord
        obj=bpy.data.objects.new(name,mesh)
        bpy.context.collection.objects.link(obj)
        mesh.materials.append(mat)
        for bone,group in self.skin.items():
            assert bone in joints,bone
            vg=obj.vertex_groups.new(name=bone)
            for i,w in group:vg.add([i],w,'REPLACE')
        obj.parent=rig
        obj.modifiers.new('Skin','ARMATURE').object=rig
        return obj

body=Surface()
chain=Surface()
flare=Surface()
g=body

def grid(w,points,c,closed=False,smooth=True,flip=False):
    nr,n=len(points),len(points[0])
    rows=[[g.vert(p,w(j,i) if callable(w) else w) for i,p in enumerate(line)] for j,line in enumerate(points)]
    cols=n if closed else n-1
    for j in range(nr-1):
        for i in range(cols):
            k=(i+1)%n
            col=c(j,i) if callable(c) else c
            if col is None:continue
            u,v=i/cols,j/(nr-1)
            u1,v1=(i+1)/cols,(j+1)/(nr-1)
            f=[rows[j][i],rows[j][k],rows[j+1][k],rows[j+1][i]]
            uv=[(u,v),(u1,v),(u1,v1),(u,v1)]
            g.face(f[::-1] if flip else f,col,uv[::-1] if flip else uv,smooth)

def loft(b,origin,rings,c,n=16,profile=None,smooth=True):
    # Horizontal sections given as height, half width, half depth and optional offsets.
    points=[]
    for j,(z,a,r,*offset) in enumerate(rings):
        dx,dy=(offset+[0,0])[:2]
        row=[]
        for i in range(n):
            t=tau*i/n
            p=V((dx+a*sin(t),dy-r*cos(t),z))
            row.append(V(origin)+(profile(j,t,p) if profile else p))
        points.append(row)
    grid(b,points,c,True,smooth)

def tube(b,points,radii,c,n=9,axis=X,smooth=True):
    pts=list(map(V,points)); rows=[]
    for j,p in enumerate(pts):
        d=(pts[min(len(pts)-1,j+1)]-pts[max(0,j-1)]).normalized()
        a=(axis-d*axis.dot(d)).normalized()
        if a.length<.05:a=d.orthogonal().normalized()
        r=radii[j] if isinstance(radii,list) else radii
        rx,ry=r if isinstance(r,tuple) else (r,r)
        rows.append([p+rx*a*cos(tau*i/n)+ry*d.cross(a)*sin(tau*i/n) for i in range(n)])
    grid(b,rows,c,True,smooth)

def relief(b,points,crest,c,side=None):
    outer=[g.vert(p,b) for p in points]
    peak=g.vert(crest,b)
    for i,k in enumerate(outer):
        g.face([k,outer[(i+1)%len(outer)],peak],c if i%2==0 or side is None else side)

def gem(b,o,w,h,u=X,v=Z,normal=-Y,outer=GOLD,inner=TEAL):
    o=V(o)
    for t,col in [(1,outer),(.69,inner)]:
        corners=[o+d*t for d in (v*h,-u*w,-v*h,u*w)]
        relief(b,corners,o+normal*w*.55,col,EDGE if col==GOLD else GLOW if inner==TEAL else STEEL)
        o+=normal*w*.23

def layered(*colors):
    return lambda j,i:colors[min(j,len(colors)-1)]

def torso():
    joint('Root',(0,0,0))
    joint('Hips',(0,0,1.08),'Root')
    joint('Spine',(0,0,1.26),'Hips')
    joint('Chest',(0,0,1.51),'Spine')
    joint('Neck',(0,0,1.89),'Chest')
    joint('Helm',(0,0,2.13),'Neck')
    loft('Hips',(0,0,0),[(.91,.1,.1),(.98,.28,.19),(1.15,.265,.181),(1.31,.23,.17)],INK)
    loft('Spine',(0,0,0),[(1.18,.244,.191),(1.35,.218,.16),(1.51,.279,.196),(1.66,.301,.215)],NAVY)
    def chest(j,t,p):
        p.z+=(-.108 if j<3 else -.058)*abs(cos(t))**4
        if cos(t)>.2:p.y-=.03*abs(cos(2*t))
        return p
    loft('Chest',(0,0,0),[(1.49,.258,.18),(1.51,.29,.21),(1.54,.291,.21),(1.585,.31,.23),
        (1.72,.388,.253),(1.79,.366,.229),(1.89,.216,.13)],layered(BRONZE,GOLD,BLUE,NAVY,NAVY,STEEL),20,chest)
    for s in [-1,1]:
        tube('Chest',[(0,-.293,1.57),(.14*s,-.253,1.69),(.318*s,-.158,1.76)],[.016,.031,.009],GOLD,6,Z)
        for j in range(3):
            loft('Hips',(s*.267,.008,1.22-j*.125),[(-.21,.113,.208,.089*s),(-.18,.117,.211,.085*s),
                (-.06,.105,.169,.034*s),(0,.074,.137)],layered(GOLD if j==2 else BRONZE,NAVY,BLUE),12,
                lambda k,t,p:p+Z*(.045*cos(2*t)))
    gem('Chest',(0,-.298,1.703),.132,.172)
    # Crossed belts with tongue, studs and folded cloth.
    for s in [-1,1]:
        loft('Hips',(0,0,1.219),[(-.057,.282,.223),(-.046,.29,.229),(.045,.29,.229),(.053,.277,.218)],
             layered(BRONZE,LEATHER,BRONZE),24,lambda j,t,p:p+Z*(s*.095*sin(t)))
    tube('Hips',[(-.123,-.237,1.216),(-.082,-.243,1.307),(.065,-.246,1.256),(.027,-.241,1.158),(-.125,-.238,1.215)],.016,GOLD,7,Y)
    for j in [-1,1]:
        grid('Hips',[[V((j*.14+.086*i,-.192,.0))+V((0,-.066*k,1.14-.35*k+.054*i)) for i in [-1,0,1]]
            for k in (0,.5,1,1.08)],layered(CLARET,RED,GOLD),flip=True)
    loft('Neck',(0,0,1.927),[(-.134,.233,.223),(-.085,.325,.267),(.045,.29,.226),(.1,.208,.18)],CLARET)
    for j in range(3):
        loft('Chest',(0,0,1.846+j*.062),[(-.052,.286,.24),(.016,.332,.29),(.068,.322,.254),(.083,.275,.221)],
             layered(CLARET,RED,ROSE),24,lambda k,t,p:p+Z*(.064*sin(t+j*.6)-.079*cos(t)))
    gem('Chest',(.26,-.218,1.871),.064,.095,inner=CLARET)

def helmet():
    b='Helm'
    loft(b,(0,0,2.167),[(-.223,.092,.114),(-.15,.181,.166),(.04,.205,.211),(.161,.144,.146),(.202,.012,.014)],INK)
    # Central ridge, swept into the pointed brow.
    tube(b,[(0,-.266,2.214),(0,-.272,2.271),(0,-.093,2.435)],[.009,.019,.005],GOLD,6)
    # Angular crown and beak. Cut-out eye recess is separate from the shell.
    loft(b,(0,0,2.17),[(.014,.235,.258),(.039,.232,.251),(.129,.198,.203),(.194,.134,.153),(.234,.007,.01)],
        layered(GOLD,STEEL,SILVER,WHITE),16,lambda j,t,p:p+Z*((.083*abs(sin(t))-.019*cos(t))*(1-j/4)),False)
    relief(b,[(0,-.294,2.13),(-.226,-.093,2.254),(0,-.098,2.434),(.226,-.093,2.254)],(0,-.261,2.265),WHITE,SILVER)
    for s in (-1,1):
        relief(b,[(0,-.302,2.134),(.222*s,-.113,2.23),(.192*s,-.133,2.03),(0,-.275,1.918)],
               (.098*s,-.256,2.094),BLACK)
        relief(b,[(s*.028,-.294,2.068),(s*.215,-.129,2.177),(s*.185,-.081,2.01),(s*.023,-.28,1.923)],
               (s*.112,-.245,2.032),SILVER,STEEL)
        tube(b,[(0,-.31,2.108),(s*.09,-.271,2.132),(s*.184,-.158,2.181)],[.013,.014,.003],GLOW,6,Z)
        tube(b,[(s*.025,-.298,2.064),(s*.107,-.241,2.101),(s*.206,-.138,2.17)],.009,EDGE,6,Z)
        for j in range(3):
            # Swept temple feathers.
            x=s*(.207+.019*j)
            tip=(s*(.343+.033*j),.298+.059*j,2.243+.123*j)
            relief(b,[(x,-.116,2.043+j*.033),(x,.074,2.108+j*.075),tip,(x,-.058,2.209+j*.059)],
                (x+s*.067,.056,2.197+.072*j),GOLD,EDGE)
        gem(b,(s*.253,-.085,2.152),.055,.084,Y*s,Z,X*s,inner=BRONZE)
    tube(b,[(0,-.314,2.123),(0,-.31,2.073),(0,-.293,1.962)],[.013,.01,.003],GLOW)
    loft(b,(0,0,2.4),[(-.058,.09,.087),(.031,.055,.051),(.076,.073,.065)],layered(BRONZE,GOLD))
    # Layered plume with a flexible spine.
    for i in range(5):joint(f'Crest{i}',(0,.202*i,2.503+.117*sin(i*.88)),b if i==0 else f'Crest{i-1}')
    for j in range(13):
        pts=[]; widths=[]
        for i in range(15):
            t=i/14
            f=sin(pi*t)**.7
            a=t*3+j*2.4
            pts.append((.105*sin(a)*f+.045*t,.025+t*(.954+.247*cos(j*2.1))-.071*sin(t*tau),
                        2.441+.295*sin(t*pi)+.173*cos(a)*f-.27*t*t+.123*sin(j*3.1)*t))
            widths.append((.004+.081*f,.004+.082*f))
        tube(lambda k,i:f'Crest{min(4,k//3)}',pts,widths,[CLARET,RED,RED,ROSE][j%4],7)

def limbs(s):
    side='L' if s==1 else 'R'
    ball='Shoulder'+side
    upper='Arm'+side; lower='Bracer'+side; palm='Hand'+side
    thigh='Thigh'+side;calf='Shin'+side; foot='Foot'+side
    joint(thigh,(s*.156,0,1.078),'Hips')
    joint(calf,(s*.206,-.046,.617),thigh)
    joint(foot,(s*.23,.012,.151),calf)
    joint(ball,(s*.36,0,1.767),'Chest')
    joint(upper,(s*.37,0,1.735),'Chest')
    joint(lower,(s*.538,0,1.427),upper)
    joint(palm,(s*.602,-.185,1.121),lower)
    loft(thigh,(s*.184,0,0),[(.566,.096,.092),(.654,.14,.151),(.884,.172,.177),(1.07,.15,.13)],INK)
    loft(calf,(s*.229,0,0),[(.127,.074,.088),(.178,.111,.117),(.21,.105,.11),(.34,.101,.121),(.518,.15,.162),(.554,.137,.139),(.616,.103,.112)],
         layered(INK,GOLD,NAVY,STEEL,GOLD,INK),14,lambda j,t,p:p+Z*(-.048*cos(t)**6))
    relief(calf,[(s*.23,-.145,.192),(s*.118,-.086,.452),(s*.225,-.16,.562),(s*.347,-.083,.446)],
           (s*.23,-.161,.402),SILVER,STEEL)
    gem(calf,(s*.21,-.162,.598),.151,.171,inner=SILVER)
    loft(foot,(s*.23,-.062,0),[(.014,.124,.23),(.047,.128,.239),(.074,.124,.234),(.132,.12,.171,0,.048),
        (.175,.093,.122,0,.073)],layered(BLACK,BRONZE,NAVY,INK),14)
    relief(foot,[(s*.23,-.366,.037),(s*.35,-.181,.065),(s*.231,-.101,.175),(s*.11,-.181,.065)],(s*.23,-.23,.113),NAVY,BLUE)
    tube(upper,[(s*.355,0,1.79),(s*.395,0,1.676),(s*.487,.013,1.546),(s*.531,0,1.422)],
         [.107,.151,.146,.1],layered(INK,NAVY,INK),12)
    tube(lower,[(s*.522,.021,1.466),(s*.544,-.037,1.371),(s*.551,-.05,1.349),(s*.59,-.138,1.194),(s*.599,-.16,1.17),(s*.614,-.187,1.118)],
         [.093,.148,.144,.104,.114,.089],layered(INK,GOLD,SILVER if s==1 else BLUE,GOLD,LEATHER),12)
    loft(palm,(s*.6,-.19,1.095),[(-.107,.055,.066),(-.083,.102,.084),(.018,.119,.099),(.094,.085,.081)],INK)
    for i in range(4):
        x=s*(.535+i*.044)
        tube(palm,[(x,-.246,1.122),(x,-.287,1.065),(x,-.257,1.017),(x,-.178,1.041)],[.022,.028,.025,.02],LEATHER,7)
    tube(palm,[(s*.512,-.184,1.131),(s*.497,-.244,1.112),(s*.554,-.267,1.081)],[.042,.047,.032],INK)
    count=3 if s>0 else 1
    for j in range(count):
        radius=.3-.027*j if s>0 else .229
        loft(ball,(s*(.405+.057*j),0,1.84-.117*j),[(-.095,radius,radius*.98),(-.059,radius*1.04,radius),(-.017,radius*.988,radius*.97),(.124,radius*.728,radius*.726),(.191,.007,.008)],
          layered(BRONZE,GOLD,SILVER if s==1 else BLUE,WHITE if s==1 else STEEL),16,
          lambda k,t,p:p+Z*(-.074*abs(sin(t))**6 + .024*cos(2*t)))
    if s==1:
        gem(ball,(.556,-.255,1.864),.108,.14,V((.759,.651,0)),Z,V((.651,-.759,0)))
        tube(ball,[(.287,-.193,1.853),(.351,-.134,1.982),(.405,0,2.072),(.485,.137,1.982),(.558,.219,1.839)],
             [(.042,.025),(.049,.031),(.064,.037),(.049,.031),(.035,.025)],GOLD)

def cape():
    def point(u,v):
        # Fold lines fan out from the collar. An uneven cut leaves three long tails.
        notch=max(0,1-abs(abs(u)-.585)*19)*.24+max(0,1-abs(u+.21)*31)*.17
        return V((u*(.29+.48*v),.174+.543*v+.091*sin(v*pi)+(.044+.048*v)*cos(4*pi*u+v),
                1.916-1.6*v-.116*(1-abs(u))*sin(pi*v)+v**6*(notch+.092*cos(u*9)+.082*u)))
    for j in range(6):
        for i in range(3):
            joint(f'Mantle{i}_{j}',point(i-1,j/6),'Chest' if j==0 else f'Mantle{i}_{j-1}')
    def weights(u,v):
        x=u+1
        z=min(5,max(0,v*6-.48))
        return {f'Mantle{i}_{j}':max(0,1-abs(x-i))*max(0,1-abs(z-j)) for i in range(3) for j in range(6)}
    us=[-1+i/24 for i in range(49)]
    vs=[j/24 for j in range(23)]+[.934,.955,.984,1.]
    def tint(j,i):
        if j==23 or (i in [1,46] and j in range(5,24)):return GOLD
        return CLARET if cos(4*pi*us[i]+vs[j])<-.49 else RED
    grid(lambda j,i:weights(us[i],vs[j]),[[point(u,v) for u in us] for v in vs],tint)
    for sign in (-1,1):
        for k in (-1,1):
            def loc(j,i):return (sign*(.025+j*.0152+i*.064),.59+k*(.167-j*.0166))
            def mark(j,i):
                u,v=loc(j,i)
                return point(u,v)+Y*.023
            grid(lambda j,i:weights(*loc(j,i)),[[mark(j,i) for i in range(2)] for j in range(11)],GOLD)
    for j in range(3):
        grid('Chest',[[point(u,v*.189+.031+j*.042)+Y*(.041+.015*sin(pi*v)+.023*j)+Z*(.093*abs(u)-.047*sin(pi*v))
              for u in us] for v in (0,.25,.5,.75,1)],layered(RED,RED,CLARET,CLARET))

def sword():
    global g
    # Positive local Z points along the blade.
    b='Fang'
    joint(b,(-.602,-.185,1.121),'HandR')
    o=joints[b][0]
    def pt(x,y,z):return o+V((x,y,z))
    loft(b,o,[(-.399,.01,.01),(-.327,.105,.105),(-.251,.056,.056),(.272,.053,.053),(.366,.097,.097)],
         layered(EDGE,GOLD,LEATHER,BRONZE),8,smooth=False)
    for j in range(8):
        tube(b,[pt(.055*sin(t),-.055*cos(t),-.24+j*.057+t*.009) for t in (tau*i/14 for i in range(15))],.006,BRONZE,6,Z)
    for s in (-1,1):
        relief(b,[pt(0,0,.177),pt(s*.228,0,.32),pt(s*.375,0,.21),pt(s*.473,0,.554),
                  pt(s*.306,0,.412),pt(s*.146,0,.48),pt(0,0,.677)],pt(s*.181,-.078,.372),GOLD,EDGE)
        relief(b,[pt(0,0,.177),pt(s*.228,0,.32),pt(s*.375,0,.21),pt(s*.473,0,.554),
                  pt(s*.306,0,.412),pt(s*.146,0,.48),pt(0,0,.677)],pt(s*.181,.078,.372),GOLD,BRONZE)
        gem(b,pt(0,.088*s,.37),.146,.212,X,Z,Y*s)
    xs=[-.248,-.191,-.122,-.04,.024,.107,.177,.248]
    fracture=[2.033,1.921,2.025,1.828,1.864,1.705,1.779,1.673]
    for s in (-1,1):
        def blade(i,t):
            depth=[.007,.06,.076,.085,.085,.076,.06,.007][i]
            return pt(xs[i]*(1-.211*t+.082*cos(t*pi)),s*depth,.355+(fracture[i]-.355)*t)
        grid(b,[[blade(i,t) for i in range(8)] for t in [0,.16,.41,.69,.88,1]],
             lambda j,i:[WHITE,STEEL,NAVY,INK,NAVY,STEEL,WHITE][i],smooth=False,flip=s==1)
        crack=[(0,.465),(.051,.826),(-.089,1.085),(.063,1.29),(-.027,1.601),(.016,1.853)]
        tube(b,[pt(x,.089*s,z) for x,z in crack],[.022,.025,.014,.026,.014,.01],GLOW,6,Y)
        tube(b,[pt(x,.089*s,z) for x,z in [crack[1],(-.052,.94),(-.177,.912)]],[.017,.009,.001],GLOW,6,Y)
    grid(b,[[pt(x*.707,s*.047,z) for x,z in zip(xs,fracture)] for s in [-1,1]],TEAL,smooth=False)
    g=flare
    for s in (-1,1):
        grid(b,[[pt(x*.71,s*.056,z+.03) for x,z in zip(xs,fracture)],
                [pt(x*.65,s*.069,2.176) for x in xs],[pt(x*.018,s*.004,2.749) for x in xs]],
             lambda j,i:GLOW if i in (0,3,6) else TEAL,smooth=False)
    g=chain
    for j in range(9):
        pivot=V((.614,-.16,1.187-j*.081))
        name=f'Link{j}'
        joint(name,pivot,'HandL' if j==0 else f'Link{j-1}')
        u=X if j%2 else Y
        tube(name,[pivot-Z*.047+u*.036*sin(t)+Z*.059*cos(t) for t in (tau*i/14 for i in range(15))],
             .014,GOLD,6,X if j%2==0 else Y)
    g=body

def build():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    torso(); helmet(); limbs(-1); limbs(1); cape(); sword()
    mat=make_atlas()
    data=bpy.data.armatures.new('Kael')
    rig=bpy.data.objects.new('Kael',data)
    bpy.context.collection.objects.link(rig)
    bpy.context.view_layer.objects.active=rig
    rig.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    for name,(p,parent) in joints.items():
        bone=data.edit_bones.new(name)
        bone.head=p;bone.tail=p+Z*.116
        if parent:bone.parent=data.edit_bones[parent]
    bpy.ops.object.mode_set(mode='OBJECT')
    for mesh,name in [(body,'Knight'),(flare,'Restored'),(chain,'Shackle')]:
        mesh.build(name,rig,mat)
    return rig
