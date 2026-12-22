"""Thessa, mage of the four elements. She shares the painter's tools and the
face with Nyra (night.py) but has her own cloth, colours and silhouette:
a large bent hat, copper waves, a fur collar, a ring staff and a floating book."""
from math import sin,cos,tau,pi,sqrt
import numpy as np
import bpy
import model as m
from model import V,X,Y,Z,loft,joint,grid,tube,layered
from night import (SUIT,CLOTH,SILK,HAIR,GOLD,TRIM,SKIN,EYE,LEATHER,BLADE,GLOW,FUR,SCARF,PEARL,NIGHT,GEM,N,
    rgb,mix,smooth,ramp,noise,star,ball,hoop,stone,curve,lock,face)
# Four jewels, one per element. The two warm cells glow in the shader.
FIRE,WATER,AIR,EARTH=GLOW,GEM,PEARL,SCARF

def triangle(x,y,cx,cy,r,up,bar):
    """Alchemical sign of an element, drawn as a thin line."""
    s=1 if up else -1
    a,b=x-cx,(y-cy)*s
    d=np.maximum(np.abs(a)*.866+b*.5,-b)-r*.5
    line=smooth(.0062,.003,np.abs(d))
    if bar:line=np.maximum(line,smooth(.005,.0025,np.abs(b-r*.12))*(np.abs(a)<r*.62))
    return line

def paint_eye(x,y):
    a,b=x*2-1,y*2-1
    c=mix(np.broadcast_to(rgb('c9d3e4'),x.shape+(3,)),rgb('ffffff'),smooth(.75,-.1,b))
    ir=np.hypot((a+.03)/.62,(b+.06)/.86)
    glow=ramp(np.clip((-b+.72)/1.5,0,1),'053a4a','0a7d8c','1fc0b0','9af0a0','fff4a8')
    rays=.05*np.sin(np.arctan2(b+.06,a+.03)*22)
    c=mix(c,glow+rays[...,None]*smooth(.2,.8,ir)[...,None],smooth(1.,.95,ir))
    c=mix(c,rgb('04222e'),smooth(.86,.96,ir)*smooth(1.04,.98,ir))
    c=mix(c,rgb('04222e'),smooth(.27,.22,np.hypot(a+.03,(b+.02)/1.35)))
    c=mix(c,rgb('fff6c8'),.65*smooth(.3,.05,np.hypot((a+.02)/1.5,b+.62)))
    c=mix(c,rgb('ffffff'),smooth(.235,.19,np.hypot(a+.29,(b-.33)*.86)))
    c=mix(c,rgb('ffffff'),.9*smooth(.115,.085,np.hypot(a-.25,b+.33)))
    c=mix(c,rgb('3a2030'),.5*smooth(.36,.86,b))
    return mix(c,rgb('2a0f12'),smooth(.7,.8,b+.17*a*a))

