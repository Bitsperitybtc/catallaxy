shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_mix;
uniform float clock;
uniform float night;
uniform float slope;
uniform vec2 player;
uniform bool quiet;
uniform sampler2D wash : repeat_enable, filter_linear;
varying vec3 site;
varying vec3 origin;
varying float strength;
varying vec2 veil;

float fiber(vec2 p) {return textureLod(wash,(p+.5)/256.,0.).r-.5;}
void vertex(){
    strength=1.;
    veil=vec2(0.);
    float k=COLOR.a;
    float phase=COLOR.r;
    float flip=smoothstep(.71,.96,sin(.966*clock));
    if(k<.08){
        float spread=1.-smoothstep(.0,6.3,VERTEX.y);
        float rip=sin(clock*6.+4.33*VERTEX.y+3.16*VERTEX.x);
        VERTEX.x+=spread*(COLOR.g>.5?.026:.069)*rip;
        VERTEX.z+=.023*sin(clock*4.8+3.7*VERTEX.y+25.67*COLOR.r);
    }else if(k<.18){
        VERTEX.y+=.043*sin(6.78*clock+13.743*phase)+.017*sin(17.39*clock+2.81*VERTEX.x);
    }else if(k<.27){
        float age=fract(clock*(1.71+COLOR.g*.57)+phase);
        strength=1.-smoothstep(.53,1.,age);
        VERTEX.x+=age*(COLOR.b-.5)*.49;
        VERTEX.z+=age*COLOR.g*.391;
        VERTEX.y+=2.317*(age-age*age)*COLOR.g;
        if(quiet) strength=0.;
    }else if(k<.37){
        veil=(VERTEX.xy-vec2((COLOR.g-.5)/.117,COLOR.b/.811))/vec2(2.288,.757);
        float age=fract(phase+.179*clock);
        VERTEX.x+=age*.981;
        VERTEX.y+=age*.682;
        VERTEX.z+=age*.272;
        strength=sin(age*3.14159);
    }else if(k<.49){
        float age=fract(clock*(.578+.196*COLOR.g)+phase);
        VERTEX.y+=3.044*age;
        VERTEX.x+=.174*sin(phase*14.283+age*7.37);
        VERTEX.z-=age*1.152;
        strength=(.618+.382*flip)*smoothstep(.0,.09,age)*(1.-smoothstep(.75,1.,age));
    }
    origin=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    site=VERTEX;
}
void fragment() {
    float k=COLOR.a;
    float t=clock;
    float phase=COLOR.r;
    vec3 loc=floor(site*45.)/45.;
    vec2 p=loc.xy;
    vec3 c=vec3(.18,.42,.56);
    float a=1.;
    float strength_here=1.;
    float flip=smoothstep(.71,.96,sin(.966*t));
    if(k<.08){
        float fall=COLOR.g<.5?t*5.931:-(t*3.724+.374*sin(4.715*t));
        float bend=fiber(p*vec2(4.63,.88)+vec2(.0,fall*.56));
        vec2 st=vec2(8.92*p.x+1.23*bend+.76*phase,(p.y+fall)*1.17);
        float filament=fiber(st)+.48*fiber(2.87*st+vec2(.172,.79)*t);
        float foam=filament+.763*bend+.36*phase-.153;
        float pulse=smoothstep(.016,.637,foam);
        float lip=smoothstep(5.18,6.6,p.y);
        vec3 ocean=mix(vec3(.065,.333,.462),vec3(.379,.782,.858),clamp(.541+.93*bend+.824*filament,.0,1.));
        c=mix(ocean,vec3(.884,1.,1.),.092+pulse*.78+lip*.213);
        if(COLOR.g>.5)c+=vec3(.13,.329,.213)*flip;
        float edge=smoothstep(.72,1.08,COLOR.b+.13*filament);
        a=clamp(.826+.21*filament-.629*edge,.15,1.);
    }else if(k<.18){
        c=mix(vec3(.293,.658,.724),vec3(.921,.987,1.),.612+.29*sin(t*5.162+13.2*phase));
        a=.76;
    }else if(k<.27){
        c=vec3(.974,1.,1.);
        a=.862;
    }else if(k<.37){
        vec2 q=vec2(p.x,loc.z);
        vec2 wisps=vec2(q.x*.961,loc.y*1.64);
        float scatter=fiber(wisps+vec2(-.482,-.348)*t)+.521*fiber(wisps*2.091-vec2(.791,.437)*t);
        float r=length((p-vec2(-.119,-1.718))*vec2(.883,1.116));
        float spray=1.-smoothstep(.413,1.811,p.y);
        vec3 tint=.5+.5*cos(vec3(.3,2.1,4.3)+10.12*r);
        c=vec3(.852,.986,.961)+.366*(tint-.5)*(1.-smoothstep(.062,.824,abs(r-3.116)));
        float edge=1.-smoothstep(.096,.949,length(veil));
        a=.281*edge*spray*smoothstep(-.381,.423,scatter);
        if(quiet) a*=.24;
    }else if(k<.49) {
        c=vec3(.466,.943,1.)+.53*flip+.123*sin(t*7.+phase*2.);
        strength_here=1.35;
    }else{
        // Damp darkness, bands of blue caustics and a trace of daylight at
        // the submerged steps. No feature behind the opening is sampled.
        float dist=length(vec2(p.x,max(p.y-2.081,.0)));
        float weight=smoothstep(.327,1.96,dist);
        float ripple=fiber(p*vec2(.92,1.681)+vec2(.19,-.864)*t);
        float refraction=fiber(p*vec2(1.742,3.127)+vec2(-.184,-1.46)*t+.84*ripple);
        float wave=sin(p.y*6.112+p.x*p.x*1.036+3.71*ripple-1.742*t);
        float gleam=smoothstep(.142,.671,refraction+.252*wave+.146*ripple);
        float rim=1.-smoothstep(.0,.113,abs(1.711-dist+.096*ripple));
        float floor_bounce=1.-smoothstep(.0,.89,p.y+.24*ripple);
        c=mix(vec3(.031,.072,.155),vec3(.06,.301,.453),weight+.471*gleam);
        c+=vec3(.194,.733,.654)*((.22+.781*weight)*gleam+.273*floor_bounce+.474*rim);
        c+=vec3(.113,.537,.584)*flip*(weight*.38+gleam);
        a=.973;
    }
    vec2 d=origin.xz-player;
    if(d.y>-.11){
        d.y+=1.247-slope*origin.y;
        a*=smoothstep(.61,1.39,length(d*vec2(.721,.465)));
    }
    c*=vec3(1.)-vec3(.397,.269,.132)*night;
    if(!OUTPUT_IS_SRGB)c=pow(max((c+.055)/1.055,vec3(.0)),vec3(2.4));
    ALBEDO=c*strength_here;
    ALPHA=clamp(a*strength,.0,1.);
}
