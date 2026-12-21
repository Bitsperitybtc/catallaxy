"""Kael's practice rig. Authored contacts are simulation ticks at 60 Hz."""
from math import sin, cos, pi
from bake import at, ready, high, hook, guard, dash, ease, Rx, Ry, Rz, origin
from model import V, X, Y, Z
from footwork import curve

# Hip turn, chest incline, knee depth, weapon yaw / pitch / bevel,
# then the grip relative to the hips. The airborne tracks below add the
# vertical part of a step. Root motion along the floor is left to Battle.
hold=(-.374,.182,.128,-1.62,.28,1.26,-.713,-.03,.389)
across=(.28,.302,.093,.017,.041,1.524,-.238,-.902,.351)
east=(.81,.294,.136,1.217,-.129,1.371,.169,-.751,.171)
backswing=(-.91,.176,.108,-1.95,.333,1.16,-.659,.065,.51)
hung=(-.054,-.212,.042,-.118,2.025,-.03,-.08,-.075,1.17)
over=(.121,-.188,.045,-.024,2.276,.026,-.058,-.194,1.184)
snap=(.196,.08,.113,.054,1.22,.058,-.064,-.472,.979)
anvil=(.359,.633,.341,.03,-.246,-.117,.027,-.956,.056)
pressed=(.394,.734,.355,.043,-.283,-.192,.04,-.882,-.017)
cast=(.164,.314,.087,.013,-.179,.219,-.206,-.797,.186)
reel=(-.448,.691,.25,-2.059,.024,1.101,-.514,.335,.16)
suspended=(-.767,.567,.17,-2.238,.174,1.259,-.479,.382,.18)
tip=(.369,.427,.251,-.009,.114,-.194,-.155,-.972,.394)
palm=(.779,.363,.234,1.84,.694,.165,-.023,-.664,.481)
dive=(-.32,.529,.244,-1.353,.103,.155,-.527,-.326,.296)
stretched=(.164,.405,.306,.16,-.201,.174,-.193,-.944,.223)

clips={
    # A basic alternates between a short diagonal cut and a low return.
    # The longer Q curves retain the full shoulder swing.
    'Nick':curve((0,ready),(3,hold),(5,(-.504,.254,.175,-1.84,.628,.91,-.584,.033,.564)),
                 (7,(-.19,.347,.16,-.965,.412,1.14,-.618,-.478,.351)),(9,across),
                 (12,(.765,.454,.211,1.24,-.38,1.11,.138,-.689,.141)),
                 (15,(.836,.393,.201,1.439,-.31,1.289,.233,-.548,.122)),(20,cast),(25,ready)),
    'Rake':curve((0,ready),(3,cast),(5,(.63,.454,.236,1.202,-.364,1.208,.152,-.627,.082)),
                 (7,(.696,.371,.21,1.017,-.317,1.425,.167,-.718,.083)),
                 (9,(.133,.26,.129,.054,.056,1.421,-.268,-.89,.284)),
                 (12,(-.62,.12,.064,-1.104,.558,1.216,-.619,-.344,.574)),
                 (16,backswing),(21,hold),(25,ready)),
    # Reach forward with the chain hand, tuck the knee, set the opposing
    # heel and arrive with the sword already loaded for the next attack.
    'Reel':curve((0,hook),(2,reel),(5,suspended),(8,(-.81,.476,.164,-2.181,.289,1.286,-.592,.247,.346)),
                 (11,(-.53,.563,.361,-1.731,.424,1.118,-.771,-.081,.268)),(13,hold)),
    'Rush':curve((0,hold),(2,backswing),(4,(-.438,.397,.148,-1.177,.277,1.32,-.734,-.312,.387)),
                 (6,across),(8,(.942,.487,.187,1.401,-.308,1.38,.326,-.718,.163)),
                 (12,(1.104,.284,.145,1.84,-.154,1.206,.42,-.557,.205)),(17,cast),(22,ready)),
    'Reply':curve((0,guard),(2,palm),(4,(.961,.244,.208,1.947,.527,1.46,.375,-.603,.598)),
                  (5,(.69,.251,.165,1.491,.296,1.446,.268,-.638,.442)),
                  (7,(.117,.302,.081,.013,.067,1.531,-.168,-.972,.37)),
                  (10,(-1.04,.399,.189,-1.697,-.178,1.079,-.785,.028,.137)),
                  (13,(-1.13,.328,.204,-2.147,.121,.976,-.686,.288,.189)),(17,hold),(20,ready)),
    # Reassemble the blade at the summit, then drive it down with both
    # hands. Contact occurs at 26. The heel and cloak settle separately.
    'Verdict':curve((0,ready),(4,dive),(7,(-.35,.431,.323,-1.013,.891,-.097,-.456,-.427,.555)),
                    (10,(-.179,.08,.19,-.281,1.335,-.097,-.139,-.461,.989)),(13,hung),
                    (18,over),(21,(.128,-.231,.057,-.021,2.302,.112,-.05,-.068,1.2)),
                    (23,snap),(25,(.31,.482,.213,.009,.184,.023,-.005,-.911,.417)),
                    (26,anvil),(29,pressed),(32,pressed),(36,stretched),(41,dive),(47,ready)),
    'Return':curve((0,ready),(2,(.442,.04,.205,.937,.625,.573,-.271,-.652,.512)),
                   (4,(.512,-.386,.079,1.713,.859,.638,-.375,-.43,.767)),
                   (7,(.423,.51,.334,.862,.574,.407,-.317,-.547,.359)),(10,guard),(14,ready)),
    'Thrust':curve((0,ready),(3,backswing),(6,(-.982,.251,.217,-.563,.374,.084,-.694,.226,.397)),
                   (8,(-.713,.372,.16,-.177,.17,.052,-.476,-.368,.476)),
                   (10,tip),(13,tip),(17,cast),(21,hold),(25,ready)),
}
def project_grip(pose,weight):
    turn,grip=pose.bones['Fang']
    axis=turn@Z
    pommel=-axis*.204
    centers=[pose.point('Chest',origin('Arm'+side)) for side in ('R','L')]
    centers[1]-=pommel
    goal=grip.copy()
    for _ in range(10):
        for c in centers:
            ray=goal-c
            if ray.length>.695:
                goal=c+.695*ray.normalized()
    # Both hands share one rigid weapon. Solve the space in which both arm
    # chains can reach their handles before solving the two elbow angles.
    grip=pose.limb('ArmR','BracerR','HandR',grip.lerp(goal,weight),V((-.93,.133,-.457)))
    pose.set('Fang',turn,grip)
    pose.set('HandR',turn@Ry(-pi/2),grip)
    p=pose.bones['HandL'][1].lerp(grip+pommel,weight)
    wrist=pose.limb('ArmL','BracerL','HandL',p,V((.886,.145,-.452)))
    pose.set('HandL',turn@Ry(pi/2),wrist)
    return (grip+pommel-wrist).length


