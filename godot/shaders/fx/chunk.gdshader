shader_type spatial;
// Pieces that fly: concrete, brick, glass, plate. Still glowing ones cool down (custom.x = heat).
render_mode cull_back, diffuse_burley;
#include "res://shaders/look/ball.gdshaderinc"
#include "res://shaders/street/lens.gdshaderinc"
varying flat vec4 info; varying flat vec3 tint; varying vec3 at; varying vec3 long_at;
void vertex() { info = INSTANCE_CUSTOM; tint = COLOR.rgb; at = VERTEX; long_at = VERTEX * vec3(length(MODEL_MATRIX[0].xyz), length(MODEL_MATRIX[1].xyz), length(MODEL_MATRIX[2].xyz)); VERTEX = bend(VERTEX, MODEL_MATRIX); }
void fragment() {
	if (!IN_SHADOW_PASS && before_falling(VERTEX, FRAGCOORD.xy)) discard;
	float n = fract(sin(dot(floor(at * 9.0 + info.y * 17.0), vec3(12.99, 78.23, 37.72))) * 43758.5);
	vec3 body = tint * (0.78 + 0.3 * n); { float far = clamp(fwidth(long_at.y) / 0.05, 0.0, 1.0);
		if (tint.r > 1.45 * tint.b) { vec2 b = vec2(long_at.x + long_at.z, long_at.y) / vec2(0.26, 0.085); float row = floor(b.y); b.x += 0.5 * mod(row, 2.0); vec2 e = min(fract(b), 1.0 - fract(b)); float joint = smoothstep(0.02, 0.07, e.x) * smoothstep(0.06, 0.18, e.y), one = fract(sin(dot(vec2(floor(b.x), row), vec2(12.99, 78.23))) * 43758.5); body *= mix(mix(1.55, 0.75 + 0.5 * one, joint), 1.0, far); }   /* a lump of brickwork */
		else { float grain1 = fract(sin(dot(floor(long_at * 14.0), vec3(12.99, 78.23, 37.72))) * 43758.5); body *= mix(0.72 + 0.5 * grain1, 0.97, far); } }
	ALBEDO = body; ROUGHNESS = mix(0.9, 0.35, info.z); METALLIC = info.z * 0.7; float edge = smoothstep(0.35, 0.65, max(abs(at.x), max(abs(at.y), abs(at.z)))); EMISSION = vec3(4.0, 0.9, 0.12) * info.x * info.x * (0.08 + n * n) * (1.0 - 0.75 * edge);
#ifdef MASK
	ALBEDO = vec3(0.0); EMISSION = vec3(9.0, 0.0, 9.0);
#endif
}
