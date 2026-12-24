shader_type spatial;
render_mode cull_disabled, depth_draw_never, blend_add, shadows_disabled, unshaded;
// Specks that drift in the water round the lens (game/Sea/Drift.cs). Each has a place in a box that is laid out endlessly, so they stand still in the world while the lens moves through them.
#include "under.gdshaderinc"
uniform vec3 eye; uniform vec4 stir = vec4(0.0); uniform float dark = 0.0; varying float spark; /*  stir: a body that moves, w its reach; dark 0..1: no sunlight comes here, some of them are alive and glow */ uniform float big = 1.0; varying float shine;
void vertex() {
	vec3 home = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz * (11.0 * big), k = INSTANCE_CUSTOM.xyz; home += vec3(0.13, -0.035, 0.09) * big * sea_time * (0.5 + k.x) + 0.12 * big * sin(sea_time * (0.4 + k.yzx) + k * 40.0);
	vec3 p = mod(home - eye + 0.5 * (11.0 * big), (11.0 * big)) - 0.5 * (11.0 * big), c = (VIEW_MATRIX * vec4(eye + p, 1.0)).xyz; float far = length(p), w = (0.004 + 0.010 * k.y * k.y) * big; c.xy += VERTEX.xy * max(w, far * 0.0016) * 2.0; VERTEX = (inverse(MODELVIEW_MATRIX) * vec4(c, 1.0)).xyz;
	shine = smoothstep(0.5 * (11.0 * big), 0.3 * (11.0 * big), far) * smoothstep(0.25 * big, 0.8 * big, far) * min(1.0, w / (far * 0.0016)) * step(eye.y + p.y, -0.05) * (0.3 + 0.7 * k.z);
	float near = stir.w > 0.0 ? smoothstep(stir.w, 0.3 * stir.w, distance(eye + p, stir.xyz)) : 0.0; spark = dark * step(0.62, k.x) * (0.25 * pow(0.5 + 0.5 * sin(sea_time * (0.5 + k.y) + k.z * 60.0), 6.0) + 2.4 * near * pow(0.5 + 0.5 * sin(sea_time * (5.0 + 6.0 * k.y) + k.z * 90.0), 2.0)); }
void fragment() { float r = length(UV * 2.0 - 1.0); ALBEDO = water_light(vec3(0.0, 1.0, 0.0), 1.0, 0.0, vec3(0.0)) * 0.9 * (1.0 - 0.8 * dark) + vec3(0.15, 0.85, 1.0) * spark * 2.5; ALPHA = smoothstep(1.0, 0.1, r) * shine * 0.7; }
