"""Thessa in motion. Every spell has its own gesture: she hurls fire, lifts
water, plants the staff for stone and draws lightning from above. CONTACT is the
key at which the spell leaves her hands; the client stretches the lead to it."""
from math import sin,cos,tau,pi
from bake import origin,ease,Rz,Rx,Ry
from model import V,X,Y,Z
from footwork import curve

# twist, lean, crouch, staff yaw, staff pitch, right hand xyz, left hand xyz, unused
stand=(.2,.03,.06,-1.1,1.2,-.79,-.2,.2,.47,-.5,.36,0)
glide=(-.12,.4,.14,-2.5,.5,-.72,.2,.3,.56,-.34,.42,0)
back=(-.66,.0,.17,-2.05,.95,-.8,.28,.5,.24,-.72,.66,0)
hurl=(.62,.36,.14,.12,.12,-.1,-.94,.56,.72,.14,.5,0)
after=(.84,.24,.13,.9,.3,.12,-.8,.42,.7,.24,.42,0)
backL=(.62,.06,.12,.9,.7,-.1,-.6,.62,.7,.1,.5,0)
flick=(-.2,.26,.1,-.5,.3,-.62,-.74,.5,.4,-.6,.62,0)
scoop=(-.3,.52,.36,-.5,-.25,-.56,-.56,.02,.36,-.6,.1,0)
surge=(.12,-.2,-.05,-.7,1.3,-.6,-.4,1.12,.58,-.44,1.06,0)
high=(-.1,-.16,-.03,-.7,1.42,-.58,-.18,1.14,.5,-.5,.86,0)
plant=(.12,.34,.3,-.1,1.54,-.4,-.68,.24,.62,-.4,.56,0)
hold=(.05,.18,.2,-.1,1.54,-.42,-.66,.3,.74,-.2,.66,0)
call=(-.34,-.18,.02,-1.1,1.1,-.86,-.06,.72,.3,-.5,1.24,0)
strike=(.36,.3,.12,-.3,.5,-.62,-.6,.46,.34,-.92,.52,0)
offer=(.1,.2,.12,-1.2,1.24,-.78,-.1,.3,.22,-.86,.66,0)
open_=(0,-.2,-.04,-1.25,1.2,-.92,-.12,.86,.88,-.24,.9,0)
bow=(.1,.34,.26,-1.1,1.25,-.76,-.24,.2,.44,-.52,.24,0)

heave=(.0,-.26,-.06,-.9,1.42,-.76,-.36,1.16,.76,-.36,1.16,0)
lowL=(.7,.42,.34,.7,-.3,.2,-.66,.1,.5,-.5,.36,0)
sweepR=(-.78,.3,.22,-2.3,-.1,-.98,-.1,.34,.3,-.62,.6,0)
sendA=(.7,.02,.1,-1.5,1.1,-.62,.1,.4,.8,.26,.86,0)
sendB=(-.62,.32,.12,-2.2,.9,-.84,.24,.36,-.02,-1.06,.72,0)
clutch=(.12,.2,.24,-.5,1.2,-.3,-.56,.58,.24,-.56,.62,0)
wide=(-.1,-.12,.04,-1.5,1.05,-.98,-.3,.7,.98,-.3,.74,0)
heart=(.06,.26,.2,-.7,1.34,-.3,-.44,.46,.1,-.42,.62,0)

# Named after the art that is cast, shared with Rigs.Release.
CONTACT={'Basic':6,'Reverse':6,'Ember':8,'Flood':8,'Rock':8,'Concord':18,'Orbs':8,'Gale':6,'Spring':6,'Bulwark':8,'Blaze':8,'Bolt':8,'Vortex':8,'Shell':5}
clips={
    'Basic':curve((0,stand),(3,back),(6,hurl),(9,after),(12,after),(24,stand)),
    'Reverse':curve((0,stand),(3,backL),(6,flick),(10,flick),(24,stand)),
    'Ember':curve((0,stand),(4,back),(6,back),(8,hurl),(11,after),(15,after),(26,stand)),
    'Flood':curve((0,stand),(4,scoop),(6,scoop),(8,surge),(15,surge),(26,stand)),
    'Rock':curve((0,stand),(4,high),(6,high),(8,plant),(14,hold),(18,hold),(28,stand)),
    'Concord':curve((0,stand),(5,bow),(11,open_),(15,high),(18,plant),(24,open_),(34,open_),(48,stand)),
    'Orbs':curve((0,stand),(4,sendA),(6,sendA),(8,sendB),(13,sendB),(22,stand)),
    'Gale':curve((0,scoop),(3,glide),(9,glide),(12,open_),(18,stand)),
    'Spring':curve((0,stand),(3,bow),(6,offer),(13,offer),(22,stand)),
    'Bulwark':curve((0,stand),(4,scoop),(6,scoop),(8,heave),(16,heave),(26,stand)),
    'Blaze':curve((0,stand),(4,lowL),(6,lowL),(8,sweepR),(14,sweepR),(24,stand)),
    'Bolt':curve((0,stand),(4,call),(6,call),(8,strike),(14,strike),(26,stand)),
    'Vortex':curve((0,stand),(4,wide),(6,wide),(8,clutch),(16,clutch),(26,stand)),
    'Shell':curve((0,stand),(3,wide),(5,heart),(12,heart),(20,stand)),
    'Dash':curve((0,glide),(4,glide),(10,glide),(14,stand)),
    'Work0':curve((0,stand),(17,high),(33,open_),(46,open_),(60,stand)),
    'Work1':curve((0,stand),(21,bow),(36,offer),(50,offer),(60,stand)),
    'Work2':curve((0,stand),(19,back),(30,hurl),(49,after),(60,stand)),
    'Pose':curve((0,stand),(14,bow),(26,surge),(40,open_),(72,open_),(95,stand))}
