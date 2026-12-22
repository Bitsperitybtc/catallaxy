"""Original wearable, facial and articulated details for the travellers of Brückenhain.
Coordinates in metres. Blender -Y is the facing direction, Z is up."""
import sys
from pathlib import Path
from math import pi, tau, sin, cos, sqrt
import bpy
HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.parent/'kael'))
import model as m
from model import V, X,Y,Z, loft, joint, grid, relief, tube, layered, gem
from model import INK,NAVY,STEEL,SILVER,GOLD,EDGE,CLARET,RED,LEATHER,TEAL,GLOW,BLACK,BLUE,WHITE,BRONZE,ROSE

SKIN=ROSE
palettes={
    'Iven':[
        '090923 161b36 2b3763','101735 233375 5679af','22243d 565e93 d3d9ec','434575 a1b8dd fff9ee',
        '76371a f2a340 fff0a3','bd6832 fbd572 fffae1','103f52 116678 1abda9','125471 16b9ad 82ffdc',
        '261728 704041 c2895a','03304c 0bc2e3 83fffb','09b7d1 bfffff fffff2','040625 0a1023 221f3e',
        '362079 694eaf ae87e1','67608d eee4cc fffff4','452238 ae6035 ecbd65','9e4850 e8916d ffd2aa'
    ],
}

def bead(b,p,size,c,n=10):
    if isinstance(size,(float,int)):size=(size,)*3
    x,y,z=size
    loft(b,p,[(z*sin(r*pi/6),max(.001,x*cos(r*pi/6)),max(.001,y*cos(r*pi/6))) for r in range(-3,4)],c,n)

def ring(b,p,u,v,a,h,thickness,c,segments=32,span=tau,begin=0):
    p=V(p)
    angles=[begin+span*i/segments for i in range(segments+1)]
    tube(b,[p+u*a*cos(t)+v*h*sin(t) for t in angles],thickness,c,7,u.cross(v))

def cutstone(b,p,w,h,body,light):
    loft(b,p,[(-h,.001,.001),(-.21*h,w,w),(.36*h,.95*w,.95*w),(h,.001,.001)],
        lambda j,i:light if (i%2==0 and j!=0) else body,6,smooth=False)

def fang(b,base,direction,width,col,trim,normal=-Y):
    p=V(base);d=V(direction)
    side=d.cross(normal).normalized()*width
    corners=[p-side*.46,p+d*.27-side,p+d,p+d*.27+side,p+side*.46]
    relief(b,corners,p+.32*d+normal*width*.6,col,trim)
    relief(b,list(reversed(corners)),p+.32*d-normal*width*.46,trim,col)

def joints():
    joint('Root',(0,0,0))
    joint('Hips',(0,0,1.08),'Root')
    joint('Spine',(0,0,1.245),'Hips')
    joint('Chest',(0,0,1.515),'Spine')
    joint('Neck',(0,.008,1.88),'Chest')
    joint('Helm',(0,-.013,2.104),'Neck')
    for s,side in [(-1,'R'),(1,'L')]:
        joint('Thigh'+side,(s*.143,0,1.078),'Hips')
        joint('Shin'+side,(s*.184,-.052,.61),'Thigh'+side)
        joint('Foot'+side,(s*.209,.011,.141),'Shin'+side)
        joint('Shoulder'+side,(s*.329,0,1.756),'Chest')
        joint('Arm'+side,(s*.337,0,1.73),'Chest')
        joint('Bracer'+side,(s*.514,0,1.411),'Arm'+side)
        joint('Hand'+side,(s*.601,-.193,1.104),'Bracer'+side)
        joint('Weapon'+side,(s*.601,-.193,1.104),'Hand'+side)
        for j in range(5):
            joint('Silk'+side+str(j),(s*(.22+.075*j),.18+j*.142,1.799-j*.24),
                  'Chest' if j==0 else 'Silk'+side+str(j-1))
        joint('Lid'+side,(s*.106,-.227,2.119),'Helm')
    for j in range(4):
        joint('Tail'+str(j),(0,.22+j*.114,2.232-j*.126),'Helm' if j==0 else 'Tail'+str(j-1))

