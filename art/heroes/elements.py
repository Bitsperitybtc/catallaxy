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

# Held keys. She stays in these while the spell gathers, so every one of them
# is also the wind-up of its release.
javelin=(-.95,.06,.24,-.12,.3,-.74,.42,.98,.26,-1.0,.74,0)
spear=(.78,.62,.34,.06,-.04,.1,-1.1,.6,.74,.42,.5,0)
spent=(1.12,.44,.27,1.3,-.35,.5,-.72,.2,.78,.44,.62,0)
drawn=(-.24,.5,.4,-.9,-.05,-.72,-.4,.1,.42,-.8,.12,0)
fount=(.16,-.34,-.1,-.7,1.35,-.66,-.36,1.3,.66,-.46,1.28,0)
rooted=(0,.3,.42,0,1.56,-.22,-.72,.5,.24,-.7,.56,0)
crown=(-.1,-.26,.0,-1.5,.9,-1.0,-.14,.96,1.0,-.16,.96,0)
squeeze=(.2,.34,.36,-.4,1.3,-.24,-.5,.56,.2,-.5,.6,0)
shatter=(-.1,-.1,.24,-1.6,.12,-1.08,-.06,.5,1.08,-.06,.5,0)
baton=(-.42,-.1,.05,-.9,1.0,-.78,.06,1.18,.36,-.92,.72,0)
salvo=(.6,.34,.2,.1,.2,-.12,-1.04,.72,.8,.26,.5,0)
ladle=(.1,-.12,.08,-1.3,1.2,-.84,-.1,.3,.1,-.5,1.0,0)
sip=(.02,-.34,.02,-1.35,1.15,-.9,-.02,.34,.08,-.34,1.16,0)
grasp=(.3,.28,.14,-1.4,1.1,-.8,-.02,.34,.3,-1.08,.86,0)
fist=(-.5,.16,.24,-1.5,1.1,-.8,.06,.32,.42,-.2,.44,0)
summit=(-.2,-.3,-.06,-.6,1.5,-.52,-.26,1.34,.56,-.42,1.1,0)
bolted=(.5,.46,.26,-.1,.1,-.36,-.9,.4,.6,-.2,.5,0)
swirl=(.5,.1,.14,.6,.9,-.2,-.72,.9,.9,.1,.8,0)

def mix(a,b,k):return tuple(x+(y-x)*k for x,y in zip(a,b))
def drift(a,b=stand,k=.16):
    """A pose is never frozen, it settles towards the next one."""
    return mix(a,b,k)

# Named after the art that is cast, further forms after what the body does.
# The lead of a spell that can be held ends in its held pose at key 5, see
# Rigs.Paced.
CONTACT={'Basic':6,'Reverse':6,'Ember':8,'Lance':8,'Flood':8,'Jet':8,'Rock':8,'Gird':8,'Sunder':5,'Concord':18,'Orbs':8,'Drink':6,
    'Gale':6,'Spring':6,'Bulwark':8,'Blaze':8,'Bolt':8,'Vortex':8,'Shell':5}
HOLD,FULL=120,48
holds={'HoldEmber':(mix(stand,back,.6),javelin),'HoldFlood':(scoop,drawn),'HoldRock':(high,rooted),'HoldOrbs':(sendA,baton),
    'HoldWall':(scoop,drift(lowL,scoop,.4)),'HoldBlaze':(mix(stand,lowL,.6),lowL)}
