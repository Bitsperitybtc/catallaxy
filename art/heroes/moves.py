"""Nyra in motion. CONTACT holds the key at which a strike lands. The client
stretches the lead to the real wind-up, so the blade always arrives on the tick."""
from math import sin,cos,tau,pi
from bake import origin,ease,Rz,Rx,Ry
from model import V,X,Y,Z
from footwork import curve

# twist, lean, crouch, blade yaw, blade pitch, right hand xyz, left hand xyz, left pitch
stand=(.34,.13,.085,-1.72,-.36,-.63,-.12,.22,.47,-.47,.36,.42)
prowl=(-.3,.62,.25,-2.4,-.18,-.68,.36,.24,.6,.14,.26,-.1)
coil=(-.72,.24,.17,-2.05,.42,-.8,.2,.5,.5,-.5,.42,.3)
slashR=(.42,.42,.15,-.1,.06,-.3,-1.0,.4,.62,.02,.42,.2)
wrapR=(1.02,.36,.17,1.1,-.12,.24,-.78,.24,.66,.2,.36,.1)
coilL=(.78,.22,.15,-1.4,.1,-.5,-.6,.24,.8,.26,.62,.5)
slashL=(-.4,.42,.15,-2.0,.2,-.7,.1,.34,.26,-1.02,.44,.05)
wrapL=(-1.0,.34,.17,-1.7,.2,-.68,.3,.34,-.3,-.76,.28,-.12)
crossed=(0,.34,.2,.62,.3,-.16,-.72,.52,.18,-.72,.5,.3)
burst=(0,.52,.2,-1.52,.02,-.92,-.16,.3,.92,-.16,.3,.02)
high=(-.12,-.2,-.03,-.5,1.25,-.46,-.2,1.12,.46,-.24,1.14,1.2)
stab=(.1,.86,.42,-.12,-.95,-.24,-.72,.04,.24,-.72,.05,-.95)
kneel=(-.2,.62,.46,-2.25,-.12,-.72,.16,.1,.42,-.54,.02,-.2)
throwA=(-.86,.1,.12,-1.7,.7,-.62,.3,.84,.5,-.62,.5,.6)
throwB=(.7,.5,.2,-.2,.16,.02,-1.0,.42,.6,.28,.3,.1)
hug=(.2,.3,.24,.9,.7,.16,-.5,.5,-.12,-.52,.42,.8)
skate=(-.62,.5,.34,-2.7,-.05,-.62,.46,.34,.74,-.16,.34,-.05)

# New shapes. Wide lines, weight on one leg, never two arms doing the same.
loadQ=(-1.05,.02,.24,-2.75,.35,-.86,.42,.62,.62,-.72,.52,.55)
whip=(.62,.62,.27,-.05,.02,.0,-1.12,.5,.72,.46,.5,.35)
after=(1.18,.5,.3,1.25,-.3,.42,-.72,.18,.78,.42,.6,.2)
reach=(.5,-.06,.1,-.1,.5,-.34,-1.02,.86,.5,-.92,.82,.5)
yank=(-.55,-.24,.24,-2.5,.6,-.72,.42,.5,.74,.36,.52,.5)
settle=(-.2,.3,.2,-2.0,.1,-.7,.12,.34,.62,-.1,.3,.1)
raised=(-.35,-.16,.0,-1.1,1.35,-.42,-.1,1.24,.42,-.36,1.2,1.3)
bury=(.24,1.02,.6,-.05,-1.3,-.16,-.78,-.12,.36,-.66,-.1,-1.25)
scoop=(.5,.74,.52,-.5,-.6,-.36,-.72,-.08,.66,-.3,.2,-.2)
summon=(-.42,-.2,.02,-1.3,.9,-.62,-.24,1.0,.5,-.52,1.22,1.3)
grip=(.1,.12,.12,-.3,.7,-.24,-.7,.7,.26,-.72,.68,.7)
snap=(-.15,.05,.2,-1.5,-.05,-1.02,-.1,.56,1.02,-.1,.58,-.05)
lowrun=(-.5,.98,.44,-2.9,-.12,-.74,.62,.44,.78,.5,.46,-.1)
perch=(.35,.56,.4,-2.4,-.2,-.62,.36,.22,.5,-.62,.3,.4)
arrow=(.1,1.05,.1,-2.95,-.05,-.4,.82,.5,.44,.8,.5,-.05)
tuck=(.1,.7,.46,-2.0,.2,-.36,-.3,.32,.38,-.34,.34,.2)
grab=(-.75,.92,.56,-2.5,-.1,-.76,.42,.3,.32,-.92,-.16,.1)
fan=(.15,.3,.26,-1.45,.04,-1.02,-.05,.42,1.02,-.05,.42,.04)
hang=(-.2,-.46,-.02,-1.9,.65,-.84,.22,1.0,.86,.1,1.02,.65)
dive=(.05,1.2,.02,-.1,-.5,-.18,-.86,.62,.2,-.84,.6,-.5)
landed=(.46,.94,.66,-.2,-.9,-.42,-.7,-.02,.86,.34,.72,.25)
rise=(.2,.5,.34,-1.2,-.3,-.68,-.24,.2,.7,.0,.4,.2)

