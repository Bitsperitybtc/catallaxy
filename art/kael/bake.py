"""Rebuild Kael, then bake authored poses and secondary motion at gameplay timing."""
import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
import bpy
import model
from model import V,X,Y,Z,Matrix,joints,DATA,HERE
from math import sin,cos,tau,pi,sqrt,atan2
from mathutils import Quaternion

I=Matrix.Identity(3)
def Rx(a):return Matrix.Rotation(a,3,'X')
def Ry(a):return Matrix.Rotation(a,3,'Y')
def Rz(a):return Matrix.Rotation(a,3,'Z')
def clamp(x):return max(0,min(x,1))
def ease(x):
    x=clamp(x)
    return x*x*(3-2*x)
def origin(b):return joints[b][0]

# Direct poses for individual strikes: tick, pivot yaw, shoulder lean, crouch,
# blade yaw, elevation, roll, grip coordinates relative to the hips.
ready=(.21,.105,.038,-.91,-.445,-.637,-.538,-.39,.245)
cut=[
    (0,*ready),(3,-.24,.14,.088,-1.47,.09,.63,-.69,-.224,.3),
    (6,-.83,.21,.174,-2.14,.42,1.21,-.714,.123,.45),
    (8,-.4,.29,.135,-1.22,.13,1.42,-.788,-.277,.38),
    (10,.47,.421,.078,.024,-.095,1.52,-.168,-.967,.31),
    (13,1.04,.5,.136,1.39,-.27,1.27,.354,-.706,.218),
    (16,1.13,.37,.15,1.81,-.19,1.32,.42,-.58,.246),
    (21,.531,.199,.085,.51,-.47,.77,-.196,-.768,.257),(26,*ready)]
reverse=[(0,*ready),(3,.78,.28,.139,1.63,-.17,1.41,.297,-.531,.199),
    (6,.91,.24,.125,1.37,-.29,1.45,.306,-.676,.19),
    (9,-.05,.282,.088,.05,.05,1.59,-.34,-.846,.365),
    (12,-.87,.152,.106,-1.56,.337,1.7,-.81,-.06,.58),
    (16,-.97,.183,.09,-2.21,.39,1.56,-.612,.218,.441),(24,*ready)]
lift=[(0,*ready),(7,-.685,.507,.212,-1.48,-.217,.47,-.781,.104,.057),
      (12,-.819,.57,.276,-.86,-.25,.17,-.566,-.215,-.04),
      (15,-.41,.495,.187,-.45,-.238,.22,-.51,-.6,.02),
      (17,.141,.231,.05,-.09,.166,.05,-.28,-.85,.414),
      (20,.422,-.086,-.073,.28,1.144,.14,-.132,-.663,.959),
      (24,.447,-.118,-.026,.356,1.629,.45,-.083,-.315,1.084),
      (29,.191,.081,.077,-.941,1.037,.4,-.537,-.461,.75),(36,*ready)]
guard=(.557,.225,.189,1.39,.642,.19,-.448,-.732,.234)
high=(-.4,-.125,-.023,-.4,1.39,-.3,-.561,-.3,1.195)
counter=[(0,*guard),(3,.866,.24,.19,1.681,.238,1.5,.248,-.7,.44),
         (6,.765,.386,.168,1.276,.057,1.529,.177,-.763,.259),
         (9,.127,.306,.078,-.01,-.04,1.48,-.161,-.96,.325),
         (12,-.84,.216,.122,-1.606,-.227,1.255,-.935,-.046,.381),
         (17,-.89,.226,.103,-2.08,.093,1.09,-.736,.124,.436),(26,*ready)]
dash=(-.387,.81,.21,-2.44,.073,.68,-.58,.288,.17)
hook=(-.724,.316,.145,-1.989,-.314,1,-.622,.171,.35)
clips={'Idle':(150,None),'Run':(24,None),'Cut':(26,cut),'Reverse':(24,reverse),'Lift':(36,lift),
       'Parry':(30,[(0,*ready),(4,*guard),(16,*guard),(30,*ready)]),
       'Counter':(26,counter),'Dash':(14,[(0,*ready),(4,*dash),(10,*dash),(14,*ready)]),
       'Hook':(18,[(0,*ready),(5,*hook),(9,*hook),(18,*ready)]),
       'Awaken':(18,[(0,*ready),(8,*high),(12,*high),(18,*ready)])}

