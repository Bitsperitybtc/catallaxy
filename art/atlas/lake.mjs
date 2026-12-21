// The surveyor's bottle. The two charts have the same metres as the lake.
// The edition for the field has no lettering, so all signs can be interactive.
import { readFileSync, writeFileSync } from 'node:fs'
const [src,target,edition]=process.argv.slice(2)
const {Land,Piers,Icons}=JSON.parse(readFileSync(src,'utf8'))
const book=edition==='paper'
const {abs,sin,cos,hypot,floor,max,min,PI}=Math
const TAU=2*PI
let seed=71313
const rand=()=>{seed=(Math.imul(seed,1664525)+1013904223)>>>0;return seed/4294967296}
const r=(a,b)=>a+(b-a)*rand(),f=n=>Math.round(n*100)/100
const pick=items=>items[floor(rand()*items.length)]
const ink='#102536',coal='#122035',depth='#1a3e4d',green='#4bb2a0',jade='#b0ffcd',brass='#cd9050'
const bright='#ffe8a6',pearl='#fff6d8',rose='#ff9577',blue='#464876',teal='#4d8585'
let svg='<svg xmlns="http://www.w3.org/2000/svg" width="2760" height="2352" viewBox="-115 -104 230 196" stroke-linecap="round" stroke-linejoin="round">'
const group=(x=0,y=0,scale=1,yaw=0,a=1)=>svg+='<g opacity="'+f(a)+'" transform="translate('+f(x)+' '+f(y)+') rotate('+f(yaw)+') scale('+f(scale)+')">'
const end=()=>svg+='</g>'
const path=(d,c='none',e='none',w=.18,a=1)=>svg+='<path d="'+d+'" opacity="'+f(a)+'" fill="'+c+'" stroke="'+e+'" stroke-width="'+f(w)+'"/>'
const line=(d,e,w=.18,a=1)=>path(d,'none',e,w,a)
const dot=(x,y,n,c,e='none',w=.18,a=1)=>svg+='<circle cx="'+f(x)+'" cy="'+f(y)+'" r="'+f(n)+'" stroke="'+e+'" stroke-width="'+f(w)+'" fill="'+c+'" opacity="'+f(a)+'"/>'
const at=(x,y)=>f(x)+' '+f(y)
const pt=q=>at(...q)
function label(x,y,t,size,c=pearl,weight=400,spacing=0,font='Lato',edge=0){
    const tag='<text text-anchor="middle" x="'+x+'" y="'+y+'" font-size="'+size+'" letter-spacing="'+spacing+'" font-family="'+font+'" font-weight="'+weight+'"'
    if(edge)svg+=tag+' fill="'+ink+'" stroke="'+ink+'" stroke-width="'+edge+'">'+t+'</text>'
    svg+=tag+' fill="'+c+'">'+t+'</text>'
}
function gradient(k,a,radial=false){
    const t=radial?'radialGradient':'linearGradient'
    svg+='<'+t+' id="'+k+'" '+(radial?'':'x2=".3" y2="1"')+'>'
    a.forEach((v,i)=>svg+='<stop offset="'+f(i/(a.length-1))+'" stop-color="'+v.slice(0,7)+'" stop-opacity="'+(v.slice(7)||1)+'"/>')
    svg+='</'+t+'>'
}
svg+='<defs>'
gradient('sea',['#1d646c','#194359','#142e45','#0d192e'],true)
gradient('sun',['#ffd888.55','#ce9060.16','#ce90600'],true)
gradient('pearl',['#fffde4','#feb993','#c67aae','#74548e'])
gradient('shine',['#96f5dd.49','#5bb5ac.19','#519bb300'],true)
gradient('body',['#427592','#70cacb','#bdebc8','#fff5b9','#d77954'])
gradient('scale',['#315374','#4e909c','#9ee1c2'])
gradient('eye',['#ffea99','#fa9440','#c45c36'])
gradient('leaves',['#8abf8d','#1b877d','#1a5061'])
gradient('fin',['#e67361','#f8ac75','#ffdd8d','#ffba7d','#bf5d52'])
gradient('glass',['#ffe6b5','#d89757','#765154'])
svg+='</defs>'
path('M-115-104H115V92H-115Z','url(#sea)')
group(0,-6,1,0,.26)
for(const n of [35,37,48,59,68,72,73,92,102,116]){
    dot(0,0,n,'none',green,.14)
    for(let i=0;i<96;i++){
        group(0,0,1,i*3.75)
        line('M0 '+n+'v'+(i%8?-.66:-2.2),i%8===0?bright:green,.18)
        end()
    }
}
for(let i=0;i<16;i++){
    group(0,0,1,i*22.5)
    line('M0 0V139',teal,.24)
    end()
}
end()
// The catchment lines in the darkest parts of the drawing.
for(let i=0;i<165;i++){
    const x=r(-119,114),y=r(-103,92)
    group(x,y,r(.31,1.71),r(-47,47),r(.09,.31))
    for(let j=0;j<3;j++)
        line('M0 '+j*.61+'q4 -3 8 0t9 .5q2 -.9 2 -1.32',teal,.15)
    end()
}
for(let i=0;i<1860;i++){
    const x=r(-114,114),y=r(-104,92)
    const n=i%17===2?r(.23,.75):r(.04,.25)
    dot(x,y,n,n>.18?ink:pick([teal,bright,jade]),n>.18?green:'none',.11,r(.1,.65))
}
for(const {a,r:n} of Land)dot(...a,n+6,'url(#shine)','none',0,.64)

