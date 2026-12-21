shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
#include "res://Play/cistern.gdshaderinc"
varying vec2 arc;
varying float offset;
void vertex(){
    vec3 loc=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
    vec2 p=loc.xz;
    float t=clock;
    float swell=.131*sin(p.x*1.04+p.y*.47+t*1.73)+.104*sin(p.y*.82-t*1.84)+.046*sin((p.x+p.y)*2.1+t*.47);
    VERTEX.y+=swell;
    arc=VERTEX.xz;
    offset=MODEL_MATRIX[3].x*.349+MODEL_MATRIX[3].z*.22;
    site=loc-vec3(0.,0.,level)+vec3(0.,swell,0.);
    facing=NORMAL;
}
void fragment(){
    vec2 p=site.xz;
    vec4 v=waves(p*.66);
    float phi=atan(arc.y+.00001,arc.x)+offset;
    float wave=.044*sin(phi*6.+.5*sin(2.1*clock))+.083*sin(3.*phi+offset)+.129*(v.x-.5)+.058*(v.y-.5);
    float lip=.795-length(arc)+wave;
    if(lip<0.)discard;
    vec2 center=p-viewing-vec2(0.,1.124*site.y);
    float dist=length(center*vec2(.846,1.027));
    float lens=smoothstep(5.77,14.41,dist);
    float actor=1.-gleam(0.,3.83,dist);
    float thread=gleam(.003,.019,lip);
    float curve=gleam(.014,.22,lip);
    float turn=gleam(.004,.023,abs(lip-.083));
    float joint=gleam(.002,.016,abs(lip-.163));
    vec3 wash=season(p);
    vec3 lower=mix(vec3(.026,.248,.353),wash,.73+.63*(v.x-.5));
    float ripple=.71*v.z+.65*pow(v.w,2.);
    vec3 c=lower*(.6+.77*v.y)+wash*(.64*ripple+.32*curve);
    c+=vec3(.63,.78,.64)*(.61*thread+.249*turn+.056*joint+.79*pow(v.w,3.7));
    float blotch=oxide(p*vec2(2.0,12.)-vec2(clock*.36,.0));
    c+=vec3(.884,1.,.782)*smoothstep(.19,.62,blotch)*smoothstep(.19,.62,ripple+curve);
    float alpha=.59+.53*curve+.24*ripple;
    float wall=gleam(.02,.2,lip);
    float strong=gleam(14.,21.,length(vec2(abs(viewing.x)-33.,viewing.y+6.)))+gleam(14.,21.,length(viewing+vec2(0.,65.)));
    float fade=mix(1.,.32,clamp(strong,0.,1.));
    float path=smoothstep(-2.,.84,bed(relief(p)));
    float k=actor*(.072+.79*lens)*fade*(1.-path*.51);
    k*=.88+.24*v.y;
    ALBEDO=linear_ink(c);
    ALPHA=clamp(alpha*k*(.59+.14*wall),0.,.92);
}
