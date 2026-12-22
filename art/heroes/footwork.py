"""Contact frames refer to the 60 Hz simulation. Local grips, world-space rotations."""
from math import sin,cos,tau,pi
from bake import at,origin,Rz,Rx,Ry
from model import V,X,Y,Z

def curve(*keys):return keys[-1][0],[(i,*pose) for i,pose in keys]

# The left-hand angle is the face of the shield, independent from the right-hand lance.
march=(-.255,.082,.07,-.21,.933,-.707,-.179,.241,.49,-.494,.251,.63)
wind=(-.721,.133,.182,-.439,.172,-.781,.377,.49,.307,-.663,.245,.21)
drive=(.542,.352,.165,.052,.026,-.091,-.911,.417,.83,-.032,.276,1.26)
guard=(-.362,.247,.189,-.232,.975,-.617,.004,.168,.013,-.701,.293,.0)
press=(-.199,.487,.23,-.165,.201,-.532,-.299,.348,.18,-.865,.309,.023)
swing=(-.813,.206,.139,-1.92,.222,-.71,.314,.54,.322,-.493,.233,.58)
stroke=(.282,.231,.118,.168,.141,-.322,-.849,.481,.649,-.156,.184,1.277)
wide=(.877,.247,.127,1.303,.319,.193,-.684,.473,.79,.37,.31,1.72)
lift=(.028,-.095,.019,-.178,1.53,-.534,-.318,1.059,.436,-.403,.981,.378)
plant=(.157,.403,.344,-.283,1.545,-.422,-.708,.721,.22,-.687,.312,.014)
marchset={
    'Basic':curve((0,march),(4,wind),(8,drive),(9,drive),(13,stroke),(25,march)),
    'Reverse':curve((0,march),(4,swing),(9,stroke),(12,wide),(17,wide),(25,march)),
    'Q':curve((0,march),(6,wind),(9,wind),(12,drive),(15,drive),(19,stroke),(26,march)),
    'W':curve((0,guard),(7,press),(13,guard),(34,guard),(42,march)),
    'E':curve((0,march),(4,guard),(10,press),(18,guard),(20,press),(24,wind),(33,march)),
    'R':curve((0,march),(6,wind),(13,lift),(19,lift),(23,guard),(25,plant),(29,plant),(39,guard),(48,march)),
    'Dash':curve((0,march),(4,wind),(9,press),(14,march)),
    'Art0':curve((0,guard),(3,plant),(9,plant),(12,march)),
    'Art1':curve((0,guard),(4,press),(12,guard),(17,march)),
    'Art2':curve((0,march),(9,swing),(15,stroke),(19,wide),(28,march)),
    'Art3':curve((0,march),(5,lift),(9,wind),(11,drive),(16,drive),(25,march)),
    'Art4':curve((0,march),(4,guard),(6,press),(10,press),(16,march)),
    'Art5':curve((0,wind),(4,drive),(10,stroke),(14,march)),
    'Work0':curve((0,march),(20,lift),(35,plant),(51,plant),(60,march)),
    'Work1':curve((0,march),(10,guard),(24,plant),(50,guard),(60,march)),
    'Work2':curve((0,march),(11,wind),(27,drive),(44,stroke),(60,march)),
    'Pose':curve((0,march),(12,guard),(31,lift),(51,plant),(74,guard),(95,march))}

def pennon(pose,t,n,name):
    for j in range(2):
        rot=pose.bones['WeaponR'][0]
        wave=sin(t/n*tau-.59*j)
        pose.set('Pennon'+str(j),rot@Rx(.11*wave+(.26 if name=='Run' else 0))@Rz(.21*wave))
