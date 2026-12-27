shader_type spatial;
render_mode cull_disabled, depth_draw_always, specular_schlick_ggx;
// The sea. Large waves and breakers move the mesh (the same sums as core/Sea/Sea.cs), ripples and foam come from two tiles made at the start (game/Sea/SeaTiles.cs).
uniform sampler2DArray film_a : filter_linear_mipmap_anisotropic, repeat_enable;   // the fine waves of a real wind sea, a film (game/Sea/SeaSpectrum.cs): slope x, slope z, foam left by the folding, height
uniform sampler2DArray film_b : filter_linear_mipmap_anisotropic, repeat_enable;
uniform bool spectrum = true;   // false: the tiles that were here before, for comparison
uniform bool film_rich = true;   // false on Low: a third of the reads
vec4 film(sampler2DArray t, vec2 uv, float turn) { float f = fract(turn) * 64.0, i = floor(f); vec4 c = texture(t, vec3(uv, i)); if (film_rich) c = mix(c, texture(t, vec3(uv, mod(i + 1.0, 64.0))), f - i); return vec4((c.xy - 0.5) * 2.0, c.z, c.w - 0.5); }
uniform sampler2D ripples : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D foam_tile : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D screen_tex : hint_screen_texture, filter_linear_mipmap, repeat_disable;
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest, repeat_disable;
uniform bool eye_wet = false;   // the lens is under water (or as good as): only then the surface is seen from below
uniform vec4 body = vec4(0.0, 0.0, 1.0, 0.0);   // x, z, radius, how deep it lies 0..1
uniform sampler2D wake : filter_linear, repeat_enable;   // churned water behind every body that swims (game/Sea/SeaWake.cs)
uniform vec3 wake_at = vec3(0.0, 0.0, 1.0);   // middle x, z and side of the square it covers
uniform vec3 body_go = vec3(0.0, 1.0, 0.0);   // where it heads, how fast
#include "waves.gdshaderinc"
#include "under.gdshaderinc"
#include "../look/shade.gdshaderinc"
#include "../look/ball.gdshaderinc"
#include "../look/banks.gdshaderinc"
varying vec3 wp;
varying vec4 shore;   // metres off, phase, crest 0..1, lean
// Bodies that fell into the water or leapt out of it: x, z, radius, second of it (radius 0: none). First a hole, then the water that closes over it stands up, and rings run out.
uniform vec4 plunge[4]; uniform vec4 plunge_high = vec4(1.0);   /* how high and deep in metres each of them may go */
uniform bool plunged = false;
// PATTERNS THAT GROW WITH THE HERO. Never a place of the world divided by his radius: the point that stays where it is would be the middle of the world, kilometres off, and while he grows the whole sea rushes past him. So there are fixed sizes, each twice the one before,
// that never move, and one is faded into the next (core/Sea/Grain.cs). x: the size in metres, y: how far it has gone over to the one twice as large. q: place / grain.x times a number; add: what drifts with the time.
uniform vec2 grain = vec2(1.0, 0.0);
vec3 grown(sampler2D t, vec2 q, vec2 add) { vec3 a = texture(t, q + add).xyz; if (grain.y <= 0.0) return a; return mix(a, texture(t, 0.5 * q + add).xyz, grain.y); }
/* the same for the tile of ripples: two mixed are paler than one, so what lies off the middle is lifted again */
vec3 ripple(vec2 q, vec2 add) { return clamp(0.5 + (grown(ripples, q, add) - 0.5) / sqrt(grain.y * grain.y + (1.0 - grain.y) * (1.0 - grain.y)), 0.0, 1.0); }
vec2 hole(vec2 p) {   // x height, y how white
	vec2 o = vec2(0.0); if (plunged) for (int i = 0; i < 4; i++) { vec4 k = plunge[i]; if (k.z <= 0.0) continue; float t = (time - k.w) / min(sqrt(k.z / 2.4), 2.0) /* a giant falls faster than a stone would: his hole is closed after 3 seconds, not after 30 */, r = length(p - k.xy) / k.z; if (t < 0.0 || t > 14.0 || r > 12.0) continue;
		float open = smoothstep(0.0, 0.5, t) * (1.0 - smoothstep(0.7, 1.7, t)), jet = smoothstep(1.4, 2.1, t) * (1.0 - smoothstep(2.3, 3.4, t)), front = 0.9 + 0.95 * t, lip = 0.30 * exp(-2.5 * (r - 1.25) * (r - 1.25)) * open, x = r - front, fade = exp(-0.30 * t) * smoothstep(0.3, 1.2, t) / sqrt(max(r, 0.6));
		o.x += plunge_high[i] * (-0.75 * open * exp(-1.6 * r * r) + lip + 0.55 * jet * exp(-5.0 * r * r) + 0.26 * fade * cos(3.6 * x) * exp(-0.55 * x * x)); o.y = max(o.y, max(0.95 * smoothstep(1.7, 1.0, r) * smoothstep(0.1, 0.5, t) * exp(-0.28 * t), 0.75 * fade * exp(-5.0 * (x + 0.1) * (x + 0.1)))); }
	return o; }
