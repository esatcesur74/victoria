shader_type canvas_item;
// The map of a new game. The sheet itself is bare land and water. Countries are coloured here from their numbers,
// so a new city only has to be put on the list.
// data: R number of the country, G distance to the frontier, B distance to the coast (above one half on the water).
uniform sampler2D ids : filter_nearest;
uniform sampler2D data : filter_linear;
// One colour for each number; alpha says how far the country can be chosen.
uniform sampler2D palette : filter_nearest;
// A soft stain where the opened country lies.
uniform sampler2D stain : filter_linear;
uniform float hovered = 0.0;
uniform float opened = 0.0;
uniform float open = 0.0;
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

void fragment() {
	vec3 c = texture(TEXTURE, UV).rgb;
	vec2 sheet = UV * paper;
	vec3 far = texture(data, UV).rgb;
	float number = floor(texture(ids, UV).r * 255.0 + 0.5);
	vec4 flag = texelFetch(palette, ivec2(int(number), 0), 0);
	// Both distances in units of the sheet, and the size of a point of the screen in the same units.
	float frontier = far.g * 20.4, coast = (far.b * 255.0 - 128.0) / 20.0, dot_ = 1.0 / zoom;
	float land = smoothstep(dot_ * 0.8, -dot_ * 0.8, coast);
	float lum = dot(c, vec3(0.3333));
	// The edge of the opened country is smoothed between the four numbers around the point.
	vec2 cell = UV * vec2(textureSize(ids, 0)) - 0.5, part = fract(cell);
	ivec2 first = ivec2(floor(cell));
	vec4 four;
	for (int i = 0; i < 4; i++) four[i] = float(abs(texelFetch(ids, first + ivec2(i & 1, i >> 1), 0).r * 255.0 - opened) < 0.5);
	float mine = opened > 0.5 ? smoothstep(0.25, 0.75, mix(mix(four.x, four.y, part.x), mix(four.z, four.w, part.x), part.y)) : 0.0;
	float over = float(number == hovered && hovered > 0.5);

	// The tint is deep along the frontier and lets the land through further in.
	float inner = mix(0.36, 0.04, open), rim = mix(0.46, 0.62, open);
	float tint = (inner + rim * exp(-frontier / 4.6) + 0.14 * over * (1.0 - open)) * flag.a;
	c = mix(c, flag.rgb * min(0.30 + 1.55 * lum, 0.62 + 0.62 * lum) * (1.0 + 0.22 * over), min(tint, 0.9) * land);
	float seam = exp(-pow(frontier / (0.55 + dot_ * 0.8), 2.0)) * land;
	c *= 1.0 - 0.5 * seam * max(flag.a, 0.35);
	float line = smoothstep(dot_ * 1.5, dot_ * 0.4, abs(frontier - 0.42 - dot_ * 0.8)) * land * flag.a;
	float shore = smoothstep(dot_ * 1.7, dot_ * 0.5, abs(coast + dot_ * 0.6)) * flag.a;
	c = mix(c, vec3(1.0, 0.86, 0.52), max(line * 0.75, shore * over * 0.8) * (1.0 - open));

	// Glints drift over the open water.
	vec2 w = sheet * 0.8;
	float swell = value(w * vec2(1.0, 2.6) + vec2(TIME * 0.35, TIME * 0.12)) * value(w * vec2(1.7, 3.4) - vec2(TIME * 0.28, 0.0));
	c += (1.0 - land) * vec3(0.05, 0.065, 0.06) * smoothstep(0.42, 0.85, swell * 1.6);

	if (open > 0.001) {
		float near = texture(stain, UV).r;
		float here = mine * land;
		vec3 night = mix(c * 0.62, mix(vec3(lum), c, 0.65) * vec3(0.48, 0.46, 0.49), land);
		night += vec3(1.0, 0.70, 0.28) * smoothstep(0.02, 0.55, near) * 0.34;
		vec3 lit = c * 1.10;
		float gold = max(smoothstep(dot_ * 2.4, dot_ * 0.8, frontier), smoothstep(dot_ * 2.2, dot_ * 0.6, abs(coast + dot_ * 0.6)) * smoothstep(0.35, 0.75, near));
		lit = mix(lit, vec3(1.0, 0.90, 0.62), gold);
		c = mix(c, mix(night, lit, here), open);
	}
	// The lamp stands over the middle of the table, wherever the sheet lies.
	vec2 q = (UV - corner) / window - 0.5;
	c *= 1.05 - 0.9 * pow(dot(q, q), 1.3);
	COLOR = vec4(c, 1.0);
}
