shader_type spatial;
#include "res://shaders/look/snow.gdshaderinc"
#include "../look/ball.gdshaderinc"
#include "../look/shade.gdshaderinc"
// A forest from kilometres up (IslesView.Woods): a dark carpet with crowns and glades and a ragged edge. It bends with the ground under it.
varying vec3 at; varying float mid; varying float big;
float hash(vec2 p) { p = fract(p * vec2(0.1234, 0.3456)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float noise(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y); }
void vertex() { at = VERTEX; big = length(MODEL_MATRIX[0].xyz); mid = length(VERTEX.xz); VERTEX = bend(VERTEX, MODEL_MATRIX); }
void fragment() {
	vec2 p = at.xz * 9.0 + 40.0; float a = noise(p), b = noise(p * 3.1 + 7.0), c = noise(p * 9.7 + 3.0), w = fwidth(p.x * 9.7); c = mix(c, 0.5, smoothstep(0.4, 1.2, w)); if (mid + 0.55 * (a - 0.5) + 0.3 * (b - 0.5) + 0.12 * (c - 0.5) > 0.82 || a * 0.6 + b * 0.4 < 0.2) discard;
	ALBEDO = mix(mix(vec3(0.030, 0.060, 0.022), vec3(0.075, 0.115, 0.040), b * 0.45 + c * 0.55), vec3(0.52, 0.57, 0.62), look_snow.x * (0.25 + 0.45 * c)) * (1.0 - 0.75 * cloud_shade((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xz)); ROUGHNESS = 0.95; SPECULAR = 0.1; }
