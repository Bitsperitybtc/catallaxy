"""Brückenhain. A yew recurve, glass feathers and a little travelling carillon."""
from sculpt import (m,V,X,Y,Z,loft,joint,grid,relief,tube,layered,gem,face,bead,cutstone,
    ring,fang,limbs,ribbons,INK,NAVY,STEEL,SILVER,GOLD,EDGE,CLARET,RED,LEATHER,TEAL,
    GLOW,BLACK,BLUE,WHITE,BRONZE,ROSE)
from math import sin,cos,tau,pi

ramps={
    'Liora':[
        '090e24 20304a 43556c','0b2d32 287162 93ca8e','331335 91342c dc6126','792227 df6a29 ffbd4b',
        '63311b d78b27 fbf19e','b57238 f8d773 fffda5','0d353b 066955 38b678','135344 1db085 c3f668',
        '2a1524 613126 c49243','196864 89f69e e1ffad','88f196 efff81 fffdf9','0b0b1c 120d1b 190c12',
        '2c1a34 5b4061 a27993','999c83 efe4b7 fffff6','6d2c20 a55425 e6a74d','8c4144 d77b4e ffc384'],
    'Sera':[
        '100f2f 242247 4d5376','351a44 893659 c9786a','240f38 452342 905374','593568 b18390 f8aea4',
        '7e361c de9225 fff098','dd6336 fed270 fffdb3','690f35 ba2b4d f46b5f','892147 f3616e ffb575',
        '382041 733955 b97570','0a435f 21c7d4 b2fff6','e86728 ffb346 ffffde','080629 160f2f 2b1939',
        '131f48 444e9a 8e9ae4','9690ac fff2dc ffffff','572139 b9563a f39461','7e333e c46c4c ffbc85']
}

def fitted(main,lining,armor=INK):
    loft('Hips',(0,0,0),[(.881,.151,.137),(.97,.264,.18),(1.074,.243,.151),(1.22,.195,.133)],armor,20)
    loft('Spine',(0,0,0),[(1.09,.216,.144),(1.269,.184,.146),(1.4,.212,.165),(1.63,.285,.212)],main,24)
    loft('Chest',(0,0,0),[(1.438,.223,.181),(1.552,.266,.203),(1.686,.305,.217),(1.769,.306,.19),
        (1.822,.189,.176),(1.882,.144,.123)],main,24)
    loft('Neck',(0,0,1.912),[(-.107,.11,.095),(.064,.102,.107)],ROSE)
    for i in range(2):
        loft('Hips',(0,0,1.222-i*.076),[(-.057,.248,.18),(-.046,.256,.193),(.022,.243,.194),(.043,.235,.174)],
            layered(GOLD,lining,BRONZE),20,lambda j,t,p:p+Z*(.086*sin(t+.6)*(-1)**i))
    gem('Hips',(.131,-.167,1.166),.082,.088,inner=TEAL)
    for s in (-1,1):
        bone='Thigh'+('R' if s<0 else 'L')
        loft(bone,(s*.162,0,.91),[(-.143,.161,.193),(-.114,.159,.186),(.028,.168,.184),(.186,.154,.172)],
            layered(GOLD,armor,main),12,lambda j,t,p:p-Z*(.058*sin(t)*s))
        tube('Chest',[(s*.028,-.232,1.538),(s*.232,-.169,1.644),(s*.319,-.092,1.812)],
            [.012,.017,.024],GOLD,8,Z)
        tube('Spine',[(s*.119,-.135,1.217),(s*.098,-.157,1.37),(s*.149,-.169,1.516)],.011,EDGE,6,X)
    loft('Chest',(0,0,1.79),[(-.035,.311,.212),(.014,.319,.221),(.084,.221,.162),(.127,.14,.123)],
        layered(GOLD,lining,lining),24,lambda j,t,p:p-Z*((.202-j*.051)*max(0,cos(t))**3))
    gem('Chest',(0,-.243,1.627),.089,.117,inner=TEAL)

