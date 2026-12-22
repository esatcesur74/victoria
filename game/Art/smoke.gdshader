shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled, skip_vertex_transform;
// Hearth smoke: soft puffs that rise, lean with the wind and thin out. Colours are display colours.
uniform float twilight : hint_range(0,1);
varying flat vec3 puff;
#include "coast.gdshaderinc"

void vertex(){
    vec3 root=MODEL_MATRIX[3].xyz;
    float life=fract(INSTANCE_CUSTOM.x+TIME*.045);
    float gust=.5+.5*sin(TIME*.11+root.x*.07);
    vec3 at=root+vec3(0.,life*(2.6+.9*INSTANCE_CUSTOM.z),0.)+vec3(.86,0.,-.30)*(1.3+1.3*gust)*life*life
        +.16*life*vec3(sin(TIME*.7+INSTANCE_CUSTOM.z*31.),0.,cos(TIME*.6+INSTANCE_CUSTOM.z*17.));
    float size=.09+.72*pow(life,.8);
    float turn=INSTANCE_CUSTOM.z*6.28+life*1.4;
    vec2 q=mat2(vec2(cos(turn),sin(turn)),vec2(-sin(turn),cos(turn)))*VERTEX.xy*size;
    VERTEX=(VIEW_MATRIX*vec4(at,1.)).xyz+vec3(q,0.);
    puff=vec3(smoothstep(0.,.08,life)*pow(1.-life,1.25)*INSTANCE_CUSTOM.y,INSTANCE_CUSTOM.z,life);
}
void fragment(){
    vec2 p=UV*2.-1.;
    float body=1.-smoothstep(.05,1.,length(p)+.55*(fractal(UV*2.6+puff.y*40.+puff.z)-.5));
    ALBEDO=mix(mix(vec3(.52,.51,.49),vec3(.74,.75,.76),puff.z),vec3(.030,.034,.050),twilight);
    ALPHA=body*puff.x*mix(.78,.5,twilight);
}
