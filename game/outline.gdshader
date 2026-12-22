shader_type spatial;
render_mode unshaded, cull_front, shadows_disabled;
// A hull behind the figure. The width is given in pixels and does not
// change with distance or window size.
uniform vec3 ink : source_color=vec3(.075,.035,.16);
uniform float width=1.35;
uniform int crest=0;
uniform float impact;

void vertex() {
    vec4 p=MODELVIEW_MATRIX*vec4(VERTEX,1.);
    vec3 n=normalize(mat3(MODELVIEW_MATRIX)*NORMAL);
    if(crest==1)p.z+=3.8;
    p.z-=.012;
    // In a fight she is a tenth as tall as in a portrait. A thinner line
    // keeps the face and the trims readable there.
    float fine=clamp(width*PROJECTION_MATRIX[1][1]*3.,.42,width);
    vec4 clip=PROJECTION_MATRIX*p;
    clip.xy+=normalize(n.xy+vec2(.0001))*min(1.,length(n.xy)*2.)*fine*2./VIEWPORT_SIZE*clip.w;
    POSITION=clip;
}
void fragment(){ALBEDO=mix(ink,vec3(.8,.62,1.),impact);}
