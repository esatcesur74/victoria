// Vertex colours are authored in sRGB.
vec3 pigment(vec3 c) { return c*(c*(c*.305306011+.682171111)+.012522878); }
float coast_hash(vec2 p) {
    vec3 q = fract(p.xyx * vec3(.1031,.103,.0973));
    q += dot(q,q.yzx + 33.33);
    return fract((q.x+q.y)*q.z);
}
float coastal_noise(vec2 p) {
    vec2 a=floor(p), f=fract(p);
    f=f*f*(3.-2.*f);
    return mix(mix(coast_hash(a),coast_hash(a+vec2(1,0)),f.x),
               mix(coast_hash(a+vec2(0,1)),coast_hash(a+1.),f.x),f.y);
}
float fractal(vec2 p) {
    return .5*coastal_noise(p)+.27*coastal_noise(p*2.13+7.1)+.15*coastal_noise(p*4.37+3.7)+.08*coastal_noise(p*9.1+1.9);
}
// Slow cloud shadows stay aligned across the hills, treetops and gulf.
float daylight(vec2 p, float t) {
    vec2 v=p*.021+vec2(.21-t*.006,1.72+t*.002);
    return smoothstep(.26,.50,.62*coastal_noise(v)+.27*coastal_noise(v*2.43)+.11*coastal_noise(v*5.31));
}
float shoreline(float x) {
    x=clamp(x,-96.,96.);
    return 12.+3.*sin(x*.115)+.004*x*x+.58*sin(.51*x)+.23*cos(1.2*x)
        +smoothstep(18.,39.,abs(x))*(7.+1.8*sin(.45*x)+1.2*cos(.78*x)+.37*sin(2.*x));
}
// Colour of the living turf at a place, shared by the ground and the grass that stands on it.
void turf(vec2 p,float aridity,vec3 meadow_tone,vec3 straw_tone,float grain,out vec3 lush,out vec3 parched,out float dry,out float level){
    vec2 q=mat2(vec2(.81,-.59),vec2(.59,.81))*p;
    float broad=fractal(p*.055+11.),patchy=fractal(p*.31),fine=fractal(q*1.35+3.),country=fractal(p*.021+40.);
    dry=smoothstep(.41,.60,broad*.62+patchy*.45+(aridity-.5)*.75+(fine-.5)*.24-grain*.10);
    lush=meadow_tone*mix(vec3(.74,.94,.74),vec3(1.13,1.05,.72),smoothstep(.28,.70,country+(fine-.5)*.3));
    parched=straw_tone*mix(vec3(.90,.94,.92),vec3(1.12,.99,.80),smoothstep(.30,.68,broad+(country-.5)*.5));
    level=(.70+.60*patchy)*(.84+.32*fine);
}
