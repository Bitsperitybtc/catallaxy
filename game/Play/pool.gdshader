shader_type spatial;
render_mode ambient_light_disabled, specular_disabled;
#include "res://Play/glade.gdshaderinc"
// Shallow, clear water. Red is one in the middle and zero at the rim.
varying vec2 spot;
void vertex(){spot=(MODEL_MATRIX*vec4(VERTEX,1.)).xz;}
float web(vec2 p){return 1.-abs(swell(p)*2.-1.);}
void fragment(){
    float deep=smoothstep(.0,.75,COLOR.r);
    vec2 drift=vec2(TIME*.21,TIME*.13);
    vec3 bed=mix(vec3(.47,.55,.42),vec3(.33,.45,.42),swell(spot*3.1));
    vec3 c=mix(bed,vec3(.13,.47,.56),.35+.55*deep);
    float net=web(spot*1.7+drift)*web(spot*2.3-drift.yx+4.);
    c+=vec3(.3,.42,.36)*smoothstep(.62,.95,net)*(1.-.5*deep);
    float sky_glint=smoothstep(.8,.97,web(spot*vec2(.7,2.6)+drift*1.4));
    c+=vec3(.5,.55,.5)*sky_glint*deep*.55;
    float edge=COLOR.r+.05*sin(TIME*1.3+spot.x*2.+spot.y*3.);
    c=mix(c,vec3(.88,.96,.92),(1.-smoothstep(.03,.1,edge))*.7);
    ALBEDO=to_linear(hour(overcast(c,spot,TIME)));
}
void light(){
    if(LIGHT_IS_DIRECTIONAL)DIFFUSE_LIGHT+=mix(vec3(.42,.52,.68),vec3(1.05,1.03,.96),ATTENUATION);
    else DIFFUSE_LIGHT+=LIGHT_COLOR*ATTENUATION*.4;
}
