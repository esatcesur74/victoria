shader_type canvas_item;
// Painted world: the pointed realm lights up, the sea glints and thin clouds cross the sheet.
uniform sampler2D realms : filter_nearest;
uniform sampler2D field : filter_linear;
uniform float hovered = 0.0;
uniform float home = 1.0;
uniform float zoom = 1.0;
// The size of the whole sheet in its own units.
uniform vec2 paper = vec2(1600.0, 960.0);
uniform vec2 corner;
uniform vec2 window = vec2(1.0);

float hash(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float value(vec2 p) {
	vec2 i = floor(p), f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y);
}
float cloud(vec2 p) {
	float s = 0.0, g = 0.5;
	for (int i = 0; i < 4; i++) { s += g * value(p); p = p * 2.03 + vec2(17.1, 9.2); g *= 0.5; }
	return s;
}
float id_at(vec2 uv) { return floor(texture(realms, uv).r * 255.0 + 0.5); }

void fragment() {
	vec3 c = texture(TEXTURE, UV).rgb;
	vec2 sheet = UV * paper;
	float sea = texture(field, UV).g;
	// Glints drift slowly over the open water.
	vec2 w = sheet * 0.55;
	float a = value(w * vec2(1.0, 2.6) + vec2(TIME * 0.35, TIME * 0.12)), b = value(w * vec2(1.7, 3.4) - vec2(TIME * 0.28, 0.0));
	c += sea * vec3(0.55, 0.62, 0.55) * smoothstep(0.62, 0.95, a * b * 1.9) * 0.10;
	float id = id_at(UV);
	vec2 px = 1.6 / paper / sqrt(zoom);
	if (hovered > 0.5 || id == home) {
		float near = 0.0, own = 0.0;
		for (int i = 0; i < 12; i++) {
			float t = float(i) * 0.5236;
			vec2 d = vec2(cos(t), sin(t)) * px * (i % 2 == 0 ? 1.0 : 2.1);
			float q = id_at(UV + d);
			near += float(q == hovered); own += float(q == home);
		}
		near /= 12.0; own /= 12.0;
		float in_hover = float(id == hovered && hovered > 0.5);
		c = mix(c, c * 1.13 + vec3(0.05, 0.035, 0.01), in_hover);
		c = mix(c, vec3(1.0, 0.86, 0.52), float(hovered > 0.5) * smoothstep(0.0, 0.5, near) * smoothstep(1.0, 0.5, near) * 0.85);
		c = mix(c, vec3(0.95, 0.74, 0.40), float(id == home) * smoothstep(1.0, 0.4, own) * (0.34 + 0.10 * sin(TIME * 1.4)));
	}
	float thick = 1.0 - smoothstep(1.3, 3.2, zoom);
	vec2 drift = sheet * vec2(1.0, 1.7) / 170.0 + vec2(TIME * 0.010, TIME * 0.003);
	float veil = smoothstep(0.53, 0.86, cloud(drift)) * thick, shadow = smoothstep(0.52, 0.80, cloud(drift + vec2(0.05, 0.07))) * thick;
	c *= 1.0 - 0.30 * shadow;
	c = mix(c, vec3(0.93, 0.91, 0.84), (0.34 + 0.40 * sea) * veil);
	// The lamp stands over the middle of the table, wherever the sheet lies.
	vec2 q = (UV - corner) / window - 0.5;
	c *= 1.06 - 0.95 * pow(dot(q, q), 1.25);
	COLOR = vec4(c, 1.0);
}
