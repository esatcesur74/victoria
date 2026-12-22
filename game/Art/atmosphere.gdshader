shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled, depth_draw_never, depth_test_disabled;

uniform sampler2D scene : hint_screen_texture, filter_linear_mipmap, repeat_disable;
uniform sampler2D depth_map : hint_depth_texture, filter_nearest, repeat_disable;
uniform float focus_distance;
uniform float exposure=3.55;
uniform vec3 haze : source_color=vec3(.70,.78,.86);
uniform float twilight : hint_range(0,1);
uniform float snowfall : hint_range(0,1);
uniform float rain : hint_range(0,1);
uniform float overcast : hint_range(0,1);

void vertex(){ POSITION=vec4(VERTEX.xy,1.,1.); }

// The compatibility renderer uses the OpenGL clip depth range.
float linear_depth(float d,mat4 inverse_projection){
    vec4 p=inverse_projection*vec4(0.,0.,d*2.-1.,1.);
    return -p.z/p.w;
}
float speck(vec2 p){vec3 q=fract(p.xyx*vec3(.1031,.103,.0973));q+=dot(q,q.yzx+33.33);return fract((q.x+q.y)*q.z);}
// Flakes and drops in four sheets between the eye and the city.
float flurry(vec2 uv,float t,float shape){
    float sum=0.;
    for(int i=0;i<4;i++){
        float k=float(i),cells=16.+11.*k;
        vec2 p=vec2(uv.x*shape,uv.y);
        p=p*cells+vec2(t*(.5+.12*k)+1.3*sin(t*.35+k*2.),-t*(2.6+.5*k));
        vec2 id=floor(p),f=fract(p)-.5;float a=speck(id+k*37.);
        vec2 off=.32*vec2(sin(a*40.+t*(.7+a)),cos(a*70.));
        sum+=step(.58,a)*smoothstep(.115-.012*k,.02,length(f-off))*(.95-.16*k);
    }
    return min(1.,sum);
}
float shower(vec2 uv,float t,float shape){
    float sum=0.;
    for(int i=0;i<3;i++){
        float k=float(i);vec2 p=vec2(uv.x*shape+uv.y*.12,uv.y)*vec2(80.+38.*k,3.4+1.1*k)+vec2(k*7.3,-t*(8.5+k));
        vec2 id=floor(vec2(p.x,0.));p.y+=speck(id+k*11.)*9.;float a=speck(vec2(id.x,floor(p.y))+k*5.);
        sum+=step(.72,a)*smoothstep(.34,.0,abs(fract(p.x)-.5))*smoothstep(0.,.5,fract(p.y))*smoothstep(1.,.55,fract(p.y))*(.6-.13*k);
    }
    return min(1.,sum);
}
// AgX, Troy Sobotka's display transform, in the compact fit by Benjamin Wrensch.
vec3 agx(vec3 c){
    c=mat3(vec3(.842479062253094,.0423282422610123,.0423756549057051),
           vec3(.0784335999999992,.878468636469772,.0784336),
           vec3(.0792237451477643,.0791661274605434,.879142973793104))*c;
    c=clamp((log2(max(c,1e-6))+12.47393)/16.5,0.,1.);
    vec3 s=c*c,q=s*s;
    c=15.5*q*s-40.14*q*c+31.96*q-6.868*s*c+.4298*s+.1191*c-.00232;
    // Slope, power and saturation of the "punchy" look.
    float luma=dot(c,vec3(.2126,.7152,.0722));
    c=pow(max(c,1e-5),vec3(1.22));
    c=luma+(c-luma)*mix(1.0,.76,twilight);
    c=mat3(vec3(1.19687900512017,-.0528968517574562,-.0529716355144438),
           vec3(-.0980208811401368,1.15190312990417,-.0980434501171241),
           vec3(-.0990297440797205,-.0989611768448433,1.15107367264116))*c;
    return pow(max(c,1e-5),vec3(2.2));
}
#include "coast.gdshaderinc"
void fragment(){
    vec2 uv=SCREEN_UV;
    vec3 raw=textureLod(scene,uv,0.).rgb;
    float z=linear_depth(textureLod(depth_map,uv,0.).r,INV_PROJECTION_MATRIX);
    // Small contact shadows. Opposite pairs keep a plain slope from shading itself.
    float shade=0.;
    vec2 offset=vec2(.38,.12);
    for(int i=0;i<8;i++){
        offset=mat2(vec2(.45,.893),vec2(-.893,.45))*offset;
        vec2 step_uv=offset*(.35+.42*float(i))*PROJECTION_MATRIX[1][1]/(2.*z)*vec2(VIEWPORT_SIZE.y/VIEWPORT_SIZE.x,1.);
        float a=z-linear_depth(textureLod(depth_map,uv+step_uv,0.).r,INV_PROJECTION_MATRIX);
        float b=z-linear_depth(textureLod(depth_map,uv-step_uv,0.).r,INV_PROJECTION_MATRIX);
        float w=1.-smoothstep(1.5,4.,max(abs(a),abs(b)));
        shade+=w*smoothstep(.05,.7,a+b);
    }
    vec3 light=raw*exposure*mix(1.,1.32,twilight)*(1.-shade*.062);
    vec4 seen=INV_PROJECTION_MATRIX*vec4(uv*2.-1.,textureLod(depth_map,uv,0.).r*2.-1.,1.);
    vec3 at=(INV_VIEW_MATRIX*vec4(seen.xyz/seen.w,1.)).xyz;
    vec3 rim=mix(mix(haze*3.6,vec3(2.3,3.3,4.7),.8),vec3(.050,.068,.105),twilight);   // sky just above the horizon
    if(z>900.){
        // Sky: pale at the horizon, deeper above, with thin sheets of cloud.
        vec3 ray=normalize(at-CAMERA_POSITION_WORLD);
        float up=max(ray.y,0.);
        vec3 zenith=mix(vec3(.42,1.15,3.2),vec3(.010,.016,.034),twilight);
        light=mix(rim,zenith,1.-exp(-up*6.5));
        vec2 q=ray.xz/(up+.13)*1.25+vec2(TIME*.004,0.);
        float cover=smoothstep(.46-.22*overcast,.80-.25*overcast,fractal(q*1.4)+.22*fractal(q*5.3)-.10)*smoothstep(.0,.16,up);
        vec3 cloud=mix(vec3(6.2,6.0,5.8)*mix(1.,.45,overcast),vec3(.075,.085,.11),twilight)*(.72+.25*fractal(q*3.1+4.));
        light=mix(light,cloud,cover*.72);
        light=mix(light,mix(vec3(2.1,2.3,2.5),vec3(.05,.06,.08),twilight),overcast*.7);
    }
    else{
        // Haze gathers in the valleys and thins out towards the summits. Near haze is blue, the last
        // kilometres dissolve into the horizon.
        float ahead=max(0.,z-focus_distance*.92);
        float air=1.-exp(-ahead*(.0021+.0030*exp(-max(0.,at.y-1.)*.09))-ahead*ahead*.0000062);
        float last=smoothstep(180.,620.,ahead);
        vec3 veil=mix(mix(haze*vec3(2.1,2.45,3.0),vec3(.045,.06,.09),twilight),rim,last);
        light=mix(light,veil,air*mix(mix(.62,.88,overcast),1.,last));
    }
    // Under cloud the colours sink and the distance closes in.
    if(overcast>0.&&z<=900.){
        float level=dot(light,vec3(.25,.6,.15));
        light=mix(light,vec3(level)*vec3(.95,1.,1.07),overcast*.26);
        light=mix(light,mix(haze*1.5,vec3(.04,.05,.07),twilight),overcast*(1.-exp(-max(0.,z-6.)*.0036)));
    }
    // Lantern bloom at night.
    if(twilight>0.){
        vec3 sum=vec3(0.);
        for(int j=0;j<16;j++){
            float r=sqrt((float(j)+.5)/16.)*13.,th=2.39996*float(j);
            vec3 g=textureLod(scene,uv+vec2(cos(th),sin(th))*r/VIEWPORT_SIZE,0.).rgb;
            sum+=max(vec3(0.),g-vec3(.22,.20,.24))*exp(-r*.12);
        }
        light+=sum*vec3(1.,.52,.2)*twilight*.32;
    }
    // The open sky reaches into every shadow: dark tones rise and cool, sunlit ones stay as they are.
    float deep=dot(light,vec3(.25,.6,.15));
    light*=1.+vec3(.92,.98,1.06)*exp(-deep*7.5)*(1.-.8*twilight);
    vec2 edge=uv-.5;
    light*=1.-.42*dot(edge,edge);
    // By moonlight the eye sees little colour, lamplight keeps its warmth.
    if(twilight>0.){
        float grey=dot(light,vec3(.25,.6,.15));
        float warm=smoothstep(.02,.30,(light.r-light.b)/(grey+.02)-.30)*smoothstep(.05,.18,light.r);
        light=mix(light,mix(vec3(grey),light,.34)*vec3(.52,.84,1.58),twilight*(1.-warm));
    }
    light=agx(light);
    // Cool, slightly green shade against warm sunlight.
    float tone=dot(light,vec3(.3,.6,.1));
    light*=mix(mix(vec3(.86,1.02,1.03),vec3(1.045,1.,.93),smoothstep(.04,.46,tone)),vec3(1.),twilight);
    // By day the open sky fills the shade and sunlit plaster and sails gain a little sparkle.
    float day=1.-twilight;
    light+=vec3(.046,.066,.078)*exp(-tone*7.)*day;
    light*=1.+.15*smoothstep(.12,.55,tone)*(1.-.5*smoothstep(.55,.85,tone))*day;
    light=mix(vec3(dot(light,vec3(.2126,.7152,.0722))),light,1.-.10*day);
    if(snowfall>0.)light=mix(light,vec3(.93,.95,.98)*mix(1.,.38,twilight),flurry(uv,TIME,VIEWPORT_SIZE.x/VIEWPORT_SIZE.y)*snowfall*.80);
    if(rain>0.)light=mix(light,vec3(.78,.83,.88)*mix(1.,.4,twilight),shower(uv,TIME,VIEWPORT_SIZE.x/VIEWPORT_SIZE.y)*rain*.20);
    // One 8-bit step of noise removes banding in the haze and the water.
    light+=(fract(52.9829189*fract(dot(FRAGCOORD.xy,vec2(.06711056,.00583715))))-.5)/512.;
    ALBEDO=clamp(light,0.,1.);
}
