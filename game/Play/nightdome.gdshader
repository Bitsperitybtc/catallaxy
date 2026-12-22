shader_type spatial;
render_mode unshaded, cull_back, depth_draw_never, shadows_disabled, fog_disabled, blend_premul_alpha;
// A bell of night. From outside it is solid, whoever may look in sees through.
// x growth, y open, z hostile, w seed
instance uniform vec4 state=vec4(1.,0.,0.,0.);
varying vec3 spot;
float hash(vec3 p){return fract(sin(dot(p,vec3(12.99,78.23,37.72)))*43758.55);}
float cloud(vec3 p) {
    vec3 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);
    float a=mix(mix(mix(hash(i),hash(i+vec3(1,0,0)),f.x),mix(hash(i+vec3(0,1,0)),hash(i+vec3(1,1,0)),f.x),f.y),
        mix(mix(hash(i+vec3(0,0,1)),hash(i+vec3(1,0,1)),f.x),mix(hash(i+vec3(0,1,1)),hash(i+vec3(1,1,1)),f.x),f.y),f.z);
    return a;
}
void vertex(){spot=VERTEX;}
void fragment() {
    float face=clamp(dot(normalize(NORMAL),VIEW),0.,1.);
    float rim=pow(1.-face,2.4);
    vec3 q=spot*2.3+vec3(TIME*.05,state.w*9.,-TIME*.035);
    float n=cloud(q)*.6+cloud(q*2.3+4.)*.3+cloud(q*5.1)*.12;
    float veil=smoothstep(.38,.78,n);
    vec3 moon=mix(vec3(.42,.56,.86),vec3(.95,.16,.2),state.z);
    vec3 body=mix(vec3(.008,.011,.026),vec3(.04,.045,.15),veil);
    // Fixed stars, they twinkle one by one.
    vec3 cell=floor(spot*19.);
    float pick=step(.985,hash(cell+floor(state.w*50.)));
    float star=pick*(1.-smoothstep(.1,.32,length(fract(spot*19.)-.5)))*(.45+.55*sin(TIME*2.+hash(cell)*40.));
    float foot=1.-smoothstep(0.,.16,spot.y);
    float shut=.97,see=.74+.12*veil+.12*rim;
    float cover=mix(shut,see,state.y);
    vec3 light=body*cover+moon*(rim*mix(.5,.16,state.y)+foot*.1)+vec3(.85,.92,1.)*star*mix(.9,.5,state.y);
    ALBEDO=light*state.x;ALPHA=clamp((cover+rim*.3)*state.x,0.,1.);
}
