shader_type spatial;
render_mode cull_back, ambient_light_disabled, specular_disabled;
uniform float time;
uniform float push;
uniform float pulse;
uniform float breath;
uniform float part;
uniform float retreat;
uniform float grace;
uniform vec3 companion;
uniform float rival;
varying vec3 actual;
varying vec3 local;
varying vec3 plane;
varying float bend;
float band(float x,float w,float feather){return 1.-smoothstep(w,w+feather,abs(x));}
void vertex(){
    vec3 q=VERTEX;
    vec3 n=NORMAL;
    float t=time;
    float flow=t*3.553+push*.61;
    float trail=smoothstep(.204,6.293,-q.z);
    float membrane=smoothstep(.56,.613,COLOR.a)*(1.-smoothstep(.835,.89,COLOR.a));
    if(part<.5){
        float sweep=sin(flow+q.z*.816);
        float arc=sin(flow+q.z*.712+.527);
        float tail=(.91+.65*push)*trail;
        float flick=sin(5.*t+q.z*1.35+.7*q.y);
        float curl=sin(4.321*t+q.z*1.32-q.x*.411);
        float dx=(1.74*sweep+flick*membrane*.233)*tail;
        float dy=trail*(.49*arc+flick*.18)+.069*membrane*curl;
        float turn=-1.24*arc*tail;
        float lateral=q.x;
        q.x=dx+cos(turn)*lateral;
        q.z+=lateral*sin(turn)+.37*trail*abs(sweep);
        q.y+=dy;
        n=vec3(cos(turn)*n.x-sin(turn)*n.z,n.y,sin(turn)*n.x+cos(turn)*n.z);
    }
    else if(part<1.5){
        float tip=smoothstep(.0,2.4,length(q.xz));
        q.y+=tip*(.282*sin(flow-q.z*.94)+.063*sin(q.x*4.6+t*7.));
        q.x+=tip*sign(q.x)*.158*sin(flow+q.z*.8+.334);
    }
    else if(part<2.5){
        float tip=smoothstep(.21,3.52,length(q));
        q.y+=tip*(.37*cos(t*3.2+q.x*.46+q.z)+.117*sin(t*4.6+.81*q.z));
        q.x+=.239*tip*sin(t*3.121+q.z*.677);
    }
    bend=trail;
    VERTEX=q;
    NORMAL=n;
    local=VERTEX;
    actual=(MODEL_MATRIX*vec4(q,1.)).xyz;
    plane=normalize(MODEL_NORMAL_MATRIX*n);
}
void fragment(){
    vec3 p=actual;
    vec3 n=normalize(plane);
    float cutout=fract(52.982*.99999*fract(dot(floor(FRAGCOORD.xy),vec2(.06711056,.00583715))));
    float transparent=retreat;
    if(rival>.5){
        vec2 delta=p.xz-companion.xz;
        delta.y-=1.124*(p.y-companion.y-.832);
        float front=smoothstep(-.32,.41,p.z-companion.z);
        transparent=max(transparent,(1.-smoothstep(.39,1.53,length(delta*vec2(1.,.51))))*front);
    }
    if(transparent>cutout)discard;
    float kind=COLOR.a;
    float gilt=band(kind-.42,.019,.013);
    float pearl=band(kind-.23,.036,.014);
    float water=band(kind-.71,.127,.013);
    float wound=band(kind-.083,.03,.021);
    float pot=band(kind-.531,.021,.013);
    float glass=pearl+water+pot;
    float t=time;
    vec3 b=COLOR.rgb;
    float f=.5+.5*sin(p.z*3.71+3.156*p.y+.941*t+1.423*sin(p.x*3.441-.238*t));
    float l=.5+.5*sin(.6*p.x+4.18*p.y-2.147*p.z-1.6*t+.892*sin(2.07*p.x+1.87*t));
    float glint=pow(f*l,3.);
    vec3 sun=normalize(vec3(-.442,.567,.71));
    float key=clamp(dot(n,sun)*.733+.269,0.,1.);
    float edge=pow(1.-abs(dot(NORMAL,VIEW)),2.3);
    vec3 patina=mix(vec3(.086,.237,.239),vec3(.39,.21,.062),l);
    vec3 high=mix(vec3(.42,.816,1.),vec3(1.,.773,.399),f);
    b+=glass*(patina*(.14+.24*glint)+high*(.21*glint+.135*edge));
    b+=gilt*(vec3(.41,.39,.237)*pow(key,5.)-.09*pow(1.-key,3.));
    b+=water*(.042+.044*sin(2.*local.x+t));
    b+=.033*glint+.159*edge*(glass+gilt);
    b=mix(b,mix(vec3(.053,.133,.252),vec3(.25,.68,.783),key),grace*.71);
    b+=wound*breath*vec3(.281,.072,.037);
    b=mix(b,vec3(1.,.941,.712),.413*pulse);
    b*=.927;
    vec3 ink=pow(max(b,vec3(.0)),vec3(2.2));
    ALBEDO=ink;
    EMISSION=ink*(.14+.14*pearl+.151*water+.111*gilt+.155*glass*glint+.142*pulse+
        wound*(.281+.863*breath+.171*sin(t*6.02))+.61*grace*edge);
}
void light(){
    if(LIGHT_IS_DIRECTIONAL){
        float key=clamp(.24+.78*dot(NORMAL,LIGHT),0.,1.);
        DIFFUSE_LIGHT+=mix(vec3(.35,.412,.634),vec3(1.,1.,.956)+key*vec3(.119,.112,.066),key*.67+.168+.13*ATTENUATION);
    }else DIFFUSE_LIGHT+=LIGHT_COLOR*ATTENUATION*.3;
}