def feather(b,p,h,wide,main,edge,normal=-Y):
    p=V(p);h=V(h)
    side=h.cross(normal).normalized()
    def f(t):return p+h*t+side*(.04*t*t)
    tube(b,[f(i/6) for i in range(7)],[.016,.016,.013,.012,.009,.006,.003],edge,6,normal)
    for sign in (-1,1):
        for i in range(6):
            v=i/7
            t=v+.12
            w=sign*wide*(.47+.53*sin(.97*pi*(v+.09)))*(1-.121*(i==5))
            corners=[f(v),f(t),f(min(1,t+.167))+side*w*.67,f(v+.093)+side*w]
            relief(b,corners,f(v+.09)+side*w*.38+normal*.011,main if i<4 else edge,edge if i==1 else main)

def liora():
    fitted(NAVY,LEATHER)
    face(STEEL,SILVER,RED,1)
    ribbons(RED,EDGE,.123,.95)
    for s in (-1,1):
        limbs(s,CLARET)
        hand='R' if s<0 else 'L'
        shoulder='Shoulder'+hand
        for j in range(3):
            loft(shoulder,(s*(.355+.056*j),.015,1.81-j*.062),
                [(-.081,.162,.169),(-.052,.171,.178),(.042,.151,.158),(.101,.032,.026)],
                layered(GOLD,NAVY if j!=1 else LEATHER,CLARET),13,
                lambda k,t,p:p-Z*(.05*s*sin(t)))
        for j in range(2):
            feather(shoulder,(s*.404,.028+j*.035,1.772-j*.061),(s*.184,.38+j*.077,.037),.067,CLARET,TEAL)
        # Winged, lacquered circlet, tapering ear and hanging glass drop.
        fang('Helm',(s*.212,-.018,2.132),(s*.236,.132,.163),.062,ROSE,BRONZE)
        cutstone('Helm',(s*.297,-.013,2.036),.034,.103,TEAL,EDGE)
    for i in range(3):
        feather('Helm',(-.269,.023,2.242),(-.118-.085*i,.16+.04*i,.538-.129*i),.066,RED if i!=1 else WHITE,EDGE)
    for j in (0,1):
        ring('Helm',(0,-.005,2.275+.046*j),X,Y,.316,.311,.015 if j==0 else .024,GOLD if j==0 else CLARET,27)
    gem('Helm',(0,-.32,2.296),.068,.085)
    # Layered plume follows a four-link ponytail.
    for i in range(4):
        b='Tail'+str(i);o=m.joints[b][0]
        if i==0:ring(b,o,X,Z,.129,.125,.043,GOLD)
        for j in range(4):
            q=o+X*((j-1.5)*.043)+Z*(.052*cos(j*2.7))
            tube(b,[q-Y*.133+Z*.089,q+Z*.057,q+Y*.172-Z*.124,q+Y*.278-Z*.173],
                [.061,.095,.07,.002],SILVER if (i+j*2)%3==0 else STEEL,9,X)
    # Split green sash, worn across the body and tied to the back quiver.
    loft('Neck',(0,0,1.857),[(-.178,.301,.252),(-.114,.312,.221),(-.027,.262,.241),(.067,.183,.192)],
        layered(EDGE,CLARET,RED),21,lambda i,t,p:p+Z*(.066*sin(t*2+.6)+.049*(1-cos(t))))
    tube('Chest',[(-.267,-.133,1.832),(-.164,-.214,1.724),(.081,-.218,1.519),(.218,-.092,1.442)],
        [.052,.043,.045,.055],LEATHER,9,Z)
    tube('Chest',[(.23,.25,1.209),(-.141,.342,1.793),(-.25,.354,1.938),(-.263,.358,1.958)],
        [.105,.147,.172,.181],layered(LEATHER,CLARET,GOLD),12)
    for j in range(4):
        p=V((-.24-.038*j,.326+.037*j,1.892+.022*j))
        tube('Chest',[p,p-X*.19+Z*.328],.014,EDGE,6)
        feather('Chest',p-X*.101+Z*.156,(-.13-.021*j,0,.188+.056*sin(j)),.036,RED,WHITE)
    # Each horn is a separate bone. The midpoint of the bowstring follows
    # the drawing hand while its tips stay attached to the flexible limbs.
    b='WeaponL'
    o=m.joints[b][0]
    tube(b,[o-Z*.18,o,o+Z*.18],[.056,.042,.056],LEATHER,10)
    m.joint('String',o+Y*.352,b)
    for sign in (-1,1):
        part='BowTop' if sign==1 else 'BowFoot'
        joint(part,o+Z*(sign*.144),b)
        control=[(.126,0),(.228,-.01),(.346,-.11),(.503,-.125),(.75,-.047),(.977,.242),(1.086,.352),(1.176,.298)]
        arc=[o+Z*sign*a+Y*y for a,y in control]
        tube(part,arc,[.074,.081,.072,.062,.047,.046,.048,.008],layered(GOLD,LEATHER,RED,NAVY,LEATHER,GOLD,EDGE),10,X)
        tube(part,[v-Y*.033-X*.034 for v in arc],[.015,.026,.021,.027,.02,.018,.012,.005],GLOW,7,X)
        for j in range(3):
            fang(part,arc[2]+Z*.068*sign*j,(-.02,-.26+j*.041,sign*(.177+j*.075)),.064,EDGE,RED,X)
        cutstone(part,arc[2]+X*.09,.065,.114,TEAL,EDGE)
        cutstone(part,arc[2]-X*.09,.065,.114,TEAL,EDGE)
        tube(lambda j,k:part if j==0 else 'String',[arc[6],m.joints['String'][0]],.008,WHITE,6,X)
