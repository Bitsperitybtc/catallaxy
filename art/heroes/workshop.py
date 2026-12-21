"""The lynx keeper and the kettle engineer. Model coordinates face -Y."""
from math import sin,cos,tau,pi,sqrt
from sculpt import (m,V,X,Y,Z,loft,joint,grid,relief,tube,layered,gem,face,bead,cutstone,
    ring,fang,limbs,ribbons,base_coat,INK,NAVY,STEEL,SILVER,GOLD,EDGE,CLARET,RED,LEATHER,TEAL,
    GLOW,BLACK,BLUE,WHITE,BRONZE,ROSE)
from woodwind import fitted,feather

ramps={
    'Fenna':[
        '0e1929 1b2633 473e45','07262b 104546 2d8172','245445 69ac61 cdea67','246258 5fc8b3 e6ffcd',
        '624328 d09a3f ffe385','b06827 f6d25c fffdbc','50202a ae392a f18236','813221 ee6429 ffc45c',
        '321d32 6a3633 a87444','177655 73ed87 fffeca','abcd34 f9f764 ffffc6','080f19 11212a 382740',
        '094046 057966 37cb88','958f86 f9ead0 fffef9','7a221f c5552e ffa058','8a4c34 d98954 ffe0ad'],
    'Tamo':[
        '1a1025 292034 4c505c','0a152a 263f52 488588','1c2038 5a6472 adc6c6','485972 96bdca fcfded',
        '74281e d37924 ffce53','b84414 f9b449 fff5a6','4c2029 b22e21 f57536','8e291b fe5913 ffbc3b',
        '3a1c24 6e3027 b06b39','084064 13c4da d6ffff','fd4d18 ffc62c fffff9','0b0c1a 171720 34262b',
        '1c2b43 2c665f 4fb196','9d6c53 ece1bf fffff9','481832 9d4929 ed9253','573541 9b523a fd9162']
}

def sprig(b,o,d,r,main,edge,normal=-Y,tilt=0):
    p=V(o);d=V(d);side=d.cross(normal).normalized()
    def leaf(u,v):
        width=r*max(0,sin(pi*u))**.81
        return p+d*u+side*(v*width+tilt*u*u)+normal*(.45*width*(1-abs(v))-.09*u*u)
    grid(b,[[leaf(i/8,v) for v in (-1,-.77,0,.79,1)] for i in range(9)],
         lambda k,j:edge if j in (0,3) or k==7 else main,smooth=False)
    tube(b,[leaf(i/8,0) for i in range(7)],[.014-i*.0014 for i in range(7)],edge,5)

def blade():
    b='WeaponR'
    c=V((-.601,-.193,1.104))
    tube(b,[c+Z*q for q in (-.876,-.682,-.428,-.259,.201,.598,.776)],
         [.001,.054,.042,.044,.047,.039,.079],layered(GOLD,BLUE,BRONZE,LEATHER,NAVY,GOLD),11)
    for i in (-5,-4,-3,3,4,5):
        ring(b,c+Z*i*.082,X,Y,.049,.049,.015,EDGE,14)
    for i in range(5):
        a=i*tau/5
        o=c-Z*.533
        sprig(b,o,(.136*sin(a),.136*cos(a),-.21),.071,NAVY,STEEL,V((sin(a),cos(a),0)))
    o=c+Z*.684
    # Leaf-shaped edge with recessed forks along a gold central vein.
    def point(u,v):
        w=(.047+.137*sin(pi*u**.66))*(1-u**6)
        return o+V((v*w+.035*sin(6*u),-.49*(1-abs(v))*w,.872*u))
    grid(b,[[point(i/15,v) for v in (-1,-.715,-.13,0,.13,.69,1)] for i in range(16)],
         lambda k,j:(WHITE,TEAL,SILVER,GLOW,BLUE,SILVER)[j],smooth=False)
    tube(b,[point(i/15,0) for i in range(16)],[.029-.0018*i for i in range(16)],EDGE,6,Y)
    for s in (-1,1):
        sprig(b,o,(s*.227,0,.274),.084,STEEL,GOLD)
        sprig(b,o,(s*.146,0,-.196),.067,RED,EDGE)
    gem(b,o-Y*.081,.094,.15,inner=TEAL)
    # Double tassel, linked outside the rigid grip.
    for i in range(3):
        bone='Sprig'+str(i)
        def knot(t):return o+V((-.056-.102*sin(t*.71),.099*t,-.041-.168*t))
        joint(bone,knot(i),b if i==0 else 'Sprig'+str(i-1))
        for pos,color in ((-.039,RED),(.033,WHITE)):
            tube(bone,[knot(q)+X*pos for q in (i,i+.5,i+1)],
                 [.037,.039,.036 if i<2 else .007],color,7)
        if i==2:cutstone(bone,knot(3),.038,.081,GOLD,EDGE)