# The thread, the parry, the theft and the poison.
flingA=(-.95,.1,.28,-2.5,-.4,-.82,.5,.16,.56,-.66,.5,.5)
flingB=(.5,.5,.18,-.12,.5,-.14,-1.06,.74,.72,.34,.42,.1)
taut=(-.18,.12,.24,-.3,.62,-.36,-.86,.72,.62,-.06,.36,.1)
line=(.3,1.12,.04,-.1,.24,-.16,-1.0,.72,.6,.7,.4,-.25)
slam=(.0,.94,.52,-.3,-1.05,-.32,-.78,.0,.34,-.78,.0,-1.05)
bar=(-.1,.1,.26,1.0,.66,-.06,-.64,.66,.08,-.68,.7,.66)
snatch=(-.95,.62,.28,-2.5,.05,-.76,.42,.34,.0,-1.12,.54,.25)
purse=(.62,-.1,.2,-1.7,.2,-.7,-.02,.34,.24,-.36,.66,1.0)
wipe=(-.4,.2,.2,.7,.4,-.44,-.62,.62,.5,-.52,.6,.62)
drip=(.42,.22,.16,-.85,.7,-.5,-.72,.66,.74,-.3,.4,-.2)

# The held throw: blade far behind the back, the free hand measures the bend.
# The held shadow: both edges upright, face to face with what is about to step out.
sight=(-1.2,.2,.42,-2.95,.12,-.8,.62,.34,.3,-1.04,.72,.7)
sightLow=(-1.3,.3,.52,-3.05,.05,-.84,.68,.24,.36,-1.08,.6,.6)
sidearm=(.55,.72,.44,.25,-.05,.34,-1.06,.36,.86,.3,.42,.1)
follow=(1.3,.62,.42,1.5,-.25,.62,-.42,.2,.9,.5,.52,.1)
glass=(0,.05,.26,-.08,1.2,-.2,-.72,.72,.2,-.72,.72,1.2)
glassLow=(.0,.16,.36,-.08,1.12,-.24,-.7,.62,.24,-.7,.62,1.12)
part=(0,.34,.24,-1.35,.35,-.96,-.42,.56,.96,-.42,.56,.35)

# Key at which the hit lands, shared with Rigs.Contact. A technique is named
# after its art, further steps of it after what the body does.
CONTACT={'Basic':6,'Reverse':6,'Critical':8,'Pounce':8,'Cut':6,'Arc':6,'Recall':3,'Shade':7,'Mirror':7,'Swap':2,'Hook':6,'Zip':9,'Fetch':12,'Sling':12,
    'Rift':34,'Dance':4,'Dark':8,'Steal':6,'Venom':3}
