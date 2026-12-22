shader_type spatial;
render_mode specular_schlick_ggx;
#include "coast.gdshaderinc"
uniform float twilight : hint_range(0,1);
uniform sampler2D bay : filter_linear, repeat_disable;
uniform sampler2D waves : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D skylight : filter_linear, repeat_disable;
uniform sampler2D lanterns : filter_linear, repeat_disable;
uniform float light_span=144.;
uniform vec3 deep : source_color=vec3(.056,.125,.155);
uniform vec3 shelf : source_color=vec3(.150,.315,.335);
uniform vec3 bed : source_color=vec3(.50,.49,.39);
uniform float clarity=1.;
uniform float swell=1.;
uniform vec3 sun_dir=vec3(.5,.6,.4);   // towards the sun
uniform bool regional;
uniform bool canals;
uniform int boat_count;
uniform vec4 moorings[16];
varying vec3 world;

void vertex(){ world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz; }

void fragment(){
    vec2 p=world.xz;
    float t=TIME;
    float shoal=fractal(p*.16);
    float inland=regional ? (texture(bay,p/256.+.5).r-.5)*32. : shoreline(p.x)-p.y;
    float depth=max(0.,-inland+(shoal-.5)*2.2);
    // Four crossing wave trains. Mip-mapping turns distant ripples into roughness.
    vec2 q=mat2(vec2(.91,-.41),vec2(.41,.91))*p,r=mat2(vec2(.54,.84),vec2(-.84,.54))*p;
    float gust=smoothstep(.30,.72,fractal(p*.034+vec2(t*.012,-t*.007)));
    vec4 a=texture(waves,p*.031+vec2(.0045,.0032)*t),b=texture(waves,q*.083+vec2(-.007,.010)*t);
    vec4 c=texture(waves,r*.21+vec2(.015,-.017)*t),d=texture(waves,q*.47+vec2(-.031,.026)*t);
    float calm=swell*mix(.45,1.,smoothstep(.2,5.,depth));
    vec2 slope=((a.rg-.5)*.62+(b.rg-.5)*.62+(c.rg-.5)*(.34+.42*gust)+(d.rg-.5)*(.16+.36*gust))*calm;
    float crest=a.b*.5+b.b*.3+c.b*.2;

    // Beer-Lambert falloff from the sandy bed through turquoise into the deep.
    vec3 absorb=exp(-depth*vec3(1.05,.42,.36)/clarity);
    vec3 floor_col=bed*(.72+.5*fractal(p*1.7+slope*2.));
    vec3 body=mix(deep,shelf,exp(-depth*.33/clarity));
    body*=.82+.36*shoal;
    vec3 col=mix(body,floor_col*vec3(.86,1.,.93),absorb*.72);
    col*=.86+.30*crest;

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
    float exposure=regional ? .62 : .80+.20*smoothstep(13.,30.,abs(p.x-5.));
    float foam=(surf+wash*swell)*exposure*(canals?.20:1.);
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
        foam+=exp(-abs(shell-1.05)*10.)*lace*.28;
    }
    vec2 k=p/light_span+.5;
    float open=mix(texture(skylight,k).r,1.,smoothstep(.44,.49,max(abs(k.x-.5),abs(k.y-.5))));
    open*=1.-.55*reflection;
    foam=clamp(foam,0.,1.);

    float sun=daylight(p,t);
    ALBEDO=mix(col,vec3(.80,.84,.84),foam*.85)*mix(.66,1.,sun)*(1.-.45*reflection);
    vec3 n=normalize(vec3(slope.x,1.,-slope.y));
    NORMAL=normalize((VIEW_MATRIX*vec4(n,0.)).xyz);
    ROUGHNESS=mix(mix(.13,.21,gust),.8,foam);
    SPECULAR=.5;
    AO=open;
    AO_LIGHT_AFFECT=.25;
    // The low sun breaks up on the crests.
    vec3 sight=normalize(CAMERA_POSITION_WORLD-world);
    vec3 facet=normalize(vec3(slope.x*1.5+(d.r-.5)*.7,1.,-slope.y*1.5-(d.g-.5)*.7));
    float glint=pow(max(0.,dot(facet,normalize(sight+sun_dir))),420.)+.05*pow(max(0.,dot(facet,normalize(sight+sun_dir))),40.);
    vec3 sparkle=vec3(1.,.93,.78)*glint*sun*open*(1.-twilight)*1.1;
    // Lanterns ashore draw broken streaks towards the eye.
    float lamps=0.;
    if(twilight>0.){
        vec2 away=normalize(world.xz-CAMERA_POSITION_WORLD.xz);
        for(int i=0;i<6;i++){
            vec2 at=p+away*(.3+float(i)*.95)+slope*vec2(2.6,1.2);
            lamps+=texture(lanterns,clamp(at/light_span+.5,0.,1.)).r*(1.-float(i)*.14);
        }
        lamps*=smoothstep(.40,.60,crest+slope.y*.5)*.55+.10;
    }
    EMISSION=sparkle+vec3(1.,.50,.18)*lamps*twilight*.42;
}
