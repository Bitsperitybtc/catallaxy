shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled, blend_mix;

// Two layers of the same night sky. A tilted vault follows the quartz.
// Its shadow and the fractured caustics after impact stay on the ground.
varying flat vec4 scene;
void vertex() {
    scene=INSTANCE_CUSTOM;
}

float noise_at(vec2 p) {
    vec3 n=fract(vec3(p.x,p.y,p.x)*vec3(.1031,.1375,.1371));
    n+=dot(n,n.yzx+19.19);
    return fract((n.x+n.y)*n.z);
}
float value_at(vec2 p) {
    vec2 i=floor(p);
    vec2 f=fract(p);
    vec2 q=f*f*(3.-2.*f);
    return mix(mix(noise_at(i),noise_at(i+vec2(1.,0.)),q.x),
               mix(noise_at(i+vec2(0.,1.)),noise_at(i+vec2(1.,1.)),q.x),q.y);
}
float vein(float x,float b,float w){
    return 1.-smoothstep(b,b+w,abs(x));
}

void fragment() {
    float q=scene.x;
    float part=scene.y;
    bool hostile=scene.z>.5;
    float opacity=scene.w;
    vec2 p=UV*2.-1.;
    float r=length(p);
    float phi=atan(p.y,p.x+.00001);
    float w=clamp(fwidth(r)*.74,.005,.061);
    float rad=phi+q*.96+r*1.41;
    vec2 curl=vec2(cos(rad),sin(rad))*r;
    float vapor=.58*value_at(4.5*curl+vec2(.8*q,-.3*q))+.31*value_at(p*9.-curl*2.)+.11*value_at(p*24.);
    vec3 night=hostile?vec3(.093,.003,.026):vec3(.006,.009,.071);
    vec3 mist=hostile?vec3(.74,.047,.09):vec3(.113,.071,.54);
    vec3 arc=hostile?vec3(1.,.276,.091):vec3(.057,.71,1.);
    vec3 dawn=vec3(1.,.723,.261);
    vec3 shine=vec3(.92,.983,1.);
    vec3 color=night;
    float alpha=0.;
    if (part<.5) {
        // Winding nebulae across a convex lens, with a parallax star layer.
        float d=r-.68;
        float paint=smoothstep(.15,.83,vapor);
        float corona=smoothstep(.39,.714,r);
        float lattice=sin(rad*3.+4.*vapor+q*2.);
        float cloud=smoothstep(.27,.93,lattice*vapor+.39);
        color=mix(night,mist,paint*.72);
        color=mix(color,arc,cloud*.6);
        color*=.88-.18*floor(3.*vapor);
        color+=arc*(pow(corona,3.)*.92+vein(d,.013,w));
        color+=dawn*vein(d+.066,.004,w*.75);
        vec2 g=(p*.81+curl*.14)*22.+vec2(q*1.28,-q);
        vec2 points=fract(g)-.5;
        float light=noise_at(floor(g));
        float glitter=smoothstep(.71,.91,light)*(1.-smoothstep(.0,.24,length(points)));
        color+=shine*glitter*1.4;
        color+=shine*.68*(1.-smoothstep(0.,.32,r));
        float haze=1.-smoothstep(.69,.94,r+.14*(vapor-.5));
        alpha=.91*(1.-smoothstep(.675,.7,r))+.56*haze*corona;
    } else if(part<1.5) {
        float reach=smoothstep(.0,.47,q);
        float rim=smoothstep(.46,.79,r)*(1.-smoothstep(.79,.86,r));
        color=mix(night,mist,vapor*.19)+arc*rim*.323;
        alpha=reach*(.42+.25*q)*(.64+.36*vapor)*(1.-smoothstep(.63,.844,r));
    } else {
        // A radial fracture propagates from a single blow. The small
        // displacements change slope at four radii like chipped glass.
        float travel=1.-pow(max(0.,1.-q),4.3);
        float d=r-.77*travel;
        float a=phi*1.91+vapor*.39;
        float groove=abs(fract(a)-.5)*max(r,.047);
        float seam=vein(groove,.008,w)*smoothstep(.16,.3,r);
        float piece=floor(a);
        float cut=noise_at(vec2(piece,1.));
        float k=fract(r*4.+cut+vapor*.52);
        float facets=(.42+.58*cut)*(1.-smoothstep(.34,.77,k));
        float split=max(seam,vein(k-.16,.009,.083)*.62);
        float wave=vein(d,.02,.165);
        float shell=1.-smoothstep(.61,.91,r);
        float local=1.-smoothstep(-.02,.16,d);
        color=mix(night,mist,facets*.74);
        color=mix(color,arc,split+wave*.48);
        color+=arc*pow(wave,4.)+shine*vein(d-.022,.003,w);
        color+=shine*(1.-smoothstep(.0,.61,r))*(1.-smoothstep(.0,.48,q));
        alpha=(.63+facets*.28)*local*shell+wave*.58;
    }
    ALBEDO=color;
    ALPHA=clamp(alpha*opacity,0.,1.);
}
