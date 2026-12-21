"""The right-hand baton gives the downbeat, the left hand carries the response.
The four bells keep their own inertia. All positions are in the travelling root.
"""
from math import sin,cos,pi,tau,exp
from footwork import curve
from model import V
from bake import Rz,Rx,Ry,ease
from gestures import conduct as ready,quiet,beat,high,swing,stave,wide,kneel

# The hands follow different arcs and the clappers lag the swinging cups.
close=(-.09,.197,.16,-.216,1.56, -.03,-.457,.655, .12,-.576,.62,1.05)
veil=(.671,.08,.173,.155,.435,.291,-.78,.74, .837,.107,.882,1.194)
reach=(-.506,.112,.091,-1.23,.041,-.887,.223,.414, .161,-.777,.78,.85)
right=(-.29,-.13,.027,-.685,1.019,-.581,-.152,1.393, .733,-.411,.376,.46)
left=(.48,-.17,.071,-.713,.473,-.919,.244,.421, .487,-.137,1.387,1.209)
cross=(-.091,.236,.227,.871,1.119,.043,-.773,.534, -.136,-.471,.283,1.041)
strike=(.543,.302,.172,.074,-.328,-.101,-.942,.168,.841,.168,.817,.342)
invite=(-.638,.033,.049,-1.482,.631,-.929,.244,.883,.148,-.907,.475,.131)
flick=(.476,.217,.092,.127,.013,-.179,-1.03,.674, .667,-.014,.394,.174)
bless=(.115,.067,.115,-.047,.451,-.364,-.869,.721,.398,-.851,.763,.667)
plant=(-.202,.511,.346,-.29,-.225,-.575,-.685,.23,.368,-.713,.014,-.198)
launch=(.045,-.221,-.077,-1.377,.983,-.962,.193,.97,.977,.165,.923,1.207)
embrace=(.126,-.094,.035,-1.45,.094,-1.103,.14,.567,1.162,.094,.54,.189)
crown=(-.22,-.159,.062,-.391,1.42,-.364,-.09,1.405,.291,-.144,1.413,1.517)
fall=(.045,.283,.207,-.694,-.286,-.834,-.421,.021,.865,-.438,.02,-.463)
silence=(.52,.306,.242,.067,1.567,-.075,-.59,.898,.216,-.78,.358,1.371)

clips={
    'Basic':curve((0,ready),(4,reach),(8,flick),(9,veil),(14,wide),(25,ready)),
    'Reverse':curve((0,ready),(4,veil),(8,bless),(9,reach),(13,stave),(25,ready)),
    'Q':curve((0,ready),(4,invite),(7,right),(9,bless),(10,flick),(13,veil),(17,wide),(23,ready)),
    'W':curve((0,ready),(4,kneel),(7,close),(10,high),(12,launch),(13,embrace),(17,wide),(25,ready)),
    'E':curve((0,ready),(4,right),(7,veil),(9,strike),(12,plant),(16,stave),(19,ready)),
    'Recall':curve((0,ready),(4,bless),(7,fall),(10,embrace),(12,high),(13,cross),(16,close),(22,ready)),
    # Dawn has two strikes at frames 63 and 124. Never stretch the middle
    # strike of a three-note song into an unintended extra gesture.
    'Dawn':curve((0,ready),(9,quiet),(15,plant),(27,close),(40,right),(49,crown),
                 (55,launch),(60,embrace),(63,fall),(70,wide),(84,invite),(97,left),
                 (107,launch),(115,crown),(120,wide),(124,plant),(128,kneel),(134,close),(142,ready)),
    'R':curve((0,ready),(7,quiet),(15,close),(23,launch),(30,right),(36,strike),
              (43,veil),(52,embrace),(67,left),(74,invite),(78,beat),(86,wide),
              (97,cross),(111,crown),(117,launch),(120,fall),(126,kneel),(142,ready)),
    'Silence':curve((0,ready),(11,veil),(22,right),(31,launch),(36,silence),(46,close),
                  (59,invite),(71,veil),(78,cross),(87,quiet),(105,crown),(115,right),
                  (120,strike),(123,plant),(134,kneel),(142,ready)),
    'Pilgrim':curve((0,ready),(14,reach),(26,left),(33,wide),(36,beat),(49,invite),
                  (66,right),(74,veil),(78,strike),(88,stave),(102,quiet),
                  (113,high),(120,bless),(127,embrace),(142,ready)),
    'Art0':curve((0,bless),(3,wide),(7,quiet),(11,ready)),
    'Art1':curve((0,ready),(3,right),(4,flick),(8,veil),(12,ready)),
    'Art2':curve((0,ready),(3,launch),(7,silence),(11,cross),(17,ready)),
    'Art3':curve((0,ready),(4,stave),(8,invite),(12,left),(19,ready)),
    'Art4':curve((0,ready),(2,kneel),(6,veil),(9,wide),(10,fall),(14,ready)),
    'Art5':curve((0,ready),(2,crown),(4,embrace),(9,fall),(16,ready))
}

