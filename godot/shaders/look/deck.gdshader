shader_type spatial;
// THE CLOUDS BELOW the head of a giant, with thickness: a sheet at the height of the highest tower; from there every ray goes down through the field of heights (shade.gdshaderinc). Above the clouds it takes long steps, as long as the
// clouds can not reach it; inside it takes short ones and gathers light. game/Look/Deck.cs says how high they stand: they grow with the eye, a few hundred metres first, 9 km from space.
render_mode unshaded, blend_mix, cull_disabled, depth_draw_never, shadows_disabled;
#include "shade.gdshaderinc"
#include "ball.gdshaderinc"
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest, repeat_disable;
uniform vec2 drift = vec2(0.0); uniform float thick = 600.0; uniform int steps = 24; uniform float fine = 1.0; uniform float amount = 0.0; uniform float near = 20.0; /* metres to the hero: no cloud comes between */ uniform float reach = 1e5; // metres to the horizon
uniform vec3 lit = vec3(2.0); uniform vec3 shade = vec3(0.4); uniform vec3 air = vec3(0.6); uniform vec3 sun = vec3(0.0, 1.0, 0.0);
varying vec3 wp;
void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	/* its rings lie a sixth of their distance apart: on the ball a straight piece between two of them sinks up to 60 km, below the sea, and from far off only dashed circles were left of the clouds */
	float a = min(distance(wp.xz, look_ball.xy) * look_ball.z, 3.1415), up = look_ball.z <= 0.0 ? 0.0 : (1.06 * (1.0 - cos(0.0885 * a)) + 0.0012 * sin(a)) / look_ball.z * smoothstep(4.0e5, 2.0e6, CAMERA_POSITION_WORLD.y); VERTEX.y += up / max(length(MODEL_MATRIX[1].xyz), 1e-6); VERTEX = bend(VERTEX, MODEL_MATRIX); }
/* top of the cloud over its base, in shares of thick */
float top(vec2 p, float lod, out float t) { vec2 f = cloud_field(p - drift, lod); t = f.x; return f.x * (0.34 + 0.24 * f.x + 0.42 * f.y * f.x); }
void fragment() {
	vec3 dir = normalize(mat3(INV_VIEW_MATRIX) * VERTEX), v = ball_turn(dir, wp, -1.0); float down = max(-v.y, 0.012), far = length(VERTEX), z = max(textureLod(depth_tex, SCREEN_UV, 0.0).r, 1e-6); vec4 b = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, z, 1.0); float room = length(b.xyz / b.w) - far;
	if (room <= 0.0) discard; vec2 fw = fwidth(wp.xz); float px = min(max(fw.x, fw.y), 12.0 * min(fw.x, fw.y) + 1.0), lod = clamp(log2(max(max(1.0, px / 6.0), thick / 95.0)), 0.0, 14.0); /* the widest patterns are read some levels finer: with less than 14 they broke into points from 2000 km up */   // the higher they stand, the wider the lumps, or they become needles
	vec3 dim = mix(shade, vec3(dot(shade, vec3(0.3, 0.6, 0.1))), 0.45); float soft = 0.17, least = fine * thick * 0.05 / max(down, 0.16), s = least * fract(52.9829189 * fract(dot(floor(FRAGCOORD.xy), vec2(0.06711056, 0.00583715))) + TIME * 37.0) * 0.85 /* spread less, the steps showed as rows of lines along every edge */, T = 1.0, hit = 0.0, t, full = 0.0, space = max(look_wide - 1.0, 0.0); vec3 c = vec3(0.0); vec2 to = sun.xz / max(sun.y, 0.22); float puffy = steps < 16 /* Low */ ? 0.0 : 0.75 * (1.0 - smoothstep(0.3, 1.0, look_wide));
	for (int i = 0; i < steps; i++) {
		float h = 1.0 - s * down / thick; if (h < 0.0 || s > room || T < 0.04) break; vec2 p = wp.xz + v.xz * s; float hi = top(p, lod, t), gap = h - hi, st = max(least * mix(0.35, 1.0, smoothstep(0.05, 0.5, t)) /* short steps where a cloud is thin, or its edge breaks into streaks */, (gap - soft) * thick / (down + 0.55));
		full = max(full, t); if (gap < 0.45 && t > 0.0 && puffy > 0.02) { /* lumps that change with the height, or a cloud is a curtain hanging straight down */ float lump = textureLod(look_clouds, (p - drift + vec2(0.8, -0.6) * h * thick) / 2400.0 + 0.6, lod + 1.3).g - 0.5; gap += puffy * (0.95 * lump + 0.05) * smoothstep(0.0, 0.25, t); st = max(least * 0.5, min(st, (gap - soft) * thick / (down + 0.55) + least)); } if (gap < soft && t > 0.0) {
			float q = smoothstep(soft, -soft * 1.6, gap) * smoothstep(0.0, 0.48, t), a = 1.0 - exp(-q * st / thick * 22.0), u, w1 = top(p + to * thick * 0.08, lod, u) - h - 0.08, w2 = top(p + to * thick * 0.24, lod + 0.7, u) - h - 0.24;
			float light = exp(-9.0 * max(w1 + 0.08, 0.0) - 9.0 * max(w2 + 0.10, 0.0)) * mix(0.45, 1.0, smoothstep(-0.30, 0.10, gap)), up = clamp(h / max(hi, 0.05), 0.0, 1.0);
			c += T * a * (dim * mix(0.26, 0.72, up) + lit * 0.62 * light) /* a side in the sun and one in the shade: at 0.42 both were the same grey */; hit += T * a * s; T *= 1.0 - a; }
		s += st; }
	float al = 1.0 - T; if (al < 0.004) discard; c /= al; hit /= al; float grand = max(space, mix(0.45, 0.6, min(look_wide, 1.0))) /* some of it from the first cloud on: with few steps (Low) they ended in flat flakes with a hard edge */; { /* from space a cloud is thin at its edge and full of folds, not one white */
		vec2 g = (wp.xz - drift) / 6000.0; float l1 = textureLod(look_clouds, g * 0.13 + 0.4, max(lod - 2.9, 0.0)).g, l2 = textureLod(look_clouds, g * 0.047, max(lod - 4.4, 0.0)).r; al *= mix(1.0, smoothstep(0.0, 0.95, full + 0.45 * (l1 - 0.5)), grand); c *= mix(vec3(1.0), mix(vec3(0.42, 0.47, 0.56), vec3(1.10), clamp(0.15 + 0.75 * l1 + 0.45 * (l2 - 0.5) + 0.35 * (full - 0.5), 0.0, 1.0)), grand); } if (space > 0.0) { float day = smoothstep(-0.12, 0.22, dot(ball_turn(vec3(0.0, 1.0, 0.0), wp, 1.0), sun)); c *= mix(vec3(1.0), mix(vec3(0.030, 0.038, 0.060), vec3(1.0), day), space); }   // the night side of the ball
	float way = far + hit, veil = 1.0 - exp(-pow(way / (reach * 0.75), 1.6)); ALBEDO = mix(c, air, veil);
	ALPHA = al * amount * (1.0 - 0.55 * veil) * smoothstep(0.0, 0.03, -v.y) * max(smoothstep(near, near * 1.6, way), smoothstep(0.94, 0.68, -dot(dir, INV_VIEW_MATRIX[2].xyz))); }
