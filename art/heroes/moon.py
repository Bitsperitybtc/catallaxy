"""The dawn herald. Facing -Y, the weapons rest upright."""
from math import sin,cos,tau,pi,sqrt
from sculpt import (m,V,X,Y,Z,loft,joint,grid,relief,tube,layered,gem,face,bead,cutstone,
    ring,fang,limbs,ribbons,base_coat,INK,NAVY,STEEL,SILVER,GOLD,EDGE,CLARET,RED,LEATHER,TEAL,
    GLOW,BLACK,BLUE,WHITE,BRONZE,ROSE)
from woodwind import fitted,feather

ramps={
    'Orren':[
        '0a1422 1d2c3b 455673','12203c 1c4779 3780aa','192038 456581 a2c1cd','364864 84a8b7 f3fff7',
        '5c301c d78831 ffdf74','905123 f1c057 fff7be','401120 91242a e7652d','722039 ef5c14 ffcd47',
        '311f2b 63393e a76c52','083e70 11bfe0 dbffff','f98024 ffd147 fffff5','07131c 0d131e 28323e',
        '143347 19678b 1ccebf','788995 efe9d7 fffffb','351427 8b4526 dd9853','622438 b9593d f1a86e']
}

def lion():
    b='WeaponL'
    c=V((.601,-.193,1.104))
    # leather brace and arched rim. Sun rays in the hammered outer panel
    tube(b,[c+V((q*.23,-.163*q*q,.089*q)) for q in (-1,-.5,0,.5,1)],.057,LEATHER,10,Z)
    outline=[(0,.82),(.22,.643),(.493,.623),(.546,.436),(.48,-.348),(.36,-.59),
        (.13,-.758),(0,-.897),(-.13,-.758),(-.36,-.59),(-.48,-.348),(-.546,.436),(-.493,.623),(-.22,.643)]
    def at(x,z,dist=0):return c+V((x,-.266+.345*x*x+.014*z*z-dist,z))
    grid(b,[[at(x*k,z*k,d) for x,z in outline] for k,d in
        ((.01,-.105),(.95,-.092),(1,-.062),(1,.011),(.934,.031),(.887,.01),(.862,.042),(.811,.042),(.24,.065),(.01,.08))],
        layered(LEATHER,INK,BRONZE,GOLD,EDGE,INK,GOLD,NAVY,BLUE),closed=True,smooth=False)
    for x,z in outline:
        bead(b,at(x*.954,z*.954,.047),(.026,.017,.026),EDGE,8)
    center=at(0,.058,.103)
    for i in range(12):
        a=tau*i/12
        h=V((sin(a),0,cos(a)))
        w=.059 if i%2==0 else .03
        length=.355 if i%2 else (.633 if i%6==0 else .419)
        fang(b,center+.14*h-Y*.012,h*(length-.14),w,GOLD if i%2==0 else WHITE,EDGE)
    ring(b,center,X,Z,.202,.202,.031,EDGE)
    ring(b,center-Y*.025,X,Z,.131,.131,.043,INK)
    gem(b,center-Y*.049,.145,.201,inner=TEAL)
    for s in (-1,1):
        for i in range(4):
            path=[at(s*(.19+.184*q-.036*i),-.476+.079*i+.161*q+.125*q*q,.07) for q in (0,.4,.7,1)]
            tube(b,path,[.001,.018,.026,.004],SILVER if i%2 else GOLD,6,Y)

def spear():
    b='WeaponR'
    c=V((-.601,-.193,1.104))
    tube(b,[c+Z*q for q in (-.667,-.562,-.261,.219,1.175,1.282)],
        [.003,.041,.046,.043,.041,.057],layered(GOLD,INK,LEATHER,BLUE,GOLD),12)
    for i in range(12):
        z=.242+i*.057
        tube(b,[c+V((.043*sin(k*pi/4),-.043*cos(k*pi/4),z+k*.007)) for k in range(9)],.009,BRONZE,5,Z)
    for z,col in ((-.524,GOLD),(-.227,SILVER),(.205,GOLD),(.921,GOLD),(1.116,GOLD),(1.225,SILVER)):
        ring(b,c+Z*z,X,Y,.049,.049,.018,col,16)
    o=c+Z*1.225
    fang(b,o,(0,0,.844),.147,SILVER,WHITE)
    fang(b,o-Y*.073,(0,0,.597),.042,GOLD,EDGE)
    for sign in (-1,1):
        fang(b,o,(sign*.207,0,.263),.069,GOLD,EDGE)
        fang(b,o,(sign*.113,0,-.197),.063,TEAL,NAVY)
    gem(b,o-Y*.092,.093,.149,inner=TEAL)
    # A two-bone pennant sways back from the socket.
    for j in range(2):
        label='Pennon'+str(j)
        joint(label,o+Y*(.17*j)-Z*.134*j,b if j==0 else 'Pennon0')
        grid(label,[[o+V((-.012-.039*j-.014*k,.039*k+.153*j,-.046*k-.168*j-.14*f)) for f in (0,.15,.86,1)] for k in range(5)],
            lambda r,i:EDGE if i==0 else RED if i==1 else CLARET,flip=True)

