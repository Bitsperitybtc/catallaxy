shader_type spatial;
render_mode cull_disabled, ambient_light_disabled, specular_disabled;
// One inside a landscape: sun and cloud shadows then fall on the figure.
uniform float sunlit=0.;
// Painted cel shading for Nyra. The atlas has 4 x 4 cells, one per material.
// See art/heroes/night.py for their order.
uniform sampler2D atlas : source_color, filter_linear_mipmap_anisotropic;
uniform float charge;
uniform float impact;
uniform float focus=0.;
uniform int crest=0;
// 0 plain, 1 moonlit from Klingenkunde 5, 2 full moon blades from 10.
uniform float honed=0.;
// The crit meter, 0 to 1. At one the next strike is critical.
uniform float moon=0.;
// Light from behind. Thessa carries the colour of her element here.
// Hidden: only moonlit edges and a woven rest of her body remain.
uniform float ghost=0.;
uniform vec3 rim=vec3(.3,.34,.72);

void vertex() {
    vec4 p=MODELVIEW_MATRIX*vec4(VERTEX,1.);
    if(crest==1)p.z+=3.8;
    POSITION=PROJECTION_MATRIX*p;
}

float band(float x,float at,float soft){return smoothstep(at-soft,at+soft,x);}

void fragment() {
    vec3 base=texture(atlas,UV).rgb;
    ivec2 cell=ivec2(floor(vec2(UV.x,1.-UV.y)*4.));
    int id=cell.y*4+cell.x;
    bool hair=id==3,gold=id==4 || id==5,skin=id==6,eye=id==7,blade=id==9,glow=id==10,fur=id==11 || id==13,cloth=id==1 || id==2 || id==12;
    vec3 n=normalize(NORMAL);
    if(dot(n,VIEW)<0.)n=-n;
    vec3 sun=normalize((VIEW_MATRIX*vec4(-.45,.93,.36,0.)).xyz);
    vec3 night=normalize((VIEW_MATRIX*vec4(.75,.35,-.6,0.)).xyz);
    float diffuse=dot(n,sun),facing=max(0.,dot(n,VIEW));
    float edge=pow(1.-facing,2.6);

    // Two painted steps with a warm seam where light turns into shade.
    float lit=band(diffuse,.12,.1),high=band(diffuse,.63,.14);
    vec3 shade=skin?vec3(.93,.7,.74):fur || hair?vec3(.67,.62,.9):vec3(.55,.49,.78);
    vec3 tint=mix(shade,vec3(1.03,1.,.97),lit)+high*vec3(.1,.085,.05);
    tint+=vec3(.12,.02,.03)*lit*(1.-lit)*4.*(skin?1.3:.5);
    vec3 color=base*tint;

    vec3 halfway=normalize(sun+VIEW);
    float spec=max(0.,dot(n,halfway));
    if(hair) {
        // A soft ring that slides over the head with the camera.
        float ring=1.-abs(dot(n,normalize(VIEW*.72+vec3(0.,.62,0.)))-.86)*9.;
        color=mix(color,vec3(1.,.98,1.),clamp(ring,0.,1.)*.4*lit);
        color*=.93;
    }
    if(gold)color+=vec3(1.,.82,.45)*(band(spec,.93,.025)*.62+band(spec,.72,.2)*.13);
    if(blade) {
        float streak=band(sin(UV.y*61.+n.x*5.+n.y*4.),.82,.12);
        color+=vec3(.75,.85,1.)*(band(spec,.86,.05)*.5+streak*.12);
        vec3 aura=mix(vec3(.4,.58,1.),vec3(.7,.9,1.),clamp(honed-1.,0.,1.));
        float pulse=.82+.18*sin(TIME*3.1+UV.y*24.);
        color+=aura*(edge*.9+.16)*min(honed,1.)*(.55+.35*honed)*pulse;
        color=mix(color,vec3(1.,.93,.7),smoothstep(.8,1.,moon)*(.28+.4*edge)*pulse);
    }
    if(cloth || id==0 || id==14)color+=base*band(spec,.8,.2)*.16;
    if(eye)color=base*mix(.93,1.05,lit);
    if(glow || id==15) {
        float pulse=.85+.15*sin(TIME*2.4);
        color=base*(1.02+.35*charge+.12*honed)*pulse+vec3(1.)*band(spec,.95,.02)*.5;
    }
    // Moonlight from behind draws the silhouette. Blades and eyes have their own.
    if(!eye && !glow)color+=edge*band(dot(n,night),.05,.35)*(skin?rim*vec3(1.,.6,.45):rim)*(1.+.9*charge);
    color+=vec3(.42,.3,.95)*impact;
    color+=focus*(.06+.24*edge)*vec3(.7,.55,1.);
    if(crest==1) {
        color+=smoothstep(.12,.79,edge)*vec3(.34,.95,.74);
        color*=1.06;
    }
    else if(crest!=0) {
        float grey=dot(color,vec3(.295,.57,.135));
        vec3 flag=crest==2?vec3(.08,.35,.54):vec3(.73,.132,.055);
        color=mix(color,vec3(grey),.17)*.83+flag*smoothstep(.22,.97,edge)*.84;
    }
    if(ghost>0.) {
        float weave=fract(52.9829189*fract(dot(floor(FRAGCOORD.xy),vec2(.06711056,.00583715))));
        float line=smoothstep(.25,.9,edge);
        if(weave>1.-ghost*.62*(1.-line) && !eye && !blade)discard;
        color=mix(color,mix(color*vec3(.35,.45,.8),vec3(.6,.78,1.15),line),ghost*.8);
    }
    ALBEDO=color;
    EMISSION=color*(1.-sunlit);
}

// The folds are painted above. Real light only decides sun or shade.
void light() {
    if(LIGHT_IS_DIRECTIONAL)DIFFUSE_LIGHT+=sunlit*mix(vec3(.6,.66,.86),vec3(1.05,1.02,.96),ATTENUATION);
    else DIFFUSE_LIGHT+=sunlit*LIGHT_COLOR*ATTENUATION*.3;
}
