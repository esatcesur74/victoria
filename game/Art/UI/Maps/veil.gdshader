shader_type canvas_item;
// What lies behind an open page: softer and darker.
uniform sampler2D screen : hint_screen_texture, filter_linear_mipmap;
void fragment() { COLOR = vec4(textureLod(screen, SCREEN_UV, 2.6).rgb * 0.42, 1.0); }