beats={'Dawn':(63,124),'Silence':(36,78,120),'Pilgrim':(36,78,120),'R':(36,78,120),
       'Q':(10,),'W':(13,),'E':(9,),'Recall':(13,),'Basic':(9,),'Reverse':(9,),
       'Art0':(1,),'Art1':(4,),'Art2':(7,),'Art3':(8,),'Art4':(10,),'Art5':(4,)}

def pulse(name,t,width=7.6):
    return sum(exp(-((t-tick)/width)**2) for tick in beats.get(name,()))

def suspension(name,t):
    if name=='Dawn':return ease((t-14)/27)*(1-ease((t-111)/13))
    if name in ('R','Silence'):return ease((t-10)/18)*(1-ease((t-109)/11))
    if name=='Art4':return sin(pi*min(1,t/11))**1.25
    return 0.

def rise(name,t):
    if name=='Art4':return .493*suspension(name,t)
    if name=='Dawn':return suspension(name,t)*(.868-.517*pulse(name,t,5.5)+.095*cos((t-48)*pi/30))
    return suspension(name,t)*(.434-.255*pulse(name,t,6)+.072*sin(t*.169))

def feet(name,s,t,n,hop):
    u=t/n
    if name in ('Dawn','R','Silence','Art4'):
        air=suspension(name,t)
        return (.36 if s<0 else -.24)*air,hop+(.261 if s<0 else .094)*air,-(.694 if s<0 else .34)*air
    # A quiet heel grounds the wide swings. The free ankle steps only
    # while raised, before the weight of the downbeat returns.
    z=sin(pi*u)**2
    if name in ('E','Q','Basic','Art1','Art3') and s<0:return -.25*z,.126*z,-.197*z
    if name in ('Reverse','Recall','Art2','Art5') and s>0:return -.248*z,.122*z,-.28*z
    return 0.,0.,0.

def baton(pose,name,n,t,s,side,tip,yaw,pitch):
    # Wrist roll trails the downstroke and leads into the catch.
    roll=s*.29*(sin(tau*t/n)-pulse(name,t-1.6,3))
    pose.set('Weapon'+side,Rz(yaw)@Rx(pi/2-pitch)@Ry(roll),tip)

def chimes(pose,name,t,n,hop):
    u=t/n
    singing=name in ('Dawn','Silence','R','Pilgrim')
    bloom=sin(pi*u)**.91 if singing else 0
    if name=='Song':bloom=.314*(1-cos(2*tau*u))
    # A travelling wave from the top left to the bottom right answers
    # each attack. Bell and tongue swing with opposite angular velocities.
    for s,side in ((1,'L'),(-1,'R')):
        for i in range(2):
            b='Chime'+side+str(i)
            phase=1.28*s+.847*i
            a=tau*u*(2 if name=='Idle' else 1)+phase
            delay=.91*i+s*.44
            strike=pulse(name,t-delay,4.1 if singing else 2.9)
            rebound=pulse(name,t-6-delay,5.3) if name!='Song' else 0.
            wing=s*(.87+.226*i+.077*sin(a))
            x=wing+s*((.779+.193*i)*bloom+(.284+.208*i)*strike+.077*rebound)
            y=.38-i*.21+.153*cos(a+.51)+(.481 if name=='Run' else 0)-.67*strike
            z=1.692-i*.532+.104*cos(a+.27)+hop*.74+.731*bloom-.562*strike+.227*rebound
            if name in ('Q','Basic','Reverse','E','Art1','Art2'):
                y-=.56*strike
                z+=.31*strike
                x-=s*.29*strike
            if name in ('Recall','Art3'):
                project=sin(pi*u)**1.32
                y-=1.12*project
                x*=1+.275*sin(tau*u)
                z+=.465*project
            if name=='W':z+=.73*sin(pi*u)**1.6
            if singing:
                swirl=tau*2*u+i*1.1
                y+=bloom*(.495*sin(swirl)+.29)
                z+=.27*bloom*cos(swirl)
            if name in ('Sit','Fall'):z-=.515*ease(t/27)
            if name=='Song':
                strike=.19*(1+cos(4*tau*u-.845))
                y-=.22*strike
            theta=s*(.146*sin(a)+.234*bloom+.41*strike-.24*rebound)
            phi=.169*cos(a)+.6*strike-.29*rebound
            pose.set(b,Rz(.33*sin(a))@Ry(theta)@Rx(phi),V((x,y,z)))
            swing=.15*sin(a-.53)+.58*(rebound-strike)
            pose.set('Tongue'+side+str(i),Ry(swing*s)@Rx(.4*swing))
