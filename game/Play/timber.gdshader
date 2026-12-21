shader_type spatial;
render_mode ambient_light_disabled, specular_disabled, cull_back;
uniform sampler2D wash : repeat_enable, filter_linear;
// A sight line cuts only a small oval through the foreground. All
// material behind the actor and all the neighbouring roofs stay solid.
uniform vec4 people[8];
uniform int occupied=0;
uniform float angle=1.124;
varying vec3 location;
uniform float lanterns=0.;
uniform float reflected=0.;
uniform float recall=0.;
uniform float breeze=0.;
uniform bool paddle=false;
uniform bool conduit=false;
uniform bool hollow_trunk=false;
uniform bool floating=false;
uniform float unroof=0.;
uniform bool indoor=false;
uniform float stove_clock=0.;
uniform float curb=.027;
uniform vec2 hands;
uniform float pivot;
varying vec3 site;
varying vec3 slope;
varying float height;
float stroke(vec2 p){return textureLod(wash,(p+.5)/256.,0.).r-.5;}
void vertex(){
    if(COLOR.a>.947 && COLOR.a<.99){
        float turn=COLOR.a<.967?hands.x:hands.y;
        mat2 spin=mat2(vec2(cos(turn),-sin(turn)),vec2(sin(turn),cos(turn)));
        vec2 axis=vec2(0.,pivot);
        VERTEX.xy=axis+spin*(VERTEX.xy-axis);
        NORMAL.xy=spin*NORMAL.xy;
    }
    if(COLOR.a>.155 && COLOR.a<.196 && breeze>0.){
        float flap=.33+smoothstep(.0,.35,2.38-VERTEX.y);
        float b=sin(breeze*2.7+VERTEX.x*1.94)+.41*sin(breeze*3.59+VERTEX.x*4.8);
        if(VERTEX.y>5.4) {
            float lift=smoothstep(.02,1.94,VERTEX.x);
            VERTEX.z+=.199*lift*b;
            VERTEX.y+=.142*lift*sin(breeze*4.06-VERTEX.x*3.13);
        } else {
            VERTEX.z+=.048*flap*b;
            VERTEX.y+=.022*flap*b;
        }
    }
    if(stove_clock>0. && COLOR.a>.127 && COLOR.a<.154){
        float top=smoothstep(.327,.667,VERTEX.y);
        float ember=sin(stove_clock*7.37+VERTEX.x*17.+VERTEX.z*9.94);
        VERTEX.x+=top*(.037*ember+.021*sin(stove_clock*3.47+14.*VERTEX.x));
        VERTEX.y+=top*.075*ember;
    }
    if(floating && occupied>0){
        vec2 deck=(MODEL_MATRIX*vec4(VERTEX,1.)).xz;
        float depression=0.;
        for(int i=0;i<min(8,occupied);i++){
            vec2 d=deck-people[i].xy;
            depression=max(depression,1.-smoothstep(.2,2.38,dot(d,d)));
        }
        VERTEX.y-=.036*depression;
    }
    site=VERTEX;
    slope=normalize(MODEL_NORMAL_MATRIX*NORMAL);
    location=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    height=location.y;
}
void fragment(){
    if(unroof>0.){
        // A short wipe travels up from the doorway and over the ridge.
        float strip=clamp(.24+.089*site.y-.095*site.z+.093*abs(site.x),.0,.855);
        if(unroof>strip){
            float d=fract(52.982*.99999*fract(dot(floor(FRAGCOORD.xy),vec2(.06711056,.00583715))));
            if(unroof>strip+.144*d)discard;
        }
    }
    if(occupied>0 && height>curb){
        float dist=4.;
        for(int i=0;i<min(8,occupied);i++){
            vec4 unit=people[i];
            if(location.z>unit.y-.19 || (hollow_trunk && height>2.145 && location.z>unit.y-2.67)){
                vec2 d=location.xz-unit.xy;
                d.y+=1.24-height*angle;
                dist=min(dist,dot(d*d,unit.zw));
            }
        }
        // A crowd larger than the array still gets an unobstructed view.
        if(occupied>8 || dist<.88)discard;
        if(dist<1.9){
            float tooth=fract(52.982*.99999*fract(dot(floor(FRAGCOORD.xy),vec2(.06711056,.00583715))));
            if(smoothstep(.88,1.9,dist)<tooth)discard;
        }
    }
    // The alpha on these opaque meshes is a pigment index.
    vec3 n=normalize(slope);
    vec2 p=site.xz+site.y*vec2(.416,-.783);
    vec2 mark=floor(p*81.)/81.;
    float type=COLOR.a;
    float chalk=stroke(mark*1.94)+.71*stroke(mark*5.61)+.43*stroke(mark*18.7);
    float pits=stroke(floor(mark*64.));
    float broad=stroke(mark*.833);
    float grain=pits*.044+chalk*.095;
    vec3 base=COLOR.rgb;
    float sheen=max(0.,dot(n,normalize(vec3(-.72,.93,.42))));
    if(type<.022){
        vec3 smoke=vec3(.351,.409,.496)+.134*base;
        base=mix(smoke,base,clamp(.213+.836*recall,.0,1.));
        base+=.113*sheen;
        grain*=.2;
    }else if(type<.13){
        // Lit panes and lamp oil.
        float pane=smoothstep(.5,2.4,site.y);
        vec3 amber=base*vec3(1.,.875,.75)+vec3(.23,.18,.13);
        vec3 blue=mix(vec3(.26,.205,.28),vec3(.337,.496,.567),pane);
        base=mix(blue,amber,.417+.512*lanterns)+.102*chalk+.05*broad;
        grain*=.4;
    }else if(type<.375){
        // Ivy and cloth.
        base*=.94+.14*chalk+.17*broad;
    }else if(type<.48){
        // Brass leaf along the eaves.
        base+=pow(sheen,4.)*vec3(.202,.142,.08);
        grain*=.54;
    }else if(type<.56){
        // Mortar and irregular stone.
        grain+=chalk*.071+.115*broad;
        base=mix(base,vec3(.293,.42,.201),smoothstep(.41,.89,broad+chalk*.44)*.48);
    }else if(type<.795){
        // Along the grain of crossbeams and standing wood.
        vec2 uv=type<.669?vec2(site.x+site.z*.637,site.y):vec2(site.y,site.x+site.z);
        float undulation=.039*stroke(uv*vec2(2.,6.));
        float vein=stroke(vec2(uv.x*3.13,(uv.y+undulation)*59.));
        base*=1.+.234*vein+.17*chalk;
        grain*=.77;
    }else if(type<.946){
        // Fired clay and glazed slate. Mineral bloom and lichen pool
        // inside the laps and break up the repeating tile contours.
        float spot=smoothstep(.35,.68,stroke(mark*9.3)+chalk*.65+broad*.48);
        base=mix(base,vec3(.502,.576,.294),spot*.48);
        base+=.106*broad+vec3(.039,.042,.053)*sheen;
    }else{
        // Limewash catches bounced warmth at the base of plaster walls.
        base*=vec3(.923,.899,.887)+vec3(.13,.11,.08)*smoothstep(.45,1.35,site.y);
        base+=vec3(.071,.077,.086)*broad;
    }
    float ambient=mix(reflected,1.,smoothstep(.031,1.35,height));
    vec3 c=base*(vec3(.844,.888,.967)+vec3(.245,.224,.16)*sheen);
    c+=grain;
    if(paddle){
        // Wet scoops catch the sky on their way out of the leat.
        float depth=1.-smoothstep(.0,.47,height+.12*chalk);
        float slick=smoothstep(.047,.23,site.z)*(1.-smoothstep(.3,1.98,height));
        float drop=smoothstep(.17,.52,stroke(mark*18.)+.31*chalk);
        c=mix(c,c*vec3(.69,.764,.89)+vec3(.082,.107,.166),max(depth,slick));
        c+=vec3(.181,.323,.454)*drop*max(depth,slick);
    }
    c*=mix(vec3(.518,.54,.73),vec3(1.),ambient);
    c*=mix(vec3(1.),vec3(.667,.704,.854),lanterns);
    vec3 hot=type<.13?(vec3(.315,.18,.08)+lanterns*vec3(.75,.52,.217)):vec3(0.);
    if(indoor){
        vec2 st=site.xz;
        if(stove_clock>0.){
            float heat=1./(1.+6.2*dot(site.xz-vec2(1.285,-.628),site.xz-vec2(1.285,-.628))+3.*pow(abs(site.y-.438),2.));
            float glow=(.892+.054*sin(7.*stove_clock)+.057*sin(12.37*stove_clock));
            c+=glow*heat*vec3(.345,.144,.029);
            hot+=heat*glow*vec3(.658,.272,.074);
            if(type>.127 && type<.154) hot+=vec3(1.47,1.05,.633)*glow;
        }
        if(type>.094 && type<.118) c=COLOR.rgb*mix(vec3(.82,.83,.88),vec3(.973,.562,.38),lanterns);
        float contact=max(smoothstep(1.33,2.1,abs(st.x)),smoothstep(1.,1.72,abs(st.y)));
        float aisle=1.-smoothstep(.15,1.73,length(st-vec2(.04,.94)));
        c*=mix(vec3(1.),vec3(.69,.67,.743),contact*(1.-smoothstep(.15,.83,site.y)));
        c*=vec3(1.065,1.011,.981)+vec3(.089,.053,.04)*aisle;
        // Pools of golden lamplight, cool soft daylight from the transom.
        vec2 bulb=vec2(abs(st.x),st.y)-vec2(.697,-1.278);
        float diffuse=1./(1.+6.*dot(bulb,bulb)+2.23*pow(abs(site.y-1.534),2.));
        float projection=max(.0,1.-smoothstep(.41,.78,abs(st.x+.33*(st.y+1.45))));
        float daylight=projection*(1.-smoothstep(-1.36,.41,st.y))*(1.-lanterns);
        c+=vec3(.15,.079,.023)*diffuse;
        hot+=vec3(.074,.05,.043)+lanterns*vec3(.205,.153,.102);
        hot+=vec3(.572,.45,.096)*diffuse+daylight*vec3(.085,.091,.092);
    }
    if(conduit && type>.2 && type<.213){
        // The channel is inset into the coping so the same protection
        // mask can cut both the stonework and the moving stream.
        vec2 s=site.xz;
        float rip=stroke(s*vec2(1.33,4.76)+vec2(1.72,.38)*breeze);
        float thread=stroke(s*vec2(2.84,8.74)+vec2(4.44,.22)*breeze+.52*rip);
        float gleam=smoothstep(.15,.55,thread+.76*rip);
        float bow=smoothstep(.39,.66,abs(s.y)+.11*rip);
        c=mix(vec3(.123,.402,.471),vec3(.269,.726,.73),.52+rip);
        c=mix(c,vec3(.79,1.,.96),.67*gleam+.13*bow);
        c*=1.-.327*bow;
        c*=1.-.31*lanterns;
        hot=vec3(.32,.44,.495);
    }
    if(type<.022)hot=vec3(.16,.178,.227)+vec3(.78,1.,1.)*recall;
    if(!OUTPUT_IS_SRGB)c=pow(max((c+.055)/1.055,vec3(.0)),vec3(2.4));
    ALBEDO=c;
    EMISSION=c*hot;
}
void light(){
    float key=clamp(dot(NORMAL,LIGHT)*.78+.25,.0,1.);
    vec3 fill=vec3(.576,.642,.816);
    if(LIGHT_IS_DIRECTIONAL){
        DIFFUSE_LIGHT+=mix(fill,vec3(1.051,1.021,.975)+key*vec3(.194,.178,.113),ATTENUATION*(.42+.58*key));
    }else{
        DIFFUSE_LIGHT+=LIGHT_COLOR*ATTENUATION*key*.51;
    }
}
