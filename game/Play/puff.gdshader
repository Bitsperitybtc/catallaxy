shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled, blend_premul_alpha;
// Every particle of the four elements. Light adds itself, matter covers what is
// behind it; premultiplied alpha lets one quad do both, so fire stays fire
// even on bright grass. INSTANCE_CUSTOM: kind, seed, age, heat.
uniform sampler2D grain : repeat_enable, filter_linear_mipmap;
varying flat vec4 info;
varying flat vec4 dye;

void vertex() {
    info=INSTANCE_CUSTOM;dye=COLOR;
    vec4 p=MODELVIEW_MATRIX*vec4(VERTEX,1.);
    // Lean toward the camera so that no puff is cut off by the ground.
    if((info.x<7.5 && info.x!=4.) || info.x>10.5)p.xyz*=1.-min(.12,.75/max(1.,-p.z));
    POSITION=PROJECTION_MATRIX*p;
    // The light of a blast is never cut off by the floor below it.
    if((info.x<.5 || abs(info.x-5.)<.5) && abs(NORMAL.z)>.5 && abs(MODEL_MATRIX[1].y)>1.6)POSITION.z=POSITION.w*.9995;
}
vec3 hot(vec3 c,float h) {
    // Coal, ember, yellow heart, white core. Only warm colours pass the yellow.
    vec3 warm=c*1.45+max(0.,c.r-c.b)*vec3(.12,.4,.0);
    vec3 top=mix(warm,vec3(1.,.97,.78),.72)*1.65;
    if(h<.34)return mix(c*c*vec3(.34,.22,.3),c*1.1,h/.34);
    if(h<.68)return mix(c*1.1,warm,(h-.34)/.34);
    return mix(warm,top,min(1.,(h-.68)/.32));
}
float ring(float d,float at,float w){return 1.-smoothstep(w,w+max(fwidth(d)*1.2,.006),abs(d-at));}
float tri(vec2 p,float r,bool up) {
    if(!up)p.y=-p.y;
    return max(abs(p.x)*.866+p.y*.5,-p.y)-r*.5;
}
float sign_of(vec2 p,int e,float r) {
    // fire up, water down, air up with a bar, earth down with a bar
    float d=abs(tri(p,r,e==0 || e==2));
    float w=max(fwidth(p.x)*1.3,.014);
    float l=1.-smoothstep(w,w*2.,d);
    if(e>1)l=max(l,(1.-smoothstep(w,w*2.,abs(p.y-(e==2?.12:-.12)*r)))*step(abs(p.x),r*.62));
    return l;
}
void fragment() {
    vec2 p=UV*2.-1.;p.y=-p.y;
    float seed=info.y,age=info.z,heat=info.w,r=length(p);
    int kind=int(info.x+.5);
    vec3 c=dye.rgb*dye.rgb,light=vec3(0.);
    float cover=0.,edge=1.-smoothstep(.86,1.,r);
    if(kind==0) {
        float g=pow(max(0.,1.-r),2.2);
        light=c*g*1.2;
    } else if(kind==1) {
        // A tongue of flame. It burns away from its rim and licks upwards.
        float v=p.y*.5+.5;
        float n=texture(grain,vec2(p.x*.23+seed,p.y*.2-TIME*.62+seed*3.)).r;
        float m=texture(grain,vec2(p.x*.5-seed,p.y*.4-TIME*1.1+seed)).b;
        vec2 q=vec2(p.x*(1.+.9*v)+(n-.5)*.55*v,p.y+.12);
        float d=1.-length(q)+(n-.5)*.85+(m-.5)*.4-age*.92;
        float body=smoothstep(.1,.38,d)*edge;
        float h=clamp(d*1.05+heat*.3-.26*v-age*.42,0.,1.);
        light=hot(c,h)*body;cover=body*.86;
    } else if(kind==2) {
        // Smoke, steam and dust with a lit upper side.
        float n=texture(grain,p*.21+vec2(seed,seed*1.7-TIME*.05)).r;
        float m=texture(grain,p*.47+vec2(-seed,seed-TIME*.08)).r;
        float d=1.08-r+(n-.5)*1.15+(m-.5)*.5-age*.5;
        float body=smoothstep(.16,.42,d)*edge*(1.-age*age*age);
        // Three painted steps make a ball out of a flat puff.
        float l=p.y*.75-.35*p.x+(n-.5)*1.5+(m-.5)*.5;
        float lit=.42+.3*smoothstep(-.42,-.3,l)+.33*smoothstep(.14,.3,l)+.22*smoothstep(.62,.8,l);
        light=(c*lit*1.25+vec3(1.4,.42,.05)*heat*smoothstep(.35,.95,d)*(1.-smoothstep(-.4,.4,l)))*body;cover=body;
    } else if(kind==3) {
        float w=1.-abs(p.y);
        float body=1.-smoothstep(w*.55,w*.9+.02,abs(p.x));
        float core=1.-smoothstep(0.,w*.4+.02,abs(p.x));
        light=(c*1.5+vec3(1.,.95,.8)*core*1.2)*body;cover=body*.45;
    } else if(kind==4) {
        vec2 q=abs(p);
        float beam=pow(max(0.,1.-q.x),2.)*pow(max(0.,1.-q.y),42.)+pow(max(0.,1.-q.y),2.)*pow(max(0.,1.-q.x),42.);
        float halo=pow(max(0.,1.-r),3.4);
        light=c*(halo*.9+beam*1.6)+vec3(1.4)*(beam*.8+smoothstep(.2,.0,r));
    } else if(kind==5) {
        // A drop: dark water, bright rim, one highlight.
        float body=1.-smoothstep(.82,.95,r);
        float rim=smoothstep(.35,.9,r)*body;
        float shine=1.-smoothstep(.1,.24,length(p-vec2(-.32,.38)));
        light=mix(c*.55,c*1.25+vec3(.22),rim)*body*.9+vec3(1.5)*shine;cover=body*.82;
    } else if(kind==6) {
        // A sheet of thrown water that tears into foam.
        float v=p.y*.5+.5;
        float n=texture(grain,vec2(p.x*.34+seed,p.y*.16+TIME*.3+seed*2.)).r;
        float m=texture(grain,vec2(p.x*.9+seed,p.y*.42+TIME*.5)).b;
        float d=1.-length(vec2(p.x*(1.25-.35*v),p.y))+(n-.5)*.95-age*1.05;
        float body=smoothstep(.1,.2,d)*edge;
        float foam=1.-smoothstep(.12,.42,d-(m-.5)*.5);
        light=mix(c*(.5+.75*v),vec3(.86,.97,1.)*1.12,foam*.85)*body;cover=body*(.72+.28*foam);
    } else if(kind==7) {
        // Shock ring, flat or upright. It tears as it grows.
        float a=atan(p.y,p.x);
        float n=texture(grain,vec2(a*.4775,seed+age*.5)).r;
        float w=.26*(1.-age)+.02;
        float d=abs(r-(.8+.1*(n-.5)));
        float body=(1.-smoothstep(0.,w,d))*(1.-smoothstep(.96,1.,r));
        light=hot(c,clamp(body*.9+heat*.2,0.,1.))*body*(1.-age)*1.15;cover=body*(1.-age)*.4;
    } else if(kind==8) {
        // The circle of an element: two rings, notches and its alchemical sign.
        float a=atan(p.y,p.x);
        float turn=TIME*.35+seed;
        float l=max(ring(r,.94,.012),.8*ring(r,.82,.007));
        float q=abs(fract((a+turn)*3.81972)-.5);
        l=max(l,smoothstep(.4,.46,q)*step(.84,r)*step(r,.92)*.9);
        int e=int(heat+.5);
        if(e<4) {
            l=max(l,sign_of(p,e,.72));
        } else {
            // The great chord: all four signs in the quarters of one star.
            for(int i=0;i<4;i++) {
                float k=float(i)*1.5708-turn*.5;
                vec2 at=vec2(cos(k),sin(k))*.6;
                vec2 u=p-at;
                l=max(l,sign_of(u*3.4,i,.72));
                l=max(l,ring(length(u),.215,.007));
            }
            vec2 s=mat2(vec2(cos(turn),sin(turn)),vec2(-sin(turn),cos(turn)))*p;
            float box=min(abs(max(abs(s.x),abs(s.y))-.56),abs((abs(s.x)+abs(s.y))*.7071-.56));
            l=max(l,(1.-smoothstep(.006,.018,box))*step(r,.82));
            l=max(l,ring(r,.24,.01));
        }
        float reveal=smoothstep(0.,.12,age*1.12-fract(a/6.28318+.5));
        light=(c*1.7+vec3(.25))*l*reveal+c*.13*(1.-smoothstep(.9,1.,r))*age;cover=l*reveal*.5+.1*(1.-smoothstep(.9,1.,r));
    } else if(kind==10) {
        // The moon. Heat is its phase: 0 a thin crescent, 1 full.
        float outer=r;p*=1.7;r=length(p);
        float disc=1.-smoothstep(.94,.965,r);
        float shade=texture(grain,p*.17+.31).r*.65+texture(grain,p*.42+.7).b*.35;
        float sea=smoothstep(.44,.56,shade);
        float hole=1.-smoothstep(.9,1.0,length(p-vec2(-.24-2.*heat,.1))/.98);
        float lit=disc*(1.-hole*step(heat,.985));
        vec3 face=mix(vec3(1.02,1.04,1.1),vec3(.62,.69,.84),sea*.75)*(.72+.34*sqrt(max(0.,1.-r*r*.9)));
        face+=vec3(.35)*smoothstep(.80,.93,r)*disc;
        light=mix(vec3(.02,.028,.06)*disc,face*mix(vec3(1.),c*1.15,.75),lit);
        light=light*.86+c*vec3(.55,.75,1.)*pow(max(0.,1.-outer),2.)*(1.-disc)*1.3;
        cover=disc*mix(.82,1.,lit);
    } else {
        // Glowing cracks that run outward from an impact.
        float n=texture(grain,p*.16+seed).r;
        vec2 q=p+(n-.5)*.3;
        float cell=texture(grain,q*.33+seed*2.).g;
        float a=atan(q.y,q.x);
        float ray=abs(sin(a*3.5+seed*9.+(n-.5)*3.));
        float l=max(1.-smoothstep(.02,.11,cell),(1.-smoothstep(.03,.16,ray*r*1.6))*.9);
        float reach=(1.-smoothstep(heat*.75,heat+.02,r));
        float body=l*reach;
        float char_=(1.-smoothstep(.25,.95,r/max(.05,heat)))*.62;
        light=hot(c,clamp(1.1-age*1.2-r*.5,0.,1.))*body*(1.-age*age)*1.2;cover=max(body*(1.-age),char_*(1.-age*age));
    }
    ALBEDO=light*dye.a;
    ALPHA=clamp(cover*dye.a,0.,1.);
}
