"""The spear is led by the hips. The engineer braces against a moving piston."""
from math import sin,cos,tau,pi
from footwork import curve
from bake import at,origin,Rz,Rx,Ry
from model import V,X,Y,Z

keep=(-.192,.21,.122,-.812,.592,-.669,.052,.363,.452,-.516,.465,.212)
wind=(-.837,.18,.19,-1.47,.075,-.647,.565,.511,.241,-.771,.412,.322)
point=(.693,.414,.123,.051,.041,-.111,-.984,.478,.682,.362,.28,.127)
slice=(-.945,.265,.089,-1.821,.233,-.754,.393,.616,.196,-.793,.436,.54)
roll=(1.143,.433,.138,1.237,.072,.135,-.867,.558,.819,.109,.264,.337)
lift=(-.611,-.149,.066,-.171,.21,-.512,.295,1.135,.19,-.926,.673,.384)
letgo=(.635,.376,.098,.047,.118,-.12,-.968,.656,.693,.138,.495,-.388)
trail=(.744,.523,.187,.762,-.466,-.06,-.756,.238,.622,.243,.277,-.334)
tell=(-.512,.343,.142,-2.62,.023,-.631,.202,.253,.023,-1.046,.427,-.015)
whistle=(.233,.095,.044,-1.205,.722,-.749,-.226,.43,.042,-.357,.913,.584)
kneel=(-.476,.72,.412,-1.053,.145,-.613,.129,.428,.12,-.852,-.156,-.189)
jump=(-.597,.712,.154,-2.718,.311,-.69,.258,.316,.376,-.887,.371,.086)
glide=(-.929,.481,.019,-2.056,.437,-.706,.338,.886,.313,-.684,.711,.501)
land=(.695,.712,.342,.221,-.231,-.217,-.876,.159,.721,.426,.235,-.3)
plant=(.054,.497,.315,-.117,1.53,-.351,-.752,.337,.438,-.534,.176,.279)
high=(.357,-.016,-.039,-.1,1.383,-.449,-.269,.988,.555,-.283,1.103,.632)
fenna={
    'Basic':curve((0,keep),(4,wind),(8,point),(9,point),(14,trail),(25,keep)),
    'Reverse':curve((0,keep),(5,slice),(9,point),(13,roll),(17,roll),(25,keep)),
    'Q':curve((0,keep),(4,lift),(6,lift),(9,letgo),(13,trail),(23,keep)),
    'W':curve((0,keep),(4,whistle),(7,tell),(11,tell),(17,keep)),
    'E':curve((0,tell),(5,whistle),(9,whistle),(13,keep)),
    'R':curve((0,keep),(8,whistle),(14,wind),(19,kneel),(22,jump),(27,glide),(30,wind),
        (33,land),(39,land),(45,roll),(57,keep)),
    'Watch':curve((0,keep),(11,whistle),(18,kneel),(28,high),(33,tell),(47,tell),(57,keep)),
    'Dash':curve((0,keep),(3,jump),(8,glide),(12,land),(14,keep)),
    'Art0':curve((0,keep),(4,whistle),(6,whistle),(9,tell),(13,keep)),
    'Art1':curve((0,keep),(6,wind),(10,point),(13,point),(19,keep)),
    'Art2':curve((0,keep),(3,kneel),(8,kneel),(11,tell),(14,keep)),
    'Art3':curve((0,keep),(3,jump),(7,glide),(11,land),(17,keep)),
    'Art4':curve((0,whistle),(4,plant),(9,plant),(11,keep)),
    'Art5':curve((0,keep),(6,high),(10,plant),(13,tell),(22,keep)),
    'Work0':curve((0,keep),(14,kneel),(31,kneel),(43,tell),(55,tell),(60,keep)),
    'Work1':curve((0,keep),(13,whistle),(22,tell),(39,whistle),(50,whistle),(60,keep)),
    'Work2':curve((0,keep),(12,plant),(23,slice),(31,point),(44,high),(60,keep)),
    'Pose':curve((0,keep),(17,kneel),(48,whistle),(66,high),(81,tell),(95,keep))}