def lynxmask():
    # A hand-carved ivory lynx clipped above the right temple. Its cheeks
    # are painted rather than opaque pieces in front of Fenna's own eyes.
    b='Helm'
    n=V((-.784,-.62,.029)).normalized()
    t=V((.62,-.784,0))
    c=V((-.221,-.158,2.369))
    def faceplate(x,y,z):
        return c+t*x+n*(y+.047*(1-14*x*x))+Z*(z+.319*x)
    contour=[(0,-.18),(.135,-.114),(.211,.019),(.196,.171),(.17,.302),(.057,.169),(0,.159),
         (-.055,.179),(-.176,.287),(-.194,.153),(-.202,.034),(-.146,-.106)]
    grid(b,[[faceplate(x*k,h,z*k) for x,z in contour] for k,h in
         ((.01,-.082),(.99,-.052),(1,.006),(.91,.029),(.43,.066),(.01,.094))],
         layered(LEATHER,BRONZE,EDGE,WHITE,WHITE),closed=True)
    for s in (-1,1):
        relief(b,[faceplate(.054*s,.044,.127),faceplate(s*.155,.04,.235),faceplate(s*.151,.034,.105)],
               faceplate(s*.134,.091,.161),RED,CLARET)
        tube(b,[faceplate(s*x,y,z) for x,y,z in ((.037,.101,-.008),(.089,.087,.033),(.177,.059,.052))],
             [.004,.028,.002],INK,7,Z)
        for i in range(2):
            tube(b,[faceplate(s*(x-i*.014),.092-.13*x,z-.039*i) for x,z in ((.059,-.052),(.106,-.027),(.156,-.003))],
                 [.002,.019,.001],CLARET,6,Z)
        fang(b,faceplate(s*.158,.02,.231),t*.033*s+Z*.252,.039,INK,BLUE,n)
    bead(b,faceplate(0,.115,-.068),.035,INK,8)
    gem(b,faceplate(0,.112,.119),.035,.068,t,Z,n,inner=TEAL)

def fenna():
    face(WHITE,SILVER,GOLD,1)
    fitted(NAVY,LEATHER)
    lynxmask()
    for s,side in ((1,'L'),(-1,'R')):
        limbs(s,BLUE)
        # Three staggered rows of pointed mountain laurel leaves.
        for i in range(8):
            a=s*(.38+i*.296)
            h=V((sin(a),-cos(a),0))
            for j in range(2):
                start=h*(.166+.063*j)+Z*(1.889-.093*j)
                d=h*(.289+.104*j)+Z*(-.233-.176*j+.076*cos(a*3.48))
                n=(h+.852*Z).normalized()
                sprig('Shoulder'+side if i<6 else 'Chest',start,d,.109+.047*j,
                    (STEEL if i%2 else BLUE) if not j else NAVY,EDGE if i%3==0 else SILVER,n,.042*s)
        for j in (0,1):
            sprig('Shin'+side,(.211*s,-.073,.448),(.091*s,.048,.161+j*.086),
                  .053,NAVY,STEEL if j==0 else EDGE)
        loft('Arm'+side,(s*.445,0,1.539),[(-.107,.145,.154),(-.072,.166,.178),(.096,.157,.171)],
             layered(GOLD,NAVY),12)
        # Layered hunting skirt, open at both sides.
        for j in range(6):
            a=s*(.38+j*.429)
            n=V((sin(a),-cos(a),0))
            sprig('Thigh'+side,n*.198+Z*1.173,n*.187+Z*(-.418-.179*j/5),.115,
                  CLARET if j in (1,5) else NAVY,BRONZE if j%2 else STEEL,n)
    for j in range(4):
        b='Tail'+str(j)
        def strand(t):
            return V((.127*sin(t*.61),.194+.139*t,2.346+.132*sin(t*1.05)-.193*t))
        for k in range(3):
            def at(t):
                ang=k*tau/3+3.41*t
                return strand(t)+V((.058*sin(ang),.044*cos(ang),.041*cos(ang)))*(1-.138*t)
            tube(b,[at(j+i/6) for i in range(7)],
                [.086-.013*(j+i/6) if j<3 or i<4 else .012*(7-i) for i in range(7)],
                SILVER if k==1 else WHITE,8)
        if j==2:bead(b,strand(2.97),(.083,.088,.071),GOLD)
    for i in range(3):
        feather('Helm',(.146,.119,2.384),(.223+i*.02,.39-.074*i,.31-i*.097),.073,CLARET if i else RED,EDGE)
    for j in range(13):
        a=j*.436
        bead('Neck',(.234*sin(a),-.236*cos(a),1.843-.067*cos(a)),.044,STEEL if j%2 else WHITE,8)
    cutstone('Chest',(.011,-.302,1.727),.061,.132,RED,EDGE)
    ribbons(CLARET,GOLD,.076,.443)
    blade()
