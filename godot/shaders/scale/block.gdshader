shader_type spatial;
#include "res://shaders/look/snow.gdshaderinc"
#include "../look/ball.gdshaderinc"
// A block of houses of a far town: a box with floors and window rows drawn on it, 3.6 m a floor. Size of the box comes with the instance, so windows never stretch.
#include "../look/shade.gdshaderinc"
global uniform vec4 look_wet;   // rain, wet, night, seconds (game/Look/Look.cs)
float h2(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
varying vec3 size; varying vec3 at; varying vec3 side; varying vec3 tint;
void vertex() { size = vec3(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[1].xyz), length(MODEL_MATRIX[2].xyz)); at = VERTEX * size; side = NORMAL; tint = COLOR.rgb; VERTEX = bend(VERTEX, MODEL_MATRIX); }
void fragment() {
	float far = length(VERTEX); vec3 col = tint; float glass = 0.0, lit = 0.0;
	if (abs(side.y) < 0.5) { vec2 q = vec2(abs(side.x) > 0.5 ? at.z : at.x, at.y) / vec2(3.4, 3.6), f = fract(q), w = fwidth(q) + 0.001; glass = smoothstep(0.22 - w.x, 0.22 + w.x, f.x) * smoothstep(0.88 + w.x, 0.88 - w.x, f.x) * smoothstep(0.28 - w.y, 0.28 + w.y, f.y) * smoothstep(0.86 + w.y, 0.86 - w.y, f.y); glass = mix(glass, 0.38, smoothstep(0.4, 1.0, max(w.x, w.y))); col = mix(col, vec3(0.05, 0.07, 0.09), glass * 0.85);
		if (look_wet.z > 0.01) lit = glass * mix(step(0.62, h2(floor(q) + floor(size.xz * 7.0) + side.xz * 13.0)), 0.16, smoothstep(0.4, 1.0, max(w.x, w.y))); }   /* at night: some rooms; from afar their mean */
	else col *= 0.62;
	{ float r_ = 0.9, s_ = 0.4; lk_snow((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xz, side.y, 1.0, col, r_, s_); }
	EMISSION = vec3(1.0, 0.62, 0.28) * lit * look_wet.z * 0.42; ALBEDO = col * (1.0 - 0.75 * cloud_shade((INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xz)); ROUGHNESS = mix(0.85, 0.25, glass); SPECULAR = 0.5;
}
