shader_type spatial;
// Pieces that fly: concrete, brick, glass, plate. Still glowing ones cool down (custom.x = heat).
render_mode cull_back, diffuse_burley;
#include "../look/ball.gdshaderinc"
varying flat vec4 info; varying flat vec3 tint; varying vec3 at;
void vertex() { info = INSTANCE_CUSTOM; tint = COLOR.rgb; at = VERTEX; VERTEX = bend(VERTEX, MODEL_MATRIX); }
void fragment() {
	float n = fract(sin(dot(floor(at * 9.0 + info.y * 17.0), vec3(12.99, 78.23, 37.72))) * 43758.5);
	ALBEDO = tint * (0.78 + 0.3 * n); ROUGHNESS = mix(0.9, 0.35, info.z); METALLIC = info.z * 0.7; float edge = smoothstep(0.35, 0.65, max(abs(at.x), max(abs(at.y), abs(at.z)))); EMISSION = vec3(4.0, 0.9, 0.12) * info.x * info.x * (0.08 + n * n) * (1.0 - 0.75 * edge);
}
