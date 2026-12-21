shader_type spatial;
render_mode unshaded,cull_back,depth_draw_never,shadows_disabled;
// The exact sign of "inside" is also Note.Safe in the simulation. The
// wavering threads of light are decoration. Only the double edge counts.
uniform int shape;
uniform vec2 axis;
uniform vec3 cut;
uniform float time_left;
uniform float clock;
uniform float heat;
uniform float beat;
uniform bool low;
varying vec2 tile;
void vertex(){tile=VERTEX.xz;}
float blur(float a,float b,float x){return 1.-smoothstep(a,b,x);}
float thread(float d,float r){return blur(r,r+.054,abs(d));}
float vane(vec2 pt,float l){
    float edge=abs(pt.x)+pt.y;
    return thread(edge,l)*blur(.53,.58,abs(pt.x));
}
void fragment(){
    vec2 p=tile;
    float length_here=length(p);
    if(length_here>cut.z+.026)discard;
    float phase=1.-time_left;
    float dist=length_here;
    float dotaxis=dot(p,axis);
    float crossaxis=p.x*axis.y-p.y*axis.x;
    float flake=cos(23.*atan(p.x+.00001,p.y)+clock*3.76);
    float span=max(.0,dist-cut.x);
    float edge=cut.z-dist;
    float angle=atan(p.x+.000001,p.y);
    float progress=dist-phase*cut.z;
    float inlay=0.;
    float arrow=0.;
    float rush=0.;
    float trace=0.;
    if(shape==1 || shape==2){
        float direction=shape==1?1.:-1.;
        inlay=(dist-cut.x)*direction;
        float step_angle=(shape==1?12.:8.)/6.28318530718;
        float sector=(fract(angle*step_angle+.5)-.5)*dist/step_angle;
        float mid=inlay-(shape==1?1.72:1.04)+.24*sin(clock*5.7);
        vec2 point=vec2(sector,mid);
        arrow=vane(point,.092)+.61*vane(point+vec2(.0,.463),.063);
        // The travelling beat touches the scored edge on the last tick.
        progress=dist-mix(shape==1?.0:cut.z,cut.x,phase);
    }else if(shape==3){
        float wedge=abs(atan(crossaxis+.00002,dotaxis));
        float open=cut.y-wedge;
        float arc=sin(clamp(open,-1.57,1.57))*dist;
        inlay=min(dist-cut.x,arc);
        progress=dist-(cut.z+1.)*time_left;
        float y=dotaxis-cut.x-3.1+.244*sin(clock*5.7);
        arrow=vane(vec2(crossaxis,y),.116)+.72*vane(vec2(crossaxis,y+.539),.084);
        trace=thread(abs(crossaxis)-.117,.027)*step(1.,y)*blur(cut.z-.8,cut.z,dist);
        float lane=fract(dotaxis*.73-clock*1.27);
        trace*=.17+.59*smoothstep(.382,.863,lane);
    }else if(shape==4){
        inlay=abs(crossaxis)-cut.x;
        progress=(dotaxis+cut.z)-phase*cut.z*2.;
        float along=mod(dotaxis+1.71,3.42)-1.71;
        float sideways=inlay-1.23+.18*sin(clock*5.7);
        arrow=vane(vec2(along,sideways),.111)+.63*vane(vec2(along,sideways+.487),.07);
        float slot=fract((dotaxis+.59*crossaxis)*.376-clock*1.073);
        rush=thread(slot-.5,.053)*blur(-.53,0.,inlay);
        trace=vane(vec2(crossaxis,mod(dotaxis-clock*2.,3.12)-1.56),.078);
    }
    float inside=smoothstep(-.014,.014,inlay);
    float score=thread(inlay,.063);
    float second=thread(inlay-.229,.027)*step(.0,cos(angle*67.));
    float notch=thread(edge,.171)*(.68+.32*step(.0,sin(angle*27.)));
    float warning=clamp(heat*.94+.21,0.,1.);
    float gap=1.-inside;
    float flare=pow(max(.0,cos(phase*6.2831853)),10.);
    float hatch=step(.73,fract(.693*p.x+.817*p.y))*(.47+.53*blur(.47,3.8,abs(inlay)));
    float spark=step(.04,inlay)*blur(.5,2.127,inlay);
    vec3 sure=mix(vec3(.118,.97,.761),vec3(.69,1.,.839),.42+.27*flake);
    vec3 tint=mix(vec3(.324,.132,.325),vec3(.729,.113,.211),heat);
    tint+=gap*(rush*.58+.367*hatch)*(low?.48:1.)*vec3(1.,.659,.361);
    vec3 c=mix(tint,sure,inside);
    float a=mix(.43+.185*heat+.13*hatch,.216+.174*spark,inside);
    float wave=blur(.0,.47,abs(progress));
    float circle=thread(progress,.052);
    float bright=clamp(.19*wave+.54*circle,0.,1.);
    float halo=blur(.05,.42,abs(inlay));
    if(low){bright*=.51;flare=0.;}
    float signs=clamp(score+second+.681*notch+.681*trace+.961*arrow,0.,1.);
    vec3 glint=mix(vec3(1.,.484,.297),vec3(1.,.974,.686),inside);
    c=mix(c,glint,signs+bright*.211);
    c+=vec3(.86,1.,.94)*bright+halo*.137;
    c+=clamp(beat*.41+.14*flare,.0,.68)*vec3(.61,.71,.626);
    ALBEDO=OUTPUT_IS_SRGB?c:pow(max(vec3(.0),(c+.055)/1.055),vec3(2.4));
    ALPHA=clamp(a+signs*.92+.316*halo+bright+.27*rush,.0,.991);
}
