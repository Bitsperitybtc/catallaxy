shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
#include "res://Play/cistern.gdshaderinc"
uniform int gesture;
uniform float span;
uniform float elapsed;
uniform vec2 direction;
varying float shine;
varying float height;
varying float wash;
void vertex(){
    vec4 seed=INSTANCE_CUSTOM;
    float t=clamp((elapsed-seed.z*.191)*1.267,.0,1.);
    float angle=seed.x*6.2831853;
    vec2 d=vec2(cos(angle),sin(angle));
    float r=gesture==4?span*(seed.y*.913+.086)*(.61+.724*t):
       gesture==2?7.46+t*6.4+seed.y*1.26:gesture==3?12.42-t*10.4-3.63*seed.y:span*t*.71+seed.y*1.31;
    vec2 pos=d*r;
    if(gesture==1){
        vec2 lateral=vec2(direction.y,-direction.x);
        pos=direction*(seed.x-.5)*32.+lateral*sign(seed.y-.5)*(2.66+t*seed.z*1.78+seed.w*.56);
    }
    if(gesture==3 && dot(d,direction)>.671)t=1.;
    if(gesture==4)angle+=.76*t;
    pos+=vec2(.367*sin(seed.x*78.+4.*t),.261*cos(seed.y*51.+4.33*t));
    float h=(gesture==4?1.7+6.*seed.w:.7+3.16*seed.w)*4.*t*(1.-t)+.19;
    float radius=(.114+seed.z*seed.z*.41)*smoothstep(.0,.091,t)*gleam(.61,1.,t);
    vec3 origin=MODEL_MATRIX[3].xyz+vec3(pos.x,h,pos.y);
    vec2 off=(UV-.5)*radius;
    float turn=.338*sin(angle+t*6.);
    off=mat2(vec2(cos(turn),sin(turn)),vec2(-sin(turn),cos(turn)))*off;
    POSITION=PROJECTION_MATRIX*(VIEW_MATRIX*vec4(origin,1.)+vec4(off.x,-off.y*1.431,0.,0.));
    shine=seed.z;height=t;wash=seed.w;
    site=origin-vec3(0.,0.,level);
    facing=NORMAL;
}
void fragment(){
    vec2 p=UV*2.-1.;
    float d=length(p);
    float tip=gleam(.018,.19,abs(d-.537));
    float dash=gleam(.031,.523,d);
    float ref=gleam(.081,.277,length(p+vec2(.252,.266)));
    float ray=gleam(.007,.086,abs(p.x*p.y))*gleam(.03,.971,d);
    float age=gleam(.643,1.,height);
    float white=tip*.62+dash*.39+ref*.87;
    vec3 c=gesture==4?mix(vec3(1.,.48,.13),vec3(1.,.971,.58),wash):mix(vec3(.39,.807,1.),vec3(.651,1.,.923),wash);
    c+=white*.67+ray*.451;
    ALBEDO=linear_ink(c);
    ALPHA=clamp(age*(white+ray*shine),0.,.976);
}
