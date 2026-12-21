shader_type spatial;
render_mode diffuse_burley,specular_disabled;
uniform float pleat : hint_range(0, 1);
uniform float gust : hint_range(-1,1);

// A pleated cuticle curls down around the gills. Use local coordinates
// throughout so that white markings and ridges follow the living surface.
void vertex() {
    float radius=length(VERTEX.xz);
    float t=smoothstep(.22,1.,radius);
    float ripple=radius<.001?0.:cos(9.*atan(VERTEX.z,VERTEX.x)+.33);
    float pinch=pleat*t;
    VERTEX.xz*=1.-pinch*(.236+.037*ripple);
    VERTEX.x+=gust*(.066-.073*t);
    VERTEX.z+=.093*pinch;
    VERTEX.y+=pleat*.053*(1.-t)-pinch*(.471+.047*ripple);
}
void fragment() {
    vec3 c=COLOR.rgb;
    if (!OUTPUT_IS_SRGB)c=pow(max((c+.055)/1.055,vec3(0.)),vec3(2.4));
    ALBEDO=c;
    if(pleat>.001){
        vec3 face=normalize(cross(dFdx(VERTEX),dFdy(VERTEX)));
        if(dot(face,NORMAL)<0.)face=-face;
        NORMAL=normalize(mix(NORMAL,face,pleat));
    }
    ROUGHNESS=.94;
}
