shader_type spatial;
render_mode ambient_light_disabled,specular_disabled,cull_back;
#include "res://Play/cistern.gdshaderinc"
uniform vec2 people[12];
uniform int occupied=0;
uniform float lamps=.65;
uniform float frost=0.;
uniform float ghost=0.;
uniform float fringe=0.;
uniform float open_sky=0.;
void vertex(){
    vec3 pos=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    if(COLOR.a>.17 && COLOR.a<.32){
        float bounce=sin(clock*1.63+pos.x*2.7+.61*pos.z)+.42*sin(clock*1.14+3.16*pos.z);
        VERTEX.x+=.033*bounce;
        VERTEX.y+=.018*bounce;
    }
    site=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz-vec3(0.,0.,level);
    facing=normalize(MODEL_NORMAL_MATRIX*NORMAL);
}
void fragment(){
    vec2 p=site.xz;
    float height=site.y;
    float type=COLOR.a;
    float tooth=fract(52.982*.99999*fract(dot(floor(FRAGCOORD.xy),vec2(.06711056,.00583715))));
    if(ghost>tooth)discard;
    if(height>.42){
        float dist=100.;
        for(int i=0;i<min(12,occupied);i++){
            vec2 d=p-people[i];
            if(d.y>-.342){
                d.y+=1.17-height*1.124;
                d.y*=.63;
                dist=min(dist,dot(d,d));
            }
        }
        if(occupied>12 || dist<1.53)discard;
        if(dist<8.5 && smoothstep(1.52,6.45,dist)<tooth)discard;
    }
    vec2 brush=p+vec2(.014,height*.534);
    float broad=oxide(brush*1.61);
    float spot=oxide(brush*11.37);
    float grain=flake(brush*33.81)-.5;
    vec4 v=waves(brush+height*.84);
    vec3 wash=season(p);
    vec3 base=COLOR.rgb;
    vec3 n=normalize(facing);
    float sheen=clamp(dot(n,normalize(vec3(-.84,.77,.13))),0.,1.);
    float lit=1.-smoothstep(.09,.124,type);
    float leaf=step(.16,type)*gleam(.359,.39,type);
    float metal=step(.376,type)*gleam(.47,.49,type);
    float chalk=step(.491,type)*gleam(.569,.579,type);
    float buff=step(.92,type);
    float foliage=smoothstep(.15,.55,broad+spot*.43-.19*n.y);
    base=mix(base,vec3(.11,.29,.26)+.27*wash,foliage*.48*chalk);
    base+=spot*(.044+.064*chalk)+.038*grain+broad*(.091+.18*chalk);
    base+=metal*(.38*pow(sheen,4.)*vec3(1.,.876,.63)-.131*pow(1.-sheen,4.));
    base*=.87+.09*n.y+.09*sheen+.075*leaf;
    base=mix(base,base*.833+vec3(.061,.039,.096)*v.w,buff*.86);
    base+=wash*(.18+.094*chalk)*v.z;
    base=mix(base,base*(.47+.14*v.y)+wash*.14,smoothstep(.67,2.1,-height));
    base+=wash*gleam(.01,.227,abs(height+2.42))*.37;
    base*=.815+.17*gleam(.01,2.4,-height);
    float glint=lit*(.7+lamps*(.48+.084*sin(clock*2.+site.x)));
    base=mix(base,base*1.041+vec3(.119,.067,.041),lit);
    base+=wash*frost*.3;
    vec3 colour=linear_ink(base);
    ALBEDO=colour;
    EMISSION=colour*(glint*vec3(.96,.868,.79)+.035+metal*.102+frost*.146);
}
void light(){
    if(LIGHT_IS_DIRECTIONAL){
        float key=clamp(dot(NORMAL,LIGHT)*.78+.25,.0,1.);
        vec3 fill=vec3(.31,.43,.634);
        DIFFUSE_LIGHT+=mix(fill,vec3(.91,.957,1.076)+key*vec3(.24,.14,.08),ATTENUATION*(.42+.58*key));
    }else DIFFUSE_LIGHT+=LIGHT_COLOR*ATTENUATION*.3;
}