clips={
    'Basic':curve((0,stand),(3,back),(5,mix(back,hurl,.7)),(6,hurl),(9,after),(14,drift(after)),(24,stand)),
    'Reverse':curve((0,stand),(3,backL),(5,mix(backL,flick,.7)),(6,flick),(9,mix(flick,back,-.18)),(14,drift(flick,stand,.3)),(24,stand)),
    'Ember':curve((0,stand),(3,mix(back,javelin,.3)),(5,mix(back,javelin,.5)),(8,hurl),(11,mix(after,spent,.5)),(16,drift(after)),(26,stand)),
    'Lance':curve((0,javelin),(5,mix(javelin,back,-.2)),(8,spear),(11,mix(spear,spent,.6)),(15,spent),(22,drift(spent,stand,.25)),(34,stand)),
    'Flood':curve((0,stand),(3,scoop),(5,drift(scoop,drawn,.5)),(8,surge),(12,mix(surge,offer,-.15)),(17,drift(surge,offer,.4)),(26,stand)),
    'Jet':curve((0,drawn),(5,drift(drawn,rooted,.4)),(8,fount),(11,mix(fount,stand,-.1)),(20,drift(fount,open_,.35)),(26,open_),(36,stand)),
    'Rock':curve((0,stand),(3,high),(5,summit),(8,plant),(10,mix(plant,hold,-.3)),(15,hold),(20,drift(hold)),(28,stand)),
    'Gird':curve((0,rooted),(5,squeeze),(8,crown),(12,swirl),(18,crown),(24,drift(crown,stand,.35)),(34,stand)),
    'Sunder':curve((0,crown),(3,squeeze),(5,shatter),(8,mix(shatter,stand,-.12)),(15,drift(shatter)),(26,stand)),
    'Concord':curve((0,stand),(5,bow),(11,open_),(16,summit),(18,plant),(20,mix(plant,rooted,.8)),(27,open_),(36,mix(open_,crown,.4)),(48,stand)),
    'Orbs':curve((0,stand),(3,sendA),(5,mix(sendA,baton,.6)),(8,sendB),(10,salvo),(16,drift(salvo)),(26,stand)),
    'Drink':curve((0,stand),(3,offer),(6,ladle),(9,sip),(16,drift(sip,open_,.3)),(20,open_),(30,stand)),
    'Gale':curve((0,scoop),(3,glide),(9,mix(glide,open_,-.15)),(12,open_),(18,stand)),
    'Spring':curve((0,stand),(3,bow),(6,offer),(9,mix(offer,bow,-.2)),(14,drift(offer)),(22,stand)),
    'Bulwark':curve((0,stand),(3,scoop),(5,drift(lowL,scoop,.4)),(8,heave),(11,mix(heave,scoop,-.12)),(17,drift(heave,open_,.4)),(28,stand)),
    'Blaze':curve((0,stand),(3,mix(stand,lowL,.8)),(5,lowL),(8,sweepR),(11,mix(sweepR,lowL,-.14)),(17,drift(sweepR,back,.4)),(26,stand)),
    'Bolt':curve((0,stand),(3,call),(6,summit),(8,bolted),(11,mix(bolted,strike,.6)),(17,drift(strike)),(26,stand)),
    'Discharge':curve((0,strike),(2,grasp),(5,fist),(8,mix(fist,stand,-.12)),(12,drift(fist,stand,.3)),(18,stand)),
    'Vortex':curve((0,stand),(4,wide),(6,crown),(8,clutch),(11,squeeze),(17,drift(squeeze)),(28,stand)),
    'Shell':curve((0,stand),(3,wide),(5,heart),(8,squeeze),(13,drift(heart)),(20,stand)),
    'Dash':curve((0,glide),(4,mix(glide,scoop,-.2)),(10,glide),(14,stand)),
    'Work0':curve((0,stand),(17,high),(33,open_),(46,open_),(60,stand)),
    'Work1':curve((0,stand),(21,bow),(36,offer),(50,offer),(60,stand)),
    'Work2':curve((0,stand),(19,back),(30,hurl),(49,after),(60,stand)),
    'Pose':curve((0,stand),(14,bow),(26,surge),(40,open_),(72,open_),(95,stand))}
# From the first key to full power, then a loop that breathes.
for name,(start,full) in holds.items():
    n,keys=curve((0,mix(stand,start,.5)),(8,start),(22,mix(start,full,.8)),(FULL,full),(HOLD,full))
    clips[name]=(n,keys)
dense=('Run','Idle')+tuple(clips)

def ramp(t,a,b):return ease(max(0,min(1,(t-a)/(b-a))))
def arch(t,a,b):return sin(pi*max(0,min(1,(t-a)/(b-a))))