def face(hair=SILVER,light=WHITE,iris=TEAL,style=0):
    b='Helm'
    # full, faceted cheek and chin contour, subtle nose and smile
    loft(b,(0,-.016,2.14),[(-.232,.008,.01,0,-.11),(-.199,.114,.135,0,-.089),
        (-.145,.187,.18,0,-.063),(-.06,.233,.223,0,-.022),(.065,.244,.234),(.169,.219,.209),
        (.242,.128,.145),(.28,.019,.016)],SKIN,24)
    tube(b,[(-.037,-.253,2.008),(0,-.257,2.001),(.038,-.253,2.01)],[.001,.006,.001],BRONZE,6,Z)
    relief(b,[(-.019,-.26,2.064),(.01,-.266,2.111),(.017,-.26,2.064)],(0,-.286,2.055),SKIN)
    # shaped eyes; lids on separate bones scale with the blink cycle
    for s,side in [(-1,'R'),(1,'L')]:
        eye='Lid'+side
        bead(b,(s*.232,-.014,2.096),(.06,.046,.078),SKIN)
        bead(eye,(s*.105,-.246,2.103),(.071,.021,.063),WHITE,16)
        bead(eye,(s*.103,-.261,2.105),(.049,.016,.06),INK)
        bead(eye,(s*.101,-.272,2.1),(.038,.013,.047),iris)
        bead(eye,(s*.101,-.282,2.117),(.023,.007,.034),BLACK)
        bead(eye,(s*.101-.013,-.29,2.133),.011,WHITE,7)
        tube(eye,[(s*.04,-.271,2.138),(s*.106,-.279,2.164),(s*.153,-.261,2.159),(s*.191,-.229,2.176)],
            [.003,.014,.014,.001],BLACK,7,Z)
        tube(b,[(s*.049,-.255,2.187),(s*.132,-.229,2.206),(s*.183,-.192,2.201)],[.007,.015,.001],INK,7,Z)
        for k in range(3):
            bead(b,(s*(.124+k*.014),-.24+k*.009,2.037),(.005,.005,.006),BRONZE,6)
    # hair mass drops at the back. Individual tapered locks have their own silhouette.
    loft(b,(0,.02,2.19),[(-.108,.262,.245),(-.026,.298,.294),(.126,.286,.274),(.229,.18,.193),(.27,.01,.025)],
        hair,24,lambda j,t,p:p+Z*((.184*cos(t))*(1-j/4)))
    for i in range(17):
        t=i*tau/17
        end=2.095+.158*cos(t)+.068*sin(t*4+.3)
        if cos(t)<.1:end-=.074
        if style in (1,3):end-=.145*(1-abs(cos(t)))
        points=[]
        for k in range(6):
            v=k/5
            a=t-.57+.82*v+.13*sin(i*7)*v
            r=.055+.258*sin(v*1.63)-.025*v
            points.append((r*sin(a),.018-r*cos(a),2.452+(end-2.452)*v**1.59+.049*sin(v*pi)))
        tube(b,points,[.05,.077,.089,.073,.043,.001],light if i%4==0 else hair,8,Z)
    for s in (-1,1):
        tube(b,[(s*.19,-.148,2.335),(s*.242,-.154,2.236),(s*.23,-.183,2.076),
            (s*.212,-.198,1.949)],[.062,.081,.043,.002],light,9,Y)

def base_coat(main=NAVY,lining=CLARET,collar=WHITE):
    loft('Hips',(0,0,0),[(.901,.179,.159),(.994,.252,.185),(1.142,.236,.16),(1.253,.216,.15)],INK)
    loft('Spine',(0,0,0),[(1.114,.221,.162),(1.306,.211,.157),(1.487,.258,.185),(1.65,.301,.214)],main)
    loft('Chest',(0,0,0),[(1.437,.248,.18),(1.54,.289,.218),(1.684,.329,.218),(1.792,.331,.197),
        (1.871,.173,.146)],main,24)
    loft('Neck',(0,0,1.911),[(-.103,.121,.11),(.066,.109,.115)],SKIN)
    # Imperial mantle collar and belt
    loft('Chest',(0,0,1.751),[(-.178,.336,.258),(-.151,.35,.275),(-.018,.38,.269),(.126,.251,.199),(.147,.227,.189)],
        layered(GOLD,lining,lining,EDGE),24,lambda j,t,p:p+Z*(.075*(1-abs(cos(t)))-.061*cos(t)))
    for i in range(2):
        loft('Neck',(0,-.005,1.858+i*.05),[(-.042,.28,.247),(.018,.285,.255),(.062,.185,.191)],collar,24,
            lambda j,t,p:p+Z*(-.079*cos(t)+.044*sin(i+t)))
    gem('Chest',(0,-.285,1.652),.107,.145)
    for s in (-1,1):
        tube('Chest',[(s*.035,-.273,1.656),(s*.191,-.215,1.691),(s*.33,-.145,1.772)],[.032,.021,.01],GOLD,8,Z)
    for i in range(2):
        loft('Hips',(0,0,1.198+i*.062),[(-.055,.248,.197),(-.043,.255,.202),(.024,.256,.208),(.04,.243,.199)],
             layered(BRONZE,LEATHER,GOLD),20,lambda j,t,p:p+Z*(.09*sin(t)*(-1)**i))
    gem('Hips',(-.055,-.214,1.192),.088,.102,inner=lining)
    for i in range(5):
        a=i*.14+.75
        bead('Hips',(.265*sin(a),-.212*cos(a),1.186-i*.033),.021,GOLD,7)