def cog(b,c,n,x,r,teeth=9):
    c=V(c);z=x.cross(n)
    def pt(i,k,h):
        a=tau*i/(teeth*4)
        return c+n*h+(x*sin(a)+z*cos(a))*(r*k*(1.18 if i%4 in (1,2) and k>.77 else 1))
    grid(b,[[pt(i,k,h) for i in range(4*teeth)] for k,h in
         ((.55,-.019),(1,-.019),(1,.013),(.96,.02),(.66,.02),(.55,.015),(.55,-.019))],
         layered(BRONZE,BRONZE,EDGE,GOLD,EDGE,INK),closed=True,smooth=False)
    for i in range(4):
        t=tau*i/4
        tube(b,[c,c+(x*sin(t)+z*cos(t))*.65*r],r*.114,BRONZE,7,n)
    bead(b,c,r*.292,EDGE,8)

def engine():
    b='Chest'
    o=V((0,.384,1.528))
    loft(b,o,[(-.493,.19,.175),(-.443,.247,.206),(-.389,.276,.24),(.222,.267,.243),
        (.329,.248,.199),(.361,.192,.172),(.4,.14,.121)],layered(INK,GOLD,NAVY,STEEL,GOLD,INK),14)
    for s in (1,-1):
        p=o+V((s*.291,.007,.063))
        tube(b,[p+Z*q for q in (-.43,-.357,-.309,.212,.242,.337,.349)],
             [.069,.128,.126,.133,.154,.101,.031],layered(INK,EDGE,RED,GOLD,BRONZE,EDGE),12)
        for i in range(5):ring(b,p+Z*(.061*i-.263),X,Y,.124,.124,.012,GOLD,14)
        # Exposed pressure tubes above the shoulders. One is taller.
        d=p+Z*.324
        chimney=d+V((s*.091,.083,.392+.15*s))
        tube(b,[d,d+Z*.073,d+V((s*.091,.083,.116)),chimney-Z*.087,chimney,chimney-Z*.041],
             [.051,.078,.073,.069,.096,.053],layered(INK,GOLD,STEEL,GOLD,BLACK),10)
        ring(b,chimney,X,Y,.078,.078,.017,EDGE,12)
        tube(b,[p-Z*.24,p+V((s*.121,.095,-.17)),p+V((s*.121,.097,.116)),p+Z*.226],
            .031,EDGE,8,Y)
    c=o+Y*.234
    ring(b,c,X,Z,.228,.228,.029,INK,24)
    bead(b,c,(.197,.027,.197),CLARET)
    c+=Y*.058
    joint('Boiler',c,b)
    cog('Boiler',c,Y,X,.163,12)
    bead('Boiler',c+.031*Y,.049,GLOW)
    for i in range(4):
        ring(b,o+V((0,.237,-.336)),Z,X,.033,.075+i*.032,.017,EDGE if i==3 else STEEL,12)
    for i in range(4):
        bead('Hips',((i-1.45)*.15,.22,1.078),(.091,.118,.145),LEATHER)
        bead('Hips',((i-1.45)*.15,.334,1.102),.032,GOLD,7)

def gauntlet():
    b='WeaponR'
    c=V((-.601,-.193,1.104))
    tube(b,[c-Z*.326,c-Z*.248,c-Z*.195,c+Z*.043,c+Z*.127],
         [.102,.243,.25,.251,.214],layered(INK,GOLD,CLARET,BRONZE),14)
    for s in (-1,1):
        for j in (0,1):
            o=c+V((s*.124,(j-.5)*.212,0))
            tube(b,[o-Z*.185,o-Z*.117,o+Z*.106,o+Z*.173],
                [.061,.115,.117,.05],layered(EDGE,STEEL,GOLD),10)
    port=c-X*.243-Z*.065
    cog(b,port,-X,Y,.111)
    joint('Piston',c,b)
    port='Piston'
    tube(port,[c+Z*q for q in (.002,.169,.207,.257,.41,.437,.549,.579,.589,.532)],
        [.142,.186,.194,.151,.149,.174,.181,.155,.091,.089],
        layered(INK,GOLD,EDGE,NAVY,GOLD,STEEL,SILVER,INK,CLARET),16)
    for i in range(10):
        a=tau*i/10
        x=V((sin(a),cos(a),0))*.145
        tube(port,[c+x+Z*.268,c+x+Z*.399],.021,GLOW if i%2 else BRONZE,6,Z)
    bead(port,c+Z*.551,.072,GLOW,9)
    for i in (0,1,2):
        ring(port,c+Z*(.121+i*.067),X,Y,.173,.173,.018,BRONZE,18)
    b='WeaponL'
    c=V((.601,-.193,1.104))
    # Stubby spanner, open jaw with paired bevels.
    tube(b,[c+Z*q for q in (-.315,-.214,.111,.319,.422)],[.071,.055,.052,.061,.084],layered(GOLD,LEATHER,STEEL,GOLD),10)
    ring(b,c-Z*.307,X,Z,.079,.102,.019,EDGE,12)
    for s in (-1,1):
        o=c+Z*.398
        tube(b,[o,o+V((.133*s,0,.074)),o+V((.154*s,0,.181)),o+V((.092*s,0,.255))],
             [.067,.079,.073,.019],layered(GOLD,SILVER,STEEL),7,Y,smooth=False)

