"""Brückenhain. Work dress, hair and tools. One atlas per household."""
from math import sin, cos, pi, tau
import sculpt
import model
from sculpt import (X,Y,Z,V,loft,ring,grid,relief,tube,gem,layered,bead,cutstone,face,limbs,
    INK,NAVY,STEEL,SILVER,GOLD,EDGE,CLARET,RED,LEATHER,TEAL,GLOW,BLACK,BLUE,WHITE,BRONZE,ROSE)
HAIR,LOCKS=BLUE,CLARET
heads={
    # main wool, scarf, hair and highlights, skin, iris
    'Tessa':('325169','c44030','712c22','c96032','e1956f','53aa79'),
    'Tilo':('255080','3b9eb6','b3632a','eead4f','c27851','6fa78c'),
    'Yuna':('98343b','e9aa4f','251932','6f365a','d88956','67a3af'),
    'Anis':('437454','c05d82','a08c65','e1cb9c','995241','729839'),
    'May':('315547','bd5f35','853b27','df7535','e69a72','e3994a'),
    'Jorik':('32355f','319692','9bb0c2','f2eddb','b9795e','5cb0cb'),
    'Kiyo':('284d63','c94323','292237','644459','a7623c','de9135'),
    'Finn':('35586e','c68b36','6a4130','a0603c','d3845c','4eb0ac')
}

def wash(mid):
    values=bytes.fromhex(mid)
    def col(k,lift=0):
        return ''.join(f'{min(255,round(value*k+lift)):02x}' for value in values)
    return col(.5,4)+' '+mid+' '+col(1.38,29)

