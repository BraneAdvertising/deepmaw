shader_type spatial;
render_mode cull_disabled;
// Stand-in until the sea lane is merged: deep blue, small moving ripples, clear at the shore.
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest, repeat_disable;
varying vec3 wp;
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
vec2 wave(vec2 p, float t) { vec2 s = vec2(0.0); float a = 0.055, f = 0.22; for (int i = 0; i < 6; i++) { vec2 d = vec2(cos(float(i) * 2.4), sin(float(i) * 2.4)); s += d * cos(dot(p, d) * f + t * sqrt(9.8 * f)) * a; f *= 1.9; a *= 0.82; } return s; }
void fragment() {
	float z = texture(depth_tex, SCREEN_UV).r; vec4 v = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, z, 1.0); float thick = max(0.0, VERTEX.z - v.z / v.w);
	float far = length(VERTEX); vec2 s = wave(wp.xz, TIME) * exp(-far * 0.0012);
	NORMAL = normalize((VIEW_MATRIX * vec4(normalize(vec3(-s.x, 1.0, -s.y)), 0.0)).xyz);
	ALBEDO = mix(vec3(0.03, 0.22, 0.22), vec3(0.008, 0.045, 0.075), 1.0 - exp(-thick * 0.12));
	ROUGHNESS = 0.08; SPECULAR = 0.5; ALPHA = 1.0 - exp(-thick * 0.55);
}
