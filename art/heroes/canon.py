"""One bar of Abendchor. Feet stay put as the breath shifts between the arms."""
from math import cos,sin,tau


def sing(hero,t):
    # The conductor marks quarter notes, the other players follow the two
    # syllables per bar. Offset the follow-through for each class.
    phase={'Sera':0,'Kael':.08,'Fenna':.186,'Iven':.21,'Nyra':.137,
           'Orren':.274,'Tamo':.32,'Liora':.127,'Thessa':.17}[hero]
    a=tau*t/160-phase
    sway=sin(a)
    beat=cos(2*a)
    down=cos(4*a)
    inhale=.5-.5*cos(2*a-.74)
    torso=(.157*sway,.037+.056*beat,.11+.036*beat)
    if hero=='Sera':
        # Down, in, out, up. The bells lag her wrists.
        right=(-.55-.302*sin(a-.12),-.48-.23*cos(a),.73-.296*down+.113*sin(a))
        left=(.61-.237*sin(a-.89),-.367-.149*beat,.718-.28*cos(2*a-.62)+.139*sin(a))
        return .262*sway,.067+.097*down,.109+.047*down,-.526+.287*sway,.78-.46*down,*right,*left,.98-.256*beat
    heart=(.204+.196*sway,-.537-.109*inhale,.677+.09*inhale,.872+.24*sway)
    if hero=='Kael':
        return *torso,-1.47+.083*sway,-.43+.06*inhale,-.52,-.65,-.27,.254+.079*inhale
    if hero=='Iven':
        return *torso,-.064,1.48,-.658,-.25,.25+.032*beat,.47+.271*sway,-.53,.81-.31*beat,1.28
    if hero=='Liora':
        return *torso,-.285,1.087,-.221+.165*sway,-.482-.162*inhale,.61+.205*inhale,.71,-.262,.418+.105*beat,1.25
    if hero=='Orren':
        return -.216+.075*sway,.017+.06*down,.136+.029*down,-.071,1.331,-.728,-.14,.28+.08*down,.59,-.426,.307+.13*inhale,.77+.18*sway
    if hero=='Fenna':
        return *torso,-.623,.873,-.659,.013,.32+.099*beat,.544+.204*sway,-.46,.63-.273*beat,.856
    if hero=='Nyra':
        return *torso,-1.52,-.524,-.691,.04,.173+.116*inhale,.69,.01,.227+.146*inhale,-.35
    if hero=='Thessa':
        return *torso,-1.1,1.2,-.79,-.18,.22+.05*inhale,.5+.05*sway,-.5,.4+.12*inhale,0
    return *torso,-.487,.421,-.648,-.365,.29-.057*down,*heart


def kael(pose,t):
    from model import V
    from bake import Rz,Rx,Ry
    a=tau*t/160
    loc=V((.207+.136*sin(a),-.46-.159*sin(2*a),1.762-.112*cos(2*a)))
    wrist=pose.limb('ArmL','BracerL','HandL',loc,V((.77,.27,-.53)))
    pose.set('HandL',Rz(.41-.232*sin(a))@Rx(-.37),wrist)
    for i in range(9):
        pose.set('Link'+str(i),Rx(.17+.162*sin(2*a-i*.32))@Ry(-.114*cos(a-i*.41)))
    for s,side in [(-1,'R'),(1,'L')]:
        ankle=V((s*.24,-.161*s,.153))
        p=pose.limb('Thigh'+side,'Shin'+side,'Foot'+side,ankle,V((.253*s,-1,0)))
        pose.set('Foot'+side,Rz(.211*s),p)
    for j in range(6):
        w=a-j*.77
        for i in range(3):
            bend=.124+.109*sin(w+.68*i)+.04*j
            pose.set(f'Mantle{i}_{j}',Rz(.139*sin(w))@Rx(bend)@Ry((1-i)*.076))
