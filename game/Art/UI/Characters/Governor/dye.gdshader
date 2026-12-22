shader_type canvas_item;
// Dyes the headwear and tints beard and skin of the governor's layers. The folds keep the light of the render.
uniform sampler2D mask : filter_linear_mipmap;
uniform vec4 cap : source_color = vec4(0.0);      // alpha 0: as it was made
uniform vec4 wrap : source_color = vec4(0.0);
uniform vec4 beard : source_color = vec4(0.0);
uniform vec2 usual = vec2(0.38, 0.55);            // average light of cap and wrap in the render
uniform float grey : hint_range(0.0, 1.0) = 0.0;
uniform vec3 skin = vec3(1.0);
uniform bool face = false;

vec3 dye(vec3 c, vec4 cloth, float normal, float amount) {
	float light = dot(c, vec3(0.3, 0.59, 0.11)) / normal;
	vec3 dyed = cloth.rgb * light;
	// Bright folds lose some colour, as they do on real cloth.
	dyed = mix(dyed, vec3(dot(dyed, vec3(0.3, 0.59, 0.11))) * 1.1, clamp(light - 1.3, 0.0, 0.5) * 0.5);
	return mix(c, dyed, amount * cloth.a);
}

void fragment() {
	vec4 c = COLOR;
	vec3 m = texture(mask, UV).rgb;
	if (face) {
		float light = dot(c.rgb, vec3(0.3, 0.59, 0.11));
		c.rgb = mix(c.rgb, beard.rgb * (light * 4.2 + 0.06), m.g * beard.a);
		c.rgb = mix(c.rgb, vec3(0.93, 0.90, 0.85) * (light * 1.9 + 0.13), m.g * grey);
		c.rgb = mix(c.rgb, c.rgb * skin, m.b);
	} else {
		c.rgb = dye(c.rgb, cap, usual.x, m.r);
		c.rgb = dye(c.rgb, wrap, usual.y, m.g);
	}
	COLOR = c;
}
