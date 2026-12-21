shader_type spatial;
render_mode unshaded, cull_disabled;
#include "res://Play/cistern.gdshaderinc"
varying float pigment;
varying float part;
varying vec3 scale_col;
void vertex(){
    float phase=clock*(7.67-1.773*INSTANCE_CUSTOM.z)+INSTANCE_CUSTOM.x*9.;
    float k=max(.0,.236-VERTEX.x);
    VERTEX.z+=.187*k*k*sin(phase+2.291*VERTEX.x);
    VERTEX.y+=.078*k*sin(phase*.736+.874);
    if(abs(VERTEX.z)>.22 && VERTEX.x>-.49)VERTEX.y+=.078*sin(phase*1.52);
    pigment=INSTANCE_CUSTOM.y;
    part=VERTEX.x;
    scale_col=COLOR.rgb;
    facing=normalize(MODEL_NORMAL_MATRIX*NORMAL);
    site=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz-vec3(0.,0.,level);
}
void fragment(){
    vec3 n=normalize(facing);
    float sheen=max(0.,dot(n,normalize(vec3(-.2,.96,.46))));
    vec3 glint=mix(vec3(.71,.96,1.),vec3(1.,.693,.37),smoothstep(.59,.83,pigment));
    float light=smoothstep(.16,.76,scale_col.r+scale_col.g*.53);
    vec3 c=scale_col*glint*.83+light*glint*(.26+.54*sheen);
    if(pigment>.48 && sin(part*9.+pigment*9.382)>.33)c*=vec3(1.,.711,.512);
    ALBEDO=linear_ink(c);
}
