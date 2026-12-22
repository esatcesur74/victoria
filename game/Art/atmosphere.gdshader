shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled, depth_draw_never, depth_test_disabled;

uniform sampler2D scene : hint_screen_texture, filter_linear_mipmap, repeat_disable;
uniform sampler2D depth_map : hint_depth_texture, filter_nearest, repeat_disable;
uniform float focus_distance;
uniform float exposure=3.55;
uniform vec3 haze : source_color=vec3(.70,.78,.86);
uniform float twilight : hint_range(0,1);

void vertex(){ POSITION=vec4(VERTEX.xy,1.,1.); }

// The compatibility renderer uses the OpenGL clip depth range.
float linear_depth(float d,mat4 inverse_projection){
    vec4 p=inverse_projection*vec4(0.,0.,d*2.-1.,1.);
    return -p.z/p.w;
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
    // Haze gathers in the valleys and thins out towards the summits.
    vec4 seen=INV_PROJECTION_MATRIX*vec4(uv*2.-1.,textureLod(depth_map,uv,0.).r*2.-1.,1.);
    float up=(INV_VIEW_MATRIX*vec4(seen.xyz/seen.w,1.)).y;
    float beyond=max(0.,z-focus_distance*.90);
    float air=1.-exp(-beyond*(.0042+.0085*exp(-max(0.,up-1.)*.16)));
    light=mix(light,mix(haze*.95,vec3(.045,.06,.09),twilight),air*.62);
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
    light*=mix(mix(vec3(.84,1.01,1.05),vec3(1.05,1.,.92),smoothstep(.03,.42,tone)),vec3(1.),twilight);
    // By day the open sky fills the shade and sunlit plaster and sails gain a little sparkle.
    float day=1.-twilight;
    light+=vec3(.066,.078,.084)*exp(-tone*7.)*day;
    light*=1.+.15*smoothstep(.12,.55,tone)*(1.-.5*smoothstep(.55,.85,tone))*day;
    light=mix(vec3(dot(light,vec3(.2126,.7152,.0722))),light,1.-.10*day);
    // One 8-bit step of noise removes banding in the haze and the water.
    light+=(fract(52.9829189*fract(dot(FRAGCOORD.xy,vec2(.06711056,.00583715))))-.5)/512.;
    ALBEDO=clamp(light,0.,1.);
}
