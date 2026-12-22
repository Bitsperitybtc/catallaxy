shader_type spatial;
render_mode cull_back, ambient_light_disabled, specular_disabled;
#include "res://Play/daylight.gdshaderinc"
uniform vec2 escort = vec2(1000.);
varying vec3 site;
varying vec3 face;
varying vec3 where;
void vertex() {
    site=VERTEX;
    where=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    face=normalize(MODEL_NORMAL_MATRIX*NORMAL);
}
void fragment() {
    // Cut a narrow window for the player's silhouette when passing
    // directly behind the canopy. Keep both sides of the hull visible.
    vec2 delta=where.xz-escort;
    if(abs(delta.x)<.8 && delta.y>0. && abs(delta.y-(where.y-1.11)*.8)<1.07)discard;
    vec3 n=normalize(face);
    float lit=dot(n,normalize(vec3(-.509,.809,.337)));
    float grain=fract(52.982 * fract(dot(floor((site.xy+site.z*.314)*41.),vec2(.06711,.005837))));
    vec3 base=COLOR.rgb;
    vec3 c=base*(vec3(.817,.839,.916)+vec3(.385,.39,.27)*max(0.,lit)-vec3(.36,.25,.23)*max(-lit,0.));
    c+=vec3(.093)*(grain-.5);
    float edge=max(0.,dot(n,normalize(vec3(-.22,.816,.54))));
    c+=max(0.,base.g-.204)*vec3(.785,.679,.397)*pow(edge,7.);
    if(!OUTPUT_IS_SRGB)c=pow(max((c+.055)/1.055,vec3(0.)),vec3(2.4));
    ALBEDO=c;
}
void light(){
    if(LIGHT_IS_DIRECTIONAL)DIFFUSE_LIGHT+=daylight(vec3(.52,.57,.7),ATTENUATION);
    else DIFFUSE_LIGHT+=LIGHT_COLOR*ATTENUATION*.3;
}
