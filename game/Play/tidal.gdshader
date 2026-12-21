shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
#include "res://Play/cistern.gdshaderinc"
// The first frame of a strike covers the line or circle already traced on
// the stone. The crest which peels away from that mark carries no damage.
uniform int gesture;
uniform float span;
uniform float elapsed;
uniform vec2 direction;
uniform bool low;
varying vec2 route;
varying float brink;
varying float curl;
float course(vec2 p){
    float outwards=dot(p,direction);
    float across=p.x*direction.y-p.y*direction.x;
    float t=elapsed;
    if(gesture==1)return abs(across)-2.77-.92*t;
    if(gesture==2)return length(p)-7.86-6.64*t;
    if(gesture==3)return length(p)-(10.8-11.94*t);
    if(gesture==4)return length(p)-t*21.;
    if(gesture==5)return length(p)-(t*10.);
    return length(p)-(t*13.);
}
void vertex(){
    route=VERTEX.xz;
    float t=elapsed;
    float residue=course(route);
    float r=length(route);
    float spike=sin(dot(route,vec2(4.451,1.312))+13.28*t);
    float lift=cos(dot(route,vec2(-1.322,4.421))-11.57*t);
    float break_at=1.-smoothstep(.59,1.,t);
    float peak=gleam(.013,1.45,abs(residue))*break_at;
    float flick=.68+.237*spike+.216*lift;
    float start=smoothstep(.0,.13,t);
    float power=gesture==1?1.95:gesture==2?1.53:gesture==4?2.176:.743;
    VERTEX.y+=peak*power*start*flick*(low?.171:1.);
    brink=peak;
    curl=flick;
    site=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz-vec3(0.,0.,level);
    facing=NORMAL;
}
void fragment(){
    vec2 p=route;
    float r=length(route);
    if(r>span)discard;
    float t=elapsed;
    float d=course(p);
    vec4 wave=waves(p+t*4.86);
    float broken=oxide(p*4.53+wave.xy+.73*t);
    float froth=oxide(p*2.15+wave.xy-.46*t);
    float f=d+froth*.73+broken*.33;
    float coil=gleam(.0,.71,abs(f));
    float foam=gleam(.032,.21,abs(f))+.47*gleam(.03,.13,abs(f+.37));
    float flash=gleam(.0,.33,t);
    float splash=0.;
    float life=gleam(.52,1.,t);
    if(gesture==1){
        float along=dot(p,direction);
        float across=p.x*direction.y-p.y*direction.x;
        float echo=length(vec2(across,along-(t*32.3-7.75)));
        splash+=gleam(.42,3.98,echo)*.77;
        float rush=sin(23.2*across+13.743*t+1.411*along);
        splash+=gleam(1.71,2.77,abs(across))*(.81+.193*rush);
    }
    if(gesture==2)splash+=gleam(6.6,7.86,r)*.77;
    if(gesture==3 || gesture==6){
        float width=gesture==3?.832:.783;
        float side=dot(direction,p)-cos(width)*r;
        splash+=(1.-smoothstep(-.4,.61,side))*.54;
        life*=1.-.91*smoothstep(-.31,.0,side)*smoothstep(2.4,2.61,r);
    }
    if(gesture==4){
        float spoke=pow(abs(sin(8.*atan(p.x,p.y+.00001)+r*.14-t)),10.);
        splash+=.55*spoke+.43*wave.z;
        flash+=.27;
    }
    vec2 trace=site.xz-viewing-vec2(0.,site.y*1.124-.611);
    float actor=smoothstep(.51,1.73,length(trace*vec2(1.,.616)));
    vec3 pearl=vec3(.69,1.,.987);
    vec3 deep=vec3(.123,.483,.961);
    if(gesture==4 || gesture==5){
        pearl=vec3(1.,.921,.632);
        deep=vec3(1.,.477,.123);
    }
    vec3 c=mix(deep,pearl,clamp(.17+.52*wave.z+.41*coil+froth*.43+.37*brink,0.,1.));
    c+=min(1.1,.37*flash+.33*foam+.41*wave.w+.43*coil)*vec3(.701,.879,1.);
    float a=life*(.63*coil+.26*brink+.53*foam+.31*curl*brink+flash*splash);
    a*=.61+.62*wave.x+broken*.67;
    a*=.37+.63*actor;
    ALBEDO=linear_ink(c);
    ALPHA=clamp(a*(low?.352:1.),0.,.892);
}
