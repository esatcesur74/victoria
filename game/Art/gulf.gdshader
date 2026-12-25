shader_type spatial;
render_mode specular_schlick_ggx;
#include "coast.gdshaderinc"
uniform float twilight : hint_range(0,1);
uniform float ice : hint_range(0,1);
uniform float ice_edge=-1000.;   // the canals north of this line freeze over
uniform float snow : hint_range(0,1);
uniform float rain : hint_range(0,1);
uniform sampler2D bay : filter_linear, repeat_disable;
uniform sampler2D waves : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D skylight : filter_linear, repeat_disable;
uniform sampler2D lanterns : filter_linear, repeat_disable;
uniform sampler2D works : filter_linear, repeat_disable, hint_default_white;   // distance to walls and piles, 6 units at most
uniform float light_span=144.;
uniform vec3 deep : source_color=vec3(.052,.092,.098);
uniform vec3 shelf : source_color=vec3(.095,.195,.200);
uniform vec3 bed : source_color=vec3(.50,.49,.39);
uniform float clarity=1.;
uniform float surge=1.;   // surf on the banks: 1 at sea, next to nothing on a river
uniform float swell=1.;
uniform vec3 sun_dir=vec3(.5,.6,.4);   // towards the sun
uniform bool regional;
uniform bool canals;
uniform int boat_count;
uniform vec4 moorings[32];
varying vec3 world;

void vertex(){ world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz; }

