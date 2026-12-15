shader_type canvas_item;
uniform vec2 origin;
uniform vec2 span;
float grain(vec2 p) {
    vec3 n=fract(p.xyx*vec3(.1031,.1030,.0973));
    n+=dot(n,n.yzx+33.33);
    return fract((n.x+n.y)*n.z);
}
void fragment() {
    vec2 pt=origin+(UV-.5)*span;
    vec3 raw=texture(TEXTURE,pt).rgb;
    float ocean=smoothstep(.035,.19,raw.b-raw.r);
    float coast=clamp(length(vec2(dFdx(ocean),dFdy(ocean))),0.,1.);
    vec2 lines=pt*vec2(24.,12.);
    vec2 ink=abs(fract(lines+.5)-.5)/fwidth(lines);
    float grid=1.-smoothstep(.0,1.,min(ink.x,ink.y));
    float fleck=grain(floor(FRAGCOORD.xy))-.5;
    float stain=grain(floor(FRAGCOORD.xy/3.))-.5;
    vec3 land=mix(vec3(.86,.774,.58),raw*vec3(1.,.915,.745),.57);
    land+=.26*(raw.g-.66);
    vec3 water=mix(vec3(.29,.408,.433),vec3(.689,.736,.675),smoothstep(.42,.745,raw.g));
    vec3 paper=mix(land,water,ocean)-vec3(.32,.29,.24)*coast;
    paper+=.068*fleck+.026*stain-.052*grid;
    paper*=1.-.34*dot(UV-.5,UV-.5);
    COLOR.rgb=paper;
}