def tamo():
    face(LEATHER,BRONZE,TEAL,0)
    base_coat(NAVY,CLARET,RED)
    for s,side in ((1,'L'),(-1,'R')):
        limbs(s,RED)
        b='Shoulder'+side
        loft(b,(s*.439,.012,1.621),[(-.143,.211,.207),(-.101,.227,.232),(.079,.207,.226),
             (.151,.145,.176),(.172,.073,.13)],layered(GOLD,CLARET,RED,GOLD),14)
        p=V((.624*s,-.067,1.611))
        cog(b,p,V((s,0,0)),Y,.101,8)
        loft('Shin'+side,(s*.203,0,.279),[(-.18,.134,.167),(-.129,.151,.188),(.031,.14,.146),
            (.186,.166,.193),(.229,.156,.186)],layered(GOLD,INK,LEATHER,BRONZE),12)
        for i in (0,1):
            ring('Shin'+side,(s*.202,0,.364+.061*i),X,Y,.148,.176,.025,STEEL if i==1 else GOLD,12)
        bead('Foot'+side,(s*.21,-.219,.099),(.122,.118,.08),STEEL)
        bead('Hips',(s*.267,.02,1.027),(.115,.153,.177),LEATHER)
        if s==1:
            for j in (0,1,2):
                tube('Hips',[(.301,.101*j-.094,1.012),(.404,.114*j-.106,1.249)],
                    [.036,.063],GOLD if j==1 else STEEL,8)
    # Knitted canvas cap, rolled brim, goggles and glass highlights.
    b='Helm'
    loft(b,(0,.037,2.273),[(-.079,.323,.334),(-.023,.354,.352),(.117,.354,.321),(.242,.317,.257),
        (.283,.229,.207,-.047,.042),(.335,.032,.087,-.112,.065)],layered(INK,BLUE,RED,CLARET,RED),24,
        lambda j,t,p:p+Z*(.111*cos(t)*(1-j/5)+.028*sin(3*t)*j/5))
    for j in range(4):
        a=tau*j/4+.66
        tube(b,[(r*sin(a)-.11*t,.034-r*cos(a),2.402+.075*(1-t)*cos(a)+.21*t) for r,t in ((.354,0),(.329,.51),(.208,.82),(.036,1))],
             [.01,.013,.012,.008],BRONZE,7)
    for s in (-1,1):
        o=V((s*.151,-.294,2.403))
        n=V((.32*s,-.921,.187)).normalized()
        x=V((.921,.32*s,0)).normalized();v=n.cross(x)
        tube(b,[o+n*f for f in (-.089,.024,.051,.081)],[.166,.152,.169,.14],layered(INK,BRONZE,GOLD),16)
        ring(b,o+.069*n,x,v,.143,.143,.023,EDGE,21)
        ring(b,o+.081*n,x,v,.122,.122,.016,INK,20)
        bead(b,o+n*.076,(.124,.049,.119),TEAL,14)
        bead(b,o+n*.129+x*.041+v*.036,(.044,.013,.034),WHITE,8)
        tube(b,[(s*.219,-.217,2.33),(s*.337,-.083,2.313),(s*.361,.072,2.264),(s*.174,.317,2.301)],
            .047,INK,9,Z)
        bead(b,(s*.335,-.015,2.122),(.093,.116,.153),GOLD)
        cog(b,(s*.413,-.019,2.126),V((s,0,0)),Y,.082,7)
    ring(b,(0,-.335,2.337),X,Z,.048,.048,.021,GOLD,9,pi,0)
    engine();gauntlet()
    ribbons(CLARET,BRONZE,.074,.485)
