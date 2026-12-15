shader_type spatial;
render_mode cull_disabled;
varying vec3 world;
void vertex(){ world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz; }
uniform sampler2D foliage : source_color,filter_linear_mipmap;
#include "coast.gdshaderinc"
void fragment(){
    vec4 leaf=texture(foliage,UV,-.32);
    if(leaf.a < .65 || leaf.b > .29 || leaf.g > .53 || leaf.b > leaf.g*.89) discard;
    float value=.17+.38*smoothstep(.11,.49,leaf.g);
    vec3 olive=UV.y<.5 ? (UV.x<.5 ? vec3(.77,.83,.54) : vec3(.65,.76,.37))
                         : (UV.x<.5 ? vec3(.74,.76,.29) : vec3(.46,.65,.39));
    float cluster=coastal_noise(world.xz*1.43+world.y*.72);
    ALBEDO=olive*value*COLOR.rgb*(.76+.44*daylight(world.xz,TIME))*(.73+.57*cluster);
    vec3 up=(VIEW_MATRIX*vec4(0.,1.,0.,0.)).xyz;
    vec3 canopy=dot(NORMAL,up)<0.?-NORMAL:NORMAL;
    NORMAL=normalize(up*.52+canopy*.48);
    ROUGHNESS=1.;
    SPECULAR=0.;
}
