shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled, depth_draw_never, depth_test_disabled;

uniform sampler2D scene : hint_screen_texture, filter_linear_mipmap, repeat_disable;
uniform sampler2D depth_map : hint_depth_texture, filter_nearest, repeat_disable;
uniform float focus_distance;
uniform bool basin;
uniform float twilight : hint_range(0,1);

void vertex() {
    POSITION = vec4(VERTEX.xy, 1.0, 1.0);
}

// The compatibility renderer uses the OpenGL clip depth range.
float linear_depth(float d, mat4 inverse_projection) {
    vec4 p=inverse_projection * vec4(0.,0., d*2.-1., 1.);
    return -p.z/p.w;
}
void fragment(){
    vec2 uv=SCREEN_UV;
    float z=linear_depth(textureLod(depth_map,uv,0.).r,INV_PROJECTION_MATRIX);
    float relative=(z-focus_distance)/focus_distance;
    float haze=smoothstep(.08,.75,relative);
    float focal_blur=.74*smoothstep(.095,.46,abs(relative));
    vec3 raw=textureLod(scene,uv,0.).rgb;
    vec3 soft=textureLod(scene,uv,1.6).rgb;
    vec3 broad=textureLod(scene,uv,3.4).rgb;
    // The compatibility backend can expose only the base level of the screen texture.
    // Use a short, depth-scaled disk filter to soften the outer edges of the view.
    float radius=clamp(1.28*focal_blur,0.,3.6);
    vec3 light=raw;
    if(radius>.15){
        vec3 sum=raw;
        for(int i=0;i<12;i++){
            float theta=2.39996*float(i);
            vec2 step_uv=vec2(cos(theta),sin(theta))*sqrt((float(i)+.5)/12.)*radius/VIEWPORT_SIZE;
            sum+=textureLod(scene,uv+step_uv,0.).rgb;
        }
        light=sum/13.;
    }
    // Reconstruct the visible surface. Only trace rays from the sea or garden basin.
    vec4 clip=vec4(uv*2.-1.,textureLod(depth_map,uv,0.).r*2.-1.,1.);
    vec4 camera_pos=INV_PROJECTION_MATRIX*clip;
    vec3 view=camera_pos.xyz/camera_pos.w;
    vec3 pos=(INV_VIEW_MATRIX*vec4(view,1.)).xyz;
    bool pool=basin && abs(pos.x)<1.195 && abs(pos.z)<9.01;
    float plane_height=pool?1.38:0.;
    if((!basin || pool) && abs(pos.y-plane_height)<.004+.00007*z && z<180.){
        vec3 normal=VIEW_MATRIX[1].xyz;
        vec3 reflected=reflect(normalize(view),normal);
        vec2 swash=pos.xz*vec2(2.13,5.36);
        float wave=sin(swash.y+sin(swash.x+TIME*.52)+TIME*1.6)
                  +.47*sin(swash.x*1.17+swash.y*2.11+TIME*2.18);
        reflected.xy+=vec2(wave,.65*sin(swash.x+swash.y-TIME))*(pool?.011:.027);
        float last=.038;
        for(int j=0;j<19;j++){
            float s=float(j+1);
            float distance_ray=.077*s+.035*s*s;
            vec3 probe=view+reflected*distance_ray;
            vec4 proj=PROJECTION_MATRIX*vec4(probe,1.);
            vec2 sample_uv=proj.xy/proj.w*.5+.5;
            if(any(lessThan(sample_uv,vec2(.002)))||any(greaterThan(sample_uv,vec2(.998))))break;
            float gap=-probe.z-linear_depth(textureLod(depth_map,sample_uv,0.).r,INV_PROJECTION_MATRIX);
            if(gap>0.){
                float hi=distance_ray,lo=last;
                for(int k=0;k<4;k++){
                    float mid=(hi+lo)*.5;
                    probe=view+reflected*mid;
                    proj=PROJECTION_MATRIX*vec4(probe,1.);
                    sample_uv=proj.xy/proj.w*.5+.5;
                    gap=-probe.z-linear_depth(textureLod(depth_map,sample_uv,0.).r,INV_PROJECTION_MATRIX);
                    if(gap>0.)hi=mid;else lo=mid;
                }
                vec2 frame=min(sample_uv,1.-sample_uv);
                float edge_fade=smoothstep(.0,.052,min(frame.x,frame.y));
                float weight=(1.-smoothstep(.39,1.59,abs(gap)))*edge_fade*(1.-smoothstep(5.,14.,hi));
                vec2 blur=vec2(1.25+.53*hi,.64+.21*hi)/VIEWPORT_SIZE;
                vec3 echo=textureLod(scene,sample_uv,.65+.13*hi).rgb*.4;
                echo+=textureLod(scene,sample_uv+blur,.7).rgb*.15;
                echo+=textureLod(scene,sample_uv-blur,.7).rgb*.15;
                echo+=textureLod(scene,sample_uv+vec2(blur.x,-blur.y),.7).rgb*.15;
                echo+=textureLod(scene,sample_uv+vec2(-blur.x,blur.y),.7).rgb*.15;
                light=mix(light,echo*vec3(.76,.89,.95),weight*(pool?.47:.34));
                break;
            }
            last=distance_ray;
        }
    }
    // Sample pairs on opposite sides so a sloping road does not shade itself.
    float shade=0.;
    vec2 offset=vec2(.38,.12);
    for(int i=0;i<7;i++) {
        offset=mat2(vec2(.45,.893),vec2(-.893,.45))*offset;
        vec2 step_uv=offset*(.51+.48*float(i))*PROJECTION_MATRIX[1][1]/(2.*z)*vec2(VIEWPORT_SIZE.y/VIEWPORT_SIZE.x,1.);
        float a=z-linear_depth(textureLod(depth_map,uv+step_uv,0.).r,INV_PROJECTION_MATRIX);
        float b=z-linear_depth(textureLod(depth_map,uv-step_uv,0.).r,INV_PROJECTION_MATRIX);
        float w=1.-smoothstep(2.5,6.,max(abs(a),abs(b)));
        shade+=w*smoothstep(.06,.78,a+b);
    }
    light*=1.-shade*.069;
    light+=(raw-soft)*.05*(1.-smoothstep(.05,1.1,focal_blur));
    light+=max(broad-vec3(.56,.46,.34),vec3(0.))*.115;
    vec3 warm=vec3(1.,.44,.16);
    light+=twilight*max(soft.r-.20,0.)*.64*warm;
    float lanterns=0.;
    if(twilight>.0) for(int j=0;j<8;j++){
        float angle=.785398*float(j);
        vec2 probe=uv+vec2(cos(angle),sin(angle))*3.8/VIEWPORT_SIZE;
        vec3 glow=textureLod(scene,probe,1.35).rgb;
        lanterns+=max(0.,glow.r-glow.b-.10);
    }
    light+=warm*twilight*lanterns*.052;
    float evening=4.*twilight*(1.-twilight);
    light+=vec3(.08,.026,.006)*evening*smoothstep(.28,.91,soft.r);
    float luma=dot(light,vec3(.29,.6,.11));
    light=mix(vec3(luma),light,.933);
    light=(light-.38)*1.035+.38;
    light+=vec3(.010,.024,.046)*(1.-smoothstep(.04,.53,luma));
    light+=vec3(.023,.021,.012)*smoothstep(.38,.86,luma)*(1.-twilight);
    light=mix(light,mix(vec3(.55,.63,.69),vec3(.19,.23,.35),twilight),haze*.39);
    vec2 edge=uv-.5;
    light*=1.-.40*dot(edge,edge);
    ALBEDO=clamp(light,0.,1.);
}
