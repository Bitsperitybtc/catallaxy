shader_type spatial;
render_mode unshaded, shadows_disabled, fog_disabled;

varying vec3 world;
varying vec3 facing;

float grain(vec2 v) {
    vec3 n=fract(v.xyx*vec3(.11369,.13787,.09987));
    n+=dot(n,n.yzx+19.19);
    return fract((n.x+n.y)*n.z);
}
void vertex(){
    world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    facing=(MODEL_MATRIX*vec4(NORMAL,0.)).xyz;
}

void fragment() {
    vec3 sun=normalize(vec3(-.25,.84,-.19));
    float warm=clamp(dot(facing,sun),-.17,1.);
    float edge=smoothstep(.35,.91,warm);
    float grainy=grain(floor(world.xz*78.+vec2(0.,world.y*42.)))*.082;
    float faraway=smoothstep(8.,21.,-world.z);
    float mist=faraway*.43+.13;
    vec3 paint=COLOR.rgb;
    vec3 shadow=vec3(.57,.76,.98);
    vec3 lit=vec3(1.33,1.1,.88);
    paint=paint*mix(shadow,lit,.273+.618*warm)+edge*vec3(.23,.135,.041);
    paint+=grainy-.041;
    vec3 fog=mix(vec3(.77,.819,.894),vec3(.976,.759,.651),faraway);
    paint=mix(paint,fog,mist);
    float haze=exp(-length((SCREEN_UV-vec2(.542,.257))*vec2(1.78,1.))*6.34);
    paint=mix(paint,vec3(1.,.809,.55),.64*haze);
    paint+=vec3(.165,.102,.018)*haze;
    ALBEDO=OUTPUT_IS_SRGB?paint:pow(max(vec3(.02),paint),vec3(2.2));
}
