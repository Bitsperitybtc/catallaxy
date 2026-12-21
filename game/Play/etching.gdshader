shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;

// Distances in metres to a finite segment. The contour stays still while
// the marks inside it fill. Alpha is evaluated on the ground behind feet.
uniform vec4 measure; // half-length, radius, fraction elapsed, radial padding
uniform vec4 style; // threat, feather, opacity, reduced movement
uniform vec4 pigment : source_color;
uniform float angle_limit=0.0;

float line_at(float dist, float width, float feather) {
    return 1.0 - smoothstep(width, width+feather, abs(dist));
}
void fragment() {
    float h=measure.x;
    float r=measure.y;
    float phase=measure.z;
    vec2 p=(UV-0.5)*2.0*(vec2(h,0.0)+vec2(r+measure.w));
    bool hostile=style.x>0.5;
    bool flight=style.y>0.5;
    float outside=length(vec2(max(0.0,abs(p.x)-h),p.y))-r;
    if(angle_limit>0.0){
        vec2 q=vec2(p.x,abs(p.y));
        vec2 edge_dir=vec2(cos(angle_limit),sin(angle_limit));
        float lateral=length(q-edge_dir*clamp(dot(q,edge_dir),0.0,r));
        bool inside=q.y*edge_dir.x<=q.x*edge_dir.y;
        outside=inside?max(outside,-lateral):lateral;
    }
    float w=clamp(fwidth(outside)*0.63,0.013,0.07);
    float fill=1.0-smoothstep(-w,w,outside);
    float rim=line_at(outside,hostile?0.038:0.025,w);
    float edge=line_at(outside,hostile?0.085:0.051,w);
    float side=abs(p.y);
    float ridge=clamp(1.0+outside*3.0,0.0,1.0)*fill;
    vec2 axis=vec2(p.x-clamp(p.x,-h,h),p.y);
    float a=atan(axis.y,axis.x+0.00001);
    float around=(axis.x==0.0 && h>0.0) ? p.x : a*r;
    float notch=abs(fract((around+0.55)/1.10)-0.5)*1.10;
    float inner=0.0;
    float alpha=0.0;
    vec3 base=pigment.rgb;
    vec3 light=mix(base,vec3(1.0,0.91,0.65),smoothstep(0.67,1.0,phase)*0.49);
    if(hostile) {
        // Solid scarlet, black outside stroke and inward teeth.
        float tooth=1.0-smoothstep(-0.02,0.02,notch-0.25-0.76*outside);
        inner=max(tooth*fill,line_at(outside+0.185,0.012,w)*0.47);
        alpha=fill*(0.175+0.21*phase)+ridge*0.19;
    } else {
        // Allies have broken rails, not inward teeth.
        float dashes=1.0-smoothstep(0.35,0.44,notch);
        rim*=mix(flight?0.77:0.15,1.0,dashes);
        edge*=mix(0.08,1.0,dashes);
        inner=line_at(outside+0.14,0.016,w)*dashes*0.31;
        alpha=fill*(flight?0.13:0.06)+0.13*ridge;
    }
    if(flight) {
        float shift=style.w>0.5?0.0:phase*1.6;
        float rake=abs(fract((p.x+0.82*side-shift)*0.43)-0.5);
        float guides=line_at(rake,0.012,0.016)*(1.0-smoothstep(r*0.52,r*0.74,side));
        inner=max(inner,fill*max(guides,line_at(side,0.012,w)*0.64));
    } else if(h>0.01) {
        // The fracture grows from the two rune stones to their meeting point.
        float thread=smoothstep(h*(1.0-phase)-0.12,h*(1.0-phase)+0.11,abs(p.x));
        float vein=p.y-0.082*sin(p.x*7.0)-0.042*sin(p.x*13.0);
        inner=max(inner,line_at(vein,0.018,w)*0.76*thread*step(abs(p.x),h));
        float seal=line_at(length(vec2(abs(p.x)-h,p.y))-(0.89-0.31*phase),0.019,w);
        inner=max(inner,seal*0.92);
    }
    vec3 outline=vec3(0.015,0.012,0.021);
    vec3 body=mix(base*0.62,light,ridge);
    body=mix(body,outline,edge);
    body=mix(body,light,min(1.0,rim+inner));
    if(angle_limit>0.0) {
        alpha*=0.49;
        inner*=0.82;
    }
    ALBEDO=body;
    ALPHA=style.z*min(1.0,max(max(edge*0.94,rim),alpha+inner*0.89));
}
