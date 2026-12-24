shader_type spatial;
// A turning rotor as the eye sees it: four blades smeared round a disc.
render_mode blend_mix, depth_draw_never, cull_disabled, shadows_disabled;
#include "../look/ball.gdshaderinc"
varying flat float turn;
void vertex() { turn = INSTANCE_CUSTOM.x; VERTEX = bend(VERTEX, MODEL_MATRIX); }
void fragment() {
	vec2 p = UV * 2.0 - 1.0; float r = length(p), a = atan(p.y, p.x) + turn, b = abs(fract(a / (TAU / 4.0)) - 0.5) * 2.0, blade = smoothstep(0.62, 1.0, b), rim = smoothstep(1.0, 0.985, r) * smoothstep(0.05, 0.08, r);
	ALBEDO = mix(vec3(0.05), vec3(0.45, 0.4, 0.2), smoothstep(0.93, 0.94, r)); ALPHA = rim * (0.10 + 0.55 * blade * blade); ROUGHNESS = 0.7;
}
