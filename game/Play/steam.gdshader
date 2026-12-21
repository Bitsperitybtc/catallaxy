shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;

// A plane in the wheel's wake. The axle and bucket tips occlude it in 3D.
uniform float age;
uniform float dusk;
uniform sampler2D grain : repeat_enable, filter_nearest;
float hash_at(ivec2 cell) {
    return texelFetch(grain,cell & ivec2(255),0).r;
}
float drift(vec2 p) {
    ivec2 a=ivec2(floor(p));
    vec2 b=smoothstep(vec2(0.),vec2(1.),fract(p));
    return mix(mix(hash_at(a),hash_at(a+ivec2(1,0)),b.x),
               mix(hash_at(a+ivec2(0,1)),hash_at(a+ivec2(1,1)),b.x),b.y);
}
void fragment() {
    float h=1.-UV.y;
    vec2 p=vec2(UV.x-.5,h);
    vec2 up=vec2(age*.15,age*.34);
    float curl=drift(p*vec2(5.,3.)-up);
    float lean=.13*h+.14*sin(h*5.-age*.54)*h;
    float center=p.x-lean+.25*(curl-.42);
    float rim=1.-smoothstep(.082+.034*h,.191+.247*h,abs(center));
    float taper=smoothstep(.03,.24,h)*(1.-smoothstep(.51,.973,h));
    vec2 w=p*vec2(12.,7.)-up*3.1+vec2(curl,1.-curl)*1.62;
    float cloud=.56*curl+.29*drift(w)+.15*drift(w*2.15);
    float vapour=rim*taper*smoothstep(.27,.75,cloud);
    float streak=h-.26*p.x+.016*sin(p.x*3.+age*.42);
    float light=1.-smoothstep(.012,.148,abs(streak-.514));
    light+=.61*(1.-smoothstep(.0,.06,abs(streak-.69)));
    vec3 glow=mix(vec3(.871,.943,.969),vec3(1.,.844,.616),dusk);
    glow+=dusk*light*vec3(.57,.247,.067);
    if (!OUTPUT_IS_SRGB)glow=pow((glow+.055)/1.055,vec3(2.4));
    ALBEDO=glow;
    ALPHA=vapour*(.45+dusk*(.13+.39*light))*(1.-smoothstep(.41,.498,abs(p.x)));
}
