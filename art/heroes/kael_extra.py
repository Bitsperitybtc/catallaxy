"""Additional animation library for Kael in the province. Preserve the old duel asset."""
import sys
from pathlib import Path
from math import sin,pi
import bpy
root=Path(__file__).resolve().parent
sys.path.insert(0,str(root))
sys.path.insert(0,str(root.parent/'kael'))
import model
from model import V
import bake,canon,swordplay
from bake import publish, ready, high, guard, dash, Rz,Rx
from encounters import recover,curve
rig=model.build()
sit=(.21,.17,.506,-1.27,.149,.16,-.51,-.39,.158)
reel=(-.47,-.28,.14,-1.41,.63,1.02,-.762,.113,.291)
stab=(.344,.357,.185,.054,.019,.29,-.046,-1.011,.301)
extra={
    'Song':(160,None),
    'Hurt':(17,[(0,*ready),(4,*reel),(10,*reel),(17,*ready)]),
    'Thrust':(25,[(0,*ready),(5,*guard),(10,*stab),(14,*stab),(25,*ready)]),
    'Fall':(42,[(0,*ready),(6,*reel),(14,*sit),(42,*sit)]),
    'Sit':(60,[(0,*ready),(24,*sit),(60,*sit)]),
    'Wave':(75,[(0,*ready),(16,*ready),(56,*ready),(75,*ready)]),
    'Point':(64,[(0,*ready),(16,*ready),(49,*ready),(64,*ready)]),
    'Pose':(95,[(0,*ready),(16,*guard),(34,*high),(78,*high),(95,*ready)]),
    'Bash':(21,[(0,*ready),(6,*dash),(10,*guard),(14,*guard),(21,*ready)])}
forge=(-.274,.339,.325,-.316,-.119,-.37,-.368,-.713,.315)
flat=(.383,.294,.209,1.26,-.033,1.51,-.338,-.712,.473)
grip=(.253,.356,.247,.578,-.442,.365,-.192,-.933,.398)
southpaw=(-.162,.281,.119,-1.166,.315,.323,-.644,-.283,.468)
capture=(-.018,.159,.05,1.374,.481,1.532,-.411,-.571,.655)
sweep=(.816,.294,.213,1.791,-.16,1.337,.325,-.606,.195)
plant=(.01,.552,.401,.036,-1.191,.148,-.295,-.578,.76)
extra.update(recover(ready,1.17))
extra.update({
    'Art0':curve((0,ready),(4,dash),(7,southpaw),(10,guard),(14,guard),(21,ready)),
    'Art1':curve((0,capture),(3,capture),(5,flat),(8,sweep),(10,ready)),
    'Art2':curve((0,ready),(4,guard),(8,southpaw),(10,high),(12,stab),(18,ready)),
    'Art3':curve((0,guard),(3,plant),(7,plant),(10,ready)),
    'Art4':curve((0,ready),(5,sweep),(8,flat),(10,stab),(13,grip),(17,bake.hook),(24,ready)),
    'Art5':curve((0,ready),(4,bake.hook),(10,high),(12,guard),(15,forge),(18,plant),(22,grip),(27,ready)),
    'Work0':curve((0,ready),(9,forge),(17,flat),(25,flat),(32,grip),(42,flat),(49,capture),(60,ready)),
    'Work1':curve((0,ready),(12,southpaw),(21,high),(29,high),(37,guard),(45,stab),(54,guard),(60,ready)),
    'Work2':curve((0,ready),(9,bake.hook),(17,southpaw),(28,bake.hook),(36,forge),(45,grip),(53,guard),(60,ready))})

def animate(name,n,keys,t):
    if name=='Song':keys=[(t,*canon.sing('Kael',t))]
    pose=bake.animate(name,n,keys,t,planted=True)
    if name=='Song':canon.kael(pose,t)
    if name in ('Wave','Point'):
        v=min(1,t/16,(n-t)/16)
        wave=name=='Wave'
        dest=V((.616+.22*sin(t*pi/10),-.28,2.426) if wave else (.251,-.923,1.676))
        loc=pose.bones['HandL'][1].lerp(dest,v)
        pos=pose.limb('ArmL','BracerL','HandL',loc,V((.77,.074,-.56)))
        pose.set('HandL',Rz(.2)@Rx(-.19),pos)
        for i in range(9):pose.set('Link'+str(i),Rx(.069*sin(i+.44*t)))
    if name.startswith('Brake'):
        for s,side in [(-1,'R'),(1,'L')]:
            planted=side==name[-1]
            step=(-.246 if planted else .215)*(1-bake.ease(t/11))
            up=0 if planted else sin(pi*min(1,t/11))
            ankle=V((s*.235,step-.161*s,.153+up*.174))
            pos=pose.limb('Thigh'+side,'Shin'+side,'Foot'+side,ankle,V((.253*s,-1,0)))
            pose.set('Foot'+side,Rz(.211*s)@Rx(.49*up),pos)
    if name in ('Work0','Work1','Work2','Art0','Art1','Art2','Art3','Art4','Art5'):
        base=pose.bones['HandL'][1]
        if name=='Work0':
            # Run the free hand along the flat of the blade in two passes.
            r,h=pose.bones['Fang']
            dst=h+r@V((.061,.026,.467+.311*sin((t-11)*pi/13)))
            blend=bake.ease(min(t/13,(n-t)/14))
        else:
            guide={'Work1':(.533,-.464,2.29),'Work2':(.143,-1.13,1.348),
                   'Art0':(.292,-.724,1.448),'Art1':(.397,-.664,1.553),
                   'Art2':(.148,-.936,1.637),'Art3':(.132,-.541,1.68),
                   'Art4':(.003,-.978,1.385),'Art5':(.165,-.656,.481)}
            dst=V(guide[name])
            blend=sin(pi*t/n)**.74
        loc=pose.limb('ArmL','BracerL','HandL',base.lerp(dst,blend),V((.72,.23,-.76)))
        pose.set('HandL',Rz(.31)@Rx(-.37),loc)
        for i in range(9):
            stroke=sin(t*pi*4/n-i*.32)
            pose.set('Link'+str(i),Rx(.061*stroke+(.39 if name in ('Work2','Art5') else .09)*blend))
    if name in ('Sit','Fall'):
        offset=bake.ease(t/18)
        for s,side in [(-1,'R'),(1,'L')]:
            p=V((s*.286,-.181*s-.512*offset,.153))
            pos=pose.limb('Thigh'+side,'Shin'+side,'Foot'+side,p,V((.29*s,-1,0)))
            pose.set('Foot'+side,Rz(.2*s),pos)
    swordplay.performance(pose,name,n,t)
    return pose
extra.update(swordplay.clips)
output=root.parent.parent/'game'/'models'/'Kael.glb'
output.parent.mkdir(exist_ok=True)
publish(rig,bake.clips|extra,animate,output,dense=('Run',*swordplay.clips))
rig.hide_set(True)
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Kael.blend'),compress=True)
print('Kael province clips',len(bake.clips|extra))