def performance(pose,name,n,t):
    if name not in clips and name not in ('Cut','Reverse','Lift','Counter','Parry','Hook','Awaken'):
        return
    depth=sin(pi*t/n)
    air=0
    sweep=depth
    if name=='Verdict':
        a=max(0,min(1,(t-9)/17))
        air=4*a*(1-a)
        sweep=air
        weight=ease(min((t-4)/8,(43-t)/8))
        if weight>0:
            gap=project_grip(pose,weight)
            if weight==1 and gap>.016:
                raise RuntimeError(f'Two-hand grip missed by {gap} at {t}')
    elif name in ('Reel','Return'):
        air=sin(pi*min(1,t/(11 if name=='Reel' else 7)))**1.5
        hand=pose.bones['HandL'][1]
        point=V((.141,-.95,1.63)) if name=='Reel' else V((.54,-.453,2.127))
        point+=V((.43,.884,-.339))*ease((t-3)/7)
        grip=pose.limb('ArmL','BracerL','HandL',hand.lerp(point,max(.36,depth)),V((.634,.198,-.52)))
        pose.set('HandL',Rz(.046)@Rx(-.52),grip)
    elif name in ('Thrust','Reply','Rush','Rake','Nick'):
        # The free arm drives back past the hip to counterbalance the blade.
        phase=sin(pi*ease(t/n))
        point=V((.68,.388,1.42+.26*cos(pi*t/n)))
        wrist=pose.limb('ArmL','BracerL','HandL',pose.bones['HandL'][1].lerp(point,phase),V((.56,.54,-.717)))
        pose.set('HandL',Rz(.144)@Rx(.289),wrist)
    if name in clips:
        reach={'Verdict':.177,'Thrust':.287,'Reply':.143,'Rush':.267,'Reel':.328}.get(name,.064)
        lead={'Verdict':26,'Reply':7,'Thrust':10,'Reel':11,'Return':7,'Rush':6}.get(name,9)
        shift=ease(min(t/lead,(n-t)/(n-lead)))
        for s,side in [(-1,'R'),(1,'L')]:
            heel=sin(pi*ease(t/lead)) if t<=lead else sin(pi*ease((t-lead)/(n-lead)))
            height=air*(.179 if s==1 else .371)+(.148*heel if s==1 else .039*shift)
            step=-s*(.158+reach*shift) if s==1 else .158+reach*shift*.5
            toe=(.914*air+.41*heel)*(1 if s==1 else -.56)
            pos=pose.limb('Thigh'+side,'Shin'+side,'Foot'+side,
                V((s*(.232+.089*shift),step,.153+height)),V((.317*s,-1,0)))
            pose.set('Foot'+side,Rz((.211+.271*shift)*s)@Rx(toe),pos)
    # Secondary motion trails the chest by progressively more time toward
    # the tip of each strip. It never stretches the bones.
    pulse=.845 if name=='Verdict' else .61 if name in ('Reel','Reply','Rush') else .32
    for j in range(6):
        w=sin(pi*2*(t-.76*j)/n)
        for i in range(3):
            bone=f'Mantle{i}_{j}'
            pose.set(bone,pose.bones[bone][0]@Rx(pulse*(.47*sweep+.21*depth*w))@Ry(.093*(1-i)*w*depth))
    for j in range(5):
        phase=sin(pi*2*(t-.58*j)/n)
        k='Crest'+str(j)
        pose.set(k,pose.bones[k][0]@Rx(phase*depth*pulse*.31+.13*air))
    for i in range(9):
        bend=.22*sin(2*pi*t/n-.38*i)+(.981 if name=='Reel' else .39)*air
        pose.set('Link'+str(i),Rx(bend)@Ry(-.14*cos(t*.416-i*.36)))
    if air>0:
        height={'Verdict':.639,'Reel':.289,'Return':.255}[name]
        for k,(rot,origin_w) in pose.bones.items():
            if k!='Root':pose.bones[k]=(rot,origin_w+Z*air*height)
