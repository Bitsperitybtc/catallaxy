// An illuminated field book. The source drawings are on a 160 unit grid.
// Emit RGBA at twice that resolution for large panels and filtered HUD use.
import { writeFileSync } from 'node:fs'

const ink = '#182736', warm = '#603e37', sun = '#fff4bd'
const palette = {
    honey: ['#ffed93','#ffa926','#cf5916','#84381d'],
    flame: ['#ffc271','#e84632','#9c2834','#532439'],
    gold: ['#fff6b9','#f6c465','#b17339','#683d35'],
    green: ['#e1fa90','#80b64d','#318473','#274854'],
    tide: ['#b2fffa','#54cef0','#2574b3','#35376e'],
    jade: ['#eeffbf','#45f8bc','#1da39f','#26447f'],
    navy: ['#94dae0','#44788c','#34495d','#2b2949'],
    silk: ['#fffbe4','#edd5a1','#b58c69','#876451'],
    bark: ['#ffcf80','#bd7544','#7b4840','#402f3a'],
    cap: ['#ffccd4','#fd8b88','#c35368','#722c52'],
    hide: ['#e5985e','#b25d35','#813e33','#502538'],
    amethyst: ['#f5deff','#ad95ed','#8b55be','#503464']
}
let defs = '', pictures = []
function stops(array) {
    return array.map((c,i)=>'<stop offset="'+i/(array.length-1)+'" stop-color="'+c+'"/>').join('')
}
for(const [id,colors] of Object.entries(palette)) {
    defs+='<linearGradient id="'+id+'" x1=".2" y1="0" x2=".7" y2="1">'+stops(colors)+'</linearGradient>'
    defs+='<radialGradient id="glass'+id+'" cx=".29" cy=".21" r=".83" fx=".38" fy=".29">'+
        stops([sun,...colors,colors[2]])+'</radialGradient>'
}
let s=''
function paint(id){return !id?'none':id.startsWith('#')?id:'url(#'+id+')'}
function style(fill,line,width){return ' fill="'+paint(fill)+'" stroke="'+paint(line)+'" stroke-width="'+width+'"'}
function path(d,fill,line=ink,w=3){s+='<path d="'+d+'"'+style(fill,line,w)+'/>'}
function pen(d,c=ink,w=2){path(d,null,c,w)}
function disc(x,y,r,fill,line=ink,w=3,ry=r){s+='<ellipse cx="'+x+'" cy="'+y+'" rx="'+r+'" ry="'+ry+'"'+style(fill,line,w)+'/>'}
function layer(transform,draw,opacity=1){s+='<g transform="'+transform+'" opacity="'+opacity+'">';draw();s+='</g>'}
function here(x,y,angle,z,draw){layer('translate('+x+' '+y+') rotate('+angle+') scale('+z+')',draw)}
function pin(x,y,r,c=sun){
    here(x,y,10,r,()=>path('M0 -1Q.08 -.08 .83 0Q.08 .08 0 1Q-.08 .08 -.83 0Q-.08 -.08 0 -1Z',c,null,0))
}
function flecks(points,c=sun){for(const [x,y,r] of points)disc(x,y,r,c,null,0)}
function leaf(x,y,angle,z,color='green'){
    here(x,y,angle,z,()=>{
        path('M0 0Q-25 -22 5 -40Q18 -13 0 0Z',color,ink,2.4)
        pen('M0 1Q-5 -14 3 -32M-1 -9L-8 -17M-3 -17L4 -23','#265e59',1.8)
        pen('M-10 -19Q-10 -27 1 -36','#e9faab',1.9)
    })
}
function bloom(x,y,z,stem='gold'){
    here(x,y,7,z,()=>{
        for(let i=0;i<5;i++)here(0,0,i*72,1,()=>path('M-2 0C-22 -13 -3 -28 0 -19C9 -27 18 -9 2 0Z','silk',warm,1.8))
        disc(0,0,8,stem,warm,1.5)
        flecks([[-2,-3,2],[4,0,1.6],[-5,2,1.4]])
    })
}
function droplet(x,y,r,fill='tide'){
    here(x,y,0,r,()=>{
        path('M0 -17C0 -10 -10 -5 -10 1A10 10 0 0 0 10 1C10 -5 0 -9 0 -17Z','glass'+fill,ink,2)
        pen('M-6 2Q-8 -1 -3 -6',sun,2.3)
        pen('M-3 7Q5 10 8 3','#ccfaff',1.6)
    })
}
function finish(){
    let i=pictures.length
    pictures.push('<g transform="translate('+160*(i%5)+' '+160*Math.floor(i/5)+')">'+s+'</g>')
    s=''
}

