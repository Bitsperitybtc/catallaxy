shader_type spatial;
render_mode cull_back, ambient_light_disabled, specular_disabled;
#include "res://Play/daylight.gdshaderinc"
uniform sampler2D grain : repeat_enable, filter_nearest;
uniform float aerial = 0.0;
uniform float hidden = 0.0;
uniform float darkness = 0.0;
uniform float cloud_time = 0.0;
varying vec3 site;
varying float elevation;
varying vec3 face;

float n(ivec2 cell) {
    return texelFetch(grain, cell & ivec2(255), 0).r - 0.5;
}
float paint(vec2 p) {
    ivec2 cell=ivec2(floor(p));
    vec2 f=fract(p);
    return mix(mix(n(cell),n(cell+ivec2(1,0)),f.x),
        mix(n(cell+ivec2(0,1)),n(cell+ivec2(1)),f.x),f.y);
}
void vertex() {
    site=VERTEX;
    elevation=(MODEL_MATRIX*vec4(VERTEX,1.)).y;
    face=normalize(MODEL_NORMAL_MATRIX*NORMAL);
}
void fragment() {
    if(hidden>.01 && elevation>.94+(1.-hidden)*12.4)discard;
    vec2 xy=site.xz+site.y*vec2(.31,-.795);
    float dirt=paint(5.1*xy)*.37+paint(1.71*xy)*.58+paint(.363*xy);
    float graininess=paint(xy*23.)*.5;
    float wash=paint(14.*xy)*.27+dirt+graininess*.33;
    vec3 base=COLOR.rgb;
    float slope=dot(face,normalize(vec3(-.69,.781,.274)));
    float lit=clamp(slope+.072*wash,0.,1.);
    float shady=clamp(-slope+.093*wash,0.,1.);
    vec3 c=base*(vec3(.817,.839,.916)+vec3(.38,.334,.27)*lit-vec3(.24,.227,.187)*shady);
    c+=(vec3(.07,.058,.046)*dirt+vec3(.05)*graininess+paint(11.4*xy)*.071);
    if(aerial>.1) {
        float z=smoothstep(-6.,28.,-site.z);
        vec3 blue=vec3(.73,.827,.901);
        float cloud=paint(xy*.134+vec2(cloud_time*.35,.7))+.22*dirt+.17*paint(xy*.612);
        float mist=clamp(.17+z*.44+cloud*.47,0.,.89);
        c=mix(c*vec3(.956,1.,1.069),blue,mist);
        c=mix(c,vec3(.819,.91,1.),smoothstep(.262,.54,cloud)*.48);
    }
    else {
        c*=.77+.23*smoothstep(-.13,.77,site.y);
        float plants=clamp((face.y-.5)*1.23+wash-.13,0.,1.)*(1.-smoothstep(530.,550.,site.x));
        c=mix(c,vec3(.35,.46,.217),plants*.316);
        if(site.y>1.3 && site.x>560.)
            c=mix(c,vec3(.801,.879,.923),clamp(face.y*.82+wash-.593,0.,1.)*.56);
    }
    c*=mix(vec3(1.),vec3(.543,.652,.896),darkness);
    if(!OUTPUT_IS_SRGB)c=pow(max((c+.055)/1.055,vec3(.0)),vec3(2.4));
    ALBEDO=c;
}
void light(){
    if(LIGHT_IS_DIRECTIONAL)DIFFUSE_LIGHT+=daylight(vec3(.5,.57,.72),ATTENUATION);
    else DIFFUSE_LIGHT+=LIGHT_COLOR*ATTENUATION*.3;
}