def atlas():
    img=bpy.data.images.new('Elemental brocade',width=4*N,height=4*N,alpha=False)
    sheet=np.ones((4*N,4*N,4),dtype='float32')
    y,x=np.mgrid[0:1:complex(N),0:1:complex(N)]
    rng=np.random.default_rng(411)
    cloud=noise(rng,x,y,5)*.6+noise(rng,x,y,13)*.4
    weave=.5+.5*np.sin(x*tau*64)*np.sin(y*tau*64)
    def put(i,c):sheet[i//4*N:(i//4+1)*N,i%4*N:(i%4+1)*N,:3]=np.clip(c,0,1)
    def jewel(i,*c):
        facet=np.abs(((x*3+y*2)%1)-.5)*2
        put(i,ramp(.2+.6*y+.28*facet,*c))
    # Ivory linen with a woven stripe
    c=ramp(.2+.6*y+.22*(cloud-.5)+.03*weave,'c3ab95','f1e2cb','fffaf0')
    put(SUIT,mix(c,rgb('d9b98c'),.35*smooth(.93,1,np.abs(np.sin(x*tau*8)))))
    # Deep teal brocade with the four signs
    c=ramp(.1+.72*y+.3*(cloud-.5)+.03*weave,'06263c','0d4a63','1c8290')
    for r in range(4):
        for k in range(4):
            cx,cy=((k+.5+.5*(r%2))/4)%1,(r+.5)/4
            e=(r+k)%4
            c=mix(c,rgb('ffd98a'),.72*triangle(x,y,cx,cy,.062,e in (0,2),e>1))
            c=mix(c,rgb('ffe9b0'),.5*star(x,y,(cx+.125)%1,cy,.02))
    put(CLOTH,c)
    c=ramp(.12+.72*y+.3*(cloud-.5)+.1*np.sin(x*tau*7+3*y),'a02a12','f0702a','ffc257')
    put(SILK,mix(c,rgb('fff0b8'),.25*smooth(.9,1,np.sin(x*tau*7+3*y))))
    strands=sum(np.sin(x*tau*f+rng.random()*6+1.7*np.sin(y*2.1+f))*w for f,w in ((7,.32),(17,.27),(31,.22),(59,.19)))
    c=ramp(np.clip(.34+.5*y+.2*strands,0,1),'7c2414','c84a1e','f07c30','ffb25a')
    c=mix(c,rgb('ffe2a0'),.6*np.exp(-((y-.33-.035*np.sin(x*tau*9))/.055)**2))
    c=mix(c,rgb('ffd670'),.7*smooth(.7,1.02,y+.05*strands))
    put(HAIR,mix(c,rgb('64180f'),.5*smooth(-.55,-1,strands)))
    c=ramp(.2+.62*y+.2*np.cos(9*x+2)*(1-y)+.12*(cloud-.5),'7a3a1c','dc963c','ffd977','fffbe0')
    lines=np.abs(np.sin(x*tau*6+2.2*np.sin(y*tau*2)))
    put(GOLD,mix(c,rgb('8a4420'),.5*smooth(.12,.02,lines)))
    # Border: gold thread, small lozenges in the colours of the elements
    c=ramp(.3+.5*y+.2*(cloud-.5),'c08636','f8d684','fff6d0')
    d=np.abs((x*8)%1-.5)+np.abs(y-.5)*1.25
    four=np.floor(x*8).astype(int)%4
    for e,code in enumerate(('e8501e','1f8fe0','9be8d8','6f8f2c')):
        c=mix(c,rgb(code),smooth(.33,.29,d)*(four==e))
    put(TRIM,c)
    put(SKIN,ramp(.35+.5*y+.08*(cloud-.5),'e79683','ffcfae','ffeada'))
    put(EYE,paint_eye(x,y))
    c=ramp(.12+.66*y+.35*(cloud-.5),'3a1a10','74391f','b4703c')
    grain=np.sin(x*tau*9+3*np.sin(y*5+x*4))
    c=mix(c,rgb('2c120b'),.35*smooth(.7,1,grain))
    stitch=smooth(.03,.018,np.abs(y-.12))*(np.sin(x*tau*18)>-.1)
    put(LEATHER,mix(c,rgb('ffd9a0'),.7*stitch))
    put(BLADE,ramp(.2+.6*y+.08*np.sin(x*tau*3),'5c7f94','b6d8e0','ffffff'))
    tuft=np.abs(np.sin(x*tau*13+4*np.sin(y*5)))
    put(FUR,mix(ramp(.2+.7*y,'cdb9a4','f6ebdc','ffffff'),rgb('b79c84'),.45*smooth(.25,.02,tuft)))
    put(NIGHT,ramp(.1+.65*y+.2*(cloud-.5)+.05*weave,'071a2a','0e3146','1f5a6c'))
    jewel(FIRE,'d8290c','ff8a24','fff2a0');jewel(WATER,'0b48c4','28a8ff','d6f8ff')
    jewel(AIR,'4fbfa6','b4f7e2','ffffff');jewel(EARTH,'4a5a14','a4b83a','f0eca0')
    img.pixels.foreach_set(sheet.ravel());img.pack()
    mat=bpy.data.materials.new('Elemental brocade');mat.use_nodes=True
    nodes=mat.node_tree.nodes;tex=nodes.new('ShaderNodeTexImage');tex.image=img
    mat.node_tree.links.new(tex.outputs['Color'],nodes.get('Principled BSDF').inputs['Base Color'])
    return mat

def chain(name,count,f):
    f=max(0,min(count-1,f))
    return {name+str(q):max(0,1-abs(f-q)) for q in range(count)}

# ---------------------------------------------------------------- head
def head():
    b='Helm'
    face(False)
    loft(b,(0,.026,2.19),[(-.1,.25,.236),(-.02,.284,.282),(.11,.278,.268),(.2,.215,.216),(.262,.09,.1),(.276,.008,.01)],
        HAIR,28,lambda j,t,p:p+Z*((.186*cos(t))*(1-min(j,4)/4)))
    crown=V((.02,.05,2.44))
    def fringe(a,end,w,bend=0,th=.03,out=.004):
        d=V((sin(a),-cos(a),0));t=V((cos(a),sin(a),0));mid=(2.38+end)/2
        lock(b,[crown+d*.04,crown+d*.14,V((0,.02,2.38))+d*.262+t*bend*.1,V((0,.02,mid))+d*.31+t*bend*.6,
            V((0,.02,end))+d*(.285+out)+t*bend],w,th,axis=t,steps=14,full=.5,blunt=1.35)
    # Parted on her right. A wide wave crosses the brow.
    for a,end,w,bend in ((-1.08,2.04,.06,.03),(-.86,2.1,.062,.06),(-.62,2.16,.062,.07),(-.38,2.215,.05,.05),
                         (-.12,2.225,.056,-.07),(.12,2.2,.066,-.1),(.38,2.165,.068,-.11),(.64,2.115,.066,-.09),(.88,2.06,.06,-.05),(1.1,2.01,.058,-.02)):
        fringe(a,end,w,bend)
    fringe(.02,2.12,.017,-.05,.012,.012)
    for s in (-1,1):                                      # curls in front of the shoulders
        for k,(x0,y0,end,w) in enumerate(((.25,-.17,1.6,.064),(.288,-.09,1.7,.06),(.3,.0,1.78,.06))):
            pts=[crown+V((s*.1,-.05,-.01)),(s*x0,y0,2.33)]
            n=6
            for i in range(1,n+1):
                f=i/n;z=2.3+(end-2.3)*f
                pts.append((s*(x0+.012+.036*sin(i*2.25+k)),y0-.05*f*(1 if k==0 else -.2)+.03*cos(i*2.25+k),z))
            lock(b,pts,w,.044,axis=(Y*.8+X*s*.6).normalized(),steps=24,blunt=1.5)
        ball(b,(s*.262,-.13,1.985),(.018,.018,.03),FIRE if s<0 else WATER,10,7)
        hoop(b,(s*.262,-.13,2.02),X,Z,.013,.013,.004,GOLD,12)
    # Long waves on the tail bones
    def fall(a,length,r0,w,phase,layer=0):
        pts=[]
        for i in range(9):
            f=i/8
            z=2.3-f*length
            r=.27+.05*sin(pi*min(1,f*1.6))+r0*f+.026*sin(f*11+phase)
            pts.append(V((sin(a)*r*(1-.25*f)+.03*sin(f*11+phase+1.4),.03-cos(a)*r+.1*f+.05*layer*f,z)))
        lock(lambda j,i:chain('Tail',4,j/22*4.6-.5),pts,w,.05,axis=V((cos(a),sin(a),0)),steps=22,full=.35,blunt=1.7,root=.6)
    for i in range(13):
        a=.55*pi+i/12*.9*pi;k=abs(i-6)/6
        fall(a,1.22-.3*k+.07*(i%2),.05,.09,i*1.9)
    for i in range(9):
        a=.62*pi+i/8*.76*pi
        fall(a,.92+.08*(i%2),.1,.08,i*2.3+1,1)
    hat()

def hat():
    b='Helm'
    # The hat sits on the back of the head, so the face stays visible from above.
    o=V((0,.075,2.375));up=(Z+Y*.5).normalized();fore=(up.cross(X)).normalized()
    if fore.y>0:fore=-fore
    def place(x,f,h):return o+X*x+fore*f+up*h
    def rim(a,r):
        front=max(0,cos(a))
        wave=.045*sin(2*a+.4)+.028*sin(3*a+1)
        lift=(r-.3)/.36
        return place(r*1.06*sin(a),r*cos(a),(wave+.15*front**2-.09*abs(sin(a))**3-.03)*max(0,lift)**1.4)
    A=[tau*i/60 for i in range(60)];R=[.24,.33,.42,.5,.57,.625,.65,.655]
    top=[[rim(a,r)+up*.014 for a in A] for r in R]
    under=[[rim(a,r)-up*.014 for a in A] for r in R]
    grid(b,top,lambda j,i:TRIM if j>=5 else CLOTH,True)
    grid(b,under,lambda j,i:GOLD if j>=6 else SILK,True,flip=True)
    grid(b,[top[-1],under[-1]],GOLD,True)
    # Bent cone on three bones
    spine=curve([place(0,0,-.02),place(0,-.01,.18),place(.02,-.05,.36),place(.07,-.15,.5),place(.15,-.27,.55),place(.23,-.34,.47)],26)
    radii=[.3*(1-(i/26)**.82*.93)+.012*sin(i*1.9)*(i>4) for i in range(27)]
    tube(lambda j,i:{'Helm':1} if j<4 else chain('Hat',3,(j-4)/22*2.9-.4),spine,radii,CLOTH,28,X)
    # soft folds where the cone bends
    for k in (9,13):hoop('Hat0' if k==9 else 'Hat1',spine[k],X,(spine[k+1]-spine[k-1]).normalized().cross(X).normalized(),radii[k]*1.03,radii[k]*1.03,.013,CLOTH,24)
    tip=spine[-1]
    hoop('Hat2',tip-Z*.045,X,Z,.03,.036,.007,GOLD,16)
    for k in range(4):                                    # star charm at the tip
        a=k*pi/2;c=tip-Z*.13
        d=X*cos(a)+Z*sin(a);u=X*-sin(a)+Z*cos(a)
        for y in (-1,1):m.relief('Hat2',[c+d*.075,c+(d+u)*.017,c,c+(d-u)*.017],c+d*.02+Y*y*.016,GOLD)
    ball('Hat2',tip-Z*.13,.021,FIRE,10,7)
    # Band with one jewel per element
    band=[]
    for h,r in ((.03,.3),(.036,.316),(.105,.292),(.112,.276)):
        band.append([place(r*sin(a),r*cos(a)-.004,h) for a in A])
    grid(b,band,lambda j,i:GOLD if j!=1 else SILK,True)
    for a,c in ((-.54,WATER),(-.18,FIRE),(.18,AIR),(.54,EARTH)):
        p=place(.306*sin(a),.306*cos(a),.07)
        ball(b,p,(.036,.026,.046),c,12,8)
        hoop(b,p,X*cos(a)-fore*sin(a),up,.041,.05,.008,GOLD,18)
    # Feather and a silk bow on her left
    q=place(.3,.02,.08)
    for k,(c,l) in enumerate(((FUR,1),(PEARL,.8),(SILK,.62))):
        lock(b,[q,q+X*.08+up*.12*l-fore*.05,q+X*.16+up*.26*l-fore*.2*l,q+X*.13+up*.3*l-fore*.42*l],.05,.012,c,fore,14,root=.3)
    ball(b,q,.04,GOLD,12,8);ball(b,q+X*.03,.022,FIRE,10,7)

# ---------------------------------------------------------------- body
def torso():
    n=30
    loft('Hips',(0,0,0),[(.872,.07,.08),(.915,.172,.142),(.99,.236,.176),(1.075,.232,.164),(1.17,.194,.14),(1.24,.176,.13)],NIGHT,n)
    loft('Spine',(0,0,0),[(1.15,.19,.138),(1.27,.166,.125),(1.36,.172,.132),(1.47,.205,.156),(1.6,.234,.178)],SUIT,n)
    def bust(j,t,p):
        f=max(0,cos(t))**1.6*max(0,1-abs(p.z-1.612)/.12)
        return p-Y*.05*f*(1-.34*max(0,1-abs(sin(t))/.2))
    loft('Chest',(0,0,0),[(1.45,.2,.152),(1.53,.226,.174),(1.59,.243,.184),(1.65,.25,.18),(1.685,.252,.172)],SUIT,n,bust)
    loft('Chest',(0,0,0),[(1.68,.249,.168),(1.72,.258,.16),(1.79,.246,.142),(1.85,.138,.11)],SKIN,n,bust)
    loft('Chest',(0,0,0),[(1.662,.254,.184),(1.668,.262,.19),(1.694,.262,.184),(1.7,.254,.176)],layered(GOLD,TRIM,GOLD),n,bust)
    loft('Neck',(0,0,1.9),[(-.1,.09,.08),(-.02,.076,.072),(.08,.082,.082)],SKIN,20)
    loft('Neck',(0,-.002,1.9),[(-.018,.082,.078),(-.012,.089,.085),(.022,.088,.084),(.028,.081,.077)],layered(GOLD,NIGHT,GOLD),20)
    ball('Neck',(0,-.097,1.888),(.02,.016,.026),WATER,10,7)
    # Teal corset with a pointed front, laced in gold
    loft('Spine',(0,0,0),[(1.15,.205,.152),(1.165,.206,.154),(1.3,.178,.14),(1.45,.214,.17),(1.462,.212,.168)],
        layered(TRIM,CLOTH,CLOTH,TRIM),n,lambda j,t,p:p+Z*(.06*max(0,cos(t))**3*(1 if j>2 else -1)))
    for k in range(5):
        z=1.17+k*.055
        for s in (-1,1):tube('Spine',[(s*.042,-.156-.003*k,z),(0,-.17-.003*k,z+.026),(-s*.042,-.158-.003*k,z+.052)],.0062,GOLD,6,Z)
    # Sash, large bow behind
    loft('Hips',(0,0,1.13),[(-.05,.226,.17),(-.044,.236,.18),(.036,.216,.164),(.044,.206,.154)],layered(GOLD,SILK,GOLD),n,lambda j,t,p:p+Z*.03*cos(2*t))
    for s in (-1,1):
        lock('Hips',[(0,.18,1.13),(s*.12,.24,1.21),(s*.25,.27,1.17),(s*.2,.25,1.06),(s*.02,.2,1.11)],.075,.026,SILK,Z,16,root=.4,tip=.4)
        lock('Hips',[(0,.2,1.12),(s*.07,.28,1.0),(s*.12,.34,.84),(s*.17,.36,.66)],.065,.012,SILK,X,14,root=.4,tip=.75)
    ball('Hips',(0,.215,1.13),(.05,.04,.05),GOLD,12,8)
    stone('Hips',(0,-.2,1.115),.05,.066,FIRE)
    # Potions and a charm on the belt
    for x,c in ((-.2,WATER),(-.245,EARTH)):
        y=-.1 if x>-.22 else -.03
        ball('ThighR',(x-.02,y,.995),(.032,.032,.036),c,12,8)
        tube('ThighR',[(x-.02,y,1.02),(x-.02,y,1.055)],[.014,.012],LEATHER,9)
        hoop('ThighR',(x-.02,y,1.028),X,Y,.016,.016,.005,GOLD,12)

def skirt():
    # Ivory pleats in front, a long teal overskirt that opens like a flower.
    for s,side in ((-1,'R'),(1,'L')):
        leg='Thigh'+side
        def swing(t,v):
            f=min(.9,v*1.45)*max(.05,min(1,(2.7-t)*.7+.1))
            return {'Hips':1-f,leg:f}
        def short(t,v,off=0):
            r=.228+v*.17+.018*sin(t*17)*v-off
            return V((s*r*sin(t),-r*.84*cos(t),1.12-v*.3+.012*sin(t*17)*v))
        A=[.0+pi*i/54 for i in range(55)]
        grid(lambda j,i:swing(A[i],j/9),[[short(a,j/9) for a in A] for j in range(10)],
            lambda j,i:TRIM if j==8 else SUIT,flip=s>0)
        grid(lambda j,i:swing(A[i],j/9),[[short(a,j/9,.011) for a in A] for j in range(10)],SILK,flip=s<0)
        def long(t,v,off=0):
            open_=.66+.5*v**.8                           # front edge swings away
            a=open_+(pi-open_)*t
            r=.238+v*.33+.03*sin(a*9)*v+.05*v*v-off
            end=.34+.12*(1-t)**2+.02*sin(a*9)
            return V((s*r*sin(a),-r*.88*cos(a)+.07*v*v,1.145-v*(1.145-end)))
        T=[i/30 for i in range(31)]
        def heavy(t,v):
            f=min(.74,v*1.1)*max(.04,1-t*1.15)
            return {'Hips':1-f,leg:f}
        rows=[[long(t,j/20) for t in T] for j in range(21)]
        inner=[[long(t,j/20,.013) for t in T] for j in range(21)]
        grid(lambda j,i:heavy(T[i],j/20),rows,lambda j,i:GOLD if j==19 else TRIM if j==18 or i==0 else CLOTH,flip=s>0)
        grid(lambda j,i:heavy(T[i],j/20),inner,SILK,flip=s<0)

def leg(s,side):
    thigh,shin,foot='Thigh'+side,'Shin'+side,'Foot'+side
    n=20
    loft(thigh,(s*.163,-.004,0),[(.86,.119,.132),(.95,.134,.148),(1.03,.13,.138),(1.08,.114,.122)],SKIN,n)
    loft(thigh,(s*.17,-.012,0),[(.556,.076,.085),(.62,.09,.1),(.74,.109,.121),(.845,.124,.137)],NIGHT,n)
    loft(thigh,(s*.167,-.01,0),[(.83,.127,.14),(.838,.136,.149),(.872,.137,.15),(.88,.129,.142)],layered(GOLD,SILK,GOLD),n)
    ball(thigh,(s*.17,-.158,.855),(.022,.016,.026),AIR,10,7)
    loft(shin,(s*.2,.004,0),[(.108,.06,.072),(.2,.063,.077),(.34,.083,.097),(.46,.09,.1),(.545,.082,.09),(.62,.077,.086)],
        layered(LEATHER,LEATHER,LEATHER,NIGHT,NIGHT),n)
    # Folded boot cuff
    loft(shin,(s*.2,.004,0),[(.37,.09,.103),(.38,.118,.13),(.47,.128,.14),(.482,.116,.128),(.476,.094,.106)],
        layered(GOLD,CLOTH,GOLD,SILK),n,lambda j,t,p:p-Z*.045*max(0,cos(t))**2*(j<2))
    for k in range(4):
        z=.17+k*.05
        tube(shin,[(s*.2-.034,-.062-.006*k,z),(s*.2,-.086-.006*k,z+.012),(s*.2+.034,-.062-.006*k,z)],.006,GOLD,6,Z)
    loft(foot,(s*.209,-.05,0),[(.012,.056,.15),(.026,.074,.176),(.044,.076,.175),(.08,.07,.146,0,.02),(.125,.062,.1,0,.05),(.165,.062,.076,0,.058)],
        layered(GOLD,LEATHER,LEATHER,LEATHER,LEATHER),n)
    loft(foot,(s*.209,.055,0),[(0,.026,.028),(.05,.036,.04),(.09,.046,.05)],GOLD,12)
    lock(foot,[(s*.209,-.215,.045),(s*.209,-.252,.066),(s*.209,-.262,.115)],.026,.02,GOLD,X,7)

def arm(s,side):
    upper,lower,hand,shoulder='Arm'+side,'Bracer'+side,'Hand'+side,'Shoulder'+side
    tube(upper,curve([(s*.262,0,1.752),(s*.33,0,1.722),(s*.4,.004,1.61),(s*.462,.006,1.5),(s*.512,0,1.415)],12),
        [.066,.078,.08,.076,.072,.068,.065,.064,.063,.062,.062,.061,.058],SKIN,18)
    p,q=V((s*.36,.002,1.68)),V((s*.48,.004,1.468));d=(q-p).normalized()
    # Puffed ivory sleeve, gold ring, then the great bell sleeve
    tube(upper,[p+d*t for t in (-.03,.0,.04,.08,.105)],[.075,.108,.12,.1,.078],SUIT,20)
    for t in (.108,.2):
        o=p+d*t;tube(upper,[o-d*.012,o-d*.008,o+d*.008,o+d*.012],[.07,.079,.079,.07],GOLD,16)
    line=curve([(s*.5,0,1.44),(s*.541,-.05,1.36),(s*.578,-.12,1.24),(s*.594,-.168,1.15)],14)
    tube(lower,line,[.061,.063,.062,.06,.058,.056,.054,.052,.051,.05,.049,.048,.047,.047,.048],SKIN,16)
    flare=curve([(s*.508,-.006,1.43),(s*.541,-.04,1.355),(s*.57,-.07,1.27),(s*.6,-.075,1.15)],12)
    widths=[.071,.077,.084,.091,.099,.108,.118,.13,.143,.157,.17,.182,.19]
    def drape(off):
        rows=[]
        for j,(c,w) in enumerate(zip(flare,widths)):
            k=j/12
            rows.append([c+V(((w-off)*cos(a),(w-off)*sin(a)*1.1,-.26*k**2.2*max(0,sin(a))**1.5+.012*k*sin(a*7))) for a in [tau*i/26 for i in range(26)]])
        return rows
    grid(lower,drape(0),lambda j,i:GOLD if j in (0,11) else TRIM if j==10 else CLOTH if j<4 else SUIT,True,flip=True)
    grid(lower,drape(.01),SILK,True)
    c=V((s*.602,-.193,1.096))
    loft(hand,c,[(-.07,.034,.048),(-.05,.053,.063),(.0,.062,.062),(.045,.054,.052),(.075,.046,.046)],SKIN,16)
    hoop(hand,c+Z*.066,X,Y,.054,.054,.01,GOLD,18)
    ball(hand,c+V((s*.004,-.064,.02)),(.017,.012,.021),AIR if s<0 else EARTH,10,7)
    for i in range(4):
        x=s*(.566+i*.026)
        tube(hand,[(x,-.225,1.118),(x,-.262,1.094),(x,-.266,1.054),(x,-.226,1.03),(x,-.19,1.044)],[.0135,.0155,.0148,.0138,.011],SKIN,8)
    tube(hand,[(s*.552,-.2,1.118),(s*.538,-.24,1.1),(s*.562,-.266,1.076)],[.019,.018,.011],SKIN,8)

def mantle():
    # Fur collar and two broad cape halves on the silk bones
    n=40
    def ruff(j,t,p):return p+Z*(.022*sin(t*11)+.05*max(0,-cos(t)))
    loft('Chest',(0,.012,1.79),[(-.075,.3,.2),(-.03,.352,.248),(.035,.345,.246),(.08,.27,.196),(.075,.18,.14)],FUR,n,ruff)
    for i in range(34):
        a=tau*i/34
        o=V((.335*sin(a),.012-.236*cos(a),1.79+.04*max(0,-cos(a))))
        d=V((sin(a),-cos(a),0))
        lock('Chest',[o,o+d*.045+Z*.02,o+d*.085-Z*(.035+.02*(i%3))],.046,.03,FUR,V((cos(a),sin(a),0)),7)
    stone('Chest',(0,-.262,1.752),.05,.068,WATER)
    hoop('Chest',(0,-.262,1.752),X,Z,.076,.09,.011,GOLD,24)
    for s in (-1,1):
        tube('Chest',[(s*.07,-.266,1.752),(s*.16,-.252,1.73),(s*.25,-.19,1.76)],[.011,.009,.007],GOLD,7,Z)
        ball('Chest',(s*.16,-.262,1.73),(.02,.015,.024),FIRE if s<0 else EARTH,10,7)
    for s,side in ((-1,'R'),(1,'L')):
        def cloth(u,v,off=0):                             # u from the spine to the arm
            wide=.27+.26*v+.06*sin(pi*v)
            x=.012+u*wide
            y=.2+.52*v+.05*sin(v*7)-(.16-.03*v)*u*u+.026*sin(u*13+v*2)*v
            z=1.8-1.42*v+.06*u*v+.06*v**6*sin(u*9)
            return V((s*x,y-off,z))
        def weight(j,i):return chain('Silk'+side,5,j/26*4.7-.35)
        rows=[[cloth(i/14,j/26) for i in range(15)] for j in range(27)]
        inner=[[cloth(i/14,j/26,.013) for i in range(15)] for j in range(27)]
        dress=lambda j,i:GOLD if j==25 else TRIM if j in (23,24) or i==13 else CLOTH
        grid(weight,rows,dress,flip=s>0)
        grid(weight,inner,SILK,flip=s<0)
        for i in (0,7,14):ball('Silk'+side+'4',rows[-1][i]-Z*.014,.018,GOLD,8,6)

# ---------------------------------------------------------------- tools
def staff():
    b='WeaponR';o=V((-.601,-.193,1.104))
    # Two woods twisted around each other
    for k in (0,1):
        pts=[];r=[]
        for i in range(41):
            t=i/40;z=-.98+2.08*t;a=t*tau*2.6+k*pi;w=.016+.012*sin(pi*t)
            pts.append(o+V((w*cos(a),w*sin(a),z)));r.append(.021+.006*sin(pi*t))
        tube(b,pts,r,LEATHER,9)
    for z,w in ((-.98,.036),(-.32,.044),(-.16,.044),(.22,.044),(1.02,.05),(1.08,.058)):
        tube(b,[o+Z*(z-.02),o+Z*(z-.012),o+Z*(z+.012),o+Z*(z+.02)],[w*.8,w,w,w*.8],GOLD,16)
    loft(b,o,[(-1.09,.003,.003),(-1.03,.03,.03),(-.985,.034,.034)],GOLD,12)
    tube(b,[o+Z*(-.14+.05*k) for k in range(8)],.036,SILK,14)
    # Open ring head, a cradle of two horns and a floating heart
    c=o+Z*1.4
    hoop(b,c,X,Z,.235,.25,.026,GOLD,40)
    hoop(b,c,X,Z,.2,.214,.009,BLADE,36)
    hoop(b,c,Y,Z,.17,.18,.012,GOLD,32)
    hoop(b,c,X,Y,.19,.19,.012,GOLD,32)
    for s in (-1,1):
        lock(b,[o+Z*1.08,o+X*s*.12+Z*1.14,o+X*s*.27+Z*1.26,o+X*s*.33+Z*1.46,o+X*s*.27+Z*1.66],.036,.026,GOLD,Y,14,root=.9)
    for d,h,col in ((X*-.243,0,WATER),(Z*.258,0,FIRE),(X*.243,0,AIR),(Z*-.258,0,EARTH)):
        ball(b,c+d,(.04,.034,.04),col,12,8)
        hoop(b,c+d,X,Z,.044,.044,.01,GOLD,18)
    for s in (-1,1):loft('Heart',c,[(0,.078,.078),(.02*s,.074,.074),(.135*s,.002,.002)],FIRE,6,smooth=False)
    lock(b,[c+Z*.27,c+Z*.36,c+Z*.44],.034,.026,GOLD,X,8,root=.9)
    # Ribbons below the ring
    for s in (-1,1):
        lock(b,[o+V((0,0,1.03)),o+V((s*.05,.05,.96)),o+V((s*.075,.07,.84)),o+V((s*.06,.05,.72))],.03,.007,SILK,X,12,root=.6,tip=.6)

def book():
    b='WeaponL';o=V((.601,-.193,1.104))
    w,h=.25,.34
    def leaf(u,v,lift,shrink=0):
        # A curved, open half: u from spine to edge, v along the spine
        return V((u*(w-shrink),-(v-.5)*(h-shrink*2),lift+.052*sin(pi*min(1,u*1.12))*(1-.3*u)+.05*u))
    for s in (-1,1):
        def half(lift,shrink=0):return [[o+V((s*p.x,p.y,p.z)) for p in (leaf(i/10,j/6,lift,shrink) for j in range(7))] for i in range(11)]
        grid(b,half(-.018),lambda j,i:GOLD if j==9 or i in (0,5) else CLOTH,flip=s<0)
        grid(b,half(-.006),NIGHT,flip=s>0)
        for k in range(3):grid(b,half(.004+.009*k,.016+.006*k),SUIT,flip=s>0)
        page=half(.024,.028)
        for k in range(5):                                # lines of writing and one sign
            i=2+k
            tube(b,[page[i][1]+Z*.003,page[i][3]+Z*.003,page[i][5]+Z*.003],.0028,GOLD if k else SILK,5,Z)
        ball(b,page[8][3]+Z*.004,(.022,.022,.006),FIRE if s<0 else WATER,10,6)
        for v in (0,-1):ball(b,half(-.012)[10][v],.02,GOLD,8,6)
    tube(b,[o+V((0,-h*.52,-.016)),o+V((0,h*.52,-.016))],.017,GOLD,10,Z)
    lock(b,[o+V((0,-h*.5,.0)),o+V((.01,-h*.62,-.05)),o+V((.0,-h*.66,-.17))],.02,.005,SILK,X,9,tip=.7)

def thessa():
    j=m.joints
    for s,side in ((-1,'R'),(1,'L')):joint('Lid'+side,(s*.101,-.2,2.112),'Helm')
    for k,p in enumerate(((0,-.01+.12,2.56),(.03,.27,2.7),(.12,.4,2.72))):joint('Hat'+str(k),p,'Helm' if k==0 else 'Hat'+str(k-1))
    joint('Heart',(-.601,-.193,2.504),'WeaponR')
    first=len(m.body.pos)
    for k in range(4):joint('Tail'+str(k),(0,.27+.05*k,2.2-.27*k),'Helm' if k==0 else 'Tail'+str(k-1))
    head()
    pivot=j['Helm'][0];grown=1.13
    m.body.pos[first:]=[tuple(pivot+(V(p)-pivot)*grown) for p in m.body.pos[first:]]
    for name in ('LidL','LidR','Tail0','Tail1','Tail2','Tail3','Hat0','Hat1','Hat2'):
        p,parent=j[name];j[name]=(pivot+(p-pivot)*grown,parent)
    torso();skirt();mantle();staff();book()
    for s,side in ((1,'L'),(-1,'R')):leg(s,side);arm(s,side)