def dress(who):
    main,veil,hair,ends,skin,eye=heads[who]
    model.ramps=[
        '10101e 292434 575066',wash(main),'303143 677785 c2c7c3','786557 c5b99c f9e5bf',
        '5a2926 c48334 f7d568','91502b eebe59 fff1b6',wash(ends),wash(veil),
        '391e25 7a4633 b78551',wash(eye),'4a342f d49136 fde9ad','070919 0b0c1a 272338',
        wash(hair),'8e6956 efddba fffff0','371820 9f4935 e4824f',wash(skin)]
    face(HAIR,LOCKS,TEAL,style=int(who in ('Yuna','May','Kiyo')))
    apron=who in ('Tessa','Yuna','Kiyo','Anis')
    long=who in ('Jorik','Tilo','Tessa','Yuna')
    w=1.135 if who in ('Finn','Jorik') else .968 if who in ('May','Tilo') else 1
    hem=.27 if who=='Yuna' else .462 if long else .791 if who!='May' else .91
    # Hem, belt, rough work shirt and the wrapped collar.
    def pleat(j,t,p):
        p.x*=w
        k=max(0,1-j/5)
        return p+V((sin(t),-cos(t),.4))*(.021*cos(t*16)*k)+Z*(k*k*.023*cos(t*5))
    r=.416 if long else .328
    loft('Hips',(0,0,0),[(hem,r,r*.915),(hem+.021,r+.013,r*.93),(hem+.079,r,r*.924),
        (hem+.098,r,r*.926),(.943,.304,.23),(1.063,.273,.218),(1.253,.238,.17)],
        layered(INK,RED,SILVER,NAVY,NAVY,NAVY),32,pleat)
    loft('Spine',(0,0,0),[(1.124,.244*w,.198),(1.244,.266*w,.179),(1.347,.243*w,.188),(1.537,.318*w,.241)],NAVY,20)
    loft('Chest',(0,0,0),[(1.396,.278*w,.206),(1.527,.327*w,.242),(1.721,.351*w,.25),
        (1.774,.357*w,.224),(1.872,.163,.136)],WHITE if apron else NAVY,24)
    loft('Neck',(0,0,1.9),[(-.101,.122,.11),(.071,.104,.11)],ROSE)
    for s in (-1,1):
        limbs(s,WHITE if apron else NAVY)
        bone='ArmR' if s<0 else 'ArmL'
        tube(bone,[(s*.332,0,1.773),(s*.356,.001,1.699),(s*.43,0,1.589),(s*.474,0,1.554),
            (s*.481,0,1.506)],[.124,.165,.183,.165,.117],layered(NAVY,WHITE if apron else NAVY,RED,INK),14)
    if apron:
        linen=WHITE if who!='Kiyo' else LEATHER
        def apron_point(a,v):
            angle=a*(.82+.321*sin(pi*v))
            z=hem+.046+v*(1.231-hem-.046)
            width=.287+(r-.26)*(1-v)
            return V((sin(angle)*width*w,-cos(angle)*width*.92-.043,z-.025*a*a+.012*cos(a*7)))
        grid('Hips',[[apron_point((i-12)/12,j/10) for i in range(25)] for j in range(11)],
              lambda j,i:RED if j==1 or i in (0,23) else linen)
        tube('Chest',[(s*.254,-.163,1.803) for s in (-1,1)],.014,WHITE)
        grid('Chest',[[(x/4*.206,-.266+.055*(x/4)**2,z) for x in range(-4,5)] for z in (1.331,1.587,1.681)],
            lambda j,i:linen if j==0 else RED)
        for s in (-1,1):
            tube('Chest',[(s*.17,-.244,1.619),(s*.221,-.205,1.73),(s*.257,-.134,1.824)],
                [.032,.031,.019],LEATHER,7)
            bead('Chest',(s*.153,-.26,1.64),.027,GOLD)
        gem('Hips',(0,-.339,.971),.071,.078,outer=GOLD,inner=NAVY)
    for i in range(2):
        loft('Hips',(0,0,1.194+.071*i),[(-.065,.263*w,.231),(-.051,.282*w,.237),(.049,.278*w,.222),(.068,.27*w,.211)],
            layered(INK,LEATHER,BRONZE),20,lambda j,t,p:p+Z*(.056*sin(t)*(-1)**i))
    gem('Hips',(-.086,-.229,1.222),.079,.077,inner=RED)
    for j in range(3):
        bead('Hips',(.248+j*.02,-.096,1.115+j*.036),(.098,.102,.127),LEATHER if j==0 else BRONZE)
    for j in range(2):
        loft('Chest',(0,0,1.788+j*.07),[(-.043,.344,.268),(.036,.361,.278),(.122,.221,.192)],
            layered(RED,RED if j==0 else WHITE),24,lambda k,t,p:p+Z*(.057*abs(sin(t))-.064*cos(t)+.037*sin(2*t+j)))
    gem('Chest',(.114,-.244,1.784),.049,.067,inner=TEAL)
    details(who)
    tool(who)

def tuft(b,p):
    p=V(p)
    for s in (-1,1):
        bead(b,p+s*.08*X,(.113,.065,.09),RED,10)
        tube(b,[p,p+.122*X*s-.15*Z,p+.059*X*s-.251*Z],[.049,.042,.002],RED,7)
    bead(b,p,.071,GOLD)