def lift(name,t):
    """She leaves the ground for wind and for the great chord."""
    if name=='Concord':return .62*arch(t,5,18)+.34*arch(t,19,44)
    if name=='Gale':return .4*arch(t,0,12)
    if name=='Flood':return .12*arch(t,6,18)
    if name=='Bulwark':return .16*arch(t,5,18)
    if name=='Lance':return .16*arch(t,4,11)
    if name=='Jet':return .5*arch(t,5,24)
    if name=='Gird':return .34*arch(t,5,24)
    if name=='Rock':return .22*arch(t,1,8)
    if name=='Sunder':return .2*arch(t,0,5)
    if name=='Bolt':return .26*arch(t,1,9)
    if name=='Drink':return .1*arch(t,6,20)
    if name=='Vortex':return .26*arch(t,2,18)
    if name=='Dash':return .16*arch(t,0,13)
    if name=='Pose':return .34*arch(t,22,88)
    return 0

def feet(name,s,t,n,hop,step,height,toe):
    if name.startswith('Hold'):
        g=ramp(t,0,14)
        return step*(1-g)+g*(.3 if s<0 else -.3),height,toe
    if name=='Lance':
        # The rear foot drives off, the front foot catches the weight.
        g=min(1,arch(t,-6,34)*1.7)
        return step*(1-g)+g*(.5 if s<0 else -.52),height+.1*arch(t,5,9)*(s>0),toe*(1-g)-g*(.75 if s<0 else 0)
    if name=='Discharge':step-=(.24 if s>0 else -.16)*arch(t,0,n)
    if name=='Sunder':step-=.16*s*arch(t,3,n)
    if name in ('Basic','Ember','Bolt','Orbs'):step-=(.3 if s<0 else -.14)*arch(t,2,n)
    if name in ('Rock','Blaze','Bulwark'):step-=(.2 if s<0 else -.2)*arch(t,3,n)
    if hop>.02:
        k=min(1,hop*3)
        step+=.16*k*(1 if s>0 else .2);height+=.16*k*(1 if s>0 else .1);toe-=.75*k
    return step,height,toe

def trails(name,t,n,j):
    if name.startswith('Hold'):return .1+.06*sin(tau*t/18-j*.8)*ramp(t,8,FULL)
    if name in ('Concord','Gale','Dash','Pose','Vortex','Jet','Gird','Drink'):return 1.3*lift(name,t-j*.9)
    if name in ('Ember','Basic','Reverse','Flood','Rock','Bolt','Orbs','Bulwark','Blaze','Shell','Lance','Sunder','Discharge'):return .42*arch(t-j*.8,2,n*.85)
    return 0

def finish(pose,name,t,n):
    a=tau*t/n
    held=name.startswith('Hold')
    if held:a=tau*t/24                                     # cloth in the draught of the spell
    idle=held or name in ('Idle','Song','Sit');run=name=='Run'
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
    if name=='Lance':spin=-.3*arch(t,6,24)
    if name=='Jet':spin=tau*ramp(t,5,20)
    if name=='Gird':spin=-tau*ramp(t,6,20)
    if name=='Sunder':spin=.35*arch(t,3,18)
    if name=='Discharge':spin=.4*arch(t,2,14)
    if held:                                              # the strain grows and shows
        k=ramp(t,16,FULL);spin=.012*k*sin(t*2.3);tilt=.014*k*sin(t*1.7+.6)
    if name=='Orbs':spin=-.5*arch(t,5,16)
    if name=='Blaze':spin=tau*ramp(t,7,17)
    if name=='Vortex':spin=tau*ramp(t,1,16)
    if name=='Dash':spin=-tau*ramp(t,0,12)
    if name=='Pose':spin=tau*ramp(t,14,40)
    if spin or tilt:
        centre=pose.bones['Hips'][1]+Z*.1
        turn=Rz(spin)@Rx(tilt)
        for b,(q,p) in list(pose.bones.items()):pose.bones[b]=(turn@q,centre+turn@(p-centre))
