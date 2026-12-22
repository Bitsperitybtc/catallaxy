shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, depth_test_disabled, shadows_disabled, fog_disabled;
// Dims the world behind a great spell. Drawn before everything that glows.
uniform float amount=0.;
void vertex() { POSITION=vec4(VERTEX.xy*2.,1.,1.); }
void fragment() {
    float r=length(SCREEN_UV-.5)*1.42;
    ALBEDO=vec3(.018,.012,.075);
    ALPHA=amount*mix(.52,.86,smoothstep(.1,1.,r));
}
