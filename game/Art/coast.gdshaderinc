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
    return smoothstep(.24,.50,.62*coastal_noise(v)+.27*coastal_noise(v*2.43)+.11*coastal_noise(v*5.31));
}
float shoreline(float x) {
    x=clamp(x,-96.,96.);
    return 12.+3.*sin(x*.115)+.004*x*x+.58*sin(.51*x)+.23*cos(1.2*x)
        +smoothstep(18.,39.,abs(x))*(7.+1.8*sin(.45*x)+1.2*cos(.78*x)+.37*sin(2.*x));
}
// Vertex colours are authored in sRGB.
vec3 pigment(vec3 c) { return c*(c*(c*.305306011+.682171111)+.012522878); }
