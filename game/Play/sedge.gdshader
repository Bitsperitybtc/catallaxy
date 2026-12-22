shader_type spatial;
render_mode cull_disabled, ambient_light_disabled, specular_disabled;
#include "res://Play/daylight.gdshaderinc"
uniform vec4 neighbours[16];
uniform int feet=0;
uniform float wind=1.;
uniform float clock=0.;
uniform float dark=0.;
uniform float conceal=1.;
varying vec3 pigment;
void vertex() {
    vec2 p=VERTEX.xz;
    float t=clock*wind;
    float k=COLOR.a;
    vec3 tint=COLOR.rgb;
    float shadow=sin(.563*p.x+.302*p.y+.311*t);
    float shiver=sin(p.x*.84+p.y*1.73-t*1.738)+.551*sin(1.331*p.x+p.y*.511+t*2.159);
    if(k<.34){
        float h=VERTEX.y;
        VERTEX.x+=(.119+.089*shiver)*h*h;
        VERTEX.z+=.048*shiver*h;
        float reach=conceal;
        float lean=0.;
        for(int i=0;i<min(16,feet);i++){
            vec4 unit=neighbours[i];
            vec2 d=p-unit.xy;
            float avoid=smoothstep(.259*unit.z,unit.z,length(d));
            if(avoid<reach){ reach=avoid; lean=d.x+unit.w; }
        }
        VERTEX.x+=(1.-reach)*h*clamp(lean,-1.,1.)*.311;
        VERTEX.z+=h*.218*(1.-reach);
        VERTEX.y*=mix(.061,1.,reach);
        float top=smoothstep(.036,1.187,h);
        tint=mix(vec3(.151,.236,.153),tint,smoothstep(.0,.591,h));
        tint*=mix(vec3(.638,.712,.625),vec3(1.111,1.019,.89),top);
        tint+=.067*shadow+.061*shiver;
        tint*=mix(vec3(1.),vec3(.417,.483,.701),dark);
    }else{
        VERTEX.y+=.0081*shiver+.0063*shadow;
        tint+=.061*shiver;
        if(k<.58){
            tint=tint*vec3(.87,.968,1.127)+vec3(.022,.03,.039)*shadow;
            tint*=mix(vec3(1.),vec3(.463,.666,.776),dark);
        }else{
            float glow=.699+.327*sin(t*1.232+p.x*.916+p.y*.731);
            tint*=1.067+.102*shadow+.196*glow*dark;
            tint+=vec3(.062,.146,.119)*glow*dark;
        }
    }
    pigment=tint;
}
void fragment() {
    vec3 c=pigment;
    if(!OUTPUT_IS_SRGB)c=pow(max((c+.055)/1.055,vec3(.0)),vec3(2.4));
    ALBEDO=c;
}
void light(){
    if(LIGHT_IS_DIRECTIONAL)DIFFUSE_LIGHT+=daylight(vec3(.42,.5,.62),ATTENUATION);
    else DIFFUSE_LIGHT+=LIGHT_COLOR*ATTENUATION*.3;
}
