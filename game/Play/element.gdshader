shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled, blend_premul_alpha;
// The large bodies: burning spheres, columns of water, whirlwinds, pools,
// bubbles and running walls. One mode per material.
uniform int mode=0;
uniform sampler2D grain : repeat_enable, filter_linear_mipmap;
instance uniform vec4 tint : source_color=vec4(1.);
// x life or alpha, y seed, z and w depend on the mode
instance uniform vec4 state=vec4(1.,0.,0.,0.);
varying float bump;
varying vec3 spot;

void vertex() {
    vec3 v=VERTEX;spot=VERTEX;
    float t=TIME;
    if(mode==0) {
        vec2 q=vec2(atan(v.z,v.x)*.3183,v.y*.35);
        float n=textureLod(grain,q*.7+vec2(state.y,-t*.35),0.).r;
        float m=textureLod(grain,q*1.7+vec2(-t*.2,state.y-t*.6),0.).b;
        bump=n*.65+m*.35;
        v+=NORMAL*(bump-.42)*state.w;
    } else if(mode==1) {
        // Water widens at the crown and breathes.
        float h=v.y;
        float flare=.72+.1*sin(h*7.-t*9.+state.y)+.62*pow(h,3.);
        v.xz*=flare;
    } else if(mode==2) {
        float h=v.y;
        v.xz*=mix(.3,1.,pow(h,1.25))*(1.+.07*sin(h*9.-t*7.+state.y*5.));
        v.x+=.2*sin(h*3.1+t*3.1+state.y)*h;v.z+=.2*cos(h*2.7+t*2.6+state.y)*h;
    } else if(mode==4) {
        v+=NORMAL*.025*sin(v.y*8.+t*4.+state.y);
    } else if(mode==5) {
        v.xz*=1.+.12*v.y;
    }
    VERTEX=v;
}
vec3 hot(vec3 c,float h) {
    // Coal, ember, yellow heart, white core. Only warm colours pass the yellow.
    vec3 warm=c*1.45+max(0.,c.r-c.b)*vec3(.12,.4,.0);
    vec3 top=mix(warm,vec3(1.,.97,.78),.72)*1.65;
    if(h<.34)return mix(c*c*vec3(.34,.22,.3),c*1.1,h/.34);
    if(h<.68)return mix(c*1.1,warm,(h-.34)/.34);
    return mix(warm,top,min(1.,(h-.68)/.32));
}
void fragment() {
    vec3 c=tint.rgb,light=vec3(0.);
    float cover=0.,t=TIME;
    float face=abs(dot(normalize(NORMAL),VIEW));
    if(mode==0) {
        // state.z dissolves the sphere from its dark spots
        // Fine noise per pixel: rolling fire with a dark crust, never a smooth shell.
        vec2 q=vec2(atan(spot.z,spot.x)*.3183,spot.y*.42);
        float n=texture(grain,q*vec2(1.,1.3)+vec2(state.y,-t*.42)).r;
        float m=texture(grain,q*vec2(3.,3.4)+vec2(state.y*2.,-t*.8)).b;
        float cell=texture(grain,q*vec2(1.,1.1)+vec2(-state.y,-t*.3)).g;
        float f=n*.55+m*.3+bump*.25;
        float gone=smoothstep(state.z-.02,state.z+.05,f+.1);
        float rim=smoothstep(state.z+.16,state.z+.02,f+.1);
        float h=clamp((f-.34)*1.9+face*.36-state.z*.55+(1.-smoothstep(0.,.22,cell))*.22,0.,1.);
        light=hot(c,h)*gone+hot(c,.8)*rim*gone*.6;cover=gone*.96;
    } else if(mode==1) {
        float u=UV.x,h=1.-UV.y;
        float n=texture(grain,vec2(u*2.+state.w*h,h*.55-t*1.5+state.y)).r;
        float m=texture(grain,vec2(u*5.,h*1.3-t*2.4+state.y)).b;
        float top=1.-smoothstep(state.z-.3,state.z,h+(n-.5)*.5);
        float foam=smoothstep(.66,.8,m+.3*h*h+(n-.5)*.4);
        float rim=pow(1.-face,1.6);
        light=mix(c*.34,c*1.25+vec3(0.,.05,.06),smoothstep(.22,.78,n))+c*rim*.6;
        light=mix(light,vec3(.88,.98,1.)*1.2,clamp(foam+rim*.16,0.,1.));
        cover=top*clamp(.74+.26*foam+.2*rim,0.,1.);light*=cover;
    } else if(mode==2) {
        // state.z: how much fire the whirl has taken in
        float u=UV.x,h=1.-UV.y;
        float n=texture(grain,vec2(u*2.-t*state.w+h*1.4,h*.7-t*.35+state.y)).r;
        float m=texture(grain,vec2(u*3.-t*state.w*1.7+h*2.2,h*1.7-t*.6)).b;
        float band=smoothstep(.44,.72,n*.7+m*.42);
        float ends=smoothstep(0.,.08,h)*(1.-smoothstep(.72,1.,h));
        float line=smoothstep(.62,.7,m)*band;
        vec3 wind=mix(c*.55,vec3(.94,1.,.98),band*.65+line*.5);
        vec3 fire=hot(c,clamp(n*1.15-.26+.2*(1.-h)+line*.3+(m-.5)*.4,0.,1.));
        float d=band*ends*(.45+.55*(1.-face))+line*ends*.4;
        d=mix(d,clamp(band*1.25,0.,1.)*ends,state.z);
        light=mix(wind,fire,state.z)*d;cover=d*mix(.6,.85,state.z);
    } else if(mode==3) {
        // Ground. state: x growth, y seed, z kind, w fade
        vec2 p=UV*2.-1.;
        float a=atan(p.y,p.x),r=length(p);
        float wob=texture(grain,vec2(a*.1592+state.y,state.y)).r-.5;
        float d=r/max(.02,state.x)+wob*.16;
        float inside=1.-smoothstep(.93,.97,d);
        vec2 q=p*(2.*tint.a);
        int kind=int(state.z+.5);
        float w1=texture(grain,q*.21+vec2(t*.031,state.y)).g;
        float w2=texture(grain,q*.27-vec2(state.y,t*.037)).g;
        float n=texture(grain,q*.15+vec2(state.y,t*.02)).r;
        if(kind<2) {
            float web=1.-smoothstep(.0,.13,min(w1,w2));
            float foam=smoothstep(.8,.9,d+(n-.5)*.18)*inside;
            float wave=.5+.5*sin(d*17.-t*4.2+n*5.);
            light=mix(c*.3,c*.85,.35+.45*wave*n+.2*d)+vec3(.75,.95,1.)*web*.5;
            if(kind==1) {
                // Under current: veins of light race through the water.
                float vein=1.-smoothstep(0.,.05,abs(fract(w1*3.+w2*2.-t*2.6)-.5));
                light+=vec3(.85,.8,1.5)*vein*(.7+.6*sin(t*43.+n*20.));
            }
            light=mix(light,vec3(.9,.99,1.)*1.1,foam*.85);
            cover=inside*(.74+.26*foam);light*=cover;
        } else if(kind==2) {
            float b=1.-smoothstep(.03,.12,w1);
            light=mix(c*.34,c*.95,smoothstep(.25,.75,n+.18*sin(d*13.-t*1.7)));
            light+=vec3(.5,.42,.3)*b*.35;
            light=mix(light,c*.18,smoothstep(.82,.93,d));
            cover=inside*.94;light*=cover;
        } else {
            // Scorched earth: black crust, breathing cracks.
            float crack=1.-smoothstep(.02,.13,w1+.05*(n-.5));
            float pulse=.72+.28*sin(t*2.7+n*9.);
            float glow=crack*(1.15-d*.65)*pulse;
            light=vec3(.03,.012,.01)+hot(c,clamp(glow,0.,1.))*crack*1.2+c*.35*(1.-d)*pulse;
            float rim=smoothstep(.72,.9,d)*inside;
            light+=hot(c,clamp(n*1.3,0.,1.))*rim*.7;
            cover=inside*(.86-.2*smoothstep(.6,1.,d));light*=inside;
        }
        light*=state.w;cover*=state.w;
    } else if(mode==4) {
        float rim=pow(1.-face,1.9);
        float n=texture(grain,vec2(UV.x*2.+t*.1,UV.y*1.2-t*.28+state.y)).r;
        float flow=smoothstep(.52,.6,n)*(1.-smoothstep(.6,.7,n));
        light=c*(.12+1.35*rim)+vec3(.85,1.,1.)*(rim*rim*.9+flow*.5);
        cover=(.14+.55*rim+.3*flow);
        light*=state.x;cover*=state.x;
    } else {
        // Running wall. state: x age, z style (fire, water, dust, wind)
        float u=UV.x,h=1.-UV.y;
        int style=int(state.z+.5);
        float n=texture(grain,vec2(u*4.+state.y,h*.45-t*.9)).r;
        float m=texture(grain,vec2(u*9.,h*1.1-t*1.5+state.y)).b;
        float d=1.-h*1.15+(n-.5)*1.1+(m-.5)*.35-state.x*.9;
        float body=smoothstep(.12,style==0?.42:.3,d);
        if(style==0)light=hot(c,clamp(d*1.05,0.,1.))*body;
        else if(style==1)light=mix(c*(.45+.6*h),vec3(.9,.99,1.)*1.15,1.-smoothstep(.12,.5,d-(m-.5)*.4))*body;
        else if(style==2)light=c*(.6+.5*n)*body;
        else light=mix(c,vec3(1.),m*.6)*body;
        cover=body*(style==3?.35:style==2?.7:.85);
        light*=1.-state.x*state.x;cover*=1.-state.x*state.x;
    }
    float a=(mode==3)?1.:tint.a;
    ALBEDO=light*a;ALPHA=clamp(cover*a,0.,1.);
}