def limbs(s,coat=NAVY):
    side='R' if s<0 else 'L'
    thigh='Thigh'+side;shin='Shin'+side;foot='Foot'+side
    upper='Arm'+side; sleeve='Bracer'+side; hand='Hand'+side
    loft(thigh,(s*.167,0,0),[(.547,.08,.096),(.626,.112,.127),(.856,.142,.173),(1.041,.14,.124)],INK)
    loft(shin,(s*.2,0,0),[(.113,.092,.102),(.172,.092,.117),(.332,.095,.113),(.517,.126,.14),(.588,.138,.152),(.611,.121,.131)],
           layered(LEATHER,INK,LEATHER,BRONZE,GOLD),14)
    gem(shin,(s*.197,-.14,.543),.094,.109,inner=coat)
    loft(foot,(s*.212,-.06,0),[(.008,.105,.214),(.052,.109,.229),(.069,.11,.217),(.135,.099,.156,0,.052),
        (.188,.094,.108,0,.067)],layered(BLACK,GOLD,INK,LEATHER),14)
    tube(upper,[(s*.333,0,1.766),(s*.392,0,1.639),(s*.489,.01,1.531),(s*.506,0,1.4)],
        [.125,.145,.131,.093],layered(INK,coat,INK),12)
    tube(sleeve,[(s*.505,0,1.449),(s*.541,-.032,1.392),(s*.593,-.115,1.226),
        (s*.588,-.133,1.198),(s*.602,-.185,1.102)],[.089,.125,.129,.143,.073],layered(INK,coat,GOLD,INK),14)
    loft(hand,(s*.604,-.193,1.093),[(-.091,.056,.073),(-.061,.081,.093),(.039,.099,.079),(.095,.078,.073)],LEATHER)
    for i in range(4):
        x=s*(.555+i*.034)
        tube(hand,[(x,-.229,1.104),(x,-.262,1.061),(x,-.249,1.017),(x,-.193,1.032)],[.019,.024,.021,.018],INK,6)
    tube(hand,[(s*.536,-.204,1.121),(s*.522,-.254,1.111),(s*.569,-.266,1.068)],[.038,.036,.023],LEATHER,7)
    gem(sleeve,(s*.604,-.171,1.275),.044,.078,inner=RED)

def ribbons(main=RED,edge=GOLD,width=.174,length=1):
    for sign,side in [(-1,'R'),(1,'L')]:
        def silk(u,v):
            return V((sign*(.181+.479*v+.145*sin(pi*v)+u*width*(.47+v)),
                .177+v*.763+.047*sin(v*10+u)+.079*u,1.871-v*1.497*length+.123*abs(u)*v+.091*sign*v))
        def weight(j,k):
            f=max(0,min(4,j/4-.5))
            return {'Silk'+side+str(i):max(0,1-abs(f-i)) for i in range(5)}
        grid(weight,[[silk((i-6)/6,j/20) for i in range(13)] for j in range(21)],
            lambda j,i:edge if i in (0,11) or j in (17,19) else main,flip=sign<0)
        cutstone('Silk'+side+'4',silk(0,1),.054,.129,TEAL,EDGE)

def robe():
    for s in (-1,1):
        def panel(t,u):
            r=.228+u*.284+.036*sin(6*t)*u
            return V((s*r*sin(t),-r*.953*cos(t)+u*.116,1.321-u*(.883-.164*abs(sin(t)))+.078*cos(5*t)*u**5))
        # Split front hem follows the two legs. The back is anchored to the belt.
        leg='Thigh'+('R' if s<0 else 'L')
        def drape(t,v):
            follow=min(.91,v*1.6)*max(.036,min(1,(1.8-t)*1.3))
            return {'Hips':1-follow,leg:follow}
        grid(lambda j,i:drape(.23+i*.126,j/20),[[panel(.23+i*.126,j/20) for i in range(24)] for j in range(21)],
             lambda j,i:GOLD if i in (0,22) or j==18 else (NAVY if i%6>0 else BLUE),flip=s>0)
        for i in range(2):
            ribbon=[panel(.43+i*.146,j/16)-Y*.011 for j in range(17)]
            tube(lambda j,k:drape(.43+i*.146,j/16),ribbon,.011,SILVER,6,Y)