clips={
    'Basic':curve((0,stand),(3,loadQ),(5,slashR),(6,slashR),(8,after),(13,wrapR),(24,stand)),
    'Reverse':curve((0,stand),(3,coilL),(5,slashL),(6,slashL),(8,wrapL),(13,wrapL),(24,stand)),
    'Critical':curve((0,stand),(4,high),(6,high),(8,stab),(12,stab),(17,burst),(26,stand)),
    'Pounce':curve((0,prowl),(3,prowl),(6,high),(8,stab),(13,stab),(18,burst),(26,stand)),
    'Cut':curve((0,stand),(3,loadQ),(4,loadQ),(6,whip),(8,after),(12,after),(24,stand)),
    'Arc':curve((0,sight),(3,sightLow),(4,sightLow),(6,sidearm),(9,follow),(14,follow),(26,stand)),
    'Recall':curve((0,after),(3,reach),(6,reach),(9,yank),(15,yank),(24,stand)),
    'Shade':curve((0,stand),(3,crossed),(5,crossed),(7,burst),(12,burst),(22,stand)),
    'Mirror':curve((0,glass),(3,glassLow),(5,crossed),(7,part),(13,part),(24,stand)),
    'HoldCut':curve((0,loadQ),(14,sight),(48,sightLow),(84,sight),(120,sightLow)),
    'HoldShade':curve((0,crossed),(14,glass),(48,glassLow),(84,glass),(120,glassLow)),
    'Swap':curve((0,kneel),(2,crossed),(5,burst),(12,stand)),
    'Hook':curve((0,stand),(3,flingA),(4,flingA),(6,flingB),(9,taut),(17,taut),(24,stand)),
    'Zip':curve((0,taut),(2,line),(7,line),(9,perch),(11,perch),(14,stand)),
    'Fetch':curve((0,taut),(3,line),(9,grab),(12,grab),(15,yank),(22,stand)),
    'Sling':curve((0,perch),(2,arrow),(5,tuck),(8,tuck),(11,fan),(12,landed),(16,landed),(22,stand)),
    'Midair':curve((0,loadQ),(2,fan),(9,fan),(12,after),(20,stand)),
    'Rift':curve((0,stand),(3,kneel),(6,kneel),(8,arrow),(12,hang),(26,hang),(29,dive),(33,dive),(34,landed),(41,landed),(46,rise),(52,stand)),
    'Dance':curve((0,loadQ),(4,fan),(12,burst),(22,fan),(30,burst),(34,whip),(38,after),(42,after),(46,stand)),
    'Veil':curve((0,stand),(4,hug),(9,kneel),(14,prowl),(20,stand)),
    'Dark':curve((0,stand),(4,raised),(6,raised),(8,slam),(14,slam),(24,stand)),
    'Parry':curve((0,stand),(3,bar),(20,bar),(26,stand)),
    'Riposte':curve((0,crossed),(3,slashR),(5,after),(10,wrapR),(15,stand)),
    'Steal':curve((0,stand),(3,flingA),(6,snatch),(8,snatch),(12,purse),(17,purse),(24,stand)),
    'Venom':curve((0,stand),(3,wipe),(5,wipe),(9,drip),(13,drip),(20,stand)),
    'Dash':curve((0,prowl),(3,tuck),(9,tuck),(12,lowrun),(14,stand)),
    'Work0':curve((0,stand),(17,high),(33,crossed),(46,kneel),(60,stand)),
    'Work1':curve((0,stand),(21,kneel),(36,burst),(50,high),(60,stand)),
    'Work2':curve((0,stand),(19,prowl),(30,wrapR),(49,wrapL),(60,stand)),
    'Pose':curve((0,stand),(12,kneel),(20,snap),(34,raised),(44,grip),(58,landed),(74,landed),(95,stand))}
dense=('Run','Idle')+tuple(clips)

def ramp(t,a,b):return ease((t-a)/(b-a))
def arch(t,a,b):return sin(pi*max(0,min(1,(t-a)/(b-a))))

def lift(name,t):
    """Height of the hips above their normal path."""
    if name=='Critical':return .5*arch(t,2,9)
    if name=='Pounce':return .62*arch(t,1,9)
    if name=='Rift':return .5*arch(t,6,34)
    if name=='Zip':return .5*arch(t,0,16)
    if name=='Fetch':return .22*arch(t,1,12)
    if name=='Sling':return .55*arch(t,0,12)
    if name=='Midair':return .3*arch(t,-3,14)
    if name=='Cut':return .1*arch(t,2,8)
    if name=='Hook':return .12*arch(t,2,8)
    if name=='Arc':return .2*arch(t,3,10)
    if name=='Mirror':return .16*arch(t,4,13)
    if name=='Dash':return .3*arch(t,1,12)
    if name=='Dance':return .1*abs(sin(pi*t/9))*(t<36)
    if name=='Dark':return .46*arch(t,2,8)
    if name=='Riposte':return .12*arch(t,0,6)
    if name=='Swap':return .22*arch(t,0,7)
    return 0

def feet(name,s,t,n,hop,step,height,toe):
    if name.startswith('Hold'):
        g=ramp(t,0,12)
        return step*(1-g)+g*(.44 if s<0 else -.4),height,toe*(1-g)-g*(.35 if s<0 else 0)
    if name=='Zip':
        # Stretched out behind the thread, then both soles against the wall.
        g=ramp(t,0,2)*(1-ramp(t,6,8));w=ramp(t,6,8)*(1-ramp(t,11,14));r=1-g-w
        return (step*r+g*(.62 if s<0 else .5)+w*(-.5 if s>0 else -.36),height*r+g*(.34 if s<0 else .12)+w*(.86 if s>0 else .46),toe*r-g*1.1-w*1.25)
    if name=='Fetch':
        g=ramp(t,0,3)*(1-ramp(t,12,17))
        return step*(1-g)+g*(.56 if s<0 else -.42),height*(1-g)+g*(.2 if s<0 else .03),toe*(1-g)-g*(.9 if s<0 else -.1)
    if name=='Rift' and 7<t<34 or name=='Sling' and 1<t<11 or name=='Midair':
        # One knee high, the other leg trailing.
        a,b={'Rift':(7,34),'Sling':(1,11),'Midair':(-4,16)}[name]
        g=min(1,arch(t,a,b)*3)
        return step*(1-g)+g*(-.28 if s>0 else .5),height+g*(.42 if s>0 else .2),toe-g*(.3 if s>0 else 1.0)
    if name in ('Rift','Sling') and t<n:
        k=34 if name=='Rift' else 12
        g=ramp(t,k-1,k)*(1-ramp(t,n-9,n-1))
        return step*(1-g)+g*(-.42 if s>0 else .5),height*(1-g),toe*(1-g)-g*(0 if s>0 else .85)
    if name in ('Basic','Cut','Arc','Critical','Hook','Recall','Riposte'):
        step-=(.32 if s<0 else -.16)*arch(t,2,n)
    if name in ('Reverse','Steal'):
        step-=(.42 if s>0 else -.2)*arch(t,2,n)
    if name=='Parry':
        step-=(.26 if s>0 else -.3)*min(1,2*arch(t,0,n))
    if hop>.02:
        step+=.28*hop*(1 if s>0 else -1);height+=.25*hop*(1 if s>0 else .3);toe-=.7*min(1,hop*2)
    return step,height,toe

