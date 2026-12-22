shader_type spatial;
render_mode cull_disabled, ambient_light_disabled, specular_disabled;
#include "res://Play/glade.gdshaderinc"
uniform sampler2D twig : filter_linear_mipmap, repeat_disable;
uniform float wind=1.;
// Leaves over somebody dissolve in a fine grid instead of hiding them.
instance uniform float veil=0.;
instance uniform float rime=0.;
instance uniform vec3 low=vec3(.16,.36,.27);
instance uniform vec3 high=vec3(.6,.72,.3);
varying vec3 round_normal;
varying float bark;
varying vec2 spot;

void vertex(){
    vec3 at=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    bark=COLOR.b;spot=at.xz;
    float gust=swell(at.xz*.07-vec2(TIME*.55,TIME*.16));
    vec3 sway=vec3(.9,0.,.32)*(gust-.35)*.2*COLOR.a+vec3(sin(TIME*2.2+at.x*2.+at.y*3.),cos(TIME*1.9+at.z*2.4),0.)*.028*(1.-bark);
    VERTEX+=(inverse(mat3(MODEL_MATRIX))*sway)*wind;
    round_normal=normalize(mat3(VIEW_MATRIX)*mat3(MODEL_MATRIX)*NORMAL);
}
float grid(vec2 p){
    ivec2 q=ivec2(p)&ivec2(3);
    int v[16]={0,8,2,10,12,4,14,6,3,11,1,9,15,7,13,5};
    return (float(v[q.y*4+q.x])+.5)/16.;
}
void fragment(){
    NORMAL=normalize(round_normal);
    if(!IN_SHADOW_PASS && veil>grid(FRAGCOORD.xy))discard;
    if(bark>.5){
        float grain=swell(vec2(UV.x*9.,UV.y*2.4))*.6+swell(UV*vec2(26.,7.))*.4;
        ALBEDO=to_linear(hour(mix(vec3(.24,.19,.2),vec3(.55,.42,.33),grain)*(.7+.4*COLOR.r)));
    }else if(bark>.25){
        ALBEDO=to_linear(hour(vec3(.8,.17,.12)));
    }else{
        ALPHA=texture(twig,UV).a;ALPHA_SCISSOR_THRESHOLD=.42;
        float vein=texture(twig,UV).r;
        float t=clamp(COLOR.r*.86+COLOR.g*.26-.08,0.,1.);
        vec3 c=mix(low,high,smoothstep(.08,.92,t));
        c=mix(c,vec3(.9,.95,1.05),rime*smoothstep(.5,.78,t+(vein-.5)*.45));
        ALBEDO=to_linear(hour(overcast(c*(.86+.24*vein),spot,TIME)));
    }
}
void light(){
    if(LIGHT_IS_DIRECTIONAL){
        float d=dot(NORMAL,LIGHT)*.5+.5;
        // Two painted tones with a soft seam, and light through thin leaves.
        float lit=(smoothstep(.34,.56,d)*.62+smoothstep(.62,.86,d)*.38)*mix(.35,1.,ATTENUATION);
        float through=pow(max(dot(VIEW,-LIGHT),0.),2.)*(1.-bark)*.5;
        DIFFUSE_LIGHT+=mix(vec3(.36,.45,.62),vec3(1.16,1.09,.95),lit)+vec3(.5,.48,.12)*through*ATTENUATION;
    }else DIFFUSE_LIGHT+=LIGHT_COLOR*ATTENUATION*.25;
}