def details(who):
    b='Helm'
    if who in ('Tessa','Kiyo'):
        # Kerchief with a line of hand stitched red running thread.
        c=WHITE if who=='Tessa' else RED
        loft(b,(0,.022,2.214),[(-.031,.317,.345),(.016,.351,.369),(.071,.369,.368),
            (.208,.389,.405),(.319,.304,.334),(.376,.198,.204),(.391,.004,.004)],
            layered(RED,GOLD,c,c,c),24,lambda j,t,p:p+Z*((.124*cos(t)+.037*sin(t))*max(0,1-j/5)))
        bead(b,(0,.288,2.147),(.234,.199,.158),c,16)
        tuft(b,(.279,-.089,2.279))
        for i in range(8):
            t=(i-3.5)*.291
            bead(b,(.357*sin(t),.023-.364*cos(t),2.289+.095*cos(t)+.038*sin(t)),.014,RED if c==WHITE else WHITE,6)
    if who=='Kiyo':
        bead(b,(.073,.254,2.434),(.24,.214,.23),HAIR,18)
        for s in (-1,1):
            tube(b,[(s*.16,.159,2.37),(-s*.22,.238,2.621)],.022,GOLD)
    if who=='Tilo':
        loft(b,(0,0,2.327),[(-.021,.319,.344),(.041,.363,.369),(.088,.373,.385),
            (.175,.388,.411,.052,.023),(.25,.213,.169,.103,.071),(.261,.065,.078,.113,.11)],
            layered(INK,GOLD,NAVY,NAVY,RED),20,lambda j,t,p:p+Z*(.078*sin(t)))
        gem(b,(.007,-.378,2.403),.086,.096,inner=TEAL)
        for j in range(2):
            tube(b,[(-.28,-.056,2.389),(-.412,.041,2.65),(-.441,.062,2.832-.151*j)],
                [.026,(.073,.036),.002],WHITE if j==0 else RED)
    if who in ('Finn','Jorik','Tilo'):
        if who!='Tilo':
            loft(b,(0,-.152,2.033),[(-.287,.017,.041,0,-.093),(-.213,.154,.101,0,-.056),
                (-.124,.218,.173),(.012,.211,.119)],HAIR,17)
            for s in (-1,1):
                tube(b,[(0,-.276,2.043),(.074*s,-.309,2.009),(.193*s,-.311,2.035)],
                    [.036,.049,.004],LOCKS,8,Z)
                tube(b,[(s*.197,-.217,2.108),(s*.19,-.204,1.966),(s*.091,-.244,1.797)],
                    [.049,.071,.013],LOCKS,8,Z)
        if who!='Finn':
            for s in (-1,1):
                ring(b,(s*.117,-.301,2.094),X,Z,.089,.079,.011,GOLD,20)
            tube(b,[(-.044,-.311,2.116),(0,-.324,2.126),(.044,-.311,2.116)],.009,BRONZE,7,Z)
    if who=='May':
        loft(b,(0,0,2.358),[(-.135,.542,.475),(-.109,.546,.488),(-.089,.332,.341),(.013,.349,.341),
             (.047,.344,.336),(.171,.288,.261),(.27,.042,.077,-.199,.015)],
             layered(GOLD,NAVY,LEATHER,RED,NAVY,NAVY),28,lambda j,t,p:p+Z*(.067*sin(2*t)+.079*cos(t)))
        tuft(b,(-.318,-.138,2.377))
        for s in (-1,1):
            tube(b,[(-.288,.018,2.421),(-.377,.129,2.633),(-.571+s*.114,.205,2.814+.059*s)],
                [.031,.087,.001],WHITE if s<0 else RED)
    if who=='Finn':
        loft(b,(0,.01,2.277),[(0,.33,.352),(.117,.361,.371),(.137,.343,.332),(.252,.288,.289),(.329,.078,.092,.112,.049)],
             layered(RED,WHITE,RED,NAVY),24)
        bead(b,(.127,.054,2.643),.095,RED)
    if who=='Yuna':
        for s in (-1,1):
            bead(b,(.304*s,.164,2.353),(.152,.163,.191),HAIR,14)
            bead(b,(.332*s,.152,2.357),(.152,.161,.14),RED,14)
            for i in range(6):
                a=tau*i/6
                bead(b,(s*.334+.069*cos(a),-.02,2.411+.069*sin(a)),.044,WHITE,7)
            bead(b,(s*.334,-.057,2.411),.045,GOLD)
            for j in range(5):bead(b,(s*.37,.017,2.329-.047*j),.023,EDGE)
    if who=='Anis':
        for s in (-1,1):
            tube(b,[(.182*s,0,2.003),(.291*s,.051,2.155),(.422*s,.061,2.246)],
                 [.06,(.118,.053),.003],ROSE,10,Y)
            for i in range(7):bead(b,(s*(.26+.021*sin(i*2)),.124-.055*i,2.081-.086*i),.093-.007*i,LOCKS if i%2 else HAIR)
        for j in range(8):
            a=(j-4)*.37
            p=V((.32*sin(a),-.311*cos(a),2.294+.127*cos(a)))
            tube(b,[p,p+V((-.091,.017,.089)),p+V((-.181,.041,.107))],[.021,.067,.002],TEAL)
            bead(b,p,.036,RED)
        tuft(b,(-.305,-.026,2.307))
