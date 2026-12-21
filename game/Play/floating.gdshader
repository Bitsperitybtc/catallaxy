shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
#include "res://Play/cistern.gdshaderinc"
varying vec4 bubble;
varying float stage;
void vertex(){
    bubble=INSTANCE_CUSTOM;
    vec3 loc=MODEL_MATRIX[3].xyz;
    float t=clock*bubble.y+bubble.x;
    stage=fract(t);
    vec3 v=loc+vec3(.156*sin(7.*t+loc.x),bubble.z*stage,.16*cos(7.*t+loc.x));
    float size=(.48+.38*sin(6.51*t+loc.z))*smoothstep(.0,.11,stage)*(1.-smoothstep(.87,1.,stage));
    VERTEX+=vec3(.0);
    vec2 off=(UV-.5)*size*bubble.w;
    POSITION=PROJECTION_MATRIX*(VIEW_MATRIX*vec4(v,1.)+vec4(off.x,-off.y*1.08,0.,0.));
    site=v-vec3(0.,0.,level);
    facing=NORMAL;
}
void fragment(){
    vec2 p=UV*2.-1.;
    float d=length(p);
    float rim=gleam(.014,.192,abs(d-.52));
    float flare=gleam(.11,.29,length(p-vec2(-.267,-.28)));
    float pulse=gleam(.1,.77,d);
    float star=gleam(.06,.12,min(abs(p.x),abs(p.y)))*gleam(.07,.87,d);
    float spritz=gleam(.05,.313,bubble.w);
    vec3 c=mix(vec3(.41,.928,.991),vec3(1.,.839,.37),spritz);
    c+=rim*.36+flare*.55;
    ALBEDO=linear_ink(c);
    ALPHA=clamp((.36*pulse+.65*rim+.87*flare+star*spritz)*(1.-smoothstep(.9,1.,stage)),0.,1.);
}
