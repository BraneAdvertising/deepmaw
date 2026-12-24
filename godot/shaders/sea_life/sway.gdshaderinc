// The body of sway.gdshader and fan.gdshader. Vertex colour: R height in the plant, G way out along the leaf, B a number of its own for each leaf.
uniform sampler2D albedo_tex : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D normal_tex : hint_normal, filter_linear_mipmap, repeat_enable;
uniform float height = 14.0;     // of the plant, metres
uniform vec2 current = vec2(0.10, 0.03);   // lean of the top, part of the height
uniform float surge = 0.05;      // to and fro with the swell
uniform float period = 7.0;      // of the swell, seconds
uniform vec3 through : source_color = vec3(0.42, 0.34, 0.06);   // light that comes through a leaf

void vertex() {
	vec3 o = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz;
	float h = COLOR.r, g = COLOR.g, r = COLOR.b * TAU, k = h * h * (3.0 - 2.0 * h);
	float t = TIME * TAU / period + dot(o.xz, vec2(0.13, 0.17));
	vec2 b = current * k + surge * k * vec2(sin(t - h * 1.8), 0.4 * sin(t * 0.8 - h * 2.2));
	b += 0.012 * h * vec2(sin(t * 2.3 + h * 9.0), cos(t * 1.9 + h * 8.0));
	VERTEX.xz += b * height; VERTEX.y -= dot(b, b) * height * 0.5;
	VERTEX += g * vec3(0.10 * sin(t * 1.7 + r - g * 2.0), 0.13 * sin(t * 1.4 + r * 1.7 - g * 2.6), 0.10 * cos(t * 1.5 + r - g * 2.0)) * min(1.0, height * 0.12);
}

void fragment() {
	vec4 c = texture(albedo_tex, UV); ALBEDO = c.rgb;
#ifdef NET
	ALPHA = c.a * (1.0 + 0.45 * max(textureQueryLod(albedo_tex, UV).y, 0.0));   /* far away the smaller pictures would lose the twigs */ ALPHA_SCISSOR_THRESHOLD = 0.42;
#endif
	NORMAL_MAP = texture(normal_tex, UV).rgb;
	NORMAL_MAP_DEPTH = 0.8;
	ROUGHNESS = 0.4;
	SPECULAR = 0.45;
	BACKLIGHT = through * ALBEDO * 4.0 * smoothstep(0.0, 0.1, COLOR.g + 0.02);
}
