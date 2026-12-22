shader_type spatial;
render_mode cull_disabled, skip_vertex_transform;
// Trees are pre-rendered from 24 directions. Each card turns to the camera, or to the sun in the shadow
// pass, and picks the nearest direction. Baked normals and occlusion keep them lit by the scene.
uniform sampler2D foliage : source_color, filter_linear_mipmap, repeat_disable;
uniform sampler2D relief : filter_linear_mipmap, repeat_disable;
uniform sampler2D ground : filter_linear_mipmap, repeat_disable;
uniform sampler2D lanterns : filter_linear, repeat_disable;
uniform float light_span=144.;
uniform float ground_span=256.;
uniform float species=28.;
uniform vec3 meadow : source_color=vec3(.37,.41,.235);
uniform vec3 straw : source_color=vec3(.60,.555,.39);
uniform float dryness=.45;
uniform float twilight : hint_range(0,1);
varying flat vec2 cell;
varying flat vec4 leaf_tint;
varying flat vec2 turn;
varying flat vec3 root;
varying flat vec3 sod;
varying float rise;
#include "coast.gdshaderinc"
const float FIRST_HERB=22.;   // rows from here on are grasses and flowers, coloured by the soil they stand on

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
    if(INSTANCE_CUSTOM.x>FIRST_HERB-.5){
        vec3 lush,parched;float dry,level;
        turf(root.xz,dryness,pigment(meadow),pigment(straw),0.,lush,parched,dry,level);
        sod=(INSTANCE_CUSTOM.x<FIRST_HERB+.5?mix(lush,parched,dry*.45):INSTANCE_CUSTOM.x<FIRST_HERB+1.5?mix(lush,parched*vec3(.66,.70,.78),.2+.45*dry):vec3(.13))*level;
    }
}
void fragment(){
    vec2 uv=(cell+clamp(vec2(UV.x,UV.y),.004,.996))/vec2(24.,species);
    vec4 leaf=texture(foliage,uv,-.6);
    if(leaf.a<.42)discard;
    vec4 b=texture(relief,uv,-.6);
    vec3 n=normalize(b.xyz*2.-1.);
    n=vec3(n.x*turn.x+n.z*turn.y,n.y,-n.x*turn.y+n.z*turn.x);
    n=normalize(n+vec3(0.,.12,0.));
    // Low growth takes the light of the ground it covers.
    bool herb=cell.y>FIRST_HERB-.5;
    if(herb)n=normalize(mix(n,vec3(0.,1.,0.),.72));
    NORMAL=normalize((VIEW_MATRIX*vec4(n,0.)).xyz);
    float dense=texture(ground,root.xz/ground_span+.5).a;
    float open=pow(b.a,1.35);
    float shade=open*mix(1.,mix(.36,1.,smoothstep(.12,.72,rise)),dense);
    vec3 col=leaf.rgb*(.58+leaf_tint.x*.90);
    // Light catches the crown, the skirt of the tree stays deep.
    col*=mix(vec3(.80,.86,.92),vec3(1.10,1.06,.94),smoothstep(.15,.85,rise));
    col*=mix(vec3(.90,1.04,.88),vec3(1.22,1.05,.62),leaf_tint.y);
    if(herb){
        shade=mix(.72,1.,b.a)*mix(.74,1.,rise);
        float grey=dot(leaf.rgb,vec3(.3,.6,.1));
        bool blade=cell.y<FIRST_HERB+1.5;
        bool bloom=!blade&&cell.y<FIRST_HERB+2.5,reed=cell.y>FIRST_HERB+2.5&&cell.y<FIRST_HERB+3.5;
        vec3 own=leaf.rgb*(bloom?.72:reed?.60:.85);
        // Grass takes the colour of the turf, so a tuft reads as texture and not as a separate plant.
        col=mix(own,sod*(.55+grey*3.6),blade?.88:bloom?.25:0.)*(.86+leaf_tint.x*.32);
    }
    float sun=daylight(root.xz,TIME);
    ALBEDO=col*mix(.66,1.,sun)*mix(.42,1.,shade);
    AO=shade;
    AO_LIGHT_AFFECT=.35;
    BACKLIGHT=col*vec3(.34,.40,.12)*sun*open;
    if(twilight>0.)EMISSION=ALBEDO*vec3(1.,.50,.17)*texture(lanterns,clamp(root.xz/light_span+.5,0.,1.)).r*mix(1.,.25,rise)*twilight*.5;
    ROUGHNESS=.92;
    SPECULAR=.18;
}
