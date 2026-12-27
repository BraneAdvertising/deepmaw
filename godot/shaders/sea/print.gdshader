shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, shadows_disabled, skip_vertex_transform;
#include "res://shaders/look/snow.gdshaderinc"
// A footprint in sand or snow (game/Sea/PrintsView.cs), all lengths in R of whoever trod it, the origin under the ankle, y to the toes, x to the outer side (a right foot is mirrored by its matrix). The sole is pressed in with soft edges, what it pushed away lies round it as a rim. Custom: x how much is left (1 fresh, 0 filled up), y a number of its own, z damp; from 2 on: in snow, 2 + how much of it lies on such ground; w the sole: 0 DEEPMAW, 1 FERROX, 2 GORMAUL's foot, 3 his knuckles, 4 SKRITCH's hind paw, 5 its fore paw.
varying flat vec4 k; varying vec3 t; varying vec3 b; varying vec3 up; varying vec3 at;
float blob(vec2 p, vec2 a, vec2 c, float r0, float r1) { vec2 d = c - a; float h = clamp(dot(p - a, d) / max(dot(d, d), 1e-5), 0.0, 1.0); return length(p - a - d * h) - mix(r0, r1, h); }
float join(float a, float c, float s) { float h = clamp(0.5 + 0.5 * (c - a) / s, 0.0, 1.0); return mix(c, a, h) - s * h * (1.0 - h); }
float box(vec2 p, vec2 c, vec2 half_, float r) { vec2 q = abs(p - c) - half_ + r; return length(max(q, vec2(0.0))) + min(max(q.x, q.y), 0.0) - r; }
float grain(vec2 p) { return fract(sin(dot(floor(p), vec2(12.9898, 78.233))) * 43758.5453); }
float soft(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(grain(i), grain(i + vec2(1.0, 0.0)), f.x), mix(grain(i + vec2(0.0, 1.0)), grain(i + vec2(1.0, 1.0)), f.x), f.y); }
float sole(vec2 p) {
	int s = int(k.w + 0.5); float d;
	if (s == 0) { d = join(blob(p, vec2(0.0, -0.13), vec2(0.0, 0.10), 0.09, 0.15), blob(p, vec2(0.0, 0.10), vec2(0.0, 0.38), 0.10, 0.065), 0.05); d = join(d, blob(vec2(abs(p.x), p.y), vec2(0.05, 0.08), vec2(0.19, 0.32), 0.09, 0.06), 0.05); d = min(d, blob(p, vec2(0.0, 0.44), vec2(0.0, 0.56), 0.032, 0.006)); return min(d, blob(vec2(abs(p.x), p.y), vec2(0.215, 0.375), vec2(0.245, 0.48), 0.03, 0.006)); }
	if (s == 1) return min(box(p, vec2(0.0, 0.215), vec2(0.215, 0.165), 0.03), box(p, vec2(0.0, -0.19), vec2(0.2, 0.14), 0.03));
	if (s == 2) { d = join(blob(p, vec2(-0.01, -0.09), vec2(0.0, 0.10), 0.105, 0.10), blob(p, vec2(0.0, 0.10), vec2(0.04, 0.30), 0.10, 0.165), 0.06); d = join(d, blob(p, vec2(-0.09, 0.22), vec2(-0.18, 0.40), 0.05, 0.055), 0.03); for (int i = 0; i < 4; i++) { float x = -0.045 + 0.09 * float(i); d = min(d, length((p - vec2(x, 0.515 - 0.5 * (x - 0.03) * (x - 0.03) * 6.0)) * vec2(1.0, 0.8)) - 0.042); } return d; }
	if (s == 3) { d = 9.0; for (int i = 0; i < 4; i++) { float x = -0.18 + 0.13 * float(i); d = min(d, blob(p, vec2(x, 0.10), vec2(x * 1.04, 0.22 - 0.6 * x * x), 0.06, 0.055)); } return d; }
	float g = s == 4 ? 1.0 : 1.1; p *= g; d = join(length((p - vec2(0.0, 0.16)) * vec2(0.8, 1.0)) - 0.095, blob(p, vec2(0.0, -0.08), vec2(0.0, 0.10), s == 4 ? 0.055 : 0.035, 0.05), 0.07);
	for (int i = -2; i <= 2; i++) { float a = float(i) * 0.36; vec2 o = vec2(sin(a), cos(a)), c = vec2(0.0, 0.06); d = min(d, blob(p, c + o * 0.21, c + o * 0.31, 0.03, 0.034)); d = min(d, blob(p, c + o * 0.36, c + o * 0.42, 0.014, 0.004)); } return d / g;
}
// its height over the ground: old ones are shallower and their edges have run
float high(vec2 p) { float d = sole(p), old = 1.0 - k.x, w = mix(0.075, 0.13, old), rim = d - mix(0.05, 0.06, old), lump = soft(p * 11.0 + k.y * 77.0); float pit = smoothstep(0.022, -w, d) * (0.8 + 0.4 * lump); if (k.w > 0.5 && k.w < 1.5) pit *= 0.72 + 0.28 * smoothstep(-0.25, 0.25, sin(p.y * 62.0)); return k.x * (-0.075 * pit + 0.020 * (0.25 + 1.3 * lump) * exp(-rim * rim * mix(620.0, 330.0, old))); }
void vertex() {
	k = INSTANCE_CUSTOM; t = normalize(MODEL_MATRIX[0].xyz); b = normalize(MODEL_MATRIX[2].xyz); up = normalize(MODEL_MATRIX[1].xyz); at = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	VERTEX = (VIEW_MATRIX * vec4(at, 1.0)).xyz * 0.994; NORMAL = normalize((VIEW_MATRIX * vec4(up, 0.0)).xyz); TANGENT = normalize((VIEW_MATRIX * vec4(t, 0.0)).xyz); BINORMAL = normalize((VIEW_MATRIX * vec4(b, 0.0)).xyz); /* a little nearer to the lens on its own ray: no fight with the ground, and it does not float */
}
void fragment() {
	vec2 p0 = (UV * 2.0 - 1.0) * 0.75, p = p0; vec3 eye = normalize(CAMERA_POSITION_WORLD - at); vec2 lean = vec2(dot(eye, t), dot(eye, b)) / max(dot(eye, up), 0.3); for (int i = 0; i < 3; i++) p = p0 + lean * high(p); /* one looks into it */
	p += 0.030 * (vec2(soft(p * 13.0 + k.y * 50.0), soft(p * 13.0 + 7.0 + k.y * 31.0)) - 0.5); float e = 0.008, h = high(p); vec2 g = vec2(high(p + vec2(e, 0.0)) - h, high(p + vec2(0.0, e)) - h) / e; float deep = clamp(-h / 0.075, 0.0, 1.0), raised = clamp(h / 0.024, 0.0, 1.0), there = 1.0;
	vec3 n = normalize(up - (t * g.x + b * g.y) * 0.8); vec3 dry = vec3(0.56, 0.45, 0.31), wet = vec3(0.17, 0.12, 0.075); ALBEDO = mix(mix(dry, wet * 1.5, k.z), mix(wet * 1.35, wet * 0.8, k.z), smoothstep(0.0, 0.9, deep)) * (0.9 + 0.2 * soft(p * 90.0)); ROUGHNESS = mix(0.95, 0.5, max(k.z, 0.35 * deep)); SPECULAR = 0.25; AO = 1.0 - 0.45 * deep;
	if (k.z > 1.5) { vec3 c_ = vec3(0.0); float r_ = 1.0, s_ = 0.0; there = lk_snow(at.xz, 1.0, k.z - 2.0, c_, r_, s_); ALBEDO = mix(vec3(0.70, 0.75, 0.82), vec3(0.24, 0.30, 0.42), deep) * (0.94 + 0.1 * grain(p * 50.0)); ROUGHNESS = 0.8; }
	NORMAL = normalize((VIEW_MATRIX * vec4(n, 0.0)).xyz); ALPHA = there * smoothstep(0.0, 0.2, k.x) * max(0.92 * smoothstep(0.0, 0.5, deep), 0.5 * smoothstep(0.0, 0.8, raised)) * smoothstep(0.75, 0.68, max(abs(p0.x), abs(p0.y)));
}