mill=(.211,.123,.092,-.302,.48,-.581,-.455,.361,.609,-.217,.37,.79)
lock=(-.464,.162,.148,-.263,.717,-.677,-.242,.587,.069,-.574,.618,.039)
line=(.557,.324,.171,.033,.005,-.133,-.914,.526,.445,-.391,.357,.438)
recoil=(.087,-.138,.118,-.011,.396,-.432,-.626,.79,.69,.008,.481,.219)
up=(-.294,-.093,.018,-.628,1.213,-.637,-.115,.992,.436,-.291,.681,1.13)
hammer=(-.21,.734,.424,-.349,-.826,-.557,-.621,.016,.202,-.787,.038,-.27)
crank=(-.694,.394,.262,-.284,-.15,-.659,-.094,.324,.19,-.448,.93,.256)
setbolt=(.117,.612,.362,.031,-.23,-.241,-.711,.179,.346,-.611,.236,-.146)
valve=(-.509,.083,.176,-1.133,.263,-.671,-.212,.261,.248,-.459,.379,1.227)
wide=(.386,.067,.134,-1.593,.121,-.933,-.059,.417,.86,.265,.581,.271)
pull=(.357,.436,.253,.241,.791,-.676,-.235,.598,.438,-.148,.866,.043)
push=(.565,.422,.206,.149,.153,-.261,-.935,.46,.484,-.637,.431,.052)
brandish=(.281,-.139,.014,-.268,1.343,-.533,-.294,1.31,.598,.022,.441,.37)
run=(-.283,.571,.214,-2.145,-.13,-.752,.29,.315,.479,-.535,.487,.391)
tamo={
    'Basic':curve((0,mill),(5,lock),(8,line),(9,line),(12,recoil),(17,lock),(25,mill)),
    'Reverse':curve((0,mill),(4,pull),(9,push),(13,recoil),(16,wide),(25,mill)),
    'Q':curve((0,mill),(4,lock),(8,line),(10,recoil),(13,recoil),(23,mill)),
    'W':curve((0,mill),(5,crank),(10,hammer),(13,crank),(16,setbolt),(21,setbolt),(27,mill)),
    'E':curve((0,mill),(4,pull),(10,push),(14,lock),(20,mill)),
    'R':curve((0,mill),(6,pull),(11,crank),(16,setbolt),(20,pull),(23,brandish),
        (27,push),(31,recoil),(39,lock),(47,mill)),
    'Dash':curve((0,mill),(4,run),(9,run),(12,push),(14,mill)),
    'Art0':curve((0,mill),(4,up),(8,push),(10,recoil),(15,line),(21,mill)),
    'Art1':curve((0,mill),(4,pull),(11,line),(14,line),(17,lock),(23,mill)),
    'Art2':curve((0,mill),(4,crank),(8,hammer),(13,setbolt),(21,mill)),
    'Art3':curve((0,mill),(5,setbolt),(9,lock),(13,wide),(18,wide),(28,mill)),
    'Art4':curve((0,mill),(7,valve),(13,pull),(18,valve),(23,pull),(30,wide),(33,recoil),(40,mill)),
    'Art5':curve((0,push),(4,up),(8,valve),(12,mill)),
    'Work0':curve((0,mill),(13,valve),(24,crank),(32,setbolt),(39,pull),(51,up),(60,mill)),
    'Work1':curve((0,mill),(12,crank),(22,hammer),(30,crank),(37,hammer),(48,setbolt),(60,mill)),
    'Work2':curve((0,mill),(13,valve),(24,lock),(35,brandish),(44,push),(55,line),(60,mill)),
    'Pose':curve((0,mill),(17,crank),(27,hammer),(43,wide),(62,brandish),(75,lock),(95,mill))}

def follow(pose,hero,name,t,n):
    if hero=='Fenna':
        r,_=pose.bones['WeaponR']
        for j in range(3):
            bend=.095*sin(t*tau/n-j*.62)
            if name in ('R','Run','Q','Dash','Art3'):bend*=3.1
            pose.set('Sprig'+str(j),r@Rx(bend)@Ry(-bend*.76))
    if hero=='Tamo':
        r,p=pose.bones['WeaponR']
        kick={'Basic':9,'Reverse':9,'Q':8,'Art0':8,'Art1':14,'R':27}.get(name,-10)
        strength=max(0,1-abs(t-kick-2)/2.8)
        pose.set('Piston',r@Rz(strength*.419),p-r@Z*(strength*.172))
        turn=4 if name in ('Run','R','Art4','Work1') else 1
        pose.set('Boiler',pose.bones['Chest'][0]@Ry(t*tau*turn/n))
