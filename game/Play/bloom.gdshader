shader_type spatial;
render_mode cull_disabled, ambient_light_disabled, specular_disabled, skip_vertex_transform;
#include "res://Play/glade.gdshaderinc"
uniform float wind=1.;
varying vec3 tone;
void vertex(){
    vec3 foot=MODEL_MATRIX[3].xyz,at=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    float gust=swell(foot.xz*.09-vec2(TIME*.55,TIME*.16));
    at.xz+=vec2(.9,.32)*(gust-.3+.1*sin(TIME*2.6+foot.x*3.))*wind*UV.y*.17;
    // Red channel one marks a petal, which carries the colour of its patch.
    tone=mix(turf(foot.xz)*mix(.8,1.1,UV.y),COLOR.g*INSTANCE_CUSTOM.rgb,COLOR.r);
    tone=mix(tone,vec3(.98,.8,.34),COLOR.b);
    tone=overcast(tone,foot.xz,TIME);
    VERTEX=(VIEW_MATRIX*vec4(at,1.)).xyz;
    NORMAL=(VIEW_MATRIX*vec4(0.,1.,0.,0.)).xyz;
}
void fragment(){ALBEDO=to_linear(hour(tone));NORMAL=normalize((VIEW_MATRIX*vec4(0.,1.,0.,0.)).xyz);}
void light(){
    if(LIGHT_IS_DIRECTIONAL)DIFFUSE_LIGHT+=mix(vec3(.33,.4,.56),vec3(1.05,1.02,.95),ATTENUATION);
    else DIFFUSE_LIGHT+=LIGHT_COLOR*ATTENUATION*.3;
}
