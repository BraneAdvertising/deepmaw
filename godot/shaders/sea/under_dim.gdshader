shader_type spatial;
render_mode unshaded, depth_test_disabled, depth_draw_never, cull_disabled, fog_disabled, shadows_disabled, blend_mul;
// A layer over the whole picture while the lens is under water (game/Sea/UnderWater.cs). This one takes the red out with the distance.
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest, repeat_disable;
uniform float level = 0.0;   // height of the water at the lens
uniform float clear = 1.0;   // how many times farther a giant sees
#include "under.gdshaderinc"
float hc(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float nc(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * f * (f * (f * 6.0 - 15.0) + 10.0); return mix(mix(hc(i), hc(i + vec2(1, 0)), f.x), mix(hc(i + vec2(0, 1)), hc(i + vec2(1, 1)), f.x), f.y); }
/* the net of light the waves draw on what lies under them: bright seams where two slow fields cross their middle, bent by a third */
float net(vec2 p, float t) { vec2 b = 0.9 * vec2(nc(p * 0.7 + t * 0.21), nc(p * 0.7 + 31.7 - t * 0.17)); float x = 1.0 - abs(2.0 * nc(p + b + vec2(t * 0.33, -t * 0.12)) - 1.0), y = 1.0 - abs(2.0 * nc(p * 1.37 - b + vec2(-t * 0.25, t * 0.29) + 17.0) - 1.0); return pow(x, 7.0) + pow(y, 7.0) + 1.6 * pow(x * y, 5.0); }
void vertex() { POSITION = vec4(VERTEX.xy, 1.0, 1.0); }
void fragment() {
	vec4 n = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, 1.0, 1.0); vec3 near = n.xyz / n.w, dir = normalize(near), v = normalize((INV_VIEW_MATRIX * vec4(dir, 0.0)).xyz), eye = CAMERA_POSITION_WORLD;
	float at = eye.y + v.y * length(near); float wet = 1.0 - smoothstep(-0.004, 0.004, at - level);   // the waterline across the lens
	float z = textureLod(depth_tex, SCREEN_UV, 0.0).r; vec4 p = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, z, 1.0); float l = z <= 0.0 ? 1e5 : length(p.xyz / p.w), deep = max(level - eye.y, 0.0); if (v.y > 1e-4) l = min(l, max(level - eye.y, 0.0) / v.y);   // upwards the water ends at the surface
	float down = max(0.0, level - eye.y - v.y * l) / giant();   // the light of day that still comes down to it
	float lit = 1.0; if (z > 0.0 && sea_sun.w > 0.02) {   // moving light on sand, rock and body alike: from the place of each pixel, on what looks upward, weaker with depth and distance
		vec3 w = (INV_VIEW_MATRIX * vec4(p.xyz / p.w, 1.0)).xyz, face = normalize(cross(dFdx(w), dFdy(w)) + vec3(0.0, 1e-9, 0.0)); if (dot(face, v) > 0.0) face = -face; float under = level - w.y, wide = 1.0 + 0.05 * under, g = sqrt(clear);
		float k = sea_sun.w * (1.0 - 0.7 * sea_gale) * smoothstep(0.0, 0.8, under) * exp(-under / (14.0 * clear)) * exp(-l / (26.0 * clear)) * smoothstep(-0.1, 0.6, face.y); if (k > 0.004) lit = 1.0 + k * (0.75 * min(1.2, net((w.xz + sea_sun.xz / max(sea_sun.y, 0.35) * under) * 0.85 / (wide * g), sea_time / sqrt(g))) - 0.22); }
	ALBEDO = lit * mix(vec3(1.0), water_keep(l / clear) * mix(vec3(0.03, 0.07, 0.12), vec3(1.0), exp(-down / clear * vec3(0.040, 0.021, 0.015))), wet); }
