// The colours of the land. Ground and every blade take their colour from the same
// broad, slow washes, so the grass grows out of the painted floor.
uniform float twilight=0.;
uniform float moonlight=0.;
// Whole numbers only: a sine hash differs in the last bit between two
// neighbouring cells and leaves visible seams.
float seed_at(vec2 i){
    uvec2 q=uvec2(ivec2(i))*uvec2(1597334677u,3812015801u);
    uint n=(q.x^q.y)*1597334677u;n=n^(n>>15u);n=n*2246822519u;n=n^(n>>13u);
    return float(n>>8u)/16777215.;
}
float swell(vec2 p){
    vec2 i=floor(p),f=fract(p);f=f*f*f*(f*(f*6.-15.)+10.);
    return mix(mix(seed_at(i),seed_at(i+vec2(1.,0.)),f.x),mix(seed_at(i+vec2(0.,1.)),seed_at(i+vec2(1.)),f.x),f.y);
}
float orchard(vec2 p){return (1.-smoothstep(-56.,-32.,p.x))*(1.-smoothstep(28.,71.,abs(p.y)));}
float ruins(vec2 p){return (1.-smoothstep(-58.,-31.,p.y))*(1.-orchard(p))*(1.-smoothstep(61.,102.,p.x));}
float woods(vec2 p){return smoothstep(160.,235.,p.x)*step(p.y,120.);}
float frost(vec2 p){return p.x<500. || p.y>120.?0.:smoothstep(535.,628.,p.x+(swell(p*.08)-.5)*30.);}
vec3 turf(vec2 p){
    float wide=swell(p*.043+3.7),mid=swell(p*.13+vec2(9.1,2.3)),fine=swell(p*.47);
    float t=wide*.62+mid*.3+fine*.08;
    vec3 c=mix(vec3(.17,.41,.26),vec3(.35,.57,.21),smoothstep(.26,.5,t));
    c=mix(c,vec3(.58,.72,.25),smoothstep(.48,.72,t));
    c=mix(c,vec3(.76,.7,.3),smoothstep(.62,.86,mid)*.3);
    c=mix(c,c*vec3(1.2,1.03,.86)+vec3(.05,.01,.02),orchard(p)*.8);
    c=mix(c,c*vec3(.72,.95,1.2)+vec3(.02,.02,.05),ruins(p)*.8);
    vec3 moss=mix(vec3(.09,.27,.23),vec3(.2,.42,.23),smoothstep(.28,.52,t));
    moss=mix(moss,vec3(.42,.55,.25),smoothstep(.54,.78,t));
    return mix(c,moss,woods(p));
}
// What lies on the ground: the same turf without its light tips, or snow.
vec3 sward(vec2 p){
    vec3 c=turf(p)*(.79+.09*swell(p*2.3));
    float cold=frost(p);
    if(cold<=0.)return c;
    float drift=swell(p*.11+5.)*.6+swell(p*.43)*.28+swell(p*2.1)*.12;
    vec3 snow=mix(vec3(.6,.7,.86),vec3(.93,.96,1.),smoothstep(.3,.66,drift));
    // Bare patches of cold grass where the wind has been.
    return mix(c,mix(c*vec3(.8,.9,1.)+.05,snow,smoothstep(.2,.34,drift+cold*.14)),cold);
}
vec3 earth(vec2 p){
    vec3 c=mix(vec3(.6,.47,.33),vec3(.79,.66,.47),swell(p*.6)*.6+swell(p*2.3)*.24+swell(p*6.1)*.16);
    c=mix(c,c*vec3(.74,.72,.7),woods(p));
    return mix(c,mix(vec3(.5,.5,.56),vec3(.74,.77,.84),swell(p*.8)*.6+swell(p*3.)*.4),frost(p));
}
vec3 hour(vec3 c){
    c*=mix(vec3(1.),vec3(.52,.63,.818),twilight*.74);
    return c*mix(vec3(1.),vec3(.452,.604,.837),moonlight);
}
// Shadows of clouds wander over everything that stands in the open.
vec3 overcast(vec3 c,vec2 p,float time){
    float cloud=smoothstep(.5,.68,swell(p*.026+vec2(time*.012,time*.005))*.75+swell(p*.071+time*.017)*.25);
    return c*mix(vec3(1.),vec3(.66,.76,.9),cloud*.6);
}
vec3 to_linear(vec3 c){return pow(max((c+.055)/1.055,vec3(0.)),vec3(2.4));}
// All open water. Deep is zero at the bank and one in the middle.
vec3 stream(vec2 p,float deep,float time){
    float ripple=swell(p*vec2(1.3,.55)-vec2(0.,time*.6));
    float net=abs(swell(p*1.15+vec2(ripple*1.6,time*.16))-swell(p*1.3+vec2(7.-time*.13,ripple*1.4)));
    vec3 c=mix(vec3(.4,.69,.64),vec3(.07,.33,.45),smoothstep(-.05,.75,deep+(ripple-.5)*.4));
    c+=vec3(.2,.26,.22)*(1.-smoothstep(.0,.055,net))*(1.-.55*deep);
    return c+vec3(.26,.28,.24)*smoothstep(.8,.9,swell(p*vec2(.8,4.2)+vec2(ripple+time*.25,-time*.5)));
}
