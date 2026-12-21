shader_type spatial;
render_mode unshaded, cull_back, depth_draw_never, shadows_disabled;
#include "res://Play/cistern.gdshaderinc"
uniform float side;
uniform float reached;
void vertex(){
    site=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz-vec3(0.,0.,level);
    facing=NORMAL;
}
void fragment(){
    vec2 p=site.xz;
    float current=side<.5?response.x:response.y;
    float path=COLOR.a;
    float roll=path*32.1-1.11*clock;
    float r=bed(relief(p));
    if(r<-.022)discard;
    float effect=gleam(.0,.051,abs(current-path))*step(.001,current)*(1.-step(.999,current));
    float wet=step(path-.004,current)*step(.001,current);
    float bright=smoothstep(.04,.31,fract(roll))*gleam(.47,.95,fract(roll));
    float clear=oxide(p*9.41+clock*.86);
    vec3 drop=side<.5?vec3(.39,1.,.693):vec3(.341,.694,1.);
    vec3 body=mix(vec3(.157,.224,.251),drop*(.711+.216*bright+.214*clear),wet);
    body+=drop*(.766*effect+reached*.132);
    ALBEDO=linear_ink(body);
    ALPHA=.62+.33*wet;
}
