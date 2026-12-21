shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
#include "coast.gdshaderinc"
varying vec3 center;
void vertex(){
    // Keep the soft volume facing the camera while retaining particle scale.
    center=MODEL_MATRIX[3].xyz;
    float size=length(MODEL_MATRIX[0].xyz);
    MODELVIEW_MATRIX=VIEW_MATRIX*mat4(vec4(INV_VIEW_MATRIX[0].xyz*size,0.),
        vec4(INV_VIEW_MATRIX[1].xyz*size,0.),vec4(INV_VIEW_MATRIX[2].xyz*size,0.),MODEL_MATRIX[3]);
}
void fragment(){
    vec2 p=UV*2.-1.;
    vec2 flow=p+center.xz*.41+vec2(-TIME*.23,TIME*.34);
    float cloud=coastal_noise(flow*2.3)*.62+coastal_noise(flow*4.7)*.26+coastal_noise(flow*8.)*.12;
    float alpha=(1.-smoothstep(.12,1.,length(p)+(cloud-.5)*.4))*(.29+.71*cloud);
    ALBEDO=COLOR.rgb*mix(.74,1.13,cloud);
    ALPHA=alpha*COLOR.a;
}