// Something huge comes up from below: before it breaks through, the water over it stands up as a smooth dome, then runs off to all sides. x, z, radius of the body, how high 0..1 (game/Sea/SeaView.cs).
uniform vec4 rise = vec4(0.0, 0.0, 1.0, 0.0);
uniform vec3 rise_go = vec3(0.0);   // where the hill of water is pushed to (x, z; 0: it only comes up) and how far it has come, in its own sizes
/* place on it, in its own sizes: x ahead, y to the side */
vec2 on_rise(vec2 p) { vec2 q = (p - rise.xy) / rise.z; return dot(rise_go.xy, rise_go.xy) > 0.5 ? vec2(dot(q, rise_go.xy), q.y * rise_go.x - q.x * rise_go.y) : q; }
float dome(vec2 p) {
	if (rise.w <= 0.0) return 0.0; vec2 q = on_rise(p); if (dot(q, q) > 36.0) return 0.0; float r2 = dot(q, q);
	if (dot(rise_go.xy, rise_go.xy) > 0.5) { q.x *= q.x > 0.0 ? 1.15 : 0.42; q.y *= 0.72; return rise.z * rise.w * 0.85 * (exp(-0.9 * dot(q, q)) - 0.16 * exp(-2.0 * (q.x - 1.9) * (q.x - 1.9) - 0.5 * q.y * q.y)); }   // pushed: steep before, long behind, a hollow in front of it
	return rise.z * rise.w * (0.85 * exp(-0.75 * r2) - 0.10 * exp(-1.6 * (sqrt(r2) - 2.3) * (sqrt(r2) - 2.3))); }
// Whoever swims: x, z, radius, how hard it pushes 0..1; and the way it goes (game/Sea/SeaView.cs, Hulls). A hill before the breast, a hollow along the flanks, two crests that run off to the sides, and the swell that follows.
uniform float mesh_fine = 1.0;   // how much farther the fine rings of the mesh reach under a giant (SeaView.Rings)
uniform vec4 hulls[3]; uniform vec4 hulls_go[3]; uniform int hulls_n = 0;
float sq(float x) { return x * x; }
vec2 hull(vec2 p) {   // x height, y where it breaks
	vec2 o = vec2(0.0); for (int i = 0; i < hulls_n; i++) { vec4 k = hulls[i]; vec2 q = (p - k.xy) / k.z; if (dot(q, q) > 170.0) continue; vec2 g = hulls_go[i].xy; float a = dot(q, g), s = abs(q.x * g.y - q.y * g.x), d = max(0.0, 1.35 - a), line = 0.42 + 0.40 * d, w = 0.20 + 0.055 * d;
		float front = exp(-sq((a - 1.45) / (a > 1.45 ? 0.34 : 0.55)) - sq(s / 0.72)), arms = smoothstep(0.0, 0.5, d) * exp(-sq((s - line) / w)) * exp(-d / 5.5), sink = exp(-sq((a + 0.7) / 1.5) - sq(s / 0.6)), swell = smoothstep(2.6, 4.5, d) * cos(1.9 * (d - 4.2)) * exp(-d / 5.0) * exp(-sq(s / (0.5 + 0.30 * d)));
		o.x += k.z * k.w * (0.34 * front + 0.24 * arms - 0.13 * sink + 0.12 * swell); o.y = max(o.y, k.w * max(front * smoothstep(1.2, 1.55, a), 0.66 * arms * smoothstep(2.8, 0.4, d) * smoothstep(line - 0.5 * w, line, s) /* the crests break only near the breast, and in tufts */)); }
	return o; }
void vertex() {
	vec2 p = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz; float away = length(p - CAMERA_POSITION_WORLD.xz), cell = away * (away < 90.0 * mesh_fine ? 0.014 : 0.05), e = 0.10 + 0.012 * away; vec4 a, b;
	vec3 o = surface(p, cell, a), u = surface(p + vec2(e, 0.0), cell, b), v = surface(p + vec2(0.0, e), cell, b);
	if (rise.w > 0.0) { o.y += dome(o.xz); u.y += dome(u.xz); v.y += dome(v.xz); }
	if (hulls_n > 0) { o.y += hull(o.xz).x; u.y += hull(u.xz).x; v.y += hull(v.xz).x; }
	if (plunged) { o.y += hole(o.xz).x; u.y += hole(u.xz).x; v.y += hole(v.xz).x; }
	if (look_ball.w > 0.5) o.y -= 0.02 * max(0.0, distance(p, look_ball.xy) - 126000.0);   /* from high up the smooth sea of the look lane lies there (game/Look/FarSea.cs); two at one height tore each other to rings */
	wp = o; shore = vec4(p.x, a.y, p.y, a.w); NORMAL = normalize(cross(v - o, u - o)); VERTEX = (inverse(MODEL_MATRIX) * vec4(ball(o), 1.0)).xyz; }   // wp stays on the flat world: waves, foam and coast go by it