def tool(who):
    b='WeaponR'
    o=V((-.601,-.193,1.104))
    def point(t):return o+Z*t
    wood=LEATHER
    length=.31
    if who=='Jorik':
        tube(b,[point(-1.002),point(.923)],[.034,.04],BRONZE,6)
        for i in range(-10,10):
            tube(b,[point(i*.088),point(i*.088+.029)],.042,WHITE if i%2 else RED,8)
        bead(b,point(.951),(.073,.073,.105),TEAL)
        ring(b,point(.948),X,Z,.119,.149,.017,GOLD,16)
    elif who=='Tilo':
        tube(b,[point(-.19),point(.476)],.057,WHITE,12)
        for t in [-.19,.093,.423]:
            tube(b,[point(t),point(t+.047)],.066,GOLD if t!=.093 else RED,12)
        ring(b,o-Z*.068,X,Z,.137,.063,.016,RED,12)
    elif who=='Anis':
        tube(b,[point(-.12),point(.267)],.064,TEAL,12)
        bead(b,point(.294),(.173,.156,.186),TEAL,16)
        bead(b,point(.247)-Y*.051,(.145,.139,.11),BLUE,16)
        tube(b,[point(.419),point(.563)],[.093,.079],EDGE,12)
        for i in range(3):
            s=i-1
            q=point(.572)+V((s*.139,.011,.147-s*s*.06))
            tube(b,[point(.499),q],.012,NAVY)
            for k in range(5):bead(b,q+V((sin(k*1.257),0,cos(k*1.257)))*.044,.033,RED)
            bead(b,q-Y*.041,.023,GOLD)
    elif who=='Finn':
        tube(b,[point(-.147),point(.452)],.041,wood,10)
        tube(b,[point(.323)-X*.19,point(.323)+X*.19],.131,BRONZE,8)
        for s in (-1,1):
            tube(b,[point(.323)+X*.134*s,point(.323)+X*.178*s],.14,STEEL,8)
    elif who=='May':
        tube(b,[point(-1.01),point(.896)],.042,wood,9)
        tube(b,[point(.78),point(.901)],.063,EDGE,9)
        tube(b,[point(.61),point(.947),point(1.002)+X*.244],[.013,.126,.001],TEAL,7)
        ring(b,point(.42),X,Z,.166,.208,.018,RED,14)
    elif who=='Kiyo':
        tube(b,[point(-.211),point(.364)],.032,wood,9)
        tube(b,[point(.289),point(.388)],[.034,.056],GOLD)
        tube(b,[point(.388),point(.474),point(.602)+X*.037],[.056,.073,.006],WHITE)
        bead(b,point(.538)+X*.024,(.033,.031,.061),TEAL)
    else:
        tube(b,[point(-.214),point(length+.05)],.034,wood,9)
        # Curved scoop bowl up against the grain sack or enamel ladle.
        top=point(length+.142)
        r=.119 if who=='Yuna' else .143
        bead(b,top,(r,r*.49,r*1.29),GOLD if who=='Yuna' else BRONZE,13)
        bead(b,top-Y*.033,(r*.86,r*.401,r*1.124),LEATHER,13)
        ring(b,top-Y*.041,X,Z,r,r*1.23,.019,GOLD)
