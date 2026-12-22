shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled, blend_mix;

// One tessellated swatch per stroke. Its transform carries the ends and the
// width vector, INSTANCE_CUSTOM the displacement at half length and the nib.
// Keep a fixed width in world units when the camera is zoomed out.
varying flat float nib;

void vertex() {
    float q = UV.y;
    vec4 world = MODEL_MATRIX * vec4(UV.x - 0.5, 0.0, q, 1.0);
    if (INSTANCE_CUSTOM.w > 5.51 && INSTANCE_CUSTOM.w < 6.5) {
        world = MODEL_MATRIX * vec4(UV.x*(1.-q),UV.x*q,q,1.);
        world.xyz += 4.0*q*(1.-q)*INSTANCE_CUSTOM.xyz*UV.x;
    } else {
        world.xyz += 4.0*q*(1.-q)*INSTANCE_CUSTOM.xyz;
    }
    POSITION = PROJECTION_MATRIX * VIEW_MATRIX * world;
    nib = INSTANCE_CUSTOM.w;
}

void fragment() {
    float t = UV.y;
    float s = UV.x * 2.0 - 1.0;
    float x = abs(s);
    float bulb = max(0.0, 4.0*t*(1.0-t));
    float a = max(0.026, min(0.32,fwidth(x)*0.68));
    float fade = 1.0;
    float opacity=COLOR.a;
    vec3 dye = pow(max(COLOR.rgb,vec3(0.0)),vec3(1.63));
    vec3 light = vec3(1.0,1.0,0.89);
    vec3 accent = vec3(1.39,.718,.203);
    vec3 out_color;
    bool gleam=nib>17.5 && nib<19. || nib>=30.;
    if(nib>19.5) {
        float code=floor(fract(nib)*500.+.5),n=mod(code,20.),i=floor(code/20.);
        t=(i+t)/max(1.,n);bulb=max(0.,4.*t*(1.-t));
    }
    if (nib < .5) {
        // Split vane with an asymmetric trailing edge and ivory shaft.
        float barb = t*12.0-x*.81;
        float gap = smoothstep(.67,1.,fract(barb)) * smoothstep(.05,.4,t) * smoothstep(.22,.6,x);
        float slit = gap * (.7+.3*sin(floor(barb)*14.78));
        float w = pow(bulb,.73)*(1.-.41*t)*(.93+.19*s)-.68*slit;
        float core = .081*(1.-t)+.026;
        float edge = max(w,core);
        fade = 1.-smoothstep(edge-a,edge+a,x);
        float v = x / max(.001,edge);
        float side = smoothstep(-.037,.031,s);
        out_color = mix(dye*.25,dye*1.41,side)*(.69+.31*fract(barb));
        out_color = mix(out_color,dye*.14,smoothstep(.72,1.06,v));
        out_color = mix(out_color,accent,.84*smoothstep(.87,.98,v));
        out_color = mix(out_color,light,1.-smoothstep(.0,core+a,x));
        out_color += smoothstep(.57,.98,t)*(.4*dye+.23*light);
    } else if (nib < 1.5) {
        // Tapered moving edge with a split brush line.
        float w = max(.01,pow(bulb,.63));
        float v = x/w;
        float rim = smoothstep(.5,.8,s/w)*(1.0-smoothstep(.85,1.01,s/w));
        fade = (1.-smoothstep(.2,1.03,v))*.57 +
               (1.-smoothstep(.27,.34,v))*.43+rim*.58;
        out_color = mix(dye*.29,dye*1.49,1.-smoothstep(.18,.68,v));
        out_color = mix(out_color,light*1.44,1.-smoothstep(.02,.16+a*.36,v));
        out_color += accent*rim*.53;
    } else if (nib < 2.5) {
        // Constant cord. Separate the coloured rim from its luminous centre.
        fade = (1.0-smoothstep(.15,1.,x))*.77+.23*(1.-smoothstep(.1,.22,x));
        out_color = mix(dye*1.31,light*1.45,1.0-smoothstep(.01,.24,x));
    } else if (nib < 3.5) {
        // Brush mist.
        fade = pow(max(0.,1.-x*x),3.)*bulb*bulb;
        out_color = dye*1.63 + vec3(.08);
    } else if (nib < 4.5) {
        // Forward-facing metal arrowhead with two trailing spurs.
        float edge = 1.-t;
        float inner = .5*max(0.,1.-t*3.);
        fade = (1.-smoothstep(edge-a,edge+a,x))*smoothstep(inner-a,inner+a,x);
        out_color = mix(dye*.31,light,smoothstep(-.02,.04,s));
        out_color = mix(out_color,accent,smoothstep(.67,.84,x/max(.01,edge)));
    } else if (nib < 5.51) {
        // Swept blade with offset bevel, lacquer and a hand-painted gold edge.
        float w = max(.001,pow(bulb,.72));
        float v = s/w;
        fade = 1.-smoothstep(1.-a,1.+a,abs(v));
        out_color = mix(dye*.143,dye*1.37,smoothstep(-.33,.68,v));
        out_color = mix(out_color,light*1.41,smoothstep(.22,.81,v));
        out_color = mix(out_color,accent,1.-smoothstep(.04,.10,abs(v+.64)));
    } else if(nib < 6.5) {
        // A cold inner wake, a split line of brass and a white-hot edge.
        float f=UV.x;
        float core=smoothstep(.55,.95,f);
        float steel=smoothstep(.28,.92,f);
        float leaf=1.-smoothstep(.017,.041+a*.3,abs(f-.734));
        float nick=1.-smoothstep(.007,.015+a*.31,abs(f-.54));
        float white=1.-smoothstep(.009,.051+a*.34,abs(f-.916));
        out_color=mix(dye*.091,dye*1.72,core);
        out_color=mix(out_color,accent*1.31,leaf);
        bool cold=nib<5.99;
        if(cold) {
            leaf=0.;
            out_color=mix(dye*.12,dye*1.3,core);
        }
        out_color+=(cold?vec3(.85,.95,1.1):light)*(white*1.61+nick*.34);
        fade=(.1*steel+.54*steel*steel+white*.78+leaf*.33+nick*.37);
        fade*=smoothstep(.08,.47,f)*(1.-smoothstep(.957,1.0,f));
        // The beginning and end of the gesture fade along the swing.
        float lum=mix(clamp((nib-(cold?5.53:6.))/.44,0.,1.),COLOR.a,t);
        opacity=lum;
    } else if(nib<7.5) {
        // A split in the earth with a thin hot centre. The two sides
        // close from their tips toward the heaviest part of the cut.
        float w=pow(bulb,.32);
        float v=x/max(.02,w);
        float cut=1.-smoothstep(.0,.13+a*.27,v);
        fade=(1.-smoothstep(.57,1.04,v))*.8+.28*(1.-smoothstep(.31,.38,v));
        out_color=mix(dye*.042,dye*1.71,1.-smoothstep(.09,.4,v));
        out_color+=light*.9*cut;
    } else if(nib<8.5) {
        // Slit silk pennant. The double chevron reads from either bank.
        float fold=.5+.5*cos(t*10.+s*.78);
        float hem=.72+.27*x;
        float mark=abs(abs(s*.23)+t-.47);
        float edge=min(min(1.-x,(hem-t)*2.1),t*4.);
        fade=smoothstep(.0,.072,edge);
        out_color=dye*(.37+.91*fold);
        float trim=1.-smoothstep(.049,.109,edge);
        trim=max(trim,1.-smoothstep(.037,.063,mark));
        out_color=mix(out_color,accent*(.75+.64*fold),trim);
        out_color+=light*.81*(1.-smoothstep(.0,.028,abs(mark-.107)));
    } else if(nib<9.5) {
        // A quartz dart. Four unequal facets, a narrow gilt girdle where
        // the planes meet and a shadowed groove along its spine.
        float cap=.34;
        float w=min(t/cap,(1.-t)/(1.-cap));
        w=mix(w,pow(max(w,.001),.69),.38);
        float v=s/max(.01,w);
        float facet=step(.02,s)*.6+step(.63,v)*.42+step(t,cap)*.28;
        fade=1.-smoothstep(w-.6*a,w+a,x);
        out_color=mix(dye*.17,dye*1.76,facet);
        out_color+=accent*(1.-smoothstep(.0,.053+a*.32,abs(t-cap)));
        out_color+=light*(.91*smoothstep(.72,1.05,abs(v))+.58*(1.-smoothstep(.0,.07+a*.31,x)));
    } else if(nib<10.5) {
        // Meridian dial. Inscribed rhombi, calibrated teeth and two opposing
        // compass needles make this readable at the game's normal zoom.
        vec2 p=UV*2.-1.;
        float r=length(p);
        float da=atan(p.y,p.x+.00001);
        float aa=clamp(fwidth(r)*.75,.004,.12);
        float outline=abs(r-.898);
        float outer=1.-smoothstep(.008,.015+aa,outline);
        float band=1.-smoothstep(.045,.052+aa,abs(r-.797));
        float marks=smoothstep(.77,1.0,cos(da*32.));
        float arrows=smoothstep(.28,1.,cos(da*8.));
        float diamond=abs(abs(p.x)+abs(p.y)-.693);
        float star=1.-smoothstep(.009,.015+aa,diamond);
        vec2 c=vec2(abs(p.x-p.y),abs(p.x+p.y))*.7071;
        star=max(star,.83*(1.-smoothstep(.009,.015+aa,abs(c.x+c.y-.693))));
        float compass=min(abs(p.x)*6.+abs(p.y)*.87,abs(p.x)+abs(p.y)*6.);
        float needle=(1.-smoothstep(.59,.62+aa,compass))*smoothstep(.12,.52,r);
        float center=1.-smoothstep(.009,.023+aa,abs(r-.239));
        fade=.72*outer+band*(.28+marks+arrows*.38)+.54*star+needle+.54*center;
        out_color=dye*(.82+outer*.87+.34*needle)+light*.26*star;
        out_color=mix(out_color,accent*1.5,max(marks*band,needle)*.89);
    } else if(nib<11.5) {
        // Punctual glint with long, narrow anamorphic rays.
        vec2 p=abs(UV*2.-1.);
        float r=length(p);
        float beam=pow(max(0.,1.-p.x),2.)*pow(max(0.,1.-p.y),49.) +
                   pow(max(0.,1.-p.y),3.)*pow(max(0.,1.-p.x),36.);
        float halo=pow(max(0.,1.-r),3.7);
        float core=1.-smoothstep(.02,.17,r);
        fade=clamp(halo*.69+core*.95+2.25*beam,0.,1.);
        out_color=mix(dye*1.31,light*2.,min(1.,core+beam*.84));
    } else if(nib<12.5) {
        // Tension along a string. Three overtones meet at both anchors.
        float wave=(.34*sin(t*12.)+.12*sin(t*31.))*bulb;
        float flare=abs(s-wave);
        float hot=1.-smoothstep(.008,.075+a*.47,flare);
        fade=hot+.69*(1.-smoothstep(.0,.48,flare))+.45*(1.-smoothstep(.025,.073+a*.46,abs(s+wave*.74)));
        out_color=dye*1.49+light*hot*.96;
    } else if(nib<13.5) {
        // Curled magnolia. An off-centre fold, cut tip and six pearl veins.
        float lip=.12*pow(1.-smoothstep(.0,.36,x),2.);
        float w=pow(bulb,.599)*(.64+.49*t);
        float v=s/max(.03,w);
        float u=abs(v);
        float vein=t*6.8-u*1.43;
        float hook=1.-smoothstep(.013,.052+a*.29,abs(v+.21*sin(t*3.14)));
        float veins=(1.-smoothstep(.008,.088+a*.18,abs(fract(vein)-.5)))*u;
        float border=1.-smoothstep(.01,.08+a*.26,abs(.88-u));
        fade=(1.-smoothstep(w-.57*a,w+a,x))*(1.-smoothstep(.98-lip,1.-lip,t));
        out_color=mix(.22*dye,dye*1.49,smoothstep(.04,.77,t));
        out_color=mix(out_color,light*1.05,clamp(t*t*.77+v*.19+.35*veins,0.,1.));
        out_color+=accent*(.73*border+.61*hook)*(1.-t*.52);
    } else if(nib<14.5) {
        // Twelve panes of a rose window, six outer scallops in gold leaf.
        vec2 p=UV*2.-1.;
        float r=length(p);
        float da=atan(p.y,p.x+.00001);
        float aa=clamp(fwidth(r)*.89,.004,.071);
        float lobe=cos(da*6.);
        float ray=cos(da*12.);
        float outer=1.-smoothstep(.006,.011+aa,abs(r-.95));
        float wire=1.-smoothstep(.006,.011+aa,abs(r-.914));
        float arch=abs(r-(.742+.124*lobe));
        float crown=1.-smoothstep(.008,.015+aa,arch);
        float leaf=abs(r-(.517+.261*ray));
        float gold=1.-smoothstep(.006,.011+aa,leaf);
        float vein=1.-smoothstep(.002,.021+aa,r*abs(sin(6.*da)));
        float bead=1.-smoothstep(.025,.034+aa,length(vec2(r-.829,sin(da*6.)*.71)));
        float centre=1.-smoothstep(.009,.027+aa,abs(r-.229));
        float section=clamp(.19+.81*ray,0.,1.)*(1.-smoothstep(.36,.8,r));
        float ring=outer+.47*wire+bead;
        fade=(ring+.74*crown+.62*gold+.68*centre+.72*section+.39*vein)*smoothstep(.0,.14,r)*(1.-smoothstep(.955,.997,r));
        out_color=mix(dye*.72,dye*1.82+light*.23,section+crown);
        out_color=mix(out_color,accent*1.2+light*.18,clamp(gold*.77+wire+bead,0.,1.));
    } else if(nib<15.5) {
        // Soft vertical shafts. Narrow cores rise from the contact plane.
        float fall=1.-smoothstep(.07,.99,t);
        float fluting=pow(max(0.,cos(s*13.4+t*.16)),5.);
        float core=1.-smoothstep(.0,.087+a*.2,x);
        float band=1.-smoothstep(.08,.99,x);
        fade=fall*band*(.12+fluting*.26+core*.59)*(1.-.6*t);
        out_color=dye*1.52+light*(.74*core+.179*fluting);
    } else if(gleam) {
        // Cold light on steel: a hard leading edge, a body that thins out
        // behind it and nothing warm. Nyra's blades leave this.
        float w=max(.01,pow(bulb,.55));
        float v=s/w;
        float lead=smoothstep(.98,.8,v)*smoothstep(.35,.82,v);
        float body=smoothstep(-1.,.75,v)*(1.-smoothstep(.86,1.,v));
        float hair=1.-smoothstep(.0,.05+a*.3,abs(v+.18));
        fade=body*body*.62+lead*.9+hair*.3*bulb;
        out_color=mix(dye*.42,dye*1.5,body)+vec3(.82,.92,1.08)*(lead*.95+hair*.25);
    } else if(nib>16.5) {
        // Dry ink. Matte, nearly opaque, frayed where the brush lifts.
        float w=max(.01,pow(bulb,.42));
        float bristle=.5+.3*sin(s*23.+t*3.)+.2*sin(s*51.-t*5.);
        float lift=smoothstep(.62,.05,t)*.75;
        float v=x/w;
        fade=(1.-smoothstep(.78-a,1.,v+.16*bristle*v))*(1.-lift*smoothstep(.35,.75,bristle));
        out_color=dye;
    } else {
        // Ivory primary feather. Split barbs angle back toward the wrist.
        float vane=pow(bulb,.72)*(.81+.21*s);
        float u=x/max(.02,vane);
        float lines=fract(18.*t-2.63*u+.27*sin(5.*t));
        float cuts=smoothstep(.79,.99,lines)*smoothstep(.18,.84,u)*smoothstep(.18,.29,t);
        float bone=1.-smoothstep(.014,.092+a*.21,x);
        float body=1.-smoothstep(.68,.95,u);
        float tip=smoothstep(.43,.92,t);
        fade=1.-smoothstep(vane-.28*a,vane+a,x+.34*cuts);
        out_color=mix(dye*.26,dye*1.31,body)*(.64+lines*.36);
        out_color=mix(out_color,light*1.061,clamp(.18+body*.44+tip*.38+s*.15,0.,1.));
        out_color=mix(out_color,accent*1.47,bone*.86+(1.-body)*tip*.67);
    }
    ALBEDO = out_color;
    ALPHA = clamp(fade * opacity,0.0,1.0);
}