def bell(bone,at,k,body=GOLD):
    # The cavity and clapper stay readable in the low camera too.
    o=V(at)
    shape=[(-.236,.25),(-.249,.288),(-.203,.292),(-.165,.245),(-.086,.199),
        (.107,.173),(.178,.144),(.218,.088),(.226,.024)]
    loft(bone,o,[(h*k,r*k,r*k) for h,r in shape],
        layered(BRONZE,EDGE,body,CLARET,body,GOLD,EDGE,body),20)
    ring(bone,o+Z*(.276*k),X,Z,.071*k,.082*k,.021*k,EDGE,20)
    loft(bone,o,[(-.204*k,.249*k,.249*k),(-.107*k,.131*k,.131*k),(-.086*k,.003,.003)],INK,18)
    tongue=bone
    if bone.startswith('Chime'):
        tongue='Tongue'+bone[5:]
        joint(tongue,o+Z*.01*k,bone)
        ring(bone,o-Z*.213*k,X,Y,.29*k,.29*k,.016*k,CLARET,24)
        for side in (-1,1):
            # Two open leaves and a small sunburst around the hanging crown.
            v=X*side
            for j in range(3):
                base=o+k*(v*(.094+.053*j)+Z*(.173-.049*j))
                fang(bone,base,k*(v*(.175+.055*j)+Z*(.381-.123*j)),.066*k,WHITE,EDGE)
        ring(bone,o+Z*.291*k,X,Z,.214*k,.217*k,.017*k,GOLD,14,pi,.0)
    tube(tongue,[o-Z*.047*k,o-Z*.243*k],.021*k,BRONZE,7)
    bead(tongue,o-Z*.265*k,.086*k,GLOW,9)
    for i in range(6):
        a=tau*i/6
        cutstone(bone,o+(X*sin(a)-Y*cos(a))*.192*k,.042*k,.086*k,TEAL,EDGE)