// Each brush is linear in radius, so the two ends of the bed can be surveyed precisely.
function bed(p,stroke,c){
    const {a:[x,y],b:[u,v]}=p,D=hypot(u-x,v-y)
    const n=p.r+stroke,m=p.s+stroke
    if(n<=0||m<=0)return
    if(D<.001){dot(x,y,n,c);return}
    const A=(u-x)/D,B=(v-y)/D
    const l=at(x-B*n,y+A*n),q=at(u-B*m,v+A*m)
    path('M'+l+'L'+q+' '+at(u+B*m,v-A*m)+' '+at(x+B*n,y-A*n)+'Z',c)
    dot(x,y,n,c);dot(u,v,m,c)
}
const rock=Land.filter(p=>!p.w)
for(const [w,c,dy] of [[4.5,'#347780',.7],[4.32,'#1c5162',.7],[2.5,'#70a6a0',1.22],[2.3,'#28556a',1.22],[1.16,ink,1.4],[.88,'#986647',1.39],[.83,ink,0],[.44,'#e1bd79',0],[.18,'#8a6854',0],[0,'#e7d09b',0],[-.42,'#809a82',0],[-.56,'#b0c3a2',0],[-1.35,'#c9ce9d',0]]){
    group(0,dy)
    for(const p of rock)bed(p,w,c)
    end()
}
// A broken copper vein marks the floodable parts of the level.
for(const p of Land.filter(p=>p.w)){
    const c=p.w===4?'#a16a6b':p.w===2?'#4c8692':'#438277'
    bed(p,.37,ink);bed(p,.23,c)
    const d=hypot(p.b[0]-p.a[0],p.b[1]-p.a[1])
    if(d===0){
        dot(...p.a,p.r,'none',bright,.2)
        dot(...p.a,p.r-.96,'none',jade,.23)
    }else{
        const nx=(p.b[0]-p.a[0])/d,ny=(p.b[1]-p.a[1])/d
        for(let i=0;i<d;i+=1.36){
            const x=p.a[0]+nx*i,y=p.a[1]+ny*i,n=(p.r+(p.s-p.r)*(i/d))*.87
            line('M'+at(x-ny*n,y+nx*n)+'L'+at(x+ny*n,y-nx*n),bright,.24,.89)
        }
    }
}
for(const p of rock.filter(p=>hypot(p.a[0]-p.b[0],p.a[1]-p.b[1])>3)){
    const n=hypot(p.a[0]-p.b[0],p.a[1]-p.b[1])
    for(let i=0;i<n;i+=.87){
        const x=p.a[0]+(p.b[0]-p.a[0])*i/n,y=p.a[1]+(p.b[1]-p.a[1])*i/n
        dot(x,y,i%2<1?.26:.15,'#855a4e','none',0,.47)
    }
}
function roseWindow(ctr,n,rim,inner,pane,count=12){
    group(...ctr,n)
    dot(0,0,1,ink,bright,.022)
    dot(0,0,.974,rim,ink,.02)
    dot(0,0,.866,inner,bright,.014)
    for(let i=0;i<count;i++){
        group(0,0,1,i*360/count)
        path('M0 -.14Q-.32 -.56 0 -.84Q.32 -.56 0 -.14Z',pane,ink,.017)
        path('M0 -.38L-.07 -.61 0 -.77 .07 -.61Z',rim)
        line('M0 -.14V-.81',bright,.011)
        path('M0 -.92l.037 -.028 -.037 -.031 -.037 .031Z',bright)
        end()
    }
    dot(0,0,.43,'none',bright,.011)
    dot(0,0,.31,ink,bright,.012)
    dot(0,0,.26,inner,bright,.016)
    end()
}
roseWindow([0,-65],16.48,'#d7986d','#393b6a','#7f6a98',16)
roseWindow(Icons[3],12.8,'#558174','#b2d487','#589f8a')
roseWindow(Icons[4],12.8,'#5385a5','#c6dfd0','#568db8')
for(const [a,n] of [[[0,-29],6.4],[[0,16.3],6.1],[[-1.72,47.51],5.86],[[-.04,80.8],3.7],[[24,36],6]]){
    dot(...a,n,'none',brass,.24)
    dot(...a,n-.52,'none',pearl,.23)
    dot(...a,n*.61,'none',teal,.13)
}
for(const p of Piers){
    dot(...p.p,p.r+.19,ink)
    dot(...p.p,p.r,brass,bright,.14)
    dot(...p.p,p.r*.63,depth)
}
function lily(x,y,s,yaw){
    group(x,y,s,yaw)
    dot(0,1.4,5.64,ink,'none',0,.41)
    for(let i=0;i<7;i++){
        group(0,0,1,i*360/7)
        path('M0 0Q-4 -3 0 -7Q4 -3 0 0Z','url(#leaves)',ink,.21)
        line('M0 0v-6',jade,.13,.69);end()
    }
    for(let i=0;i<14;i++){
        group(0,0,i<7?1:.7,i*180/7+(i%7)*180/7)
        path('M0 0C-2 0 -2 -1.82 0 -5C2 -1.82 2 0 0 0Z','url(#pearl)',ink,.18)
        line('M0 0L0 -4.11',pearl,.24);end()
    }
    dot(0,0,1.22,brass,bright,.32)
    dot(0,0,.64,bright)
    end()
}
for(const [x,y,n] of [[-60,61,1.7],[-48,48,.67],[-44,55,1.12],[-54,72,.72],[45,33,.93],[38,41,.63],[-47,-20,.8],[-44,-26,.43],[-40,-22,.38],[-20,4,.48],[18,-13,.66],[29,-42,.6],[-10,66,.42]]){
    dot(x,y,n*15,'url(#shine)')
    lily(x,y,n,r(0,90))
}
for(let i=0;i<17;i++){
    const x=-29.5+r(-1.3,1),y=43.04
    group(x,y,r(.41,1),-44)
    line('M0 -3v6',pick([jade,pearl,teal]),r(.08,.38))
    end()
}
// Iria on the margin of the old miller's chart, head to the left.
function carp(x,y,s,a){
    group(x,y,s,a)
    dot(0,0,29,'url(#shine)')
    path('M7 3C14 -2 22 -21 34 -12C25 -10 25 -4 17 2C26 1 32 .3 35 13Q28 8 21 9Q13 10 7 3Z','url(#fin)',ink,.9)
    for(let i=0;i<5;i++){
        line('M9 3Q19 -7 '+at(28,r(-13,-8)),bright,.28)
        line('M11 3Q19 3 '+at(31,r(5,9)),rose,.28)
    }
    path('M-16 -4Q-16 -16 2 -17Q0 -13 8 -11L13 -12L10 -5Z','url(#fin)',ink,.68)
    path('M-22 1Q-22 -8 -9 -10Q0 -12 8 -4Q11 0 15 1.8Q8 10 -6 11Q-17 11 -22 1Z','url(#body)',ink,.89)
    path('M-12 -7Q-5 -2 -12 6Q-10 6 -6 5Q-4 -1 -9 -8Z',blue,ink,.38)
    for(let i=0;i<4;i++)for(let j=0;j<5;j++){
        const xx=-6+j*3.23+(i%2)*1.45,yy=-6+i*3.35+j*j*.27
        if(yy>6 || (i===0&&j>=3))continue
        group(xx,yy,1,4+j*4)
        path('M0 -1.88Q4.41 -.14 0 1.77Q1 0 0 -1.88Z','url(#scale)',ink,.25)
        line('M1.12 -1.11Q2.62 0 1.13 1',bright,.23)
        end()
    }
    path('M-8 3Q-7 12 7 16Q5 7 -8 3Z','url(#fin)',ink,.67)
    line('M-7 4L4 13M-7 4L-1 12M-7 4L3 9',bright,.36)
    line('M-10 -7Q-4 0 -10 6',bright,.6)
    dot(-16.5,-2,2.52,ink,bright,.46)
    dot(-16.37,-2,1.9,'url(#eye)')
    dot(-16.82,-2,1.22,ink)
    dot(-17.23,-2.62,.47,pearl)
    path('M-21 1Q-23 -1 -24 1Q-20 1.3 -21 4Q-20 3 -18 3Z',rose,ink,.38)
    for(const [d,c,w] of [['M-22 1C-35 3 -26 19 -11 17S4 26 -6 25',brass,1.25],['M-22 1C-35 3 -26 19 -11 17S4 26 -6 25',bright,.48],['M-21 1Q-25 13 -4 15Q4 16 6 22',bright,.56],['M-22 0Q-31 -5 -25 -12Q-22 -15 -19 -12',brass,.66]]){
        line(d,c,w)
    }
    dot(-19,-12,1.18,pearl,brass,.33)
    dot(-6,25,.92,pearl,brass,.32)
    dot(6,22,.86,pearl,brass,.37)
    end()
}
carp(68,-55,1.04,-24)
function fry(x,y,n,a){
    group(x,y,n,a)
    path('M-3 0Q-1 -2 2 0L3 -1V1L2 0Q-1 2 -3 0',pick([bright,jade,pearl]),ink,.18)
    dot(-1.7,-.14,.28,ink);end()
}
for(let i=0;i<18;i++){
    const t=i*.13
    fry(65+24*sin(t)+r(-4,4),11+54*cos(t)+r(-4,4),r(.34,1.26),-t*180/PI+170)
}
for(let i=0;i<9;i++)fry(r(-90,-67),r(-30,-18),r(.32,.89),r(-22,38))
for(let i=0;i<6;i++)fry(r(-37,-28),r(19,26),r(.3,.66),r(153,190))
// Engraved inner collar
for(const [a,w,c] of [[1.38,.55,teal],[2.25,.25,brass],[3.67,.16,brass]]){
    const l=115-a,b=92-a,t=-104+a
    line('M'+at(7-l,b)+'H'+(l-7)+'Q'+at(l-6,b-6)+' '+at(l,b-7)+'V'+(t+7)+'Q'+at(l-6,t+6)+' '+at(l-7,t)+'H'+(7-l)+'Q'+at(6-l,t+6)+' '+at(-l,t+7)+'V'+(b-7)+'Q'+at(6-l,b-6)+' '+at(7-l,b)+'Z',c,w)
}
for(const x of [-109,109])for(const y of [-98,86]){
    group(x,y,.76,45)
    path('M-3.1 -3.1H3.1V3.1H-3.1Z',ink,bright,.38)
    dot(0,0,1.91,green,brass,.35)
    dot(-.58,-.58,.81,pearl)
    end()
}
function glint(x,y,n){
    group(x,y,n)
    path('M0 -2Q.25 0 1.48 0Q0 .17 0 2Q-.17 0 -1.48 0Q0 -.12 0 -2',bright,'none',0,.86)
    end()
}
for(const [x,y,n] of [[-60,48,.77],[65,-79,1.2],[32,-45,.99],[-92,-47,1.8],[-87,-44,.67],[74,71,1.13],[90,30,.8],[-23,58,.72],[-30,-63,.7],[-31,-58,.48],[-35,-32,1.2],[34,42,.61],[91,-37,.71]])glint(x,y,n)
if(book){
    dot(-64,-77,28,'url(#sun)','none',0,.19)
    label(-64,-87,'GLOCKENAUEN   ·   TIEFE',3.31,bright,700,.57)
    label(-64,-73,'Der hängende See',7.46,pearl,700,0,'DejaVu Serif',.48)
    line('M-94 -67H-68M-60 -67H-34',brass,.25)
    glint(-64,-67,1.85)
    label(-64,-58,'Die alte Wasserkarte der Müller',3.52,jade)
    function name(x,y,text,a,b,side=1,n=3.82){
        const w=text.length*n*.258
        const conn=side*(w+1.6)+x
        line('M'+at(conn,y)+'H'+f(a*.84+conn*.16)+'L'+at(a,b),ink,.78)
        line('M'+at(conn,y)+'H'+f(a*.84+conn*.16)+'L'+at(a,b),bright,.24)
        dot(a,b,.8,bright,ink,.29)
        label(x,y+n*.332,text,n,pearl,700,.08,'Lato',1.12)
    }
    name(-27,-92,'Überlauf',1,-91.5)
    name(-47,-39,'Glockengewölbe',-10.99,-55)
    name(33,-31.6,'Flutwarte',0,-29,-1,3.54)
    name(-77,-5,'Lilienkammer',-33,-6)
    name(76,-5,'Porzellankammer',33,-6,-1)
    name(-66,25,'Wasserfall',-29.5,43.04)
    name(51,58,'Umgekehrter Garten',-1.72,47.51,-1)
    name(-35,80,'Schrägschacht',.04,83.17)
    label(51,78,'Weg unter Wasser',3.22,jade)
    for(let i=0;i<8;i++)line('M'+(21+i*1.52)+' 75v4',bright,.43)
    label(80,78,'10 m',3.22,jade)
    line('M87 75v3h10v-3M92 76v2',bright,.47)
    label(0,-65,'Iria',4.31,bright,700,.18,'DejaVu Serif',1.12)
}
writeFileSync(target,svg+'</svg>')
