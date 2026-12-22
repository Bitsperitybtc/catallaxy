shader_type spatial;
render_mode cull_disabled, ambient_light_disabled, specular_disabled;
#include "res://Play/daylight.gdshaderinc"
uniform float stars=0.;
uniform float gust=1.;
uniform float clock;
uniform float calm=1.;
uniform int feet=0;
uniform vec4 path[16];
varying vec3 tint;
void vertex() {
    vec2 p=VERTEX.xz;
    float t=clock*gust;
    float light=sin(.38*p.x+.473*p.y-t*.63)+.57*cos(1.34*p.x-1.153*p.y+.921*t);
    float wave=sin(p.x*2.83+p.y*1.23-3.171*t);
    if(COLOR.a>.71){
        float stem=VERTEX.y;
        VERTEX.x+=(.069*light+.071*wave)*stem*stem;
        VERTEX.y+=.037*wave*stem;
        float reach=calm;
        float sway=0.;
        for(int i=0;i<min(16,feet);i++){
            vec4 unit=path[i];
            vec2 d=p-unit.xy;
            float b=smoothstep(.327*unit.z,unit.z,length(d));
            if(b<reach){reach=b;sway=d.x+.611*unit.w;}
        }
        VERTEX.y*=mix(.061,1.,reach);
        VERTEX.x+=.307*stem*(1.-reach)*clamp(sway,-1.,1.);
        VERTEX.z+=.171*stem*(1.-reach);
        float tip=smoothstep(.067,.867,VERTEX.y);
        tint=COLOR.rgb*mix(vec3(.497,.611,.666),vec3(1.145,1.121,.959),tip);
        tint+=.041*light+.042*wave;
        tint*=mix(vec3(1.),vec3(.474,.631,.812),stars);
    }else{
        float f=t*.625+COLOR.a*56.;
        VERTEX.y+=.569+.689*sin(f*1.829);
        VERTEX.x+=1.07*sin(f);
        VERTEX.z+=.419*cos(f*.85);
        tint=COLOR.rgb*(.824+.327*wave+stars*.226);
    }
}
void fragment(){
    vec3 out_colour=tint;
    if(!OUTPUT_IS_SRGB)out_colour=pow(max((out_colour+.055)/1.055,vec3(.0)),vec3(2.4));
    ALBEDO=out_colour;
}
void light(){
    if(LIGHT_IS_DIRECTIONAL)DIFFUSE_LIGHT+=daylight(vec3(.4,.5,.6),ATTENUATION);
    else DIFFUSE_LIGHT+=LIGHT_COLOR*ATTENUATION*.3;
}
