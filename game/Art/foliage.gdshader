shader_type spatial;
render_mode cull_disabled;
varying vec3 world;
void vertex(){ world=(MODEL_MATRIX*vec4(VERTEX,1.)).xyz; }
uniform sampler2D foliage : source_color,filter_linear_mipmap;
#include "coast.gdshaderinc"
void fragment(){
    vec4 leaf=texture(foliage,UV,-.52);
    if(leaf.a < .65 || leaf.b > .34 || leaf.g > .60 || leaf.b > leaf.g*.92) discard;
    float value=clamp((leaf.g-.13)*1.65,.09,.68);
    vec3 olive=UV.x<.5 && UV.y<.5?vec3(.68,.78,.52):vec3(.55,.74,.26);
    ALBEDO=olive*value*COLOR.rgb*(.69+.38*daylight(world.xz,TIME));
    NORMAL=normalize((VIEW_MATRIX*vec4(0.,1.,0.,0.)).xyz*.78+NORMAL*.22);
    ROUGHNESS=1.;
    SPECULAR=0.;
}
