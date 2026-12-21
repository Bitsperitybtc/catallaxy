// Brushwork in world metres. The sampler uses the very same seed as the
// stipple in ground.gdshader with hardware bilinear filtering between dabs.
uniform sampler2D wash_grain : repeat_enable, filter_linear;
uniform float wind_strength = 1.0;
uniform sampler2D occlusion : repeat_disable, filter_linear;
float dab(vec2 p) {
    return textureLod(wash_grain, (p+.5)/256., 0.).r-.5;
}

float rounded_slab(vec2 local) {
    vec2 k=abs(local);
    return max(max(k.x,k.y),.5*(k.x+k.y)+.039);
}

// Cut blocks in staggered courses. The chamfer catches the light on the
// near-west edge and rolls off on the other. The joints can carry moss.
vec3 limestone(vec2 uv,vec2 origin,float haze,float rough,float grit,vec3 colour,vec3 joint) {
    vec2 id=floor(uv);
    vec2 local=fract(uv)-.5;
    float face=dab(id+origin);
    float tilt=dab(id+origin+vec2(23.,17.));
    local+=vec2(local.y,-local.x)*tilt*.115;
    float distance=rounded_slab(local)+.047*rough+.031*grit;
    float feather=smoothstep(.349,.446,distance);
    float ridge=clamp(dot(local,vec2(-1.59,1.))+.11,-1.,1.);
    float edge=feather*(.155*ridge-.047);
    vec3 vein=mix(vec3(.94,.99,1.05),vec3(1.09,.985,.9),face+.5);
    vec3 tint=vein*colour+.093*face+.064*haze+.056*rough+.042*grit+edge;
    return mix(joint+.08*rough,tint,fade(.438,.499,distance));
}

// A worn brass compass and eight kite-shaped petals. Keep its relief within
// the range of the surrounding stone. Warnings above it must dominate.
vec3 windrose(vec2 q,float r,float a,float haze,float grit,float rough) {
    float petal=cos(a*8.)*.5+.5;
    float fold=abs(fract(a*1.27323954+.5)-.5)*2.;
    float wedge=abs(fract(a*.63661977+.5)-.5)*2.;
    float ray=2.86+.84*step(wedge,.5);
    float leaf=min(r-.49,ray-r)*.49-fold*r*.39;
    float bevel=fade(.022,.069,abs(leaf));
    float interior=smoothstep(-.018,.022,leaf);
    vec3 base=mix(vec3(.33,.366,.37),vec3(.547,.562,.519),petal);
    float cut=step(0.,sin(8.*a));
    vec3 tip=mix(vec3(.718,.546,.349),vec3(.895,.801,.585),cut);
    tip+=.065*haze+.044*rough;
    float fillet=min(abs(r-.57),abs(r-3.85));
    vec3 motif=mix(base,tip,interior);
    motif=mix(motif,vec3(.404,.302,.227),bevel*.8);
    motif=mix(motif,vec3(.785,.654,.418),fade(.035,.1,fillet));
    if(r<.535)motif=mix(vec3(.408,.419,.371),vec3(.83,.68,.376),fade(.05,.074,abs(length(q)-.29)));
    // Wear and fissures interrupt the rays and the outer band.
    motif+=.044*grit+.08*haze+.038*rough;
    return motif;
}