// Sonnenwachs. Offset facets and little runnels over the cut edge.
function comb(x,y,r){
    here(x,y,-7,r,()=>{
        path('M-26 -13V1L-2 17L22 4L24 -11L17 -28Z','honey',warm,3)
        path('M-26 -13L-24 -38L-3 -50L20 -40L24 -11L0 0Z','gold',warm,3)
        path('M-19 -18L-18 -34L-3 -43L15 -36L17 -16L-1 -7Z','glasshoney','#ac5e2a',2)
        pen('M-18 -37L-2 -46L15 -39M-22 -13L-4 -5',sun,2.5)
        pen('M-1 0L-1 14',warm,2)
        path('M-19 -23Q-18 -8 -9 -12T16 -17Q13 -21 3 -19T-19 -23','#fbb12e',null,0)
        pen('M-15 -27Q-10 -33 -4 -32',sun,2.7)
    })
}
path('M18 56L40 40L61 43L97 26L137 60L132 97L112 108L98 135L45 133L16 100Z','honey',ink,4)
leaf(79,48,20,1)
leaf(73,51,-37,1)
comb(80,71,1);comb(41,97,1);comb(117,87,1)
comb(80,117,1.07)
path('M32 89C38 91 47 99 60 87C64 110 75 110 99 102Q99 121 91 116C85 112 86 135 80 136C69 140 74 119 70 115Q54 111 53 103Q45 115 38 107C33 103 41 98 32 89Z','honey',warm,2.4)
pen('M59 96Q64 109 78 109M78 117V127M46 96L44 101',sun,2.7)
leaf(100,111,101,1.12);leaf(110,108,148,.89)
bloom(108,105,.85)
droplet(37,130,.65,'honey')
pin(42,40,12);pin(126,44,8);finish()

// Apfelzahn. Brass ferrule, red fruit and a strip of leather.
path('M38 61C19 31 44 14 63 26C92 46 69 67 47 45Q28 40 38 61Z','hide',ink,3.8)
path('M102 97Q73 144 25 139Q68 116 48 78L68 44Q101 38 121 20Q124 72 102 97Z','silk',ink,4)
path('M114 38Q104 112 36 134Q75 124 89 108Q118 77 114 38Z','#b47753',null,0)
pen('M68 58Q99 47 114 31M75 64L97 55M101 79Q91 100 66 114','#fffce4',3)
pen('M69 114L80 96M90 95L97 81M38 135Q57 125 71 114',warm,1.7)
path('M47 48L78 34Q82 51 98 68L76 85Q52 72 47 48Z','gold',warm,3)
path('M54 45L70 38Q74 55 91 71L80 79Q63 70 54 45Z','hide',warm,2)
pen('M71 44L68 49M77 54L74 57M83 64L80 67',sun,2)
leaf(50,74,-74,.98);leaf(52,71,15,.9)
path('M47 80L55 52L63 47L59 60L52 79Z','bark',warm,2)
path('M49 73C13 51 11 109 32 117Q44 123 51 117C71 129 93 86 71 73Q62 67 49 73Z','glassflame',ink,3.2)
pen('M31 85Q36 75 43 79M68 104L64 110',sun,3)
pen('M44 76Q50 81 57 75',warm,2.2)
flecks([[26,94,2],[32,99,1],[59,82,1.4],[37,83,2.8]])
pin(120,62,10);pin(94,117,9);finish()

// Glasauge. A small slip-painted porcelain dial with crazed edges.
path('M25 92L13 69L32 51L25 32L56 33L88 14L110 32L126 26L126 52L146 77L127 94L131 115L108 114L96 139L72 129L53 142L38 120L18 119Z','silk',ink,4)
disc(78,79,59,'gold',warm,3.1)
disc(78,79,53,'silk','#284966',3)
for(let i=0;i<12;i++){
    here(78,79,i*30+6,1,()=>{
        path('M0 -52Q12 -44 0 -38Q-13 -44 0 -52Z','tide','#243f63',1.7)
        disc(-11,-45,1.6,'#447fbb',null,0)
    })
}
disc(78,79,38,'gold',warm,3)
disc(78,79,32,'glasstide',ink,3)
path('M50 79Q76 40 108 77Q91 111 50 79Z','silk','#152d46',2.2)
disc(78,76,15,'glassjade','#264468',2.2)
disc(79,75,7,ink,null,0,11)
pen('M57 96Q65 108 90 104','#b6edff',2.3)
pen('M115 33L106 48L114 55L108 66M103 45L98 43M47 127L56 111L52 107M26 73L39 78L33 89','#545072',2)
pin(69,66,8,'#ffffff');pin(124,48,12)
flecks([[85,80,2.4],[91,68,1.9],[62,84,1.9]])
finish()