vec3 behind(vec2 uv, mat4 inv) { float z = max(textureLod(depth_tex, uv, 0.0).r, 1e-6); /* the sky is far, not nowhere */ vec4 v = inv * vec4(uv * 2.0 - 1.0, z, 1.0); return v.xyz / v.w; }
// What the water mirrors of the shore, the houses and the monsters: the bent ray is followed through the picture. xyz colour, w how sure. Steps come from the graphics level (Look/Quality.cs), 0 = the sky alone.
uniform int mirror_steps = 0;
vec4 shore_mirror(vec3 from, vec3 dir, float t0, float reach, float dice, mat4 view, mat4 proj, mat4 inv) {
	float k = pow(reach / t0, 1.0 / float(mirror_steps)), t = t0 * mix(1.0, k, dice), was = 0.0;
	for (int i = 0; i < mirror_steps; i++) {
		vec3 v = (view * vec4(from + dir * t, 1.0)).xyz; vec4 c = proj * vec4(v, 1.0); if (c.w <= 0.0) break; vec2 uv = c.xy / c.w * 0.5 + 0.5; if (uv.x < 0.0 || uv.x > 1.0 || uv.y < 0.0 || uv.y > 1.0) break;
		float gap = behind(uv, inv).z - v.z; if (gap > 0.0 && gap < 1.5 * (t - was) + 0.02 * -v.z + 0.2) {
			float a = was, b = t; for (int j = 0; j < 5; j++) { float m = 0.5 * (a + b); vec3 q = (view * vec4(from + dir * m, 1.0)).xyz; vec4 d = proj * vec4(q, 1.0); vec2 u = d.xy / d.w * 0.5 + 0.5; if (behind(u, inv).z > q.z) { b = m; uv = u; } else a = m; }
			vec2 rim = smoothstep(vec2(0.0), vec2(0.08, 0.05), uv) * smoothstep(vec2(0.0), vec2(0.08, 0.05), 1.0 - uv); return vec4(textureLod(screen_tex, uv, 1.0).rgb, rim.x * rim.y); }
		was = t; t *= k; }
	return vec4(0.0); }
