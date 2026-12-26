shader_type spatial;
render_mode blend_mul, unshaded, fog_disabled, depth_draw_never, cull_disabled, shadows_disabled;
// The shade in which a thing stands (game/Look/Feet.cs): soft dark patches on the ground under cars, people and trees, all in one draw call. They only darken what is there. Custom: x how dark, y shape: 0 round .. 1 a box with soft edges, z how much of the half width the soft edge takes.
#include "../look/ball.gdshaderinc"
#include "../street/lens.gdshaderinc"
varying flat vec4 k;
void vertex() {
	k = INSTANCE_CUSTOM; VERTEX = bend(VERTEX, MODEL_MATRIX); vec4 v = MODELVIEW_MATRIX * vec4(VERTEX, 1.0), p = PROJECTION_MATRIX * v; float d = length(v.xyz);
	vec4 near = PROJECTION_MATRIX * vec4(v.xyz * (1.0 - min(0.5, 0.03 * d) / max(d, 0.01)), 1.0); POSITION = vec4(p.xy, near.z / near.w * p.w, p.w); }   // a little nearer in depth only: a kerb does not cut it
void fragment() {
	vec2 q = abs(UV * 2.0 - 1.0), b = max(q - vec2(1.0 - k.z, 1.0 - k.w), 0.0) / vec2(k.z, k.w); float r = k.y > 0.5 ? length(b) : length(q), a = 1.0 - smoothstep(0.0, 1.0, r); a = k.y > 0.5 ? a : pow(a, 1.35); a *= lens_there(VERTEX);
	ALBEDO = vec3(1.0 - k.x * a) + vec3(0.0, 0.01, 0.025) * k.x * a; }   // a trace of blue: the shade is lit by the sky
