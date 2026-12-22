shader_type canvas_item;
// Dyes the cloth of the governor's layers. The folds and the woven gold keep the light of the render.
uniform sampler2D mask : filter_linear_mipmap;
uniform vec4 red_part : source_color = vec4(0.0);
uniform vec4 green_part : source_color = vec4(0.0);
uniform vec4 blue_part : source_color = vec4(0.0);
uniform vec3 usual = vec3(0.38, 0.33, 0.64); // average light of each part in the render
uniform float grey : hint_range(0.0, 1.0) = 0.0;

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
	c.rgb = dye(c.rgb, red_part, usual.r, m.r);
	if (grey > 0.0) {
		float light = dot(c.rgb, vec3(0.3, 0.59, 0.11));
		c.rgb = mix(c.rgb, vec3(0.93, 0.90, 0.85) * (light * 1.9 + 0.13), m.g * grey);
	} else {
		c.rgb = dye(c.rgb, green_part, usual.g, m.g);
	}
	c.rgb = dye(c.rgb, blue_part, usual.b, m.b);
	COLOR = c;
}
