shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, shadows_disabled;
#include "res://shaders/look/snow.gdshaderinc"
// A footprint in wet or dry sand (game/Sea/PrintsView.cs): the pad and three toes with claws, pressed in, a low wall of sand round it. Custom: x how deep (0 gone), y a number of its own, z damp; from 2 on: in snow, 2 + how much of it lies on such ground. It goes as the snow under it goes.
varying vec4 k; varying vec3 t; varying vec3 b; varying vec3 up;
float blob(vec2 p, vec2 a, vec2 c, float r0, float r1) { vec2 d = c - a; float h = clamp(dot(p - a, d) / dot(d, d), 0.0, 1.0); return length(p - a - d * h) - mix(r0, r1, h); }
float shape(vec2 p) { float d = length(p * vec2(1.0, 1.15) - vec2(0.0, -0.32)) - 0.36; for (int i = -1; i <= 1; i++) { float a = float(i) * 0.52; vec2 o = vec2(sin(a), cos(a)); d = min(d, blob(p, vec2(0.0, -0.22) + o * 0.25, vec2(0.0, -0.22) + o * (0.78 - 0.08 * abs(float(i))), 0.15, 0.10)); d = min(d, blob(p, vec2(0.0, -0.22) + o * 0.86, vec2(0.0, -0.22) + o * 1.04, 0.055, 0.012)); } return d; }
float grain(vec2 p) { return fract(sin(dot(floor(p), vec2(12.9898, 78.233))) * 43758.5453); }
float high(vec2 p) { float d = shape(p); return -0.16 * smoothstep(0.03, -0.12, d) + 0.055 * exp(-90.0 * (d - 0.055) * (d - 0.055)); }
void vertex() { k = INSTANCE_CUSTOM; t = normalize((MODEL_MATRIX * vec4(1.0, 0.0, 0.0, 0.0)).xyz); b = normalize((MODEL_MATRIX * vec4(0.0, 0.0, 1.0, 0.0)).xyz); up = normalize((MODEL_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz); }
void fragment() {
	float k_ = 1.0;
	vec2 p = (UV * 2.0 - 1.0) * vec2(1.2, -1.2); p += 0.02 * (vec2(grain(p * 9.0 + k.y * 50.0), grain(p * 9.0 + 7.0)) - 0.5); float d = shape(p), e = 0.02, h = high(p), hx = high(p + vec2(e, 0.0)) - h, hy = high(p + vec2(0.0, e)) - h; float in_ = smoothstep(0.02, -0.06, d), wall = exp(-90.0 * (d - 0.055) * (d - 0.055));
	vec3 n = normalize(up - (t * hx + b * hy) / e * 0.9 * k.x); vec3 sand = mix(vec3(0.46, 0.37, 0.25), vec3(0.22, 0.17, 0.11), k.z); ALBEDO = sand * mix(1.12, 0.45, in_) * (0.92 + 0.16 * grain(p * 70.0)); ROUGHNESS = mix(0.95, 0.45, k.z); SPECULAR = 0.25; NORMAL = normalize((VIEW_MATRIX * vec4(n, 0.0)).xyz);
	if (k.z > 1.5) { vec3 c_ = vec3(0.0); float r_ = 1.0, s_ = 0.0, there = lk_snow((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xz, 1.0, k.z - 2.0, c_, r_, s_); ALBEDO = mix(vec3(0.70, 0.75, 0.82), vec3(0.20, 0.26, 0.38), in_) * (0.94 + 0.1 * grain(p * 50.0)); ROUGHNESS = 0.8; k_ = there; }
	ALPHA = k_ * k.x * max(in_ * 0.92, wall * 0.6) * smoothstep(1.19, 1.0, max(abs(p.x), abs(p.y))); }
