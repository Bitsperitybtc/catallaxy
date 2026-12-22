"""Run one armature per background Blender process. Every strike has an explicit
contact key. Hands use two-link IK, fabric and hair trail the torso rotation."""
import sys
from pathlib import Path
from math import sin, cos, pi, tau
import bpy
root=Path(__file__).resolve().parent
sys.path.insert(0,str(root))
import sculpt
import model
from model import V, X,Y,Z
from bake import Pose,origin,Rz,Ry,Rx,ease,at,publish

# Pivot, chest lean, crouch, weapon yaw and elevation (in radians), grip, free hand
# and left-hand elevation. Hand offsets are defined relative to the hips.
ready=(.2,.03,.067,-.18,1.37,-.636,-.29,.21, .46,-.454,.42, .34)
raise_arm=(-.31,-.129,.032,-.43,1.239,-.604,-.092,1.13,.384,-.421,.159,-.69)
gather=(-.496,.148,.176,-1.47,1.16,-.87,.108,.274,.028,-.467,.69,.22)
release=(.526,.317,.113,.028,.007,-.055,-1.014,.553,.745,.111,.341,.042)
sigil=(.259,.214,.164,-.1,1.58,-.442,-.61,.153,.423,-.621,.058,-.665)
sweep=(-.727,.141,.064,-1.726,.307,-.894,-.172,.62,.219,-.746,.564,.38)
lift=(.514,-.106,-.027,-.27,1.44,-.568,-.369,1.217,.529,-.302,1.154,1.26)
plant=(-.152,.531,.31,-.063,1.56,-.402,-.651,.27,.25,-.835,.067,-.572)
dash=(-.225,.728,.173,-2.62,.316,-.644,.18,.214,.549,.364,.26,-.77)
hit=(-.39,-.27,.152,-2.34,1.06,-.83,.21,.272,.17,-.41,.551,.173)
rest=(.105,.18,.48,-1.57,.14,-.601,-.395,.17,.418,-.43,.17,-.22)
wave=(.37,.04,-.006,-.104,1.396,-.575,-.296,.233,.557,-.211,1.326,1.5)
point=(-.431,.138,.049,-1.747,.986,-.637,.215,.382,.118,-.928,.654,-.09)
import starfall,cantata
sets={'Iven':dict(starfall.clips)}
common={'Idle':(150,None),'Run':(24,None),
    'Dash':(14,[(0,*ready),(4,*dash),(10,*dash),(14,*ready)]),
    'Hurt':(17,[(0,*ready),(4,*hit),(10,*hit),(17,*ready)]),
    'Fall':(42,[(0,*ready),(7,*hit),(14,*rest),(42,*rest)]),
    'Sit':(60,[(0,*ready),(21,*rest),(60,*rest)]),
    'Wave':(75,[(0,*ready),(16,*wave),(56,*wave),(75,*ready)]),
    'Point':(64,[(0,*ready),(16,*point),(49,*point),(64,*ready)]),
    'Pose':(95,[(0,*ready),(13,*gather),(31,*raise_arm),(75,*raise_arm),(95,*ready)])}

import gestures,footwork,partners,encounters,canon,moves,elements
common['Song']=(160,None)
sets['Fenna']=partners.fenna
sets['Tamo']=partners.tamo
sets['Orren']=footwork.marchset
sets['Nyra']=dict(moves.clips)
sets['Thessa']=dict(elements.clips)
sets['Liora']=gestures.archer
sets['Sera']=encounters.bells(gestures)
sets['Iven'].update(encounters.runes(ready,raise_arm,gather,release,sigil,sweep,lift,plant,point))
sets['Liora'].update(encounters.wind(gestures))
sets['Sera'].update(cantata.clips)
for actor,stance,weight in [
        ('Iven',ready,.84),('Liora',gestures.bow,.72),('Sera',gestures.conduct,.83),
        ('Nyra',moves.stand,.88),('Thessa',elements.stand,.8),('Orren',footwork.march,1.3),
        ('Fenna',partners.keep,.91),('Tamo',partners.mill,1.11)]:
    sets[actor].update(encounters.recover(stance,weight))

