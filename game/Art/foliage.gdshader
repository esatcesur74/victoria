shader_type spatial;
render_mode cull_disabled;
varying vec3 world;
void vertex(){
    float gust=sin(TIME*1.35+VERTEX.z*.63+VERTEX.x*.35);
    VERTEX.x+=.052*gust+.015*sin(TIME*2.4+VERTEX.y*2.);
    world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz; }
uniform sampler2D foliage : source_color,filter_linear_mipmap;
#include "coast.gdshaderinc"
void fragment(){
    vec4 leaf=texture(foliage,UV,.03);
    float mask=min(min(leaf.a-.54,.31-leaf.b),min(.56-leaf.g,leaf.g*.91-leaf.b));
    if(mask<0.)discard;
    float value=.206+.52*smoothstep(.11,.49,leaf.g);
    vec3 olive=UV.y<.5 ? (UV.x<.5 ? vec3(.77,.83,.54) : vec3(.65,.76,.37))
                         : (UV.x<.5 ? vec3(.74,.76,.29) : vec3(.46,.65,.39));
    float cluster=coastal_noise(world.xz*1.43+world.y*.72);
    ALBEDO=olive*value*COLOR.rgb*(.76+.44*daylight(world.xz,TIME))*(.76+.59*cluster)*mix(vec3(.65,.85,.71),vec3(1.07,1.01,.87),coastal_noise(world.xz*.33));
    vec3 up=(VIEW_MATRIX*vec4(0.,1.,0.,0.)).xyz;
    vec3 canopy=dot(NORMAL,up)<0.?-NORMAL:NORMAL;
    NORMAL=normalize(up*.52+canopy*.48);
    ROUGHNESS=1.;
    SPECULAR=0.;
}
