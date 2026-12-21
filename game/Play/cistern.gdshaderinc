// The depth chart uses metres on both axes. It covers the whole lake.
// Red is the natural bed. The next three channels are raised by water.
uniform sampler2D depths : repeat_disable, filter_linear;
uniform sampler2D light_tile : repeat_enable, filter_linear_mipmap;
uniform vec4 extent;
uniform float level;
uniform vec2 viewing;
uniform float clock;
uniform vec3 filling;
uniform vec2 response;
varying vec3 site;
varying vec3 facing;
vec3 linear_ink(vec3 c){
    return OUTPUT_IS_SRGB?max(c,vec3(0.)):pow(max(vec3(.0),(c+.055)/1.055),vec3(2.4));
}
float gleam(float a,float b,float x){return 1.-smoothstep(a,b,x);}
float fine(float x,float w){return gleam(w,w+.041,abs(x));}
float lozenge(vec2 d){return abs(d.x)+abs(d.y);}
vec4 relief(vec2 q){
    return (texture(depths,(q-extent.xy)/extent.zw)*255.-127.51)/15.51;
}
float bed(vec4 d){
    vec3 reach=d.yzw-16.*(vec3(1.)-step(vec3(.99995),filling));
    return max(max(d.x,reach.x),max(reach.y,reach.z));
}
float flake(vec2 q){return texelFetch(light_tile,ivec2(floor(q))&ivec2(511),0).r;}
float oxide(vec2 q){
    // Hash at four knots, smooth bilinear field around brush strokes.
    vec2 k=floor(q),p=fract(q);
    p=p*p*(vec2(3.)-2.*p);
    return mix(mix(flake(k),flake(k+vec2(1.,0.)),p.x),
        mix(flake(k+vec2(0.,1.)),flake(k+vec2(1.,1.)),p.x),p.y)-.5;
}
vec4 waves(vec2 q){
    vec2 p=q*vec2(.073,.086);
    vec2 s=vec2(.011*clock,-.009*clock);
    vec4 a=texture(light_tile,p+s);
    vec4 b=texture(light_tile,(mat2(vec2(.73,.68),vec2(-.68,.73))*p-s)*.819+(a.a-.5)*.084);
    float lens=a.g*b.b+b.g*a.b;
    return vec4(a.a,b.a,lens,a.b*b.b);
}
vec3 season(vec2 p){
    float wing=gleam(8.,25.,abs(p.y+6.));
    float lotus=wing*smoothstep(8.,28.,-p.x);
    float lens=wing*smoothstep(9.,31.,p.x);
    float garden=smoothstep(18.,39.,p.y);
    float temple=smoothstep(25.,57.,-p.y);
    vec3 wash=mix(vec3(.27,.64,.71),vec3(.31,.77,.71),garden);
    wash=mix(wash,vec3(.31,.8,.58),lotus);
    wash=mix(wash,vec3(.41,.648,.99),lens);
    return mix(wash,mix(vec3(.497,.49,.822),vec3(.94,.528,.371),filling.z*.86),temple);
}