def orren():
    face(LEATHER,BRONZE,TEAL,0)
    base_coat(STEEL,BLUE,WHITE)
    for s,side in ((1,'L'),(-1,'R')):
        limbs(s,STEEL)
        b='Shoulder'+side
        for i in (0,1,2):
            loft(b,(s*(.468-.037*i),0,1.541+i*.107),
                [(-.081,.222,.236),(-.056,.232,.253),(.047,.214,.237),(.116,.178,.188),(.169,.071,.139)],
                layered(GOLD,STEEL if i!=2 else SILVER,NAVY if i<2 else WHITE,GOLD),16,
                lambda j,t,p:p-Z*(.065*s*sin(t)))
        gem(b,(s*.455,-.25,1.766),.107,.143,inner=NAVY)
        for i in range(2):
            loft('Thigh'+side,(s*.169,0,.869+i*.146),
                 [(-.073,.176,.217),(-.036,.19,.228),(.157,.136,.208)],
                 layered(GOLD,NAVY if i==0 else STEEL),12,lambda j,t,p:p-Z*(s*.077*sin(t)))
        loft('Shin'+side,(s*.202,0,.385),[(-.21,.102,.127),(-.157,.13,.147),(.131,.153,.17),(.178,.144,.16)],
             layered(GOLD,STEEL,SILVER),14)
        gem('Shin'+side,(s*.206,-.172,.499),.092,.131,inner=BLUE)
    # A compact lion beard, carved moustache and crested, open helmet.
    for i in range(11):
        a=(i-5)*.251
        x=.215*sin(a)
        tube('Helm',[(x,-.044-.186*cos(a),2.047),(x,-.071-.191*cos(a),1.977),
            (.68*x,-.128-.135*cos(a),1.832+.139*abs(sin(a)))],
            [.055,.068,.001],BRONZE if i%3==0 else LEATHER,7,Z)
    for s in (1,-1):
        tube('Helm',[(0,-.273,2.035),(.064*s,-.293,2.034),(.134*s,-.268,1.994),(.191*s,-.236,2.031)],
            [.016,.049,.036,.002],BRONZE,9,Z)
        tube('Helm',[(s*.272,-.082,2.295),(s*.307,-.116,2.151),(s*.258,-.124,2.017)],
             [.061,.071,.035],GOLD,9)
        gem('Helm',(s*.288,-.184,2.14),.049,.083,inner=NAVY)
    loft('Helm',(0,.011,2.221),[(0,.346,.349),(.022,.376,.366),(.069,.348,.352),(.17,.305,.318),
        (.253,.25,.251),(.298,.12,.15),(.316,.01,.04)],layered(BRONZE,EDGE,STEEL,NAVY,STEEL,GOLD),24,
        lambda j,t,p:p-Z*(.191*max(0,-cos(t))*(1-j/6)))
    gem('Helm',(0,-.354,2.305),.133,.127,inner=TEAL)
    tube('Helm',[(0,-.332,2.296),(0,-.214,2.451),(0,0,2.532),(0,.224,2.482),(0,.344,2.307)],.04,GOLD)
    for i in range(9):
        a=i/8
        tube('Helm',[(0,-.221+.447*a,2.457),(0,-.233+.497*a,2.597),
            (0,-.196+.677*a,2.751-.192*a*a),(0,-.133+.787*a,2.752-.309*a**3)],
            [.063,.082,.067,.002],RED if i%3 else CLARET,10)
    ribbons(BLUE,GOLD,.217,.998)
    lion();spear()
