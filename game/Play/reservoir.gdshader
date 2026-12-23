shader_type spatial;
render_mode ambient_light_disabled, specular_disabled;
uniform int layer=0;
#include "res://Play/cistern.gdshaderinc"
void vertex(){
    site=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz-vec3(0.,0.,level);
    facing=MODEL_NORMAL_MATRIX*NORMAL;
}
float segment(vec2 q,vec2 a,vec2 b){
    vec2 v=q-a;
    vec2 d=b-a;
    return length(v-d*clamp(dot(v,d)/dot(d,d),0.,1.));
}
float fern_tile(vec2 q,float sc){
    vec2 o=q*sc;
    vec2 p=fract(o)-.5;
    float l=lozenge(p);
    return .72*fine(l-.3,.026)+.6*gleam(.08,.14,l)+.6*gleam(.057,.12,abs(p.x*p.y)*14.);
}
// Broken grout around a flagstone. Forward-lit top edge and dark kick.
vec3 tile(vec3 base,vec2 uv,float width,float grain){
    float k=floor(uv.y);
    uv.x+=.5*mod(k,2.);
    vec2 h=fract(uv)-.5;
    vec2 dist=(vec2(.5)-abs(h))*vec2(1.67,1.);
    float edge=min(dist.x,dist.y);
    float phase=flake(floor(uv));
    float nick=width+.021*grain+.008*cos(h.x*16.+4.*h.y);
    float high=step(0.,dist.x<dist.y?-h.x:-h.y);
    vec3 slab=base*(.79+.31*phase);
    slab+=vec3(.14,.154,.112)*gleam(nick+.001,nick+.043,edge)*high;
    slab*=1.-.49*gleam(nick-.009,nick+.009,edge);
    return slab;
}
vec3 rose_glass(vec3 under,vec2 d,float r,vec3 pane,float count,float open){
    float radius=length(d);
    float angle=atan(d.x+.0002,d.y)*count/6.2831853;
    float each=abs(fract(angle+.5)-.5)*2.;
    float lng=radius/r;
    float stroke=abs(each-sin(clamp(lng*1.31-.184,0.,1.)*3.141592)*.83);
    float joint=gleam(.013,.039,stroke);
    float petal=step(.16,lng)*gleam(.84,.9,lng)*gleam(.0,.08,each-.76*sin(max(.0,lng-.15)*4.09));
    float oval=abs(lng-.797+.123*each);
    float gold=fine((lng-.93)*r,.039)+fine((lng-.972)*r,.084)+.82*fine((lng-.221)*r,.012);
    gold+=gleam(.035,.058,oval)*gleam(.24,.48,each)*.51;
    gold+=joint*.59*smoothstep(.15,.23,lng)*gleam(.85,.89,lng);
    float cut=gleam(.12,.22,each+abs(lng-.892)*12.);
    vec3 rim=vec3(.94,.718,.382);
    vec3 cb=under*vec3(.742,.813,.87);
    cb=mix(cb,cb*1.22+pane*.135,petal);
    cb+=pane*(.39+.32*open)*cut;
    cb=mix(cb,rim*(.72+.184*open),min(1.,gold));
    cb+=pane*open*(.191*joint+.31*gold)*(.89+.11*sin(clock*2.+radius));
    return mix(under,cb,gleam(r,r+.054,radius));
}
vec3 floor_ink(vec2 p,vec4 drawing,float dist,vec4 gleam_at,vec3 wash){
    float finegrain=flake(p*26.);
    float fleck=oxide(p*9.71);
    float patches=oxide(p*.34)+.56*oxide(p*.69+1.05)+.31*oxide(p*2.99);
    float shaft=smoothstep(50.,74.,p.y);
    float church=smoothstep(32.,51.,-p.y);
    vec3 stone=mix(vec3(.279,.421,.478),vec3(.418,.429,.552),church);
    stone=mix(stone,vec3(.519,.548,.515),shaft);
    stone+=wash*.123;
    vec2 uv=vec2(p.x*.735,p.y*1.19)+.015*vec2(fleck,patches);
    float temple=length(p+vec2(0.,65.));
    float twin=length(vec2(abs(p.x)-33.,p.y+6.));
    if(temple<16.48 || twin<12.83){
        vec2 q=temple<twin?p+vec2(0,65.):vec2(abs(p.x)-33.,p.y+6.);
        float r=length(q);
        float n=8.*ceil((floor(r)+1.)*.65);
        uv=mix(uv,vec2(atan(q.x+.001,q.y)*n/6.2831853,r),step(.99,r));
    }
    vec3 c=tile(stone,uv,.018,patches);
    c+=vec3(.12,.11,.092)*patches+.051*fleck+.05*(finegrain-.5);
    float wet=gleam(.01,.27,abs(patches-.080));
    float chips=gleam(.069,.095,abs(patches+.15)+abs(fleck)*.54);
    c+=wet*vec3(-.031,.028,.052)+chips*vec3(-.039,-.012,-.041);
    // Inlaid rings are laid into the tiles, so wear shows through the colours.
    if(temple<16.7)c=rose_glass(c,p+vec2(0.,65.),15.79,wash,16.,filling.z);
    if(twin<13.)c=rose_glass(c,vec2(abs(p.x)-33.,p.y+6.),12.01,wash,12.,p.x<0.?response.x:response.y);
    if(length(p-vec2(-.84,47.69))<8.)c=rose_glass(c,p-vec2(-.84,47.69),6.36,wash,10.,filling.x);
    if(length(p-vec2(0.,16.3))<8.)c=rose_glass(c,p-vec2(0.,16.3),7.04,wash,14.,filling.y);
    if(length(p-vec2(0.,-29.))<8.5)c=rose_glass(c,p-vec2(0.,-29.),7.37,wash,10.,filling.y);
    if(length(p-vec2(1.,-91.5))<7.)c=rose_glass(c,p-vec2(1.,-91.5),5.36,wash,8.,filling.z);
    if(dist<1.38){
        float stripe=gleam(.54,.57,dist);
        float outer=gleam(.238,.26,dist);
        float algae=gleam(.143,.24,patches+fleck*.32+.36*dist);
        c=mix(c,c*vec3(.42,.64,.72)+vec3(.01,.06,.082),stripe);
        c=mix(c,vec3(.108,.301,.214)+.14*c,.62*algae);
        float lip=fine(dist-.577,.033)+.55*fine(dist-.41,.017)+fine(dist-.108,.037);
        c+=.109*outer;
        c=mix(c,vec3(.897,.732,.411)+.1*fleck,lip*.67);
        c+=wash*gleam(.051,.154,dist)*.32;
    }
    if(drawing.x<0. && drawing.y>0.){
        float gap=abs(fract(p.y*.778)-.5);
        c=mix(c,vec3(.951,.804,.517),fine(gap-.38,.027)*.74);
        c+=wash*(.19+fine(gap-.47,.04)*.35);
    }
    float lightwell=gleam(0.,8.5,length((p-vec2(.41,81.29))*vec2(1.5,.51)));
    float panel=gleam(0.,17.,length((p-vec2(.71,-87.29))*vec2(.94,.5)));
    c+=vec3(.47,.37,.168)*lightwell;
    c+=filling.z*panel*(.62+.37*sin(p.x*3.+p.y))*(vec3(.48,.283,.11)+wash*.22);
    c*=.81+.35*gleam_at.x+.086*patches;
    c+=wash*(.18+wet*.23)*gleam_at.z;
    c+=vec3(.271,.34,.36)*pow(gleam_at.w,2.)*wet;
    return c;
}
vec3 cut_stone(float h,vec2 p,vec3 wash,vec4 v){
    float stripe=p.x+.6*p.y;
    float bevel=fine(h-.076,.044)+fine(h-.433,.036)+fine(h-1.812,.029);
    vec3 shade=mix(vec3(.189,.278,.342),vec3(.15,.213,.34),h*.51);
    vec3 c=tile(shade,vec2(stripe,h*1.96),.029,oxide(p*1.32));
    c*=.51+.43*abs(facing.x);
    float s=step(.77,fract(stripe*.22))*smoothstep(.6,.81,h)*gleam(1.61,1.87,h);
    c=mix(c,vec3(.804,.581,.287),bevel*.74);
    c+=wash*(.341*v.z+.54*s+.37*smoothstep(1.82,2.52,h));
    c*=.66+.48*v.y;
    return c;
}
vec3 deep_water(vec2 p,vec4 d,float rim,vec3 wash,vec4 v){
    vec2 wobble=vec2(v.xy-.5)*.4;
    float tarnish=oxide(p*.32)+.41*oxide(p*1.452);
    vec3 base=mix(vec3(.061,.115,.203),wash*.584,.28+.43*v.y+.2*tarnish);
    float at_edge=gleam(.34,8.,-rim+.66*tarnish);
    float glow=gleam(.15,2.42,-rim+.71*tarnish);
    base+=wash*(.18*at_edge+.25*glow+.096*v.w);
    vec2 old_stairs=p+wobble;
    float algae=gleam(.18,.37,abs(v.x-.62)+abs(tarnish));
    float motif=fern_tile(old_stairs,.944);
    base+=wash*(.047*motif+.046*algae)*at_edge;
    float glint=oxide(p*vec2(3.49,18.)+clock*.77+wobble);
    base+=wash*v.z*(.25+.39*glow);
    base+=vec3(1.,1.,.817)*(.76*pow(v.w,5.)+.46*smoothstep(.18,.51,glint)*smoothstep(.23,.67,v.z+.26*glow));
    float foam=gleam(.0,.51,abs(-rim+.28*tarnish+.25*glint));
    base+=wash*(.4+.42*v.y+glint)*foam;
    // Before the bell, the garden steps are visible through moving water.
    if(d.y>-.21 && filling.x<.99995){
        float t=gleam(1.662,2.28,abs(old_stairs.x-.61));
        float a=abs(fract(old_stairs.y*.778)-.5);
        base=mix(base,vec3(.144,.28,.291)+wash*(v.z+.17),t*gleam(.33,.397,a)*.57);
        base+=wash*.19*fine(a-.31,.019)*t;
        base+=vec3(.91,.891,.465)*gleam(.0,1.21,abs(42.-old_stairs.y-21.51*filling.x))*step(.01,filling.x);
    }
    return base*(.63+.239*at_edge+.17*tarnish);
}
void fragment(){
    vec2 p=site.xz;
    vec4 d=relief(p);
    float r=bed(d);
    if(layer==1 && r<-.066)discard;
    vec4 v=waves(p+site.y*.25);
    vec3 wash=season(p);
    vec3 c;
    if(layer==0)c=deep_water(p,d,r,wash,v);
    else if(layer==2)c=cut_stone(-site.y,p,wash,v);
    else c=floor_ink(p,d,r,v,wash);
    ALBEDO=linear_ink(c);
}
void light(){
    if(LIGHT_IS_DIRECTIONAL){
        vec3 ambient=vec3(.26,.401,.56);
        DIFFUSE_LIGHT+=mix(ambient,vec3(1.),ATTENUATION);
    }else DIFFUSE_LIGHT+=LIGHT_COLOR*ATTENUATION*.3;
}