def sera():
    fitted(WHITE,CLARET,BLUE)
    face(STEEL,SILVER,TEAL,3)
    ribbons(RED,GOLD,.231,1.08)
    # A scalloped choir mantle, rose-coloured inside, ivory on the high folds.
    for j in range(2):
        loft('Chest',(0,0,1.801-j*.031),
            [(-.164,.437-j*.031,.291),(-.151,.438-j*.031,.297),(.029,.347,.269),(.088,.201,.173)],
            layered(GOLD,CLARET if j else WHITE,EDGE),36,
            lambda k,t,p:p+Z*((.066*cos(t*6+.14)-.103*cos(t))*(3-k)*.33))
    ring('Neck',(0,.008,1.861),X,Y,.235,.231,.043,CLARET)
    gem('Chest',(0,-.303,1.585),.108,.156,inner=TEAL)
    for s in (-1,1):
        side='R' if s<0 else 'L'
        shoulder='Shoulder'+side
        limbs(s,WHITE)
        # Deep sleeves and gold wands with ribbon finials guide the bells.
        loft(shoulder,(.367*s,.0,1.762),[(-.186,.179,.226),(-.159,.191,.242),(-.032,.216,.239),(.106,.152,.173),(.139,.021,.028)],
            layered(GOLD,CLARET,WHITE,SILVER),18)
        for i in range(3):
            fang(shoulder,(s*(.369+i*.056),-.057,1.785-i*.037),(s*(.124+i*.018),.099,.214-.026*i),.063,WHITE,EDGE)
        hand='Weapon'+side
        o=m.joints[hand][0]
        tube(hand,[o-Z*.221,o-Z*.12,o+Z*.153,o+Z*.375,o+Z*.563],[.03,.026,.034,.022,.013],
            layered(GOLD,BRONZE,GOLD,EDGE),10)
        ring(hand,o+Z*.438,X,Z,.116,.169,.024,EDGE,17)
        for k in (-1,1):
            fang(hand,o+X*k*.066+Z*.428,X*k*.126+Z*.274,.051,WHITE,GOLD)
        cutstone(hand,o+Z*.61,.061,.132,TEAL,GLOW)
        bell(hand,o-Z*.227,.25,TEAL)
        # Each half has separate folds skinned toward its own thigh.
        def pan(t,v,layer):
            length=.456+layer*.269+.291*(1-cos(t))*.5
            width=.219+v*(.421-layer*.069)+.026*v*cos(8*t)
            z=1.238-v*length+.077*(cos(8*t)-.77)*v**5
            return V((s*width*sin(t),-width*.91*cos(t)+.112*v,z))
        for layer in (1,0):
            def drape(j,i):
                follow=min(.89,j*.084)*max(.036,min(1,(1.83-(.04+i*.107))*1.6))
                return {'Hips':1-follow,'Thigh'+side:follow}
            grid(drape,[[pan(.04+i*.107,j/21,layer) for i in range(30)] for j in range(22)],
                lambda j,i:GOLD if j in (17,20) or i in (0,28) else (CLARET if i%7 else RED) if layer else WHITE,
                flip=s>0)
        # Side buns and hand-braided hair. Ribbons continue behind the shoulders.
        bead('Helm',(s*.237,.176,2.294),(.15,.16,.152),STEEL,17)
        ring('Helm',(s*.267,.192,2.291),Y,Z,.143,.162,.024,GOLD,22)
        for i in range(5):
            c=V((s*(.251+.068*sin(i*.713)),.191+i*.037,2.205-.106*i))
            bead('Helm',c,(.098,.094,.101),STEEL if i%2==0 else SILVER,10)
            bead('Helm',c+X*.082*s+Z*.036,.05,STEEL,9)
        for i in range(4):
            fang('Helm',(s*.246,-.016,2.236+i*.013),(s*(.175-.035*i),.044,.033+.084*i),.046,
                WHITE if i%2 else GOLD,EDGE)
        bell('Helm',(s*.28,-.056,2.004),.22)
        for i in range(2):
            b='Chime'+side+str(i)
            p=V((s*(.883+i*.193),.347-i*.24,1.864-i*.614))
            joint(b,p,'Root')
            bell(b,p,.864 if i==0 else .677)
            ring(b,p+Z*(.289 if not i else .24),X,Y,.161,.161,.014,GLOW,24)
            for k in range(2):
                fang(b,p+X*(2*k-1)*.059+Z*.2,((2*k-1)*.139,0,.207),.043,WHITE,EDGE)
    # A circlet like the petals of a magnolia.
    for i in range(-4,5):
        a=i*.323
        p=V((.309*sin(a),-.312*cos(a),2.245+.076*abs(sin(a))))
        fang('Helm',p,(.08*sin(a),-.019*cos(a),.177+.133*(1-abs(sin(a)))),.076,
            GOLD if i%2 else WHITE,EDGE)
        bead('Helm',p,.036,GOLD)
    gem('Helm',(0,-.322,2.322),.057,.091)
    for j in range(4):
        b='Tail'+str(j)
        p=m.joints[b][0]
        tube(b,[p-Y*.083+Z*.141,p,p+Y*.167-Z*.169],[.076,.125,.02],
            layered(STEEL,SILVER),11)
        ring(b,p,X,Z,.144,.078,.018,GOLD,14)