def iven():
    base_coat()
    face()
    ribbons()
    robe()
    # brass astronomical halo with plates, tied back hair, feathered mantle
    b='Helm'
    ring(b,(0,.113,2.237),X,Z,.392,.393,.021,GOLD)
    ring(b,(0,.113,2.237),X,Z,.342,.342,.009,GLOW)
    for i in range(12):
        t=tau*i/12
        o=V((.398*sin(t),.11,2.237+.398*cos(t)))
        cutstone(b,o,.043 if i%3==0 else .024,.083 if i%3==0 else .036,TEAL,GOLD)
    for i in range(4):
        o=m.joints['Tail'+str(i)][0]
        tube('Tail'+str(i),[o-Y*.07+Z*.087,o,o+Y*.166-Z*.192],[.077,.091,.013],SILVER,10)
        bead('Tail'+str(i),o,.074,WHITE if i%2 else EDGE)
    for s in [-1,1]:
        limbs(s)
        bone='Shoulder'+('R' if s<0 else 'L')
        for j in range(3):
            loft(bone,(s*(.349+.061*j),0,1.819-.071*j),[(-.093,.198,.204),(-.061,.199,.206),(.011,.192,.191),(.11,.059,.055)],
                layered(GOLD,WHITE,SILVER) if j==0 else layered(GOLD,RED,CLARET),16,lambda k,t,p:p+Z*(-.082*abs(sin(t))**7))
        for j in range(3):
            fang(b,(s*.206,.021,2.177+j*.015),(s*(.073+j*.032),.084,.136+j*.047),.041,GOLD,EDGE)
        cutstone(b,(s*.268,-.088,1.997),.042,.102,TEAL,GLOW)
    # Meridian. Nested broken orbits around a floating blue quartz.
    b='WeaponR'
    grip=m.joints[b][0]
    o=grip+Z*1.146
    for axle in ('Meridian','Horizon','Northstar'):joint(axle,o,b)
    loft(b,grip,[(-.955,.003,.003),(-.803,.074,.074),(-.756,.047,.047),(.038,.035,.035),
        (.56,.044,.044),(.664,.096,.096),(.85,.041,.041)],layered(GOLD,TEAL,NAVY,BRONZE,GOLD,EDGE),10)
    for i in range(4):
        ring(b,grip+Z*(.277+i*.087),X,Y,.049,.049,.017,GOLD,14)
    for s in [-1,1]:
        ring(b,o,X,Z,.456,.456,.041,GOLD,22,pi*.855,pi*.572+pi*(s>0))
        fang(b,o+X*s*.431,(.084*s,.01,.422),.075,EDGE,GOLD)
    ring('Meridian',o,X,Z,.363,.363,.019,GLOW,32)
    for i in range(4):
        t=tau*i/4
        cutstone('Meridian',o+.36*(X*sin(t)+Z*cos(t)),.03,.052,EDGE,GOLD)
    for i in range(8):
        t=tau*i/8
        cutstone(b,o+.463*(X*sin(t)+Z*cos(t)),.053,.091,RED,EDGE)
    cutstone('Northstar',o,.151,.239,TEAL,GLOW)
    ring('Horizon',o,X,Y,.297,.245,.023,EDGE,22)
    for s in (-1,1):
        cutstone('Horizon',o+X*s*.287,.058,.094,SILVER,GLOW)
    cutstone(b,grip-Z*.939,.062,.166,TEAL,GLOW)

def build(name):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    if name in ('Fenna','Tamo'):
        import workshop
        m.ramps=workshop.ramps[name]
        maker=getattr(workshop,name.lower())
    elif name=='Nyra':
        import night
        m.make_atlas=night.atlas
        maker=night.nyra
    elif name=='Thessa':
        import thessa
        m.make_atlas=thessa.atlas
        maker=thessa.thessa
    elif name=='Orren':
        import moon
        m.ramps=moon.ramps[name]
        maker=getattr(moon,name.lower())
    elif name not in palettes:
        import woodwind
        m.ramps=woodwind.ramps[name]
        maker=getattr(woodwind,name.lower())
    else:
        m.ramps=palettes[name]
        maker=globals()[name.lower()]
    joints()
    maker()
    return bind(name)

def bind(name):
    mat=m.make_atlas();mat.name=name+' • Glaze'
    data=bpy.data.armatures.new(name)
    rig=bpy.data.objects.new(name,data)
    bpy.context.collection.objects.link(rig)
    bpy.context.view_layer.objects.active=rig
    rig.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    for key,(p,parent) in m.joints.items():
        bone=data.edit_bones.new(key)
        bone.head=p;bone.tail=p+Z*.101
        if parent:bone.parent=data.edit_bones[parent]
    bpy.ops.object.mode_set(mode='OBJECT')
    m.body.build('Traveller',rig,mat)
    return rig
