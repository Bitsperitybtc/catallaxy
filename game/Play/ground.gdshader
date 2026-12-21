shader_type spatial;
render_mode ambient_light_disabled, specular_disabled;
uniform int arena;
uniform float mist;
uniform float midnight;
uniform float wet;
uniform float air;
uniform vec2 pool;
uniform vec3 plume=vec3(0.);
uniform vec2 lake;
uniform sampler2D switchbacks : filter_linear,repeat_disable;
uniform vec4 survey;
uniform vec2 leviathan=vec2(-215.,0.);
uniform sampler2D grain : repeat_enable, filter_nearest;
uniform float dusk : hint_range(0, 1) = 0.0;
varying vec2 world;

float n(ivec2 cell) {
    return texelFetch(grain, cell & ivec2(255), 0).r - 0.5;
}
float brush(vec2 p) {
    ivec2 cell = ivec2(floor(p));
    vec2 f = fract(p);
    return mix(mix(n(cell), n(cell+ivec2(1,0)),f.x),
               mix(n(cell+ivec2(0,1)), n(cell+ivec2(1)),f.x),f.y);
}
float road(float x){
    if (x<26.) return 0.;
    if (x<116.) return 2.4*sin((x-26.)*.095);
    if (x<170.) return 1.84+.23*(x-116.);
    float q=x-170.;
    return 14.26+8.1*sin(q*.059)+12.*sin(q*.023);
}
float fade(float a,float b,float value){return 1.-smoothstep(a,b,value);}
#include "res://Play/lowland.gdshaderinc"
void vertex(){world=(MODEL_MATRIX*vec4(VERTEX,1.)).xz;}
void fragment(){
    vec2 p=floor(world*32.)/32.;
    float x=p.x,z=p.y,path=road(x);
    if(x>=560. && z<path-23.-5.*sin(x*.027)-.12)discard;
    if ((abs(world.x-129.)<3.05 && z>-84. && z<93.) ||
        (abs(world.x-804.)<4.25 && z>road(804.)-23.-5.*sin(804.*.027)+.7 && z<93.))discard;
    float d=abs(z-path);
    float grit=n(ivec2(floor(world*32.)));
    float coarse=brush(p*1.77), broad=brush(p*.57);
    float noise=grit*.59+brush(p*7.9)*.78+.83*coarse+.91*broad;
    float wash=brush(p*.212)+noise*.41;
    float shade=smoothstep(7.,23.,d+wash*4.);
    float pine=smoothstep(157.,229.,x),snow=smoothstep(539.,631.,x+wash*14.);
    vec3 grass=mix(vec3(.44,.55,.27),vec3(.764,.79,.423),clamp(.47+wash*.85,0.,1.));
    grass=mix(grass,vec3(.168,.348,.277),shade*.87);
    float lane=d;
    if (x<29.) {
        lane=min(lane,abs(length(p)-6.3)+.21);
        lane=min(lane,abs(x-7.5)+.1+max(0.,abs(z)-11.)*.67);
        lane=min(lane,abs(z+5.25)+.6*max(x,0.));
        // Curve from the south footbridge back to the market instead of
        // terminating the pavement at the origin of the map.
        float curve=10.-6.3*smoothstep(-5.4,6.1,x);
        lane=min(lane,abs(z-curve)+.44+max(0.,x-2.)*.43+max(0.,-x-13.)*.55);
    }
    if (x>30. && x<100.)lane=min(lane,abs(x-78.+(z+7.)*.335)+.61+max(0.,z+3.)+max(0.,-z-9.));
    if (x>101. && x<179.) {
        lane=min(lane,abs(x-151.+sin(.35*z)*1.6)+.38+max(0.,abs(z+6.)-19.)*.83);
        lane=min(lane,abs(x-120.+.2*z)+.64+max(0.,abs(z+9.)-13.)*.82);
        lane=min(lane,abs(z+7.)+abs(x-135.)*.061+.21+max(0.,abs(x-135.)-15.)*.57);
    }
    grass=mix(grass,grass*vec3(.51,.698,.884)+vec3(.036,.054,.083),pine);
    grass=mix(grass,mix(vec3(.331,.408,.505),vec3(.729,.802,.854),clamp(.37+wash,0.,1.)),snow);
    vec3 sand=mix(vec3(.773,.632,.443),vec3(.629,.469,.32),coarse*.8+wash*.4);
    sand=mix(sand,vec3(.546,.436,.33)+.102*wash,pine);
    sand=mix(sand,vec3(.555,.548,.566)+.167*wash,snow);
    if(x>175.){
        if (x>survey.x && x<survey.x+survey.z && z>survey.y && z<survey.y+survey.w) {
            float spur=6.*textureLod(switchbacks,(p-survey.xy)/survey.zw,0.).r;
            float marked=fade(.73,1.94,spur+.37*wash);
            lane=min(lane,spur+.39);
            sand=mix(sand,vec3(.624,.517,.411)+.193*wash+.036*grit,marked*.8);
        }
        if(z<path && z>path-16.){
            lane=min(lane,abs(x-253.+sin(.24*z)*2.34)+.74+wash*.9);
            lane=min(lane,abs(x-867.)+.67);
        }
        if(z>path && z<path+15.){
            lane=min(lane,min(abs(x-386.),abs(x-484.))+.57);
            lane=min(lane,min(abs(x-798.),abs(x-810.))+.49);
        }
        float scatter=smoothstep(.35,.68,brush(p*.518+air*.043)+broad*.47+noise*.28+.325);
        grass+=vec3(.132,.178,.068)*scatter*(1.-snow);
        sand+=vec3(.097,.118,.053)*scatter*(1.-snow);
        float shale=brush(vec2(.73,.88)*p+coarse*.3)+.19*noise;
        grass=mix(grass,vec3(.631,.723,.78)+shale*.169+noise*.039,snow*.71);
        if(x>658. && x<745.) {
            float fans=brush(vec2(.432*(x-.43*z),.116*z));
            float rough=fade(6.6,9.1,d-1.6*sin(x*.47)+.56*noise)*smoothstep(658.,663.,x)*fade(740.,745.,x);
            vec3 gravel=vec3(.399,.401,.447)+noise*.193+fans*.157;
            sand=mix(sand,gravel,rough*.78);
            grass=mix(grass,gravel,rough*(.68+.54*fans));
        }
    }
    float trail=fade(.58,2.4,lane+noise*.68);
    vec3 c=mix(grass,sand,trail);
    // Hand-laid, irregular paving around the village square.
    float court=fade(5.4,8.85,length(p*vec2(.81,1.04))+wash*.77);
    vec2 cell=p*vec2(1.37,2.63);
    cell.x+=floor(cell.y)*.5;
    vec2 edge=abs(fract(cell)-.5);
    float tile=fade(.406,.479,max(edge.x,edge.y)+grit*.066);
    vec3 cobble=mix(vec3(.463,.415,.356),vec3(.784,.676,.541)+n(ivec2(floor(cell)))*.25,tile);
    c=mix(c,cobble,court*.59);
    c+=(.091*noise+.046*grit)*(1.-snow*.41);
    float bank=min(abs(x+7.4-.74*sin(z*.26))+.32,abs(x-36.));
    float flow=brush(vec2(x*3.1,z*5.2-TIME*1.2));
    if(z>300.) bank=abs(x)*.38;
    float band=bank+coarse*.34+grit*.113;
    float reflection=smoothstep(.229,.472,flow)*smoothstep(.0,.4,broad+.12);
    vec3 water=mix(vec3(.122,.373,.414),vec3(.561,.747,.609),clamp(band*.38+flow*.24,0.,1.));
    water+=vec3(.376,.371,.339)*reflection;
    c=mix(c,water,fade(1.63,2.12,band));
    if(x>180.){
        float crossWater=abs(x-365.-3.83*sin(.36*z));
        float spring=length((p-pool)*vec2(.74,1.26));
        float mirror=length((p-lake)*vec2(.95,1.48));
        vec3 blue=mix(vec3(.053,.21,.328),vec3(.51,.77,.715),clamp(.65+flow*.47+broad*.49,0.,1.));
        blue+=vec3(.487,.465,.357)*reflection;
        c=mix(c,blue,fade(3.2,4.6,min(spring,crossWater)+.64*coarse));
        c=mix(c,blue,fade(2.4,3.8,mirror+.23*noise));
        c*=1.-.24*wet*(1.-snow);
        c=mix(c,vec3(.641,.764,.799),.17*mist+.079*snow);
    }
    if(z<120. && x<205.)c=lowland(c,p,lane,grit,wash,coarse,flow,noise);
    float gap=min(abs(x-129.),abs(x-804.)-1.2)+wash*.48;
    c=mix(c,vec3(.235,.255,.327)+coarse*.137,fade(2.86,3.65,gap)*.83);
    if (z>120.) {
        float dark=brush(p*1.73);
        c=vec3(.372,.357,.409)+.092*dark+.068*grit;
    }
    if(z>300.){
        float lawn=abs(z-360.);
        vec3 moss=mix(vec3(.25,.36,.25),vec3(.59,.66,.35),clamp(.53+wash,0.,1.));
        vec3 stone=mix(vec3(.47,.432,.374),vec3(.68,.631,.56)+noise*.18+n(ivec2(floor(cell)))*.21,tile);
        c=mix(moss,stone,fade(3.2,9.2,lawn+wash*2.)*.93);
        if(arena==1)c=mix(c,water,fade(4.21,4.66,abs(x)+wash*.17));
        if(arena==3)c=mix(c,sand,fade(6.7,7.1,length(vec2(x,z-360.))));
    }
    if(abs(p.x-leviathan.x)<19.0 && abs(p.y-leviathan.y)<12.) {
        vec2 d=(p-leviathan)*.59;
        float fin=length(vec2(d.x-1.6+.715*abs(d.y),d.y*.235))-.96;
        float fluke=length(vec2(d.x+6.46+.64*abs(d.y),d.y*.35))-.98;
        float tail=length(d*vec2(.22,.96)+vec2(.78,0.))-.944;
        float shape=length((d-vec2(1.3,0.))*vec2(.44,.9))-2.28;
        float edge=min(min(shape,fin),min(tail,fluke));
        c*=mix(vec3(.595,.687,.755),vec3(1.),smoothstep(-.42,.51,edge));
    }
    if(z>462. || (z>300. && arena==2)){
        float v=z-(z>462.?540.:360.);
        vec2 q=vec2(x,v);
        float gapwall=abs(x+23.);
        float square=length(q-vec2(36.,0.));
        float plinth=length(vec2(x-1.,abs(v)-19.));
        float distanceToPath=min(abs(v),abs(abs(v)-23.5)+max(x+4.,0.)*.29+.96);
        distanceToPath=min(distanceToPath,abs(x+51.)+.3+max(0.,abs(v)-20.));
        distanceToPath=min(distanceToPath,abs(x-1.)+.53+max(0.,abs(v)-20.));
        distanceToPath=min(distanceToPath,abs(x-36.)+1.23+max(0.,abs(v)-21.));
        distanceToPath=min(distanceToPath,length(vec2(abs(x-18.)-6.5,(abs(v)-18.)*2.15))*.48+1.);
        distanceToPath=min(distanceToPath,min(square-6.,plinth-3.));
        vec3 meadow=mix(vec3(.21,.368,.287),vec3(.605,.714,.384),clamp(.51+wash*.852+noise*.104,0.,1.));
        vec3 granite=mix(vec3(.3,.322,.38),vec3(.546,.573,.585)+n(ivec2(floor(cell)))*.151,tile);
        granite=mix(granite,cobble,.24+smoothstep(-52.,-30.,x)*.244);
        granite=mix(granite,vec3(.607,.56,.487)+.15*wash,.41);
        granite=mix(granite,meadow,smoothstep(.35,.76,wash+.24*coarse)*.28);
        float border=abs(distanceToPath-3.13);
        granite=mix(granite,vec3(.816,.747,.548)+coarse*.12,fade(.05,.17,border)*.62);
        c=mix(meadow,granite,fade(3.1,5.1,distanceToPath+wash*.95));
        float trim=min(abs(square-7.5),abs(plinth-4.8));
        c=mix(c,vec3(.713,.536,.32),fade(.092,.188,trim));
        c+=.049*noise+.049*grit;
        float foam=abs(x+37.)+flow*.47;
        vec3 moat=mix(vec3(.09,.24,.317),vec3(.248,.608,.666),clamp(.153+foam*.117+.41*wash,0.,1.));
        moat+=vec3(.605,.622,.621)*reflection+vec3(.15)*smoothstep(4.5,5.6,foam);
        c=mix(c,moat,fade(5.41,5.76,foam));
        c*=1.-.33*smoothstep(32.,43.,abs(v)+wash)-.17*smoothstep(73.,87.,abs(x)+wash);
    }
    c*=mix(vec3(1.),vec3(.52,.63,.818),dusk);
    if (dusk>0.0 && x<0. && band<2.1) {
        float shimmer=brush(vec2(x*3.1,z*14.-TIME*3.2));
        float glare=fade(.1,2.1,abs((z+4.4)*.52-(x+8.)*.23+shimmer*.66));
        c+=dusk*fade(1.42,1.98,band)*glare*vec3(1.,.52,.146)*(.21+.83*smoothstep(.16,.42,shimmer));
    }
    c*=mix(vec3(1.),vec3(.452,.604,.837),midnight);
    if(plume.z>0.) {
        vec2 ray=p-plume.xy;
        float ds=dot(ray,ray);
        float falloff=5.1/(5.1+ds)*smoothstep(0.,1.,1.-ds/70.);
        c+=plume.z*falloff*vec3(.39,.73,.6)*(.25+.71*c)*(.94+.05*sin(air*3.1));
    }
    if (!OUTPUT_IS_SRGB)c=pow(max((c+.055)/1.055,vec3(.0)),vec3(2.4));
    ALBEDO=c;
}

void light(){
    vec3 fill=vec3(.264,.352,.512);
    DIFFUSE_LIGHT += mix(fill,vec3(1.),ATTENUATION);
}