vec3 square_paving(vec3 terrain,vec2 p,float lane,float grit,float haze,float rough) {
    vec2 q=p-vec2(.17,-.24);
    float r=length(q);
    float a=atan(q.y,q.x+.00002);
    float worn=rough*.4+grit*.18+haze*.47;
    float court=fade(6.48,7.23,r+worn*.51);
    // Cobbled approaches meet the market roads and fade into cart tracks.
    float stub=fade(10.,19.5,r+.96*worn);
    float slabs=fade(1.06,2.1,lane+.57*worn)*stub;
    vec2 blocks=p*vec2(1.58,2.29);
    blocks.y+=.072*dab(p*.91)+.041*rough;
    blocks.x+=.53*floor(blocks.y)+.18*dab(p*.67)+.05*rough;
    vec3 joint=mix(vec3(.354,.298,.257),vec3(.347,.399,.242),smoothstep(.0,.32,haze));
    vec3 stone=limestone(blocks,vec2(3.,11.),haze,rough,grit,vec3(.748,.643,.506),joint);
    vec3 result=mix(terrain,stone,slabs*clamp(.79+.6*worn,.17,.97));
    if(court<=0.)return result;
    float radius=r+.017*grit+.023*rough+.024*haze;
    float row=floor(radius*2.);
    float count=8.*max(1.,floor(.61*row+.84));
    vec2 polar=vec2(a*.15915494*count+.5*mod(row,2.)+.024*rough,radius*2.);
    float rim=max(fade(.0,.05,abs(row-8.)),fade(.0,.05,abs(row-12.)));
    vec3 wall=mix(vec3(.745,.642,.505),vec3(.506,.499,.449),rim);
    vec3 ring=limestone(polar,vec2(7.,2.),haze,rough,grit,wall,joint);
    if(radius<4.){
        vec3 mosaic=windrose(q,radius,a,haze,grit,rough);
        float damage=clamp(.78+.36*haze+.15*rough+.2*grit,.41,.88);
        ring=mix(stone,mosaic,damage);
    }
    float pin=min(abs(radius-4.33),abs(radius-6.18));
    float teeth=abs(fract(a*6.3661977+.5)-.5)*.8+pin;
    ring=mix(ring,vec3(.828,.707,.46)+rough*.09,fade(.025,.051,pin)*.72);
    ring=mix(ring,vec3(.856,.697,.404)+grit*.09,fade(.102,.148,teeth));
    return mix(result,ring,court);
}

vec3 riverbed(vec2 p,float dist,float width,float grit,float haze,float swell,float flow) {
    float u=dist/width;
    float margin=abs(u);
    float downstream=p.y-air*1.03;
    float shift=dab(vec2(p.x*3.1,downstream*1.8))+.47*dab(vec2(p.x*7.,downstream*3.36));
    vec2 under=p*vec2(2.07,2.82)+vec2(shift*.28,flow*.49);
    under.x+=.37*floor(under.y);
    float stone=fade(.29,.55,length(fract(under)-.5)+.28*dab(p*10.));
    float gravel=stone*(.64+.65*dab(floor(under)));
    // Warm bottom in the shallows, cool streaks in the main current.
    float depth=clamp(margin+.26*shift+.14*swell+.13*sin(.73*p.y)*sign(u)+.14*haze,0.,1.);
    vec3 blue=mix(vec3(.098,.316,.376),vec3(.159,.565,.556),smoothstep(.0,.85,depth));
    vec3 shallow=mix(vec3(.418,.592,.456),vec3(.53,.69,.604),.5+haze);
    vec3 water=mix(blue,shallow,smoothstep(.67,1.,depth));
    water+=vec3(.142,.147,.097)*gravel*smoothstep(.16,.88,margin);
    water+=vec3(.05,.114,.117)*shift+.088*haze+.028*grit;
    float warp=dab(p*vec2(1.6,4.7)+vec2(1.,-air*.76));
    vec2 caustic=p*vec2(3.64,4.34)+vec2(warp,shift)*.89;
    float trace=abs(dab(caustic-vec2(.14,.86)*air)+.52*dab(caustic*1.84+air*.52));
    water+=vec3(.135,.177,.132)*fade(.008,.066,trace)*(.22+.78*depth);
    // Horizontally broken, inverted reflections of the banks.
    float glint=dab(vec2(p.x*2.7+.26*warp,11.*p.y-air*2.31));
    float sheen=dab(vec2(p.x*.79,p.y*2.-air*.328)+vec2(shift,.34*glint));
    float shimmer=glint*.56+sheen*.33+warp*.18+.2*swell;
    float highlight=smoothstep(.215,.47,shimmer);
    float shadow=smoothstep(.14,.36,-shimmer);
    water=mix(water,vec3(.053,.184,.259),shadow*.43);
    water+=vec3(.579,.709,.639)*highlight;
    float seam=abs(margin-.86+.09*flow+.035*shift);
    float foam=fade(.003,.051,seam)*smoothstep(-.22,.16,shift+.2*grit);
    float rapids=smoothstep(.52,.77,shift*.59+shimmer+.29*margin);
    water=mix(water,vec3(.873,1.,.934),.67*max(foam,rapids));
    // The bridges block skylight on both banks.
    float crossing=p.x<0.?min(abs(p.y),abs(p.y-10.)+.42):abs(p.y-road(36.));
    float contact=fade(1.69,2.46,crossing);
    water*=vec3(1.)-contact*vec3(.47,.38,.27);
    return water;
}

