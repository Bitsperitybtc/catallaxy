// Painted colours keep their value in the sun and turn cool in the shade.
vec3 daylight(vec3 shade,float lit){return mix(shade,vec3(1.03,1.01,.97),lit);}
