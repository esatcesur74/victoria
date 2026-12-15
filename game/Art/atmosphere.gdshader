shader_type spatial;
render_mode unshaded, cull_disabled, fog_disabled, depth_draw_never, depth_test_disabled;

uniform sampler2D scene : hint_screen_texture, filter_linear_mipmap, repeat_disable;
uniform sampler2D depth_map : hint_depth_texture, filter_nearest, repeat_disable;
uniform float focus_distance;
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
    float focal_blur=1.26*smoothstep(.095,.46,abs(relative));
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
    light*=1.-shade*.074;
    light+=(raw-soft)*.14*(1.-smoothstep(.05,1.1,focal_blur));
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
    light+=warm*twilight*lanterns*.084;
    float luma=dot(light,vec3(.29,.6,.11));
    light=mix(vec3(luma),light,.87);
    light=(light-.38)*1.09+.38;
    light+=vec3(.010,.024,.046)*(1.-smoothstep(.04,.53,luma));
    light+=vec3(.023,.021,.012)*smoothstep(.38,.86,luma)*(1.-twilight);
    light=mix(light,mix(vec3(.55,.63,.69),vec3(.19,.23,.35),twilight),haze*.39);
    vec2 edge=uv-.5;
    light*=1.-.40*dot(edge,edge);
    ALBEDO=clamp(light,0.,1.);
}