vec3 lowland(vec3 base,vec2 p,float lane,float grit,float haze,float rough,float flow,float detail) {
    float yard=fade(20.,31.,p.x);
    vec2 field=vec2(.865*p.x+.416*p.y,-.416*p.x+.865*p.y);
    vec2 tip=vec2(dab(field*.71),dab(field*.56+72.));
    float strokes=dab(field*vec2(2.74,7.54)+tip*1.87)+.61*dab(field*vec2(6.94,15.2))+.28*grit;
    float turf=haze*.47+.62*dab(field*vec2(.123,.27))+.34*rough+.29*strokes;
    float shoulder=smoothstep(3.,15.,lane+1.7*haze+1.7*turf);
    vec3 meadow=mix(vec3(.208,.414,.282),vec3(.543,.673,.291),smoothstep(-.53,.1,turf));
    meadow=mix(meadow,vec3(.801,.812,.402),smoothstep(.026,.57,turf)*.81);
    meadow=mix(meadow,vec3(.126,.287,.278)+turf*.215,shoulder*.61);
    meadow+=.058*detail+.054*strokes+.017*grit;
    float blades=smoothstep(.28,.53,strokes+.26*tip.y-.14*rough);
    meadow+=vec3(.169,.173,.082)*blades;
    float track=lane+.58*turf+.19*rough+.17*strokes;
    float dust=fade(.67,2.05,track);
    float groove=fade(.015,.139,abs(lane-.87+.15*dab(field*.277)+.046*rough));
    float scuff=smoothstep(-.265,.23,dab(field*.288)+.39*strokes);
    vec3 roadbed=mix(vec3(.658,.484,.359),vec3(.87,.734,.517),clamp(dust*.59+.29+.62*turf,.0,1.));
    roadbed+=.073*strokes+.032*grit+.051*rough+.07*haze;
    roadbed-=vec3(.085,.074,.046)*groove*scuff;
    float gritstone=fade(.143,.255,length(fract(p*vec2(2.42,3.54)+tip*.4)-.5)+grit*.15);
    roadbed+=.186*gritstone*smoothstep(.23,.44,rough+.51*turf);
    vec3 c=mix(meadow,roadbed,dust);
    if(yard>.0)c=square_paving(c,p,lane,grit,haze,rough);
    float mill=p.x+7.4-.74*sin(p.y*.26);
    float bank=p.x<15.?mill:p.x-36.;
    float width=p.x<15.?1.53:1.9;
    float distance=abs(bank)+rough*.151+.045*grit;
    if(distance<width+.88) {
        float lip=fade(.019,.28,abs(distance-width-.075));
        c=mix(c,vec3(.246,.309,.202)+.091*haze+.113*rough,lip*.92);
        float river_mix=fade(width-.05,width+.105,distance);
        if(river_mix>0.)c=mix(c,riverbed(p,bank,width,grit,haze,rough,flow),river_mix);
    }
    // Long broken shadows. Leave an open pool around the player in the
    // middle of the square and along the main line of sight.
    vec2 drift=vec2(.048,-.073)*air*wind_strength;
    float slow=dab(field*vec2(.111,.198)+drift*.29);
    float fleck=dab(field*vec2(.326,.721)+tip*.68+drift)
       +.38*dab(field*vec2(1.46,2.14)+drift*.57)+.26*strokes;
    float edge=smoothstep(2.4,8.5,lane+.53*rough+yard*max(0.,length(p)-5.));
    float shade=smoothstep(.07,.52,slow+.37*fleck+.18*edge);
    float gold=smoothstep(.06,.57,fleck*.74-.21*slow+.19*turf);
    c=mix(c,c*vec3(.535,.669,.821)+vec3(.031,.024,.044),shade*(.51+.44*edge));
    c+=vec3(.137,.104,.041)*gold*(.72+.28*edge);
    if(p.x<96. && abs(p.y)<32.) {
        float shade_close=textureLod(occlusion,(p+vec2(32.,32.))/vec2(128.,64.),0.).r;
        c=mix(c,c*vec3(.32,.435,.693)+vec3(.013,.012,.021),shade_close);
    }
    return mix(c,base,smoothstep(151.,205.,p.x));
}
