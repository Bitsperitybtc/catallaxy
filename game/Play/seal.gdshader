shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled, blend_premul_alpha;

// One handwriting for everything that is aimed and everything that threatens.
// The bright line is the exact border of the hit area. Inside it the light
// gathers at the rim and fades towards the middle, so the ground stays visible.
// Custom data: half length, radius, elapsed fraction, style * 8 + opening angle.
// Styles: 0 own, 1 hostile, 2 range only, 3 own projectile.
uniform float calm=0.0;
varying flat vec4 measure;
varying flat vec3 pigment;
varying flat float strength;
const float SPARE=0.42;

void vertex() {
    measure=INSTANCE_CUSTOM;
    pigment=pow(COLOR.rgb,vec3(2.2));
    strength=COLOR.a;
}
void fragment() {
    float h=measure.x,r=measure.y,phase=measure.z;
    int style=int(floor(measure.w/8.0+0.001));
    float angle=measure.w-float(style)*8.0;
    vec2 p=(UV-0.5)*2.0*vec2(h+r+SPARE,r+SPARE);
    vec2 axis=vec2(p.x-clamp(p.x,-h,h),p.y);
    float d=length(axis)-r;
    float cone=0.0;
    if(angle>0.01) {
        vec2 q=vec2(p.x,abs(p.y));
        vec2 e=vec2(cos(angle),sin(angle));
        float lateral=length(q-e*clamp(dot(q,e),0.0,r));
        bool inside=q.y*e.x<=q.x*e.y;
        d=inside?max(d,-lateral):lateral;
        cone=1.0;
    }
    float px=max(fwidth(d),0.004);
    float t=calm>0.5?0.0:TIME;
    float inside=1.0-smoothstep(-px,px,d);
    float size=min(r,1.6);
    float line=1.0-smoothstep(0.012+px*0.45,0.012+px*1.45,abs(d));
    float halo=exp(-max(d,0.0)*13.0)*(1.0-inside)*(1.0-smoothstep(SPARE*0.6,SPARE,d));
    float shelf=exp(d/(0.3*size))*inside;
    vec3 white=vec3(1.0,0.98,0.94);
    vec3 light=vec3(0.0);
    float cover=0.0;
    float around=length(axis)>0.0001?atan(axis.y,axis.x):0.0;

    if(style==2) {
        // Reach. A hairline with a breath of light on the inside.
        float veil=exp(d*2.4)*inside;
        light=pigment*(line*0.62+veil*0.10+halo*0.10);
        cover=line*0.42+veil*0.05;
    } else {
        bool foe=style==1;
        // A glint walks along the border, calm and slow.
        float way=h>0.02&&abs(p.x)<h?p.x*0.32*sign(p.y+0.0001):around*0.6366;
        float glint=pow(0.5+0.5*sin(way*3.14159-t*1.9),10.0);
        // The second line sits inside and is broken four times.
        float second=0.0;
        if(r>0.75&&cone<0.5) {
            float gap=smoothstep(0.10,0.17,abs(fract(around*0.63662+0.5)-0.5));
            second=(1.0-smoothstep(px*0.5,px*1.4,abs(d+min(0.17,r*0.11))))*(h>0.02?1.0:gap);
        }
        // Lanes fade in from the hand and gather at the tip.
        float run=h>0.02?smoothstep(-h-r,h+r,p.x):1.0;
        float lane=h>0.02&&!foe?mix(0.35,1.0,run):1.0;
        float fill=inside*(foe?0.17:0.10)+shelf*(foe?0.34:0.26);
        if(style==3) {
            float beat=fract((p.x-t*2.6-abs(p.y)*0.75)*0.36);
            fill+=inside*smoothstep(0.82,0.97,beat)*(1.0-smoothstep(0.97,1.0,beat))*0.22*run;
        }
        if(foe) {
            // Time runs outwards. When the bright front meets the border it hits.
            float depth=clamp(-d/max(r,0.01),0.0,1.0);
            float front=1.0-phase;
            fill+=inside*smoothstep(front-0.03,front+0.03,depth)*0.17;
            fill+=inside*exp(-abs(depth-front)*r*9.0)*0.42*step(0.01,phase);
        }
        float rim=line*(foe?1.0:0.86)+second*0.34;
        vec3 tone=mix(pigment,white,foe?0.22+0.3*phase:0.42+0.5*glint);
        light=pigment*(fill*0.95+halo*0.38)*lane+tone*rim*lane;
        // A dark seat under the light keeps it readable on snow and on grass.
        float seat=(1.0-smoothstep(0.03,0.13,abs(d)))*0.34;
        cover=clamp(fill*0.62*lane+rim*lane*0.8+seat*lane,0.0,1.0);
    }
    ALBEDO=light*strength;
    ALPHA=clamp(cover*strength,0.0,1.0);
}
