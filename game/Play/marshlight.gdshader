shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, blend_mix, shadows_disabled;
uniform float clock;
uniform float night;
uniform float still;
uniform float detail;
uniform vec2 eye;
uniform sampler2D grain : repeat_enable, filter_linear;
varying vec3 site;
varying vec4 cell;
varying float life;

float flux(vec2 p){return textureLod(grain,(p+.5)/256.,0.).r-.5;}
void vertex(){
    vec4 tag=INSTANCE_CUSTOM;
    cell=tag;
    float t=clock*mix(.24,1.,detail);
    float phase=tag.g*31.416;
    float local_age=t*(.692+.656*tag.b)+phase;
    life=1.;
    if(tag.x>.32 && tag.x<.56){
        float blink=sin(local_age*4.716+phase)+.67*sin(t*4.131+phase);
        VERTEX.x+=1.063*cos(.937*local_age)+.347*sin(local_age*3.36);
        VERTEX.y+=.36*sin(local_age*2.016)+.171*cos(6.142*local_age);
        VERTEX.z+=.73*cos(local_age*.737);
        life=smoothstep(-1.04,.627,blink);
    }
    else if(tag.x>.56 && tag.x<.83){
        VERTEX.x+=.216*sin(local_age*.531);
        VERTEX.y+=.046*sin(local_age);
    }
    site=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
}
void fragment(){
    vec2 p=2.*(UV-.5);
    float dist=length(p);
    if(dist>1.) discard;
    vec3 out_colour=vec3(1.);
    float a=1.;
    float t=clock*mix(.131,1.,detail);
    float phase=cell.y*13.518;
    float radius=dot(p,p);
    float sphere=max(.0,1.-radius);
    if(cell.x<.14){
        float flicker=.88+.094*sin(4.391*t+phase)+.052*cos(7.816*t+cell.w);
        vec3 amber=vec3(1.63,.812,.189);
        a=night*(.179*sphere*sphere+.632*exp(-radius*9.))*flicker;
        out_colour=amber+vec3(.764,1.06,.64)*exp(-radius*22.);
    }else if(cell.x<.31){
        a=night*(.108+.141*life)*sphere*sphere*detail;
        out_colour=vec3(.89,1.26,.782);
    }else if(cell.x<.56){
        float mote=exp(-134.*radius);
        out_colour=vec3(1.128,1.316,.371)+mote*vec3(.892,.551,.581);
        a=(.242*exp(-radius*4.)+.948*mote)*life*night*detail;
    }else if(cell.x<.83){
        vec2 st=site.xz;
        float a1=flux(st*vec2(.883,1.632)-vec2(.271,.062)*t);
        float a2=flux(st*vec2(1.647,3.532)+vec2(-.512,.148)*t+1.251*a1);
        float wriggle=.419*a1+.132*a2;
        float patchiness=smoothstep(-.494,.614,a1+.588*a2);
        float feather=1.-smoothstep(.0,.551,abs(p.y+wriggle));
        a=(.393+.236*still+.125*night)*feather*sphere*patchiness*detail;
        out_colour=mix(vec3(.836,.935,.962),vec3(.179,.511,.688),night);
    }else if(cell.x<.95){
        float age=fract(.457*t+phase);
        float broken=flux(site.xz*4.+.39*t)+.68;
        float d=dist-age;
        float ring=1.-smoothstep(.0,.041,min(abs(d),abs(d+.153)));
        a=ring*sphere*smoothstep(.096,.31,age)*.627*detail*broken;
        out_colour=vec3(.684,.921,.919);
    }else{
        float dapple=flux(site.xz*vec2(1.472,11.616)-vec2(.183,.417)*t);
        float x=p.x+.417*dapple;
        float image=1.-smoothstep(.052,.669,abs(x));
        a=smoothstep(-.241,.338,dapple)*sphere*image*.813*night;
        out_colour=vec3(1.31,.793,.186);
    }
    if(cell.x>.14)a*=smoothstep(.58,2.38,length(eye-site.xz));
    if(!OUTPUT_IS_SRGB)out_colour=pow((out_colour+.055)/1.055,vec3(2.4));
    ALBEDO=out_colour;
    ALPHA=clamp(a,.0,1.);
}
