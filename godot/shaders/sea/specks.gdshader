shader_type spatial;
render_mode cull_disabled, depth_draw_never, blend_add, shadows_disabled, unshaded;
// Specks that drift in the water round the lens (game/Sea/Drift.cs). Each has a place in a box that is laid out endlessly, so they stand still in the world while the lens moves through them.
#include "under.gdshaderinc"
uniform vec3 eye; const float BOX = 11.0; varying float shine;
void vertex() {
	vec3 home = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz * BOX, k = INSTANCE_CUSTOM.xyz; home += vec3(0.13, -0.035, 0.09) * sea_time * (0.5 + k.x) + 0.12 * sin(sea_time * (0.4 + k.yzx) + k * 40.0);
	vec3 p = mod(home - eye + 0.5 * BOX, BOX) - 0.5 * BOX, c = (VIEW_MATRIX * vec4(eye + p, 1.0)).xyz; float far = length(p), w = 0.004 + 0.010 * k.y * k.y; c.xy += VERTEX.xy * max(w, far * 0.0016) * 2.0; VERTEX = (inverse(MODELVIEW_MATRIX) * vec4(c, 1.0)).xyz;
	shine = smoothstep(0.5 * BOX, 0.3 * BOX, far) * smoothstep(0.25, 0.8, far) * min(1.0, w / (far * 0.0016)) * step(eye.y + p.y, -0.05) * (0.3 + 0.7 * k.z); }
void fragment() { float r = length(UV * 2.0 - 1.0); ALBEDO = water_light(vec3(0.0, 1.0, 0.0), 1.0, 0.0, vec3(0.0)) * 0.9; ALPHA = smoothstep(1.0, 0.1, r) * shine * 0.7; }
