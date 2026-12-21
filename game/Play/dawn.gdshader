shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled, fog_disabled;

// A sun rising out of the mist behind the ridge. Work in a painter's
// palette, convert to linear light once at the end on a linear viewport.
uniform float elapsed = 0.0;
float grain(vec2 v) {
    vec3 n=fract(v.xyx*vec3(.11369,.13787,.09987));
    n+=dot(n,n.yzx+19.19);
    return fract((n.x+n.y)*n.z);
}
float paper(vec2 v){
    vec2 k=floor(v);
    vec2 a=fract(v);
    a=a*a*(3.-2.*a);
    return mix(mix(grain(k),grain(k+vec2(1.,0.)),a.x),
        mix(grain(k+vec2(0.,1.)),grain(k+vec2(1.,1.)),a.x),a.y);
}
float wash(vec2 v){
    float a=paper(v)*.53;
    a+=paper(v*2.9+1.32)*.27;
    a+=paper(v*7.7+5.68)*.14;
    return a+.06*paper(v*19.4);
}
void fragment(){
    vec2 p=UV*vec2(1.777778,1.);
    vec2 ray=p-vec2(.957,.242);
    float d=length(ray);
    float halo=exp(-6.*d);
    vec3 light=vec3(1.,.945,.707);
    vec3 sky=mix(vec3(.275,.528,.744),vec3(1.,.786,.666),smoothstep(-.095,.335,p.y));
    sky+=halo*vec3(.42,.23,.04);
    vec2 w=p*vec2(4.,8.)-vec2(.025,.002)*elapsed;
    float steam=wash(w+3.);
    float clouds=wash(w+vec2(.31*steam,steam));
    float billows=smoothstep(.384,.394,clouds)*.34+smoothstep(.425,.44,clouds)*.33+smoothstep(.452,.49,clouds)*.27;
    vec3 peach=mix(vec3(1.,.909,.765),vec3(.956,.675,.67),smoothstep(.4,.60,clouds));
    peach=mix(peach,vec3(.72,.563,.678),smoothstep(.581,.78,clouds));
    sky=mix(sky,peach,.76*billows*smoothstep(.06,.27,d));
    sky=mix(sky,light,.68*exp(-d*11.));
    sky=mix(sky,vec3(1.,1.,.907),1.-smoothstep(.057,.061,d));
    float bars=paper(w*vec2(.755,10.)-vec2(.03*elapsed,0.));
    sky=mix(sky,light,.62*smoothstep(.65,.97,bars)*smoothstep(.075,.29,p.y));
    vec3 mist=vec3(.984,.802,.726);
    // Each ridge has its own skyline. The sun catches the flakes on
    // the western slopes of the most distant one.
    float valley=1.-smoothstep(.027,.32,abs(p.x-.96));
    for (int i=0;i<3;i++){
        float f=float(i);
        float rough=wash(vec2(9.9*p.x,6.*f+25.7));
        float peak=abs(p.x-1.42)*.68;
        float h=.316+f*.08-.094*sin(12.*p.x+1.6*f)*.47-.213*rough+valley*.055;
        if(i==0){h=min(h,.184+peak-.197*rough);}
        if(p.y>h){
            vec3 c=mix(vec3(.632,.599,.716),vec3(.19,.412,.544),f*.46);
            float stripe=wash(vec2(47.*(p.x-.56*p.y),7.8*p.y));
            c+=vec3(.18,.101,.085)*smoothstep(.42,.54,stripe)*(.87-.28*f);
            if(i==0 && p.y<.14+.069*stripe)c=mix(c,light,.72);
            c=mix(c,mist, .36*halo+.69*smoothstep(.0,.177,p.y-h+bars*.029));
            sky=mix(sky,c,smoothstep(0.,.0028,p.y-h));
        }
    }
    sky+=vec3(.1,.049,.004)*halo+(grain(floor(p*1321.))-.5)*.021;
    ALBEDO=OUTPUT_IS_SRGB?sky:pow(sky,vec3(2.2));
}
