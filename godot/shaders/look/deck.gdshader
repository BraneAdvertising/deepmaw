shader_type spatial;
// THE CLOUDS BELOW the head of a giant: one sheet, pushed down where the map (assets/sky/cloud_map.png) says that a cloud is low. A walk through real thickness needs 40 steps at this flat angle; this takes 13 readings. game/Look/Deck.cs
render_mode unshaded, blend_mix, cull_disabled, depth_draw_never, shadows_disabled;
#include "shade.gdshaderinc"
#include "ball.gdshaderinc"
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest, repeat_disable;
uniform vec2 drift = vec2(0.0); uniform float share = 0.4; uniform float thick = 300.0; uniform float amount = 0.0; uniform float wide = 0.0; /* from high up clouds gather in systems 80 km across, or the same few lumps would cover the Earth */ uniform vec3 lit = vec3(2.0); uniform vec3 shade = vec3(0.4); uniform float near = 20.0; /* metres to the hero: no cloud comes between */ uniform vec3 sun = vec3(0.0, 1.0, 0.0);
varying vec3 wp;
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; VERTEX = bend(VERTEX, MODEL_MATRIX); }
/* how high a cloud stands at p, 0..1; each size of lump read at the mip level that fits it */
float tall(vec2 p, float lod) {
	vec2 q = (p - drift) / 6000.0; float v = textureLod(look_clouds, q, lod).r - 0.5 + (textureLod(look_clouds, q * 1.7 + 0.31, lod + 0.8).g - 0.5) * 0.40 + (textureLod(look_clouds, q * 4.3, lod + 2.1).g - 0.5) * 0.16;
	if (wide > 0.0) { float a = textureLod(look_clouds, q * 0.071 + 0.13, max(lod - 3.8, 0.0)).r - 0.5, b = textureLod(look_clouds, q * 0.0083 + 0.4, max(lod - 6.9, 0.0)).r - 0.5; v = v * (1.0 - 0.72 * wide) + (a * 0.75 + b * 0.55) * wide; }
	return clamp((v - 0.5 + share) / 0.62, 0.0, 1.0); }
void fragment() {
	vec3 dir = normalize(mat3(INV_VIEW_MATRIX) * VERTEX), v = ball_turn(dir, wp, -1.0); float z = max(textureLod(depth_tex, SCREEN_UV, 0.0).r, 1e-6); vec4 b = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, z, 1.0); float far = length(VERTEX), room = length(b.xyz / b.w) - far, down = max(-v.y, 0.03);
	if (room <= 0.0) discard; vec2 fw = fwidth(wp.xz); float lod = clamp(log2(max(1.0, max(fw.x, fw.y) / 7.0)), 0.0, 9.0); vec2 slide = v.xz / down * min(thick, 700.0 * down), p = wp.xz; float t = 0.0;
	for (int i = 0; i < 3; i++) { t = tall(p, lod); p = mix(p, wp.xz + slide * (1.0 - t), 0.6); }   // the sheet is pushed down where the clouds are low; it creeps to its place, so nothing tears
	t = tall(p, lod); vec2 to = sun.xz / max(sun.y, 0.35); float light = clamp(0.42 + 0.40 * t + 1.5 * (t - tall(p + to * 70.0, lod)) + 1.6 * (t - tall(p + to * 240.0, lod + 1.0)), 0.05, 1.0);
	ALBEDO = shade * mix(0.50, 0.80, t) + lit * 0.42 * light;
	ALPHA = mix(smoothstep(0.0, 0.40, t), smoothstep(-0.05, 0.75, t), smoothstep(2.0, 5.0, lod)) * amount * clamp(room / 150.0, 0.0, 1.0) * smoothstep(0.004, 0.03, -v.y) * max(smoothstep(near, near * 1.6, far), smoothstep(0.94, 0.68, -dot(dir, INV_VIEW_MATRIX[2].xyz))); }
