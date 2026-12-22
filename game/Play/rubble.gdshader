shader_type spatial;
render_mode cull_back, ambient_light_disabled, specular_disabled;
#include "res://Play/daylight.gdshaderinc"
// Living stone: three painted steps, layers, moss light on top, and veins that
// light up with an element. INSTANCE_CUSTOM: heat, sign glow, seed, wetness.
uniform sampler2D grain : repeat_enable, filter_linear_mipmap;
varying vec3 spot;
varying flat vec4 info;
varying flat vec3 dye;
varying vec3 up;
void vertex(){spot=VERTEX;info=INSTANCE_CUSTOM;dye=COLOR.rgb*COLOR.rgb;up=normalize(mat3(MODEL_MATRIX)*NORMAL);}
void fragment() {
    vec3 n=normalize(up);
    float sun=dot(n,normalize(vec3(-.45,.93,.36)));
    float lit=smoothstep(.0,.14,sun)*.55+smoothstep(.5,.72,sun)*.45;
    vec2 q=vec2(spot.x+spot.z,spot.y);
    float g=texture(grain,q*.31+info.z).r,cell=texture(grain,q*.36+info.z*2.).g;
    float layer=smoothstep(.42,.5,abs(fract(spot.y*2.6+g*.8+info.z)-.5));
    vec3 c=dye*mix(vec3(.34,.3,.46),vec3(1.12,1.05,.94),lit)*(.78+.44*g);
    c*=1.-.28*layer;
    float side=max(0.,dot(normalize(NORMAL),VIEW)),edge=pow(1.-side,3.);
    // An inked rim keeps the block readable on sand and grass alike.
    c*=mix(.3,1.,smoothstep(.1,.36,side));
    float vein=1.-smoothstep(.015,.1,cell);
    float pulse=.8+.2*sin(TIME*3.+spot.y*4.+info.z*7.);
    c=mix(c,vec3(1.9,.62,.1)*(1.+vein),vein*info.x*pulse);
    c+=vec3(1.5,.32,.03)*info.x*.22*(1.-lit)+vec3(1.2,.3,.05)*edge*info.x;
    c=mix(c,vec3(1.6,1.25,.42),vein*info.y*pulse);
    c+=vec3(.9,.65,.18)*info.y*edge*.6;
    if(info.w>.01) {
        // Black glass: no layers, hard facets, a cold rim and one reflection.
        float face=dot(n,normalize(vec3(.35,.55,.75)));
        vec3 g=mix(dye*.35,dye*1.15,smoothstep(.2,.95,face));
        float sweep=smoothstep(.86,1.,sin(spot.y*3.1+spot.x*2.3+info.z*20.-TIME*1.1));
        g+=vec3(.42,.6,.95)*(pow(1.-side,3.)*.55+sweep*.22)*info.w;
        g+=vec3(.75,.88,1.)*smoothstep(.93,.985,abs(face))*.8*info.w;
        c=g;
    }
    ALBEDO=c;
}
void light(){
    if(LIGHT_IS_DIRECTIONAL)DIFFUSE_LIGHT+=daylight(vec3(.5,.57,.72),ATTENUATION);
    else DIFFUSE_LIGHT+=LIGHT_COLOR*ATTENUATION*.3;
}
