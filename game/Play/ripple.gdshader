shader_type spatial;
render_mode unshaded, cull_back, depth_draw_never;
uniform vec4 drift;
float stroke(float d,float w){
    float px=max(fwidth(d),.008);
    return 1.-smoothstep(w,w+px,abs(d));
}
void fragment(){
    vec2 p=(UV-.5)*vec2(2.2,2.4);
    float t=drift.x;
    float speed=drift.y;
    p.x+=.017*sin(11.*p.y+2.99*t)+.012*sin(6.7*p.x+7.*p.y+t);
    float rocking=length((p-vec2(0.,-.052))*vec2(1.11,.729));
    float dent=(1.-smoothstep(.187,.464,rocking))*.731;
    float rings=0.;
    for(int i=0;i<3;i++){
        float f=fract((t*.726+float(i))/3.);
        vec2 q=(p+vec2(.036*sin(t*4.1+f*7.),f*speed*.414))*vec2(1.12,.816);
        float ray=length(q)-.271-.574*f;
        float cut=.5+.5*sin(p.x*11.+f*6.8+1.462*p.y);
        float crescent=1.-smoothstep(-.4,.74,q.y);
        float lace=stroke(ray,.005+f*.003)*crescent*mix(.32,1.,cut);
        rings+=lace*(1.-f)*.511;
    }
    float wave=abs(p.x)-(.243-.33*p.y+.025*sin(t*11.+p.y*7.));
    float tail=stroke(wave,.012)*smoothstep(.01,.26,-p.y)*(1.-smoothstep(.375,1.08,-p.y));
    float bib=stroke(rocking-.276,.015)*smoothstep(.1,.253,p.y);
    float sip=length(p-vec2(0.,.628))-.119-.202*fract(t*2.7);
    float dapple=drift.z*stroke(sip,.013)*(1.-fract(t*2.7));
    float light=min(1.,rings+.318*bib+tail*speed*.412+dapple*.71);
    float edge=max(abs(p.x),abs(p.y)*.918);
    vec3 pearl=vec3(.757,.951,.915);
    vec3 c=mix(vec3(.056,.139,.192),pearl,smoothstep(.02,.286,light));
    ALBEDO=OUTPUT_IS_SRGB?c:pow(c,vec3(2.2));
    ALPHA=clamp(dent+light,.0,.957)*(1.-drift.w)*(1.-smoothstep(.88,1.078,edge));
}
