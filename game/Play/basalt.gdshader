shader_type spatial;
render_mode unshaded, cull_back;
uniform sampler2D grain : repeat_enable, filter_nearest;
uniform float time;
uniform float cool;
varying vec2 world;

float n(ivec2 cell) {
    return texelFetch(grain,cell & ivec2(255),0).r - 0.5;
}
float paint(vec2 p) {
    ivec2 i=ivec2(floor(p));
    vec2 f=fract(p);
    return mix(mix(n(i),n(i+ivec2(1,0)),f.x),
               mix(n(i+ivec2(0,1)),n(i+ivec2(1,1)),f.x),f.y);
}
float band(float x,float a,float b){return 1.-smoothstep(a,b,abs(x));}
void vertex(){world=(MODEL_MATRIX*vec4(VERTEX,1.)).xz;}
void fragment(){
    vec2 p=floor(world*32.)/32.,q=p-vec2(8.,190.);
    float x=p.x,y=q.y;
    float grainy=n(ivec2(floor(p*32.)));
    float splash=paint(p*.427)+paint(p*1.3)*.51;
    float chip=paint(p*5.31)*.72+grainy*.68;
    float lava=paint(p*.83+time*.14)+paint(p*2.7-time*.12)*.36;
    float radius=length(q);
    float edges=min(max(abs(y)-8.45,max(x+1.,-38.-x)),radius-14.91);
    float angle=atan(q.y,q.x);
    float fire=clamp(.47+lava*.67+chip*.19,0.,1.);
    vec3 coal=mix(vec3(.073,.074,.144),vec3(.417,.132,.153),fire);
    vec3 magma=mix(vec3(.73,.106,.051),vec3(1.,.79,.221),fire);
    vec3 c=coal;
    float stream=band(edges-2.+splash*.77,.52,1.97);
    if(edges>0.){
        c=mix(c,magma,stream*(.58+.42*step(-.07,lava)));
        c*=mix(1.,.39,smoothstep(3.,7.,edges));
        c+=chip*.06;
    }else{
        vec2 tiles=p/vec2(1.47,1.02);
        tiles.x+=floor(tiles.y)*.5;
        if(radius<13.7) {
            tiles=vec2((angle+3.141593)*.15915494*max(8.,floor(radius/2.)*9.+8.),radius);
            tiles.x+=floor(tiles.y)*.33;
        }
        vec2 f=abs(fract(tiles)-.5);
        float tile=band(max(f.x,f.y)+chip*.041,.44,.487);
        float rock=.45+.21*splash+.139*chip+.29*n(ivec2(floor(tiles)))+.121*grainy;
        c=mix(vec3(.213,.179,.231),vec3(.493,.497,.536),rock);
        c=mix(c*vec3(.52,.46,.54),c,tile);
        c+=vec3(.15,.16,.17)*band(f.y-.436,.01,.04)*step(.5,fract(tiles.y))*tile;
        float wires=max(band(radius-13.53,.036,.106),band(radius-10.63,.042,.101));
        wires=max(wires,band(radius-3.63,.039,.096));
        if(radius<11. && radius>10.23)wires=max(wires,band(sin(angle*24.),.3,.49));
        vec3 bronze=mix(vec3(.619,.329,.152),vec3(1.,.775,.339),rock);
        c=mix(c,bronze,wires*.77);
        if(x< -5.){
            float d=x+17.;
            float waterline=y-2.34*sin(d*.46)-.94*sin(d*.81)-.62*sin(d*.21);
            float width=1.13+.217*cos(x*.47);
            float wet=abs(waterline);
            float chord=paint(vec2(x*2.,waterline*3.+time*1.05))+grainy*.24;
            vec3 channel=mix(vec3(.074,.247,.302),vec3(.309,.788,.73),.52+chord*.81);
            if(chord>.316)channel+=.231;
            c=mix(c,c*.46,band(wet,width+.09,width+.37));
            c=mix(c,channel,band(wet,width-.1,width));
            c=mix(c,vec3(.63,.874,.784),band(wet-width+.015+splash*.041,.017,.087)*.71);
            c+=vec3(.0,.116,.136)*band(wet,width,width+1.6);
            c*=.81+.14*smoothstep(-6.,1.,y+.19*splash);
            c*=1.-.096*band(abs(y)-6.66,.25,1.3);
            float grate=length(vec2(mod((x+31.)/2.81+.5,1.)-.5,(abs(y)-6.3)*.33));
            c+=vec3(.31,.079,.0)*band(grate,.12,.58);
            c+=vec3(.21,.132,.064)*band(y*.71+x*.46+12.,.12,3.8)*(.74+paint(q*2.7));
            if(x< -29.)c*=.803;
        }
        float shine=band(edges,.18,2.64);
        c+=vec3(.63,.217,.049)*shine*(.68+lava*.39);
        float rift=abs(sin(angle*12.));
        if(radius<13.5 && radius>2.65)c=mix(c,bronze,band(rift,.012,.028)*.35);
        if(radius<12.)c+=mix(vec3(.126,.038,0.),vec3(.021,.12,.128),cool)*(.603+.269*rock);
    }
    if (!OUTPUT_IS_SRGB)c=pow(max((c+.055)/1.055,vec3(.0)),vec3(2.4));
    ALBEDO=c;
}
