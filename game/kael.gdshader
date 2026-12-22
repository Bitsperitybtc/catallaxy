shader_type spatial;
render_mode cull_disabled, ambient_light_disabled, specular_disabled;
// One inside a landscape: sun and cloud shadows then fall on the figure.
uniform float sunlit=0.;
uniform sampler2D atlas : source_color, filter_linear_mipmap;
uniform float charge;
uniform float impact;
uniform float focus=0.;
uniform int crest=0;

void vertex() {
    // Orthographic portrait priority in Grauwacht. The view and ground
    // coordinates stay fixed even when a group passes in front.
    vec4 p=MODELVIEW_MATRIX*vec4(VERTEX,1.);
    if(crest==1)p.z+=3.8;
    POSITION=PROJECTION_MATRIX*p;
}

void fragment() {
    vec3 base=texture(atlas, UV).rgb;
    vec3 n=normalize(NORMAL);
    if(dot(n,VIEW)<0.0) n=-n;
    vec3 sun=normalize((VIEW_MATRIX * vec4(-0.45,0.93,0.36,0.)).xyz);
    float diffuse=dot(n,sun);
    float rim=pow(1.0-max(0.,dot(n,VIEW)),3.);
    float metal=step(.24,base.g)*step(.25,base.r);
    float rune=smoothstep(.22,.55,base.g-base.r)*step(.32,base.b);
    vec3 tint=mix(vec3(.57,.53,.73),vec3(1.16,1.09,1.),smoothstep(-.28,.77,diffuse));
    float spec=pow(max(0.,dot(n,normalize(sun+VIEW))),22.);
    vec3 color=base*tint+metal*vec3(.23,.2,.17)*spec;
    color+=rim*mix(vec3(.085,.075,.09),vec3(.12,.34,.49),charge)*smoothstep(-.2,.7,diffuse);
    color+=rune*vec3(.04,.31,.38)*(1.+charge)+vec3(.22,.63,.94)*impact;
    color+=focus*(.072+.21*rim)*vec3(.39,.91,1.);
    if(crest==1) {
        color+=smoothstep(.12,.79,rim)*vec3(.34,.95,.74);
        color*=1.067;
    }
    else if(crest!=0) {
        float grey=dot(color,vec3(.295,.57,.135));
        vec3 flag=crest==2 ? vec3(.08,.35,.54) : vec3(.73,.132,.055);
        color=mix(color,vec3(grey),.17)*.814+flag*smoothstep(.22,.97,rim)*.84;
    }
    ALBEDO=color;
    EMISSION=color*(1.-sunlit);
}

// The folds are painted above. Real light only decides sun or shade.
void light() {
    if(LIGHT_IS_DIRECTIONAL)DIFFUSE_LIGHT+=sunlit*mix(vec3(.6,.66,.86),vec3(1.05,1.02,.96),ATTENUATION);
    else DIFFUSE_LIGHT+=sunlit*LIGHT_COLOR*ATTENUATION*.3;
}
