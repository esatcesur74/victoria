shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled;

uniform sampler2D earth : filter_linear_mipmap, repeat_disable;
uniform sampler2D heights : filter_linear, repeat_disable;
uniform vec2 origin;
uniform vec2 extent;
uniform float scale;
varying vec2 globe;

// Plate carrée navigation, Web Mercator elevation mosaic (zoom 8).
vec2 tile(vec2 uv) {
    float lat = clamp((0.5-uv.y)*PI,-1.48,1.48);
    return (vec2(uv.x,0.5-log(tan(PI*0.25+lat*0.5))/TAU)*256.0-vec2(143.,94.))/8.;
}
float altitude(vec2 p) {
    return dot(textureLod(heights,p,0.).rgb,vec3(65280.,255.,0.99609375))-32768.;
}
float detail(vec2 p) {
    vec2 edge = min(p,1.-p);
    return smoothstep(0.,.16,min(edge.x,edge.y))*smoothstep(10.,27.,scale);
}
float hash(vec2 p) {
    vec3 q = fract(p.xyx * vec3(.1031,.1030,.0973));
    q += dot(q,q.yzx+33.33);
    return fract((q.x+q.y)*q.z);
}
float noise(vec2 p) {
    vec2 a=floor(p), f=fract(p);
    f=f*f*(3.-2.*f);
    return mix(mix(hash(a),hash(a+vec2(1,0)),f.x),
               mix(hash(a+vec2(0,1)),hash(a+1.),f.x),f.y);
}
float fbm(vec2 p) {
    float n=0., w=.53;
    for(int i=0;i<5;i++){
        n+=noise(p)*w;
        p=mat2(vec2(1.68,1.31),vec2(-1.31,1.68))*p+5.;
        w*=.49;
    }
    return n;
}
void vertex() {
    globe=origin+(UV-.5)*extent;
    vec2 p=tile(globe);
    VERTEX.y=max(0.,altitude(p))*detail(p)*scale*.00000039;
    VERTEX.z*=1.25;
}
void fragment() {
    vec2 p=tile(globe);
    float region=detail(p);
    vec3 base=texture(earth,globe).rgb;
    float water=smoothstep(.055,.18,base.b-base.r);
    vec2 coord=(globe-vec2(.575,.287))*vec2(360.,-180.);
    vec2 local=p*2048.;
    float grain=hash(floor(FRAGCOORD.xy));
    float woods=fbm(local*.12);
    float h=altitude(p);
    vec2 dx=vec2(1./2048.,0.);
    vec2 slope=vec2(altitude(p+dx)-altitude(p-dx),altitude(p+dx.yx)-altitude(p-dx.yx));
    float coast=h+(woods-.48)*19.;
    vec3 normal=normalize(vec3(-slope+65.*(woods-.5),185.));
    float light=dot(normal,normalize(vec3(-.86,.46,.43)));
    float rock=smoothstep(800.,1900.,h+400.*(woods-.45));
    vec3 soil=mix(vec3(.15,.211,.123),vec3(.56,.515,.29),smoothstep(.30,.71,woods));
    soil=mix(soil,vec3(.55,.5,.42),rock);
    soil=mix(vec3(.51,.485,.32),soil,smoothstep(0.,38.,coast));
    soil=soil*(.57+max(light,-.31)*.92)+vec3(.025,.046,.075)*(1.-light);
    soil+=.08*(grain-.5);
    vec3 land=mix((base-.5)*1.05+vec3(.408,.414,.352),soil,region);
    float sea=mix(water,1.-smoothstep(-2.,3.,coast),region);
    float nearshore=mix(smoothstep(.665,.80,base.g),exp(-abs(coast)*.024),region);
    vec2 wave=coord*min(scale,65.)*vec2(1.9,7.1);
    float ripple=noise(wave+vec2(TIME*.42,TIME*.84))*.65+
        noise(wave*1.8-vec2(TIME*.71,TIME*.6))*.35;
    float closeup=smoothstep(7.,38.,scale);
    ripple=mix(.48,ripple,closeup);
    float sky=mix(fbm(coord*.06+TIME*.004),fbm(coord*1.17+TIME*.009),closeup);
    vec3 ocean=mix(vec3(.047,.119,.175),vec3(.23,.335,.39),sky);
    ocean=mix(ocean,vec3(.095,.48,.49),nearshore*.63);
    ocean+=.058*(ripple-.48)+.014*(grain-.5);
    ocean+=vec3(.98,.91,.72)*smoothstep(.69,.96,ripple)*(.045+.44*pow(sky,3.));
    float foam=region*exp(-abs(coast)*.27)*(.34+.66*ripple);
    vec3 col=mix(land,ocean,sea)+vec3(.53,.61,.58)*foam;
    vec2 wind=coord*.38*vec2(1.3,3.1)+vec2(-TIME*.012,0.);
    vec2 high=coord*vec2(.041,.085)+vec2(-TIME*.004,0.);
    float shadow=mix(fbm(high+vec2(.14,.19)),fbm(wind+vec2(.14,.19)),closeup);
    float cloud=mix(fbm(high),fbm(wind),closeup);
    col*=1.-.31*smoothstep(.46,.77,shadow);
    col=mix(col,vec3(.92,.936,.927),smoothstep(.53,.85,cloud)*mix(.28,.70,closeup));
    col=mix(col,vec3(.48,.59,.69),.13*pow(1.-SCREEN_UV.y,3.));
    col*=1.-.31*dot(SCREEN_UV-.5,SCREEN_UV-.5);
    ALBEDO=col;
}