def at(keys,t):
    if not keys:return ready
    for a,b in zip(keys,keys[1:]):
        if t<=b[0]:
            f=(t-a[0])/(b[0]-a[0])
            f=.48*f+.52*ease(f)
            return tuple(x+(y-x)*f for x,y in zip(a[1:],b[1:]))
    return keys[-1][1:]

class Pose:
    def __init__(self):
        self.bones={}
    def set(self,b,r=I,p=None):
        if p is None:
            parent=joints[b][1]
            p=self.point(parent,origin(b)) if parent else origin(b)
        self.bones[b]=(r,p)
    def point(self,b,p):
        rot,pos=self.bones[b]
        return pos+rot@(p-origin(b))
    def limb(self,b1,b2,b3,tip,pole):
        # Two-bone IK baked to FK. Solve in world space with a fixed pole vector.
        a,b,c=map(origin,(b1,b2,b3))
        start=self.point(joints[b1][1],a)
        axis=(tip-start).normalized()
        l,m=(b-a).length,(c-b).length
        d=max(abs(l-m)+.01,min(l+m-.002,(tip-start).length))
        t=(l*l+d*d-m*m)/(2*d)
        tip=start+axis*d
        elbow=start+t*axis+sqrt(max(0,l*l-t*t))*(pole-axis*pole.dot(axis)).normalized()
        self.set(b1,(b-a).rotation_difference(elbow-start).to_matrix(),start)
        self.set(b2,(c-b).rotation_difference(tip-elbow).to_matrix(),elbow)
        return tip
    def key(self,t,prev,rig):
        world={}
        for name,(anchor,parent) in joints.items():
            b=rig.pose.bones[name]
            r,pos=self.bones[name]
            mat=Matrix.Translation(pos)@r.to_4x4()@b.bone.matrix_local.to_3x3().to_4x4()
            world[name]=mat
            rest=b.bone.matrix_local
            if parent:
                mat=world[parent].inverted()@mat
                rest=b.parent.bone.matrix_local.inverted()@rest
            delta=rest.inverted()@mat
            q=delta.to_quaternion()
            if name in prev and q.dot(prev[name])<0:q.negate()
            prev[name]=q.copy()
            b.rotation_quaternion=q
            b.location=delta.translation
            b.keyframe_insert('rotation_quaternion',frame=t,group=name)
            b.keyframe_insert('location',frame=t,group=name)

