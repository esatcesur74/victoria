shader_type canvas_item;
uniform sampler2D scene : hint_screen_texture, filter_linear, repeat_disable;
uniform float amount;
void fragment() {
    vec2 v = SCREEN_UV - .5;
    vec3 c = vec3(0.);
    for (int i=0; i<12; i++) {
        c += texture(scene, SCREEN_UV+v*(float(i)-5.5)*.026*amount).rgb;
    }
    COLOR = vec4(mix(c/12.,vec3(.55,.71,.75),.55*amount),1.);
}