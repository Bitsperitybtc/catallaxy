shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
#include "res://Play/cistern.gdshaderinc"
uniform float sense=1.;
uniform int veil=0;
varying vec3 source;
void vertex(){
    source=MODEL_MATRIX[3].xyz-vec3(0.,0.,level);
    float t=.64*clock+source.x;
    float w=UV.y;
    if(veil==0){
        VERTEX.x+=(.069*sin(t*3.48+4.41*w)+.071*sin(8.43*w-t*4.04))*sin(3.14*w);
        VERTEX.z+=.047*sin(12.57*UV.x+2.67*t+5.*w);
    }else if(veil==1){
        VERTEX.x+=UV.y*1.59;
    }
    site=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz-vec3(0.,0.,level);
    facing=MODEL_NORMAL_MATRIX*NORMAL;
}
void fragment(){
    vec2 p=site.xz;
    float h=site.y;
    vec2 d=p-viewing-vec2(0.,h*1.124-1.10);
    float hole=smoothstep(.842,2.411,length(d*vec2(.86,.61)));
    float x=UV.x*2.-1.,y=UV.y;
    float width=1.-abs(x);
    float t=clock*sense;
    vec3 c=vec3(0.);
    float a=0.;
    if(veil==0){
        float shift=source.x+source.z*.3;
        float fall=h-t*5.96;
        vec2 point=vec2(8.43*x+shift,fall);
        float line=oxide(point*vec2(3.18,.318));
        float lace=oxide(point*vec2(1.33,.16)+line*.161);
        float shiver=oxide(point*vec2(9.91,.73)+t*.345);
        float split=oxide(point*vec2(.91,.18)+1.4*line);
        float end=smoothstep(.76,.994,y);
        float flow=gleam(.004,.305,width+lace*.217);
        float tip=smoothstep(.136,.48,lace+.39*line);
        float strand=smoothstep(.026,.431,shiver+split*1.17);
        c=mix(vec3(.096,.386,.546),vec3(.39,.825,.836),.49+.44*line+.53*lace);
        c+=vec3(.381,.373,.295)*(tip+.83*strand+.51*flow);
        c+=vec3(.341,.316,.311)*end*(1.+lace);
        a=clamp(.431+.41*lace+.26*split+.19*line+.54*strand+.24*flow,.0,.974);
        a*=smoothstep(-.032,.094,width+.17*lace);
        a*=.082+.918*hole;
        a*=1.-.49*gleam(.61,1.836,abs(source.z-viewing.y));
    }else if(veil==1){
        // A slant of light from the opening in the rock, or a distant vent.
        float band=oxide(vec2(13.328*UV.x+t*.27,UV.y*.94));
        float fine_ray=oxide(vec2(42.244*UV.x+t*.41,UV.y*.1));
        a=pow(width,1.14)*(.717+.79*band+.51*fine_ray);
        a*=smoothstep(.0,.32,y)*gleam(.48,1.,y);
        c=sense>0.?vec3(1.,.839,.55):vec3(.271,.93,1.);
        a*=sense>0.?.546:.38;
        a*=.073+.927*hole;
    }else{
        // A narrow, curled tongue of spray on each side of the curtain.
        vec2 q=UV*2.-1.;
        float m=oxide(3.7*q-vec2(0.,.59*t));
        float n=oxide(9.8*q+.37*t);
        float dist=length(q*vec2(.9,1.03)+vec2(m*.14,n*.214));
        a=gleam(.2,.938,dist)*(.37+.72*m+.27*n)*(.41+.59*hole);
        c=vec3(.664,.981,.956);
    }
    ALBEDO=linear_ink(c);
    ALPHA=clamp(a,0.,1.);
}
