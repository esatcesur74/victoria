shader_type spatial;
#include "coast.gdshaderinc"
uniform float twilight : hint_range(0,1);
varying vec3 world;

void vertex() {
    world=(MODEL_MATRIX * vec4(VERTEX,1.)).xyz;
}

void fragment(){
    vec2 p=world.xz;
    float t=TIME;
    float sun=daylight(p,t);
    float swell=coastal_noise(p*vec2(.23,.49)+vec2(-.06,.13)*t);
    vec2 wind=mat2(vec2(.84,-.54),vec2(.54,.84))*p;
    float wave=coastal_noise(wind*vec2(.68,3.1)+vec2(swell,t*.52+swell*1.8));
    float chop=coastal_noise((wind+vec2(.27*wind.y,-.15*wind.x))*vec2(1.97,8.1)-vec2(t*.12,t*.73)+wave);
    float fleck=coastal_noise(wind*vec2(5.,13.)+vec2(t*.35,t*1.12));
    float v=.54*wave+.32*chop+.14*fleck;
    float shoal=coastal_noise(p*.58)+.38*coastal_noise(p*2.7);
    float depth=max(0.,p.y-shoreline(p.x)+(shoal-.69)*1.3);
    float shallows=exp(-depth*.50)*(.68+.57*shoal);
    vec3 deep=mix(vec3(.079,.134,.162),vec3(.104,.179,.212),sun);
    vec3 sea=mix(deep,vec3(.086,.35,.334),clamp(shallows,0.,1.));
    sea*=.62+.24*swell+.51*v;
    // Intermittent breakers reach beyond the rock apron on exposed headlands.
    float exposure=smoothstep(13.,25.,abs(p.x-5.));
    float edge=depth-.38-1.16*exposure-.24*sin(t*1.38+p.x*.81)-.57*(v-.5);
    float lace=smoothstep(.37,.74,chop*.49+fleck*.32+wave*.19);
    float foam=exp(-abs(edge)*2.34)*lace*(.42+.65*exposure);
    float sparkle=smoothstep(.68,.91,.65*v+.35*fleck);
    float path=exp(-abs(p.x+11.+p.y*.36)*.08);
    float lamps=0.;
    for(int i=0;i<5;i++){
        float pier=i==0?-16.:float(i)*8.-12.;
        lamps+=exp(-abs(p.x-pier+.67+(v-.5)*4.)*.86);
    }
    EMISSION=vec3(1.,.54,.23)*lamps*twilight*smoothstep(.42,.74,v)*exp(-depth*.11);
    EMISSION+=(vec3(.018,.031,.048)*(.62+.59*sun)+sparkle*vec3(.92,.84,.65)*(.08+.41*path))*(1.-twilight*.84);
    ALBEDO=sea+foam*vec3(.69,.76,.72);
    NORMAL=normalize(NORMAL+vec3((chop-.5)*.074,(v-.5)*.24,0.));
    ROUGHNESS=.54;
    SPECULAR=.115;
}
