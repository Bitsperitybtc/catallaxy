// Brushwork in world metres. The sampler uses the very same seed as the
// stipple in ground.gdshader with hardware bilinear filtering between dabs.
uniform sampler2D wash_grain : repeat_enable, filter_linear;
uniform float wind_strength = 1.0;
uniform sampler2D bell_ink : repeat_disable, filter_linear;
uniform sampler2D rivers : repeat_disable, filter_linear;
uniform vec4 bell_extent;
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
    float gate=max(fade(1.84,3.8,abs(q.x)),fade(1.84,3.8,abs(q.y)));
    stub=max(stub,.81*fade(24.,32.,r+1.6*worn)*(.54+.46*gate));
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
    vec2 uv=(p-bell_extent.xy)/bell_extent.zw;
    vec4 print_map=textureLod(bell_ink,uv,0.);
    float wall=(print_map.a-.5)*12.;
    float yard=fade(-.28,3.41,wall);
    float track_meter=print_map.r*8.-2.;
    if (p.x<153.) {
        float old=lane;
        lane=track_meter+1.23;
        if(abs(p.y)<18.5 && p.x>-23. && p.x<26.)lane=min(lane,old);
        if(p.x>101.)lane=min(lane,old);
    }
    float apple=fade(-56.,-32.,p.x)*fade(28.,71.,abs(p.y));
    float chill=fade(-58.,-31.,p.y)*(1.-apple)*fade(61.,102.,p.x);
    float silk=smoothstep(29.,61.,p.y)*fade(64.,100.,abs(p.x));
    float rim=(print_map.b-.5)*30.;
    float marsh=(print_map.g-.5)*16.;
    float shore=p.y>25. && p.x<148.?rim:15.;
    float cove=min(marsh,shore);
    vec2 field=vec2(.865*p.x+.416*p.y,-.416*p.x+.865*p.y);
    vec2 tip=vec2(dab(field*.71),dab(field*.56+72.));
    float strokes=dab(field*vec2(2.74,7.54)+tip*1.87)+.61*dab(field*vec2(6.94,15.2))+.28*grit;
    float turf=haze*.47+.62*dab(field*vec2(.123,.27))+.34*rough+.29*strokes;
    float shoulder=smoothstep(3.,15.,lane+1.7*haze+1.7*turf);
    vec3 meadow=mix(vec3(.208,.414,.282),vec3(.543,.673,.291),smoothstep(-.53,.1,turf));
    meadow=mix(meadow,vec3(.801,.812,.402),smoothstep(.026,.57,turf)*.81);
    meadow=mix(meadow,vec3(.126,.287,.278)+turf*.215,shoulder*.61);
    meadow=mix(meadow,meadow*vec3(1.26,1.04,.83)+vec3(.069,.014,.028),apple*.84);
    meadow=mix(meadow,meadow*vec3(.58,.943,1.31)+vec3(.035,.024,.051),chill);
    meadow=mix(meadow,meadow*vec3(1.06,1.08,.94)+vec3(.027,.04,.031),silk);
    float silt=fade(.41,2.38,cove+rough*.52+haze);
    vec3 dunes=mix(vec3(.35,.25,.19),vec3(.832,.748,.526),smoothstep(.0,1.87,cove));
    meadow=mix(meadow,dunes+rough*.16+strokes*.16,.79*silt);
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
    if(apple>.001) {
        // Two long wheel tracks, planted beds on oblique contours and
        // flattened ground on the apron below the heavy press.
        float run=abs(lane-1.144+rough*.126+.087*turf);
        float rail=fade(.022,.151,run)*fade(1.45,1.71,lane)*fade(-1.4,1.05,.34*haze+strokes*.38);
        float amber=fade(.01,.178,abs(run-.196));
        roadbed=mix(roadbed,roadbed*vec3(.853,.733,.668)+.02*amber,apple*rail);
        float arcs=sin(p.x*.123+p.y*.05+2.31)+.17*tip.x+.041*strokes;
        float trace=.5+.5*cos(p.y*3.93+arcs*5.87+1.68*p.x+.79*haze);
        float patch=fade(-.377,.327,turf*.41+rough*.373+arcs*.43);
        meadow+=vec3(.053,.038,-.023)*apple*trace*patch;
        float yard_gap=length((p-vec2(-112.1,-9.6))*vec2(.807,1.08));
        yard_gap=min(yard_gap,length((p-vec2(-82.6,-45.9))*vec2(.871,1.2))+.88);
        yard_gap=min(yard_gap,length((p-vec2(-87.,-35.1))*vec2(.83,1.24))+1.53);
        yard_gap=min(yard_gap,length((p-vec2(-44.77,3.53))*vec2(.901,1.22))+2.15);
        float cleared=fade(2.88,6.42,yard_gap+.82*turf+1.29*rough);
        meadow=mix(meadow,roadbed*vec3(.924,.828,.819)+vec3(.101,.109,.072)+.132*turf,cleared);
    }
    if(chill>.001){
        // Limestone bleeds into the earth around the flooded conduit.
        float scree=fade(-.17,.339,turf+.263*strokes+tip.x*.39);
        meadow=mix(meadow,vec3(.371,.526,.463)+.173*haze+.21*turf+.151*rough,chill*scree*.649);
        roadbed=mix(roadbed,roadbed*vec3(.857,.979,1.127)+vec3(.016,.039,.037),chill);
        float joints=dab(p*vec2(.39,.542));
        float blocks=fade(.898,2.38,lane+1.77*turf+.63*rough);
        vec2 stretch=p*vec2(1.37,1.118);
        stretch.x+=.51*floor(stretch.y)+.11*strokes;
        stretch.y+=.112*joints;
        vec3 shale=limestone(stretch,vec2(7.,19.),haze,rough,grit,vec3(.751,.734,.61),vec3(.317,.382,.313));
        float seams=chill*smoothstep(-.337,.319,haze+1.09*joints+.21*strokes)*blocks;
        meadow=mix(meadow,shale,seams*.831);
        roadbed=mix(roadbed,shale,seams*.826);
    }
    if(p.x>39.) {
        // Cold moss in narrow streaks, blown oak leaves in the hollows,
        // wood chips beneath the weathered arch of the fallen tree.
        float fern=smoothstep(39.,63.,p.x)*fade(31.,62.,abs(p.y-8.))*(1.-chill);
        float glade=dab(field*vec2(.078,.314)+.26*tip);
        float rust=dab(field*vec2(.181,.321)+1.62*glade)+.38*haze+.27*strokes;
        float scatter=smoothstep(.03,.46,rust)*smoothstep(1.34,4.2,lane+.57*rough);
        float amber=smoothstep(.128,.467,strokes+.53*rough+.26*tip.y);
        vec3 litter=mix(vec3(.437,.267,.187),vec3(.923,.564,.174),amber)+.14*haze+.132*turf;
        vec3 moss=mix(vec3(.138,.331,.277),vec3(.438,.68,.432),smoothstep(-.237,.38,turf));
        meadow=mix(meadow,moss+.12*strokes+.066*grit,fern*fade(-.38,.05,glade)*.81);
        meadow=mix(meadow,litter,scatter*fern*.79);
        roadbed=mix(roadbed,roadbed*vec3(.956,.922,.936)+.023*tip.x,fern);
        vec2 log_floor=p-vec2(82.731,38.527);
        log_floor=abs(vec2(.995*log_floor.x-.0995*log_floor.y,.0995*log_floor.x+.995*log_floor.y));
        float canopy=fade(3.21,5.18,log_floor.x+rough*.52)*fade(1.87,3.54,log_floor.y+rough*.49);
        roadbed=mix(roadbed,vec3(.444,.336,.252)+.168*turf+.181*amber,canopy*.92);
        float spall=fade(.38,2.1,abs(abs(p.x-129.)-3.05)+tip.y+.71*turf);
        meadow=mix(meadow,moss*.61+.09*strokes,spall*.81);
    }
    vec3 c=mix(meadow,roadbed,dust);
    if(chill>.001 && p.y< -36.){
        // The coiling motif from the kiln returns on the floor of a
        // shattered catchment. A large scoured channel breaks the eastern lip.
        vec2 q=p-vec2(51.,-59.);
        vec2 r=p-vec2(8.,-94.55);
        bool inlet=abs(r.x)<9. && abs(r.y)<12.;
        if(inlet)q=r*vec2(.862,1.113);
        float radius=length(q);
        if(radius<8.012){
            float angle=atan(q.y,q.x+.0003);
            float ring=radius*2.15+.054*rough;
            float count=max(8.,8.*floor(ring*.413+1.31));
            float arc=angle*.15915494*count;
            vec2 tile=vec2(arc+.5*mod(floor(ring),2.)+.057*strokes,ring);
            float stripe=step(.51,mod(floor(ring+.041),3.))*step(.84,mod(floor(arc+.5),2.));
            vec3 tint=mix(vec3(.669,.705,.641),vec3(.326,.558,.544),stripe);
            float scar=sin(angle*5.4+.812*radius)+cos(7.31*angle-radius*.736);
            float m=abs(cos(4.*angle+radius*.31));
            float lobes=fade(.0,.104,abs(m-.34*radius+.39));
            if(radius<2.886){
                float lens=smoothstep(.129,.987,m-.225*radius+.413);
                tint=mix(vec3(.181,.312,.377),vec3(.763,.844,.751),lens);
                tint=mix(tint,vec3(.183,.583,.597),lobes);
            }
            if(abs(radius-3.04)<.181 || abs(radius-5.786)<.217)tint=vec3(.744,.582,.321);
            float breaks=smoothstep(-.938,.27,scar+rough+.53*haze);
            vec3 ceramic=limestone(tile,vec2(79.,62.),haze,rough,grit,tint,vec3(.233,.276,.308));
            float fracture=abs(.36*(q.y+1.56*q.x+1.2)+.32*sin(q.y*3.)+.09*strokes);
            float patch=fade(.412,1.021,radius*.14+.18*turf+.106*grit);
            float seam_water=fade(.08,.733,fracture+.38*haze);
            float stone=smoothstep(.09,.612,patch*(.527+.471*breaks)-seam_water*.413);
            c=mix(c,ceramic,stone*.846);
            c*=1.-.172*seam_water*patch;
        }
    }
    if(yard>.0)c=square_paving(c,p,lane,grit,haze,rough);
    vec4 reaches=textureLod(rivers,vec2(uv.y+.5/928.,.5),0.);
    vec2 banks=p.x-reaches.xz;
    float bank=abs(banks.x)-reaches.y<abs(banks.y)-reaches.w?banks.x:banks.y;
    float width=abs(banks.x)-reaches.y<abs(banks.y)-reaches.w?reaches.y:reaches.w;
    if(abs(p.y)<27.){
        bank=p.x<15.?p.x+7.4-.74*sin(p.y*.26):p.x-36.;
        width=p.x<15.?1.53:1.9;
    }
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
    if(abs(wall)<2.88){
        float slit=fade(2.17,3.84,min(abs(p.x),abs(p.y-.45)));
        float shadow=fade(.31,2.31,abs(wall)+rough*.216);
        c*=vec3(1.)-shadow*(1.-slit*.62)*vec3(.47,.365,.23);
    }
    if(cove<.8) {
        float time=air*(.21+.79*wind_strength);
        float shallows=fade(.16,4.35,-cove+rough+.32*haze);
        float glimmer=dab(p*vec2(.881,2.6)+vec2(.07*time,-.5*time));
        vec3 lagoon=riverbed(p,3.*shallows,3.,grit,haze,rough,flow);
        vec3 deepwater=mix(vec3(.046,.203,.278),vec3(.074,.41,.42),.72+.66*haze);
        float surface=dab(p*vec2(1.3,7.44)+vec2(glimmer+.23*time,.42*time));
        float reflections=smoothstep(.35,.73,glimmer+.81*surface+.65*haze);
        lagoon=mix(deepwater+.17*glimmer+.15*surface,lagoon,.28+.69*shallows);
        lagoon+=vec3(.458,.487,.38)*reflections;
        // A slow-moving column of moonlight, split by the actual wave
        // samples. Each bay picks up a shorter version of the same path.
        if(midnight>.006 && p.y>33.){
            float lunar=time*.108+.31*sin(.077*time);
            float mountain=11.4+sin(lunar)*5.42+glimmer+.082*(p.y-95.);
            float width_here=mix(.92,3.54,smoothstep(82.,109.,p.y));
            float cove_light=abs(fract((p.x-.088*p.y-2.29*sin(lunar)+1.2*glimmer)/12.)-.5)*12.;
            float course=shore<1.6?abs(p.x-mountain):cove_light+.38;
            float stripe=fade(.06,1.061,course/width_here+.36*haze+.27*surface);
            float shine=dab(p*vec2(1.991,13.33)-vec2(.124,.601)*time+glimmer);
            float chord=smoothstep(.15,.43,shine+.44*surface+.19*glimmer);
            lagoon+=vec3(.943,1.138,1.093)*midnight*stripe*(.194+.897*chord);
        }
        float pulse=.14*sin(time*1.77-.54*p.x+.8*p.y)+.11*glimmer+.094*grit;
        float spray=fade(.016,.109,abs(cove+pulse+.24));
        lagoon=mix(lagoon,vec3(.94,1.,.84),spray*(.51+.7*surface));
        c=mix(c,lagoon,fade(-.16,.11,cove+pulse));
    }
    if(plume.z>0.) {
        float water=min(cove,distance-width);
        vec2 ray=p-plume.xy;
        float hem=fade(.06,.5,abs(water)) * fade(12.,60.,dot(ray,ray));
        c+=vec3(.407,.878,.633)*hem*plume.z*(.8+strokes*.24);
    }
    return mix(c,base,smoothstep(151.,205.,p.x));
}
