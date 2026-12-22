"""Nyra, the shadow runner. Own atlas, own proportions, facing -Y.

The atlas keeps sixteen square cells. game/night.gdshader reads the cell index
from the coordinate and shades skin, hair, cloth, metal and light differently.
"""
from math import sin,cos,tau,pi,sqrt,asin,exp
import numpy as np
import bpy
import model as m
from model import V,X,Y,Z,loft,joint,grid,relief,tube,layered

# Cell order is shared with the shader. Do not reorder.
SUIT,CLOTH,SILK,HAIR,GOLD,TRIM,SKIN,EYE,LEATHER,BLADE,GLOW,FUR,SCARF,PEARL,NIGHT,GEM=range(16)
N=512

# ---------------------------------------------------------------- texture
def rgb(code):return np.array(list(bytes.fromhex(code)))/255.
def mix(a,b,t):
    t=np.clip(t,0,1)[...,None]
    return a*(1-t)+b*t
def smooth(a,b,x):
    t=np.clip((x-a)/(b-a),0,1)
    return t*t*(3-2*t)
def ramp(t,*stops):
    colors=[rgb(c) for c in stops]
    out=np.zeros(t.shape+(3,));k=len(colors)-1
    out[:]=colors[0]
    for i in range(k):out=mix(out,colors[i+1],smooth(i/k,(i+1)/k,t))
    return out

def noise(rng,x,y,cells):
    lattice=rng.random((cells+1,cells+1));lattice[-1]=lattice[0];lattice[:,-1]=lattice[:,0]
    u=np.clip(x,0,.9999)*cells;v=np.clip(y,0,.9999)*cells
    i,j=u.astype(int),v.astype(int)
    f,g=u-i,v-j
    f=f*f*(3-2*f);g=g*g*(3-2*g)
    return (lattice[j,i]*(1-f)+lattice[j,i+1]*f)*(1-g)+(lattice[j+1,i]*(1-f)+lattice[j+1,i+1]*f)*g

def star(x,y,cx,cy,r):
    dx,dy=np.abs(x-cx),np.abs(y-cy)
    return smooth(1,.55,np.sqrt(dx/r)+np.sqrt(dy/r))
def crescent(x,y,cx,cy,r,turn=.6):
    outer=np.hypot(x-cx,y-cy)
    inner=np.hypot(x-cx-r*.45*cos(turn),y-cy-r*.45*sin(turn))
    return smooth(r,r*.9,outer)*smooth(r*.74,r*.84,inner)

def paint_eye(x,y):
    # v runs up. The rim of the cell is lash and lid, the mesh is an almond.
    a,b=x*2-1,y*2-1
    c=mix(np.broadcast_to(rgb('9aa3b4'),x.shape+(3,)),rgb('ffffff'),smooth(.75,-.1,b))
    ir=np.hypot((a+.03)/.62,(b+.06)/.86)
    glow=ramp(np.clip((-b+.72)/1.5,0,1),'10151f','2c4668','5f8fc4','a9d2f4','f0fbff')
    rays=.05*np.sin(np.arctan2(b+.06,a+.03)*26)
    c=mix(c,glow+rays[...,None]*smooth(.2,.8,ir)[...,None],smooth(1.,.95,ir))
    c=mix(c,rgb('0a0d14'),smooth(.86,.96,ir)*smooth(1.04,.98,ir))
    pupil=np.hypot(a+.03,(b+.02)/3.1)
    c=mix(c,rgb('05070c'),smooth(.16,.125,pupil))
    c=mix(c,rgb('e6f4ff'),.45*smooth(.3,.05,np.hypot((a+.02)/1.5,b+.62)))
    c=mix(c,rgb('ffffff'),smooth(.235,.19,np.hypot(a+.29,(b-.33)*.86)))
    # Lid shadow and lashes
    c=mix(c,rgb('10131c'),.75*smooth(.36,.86,b))
    c=mix(c,rgb('07080c'),smooth(.7,.8,b+.17*a*a))
    return c

