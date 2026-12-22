shader_type spatial;
render_mode cull_disabled, skip_vertex_transform;
// Trees are pre-rendered from 24 directions. Each card turns to the camera, or to the sun in the shadow
// pass, and picks the nearest direction. Baked normals and occlusion keep them lit by the scene.
uniform sampler2D foliage : source_color, filter_linear_mipmap, repeat_disable;
uniform sampler2D relief : filter_linear_mipmap, repeat_disable;
uniform sampler2D ground : filter_linear_mipmap, repeat_disable;
uniform float ground_span=256.;
uniform float species=15.;
uniform float twilight : hint_range(0,1);
varying flat vec2 cell;
varying flat vec4 leaf_tint;
varying flat vec2 turn;
varying flat vec3 root;
varying float rise;
#include "coast.gdshaderinc"

void vertex(){
    // Instance data: species, yaw, brightness, warmth. Scale x is the card radius, y the crown centre.
    root=MODEL_MATRIX[3].xyz;
    float radius=length(MODEL_MATRIX[0].xyz),middle=length(MODEL_MATRIX[1].xyz);
    vec3 centre=root+vec3(0.,middle,0.);
    bool light_pass=PROJECTION_MATRIX[3][3]>.5;
    vec3 dir=light_pass?normalize(INV_VIEW_MATRIX[2].xyz):normalize(CAMERA_POSITION_WORLD-centre);
    float yaw=INSTANCE_CUSTOM.y*6.2831853;
    float az=atan(dir.x,dir.z)-yaw;
    float view=mod(floor(az/.78539816+.5),8.);
    float lift=asin(clamp(dir.y,-1.,1.));
    float tier=lift<.576?0.:lift<.977?1.:2.;
    vec3 right=normalize(vec3(dir.z,0.,-dir.x));
    vec3 above=cross(dir,right);
    vec3 p=centre+(right*VERTEX.x+above*VERTEX.y)*radius+dir*radius*(light_pass?-.30:.42);
    rise=VERTEX.y*.5+.5;
    VERTEX=(VIEW_MATRIX*vec4(p,1.)).xyz;
    NORMAL=vec3(0.,0.,1.);
    cell=vec2(tier*8.+view,INSTANCE_CUSTOM.x);
    leaf_tint=vec4(INSTANCE_CUSTOM.zw,0.,0.);
    turn=vec2(cos(yaw),sin(yaw));
}
void fragment(){
    vec2 uv=(cell+clamp(vec2(UV.x,UV.y),.004,.996))/vec2(24.,species);
    vec4 leaf=texture(foliage,uv,-.6);
    if(leaf.a<.42)discard;
    vec4 b=texture(relief,uv,-.6);
    vec3 n=normalize(b.xyz*2.-1.);
    n=vec3(n.x*turn.x+n.z*turn.y,n.y,-n.x*turn.y+n.z*turn.x);
    n=normalize(n+vec3(0.,.12,0.));
    NORMAL=normalize((VIEW_MATRIX*vec4(n,0.)).xyz);
    vec2 rim=abs(root.xz);
    float dense=texture(ground,root.xz/ground_span+.5).a*(1.-smoothstep(ground_span*.46,ground_span*.495,max(rim.x,rim.y)));
    float remote=smoothstep(110.,190.,max(rim.x,rim.y));
    float shade=b.a*mix(1.,mix(.42,1.,smoothstep(.12,.72,rise)),dense);
    shade=mix(shade,1.,remote*.55);
    vec3 col=leaf.rgb*(.70+mix(leaf_tint.x,.62,remote*.7)*.95);
    col*=mix(vec3(.88,1.04,.90),vec3(1.20,1.05,.66),mix(leaf_tint.y,.35,remote*.5));
    float sun=daylight(root.xz,TIME);
    ALBEDO=col*mix(.62,1.,sun)*mix(.55,1.,shade);
    AO=shade;
    AO_LIGHT_AFFECT=.35;
    BACKLIGHT=col*vec3(.42,.50,.16)*sun*b.a;
    ROUGHNESS=.92;
    SPECULAR=.18;
}
