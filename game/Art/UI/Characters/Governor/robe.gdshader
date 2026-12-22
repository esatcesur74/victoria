shader_type canvas_item;
// Weaves the clothes of the governor: colour, motif and fur over the light of the rendered cloth.
uniform sampler2D mask : filter_linear_mipmap;    // R robe, B kaftan, without the motifs of the render
uniform sampler2D cloth : filter_linear_mipmap;   // R robe, G kaftan, B light without the motifs
uniform sampler2D trim : filter_linear_mipmap;    // R fur, G skin, B sash
uniform sampler2D robe_weave : filter_linear_mipmap, repeat_enable;
uniform sampler2D kaftan_weave : filter_linear_mipmap, repeat_enable;
uniform bool robe_woven = false;                  // false: the motif of the render stays
uniform bool kaftan_woven = false;
uniform vec4 robe : source_color;
uniform vec4 kaftan : source_color;
uniform vec4 sash : source_color;
uniform vec4 fur : source_color = vec4(0.0);
uniform vec3 thread : source_color = vec3(0.80, 0.60, 0.26);
uniform vec3 skin = vec3(1.0);

float luma(vec3 c) { return dot(c, vec3(0.3, 0.59, 0.11)); }

vec3 dyed(vec3 colour, float light) {
	vec3 c = colour * light;
	return mix(c, vec3(luma(c)) * 1.1, clamp(light - 1.3, 0.0, 0.5) * 0.5);
}

vec3 woven(vec3 colour, sampler2D weave, vec2 at, float light) {
	vec2 w = texture(weave, at).rg;
	vec3 second = mix(colour * 0.42, vec3(0.86, 0.78, 0.60), step(luma(colour), 0.30) * 0.55);
	vec3 base = dyed(mix(colour, second, w.y), light);
	// Metal thread catches the light more sharply than silk.
	vec3 metal = thread * (0.42 * light + 0.62 * light * light);
	return mix(base, metal, w.x * 0.92);
}

void fragment() {
	vec4 c = COLOR;
	vec3 raw = c.rgb, m = texture(mask, UV).rgb, k = texture(cloth, UV).rgb;
	vec3 t = texture(trim, UV).rgb;
	vec2 p = UV * vec2(960.0, 1200.0);
	float fall = clamp((p.y - 330.0) / 650.0, 0.0, 1.0);

	float light = mix(k.b / 0.31, 0.85, 0.2);
	vec3 one;
	if (robe_woven) {
		// The motif hangs from the shoulders along the open edge and sinks into the folds.
		bool right = p.x > 474.0;
		float edge = right ? p.x - (536.0 + 62.0 * fall) : (412.0 - 78.0 * fall) - p.x;
		vec2 at = vec2(edge / 104.0 + 0.5, (p.y + edge * 0.32) / 104.0) + (light - 1.0) * 0.03;
		one = woven(robe.rgb, robe_weave, at, light);
	} else one = mix(raw, dyed(robe.rgb, luma(raw) / 0.33), m.r);
	c.rgb = mix(c.rgb, one, k.r);

	light = k.b / 0.56;
	if (kaftan_woven) {
		float middle = mix(470.0, 456.0, fall), half_width = mix(62.0, 128.0, clamp((p.y - 330.0) / 830.0, 0.0, 1.0));
		float across = (p.x - middle) / half_width;
		vec2 at = vec2(asin(clamp(across, -0.99, 0.99)) * 1.28, (p.y - 16.0 * fall * (1.0 - across * across)) / 70.0) + (light - 1.0) * 0.03;
		if (p.x < 412.0 && p.y > 520.0 && p.y < 604.0) at = vec2(p.x + p.y * 0.35, p.y - p.x * 0.35) / 70.0; // the cuff
		one = woven(kaftan.rgb, kaftan_weave, at, light);
	} else one = mix(raw, dyed(kaftan.rgb, luma(raw) / 0.64), m.b);
	c.rgb = mix(c.rgb, one, k.g);

	c.rgb = mix(c.rgb, dyed(sash.rgb, luma(raw) / 0.33), t.b * sash.a);
	float hair = luma(raw);
	c.rgb = mix(c.rgb, fur.rgb * (hair * 3.6 + 0.10), t.r * fur.a);
	c.rgb = mix(c.rgb, c.rgb * skin, t.g);
	COLOR = c;
}