void fragment(){
    vec2 p=world.xz;
    float t=TIME;
    float shoal=fractal(p*.16);
    float chart=1.-smoothstep(118.,127.,max(abs(p.x),abs(p.y)));
    float inland=regional ? mix(-9.,(texture(bay,p/256.+.5).r-.5)*32.,chart) : shoreline(p.x)-p.y;
    // Open water has open water beside it, a canal has a second bank.
    float sea=1.;
    if(canals){float n=0.;for(int i=0;i<4;i++){vec2 o=vec2(i<2?1.:-1.,i%2==0?1.:-1.)*3.6;n=min(n,(texture(bay,(p+o)/256.+.5).r-.5)*32.);}sea=smoothstep(2.2,4.2,-n);}
    // Canals are dredged between walls and drop straight to their full depth.
    float depth=max(0.,-inland*(canals?mix(3.2,1.,smoothstep(3.,8.,-inland)):1.)+(shoal-.5)*2.2);
    // Four crossing wave trains. Mip-mapping turns distant ripples into roughness.
    vec2 q=mat2(vec2(.91,-.41),vec2(.41,.91))*p,r=mat2(vec2(.54,.84),vec2(-.84,.54))*p;
    float gust=smoothstep(.30,.72,fractal(p*.034+vec2(t*.012,-t*.007)));
    vec4 swellmap=texture(waves,q*.0125+vec2(.0030,-.0021)*t);
    vec4 a=texture(waves,p*.031+vec2(.0045,.0032)*t),b=texture(waves,q*.083+vec2(-.007,.010)*t);
    vec4 c=texture(waves,r*.21+vec2(.015,-.017)*t),d=texture(waves,q*.47+vec2(-.031,.026)*t);
    float calm=swell*mix(.45,1.,smoothstep(.2,5.,depth))*(1.+.25*rain);
    vec2 slope=((swellmap.rg-.5)*.55+(a.rg-.5)*.74+(b.rg-.5)*.62+(c.rg-.5)*(.34+.42*gust)+(d.rg-.5)*(.16+.36*gust))*calm;
    float crest=a.b*.5+b.b*.3+c.b*.2;
    // Masonry throws the sea back: foam gathers along it in torn sheets, and its shade lies on the water.
    vec2 b_at=p/light_span+.5;
    float wall=max(abs(b_at.x-.5),abs(b_at.y-.5))<.495?texture(works,b_at+slope*.0035).r*6.:6.;

    // Beer-Lambert falloff from the sandy bed through turquoise into the deep.
    vec3 absorb=exp(-depth*vec3(1.05,.42,.36)/clarity);
    vec3 floor_col=bed*(.72+.5*fractal(p*1.7+slope*2.));
    vec3 body=mix(deep,shelf,exp(-depth*.33/clarity));
    body*=.82+.36*shoal;
    body=mix(body,vec3(dot(body,vec3(.25,.55,.20)))*vec3(.86,1.02,1.12),.55*snow);   // under a winter sky
    vec3 col=mix(body,floor_col*vec3(.86,1.,.93),absorb*.72);
    col*=.72+.58*smoothstep(.25,.75,.7*crest+.3*swellmap.b);
    col*=1.-.38*exp(-wall*1.3);

    // Surf laps on the stones and leaves a net of foam that thins out over the shelf.
    float beat=sin(t*.8+p.x*.35+shoal*6.);
    vec2 net=p+slope*1.6+vec2(t*.03,-t*.02);
    float mesh_a=abs(coastal_noise(net*1.55)*.65+coastal_noise(net*3.7+9.)*.35-.5);
    float mesh_b=abs(coastal_noise(net*.62+31.)*.6+coastal_noise(net*2.3+4.)*.4-.5);
    float lace=clamp(1.-min(mesh_a,mesh_b*1.4)*11.,0.,1.)*.75+smoothstep(.36,.66,c.a*.6+d.a*.45)*.6;
    float torn=smoothstep(.30,.62,fractal(p*.23+vec2(-t*.015,t*.01)));
    float line=depth-.20-.16*beat-.8*(b.a-.45);
    float surf=exp(-abs(line)*2.2)*lace*1.25;
    float wash=lace*lace*torn*exp(-depth*.48)*smoothstep(.1,.5,depth)*1.15;
    float exposure=regional ? .92 : .80+.20*smoothstep(13.,30.,abs(p.x-5.));
    float foam=(surf*surge+wash*swell*surge)*exposure*(mix(.22,1.,sea));
    float churn=exp(-wall*.62)*smoothstep(.32,.60,fractal(p*.30+vec2(t*.03,-t*.02))+.20*exp(-wall*2.2));
    vec2 broad=p*.55+slope*1.4+vec2(t*.05,-t*.03);
    float web=clamp(1.-abs(coastal_noise(broad)*.62+coastal_noise(broad*2.3+7.)*.38-.5)*8.5,0.,1.);
    foam+=(churn*mix(web,lace,.30)*.95+exp(-abs(wall-.16-.10*beat)*7.)*(.35+.65*lace)*.75)*mix(.35,1.,sea)*smoothstep(0.,.12,surge)*smoothstep(.02,.4,depth);
    // Patches where the wind has whipped the surface.
    float field=smoothstep(.50,.74,fractal(p*.055+vec2(-t*.010,t*.006)));
    foam+=field*web*web*(.4+.6*lace)*smoothstep(3.,9.,depth)*.24*swell;
    foam+=smoothstep(.70,.92,crest+.24*gust)*smoothstep(.48,.78,d.a)*smoothstep(4.,16.,depth)*.62*swell;

    float reflection=0.;
    for(int i=0;i<boat_count;i++){
        vec4 boat=moorings[i];
        vec2 rel=(p-boat.xy)/boat.w;
        if(dot(rel,rel)>4.)continue;
        rel+=slope*.35;
        vec2 axis=vec2(sin(boat.z),cos(boat.z));
        vec2 s=vec2(dot(rel,axis),dot(rel,vec2(axis.y,-axis.x)));
        float shell=length(s*vec2(1.,3.1));
        reflection=max(reflection,1.-smoothstep(.82,1.75,shell));
        foam+=exp(-abs(shell-1.08)*7.)*(.25+.75*lace)*.50;
    }
    vec2 k=p/light_span+.5;
    float open=mix(texture(skylight,k).r,1.,smoothstep(.44,.49,max(abs(k.x-.5),abs(k.y-.5))));
    open*=1.-.55*reflection;
    foam=clamp(foam,0.,1.);

    float sun=daylight(p,t);
    ALBEDO=mix(col,vec3(.80,.84,.84),foam*.85)*mix(.66,1.,sun)*(1.-.45*reflection);
    // Ice: a grey sheet with trodden snow, skate marks and refrozen cracks. Loose floes drift in the open harbour.
    float frozen=0.;
    if(ice>0.){
        float sheet=1.-smoothstep(-1.5,.5,p.y-ice_edge-.04*p.x+(shoal-.5)*3.);
        float grow=smoothstep(1.02-ice*1.1,1.12-ice*1.1,.35+.5*fractal(p*.45+3.)+.5*exp(-depth*.35))*sheet;
        // Broken plates of very different size, angular at the edge.
        vec2 bent=p*.78+vec2(fractal(p*.5),fractal(p*.5+40.))*2.6;
        vec2 raft=floor(bent),within=abs(fract(bent)-.5);
        float size_=.16+.30*coast_hash(raft+3.);
        float floe=step(.52,coast_hash(raft))*(1.-smoothstep(size_-.05,size_,max(max(within.x,within.y),(within.x+within.y)*.72)+.16*(coastal_noise(p*3.3)-.5)))*(1.-sheet)*exp(-max(0.,-inland-3.)*.13);
        frozen=max(grow,floe*ice);
        float powder=smoothstep(.40,.62,fractal(p*.8+17.)*.75+fractal(p*3.1)*.25)*min(1.,snow*1.2);
        float crack=1.-smoothstep(.0,.030,abs(coastal_noise(p*.85+5.)*.65+coastal_noise(p*2.1)*.35-.5));
        float skate=1.-smoothstep(.0,.05,abs(fract(dot(p,vec2(.7,.71))*1.9+2.2*coastal_noise(p*.5))-.5));
        vec3 sheet_col=mix(vec3(.36,.44,.48),vec3(.50,.57,.61),shoal);
        sheet_col=mix(sheet_col,vec3(.72,.78,.82),max(crack*.55,skate*.25));
        sheet_col=mix(sheet_col,vec3(.82,.86,.90),powder*.9);
        ALBEDO=mix(ALBEDO,sheet_col*mix(.66,1.,sun),frozen);
        slope*=1.-frozen*.96;reflection*=1.-frozen;foam=mix(foam,powder,frozen);
    }
    vec3 n=normalize(vec3(slope.x,1.,-slope.y));
    NORMAL=normalize((VIEW_MATRIX*vec4(n,0.)).xyz);
    ROUGHNESS=mix(mix(.13,.21,gust)+.10*frozen,.8,foam);
    SPECULAR=.28;
    AO=open;
    AO_LIGHT_AFFECT=.25;
    // The low sun breaks up on the crests.
    vec3 sight=normalize(CAMERA_POSITION_WORLD-world);
    vec3 facet=normalize(vec3(slope.x*1.5+(d.r-.5)*.7,1.,-slope.y*1.5-(d.g-.5)*.7));
    float glint=pow(max(0.,dot(facet,normalize(sight+sun_dir))),420.)+.05*pow(max(0.,dot(facet,normalize(sight+sun_dir))),40.);
    vec3 sparkle=vec3(1.,.93,.78)*glint*sun*open*(1.-frozen)*(1.-rain)*(1.-twilight)*1.1;
    // Lanterns ashore draw broken streaks towards the eye.
    float lamps=0.;
    if(twilight>0.){
        vec2 away=normalize(world.xz-CAMERA_POSITION_WORLD.xz);
        for(int i=0;i<6;i++){
            vec2 at=p+away*(.3+float(i)*.95)+slope*vec2(2.6,1.2);
            lamps+=texture(lanterns,clamp(at/light_span+.5,0.,1.)).r*(1.-float(i)*.14);
        }
        // Fine ripples break the streak into glints instead of large patches.
        lamps*=.14+.62*smoothstep(.42,.78,.55*d.g+.45*d.r+.22*(crest-.5));
    }
    EMISSION=sparkle+vec3(1.,.50,.18)*lamps*twilight*.32;
}
