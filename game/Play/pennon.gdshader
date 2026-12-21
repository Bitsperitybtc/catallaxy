shader_type spatial;
render_mode cull_disabled, diffuse_burley, specular_schlick_ggx;
uniform vec3 guild : source_color;
uniform float wind;
uniform int stars;
uniform int seal;
uniform float open : hint_range(0,1.08)=1.0;
varying vec2 cloth;
const float W = 1.71;
void vertex() {
    // The top edge remains on the bar as the free hem lifts into the wind.
    cloth=vec2(VERTEX.x,-VERTEX.y)/W;
    float x=cloth.x;
    float h=cloth.y;
    float pend=h/1.82;
    float u=sin(9.8*x-2.27*h+wind*.91);
    float v=sin(wind*1.63+3.44*x-h*3.43);
    float crosswind=.54+.17*sin(wind*.26)+.16*sin(wind*.45+h);
    VERTEX.x+=pend*pend*(crosswind+.168*u);
    VERTEX.z+=.055+pend*(.218+.123*v+.058*u)+.054*sin(18.*x+.91*v)*smoothstep(0.,.61,h);
    VERTEX.y+=pend*pend*(.135+.089*sin(wind*1.09-1.42*h+2.*x))+.05*pend*u;
    VERTEX.y*=open;
    VERTEX.z+=.051*(1.-open)*sin(h*15.);
}
float line(float dist,float width,float aa) {
    return 1.-smoothstep(width-aa,width+aa,abs(dist));
}
void fragment() {
    vec2 p=vec2(abs(cloth.x),cloth.y);
    float aa=clamp(.65*fwidth(p.y),.004,.036);
    float to_edge=min(.5-p.x,1.85-p.x-p.y);
    float rim=max(line(to_edge-.045,.019,aa),line(to_edge-.103,.006,aa));
    rim=max(rim,line(p.y-.097,.016,aa));
    // A diamond suspended between two swept feathers. A second family
    // encloses its lozenge in the stepped arch of a stone gate.
    vec2 c=p-vec2(0.,.707);
    float d=c.x+abs(c.y)*.71;
    float emblem=line(d-.267,.027,aa);
    float ink=line(d,.119,aa);
    if(seal>2) {
        for(int i=0;i<3;i++) {
            float f=float(i);
            float e=c.y+1.764*c.x-.33+.117*f;
            float segment=smoothstep(.094+.051*f,.17+.051*f,c.x)*(1.-smoothstep(.339,.379,c.x));
            emblem=max(emblem,segment*line(e,.035,aa));
        }
    } else {
        float detail=min(abs(c.y+.086+.64*c.x),abs(c.x-.31));
        emblem=max(emblem,line(detail,.022,aa)*(1.-smoothstep(.342,.364,c.x))*
            smoothstep(.124,.201,c.x)*(1.-smoothstep(.02,.11,c.y))*smoothstep(-.4,-.314,c.y));
    }
    for(int j=0;j<3;j++){
        if(j>=stars)break;
        vec2 q=cloth-vec2((float(j)-.5*float(stars-1))*.17,1.248);
        ink=max(ink,line(abs(q.x)+abs(q.y),.056,aa));
    }
    float core=line(c.x+abs(c.y),.035,aa);
    float metal=max(rim,max(emblem,core));
    float thread=1.+.041*cos(118.*cloth.y);
    vec3 dye=mix(guild*.48,guild*1.12,smoothstep(.0,.32,to_edge));
    dye*=.81+.16*smoothstep(.14,.72,p.y)+.07*cos(13.13*p.x+1.78*p.y);
    vec3 color=mix(mix(dye,vec3(.978,.905,.653),ink),vec3(.941,.536,.157),metal);
    vec3 n=normalize(cross(dFdx(VERTEX),dFdy(VERTEX)));
    if(dot(n,VIEW)<0.)n=-n;
    NORMAL=n;
    ALBEDO=color*thread;
    METALLIC=.19*metal;
    ROUGHNESS=.89-.43*metal;
}
