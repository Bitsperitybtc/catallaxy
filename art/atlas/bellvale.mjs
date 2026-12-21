// The unlettered plate goes in the normal in-game map. The larger annotated
// engraving uses the same survey. Run art/atlas/print.sh from the repository root.
import {readFileSync,writeFileSync} from "node:fs";
const [src,target,edition]=process.argv.slice(2);
const map=JSON.parse(readFileSync(src,"utf8"));
let seed=270493;
const rng=()=>{seed=(Math.imul(seed,1664525)+1013904223)>>>0;return seed/4294967296};
const r=(a,b)=>a+(b-a)*rng(),pick=a=>a[Math.floor(rng()*a.length)],f=x=>Math.round(x*100)/100;
const {sin,cos,hypot,abs,min,max}=Math;
const xy=p=>f(p.X)+" "+f(p.Y),point=(x,y)=>({X:x,Y:y});
const curve=pts=>"M"+pts.map(xy).join("L");
const paths=map.roads.map(road=>[curve(road.Points),road.Width]);
const sea="#1e585d",deep="#102e3b",brown="#734932",coal="#332e2a",bronze="#865a36",fern="#3c6853";
const parchment="#f9de9d",gold="#f2bc61",white="#fff3cd",pale="#dce8b6";
let plate="";
function brush(s){plate+=s}
function path(d,fill,outline="none",w=.16,a=1){
    brush('<path d="'+d+'" fill="'+fill+'" stroke="'+outline+'" stroke-width="'+f(w)+'" stroke-opacity="'+f(a)+'" fill-opacity="'+f(a)+'"/>');
}
function pen(d,c,w,a=1){path(d,"none",c,w,a)}
function oval(x,y,u,v,c,border="none",w=.16,a=1){
    brush('<ellipse cx="'+f(x)+'" cy="'+f(y)+'" rx="'+f(u)+'" ry="'+f(v)+'" fill="'+c+'" stroke="'+border+'" stroke-width="'+w+'" stroke-opacity="'+f(a)+'" fill-opacity="'+f(a)+'"/>');
}
function dot(x,y,u,c,b="none",w=.16,a=1){oval(x,y,u,u,c,b,w,a)}
function rect(x,y,u,v,c,b="none",w=.16){
    brush('<rect x="'+f(x)+'" y="'+f(y)+'" width="'+f(u)+'" height="'+f(v)+'" fill="'+c+'" stroke="'+b+'" stroke-width="'+w+'"/>');
}
function frame(x=0,y=0,s=1,yaw=0) {brush('<g transform="translate('+f(x)+' '+f(y)+') rotate('+f(yaw)+') scale('+f(s)+')">')}
function pop(){brush('</g>')}
function gradient(id,colors,radial=false){
    const tag=radial?"radialGradient":"linearGradient";
    brush("<"+tag+' id="'+id+'" '+(radial?'cx="50%" cy="50%" r="50%"':'x2="22%" y2="100%"')+'>');
    colors.forEach((v,i)=>brush('<stop offset="'+f(i/(colors.length-1))+'" stop-color="'+v.slice(0,7)+'" stop-opacity="'+(v.slice(7)||1)+'"/>'));
    brush("</"+tag+">");
}
const rim=map.land.flatMap((p,i)=>p.X===170&&p.Y<0?[p,point(188,-11),point(188,41)]:[p]);
const land=curve(rim)+"Z";
const wall=curve(map.walls)+"Z";
const book=edition==="paper";
brush('<svg xmlns="http://www.w3.org/2000/svg" width="2560" height="1792" viewBox="-140 -116 320 224" stroke-linecap="round" stroke-linejoin="round"><defs>');
gradient("sea",["#101e2b","#184753","#336964","#174c57"]);
gradient("valley",["#639182","#a3af74","#c6bd73","#a6ac62","#5e8974"]);
gradient("haze",["#edeac2.82","#f1ebb40"],true);
gradient("reed",["#adbb68","#85ae73","#5289780"],true);
gradient("apple",["#ecd073","#e7ae6d.68","#e7ae6d0"],true);
gradient("fern",["#c7ce79","#8caf67","#76a6670"],true);
gradient("hill",["#77aaa2","#609694","#1648600"],true);
gradient("shadow",["#102633.72","#1026330"],true);
gradient("paper",["#c9b57d","#e9ce8a","#ffe8ad","#b29767"]);
brush('<clipPath id="shore"><path d="'+land+'"/></clipPath></defs>');
rect(-142,-118,324,228,"url(#sea)");
for(let i=0;i<2480;i++){
    const x=r(-141,181),y=r(-120,110);
    pen("M"+f(x)+" "+f(y)+"q1.5 -.55 "+f(r(1.7,5.5))+" 0",pick(["#74c7ae","#f0e2b5","#0e2b39"]),r(.09,.24),r(.09,.34))
}
for (const [w,c,a] of [[11,"#133748",.36],[9,"#66c5b6",.28],[7,"#27515a",.51],[6.36,"#60afa1",.62],[3.5,"#84c9a7",.72],[2,"#f8eabd",.84],[1.1,bronze,.93]]){
    pen(land,c,w,a);
}
path(land,"url(#valley)");
brush('<g clip-path="url(#shore)">');
oval(-89,13,91,108,"url(#apple)");
oval(9,-73,142,62,"url(#hill)");
oval(87,-5,96,63,"url(#fern)");
oval(5,68,124,57,"url(#reed)");
for(let j=0;j<390;j++){
    const x=r(-124,169),y=r(-103,86),a=r(1,11);
    oval(x,y,a,.57*a,rng()<.5?"url(#haze)":"url(#shadow)","none",0,r(.08,.29));
}
for(let j=0;j<4000;j++){
    const x=r(-130,170),y=r(-115,92),w=r(.33,2);
    pen("M"+f(x)+" "+f(y)+"l"+f(w)+" "+f(-w*.26),pick(["#385447","#f3df8a","#926e39",white]),r(.08,.22),r(.12,.48));
}
pen(land,"#224133",4.4,.15);pen(land,"#d1b966",1.3,.57);
pop();
function edge(x,y,pts){
    let inside=false;
    for(let i=0,j=pts.length-1;i<pts.length;j=i++){
        const a=pts[i],b=pts[j];
        if((a.Y>y)!=(b.Y>y) && x<(b.X-a.X)*(y-a.Y)/(b.Y-a.Y)+a.X)inside=!inside;
    } return inside;
}
function crag(x,y,s){
    frame(x,y,s);
    oval(1,.13,7.6,2.1,"url(#shadow)");
    path("M-6 .38L-4.1-2.7L-3.4-3.07L-1-8L.59-9.14L1.86-6.1L3.23-5.67L5.88 .31L3.4-.42L1 .45L-1-.29Z","#61746b",deep,.22);
    path("M-5.46-.02L-3.48-2.8L-1.08-7.73L.43-8.91L-.46-6.47L.09-5.46L-1.47-3.44L-2.34-1.32L-2.14-3.54Z","#bcad80");
    path("M.43-8.91L1.24-4.85L.67-5.65L.64-2.93L2.67-.63L2.01-3.11L4.41-.56L3.11-4.96L1.57-5.98Z","#314e52");
    path("M-2.4-5.02L-.99-7.92L.51-9L1.67-6.22L.81-6.65L.48-7.26L-.18-6.27L-.41-6.73Z",pale);
    for(let j=0;j<4;j++)pen("M"+f(.4*j+1.6)+" "+f(j*.47-4.88)+"l1.04 1.94",deep,.12,.8);
    pen("M-5-.2L-2.75-2.3L-2.7-1.07",bronze,.13);
    pop();
}
function stem(x,y,s,kind){
    const fir=kind===2;
    const c=kind===0?pick([["#436843","#819347","#d1c552"],["#466846","#719456","#adba63"],["#3a5842","#768a44","#c0c36d"]]):
        kind===1?pick([["#7b5541","#c97a56","#f6c288"],["#9c674b","#db936c","#ffeeaa"]]):
        kind===3?["#2d4d40","#3e6e44","#9bb952"]:["#193b3c","#366350","#75956c"];
    frame(x,y,s);
    oval(.22,.2,2,.75,"url(#shadow)");
    pen("M0 .19V-1.52",brown,.29);
    if(fir){
        path("M-1.54-.57L-.84-1.78L-1.34-1.54L-.4-3.07L-.75-3L-.05-5.21L.84-2.7L.52-2.86L1.29-1.56L.75-1.74L1.66-.72L.06-.27Z",c[0],deep,.14);
        path("M-1.36-.69L-.61-1.73L-1.12-1.72L-.13-3.26L-.55-3.2L-.03-4.86L.27-3.15L.13-2.96L.65-1.73L.05-1.95L.31-.53Z",c[1]);
        pen("M-.61-1.21L-.21-1.76M-.81-1.97L-.25-2.78M-.47-3.18L-.13-4.31",c[2],.2);
    }else{
        path("M-1.59-1.09Q-2.33-1.63-1.46-2.46Q-1.28-3.72-.11-3.5Q.65-3.88 1.08-2.87Q2-2.38 1.41-1.72Q2.27-1.1 .8-.9Q.12-.19-1.59-1.09Z",c[0],deep,.19);
        dot(.53,-2.14,.91,c[1]);dot(-.56,-1.89,.89,c[1]);dot(-.41,-2.79,.65,c[1]);
        pen("M-1.47-1.97Q-1.43-2.55-.9-2.49Q-.86-3.43-.02-3.19",c[2],.31);
        dot(-.35,-1.68,.22,c[2]);dot(.68,-2.39,.18,c[2]);
    }
    pop();
}
// The closed ridges sit beyond the walking contour, with breathing
// room above the aqueduct. Keep the trade road through the forest open.
for(let row=-114;row<85;row+=6){
    for(let col=-144;col<181;col+=6.6){
        let x=col+r(-1.6,1.6),y=row+r(-1.9,1.9);
        if(edge(x,y,rim)||y>38+.25*abs(x) || x>145&&y>-27)continue;
        if(y<-56 && x>-117 && x<114 || x<-107&&y<20)crag(x,y,r(.8,2.28));
        else stem(x,y,r(1.3,1.95),2);
    }
}
function nearWay(x,y){
    for(const road of map.roads){
        let a=road.Points[0];
        for(let i=1;i<road.Points.length;i++){
            const b=road.Points[i],vx=b.X-a.X,vy=b.Y-a.Y;
            if(min(a.X,b.X)-4<x&&max(a.X,b.X)+4>x&&min(a.Y,b.Y)-4<y&&max(a.Y,b.Y)+4>y){
                const u=min(1,max(0,((x-a.X)*vx+(y-a.Y)*vy)/(vx*vx+vy*vy)));
                if(hypot(a.X+u*vx-x,a.Y+u*vy-y)<road.Width+1.96)return true;
            }
            a=b;
        }
    }
    return map.pins.some(p=>hypot(p.At.X-x,p.At.Y-y)<4.4);
}
brush('<g clip-path="url(#shore)">');
for(let y=-103;y<95;y+=3){
    for(let x=-129;x<173;x+=3.2){
        const u=x+r(-1.6,1.6),v=y+r(-1.52,1.52);
        if(!edge(u,v,rim)||abs(u)<33&&abs(v)<34 ||nearWay(u,v))continue;
        if(rng()>.27-.24*sin(u*.07+v*.11)+.16*sin(v*.43-u*.095)+.1*cos(u*.14))continue;
        if((u<-48&&v>-60&&v<45)||v<-56||u>95||y<30){
            stem(u,v,r(.59,1.24),u<-43&&v>-52&&v<48?(rng()<.66?1:0):v<-38?2:rng()<.41?0:3);
        }else{
            frame(u,v,r(.46,1.3));
            pen("M-.75 .1l-.5-2.8M.2 .07l.17-3.32M.65-.1l1.07-1.6",fern,.22);
            pen("M-.15-.17l-.42-1.86M.32-.09l.31-2.26",parchment,.26);
            dot(.54,-3.18,.44,bronze); pop();
        }
    }
}
for(const [x,y,a] of [[-94,5,-12],[-82,18,8],[-79,9,13],[-73,27,19],[-49,-24,-14],[-91,-18,-9],[83,18,6],[66,12,-2],[92,-27,-12]]){
    frame(x,y,1,a);
    rect(-6,-3.2,12,6.4,"#c1a05b","#977947",.27);
    for(let j=0;j<12;j++)pen("M"+f(j-5.62)+" -2.83l.13 5.76",pick([gold,parchment,"#d1ba7a"]),.5);
    pop();
}
path(wall,"#bfa575",brown,.43);
for(let i=0;i<200;i++){
    const a=point(r(-29,28),r(-25,25));
    if(edge(a.X,a.Y,map.walls))pen("M"+xy(a)+"h"+f(r(.5,2.7)),pick([brown,white]),.23,r(.11,.34));
}
// Water is engraved beneath the actual bridge decks.
function river(offset,radius,scale){
    const l=dir=>map.water.map(b=>point(b.stage[offset]+dir*scale*b.stage[radius],b.z))
    return curve(l(-1).concat(l(1).reverse()))+"Z";
}
function inlets(c,stroke,w){
    for(const shape of map.pools) path(curve(shape)+"Z",c,stroke,w);
    for(const [x,y] of [["X","Y"],["Z","W"]]) path(river(x,y,1),c,stroke,w);
}
inlets(sea,"#9f8645",1.94);inlets("#3e8983","#d7ce88",.96);
inlets("#367572","#64ada1",.43);
for(const [x,y] of [["X","Y"],["Z","W"]])path(river(x,y,.38),"#2b5b69","none",0,.66);
path(curve(map.islet)+"Z","#95a86a",parchment,.49);
for(const [d,w,c] of [["M129 -94V110",6.1,"#1f3940"]]){
    pen(d,"#50462f",w+1.92,.74);pen(d,"#dcc781",w+1.2);pen(d,c,w+.35);
    pen(d,"#53a29b",w*.77,.68);pen(d,"#27627a",w*.45,.68);
}
for (const [d,w] of paths){
    pen(d,"#745332",w*1.6+.67,.57);
}
for (const [d,w] of paths){
    pen(d,"#efd08b",w*1.57+.23);pen(d,"#ffe7aa",w*.77,.82);
}
pen(curve([map.tie.A,map.tie.B,point(183,22)]),"#d5bb78",2.3);
for(const p of map.piers){
    const d=curve([p.Start,p.End]);
    pen(d,brown,p.HalfWidth*1.91);pen(d,"#a87842",p.HalfWidth*1.57);
    brush('<path d="'+d+'" stroke="'+parchment+'" stroke-width="'+f(p.HalfWidth*1.32)+'" stroke-linecap="butt" stroke-dasharray=".22 .72" fill="none"/>');
}
for(const b of map.bridges){
    frame(b.At.X,b.At.Y);
    const l=b.Length,w=b.HalfWidth*1.84;
    rect(-l/2,-w/2,l,w,"#b77140",coal,.36);
    for(let i=1;i<l;i++)pen("M"+f(i-l/2)+" "+f(-w/2)+"v"+f(w),parchment,.14);
    pen("M"+f(-l/2)+" "+f(-w/2)+"h"+f(l),white,.37);
    pop();
}
pop();
for(let i=0;i<8;i++){
    let a=map.walls[i],b=map.walls[(i+1)%8];
    const g=map.gates.find(k=>Math.abs(k.At.X-a.X)<.001&&b.X===a.X||Math.abs(k.At.Y-a.Y)<.001&&b.Y===a.Y);
    const len=hypot(a.X-b.X,a.Y-b.Y);
    function draw(from,to){
        const d=curve([from,to]);
        pen(d,"#573f36",2.99);pen(d,"#96684e",2.32);pen(d,"#e3bf81",1.56);pen(d,"#fff2c7",.54);
    }
    const cut=s=>point(g.At.X+s*(b.X-a.X)*g.Span/len,g.At.Y+s*(b.Y-a.Y)*g.Span/len);
    if(g){draw(a,cut(-1));draw(cut(1),b)}else draw(a,b);
}
function pennant(x,y,c,size=1){
    frame(x,y,size);
    pen("M0 0V-4.9",coal,.27);
    path("M.1-4.87Q1.5-4 3.17-4.77L2.22-3.68L3.66-2.95Q.98-2.03.1-2.85Z",c,coal,.14);
    dot(0,-5,.27,parchment,bronze,.09);
    pop()
}
function tower(x,y,s,c,flag){
    frame(x,y,s);
    oval(.39,.21,3.55,1.08,"url(#shadow)");
    path("M-1.65-3.1V-.18Q0 .64 1.65-.18V-3.1Z","#bf925f",deep,.245);
    path("M-1.4-2.83V-.26Q-1.04 0 .11 0V-2.83Z","#ecd7a2");
    pen("M-1.46-1.73h.61m.95.58h1.28m-2.58.44h.53",bronze,.16);
    pen("M-.41-1.95v.69M.68-1.95v.69",coal,.34);
    path("M-2.35-2.91Q-.83-4.02-.07-6.81Q.9-4.07 2.32-2.88Q.1-2.21-2.35-2.91Z",c,deep,.27);
    pen("M-1.64-3.29Q-1.02-3.97-.16-5.93",gold,.24);
    pen("M-.25-3.01Q.51-2.79 1.68-3",white,.18);
    if(flag)pennant(0,-6.41,flag,.95);
    else dot(0,-6.87,.32,gold,coal,.17);
    pop();
}
for(const t of map.towers)tower(t.Center.X,t.Center.Y,.81,"#4c6f76",null);
const flagColors={Orchard:"#c4533d",Ferns:"#286e52",Source:"#407995",Reeds:"#bc792d"};
for(const gate of map.gates){
    const c=flagColors[gate.key],{X:x,Y:y}=gate.At,d=gate.Outward;
    for(const s of [-1,1]){
        tower(x-s*d.Y*(gate.Span+1.52),y+s*d.X*(gate.Span+1.52),.92,c,s>0?c:null)
    }
}
const roofs={Guild:"#2f577b",Mill:"#bd4934",Herbalist:"#2c8075",Inn:"#ae4b34",Lodge:"#994833",
    Gauges:"#417e89",Kiln:"#b64236",Boats:"#4e7777"};