// Leuchtfeder. An afterimage of the bird's throat and its brass fishing lure.
path('M28 140L46 104Q18 74 64 43L61 59Q83 18 137 16Q132 76 103 79L118 77Q105 98 76 97L84 103Q70 115 51 110L35 143Z','jade',ink,4)
path('M49 100Q96 44 131 23Q123 77 79 82L95 82Q65 105 49 100Z','#1d9390',null,0)
pen('M35 133Q62 76 129 22','#195460',5)
pen('M33 133Q60 76 129 22',sun,2.7)
pen('M47 85Q46 73 59 56M65 70L73 46M75 62Q85 38 100 29M55 101L73 99M70 87L96 82M98 65L113 60','#c9ffc7',2.3)
disc(101,48,16,'gold',ink,2.6,18);disc(102,48,11,'glassnavy',ink,2.3,13)
disc(101,49,6,'glassjade',null,0,7);pin(97,44,7)
path('M26 119L38 105L57 117L42 132Z','gold',ink,2.7)
pen('M31 114L49 125M39 106L54 116',warm,1.6)
pen('M56 115Q75 127 89 111','#8b633d',5);pen('M56 114Q72 125 89 110',sun,1.8)
disc(87,111,5,'gold',warm,2)
droplet(90,128,.94,'jade')
pin(128,70,11);pin(39,47,10,'#ccfffd');finish()
// Glatter Kiesel. A milk-white seam winds under the reflected surface.
here(79,80,-28,1,()=>{
    path('M-65 -3C-57 -59 17 -69 52 -31C77 -3 56 33 33 41C-23 60 -69 41 -65 -3Z','glassnavy',ink,4)
    path('M-61 -17Q-50 13 -15 -3C3 -13 7 -39 31 -44L44 -36Q23 -34 12 -11C-6 28 -43 23 -65 0Z','silk',ink,2.4)
    pen('M-56 -12Q-28 15 1 -21M16 -7Q22 -28 42 -36','#e9ffff',2.4)
    pen('M-51 -25Q-24 -52 10 -44M32 33Q50 27 52 15','#9abcc9',3.3)
    pen('M-42 -29Q-26 -41 -10 -40',sun,3)
    flecks([[18,25,2.5],[24,18,1.3],[-44,24,1.6],[-34,-26,1],[-32,-21,1],[-28,-24,1.2]])
})
path('M28 105Q54 135 112 100Q94 117 79 120Q105 122 131 103C119 129 61 153 23 121Q39 127 43 122Q34 116 28 105Z','tide',ink,2.8)
pen('M40 118Q54 128 86 119M112 123L125 111','#bbfbff',3)
droplet(40,42,.86);droplet(124,76,.7);pin(96,33,12);finish()

// Tauhut. Pink little cap, tilted so the gills and dew can be read from afar.
here(79,81,-14,1,()=>{
    path('M-57 -3Q-46 -60 -4 -62Q37 -65 60 -10Q47 15 -2 17Q-49 14 -57 -3Z','cap',ink,3.8)
    path('M-58 -6Q-10 -32 60 -12Q74 2 44 14Q-2 26 -49 12Q-68 5 -58 -6Z','silk',ink,3.2)
    for(let i=-6;i<=6;i++)pen('M'+i*9+' '+(7-Math.abs(i))+'L'+i*4.3+' -6',warm,1.7)
    pen('M-52 -7Q-9 -24 51 -13M-40 -23Q-32 -44 -11 -52','#ffe1c9',3)
    path('M-19 0Q-5 -9 14 -1C7 17 42 39 16 53Q-5 64 -26 51C-41 37 -9 16 -19 0Z','silk',ink,3)
    path('M-20 1Q-1 8 15 1L20 13L4 10L0 15L-6 11L-22 14Z','gold',warm,2)
    pen('M-19 39L-14 28M-14 44L-8 22M4 23L9 39','#91614b',1.8)
    for(const [x,y,r] of [[-25,-35,7],[9,-42,10],[34,-25,6],[-5,-24,4],[-6,-52,3]]){
        disc(x,y,r,'silk',warm,1.5,r*.72)
    }
})
leaf(53,127,-63,.81);leaf(56,130,-25,.64)
droplet(48,103,1.13,'tide')
droplet(114,91,.58,'tide')
pin(33,50,12);finish()

