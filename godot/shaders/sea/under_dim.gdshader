shader_type spatial;
render_mode unshaded, depth_test_disabled, depth_draw_never, cull_disabled, fog_disabled, shadows_disabled, blend_mul;
// A layer over the whole picture while the lens is under water (game/Sea/UnderWater.cs). This one takes the red out with the distance.
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest, repeat_disable;
uniform float level = 0.0;   // height of the water at the lens
uniform float clear = 1.0;   // how many times farther a giant sees
#include "under.gdshaderinc"
void vertex() { POSITION = vec4(VERTEX.xy, 1.0, 1.0); }
void fragment() {
	vec4 n = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, 1.0, 1.0); vec3 near = n.xyz / n.w, dir = normalize(near), v = normalize((INV_VIEW_MATRIX * vec4(dir, 0.0)).xyz), eye = CAMERA_POSITION_WORLD;
	float at = eye.y + v.y * length(near); float wet = 1.0 - smoothstep(-0.004, 0.004, at - level);   // the waterline across the lens
	float z = textureLod(depth_tex, SCREEN_UV, 0.0).r; vec4 p = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, z, 1.0); float l = z <= 0.0 ? 1e5 : length(p.xyz / p.w), deep = max(level - eye.y, 0.0); if (v.y > 1e-4) l = min(l, max(level - eye.y, 0.0) / v.y);   // upwards the water ends at the surface
	float down = max(0.0, level - eye.y - v.y * l) / giant();   // the light of day that still comes down to it
	ALBEDO = mix(vec3(1.0), water_keep(l / clear) * mix(vec3(0.03, 0.07, 0.12), vec3(1.0), exp(-down / clear * vec3(0.040, 0.021, 0.015))), wet); }