def atlas():
    img=bpy.data.images.new('Moonlit silk',width=4*N,height=4*N,alpha=False)
    sheet=np.ones((4*N,4*N,4),dtype='float32')
    y,x=np.mgrid[0:1:complex(N),0:1:complex(N)]
    rng=np.random.default_rng(907)
    cloud=noise(rng,x,y,5)*.6+noise(rng,x,y,13)*.4
    weave=.5+.5*np.sin(x*tau*64)*np.sin(y*tau*64)
    def put(i,c):sheet[i//4*N:(i//4+1)*N,i%4*N:(i%4+1)*N,:3]=np.clip(c,0,1)
    # Dark suit with fine quilting
    q=np.minimum(np.abs(((x+y)*9)%1-.5),np.abs(((x-y)*9)%1-.5))
    c=ramp(.12+.6*y+.24*(cloud-.5),'0d1018','171c28','2a3242')
    put(SUIT,mix(c,rgb('080a10'),.45*smooth(.47,.5,q)))
    # Night brocade: moons and stars woven into the outer cloth
    c=ramp(.1+.72*y+.3*(cloud-.5)+.03*weave,'0e1019','191d2b','2c3448')
    for r in range(4):
        for k in range(4):
            cx,cy=(k+.5+.5*(r%2))/4%1,(r+.5)/4
            motif=star(x,y,cx,cy,.058) if (r+k)%2 else crescent(x,y,cx,cy,.046)
            c=mix(c,rgb('5d6a86'),motif*.38)
    put(CLOTH,c)
    c=ramp(.12+.72*y+.3*(cloud-.5)+.1*np.sin(x*tau*7+3*y),'2a070e','5d1220','8e2433')
    put(SILK,mix(c,rgb('c4606a'),.18*smooth(.9,1,np.sin(x*tau*7+3*y))))
    # Hair runs from root (v=0) to tip. Strands, a ring of light, lilac tips.
    strands=sum(np.sin(x*tau*f+rng.random()*6+1.7*np.sin(y*2.1+f))*w for f,w in ((7,.32),(17,.27),(31,.22),(59,.19)))
    c=ramp(np.clip(.36+.6*y+.17*strands,0,1),'4d525f','878e9c','bcc3cf','dfe4ec','a9b1c0')
    ringlight=np.exp(-((y-.36-.035*np.sin(x*tau*9)-.02*np.sin(x*tau*23))/.05)**2)
    c=mix(c,rgb('f4f8ff'),.6*ringlight)
    c=mix(c,rgb('39404f'),.7*smooth(.72,1.02,y+.05*strands))
    put(HAIR,mix(c,rgb('343a48'),.55*smooth(-.55,-1,strands)))
    # Engraved gold
    c=ramp(.2+.62*y+.2*np.cos(9*x+2)*(1-y)+.12*(cloud-.5),'1c2029','4a5262','8e99aa','e8eef6')
    lines=np.abs(np.sin(x*tau*6+2.2*np.sin(y*tau*2)))
    put(GOLD,mix(c,rgb('12151c'),.55*smooth(.12,.02,lines)))
    # Embroidered border: pale thread with diamonds
    c=ramp(.3+.5*y+.2*(cloud-.5),'2b303c','566072','9aa6b8')
    d=np.abs((x*10)%1-.5)+np.abs(y-.5)*1.25
    c=mix(c,rgb('4e101c'),smooth(.33,.29,d));c=mix(c,rgb('b8c4d6'),smooth(.16,.12,d))
    put(TRIM,c)
    c=ramp(.35+.5*y+.08*(cloud-.5),'c98f7f','ecc4ae','f8dfd0')
    put(SKIN,c)
    put(EYE,paint_eye(x,y))
    c=ramp(.12+.66*y+.35*(cloud-.5),'0f0f14','23232b','44434e')
    stitch=smooth(.035,.02,np.abs(y-.12))*(np.sin(x*tau*18)>-.1)+smooth(.035,.02,np.abs(y-.88))*(np.sin(x*tau*18)>-.1)
    put(LEATHER,mix(c,rgb('7d8593'),.7*stitch))
    # Folded moon steel. u goes from spine to edge, v from guard to tip.
    fold=np.sin((x*3+.55*np.sin(y*9)+.25*np.sin(y*23+x*7))*tau)
    c=ramp(.2+.55*x+.08*fold,'141821','4b5566','b4c1d2','ffffff')
    c=mix(c,rgb('9fc6ff'),.3*smooth(.7,1,y)*smooth(.3,.9,x))
    put(BLADE,mix(c,rgb('ffffff'),smooth(.8,.88,x)))
    put(GLOW,ramp(.5+.5*np.sin(y*tau),'6f93d8','b9d2ff','f4f9ff'))
    tuft=np.abs(np.sin(x*tau*13+4*np.sin(y*5)))
    put(FUR,mix(ramp(.2+.7*y,'2b2f3a','555c6b','8b93a3'),rgb('1b1e26'),.5*smooth(.25,.02,tuft)))
    fold=np.sin(x*tau*5+4*y+2*cloud)
    c=ramp(.32+.45*y+.2*fold,'22060c','5a0f1c','8c1e2e','b4414b')
    put(SCARF,c)
    put(PEARL,ramp(.2+.7*y+.15*np.sin(x*tau*3),'6b7484','c3ccd9','ffffff'))
    tuft=np.sin(x*tau*37+3*np.sin(y*7))
    put(NIGHT,ramp(.1+.65*y+.1*tuft+.2*(cloud-.5),'06070b','10131b','222836'))
    facet=np.abs(((x*3+y*2)%1)-.5)*2
    put(GEM,ramp(.25+.6*y+.25*facet,'3a0510','c0273c','ffb9b4'))
    img.pixels.foreach_set(sheet.ravel());img.pack()
    mat=bpy.data.materials.new('Moonlit silk');mat.use_nodes=True
    nodes=mat.node_tree.nodes;tex=nodes.new('ShaderNodeTexImage');tex.image=img;tex.location=(-460,140)
    bsdf=nodes.get('Principled BSDF');bsdf.inputs['Roughness'].default_value=.6
    mat.node_tree.links.new(tex.outputs['Color'],bsdf.inputs['Base Color'])
    return mat

# ---------------------------------------------------------------- parts
def ball(b,p,size,c,n=14,rings=9):
    if isinstance(size,(int,float)):size=(size,)*3
    x,y,z=size
    loft(b,p,[(z*sin((r/(rings-1)-.5)*pi),max(.0008,x*cos((r/(rings-1)-.5)*pi)),max(.0008,y*cos((r/(rings-1)-.5)*pi)))
        for r in range(rings)],c,n)
def hoop(b,p,u,v,a,h,thick,c,n=36,span=tau,begin=0):
    p=V(p);t=[begin+span*i/n for i in range(n+1)]
    r=[thick*(1 if span>6.2 else .25+.75*sin(pi*i/n)) for i in range(n+1)]
    tube(b,[p+u*a*cos(k)+v*h*sin(k) for k in t],r,c,8,u.cross(v))
def stone(b,p,w,h,c=GEM,rim=GOLD):
    p=V(p)
    for t,col,n in ((1,rim,.3),(.72,c,.75)):
        corners=[p+Z*h*t,p-X*w*t,p-Z*h*t,p+X*w*t]
        relief(b,corners,p-Y*w*n,col);p=p-Y*w*.16
def curve(points,steps):
    """Catmull-Rom through authored points."""
    p=[V(q) for q in points];p=[p[0]*2-p[1]]+p+[p[-1]*2-p[-2]]
    out=[]
    n=len(points)-1
    for i in range(steps+1):
        f=min(n-1e-6,n*i/steps);k=int(f);t=f-k
        a,b,c,d=p[k:k+4]
        out.append(.5*((2*b)+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3))
    return out
def lock(b,points,width,thick,c=HAIR,axis=X,steps=12,root=.45,tip=.02,full=.42,blunt=1.9):
    """A flat, tapered strand with a soft belly."""
    pts=curve(points,steps);r=[]
    for i in range(steps+1):
        t=i/steps
        w=root+(1-root)*sin(pi*.5*min(1,t/full)) if t<full else (1-((t-full)/(1-full))**blunt)*(1-tip)+tip
        r.append((width*w,thick*(.35+.65*w)))
    tube(b,pts,r,c,9,axis)

RINGS=[(-.232,.012,.014,0,-.112),(-.2,.098,.118,0,-.094),(-.15,.166,.166,0,-.07),(-.09,.212,.206,0,-.044),
    (-.02,.236,.226,0,-.024),(.065,.244,.234,0,-.008),(.169,.219,.209,0,0),(.242,.128,.145,0,0),(.28,.019,.016,0,0)]
CENTER=V((0,-.016,2.14))
def cheek(x,z,out=0):
    """A point on the front of the face at offset x and world height z."""
    h=z-CENTER.z
    for p,q in zip(RINGS,RINGS[1:]):
        if h<=q[0]:break
    t=max(0,min(1,(h-p[0])/(q[0]-p[0])))
    a,r,dy=(p[i]+(q[i]-p[i])*t for i in (1,2,4))
    s=max(-.98,min(.98,x/a))
    return V((x,CENTER.y+dy-(r+out)*sqrt(1-s*s),z))

def face(fang=True):
    b='Helm'
    loft(b,CENTER,RINGS,SKIN,32)
    # nose, mouth with one small fang, warm cheeks
    relief(b,[cheek(-.013,2.052),cheek(0,2.078),cheek(.013,2.052)],cheek(0,2.052,.012),SKIN)
    tube(b,[cheek(-.044,2.008,.003),cheek(-.02,1.998,.004),cheek(.004,2.002,.004),cheek(.03,1.999,.004),cheek(.05,2.013,.003)],
        [.0012,.0042,.0036,.0042,.0012],LEATHER,6,Z)
    if fang:relief(b,[cheek(.022,2.0,.004),cheek(.029,1.984,.006),cheek(.036,2.001,.004)],cheek(.029,1.997,.009),FUR)
    for s,side in ((-1,'R'),(1,'L')):
        eye='Lid'+side
        ball(b,(s*.238,-.012,2.105),(.04,.034,.06),SKIN)
        # painted almond, conforming to the cheek
        rows=[]
        for j in range(13):
            v=j/6-1;row=[]
            for i in range(13):
                u=i/6-1
                x=u*sqrt(max(0,1-.42*v*v));z=v*sqrt(max(0,1-.36*u*u))
                row.append(cheek(s*(.1+.06*x),2.122+.05*z+.017*x,.0065))
            rows.append(row)
        # The iris leans inwards on both sides, so the cell is mirrored.
        grid(eye,rows,EYE,flip=s<0)
        lash=[cheek(s*(.1+.064*u),2.122+.017*u+.05*sqrt(max(0,1-.5*u*u))+(.002 if abs(u)<1 else 0),.012) for u in (-1,-.6,-.15,.35,.8,1.08)]
        lash.append(cheek(s*.182,2.158,.012))
        tube(eye,lash,[.003,.0065,.0085,.0095,.0095,.007,.001],NIGHT,7,Z)
        # closed lid, revealed while the painted eye tucks into the head
        tube(b,[cheek(s*.04,2.112,-.001),cheek(s*.075,2.094,-.001),cheek(s*.125,2.092,-.001),cheek(s*.17,2.118,-.001)],
            [.002,.0045,.0045,.002],NIGHT,6,Z)
        tube(b,[cheek(s*.04,2.196,.008),cheek(s*.1,2.222,.009),cheek(s*.17,2.224,.006)],[.006,.0085,.001],NIGHT,7,Z)
    # Half mask: folded cloth from the bridge of the nose to the throat.
    rows=[]
    for j in range(11):
        q=j/10;row=[]
        for i in range(25):
            u=i/12-1
            top=2.074+.03*(1-abs(u))**2-.012*abs(u)
            z=top-(top-1.905)*q
            out=.012+.02*exp(-(u/.22)**2)*sin(pi*min(1,q*1.6+.12))+.004*sin(q*17+3*u)
            row.append(cheek(u*(.232-.075*q),z,out))
        rows.append(row)
    grid(b,rows,lambda j,i:TRIM if j==0 else NIGHT)
    for s in (-1,1):
        tube(b,[cheek(s*.2,2.066,.014),V((s*.252,-.03,2.09)),V((s*.236,.12,2.1))],[.012,.012,.01],LEATHER,7,Z)

def head():
    b='Helm'
    face()
    # Scalp, then every strand on its own.
    loft(b,(0,.026,2.19),[(-.1,.25,.236),(-.02,.284,.282),(.11,.278,.268),(.2,.215,.216),(.262,.09,.1),(.276,.008,.01)],
        HAIR,28,lambda j,t,p:p+Z*((.186*cos(t))*(1-min(j,4)/4)))
    crown=V((.02,.05,2.462))
    def hang(a,length,flare,w,th=.034,start=.12,bend=0,lift=0):
        d=V((sin(a),-cos(a),0));t=V((cos(a),sin(a),0))
        r=.285
        pts=[crown+d*start*.35+Z*.0,crown+d*start+Z*(.005),V((0,.02,2.36+lift))+d*(r*.93)+t*bend*.3,
             V((0,.02,2.22))+d*(r+.022)+t*bend*.7,V((0,.02,2.22-length*.55))+d*(r+.02)+t*bend,
             V((0,.02,2.22-length))+d*(r+flare)+t*bend*1.4]
        lock(b,pts,w,th,axis=t,blunt=1.4)
    for i in range(15):                                  # back, two layers
        a=.52*pi+(i/14)*.96*pi
        k=abs(i-7)/7
        hang(a,.43-.1*k+.045*(i%2),.085+.04*sin(i*2.3),.082,.036,bend=.03*sin(i*1.7))
    for i in range(9):
        a=.62*pi+(i/8)*.76*pi
        hang(a,.29+.05*(i%2),.12,.074,.032,lift=.02,bend=-.03*sin(i*2.1))
    def fringe(a,end,w,bend=0,th=.027,out=.004):
        d=V((sin(a),-cos(a),0));t=V((cos(a),sin(a),0));mid=(2.38+end)/2
        lock(b,[crown+d*.04,crown+d*.14-Z*.004,V((0,.02,2.38))+d*.262+t*bend*.1,V((0,.02,mid))+d*.307+t*bend*.45,
            V((0,.02,end))+d*(.283+out)+t*bend],w,th,axis=t,steps=14,full=.5,blunt=1.25)
    for a,end,w,bend in ((-1.02,2.055,.056,.02),(-.8,2.11,.058,.05),(-.56,2.165,.06,.055),(-.33,2.195,.056,.06),(-.12,2.215,.052,.05),
                         (.1,2.205,.05,-.035),(.3,2.18,.056,-.06),(.55,2.15,.058,-.06),(.8,2.1,.056,-.045),(1.03,2.05,.054,-.02)):
        fringe(a,end,w,bend)
    fringe(-.03,2.11,.019,-.025,.013,.012)                  # one strand between the eyes
    for k in range(7):                                     # whorl on the crown
        a=.9+k*tau/7
        lock(b,[(.0,.05,2.455),(.05*sin(a),.05-.05*cos(a),2.482),(.13*sin(a+.35),.05-.13*cos(a+.35),2.466),(.2*sin(a+.6),.045-.2*cos(a+.6),2.41)],
            .05,.024,axis=V((cos(a+.4),sin(a+.4),0)),steps=8,blunt=1.4)
    for s in (-1,1):                                      # long face-framing locks
        lock(b,[crown+V((s*.09,-.09,-.01)),(s*.226,-.14,2.35),(s*.262,-.168,2.2),(s*.258,-.196,2.03),
            (s*.232,-.226,1.88),(s*.262,-.236,1.735)],.058,.036,axis=(Y*.8+X*s*.6).normalized(),steps=16)
        lock(b,[crown+V((s*.11,-.02,-.01)),(s*.262,-.05,2.34),(s*.292,-.07,2.17),(s*.29,-.08,2.02),(s*.322,-.07,1.9)],
             .062,.034,axis=Y,steps=14)
        hoop(b,(s*.234,-.222,1.915),X,Y,.042,.034,.009,GOLD,18)
    # ears: night fur outside, silk inside, one gold ring, a tuft
    for s,side in ((-1,'R'),(1,'L')):
        e='Ear'+side
        root=V((s*.172,.012,2.395));tip=V((s*.286,-.004,2.635))
        axis=(tip-root).normalized();wide=axis.cross(Y).normalized()*(-s)
        rows=[]
        for j in range(11):
            t=j/10
            c=root.lerp(tip,t)+wide*(.03*sin(pi*t));w=.1*(1-t**1.55)+.002;d=.062*(1-t**1.3)+.002
            rows.append([c+wide*w*cos(a)+Y*(d*sin(a)+(.055*(1-t) if sin(a)<-.3 and abs(cos(a))<.8 else 0)) for a in [tau*i/18 for i in range(18)]])
        grid(e,rows,NIGHT,True)
        inner=[]
        for j in range(8):
            t=.06+.8*j/7
            c=root.lerp(tip,t)+wide*(.03*sin(pi*t));w=.064*(1-t**1.3)
            inner.append([c+wide*w*u-Y*(.034*(1-t)+.012*(1-u*u)) for u in (-1,-.5,0,.5,1)])
        grid(e,inner,LEATHER,flip=s>0)
        for k in range(2):
            lock(e,[root+wide*(-.05+.034*k)-Y*.045,root+wide*(-.05+.04*k)-Y*.075+axis*.1,root+wide*(-.055+.045*k)-Y*.07+axis*(.17+.02*(k%2))],.02,.011,FUR,X,7)
        if s>0:
            for k in (0,):hoop(e,root.lerp(tip,.34+.14*k)+wide*(.118-.03*k),X,Z,.026,.03,.008,GOLD,16)
    # crescent pin and falling chain
    pin=V((-.2,-.222,2.33))
    for t,c,o in ((.082,GOLD,0),(.06,PEARL,.012)):
        hoop(b,pin-Y*o,X,Z,t,t,.02 if c==GOLD else .012,c,26,1.52*pi,.28*pi)
    stone(b,pin+V((.012,-.02,.01)),.026,.042)
    for k in range(4):ball(b,pin+V((-.02-.006*k,-.004,-.1-.036*k)),.0105 if k<3 else .018,GOLD if k<3 else GEM,9,6)
    # two long tails with silk ribbons
    for s in (-1,1):
        ball('Tail0',(s*.1,.262,2.17),(.05,.045,.05),GOLD,12,7)
        def at(a):return V((s*(.1+.145*sin(a*.62)),.262+.158*a+.02*sin(a*2),2.17-.152*a-.012*a*a))
        def chain(j,i):
            f=max(0,min(3,j/5-.35))
            return {'Tail'+str(q):max(0,1-abs(f-q)) for q in range(4)}
        for k in range(4):
            pts=[at(4*f/20)+V((s*.024*(k%2*2-1),.02*(k//2),0))*(1+.35*sin(9*f/20+k*1.6)) for f in range(21)]
            r=[(.046*(.7+.3*sin(pi*min(1,f/7)*.5))*(1-(f/20)**2.6)+.001,.033*(1-(f/20)**2.6)+.001) for f in range(21)]
            tube(chain,pts,r,HAIR,9,X)
        for k in ():
            lock('Tail0',[(s*.1,.27,2.17),(s*.1+k*.07,.31,2.16),(s*.1+k*.1,.35,2.05),(s*.1+k*.085,.39,1.93)],.03,.007,SILK,X,10)
        hoop('Tail2',at(2.3),X,(Y+Z).normalized(),.05,.046,.012,GOLD,16)

def torso():
    n=30
    loft('Hips',(0,0,0),[(.872,.07,.08),(.915,.172,.142),(.99,.238,.178),(1.075,.236,.166),(1.17,.198,.142),(1.24,.182,.134)],SUIT,n)
    loft('Spine',(0,0,0),[(1.15,.194,.14),(1.27,.172,.128),(1.36,.178,.136),(1.47,.21,.158),(1.6,.236,.178)],SUIT,n)
    def bust(j,t,p):
        f=max(0,cos(t))**1.6*max(0,1-abs(p.z-1.622)/.12)
        return p-Y*.042*f*(1-.34*max(0,1-abs(sin(t))/.2))
    loft('Chest',(0,0,0),[(1.45,.2,.152),(1.53,.226,.174),(1.59,.242,.184),(1.65,.25,.182),(1.72,.262,.168),(1.79,.25,.146),(1.85,.14,.112)],SUIT,n,bust)
    loft('Neck',(0,0,1.9),[(-.1,.094,.084),(-.02,.08,.076),(.08,.086,.086)],SKIN,20)
    # laced silk corset
    loft('Spine',(0,0,0),[(1.2,.2,.148),(1.215,.201,.15),(1.33,.186,.142),(1.45,.214,.166),(1.462,.212,.164)],
        layered(TRIM,LEATHER,LEATHER,TRIM),n,lambda j,t,p:p+Z*(.05*cos(t)*(1 if j>2 else -1)))
    for k in range(4):
        z=1.225+k*.056
        for s in (-1,1):
            tube('Spine',[(s*.045,-.155-.006*k,z),(0,-.168-.006*k,z+.028),(-s*.045,-.157-.006*k,z+.056)],.0065,GOLD,6,Z)
    # open jacket of moon brocade
    rows=[]
    for j in range(15):
        t=j/14;z=1.4+.44*t;row=[]
        a0=.62-.3*sin(pi*t)*.6
        for i in range(37):
            a=a0+(tau-2*a0)*i/36
            r=1.0+.012*sin(a*9)*(1-t)
            w=(.246+.062*sin(pi*min(1,t*1.1))**.8-.06*max(0,t-.8)/.2)*r;d=(.196+.03*sin(pi*t))*r
            row.append(V((w*sin(a),-d*cos(a),z-.05*(1-t)*abs(cos(a))**3)))
        rows.append(row)
    grid('Chest',rows,lambda j,i:TRIM if j==0 or i in (0,35) else CLOTH)
    grid('Chest',[[p+(V((0,0,p.z))-p).normalized()*.012 for p in r] for r in rows],SILK,flip=True)
    for s in (-1,1):                                      # piping and studs
        for k in range(4):
            ball('Chest',(s*(.146+.012*k),-.193+.008*k,1.48+.085*k),.0125,GOLD,9,6)
    stone('Chest',(0,-.236,1.742),.046,.066)
    for s in (-1,1):
        tube('Chest',[(0,-.232,1.76),(s*.09,-.206,1.8),(s*.17,-.13,1.84)],[.009,.007,.006],GOLD,7,Z)
    # belts
    for k,(col,tilt) in enumerate(((LEATHER,.05),(LEATHER,-.045))):
        loft('Hips',(0,0,1.112-k*.03),[(-.032,.246,.184),(-.028,.252,.19),(.028,.246,.186),(.032,.24,.18)],
            layered(GOLD,col,GOLD),n,lambda j,t,p:p+Z*tilt*sin(t))
    stone('Hips',(0,-.206,1.1),.056,.07)
    hoop('Hips',(0,-.2,1.1),X,Z,.085,.085,.014,GOLD,26,1.5*pi,.75*pi)
    for s,k in ((1,0),(1,1),(1,2)):                       # throwing needles
        x=.185+.034*k;b='Hips'
        tube(b,[(x,-.15+.02*k,1.13),(x+.01,-.156+.02*k,.98),(x+.014,-.152+.02*k,.88)],[.012,.01,.001],BLADE,6)
        hoop(b,(x,-.15+.02*k,1.152),X,Z,.014,.018,.005,GOLD,12)

def skirt():
    # Pleated front, long split tails behind. Weights follow the nearer leg.
    for s,side in ((-1,'R'),(1,'L')):
        leg='Thigh'+side
        def swing(t,v):
            f=min(.9,v*1.5)*max(.05,min(1,(2.7-t)*.7+.1))
            return {'Hips':1-f,leg:f}
        def tail(t,v):
            r=.24+v*.21+.02*sin(t*10)*v
            end=.98-.52*min(1,(t-1.05)/1.1)**.7-.07*(t>2.75)
            return V((s*r*sin(t),-r*.86*cos(t)+.05*v*v,1.15-v*(1.15-end)))
        B=[1.05+1.97*i/26 for i in range(27)]
        grid(lambda j,i:swing(B[i],j/18),[[tail(a,j/18) for a in B] for j in range(19)],
            lambda j,i:TRIM if j==17 or i in (0,25) else CLOTH,flip=s>0)
        grid(lambda j,i:swing(B[i],j/18),[[tail(a,j/18)+V((-s*.012*sin(a),.012*cos(a),0)) for a in B] for j in range(19)],SILK,flip=s<0)

def leg(s,side):
    thigh,shin,foot='Thigh'+side,'Shin'+side,'Foot'+side
    n=20
    loft(thigh,(s*.163,-.004,0),[(.86,.121,.134),(.95,.136,.15),(1.03,.132,.14),(1.08,.116,.124)],layered(SUIT,SUIT,SUIT),n)
    loft(thigh,(s*.17,-.012,0),[(.556,.079,.088),(.62,.093,.102),(.74,.112,.124),(.845,.127,.14)],SUIT,n)
    loft(thigh,(s*.167,-.01,0),[(.832,.129,.142),(.842,.137,.15),(.876,.138,.151),(.886,.13,.143)],layered(GOLD,TRIM,GOLD),n)
    if s<0:
        loft(thigh,(s*.165,-.006,0),[(.93,.138,.152),(.936,.143,.157),(.962,.143,.157),(.968,.139,.153)],layered(GOLD,LEATHER,GOLD),n)
        stone(thigh,(s*.17,-.165,.949),.026,.034)
    loft(shin,(s*.2,.004,0),[(.108,.064,.076),(.2,.066,.08),(.34,.086,.1),(.46,.093,.103),(.545,.085,.092),(.62,.08,.088)],
        layered(LEATHER,NIGHT,NIGHT,NIGHT,LEATHER),n)
    # crescent greave with a moon at the knee
    rows=[]
    for j in range(13):
        t=j/12;z=.17+.44*t;row=[]
        half=.5+1.05*sin(pi*min(1,t*.94+.03))**.8*(1-.25*t)
        for i in range(11):
            a=half*(i/5-1)
            r=.092+.022*sin(pi*t)+.012*t
            row.append(V((s*.2+r*sin(a),.004-(r+.018)*cos(a),z+.05*cos(a)*t)))
        rows.append(row)
    grid(shin,rows,lambda j,i:GOLD if j in (0,11) or i in (0,9) else CLOTH)
    tube(shin,[(s*.2,-.128,.2),(s*.2,-.142,.36),(s*.2,-.142,.52)],[.004,.008,.004],GLOW,6)
    knee=V((s*.196,-.132,.622))
    ball(shin,knee+Y*.02,(.07,.045,.075),GOLD,14,8)
    hoop(shin,knee-Y*.028,X,Z,.052,.052,.012,PEARL,20,1.5*pi,-.25*pi)
    for j in range(2):                                    # cuffs
        loft(shin,(s*.2,.004,.17+j*.03),[(-.02,.083,.094),(-.012,.09,.101),(.014,.09,.101),(.02,.083,.094)],GOLD if j==0 else LEATHER,n)
    loft(foot,(s*.209,-.05,0),[(.004,.07,.165),(.018,.082,.184),(.034,.082,.182),(.075,.075,.15,0,.02),(.12,.066,.104,0,.05),(.165,.066,.08,0,.058)],
        layered(GOLD,GOLD,LEATHER,NIGHT,NIGHT),n,lambda j,t,p:p-Y*.03*max(0,cos(t))**6*(j<4))

def arm(s,side):
    upper,lower,hand,shoulder='Arm'+side,'Bracer'+side,'Hand'+side,'Shoulder'+side
    tube(upper,curve([(s*.262,0,1.752),(s*.33,0,1.722),(s*.4,.004,1.61),(s*.462,.006,1.5),(s*.512,0,1.415)],12),
        [.072,.084,.086,.082,.077,.073,.07,.069,.068,.067,.067,.066,.062],lambda j,i:CLOTH if j<4 else SUIT,18)
    p,q=V((s*.398,.004,1.62)),V((s*.48,.004,1.468));d=(q-p).normalized()
    for k,(t,c) in enumerate(((.05,GOLD),(.62,LEATHER),(.78,GOLD))):
        o=p.lerp(q,t);tube(upper,[o-d*.018,o-d*.014,o+d*.014,o+d*.018],[.074,.081,.08,.073],c,16)
    # flared sleeve with silk lining over a fitted glove
    line=curve([(s*.5,0,1.44),(s*.541,-.05,1.36),(s*.578,-.12,1.24),(s*.594,-.168,1.15)],14)
    tube(lower,line,[.066,.068,.067,.065,.063,.061,.06,.058,.057,.056,.055,.054,.053,.053,.054],SUIT,16)
    for k in range(4):
        q=line[3+2*k];e=(line[4+2*k]-line[2+2*k]).normalized()
        tube(lower,[q-e*.03,q-e*.024,q+e*.02,q+e*.026],[.066,.082-.003*k,.074-.003*k,.062],layered(GOLD,CLOTH,GOLD),16)
    fin=[line[5]+V((s*.07,.03,.02)),line[8]+V((s*.105,.05,.03)),line[10]+V((s*.075,.03,.07))]
    lock(lower,fin,.03,.008,BLADE,Y,8)
    for k in range(3):
        o=line[4+3*k];hoop(lower,o,X,Y,.063-.003*k,.063-.003*k,.007,GOLD,18)
    c=V((s*.602,-.193,1.096))
    loft(hand,c,[(-.07,.036,.05),(-.05,.056,.066),(.0,.066,.066),(.045,.058,.056),(.075,.05,.05)],NIGHT,16)
    stone(hand,c+V((s*.004,-.062,.03)),.022,.03)
    for i in range(4):
        x=s*(.566+i*.026)
        tube(hand,[(x,-.225,1.118),(x,-.262,1.094),(x,-.266,1.054),(x,-.226,1.03),(x,-.19,1.044)],[.014,.0165,.0155,.0145,.012],
            lambda j,k:NIGHT,8)
    tube(hand,[(s*.552,-.2,1.118),(s*.538,-.24,1.1),(s*.562,-.266,1.076)],[.021,.02,.012],NIGHT,8)
    # moon guards. The left one is the large, asymmetric one.
    size=1.18 if s>0 else .84
    for j in range(3 if s>0 else 2):
        o=V((s*(.318+.05*j),0,1.772-.062*j));r=.118*size*(1-.07*j)
        loft(shoulder,o,[(-.055*size,r*1.08,r*1.1),(-.044*size,r*1.12,r*1.14),(.01,r*1.03,r*1.05),(.05*size,r*.72,r*.76),(.078*size,r*.2,r*.24)],
            layered(GOLD,CLOTH if j else PEARL,CLOTH if j else PEARL,GOLD),22,lambda k,t,p:p+Z*(-.05*abs(sin(t))**4-.012*cos(2*t)))
    if s>0:
        o=V((.35,-.03,1.86))
        hoop(shoulder,o,(X*.8-Z*.6).normalized(),(Z*.8+X*.6).normalized(),.12,.12,.024,GOLD,26,1.35*pi,-.18*pi)
        stone(shoulder,(.386,-.15,1.79),.036,.05)
    for i in range(9):                                    # fur along the guard
        a=-1.2+i*.3
        o=V((s*(.262+.02*cos(a)),.02+.105*sin(a),1.828-.02*abs(sin(a))))
        lock(shoulder,[o,o+V((s*.06,.03*sin(a),.05)),o+V((s*.118,.07*sin(a),.022))],.03,.02,FUR,Y,7)

def scarf():
    for i,(z,w,h,th) in enumerate(((1.838,.176,.152,.054),(1.885,.158,.142,.05),(1.928,.144,.134,.04))):
        def fold(j,t,p,i=i):return p+Z*(.02*sin(t*2+i*2.1)-.036*max(0,cos(t)))
        loft('Neck',(0,-.004,z),[(th*sin(q),w+th*cos(q),h+th*cos(q)) for q in [pi*k/6-pi/2 for k in range(7)]]+
            [(th*.9*sin(q),w+th*.2*cos(q),h+th*.2*cos(q)) for q in (1.2,.4)],SCARF,34,fold)
    ball('Neck',(-.05,-.196,1.846),(.05,.036,.045),SCARF,14,8)
    lock('Neck',[(-.05,-.2,1.846),(-.09,-.236,1.77),(-.075,-.262,1.67),(-.1,-.27,1.6)],.046,.013,SCARF,X,10,tip=.7)
    lock('Neck',[(-.05,-.2,1.846),(-.02,-.24,1.79),(-.03,-.266,1.71)],.038,.012,SCARF,X,9,tip=.6)
    # Two tails trail on the silk bones. They are the silhouette when she runs.
    for s,side in ((-1,'R'),(1,'L')):
        long=1 if s>0 else .82
        def silk(u,v):
            w=(.052+.075*v+.02*sin(pi*v))
            return V((s*(.1+.42*v+.07*sin(pi*v*1.1))+u*w,.15+.74*v+.04*sin(v*8)+.03*u*sin(v*7+s),
                1.88-1.12*v*long+.055*sin(v*6+u)*v+.05*u*s))
        def weight(j,k):
            f=max(0,min(4,j/5.4-.4))
            return {'Silk'+side+str(i):max(0,1-abs(f-i)) for i in range(5)}
        def dress(j,i):return SILK if j>20 else SCARF
        rows=[[silk(i/5-1,j/26) for i in range(11)] for j in range(27)]
        rows[-1]=[p-Z*(.05*(1-abs(abs(i/5-1)-.5)*2)) for i,p in enumerate(rows[-1])]
        grid(weight,rows,dress,flip=s<0)
        grid(weight,[[p+V((0,.011,-.004)) for p in r] for r in rows],dress,flip=s>0)
        for i in (0,2,5,7,10):
            o=rows[-1][i]
            lock('Silk'+side+'4',[o+Z*.03,o-Z*.05,o-Z*(.12+.05*(i%3))],.034,.006,SCARF,X,6)

def blade(s):
    """Black backed moon steel, 1.3 m from the grip to the tip."""
    b='Weapon'+('L' if s>0 else 'R')
    o=V((.601*s,-.193,1.104))
    def spine(t):return V((s*(.15*sin(pi*t*.86)-.36*t**2.8),0,.2+t*1.1))
    R=30
    def edge(t):
        d=(spine(min(1,t+.01))-spine(max(0,t-.01))).normalized()
        return V((d.z,0,-d.x))*s
    def width(t):return .098*(1-t**3.4)*(1+.32*sin(pi*t)**2)*(1 if t>.04 else .8+t*5)
    prof=[(-.52,0),(-.45,.34),(-.05,.42),(.12,.2),(.24,.36),(.62,.2),(1,0)]
    for face in (1,-1):
        rows=[]
        for j in range(R+1):
            t=j/R;w=width(t);c=spine(t);e=edge(t)
            rows.append([o+c+e*w*x+Y*face*w*y*.42 for x,y in prof])
        def paint(j,i):return GLOW if i==3 and 1<j<R-6 else BLADE
        grid(b,rows,paint,flip=(s*face)>0,smooth=True)
    # back hook and pierced moon near the guard
    c=o+spine(.2)-edge(.2)*.06
    lock(b,[c,c-edge(.2)*.075+Z*.05,c-edge(.25)*.075+Z*.15],.026,.012,BLADE,Y,8,root=.8)
    g=o+Z*.2
    hoop(b,g+Z*.03,X*s,Z,.13,.1,.022,GOLD,28,1.16*pi,.92*pi)
    for y in (-1,1):
        ball(b,g+Y*y*.028+Z*.015,(.034,.014,.034),GEM,12,7)
        hoop(b,g+Y*y*.032+Z*.015,X,Z,.038,.038,.007,GOLD,18)
    tube(b,[o+Z*z for z in (-.2,-.17,.0,.15,.2)],[.026,.03,.026,.028,.04],layered(GOLD,LEATHER,LEATHER,GOLD),14)
    for k in range(6):hoop(b,o+Z*(-.14+.045*k),X,(Y+Z*.35).normalized(),.031,.031,.0058,SILK,14)
    hoop(b,o-Z*.25,X,Z,.046,.052,.012,GOLD,20)
    ball(b,o-Z*.25,.018,GEM,9,6)
    for k in range(5):                                    # tassel
        a=tau*k/5
        q=o-Z*.302+V((.008*cos(a),.008*sin(a),0))
        lock(b,[q,q+V((.012*cos(a),.012*sin(a),-.07)),q+V((.01*cos(a),.01*sin(a),-.16))],.011,.009,SCARF,X,7)

def nyra():
    j=m.joints
    # grown proportions: small head, long line of leg
    for s,side in ((-1,'R'),(1,'L')):
        joint('Ear'+side,(s*.172,.012,2.395),'Helm')
        joint('Lid'+side,(s*.101,-.2,2.112),'Helm')
    parent='Hips'
    for i,p in enumerate(((0,.15,1.1),(0,.41,.97),(.06,.585,.975),(.14,.715,1.09),(.205,.78,1.27))):
        joint('Kit'+str(i),p,parent);parent='Kit'+str(i)
    first=len(m.body.pos)
    head()
    pivot=j['Helm'][0]
    grown=.93
    m.body.pos[first:]=[tuple(pivot+(V(p)-pivot)*grown) for p in m.body.pos[first:]]
    for name in ('EarL','EarR','LidL','LidR','Tail0','Tail1','Tail2','Tail3'):
        p,parent=j[name]
        if name.startswith('Tail'):
            k=int(name[-1]);p=V((0,.262+.158*k,2.17-.152*k-.012*k*k))
        j[name]=(pivot+(p-pivot)*grown,parent)
    torso();skirt();scarf()
    for s,side in ((1,'L'),(-1,'R')):
        leg(s,side);arm(s,side);blade(s)
