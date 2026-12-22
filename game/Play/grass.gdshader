shader_type spatial;
render_mode cull_disabled, ambient_light_disabled, specular_disabled, skip_vertex_transform;
#include "res://Play/glade.gdshaderinc"
uniform float wind=1.;
// Feet that part the grass: position, radius.
uniform vec3 walkers[8];
varying vec3 tone;

void vertex(){
    vec3 foot=MODEL_MATRIX[3].xyz;
    float up=UV.y;
    vec3 at=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    // Gusts roll across the meadow as broad bands, the blades tremble inside.
    float gust=swell(foot.xz*.09-vec2(TIME*.55,TIME*.16));
    float bend=(gust*1.25-.3+.12*sin(TIME*3.1+foot.x*2.3+foot.z*1.7))*wind;
    at.xz+=vec2(.9,.32)*bend*up*up*.26;
    for(int i=0;i<8;i++){
        vec2 away=foot.xz-walkers[i].xy;
        float push=1.-smoothstep(walkers[i].z*.35,walkers[i].z,length(away));
        at.xz+=normalize(away+vec2(.001))*push*up*.32;
        at.y-=push*up*.2;
    }
    vec3 base=mix(turf(foot.xz),vec3(.5,.54,.42),frost(foot.xz)*.8);
    tone=mix(base*.8,base*1.13+vec3(.05,.055,.0),up*up*.9+.1*INSTANCE_CUSTOM.x);
    tone+=vec3(.09,.085,.03)*smoothstep(.55,.9,gust)*up*wind;
    tone=mix(tone,tone*vec3(1.16,1.02,.72),INSTANCE_CUSTOM.y);
    tone=overcast(tone,foot.xz,TIME);
    VERTEX=(VIEW_MATRIX*vec4(at,1.)).xyz;
    NORMAL=(VIEW_MATRIX*vec4(0.,1.,0.,0.)).xyz;
}
void fragment(){ALBEDO=to_linear(hour(tone));NORMAL=normalize((VIEW_MATRIX*vec4(0.,1.,0.,0.)).xyz);}
void light(){
    if(LIGHT_IS_DIRECTIONAL)DIFFUSE_LIGHT+=mix(vec3(.34,.44,.6),vec3(1.05,1.02,.94),ATTENUATION);
    else DIFFUSE_LIGHT+=LIGHT_COLOR*ATTENUATION*.3;
}