// The lace of foam, never finer than the picture can show: from high up its larger folds are seen. With one size it melted into grey there and every fleck of foam had a hard, full outline.
vec3 lace(vec2 q, float grow) { float o = floor(grow), k = exp2(-o); vec2 x = dFdx(q) * k, y = dFdy(q) * k; return mix(textureGrad(foam_tile, q * k, x, y).xyz, textureGrad(foam_tile, q * k * 0.5 + 0.37, x * 0.5, y * 0.5).xyz, grow - o); }
void fragment() {
	vec2 p = shore.xz; float far = length(VERTEX), s = off_shore(p); vec3 N = normalize((INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz); if (N.y < 0.0) N = -N;
	vec2 w = vec2(0.76, 0.65); vec3 r1 = texture(ripples, p / 23.0 - w * time * 0.055).xyz, r2 = texture(ripples, mat2(vec2(0.8, 0.6), vec2(-0.6, 0.8)) * p / 6.1 - w.yx * time * 0.12).xyz, r3 = texture(ripples, mat2(vec2(0.28, -0.96), vec2(0.96, 0.28)) * p / 71.0 - w * time * 0.022).xyz;
	r1 = mix(vec3(0.5), r1, exp(-far * 0.0035)); r2 = mix(vec3(0.5), r2, exp(-far * 0.012)); vec3 r4 = texture(ripples, mat2(vec2(0.6, 0.8), vec2(-0.8, 0.6)) * p / 389.0 - w * time * 0.008).xyz;   // each size of ripple goes before its tile can be made out
	float calm = mix(0.32, 1.0, smoothstep(0.0, 45.0, s)), gust = 0.65 + 0.7 * r3.z; vec2 sl = ((r1.xy - 0.5) * 0.55 + (r2.xy - 0.5) * 0.42 + (r3.xy - 0.5) * 0.45 * exp(-far * 0.0012) + (r4.xy - 0.5) * 0.3) * calm * (1.0 + 0.5 * gale) * gust * (0.6 + 0.8 * r4.z); float flat_far = exp(-far * 0.0006);
	vec2 px2 = vec2(length(dFdx(p)), length(dFdy(p))); float px1 = max(1e-4, sqrt(px2.x * px2.y)), dull = 0.0, folded = 0.0, tops = 0.0; if (spectrum) {   // two films, the wide one a second time 2.7 times larger, turned, and slower by the root of that, as waves are
		const mat2 T = mat2(vec2(0.891, 0.454), vec2(-0.454, 0.891)); vec4 a = film(film_a, p / 37.0, time / 9.0), b = film(film_b, T * p / 7.3 + 0.37, time / 4.0), c = film_rich ? film(film_a, T * p / 99.9 + 0.19, time / 14.8) : vec4(0.0); b.xy = b.xy * T; c.xy = c.xy * T;
		float puff = (0.55 + 0.9 * r3.z) * (0.6 + 0.8 * r4.z) * calm * (1.0 + 0.6 * gale); if (film_rich) { const mat2 K = mat2(vec2(-0.515, 0.857), vec2(-0.857, -0.515)); vec4 d = film(film_b, K * p / 1.37 + 0.61, time / 1.73); b.xy += 1.0 * (d.xy * K) * smoothstep(0.045, 0.012, px1); }   /* the hand-long waves near the lens: they break the mirrored light into glitter */
		dull = 0.20 * smoothstep(0.12, 0.015, px1);   /* near the lens the slopes too small to draw widen the mirror (the thought of LEAN mapping, Olano and Baker 2010), else each facet showed either sky or depth, in patches cut with scissors; full measure would be 0.37, but the engine's blurred sky holds the dark below the horizon too */
		sl = (a.xy + b.xy * exp(-far * 0.012) + 0.75 * c.xy) * puff + ((r3.xy - 0.5) * 0.30 * exp(-far * 0.0012) + (r4.xy - 0.5) * 0.22) * calm; folded = max(a.z, 0.85 * c.z) * mix(0.75, 1.15, gale) * (0.55 + 0.9 * r3.z); tops = a.w + c.w; }
	N = normalize(N + vec3(-sl.x, 0.0, -sl.y) * mix(0.45, 1.0, flat_far));
	if (hulls_n > 0 && hulls[0].z > 12.0 && distance(p, hulls[0].xy) < 14.0 * hulls[0].z) { float R = hulls[0].z, e = 0.05 * R, h0 = hull(p).x; N = normalize(N + 0.85 * smoothstep(12.0, 60.0, R) * vec3(h0 - hull(p + vec2(e, 0.0)).x, 0.0, h0 - hull(p + vec2(0.0, e)).x) / e); }   // the crests of a giant are drawn by their light too
	{ float R = body.z, k = smoothstep(30.0, 200.0, R) * exp(-far / (90.0 * R)); if (k > 0.01) { vec2 g = p / grain.x, a = ripple(g / 1.9, w * time * 0.006).xy - 0.5, b = ripple(mat2(vec2(0.6, 0.8), vec2(-0.8, 0.6)) * g / 0.62, -w * time * 0.012).xy - 0.5; N = normalize(N - k * vec3(0.34 * a.x + 0.26 * b.x, 0.0, 0.34 * a.y + 0.26 * b.y)); } }   // round a giant a swell of his own measure, or he swims in a smooth pond
	vec3 face = cross(dFdx(wp), dFdy(wp)); if (face.y < 0.0) face = -face;   // the wave itself says which side one sees: its ripples, asked at a flat angle, said now this, now that, in patches with hard edges
	if (eye_wet && dot(CAMERA_POSITION_WORLD - wp, face) < 0.0) {   // seen from below (under.gdshaderinc)
		vec3 eye = CAMERA_POSITION_WORLD, v = normalize(wp - eye); vec3 r5 = texture(ripples, mat2(vec2(0.5, 0.866), vec2(-0.866, 0.5)) * p / 2.3 + w * time * 0.16).xyz, r6 = texture(ripples, p.yx / 0.83 - w * time * 0.31).xyz; vec2 fine = ((r2.xy - 0.5) * 1.1 + (r1.xy - 0.5) * 0.7) * exp(-far * 0.03) + (r5.xy - 0.5) * 0.75 * exp(-far * 0.07) + (r6.xy - 0.5) * 0.45 * exp(-far * 0.2) /* right over the lens the large ones alone leave smooth patches */; vec3 n = normalize(N + vec3(-fine.x, 0.0, -fine.y)), go = refract(v, -n, 1.33);
		float win = water_window(v, n); vec4 at = PROJECTION_MATRIX * VIEW_MATRIX * vec4(eye + go * 4000.0, 1.0); vec2 look = at.w > 0.0 ? clamp(at.xy / at.w * 0.5 + 0.5, 0.002, 0.998) : SCREEN_UV;
		vec3 above = textureLod(screen_tex, look, 2.0).rgb, deepc = water_mirror(v, n, max(0.0, wp.y - eye.y), eye); deepc = mix(deepc, max(deepc, sea_tint.rgb * 1.25 + vec3(0.05, 0.045, 0.03) * (0.3 + sea_sun.w)), 0.75 * smoothstep(60.0, 8.0, s));   /* in the shallows it mirrors the bright sand */ float white = shore_foam(s, shore.y, along(p), shore.w, 1.0); float pat0 = texture(foam_tile, p / 5.3).x;
		ALBEDO = vec3(0.0); SPECULAR = 0.0; ROUGHNESS = 1.0; EMISSION = mix(mix(deepc, above * vec3(0.86, 0.97, 0.98), win), mix(deepc, sea_tint.rgb * 2.2 + 0.12 * sea_sun.w, 0.6), 0.7 * smoothstep(0.9 - white, 1.5 - 0.72 * white, pat0) * smoothstep(0.0, 0.12, white)); }
	else {
	vec3 at = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).xyz, Vw = ball_turn(normalize(CAMERA_POSITION_WORLD - at), wp, -1.0);   /* seen from the flat world; NORMAL turns with the ball at the end */
	 N = normalize(N + Vw * max(0.0, 0.06 - dot(N, Vw)) * 1.2); vec3 R = reflect(-Vw, N); R.y = 0.5 * (R.y + sqrt(R.y * R.y + 0.03)); N = normalize(Vw + normalize(R));   // a facet that turns away from the eye is hidden by the one before it: what is seen there mirrors the sky low down
	float melt = smoothstep(25.0, 700.0, far) * 0.88; vec3 Ns = N; N = normalize(mix(N, normalize(vec3(N.x * 0.35, 1.0, N.z * 0.35)), melt)); float nv = max(dot(normalize(mix(Ns, vec3(0.0, 1.0, 0.0), 0.6 + 0.3 * melt)), Vw), 0.02);   // far off a pixel holds many slopes: what one facet did there becomes roughness
	// the water between the eye and what lies behind it; the bent look first, the straight one if that would show something in front
	vec3 bed = behind(SCREEN_UV, INV_PROJECTION_MATRIX); float thick = max(0.0, VERTEX.z - bed.z); vec2 uv = SCREEN_UV + (VIEW_MATRIX * vec4(N.x, 0.0, N.z, 0.0)).xy * vec2(1.0, -1.0) * 0.06 * clamp(thick, 0.0, 1.5) / max(1.0, far * 0.12);
	vec3 bed2 = behind(uv, INV_PROJECTION_MATRIX); if (bed2.z > VERTEX.z) { uv = SCREEN_UV; bed2 = bed; } float path = length(bed2 - VERTEX), under_it = at.y - (INV_VIEW_MATRIX * vec4(bed, 1.0)).y, deep = max(under_it, 0.25 * path * smoothstep(0.05, -0.05, under_it)), under2 = at.y - (INV_VIEW_MATRIX * vec4(bed2, 1.0)).y, deep2 = max(under2, 0.25 * path * smoothstep(0.05, -0.05, under2));   // seen from low down a wave has the sky or the land behind it, higher than itself: then its thickness counts, or it would be glass
	vec3 keep = exp(-path * vec3(mix(0.42, 1.1, smoothstep(20.0, 80.0, s)) /* out at sea a body just under the surface is green, no brown blot */, 0.085, 0.07) - 0.06 * path * smoothstep(40.0, 4.0, s));   // red goes first; stirred sand near the beach
	vec3 murk = mix(vec3(0.004, 0.030, 0.045), vec3(0.030, 0.120, 0.115), exp(-deep2 * 0.22) * smoothstep(300.0, 110.0, s)) /* a body just under the surface out at sea is no sand bank: there it lit up as a pale green patch */;   // the depth at the bent look: with the straight one a body under water showed twice
	// foam: born where the wave falls, left behind it, eaten up from its thin places
	float fo = shore_foam(s, shore.y, along(p), shore.w, deep);
	float px = length(fwidth(p)), sea_only = smoothstep(60.0, 120.0, s), sharp = mix(0.215, 0.135, gale) /* passed by under 1 % of a fair sea, a tenth of a storm */, torn = 0.10 * (r1.z - 0.5) + 0.10 * (r2.z - 0.5) * exp(-far * 0.01) + 0.05 * (r3.z - 0.5) + 0.10 * (texture(foam_tile, p / 31.0).x - 0.5);   // a crest breaks where waves crowd together, in a ragged strip; behind it the foam thins out into lace
	vec2 fold = sea_only > 0.0 ? crowd(p, px) : vec2(0.0); float few = 1.0 - 0.97 * smoothstep(40.0, 220.0, body.z) * (1.0 - smoothstep(0.52, 0.70, texture(ripples, p / 2600.0 + 0.1).z)) * (1.0 - gale);   /* beside a giant the whitecaps of the wind come in fields, or they lay over the whole sea like confetti */ fo = max(fo, few * sea_only * max(mix(0.95, 0.8, smoothstep(30.0, 220.0, far)) * smoothstep(sharp, sharp + 0.17, fold.x + torn), 0.52 * smoothstep(sharp - 0.03, sharp + 0.09, fold.y + torn)));
	if (spectrum) fo = max(fo, few * sea_only * 0.75 * smoothstep(0.36, 0.66, folded + 0.4 * torn) * exp(-far * 0.004));   // small crests that fold over, and what they leave
	if (gale > 0.0) { vec2 along = vec2(dot(p, w), dot(p, vec2(-w.y, w.x))); float str = texture(foam_tile, vec2(along.x / 95.0, along.y / 9.0)).x; fo = max(fo, gale * 0.62 * smoothstep(0.35, 0.75, texture(foam_tile, along / vec2(260.0, 73.0) + 0.21).x + 0.5 * (r3.z - 0.5)) * smoothstep(0.22, 0.6, str) * (0.7 + 0.6 * r4.z) * smoothstep(60.0, 120.0, s) * exp(-far * 0.0012)); }   // foam drawn out in streaks down the wind
	float ch = 0.0;   // churned by a body: thick and white where it is fresh, milky and thin where it is old; drawn by its own hand further down, a lace of lines lay over it like a net
	if (body.w > 0.0) { vec2 g = (p - body.xy) / body.z, h = body_go.xy; float along = dot(g, h), side = abs(g.x * h.y - g.y * h.x), pace = smoothstep(0.0, 0.45, body_go.z / sqrt(9.81 * body.z));
		float rim = length(vec2(side / 0.62, (along + 0.35) / 1.5)), ring = smoothstep(1.4, 1.05, rim) * smoothstep(0.72, 1.0, rim) * (0.4 + 0.4 * pace); vec2 rq = p / grain.x; ring *= smoothstep(0.30, 0.62, 0.6 * ripple(rq * 0.9, vec2(time * 0.03)).z + 0.4 * ripple(rq.yx * 2.3, vec2(-time * 0.05)).z);   /* broken, or it is a line drawn round him */
		ch = max(ch, 0.9 * body.w * ring); }
	if (hulls_n > 1 || hulls_n > 0 && distance(p, hulls[0].xy) < 7.0 * hulls[0].z) { vec2 b = hull(p); vec2 q = p / grain.x; ch = max(ch, 0.95 * smoothstep(0.02, 0.28, b.y) /* only where there is a wave: the noise alone passed the bar and strewed flecks over the whole sea */ * smoothstep(0.42 - 0.20 * smoothstep(40.0, 150.0, hulls[0].z), 0.95 - 0.25 * smoothstep(40.0, 150.0, hulls[0].z), b.y + 0.95 * (ripple(q * 0.7, vec2(-time * 0.04)).z - 0.5) + 0.6 * (ripple(q.yx * 2.1, vec2(time * 0.06)).z - 0.5))); }
	/* a giant stands in the sea (look lane): white water wherever a leg cuts the surface, measured by how little water lies before what is behind it; so it fits every monster and pose. Its grain grows with the giant. */
	float big = smoothstep(40.0, 220.0, body.z), by = length(p - body.xy) / max(body.z, 1.0), girdle = 0.0, gloom = 0.0; if (big > 0.0 && by < 2.6) {
		float R = body.z; vec3 bw = (INV_VIEW_MATRIX * vec4(bed, 1.0)).xyz, bn = normalize(cross(dFdx(bw), dFdy(bw)) + vec3(0.0, 1e-12, 0.0)); float leg = smoothstep(0.92, 0.70, abs(bn.y)) /* the flat shelf of an island is no leg */, thin = max(0.0, VERTEX.z - bed.z) / R, reach = smoothstep(2.6, 1.7, by) * smoothstep(80.0, 200.0, s); vec3 l1 = grown(foam_tile, p / (grain.x * 0.21), vec2(time * 0.012, 0.0)), l2 = grown(foam_tile, p.yx / (grain.x * 0.47), vec2(0.0, -time * 0.02)); float pat = 0.6 * l1.x + 0.4 * l2.x, beat = 0.5 + 0.5 * sin(time * 0.7 - by * 9.0);
		girdle = big * reach * max(leg * smoothstep(1.3, 1.05, by) * smoothstep(0.16, 0.0, thin + 0.10 * (0.5 - pat)), 0.42 * smoothstep(0.40, 0.72, pat + 0.12 * beat + 0.5 * (ripple(p / (grain.x * 1.3), vec2(time * 0.004)).z - 0.5)) * smoothstep(1.5, 0.35, by)); gloom = big * reach * smoothstep(1.7, 0.4, by); }
	if (rise.w > 0.0) { vec2 q = on_rise(p); float r = length(q); if (r < 4.5) {   // the hill itself is dark clear water; white only where it breaks, drawn out by the flow and left behind in the water, never a net over it
		bool go = dot(rise_go.xy, rise_go.xy) > 0.5; vec2 way = vec2(q.y, q.x + rise_go.z), bent = way + 0.55 * (vec2(texture(ripples, way * 0.31).z, texture(ripples, way.yx * 0.27 + 0.5).z) - 0.5), k = go ? vec2(bent.x * 0.62, bent.y * 0.30) : vec2(atan(q.y, q.x) * 1.9, r * 0.22 - time * 0.5 / sqrt(rise.z));
		float n = 0.42 * texture(ripples, k).z + 0.33 * texture(ripples, k * vec2(2.7, 2.1) + 0.4).z + 0.25 * texture(ripples, k * vec2(6.9, 5.3) + 0.7).z, where = go ? max(smoothstep(0.40, 0.95, q.x) * smoothstep(1.75, 1.15, q.x) * smoothstep(1.7, 0.5, abs(q.y)), 0.55 * smoothstep(0.35, 0.0, abs(abs(q.y) - 0.95 - 0.16 * max(0.0, 0.6 - q.x))) * smoothstep(1.0, 0.2, q.x) * smoothstep(-4.3, -1.0, q.x)) : 0.7 * smoothstep(0.8, 1.3, r) * smoothstep(2.3, 1.5, r);
		ch = max(ch, 0.8 * smoothstep(0.15, 0.55, rise.w) * where * smoothstep(0.36, 0.74, n + 0.09 * where)); } }
	if (plunged) ch = max(ch, 0.9 * hole(p).y);
	vec2 wq = abs(p - wake_at.xy) / wake_at.z; if (max(wq.x, wq.y) < 0.49) { float R = max(body.z, 0.4); vec2 g = p / grain.x, bent = p + R * (0.95 * (vec2(ripple(g / 2.3, vec2(0.0)).z, ripple(g.yx / 2.3, vec2(0.4)).z) - 0.5) + 0.35 * (vec2(ripple(g / 0.6, vec2(0.0)).z, ripple(g.yx / 0.6, vec2(0.7)).z) - 0.5)); /* the churned lane frays out at its edges */ vec2 uw = bent / wake_at.z, tw = vec2(0.6 / 256.0); vec2 k = 0.25 * (texture(wake, uw + tw).rg + texture(wake, uw - tw).rg + texture(wake, uw + vec2(tw.x, -tw.y)).rg + texture(wake, uw - vec2(tw.x, -tw.y)).rg);   /* one square of it is 57 m for a giant: read once, its grid was seen */ ch = max(ch, max(k.x, 0.8 * k.y) * smoothstep(0.49, 0.42, max(wq.x, wq.y))); }
	vec2 drift = p + vec2(0.35 * sin(time * 0.7 + p.y * 0.4), 0.35 * cos(time * 0.6 + p.x * 0.4)); float grow = max(0.0, log2(max(px, 1e-4) * 9.0)); vec3 t1 = lace(drift / 5.3, grow), t2 = lace(drift.yx / 1.7 + 0.3, grow); float pat = 0.62 * t1.x + 0.38 * t2.x, foam = max(smoothstep(1.0 - fo, 1.22 - 0.72 * fo, pat) * smoothstep(0.0, 0.12, fo), girdle), milk = 0.0;
	if (big > 0.0 && by < 40.0) { vec2 q = p / grain.x; float cap = 0.5 * ripple(q * vec2(9.0, 23.0), w * time * 0.01).z + 0.5 * ripple(q.yx * 31.0, vec2(0.2)).z, crowd_ = smoothstep(0.58, 0.72, 0.6 * ripple(q * 0.23, vec2(0.3)).z + 0.4 * ripple(q.yx * 0.61, vec2(0.0)).z); ch = max(ch, 0.28 * big * crowd_ * smoothstep(0.64, 0.82, cap) * smoothstep(30.0, 8.0, by)); }   // small crests that break all round: they are what tells how large he is
	/* the collar: wherever something that is not the bed stands close behind the surface (a neck, a tail, a hand, a hull), the water breaks against it. Seen from how little water lies before it, so it fits every body and pose */
	if (body.z > 0.0 && by < 9.0 && s > 1.5 && bed.z < VERTEX.z) { float R = body.z, thin = (VERTEX.z - bed.z) / R, floor_ = under_it / max(R, 0.2); float near = smoothstep(mix(0.30, 0.13, big), 0.0, thin + mix(0.22, 0.16, big) * (ripple(p / (0.5 * grain.x), vec2(time * 0.05)).z - 0.5)) * smoothstep(0.55, 0.12, floor_) * smoothstep(9.0, 6.0, by) * max(smoothstep(6.0, 30.0, s), smoothstep(0.60, 0.35, (under_it - at.y) / bed_depth(s)) /* near the beach: whatever stands well above the bed there is a leg, not sand */); ch = max(ch, 0.92 * near * mix(0.42, 1.0, smoothstep(0.03, 0.30, body_go.z / sqrt(9.81 * R)))); }   /* who lies still has only a thin broken seam: full, it was a white outline */
	if (ch > 0.01) { vec2 q = drift / grain.x; float n = 0.34 * ripple(q * 0.61, vec2(time * 0.012)).z + 0.29 * ripple(mat2(vec2(0.8, 0.6), vec2(-0.6, 0.8)) * q * 1.7, vec2(-time * 0.02)).z + 0.21 * ripple(q.yx * 4.9, vec2(0.3)).z + 0.16 * ripple(q * 13.7, vec2(0.6)).z, k = pow(min(ch, 1.0), 1.25), m = clamp(0.5 + 1.9 * (n - 0.5) + 0.30 * (pat - 0.5), 0.0, 1.0);
		foam = max(foam, smoothstep(1.02 - 0.88 * k, 1.72 - 0.95 * k, m) * mix(0.5, 0.92, k)); milk = smoothstep(0.05, 0.9, k) * (0.45 + 0.55 * m); }
	float film = smoothstep(0.0, 0.03, deep);   // the last film of water has no rim of its own: it runs into the sand
	float fres = 0.02 + 0.98 * pow(max(0.0, 1.0 - nv), 5.0) / (1.0 + 2.2 * melt * (1.0 - nv)); fres *= 1.0 - 0.35 * smoothstep(0.0, 900.0, far);
	vec3 seen = textureLod(screen_tex, uv, 0.0).rgb * mix(vec3(0.62, 0.6, 0.58), vec3(1.0), 1.0 - film * 0.35);
	float lip = s < 110.0 && s > 1.0 ? shore_glow(s, shore.y, along(p)) : 0.0;   // light through the thin top of a wave
	vec3 tone = murk * (1.0 - keep) + vec3(0.02, 0.16, 0.13) * lip * 0.5; if (spectrum && sea_only > 0.0) { float top = clamp(at.y * 0.55 + 0.55 * tops + 0.18, 0.0, 1.4), into = pow(max(0.0, dot(-Vw, normalize(sea_sun.xyz * vec3(1.0, 0.35, 1.0) + vec3(1e-4)))), 3.0), lean = 0.5 + 0.5 * dot(Vw, Ns); tone += vec3(0.010, 0.115, 0.095) * sea_only * sea_sun.w * top * (0.95 * into * (1.0 - 0.6 * lean) + 0.16 * lean * lean) * exp(-far * 0.0022); }   // the sun shines through the upper part of a wave that stands between it and the eye
	vec2 pack = vec2(0.0); { float bk = bank_at(p, CAMERA_POSITION_WORLD.y); pack = ice_at(p, bk, CAMERA_POSITION_WORLD.y); if (bk > 0.0) tone = mix(tone, bank_tone(bk), min(1.0, 1.6 * bk)); }   /* islands that lie together stand on one bank */
	tone = mix(tone, vec3(0.10, 0.36, 0.36) * (0.35 + 0.65 * sea_sun.w), 0.55 * milk); seen *= 1.0 - 0.6 * milk;   // full of fine bubbles: lighter and dense, under and round the white
	ALBEDO = mix(tone * (1.0 - fres), vec3(0.80, 0.83, 0.84) * (0.72 + 0.28 * t2.y), foam);
	EMISSION = mix(seen, seen * keep * (1.0 - fres), film) * (1.0 - foam);
	SPECULAR = mix(0.0, mix(0.43 /* 2.9 %: below 0.38 the engine also dims what is seen at a flat angle */, 0.1, foam), film); SPECULAR *= 1.0 - 0.5 * big * smoothstep(60.0, 6.0, by); ROUGHNESS = mix(max(max(dull, 0.40 * big), mix(0.045, 0.34, sqrt(melt))), 0.85, foam); METALLIC = 0.0;
	if (mirror_steps > 0 && foam < 0.9) { vec3 go = reflect(-Vw, normalize(mix(N, vec3(0.0, 1.0, 0.0), 0.35))); go = normalize(vec3(go.x, max(go.y, 0.02), go.z)); float dice = fract(52.9829189 * fract(dot(FRAGCOORD.xy, vec2(0.06711056, 0.00583715))));
		vec4 m = shore_mirror(at + vec3(0.0, 0.05, 0.0), ball_turn(go, wp, 1.0), 0.3 + 0.015 * far, 60.0 + 4.0 * far, dice, VIEW_MATRIX, PROJECTION_MATRIX, INV_PROJECTION_MATRIX); m.w *= film * (1.0 - foam); EMISSION += m.rgb * fres * m.w; SPECULAR *= 1.0 - m.w; }
	if (pack.x > 0.0) { float k = pack.x * (1.0 - 0.85 * foam); ALBEDO = mix(ALBEDO, ice_tone(pack.y), k); EMISSION *= 1.0 - k; ROUGHNESS = mix(ROUGHNESS, 0.82, k); SPECULAR = mix(SPECULAR, 0.25, k); }
	{ float dim = 1.0 - 0.45 * gloom * (1.0 - foam); ALBEDO *= dim; EMISSION *= dim; SPECULAR *= mix(1.0, 0.6, gloom); }
	BACKLIGHT = vec3(0.42, 0.45, 0.45) * foam;   // white water is full of air: the sun comes through a front that turns its back to it
	{ float cs = cloud_shade_sea(p, CAMERA_POSITION_WORLD.y); ALBEDO *= 1.0 - 0.75 * cs; EMISSION *= 1.0 - 0.45 * cs; SPECULAR *= 1.0 - 0.40 * cs; }   // clouds overhead (look lane)
	NORMAL = normalize((VIEW_MATRIX * vec4(ball_turn(mix(N, normalize(N + vec3(t1.y - 0.5, 0.75, t1.z - 0.5) * 0.9), foam), wp, 1.0), 0.0)).xyz);
	}
}
