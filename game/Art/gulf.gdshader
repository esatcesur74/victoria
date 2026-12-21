shader_type spatial;
#include "coast.gdshaderinc"
uniform float twilight : hint_range(0,1);
uniform sampler2D bay : filter_linear, repeat_disable;
uniform bool regional;
uniform sampler2D lamp_map : filter_linear_mipmap, repeat_disable;
uniform bool canals;
uniform int boat_count;
uniform vec4 moorings[12];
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
    float distance_inland=regional ? (texture(bay,p/256.+.5).r-.5)*32. : shoreline(p.x)-p.y;
    float depth=max(0.,-distance_inland+(shoal-.69)*1.3);
    float shallows=exp(-depth*.50)*(.68+.57*shoal);
    vec3 deep=mix(vec3(.079,.134,.162),vec3(.104,.179,.212),sun);
    vec3 sea=mix(deep,vec3(.086,.35,.334),clamp(shallows,0.,1.));
    sea*=.62+.24*swell+.51*v;
    // Intermittent breakers reach beyond the rock apron on exposed headlands.
    float exposure=regional ? 0. : smoothstep(13.,25.,abs(p.x-5.));
    float edge=depth-.38-1.16*exposure-.24*sin(t*1.38+p.x*.81)-.57*(v-.5);
    float lace=smoothstep(.37,.74,chop*.49+fleck*.32+wave*.19);
    float foam=exp(-abs(edge)*2.34)*lace*(.42+.65*exposure);
    if(regional)foam*=canals?.06:.29;
    float sparkle=smoothstep(.68,.91,.65*v+.35*fleck);
    float path=exp(-abs(p.x+11.+p.y*.36)*.08);
    vec2 ghost=p+vec2((chop-.5)*1.36,-.58+wave*.61);
    float lamps=texture(lamp_map,ghost/128.+.5).r;
    EMISSION=vec3(1.,.54,.23)*lamps*twilight*smoothstep(.42,.74,v)*exp(-depth*.11);
    EMISSION+=(vec3(.018,.031,.048)*(.62+.59*sun)+sparkle*vec3(.92,.84,.65)*(.08+.41*path))*(1.-twilight*.84);
    ALBEDO=sea+foam*vec3(.69,.76,.72);
    NORMAL=normalize(NORMAL+vec3((chop-.5)*.074,(v-.5)*.24,0.));
    ROUGHNESS=.54;
    SPECULAR=.115;

    // At city scale the sea mostly reflects overcast sky. Keep wind streaks
    // independent of the specular highlights used by the night material.
    if (twilight < 1.) {
        float day=1.-twilight;
        vec2 current=mat2(vec2(.81,-.586),vec2(.586,.81))*p;
        float drift=coastal_noise(current*.18+vec2(.038,-.071)*t);
        vec2 crest=current*vec2(1.29,4.75)+vec2(-t*.17,t*.56+drift*3.6);
        float ridges=coastal_noise(crest);
        float short_waves=coastal_noise(crest*vec2(1.91,1.68)-vec2(.38,1.43)*t+wave*.78);
        float ripple=.67*ridges+.33*short_waves;
        vec2 air=p*vec2(.032,.068)+vec2(.008,-.006)*t;
        float clouds=.53*coastal_noise(air)+.29*coastal_noise(air*2.4)+
                     .13*coastal_noise(air*5.8)+.05*coastal_noise(air*11.3);
        float warm=smoothstep(-20.,32.,p.x+18.*(clouds-.5));
        vec3 water=mix(vec3(.048,.157,.216),vec3(.105,.244,.267),warm);
        water+=vec3(.058,.055,.045)*(ripple-.5);
        water+=vec3(.021,.019,.014)*(drift-.5);
        water+=vec3(.059,.060,.057)*smoothstep(.46,.80,clouds);
        float shelf=exp(-depth*(canals?1.56:.72))*(.57+.55*shoal);
        if(canals)water=mix(water,vec3(.078,.184,.173),.39);
        water=mix(water,vec3(.09,.375,.335),shelf);
        water+=vec3(.64,.62,.53)*foam;
        // A soft broken reflection from the cloud bank travelling over the bay.
        float haze=coastal_noise(air*8.+drift*.75)*.25+clouds*.75;
        water+=vec3(.067,.069,.079)*smoothstep(.63,.83,haze);
        water+=vec3(.18,.19,.15)*sparkle*exp(-depth*.48);
        float reflection=0.;
        float rim=0.;
        for(int i=0;i<boat_count;i++){
            vec4 boat=moorings[i];
            vec2 rel=(p-boat.xy)/boat.w;
            if(dot(rel,rel)>3.25)continue;
            vec2 axis=vec2(sin(boat.z),cos(boat.z));
            vec2 q=vec2(dot(rel,axis),dot(rel,vec2(axis.y,-axis.x)));
            float shell=length(q*vec2(1.,3.1))+(ripple-.5)*.22;
            reflection+=1.-smoothstep(.68,1.58,shell);
            rim+=exp(-abs(shell-1.04)*14.)*lace;
        }
        // Wind-broken bands of sky and bank colour, attenuated in sheltered canals.
        float glint=smoothstep(.73,.93,ripple+.08*(chop-.5))*smoothstep(.26,.72,clouds);
        float bank_shadow=exp(-depth*.85)*(.78+.22*wave);
        water+=vec3(.067,.082,.098)*(wave-.46);
        water+=vec3(.57,.55,.42)*glint*(.24+.76*sun)*(canals?.48:1.);
        water=mix(water,vec3(.025,.077,.081),bank_shadow*.56);
        water+=vec3(.65,.81,.74)*exp(-abs(depth-.23-.14*wave)*6.)*smoothstep(.46,.75,chop)*.44;
        water*=1.-.48*min(1.,reflection);
        water+=rim*vec3(.19,.22,.21);
        ALBEDO=mix(water*.30,ALBEDO,twilight);
        water*=.79;
        float sunset=4.*twilight*(1.-twilight);
        water+=vec3(.259,.094,.022)*sunset*(.38+wave)*(.37+sun);
        SPECULAR=mix(.31,SPECULAR,twilight);
        EMISSION=mix(EMISSION,water,day);
    }
}