def trails(name,t,n,j):
    """Extra bend of the scarf while the body turns or flies."""
    if name=='Dance':return .95*min(1,arch(t-j*.6,0,42)*1.6)
    if name=='Rift':return 1.15*arch(t-j*.7,3,40)
    if name in ('Critical','Pounce','Dark'):return 1.05*lift(name,t-j*.8)
    if name in ('Fetch','Zip','Sling'):return 1.0*arch(t-j*.6,0,16)
    if name=='Midair':return .9*arch(t-j*.6,0,16)
    if name.startswith('Hold'):return .12+.07*sin(tau*t/24-j*.8)
    if name in ('Cut','Arc','Mirror','Basic','Reverse','Swap','Recall','Shade','Hook','Steal','Riposte','Venom'):return .42*arch(t-j*.7,2,n*.8)
    return 0

def finish(pose,name,t,n):
    a=tau*t/24 if name.startswith('Hold') else tau*t/n
    idle=name.startswith('Hold') or name in ('Idle','Song','Sit');run=name=='Run'
    hips=pose.bones['Hips'][0]
    # The cat tail lags behind the pelvis. It rises when she commits.
    energy=0 if idle else .8 if run else arch(t,0,n)
    for i in range(5):
        w=a*(1 if run else 1)-i*.62
        side=(.2+.06*i)*sin(w) if idle else (.26*sin(2*a-i*.6) if run else .32*sin(pi*t/n*2-i*.5)*energy)
        up=(.05*cos(w)-.02*i) if idle else -.17*energy*(1+.24*i)+(.06*sin(4*a-i) if run else 0)
        pose.set('Kit'+str(i),hips@Rz(side)@Rx(up))
    head=pose.bones['Helm'][0]
    for s,label in ((-1,'R'),(1,'L')):
        twitch=0
        if idle:
            twitch=.3*sum(max(0,1-abs(t-k)/3.2) for k in ((31,37) if s>0 else (88,)))
        elif run:twitch=.3+.05*sin(2*a+s)
        else:twitch=.42*arch(t,0,n*.7)
        pose.set('Ear'+label,head@Rx(-twitch)@Ry(s*twitch*.35))
    # Whole-body turns come last, so hands, cloth and feet stay in one frame.
    spin=tilt=roll=0
    if name=='Dance':spin=-tau*3*ramp(t,3,37)**.9 if t>3 else 0
    if name=='Swap':spin=tau*ramp(t,0,8)
    if name=='Critical':spin=-tau*ramp(t,2,8)
    if name=='Pounce':tilt=tau*ramp(t,1,8)
    if name=='Rift':
        spin=-tau*ramp(t,7,15);tilt=-.32*arch(t,10,28)+.55*arch(t,26,35)
    if name=='Dash':tilt=tau*ramp(t,1,11)
    if name=='Cut':spin=-.5*arch(t,4,15)
    if name=='Arc':spin=-.8*arch(t,4,17)
    if name=='Recall':spin=.55*arch(t,5,18)
    if name=='Hook':spin=-.35*arch(t,3,13)
    if name=='Zip':roll=.6*arch(t,0,8);tilt=-.3*arch(t,6,14)
    if name=='Sling':tilt=tau*ramp(t,2,11);roll=.4*arch(t,0,8)
    if name=='Fetch':roll=.5*arch(t,1,14)
    if name=='Midair':spin=-tau*ramp(t,0,10)
    if name=='Steal':spin=tau*ramp(t,7,16)
    if name=='Riposte':spin=pi*(1-ramp(t,-1,4))
    if name=='Pose':spin=-tau*ramp(t,12,24)
    if spin or tilt or roll:
        centre=pose.bones['Hips'][1]+Z*.18
        turn=Rz(spin)@Rx(tilt)@Ry(roll)
        for b,(r,p) in list(pose.bones.items()):pose.bones[b]=(turn@r,centre+turn@(p-centre))