def animate(name,n,keys,t):
    idle=name=='Idle'
    run=name=='Run'
    u=t/n; a=tau*u
    twist,lean,low,yaw,pitch,x,y,z,lx,ly,lz,lp=at(keys,t) if keys else gestures.bow if hero=='Liora' else gestures.conduct if hero=='Sera' else ready
    if not keys and hero in ('Orren','Nyra'):
        twist,lean,low,yaw,pitch,x,y,z,lx,ly,lz,lp=footwork.march if hero=='Orren' else moves.stand
    if not keys and hero in ('Fenna','Tamo'):
        twist,lean,low,yaw,pitch,x,y,z,lx,ly,lz,lp=partners.keep if hero=='Fenna' else partners.mill
    if not keys and hero=='Thessa':
        twist,lean,low,yaw,pitch,x,y,z,lx,ly,lz,lp=elements.stand
    if name=='Song':
        twist,lean,low,yaw,pitch,x,y,z,lx,ly,lz,lp=canon.sing(hero,t)
    breath=sin(a) if idle else sin(a)*1.63 if name=='Song' else 0
    hop=0
    if idle:
        x+=.047*sin(a);z+=.023*sin(a+.129);lz+=.047*cos(a)
        twist+=.061*cos(a+.54);lean+=.021*breath;pitch+=.053*breath
    if run:
        # The two support phases centre at .2 and .7. Settle the
        # pelvis at either end of the stride so the ankle can reach.
        low=.136+.048*cos(2*a+.63)
        lean=.312+.059*sin(2*a)
        twist=.286*cos(a-.34)
        x,y,z=-.63,.153+.146*sin(a),.25+.133*cos(a)
        lx,ly,lz=.57,-.256-.432*sin(a),.347+.239*cos(a)
        yaw=-2.844+.146*sin(a)
        pitch=.41+.099*sin(a)
    if name=='Wave' and 16<=t<=56:
        lx+=.247*sin((t-16)*pi/10)
    if hero=='Iven':hop=starfall.rise(name,t)
    if hero=='Liora':
        if name=='E':
            flight=max(0,min(1,(t-1)/12))
            hop=.68*4*flight*(1-flight)
            # Compress before take-off and absorb the landing on one knee.
            low+=.126*sin(pi*min(1,t/3))+.09*sin(pi*max(0,min(1,(t-12)/4)))
        if run:lx,ly,lz=.641,-.31+.139*sin(a),.367+.098*cos(a)
    if hero=='Sera':hop=cantata.rise(name,t)
    if hero=='Orren':
        if run:
            yaw=-.354+.144*sin(a);pitch=.354+.128*cos(a)
            x,y,z=-.671,.041+.139*sin(a),.325+.072*cos(a)
            lx,ly,lz,lp=.463,-.516-.145*sin(a),.317+.053*cos(a),.724+.148*cos(a)
        if name in ('Wave','Point'):lp=1.42
    if hero=='Nyra':
        if run:
            # Chest low, both blades trailing behind the hips like wings.
            # The shoulders answer the stride, the hands hardly move.
            lean=.8+.05*sin(2*a);twist=.2*cos(a-.34)
            x,y,z=-.74,.5+.07*sin(a),.34+.05*cos(2*a)
            lx,ly,lz,lp=.76,.46-.07*sin(a),.4+.05*cos(2*a+.6),.02+.07*sin(2*a)
            pitch=-.06+.07*sin(2*a+.8);yaw=-2.72+.06*sin(a)
        if idle:
            # Weight sinks and shifts; once per cycle the right blade turns
            # over in her fingers.
            low+=.05+.022*sin(a);twist+=.05*sin(a);lean+=.05
            flick=moves.ramp(t,58,72)
            yaw-=tau*flick;pitch+=.42*sin(pi*flick);z+=.12*sin(pi*flick)
        hop=moves.lift(name,t)
    if hero=='Thessa':
        if run:
            lean=.33+.05*sin(2*a)
            x,y,z=-.78,-.02+.1*sin(a),.3+.05*cos(2*a)
            yaw=-2.2+.08*sin(a);pitch=.72+.06*cos(2*a)
            lx,ly,lz=.52,-.42-.08*sin(a),.42+.04*cos(2*a)
        hop=elements.lift(name,t)
    if hero=='Fenna':
        if run:
            lean=.391+.069*sin(2*a)
            x,y,z=-.635,.173+.168*sin(a),.31+.077*cos(a)
            yaw=-2.673+.178*sin(a);pitch=.229+.125*cos(a)
        if name=='R':hop=.718*sin(pi*max(0,min(1,(t-19)/14)))**1.18
        if name=='Art3':hop=.492*sin(pi*max(0,min(1,t/11)))
    if hero=='Tamo' and run:
        low=.154+.036*cos(2*a+.63);lean=.318+.047*sin(2*a)
        yaw=-.521+.242*sin(a);pitch=.127+.273*cos(a)
        x,y,z=-.671,-.317+.216*sin(a),.253+.087*cos(a)
        lp=.417+.271*cos(a)
    pose=Pose()
    base=origin('Hips')+V((.042*sin(a) if run else .018*breath,-.088*lean,-low+.016*breath+hop))
    pose.set('Root')
    pose.set('Hips',Rz(.29*twist),base)
    pose.set('Spine',Rz(twist*.6)@Rx(lean*.53))
    pose.set('Chest',Rz(twist)@Rx(lean))
    pose.set('Neck',Rz(twist*.69)@Rx(lean*.46))
    eye=Rz(twist*.27-.071+.046*breath)@Rx(.028+.35*lean-.034*breath)
    pose.set('Helm',eye)
    for s,side in [(-1,'R'),(1,'L')]:
        pivot=base+V((x,y,z) if s<0 else (lx,ly,lz))
        tip=pose.limb('Arm'+side,'Bracer'+side,'Hand'+side,pivot,V((s*.48,.6,-.91)))
        pose.set('Hand'+side,Rz(.2*s)@Rx(-.19),tip)
        pose.set('Shoulder'+side,Rz(twist*.69)@Rx(lean*.38)@Ry(-s*.073))
        turn=yaw if s<0 else -yaw
        elevation=pitch if s<0 else lp
        pose.set('Weapon'+side,Rz(turn)@Rx(pi/2-elevation),tip)
        if hero=='Sera':cantata.baton(pose,name,n,t,s,side,tip,turn,elevation)
        if hero=='Orren' and s>0:
            pose.set('WeaponL',Rz(lp)@Rx(-.096+.045*sin(a)),tip)
        step=0;height=hop;toe=0
        if run:
            v=(u+(.5 if s>0 else 0))%1
            if v<.4:step=-.464+2.32*v
            else:
                q=(v-.4)/.6;step=.464-.928*ease(q)
                height=.34*sin(pi*q)**1.37;toe=-.847*sin(pi*q)**2
        elif keys:
            step=s*.138*sin(u*pi)
            if name in ('Basic','Q','E','Reverse') and s==-1:step-=.224*sin(pi*u)
            if name.startswith('Brake'):
                plant=side==name[-1]
                step=(-.246 if plant else .215)*(1-ease(t/11))
                height=0 if plant else .149*sin(pi*min(1,t/11))
                toe=0 if plant else -.57*sin(pi*min(1,t/11))
            if hero=='Liora' and name=='Art4':step=s*.48*sin(pi*u)-.162*sin(pi*u)
            if hero=='Liora' and name=='E':
                tuck=sin(pi*flight)
                # Front knee folds first. The trailing leg swings below the
                # hip before the front metatarsal takes the load.
                late=sin(pi*max(0,min(1,(t-3)/10)))
                step+=.54*late if s==1 else -.18*tuck
                height+=.156*late if s==1 else .432*tuck
                toe+=-.69*late if s==1 else .18*tuck
            if name=='Dash':step=.448*s*sin(pi*u);height=.241*sin(pi*u) if s==1 else 0
            if name in ('Sit','Fall'):step-=.43*ease(t/16)
            if hop>0:step-=hop*.171;toe=-hop*.7
            if hero=='Iven' and name in starfall.clips:
                step,height,toe=starfall.steps(name,s,t,n,hop)
        target=V((s*(.23 if run or name=='Song' else .203+low*.208),step+(.0 if run else -.156*s),.144+height))
        if hero=='Sera' and name in cantata.clips:
            step,height,toe=cantata.feet(name,s,t,n,hop)
            target=V((s*.219,step-.156*s,.144+height))
        if hero=='Iven' and name in starfall.clips:target.x=s*.225
        if hero=='Nyra' and keys:
            step,height,toe=moves.feet(name,s,t,n,hop,step,height,toe)
            target=V((target.x,step-.156*s,.144+height))
        if hero=='Thessa' and keys:
            step,height,toe=elements.feet(name,s,t,n,hop,step,height,toe)
            target=V((target.x,step-.156*s,.144+height))
        ankle=pose.limb('Thigh'+side,'Shin'+side,'Foot'+side,target,V((s*.22,-1,0)))
        pose.set('Foot'+side,Rz(.198*s)@Rx(-toe),ankle)
        p0=pose.point('Helm',origin('Lid'+side))
        # eyelids close briefly by tucking inside the face
        if name=='Song':p0.y+=.105*ease((.49-cos(2*a))/.38)
        if idle:p0.y+=.105*max(0,1-abs(t-99)/4)
        pose.set('Lid'+side,eye,p0)
        for j in range(5):
            phase=a-j*.77
            bend=.58 if run else .056
            if keys:bend+=sin(pi*u)*(.68 if name=='Dash' else .22)
            if name.startswith('Brake'):bend+=.474*cos(pi*u*1.41-.47*j)*(1-u)
            bend+=.104*sin(phase+.6*s)+.038*j+hop*.64
            if hero=='Liora' and name=='E':
                bend+=.55*sin(pi*max(0,min(1,(t-1-j*.64)/13)))
            if hero=='Sera' and name in cantata.clips:
                bend+=.44*cantata.pulse(name,t-j*.79-1,5.7)
            if hero=='Nyra':bend+=moves.trails(name,t,n,j)
            if hero=='Thessa':bend=bend*.8+elements.trails(name,t,n,j)
            pose.set('Silk'+side+str(j),Rz(twist*(.69-j*.148)-.123*sin(phase))@Rx(bend)@Ry(-s*.09))
    for j in range(4):
        phase=a-j*.56
        pose.set('Tail'+str(j),Rz(.132*cos(phase)-.25*twist)@Rx(.094*sin(phase)+(.247 if run else -.088*lean)))
    if hero=='Iven':starfall.rings(pose,name,n,t)
    if hero=='Liora':gestures.bow_pose(pose,name,t)
    if hero=='Sera':cantata.chimes(pose,name,t,n,hop)
    if hero=='Orren':footwork.pennon(pose,t,n,name)
    partners.follow(pose,hero,name,t,n)
    if hero=='Nyra':moves.finish(pose,name,t,n)
    if hero=='Thessa':elements.finish(pose,name,t,n)
    return pose

hero=sys.argv[sys.argv.index('--')+1]
rig=sculpt.build(hero)
folder=root.parent.parent/'game'/'models'
folder.mkdir(exist_ok=True)
clips=common|sets[hero]
publish(rig,clips,animate,folder/(hero+'.glb'),dense=('Run',*starfall.clips) if hero=='Iven' else ('Run',*cantata.clips) if hero=='Sera' else moves.dense if hero=='Nyra' else elements.dense if hero=='Thessa' else ('Run',))
rig.hide_set(True)
bpy.ops.wm.save_as_mainfile(filepath=str(root/(hero+'.blend')),compress=True)
print(f"Published {hero} · {len(model.joints)} bones · {len(model.body.faces)} faces · {len(clips)} clips")
