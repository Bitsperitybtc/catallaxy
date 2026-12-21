shader_type spatial;
render_mode unshaded, cull_back;
uniform sampler2D grain : repeat_enable, filter_nearest;
uniform float time;
uniform float night;
uniform vec2 spring;
varying vec2 course;
varying float height;

float n(ivec2 cell) {
    return texelFetch(grain,cell & ivec2(255),0).r-.5;
}
float paint(vec2 p) {
    ivec2 cell=ivec2(floor(p));
    vec2 f=fract(p);
    return mix(mix(n(cell),n(cell+ivec2(1,0)),f.x),mix(n(cell+ivec2(0,1)),n(cell+ivec2(1)),f.x),f.y);
}
void vertex() {
    vec3 origin=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    course=origin.xz;
    height=origin.y;
}
void fragment() {
    vec2 p=floor(course*36.)/36.;
    float mid=p.x<500.?129.:804.;
    float wide=mid<500.?1.21:1.75;
    float x=(p.x-mid)/wide;
    vec2 eddy=vec2(1.13*x,.62*p.y);
    float bend=x+.166*paint(eddy)+.274*paint(eddy*.49+1.31)+.063*sin(p.y*1.22);
    float bank=smoothstep(.35,1.3,abs(bend));
    float flow=p.y-time*1.93+.26*paint(eddy);
    float swell=paint(vec2(5.3*x,1.54*flow));
    vec2 brush=vec2(12.*bend+swell,flow*1.72);
    float streak=.72*paint(brush)+.44*paint(brush*2.7+vec2(.112,.924)*time)+.21*paint(p*15.);
    float rapids=paint(vec2(x,p.y*.83))+.17*paint(brush*.48);
    float spume=smoothstep(.27,.57,streak*.703+rapids+.13*bank);
    vec3 stream=mix(vec3(.109,.246,.324),vec3(.243,.441,.518),clamp(.42+streak+swell*.24,0.,1.));
    stream=mix(stream,vec3(.523,.634,.687),spume);
    stream=mix(stream,vec3(.09,.134,.231),bank*.79);
    float cloud=paint(vec2(course.x*.4+time*.12,course.y*.32))+.29*swell;
    vec3 c=mix(stream,vec3(.486,.61,.702),smoothstep(.0,.62,cloud)*.48);
    float froth=1.-smoothstep(.2,1.55,length((course-spring)*vec2(.77,1.4))+streak*.56);
    if(height>-6.324 && mid>500.) {
        vec2 column=vec2(13.13*x,height*.912+time*6.14);
        float foam=paint(column)+.37*paint(column*2.7+time)+.59*paint(column*vec2(.5,.41));
        c=mix(vec3(.157,.367,.481),vec3(.745,.887,.932),clamp(.507+foam+froth*.5,0.,1.));
        c*=.713+smoothstep(-2.,-.3,-height)*.267;
    } else {
        c=mix(c,vec3(.748,.88,.912),froth*(.761+.42*streak));
    }
    c*=vec3(1.)-vec3(.57,.48,.33)*night;
    if (!OUTPUT_IS_SRGB)c=pow(max((c+.055)/1.055,vec3(.0)),vec3(2.4));
    ALBEDO=c;
}
