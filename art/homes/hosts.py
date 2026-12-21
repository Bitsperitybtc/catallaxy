"""Bake one resident and their non-combat animation set in a clean Blender."""
from pathlib import Path
import sys
from math import sin,cos,tau,pi
import bpy
root=Path(__file__).resolve().parent
sys.path[:0]=[str(root),str(root.parent/'heroes')]
import sculpt
import bodies
from model import V,X,Y,Z
from bake import Pose,Rz,Rx,Ry,origin,ease,publish

who=sys.argv[-1]
index=list(bodies.heads).index(who)
pole=who in ('Jorik','May')
def posture(name,n,keys,t):
    v=t/n
    a=tau*v
    breath=sin(a)
    up=sin(pi*v)**2
    working=up if name=='Idle' else 0
    greeting=up if name=='Wave' else 0
    speaking=up if name=='Speak' else 0
    yaw=.1+.058*sin(a)+working*(.21 if index%3==0 else -.114)+.115*greeting
    lean=.094+.013*breath+working*(.023 if pole else .109)+greeting*.096
    base=origin('Hips')+V((.031*sin(a),-.021*lean,-.043+.015*breath-.051*greeting))
    pose=Pose()
    pose.set('Root')
    pose.set('Hips',Rz(.19*yaw),base)
    pose.set('Spine',Rz(.61*yaw)@Rx(lean*.53))
    pose.set('Chest',Rz(yaw)@Rx(lean))
    pose.set('Neck',Rz(yaw*.68)@Rx(.33*lean))
    scan=-.11+sin(2*a)*.06+working*(-.206+.091*sin(a))
    nod=(.161+.122*cos(a*3))*speaking+(.177+.193*sin(a*2))*greeting
    eye=Rz(scan)@Ry(-.046*breath)@Rx(-.161+working*.322+nod)
    pose.set('Helm',eye)
    for s,k in ((-1,'R'),(1,'L')):
        if s==1:
            p=base+V((.516-.211*working-.23*speaking,-.251-.231*working-.172*speaking,.132+.067*breath+.191*working+.301*speaking))
            p=p.lerp(base+V((.509+.192*sin(3*a),-.339,.974+.059*sin(6*a))),greeting)
            wrist=Rz(.23)@Rx(-.219-2.441*greeting-.522*speaking)@Ry(.21*sin(3*a)*greeting)
        else:
            p=base+V((-.417,-.465,.336+.057*breath))
            if pole:p=V((-.52,-.337,1.17+.051*breath))
            elif who=='Tessa':p+=working*V((.196,-.014+.133*cos(2*a),-.157+.117*sin(2*a)))
            elif who=='Finn':p+=working*V((-.098,-.047,.231*sin(3*a)-.058))
            elif who=='Yuna':p+=working*V((.168+.119*cos(3*a),.114*sin(3*a),-.149))
            elif who=='Kiyo':p+=working*V((.119,.061+.068*sin(3*a),.143*cos(2*a)))
            else:p+=working*V((.136,-.057,.115))
            wrist=Rz(-.169)@Rx(-.268)
        hand=pose.limb('Arm'+k,'Bracer'+k,'Hand'+k,p,V((s*.58,.64,-.91)))
        pose.set('Hand'+k,wrist,hand)
        pose.set('Shoulder'+k,Rz(.571*yaw)@Rx(lean*.355))
        tool=Ry(-.139+working*.071)@Rx(.081) if pole else Rz(-.181+.119*breath)@Ry(-.31+.616*working)@Rx(.224+working*.26)
        pose.set('Weapon'+k,tool,hand)
        ankle=pose.limb('Thigh'+k,'Shin'+k,'Foot'+k,V((s*.229,-s*.079,.141)),V((s*.19,-1,0)))
        pose.set('Foot'+k,Rz(s*.243),ankle)
        p0=pose.point('Helm',origin('Lid'+k))
        p0+=eye@Y*.116*max(0,1-abs(t-.674*n)/4.3)
        pose.set('Lid'+k,eye,p0)
        for j in range(5):pose.set('Silk'+k+str(j))
    for j in range(4):pose.set('Tail'+str(j))
    return pose

bpy.ops.wm.read_factory_settings(use_empty=True)
sculpt.joints()
bodies.dress(who)
rig=sculpt.bind(who)
out=root.parent.parent/'game'/'residents'
out.mkdir(parents=True,exist_ok=True)
publish(rig,{'Idle':(216,None),'Wave':(84,None),'Speak':(144,None)},posture,out/(who+'.glb'))
print('HOUSEHOLD_OK',who,len(sculpt.m.body.faces),'faces')
