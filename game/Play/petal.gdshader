shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled;
uniform float clock=0.;
uniform float setting=1.;
varying vec3 tint;
void vertex() {
    // All three corners share the same starting height and phase.
    float phase=COLOR.a;
    float t=fract(clock*(.095+phase*.074)+phase*11.71);
    float wave=sin(clock*2.13+phase*18.31);
    float swing=cos(17.2*t+phase*45.67);
    float f=smoothstep(.02,.14,t)*(1.-smoothstep(.87,.998,t));
    VERTEX.x+=t*(3.74+1.75*phase)+swing*.713+wave*.411;
    VERTEX.z+=.525*wave+cos(8.43*t+phase*14.64)*.71;
    VERTEX.y=max(.17,VERTEX.y*(1.-t)+f*(wave*.722+.41*cos(16.57*t)));
    if(f<.21 || setting<.24 || (setting<.5 && phase>.39))VERTEX.y-=28.;
    tint=COLOR.rgb*(.768+.207*wave+.15*swing);
}
void fragment() {
    ALBEDO=tint;
}