dense=('Run','Idle')+tuple(clips)

def ramp(t,a,b):return ease(max(0,min(1,(t-a)/(b-a))))
def arch(t,a,b):return sin(pi*max(0,min(1,(t-a)/(b-a))))

def lift(name,t):
    """She leaves the ground for wind and for the great chord."""
    if name=='Concord':return .62*arch(t,5,18)+.34*arch(t,19,44)
    if name=='Gale':return .4*arch(t,0,12)
    if name in ('Flood','Bulwark'):return .12*arch(t,6,18)
    if name=='Vortex':return .26*arch(t,2,18)
    if name=='Dash':return .16*arch(t,0,13)
    if name=='Pose':return .34*arch(t,22,88)
    return 0

def feet(name,s,t,n,hop,step,height,toe):
    if name in ('Basic','Ember','Bolt','Orbs'):step-=(.3 if s<0 else -.14)*arch(t,2,n)
    if name in ('Rock','Blaze','Bulwark'):step-=(.2 if s<0 else -.2)*arch(t,3,n)
    if hop>.02:
        k=min(1,hop*3)
        step+=.16*k*(1 if s>0 else .2);height+=.16*k*(1 if s>0 else .1);toe-=.75*k
    return step,height,toe

def trails(name,t,n,j):
    if name in ('Concord','Gale','Dash','Pose','Vortex'):return 1.3*lift(name,t-j*.9)
    if name in ('Ember','Basic','Reverse','Flood','Rock','Bolt','Orbs','Bulwark','Blaze','Shell'):return .34*arch(t-j*.8,2,n*.85)
    return 0

def finish(pose,name,t,n):
    a=tau*t/n
    idle=name in ('Idle','Song','Sit');run=name=='Run'
    head=pose.bones['Helm'][0]
    hop=lift(name,t);busy=0 if idle or run else arch(t,0,n)
    for k in range(3):                                    # the soft hat lags behind
        side=(.05*sin(a-k*.8) if idle else .07*sin(2*a-k*.7) if run else .16*sin(tau*t/n*1.5-k*.8)*busy)
        back=(.03*cos(a-k*.6) if idle else -.16-.05*sin(2*a-k*.7) if run else -.2*busy)-.3*hop
        pose.set('Hat'+str(k),head@Ry(side*(1+.5*k))@Rx(back*(.7+.3*k)))
    chest=pose.bones['Chest'][0]
    for k in range(4):                                    # long hair
        w=a-k*.7
        bend=(.03*sin(w) if idle else .3+.07*sin(2*a-k*.9) if run else .22*busy)+.62*hop+.02*k
        turn=.05*cos(w) if idle else .1*sin(a-k*.6) if run else .14*sin(tau*t/n-k*.6)*busy
        base=head if k==0 else chest
        mixr=base.lerp(head,.4-.1*k) if hasattr(base,'lerp') and k else base
        pose.set('Tail'+str(k),mixr@Rz(turn)@Rx(bend*(.35 if k==0 else 1)))
    # The heart of the staff turns, twice per loop while she rests.
    r,_=pose.bones['WeaponR']
    pose.set('Heart',r@Rz(tau*(2*t/n if idle else 1*t/n if run else 3*t/n)))
    # The book floats above her left palm and turns to face her.
    hand=pose.bones['HandL'][1]
    yaw=.32+(.05*sin(a) if idle else 0)
    bob=.022*sin(a*2) if idle else .03*sin(2*a) if run else .05*busy
    pose.set('WeaponL',Rz(yaw)@Rx(-.55-.1*busy)@Ry(.1*sin(a)),hand+V((.03,-.05,.21+bob)))
    spin=tilt=0
    if name=='Concord':spin=tau*ramp(t,7,18)
    if name=='Gale':spin=-tau*ramp(t,1,12);tilt=.35*arch(t,0,11)
    if name=='Flood':spin=.3*arch(t,3,12)
    if name=='Orbs':spin=-.5*arch(t,5,16)
    if name=='Blaze':spin=tau*ramp(t,7,17)
    if name=='Vortex':spin=tau*ramp(t,1,16)
    if name=='Dash':spin=-tau*ramp(t,0,12)
    if name=='Pose':spin=tau*ramp(t,14,40)
    if spin or tilt:
        centre=pose.bones['Hips'][1]+Z*.1
        turn=Rz(spin)@Rx(tilt)
        for b,(q,p) in list(pose.bones.items()):pose.bones[b]=(turn@q,centre+turn@(p-centre))
