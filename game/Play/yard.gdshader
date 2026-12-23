shader_type spatial;
render_mode ambient_light_disabled, specular_disabled;
#include "res://Play/glade.gdshaderinc"
// Metres to the path in red and to the creek in green, five at most.
uniform sampler2D mask : filter_linear, repeat_disable;
varying vec2 world;
void vertex(){world=(MODEL_MATRIX*vec4(VERTEX,1.)).xz;}
void fragment(){
    vec2 far=texture(mask,world/64.+.5).rg*5.1;
    far+=max(max(abs(world.x),abs(world.y))-32.,0.);
    vec3 c=mix(sward(world),earth(world),1.-smoothstep(.7,2.,far.r+(swell(world*.9)-.5)*1.1));
    float shore=far.g+(swell(world*1.7)-.5)*.4;
    vec3 water=stream(world,1.-shore/1.3,TIME);
    c=mix(c,vec3(.52,.47,.38),1.-smoothstep(1.35,1.9,shore));
    c=mix(c,water,1.-smoothstep(1.2,1.4,shore));
    ALBEDO=to_linear(hour(overcast(c,world,TIME)));
}
void light(){
    if(LIGHT_IS_DIRECTIONAL)DIFFUSE_LIGHT+=mix(vec3(.34,.44,.6),vec3(1.),ATTENUATION);
    else DIFFUSE_LIGHT+=LIGHT_COLOR*ATTENUATION*.3;
}