// Ringwurzel. The ring is open in the centre.
pen('M88 127C17 130 20 57 62 37C97 21 135 66 121 98Q115 119 83 126',ink,29)
pen('M88 127C17 130 20 57 62 37C97 21 135 66 121 98Q115 119 83 126','bark',22)
pen('M41 88Q46 41 80 38M95 121Q123 110 122 80M50 106L65 118','#ecc17e',4)
pen('M41 98Q52 118 77 120M88 42Q117 66 111 83M32 68L46 65M106 113L123 111M81 126L90 133','#543543',2)
path('M61 133C40 125 38 101 53 89C48 107 56 115 82 114Q112 119 112 144Q101 126 86 134C80 144 47 142 30 130Q39 135 61 133Z','bark',ink,2.5)
path('M23 118Q4 88 39 77Q76 63 58 45Q83 64 46 84Q14 91 23 118Z','bark',ink,2.4)
pen('M27 89L41 81M64 60L59 69M61 118L86 121','#ffcb86',2.6)
leaf(96,44,-27,1);leaf(96,43,33,.98);leaf(111,58,66,.91)
bloom(97,46,.81,'cap')
here(45,28,-33,.68,()=>droplet(0,0,1.14,'jade'))
pin(129,94,10);finish()

// Königstrieb. A coronet cut from the willow tree.
leaf(68,106,-54,1.42);leaf(76,99,-27,1.48)
leaf(91,98,63,1.44);leaf(84,106,38,1.21)
leaf(78,75,7,1.55)
path('M72 138Q73 104 46 71Q61 75 78 93L77 44L85 32L85 89Q92 81 110 74C89 93 86 120 86 138Z','bark',ink,3.3)
pen('M79 132L81 98M81 83L81 47',sun,2)
path('M33 87L53 100L57 78L77 97L95 73L103 94L128 78L113 119Q81 132 49 121Z','gold',warm,3.2)
path('M45 111Q91 123 119 105L116 119Q79 137 47 122Z','gold',ink,2.9)
pen('M48 117L70 122M96 119L115 112',sun,2.6)
for(const [x,y] of [[34,86],[57,78],[95,73],[128,79]])disc(x,y,5.4,'glassgold',ink,2)
disc(80,113,12,'gold',ink,2.4);disc(80,112,8,'glassjade',warm,1.8)
pin(79,108,7);pin(121,33,12);pin(40,40,9);finish()
// The ninth keepsake. An inverted bell with the barbels of a carp.
disc(82,122,17,'gold',ink,3.8,20)
disc(82,124,10,'glassnavy',warm,2,13)
disc(76,51,17,'glassjade',warm,4,30)
path('M21 53Q77 4 137 48Q103 95 102 117Q76 131 57 118Q54 95 21 53Z','tide',ink,4)
path('M28 66Q79 43 130 63L121 77Q77 62 37 78Z','gold',warm,2)
path('M53 109L58 121Q79 130 102 119L106 104Q75 118 53 109Z','gold',warm,2.4)
disc(79,48,61,'gold',ink,4,21)
disc(79,46,52,'glassnavy',warm,2,14)
disc(81,43,11,'gold',ink,2.7,16)
path('M48 75Q69 89 58 100Q40 111 27 89Q21 77 17 102C10 50 42 109 48 90Z','jade',ink,2.7)
path('M111 75L102 98C107 119 134 122 141 86Q132 102 125 92Q120 83 117 85Z','jade',ink,2.7)
disc(81,89,13,'gold',ink,2.2);disc(81,89,8,'glassjade',warm,1.8)
pin(78,86,7);pin(126,33,12);finish()