def animate(name,n,keys,t,*,planted=False):
    idle=name=='Idle'
    run=name=='Run'
    dash=name=='Dash'
    u=t/n; a=u*tau; breath=sin(a) if idle else 0
    swing,lean,low,angle,pitch,roll,x,y,z=at(keys,t)
    if run:
        swing=.319*cos(a-.3)
        lean=.414+.064*sin(2*a)
        low=.134+.045*cos(2*a+.63) if planted else .117+.06*sin(2*a+.22)
        angle=-2.273+.268*sin(a)
        pitch=-.238+.129*cos(a)
        roll=-1.04+.21*sin(a)
        x,y,z=-.592,.14+.144*sin(a),.177+.135*cos(a)
    if idle:
        angle+=.043*sin(a+.37);pitch+=.042*breath
        lean+=.026*breath;swing+=.031*cos(a)
    pose=Pose()
    base=origin('Hips')+V((.042*sin(a) if run else .018*breath,-.088*lean,-low+.016*breath))
    pose.set('Root')
    pose.set('Hips',Rz(.25*swing),base)
    pose.set('Spine',Rz(swing*.6)@Rx(lean*.53))
    pose.set('Chest',Rz(swing)@Rx(lean))
    pose.set('Neck',Rz(swing*.69)@Rx(lean*.46))
    pose.set('Helm',Rz(swing*.25-.106+.056*breath)@Rx(.026+.32*lean-.032*breath))
    for s,side in [(-1,'R'),(1,'L')]:
        pivot=base+V((x,y,z))
        if s>0:
            pivot=base+V((.581+.075*abs(swing),-.384-.082*breath,.264+.172*abs(swing)))
            if run:pivot+=V((0,-.415*sin(a-.12),.173*cos(a)))
            if name=='Hook':pivot+=V((-.44,-.668,.267))*sin(pi*u)**.47
            if dash:pivot+=V((0,.63,.084))*sin(pi*u)
            if name=='Lift':pivot+=V((-.478,-.22,.364))*sin(pi*u)
        hand=pose.limb('Arm'+side,'Bracer'+side,'Hand'+side,pivot,V((s*.58,.64,-.91)))
        pose.set('Hand'+side,Rz(.2*s)@Rx(-.19),hand)
        pose.set('Shoulder'+side,Rz(swing*.61)@Rx(lean*.39)@Ry(-s*.073))
        if s==-1:
            rotation=Rz(angle)@Rx(pi/2-pitch)@Rz(roll)
            pose.set('Fang',rotation,hand)
        step=0; height=0; toe=0
        if run:
            # 12 ticks per stride. Foot travels backwards in stance, rising on recovery.
            v=(u+(.5 if s>0 else 0))%1
            if v<.4:step=-.464+2.32*v
            else:
                q=(v-.4)/.6;step=.464-.928*ease(q)
                height=.34*sin(pi*q)**1.37;toe=-.847*sin(pi*q)**2
        elif keys:
            step=s*.138*sin(u*pi)
            if name in ('Cut','Counter','Reverse','Lift') and s==-1:step-=.138*sin(pi*u)
            if dash:step=.442*s*sin(pi*u);height=.244*sin(pi*u) if s==1 else 0
        target=V((s*(.249 if run and planted else .225+low*.216),step+(.0 if run else -.161*s),.153+height))
        ankle=pose.limb('Thigh'+side,'Shin'+side,'Foot'+side,target,V((s*.254,-1,0)))
        pose.set('Foot'+side,Rz(.211*s)@Rx(-toe),ankle)
    for j in range(6):
        w=a-j*.77
        for i in range(3):
            bend=.735 if run else .085
            if keys:bend+=sin(pi*u)*(.75 if dash else .261)
            r=Rx(bend+.115*sin(w+.68*i)*(.23 if idle else 1)+.04*j)
            pose.set(f'Mantle{i}_{j}',Rz(swing*(.7-j*.14)-.11*sin(w))@r@Ry((1-i)*.076))
    for i in range(5):
        phase=a-i*.64
        pose.set(f'Crest{i}',Rz(-.105*cos(phase)-.26*swing)@Rx(.048*sin(phase)+(.256 if run else -.096*lean)))
    for i in range(9):
        pose.set(f'Link{i}',Rx((.069 if idle else .389)*sin(a-i*.34)+(.841 if run else .1))@Ry(-.122*cos(a-i*.41)))
    return pose

def publish(rig, clips, animate, output,*,dense=()):
    scene=bpy.context.scene
    scene.render.fps=60
    scene.render.resolution_percentage=100
    rig.animation_data_create()
    scene.frame_start=0;scene.frame_end=150
    for name,(n,keys) in clips.items():
        action=bpy.data.actions.new(name)
        rig.animation_data.action=action
        action.use_fake_user=True
        prev={}
        stride=1 if name in dense else 3 if not keys else 2
        frames=set(range(0,n+1,stride))|{n}
        if keys:frames.update(k[0] for k in keys)
        for t in sorted(frames):
            animate(name,n,keys,t).key(t,prev,rig)
        for f in action.fcurves:
            for k in f.keyframe_points:k.interpolation='LINEAR'
    rig.animation_data.action=bpy.data.actions['Idle']
    scene.frame_set(0)
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.export_scene.gltf(filepath=str(output),export_format='GLB',export_animations=True,
        export_animation_mode='ACTIONS',export_frame_range=False,export_force_sampling=True,
        export_anim_slide_to_zero=True,export_yup=True,export_optimize_animation_size=True)

if __name__=='__main__':
    rig=model.build()
    publish(rig, clips, animate, DATA)
    bpy.data.objects['Restored'].hide_render=True
    bpy.data.objects['Restored'].hide_set(True)
    rig.hide_set(True)
    bpy.ops.wm.save_as_mainfile(filepath=str(HERE/'Kael.blend'))
    print(f"Published {len(joints)} bones, {len(model.body.faces)} faces, {len(clips)} clips")
