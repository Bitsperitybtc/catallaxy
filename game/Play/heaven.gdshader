shader_type sky;
render_mode use_quarter_res_pass;
uniform vec3 haze : source_color=vec3(.7,.82,.86);
uniform float darkness=0.;
float h(vec2 i){return fract(sin(dot(i,vec2(127.1,311.7)))*43758.5453);}
float v(vec2 p){vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);return mix(mix(h(i),h(i+vec2(1.,0.)),f.x),mix(h(i+vec2(0.,1.)),h(i+vec2(1.)),f.x),f.y);}
float heap(vec2 p){return v(p)*.52+v(p*2.1+4.)*.27+v(p*4.3+9.)*.14+v(p*8.9)*.07;}
void sky(){
    float up=max(EYEDIR.y,0.);
    vec3 day=mix(haze,vec3(.16,.42,.74),smoothstep(.0,.55,up));
    day=mix(day,vec3(.09,.28,.6),smoothstep(.45,1.,up));
    // Towers of cloud standing on the horizon, lit from the left.
    vec2 q=vec2(atan(EYEDIR.x,-EYEDIR.z)*5.+TIME*.004,up*11.);
    float body=heap(q*vec2(1.,.8))-up*.75;
    float cloud=smoothstep(.36,.46,body)*smoothstep(.0,.03,up);
    float light=smoothstep(-.05,.13,body-heap((q+vec2(-.16,.2))*vec2(1.,.8))+up*.75);
    day=mix(day,mix(vec3(.62,.74,.86),vec3(1.,.985,.94),light),cloud*.93);
    vec3 night=mix(haze*.5,vec3(.02,.035,.12),smoothstep(0.,.5,up));
    vec2 s=floor(EYEDIR.xz/(EYEDIR.y+.3)*140.);
    night+=step(.9965,h(s))*vec3(.8,.9,1.)*smoothstep(.05,.3,up);
    COLOR=mix(day,night+cloud*.05,darkness);
}