// Drawstring bag with the star from the market.
path('M65 64L33 33L52 20L72 32L85 17L104 29L120 25L101 64C141 88 146 136 92 138Q-16 150 55 65Z','hide',ink,4)
path('M61 60L47 34L68 42L88 26L84 61L101 35L99 59Z','#63373a',warm,1.9)
pen('M51 79Q18 121 62 129M45 87L59 73M102 123L119 117','#f2b968',2.4)
pen('M57 56Q109 46 118 66Q134 95 133 127M52 62Q122 51 115 108',ink,8)
pen('M57 56Q109 46 118 66Q134 95 133 127M52 62Q122 51 115 108','#ebbc66',4)
disc(115,106,7,'gold',warm,2);disc(133,124,7,'gold',warm,2)
disc(79,96,23,'gold',ink,3);disc(79,96,18,'glassnavy',warm,2)
pin(79,96,18);disc(79,96,5,'glassjade',warm,1)
finish()

// Pearls share the stone setting. Each contains the imprint of one animal.
const cuts=[
    ['honey','M-30 4Q-48 -37 -11 -21Q-4 -46 13 -17Q48 -36 32 -1Q46 17 15 13Q-4 44 -16 10Q-43 25 -30 4Z M-12 -7L14 -7M-10 3L13 3'],
    ['flame','M-29 -2L-32 -28L-9 -19L7 -18L31 -29L26 -4Q34 7 11 22Q-7 36 -21 19L-34 7Z M-14 3Q-24 23 0 23Q23 19 14 2Q3 -7 -14 3Z M-6 7V14M6 7V14'],
    ['tide','M-21 -1Q-9 -15 13 -7Q22 -2 23 7Q5 29 -15 17ZM-23 2Q-53 -9 -34 -27L-30 -16L-15 -28Q-10 -9 -24 -2M22 1Q50 -9 36 -27L31 -16L16 -28Q8 -10 23 -1M-19 10L-31 16L-25 23M20 10L35 14L27 25'],
    ['jade','M-34 -11L-11 -22Q12 -36 16 -14C19 -1 1 -4 5 5Q17 14 32 -2Q34 14 8 21Q-22 20 -10 -3Q11 -22 -12 -13Z M-6 -19L-1 -19M-2 17L-13 30M10 19L11 29'],
    ['tide','M-23 -7C-39 -25 -18 -29 -14 -18Q2 -27 13 -17Q27 -30 28 -12Q17 -4 28 5C21 29 -10 28 -23 12Z M-11 0L-3 -1L0 7ZM-18 -9L-17 -8M9 -9L10 -9M13 5L37 1M-22 6L-36 11'],
    ['cap','M-31 4Q-27 -25 0 -29Q26 -25 33 4Q0 15 -31 4ZM-10 12Q-21 25 -5 27Q16 32 12 12M-14 -7L-10 -8M0 -19L3 -19M6 -5L8 -6'],
    ['green','M-6 19Q-38 -8 -13 -14Q21 -26 22 9Q14 21 -3 32M-7 15Q-45 26 -20 -6M-2 -15Q-31 -35 -5 -29L1 -20L23 -35Q24 -22 5 -19M-9 -2L-8 1M9 -2L9 1'],
    ['gold','M-33 -12L-9 -3L1 -29L12 -3L32 -17L23 14H-23ZM-20 23H21M1 -6L-4 6L4 6Z'],
    ['jade','M-25 1Q-6 -29 17 -8L33 -24L29 -2L35 22L17 10Q-14 26 -25 1ZM-15 -3L-13 -2M-22 5Q-40 -4 -36 15M-13 13Q-25 22 -41 12']
]
for(const [color,shape] of cuts){
    disc(80,81,61,'gold',ink,4)
    disc(80,81,55,'glass'+color,warm,3)
    here(80,81,-9,1,()=>path(shape,null,'#253751',5.5))
    here(80,79,-9,1,()=>path(shape,null,'#fff6c1',3.3))
    pen('M38 61Q47 37 80 36M105 121L113 114','#eefff8',4.2)
    flecks([[59,45,2],[68,47,1.4],[47,51,3.4],[34,68,1.8],[117,107,2]])
    pin(111,42,19)
    for(let i=0;i<4;i++)here(80,81,i*90+6,1,()=>{
        path('M-16 -57Q-5 -59 0 -70Q6 -58 17 -57L0 -47Z','gold',ink,2.6)
        disc(0,-58,5.6,'glass'+color,warm,1.9)
    })
    finish()
}
const svg='<svg xmlns="http://www.w3.org/2000/svg" width="1600" height="1280" viewBox="0 0 800 640" stroke-linecap="round" stroke-linejoin="round"><defs>'+
    defs+'</defs>'+pictures.join('')+'</svg>'
writeFileSync(process.argv[2],svg)