function house(h){
    const c=roofs[h.key];
    frame(h.At.X,h.At.Y,h.Scale*.66);
    oval(.44,1.52,6,2.24,"url(#shadow)");
    path("M-3.4-2.21V1.75L.09 2.62L3.58 .77V-2.87L.04-4.97Z","#855443",coal,.26);
    path("M-3.24-2.32V1.64L.1 2.34V-2.17L-1.45-4.48Z","#f7dfb0");
    path("M.4-.97V2L3.4 .69V-2.31Z","#c99e6d");
    pen("M-2.9-1.27L-2.93 1.6M-.02-1.64L.01 2.18M1.89-1.55V1.11M-2.98-.43L.09.33L3.32-1.22",brown,.32);
    path("M-4.19-1.71L-1.7-5.86L1.67-6.29L4.48-2.64L.33-1.43L-1.59-4.44L-3.33-1.5Z",c,coal,.31);
    pen("M-3.93-1.8L-1.63-5.66L1.52-6.12",parchment,.26);
    pen("M-1.18-5.04L.82-1.99L4-2.87",gold,.19);
    pen("M-2.12 2V.41Q-1.63-.43-1.07.51V2.14",coal,.68);
    rect(-2,-2.62,.78,.97,gold,brown,.17);
    if(h.key==="Mill"){
        dot(3.21,.38,1.79,bronze,deep,.29);
        for(let i=0;i<6;i++){frame(3.21,.38,1,i*30);pen("M0-1.53V1.53",gold,.17);pop()}
        dot(3.21,.38,.38,coal);
    }else if(h.key==="Guild"||h.key==="Herbalist"){
        tower(2.48,-4.18,.79,c,h.key==="Guild"?c:null);
        if(h.key==="Guild")dot(2.44,-5.27,.91,white,brown,.18);
    }else if(h.key==="Kiln"){
        pen("M1.35-5.5V-8.1",brown,1.64);pen("M.92-8.5Q-1-11.31 1.41-12.31",pale,.82,.83);
    }
    pop();
}
for(const h of map.home)house(h);
dot(0,0,4.78,"#a87a4b",brown,.32);
dot(0,0,3.91,deep,parchment,.24);
for(let j=0;j<8;j++){
    frame(0,0,j%2?.62:1,j*45);path("M0-3.83L-.67-.68L.01-.18L.6-.61Z",j%2?parchment:gold);
    path("M0-3.83L-.67-.68L.01-.18Z",white);
    pop();
}
dot(0,0,.91,"#56a49c",white,.22);
function seal(x,y,w=6){
    frame(x,y,w*.185);
    oval(0,0,8.5,2,"url(#shadow)");
    oval(0,0,5.5,.87,"#c6a567",bronze,.22);
    pen("M-4.1 .2Q-2.7 .69 1.21 .57M3 .42L4.1 .16",white,.28)
}
function sluice(x,y,s){
    frame(x,y,s);
    path("M-4-1V-10H4V-1H2.6V-5.3A2.6 2.6 0 0 0-2.6-5.3V-1Z","#96826b",deep,.32);
    path("M-3.98-1V-9H3.5V-.88H3.04V-5.63A3.11 2.92 0 0 0-3.15-5.63V-1Z",parchment,bronze,.18);
    rect(-4.3,-10.4,8.64,1.19,"#eee0a8",brown,.23);
    pen("M-4.2-10.43H4.4","#72d4b7",.41);
    pen("M0-8.68V-7.9M-2.67-7.85L-2.01-7.18M2.81-7.84L2.17-7.14M-4.02-5.3H-2.81M-3.04-2.64H-4.06M3.08-3.34H3.86",brown,.16);
    rect(-4.22,-1.62,1.93,1.39,"#938275",deep,.21);
    rect(2.28,-1.62,1.93,1.39,"#938275",deep,.21);
    pop()
}
for(let j=0;j<4;j++)sluice(16+j*6.37,-85-.66*j,.83);
for(let j=0;j<3;j++)sluice(-21.11+j*5.65,-44-.8*j,.74);
for(let j=0;j<2;j++)sluice(-14+j*6.75,-77-.8*j,.9);
seal(8,-91,7.3);
path("M-6 .54L-8-3.11L-6.12-7.46L-3.84-8.14L-.12-13.27L2.73-10.28L3.72-6.53L5.48-7.23L7.82-3.97L6.71 1Z","#40534b",deep,.39);
path("M-6.27-.42V-4.37A6.31 6.81 0 0 1 6.31-4.37V-.42Z",bronze,deep,.31);
path("M-5.64-.42V-4.11A5.64 6.28 0 0 1 5.64-4.11V-.42Z","#dec08b",brown,.22);
path("M-4.31-.63V-3.83A4.31 5.09 0 0 1 4.31-3.83V-.63Z",deep,coal,.19);
path("M-.15-.14L-5 1L-2.03-1.42L-.93-4.3L.04-5L1.3-2.08L4.2-.51Z","#51c3ae",white,.21);
for(let j=0;j<7;j++){
    frame(0,-4.27,1,(j-3)*26);pen("M0-6.07V-4.82",brown,.19);pop()
}
pen("M-5.7-3.27H-4.51M-5.7-1.52H-4.51M4.49-1.8H5.66M4.5-3.26H5.73",brown,.21);
dot(0,-9.98,1.32,sea,parchment,.28);
path("M-.1-10.84L.43-9.9L-.1-9.31L-.52-9.91Z",white);
pop();
// The wine press. A worm screw under the old cap and a pile of apples.
seal(-107,-6,7.6);
for(const s of [-1,1]){
    rect(s*4.1-.48,-7.2,.96,7.29,bronze,coal,.27);
    pen("M"+f(s*4.1-.23)+" -6.97V-.83",gold,.23)
}
rect(-5.4,-8.4,10.8,1.41,"#a0592f",coal,.26);
path("M-6-8.92L.93-11.71L6.45-8.62L4.75-8.38H-5.5Z","#923731",coal,.28);
pen("M-4.65-9.14L.83-11.42L4.98-9.11",gold,.38);
rect(-.77,-11.8,1.56,8.74,brown,deep,.19);
for(let j=0;j<6;j++)pen("M-.81 "+f(-7.13+j*.72)+"l1.57-.52",gold,.29);
pen("M-7.64-4.6L6.38-6.22",coal,.59);pen("M-7.66-4.92L6.37-6.49",parchment,.28);
path("M-3.21-3.74Q0-4.4 3.24-3.74L2.8-.22Q0 .76-2.78-.22Z","#bd6a3f",deep,.28);
pen("M-2.9-2.79Q0-2.11 2.98-2.76M-2.7-1.04Q0-.34 2.64-1.08",parchment,.41);
for(let j=0;j<8;j++)dot(r(-5,-1),r(-1.6,.6),r(.51,.79),pick(["#a5372c","#f5b858","#eb6136"]),brown,.17);
pop();
function sail(x,y,size){
    frame(x,y,size);
    oval(0,0,9,2.4,"url(#shadow)");
    path("M-7.85-3.04Q.04-.62 7.64-3.29L4.1 .21Q0 1.77-5.64 .04Z",brown,deep,.31);
    pen("M-6.79-2.37Q-.38-.74 6.44-2.36",parchment,.61);
    pen("M-1.11-2.04V-12.47",coal,.37);
    path("M-1.61-11.27Q-2.63-8.42-6.53-4.74L-1.63-4.16Z","#e19345",brown,.16);
    path("M-.61-11.7L6.35-4.65Q1.45-5.41-1.47-3.59Q1.26-7.97-.61-11.7Z",white,brown,.23);
    path("M-.52-11L4.53-5.35Q.67-8.44-.52-11",gold);
    pennant(-1.06,-12.07,"#b54831",.74);
    pen("M-6.66 1.13Q.23 2.45 6.1 .68M2.49 2.73L4.6 2.09",pale,.23);
    pop()
}
pen("M13 85V96H26",brown,2.52);pen("M13 85V96H26",gold,1.58);
sail(20,93,1);sail(-17,96,.74);
seal(54,58,5.95);
frame(0,-3.3,1,25);
dot(0,0,4.7,"#947745",deep,.32);
dot(0,0,3.98,sea,gold,.34);
for(let j=0;j<9;j++){frame(0,0,1,j*40);pen("M0 0V-4.01",brown,.64);pen("M0 0V-4.01",gold,.24);pop()}
dot(0,0,1.13,brown,gold,.24);
pop();
pen("M-6 .66Q-3 .2 3 .24M.9 .99H6.93","#96e2bf",.45);pop();
for(const [x,y] of [[-42,65],[68,1.65]]){
    seal(x,y,5.67);
    dot(0,-1.15,3.47,bronze,coal,.19);dot(0,-1.25,2.81,sea,gold,.23);
    path("M0-8.49L2.1-4.58L0-1.81L-2.01-4.6Z","#57ccbc",deep,.28);
    path("M0-8L.14-2.44L-1.61-4.63Z",white);
    pen("M-4-1.29L-3.53-3.22L-2.48-2M3.07-1.68L3.43-3.78L4.05-2.28",white,.18);
    pop();
}
seal(155,-18,6.51);
pen("M-2.9 0V-7M2.9 0V-7M-4.26-4H4.26",brown,.92);
path("M-5-7.5L-2-7.45L0-10.43L2.68-7.48L5.48-8.16L4.73-5.52L-4.66-5.72Z",fern,coal,.28);
pen("M-5.12-7.31L-2.09-7.15L0-10.14L2.17-7.21L5.14-7.67",gold,.26);
dot(0,-4,1.48,gold,bronze,.33);pop();
for(let i=0;i<5;i++)stem(151+1.24*i,-4.3+r(-.91,.73),r(1.09,1.91),3);
// Repeating scale lines and a small border inlaid into the image.
rect(-138.41,-114.4,316.82,220.8,"none","#342e2c",.91);
rect(-138.2,-114.28,316.5,220.51,"none","#e4c482",.37);
rect(-136.96,-113.14,313.92,218.28,"none","#edcf87",.17);
for(const [x,y,a] of [[-137,-113,0],[177,-113,90],[177,105,180],[-137,105,270]]){
    frame(x,y,1,a);
    path("M0 0H19L14 1.53L8 1.31L4.5 4.62L1.33 8L1.45 13L0 19Z",deep,gold,.27);
    dot(2.07,2.14,.91,gold,bronze,.18);pop()
}
if(book){
    function ink(x,y,txt,size,c,bold=false,edge=deep,w=.7,spacing=0,font="Lato"){
        const tag='<text x="'+x+'" y="'+y+'" font-size="'+size+'" text-anchor="middle" font-family="'+font+'" letter-spacing="'+spacing+'" font-weight="'+(bold?'700':'400')+'"';
        if(edge)brush(tag+' stroke="'+edge+'" stroke-width="'+w+'" fill="'+edge+'">'+txt+'</text>');
        brush(tag+' fill="'+c+'">'+txt+'</text>');
    }
    function banner(x,y,caption,w,size=4.23){
        frame(x,y);
        const box="M"+f(-w/2)+" 0l-2-3.54h"+f(w+4)+"l-2 3.54l2 3.51h-"+f(w+4)+"Z";
        path(box,deep,bronze,.33,.94);
        pen("M"+f(-w/2-.65)+" -3.2h"+f(w+1.3)+"M"+f(-w/2-.65)+" 3.21h"+f(w+1.3),gold,.28);
        ink(0,1.3,caption,size,white,true,null,0,.24,"DejaVu Serif");pop();
    }
    frame(-95,-96.8);
    path("M-37-4Q-33-4-33-10H33Q33-4 37-4V5Q32 5 31 10H-31Q-32 5-37 5Z",deep,parchment,.54,.97);
    pen("M-31-8H31M-29 8H29",gold,.24);
    ink(0,-3.69,"C A T A L L A X Y    /    I",2.72,gold,true,null,0,.46);
    ink(0,4.14,"Glockenauen",7.2,white,true,null,0,.41,"DejaVu Serif");
    pop();
    banner(0,7.53,"Brückenhain",32,3.54);
    banner(-78,-18,"Apfelstieg",32);
    banner(-35,-44,"Quellbruch",34);
    banner(94,-6.8,"Farnlichtung",39);
    banner(-15,40,"Seidenschilf",37);
    function title(x,y,text){ink(x,y+.21,text,3.54,deep,true,white,1.11,.07)}
    function foot(x,y,text){ink(x,y,text,3.94,white,true,deep,.93,.12)}
    foot(7,-107,"Der hängende See");
    title(-111,1,"Alte Kelter");
    title(151,-33,"Gezeitenschrein");
    title(151,3,"Weidenkönig");
    title(79,-20.3,"Forsthaus");
    title(68,10,"Wegstein");
    title(52,-63,"Scherbenhof");
    title(-32,-73.5,"Weiße Kaskaden");
    title(-77,-41.6,"Honigterrassen");
    title(-95,40,"Langes Feld");
    title(-50,78,"Blüteninsel");
    foot(11,102.4,"Kranichkai");
    title(57,66,"Halbes Rad");
    title(153,28,"Zum Flüsterforst");
    for(const [x,y,t] of [[-43,6,"Apfeltor"],[43,8,"Farntor"],[10,-34,"Quelltor"],[12,34,"Kranichtor"]]){
        ink(x,y,t,3.3,white,true,bronze,.91,.11)
    }
    frame(153.7,83.37);
    for(const a of [12,16,16.9])dot(0,0,a,"none",parchment,.25,.81);
    for(let i=0;i<32;i++){
        frame(0,0,1,i*11.25);pen("M0-15.91v"+(i%4?".91":"2.18"),parchment,.25);
        if(i%4===0){
            path("M0-14L-2.03-1.6L0 0L2.03-1.6Z",i%8?"#5f9690":gold,deep,.27);
            path("M0-14L-2.03-1.6L0 0Z",white);
        }
        pop();
    }
    dot(0,0,2.21,deep,parchment,.31);
    ink(0,-18.48,"N",4.1,white,true);
    pop();
    frame(-104,96);
    rect(-20,-1.62,40,1.26,"none",parchment,.21);
    for(const m of [-20,0])rect(m,-1.63,10,1.26,parchment);
    for(const [x,t] of [[-20,"0"],[0,"20"],[20,"40 m"]])ink(x,3.71,t,3.52,white,true);
    pop();
}
// END_PLATE
brush('</svg>');
writeFileSync(target,plate);
