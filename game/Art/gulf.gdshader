shader_type spatial;
render_mode specular_schlick_ggx;
#include "coast.gdshaderinc"
uniform float twilight : hint_range(0,1);
uniform sampler2D bay : filter_linear, repeat_disable;
uniform sampler2D waves : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D skylight : filter_linear, repeat_disable;
uniform float light_span=144.;
uniform vec3 deep : source_color=vec3(.10,.215,.255);
uniform vec3 shelf : source_color=vec3(.27,.45,.43);
uniform vec3 bed : source_color=vec3(.60,.57,.43);
uniform float clarity=1.;
uniform float swell=1.;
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
    float chart=1.-smoothstep(118.,127.,max(abs(p.x),abs(p.y)));
    float inland=regional ? mix(-9.,(texture(bay,p/256.+.5).r-.5)*32.,chart) : shoreline(p.x)-p.y;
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

    // Surf laps on the stones in broken lines.
    float beat=sin(t*.8+p.x*.35+shoal*6.);
    float line=depth-.22-.16*beat-.8*(b.a-.45);
    float lace=smoothstep(.36,.66,c.a*.6+d.a*.45);
    float surf=exp(-abs(line)*3.6)*lace;
    float second=exp(-abs(line-1.25-.3*beat)*2.6)*smoothstep(.50,.78,c.a*.55+d.a*.5)*.55;
    float exposure=regional ? .45 : .5+.5*smoothstep(13.,30.,abs(p.x-5.));
    float foam=(surf+second)*exposure*(canals?.18:1.);
    foam+=smoothstep(.80,.97,crest+.22*gust)*smoothstep(.55,.8,d.a)*smoothstep(8.,20.,depth)*.34*swell;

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
    // Lantern light on the harbour water after dark.
    float lamps=0.;
    if(!regional)for(int i=0;i<5;i++){
        float pier=i==0?-16.:float(i)*8.-12.;
        lamps+=exp(-abs(p.x-pier+.67+slope.x*6.)*.86);
    }
    EMISSION=vec3(1.,.50,.18)*lamps*twilight*smoothstep(.44,.62,crest+slope.y*.4)*exp(-depth*.13)*.5;
}
