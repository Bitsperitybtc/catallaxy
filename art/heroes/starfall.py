"""Meridian, Iven's double armillary. Release keys are simulation ticks.
The right shoulder drives the full staff. His unarmed hand conducts echoes and
breaks the shield so their short windows are legible even when strafing.
"""
from math import sin,cos,pi,tau
from footwork import curve
from bake import Rz,Rx,Ry,ease
from model import V

# Chest twist, lean and depth, staff yaw and elevation, wrists and open palm.
rest=(.2,.03,.067,-.18,1.37,-.636,-.29,.21, .46,-.454,.42, .34)
scoop=(-.545,.31,.265,-1.912,.154,-.928,.115,.277, .11,-.698,.419,.27)
hold=(-.707,.072,.149,-1.278,.841,-.985,.163,.669, .107,-.628,.65,.36)
cast=(.413,.338,.15,.13,.033,-.18,-.962,.574, .846,.098,.411,-.88)
extend=(.826,.257,.142,.7,-.018,.228,-.875,.423, .678,.414,.115,-.97)
pull=(.137,-.151,.103,.208,.74,-.441,-.381,.678, .32,-.559,.377,.689)
open_arms=(.054,-.193,.016,-1.976,.274,-1,.012,.82, 1,.017,.842,1.22)
apex=(-.493,-.227,.061,-.814,1.176,-.79,.157,1.328, .379,-.573,1.19,.7)
tall=(.372,-.22,.029,1.149,1.372,-.403,-.404,1.385, .848,.068,1.076,1.43)
stroke=(.927,.103,.118,1.682,.146,.213,-.798,.757, .752,.507,.322,-.87)
reach=(-.721,.341,.174,-2.433,.635,-.851,.32,.418, .057,-1.049,.596,-.1)
catch=(-.478,.048,.077,-1.643,.878,-.904,.29,.666, .181,-.692,.849,1.15)
press=(.166,.405,.222,.148,1.57,-.39,-.751,.266, .497,-.704,.26,-.719)
slam=(.388,.535,.344,-.015,1.57,-.188,-.89,.383, .729,-.55,.208,-.866)
fold=(-.172,.282,.187,-.176,1.202,-.339,-.505,.536, .115,-.601,.574,1.52)
guard=(.54,.21,.091,.613,1.04,-.134,-.837,.54, .71,-.371,.889,1.15)
reverse=(-.739,.315,.153,-1.78,-.083,-.939,.113,.543, .143,-.85,.342,-.549)
drive=(.213,.254,.215,-.089,.066,-.417,-.91,.635,.53,-.668,.128,.39)
gaze=(-.16,-.107,.018,.194,1.639,-.431,-.163,1.237,.283,-.57,.839,.91)
cross=(.618,.236,.163,.977,.06,.073,-.658,.521,.257,-.386,.727,.198)

clips={
    'Basic':curve((0,rest),(5,catch),(9,reach),(12,reach),(17,hold),(25,rest)),
    'Reverse':curve((0,rest),(3,stroke),(7,pull),(9,drive),(13,scoop),(19,hold),(25,rest)),
    'Q':curve((0,rest),(3,scoop),(5,hold),(7,drive),(8,cast),(10,extend),(15,pull),(22,rest)),
    'Echo':curve((0,rest),(2,fold),(5,reach),(6,reach),(9,catch),(12,hold),(16,rest)),
    'W':curve((0,rest),(4,fold),(8,gaze),(9,gaze),(12,press),(14,press),(18,fold),(22,rest)),
    'E':curve((0,rest),(5,scoop),(9,hold),(12,apex),(14,drive),(15,cast),(18,stroke),(21,cross),(24,rest)),
    'Rewind':curve((0,rest),(4,stroke),(6,cross),(8,drive),(10,reverse),(12,reverse),(15,hold),(20,rest)),
    # Crouch, sweep the sky, suspend above the stones, drive the heel down.
    'R':curve((0,rest),(6,fold),(11,scoop),(16,reverse),(21,hold),(28,apex),
              (33,gaze),(39,tall),(42,tall),(45,guard),(48,slam),(51,slam),(55,press),(60,fold),(64,rest)),
    'Tide':curve((0,rest),(7,catch),(13,reach),(21,gaze),(28,stroke),(34,pull),(39,hold),
                 (43,scoop),(46,reverse),(48,drive),(52,stroke),(57,cross),(64,rest)),
    'Shelter':curve((0,rest),(7,guard),(16,press),(23,fold),(32,apex),(39,tall),(44,gaze),
                    (48,open_arms),(51,open_arms),(56,hold),(64,rest)),
    'Collapse':curve((0,rest),(4,open_arms),(10,apex),(15,catch),(19,fold),(22,reach),(24,reach),(29,hold),(34,rest)),
    'Art0':curve((0,fold),(2,open_arms),(5,catch),(8,rest)),
    'Art1':curve((0,rest),(5,guard),(11,open_arms),(17,apex),(21,tall),(25,fold),
                  (27,slam),(30,press),(37,rest)),
    'Art2':curve((0,rest),(3,stroke),(6,reverse),(9,scoop),(13,hold),(17,rest)),
    'Art3':curve((0,rest),(4,reach),(8,pull),(11,tall),(14,open_arms),(19,rest)),
    'Art4':curve((0,guard),(2,reach),(5,fold),(10,rest)),
    'Art5':curve((0,scoop),(3,hold),(5,open_arms),(8,press),(10,rest))
}

def rise(name,t):
    if name=='R':
        return .964*ease((t-11)/18)*(1-ease((t-42)/6))
    if name=='Shelter':
        return .672*ease((t-18)/20)*(1-ease((t-50)/10))
    if name=='Art5':
        return .304*sin(pi*t/10)**1.39
    return 0.

def steps(name,s,t,n,hop):
    # No horizontal foot drift on the loaded heel. Shift the leading foot only
    # while it is off the ground. Stagger the legs in both levitations.
    if name in ('R','Shelter','Art5'):
        step=hop*(.483 if s<0 else -.363)
        return step,hop*(1.125 if s<0 else 1.356),hop*(-.69 if s<0 else -.318)
    k=sin(pi*t/n)
    if name in ('E','Rewind','Tide','Art1','Art2','Art3','Collapse') and s>0:
        return -.287*k*k,.122*k*k,-.316*k
    return 0.,0.,0.

def rings(pose,name,n,t):
    staff=pose.bones['WeaponR'][0]
    u=t/n
    idle=name in ('Run','Idle','Song')
    spin=ease(u)
    energy=sin(pi*u)**2
    if idle:
        spin=u if name!='Run' else 0
        energy=.23*sin(tau*u)
    elif name in ('R','Shelter','Tide','Collapse','Art1'):
        spin=4*ease(u)
    elif name not in clips:
        spin=0
    # All axes turn about the same quartz centre. Opposite torques stop
    # in the ready position on the final frame, including looped gestures.
    pose.set('Horizon',staff@Rx(.34*energy)@Rz(.247*sin(tau*u)-tau*spin))
    pose.set('Meridian',staff@Rz(tau*spin)@Ry(-.886*energy))
    pose.set('Northstar',staff@Rz(-2*tau*spin)@Rx(.413*energy))
