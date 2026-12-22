shader_type spatial;
render_mode cull_disabled, diffuse_burley;
// Townspeople. UV2.x names the limb, UV2.y is the height in the figure, vertex alpha 1 takes the wearer's colour.
uniform sampler2D skylight : filter_linear, repeat_disable;
uniform sampler2D lanterns : filter_linear, repeat_disable;
uniform float light_span=144.;
uniform float twilight : hint_range(0,1);
varying flat vec4 wearer;
varying vec3 world;
varying float tall;
#include "coast.gdshaderinc"

void swing(inout vec3 p,inout vec3 n,vec2 joint,float angle){
    float c=cos(angle),s=sin(angle);
    vec2 q=p.xy-joint;
    p.xy=joint+vec2(q.x*c-q.y*s,q.x*s+q.y*c);
    n.xy=vec2(n.x*c-n.y*s,n.x*s+n.y*c);
}
void vertex(){
    int limb=int(UV2.x+.5);
    float gait=step(1.,INSTANCE_CUSTOM.w),own=fract(INSTANCE_CUSTOM.w);
    float step_=TIME*(gait>.5?5.4+1.2*own:.8+.5*own)+own*37.;
    float side=(limb==1||limb==4)?1.:-1.;
    tall=VERTEX.y;
    // Long skirts follow the stride near the hem, talk moves the hands a little.
    if(limb==1||limb==2)swing(VERTEX,NORMAL,vec2(0.,.205),side*sin(step_)*.50*gait);
    else if(limb>=3)swing(VERTEX,NORMAL,vec2(0.,.336),side*sin(step_)*.42*gait+(1.-gait)*(.10+.55*smoothstep(.55,1.,sin(step_+side))));
    else if(gait>.5)VERTEX.x+=.012*sin(step_*2.+VERTEX.z*40.)*smoothstep(.16,.02,VERTEX.y);
    VERTEX.y+=gait*.006*abs(cos(step_));
    if(limb==0||limb>=3){VERTEX.x+=(VERTEX.y-.2)*mix(.02*sin(step_*.7),.10,gait);}
    wearer=INSTANCE_CUSTOM;
    world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz;
}
void fragment(){
    vec3 tint=mix(COLOR.rgb,wearer.rgb*COLOR.rgb,step(.5,COLOR.a));
    tint=pigment(tint);
    // Hanging cloth gathers into folds that fade towards the shoulders.
    float fold=sin(UV.x*6.2831853*7.+wearer.w*20.+3.*sin(tall*18.));
    float hang=step(.5,COLOR.a)*smoothstep(.34,.10,tall);
    tint*=1.+.20*fold*hang;
    tint*=mix(.60,1.,smoothstep(-.01,.16,tall));
    vec2 q=world.xz/light_span+.5;
    float vis=texture(skylight,q).r;vis=clamp(vis*vis*.35+vis*.65,.22,1.);
    float sun=daylight(world.xz,TIME);
    ALBEDO=clamp(tint,0.,.9)*mix(.66,1.,sun);
    vec3 up=normalize((INV_VIEW_MATRIX*vec4(NORMAL,0.)).xyz);
    EMISSION=ALBEDO*vec3(.115,.088,.060)*(.55-.45*up.y)*(.35+.65*vis)*sun*(1.-twilight);
    if(twilight>0.)EMISSION+=ALBEDO*vec3(1.,.50,.17)*texture(lanterns,q).r*twilight*.66;
    AO=vis*mix(.7,1.,smoothstep(0.,.3,tall));
    AO_LIGHT_AFFECT=.12;
    ROUGHNESS=.92;SPECULAR=.2;
}
