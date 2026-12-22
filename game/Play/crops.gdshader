shader_type spatial;
render_mode cull_disabled, ambient_light_disabled, specular_disabled;
#include "res://Play/daylight.gdshaderinc"
uniform vec4 passage[16];
uniform int feet=0;
uniform float rest=1.;
uniform float clock=0.;
uniform float evening=0.;
varying vec3 c;
void vertex() {
    vec2 p=VERTEX.xz;
    float light=sin(.591*p.x+1.047*p.y-1.773*clock);
    float drift=.71*sin(p.x*2.93+p.y*.736-4.137*clock)+.99*light;
    VERTEX.x+=.128*drift*VERTEX.y*VERTEX.y;
    VERTEX.z+=.047*drift*VERTEX.y;
    float tip=smoothstep(.014,.713,VERTEX.y);
    float tall=rest;
    float wind=0.;
    for(int i=0;i<min(16,feet);i++){
        vec4 foot=passage[i];
        vec2 diff=p-foot.xy;
        float avoid=smoothstep(.31*foot.z,foot.z,length(diff));
        if(avoid<tall){tall=avoid;wind=diff.x+.77*foot.w;}
    }
    VERTEX.x+=(1.-tall)*VERTEX.y*.26*clamp(wind,-1.,1.);
    VERTEX.z+=(1.-tall)*VERTEX.y*.129;
    VERTEX.y*=mix(.078,1.,tall);
    c=COLOR.rgb*mix(vec3(.423,.391,.217),vec3(1.047,.941,.718),tip);
    if(COLOR.b>COLOR.r)c=COLOR.rgb*(.846+.241*tip);
    c+=vec3(.113,.066,.013)*light+.053*drift;
}
void fragment() {
    vec3 out_paint=c*(1.-.33*evening);
    if(!OUTPUT_IS_SRGB)out_paint=pow(max((out_paint+.055)/1.055,vec3(.0)),vec3(2.4));
    ALBEDO=out_paint;
}
void light(){
    if(LIGHT_IS_DIRECTIONAL)DIFFUSE_LIGHT+=daylight(vec3(.45,.5,.62),ATTENUATION);
    else DIFFUSE_LIGHT+=LIGHT_COLOR*ATTENUATION*.3;
}
