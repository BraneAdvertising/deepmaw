shader_type spatial;
render_mode cull_disabled, depth_draw_never, blend_mix, shadows_disabled, unshaded;
// Bubbles and stirred sand (game/Sea/Drift.cs), cards that face the lens. Custom data: age 0..1, a number of its own, 1 sand.
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest, repeat_disable;
#include "under.gdshaderinc"
varying vec4 d; varying float deep; varying float wide;
float h2(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float vn(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(h2(i), h2(i + vec2(1, 0)), f.x), mix(h2(i + vec2(0, 1)), h2(i + vec2(1, 1)), f.x), f.y); }
void vertex() { d = INSTANCE_CUSTOM; vec4 c = MODELVIEW_MATRIX * vec4(0.0, 0.0, 0.0, 1.0); float w = length(MODEL_MATRIX[0].xyz); wide = w; vec2 q = VERTEX.xy; if (d.z < 0.5) q.y *= 0.82 + 0.1 * sin(sea_time * 9.0 + d.y * 40.0); c.xy += q * w; deep = max(0.0, -(INV_VIEW_MATRIX * c).y); VERTEX = (inverse(MODELVIEW_MATRIX) * c).xyz; }
void fragment() {
	vec2 q = UV * 2.0 - 1.0; float r = length(q), a; vec3 light = water_light(vec3(0.0, 1.0, 0.0), deep, 0.0, vec3(0.0)), col;
	if (d.z > 0.5) { float n = 0.42 * vn(UV * 2.6 + d.y * 37.0 + 0.3 * d.x) + 0.34 * vn(UV * 6.0 + d.y * 11.0 - 0.4 * d.x) + 0.24 * vn(UV * 15.0 + d.y * 23.0 + 0.6 * d.x); a = smoothstep(1.0, 0.15, r + (n - 0.5) * 1.9) * smoothstep(1.0, 0.65, r) /* or the edge of the card shows as a rectangle */ * 0.30 * smoothstep(0.0, 0.05, d.x) * pow(max(1.0 - d.x, 0.0), 1.4); float z = textureLod(depth_tex, SCREEN_UV, 0.0).r; vec4 v = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, z, 1.0); a *= smoothstep(0.0, 0.35 * wide, VERTEX.z - v.z / v.w) * 1.5;   // no edge where it touches the bed
		col = vec3(0.44, 0.47, 0.37) * (0.008 + 0.84 * sea_sun.w) * (0.75 + 0.5 * n) * mix(vec3(1.0), water_keep(deep), 0.7) + light * 0.12; if (d.z > 1.5) { col = vec3(0.115, 0.020, 0.022) * (0.02 + 0.98 * sea_sun.w) * (0.6 + 0.8 * n); a = min(1.0, 1.3 * a); } }
	else { if (r > 1.0) discard; vec3 n = vec3(q.x, -q.y, sqrt(max(0.0, 1.0 - r * r))); float rim = pow(r, 5.0), top = smoothstep(0.35, 0.95, n.y) * 0.5, spark = smoothstep(0.965, 0.99, dot(n, normalize(vec3(-0.35, 0.6, 0.72)))); col = light * (1.9 + 2.2 * top) + spark * (0.3 + sea_sun.w); a = clamp(0.10 + 0.85 * rim + 0.35 * top + spark, 0.0, 1.0) * smoothstep(1.0, 0.93, r); }
	if (a < 0.006) discard; ALBEDO = col; ALPHA = a * (1.0 - water_haze(length(VERTEX))); }   /* drawn after the haze of the picture, so it brings its own */
